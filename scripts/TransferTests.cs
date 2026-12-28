using System;
using System.IO;
using System.Threading;
using System.Text;
using System.Windows.Forms;
using System.Drawing;

internal static class TransferTests {
    const string Digest="ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad";
    static void Need(bool ok){if(!ok)throw new Exception("Unexpected result");}
    static void Reject<T>(Action test) where T:Exception{
        try{test();}catch(T){return;}
        throw new Exception("Did not reject "+typeof(T));
    }
    static void Copy(string data,string path,CancellationTokenSource stop,bool cancel){
        using(var input=new MemoryStream(Encoding.ASCII.GetBytes(data))){
            ModelTransfer.Receive(input,path,3,Digest,stop.Token,delegate(int n){if(cancel)stop.Cancel();});
        }
    }
    [STAThread]
    static int Main(string[] args){
        string root=Path.GetFullPath(args[0]);Directory.CreateDirectory(root);
        string dest=Path.Combine(root,"sample.bin");
        var ct=new CancellationTokenSource();
        Reject<InvalidDataException>(delegate{Copy("ab",dest,ct,false);});
        Reject<InvalidDataException>(delegate{Copy("abcd",dest,ct,false);});
        Reject<InvalidDataException>(delegate{Copy("abx",dest,ct,false);});
        Reject<OperationCanceledException>(delegate{Copy("abc",dest,new CancellationTokenSource(),true);});
        Need(Directory.GetFiles(root).Length==0);
        Copy("abc",dest,ct,false);
        Reject<IOException>(delegate{Copy("abc",dest,ct,false);});
        Need(File.ReadAllText(dest)=="abc"&&Directory.GetFiles(root).Length==1);
        Reject<InvalidDataException>(delegate{ModelTransfer.Install(1,root,dest,ct.Token,delegate{});});
        Console.WriteLine("OK: incomplete, oversized, digest mismatch, cancellation, clean-up, success, collision, wrong GGUF");
        Application.EnableVisualStyles();
        using(var view=new ModelInstaller(1)){
            view.StartPosition=FormStartPosition.Manual;view.Location=new Point(-28000,-28000);view.Opacity=0;view.Show();Application.DoEvents();using(var bmp=new Bitmap(view.Width,view.Height)){
                view.DrawToBitmap(bmp,new Rectangle(Point.Empty,bmp.Size));
                bmp.Save(Path.Combine(root,"install.png"));
            }
        }
        if(args.Length>=2){
            string local=args[1]=="download"?null:args[1];
            ModelTransfer.Install(1,root,local,ct.Token,delegate(int n){if(n%20==0)Console.WriteLine(n+"%");});
            Need(new FileInfo(Path.Combine(root,ChatSettings.Weights[1])).Length==ChatSettings.Bytes[1]);
            Console.WriteLine("OK: verified Qwen3.5-2B Q4_K_M");
        }
        return 0;
    }
}
