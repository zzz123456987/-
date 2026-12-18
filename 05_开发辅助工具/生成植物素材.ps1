Add-Type -AssemblyName System.Drawing

$source = @'
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

public static class PlantGenerator
{
    private static Color C(int r, int g, int b) { return Color.FromArgb(r, g, b); }

    private static void R(Graphics g, Color color, int x, int y, int w, int h)
    {
        using (SolidBrush brush = new SolidBrush(color)) g.FillRectangle(brush, x, y, w, h);
    }

    private static void Poly(Graphics g, Color color, Point[] points)
    {
        using (SolidBrush brush = new SolidBrush(color)) g.FillPolygon(brush, points);
    }

    private static Graphics Begin(Bitmap bitmap)
    {
        Graphics g = Graphics.FromImage(bitmap);
        g.SmoothingMode = SmoothingMode.None;
        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        g.CompositingMode = CompositingMode.SourceCopy;
        g.Clear(Color.Transparent);
        return g;
    }

    private static void Blob(Graphics g, double cx, double cy, double rx, double ry, int variant, Color outline, Color fill)
    {
        Point[] outer = new Point[12], inner = new Point[12];
        double borderX = rx < 5 ? 1 : 2, borderY = ry < 5 ? 1 : 2;
        for (int i = 0; i < 12; i++)
        {
            double angle = Math.PI * 2 * i / 12;
            double jitter = 1 + ((i + variant) % 3 - 1) * 0.08;
            outer[i] = new Point((int)Math.Round(cx + Math.Cos(angle) * rx * jitter), (int)Math.Round(cy + Math.Sin(angle) * ry * jitter));
            inner[i] = new Point((int)Math.Round(cx + Math.Cos(angle) * Math.Max(1, rx - borderX) * jitter), (int)Math.Round(cy + Math.Sin(angle) * Math.Max(1, ry - borderY) * jitter));
        }
        Poly(g, outline, outer); Poly(g, fill, inner);
    }

    private static void Leaf(Graphics g, double cx, double cy, double angle, double length, double width, Color outline, Color fill)
    {
        double dx = Math.Cos(angle), dy = Math.Sin(angle), px = -dy, py = dx;
        Point[] outer = {
            new Point((int)Math.Round(cx), (int)Math.Round(cy)),
            new Point((int)Math.Round(cx + dx * length * 0.52 + px * width), (int)Math.Round(cy + dy * length * 0.52 + py * width)),
            new Point((int)Math.Round(cx + dx * length), (int)Math.Round(cy + dy * length)),
            new Point((int)Math.Round(cx + dx * length * 0.52 - px * width), (int)Math.Round(cy + dy * length * 0.52 - py * width))
        };
        Poly(g, outline, outer);
        Point[] inner = {
            new Point((int)Math.Round(cx + dx * 2), (int)Math.Round(cy + dy * 2)),
            new Point((int)Math.Round(cx + dx * length * 0.5 + px * width * 0.45), (int)Math.Round(cy + dy * length * 0.5 + py * width * 0.45)),
            new Point((int)Math.Round(cx + dx * length * 0.84), (int)Math.Round(cy + dy * length * 0.84)),
            new Point((int)Math.Round(cx + dx * length * 0.5 - px * width * 0.45), (int)Math.Round(cy + dy * length * 0.5 - py * width * 0.45))
        };
        Poly(g, fill, inner);
    }

    private static void Rosette(Graphics g, int cx, int cy, int count, int length, int width, int seed, Color outline, Color[] leaves)
    {
        for (int i = 0; i < count; i++)
        {
            double angle = Math.PI * 2 * i / count + seed * 0.29;
            double scale = 0.78 + ((i * 3 + seed) % 5) * 0.055;
            Leaf(g, cx, cy, angle, length * scale, width, outline, leaves[(i + seed) % leaves.Length]);
        }
        int centerSize = length <= 4 ? 2 : 4;
        R(g, outline, cx - centerSize / 2, cy - centerSize / 2, centerSize, centerSize);
        R(g, leaves[0], cx - 1, cy - 1, 2, 2);
    }

