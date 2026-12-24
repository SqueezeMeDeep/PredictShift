using System;
using System.Linq;
using System.Net.Http;
using System.Text.RegularExpressions;

namespace PredictShift {
// Read-only release metadata. This client has no access to the Twitch HTTP client.
public sealed class Updates : IDisposable {
    public sealed class Asset { public string name,state; public long size; }
    public sealed class Release { public string tag_name; public bool? draft; public Asset[] assets; }
    public const string Feed="https://api.github.com/repos/SqueezeMeDeep/PredictShift/releases?per_page=30";
    public static readonly Version Installed=typeof(Updates).Assembly.GetName().Version;
    public const long Day=86400000;
    readonly HttpClient client;
    public Updates(HttpMessageHandler handler=null){
        client=new HttpClient(handler??new HttpClientHandler{
            UseCookies=false,AllowAutoRedirect=false,
            SslProtocols=System.Security.Authentication.SslProtocols.Tls12
        }){Timeout=TimeSpan.FromSeconds(8),MaxResponseContentBufferSize=2*1024*1024};
        client.DefaultRequestHeaders.UserAgent.ParseAdd("PredictShift/"+Installed.ToString(3));
        client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
    }
    static Version Parse(string tag){
        if(tag==null||tag.Length>15||!Regex.IsMatch(tag,@"\Av(?:0|[1-9][0-9]{0,3})(?:\.(?:0|[1-9][0-9]{0,3})){2}\z"))return null;
        return new Version(tag.Substring(1));
    }
    public static bool Newer(string tag)=>Parse(tag)?.CompareTo(Installed)>0;
    static string Setup(string tag)=>"PredictShift-"+tag.Substring(1)+"-Setup-x64.exe";
    public static string Download(string tag){
        if(!Newer(tag))return null;
        return "https://github.com/SqueezeMeDeep/PredictShift/releases/download/"+tag+"/"+Setup(tag);
    }
    public static string Select(string json){
        Version best=null;
        string result=null;
        foreach(var release in Json.Parse<Release[]>(json)??new Release[0]){
            if(release==null||release.draft!=false)continue;
            var tag=release.tag_name;
            var version=Parse(tag);
            if(version==null||version.CompareTo(best)<=0)continue;
            if(release.assets==null||!release.assets.Any(a=>a!=null&&a.name==Setup(tag)&&a.state=="uploaded"&&a.size>0))continue;
            best=version;result=tag;
        }
        return result;
    }
    public async System.Threading.Tasks.Task<string> Latest(){
        using(var response=await client.GetAsync(Feed).ConfigureAwait(false)){
            response.EnsureSuccessStatusCode();
            return Select(await response.Content.ReadAsStringAsync().ConfigureAwait(false));
        }
    }
    public void Dispose(){client.Dispose();}
}
}
