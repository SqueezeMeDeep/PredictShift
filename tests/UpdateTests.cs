using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using PredictShift;
using static Suite;

class ReleaseFeed : HttpMessageHandler {
    public int count;
    public string mode="new";
    public string version="0.4.0";
    public bool safe=true;
    public TaskCompletionSource<bool> pause;
    public static object Item(string v,bool draft=false,bool beta=false,string asset=null,string state="uploaded",int size=123){
        return new {tag_name="v"+v,draft,prerelease=beta,assets=new[]{new{
            name=asset??"PredictShift-"+v+"-Setup-x64.exe",size,state,browser_download_url="https://invalid.example/untrusted"
        }}};
    }
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r,CancellationToken token){
        safe&=r.RequestUri.AbsoluteUri==Updates.Feed&&r.Method==HttpMethod.Get&&r.Content==null&&
            r.Headers.Authorization==null&&!r.Headers.Contains("Cookie")&&!r.Headers.Contains("Client-Id")&&
            !r.Headers.Contains("X-PredictShift")&&r.Headers.Referrer==null&&r.Headers.UserAgent.Count==1;
        Interlocked.Increment(ref count);
        if(pause!=null)await pause.Task.WaitAsync(token);
        if(mode=="offline")throw new HttpRequestException();
        if(mode=="bad")return new HttpResponseMessage{Content=new StringContent("oops")};
        if(mode=="rate")return new HttpResponseMessage((System.Net.HttpStatusCode)403);
        return new HttpResponseMessage{Content=new StringContent(Json.Write(new[]{Item(version,beta:true)}))};
    }
    public static void Run(){
        Assert(Updates.Installed.ToString(3)=="0.3.1","update baseline");
        Assert(Updates.Select(Json.Write(new object[]{Item("0.3.2"),Item("0.3.10",beta:true),Item("0.4.5",draft:true),
            Item("99.9.9",asset:"Other.exe"),Item("0.5.5",size:0),Item("1.0.0",state:"starter"),Item("0.4.0/.."),null,
            new{tag_name="v9.0.0",draft=false,assets=new int[0]},Item("0.3.3")}))=="v0.3.10","highest published beta with installer");
        foreach(var v in new[]{"v0.3.1","v0.3.0","v0.3.2/x","2.3.4","v0.9.99-beta","v0.3.4\n","v0.３.４","v01.02.03",null})
            Assert(Updates.Download(v)==null,"refuse malformed, current and older");
        var config=new Settings();var feed=new ReleaseFeed();
        bool live=true;
        string opened=null;
        Host Create()=>new Host(config,"",()=>{},new Twitch(config,()=>{},new Fake()),0,new Updates(feed)){OnAir=()=>live,DownloadInstaller=u=>opened=u};
        Host host=Create();
        JsonElement Act(string a="state",string id=null,bool notify=false){
            string ctx=a=="state"?"":JsonDocument.Parse(host.Handle(new Request{a="state"})).RootElement.GetProperty("data").GetProperty("context").GetString();
            var j=JsonDocument.Parse(host.Handle(new Request{a=a,context=ctx,notifyUpdates=notify,id=id})).RootElement;
            if(j.GetProperty("error").ValueKind!=JsonValueKind.Null)throw new Exception("action failed: "+a);
            return j.GetProperty("data");
        }
        void Done()=>Assert(SpinWait.SpinUntil(()=>!Act().GetProperty("checking").GetBoolean(),3500),"completed check");
        bool Show()=>Act().GetProperty("showUpdate").GetBoolean();
        host.Pulse();
        Assert(feed.count==0&&!Show(),"off by default");
        Act("settings",notify:true);
        Assert(!Show()&&feed.count==0,"defer automatic checks during stream");
        live=false;feed.pause=new TaskCompletionSource<bool>();
        host.Pulse();
        Assert(SpinWait.SpinUntil(()=>feed.count==1,2000),"automatic request started");
        Assert(Act("checkUpdates").GetProperty("checking").GetBoolean(),"coalesce requests");
        Assert(Act("start","1").GetProperty("current").ValueKind==JsonValueKind.Object,"predictions work during HTTP");
        feed.pause.SetResult(true);Done();
        Assert(!Show()&&config.availableTag=="v0.4.0"&&feed.count==1&&feed.safe,"quiet during voting and isolated headers");
        host.Stop();host=Create();host.Pulse();
        Assert(Show()&&feed.count==1,"honor cache after restart");
        live=true;Assert(!Show(),"hide banner when OBS goes live");
        live=false;
        Act("downloadUpdate","v0.7.0");Assert(opened==null,"reject spoofed version");
        Act("downloadUpdate","v0.4.0");
        Assert(opened=="https://github.com/SqueezeMeDeep/PredictShift/releases/download/v0.4.0/PredictShift-0.4.0-Setup-x64.exe","fixed installer URL");
        Act("hideUpdate","v0.4.0");Assert(!Show(),"dismiss once");
        config.lastUpdateCheck-=Updates.Day+1;feed.version="0.4.1";host.Pulse();Done();
        Assert(Show()&&feed.count==2,"newer release reappears");
        feed.version="0.3.1";Act("checkUpdates");Done();
        Assert(!Show()&&Act().GetProperty("checkStatus").GetString()=="current","no update");
        Act("settings",notify:false);
        foreach(string mode in new[]{"bad","offline","rate"}){
            feed.mode=mode;Act("checkUpdates");Done();
            Assert(Act().GetProperty("checkStatus").GetString()=="failed"&&!Show(),"manual failure contained");
        }
        feed.mode="new";feed.version="0.5.0";Act("checkUpdates");Done();
        Assert(!Show()&&Act().GetProperty("update").GetString()=="v0.5.0"&&!config.notifyUpdates,"manual check while disabled");
        config.lastUpdateCheck=0;feed.pause=new TaskCompletionSource<bool>();feed.version="0.6.0";
        Act("settings",notify:true);
        Assert(SpinWait.SpinUntil(()=>feed.count==8,2000),"request in flight");
        Act("settings",notify:false);feed.pause.SetResult(true);
        Assert(!Show()&&config.availableTag=="v0.5.0","opt-out invalidates pending result");
        host.Stop();
    }
}
