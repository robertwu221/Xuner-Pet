using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

sealed partial class Duo {
    public bool Testing;
    Closet closet;
    long nextSave;
    public void Discover(bool px,int pose){
        var a=Book.Extras;
        if(a.Has(px,pose))return;
        a.Seen[px?1:0]|=1L<<pose;
        if(nextSave==0)nextSave=Time+850;
        if(closet!=null&&!closet.IsDisposed)closet.Invalidate();
    }
    public void OpenCloset(Companion p){
        if(closet==null||closet.IsDisposed)closet=new Closet(this);
        closet.Open(p);
    }
    void AddExtras(ToolStripItemCollection items,Companion p){
        Item(items,"月光衣橱   ·   动作图鉴",delegate{OpenCloset(p);},false);
        var m=new ToolStripMenuItem("桌面互动   /   "+(p.Chasing?"追逐中":p.Sitting?"坐窗中":p.Waiting?"等窗口":"自由"));
        items.Add(m);
        Item(m.DropDownItems,"坐上窗口   ·   再点目标窗口",delegate{p.Ride(1);},p.Sitting||p.Waiting);
        Item(m.DropDownItems,"跨屏追逐光标",delegate{p.Ride(p.Chasing?0:2);},p.Chasing);
        Item(m.DropDownItems,"两只一起追",delegate{SelectPair(true,true);soft.Ride(2);px.Ride(2);},soft.Chasing&&px.Chasing);
        Item(m.DropDownItems,"停在这里",delegate{p.Ride(0);},false);
        Item(m.DropDownItems,"两只都停下",delegate{soft.Ride(0);px.Ride(0);},false);
    }
    void ResetExtras(){EndChat();Voice.Stop();if(closet!=null&&!closet.IsDisposed)closet.Close();soft.ReleaseRide();px.ReleaseRide();}
    void CloseExtras(){EndChat();Voice.Dispose();if(closet!=null)closet.Dispose();}
    void TickExtras(){if(chat!=null&&!chat.IsDisposed)chat.Heartbeat();if(nextSave>0&&Time>=nextSave){Book.Save();nextSave=0;}}
}

