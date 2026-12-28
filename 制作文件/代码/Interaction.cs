using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;

static class Playbook {
    public static int Duration(Scene scene) {
        switch(scene){
        case Scene.Pat:return 2630;
        case Scene.Hug:return 3320;
        case Scene.Pretend:return 8520;
        case Scene.Hide:return 11900;
        case Scene.Found:return 2480;
        case Scene.Welcome:return 4450;
        case Scene.Pout:return 3270;
        case Scene.Ghost:case Scene.Goddess:return 13200;
        case Scene.Memory:return 4940;
        case Scene.Heart:return 4890;
        }
        return 0;
    }
    static double Wave(long t,int period){return Math.Sin(2*Math.PI*t/period);}
    public static void Run(ref FrameState f,int edge,long t,int ms,int distance){
        double u=Motion.Unit((double)t/ms);
        int step=(int)(u*12);
        f.Pose=(new int[]{25,26,27,26})[step%4];
        f.Up=(int)Math.Round(edge*.044*Motion.Arc((u*6)%1));
        f.Travel=(int)Math.Round(distance*Motion.Ease(u));
    }
    public static FrameState Act(int edge,Scene s,long t,long now,bool px,bool near,int n,string[] words,bool eerie){
        var f=FrameState.Idle();
        if(t<0||t>=Duration(s))return f;
        bool big=n>0&&n%100==0;
        switch(s){
        case Scene.Pat:
            if(t<185)f.Pose=22;
            else if(t<635)f.Pose=23;
            else if(t<850)f.Pose=16;
            else if(t<1470){
                f.Pose=24;f.Up=(int)Math.Round(edge*.102*Motion.Arc((t-850)/620.0));
            }else if(t<1660)f.Pose=23;
            else if(t<2390)f.Pose=px?12:5;
            else f.Pose=1;
            if(t>600&&t<2100)f.Cheer=(t-600)/1500.0;
            if(t>300&&t<2360){
                f.Line=px?(n>0?"第"+n+"次。":"存档成功。"):(n<=1?"这里也摸摸！":n%3==0?"要一直摸哦。":"再来一下嘛！");
                if(t>=1510&&px){f.Line="我记着呢。";f.Dark=eerie;}
            }
            if(n>0&&n%10==0&&t>=1500&&eerie){
                f.Pose=t<1830?10:11;f.Dark=true;
                f.Line=big?"我们约好了。":"不许摸别人。";
                if(t>1840)f.Pulse=(t-1840)/840.0;
            }
            break;
        case Scene.Hug:
            if(t<190)f.Pose=4;
            else if(t<480)f.Pose=16;
            else if(t<935)f.Pose=17;
            else if(t<2510)f.Pose=18;
            else if(t<2750)f.Pose=17;
            else if(t<2990)f.Pose=16;
            else f.Pose=1;
            if(t>470&&t<1130)f.Up=(int)Math.Round(edge*.103*Motion.Arc((t-470)/660.0));
            if(t>950&&t<2470){
                f.Cheer=(t-950)/1520.0;
                f.Nudge=(int)Math.Round(edge*.019*Wave(t-950,760));
                f.Line=px?"光标归我了。":"抓住你啦！";f.Dark=px&&eerie;
            }
            break;
        case Scene.Pretend:
            if(t<320)f.Pose=3;
            else if(t<1110){f.Pose=19;f.Line=px?"进入休眠。":"困了……";}
            else if(t<7570){
                bool shut=near||t<1880||t>7070||(t>=3800&&t<4340);
                f.Pose=shut?20:21;
                if(shut)f.Nap=(now%2800)/2800.0;
                else if(t>2550&&t<6600){f.Line=px?"我没关机。":"走了嘛？";f.Dark=px&&eerie;}
                f.Up=(int)Math.Round(edge*.0045*(1+Wave(t,2100)));
            }else if(t<8210)f.Pose=19;else f.Pose=1;
            break;
        case Scene.Hide:
            if(t<740){f.Pose=4;f.Line=px?"数到三。":"来找我呀。";}
            else if(t<1780)Run(ref f,edge,t-740,1040,0);
            else if(t<10600)f.Pose=(t%2650<195)||near?1:4;
            else if(t<11640)Run(ref f,edge,t-10600,1040,0);
            else f.Pose=8;
            break;
        case Scene.Found:
            f.Pose=t<150?4:t<490?16:t<1090?24:t<2070?(px?12:5):1;
            if(t>490&&t<1090)f.Up=(int)Math.Round(edge*.12*Motion.Arc((t-490)/600.0));
            if(t>360&&t<2000){f.Cheer=(t-360)/1640.0;f.Line=px?"这次算你赢。":"被你找到啦！";}
            break;
        case Scene.Welcome:case Scene.Memory:
            if(t<80)break;
            f.Pose=t<480?4:t<1980?(px?10:22):t<2260?1:t<3910?(px?11:5):1;
            if(t>=480&&t<3910){
                f.Line=words!=null?words[t<2110?0:1]:(px?"还认得我吗？":"欢迎回来！");
                f.Dark=px&&eerie;
                if(px&&t>2220)f.Pulse=(t-2220)%1000/1000.0;
                if(!px&&t>2200)f.Cheer=(t-2200)/1690.0;
            }
            break;
        case Scene.Pout:
            f.Pose=t<570?4:t<1780?(px?10:8):t<2980?(px?11:15):1;
            if(t>=570&&t<2980){
                if(px){f.Dark=eerie;f.Line=t<1780?"她又多一次。":"我没在数。";}
                else f.Line=t<1780?"又是她！":"轮到我了嘛。";
            }
            break;
        case Scene.Heart:
            if(t<900){f.Pose=22;f.Line=px?"你又碰到我了。":"你喜欢我吗？";}
            else if(t<1810){f.Pose=10;f.Line="……";f.Dark=true;}
            else if(t<3770){f.Pose=px?12:13;f.Dark=true;f.Line=px?"那就别删存档。":"不许说不喜欢。";f.Pulse=(t-1810)%1000/1000.0;}
            else{f.Pose=18;f.Cheer=(t-3770)/1120.0;}
            break;
        case Scene.Goddess:
            if(t<1700){f.Pose=2;f.Line="我才是女神！";f.Cheer=t/1700.0;}
            else if(t<3380)f.Pose=6;
            else if(t<4890){f.Pose=8;f.Line="你怎么知道？";}
            else if(t<6800)f.Pose=4;
            else if(t<8430){f.Pose=22;f.Line="你到底是谁？";}
            else if(t<10620)f.Pose=10;
            else if(t<12380){f.Pose=15;f.Line="那……我呢？";}
            else f.Pose=11;
            break;
        case Scene.Ghost:
            if(t<1700)f.Pose=20;
            else if(t<3340){f.Pose=21;f.Line="你喝过这杯了。";}
            else if(t<4940)f.Pose=19;
            else if(t<6750){f.Pose=12;f.Dark=true;f.Line="上次也是这句。";}
            else if(t<8410)f.Pose=10;
            else if(t<10580){f.Pose=11;f.Line="我是旧存档。";f.Dark=true;f.Pulse=(t-8410)%1000/1000.0;}
            else if(t<12260)f.Pose=14;
            else{f.Pose=13;f.Dark=true;f.Line="读档成功。";}
            break;
        }
        return f;
    }
    // The pixel companion remembers the screen. The other believes she's really here.
    public static void Personality(ref FrameState f,Scene scene,long t,bool px,bool eerie){
        if(!px||String.IsNullOrEmpty(f.Line))return;
        switch(scene){
        case Scene.Peek:f.Line="坐标对上了。";break;
        case Scene.Sip:f.Line=f.Pose==6?"恢复一点。":"画面有重影。";break;
        case Scene.Dizzy:f.Line="像素在晃。";break;
        case Scene.Tug:f.Line="刷新位置。";break;
        case Scene.Toast:f.Line="碰杯成功。";break;
        case Scene.Cuddle:f.Line="靠近一点点。";break;
        case Scene.Dash:f.Line="我追上了。";break;
        case Scene.Offer:f.Line=t<1100?"上一周目。":"你喝过这杯了。";break;
        case Scene.Forget:f.Line=t<1570?"还在吗？":t<2800?"……":t<4670?"窗口还在。":"你没删掉我。";break;
        case Scene.Possess:f.Line=t<1220?"又见面了。":t<2490?"想起我了吗？":t<3550?"……":t<5080?"我是旧存档。":t<6680?"别让她知道。":"喝完就会记得。";break;
        case Scene.Jealous:f.Line=t<3250?"她加了两次。":t<5550?"……":t<6810?"记录都在。":t<8270?"嘘，轮到我。":"这次选我吧。";break;
        }
        if(!eerie&&scene==Scene.Peek)f.Dark=false;
    }
    public static double HidePath(long t){
        if(t<740)return 0;
        if(t<1780)return Motion.Ease((t-740)/1040.0);
        if(t<10600)return 1;
        return 1-Motion.Ease((t-10600)/1040.0);
    }
    public static double HugPath(long t){
        return Motion.Ease((t-180)/730.0)*(1-Motion.Ease((t-2480)/580.0));
    }
    public static int Gaze(int distance,int size,int extent){
        return (int)Math.Round(extent*Math.Tanh(distance/(size*.90)));
    }
}

