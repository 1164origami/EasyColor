// SPDX-License-Identifier: GPL-3.0-only
// Copyright (c) 2026-2027 Robin (https://github.com/1164origami/EasyColor)

using System;
using System.Linq;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Autodesk.Navisworks.Api.Plugins;
using App=Autodesk.Navisworks.Api.Application;

[assembly: System.Reflection.AssemblyVersion("1.6.1.0")]
[assembly: System.Reflection.AssemblyTitle("EasyColor")]
[assembly: System.Reflection.AssemblyProduct("EasyColor")]
[assembly: System.Reflection.AssemblyCompany("Robin")]
[assembly: System.Reflection.AssemblyDescription("Navisworks 快速着色插件（支持停靠与置顶小窗）· 作者 Robin")]

namespace RobinColor {
[Plugin("RobinColor","RBN1",DisplayName="EasyColor",ToolTip="快速着色与恢复（支持停靠）/ Color & restore (dockable) · by Robin")]
[AddInPlugin(AddInLocation.AddIn)]
public class Entry:AddInPlugin {
    public override int Execute(params string[] args) {
        try {
            var rec=App.Plugins.FindPlugin("EasyColorPanel.RBN1") as DockPanePluginRecord;
            if(rec==null) {
                MessageBox.Show("未发现 EasyColor 停靠面板。请检查安装并重新打开 Manage。","EasyColor");
                return 1;
            }
            var dock=rec.LoadedPlugin??rec.LoadPlugin();
            var ecDock=dock as ColorDock;
            if(ecDock!=null) ecDock.RestoreFromMiniIfOpen();
            dock.ActivatePane();
        } catch(Exception e){MessageBox.Show(e.Message,"EasyColor");}
        return 0;
    }
}

[Plugin("EasyColorPanel","RBN1",DisplayName="EasyColor")]
[DockPanePlugin(364,580,FixedSize=false,AutoScroll=false,MinimumWidth=260,MinimumHeight=220)]
public sealed class ColorDock:DockPanePlugin {
    Palette current;
    internal void RestoreFromMiniIfOpen() {
        if(current!=null && !current.IsDisposed) current.ExpandFromMini(false);
    }
    public override Control CreateControlPane() {
        current=new Palette();
        current.DockHost=this;
        current.CreateControl();
        return current;
    }
    public override void DestroyControlPane(Control c) {
        if(ReferenceEquals(current,c)) current=null;
        if(c!=null && !c.IsDisposed) c.Dispose();
    }
}

internal sealed class CardPanel:Panel {
    internal Color BorderColor=Color.FromArgb(220,226,234);
    internal CardPanel() {
        BackColor=Color.White;
        DoubleBuffered=true;
    }
    protected override void OnPaint(PaintEventArgs e) {
        base.OnPaint(e);
        using(var pen=new Pen(BorderColor))
            e.Graphics.DrawRectangle(pen,0,0,ClientSize.Width-1,ClientSize.Height-1);
    }
}

internal sealed class MiniStrip:Form {
    readonly Palette owner;
    readonly Button[] presets=new Button[4], recent=new Button[4];
    readonly Button restoreBtn,undoBtn,expandBtn;
    readonly ToolTip tips=new ToolTip{AutoPopDelay=8000,InitialDelay=350,ReshowDelay=150,ShowAlways=true};
    bool closingProgrammatically;

    internal MiniStrip(Palette palette,float scale) {
        owner=palette;
        Font=palette.Font;
        BackColor=Palette.BgCanvas;
        FormBorderStyle=FormBorderStyle.FixedToolWindow;
        ShowInTaskbar=false;
        TopMost=true;
        StartPosition=FormStartPosition.Manual;
        AutoScaleMode=AutoScaleMode.None;
        int gap=6,swW=72,swH=36,rH=34,barH=28;
        int totalW=gap*5+swW*4;
        var faces=Palette.PresetFaces;
        for(int i=0;i<4;i++) {
            int slot=i;
            var b=presets[i]=new Button{Left=gap+i*(swW+gap),Top=gap,Width=swW,Height=swH,
                FlatStyle=FlatStyle.Flat,BackColor=faces[i],ForeColor=i==1?Color.FromArgb(30,41,59):Color.White,
                Font=palette.BoldFont,Cursor=Cursors.Hand,UseMnemonic=false,AutoEllipsis=true};
            b.FlatAppearance.BorderSize=0;
            b.FlatAppearance.MouseOverBackColor=ControlPaint.Dark(faces[i],0.06f);
            b.FlatAppearance.MouseDownBackColor=ControlPaint.Dark(faces[i],0.14f);
            b.Click+=delegate{owner.ApplyFromUi(Palette.Presets[slot]);RefreshSwatches();};
            Controls.Add(b);

            var r=recent[i]=new Button{Left=gap+i*(swW+gap),Top=gap*2+swH,Width=swW,Height=rH,
                FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand,UseMnemonic=false,AutoEllipsis=true};
            r.FlatAppearance.BorderColor=Palette.BorderNeutral;
            r.Click+=delegate{owner.ApplyCustomSlot(slot);RefreshSwatches();};
            r.MouseUp+=(sender,e)=>{
                var btn=recent[slot];
                if(e.Button!=MouseButtons.Right || !btn.Enabled || !btn.ClientRectangle.Contains(e.Location)) return;
                owner.TogglePinSlot(slot);
                RefreshSwatches();
            };
            r.Paint+=(sender,e)=>{
                if(!owner.IsSlotPinned(slot)) return;
                var btn=recent[slot];
                int size=Math.Max(8,btn.Height/3);
                e.Graphics.FillPolygon(btn.ForeColor==Color.Black?Brushes.Black:Brushes.White,
                    new[]{new Point(1,1),new Point(size,1),new Point(1,size)});
            };
            Controls.Add(r);
        }
        int barTop=gap*3+swH+rH;
        int innerW=totalW-2*gap;
        int btnGap=4;
        int bw1=(innerW-2*btnGap)/3;
        int bw2=bw1;
        int bw3=innerW-bw1-bw2-2*btnGap;
        restoreBtn=MakeMiniBtn(gap,barTop,bw1,barH,Palette.TextPrimary,delegate{owner.ApplyFromUi(null);RefreshSwatches();});
        undoBtn=MakeMiniBtn(gap+bw1+btnGap,barTop,bw2,barH,Palette.TextPrimary,delegate{owner.HistoryFromUi(false);RefreshSwatches();});
        expandBtn=MakeMiniBtn(gap+bw1+bw2+2*btnGap,barTop,bw3,barH,Palette.AccentBlue,delegate{owner.ExpandFromMini(true);});
        Controls.AddRange(new Control[]{restoreBtn,undoBtn,expandBtn});
        ClientSize=new Size(totalW,barTop+barH+gap);
        if(scale!=1f) Scale(new SizeF(scale,scale));
        RefreshSwatches();
    }
    Button MakeMiniBtn(int x,int y,int w,int h,Color fore,Action action) {
        var b=new Button{Left=x,Top=y,Width=w,Height=h,FlatStyle=FlatStyle.Flat,BackColor=Color.White,
            ForeColor=fore,Font=owner.SmallFont,Cursor=Cursors.Hand,UseMnemonic=false,AutoEllipsis=true};
        b.FlatAppearance.BorderColor=Palette.BorderNeutral;
        b.FlatAppearance.MouseOverBackColor=Color.FromArgb(241,245,249);
        b.Click+=delegate{action();};
        return b;
    }
    internal void RefreshSwatches() {
        Text="EasyColor · "+owner.CurrentSchemeTitle;
        restoreBtn.Text=owner.Tr("恢复所选","Restore");
        undoBtn.Text=owner.Tr("↶ 撤销","↶ Undo");
        expandBtn.Text=owner.Tr("展开 ⤢","Expand ⤢");
        tips.SetToolTip(restoreBtn,owner.Tr("恢复当前选中对象原色","Restore selected items"));
        tips.SetToolTip(undoBtn,owner.Tr("撤销上一步着色","Undo last paint"));
        tips.SetToolTip(expandBtn,owner.Tr("返回停靠/完整面板","Return to full docked panel"));
        for(int i=0;i<4;i++) {
            owner.BindPresetSwatch(presets[i],i,tips);
            owner.BindRecentSwatch(recent[i],i,tips);
        }
    }
    internal void CloseCleanly() {
        closingProgrammatically=true;
        Close();
    }
    protected override void WndProc(ref Message m) {
        // Double-clicking title bar or clicking X returns smoothly to the docked/full panel.
        if(!closingProgrammatically && ((m.Msg==0xA3 && m.WParam.ToInt32()==2) ||
            (m.Msg==0x112 && (m.WParam.ToInt32() & 0xfff0)==0xf060))) {
            owner.ExpandFromMini(true);
            return;
        }
        base.WndProc(ref m);
    }
    protected override void Dispose(bool disposing) {
        if(disposing) tips.Dispose();
        base.Dispose(disposing);
    }
}

internal partial class Palette:UserControl {
    internal const string Version="1.6.1";
    internal static readonly string[] Presets={"#FF0000","#FFFF00","#00FF00","#0000FF"};
    internal static readonly Color[] PresetFaces={
        Color.FromArgb(215,58,64),Color.FromArgb(250,204,21),
        Color.FromArgb(22,145,86),Color.FromArgb(37,99,235)
    };
    internal static readonly Color BgCanvas=Color.FromArgb(244,246,249);
    internal static readonly Color BorderNeutral=Color.FromArgb(203,213,225);
    internal static readonly Color TextPrimary=Color.FromArgb(15,23,42);
    internal static readonly Color TextSecondary=Color.FromArgb(71,85,105);
    internal static readonly Color TextMuted=Color.FromArgb(100,116,139);
    internal static readonly Color AccentBlue=Color.FromArgb(37,99,235);
    static readonly Color ReadyBg=Color.FromArgb(236,253,245);
    static readonly Color ReadyFg=Color.FromArgb(4,120,87);
    static readonly Color IdleBg=Color.FromArgb(241,245,249);
    static readonly Color WarnBg=Color.FromArgb(255,251,235);
    static readonly Color WarnFg=Color.FromArgb(180,83,9);
    static readonly Color WarnBorder=Color.FromArgb(252,211,77);

