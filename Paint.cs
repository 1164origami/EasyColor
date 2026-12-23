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
                    var key=s.DisplayName;
                    Require(key.Length==7 && key[0]=='#');
                    Convert.ToInt32(key.Substring(1),16);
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
            var k=child.DisplayName;
            if(set!=null && k!=null && k.Length==7 && k[0]=='#' && set.HasExplicitModelItems)
                result.Add(k,set.ExplicitModelItems.Count);
        }
        return result;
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
            f.Children.Add(Set(g.Key,g));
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
    internal int Change(IEnumerable<ModelItem> source, string hex, bool clear=false) {
        var targets=new HashSet<ModelItem>(source);
        Color color=null;
        var restore = new Dictionary<ModelItem,string>();
        var transparency=new Dictionary<ModelItem,double>();
        if(hex!=null) {
            int rgb=Convert.ToInt32(hex.Substring(1),16);
            color=Color.FromByteRGB((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb);
            targets.RemoveWhere(x=>Same(x.Geometry.PermanentColor,color) && (!Marks.ContainsKey(x)||Marks[x]==hex));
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
        var sets=doc.SelectionSets;
        using(var t=doc.BeginTransaction(Prefix+(hex??(english?"Restore":"恢复原色")))) {
            if(hex!=null) doc.Models.OverridePermanentColor(targets,color);
            else {
                doc.Models.ResetPermanentMaterials(targets);
                foreach(var g in restore.Keys.GroupBy(x=>restore[x]))
                    doc.Models.OverridePermanentColor(g,Parse(g.Key));
                foreach(var g in transparency.Keys.GroupBy(x=>transparency[x]))
                    doc.Models.OverridePermanentTransparency(g,g.Key);
            }
            if(folder==null) sets.RemoveAt(parent,index);
            else if(index<0) sets.AddCopy(folder);
            else sets.ReplaceWithCopy(parent,index,folder);
            if(clear) doc.CurrentSelection.Clear();
            t.Commit();
        }
        return targets.Count;
    }
}
}
