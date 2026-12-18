using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;

class ContourReviewTemp
{
    class Item { public int Id; public string Name, Rel; public Item(int id, string name, string rel) { Id=id; Name=name; Rel=rel; } }
    static readonly string Root = @"c:\Users\Lenovo\Desktop\场景\道具";
    static readonly string Out = Path.Combine(Path.GetTempPath(), "contour_review_b");
    static readonly int[] DX = {-1,0,1,-1,1,-1,0,1};
    static readonly int[] DY = {-1,-1,-1,0,0,1,1,1};
    static readonly Item[] Items = {
        new Item(126,"碎兽皮","成品/碎兽皮.png"),new Item(173,"木桶","成品/木桶.png"),new Item(213,"干净布片_大","成品/干净布片_大.png"),new Item(152,"粗粮粥","成品/粗粮粥.png"),new Item(93,"金属碎片","成品/金属碎片.png"),new Item(135,"皮绳","成品/皮绳.png"),new Item(56,"饱满种子","成品/饱满种子.png"),new Item(199,"大石锤","成品/大石锤.png"),new Item(27,"水生嫩草","成品/水生嫩草.png"),new Item(148,"砖块","成品/砖块.png"),
        new Item(201,"小锤","成品/小锤.png"),new Item(62,"草绳","成品/草绳.png"),new Item(80,"甜浆果","成品/甜浆果.png"),new Item(143,"铁锭","成品/铁锭.png"),new Item(33,"甜块根","成品/甜块根.png"),new Item(72,"盐肉","成品/盐肉.png"),new Item(212,"石砌台","成品/石砌台.png"),new Item(195,"大木槌","成品/大木槌.png"),new Item(136,"皮革","成品/皮革.png"),new Item(107,"直树枝","成品/直树枝.png"),
        new Item(55,"新鲜块茎","成品/新鲜块茎.png"),new Item(192,"小石刀","成品/小石刀.png"),new Item(170,"木梯","成品/木梯.png"),new Item(58,"结实篮筐","成品/结实篮筐.png"),new Item(18,"彩色羽翎","成品/彩色羽翎.png"),new Item(6,"旧绳","成品/旧绳.png"),new Item(44,"软皮革","成品/软皮革.png"),new Item(85,"空蜜罐","成品/空蜜罐.png"),new Item(156,"蘑菇干","成品/蘑菇干.png"),new Item(153,"坚果","成品/坚果.png"),
        new Item(64,"香料","成品/香料.png"),new Item(53,"驱虫粉","成品/驱虫粉.png"),new Item(8,"常见小零件","成品/常见小零件.png"),new Item(177,"简易油灯","成品/简易油灯.png"),new Item(20,"轻质皮条","成品/轻质皮条.png"),new Item(84,"果脯","成品/果脯.png"),new Item(90,"普通菌菇","成品/普通菌菇.png"),new Item(81,"干净陶罐","成品/干净陶罐.png"),new Item(139,"防水封蜡","成品/防水封蜡.png"),new Item(96,"稀奇小物","成品/稀奇小物.png"),
        new Item(61,"蔬菜种子","成品/蔬菜种子.png"),new Item(193,"小木铲","成品/小木铲.png"),new Item(60,"常见蘑菇","成品/常见蘑菇.png"),new Item(54,"空药瓶","成品/空药瓶.png"),new Item(180,"小锅","成品/小锅.png"),new Item(137,"纸张","成品/纸张.png"),new Item(144,"铁钉","成品/铁钉.png"),new Item(129,"旧贝壳","成品/旧贝壳.png"),new Item(74,"润滑油","成品/润滑油.png"),new Item(134,"粗布","成品/粗布.png"),
        new Item(78,"简易背架","成品/简易背架.png"),new Item(13,"林径简图","成品/林径简图.png"),new Item(42,"坚韧弓弦","成品/坚韧弓弦.png"),new Item(141,"石板","成品/石板.png"),new Item(57,"腐熟堆肥","成品/腐熟堆肥.png"),new Item(65,"精巧扣件","成品/精巧扣件.png"),new Item(88,"软苔藓","成品/软苔藓.png"),new Item(70,"小布袋","成品/小布袋.png"),new Item(196,"短木杖","成品/短木杖.png"),new Item(210,"陶瓶","成品/陶瓶.png")
    };
    static bool Ink(Bitmap b,int x,int y) { return x>=0 && y>=0 && x<b.Width && y<b.Height && b.GetPixel(x,y).A>0; }
    static int N(Bitmap b,int x,int y) { int n=0; for(int i=0;i<8;i++) if(Ink(b,x+DX[i],y+DY[i])) n++; return n; }
    static void Analyze(Item item)
    {
        string path=Path.Combine(Root,item.Rel);
        using(Bitmap b=new Bitmap(path))
        {
            bool[,] seen=new bool[b.Width,b.Height]; List<int> sizes=new List<int>(); List<string> endpoints=new List<string>(), holes=new List<string>(); int opaque=0, partial=0;
            for(int y=0;y<b.Height;y++) for(int x=0;x<b.Width;x++) {
                Color c=b.GetPixel(x,y); if(c.A==0) continue; opaque++; if(c.A<255) partial++;
                if(!seen[x,y]) { int size=0; Queue<Point> q=new Queue<Point>(); q.Enqueue(new Point(x,y)); seen[x,y]=true; while(q.Count>0) { Point p=q.Dequeue(); size++; for(int i=0;i<8;i++){int nx=p.X+DX[i],ny=p.Y+DY[i]; if(Ink(b,nx,ny)&&!seen[nx,ny]){seen[nx,ny]=true;q.Enqueue(new Point(nx,ny));}}} sizes.Add(size); }
                if(N(b,x,y)<=1) endpoints.Add(x+","+y+":"+N(b,x,y));
            }
            for(int y=0;y<b.Height;y++) for(int x=0;x<b.Width;x++) if(!Ink(b,x,y)&&N(b,x,y)>=7) holes.Add(x+","+y);
            sizes.Sort((a,c)=>c.CompareTo(a));
            Console.WriteLine("#"+item.Id+" "+item.Name+" "+b.Width+"x"+b.Height+" ink="+opaque+" partial="+partial+" comps="+string.Join("/",sizes.Take(12))+" endpoints="+string.Join(" ",endpoints.Take(30))+" holes="+string.Join(" ",holes.Take(20)));
        }
    }
    static void Dump(Item item)
    {
        using(Bitmap b=new Bitmap(Path.Combine(Root,item.Rel))) {
            Console.WriteLine("MASK #"+item.Id+" "+item.Name+" "+b.Width+"x"+b.Height);
            for(int y=0;y<b.Height;y++) {
                string row="";
                for(int x=0;x<b.Width;x++) {
                    if(Ink(b,x,y)) row+=N(b,x,y)<=1?'@':'#'; else row+=N(b,x,y)>=7?'o':'.';
                }
                Console.WriteLine(y.ToString("00")+" "+row);
            }
        }
    }
    static void Sheet(Item[] items,string output)
    {
        const int CW=440,CH=610,COLS=5;
        int rows=(items.Length+COLS-1)/COLS;
        using(Bitmap sheet=new Bitmap(CW*COLS,CH*rows,PixelFormat.Format32bppArgb))
        using(Graphics g=Graphics.FromImage(sheet)) {
            g.Clear(Color.FromArgb(238,238,238)); g.InterpolationMode=InterpolationMode.NearestNeighbor; g.PixelOffsetMode=PixelOffsetMode.Half;
            using(Font font=new Font("Microsoft YaHei",14)) using(Brush ink=new SolidBrush(Color.Black))
            for(int i=0;i<items.Length;i++) {
                Item item=items[i]; int col=i%COLS,row=i/COLS,ox=col*CW,oy=row*CH;
                g.DrawString("#"+item.Id+" "+item.Name,font,ink,ox+8,oy+6);
                using(Bitmap b=new Bitmap(Path.Combine(Root,item.Rel))) {
                    int scale=Math.Max(8,Math.Min(16,Math.Min(400/b.Width,540/b.Height)));
                    int w=b.Width*scale,h=b.Height*scale,x=ox+(CW-w)/2,y=oy+45+(540-h)/2;
                    for(int py=0;py<b.Height;py++) for(int px=0;px<b.Width;px++) using(Brush bg=new SolidBrush(((px+py)&1)==0?Color.FromArgb(250,250,250):Color.FromArgb(215,215,215))) g.FillRectangle(bg,x+px*scale,y+py*scale,scale,scale);
                    g.DrawImage(b,new Rectangle(x,y,w,h),0,0,b.Width,b.Height,GraphicsUnit.Pixel);
                    g.DrawRectangle(Pens.Gray,x-1,y-1,w+1,h+1);
                }
            }
            sheet.Save(output,ImageFormat.Png);
        }
    }
    static void Main(string[] args)
    {
        if(args.Length>0 && args[0]=="mask") { foreach(string s in args.Skip(1)) { Item item=Items.FirstOrDefault(v=>v.Id.ToString()==s); if(item!=null) Dump(item); } return; }
        Directory.CreateDirectory(Out);
        foreach(Item item in Items) Analyze(item);
        for(int i=0;i<Items.Length;i+=10) { Item[] part=Items.Skip(i).Take(10).ToArray(); string p=Path.Combine(Out,"review_"+(i/10+1)+".png"); Sheet(part,p); Console.WriteLine("SHEET "+p); }
    }
}