    internal DockPanePlugin DockHost;
    internal MiniStrip MiniWindow { get { return miniWindow; } }
    internal Font BoldFont { get { return boldFont; } }
    internal Font SmallFont { get { return smallFont; } }
    internal string CurrentSchemeTitle { get { return SchemeTitle; } }
    internal string Tr(string zh,string en) { return T(zh,en); }

    readonly Panel viewport=new Panel(), page=new Panel();
    readonly Label titleLbl=new Label(), customCaption=new Label(), groupHeader=new Label();
    readonly Button[] presets=new Button[4], recent=new Button[4];
    readonly Button[] groupButtons=new Button[4];
    readonly ComboBox groups=new ComboBox();
    readonly Label status=new Label();
    readonly Label selBanner=new Label();
    readonly ColorDialog picker=new ColorDialog{FullOpen=true,AnyColor=true,Color=Color.Orange};
    readonly CheckBox clear=new CheckBox();
    readonly ToolTip tips=new ToolTip{AutoPopDelay=8000,InitialDelay=350,ReshowDelay=150,ShowAlways=true};
    readonly Button schemeButton,language,miniBtn,helpBtn,maintBtn;
    readonly Button restoreSelBtn,customRgbBtn,namesBtn,legendBtn,undoBtn,redoBtn;
    readonly CardPanel cardPaint,cardScheme,cardGroup;
    readonly Panel updateBar=new Panel();
    readonly Label updateLbl=new Label();
    readonly Button updateViewBtn,updateCloseBtn;
    readonly Schemes prefs;
    readonly float scale;
    readonly Font boldFont,smallFont;
    readonly Timer fitHost=new Timer();
    readonly System.Threading.CancellationTokenSource updateCts=new System.Threading.CancellationTokenSource();
    ReleaseInfo pendingUpdate;
    bool updateCheckedOnce;
    MiniStrip miniWindow;
    bool restoreLegend,readyLayout,arranging,settleQueued;
    string[] keys=new string[0];
    Action translate=delegate{};
    bool hasMaintenanceAlert;

    string T(string zh,string en){return prefs.English?en:zh;}
    void Localize(Control c,string zh,string en) { translate+=()=>c.Text=T(zh,en); }
    void Tip(Control c,string zh,string en) { translate+=()=>tips.SetToolTip(c,T(zh,en)); }

    IWin32Window DialogOwner {
        get {
            if(miniWindow!=null && !miniWindow.IsDisposed && miniWindow.Visible) return miniWindow;
            var f=FindForm();
            if(f!=null && !f.IsDisposed && f.Visible) return f;
            try { return App.Gui.MainWindow; } catch { return f; }
        }
    }

    internal void ApplyFromUi(string hex) { Run(()=>Apply(hex)); }
    internal void ApplyCustomSlot(int slot) { Run(()=>{ if(slot>=0 && slot<prefs.Colors.Length) Apply(prefs.Colors[slot]); }); }
    internal void HistoryFromUi(bool redo) { Run(()=>History(redo)); }
    internal bool IsSlotPinned(int slot) { return slot>=0 && slot<4 && prefs.Pinned[slot]; }
    internal void TogglePinSlot(int slot) {
        if(slot<0 || slot>=prefs.Colors.Length) return;
        prefs.Pinned[slot]=!prefs.Pinned[slot];
        SetStatus(prefs.Colors[slot]+(prefs.Pinned[slot]?T(" 已固定到当前槽位。"," pinned."):T(" 已取消固定。"," unpinned.")));
        SaveSettings();
    }

    internal void BindPresetSwatch(Button b,int i,ToolTip tipTarget) {
        string hex=Presets[i];
        var c=ColorTranslator.FromHtml(hex);
        b.Text=LabelFor(hex);
        tipTarget.SetToolTip(b,string.Format("{0}  ·  {1}  ·  RGB({2},{3},{4})\n{5}",b.Text,hex,c.R,c.G,c.B,T("左键给当前选中对象着色","Left-click to color selected items")));
    }
    internal void BindRecentSwatch(Button b,int i,ToolTip tipTarget) {
        b.Enabled=i<prefs.Colors.Length;
        if(!b.Enabled) {
            b.BackColor=Color.FromArgb(248,250,252);
            b.ForeColor=TextMuted;
            b.Text="—";
            tipTarget.SetToolTip(b,T("空色位：点击「自定义 RGB…」选色后自动记录到此","Empty slot: pick a color via Custom RGB… to populate"));
        } else {
            string hex=prefs.Colors[i];
            var c=ColorTranslator.FromHtml(hex);
            b.BackColor=c;
            b.ForeColor=(299*c.R+587*c.G+114*c.B)>135000?Color.Black:Color.White;
            b.Text=LabelFor(hex);
            tipTarget.SetToolTip(b,string.Format("{0}  ·  {1}  ·  RGB({2},{3},{4})\n{5}",b.Text,hex,c.R,c.G,c.B,
                prefs.Pinned[i]?T("已固定 · 右键取消固定","Pinned · Right-click to unpin"):T("左键复用 · 右键固定到此槽位","Click to apply · Right-click to pin")));
        }
        b.Invalidate();
    }

