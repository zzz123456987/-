using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

class Batch21PixelRedraw_20261217
{
    static readonly string Root = @"c:\Users\Lenovo\Desktop\场景";
    static readonly string ItemRoot = Path.Combine(Root, @"道具\成品");
    static readonly string BackupRoot = Path.Combine(Root, @"备份\道具批次21_20261217");

    static Color C(uint rgb)
    {
        return Color.FromArgb(255, (int)((rgb >> 16) & 255), (int)((rgb >> 8) & 255), (int)(rgb & 255));
    }

    static readonly Color Ink = C(0x2B211C);
    static readonly Color CoolInk = C(0x263038);
    static readonly Color WoodD = C(0x4A3023);
    static readonly Color Wood = C(0x795137);
    static readonly Color WoodL = C(0xAA784C);
    static readonly Color WoodH = C(0xC89C64);
    static readonly Color TanD = C(0x71502F);
    static readonly Color Tan = C(0xB78A52);
    static readonly Color TanL = C(0xD8B778);
    static readonly Color Cream = C(0xEBD8A2);
    static readonly Color MeatD = C(0x492824);
    static readonly Color Meat = C(0x794035);
    static readonly Color MeatL = C(0xA65F47);
    static readonly Color MeatH = C(0xC0835B);
    static readonly Color GrainD = C(0x76522D);
    static readonly Color Grain = C(0xB78A4B);
    static readonly Color GrainL = C(0xDBB76D);
    static readonly Color GrainH = C(0xEDD491);
    static readonly Color MetalD = C(0x30383B);
    static readonly Color Metal = C(0x58676B);
    static readonly Color MetalL = C(0x89999A);
    static readonly Color MetalH = C(0xBAC2B8);
    static readonly Color Rust = C(0x79503A);
    static readonly Color LeafD = C(0x344332);
    static readonly Color Leaf = C(0x5D7043);
    static readonly Color LeafL = C(0x89945A);

