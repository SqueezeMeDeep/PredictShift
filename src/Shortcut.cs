using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace PredictShift {
// One shared catalog maps the labels shown in the dock to Windows virtual keys.
public sealed class Shortcut {
    static readonly Dictionary<string,int> catalog=ReadCatalog();
    static Dictionary<string,int> ReadCatalog(){
        using(var file=typeof(Shortcut).Assembly.GetManifestResourceStream("keys.json"))
        using(var reader=new StreamReader(file)){
            return Json.Parse<Dictionary<string,Dictionary<string,int>>>(reader.ReadToEnd())
                       .Values.SelectMany(group=>group).ToDictionary(pair=>pair.Key,pair=>pair.Value);
        }
    }
    static readonly string[] modifiers={"Ctrl","Alt","Shift"};
    static readonly int[] modifierKeys={17,18,16};
    readonly int primary,mods;
    public readonly string Primary;
    Shortcut(string name,int key,int flags){Primary=name;primary=key;mods=flags;}
    public static Shortcut Parse(string text){
        if(String.IsNullOrEmpty(text)||text.Length>48)return null;
        string[] parts=text.Split('+');
        string key=parts[parts.Length-1];
        if(!catalog.TryGetValue(key,out int vk))return null;
        if(parts.Length>1&&vk>=160&&vk<=165)return null;
        int flags=0,previous=-1;
        for(int i=0;i<parts.Length-1;i++){
            int index=Array.IndexOf(modifiers,parts[i]);
            if(index<=previous)return null;
            flags|=1<<index;
            previous=index;
        }
        return new Shortcut(key,vk,flags);
    }
    public bool IsDown(Func<int,bool> down){
        if(!down(primary))return false;
        for(int i=0;i<modifierKeys.Length;i++)
            if((mods&(1<<i))!=0&&!down(modifierKeys[i]))return false;
        return true;
    }
}
}
