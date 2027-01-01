// SPDX-License-Identifier: GPL-3.0-only
// Copyright (c) 2026-2027 Robin (https://github.com/1164origami/EasyColor)

using System;
using System.Linq;
using System.Collections.Generic;
using Autodesk.Navisworks.Api;
using Autodesk.Navisworks.Api.Data;

namespace RobinColor {
internal partial class Paint {
    const string Table="RobinEasyColorV1";
    internal sealed class RestoreReport {
        internal int Total;
        internal int Matched;
        internal int PathMissing;
        internal int ShapeChanged;
        internal int ColorChanged;
        internal int SetConflict;
        internal readonly List<string> Samples=new List<string>();
        internal readonly Dictionary<ModelItem,string> VerifiedMarks=new Dictionary<ModelItem,string>();
        internal readonly Dictionary<ModelItem,string> VerifiedOriginal=new Dictionary<ModelItem,string>();
        internal readonly Dictionary<string,string> VerifiedTitles=new Dictionary<string,string>();
        internal int Issues { get { return PathMissing+ShapeChanged+ColorChanged+SetConflict; } }
        internal string Brief(bool english) {
            if(Total==0) return english?"No embedded records.":"无内置记录。";
            if(Issues==0) return english
                ?string.Format("All {0} records verified.",Matched)
                :string.Format("共 {0} 条记录全部校验通过。",Matched);
            var parts=new List<string>();
            if(PathMissing>0) parts.Add(english?"path missing "+PathMissing:"路径失效 "+PathMissing);
            if(ShapeChanged>0) parts.Add(english?"geometry moved "+ShapeChanged:"几何变动 "+ShapeChanged);
            if(ColorChanged>0) parts.Add(english?"color changed "+ColorChanged:"颜色已改 "+ColorChanged);
            if(SetConflict>0) parts.Add(english?"set conflict "+SetConflict:"集合冲突 "+SetConflict);
            return english
                ?string.Format("{0} of {1} matched; {2} issue(s): {3}.",Matched,Total,Issues,string.Join(", ",parts))
                :string.Format("共 {1} 条记录：{0} 项匹配，{2} 项异常（{3}）。",Matched,Total,Issues,string.Join("、",parts));
        }
    }
    static bool Exists(Document d) {
        using(var c=d.Database.Value.CreateCommand()) {
            c.CommandText="SELECT count(*) FROM sqlite_master WHERE type='table' AND name='"+Table+"'";
            return Convert.ToInt32(c.ExecuteScalar())!=0;
        }
    }
    internal static Dictionary<string,int> Summary(Document d) {
        var counts=new Dictionary<string,int>();
        if(d==null || d.Models.Count==0 || !Exists(d)) return counts;
        using(var c=d.Database.Value.CreateCommand()) {
            c.CommandText="SELECT hex,count(*) FROM "+Table+" GROUP BY hex";
            using(var r=c.ExecuteReader()) while(r.Read()) counts.Add(r.GetString(0),Convert.ToInt32(r[1]));
        }
        return counts;
    }
    internal static bool Differs(Document d,IDictionary<string,int> groups,Dictionary<string,int> saved) {
        if(saved.Count==0) return false;
        if(groups.Count!=saved.Count || saved.Any(k=>!groups.ContainsKey(k.Key) || groups[k.Key]!=k.Value)) return true;
        var folder=d==null?null:d.SelectionSets.ResolveGuid(Id) as FolderItem;
        if(folder==null) return true;
        var all=folder.Children.OfType<SelectionSet>().FirstOrDefault(x=>x.DisplayName==All);
        return all==null || !all.HasExplicitModelItems || all.ExplicitModelItems.Count!=saved.Values.Sum();
    }
    static string Identity(ModelItem m) {
        var b=m.BoundingBox();
        return m.InstanceGuid.ToString("N")+":"+string.Join(",",new[]{b.Min.X,b.Min.Y,b.Min.Z,b.Max.X,b.Max.Y,b.Max.Z}.Select(v=>v.ToString("F5",Inv)));
    }
    static void Write(Document d,Action<NavisworksCommand> action) {
        using(var tr=d.Database.BeginTransaction(DatabaseChangedAction.Edited)) {
            using(var c=tr.Connection.CreateCommand()) {
                c.CommandText="CREATE TABLE IF NOT EXISTS "+Table+" (id INTEGER PRIMARY KEY, path TEXT UNIQUE, hex TEXT, title TEXT, prior TEXT, shape TEXT)";
                c.ExecuteNonQuery();
                d.Database.EnableTableUndoable(Table);
                action(c);
            }
            tr.Commit();
        }
    }
    static void RenameRecords(Document d,Dictionary<string,string> names) {
        if(!Exists(d)) return;
        Write(d,c=>{
            c.CommandText="UPDATE "+Table+" SET title=@title WHERE hex=@hex";
            foreach(var pair in names) {
                c.Parameters.Clear();
                c.Parameters.AddWithValue("@title",pair.Value);
                c.Parameters.AddWithValue("@hex",pair.Key);
                c.ExecuteNonQuery();
            }
        });
    }
    void Record(IEnumerable<ModelItem> changed) {
        var saved=Summary(doc);
        if(changed!=null && Differs(doc,GroupCounts(doc),saved))
            throw new InvalidOperationException(english?"Sets differ from embedded records. Open Maintenance -> Records first.":"集合与内置记录数量不符，请先打开「交接与维护 → 模型内置记录」核对。");
        bool full=changed==null || saved.Count==0;
        Write(doc,c=>{
            if(full){c.CommandText="DELETE FROM "+Table;c.ExecuteNonQuery();}
            foreach(var item in full?Marks.Keys:changed) {
                string key;
                c.Parameters.Clear();
                c.Parameters.AddWithValue("@path",string.Join(",",doc.Models.CreateIndexPath(item)));
                if(!full) {
                    c.CommandText="DELETE FROM "+Table+" WHERE path=@path";
                    c.ExecuteNonQuery();
                }
                if(Marks.TryGetValue(item,out key)) {
                    c.CommandText="INSERT INTO "+Table+"(path,hex,title,prior,shape) VALUES(@path,@hex,@title,@prior,@shape)";
                    c.Parameters.AddWithValue("@hex",key);
                    c.Parameters.AddWithValue("@title",titles[key]);
                    c.Parameters.AddWithValue("@prior",original.ContainsKey(item)?original[item]:"");
                    c.Parameters.AddWithValue("@shape",Identity(item));
                    c.ExecuteNonQuery();
                }
            }
        });
    }
    internal void SaveRecords() {
        Require(Marks.Count>0);
        using(var t=doc.BeginTransaction(Prefix+"Backup")) { Record(null);t.Commit(); }
    }
    static void AddSample(RestoreReport report,string text) {
        if(report.Samples.Count<6) report.Samples.Add(text);
    }
    internal static RestoreReport InspectRecords(Document d,bool english=false) {
        var report=new RestoreReport();
        if(d==null || d.Models.Count==0 || !Exists(d)) return report;
        var parser=new Paint(d,english,true);
        using(var c=d.Database.Value.CreateCommand()) {
            c.CommandText="SELECT path,hex,title,prior,shape FROM "+Table;
            using(var r=c.ExecuteReader()) while(r.Read()) {
                report.Total++;
                string pathStr=r.GetString(0),k=r.GetString(1),title=r.GetString(2),prior=r.GetString(3),shape=r.GetString(4);
                ModelItem m=null;
                try {
                    m=d.Models.ResolveIndexPath(pathStr.Split(',').Select(int.Parse).ToArray());
                } catch { m=null; }
                if(m==null || !m.HasGeometry) {
                    report.PathMissing++;
                    AddSample(report,(english?"Missing: ":"路径失效：")+k+" ["+pathStr+"]");
                    continue;
                }
                if(Identity(m)!=shape || Hex(title)!=k) {
                    report.ShapeChanged++;
                    AddSample(report,(english?"Moved/changed: ":"几何变动：")+(m.DisplayName??k));
                    continue;
                }
                int rgb=Convert.ToInt32(k.Substring(1),16);
                if(!Same(m.Geometry.PermanentColor,Color.FromByteRGB((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb))) {
                    report.ColorChanged++;
                    AddSample(report,(english?"Color changed: ":"颜色已改：")+(m.DisplayName??k)+" ("+k+")");
                    continue;
                }
                if(prior.Length>0) {
                    try { parser.Parse(prior); }
                    catch {
                        report.ShapeChanged++;
                        AddSample(report,(english?"Invalid prior color: ":"原色记录损坏：")+k);
                        continue;
                    }
                }
                if(report.VerifiedMarks.ContainsKey(m)) continue;
                report.VerifiedTitles[k]=title;
                report.VerifiedMarks.Add(m,k);
                if(prior.Length>0) report.VerifiedOriginal.Add(m,prior);
                report.Matched++;
            }
        }
        var folder=d.SelectionSets.ResolveGuid(Id) as FolderItem;
        if(folder!=null) {
            foreach(var set in folder.Children) {
                if(set.DisplayName==Backup && set is FolderItem) {
                    foreach(var b in ((FolderItem)set).Children) {
                        var s=b as SelectionSet;
                        if(s==null || !s.HasExplicitModelItems) {report.SetConflict++;continue;}
                        foreach(var m in s.ExplicitModelItems) {
                            string exp;
                            if(!report.VerifiedOriginal.TryGetValue(m,out exp) || exp!=b.DisplayName) {
                                report.SetConflict++;
                                AddSample(report,(english?"Existing backup mismatch: ":"现有原色集冲突：")+(m.DisplayName??"item"));
                            }
                        }
                    }
                } else {
                    var s=set as SelectionSet;
                    if(s==null || !s.HasExplicitModelItems) {report.SetConflict++;continue;}
                    foreach(var m in s.ExplicitModelItems) {
                        string exp;
                        if(!report.VerifiedMarks.TryGetValue(m,out exp) || (set.DisplayName!=All && Hex(set.DisplayName)!=exp)) {
                            report.SetConflict++;
                            AddSample(report,(english?"Existing set conflict: ":"现有色组冲突：")+(m.DisplayName??set.DisplayName));
                        }
                    }
                }
            }
        }
        return report;
    }
    internal static int RestoreRecords(Document d,bool english=false,bool allowPartial=false) {
        var report=InspectRecords(d,english);
        if(report.Total==0)
            throw new InvalidOperationException(english?"No embedded records found in this model.":"当前模型中没有内置记录。");
        if(!allowPartial && report.Issues>0)
            throw new InvalidOperationException(report.Brief(english)+(english?" Nothing restored.":" 已停止恢复，集合未改动。"));
        if(report.Matched==0)
            throw new InvalidOperationException(english?"No valid matching items could be restored.":"没有可安全恢复的匹配项，集合未改动。");
        var p=new Paint(d,english,true);
        foreach(var kv in report.VerifiedTitles) p.titles[kv.Key]=kv.Value;
        foreach(var kv in report.VerifiedMarks) p.Marks[kv.Key]=kv.Value;
        foreach(var kv in report.VerifiedOriginal) p.original[kv.Key]=kv.Value;
        var rebuilt=p.Build();
        using(var t=d.BeginTransaction(Prefix+"Recover")) {
            p.Store(rebuilt);
            if(allowPartial && report.Issues>0) p.Record(null);
            t.Commit();
        }
        return p.Marks.Count;
    }
}
}
