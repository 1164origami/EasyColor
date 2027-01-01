// SPDX-License-Identifier: GPL-3.0-only
// Copyright (c) 2026-2027 Robin (https://github.com/1164origami/EasyColor)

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
    internal bool AutoCheckUpdates=true;
    internal string SkippedVersion="";
    internal string CustomMirror="";
    internal long LastUpdateCheckTicks;
    internal bool RecoveredFromCorrupt { get; private set; }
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
        bool isFreshInstall=false;
        bool loadedExisting=false;
        if(File.Exists(path)) {
            try {
                var loaded=XDocument.Load(path);
                if(loaded.Root==null || loaded.Root.Name!="settings")
                    throw new InvalidDataException("Invalid root element");
                data=loaded;
                English=(string)data.Root.Attribute("lang")=="en";
                var ac=data.Root.Attribute("autoCheck");
                if(ac!=null) { bool b; if(bool.TryParse(ac.Value,out b)) AutoCheckUpdates=b; }
                SkippedVersion=(string)data.Root.Attribute("skipVer") ?? "";
                CustomMirror=(string)data.Root.Attribute("mirror") ?? "";
                var lc=data.Root.Attribute("lastCheck");
                if(lc!=null) { long t; if(long.TryParse(lc.Value,out t)) LastUpdateCheckTicks=t; }
                int count=data.Root.Elements("scheme").Count();
                int active=0;
                var attr=data.Root.Attribute("active");
                if(attr!=null && !int.TryParse(attr.Value,out active)) active=count>0?0:-1;
                if(active>=count) active=count>0?0:-1;
                if(active<-1) active=count>0?0:-1;
                if(active<0 && data.Root.Element("draft")==null) data.Root.Add(new XElement("draft"));
                Switch(active);
                loadedExisting=true;
            } catch {
                BackupCorrupt(path);
                RecoveredFromCorrupt=true;
                data=null;
            }
        }
        if(!loadedExisting) {
            data=new XDocument(new XElement("settings",new XElement("scheme",new XAttribute("name","Default"))));
            if(File.Exists(historyPath)) {
                try {
                    foreach(string line in File.ReadLines(historyPath)) {
                        bool pin=line.StartsWith("*");
                        Add(pin?line.Substring(1):line,pin);
                    }
                } catch {}
            } else {
                isFreshInstall=true;
            }
        }
        if(data.Root.Attribute("examplesInitialized")==null) {
            data.Root.SetAttributeValue("examplesInitialized",true);
            AddExample("install","管道安装进度","未安装","待安装","已安装","未到货");
            AddExample("test","管道试压进度","不合格","待试压","已合格","试压中");
            AddExample("issue","现场问题整改","待整改","待复查","已闭环","待确认");
            if(isFreshInstall) {
                int installIndex=Array.IndexOf(Names,"管道安装进度");
                if(installIndex>=0) Switch(installIndex);
            }
        }
    }
    static void BackupCorrupt(string xmlPath) {
        try {
            string bak=xmlPath+".corrupt."+DateTime.Now.ToString("yyyyMMddHHmmss")+".bak";
            File.Copy(xmlPath,bak,true);
        } catch {}
    }
    void AddExample(string id,string title,params string[] labels) {
        if(data.Root.Elements("scheme").Any(s=>(string)s.Attribute("example")==id)) return;
        string name=title;
        for(int i=1;Names.Contains(name);i++) name=title+"（示例"+i+"）";
        data.Root.Add(new XElement("scheme",new XAttribute("name",name),new XAttribute("example",id),
            Colors.Union(new[]{"#C0C0C0","#FF9518","#00B3AB","#8057CE"}).Take(4)
                .Select((hex,i)=>new XElement("slot",new XAttribute("hex",hex),new XAttribute("pin",Pinned[i]))),
            Palette.Presets.Select((hex,i)=>new XElement("label",new XAttribute("hex",hex),labels[i]))));
    }
    internal IEnumerable<int> MenuOrder() {
        return data.Root.Elements("scheme").Select((s,i)=>new {Index=i,Example=s.Attribute("example")!=null})
            .OrderByDescending(x=>x.Example).Select(x=>x.Index);
    }
    void Add(string hex,bool pin) {
        if(Colors.Length==4 || !Valid(hex) || Palette.Presets.Contains(hex) || Colors.Contains(hex)) return;
        Pinned[Colors.Length]=pin;
        Colors=Colors.Concat(new[]{hex}).ToArray();
    }
    XElement Node(int index) {
        if(index<0) {
            var draft=data.Root.Element("draft");
            if(draft==null) {
                draft=new XElement("draft");
                data.Root.Add(draft);
            }
            return draft;
        }
        return data.Root.Elements("scheme").ElementAt(index);
    }
    internal void Delete(int index) {
        Snapshot();
        var removed=Node(index);
        var previous=Index;
        removed.Remove();
        if(!data.Root.Elements("scheme").Any() && data.Root.Element("draft")==null) data.Root.Add(new XElement("draft"));
        int next=previous==index?MenuOrder().DefaultIfEmpty(-1).First():previous-(index<previous?1:0);
        Switch(next);
        try { Save(); }
        catch {
            data.Root.Elements("draft").Remove();
            if(index==Names.Length) data.Root.Add(removed);
            else Node(index).AddBeforeSelf(removed);
            Switch(previous);
            throw;
        }
    }
    internal void Switch(int index) {
        var scheme=Node(index);
        Index=index;
        Colors=new string[0];
        Array.Clear(Pinned,0,4);
        Labels.Clear();
        foreach(var s in scheme.Elements("slot")) {
            bool pin=false;
            var pinAttr=s.Attribute("pin");
            if(pinAttr!=null) bool.TryParse(pinAttr.Value,out pin);
            Add((string)s.Attribute("hex"),pin);
        }
        foreach(var item in scheme.Elements("label")) {
            string hex=(string)item.Attribute("hex");
            if(Valid(hex)) Labels[hex]=item.Value;
        }
    }
    internal bool CopyAs(string name) {
        name=name.Trim();
        if(name.Length==0 || name.Equals("Default",StringComparison.OrdinalIgnoreCase) || Names.Contains(name,StringComparer.OrdinalIgnoreCase)) return false;
        Snapshot();
        if(Index<0) Node(Index).Remove();
        Index=Names.Length;
        data.Root.Add(new XElement("scheme",new XAttribute("name",name)));
        return true;
    }
    void Snapshot() {
        var node=Node(Index);
        node.ReplaceNodes(Colors.Select((hex,i)=>new XElement("slot",new XAttribute("hex",hex),
            new XAttribute("pin",Pinned[i]))), Labels.Select(k=>new XElement("label",new XAttribute("hex",k.Key),k.Value)));
        data.Root.SetAttributeValue("active",Index);
        data.Root.SetAttributeValue("lang",English?"en":"zh");
        data.Root.SetAttributeValue("autoCheck",AutoCheckUpdates);
        data.Root.SetAttributeValue("skipVer",SkippedVersion??"");
        data.Root.SetAttributeValue("mirror",CustomMirror??"");
        data.Root.SetAttributeValue("lastCheck",LastUpdateCheckTicks);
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
