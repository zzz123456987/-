using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

public static class ItemOverviewBuilder
{
    static void CleanWhiteHoles(string path)
    {
        Bitmap bmp;
        using (var src = new Bitmap(path)) bmp = new Bitmap(src);
        for (int y = 0; y < bmp.Height; y++)
            for (int x = 0; x < bmp.Width; x++)
            {
                Color c = bmp.GetPixel(x, y);
                if (c.A > 0 && c.R >= 245 && c.G >= 245 && c.B >= 245)
                    bmp.SetPixel(x, y, Color.Transparent);
            }
        bmp.Save(path, ImageFormat.Png);
        bmp.Dispose();
    }

    public static void Build(string csvPath, string iconDir, string outputPath)
    {
        string[] lines = File.ReadAllLines(csvPath);
        var errors = new List<string>();
        var items = new List<string[]>();
        for (int i = 1; i < lines.Length; i++)
            if (!string.IsNullOrWhiteSpace(lines[i])) items.Add(lines[i].Split(','));

        var groups = new List<KeyValuePair<string, List<string[]>>>();
        foreach (string[] item in items)
        {
            string category = item.Length > 6 ? item[6] : "道具";
            if (groups.Count == 0 || groups[groups.Count - 1].Key != category)
                groups.Add(new KeyValuePair<string, List<string[]>>(category, new List<string[]>()));
            groups[groups.Count - 1].Value.Add(item);
        }

        var clean = new HashSet<string>(new string[]{"旧纽扣","旧绳","草绳","粗麻绳","软藤","旧齿轮","藤条","皮绳","坚韧弓弦","骨针"});
        int cols = 7, cellW = 150, cellH = 170, headerH = 38, gap = 10;
        int totalH = 20;
        foreach (var group in groups)
            totalH += headerH + ((group.Value.Count + cols - 1) / cols) * cellH + gap;

        using (var sheet = new Bitmap(cols * cellW, totalH))
        using (var g = Graphics.FromImage(sheet))
        using (var nameFont = new Font("Microsoft YaHei", 10))
        using (var sizeFont = new Font("Microsoft YaHei", 8))
        using (var categoryFont = new Font("Microsoft YaHei", 13, FontStyle.Bold))
        using (var brush = new SolidBrush(Color.FromArgb(48, 42, 36)))
        using (var nonItemBrush = new SolidBrush(Color.FromArgb(135, 55, 42)))
        using (var categoryBrush = new SolidBrush(Color.FromArgb(245, 239, 218)))
        using (var headerBrush = new SolidBrush(Color.FromArgb(70, 75, 58)))
        {
            g.Clear(Color.FromArgb(228, 225, 217));
            int yCursor = 10;
            foreach (var group in groups)
            {
                g.FillRectangle(headerBrush, 10, yCursor, cols * cellW - 20, 30);
                g.DrawString(group.Key + "  ·  " + group.Value.Count + " 项", categoryFont, categoryBrush, 22, yCursor + 3);
                yCursor += headerH;

                for (int n = 0; n < group.Value.Count; n++)
                {
                    string[] p = group.Value[n];
                    string name = p[1];
                    int ew = int.Parse(p[4]), eh = int.Parse(p[5]);
                    string path = Path.Combine(iconDir, name + ".png");
                    if (!File.Exists(path)) { errors.Add(name + ": missing"); continue; }
                    bool frozenCategory = p.Length > 6 && (p[6].StartsWith("11 ") || p[6].StartsWith("12 ") || p[6].StartsWith("13 ") || p[6].StartsWith("14 ") || p[6].StartsWith("15 "));
                    if (clean.Contains(name) && !frozenCategory) CleanWhiteHoles(path);

                    int col = n % cols, row = n / cols;
                    int ox = col * cellW, oy = yCursor + row * cellH;
                    using (var icon = new Bitmap(path))
                    {
                        if (icon.Width != ew || icon.Height != eh)
                            errors.Add(name + ": " + icon.Width + "x" + icon.Height + " expected " + ew + "x" + eh);
                        bool transparent = false, content = false;
                        for (int y = 0; y < icon.Height; y++)
                            for (int x = 0; x < icon.Width; x++)
                            {
                                byte a = icon.GetPixel(x, y).A;
                                if (a == 0) transparent = true;
                                if (a > 0) content = true;
                            }
                        if (!transparent) errors.Add(name + ": no transparent pixels");
                        if (!content) errors.Add(name + ": empty image");

                        for (int y = 0; y < 130; y += 10)
                            for (int x = 0; x < cellW; x += 10)
                            {
                                Color bc = ((x / 10 + y / 10) % 2 == 0) ? Color.FromArgb(241, 239, 233) : Color.FromArgb(207, 205, 198);
                                using (var b = new SolidBrush(bc)) g.FillRectangle(b, ox + x, oy + y, Math.Min(10, cellW - x), 10);
                            }
                        int scale = Math.Max(1, Math.Min(120 / icon.Width, 120 / icon.Height));
                        int dw = icon.Width * scale, dh = icon.Height * scale;
                        int dx = ox + (cellW - dw) / 2, dy = oy + (126 - dh) / 2;
                        g.InterpolationMode = InterpolationMode.NearestNeighbor;
                        g.PixelOffsetMode = PixelOffsetMode.Half;
                        g.DrawImage(icon, new Rectangle(dx, dy, dw, dh));

                        bool nonItem = p.Length > 7 && p[7] == "否";
                        string label = p[0].PadLeft(3, '0') + " " + name + (nonItem ? "（非道具）" : "");
                        var ns = g.MeasureString(label, nameFont);
                        g.DrawString(label, nameFont, nonItem ? nonItemBrush : brush, ox + (cellW - ns.Width) / 2, oy + 134);
                        string shape = p.Length > 8 && p[8] != "矩形" ? "  |  " + p[8].Split('：')[0] : "";
                        string size = (ew / 20) + "x" + (eh / 20) + "  |  " + ew + "x" + eh + shape;
                        var ss = g.MeasureString(size, sizeFont);
                        g.DrawString(size, sizeFont, brush, ox + (cellW - ss.Width) / 2, oy + 153);
                    }
                }
                yCursor += ((group.Value.Count + cols - 1) / cols) * cellH + gap;
            }
            sheet.Save(outputPath, ImageFormat.Png);
        }
        Console.WriteLine("items=" + items.Count);
        Console.WriteLine("errors=" + errors.Count);
        foreach (string e in errors) Console.WriteLine(e);
        Console.WriteLine(outputPath);
    }

    public static void ArchiveRootPreviews(string rootDir, string archiveDir)
    {
        Directory.CreateDirectory(archiveDir);
        foreach (var path in Directory.GetFiles(rootDir, "*.png"))
        {
            var destination = Path.Combine(archiveDir, Path.GetFileName(path));
            if (File.Exists(destination)) File.Delete(destination);
            File.Move(path, destination);
        }
    }
}
