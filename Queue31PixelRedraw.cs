using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

internal static class Queue31PixelRedraw
{
    private static readonly string ItemRoot = @"c:\Users\Lenovo\Desktop\场景\道具\成品";
    private static readonly string BackupRoot = @"c:\Users\Lenovo\Desktop\场景\备份\道具31项重绘_20261217";

    private static readonly Color Outline = Color.FromArgb(255, 52, 35, 29);
    private static readonly Color WoodDark = Color.FromArgb(255, 86, 49, 29);
    private static readonly Color Wood = Color.FromArgb(255, 143, 91, 45);
    private static readonly Color WoodLight = Color.FromArgb(255, 191, 137, 73);
    private static readonly Color WoodHi = Color.FromArgb(255, 220, 174, 105);
    private static readonly Color MetalOutline = Color.FromArgb(255, 42, 43, 45);
    private static readonly Color MetalDark = Color.FromArgb(255, 73, 79, 81);
    private static readonly Color Metal = Color.FromArgb(255, 124, 136, 138);
    private static readonly Color MetalLight = Color.FromArgb(255, 184, 195, 190);
    private static readonly Color MetalHi = Color.FromArgb(255, 222, 226, 209);
    private static readonly Color StoneOutline = Color.FromArgb(255, 48, 43, 41);
    private static readonly Color StoneDark = Color.FromArgb(255, 76, 74, 70);
    private static readonly Color Stone = Color.FromArgb(255, 116, 117, 109);
    private static readonly Color StoneLight = Color.FromArgb(255, 160, 161, 146);
    private static readonly Color RopeDark = Color.FromArgb(255, 83, 63, 42);
    private static readonly Color Rope = Color.FromArgb(255, 173, 139, 87);
    private static readonly Color RopeLight = Color.FromArgb(255, 215, 188, 128);
    private static readonly Color ClothDark = Color.FromArgb(255, 54, 35, 29);
    private static readonly Color ClothShade = Color.FromArgb(255, 81, 53, 38);
    private static readonly Color Cloth = Color.FromArgb(255, 116, 77, 50);
    private static readonly Color ClothLight = Color.FromArgb(255, 151, 105, 69);

    private sealed class Pixels
    {
        internal readonly int W;
        internal readonly int H;
        private readonly Color[,] pixels;

        internal Pixels(int w, int h)
        {
            W = w;
            H = h;
            pixels = new Color[w, h];
        }

        internal Color Get(int x, int y)
        {
            if (x < 0 || y < 0 || x >= W || y >= H) return Color.Transparent;
            return pixels[x, y].A == 0 ? Color.Transparent : pixels[x, y];
        }

        internal void Dot(int x, int y, Color c)
        {
            if (x >= 0 && y >= 0 && x < W && y < H) pixels[x, y] = c;
        }

        internal void Rect(int x, int y, int w, int h, Color c)
        {
            for (int yy = y; yy < y + h; yy++)
                for (int xx = x; xx < x + w; xx++) Dot(xx, yy, c);
        }

        private void Brush(int x, int y, int thickness, Color c)
        {
            int start = thickness / 2;
            int end = thickness - 1 - start;
            for (int yy = y - start; yy <= y + end; yy++)
                for (int xx = x - start; xx <= x + end; xx++) Dot(xx, yy, c);
        }

        internal void Line(int x0, int y0, int x1, int y1, Color c, int thickness)
        {
            int dx = Math.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1;
            int dy = -Math.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1;
            int err = dx + dy;
            while (true)
            {
                Brush(x0, y0, thickness, c);
                if (x0 == x1 && y0 == y1) break;
                int e2 = 2 * err;
                if (e2 >= dy) { err += dy; x0 += sx; }
                if (e2 <= dx) { err += dx; y0 += sy; }
            }
        }

        internal void Path(Point[] points, Color c, int thickness)
        {
            for (int i = 0; i < points.Length - 1; i++)
                Line(points[i].X, points[i].Y, points[i + 1].X, points[i + 1].Y, c, thickness);
        }

        private static bool Inside(int x, int y, Point[] points)
        {
            bool inside = false;
            for (int i = 0, j = points.Length - 1; i < points.Length; j = i++)
            {
                int xi = points[i].X, yi = points[i].Y, xj = points[j].X, yj = points[j].Y;
                bool crosses = (yi > y) != (yj > y);
                if (crosses && x < (xj - xi) * (y - yi) / (double)(yj - yi) + xi) inside = !inside;
            }
            return inside;
        }

        internal void Poly(Point[] points, Color fill, Color outline)
        {
            int minX = W, minY = H, maxX = 0, maxY = 0;
            foreach (Point p in points)
            {
                minX = Math.Min(minX, p.X); minY = Math.Min(minY, p.Y);
                maxX = Math.Max(maxX, p.X); maxY = Math.Max(maxY, p.Y);
            }
            for (int y = Math.Max(0, minY); y <= Math.Min(H - 1, maxY); y++)
                for (int x = Math.Max(0, minX); x <= Math.Min(W - 1, maxX); x++)
                    if (Inside(x, y, points)) Dot(x, y, fill);
            for (int i = 0; i < points.Length; i++)
            {
                Point a = points[i], b = points[(i + 1) % points.Length];
                Line(a.X, a.Y, b.X, b.Y, outline, 1);
            }
        }

        internal void Ellipse(int cx, int cy, int rx, int ry, Color fill, Color outline)
        {
            for (int y = cy - ry; y <= cy + ry; y++)
                for (int x = cx - rx; x <= cx + rx; x++)
                {
                    double dx = (x - cx) / (double)Math.Max(1, rx);
                    double dy = (y - cy) / (double)Math.Max(1, ry);
                    double d = dx * dx + dy * dy;
                    if (d <= 1.0) Dot(x, y, d > 0.67 ? outline : fill);
                }
        }

