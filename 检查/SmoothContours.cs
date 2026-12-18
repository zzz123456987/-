using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

class SmoothContours
{
    static readonly string Root = @"c:\Users\Lenovo\Desktop\场景";
    static readonly int[] DX = { -1, 0, 1, -1, 1, -1, 0, 1 };
    static readonly int[] DY = { -1, -1, -1, 0, 0, 1, 1, 1 };

    static int Neighbors(Bitmap source, int x, int y)
    {
        int count = 0;
        for (int i = 0; i < 8; i++)
        {
            int nx = x + DX[i], ny = y + DY[i];
            if (nx >= 0 && nx < source.Width && ny >= 0 && ny < source.Height && source.GetPixel(nx, ny).A > 0) count++;
        }
        return count;
    }

    static Color FillColor(Bitmap source, int x, int y)
    {
        Dictionary<int, int> counts = new Dictionary<int, int>();
        Dictionary<int, Color> colors = new Dictionary<int, Color>();
        for (int i = 0; i < 8; i++)
        {
            int nx = x + DX[i], ny = y + DY[i];
            if (nx < 0 || nx >= source.Width || ny < 0 || ny >= source.Height) continue;
            Color color = source.GetPixel(nx, ny);
            if (color.A == 0) continue;
            int key = color.R << 16 | color.G << 8 | color.B;
            counts[key] = counts.ContainsKey(key) ? counts[key] + 1 : 1;
            colors[key] = color;
        }
        int best = 0, bestCount = -1;
        foreach (KeyValuePair<int, int> pair in counts)
            if (pair.Value > bestCount) { best = pair.Key; bestCount = pair.Value; }
        return colors[best];
    }

    static void Main(string[] args)
    {
        if (args.Length < 3) throw new Exception("参数：ID 相对路径 迭代次数");
        string id = args[0], relative = args[1];
        int iterations = Math.Max(1, int.Parse(args[2]));
        string path = Path.Combine(Root, @"道具", relative);
        string backupDir = Path.Combine(Root, @"备份\轮廓平滑_20261218");
        Directory.CreateDirectory(backupDir);
        string backup = Path.Combine(backupDir, id + "_" + Path.GetFileName(path));
        if (!File.Exists(backup)) File.Copy(path, backup);
        Bitmap source;
        using (Bitmap input = new Bitmap(path)) source = new Bitmap(input);
        int changed = 0;
        for (int iteration = 0; iteration < iterations; iteration++)
        {
            Bitmap output = new Bitmap(source);
            for (int y = 0; y < source.Height; y++)
                for (int x = 0; x < source.Width; x++)
                {
                    int neighbors = Neighbors(source, x, y);
                    Color pixel = source.GetPixel(x, y);
                    if (pixel.A == 0 && neighbors >= 5)
                    {
                        output.SetPixel(x, y, FillColor(source, x, y)); changed++;
                    }
                    else if (pixel.A > 0 && neighbors <= 2)
                    {
                        output.SetPixel(x, y, Color.Transparent); changed++;
                    }
                }
            source.Dispose(); source = output;
        }
        source.Save(path, ImageFormat.Png);
        HashSet<int> colors = new HashSet<int>();
        for (int y = 0; y < source.Height; y++)
            for (int x = 0; x < source.Width; x++)
            {
                Color pixel = source.GetPixel(x, y);
                if (pixel.A > 0) colors.Add(pixel.R << 16 | pixel.G << 8 | pixel.B);
            }
        Console.WriteLine("#" + id + " changed=" + changed + " colors=" + colors.Count + " size=" + source.Width + "x" + source.Height);
        source.Dispose();
    }
}
