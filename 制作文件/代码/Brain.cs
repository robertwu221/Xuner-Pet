using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

// Only this private, short-lived worker is started, and only on the first message.
sealed class Brain : IDisposable {
    readonly ChatSettings settings;
    readonly CancellationTokenSource stop=new CancellationTokenSource();
    volatile bool gpu;
    volatile bool fallback;
    volatile bool ready;
    public Brain(ChatSettings config){settings=config;}
    public bool Fallback{get{return fallback;}}
    public bool UsingGpu{get{return gpu&&Loaded;}}
    public bool Ready{get{return ready&&Loaded;}}
    public int Pid {get{lock(gate){try{return Loaded?process.Id:0;}catch(Exception){return 0;}}}}
    public long Ram {get{lock(gate){try{if(!Loaded)return 0;process.Refresh();return process.WorkingSet64;}catch(Exception){return 0;}}}}
    public bool Installed {get{return settings.CanChat;}}
    readonly object gate=new object();
    Process process;
    IntPtr job;
    volatile bool closed;
    string url,secret;
    public bool Loaded{get{lock(gate){return process!=null&&!process.HasExited;}}}
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern IntPtr CreateJobObject(IntPtr a,string n);
    [DllImport("kernel32.dll")]static extern bool SetInformationJobObject(IntPtr j,int kind,IntPtr p,uint n);
    [DllImport("kernel32.dll")]static extern bool AssignProcessToJobObject(IntPtr j,IntPtr p);
    [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr h);
    // JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE cleans up our own subprocess on an abnormal exit.
    void BindJob(){
        job=CreateJobObject(IntPtr.Zero,null);
        if(job==IntPtr.Zero)return;
        int bytes=IntPtr.Size==8?144:112;var flags=Marshal.AllocHGlobal(bytes);
        try{
            Marshal.Copy(new byte[bytes],0,flags,bytes);Marshal.WriteInt32(flags,16,0x2000);
            if(!SetInformationJobObject(job,9,flags,(uint)bytes)||!AssignProcessToJobObject(job,process.Handle)){
                CloseHandle(job);job=IntPtr.Zero;
            }
        }finally{Marshal.FreeHGlobal(flags);}
    }
    void Launch(bool useGpu){
        lock(gate){
            if(closed)throw new ObjectDisposedException("Brain");
            if(Loaded&&gpu==useGpu&&ready)return;
            StopLocked();
            if(!Installed||useGpu&&!ChatSettings.HasGpu)throw new FileNotFoundException("本地对话组件不完整");
            string exe=ChatSettings.Server(useGpu),folder=Path.GetDirectoryName(exe);
            var socket=new TcpListener(IPAddress.Loopback,0);int port;
            try{socket.Start();port=((IPEndPoint)socket.LocalEndpoint).Port;}finally{socket.Stop();}
            secret=Guid.NewGuid().ToString("N");url="http://127.0.0.1:"+port;
            int threads=settings.Threads;
            string path=settings.IsCustom?ChatSettings.CheckGguf(settings.Gguf,settings.Context):settings.ModelPath;
            string arguments="--offline --no-webui --no-mmproj --cache-ram 0 --no-cache-prompt --no-warmup --jinja --reasoning off --chat-template-kwargs \"{\\\"enable_thinking\\\":false}\" --host 127.0.0.1 --port "+port+" --api-key "+secret+
               " -c "+settings.ContextSize+" -np 1 "+(useGpu?"--device Vulkan0 -ngl 99":"-ngl 0")+" -t "+threads+" -tb "+threads+" -m \""+path+"\"";
            var start=new ProcessStartInfo{
                FileName=exe,WorkingDirectory=folder,Arguments=arguments,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden,
                UseShellExecute=false,RedirectStandardError=true,RedirectStandardOutput=true
            };
            foreach(string key in new ArrayList(start.EnvironmentVariables.Keys))
                if(key.StartsWith("LLAMA_",StringComparison.OrdinalIgnoreCase)||key.StartsWith("GGML_",StringComparison.OrdinalIgnoreCase))start.EnvironmentVariables.Remove(key);
            gpu=useGpu;
            process=Process.Start(start);BindJob();
            if(settings.Game){try{process.PriorityClass=ProcessPriorityClass.BelowNormal;}catch(Exception){}}
            process.BeginErrorReadLine();process.BeginOutputReadLine();
        }
        var deadline=Stopwatch.StartNew();
        // Allow cold loads on external drives. A dead worker still fails immediately.
        while(!closed&&deadline.ElapsedMilliseconds<180000){
            if(!Loaded)throw new IOException("推理进程停止");
            try{if(Send("/health",null,800).Contains("ok")){ready=true;return;}}catch(WebException){}
            Thread.Sleep(80);
        }
        throw new IOException("本地模型启动超时");
    }
    void StopLocked(){
        ready=false;gpu=false;
        if(job!=IntPtr.Zero){CloseHandle(job);job=IntPtr.Zero;}
        if(process==null)return;
        try{if(!process.HasExited)process.Kill();process.WaitForExit(1500);}catch(Exception){}
        process.Dispose();process=null;
    }
    public void Unload(){lock(gate){StopLocked();fallback=false;}}
    public void Dispose(){
        lock(gate){if(closed)return;closed=true;StopLocked();}
        stop.Cancel();
        stop.Dispose();
    }
    string Send(string tail,string payload,int timeout){
        if(closed||!Loaded)throw new IOException("本地模型进程未启动");
        var h=(HttpWebRequest)WebRequest.Create(url+tail);
        h.Timeout=h.ReadWriteTimeout=timeout;h.AllowAutoRedirect=false;h.Proxy=null;h.KeepAlive=false;
        h.Headers[HttpRequestHeader.Authorization]="Bearer "+secret;
        h.ServicePoint.Expect100Continue=false;
        if(payload!=null){
            h.Method="POST";h.ContentType="application/json; charset=utf-8";
            byte[] data=Encoding.UTF8.GetBytes(payload);h.ContentLength=data.Length;
            using(var s=h.GetRequestStream())s.Write(data,0,data.Length);
        }
        try{
            using(var res=h.GetResponse())using(var s=res.GetResponseStream())using(var r=new StreamReader(s,Encoding.UTF8))return r.ReadToEnd();
        }catch(WebException e){if(e.Response!=null)e.Response.Dispose();throw;}
        finally{h.Abort();}
    }
    public string Chat(string system,List<string> turns,string question){
        if(closed)throw new ObjectDisposedException("Brain");
        if(settings.IsApi){
            // No implicit fallback and no ownership of the configured service.
            var service=settings.Service;
            if(service==null)throw new ServiceError("请在模型设置中重新配置接口。");
            var raw=CompatibleChat.Complete(service,system,turns,question,stop.Token,false);
            return Dialogue.CleanReply(raw,question,system);
        }
        bool prefer=settings.Accelerate&&!fallback;
        try{return Generate(system,turns,question,prefer);}
        catch(Exception){
            if(!prefer||closed)throw;
            lock(gate){StopLocked();fallback=true;}
            return Generate(system,turns,question,false);
        }
    }
    string Generate(string system,List<string> turns,string question,bool useGpu){
        Launch(useGpu);
        var json=new JavaScriptSerializer();var msgs=new List<object>();msgs.Add(new {role="system",content=system});
        for(int i=0;i<turns.Count;i++)msgs.Add(new {role=i%2==0?"user":"assistant",content=turns[i]});
        msgs.Add(new {role="user",content=question});
        string payload=json.Serialize(new {messages=msgs,temperature=.72,top_p=.88,repeat_penalty=1.09,max_tokens=120,stream=false,chat_template_kwargs=new {enable_thinking=false}});
        var root=json.Deserialize<Dictionary<string,object>>(Send("/v1/chat/completions",payload,65000));
        var choices=(ArrayList)root["choices"];
        var first=(Dictionary<string,object>)choices[0];
        var item=(Dictionary<string,object>)first["message"];
        string raw=item.ContainsKey("content")?item["content"] as string:null;
        if(first.ContainsKey("finish_reason")&&Convert.ToString(first["finish_reason"])=="length")raw="";
        return Dialogue.CleanReply(raw,question,system);
    }
    public static string Clean(string s,int max){
        if(String.IsNullOrWhiteSpace(s))return "";
        s=s.Replace('\r',' ').Replace('\n',' ').Trim();
        int n=Math.Min(max,s.Length);
        if(n>0&&Char.IsHighSurrogate(s[n-1]))n--;
        return n==s.Length?s:s.Substring(0,n)+"…";
    }
}
