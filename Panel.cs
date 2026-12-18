using System;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using Autodesk.Navisworks.Api.Plugins;
using App=Autodesk.Navisworks.Api.Application;

[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]
[assembly: System.Reflection.AssemblyTitle("EasyColor")]
[assembly: System.Reflection.AssemblyProduct("EasyColor")]
[assembly: System.Reflection.AssemblyCompany("Robin")]
[assembly: System.Reflection.AssemblyDescription("Navisworks 快速着色插件 · 作者 Robin")]

namespace RobinColor {
[Plugin("RobinColor","RBN1",DisplayName="EasyColor",ToolTip="快速着色、按颜色选中或恢复原色 · 作者 Robin")]
[AddInPlugin(AddInLocation.AddIn)]
public class Entry:AddInPlugin {
    static Palette window;
    public override int Execute(params string[] args) {
        if(window==null || window.IsDisposed) {
            window=new Palette();
            window.Show(App.Gui.MainWindow);
        } else window.Activate();
        return 0;
    }
}
internal class Palette:Form {
    readonly ComboBox groups=new ComboBox();
    readonly Label status=new Label();
    readonly ColorDialog picker=new ColorDialog{FullOpen=true,AnyColor=true,Color=Color.Orange};
    readonly CheckBox clear=new CheckBox();
    string[] keys=new string[0];
    void TextAt(string text,int y) {
        Controls.Add(new Label{Text=text,Left=16,Top=y,Width=304,Height=23,ForeColor=Color.FromArgb(46,63,82)});
    }
    Button Btn(string title,int x,int y,int width,Action action) {
        var b=new Button{Text=title,Left=x,Top=y,Width=width,Height=35,FlatStyle=FlatStyle.Flat,BackColor=Color.White,Cursor=Cursors.Hand};
        b.FlatAppearance.BorderColor=Color.FromArgb(202,210,220);
        b.Click+=delegate{Run(action);};
        Controls.Add(b);
        return b;
    }
    void Swatch(int i,string title,string hex,Color face) {
        var b=Btn(title,16+78*i,41,70,()=>Apply(hex));
        b.BackColor=face;
        b.ForeColor=i==1?Color.Black:Color.White;
        b.FlatAppearance.BorderSize=0;
    }
    readonly Button[] recent=new Button[4];
    readonly bool[] pinned=new bool[4];
    readonly ToolTip tips=new ToolTip();
    readonly string historyPath=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"RobinColor","recent.txt");
    string[] colors=new string[0];
    static bool Custom(string hex) {
        return hex!=null && hex!="#FF0000" && hex!="#FFFF00" && hex!="#00FF00" && hex!="#0000FF";
    }
    void ShowRecent() {
        for(int i=0;i<recent.Length;i++) {
            var b=recent[i];
            b.Enabled=i<colors.Length;
            if(!b.Enabled) continue;
            var c=ColorTranslator.FromHtml(colors[i]);
            b.BackColor=c;
            b.ForeColor=(299*c.R+587*c.G+114*c.B)>135000?Color.Black:Color.White;
            b.Text=colors[i].Substring(1);
            tips.SetToolTip(b,string.Format("RGB  {0}, {1}, {2}    {3}  ·  {4}",c.R,c.G,c.B,colors[i],
                pinned[i]?"已固定，右键取消固定":"右键固定"));
            b.Invalidate();
        }
    }
    void Remember(string hex) {
        picker.Color=ColorTranslator.FromHtml(hex);
        int pos=Array.IndexOf(colors,hex);
        if(pos>=0 && pinned[pos]) return;
        var queue=new[]{hex}.Concat(colors.Where((c,i)=>!pinned[i])).Distinct().ToArray();
        int next=0;
        for(int i=0;i<recent.Length && next<queue.Length;i++) {
            if(pinned[i]) continue;
            if(i==colors.Length) Array.Resize(ref colors,i+1);
            colors[i]=queue[next++];
        }
        SaveRecent();
    }
    void SaveRecent() {
        ShowRecent();
        try {
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(historyPath));
            System.IO.File.WriteAllLines(historyPath,colors.Select((c,i)=>pinned[i]?"*"+c:c).ToArray());
        } catch(Exception e) {
            status.Text="颜色和固定状态未能保存到本机。"+e.Message;
        }
    }
    internal Palette() {
        Text="EasyColor  ·  by Robin";
        Font=new Font("Microsoft YaHei UI",9F);
        BackColor=Color.FromArgb(245,247,250);
        FormBorderStyle=FormBorderStyle.FixedToolWindow;
        StartPosition=FormStartPosition.CenterParent;

        AutoScaleMode=AutoScaleMode.None;
        ClientSize=new Size(336,454);
        TextAt("当前选择",14);
        Swatch(0,"红","#FF0000",Color.FromArgb(207,54,59));
        Swatch(1,"黄","#FFFF00",Color.FromArgb(255,211,53));
        Swatch(2,"绿","#00FF00",Color.FromArgb(20,137,83));
        Swatch(3,"蓝","#0000FF",Color.FromArgb(37,99,208));
        TextAt("自定义色  ·  右键固定或取消固定",84);
        for(int i=0;i<recent.Length;i++) {
            int slot=i;
            recent[i]=Btn("—",16+78*i,109,70,()=>Apply(colors[slot]));
            recent[i].MouseUp+=(sender,e)=>{
                var b=recent[slot];
                if(e.Button!=MouseButtons.Right || !b.Enabled || !b.ClientRectangle.Contains(e.Location)) return;
                pinned[slot]=!pinned[slot];
                status.Text=colors[slot]+(pinned[slot]?" 已固定在当前位置。":" 已取消固定。");
                SaveRecent();
            };
            recent[i].Paint+=(sender,e)=>{
                if(!pinned[slot]) return;
                var b=recent[slot];
                int size=b.Height/3;
                e.Graphics.FillPolygon(b.ForeColor==Color.Black?Brushes.Black:Brushes.White,
                    new[]{new Point(1,1),new Point(size,1),new Point(1,size)});
            };
        }
        try {
            if(System.IO.File.Exists(historyPath)) {
                foreach(var line in System.IO.File.ReadAllLines(historyPath)) {
                    bool fixedColor=line.StartsWith("*");
                    string hex=fixedColor?line.Substring(1):line;
                    if(!System.Text.RegularExpressions.Regex.IsMatch(hex,"^#[0-9A-F]{6}$") ||
                       !Custom(hex) || colors.Contains(hex)) continue;
                    pinned[colors.Length]=fixedColor;
                    colors=colors.Concat(new[]{hex}).ToArray();
                    if(colors.Length==recent.Length) break;
                }
            }
        } catch(System.IO.IOException) {}
          catch(UnauthorizedAccessException) {}
        ShowRecent();
        if(colors.Length>0) picker.Color=recent[0].BackColor;
        Btn("自定义 RGB…",16,152,148,()=>{
            if(picker.ShowDialog(this)==DialogResult.OK)
                Apply("#"+(picker.Color.ToArgb()&0xffffff).ToString("X6"));
        });
        Btn("恢复所选原色",172,152,148,()=>Apply(null));
        clear.SetBounds(16,193,304,25);
        clear.Text="操作后取消选中，显示实际颜色";
        clear.Checked=true;
        Controls.Add(clear);
        TextAt("本工具已着色的几何体",232);
        groups.DropDownStyle=ComboBoxStyle.DropDownList;
        groups.SetBounds(16,258,304,28);
        Controls.Add(groups);
        groups.DropDown+=delegate{Run(RefreshGroups);};
        Btn("选中该组",16,293,148,()=>Group(false));
        Btn("恢复该组原色",172,293,148,()=>Group(true));
        Btn("撤销上一步",16,346,148,()=>History(false));
        Btn("重做",172,346,148,()=>History(true));
        status.SetBounds(16,393,304,55);
        status.ForeColor=Color.FromArgb(65,85,112);
        status.Text="先在模型或选择树中选中管线、阀门等对象。";
        Controls.Add(status);
        using(var screen=CreateGraphics()) {
            float scale=screen.DpiX/96f;
            if(scale!=1f) Scale(new SizeF(scale,scale));
        }
        Activated+=delegate{Run(RefreshGroups);};
    }
    protected override void Dispose(bool disposing) {
        if(disposing) {picker.Dispose();tips.Dispose();}
        base.Dispose(disposing);
    }
    void Run(Action action) {
        try {
            if(App.ActiveDocument==null || App.ActiveDocument.Models.Count==0) {
                status.Text="请先打开模型。";return;
            }
            action();
        } catch(Exception ex){MessageBox.Show(this,ex.Message,Text);}
    }
    string Filter { get { return groups.SelectedIndex>0 ? keys[groups.SelectedIndex-1] : null; } }
    void RefreshGroups() {
        var keep=Filter;
        bool waiting=groups.Items.Count>0 && groups.SelectedIndex<0;
        var p=new Paint(App.ActiveDocument);
        var rows=p.Marks.Values.GroupBy(k=>k).OrderBy(g=>g.Key).ToArray();
        groups.Items.Clear();
        keys=rows.Select(g=>g.Key).ToArray();
        groups.Items.Add("全部已着色  ·  "+p.Marks.Count);
        foreach(var g in rows) {
            string name=g.Key=="#FF0000"?"红":g.Key=="#FFFF00"?"黄":g.Key=="#00FF00"?"绿":g.Key=="#0000FF"?"蓝":"自定义";
            groups.Items.Add(name+"   "+g.Key+"  ·  "+g.Count());
        }
        int match=Array.IndexOf(keys,keep);
        groups.SelectedIndex=waiting || (keep!=null && match<0) ? -1 : match+1;
        groups.Enabled=rows.Length>0;
        if(keep!=null && match<0 && groups.Enabled) status.Text+="  请重新选择颜色组。";
    }
    void Finish(int count,string hex) {

        status.Text=count==0?"没有需要修改的几何体。":(hex??"已恢复原色")+"  ·  "+count+" 个几何体";
        RefreshGroups();
    }
    void Apply(string hex) {
        var d=App.ActiveDocument;
        var items=RobinColor.Paint.Selected(d);
        if(items.Count==0){status.Text="请先选择含几何体的对象。";return;}
        int count=new Paint(d).Change(items,hex,clear.Checked);
        Finish(count,hex);
        if(count>0 && Custom(hex)) Remember(hex);
    }
    void Group(bool restore) {
        var d=App.ActiveDocument;
        if(groups.SelectedIndex<0) {status.Text="请先选择颜色组或全部已着色。";return;}
        var p=new Paint(d);
        string key=Filter;
        var list=p.Marks.Where(k=>key==null||k.Value==key).Select(k=>k.Key).ToList();
        if(list.Count==0){status.Text="该组没有已着色的几何体。";RefreshGroups();return;}
        if(restore) Finish(p.Change(list,null,clear.Checked),null);
        else {using(var t=d.BeginTransaction("EasyColor 选中颜色组")){d.CurrentSelection.CopyFrom(list);t.Commit();}status.Text="已选中 "+list.Count+" 个几何体。";}
    }
    void History(bool redo) {
        var d=App.ActiveDocument;
        int skipped=0;
        string name;
        while(true) {
            name=redo?d.NextRedo:d.NextUndo;
            if(name!="选择" && name!="選取" && name!="选择项" && name!="Select" && name!="Selection" && name!="EasyColor 选中颜色组") break;
            if(redo)d.Redo();else d.Undo();
            skipped++;
        }
        if(name==null || !name.StartsWith(RobinColor.Paint.Prefix,StringComparison.Ordinal)) {
            while(skipped-->0) {if(redo)d.Undo();else d.Redo();}
            status.Text="没有可连续操作的着色记录。其他编辑请使用 Navisworks 的撤销或重做。";return;
        }
        if(redo)d.Redo();else d.Undo();
        status.Text=(redo?"已重做  ":"已撤销  ")+name;
        RefreshGroups();
    }
}
}
