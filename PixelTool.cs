using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

class PixelTool
{
    static readonly string ItemRoot = @"c:\Users\Lenovo\Desktop\场景\道具\成品";
    static readonly string BackupRoot = @"c:\Users\Lenovo\Desktop\场景\备份\道具排队修改_20261217";

    static string SourcePath(string name)
    {
        string[] folders = { "成品", "待放", "待改" };
        foreach (string folder in folders)
        {
            string path = Path.Combine(ItemRoot, "..", folder, name + ".png");
            if (File.Exists(path)) return path;
        }
        return Path.Combine(ItemRoot, "..", "成品", name + ".png");
    }

    static int R(int c) { return (c >> 16) & 255; }
    static int G(int c) { return (c >> 8) & 255; }
    static int B(int c) { return c & 255; }
    static int Distance(int a, int b) { int dr = R(a) - R(b), dg = G(a) - G(b), db = B(a) - B(b); return dr * dr + dg * dg + db * db; }

    static void Backup(string name)
    {
        Directory.CreateDirectory(BackupRoot);
        string source = SourcePath(name);
        string backup = Path.Combine(BackupRoot, name + "_原始.png");
        if (!File.Exists(backup)) File.Copy(source, backup);
    }

    static void SaveWithoutLock(Bitmap original, string source, Action<Bitmap> change, string name)
    {
        string temp = source + ".tmp.png";
        using (Bitmap output = new Bitmap(original.Width, original.Height, PixelFormat.Format32bppArgb))
        {
            change(output);
            output.Save(temp, ImageFormat.Png);
        }
        File.Copy(temp, source, true);
        File.Delete(temp);
    }

    static void Crisp(string name)
    {
        Backup(name);
        string source = SourcePath(name);
        using (Bitmap original = new Bitmap(new MemoryStream(File.ReadAllBytes(source))))
        {
            Dictionary<int, int> counts = new Dictionary<int, int>();
            int darkest = 0xFFFFFF, brightness = 1000;
            for (int y = 0; y < original.Height; y++)
            for (int x = 0; x < original.Width; x++)
            {
                Color p = original.GetPixel(x, y);
                if (p.A < 128) continue;
                int key = (p.R << 16) | (p.G << 8) | p.B;
                counts[key] = counts.ContainsKey(key) ? counts[key] + 1 : 1;
                int light = p.R + p.G + p.B;
                if (light < brightness) { brightness = light; darkest = key; }
            }
            List<KeyValuePair<int, int>> sorted = new List<KeyValuePair<int, int>>(counts);
            sorted.Sort((a, b) => b.Value.CompareTo(a.Value));
            List<int> palette = new List<int>();
            palette.Add(darkest);
            foreach (KeyValuePair<int, int> pair in sorted)
            {
                if (palette.Count >= 8) break;
                bool distinct = true;
                foreach (int selected in palette) if (Distance(pair.Key, selected) < 42 * 42) { distinct = false; break; }
                if (distinct) palette.Add(pair.Key);
            }
            SaveWithoutLock(original, source, output =>
            {
                for (int y = 0; y < original.Height; y++)
                for (int x = 0; x < original.Width; x++)
                {
                    Color p = original.GetPixel(x, y);
                    if (p.A < 128) { output.SetPixel(x, y, Color.Transparent); continue; }
                    int key = (p.R << 16) | (p.G << 8) | p.B, nearest = palette[0], distance = int.MaxValue;
                    foreach (int selected in palette)
                    {
                        int current = Distance(key, selected);
                        if (current < distance) { distance = current; nearest = selected; }
                    }
                    output.SetPixel(x, y, Color.FromArgb(255, R(nearest), G(nearest), B(nearest)));
                }
            }, name);
            Console.WriteLine(name + ": " + counts.Count + " colors -> " + palette.Count + " colors");
        }
    }