    private static void GrassStar(Graphics g, int cx, int cy, int radius, int arms, int seed, Color outline, Color[] leaves)
    {
        for (int i = 0; i < arms; i++)
        {
            double angle = Math.PI * 2 * i / arms + seed * 0.17;
            int tx = (int)Math.Round(cx + Math.Cos(angle) * radius);
            int ty = (int)Math.Round(cy + Math.Sin(angle) * radius);
            using (Pen outer = new Pen(outline, 2)) { outer.StartCap = LineCap.Square; outer.EndCap = LineCap.Square; g.DrawLine(outer, cx, cy, tx, ty); }
            using (Pen inner = new Pen(leaves[(i + seed) % leaves.Length], 1)) { inner.StartCap = LineCap.Square; inner.EndCap = LineCap.Square; g.DrawLine(inner, cx, cy, tx, ty); }
        }
        R(g, outline, cx - 1, cy - 1, 2, 2);
        R(g, leaves[0], cx, cy, 1, 1);
    }

    private static void DrawTree(Graphics g, int variant)
    {
        Color outline = C(35,70,43), dark = C(46,91,49), mid = C(66,123,57), leaf = C(91,145,64), light = C(133,177,80);
        if (variant == 0)
        {
            Blob(g, 7,7,6,6,0,outline,mid);
            R(g, leaf, 3,3,3,3); R(g, leaf, 8,8,3,3); R(g, light, 4,3,2,2); R(g, dark, 9,5,2,2);
        }
        else if (variant == 1)
        {
            Blob(g, 4,4,3,3,1,outline,mid); Blob(g, 10,4,3,3,2,outline,leaf); Blob(g, 7,9,5,4,3,outline,mid);
            R(g, light, 3,3,2,2); R(g, light, 9,7,2,2); R(g, dark, 6,5,2,2);
        }
        else if (variant == 2)
        {
            Blob(g, 4,4,3,3,2,outline,mid); Blob(g, 7,7,4,4,3,outline,leaf); Blob(g, 10,10,3,3,4,outline,mid);
            R(g, light, 3,3,2,2); R(g, light, 7,6,2,2); R(g, dark, 4,9,2,2);
        }
        else
        {
            Color pineOutline = C(29,62,48), pineDark = C(38,82,57);
            Color[] pine = { C(52,105,65), C(65,123,72), C(80,135,76) };
            Rosette(g, 7,7,8,6,2,4,pineOutline,pine);
            Rosette(g, 7,7,6,3,1,9,pineDark,new Color[]{ C(83,137,74), C(105,153,80) });
            R(g, light, 7,7,1,1);
        }
    }

    private static void DrawBush(Graphics g, int variant)
    {
        Color outline = C(48,75,38), dark = C(66,103,43), mid = C(91,133,50), leaf = C(119,155,61), light = C(151,179,75);
        if (variant == 0)
        {
            Blob(g, 3,3,2,2,1,outline,mid); Blob(g, 7,3,2,2,2,outline,leaf); Blob(g, 5,7,3,3,3,outline,mid);
            R(g, light, 3,2,1,1); R(g, light, 6,6,2,1); R(g, dark, 7,4,1,1);
        }
        else if (variant == 1)
        {
            Blob(g, 3,5,3,3,2,outline,mid); Blob(g, 7,4,3,3,3,outline,leaf); Blob(g, 6,8,2,2,4,outline,mid);
            R(g, light, 6,2,2,1); R(g, light, 2,4,1,1); R(g, dark, 5,5,2,2);
        }
        else
        {
            using (Pen stem = new Pen(dark, 1))
            {
                g.DrawLine(stem, 5,5, 1,1); g.DrawLine(stem, 5,5, 8,1); g.DrawLine(stem, 5,5, 9,6); g.DrawLine(stem, 5,5, 3,9);
            }
            R(g, outline, 0,0,3,3); R(g, leaf, 1,1,1,1); R(g, outline, 7,0,3,3); R(g, mid, 8,1,1,1);
            R(g, outline, 8,5,2,3); R(g, leaf, 8,6,1,1); R(g, outline, 2,8,3,2); R(g, mid, 3,8,1,1);
            R(g, outline, 4,4,3,3); R(g, leaf, 5,5,1,1);
        }
    }