// Only geometry of the foreground frame is used. No window content, title or input is captured.
struct PeekSpot {
    [StructLayout(LayoutKind.Sequential)] struct Box {public int l,t,r,b;}
    [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr hwnd,out Box rect);
    public static Rectangle Front(){
        Box c;IntPtr h=GetForegroundWindow();
        if(h==IntPtr.Zero||Control.FromHandle(h)!=null||!GetWindowRect(h,out c))return Rectangle.Empty;
        return Rectangle.FromLTRB(c.l,c.t,c.r,c.b);
    }
    public int dx,dy;
    public bool Right,Window;
    public static PeekSpot Select(Point here,int edge,Rectangle work,Rectangle front,bool high){
        var spot=new PeekSpot();
        bool left=front.Left-work.Left>=edge*.64&&front.Left<work.Right-edge;
        bool right=work.Right-front.Right>=edge*.64&&front.Right>work.Left+edge;
        int inset=(int)Math.Round(edge*.095);
        int dest,top=Math.Max(work.Top,front.Top),bottom=Math.Min(work.Bottom,front.Bottom);
        if(front.Width>edge&&bottom-top>edge*1.12&&(left||right)){
            bool r=right&&(!left||Math.Abs(here.X-front.Right)<Math.Abs(here.X-front.Left));
            spot.Window=true;spot.Right=r;
            dest=r?front.Right-inset:front.Left+inset;
        }else{
            top=work.Top;bottom=work.Bottom;
            spot.Right=here.X<work.Left+work.Width/2;
            dest=spot.Right?work.Left-inset:work.Right+inset;
        }
        int baseline=top+edge+(int)Math.Round((high?.18:.68)*Math.Max(0,bottom-top-edge-8));
        spot.dx=dest-here.X;spot.dy=baseline-here.Y;return spot;
    }
    public void Apply(ref FrameState f,int edge,long t){
        double u=Playbook.HidePath(t);
        f.Travel=(int)Math.Round(dx*u);
        f.Lower=(int)Math.Round(dy*u);
        if(t>1780&&t<10600){
            f.Lower+=(int)Math.Round(.027*edge*Math.Sin((t-1780)*.005));
            f.Nudge+=(Right?1:-1)*(int)Math.Round(.053*edge*Math.Sin((t-1780)*.0034));
        }
        f.Clip=(Right?1:-1)*Motion.Ease((u-.79)/.21)*(.5+.095);
    }
}

