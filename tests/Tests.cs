using System;
using System.Linq;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Text.Json;
using PredictShift;

class Fake : HttpMessageHandler {
    public string Status="ACTIVE",Id="r1";
    public bool Empty=true,Denied,Reject,Foreign;
    public int PostCount,PatchCount,RefreshCount;
    public string last="";
    public string[] Titles={"Yes","No"};
    public bool ReverseOnLock;
    public bool DuplicateId;
    public string Winner=null;
    static HttpResponseMessage Reply(object x,int code=200)=>new HttpResponseMessage((HttpStatusCode)code){Content=new StringContent(Json.Write(x))};
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage req,CancellationToken token){
        var path=req.RequestUri.AbsolutePath;
        last=req.Content==null?"":await req.Content.ReadAsStringAsync();
        if(path.EndsWith("device"))return Reply(new{device_code="dev",user_code="TEST",interval=5,expires_in=200});
        if(path.EndsWith("token")){
            if(last.Contains("grant_type=refresh_token"))RefreshCount++;
            return Reply(new{access_token="new-access",refresh_token="new-refresh"});
        }
        if(path.EndsWith("validate"))return Reply(new{client_id="mockclient123",user_id="127",login="test",scopes=new[]{"channel:manage:predictions"}});
        if(path.EndsWith("revoke"))return Reply(new{});
        Suite.Assert(req.Headers.GetValues("Client-Id").Single()=="mockclient123","Client ID");
        Suite.Assert(req.Headers.Authorization.Scheme=="Bearer","Bearer");
        if(Denied){Denied=false;return Reply(new{},401);}
        if(Reject){Reject=false;return Reply(new{},503);}
        if(req.Method==HttpMethod.Post){
            PostCount++;
            using var doc=JsonDocument.Parse(last);
            Suite.Assert(doc.RootElement.GetProperty("broadcaster_id").GetString()=="127","broadcaster ID");
            Suite.Assert(doc.RootElement.GetProperty("prediction_window").GetInt32()>0,"duration");
            Titles=doc.RootElement.GetProperty("outcomes").EnumerateArray().Select(x=>x.GetProperty("title").GetString()).ToArray();
            Suite.Assert(Titles.Length>=2&&Titles.Length<=10,"outcome count");
            Empty=false;Status="ACTIVE";Winner=null;
        }
        if(req.Method.Method=="PATCH"){
            PatchCount++;
            using var doc=JsonDocument.Parse(last);
            Suite.Assert(doc.RootElement.GetProperty("id").GetString()==Id,"stable round ID");
            Status=doc.RootElement.GetProperty("status").GetString();
            if(ReverseOnLock&&Status=="LOCKED")Array.Reverse(Titles);
            if(Status=="RESOLVED")Winner=doc.RootElement.GetProperty("winning_outcome_id").GetString();
        }
        if(Empty)return Reply(new{data=Array.Empty<int>()});
        return Reply(new{data=new[]{new{id=Id,broadcaster_id="127",status=Status,created_at="2026-12-23T21:00:00Z",prediction_window=120,title="Win?",
            outcomes=Titles.Select((name,i)=>new{id=i==0||DuplicateId?"first":i==1?"second":"id-"+(i+1),
            title=i==0&&Foreign?"A":name,users=i==0?123:7,channel_points=i==0?777:29}).ToArray()}}});
    }
}
class Suite {
    static int count;
    public static void Assert(bool ok,string name){if(!ok)throw new Exception(name);count++;}
    static void Refused(Action fn,string why){try{fn();}catch(InvalidOperationException){count++;return;}catch(Failed){count++;return;}throw new Exception("Accepted "+why);}
    static void Main(string[] args){
        if(args.Contains("--serve")){
            bool publisher=args.Contains("--publisher");
            var s=new Settings{secret="test-only",client=publisher?"mockclient123":""};
            var host=new Host(s,File.ReadAllText("out/Dock.html"),()=>{},new Twitch(s,()=>{},new Fake()),publisher?0:17641,new Updates(new ReleaseFeed()));
            host.DownloadInstaller=url=>Console.WriteLine("installer "+url);
            host.OpenUrl=url=>Console.WriteLine("browser "+url);
            host.Start();Console.WriteLine("ready "+host.Port);Console.Out.Flush();
            Thread.Sleep(90000);host.Stop();return;
        }
        ReleaseFeed.Run();
        foreach(var key in new[]{("F8",119),("V",86),("Space",32),("Left Ctrl",162),("Right Alt",165),("Mouse 4",5),("Mouse 5",6),("Middle click",4),("Num 2",98),("F24",135),("9",57),("Backtick",192)}){
            var b=Shortcut.Parse(key.Item1);
            Assert(b!=null&&b.IsDown(n=>n==key.Item2)&&!b.IsDown(n=>false),"key mapping "+key.Item1);
        }
        var chord=Shortcut.Parse("Ctrl+Alt+Shift+V");
        int[] allKeys={17,18,16,86};
        Assert(chord.IsDown(allKeys.Contains),"complete chord");
        foreach(int missing in allKeys)Assert(!chord.IsDown(n=>n!=missing),"release any part of chord");
        foreach(string bad in new string[]{null,"","F0","F25","Ctrl","Ctrl+Ctrl+V","Shift+Alt+X","Ctrl+Mouse 1","__proto__","Esc","Ctrl+Right Ctrl","Ctrl+V+F4"})Assert(Shortcut.Parse(bad)==null,"reject invalid key");
        long now=100000;
        var config=new Settings();
        var fake=new Fake();var remote=new Twitch(config,()=>{},fake);
        var ctrl=new Controller(config,remote){Clock=()=>now};
        void Do(string a)=>ctrl.Run(ctrl.Intent(a));
        void Speak(string text,float conf=.98f)=>ctrl.Spoken(ctrl.Intent("speech"),text,conf);
        var bind=ctrl.Intent("settings");
        bind.ptt="Ctrl+F6";bind.hotkeys=true;
        Refused(()=>ctrl.Run(bind),"action and PTT conflict");
        Assert(config.ptt=="F8","invalid assignment keeps existing key");
        bind.ptt="Ctrl+Mouse 4";ctrl.Run(bind);
        Assert(config.ptt=="Ctrl+Mouse 4","custom chord saved");
        bind.ptt="F8";bind.hotkeys=false;ctrl.Run(bind);
        Refused(()=>Speak("win game",.20f),"low confidence");
        Refused(()=>Speak("free text"),"unknown phrase");
        Speak("win game");Assert(ctrl.current.q==config.presets[0].q,"preset start");
        Refused(()=>Do("start"),"second prediction");
        Speak("lock prediction");Assert(ctrl.current.locked,"lock");
        Assert(!ctrl.Phrases().Contains("confirm yes")&&!ctrl.Phrases().Contains("confirm no"),"retired prompts removed");
        var old=ctrl.Intent("speech");
        Refused(()=>Speak("resolve yes",.81f),"weak winner");
        Refused(()=>Speak("resolve no",float.NaN),"invalid confidence");
        Assert(ctrl.pending==null&&ctrl.history.Count==0,"unclear speech does not queue a result");
        Speak("resolve yes");
        Assert(ctrl.current==null&&ctrl.pending==null&&ctrl.ticket==""&&ctrl.history.Single().result=="Yes won","locked YES in one press");
        Refused(()=>ctrl.Spoken(old,"resolve yes",1f),"repeat of same press");
        Refused(()=>Speak("confirm yes"),"retired phrase");
        Speak("ten kills");
        Refused(()=>ctrl.Spoken(old,"resolve no",1f),"previous round");
        Refused(()=>Speak("resolve no",.87f),"weak winner before lock");
        Assert(!ctrl.current.locked&&ctrl.pending==null,"weak command leaves voting open");
        Speak("Resolve No");
        Assert(ctrl.current==null&&ctrl.history.Count==2&&ctrl.history.First().result=="No won","open NO in one press");
        Refused(()=>Do("confirm"),"duplicate");
        Do("start");Do("yes");
        Assert(ctrl.pending=="yes"&&ctrl.history.Count==2,"manual selection still asks");
        Refused(()=>Speak("confirm yes"),"removed confirmation");
        Refused(()=>Speak("resolve no"),"conflicting manual choice");
        now+=15001;
        Refused(()=>Do("confirm"),"expired confirmation");
        ctrl.Pulse();Assert(ctrl.pending==null,"expiry cleared");
        Do("no");var ticket=ctrl.Intent("confirm");Speak("go back");Do("no");
        Refused(()=>ctrl.Run(ticket),"earlier confirmation");
        Speak("resolve no");Assert(ctrl.current==null&&ctrl.history.First().result=="No won","matching winner for manual choice");
        Do("start");Do("repeat");Speak("refund prediction");
        Assert(ctrl.pending=="refund"&&ctrl.current!=null,"refund still needs second action");
        Refused(()=>Speak("resolve yes"),"no win during pending refund");
        Refused(()=>Speak("confirm refund",.82f),"weak refund");
        Speak("confirm refund");
        Assert(!ctrl.repeat&&ctrl.next==0&&ctrl.history.First().result=="Refunded","refund does not repeat");
        Do("start");Do("repeat");Speak("resolve yes");
        Assert(ctrl.next==now+10000,"repeat delay");
        now+=9999;ctrl.Pulse();Assert(ctrl.current==null,"repeat not early");
        now++;ctrl.Pulse();Assert(ctrl.current!=null&&ctrl.repeat,"one new prediction");
        now+=120000;ctrl.Pulse();Assert(ctrl.current.locked,"timed close");Do("refund");Do("confirm");
        var save=ctrl.Intent("save");
        save.preset=new Preset("","Another question?","confirm yes",10,0);
        Refused(()=>ctrl.Run(save),"reserved word");save.preset.alias="ten kills";
        Refused(()=>ctrl.Run(save),"duplicate");save.preset.alias="another game";save.preset.sec=1801;
        Refused(()=>ctrl.Run(save),"duration");save.preset.sec=30;ctrl.Run(save);
        Speak("another game");Assert(ctrl.current.q=="Another question?","new preset");
        var stale=ctrl.Intent("lock");
        remote.Begin("mockclient123");
        Assert(remote.code=="TEST","device flow initiated");
        typeof(Twitch).GetField("nextCheck",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).SetValue(remote,0L);
        Assert(remote.PollLogin()&&remote.login=="test","mock login");
        ctrl.Pulse();Refused(()=>ctrl.Run(stale),"stale practice command after login");
        Do("start");Assert(fake.PostCount==1&&ctrl.current.users==130,"Helix start and stats");
        Refused(()=>Speak("resolve no",.81f),"weak command while live");
        Assert(fake.PatchCount==0,"unclear voice sends no update");
        var firstSpeech=ctrl.Intent("speech");
        Speak("resolve yes");
        Assert(fake.PatchCount==2&&fake.Status=="RESOLVED"&&fake.last.Contains("\"winning_outcome_id\":\"first\""),"one YES phrase locks then settles");
        Assert(ctrl.current==null&&ctrl.pending==null&&ctrl.history.Count==1,"one YES in history");
        fake.Id="r2";Do("start");Do("lock");
        Refused(()=>ctrl.Spoken(firstSpeech,"resolve no",.99f),"stale live phrase");
        Speak("resolve no");
        Assert(fake.PatchCount==4&&fake.Status=="RESOLVED"&&fake.last.Contains("\"winning_outcome_id\":\"second\""),"locked NO pays once without a second lock");
        fake.Id="r2b";Do("start");Do("no");
        Assert(fake.Status=="LOCKED"&&ctrl.pending=="no","button still waits for confirmation");
        Do("confirm");
        Assert(fake.last.Contains("\"winning_outcome_id\":\"second\""),"manual NO");
        fake.Id="r3";Do("start");Do("refund");Do("confirm");
        Assert(fake.Status=="CANCELED"&&!fake.last.Contains("winning_outcome_id"),"refund");
        fake.Id="r4";Do("start");Do("yes");fake.Id="r5";now+=5000;ctrl.Pulse();
        Assert(ctrl.pending==null&&ctrl.current.id=="r5","external change clears confirmation");
        Refused(()=>Do("confirm"),"cross prediction payout");
        fake.Denied=true;now+=5000;ctrl.Pulse();Assert(fake.RefreshCount==1,"access refresh");
        fake.Foreign=true;now+=5000;ctrl.Pulse();Refused(()=>Do("no"),"nonstandard outcomes");fake.Foreign=false;
        now+=5000;ctrl.Pulse();Do("no");fake.Reject=true;Refused(()=>Do("confirm"),"rejected payout");
        Assert(ctrl.pending==null&&ctrl.current!=null,"failed request not marked paid");
        var paid=ctrl.history.Count;
        fake.Reject=true;Refused(()=>Speak("resolve no"),"voice payout failed");
        Assert(ctrl.current!=null&&ctrl.pending==null&&ctrl.history.Count==paid,"failed voice settlement leaves history unchanged");
        fake.Status="ACTIVE";now+=5000;ctrl.Pulse();
        fake.Reject=true;Refused(()=>Speak("resolve yes"),"voice lock failed");
        Assert(ctrl.current!=null&&!ctrl.current.locked&&fake.Status=="ACTIVE"&&ctrl.history.Count==paid,"failed lock never settles");
        // Valid custom Twitch rounds can be managed even when started outside the dock.
        fake.Titles=new[]{"Top 5","Top 10","Top 20","Other"};fake.Id="outside";fake.Status="ACTIVE";
        now+=10000;ctrl.Pulse();
        Assert(!ctrl.external&&!ctrl.CanRepeat&&ctrl.current.outcomes.Length==4,"outside four-choice round");
        int before=fake.PatchCount;
        Refused(()=>Speak("resolve yes"),"binary command on non-binary round");
        Refused(()=>Speak("resolve option five"),"nonexistent fifth option");
        Refused(()=>Speak("resolve option three",.82f),"weak multi command");
        Refused(()=>Do("opt0"),"invalid index");Refused(()=>Do("yes"),"wrong hotkey");
        Assert(fake.PatchCount==before,"no lock on invalid actions");
        Speak("resolve option three");
        Assert(fake.Winner=="id-3"&&ctrl.history[0].winner=="Top 20"&&ctrl.history[0].points==864,"correct Twitch ID, total and label");
        fake.Id="new-ten";fake.Status="ACTIVE";fake.Titles=Enumerable.Range(1,10).Select(n=>"Place "+n).ToArray();
        now+=11000;ctrl.Pulse();Do("lock");Do("opt10");var tenTicket=ctrl.Intent("confirm");
        Refused(()=>Speak("resolve option three"),"conflicting numbered command");
        ctrl.Run(tenTicket);Assert(fake.Winner=="id-10","tenth manual outcome");
        Refused(()=>ctrl.Run(tenTicket),"duplicate manual payout");
        fake.Id="swap";fake.Status="ACTIVE";fake.ReverseOnLock=true;fake.Winner=null;
        now+=10000;ctrl.Pulse();Refused(()=>Speak("resolve option two"),"changed order at lock");
        Assert(fake.Winner==null&&ctrl.blocked,"changed choices blocked");
        fake.ReverseOnLock=false;now+=10000;ctrl.Pulse();Do("opt2");
        var staleTicket=ctrl.Intent("confirm");Array.Reverse(fake.Titles);now+=10000;ctrl.Pulse();
        Refused(()=>ctrl.Run(staleTicket),"reordered answer after manual selection");
        fake.DuplicateId=true;now+=10000;ctrl.Pulse();
        Assert(ctrl.external,"duplicate outcome IDs blocked");
        fake.DuplicateId=false;fake.Empty=true;now+=10000;ctrl.Pulse();
        foreach(var invalid in new[]{new[]{"One"},new[]{"X"," x "},new[]{"A"," "},new[]{"X",new string('x',26)},Enumerable.Range(0,11).Select(i=>"x"+i).ToArray()}){
            var bad=ctrl.Intent("save");bad.preset=new Preset("","Invalid?","invalid test",10,1){answers=invalid};
            Refused(()=>ctrl.Run(bad),"invalid answers");
        }
        var custom=ctrl.Intent("save");
        custom.preset=new Preset("","Our placement?","último círculo",90,1){answers=new[]{"First","Second","Third","Other"}};
        ctrl.Run(custom);
        var foreign=ctrl.Intent("settings");foreign.lang="xx-XX";Refused(()=>ctrl.Run(foreign),"unknown language");
        foreach(var entry in Language.All){
            string lang=entry.Key;Language l=entry.Value;
            var options=ctrl.Intent("settings");options.lang=lang;ctrl.Run(options);
            Assert(config.presets[0].q==l.questions[0]&&config.presets.Last().alias=="último círculo","starter translation and custom preservation "+lang);
            Assert(config.presets.All(x=>x.alias.Length<=28&&x.q.Length<=45),"starter limits");
            fake.Id=lang+"-multi";Speak("último círculo");
            Assert(fake.Titles.SequenceEqual(custom.preset.answers)&&ctrl.Phrases().Contains(l.Option(2)),"create four outcomes and voice "+lang);
            Speak(l.Option(2));Assert(fake.Winner=="id-3","numbered settlement "+lang);
            fake.Id=lang+"-binary";Speak(l.aliases[0]);Assert(fake.Titles.SequenceEqual(l.pair),"local yes no "+lang);
            Speak(l.commands[1]);Assert(fake.Winner=="first","local resolve yes "+lang);
            fake.Id=lang+"-refund";Speak(l.aliases[1]);Speak(l.commands[3]);Speak(l.commands[4]);
            Assert(fake.Status=="CANCELED","translated refund "+lang);
            var cfg2=Json.Parse<Settings>(Json.Write(config));
            Assert(cfg2.lang==lang&&cfg2.presets.Last().answers.Length==4,"saved settings "+lang);
            var reserved=ctrl.Intent("save");reserved.preset=new Preset("","Bad?",l.Option(2),60,1);
            Refused(()=>ctrl.Run(reserved),"reserved numbered command "+lang);
        }
        Assert(Language.Matches("es-ES","es-MX")&&Language.Matches("fr-FR","fr-CA")&&Language.Matches("pt-BR","pt-BR")&&!Language.Matches("pt-BR","pt-PT")&&!Language.Matches("de-DE","en-US"),"installed recognizer selection");
        var backEnglish=ctrl.Intent("settings");backEnglish.lang="en-US";ctrl.Run(backEnglish);
        remote.Logout();ctrl.Pulse();Assert(!remote.Live&&ctrl.current==null,"logout reset");
        var hostTest=new Host(config,"",()=>{},remote);
        var reply=hostTest.Handle(new Request{a="state"});
        Assert(!reply.Contains(config.secret)&&!reply.Contains("new-access")&&!reply.Contains("new-refresh"),"credentials isolated");
        var demo=new Host(new Settings(),"",()=>{});
        demo.Handle(new Request{a="state",editing=true});
        Assert(demo.Editing&&demo.Prepare(out var suppressed)==null,"disable shortcuts during capture");
        demo.Handle(new Request{a="state"});
        Assert(!demo.Editing&&demo.Prepare(out var resumed)!=null,"resume after saving");
        var emptyState=JsonDocument.Parse(demo.Handle(new Request{a="state"})).RootElement.GetProperty("data");
        Assert(!emptyState.GetProperty("configured").GetBoolean(),"unconfigured practice mode");
        string denied=demo.Handle(new Request{a="login",context=emptyState.GetProperty("context").GetString()});
        Assert(denied.Contains("Practice build"),"unconfigured login blocked");
        Assert(hostTest.Prepare(out var ignored)==null&&ignored==null,"no signed-out microphone capture");
        var initialContext=JsonDocument.Parse(reply).RootElement.GetProperty("data").GetProperty("context").GetString();
        string notConnected=hostTest.Handle(new Request{a="start",id="1",context=initialContext});
        Assert(notConnected.Contains("Sign in with Twitch")&&!notConnected.Contains("848300"),"no signed-out practice round");
        hostTest.Spoken(new Request{a="speech",context=initialContext},"win game",.99f);
        Assert(hostTest.Handle(new Request{a="state"}).Contains("\"current\":null"),"no signed-out spoken starts");
        var training=hostTest.Handle(new Request{a="practice",context=initialContext});
        Assert(training.Contains("\"practice\":true"),"practice opt in");
        Assert(hostTest.Prepare(out var voice)!=null,"practice enables speech");
        hostTest.Spoken(voice,"win game",.99f);
        Assert(hostTest.Handle(new Request{a="state"}).Contains("848300"),"explicit practice only");
        reply=hostTest.Handle(new Request{a="state"});
        string authUrl=null;
        hostTest.OpenUrl=u=>authUrl=u;
        var oldContext=JsonDocument.Parse(reply).RootElement.GetProperty("data").GetProperty("context").GetString();
        var signIn=hostTest.Handle(Json.Parse<Request>("{\"a\":\"login\",\"context\":\""+oldContext+"\",\"client\":\"notThePublisher\"}"));
        Assert(signIn.Contains("\"current\":null")&&signIn.Contains("\"practice\":false"),"clear sample state when login starts");
        Assert(hostTest.Prepare(out var noMic)==null,"block commands during device approval");
        Assert(!signIn.Contains("mockclient123")&&config.client=="mockclient123","app ID controlled by publisher only");
        Assert(authUrl=="https://www.twitch.tv/activate?public=true&device-code=TEST","one-click login in browser");
        Assert(!signIn.Contains("device_code")&&!signIn.Contains("access_token"),"no device token in UI");
        hostTest.Handle(new Request{a="cancelLogin",context=JsonDocument.Parse(signIn).RootElement.GetProperty("data").GetProperty("context").GetString()});
        Assert(remote.code=="","login cancellation");
        Assert(hostTest.Prepare(out var cancelMic)==null,"no fallback to demo after cancel");
        Console.WriteLine("PASS "+count+" checks, including mock Helix HTTP and voice intents");
    }
}
