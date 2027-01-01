using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using RobinColor;
using Doc=Autodesk.Navisworks.Api.Document;

internal static class Features {
    internal static void Capture(Control ctl,string file) {
        ctl.Refresh();
        Application.DoEvents();
        using(var bmp=new Bitmap(ctl.Width,ctl.Height)) {
            ctl.DrawToBitmap(bmp,new Rectangle(Point.Empty,ctl.Size));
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
        using(var f=new Palette(path))
        using(var host=Check.Host(f)) {
            Func<string,Button> button=text=>Check.AllControls(f).OfType<Button>().Single(b=>b.Visible && b.Text==text);
            Action<string> click=text=>button(text).PerformClick();
            var combo=Check.AllControls(f).OfType<ComboBox>().Single();
            click("默认方案  ▾");
            host.BeginInvoke(new Action(()=>{
                var dialog=host.OwnedForms.Single();
                dialog.Controls.OfType<TextBox>().Single().Text="安装进度";
                ((Button)dialog.AcceptButton).PerformClick();
            }));
            f.menu.Items[f.menu.Items.Count-1].PerformClick();
            f.menu.Close();
            test(button("安装进度  ▾")!=null,"save scheme via dialog");
            host.BeginInvoke(new Action(()=>{
                var dialog=host.OwnedForms.Single();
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
            host.BeginInvoke(new Action(()=>{
                var dialog=host.OwnedForms.Single();
                dialog.Controls.OfType<Panel>().Single().Controls.OfType<TextBox>().Single(b=>(string)b.Tag=="#00FF00").Text="已完成安装";
                ((Button)dialog.AcceptButton).PerformClick();
            }));
            click("命名");
            test(green()=="已完成安装 · #00FF00" && RobinColor.Paint.GroupCounts(d)["#00FF00"]==3,"rename existing set via dialog");
            d.Undo();test(green()=="已完成 · #00FF00","undo rename");
            d.Redo();test(green()=="已完成安装 · #00FF00","redo rename");
            RobinColor.Paint.Rename(d,new System.Collections.Generic.Dictionary<string,string>{{"#FF0000","测试"},{"#00FF00",""}});
            test(green()=="#00FF00" && RobinColor.Paint.Members(d,"#FF0000").Count==2,"batch rename and reset");
            host.BeginInvoke(new Action(()=>{
                var dialog=host.OwnedForms.Single();
                dialog.Controls.OfType<CheckBox>().Single().Checked=true;
                ((Button)dialog.AcceptButton).PerformClick();
            }));
            click("命名");
            test(green()=="已完成安装 · #00FF00","apply saved labels to existing sets");
            click("图例");
            var legend=f.LegendWindow;
            Func<string,bool> shows=label=>Check.AllControls(legend).OfType<Label>().Any(l=>l.Text.Contains(label));
            test(shows("缺料") && shows("已完成") && shows("待整改") && shows("3"),"live legend labels and counts");

            // Interactive legend click-to-select test
            d.CurrentSelection.Clear();
            var greenRow=legend.Controls.OfType<Panel>().Single(p=>(string)p.Tag=="#00FF00");
            typeof(Control).GetMethod("OnClick",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(greenRow,new object[]{EventArgs.Empty});
            test(d.CurrentSelection.SelectedItems.Count==3,"legend row click selects color group");

            combo.SelectedIndex=1;
            click("EN");
            test(legend.Text.StartsWith("Legend") && combo.Text.Contains("已完成") && button("Yellow")!=null,"English keeps custom names and selection");
            var saved=new Schemes(path);
            test(saved.English && saved.Names[saved.Index]=="安装进度" && saved.Labels["#8057CE"]=="缺料","reopen preferences");
            click("安装进度  ▾");
            f.menu.Items.Cast<ToolStripItem>().Single(x=>x.Text=="Default").PerformClick();
            f.menu.Close();
            test(button("Red")!=null && !shows("缺料") && shows("Red") && combo.SelectedIndex==1,"scheme isolation");
            test(green()=="#00FF00" && new Paint(d).Marks.Count==items.Length,"default resets preset set names only");
            Capture(host,Path.Combine(dir,"english.png"));
            click("Restore group");
            test(!shows("Green") && new Paint(d).Marks.Count==items.Length-3,"legend after group restore");
            click("↶ Undo");
            test(shows("Green"),"legend after undo");
            d.Redo();Application.DoEvents();
            test(!shows("Green"),"host redo refreshes legend");
            d.Undo();Application.DoEvents();
            test(shows("Green"),"host undo refreshes legend");
            click("Default  ▾");
            f.menu.Items.Cast<ToolStripItem>().Single(x=>x.Text=="安装进度").PerformClick();
            f.menu.Close();
            test(shows("待整改") && button("缺料")!=null,"switch back to named colors");
            click("中文");
            combo.SelectedIndex=1;click("隐藏该组");
            Action<string,int> choose=(title,n)=>{
                click(title+"  ▾");
                f.menu.Items[n].PerformClick();
                f.menu.Close();
            };
            choose("安装进度",0);
            test(button("管道安装进度  ▾")!=null && button("已安装")!=null && button("待安装")!=null && button("未安装")!=null && button("未到货")!=null,"first example installation mapping");
            test(green()=="已安装 · #00FF00" && shows("已安装") && combo.Text.Contains("已安装"),"switch updates model legend and filter");
            test(((Autodesk.Navisworks.Api.GroupItem)d.SelectionSets.Value[0]).Children.Any(s=>s.DisplayName=="缺料 · #8057CE"),"unmapped color keeps model name");
            choose("管道安装进度",1);
            test(green()=="已合格 · #00FF00" && button("待试压")!=null && button("试压中")!=null,"pressure test example");
            choose("管道试压进度",2);
            test(green()=="已闭环 · #00FF00" && shows("待整改"),"rectification example");
            test(RobinColor.Paint.Members(d,"#00FF00").All(m=>m.IsHidden) && new Paint(d).Marks.Count==items.Length,"switch preserves hidden members");
            d.Undo();test(green()=="已合格 · #00FF00","undo scheme rename");
            choose("现场问题整改",0);
            var reload=new Schemes(path);
            test(reload.Names.Length==5 && reload.Names[reload.Index]=="管道安装进度","examples persist without duplicates");
            click("显示该组");
            d.CurrentSelection.CopyFrom(items.Take(1));click("未到货");
            d.CurrentSelection.CopyFrom(items.Skip(5));click("待安装");
            d.CurrentSelection.CopyFrom(items.Take(2));
            Application.DoEvents();
            combo.SelectedIndex=2;
            test(((Autodesk.Navisworks.Api.GroupItem)d.SelectionSets.Value[0]).Children.Any(s=>s.DisplayName=="未到货 · #0000FF"),"new set uses example name");
            Capture(host,Path.Combine(dir,"panel.png"));
            Capture(legend,Path.Combine(dir,"legend.png"));

            // Dedicated topmost MiniStrip companion window alongside dockable Palette!
            click("小窗");
            var mini=f.MiniWindow;
            test(mini!=null && mini.Visible && mini.TopMost && !host.Visible && !legend.Visible,"mini strip opens topmost and hides host & legend");
            Func<string,Button> mBtn=text=>Check.AllControls(mini).OfType<Button>().Single(b=>b.Visible && b.Text==text);
            test(mBtn("恢复所选")!=null && mBtn("↶ 撤销")!=null && mBtn("展开 ⤢")!=null,"mini strip has restore, undo, expand");
            Capture(mini,Path.Combine(dir,"mini.png"));
            d.CurrentSelection.CopyFrom(items.Take(1));mBtn("已安装").PerformClick();
            test(new Paint(d).Marks[items[0]]=="#00FF00","mini preset apply");
            d.CurrentSelection.CopyFrom(items.Take(1));mBtn("8057CE").PerformClick();
            test(new Paint(d).Marks[items[0]]=="#8057CE","mini custom apply");
            mBtn("↶ 撤销").PerformClick();
            test(new Paint(d).Marks[items[0]]=="#00FF00","mini undo works");
            mBtn("展开 ⤢").PerformClick();
            test(f.MiniWindow==null && host.Visible && legend.Visible,"expand button restores host and legend");

            // Double click title & close button on MiniStrip also restore panel
            click("小窗");
            mini=f.MiniWindow;
            Action<Form,int,int> send=(wnd,msg,wp)=>{
                var m=Message.Create(wnd.Handle,msg,(IntPtr)wp,IntPtr.Zero);
                typeof(MiniStrip).GetMethod("WndProc",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(wnd,new object[]{m});
            };
            send(mini,0xA3,2);
            test(f.MiniWindow==null && host.Visible && legend.Visible,"mini double click restores host and legend");
            click("小窗");
            mini=f.MiniWindow;
            send(mini,0x112,0xf060);
            test(f.MiniWindow==null && host.Visible && !f.IsDisposed,"mini close restores host");

            Action<string,bool> remove=(name,confirm)=>{
                Check.AllControls(f).OfType<Button>().Single(b=>b.Text.EndsWith("  ▾")).PerformClick();
                host.BeginInvoke(new Action(()=>{
                    var dialog=host.OwnedForms.Single(x=>x.Text=="删除方案");
                    var select=dialog.Controls.OfType<ComboBox>().Single();
                    select.SelectedItem=name;
                    if(select.Text!=name) throw new Exception("missing scheme "+name);
                    dialog.Controls.OfType<Button>().Single(b=>b.Text==(confirm?"删除":"取消")).PerformClick();
                }));
                f.menu.Items.Cast<ToolStripItem>().Single(x=>x.Text=="删除方案…").PerformClick();
                f.menu.Close();
            };
            string before=green();
            remove("默认方案",false);
            test(new Schemes(path).Names.Length==5,"cancel delete");
            remove("默认方案",true);
            test(!new Schemes(path).Names.Contains("Default") && button("管道安装进度  ▾")!=null,"delete default preserves active");
            remove("安装进度",true);
            remove("管道安装进度",true);
            test(new Schemes(path).Names.SequenceEqual(new[]{"管道试压进度","现场问题整改"}) && button("管道试压进度  ▾")!=null,"delete personal and active example");
            remove("管道试压进度",true);
            remove("现场问题整改",true);
            var empty=new Schemes(path);
            test(empty.Names.Length==0 && empty.Index==-1 && button("未命名  ▾")!=null,"no schemes resurrected on reload");
            test(green()==before && new Paint(d).Marks.Count==items.Length,"deleting schemes leaves model intact");
            test(empty.CopyAs("重建"),"copy from empty");
            empty.Save();
            test(new Schemes(path).Names.SequenceEqual(new[]{"重建"}),"save after last deletion");
            combo.SelectedIndex=0;click("恢复该组原色");
            test(shows("暂无") && new Paint(d).Marks.Count==0,"empty legend");
        }
    }
}
