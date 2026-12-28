using System;

static class Heartplay {
    public static int Duration(Scene s){
        switch(s){
        case Scene.Serve:return 4460;
        case Scene.Watch:return 4710;
        case Scene.Bond:return 3700;
        case Scene.Quiet:return 3080;
        case Scene.Water:return 3240;
        case Scene.Sway:return 3500;
        case Scene.Vow:return 4660;
        case Scene.Share:return 3380;
        case Scene.Cupid:case Scene.Locket:return 13200;
        default:return 0;
        }
    }
    static void Tag(ref FrameState f,int pose,string line,bool dark=false){f.Pose=pose;f.Line=line;f.Dark=dark;}
    static double Wave(long t,int ms){return Math.Sin(2*Math.PI*t/ms);}
    static void Finish(ref FrameState f,int size,long t,long now){
        int id=f.Pose;
        if(id==29)f.Up=(int)Math.Round(size*.009*(1+Wave(t,410)));
        if(id==30)f.Nudge=(int)Math.Round(size*.015*Wave(t,1160));
        if(id==31){
            f.Nudge=(int)Math.Round(size*.055*Wave(t,1270));f.Up=(int)Math.Round(size*.012*(1+Wave(t,635)));
            f.Swirl=(t%1640)/1640.0;
        }
        if(id==32){f.Swirl=(t%1420)/1420.0;f.Nudge=(int)Math.Round(size*.014*Wave(t,890));}
        if(id==33){f.Nap=now%2550/2550.0;f.Up=(int)Math.Round(size*.005*(1+Wave(now,2380)));}
        if(id==34){f.Pulse=t%1550/1550.0;f.Nudge=(int)Math.Round(size*.013*Wave(t,1650));}
        if(id==35||id==24||id==2){f.Up=(int)Math.Round(size*.065*Motion.Arc((t%930)/930.0));f.Cheer=t%1480/1480.0;}
        if(id==36){f.Nudge=(int)Math.Round(size*.006*Wave(t,205));}
        if(id==37){f.Shiver=t%1100/1100.0;f.Up=(int)Math.Round(size*.012*Motion.Arc((t%540)/205.0));}
        if(id==38||id==39||id==11){
            f.Pulse=t%1030/1030.0;f.Dark=true;
            f.Pop=(id==39?.068:.032)+.011*Wave(t,1200);
        }
    }
    public static FrameState Act(int size,Scene scene,long t,long now,bool px,Mood m,Care care,bool eerie){
        var f=FrameState.Idle();
        if(t<0||t>=Duration(scene))return f;
        switch(scene){
        case Scene.Serve:
            if(t>=330&&t<2390){f.Flavor=(int)care+1;f.FlavorTime=(t-330)/2060.0;}
            if(t<250)f.Pose=22;
            else if(t<930)Tag(ref f,28,care==Care.Peach?"桃子味的！":care==Care.Rose?"玫瑰好香。":px?"月蚀，收到。":"这杯好漂亮。");
            else if(t<1170)f.Pose=6;
            else if(t<1990)Tag(ref f,29,"咕嘟……");
            else if(t<2450)f.Pose=30;
            else if(m.Level==4){
                if(t<2810)f.Pose=31;
                else if(t<3380)Tag(ref f,32,px?"暂停一下……":"我坐一会儿。");
                else Tag(ref f,33,px?"休眠中。":"呼……");
            }else if(m.Level==3)Tag(ref f,32,px?"画面重叠了。":"哪个才是你？");
            else if(m.Level==2)Tag(ref f,31,px?"坐标飘了。":"地板在跳舞！");
            else if(m.Level==1)Tag(ref f,30,px?"脸有点烫。":"才、才没醉。");
            else Tag(ref f,t<3730?30:1,px?"空杯，已记。":"一滴都不剩！");
            break;
        case Scene.Watch:
            if(t<730)f.Pose=4;
            else if(t<1880)Tag(ref f,37,m.Jealous<=28?"她先喝？":px?"又选她？":"我的呢？");
            else if(m.Yan>=75){
                if(t<2400)f.Pose=10;
                else if(t<3480)Tag(ref f,38,"你偏心。",true);
                else Tag(ref f,39,px?"钥匙在我这。":"只许陪我。",true);
            }else if(m.Jealous>=70)Tag(ref f,t<2380?10:38,px?"这次我来保管。":"我把心锁上了。",true);
            else if(m.Jealous>=45)Tag(ref f,36,px?"碎成两份了。":"你哄哄我嘛。");
            else if(m.Jealous>=20)Tag(ref f,37,px?"我看见了。":"哼，不理你。");
            else Tag(ref f,4,px?"我也看见了。":"轮到我了吗？");
            break;
        case Scene.Bond:
            if(t<520)f.Pose=23;
            else if(m.Love>=85){
                if(t<1700)Tag(ref f,34,px?"文件里有封信。":"这封信给你。");
                else Tag(ref f,35,px?"永远替你保存。":"明天也喜欢你。");
            }else if(m.Love>=55)Tag(ref f,35,px?"给你一颗心。":"最喜欢你了！");
            else if(m.Love>=25)Tag(ref f,34,px?"请签收。":"不许偷偷念！");
            else Tag(ref f,5,px?"再摸一下。":"嘿嘿。");
            break;
        case Scene.Water:
            if(t<550)f.Pose=19;
            else if(t<1340)Tag(ref f,1,"咕嘟……");
            else if(t<1960)f.Pose=22;
            else Tag(ref f,m.Level>=2?31:5,px?"清醒一些了。":"谢谢你的水。");
            break;
        case Scene.Quiet:
            if(m.Sleeping){f.Pose=33;break;}
            if(t<580)f.Pose=4;
            else if(t<1210)f.Pose=23;
            else Tag(ref f,m.Love>=55?35:5,px?"这次就算了。":"好啦，原谅你。");
            break;
        case Scene.Sway:
            if(m.Level==4)f.Pose=33;
            else if(m.Level==3)Tag(ref f,32,px?"想坐一下。":"晕乎乎的……");
            else if(m.Level==2)Tag(ref f,t<410?30:31,px?"桌面在转。":"扶我一下嘛。");
            else Tag(ref f,30,px?"微醺状态。":"脸好热呀。");
            break;
        case Scene.Vow:
            if(t<790)Tag(ref f,10,"……",true);
            else if(t<1930)Tag(ref f,11,px?"别点她了。":"要去哪儿？",true);
            else if(t<3180||!m.Key)Tag(ref f,38,px?"我锁住存档了。":"这颗心给你。",true);
            else Tag(ref f,39,px?"密钥在我手里。":"钥匙可没给你。",true);
            break;
        case Scene.Share:
            if(t<780)f.Pose=28;
            else if(t<2050)Tag(ref f,2,px?"两份，一样多。":"一起干杯！");
            else Tag(ref f,35,px?"存档同步。":"谁也不许落下。");
            break;
        case Scene.Locket:
            if(t<1710)Tag(ref f,34,"有封信给你。");
            else if(t<3380)f.Pose=5;
            else if(t<4950)Tag(ref f,38,"我把心锁好了。",true);
            else if(t<6700)f.Pose=22;
            else if(t<8460)Tag(ref f,36,"怎么在你那儿？");
            else if(t<10300)f.Pose=10;
            else if(t<11990)Tag(ref f,39,"那我这把呢？",true);
            else f.Pose=11;
            break;
        case Scene.Cupid:
            if(t<1710)f.Pose=4;
            else if(t<3350)Tag(ref f,37,"又是情书？");
            else if(t<4920)f.Pose=10;
            else if(t<6660)Tag(ref f,39,"钥匙在我这。",true);
            else if(t<8520)f.Pose=12;
            else if(t<10280)Tag(ref f,11,"我复制了一把。",true);
            else if(t<11970)f.Pose=38;
            else Tag(ref f,39,"嘘。备用的。",true);
            break;
        }
        Finish(ref f,size,t,now);
        return f;
    }
    public static Scene Auto(Mood m,bool eerie,int n,Scene fallback){
        if(m.Sleeping||m.Drink>=70)return Scene.Sway;
        if(eerie&&m.Yan>=75&&n%2==0)return Scene.Vow;
        if(eerie&&m.Jealous>=45&&n%2!=0)return Scene.Watch;
        if(m.Drink>=20&&(n%2==0||fallback==Scene.Dash))return Scene.Sway;
        if(m.Love>=25&&(n==0||n==3))return Scene.Bond;
        if(fallback==Scene.Sip||fallback==Scene.Dizzy)return m.Drink>=20?Scene.Sway:Scene.Cuddle;
        return fallback;
    }
    public static void Idle(ref FrameState f,int size,long t,Mood m,bool eerie){
        if(m.Sleeping)f.Pose=33;
        else if(m.Drink>=70)f.Pose=32;
        else if(f.Pose==0){
            if(eerie&&m.Yan>=75)f.Pose=38;
            else if(eerie&&m.Jealous>=45)f.Pose=37;
            else if(m.Drink>=45)f.Pose=31;
            else if(m.Drink>=20)f.Pose=30;
        }
        if(f.Pose>=28)Finish(ref f,size,t,t);
    }
}
