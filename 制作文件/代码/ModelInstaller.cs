using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

// Downloads start only after the user clicks Download. Only pinned GGUF data
// pass through this installer. The inference binaries are part of the ZIP.
internal static class ModelTransfer {
    internal static readonly string[] Sources={
        "https://huggingface.co/Qwen/Qwen2.5-1.5B-Instruct-GGUF/resolve/main/",
        "https://huggingface.co/unsloth/Qwen3.5-2B-GGUF/resolve/f6d5376be1edb4d416d56da11e5397a961aca8ae/",
        "https://huggingface.co/unsloth/Qwen3.5-4B-GGUF/resolve/e87f176479d0855a907a41277aca2f8ee7a09523/"
    };
    internal static readonly string[] Hashes={
        "6a1a2eb6d15622bf3c96857206351ba97e1af16c30d7a74ee38970e434e9407e",
        "aaf42c8b7c3cab2bf3d69c355048d4a0ee9973d48f16c731c0520ee914699223",
        "00fe7986ff5f6b463e62455821146049db6f9313603938a70800d1fb69ef11a4"
    };

    internal static void Receive(Stream input,string destination,long length,string digest,
                                 CancellationToken token,Action<int> report){
        string temp=destination+"."+Guid.NewGuid().ToString("N")+".partial";
        bool created=false;
        try{
            byte[] buf=new byte[512*1024];long total=0;int percent=-1;
            using(var sha=SHA256.Create())
            using(var output=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                created=true;
                for(;;){
                    token.ThrowIfCancellationRequested();
                    int n=input.Read(buf,0,buf.Length);
                    if(n==0)break;
                    total+=n;
                    if(total>length)throw new InvalidDataException("文件过大，请检查模型版本和量化格式。");
                    sha.TransformBlock(buf,0,n,null,0);
                    output.Write(buf,0,n);
                    int current=(int)(total*100/length);
                    if(current!=percent){percent=current;report(current);}
                }
                sha.TransformFinalBlock(new byte[0],0,0);
                string actual=BitConverter.ToString(sha.Hash).Replace("-","").ToLowerInvariant();
                if(total!=length||actual!=digest)
                    throw new InvalidDataException("文件不完整或 SHA-256 不符。请使用说明中指定的 Q4_K_M 文件。");
            }
            token.ThrowIfCancellationRequested();
            File.Move(temp,destination); // Do not replace a model another process just installed.
            created=false;
        }finally{
            if(created)try{File.Delete(temp);}catch(IOException){}catch(UnauthorizedAccessException){}
        }
    }

    internal static void Install(int index,string folder,string local,CancellationToken token,Action<int> report){
        string file=ChatSettings.Weights[index],target=Path.Combine(folder,file);
        long length=ChatSettings.Bytes[index];
        Directory.CreateDirectory(folder);
        if(File.Exists(target))throw new IOException("同名文件已存在。请先把它移出「本地对话」再重试。");
        if(local!=null&&new FileInfo(local).Length!=length)
            throw new InvalidDataException("文件大小不符，请选择 "+file);
        var root=Path.GetPathRoot(Path.GetFullPath(folder));
        if(root.Length==3&&new DriveInfo(root).AvailableFreeSpace<length+16777216L)
            throw new IOException("磁盘空间不足，请先腾出空间。");
        token.ThrowIfCancellationRequested();
        if(local!=null){
            using(var input=File.OpenRead(local))
                Receive(input,target,length,Hashes[index],token,report);
            return;
        }
        ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
        var request=(HttpWebRequest)WebRequest.Create(Sources[index]+file);
        request.UserAgent="Xuner-Pet/7 Windows";
        request.Timeout=45000;request.ReadWriteTimeout=45000;
        request.MaximumAutomaticRedirections=8;
        using(token.Register(request.Abort))
        using(var response=(HttpWebResponse)request.GetResponse()){
            if(response.StatusCode!=HttpStatusCode.OK||response.ResponseUri.Scheme!="https"||
               (response.ContentLength>=0&&response.ContentLength!=length))
                throw new InvalidDataException("服务器返回的文件和预期不符。可使用本地导入。");
            using(var data=response.GetResponseStream())
                Receive(data,target,length,Hashes[index],token,report);
        }
    }
}

