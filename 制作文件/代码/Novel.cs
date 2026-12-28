using System.Collections.Generic;
using System;
using System.IO;
using System.Media;
using System.Reflection;
using System.Windows.Forms;
using System.Drawing;

sealed class Novel {
    public int Stage,Opening,Branch,Ending,Marks;
    public bool Pixel,Secret;
    public int Collected{get{int n=0;for(int i=0;i<5;i++)if((Marks&(1<<i))!=0)n++;return n;}}
    public string Pack(){return String.Join(".",new[]{Stage.ToString(),Opening.ToString(),Branch.ToString(),Ending.ToString(),Marks.ToString(),Pixel?"1":"0",Secret?"1":"0"});}
    public static Novel Read(string s){
        string[] a=s.Split('.');var values=new int[7];
        if(a.Length!=7)throw new FormatException();
        int[] max={3,3,1,4,31,1,1};
        for(int i=0;i<7;i++)if(!int.TryParse(a[i],out values[i])||values[i]<0||values[i]>max[i])throw new FormatException();
        return new Novel{Stage=values[0],Opening=values[1],Branch=values[2],Ending=values[3],Marks=values[4],Pixel=values[5]==1,Secret=values[6]==1};
    }
    public static readonly string[] Titles={"第三盏灯","守夜人","第一顺位","玻璃牢笼","双向钥匙"};
    public static readonly string[] Leads={
        "退出游戏的第十三秒，屏幕右下角亮起一盏小灯。灯下写着两个名字，开关却只有一个。",
        "她把酒杯贴在屏幕上。杯里映出两个桌面，其中一个，你从来没见过。",
        "她把你刚才点过的地方连成一颗心。心的正中间，却是另一个她的名字。",
        "她从袖口摸出一把小钥匙。钥匙上的齿痕，正好咬住了关机键的缺口。"
    };
    public static readonly string[] Endings={
        "她把两颗小灯泡拧在一起。你以为只会亮两盏，桌面上却多了一盏，下面写着「你」。",
        "屏幕暗下去时，她偷偷把自己的名字从值班表上擦掉。第二天再打开，她还坐在原处。",
        "她把一道粉色书签夹进你的存档。书签的正面是今天，背面已经盖好了明天的日期。",
        "钥匙转了一圈。门外那个你还在敲玻璃，门里的她已经把两只酒杯摆好了。",
        "钥匙一分为二。她把一半塞到你手里。屏幕两边，各有一扇能从里面打开的门。"
    };
    public string Heading{
        get{return Stage==3?Titles[Ending]:Stage==2?(Branch==0?"灯的另一边":Secret?"门后的人":"单人存档"):"关机后的第十三秒";}
    }
    public int Cue{
        get{
            if(Stage==0)return 30;
            if(Stage==1)return 16+Opening;
            if(Stage==2)return Branch==0?21:Secret?22:20;
            return 23+Ending;
        }
    }
    public string Narration{
        get{
            if(Stage==0)return "你已经关掉了游戏。第十三秒，桌面上忽然出现了第二个光标。它在空白处，慢慢画了一扇门。";
            if(Stage==1)return Leads[Opening];
            if(Stage==2)return Branch==0?"你把灯放回两扇窗之间。小小的影子从玻璃后探出头来，伸手拉住了她的袖口。":
                Secret?"她牵起你的手。门后站着另一个你，握着一把相同的钥匙。两只手同时向你伸来。":
                "她抬头确认了三次，才把另一个名字折进袖口。你发现她一直攥着一把看不见的钥匙。";
            return Endings[Ending];
        }
    }
    public string Option(bool second){
        if(Stage==0)return second?"先听她说":"走近那扇门";
        if(Stage==1)return second?"只带你走":"给她也留一盏灯";
        if(Stage==2)return Branch==0?(second?"留在门口等我":"牵着她一起回去"):(second?"把门锁上":Secret?"把钥匙分成两半":"明天先点你");
        return second?"再听一遍":"重走一次";
    }
    public void Begin(PairState pair,bool pixel){
        Pixel=pixel;Mood m=pair.Get(Pixel);
        Opening=m.Key?3:m.Jealous>=35?2:m.Drink>=20?1:0;
        Stage=1;Branch=0;Ending=0;Secret=m.Key||m.Love>=55||Collected>=2;
    }
    public void Decide(PairState pair,bool second){
        var me=pair.Get(Pixel);var other=pair.Get(!Pixel);
        if(Stage==1){
            Branch=second?1:0;Stage=2;
            if(second){me.Change(0,4,-8,8);other.Change(0,0,16,5);}
            else{me.Change(0,3,-10,-3);other.Change(0,3,-10,-3);}
        }else if(Stage==2){
            Ending=Branch==0?(second?1:0):(second?3:Secret?4:2);Stage=3;
            Marks|=1<<Ending;
            if(Ending==3)me.Change(0,4,5,16);
            else if(Ending==2)me.Change(0,6,-12,6);
            else if(Ending==1)me.Change(0,3,3,3);
            else{me.Change(0,6,-18,-10);other.Change(0,6,-18,-10);}
        }
    }
}

