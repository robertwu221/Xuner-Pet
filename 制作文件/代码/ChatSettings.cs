using System;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Security.Cryptography;
using System.Net;

sealed class ChatSettings {
    public const string FileLabel="梵醺儿V7-运行偏好.ini";
    public static readonly string[] Titles={"轻量","标准","沉浸"};
    public static readonly string[] Labels={"1.5B","2B","4B"};
    public static readonly string[] Families={"Qwen2.5","Qwen3.5","Qwen3.5"};
    public static readonly string[] Weights={"qwen2.5-1.5b-instruct-q4_k_m.gguf","Qwen3.5-2B-Q4_K_M.gguf","Qwen3.5-4B-Q4_K_M.gguf"};
    public static readonly long[] Bytes={1117320736L,1280835840L,2740937888L};
    public static readonly string Root=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"本地对话");
    public static string Server(bool gpu){return Path.Combine(Root,gpu?"vulkan":"runtime","llama-server.exe");}
    public static bool HasModel(int i){
        if(i<0||i>2)return false;
        try{var f=new FileInfo(Path.Combine(Root,Weights[i]));return f.Exists&&f.Length==Bytes[i];}
        catch(Exception){return false;}
    }
    public static bool HasGpu{get{return File.Exists(Server(true))&&File.Exists(Path.Combine(Root,"vulkan","ggml-vulkan.dll"))&&File.Exists(Path.Combine(Environment.SystemDirectory,"vulkan-1.dll"));}}
    public const int Custom=3,Api=4,DefaultContext=3072,MinContext=1024,MaxContext=131072;
    public string Gguf="";
    public int Context=DefaultContext;
    public ChatEndpoint Service;
    public int Index=1;
    public bool GPU,Game,Unsaved;
    public bool IsApi{get{return Index==Api;}}
    public bool IsCustom{get{return Index==Custom;}}
    public bool CanChat{
        get{
            if(IsApi)return Service!=null;
            return (IsCustom?File.Exists(Gguf):HasModel(Index))&&File.Exists(Server(false));
        }
    }
    public string ModelPath{
        get{
            if(IsCustom)return Gguf;
            if(IsApi)throw new InvalidOperationException("接口无需本机模型文件。");
            return Path.Combine(Root,Weights[Index]);
        }
    }
    public int ContextSize{get{return IsCustom?Context:DefaultContext;}}
    readonly string file;
    public bool Accelerate{get{return !IsApi&&GPU&&!Game;}}
    public int Threads{get{return Math.Max(1,Math.Min(Game?2:6,Environment.ProcessorCount/2));}}
    public string Title{get{return IsApi?"兼容接口":IsCustom?"自选 GGUF":Titles[Index]+" "+Labels[Index];}}

    static string LocalPath(string path){
        path=(path??"").Trim();
        if(path.Length<8||path.Length>1024||!Char.IsLetter(path[0])||path[1]!=':'||
           (path[2]!='\\'&&path[2]!='/')||path.IndexOf(':',2)>=0||path.IndexOfAny(Path.GetInvalidPathChars())>=0||
           !path.EndsWith(".gguf",StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("请选择本机磁盘上的 .gguf 文件。");
        string full=Path.GetFullPath(path);
        if(new DriveInfo(Path.GetPathRoot(full)).DriveType==DriveType.Network)
            throw new ArgumentException("请选择本机磁盘上的模型。");
        return full;
    }
    public static string CheckGguf(string path,int context){
        if(context<MinContext||context>MaxContext)throw new ArgumentException("上下文长度应为 1024 到 131072。");
        string full=LocalPath(path);
        using(var stream=File.Open(full,FileMode.Open,FileAccess.Read,FileShare.Read))
        using(var reader=new BinaryReader(stream)){
            if(stream.Length<24||reader.ReadUInt32()!=0x46554747)
                throw new InvalidDataException("文件头不是 GGUF，请核对模型文件。");
        }
        return full;
    }
    public void UsePreset(){
        Index=1;
        foreach(int i in new[]{1,0,2})if(HasModel(i)){Index=i;break;}
    }
    public ChatSettings(string folder){
        if(folder!=null){
            file=Path.Combine(folder,FileLabel);
            try{
                if(File.Exists(file)&&new FileInfo(file).Length<32768)
                    foreach(var raw in File.ReadAllLines(file,Encoding.UTF8)){
                        string line=raw.Trim();
                        for(int i=0;i<Labels.Length;i++)if(line=="model="+Labels[i])Index=i;
                        if(line=="model=gguf")Index=Custom;
                        if(line=="model=api")Index=Api;
                        if(line=="backend=gpu")GPU=true;
                        if(line=="game=1")Game=true;
                        if(line.StartsWith("gguf=",StringComparison.Ordinal)){
                            try{Gguf=LocalPath(line.Substring(5));}catch(Exception){Gguf="";}
                        }
                        int n;
                        if(line.StartsWith("context=",StringComparison.Ordinal)&&Int32.TryParse(line.Substring(8),out n)&&n>=MinContext&&n<=MaxContext)Context=n;
                        if(line.StartsWith("service=",StringComparison.Ordinal)){
                            try{Service=ChatEndpoint.Restore(line.Substring(8));}catch(Exception){Service=null;}
                        }
                    }
            }catch(Exception){Unsaved=true;}
        }
        // A missing external file or an unopenable profile must never route chat elsewhere.
        if(!IsApi&&!IsCustom&&!HasModel(Index))UsePreset();
    }
    public void Save(){
        if(file==null)return;
        string tmp=file+"."+Guid.NewGuid().ToString("N")+".part";
        try{
            var lines=new List<string>{"model="+(IsApi?"api":IsCustom?"gguf":Labels[Index]),"backend="+(GPU?"gpu":"cpu"),"game="+(Game?"1":"0")};
            if(Gguf.Length!=0){lines.Add("gguf="+LocalPath(Gguf));lines.Add("context="+Context.ToString(CultureInfo.InvariantCulture));}
            if(Service!=null)lines.Add("service="+Service.Protect());
            File.WriteAllLines(tmp,lines.ToArray(),new UTF8Encoding(false));
            if(File.Exists(file))File.Replace(tmp,file,null);else File.Move(tmp,file);
            Unsaved=false;
        }catch(Exception){
            Unsaved=true;try{if(File.Exists(tmp))File.Delete(tmp);}catch(Exception){}
        }
    }
}

// Protect URL, model and bearer key together. Editing an INI cannot redirect a saved key.
sealed class ChatEndpoint {
    public readonly Uri Address;
    public readonly string Model,Key;
    public readonly bool Local;
    public ChatEndpoint(string address,string model,string key){
        Uri uri;
        string raw=(address??"").Trim();
        if(raw.Length>2048||raw.IndexOfAny(new[]{'\r','\n','\\','?','#','@'})>=0||
           !Uri.TryCreate(raw,UriKind.Absolute,out uri)||uri.Host.Length==0||uri.UserInfo!=""||
           (uri.Scheme!="http"&&uri.Scheme!="https")||uri.Port<=0)
            throw new ArgumentException("请填写 HTTP(S) 服务地址，勿在网址中放入密钥或参数。");
        IPAddress ip;
        Local=uri.Host.Equals("localhost",StringComparison.OrdinalIgnoreCase)||
              (IPAddress.TryParse(uri.Host.Trim('[',']'),out ip)&&IPAddress.IsLoopback(ip));
        if(!Local&&uri.Scheme!="https")throw new ArgumentException("本机以外的服务请使用 HTTPS。");
        string endpoint=uri.AbsoluteUri.TrimEnd('/');
        if(!endpoint.EndsWith("/chat/completions",StringComparison.OrdinalIgnoreCase))
            endpoint+=uri.AbsolutePath=="/"?"/v1/chat/completions":"/chat/completions";
        Address=new Uri(endpoint);
        Model=(model??"").Trim();Key=(key??"").Trim();
        if(Model.Length==0||Model.Length>256||Model.IndexOfAny(new[]{'\r','\n','\0'})>=0)
            throw new ArgumentException("请填写服务实际提供的模型名。");
        if(Key.Length>4096)throw new ArgumentException("密钥长度超过限制。");
        foreach(char c in Key)if(c<'!'||c>'~')throw new ArgumentException("密钥不能含空格或控制字符。");
    }
    public string Protect(){
        byte[] plain=Encoding.UTF8.GetBytes(Address.AbsoluteUri+"\n"+Model+"\n"+Key);
        try{return Convert.ToBase64String(ProtectedData.Protect(plain,null,DataProtectionScope.CurrentUser));}
        finally{Array.Clear(plain,0,plain.Length);}
    }
    public static ChatEndpoint Restore(string encoded){
        byte[] plain=ProtectedData.Unprotect(Convert.FromBase64String(encoded),null,DataProtectionScope.CurrentUser);
        try{
            string[] fields=Encoding.UTF8.GetString(plain).Split('\n');
            if(fields.Length!=3)throw new InvalidDataException();
            return new ChatEndpoint(fields[0],fields[1],fields[2]);
        }finally{Array.Clear(plain,0,plain.Length);}
    }
}

// Dedicated GPU bytes are measured for our worker PID only, on demand.
// English counter path resolves on localized Windows. A missing counter means unknown.
static class GpuBytes {
    [DllImport("pdh.dll",CharSet=CharSet.Unicode)]static extern uint PdhOpenQueryW(string src,IntPtr user,out IntPtr query);
    [DllImport("pdh.dll",CharSet=CharSet.Unicode)]static extern uint PdhAddEnglishCounterW(IntPtr q,string name,IntPtr user,out IntPtr c);
    [DllImport("pdh.dll")]static extern uint PdhCollectQueryData(IntPtr q);
    [DllImport("pdh.dll")]static extern uint PdhCloseQuery(IntPtr q);
    [DllImport("pdh.dll",CharSet=CharSet.Unicode)]static extern uint PdhGetFormattedCounterArrayW(IntPtr c,uint fmt,ref uint size,out uint count,IntPtr buf);
    [StructLayout(LayoutKind.Sequential)]
    struct Item{public IntPtr Name;public uint Status;public long Bytes;}
    public static long Read(int pid){
        if(pid<=0||IntPtr.Size!=8)return -1;
        IntPtr q=IntPtr.Zero,buf=IntPtr.Zero,c;
        try{
            if(PdhOpenQueryW(null,IntPtr.Zero,out q)!=0)return -1;
            if(PdhAddEnglishCounterW(q,@"\GPU Process Memory(*)\Dedicated Usage",IntPtr.Zero,out c)!=0)return -1;
            if(PdhCollectQueryData(q)!=0)return -1;
            uint size=0,count;
            PdhGetFormattedCounterArrayW(c,0x400,ref size,out count,IntPtr.Zero);
            if(size<24||size>8388608)return -1;
            buf=Marshal.AllocHGlobal((int)size);
            if(PdhGetFormattedCounterArrayW(c,0x400,ref size,out count,buf)!=0)return -1;
            string prefix="pid_"+pid+"_";long total=0;bool found=false;
            int n=Marshal.SizeOf(typeof(Item));
            if(count>size/n)return -1;
            for(int i=0;i<count;i++){
                Item x=(Item)Marshal.PtrToStructure(IntPtr.Add(buf,i*n),typeof(Item));
                if(x.Status>1||x.Name==IntPtr.Zero||x.Bytes<0)continue;
                string id=Marshal.PtrToStringUni(x.Name);
                if(id.StartsWith(prefix,StringComparison.OrdinalIgnoreCase)){found=true;total+=x.Bytes;}
            }
            return found?total:-1;
        }catch(Exception){return -1;}
        finally{if(buf!=IntPtr.Zero)Marshal.FreeHGlobal(buf);if(q!=IntPtr.Zero)PdhCloseQuery(q);}
    }
}
