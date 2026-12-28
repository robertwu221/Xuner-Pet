using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Collections.Generic;
using System.Windows.Forms;

abstract class Deck:Form {
    protected readonly Duo host;
    protected Companion who;
    protected const int W=468,H=592;
    protected static readonly Color ink=Hex("411D36"),ground=Hex("FFF7EF"),pink=Hex("BD245A"),note=Hex("79506A"),line=Hex("E9CFCE"),blush=Hex("FFE3EB"),plum=Hex("3B1931"),cream=Hex("FFFBF6");
    protected float scale=1;
    protected int over=-1;
    int press=-1;
    bool moving;
    Point grab;
    protected Dictionary<int,Rectangle> rects=new Dictionary<int,Rectangle>();
    protected abstract void LayoutCard();
    public abstract void Act(int id);
    protected abstract void Body(Graphics g);
    protected void Hot(int id,int x,int y,int w,int h){rects[id]=new Rectangle(x,y,w,h);}
    protected void Relayout(){
        rects.Clear();Hot(99,418,10,38,37);LayoutCard();Invalidate();
    }
    protected Deck(Duo duo,string name){
        host=duo;who=host.soft;Text=name;DoubleBuffered=true;KeyPreview=true;ShowInTaskbar=false;
        FormBorderStyle=FormBorderStyle.None;TopMost=true;AutoScaleMode=AutoScaleMode.None;
        StartPosition=FormStartPosition.Manual;BackColor=ground;ClientSize=new Size(W,H);
    }
    protected static Color Hex(string s){return Color.FromArgb(255,Color.FromArgb(Convert.ToInt32(s,16)));}
    protected static SolidBrush B(Color c){return new SolidBrush(c);}
    protected static GraphicsPath Round(float x,float y,float w,float h,float r){
        var z=new GraphicsPath();float d=Math.Min(2*r,Math.Min(w,h));
        z.AddArc(x,y,d,d,180,90);z.AddArc(x+w-d,y,d,d,270,90);z.AddArc(x+w-d,y+h-d,d,d,0,90);z.AddArc(x,y+h-d,d,d,90,90);z.CloseFigure();return z;
    }
    protected static void Box(Graphics g,Color c,float x,float y,float w,float h,float r,Color rim,float weight){
        if(w<=0||h<=0)return;
        using(var path=Round(x,y,w,h,r))
        using(var b=B(c)){
            g.FillPath(b,path);
            if(weight>0)using(var pen=new Pen(rim,weight)){g.DrawPath(pen,path);}
        }
    }
    protected static void Dot(Graphics g,Color c,float x,float y,float r){
        using(var b=B(c))g.FillEllipse(b,x-r,y-r,2*r,2*r);
    }
    protected static void TextAt(Graphics g,string s,float x,float y,float w,float h,float em,Color c,bool bold,int align){
        using(var f=new Font("Microsoft YaHei UI",em,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
        using(var b=B(c))
        using(var fmt=new StringFormat{Alignment=(StringAlignment)align,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap,Trimming=StringTrimming.EllipsisCharacter})
            g.DrawString(s,f,b,new RectangleF(x,y,w,h),fmt);
    }
    protected static void Heart(Graphics g,float x,float y,float k,Color c){
        using(var b=B(c))using(var p=new GraphicsPath()){
            p.AddBezier(x,y+k,x-2*k,y-.44f*k,x-.65f*k,y-1.42f*k,x,y-.48f*k);
            p.AddBezier(x,y-.48f*k,x+.65f*k,y-1.42f*k,x+2*k,y-.44f*k,x,y+k);
            g.FillPath(b,p);
        }
    }

    protected void Sprite(Graphics g,Companion p,int pose,int cx,int cy,int size){
        var save=g.Save();var b=p.Picture(pose);
        g.InterpolationMode=p.Pixel?InterpolationMode.NearestNeighbor:InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode=PixelOffsetMode.Half;g.DrawImage(b,new Rectangle(cx-size/2,cy-size/2,size,size),0,0,b.Width,b.Height,GraphicsUnit.Pixel);g.Restore(save);
    }
    protected void Header(Graphics g,string heading,string badge){
        using(var grad=new LinearGradientBrush(new Rectangle(0,0,W,58),plum,Hex("792041"),0f))g.FillRectangle(grad,0,0,W,58);
        Heart(g,29,28,9,Hex("FF8FAF"));TextAt(g,heading,48,0,220,56,21,cream,true,0);
        TextAt(g,badge,228,1,176,56,13,Hex("FFD9BF"),true,2);
        TextAt(g,"×",417,6,39,42,25,over==99?Color.White:Hex("F7C5CC"),true,1);
    }
    protected void ButtonAt(Graphics g,int id,string text,bool main=false,float em=14){
        Rectangle r=rects[id];bool hi=over==id;
        Color bg=main?(hi?Hex("9F1845"):pink):(hi?blush:cream);
        Box(g,bg,r.X,r.Y,r.Width,r.Height,12,main?bg:(hi?pink:line),1.3f);
        TextAt(g,text,r.X+3,r.Y-1,r.Width-6,r.Height,em,main?Color.White:ink,true,1);
    }
    protected void Segments(Graphics g,int a,int b){
        ButtonAt(g,a,"Q 版",!who.Pixel);ButtonAt(g,b,"像素版",who.Pixel);
    }
    protected void PaintDeck(Graphics g){
        g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        g.Clear(ground);Body(g);
        using(var p=new Pen(plum,2))g.DrawRectangle(p,0,0,W,H);
    }
    public void CaptureCard(string file){
        Relayout();using(var b=new Bitmap(2*W,2*H,PixelFormat.Format32bppPArgb)){
            using(var g=Graphics.FromImage(b)){g.ScaleTransform(2,2);PaintDeck(g);}
            b.Save(file,ImageFormat.Png);
        }
    }
    protected virtual void Zoomed(){}
    public void Open(Companion pet){
        who=pet;var space=Screen.FromPoint(pet.Base).WorkingArea;
        scale=Math.Min(1.40f,Math.Min((space.Width-10f)/W,Math.Min((space.Height-12f)/H,Math.Max(1f,space.Height/925f))));
        scale=Math.Max(.45f,scale);
        ClientSize=new Size((int)Math.Round(W*scale),(int)Math.Round(H*scale));
        Zoomed();Relayout();
        if(!Visible){
            Point pin=who.Base;
            int left=pin.X-Width-who.Edge/2-18;
            if(left<space.Left)left=pin.X+who.Edge/2+18;
            Location=new Point(Math.Max(space.Left,Math.Min(space.Right-Width,left)),Math.Max(space.Top,Math.Min(space.Bottom-Height,pin.Y-Height)));
            Show();
        }
        BringToFront();Activate();
    }
    protected override void OnPaint(PaintEventArgs e){e.Graphics.ScaleTransform(scale,scale);PaintDeck(e.Graphics);}
    int Hit(Point p){
        foreach(var r in rects)if(r.Value.Contains((int)(p.X/scale),(int)(p.Y/scale)))return r.Key;
        return -1;
    }
    protected override void OnMouseDown(MouseEventArgs e){
        if(e.Button!=MouseButtons.Left)return;
        press=Hit(e.Location);moving=press<0&&e.Y<=58*scale;grab=e.Location;Capture=true;
    }
    protected override void OnMouseMove(MouseEventArgs e){
        if(moving&&Capture){Point p=Cursor.Position;Location=new Point(p.X-grab.X,p.Y-grab.Y);return;}
        int h=Hit(e.Location);if(h!=over){over=h;Cursor=over>=0?Cursors.Hand:Cursors.Default;Invalidate();}
    }
    protected override void OnMouseLeave(EventArgs e){over=-1;Invalidate();}
    protected override void OnMouseUp(MouseEventArgs e){
        if(e.Button!=MouseButtons.Left)return;
        int h=Hit(e.Location);int old=press;press=-1;moving=false;Capture=false;
        if(h<0||old!=h)return;
        if(h==99){Close();return;}
        Act(h);if(!IsDisposed){Relayout();}
    }
    protected override void OnMouseCaptureChanged(EventArgs e){if(!Capture){press=-1;moving=false;}}
    protected override bool ProcessCmdKey(ref Message msg,Keys key){if(key==Keys.Escape){Close();return true;}return base.ProcessCmdKey(ref msg,key);}
}