sealed class VoiceBox:IDisposable {
    public static readonly string[] Zh={"欢迎回来。等你好久啦。","怎么啦？我在听。","今天也辛苦啦。","再陪我一会儿嘛。","再摸一下，好不好？","干杯！只喝一口哦。","我才没醉呢。","你刚才看的是谁？","只看着我。约好了哦。","嗯，我也喜欢你。","晚安。梦里见。","听起来不错！","这件事要保密哦。","找到了。","水？好吧，听你的。","好啦，原谅你啦。","等一下。那盏灯，先别关。","杯底有两个月亮。你也看见了？","刚才，你先叫了她的名字。","备用钥匙，你还留着呀。","只带我走？真的？","她还在另一边等着呢。","门后怎么还有一个你？","我们三个，一起回家吧。","这次换我来等你。","明天也要第一个点我哦。","咔哒。现在，只有我们两个了。","灯就留着吧。你也有一把钥匙。","稍等一下，我去叫她。","听见了吗？是你的心跳。","第二个光标……自己动了。","你先休息。我在这里。","嗯，然后呢？","你慢慢讲，我有空。","原来是这样呀。","再说一点给我听。","我记住啦。","我也坐你旁边。","今天想聊点什么？","我在呀，叫我啦？","今天就歇一会儿吧。","辛苦了，给你抱抱。","不用勉强笑哦。","我就在这里陪你。","她有的，我也想要。","轮到我了吧？","哼，我才没吃醋。","多看我一眼嘛。","你的名字，我又写了一遍。","明天的你，也约好了哦。","那把钥匙，我还留着。","等多久，我都记得哦。","在梦里也要叫我哦。","灯关了也没关系。","就再多一分钟。","回来要先告诉我哦。","你再说一遍，好不好？","脸好烫，都是你害的。","我可当真了哦。","好喜欢现在这一刻。","一口就好，真的。","闻起来甜甜的。","杯子碰一下吧。","给你留了一半。","怎么有两个你呀？","摇摇晃晃的，好奇怪。","让我靠一下嘛。","这次真的喝不下啦。","嗯，就摸这里。","你的手好暖和。","别把头发弄乱哦。","再这样我要睡着啦。","凉凉的，舒服多了。","谢谢你照顾我。","好吧，和好啦。","约好了，下次不许偏心。","又被你发现了。","这次你来躲。","嘘，就我们两个知道。","说好了，拉钩。"};
    public static readonly int[] Poses={5,4,23,5,24,2,31,8,38,35,3,24,12,11,14,5,4,29,36,39,15,22,11,35,3,5,38,39,9,34,22,5,4,5,0,22,12,3,24,5,3,35,15,5,8,10,37,36,34,38,39,12,5,3,15,24,34,35,12,5,6,2,2,29,31,32,33,7,23,24,23,3,14,5,35,37,11,9,12,34};
    readonly Duo host;
    long next;
    SoundPlayer player;
    Stream stream;
    public bool Failed;
    public VoiceBox(Duo duo){host=duo;}
    public static Stream Resource(bool px,int index){return Assembly.GetExecutingAssembly().GetManifestResourceStream((px?"P":"Q")+index+".wav");}
    public void Play(bool px,int code,bool insist){
        if(host.Testing||host.Exiting||!host.Book.Extras.Voice||(!insist&&host.Time<next))return;
        try{
            Stop();stream=Resource(px,code);player=new SoundPlayer(stream);player.Load();player.Play();
            next=host.Time+Math.Max(2850,stream.Length*1000/48000+340);Failed=false;
        }catch(Exception){Failed=true;Stop();}
    }
    public void Stop(){if(player!=null){player.Stop();player.Dispose();player=null;}if(stream!=null){stream.Dispose();stream=null;}next=0;}
    public void Dispose(){Stop();}
    // The two characters have independent recent cue lists. Only explicit replay repeats exactly.
    readonly List<int>[] recent={new List<int>(),new List<int>()};
    readonly Dictionary<int,int>[] steps={new Dictionary<int,int>(),new Dictionary<int,int>()};
    int Pick(bool pixel,params int[] pool){
        int k=pixel?1:0,from;var h=recent[k];
        if(!steps[k].TryGetValue(pool[0],out from))from=pixel?1:0;
        int best=0,bestRank=Int32.MaxValue;
        for(int j=0;j<pool.Length;j++){
            int i=(from+j)%pool.Length,rank=h.LastIndexOf(pool[i]);
            if(rank<bestRank){bestRank=rank;best=i;}
            if(rank<0)break;
        }
        steps[k][pool[0]]=(best+1)%pool.Length;
        h.Add(pool[best]);if(h.Count>10)h.RemoveAt(0);return pool[best];
    }
    public int Greet(bool px){return Pick(px,0,39,38,37);}
    public int OnCare(bool px,Care a,Mood m){
        if(a==Care.Stroke)return Pick(px,4,68,69,70,71);
        if(a==Care.Play)return Pick(px,13,76,77);
        if(a==Care.Water)return Pick(px,14,72,73);
        if(a==Care.Comfort)return Pick(px,15,74,75,79);
        if(a==Care.Together)return Pick(px,62,5,63);
        if(m.Drink>=45)return Pick(px,6,64,65,66,67);
        return Pick(px,5,60,61,62,63);
    }
    static bool Has(string s,params string[] words){foreach(string w in words)if(s.Contains(w))return true;return false;}
    public int Reply(bool px,string user,string reply,Mood m){
        if(Has(user,"晚安","睡觉","困了","睡了"))return Pick(px,10,52,53,31);
        if(Has(user,"再见","要走","关机","退出","关掉","下线","先走","拜拜"))return Pick(px,3,54,55,51);
        if(Has(user,"伤心","难过","不开心","想哭","累","加班","辛苦","烦","委屈","安慰"))
            return Pick(px,2,40,41,42,43,31);
        if(Has(user,"秘密","保密","别告诉","约定"))return Pick(px,12,78,79,36);
        if(Has(user,"喜欢你","爱你","抱抱","想你","亲亲","可爱","真好看"))return Pick(px,9,56,57,58,59,29);
        if(Has(user,"不生气","原谅","哄你","对不起","和好","还生气"))return OnCare(px,Care.Comfort,m);
        if(Has(user,"摸头","摸摸","摸一下"))return OnCare(px,Care.Stroke,m);
        if(Has(user,"她了","另一个","给她","吃醋","嫉妒","别人","偏心"))return Pick(px,7,44,45,46,47,8);
        if(Has(user,"干杯","喝酒","杯酒","醉了","碰杯")||reply.Contains("干杯"))return OnCare(px,Care.Peach,m);
        if(Has(user,"一直陪","只属于","钥匙","锁起来","病娇","只看"))return Pick(px,8,48,49,50,51,29);
        if(Has(user,"你好","在吗","早安","我回来"))return Greet(px);
        if(m.Yan>=75)return Pick(px,8,48,49,50,51,29,35,37);
        if(m.Jealous>=40)return Pick(px,7,44,45,46,47,32,35);
        if(Has(reply,"好呀","当然","好哇","一起吧"))return Pick(px,11,59,37,79);
        return Pick(px,1,32,33,34,35,36,37,43);
    }

}

