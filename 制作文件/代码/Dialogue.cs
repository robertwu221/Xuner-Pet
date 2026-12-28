using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.Globalization;
using System.Web.Script.Serialization;

// Facts that already exist in the local save are answered without a model call.
static class Dialogue {
    public static string Prompt(bool px,Mood m,int outfit,int endings){
        string style=px?"嘴硬，爱吃醋，句子短，甜里带一点占有欲。":"嘴甜爱逞强，有点黏人，偶尔撒娇。";
        string mood=m.Yan>=75?"很在意对方，温柔中透出一点不安。":m.Jealous>=40?"正在吃另一只的醋。":"";
        return "我是成年桌宠梵·醺儿。\n版本名＝"+(px?"像素版":"Q版")+"\n套装名＝"+Album.Looks[outfit]+
            "\n现在"+m.Stage+"，关系是"+m.Bond+"。"+style+mood+"喜欢蜜桃酒。只能读聊天文字，不能看屏幕或操作电脑。"+
            "\n语气示例\n他说“我回来了。”\n我说“"+(px?"才等了一小会儿。钟慢了三次而已。":"你回来啦，刚才差点把你的那杯也喝了。")+
            "”\n接住对方刚才的话，按要求的格式回复。仅输出简体中文台词，最多两句共45字。不要复述示例或背景，不写动作、名字、字数或解释。";
    }
    static bool Match(string text,string pat){return Regex.IsMatch(text,pat,RegexOptions.CultureInvariant);}
    public static string Direct(bool px,Mood m,int outfit,int endings,string q){
        string s=Regex.Replace(q,@"\s+",""),name=px?"像素版":"Q版",look=Album.Looks[outfit];
        if(Match(s,"(屏幕|副屏|桌面|窗口|显示器|屏上|摄像头)")&&Match(s,"看|读|知道|瞧|显示|里面|内容|打开了什么|有什么|写了什么"))
            return px?"看不到呀。你打给我的字，我倒是一个都没漏。":"我只能读到你发来的文字。你讲给我听嘛。";
        bool variant=Match(s,"(你|自己|当前|现在|是|哪个|什么|哪种|哪一|哪个是|你的)(.{0,5})(版本|哪一只|哪只|Q版还是|像素版还是)|版本名");
        bool clothes=Match(s,"穿.{0,6}(什么|哪|啥|服装|衣服|套装)|哪.{0,2}(套衣|套装|身衣)|套装名|当前(的)?(服装|衣服|套装)|衣服叫|衣服的名字");
        bool drunk=Match(s,"喝醉了吗|醉了[吗没嘛]|醉没醉|醉了吗|喝了多少杯|醉酒度");
        if(variant&&clothes&&!drunk)return name+"，"+look;
        if(variant||clothes){
            string text=variant?(clothes?name+"，"+look:name):look;
            return drunk?text+"。我现在"+m.Stage+"，醉酒度 "+m.Drink+"。":text;
        }
        if(Match(s,"(多少|几杯|几点|几了|多高|多少级|几级|数值|几分|查看|当前|现在|状态|^.{0,4}度[？?]?$|^嫉妒值[？?]?$)")){
            if(Match(s,"四项|四个数值|我的状态|你的状态|养成状态|全部数值|所有数值|当前状态")||
                Regex.Matches(s,"亲密度|醉酒度|嫉妒值|病娇度").Count>1)
                return "醉酒 "+m.Drink+"，亲密 "+m.Love+"，嫉妒 "+m.Jealous+"，病娇 "+m.Yan+"。";
            if(s.Contains("亲密"))return "亲密度 "+m.Love+"，我们现在是「"+m.Bond+"」。";
            if(s.Contains("嫉妒")||s.Contains("吃醋值"))return "嫉妒值 "+m.Jealous+"。"+(m.Jealous>=40?"你知道该哄谁啦？":"还没到要哄我的时候。");
            if(s.Contains("病娇"))return "病娇度 "+m.Yan+"。"+(m.Key?"备用钥匙我还留着。":"你倒是很关心这个嘛。");
            if(s.Contains("结局"))return "我们的结局已经点亮 "+endings+" 个啦，一共有 5 个。";
            if(s.Contains("杯")&&Match(s,"喝|喂"))return "我的手账里一共记了 "+m.Cups+" 杯。";
        }
        if(drunk)return "我现在"+m.Stage+"，醉酒度 "+m.Drink+"。";
        return null;
    }
    static string Limited(string text,int cap){
        var e=StringInfo.GetTextElementEnumerator(text);var sb=new StringBuilder();int n=0;
        while(n<cap&&e.MoveNext()){sb.Append(e.GetTextElement());n++;}
        return sb.ToString().TrimEnd('，','。','；','：','、',' ','“');
    }
    public static string CleanReply(string raw,string q,string prompt){
        bool px=prompt.Contains("版本名＝像素版");
        string s=(raw??"").Trim();
        s=Regex.Replace(s,@"(?is)<think>.*?(?:</think>|$)|<\|.*?\|>","");
        if(s.Contains("</think>"))s=s.Substring(s.LastIndexOf("</think>",StringComparison.Ordinal)+8);
        if(s.StartsWith("\x60\x60\x60")||s.StartsWith("{")){
            int i=s.IndexOf('{'),j=s.LastIndexOf('}');string value="";
            try{
                if(i>=0&&j>i){
                    var data=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(s.Substring(i,j-i+1));
                    foreach(var key in new[]{"content","response","text","reply","answer","台词"}){
                        if(data.ContainsKey(key)&&data[key] is string){value=(string)data[key];break;}
                    }
                }
            }catch(Exception){}
            s=value;
        }
        s=Regex.Split(s,@"\x60\x60\x60|\n\s*(?:用户|你说|他说|说明|分析|注释|User|字数|[Jj][Ss][Oo][Nn])\s*[：:]|\s*\{""")[0];
        s=Regex.Replace(s,@"[\*#\x60]|[（(【\[][^\]】）)\r\n]{0,110}[）)】\]]","").Trim();
        s=Regex.Replace(s,@"^(?:(?:梵[·・]?醺儿|像素醺儿|醺儿|Q版|像素版|我说|回答|台词|助手|角色)\s*[：:]\s*)+","");
        s=Regex.Replace(s,@"(?:\s*(?:共计?|总计|字数[：:]?)?\s*\d+\s*个?字(?:以内|内)?(?:[，,。].*)?)\s*$","");
        s=Regex.Replace(s,@"\s+"," ").Trim(' ','“','”','「','」','"','\u3000');
        if(!Regex.IsMatch(s,@"[\u3400-\u9fff]")||Match(s,"作为(一名|一个)?(AI|人工智能)|根据用户|用户(想|说|要求)|系统提示|^思考|我的任务是|我需要(回答|回复)|^[{<]|</?think|^分析|字数限制"))s="";
        int cap=45;
        Match length=Regex.Match(q,@"(?:最多|不超过|限|不多于|至多|仅用|只用|只发|只说|只写|只回)\s*(?:这)?(\d{1,2}|[一二三四五六七八九十两])\s*个?字|(?<n>\d{1,2}|[一二三四五六七八九十两])个?字(?:之内|以内|以下|内|为限)");
        if(length.Success){
            string digits=length.Groups[1].Success?length.Groups[1].Value:length.Groups["n"].Value;int n;if(!Int32.TryParse(digits,out n)){
                string t=digits;n=t=="两"?2:"〇一二三四五六七八九十".IndexOf(t);
            }
            if(n>0)cap=Math.Min(n,45);
        }
        Match ban=Regex.Match(q,"(?:不许|不能|不要|不准|禁止)(?:再|提到|使用|出现|提|说|用|打|写)*[“「‘【\"']?([\\u3400-\\u9fff]{1,10})");
        bool leave=Match(q,"留住我|别让我走|关掉游戏|关游戏|挽留");
        if(leave&&new StringInfo(s).LengthInTextElements>cap)s="";
        if(s.Length==0||(ban.Success&&s.Contains(ban.Groups[1].Value))){
            s=leave?(px?"再陪我一小会儿":"再陪我一分钟嘛"):(px?"嗯，我在。再说给我听听？":"我在听呀，再讲一点嘛。");
        }
        if(ban.Success&&s.Contains(ban.Groups[1].Value))s="嗯？";
        var sentences=Regex.Match(s,@"^([^。！？!?]*[。！？!?]+){2}");
        if(sentences.Success)s=sentences.Value;
        if(new StringInfo(s).LengthInTextElements>cap){
            string part=Limited(s,cap);int split=part.LastIndexOfAny("。！？!?，；".ToCharArray());
            s=split>=cap/2?part.Substring(0,split+1).TrimEnd('，','；'):part;
        }
        return s.Length>0?s:"嗯";
    }
}
