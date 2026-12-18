from __future__ import annotations

import csv
from collections import deque
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter

from 处理场景缺口图标 import content_bounds, fit_nearest, load_font, near_white, pure_white, resize_icon

ROOT = Path(__file__).resolve().parent / "桌面功能道具"
SOURCE = ROOT / "原图"
OUTPUT = ROOT / "待审核"
TABLE = Path(__file__).resolve().parent.parent / "游戏" / "美术" / "场景" / "页面_店铺_桌子.png"
SHOP_BACKGROUND = Path(__file__).resolve().parent.parent / "游戏" / "美术" / "场景" / "页面_店铺_主场景-2.png"
OLD_ICONS = Path(__file__).resolve().parent / "场景缺口图标" / "待审核"

ITEMS = [
    ("账本_A_皮带棕皮", "账本", 40, 40, "2×2；平躺、向右斜", "账本_A_2x2右斜.jpg"),
    ("账本_B_绿布补角", "账本", 40, 40, "2×2；平躺、向右斜", "账本_B_2x2右斜.jpg"),
    ("账本_C_灰蓝线装", "账本", 40, 40, "2×2；平躺、向右斜", "账本_C_2x2右斜.jpg"),
    ("账本_D_麻绳纸面", "账本", 40, 40, "2×2；平躺、向右斜", "账本_D_2x2右斜.jpg"),
    ("旧铁短刀_抽屉横放", "应急道具", 60, 40, "背包母版逆时针90°；尖头朝左", "旧铁短刀_竖直母版_重新设计.jpg"),
    ("粗木棒_抽屉横放", "应急道具", 40, 20, "背包母版逆时针90°；粗细完全一致", "粗木棒_背包展示.jpg"),
    ("撬棍_抽屉横放", "应急道具", 60, 20, "保留横放母版；竖版由其旋转", "撬棍_水平母版_单钩重新设计.jpg"),
    ("旧铁短刀_背包展示", "应急道具", 40, 60, "2×3；竖直尖头母版", "旧铁短刀_竖直母版_重新设计.jpg"),
    ("粗木棒_背包展示", "应急道具", 20, 40, "1×2；竖直母版", "粗木棒_背包展示.jpg"),
    ("撬棍_背包展示", "应急道具", 20, 60, "1×3；横放母版顺时针90°", "撬棍_水平母版_单钩重新设计.jpg"),
    ("鱼缸_浅透视_水草石头一鱼", "鱼缸", 80, 80, "4×4；上一版自然造型、统一像素色板、浅缸口、窄左侧；水草、两块石头、薄底砂与一条鱼", "旧鱼缸母版＋旧橙色鱼"),
]


def remove_white_background(source: Image.Image) -> Image.Image:
    bmp = source.convert("RGBA")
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


def load_icon(filename: str, size: tuple[int, int]) -> Image.Image:
    path = SOURCE / filename
    if not path.exists():
        raise FileNotFoundError(path)
    return resize_icon(remove_white_background(Image.open(path)), size)


def rotate_90(icon: Image.Image, counterclockwise: bool = True) -> Image.Image:
    return icon.rotate(90 if counterclockwise else -90, Image.Resampling.NEAREST, expand=True)
def rotate_90(icon: Image.Image, counterclockwise: bool = True) -> Image.Image:
    return icon.rotate(90 if counterclockwise else -90, Image.Resampling.NEAREST, expand=True)


def make_book(filename: str) -> Image.Image:
    content = load_icon(filename, (34, 20))
    icon = Image.new("RGBA", (40, 40), (0, 0, 0, 0))
    icon.paste(content, (3, 10))
    return icon.rotate(-12, Image.Resampling.NEAREST, expand=False, fillcolor=(0, 0, 0, 0))


def perspective_coefficients(target: list[tuple[float, float]], source: list[tuple[float, float]]) -> list[float]:
    rows: list[list[float]] = []
    for (x, y), (u, v) in zip(target, source):
        rows.append([x, y, 1.0, 0.0, 0.0, 0.0, -u * x, -u * y, u])
        rows.append([0.0, 0.0, 0.0, x, y, 1.0, -v * x, -v * y, v])
    for column in range(8):
        pivot = max(range(column, 8), key=lambda row: abs(rows[row][column]))
        rows[column], rows[pivot] = rows[pivot], rows[column]
        divisor = rows[column][column]
        if abs(divisor) < 0.000001:
            raise ValueError("鱼缸透视顶点无法形成有效变换")
        rows[column] = [value / divisor for value in rows[column]]
        for row in range(8):
            if row == column:
                continue
            factor = rows[row][column]
            rows[row] = [value - factor * pivot_value for value, pivot_value in zip(rows[row], rows[column])]
    return [rows[index][8] for index in range(8)]


