using System;
using System.Linq;
using Autodesk.Navisworks.Api;
using Autodesk.Navisworks.Api.Plugins;
using RobinColor;
[Plugin("RobinCheck","RBN1")]
public class Check:AddInPlugin{
 public override int Execute(params string[] a){
 using(var w=new System.IO.StreamWriter(a[0],a.Length>2)){
 w.AutoFlush=true;
 Action<bool,string> test=(b,s)=>{if(!b)throw new Exception(s);w.WriteLine("PASS "+s);};
 try{
 var d=Application.ActiveDocument;
 if(!String.Equals(System.IO.Path.GetFullPath(d.FileName),a[1],StringComparison.OrdinalIgnoreCase)) throw new Exception("Unexpected test document");
 var g=d.Models.RootItems.SelectMany(x=>x.DescendantsAndSelf).Where(x=>x.HasGeometry).ToList();
 var first=g.Take(1).ToList();
 var pre=Color.FromByteRGB(15,77,179);
 if(a.Length==2){
 using(var form=new Palette()){
 form.Show();
 Action<string> click=s=>form.Controls.OfType<System.Windows.Forms.Button>().Single(b=>b.Text==s).PerformClick();
 var combo=form.Controls.OfType<System.Windows.Forms.ComboBox>().Single();
 d.CurrentSelection.CopyFrom(d.Models.RootItems);
 click("黄");
 test(d.CurrentSelection.SelectedItems.Count==0 && new Paint(d).Marks.Count==g.Count && d.NextUndo.StartsWith(Paint.Prefix),"yellow + clear");
 click("选中该组");click("绿");click("撤销上一步");
 test(new Paint(d).Marks.Count==g.Count && new Paint(d).Marks.Values.All(x=>x=="#FFFF00"),"green undo");
 click("撤销上一步");test(new Paint(d).Marks.Count==0,"undo across selection");click("重做");click("重做");
 test(new Paint(d).Marks.Count==g.Count && new Paint(d).Marks.Values.All(x=>x=="#00FF00"),"green redo");
 d.CurrentSelection.CopyFrom(first);click("蓝");
 test(combo.Items.Count==3,"groups");
 combo.SelectedIndex=1;click("选中该组");
 test(d.CurrentSelection.SelectedItems.Count==1,"select blue");
 click("隐藏该组");
 test(g[0].IsHidden && g.Skip(1).All(m=>!m.IsHidden) && d.CurrentSelection.SelectedItems.Count==0,"hide selected group only");
 click("撤销上一步");test(!g[0].IsHidden,"undo hide");
 click("重做");test(g[0].IsHidden,"redo hide");
 click("显示该组");test(!g[0].IsHidden && Paint.GroupCounts(d)["#0000FF"]==1,"show keeps group");
 combo.SelectedIndex=2;click("隐藏该组");
 combo.SelectedIndex=1;click("显示该组");
 test(g.Skip(1).All(m=>m.IsHidden),"show leaves other group hidden");
 combo.SelectedIndex=0;click("显示该组");test(g.All(m=>!m.IsHidden),"show all colored");
 combo.SelectedIndex=1;
 click("恢复该组原色");
 test(new Paint(d).Marks.Count==g.Count-1,"restore blue");
 test(combo.SelectedIndex==-1,"removed group cleared");
 click("恢复该组原色");
 test(new Paint(d).Marks.Count==g.Count-1,"second click must not restore unrelated groups");
 combo.SelectedIndex=0;click("恢复该组原色");
 test(new Paint(d).Marks.Count==0,"explicit restore all");
 test(form.Controls.OfType<System.Windows.Forms.Button>().Count(b=>!b.Enabled && b.Text=="—")==4,"empty recent");
 var apply=typeof(Palette).GetMethod("Apply",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
 foreach(var hex in new[]{"#123456","#FFAA00","#000000","#FFFFFF","#557799"}) {
    d.CurrentSelection.CopyFrom(first);
    apply.Invoke(form,new object[]{hex});
 }
 Func<string> order=()=>string.Join(",",form.Controls.OfType<System.Windows.Forms.Button>().Where(b=>b.Text.Length==6 && b.Text.All(Uri.IsHexDigit)).OrderBy(b=>b.Left).Select(b=>b.Text));
 test(order()=="557799,FFFFFF,000000,FFAA00","newest four");
 var swatch=form.Controls.OfType<System.Windows.Forms.Button>().Single(b=>b.Text=="FFAA00");
 test(System.Windows.Forms.TextRenderer.MeasureText(swatch.Text,swatch.Font).Width<=swatch.ClientSize.Width,"full RGB code fits");
 d.CurrentSelection.CopyFrom(first);click("FFAA00");
 test(order()=="FFAA00,557799,FFFFFF,000000" && new Paint(d).Marks[g[0]]=="#FFAA00","reuse and move first");
 d.CurrentSelection.CopyFrom(first);click("红");
 test(order()=="FFAA00,557799,FFFFFF,000000","preset excluded");
 click("恢复该组原色");
 using(var again=new Palette()){
 test(again.Controls.OfType<System.Windows.Forms.Button>().Any(b=>b.Text=="FFAA00" && b.Left==again.Controls.OfType<System.Windows.Forms.Button>().Min(c=>c.Left)),"persisted");
 }
 var mouse=typeof(System.Windows.Forms.Control).GetMethod("OnMouseUp",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
 Action<string> pin=label=>mouse.Invoke(form.Controls.OfType<System.Windows.Forms.Button>().Single(b=>b.Text==label),new object[]{new System.Windows.Forms.MouseEventArgs(System.Windows.Forms.MouseButtons.Right,1,10,10,0)});
 Action<string> use=hex=>{d.CurrentSelection.CopyFrom(first);apply.Invoke(form,new object[]{hex});};
 var undo=d.NextUndo;
 pin("557799");pin("000000");
 test(d.NextUndo==undo && new Paint(d).Marks.Count==0,"right click leaves model untouched");
 use("#111111");use("#222222");use("#333333");
 test(order()=="333333,557799,222222,000000","two fixed nonadjacent");
 d.CurrentSelection.CopyFrom(first);click("557799");
 test(order()=="333333,557799,222222,000000" && new Paint(d).Marks[g[0]]=="#557799","reuse pin");
 pin("333333");pin("222222");use("#AABBCC");
 test(order()=="333333,557799,222222,000000" && new Paint(d).Marks[g[0]]=="#AABBCC","all pinned");
 pin("557799");use("#654321");
 test(order()=="333333,654321,222222,000000","unpin single");
 using(var reopened=new Palette()){
 reopened.Show();d.CurrentSelection.CopyFrom(first);apply.Invoke(reopened,new object[]{"#778899"});
 test(string.Join(",",reopened.Controls.OfType<System.Windows.Forms.Button>().Where(b=>b.Text.Length==6 && b.Text.All(Uri.IsHexDigit)).OrderBy(b=>b.Left).Select(b=>b.Text))=="333333,778899,222222,000000","pinned after reopen");
 reopened.Close();
 }
 click("恢复该组原色");
 form.Close();
 }
 d.CurrentSelection.CopyFrom(d.Models.RootItems);
 test(Paint.Selected(d).Count==g.Count,"parent selection "+g.Count);
 Features.Run(d,a[0],test);
 d.CurrentSelection.CopyFrom(d.Models.RootItems);
 var sets=d.SelectionSets;
 int root=sets.Value.Count;
 new Paint(d).Change(first,"#123456");
 sets.AddCopy(new FolderItem{DisplayName="Test folder"});
 sets.Move(sets.RootItem,root,(GroupItem)sets.Value[root+1],0);
 var moved=new Paint(d);
 test(moved.Marks.Count==1,"find nested color folder");
 moved.Change(first,"#654321");
 test(sets.Value.Count==root+1 && new Paint(d).Marks[g[0]]=="#654321","update nested in place");
 new Paint(d).Change(first,null);
 test(((GroupItem)sets.Value[root]).Children.Count==0,"restore nested in place");
 sets.RemoveAt(root);
 d.Models.OverridePermanentColor(first,pre);
 d.Models.OverridePermanentTransparency(first,0.45);
 var scan=new Paint(d);
 var missing=scan.FindMissing("#0F4DB3",n=>true);
 test(missing.Count==1 && missing[0].Equals(g[0]),"scan missing RGB");
 scan.Include(missing,"#0F4DB3",null);
 test(new Paint(d).FindMissing("#0F4DB3",n=>true).Count==0 && g[0].Geometry.PermanentColor.ToString()==pre.ToString(),"include once without repaint");
 d.Undo();test(new Paint(d).Marks.Count==0,"undo include");
 test(new Paint(d).Change(first,"#0F4DB3")==1 && Paint.GroupCounts(d)["#0F4DB3"]==1,"register same permanent RGB");
 new Paint(d).Change(first,null);
 test(g[0].Geometry.PermanentColor.ToString()==pre.ToString(),"same RGB backup intact");
 new Paint(d).Change(Paint.Selected(d),"#FF0000");
 test(new Paint(d).Marks.Count==g.Count,"all red");
 new Paint(d).Change(first,"#0044FF");
 test(new Paint(d).Marks[g[0]]=="#0044FF","custom RGB");test(new Paint(d).Change(first,"#0044FF")==0,"no duplicate");
 d.Undo();test(new Paint(d).Marks[g[0]]=="#FF0000" && g[0].Geometry.PermanentColor.Equals(Color.Red),"undo 1");
 d.Undo();test(new Paint(d).Marks.Count==0 && g[0].Geometry.PermanentColor.ToString()==pre.ToString(),"undo 2");
 d.Redo();d.Redo();
 var p=new Paint(d);
 test(p.Marks.Count==g.Count,"redo");
 p.Change(p.Marks.Where(x=>x.Value=="#FF0000").Select(x=>x.Key),null);
 test(new Paint(d).Marks.Count==1 && g.Skip(1).All(x=>x.Geometry.PermanentColor.Equals(x.Geometry.OriginalColor)),"group restore");
 Paint.Rename(d,new System.Collections.Generic.Dictionary<string,string>{{"#0044FF","已完成"}});
 d.SaveFile(System.IO.Path.ChangeExtension(a[0],"nwd"));
 }else{
 var p=new Paint(d);
 test(p.Marks.Count==1 && Paint.GroupCounts(d)["#0044FF"]==1 && ((GroupItem)d.SelectionSets.Value[0]).Children[1].DisplayName=="已完成 · #0044FF","reopen named set");
 p.Change(p.Marks.Keys,null);

 test(new Paint(d).Marks.Count==0 && g[0].Geometry.PermanentColor.ToString()==pre.ToString() && Math.Abs(g[0].Geometry.PermanentTransparency-0.45)<0.001,"restore preexisting color and transparency");
 }
 }catch(Exception e){w.WriteLine(e);return 1;}
 }return 0;}
}
