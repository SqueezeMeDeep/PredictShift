using System;
using System.Net;
using System.Net.Sockets;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PredictShift {
public class Host {
    public int Port=>((IPEndPoint)server.LocalEndpoint).Port;
    string Address=>"http://127.0.0.1:"+Port;
    readonly Settings cfg;
    readonly Twitch twitch;
    readonly Updates updates;
    readonly Action saveSettings;
    public Func<bool> OnAir=()=>false;
    public Action<string> DownloadInstaller=delegate{};
    bool checking;
    string checkStatus="";
    int generation;
    bool Quiet=>ctl.current!=null||ctl.next>0||ctl.blocked||twitch.code!=""||OnAir();
    bool HasUpdate=>Updates.Newer(cfg.availableTag);
    void CheckUpdates(bool manual){
        if(stopped||checking)return;
        if(!manual){
            long age=Controller.Now()-cfg.lastUpdateCheck;
            if(!cfg.notifyUpdates||(age>=0&&age<Updates.Day)||Quiet)return;
        }
        checking=true;
        int active=++generation;
        checkStatus=manual?"checking":"";
        // Never hold the prediction lock during DNS, HTTP or response parsing.
        Task.Run(async()=>{
            string tag=null;
            try{tag=await updates.Latest().ConfigureAwait(false);}catch(Exception){}
            lock(gate){
                if(stopped||generation!=active)return;
                checking=false;
                if(tag!=null)cfg.availableTag=tag;
                checkStatus=!manual?"":tag==null?"failed":HasUpdate?"new":"current";
                if(tag!=null||!manual){
                    cfg.lastUpdateCheck=Controller.Now();
                    try{saveSettings();}catch{checkStatus="saveFailed";}
                }
            }
        });
    }
    void SaveOptions(Request r){
        bool enabled=cfg.notifyUpdates;
        ctl.Run(r);
        if(enabled!=cfg.notifyUpdates){
            if(!cfg.notifyUpdates){generation++;checking=false;checkStatus="";}
            else CheckUpdates(false);
        }
    }
    readonly Controller ctl;
    readonly object gate=new object();
    readonly string page;
    readonly string instance=Guid.NewGuid().ToString("N");
    // The Windows shortcuts and the dock share this choice. Starting OBS,
    // losing a token or pressing a shortcut never opts someone into practice.
    bool practice;
    bool Configured=>!String.IsNullOrEmpty(cfg.client);
    bool Ready=>twitch.code==""&&(twitch.Live||practice);
    const string SignInFirst="Sign in with Twitch before starting a prediction.";
    long seq;
    // A short lease prevents hotkeys from firing while someone types or
    // rebinds a key in the dock. It expires if the browser closes unexpectedly.
    long editingUntil;
    public bool Editing=>Interlocked.Read(ref editingUntil)>Controller.Now();
    public volatile bool listening;
    public volatile string[] speechLanguages;
    public string heard="",voiceError="";
    public Action<string> OpenUrl=delegate{};
    public Host(Settings settings,string html,Action save,Twitch service=null,int port=17641,Updates checker=null){
        server=new TcpListener(IPAddress.Loopback,port);
        updates=checker??new Updates();saveSettings=save;
        cfg=settings;page=html;twitch=service??new Twitch(cfg,save);
        practice=!Configured;
        ctl=new Controller(cfg,twitch){Persist=save};
    }
    string Error(Exception ex){
        if(twitch.Live&&(ex is Failed||!(ex is InvalidOperationException)))ctl.Fault();
        return ex is Failed||ex is InvalidOperationException?ex.Message:"Command failed. Check the prediction before trying again.";
    }
    public void Pulse(){
        lock(gate){
            try{
                if(stopped)return;
                if(twitch.PollLogin()){
                    practice=false;heard="";ctl.Switch();
                    ctl.Notify("");
                }
                if(twitch.Live)practice=false;
                ctl.Pulse();
                CheckUpdates(false);
            }catch(Exception ex){ctl.Notify(Error(ex));}
        }
    }
    public void SayError(string error){
        lock(gate){voiceError=error;ctl.Notify(error);}
    }
    public void Spoken(Request capture,string words,float confidence){
        lock(gate){
            try{
                if(stopped||Editing||!Ready)return;
                voiceError="";heard=confidence>=.78f?words:"";
                ctl.Spoken(capture,words,confidence);
            }catch(Exception ex){ctl.Notify(Error(ex));}
        }
    }
    int executing;
    public void TryKey(int index){
        if(Interlocked.Exchange(ref executing,1)!=0)return;
        Task.Run(()=>{try{Key(index);}finally{Interlocked.Exchange(ref executing,0);}});
    }
    void Key(int index){
        if(!Monitor.TryEnter(gate))return;
        try{
            if(stopped||Editing)return;
            if(!Ready){ctl.Notify(SignInFirst);return;}
            ctl.Run(ctl.Intent(Controller.ActionKeys[index]));
        }
        catch(Exception ex){ctl.Notify(Error(ex));}
        finally{Monitor.Exit(gate);}
    }
    public string Handle(Request r){
        lock(gate){
            string error=null;
            try{
                if(stopped)throw new InvalidOperationException("OBS is closing.");
                if(r.a!="state"&&r.context!=ctl.context)throw new InvalidOperationException("The account changed. Check the dock.");
                switch(r.a){
                case "state":
                    Interlocked.Exchange(ref editingUntil,r.editing?Controller.Now()+2400:0);
                    break;
                
                case "practice":
                    if(twitch.Live||twitch.code!="")throw new InvalidOperationException("Finish or cancel Twitch sign-in first.");
                    if(!practice){practice=true;ctl.Switch();ctl.Notify("");}
                    break;
                case "exitPractice":
                    if(!Configured||twitch.Live||twitch.code!="")throw new InvalidOperationException("Check the connection first.");
                    practice=false;ctl.Switch();heard="";ctl.Notify("");break;
                case "settings":SaveOptions(r);voiceError="";heard="";break;
                case "checkUpdates":CheckUpdates(true);break;
                case "hideUpdate":
                    if(HasUpdate&&cfg.availableTag==r.id){
                        cfg.dismissedTag=cfg.availableTag;
                        try{saveSettings();}catch{checkStatus="saveFailed";}
                    }
                    break;
                case "downloadUpdate":
                    if(HasUpdate&&cfg.availableTag==r.id){
                        try{DownloadInstaller(Updates.Download(cfg.availableTag));}
                        catch{checkStatus="openFailed";}
                    }
                    break;
                case "save":case "remove":ctl.Run(r);break;
                case "signout":try{twitch.Logout();}finally{practice=!Configured;ctl.Switch();heard="";ctl.Notify("");}break;
                case "login":
                    if(String.IsNullOrEmpty(cfg.client))throw new InvalidOperationException("Practice build. Live sign-in is not configured.");
                    if(twitch.code==""){
                        twitch.Begin(cfg.client);practice=false;
                        // Discard sample results before authorization. No queued
                        // repeat or pending command can cross into the channel.
                        ctl.Switch();heard="";ctl.Notify("");
                    }
                    try{OpenUrl(twitch.ActivationUrl);}catch{ctl.Notify("Use the activation code if the browser did not open.");}
                    break;
                case "browser":
                    if(twitch.code!="")OpenUrl(twitch.ActivationUrl);
                    break;
                case "cancelLogin":twitch.ResetLogin();break;
                default:
                    if(!Ready)throw new InvalidOperationException(SignInFirst);
                    ctl.Run(r);break;
                }
            }catch(Exception ex){error=Error(ex);}
            var snapshot=new {
                demo=!twitch.Live,practice,twitch.login,twitch.code,configured=Configured,ctl.context,
                cfg.notifyUpdates,checking,checkStatus,
                update=HasUpdate?cfg.availableTag:"",
                showUpdate=cfg.notifyUpdates&&HasUpdate&&cfg.dismissedTag!=cfg.availableTag&&!Quiet,
                cfg.presets,cfg.ptt,cfg.lang,speechLanguages,cfg.voice,cfg.keys,cfg.hotkeys,ctl.current,ctl.history,
                canRepeat=ctl.CanRepeat,ctl.pending,ctl.ticket,ctl.until,ctl.repeat,ctl.next,ctl.blocked,ctl.external,
                listening,heard,voiceError,msg=ctl.message,msgId=ctl.messageId
            };
            return Json.Write(new {instance,seq=++seq,error,data=snapshot});
        }
    }
    public string[] Prepare(out Request capture){
        if(!Monitor.TryEnter(gate)){capture=null;return null;}
        try{
            capture=null;
            if(stopped||Editing)return null;
            if(!Ready){ctl.Notify(SignInFirst);return null;}
            var phrases=new List<string>(ctl.Phrases());
            // Recognize invalid winner phrases too, so "option five" on a four-way
            // round can be rejected by the controller instead of forced to a match.
            if(ctl.current!=null&&!ctl.external&&!ctl.blocked){
                var language=Language.Get(cfg.lang);
                for(int i=0;i<10;i++){
                    string numbered=language.Option(i);
                    if(!phrases.Contains(numbered))phrases.Add(numbered);
                }
                for(int i=1;i<=2;i++)if(!phrases.Contains(language.commands[i]))phrases.Add(language.commands[i]);
            }
            if(ctl.blocked||phrases.Count==0)return null;
            capture=ctl.Intent("speech");return phrases.ToArray();
        }
        finally{Monitor.Exit(gate);}
    }
    static string ReadLine(NetworkStream stream,ref int budget){
        var s=new StringBuilder();
        while(--budget>=0){
            int c=stream.ReadByte();if(c<0)throw new EndOfStreamException();
            if(c==10)return s.ToString().TrimEnd('\r');
            s.Append((char)c);
        }
        throw new InvalidDataException();
    }
    static void Reply(NetworkStream stream,int status,string text,string mime="text/plain"){
        byte[] body=Encoding.UTF8.GetBytes(text);
        string csp="default-src 'none'; script-src 'unsafe-inline'; style-src 'unsafe-inline'; connect-src 'self'; frame-ancestors 'none'; base-uri 'none'; form-action 'none'";
        byte[] header=Encoding.ASCII.GetBytes("HTTP/1.1 "+status+(status==200?" OK":" Error")+"\r\nContent-Type: "+mime+"; charset=utf-8\r\nContent-Length: "+body.Length+"\r\nCache-Control: no-store\r\nConnection: close\r\nX-Content-Type-Options: nosniff\r\nReferrer-Policy: no-referrer\r\nContent-Security-Policy: "+csp+"\r\n\r\n");
        stream.Write(header,0,header.Length);stream.Write(body,0,body.Length);
    }
    void Serve(TcpClient client){
        using(client)try{
            client.ReceiveTimeout=3500;client.SendTimeout=4500;
            using(var s=client.GetStream()){
                int budget=12288;
                string first=ReadLine(s,ref budget),line;
                var heads=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
                while((line=ReadLine(s,ref budget))!=""){
                    int sep=line.IndexOf(':');if(sep<1)throw new InvalidDataException();
                    heads.Add(line.Substring(0,sep).Trim(),line.Substring(sep+1).Trim());
                }
                if(!heads.TryGetValue("Host",out var host)||"http://"+host!=Address){Reply(s,403,"Forbidden");return;}
                if(first=="GET / HTTP/1.1"){Reply(s,200,page,"text/html");return;}
                if(first!="POST /api HTTP/1.1"){Reply(s,404,"Not found");return;}
                if(!heads.TryGetValue("Origin",out var origin)||origin!=Address||
                    !heads.TryGetValue("X-PredictShift",out var token)||token!=cfg.secret||
                    !heads.TryGetValue("Content-Type",out var type)||type!="application/json"||
                    !heads.TryGetValue("Content-Length",out var length)||!int.TryParse(length,out var size)||size<1||size>8192||
                    heads.ContainsKey("Transfer-Encoding")){Reply(s,403,"Forbidden");return;}
                byte[] buffer=new byte[size];int total=0;
                while(total<size){int n=s.Read(buffer,total,size-total);if(n==0)return;total+=n;}
                Request request=Json.Parse<Request>(Encoding.UTF8.GetString(buffer));
                if(request==null){Reply(s,400,"Bad request");return;}
                Reply(s,200,Handle(request),"application/json");
            }
        }catch(Exception){ /* Closed browser connection or malformed request. */ }
    }
    readonly TcpListener server;
    readonly SemaphoreSlim capacity=new SemaphoreSlim(12);
    volatile bool stopped;
    public void Start(){
        server.Server.ExclusiveAddressUse=true;server.Start();
        Task.Run(async()=>{
            while(!stopped){
                try{
                    var c=await server.AcceptTcpClientAsync();
                    if(!capacity.Wait(0)){c.Dispose();continue;}
                    _=Task.Run(()=>{try{Serve(c);}finally{capacity.Release();}});
                }catch(Exception){if(!stopped)await Task.Delay(300);}
            }
        });
        Task.Run(async()=>{while(!stopped){Pulse();await Task.Delay(200);}});
    }
    public void Stop(){stopped=true;server.Stop();updates.Dispose();twitch.Close();}
}
}