    class Pix
    {
        public readonly int W, H;
        readonly Color[,] p;
        public Pix(int w, int h)
        {
            W = w; H = h; p = new Color[w, h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) p[x, y] = Color.Transparent;
        }
        public Color Get(int x, int y) { return x >= 0 && y >= 0 && x < W && y < H ? p[x, y] : Color.Transparent; }
        public void Set(int x, int y, Color c) { if (x >= 0 && y >= 0 && x < W && y < H) p[x, y] = c; }
        public void Rect(int x0, int y0, int x1, int y1, Color c)
        {
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) Set(x, y, c);
        }
        public void Line(int x0, int y0, int x1, int y1, Color c, int thick = 1)
        {
            int dx = Math.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1;
            int dy = -Math.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1;
            int err = dx + dy;
            while (true)
            {
                Set(x0, y0, c);
                if (thick == 2) { Set(x0 + 1, y0, c); Set(x0, y0 + 1, c); Set(x0 + 1, y0 + 1, c); }
                if (thick >= 3) { Set(x0 - 1, y0, c); Set(x0, y0 - 1, c); }
                if (x0 == x1 && y0 == y1) break;
                int e2 = 2 * err;
                if (e2 >= dy) { err += dy; x0 += sx; }
                if (e2 <= dx) { err += dx; y0 += sy; }
            }
        }
        public void Line(int x0, int y0, int x1, int y1, int x2, int y2, Color c)
        {
            Line(x0, y0, x1, y1, c); Line(x1, y1, x2, y2, c);
        }
        public void Line(int x0, int y0, int x1, int y1, int x2, int y2, int x3, int y3, Color c)
        {
            Line(x0, y0, x1, y1, c); Line(x1, y1, x2, y2, c); Line(x2, y2, x3, y3, c);
        }
        public void Polyline(Color c, int thick, params int[] xy)
        {
            for (int i = 0; i + 3 < xy.Length; i += 2) Line(xy[i], xy[i + 1], xy[i + 2], xy[i + 3], c, thick);
        }
        public void Poly(Color c, params int[] xy)
        {
            int n = xy.Length / 2, minX = W - 1, maxX = 0, minY = H - 1, maxY = 0;
            for (int i = 0; i < n; i++)
            {
                minX = Math.Min(minX, xy[i * 2]); maxX = Math.Max(maxX, xy[i * 2]);
                minY = Math.Min(minY, xy[i * 2 + 1]); maxY = Math.Max(maxY, xy[i * 2 + 1]);
            }
            for (int y = Math.Max(0, minY); y <= Math.Min(H - 1, maxY); y++)
            for (int x = Math.Max(0, minX); x <= Math.Min(W - 1, maxX); x++)
            {
                bool inside = false;
                double px = x + 0.5, py = y + 0.5;
                for (int i = 0, j = n - 1; i < n; j = i++)
                {
                    double xi = xy[i * 2], yi = xy[i * 2 + 1], xj = xy[j * 2], yj = xy[j * 2 + 1];
                    if ((yi > py) != (yj > py) && px < (xj - xi) * (py - yi) / (yj - yi) + xi) inside = !inside;
                }
                if (inside) Set(x, y, c);
            }
        }
        public void Ellipse(int x0, int y0, int x1, int y1, Color c)
        {
            double cx = (x0 + x1 + 1) / 2.0, cy = (y0 + y1 + 1) / 2.0;
            double rx = (x1 - x0 + 1) / 2.0, ry = (y1 - y0 + 1) / 2.0;
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
            {
                double dx = (x + 0.5 - cx) / rx, dy = (y + 0.5 - cy) / ry;
                if (dx * dx + dy * dy <= 1.0) Set(x, y, c);
            }
        }
        public void Outline(Color c)
        {
            Color[,] old = (Color[,])p.Clone();
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                if (old[x, y].A != 0) continue;
                bool near = false;
                for (int yy = Math.Max(0, y - 1); yy <= Math.Min(H - 1, y + 1); yy++)
                for (int xx = Math.Max(0, x - 1); xx <= Math.Min(W - 1, x + 1); xx++)
                    if (old[xx, yy].A != 0) near = true;
                if (near) p[x, y] = c;
            }
        }
        public string Bounds()
        {
            int minX = W, minY = H, maxX = -1, maxY = -1;
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) if (p[x, y].A != 0)
            {
                minX = Math.Min(minX, x); minY = Math.Min(minY, y); maxX = Math.Max(maxX, x); maxY = Math.Max(maxY, y);
            }
            if (maxX < 0) throw new Exception("empty image");
            if (minX == 0 || minY == 0 || maxX == W - 1 || maxY == H - 1) throw new Exception("subject touches canvas edge: " + minX + "," + minY + "-" + maxX + "," + maxY);
            return minX + "," + minY + "-" + maxX + "," + maxY + " (" + (maxX - minX + 1) + "x" + (maxY - minY + 1) + ")";
        }
        public void Save(string name)
        {
            string backup = Path.Combine(BackupRoot, name + "_原始.png");
            if (!File.Exists(backup)) throw new Exception("missing backup: " + name);
            string bounds = Bounds();
            using (Bitmap b = new Bitmap(W, H, PixelFormat.Format32bppArgb))
            {
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                {
                    Color c = p[x, y];
                    b.SetPixel(x, y, c.A < 128 ? Color.Transparent : Color.FromArgb(255, c.R, c.G, c.B));
                }
                using (MemoryStream ms = new MemoryStream())
                {
                    b.Save(ms, ImageFormat.Png);
                    File.WriteAllBytes(Path.Combine(ItemRoot, name + ".png"), ms.ToArray());
                }
            }
            Console.WriteLine(name + " | " + W + "x" + H + " | " + bounds);
        }
    }

    static void Kernel(Pix p, int x, int y, bool flip, Color c)
    {
        if (!flip) p.Poly(c, x + 1, y, x + 3, y + 1, x + 3, y + 3, x + 1, y + 4, x, y + 2);
        else p.Poly(c, x + 1, y, x + 3, y + 2, x + 2, y + 4, x, y + 3, x, y + 1);
    }

    static void DrawWholeGrain()
    {
        Pix p = new Pix(20, 40);
        string path = Path.Combine(BackupRoot, "完整谷粒_原始.png");
        using (Bitmap src = new Bitmap(path))
        {
            int minX = src.Width, minY = src.Height, maxX = -1, maxY = -1;
            for (int y = 0; y < src.Height; y++) for (int x = 0; x < src.Width; x++) if (src.GetPixel(x, y).A >= 128)
            { minX = Math.Min(minX, x); minY = Math.Min(minY, y); maxX = Math.Max(maxX, x); maxY = Math.Max(maxY, y); }
            int sw = maxX - minX + 1, sh = maxY - minY + 1;
            for (int y = 0; y < 34; y++) for (int x = 0; x < 16; x++)
            {
                Color c = src.GetPixel(minX + x * sw / 16, minY + y * sh / 34);
                if (c.A >= 128) p.Set(2 + x, 3 + y, Color.FromArgb(255, c.R, c.G, c.B));
            }
        }
        int[] hx = { 7, 10, 6, 11, 7, 10, 8 };
        int[] hy = { 6, 7, 10, 11, 14, 15, 18 };
        for (int i = 0; i < hx.Length; i++) if (p.Get(hx[i], hy[i]).A != 0) p.Set(hx[i], hy[i], GrainH);
        p.Line(9, 35, 10, 22, GrainL);
        p.Set(9, 34, GrainH); p.Set(10, 28, GrainH);
        p.Save("完整谷粒");
    }

    static void DrawFish()
    {
        Pix p = new Pix(60, 40);
        p.Poly(Metal, 4,17, 7,13, 14,9, 23,7, 33,8, 43,11, 49,15, 50,20, 44,24, 34,28, 23,29, 14,27, 8,24, 4,21, 3,19);
        p.Poly(MetalD, 48,15, 54,9, 56,9, 55,16, 56,23, 54,24, 48,20);
        p.Poly(MetalD, 20,8, 24,4, 28,4, 34,8);
        p.Poly(MetalD, 26,28, 30,32, 34,31, 37,27);
        p.Poly(MetalL, 7,15, 15,11, 25,9, 35,10, 43,13, 47,16, 42,17, 30,14, 18,14, 10,18, 5,19);
        p.Poly(C(0x40535E), 7,22, 17,23, 27,24, 39,21, 48,18, 49,21, 41,25, 31,28, 21,28, 13,26);
        p.Outline(CoolInk);
        p.Line(13,12, 11,18, 13,24, CoolInk);
        p.Line(15,13, 14,18, 15,22, MetalH);
        p.Set(8, 15, Cream); p.Set(8, 16, CoolInk); p.Set(9, 15, CoolInk);
        p.Line(4,20, 8,20, CoolInk); p.Set(5,18, MetalH);
        p.Line(48,16, 53,12, MetalL); p.Line(49,19, 54,22, MetalL);
        p.Line(23,7, 25,5, MetalL); p.Line(28,7, 28,5, MetalL);
        p.Poly(MetalL, 21,18, 25,19, 22,24, 18,23);
        p.Line(20,20, 22,22, CoolInk);
        int[] sx = { 20,25,30,35,40, 23,28,33,38 };
        int[] sy = { 16,16,17,17,18, 20,20,21,20 };
        for (int i = 0; i < sx.Length; i++) { p.Set(sx[i], sy[i], MetalH); p.Set(sx[i] + 1, sy[i] + 1, MetalD); }
        p.Line(16,25, 23,27, MetalL); p.Line(33,25, 39,23, MetalL);
        p.Save("鲜鱼");
    }

    static void DrawWindDriedMeat()
    {
        Pix p = new Pix(20, 20);
        p.Poly(Meat, 3,7, 5,5, 10,4, 14,5, 16,7, 15,9, 16,10, 13,13, 8,14, 5,13, 3,11, 4,9, 2,8);
        p.Poly(MeatL, 5,6, 10,5, 14,6, 14,8, 10,8, 7,10, 4,9);
        p.Poly(MeatD, 4,11, 8,11, 11,10, 15,10, 12,13, 8,13, 5,12);
        p.Outline(Ink);
        p.Line(5,7, 10,6, MeatH); p.Line(11,6, 14,7, MeatH);
        p.Line(5,9, 9,8, MeatD); p.Line(8,11, 13,9, MeatD); p.Line(6,12, 10,12, MeatL);
        p.Set(4,6, MeatH); p.Set(14,11, MeatD); p.Set(3,10, MeatL);
        p.Save("风干肉");
    }

    static void DrawInsect()
    {
        Pix p = new Pix(20, 20);
        p.Line(6,7, 3,4, Ink); p.Line(6,7, 7,3, Ink);
        p.Line(7,9, 3,11, Ink); p.Line(9,11, 6,15, Ink); p.Line(11,12, 10,16, Ink);
        p.Line(8,7, 10,4, Ink); p.Line(11,9, 14,6, Ink); p.Line(13,11, 17,9, Ink);
        p.Ellipse(3,5,7,9, TanD); p.Ellipse(6,6,10,10, GrainD);
        p.Ellipse(8,8,12,12, TanD); p.Ellipse(10,9,14,13, GrainD); p.Ellipse(12,11,15,14, TanD);
        p.Outline(Ink);
        p.Set(5,6, GrainL); p.Set(7,7, GrainL); p.Set(9,9, Grain); p.Set(11,10, Grain); p.Set(13,12, Grain);
        p.Line(7,8, 8,9, Ink); p.Line(10,10, 11,11, Ink); p.Line(12,12, 13,13, Ink);
        p.Set(4,7, Ink); p.Set(15,14, MeatD);
        p.Save("小虫干");
    }

    static void DrawSeedBag()
    {
        Pix p = new Pix(20, 20);
        p.Poly(Tan, 7,4, 12,4, 12,6, 14,8, 16,12, 15,16, 12,17, 6,17, 3,14, 4,10, 6,7, 7,6);
        p.Poly(TanL, 7,5, 9,4, 9,7, 6,9, 5,13, 7,15, 10,16, 6,16, 4,13, 5,10, 7,7);
        p.Poly(TanD, 12,8, 15,11, 15,15, 12,16, 11,14, 13,12);
        p.Outline(Ink);
        p.Line(6,7, 13,7, WoodD); p.Line(7,8, 12,8, WoodH);
        p.Line(11,7, 15,5, WoodD); p.Line(12,7, 15,9, WoodD);
        p.Line(7,10, 6,13, TanD); p.Line(9,9, 8,12, TanL); p.Line(11,12, 12,15, TanD);
        p.Set(8,5, Cream); p.Set(10,5, GrainL); p.Set(9,6, GrainD);
        p.Line(7,15, 10,16, WoodH);
        p.Save("蔬菜种子");
    }

    static void DrawSpice()
    {
        Pix p = new Pix(20, 20);
        p.Poly(TanD, 5,4, 8,3, 13,3, 15,6, 14,9, 5,8);
        p.Poly(Tan, 4,7, 15,7, 16,11, 14,16, 6,17, 3,13);
        p.Ellipse(4,4,15,9, WoodD);
        p.Poly(Meat, 5,7, 7,5, 10,4, 13,6, 14,8, 12,10, 7,9);
        p.Outline(Ink);
        p.Poly(Tan, 4,9, 7,10, 12,10, 15,8, 14,15, 11,16, 6,16, 4,13);
        p.Poly(TanL, 5,10, 7,11, 7,14, 6,15, 5,13);
        p.Line(4,9, 7,10, 12,10, 15,8, TanD);
        p.Line(9,11, 9,15, TanD); p.Line(12,12, 13,14, TanL);
        p.Set(7,6, MeatH); p.Set(10,5, MeatL); p.Set(12,7, MeatH); p.Set(9,8, MeatD);
        p.Set(14,15, MeatD); p.Set(16,14, MeatL); p.Set(13,17, Meat);
        p.Save("香料");
    }

    static void DrawBread()
    {
        Pix p = new Pix(40, 40);
        p.Poly(Tan, 12,4, 24,3, 31,6, 35,12, 36,22, 33,30, 27,35, 17,36, 9,33, 4,27, 3,18, 5,10);
        p.Poly(TanL, 12,6, 23,5, 30,8, 33,14, 33,22, 30,27, 24,31, 15,32, 8,28, 6,22, 6,14);
        p.Poly(TanD, 5,25, 10,30, 18,33, 27,31, 33,26, 32,31, 26,35, 17,35, 9,32);
        p.Outline(Ink);
        p.Poly(GrainD, 11,8, 16,7, 18,10, 14,12, 10,11);
        p.Poly(Grain, 25,8, 30,10, 29,14, 25,13, 23,10);
        p.Poly(GrainD, 8,20, 12,18, 15,20, 13,24, 9,24);
        p.Poly(Grain, 23,22, 29,20, 31,23, 28,27, 23,26);
        p.Poly(GrainD, 16,28, 20,27, 23,30, 20,32, 16,31);
        p.Polyline(WoodD, 1, 12,16, 16,14, 19,17, 22,16);
        p.Polyline(Cream, 1, 13,15, 17,14, 19,15);
        p.Polyline(WoodD, 1, 22,12, 21,17, 24,20, 25,23);
        p.Polyline(WoodD, 1, 15,24, 18,22, 20,24, 23,22);
        int[] x = { 20,27,12,29,18,9,25,14 };
        int[] y = { 7,17,27,28,19,15,30,33 };
        for (int i = 0; i < x.Length; i++) { p.Set(x[i], y[i], GrainH); if (i % 2 == 0) p.Set(x[i] + 1, y[i], GrainD); }
        p.Save("麦饼");
    }

    static void DrawPreservedFruit()
    {
        Pix p = new Pix(40, 20);
        p.Poly(C(0xB96534), 4,8, 8,5, 15,4, 21,6, 20,10, 15,13, 8,13, 4,11);
        p.Poly(C(0xC87938), 20,6, 27,4, 34,5, 36,9, 33,13, 26,14, 20,12, 18,9);
        p.Poly(C(0xD88C45), 8,11, 15,8, 24,9, 30,12, 28,15, 21,16, 13,16, 7,14);
        p.Outline(Ink);
        p.Line(7,7, 13,6, 18,7, C(0xEDB766)); p.Line(23,7, 29,6, 33,7, C(0xEDB766));
        p.Line(11,12, 17,11, 23,12, C(0xF0C475));
        p.Line(8,10, 13,11, MeatD); p.Line(25,10, 31,9, MeatD); p.Line(15,14, 21,15, MeatD);
        p.Set(11,7, Cream); p.Set(29,7, Cream); p.Set(20,12, Cream); p.Set(26,14, GrainH);
        p.Set(6,11, MeatL); p.Set(34,10, MeatL);
        p.Save("果脯");
    }

    static void DrawGrains()
    {
        Pix p = new Pix(20, 20);
        Kernel(p, 7,3,false,GrainL); Kernel(p, 11,4,true,Grain);
        Kernel(p, 4,6,true,Grain); Kernel(p, 8,7,false,GrainL); Kernel(p, 12,7,false,Grain);
        Kernel(p, 3,10,false,GrainD); Kernel(p, 6,11,true,Grain); Kernel(p, 10,11,false,GrainL); Kernel(p, 13,11,true,GrainD);
        Kernel(p, 8,13,true,Grain);
        p.Outline(Ink);
        int[] x = { 9,13,6,10,14,5,8,12,15,10 };
        int[] y = { 5,6,8,9,9,12,13,13,13,15 };
        for (int i = 0; i < x.Length; i++) p.Set(x[i], y[i], GrainH);
        p.Line(8,8, 9,10, GrainD); p.Line(12,12, 12,14, GrainD); p.Line(6,12, 7,13, GrainD);
        p.Save("谷物");
    }

    static void Bowl(Pix p, Color soup, bool porridge)
    {
        p.Poly(Wood, 4,7, 36,7, 34,13, 30,16, 24,17, 14,17, 8,15, 5,12);
        p.Ellipse(3,3,36,11, WoodD);
        p.Ellipse(5,4,34,10, soup);
        p.Poly(WoodL, 6,11, 12,14, 27,14, 33,11, 31,15, 25,16, 14,16, 9,14);
        p.Outline(Ink);
        p.Line(6,10, 11,12, 28,12, 34,9, WoodH);
        p.Line(10,15, 16,16, WoodH); p.Line(28,15, 31,13, WoodD);
        if (porridge)
        {
            p.Poly(Cream, 7,6, 13,5, 20,6, 27,5, 32,7, 28,9, 17,9, 9,8);
            int[] x = { 10,15,20,25,29,13,22,27 };
            int[] y = { 6,7,6,7,8,8,8,6 };
            for (int i = 0; i < x.Length; i++) { p.Set(x[i], y[i], GrainD); if (i % 2 == 0) p.Set(x[i] + 1, y[i], GrainL); }
            p.Line(8,9, 14,9, TanL); p.Line(24,9, 30,8, Cream);
        }
    }

    static void DrawPorridge()
    {
        Pix p = new Pix(40, 20);
        Bowl(p, TanL, true);
        p.Save("粗粮粥");
    }

    static void DrawDriedFruit()
    {
        Pix p = new Pix(20, 20);
        p.Line(10,5, 11,2, WoodD); p.Line(11,3, 13,4, WoodD);
        p.Poly(C(0x63362E), 4,6, 7,5, 10,7, 9,11, 6,12, 3,10);
        p.Poly(C(0x774133), 9,5, 13,4, 15,7, 14,11, 11,12, 9,9);
        p.Poly(C(0x59322D), 11,10, 15,9, 17,12, 15,16, 11,16, 9,13);
        p.Poly(C(0x744237), 4,11, 8,10, 11,13, 10,16, 6,17, 3,15);
        p.Outline(Ink);
        p.Line(5,7, 7,6, MeatL); p.Line(5,9, 8,10, MeatD);
        p.Line(11,6, 13,6, MeatH); p.Line(12,8, 13,10, MeatD);
        p.Line(13,12, 15,13, MeatL); p.Line(5,13, 7,15, MeatL); p.Line(8,13, 8,15, MeatD);
        p.Save("干果");
    }

    static void DrawVegetableSoup()
    {
        Pix p = new Pix(40, 20);
        Bowl(p, C(0xA47D3E), false);
        p.Poly(C(0xC6A35B), 7,6, 14,5, 22,6, 31,6, 32,8, 25,9, 15,8, 8,9);
        p.Poly(LeafD, 10,6, 14,5, 17,7, 14,9, 11,8);
        p.Poly(Leaf, 22,6, 26,5, 29,7, 26,9, 23,8);
        p.Poly(LeafD, 17,7, 20,6, 22,8, 20,9);
        p.Poly(C(0xC47735), 8,7, 11,7, 12,9, 9,9);
        p.Poly(C(0xD59545), 28,7, 31,7, 30,9, 28,9);
        p.Line(12,6, 14,8, LeafL); p.Line(24,6, 27,8, LeafL);
        p.Line(16,5, 20,5, Cream); p.Set(22,8, Cream); p.Set(31,6, GrainH);
        p.Save("蔬菜汤");
    }

    static void DrawButton()
    {
        Pix p = new Pix(20, 20);
        p.Ellipse(3,3,16,16, TanD);
        p.Ellipse(4,3,15,14, Tan);
        p.Poly(TanD, 5,12, 9,15, 14,13, 15,10, 15,14, 11,16, 6,15);
        p.Outline(Ink);
        p.Ellipse(5,5,14,13, WoodD);
        p.Ellipse(6,5,13,12, TanL);
        p.Rect(7,7,8,8, Ink); p.Rect(11,7,12,8, Ink); p.Rect(7,10,8,11, Ink); p.Rect(11,10,12,11, Ink);
        p.Set(8,7, WoodD); p.Set(12,10, WoodD);
        p.Line(6,5, 9,4, Cream); p.Line(5,8, 5,10, GrainH);
        p.Line(13,12, 14,11, TanD); p.Set(14,14, Ink); p.Set(13,15, Ink);
        p.Save("旧纽扣");
    }

    static void DrawBackFrame()
    {
        Pix p = new Pix(40, 60);
        p.Poly(Wood, 6,7, 10,6, 12,51, 8,54, 6,49);
        p.Poly(Wood, 29,6, 33,7, 32,49, 30,54, 27,51);
        p.Poly(WoodL, 7,6, 32,6, 34,9, 32,12, 8,12, 5,10);
        p.Poly(Wood, 8,23, 31,22, 33,25, 31,29, 9,29, 7,27);
        p.Poly(Wood, 9,41, 30,41, 32,44, 30,47, 9,47, 7,45);
        p.Outline(Ink);
        p.Line(8,9, 9,48, WoodH); p.Line(31,10, 30,47, WoodL);
        p.Line(10,14, 11,21, WoodD); p.Line(9,31, 10,39, WoodD); p.Line(30,14, 29,21, WoodD);
        p.Line(9,7, 30,7, WoodH); p.Line(10,24, 29,24, WoodH); p.Line(10,42, 29,42, WoodL);
        p.Line(9,28, 30,28, WoodD); p.Line(10,46, 29,46, WoodD);
        p.Set(8,18, WoodD); p.Set(9,19, WoodH); p.Set(31,34, WoodD); p.Set(30,35, WoodH);
        p.Polyline(Ink, 3, 13,10, 16,15, 17,25, 16,35, 14,47, 15,52);
        p.Polyline(TanL, 1, 13,10, 16,15, 17,25, 16,35, 14,47, 15,52);
        p.Polyline(Ink, 3, 27,10, 24,15, 23,25, 24,35, 26,47, 25,52);
        p.Polyline(Tan, 1, 27,10, 24,15, 23,25, 24,35, 26,47, 25,52);
        int[] ys = { 9,24,42 };
        for (int i = 0; i < ys.Length; i++)
        {
            int y = ys[i];
            p.Line(6,y-1, 11,y+1, TanD); p.Line(6,y+1, 11,y-1, TanL);
            p.Line(28,y-1, 33,y+1, TanD); p.Line(28,y+1, 33,y-1, TanL);
        }
        p.Rect(13,50,16,53, TanD); p.Set(14,50, TanL); p.Rect(24,50,27,53, TanD); p.Set(26,50, TanL);
        p.Save("简易背架");
    }

    static void DrawHoneyJar()
    {
        Pix p = new Pix(40, 40);
        p.Poly(Wood, 8,8, 31,8, 33,14, 34,24, 31,31, 27,35, 13,35, 8,32, 5,25, 6,15);
        p.Poly(WoodL, 8,11, 14,10, 12,30, 16,33, 12,32, 8,28, 7,20);
        p.Poly(WoodD, 27,11, 32,13, 33,24, 29,31, 25,34, 24,30, 28,25);
        p.Ellipse(8,3,31,12, WoodD);
        p.Ellipse(10,4,29,10, Ink);
        p.Ellipse(12,5,27,9, C(0x4B352B));
        p.Poly(WoodH, 11,8, 15,10, 25,10, 29,8, 27,11, 14,12);
        p.Outline(Ink);
        p.Line(9,12, 13,14, 26,14, 31,12, WoodD);
        p.Line(8,16, 9,23, WoodH); p.Line(10,17, 10,20, Cream);
        p.Line(12,28, 16,31, WoodL); p.Line(28,17, 30,24, WoodD);
        p.Line(11,32, 16,34, 25,34, 29,31, WoodD);
        p.Poly(C(0xB86E28), 16,31, 20,32, 25,31, 24,33, 17,33);
        p.Set(19,31, C(0xE1A342)); p.Set(23,32, C(0xD18B32));
        p.Set(14,18, WoodH); p.Set(26,22, WoodL); p.Set(15,26, WoodD); p.Set(29,27, WoodL);
        p.Save("空蜜罐");
    }

    static void DrawMeatStrips()
    {
        Pix p = new Pix(20, 40);
        p.Poly(Meat, 4,4, 7,3, 8,10, 7,16, 8,23, 6,33, 4,36, 3,30, 4,23, 3,16);
        p.Poly(MeatL, 9,3, 12,4, 11,11, 13,18, 11,26, 12,34, 9,36, 8,29, 9,22, 8,15);
        p.Poly(Meat, 14,6, 16,7, 15,14, 16,21, 14,29, 15,35, 12,34, 12,27, 13,20, 12,13);
        p.Outline(Ink);
        p.Line(5,6, 6,12, MeatH); p.Line(5,17, 5,24, MeatL); p.Line(5,28, 4,33, MeatD);
        p.Line(10,5, 10,11, MeatH); p.Line(10,15, 11,20, MeatD); p.Line(10,24, 9,31, MeatH);
        p.Line(14,8, 14,14, MeatL); p.Line(14,18, 14,24, MeatH); p.Line(13,28, 14,33, MeatD);
        p.Set(6,14, MeatD); p.Set(11,22, MeatD); p.Set(13,16, MeatD); p.Set(10,33, MeatL);
        p.Save("肉干");
    }

    static void DrawWhetstone()
    {
        Pix p = new Pix(40, 20);
        p.Poly(Metal, 4,4, 31,3, 36,6, 33,10, 7,11, 3,8);
        p.Poly(MetalD, 7,11, 33,10, 33,15, 7,16);
        p.Poly(C(0x434F54), 3,8, 7,11, 7,16, 3,13);
        p.Poly(MetalD, 33,10, 36,6, 35,12, 33,15);
        p.Poly(MetalL, 6,5, 30,4, 33,6, 31,8, 8,9, 5,7);
        p.Outline(CoolInk);
        p.Line(8,12, 30,11, Metal); p.Line(8,15, 30,14, C(0x222C31));
        p.Line(10,6, 22,5, MetalH); p.Line(15,8, 29,7, MetalH);
        p.Line(6,7, 12,8, Metal); p.Line(26,5, 31,6, Metal);
        p.Set(5,12, MetalL); p.Set(33,12, Rust); p.Set(30,14, Metal);
        p.Save("磨刀石");
    }

    static void DrawTrap()
    {
        Pix p = new Pix(40, 20);
        p.Polyline(MetalD, 3, 6,10, 8,6, 13,3, 22,3, 29,5, 32,9);
        p.Polyline(Metal, 1, 7,9, 10,5, 15,4, 22,4, 28,6, 30,9);
        p.Polyline(MetalD, 3, 7,11, 10,15, 16,17, 24,16, 30,14, 33,10);
        p.Polyline(Metal, 1, 8,11, 11,14, 16,15, 23,15, 29,13, 31,10);
        int[] tx = { 11,16,22,28 };
        for (int i = 0; i < tx.Length; i++)
        {
            p.Poly(MetalL, tx[i]-1,5, tx[i]+1,5, tx[i],8);
            p.Poly(MetalL, tx[i]-1,14, tx[i]+1,14, tx[i],11);
        }
        p.Rect(9,9,30,11, MetalD);
        p.Ellipse(15,7,24,13, Metal);
        p.Ellipse(17,8,23,11, MetalL);
        p.Outline(CoolInk);
        p.Rect(18,9,22,10, MetalD); p.Set(19,8, MetalH);
        p.Line(11,5, 13,4, MetalH); p.Line(24,4, 27,5, MetalH);
        p.Set(9,12, Rust); p.Set(28,13, Rust); p.Set(14,15, Rust);
        p.Polyline(MetalD, 2, 32,11, 35,12, 36,14, 34,15, 33,14, 35,13, 37,15);
        p.Set(35,12, MetalL); p.Set(36,15, MetalL);
        p.Save("简易陷阱");
    }

    static void DrawCompost()
    {
        Pix p = new Pix(20, 20);
        p.Poly(C(0x4B3B28), 3,12, 5,9, 8,8, 9,5, 12,6, 13,8, 16,10, 17,14, 15,17, 6,17, 3,15);
        p.Poly(C(0x665033), 5,11, 8,8, 11,7, 14,10, 15,13, 11,14, 7,13);
        p.Poly(C(0x342D22), 4,14, 8,13, 12,15, 16,13, 15,16, 7,16);
        p.Outline(Ink);
        p.Poly(Leaf, 5,7, 8,5, 11,7, 9,10, 6,10);
        p.Poly(LeafD, 11,9, 14,7, 16,9, 14,12, 12,11);
        p.Line(6,8, 9,7, LeafL); p.Line(12,10, 15,9, LeafL);
        p.Line(7,12, 12,10, WoodD); p.Line(9,11, 8,9, WoodD);
        p.Set(5,13, C(0x89704A)); p.Set(10,15, C(0x75603C)); p.Set(14,14, C(0x2A271F));
        p.Set(8,16, C(0x8A7147)); p.Set(12,6, C(0x7B633D));
        p.Save("腐熟堆肥");
    }

    static void DrawSewingKit()
    {
        Pix p = new Pix(20, 20);
        p.Poly(C(0x53615B), 3,7, 7,4, 14,5, 17,8, 15,15, 11,17, 5,16, 3,13);
        p.Poly(C(0x748077), 5,7, 8,5, 13,6, 14,9, 11,12, 6,12);
        p.Poly(C(0x36443F), 4,12, 9,13, 15,10, 14,15, 10,16, 5,15);
        p.Outline(CoolInk);
        p.Line(7,11, 12,3, CoolInk); p.Line(8,11, 13,3, MetalH);
        p.Line(10,13, 15,5, CoolInk); p.Line(11,13, 16,5, MetalL);
        p.Set(13,3, MetalH); p.Set(16,5, MetalH);
        p.Line(6,8, 10,7, C(0xA7AE97)); p.Line(5,10, 8,10, C(0xA7AE97));
        p.Set(6,14, C(0x899487)); p.Set(9,15, C(0x899487)); p.Set(12,13, C(0x899487));
        p.Polyline(C(0x6A302D), 2, 5,12, 3,13, 3,15, 5,17, 9,16, 11,14);
        p.Polyline(C(0xB15B4A), 1, 5,12, 3,13, 3,15, 5,17, 9,16, 11,14);
        p.Set(10,14, C(0xD0805E));
        p.Save("针线包");
    }

    static void DrawTinderbox()
    {
        Pix p = new Pix(40, 20);
        p.Poly(Wood, 7,3, 28,2, 34,5, 31,9, 9,9, 5,7);
        p.Poly(WoodL, 8,4, 27,3, 31,5, 29,7, 10,8, 7,6);
        p.Poly(WoodD, 4,9, 28,7, 35,10, 32,16, 10,17, 4,14);
        p.Poly(Wood, 6,8, 28,8, 32,10, 29,13, 10,14, 6,12);
        p.Poly(C(0x332B25), 8,9, 27,9, 30,10, 28,12, 11,13, 8,11);
        p.Outline(Ink);
        p.Line(9,4, 26,3, WoodH); p.Line(10,7, 28,6, WoodD);
        p.Line(6,14, 11,16, 30,15, 33,12, WoodL);
        p.Poly(C(0x242729), 9,9, 14,9, 16,11, 13,12, 9,11);
        p.Set(11,9, MetalD); p.Set(14,11, Metal);
        p.Poly(TanD, 16,10, 18,9, 22,10, 24,11, 20,12, 16,12);
        p.Line(17,10, 21,11, TanL); p.Line(19,9, 22,10, WoodH); p.Set(17,12, Grain);
        p.Poly(MetalL, 25,9, 28,9, 29,11, 26,12, 24,11);
        p.Line(26,9, 28,10, MetalH); p.Set(25,11, MetalD);
        p.Rect(8,8,10,9, MetalD); p.Rect(27,7,29,8, MetalD);
        p.Set(9,8, MetalL); p.Set(28,7, MetalL);
        p.Save("火绒盒");
    }

    static void Main()
    {
        DrawWholeGrain();
        DrawFish();
        DrawWindDriedMeat();
        DrawInsect();
        DrawSeedBag();
        DrawSpice();
        DrawBread();
        DrawPreservedFruit();
        DrawGrains();
        DrawPorridge();
        DrawDriedFruit();
        DrawVegetableSoup();
        DrawButton();
        DrawBackFrame();
        DrawHoneyJar();
        DrawMeatStrips();
        DrawWhetstone();
        DrawTrap();
        DrawCompost();
        DrawSewingKit();
        DrawTinderbox();
    }
}
