using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace PredictShift {
public sealed class Language {
    public string label,prefix;
    public string[] pair,commands,numbers,questions,aliases;
    public const string Default="en-US";
    public static readonly Dictionary<string,Language> All=Load();
    static Dictionary<string,Language> Load(){
        using(var data=typeof(Language).Assembly.GetManifestResourceStream("speech.json"))
        using(var reader=new StreamReader(data))
            return Json.Parse<Dictionary<string,Language>>(reader.ReadToEnd());
    }
    public static Language Get(string lang)=>All[lang??Default];
    public static bool Matches(string language,string culture){
        return !String.IsNullOrEmpty(culture)&&All.ContainsKey(language)&&
            (String.Equals(culture,language,StringComparison.OrdinalIgnoreCase)||
             (language!="pt-BR"&&culture.StartsWith(language.Substring(0,3),StringComparison.OrdinalIgnoreCase)));
    }
    public string Option(int i)=>prefix+" "+numbers[i];
    public static string Normalize(string s)=>Regex.Replace((s??"").Normalize().Trim().ToLowerInvariant()," +"," ");
    public static bool Binary(string[] labels)=>labels!=null&&labels.Length==2&&All.Values.Any(l=>l.pair.SequenceEqual(labels,StringComparer.OrdinalIgnoreCase));
    public static bool Reserved(string word)=>word=="confirm yes"||word=="confirm no"||
        All.Values.Any(l=>l.commands.Contains(word)||l.numbers.Any(n=>word==l.prefix+" "+n));
    // Only translate the original starter questions. Keep an edited preset in the streamer's own words.
    public static void SwitchDefaults(Settings cfg,string lang){
        var old=Get(cfg.lang);var next=Get(lang);
        foreach(var p in cfg.presets){
            int i;
            if(!int.TryParse(p.id,out i)||i<1||i>4)continue;
            i--;
            if(p.q!=old.questions[i]||p.alias!=old.aliases[i]||p.answers!=null||
                cfg.presets.Any(v=>v!=p&&v.alias==next.aliases[i]))continue;
            p.q=next.questions[i];p.alias=next.aliases[i];
        }
        cfg.lang=lang;
    }
}
}
