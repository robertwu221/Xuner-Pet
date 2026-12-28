using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Threading.Tasks;
using System.Threading;

sealed partial class Night {
    bool models;
    long nextMeter,lastMs=-1,ram,video=-1,videoStamp;
    int gpuSample,gpuPid;
    string message="";
    static string Amount(long bytes){
        if(bytes<0)return "—";
        if(bytes==0)return "0 MB";
        if(bytes<1000000000)return (bytes/1000000d).ToString("0",CultureInfo.InvariantCulture)+" MB";
        return (bytes/1e9).ToString("0.00",CultureInfo.InvariantCulture)+" GB";
    }
    public void OpenModels(Companion p){
        if(!busy){drafts[index]=edit.Text;who=p;edit.Text=drafts[index];previous=0;}
        ExitVoice();models=true;UpdateMeter();Open(who);
    }
    void LayoutModels(){
        for(int i=0;i<3;i++)Hot(30+i,18+147*i,157,138,104);
        Hot(33,18,279,118,40);Hot(34,144,279,122,40);Hot(35,276,279,174,40);
        Hot(36,18,479,118,41);Hot(38,145,479,122,41);Hot(37,276,479,174,41);
    }
    void Maintain(long now){
        if(!busy&&now-activity>=120000&&brain.Loaded){
            brain.Unload();message="空闲两分钟，已释放模型。";Invalidate();
        }
        if(listen)VoiceTimer(now);
        if(models&&now>=nextMeter){UpdateMeter();Invalidate();}
    }
    void UpdateMeter(){
        nextMeter=host.Time+850;ram=brain.Ram;
        int id=brain.Pid;
        if(!brain.UsingGpu||id<=0){gpuPid=0;video=0;return;}
        if(id!=gpuPid){video=-1;gpuPid=id;videoStamp=0;}
        if(!brain.Ready||host.Time<videoStamp||Interlocked.CompareExchange(ref gpuSample,1,0)!=0)return;
        videoStamp=host.Time+2000;
        Task.Run(delegate{
            try{
                long value=GpuBytes.Read(id);
                if(!shutdown)BeginInvoke(new Action(delegate{
                    if(!shutdown&&gpuPid==id&&brain.Pid==id){video=value;if(models)Invalidate();}
                }));
            }catch(InvalidOperationException){}
            finally{Interlocked.Exchange(ref gpuSample,0);}
        });
    }
    void ChangeSetting(int id){
        var cfg=host.Config;
        if(id==38){listen=true;story=false;models=false;listenPixel=who.Pixel;LoadWave();return;}
        if(id==37){models=false;story=false;return;}
        if(busy){message="这句说完就可以切换。";return;}
        if(id==36){brain.Unload();message="已释放模型，对话还在。";UpdateMeter();return;}
        if(id<30||id>35)return;
        int prior=cfg.Index;bool game=cfg.Game,prefer=cfg.GPU;
        if(id<=32){
            if(!ChatSettings.HasModel(id-30)){
                if(host.Testing){message="尚未安装，点击可下载或导入。";return;}
                if(!System.IO.File.Exists(ChatSettings.Server(false))){message="未找到 CPU 组件。请完整解压发行包。";return;}
                using(var installer=new ModelInstaller(id-30)){
                    if(installer.ShowDialog(this)!=System.Windows.Forms.DialogResult.OK)return;
                }
                if(shutdown||host.Exiting||!ChatSettings.HasModel(id-30))return;
                message="已安装，发消息时加载。";
            }
            cfg.Index=id-30;
        }else if(id==35)cfg.Game=!cfg.Game;
        else{
            if(game){message="请先关闭游戏模式，再更换计算方式。";return;}
            if(id==34&&!ChatSettings.HasGpu){message="显卡组件不可用，请保持 CPU 模式。";return;}
            cfg.GPU=id==34;
        }
        if(prior==cfg.Index&&game==cfg.Game&&prefer==cfg.GPU&&!brain.Fallback){message="";return;}
        brain.Unload();lastMs=-1;problem="";cfg.Save();UpdateMeter();
        message=cfg.Unsaved?"仅本次生效，目录不可写。":cfg.Game?"游戏模式已开启，CPU 低优先级。":prior!=cfg.Index?"已切换到"+cfg.Title+"，聊天记录保留。":"设置已保存，下次提问时加载。";
    }
    void PaintModels(Graphics g){
        var cfg=host.Config;
        Color mint=Hex("26675B"),faint=Hex("FBECE7");
        bool live=brain.Loaded;
        string mode=cfg.Game?"游戏 · CPU":live?(brain.UsingGpu?"GPU":"CPU"):cfg.Accelerate?"GPU":"CPU";
        TextAt(g,"对话模型",19,118,150,33,17,ink,true,0);
        TextAt(g,"两只共享  /  按需加载",173,118,276,33,13,note,false,2);
        for(int i=0;i<3;i++){
            Rectangle r=rects[30+i];int x=r.Left;bool on=i==cfg.Index&&ChatSettings.HasModel(i);
            Color fg=on?cream:ink,tint=on?Hex("FFD9D8"):note;
            Box(g,on?plum:over==30+i?blush:cream,x,r.Y,r.Width,r.Height,15,on?plum:over==30+i?pink:line,1.3f);
            TextAt(g,ChatSettings.Titles[i],x+10,165,80,25,15,fg,true,0);
            if(on)Heart(g,x+115,177,7,Hex("FF94B5"));
            else using(var pen=new Pen(line,1.6f))g.DrawEllipse(pen,x+109,171,12,12);
            TextAt(g,ChatSettings.Labels[i],x+9,187,116,38,26,on?Hex("FFD2A8"):pink,true,0);
            string fn=ChatSettings.HasModel(i)?ChatSettings.Families[i]+"   "+(ChatSettings.Bytes[i]/1e9).ToString("0.00",CultureInfo.InvariantCulture)+" GB":"下载或导入  "+(ChatSettings.Bytes[i]/1e9).ToString("0.00",CultureInfo.InvariantCulture)+" GB";
            TextAt(g,fn,x+9,226,124,24,11.5f,tint,false,0);
        }
        ButtonAt(g,33,"CPU",!cfg.Accelerate);
        ButtonAt(g,34,"显卡加速",cfg.Accelerate);
        ButtonAt(g,35,cfg.Game?"游戏模式   开":"游戏模式   关",cfg.Game);
        string tip=cfg.Game?"CPU 仅用 "+cfg.Threads+" 线程，降低动画帧率。关闭后恢复原设置。":
            cfg.Accelerate?"Vulkan 显卡加速，运行失败会自动改用 CPU。":"CPU 最多 "+cfg.Threads+" 个推理线程，给游戏和剪辑留出显存。";
        if(brain.Fallback)tip="显卡加载失败，正在用 CPU。重新点显卡加速可重试。";
        TextAt(g,tip,18,321,432,35,13,brain.Fallback?pink:note,false,1);
        Box(g,cream,18,362,432,103,15,line,1.2f);
        var active=live?(brain.Ready?busy?"生成中":"已加载":"加载中"):"待命";
        Dot(g,live?mint:Hex("BC9DAB"),37,383,4);
        TextAt(g,"推理进程   /   "+mode+"   ·   "+active,46,369,241,27,13,live?mint:note,true,0);
        long seconds=Math.Max(0,120-(host.Time-activity)/1000);
        TextAt(g,live?(busy?"生成结束后计时":seconds+" 秒后释放"):brain.Installed?"发消息时加载":"未安装",281,369,153,27,12,note,false,2);
        string[] key={"内存","专用显存","上次整句"},value={Amount(ram),Amount(video),lastMs<0?"—":(lastMs/1000d).ToString("0.00",CultureInfo.InvariantCulture)+" 秒"};
        for(int i=0;i<3;i++){
            int x=23+i*141;if(i>0)using(var p=new Pen(faint,2))g.DrawLine(p,x,403,x,450);
            TextAt(g,key[i],x,399,140,21,12,note,false,1);
            TextAt(g,value[i],x,417,140,34,18,ink,true,1);
        }
        ButtonAt(g,36,"释放模型",false);
        ButtonAt(g,38,"日语试听",false);ButtonAt(g,37,"回到自由聊天   →",true);
        Footer(g,busy?"她正在回答，这一轮完成后可以切换。":cfg.Unsaved?"本次设置已生效，但未写入磁盘。":message!=""?message:
            (brain.Installed?"换档保留聊天和养成进度。关闭夜话会释放模型。":"点击上方卡片下载或导入模型。推荐标准 2B。"));
    }
}
