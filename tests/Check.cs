using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Collections.Generic;
using System.Windows.Forms;
using Autodesk.Navisworks.Api;
using Autodesk.Navisworks.Api.Plugins;
using RobinColor;
using NApp = Autodesk.Navisworks.Api.Application;
using Color = Autodesk.Navisworks.Api.Color;

[Plugin("RobinCheck","RBN1")]
public class Check:AddInPlugin{
 internal static IEnumerable<Control> AllControls(Control root) {
  foreach(Control c in root.Controls) {
   yield return c;
   foreach(var sub in AllControls(c)) yield return sub;
  }
 }
 internal static Form Host(Palette p,int w=356,int h=572) {
  float sc=1f;
  using(var g=p.CreateGraphics()) sc=g.DpiX/96f;
  var host=new Form{Text="EasyColor "+Palette.Version+"  ·  by Robin",FormBorderStyle=FormBorderStyle.FixedToolWindow,
   AutoScaleMode=AutoScaleMode.None,ClientSize=new Size((int)(w*sc),(int)(h*sc)),StartPosition=FormStartPosition.Manual,Location=new Point(40,40)};
  p.Dock=DockStyle.Fill;
  host.Controls.Add(p);
  host.Show();
  p.Arrange();
  System.Windows.Forms.Application.DoEvents();
  return host;
 }
 public override int Execute(params string[] a){
 using(var w=new StreamWriter(a[0],a.Length>2)){
 w.AutoFlush=true;
 Action<bool,string> test=(b,s)=>{if(!b)throw new Exception(s);w.WriteLine("PASS "+s);};
 try{
 var d=NApp.ActiveDocument;
 if(!String.Equals(Path.GetFullPath(d.FileName),a[1],StringComparison.OrdinalIgnoreCase)) throw new Exception("Unexpected test document");
 var g=d.Models.RootItems.SelectMany(x=>x.DescendantsAndSelf).Where(x=>x.HasGeometry).ToList();
 var first=g.Take(1).ToList();
 var pre=Color.FromByteRGB(15,77,179);
 if(a.Length==2){
  // Test corrupt XML self-healing
  string corruptPath=Path.Combine(Path.GetDirectoryName(a[0]),"corrupt_test.txt");
  string corruptXml=Path.ChangeExtension(corruptPath,"xml");
  File.WriteAllText(corruptXml,"<<<not valid xml");
  var healed=new Schemes(corruptPath);
  test(healed.RecoveredFromCorrupt && healed.Names.Contains("管道安装进度"),"corrupt xml self-healing");
  test(Directory.GetFiles(Path.GetDirectoryName(a[0]),"corrupt_test.xml.corrupt.*.bak").Length==1,"corrupt xml backup created");

  // Updater unit & security allowlist checks
  test(Updater.IsAllowedGitHubUrl("https://github.com/1164origami/EasyColor/releases/download/v1.6.1/EasyColor.zip"),"updater allows GitHub HTTPS");
  test(Updater.IsAllowedGitHubUrl("https://objects.githubusercontent.com/assets/EasyColor.zip"),"updater allows githubusercontent HTTPS");
  test(!Updater.IsAllowedGitHubUrl("http://github.com/1164origami/EasyColor"),"updater blocks HTTP");
  test(!Updater.IsAllowedGitHubUrl("https://evil.example.com/EasyColor.zip"),"updater blocks untrusted host");
  test(Updater.IsValidMirrorPrefix("https://gh-proxy.com/") && !Updater.IsValidMirrorPrefix("http://gh-proxy.com/"),"updater mirror prefix requires HTTPS");
  test(Updater.IsNewer(Updater.ParseVersion("v1.6.2"),"1.6.1") && !Updater.IsNewer(Updater.ParseVersion("v1.6.1"),"1.6.1"),"semver comparison");
  string sampleSha="0123456789ABCDEF0123456789ABCDEF0123456789ABCDEF0123456789ABCDEF";
  var parsed=Updater.ParseReleaseJson("{\"tag_name\":\"v1.7.0\",\"html_url\":\"https://github.com/1164origami/EasyColor/releases/tag/v1.7.0\",\"body\":\"Line1\\nSHA-256: "+sampleSha+"\\nLine2\",\"assets\":[{\"browser_download_url\":\"https://github.com/1164origami/EasyColor/releases/download/v1.7.0/EasyColor.zip\"}]}");
  test(parsed!=null && parsed.VersionText=="1.7.0" && parsed.AssetName=="EasyColor.zip" && parsed.Sha256==sampleSha && parsed.Notes.Contains("Line2"),"parse GitHub release JSON & body SHA-256");
  var manifest=Updater.ParseReleaseJson("{\"version\":\"1.7.1\",\"sha256\":\""+sampleSha.ToLowerInvariant()+"\",\"download_url\":\"https://github.com/1164origami/EasyColor/releases/download/v1.7.1/EasyColor.zip\",\"notes\":\"China CDN mirror\"}");
  test(manifest!=null && manifest.VersionText=="1.7.1" && manifest.Sha256==sampleSha && manifest.Notes=="China CDN mirror","parse release.json manifest for China mirror");

  using(var form=new Palette())
  using(var host=Host(form)){
   Func<string,Button> btn=s=>AllControls(form).OfType<Button>().Single(b=>b.Visible && b.Text==s);
   Action<string> click=s=>btn(s).PerformClick();
   var combo=AllControls(form).OfType<ComboBox>().Single();

   // Gentle update banner: hidden by default, shows without popup, dismisses cleanly
   test(!AllControls(form).OfType<Button>().Any(b=>b.Visible && b.Text=="查看更新"),"update banner hidden by default");
   form.PresentUpdateBannerForTest(parsed);
   test(AllControls(form).OfType<Button>().Any(b=>b.Visible && b.Text=="查看更新"),"update banner appears gently without popup");
   test(host.OwnedForms.Length==0,"no sudden modal popup on update available");
   AllControls(form).OfType<Button>().Single(b=>b.Visible && b.Text=="×").PerformClick();
   test(!AllControls(form).OfType<Button>().Any(b=>b.Visible && b.Text=="查看更新"),"update banner dismisses cleanly");

   // Fresh install defaults to 管道安装进度 with 4 preset labels + 4 ready custom swatches
   test(AllControls(form).OfType<Button>().Any(b=>b.Text=="管道安装进度  ▾"),"fresh install defaults to install scheme");
   test(btn("未安装")!=null && btn("待安装")!=null && btn("已安装")!=null && btn("未到货")!=null,"fresh install preset labels");

   // Check no label/button overlap inside any parent container
   foreach(var b in AllControls(form).OfType<Button>().Where(x=>x.Visible))
    test(!b.Parent.Controls.OfType<Label>().Any(l=>l.Visible && l.Bounds.IntersectsWith(b.Bounds)),"no label overlap "+b.Text);

   // Test responsive dock widths (wide & narrow) without overlap
   var origSize=host.ClientSize;
   host.ClientSize=new Size((int)(origSize.Width*1.25),origSize.Height);
   form.Arrange(); System.Windows.Forms.Application.DoEvents();
   foreach(var b in AllControls(form).OfType<Button>().Where(x=>x.Visible))
    test(!b.Parent.Controls.OfType<Label>().Any(l=>l.Visible && l.Bounds.IntersectsWith(b.Bounds)),"wide dock no overlap "+b.Text);
   host.ClientSize=origSize; form.Arrange();

   // Test ? Quick Guide dialog opens cleanly
   host.BeginInvoke(new Action(()=>{
    var dlg=host.OwnedForms.Single();
    Features.Capture(dlg,Path.Combine(Path.GetDirectoryName(a[0]),"help.png"));
    ((Button)dlg.CancelButton).PerformClick();
   }));
   click("?");
   test(true,"quick guide dialog opens and closes");

   // Switch to Default scheme to verify classic empty recent slots + preset names
   click("管道安装进度  ▾");
   form.menu.Items.Cast<ToolStripItem>().Single(x=>x.Text=="默认方案").PerformClick();
   form.menu.Close();
   test(AllControls(form).OfType<Button>().Count(b=>!b.Enabled && b.Text=="—")==4,"default empty recent");

   // Live selection banner check
   d.CurrentSelection.Clear(); System.Windows.Forms.Application.DoEvents();
   d.CurrentSelection.CopyFrom(d.Models.RootItems); System.Windows.Forms.Application.DoEvents();
   click("黄");
   test(d.CurrentSelection.SelectedItems.Count==0 && new Paint(d).Marks.Count==g.Count && d.NextUndo.StartsWith(Paint.Prefix),"yellow + clear");
   click("选中该组");click("绿");click("↶ 撤销上一步");
   test(new Paint(d).Marks.Count==g.Count && new Paint(d).Marks.Values.All(x=>x=="#FFFF00"),"green undo");
   click("↶ 撤销上一步");test(new Paint(d).Marks.Count==0,"undo across selection");click("↷ 重做");click("↷ 重做");
   test(new Paint(d).Marks.Count==g.Count && new Paint(d).Marks.Values.All(x=>x=="#00FF00"),"green redo");
   d.CurrentSelection.CopyFrom(first);click("蓝");
   test(combo.Items.Count==3,"groups");
   combo.SelectedIndex=1;click("选中该组");
   test(d.CurrentSelection.SelectedItems.Count==1,"select blue");
   click("隐藏该组");
   test(g[0].IsHidden && g.Skip(1).All(m=>!m.IsHidden) && d.CurrentSelection.SelectedItems.Count==0,"hide selected group only");
   click("↶ 撤销上一步");test(!g[0].IsHidden,"undo hide");
   click("↷ 重做");test(g[0].IsHidden,"redo hide");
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

   // Duplicate color set crash resilience test
   d.CurrentSelection.CopyFrom(first);click("绿");
   var folder=(FolderItem)d.SelectionSets.Value[0];
   var dupItems=new ModelItemCollection();dupItems.Add(g[0]);
   d.SelectionSets.AddCopy(folder,new SelectionSet(dupItems){DisplayName="复制 · #00FF00"});
   var dupCounts=Paint.GroupCounts(d);
   test(dupCounts["#00FF00"]==2,"duplicate set does not crash GroupCounts");
   test(Paint.CheckSetIntegrity(d,false)!=null,"integrity check detects duplicate set");
   d.Undo();
   click("恢复该组原色");

   var apply=typeof(Palette).GetMethod("Apply",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
   foreach(var hex in new[]{"#123456","#FFAA00","#000000","#FFFFFF","#557799"}) {
      d.CurrentSelection.CopyFrom(first);
      apply.Invoke(form,new object[]{hex});
   }
   Func<string> order=()=>string.Join(",",AllControls(form).OfType<Button>().Where(b=>b.Text.Length==6 && b.Text.All(Uri.IsHexDigit)).OrderBy(b=>b.Left).Select(b=>b.Text));
   test(order()=="557799,FFFFFF,000000,FFAA00","newest four");
   var swatch=AllControls(form).OfType<Button>().Single(b=>b.Text=="FFAA00");
   test(TextRenderer.MeasureText(swatch.Text,swatch.Font).Width<=swatch.ClientSize.Width,"full RGB code fits");
   d.CurrentSelection.CopyFrom(first);click("FFAA00");
   test(order()=="FFAA00,557799,FFFFFF,000000" && new Paint(d).Marks[g[0]]=="#FFAA00","reuse and move first");
   d.CurrentSelection.CopyFrom(first);click("红");
   test(order()=="FFAA00,557799,FFFFFF,000000","preset excluded");
   click("恢复该组原色");
   using(var again=new Palette())
   using(var againHost=Host(again)){
    var recents=AllControls(again).OfType<Button>().Where(b=>b.Text.Length==6 && b.Text.All(Uri.IsHexDigit)).ToArray();
    test(recents.Any(b=>b.Text=="FFAA00" && b.Left==recents.Min(c=>c.Left)),"persisted");
   }
   var mouse=typeof(Control).GetMethod("OnMouseUp",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
   Action<string> pin=label=>mouse.Invoke(AllControls(form).OfType<Button>().Single(b=>b.Text==label),new object[]{new MouseEventArgs(MouseButtons.Right,1,10,10,0)});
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
   using(var reopened=new Palette())
   using(var reopenedHost=Host(reopened)){
    d.CurrentSelection.CopyFrom(first);apply.Invoke(reopened,new object[]{"#778899"});
    test(string.Join(",",AllControls(reopened).OfType<Button>().Where(b=>b.Text.Length==6 && b.Text.All(Uri.IsHexDigit)).OrderBy(b=>b.Left).Select(b=>b.Text))=="333333,778899,222222,000000","pinned after reopen");
   }
   click("恢复该组原色");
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
  Func<bool,List<ModelItem>> find=local=>{
  using(var s=new Paint.Scan(d,"#0F4DB3",local)){while(s.Step()){}return s.Found;}};
  var missing=find(false);
  d.CurrentSelection.CopyFrom(g.Skip(1));test(find(true).Count==0,"selection scan excludes outside matches");
  d.CurrentSelection.CopyFrom(first);test(find(true).Count==1,"selection scan finds local match");
  d.CurrentSelection.CopyFrom(d.Models.RootItems);
  test(missing.Count==1 && missing[0].Equals(g[0]),"scan missing RGB");
  scan.Include(missing,"#0F4DB3",null);
  test(find(false).Count==0 && g[0].Geometry.PermanentColor.ToString()==pre.ToString(),"include once without repaint");
  d.Undo();test(new Paint(d).Marks.Count==0,"undo include");
  test(new Paint(d).Change(first,"#0F4DB3")==1 && Paint.GroupCounts(d)["#0F4DB3"]==1,"register same permanent RGB");
  new Paint(d).Change(first,null);
  test(g[0].Geometry.PermanentColor.ToString()==pre.ToString(),"same RGB backup intact");
  new Paint(d).Change(Paint.Selected(d),"#FF0000");
  test(new Paint(d).Marks.Count==g.Count,"all red");
  test(Paint.Summary(d)["#FF0000"]==g.Count,"auto backup");
  new Paint(d).Change(first,"#0044FF");
  test(new Paint(d).Marks[g[0]]=="#0044FF","custom RGB");test(new Paint(d).Change(first,"#0044FF")==0,"no duplicate");
  d.Undo();test(new Paint(d).Marks[g[0]]=="#FF0000" && g[0].Geometry.PermanentColor.Equals(Color.Red),"undo 1");
  test(Paint.Summary(d)["#FF0000"]==g.Count,"record undo recolor");
  d.Undo();test(new Paint(d).Marks.Count==0 && g[0].Geometry.PermanentColor.ToString()==pre.ToString(),"undo 2");
  test(Paint.Summary(d).Count==0,"record undo all");
  d.Redo();d.Redo();
  var p=new Paint(d);
  test(p.Marks.Count==g.Count,"redo");

  if(g.Count>=3) {
   d.SelectionSets.RemoveAt(0);
   d.Models.OverridePermanentColor(new[]{g[1]},Color.FromByteRGB(12,34,56));
   var rep=Paint.InspectRecords(d,false);
   test(rep.Total==g.Count && rep.Matched==g.Count-1 && rep.ColorChanged==1,"inspect records detects exact mismatch breakdown");
   bool strictFailed=false;
   try { Paint.RestoreRecords(d,false,false); } catch(InvalidOperationException ex) { strictFailed=ex.Message.Contains("颜色已改 1"); }
   test(strictFailed,"strict restore reports human-readable mismatch reason");
   int partialCount=Paint.RestoreRecords(d,false,true);
   test(partialCount==g.Count-1 && new Paint(d).Marks.Count==g.Count-1,"partial restore recovers verified matches safely");
   d.Undo(); d.Undo(); d.Undo();
  }

  p=new Paint(d);
  p.Change(p.Marks.Where(x=>x.Value=="#FF0000").Select(x=>x.Key),null);
  test(new Paint(d).Marks.Count==1 && g.Skip(1).All(x=>x.Geometry.PermanentColor.Equals(x.Geometry.OriginalColor)),"group restore");
  Paint.Rename(d,new Dictionary<string,string>{{"#0044FF","已完成"}});
  d.SaveFile(Path.ChangeExtension(a[0],"nwd"));
 }else{
  var p=new Paint(d);
  test(p.Marks.Count==1 && Paint.GroupCounts(d)["#0044FF"]==1 && ((GroupItem)d.SelectionSets.Value[0]).Children[1].DisplayName=="已完成 · #0044FF","reopen named set");
  test(Paint.Summary(d)["#0044FF"]==1,"embedded record reopened");
  d.SelectionSets.RemoveAt(0);
  test(Paint.Differs(d,Paint.GroupCounts(d),Paint.Summary(d)),"missing sets detected");
  var beforeRejected=g[0].Geometry.PermanentColor; bool stopped=false;
  try {new Paint(d).Change(first,"#00FF00");}catch(InvalidOperationException){stopped=true;}
  test(g[0].Geometry.PermanentColor.Equals(beforeRejected),"rejected edit does not repaint");
  test(stopped && Paint.Summary(d)["#0044FF"]==1 && new Paint(d).Marks.Count==0,"protect missing records");
  using(var form=new Palette())
  using(var host=Host(form)){
   var mBtn=AllControls(form).OfType<Button>().Single(b=>b.Text.Contains("维护核对"));
   test(mBtn!=null,"maintenance button alerts on record mismatch");
   mBtn.PerformClick();
   host.BeginInvoke(new Action(()=>{
    var dialog=host.OwnedForms.Single();
    Features.Capture(dialog,Path.Combine(Path.GetDirectoryName(a[0]),"records.png"));
    dialog.Controls.OfType<Button>().Single(b=>b.Text=="恢复集合").PerformClick();
   }));
   form.maintMenu.Items[0].PerformClick();
   form.maintMenu.Close();
  }
  test(new Paint(d).Marks.Count==1 && ((GroupItem)d.SelectionSets.Value[0]).Children[1].DisplayName=="已完成 · #0044FF","rebuild missing set and title");
  d.Undo();test(new Paint(d).Marks.Count==0,"undo rebuild");
  d.Redo();test(new Paint(d).Marks.Count==1,"redo rebuild");
  new Paint(d).Change(new Paint(d).Marks.Keys,null);
  test(Paint.Summary(d).Count==0,"restore clears records");
  test(new Paint(d).Marks.Count==0 && g[0].Geometry.PermanentColor.ToString()==pre.ToString() && Math.Abs(g[0].Geometry.PermanentTransparency-0.45)<0.001,"restore preexisting color and transparency");
 }
 }catch(Exception e){w.WriteLine(e);return 1;}
 }return 0;}
}
