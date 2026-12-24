using System;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Threading;
using System.Text.RegularExpressions;

namespace PredictShift {
// Entry points invoked by OBS through ICLRRuntimeHost. No tray executable.
public static class Plugin {
    static readonly string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PredictShift");
    static readonly string FilePath=Path.Combine(Folder,"plugin.dat");
    static Settings config;
    static Host host;
    static FileStream owner;
    static Thread keys;
    static volatile bool closing;
    static readonly object lifecycle=new object();
    static void Save(){
        if(closing)return;
        byte[] buffer=ProtectedData.Protect(Encoding.UTF8.GetBytes(Json.Write(config)),null,DataProtectionScope.CurrentUser);
        var temp=FilePath+".new";
        File.WriteAllBytes(temp,buffer);
        if(File.Exists(FilePath))File.Replace(temp,FilePath,null);else File.Move(temp,FilePath);
    }
    static Settings Load(){
        string legacy=Path.Combine(Folder,"settings.dat");
        bool import=!File.Exists(FilePath);
        var path=import?legacy:FilePath;
        if(!File.Exists(path))return new Settings();
        var cfg=Json.Parse<Settings>(Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(path),null,DataProtectionScope.CurrentUser)));
        if(import){cfg.client=cfg.access=cfg.refresh="";}
        return cfg;
    }
    [DllImport("obs-frontend-api.dll",CallingConvention=CallingConvention.Cdecl,ExactSpelling=true)]
    [return:MarshalAs(UnmanagedType.I1)]static extern bool obs_frontend_streaming_active();
    [DllImport("obs-frontend-api.dll",CallingConvention=CallingConvention.Cdecl,ExactSpelling=true)]
    [return:MarshalAs(UnmanagedType.I1)]static extern bool obs_frontend_recording_active();
    static bool OnAir(){
        try{return obs_frontend_streaming_active()||obs_frontend_recording_active();}
        catch{return true;} // When activity is unknown, allow only a manual check.
    }
    static void Browser(string address){
        var uri=new Uri(address);
        if(uri.Scheme!="https"||uri.Host!="www.twitch.tv"||uri.AbsolutePath!="/activate")throw new Failed("Twitch authorization link unavailable.");
        try{Process.Start(new ProcessStartInfo(uri.AbsoluteUri){UseShellExecute=true});}
        catch{throw new Failed("Open twitch.tv/activate and enter the displayed code.");}
    }
    [DllImport("user32.dll")]static extern short GetAsyncKeyState(int key);
    static bool Pressed(int key)=>(GetAsyncKeyState(key)&0x8000)!=0;
    static void InputLoop(){
        try{
            using(var voice=new Voice(host)){
                bool held=false,paused=true;bool[] down=new bool[6];
                string last=null;
                Shortcut shortcut=null;
                while(!closing){
                    string name=config.ptt;
                    bool changed=name!=last;
                    if(changed){
                        shortcut=Shortcut.Parse(name);
                        last=name;
                    }
                    bool editing=host.Editing;
                    bool suppress=editing||paused||changed;
                    bool active=config.voice&&shortcut!=null&&shortcut.IsDown(Pressed);
                    if(suppress||!config.voice)voice.Dispose();
                    else{
                        if(active&&!held)voice.Down();
                        voice.Watch(active);
                    }
                    held=active;
                    for(int i=0;i<6;i++){
                        bool pressed=config.hotkeys&&Pressed(111+int.Parse(config.keys[i].Substring(1)));
                        if(!suppress&&pressed&&!down[i]&&!held)host.TryKey(i);
                        down[i]=pressed;
                    }
                    paused=editing;
                    Thread.Sleep(config.hotkeys||config.voice?20:250);
                }
            }
        }catch(Exception){if(!closing)host?.SayError("Keyboard input unavailable. Use the dock buttons until you restart OBS.");}
    }
    public static int Start(string nonce){
        lock(lifecycle)try{
            if(host!=null||!Regex.IsMatch(nonce??"",@"\A[0-9a-fA-F]{32}\z"))return -1;
            Directory.CreateDirectory(Folder);
            try{owner=new FileStream(Path.Combine(Folder,"plugin.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);}
            catch(IOException){return -2;}
            config=Load();
            if(Shortcut.Parse(config.ptt)==null)config.ptt="F8";
            var assembly=Assembly.GetExecutingAssembly();
            string idFile=Path.Combine(Path.GetDirectoryName(assembly.Location),"publisher.id");
            // The Twitch installer includes the public app registration inside
            // the managed DLL, even if a separate data file is lost at install.
            string id="";
            using(var resource=assembly.GetManifestResourceStream("publisher.id")){
                if(resource!=null)using(var reader=new StreamReader(resource))id=reader.ReadToEnd().Trim();
                else if(File.Exists(idFile))id=File.ReadAllText(idFile).Trim();
            }
            if(!Regex.IsMatch(id,@"\A[a-zA-Z0-9]{10,64}\z"))id="";
            if(config.client!=id||id=="")config.access=config.refresh="";
            config.client=id;config.secret=nonce;
            closing=false;
            Save();
            string page;
            using(var reader=new StreamReader(assembly.GetManifestResourceStream("Dock.html")))page=reader.ReadToEnd();
            host=new Host(config,page,Save,port:0);
            host.OpenUrl=Browser;
            host.OnAir=OnAir;
            // Host supplies a URL constructed from the verified numeric tag only.
            host.DownloadInstaller=url=>Process.Start(new ProcessStartInfo(url){UseShellExecute=true});
            host.Start();
            keys=new Thread(InputLoop){IsBackground=true,Name="PredictShift input"};
            keys.SetApartmentState(ApartmentState.MTA);
            keys.Start();
            return host.Port;
        }catch(Exception){Stop("");return -1;}
    }
    public static int Stop(string unused){
        lock(lifecycle){
            closing=true;
            try{host?.Stop();}catch{}
            try{keys?.Join(400);}catch{}
            keys=null;
            try{owner?.Dispose();}catch{}
            owner=null;host=null;
            return 0;
        }
    }
}
}