    internal void OpenMini() {
        if(miniWindow!=null && !miniWindow.IsDisposed) { miniWindow.Activate(); return; }
        restoreLegend=legend!=null && !legend.IsDisposed && legend.Visible;
        if(restoreLegend) legend.Hide();
        var screenPt=IsHandleCreated?PointToScreen(new Point(12,12)):new Point(80,80);
        var area=Screen.FromPoint(screenPt).WorkingArea;
        miniWindow=new MiniStrip(this,scale);
        int x=Math.Max(area.Left,Math.Min(screenPt.X,area.Right-miniWindow.Width));
        int y=Math.Max(area.Top,Math.Min(screenPt.Y,area.Bottom-miniWindow.Height));
        miniWindow.Location=new Point(x,y);
        if(DockHost!=null) {
            try { DockHost.Visible=false; } catch {}
        } else {
            var hostForm=FindForm();
            if(hostForm!=null && !hostForm.IsDisposed) hostForm.Hide();
        }
        IWin32Window ownerWin=null;
        try { ownerWin=App.Gui.MainWindow; } catch {}
        if(ownerWin!=null) miniWindow.Show(ownerWin);
        else miniWindow.Show();
    }

    internal void ExpandFromMini(bool activatePane) {
        if(miniWindow!=null && !miniWindow.IsDisposed) {
            var m=miniWindow;
            miniWindow=null;
            m.CloseCleanly();
            m.Dispose();
        }
        if(activatePane) {
            if(DockHost!=null) {
                try { DockHost.ActivatePane(); } catch {}
            } else {
                var hostForm=FindForm();
                if(hostForm!=null && !hostForm.IsDisposed) { hostForm.Show(); hostForm.Activate(); }
            }
        }
        if(restoreLegend && legend!=null && !legend.IsDisposed) {
            restoreLegend=false;
            if(DialogOwner!=null) legend.Show(DialogOwner);
            else legend.Show();
        }
        RefreshAll();
    }

