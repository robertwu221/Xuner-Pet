using System;
using System.Globalization;
using System.IO;

// Calendar counts still use local dates. Elapsed care time uses UTC so saved state can age offline.
enum Care { Peach, Rose, Moon, Water, Comfort, Together, Stroke, Play }
sealed class Mood {
    public int Drink,Love,Jealous,Yan,Cups;
    public bool Key;
    public bool Sleeping {get{return Drink>=90;}}
    public int Level {get{return Drink>=90?4:Drink>=70?3:Drink>=45?2:Drink>=20?1:0;}}
    public string Stage {get{return (new string[]{"清醒","微醺","摇摇晃晃","晕乎乎","醉倒了"})[Level];}}
    public string Bond {get{return Love>=85?"形影不离":Love>=55?"心意相通":Love>=25?"悄悄喜欢":"刚刚认识";}}
    public int RestPose(bool eerie){
        if(Drink>=90)return 33;
        if(Drink>=70)return 32;
        if(eerie&&Yan>=75)return 38;
        if(eerie&&Jealous>=45)return 36;
        if(Drink>=45)return 31;
        if(eerie&&Jealous>=20)return 37;
        if(Drink>=20)return 30;
        if(Love>=55)return 35;
        if(Love>=25)return 34;
        return 0;
    }
    public static int Clamp(int v){return Math.Max(0,Math.Min(100,v));}
    public void Change(int wine,int love,int envy,int obsession){
        Drink=Clamp(Drink+wine);Love=Clamp(Love+love);Jealous=Clamp(Jealous+envy);Yan=Clamp(Yan+obsession);
        Key|=Yan>=75;
    }
    public string Pack(){
        return String.Join(",",new string[]{Drink.ToString(),Love.ToString(),Jealous.ToString(),Yan.ToString(),Cups.ToString(),Key?"1":"0"});
    }
    public static Mood Parse(string s){
        var words=s.Split(',');if(words.Length!=6)throw new FormatException();
        int[] n=new int[6];
        for(int i=0;i<6;i++)if(!int.TryParse(words[i],NumberStyles.None,CultureInfo.InvariantCulture,out n[i])||
            n[i]<0||n[i]>(i==4?1000000000:i==5?1:100))throw new FormatException();
        return new Mood{Drink=n[0],Love=n[1],Jealous=n[2],Yan=n[3],Cups=n[4],Key=n[5]>0||n[3]>=75};
    }
}
sealed class PairState {
    public Mood Girl=new Mood(),Pixel=new Mood();
    public Mood Get(bool px){return px?Pixel:Girl;}
    // Each clock advances in whole units, preserving fractional time across frequent saves.
    long buzz,envy,urge;
    public PairState(long now){buzz=envy=urge=now;}
    public static long Now {get{return DateTime.UtcNow.Ticks/TimeSpan.TicksPerSecond;}}
    static int Elapsed(ref long stamp,long now,int period){
        if(now<stamp){stamp=now;return 0;}
        long steps=(now-stamp)/period;
        stamp+=steps*period;return (int)Math.Min(steps,100);
    }
    public bool Age(long now){
        int a=Elapsed(ref buzz,now,12),b=Elapsed(ref envy,now,60),c=Elapsed(ref urge,now,180);
        bool diff=(a>0&&(Girl.Drink>0||Pixel.Drink>0))||(b>0&&(Girl.Jealous>0||Pixel.Jealous>0))||(c>0&&(Girl.Yan>0||Pixel.Yan>0));
        if(diff){Girl.Change(-a,0,-b,-c);Pixel.Change(-a,0,-b,-c);}
        return diff;
    }
    public string Pack(){
        return String.Join("/",new string[]{buzz.ToString(),envy.ToString(),urge.ToString(),Girl.Pack(),Pixel.Pack()});
    }
    public static PairState Read(string s,long now){
        string[] f=s.Split('/');if(f.Length!=5)throw new FormatException();
        var pair=new PairState(0);
        if(!long.TryParse(f[0],out pair.buzz)||!long.TryParse(f[1],out pair.envy)||!long.TryParse(f[2],out pair.urge)||
           pair.buzz<0||pair.envy<0||pair.urge<0)throw new FormatException();
        pair.Girl=Mood.Parse(f[3]);pair.Pixel=Mood.Parse(f[4]);pair.Age(now);return pair;
    }
    public void FromV3(int q,int p){
        Girl.Love=Math.Min(24,q);Pixel.Love=Math.Min(24,p);
    }
    public static bool Wine(Care a){return a==Care.Peach||a==Care.Rose||a==Care.Moon;}
    public static int Amount(Care a){return a==Care.Peach?18:a==Care.Rose?32:a==Care.Moon?48:0;}
    public static readonly string[] Labels={"蜜桃酒","玫瑰酿","月蚀酒","递杯水","哄一哄","一起碰杯","摸摸头","捉迷藏"};
    // Calls for play/petting are only made on confirmed input. Acting menus never silently charge a drink.
    public bool Apply(bool px,Care a,bool witness){
        Mood me=Get(px),other=Get(!px);
        if(Wine(a)&&me.Sleeping)return false;
        int side=0;
        if(Wine(a)){
            me.Cups++;me.Change(Amount(a),a==Care.Peach?9:a==Care.Rose?7:5,-10,a==Care.Peach?2:a==Care.Rose?6:11);
            side=a==Care.Peach?20:a==Care.Rose?24:28;
        }else if(a==Care.Water)me.Change(-45,2,-6,-5);
        else if(a==Care.Comfort)me.Change(0,5,-38,-25);
        else if(a==Care.Together){
            Girl.Change(0,4,-20,-12);Pixel.Change(0,4,-20,-12);
        }else if(a==Care.Stroke){
            me.Change(0,6,-7,me.Love>=50?6:2);side=9;
        }else if(a==Care.Play){
            me.Change(0,9,-10,3);side=6;
        }
        if(side>0&&witness&&!other.Sleeping){
            int gain=side/2+(other.Jealous>=40?12:other.Jealous>=20?6:0)+(other.Love>=55?5:0);
            other.Change(0,0,side,gain);
        }
        return true;
    }
}