using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

class RefineProps20261217
{
    static readonly string Root = @"c:\Users\Lenovo\Desktop\场景";
    static readonly string ItemRoot = Path.Combine(Root, "道具");
    static readonly string OriginalRoot = Path.Combine(Root, @"备份\道具排队修改_20261217");
    static readonly string SessionBackupRoot = Path.Combine(Root, @"备份\道具精修_20261217_修改前");

    class Item
    {
        public string Id, Relative, BackupName;
        public int W, H;
        public Item(string id, string relative, string backupName, int w, int h)
        { Id = id; Relative = relative; BackupName = backupName; W = w; H = h; }
        public string Path { get { return System.IO.Path.Combine(ItemRoot, Relative); } }
        public string OriginalPath { get { return System.IO.Path.Combine(OriginalRoot, BackupName + "_原始.png"); } }
        public string SessionPath { get { return System.IO.Path.Combine(SessionBackupRoot, Id + "_" + System.IO.Path.GetFileName(Relative)); } }
    }

    static readonly Dictionary<string, Item> Items = new Dictionary<string, Item>
    {
        {"13", new Item("13", @"成品\林径简图.png", "林径简图", 40, 20)},
        {"15", new Item("15", @"成品\路标木牌.png", "路标木牌", 60, 80)},
        {"14", new Item("14", @"成品\普通草药.png", "普通草药", 20, 40)},
        {"50", new Item("50", @"成品\完整草药.png", "完整草药", 20, 40)},
        {"32", new Item("32", @"成品\祛湿草药.png", "祛湿草药", 20, 40)},
        {"29", new Item("29", @"成品\水草.png", "水草", 20, 40)},
        {"110", new Item("110", @"成品\纤维草.png", "纤维草", 20, 60)},
        {"112", new Item("112", @"成品\芦苇.png", "芦苇", 20, 40)},
        {"35", new Item("35", @"成品\硬木.png", "硬木", 60, 40)},
        {"75", new Item("75", @"成品\原木.png", "原木", 20, 40)},
        {"108", new Item("108", @"成品\树皮.png", "树皮", 20, 40)},
        {"182", new Item("182", @"成品\木棍.png", "木棍", 20, 20)},
        {"183", new Item("183", @"待改\短木棒.png", "短木棒", 20, 40)},
        {"42", new Item("42", @"成品\坚韧弓弦.png", "坚韧弓弦", 20, 40)},
        {"181", new Item("181", @"成品\绷带.png", "绷带", 20, 20)},
        {"214", new Item("214", @"成品\碎布_大.png", "碎布_大", 40, 40)},
        {"128", new Item("128", @"成品\骨片.png", "骨片", 20, 20)},
        {"20", new Item("20", @"成品\轻质皮条.png", "轻质皮条", 40, 20)},
        {"73", new Item("73", @"成品\厚皮革.png", "厚皮革", 40, 40)},
        {"8", new Item("8", @"成品\常见小零件.png", "常见小零件", 20, 20)},
        {"137", new Item("137", @"成品\纸张.png", "纸张", 40, 20)}
    };

    static Color C(int r, int g, int b) { return Color.FromArgb(255, r, g, b); }
    static readonly Color Clear = Color.FromArgb(0, 0, 0, 0);

