using System;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using Autodesk.Navisworks.Api;

namespace RobinColor {
internal class Paint {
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
            foreach(var edit in edits) d.SelectionSets.EditDisplayName(edit.Set,edit.Name);
            t.Commit();
        }
    }
    void Require(bool ok) {
        if (!ok) throw new InvalidOperationException(english?"Color sets were edited. Undo changes to the EasyColor folder first.":"着色选择集已被改动，操作已停止。请撤销对该组的手工编辑。");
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
    internal Paint(Document document,bool english=false) {
        this.english=english;
        doc = document;
        var folder=doc.SelectionSets.ResolveGuid(Id) as FolderItem;
        index=-1;
        if(folder!=null) {
            parent=folder.Parent ?? doc.SelectionSets.RootItem;
            index=parent.Children.IndexOf(folder);
            Require(index>=0);
            HashSet<ModelItem> total=null;
            foreach(var s in folder.Children) {
                if(s.DisplayName == All) {
                    Require(total==null);
                    total = new HashSet<ModelItem>(Items(s));
                } else if(s.DisplayName == Backup) {
                    Require(s is FolderItem);
                    foreach(var b in ((FolderItem)s).Children) {
                        Parse(b.DisplayName);
                        foreach(var item in Items(b)) original.Add(item,b.DisplayName);
                    }
                } else {
                    var key=Hex(s.DisplayName);
                    Require(key!=null && !titles.ContainsKey(key));
                    titles.Add(key,s.DisplayName);
                    foreach(var item in Items(s)) Marks.Add(item,key);
                }
            }
            Require(total!=null && total.SetEquals(Marks.Keys) && original.Keys.All(Marks.ContainsKey));
        }
    }
    // Read only counts for the palette; full membership and original-color validation
    // remain mandatory before changing the model. Never rebuild a geometry index on focus.
    internal static SortedDictionary<string,int> GroupCounts(Document d) {
        var result=new SortedDictionary<string,int>(StringComparer.Ordinal);
        var f=d==null?null:d.SelectionSets.ResolveGuid(Id) as FolderItem;
        if(f!=null) foreach(var child in f.Children) {
            var set=child as SelectionSet;
            var k=Hex(child.DisplayName);
            if(set!=null && k!=null && set.HasExplicitModelItems)
                result.Add(k,set.ExplicitModelItems.Count);
        }
        return result;
    }
    internal static List<ModelItem> Members(Document d,string hex) {
        var folder=d.SelectionSets.ResolveGuid(Id) as FolderItem;
        var set=folder==null?null:folder.Children.OfType<SelectionSet>().SingleOrDefault(s=>
            hex==null?s.DisplayName==All:Hex(s.DisplayName)==hex);
        return set!=null && set.HasExplicitModelItems?set.ExplicitModelItems.ToList():new List<ModelItem>();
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
    internal List<ModelItem> FindMissing(string hex,Func<int,bool> proceed) {
        int rgb=Convert.ToInt32(hex.Substring(1),16);
        var color=Color.FromByteRGB((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb);
        var found=new List<ModelItem>();
        int n=0;
        foreach(var item in doc.Models.RootItems.SelectMany(r=>r.DescendantsAndSelf)) {
            if(++n%1000==0 && !proceed(n)) return null;
            if(item.HasGeometry && Same(item.Geometry.PermanentColor,color) && !Marks.ContainsKey(item)) found.Add(item);
        }
        return found;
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