    Button AddBtn(Control parent,string zh,string en,Action action,bool model=true,bool subtle=false) {
        var b=new Button{FlatStyle=FlatStyle.Flat,
            BackColor=subtle?BgCanvas:Color.White,ForeColor=TextPrimary,
            Cursor=Cursors.Hand,UseMnemonic=false,AutoEllipsis=true,Margin=Padding.Empty};
        b.FlatAppearance.BorderColor=BorderNeutral;
        b.FlatAppearance.MouseOverBackColor=Color.FromArgb(241,245,249);
        b.FlatAppearance.MouseDownBackColor=Color.FromArgb(226,232,240);
        b.Click+=delegate{Run(action,model);};
        parent.Controls.Add(b);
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

    void ShowColors() {
        schemeButton.Text=SchemeTitle+"  ▾";
        tips.SetToolTip(schemeButton,T("当前配色方案：","Active scheme: ")+SchemeTitle+"\n"+T("点击可切换工程示例、另存或删除方案","Click to switch examples, save new, or delete schemes"));
        for(int i=0;i<4;i++) {
            BindPresetSwatch(presets[i],i,tips);
            BindRecentSwatch(recent[i],i,tips);
        }
        if(miniWindow!=null && !miniWindow.IsDisposed) miniWindow.RefreshSwatches();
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
        catch(Exception e){SetStatus(T("设置未保存：","Settings not saved: ")+e.Message,true);}
    }

    void SetStatus(string text,bool warn=false,bool ok=false) {
        status.Text=text;
        status.ForeColor=warn?WarnFg:(ok?ReadyFg:TextSecondary);
    }

    internal Palette():this(System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"RobinColor","recent.txt")) {}
    internal Palette(string historyPath) {
        SuspendLayout();
        prefs=new Schemes(historyPath);
        AutoScaleMode=AutoScaleMode.None;
        Dock=DockStyle.Fill;
        Font=new Font("Microsoft YaHei UI",9F);
        boldFont=new Font(Font,FontStyle.Bold);
        smallFont=new Font("Microsoft YaHei UI",8.25F);
        using(var screen=CreateGraphics()) scale=screen.DpiX/96f;
        BackColor=BgCanvas;
        Size=new Size(S(356),S(568));

        viewport.Name="Viewport";viewport.Dock=DockStyle.Fill;viewport.AutoScroll=true;viewport.BackColor=BgCanvas;
        page.Name="Content";page.AutoSize=false;page.BackColor=BgCanvas;
        Controls.Add(viewport);viewport.Controls.Add(page);

        // Header strip
        titleLbl.ForeColor=TextPrimary;titleLbl.Font=boldFont;titleLbl.BackColor=Color.Transparent;titleLbl.UseMnemonic=false;titleLbl.TextAlign=ContentAlignment.MiddleLeft;
        Localize(titleLbl,"EasyColor "+Version,"EasyColor "+Version);
        page.Controls.Add(titleLbl);
        miniBtn=AddBtn(page,"小窗","Mini",OpenMini,false);
        Tip(miniBtn,"收起面板并弹出置顶迷你色条（含恢复/撤销/展开，可随时返回停靠面板）","Open topmost compact strip (click Expand to return to docked panel)");
        language=AddBtn(page,null,null,ToggleLanguage,false);
        Tip(language,"切换中/英文界面","Switch Chinese / English UI");
        helpBtn=AddBtn(page,"?","?",ShowHelp,false);
        helpBtn.Font=boldFont;helpBtn.ForeColor=AccentBlue;
        Tip(helpBtn,"查看 3 步快速上手与模型交接说明","Open 3-step Quick Guide & handover tips");

        // Card 1: Paint current selection
        cardPaint=new CardPanel();
        page.Controls.Add(cardPaint);
        selBanner.BackColor=IdleBg;selBanner.ForeColor=TextSecondary;selBanner.TextAlign=ContentAlignment.MiddleLeft;
        selBanner.Padding=new Padding(S(8),0,S(8),0);selBanner.UseMnemonic=false;selBanner.AutoEllipsis=true;
        cardPaint.Controls.Add(selBanner);

        for(int i=0;i<4;i++) {
            int slot=i;
            var main=presets[i]=AddBtn(cardPaint,null,null,()=>Apply(Presets[slot]));
            main.BackColor=PresetFaces[i];
            main.ForeColor=i==1?Color.FromArgb(30,41,59):Color.White;
            main.Font=boldFont;
            main.FlatAppearance.BorderSize=0;
            main.FlatAppearance.MouseOverBackColor=ControlPaint.Dark(PresetFaces[i],0.06f);
            main.FlatAppearance.MouseDownBackColor=ControlPaint.Dark(PresetFaces[i],0.14f);
        }
        customCaption.ForeColor=TextMuted;customCaption.Font=smallFont;customCaption.BackColor=Color.Transparent;customCaption.UseMnemonic=false;
        Localize(customCaption,"自定义色 · 左键着色，右键固定槽位","Custom colors · Click to paint, right-click to pin");
        cardPaint.Controls.Add(customCaption);
        for(int i=0;i<4;i++) {
            int slot=i;
            var b=recent[i]=AddBtn(cardPaint,null,null,()=>Apply(prefs.Colors[slot]));
            b.FlatAppearance.BorderColor=BorderNeutral;
            b.MouseUp+=(sender,e)=>{
                var btn=recent[slot];
                if(e.Button!=MouseButtons.Right || !btn.Enabled || !btn.ClientRectangle.Contains(e.Location)) return;
                TogglePinSlot(slot);
            };
            b.Paint+=(sender,e)=>{
                if(!prefs.Pinned[slot]) return;
                var btn=recent[slot];
                int size=Math.Max(8,btn.Height/3);
                e.Graphics.FillPolygon(btn.ForeColor==Color.Black?Brushes.Black:Brushes.White,
                    new[]{new Point(1,1),new Point(size,1),new Point(1,size)});
            };
        }
        if(prefs.Colors.Length>0) picker.Color=ColorTranslator.FromHtml(prefs.Colors[0]);
        customRgbBtn=AddBtn(cardPaint,"自定义 RGB…","Custom RGB…",()=>{
            if(picker.ShowDialog(DialogOwner)==DialogResult.OK)
                Apply("#"+(picker.Color.ToArgb()&0xffffff).ToString("X6"));
        });
        Tip(customRgbBtn,"打开调色板任选颜色，并自动记入上方自定义色位","Pick any RGB color and remember it in Custom colors");
        restoreSelBtn=AddBtn(cardPaint,"恢复所选原色","Restore selected",()=>Apply(null));
        Tip(restoreSelBtn,"将当前选中对象恢复为 EasyColor 首次改色前的原色","Revert selected items back to their original colors");
        clear.BackColor=Color.Transparent;clear.ForeColor=TextSecondary;clear.Checked=true;clear.UseMnemonic=false;
        Localize(clear,"着色后取消选中，直观看实际颜色","Clear selection to see actual color");
        Tip(clear,"取消高亮遮挡，便于立即看清真实颜色；如需对同一对象连续试色可取消勾选","Clears blue highlight after painting; uncheck to try multiple colors");
        cardPaint.Controls.Add(clear);

        // Card 2: Schemes & Legend
        cardScheme=new CardPanel();
        page.Controls.Add(cardScheme);
        schemeButton=AddBtn(cardScheme,null,null,SchemeMenu,false);
        schemeButton.Font=boldFont;
        schemeButton.FlatAppearance.BorderColor=Color.FromArgb(147,197,253);
        schemeButton.BackColor=Color.FromArgb(239,246,255);
        schemeButton.ForeColor=Color.FromArgb(30,64,175);
        namesBtn=AddBtn(cardScheme,"命名","Names",EditNames,false);
        Tip(namesBtn,"给颜色起中文/工程状态名（同步更新模型集合名）","Rename colors for this scheme and sync model set names");
        legendBtn=AddBtn(cardScheme,"图例","Legend",OpenLegend);
        Tip(legendBtn,"打开浮动图例窗口（支持单击选组，也可拖到模型旁截图）","Open floating legend (click any row to select group, or screenshot)");

        // Card 3: Color groups & Maintenance
        cardGroup=new CardPanel();
        page.Controls.Add(cardGroup);
        groupHeader.ForeColor=TextPrimary;groupHeader.Font=boldFont;groupHeader.BackColor=Color.Transparent;groupHeader.UseMnemonic=false;groupHeader.TextAlign=ContentAlignment.MiddleLeft;
        Localize(groupHeader,"按颜色整组操作","Batch actions by color");
        cardGroup.Controls.Add(groupHeader);
        maintBtn=AddBtn(cardGroup,"交接与维护 ▾","Maintenance ▾",MaintenanceMenu,false,true);
        maintBtn.Font=smallFont;
        Tip(maintBtn,"跨电脑交接防丢记录（记录…）与扫描补齐遗漏集合（补齐集合…）","Embedded NWD records (handover backup) & scan for ungrouped colors");
        groups.DropDownStyle=ComboBoxStyle.DropDownList;
        cardGroup.Controls.Add(groups);
        groups.DropDown+=delegate{Run(EnsureGroups);};
        Tip(groups,"选择要批量操作的颜色组，或选「全部已着色」","Choose a color group or All colored for batch operations");
        groupButtons[0]=AddBtn(cardGroup,"选中该组","Select group",()=>Group(GroupAction.Select));
        groupButtons[1]=AddBtn(cardGroup,"恢复该组原色","Restore group",()=>Group(GroupAction.Restore));
        groupButtons[2]=AddBtn(cardGroup,"隐藏该组","Hide group",()=>Group(GroupAction.Hide));
        groupButtons[3]=AddBtn(cardGroup,"显示该组","Show group",()=>Group(GroupAction.Show));
        Tip(groupButtons[0],"在模型中一次性选中该颜色组的全部对象","Select all items in this color group");
        Tip(groupButtons[1],"恢复该组全部对象原色并移出 EasyColor 记录","Restore original colors for the entire group");
        Tip(groupButtons[2],"隐藏该组全部对象（不删颜色记录，可撤销）","Hide all items in this group (keeps color marks, undoable)");
        Tip(groupButtons[3],"取消隐藏该组全部对象","Unhide all items in this group");

        // Bottom Undo/Redo & Status
        undoBtn=AddBtn(page,"↶ 撤销上一步","↶ Undo",()=>History(false));
        redoBtn=AddBtn(page,"↷ 重做","↷ Redo",()=>History(true));
        Tip(undoBtn,"连续撤销本会话中的 EasyColor 着色、恢复或隐藏操作","Undo consecutive EasyColor edits in this session");
        Tip(redoBtn,"重做刚才撤销的 EasyColor 操作","Redo undone EasyColor edits");
        status.ForeColor=TextSecondary;status.Font=smallFont;status.UseMnemonic=false;status.BackColor=Color.Transparent;
        page.Controls.Add(status);

        // Subtle, non-intrusive update banner (hidden by default; zero popups!)
        updateBar.Visible=false;
        updateBar.BackColor=Color.FromArgb(239,246,255);
        updateBar.Paint+=(s,e)=>{using(var pen=new Pen(Color.FromArgb(191,219,254))) e.Graphics.DrawRectangle(pen,0,0,updateBar.ClientSize.Width-1,updateBar.ClientSize.Height-1);};
        updateLbl.ForeColor=Color.FromArgb(30,64,175);updateLbl.Font=smallFont;updateLbl.BackColor=Color.Transparent;updateLbl.TextAlign=ContentAlignment.MiddleLeft;updateLbl.UseMnemonic=false;updateLbl.AutoEllipsis=true;
        updateBar.Controls.Add(updateLbl);
        updateViewBtn=AddBtn(updateBar,"查看更新","Update",()=>{if(pendingUpdate!=null) ShowUpdateDialog(pendingUpdate);},false);
        updateViewBtn.Font=smallFont;updateViewBtn.BackColor=AccentBlue;updateViewBtn.ForeColor=Color.White;updateViewBtn.FlatAppearance.BorderSize=0;
        Tip(updateViewBtn,"查看新版更新日志或按需下载（不强制更新）","View release notes or download update (optional)");
        updateCloseBtn=AddBtn(updateBar,"×","×",()=>{updateBar.Visible=false;Arrange();},false,true);
        updateCloseBtn.Font=smallFont;updateCloseBtn.BackColor=Color.Transparent;updateCloseBtn.FlatAppearance.BorderSize=0;
        Tip(updateCloseBtn,"本次会话隐藏此提示","Dismiss for this session");
        page.Controls.Add(updateBar);

        viewport.SizeChanged+=delegate{Arrange();};
        UpdateLanguage();
        readyLayout=true;
        ResumeLayout(true);
        Arrange();
        App.ActiveDocumentChanged+=WatchDocument;
        WatchDocument(this,EventArgs.Empty);
    }

