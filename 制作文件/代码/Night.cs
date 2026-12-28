using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.IO;

sealed partial class Duo {
    Night chat;
    public VoiceBox Voice;
    public void TalkTo(Companion p,bool story){
        if(chat==null||chat.IsDisposed)chat=new Night(this);
        chat.Visit(p,story);
    }
    public void ModelPanel(Companion p){
        if(chat==null||chat.IsDisposed)chat=new Night(this);
        chat.OpenModels(p);
    }
    public void SwitchVoice(){
        Book.Extras.Voice=!Book.Extras.Voice;Book.Save();
        if(!Book.Extras.Voice)Voice.Stop();
        if(chat!=null&&!chat.IsDisposed)chat.Invalidate();
    }
    void EndChat(){if(chat!=null){chat.Dispose();chat=null;}}
}
sealed partial class Night:Deck {
    readonly Brain brain;
    readonly TextBox edit=new TextBox();
    sealed class ChatLog {
        public readonly List<string>[] Conversations={new List<string>(),new List<string>()};
        public readonly string[] Drafts={"",""};
        public readonly int[] Cues={0,0};
        public readonly List<int>[] Sounds={new List<int>(),new List<int>()};
    }
    // Local messages and drafts never enter an API request after a switch.
    readonly ChatLog localLog=new ChatLog();
    ChatLog log;
    List<string>[] conversations{get{return log.Conversations;}}
    string[] drafts{get{return log.Drafts;}}
    int[] cues{get{return log.Cues;}}
    List<int>[] voiceHistory{get{return log.Sounds;}}
    void SwitchLog(bool wasApi){
        if(!wasApi&&!host.Config.IsApi)return;
        drafts[index]=edit.Text;
        log=host.Config.IsApi?new ChatLog():localLog;
        previous=0;edit.Text=drafts[index];
    }
    int CurrentCue(){
        var h=voiceHistory[index];return previous<h.Count?h[h.Count-previous-1]:cues[index];
    }
    int previous;
    bool story,busy;
    volatile bool shutdown;
    long activity;
    string problem="";
    Font fieldFont;
    Novel plot{get{return host.Book.Extras.Plot;}}
    int index{get{return who.Pixel?1:0;}}
    List<string> history{get{return conversations[index];}}
    Companion lead{get{return plot.Stage==0?who:plot.Pixel?host.px:host.soft;}}
    public Night(Duo app):base(app,"梵·醺儿   /   夜话"){
        brain=new Brain(app.Config);log=app.Config.IsApi?new ChatLog():localLog;
        edit.BorderStyle=BorderStyle.None;edit.BackColor=cream;edit.ForeColor=ink;
        edit.MaxLength=96;edit.Multiline=false;edit.ShortcutsEnabled=true;edit.AccessibleName="对醺儿说句话";
        edit.KeyDown+=delegate(object sender,KeyEventArgs e){if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;Send();}};
        Controls.Add(edit);Zoomed();Relayout();
    }
    protected override void Zoomed(){
        var old=fieldFont;fieldFont=new Font("Microsoft YaHei UI",16f*scale,FontStyle.Regular,GraphicsUnit.Pixel);edit.Font=fieldFont;
        if(old!=null)old.Dispose();
        edit.SetBounds((int)(33*scale),(int)(486*scale),(int)(305*scale),(int)(28*scale));
    }
    public void Visit(Companion p,bool play){
        ExitVoice();models=false;
        if(busy&&who!=p){Open(who);return;}
        drafts[index]=edit.Text;who=p;previous=0;story=play;edit.Text=drafts[index];
        Open(p);
        if(story)Perform();
        else{edit.Focus();if(history.Count==0&&!busy){cues[index]=host.Voice.Greet(p.Pixel);host.Voice.Play(p.Pixel,cues[index],false);}}
    }
    public void Heartbeat(){
        Maintain(host.Time);
    }
    protected override void LayoutCard(){
        Hot(0,18,73,100,36);Hot(1,126,73,100,36);Hot(20,234,73,100,36);Hot(2,342,73,108,36);
        edit.Visible=!story&&!models&&!listen;
        if(listen){VoiceLayout();return;}
        if(models){LayoutModels();return;}
        if(story){
            Hot(3,18,461,210,50);Hot(4,240,461,210,50);
            Hot(5,327,132,107,31);
        }else{
            Hot(10,18,125,111,40);Hot(11,138,125,112,40);
            Hot(12,348,125,102,40);Hot(13,359,472,91,49);
            Hot(14,18,420,74,35);Hot(15,100,420,74,35);
            Hot(16,182,420,113,35);Hot(17,303,420,147,35);
        }
    }
    static void Wrap(Graphics g,string text,int x,int y,int width,int height,int size,Color color,bool bold){
        using(var font=new Font("Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
        using(var b=B(color))using(var f=new StringFormat{Alignment=StringAlignment.Near,LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter}){
            g.DrawString(text,font,b,new RectangleF(x,y,width,height),f);
        }
    }
    protected override void Body(Graphics g){
        Header(g,listen?"日语试听":models?"模型与资源":story?"存档里的门":"醺儿的夜话",listen?"两种音色   /   160 句":models?"V7.1   /   "+host.Config.Title:story?"解锁结局   "+plot.Collected+" / 5":busy?"她正在想…":!brain.Installed?"尚未启用聊天":host.Config.IsApi?(host.Config.Service.Local?"兼容接口  ·  本机":"兼容接口  ·  外部"):host.Config.Title+"  ·  "+(brain.Loaded?(brain.UsingGpu?"显卡":"CPU"):"待命"));
        ButtonAt(g,0,"自由聊天",!story&&!models&&!listen);ButtonAt(g,1,"分支剧情",story&&!models);
        ButtonAt(g,20,"模型设置",models);ButtonAt(g,2,host.Book.Extras.Voice?"日语语音  开":"日语语音  关",false,13);
        if(listen)PaintVoice(g);else if(models)PaintModels(g);else if(story)PaintStory(g);else PaintChat(g);
    }
    void Footer(Graphics g,string s){
        Box(g,plum,18,535,432,40,12,plum,0);
        if(host.Book.SessionOnly)s="手账暂时无法写入，本次剧情不会保存。";
        if(host.Voice.Failed&&host.Book.Extras.Voice)s="语音播放失败，请检查系统声音设置。";
        TextAt(g,s,22,534,424,40,13,cream,true,1);
    }
    void PaintChat(Graphics g){
        ButtonAt(g,10,"Q 版",!who.Pixel);ButtonAt(g,11,"像素版",who.Pixel);
        TextAt(g,who.Stats.Stage,252,125,94,39,14,pink,true,1);ButtonAt(g,12,"清空对话",false,13);
        int count=history.Count,slot=count-previous*2;
        string q=busy?edit.Text:slot>=2?history[slot-2]:"";
        string a=busy?(host.Config.IsApi?"正在等接口回复……":brain.Ready?"我在想你刚才说的话……":"正在本地加载模型，首次打开可能要等一会儿。"):slot>=2?history[slot-1]:who.Pixel?"存档里的我也醒着。今天想先跟谁说晚安？":"欢迎回来。要聊聊今天的事，还是听我藏起来的秘密？";
        if(!brain.Installed)a=host.Config.IsApi?"无法读取接口配置，请在「模型设置」中重新填写。":
            host.Config.IsCustom?"请选择可用的 GGUF 文件，并确认本机推理组件已安装。":
            File.Exists(ChatSettings.Server(false))?
            "点「模型设置」试试标准 2B。也能选择本机 GGUF，或连接你已经在用的模型服务。":
            "本机模型需要推理组件，请完整解压发行包。也可到「模型设置」连接兼容接口。";
        else if(problem.Length>0)a=problem;
        int cue=CurrentCue();
        Box(g,blush,18,180,432,66,14,blush,0);
        TextAt(g,"你",29,180,34,66,15,pink,true,1);
        Wrap(g,q.Length==0?"试试说「我今天有点累，陪我看看月亮吧」":q,69,184,364,58,14,ink,false);
        Box(g,cream,18,256,432,151,16,line,1.2f);
        Sprite(g,who,who.Worn(VoiceBox.Poses[busy?1:cue]),77,326,111);
        TextAt(g,who.Pixel?"像素醺儿":"梵·醺儿",134,265,160,25,14,pink,true,0);
        TextAt(g,count==0?"":((slot/2)+" / "+(count/2)),320,265,111,25,13,note,false,2);
        Wrap(g,a,134,290,300,110,a.Length>75?14:16,ink,false);
        ButtonAt(g,14,"上句",false,13);ButtonAt(g,15,"下句",false,13);
        ButtonAt(g,16,"重听这一句",false,13);ButtonAt(g,17,"陪我一会儿",false,13);
        Box(g,cream,18,472,330,49,12,pink,1.4f);
        ButtonAt(g,13,busy?"稍等":brain.Installed?"发送":"去设置",!busy,15);
        Footer(g,host.Config.IsApi&&host.Config.Service!=null?
          (host.Config.Service.Local?"本机接口   ·   ":"外部接口   ·   ")+host.Config.Service.Address.Authority:
          busy?"正在本机生成   ·   "+host.Config.Title+"   /   "+(brain.Fallback?"显卡不可用，已转 CPU":host.Config.Game?"游戏模式":host.Config.Accelerate?"显卡":"CPU"):
          (host.Book.Extras.Voice?"日语短句   ·   "+VoiceBox.Zh[cue]:"对话只在本次夜话中保留，每只各记最近四轮。"));
    }
    void PaintStory(Graphics g){
        var p=lead;
        bool dark=plot.Cue==26||plot.Cue==22||plot.Cue==18||plot.Cue==30;
        Color warm=Hex("FFD4AE");
        using(var path=Round(18,126,432,201,17))
        using(var wash=new LinearGradientBrush(new Rectangle(18,126,432,202),Hex(dark?"210F2C":"421F45"),Hex(dark?"7C153B":"A83757"),32f))g.FillPath(wash,path);
        using(var moon=B(Color.FromArgb(33,252,186,175)))g.FillEllipse(moon,35,159,150,150);
        using(var halo=new Pen(Color.FromArgb(93,255,202,165),1.4f)){g.DrawEllipse(halo,28,152,164,164);g.DrawEllipse(halo,37,161,146,146);}
        for(int k=0;k<6;k++){
            float x=k<3?41+45*k:53+58*(k-3),y=k<3?151+10*(k%2):304-4*(k%2);
            Dot(g,warm,x,y,k%2==1?3:1.8f);
        }
        int picture=VoiceBox.Poses[plot.Cue];
        picture=p.Worn(picture);
        Sprite(g,p,picture,110,230,169);
        TextAt(g,(plot.Stage==3?"结局   0"+(plot.Ending+1):"第 "+(plot.Stage+1)+" 幕"),197,133,121,28,13,warm,true,0);
        TextAt(g,plot.Heading,196,168,244,35,19,cream,true,0);
        Wrap(g,plot.Narration,197,202,237,109,15,cream,false);
        ButtonAt(g,5,"重听台词",false,12);
        Box(g,cream,18,338,432,74,12,line,1.2f);
        TextAt(g,p.Pixel?"像素醺儿":"梵·醺儿",31,344,198,24,13,pink,true,0);
        TextAt(g,VoiceBox.Zh[plot.Cue],30,367,403,35,17,ink,true,0);
        for(int i=0;i<5;i++){
            bool lit=(plot.Marks&(1<<i))!=0;
            Heart(g,40+i*28,436,8,lit?pink:Hex("E2C3C8"));
        }
        TextAt(g,"亲密 "+p.Stats.Love+"    嫉妒 "+p.Stats.Jealous+"    病娇 "+p.Stats.Yan,155,418,287,35,13,note,true,2);
        ButtonAt(g,3,plot.Option(false),true,15);ButtonAt(g,4,plot.Option(true),false,15);
        Footer(g,plot.Stage==3?(plot.Collected==5?"五个结局都亮了。门，留给你。":plot.Secret?"下一次，换个选择试试。":"亲密达到 55，或收集两个结局，再试试只带她走。"):
           plot.Stage==0?"剧情跟着心情变化，选择会改写两只的数值。":plot.Stage==1?"她们都会记住你给谁留了灯。":"手账自动保存。今晚的结局由你决定。");
    }
    void Perform(){
        var p=lead;
        p.Recite(plot.Cue);
        var peer=p.Pixel?host.soft:host.px;
        if(peer.ShownByUser&&!peer.Drinking&&!peer.Stats.Sleeping&&!peer.BusyMouse)
            peer.Recite(plot.Cue,true);
        host.Voice.Play(p.Pixel,plot.Cue,true);
    }
    public override void Act(int id){
        if(id==0||id==1||id==20)ExitVoice();
        if(id==2){
            host.SwitchVoice();previewStart=-1;
            if(host.Book.Extras.Voice){if(listen)VoiceAction(48);else host.Voice.Play((story&&!models?lead:who).Pixel,story&&!models?plot.Cue:CurrentCue(),true);}
        }
        else if(listen){VoiceAction(id);}
        else if(id==20){models=true;UpdateMeter();}
        else if(id<2){
            models=false;story=id==1;if(story)Perform();
        }else if(models){ChangeSetting(id);}
        else if(story){
            if(id==3||id==4){
                if(plot.Stage==0&&id==4){Perform();return;}
                if(plot.Stage==3&&id==3){plot.Stage=0;plot.Secret=false;}
                else if(plot.Stage==0)plot.Begin(host.Book.State,who.Pixel);
                else plot.Decide(host.Book.State,id==4);
                host.Book.Save();host.ChangeCard();
            }
            Perform();
        }else if(!busy){
            if(id==10||id==11){
                drafts[index]=edit.Text;who=id==10?host.soft:host.px;
                previous=0;edit.Text=drafts[index];problem="";
            }else if(id==12){
                history.Clear();voiceHistory[index].Clear();previous=0;problem="";edit.Clear();drafts[index]="";cues[index]=0;brain.Unload();
            }else if(id==13)Send();
            else if(id==14&&history.Count>2*(previous+1))previous++;
            else if(id==15&&previous>0)previous--;
            else if(id==16){
                int cue=CurrentCue();
                who.Recite(cue);host.Voice.Play(who.Pixel,cue,true);
            }else if(id==17){edit.Text="陪我一会儿吧，今晚你想做什么？";Send();}
        }
        Relayout();if(!story&&!busy&&!models&&!listen)edit.Focus();
    }
    void Send(){
        string question=edit.Text.Trim();
        if(listen||models||story||busy)return;
        if(!brain.Installed){models=true;UpdateMeter();Relayout();Invalidate();return;}
        if(question.Length==0)return;
        previous=0;problem="";busy=true;edit.ReadOnly=true;activity=host.Time;
        var p=who;var mem=new List<string>(history);
        string direct=Dialogue.Direct(p.Pixel,p.Stats,p.Outfit,plot.Collected,question);
        string persona=Dialogue.Prompt(p.Pixel,p.Stats,p.Outfit,plot.Collected);
        Invalidate();
        var started=System.Diagnostics.Stopwatch.StartNew();
        Task.Run(delegate{
            string answer=null;string failure="";
            try{answer=direct??brain.Chat(persona,mem,question);}
            catch(ServiceError ex){failure=ex.Message;}
            catch(Exception ex){failure=host.Config.IsApi?"接口暂时无法使用。":ex.GetType().Name+" "+ex.Message;brain.Unload();}
            long ms=started.ElapsedMilliseconds;
            if(shutdown)return;
            try{BeginInvoke(new Action(delegate{
                if(shutdown||host.Exiting)return;
                busy=false;edit.ReadOnly=false;activity=host.Time;
                int ix=p.Pixel?1:0;
                if(answer==null){
                    problem=host.Config.IsApi?failure:host.Testing&&failure.Length>0?failure:
                        host.Config.IsCustom?"加载或生成失败。请确认 GGUF 与运行库兼容，或降低上下文长度后重试。":"本地模型暂时没有答复。请在「模型设置」切换到 CPU 或其他档位，再重发一次。";
                    message=host.Config.IsApi?"连接失败，请检查接口配置。":"启动或生成失败，请检查模型与运行库。";
                }else{
                    var h=conversations[ix];h.Add(question);h.Add(answer);
                    if(h.Count>8)h.RemoveRange(0,2);
                    if(direct==null)lastMs=ms;
                    message="";
                    cues[ix]=host.Voice.Reply(p.Pixel,question,answer,p.Stats);
                    var sounds=voiceHistory[ix];sounds.Add(cues[ix]);if(sounds.Count>4)sounds.RemoveAt(0);
                    if(who==p)edit.Clear();drafts[ix]="";
                    if(!story&&!listen&&who==p){p.Recite(cues[ix]);host.Voice.Play(p.Pixel,cues[ix],true);}
                }
                if(models)UpdateMeter();
                if(!story&&!models&&!listen)edit.Focus();Invalidate();
            }));}catch(InvalidOperationException){}
        });
    }
    internal string Trial(string sentence){
        if(!host.Testing)throw new InvalidOperationException();
        IntPtr pin=Handle;edit.Text=sentence;Send();
        for(int n=0;busy&&n<26000;n++){Application.DoEvents();System.Threading.Thread.Sleep(20);}
        if(busy||problem!=""||history.Count<2||history[history.Count-2]!=sentence)throw new InvalidOperationException("试聊未产生本地回复。"+problem);
        return history[history.Count-1];
    }
    internal void DrawPreview(Graphics g,int hover){over=hover;PaintDeck(g);}
    internal bool HasWorker{get{return brain.Loaded;}}
    protected override void Dispose(bool disposing){
        if(disposing&&!shutdown){shutdown=true;ExitVoice();brain.Dispose();foreach(var h in conversations)h.Clear();if(fieldFont!=null)fieldFont.Dispose();}
        base.Dispose(disposing);
    }
}
