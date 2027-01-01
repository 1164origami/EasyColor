// SPDX-License-Identifier: GPL-3.0-only
// Copyright (c) 2026-2027 Robin (https://github.com/1164origami/EasyColor)

using System;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using Autodesk.Navisworks.Api;

namespace RobinColor {
internal partial class Paint {
    internal const string Prefix = "EasyColor · ";
    const string All = "全部已着色", Backup = "原色记录（请勿编辑）";
    static readonly Guid Id = new Guid("aab9e9c9-c959-4567-99c0-e0361496da73");
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    readonly Document doc;
    readonly bool english;
    readonly int index;
    readonly GroupItem parent;
    internal readonly Dictionary<ModelItem,string> Marks = new Dictionary<ModelItem,string>();
    readonly Dictionary<ModelItem,string> original = new Dictionary<ModelItem,string>();
    readonly Dictionary<string,string> titles=new Dictionary<string,string>();
    internal sealed class SelectionInfo {
        internal int RawSelected;
        internal int GeometryCount;
        internal bool Capped;
    }
    static string Hex(string title) {
        if(title==null || title.Length<7) return null;
        int i=title.Length-7;
        if(i!=0 && (i<4 || !title.Substring(0,i).EndsWith(" · ",StringComparison.Ordinal))) return null;
        string key=title.Substring(i);
        return key[0]=='#' && key.Skip(1).All(Uri.IsHexDigit)?key.ToUpperInvariant():null;
    }
    static string Title(string key,IDictionary<string,string> names) {
        string name;
        return names!=null && names.TryGetValue(key,out name) && !String.IsNullOrWhiteSpace(name)?name.Trim()+" · "+key:key;
    }
    internal static void Rename(Document d,IDictionary<string,string> changes) {
        var folder=d==null?null:d.SelectionSets.ResolveGuid(Id) as FolderItem;
        if(folder==null) return;
        var edits=folder.Children.OfType<SelectionSet>()
            .Select(s=>new {Set=s,Key=Hex(s.DisplayName)})
            .Where(x=>x.Key!=null && changes.ContainsKey(x.Key) && x.Set.HasExplicitModelItems)
            .Select(x=>new {x.Set,Name=Title(x.Key,changes)})
            .Where(x=>x.Set.DisplayName!=x.Name).ToArray();
        if(edits.Length==0) return;
        using(var t=d.BeginTransaction(Prefix+"Rename")) {
            var unique=new Dictionary<string,string>();
            foreach(var edit in edits) unique[Hex(edit.Name)]=edit.Name;
            RenameRecords(d,unique);
            foreach(var edit in edits) d.SelectionSets.EditDisplayName(edit.Set,edit.Name);
            t.Commit();
        }
    }
    void Require(bool ok) {
        if (!ok) throw new InvalidOperationException(english?"Color sets were edited manually. Undo changes to the EasyColor folder or restore via Maintenance -> Records.":"EasyColor 颜色集合已被手工改动，操作已停止。请撤销手工编辑，或在「交接与维护 → 模型内置记录」中恢复。");
    }
    IEnumerable<ModelItem> Items(SavedItem item) {
        var s = item as SelectionSet;
        Require(s != null && s.HasExplicitModelItems);
        return s.ExplicitModelItems;
    }
    Color Parse(string key) {
        var c = key.Split(',');
        Require(c.Length == 3);
        return new Color(double.Parse(c[0],Inv), double.Parse(c[1],Inv), double.Parse(c[2],Inv));
    }
    static bool Same(Color a,Color b) {
        return Math.Abs(a.R-b.R)<1e-6 && Math.Abs(a.G-b.G)<1e-6 && Math.Abs(a.B-b.B)<1e-6;
    }
    static string Key(Color c) {
        return string.Join(",",new[]{c.R,c.G,c.B}.Select(v=>v.ToString("R",Inv)));
    }
    internal Paint(Document document,bool english=false,bool rebuilding=false) {
        this.english=english;
        doc = document;
        var folder=doc.SelectionSets.ResolveGuid(Id) as FolderItem;
        index=-1;
        if(folder!=null) {
            parent=folder.Parent ?? doc.SelectionSets.RootItem;
            index=parent.Children.IndexOf(folder);
            Require(index>=0);
            if(rebuilding) return;
            HashSet<ModelItem> total=null;
            foreach(var s in folder.Children) {
                if(s.DisplayName == All) {
                    Require(total==null);
                    total = new HashSet<ModelItem>(Items(s));
                } else if(s.DisplayName == Backup) {
                    Require(s is FolderItem);
                    foreach(var b in ((FolderItem)s).Children) {
                        Parse(b.DisplayName);
                        foreach(var item in Items(b)) {
                            Require(!original.ContainsKey(item));
                            original.Add(item,b.DisplayName);
                        }
                    }
                } else {
                    var key=Hex(s.DisplayName);
                    Require(key!=null && !titles.ContainsKey(key));
                    titles.Add(key,s.DisplayName);
                    foreach(var item in Items(s)) {
                        Require(!Marks.ContainsKey(item));
                        Marks.Add(item,key);
                    }
                }
            }
            Require(total!=null && total.SetEquals(Marks.Keys) && original.Keys.All(Marks.ContainsKey));
        }
    }
    // Crash-proof read of set counts for the UI; never throws ArgumentException on duplicate keys.
    internal static SortedDictionary<string,int> GroupCounts(Document d) {
        var result=new SortedDictionary<string,int>(StringComparer.Ordinal);
        var f=d==null?null:d.SelectionSets.ResolveGuid(Id) as FolderItem;
        if(f!=null) foreach(var child in f.Children) {
            var set=child as SelectionSet;
            var k=Hex(child.DisplayName);
            if(set!=null && k!=null && set.HasExplicitModelItems) {
                int existing;
                if(result.TryGetValue(k,out existing)) result[k]=existing+set.ExplicitModelItems.Count;
                else result.Add(k,set.ExplicitModelItems.Count);
            }
        }
        return result;
    }
    internal static string CheckSetIntegrity(Document d,bool english) {
        var f=d==null?null:d.SelectionSets.ResolveGuid(Id) as FolderItem;
        if(f==null) return null;
        bool hasAll=false;
        var seen=new HashSet<string>(StringComparer.Ordinal);
        foreach(var child in f.Children) {
            if(child.DisplayName==All) {
                var s=child as SelectionSet;
                if(hasAll || s==null || !s.HasExplicitModelItems)
                    return english?"EasyColor folder has duplicate or invalid 'All' set.":"EasyColor 文件夹中「全部已着色」集合异常或重复。";
                hasAll=true;
            } else if(child.DisplayName==Backup) {
                if(!(child is FolderItem))
                    return english?"EasyColor backup folder was modified.":"EasyColor 原色记录文件夹结构异常。";
            } else {
                var s=child as SelectionSet;
                var k=Hex(child.DisplayName);
                if(s==null || !s.HasExplicitModelItems || k==null)
                    return english?"EasyColor folder contains an unrecognized item.":"EasyColor 文件夹包含异常子项。";
                if(!seen.Add(k))
                    return english?"Duplicate color set found ("+k+"). Remove duplicate or restore from Records.":"检测到重复色组（"+k+"），请删除重复项或从内置记录恢复。";
            }
        }
        if(!hasAll && seen.Count>0)
            return english?"EasyColor folder is missing the 'All colored' set.":"EasyColor 文件夹缺少「全部已着色」集合。";
        return null;
    }
    internal static List<ModelItem> Members(Document d,string hex) {
        var folder=d==null?null:d.SelectionSets.ResolveGuid(Id) as FolderItem;
        if(folder==null) return new List<ModelItem>();
        var list=new List<ModelItem>();
        var dedup=new HashSet<ModelItem>();
        foreach(var s in folder.Children.OfType<SelectionSet>()) {
            if(!s.HasExplicitModelItems) continue;
            bool match=hex==null?s.DisplayName==All:Hex(s.DisplayName)==hex;
            if(!match) continue;
            foreach(var item in s.ExplicitModelItems) if(dedup.Add(item)) list.Add(item);
        }
        return list;
    }
    static SelectionSet Set(string label,IEnumerable<ModelItem> items) {
        var m=new ModelItemCollection();
        m.AddRange(items);
        return new SelectionSet(m){DisplayName=label};
    }
    FolderItem Build() {
        var f = new FolderItem{DisplayName="EasyColor",Guid=Id};
        f.Children.Add(Set(All,Marks.Keys));
        foreach(var g in Marks.Keys.GroupBy(x=>Marks[x]).OrderBy(g=>g.Key))
            f.Children.Add(Set(titles[g.Key],g));
        if(original.Count>0) {
            var b=new FolderItem{DisplayName=Backup};
            foreach(var g in original.Keys.GroupBy(x=>original[x]))
                b.Children.Add(Set(g.Key,g));
            f.Children.Add(b);
        }
        return f;
    }
    internal static HashSet<ModelItem> Selected(Document d) {
        var m=new ModelItemCollection(d.CurrentSelection.SelectedItems);
        m.MakeDisjoint();
        return new HashSet<ModelItem>(m.SelectMany(x=>x.DescendantsAndSelf).Where(x=>x.HasGeometry));
    }
    // Fast bounded summary for the live UI selection banner (never stalls on full-plant selection).
    internal static SelectionInfo SelectedSummary(Document d,int cap=2000) {
        var info=new SelectionInfo();
        if(d==null || d.Models.Count==0) return info;
        var sel=d.CurrentSelection.SelectedItems;
        info.RawSelected=sel.Count;
        if(info.RawSelected==0) return info;
        var stack=new Stack<IEnumerator<ModelItem>>();
        int visited=0;
        int visitCap=cap*4;
        try {
            var roots=new ModelItemCollection(sel);
            roots.MakeDisjoint();
            stack.Push(roots.GetEnumerator());
            while(stack.Count>0) {
                var it=stack.Peek();
                if(!it.MoveNext()) {stack.Pop().Dispose();continue;}
                var cur=it.Current;
                visited++;
                if(cur.HasGeometry) {
                    info.GeometryCount++;
                    if(info.GeometryCount>=cap) {info.Capped=true;break;}
                }
                if(visited>=visitCap) {info.Capped=true;break;}
                if(cur.Children.Any()) stack.Push(cur.Children.GetEnumerator());
            }
        } finally {
            while(stack.Count>0) stack.Pop().Dispose();
        }
        return info;
    }
    internal sealed class Scan : IDisposable {
        readonly IEnumerator<ModelItem> items;
        readonly Color color;
        readonly Document doc;
        HashSet<ModelItem> marked;
        internal int Visited;
        internal readonly List<ModelItem> Found=new List<ModelItem>();
        internal Scan(Document d,string hex,bool selectionOnly) {
            doc=d;
            int rgb=Convert.ToInt32(hex.Substring(1),16);
            color=Color.FromByteRGB((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb);
            IEnumerable<ModelItem> roots=d.Models.RootItems;
            if(selectionOnly) {
                var selected=new ModelItemCollection(d.CurrentSelection.SelectedItems);
                selected.MakeDisjoint();
                roots=selected;
            }
            items=roots.SelectMany(r=>r.DescendantsAndSelf).GetEnumerator();
        }
        internal bool Step() {
            var clock=System.Diagnostics.Stopwatch.StartNew();
            do {
                if(!items.MoveNext()) return false;
                var item=items.Current;
                Visited++;
                if(item.HasGeometry && Same(item.Geometry.PermanentColor,color)) {
                    if(marked==null) marked=new HashSet<ModelItem>(Members(doc,null));
                    if(!marked.Contains(item)) Found.Add(item);
                }
            } while(clock.ElapsedMilliseconds<30);
            return true;
        }
        public void Dispose() {items.Dispose();}
    }
    internal int Include(List<ModelItem> found,string hex,IDictionary<string,string> names) {
        if(found.Count==0) return 0;
        if(!titles.ContainsKey(hex)) titles.Add(hex,Title(hex,names));
        foreach(var item in found) {
            var geo=item.Geometry;
            if(!Same(geo.PermanentColor,geo.OriginalColor)) original[item]=Key(geo.PermanentColor);
            Marks.Add(item,hex);
        }
        var folder=Build();
        using(var t=doc.BeginTransaction(Prefix+"+"+hex)) {
            Record(found);
            Store(folder);
            t.Commit();
        }
        return found.Count;
    }
    void Store(FolderItem folder) {
        var sets=doc.SelectionSets;
        if(folder==null) sets.RemoveAt(parent,index);
        else if(index<0) sets.AddCopy(folder);
        else sets.ReplaceWithCopy(parent,index,folder);
    }
    internal int Change(IEnumerable<ModelItem> source, string hex, bool clear=false, IDictionary<string,string> names=null) {
        var targets=new HashSet<ModelItem>(source);
        Color color=null;
        var restore = new Dictionary<ModelItem,string>();
        var transparency=new Dictionary<ModelItem,double>();
        if(hex!=null) {
            int rgb=Convert.ToInt32(hex.Substring(1),16);
            color=Color.FromByteRGB((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb);
            if(!titles.ContainsKey(hex)) titles.Add(hex,Title(hex,names));
            targets.RemoveWhere(x=>Marks.ContainsKey(x) && Marks[x]==hex && Same(x.Geometry.PermanentColor,color));
        } else targets.IntersectWith(Marks.Keys);
        if(targets.Count==0) return 0;
        foreach(var item in targets) {
            var geo=item.Geometry;
            if(item.Children.Any() && item.Descendants.Any(x=>x.HasGeometry && !targets.Contains(x)))
                throw new InvalidOperationException(english?"Select the entire parent including its child geometry.":"选中对象包含其他颜色的下级几何体，请选中整个父项一起操作。");
            if(hex!=null) {
                if(!Marks.ContainsKey(item) && !Same(geo.PermanentColor,geo.OriginalColor))
                    original[item]=Key(geo.PermanentColor);
                Marks[item]=hex;
            } else {
                if(original.ContainsKey(item)) restore[item]=original[item];
                if(geo.PermanentTransparency!=geo.OriginalTransparency)
                    transparency[item]=geo.PermanentTransparency;
                original.Remove(item);
                Marks.Remove(item);
            }
        }
        var folder=Marks.Count==0 ? null : Build();
        using(var t=doc.BeginTransaction(Prefix+(hex??(english?"Restore":"恢复原色")))) {
            Record(targets);
            if(hex!=null) doc.Models.OverridePermanentColor(targets,color);
            else {
                doc.Models.ResetPermanentMaterials(targets);
                foreach(var g in restore.Keys.GroupBy(x=>restore[x]))
                    doc.Models.OverridePermanentColor(g,Parse(g.Key));
                foreach(var g in transparency.Keys.GroupBy(x=>transparency[x]))
                    doc.Models.OverridePermanentTransparency(g,g.Key);
            }
            Store(folder);
            if(clear) doc.CurrentSelection.Clear();
            t.Commit();
        }
        return targets.Count;
    }
}
}
