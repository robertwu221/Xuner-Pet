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

sealed partial class Duo:ApplicationContext {
    readonly Stopwatch clock=Stopwatch.StartNew();
    public long Time {get{return clock.ElapsedMilliseconds;}}
    public readonly Random Random=new Random();
    public Companion soft,px;
    readonly Timer timer=new Timer();
    NotifyIcon tray;
    ContextMenuStrip trayPopup;
    Icon icon;
    public bool Exiting;
    public Keepsake Book;
    public readonly ChatSettings Config;
    public bool FollowEyes=true,Touch=true;
    long nextDateCheck;
    public Tavern Bar;
    public void OpenBar(Companion pet){
        if(Bar==null||Bar.IsDisposed)Bar=new Tavern(this);
        Bar.Open(pet);
    }
    public void ChangeCard(){if(Bar!=null)Bar.RefreshState();}
    public void TickStats(){
        if(Bar!=null)Bar.UpdateClock();
        if(Time<nextAge)return;
        nextAge=Time+800;
        if(Book.State.Age(PairState.Now)){Book.Save();ChangeCard();}
    }
    long nextAge;
    public string UnlockStory(){
        if(!Book.State.Girl.Key&&!Book.State.Pixel.Key)return "病娇度到 75 时，她会拿出备用钥匙。";
        if(!soft.ShownByUser||!px.ShownByUser)return "请先在菜单里选两只都显示。";
        if(soft.Stats.Sleeping||px.Stats.Sleeping)return "先等她们都醒过来。";
        Forget();soft.Play(Scene.Locket);px.Play(Scene.Cupid);
        return "《备用钥匙》正在桌面上演。";
    }
    bool Watching(Companion other){return other.ShownByUser&&!other.Napping&&!other.Stats.Sleeping&&other.Current!=Scene.Pretend&&other.Current!=Scene.Hide;}
    public void BondEvent(Companion who,Care what){
        var other=who.Pixel?soft:px;
        Book.State.Age(PairState.Now);
        bool sees=Watching(other);
        int old=other.Stats.Jealous;
        Book.State.Apply(who.Pixel,what,sees);
        Book.Save();ChangeCard();
        Voice.Play(who.Pixel,Voice.OnCare(who.Pixel,what,who.Stats),false);
        if(Exiting||!Eerie||!sees||other.BusyMouse||other.Drinking)return;
        if((other.Stats.Jealous/20>old/20||old>=90)&&other.Current==Scene.Idle)other.Play(Scene.Watch,1110);
    }
    public string Order(Companion who,Care a){
        if(!who.ShownByUser)return "她藏起来了，请先在菜单选两只都显示。";
        var other=who.Pixel?soft:px;
        if(a==Care.Together&&!other.ShownByUser)return "两只都显示时才能一起碰杯。";
        who.FlushPat();other.FlushPat();
        Book.Roll(DateTime.Now);Book.State.Age(PairState.Now);
        if(PairState.Wine(a)&&who.Stats.Sleeping)return "她睡着了，先递水或等她醒来。";
        if(a==Care.Together&&(who.Stats.Sleeping||other.Stats.Sleeping))return "等两只都醒来再一起碰杯。";
        if(who.Drinking||(a==Care.Together&&other.Drinking))return "等她喝完这一杯。";
        bool sees=Watching(other);
        bool held=other.Stats.Key||who.Stats.Key;
        int old=who.Stats.Drink,oldLove=who.Stats.Love,oldJ=other.Stats.Jealous;
        if(!Book.State.Apply(who.Pixel,a,sees))return "她正在休息。";
        Book.Save();Forget();ChangeCard();
        if(PairState.Wine(a)){
            who.DrinkType=a;who.Play(Scene.Serve);
            if(Eerie&&sees&&!other.BusyMouse&&!other.Drinking)other.Play(Scene.Watch,290);
        }else if(a==Care.Together){soft.Play(Scene.Share);px.Play(Scene.Share,190);}
        else if(a==Care.Water)who.Play(Scene.Water);
        else who.Play(Scene.Quiet);
        Voice.Play(who.Pixel,Voice.OnCare(who.Pixel,a,who.Stats),false);
        if(Book.SessionOnly)return "当前记录无法写入，本次互动仍然有效。";
        if(!held&&(who.Stats.Key||other.Stats.Key))return "她藏了一把钥匙，底部剧情已解锁。";
        if(PairState.Wine(a)){
            string echo=sees&&other.Stats.Jealous>oldJ?"   ·   对方嫉妒 +"+(other.Stats.Jealous-oldJ):"";
            return "醉酒 +"+(who.Stats.Drink-old)+"   ·   亲密 +"+(who.Stats.Love-oldLove)+echo;
        }
        if(a==Care.Together)return "两只都分到了，嫉妒和病娇一起回落。";
        if(a==Care.Water)return "喝了水，醉酒度 "+old+" → "+who.Stats.Drink+"。";
        return who.Stats.Jealous==0?"她已经消气了。":"她在慢慢平静下来。";
    }
    void Quick(ToolStripItemCollection items,Companion p,Care a){
        string name=PairState.Labels[(int)a];
        if(PairState.Wine(a))name+="   +"+PairState.Amount(a);
        var item=Item(items,name,delegate{string result=Order(p,a);if(Bar!=null)Bar.Notify(result);},false);
        if(PairState.Wine(a)&&(p.Stats.Sleeping||p.Drinking))item.Enabled=false;
    }
    public void ReadBack(){
        Book.Roll(DateTime.Now);
        string[] q={"今天摸我"+Book.TodayQ+"次。",Book.TodayQ<Book.TodayP?"还差一点点。":"我都记得！"};
        string[] p={"我有"+Book.TodayP+"次。","累计"+Book.TotalP+"次。"};
        if(soft.ShownByUser)soft.Speak(Scene.Memory,q,0);
        if(px.ShownByUser)px.Speak(Scene.Memory,p,soft.ShownByUser?3730:0);
    }
    public void Tale(){
        Forget();
        if(soft.ShownByUser&&px.ShownByUser){soft.Play(Scene.Goddess);px.Play(Scene.Ghost);}
        else if(soft.ShownByUser)soft.Play(Scene.Heart);
        else if(px.ShownByUser)px.Play(Scene.Heart);
    }
    void ShowLedger(){
        Book.Roll(DateTime.Now);
        MessageBox.Show(Book.Note(),"梵·醺儿  /  互动手账",MessageBoxButtons.OK,MessageBoxIcon.Information);
    }
    void ResetLedger(){
        if(MessageBox.Show("清空 V7 的四项数值、剧情解锁、喝酒和互动次数？清空后无法恢复。衣橱、图鉴和分支剧情也会重置，旧版文件保留。","清空互动手账",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes){
            soft.FlushPat();px.FlushPat();Book.Reset(DateTime.Now);ResetExtras();Forget();ChangeCard();
            if(Book.SessionOnly)MessageBox.Show("记录文件未能清空，请检查该文件的写入权限。");
            else ReadBack();
        }
    }
    public Duo(bool test) {
        Testing=test;Config=new ChatSettings(test?null:AppDomain.CurrentDomain.BaseDirectory);Voice=new VoiceBox(this);
        Book=test?new Keepsake(null,DateTime.Now):Keepsake.Desktop(AppDomain.CurrentDomain.BaseDirectory,DateTime.Now);
        soft=new Companion(this,false,192);
        px=new Companion(this,true,192);
        Center(false);
        if(test)return;
        soft.Reveal();px.Reveal();
        Book.Save();
        soft.Speak(Scene.Welcome,Book.Welcome(false),120);px.Speak(Scene.Welcome,Book.Welcome(true),3860);
        trayPopup=new ContextMenuStrip();
        Item(trayPopup.Items,"夜话   ·   聊天与剧情",delegate{TalkTo(soft.ShownByUser?soft:px,false);},false);
        Item(trayPopup.Items,"模型设置   ·   游戏模式与资源",delegate{ModelPanel(soft.ShownByUser?soft:px);},false);
        Item(trayPopup.Items,"日语试听   ·   160 句",delegate{ListenTo(soft.ShownByUser?soft:px);},false);
        Item(trayPopup.Items,"小酒馆   ·   喂酒与状态",delegate{OpenBar(soft.ShownByUser?soft:px);},false);
        Item(trayPopup.Items,"月光衣橱   ·   动作图鉴",delegate{OpenCloset(soft.ShownByUser?soft:px);},false);
        Item(trayPopup.Items,"旧存档",Tale,false);
        Item(trayPopup.Items,"查看互动手账",ShowLedger,false);
        Item(trayPopup.Items,"病娇小剧场",delegate{Rivalry(soft);},false);
        Item(trayPopup.Items,"一起干杯",delegate{Cheers();},false);
        Item(trayPopup.Items,"召回两只",delegate{Center(true);},false);
        Item(trayPopup.Items,"关于 · 非官方同人作品",AboutFan,false);
        Item(trayPopup.Items,"退出桌宠",delegate{ExitThread();},false);
        icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        tray=new NotifyIcon{Text="梵·醺儿  |  非官方同人 V7  双击召回两只",Icon=icon,ContextMenuStrip=trayPopup,Visible=true};
        tray.DoubleClick+=delegate{Center(true);};
        timer.Interval=32;
        timer.Tick+=delegate{
            TickStats();TickExtras();
            if(Time>=nextDateCheck){
                nextDateCheck=Time+30000;
                if(Book.Roll(DateTime.Now))Book.Save();
            }
            soft.Render(false);px.Render(false);
            int interval=soft.ActiveMotion||px.ActiveMotion?(Config.Game?42:25):(Config.Game?110:65);
            if(timer.Interval!=interval)timer.Interval=interval;
        };
        timer.Start();
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged+=Changed;
    }
    void Changed(object sender,EventArgs e){
        if(Exiting)return;
        try{soft.BeginInvoke(new Action(delegate{if(!Exiting)Center(true);}));}catch(InvalidOperationException){}
    }
    void Center(bool show){
        var wa=Screen.FromPoint(Cursor.Position).WorkingArea;
        int y=wa.Bottom-8;
        soft.ReleaseRide();px.ReleaseRide();soft.StopAction();px.StopAction();Forget();
        px.PositionAt(new Point(wa.Right-px.Edge/2-24,y));
        soft.PositionAt(new Point(wa.Right-px.Edge-soft.Edge/2-48,y));
        if(show){soft.Reveal();px.Reveal();}ChangeCard();
    }
    public void SelectPair(bool q,bool p){
        if(!q&&!p)return;Forget();
        if(q)soft.Reveal();else soft.Conceal();
        if(p)px.Reveal();else px.Conceal();ChangeCard();
    }
    public void ToggleOne(Companion pet){
        if(soft.ShownByUser&&px.ShownByUser)pet.Conceal();else ExitThread();
    }
    public bool Lines=true,Eerie=true;
    Companion touched;
    long lastSeen=-9000; int count;
    public void Forget(){touched=null;lastSeen=-9000;count=0;}
    public void React(Companion who,long now){
        count=(touched==who&&now-lastSeen<=8000)?count+1:1;
        touched=who;lastSeen=now;
        Companion other=who==soft?px:soft;
        if(who.Stats.Yan>=75&&Eerie){Forget();who.Play(Scene.Vow);return;}
        if(count>=2&&Eerie){
            if(other.ShownByUser&&!other.Napping&&!other.BusyMouse&&!other.Stats.Sleeping)Rivalry(who);
            else{Forget();who.Play(Scene.Encore);}
            return;
        }
        who.Play(count%2==0?Scene.Cuddle:Scene.Toast);
    }
    public void Rivalry(Companion lead){
        Forget();
        Companion other=lead==soft?px:soft;
        if(lead.ShownByUser&&other.ShownByUser){lead.Play(Scene.Answer);other.Play(Scene.Jealous);}
        else if(lead.ShownByUser)lead.Play(Scene.Possess);
        else other.Play(Scene.Possess);
    }
    public void Cheers(){
        Forget();
        if(soft.ShownByUser)soft.Play(Scene.Toast);
        if(px.ShownByUser)px.Play(Scene.Toast,soft.ShownByUser?170:0);
    }
    void Pick(ToolStripItemCollection items,string label,Companion pet,Scene action){
        Item(items,label,delegate{Forget();pet.Play(action);},false);
    }
    static ToolStripMenuItem Item(ToolStripItemCollection items,string label,Action click,bool tick){
        var m=new ToolStripMenuItem(label);m.Checked=tick;
        m.Click+=delegate{click();};items.Add(m);return m;
    }
    static void AboutFan(){
        MessageBox.Show("梵·醺儿桌宠 V7\r\n\r\n《酒鬼女神的酒诡》非官方同人作品。与原作发行方无隶属关系。\r\n原作及角色权利归各自权利人所有。\r\n\r\n原创程序代码采用 MIT 许可。角色、美术、语音、剧情与第三方组件请参阅发行包 NOTICE.md。",
            "关于梵·醺儿",MessageBoxButtons.OK,MessageBoxIcon.Information);
    }
    public ContextMenuStrip MenuFor(Companion pet){
        var m=new ContextMenuStrip();
        var menuFont=new Font("Microsoft YaHei UI",9.5f,FontStyle.Regular);
        m.Font=menuFont;
        m.Disposed+=delegate{menuFont.Dispose();};
        m.BackColor=Color.FromArgb(255,249,249);
        m.ForeColor=Color.FromArgb(57,25,46);
        var title=new ToolStripMenuItem((pet.Pixel?"梵·醺儿   /   像素":"梵·醺儿   /   Q 版")+"   ·   非官方同人");
        title.ForeColor=Color.FromArgb(176,30,90);title.Enabled=false;m.Items.Add(title);
        var items=m.Items;
        items.Add(new ToolStripSeparator());
        Item(items,"关于 · 非官方同人作品",AboutFan,false);
        Item(items,"夜话    ·    自由聊天",delegate{TalkTo(pet,false);},false);
        Item(items,"模型设置    ·    游戏模式与资源",delegate{ModelPanel(pet);},false);
        Item(items,"日语试听    ·    160 句",delegate{ListenTo(pet);},false);
        Item(items,"关机后的第十三秒    ·    分支剧情",delegate{TalkTo(pet,true);},false);
        Item(items,"日语语音",SwitchVoice,Book.Extras.Voice);
        Item(items,"小酒馆    ·    喂酒与状态",delegate{OpenBar(pet);},false);
        AddExtras(items,pet);
        var quick=new ToolStripMenuItem("递一杯    /    "+pet.Stats.Stage+"  "+pet.Stats.Drink);items.Add(quick);
        foreach(Care a in new Care[]{Care.Peach,Care.Rose,Care.Moon,Care.Water,Care.Comfort,Care.Together})Quick(quick.DropDownItems,pet,a);
        if((soft.Stats.Key||px.Stats.Key)&&soft.ShownByUser&&px.ShownByUser)Item(items,"备用钥匙   ·   双人小剧场",delegate{UnlockStory();},false);
        if(soft.ShownByUser&&px.ShownByUser)Item(items,"旧存档   ·   双人小剧场",Tale,false);
        Item(items,"摸摸头",delegate{pet.Pat(false);},false);
        Pick(items,"抱住光标",pet,Scene.Hug);
        Pick(items,"装睡偷看",pet,Scene.Pretend);
        Pick(items,"捉迷藏   ·   点我就算赢",pet,Scene.Hide);
        var diary=new ToolStripMenuItem("互动手账");items.Add(diary);
        Item(diary.DropDownItems,"听她们报数",ReadBack,false);
        Item(diary.DropDownItems,"查看本地记录",ShowLedger,false);
        Item(diary.DropDownItems,"清空记录…",ResetLedger,false);
        var setting=new ToolStripMenuItem("鼠标互动");items.Add(setting);
        Item(setting.DropDownItems,"眼神跟随",delegate{FollowEyes=!FollowEyes;},FollowEyes);
        Item(setting.DropDownItems,"划过摸头和悬停拥抱",delegate{Touch=!Touch;},Touch);
        items.Add(new ToolStripSeparator());
        Pick(items,"病娇独白    ·    长按",pet,Scene.Possess);
        if(soft.ShownByUser&&px.ShownByUser)Item(items,"双人争宠",delegate{Rivalry(pet);},false);
        var sweet=new ToolStripMenuItem("日常动作");items.Add(sweet);
        Pick(sweet.DropDownItems,"她的心意",pet,Scene.Bond);
        Pick(sweet.DropDownItems,"偷偷看你",pet,Scene.Peek);
        Pick(sweet.DropDownItems,"捧脸贴贴",pet,Scene.Cuddle);
        Pick(sweet.DropDownItems,"只喝一口",pet,Scene.Sip);
        Pick(sweet.DropDownItems,"我没醉！",pet,Scene.Dizzy);
        Pick(sweet.DropDownItems,"跑来找你",pet,Scene.Dash);
        Pick(sweet.DropDownItems,"举杯",pet,Scene.Toast);
        Pick(sweet.DropDownItems,"被拎起来",pet,Scene.Tug);
        var dark=new ToolStripMenuItem("病娇动作");items.Add(dark);
        Pick(dark.DropDownItems,"心锁",pet,Scene.Vow);
        Pick(dark.DropDownItems,"吃醋了",pet,Scene.Sulk);
        Pick(dark.DropDownItems,"再陪我一会",pet,Scene.Tears);
        Pick(dark.DropDownItems,"抬眼锁定",pet,Scene.Fixate);
        Pick(dark.DropDownItems,"嘘，保密",pet,Scene.Hush);
        Pick(dark.DropDownItems,"假哭反转",pet,Scene.Feign);
        Pick(dark.DropDownItems,"把杯子递给你",pet,Scene.Offer);
        Pick(dark.DropDownItems,"我会等你的",pet,Scene.Forget);
        Pick(dark.DropDownItems,"别松手",pet,Scene.Encore);
        if(soft.ShownByUser&&px.ShownByUser)Item(items,"一起干杯",Cheers,false);
        Item(items,pet.Napping?"站起来":"坐下休息",pet.Rest,pet.Napping);
        items.Add(new ToolStripSeparator());
        Item(items,"中文气泡",delegate{Lines=!Lines;soft.Render(true);px.Render(true);},Lines);
        Item(items,"自动吃醋和黑化",delegate{Eerie=!Eerie;Forget();ChangeCard();},Eerie);
        Item(items,"偶尔走动",delegate{pet.Roam=!pet.Roam;pet.StopAction();pet.Render(true);},pet.Roam);
        Item(items,"总在最前",delegate{pet.TopMost=!pet.TopMost;},pet.TopMost);
        var sizes=new ToolStripMenuItem("大小");items.Add(sizes);
        foreach(int i in new int[]{96,192,288,384}){
            int current=i;Item(sizes.DropDownItems,(i==96?"迷你":i==192?"标准":i==288?"大号":"超大")+"    "+i+" px",delegate{pet.ChangeSize(current);},pet.Edge==i);
        }
        var styles=new ToolStripMenuItem("显示哪一只");items.Add(styles);
        Item(styles.DropDownItems,"两只都显示",delegate{SelectPair(true,true);},soft.ShownByUser&&px.ShownByUser);
        Item(styles.DropDownItems,"只留 Q 版",delegate{SelectPair(true,false);},soft.ShownByUser&&!px.ShownByUser);
        Item(styles.DropDownItems,"只留像素版",delegate{SelectPair(false,true);},!soft.ShownByUser&&px.ShownByUser);
        Item(items,"召回两只",delegate{Center(true);},false);
        items.Add(new ToolStripSeparator());
        Item(items,"退出桌宠",delegate{ExitThread();},false);return m;
    }
    protected override void ExitThreadCore(){
        if(Exiting)return;Exiting=true;
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged-=Changed;
        timer.Stop();timer.Dispose();CloseExtras();
        if(Bar!=null){Bar.Dispose();Bar=null;}
        soft.FlushPat();px.FlushPat();Book.Roll(DateTime.Now);Book.Save();
        if(tray!=null){tray.Visible=false;tray.Dispose();}
        if(trayPopup!=null)trayPopup.Dispose();
        if(icon!=null)icon.Dispose();
        soft.Dispose();px.Dispose();base.ExitThreadCore();
    }
}