def warp_aquarium_piece(
    source: Image.Image,
    source_quad: list[tuple[float, float]],
    target_quad: list[tuple[float, float]],
) -> Image.Image:
    coefficients = perspective_coefficients(target_quad, source_quad)
    warped = source.transform(
        source.size,
        Image.Transform.PERSPECTIVE,
        coefficients,
        Image.Resampling.NEAREST,
        fillcolor=(0, 0, 0, 0),
    )
    mask = Image.new("L", source.size, 0)
    ImageDraw.Draw(mask).polygon(target_quad, fill=255)
    return Image.composite(warped, Image.new("RGBA", source.size, (0, 0, 0, 0)), mask)


def correct_aquarium_perspective(source: Image.Image) -> Image.Image:
    width, height = source.size

    def points(normalized: list[tuple[float, float]]) -> list[tuple[float, float]]:
        return [(x * width, y * height) for x, y in normalized]

    front = points([(0.107, 0.248), (0.747, 0.279), (0.742, 0.836), (0.114, 0.791)])
    top = points([(0.284, 0.175), (0.888, 0.204), (0.747, 0.279), (0.107, 0.248)])
    right = points([(0.747, 0.279), (0.888, 0.204), (0.882, 0.737), (0.742, 0.836)])
    target_front = points([(0.112, 0.250), (0.743, 0.250), (0.743, 0.790), (0.112, 0.790)])
    target_top = points([(0.190, 0.211), (0.821, 0.211), (0.743, 0.250), (0.112, 0.250)])
    target_right = points([(0.743, 0.250), (0.821, 0.211), (0.821, 0.751), (0.743, 0.790)])

    corrected = Image.new("RGBA", source.size, (0, 0, 0, 0))
    for source_quad, target_quad in ((top, target_top), (right, target_right), (front, target_front)):
        corrected = Image.alpha_composite(corrected, warp_aquarium_piece(source, source_quad, target_quad))
    return corrected


def extract_orange_fish(donor: Image.Image) -> Image.Image:
    """只提取旧母版中的橙色鱼，保留原轮廓、鱼鳍和眼睛。"""
    orange = Image.new("L", donor.size, 0)
    mask_pixels = orange.load()
    donor_pixels = donor.load()
    for y in range(donor.height):
        for x in range(donor.width):
            r, g, b, _ = donor_pixels[x, y]
            if r > 144 and r > g + 24 and g > b + 8 and b < 128:
                mask_pixels[x, y] = 255
    bounds = orange.getbbox()
    if bounds is None:
        raise ValueError("旧鱼缸母版中没有找到橙色鱼")
    left, top, right, bottom = bounds
    expanded = (max(0, left - 6), max(0, top - 6), min(donor.width, right + 6), min(donor.height, bottom + 6))
    mask = orange.crop(expanded).filter(ImageFilter.MaxFilter(9)).filter(ImageFilter.MinFilter(5))

    # 填充鱼眼等被轮廓包围的小孔，但不带入鱼周围的水体。
    pixels = mask.load()
    seen: set[tuple[int, int]] = set()
    queue: deque[tuple[int, int]] = deque()

    def seed(x: int, y: int) -> None:
        if (x, y) not in seen and pixels[x, y] == 0:
            seen.add((x, y))
            queue.append((x, y))

    for x in range(mask.width):
        seed(x, 0)
        seed(x, mask.height - 1)
    for y in range(mask.height):
        seed(0, y)
        seed(mask.width - 1, y)
    while queue:
        x, y = queue.popleft()
        for nx, ny in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)):
            if 0 <= nx < mask.width and 0 <= ny < mask.height:
                seed(nx, ny)
    for y in range(mask.height):
        for x in range(mask.width):
            if (x, y) not in seen:
                pixels[x, y] = 255

    fish = donor.crop(expanded)
    fish.putalpha(mask)
    return fish