    int S(float n){return Math.Max(1,(int)Math.Round(n*scale));}

    // Native Navisworks docking host resize bridge (proven in EasyFind).
    [StructLayout(LayoutKind.Sequential)] struct Rect{public int X,Y,R,B;}
    [DllImport("user32.dll")]static extern IntPtr GetParent(IntPtr h);
    [DllImport("user32.dll")]static extern bool GetClientRect(IntPtr h,out Rect rc);
    [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr h,System.Text.StringBuilder name,int size);
    [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,uint flags);

    protected override void OnHandleCreated(EventArgs e) {
        base.OnHandleCreated(e);
        fitHost.Stop();fitHost.Tick-=FitTick;fitHost.Tick+=FitTick;fitHost.Interval=250;fitHost.Start();
        Settle();
        WatchDocument(this,EventArgs.Empty);
        TriggerSilentUpdateCheck();
    }
    protected override void OnHandleDestroyed(EventArgs e) {
        fitHost.Stop();
        base.OnHandleDestroyed(e);
    }
    protected override void OnEnter(EventArgs e) {
        base.OnEnter(e);
        Run(RefreshAll,false);
    }
    protected override void OnVisibleChanged(EventArgs e) {
        base.OnVisibleChanged(e);
        if(Visible) { Arrange(); Run(RefreshAll,false); }
    }
    protected override void OnSizeChanged(EventArgs e) { base.OnSizeChanged(e); Arrange(); Settle(); }
    protected override void OnLayout(LayoutEventArgs e) { base.OnLayout(e); Arrange(); }

    void FitTick(object sender,EventArgs e) {
        if(!IsHandleCreated || IsDisposed) return;
        if(readyLayout && viewport.Size!=ClientSize) Arrange();
        if(Parent!=null) return;
        var h=Handle;var p=GetParent(h);if(p==IntPtr.Zero) return;
        uint own,other;GetWindowThreadProcessId(h,out own);GetWindowThreadProcessId(p,out other);if(own!=other) return;
        var cn=new System.Text.StringBuilder(256);GetClassName(p,cn,256);
        if(cn.ToString().IndexOf("Parking",StringComparison.OrdinalIgnoreCase)>=0) return;
        Rect r,ours;
        if(!GetClientRect(p,out r) || !GetClientRect(h,out ours) || r.R<=0 || r.B<=0 || (r.R==ours.R && r.B==ours.B)) return;
        SetWindowPos(h,IntPtr.Zero,0,0,r.R,r.B,0x0004|0x0010|0x0200);
        Arrange();
    }

    void Settle() {
        if(!readyLayout || !IsHandleCreated || IsDisposed || Disposing || settleQueued) return;
        settleQueued=true;
        try { BeginInvoke((Action)delegate{settleQueued=false;if(!IsDisposed && !Disposing) Arrange();}); }
        catch(InvalidOperationException){settleQueued=false;}
    }

    internal void Arrange() {
        if(!readyLayout || arranging || IsDisposed) return;
        arranging=true;
        try {
            int hostW=ClientSize.Width, hostH=ClientSize.Height;
            if(viewport.Bounds!=new Rectangle(0,0,hostW,hostH)) viewport.SetBounds(0,0,hostW,hostH);
            if(hostW<1 || hostH<1) return;
            int minW=S(316), totalH=S(568);
            int w=hostW-(totalH>hostH?SystemInformation.VerticalScrollBarWidth:0);
            w=Math.Max(minW,w);
            int pad=S(12), cardW=w-2*pad, innerPad=S(12), innerW=cardW-2*innerPad, gap=S(8);

            // Header row
            int hY=S(8), hH=S(26);
            int helpW=S(38), langW=S(48), miniW=S(56);
            int rightX=w-pad-helpW;
            helpBtn.SetBounds(rightX,hY,helpW,hH);
            rightX-=S(6)+langW;
            language.SetBounds(rightX,hY,langW,hH);
            rightX-=S(6)+miniW;
            miniBtn.SetBounds(rightX,hY,miniW,hH);
            titleLbl.SetBounds(pad,hY,Math.Max(S(60),rightX-pad-S(6)),hH);

            // Card 1: Paint
            int c1Y=S(42), c1H=S(216);
            cardPaint.SetBounds(pad,c1Y,cardW,c1H);
            selBanner.SetBounds(innerPad,S(10),innerW,S(28));
            int swGap=S(7);
            int swW=(innerW-3*swGap)/4;
            int swY=S(46), swH=S(36);
            for(int i=0;i<4;i++) {
                int bw=(i==3)?(innerW-3*(swW+swGap)):swW;
                presets[i].SetBounds(innerPad+i*(swW+swGap),swY,bw,swH);
            }
            customCaption.SetBounds(innerPad,S(89),innerW,S(18));
            int rY=S(110), rH=S(34);
            for(int i=0;i<4;i++) {
                int bw=(i==3)?(innerW-3*(swW+swGap)):swW;
                recent[i].SetBounds(innerPad+i*(swW+swGap),rY,bw,rH);
            }
            int halfW=(innerW-gap)/2;
            customRgbBtn.SetBounds(innerPad,S(152),halfW,S(32));
            restoreSelBtn.SetBounds(innerPad+halfW+gap,S(152),innerW-halfW-gap,S(32));
            clear.SetBounds(innerPad,S(189),innerW,S(22));

            // Card 2: Scheme & Legend
            int c2Y=c1Y+c1H+S(8), c2H=S(54);
            cardScheme.SetBounds(pad,c2Y,cardW,c2H);
            int smW=S(60), lgW=S(60);
            int schW=Math.Max(S(110),innerW-smW-lgW-2*gap);
            schemeButton.SetBounds(innerPad,S(10),schW,S(34));
            namesBtn.SetBounds(innerPad+schW+gap,S(10),smW,S(34));
            legendBtn.SetBounds(innerPad+schW+gap+smW+gap,S(10),innerW-schW-smW-2*gap,S(34));

            // Card 3: Batch group actions
            int c3Y=c2Y+c2H+S(8), c3H=S(152);
            cardGroup.SetBounds(pad,c3Y,cardW,c3H);
            int maintW=S(120);
            maintBtn.SetBounds(cardW-innerPad-maintW,S(8),maintW,S(26));
            groupHeader.SetBounds(innerPad,S(10),Math.Max(S(80),cardW-2*innerPad-maintW-S(6)),S(22));
            groups.SetBounds(innerPad,S(40),innerW,S(26));
            groupButtons[0].SetBounds(innerPad,S(73),halfW,S(32));
            groupButtons[1].SetBounds(innerPad+halfW+gap,S(73),innerW-halfW-gap,S(32));
            groupButtons[2].SetBounds(innerPad,S(111),halfW,S(32));
            groupButtons[3].SetBounds(innerPad+halfW+gap,S(111),innerW-halfW-gap,S(32));

            // Footer: Undo/Redo + Optional Gentle Update Bar + Status
            int fY=c3Y+c3H+S(8);
            int fHalf=(cardW-gap)/2;
            undoBtn.SetBounds(pad,fY,fHalf,S(32));
            redoBtn.SetBounds(pad+fHalf+gap,fY,cardW-fHalf-gap,S(32));
            int nextY=fY+S(37);
            if(updateBar.Visible) {
                int ubH=S(30);
                updateBar.SetBounds(pad,nextY,cardW,ubH);
                int closeW=S(22), viewW=S(66);
                updateCloseBtn.SetBounds(cardW-closeW-S(4),S(3),closeW,ubH-S(6));
                updateViewBtn.SetBounds(cardW-closeW-viewW-S(8),S(3),viewW,ubH-S(6));
                updateLbl.SetBounds(S(8),0,Math.Max(S(60),cardW-closeW-viewW-S(20)),ubH);
                nextY+=ubH+S(4);
            }
            status.SetBounds(pad+S(2),nextY,cardW-S(4),S(40));

            int contentH=nextY+S(45);
            Size sz=new Size(w,Math.Max(contentH,hostH));
            if(page.Size!=sz) page.Size=sz;
            if(viewport.AutoScrollMinSize!=new Size(w,contentH)) viewport.AutoScrollMinSize=new Size(w,contentH);
            viewport.PerformLayout();
        } finally { arranging=false; }
    }

