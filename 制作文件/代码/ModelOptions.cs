using System;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

sealed class ModelOptions:Form {
    static readonly Color Ink=Color.FromArgb(65,29,54),Plum=Color.FromArgb(59,25,49),
        Rose=Color.FromArgb(189,36,90),Note=Color.FromArgb(112,76,96),Milk=Color.FromArgb(255,248,242);
    readonly bool api;
    readonly TextBox address=new TextBox(),model=new TextBox(),key=new TextBox();
    readonly NumericUpDown size=new NumericUpDown();
    readonly CheckBox accept=new CheckBox();
    readonly Label notice;
    readonly Button save,forget;
    Button probe;
    CancellationTokenSource pending;
    public string Gguf{get;private set;}
    public int Context{get;private set;}
    public ChatEndpoint Service{get;private set;}
    public bool Forget{get;private set;}

    readonly float zoom;
    int Px(int value){return (int)Math.Round(value*zoom);}
    void Place(Control item,int x,int y,int w,int h){
        item.SetBounds(Px(x),Px(y),Px(w),Px(h));
    }
    Label Caption(string text,int x,int y,int w,int h,Color color,bool bold=false){
        var item=new Label{Text=text,ForeColor=color,TextAlign=ContentAlignment.MiddleLeft,UseMnemonic=false};
        if(bold)item.Font=new Font(Font,FontStyle.Bold);
        Place(item,x,y,w,h);Controls.Add(item);return item;
    }
    Button ActionButton(string name,int x,int y,int w,bool strong,EventHandler action){
        var button=new Button{Text=name,BackColor=strong?Rose:Color.White,ForeColor=strong?Color.White:Ink,
            FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};
        button.FlatAppearance.BorderColor=strong?Rose:Color.FromArgb(224,194,201);
        Place(button,x,y,w,37);button.Click+=action;Controls.Add(button);return button;
    }
    void Field(Control field,string name,int x,int y,int w){
        field.AccessibleName=name;field.ForeColor=Ink;Place(field,x,y,w,28);
        Controls.Add(field);
    }
    public ModelOptions(ChatSettings cfg,bool service,float scale=1.4f){
        SuspendLayout();
        api=service;
        Text=api?"梵·醺儿  /  兼容接口":"梵·醺儿  /  自选 GGUF";
        StartPosition=FormStartPosition.CenterParent;FormBorderStyle=FormBorderStyle.FixedDialog;
        MaximizeBox=MinimizeBox=ShowInTaskbar=false;
        // Match the parent deck's pixel scale so mixed-DPI screens don't scale child labels twice.
        zoom=Math.Max(.8f,Math.Min(1.4f,scale));
        AutoScaleMode=AutoScaleMode.None;
        BackColor=Milk;ForeColor=Ink;Font=new Font("Microsoft YaHei UI",14*zoom,GraphicsUnit.Pixel);
        int actions=api?395:288;
        ClientSize=new Size(Px(500),Px(actions+56));
        var header=Caption(api?"    连接已有服务":"    选择本机模型",0,0,500,51,Color.White,true);
        header.BackColor=Plum;header.Font=new Font(Font.FontFamily,18*zoom,FontStyle.Bold,GraphicsUnit.Pixel);
        address.MaxLength=api?2048:1024;
        if(!api){
            Caption("GGUF 文件",22,64,456,25,Ink,true);
            address.Text=cfg.Gguf;
            Field(address,"GGUF 文件路径",22,96,355);
            ActionButton("浏览…",386,90,92,false,delegate{
                using(var picker=new OpenFileDialog{Filter="GGUF 模型|*.gguf",RestoreDirectory=true,
                    Title="选择可信的本机 GGUF 模型",CheckFileExists=true}){
                    if(picker.ShowDialog(this)==DialogResult.OK)address.Text=picker.FileName;
                }
            });
            Caption("上下文长度",22,139,116,32,Ink,true);
            size.Minimum=ChatSettings.MinContext;size.Maximum=ChatSettings.MaxContext;
            size.Increment=512;size.Value=cfg.Context;
            Field(size,"上下文长度",138,143,116);
            Caption("tokens    默认 3072",266,138,210,32,Note);
            Caption("直接读取原文件，不会复制或移动它。请选择可信来源的模型。\r\n上下文越长，占用的内存或显存越多。",22,181,456,54,Note);
        }else{
            var old=cfg.Service;
            Caption("服务地址",22,60,120,26,Ink,true);
            Caption("支持 /v1 或完整的 /v1/chat/completions",147,60,335,26,Note);
            address.Text=old==null?"http://127.0.0.1:8080/v1":old.Address.AbsoluteUri;
            Field(address,"服务地址",22,91,456);
            Caption("模型名",22,125,210,26,Ink,true);
            Caption("API Key  ·  可选",262,125,218,26,Ink,true);
            model.MaxLength=256;model.Text=old==null?"":old.Model;
            Field(model,"模型名",22,156,226);
            key.UseSystemPasswordChar=true;key.MaxLength=4096;key.Text=old==null?"":old.Key;
            Field(key,"API Key",262,156,216);
            Caption("Ollama 示例  http://127.0.0.1:11434/v1，模型名请带标签。\r\n地址、模型名和密钥由当前 Windows 用户加密保存。",22,189,456,53,Note);
            accept.Text="允许向此服务发送角色设定、状态和本次接口聊天内容";
            Place(accept,22,245,462,32);accept.ForeColor=Rose;Controls.Add(accept);
            accept.Checked=old!=null;
            Caption("测试只发送一句问候。切换服务或退出接口模式会清空接口对话。\r\n请核对服务地址。本机以外的地址需使用 HTTPS，可能产生费用。",22,277,460,52,Note);
            address.GotFocus+=delegate{address.SelectionStart=0;address.SelectionLength=0;};
            address.TextChanged+=delegate{key.Clear();accept.Checked=false;ResetStatus();};
            model.TextChanged+=delegate{ResetStatus();};
            key.TextChanged+=delegate{ResetStatus();};
        }
        notice=Caption("",22,api?334:233,456,48,Rose);
        save=ActionButton("保存并启用",349,actions,129,true,Apply);
        var cancel=ActionButton("取消",255,actions,84,false,delegate{Close();});
        cancel.DialogResult=DialogResult.Cancel;
        forget=ActionButton("清除配置",22,actions,99,false,delegate{
            if(MessageBox.Show(this,api?"清除此接口的地址、模型名和密钥？":"只清除已记住的路径，不会删除模型文件。",
                "清除配置",MessageBoxButtons.OKCancel,MessageBoxIcon.Question)==DialogResult.OK){
                Forget=true;DialogResult=DialogResult.OK;
            }
        });
        forget.Visible=api?cfg.Service!=null||cfg.IsApi:cfg.Gguf.Length>0||cfg.IsCustom;
        if(api)probe=ActionButton("测试连接",131,actions,114,false,Probe);
        AcceptButton=save;CancelButton=cancel;
        ResumeLayout(true);
    }
    void ResetStatus(){if(notice!=null)notice.Text="";}
    ChatEndpoint ReadService(){
        var endpoint=new ChatEndpoint(address.Text,model.Text,key.Text);
        if(!accept.Checked)throw new ArgumentException("请核对服务地址，并勾选上方的发送授权。");
        return endpoint;
    }
    void Apply(object sender,EventArgs args){
        if(pending!=null)return;
        try{
            if(api)Service=ReadService();
            else{
                Context=(int)size.Value;
                Gguf=ChatSettings.CheckGguf(address.Text,Context);
                if(!File.Exists(ChatSettings.Server(false)))throw new InvalidDataException("缺少本地推理组件，请完整解压发行包。");
            }
            DialogResult=DialogResult.OK;
        }catch(InvalidDataException e){Report(e.Message);}
        catch(ArgumentException e){Report(e.Message);}
        catch(Exception){Report("无法读取此文件，请核对路径、文件权限和磁盘状态。");}
    }
    void Report(string text){notice.ForeColor=Rose;notice.Text=text;}
    async void Probe(object sender,EventArgs args){
        if(pending!=null)return;
        ChatEndpoint endpoint;
        try{endpoint=ReadService();}catch(ArgumentException e){Report(e.Message);return;}
        using(var cancel=new CancellationTokenSource()){
            pending=cancel;SetEditable(false);
            notice.ForeColor=Note;notice.Text="正在等待接口回复，可点「取消」结束。";
            try{
                await Task.Run(delegate{CompatibleChat.Complete(endpoint,null,null,null,cancel.Token,true);});
                if(!IsDisposed){
                    notice.ForeColor=Color.FromArgb(34,100,84);
                    notice.Text="已收到模型的文字回复。点「保存并启用」即可聊天。";
                }
            }catch(ServiceError e){if(!IsDisposed)Report(e.Message);}
            catch(Exception){if(!IsDisposed)Report("连接失败，请核对服务设置。");}
            finally{pending=null;if(!IsDisposed)SetEditable(true);}
        }
    }
    void SetEditable(bool value){
        address.Enabled=model.Enabled=key.Enabled=accept.Enabled=save.Enabled=probe.Enabled=forget.Enabled=value;
    }
    protected override void OnFormClosing(FormClosingEventArgs e){
        if(pending!=null)pending.Cancel();
        base.OnFormClosing(e);
    }
}