    private static void DrawGrass(Graphics g, int variant)
    {
        Color outline = C(57,79,34);
        Color[] leaves = { C(100,134,47), C(133,159,58), C(164,180,71) };
        if (variant == 0)
        {
            GrassStar(g, 5,5,4,8,2,outline,leaves);
        }
        else if (variant == 1)
        {
            GrassStar(g, 3,3,2,4,5,outline,leaves);
            GrassStar(g, 7,3,2,4,8,outline,new Color[]{ C(88,125,45), C(126,156,57), C(157,176,67) });
            GrassStar(g, 5,7,3,6,11,outline,leaves);
        }
        else
        {
            GrassStar(g, 3,5,3,6,13,outline,new Color[]{ C(107,133,43), C(151,164,55), C(181,184,70) });
            GrassStar(g, 7,5,3,6,17,outline,new Color[]{ C(91,126,44), C(134,157,54), C(170,180,67) });
        }
    }

    private static void Save(string path, int width, int height, Action<Graphics> draw)
    {
        using (Bitmap bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb))
        {
            using (Graphics g = Begin(bitmap)) draw(g);
            bitmap.Save(path, ImageFormat.Png);
        }
    }

    public static void Generate(string directory)
    {
        string[] treePaths = new string[4];
        for (int i = 0; i < 4; i++)
        {
            string name = i == 0 ? "植物_树冠.png" : "植物_树冠_" + (i + 1) + ".png";
            treePaths[i] = System.IO.Path.Combine(directory, name);
            int variant = i;
            Save(treePaths[i], 15, 15, delegate(Graphics g) { DrawTree(g, variant); });
        }
        string[] bushPaths = new string[3], grassPaths = new string[3];
        for (int i = 0; i < 3; i++)
        {
            string bushName = i == 0 ? "植物_灌木.png" : "植物_灌木_" + (i + 1) + ".png";
            string grassName = i == 0 ? "植物_高草丛.png" : "植物_高草丛_" + (i + 1) + ".png";
            bushPaths[i] = System.IO.Path.Combine(directory, bushName);
            grassPaths[i] = System.IO.Path.Combine(directory, grassName);
            int variant = i;
            Save(bushPaths[i], 10, 10, delegate(Graphics g) { DrawBush(g, variant); });
            Save(grassPaths[i], 10, 10, delegate(Graphics g) { DrawGrass(g, variant); });
        }

        using (Bitmap preview = new Bitmap(1024, 670, PixelFormat.Format32bppArgb))
        using (Graphics g = Graphics.FromImage(preview))
        {
            g.SmoothingMode = SmoothingMode.None;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.Clear(C(109,139,75));
            for (int i = 0; i < 4; i++)
            {
                using (Image image = Image.FromFile(treePaths[i])) g.DrawImage(image, new Rectangle(20 + i * 250,20,180,180));
            }
            for (int i = 0; i < 3; i++)
            {
                using (Image bush = Image.FromFile(bushPaths[i])) g.DrawImage(bush, new Rectangle(40 + i * 320,260,120,120));
                using (Image grass = Image.FromFile(grassPaths[i])) g.DrawImage(grass, new Rectangle(40 + i * 320,460,120,120));
            }
            preview.Save(System.IO.Path.Combine(directory, "植物_像素预览.png"), ImageFormat.Png);
        }
    }
}
'@

Add-Type -TypeDefinition $source -ReferencedAssemblies System.Drawing
[PlantGenerator]::Generate("C:\Users\Lenovo\Desktop\开发\工具")
Write-Output "C:\Users\Lenovo\Desktop\开发\工具\植物_像素预览.png"
