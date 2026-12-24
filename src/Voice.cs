using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Speech.Recognition;
using System.Speech.AudioFormat;
using System.Threading.Tasks;
using System.IO;

namespace PredictShift {
// One in-memory buffer per press. Close the microphone before decoding.
sealed class CaptureBuffer:IDisposable {
    [StructLayout(LayoutKind.Sequential,Pack=2)]
    struct Format { public ushort tag,channels; public uint hz,bytesPerSecond; public ushort align,bits,extra; }
    [StructLayout(LayoutKind.Sequential)]
    struct Header { public IntPtr data; public uint size,recorded; public UIntPtr user; public uint flags,loops; public IntPtr next; public UIntPtr reserved; }
    [DllImport("winmm.dll")] static extern uint waveInOpen(out IntPtr handle,uint device,ref Format format,IntPtr callback,IntPtr instance,uint flags);
    [DllImport("winmm.dll")] static extern uint waveInPrepareHeader(IntPtr handle,IntPtr buffer,uint size);
    [DllImport("winmm.dll")] static extern uint waveInUnprepareHeader(IntPtr handle,IntPtr buffer,uint size);
    [DllImport("winmm.dll")] static extern uint waveInAddBuffer(IntPtr handle,IntPtr buffer,uint size);
    [DllImport("winmm.dll")] static extern uint waveInStart(IntPtr handle);
    [DllImport("winmm.dll")] static extern uint waveInReset(IntPtr handle);
    [DllImport("winmm.dll")] static extern uint waveInClose(IntPtr handle);
    IntPtr device,mem,header;
    bool prepared;
    readonly uint bytes=(uint)Marshal.SizeOf(typeof(Header));
    const int Limit=32000*9;
    static void Check(uint result){if(result!=0)throw new InvalidOperationException("Microphone unavailable. Check Windows input and microphone privacy settings.");}
    public void Begin(){
        var fmt=new Format{tag=1,channels=1,hz=16000,bytesPerSecond=32000,align=2,bits=16};
        Check(waveInOpen(out device,0xffffffff,ref fmt,IntPtr.Zero,IntPtr.Zero,0));
        mem=Marshal.AllocHGlobal(Limit);header=Marshal.AllocHGlobal((int)bytes);
        Marshal.StructureToPtr(new Header{data=mem,size=Limit},header,false);
        Check(waveInPrepareHeader(device,header,bytes));prepared=true;
        Check(waveInAddBuffer(device,header,bytes));Check(waveInStart(device));
    }
    public byte[] End(){
        Check(waveInReset(device));
        var h=(Header)Marshal.PtrToStructure(header,typeof(Header));
        if(h.recorded<3200||h.recorded>Limit)throw new InvalidOperationException("Hold the key for the whole command.");
        var result=new byte[h.recorded+12800]; // Silence at the end helps the recognizer finish.
        Marshal.Copy(mem,result,0,(int)h.recorded);return result;
    }
    public void Dispose(){
        if(device!=IntPtr.Zero){
            waveInReset(device);
            if(prepared)waveInUnprepareHeader(device,header,bytes);
            waveInClose(device);device=IntPtr.Zero;
        }
        if(mem!=IntPtr.Zero){Marshal.FreeHGlobal(mem);mem=IntPtr.Zero;}
        if(header!=IntPtr.Zero){Marshal.FreeHGlobal(header);header=IntPtr.Zero;}
    }
}
sealed class Voice:IDisposable {
    readonly Host host;
    CaptureBuffer mic;
    Request command;
    string[] phrases;
    volatile bool decoding;
    int started;
    // Keep System.Speech types out of fields and the input loop. An unavailable
    // Windows component must never prevent keyboard or dock operation.
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static string[] AvailableLanguages(){
        var installed=SpeechRecognitionEngine.InstalledRecognizers();
        return Language.All.Keys.Where(lang=>installed.Any(r=>Language.Matches(lang,r.Culture.Name))).ToArray();
    }
    public Voice(Host h){
        host=h;
        try{host.speechLanguages=AvailableLanguages();}
        catch{host.speechLanguages=new string[0];}
    }
    public void Down(){
        if(mic!=null||decoding)return;
        phrases=host.Prepare(out command);
        if(phrases==null)return;
        if(!host.speechLanguages.Contains(command.lang)){host.SayError("Speech pack unavailable.");return;}
        try{
            mic=new CaptureBuffer();mic.Begin();started=Environment.TickCount;host.listening=true;
        }catch{Dispose();host.SayError("Could not open the microphone. Check Windows input and privacy settings.");}
    }
    public void Watch(bool held){
        if(mic==null)return;
        if(unchecked(Environment.TickCount-started)>=8000){
            Dispose();host.SayError("Voice timed out. Use one short phrase and release.");return;
        }
        if(held)return;
        byte[] clip;
        try{clip=mic.End();}
        catch{host.SayError("Hold the key until you finish speaking.");return;}
        finally{Dispose();}
        string[] grammar=phrases;Request capture=command;
        decoding=true;
        Task.Run(()=>{
            try{
                Decode(capture,grammar,clip);
            }catch{host.SayError("Speech pack unavailable.");}
            finally{Array.Clear(clip,0,clip.Length);decoding=false;}
        });
    }
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    void Decode(Request capture,string[] grammar,byte[] clip){
        var info=SpeechRecognitionEngine.InstalledRecognizers()
            .Where(r=>Language.Matches(capture.lang,r.Culture.Name))
            .OrderByDescending(r=>String.Equals(r.Culture.Name,capture.lang,StringComparison.OrdinalIgnoreCase)).FirstOrDefault();
        if(info==null){host.SayError("Speech pack unavailable.");return;}
        using(var engine=new SpeechRecognitionEngine(info))
        using(var input=new MemoryStream(clip)){
            var builder=new GrammarBuilder{Culture=info.Culture};
            var choices=new Choices();
            foreach(string phrase in grammar){
                var option=new GrammarBuilder{Culture=info.Culture};
                option.Append(phrase);choices.Add(option);
            }
            builder.Append(choices);engine.LoadGrammar(new Grammar(builder));
            engine.SetInputToAudioStream(input,new SpeechAudioFormatInfo(16000,AudioBitsPerSample.Sixteen,AudioChannel.Mono));
            var result=engine.Recognize();
            host.Spoken(capture,result?.Text??"",result?.Confidence??0f);
        }
    }
    public void Dispose(){host.listening=false;mic?.Dispose();mic=null;}
}
}
