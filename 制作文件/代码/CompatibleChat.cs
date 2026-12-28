using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

// Only messages written here can appear in the UI. No URLs, keys or server error bodies.
sealed class ServiceError:Exception {
    public ServiceError(string message):base(message){}
}

static class CompatibleChat {
    const int ResponseLimit=512*1024;
    static ServiceError HttpError(int code){
        if(code==401||code==403)return new ServiceError("接口拒绝访问，请核对密钥和模型权限。");
        if(code==404)return new ServiceError("未找到接口或模型，请检查地址和模型名。");
        if(code==429)return new ServiceError("服务繁忙或额度不足，请稍后再试。");
        if(code>=300&&code<400)return new ServiceError("接口要求跳转。请直接填写最终地址。");
        return new ServiceError("接口返回 HTTP "+code+"，请检查服务和模型名。");
    }
    static string Post(ChatEndpoint api,string payload,CancellationToken token,int timeout){
        if(api.Address.Scheme=="https")ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
        var h=(HttpWebRequest)WebRequest.Create(api.Address);
        h.Method="POST";h.ContentType="application/json; charset=utf-8";h.Accept="application/json";
        h.Timeout=h.ReadWriteTimeout=timeout;h.AllowAutoRedirect=false;h.Proxy=null;h.KeepAlive=false;
        h.ServicePoint.Expect100Continue=false;
        if(api.Key.Length>0)h.Headers[HttpRequestHeader.Authorization]="Bearer "+api.Key;
        var data=Encoding.UTF8.GetBytes(payload);
        h.ContentLength=data.Length;
        using(var cancel=CancellationTokenSource.CreateLinkedTokenSource(token)){
            cancel.CancelAfter(timeout);
            using(cancel.Token.Register(h.Abort)){
                try{
                    using(var stream=h.GetRequestStream())stream.Write(data,0,data.Length);
                    using(var response=(HttpWebResponse)h.GetResponse()){
                        if((int)response.StatusCode!=200)throw HttpError((int)response.StatusCode);
                        using(var stream=response.GetResponseStream())
                        using(var buffer=new MemoryStream()){
                            var block=new byte[8192];int n;
                            while((n=stream.Read(block,0,block.Length))>0){
                                if(buffer.Length+n>ResponseLimit)throw new ServiceError("回复过大，请检查接口配置。");
                                buffer.Write(block,0,n);
                            }
                            return Encoding.UTF8.GetString(buffer.ToArray());
                        }
                    }
                }catch(WebException e){
                    using(var response=e.Response as HttpWebResponse){
                        if(response!=null)throw HttpError((int)response.StatusCode);
                    }
                    if(token.IsCancellationRequested)throw new ServiceError("已取消连接。");
                    if(e.Status==WebExceptionStatus.Timeout||cancel.IsCancellationRequested)
                        throw new ServiceError("接口响应超时，请检查模型是否已加载。");
                    throw new ServiceError("无法连接接口，请检查地址、端口和服务状态。");
                }finally{h.Abort();}
            }
        }
    }
    public static string Complete(ChatEndpoint api,string persona,IList<string> turns,string question,CancellationToken token,bool probe){
        var messages=new List<object>();
        if(!probe){
            messages.Add(new {role="system",content=persona});
            for(int i=0;i<turns.Count;i++)messages.Add(new {role=i%2==0?"user":"assistant",content=turns[i]});
        }
        messages.Add(new {role="user",content=probe?"请只回复“你好”。":question});
        var json=new JavaScriptSerializer{MaxJsonLength=ResponseLimit,RecursionLimit=32};
        var payload=json.Serialize(new {model=api.Model,messages=messages,stream=false,max_tokens=probe?256:1024});
        try{
            string reply=Post(api,payload,token,probe?45000:120000);
            var root=json.Deserialize<Dictionary<string,object>>(reply);
            var first=(Dictionary<string,object>)((ArrayList)root["choices"])[0];
            var message=(Dictionary<string,object>)first["message"];
            var result=message["content"] as string;
            if(String.IsNullOrWhiteSpace(result))throw new ServiceError("接口没有返回文字，请核对模型和思考模式。");
            return result;
        }catch(ServiceError){throw;}
        catch(Exception){throw new ServiceError("回复格式不匹配，请使用 Chat Completions 接口。");}
    }
}