        internal void Save(string path)
        {
            string temp = path + ".queue31.tmp.png";
            using (Bitmap bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb))
            {
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++) bmp.SetPixel(x, y, Get(x, y));
                bmp.Save(temp, ImageFormat.Png);
            }
            File.Copy(temp, path, true);
            File.Delete(temp);
        }
    }

    private static Point[] Params(params int[] values)
    {
        Point[] points = new Point[values.Length / 2];
        for (int i = 0; i < points.Length; i++) points[i] = new Point(values[i * 2], values[i * 2 + 1]);
        return points;
    }

    private static void WoodPath(Pixels p, Point[] points, int width)
    {
        p.Path(points, Outline, width + 2);
        p.Path(points, WoodDark, width);
        p.Path(points, Wood, Math.Max(1, width - 1));
        Point a = points[0], b = points[points.Length - 1];
        bool horizontal = Math.Abs(b.X - a.X) > Math.Abs(b.Y - a.Y);
        int offset = Math.Max(1, width / 3);
        Point[] hi = new Point[points.Length];
        for (int i = 0; i < points.Length; i++)
            hi[i] = new Point(points[i].X - (horizontal ? 0 : offset), points[i].Y - (horizontal ? offset : 0));
        p.Path(hi, WoodLight, 1);
    }

    private static void WoodLine(Pixels p, int x0, int y0, int x1, int y1, int width)
    {
        WoodPath(p, Params(x0, y0, x1, y1), width);
    }

    private static void MetalPath(Pixels p, Point[] points, int width)
    {
        p.Path(points, MetalOutline, width + 2);
        p.Path(points, MetalDark, width);
        p.Path(points, Metal, Math.Max(1, width - 1));
        Point a = points[0], b = points[points.Length - 1];
        bool horizontal = Math.Abs(b.X - a.X) > Math.Abs(b.Y - a.Y);
        Point[] hi = new Point[points.Length];
        for (int i = 0; i < points.Length; i++)
            hi[i] = new Point(points[i].X - (horizontal ? 0 : 1), points[i].Y - (horizontal ? 1 : 0));
        p.Path(hi, MetalLight, 1);
    }

    private static void MetalLine(Pixels p, int x0, int y0, int x1, int y1, int width)
    {
        MetalPath(p, Params(x0, y0, x1, y1), width);
    }

    private static void Knot(Pixels p, int x, int y)
    {
        p.Rect(x, y, 3, 1, WoodDark);
        p.Dot(x + 1, y + 1, Outline);
        p.Dot(x + 2, y + 2, WoodLight);
    }

    private static string AllowedCells(string id)
    {
        switch (id)
        {
            case "186": return "1,0;0,1;1,1;0,2;1,2;1,3";
            case "100": return "0,0;1,0;2,0;3,0;2,1";
            case "161": return "0,0;1,0;0,1;1,1;0,2;0,3";
            case "162": return "0,0;1,0;2,0;1,1;1,2";
            case "165": return "0,0;1,0;2,0;2,1;2,2";
            case "167": return "2,0;1,1;2,1;0,2;2,2";
            default: return null;
        }
    }

    private static int ClipOutsideCells(Pixels p, string id)
    {
        string cells = AllowedCells(id);
        if (cells == null) return 0;
        bool[,] allowed = new bool[p.W, p.H];
        foreach (string cell in cells.Split(';'))
        {
            string[] parts = cell.Split(',');
            int cx = int.Parse(parts[0]), cy = int.Parse(parts[1]);
            for (int y = cy * 20; y < cy * 20 + 20 && y < p.H; y++)
                for (int x = cx * 20; x < cx * 20 + 20 && x < p.W; x++) allowed[x, y] = true;
        }
        int clipped = 0;
        for (int y = 0; y < p.H; y++)
            for (int x = 0; x < p.W; x++)
                if (!allowed[x, y] && p.Get(x, y).A > 0)
                {
                    p.Dot(x, y, Color.Transparent);
                    clipped++;
                }
        return clipped;
    }

    private static void Save(string id, string file, int w, int h, Action<Pixels> draw)
    {
        if (Directory.GetFiles(BackupRoot, id + "_*_原始.png").Length != 1)
            throw new InvalidOperationException("缺少备份，停止写入: " + id);
        Pixels p = new Pixels(w, h);
        draw(p);
        int clipped = ClipOutsideCells(p, id);
        string path = Path.Combine(ItemRoot, file + ".png");
        p.Save(path);
        Console.WriteLine(id + " " + file + " " + w + "x" + h + (clipped > 0 ? " clipped=" + clipped : ""));
    }

    private static void WoodenSpoon()
    {
        Save("179", "木勺", 40, 20, p =>
        {
            WoodLine(p, 10, 10, 35, 9, 3);
            p.Line(18, 8, 27, 8, WoodHi, 1); p.Line(25, 11, 32, 10, WoodDark, 1);
            p.Ellipse(7, 9, 6, 7, Wood, Outline);
            p.Ellipse(7, 9, 4, 5, WoodDark, WoodDark);
            p.Line(3, 7, 5, 4, WoodHi, 1); p.Line(3, 10, 4, 13, WoodLight, 1);
            p.Line(6, 12, 10, 12, Wood, 1); p.Dot(5, 8, WoodLight); p.Dot(35, 9, WoodHi);
        });
    }

    private static void BridgeBoards()
    {
        Save("211", "简易桥板", 60, 40, p =>
        {
            WoodLine(p, 11, 3, 11, 35, 4); WoodLine(p, 47, 3, 47, 35, 4);
            Point[][] boards = {
                Params(4,4, 53,3, 56,6, 55,11, 5,11, 3,9),
                Params(3,13, 54,12, 56,15, 55,19, 4,19, 2,17),
                Params(4,21, 55,20, 56,24, 54,27, 3,27, 2,24),
                Params(3,29, 54,28, 56,31, 55,35, 5,36, 2,33)
            };
            foreach (Point[] b in boards)
            {
                p.Poly(b, Wood, Outline);
                p.Line(b[0].X + 2, b[0].Y + 1, b[1].X - 2, b[1].Y + 1, WoodLight, 1);
                p.Line(b[4].X + 2, b[4].Y - 1, b[3].X - 2, b[3].Y - 1, WoodDark, 1);
            }
            int[] ys = {7, 16, 24, 32};
            foreach (int y in ys)
            {
                p.Dot(10, y, MetalOutline); p.Dot(47, y, MetalOutline);
                p.Line(18, y, 27, y - 1, WoodDark, 1); p.Line(31, y - 1, 38, y - 1, WoodHi, 1);
            }
            Knot(p, 38, 7); Knot(p, 17, 25);
        });
    }

    private static void StonePlatform()
    {
        Save("212", "石砌台", 40, 40, p =>
        {
            p.Poly(Params(3,12, 12,4, 30,3, 37,10, 36,27, 30,35, 11,36, 3,29), StoneDark, StoneOutline);
            p.Poly(Params(3,15, 12,19, 33,16, 36,27, 30,35, 11,36, 3,29), Stone, StoneOutline);
            p.Poly(Params(3,12, 12,4, 30,3, 37,10, 33,16, 12,19, 3,15), StoneLight, StoneOutline);
            p.Poly(Params(4,16, 12,20, 12,34, 5,29), StoneDark, StoneDark);
            p.Line(5,25, 12,28, StoneOutline, 1); p.Line(12,27, 34,24, StoneOutline, 1);
            p.Line(13,35, 29,33, StoneDark, 1); p.Line(20,19, 19,26, StoneOutline, 1);
            p.Line(28,17, 29,24, StoneOutline, 1); p.Line(9,28, 9,34, StoneOutline, 1);
            p.Line(25,26, 25,34, StoneOutline, 1); p.Line(11,9, 18,6, Stone, 1);
            p.Line(23,6, 30,7, Stone, 1); p.Line(16,13, 25,11, Stone, 1);
            p.Line(7,11, 12,7, MetalHi, 1); p.Dot(31,12, Stone); p.Dot(14,30, StoneLight);
        });
    }

    private static void ShortSpear()
    {
        Save("203", "木杆短矛", 20, 80, p =>
        {
            WoodLine(p, 10, 16, 10, 75, 3);
            p.Rect(7, 74, 7, 3, Outline); p.Rect(8, 74, 5, 2, WoodDark); p.Line(9, 74, 9, 75, WoodLight, 1);
            p.Poly(Params(10,2, 15,10, 13,16, 10,20, 7,16, 5,10), Metal, MetalOutline);
            p.Poly(Params(10,3, 10,16, 7,15, 6,10), MetalDark, MetalDark);
            p.Line(11,5, 13,10, MetalHi, 1); p.Line(11,12, 12,14, MetalLight, 1);
            p.Rect(7, 17, 7, 5, MetalOutline); p.Rect(8, 18, 5, 4, MetalDark); p.Line(9, 18, 9, 20, MetalLight, 1);
            for (int y = 22; y <= 27; y += 2) p.Line(7, y, 13, y + 1, Rope, 1);
            p.Line(9, 31, 9, 43, WoodHi, 1); p.Line(11, 48, 11, 61, WoodDark, 1); Knot(p, 9, 54);
        });
    }

    private static void Slingshot()
    {
        Save("189", "弹弓", 20, 40, p =>
        {
            WoodPath(p, Params(4,5, 7,14, 10,22, 10,37), 3);
            WoodPath(p, Params(16,5, 13,14, 10,22), 3);
            p.Line(4, 5, 16, 5, RopeDark, 1); p.Line(5, 4, 15, 4, RopeLight, 1);
            p.Rect(9, 4, 3, 3, Rope); p.Dot(10, 4, RopeLight);
            for (int y = 27; y <= 34; y += 2) p.Line(7, y, 12, y + 1, RopeDark, 1);
            p.Line(8, 36, 12, 36, WoodDark, 1); p.Dot(5, 8, WoodHi); p.Dot(14, 9, WoodHi);
        });
    }

    private static void ShortStaff()
    {
        Save("196", "短木杖", 40, 60, p =>
        {
            WoodPath(p, Params(20,11, 18,25, 20,39, 18,56), 7);
            WoodLine(p, 18, 25, 10, 19, 3);
            p.Ellipse(10, 18, 3, 3, Wood, Outline);
            p.Poly(Params(15,4, 22,2, 27,5, 29,10, 25,16, 19,18, 13,14, 12,8), Wood, Outline);
            p.Poly(Params(14,6, 18,4, 17,14, 14,13), WoodDark, WoodDark);
            p.Line(21,4, 25,6, WoodHi, 1); p.Line(24,8, 25,11, WoodLight, 1);
            p.Line(17,31, 18,37, WoodHi, 1); p.Line(20,43, 19,51, WoodDark, 1);
            Knot(p, 18, 21); Knot(p, 17, 45); p.Line(15,56, 21,56, Outline, 1);
        });
    }

    private static void Bow()
    {
        Save("186", "木弓", 40, 80, p =>
        {
            Point[] limb = Params(32,2, 25,10, 20,19, 14,25, 8,35, 6,42, 10,51, 17,58, 23,62, 28,71, 32,77);
            WoodPath(p, limb, 3);
            p.Line(32,3, 34,39, RopeLight, 1); p.Line(34,39, 32,77, RopeLight, 1);
            p.Dot(32, 2, WoodHi); p.Dot(32, 77, WoodHi);
            p.Line(5,37, 10,39, RopeDark, 2); p.Line(5,40, 10,42, Rope, 2); p.Line(6,43, 11,45, RopeDark, 1);
            p.Line(22,13, 19,17, WoodHi, 1); p.Line(24,65, 27,70, WoodHi, 1);
        });
    }

    private static void LongStaff()
    {
        Save("184", "长木杖", 20, 60, p =>
        {
            WoodPath(p, Params(10,5, 9,21, 11,38, 10,56), 4);
            p.Ellipse(10, 4, 4, 3, Wood, Outline); p.Line(8,2, 11,2, WoodHi, 1);
            p.Line(7,55, 13,55, Outline, 1); p.Line(8,57, 12,57, WoodDark, 1);
            p.Line(8,13, 8,23, WoodHi, 1); p.Line(12,32, 12,43, WoodDark, 1);
            Knot(p, 9, 25); Knot(p, 9, 46);
        });
    }

    private static void Arrow()
    {
        Save("22", "箭矢", 20, 60, p =>
        {
            WoodLine(p, 10, 12, 10, 53, 2);
            p.Poly(Params(10,2, 14,9, 12,9, 10,14, 8,9, 6,9), Metal, MetalOutline);
            p.Line(10,3, 10,10, MetalHi, 1); p.Line(7,8, 9,6, MetalDark, 1);
            p.Poly(Params(9,42, 4,46, 5,54, 9,51), Rope, RopeDark);
            p.Poly(Params(11,42, 16,46, 15,54, 11,51), RopeLight, RopeDark);
            p.Line(5,48, 9,46, RopeLight, 1); p.Line(11,47, 15,50, Rope, 1);
            p.Rect(8,54, 5, 3, Outline); p.Rect(9,54, 3, 2, WoodDark); p.Dot(10,57, WoodHi);
        });
    }

    private static void Club()
    {
        Save("38", "粗木棒", 20, 60, p =>
        {
            p.Poly(Params(7,3, 13,2, 16,7, 15,27, 13,34, 13,54, 11,58, 8,57, 7,53, 7,34, 5,28, 4,8), Wood, Outline);
            p.Poly(Params(5,8, 8,5, 8,31, 10,35, 9,54, 8,53, 7,34, 5,28), WoodDark, WoodDark);
            p.Line(11,5, 13,8, WoodHi, 1); p.Line(12,11, 12,23, WoodLight, 1);
            p.Line(10,37, 10,49, WoodHi, 1); Knot(p, 9, 17); Knot(p, 9, 42);
            p.Line(7,29, 14,29, WoodDark, 1); p.Line(8,55, 12,55, WoodLight, 1);
        });
    }

    private static void Cloak()
    {
        Save("101", "厚斗篷", 40, 80, p =>
        {
            p.Poly(Params(15,2, 25,2, 30,8, 29,15, 35,22, 37,46, 35,65, 38,75, 30,78, 20,76, 11,78, 2,75, 5,65, 3,46, 5,23, 11,15, 10,8), Cloth, ClothDark);
            p.Poly(Params(5,24, 12,19, 14,30, 11,51, 12,72, 5,75, 7,61, 5,44), ClothShade, ClothShade);
            p.Poly(Params(27,19, 34,24, 35,45, 32,65, 35,74, 28,76, 25,54), ClothShade, ClothShade);
            p.Poly(Params(14,16, 26,16, 29,23, 24,29, 16,29, 10,23), ClothLight, ClothDark);
            p.Poly(Params(14,5, 25,5, 27,10, 24,17, 16,17, 12,11), ClothShade, ClothDark);
            p.Poly(Params(16,7, 24,7, 24,12, 21,15, 17,14, 15,11), ClothDark, ClothDark);
            p.Line(18,30, 16,53, ClothLight, 2); p.Line(16,55, 15,71, ClothLight, 1);
            p.Line(23,30, 24,52, ClothDark, 2); p.Line(24,55, 26,72, ClothDark, 1);
            p.Line(9,26, 14,29, ClothLight, 1); p.Line(27,28, 32,25, ClothLight, 1);
            p.Line(7,73, 12,75, ClothLight, 1); p.Line(28,75, 34,73, ClothLight, 1);
        });
    }

    private static void Screwdriver()
    {
        Save("202", "螺丝起子类小工具", 60, 20, p =>
        {
            MetalLine(p, 18, 10, 54, 10, 3);
            p.Poly(Params(52,7, 57,8, 57,12, 52,13), Metal, MetalOutline); p.Line(54,8, 56,8, MetalHi, 1);
            p.Poly(Params(3,6, 7,4, 17,5, 22,8, 22,12, 17,15, 7,16, 3,13), Wood, Outline);
            p.Poly(Params(4,11, 18,11, 21,9, 22,12, 17,15, 7,16, 3,13), WoodDark, WoodDark);
            p.Line(7,6, 16,6, WoodHi, 1); p.Line(8,7, 8,13, Outline, 1); p.Line(12,6, 12,14, WoodDark, 1);
            p.Line(16,7, 16,13, Outline, 1); p.Line(5,7, 5,11, WoodLight, 1);
        });
    }

    private static void OldKnife()
    {
        Save("200", "旧铁短刀", 60, 20, p =>
        {
            p.Poly(Params(2,10, 8,5, 30,4, 38,7, 37,12, 12,14, 6,13), Metal, MetalOutline);
            p.Poly(Params(4,9, 10,6, 30,5, 36,7, 14,9), MetalDark, MetalDark);
            p.Line(7,12, 30,12, MetalHi, 1); p.Line(12,13, 22,13, MetalLight, 1);
            p.Dot(18, 12, MetalOutline); p.Dot(28, 12, MetalOutline);
            p.Poly(Params(35,6, 53,5, 58,8, 56,13, 36,13), WoodDark, Outline);
            p.Line(38,7, 52,6, Wood, 1); p.Line(39,11, 54,11, Wood, 1);
            p.Dot(43, 9, MetalLight); p.Dot(51, 8, MetalLight); p.Rect(34,6, 3, 8, MetalOutline);
        });
    }

    private static void SmallHammer()
    {
        Save("201", "小锤", 20, 40, p =>
        {
            WoodLine(p, 10, 10, 10, 36, 3);
            p.Poly(Params(2,5, 6,3, 16,4, 18,7, 16,11, 6,12, 2,10), Metal, MetalOutline);
            p.Poly(Params(3,8, 17,8, 16,11, 6,12, 2,10), MetalDark, MetalDark);
            p.Line(6,4, 14,5, MetalHi, 1); p.Rect(1,6, 3, 5, MetalOutline); p.Line(2,6, 2,9, MetalLight, 1);
            for (int y = 26; y <= 33; y += 2) p.Line(7, y, 12, y + 1, RopeDark, 1);
            p.Line(8,36, 12,36, Outline, 1); p.Dot(10,38, WoodLight);
        });
    }

    private static void HiveScraper()
    {
        Save("198", "蜂箱刮刀", 60, 20, p =>
        {
            p.Poly(Params(2,4, 19,4, 27,8, 25,13, 18,15, 2,15), Metal, MetalOutline);
            p.Poly(Params(3,11, 24,10, 25,13, 18,15, 2,15), MetalDark, MetalDark);
            p.Line(3,5, 17,5, MetalHi, 1); p.Line(3,13, 16,13, MetalLight, 1);
            p.Poly(Params(23,6, 51,5, 57,7, 58,11, 54,15, 25,14), Wood, Outline);
            p.Line(28,7, 50,6, WoodHi, 1); p.Line(29,12, 53,12, WoodDark, 1);
            p.Dot(32, 9, MetalLight); p.Dot(46, 9, MetalLight); p.Line(54,7, 55,12, WoodDark, 1);
        });
    }

    private static void BigStoneHammer()
    {
        Save("199", "大石锤", 40, 60, p =>
        {
            WoodLine(p, 21, 18, 18, 55, 4);
            p.Poly(Params(4,7, 10,3, 31,4, 37,9, 35,18, 29,23, 9,22, 2,17), Stone, StoneOutline);
            p.Poly(Params(3,13, 11,16, 34,13, 35,18, 29,23, 9,22, 2,17), StoneDark, StoneDark);
            p.Line(10,5, 29,6, StoneLight, 2); p.Line(7,9, 15,8, MetalHi, 1);
            p.Line(15,11, 19,14, StoneOutline, 1); p.Line(19,14, 23,12, StoneOutline, 1);
            p.Dot(29, 17, StoneLight); p.Dot(11, 19, Stone);
            p.Line(15,53, 21,54, Outline, 1); p.Line(16,55, 20,57, WoodDark, 1); Knot(p, 17, 40);
        });
    }

    private static void BigWoodenMallet()
    {
        Save("195", "大木槌", 40, 60, p =>
        {
            WoodLine(p, 20, 18, 20, 56, 4);
            p.Poly(Params(6,3, 31,3, 37,8, 36,16, 31,22, 7,22, 2,17, 3,8), Wood, Outline);
            p.Poly(Params(3,13, 9,16, 33,14, 36,12, 36,16, 31,22, 7,22, 2,17), WoodDark, WoodDark);
            p.Ellipse(7, 12, 5, 8, WoodDark, Outline); p.Ellipse(7, 12, 2, 5, Wood, WoodDark);
            p.Line(12,5, 29,5, WoodHi, 1); p.Line(15,8, 32,8, WoodLight, 1);
            p.Line(14,11, 14,18, WoodDark, 1); p.Line(29,10, 29,18, WoodDark, 1);
            p.Line(17,16, 24,16, WoodHi, 1); Knot(p, 22, 9); p.Line(17,56, 23,56, Outline, 1);
        });
    }

    private static void SmallStoneKnife()
    {
        Save("192", "小石刀", 40, 20, p =>
        {
            p.Poly(Params(2,10, 7,5, 18,3, 25,7, 22,13, 9,16, 5,14), Stone, StoneOutline);
            p.Poly(Params(3,10, 10,9, 22,6, 25,7, 18,9, 8,13), StoneLight, StoneLight);
            p.Line(6,14, 18,13, StoneDark, 1); p.Dot(12, 12, StoneOutline); p.Dot(17, 6, MetalHi);
            p.Poly(Params(21,7, 35,5, 38,8, 37,13, 22,13), WoodDark, Outline);
            p.Line(24,8, 34,7, Wood, 1); p.Line(25,11, 35,11, WoodLight, 1);
            p.Line(25,6, 27,13, Rope, 1); p.Line(29,6, 31,12, RopeDark, 1);
        });
    }

    private static void Hoe()
    {
        Save("197", "锄头", 40, 80, p =>
        {
            WoodLine(p, 20, 16, 20, 76, 4);
            p.Poly(Params(3,4, 34,3, 37,7, 34,15, 23,17, 20,21, 17,18, 7,16, 3,12), Metal, MetalOutline);
            p.Poly(Params(4,11, 18,12, 22,15, 34,11, 34,15, 23,17, 20,21, 17,18, 7,16, 3,12), MetalDark, MetalDark);
            p.Line(7,5, 31,4, MetalHi, 1); p.Line(8,14, 16,15, MetalLight, 1); p.Line(25,15, 32,13, MetalLight, 1);
            p.Rect(17,14, 7, 7, MetalOutline); p.Rect(18,15, 5, 5, MetalDark); p.Line(19,15, 19,18, MetalLight, 1);
            p.Line(18,27, 18,43, WoodHi, 1); p.Line(22,49, 22,63, WoodDark, 1); Knot(p, 19, 53);
            p.Line(17,76, 23,76, Outline, 1); p.Line(18,77, 22,77, WoodDark, 1);
        });
    }

    private static void SimpleCrowbar()
    {
        Save("100", "简易撬棍", 80, 40, p =>
        {
            MetalLine(p, 5, 7, 73, 7, 3);
            p.Poly(Params(2,4, 8,5, 8,10, 2,12), Metal, MetalOutline); p.Line(3,5, 3,10, MetalHi, 1);
            p.Poly(Params(71,5, 77,3, 78,6, 74,10), Metal, MetalOutline); p.Line(75,4, 77,4, MetalHi, 1);
            MetalPath(p, Params(48,8, 47,23, 49,31, 53,35, 57,34), 3);
            p.Line(53,35, 54,30, MetalOutline, 1); p.Line(54,35, 58,31, MetalOutline, 1);
            p.Line(54,33, 56,32, MetalHi, 1); p.Line(16,6, 34,6, MetalHi, 1); p.Line(57,8, 67,8, MetalDark, 1);
        });
    }

    private static void OldTool()
    {
        Save("99", "旧工具", 20, 40, p =>
        {
            WoodLine(p, 10, 10, 10, 37, 3);
            p.Poly(Params(3,5, 9,3, 17,4, 18,9, 14,13, 8,11, 3,13, 1,9), MetalDark, MetalOutline);
            p.Poly(Params(10,4, 17,5, 17,8, 13,11, 9,10), Metal, Metal);
            p.Line(11,4, 16,5, MetalLight, 1); p.Line(3,11, 7,10, MetalLight, 1);
            p.Dot(5, 6, WoodDark); p.Dot(14, 9, Outline); p.Dot(7, 9, WoodDark);
            p.Line(8,27, 12,28, RopeDark, 1); p.Line(8,30, 12,31, Rope, 1); p.Line(8,37, 12,37, Outline, 1);
        });
    }

    private static void WoodenShovel()
    {
        Save("193", "小木铲", 40, 60, p =>
        {
            WoodLine(p, 20, 4, 20, 40, 4);
            p.Ellipse(20, 4, 4, 3, Wood, Outline); p.Line(18,2, 21,2, WoodHi, 1);
            p.Poly(Params(11,35, 29,35, 32,43, 28,53, 20,58, 12,53, 8,43), Wood, Outline);
            p.Poly(Params(9,42, 15,45, 20,55, 20,58, 12,53), WoodDark, WoodDark);
            p.Line(15,38, 25,38, WoodHi, 1); p.Line(20,39, 20,52, WoodLight, 2);
            p.Line(13,47, 16,52, WoodLight, 1); p.Line(25,46, 24,51, WoodDark, 1);
            p.Rect(16,33, 9, 6, Outline); p.Rect(17,34, 7, 4, WoodDark); p.Line(18,34, 22,34, WoodLight, 1);
        });
    }

    private static void Ladder()
    {
        Save("170", "木梯", 40, 80, p =>
        {
            WoodLine(p, 7, 3, 7, 76, 4); WoodLine(p, 31, 3, 31, 76, 4);
            int[] ys = {10, 22, 34, 46, 58, 70};
            foreach (int y in ys)
            {
                WoodLine(p, 8, y, 30, y, 3);
                p.Line(11, y - 1, 26, y - 1, WoodHi, 1);
                p.Dot(7, y, Outline); p.Dot(31, y, Outline);
            }
            p.Line(5,15, 5,27, WoodDark, 1); p.Line(29,40, 29,53, WoodHi, 1);
            Knot(p, 6, 53); Knot(p, 30, 16); p.Line(4,77, 10,77, Outline, 1); p.Line(28,77, 34,77, Outline, 1);
        });
    }

    private static void StoneAxe()
    {
        Save("161", "石斧", 40, 80, p =>
        {
            WoodPath(p, Params(15,14, 13,43, 12,76), 4);
            p.Poly(Params(12,6, 24,2, 36,5, 38,12, 32,23, 20,26, 15,19, 8,17), Stone, StoneOutline);
            p.Poly(Params(22,4, 35,6, 36,12, 31,20, 24,22, 28,13), StoneLight, StoneLight);
            p.Poly(Params(3,8, 14,7, 17,12, 14,18, 2,17), StoneDark, StoneOutline);
            p.Line(25,5, 33,7, MetalHi, 1); p.Line(32,14, 28,20, StoneDark, 1);
            p.Line(15,10, 19,14, StoneOutline, 1); p.Dot(9, 13, StoneLight);
            for (int y = 19; y <= 27; y += 2) p.Line(10, y, 18, y + 1, Rope, 1);
            p.Line(18,35, 17,47, WoodHi, 1); p.Line(10,57, 10,68, WoodDark, 1);
            p.Line(9,76, 15,76, Outline, 1); p.Line(10,77, 14,77, WoodDark, 1);
        });
    }

    private static void StonePick()
    {
        Save("162", "石镐", 60, 60, p =>
        {
            WoodLine(p, 30, 14, 30, 56, 4);
            p.Poly(Params(2,9, 10,4, 23,3, 30,7, 37,3, 50,4, 58,9, 51,8, 42,10, 35,15, 30,17, 25,14, 18,10, 9,8), Stone, StoneOutline);
            p.Poly(Params(4,8, 12,5, 22,5, 29,9, 38,5, 49,5, 54,8, 42,8, 34,12, 30,14, 25,11, 17,8, 9,7), StoneLight, StoneLight);
            p.Line(3,10, 17,11, StoneDark, 1); p.Line(43,11, 56,10, StoneDark, 1);
            p.Rect(25,12, 11, 8, MetalOutline); p.Rect(27,13, 7, 6, MetalDark); p.Line(28,13, 32,13, MetalLight, 1);
            p.Line(28,27, 28,39, WoodHi, 1); p.Line(32,41, 32,51, WoodDark, 1); Knot(p, 29, 35);
            p.Line(27,56, 33,56, Outline, 1); p.Line(28,57, 32,57, WoodDark, 1);
        });
    }

    private static void Sickle()
    {
        Save("165", "小镰刀", 60, 60, p =>
        {
            WoodLine(p, 50, 14, 50, 56, 4);
            p.Poly(Params(2,12, 8,6, 20,2, 37,2, 51,6, 56,12, 53,17, 47,11, 35,8, 22,9, 12,14, 6,18), Metal, MetalOutline);
            p.Poly(Params(3,11, 10,6, 21,3, 36,3, 49,6, 52,9, 46,8, 35,6, 20,7, 10,12, 6,15), MetalLight, MetalLight);
            p.Line(7,17, 14,13, MetalHi, 1); p.Line(19,10, 31,9, MetalHi, 1); p.Line(42,10, 49,13, MetalDark, 1);
            p.Rect(46,13, 9, 7, MetalOutline); p.Rect(48,14, 5, 5, MetalDark);
            for (int y = 39; y <= 49; y += 2) p.Line(47, y, 53, y + 1, RopeDark, 1);
            p.Line(47,56, 53,56, Outline, 1); p.Line(48,57, 52,57, WoodDark, 1);
        });
    }

    private static void StoneKnife()
    {
        Save("164", "石刀", 60, 20, p =>
        {
            p.Poly(Params(2,10, 10,4, 30,3, 39,7, 36,14, 13,16, 6,14), Stone, StoneOutline);
            p.Poly(Params(4,9, 11,5, 29,4, 36,7, 28,8, 13,12, 7,12), StoneLight, StoneLight);
            p.Line(8,14, 29,13, StoneDark, 1); p.Line(14,15, 24,15, MetalHi, 1);
            p.Dot(19, 10, StoneOutline); p.Dot(27, 6, Stone); p.Dot(10, 12, Stone);
            p.Poly(Params(35,6, 53,5, 58,8, 57,13, 37,14), WoodDark, Outline);
            p.Line(39,7, 52,6, Wood, 1); p.Line(40,11, 54,11, WoodLight, 1);
            p.Line(40,6, 42,13, Rope, 1); p.Line(45,6, 47,12, RopeDark, 1); p.Dot(52, 9, MetalLight);
        });
    }

    private static void MedicineHoe()
    {
        Save("166", "药锄", 60, 20, p =>
        {
            WoodLine(p, 15, 10, 56, 10, 3);
            p.Poly(Params(5,2, 14,3, 18,7, 16,14, 10,18, 3,16, 2,11), Metal, MetalOutline);
            p.Poly(Params(3,11, 10,12, 16,8, 16,14, 10,18, 3,16, 2,11), MetalDark, MetalDark);
            p.Line(6,3, 13,4, MetalHi, 1); p.Line(4,15, 9,16, MetalLight, 1);
            p.Rect(14,7, 8, 7, MetalOutline); p.Rect(16,8, 5, 5, MetalDark); p.Line(17,8, 19,8, MetalLight, 1);
            p.Line(26,8, 43,8, WoodHi, 1); p.Line(34,12, 48,12, WoodDark, 1); Knot(p, 39, 9);
            p.Line(55,7, 58,9, Outline, 1); p.Line(55,13, 58,11, Outline, 1);
        });
    }

    private static void Crowbar()
    {
        Save("169", "撬棍", 20, 60, p =>
        {
            MetalPath(p, Params(10,53, 10,12, 9,6, 12,3, 16,4, 17,8), 3);
            p.Poly(Params(7,51, 13,51, 14,56, 11,58, 7,57, 6,54), Metal, MetalOutline);
            p.Line(8,53, 8,56, MetalHi, 1); p.Line(11,4, 14,4, MetalHi, 1);
            p.Line(9,18, 9,37, MetalHi, 1); p.Line(12,28, 12,43, MetalDark, 1);
            p.Dot(16, 7, MetalLight); p.Dot(11, 47, MetalOutline);
        });
    }

    private static void BugNet()
    {
        Save("168", "捕虫网", 20, 40, p =>
        {
            WoodLine(p, 10, 20, 10, 37, 3);
            p.Path(Params(3,9, 4,17, 7,22, 10,24, 14,21, 17,15, 17,9), RopeDark, 1);
            p.Line(5,13, 8,21, Rope, 1); p.Line(9,14, 10,23, Rope, 1); p.Line(13,13, 12,22, Rope, 1); p.Line(16,12, 14,19, Rope, 1);
            p.Line(4,15, 16,15, Rope, 1); p.Line(6,19, 14,19, RopeLight, 1); p.Line(8,22, 12,22, Rope, 1);
            p.Line(5,6, 5,13, Rope, 1); p.Line(10,4, 10,15, Rope, 1); p.Line(15,6, 15,13, Rope, 1);
            p.Line(4,8, 16,8, RopeLight, 1); p.Line(4,12, 16,12, Rope, 1);
            p.Ellipse(10, 9, 8, 7, Wood, Outline);
            p.Ellipse(10, 9, 6, 5, Color.Transparent, Color.Transparent);
            p.Line(5,5, 9,3, WoodHi, 1); p.Line(14,5, 16,8, WoodLight, 1);
            p.Line(7,14, 13,14, RopeDark, 1); p.Line(8,16, 12,16, Rope, 1);
            p.Line(8,29, 12,30, RopeDark, 1); p.Line(8,32, 12,33, Rope, 1); p.Line(8,38, 12,38, Outline, 1);
        });
    }

    private static void FishingRod()
    {
        Save("167", "钓竿", 60, 60, p =>
        {
            Point[] rod = Params(52,3, 43,17, 36,27, 27,35, 20,39, 19,40, 7,55);
            WoodPath(p, rod, 3);
            p.Line(52,4, 56,18, MetalLight, 1); p.Line(56,18, 55,37, MetalLight, 1); p.Line(55,37, 52,50, MetalLight, 1);
            p.Path(Params(52,50, 55,54, 54,57, 50,57, 48,54), MetalOutline, 1);
            p.Line(52,51, 53,54, MetalHi, 1); p.Dot(49, 54, MetalLight);
            p.Ellipse(33,30, 4, 4, MetalDark, MetalOutline); p.Ellipse(33,30, 2, 2, Metal, MetalDark);
            p.Line(34,33, 38,35, MetalOutline, 1); p.Dot(39,35, MetalLight);
            p.Line(15,45, 11,49, WoodHi, 1); p.Line(12,48, 16,51, RopeDark, 1); p.Line(9,51, 13,54, Rope, 1);
            p.Dot(52,3, WoodHi); p.Dot(7,55, Outline);
        });
    }

    private static void VerifyOne(string id, string file, int expectedW, int expectedH)
    {
        string path = Path.Combine(ItemRoot, file + ".png");
        using (MemoryStream ms = new MemoryStream(File.ReadAllBytes(path)))
        using (Bitmap bmp = new Bitmap(ms))
        {
            string cells = AllowedCells(id);
            int pixels = 0, outside = 0, partial = 0;
            for (int y = 0; y < bmp.Height; y++)
                for (int x = 0; x < bmp.Width; x++)
                {
                    Color c = bmp.GetPixel(x, y);
                    if (c.A == 0) continue;
                    pixels++;
                    if (c.A != 255) partial++;
                    if (cells == null) continue;
                    bool allowed = false;
                    foreach (string cell in cells.Split(';'))
                    {
                        string[] parts = cell.Split(',');
                        if (x / 20 == int.Parse(parts[0]) && y / 20 == int.Parse(parts[1])) allowed = true;
                    }
                    if (!allowed) outside++;
                }
            bool sizeOk = bmp.Width == expectedW && bmp.Height == expectedH;
            Console.WriteLine(id + " " + file + " size=" + bmp.Width + "x" + bmp.Height + " sizeOK=" + sizeOk + " outside=" + outside + " pixels=" + pixels + " partial=" + partial);
            if (!sizeOk || outside != 0 || pixels == 0 || partial != 0) throw new InvalidOperationException("复核失败: " + id);
        }
    }

    private static void Verify()
    {
        VerifyOne("179", "木勺", 40, 20); VerifyOne("211", "简易桥板", 60, 40); VerifyOne("212", "石砌台", 40, 40);
        VerifyOne("203", "木杆短矛", 20, 80); VerifyOne("189", "弹弓", 20, 40); VerifyOne("196", "短木杖", 40, 60);
        VerifyOne("186", "木弓", 40, 80); VerifyOne("184", "长木杖", 20, 60); VerifyOne("22", "箭矢", 20, 60);
        VerifyOne("38", "粗木棒", 20, 60); VerifyOne("101", "厚斗篷", 40, 80); VerifyOne("202", "螺丝起子类小工具", 60, 20);
        VerifyOne("200", "旧铁短刀", 60, 20); VerifyOne("201", "小锤", 20, 40); VerifyOne("198", "蜂箱刮刀", 60, 20);
        VerifyOne("199", "大石锤", 40, 60); VerifyOne("195", "大木槌", 40, 60); VerifyOne("192", "小石刀", 40, 20);
        VerifyOne("197", "锄头", 40, 80); VerifyOne("100", "简易撬棍", 80, 40); VerifyOne("99", "旧工具", 20, 40);
        VerifyOne("193", "小木铲", 40, 60); VerifyOne("170", "木梯", 40, 80); VerifyOne("161", "石斧", 40, 80);
        VerifyOne("162", "石镐", 60, 60); VerifyOne("165", "小镰刀", 60, 60); VerifyOne("164", "石刀", 60, 20);
        VerifyOne("166", "药锄", 60, 20); VerifyOne("169", "撬棍", 20, 60); VerifyOne("168", "捕虫网", 20, 40);
        VerifyOne("167", "钓竿", 60, 60);
        Console.WriteLine("QUEUE31_VERIFY_COMPLETE");
    }

    private static void Main(string[] args)
    {
        if (args.Length == 1 && args[0] == "verify") { Verify(); return; }
        WoodenSpoon(); BridgeBoards(); StonePlatform(); ShortSpear(); Slingshot(); ShortStaff(); Bow(); LongStaff();
        Arrow(); Club(); Cloak(); Screwdriver(); OldKnife(); SmallHammer(); HiveScraper(); BigStoneHammer();
        BigWoodenMallet(); SmallStoneKnife(); Hoe(); SimpleCrowbar(); OldTool(); WoodenShovel(); Ladder(); StoneAxe();
        StonePick(); Sickle(); StoneKnife(); MedicineHoe(); Crowbar(); BugNet(); FishingRod();
        Console.WriteLine("QUEUE31_COMPLETE");
    }
}
