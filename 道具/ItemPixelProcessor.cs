using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

public static class ItemPixelProcessor
{
    static bool NearWhite(Color c)
    {
        int max = Math.Max(c.R, Math.Max(c.G, c.B));
        int min = Math.Min(c.R, Math.Min(c.G, c.B));
        return min >= 226 && max - min <= 34;
    }

    static bool PureWhite(Color c)
    {
        return c.R >= 250 && c.G >= 250 && c.B >= 250;
    }

    static byte Quant(byte c)
    {
        int v = ((c + 8) / 16) * 16;
        return (byte)Math.Min(255, v);
    }

    static Bitmap Extract(Bitmap src, int index, bool maskLabels, int gridRows)
    {
        int cols = 3, rows = gridRows;
        int cw = src.Width / cols, ch = src.Height / rows;
        int col = index % cols, row = index / cols;
        var rect = new Rectangle(col * cw + 55, row * ch + 55, cw - 110, ch - 110);
        var bmp = new Bitmap(rect.Width, rect.Height, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.CompositingMode = CompositingMode.SourceCopy;
            g.DrawImage(src, new Rectangle(0, 0, bmp.Width, bmp.Height), rect, GraphicsUnit.Pixel);
        }

        if (maskLabels)
            for (int y = 0; y < Math.Min(120, bmp.Height); y++)
                for (int x = 0; x < Math.Min(120, bmp.Width); x++)
                    bmp.SetPixel(x, y, Color.Transparent);

        int w = bmp.Width, h = bmp.Height;
        bool[,] seen = new bool[w, h];
        var queue = new Queue<int>();
        Action<int, int> seed = (x, y) =>
        {
            if (!seen[x, y] && NearWhite(bmp.GetPixel(x, y)))
            {
                seen[x, y] = true;
                queue.Enqueue(y * w + x);
            }
        };
        for (int x = 0; x < w; x++) { seed(x, 0); seed(x, h - 1); }
        for (int y = 0; y < h; y++) { seed(0, y); seed(w - 1, y); }

        while (queue.Count > 0)
        {
            int p = queue.Dequeue();
            int x = p % w, y = p / w;
            bmp.SetPixel(x, y, Color.Transparent);
            if (x > 0) seed(x - 1, y);
            if (x + 1 < w) seed(x + 1, y);
            if (y > 0) seed(x, y - 1);
            if (y + 1 < h) seed(x, y + 1);
        }
        bool[,] whiteSeen = new bool[w, h];
        for (int sy = 0; sy < h; sy++)
            for (int sx = 0; sx < w; sx++)
            {
                if (whiteSeen[sx, sy] || bmp.GetPixel(sx, sy).A == 0 || !PureWhite(bmp.GetPixel(sx, sy))) continue;
                var white = new Queue<int>();
                var component = new List<int>();
                whiteSeen[sx, sy] = true;
                white.Enqueue(sy * w + sx);
                while (white.Count > 0)
                {
                    int p = white.Dequeue();
                    component.Add(p);
                    int x = p % w, y = p / w;
                    for (int n = 0; n < 4; n++)
                    {
                        int nx = x + (n == 0 ? -1 : n == 1 ? 1 : 0);
                        int ny = y + (n == 2 ? -1 : n == 3 ? 1 : 0);
                        if (nx < 0 || ny < 0 || nx >= w || ny >= h || whiteSeen[nx, ny]) continue;
                        Color nc = bmp.GetPixel(nx, ny);
                        if (nc.A > 0 && PureWhite(nc))
                        {
                            whiteSeen[nx, ny] = true;
                            white.Enqueue(ny * w + nx);
                        }
                    }
                }
                if (component.Count >= 200 && component.Count < 50000)
                    foreach (int p in component) bmp.SetPixel(p % w, p / w, Color.Transparent);
            }
        return bmp;
    }

