using System;
using System.IO;
using System.Drawing;
using System.Text;
using System.Collections.Generic;
using System.Windows.Forms;

sealed partial class Duo{
    public void ListenTo(Companion p){
        if(chat==null||chat.IsDisposed)chat=new Night(this);
        chat.OpenVoice(p);
    }
}
sealed partial class Night {
    static readonly string[] Japanese={"おかえり。ずっと、待ってたよ。","どうしたの？ちゃんと聞いてるよ。","今日も一日、おつかれさま。","もう少しだけ、そばにいて。","ねえ、もう一回、なでて？","かんぱい！ひと口だけだよ。","べつに、酔ってないもん。","いま、だれを見てたの？","わたしだけ、見てて。約束だよ。","うん。わたしも、だいすき。","おやすみ。夢で会おうね。","それ、いいね！","このことは、ふたりの秘密だよ。","みーつけた。","お水？うん、わかった。","しょうがないなあ。許してあげる。","待って。そのあかり、まだ消さないで。","グラスの底に、月がふたつ。きみも、見えた？","さっき、あの子の名前を先に呼んだよね。","合いかぎ、まだ持っててくれたんだね。","わたしだけ、連れていくの？ほんとうに？","あの子、まだ向こうで待ってるよ。","ドアの向こうにも、きみがいるの？","三人で、いっしょに帰ろう。","今度は、わたしが待つ番だね。","あしたも、一番にわたしを選んでね。","カチッ。これで、ふたりきりだね。","あかりはつけておこう。きみの鍵も、あるから。","ちょっと待ってね。あの子を呼んでくる。","聞こえる？きみの心臓の音だよ。","ふたつめのカーソル、勝手に動いたよ。","ゆっくり休んで。わたし、ここにいるよ。","うん、それで？","ゆっくりでいいよ。時間あるから。","そっか、そうだったんだ。","もうちょっと聞かせて。","うん、覚えたよ。","隣に座るね。","今日は何のお話？","はーい、呼んだ？","今日はちょっと休もうよ。","頑張ったね。ぎゅってしよう。","無理に笑わなくていいよ。","ここで一緒にいるよ。","あの子と同じの、私も欲しいな。","今度は私の番だよね？","ふん、やきもちなんて焼いてないもん。","もう少し、こっち見て。","君の名前、また書いちゃった。","明日の君も、予約したよ。","あの鍵、まだ持ってるよ。","待った時間、全部覚えてるよ。","夢の中でも呼んでね。","明かりは消していいよ。","あと一分だけ。","戻ったら、私に教えてね。","ねえ、もう一回言って。","顔が熱い。君のせいだよ。","本気にしちゃうよ。","今、この瞬間が大好き。","一口だけ。ほんとだよ。","甘い香りがするね。","グラス、合わせようよ。","半分、残しておいたよ。","あれ、君が二人いる。","ふわふわする。変なの。","ちょっと寄りかかっていい？","今度こそ、もう飲めないよ。","うん、そこそこ。","君の手、あったかいね。","髪、くしゃくしゃにしないでね。","このまま寝ちゃうよ。","冷たくて、気持ちいい。","お世話してくれて、ありがとう。","じゃあ、仲直り。","約束だよ。今度はひいきしないでね。","また見つかっちゃった。","今度は君が隠れてね。","しーっ、二人だけの秘密だよ。","約束だよ。指切りしよう。"};
    static readonly string[] Sections={"日常","陪伴","吃醋","互动","剧情"};
    static readonly int[][] Tracks={
        new[]{0,1,11,32,33,34,35,36,37,38,39},
        new[]{2,3,9,10,31,40,41,42,43,52,53,54,55,56,57,58,59},
        new[]{7,8,12,29,44,45,46,47,48,49,50,51,78,79},
        new[]{4,5,6,13,14,15,28,60,61,62,63,64,65,66,67,68,69,70,71,72,73,74,75,76,77},
        new[]{30,16,17,18,19,20,21,22,23,24,25,26,27}
    };
    int section,track;
    bool listen,listenPixel;
    long previewStart=-1,waveTick;
    int duration;
    readonly float[] wave=new float[64];
    int Track{get{return Tracks[section][track];}}
    public void OpenVoice(Companion p){
        listenPixel=p.Pixel;listen=true;models=false;story=false;LoadWave();Open(who);
    }
    void VoiceLayout(){
        Hot(40,18,123,102,36);Hot(41,129,123,111,36);
        for(int i=0;i<5;i++)Hot(42+i,18+88*i,173,80,34);
        Hot(47,18,477,110,44);Hot(48,138,477,192,44);Hot(49,340,477,110,44);
    }
    void ExitVoice(){
        if(previewStart>=0){host.Voice.Stop();previewStart=-1;}
        listen=false;
    }
    void LoadWave(){
        if(previewStart>=0)host.Voice.Stop();
        previewStart=-1;Array.Clear(wave,0,wave.Length);
        using(var r=new BinaryReader(VoiceBox.Resource(listenPixel,Track))){
            r.BaseStream.Position=12;
            while(r.BaseStream.Position+8<=r.BaseStream.Length){
                var name=Encoding.ASCII.GetString(r.ReadBytes(4));int bytes=r.ReadInt32();
                if(bytes<0||bytes>r.BaseStream.Length-r.BaseStream.Position)break;
                if(name!="data"){r.BaseStream.Position+=bytes+(bytes&1);continue;}
                int samples=bytes/2;duration=samples/24;
                for(int i=0;i<samples;i++){
                    int col=(int)((long)i*wave.Length/samples);float a=r.ReadInt16()/32768f;
                    wave[col]+=a*a;
                }
                float high=.00001f;foreach(float f in wave)high=Math.Max(high,f);
                for(int i=0;i<wave.Length;i++)wave[i]=(float)Math.Pow(wave[i]/high,.33);
                break;
            }
        }
    }
    void VoiceAction(int id){
        if(id==40||id==41){listenPixel=id==41;LoadWave();return;}
        if(id>=42&&id<=46){section=id-42;track=0;LoadWave();return;}
        if(id<47||id>49)return;
        if(id==48&&previewStart>=0){host.Voice.Stop();previewStart=-1;return;}
        if(id!=48){
            int count=Tracks[section].Length;track=(track+count+(id==47?-1:1))%count;LoadWave();
        }
        if(!host.Book.Extras.Voice)return;
        host.Voice.Play(listenPixel,Track,true);if(!host.Voice.Failed)previewStart=host.Time;
    }
    void PaintVoice(Graphics g){
        var p=listenPixel?host.px:host.soft;
        ButtonAt(g,40,"Q 版",!listenPixel);ButtonAt(g,41,"像素版",listenPixel);
        TextAt(g,(track+1).ToString("00")+" / "+Tracks[section].Length+"   ·   "+(duration/1000.0).ToString("0.00")+" 秒",244,122,205,37,14,note,true,2);
        for(int i=0;i<5;i++)ButtonAt(g,42+i,Sections[i],section==i,14);
        Box(g,cream,18,221,432,240,16,line,1.3f);
        Box(g,blush,30,235,129,129,15,blush,0);
        float done=previewStart>=0?Math.Min(1f,(float)(host.Time-previewStart)/Math.Max(1,duration)):0;
        int y=299-(int)(Math.Sin(done*Math.PI*4)*4);
        Sprite(g,p,p.Worn(VoiceBox.Poses[Track]),94,y,118);
        TextAt(g,(listenPixel?"像素醺儿":"梵·醺儿")+"   /   "+Sections[section],170,235,266,26,14,pink,true,0);
        Wrap(g,VoiceBox.Zh[Track],170,263,259,90,18,ink,true);
        using(var f=new Font("Yu Gothic UI",15,FontStyle.Regular,GraphicsUnit.Pixel))
        using(var b=B(note))using(var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})
            g.DrawString(Japanese[Track],f,b,new RectangleF(29,363,410,51),fmt);
        for(int i=0;i<wave.Length;i++){
            float ht=3+25*wave[i];Color tone=i<wave.Length*done?pink:Hex("DDB8C6");
            Box(g,tone,43+i*6,433-ht/2,3.4f,ht,1.6f,tone,0);
        }
        ButtonAt(g,47,"上一句");ButtonAt(g,49,"下一句");
        ButtonAt(g,48,previewStart>=0?"停止播放":host.Book.Extras.Voice?"播放这句":"语音已关",true);
        Footer(g,!host.Book.Extras.Voice?"点上方「日语语音」打开声音。":section==4?"包含剧情与结局台词，试听不会推进剧情。":"每只 80 句   ·   翻页自动试听   ·   不消耗模型资源");
    }
    void VoiceTimer(long now){
        if(previewStart<0||now<waveTick)return;
        waveTick=now+37;
        if(now-previewStart>=duration)previewStart=-1;
        Invalidate();
    }
    internal static void VoiceTest(Duo d,string work){
        var seen=new HashSet<int>();
        using(var n=new Night(d)){
            n.Act(20);n.Act(38);
            Check(n.listen&&n.duration>500,"voice tab");
            for(int i=0;i<5;i++){
                n.Act(42+i);
                for(int j=0;j<Tracks[i].Length;j++){
                    Check(seen.Add(n.Track),"duplicate line");
                    foreach(int id in new[]{40,41}){
                        n.Act(id);Check(n.duration>300&&n.duration<8000&&Array.Exists(n.wave,x=>x>.5f),"sound data");
                    }
                    n.Act(49);
                }
                Check(n.track==0,"wraparound");
            }
            n.Act(44);n.Act(49);n.Act(49);n.Act(41);
            n.CaptureCard(Path.Combine(work,"voices.png"));
            Check(seen.Count==80&&!n.HasWorker,"voice coverage");
            n.Act(0);Check(!n.listen&&!n.models,"leave voice tab");
        }
    }
}