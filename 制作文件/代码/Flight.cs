using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Runtime.InteropServices;

sealed class Album {
    public static readonly string[] Names={"站立","眯眼","干杯","坐下","偷瞄","贴贴","偷喝","醉晕","吃醋","追你","垂眸","锁定","保密","失控","递杯","委屈","蓄力","张手","抱光标","哈欠","装睡","偷睁眼","抬头","摸头","雀跃","迈左步","换步","迈右步","接杯","畅饮","亮空杯","打晃","晕坐","醉倒","情书","比心","心碎","闹别扭","心锁","钥匙","薄荷-晚安","薄荷-脸红","薄荷-坐窗","薄荷-快跑","薄荷-抿酒","薄荷-暗恋","绯红-誓言","绯红-捧脸","绯红-坐窗","绯红-奔赴","绯红-交杯","绯红-独占","薄荷-惊讶","薄荷-泪光","薄荷-心锁","绯红-惊讶","绯红-泪光","绯红-心锁"};
    public static readonly string[] Looks={"酒馆制服","薄荷晚安","绯红誓约"};
    public const int Count=58;
    public readonly int[] Style={0,0};
    public readonly long[] Seen={1,1};
    public Novel Plot=new Novel();
    public bool Voice=true;
    public string Pack(){return String.Join(",",new string[]{Style[0].ToString(),Style[1].ToString(),Seen[0].ToString(),Seen[1].ToString(),Voice?"1":"0",Plot.Pack()});}
    public static Album Read(string data,int version){
        var a=new Album();string[] bits=data.Split(',');
        if(bits.Length!=(version==5?4:6))throw new FormatException();
        for(int i=0;i<2;i++){
            if(!Int32.TryParse(bits[i],out a.Style[i])||a.Style[i]<0||a.Style[i]>2||
               !Int64.TryParse(bits[i+2],out a.Seen[i])||a.Seen[i]<0||a.Seen[i]>=(1L<<(version==5?52:Count)))throw new FormatException();
        }
        if(version>=6){a.Voice=bits[4]=="1";a.Plot=Novel.Read(bits[5]);}
        return a;
    }
    public bool Has(bool px,int id){return (Seen[px?1:0]&(1L<<id))!=0;}
    public int Total(bool px){int n=0;for(int i=0;i<Count;i++)if(Has(px,i))n++;return n;}
    public static int Costume(int look,int pose){
        if(look==0||pose>=40)return pose;
        int first=look==1?40:46;
        int extra=look==1?52:55;
        if(pose==22)return extra;
        if(pose==15||pose==36)return extra+1;
        if(pose==38||pose==39)return extra+2;
        switch(pose){
            case 1:case 5:case 17:case 18:case 23:case 24:case 30:case 34:case 35:return first+1;
            case 3:case 19:case 20:case 21:case 32:case 33:return first+2;
            case 9:case 25:case 26:case 27:return first+3;
            case 2:case 6:case 14:case 28:case 29:return first+4;
            case 8:case 10:case 11:case 12:case 13:case 15:case 36:case 37:case 38:case 39:return first+5;
            default:return first;
        }
    }
}
static class BorderRide {
    [StructLayout(LayoutKind.Sequential)]struct R {public int L,T,X,Y;}
    [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]static extern IntPtr GetShellWindow();
    [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")]static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
    [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr h,out R r);
    [DllImport("dwmapi.dll")]static extern int DwmGetWindowAttribute(IntPtr h,int flag,out R r,int bytes);
    [DllImport("dwmapi.dll",EntryPoint="DwmGetWindowAttribute")]static extern int Cloak(IntPtr h,int flag,out int cloaked,int bytes);
    static readonly uint self=(uint)System.Diagnostics.Process.GetCurrentProcess().Id;
    public static IntPtr Active(){return GetForegroundWindow();}
    public static bool RectOf(IntPtr h,out Rectangle rect,out uint id){
        rect=Rectangle.Empty;id=0;
        if(h==IntPtr.Zero||h==GetShellWindow()||!IsWindowVisible(h)||IsIconic(h))return false;
        if(GetWindowThreadProcessId(h,out id)==0||id==self)return false;
        R r;int hidden;
        if(Cloak(h,14,out hidden,4)==0&&hidden!=0)return false;
        if(DwmGetWindowAttribute(h,9,out r,16)!=0&&!GetWindowRect(h,out r))return false;
        rect=Rectangle.FromLTRB(r.L,r.T,r.X,r.Y);
        return rect.Width>=224&&rect.Height>=160;
    }
    public static Point Seat(Rectangle window,Rectangle space,int size,int head,int foot,bool px){
        Rectangle region=Rectangle.Intersect(window,space);
        int m=Math.Max(74,size/2)+8;
        int x=region.Width>2*m?(px?region.Right-m:region.Left+m):region.Left+region.Width/2;
        int lift=Math.Max(6,(int)(size*.18));
        int top=window.Top+lift;
        int y=top>=space.Top+foot+head?top:Math.Min(space.Bottom-4,window.Bottom-5);
        return new Point(x,y);
    }
    public static Point Approach(Point start,Point goal,double speed){
        double dx=goal.X-start.X,dy=goal.Y-start.Y,dist=Math.Sqrt(dx*dx+dy*dy);
        if(dist<speed||dist<1)return goal;
        return new Point(start.X+(int)Math.Round(dx*speed/dist),start.Y+(int)Math.Round(dy*speed/dist));
    }
}
sealed partial class Companion {
    public int Outfit{get{return host.Book.Extras.Style[Pixel?1:0];}}
    public int Worn(int id){return Album.Costume(Outfit,id);}
    int showId;
    long tryUntil,rideTick,nextPoll,noticeUntil;
    string notice;
    IntPtr anchor,previous;
    uint anchorPid;
    public bool Chasing{get;private set;}
    public bool Moving{get;private set;}
    public bool Waiting{get;private set;}
    public bool Sitting{get{return anchor!=IntPtr.Zero;}}
    public bool Riding{get{return Waiting||Chasing||Sitting;}}
    bool Trying{get{return host.Time<tryUntil;}}
    public void ShowPose(int pose){
        if(!ShownByUser)Reveal();
        StopAction();Napping=false;showId=pose;tryUntil=host.Time+1990;Render(true);
    }
    public void Wear(int look){
        host.Book.Extras.Style[Pixel?1:0]=look;host.Book.Save();
        host.ChangeCard();ShowPose(Worn(0));
    }
    public void ReleaseRide(){
        Waiting=Chasing=Moving=false;anchor=IntPtr.Zero;tryUntil=noticeUntil=0;rideTick=0;nextPoll=0;
    }
    public void Ride(int style){
        ReleaseRide();StopAction();Napping=false;
        if(style==1){
            previous=BorderRide.Active();Waiting=true;notice="点一下想坐的窗口";
        }else if(style==2){
            Chasing=true;notice=Pixel?"像素也能跨屏。":"慢点，等等我！";
        }else notice="好啦，停这里。";
        noticeUntil=host.Time+(style==1?11000:1850);Render(true);
    }
    public Point Goal(Point mouse,Rectangle area){
        int safe=Math.Max(Edge/2,74)+30;
        int x=mouse.X+(Pixel?safe:-safe);
        if(x<area.Left+safe-30)x=mouse.X+safe;
        if(x>area.Right-safe+30)x=mouse.X-safe;
        int y=mouse.Y+Edge*2/3;
        Companion peer=Pixel?host.soft:host.px;
        if(peer!=null&&peer.ShownByUser&&peer.Chasing){
            int pad=Math.Max(74,peer.Edge/2)+safe;
            if(mouse.X<area.Left+pad||mouse.X>area.Right-pad){
                int side=mouse.X<area.Left+pad?1:-1;
                x=mouse.X+side*(safe+(Pixel?pad:0));
            }
        }
        return Bound(new Point(x,y),area);
    }
    internal void UpdateRide(long now){
        if(!Riding||Reciting||BusyMouse||Trying||Stats.Sleeping||scene!=Scene.Idle){rideTick=now;Moving=false;return;}
        if(Chasing){
            var m=Cursor.Position;
            var wa=Screen.FromPoint(m).WorkingArea;
            var to=Goal(m,wa);
            double elapsed=Math.Min(80,Math.Max(12,now-rideTick));rideTick=now;
            if(Math.Abs(Base.X-to.X)+Math.Abs(Base.Y-to.Y)<10){Moving=false;return;}
            Point next=BorderRide.Approach(Base,to,elapsed*(Pixel?1.16:1.38));
            // Keep a visible route even across non-contiguous, stacked and negative-coordinate displays.
            if(!Screen.FromPoint(next).Bounds.Contains(next))next=Bound(next,wa);
            Base=next;Moving=next!=to;
        }else if(now>=nextPoll){
            nextPoll=now+30;
            Rectangle rect;uint id;
            if(Waiting){
                if(now>noticeUntil){Ride(0);return;}
                IntPtr front=BorderRide.Active();
                if(front==previous&&Control.MouseButtons!=MouseButtons.Left)return;
                if(!BorderRide.RectOf(front,out rect,out id))return;
                anchor=front;anchorPid=id;Waiting=false;noticeUntil=now+1600;notice="陪你看一会儿。";
            }
            if(!BorderRide.RectOf(anchor,out rect,out id)||id!=anchorPid){
                ReleaseRide();PositionAt(Base);return;
            }
            var area=Screen.FromRectangle(rect).WorkingArea;
            if(!area.IntersectsWith(rect)){ReleaseRide();PositionAt(Base);return;}
            Base=Bound(BorderRide.Seat(rect,area,Edge,Drawing.Head(Edge),Foot,Pixel),area);
        }
    }
    internal void Dress(ref FrameState f,long now,bool blink){
        if(Trying&&!dragging){
            f=FrameState.Idle();f.Pose=showId;f.Cheer=1-(tryUntil-now)/1990.0;return;
        }
        if(!dragging&&!Stats.Sleeping&&scene==Scene.Idle){
            if(Sitting){f=FrameState.Idle();f.Pose=3;}
            if(Chasing&&Moving){
                f=FrameState.Idle();f.Pose=25+(int)(now/93%3);
                f.Up=(int)Math.Round(Edge*.054*Motion.Arc((now%218)/218.0));
            }
            if(now<noticeUntil)f.Line=notice;
            if(Outfit>0&&f.Pose==1&&blink)f.Pose=0;
        }
        // Keep the original key, lock and letters intact during both prop-driven plays.
        if(scene!=Scene.Cupid&&scene!=Scene.Locket&&scene!=Scene.Goddess&&scene!=Scene.Ghost){
            f.Pose=Worn(f.Pose);
            if(f.Pose>=40){
                f.Look=false;
                if(scene==Scene.Idle&&!Sitting&&!Moving&&!dragging)f.Up+=(int)Math.Round(Edge*.006*(1+Math.Sin(now/460.0)));
            }
        }
    }
}
