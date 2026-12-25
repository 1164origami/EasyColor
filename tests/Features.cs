using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using RobinColor;
using Doc=Autodesk.Navisworks.Api.Document;

internal static class Features {
    static void Capture(Form form,string file) {
        using(var bmp=new Bitmap(form.Width,form.Height)) {
            form.DrawToBitmap(bmp,new Rectangle(Point.Empty,form.Size));
            bmp.Save(file,System.Drawing.Imaging.ImageFormat.Png);
        }
    }
    internal static void Run(Doc d,string log,Action<bool,string> test) {
        string dir=Path.GetDirectoryName(log);
        string path=Path.Combine(dir,"legacy.txt");
        File.WriteAllLines(path,new[]{"*#8057CE","#FF9518","invalid","#00B3AB","*#4E5775"});
        var model=new Schemes(path);
        test(model.Colors.Length==4 && model.Pinned[0] && model.Pinned[3],"v1.0 history and pins imported");
        test(!model.CopyAs(" ") && !model.CopyAs("default"),"reject empty or duplicate scheme");
        var items=d.Models.RootItems.SelectMany(x=>x.DescendantsAndSelf).Where(x=>x.HasGeometry).ToArray();
        using(var f=new Palette(path)) {
            f.Show();
            Func<string,Button> button=text=>f.Controls.OfType<Button>().Single(b=>b.Text==text);
            Action<string> click=text=>button(text).PerformClick();
            var combo=f.Controls.OfType<ComboBox>().Single();
            click("默认方案  ▾");
            f.BeginInvoke(new Action(()=>{
                var dialog=f.OwnedForms.Single();
                dialog.Controls.OfType<TextBox>().Single().Text="安装进度";
                ((Button)dialog.AcceptButton).PerformClick();
            }));
            f.menu.Items[f.menu.Items.Count-1].PerformClick();
            f.menu.Close();
            test(button("安装进度  ▾")!=null,"save scheme via dialog");
            f.BeginInvoke(new Action(()=>{
                var dialog=f.OwnedForms.Single();
                var panel=dialog.Controls.OfType<Panel>().Single();
                foreach(var b in panel.Controls.OfType<TextBox>()) {
                    if((string)b.Tag=="#FF0000") b.Text="待整改";
                    if((string)b.Tag=="#00FF00") b.Text="已完成";
                    if((string)b.Tag=="#8057CE") b.Text="缺料";
                }
                Capture(dialog,Path.Combine(dir,"names.png"));
                ((Button)dialog.AcceptButton).PerformClick();
            }));
            click("命名");
            test(button("待整改")!=null && button("缺料")!=null,"custom and preset labels");
            d.CurrentSelection.CopyFrom(items.Take(2));click("待整改");
            d.CurrentSelection.CopyFrom(items.Skip(2).Take(3));click("已完成");
            d.CurrentSelection.CopyFrom(items.Skip(5));click("缺料");
            Func<string> green=()=>((Autodesk.Navisworks.Api.GroupItem)d.SelectionSets.Value[0]).Children.Single(s=>s.DisplayName.EndsWith("#00FF00")).DisplayName;
            test(green()=="已完成 · #00FF00","new sets use scheme labels");
            f.BeginInvoke(new Action(()=>{
                var dialog=f.OwnedForms.Single();
                dialog.Controls.OfType<Panel>().Single().Controls.OfType<TextBox>().Single(b=>(string)b.Tag=="#00FF00").Text="已完成安装";
                ((Button)dialog.AcceptButton).PerformClick();
            }));
            click("命名");
            test(green()=="已完成安装 · #00FF00" && RobinColor.Paint.GroupCounts(d)["#00FF00"]==3,"rename existing set via dialog");
            d.Undo();test(green()=="已完成 · #00FF00","undo rename");
            d.Redo();test(green()=="已完成安装 · #00FF00","redo rename");
            RobinColor.Paint.Rename(d,new System.Collections.Generic.Dictionary<string,string>{{"#FF0000","测试"},{"#00FF00",""}});
            test(green()=="#00FF00" && RobinColor.Paint.Members(d,"#FF0000").Count==2,"batch rename and reset");
            f.BeginInvoke(new Action(()=>{
                var dialog=f.OwnedForms.Single();
                dialog.Controls.OfType<CheckBox>().Single().Checked=true;
                ((Button)dialog.AcceptButton).PerformClick();
            }));
            click("命名");
            test(green()=="已完成安装 · #00FF00","apply saved labels to existing sets");
            click("图例");
            var legend=f.OwnedForms.Single();
            Func<string,bool> shows=label=>legend.Controls.OfType<Label>().Any(l=>l.Text.Contains(label));
            test(shows("缺料") && shows("已完成") && shows("待整改") && shows("3"),"live legend labels and counts");
            Capture(f,Path.Combine(dir,"panel.png"));
            Capture(legend,Path.Combine(dir,"legend.png"));
            combo.SelectedIndex=1;
            string undo=d.NextUndo;
            click("EN");
            test(legend.Text.StartsWith("Legend") && combo.Text.Contains("已完成") && button("Yellow")!=null,"English keeps custom names and selection");
            var saved=new Schemes(path);
            test(saved.English && saved.Index==1 && saved.Labels["#8057CE"]=="缺料","reopen preferences");
            click("安装进度  ▾");
            f.menu.Items[0].PerformClick();
            f.menu.Close();
            test(button("Red")!=null && !shows("缺料") && shows("Red") && combo.SelectedIndex==1,"scheme isolation");
            test(d.NextUndo==undo && new Paint(d).Marks.Count==items.Length,"scheme switch leaves model and undo untouched");
            Capture(f,Path.Combine(dir,"english.png"));
            click("Restore group");
            test(!shows("Green") && new Paint(d).Marks.Count==items.Length-3,"legend after group restore");
            click("Undo");
            test(shows("Green"),"legend after undo");
            d.Redo();Application.DoEvents();
            test(!shows("Green"),"host redo refreshes legend");
            d.Undo();Application.DoEvents();
            test(shows("Green"),"host undo refreshes legend");
            click("Default  ▾");
            f.menu.Items[1].PerformClick();
            f.menu.Close();
            test(shows("待整改") && button("缺料")!=null,"switch back to named colors");
            click("中文");
            combo.SelectedIndex=0;click("恢复该组原色");
            test(shows("暂无") && new Paint(d).Marks.Count==0,"empty legend");
            f.Close();
        }
    }
}
