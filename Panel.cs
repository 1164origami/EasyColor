using System;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using Autodesk.Navisworks.Api.Plugins;
using App=Autodesk.Navisworks.Api.Application;

[assembly: System.Reflection.AssemblyVersion("1.3.0.0")]
[assembly: System.Reflection.AssemblyTitle("EasyColor")]
[assembly: System.Reflection.AssemblyProduct("EasyColor")]
[assembly: System.Reflection.AssemblyCompany("Robin")]
[assembly: System.Reflection.AssemblyDescription("Navisworks 快速着色插件 · 作者 Robin")]

namespace RobinColor {
[Plugin("RobinColor","RBN1",DisplayName="EasyColor",ToolTip="快速着色与恢复 / Color and restore · by Robin")]
[AddInPlugin(AddInLocation.AddIn)]
public class Entry:AddInPlugin {
    static Palette window;
    public override int Execute(params string[] args) {
        try {
            if(window==null || window.IsDisposed) {
                window=new Palette();
                window.Show(App.Gui.MainWindow);
            } else window.Activate();
        } catch(Exception e){MessageBox.Show(e.Message,"EasyColor");}
        return 0;
    }
}
internal partial class Palette:Form {
    internal static readonly string[] Presets={"#FF0000","#FFFF00","#00FF00","#0000FF"};
    readonly Button[] presets=new Button[4], recent=new Button[4];
    readonly ComboBox groups=new ComboBox();
    readonly Label status=new Label();
    readonly ColorDialog picker=new ColorDialog{FullOpen=true,AnyColor=true,Color=Color.Orange};
    readonly CheckBox clear=new CheckBox();
    readonly ToolTip tips=new ToolTip();
    readonly Button schemeButton,language;
    readonly Schemes prefs;
    readonly float scale;
    string[] keys=new string[0];
    Action translate=delegate{};
    string T(string zh,string en){return prefs.English?en:zh;}
    void Localize(Control c,string zh,string en) {
        translate+=()=>c.Text=T(zh,en);
    }
    void TextAt(string zh,string en,int y) {
        var label=new Label{Left=16,Top=y,Width=260,Height=22,ForeColor=Color.FromArgb(46,63,82)};
        Controls.Add(label);
        Localize(label,zh,en);
    }
    Button Btn(string zh,string en,int x,int y,int width,Action action,bool model=true) {
        var b=new Button{Left=x,Top=y,Width=width,Height=35,FlatStyle=FlatStyle.Flat,BackColor=Color.White,
            Cursor=Cursors.Hand,UseMnemonic=false,AutoEllipsis=true};
        b.FlatAppearance.BorderColor=Color.FromArgb(202,210,220);
        b.Click+=delegate{Run(action,model);};
        Controls.Add(b);
        if(zh!=null) Localize(b,zh,en);
        return b;
    }
    string LabelFor(string hex) {
        string label;
        if(prefs.Labels.TryGetValue(hex,out label)) return label;
        switch(hex) {
            case "#FF0000":return T("红","Red");
            case "#FFFF00":return T("黄","Yellow");
            case "#00FF00":return T("绿","Green");
            case "#0000FF":return T("蓝","Blue");
            default:return hex.Substring(1);
        }
    }
    void SetSwatch(Button b,string hex,string hint) {
        var c=ColorTranslator.FromHtml(hex);
        b.Text=LabelFor(hex);
        tips.SetToolTip(b,string.Format("{0}  ·  {1}  ·  RGB {2}, {3}, {4}{5}",b.Text,hex,c.R,c.G,c.B,hint));
    }
    void ShowColors() {
        schemeButton.Text=SchemeTitle+"  ▾";
        tips.SetToolTip(schemeButton,T("配色方案","Color scheme")+" · "+SchemeTitle);
        for(int i=0;i<4;i++) {
            SetSwatch(presets[i],Presets[i],"");
            var b=recent[i];
            b.Enabled=i<prefs.Colors.Length;
            if(!b.Enabled) {
                b.BackColor=Color.White;b.Text="—";tips.SetToolTip(b,null);
            } else {
                var c=ColorTranslator.FromHtml(prefs.Colors[i]);
                b.BackColor=c;
                b.ForeColor=(299*c.R+587*c.G+114*c.B)>135000?Color.Black:Color.White;
                SetSwatch(b,prefs.Colors[i],"\n"+(prefs.Pinned[i]?T("右键取消固定","Right-click to unpin"):T("右键固定","Right-click to pin")));
            }
            b.Invalidate();
        }
    }
    void Remember(string hex) {
        picker.Color=ColorTranslator.FromHtml(hex);
        int pos=Array.IndexOf(prefs.Colors,hex);
        if(pos>=0 && prefs.Pinned[pos]) return;
        var queue=new[]{hex}.Concat(prefs.Colors.Where((c,i)=>!prefs.Pinned[i])).Distinct().ToArray();
        int next=0;
        for(int i=0;i<4 && next<queue.Length;i++) {
            if(prefs.Pinned[i]) continue;
            if(i==prefs.Colors.Length) Array.Resize(ref prefs.Colors,i+1);
            prefs.Colors[i]=queue[next++];
        }
        SaveSettings();
    }
    void SaveSettings() {
        ShowColors();
        try {prefs.Save();}
        catch(Exception e){status.Text=T("设置未保存。","Settings not saved. ")+e.Message;}
    }
    internal Palette():this(System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"RobinColor","recent.txt")) {}
    internal Palette(string historyPath) {
        prefs=new Schemes(historyPath);
        Text="EasyColor 1.3  ·  by Robin";
        Font=new Font("Microsoft YaHei UI",9F);
        BackColor=Color.FromArgb(245,247,250);
        FormBorderStyle=FormBorderStyle.FixedToolWindow;
        StartPosition=FormStartPosition.CenterParent;
        AutoScaleMode=AutoScaleMode.None;
        ClientSize=new Size(336,523);
        TextAt("当前选择","Current selection",12);
        language=Btn(null,null,270,6,50,ToggleLanguage,false);
        language.Height=26;
        var faces=new[]{Color.FromArgb(207,54,59),Color.FromArgb(255,211,53),Color.FromArgb(20,137,83),Color.FromArgb(37,99,208)};
        TextAt("自定义色  ·  右键固定或取消固定","Custom colors · Right-click to pin/unpin",79);
        for(int i=0;i<4;i++) {
            int slot=i;
            var main=presets[i]=Btn(null,null,16+78*i,36,70,()=>Apply(Presets[slot]));
            main.BackColor=faces[i];main.ForeColor=i==1?Color.Black:Color.White;main.FlatAppearance.BorderSize=0;
            recent[i]=Btn(null,null,16+78*i,103,70,()=>Apply(prefs.Colors[slot]));
            recent[i].MouseUp+=(sender,e)=>{
                var b=recent[slot];
                if(e.Button!=MouseButtons.Right || !b.Enabled || !b.ClientRectangle.Contains(e.Location)) return;
                prefs.Pinned[slot]=!prefs.Pinned[slot];
                status.Text=prefs.Colors[slot]+(prefs.Pinned[slot]?T(" 已固定。"," pinned."):T(" 已取消固定。"," unpinned."));
                SaveSettings();
            };
            recent[i].Paint+=(sender,e)=>{
                if(!prefs.Pinned[slot]) return;
                var b=recent[slot];
                int size=b.Height/3;
                e.Graphics.FillPolygon(b.ForeColor==Color.Black?Brushes.Black:Brushes.White,
                    new[]{new Point(1,1),new Point(size,1),new Point(1,size)});
            };
        }
        if(prefs.Colors.Length>0) picker.Color=ColorTranslator.FromHtml(prefs.Colors[0]);
        Btn("自定义 RGB…","Custom RGB…",16,146,148,()=>{
            if(picker.ShowDialog(this)==DialogResult.OK)
                Apply("#"+(picker.Color.ToArgb()&0xffffff).ToString("X6"));
        });
        Btn("恢复所选原色","Restore selected",172,146,148,()=>Apply(null));
        schemeButton=Btn(null,null,16,189,148,SchemeMenu,false);
        Btn("命名","Names",172,189,70,EditNames,false);
        Btn("图例","Legend",250,189,70,OpenLegend);
        clear.SetBounds(16,229,304,25);
        Localize(clear,"操作后取消选中，显示实际颜色","Clear selection to show actual colors");
        clear.Checked=true;
        Controls.Add(clear);
        TextAt("本工具已着色的几何体","EasyColor geometry",266);
        Btn("补齐集合…","Find missing…",202,257,118,Recover).Height=29;
        groups.DropDownStyle=ComboBoxStyle.DropDownList;
        groups.SetBounds(16,290,304,28);
        Controls.Add(groups);
        groups.DropDown+=delegate{Run(EnsureGroups);};
        Btn("选中该组","Select group",16,325,148,()=>Group(GroupAction.Select));
        Btn("恢复该组原色","Restore group",172,325,148,()=>Group(GroupAction.Restore));
        Btn("隐藏该组","Hide group",16,368,148,()=>Group(GroupAction.Hide));
        Btn("显示该组","Show group",172,368,148,()=>Group(GroupAction.Show));
        Btn("撤销上一步","Undo",16,415,148,()=>History(false));
        Btn("重做","Redo",172,415,148,()=>History(true));
        status.SetBounds(16,461,304,55);
        status.ForeColor=Color.FromArgb(65,85,112);
        status.UseMnemonic=false;
        Controls.Add(status);
        UpdateLanguage();
        using(var screen=CreateGraphics()) scale=screen.DpiX/96f;
        if(scale!=1f) Scale(new SizeF(scale,scale));
        Shown+=WatchDocument;
        Activated+=delegate{Run(EnsureGroups,false);};
        App.ActiveDocumentChanged+=WatchDocument;
    }
    Autodesk.Navisworks.Api.DocumentParts.DocumentSelectionSets watched;
    bool pending, countsDirty=true;
    System.Collections.Generic.SortedDictionary<string,int> counts;
    void EnsureGroups() {
        if(countsDirty) RefreshGroups();
    }
    void WatchDocument(object sender,EventArgs args) {
        if(watched!=null) watched.Changed-=SetsChanged;
        watched=App.ActiveDocument==null?null:App.ActiveDocument.SelectionSets;
        if(watched!=null) watched.Changed+=SetsChanged;
        SetsChanged(sender,args);
    }
    void SetsChanged(object sender,EventArgs args) {
        countsDirty=true;
        if(pending || !IsHandleCreated || IsDisposed) return;
        pending=true;
        BeginInvoke(new Action(()=>{
            pending=false;
            if(!IsDisposed) Run(EnsureGroups,false);
        }));
    }
    void UpdateLanguage() {
        translate();
        language.Text=T("EN","中文");
        status.Text=T("先在模型或选择树中选中管线、阀门等对象。","Select items in the model or Selection Tree.");
        ShowColors();
    }
    void ToggleLanguage() {
        prefs.English=!prefs.English;
        UpdateLanguage();
        SaveSettings();
        RefreshGroups();
    }
    protected override void Dispose(bool disposing) {
        if(disposing && !IsDisposed) {
            App.ActiveDocumentChanged-=WatchDocument;
            if(watched!=null) watched.Changed-=SetsChanged;
            picker.Dispose();tips.Dispose();menu.Dispose();
        }
        base.Dispose(disposing);
    }
    void Run(Action action,bool model=true) {
        try {
            if(model && (App.ActiveDocument==null || App.ActiveDocument.Models.Count==0)) {
                status.Text=T("请先打开模型。","Open a model first.");return;
            }
            action();
        } catch(Exception ex){MessageBox.Show(this,ex.Message,Text);}
    }
    string Filter { get { return groups.SelectedIndex>0 ? keys[groups.SelectedIndex-1] : null; } }
    void RefreshGroups() {
        var keep=Filter;
        bool waiting=groups.Items.Count>0 && groups.SelectedIndex<0;
        var doc=App.ActiveDocument;
        if(countsDirty || counts==null) {counts=RobinColor.Paint.GroupCounts(doc);countsDirty=false;}
        var rows=counts.ToArray();
        groups.Items.Clear();
        keys=rows.Select(g=>g.Key).ToArray();
        groups.Items.Add(T("全部已着色","All colored")+"  ·  "+rows.Sum(g=>g.Value));
        foreach(var g in rows) {
            string name=LabelFor(g.Key);
            groups.Items.Add((name==g.Key.Substring(1)?"":name+"   ")+g.Key+"  ·  "+g.Value);
        }
        int match=Array.IndexOf(keys,keep);
        groups.SelectedIndex=waiting || (keep!=null && match<0) ? -1 : match+1;
        groups.Enabled=rows.Length>0;
        if(keep!=null && match<0 && groups.Enabled) status.Text+=T("  请重新选择颜色组。"," Choose a group.");
        if(legend!=null && !legend.IsDisposed) DrawLegend(rows.Select(g=>g.Value).ToArray());
    }
    void Finish(int count,string hex) {
        status.Text=count==0?T("没有需要修改的几何体。","No changes needed."):(hex??T("已恢复原色","Restored"))+"  ·  "+count+T(" 个几何体"," geometry items");
        countsDirty=true; RefreshGroups();
    }
    void Apply(string hex) {
        var d=App.ActiveDocument;
        var items=RobinColor.Paint.Selected(d);
        if(items.Count==0){status.Text=T("请先选择含几何体的对象。","Select items with geometry first.");return;}
        int count=new Paint(d,prefs.English).Change(items,hex,clear.Checked,prefs.Labels);
        Finish(count,hex);
        if(count>0 && hex!=null && !Presets.Contains(hex)) Remember(hex);
    }
    void Recover() {
        EnsureGroups();
        var d=App.ActiveDocument;
        string hex=Filter;
        if(hex==null) {
            using(var choose=new ColorDialog{FullOpen=true,Color=Color.Lime}) {
                if(choose.ShowDialog(this)!=DialogResult.OK) return;
                hex="#"+(choose.Color.ToArgb()&0xffffff).ToString("X6");
            }
        }
        if(MessageBox.Show(this,T("扫描全模型的永久色，包括原生同色和隐藏对象。大模型可能需要几分钟。继续？",
            "Scan permanent colors, including native and hidden matches? Large models may take minutes."),
            hex,MessageBoxButtons.OKCancel)!=DialogResult.OK) return;
        var p=new Paint(d,prefs.English);
        System.Collections.Generic.List<Autodesk.Navisworks.Api.ModelItem> found;
        var progress=App.BeginProgress(T("查找未入组的几何体 ","Finding ungrouped geometry ")+hex);
        try {
            found=p.FindMissing(hex,n=>{
                status.Text=T("已检查节点 ","Nodes checked ")+n;
                status.Refresh();
                return progress.Update(0);
            });
        } finally {App.EndProgress();}
        if(found==null) {status.Text=T("已取消，集合未改动。","Cancelled. Sets unchanged.");return;}
        if(found.Count==0) {status.Text=hex+T(" 没有遗漏的几何体。"," No missing geometry.");return;}
        string msg=found.Count+T(" 个未入组几何体与该色相同。加入集合并保留当前颜色作为恢复色？",
            " ungrouped matches. Add to set and keep current colors for restore?");
        if(MessageBox.Show(this,msg,hex,MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes) {
            status.Text=T("集合未改动。","Sets unchanged.");return;
        }
        Finish(p.Include(found,hex,prefs.Labels),hex);
        groups.SelectedIndex=Array.IndexOf(keys,hex)+1;
    }
    enum GroupAction { Select,Restore,Hide,Show }
    void Group(GroupAction action) {
        EnsureGroups();
        var d=App.ActiveDocument;
        if(groups.SelectedIndex<0) {status.Text=T("请先选择颜色组或全部已着色。","Choose a color group or All colored.");return;}
        string key=Filter;
        var list=RobinColor.Paint.Members(d,key);
        if(list.Count==0){status.Text=T("该组没有已着色的几何体。","No colored items in this group.");RefreshGroups();return;}
        if(action==GroupAction.Hide || action==GroupAction.Show) {
            bool hide=action==GroupAction.Hide;
            string label=hide?T("隐藏该组","Hide group"):T("显示该组","Show group");
            using(var t=d.BeginTransaction(RobinColor.Paint.Prefix+label)) {
                d.Models.SetHidden(list,hide);
                if(hide && clear.Checked) d.CurrentSelection.Clear();
                t.Commit();
            }
            status.Text=label+" · "+(key??T("全部已着色","All colored"))+" · "+list.Count;
        } else if(action==GroupAction.Restore) Finish(new Paint(d,prefs.English).Change(list,null,clear.Checked),null);
        else {
            using(var t=d.BeginTransaction(T("EasyColor 选中颜色组","EasyColor Select group"))){d.CurrentSelection.CopyFrom(list);t.Commit();}
            status.Text=T("已选中 ","Selected ")+list.Count+T(" 个几何体。"," geometry items.");
        }
    }
    void History(bool redo) {
        var d=App.ActiveDocument;
        int skipped=0;
        string name;
        while(true) {
            name=redo?d.NextRedo:d.NextUndo;
            if(name!="选择" && name!="選取" && name!="选择项" && name!="Select" && name!="Selection" && name!="EasyColor 选中颜色组" && name!="EasyColor Select group") break;
            if(redo)d.Redo();else d.Undo();
            skipped++;
        }
        if(name==null || !name.StartsWith(RobinColor.Paint.Prefix,StringComparison.Ordinal)) {
            while(skipped-->0) {if(redo)d.Undo();else d.Redo();}
            status.Text=T("没有可连续操作的着色记录。其他编辑请使用 Navisworks 的撤销或重做。","No adjacent color edit. Use Navisworks for other edits.");return;
        }
        if(redo)d.Redo();else d.Undo();
        status.Text=(redo?T("已重做  ","Redone  "):T("已撤销  ","Undone  "))+name;
        countsDirty=true; RefreshGroups();
    }
}
}
