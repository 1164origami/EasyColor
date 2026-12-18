using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace RobinColor {
internal class Schemes {
    readonly string path;
    readonly XDocument data;
    internal bool English;
    internal readonly Dictionary<string,string> Labels=new Dictionary<string,string>();
    internal string[] Colors=new string[0];
    internal readonly bool[] Pinned=new bool[4];
    internal int Index {get;private set;}
    internal string[] Names {
        get {return data.Root.Elements("scheme").Select(x=>(string)x.Attribute("name")).ToArray();}
    }
    static bool Valid(string hex) {
        return hex!=null && Regex.IsMatch(hex,"^#[0-9A-F]{6}$");
    }
    internal Schemes(string historyPath) {
        path=Path.ChangeExtension(historyPath,"xml");
        if(File.Exists(path)) {
            data=XDocument.Load(path);
            English=(string)data.Root.Attribute("lang")=="en";
            Switch((int)data.Root.Attribute("active"));
        } else {
            data=new XDocument(new XElement("settings",new XElement("scheme",new XAttribute("name","Default"))));
            if(File.Exists(historyPath)) {
                foreach(string line in File.ReadLines(historyPath)) {
                    bool pin=line.StartsWith("*");
                    Add(pin?line.Substring(1):line,pin);
                }
            }
        }
    }
    void Add(string hex,bool pin) {
        if(Colors.Length==4 || !Valid(hex) || Palette.Presets.Contains(hex) || Colors.Contains(hex)) return;
        Pinned[Colors.Length]=pin;
        Colors=Colors.Concat(new[]{hex}).ToArray();
    }
    internal void Switch(int index) {
        var scheme=data.Root.Elements("scheme").ElementAt(index);
        Index=index;
        Colors=new string[0];
        Array.Clear(Pinned,0,4);
        Labels.Clear();
        foreach(var s in scheme.Elements("slot")) Add((string)s.Attribute("hex"),(bool)s.Attribute("pin"));
        foreach(var item in scheme.Elements("label")) {
            string hex=(string)item.Attribute("hex");
            if(Valid(hex)) Labels[hex]=item.Value;
        }
    }
    internal bool CopyAs(string name) {
        name=name.Trim();
        if(name.Length==0 || Names.Contains(name,StringComparer.OrdinalIgnoreCase)) return false;
        Snapshot();
        Index=Names.Length;
        data.Root.Add(new XElement("scheme",new XAttribute("name",name)));
        return true;
    }
    void Snapshot() {
        var node=data.Root.Elements("scheme").ElementAt(Index);
        node.ReplaceNodes(Colors.Select((hex,i)=>new XElement("slot",new XAttribute("hex",hex),
            new XAttribute("pin",Pinned[i]))), Labels.Select(k=>new XElement("label",new XAttribute("hex",k.Key),k.Value)));
        data.Root.SetAttributeValue("active",Index);
        data.Root.SetAttributeValue("lang",English?"en":"zh");
    }
    internal void Save() {
        Snapshot();
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try {
            data.Save(temp);
            if(File.Exists(path)) File.Replace(temp,path,null);
            else File.Move(temp,path);
        } finally {if(File.Exists(temp)) File.Delete(temp);}
    }
}
}
