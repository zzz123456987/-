using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

class ContourInventory
{
    class Entry
    {
        public string Id, Name, Source;
        public int Score, Reversals, Jumps, Spurs, Holes, Colors;
    }
    static readonly string Root = @"c:\Users\Lenovo\Desktop\场景";
    static readonly int[] DX = { -1, 0, 1, -1, 1, -1, 0, 1 };
    static readonly int[] DY = { -1, -1, -1, 0, 0, 1, 1, 1 };

    static string StringField(string text, string field)
    {
        Match match = Regex.Match(text, "\\\"" + field + "\\\":\\\"((?:\\\\.|[^\\\"\\\\])*)\\\"");
        return match.Success ? match.Groups[1].Value.Replace("\\/", "/").Trim() : "";
    }

    static int Neighbors(Bitmap bitmap, int x, int y)
    {
        int count = 0;
        for (int i = 0; i < 8; i++)
        {
            int nx = x + DX[i], ny = y + DY[i];
            if (nx >= 0 && nx < bitmap.Width && ny >= 0 && ny < bitmap.Height && bitmap.GetPixel(nx, ny).A > 0) count++;
        }
        return count;
    }

    static int Direction(int value) { return value > 0 ? 1 : value < 0 ? -1 : 0; }

    static void Analyze(Entry entry, Bitmap bitmap)
    {
        List<int> left = new List<int>(), right = new List<int>();
        HashSet<int> colors = new HashSet<int>();
        for (int y = 0; y < bitmap.Height; y++)
        {
            int min = bitmap.Width, max = -1;
            for (int x = 0; x < bitmap.Width; x++)
            {
                Color pixel = bitmap.GetPixel(x, y);
                if (pixel.A == 0) continue;
                colors.Add(pixel.R << 16 | pixel.G << 8 | pixel.B);
                min = Math.Min(min, x); max = Math.Max(max, x);
                int neighbors = Neighbors(bitmap, x, y);
                if (neighbors <= 1) entry.Spurs++;
            }
            if (max >= 0) { left.Add(min); right.Add(max); }
            for (int x = 0; x < bitmap.Width; x++)
                if (bitmap.GetPixel(x, y).A == 0 && Neighbors(bitmap, x, y) >= 7) entry.Holes++;
        }
        entry.Colors = colors.Count;
        for (int i = 1; i < left.Count; i++)
        {
            int dl = left[i] - left[i - 1], dr = right[i] - right[i - 1];
            entry.Jumps += Math.Max(0, Math.Abs(dl) - 2) + Math.Max(0, Math.Abs(dr) - 2);
        }
        int previousLeft = 0, previousRight = 0;
        for (int i = 1; i < left.Count; i++)
        {
            int nextLeft = Direction(left[i] - left[i - 1]), nextRight = Direction(right[i] - right[i - 1]);
            if (nextLeft != 0 && previousLeft != 0 && nextLeft != previousLeft) entry.Reversals++;
            if (nextRight != 0 && previousRight != 0 && nextRight != previousRight) entry.Reversals++;
            if (nextLeft != 0) previousLeft = nextLeft;
            if (nextRight != 0) previousRight = nextRight;
        }
        entry.Score = entry.Reversals * 3 + entry.Jumps + entry.Spurs * 4 + entry.Holes;
    }

    static void Main()
    {
        string html = File.ReadAllText(Path.Combine(Root, @"道具\道具检查编辑器.html"), Encoding.UTF8);
        int start = html.IndexOf("const BASE_ITEMS = [") + "const BASE_ITEMS = [".Length;
        int end = html.IndexOf("];", start);
        HashSet<string> recycled = new HashSet<string>();
        string recyclePath = Path.Combine(Root, "回收站.json");
        if (File.Exists(recyclePath))
            foreach (Match match in Regex.Matches(File.ReadAllText(recyclePath, Encoding.UTF8), "\\\"id\\\"\\s*:\\s*\\\"([^\\\"]+)\\\"")) recycled.Add(match.Groups[1].Value);
        List<Entry> entries = new List<Entry>();
        foreach (Match match in Regex.Matches(html.Substring(start, end - start), "\\{[^{}]+\\}"))
        {
            Entry entry = new Entry { Id = StringField(match.Value, "id"), Name = StringField(match.Value, "name"), Source = StringField(match.Value, "sourceFile") };
            string path = Path.Combine(Root, @"道具", entry.Source);
            if (entry.Id.Length == 0 || recycled.Contains(entry.Id) || !File.Exists(path)) continue;
            using (Bitmap bitmap = new Bitmap(new MemoryStream(File.ReadAllBytes(path)))) Analyze(entry, bitmap);
            entries.Add(entry);
        }
        entries.Sort((a, b) => b.Score.CompareTo(a.Score));
        StringBuilder csv = new StringBuilder("ID,名称,源文件,分数,方向反转,跳变,毛刺,内孔,颜色数\n");
        foreach (Entry entry in entries) csv.AppendLine(entry.Id + "," + entry.Name + "," + entry.Source + "," + entry.Score + "," + entry.Reversals + "," + entry.Jumps + "," + entry.Spurs + "," + entry.Holes + "," + entry.Colors);
        File.WriteAllText(Path.Combine(Root, @"检查\轮廓扫描.csv"), csv.ToString(), new UTF8Encoding(true));
        for (int offset = 0; offset < entries.Count; offset += 20)
        {
            int count = Math.Min(20, entries.Count - offset), rows = (count + 4) / 5;
            using (Bitmap sheet = new Bitmap(1000, rows * 190, PixelFormat.Format32bppArgb))
            using (Graphics graphics = Graphics.FromImage(sheet))
            {
                graphics.Clear(Color.FromArgb(245, 242, 235)); graphics.InterpolationMode = InterpolationMode.NearestNeighbor; graphics.PixelOffsetMode = PixelOffsetMode.Half;
                using (Font font = new Font("Microsoft YaHei", 10), small = new Font("Microsoft YaHei", 8))
                using (Brush ink = new SolidBrush(Color.FromArgb(45, 39, 34)), muted = new SolidBrush(Color.FromArgb(105, 94, 82)))
                for (int i = 0; i < count; i++)
                {
                    Entry entry = entries[offset + i];
                    int column = i % 5, row = i / 5, x = column * 200, y = row * 190;
                    graphics.DrawString("#" + entry.Id + " " + entry.Name, font, ink, x + 5, y + 4);
                    string path = Path.Combine(Root, @"道具", entry.Source);
                    using (Bitmap image = new Bitmap(new MemoryStream(File.ReadAllBytes(path))))
                    {
                        int scale = Math.Max(1, Math.Min(5, Math.Min(185 / image.Width, 140 / image.Height)));
                        int width = image.Width * scale, height = image.Height * scale;
                        graphics.DrawImage(image, new Rectangle(x + (200 - width) / 2, y + 30 + (140 - height) / 2, width, height), 0, 0, image.Width, image.Height, GraphicsUnit.Pixel);
                    }
                    graphics.DrawString("分数 " + entry.Score + "｜反转 " + entry.Reversals + "｜毛刺 " + entry.Spurs + "｜" + entry.Colors + " 色", small, muted, x + 5, y + 172);
                }
                string output = Path.Combine(Root, @"检查\轮廓全部_" + (offset / 20 + 1) + ".png");
                sheet.Save(output, ImageFormat.Png); Console.WriteLine("SHEET " + output);
            }
        }
        Console.WriteLine("ITEMS=" + entries.Count);
    }
}
