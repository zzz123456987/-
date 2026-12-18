from __future__ import annotations

import csv
from collections import deque
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont, ImageOps

ROOT = Path(__file__).resolve().parent
SOURCE = ROOT / "场景缺口图标" / "原图" / "场景缺口图标_九格.jpg"
OUTPUT_ROOT = ROOT / "场景缺口图标" / "待审核"
PREVIEW_PATH = ROOT / "场景缺口图标" / "场景缺口图标_待审核_预览.png"

REPLACEMENTS = {
    0: "裂柄旧镐.jpg",
    2: "母亲的玻璃珠.jpg",
    3: "刻痕皮卷.jpg",
    5: "旧羽记.jpg",
    6: "海带.jpg",
    7: "珊瑚.jpg",
}

ITEMS = [
    ("裂柄旧镐", "私物", 40, 60, "裂柄、双藤箍、镐头双刻口"),
    ("封蜡木盒", "私物", 40, 20, "独立封蜡印记与捆绳"),
    ("母亲的玻璃珠", "私物", 20, 20, "琥珀内芯与边缘缺损"),
    ("刻痕皮卷", "私物", 20, 40, "皮面刻痕、补丁与绑绳"),
    ("家族骨牌", "私物", 20, 20, "完整骨牌、家族纹记与短刻口"),
    ("旧羽记", "私物", 20, 40, "羽毛、绑绳与空白记录签"),
    ("海带", "海洋资源", 20, 40, "宽带状叶片、叶柄与固着器"),
    ("珊瑚", "海洋资源", 40, 40, "完整多枝分叉轮廓"),
    ("珍珠", "海洋资源", 20, 20, "单颗近圆珍珠与硬边高光"),
]


def near_white(color: tuple[int, int, int, int]) -> bool:
    r, g, b, _ = color
    return min(r, g, b) >= 226 and max(r, g, b) - min(r, g, b) <= 34


def pure_white(color: tuple[int, int, int, int]) -> bool:
    r, g, b, _ = color
    return r >= 250 and g >= 250 and b >= 250


def extract(source: Image.Image, index: int) -> Image.Image:
    """复刻旧 ItemPixelProcessor：三列切格、边缘裁切、白底连通清理。"""
    cell_w, cell_h = source.width // 3, source.height // 3
    col, row = index % 3, index // 3
    rect = (
        col * cell_w + 55,
        row * cell_h + 55,
        (col + 1) * cell_w - 55,
        (row + 1) * cell_h - 55,
    )
    bmp = source.crop(rect).convert("RGBA")
    width, height = bmp.size
    pixels = bmp.load()
    seen: set[tuple[int, int]] = set()
    queue: deque[tuple[int, int]] = deque()

    def seed(x: int, y: int) -> None:
        if (x, y) not in seen and near_white(pixels[x, y]):
            seen.add((x, y))
            queue.append((x, y))

    for x in range(width):
        seed(x, 0)
        seed(x, height - 1)
    for y in range(height):
        seed(0, y)
        seed(width - 1, y)

    while queue:
        x, y = queue.popleft()
        pixels[x, y] = (0, 0, 0, 0)
        if x > 0:
            seed(x - 1, y)
        if x + 1 < width:
            seed(x + 1, y)
        if y > 0:
            seed(x, y - 1)
        if y + 1 < height:
            seed(x, y + 1)

    # 旧流程会清理面积适中的纯白内部块，避免白底残留在封闭轮廓中。
    white_seen: set[tuple[int, int]] = set()
    for start_y in range(height):
        for start_x in range(width):
            start = (start_x, start_y)
            if start in white_seen or pixels[start_x, start_y][3] == 0 or not pure_white(pixels[start_x, start_y]):
                continue
            component: list[tuple[int, int]] = []
            white_queue = deque([start])
            white_seen.add(start)
            while white_queue:
                x, y = white_queue.popleft()
                component.append((x, y))
                for nx, ny in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)):
                    point = (nx, ny)
                    if not (0 <= nx < width and 0 <= ny < height) or point in white_seen:
                        continue
                    color = pixels[nx, ny]
                    if color[3] > 0 and pure_white(color):
                        white_seen.add(point)
                        white_queue.append(point)
            if 200 <= len(component) < 50000:
                for x, y in component:
                    pixels[x, y] = (0, 0, 0, 0)
    return bmp