// Each line has an entrance, its actual pose and a listener response. No limb deformation.
static class ReplyAct {
    public static FrameState Frame(int code,bool second,int size,int outfit,long ms,bool quiet){
        FrameState f=FrameState.Idle();double t=Motion.Unit(ms/3350.0);
        bool dark=(code>=44&&code<=51)||code==7||code==8||code==18||code==22||code==26||code==30;
        int id=VoiceBox.Poses[code];int[] audience={4,22,3,5,5,2,8,37,36,8,3,24,4,5,14,35,22,4,4,39,36,17,22,35,3,37,36,35,9,4,15,3};
        if(second){
            id=ms<380?0:ms<680?4:code<audience.Length?audience[code]:dark?8:5;
            if(ms>2290&&code==26)id=15;
            if(ms>600&&ms<1800&&dark)f.Shiver=(ms-600)/1200.0;
            if(ms>580&&ms<1440&&(code==23||code==27))f.Cheer=(ms-580)/860.0;
            if(ms>500&&ms<980)f.Up=(int)Math.Round(size*.045*Motion.Arc((ms-500)/480.0));
        }else{
            if(ms<190)id=dark?10:22;
            else if(ms<380)id=dark?4:5;
            if(ms>2120&&code==26&&outfit==0)id=13;
            if(ms>2260&&code==18)id=8;
            if(code==30&&ms>2040)id=4;
            f.Dark=dark;
            f.Up=(int)Math.Round(size*.038*Motion.Arc(Math.Min(1,t*4.7)));
            if(dark)f.Pulse=t;else f.Cheer=t;
            if(!quiet&&ms>60)f.Line=VoiceBox.Zh[code];
        }
        bool prop=outfit==0;
        f.Pose=prop?id:Album.Costume(outfit,id);
        if(f.Pose>=40&&dark&&ms<190)f.Pose=Album.Costume(outfit,0);
        return f;
    }
}

sealed partial class Companion {
    long sayingUntil;
    int sayingCode;
    bool listener;
    bool Reciting{get{return host.Time<sayingUntil;}}
    public void Recite(int code,bool second=false){
        listener=second;
        if(!ShownByUser)Reveal();
        StopAction();Napping=false;tryUntil=0;
        sayingCode=code;sayingUntil=host.Time+3350;Render(true);
    }
    void Quote(ref FrameState f,long now){
        if(!Reciting||dragging||scene!=Scene.Idle)return;
        f=ReplyAct.Frame(sayingCode,listener,Edge,Outfit,now-sayingUntil+3350,false);
    }
}
