using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace PredictShift {
public class Preset {
    public string id, q, alias;
    public int sec, art;
    public Preset() {}
    public Preset(string id,string title,string shortcut,int seconds,int icon) {
        this.id=id; q=title; alias=shortcut; sec=seconds; art=icon;
    }
}
public class Options {
    public bool voice=true,hotkeys=false;
    public string ptt="F8";
    public string[] keys={"F6","F7","F9","F10","F11","F12"};
}
public class Settings : Options {
    public List<Preset> presets=new List<Preset> {
        new Preset("1","Will we win this game?","win game",120,0),
        new Preset("2","Will we get 10+ kills?","ten kills",90,1),
        new Preset("3","Will we finish top 5?","top five",120,2),
        new Preset("4","Will we survive off spawn?","survive spawn",60,3)
    };
    public string client="", access="", refresh="";
#if !PORTABLE_TEST
    [System.Web.Script.Serialization.ScriptIgnore]
#endif
    public string secret=Guid.NewGuid().ToString("N");
}
public class Round {
    public string id,q,yes="Yes",no="No",yesId,noId;
    public long end,y,n,users;
    public bool locked,external;
}
public class Result { public string q,result; public long points; public bool demo; }
public class Request:Options {
    public string a,id,round="",confirm="",context="";
    public bool editing;
    public Preset preset;
}
public interface IChannel {
    bool Live {get;}
    Round Read();
    Round Start(Preset p);
    Round Update(Round r,string action);
}
public class Controller {
    public static long Now(){return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();}
    public readonly Settings cfg;
    public readonly IChannel remote;
    public Action Persist=()=>{};
    public Func<long> Clock=Now;
    public Round current;
    public bool repeat,blocked,external;
    public string pending,ticket="",context=Id();
    public long until,next;
    public readonly List<Result> history=new List<Result>();
    public string message="";
    public int messageId;
    string lastPreset;
    bool live;
    long syncAt;
    public static readonly string[] ActionKeys={"start","lock","yes","no","refund","confirm"};
    public static readonly string[] Commands={"lock prediction","resolve yes","resolve no","refund prediction","confirm refund","go back","stop repeat"};
    const float SettlementConfidence=.88f;
    static string Id(){return Guid.NewGuid().ToString("N");}
    public Controller(Settings config,IChannel channel){cfg=config;remote=channel;live=channel.Live;blocked=live;}
    public void Notify(string s){message=s;++messageId;}
    public Request Intent(string a){
        return new Request {a=a,round=current?.id??"",confirm=ticket,context=context,id=cfg.presets.FirstOrDefault()?.id};
    }
    public IEnumerable<string> Phrases(){return cfg.presets.Select(x=>x.alias).Concat(Commands);}
    public void Spoken(Request capture,string phrase,float confidence){
        if(!cfg.voice||String.IsNullOrEmpty(phrase)||confidence<.78f||float.IsNaN(confidence))
            throw new InvalidOperationException("Didn't catch that. Hold the key and try again.");
        if(capture.context!=context||capture.round!=(current?.id??"")||capture.confirm!=ticket)
            throw new InvalidOperationException("Prediction changed. Try again.");
        phrase=phrase.Trim().ToLowerInvariant();
        var item=cfg.presets.FirstOrDefault(p=>p.alias==phrase);
        if(item!=null){capture.a="start";capture.id=item.id;}
        else if(phrase=="lock prediction")capture.a="lock";
        else if(phrase=="resolve yes"||phrase=="resolve no"){
            Require(confidence>=SettlementConfidence,"Winner unclear. Hold the key and repeat the full command.");
            capture.a=phrase=="resolve yes"?"yes":"no";
            Execute(capture,true);
            return;
        }
        else if(phrase=="refund prediction")capture.a="refund";
        else if(phrase=="go back")capture.a="back";
        else if(phrase=="stop repeat")capture.a="stop";
        else if(pending=="refund"&&phrase=="confirm refund"&&confidence>=SettlementConfidence)capture.a="confirm";
        else throw new InvalidOperationException("No matching command. Nothing changed.");
        Run(capture);
    }
    void Clear(){pending=null;ticket="";until=0;}
    void Stop(){repeat=false;next=0;}
    void Reset(){Clear();Stop();current=null;external=false;lastPreset=null;}
    public void Switch(){
        Reset();live=remote.Live;context=Id();blocked=live;syncAt=0;history.Clear();
    }
    public void Fault(){
        if(remote.Live){blocked=true;Clear();Stop();syncAt=Clock()+4500;}
    }
    public void Pulse(){
        long now=Clock();
        if(live!=remote.Live)Switch();
        if(pending!=null&&now>=until){Clear();Notify("Confirmation expired. No points moved.");}
        if(live&&now>=syncAt){
            syncAt=now+((current==null&&!external)?9000:2500);
            Round actual=remote.Read();
            if(actual?.id!=current?.id){
                if(current!=null||actual!=null){Reset();current=actual;}
            }else if(actual!=null)current=actual;
            external=current!=null&&current.external;
            blocked=false;
        } else if(!live&&current!=null&&now>=current.end)current.locked=true;
        if(next>0&&now>=next&&!blocked){
            next=0;
            if(!repeat||current!=null||!cfg.presets.Any(v=>v.id==lastPreset)){Stop();return;}
            Request req=Intent("start");req.id=lastPreset;
            try{Run(req);}catch{Stop();throw;}
        }
    }
    static void Require(bool ok,string why="That action is no longer available."){
        if(!ok)throw new InvalidOperationException(why);
    }
    void Store(Preset v){
        Require(v!=null);
        v.q=(v.q??"").Trim();
        v.alias=Regex.Replace((v.alias??"").ToLowerInvariant().Trim()," +"," ");
        Require(v.q.Length>0&&v.q.Length<=45&&!v.q.Any(Char.IsControl),"Use a question of 1–45 characters.");
        Require(v.sec>=1&&v.sec<=1800&&v.art>=0&&v.art<6,"Choose 1–1800 seconds and an icon.");
        Require(Regex.IsMatch(v.alias,@"\A[a-z ]{1,28}\z")&&!Commands.Contains(v.alias)&&v.alias!="confirm yes"&&v.alias!="confirm no"&&!cfg.presets.Any(x=>x.alias==v.alias&&x.id!=v.id),"Give each preset a unique English shortcut.");
        if(String.IsNullOrEmpty(v.id)){v.id=Id();cfg.presets.Add(v);}
        else {int index=cfg.presets.FindIndex(p=>p.id==v.id);Require(index>=0);cfg.presets[index]=v;}
        Persist();
    }
    void Configure(Request r){
        Require(r.keys!=null&&r.keys.Length==6);
        var binding=Shortcut.Parse(r.ptt);
        Require(binding!=null,"Choose a valid push-to-talk shortcut.");
        Require(r.keys.All(s=>s!=null&&Regex.IsMatch(s,@"\AF([1-9]|1[0-9]|2[0-4])\z")),"Choose a function key for each action.");
        if(r.hotkeys){
            Require(r.keys.Distinct().Count()==6,"Pick a different key for each action.");
            Require(!r.keys.Contains(binding.Primary),"This key is assigned to an action. Choose another key.");
        }
        cfg.ptt=r.ptt;cfg.keys=r.keys;cfg.hotkeys=r.hotkeys;cfg.voice=r.voice;
        Persist();Clear();
    }
    void Settle(string result){
        Clear();
        Round finished=live?remote.Update(current,result):current;
        history.Insert(0,new Result {q=finished.q,result=result=="refund"?"Refunded":(result=="yes"?finished.yes:finished.no)+" won",points=finished.y+finished.n,demo=!live});
        if(history.Count>20)history.RemoveAt(20);
        Notify(history[0].result+(live?"":" · Demo"));
        current=null;syncAt=Clock()+1500;
        if(repeat&&result!="refund")next=Clock()+10000;else Stop();
    }
    // Only recognized speech can request immediate settlement. Dock requests
    // and action keys always use the manual preview and its confirmation ticket.
    public void Run(Request r)=>Execute(r,false);
    void Execute(Request r,bool spokenWinner){
        Require(r.context==context,"The connection changed. Try again.");
        if(pending!=null&&Clock()>=until){Clear();Notify("Confirmation expired. No points moved.");}
        if(r.a=="settings"){Configure(r);return;}
        if(r.a=="stop"){Stop();return;}
        Require(!blocked&&!external&&live==remote.Live,"Wait for Twitch to sync first.");
        Require((current?.id??"")==r.round,"Prediction changed. Check the current round.");
        if(r.a=="start"||r.a=="save"||r.a=="remove"){
            Require(current==null&&next==0,"Finish the current round first.");
            if(r.a=="save"){Store(r.preset);return;}
            if(r.a=="remove"){Require(cfg.presets.RemoveAll(p=>p.id==r.id)>0);Persist();return;}
            Preset v=cfg.presets.FirstOrDefault(p=>p.id==r.id);
            Require(v!=null,"Create a preset first.");
            current=live?remote.Start(v):new Round{id=Id(),q=v.q,y=848300,n=399200,users=382,end=Clock()+1000L*v.sec};
            external=current.external;
            if(live&&!external)Notify("Twitch accepted the prediction.");
            lastPreset=v.id;syncAt=Clock()+1800;return;
        }
        Require(current!=null,"Start a prediction first.");
        if(r.a=="back"){Require(r.confirm==ticket);Clear();return;}
        if(r.a=="repeat"){
            Require(lastPreset!=null,"Only predictions started here can repeat.");
            repeat=!repeat;return;
        }
        if(r.a=="confirm"){
            Require(pending!=null&&ticket==r.confirm&&Clock()<until,"That confirmation is no longer valid.");
            Settle(pending);
            return;
        }
        if(spokenWinner)Require(r.confirm==ticket,"Prediction changed. Try again.");
        if(spokenWinner&&pending!=null){
            Require(pending==r.a&&current.locked,"Choose Go back before changing the result.");
            Settle(r.a);
            return;
        }
        Require(pending==null,"Confirm or say “go back” first.");
        Require(r.a=="yes"||r.a=="no"||r.a=="lock"||r.a=="refund");
        if(r.a!="refund"&&!current.locked){
            if(live)current=remote.Update(current,"lock");else current.locked=true;
            external=current.external;
            Require(!external&&current.locked&&current.id==r.round,"Verify the lock on Twitch.");
        }
        if(r.a=="lock")return;
        if(spokenWinner){Settle(r.a);return;}
        pending=r.a;ticket=Id();until=Clock()+15000;
    }
}
}
