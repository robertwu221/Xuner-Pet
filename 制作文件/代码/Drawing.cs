// 梵·醺儿 / Windows double desktop companion. All art is embedded as PNG resources.
// The transparent window uses a premultiplied top-down DIB. No screen captures or global input hooks.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

static class WindowApi {
    public const int Layered=0x00080000, Tool=0x80, NoActivate=0x08000000;
    [StructLayout(LayoutKind.Sequential,Pack=1)]
    public struct Blend { public byte Operation, Flags, Alpha, Format; }
    [StructLayout(LayoutKind.Sequential)]
    public struct Dib {
        public int Size,Width,Height;
        public short Planes,Bits;
        public int Compression,Image,XP,YP,Colors,Important;
    }
    [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr context);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] public static extern IntPtr CreateDIBSection(IntPtr dc,ref Dib info,uint usage,out IntPtr bits,IntPtr map,uint offset);
    [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
    [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr obj);
    [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr dc);
    [DllImport("user32.dll",SetLastError=true)] public static extern bool UpdateLayeredWindow(
        IntPtr hwnd,IntPtr hdcDest,ref Point destination,ref Size size,IntPtr dc,ref Point origin,uint chroma,ref Blend blend,int flags);
}
sealed class Surface:IDisposable {
    IntPtr dc,handle,old;
    public Bitmap Image;
    public Surface(int width,int height) {
        var d=new WindowApi.Dib();
        d.Size=Marshal.SizeOf(typeof(WindowApi.Dib)); d.Width=width;d.Height=-height;d.Planes=1;d.Bits=32;
        dc=WindowApi.CreateCompatibleDC(IntPtr.Zero);
        IntPtr data;
        handle=WindowApi.CreateDIBSection(dc,ref d,0,out data,IntPtr.Zero,0);
        if(handle==IntPtr.Zero||data==IntPtr.Zero)throw new Win32Exception();
        old=WindowApi.SelectObject(dc,handle);
        Image=new Bitmap(width,height,width*4,PixelFormat.Format32bppPArgb,data);
    }
    public void Blit(IntPtr hwnd,Point at) {
        var b=new WindowApi.Blend{Alpha=255,Format=1};
        Point zero=Point.Empty;Size sz=Image.Size;
        if(!WindowApi.UpdateLayeredWindow(hwnd,IntPtr.Zero,ref at,ref sz,dc,ref zero,0,ref b,2))
            throw new Win32Exception(Marshal.GetLastWin32Error());
    }
    public void Dispose(){
        if(Image!=null)Image.Dispose(); Image=null;
        if(old!=IntPtr.Zero)WindowApi.SelectObject(dc,old);
        if(handle!=IntPtr.Zero)WindowApi.DeleteObject(handle);
        if(dc!=IntPtr.Zero)WindowApi.DeleteDC(dc);
        handle=dc=old=IntPtr.Zero;
    }
}
sealed class Art: IDisposable {
    readonly Bitmap[] originals=new Bitmap[58];
    readonly Bitmap[] scaled=new Bitmap[58];
    public readonly bool IsPixel;
    public int Size;
    public Art(bool isPixel,int px){
        IsPixel=isPixel;
        for(int i=0;i<58;i++){
            using(Stream s=Assembly.GetExecutingAssembly().GetManifestResourceStream((isPixel?"P":"Q")+i+".png"))
            using(Bitmap input=new Bitmap(s)){originals[i]=new Bitmap(input);}
        }
        Resize(px);
    }
    public void Resize(int px){
        Size=px;
        for(int i=0;i<58;i++){
            if(scaled[i]!=null)scaled[i].Dispose();
            var b=scaled[i]=new Bitmap(px,px,PixelFormat.Format32bppPArgb);
            using(Graphics g=Graphics.FromImage(b)){
                g.CompositingMode=CompositingMode.SourceCopy;
                g.PixelOffsetMode=PixelOffsetMode.Half;
                g.InterpolationMode=IsPixel?InterpolationMode.NearestNeighbor:InterpolationMode.HighQualityBicubic;
                g.DrawImage(originals[i],new Rectangle(0,0,px,px),new Rectangle(0,0,originals[i].Width,originals[i].Height),GraphicsUnit.Pixel);
            }
        }
    }
    public Bitmap Get(int i){return scaled[i];}
    public void Dispose(){foreach(var v in originals)v.Dispose();foreach(var v in scaled)v.Dispose();}
}
// Each beat calls a separately drawn full-body sprite. Foot origin is persistent.
enum Scene { Idle, Toast, Peek, Cuddle, Sip, Dizzy, Sulk, Dash, Tears, Hush, Fixate, Feign, Offer, Jealous, Answer, Forget, Possess, Tug, Encore, Pat, Hug, Pretend, Hide, Found, Welcome, Pout, Ghost, Goddess, Memory, Heart, Serve, Watch, Bond, Quiet, Water, Sway, Vow, Share, Cupid, Locket }
struct FrameState {
    public int Pose,Up,Travel,Nudge,Lower,EyeX,EyeY,Flavor;
    public double FlavorTime;
    public bool Look;
    public double Clip;
    public double Cheer,Nap,Pop,Swirl,Pulse,Shiver;
    public string Line;
    public bool Dark;
    public static FrameState Idle(){return new FrameState{Cheer=-1,Nap=-1,Swirl=-1,Pulse=-1,Shiver=-1};}
}
static class Motion {
    // frame indices 0..3 stand / blink / toast / sit, 4..9 everyday, 10..15 possessive
    public static double Unit(double x){return Math.Min(1,Math.Max(0,x));}
    public static double Ease(double x){x=Unit(x);return x*x*(3-2*x);}
    public static double Arc(double u){u=Unit(u);return 4*u*(1-u);}
    static double Wave(long t,int period){return Math.Sin(t*Math.PI*2/period);}
    public static int Length(Scene which){
        if((int)which>=(int)Scene.Serve)return Heartplay.Duration(which);
        if((int)which>=(int)Scene.Pat)return Playbook.Duration(which);
        switch(which){
            case Scene.Toast:return 2310;
            case Scene.Peek:return 2340;
            case Scene.Cuddle:return 2420;
            case Scene.Sip:return 3360;
            case Scene.Dizzy:return 2530;
            case Scene.Sulk:return 2550;
            case Scene.Dash:return 1380;
            case Scene.Tears:return 3410;
            case Scene.Hush:return 3420;
            case Scene.Fixate:return 4750;
            case Scene.Feign:return 4740;
            case Scene.Offer:return 3890;
            case Scene.Jealous:case Scene.Answer:return 10300;
            case Scene.Forget:return 6140;
            case Scene.Possess:return 9130;
            case Scene.Tug:return 1950;
            case Scene.Encore:return 3250;
        }
        return 0;
    }
    static void Tag(ref FrameState f,int pose,string line,bool dark=false){
        f.Pose=pose;f.Line=line;f.Dark=dark;
    }
    public static FrameState Action(int sz,Scene which,long t,int distance,bool nap,bool blink,bool drag,long now,int flavor){
        var f=FrameState.Idle();
        if(drag){Tag(ref f,8,"要带我去哪？");f.Shiver=now%720/720.0;return f;}
        if(which==Scene.Idle||t<0||t>=Length(which)){
            if(nap){f.Pose=3;f.Nap=now%2800/2800.0;}
            else if(blink)f.Pose=1;
            return f;
        }
        bool alt=(flavor&1)!=0;
        switch(which){
        case Scene.Toast:
            if(t<120)f.Pose=1;
            else if(t<1370){
                Tag(ref f,2,alt?"再来一杯！":"干杯！");
                f.Up=(int)Math.Round(sz*(.148*Arc((t-120)/530.0)+.033*Arc((t-650)/260.0)));
                f.Cheer=(t-120)/1300.0;
            }else if(t<2100)f.Pose=5;else f.Pose=1;
            break;
        case Scene.Peek:
            if(t<175)f.Pose=1;
            else if(t<1810)Tag(ref f,4,alt?"你在看谁？":"被发现了。");
            else f.Pose=t<2190?1:0;
            break;
        case Scene.Cuddle:
            if(t<260)f.Pose=4;
            else if(t<2180)Tag(ref f,5,alt?"还想再摸一下。":"再靠近一点。");
            else f.Pose=1;
            break;
        case Scene.Sip:
            if(t<340)f.Pose=0;
            else if(t<1720)Tag(ref f,6,alt?"我只抿一口。":"咕嘟，咕嘟。");
            else if(t<1970)f.Pose=1;
            else if(t<3150)Tag(ref f,7,"怎么有两个你？");
            else f.Pose=3;
            break;
        case Scene.Dizzy:
            if(t<340)f.Pose=6;
            else if(t<2200)Tag(ref f,7,alt?"地板在摇。":"我才没醉！");
            else f.Pose=3;
            break;
        case Scene.Sulk:
            if(t<470)f.Pose=4;
            else if(t<2190)Tag(ref f,8,alt?"哼，偏心。":"她有我可爱？");
            else f.Pose=1;
            break;
        case Scene.Dash:
            if(t<125)f.Pose=4;
            else if(t<1125){
                Tag(ref f,9,alt?"等等我！":"抓到你啦！");
                if(t>=225)Playbook.Run(ref f,sz,t-225,900,distance);
            }else{f.Pose=1;f.Travel=distance;}
            break;
        case Scene.Tears:
            if(t<350)f.Pose=8;
            else if(t<2670)Tag(ref f,15,alt?"说好陪我的。":"再陪我一会儿？");
            else f.Pose=3;
            break;
        case Scene.Hush:
            if(t<540)f.Pose=10;
            else if(t<1360)Tag(ref f,11,"嘘。",true);
            else if(t<3190)Tag(ref f,12,alt?"别告诉她。":"这是我俩的秘密。",true);
            else f.Pose=1;
            break;
        case Scene.Fixate:
            if(t<800)Tag(ref f,4,"咦？");
            else if(t<1930)Tag(ref f,10,"……",true);
            else if(t<4300)Tag(ref f,11,alt?"找到你了。":"我一直在看你。",true);
            else f.Pose=1;
            break;
        case Scene.Feign:
            if(t<1340)Tag(ref f,15,"你又要走？");
            else if(t<2050)f.Pose=10;
            else if(t<4080)Tag(ref f,13,"骗你的。",true);
            else f.Pose=1;
            break;
        case Scene.Offer:
            if(t<1090)Tag(ref f,6,"我喝过了。");
            else if(t<1640)f.Pose=11;
            else if(t<3710)Tag(ref f,14,alt?"就剩最后一口。":"现在轮到你了。",true);
            else f.Pose=1;
            break;
        case Scene.Forget:
            if(t<1570)Tag(ref f,4,"还在忙吗？");
            else if(t<2800)Tag(ref f,10,"……",true);
            else if(t<4670)Tag(ref f,11,"没关系，我等你。",true);
            else if(t<5970)Tag(ref f,12,"我很会等的。",true);
            else f.Pose=1;
            break;
        case Scene.Possess:
            if(t<1220)Tag(ref f,4,"你终于回来了。");
            else if(t<2490)Tag(ref f,5,"我好想你。");
            else if(t<3550)Tag(ref f,10,"……",true);
            else if(t<5080)Tag(ref f,11,"刚才在陪谁？",true);
            else if(t<6680)Tag(ref f,12,"嘘，别急着答。",true);
            else if(t<8420)Tag(ref f,14,"先把这杯喝了。",true);
            else if(t<8890)f.Pose=13;
            else f.Pose=1;
            break;
        // Synchronized two-pet scene. Only one voice speaks at each beat.
        case Scene.Answer:
            if(t<1150)Tag(ref f,2,"陪我干杯！");
            else if(t<2240)f.Pose=6;
            else if(t<3370)f.Pose=7;
            else if(t<4820)Tag(ref f,4,"你还数着呢？");
            else if(t<5570)f.Pose=0;
            else if(t<6860)f.Pose=8;
            else if(t<8190)f.Pose=15;
            else if(t<9720)f.Pose=10;
            else f.Pose=11;
            break;
        case Scene.Jealous:
            if(t<910)f.Pose=4;
            else if(t<1780)f.Pose=8;
            else if(t<3250)Tag(ref f,8,"你点了她两次。");
            else if(t<4370)f.Pose=15;
            else if(t<5550)Tag(ref f,10,"……",true);
            else if(t<6810)Tag(ref f,11,"每一下都数。",true);
            else if(t<8270)Tag(ref f,12,"嘘，该我了。",true);
            else if(t<10040)Tag(ref f,14,"这杯只给你。",true);
            else f.Pose=13;
            break;
        case Scene.Tug:
            if(t<570)f.Pose=8;
            else if(t<1740)Tag(ref f,4,alt?"怎么又放下了？":"就放这儿？");
            else f.Pose=1;
            break;
        case Scene.Encore:
            if(t<970)Tag(ref f,5,"还要摸摸？");
            else if(t<1390)f.Pose=10;
            else if(t<3020)Tag(ref f,13,"那就别松手。",true);
            else f.Pose=1;
            break;
        }
        // Secondary animation cues share the exact same timings on both desktops and previews.
        switch(f.Pose){
        case 4:f.Nudge=(int)Math.Round(-sz*.021*(1+Wave(t,1740)));break;
        case 5:
            f.Up=(int)Math.Round(sz*.029*(1+Wave(t,780)));
            f.Cheer=(t%1710)/1710.0;
            f.Pop=.046+.018*Wave(t,840);break;
        case 6:f.Up=(int)Math.Round(sz*.009*(1+Wave(t,600)));break;
        case 7:
            f.Nudge=(int)Math.Round(sz*.048*Wave(t,900));
            f.Up=(int)Math.Round(sz*.017*(1+Wave(t,450)));f.Swirl=t%1410/1410.0;break;
        case 8:f.Shiver=t%870/870.0;f.Nudge=(int)Math.Round(sz*.009*Wave(t,145));break;
        case 10:f.Dark=true;break;
        case 11:
            f.Dark=true;f.Pulse=t%1080/1080.0;
            f.Pop=.032+.013*Wave(t,1080);break;
        case 12:f.Dark=true;f.Pop=.025;break;
        case 13:
            f.Dark=true;f.Pop=.075+.012*Wave(t,510);f.Up=(int)Math.Round(sz*.011*(1+Wave(t,220)));
            f.Cheer=(t%1210)/1210.0;
            f.Nudge=(int)Math.Round(sz*.015*Wave(t,175));break;
        case 14:f.Dark=true;f.Pop=.098+.014*Wave(t,1200);f.Pulse=t%1160/1160.0;break;
        case 15:f.Up=(int)Math.Round(sz*.008*(1+Wave(t,345)));break;
        }
        return f;
    }
}
static class Drawing {
    static readonly string[] pixelHeart={"0110110","1111111","1111111","0111110","0011100","0001000"};
    static void Heart(Graphics g,float x,float y,float r,float alpha,bool pixel,int n){
        float t=Math.Max(0f,Math.Min(1f,alpha));
        Color c=n%2==0?Color.FromArgb((int)(255*t),255,72,129):Color.FromArgb((int)(255*t),255,138,167);
        using(var b=new SolidBrush(c))
        using(var edge=new Pen(Color.FromArgb((int)(238*t),255,236,212),Math.Max(.9f,r*.15f))){
            if(pixel){
                int u=Math.Max(1,(int)Math.Round(r/3.5));
                int l=(int)Math.Round(x-3.5*u),top=(int)Math.Round(y-3*u);
                for(int row=0;row<6;row++) for(int i=0;i<7;i++)if(pixelHeart[row][i]=='1')g.FillRectangle(b,l+i*u,top+row*u,u,u);
                using (var gleam=edge.Brush) g.FillRectangle(gleam,l+u,top+u,u,u);
            }else using(var p=new GraphicsPath()){
                p.AddBezier(x,y+r,x-.48f*r,y+.4f*r,x-1.45f*r,y-.27f*r,x-.81f*r,y-.85f*r);
                p.AddBezier(x-.81f*r,y-.85f*r,x-.51f*r,y-1.11f*r,x-.18f*r,y-.98f*r,x,y-.68f*r);
                p.AddBezier(x,y-.68f*r,x+.21f*r,y-.98f*r,x+.54f*r,y-1.1f*r,x+.81f*r,y-.85f*r);
                p.AddBezier(x+.81f*r,y-.85f*r,x+1.45f*r,y-.27f*r,x+.48f*r,y+.4f*r,x,y+r);
                p.CloseFigure();g.FillPath(b,p);g.DrawPath(edge,p);
            }
        }
    }
    static GraphicsPath BubbleBox(RectangleF rect,float r,bool pixel) {
        var p=new GraphicsPath();float x=rect.X,y=rect.Y,w=rect.Width,h=rect.Height;
        if(pixel){
            float s=(float)Math.Round(r*.44f);
            p.AddPolygon(new PointF[]{new PointF(x+s,y),new PointF(x+w-s,y),new PointF(x+w-s,y+s),new PointF(x+w,y+s),
                new PointF(x+w,y+h-s),new PointF(x+w-s,y+h-s),new PointF(x+w-s,y+h),new PointF(x+s,y+h),
                new PointF(x+s,y+h-s),new PointF(x,y+h-s),new PointF(x,y+s),new PointF(x+s,y+s)});
        }else{
            p.AddArc(x,y,2*r,2*r,180,90);p.AddArc(x+w-2*r,y,2*r,2*r,270,90);
            p.AddArc(x+w-2*r,y+h-2*r,2*r,2*r,0,90);p.AddArc(x,y+h-2*r,2*r,2*r,90,90);p.CloseFigure();
        }
        return p;
    }
    static void Say(Graphics g,Art art,FrameState f,int x,int y){
        if(String.IsNullOrEmpty(f.Line))return;
        int sz=art.Size;float em=Math.Max(12,(float)Math.Round(sz*.085));
        float mid=x+sz/2, h=(float)Math.Ceiling(em*1.76);
        if(f.Line.Length>=10)em=Math.Min(em,Math.Max(10f,sz/(f.Line.Length+1.25f)));
        using(Font font=new Font("Microsoft YaHei UI",em,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var sf=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap}){
            float w=(float)Math.Ceiling(g.MeasureString(f.Line,font).Width+em*1.46f);
            float left=(float)Math.Round(mid-w/2),top=(float)Math.Round(y-Math.Max(sz*.184,16)-h);
            var rect=new RectangleF(left,top,w,h);
            Color bg=f.Dark?Color.FromArgb(53,15,42):Color.FromArgb(255,249,238);
            Color text=f.Dark?Color.FromArgb(255,213,226):Color.FromArgb(65,24,52);
            Color stroke=f.Dark?Color.FromArgb(255,94,151):Color.FromArgb(107,41,73);
            using(var pen=new Pen(stroke,Math.Max(1.6f,em*.102f)))
            using(var back=new SolidBrush(bg))
            using(var brush=new SolidBrush(text))
            using(var shadow=new SolidBrush(Color.FromArgb(92,37,4,31)))
            using(var card=BubbleBox(rect,h*.35f,art.IsPixel)){
                pen.LineJoin=LineJoin.Round;
                var save=g.Save();g.TranslateTransform(0,(float)Math.Round(.15*em));g.FillPath(shadow,card);g.Restore(save);
                var tri=new PointF[]{new PointF(mid-em*.43f,rect.Bottom-1),new PointF(mid-em*.09f,rect.Bottom+em*.39f),new PointF(mid+em*.46f,rect.Bottom-1)};
                g.FillPath(back,card);g.DrawPath(pen,card);g.FillPolygon(back,tri);g.DrawLines(pen,tri);
                g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                g.DrawString(f.Line,font,brush,rect,sf);
            }
        }
    }
    static void Mood(Graphics g,Art art,FrameState f,int x,int y){
        float sz=art.Size;
        if(f.Swirl>=0)for(int j=0;j<3;j++){
            double a=(f.Swirl+j/3.0)*2*Math.PI;float xx=x+sz*(float)(.5+.36*Math.Cos(a)),yy=y+sz*(float)(.017+.061*Math.Sin(a)),r=sz*.038f;
            using(var gold=new SolidBrush(Color.FromArgb(255,213,103)))
            using(var pen=new Pen(Color.FromArgb(99,39,61),Math.Max(1,sz*.007f))){
                var points=new List<PointF>();
                for(int i=0;i<8;i++){double k=i*Math.PI/4,d=(i%2==0?1:.37)*r;points.Add(new PointF(xx+(float)(d*Math.Cos(k)),yy+(float)(d*Math.Sin(k))));}
                g.FillPolygon(gold,points.ToArray());g.DrawPolygon(pen,points.ToArray());
            }
        }
        if(f.Shiver>=0){
            float c=x+sz*.83f,d=y+sz*.108f;
            float r=sz*(float)(.044+.009*Math.Sin(f.Shiver*4*Math.PI));
            using(var pen=new Pen(Color.FromArgb(230,237,41,91),Math.Max(2,sz*.015f)))
            using(var rim=new Pen(Color.FromArgb(255,244,233),Math.Max(3.4f,sz*.033f))){
                pen.LineJoin=rim.LineJoin=LineJoin.Round;
                for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2){
                    PointF[] path={new PointF(c+i*r*.28f,d+j*r),new PointF(c+i*r*.35f,d+j*r*.35f),new PointF(c+i*r,d+j*r*.28f)};
                    g.DrawLines(rim,path);g.DrawLines(pen,path);
                }
            }
        }
        if(f.Pulse>=0){
            double t=f.Pulse;
            float beat=(float)(Motion.Arc(t*5)+.64*Motion.Arc((t-.27)*6));
            Heart(g,x+sz*.13f,y+sz*.11f,sz*(.029f+.022f*beat),.84f+.16f*beat,art.IsPixel,0);
        }
    }
    public static int Pad(int size){return Math.Max(42,size/6);}
    public static int Head(int size){return Math.Max(58,size/2);}
    // Small drink-specific particles keep the pink cup readable at desktop size.
    static void Flavors(Graphics g,int x,int y,int size,FrameState f,bool pixel){
        var transform=g.Save();
        g.SmoothingMode=pixel?SmoothingMode.None:SmoothingMode.AntiAlias;
        Color dark=Color.FromArgb(92,26,56);
        for(int j=0;j<6;j++){
            double u=(f.FlavorTime-.107*j)/.45;
            if(u<0||u>=1)continue;
            int alpha=(int)(255*Math.Min(1,Math.Min(u*7,(1-u)*4)));
            double theta=(j+1)*2.15;
            float px=x+size*(float)(.50+(j%2==0?-1:1)*(.29+.134*u+.033*Math.Sin(theta+u*4)));
            float py=y+size*(float)(.467-.50*u+.076*Math.Cos(theta));
            float r=size*(float)(.033+.014*Math.Sin(theta+u*2.5));
            if(r<1)continue;
            var b=g.Save();g.TranslateTransform((float)Math.Round(px),(float)Math.Round(py));
            g.RotateTransform(pixel?0:(float)(j*27+u*72));
            using(var border=new Pen(Color.FromArgb(alpha,dark),Math.Max(.95f,r*.15f)))
            using(var bright=new SolidBrush(Color.FromArgb(alpha,255,244,219)))
            using(var color=new SolidBrush(Color.FromArgb(alpha,
                f.Flavor==1?Color.FromArgb(255,144,78):f.Flavor==2?Color.FromArgb(255,70,122):Color.FromArgb(255,202,67)))){
                if(f.Flavor==1){
                    g.FillEllipse(color,-r,-r,2*r,2*r);g.DrawEllipse(border,-r,-r,2*r,2*r);
                    g.FillEllipse(bright,-r*.6f,-r*.56f,.56f*r,.42f*r);
                    using(var green=new SolidBrush(Color.FromArgb(alpha,70,165,125)))g.FillEllipse(green,0,-r*1.42f,r,r*.64f);
                }else if(f.Flavor==2){
                    for(int i=0;i<5;i++){
                        g.FillEllipse(color,-.55f*r,-1.27f*r,r*1.1f,r*1.4f);g.RotateTransform(72);
                    }
                    g.FillEllipse(bright,-.36f*r,-.36f*r,.72f*r,.72f*r);
                }else{
                    using(var moon=new GraphicsPath()){
                        moon.AddBezier(.58f*r,-r,-1.55f*r,-1.5f*r,-1.62f*r,1.66f*r,.94f*r,.78f*r);
                        moon.AddBezier(.94f*r,.78f*r,-.10f*r,.59f*r,-.19f*r,-.5f*r,.58f*r,-r);
                        g.FillPath(color,moon);g.DrawPath(border,moon);
                        g.FillEllipse(bright,.57f*r,-.51f*r,.53f*r,.53f*r);
                    }
                }
            }
            g.Restore(b);
        }
        g.Restore(transform);
    }
    public static void Draw(Graphics g,Art art,FrameState f,int x,int y) {
        int sz=art.Size;
        int x0=x,y0=y;
        if(f.Clip!=0){
            GraphicsState saved=g.Save();
            int cut=(int)Math.Round(Math.Abs(f.Clip)*sz);
            var rect=f.Clip>0?new Rectangle(x+cut,y-1,sz-cut+sz/3,sz+1):new Rectangle(x-sz/3,y-1,sz-cut+sz/3,sz+1);
            g.SetClip(rect,CombineMode.Intersect);
            f.Clip=0;Draw(g,art,f,x,y);g.Restore(saved);return;
        }
        x+=f.Nudge;
        // No stretching on pixel sprites. The Q sprite approaches at a locked foot origin.
        if(f.Pop>.001&&!art.IsPixel){
            int add=(int)Math.Round(sz*f.Pop);
            var saved=g.Save();
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.Half;
            g.DrawImage(art.Get(f.Pose),new Rectangle(x-add/2,y-f.Up-(int)Math.Round(add*23/24.0),sz+add,sz+add),0,0,sz,sz,GraphicsUnit.Pixel);
            g.Restore(saved);
        }else g.DrawImageUnscaled(art.Get(f.Pose),x,y-f.Up);
        if(f.Look&&f.Pose==0)Gaze.Paint(g,x,y-f.Up,sz,art.IsPixel,f.EyeX,f.EyeY);
        if(f.Flavor>0)Flavors(g,x,y,sz,f,art.IsPixel);
        if(f.Cheer<0&&f.Nap<0&&f.Shiver<0&&f.Swirl<0&&f.Pulse<0&&String.IsNullOrEmpty(f.Line))return;
        var state=g.Save();
        g.SmoothingMode=art.IsPixel?SmoothingMode.None:SmoothingMode.AntiAlias;
        if(f.Cheer>=0)for(int j=0;j<3;j++){
            double u=(f.Cheer-.127*j)/.70;
            if(u<=0||u>=1)continue;
            float cx=x+sz*(float)(.155-.11*u+.084*Math.Sin(u*4.6+j*2.02)+.077*j);
            float cy=y+sz*(float)(.188-.302*u);
            float r=sz*(float)((.033+.012*(j==1?1:0))*Math.Min(1,u*6));
            if(r>.7f)Heart(g,cx,cy,r,(float)Math.Min(1,(1-u)*3.1),art.IsPixel,j);
        }
        if(f.Nap>=0)for(int i=0;i<2;i++){
            double u=(f.Nap+i*.48)%1;
            float cx=x+sz*(float)(.836+.119*u),cy=y+sz*(float)(.224-.211*u);
            int a=(int)(255*Math.Sin(Math.PI*u));float w=sz*(float)(.029+u*.023);
            var line=new PointF[]{new PointF(cx,cy),new PointF(cx+w,cy),new PointF(cx,cy+w),new PointF(cx+w,cy+w)};
            using(var rim=new Pen(Color.FromArgb(a,72,29,57),Math.Max(3,w*.48f)))
            using(var inside=new Pen(Color.FromArgb(a,255,222,228),Math.Max(1.5f,w*.25f))){
                rim.LineJoin=LineJoin.Round;inside.LineJoin=LineJoin.Round;
                g.DrawLines(rim,line);g.DrawLines(inside,line);
            }
        }
        Mood(g,art,f,x,y);
        Say(g,art,f,x0,y0);
        g.Restore(state);
    }
}
