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

[assembly: AssemblyTitle("梵·醺儿 双款桌宠 V7")]
[assembly: AssemblyProduct("梵·醺儿")]
[assembly: AssemblyDescription("《酒鬼女神的酒诡》非官方同人桌宠 · Q 版 / 像素版")]
[assembly: AssemblyVersion("7.1.0.0")]
static class Program {
    [STAThread]
    static int Main(string[] args) {
        try{WindowApi.SetProcessDpiAwarenessContext(new IntPtr(-4));}
        catch(EntryPointNotFoundException){WindowApi.SetProcessDPIAware();}
        Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        bool verify=args.Length==2 && args[0]=="--verify";
        try{
            if(verify){
                Directory.CreateDirectory(args[1]);
                if(Directory.GetFileSystemEntries(args[1]).Length!=0)return 3;
                Check(args[1]);return 0;
            }
            using(var unique=new System.Threading.Mutex(true,@"Local\Xuner.MiniPets.20261228.7",out taken)){
                if(!taken){MessageBox.Show("V7 桌宠已在运行。双击任务栏通知区域的醺儿头像，就能让她们回到这里。","梵·醺儿");return 0;}
                using(var duo=new Duo(false))Application.Run(duo);
            }
            return 0;
        }catch(Exception ex){
            if(verify){File.WriteAllText(Path.Combine(args[1],"check-error.txt"),ex.ToString());return 2;}
            MessageBox.Show("桌宠未能启动。\r\n"+ex.Message,"梵·醺儿",MessageBoxButtons.OK,MessageBoxIcon.Warning);
            return 1;
        }
    }
    static bool taken;
    static void Assert(bool ok,string name){if(!ok)throw new InvalidOperationException(name);}
    static void CareChecks(Duo demo,string work,List<string> log){
        long epoch=65000000000;
        var world=new PairState(epoch);
        Assert(world.Apply(false,Care.Rose,true)&&world.Girl.Drink==32&&world.Pixel.Jealous==24,"rose + witness");
        world.Apply(false,Care.Peach,true);
        Assert(world.Girl.Drink==50&&world.Girl.Love==16&&world.Pixel.Jealous==44,"peach + love");
        world.Apply(false,Care.Moon,true);
        Assert(world.Girl.Sleeping&&world.Girl.Cups==3&&world.Girl.Drink==98,"sleep");
        string before=world.Pack();
        Assert(!world.Apply(false,Care.Peach,true)&&world.Pack()==before,"sleep blocks feed");
        world.Apply(false,Care.Water,true);Assert(world.Girl.Drink==53&&!world.Girl.Sleeping,"water");
        world.Apply(false,Care.Moon,true);Assert(world.Girl.Drink==100&&world.Pixel.Jealous==100&&world.Pixel.Key,"unlock");
        world.Apply(true,Care.Comfort,true);Assert(world.Pixel.Jealous==62&&world.Pixel.Key,"comfort");
        world.Apply(true,Care.Together,true);Assert(world.Pixel.Jealous==42&&world.Pixel.Key,"share");
        world.Age(epoch+180);Assert(world.Girl.Drink==85&&world.Pixel.Jealous==39,"decay");
        int love=world.Girl.Love;
        var stored=PairState.Read(world.Pack(),epoch+60000);
        Assert(stored.Girl.Drink==0&&stored.Pixel.Yan==0&&stored.Pixel.Jealous==0&&stored.Pixel.Key&&stored.Girl.Love==love,"offline");
        var one=new PairState(epoch);
        for(int i=0;i<27;i++)one.Apply(true,Care.Stroke,false);
        Assert(one.Girl.Jealous==0&&one.Pixel.Love==100&&one.Pixel.Yan==100,"hidden clamp");
        one.Girl.Drink=91;one.Apply(true,Care.Peach,true);Assert(one.Girl.Jealous==0,"asleep witness");
        log.Add("三种酒、醉倒停杯、递水、安抚、双人碰杯、隐藏与睡眠、四条数值边界、离线回落和永久剧情解锁通过");
        string temp=Path.Combine(work,"sandbox-records-0");for(int j=1;Directory.Exists(temp);j++)temp=Path.Combine(work,"sandbox-records-"+j);
        Directory.CreateDirectory(temp);
        string old=Path.Combine(temp,"梵醺儿V3-互动记录.txt"),fresh=Path.Combine(temp,"梵醺儿V7-互动记录.txt");
        // Use synthetic local records only. A failed test can be rerun in the same work directory.
        var date=new DateTime(2027,1,2);
        File.WriteAllText(old,"Xuner3|20270101|8|11|31|1|3|2|4|3|7");
        string initial=File.ReadAllText(old);
        Assert(!File.Exists(fresh),"test directory occupied");
        var book=Keepsake.Desktop(temp,date);
        Assert(book.Imported&&book.TotalP==31&&book.BeforeP==3&&book.State.Girl.Love==11&&book.State.Pixel.Love==24,"v3 import");
        book.State.Apply(false,Care.Peach,true);book.Save();
        var reload=Keepsake.Desktop(temp,date);
        Assert(!reload.Imported&&reload.State.Girl.Cups==1&&reload.State.Girl.Love==20&&reload.State.Pixel.Jealous==20,"v4 restore");
        reload.Reset(date);var cleared=Keepsake.Desktop(temp,date);
        Assert(!cleared.Imported&&cleared.TotalP==0&&cleared.State.Girl.Love==0&&File.ReadAllText(old)==initial,"reset cannot reimport");
        log.Add("合成 V3 记录只读迁移、V7 养成存盘、重开、重置不重复导入通过");
        demo.soft.StopAction();demo.px.StopAction();demo.Book.Reset(date);
        demo.Bar=new Tavern(demo);var bar=demo.Bar;
        bar.Choose(0);bar.Choose(3);
        Assert(demo.soft.Current==Scene.Serve&&demo.px.Current==Scene.Watch&&demo.soft.Stats.Drink==32,"bar serves");
        bar.Choose(4);Assert(demo.soft.Stats.Drink==32&&demo.soft.Stats.Cups==1,"cooldown");
        demo.soft.StopAction();bar.Choose(5);Assert(demo.soft.Stats.Drink==0,"bar water");
        bar.Choose(1);bar.Choose(6);Assert(demo.px.Stats.Jealous==0&&demo.px.Stats.Love>0,"bar comfort");
        bar.Choose(7);Assert(demo.soft.Current==Scene.Share&&demo.px.Current==Scene.Share,"duo toast");
        demo.Book.State.Pixel.Change(0,0,0,80);bar.Choose(8);Assert(demo.soft.Current==Scene.Locket&&demo.px.Current==Scene.Cupid,"duo story");
        Assert(!bar.Visible,"hidden bar");
        demo.Book.Reset(date);demo.Book.Days=6;
        demo.soft.Stats.Change(50,68,18,36);demo.soft.Stats.Cups=2;
        demo.px.Stats.Change(0,44,66,58);demo.px.Stats.Cups=1;
        bar.Choose(0);bar.Snapshot(Path.Combine(work,"panel-q.png"));
        demo.px.Stats.Change(0,0,12,23);bar.Choose(1);bar.Snapshot(Path.Combine(work,"panel-p.png"));
        log.Add("面板选角、喂酒防连点、递水、安抚、双人碰杯和备用钥匙实测通过。面板预览使用演示数值");
        demo.Book.Reset(DateTime.Now);
    }
    static void NovelChecks(Duo d,string work,List<string> log,string sample){
        string src=File.ReadAllText(Path.Combine(sample,Keepsake.FileName(7)));
        string[] fields=src.Split('|');fields[0]="Xuner5";string[] extra=fields[12].Split(',');
        for(int slot=2;slot<=3;slot++)extra[slot]=(long.Parse(extra[slot])&((1L<<52)-1)).ToString();
        fields[12]=String.Join(",",extra,0,4);
        string sub=Path.Combine(sample,"v5sample");Directory.CreateDirectory(sub);
        string file=Path.Combine(sub,Keepsake.FileName(5));File.WriteAllText(file,String.Join("|",fields));
        var copy=Keepsake.Desktop(sub,DateTime.Now);
        Assert(copy.Imported&&copy.Extras.Style[1]==2&&copy.Extras.Has(false,51)&&copy.State.Pixel.Key,"v5 migration");
        copy.Extras.Plot.Begin(copy.State,true);copy.Extras.Plot.Decide(copy.State,true);copy.Extras.Voice=false;copy.Save();
        var saved=Keepsake.Desktop(sub,DateTime.Now);
        Assert(!saved.Extras.Voice&&saved.Extras.Plot.Stage==2&&saved.Extras.Plot.Secret&&saved.Extras.Plot.Pixel,"voice flag and story");
        for(int i=0;i<VoiceBox.Zh.Length;i++)foreach(bool px in new[]{false,true}){
            using(var stream=VoiceBox.Resource(px,i))using(var wave=new System.Media.SoundPlayer(stream)){
                Assert(stream!=null&&stream.Length>14400,"embedded audio");wave.Load();
                Assert(wave.IsLoadCompleted,"load embedded voice");
            }
        }
        var endings=new Novel();
        for(int i=0;i<5;i++){
            var state=new PairState(PairState.Now);bool pixel=i%2==0;
            var mood=state.Get(pixel);
            if(i==1)mood.Change(32,0,0,0);
            if(i==2)mood.Change(0,0,48,0);
            if(i==3)mood.Change(0,0,0,82);
            if(i==4)mood.Change(0,60,0,0);
            var n=new Novel();n.Begin(state,pixel);
            Assert(n.Cue==16+(i==4?0:i),"dynamic arrival");
            n.Decide(state,i>=2);n=Novel.Read(n.Pack());n.Decide(state,i==1||i==3);
            Assert(n.Stage==3&&n.Ending==i&&n.Cue==23+i&&state.Get(pixel).Love>0,"story branch");
            endings.Marks|=n.Marks;
        }
        Assert(endings.Collected==5,"all endings");
        for(int path=0;path<5;path++){
            d.Book.Reset(DateTime.Now);
            d.soft.Stats.Change(path==1?24:0,path==4?60:0,path==2?39:0,path==3?76:0);
            using(var card=new Night(d)){
                card.Act(1);card.Act(3);card.Act(path>=2?4:3);card.Act(path==1||path==3?4:3);
                Assert(d.Book.Extras.Plot.Ending==path&&d.Book.Extras.Plot.Stage==3,"five panel routes");
            }
        }
        log.Add("V5 养成、图鉴及衣橱迁移，语音偏好和分支续读，四种序章及五个结局通过。160 条日语音频均加载通过，未外放。");
        d.Book.Reset(DateTime.Now);d.soft.Wear(1);d.px.Wear(2);
        d.soft.Stats.Change(18,58,38,58);
        using(var panel=new Night(d)){
            string question,reply;
            if(d.Config.CanChat){
            var clock=Stopwatch.StartNew();
            question="我今天有点累，可以陪我看一会儿月亮吗？";
            reply=panel.Trial(question);
            log.Add("本地夜话第一轮  "+clock.ElapsedMilliseconds+" ms  /  "+question+"  /  "+reply);
            Assert(panel.HasWorker,"worker launched");
            panel.CaptureCard(Path.Combine(work,"talk.png"));
            clock.Restart();question="那你想给月亮起什么名字？";
            reply=panel.Trial(question);
            log.Add("本地夜话第二轮  "+clock.ElapsedMilliseconds+" ms  /  "+question+"  /  "+reply);
            panel.Act(14);panel.Act(15);panel.Act(12);Assert(!panel.HasWorker,"clear chat worker");
            }else{
                panel.CaptureCard(Path.Combine(work,"talk-lite.png"));
                panel.Act(13);
                Assert(!panel.HasWorker,"Lite must not start a worker");
                panel.Act(0);
                log.Add("未安装模型，仍可进入剧情、互动与试听。无后台推理、无自动下载。");
            }
            panel.Act(1);panel.Act(3);Assert(d.Book.Extras.Plot.Opening==2,"react to jealousy");
            panel.CaptureCard(Path.Combine(work,"door.png"));
            panel.Act(4);panel.Act(3);Assert(d.Book.Extras.Plot.Ending==4,"secret ending");
            panel.CaptureCard(Path.Combine(work,"keys.png"));
            panel.Act(2);Assert(!d.Book.Extras.Voice,"mute");panel.Act(2);Assert(d.Book.Extras.Voice,"unmute");
            panel.Act(3);Assert(d.Book.Extras.Plot.Stage==0,"replay");
            panel.Act(0);panel.Act(11);
            if(d.Config.CanChat){question="你现在穿的什么衣服？";reply=panel.Trial(question);
            log.Add("切换到像素版  /  "+question+"  /  "+reply);}
            panel.Dispose();Assert(!panel.HasWorker,"close chat unload");
        }
        d.Book.Reset(DateTime.Now);
        log.Add("剧情选择、重玩和语音开关通过。剧情画面与换装数据为演示存档。");
    }
    static void Check(string work){
        var log=new List<string>();
        using(var demo=new Duo(true)){
            foreach(var p in new Companion[]{demo.soft,demo.px}){
                Assert(!p.Visible,"window should stay hidden");
                foreach(int size in new int[]{96,192,288,384,192}){
                    p.ChangeSize(size);p.Render(true);
                    Assert(p.Edge==size && p.Handle!=IntPtr.Zero,"size/handle");
                }
                p.Tap();Assert(p.ActiveMotion && !p.Napping,"click toast");
                p.Tap();Assert(p.Napping,"double click rest");
                p.Tap();p.Tap();Assert(!p.Napping,"double click stand");
                using(var menu=demo.MenuFor(p)){
                    foreach(ToolStripItem item in menu.Items){
                        if(item.Text=="坐下休息"){item.PerformClick();Assert(p.Napping,"menu sit");p.Rest();}
                        if(item.Text=="偶尔走动"){item.PerformClick();Assert(!p.Roam,"menu roam");}
                    }
                }
                Assert(!p.Visible,"window shown unexpectedly");
                log.Add(p.Text+"    96, 192, 288, 384 px  |  透明窗口合成、单击、双击、休息和走动菜单通过");
            }
            var box=new Rectangle(0,0,1920,1080);
            demo.soft.Base=new Point(1350,850);demo.px.Base=new Point(1550,850);
            Assert(demo.soft.SafeStep(80,demo.px,box)==8,"close right");
            Assert(demo.px.SafeStep(-80,demo.soft,box)==-8,"close left");
            Assert(demo.px.SafeStep(80,demo.soft,box)==80,"free side");
            demo.px.Base=new Point(1810,850);
            Assert(demo.px.SafeStep(80,demo.soft,box)==14,"edge");
            demo.px.Base=new Point(1550,540);
            Assert(demo.soft.SafeStep(80,demo.px,box)==80,"other height");
            demo.px.Base=new Point(1550,850);demo.px.ShownByUser=false;
            Assert(demo.soft.SafeStep(80,demo.px,box)==80,"hidden");
            demo.px.ShownByUser=true;
            using(Icon testIcon=Icon.ExtractAssociatedIcon(Application.ExecutablePath))Assert(testIcon!=null,"tray icon");
            log.Add("自动跳动时的左右避让、屏幕边界、高度差、单人模式和图标读取通过");
            demo.soft.StopAction();demo.px.StopAction();demo.Forget();
            demo.React(demo.px,1000);
            Assert(demo.px.Current==Scene.Toast,"first tap");
            demo.React(demo.px,3200);
            Assert(demo.soft.Current==Scene.Jealous&&demo.px.Current==Scene.Answer,"rivalry: left");
            demo.React(demo.soft,5800);demo.React(demo.soft,9500);
            Assert(demo.px.Current==Scene.Jealous&&demo.soft.Current==Scene.Answer,"rivalry: right");
            demo.px.ShownByUser=false;demo.React(demo.soft,12000);demo.React(demo.soft,14300);
            Assert(demo.soft.Current==Scene.Encore,"single companion");
            demo.px.ShownByUser=true;demo.Forget();demo.Eerie=false;
            demo.React(demo.soft,15100);demo.React(demo.soft,17000);
            Assert(demo.soft.Current==Scene.Cuddle,"eerie switch");demo.Eerie=true;
            demo.soft.StopAction();demo.soft.Think(demo.Time+33000);
            Assert(demo.soft.Current==Scene.Forget,"idle stare");
            demo.soft.StopAction();demo.px.StopAction();demo.Forget();
            log.Add("双方争宠、单人模式、关闭自动反转、冷落后抬眼通过");
            foreach(var p in new Companion[]{demo.soft,demo.px}){
                int selected=0;
                using(var menu=demo.MenuFor(p)){
                    foreach(ToolStripItem item in menu.Items){
                        if(item.Text=="中文气泡"){item.PerformClick();Assert(!demo.Lines,"lines off");item.PerformClick();Assert(demo.Lines,"lines on");}
                        if(item.Text=="日常动作"||item.Text=="病娇动作"){
                            foreach(ToolStripMenuItem child in ((ToolStripMenuItem)item).DropDownItems){
                                child.PerformClick();Assert(p.ActiveMotion,child.Text);selected++;
                            }
                        }
                    }
                }
                Assert(selected==17,"menu count");
                Assert(!p.Visible,"no visible overlays");
            }
            string testpath=Path.Combine(work,"check-memory.txt");
            var first=new DateTime(2026,12,31,17,0,0);
            var diary=new Keepsake(testpath,first);diary.Reset(first);
            for(int i=0;i<3;i++)diary.Pat(true,first);
            diary.Pat(false,first);diary.Find(false,first);
            var later=new Keepsake(testpath,first.AddDays(1));
            Assert(later.TodayP==0&&later.BeforeP==3&&later.BeforeQ==1&&later.FoundQ==1&&later.Days==2,"rollover");
            Assert(later.Welcome(true)[0].Contains("1")&&later.Welcome(true)[1].Contains("3"),"factual count");
            later.Pat(false,first.AddDays(1));
            var next=new Keepsake(testpath,first.AddDays(8));
            Assert(next.Gap==7&&next.Days==3&&next.BeforeP==0&&next.TotalQ==2&&next.TotalP==3,"seven days");
            next.Reset(first);var clear=new Keepsake(testpath,first);
            Assert(clear.TotalQ==0&&clear.TotalP==0&&clear.FoundQ==0,"reset");
            log.Add("独立模拟记录通过，含跨年换日、次数回读、间隔 7 天、清空。没有使用正式存档");
            demo.soft.StopAction();demo.px.StopAction();demo.Forget();
            demo.soft.Tap(true);demo.soft.Tap(true);
            Assert(demo.Book.TotalQ==0&&demo.soft.Napping,"double-click should not count");demo.soft.Rest();
            demo.soft.Pat(false);demo.soft.Pat(false);demo.soft.Pat(false);
            Assert(demo.Book.TotalQ==3&&demo.px.Current==Scene.Watch,"jealous of strokes");
            demo.soft.StopAction();demo.px.StopAction();
            demo.px.Stroke(new Point(1510,700),demo.Time+1600);
            demo.px.Stroke(new Point(1590,700),demo.Time+1800);
            Assert(demo.Book.TotalP==1&&demo.px.Current==Scene.Pat,"head rub");
            demo.soft.StopAction();
            // Let the smoothed gaze settle regardless of the real cursor position at test start.
            for(int i=0;i<6;i++)demo.soft.Compose(demo.Time,new Point(100,250),false);
            var gaze1=demo.soft.Compose(demo.Time,new Point(100,250),false);
            var gaze2=demo.soft.Compose(demo.Time,new Point(2250,1100),false);
            Assert(gaze1.Look&&gaze1.EyeX<0&&gaze2.EyeX>gaze1.EyeX,"gaze");
            demo.px.Play(Scene.Pretend);
            var near=demo.px.Compose(demo.Time+2570,new Point(1550,739),false);
            var away=demo.px.Compose(demo.Time+2570,new Point(1,1),false);
            Assert(near.Pose==20&&away.Pose==21,"pretending");
            demo.soft.Play(Scene.Hug);
            Assert(demo.soft.Compose(demo.Time+1480,new Point(1300,742),false).Pose==18,"hug");
            var site=PeekSpot.Select(new Point(450,900),192,box,new Rectangle(260,180,1150,690),true);
            Assert(site.Window&&!site.Right,"window edge");
            var fb=PeekSpot.Select(new Point(1550,920),192,box,box,true);
            Assert(!fb.Window&&!fb.Right,"full screen fallback");
            var flow=FrameState.Idle();fb.Apply(ref flow,192,2900);
            Assert(flow.Travel>0&&flow.Clip<-.5,"peek");
            demo.soft.Found();Assert(demo.Book.FoundQ==1&&demo.soft.Current==Scene.Found,"found");
            demo.Tale();Assert(demo.soft.Current==Scene.Goddess&&demo.px.Current==Scene.Ghost,"tale");
            log.Add("眼神、划过摸头、双击排除、偏心反应、抱光标、装睡远近、躲藏边界和找到计数、旧存档剧情通过");
            CareChecks(demo,work,log);
            for(int dim=96;dim<=384;dim+=96)foreach(bool pix in new bool[]{false,true}){
                using(Art art=new Art(pix,dim))
                using(var target=new Bitmap(dim+2*Drawing.Pad(dim),dim+Drawing.Head(dim),PixelFormat.Format32bppPArgb))
                using(Graphics g=Graphics.FromImage(target)){
                    var ids=new HashSet<int>();
                    foreach(Scene seq in Enum.GetValues(typeof(Scene))){
                        for(int ms=0;ms<Motion.Length(seq);ms+=190){
                            var m=new Mood{Drink=seq==Scene.Sway?75:95,Love=95,Yan=88,Jealous=80,Key=true};
                            var f=(int)seq>=(int)Scene.Serve?Heartplay.Act(dim,seq,ms,ms,pix,m,Care.Moon,true):(int)seq>=(int)Scene.Pat?Playbook.Act(dim,seq,ms,ms,pix,false,3,null,true):Motion.Action(dim,seq,ms,0,false,false,false,ms,0);
                            Playbook.Personality(ref f,seq,ms,pix,true);
                            ids.Add(f.Pose);g.Clear(Color.Transparent);
                            Drawing.Draw(g,art,f,Drawing.Pad(dim),Drawing.Head(dim));
                            for(int x=0;x<target.Width;x+=4)
                                Assert(target.GetPixel(x,0).A<=6&&target.GetPixel(x,target.Height-1).A<=6,"top/bottom "+seq);
                            for(int y=0;y<target.Height;y+=4)
                                Assert(target.GetPixel(0,y).A<=6&&target.GetPixel(target.Width-1,y).A<=6,"sides "+seq);
                        }
                    }
                    foreach(int level in new int[]{0,25,51,73,97}){
                        var testMood=new Mood{Drink=level};
                        var f=Heartplay.Act(dim,Scene.Serve,3000,3000,pix,testMood,Care.Peach,true);
                        ids.Add(f.Pose);
                    }
                    Assert(ids.Count==40,"found "+ids.Count+" of 40 poses");
                }
            }
            log.Add("两套角色各 40 姿势，17 个独立动作菜单、中文气泡开关、四档尺寸的抽样边界通过");
            demo.soft.StopAction();demo.px.StopAction();
            var zone=new Rectangle(-1920,-30,1920,1010);
            var ledge=new Rectangle(-1680,430,1200,480);
            var rest=BorderRide.Seat(ledge,zone,192,96,184,false);
            Assert(rest.Y==464&&rest.X==-1576,"ledge");
            Assert(BorderRide.Seat(zone,zone,192,96,184,true).Y==975,"maximized");
            var endPoint=demo.soft.Goal(new Point(-1720,46),zone);
            Assert(zone.Contains(endPoint)&&endPoint.Y>=250,"negative origin");
            Point current=new Point(1490,894);
            for(int k=0;k<150;k++)current=BorderRide.Approach(current,endPoint,32);
            Assert(current==endPoint,"two monitors");
            demo.soft.Ride(2);demo.px.Ride(2);
            int screenCount=0;
            foreach(Screen monitor in Screen.AllScreens){
                Rectangle z=monitor.WorkingArea;
                foreach(int x in new[]{z.Left+8,z.Left+z.Width/2,z.Right-8}){
                    Point mouse=new Point(x,z.Top+200);var q=demo.soft.Goal(mouse,z);var p=demo.px.Goal(mouse,z);
                    Assert(z.Contains(q)&&z.Contains(p)&&Math.Abs(q.X-p.X)>=192,"two chasers");
                }
                screenCount++;
            }
            demo.soft.Ride(0);demo.px.Ride(0);Assert(!demo.soft.Riding&&!demo.px.Riding,"release");
            log.Add("窗口坐标、最大化回退、负坐标跨屏、跟随停止与两只避让通过，实机桌面工作区 "+screenCount+" 块");
            using(var closet=new Closet(demo)){
                closet.Act(5);Assert(demo.soft.Outfit==1&&demo.px.Outfit==0,"separate wardrobe");
                closet.Act(1);closet.Act(6);Assert(demo.px.Outfit==2&&demo.soft.Worn(9)==43&&demo.px.Worn(6)==50,"mapping");
                foreach(int id in new[]{0,1,2,3,5,7,8,9,10,11,12,13,24,25,26,27,28,33,35,36,37,48,49,51})demo.Discover(true,id);
                closet.Act(1);closet.CaptureCard(Path.Combine(work,"wardrobe.png"));closet.Act(3);closet.CaptureCard(Path.Combine(work,"album.png"));
                closet.Act(30);closet.Act(13);Assert(demo.px.Compose(demo.Time,Point.Empty,false).Pose==51,"page replay");
                demo.Discover(true,57);closet.Act(19);Assert(demo.px.Compose(demo.Time,Point.Empty,false).Pose==57,"final heart lock");
                var restored=Album.Read(demo.Book.Extras.Pack(),Keepsake.Version);
                Assert(restored.Has(true,51)&&restored.Style[0]==1&&restored.Style[1]==2&&!restored.Has(false,51),"album persist");
                foreach(var p in new[]{demo.soft,demo.px}){
                    foreach(int size in new[]{96,192,288,384,192}){
                        p.ChangeSize(size);
                        for(int i=40;i<58;i++){p.ShowPose(i);Assert(p.Compose(demo.Time,Point.Empty,false).Pose==i,"sprite");}
                    }
                    p.ReleaseRide();p.StopAction();
                }
            }
            var sample=Path.Combine(work,"legacy-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(sample);
            string original=Path.Combine(sample,Keepsake.FileName(4));
            var state=new PairState(PairState.Now);state.Pixel.Change(32,47,8,85);
            File.WriteAllText(original,"Xuner4|"+DateTime.Now.ToString("yyyyMMdd")+"|9|30|45|0|0|0|0|2|0|"+state.Pack());
            string unchanged=File.ReadAllText(original);var migrated=Keepsake.Desktop(sample,DateTime.Now);
            Assert(migrated.Imported&&migrated.TotalP==45&&migrated.State.Pixel.Key&&migrated.State.Pixel.Love==47,"prior care");
            migrated.Extras=demo.Book.Extras;migrated.Save();var again=Keepsake.Desktop(sample,DateTime.Now);
            Assert(!again.Imported&&again.Extras.Has(false,57)&&again.Extras.Has(false,51)&&again.Extras.Style[1]==2&&File.ReadAllText(original)==unchanged,"prior untouched");
            log.Add("双角色独立衣橱、图鉴跨页及重开、18 个新姿势四档尺寸、旧版养成只读迁移通过。预览使用演示存档");
            demo.Book.Reset(DateTime.Now);
            NovelChecks(demo,work,log,sample);
            Night.CheckV7(demo,work,log,sample);
            demo.Cheers();Assert(demo.soft.ActiveMotion && demo.px.ActiveMotion,"pair");
            demo.ExitThread();
            Assert(demo.Exiting && demo.soft.IsDisposed && demo.px.IsDisposed,"exit");
            log.Add("双人干杯和退出释放通过");
        }
        File.WriteAllLines(Path.Combine(work,"check-ok.txt"),log.ToArray(),System.Text.Encoding.UTF8);
    }
}