// Gaze only changes the two eye apertures in the stationary front cel.
static class Gaze {
    public static void Paint(Graphics g,int x,int y,int size,bool px,int gx,int gy){
        var save=g.Save();g.TranslateTransform(x,y);
        if(px){
            g.SmoothingMode=SmoothingMode.None;
            int k=size/96;
            for(int i=0;i<2;i++){
                int left=(i==0?36:53)*k,top=(i==0?36:35)*k;
                var part=g.Save();g.SetClip(new Rectangle(left,top,9*k,5*k),CombineMode.Intersect);
                using(var b=new SolidBrush(Color.FromArgb(255,231,220)))g.FillRectangle(b,left,top,9*k,5*k);
                int u=left+(i==0?5:3)*k+(int)Math.Round(1.17*k*gx/100.0);
                int v=top+2*k+(int)Math.Round(.38*k*gy/100.0);
                using(var b=new SolidBrush(i==0?Color.FromArgb(62,8,42):Color.FromArgb(204,0,58))){
                    g.FillRectangle(b,u-3*k,top,7*k,5*k);
                }
                if(i==0){g.FillRectangle(Brushes.Ivory,u-2*k,v,k*5,k);g.FillRectangle(Brushes.Ivory,u,v-2*k,k,k*5);}
                else{
                    g.FillRectangle(Brushes.Ivory,u-2*k,v-k,5*k,2*k);
                    g.FillRectangle(Brushes.Ivory,u-k,v+k,3*k,k);
                    g.FillRectangle(Brushes.Ivory,u,v+2*k,k,k);
                    g.FillRectangle(Brushes.Ivory,u-2*k,v-2*k,2*k,k);
                    g.FillRectangle(Brushes.Ivory,u+k,v-2*k,2*k,k);
                }
                g.Restore(part);
            }
        }else{
            g.ScaleTransform(size/672f,size/672f);g.SmoothingMode=SmoothingMode.AntiAlias;
            for(int i=0;i<2;i++){
                using(var mask=new GraphicsPath()){
                    if(i==0){
                        mask.AddBezier(249,248,263,232,295,227,311,242);
                        mask.AddBezier(311,242,315,248,313,259,311,263);
                        mask.AddBezier(311,263,288,263,270,264,259,266);
                        mask.AddBezier(259,266,253,264,250,258,249,248);
                    }else{
                        mask.AddBezier(369,237,381,222,413,217,431,232);
                        mask.AddBezier(431,232,429,245,424,252,417,254);
                        mask.AddBezier(417,254,405,255,385,256,374,258);
                        mask.AddBezier(374,258,370,252,368,243,369,237);
                    }
                    mask.CloseFigure();
                    var state=g.Save();g.SetClip(mask,CombineMode.Intersect);
                    int off=i==0?7:0;
                    float cx=(i==0?289:392)+gx*.095f,cy=242+off+gy*.047f;
                    using(var light=new LinearGradientBrush(new Rectangle(245,218+off,194,42),Color.FromArgb(183,119,147),Color.FromArgb(255,248,240),90f))
                    using(var iris=new LinearGradientBrush(new RectangleF(cx-26,cy-26,52,52),Color.FromArgb(55,8,39),i==0?Color.FromArgb(188,8,64):Color.FromArgb(255,10,75),90f))
                    using(var edge=new Pen(Color.FromArgb(46,6,30),3.2f)){
                        g.FillPath(light,mask);g.FillEllipse(iris,cx-22,cy-25,44,50);g.DrawEllipse(edge,cx-22,cy-25,44,50);
                        if(i==0){
                            using(var plus=new Pen(Color.Ivory,4.8f)){plus.StartCap=plus.EndCap=LineCap.Round;g.DrawLine(plus,cx-8,cy,cx+8,cy);g.DrawLine(plus,cx,cy-8,cx,cy+8);}
                        }else{
                            using(var hp=new GraphicsPath()){
                                hp.AddBezier(cx,cy+10,cx-22,cy-6,cx-6,cy-12,cx,cy-4);
                                hp.AddBezier(cx,cy-4,cx+6,cy-12,cx+22,cy-6,cx,cy+10);
                                g.FillPath(Brushes.Ivory,hp);
                            }
                        }
                        g.FillEllipse(Brushes.White,cx-13,cy-9,4,4);
                    }
                    g.Restore(state);
                }
            }
        }
        g.Restore(save);
    }
}