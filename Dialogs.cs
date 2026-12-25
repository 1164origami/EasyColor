using System;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;

namespace RobinColor {
internal partial class Palette {
    Form legend;
    internal readonly ContextMenuStrip menu=new ContextMenuStrip();
    string SchemeTitle { get {return prefs.Index==0?T("默认方案","Default"):prefs.Names[prefs.Index];} }
    void SchemeMenu() {
        while(menu.Items.Count>0) menu.Items[0].Dispose();
        var names=prefs.Names;
        for(int i=0;i<names.Length;i++) {
            int slot=i;
            string title=i==0?T("默认方案","Default"):names[i];
            var item=new ToolStripMenuItem(title.Replace("&","&&")){Checked=i==prefs.Index};
            item.Click+=delegate{Run(()=>SwitchScheme(slot),false);};
            menu.Items.Add(item);
        }
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(T("另存为新方案…","Save as new scheme…"),null,delegate{Run(SaveAs,false);});

        menu.Show(schemeButton,0,schemeButton.Height);
    }
    void SwitchScheme(int slot) {
        prefs.Switch(slot);
        picker.Color=prefs.Colors.Length>0?ColorTranslator.FromHtml(prefs.Colors[0]):Color.Orange;
        status.Text=T("已切换方案 · ","Scheme · ")+SchemeTitle;
        SaveSettings();
        RefreshGroups();
    }
    Form Dialog(string title,int height) {
        var dialog=new Form{Text=title,AutoScaleMode=AutoScaleMode.None,ClientSize=new Size(330,height),
            Font=Font,FormBorderStyle=FormBorderStyle.FixedToolWindow,ShowInTaskbar=false,StartPosition=FormStartPosition.CenterParent};
        var ok=new Button{Text=T("保存","Save"),DialogResult=DialogResult.OK};
        var cancel=new Button{Text=T("取消","Cancel"),DialogResult=DialogResult.Cancel};
        ok.SetBounds(142,height-42,82,30);
        cancel.SetBounds(232,height-42,82,30);
        dialog.Controls.AddRange(new Control[]{ok,cancel});
        dialog.AcceptButton=ok;
        dialog.CancelButton=cancel;
        return dialog;
    }
    void SaveAs() {
        using(var d=Dialog(T("另存为新方案","Save as new scheme"),124)) {
            d.Controls.Add(new Label{Text=T("方案名称（自动保存后续修改）","Name (future changes save automatically)"),Left=14,Top=12,Width=306});
            var input=new TextBox{Left=16,Top=41,Width=298,MaxLength=28,TabIndex=0};
            d.Controls.Add(input);
            d.Scale(new SizeF(scale,scale));
            d.Shown+=delegate{input.Focus();};
            while(d.ShowDialog(this)==DialogResult.OK) {
                if(input.Text.Trim()!="默认方案" && prefs.CopyAs(input.Text)) {
                    status.Text=T("已保存方案 · ","Saved · ")+SchemeTitle;
                    SaveSettings();
                    RefreshGroups();
                    return;
                }
                MessageBox.Show(this,T("请填写未使用的方案名称。","Enter a new, unique scheme name."),Text);
            }
        }
    }
    static Label Chip(string hex,int x,int y) {
        return new Label{BackColor=ColorTranslator.FromHtml(hex),BorderStyle=BorderStyle.FixedSingle,
            Left=x,Top=y,Width=20,Height=20};
    }
    void EditNames() {
        EnsureGroups();
        var colors=Presets.Concat(prefs.Colors).Concat(keys).Concat(prefs.Labels.Keys).Distinct().ToArray();
        int height=Math.Min(colors.Length,9)*34+120;
        using(var d=Dialog(T("颜色命名","Color names")+" · "+SchemeTitle,height)) {
            d.Controls.Add(new Label{Text=T("改名同步到当前模型集合，留空重置","Edits rename sets in this model. Blank resets"),Left=14,Top=10,Width=302});
            var panel=new Panel{Left=12,Top=34,Width=308,Height=height-114,AutoScroll=true};
            d.Controls.Add(panel);
            var sync=new CheckBox{Text=T("同时用本方案覆盖所有色组名称","Apply all scheme names to model sets"),
                Left=14,Top=height-76,Width=304,Height=28};
            d.Controls.Add(sync);
            int y=2;
            foreach(string hex in colors) {
                string value;
                prefs.Labels.TryGetValue(hex,out value);
                panel.Controls.Add(Chip(hex,4,y+2));
                panel.Controls.Add(new Label{Text=hex,Left=32,Top=y+3,Width=76});
                panel.Controls.Add(new TextBox{Left=110,Top=y,Width=172,MaxLength=20,Tag=hex,Text=value});
                y+=34;
            }
            d.Scale(new SizeF(scale,scale));
            if(d.ShowDialog(this)!=DialogResult.OK) return;
            var edits=panel.Controls.OfType<TextBox>().Where(b=>sync.Checked || b.Modified ||
                b.Text.Trim()!=(prefs.Labels.ContainsKey((string)b.Tag)?prefs.Labels[(string)b.Tag]:""))
                .ToDictionary(b=>(string)b.Tag,b=>b.Text.Trim());
            RobinColor.Paint.Rename(Autodesk.Navisworks.Api.Application.ActiveDocument,edits);
            prefs.Labels.Clear();
            foreach(var box in panel.Controls.OfType<TextBox>()) {
                string label=box.Text.Trim();
                if(label.Length>0) prefs.Labels.Add((string)box.Tag,label);
            }
            status.Text=T("颜色名称已更新。","Color names updated.");
            SaveSettings();
            RefreshGroups();
        }
    }
    void OpenLegend() {
        if(legend!=null && !legend.IsDisposed){legend.Activate();return;}
        legend=new Form{Font=Font,AutoScaleMode=AutoScaleMode.None,FormBorderStyle=FormBorderStyle.FixedToolWindow,
            StartPosition=FormStartPosition.Manual,ShowInTaskbar=false,BackColor=Color.White,AutoScroll=true};
        RefreshGroups();
        var area=Screen.FromControl(this).WorkingArea;
        int x=Right+legend.Width+8<=area.Right?Right+8:Left-legend.Width-8;
        legend.Location=new Point(Math.Max(area.Left,x),Math.Max(area.Top,Math.Min(Top,area.Bottom-legend.Height)));
        legend.Activated+=delegate{Run(EnsureGroups,false);};
        legend.Show(this);
    }
    void DrawLegend(int[] counts) {
        legend.SuspendLayout();
        legend.Text=T("图例","Legend")+" · "+SchemeTitle;
        while(legend.Controls.Count>0) legend.Controls[0].Dispose();
        legend.AutoScrollPosition=Point.Empty;
        int width=308;
        int row=32;
        int height=34+row*Math.Min(10,Math.Max(1,keys.Length));
        legend.ClientSize=new Size((int)(width*scale),(int)(height*scale));
        legend.Controls.Add(new Label{Left=12,Top=8,Width=160,ForeColor=Color.DimGray,Text=T("颜色与名称","Color and name")});
        legend.Controls.Add(new Label{Left=172,Top=8,Width=112,ForeColor=Color.DimGray,TextAlign=ContentAlignment.TopRight,Text=T("几何体数量","Geometry count")});
        if(keys.Length==0) legend.Controls.Add(new Label{Left=12,Top=34,Width=270,Text=T("暂无已着色对象","No colored items")});
        for(int i=0;i<keys.Length;i++) {
            string hex=keys[i],name=LabelFor(hex);
            int y=32+row*i;
            legend.Controls.Add(Chip(hex,12,y));
            legend.Controls.Add(new Label{Left=40,Top=y,Width=186,Height=23,AutoEllipsis=true,UseMnemonic=false,
                Text=name==hex.Substring(1)?hex:name+"  "+hex});
            legend.Controls.Add(new Label{Left=228,Top=y,Width=56,Height=22,TextAlign=ContentAlignment.TopRight,Text=counts[i].ToString()});
        }
        foreach(Control c in legend.Controls) c.Scale(new SizeF(scale,scale));
        legend.ResumeLayout(true);
    }
}
}
