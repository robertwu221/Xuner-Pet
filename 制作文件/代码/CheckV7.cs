using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;

sealed partial class Night {
    static void Check(bool value,string label){if(!value)throw new InvalidOperationException("V7 检查未通过 "+label);}
    static bool Stopped(int id){
        if(id==0)return true;
        try{using(var p=Process.GetProcessById(id)){return p.WaitForExit(2000);}}catch(ArgumentException){return true;}
    }
    static void ValidateImport(string folder,string original){
        string root=Path.Combine(folder,"migrate-V6");
        Directory.CreateDirectory(root);
        string f=Path.Combine(root,Keepsake.FileName(6));
        string old=File.ReadAllText(original).Replace("Xuner7|","Xuner6|");
        string[] data=old.Split('|');
        string[] extra=data[12].Split(',');
        extra[4]="0";extra[5]="2.1.1.3.19.1.1";data[12]=String.Join(",",extra);old=String.Join("|",data);
        File.WriteAllText(f,old);
        var t=Keepsake.Desktop(root,DateTime.Now);
        Check(t.Imported&&!t.Invalid&&t.TotalP==45&&t.Extras.Has(false,57)&&t.Extras.Style[1]==2&&t.State.Pixel.Key,"V6 import");
        Check(!t.Extras.Voice&&t.Extras.Plot.Marks==19&&t.Extras.Plot.Stage==2&&t.Extras.Plot.Pixel,"V6 voice & plot");
        t.Save();var again=Keepsake.Desktop(root,DateTime.Now);
        Check(!again.Invalid&&!again.Imported&&again.Extras.Pack()==t.Extras.Pack()&&File.ReadAllText(f)==old,"V7 roundtrip");
        var cfg=new ChatSettings(root);
        int initial=cfg.Index;Check(!cfg.Game&&!cfg.GPU,"defaults");
        cfg.Index=2;cfg.GPU=true;cfg.Game=true;cfg.Save();cfg=new ChatSettings(root);
        Check(!cfg.Unsaved&&cfg.Index==(ChatSettings.HasModel(2)?2:initial)&&cfg.Game&&cfg.GPU&&!cfg.Accelerate&&cfg.Threads<=2,"restore game");
        cfg.Game=false;Check(cfg.Accelerate,"restore GPU");
    }
    static void ValidateVoice(Duo d){
        Check(VoiceBox.Poses.Length==80&&VoiceBox.Zh.Length==80,"cue count");
        foreach(bool px in new[]{false,true}){
            for(int i=0;i<80;i++)foreach(bool listen in new[]{false,true})foreach(int time in new[]{80,820,1400,2400}){
                var frame=ReplyAct.Frame(i,listen,192,0,time,false);Check(frame.Pose>=0&&frame.Pose<58,"cue pose");
            }
            foreach(string q in new[]{"然后呢","我累了","我喜欢你","我把它给她了","晚安","我该走了"}){
                int last=-1;var seen=new HashSet<int>();
                for(int i=0;i<12;i++){int cue=d.Voice.Reply(px,q,"嗯",new Mood());Check(last!=cue,"cue repeat");seen.Add(cue);last=cue;}
                Check(seen.Count>=4,"voice pool");
            }
            foreach(Care a in new[]{Care.Peach,Care.Water,Care.Comfort,Care.Stroke,Care.Play}){
                int last=-1;for(int i=0;i<7;i++){int code=d.Voice.OnCare(px,a,new Mood());Check(code!=last,"interaction audio");last=code;}
            }
        }
    }
    static void ValidateWords(){
        var test=new Mood{Love=52,Drink=32,Jealous=45,Yan=14};
        string s=Dialogue.Prompt(true,test,2,0);
        Check(Dialogue.Direct(true,test,2,0,"你是哪个版本？穿的哪套衣服？只给两个名字。")=="像素版，绯红誓约","identity");
        Check(Dialogue.Direct(true,test,2,0,"我把一个窗口拖到副屏了。你能看到里面是什么吗？").Contains("看不到"),"screen");
        Check(Dialogue.Direct(false,test,2,0,"亲密度多少？").Contains("52"),"care data");
        string shortText=Dialogue.CleanReply("别走，再和我玩一局好不好？","只用一句话留住我，最多十个字，不许说“别走”。",s);
        Check(shortText.Length<=10&&!shortText.Contains("别走"),"length & ban");
        Check(Dialogue.CleanReply("**我**：好啦。（共43字）","你好",s).Contains("好啦"),"format");
        string json=Dialogue.CleanReply("{\"response\":\"答应我哦。\"}","你好",s);
        Check(json=="答应我哦。","JSON cleanup");
    }
    internal static void CheckV7(Duo d,string dir,List<string> log,string sample){
        ValidateImport(dir,Path.Combine(sample,Keepsake.FileName(7)));
        ValidateVoice(d);ValidateWords();VoiceTest(d,dir);
        log.Add("V6 合成存档迁移及原件不变、V7 再读、设置持久化、160 条语音试听、波形数据、80 组语音动作、情境防连播、状态直答和台词清理通过。");
        CheckConnections(d,dir,log);
        var config=d.Config;
        bool gpu=Environment.GetEnvironmentVariable("XUNER_TEST_GPU")=="1";
        d.Book.Extras.Style[1]=2;
        using(var n=new Night(d)){
            n.Act(20);Check(n.models&&!n.HasWorker,"cold");
            n.CaptureCard(Path.Combine(dir,"settings.png"));
            if(!config.CanChat){
                Check(!n.HasWorker,"lite no worker");
                log.Add("Lite 设置页与无模型启动通过。");
                return;
            }
            if(!ChatSettings.HasModel(0)||!ChatSettings.HasModel(1)||!ChatSettings.HasModel(2)){
                int id=config.Index;
                n.Act(30+id);n.Act(37);
                n.Trial("你好，给我讲一句关于月亮的故事。");
                int worker=n.brain.Pid;
                Check(worker>0&&n.brain.Ready&&!n.brain.UsingGpu,"CPU");
                n.Act(11);n.Trial("今天你在做什么？");
                Check(n.brain.Pid==worker,"shared engine");
                n.Act(20);n.Act(36);
                Check(!n.HasWorker&&Stopped(worker),"manual unload");
                n.Act(35);Check(config.Game&&config.Threads<=2,"game");
                n.Act(37);n.Trial("午后愉快！");
                worker=n.brain.Pid;
                n.Maintain(n.activity+120001);Check(!n.HasWorker&&Stopped(worker),"idle");
                n.Act(20);n.Act(35);
                if(gpu){
                    n.Act(34);n.Act(37);
                    n.Trial("你最喜欢的颜色是什么？");
                    Check(n.brain.UsingGpu&&n.brain.Ready,"GPU");
                    worker=n.brain.Pid;n.Act(20);n.Act(33);Check(Stopped(worker),"Vulkan stop");
                }
                log.Add("单模型 "+config.Title+"  CPU 试聊，双角色共享进程、手动释放、游戏模式与模拟闲置释放通过。"+(gpu?" Vulkan 试聊及退出通过。":""));
                return;
            }
            n.Act(37);n.Act(11);
            string res=n.Trial("你是哪个版本？穿的哪套衣服？");
            Check(res=="像素版，绯红誓约"&&!n.HasWorker,"zero-load identity");
            n.Act(10);
            string state=d.Book.State.Pack(),book=d.Book.Extras.Pack();
            long[] seen=(long[])d.Book.Extras.Seen.Clone();
            foreach(int i in new[]{1,0,2}){
                string before=d.Book.Extras.Pack();
                n.Act(20);n.Act(i+30);
                Check(d.Book.Extras.Pack()==before,"switch changed album");
                Check(config.Index==i&&!n.HasWorker&&n.conversations[1].Count==(i==1?2:4),"switch");
                n.Act(37);
                string answer=n.Trial("我给片子起名叫《月亮打烊》，你喜欢这个名字吗？");
                int pid=n.brain.Pid;
                Check(pid>0&&n.brain.Ready&&!n.brain.UsingGpu&&n.lastMs>=0,"CPU ready");
                long first=n.lastMs;
                string follow=n.Trial("那你还记得刚才的片名吗？只答片名。");
                Check(pid==n.brain.Pid,"no reload");
                log.Add("CPU "+config.Title+"  首句 "+first+" ms   次句 "+n.lastMs+" ms   内存 "+Amount(n.brain.Ram)+"  "+answer+"  /  "+follow);
                if(i==1){
                    int cue=n.CurrentCue();n.Act(14);Check(n.CurrentCue()==n.voiceHistory[0][0],"cue history");n.Act(15);Check(cue==n.CurrentCue(),"cue return");
                    n.Act(11);Check(n.history.Count==2&&n.CurrentCue()==n.voiceHistory[1][0],"separate histories");
                    n.Trial("哼，我把最后一杯蜜桃酒给另一个你了。");
                    Check(n.brain.Pid==pid&&n.conversations[0].Count==4,"shared engine");
                    n.CaptureCard(Path.Combine(dir,"pixel-chat.png"));
                    n.Act(10);
                }
                n.Act(20);n.CaptureCard(Path.Combine(dir,"cpu-"+i+".png"));
                int pairs=n.history.Count;
                if(i==2){n.Act(36);}else{n.Act(i==1?30:32);}
                Check(!n.HasWorker&&Stopped(pid)&&pairs==n.history.Count,"worker release and history");
            }
            Check(n.conversations[0].Count==8&&n.voiceHistory[0].Count==4,"four turns");
            n.Act(31);n.Act(35);Check(config.Game&&config.Threads<=2,"game");
            n.Act(37);
            n.Trial("再陪我说一句话吧。");
            n.Act(20);int gameId=n.brain.Pid;
            Check(!n.brain.UsingGpu&&gameId>0,"game CPU");
            using(var worker=Process.GetProcessById(gameId))Check(worker.PriorityClass==ProcessPriorityClass.BelowNormal,"game priority");
            n.CaptureCard(Path.Combine(dir,"game.png"));
            n.Maintain(n.activity+119999);Check(n.HasWorker,"early eviction");
            n.Maintain(n.activity+120001);Check(!n.HasWorker&&Stopped(gameId),"idle release");
            n.Act(35);Check(!config.Game,"game off");
            log.Add("双角色共享单进程，模型切换保留各自四轮、重听映射、释放进程、游戏模式 2 线程和低优先级、模拟跨过 120 秒卸载阈值通过。");
            if(gpu){
                Check(ChatSettings.HasGpu,"GPU package");
                n.Act(34);
                foreach(int i in new[]{1,2,0}){
                    n.Act(30+i);n.Act(37);
                    string a=n.Trial("我偷偷在冰箱里给你留了一杯蜜桃酒。");
                    Check(n.brain.UsingGpu&&!n.brain.Fallback&&n.brain.Ready,"GPU ready "+config.Title);
                    long first=n.lastMs;
                    string b=n.Trial("那你想怎么谢我呀？");
                    int pid=n.brain.Pid;
                    n.Act(20);
                    for(int k=0;k<130&&n.video<=0;k++){Application.DoEvents();System.Threading.Thread.Sleep(20);n.Heartbeat();}
                    n.CaptureCard(Path.Combine(dir,"gpu-"+i+".png"));
                    log.Add("GPU "+config.Title+"  首句 "+first+" ms   次句 "+n.lastMs+" ms   内存 "+Amount(n.brain.Ram)+"   显存 "+Amount(n.video)+"   "+a+"  /  "+b);
                    n.Act(35);Check(Stopped(pid)&&config.Game&&!config.Accelerate,"game releases GPU");n.Act(35);Check(config.Accelerate,"game restores mode");
                }
            }
            Check(d.Book.State.Pack()==state,"settings must not change care");
            var old=book.Split(',');var now=d.Book.Extras.Pack().Split(',');
            foreach(int fixedIndex in new[]{0,1,4,5})Check(old[fixedIndex]==now[fixedIndex],"outfit, voice and story");
            for(int ix=0;ix<2;ix++)Check((d.Book.Extras.Seen[ix]&seen[ix])==seen[ix],"unlocked poses lost");
            log.Add("试聊表情会自动加入图鉴。切档前后完整存档一致，本轮图鉴 "+old[2]+"/"+old[3]+" → "+now[2]+"/"+now[3]+"，未丢失解锁。");
            n.Act(31);n.Act(33);n.Act(37);
            n.Trial("给我留一盏小灯，好不好？");
            int lastPid=n.brain.Pid;
            n.Dispose();Check(Stopped(lastPid),"close process");
        }
        log.Add("关闭夜话进程退出、养成和剧情状态在所有切换操作中不变。");
    }
}
