using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

class StyleContactSheet
{
    class Entry { public string Id, Name, Source; public int Colors; }
    static string root = @"c:\Users\Lenovo\Desktop\场景";

    static string StringField(string text, string field)
    {
        Match m = Regex.Match(text, "\\\"" + field + "\\\":\\\"((?:\\\\.|[^\\\"\\\\])*)\\\"");
        if (!m.Success) return "";
        return m.Groups[1].Value.Replace("\\/", "/").Replace("\\\"", "\"").Replace("\\n", "\n").Trim();
    }

    static List<Entry> ReadObjects(string text)
    {
        List<Entry> list = new List<Entry>();
        foreach (Match m in Regex.Matches(text, "\\{[^{}]+\\}"))
        {
            string id = StringField(m.Value, "id"), source = StringField(m.Value, "sourceFile");
            if (id.Length > 0) list.Add(new Entry { Id = id, Name = StringField(m.Value, "name"), Source = source });
        }
        return list;
    }

    static int CountColors(Bitmap bitmap)
    {
        HashSet<int> colors = new HashSet<int>();
        for (int y = 0; y < bitmap.Height; y++) for (int x = 0; x < bitmap.Width; x++)
        {
            Color p = bitmap.GetPixel(x, y); if (p.A >= 128) colors.Add((p.R << 16) | (p.G << 8) | p.B);
        }
        return colors.Count;
    }

    static string FindBackup(Entry item)
    {
        string itemName = Path.GetFileNameWithoutExtension(item.Source);
        string[] folders = { @"备份\道具排队修改_20261217", @"备份\道具精修_20261217_修改前", @"备份\道具批次21_20261217", @"备份\道具31项重绘_20261217" };
        foreach (string folder in folders)
        {
            string[] candidates = { itemName + "_原始.png", item.Name + "_原始.png", item.Id + "_" + itemName + ".png", item.Id + "_" + item.Name + ".png", item.Id + "_" + itemName + "_原始.png", item.Id + "_" + item.Name + "_原始.png" };
            foreach (string candidate in candidates)
            {
                string path = Path.Combine(root, folder, candidate); if (File.Exists(path)) return @"..\" + path.Substring(root.Length + 1);
            }
        }
        return item.Source;
    }

    static void Main(string[] args)
    {
        string html = File.ReadAllText(Path.Combine(root, @"道具\道具检查编辑器.html"), Encoding.UTF8);
        int baseStart = html.IndexOf("const BASE_ITEMS = [") + "const BASE_ITEMS = [".Length;
        int baseEnd = html.IndexOf("];\nconst baseById", baseStart);
        List<Entry> baseItems = ReadObjects(html.Substring(baseStart, baseEnd - baseStart));
        List<Entry> entries = new List<Entry>();
        if (args[0] == "approved")
        {
            for (int i = 1; i < args.Length; i++)
            {
                Entry found = baseItems.Find(x => x.Id == args[i]); if (found != null) entries.Add(found);
            }
        }
        else
        {
            string queue = File.ReadAllText(Path.Combine(root, "助手修改队列.json"), Encoding.UTF8);
            foreach (Match m in Regex.Matches(queue, "\\{[^{}]+\\}"))
            {
                if (m.Value.Contains("\"removed\":true")) continue;
                Entry item = new Entry { Id = StringField(m.Value, "id"), Name = StringField(m.Value, "name"), Source = StringField(m.Value, "sourceFile") };
                if (args[0] == "originals") item.Source = FindBackup(item);
                if (item.Id.Length > 0 && File.Exists(Path.Combine(root, @"道具\" + item.Source))) entries.Add(item);
            }
        }
        double totalColors = 0; int counted = 0;
        List<string> lowColors = new List<string>();
        for (int offset = 0; offset < entries.Count; offset += 20)
        {
            int count = Math.Min(20, entries.Count - offset), rows = (count + 4) / 5;
            using (Bitmap sheet = new Bitmap(1000, rows * 190, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(sheet))
            {
                g.Clear(Color.FromArgb(245, 242, 235)); g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
                using (Font font = new Font("Microsoft YaHei", 10), small = new Font("Microsoft YaHei", 8))
                using (Brush ink = new SolidBrush(Color.FromArgb(45, 39, 34)), muted = new SolidBrush(Color.FromArgb(105, 94, 82)))
                for (int i = 0; i < count; i++)
                {
                    Entry item = entries[offset + i]; int col = i % 5, row = i / 5, x = col * 200, y = row * 190;
                    g.DrawString("#" + item.Id + " " + item.Name, font, ink, x + 5, y + 4);
                    string path = Path.Combine(root, @"道具\" + item.Source);
                    using (Bitmap image = new Bitmap(new MemoryStream(File.ReadAllBytes(path))))
                    {
                        item.Colors = CountColors(image); totalColors += item.Colors; counted++; if (item.Colors <= 6) lowColors.Add("#" + item.Id + item.Name + "=" + item.Colors);
                        int scale = Math.Max(1, Math.Min(5, Math.Min(185 / image.Width, 140 / image.Height)));
                        int dw = image.Width * scale, dh = image.Height * scale, dx = x + (200 - dw) / 2, dy = y + 30 + (140 - dh) / 2;
                        g.DrawImage(image, new Rectangle(dx, dy, dw, dh), 0, 0, image.Width, image.Height, GraphicsUnit.Pixel);
                    }
                    g.DrawString(item.Colors + " 色", small, muted, x + 5, y + 172);
                }
                string output = Path.Combine(root, @"检查\画风_" + args[0] + "_" + (offset / 20 + 1) + ".png");
                sheet.Save(output, ImageFormat.Png); Console.WriteLine("SHEET " + output);
            }
        }
        Console.WriteLine("ITEMS=" + entries.Count + " AVG_COLORS=" + (counted == 0 ? 0 : totalColors / counted).ToString("0.0"));
        Console.WriteLine("LOW_COLORS " + String.Join("；", lowColors.ToArray()));
    }
}
