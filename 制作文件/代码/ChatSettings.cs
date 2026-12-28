using System;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;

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
    public bool CanChat{ get{return HasModel(Index)&&File.Exists(Server(false));} }
    public int Index=1;
    public bool GPU,Game,Unsaved;
    readonly string file;
    public bool Accelerate{get{return GPU&&!Game;}}
    public int Threads{get{return Math.Max(1,Math.Min(Game?2:6,Environment.ProcessorCount/2));}}
    public string Title{get{return Titles[Index]+" "+Labels[Index];}}
    public ChatSettings(string folder){
        if(folder!=null){
            file=Path.Combine(folder,FileLabel);
            try{
                if(File.Exists(file)&&new FileInfo(file).Length<512)
                    foreach(var raw in File.ReadAllLines(file,Encoding.UTF8)){
                        var line=raw.Trim();
                        for(int i=0;i<3;i++)if(line=="model="+Labels[i])Index=i;
                        if(line=="backend=gpu")GPU=true;
                        if(line=="game=1")Game=true;
                    }
            }catch(Exception){Unsaved=true;}
        }
        if(!HasModel(Index)){Index=1;foreach(int i in new[]{1,0,2})if(HasModel(i)){Index=i;break;}}
    }
    public void Save(){
        if(file==null)return;
        string tmp=file+"."+Guid.NewGuid().ToString("N")+".part";
        try{
            File.WriteAllLines(tmp,new[]{"model="+Labels[Index],"backend="+(GPU?"gpu":"cpu"),"game="+(Game?"1":"0")},new UTF8Encoding(false));
            if(File.Exists(file))File.Replace(tmp,file,null);else File.Move(tmp,file);
            Unsaved=false;
        }catch(Exception){
            Unsaved=true;try{if(File.Exists(tmp))File.Delete(tmp);}catch(Exception){}
        }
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