    static Rectangle ContentBounds(Bitmap bmp)
    {
        int w = bmp.Width, h = bmp.Height;
        int[] cx = new int[w], cy = new int[h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (bmp.GetPixel(x, y).A > 40) { cx[x]++; cy[y]++; }
        int left = 0, right = w - 1, top = 0, bottom = h - 1;
        while (left < w && cx[left] < 3) left++;
        while (right > left && cx[right] < 3) right--;
        while (top < h && cy[top] < 3) top++;
        while (bottom > top && cy[bottom] < 3) bottom--;
        if (left >= w || top >= h || right <= left || bottom <= top)
            return new Rectangle(0, 0, w, h);
        return Rectangle.FromLTRB(left, top, right + 1, bottom + 1);
    }

    static Bitmap ResizeIcon(Bitmap source, Rectangle bounds, int tw, int th)
    {
        var output = new Bitmap(tw, th, PixelFormat.Format32bppArgb);
        double scale = Math.Min((tw - 2.0) / bounds.Width, (th - 2.0) / bounds.Height);
        int dw = Math.Max(1, (int)Math.Round(bounds.Width * scale));
        int dh = Math.Max(1, (int)Math.Round(bounds.Height * scale));
        int dx = (tw - dw) / 2, dy = (th - dh) / 2;
        using (var g = Graphics.FromImage(output))
        {
            g.CompositingMode = CompositingMode.SourceCopy;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(source, new Rectangle(dx, dy, dw, dh), bounds, GraphicsUnit.Pixel);
        }
        for (int y = 0; y < th; y++)
            for (int x = 0; x < tw; x++)
            {
                Color c = output.GetPixel(x, y);
                if (c.A < 128) output.SetPixel(x, y, Color.Transparent);
                else output.SetPixel(x, y, Color.FromArgb(255, Quant(c.R), Quant(c.G), Quant(c.B)));
            }
        return output;
    }

    public static void ProcessSheet(string input, string outDir, string[] names, int[] widths, int[] heights, string previewPath, bool maskLabels = false, int gridRows = 3, int startIndex = 0)
    {
        Directory.CreateDirectory(outDir);
        var icons = new List<Bitmap>();
        using (var src = new Bitmap(input))
        {
            for (int i = 0; i < names.Length; i++)
            {
                using (var extracted = Extract(src, startIndex + i, maskLabels, gridRows))
                {
                    var bounds = ContentBounds(extracted);
                    var icon = ResizeIcon(extracted, bounds, widths[i], heights[i]);
                    string path = Path.Combine(outDir, names[i] + ".png");
                    icon.Save(path, ImageFormat.Png);
                    icons.Add((Bitmap)icon.Clone());
                    icon.Dispose();
                }
            }
        }

        int cellW = 190, cellH = 205;
        int pc = 3, pr = (names.Length + pc - 1) / pc;
        using (var preview = new Bitmap(cellW * pc, cellH * pr))
        using (var g = Graphics.FromImage(preview))
        using (var font = new Font("Microsoft YaHei", 12))
        using (var textBrush = new SolidBrush(Color.FromArgb(48, 42, 36)))
        {
            g.Clear(Color.FromArgb(224, 221, 213));
            for (int i = 0; i < icons.Count; i++)
            {
                int col = i % pc, row = i / pc;
                int ox = col * cellW, oy = row * cellH;
                for (int y = 0; y < 170; y += 10)
                    for (int x = 0; x < cellW; x += 10)
                    {
                        var bc = ((x / 10 + y / 10) % 2 == 0) ? Color.FromArgb(238, 236, 230) : Color.FromArgb(205, 203, 196);
                        using (var b = new SolidBrush(bc)) g.FillRectangle(b, ox + x, oy + y, Math.Min(10, cellW - x), Math.Min(10, 170 - y));
                    }
                var icon = icons[i];
                int scale = Math.Max(1, Math.Min(150 / icon.Width, 150 / icon.Height));
                int dw = icon.Width * scale, dh = icon.Height * scale;
                int dx = ox + (cellW - dw) / 2, dy = oy + (165 - dh) / 2;
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(icon, new Rectangle(dx, dy, dw, dh));
                var size = g.MeasureString(names[i], font);
                g.DrawString(names[i], font, textBrush, ox + (cellW - size.Width) / 2, oy + 176);
                icon.Dispose();
            }
            preview.Save(previewPath, ImageFormat.Png);
        }
    }

    static void PixelRect(Graphics g, Color color, int x, int y, int w, int h)
    {
        using (var brush = new SolidBrush(color)) g.FillRectangle(brush, x, y, w, h);
    }

    static void SaveAlignedWood(string path, int w, int h, string kind)
    {
        Color dark = Color.FromArgb(66, 39, 24), wood = Color.FromArgb(139, 91, 46), light = Color.FromArgb(190, 139, 75);
        using (var bmp = new Bitmap(w, h))
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.Transparent);
            if (kind == "branch")
            {
                PixelRect(g, dark, 8, 3, 5, 54); PixelRect(g, wood, 9, 4, 3, 52); PixelRect(g, light, 10, 5, 1, 50);
                PixelRect(g, dark, 3, 18, 7, 5); PixelRect(g, wood, 4, 19, 5, 2); PixelRect(g, dark, 3, 14, 3, 6);
                PixelRect(g, dark, 11, 28, 6, 5); PixelRect(g, wood, 12, 29, 4, 2); PixelRect(g, dark, 15, 24, 3, 6);
                PixelRect(g, dark, 7, 3, 7, 3); PixelRect(g, dark, 7, 54, 7, 3);
            }
            else if (kind == "straight")
            {
                PixelRect(g, dark, 7, 2, 6, 56); PixelRect(g, wood, 8, 3, 4, 54); PixelRect(g, light, 9, 4, 1, 52);
                PixelRect(g, dark, 6, 2, 8, 3); PixelRect(g, dark, 6, 55, 8, 3);
            }
            else if (kind == "stick")
            {
                PixelRect(g, dark, 3, 17, 54, 7); PixelRect(g, wood, 4, 18, 52, 4); PixelRect(g, light, 5, 18, 50, 1);
                PixelRect(g, dark, 3, 16, 3, 9); PixelRect(g, dark, 54, 16, 3, 9);
            }
            else
            {
                PixelRect(g, dark, 10, 17, 27, 7); PixelRect(g, wood, 11, 18, 24, 4); PixelRect(g, light, 12, 18, 22, 1);
                PixelRect(g, dark, 3, 14, 10, 13); PixelRect(g, wood, 4, 15, 8, 11); PixelRect(g, light, 5, 16, 2, 8);
            }
            bmp.Save(path, ImageFormat.Png);
        }
    }

    public static void BuildAlignedWoodIcons(string outDir)
    {
        SaveAlignedWood(Path.Combine(outDir, "树枝.png"), 20, 60, "branch");
        SaveAlignedWood(Path.Combine(outDir, "直树枝.png"), 20, 60, "straight");
        SaveAlignedWood(Path.Combine(outDir, "木棍.png"), 60, 40, "stick");
        SaveAlignedWood(Path.Combine(outDir, "短木棒.png"), 40, 40, "club");
    }

    static Bitmap LoadUnlocked(string path)
    {
        using (var source = new Bitmap(path)) return new Bitmap(source);
    }

    static double[] MeanInterior(Bitmap bmp)
    {
        double r = 0, g = 0, b = 0; int count = 0;
        for (int y = 0; y < bmp.Height; y++) for (int x = 0; x < bmp.Width; x++)
        {
            var c = bmp.GetPixel(x, y);
            if (c.A > 0 && Math.Max(c.R, Math.Max(c.G, c.B)) > 75)
            { r += c.R; g += c.G; b += c.B; count++; }
        }
        return count == 0 ? new double[3] : new[] { r / count, g / count, b / count };
    }

    public static void MatchInteriorColors(string targetPath, string referencePath)
    {
        using (var bmp = LoadUnlocked(targetPath))
        using (var reference = LoadUnlocked(referencePath))
        {
            var target = MeanInterior(bmp); var wanted = MeanInterior(reference);
            int dr = (int)Math.Round(wanted[0] - target[0]);
            int dg = (int)Math.Round(wanted[1] - target[1]);
            int db = (int)Math.Round(wanted[2] - target[2]);
            for (int y = 0; y < bmp.Height; y++) for (int x = 0; x < bmp.Width; x++)
            {
                var c = bmp.GetPixel(x, y);
                if (c.A == 0 || Math.Max(c.R, Math.Max(c.G, c.B)) <= 65) continue;
                bmp.SetPixel(x, y, Color.FromArgb(c.A,
                    Math.Max(0, Math.Min(255, c.R + dr)),
                    Math.Max(0, Math.Min(255, c.G + dg)),
                    Math.Max(0, Math.Min(255, c.B + db))));
            }
            bmp.Save(targetPath, ImageFormat.Png);
        }
    }

    static Color FromHsv(double h, double s, double v, int alpha)
    {
        double c = v * s, x = c * (1 - Math.Abs((h / 60.0) % 2 - 1)), m = v - c;
        double r = 0, g = 0, b = 0;
        if (h < 60) { r = c; g = x; } else if (h < 120) { r = x; g = c; }
        else if (h < 180) { g = c; b = x; } else if (h < 240) { g = x; b = c; }
        else if (h < 300) { r = x; b = c; } else { r = c; b = x; }
        return Color.FromArgb(alpha, (int)Math.Round((r + m) * 255), (int)Math.Round((g + m) * 255), (int)Math.Round((b + m) * 255));
    }

    public static void ShiftYellowPowderToPurple(string path)
    {
        using (var bmp = LoadUnlocked(path))
        {
            for (int y = 0; y < bmp.Height; y++) for (int x = 0; x < bmp.Width; x++)
            {
                var c = bmp.GetPixel(x, y); if (c.A == 0) continue;
                double hue = c.GetHue(), saturation = c.GetSaturation(), value = c.GetBrightness();
                if (hue >= 35 && hue <= 70 && saturation >= 0.42 && value >= 0.28)
                    bmp.SetPixel(x, y, FromHsv(282, saturation, value, c.A));
            }
            bmp.Save(path, ImageFormat.Png);
        }
    }

    public static void RotateIcon90(string path)
    {
        using (var bmp = LoadUnlocked(path))
        {
            bmp.RotateFlip(RotateFlipType.Rotate90FlipNone);
            bmp.Save(path, ImageFormat.Png);
        }
    }

    public static void ClearRegion(string path, int x, int y, int w, int h)
    {
        using (var bmp = LoadUnlocked(path))
        {
            for (int yy = Math.Max(0, y); yy < Math.Min(bmp.Height, y + h); yy++)
                for (int xx = Math.Max(0, x); xx < Math.Min(bmp.Width, x + w); xx++)
                    bmp.SetPixel(xx, yy, Color.Transparent);
            bmp.Save(path, ImageFormat.Png);
        }
    }

    public static void CleanTopLeftComponents(string path)
    {
        using (var bmp = LoadUnlocked(path))
        {
            var visited = new bool[bmp.Width, bmp.Height];
            var directions = new[] { new Point(1, 0), new Point(-1, 0), new Point(0, 1), new Point(0, -1), new Point(1, 1), new Point(-1, -1), new Point(1, -1), new Point(-1, 1) };
            for (int y = 0; y < bmp.Height; y++) for (int x = 0; x < bmp.Width; x++)
            {
                if (visited[x, y] || bmp.GetPixel(x, y).A == 0) continue;
                var component = new List<Point>(); var queue = new Queue<Point>(); queue.Enqueue(new Point(x, y)); visited[x, y] = true;
                while (queue.Count > 0)
                {
                    var p = queue.Dequeue(); component.Add(p);
                    foreach (var d in directions)
                    {
                        int nx = p.X + d.X, ny = p.Y + d.Y;
                        if (nx < 0 || ny < 0 || nx >= bmp.Width || ny >= bmp.Height || visited[nx, ny] || bmp.GetPixel(nx, ny).A == 0) continue;
                        visited[nx, ny] = true; queue.Enqueue(new Point(nx, ny));
                    }
                }
                bool topLeft = component.Count < 40 && component.TrueForAll(p => p.X < 8 && p.Y < 8);
                if (topLeft) foreach (var p in component) bmp.SetPixel(p.X, p.Y, Color.Transparent);
            }
            bmp.Save(path, ImageFormat.Png);
        }
    }

    public static void ReinforceShaftEnds(string path)
    {
        using (var bmp = LoadUnlocked(path))
        {
            int minX = bmp.Width, minY = bmp.Height, maxX = -1, maxY = -1;
            for (int y = 0; y < bmp.Height; y++) for (int x = 0; x < bmp.Width; x++) if (bmp.GetPixel(x, y).A > 0)
            { minX = Math.Min(minX, x); minY = Math.Min(minY, y); maxX = Math.Max(maxX, x); maxY = Math.Max(maxY, y); }
            if (maxX >= 0)
            {
                var dark = Color.FromArgb(70, 40, 23);
                for (int y = minY; y <= maxY; y++) { bmp.SetPixel(minX, y, dark); bmp.SetPixel(maxX, y, dark); }
            }
            bmp.Save(path, ImageFormat.Png);
        }
    }

    static void ProcessOne(string root, string source, string name, int w, int h, int index)
    {
        ProcessSheet(Path.Combine(root, "源图", source + ".jpg"), Path.Combine(root, "成品"),
            new[] { name }, new[] { w }, new[] { h }, Path.Combine(root, "过程预览", name + "_复核.png"), false, 3, index);
    }

    public static void ApplyUserCorrections(string root)
    {
        string source44 = Path.Combine(root, "源图", "修改批次44.jpg");
        string clean44 = Path.Combine(root, "源图", "修改批次44_骨片清理.jpg");
        using (var bmp = LoadUnlocked(source44))
        using (var g = Graphics.FromImage(bmp))
        {
            g.FillRectangle(Brushes.White, 1660, 1490, 240, 330);
            bmp.Save(clean44, ImageFormat.Jpeg);
        }

        ProcessOne(root, "批次03", "晨露", 20, 20, 6);
        ProcessOne(root, "批次06", "驱虫粉", 20, 20, 7);
        ProcessOne(root, "修改批次33", "纤维草", 20, 60, 2);
        ProcessOne(root, "修改批次33", "直树枝", 20, 60, 1);
        ProcessOne(root, "批次05", "整齐羽翎", 20, 40, 6);
        ProcessOne(root, "修改批次28", "碎布_大", 40, 40, 0);
        ProcessOne(root, "批次20", "皮卷", 20, 40, 5);
        ProcessOne(root, "修改批次41", "硬木", 40, 60, 2);
        ProcessOne(root, "修改批次44", "水草", 20, 40, 0);
        ProcessOne(root, "修改批次44", "干草", 40, 60, 1);
        ProcessOne(root, "修改批次44", "芦苇", 20, 40, 2);
        ProcessOne(root, "修改批次44", "原木", 20, 40, 3);
        ProcessOne(root, "修改批次44", "坚韧弓弦", 40, 20, 4);
        ProcessOne(root, "修改批次44", "鲜鱼", 60, 40, 6);
        ProcessOne(root, "修改批次44_骨片清理", "骨片", 20, 20, 8);

        ShiftYellowPowderToPurple(Path.Combine(root, "成品", "驱虫粉.png"));
        ClearRegion(Path.Combine(root, "成品", "直树枝.png"), 12, 5, 8, 18);
        MatchInteriorColors(Path.Combine(root, "成品", "碎布_大.png"), Path.Combine(root, "成品", "碎布.png"));
        MatchInteriorColors(Path.Combine(root, "成品", "皮卷.png"), Path.Combine(root, "成品", "皮革.png"));
        RotateIcon90(Path.Combine(root, "成品", "绷带.png"));
        RotateIcon90(Path.Combine(root, "成品", "普通兽皮_卷起.png"));
        CleanTopLeftComponents(Path.Combine(root, "成品", "干净布片.png"));
        CleanTopLeftComponents(Path.Combine(root, "成品", "碎布.png"));
        ReinforceShaftEnds(Path.Combine(root, "成品", "箭杆.png"));
    }
}