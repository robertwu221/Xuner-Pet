using System;
using System.IO;
using System.Globalization;
using System.Text;
using System.Windows.Forms;

// Private, portable, local counts. Never record cursor coordinates or information about other apps.
sealed class Keepsake {
    public readonly string PathName;
    public DateTime Day;
    public int TodayQ,TodayP,BeforeQ,BeforeP,TotalQ,TotalP,FoundQ,FoundP,Days;
    public int Gap;
    public PairState State=new PairState(PairState.Now);
    public bool Imported;
    public const int Version=7;
    public Album Extras=new Album();
    public static string FileName(int v){return "梵醺儿V"+v+"-互动记录.txt";}
    public static Keepsake Desktop(string root,DateTime now){
        string target=Path.Combine(root,FileName(Version));
        var book=new Keepsake(target,now);
        if(File.Exists(target))return book;
        for(int prev=Version-1;prev>=3;prev--){
            string local=Path.Combine(root,FileName(prev));
            string adjacent=Path.GetFullPath(Path.Combine(root,"..","梵醺儿-双款桌宠-V"+prev,FileName(prev)));
            string old=File.Exists(local)?local:adjacent;
            if(!File.Exists(old))continue;
            var v=new Keepsake(old,now,prev);
            if(v.Invalid||v.First)continue;
            book.Day=v.Day;book.Days=v.Days;book.TodayQ=v.TodayQ;book.TodayP=v.TodayP;
            book.BeforeQ=v.BeforeQ;book.BeforeP=v.BeforeP;book.TotalQ=v.TotalQ;book.TotalP=v.TotalP;
            book.FoundQ=v.FoundQ;book.FoundP=v.FoundP;book.Gap=v.Gap;book.First=false;book.Imported=true;
            if(prev==3)book.State.FromV3(v.TotalQ,v.TotalP);
            else {book.State=v.State;book.Extras=v.Extras;}
            break;
        }
        return book;
    }
    public bool First,SessionOnly,Invalid;
    static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
    static int Value(string s){
        int n;
        if(!Int32.TryParse(s,NumberStyles.None,Inv,out n)||n<0||n>1000000000)throw new FormatException();
        return n;
    }
    public Keepsake(string name,DateTime now,int version=Version){
        PathName=name;First=true;Day=now.Date;Days=1;
        if(name==null)return;
        try{
            if(!File.Exists(name))return;
            if(new FileInfo(name).Length>1024)throw new FormatException();
            string[] a=File.ReadAllText(name,Encoding.UTF8).Trim().Split('|');
            if(a.Length!=(version==3?11:version==4?12:13)||a[0]!=("Xuner"+version))throw new FormatException();
            DateTime last=DateTime.ParseExact(a[1],"yyyyMMdd",Inv);
            int[] values=new int[9];for(int i=0;i<9;i++)values[i]=Value(a[i+2]);
            if(version>3)State=PairState.Read(a[11],PairState.Now);
            if(version>=5)Extras=Album.Read(a[12],version);
            Day=last;Days=values[0];TotalQ=values[1];TotalP=values[2];
            TodayQ=values[3];TodayP=values[4];BeforeQ=values[5];BeforeP=values[6];
            FoundQ=values[7];FoundP=values[8];
            First=false;Gap=Math.Max(0,(now.Date-last).Days);Roll(now);
        }catch(Exception){Invalid=SessionOnly=true;}
    }
    public bool Roll(DateTime date){
        int elapsed=(date.Date-Day).Days;if(elapsed<=0)return false;
        BeforeQ=elapsed==1?TodayQ:0;BeforeP=elapsed==1?TodayP:0;
        TodayQ=TodayP=0;Day=date.Date;Days++;return true;
    }
    public void Save(){
        if(PathName==null||Invalid)return;
        string item=String.Join("|",new string[]{"Xuner"+Version,Day.ToString("yyyyMMdd",Inv),Days.ToString(Inv),
            TotalQ.ToString(Inv),TotalP.ToString(Inv),TodayQ.ToString(Inv),TodayP.ToString(Inv),
            BeforeQ.ToString(Inv),BeforeP.ToString(Inv),FoundQ.ToString(Inv),FoundP.ToString(Inv),State.Pack(),Extras.Pack()});
        string file=PathName+"."+Guid.NewGuid().ToString("N")+".part";
        try{
            File.WriteAllText(file,item,new UTF8Encoding(false));
            if(File.Exists(PathName))File.Replace(file,PathName,null);
            else File.Move(file,PathName);
            SessionOnly=false;
        }catch(Exception){
            SessionOnly=true;
            try{if(File.Exists(file))File.Delete(file);}catch(Exception){}
        }
    }
    public void Reset(DateTime now){
        Day=now.Date;Days=1;
        TodayQ=TodayP=BeforeQ=BeforeP=TotalQ=TotalP=FoundQ=FoundP=Gap=0;
        Invalid=false;First=true;Imported=false;Extras=new Album();State=new PairState(PairState.Now);Save();
    }
    public int Pat(bool pixel,DateTime now){
        Roll(now);if(pixel){TodayP++;TotalP++;}else{TodayQ++;TotalQ++;}
        Save();return pixel?TotalP:TotalQ;
    }
    public void Find(bool pixel,DateTime now){
        Roll(now);if(pixel)FoundP++;else FoundQ++;Save();
    }
    public string Note(){
        return "一起度过的第 "+Days+" 天\r\n\r\n"
            +"今日摸头        Q 版 "+TodayQ+" 次      像素版 "+TodayP+" 次\r\n"
            +"昨日摸头        Q 版 "+BeforeQ+" 次      像素版 "+BeforeP+" 次\r\n"
            +"累计摸头        Q 版 "+TotalQ+" 次      像素版 "+TotalP+" 次\r\n"
            +"捉迷藏找到    Q 版 "+FoundQ+" 次      像素版 "+FoundP+" 次\r\n\r\n"
            +"累计喂酒        Q 版 "+State.Girl.Cups+" 杯      像素版 "+State.Pixel.Cups+" 杯\r\n\r\n"
            +(SessionOnly?(Invalid?"已有记录无法读取，暂时只记本次，不会覆盖旧文件。":"当前目录无法保存，暂时只记本次。"):"手账保存在本机，包含养成、换装、收藏和剧情进度。")
            +"\r\n"+PathName;
    }
    public string[] Welcome(bool pixel){
        if(Imported)return pixel?new[]{"旧存档找到了。","次数都还在。"}:new[]{"还记得我吧？","今晚喝点什么？"};
        if(First)return pixel?new[]{"她叫我像素版。","你还记得我吗？"}:new[]{"欢迎回来！","摸摸我的头嘛。"};
        if(Gap>=7)return pixel?new[]{"离线了"+Gap+"天。","我还在存档里。"}:new[]{"你还记得我。","我就知道。"};
        if(Gap>=3)return pixel?new[]{"隔了"+Gap+"天。","我数过了。"}:new[]{"终于回来啦。","今天陪我好吗？"};
        if(Gap==1&&BeforeP!=BeforeQ){
            int me=pixel?BeforeP:BeforeQ,her=pixel?BeforeQ:BeforeP;
            if(pixel)return new[]{"昨天她"+her+"次。","我"+me+"次。"};
            return me<her?new[]{"昨天你偏心。","今天先摸我。"}:new[]{"昨天我赢了！","今天也选我吧。"};
        }
        if(TotalQ+TotalP>0)return pixel?new[]{"记录还在。","摸过我"+TotalP+"次。"}:new[]{"你回来啦！",TodayQ<TodayP?"今天轮到我了！":"还要再摸一下。"};
        return pixel?new[]{"又见面了。","我没被关掉。"}:new[]{"回来就好。","一起干杯吧！"};
    }
}
