using System;
using System.IO;
using System.Drawing;
using System.Collections.Generic;
using System.Threading;

sealed partial class Night {
    static void Reject(Action test){
        try{test();}catch(ArgumentException){return;}catch(InvalidDataException){return;}
        throw new InvalidOperationException("Expected input to be rejected");
    }
    static void CheckConnections(Duo d,string dir,List<string> report){
        string work=Path.Combine(dir,"settings-test");
        Directory.CreateDirectory(work);
        var config=new ChatSettings(work);
        string key=Guid.NewGuid().ToString("N"),ini=Path.Combine(work,ChatSettings.FileLabel);
        var api=new ChatEndpoint("http://127.0.0.1:11434/v1/","demo:latest",key);
        Check(api.Local&&api.Address.AbsolutePath=="/v1/chat/completions","base path");
        Check(new ChatEndpoint("http://[::1]:8080","test","").Local,"IPv6");
        Check(new ChatEndpoint("https://example.org/proxy/v1/chat/completions","test","").Address.AbsolutePath=="/proxy/v1/chat/completions","full URL");
        Reject(delegate{new ChatEndpoint("http://example.org/v1","m","");});
        Reject(delegate{new ChatEndpoint("http://127.0.0.1:8080/v1?key=secret","m","");});
        Reject(delegate{new ChatEndpoint("http://localhost:8080/v1","m","bad\nkey");});
        Reject(delegate{new ChatEndpoint("file:///models","m","");});
        Reject(delegate{new ChatEndpoint("http://localhost:8080/","","");});
        string path=Path.Combine(work,"路径 带 空格=1.gguf");
        File.WriteAllText(path,"invalid");
        Reject(delegate{ChatSettings.CheckGguf(path,3072);});
        Reject(delegate{ChatSettings.CheckGguf("relative.gguf",3072);});
        Reject(delegate{ChatSettings.CheckGguf(path,0);});
        config.Index=ChatSettings.Api;config.Service=api;config.Context=4096;config.Gguf=path;
        config.Save();
        string serialized=File.ReadAllText(ini);
        Check(!config.Unsaved&&!serialized.Contains(key)&&!serialized.Contains("127.0.0.1"),"no plaintext credential");
        var copy=new ChatSettings(work);
        Check(copy.IsApi&&copy.Service!=null&&copy.Service.Key==key&&copy.Service.Model==api.Model&&
              copy.Service.Address==api.Address&&copy.CanChat&&!copy.Accelerate,"service round trip");
        copy.Index=ChatSettings.Custom;copy.Save();
        copy=new ChatSettings(work);
        Check(copy.IsCustom&&copy.ModelPath==path&&copy.ContextSize==4096,"GGUF path / context");
        File.WriteAllText(ini,"model=api\r\nservice=invalid");
        var invalid=new ChatSettings(work);
        Check(invalid.IsApi&&!invalid.CanChat,"invalid endpoint must stay disconnected");
        File.WriteAllText(ini,"model=gguf\r\ncontext=99999999");
        invalid=new ChatSettings(work);
        Check(invalid.IsCustom&&!invalid.CanChat&&invalid.ContextSize==3072,"custom missing");
        int initial=d.Config.Index;
        try{
            using(var n=new Night(d)){
                n.Act(20);
                Check(n.rects[LocalFileButton].Bottom<n.rects[33].Top&&n.rects[ServiceButton].Bottom<n.rects[34].Top,
                      "button collision");
                n.history.Add("本机旧消息");n.history.Add("私有回答");n.edit.Text="私有草稿";
                n.ApplyModel(true,false,null,0,api);
                Check(n.history.Count==0&&n.edit.Text==""&&!n.rects.ContainsKey(33)&&!n.HasWorker,"API isolation");
                n.CaptureCard(Path.Combine(dir,"service.png"));
                n.Act(36);
                Check(n.history.Count==2&&n.edit.Text=="私有草稿"&&!d.Config.IsApi,"return to local");
                n.ApplyModel(true,true,null,0,null);
                Check(d.Config.Service==null,"forget service");
            }
            var sample=new ChatSettings(null);
            sample.Service=new ChatEndpoint("http://127.0.0.1:11434/v1","qwen:latest","");
            foreach(bool service in new[]{false,true}){
                using(var dialog=new ModelOptions(sample,service)){
                    dialog.Opacity=0;
                    dialog.StartPosition=System.Windows.Forms.FormStartPosition.Manual;
                    dialog.Location=new Point(-30000,-30000);
                    dialog.Show();dialog.PerformLayout();
                    using(var bmp=new Bitmap(dialog.Width,dialog.Height)){
                        dialog.DrawToBitmap(bmp,new Rectangle(Point.Empty,dialog.Size));
                        bmp.Save(Path.Combine(dir,service?"service-editor.png":"file-editor.png"),System.Drawing.Imaging.ImageFormat.Png);
                    }
                }
            }
            report.Add("V7.1 自选文件与上下文、接口地址、密钥加密回读、无效配置、按钮分区和聊天隔离通过。");
            var external=Environment.GetEnvironmentVariable("XUNER_TEST_GGUF");
            if(!String.IsNullOrEmpty(external)){
                var file=ChatSettings.CheckGguf(external,4096);
                using(var n=new Night(d)){
                    n.Act(20);n.ApplyModel(false,false,file,4096,null);
                    Check(d.Config.CanChat&&d.Config.ModelPath==file&&d.Config.ContextSize==4096,"external file");
                    n.Act(37);n.Trial("你好，一句话说说月亮。");
                    int pid=n.brain.Pid;
                    Check(pid>0&&n.brain.Ready,"custom CPU response");
                    n.Act(11);n.Trial("请跟我打个招呼。");
                    Check(n.brain.Pid==pid,"custom shared");
                    n.Act(20);n.ApplyModel(true,false,null,0,api);
                    Check(!n.HasWorker&&Stopped(pid),"custom worker stopped on API switch");
                    n.Act(36);n.ApplyModel(false,true,null,0,null);
                    Check(d.Config.Gguf==""&&File.Exists(file),"forget leaves original");
                }
                report.Add("自选 GGUF 实机试聊、4096 上下文、两只共享、切换接口释放进程和保留原文件通过。");
            }
            int port;
            if(Int32.TryParse(Environment.GetEnvironmentVariable("XUNER_TEST_SERVICE_PORT"),out port)&&port>0&&port<=65535){
                var endpoint=new ChatEndpoint("http://127.0.0.1:"+port+"/v1","xuner-test",Environment.GetEnvironmentVariable("XUNER_TEST_SERVICE_KEY"));
                CompatibleChat.Complete(endpoint,null,null,null,CancellationToken.None,true);
                using(var n=new Night(d)){
                    n.Act(20);n.ApplyModel(true,false,null,0,endpoint);n.Act(37);
                    n.Trial("今晚的月亮是什么颜色？");n.Trial("我们去哪里赏月呢？");
                    n.Act(11);n.Trial("现在你在做什么呀？");
                    Check(!n.HasWorker&&n.conversations[0].Count==4&&n.conversations[1].Count==2,"independent API turns");
                    n.Act(20);n.Maintain(n.activity+120001);
                    Check(d.Config.IsApi&&!n.HasWorker,"no idle management of API");
                }
                if(Environment.GetEnvironmentVariable("XUNER_TEST_FAILURES")=="1"){
                    foreach(string expected in new[]{"密钥","跳转","格式","文字"}){
                        try{
                            CompatibleChat.Complete(endpoint,null,null,null,CancellationToken.None,true);
                            throw new InvalidOperationException("Missing API error");
                        }catch(ServiceError ex){
                            Check(ex.Message.Contains(expected)&&!ex.Message.Contains("server-private-text"),"sanitized API error "+expected);
                        }
                    }
                }
                report.Add("兼容接口测试问候、两只各自的多轮对话、无附加进程及闲置行为通过。");
            }
        }finally{
            d.Config.Index=initial;d.Config.Service=null;d.Config.Gguf="";d.Config.Context=ChatSettings.DefaultContext;
        }
    }
}
