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

sealed partial class Companion:Form {
    readonly Duo host;
    readonly Art art;
    Surface surface;
    public Mood Stats {get{return host.Book.State.Get(Pixel);}}
    public Care DrinkType=Care.Peach;
    public bool Drinking{get{return scene==Scene.Serve&&host.Time-start<2370;}}
    public Bitmap Picture(int pose){return art.Get(pose);}
    public bool Pixel {get{return art.IsPixel;}}
    public int Edge {get{return art.Size;}}
    public bool Napping,Roam=true,ShownByUser=true;
    public Point Base;
    bool down,dragging;
    Point atPress,pressBase;
    int travel;
    int lastPose=-1;
    ContextMenuStrip popup;
    public Companion(Duo app,bool pixel,int size){
        host=app; art=new Art(pixel,size);
        Text="梵·醺儿 V7  "+(pixel?"像素版":"Q 版");
        FormBorderStyle=FormBorderStyle.None; ShowInTaskbar=false;
        TopMost=true; StartPosition=FormStartPosition.Manual;
        AutoScaleMode=AutoScaleMode.None; Cursor=Cursors.Hand;
        SetStyle(ControlStyles.Opaque,true);
        SetStyle(ControlStyles.StandardDoubleClick,true);
        Allocate();
        blinkAt=pixel?2580:1170;
        Remember();autoAt=pixel?14900:8600;
    }
    protected override bool ShowWithoutActivation {get{return true;}}
    protected override CreateParams CreateParams {get{
        var p=base.CreateParams;p.ExStyle|=WindowApi.Layered|WindowApi.Tool|WindowApi.NoActivate;return p;
    }}
    protected override void OnPaintBackground(PaintEventArgs e) {}
    protected override void OnPaint(PaintEventArgs e) {}
    public bool BusyMouse {get{return down||dragging||(popup!=null&&popup.Visible);}}
    public bool ActiveMotion {get{return ShownByUser&&(Reciting||Riding||Moving||down||dragging||scene!=Scene.Idle);}}
    public int Foot {get{return Edge-Edge/24;}}
    void Allocate(){
        if(surface!=null)surface.Dispose();
        surface=new Surface(Edge+2*Drawing.Pad(Edge), Edge+Drawing.Head(Edge));
        Size=surface.Image.Size;lastPose=-1;
    }
    Point Origin {get{return new Point(Base.X-Edge/2-Drawing.Pad(Edge),Base.Y-Foot-Drawing.Head(Edge));}}
    public void PositionAt(Point target){
        Base=Bound(target,Screen.FromPoint(target).WorkingArea);
    }
    Point Bound(Point target,Rectangle box){
        int inset=Math.Max(Edge/2,74);int minX=box.Left+inset,maxX=box.Right-inset;
        int minY=box.Top+Foot+Drawing.Head(Edge),maxY=box.Bottom-1;
        int x=minX<=maxX?Math.Max(minX,Math.Min(maxX,target.X)):box.Left+box.Width/2;
        return new Point(x,Math.Min(maxY,Math.Max(minY,target.Y)));
    }
    // Keep automatic hops clear of the other companion, including its destination.
    // A manual drag can still place both companions together.
    internal int SafeStep(int request,Companion other,Rectangle wa){
        int dx=Bound(new Point(Base.X+request,Base.Y),wa).X-Base.X;
        if(other==null||!other.ShownByUser)return dx;
        Point neighbor=other.Base;
        if(Base.Y-Foot>neighbor.Y||neighbor.Y-other.Foot>Base.Y)return dx;
        int gap=Math.Max(Edge/2,74)+Math.Max(other.Edge/2,74);
        int left=Math.Min(neighbor.X,neighbor.X+other.travel);
        int right=Math.Max(neighbor.X,neighbor.X+other.travel);
        if(Base.X<=neighbor.X&&dx>0)return Math.Min(dx,Math.Max(0,left-gap-Base.X));
        if(Base.X>neighbor.X&&dx<0)return Math.Max(dx,Math.Min(0,right+gap-Base.X));
        return dx;
    }
    public void ChangeSize(int sz) {
        StopAction();art.Resize(sz);Allocate();PositionAt(Base);Render(true);
    }
    public void Reveal(){
        ShownByUser=true;PositionAt(Base);Location=Origin;
        if(!Visible)Show();Render(true);
    }
    public void Conceal(){ReleaseRide();ShownByUser=false;StopAction();Hide();}
    PeekSpot site;
    Point holdOffset,strokeFrom;
    bool stroking,headPress,foundPress,pendingPat,hasCursor;
    long strokeAfter,saveDue;
    int lookX,lookY,oldX,oldY,patNumber;
    bool oldLook;
    string[] words;
    public void Speak(Scene action,string[] text,int delay){
        words=text;Play(action,delay);
    }
    bool IsForehead(Point p){
        int y=p.Y-Base.Y+Foot;
        return y>=0&&y<Edge*.335&&Math.Abs(p.X-Base.X)<Edge*.33;
    }
    public void Pat(bool wait){
        FlushPat();host.Forget();Napping=false;
        patNumber=(Pixel?host.Book.TotalP:host.Book.TotalQ)+1;
        pendingPat=true;saveDue=host.Time+SystemInformation.DoubleClickTime;
        strokeAfter=host.Time+950;stroking=false;
        Play(Scene.Pat);
        if(!wait)FlushPat();
    }
    public void FlushPat(){
        if(!pendingPat)return;
        pendingPat=false;
        host.Book.Pat(Pixel,DateTime.Now);
        host.BondEvent(this,Care.Stroke);
    }
    internal void Stroke(Point where,long now){
        if(Stats.Sleeping||!host.Touch||Napping||now<strokeAfter||!IsForehead(where)||
            (scene!=Scene.Idle&&scene!=Scene.Peek&&scene!=Scene.Pat)){
            stroking=false;return;
        }
        if(!stroking){stroking=true;strokeFrom=where;return;}
        if(Math.Abs(where.X-strokeFrom.X)>=.23*Edge){
            lastTap=-9000;Pat(false);
        }
    }
    static int Follow(int current,int target){
        int remain=target-current;
        return Math.Abs(remain)<3?target:current+(int)Math.Round(remain*.46);
    }
    internal FrameState Compose(long now,Point mouse,bool blink){
        long dt=now-start;
        int mx=mouse.X-Base.X,my=mouse.Y-(Base.Y-Foot+Edge*3/8);
        bool close=Math.Abs(mx)<Edge*.70&&Math.Abs(my)<Edge*.80;
        FrameState f;
        if(!dragging&&(int)scene>=(int)Scene.Serve){
            f=Heartplay.Act(Edge,scene,dt,now,Pixel,Stats,DrinkType,host.Eerie);
        }else if(!dragging&&(int)scene>=(int)Scene.Pat){
            f=Playbook.Act(Edge,scene,dt,now,Pixel,close,patNumber,words,host.Eerie);
            if(scene==Scene.Hide)site.Apply(ref f,Edge,dt);
            if(scene==Scene.Hug){
                double u=Playbook.HugPath(dt);
                // Follow briefly inside a small radius, then let go. Never reposition the system mouse.
                int aimX=mx+(int)(.115*Edge),aimY=my-(int)(.05*Edge);
                if(Math.Abs(mx)>Edge*.95||Math.Abs(my)>Edge*.95)hasCursor=false;
                if(hasCursor){
                    int limitedX=Math.Max(-Edge*2/5,Math.Min(Edge*2/5,aimX));
                    int limitedY=Math.Max(-Edge/3,Math.Min(Edge/3,aimY));
                    Point dest=Bound(new Point(Base.X+limitedX,Base.Y+limitedY),Screen.FromPoint(Base).WorkingArea);
                    Companion other=Pixel?host.soft:host.px;
                    int safe=SafeStep(dest.X-Base.X,other,Screen.FromPoint(Base).WorkingArea);
                    holdOffset=new Point(Follow(holdOffset.X,safe),Follow(holdOffset.Y,dest.Y-Base.Y));
                }
                f.Travel=(int)Math.Round(u*holdOffset.X);
                f.Lower=(int)Math.Round(u*holdOffset.Y);
            }
        }else{
            f=Motion.Action(Edge,scene,dt,travel,Napping||napEnds>now,blink,dragging,now,flavor);
            Playbook.Personality(ref f,scene,dt,Pixel,host.Eerie);
        }
        if(!dragging&&!Napping&&scene==Scene.Idle)Heartplay.Idle(ref f,Edge,now,Stats,host.Eerie);
        if(!dragging&&scene==Scene.Pat&&dt>=1550&&dt<2370&&Stats.Love>=25){
            if(!(host.Eerie&&patNumber%10==0)){
                f=Heartplay.Act(Edge,Scene.Bond,Stats.Love>=85?dt+350:dt,now,Pixel,Stats,DrinkType,host.Eerie);
            }
        }
        if(Stats.Sleeping&&!dragging&&scene!=Scene.Serve&&scene!=Scene.Water){
            f=FrameState.Idle();Heartplay.Idle(ref f,Edge,now,Stats,host.Eerie);
        }
        if(host.FollowEyes&&scene==Scene.Idle&&f.Pose==0&&!dragging){
            lookX=Follow(lookX,Playbook.Gaze(mx,Edge,100));lookY=Follow(lookY,Playbook.Gaze(my,Edge,100));
            f.Look=true;f.EyeX=lookX;f.EyeY=lookY;
        }
        Dress(ref f,now,blink);
        Quote(ref f,now);
        if(!host.Lines)f.Line=null;
        return f;
    }
    internal Scene Current {get{return scene;}}
    long pressTime,hoverAt=-1,hoverLimit,autoAt,watchAt,napAt,napEnds;
    long start,blinkAt,lastTap=-9000,lastPaint=-500;
    int flavor,autoRound;
    bool wasResting,holdFired,lastAnimated;
    Scene scene=Scene.Idle;
    void Remember(){
        long now=host.Time;
        autoAt=now+host.Random.Next(9000,16000);
        watchAt=now+(Pixel?47200:32100);
        napAt=now+(Pixel?82500:67600);
        napEnds=0;hoverAt=-1;
    }
    public void StopAction(){
        sayingUntil=0;
        if(scene==Scene.Dash&&travel!=0){
            long t=host.Time-start;
            if(t>=Motion.Length(scene))Base.X+=travel;
            else if(t>=0)Base.X+=Motion.Action(Edge,scene,t,travel,false,false,false,host.Time,flavor).Travel;
        }
        scene=Scene.Idle;travel=0;start=0;Remember();
    }
    public void Rest(){
        ReleaseRide();
        StopAction();Napping=!Napping;lastTap=-9000;host.Forget();Render(true);
    }
    void StartScene(Scene selected,int delay,int delta){
        scene=selected;start=host.Time+delay;travel=delta;
        if(selected==Scene.Hug){holdOffset=Point.Empty;hasCursor=host.Touch;}
        if(selected==Scene.Hide)site=PeekSpot.Select(Base,Edge,Screen.FromPoint(Base).WorkingArea,PeekSpot.Front(),host.Random.Next(2)==0);
        flavor=host.Random.Next(0,4);napEnds=0;hoverAt=-1;
    }
    int PlanDash(){
        if(!Roam)return 0;
        int step=host.Random.Next(Edge/3,Edge*2/3)*(host.Random.Next(2)==0?-1:1);
        var wa=Screen.FromPoint(Base).WorkingArea;
        Companion other=Pixel?host.soft:host.px;
        int dx=SafeStep(step,other,wa);
        if(Math.Abs(dx)<Edge/5){
            int rev=SafeStep(-step,other,wa);
            if(Math.Abs(rev)>Math.Abs(dx))dx=rev;
        }
        return dx;
    }
    public void Play(Scene selected,int delay=0){
        tryUntil=0;if(selected==Scene.Hide||selected==Scene.Dash)ReleaseRide();
        StopAction();Napping=false;
        StartScene(selected,delay,selected==Scene.Dash?PlanDash():0);
        autoAt=start+Motion.Length(scene)+host.Random.Next(9500,15500);
        Render(true);
    }
    internal void Think(long now){
        if(Reciting||Riding||Trying||Napping||Stats.Sleeping||scene!=Scene.Idle||down)return;
        if(hoverAt>=0 && now>=hoverAt){
            hoverAt=-1;
            if(now>=hoverLimit){
                hoverLimit=now+6200;
                Point pos=Cursor.Position;
                StartScene(host.Touch&&!IsForehead(pos)?Scene.Hug:Scene.Peek,0,0);return;
            }
        }
        if(napEnds>now)return;
        if(now>=napAt){
            StartScene(Scene.Pretend,0,0);napAt=now+host.Random.Next(91000,123000);
            autoAt=now+17100;return;
        }
        if(host.Eerie&&now>=watchAt){
            StartScene(Scene.Forget,0,0);watchAt=now+host.Random.Next(92400,132000);
            autoAt=now+17500;return;
        }
        if(now<autoAt)return;
        int n=(autoRound+++(Pixel?1:0))%7;
        Scene s=n==0?Scene.Peek:n==1?Scene.Sip:n==2?Scene.Dash:n==3?Scene.Cuddle:n==4?Scene.Dizzy:n==5?Scene.Dash:Scene.Offer;
        if(Pixel&&n==1)s=Scene.Pretend;
        if(Pixel&&n==3)s=host.Eerie?Scene.Hush:Scene.Peek;
        if(!Pixel&&n==4)s=Scene.Sip;
        if(!host.Eerie&&s==Scene.Offer)s=Scene.Toast;
        s=Heartplay.Auto(Stats,host.Eerie,n,s);
        if(!Roam&&s==Scene.Dash)s=Scene.Peek;
        StartScene(s,0,s==Scene.Dash?PlanDash():0);
        autoAt=now+Motion.Length(s)+host.Random.Next(10500,16600);
    }
    public void Render(bool force){
        if(IsDisposed||surface==null)return;
        long now=host.Time;
        if(pendingPat&&now>saveDue)FlushPat();
        if(!force&&(!Visible||!ShownByUser))return;
        if(down&&!dragging&&!holdFired&&!force){
            if(now-pressTime<690)return;
            foundPress=false;holdFired=true;lastTap=-9000;host.Forget();Play(Scene.Possess);return;
        }
        if(scene!=Scene.Idle && now-start>=Motion.Length(scene)){
            Base.X+=travel;scene=Scene.Idle;travel=0;start=0;
        }
        UpdateRide(now);
        if(!force&&(popup==null||!popup.Visible))Think(now);
        if(now>=blinkAt+165)blinkAt=now+host.Random.Next(2520,4980);
        bool blink=now>=blinkAt&&now<blinkAt+165;
        var pose=Compose(now,Cursor.Position,blink);
        bool animated=Reciting||Riding||Trying||now<noticeUntil||scene!=Scene.Idle||pose.Nap>=0||dragging||pose.Pose>=28;
        if(!force&&!animated&&!lastAnimated&&pose.Pose==lastPose&&oldLook==pose.Look&&oldX==pose.EyeX&&oldY==pose.EyeY)return;
        oldX=pose.EyeX;oldY=pose.EyeY;oldLook=pose.Look;
        if(!force&&(pose.Nap>=0||!Riding&&!Trying&&scene==Scene.Idle&&pose.Pose>=28&&pose.Pose<40)&&now-lastPaint<75)return;
        if(ShownByUser&&(Visible||host.Testing))host.Discover(Pixel,pose.Pose);
        lastAnimated=animated;lastPose=pose.Pose;lastPaint=now;
        using(Graphics g=Graphics.FromImage(surface.Image)){
            g.Clear(Color.Transparent);
            Drawing.Draw(g,art,pose,Drawing.Pad(Edge),Drawing.Head(Edge));
        }
        Point loc=Origin;loc.X+=pose.Travel;loc.Y+=pose.Lower;
        surface.Blit(Handle,loc);
    }
    protected override void OnMouseEnter(EventArgs e){
        base.OnMouseEnter(e);
        if(!down&&host.Time>=hoverLimit&&scene==Scene.Idle&&!Napping&&napEnds<=host.Time)hoverAt=host.Time+960;
    }
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hoverAt=-1;stroking=false;}
    protected override void OnMouseDown(MouseEventArgs e){
        base.OnMouseDown(e);
        if(e.Button!=MouseButtons.Left)return;
        down=true;dragging=false;holdFired=false;pressTime=host.Time;Capture=true;
        atPress=Cursor.Position;foundPress=scene==Scene.Hide&&host.Time-start>=1600&&host.Time-start<10600;
        headPress=IsForehead(atPress)&&!Napping;
        StopAction();pressBase=Base;
    }
    protected override void OnMouseMove(MouseEventArgs e){
        base.OnMouseMove(e);if(!down){Stroke(Cursor.Position,host.Time);return;}
        Point mouse=Cursor.Position;int x=mouse.X-atPress.X,y=mouse.Y-atPress.Y;
        if(!dragging&&Math.Abs(x)+Math.Abs(y)<6)return;
        ReleaseRide();dragging=true;lastTap=-9000;
        Base=new Point(pressBase.X+x,pressBase.Y+y);Render(true);
    }
    protected override void OnMouseCaptureChanged(EventArgs e){
        base.OnMouseCaptureChanged(e);
        if(down&&!Capture){down=false;dragging=false;PositionAt(Base);Render(true);}
    }
    protected override void OnMouseUp(MouseEventArgs e){
        base.OnMouseUp(e);
        if(e.Button==MouseButtons.Right){ShowMenu();return;}
        if(e.Button!=MouseButtons.Left||!down)return;
        bool moving=dragging;down=false;dragging=false;Capture=false;
        if(moving){
            Base=Bound(Base,Screen.FromPoint(Cursor.Position).WorkingArea);host.Forget();
            if(Napping){StopAction();Render(true);}else Play(Scene.Tug);
            return;
        }
        if(holdFired)return;
        if(host.Time-pressTime>=690){lastTap=-9000;host.Forget();Play(Scene.Possess);return;}
        if(foundPress){foundPress=false;Found();return;}
        Tap(headPress);
    }
    internal void Found(){
        host.Book.Find(Pixel,DateTime.Now);host.BondEvent(this,Care.Play);lastTap=-9000;host.Forget();Play(Scene.Found);
    }
    internal void Tap(bool head=false){
        if(Stats.Sleeping){Play(Scene.Sway);return;}
        if(host.Time-lastTap<=SystemInformation.DoubleClickTime){pendingPat=false;Napping=wasResting;Rest();}
        else{FlushPat();wasResting=Napping;lastTap=host.Time;if(head)Pat(true);else host.React(this,host.Time);}
    }
    public void ShowMenu(){
        if(popup!=null)popup.Dispose();
        popup=host.MenuFor(this);
        popup.Show(Cursor.Position);
    }
    protected override void OnFormClosing(FormClosingEventArgs e){
        if(!host.Exiting && e.CloseReason==CloseReason.UserClosing) {e.Cancel=true;host.ToggleOne(this);return;}
        base.OnFormClosing(e);
    }
    protected override void Dispose(bool disposing){
        if(disposing){
            if(surface!=null){surface.Dispose();surface=null;}
            if(art!=null)art.Dispose();
            if(popup!=null)popup.Dispose();
        }
        base.Dispose(disposing);
    }
}