    static Bitmap New(int w, int h)
    {
        Bitmap b = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(b)) g.Clear(Clear);
        return b;
    }

    static Bitmap Load(string path)
    {
        using (Bitmap b = new Bitmap(new MemoryStream(File.ReadAllBytes(path))))
            return new Bitmap(b);
    }

    static void Save(Bitmap b, string path)
    {
        string temp = path + ".refine-tmp.png";
        b.Save(temp, ImageFormat.Png);
        File.Copy(temp, path, true);
        File.Delete(temp);
    }

    static void P(Bitmap b, int x, int y, Color c)
    {
        if (x >= 0 && y >= 0 && x < b.Width && y < b.Height) b.SetPixel(x, y, c);
    }

    static void PI(Bitmap b, int x, int y, Color c)
    {
        if (x >= 0 && y >= 0 && x < b.Width && y < b.Height && b.GetPixel(x, y).A >= 96) b.SetPixel(x, y, c);
    }

    static void Line(Bitmap b, int x0, int y0, int x1, int y1, Color c)
    {
        int dx = Math.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1;
        int dy = -Math.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1;
        int err = dx + dy;
        while (true)
        {
            P(b, x0, y0, c);
            if (x0 == x1 && y0 == y1) break;
            int e2 = 2 * err;
            if (e2 >= dy) { err += dy; x0 += sx; }
            if (e2 <= dx) { err += dx; y0 += sy; }
        }
    }

    static void LI(Bitmap b, int x0, int y0, int x1, int y1, Color c)
    {
        int dx = Math.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1;
        int dy = -Math.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1;
        int err = dx + dy;
        while (true)
        {
            PI(b, x0, y0, c);
            if (x0 == x1 && y0 == y1) break;
            int e2 = 2 * err;
            if (e2 >= dy) { err += dy; x0 += sx; }
            if (e2 <= dx) { err += dx; y0 += sy; }
        }
    }

    static Point[] Points(params int[] values)
    {
        Point[] p = new Point[values.Length / 2];
        for (int i = 0; i < p.Length; i++) p[i] = new Point(values[i * 2], values[i * 2 + 1]);
        return p;
    }

    static void Poly(Bitmap b, Point[] points, Color fill)
    {
        int minY = b.Height - 1, maxY = 0;
        foreach (Point p in points) { minY = Math.Min(minY, p.Y); maxY = Math.Max(maxY, p.Y); }
        for (int y = Math.Max(0, minY); y <= Math.Min(b.Height - 1, maxY); y++)
        {
            List<int> xs = new List<int>();
            for (int i = 0; i < points.Length; i++)
            {
                Point a = points[i], d = points[(i + 1) % points.Length];
                if ((a.Y <= y && d.Y > y) || (d.Y <= y && a.Y > y))
                    xs.Add(a.X + (y - a.Y) * (d.X - a.X) / (d.Y - a.Y));
            }
            xs.Sort();
            for (int i = 0; i + 1 < xs.Count; i += 2)
                for (int x = Math.Max(0, xs[i]); x <= Math.Min(b.Width - 1, xs[i + 1]); x++) P(b, x, y, fill);
        }
    }

    static void OutlinePoly(Bitmap b, Point[] points, Color c)
    {
        for (int i = 0; i < points.Length; i++)
        {
            Point a = points[i], d = points[(i + 1) % points.Length];
            Line(b, a.X, a.Y, d.X, d.Y, c);
        }
    }

    static Bitmap Copy(Bitmap source)
    {
        Bitmap b = New(source.Width, source.Height);
        for (int y = 0; y < source.Height; y++) for (int x = 0; x < source.Width; x++) b.SetPixel(x, y, source.GetPixel(x, y));
        return b;
    }

    static Bitmap Crop(Bitmap source)
    {
        int minX = source.Width, minY = source.Height, maxX = -1, maxY = -1;
        for (int y = 0; y < source.Height; y++) for (int x = 0; x < source.Width; x++)
            if (source.GetPixel(x, y).A >= 96)
            { minX = Math.Min(minX, x); minY = Math.Min(minY, y); maxX = Math.Max(maxX, x); maxY = Math.Max(maxY, y); }
        if (maxX < 0) throw new Exception("Empty sprite");
        Bitmap b = New(maxX - minX + 1, maxY - minY + 1);
        for (int y = 0; y < b.Height; y++) for (int x = 0; x < b.Width; x++) b.SetPixel(x, y, source.GetPixel(minX + x, minY + y));
        return b;
    }

    static void Blit(Bitmap source, Bitmap dest, int dx, int dy)
    {
        for (int y = 0; y < source.Height; y++) for (int x = 0; x < source.Width; x++) P(dest, dx + x, dy + y, source.GetPixel(x, y));
    }

    static void Fit(Bitmap source, Bitmap dest, int dx, int dy, int w, int h)
    {
        using (Bitmap crop = Crop(source))
        {
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                Color c = crop.GetPixel(Math.Min(crop.Width - 1, x * crop.Width / w), Math.Min(crop.Height - 1, y * crop.Height / h));
                P(dest, dx + x, dy + y, c.A < 96 ? Clear : Color.FromArgb(255, c.R, c.G, c.B));
            }
        }
    }

    static Bitmap Rotate(Bitmap source, double degrees)
    {
        double a = degrees * Math.PI / 180.0, cos = Math.Cos(a), sin = Math.Sin(a);
        int w = (int)Math.Ceiling(Math.Abs(source.Width * cos) + Math.Abs(source.Height * sin)) + 2;
        int h = (int)Math.Ceiling(Math.Abs(source.Width * sin) + Math.Abs(source.Height * cos)) + 2;
        Bitmap b = New(w, h);
        double scx = (source.Width - 1) / 2.0, scy = (source.Height - 1) / 2.0;
        double dcx = (w - 1) / 2.0, dcy = (h - 1) / 2.0;
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
        {
            double dx = x - dcx, dy = y - dcy;
            int sx = (int)Math.Round(cos * dx + sin * dy + scx);
            int sy = (int)Math.Round(-sin * dx + cos * dy + scy);
            if (sx >= 0 && sy >= 0 && sx < source.Width && sy < source.Height) b.SetPixel(x, y, source.GetPixel(sx, sy));
        }
        return b;
    }

    static int Dist(Color a, Color b)
    { int r = a.R - b.R, g = a.G - b.G, d = a.B - b.B; return r * r + g * g + d * d; }

    static void Crisp(Bitmap b, int maxColors)
    {
        Dictionary<int, int> counts = new Dictionary<int, int>();
        Dictionary<int, Color> colors = new Dictionary<int, Color>();
        int darkest = 0, lightest = 0, dl = Int32.MaxValue, ll = -1;
        for (int y = 0; y < b.Height; y++) for (int x = 0; x < b.Width; x++)
        {
            Color c = b.GetPixel(x, y); if (c.A < 96) continue;
            int key = (c.R << 16) | (c.G << 8) | c.B;
            counts[key] = counts.ContainsKey(key) ? counts[key] + 1 : 1; colors[key] = c;
            int l = c.R + c.G + c.B;
            if (l < dl) { dl = l; darkest = key; }
            if (l > ll) { ll = l; lightest = key; }
        }
        List<int> palette = new List<int>(); palette.Add(darkest); if (lightest != darkest) palette.Add(lightest);
        List<KeyValuePair<int, int>> sorted = new List<KeyValuePair<int, int>>(counts); sorted.Sort(delegate(KeyValuePair<int, int> a, KeyValuePair<int, int> d) { return d.Value.CompareTo(a.Value); });
        foreach (KeyValuePair<int, int> pair in sorted)
        {
            if (palette.Count >= maxColors) break;
            bool unique = true; foreach (int old in palette) if (Dist(colors[old], colors[pair.Key]) < 28 * 28) { unique = false; break; }
            if (unique) palette.Add(pair.Key);
        }
        for (int y = 0; y < b.Height; y++) for (int x = 0; x < b.Width; x++)
        {
            Color c = b.GetPixel(x, y); if (c.A < 96) { b.SetPixel(x, y, Clear); continue; }
            int best = palette[0], distance = Int32.MaxValue;
            foreach (int key in palette) { int d = Dist(c, colors[key]); if (d < distance) { distance = d; best = key; } }
            b.SetPixel(x, y, colors[best]);
        }
    }

    static void RecolorLuma(Bitmap b, Color[] palette)
    {
        int min = 765, max = 0;
        for (int y = 0; y < b.Height; y++) for (int x = 0; x < b.Width; x++)
        { Color c = b.GetPixel(x, y); if (c.A >= 96) { int l = c.R + c.G + c.B; min = Math.Min(min, l); max = Math.Max(max, l); } }
        for (int y = 0; y < b.Height; y++) for (int x = 0; x < b.Width; x++)
        {
            Color c = b.GetPixel(x, y); if (c.A < 96) { b.SetPixel(x, y, Clear); continue; }
            int l = c.R + c.G + c.B, index = max == min ? palette.Length / 2 : (l - min) * (palette.Length - 1) / (max - min);
            b.SetPixel(x, y, palette[Math.Max(0, Math.Min(palette.Length - 1, index))]);
        }
    }

    static void Outline(Bitmap b, Color c)
    {
        using (Bitmap copy = Copy(b))
            for (int y = 0; y < b.Height; y++) for (int x = 0; x < b.Width; x++)
            {
                if (copy.GetPixel(x, y).A < 96) continue;
                bool edge = x == 0 || y == 0 || x == b.Width - 1 || y == b.Height - 1 || copy.GetPixel(x - 1, y).A < 96 || copy.GetPixel(x + 1, y).A < 96 || copy.GetPixel(x, y - 1).A < 96 || copy.GetPixel(x, y + 1).A < 96;
                if (edge) b.SetPixel(x, y, c);
            }
    }

    static void FillEnclosed(Bitmap b)
    {
        bool[,] outside = new bool[b.Width, b.Height]; Queue<Point> q = new Queue<Point>();
        for (int y = 0; y < b.Height; y++) for (int x = 0; x < b.Width; x++)
            if ((x == 0 || y == 0 || x == b.Width - 1 || y == b.Height - 1) && b.GetPixel(x, y).A < 96) { outside[x, y] = true; q.Enqueue(new Point(x, y)); }
        while (q.Count > 0)
        {
            Point p = q.Dequeue(); Point[] ns = { new Point(p.X - 1, p.Y), new Point(p.X + 1, p.Y), new Point(p.X, p.Y - 1), new Point(p.X, p.Y + 1) };
            foreach (Point n in ns) if (n.X >= 0 && n.Y >= 0 && n.X < b.Width && n.Y < b.Height && !outside[n.X, n.Y] && b.GetPixel(n.X, n.Y).A < 96)
            { outside[n.X, n.Y] = true; q.Enqueue(n); }
        }
        for (int y = 1; y < b.Height - 1; y++) for (int x = 1; x < b.Width - 1; x++) if (b.GetPixel(x, y).A < 96 && !outside[x, y])
        {
            for (int r = 1; r <= 4; r++)
            {
                bool found = false;
                for (int yy = Math.Max(0, y - r); yy <= Math.Min(b.Height - 1, y + r) && !found; yy++)
                    for (int xx = Math.Max(0, x - r); xx <= Math.Min(b.Width - 1, x + r); xx++)
                    { Color c = b.GetPixel(xx, yy); if (c.A >= 96) { b.SetPixel(x, y, c); found = true; break; } }
                if (found) break;
            }
        }
    }

    static void BackupCurrent(Item item)
    {
        Directory.CreateDirectory(SessionBackupRoot);
        if (!File.Exists(item.SessionPath)) File.Copy(item.Path, item.SessionPath);
    }

    static Bitmap Original(string id) { return Load(Items[id].OriginalPath); }
    static Bitmap Session(string id) { return Load(Items[id].SessionPath); }

    static void Finish(string id, Bitmap b, string mode)
    {
        Item item = Items[id];
        if (b.Width != item.W || b.Height != item.H) throw new Exception(id + " wrong canvas");
        Save(b, item.Path);
        using (Bitmap check = Load(item.Path))
        {
            if (check.Width != item.W || check.Height != item.H) throw new Exception(id + " save size mismatch");
            for (int y = 0; y < check.Height; y++) for (int x = 0; x < check.Width; x++)
            { int a = check.GetPixel(x, y).A; if (a != 0 && a != 255) throw new Exception(id + " non-hard alpha"); }
        }
        Console.WriteLine(id + "|" + item.Relative + "|" + item.W + "x" + item.H + "|" + mode);
    }

    static void Map13()
    {
        using (Bitmap source = Original("13")) using (Bitmap b = Copy(source))
        {
            Crisp(b, 9);
            Color paper = C(199, 169, 100), light = C(218, 190, 119), shade = C(174, 139, 76), ink = C(77, 65, 39), green = C(75, 91, 45), green2 = C(110, 116, 54);
            for (int y = 4; y <= 15; y++) for (int x = 5; x <= 34; x++) if (b.GetPixel(x, y).A > 0)
            {
                int n = (x * 17 + y * 29) % 19; P(b, x, y, n == 0 ? shade : (n < 3 ? light : paper));
            }
            Line(b, 8, 13, 13, 11, ink); Line(b, 13, 11, 17, 12, ink); Line(b, 17, 12, 21, 8, ink); Line(b, 21, 8, 26, 9, ink); Line(b, 26, 9, 31, 5, ink);
            P(b, 10, 13, shade); P(b, 15, 12, shade); P(b, 20, 9, light); P(b, 25, 9, light);
            Line(b, 8, 7, 8, 4, ink); Line(b, 6, 6, 10, 6, green); P(b, 7, 4, green2); P(b, 9, 4, green); P(b, 8, 3, green2);
            Line(b, 14, 8, 14, 5, ink); Line(b, 12, 7, 16, 7, green); P(b, 13, 5, green2); P(b, 15, 4, green);
            Poly(b, Points(19, 7, 22, 3, 25, 7), shade); OutlinePoly(b, Points(19, 7, 22, 3, 25, 7), ink); Line(b, 21, 5, 22, 3, light); P(b, 23, 5, light);
            Line(b, 29, 15, 29, 12, ink); Line(b, 27, 14, 31, 14, green); P(b, 28, 12, green2); P(b, 30, 11, green);
            P(b, 31, 4, ink); P(b, 32, 5, ink); P(b, 31, 6, ink); P(b, 30, 5, light);
            Finish("13", b, "保留原卷轴边缘，内部路线与地标原生像素重绘");
        }
    }

    static void Sign15()
    {
        using (Bitmap source = Original("15")) using (Bitmap crisp = Copy(source)) using (Bitmap b = New(60, 80))
        {
            Crisp(crisp, 9); Blit(crisp, b, 0, 0);
            for (int y = 60; y < 78; y++) for (int x = 0; x < 60; x++)
            { Color c = crisp.GetPixel(x, 50 + (y - 60) * 9 / 18); P(b, x, y, c); }
            Color dark = C(63, 39, 25), seam = C(104, 57, 29), mid = C(148, 86, 39), light = C(211, 139, 65), pale = C(230, 163, 80);
            Outline(b, dark);
            Line(b, 8, 7, 19, 7, light); Line(b, 22, 6, 35, 6, seam); Line(b, 38, 7, 50, 7, light);
            Line(b, 10, 11, 27, 11, seam); Line(b, 30, 10, 45, 10, mid); P(b, 47, 10, seam); P(b, 48, 9, seam);
            Line(b, 8, 16, 17, 16, mid); Line(b, 20, 15, 38, 15, light); Line(b, 41, 16, 51, 16, seam);
            Line(b, 11, 21, 25, 21, seam); Line(b, 28, 20, 46, 20, mid); Line(b, 7, 25, 19, 25, light); Line(b, 23, 26, 36, 26, seam); Line(b, 39, 25, 50, 25, mid);
            Line(b, 10, 31, 29, 31, mid); Line(b, 32, 30, 47, 30, light); Line(b, 15, 34, 23, 34, seam); Line(b, 36, 34, 49, 34, seam);
            Line(b, 16, 3, 16, 5, seam); P(b, 17, 6, seam); Line(b, 43, 21, 43, 23, seam); P(b, 42, 24, seam);
            foreach (Point p in Points(9, 9, 50, 9, 9, 28, 50, 28)) { P(b, p.X, p.Y, dark); P(b, p.X + 1, p.Y, pale); }
            Line(b, 28, 39, 28, 74, light); Line(b, 32, 40, 32, 76, seam); Line(b, 30, 45, 30, 53, mid); Line(b, 29, 62, 29, 72, mid);
            Line(b, 28, 56, 30, 54, seam); Line(b, 30, 54, 32, 56, seam); P(b, 30, 56, dark);
            Line(b, 28, 68, 30, 66, seam); P(b, 31, 67, mid); Line(b, 26, 77, 34, 77, dark); Line(b, 27, 75, 31, 75, light);
            Finish("15", b, "原牌面精修并延长中柱至60×80异形占格，补木纹钉眼");
        }
    }

    static void Herb14()
    {
        using (Bitmap source = Original("14")) using (Bitmap b = New(20, 40))
        {
            Fit(source, b, 2, 2, 16, 36); Crisp(b, 8); Color dark = C(37, 48, 31), stem = C(74, 87, 43), light = C(157, 166, 85); Outline(b, dark);
            LI(b, 9, 35, 10, 24, stem); LI(b, 10, 24, 8, 14, stem); LI(b, 8, 14, 9, 5, light);
            LI(b, 9, 29, 5, 23, light); LI(b, 9, 25, 14, 18, stem); LI(b, 9, 19, 5, 12, light); LI(b, 9, 15, 13, 9, stem);
            LI(b, 7, 34, 5, 36, dark); LI(b, 11, 34, 14, 36, dark); Finish("14", b, "原草叶最近邻重排，硬边清色并补茎脉根束");
        }
    }

    static void Herb50()
    {
        using (Bitmap source = Original("50")) using (Bitmap b = New(20, 40))
        {
            Fit(source, b, 2, 1, 16, 37); Crisp(b, 9); Color dark = C(32, 46, 29), stem = C(65, 84, 39), light = C(145, 164, 75), pale = C(180, 187, 101); Outline(b, dark);
            LI(b, 10, 36, 10, 23, stem); LI(b, 10, 23, 11, 10, stem); LI(b, 11, 10, 9, 3, light);
            LI(b, 9, 30, 4, 24, stem); LI(b, 10, 28, 16, 22, light); LI(b, 10, 22, 4, 16, light); LI(b, 11, 19, 16, 12, stem); LI(b, 10, 13, 5, 8, pale);
            LI(b, 6, 35, 9, 32, dark); LI(b, 11, 33, 15, 36, dark); P(b, 9, 37, stem); P(b, 10, 37, light);
            Finish("50", b, "保留完整丰满轮廓，分前后叶层并重建根束叶脉");
        }
    }

    static void Herb32()
    {
        using (Bitmap b = New(20, 40))
        {
            Color dark = C(40, 49, 34), deep = C(57, 75, 43), mid = C(91, 116, 60), light = C(145, 158, 87), pale = C(188, 187, 116), stem = C(91, 91, 50);
            Point[] leftLow = Points(9, 33, 6, 31, 5, 28, 3, 27, 4, 24, 2, 22, 5, 22, 6, 25, 9, 27, 10, 31);
            Point[] rightLow = Points(10, 33, 13, 31, 14, 28, 17, 26, 16, 23, 18, 21, 14, 22, 13, 25, 10, 28);
            Point[] leftMid = Points(9, 27, 6, 24, 5, 20, 3, 18, 4, 15, 3, 13, 6, 14, 7, 18, 10, 21);
            Point[] rightMid = Points(10, 26, 13, 23, 13, 19, 16, 17, 15, 14, 17, 11, 13, 12, 12, 16, 9, 21);
            Point[] center = Points(10, 23, 8, 19, 9, 16, 7, 13, 9, 11, 8, 8, 10, 5, 12, 8, 12, 11, 14, 13, 12, 16, 13, 19);
            Poly(b, leftLow, deep); OutlinePoly(b, leftLow, dark); Poly(b, rightMid, deep); OutlinePoly(b, rightMid, dark);
            Poly(b, leftMid, mid); OutlinePoly(b, leftMid, dark); Poly(b, rightLow, mid); OutlinePoly(b, rightLow, dark); Poly(b, center, light); OutlinePoly(b, center, dark);
            Line(b, 10, 35, 10, 8, stem); Line(b, 9, 31, 4, 24, light); Line(b, 10, 30, 16, 23, pale); Line(b, 9, 25, 5, 16, pale); Line(b, 11, 23, 15, 14, light); Line(b, 10, 20, 10, 8, pale);
            P(b, 7, 25, dark); P(b, 13, 27, deep); P(b, 6, 19, deep); P(b, 12, 16, mid); P(b, 9, 12, mid);
            Poly(b, Points(8, 7, 8, 4, 10, 2, 12, 4, 12, 7, 10, 6), pale); OutlinePoly(b, Points(8, 7, 8, 4, 10, 2, 12, 4, 12, 7, 10, 6), dark); P(b, 10, 4, light);
            Line(b, 10, 34, 7, 37, dark); Line(b, 10, 34, 12, 37, stem); Line(b, 9, 35, 5, 36, stem); P(b, 14, 36, dark);
            Finish("32", b, "重画灰绿锯齿叶与顶穗，独立剪影并补叶脉根束");
        }
    }

    static void Water29()
    {
        Color[] palette = { C(37, 49, 31), C(66, 81, 38), C(99, 116, 48), C(137, 149, 66), C(177, 183, 91), C(208, 207, 132) };
        using (Bitmap source = Original("29")) using (Bitmap b = New(20, 40))
        {
            Fit(source, b, 3, 1, 14, 34); RecolorLuma(b, palette); Outline(b, palette[0]);
            Line(b, 9, 35, 8, 28, palette[1]); Line(b, 8, 28, 9, 18, palette[2]); Line(b, 9, 18, 6, 4, palette[3]);
            Line(b, 10, 35, 12, 26, palette[2]); Line(b, 12, 26, 13, 16, palette[4]); Line(b, 13, 16, 15, 7, palette[2]);
            Line(b, 8, 34, 5, 27, palette[3]); Line(b, 5, 27, 5, 17, palette[1]); Line(b, 5, 17, 3, 11, palette[4]);
            Line(b, 9, 35, 7, 37, palette[0]); Line(b, 10, 35, 12, 37, palette[1]); Line(b, 8, 36, 10, 38, palette[2]); P(b, 6, 37, palette[3]);
            LI(b, 8, 25, 7, 19, palette[5]); LI(b, 12, 22, 13, 16, palette[5]); LI(b, 5, 20, 4, 15, palette[4]);
            Finish("29", b, "原水草硬边重着色，接通断叶并补完整水下根丛");
        }
    }

    static void Fiber110()
    {
        Color[] palette = { C(52, 45, 31), C(88, 72, 40), C(128, 103, 54), C(166, 137, 72), C(198, 171, 105), C(222, 202, 148) };
        using (Bitmap source = Original("110")) using (Bitmap b = New(20, 60))
        {
            Fit(source, b, 3, 2, 14, 53); RecolorLuma(b, palette); Outline(b, palette[0]);
            LI(b, 9, 52, 8, 37, palette[2]); LI(b, 8, 37, 10, 20, palette[4]); LI(b, 10, 20, 8, 5, palette[3]);
            LI(b, 11, 52, 13, 34, palette[1]); LI(b, 13, 34, 12, 17, palette[5]); LI(b, 12, 17, 14, 8, palette[2]);
            LI(b, 7, 48, 5, 31, palette[3]); LI(b, 5, 31, 6, 14, palette[1]);
            Line(b, 9, 52, 6, 56, palette[1]); Line(b, 10, 52, 10, 57, palette[3]); Line(b, 11, 52, 14, 56, palette[1]); Line(b, 8, 54, 5, 55, palette[4]); P(b, 13, 57, palette[0]);
            Finish("110", b, "原纤维束延长至53px，补连续长纤维与散开根须");
        }
    }

    static void Reed112()
    {
        using (Bitmap source = Original("112")) using (Bitmap b = New(20, 40))
        {
            Fit(source, b, 2, 1, 16, 35); Crisp(b, 9); Color dark = C(49, 42, 27), stem = C(104, 91, 45), light = C(182, 163, 82), reed = C(105, 57, 30), reedLight = C(174, 107, 49); Outline(b, dark);
            LI(b, 6, 13, 6, 5, reed); LI(b, 7, 12, 7, 6, reedLight); LI(b, 12, 17, 12, 8, reed); LI(b, 13, 15, 13, 9, reedLight);
            Line(b, 6, 32, 7, 15, stem); Line(b, 11, 33, 12, 17, stem); Line(b, 9, 34, 8, 21, light); Line(b, 14, 32, 14, 23, stem);
            Line(b, 7, 33, 5, 37, dark); Line(b, 10, 33, 10, 38, stem); Line(b, 12, 33, 15, 37, dark); P(b, 8, 37, light); P(b, 13, 36, stem);
            Finish("112", b, "原芦苇清色补穗部层次，所有细杆接入完整根丛");
        }
    }

    static void Hardwood35()
    {
        using (Bitmap b = New(60, 40))
        {
            Color dark = C(53, 34, 25), bark = C(91, 51, 30), mid = C(132, 76, 39), light = C(176, 109, 54), cut = C(193, 139, 77), ring = C(118, 74, 40), pale = C(218, 165, 94);
            Point[] back = Points(8, 7, 14, 4, 44, 3, 51, 5, 54, 9, 51, 14, 43, 16, 13, 18, 7, 15, 5, 11);
            Poly(b, back, bark); OutlinePoly(b, back, dark); Poly(b, Points(13, 7, 43, 5, 49, 7, 49, 12, 42, 14, 14, 15, 11, 12), mid);
            Line(b, 15, 7, 38, 6, light); Line(b, 18, 11, 45, 9, bark); Line(b, 21, 14, 40, 13, light); P(b, 29, 8, dark); P(b, 30, 9, ring);
            Poly(b, Points(7, 7, 12, 5, 15, 8, 14, 14, 10, 17, 6, 14, 5, 10), cut); OutlinePoly(b, Points(7, 7, 12, 5, 15, 8, 14, 14, 10, 17, 6, 14, 5, 10), dark); Line(b, 8, 8, 11, 7, pale); Line(b, 8, 9, 9, 13, ring); P(b, 11, 11, ring);
            Point[] middle = Points(5, 19, 10, 16, 42, 14, 50, 16, 55, 20, 54, 25, 48, 28, 11, 30, 4, 27, 2, 23);
            Poly(b, middle, bark); OutlinePoly(b, middle, dark); Poly(b, Points(10, 19, 42, 16, 49, 18, 51, 22, 47, 25, 11, 27, 8, 24), mid);
            Line(b, 13, 19, 38, 17, light); Line(b, 17, 22, 46, 20, bark); Line(b, 12, 25, 34, 24, light); Line(b, 38, 24, 46, 23, pale); P(b, 26, 19, dark); P(b, 27, 20, ring);
            Poly(b, Points(45, 17, 50, 16, 54, 19, 55, 22, 52, 26, 47, 27, 44, 24), cut); OutlinePoly(b, Points(45, 17, 50, 16, 54, 19, 55, 22, 52, 26, 47, 27, 44, 24), dark); Line(b, 49, 19, 51, 22, ring); P(b, 48, 22, pale);
            Point[] front = Points(10, 29, 16, 26, 44, 25, 50, 27, 53, 31, 50, 36, 43, 38, 13, 37, 7, 35, 5, 32);
            Poly(b, front, bark); OutlinePoly(b, front, dark); Poly(b, Points(14, 29, 43, 27, 48, 29, 49, 33, 43, 35, 14, 35, 10, 33), mid);
            Line(b, 17, 29, 40, 28, light); Line(b, 15, 32, 34, 31, bark); Line(b, 22, 34, 43, 33, light); P(b, 37, 30, dark); P(b, 38, 30, ring);
            Poly(b, Points(8, 29, 13, 27, 16, 30, 15, 34, 11, 37, 7, 35, 5, 32), cut); OutlinePoly(b, Points(8, 29, 13, 27, 16, 30, 15, 34, 11, 37, 7, 35, 5, 32), dark); Line(b, 9, 30, 12, 29, pale); Line(b, 8, 32, 11, 34, ring); P(b, 12, 32, ring);
            Finish("35", b, "重排三根横向硬木，独立端面年轮、裂纹与顺纹");
        }
    }

    static void Log75()
    {
        using (Bitmap b = New(20, 40))
        {
            Color dark = C(51, 34, 25), deep = C(83, 47, 29), bark = C(126, 72, 37), mid = C(155, 94, 46), light = C(192, 127, 63), cut = C(199, 151, 88), ring = C(121, 79, 42), pale = C(225, 181, 110);
            Point[] body = Points(4, 7, 7, 4, 14, 4, 17, 8, 16, 33, 14, 37, 6, 37, 3, 34);
            Poly(b, body, deep); OutlinePoly(b, body, dark); Poly(b, Points(6, 8, 14, 7, 14, 33, 12, 35, 7, 35, 5, 33), bark);
            Poly(b, Points(10, 8, 14, 7, 14, 32, 12, 34, 10, 34), mid); Line(b, 5, 10, 5, 30, deep); Line(b, 15, 11, 15, 31, dark);
            Line(b, 7, 12, 7, 22, light); Line(b, 8, 24, 8, 33, mid); Line(b, 11, 10, 11, 17, light); Line(b, 12, 20, 12, 30, deep); Line(b, 9, 19, 9, 27, light);
            Line(b, 6, 17, 8, 15, deep); Line(b, 8, 15, 9, 17, ring); Line(b, 12, 27, 14, 25, deep); P(b, 13, 28, dark);
            Point[] top = Points(4, 7, 5, 4, 8, 2, 13, 2, 16, 4, 17, 7, 14, 10, 7, 10);
            Poly(b, top, cut); OutlinePoly(b, top, dark); Poly(b, Points(7, 6, 9, 4, 13, 4, 15, 6, 13, 8, 8, 8), pale); Line(b, 7, 6, 9, 5, ring); Line(b, 9, 5, 13, 5, ring); Line(b, 13, 5, 14, 7, ring); P(b, 10, 7, ring); P(b, 11, 6, pale);
            Line(b, 5, 34, 8, 36, dark); Line(b, 9, 36, 14, 35, deep); P(b, 6, 37, dark); P(b, 13, 36, light);
            Finish("75", b, "重建单顶端切面与柱身统一透视，补纵向外皮纹理");
        }
    }

    static void Bark108()
    {
        using (Bitmap b = New(20, 40))
        {
            Color dark = C(50, 34, 25), deep = C(80, 45, 28), bark = C(119, 68, 36), mid = C(151, 91, 46), light = C(188, 126, 66), inner = C(211, 155, 89);
            Point[] slab = Points(5, 3, 8, 2, 12, 4, 13, 8, 12, 12, 14, 15, 13, 20, 15, 24, 13, 29, 13, 33, 10, 36, 6, 35, 4, 32, 5, 27, 3, 23, 4, 18, 3, 14, 5, 10);
            Poly(b, slab, deep); OutlinePoly(b, slab, dark);
            Point[] face = Points(6, 5, 9, 4, 11, 6, 10, 12, 12, 16, 11, 21, 13, 24, 11, 29, 11, 32, 8, 34, 6, 31, 7, 26, 5, 22, 6, 17, 5, 13, 7, 10);
            Poly(b, face, bark); Poly(b, Points(9, 5, 11, 6, 10, 12, 12, 16, 11, 20, 12, 24, 10, 29, 9, 32, 8, 28, 9, 23, 8, 18, 9, 13), mid);
            Poly(b, Points(6, 7, 8, 5, 8, 12, 7, 17, 8, 22, 7, 27, 6, 30, 5, 27, 6, 22, 5, 17, 6, 12), deep);
            Line(b, 8, 5, 8, 12, light); Line(b, 8, 12, 7, 17, light); Line(b, 10, 8, 10, 14, inner); Line(b, 10, 18, 11, 23, light); Line(b, 9, 25, 8, 31, inner);
            Line(b, 7, 14, 10, 16, dark); Line(b, 8, 21, 11, 19, deep); Line(b, 6, 26, 9, 28, dark); P(b, 11, 11, deep); P(b, 7, 9, inner); P(b, 10, 29, light);
            Point[] peel = Points(12, 12, 15, 13, 16, 17, 14, 19, 13, 16); Poly(b, peel, mid); OutlinePoly(b, peel, dark); Line(b, 14, 14, 14, 17, inner);
            Point[] flake = Points(5, 25, 3, 27, 3, 30, 5, 29); Poly(b, flake, mid); OutlinePoly(b, flake, dark); P(b, 4, 28, light);
            Finish("108", b, "修正旋正后豆荚感，改为不规则剥片、翘皮与多层裂纹");
        }
    }

    static void Handle182()
    {
        using (Bitmap b = New(20, 20))
        {
            Color dark = C(51, 35, 26), deep = C(91, 52, 31), mid = C(143, 86, 43), light = C(194, 132, 70), cut = C(207, 157, 93);
            Point[] handle = Points(2, 14, 4, 11, 13, 2, 16, 2, 18, 4, 17, 7, 7, 17, 4, 18, 2, 16);
            Poly(b, handle, deep); OutlinePoly(b, handle, dark); Poly(b, Points(5, 12, 14, 3, 16, 3, 16, 5, 6, 15, 4, 15), mid);
            Line(b, 6, 12, 14, 4, light); Line(b, 7, 15, 15, 7, deep); P(b, 10, 10, dark); P(b, 11, 9, light); P(b, 13, 7, deep);
            Poly(b, Points(2, 14, 4, 12, 6, 14, 6, 16, 4, 18, 2, 16), cut); OutlinePoly(b, Points(2, 14, 4, 12, 6, 14, 6, 16, 4, 18, 2, 16), dark); P(b, 4, 15, deep); P(b, 3, 15, light);
            Finish("182", b, "按单格重画略斜细木柄，保留切面、木结与顺纹");
        }
    }

    static void Hammer183()
    {
        using (Bitmap source = Original("183")) using (Bitmap cropped = Crop(source)) using (Bitmap rotated = Rotate(cropped, -45)) using (Bitmap b = New(20, 40))
        {
            Fit(rotated, b, 2, 1, 16, 37); Crisp(b, 9); Color dark = C(52, 34, 25), seam = C(101, 57, 31), light = C(195, 132, 67), wrap = C(91, 66, 43); Outline(b, dark);
            LI(b, 5, 6, 14, 6, light); LI(b, 4, 10, 15, 10, seam); LI(b, 7, 13, 12, 13, wrap); LI(b, 8, 15, 8, 30, light); LI(b, 11, 16, 11, 34, seam);
            LI(b, 7, 23, 11, 23, wrap); LI(b, 7, 25, 11, 25, wrap); LI(b, 9, 28, 12, 26, seam); LI(b, 8, 34, 12, 34, dark);
            Finish("183", b, "原短木锤最近邻旋正，强化锤头、柄比例和缠绳木纹");
        }
    }

    static void Bowstring42()
    {
        using (Bitmap b = New(20, 40))
        {
            Color dark = C(57, 43, 29), deep = C(112, 79, 42), cord = C(188, 153, 83), light = C(226, 199, 127), tie = C(100, 65, 37);
            Point[] topOuter = Points(9, 19, 4, 15, 3, 10, 4, 5, 7, 2, 11, 2, 15, 5, 16, 10, 15, 15, 11, 19);
            Point[] bottomOuter = Points(9, 21, 4, 25, 3, 30, 4, 35, 8, 38, 12, 37, 15, 34, 16, 29, 15, 25, 11, 21);
            for (int i = 0; i < topOuter.Length - 1; i++) Line(b, topOuter[i].X, topOuter[i].Y, topOuter[i + 1].X, topOuter[i + 1].Y, dark);
            for (int i = 0; i < bottomOuter.Length - 1; i++) Line(b, bottomOuter[i].X, bottomOuter[i].Y, bottomOuter[i + 1].X, bottomOuter[i + 1].Y, dark);
            Point[] topCord = Points(9, 18, 5, 14, 5, 10, 6, 6, 8, 4, 11, 4, 13, 6, 14, 10, 13, 14, 11, 18);
            Point[] bottomCord = Points(9, 22, 5, 26, 5, 30, 6, 34, 9, 36, 11, 35, 13, 33, 14, 29, 13, 26, 11, 22);
            for (int i = 0; i < topCord.Length - 1; i++) Line(b, topCord[i].X, topCord[i].Y, topCord[i + 1].X, topCord[i + 1].Y, cord);
            for (int i = 0; i < bottomCord.Length - 1; i++) Line(b, bottomCord[i].X, bottomCord[i].Y, bottomCord[i + 1].X, bottomCord[i + 1].Y, cord);
            Line(b, 8, 17, 7, 14, light); Line(b, 7, 14, 7, 9, light); Line(b, 7, 9, 9, 6, light); Line(b, 12, 17, 12, 13, deep); Line(b, 12, 13, 12, 8, deep);
            Line(b, 8, 23, 7, 27, light); Line(b, 7, 27, 7, 31, light); Line(b, 7, 31, 9, 34, light); Line(b, 12, 23, 12, 27, deep); Line(b, 12, 27, 12, 31, deep);
            Line(b, 7, 18, 13, 18, tie); Line(b, 7, 19, 13, 19, dark); Line(b, 7, 20, 13, 20, cord); Line(b, 7, 21, 13, 21, tie); P(b, 10, 19, light); P(b, 12, 22, tie);
            Line(b, 11, 22, 13, 27, cord); Line(b, 13, 27, 12, 32, light); Line(b, 12, 32, 14, 35, dark); P(b, 14, 36, cord);
            Finish("42", b, "修正方框感，重排圆弧多股双环绳束、绑结与散线头");
        }
    }

    static void Bandage181()
    {
        using (Bitmap b = New(20, 20))
        {
            Color dark = C(61, 54, 47), deep = C(132, 122, 104), shade = C(181, 174, 153), cloth = C(220, 214, 192), light = C(246, 239, 214), thread = C(159, 151, 132);
            Point[] tail = Points(2, 8, 6, 7, 10, 10, 9, 13, 8, 17, 3, 17, 3, 15, 2, 14);
            Poly(b, tail, shade); OutlinePoly(b, tail, dark); Poly(b, Points(3, 9, 6, 8, 8, 10, 7, 14, 6, 16, 3, 15), cloth); Line(b, 3, 10, 6, 11, light); Line(b, 4, 14, 7, 14, thread); P(b, 4, 12, thread); P(b, 6, 15, light);
            Point[] roll = Points(8, 4, 12, 2, 16, 3, 18, 6, 17, 13, 14, 16, 9, 15, 6, 12, 6, 7);
            Poly(b, roll, shade); OutlinePoly(b, roll, dark); Poly(b, Points(8, 5, 11, 4, 13, 5, 13, 14, 9, 13, 7, 11, 7, 7), cloth); Line(b, 8, 6, 8, 11, light); Line(b, 10, 13, 13, 14, deep);
            Point[] face = Points(12, 3, 16, 3, 18, 6, 17, 11, 15, 14, 12, 12, 11, 8);
            Poly(b, face, light); OutlinePoly(b, face, dark); Poly(b, Points(14, 5, 16, 6, 16, 9, 15, 11, 13, 10, 13, 7), deep); OutlinePoly(b, Points(14, 5, 16, 6, 16, 9, 15, 11, 13, 10, 13, 7), dark); P(b, 15, 7, shade); P(b, 14, 9, dark);
            Line(b, 12, 4, 14, 4, cloth); P(b, 9, 8, thread); P(b, 11, 11, thread); P(b, 8, 10, light);
            Finish("181", b, "重画象牙白卷绷带、偏心布孔、松垂布尾与织纹");
        }
    }

    static void Rag214()
    {
        using (Bitmap source = Original("214")) using (Bitmap b = New(40, 40))
        {
            Fit(source, b, 3, 3, 34, 34); Crisp(b, 10); FillEnclosed(b); Color dark = C(63, 55, 49), fold = C(126, 113, 96), light = C(199, 187, 163), thread = C(151, 140, 121); Outline(b, dark);
            LI(b, 9, 14, 15, 18, fold); LI(b, 15, 18, 19, 27, fold); LI(b, 19, 27, 25, 31, dark);
            LI(b, 27, 9, 25, 16, light); LI(b, 25, 16, 29, 22, fold); LI(b, 12, 28, 17, 30, light);
            for (int y = 12; y <= 29; y += 4) for (int x = 10 + (y % 3); x <= 29; x += 6) PI(b, x, y, thread);
            LI(b, 7, 20, 10, 21, light); LI(b, 30, 26, 32, 24, fold);
            Finish("214", b, "原碎布清理并填合内部断孔，保留撕边补折痕织纹");
        }
    }

    static void Bone128()
    {
        using (Bitmap b = New(20, 20))
        {
            Color dark = C(61, 52, 43), shade = C(167, 149, 113), bone = C(220, 205, 163), light = C(248, 235, 193), marrow = C(111, 86, 62);
            Point[] shard = Points(2, 13, 4, 11, 7, 11, 10, 8, 11, 5, 13, 4, 13, 2, 15, 2, 16, 4, 18, 5, 17, 8, 15, 10, 13, 9, 10, 12, 8, 15, 7, 17, 5, 16, 4, 17, 2, 16, 3, 15);
            Poly(b, shard, bone); OutlinePoly(b, shard, dark);
            Poly(b, Points(3, 14, 6, 13, 8, 14, 9, 12, 8, 15, 7, 17, 5, 16, 4, 17, 2, 16), shade); Line(b, 7, 12, 11, 8, light); Line(b, 11, 8, 13, 5, light); P(b, 14, 3, light); P(b, 16, 6, light);
            Line(b, 4, 14, 6, 15, marrow); P(b, 3, 15, dark); P(b, 6, 16, marrow); Line(b, 10, 10, 12, 10, shade); P(b, 13, 8, shade);
            Finish("128", b, "重画带骨端与破裂茬的短骨片，补骨髓和骨质明暗");
        }
    }

    static void LightStrip20()
    {
        using (Bitmap source = Original("20")) using (Bitmap crisp = Copy(source)) using (Bitmap b = New(40, 20))
        {
            Crisp(crisp, 9); using (Bitmap crop = Crop(crisp)) Blit(crop, b, (40 - crop.Width) / 2, (20 - crop.Height) / 2);
            Color dark = C(61, 42, 32), hole = C(82, 53, 34), light = C(226, 183, 119); Outline(b, dark);
            PI(b, 31, 6, hole); PI(b, 34, 7, hole); PI(b, 29, 6, light); LI(b, 7, 13, 13, 12, light);
            Finish("20", b, "还原原始波浪皮条，居中清边并补皮孔与薄切面");
        }
    }

    static void Leather73()
    {
        using (Bitmap source = Original("73")) using (Bitmap b = Copy(source))
        {
            Crisp(b, 9);
            for (int y = 0; y < b.Height; y++) for (int x = 0; x < b.Width; x++) { Color c = b.GetPixel(x, y); if (c.A > 0) b.SetPixel(x, y, C(Math.Min(255, c.R + 12), Math.Min(255, c.G + 9), Math.Min(255, c.B + 6))); }
            Color dark = C(52, 34, 29), edge = C(83, 48, 35), pore = C(91, 52, 38), light = C(158, 99, 64); Outline(b, dark);
            LI(b, 8, 32, 14, 35, edge); LI(b, 14, 35, 29, 34, dark); LI(b, 31, 31, 34, 26, edge); LI(b, 33, 20, 34, 25, dark);
            foreach (Point p in Points(10, 11, 16, 8, 23, 12, 28, 9, 13, 20, 20, 23, 27, 19, 17, 28, 29, 27)) PI(b, p.X, p.Y, pore);
            LI(b, 11, 7, 21, 6, light); LI(b, 8, 24, 12, 27, light); LI(b, 25, 14, 28, 17, edge);
            Finish("73", b, "还原原始厚皮革并提亮中间调，补厚度、毛孔与划痕");
        }
    }

    static void Parts8()
    {
        using (Bitmap source = Session("8")) using (Bitmap crisp = Copy(source)) using (Bitmap b = New(20, 20))
        {
            Crisp(crisp, 9); using (Bitmap crop = Crop(crisp)) Blit(crop, b, (20 - crop.Width) / 2, (20 - crop.Height) / 2);
            Finish("8", b, "保留原金属零件，仅按可见包围盒精确居中并硬边清色");
        }
    }

    static void Paper137()
    {
        using (Bitmap source = Original("137")) using (Bitmap crisp = Copy(source)) using (Bitmap b = New(40, 20))
        {
            Crisp(crisp, 8); using (Bitmap crop = Crop(crisp)) Blit(crop, b, (40 - crop.Width) / 2, (20 - crop.Height) / 2);
            Color dark = C(67, 57, 49), fold = C(166, 155, 137), light = C(246, 237, 211); Outline(b, dark);
            LI(b, 27, 4, 31, 7, fold); LI(b, 31, 7, 32, 11, dark); LI(b, 8, 5, 19, 4, light); LI(b, 10, 14, 21, 14, fold); PI(b, 29, 8, light);
            Finish("137", b, "还原原始弯卷纸张，暖白清色并强化卷角与折痕");
        }
    }

    static void Main()
    {
        try
        {
            string[] order = { "13", "15", "14", "50", "32", "29", "110", "112", "35", "75", "108", "182", "183", "42", "181", "214", "128", "20", "73", "8", "137" };
            foreach (string id in order) BackupCurrent(Items[id]);
            Map13(); Sign15(); Herb14(); Herb50(); Herb32(); Water29(); Fiber110(); Reed112();
            Hardwood35(); Log75(); Bark108(); Handle182(); Hammer183(); Bowstring42(); Bandage181(); Rag214(); Bone128();
            LightStrip20(); Leather73(); Parts8(); Paper137();
            Console.WriteLine("REFINE_COMPLETE " + order.Length);
        }
        catch (Exception ex) { Console.WriteLine("REFINE_ERROR " + ex); Environment.ExitCode = 1; }
    }
}