internal sealed class ModelInstaller:Form{
    readonly int index;
    readonly Button download=new Button(),import=new Button(),cancel=new Button();
    readonly Label status=new Label();
    readonly ProgressBar progress=new ProgressBar();
    CancellationTokenSource transfer;
    internal ModelInstaller(int id){
        index=id;
        Text="梵·醺儿  /  安装对话模型";
        FormBorderStyle=FormBorderStyle.FixedDialog;
        StartPosition=FormStartPosition.CenterParent;
        MaximizeBox=false;MinimizeBox=false;ShowInTaskbar=false;
        BackColor=Color.FromArgb(255,248,246);
        ForeColor=Color.FromArgb(62,34,54);
        Font=new Font("Microsoft YaHei UI",10);
        AutoScaleMode=AutoScaleMode.Dpi;
        AutoScaleDimensions=new SizeF(96,96);
        ClientSize=new Size(488,267);
        var title=new Label{Text=ChatSettings.Titles[id]+"    "+ChatSettings.Families[id]+"-"+ChatSettings.Labels[id]+
            "   ·   "+(ChatSettings.Bytes[id]/1e9).ToString("0.00")+" GB",Font=new Font(Font.FontFamily,14,FontStyle.Bold)};
        title.SetBounds(20,16,450,35);
        var details=new Label{Text="选择下载将连接 Hugging Face，不会发送聊天内容。\r\n也可以导入本机文件。安装时会核对大小和 SHA-256。"};
        details.SetBounds(20,59,452,54);
        progress.SetBounds(22,121,442,13);
        status.Text=ChatSettings.Weights[index];status.SetBounds(20,149,450,55);
        download.Text="下载并启用";import.Text="导入 GGUF";cancel.Text="取消";
        download.SetBounds(22,207,143,40);import.SetBounds(174,207,146,40);cancel.SetBounds(330,207,134,40);
        download.BackColor=Color.FromArgb(103,42,76);download.ForeColor=Color.White;
        Controls.AddRange(new Control[]{title,details,status,progress,download,import,cancel});
        download.Click+=delegate{BeginTransfer(null);};
        import.Click+=delegate{
            using(var picker=new OpenFileDialog{Filter="GGUF 文件|*.gguf",CheckFileExists=true,
                    RestoreDirectory=true,Title="请选择 "+ChatSettings.Weights[index]}){
                if(picker.ShowDialog(this)==DialogResult.OK)BeginTransfer(picker.FileName);
            }
        };
        cancel.Click+=delegate{Close();};
        CancelButton=cancel;
    }
    protected override void OnFormClosing(FormClosingEventArgs e){
        if(transfer!=null){
            transfer.Cancel();
            if(e.CloseReason==CloseReason.UserClosing){
                status.Text="正在取消…";e.Cancel=true;
            }
        }
        base.OnFormClosing(e);
    }
    async void BeginTransfer(string local){
        if(transfer!=null)return;
        transfer=new CancellationTokenSource();
        var token=transfer.Token;
        download.Enabled=import.Enabled=false;
        string label=local==null?"正在下载":"正在导入";
        progress.Value=0;status.Text=label+"…";
        IProgress<int> indicator=new Progress<int>(delegate(int n){
            if(!IsDisposed&&transfer!=null&&!token.IsCancellationRequested){
                progress.Value=n;status.Text=label+"并校验   "+n+"%";
            }
        });
        string error=null;
        try{
            await Task.Run(delegate{ModelTransfer.Install(index,ChatSettings.Root,local,token,indicator.Report);});
        }catch(WebException){error="网络连接失败，请重试或选择「导入 GGUF」。";}
        catch(UnauthorizedAccessException){error="目录不可写，请将桌宠解压到有写入权限的文件夹。";}
        catch(IOException ex){error=ex.Message;}
        catch(InvalidDataException ex){error=ex.Message;}
        catch(Exception){error="安装未完成。请确认文件可读、磁盘空间充足。";}
        finally{transfer.Dispose();transfer=null;}
        if(IsDisposed)return;
        if(error==null){DialogResult=DialogResult.OK;return;}
        if(token.IsCancellationRequested){DialogResult=DialogResult.Cancel;return;}
        status.Text=error;download.Enabled=import.Enabled=true;
    }
}
