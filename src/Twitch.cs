using System;
using System.Text;
using System.Net;
using System.Net.Http;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using System.Text.RegularExpressions;

namespace PredictShift {
static class Json {
#if PORTABLE_TEST
    static System.Text.Json.JsonSerializerOptions opt=new System.Text.Json.JsonSerializerOptions{IncludeFields=true};
    public static T Parse<T>(string s)=>System.Text.Json.JsonSerializer.Deserialize<T>(s,opt);
    public static string Write(object o)=>System.Text.Json.JsonSerializer.Serialize(o,opt);
#else
    public static T Parse<T>(string s)=>new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<T>(s);
    public static string Write(object o)=>new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(o);
#endif
}
public class Failed : Exception { public Failed(string why):base(why){} }
public class AuthReply {
    public string access_token,refresh_token,device_code,user_code,message,user_id,login,client_id;
    public int expires_in,interval;
    public string[] scopes;
}
public class Choice { public string id,title;public long channel_points,users; }
public class Prediction {
    public string id,title,status,created_at,broadcaster_id;
    public int prediction_window;
    public Choice[] outcomes;
}
public class ListResponse { public Prediction[] data; }
public class Twitch : IChannel {
    const string Scope="channel:manage:predictions",Auth="https://id.twitch.tv/oauth2/",Helix="https://api.twitch.tv/helix/predictions";
    readonly Settings cfg;
    readonly HttpClient http;
    readonly Action save;
    string uid="",device="";
    public string login="",code="";
    public string ActivationUrl=>"https://www.twitch.tv/activate?public=true&device-code="+Uri.EscapeDataString(code);
    public void Close(){http.Dispose();}
    long nextCheck,expires,validateAt;
    int interval;
    public bool Live=>!String.IsNullOrEmpty(cfg.access);
    public Twitch(Settings config,Action persist,HttpMessageHandler handler=null){
        http=new HttpClient(handler??new HttpClientHandler{AllowAutoRedirect=false,SslProtocols=System.Security.Authentication.SslProtocols.Tls12}){Timeout=TimeSpan.FromSeconds(7)};
        cfg=config;save=persist;
    }
    public void ResetLogin(){device=code="";expires=nextCheck=0;}
    static string Body(HttpResponseMessage r)=>r.Content.ReadAsStringAsync().GetAwaiter().GetResult();
    HttpResponseMessage Call(HttpRequestMessage req){
        using(req){
            try{return http.SendAsync(req).GetAwaiter().GetResult();}
            catch(Exception){throw new Failed("Twitch is unreachable. Check your connection and retry.");}
        }
    }
    HttpResponseMessage Post(string path,Dictionary<string,string> form){
        return Call(new HttpRequestMessage(HttpMethod.Post,Auth+path){Content=new FormUrlEncodedContent(form)});
    }
    public void Begin(string client){
        if(Live||!Regex.IsMatch(client??"",@"\A[a-zA-Z0-9]{10,64}\z"))throw new Failed("This build cannot sign in. Contact the publisher.");
        ResetLogin();
        using(var r=Post("device",new Dictionary<string,string>{{"client_id",client},{"scopes",Scope}})){
            if(!r.IsSuccessStatusCode)throw new Failed("Twitch declined sign-in. Check for an updated PredictShift installer.");
            var auth=Json.Parse<AuthReply>(Body(r));
            if(String.IsNullOrEmpty(auth.device_code)||String.IsNullOrEmpty(auth.user_code))throw new Failed("No code from Twitch. Try again.");
            cfg.client=client;save();device=auth.device_code;code=auth.user_code;interval=Math.Max(5,auth.interval)*1000;
            nextCheck=Controller.Now()+interval;expires=Controller.Now()+auth.expires_in*1000L;
        }
    }
    public bool PollLogin(){
        if(String.IsNullOrEmpty(device)||Controller.Now()<nextCheck)return false;
        if(Controller.Now()>=expires){ResetLogin();throw new Failed("Twitch sign-in expired. Request a new code.");}
        nextCheck=Controller.Now()+interval;
        using(var r=Post("token",new Dictionary<string,string>{{"client_id",cfg.client},{"scopes",Scope},{"device_code",device},{"grant_type","urn:ietf:params:oauth:grant-type:device_code"}})){
            string body=Body(r);
            if(!r.IsSuccessStatusCode){
                if(body.Contains("authorization_pending"))return false;
                if(body.Contains("slow_down")){interval+=5000;nextCheck=Controller.Now()+interval;return false;}
                ResetLogin();throw new Failed("Sign-in failed. Request another code.");
            }
            ResetLogin();SetTokens(Json.Parse<AuthReply>(body));Validate(true);return true;
        }
    }
    void SetTokens(AuthReply auth){
        if(String.IsNullOrEmpty(auth.access_token)||String.IsNullOrEmpty(auth.refresh_token))throw new Failed("Missing token. Reconnect Twitch.");
        cfg.access=auth.access_token;cfg.refresh=auth.refresh_token;validateAt=0;save();
    }
    void Forget(){login=uid=cfg.access=cfg.refresh="";ResetLogin();save();}
    public void Logout(){
        string token=cfg.access;Forget();
        if(!String.IsNullOrEmpty(token)){
            try{using(var r=Post("revoke",new Dictionary<string,string>{{"client_id",cfg.client},{"token",token}})){
                if(!r.IsSuccessStatusCode)throw new Failed("Revoke failed.");
            }}catch{throw new Failed("Signed out locally. Remove the connection in Twitch settings.");}
        }
    }
    void Refresh(){
        using(var r=Post("token",new Dictionary<string,string>{{"client_id",cfg.client},{"grant_type","refresh_token"},{"refresh_token",cfg.refresh}})){
            if(!r.IsSuccessStatusCode){
                if((int)r.StatusCode==400||(int)r.StatusCode==401){Forget();throw new Failed("Session expired. Connect Twitch again.");}
                throw new Failed("Could not refresh Twitch. Retrying shortly.");
            }
            SetTokens(Json.Parse<AuthReply>(Body(r)));
        }
    }
    void Validate(bool retry){
        if(!Live)throw new Failed("Connect Twitch first.");
        if(Controller.Now()<validateAt&&uid!="")return;
        var req=new HttpRequestMessage(HttpMethod.Get,Auth+"validate");
        req.Headers.TryAddWithoutValidation("Authorization","OAuth "+cfg.access);
        using(var r=Call(req)){
            if(r.StatusCode==HttpStatusCode.Unauthorized&&retry){Refresh();Validate(false);return;}
            if(!r.IsSuccessStatusCode)throw new Failed("Could not validate Twitch sign-in.");
            var who=Json.Parse<AuthReply>(Body(r));
            if(who.client_id!=cfg.client||String.IsNullOrEmpty(who.user_id)||!(who.scopes??new string[0]).Contains(Scope)||(uid!=""&&uid!=who.user_id)){
                Forget();throw new Failed("Account or permissions changed. Connect Twitch again.");
            }
            uid=who.user_id;login=who.login;validateAt=Controller.Now()+3300000;
        }
    }
    Round Send(string method,Preset p=null,Round round=null,string action=null,bool retry=true){
        Validate(true);
        string target=Helix;
        object data=null;
        if(method=="GET")target+="?broadcaster_id="+Uri.EscapeDataString(uid)+"&first=1";
        if(method=="POST")data=new {broadcaster_id=uid,title=p.q,prediction_window=p.sec,outcomes=p.Labels(cfg.lang).Select(label=>new{title=label}).ToArray()};
        if(method=="PATCH"){
            var d=new Dictionary<string,string>{{"broadcaster_id",uid},{"id",round.id},{"status",action=="lock"?"LOCKED":action=="refund"?"CANCELED":"RESOLVED"}};
            if(action!="lock"&&action!="refund"){
                int index=round.Index(action);
                if(index<0)throw new Failed("Invalid outcome. Check Twitch.");
                d["winning_outcome_id"]=round.outcomes[index].id;
            }
            data=d;
        }
        var req=new HttpRequestMessage(new HttpMethod(method),target);
        req.Headers.TryAddWithoutValidation("Authorization","Bearer "+cfg.access);
        req.Headers.TryAddWithoutValidation("Client-Id",cfg.client);
        if(data!=null)req.Content=new StringContent(Json.Write(data),Encoding.UTF8,"application/json");
        using(var r=Call(req)){
            if(r.StatusCode==HttpStatusCode.Unauthorized&&retry){
                Refresh();
                if(method=="PATCH")throw new Failed("Session refreshed. Check the result and try again.");
                return Send(method,p,round,action,false);
            }
            if(!r.IsSuccessStatusCode){
                if(method=="POST"&&(int)r.StatusCode==400){
                    string reason="";
                    try{reason=(Json.Parse<AuthReply>(Body(r))?.message??"").ToLowerInvariant();}catch{}
                    if(reason.Contains("channel points")||reason.Contains("channel_points"))
                        throw new Failed("Twitch rejected the prediction. Check Channel Points on @"+login+".");
                    if(reason.Contains("already")||reason.Contains("active prediction"))
                        throw new Failed("Check the existing round on @"+login+" in Manage Predictions.");
                    throw new Failed("Twitch rejected this preset (400). Check Channel Points, the preset and any open round.");
                }
                if((int)r.StatusCode==403)throw new Failed("Twitch denied access for @"+login+" (403). Check broadcaster permissions and Channel Points.");
                if((int)r.StatusCode==429)throw new Failed("Twitch rate limit. Wait a moment and retry.");
                throw new Failed("Twitch returned "+(int)r.StatusCode+". Check your active prediction on Twitch.");
            }
            var v=Json.Parse<ListResponse>(Body(r)).data?.FirstOrDefault();
            if(method=="GET"&&(v==null||v.status=="RESOLVED"||v.status=="CANCELED"))return null;
            if(v==null||v.broadcaster_id!=uid||String.IsNullOrEmpty(v.id)||(round!=null&&v.id!=round.id))throw new Failed("Unexpected prediction. Waiting for Twitch.");
            if((method=="PATCH"&&v.status!=(action=="lock"?"LOCKED":action=="refund"?"CANCELED":"RESOLVED"))||
               (method!="PATCH"&&v.status!="ACTIVE"&&v.status!="LOCKED"))throw new Failed("Check the latest result on Twitch.");
            if(v.outcomes==null||v.outcomes.Length<2||v.outcomes.Length>10||
                v.outcomes.Any(x=>x==null||String.IsNullOrEmpty(x.id)||String.IsNullOrWhiteSpace(x.title)||x.channel_points<0||x.users<0)||
                v.outcomes.Select(x=>x.id).Distinct().Count()!=v.outcomes.Length||
                v.outcomes.Select(x=>x.title.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=v.outcomes.Length)
                return new Round{id=v.id,external=true};
            return new Round{id=v.id,q=v.title,outcomes=v.outcomes,locked=v.status=="LOCKED",users=v.outcomes.Sum(x=>x.users),
                end=DateTimeOffset.Parse(v.created_at,CultureInfo.InvariantCulture).ToUnixTimeMilliseconds()+1000L*v.prediction_window};
        }
    }
    public Round Read()=>Send("GET");
    public Round Start(Preset p)=>Send("POST",p);
    public Round Update(Round r,string action)=>Send("PATCH",null,r,action);
}
}