def resize_aquarium_icon(source: Image.Image) -> Image.Image:
    """先收束细碎纹理，再缩到80×80并统一为有限像素色板。"""
    bounds = content_bounds(source)
    content = source.crop(bounds).filter(ImageFilter.GaussianBlur(2.0))
    scale = min(78.0 / content.width, 78.0 / content.height)
    draw_w = max(1, round(content.width * scale))
    draw_h = max(1, round(content.height * scale))
    resized = content.resize((draw_w, draw_h), Image.Resampling.LANCZOS)
    alpha = resized.getchannel("A")
    quantized = resized.convert("RGB").quantize(
        colors=48,
        method=Image.Quantize.MEDIANCUT,
        dither=Image.Dither.NONE,
    ).convert("RGB")

    output = Image.new("RGBA", (80, 80), (0, 0, 0, 0))
    offset = ((80 - draw_w) // 2, (80 - draw_h) // 2)
    for y in range(draw_h):
        for x in range(draw_w):
            if alpha.getpixel((x, y)) < 128:
                continue
            r, g, b = quantized.getpixel((x, y))
            output.putpixel(
                (offset[0] + x, offset[1] + y),
                (min(255, ((r + 8) // 16) * 16), min(255, ((g + 8) // 16) * 16), min(255, ((b + 8) // 16) * 16), 255),
            )
    return output


def unify_aquarium_water(icon: Image.Image) -> Image.Image:
    """保留完整自然轮廓，只把孤立碎点和水体归入三档透明色。"""
    icon = icon.copy()
    pixels = icon.load()
    content: set[tuple[int, int]] = set()
    protected_edges: set[tuple[int, int]] = set()
    for y in range(icon.height):
        for x in range(icon.width):
            r, g, b, a = pixels[x, y]
            if a == 0:
                continue
            edge_or_base = x < 6 or x >= icon.width - 6 or y < 8 or y >= icon.height - 10
            dark_outline = max(r, g, b) < 80
            green_plant = g > r + 8 and g > b + 8
            warm_solid = r > b + 16 and r >= g
            stone_region = 20 <= x <= 36 or 43 <= x <= 59
            neutral_stone = y > 54 and stone_region and max(r, g, b) - min(r, g, b) < 32
            if edge_or_base or dark_outline or green_plant or warm_solid or neutral_stone:
                content.add((x, y))
                if edge_or_base:
                    protected_edges.add((x, y))

    # 仅清除1～2像素的孤立杂点，不碰任何连片叶片、鱼鳍或石头。
    remaining = set(content)
    while remaining:
        start = remaining.pop()
        component = {start}
        queue = deque([start])
        while queue:
            x, y = queue.popleft()
            for ny in range(y - 1, y + 2):
                for nx in range(x - 1, x + 2):
                    point = (nx, ny)
                    if point in remaining:
                        remaining.remove(point)
                        component.add(point)
                        queue.append(point)
        if len(component) <= 2 and not component.intersection(protected_edges):
            content.difference_update(component)

    for y in range(icon.height):
        for x in range(icon.width):
            r, g, b, a = pixels[x, y]
            if a == 0 or (x, y) in content:
                continue
            brightest = max(r, g, b)
            if brightest > 208:
                pixels[x, y] = (176, 224, 208, 72)
            elif brightest > 144:
                pixels[x, y] = (128, 192, 176, 64)
            else:
                pixels[x, y] = (80, 144, 144, 72)
    return icon


def make_glass_pixel_aquarium() -> Image.Image:
    """恢复上一版自然造型，仅统一像素色板、透视方向与玻璃杂色。"""
    base = Image.open(SOURCE / "鱼缸_加高无鱼母版_80x80.jpg").convert("RGBA")
    donor = Image.open(SOURCE / "鱼缸_桌面遮挡版.jpg").convert("RGBA")
    fish = extract_orange_fish(donor)
    paste_x = round(base.width * 340 / 1024)
    paste_y = round(base.height * 565 / 1024)
    base.alpha_composite(fish, (paste_x, paste_y))
    corrected = correct_aquarium_perspective(base)
    cleaned = remove_white_background(corrected)
    icon = resize_aquarium_icon(cleaned)
    icon = unify_aquarium_water(icon)
    return icon.transpose(Image.Transpose.FLIP_LEFT_RIGHT)


def build_icons() -> dict[str, Image.Image]:
    icons: dict[str, Image.Image] = {}
    for name, _, _, _, _, filename in ITEMS[:4]:
        icons[name] = make_book(filename)

    knife = load_icon("旧铁短刀_竖直母版_重新设计.jpg", (40, 60))
    icons["旧铁短刀_背包展示"] = knife
    icons["旧铁短刀_抽屉横放"] = rotate_90(knife)

    club = load_icon("粗木棒_背包展示.jpg", (20, 40))
    icons["粗木棒_背包展示"] = club
    icons["粗木棒_抽屉横放"] = rotate_90(club)

    crowbar = load_icon("撬棍_水平母版_单钩重新设计.jpg", (60, 20))
    icons["撬棍_抽屉横放"] = crowbar
    icons["撬棍_背包展示"] = rotate_90(crowbar, counterclockwise=False)

    icons["鱼缸_浅透视_水草石头一鱼"] = make_glass_pixel_aquarium()
    return icons


def icon_path(name: str, category: str) -> Path:
    return OUTPUT / category / f"{name}.png"


def make_book_preview(icons: dict[str, Image.Image]) -> None:
    """按店铺右组真实格点摆放；白线只用于预览定位，不进入游戏。"""
    preview = Image.new("RGB", (1280, 720), (0, 0, 0))
    name_font = load_font(12)
    small = load_font(10)
    table = Image.open(TABLE).convert("RGBA")
    background = Image.open(SHOP_BACKGROUND).convert("RGBA")

    for index, (name, _, _, _, _, _) in enumerate(ITEMS[:4]):
        scene = background.copy()
        scene.paste(table, (0, 192), table)

        grid = Image.new("RGBA", scene.size, (0, 0, 0, 0))
        grid_draw = ImageDraw.Draw(grid)
        for x, y in ((555, 220), (575, 220), (555, 240), (575, 240)):
            grid_draw.rectangle((x, y, x + 19, y + 19), outline=(255, 255, 255, 88))
        scene = Image.alpha_composite(scene, grid)
        scene.paste(icons[name], (555, 220), icons[name])

        draw = ImageDraw.Draw(scene)
        draw.rectangle((8, 8, 264, 50), fill=(48, 35, 25, 255))
        draw.text((16, 12), name.replace("_", "｜", 1), font=name_font, fill=(245, 235, 214, 255))
        draw.text((16, 32), "右组2×2｜格点(555,220)｜底边260｜白线仅预览", font=small, fill=(235, 220, 190, 255))
        preview.paste(scene.convert("RGB"), ((index % 2) * 640, (index // 2) * 360))

    preview = preview.resize((2560, 1440), Image.Resampling.NEAREST)
    preview.save(ROOT / "账本_四款_待审核_预览.png")


def make_emergency_preview(icons: dict[str, Image.Image]) -> None:
    cell_w, cell_h = 430, 330
    preview = Image.new("RGB", (cell_w * 2, cell_h * 3 + 72), (224, 221, 213))
    draw = ImageDraw.Draw(preview)
    title = load_font(17)
    name_font = load_font(15)
    small = load_font(11)
    draw.text((14, 10), "应急道具（待审核）｜同一图像只做90°横竖旋转，不斜放｜非实机", font=title, fill=(47, 41, 34))
    draw.text((30, 43), "抽屉横放（同一母版旋转）", font=name_font, fill=(75, 54, 36))
    draw.text((cell_w + 30, 43), "背包竖放（轮廓与粗细完全一致）", font=name_font, fill=(75, 54, 36))

    for row, item in enumerate(("旧铁短刀", "粗木棒", "撬棍")):
        oy = 72 + row * cell_h
        for col, variant in enumerate(("抽屉横放", "背包展示")):
            name = f"{item}_{variant}"
            icon = icons[name]
            ox = col * cell_w
            draw.rectangle((ox, oy, ox + cell_w - 1, oy + cell_h - 1), outline=(181, 175, 164))
            draw.rectangle((ox + 18, oy + 18, ox + cell_w - 19, oy + 211), fill=(238, 236, 230) if col else (70, 57, 44))
            enlarged = fit_nearest(icon, 330, 185)
            px = ox + (cell_w - enlarged.width) // 2
            py = oy + 20 + (188 - enlarged.height) // 2
            preview.paste(enlarged, (px, py), enlarged)
            draw.text((ox + 18, oy + 224), f"{name}  {icon.width}×{icon.height}", font=name_font, fill=(48, 42, 36))
            preview.paste(icon, (ox + 20, oy + 260), icon)
            draw.text((ox + 112, oy + 263), "原生尺寸｜同图90°旋转", font=small, fill=(91, 77, 60))
    preview.save(ROOT / "应急道具_双视角_待审核_预览.png")


def make_fish_preview(icons: dict[str, Image.Image]) -> None:
    icon = icons["鱼缸_浅透视_水草石头一鱼"]
    preview = Image.new("RGB", (1000, 540), (224, 221, 213))
    draw = ImageDraw.Draw(preview)
    title = load_font(17)
    name_font = load_font(15)
    small = load_font(12)
    draw.text((14, 10), "上一版自然造型＋统一像素色板（待审核）｜非实机", font=title, fill=(47, 41, 34))
    for x, color in ((20, (238, 236, 230)), (330, (48, 54, 58))):
        draw.rectangle((x, 55, x + 280, 390), fill=color)
        enlarged = icon.resize((240, 240), Image.Resampling.NEAREST)
        preview.paste(enlarged, (x + 20, 80), enlarged)
    draw.text((34, 414), "保留柔和玻璃与自然轮廓，只清理杂色和碎噪点", font=name_font, fill=(55, 47, 39))
    preview.paste(icon, (34, 440), icon)
    draw.text((128, 466), "原生尺寸", font=small, fill=(82, 69, 55))

    scene = Image.open(SHOP_BACKGROUND).convert("RGBA")
    table = Image.open(TABLE).convert("RGBA")
    scene.paste(table, (0, 192), table)
    scene.paste(icon, (475, 268 - icon.height), icon)
    enlarged_scene = scene.resize((1280, 720), Image.Resampling.NEAREST).crop((840, 320, 1280, 680))
    enlarged_scene = enlarged_scene.resize((360, 203), Image.Resampling.NEAREST)
    preview.paste(enlarged_scene, (630, 85), enlarged_scene)
    draw.text((630, 55), "桌面比例示意（人工合成，非实机）", font=name_font, fill=(55, 47, 39))
    draw.text((630, 300), "沿用上一版较好的缸形、水草和鱼。\n只统一有限色板、收束玻璃杂色，\n不使用被否决的方块造型。\n透视仍为左后方浅进深。", font=small, fill=(77, 64, 49), spacing=7)
    preview.save(ROOT / "鱼缸_浅透视_待审核_预览.png")


def main() -> None:
    icons = build_icons()
    for name, category, width, height, _, _ in ITEMS:
        icon = icons[name]
        output_path = icon_path(name, category)
        output_path.parent.mkdir(parents=True, exist_ok=True)
        icon.save(output_path)

        check = Image.open(output_path).convert("RGBA")
        pixels = list(check.get_flattened_data())
        alpha_values = {pixel[3] for pixel in pixels}
        assert check.size == (width, height), name
        assert 0 in alpha_values and 255 in alpha_values, name
        if category == "鱼缸":
            assert any(0 < alpha < 255 for alpha in alpha_values), "鱼缸必须保留半透明水和玻璃"
        else:
            assert alpha_values <= {0, 255}, name
        assert all(all(channel % 16 == 0 or channel == 255 for channel in pixel[:3]) for pixel in pixels if pixel[3] > 0), name
        assert all(check.getpixel(point)[3] == 0 for point in [(0, 0), (width - 1, 0), (0, height - 1), (width - 1, height - 1)]), name

    for item in ("旧铁短刀", "粗木棒", "撬棍"):
        backpack = icons[f"{item}_背包展示"]
        drawer = icons[f"{item}_抽屉横放"]
        expected = rotate_90(backpack)
        assert ImageChops.difference(drawer, expected).getbbox() is None, f"{item}横竖版必须逐像素等于90°旋转"

    with (OUTPUT / "审核清单.csv").open("w", encoding="utf-8-sig", newline="") as file:
        writer = csv.writer(file)
        writer.writerow(["候选名称", "分类", "像素宽", "像素高", "用途与占格", "状态"])
        for name, category, width, height, usage, _ in ITEMS:
            writer.writerow([name, category, width, height, usage, "🟡 待审核"])

    make_book_preview(icons)
    make_emergency_preview(icons)
    make_fish_preview(icons)
    print("PASS 候选图标=11；账本2×2，应急道具同图90°旋转，鱼缸半透明校验全部通过")
    print(ROOT)


if __name__ == "__main__":
    main()