sealed class Closet:Deck {
    int page;
    string feedback="";
    bool gallery;
    public Closet(Duo duo):base(duo,"梵·醺儿   /   月光衣橱"){Relayout();}
    protected override void LayoutCard(){
        Hot(0,18,73,85,36);Hot(1,111,73,88,36);
        Hot(2,213,73,111,36);Hot(3,332,73,118,36);
        if(!gallery){
            for(int i=0;i<3;i++)Hot(4+i,18+146*i,132,140,240);
            Hot(7,18,465,138,48);Hot(8,165,465,138,48);Hot(9,312,465,138,48);
        }else{
            for(int j=0;j<12&&page*12+j<Album.Count;j++)Hot(10+j,18+j%4*110,130+j/4*115,102,108);
            Hot(30,18,483,128,38);Hot(31,322,483,128,38);
        }
    }
    static readonly string[] descriptions={"全套 40 种动作","月牙帽和羊拖鞋","玫瑰与黑头纱"};
    static readonly string[] hints={
        "原装待机","原装眨眼","双人干杯","双击坐下","偷偷看你","捧脸贴贴","只喝一口","我没醉！","吃醋了","跑来找你","等她垂眸","抬眼锁定",
        "嘘，保密","长按她","递给你","假哭反转","摸摸头","抱住光标","抱住光标","装睡偷看","装睡偷看","装睡时靠近","摸摸头","摸摸头","摸摸头","跑来找你","跑来找你","跑来找你",
        "请她喝酒","等她喝下","喝完这杯","喝到摇晃","醉酒达 70","醉酒达 90","亲密达 25","亲密达 55","让她吃醋","哄她之前","病娇达 75","备用钥匙"
    };
    public override void Act(int id){
        feedback="";
        if(id<2)who=id==0?host.soft:host.px;
        else if(id<4)gallery=id==3;
        else if(id<=6){
            who.Wear(id-4);feedback="换好啦，"+(who.Pixel?"像素版":"Q 版")+"穿上了「"+Album.Looks[id-4]+"」。";
        }else if(id<10){
            if(!who.ShownByUser)who.Reveal();
            who.Ride(id==7?1:id==8?2:0);feedback=id==7?"请在 11 秒内点一下要坐的窗口。":id==8?"挪动鼠标，试试带她去另一块屏幕。":"她停在这里了。";
        }else if(id>=30)page=(page+(id==30?4:1))%5;
        else{
            int n=page*12+id-10;
            if(n>=Album.Count)return;
            if(host.Book.Extras.Has(who.Pixel,n)){who.ShowPose(n);feedback="正在桌面展示「"+Album.Names[n]+"」。";}
            else if(n<40)feedback="穿上酒馆制服，再试试「"+hints[n]+"」。";
            else if(n>=52)feedback="换上「"+Album.Looks[n<55?1:2]+"」后试试"+(new[]{"摸摸头","假哭反转","心锁"})[(n-52)%3]+"。";
            else feedback="先换上「"+Album.Looks[n<46?1:2]+"」，再试试"+(new[]{"待机","捧脸贴贴","坐上窗口","跨屏追逐","只喝一口","吃醋了"})[(n-40)%6]+"。";
        }
        Relayout();
    }
    protected override void Body(Graphics g){
        var album=host.Book.Extras;int total=album.Total(who.Pixel);
        Header(g,gallery?"动作图鉴":"月光衣橱","已收集   "+total+" / "+Album.Count);
        Segments(g,0,1);ButtonAt(g,2,"衣橱",!gallery);ButtonAt(g,3,"图鉴",gallery);
        if(!gallery){
            Color[] bg={Hex("FFE7D8"),Hex("D6F3E9"),Hex("FFD9E4")};
            for(int k=0;k<3;k++){
                Rectangle r=rects[4+k];bool active=who.Outfit==k;
                Box(g,bg[k],r.X,r.Y,r.Width,r.Height,16,active||over==4+k?pink:line,active?2.6f:1);
                int cx=r.X+70;
                using(var shadow=B(Color.FromArgb(21,94,25,68)))g.FillEllipse(shadow,cx-44,271,88,10);
                Sprite(g,who,Album.Costume(k,0),cx,214,137);
                TextAt(g,Album.Looks[k],r.X,282,140,31,17,ink,true,1);
                TextAt(g,descriptions[k],r.X,312,140,20,12,note,false,1);
                Box(g,active?pink:cream,cx-43,338,86,24,11,pink,0);
                TextAt(g,active?"穿着中":"换上",cx-43,337,86,24,12,active?cream:pink,true,1);
            }
            TextAt(g,"带她去桌面玩",18,395,170,34,19,ink,true,0);
            TextAt(g,who.Chasing?"追逐中":who.Sitting?"坐在窗口上":who.Waiting?"等待选择窗口":"自由活动",225,395,222,34,14,pink,true,2);
            TextAt(g,"拖走她就能停止跟随，随时可以右键召回。",18,427,432,24,14,note,false,0);
            ButtonAt(g,7,"坐上窗口",who.Waiting||who.Sitting,15);ButtonAt(g,8,"跨屏追逐",who.Chasing,15);ButtonAt(g,9,"停在这里",false,15);
        }else{
            for(int j=0;j<12;j++){
                int n=page*12+j;if(n>=Album.Count)break;
                int id=j+10;var r=rects[id];bool seen=album.Has(who.Pixel,n);
                Box(g,seen?cream:Hex("F5EAE5"),r.X,r.Y,r.Width,r.Height,11,over==id?pink:line,1.2f);
                if(seen)Sprite(g,who,n,r.X+51,r.Y+41,80);
                else{
                    Heart(g,r.X+51,r.Y+42,22,Hex("E5CACC"));
                    TextAt(g,"?",r.X,r.Y+22,102,37,23,cream,true,1);
                }
                string label=Album.Names[n];if(n>=40&&page!=4)label=label.Split('-')[1];
                TextAt(g,label,r.X+2,r.Y+80,98,23,13,seen?ink:note,true,1);
            }
            if(page==4){
                TextAt(g,"最后一页",240,378,208,33,18,pink,true,1);
                TextAt(g,"这把钥匙，交给你。",240,414,208,25,13,note,false,1);
            }
            ButtonAt(g,30,"上一页");ButtonAt(g,31,"下一页");
            TextAt(g,(page+1)+"   /   5",146,483,176,38,17,pink,true,1);
        }
        Box(g,plum,18,535,432,40,12,plum,0);
        string s=host.Book.SessionOnly?"手账暂时不可写，换装只在本次有效。":feedback!=""?feedback:gallery?"点已收集的动作可以重看，点问号查看提示。":"两只可以穿不同的衣服，重开也会记得。";
        TextAt(g,s,21,534,426,40,13,cream,true,1);
    }
}