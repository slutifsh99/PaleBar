// Build-time only. Rasterize the project's existing static portraits and all
// type at 2x, so the player needs neither a font install nor separate image files.
using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Collections.Generic;
using System.Text;

static class Atlas
{
    static int x = 2, y = 2, row;
    static Bitmap tex = new Bitmap(2048, 2560, PixelFormat.Format32bppArgb);
    static List<string> map = new List<string>();
    static Color Ice = Color.FromArgb(246,245,236), Silver = Color.FromArgb(191,204,216),
        Ink = Color.FromArgb(249,7,10,20);
    const string Names = "双蝇王 格鲁兹之母 假骑士 苔藓冲锋者 大黄蜂(一) 戈布 粪虫防御者 灵魂战士 育母毛里克 奥罗与马托 泽若 水晶守卫 灵魂大师 奥波路波 战斗姐妹 马尔穆 吸虫之母 残破容器 加利安 绘画大师席奥 蜂巢骑士 胡长老 收藏家 神之驯兽师 剧团团长格林 守望者骑士 乌姆 有翼诺斯克 斯莱 大黄蜂(二) 暴怒守卫 失落近亲 无眼 叛徒领主 白色防御者 灵魂暴君 马科斯 灰色王子左特 失败冠军 梦魇之王格林 纯粹容器 无上辐光";
    static void Tile(string id,int w,int h,Action<Graphics> render)
    {
        if (x+w+2>1024) { x=2; y+=row+4; row=0; }
        if (y+h+2>1280) throw new Exception("Atlas overflow");
        using (var g=Graphics.FromImage(tex))
        {
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            g.ScaleTransform(2,2);
            g.TranslateTransform(x,y);
            g.SetClip(new Rectangle(0,0,w,h));
            render(g);
        }
        map.Add(id+"\t"+x+"\t"+y+"\t"+w+"\t"+h);
        x+=w+4; row=Math.Max(row,h);
    }
    static void Caption(string id,string text,string face,int size,Color color)
    {
        using(var p=new GraphicsPath())
        using(var family=new FontFamily(face))
        using(var outline=new Pen(Ink,4){LineJoin=LineJoin.Round})
        using(var shadow=new Pen(Color.FromArgb(140,0,0,0),6){LineJoin=LineJoin.Round})
        using(var brush=new SolidBrush(color))
        {
            p.AddString(text,family,(int)FontStyle.Bold,size,new PointF(),StringFormat.GenericTypographic);
            var box=p.GetBounds();
            int width=(int)Math.Ceiling(box.Width)+10;
            Tile(id,width,38,g=>{
                g.TranslateTransform(5-box.Left,19-box.Top-box.Height/2);
                g.TranslateTransform(1,1.5f);g.DrawPath(shadow,p);
                g.TranslateTransform(-1,-1.5f);g.DrawPath(outline,p);g.FillPath(brush,p);
            });
        }
    }
    static void Icon(string file,int id)
    {
        using(var im=new Bitmap(file))
        using(var attr=new ImageAttributes())
        {
            int x0=im.Width,y0=im.Height,x1=0,y1=0;
            for(int j=0;j<im.Height;j+=4)for(int i=0;i<im.Width;i+=4)
                if(im.GetPixel(i,j).A>12) {x0=Math.Min(x0,i);x1=Math.Max(x1,i);y0=Math.Min(y0,j);y1=Math.Max(y1,j);}
            int w=x1-x0+10,h=y1-y0+10;
            float scale=79f/Math.Max(w,h);
            int dw=(int)Math.Round(scale*w),dh=(int)Math.Round(scale*h);
            using(var small=new Bitmap(dw*2,dh*2))
            {
                using(var tmp=Graphics.FromImage(small))
                {
                    tmp.InterpolationMode=InterpolationMode.HighQualityBicubic;
                    tmp.DrawImage(im,new Rectangle(0,0,small.Width,small.Height),x0-4,y0-4,w,h,GraphicsUnit.Pixel);
                }
                var m=new ColorMatrix();m.Matrix00=m.Matrix11=m.Matrix22=0;
                m.Matrix40=.78f;m.Matrix41=.84f;m.Matrix42=.89f;m.Matrix33=.37f;
                attr.SetColorMatrix(m);
                Tile("i"+id,88,88,g=>{
                    var dest=new Rectangle((88-dw)/2,(88-dh)/2,dw,dh);
                    for(int i=0;i<8;i++){
                        Rectangle edge=dest; double a=i*Math.PI/4;
                        edge.Offset((int)Math.Round(2*Math.Cos(a)),(int)Math.Round(2*Math.Sin(a)));
                        g.DrawImage(small,edge,0,0,small.Width,small.Height,GraphicsUnit.Pixel,attr);
                    }
                    g.DrawImage(small,dest);
                });
            }
        }
    }
    static Point[] Diamond(int x0,int r) => new[]{new Point(x0-r,12),new Point(x0,12-r),new Point(x0+r,12),new Point(x0,12+r)};
    static Point[] Rim(int dx,int dy) => new[]{new Point(16-dx,12),new Point(16,12-dy),new Point(524,12-dy),new Point(524+dx,12),new Point(524,12+dy),new Point(16,12+dy)};
    // An original eight-spoke amber brooch for the non-winged encounter.
    static void AmberBrooch(Graphics g)
    {
        using (var halo = new Pen(Color.FromArgb(160,220,230,238),6))
        using (var ink = new Pen(Ink,4))
        using (var glint = new Pen(Silver,1.8f))
        using (var shell = new LinearGradientBrush(new Point(28,18),new Point(62,61),Color.FromArgb(99,111,147),Ink))
        using (var amber = new LinearGradientBrush(new Point(42,27),new Point(50,63),Color.FromArgb(255,236,180),Color.FromArgb(219,103,53)))
        {
            foreach (var p in new[] { halo, ink, glint })
            for (int side=-1;side<=1;side+=2)
            for (int j=0;j<4;j++)
            {
                int x0=44+side*10, x1=44+side*(21+j*3), y1=9+j*13;
                g.DrawLines(p,new[] { new Point(x0,34+6*j), new Point(x1,y1),new Point(x1+side*8,y1+19) });
            }
            Point[] cut={new Point(44,17),new Point(63,34),new Point(58,58),new Point(44,75),new Point(30,58),new Point(25,34)};
            g.DrawPolygon(halo,cut); g.FillPolygon(shell,cut); g.DrawPolygon(ink,cut); g.DrawPolygon(glint,cut);
            Point[] gem={new Point(44,26),new Point(56,41),new Point(44,63),new Point(32,41)};
            g.FillPolygon(amber,gem); g.DrawPolygon(ink,gem);
            g.DrawLine(Pens.White,39,40,44,33);
        }
    }
    static void Main(string[] args)
    {
        string[] names=Names.Split(' ');
        if(names.Length!=42)throw new Exception("Roster");
        for(int i=1;i<=42;i++){
            var files=Directory.GetFiles(args[0],"R"+i.ToString("00")+"-*.png");
            if(files.Length!=1) throw new Exception("Portrait "+i);
            Icon(files[0],i);
        }
        for(int i=1;i<=42;i++) Caption("n"+i,names[i-1],"Microsoft YaHei",21,Ice);
        Tile("i43",88,88,AmberBrooch);
        Caption("n43","诺斯克","Microsoft YaHei",21,Ice);
        foreach (var s in new[]{"复仇蝇之王","螳螂领主"}) Caption(s,s,"Microsoft YaHei",21,Ice);
        foreach(string s in "护甲 1/3|护甲 2/3|护甲 3/3|露头 1/3|露头 2/3|露头 3/3|双王合计|双体合计|单人|双人合计|三人合计|骑士合计|六骑合计|奥罗|一阶段|二阶段|坐骑|狂暴回血|骨钉收尾|触发终结".Split('|'))
            Caption(s,s,"Microsoft YaHei",18,Silver);
        foreach(char ch in "0123456789/"){
            Caption("a"+ch,ch.ToString(),"Georgia",22,Ice);
            Caption("b"+ch,ch.ToString(),"Georgia",17,Silver);
        }
        Tile("rim",540,24,g=>{
            using(var black=new SolidBrush(Ink))
            using(var trim=new Pen(Color.FromArgb(183,199,209),1.1f))
            using(var ice=new SolidBrush(Ice))
            {
                g.FillPolygon(black,Rim(12,10)); g.DrawPolygon(trim,Rim(8,7));
                foreach(int px in new[]{7,533}){
                    g.FillPolygon(black,Diamond(px,7));g.FillPolygon(ice,Diamond(px,5));g.FillPolygon(black,Diamond(px,2));
                }
            }
        });
        Tile("life",16,10,g=>{
            using(var b=new LinearGradientBrush(new PointF(0,0),new PointF(0,10),Color.White,Color.FromArgb(153,171,186)))
            { b.Blend=new Blend{Positions=new[]{0f,.25f,.6f,1f},Factors=new[]{.12f,0f,.23f,1f}};g.FillRectangle(b,0,0,16,10);}
        });
        Tile("tick",2,5,g=>{using(var b=new SolidBrush(Color.FromArgb(225,38,48,65)))g.FillRectangle(b,0,0,2,5);});
        File.WriteAllLines(Path.Combine(args[1],"Atlas.tsv"),map,new UTF8Encoding(false));
        using(var cropped=tex.Clone(new Rectangle(0,0,tex.Width,2*(y+row+2)),PixelFormat.Format32bppArgb))
            cropped.Save(Path.Combine(args[1],"Atlas.png"),ImageFormat.Png);
        Console.WriteLine("Baked "+map.Count+" HUD sprites");
    }
}
