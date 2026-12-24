using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace PredictShift {
public class Preset {
    public string id, q, alias;
    public int sec, art;
    public string[] answers;
    public string[] Labels(string lang)=>answers??Language.Get(lang).pair;
    public Preset() {}
    public Preset(string id,string title,string shortcut,int seconds,int icon) {
        this.id=id; q=title; alias=shortcut; sec=seconds; art=icon;
    }
}
public class Options {
    public bool voice=true,hotkeys=false,notifyUpdates=false;
    public string ptt="F8",lang=Language.Default;
    public string[] keys={"F6","F7","F9","F10","F11","F12"};
}
public class Settings : Options {
    public List<Preset> presets=new List<Preset> {
        new Preset("1","Will we win this game?","win game",120,0),
        new Preset("2","Will we get 10+ kills?","ten kills",90,1),
        new Preset("3","Will we finish top 5?","top five",120,2),
        new Preset("4","Will we survive off spawn?","survive spawn",60,3)
    };
    public long lastUpdateCheck;
    public string availableTag="",dismissedTag="";
    public string client="", access="", refresh="";
#if !PORTABLE_TEST
    [System.Web.Script.Serialization.ScriptIgnore]
#endif
    public string secret=Guid.NewGuid().ToString("N");
}
public class Round {
    public string id,q;
    public Choice[] outcomes;
    public bool binary=>outcomes!=null&&Language.Binary(outcomes.Select(x=>x.title).ToArray());
    public int Index(string action){
        if(outcomes==null)return -1;
        if(binary&&(action=="yes"||action=="no"))return action=="yes"?0:1;
        for(int i=0;i<outcomes.Length;i++)if(action=="opt"+(i+1))return i;
        return -1;
    }
    public bool SameChoices(Round other)=>other!=null&&id==other.id&&external==other.external&&
        (external||outcomes!=null&&other.outcomes!=null&&outcomes.Length==other.outcomes.Length&&
         outcomes.Select((v,i)=>v.id==other.outcomes[i].id&&v.title==other.outcomes[i].title).All(ok=>ok));
    public static Round Practice(Preset v,string lang,long now,string id){
        var choices=v.Labels(lang).Select((title,i)=>new Choice{title=title,id="demo"+i,
            users=i==0?251:i==1?131:80/i,channel_points=i==0?848300:i==1?399200:330000/i}).ToArray();
        return new Round{id=id,q=v.q,outcomes=choices,users=choices.Sum(x=>x.users),end=now+1000L*v.sec};
    }
    public long end,users;
    public bool locked,external;
}
public class Result { public string q,result,winner; public long points; public bool demo; }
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
    public bool CanRepeat=>lastPreset!=null;
    bool live;
    long syncAt;
    public static readonly string[] ActionKeys={"start","lock","yes","no","refund","confirm"};
    Language Speech=>Language.Get(cfg.lang);
    const float SettlementConfidence=.88f;
    static string Id(){return Guid.NewGuid().ToString("N");}
    public Controller(Settings config,IChannel channel){cfg=config;if(!Language.All.ContainsKey(cfg.lang??""))cfg.lang=Language.Default;remote=channel;live=channel.Live;blocked=live;}
    public void Notify(string s){message=s;++messageId;}
    public Request Intent(string a){
        return new Request {a=a,lang=cfg.lang,round=current?.id??"",confirm=ticket,context=context,id=cfg.presets.FirstOrDefault()?.id};
    }
    public IEnumerable<string> Phrases(){
        var cmd=Speech.commands;
        if(current==null){
            if(next>0){yield return cmd[6];yield break;}
            foreach(var v in cfg.presets)yield return v.alias;
            yield break;
        }
        if(external)yield break;
        if(pending!=null)yield return cmd[5];
        if(pending=="refund"){yield return cmd[4];yield break;}
        if(pending==null){
            if(!current.locked)yield return cmd[0];
            yield return cmd[3];
            if(repeat)yield return cmd[6];
        }
        for(int i=0;i<current.outcomes.Length;i++){
            if(pending!=null&&current.Index(pending)!=i)continue;
            if(current.binary)yield return cmd[i+1];
            yield return Speech.Option(i);
        }
    }
    public void Spoken(Request capture,string phrase,float confidence){
        Require(cfg.voice&&!String.IsNullOrWhiteSpace(phrase)&&confidence>=.78f&&confidence<=1f,
                "Didn't catch that. Hold the key and try again.");
        Require(capture.context==context&&capture.lang==cfg.lang&&capture.round==(current?.id??"")&&capture.confirm==ticket,
                "Prediction changed. Try again.");
        phrase=Language.Normalize(phrase);
        Require(Phrases().Contains(phrase),"No matching command. Nothing changed.");
        if(current==null&&next==0){
            var item=cfg.presets.FirstOrDefault(p=>p.alias==phrase);
            Require(item!=null);capture.a="start";capture.id=item.id;
        }else{
            var c=Speech.commands;
            if(phrase==c[0])capture.a="lock";
            else if(phrase==c[3])capture.a="refund";
            else if(phrase==c[5])capture.a="back";
            else if(phrase==c[6])capture.a="stop";
            else {
                Require(confidence>=SettlementConfidence,"Winner unclear. Hold the key and repeat the full command.");
                if(phrase==c[4]&&pending=="refund")capture.a="confirm";
                else{
                    int i=phrase==c[1]?0:phrase==c[2]?1:Array.FindIndex(Speech.numbers,n=>phrase==Speech.prefix+" "+n);
                    Require(i>=0&&current!=null&&i<current.outcomes.Length);
                    capture.a=current.binary?(i==0?"yes":"no"):"opt"+(i+1);
                    Execute(capture,true);return;
                }
            }
        }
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
            if(actual?.id!=current?.id||(actual!=null&&!actual.SameChoices(current))){
                if(current!=null||actual!=null){Reset();current=actual;context=Id();}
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
        v.alias=Language.Normalize(v.alias);
        Require(v.q.Length>0&&v.q.Length<=45&&!v.q.Any(Char.IsControl),"Use a question of 1–45 characters.");
        Require(v.sec>=1&&v.sec<=1800&&v.art>=0&&v.art<6,"Choose 1–1800 seconds and an icon.");
        Require(Regex.IsMatch(v.alias,@"\A[\p{L}\p{M} '’-]{1,28}\z")&&v.alias.Any(Char.IsLetter)&&!Language.Reserved(v.alias)&&
            !cfg.presets.Any(x=>x.alias==v.alias&&x.id!=v.id),"Choose a unique voice shortcut.");
        var labels=v.Labels(cfg.lang).Select(x=>(x??"").Trim().Normalize()).ToArray();
        Require(labels.Length>=2&&labels.Length<=10&&labels.All(x=>x.Length>0&&x.Length<=25&&!x.Any(Char.IsControl))&&
            labels.Distinct(StringComparer.OrdinalIgnoreCase).Count()==labels.Length,"Enter 2–10 unique answers of 1–25 characters.");
        v.answers=v.answers==null?null:labels;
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
        Require(Language.All.ContainsKey(r.lang??""),"Choose a supported language.");
        if(r.lang!=cfg.lang){Language.SwitchDefaults(cfg,r.lang);context=Id();Notify("");}
        cfg.ptt=r.ptt;cfg.keys=r.keys;cfg.hotkeys=r.hotkeys;cfg.voice=r.voice;
        if(!cfg.notifyUpdates&&r.notifyUpdates)cfg.dismissedTag="";
        cfg.notifyUpdates=r.notifyUpdates;
        Persist();Clear();
    }
    void Settle(string result){
        int index=current.Index(result);
        Require(result=="refund"||index>=0);
        Clear();
        Round finished=live?remote.Update(current,result):current;
        Require(current.SameChoices(finished),"Check the latest result on Twitch.");
        string winner=result=="refund"?null:finished.outcomes[index].title;
        history.Insert(0,new Result {q=finished.q,winner=winner,result=winner==null?"Refunded":winner+" won",points=finished.outcomes.Sum(x=>x.channel_points),demo=!live});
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
            current=live?remote.Start(v):Round.Practice(v,cfg.lang,Clock(),Id());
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
        Require(current.Index(r.a)>=0||r.a=="lock"||r.a=="refund");
        Require(r.confirm==ticket,"Prediction changed. Try again.");
        if(current.binary&&current.Index(r.a)>=0)r.a=current.Index(r.a)==0?"yes":"no";
        if(r.a!="refund"&&!current.locked){
            if(live){
                Round locked=remote.Update(current,"lock");
                if(!current.SameChoices(locked)){Fault();throw new Failed("Prediction changed. Try again.");}
                current=locked;
            }else current.locked=true;
            external=current.external;
            Require(!external&&current.locked&&current.id==r.round,"Verify the lock on Twitch.");
        }
        if(r.a=="lock")return;
        if(spokenWinner){Settle(r.a);return;}
        pending=r.a;ticket=Id();until=Clock()+15000;
    }
}
}