    static void Lengthen(string name, int targetHeight)
    {
        Backup(name);
        string source = SourcePath(name);
        using (Bitmap original = new Bitmap(new MemoryStream(File.ReadAllBytes(source))))
        {
            int minX = original.Width, minY = original.Height, maxX = -1, maxY = -1;
            for (int y = 0; y < original.Height; y++)
            for (int x = 0; x < original.Width; x++)
            {
                if (original.GetPixel(x, y).A < 128) continue;
                minX = Math.Min(minX, x); minY = Math.Min(minY, y); maxX = Math.Max(maxX, x); maxY = Math.Max(maxY, y);
            }
            if (maxX < 0) throw new Exception(name + " 没有可见像素");
            int sourceW = maxX - minX + 1, sourceH = maxY - minY + 1;
            int targetW = Math.Min(original.Width, Math.Max(14, sourceW));
            int targetH = Math.Min(original.Height, Math.Max(sourceH, targetHeight));
            int destX = (original.Width - targetW) / 2, destY = (original.Height - targetH) / 2;
            SaveWithoutLock(original, source, output =>
            {
                for (int y = 0; y < targetH; y++)
                for (int x = 0; x < targetW; x++)
                {
                    int sx = minX + Math.Min(sourceW - 1, x * sourceW / targetW);
                    int sy = minY + Math.Min(sourceH - 1, y * sourceH / targetH);
                    Color p = original.GetPixel(sx, sy);
                    output.SetPixel(destX + x, destY + y, p.A < 128 ? Color.Transparent : p);
                }
            }, name);
            Console.WriteLine(name + ": " + sourceW + "x" + sourceH + " -> " + targetW + "x" + targetH);
        }
    }

