using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Collections.Generic;

sealed class Tavern:Form {
    // The preview is rendered by this same window, including live meters and hit boxes.
    readonly Duo host;
    public bool Selected;
    public const int W=432,H=576;
    int hover=-1,press=-1,focus=-1;
    bool moving;
    Point grab;
    float scale=1;
    string feedback="";
    long until;
    static readonly Rectangle[] hit={
        new Rectangle(18,72,193,91),new Rectangle(221,72,193,91),
        new Rectangle(18,348,126,98),new Rectangle(153,348,126,98),new Rectangle(288,348,126,98),
        new Rectangle(18,456,126,40),new Rectangle(153,456,126,40),new Rectangle(288,456,126,40),
        new Rectangle(18,511,396,46),new Rectangle(383,10,36,36)
    };
    static readonly Color ink=Hex("401D36"), plum=Hex("39162E"), paper=Hex("FFF6ED"), muted=Hex("795469"),main=Hex("C72561");
    static readonly Color[] shades={Hex("E37F32"),Hex("EE457B"),Hex("8862CA"),Hex("AA1948")};
    static readonly string[] captions={"醉酒度","亲密度","嫉妒值","病娇度"};
    static readonly string[] tool={"切换到 Q 版","切换到像素版","亲密 +9   ·   醉酒 +18   ·   病娇 +2","亲密 +7   ·   醉酒 +32   ·   病娇 +6","亲密 +5   ·   醉酒 +48   ·   病娇 +11","醉酒 −45   ·   亲密 +2","嫉妒 −38   ·   病娇 −25   ·   亲密 +5","两只一起碰杯，降低嫉妒和病娇，不加醉酒度","双人小剧场，任意一只的病娇度达到 75 后解锁","关闭面板，桌宠继续陪你"};
    public Tavern(Duo duo){
        host=duo;DoubleBuffered=true;Text="醺儿的小酒馆  /  V7";KeyPreview=true;
        ShowInTaskbar=false;FormBorderStyle=FormBorderStyle.None;TopMost=true;
        StartPosition=FormStartPosition.Manual;AutoScaleMode=AutoScaleMode.None;ClientSize=new Size(W,H);
        BackColor=paper;
    }
    static Color Hex(string s){return Color.FromArgb(255,Color.FromArgb(Convert.ToInt32(s,16)));}
    static SolidBrush B(Color c){return new SolidBrush(c);}
    static GraphicsPath Round(float x,float y,float w,float h,float r){
        var z=new GraphicsPath();float d=Math.Min(2*r,Math.Min(w,h));
        z.AddArc(x,y,d,d,180,90);z.AddArc(x+w-d,y,d,d,270,90);z.AddArc(x+w-d,y+h-d,d,d,0,90);z.AddArc(x,y+h-d,d,d,90,90);z.CloseFigure();return z;
    }
    static void Box(Graphics g,Color c,float x,float y,float w,float h,float r,Color rim,float weight){
        if(w<=0||h<=0)return;
        using(var path=Round(x,y,w,h,r))
        using(var b=B(c)){
            g.FillPath(b,path);
            if(weight>0)using(var pen=new Pen(rim,weight)){g.DrawPath(pen,path);}
        }
    }
    static void Dot(Graphics g,Color c,float x,float y,float r){
        using(var b=B(c))g.FillEllipse(b,x-r,y-r,2*r,2*r);
    }
    static void TextAt(Graphics g,string s,float x,float y,float w,float h,float em,Color c,bool bold,int align){
        using(var f=new Font("Microsoft YaHei UI",em,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
        using(var b=B(c))
        using(var fmt=new StringFormat{Alignment=(StringAlignment)align,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap,Trimming=StringTrimming.EllipsisCharacter})
            g.DrawString(s,f,b,new RectangleF(x,y,w,h),fmt);
    }
    static void Heart(Graphics g,float x,float y,float k,Color c){
        using(var b=B(c))using(var p=new GraphicsPath()){
            p.AddBezier(x,y+k,x-2*k,y-.44f*k,x-.65f*k,y-1.42f*k,x,y-.48f*k);
            p.AddBezier(x,y-.48f*k,x+.65f*k,y-1.42f*k,x+2*k,y-.44f*k,x,y+k);
            g.FillPath(b,p);
        }
    }
    static void Glass(Graphics g,float x,float y,int kind,float factor){
        var state=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(factor,factor);
        Color edge=kind==3?Hex("FFDAA0"):ink;
        Color drink=kind==0?Hex("FF955C"):kind==1?Hex("FF4178"):kind==2?Hex("8B52B8"):Hex("FB759E");
        using(var p=new Pen(edge,2.4f))using(var line=new Pen(Color.FromArgb(222,255,254,240),2.2f))
        using(var glass=new GraphicsPath()){
            p.StartCap=p.EndCap=LineCap.Round;p.LineJoin=LineJoin.Round;
            if(kind==0){
                glass.AddPolygon(new PointF[]{new PointF(-15,-11),new PointF(15,-11),new PointF(12,16),new PointF(-12,16)});
            }else if(kind==1||kind==3){
                glass.AddLine(-13,-16,13,-16);glass.AddBezier(13,-16,17,10,-17,10,-13,-16);
                g.DrawLine(p,0,3,0,15);g.DrawLine(p,-8,16,8,16);
            }else{
                glass.AddPolygon(new PointF[]{new PointF(-19,-12),new PointF(19,-12),new PointF(0,5)});
                g.DrawLine(p,0,5,0,16);g.DrawLine(p,-8,16,8,16);
            }
            g.FillPath(Brushes.FloralWhite,glass);
            var saved=g.Save();g.SetClip(glass,CombineMode.Intersect);
            using(var b=B(drink))g.FillRectangle(b,-20,-7,40,25);
            g.DrawLine(line,-9,-5,-8,1);g.Restore(saved);
            g.DrawPath(p,glass);
            if(kind==0){Dot(g,edge,10,-13,7);Dot(g,Hex("FF7960"),10,-13,5);g.DrawLine(p,11,-18,15,-22);}
            if(kind==1)Heart(g,14,-15,6,main);
            if(kind==2){Dot(g,Hex("FFB833"),11,-18,5.7f);Dot(g,Hex("F5EBFF"),14,-20,5);}
        }
        g.Restore(state);
    }
    bool Bright(int id){return hover==id||focus==id;}
    void Portrait(Graphics g,int k){
        Rectangle r=hit[k];bool pixel=k==1,active=Selected==pixel;
        Companion pet=pixel?host.px:host.soft;Mood m=host.Book.State.Get(pixel);
        Color border=active?main:Bright(k)?Hex("F187A7"):Hex("EACDCB");
        Box(g,active?Hex("FFE3EA"):Hex("FFFCF7"),r.X,r.Y,r.Width,r.Height,15,border,active?2.4f:1.3f);
        var saved=g.Save();
        g.InterpolationMode=pixel?InterpolationMode.NearestNeighbor:InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode=PixelOffsetMode.Half;
        var b=pet.Picture(pet.Worn(m.RestPose(host.Eerie)));
        g.DrawImage(b,new Rectangle(r.X+1,r.Y+3,84,84),0,0,b.Width,b.Height,GraphicsUnit.Pixel);g.Restore(saved);
        TextAt(g,pixel?"像素版":"Q 版",r.X+85,r.Y+8,88,26,17,ink,true,0);
        Dot(g,active?main:Hex("EAD5D8"),r.Right-15,r.Top+17,5);
        TextAt(g,pet.ShownByUser?m.Stage:"已隐藏",r.X+85,r.Y+34,101,23,14,active?main:muted,true,0);
        TextAt(g,m.Bond,r.X+85,r.Y+56,104,23,13,muted,false,0);
    }
    public void PaintCard(Graphics g){
        g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        g.Clear(paper);
        using(var back=new LinearGradientBrush(new Rectangle(0,0,W,60),plum,Hex("6A2049"),5f))g.FillRectangle(back,0,0,W,56);
        Glass(g,35,29,3,.88f);TextAt(g,"醺儿的小酒馆",60,5,214,44,21,Color.White,true,0);
        TextAt(g,"相伴第 "+host.Book.Days+" 天",240,9,131,38,13,Hex("FFD5AA"),true,2);
        if(Bright(9))Box(g,Hex("A64969"),384,10,34,34,13,main,0);
        using(var p=new Pen(Hex("FFEBF2"),2.1f)){g.DrawLine(p,394,21,407,34);g.DrawLine(p,407,21,394,34);}
        Portrait(g,0);Portrait(g,1);
        Mood m=host.Book.State.Get(Selected);int[] n={m.Drink,m.Love,m.Jealous,m.Yan};
        Box(g,Hex("FFFEFC"),18,176,396,136,16,Hex("EDDAD6"),1.2f);
        for(int j=0;j<4;j++){
            int y=199+j*30;
            if(j==1)Heart(g,37,y,6,shades[j]);
            else if(j==0)Glass(g,37,y,1,.41f);
            else if(j==2){Dot(g,shades[j],37,y,6);Dot(g,Color.White,39,y-2,4.3f);}
            else{using(var pen=new Pen(shades[j],1.9f))g.DrawEllipse(pen,33,y-7,8,10);Box(g,shades[j],31,y-2,12,9,2,ink,0);Dot(g,Color.White,37,y+2,1.35f);}
            TextAt(g,captions[j],50,y-14,73,28,14,ink,true,0);
            Box(g,Hex("F3E8E5"),119,y-4,224,8,4,ink,0);
            if(n[j]>0)Box(g,shades[j],119,y-4,224*n[j]/100f,8,4,ink,0);
            TextAt(g,n[j].ToString(),351,y-14,45,28,16,shades[j],true,2);
        }
        string help=host.Time<until?feedback:((hover>=0)?tool[hover]:(m.Sleeping?"睡着了，先递水或等她醒来。":(Selected?"像素版":"Q 版")+"  ·  已喝 "+m.Cups+" 杯    /    选一杯给她"));
        TextAt(g,help,13,312,406,36,13.25f,main,true,1);
        var bases=new Color[]{Hex("FFE6CE"),Hex("FFDDE8"),Hex("EFE1FB")};
        for(int i=0;i<3;i++){
            var r=hit[i+2];bool glow=Bright(i+2);
            Box(g,m.Sleeping?Hex("F1EBE8"):bases[i],r.X,r.Y,r.Width,r.Height,15,glow?main:Color.FromArgb(51,ink),glow?2.2f:1);
            Glass(g,r.X+63,r.Y+25,i,.92f);
            TextAt(g,PairState.Labels[i],r.X,r.Y+45,r.Width,25,16,ink,true,1);
            TextAt(g,m.Sleeping?"已停杯":"醉酒 +"+PairState.Amount((Care)i),r.X,r.Y+68,r.Width,23,13,muted,false,1);
            var a=hit[i+5];glow=Bright(i+5);
            Box(g,glow?Hex("FCDDEC"):Color.White,a.X,a.Y,a.Width,a.Height,13,glow?main:Hex("DFC3C7"),1.3f);
            TextAt(g,PairState.Labels[i+3],a.X,a.Y,a.Width,a.Height,14,ink,true,1);
        }
        bool can=host.Book.State.Girl.Key||host.Book.State.Pixel.Key;
        var v=hit[8];
        Box(g,Bright(8)?Hex("6B2549"):plum,v.X,v.Y,v.Width,v.Height,13,ink,0);
        Color gold=Hex("FFD493");
        using(var p=new Pen(gold,2.5f)){
            g.DrawEllipse(p,36,527,10,10);g.DrawLine(p,45,536,54,545);g.DrawLine(p,49,540,52,537);
        }
        TextAt(g,"备用钥匙",65,514,118,39,16,gold,true,0);
        TextAt(g,can?"已解锁   ·   播放剧情  ›":"病娇度达到 75 即可解锁",170,514,222,39,13,Hex("FFE7EE"),true,2);
        using(var pen=new Pen(plum,2))g.DrawRectangle(pen,0,0,W,H);
    }
    public void Snapshot(string path){
        using(Bitmap b=new Bitmap(2*W,2*H,PixelFormat.Format32bppPArgb)){
            using(Graphics g=Graphics.FromImage(b)){g.ScaleTransform(2,2);PaintCard(g);}
            b.Save(path,ImageFormat.Png);
        }
    }
    public void RefreshState(){if(!IsDisposed&&Visible)Invalidate();}
    public void Notify(string s){feedback=s;until=host.Time+2500;RefreshState();}
    public void UpdateClock(){
        if(until>0&&host.Time>=until){until=0;RefreshState();}
    }
    public void Open(Companion pet){
        Selected=pet.Pixel;feedback="";until=0;focus=hover=-1;
        if(!Visible){
            Rectangle wa=Screen.FromPoint(pet.Base).WorkingArea;
            using(Graphics g=CreateGraphics())scale=Math.Min(Math.Min((wa.Height-22f)/H,(wa.Width-22f)/W),Math.Max(1,g.DpiX/96f));
            ClientSize=new Size((int)Math.Ceiling(W*scale),(int)Math.Ceiling(H*scale));
            Point at=pet.Base;
            int x=at.X>wa.Left+wa.Width/2?wa.Right-Width-20:wa.Left+18;
            int y=at.Y-pet.Edge-Height-24;
            if(y<wa.Top+6){
                x=at.X>wa.Left+wa.Width/2?at.X-pet.Edge*2-Width-62:at.X+pet.Edge*2+62;
                y=wa.Bottom-Height-22;
            }
            Location=new Point(Math.Max(wa.Left,Math.Min(wa.Right-Width,x)),Math.Max(wa.Top,Math.Min(wa.Bottom-Height,y)));
            Show();
        }
        BringToFront();Activate();RefreshState();
    }
    int Pick(Point pt){
        for(int i=0;i<hit.Length;i++)if(hit[i].Contains((int)(pt.X/scale),(int)(pt.Y/scale)))return i;
        return -1;
    }
    internal void Choose(int id){
        if(id<0||id>9)return;
        if(id==9){Hide();return;}
        if(id<2){Selected=id==1;until=0;RefreshState();return;}
        if(id==8){Notify(host.UnlockStory());return;}
        var pet=Selected?host.px:host.soft;
        Notify(host.Order(pet,(Care)(id-2)));
    }
    protected override void OnPaint(PaintEventArgs e){
        base.OnPaint(e);e.Graphics.ScaleTransform(scale,scale);PaintCard(e.Graphics);
    }
    protected override void OnMouseDown(MouseEventArgs e){
        base.OnMouseDown(e);if(e.Button!=MouseButtons.Left)return;
        press=Pick(e.Location);Capture=true;
        if(press<0&&e.Y<56*scale){moving=true;grab=e.Location;}
    }
    protected override void OnMouseMove(MouseEventArgs e){
        base.OnMouseMove(e);
        if(moving){
            var pt=Cursor.Position;var b=Screen.FromPoint(pt).WorkingArea;
            Location=new Point(Math.Max(b.Left,Math.Min(pt.X-grab.X,b.Right-Width)),Math.Max(b.Top,Math.Min(pt.Y-grab.Y,b.Bottom-Height)));return;
        }
        int next=Pick(e.Location);
        if(hover!=next){hover=next;focus=-1;Cursor=hover>=0?Cursors.Hand:Cursors.Default;RefreshState();}
    }
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=-1;RefreshState();}
    protected override void OnMouseCaptureChanged(EventArgs e){base.OnMouseCaptureChanged(e);if(!Capture){moving=false;press=-1;}}
    protected override void OnMouseUp(MouseEventArgs e){
        base.OnMouseUp(e);if(e.Button!=MouseButtons.Left)return;
        int i=press;press=-1;moving=false;Capture=false;
        if(i>=0&&i==Pick(e.Location))Choose(i);
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys key){
        if(key==Keys.Escape){Hide();return true;}
        if(key==Keys.Tab||key==(Keys.Shift|Keys.Tab)){focus=(focus+(key==Keys.Tab?1:9))%10;RefreshState();return true;}
        if(key==Keys.Enter&&focus>=0){Choose(focus);return true;}
        return base.ProcessCmdKey(ref msg,key);
    }
    protected override void OnFormClosing(FormClosingEventArgs e){
        if(!host.Exiting&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Hide();return;}
        base.OnFormClosing(e);
    }
}