    Autodesk.Navisworks.Api.DocumentParts.DocumentSelectionSets watched;
    Autodesk.Navisworks.Api.Document watchedDoc;
    bool pending, selPending, countsDirty=true;
    System.Collections.Generic.SortedDictionary<string,int> counts;
    void RefreshAll() {
        EnsureGroups();
        UpdateSelectionBanner();
    }
    void EnsureGroups() {
        if(countsDirty) RefreshGroups();
    }
    void WatchDocument(object sender,EventArgs args) {
        if(watched!=null) watched.Changed-=SetsChanged;
        if(watchedDoc!=null && !watchedDoc.IsDisposed) watchedDoc.CurrentSelection.Changed-=SelectionChanged;
        watchedDoc=App.ActiveDocument;
        watched=watchedDoc==null?null:watchedDoc.SelectionSets;
        if(watched!=null) watched.Changed+=SetsChanged;
        if(watchedDoc!=null) watchedDoc.CurrentSelection.Changed+=SelectionChanged;
        SetsChanged(sender,args);
        UpdateSelectionBanner();
    }
    void SelectionChanged(object sender,EventArgs args) {
        if(selPending || !IsHandleCreated || IsDisposed) return;
        selPending=true;
        BeginInvoke(new Action(()=>{
            selPending=false;
            if(!IsDisposed) UpdateSelectionBanner();
        }));
    }
    void UpdateSelectionBanner() {
        var doc=App.ActiveDocument;
        if(doc==null || doc.Models.Count==0) {
            selBanner.BackColor=IdleBg;selBanner.ForeColor=TextMuted;
            selBanner.Text=T("请先在 Navisworks 中打开模型","Open a model in Navisworks first");
            return;
        }
        var info=RobinColor.Paint.SelectedSummary(doc,2000);
        if(info.RawSelected==0) {
            selBanner.BackColor=IdleBg;selBanner.ForeColor=TextSecondary;
            selBanner.Text=T("① 先在模型或选择树选对象 → ② 点下方色块","① Select items in model → ② Click a swatch");
        } else if(info.GeometryCount==0) {
            selBanner.BackColor=WarnBg;selBanner.ForeColor=WarnFg;
            selBanner.Text=T("当前选中项不含几何体，请改选管线或设备","Selection has no geometry; pick pipes or parts");
        } else {
            selBanner.BackColor=ReadyBg;selBanner.ForeColor=ReadyFg;
            string cnt=info.Capped?(info.GeometryCount.ToString("N0")+"+"):info.GeometryCount.ToString("N0");
            selBanner.Text=T("已选 "+cnt+" 个几何体 · ② 点击下方色块着色",cnt+" geometry item(s) selected · ② Click a swatch");
        }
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
        if(prefs.RecoveredFromCorrupt)
            SetStatus(T("检测到旧配置损坏，已自动备份并重建默认方案。","Corrupt config backed up; defaults restored."),true);
        else
            SetStatus(T("支持侧边停靠或自由浮动；点右上角「?」看 3 步速查。","Dockable or floating; click '?' for Quick Guide."));
        UpdateMaintenanceStyle();
        UpdateSelectionBanner();
        ShowColors();
    }
    void UpdateMaintenanceStyle() {
        if(hasMaintenanceAlert) {
            maintBtn.Text=T("⚠ 维护核对 ▾","⚠ Check ▾");
            maintBtn.BackColor=WarnBg;
            maintBtn.ForeColor=WarnFg;
            maintBtn.FlatAppearance.BorderColor=WarnBorder;
        } else {
            maintBtn.Text=T("交接与维护 ▾","Maintenance ▾");
            maintBtn.BackColor=BgCanvas;
            maintBtn.ForeColor=TextSecondary;
            maintBtn.FlatAppearance.BorderColor=BorderNeutral;
        }
    }
    void ToggleLanguage() {
        prefs.English=!prefs.English;
        UpdateLanguage();
        SaveSettings();
        RefreshGroups();
    }
    protected override void Dispose(bool disposing) {
        if(disposing && !IsDisposed) {
            try { updateCts.Cancel(); updateCts.Dispose(); } catch {}
            fitHost.Stop();fitHost.Dispose();
            App.ActiveDocumentChanged-=WatchDocument;
            if(watched!=null) watched.Changed-=SetsChanged;
            if(watchedDoc!=null && !watchedDoc.IsDisposed) watchedDoc.CurrentSelection.Changed-=SelectionChanged;
            if(miniWindow!=null && !miniWindow.IsDisposed) { miniWindow.CloseCleanly(); miniWindow.Dispose(); }
            if(legend!=null && !legend.IsDisposed) { legend.Close(); legend.Dispose(); }
            picker.Dispose();tips.Dispose();menu.Dispose();maintMenu.Dispose();
            boldFont.Dispose();smallFont.Dispose();
        }
        base.Dispose(disposing);
    }
    void Run(Action action,bool model=true) {
        try {
            if(model && (App.ActiveDocument==null || App.ActiveDocument.Models.Count==0)) {
                SetStatus(T("请先打开模型。","Open a model first."),true);return;
            }
            action();
        } catch(Exception ex){MessageBox.Show(DialogOwner,ex.Message,"EasyColor "+Version,MessageBoxButtons.OK,MessageBoxIcon.Warning);}
    }
    string Filter { get { return groups.SelectedIndex>0 && groups.SelectedIndex-1<keys.Length ? keys[groups.SelectedIndex-1] : null; } }
    void RefreshGroups() {
        var keep=Filter;
        bool waiting=groups.Items.Count>0 && groups.SelectedIndex<0;
        var doc=App.ActiveDocument;
        if(countsDirty || counts==null) {counts=RobinColor.Paint.GroupCounts(doc);countsDirty=false;}
        var saved=RobinColor.Paint.Summary(doc);
        string integrity=RobinColor.Paint.CheckSetIntegrity(doc,prefs.English);
        bool differs=RobinColor.Paint.Differs(doc,counts,saved);
        hasMaintenanceAlert=differs || integrity!=null;
        UpdateMaintenanceStyle();
        if(integrity!=null) SetStatus(integrity,true);
        else if(differs) SetStatus(T("集合与内置记录数量不符，请点「⚠ 维护核对 ▾ → 模型内置记录」。","Set counts differ from records. Open Check -> Records."),true);
        var rows=counts.ToArray();
        groups.Items.Clear();
        keys=rows.Select(g=>g.Key).ToArray();
        groups.Items.Add(T("全部已着色","All colored")+"  ·  "+rows.Sum(g=>g.Value).ToString("N0"));
        foreach(var g in rows) {
            string name=LabelFor(g.Key);
            groups.Items.Add((name==g.Key.Substring(1)?"":name+"   ")+g.Key+"  ·  "+g.Value.ToString("N0"));
        }
        int match=Array.IndexOf(keys,keep);
        groups.SelectedIndex=waiting || (keep!=null && match<0) ? -1 : match+1;
        bool hasColored=rows.Length>0;
        groups.Enabled=hasColored;
        foreach(var b in groupButtons) b.Enabled=hasColored;
        if(keep!=null && match<0 && hasColored) SetStatus(T("原色组已清空，请重新选择颜色组。","Previous group cleared. Choose another group."));
        if(legend!=null && !legend.IsDisposed) DrawLegend(rows.Select(g=>g.Value).ToArray());
    }
    void Finish(int count,string hex) {
        if(count==0) SetStatus(T("没有需要修改的几何体。","No changes needed."));
        else SetStatus((hex==null?T("已恢复原色","Restored"):LabelFor(hex)+" ("+hex+")")+"  ·  "+count.ToString("N0")+T(" 个几何体"," geometry items"),false,true);
        countsDirty=true; RefreshGroups(); UpdateSelectionBanner();
    }
    void Apply(string hex) {
        var d=App.ActiveDocument;
        var items=RobinColor.Paint.Selected(d);
        if(items.Count==0){SetStatus(T("请先在模型或选择树中选择含几何体的对象。","Select items with geometry first."),true);return;}
        int count=new Paint(d,prefs.English).Change(items,hex,clear.Checked,prefs.Labels);
        Finish(count,hex);
        if(count>0 && hex!=null && !Presets.Contains(hex)) Remember(hex);
    }
    internal void SelectColorGroup(string hex) {
        Run(()=>{
            EnsureGroups();
            var d=App.ActiveDocument;
            var list=RobinColor.Paint.Members(d,hex);
            if(list.Count==0){SetStatus(T("该组没有已着色的几何体。","No colored items in this group."));RefreshGroups();return;}
            using(var t=d.BeginTransaction(T("EasyColor 选中颜色组","EasyColor Select group"))){d.CurrentSelection.CopyFrom(list);t.Commit();}
            int idx=hex==null?0:Array.IndexOf(keys,hex)+1;
            if(idx>=0 && idx<groups.Items.Count) groups.SelectedIndex=idx;
            SetStatus(T("已选中 ","Selected ")+(hex==null?T("全部已着色","All colored"):LabelFor(hex))+" · "+list.Count.ToString("N0")+T(" 个几何体。"," geometry items."),false,true);
            UpdateSelectionBanner();
        });
    }
    internal void Records() {
        var d=App.ActiveDocument;
        var saved=RobinColor.Paint.Summary(d);
        var live=RobinColor.Paint.GroupCounts(d);
        bool mismatch=RobinColor.Paint.Differs(d,live,saved);
        RobinColor.Paint.RestoreReport report=null;
        if(saved.Count>0 && (mismatch || saved.Values.Sum()<=25000)) {
            try { report=RobinColor.Paint.InspectRecords(d,prefs.English); } catch {}
        }
        bool canPartial=report!=null && report.Issues>0 && report.Matched>0;
        int extraH=canPartial?54:0;
        using(var box=Dialog(T("模型内置记录","Embedded records"),318+extraH)) {
            box.Controls.Add(new Label{Left=14,Top=10,Width=330,ForeColor=TextSecondary,
                Text=T("色号 / 名称                     集合数量  /  记录数量","RGB / Name                      Set  /  Recorded")});
            var lines=new ListBox{Left=14,Top=34,Width=330,Height=110,IntegralHeight=false,BorderStyle=BorderStyle.FixedSingle};
            foreach(var hex in live.Keys.Union(saved.Keys).OrderBy(k=>k)) {
                int lv=live.ContainsKey(hex)?live[hex]:0;
                int sv=saved.ContainsKey(hex)?saved[hex]:0;
                string mark=lv==sv?"":"  ⚠";
                string lbl=LabelFor(hex);
                string title=lbl==hex.Substring(1)?hex:(hex+" ("+lbl+")");
                lines.Items.Add(string.Format("{0,-22} {1,6}  /  {2,-6}{3}",title,lv,sv,mark));
            }
            if(lines.Items.Count==0) lines.Items.Add(T("（当前模型尚无着色集合与内置记录）","(No color sets or embedded records yet)"));
            box.Controls.Add(lines);
            string note;
            if(saved.Count==0)
                note=T("尚无内置记录。若当前集合完整，点「建立记录」并保存 NWD，传给同事后即可防止集合丢失。","No records yet. Click Create from intact sets, then save the NWD so sets survive handover.");
            else if(report!=null && report.Issues>0)
                note=report.Brief(prefs.English)+"\n"+(report.Samples.Count>0?string.Join("\n",report.Samples.Take(2)):"");
            else if(mismatch)
                note=T("集合与内置记录数量不符。若集合缺失，请点「恢复集合」；仅在确认当前集合最准确时点「更新记录」。","Counts differ. Click Restore sets if sets are missing. Update records only if current sets are complete.");
            else
                note=T("数量一致。使用本插件着色时会自动更新记录；恢复集合不会重新涂色或改变隐藏状态。","Counts match. Painting updates records automatically. Restoring sets does not repaint or change visibility.");
            var noteLbl=new Label{Left=14,Top=152,Width=330,Height=76+extraH,ForeColor=(mismatch||(report!=null&&report.Issues>0))?WarnFg:TextSecondary,Text=note};
            box.Controls.Add(noteLbl);
            int btnY=236+extraH;
            var write=(Button)box.AcceptButton;
            write.Text=saved.Count==0?T("建立记录","Create"):T("更新记录","Update");
            write.SetBounds(14,btnY,102,32);
            write.Enabled=live.Count>0;
            if(saved.Count>0 || !write.Enabled) {
                write.BackColor=write.Enabled?Color.White:Color.FromArgb(241,245,249);
                write.ForeColor=write.Enabled?TextPrimary:TextMuted;
                write.FlatAppearance.BorderSize=1;
                write.FlatAppearance.BorderColor=BorderNeutral;
            }
            var restore=new Button{Text=canPartial?T("仅恢复匹配项","Restore valid"):T("恢复集合","Restore sets"),
                DialogResult=DialogResult.Retry,Enabled=saved.Count>0 && (!canPartial || report.Matched>0),
                FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};
            if(restore.Enabled) {
                restore.BackColor=AccentBlue;restore.ForeColor=Color.White;restore.FlatAppearance.BorderSize=0;
            } else {
                restore.BackColor=Color.FromArgb(241,245,249);restore.ForeColor=TextMuted;restore.FlatAppearance.BorderSize=1;restore.FlatAppearance.BorderColor=BorderNeutral;
            }
            restore.SetBounds(122,btnY,126,32);
            box.Controls.Add(restore);
            var cancel=(Button)box.CancelButton;
            cancel.Text=T("关闭","Close");
            cancel.SetBounds(254,btnY,90,32);
            box.AcceptButton=null;
            box.Scale(new SizeF(scale,scale));
            var choice=box.ShowDialog(DialogOwner);
            if(choice==DialogResult.OK) {
                if(saved.Count>0 && MessageBox.Show(DialogOwner,T("用当前集合覆盖内置记录？缺失成员将不再保留。","Replace records with current sets? Missing members will be lost."),"EasyColor "+Version,MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes) return;
                new Paint(d,prefs.English).SaveRecords();
                SetStatus(T("内置记录已更新，请保存 NWD。","Records updated. Save the NWD."),false,true);
            } else if(choice==DialogResult.Retry) {
                if(canPartial) {
                    var msg=report.Brief(prefs.English)+"\n\n"+T("是否仅安全恢复已通过校验的匹配项，并跳过异常项？不会重新涂色。","Restore only verified matching items and skip mismatched entries? No repainting will occur.");
                    if(MessageBox.Show(DialogOwner,msg,"EasyColor "+Version,MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button1)!=DialogResult.Yes) return;
                }
                int n=RobinColor.Paint.RestoreRecords(d,prefs.English,canPartial);
                SetStatus(T("已恢复集合，共 ","Restored set members: ")+n.ToString("N0")+T(" 个几何体。"," geometry items."),false,true);
            } else return;
            countsDirty=true;RefreshGroups();
        }
    }
    internal void Recover() {
        EnsureGroups();
        var d=App.ActiveDocument;
        string hex=Filter;
        if(hex==null) {
            using(var choose=new ColorDialog{FullOpen=true,Color=Color.Lime}) {
                if(choose.ShowDialog(DialogOwner)!=DialogResult.OK) return;
                hex="#"+(choose.Color.ToArgb()&0xffffff).ToString("X6");
            }
        }
        var found=ScanDialog(d,hex);
        if(found==null) {SetStatus(T("集合未改动。","Sets unchanged."));return;}
        Finish(new Paint(d,prefs.English).Include(found,hex,prefs.Labels),hex);
        int idx=Array.IndexOf(keys,hex);
        if(idx>=0) groups.SelectedIndex=idx+1;
    }
    internal System.Collections.Generic.List<Autodesk.Navisworks.Api.ModelItem> ScanDialog(Autodesk.Navisworks.Api.Document d,string hex) {
        using(var dialog=Dialog(T("补齐集合 · ","Find missing · ")+hex,210))
        using(var timer=new Timer{Interval=1}) {
            var scope=new CheckBox{Left=16,Top=14,Width=326,Height=26,Text=T("仅扫描当前选中项及其子项（推荐，大模型更快）","Only selected items and descendants (faster)")};
            scope.Checked=scope.Enabled=d.CurrentSelection.SelectedItems.Count>0;
            var info=new Label{Left=16,Top=48,Width=326,Height=104,ForeColor=TextSecondary};
            Action explain=()=>info.Text=(scope.Checked?T("当前选区","Selection"):T("全模型（大模型可能需要数分钟）","Entire model (may take minutes)"))+
                T("：扫描永久色与该色号一致、但未登记到集合的几何体（含原生同色与隐藏对象）。扫描完成后经你确认才写入集合。"," — scans permanent RGB matches not yet in any set (includes native & hidden). Confirm before adding.");
            scope.CheckedChanged+=delegate{explain();};
            explain();
            dialog.Controls.AddRange(new Control[]{scope,info});
            var start=(Button)dialog.AcceptButton;
            start.Text=T("开始扫描","Scan");
            start.DialogResult=DialogResult.None;
            dialog.AcceptButton=null;
            dialog.Scale(new SizeF(scale,scale));
            RobinColor.Paint.Scan scan=null;
            Exception error=null;
            start.Click+=delegate {
                if(scan!=null) return;
                start.Enabled=scope.Enabled=false;
                try {scan=new RobinColor.Paint.Scan(d,hex,scope.Checked);timer.Start();}
                catch(Exception ex){error=ex;dialog.Close();}
            };
            timer.Tick+=delegate {
                timer.Stop();
                try {
                    bool more=scan.Step();
                    info.Text=T("已检查节点 ","Nodes checked ")+scan.Visited.ToString("N0")+T("，发现遗漏 "," · Missing ")+scan.Found.Count.ToString("N0");
                    if(more) {timer.Start();return;}
                    if(scan.Found.Count==0) {
                        info.Text+=T("。扫描完成，无需补齐。",". Complete. No matches to add.");
                        ((Button)dialog.CancelButton).Text=T("关闭","Close");
                    } else {
                        info.Text+=T("。扫描完成。点「加入集合」登记（保留当前颜色作为恢复色）。",". Complete. Click Add to register without repainting.");
                        start.Text=T("加入集合","Add");
                        start.DialogResult=DialogResult.OK;
                        start.Enabled=true;
                    }
                } catch(Exception ex){error=ex;dialog.Close();}
            };
            try {
                var answer=dialog.ShowDialog(DialogOwner);
                if(error!=null) throw error;
                return answer==DialogResult.OK?scan.Found:null;
            } finally {timer.Stop();if(scan!=null) scan.Dispose();}
        }
    }
    enum GroupAction { Select,Restore,Hide,Show }
    void Group(GroupAction action) {
        EnsureGroups();
        var d=App.ActiveDocument;
        if(groups.SelectedIndex<0) {SetStatus(T("请先选择颜色组或全部已着色。","Choose a color group or All colored."),true);return;}
        string key=Filter;
        var list=RobinColor.Paint.Members(d,key);
        if(list.Count==0){SetStatus(T("该组没有已着色的几何体。","No colored items in this group."));RefreshGroups();return;}
        if(action==GroupAction.Hide || action==GroupAction.Show) {
            bool hide=action==GroupAction.Hide;
            string label=hide?T("隐藏该组","Hide group"):T("显示该组","Show group");
            using(var t=d.BeginTransaction(RobinColor.Paint.Prefix+label)) {
                d.Models.SetHidden(list,hide);
                if(hide && clear.Checked) d.CurrentSelection.Clear();
                t.Commit();
            }
            SetStatus(label+" · "+(key==null?T("全部已着色","All colored"):LabelFor(key))+" · "+list.Count.ToString("N0"),false,true);
            UpdateSelectionBanner();
        } else if(action==GroupAction.Restore) Finish(new Paint(d,prefs.English).Change(list,null,clear.Checked),null);
        else {
            using(var t=d.BeginTransaction(T("EasyColor 选中颜色组","EasyColor Select group"))){d.CurrentSelection.CopyFrom(list);t.Commit();}
            SetStatus(T("已选中 ","Selected ")+list.Count.ToString("N0")+T(" 个几何体。"," geometry items."),false,true);
            UpdateSelectionBanner();
        }
    }
    static bool IsSelectionUndo(string name) {
        return name=="选择" || name=="選取" || name=="选择项" || name=="取消选择" || name=="取消选取" ||
            name=="Select" || name=="Selection" || name=="Deselect" || name=="Clear Selection" || name=="Select None" ||
            name=="EasyColor 选中颜色组" || name=="EasyColor Select group";
    }
    void History(bool redo) {
        var d=App.ActiveDocument;
        int skipped=0;
        string name;
        while(true) {
            name=redo?d.NextRedo:d.NextUndo;
            if(!IsSelectionUndo(name)) break;
            if(redo)d.Redo();else d.Undo();
            skipped++;
        }
        if(name==null || !name.StartsWith(RobinColor.Paint.Prefix,StringComparison.Ordinal)) {
            while(skipped-->0) {if(redo)d.Undo();else d.Redo();}
            SetStatus(T("没有可连续操作的着色记录。其他编辑请使用 Navisworks 自带撤销。","No adjacent color edit. Use Navisworks Undo/Redo for other edits."));return;
        }
        if(redo)d.Redo();else d.Undo();
        SetStatus((redo?T("已重做  ","Redone  "):T("已撤销  ","Undone  "))+name,false,true);
        countsDirty=true; RefreshGroups(); UpdateSelectionBanner();
    }
}
}