def content_bounds(bmp: Image.Image) -> tuple[int, int, int, int]:
    """与旧程序一致：每行／列至少有3个有效像素才计入内容边界。"""
    width, height = bmp.size
    alpha = bmp.getchannel("A")
    data = alpha.load()
    columns = [sum(data[x, y] > 40 for y in range(height)) for x in range(width)]
    rows = [sum(data[x, y] > 40 for x in range(width)) for y in range(height)]
    left, right, top, bottom = 0, width - 1, 0, height - 1
    while left < width and columns[left] < 3:
        left += 1
    while right > left and columns[right] < 3:
        right -= 1
    while top < height and rows[top] < 3:
        top += 1
    while bottom > top and rows[bottom] < 3:
        bottom -= 1
    if left >= width or top >= height or right <= left or bottom <= top:
        return (0, 0, width, height)
    return (left, top, right + 1, bottom + 1)


def quant(channel: int) -> int:
    return min(255, ((channel + 8) // 16) * 16)


def resize_icon(source: Image.Image, target_size: tuple[int, int]) -> Image.Image:
    """复刻旧流程：四边1像素、最近邻、Alpha二值化、RGB按16级量化。"""
    target_w, target_h = target_size
    bounds = content_bounds(source)
    content = source.crop(bounds)
    scale = min((target_w - 2.0) / content.width, (target_h - 2.0) / content.height)
    draw_w = max(1, round(content.width * scale))
    draw_h = max(1, round(content.height * scale))
    resized = content.resize((draw_w, draw_h), Image.Resampling.NEAREST)
    output = Image.new("RGBA", target_size, (0, 0, 0, 0))
    output.paste(resized, ((target_w - draw_w) // 2, (target_h - draw_h) // 2))
    pixels = output.load()
    for y in range(target_h):
        for x in range(target_w):
            r, g, b, a = pixels[x, y]
            pixels[x, y] = (0, 0, 0, 0) if a < 128 else (quant(r), quant(g), quant(b), 255)
    return output


def reinforce_private_features(name: str, icon: Image.Image) -> Image.Image:
    """与旧素材的局部修正一致，仅补回缩小后丢失的私物识别点。"""
    if name not in {"裂柄旧镐", "刻痕皮卷", "旧羽记"}:
        return icon
    icon = icon.copy()
    draw = ImageDraw.Draw(icon)
    if name == "裂柄旧镐":
        # 沿木柄补清两道旧藤箍，不改变镐头轮廓。
        for y in (26, 38):
            wood_x = [
                x for x in range(icon.width)
                if (lambda c: c[3] > 0 and c[0] > 80 and c[0] > c[1] > c[2])(icon.getpixel((x, y)))
            ]
            if wood_x:
                center = round((min(wood_x) + max(wood_x)) / 2)
                draw.line((center - 2, y - 1, center + 2, y + 1), fill=(80, 64, 32, 255), width=1)
                draw.point((center - 1, y - 1), fill=(144, 112, 48, 255))
    elif name == "刻痕皮卷":
        dark = (48, 0, 0, 255)
        for y in (8, 14, 20):
            draw.line((6, y, 9, y + 3), fill=dark, width=1)
        draw.rectangle((8, 30, 12, 34), fill=(96, 48, 32, 255), outline=dark)
        draw.point((9, 31), fill=(160, 96, 48, 255))
        draw.point((11, 33), fill=(160, 96, 48, 255))
    elif name == "旧羽记":
        dark = (48, 32, 32, 255)
        paper = (224, 208, 160, 255)
        bone = (240, 224, 176, 255)
        draw.line((9, 12, 13, 13), fill=bone, width=1)
        draw.line((6, 21, 10, 22), fill=bone, width=1)
        draw.line((8, 29, 5, 32), fill=(176, 144, 96, 255), width=1)
        draw.polygon([(1, 33), (5, 31), (7, 33), (7, 38), (1, 38)], fill=dark)
        draw.polygon([(2, 34), (5, 33), (6, 34), (6, 37), (2, 37)], fill=paper)
    return icon


def load_font(size: int) -> ImageFont.FreeTypeFont:
    return ImageFont.truetype(r"C:\Windows\Fonts\msyh.ttc", size)


def fit_nearest(icon: Image.Image, max_w: int, max_h: int) -> Image.Image:
    scale = max(1, min(max_w // icon.width, max_h // icon.height))
    return icon.resize((icon.width * scale, icon.height * scale), Image.Resampling.NEAREST)


def make_preview(icons: list[Image.Image]) -> None:
    cell_w, cell_h = 250, 245
    preview = Image.new("RGB", (cell_w * 3, cell_h * 3 + 42), (228, 225, 217))
    draw = ImageDraw.Draw(preview)
    title_font = load_font(16)
    name_font = load_font(13)
    small_font = load_font(10)
    draw.text((14, 10), "场景缺口图标（待审核）｜浅底／深底最近邻放大｜底部为原生尺寸", font=title_font, fill=(48, 42, 36))

    for index, ((name, category, width, height, _), icon) in enumerate(zip(ITEMS, icons)):
        col, row = index % 3, index // 3
        ox, oy = col * cell_w, 42 + row * cell_h
        draw.rectangle((ox, oy, ox + cell_w - 1, oy + cell_h - 1), outline=(183, 177, 164))
        label = f"{name}  {width}×{height}"
        draw.text((ox + 10, oy + 7), label, font=name_font, fill=(48, 42, 36))
        draw.text((ox + 10, oy + 27), category, font=small_font, fill=(105, 87, 64))

        panel_y, panel_h = oy + 48, 145
        panels = [(ox + 10, (238, 236, 230)), (ox + 130, (48, 54, 58))]
        for panel_x, color in panels:
            draw.rectangle((panel_x, panel_y, panel_x + 109, panel_y + panel_h), fill=color)
            enlarged = fit_nearest(icon, 90, 120)
            px = panel_x + (110 - enlarged.width) // 2
            py = panel_y + (panel_h - enlarged.height) // 2
            preview.paste(enlarged, (px, py), enlarged)

        draw.text((ox + 10, oy + 202), "原生", font=small_font, fill=(85, 75, 63))
        preview.paste(icon, (ox + 52, oy + 199), icon)
        draw.text((ox + 130, oy + 202), "1像素硬边透明底", font=small_font, fill=(85, 75, 63))

    PREVIEW_PATH.parent.mkdir(parents=True, exist_ok=True)
    preview.save(PREVIEW_PATH)


def prepare_source() -> Image.Image:
    """把需要重做的单项等比放回三列来源图，不改变其余合格项。"""
    source = Image.open(SOURCE).convert("RGBA")
    if source.size != (1920, 1920):
        raise ValueError(f"原图尺寸应为1920×1920，实际为{source.size}")
    cell_size = source.width // 3
    for index, filename in REPLACEMENTS.items():
        path = SOURCE.parent / filename
        if not path.exists():
            raise FileNotFoundError(path)
        individual = Image.open(path).convert("RGBA")
        fitted = ImageOps.contain(individual, (cell_size, cell_size), Image.Resampling.LANCZOS)
        cell = Image.new("RGBA", (cell_size, cell_size), (255, 255, 255, 255))
        cell.paste(fitted, ((cell_size - fitted.width) // 2, (cell_size - fitted.height) // 2))
        source.paste(cell, ((index % 3) * cell_size, (index // 3) * cell_size))
    corrected = SOURCE.parent / "场景缺口图标_九格_修正.png"
    source.convert("RGB").save(corrected)
    return source


def main() -> None:
    if not SOURCE.exists():
        raise FileNotFoundError(SOURCE)
    (OUTPUT_ROOT / "私物").mkdir(parents=True, exist_ok=True)
    (OUTPUT_ROOT / "海洋资源").mkdir(parents=True, exist_ok=True)
    source = prepare_source()

    icons: list[Image.Image] = []
    for index, (name, category, width, height, _) in enumerate(ITEMS):
        extracted = extract(source, index)
        icon = resize_icon(extracted, (width, height))
        icon = reinforce_private_features(name, icon)
        output_path = OUTPUT_ROOT / category / f"{name}.png"
        icon.save(output_path)
        icons.append(icon)

        check = Image.open(output_path).convert("RGBA")
        pixels = list(check.get_flattened_data())
        alpha_values = {pixel[3] for pixel in pixels}
        assert check.size == (width, height), name
        assert alpha_values <= {0, 255} and 0 in alpha_values and 255 in alpha_values, name
        assert all(all(channel % 16 == 0 or channel == 255 for channel in pixel[:3]) for pixel in pixels if pixel[3] > 0), name
        assert all(check.getpixel(point)[3] == 0 for point in [(0, 0), (width - 1, 0), (0, height - 1), (width - 1, height - 1)]), name

    with (OUTPUT_ROOT / "审核清单.csv").open("w", encoding="utf-8-sig", newline="") as file:
        writer = csv.writer(file)
        writer.writerow(["道具名称", "分类", "横向格数", "纵向格数", "像素宽", "像素高", "占格形状", "独立识别点", "状态"])
        for name, category, width, height, feature in ITEMS:
            writer.writerow([name, category, width // 20, height // 20, width, height, "矩形", feature, "🟡 待审核"])

    make_preview(icons)
    print(f"PASS 图标数量={len(icons)}，尺寸、透明通道与RGB量化检查通过")
    print(OUTPUT_ROOT)
    print(PREVIEW_PATH)


if __name__ == "__main__":
    main()