    static void Rotate(string name, bool counterClockwise)
    {
        Backup(name);
        string source = SourcePath(name), temp = source + ".tmp.png";
        using (Bitmap original = new Bitmap(new MemoryStream(File.ReadAllBytes(source))))
        {
            int w = original.Width, h = original.Height;
            using (Bitmap output = new Bitmap(h, w, PixelFormat.Format32bppArgb))
            {
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int dx = counterClockwise ? y : h - 1 - y, dy = counterClockwise ? w - 1 - x : x;
                    output.SetPixel(dx, dy, original.GetPixel(x, y));
                }
                output.Save(temp, ImageFormat.Png);
            }
            File.Copy(temp, source, true); File.Delete(temp);
            Console.WriteLine(name + ": rotated " + (counterClockwise ? "CCW" : "CW") + " to " + h + "x" + w);
        }
    }

    static void FitSubject(string name, int canvasW, int canvasH, int subjectW, int subjectH)
    {
        Backup(name);
        string source = SourcePath(name), temp = source + ".tmp.png";
        using (Bitmap original = new Bitmap(new MemoryStream(File.ReadAllBytes(source))))
        {
            int minX = original.Width, minY = original.Height, maxX = -1, maxY = -1;
            for (int y = 0; y < original.Height; y++)
            for (int x = 0; x < original.Width; x++)
            {
                if (original.GetPixel(x, y).A < 128) continue;
                minX = Math.Min(minX, x); minY = Math.Min(minY, y); maxX = Math.Max(maxX, x); maxY = Math.Max(maxY, y);
            }
            int sourceW = maxX - minX + 1, sourceH = maxY - minY + 1;
            int destX = (canvasW - subjectW) / 2, destY = (canvasH - subjectH) / 2;
            using (Bitmap output = new Bitmap(canvasW, canvasH, PixelFormat.Format32bppArgb))
            {
                for (int y = 0; y < subjectH; y++)
                for (int x = 0; x < subjectW; x++)
                {
                    int sx = minX + Math.Min(sourceW - 1, x * sourceW / subjectW);
                    int sy = minY + Math.Min(sourceH - 1, y * sourceH / subjectH);
                    Color p = original.GetPixel(sx, sy);
                    output.SetPixel(destX + x, destY + y, p.A < 128 ? Color.Transparent : p);
                }
                output.Save(temp, ImageFormat.Png);
            }
            File.Copy(temp, source, true); File.Delete(temp);
            Console.WriteLine(name + ": " + sourceW + "x" + sourceH + " -> canvas " + canvasW + "x" + canvasH + ", subject " + subjectW + "x" + subjectH);
        }
    }

    static void RotateAngle(string name, double degrees)
    {
        Backup(name);
        string source = SourcePath(name), temp = source + ".tmp.png";
        using (Bitmap original = new Bitmap(new MemoryStream(File.ReadAllBytes(source))))
        {
            double angle = degrees * Math.PI / 180.0, cos = Math.Cos(angle), sin = Math.Sin(angle);
            double center = (original.Width - 1) / 2.0, centerY = (original.Height - 1) / 2.0;
            using (Bitmap output = new Bitmap(original.Width, original.Height, PixelFormat.Format32bppArgb))
            {
                for (int y = 0; y < original.Height; y++)
                for (int x = 0; x < original.Width; x++)
                {
                    double dx = x - center, dy = y - centerY;
                    int sx = (int)Math.Round(cos * dx - sin * dy + center);
                    int sy = (int)Math.Round(sin * dx + cos * dy + centerY);
                    if (sx >= 0 && sx < original.Width && sy >= 0 && sy < original.Height)
                        output.SetPixel(x, y, original.GetPixel(sx, sy));
                }
                output.Save(temp, ImageFormat.Png);
            }
            File.Copy(temp, source, true); File.Delete(temp);
            Console.WriteLine(name + ": rotated " + degrees + " degrees");
        }
    }

    static void CompleteLog()
    {
        const string name = "原木";
        Backup(name);
        string source = SourcePath(name), temp = source + ".tmp.png";
        using (Bitmap original = new Bitmap(new MemoryStream(File.ReadAllBytes(source))))
        {
            int minX = original.Width, maxX = -1;
            for (int y = 0; y < original.Height; y++)
            for (int x = 0; x < original.Width; x++)
            {
                if (original.GetPixel(x, y).A < 128) continue;
                minX = Math.Min(minX, x); maxX = Math.Max(maxX, x);
            }
            int sourceW = maxX - minX + 1, sourceH = original.Height, targetH = 34, destX = (20 - sourceW) / 2;
            using (Bitmap output = new Bitmap(20, 40, PixelFormat.Format32bppArgb))
            {
                for (int y = 0; y < targetH; y++)
                for (int x = 0; x < sourceW; x++)
                {
                    int sy = Math.Min(sourceH - 1, y * sourceH / targetH);
                    Color p = original.GetPixel(minX + x, sy);
                    output.SetPixel(destX + x, y, p.A < 128 ? Color.Transparent : p);
                }
                for (int sy = 0; sy < 6; sy++)
                for (int x = 0; x < sourceW; x++)
                {
                    Color p = original.GetPixel(minX + x, sy);
                    if (p.A >= 128) output.SetPixel(destX + x, 38 - sy, p);
                }
                output.Save(temp, ImageFormat.Png);
            }
            File.Copy(temp, source, true); File.Delete(temp);
            Console.WriteLine(name + ": added a complete bottom wood section");
        }
    }

    static void CompleteWaterGrass()
    {
        const string name = "水草";
        Backup(name);
        string source = SourcePath(name);
        using (Bitmap original = new Bitmap(new MemoryStream(File.ReadAllBytes(source))))
        {
            SaveWithoutLock(original, source, output =>
            {
                for (int y = 0; y < original.Height; y++)
                for (int x = 0; x < original.Width; x++) output.SetPixel(x, y, original.GetPixel(x, y));
                int[] bases = { 1, 2, 6, 7, 8, 10, 11, 12 };
                foreach (int x in bases) output.SetPixel(x, 33, original.GetPixel(x, 32));
                int[] tips = { 2, 7, 11 };
                foreach (int x in tips) output.SetPixel(x, 34, original.GetPixel(x, 32));
            }, name);
            Console.WriteLine(name + ": completed three separate stem tips");
        }
    }

    static void CreateRedraw(string name, int width, int height, Action<Graphics> draw)
    {
        Backup(name);
        string source = SourcePath(name), temp = source + ".tmp.png";
        using (Bitmap output = new Bitmap(width, height, PixelFormat.Format32bppArgb))
        {
            using (Graphics g = Graphics.FromImage(output))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.None;
                g.Clear(Color.Transparent);
                draw(g);
            }
            output.Save(temp, ImageFormat.Png);
        }
        File.Copy(temp, source, true); File.Delete(temp);
        Console.WriteLine(name + ": redrawn as " + width + "x" + height + " pixel art");
    }

    static void RedrawBandage()
    {
        CreateRedraw("绷带", 20, 20, g =>
        {
            Color dark = Color.FromArgb(255, 67, 49, 52), shade = Color.FromArgb(255, 181, 157, 133);
            Color cloth = Color.FromArgb(255, 224, 207, 178), light = Color.FromArgb(255, 250, 236, 207);
            using (Pen outline = new Pen(dark), detail = new Pen(shade), highlight = new Pen(light))
            using (Brush darkBrush = new SolidBrush(dark), clothBrush = new SolidBrush(cloth), lightBrush = new SolidBrush(light), shadeBrush = new SolidBrush(shade))
            {
                Point[] tail = { new Point(2, 8), new Point(7, 7), new Point(9, 10), new Point(8, 16), new Point(3, 16), new Point(3, 14), new Point(2, 14) };
                g.FillPolygon(clothBrush, tail); g.DrawPolygon(outline, tail);
                Point[] roll = { new Point(7, 5), new Point(12, 4), new Point(15, 6), new Point(15, 14), new Point(12, 16), new Point(7, 16), new Point(5, 13), new Point(5, 8) };
                g.FillPolygon(lightBrush, roll); g.DrawPolygon(outline, roll);
                g.FillRectangle(clothBrush, 7, 8, 6, 3); g.FillRectangle(clothBrush, 7, 13, 6, 2);
                g.DrawLine(detail, 7, 7, 11, 7); g.DrawLine(detail, 7, 12, 11, 12); g.DrawLine(detail, 4, 11, 6, 11);
                g.FillEllipse(clothBrush, 11, 4, 7, 12); g.DrawEllipse(outline, 11, 4, 7, 12);
                g.FillEllipse(shadeBrush, 13, 7, 3, 6); g.DrawEllipse(outline, 13, 7, 3, 6);
                g.DrawLine(highlight, 13, 6, 15, 6);
                g.FillRectangle(darkBrush, 14, 10, 1, 1);
            }
        });
    }

    static void RedrawBoneShard()
    {
        CreateRedraw("骨片", 20, 20, g =>
        {
            Color dark = Color.FromArgb(255, 67, 49, 52), shade = Color.FromArgb(255, 183, 157, 118);
            Color bone = Color.FromArgb(255, 229, 211, 166), light = Color.FromArgb(255, 252, 237, 196);
            using (Pen outline = new Pen(dark), detail = new Pen(shade), highlight = new Pen(light))
            using (Brush darkBrush = new SolidBrush(dark), boneBrush = new SolidBrush(bone), lightBrush = new SolidBrush(light), shadeBrush = new SolidBrush(shade))
            {
                Point[] shard = { new Point(2, 13), new Point(4, 11), new Point(7, 11), new Point(11, 7), new Point(12, 4), new Point(14, 2), new Point(16, 3), new Point(16, 5), new Point(18, 6), new Point(17, 9), new Point(15, 10), new Point(13, 9), new Point(9, 13), new Point(8, 16), new Point(6, 17), new Point(5, 15), new Point(3, 17), new Point(2, 15) };
                g.FillPolygon(boneBrush, shard); g.DrawPolygon(outline, shard);
                Point[] lit = { new Point(5, 12), new Point(8, 12), new Point(12, 8), new Point(13, 5), new Point(14, 4), new Point(15, 5), new Point(14, 7), new Point(12, 9), new Point(9, 11), new Point(7, 14), new Point(6, 14) };
                g.FillPolygon(lightBrush, lit);
                Point[] shadow = { new Point(3, 14), new Point(5, 13), new Point(7, 14), new Point(8, 13), new Point(8, 16), new Point(6, 17), new Point(5, 15), new Point(3, 17), new Point(2, 15) };
                g.FillPolygon(shadeBrush, shadow);
                g.DrawLine(detail, 10, 10, 12, 10); g.DrawLine(detail, 12, 10, 13, 8); g.DrawLine(highlight, 13, 4, 14, 3);
                g.FillRectangle(darkBrush, 4, 13, 1, 1); g.FillRectangle(darkBrush, 7, 15, 1, 1);
            }
        });
    }

    static void RedrawRolledHide()
    {
        CreateRedraw("普通兽皮_卷起", 60, 20, g =>
        {
            Color dark = Color.FromArgb(255, 61, 42, 36), edge = Color.FromArgb(255, 105, 67, 43);
            Color mid = Color.FromArgb(255, 153, 99, 57), tan = Color.FromArgb(255, 194, 143, 88), light = Color.FromArgb(255, 220, 179, 121);
            using (Pen outline = new Pen(dark), detail = new Pen(edge), highlight = new Pen(light))
            using (Brush darkBrush = new SolidBrush(dark), edgeBrush = new SolidBrush(edge), midBrush = new SolidBrush(mid), tanBrush = new SolidBrush(tan), lightBrush = new SolidBrush(light))
            {
                Point[] flap = { new Point(2, 7), new Point(6, 5), new Point(9, 2), new Point(13, 3), new Point(14, 6), new Point(21, 5), new Point(24, 2), new Point(28, 3), new Point(29, 6), new Point(39, 4), new Point(46, 6), new Point(46, 14), new Point(38, 16), new Point(30, 14), new Point(27, 18), new Point(23, 17), new Point(21, 14), new Point(14, 15), new Point(12, 18), new Point(8, 17), new Point(7, 14), new Point(3, 13) };
                g.FillPolygon(tanBrush, flap); g.DrawPolygon(outline, flap);
                Point[] lowerEdge = { new Point(3, 11), new Point(8, 12), new Point(14, 12), new Point(21, 11), new Point(29, 12), new Point(38, 13), new Point(46, 11), new Point(46, 14), new Point(38, 16), new Point(30, 14), new Point(27, 18), new Point(23, 17), new Point(21, 14), new Point(14, 15), new Point(12, 18), new Point(8, 17), new Point(7, 14), new Point(3, 13) };
                g.FillPolygon(midBrush, lowerEdge); g.DrawLine(detail, 8, 12, 13, 12); g.DrawLine(detail, 23, 12, 28, 12);
                Point[] rollBody = { new Point(35, 5), new Point(48, 3), new Point(53, 5), new Point(53, 14), new Point(48, 16), new Point(35, 14) };
                g.FillPolygon(midBrush, rollBody); g.DrawPolygon(outline, rollBody);
                g.FillRectangle(tanBrush, 37, 6, 11, 5); g.DrawLine(highlight, 38, 6, 47, 5);
                g.FillEllipse(tanBrush, 47, 3, 10, 13); g.DrawEllipse(outline, 47, 3, 10, 13);
                g.FillEllipse(edgeBrush, 50, 6, 5, 7); g.DrawEllipse(outline, 50, 6, 5, 7);
                g.FillEllipse(lightBrush, 52, 8, 2, 3); g.DrawLine(outline, 52, 10, 54, 10);
                g.DrawLine(detail, 39, 12, 46, 12); g.DrawLine(highlight, 10, 6, 13, 6); g.DrawLine(highlight, 17, 8, 26, 7);
            }
        });
    }

    static void RedrawThickLeather()
    {
        CreateRedraw("厚皮革", 40, 40, g =>
        {
            Color dark = Color.FromArgb(255, 54, 36, 34), edge = Color.FromArgb(255, 88, 51, 39);
            Color mid = Color.FromArgb(255, 128, 75, 51), top = Color.FromArgb(255, 157, 96, 63), light = Color.FromArgb(255, 184, 123, 79);
            using (Pen outline = new Pen(dark), detail = new Pen(edge), highlight = new Pen(light))
            using (Brush edgeBrush = new SolidBrush(edge), midBrush = new SolidBrush(mid), topBrush = new SolidBrush(top), lightBrush = new SolidBrush(light))
            {
                Point[] underside = { new Point(5, 10), new Point(10, 5), new Point(29, 4), new Point(35, 8), new Point(36, 28), new Point(31, 35), new Point(11, 36), new Point(4, 30) };
                g.FillPolygon(edgeBrush, underside); g.DrawPolygon(outline, underside);
                Point[] middle = { new Point(5, 8), new Point(10, 4), new Point(29, 3), new Point(34, 7), new Point(34, 26), new Point(30, 32), new Point(11, 33), new Point(5, 28) };
                g.FillPolygon(midBrush, middle); g.DrawPolygon(outline, middle);
                Point[] surface = { new Point(7, 9), new Point(11, 5), new Point(27, 5), new Point(32, 8), new Point(32, 23), new Point(28, 28), new Point(12, 29), new Point(7, 26) };
                g.FillPolygon(topBrush, surface);
                Point[] thickEdge = { new Point(7, 25), new Point(12, 28), new Point(28, 27), new Point(32, 22), new Point(32, 27), new Point(29, 31), new Point(12, 32), new Point(7, 28) };
                g.FillPolygon(edgeBrush, thickEdge); g.DrawLine(outline, 12, 29, 28, 28); g.DrawLine(detail, 12, 31, 28, 30);
                Point[] fold = { new Point(26, 5), new Point(32, 8), new Point(29, 13), new Point(26, 10) };
                g.FillPolygon(lightBrush, fold); g.DrawPolygon(outline, fold);
                g.DrawLine(highlight, 11, 8, 22, 7); g.DrawLine(detail, 10, 23, 15, 25); g.DrawLine(detail, 28, 16, 29, 20);
            }
        });
    }

    static void RedrawLightLeatherStrip()
    {
        CreateRedraw("轻质皮条", 40, 20, g =>
        {
            Color dark = Color.FromArgb(255, 61, 42, 36), edge = Color.FromArgb(255, 132, 87, 54);
            Color tan = Color.FromArgb(255, 204, 156, 98), light = Color.FromArgb(255, 235, 196, 137);
            using (Pen outline = new Pen(dark), detail = new Pen(edge), highlight = new Pen(light))
            using (Brush darkBrush = new SolidBrush(dark), edgeBrush = new SolidBrush(edge), tanBrush = new SolidBrush(tan))
            {
                Point[] underside = { new Point(2, 8), new Point(7, 6), new Point(34, 5), new Point(38, 7), new Point(37, 13), new Point(32, 15), new Point(6, 16), new Point(2, 13) };
                g.FillPolygon(edgeBrush, underside); g.DrawPolygon(outline, underside);
                Point[] strap = { new Point(2, 6), new Point(7, 4), new Point(34, 3), new Point(38, 5), new Point(37, 10), new Point(32, 12), new Point(6, 13), new Point(2, 11) };
                g.FillPolygon(tanBrush, strap); g.DrawPolygon(outline, strap);
                g.DrawLine(highlight, 7, 6, 31, 5); g.DrawLine(detail, 7, 11, 29, 10);
                g.FillRectangle(darkBrush, 31, 6, 2, 2); g.FillRectangle(darkBrush, 35, 6, 2, 2);
                g.DrawLine(outline, 4, 7, 4, 10);
            }
        });
    }

    static void RemoveOilWhiteCenter()
    {
        const string name = "润滑油";
        Backup(name);
        string source = SourcePath(name);
        using (Bitmap original = new Bitmap(new MemoryStream(File.ReadAllBytes(source))))
        {
            SaveWithoutLock(original, source, output =>
            {
                for (int y = 0; y < original.Height; y++)
                for (int x = 0; x < original.Width; x++)
                {
                    Color p = original.GetPixel(x, y);
                    bool whiteCenter = x >= 5 && x <= 14 && y >= 7 && y <= 15 && p.A >= 128 && p.R > 170 && p.G > 170 && p.B > 130;
                    bool whiteCap = x >= 8 && x <= 14 && y >= 4 && y <= 7 && p.A >= 128 && p.R > 170 && p.G > 170 && p.B > 170;
                    output.SetPixel(x, y, whiteCap ? Color.FromArgb(p.A, 112, 112, 112) : (whiteCenter ? Color.FromArgb(p.A, 224, 164, 54) : p));
                }
            }, name);
            Console.WriteLine(name + ": removed only the pale center block");
        }
    }

    static void RemoveCommonPartsTopLeft()
    {
        const string name = "常见小零件";
        Backup(name);
        string source = SourcePath(name);
        using (Bitmap original = new Bitmap(new MemoryStream(File.ReadAllBytes(source))))
        {
            SaveWithoutLock(original, source, output =>
            {
                for (int y = 0; y < original.Height; y++)
                for (int x = 0; x < original.Width; x++)
                    output.SetPixel(x, y, x >= 1 && x <= 2 && y >= 1 && y <= 2 ? Color.Transparent : original.GetPixel(x, y));
            }, name);
            Console.WriteLine(name + ": removed only the separate 2x2 top-left mark");
        }
    }

    static void RedrawFastener()
    {
        CreateRedraw("精巧扣件", 20, 20, g =>
        {
            Color dark = Color.FromArgb(255, 55, 43, 43), shade = Color.FromArgb(255, 126, 83, 47);
            Color metal = Color.FromArgb(255, 193, 143, 77), light = Color.FromArgb(255, 236, 198, 126);
            using (Pen outline = new Pen(dark), detail = new Pen(shade), highlight = new Pen(light))
            using (Brush darkBrush = new SolidBrush(dark), metalBrush = new SolidBrush(metal), lightBrush = new SolidBrush(light))
            {
                Point[] outer = { new Point(4, 4), new Point(15, 4), new Point(18, 7), new Point(18, 13), new Point(15, 16), new Point(4, 16), new Point(2, 13), new Point(2, 7) };
                g.FillPolygon(darkBrush, outer);
                Point[] face = { new Point(5, 5), new Point(14, 5), new Point(16, 7), new Point(16, 12), new Point(14, 14), new Point(5, 14), new Point(3, 12), new Point(3, 8) };
                g.FillPolygon(metalBrush, face);
                Point[] hole = { new Point(6, 7), new Point(12, 7), new Point(14, 8), new Point(14, 11), new Point(12, 12), new Point(6, 12), new Point(5, 11), new Point(5, 8) };
                g.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
                g.FillPolygon(Brushes.Transparent, hole);
                g.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceOver;
                g.DrawPolygon(outline, hole);
                g.FillRectangle(darkBrush, 8, 5, 3, 10); g.FillRectangle(lightBrush, 9, 6, 1, 8);
                g.FillRectangle(darkBrush, 10, 8, 6, 3); g.FillRectangle(lightBrush, 11, 8, 4, 1);
                g.FillRectangle(darkBrush, 3, 9, 2, 2); g.FillRectangle(darkBrush, 15, 9, 2, 2);
                g.DrawLine(highlight, 5, 5, 13, 5); g.DrawLine(detail, 5, 14, 13, 14);
            }
        });
    }

    static void RedrawBeeswax()
    {
        CreateRedraw("蜂蜡", 20, 20, g =>
        {
            Color dark = Color.FromArgb(255, 74, 48, 31), edge = Color.FromArgb(255, 177, 105, 28);
            Color wax = Color.FromArgb(255, 232, 170, 48), light = Color.FromArgb(255, 251, 211, 91);
            using (Pen outline = new Pen(dark), cells = new Pen(edge), highlight = new Pen(light))
            using (Brush darkBrush = new SolidBrush(dark), edgeBrush = new SolidBrush(edge), waxBrush = new SolidBrush(wax), lightBrush = new SolidBrush(light))
            {
                Point[] block = { new Point(3, 6), new Point(7, 3), new Point(16, 4), new Point(18, 7), new Point(17, 15), new Point(13, 18), new Point(4, 16), new Point(2, 13) };
                g.FillPolygon(darkBrush, block);
                Point[] side = { new Point(3, 7), new Point(17, 7), new Point(16, 14), new Point(12, 16), new Point(4, 15), new Point(3, 12) };
                g.FillPolygon(edgeBrush, side);
                Point[] top = { new Point(4, 6), new Point(8, 4), new Point(15, 5), new Point(17, 7), new Point(14, 13), new Point(5, 13), new Point(3, 10) };
                g.FillPolygon(waxBrush, top); g.DrawPolygon(outline, top);
                g.FillPolygon(lightBrush, new Point[] { new Point(5, 6), new Point(8, 5), new Point(14, 6), new Point(15, 7), new Point(6, 8) });
                g.DrawPolygon(cells, new Point[] { new Point(6, 8), new Point(8, 7), new Point(10, 8), new Point(10, 10), new Point(8, 11), new Point(6, 10) });
                g.DrawPolygon(cells, new Point[] { new Point(11, 8), new Point(13, 7), new Point(15, 8), new Point(15, 10), new Point(13, 11), new Point(11, 10) });
                g.DrawPolygon(cells, new Point[] { new Point(8, 12), new Point(10, 11), new Point(12, 12), new Point(12, 14), new Point(10, 15), new Point(8, 14) });
                g.DrawLine(highlight, 5, 6, 9, 5); g.DrawLine(outline, 4, 15, 12, 16);
            }
        });
    }

    static void RedrawPaper()
    {
        CreateRedraw("纸张", 40, 20, g =>
        {
            Color dark = Color.FromArgb(255, 73, 61, 57), shade = Color.FromArgb(255, 188, 180, 164);
            Color paper = Color.FromArgb(255, 239, 233, 214), light = Color.FromArgb(255, 255, 250, 233);
            using (Pen outline = new Pen(dark), detail = new Pen(shade), highlight = new Pen(light))
            using (Brush darkBrush = new SolidBrush(dark), shadeBrush = new SolidBrush(shade), paperBrush = new SolidBrush(paper), lightBrush = new SolidBrush(light))
            {
                g.FillRectangle(darkBrush, 3, 4, 31, 13); g.FillRectangle(shadeBrush, 4, 5, 29, 11);
                Point[] sheet = { new Point(6, 2), new Point(30, 2), new Point(35, 7), new Point(35, 16), new Point(6, 16) };
                g.FillPolygon(darkBrush, sheet);
                Point[] face = { new Point(7, 3), new Point(29, 3), new Point(34, 8), new Point(34, 15), new Point(7, 15) };
                g.FillPolygon(lightBrush, face);
                g.FillRectangle(paperBrush, 8, 9, 25, 5);
                Point[] fold = { new Point(29, 3), new Point(34, 8), new Point(29, 8) };
                g.FillPolygon(shadeBrush, fold); g.DrawPolygon(outline, fold);
                g.DrawLine(detail, 10, 7, 24, 7); g.DrawLine(detail, 10, 10, 28, 10); g.DrawLine(detail, 10, 13, 25, 13);
                g.DrawLine(highlight, 8, 4, 24, 4);
            }
        });
    }

    static void RemovePotTopLeft()
    {
        const string name = "小陶瓶";
        Backup(name);
        string source = SourcePath(name);
        using (Bitmap original = new Bitmap(new MemoryStream(File.ReadAllBytes(source))))
        {
            SaveWithoutLock(original, source, output =>
            {
                for (int y = 0; y < original.Height; y++)
                for (int x = 0; x < original.Width; x++)
                    output.SetPixel(x, y, x >= 2 && x <= 3 && y == 2 ? Color.Transparent : original.GetPixel(x, y));
            }, name);
            Console.WriteLine(name + ": removed only the two detached top-left pixels");
        }
    }

    static void CompleteSignpost()
    {
        const string name = "路标木牌";
        Backup(name);
        string source = SourcePath(name), temp = source + ".tmp.png";
        using (Bitmap original = new Bitmap(new MemoryStream(File.ReadAllBytes(source))))
        using (Bitmap output = new Bitmap(60, 80, PixelFormat.Format32bppArgb))
        {
            for (int y = 0; y < original.Height; y++)
            for (int x = 0; x < original.Width; x++) output.SetPixel(x, y, original.GetPixel(x, y));
            for (int y = 60; y < 78; y++)
            for (int x = 0; x < original.Width; x++)
            {
                int sy = Math.Min(59, 50 + (y - 60) * 9 / 17);
                output.SetPixel(x, y, original.GetPixel(x, sy));
            }
            output.Save(temp, ImageFormat.Png);
            File.Copy(temp, source, true); File.Delete(temp);
            Console.WriteLine(name + ": canvas 60x80, post extended and bottom completed");
        }
    }

    static void RedrawEmptyHoneyJar()
    {
        CreateRedraw("空蜜罐", 40, 40, g =>
        {
            Color dark = Color.FromArgb(255, 60, 40, 34), edge = Color.FromArgb(255, 108, 64, 40);
            Color clay = Color.FromArgb(255, 165, 104, 57), light = Color.FromArgb(255, 211, 154, 91), inside = Color.FromArgb(255, 74, 45, 34);
            using (Pen outline = new Pen(dark), detail = new Pen(edge), highlight = new Pen(light))
            using (Brush darkBrush = new SolidBrush(dark), edgeBrush = new SolidBrush(edge), clayBrush = new SolidBrush(clay), lightBrush = new SolidBrush(light), insideBrush = new SolidBrush(inside))
            {
                Point[] body = { new Point(12, 9), new Point(28, 9), new Point(30, 14), new Point(34, 20), new Point(34, 31), new Point(30, 37), new Point(10, 37), new Point(6, 31), new Point(6, 20), new Point(10, 14) };
                g.FillPolygon(darkBrush, body);
                Point[] face = { new Point(12, 11), new Point(28, 11), new Point(29, 15), new Point(32, 20), new Point(32, 30), new Point(29, 35), new Point(11, 35), new Point(8, 30), new Point(8, 20), new Point(11, 15) };
                g.FillPolygon(clayBrush, face);
                Point[] shade = { new Point(8, 20), new Point(12, 16), new Point(13, 34), new Point(11, 35), new Point(8, 30) };
                g.FillPolygon(edgeBrush, shade);
                g.DrawLine(highlight, 27, 17, 30, 21); g.DrawLine(highlight, 30, 23, 30, 29); g.DrawLine(detail, 13, 35, 27, 35);
                g.FillEllipse(darkBrush, 10, 4, 20, 11); g.FillEllipse(lightBrush, 11, 5, 18, 8); g.FillEllipse(insideBrush, 13, 7, 14, 5);
                g.DrawEllipse(outline, 10, 4, 20, 11); g.DrawEllipse(outline, 13, 7, 14, 5);
                g.DrawLine(detail, 15, 11, 25, 11); g.DrawLine(highlight, 13, 5, 25, 5);
            }
        });
    }

    static void Main(string[] args)
    {
        string command = args[0];
        if (command == "potstopleft") { RemovePotTopLeft(); return; }
        if (command == "signpost") { CompleteSignpost(); return; }
        if (command == "emptyhoneyjar") { RedrawEmptyHoneyJar(); return; }
        if (command == "partstopleft") { RemoveCommonPartsTopLeft(); return; }
        if (command == "fastener") { RedrawFastener(); return; }
        if (command == "beeswax") { RedrawBeeswax(); return; }
        if (command == "paper") { RedrawPaper(); return; }
        if (command == "rolledhide") { RedrawRolledHide(); return; }
        if (command == "thickleather") { RedrawThickLeather(); return; }
        if (command == "lightstrip") { RedrawLightLeatherStrip(); return; }
        if (command == "oilcenter") { RemoveOilWhiteCenter(); return; }
        if (command == "bandage") { RedrawBandage(); return; }
        if (command == "boneshard") { RedrawBoneShard(); return; }
        if (command == "watergrass") { CompleteWaterGrass(); return; }
        if (command == "log") { CompleteLog(); return; }
        if (command == "rotate") { bool ccw = args[1] == "ccw"; for (int i = 2; i < args.Length; i++) Rotate(args[i], ccw); return; }
        if (command == "rotateangle") { RotateAngle(args[2], double.Parse(args[1])); return; }
        if (command == "fit") { FitSubject(args[1], int.Parse(args[2]), int.Parse(args[3]), int.Parse(args[4]), int.Parse(args[5])); return; }
        if (command == "crisp") { for (int i = 1; i < args.Length; i++) Crisp(args[i]); return; }
        if (command == "lengthen") { int height = int.Parse(args[1]); for (int i = 2; i < args.Length; i++) Lengthen(args[i], height); return; }
        throw new Exception("未知命令");
    }
}
