// SPDX-License-Identifier: GPL-3.0-only
// Copyright (c) 2026-2027 Robin (https://github.com/1164origami/EasyColor)

using System;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;

namespace RobinColor {
internal partial class Palette {
    internal Form LegendWindow { get { return legend; } }
    Form legend;
    internal readonly ContextMenuStrip menu=new ContextMenuStrip();
    internal readonly ContextMenuStrip maintMenu=new ContextMenuStrip();
    string SchemeName(string name) {return name=="Default"?T("默认方案","Default"):name;}
    string SchemeTitle { get {return prefs.Index<0?T("未命名","Untitled"):SchemeName(prefs.Names[prefs.Index]);} }
    void MaintenanceMenu() {
        while(maintMenu.Items.Count>0) maintMenu.Items[0].Dispose();
        string recLabel=hasMaintenanceAlert
            ?T("⚠ 模型内置记录（数量不符，点击核对）…","⚠ Embedded records (mismatch — check)…")
            :T("模型内置记录（跨电脑交接防丢）…","Embedded records (handover backup)…");
        var recItem=new ToolStripMenuItem(recLabel);
        if(hasMaintenanceAlert) recItem.ForeColor=WarnFg;
        recItem.Click+=delegate{Run(Records);};
        maintMenu.Items.Add(recItem);
        var scanItem=new ToolStripMenuItem(T("补齐遗漏集合（扫描同色几何体）…","Find missing items (scan permanent RGB)…"));
        scanItem.Click+=delegate{Run(Recover);};
        maintMenu.Items.Add(scanItem);
        maintMenu.Show(maintBtn,0,maintBtn.Height);
    }
    void SchemeMenu() {
        while(menu.Items.Count>0) menu.Items[0].Dispose();
        var names=prefs.Names;
        foreach(int i in prefs.MenuOrder()) {
            if(names[i]=="Default" && menu.Items.Count>0) menu.Items.Add(new ToolStripSeparator());
            int slot=i;
            string title=SchemeName(names[i]);
            var item=new ToolStripMenuItem(title.Replace("&","&&")){Checked=i==prefs.Index};
            item.Click+=delegate{Run(()=>SwitchScheme(slot),false);};
            menu.Items.Add(item);
        }
        if(names.Length>0) {
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(T("删除方案…","Delete scheme…"),null,delegate{Run(DeleteScheme,false);});
        }
        menu.Items.Add(T("另存为新方案…","Save as new scheme…"),null,delegate{Run(SaveAs,false);});
        menu.Show(schemeButton,0,schemeButton.Height);
    }
    void DeleteScheme() {
        using(var d=Dialog(T("删除方案","Delete scheme"),162)) {
            var order=prefs.MenuOrder().ToArray();
            var names=prefs.Names;
            var list=new ComboBox{Left=16,Top=14,Width=326,DropDownStyle=ComboBoxStyle.DropDownList};
            list.Items.AddRange(order.Select(i=>SchemeName(names[i])).ToArray());
            list.SelectedIndex=Math.Max(0,Array.IndexOf(order,prefs.Index));
            d.Controls.Add(list);
            d.Controls.Add(new Label{Left=16,Top=52,Width=326,Height=58,ForeColor=TextSecondary,
                Text=T("仅删除本机方案，无法撤销。模型中的颜色、集合和隐藏状态保持不变。","Permanently remove this local scheme. Model colors, sets and visibility stay unchanged.")});
            ((Button)d.AcceptButton).Text=T("删除","Delete");
            d.AcceptButton=d.CancelButton;
            d.Scale(new SizeF(scale,scale));
            if(d.ShowDialog(DialogOwner)!=DialogResult.OK) return;
            prefs.Delete(order[list.SelectedIndex]);
            picker.Color=prefs.Colors.Length>0?ColorTranslator.FromHtml(prefs.Colors[0]):Color.Orange;
            ShowColors();
            RefreshGroups();
            SetStatus(T("已删除方案 · ","Deleted · ")+list.Text);
        }
    }
    void SwitchScheme(int slot) {
        int previous=prefs.Index;
        prefs.Switch(slot);
        try {
            var names=Presets.Union(prefs.Labels.Keys).ToDictionary(k=>k,k=>prefs.Labels.ContainsKey(k)?prefs.Labels[k]:"");
            RobinColor.Paint.Rename(Autodesk.Navisworks.Api.Application.ActiveDocument,names);
        } catch {
            prefs.Switch(previous);
            throw;
        }
        picker.Color=prefs.Colors.Length>0?ColorTranslator.FromHtml(prefs.Colors[0]):Color.Orange;
        SetStatus(T("已切换方案 · ","Scheme · ")+SchemeTitle,false,true);
        SaveSettings();
        RefreshGroups();
    }
    Form Dialog(string title,int height) {
        var dialog=new Form{Text=title,AutoScaleMode=AutoScaleMode.None,ClientSize=new Size(358,height),
            Font=Font,BackColor=BgCanvas,FormBorderStyle=FormBorderStyle.FixedToolWindow,ShowInTaskbar=false,StartPosition=FormStartPosition.CenterParent};
        var ok=new Button{Text=T("保存","Save"),DialogResult=DialogResult.OK,FlatStyle=FlatStyle.Flat,BackColor=AccentBlue,ForeColor=Color.White,Cursor=Cursors.Hand};
        ok.FlatAppearance.BorderSize=0;
        var cancel=new Button{Text=T("取消","Cancel"),DialogResult=DialogResult.Cancel,FlatStyle=FlatStyle.Flat,BackColor=Color.White,ForeColor=TextPrimary,Cursor=Cursors.Hand};
        cancel.FlatAppearance.BorderColor=BorderNeutral;
        ok.SetBounds(166,height-44,86,32);
        cancel.SetBounds(258,height-44,86,32);
        dialog.Controls.AddRange(new Control[]{ok,cancel});
        dialog.AcceptButton=ok;
        dialog.CancelButton=cancel;
        return dialog;
    }
    internal void PresentUpdateBannerForTest(ReleaseInfo info) {
        pendingUpdate=info;
        if(info!=null && Updater.IsNewer(info.ParsedVersion,Version) && !string.Equals(prefs.SkippedVersion,info.VersionText,StringComparison.OrdinalIgnoreCase)) {
            updateLbl.Text=T("↑ 发现新版本 v"+info.VersionText,"↑ Update v"+info.VersionText+" available");
            updateBar.Visible=true;
            Arrange();
        } else {
            updateBar.Visible=false;
            Arrange();
        }
    }
    static Panel MakeGitHubCard(int x,int y,int w,string repoName,string url,Font titleFont,Font linkFont,Color textColor,Color borderColor) {
        var card=new CardPanel{Left=x,Top=y,Width=w,Height=54,BorderColor=borderColor};
        var iconBox=new PictureBox{Left=12,Top=13,Width=28,Height=28,BackColor=Color.Transparent,Cursor=Cursors.Hand};
        iconBox.Paint+=(s,e)=>{
            var g=e.Graphics;
            g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            float sz=Math.Min(iconBox.Width,iconBox.Height)-2f;
            float ox=(iconBox.Width-sz)/2f, oy=(iconBox.Height-sz)/2f;
            using(var dark=new SolidBrush(Color.FromArgb(36,41,47)))
                g.FillEllipse(dark,ox,oy,sz,sz);
            // Crisp white Octocat silhouette inside the dark GitHub badge
            using(var white=new SolidBrush(Color.White)) {
                g.FillEllipse(white,ox+sz*0.23f,oy+sz*0.27f,sz*0.54f,sz*0.42f);
                g.FillPolygon(white,new[]{new PointF(ox+sz*0.25f,oy+sz*0.40f),new PointF(ox+sz*0.29f,oy+sz*0.18f),new PointF(ox+sz*0.43f,oy+sz*0.29f)});
                g.FillPolygon(white,new[]{new PointF(ox+sz*0.75f,oy+sz*0.40f),new PointF(ox+sz*0.71f,oy+sz*0.18f),new PointF(ox+sz*0.57f,oy+sz*0.29f)});
                g.FillRectangle(white,ox+sz*0.37f,oy+sz*0.64f,sz*0.26f,sz*0.31f);
                using(var tail=new Pen(Color.White,Math.Max(1.6f,sz*0.09f)){StartCap=System.Drawing.Drawing2D.LineCap.Round,EndCap=System.Drawing.Drawing2D.LineCap.Round})
                    g.DrawBezier(tail,ox+sz*0.38f,oy+sz*0.77f,ox+sz*0.25f,oy+sz*0.79f,ox+sz*0.23f,oy+sz*0.68f,ox+sz*0.17f,oy+sz*0.69f);
            }
        };
        Action openRepo=()=>{ try { System.Diagnostics.Process.Start(url); } catch {} };
        iconBox.Click+=delegate{openRepo();};
        var nameLbl=new Label{Left=48,Top=7,Width=w-58,Height=18,Font=titleFont,ForeColor=textColor,BackColor=Color.Transparent,Text="GitHub · "+repoName,Cursor=Cursors.Hand,UseMnemonic=false};
        nameLbl.Click+=delegate{openRepo();};
        var link=new LinkLabel{Left=48,Top=27,Width=w-58,Height=18,Font=linkFont,BackColor=Color.Transparent,Text=url,
            LinkColor=Color.FromArgb(37,99,235),ActiveLinkColor=Color.FromArgb(29,78,216),VisitedLinkColor=Color.FromArgb(37,99,235),
            LinkBehavior=LinkBehavior.AlwaysUnderline,AutoEllipsis=true};
        link.LinkClicked+=delegate{openRepo();};
        card.Controls.AddRange(new Control[]{iconBox,nameLbl,link});
        return card;
    }
    async void TriggerSilentUpdateCheck() {
        if(updateCheckedOnce || !prefs.AutoCheckUpdates) return;
        updateCheckedOnce=true;
        if(DateTime.UtcNow.Ticks-prefs.LastUpdateCheckTicks<TimeSpan.FromHours(6).Ticks) return;
        try {
            var info=await Updater.FetchLatestAsync(updateCts.Token,prefs.CustomMirror);
            if(IsDisposed || info==null) return;
            prefs.LastUpdateCheckTicks=DateTime.UtcNow.Ticks;
            try { prefs.Save(); } catch {}
            PresentUpdateBannerForTest(info);
        } catch {}
    }
    void CheckUpdateManually() {
        SetStatus(T("正在通过 GitHub / 国内镜像通道检查更新…","Checking GitHub / mirror channels for updates…"));
        System.Threading.Tasks.Task.Run(()=>Updater.FetchLatestAsync(updateCts.Token,prefs.CustomMirror)).ContinueWith(t=>{
            if(IsDisposed || !IsHandleCreated) return;
            BeginInvoke(new Action(()=>{
                if(IsDisposed) return;
                if(t.IsFaulted || t.IsCanceled || t.Result==null) {
                    MessageBox.Show(DialogOwner,
                        T("暂时无法连接到 GitHub 或内置加速通道，请检查网络后重试。\n你也可以手动访问："+Updater.ReleasesPage,
                          "Could not reach GitHub or mirror channels right now. Visit:\n"+Updater.ReleasesPage),
                        "EasyColor "+Version,MessageBoxButtons.OK,MessageBoxIcon.Information);
                    return;
                }
                var info=t.Result;
                prefs.LastUpdateCheckTicks=DateTime.UtcNow.Ticks;
                try { prefs.Save(); } catch {}
                if(Updater.IsNewer(info.ParsedVersion,Version)) {
                    pendingUpdate=info;
                    updateLbl.Text=T("↑ 发现新版本 v"+info.VersionText,"↑ Update v"+info.VersionText+" available");
                    updateBar.Visible=true;
                    Arrange();
                    ShowUpdateDialog(info);
                } else {
                    MessageBox.Show(DialogOwner,
                        T("当前已是最新版本：EasyColor v"+Version+"（通道："+info.SourceChannel+"，最新：v"+info.VersionText+"）。",
                          "You are up to date: EasyColor v"+Version+" (via "+info.SourceChannel+", latest: v"+info.VersionText+")."),
                        "EasyColor "+Version,MessageBoxButtons.OK,MessageBoxIcon.Information);
                }
            }));
        });
    }
    internal void ShowUpdateDialog(ReleaseInfo info) {
        using(var d=Dialog(T("发现新版本 · EasyColor v"+info.VersionText,"Update Available · EasyColor v"+info.VersionText),428))
        using(var dlCts=new System.Threading.CancellationTokenSource()) {
            d.ClientSize=new Size(424,428);
            ((Button)d.AcceptButton).Visible=false;
            var later=(Button)d.CancelButton;
            later.Text=T("稍后再说","Later");
            later.SetBounds(326,428-44,84,32);

            var header=new Label{Left=16,Top=12,Width=392,Height=24,Font=boldFont,ForeColor=TextPrimary,UseMnemonic=false,
                Text=T("当前：v"+Version+"  →  最新：v"+info.VersionText+"  （来源："+info.SourceChannel+"）","Current: v"+Version+"  →  Latest: v"+info.VersionText+" ("+info.SourceChannel+")")};
            d.Controls.Add(header);

            var notesBox=new TextBox{Left=16,Top=40,Width=392,Height=162,Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,
                BackColor=Color.White,ForeColor=TextPrimary,BorderStyle=BorderStyle.FixedSingle,
                Text=string.IsNullOrWhiteSpace(info.Notes)?T("（该版本未填写更新说明，可点下方发布页查看）","(No release notes provided.)"):info.Notes.Replace("\r\n","\n").Replace("\n","\r\n")};
            d.Controls.Add(notesBox);

            var autoChk=new CheckBox{Left=16,Top=210,Width=392,Height=24,Checked=prefs.AutoCheckUpdates,ForeColor=TextSecondary,
                Text=T("启动时后台静默检查更新（绝不弹窗，不强制更新）","Silently check for updates on startup (never pops up)")};
            autoChk.CheckedChanged+=delegate{prefs.AutoCheckUpdates=autoChk.Checked;SaveSettings();};
            d.Controls.Add(autoChk);

            var mirLbl=new Label{Left=16,Top=242,Width=132,Height=22,ForeColor=TextMuted,Font=smallFont,TextAlign=ContentAlignment.MiddleLeft,
                Text=T("自定义加速前缀（可选）","Custom mirror (optional)")};
            var mirBox=new TextBox{Left=152,Top=240,Width=256,Text=prefs.CustomMirror??"",BorderStyle=BorderStyle.FixedSingle};
            tips.SetToolTip(mirBox,T("留空即可自动轮询 GitHub 与内置中国大陆加速通道；如需指定私人 HTTPS 加速前缀可填如 https://your-mirror.example/","Leave blank for automatic GitHub + China mirror fallback; optional HTTPS prefix"));
            mirBox.Leave+=delegate{prefs.CustomMirror=mirBox.Text.Trim();SaveSettings();};
            d.Controls.AddRange(new Control[]{mirLbl,mirBox});

            var dlStatus=new Label{Left=16,Top=274,Width=392,Height=34,ForeColor=TextSecondary,Font=smallFont,UseMnemonic=false,
                Text=T("直连 GitHub 失败时自动切换国内加速通道并强制 SHA-256 校验防篡改。更新助手会等待你关闭 Manage 后再自动安装。","Falls back to China mirrors with mandatory SHA-256 verification. Waits for you to close Manage.")};
            d.Controls.Add(dlStatus);
            var bar=new ProgressBar{Left=16,Top=316,Width=392,Height=12,Minimum=0,Maximum=100,Visible=false};
            d.Controls.Add(bar);

            var dlBtn=new Button{Text=T("下载并更新","Download & Update"),FlatStyle=FlatStyle.Flat,BackColor=AccentBlue,ForeColor=Color.White,Cursor=Cursors.Hand,
                Enabled=!string.IsNullOrEmpty(info.AssetUrl)};
            dlBtn.FlatAppearance.BorderSize=0;
            dlBtn.SetBounds(16,428-44,116,32);
            d.Controls.Add(dlBtn);

            var openBtn=new Button{Text=T("发布页","GitHub"),FlatStyle=FlatStyle.Flat,BackColor=Color.White,ForeColor=TextPrimary,Cursor=Cursors.Hand};
            openBtn.FlatAppearance.BorderColor=BorderNeutral;
            openBtn.SetBounds(138,428-44,78,32);
            openBtn.Click+=delegate{try{System.Diagnostics.Process.Start(info.HtmlUrl);}catch{}};
            d.Controls.Add(openBtn);

            var skipBtn=new Button{Text=T("忽略此版本","Skip version"),FlatStyle=FlatStyle.Flat,BackColor=Color.White,ForeColor=TextSecondary,Cursor=Cursors.Hand};
            skipBtn.FlatAppearance.BorderColor=BorderNeutral;
            skipBtn.SetBounds(222,428-44,98,32);
            skipBtn.Click+=delegate{
                prefs.SkippedVersion=info.VersionText;
                SaveSettings();
                updateBar.Visible=false;
                Arrange();
                d.Close();
            };
            d.Controls.Add(skipBtn);

            dlBtn.Click+=async delegate {
                prefs.CustomMirror=mirBox.Text.Trim();
                SaveSettings();
                dlBtn.Enabled=skipBtn.Enabled=false;
                bar.Visible=true;bar.Value=0;
                dlStatus.ForeColor=AccentBlue;
                dlStatus.Text=T("正在连接下载通道…","Connecting to download channel…");
                try {
                    string installerDir=await Updater.DownloadAndExtractAsync(info,
                        p=>{ if(!d.IsDisposed && d.IsHandleCreated) d.BeginInvoke(new Action(()=>{if(!bar.IsDisposed) bar.Value=p;})); },
                        route=>{ if(!d.IsDisposed && d.IsHandleCreated) d.BeginInvoke(new Action(()=>{if(!dlStatus.IsDisposed) dlStatus.Text=T("正在通过 "+route+" 下载并校验 SHA-256…","Downloading via "+route+" (SHA-256 verified)…");})); },
                        dlCts.Token,prefs.CustomMirror);
                    if(d.IsDisposed) return;
                    bar.Value=100;
                    dlStatus.ForeColor=ReadyFg;
                    dlStatus.Text=T("下载完成且 SHA-256 校验通过！","Downloaded and SHA-256 verified!");
                    var ans=MessageBox.Show(d,
                        T("EasyColor v"+info.VersionText+" 已下载校验就绪。\n\n是否立即启动「更新助手」？\n启动后，当你正常保存并关闭 Navisworks Manage，助手会自动完成编译安装（绝不强关窗口）。\n\n点「否」则只打开解压目录供你稍后手动运行 Install.cmd。",
                          "EasyColor v"+info.VersionText+" is downloaded & SHA-256 verified.\n\nLaunch the Update Helper now?\nIt waits quietly until you close Navisworks Manage, then installs automatically.\n\nChoose No to open the extracted folder instead."),
                        "EasyColor "+Version,MessageBoxButtons.YesNo,MessageBoxIcon.Information);
                    if(ans==DialogResult.Yes) Updater.LaunchDeferredInstaller(installerDir);
                    else { try { System.Diagnostics.Process.Start("explorer.exe",installerDir); } catch {} }
                    d.Close();
                } catch(OperationCanceledException) {
                } catch(Exception ex) {
                    if(d.IsDisposed) return;
                    dlBtn.Enabled=skipBtn.Enabled=true;
                    bar.Visible=false;
                    dlStatus.ForeColor=WarnFg;
                    dlStatus.Text=T("下载失败：","Download failed: ")+ex.Message;
                }
            };
            d.FormClosing+=delegate{try{dlCts.Cancel();}catch{}};
            d.Scale(new SizeF(scale,scale));
            d.ShowDialog(DialogOwner);
        }
    }
    void ShowHelp() {
        using(var d=Dialog(T("EasyColor "+Version+" · 快速上手","EasyColor "+Version+" · Quick Guide"),560)) {
            d.ClientSize=new Size(394,560);
            ((Button)d.AcceptButton).Visible=false;
            var checkBtn=new Button{Text=T("检查更新","Check updates"),FlatStyle=FlatStyle.Flat,BackColor=Color.White,ForeColor=TextSecondary,Cursor=Cursors.Hand};
            checkBtn.FlatAppearance.BorderColor=BorderNeutral;
            checkBtn.SetBounds(14,560-44,108,32);
            checkBtn.Click+=delegate{d.Close();CheckUpdateManually();};
            d.Controls.Add(checkBtn);
            var close=(Button)d.CancelButton;
            close.Text=T("我知道了","Got it");
            close.SetBounds(280,560-44,100,32);
            close.BackColor=AccentBlue;
            close.ForeColor=Color.White;
            close.FlatAppearance.BorderSize=0;
            d.AcceptButton=close;
            var card=new CardPanel{Left=14,Top=12,Width=366,Height=428};
            d.Controls.Add(card);
            var body=new Label{Left=14,Top=12,Width=338,Height=404,ForeColor=TextPrimary,BackColor=Color.Transparent,UseMnemonic=false};
            body.Text=T(
                "【3 步上手】\n" +
                "1. 在模型、选择树或 EasyFind 中选中管线、阀门或支架。\n" +
                "2. 点击顶部 4 个状态色块（或下方自定义色）立即着色。\n" +
                "3. 在下方「颜色组」下拉选中某组，一键选中、隐藏、显示或恢复原色。\n\n" +
                "【高效技巧】\n" +
                "• 原生停靠：拖动面板标题栏可停靠在侧边、与 EasyFind 合并标签页或自由浮动。\n" +
                "• 切换工程方案：点中间蓝色方案按钮，可在管道安装/试压/整改间切换并自动同步集合名。\n" +
                "• 固定常用色：右键点击第二排自定义色块即可固定/取消固定。\n" +
                "• 置顶小窗：点右上角「小窗」缩为迷你色条，随时点「展开」返回停靠面板。\n" +
                "• 浮动图例：点「图例」可拖到模型旁截图；单击图例任意行直接选中该组。\n\n" +
                "【跨电脑交接】\n" +
                "• 正常保存 NWD 即可保留颜色与内置防丢记录。\n" +
                "• 若「交接与维护」变黄提示数量不符，点「模型内置记录」核对或一键恢复集合。",
                "[3-Step Workflow]\n" +
                "1. Select pipes, valves or supports in the model, Selection Tree or EasyFind.\n" +
                "2. Click any preset or custom swatch to color them immediately.\n" +
                "3. Pick a group below to Select, Hide, Show or Restore the whole color group.\n\n" +
                "[Handy Tips]\n" +
                "• Native docking: drag the pane title to dock, tab alongside EasyFind, or float freely.\n" +
                "• Schemes: click the blue scheme pill to switch engineering presets or save your own.\n" +
                "• Pin custom colors: right-click any second-row swatch to pin/unpin it.\n" +
                "• Mini mode: click 'Mini' for a topmost strip; click 'Expand' to return.\n" +
                "• Interactive legend: drag beside the viewport to screenshot, or click a row to select.\n\n" +
                "[Model Handover]\n" +
                "• Saving the NWD embeds recovery records automatically.\n" +
                "• If 'Check' turns amber, open Embedded Records to inspect and restore missing sets.");
            card.Controls.Add(body);
            var ghCard=MakeGitHubCard(14,448,366,Updater.Repo,Updater.RepoPage,boldFont,smallFont,TextPrimary,Color.FromArgb(220,226,234));
            d.Controls.Add(ghCard);
            d.Scale(new SizeF(scale,scale));
            d.ShowDialog(DialogOwner);
        }
    }
    void SaveAs() {
        using(var d=Dialog(T("另存为新方案","Save as new scheme"),130)) {
            d.Controls.Add(new Label{Text=T("方案名称（后续修改将自动保存到该方案）","Name (future changes save automatically)"),Left=16,Top=14,Width=326,ForeColor=TextSecondary});
            var input=new TextBox{Left=16,Top=42,Width=326,MaxLength=28,TabIndex=0};
            d.Controls.Add(input);
            d.Scale(new SizeF(scale,scale));
            d.Shown+=delegate{input.Focus();};
            while(d.ShowDialog(DialogOwner)==DialogResult.OK) {
                if(input.Text.Trim()!="默认方案" && prefs.CopyAs(input.Text)) {
                    SetStatus(T("已保存新方案 · ","Saved scheme · ")+SchemeTitle,false,true);
                    SaveSettings();
                    RefreshGroups();
                    return;
                }
                MessageBox.Show(DialogOwner,T("请填写未使用的方案名称。","Enter a new, unique scheme name."),"EasyColor "+Version);
            }
        }
    }
    static Label Chip(string hex,int x,int y) {
        return new Label{BackColor=ColorTranslator.FromHtml(hex),BorderStyle=BorderStyle.FixedSingle,
            Left=x,Top=y,Width=18,Height=18};
    }
    void EditNames() {
        EnsureGroups();
        var colors=Presets.Concat(prefs.Colors).Concat(keys).Concat(prefs.Labels.Keys).Distinct().ToArray();
        int height=Math.Min(colors.Length,9)*34+126;
        using(var d=Dialog(T("颜色命名","Color names")+" · "+SchemeTitle,height)) {
            d.Controls.Add(new Label{Text=T("改名同步到当前模型集合，留空恢复默认名称","Edits rename sets in this model; leave blank to reset"),Left=14,Top=10,Width=330,ForeColor=TextSecondary});
            var panel=new Panel{Left=12,Top=34,Width=334,Height=height-118,AutoScroll=true,BackColor=Color.White,BorderStyle=BorderStyle.FixedSingle};
            d.Controls.Add(panel);
            var sync=new CheckBox{Text=T("同时用本方案覆盖模型中所有色组名称","Apply all scheme names to every model set"),
                Left=14,Top=height-78,Width=330,Height=26,ForeColor=TextSecondary};
            d.Controls.Add(sync);
            int y=6;
            foreach(string hex in colors) {
                string value;
                prefs.Labels.TryGetValue(hex,out value);
                panel.Controls.Add(Chip(hex,8,y+3));
                panel.Controls.Add(new Label{Text=hex,Left=34,Top=y+4,Width=74,ForeColor=TextSecondary});
                panel.Controls.Add(new TextBox{Left=112,Top=y,Width=192,MaxLength=20,Tag=hex,Text=value});
                y+=34;
            }
            d.Scale(new SizeF(scale,scale));
            if(d.ShowDialog(DialogOwner)!=DialogResult.OK) return;
            var edits=panel.Controls.OfType<TextBox>().Where(b=>sync.Checked || b.Modified ||
                b.Text.Trim()!=(prefs.Labels.ContainsKey((string)b.Tag)?prefs.Labels[(string)b.Tag]:""))
                .ToDictionary(b=>(string)b.Tag,b=>b.Text.Trim());
            RobinColor.Paint.Rename(Autodesk.Navisworks.Api.Application.ActiveDocument,edits);
            prefs.Labels.Clear();
            foreach(var box in panel.Controls.OfType<TextBox>()) {
                string label=box.Text.Trim();
                if(label.Length>0) prefs.Labels.Add((string)box.Tag,label);
            }
            SetStatus(T("颜色名称已更新。","Color names updated."),false,true);
            SaveSettings();
            RefreshGroups();
        }
    }
    void OpenLegend() {
        if(legend!=null && !legend.IsDisposed){legend.Activate();return;}
        legend=new Form{Font=Font,AutoScaleMode=AutoScaleMode.None,FormBorderStyle=FormBorderStyle.FixedToolWindow,
            StartPosition=FormStartPosition.Manual,ShowInTaskbar=false,BackColor=Color.White,AutoScroll=true};
        RefreshGroups();
        var origin=IsHandleCreated?PointToScreen(Point.Empty):new Point(100,100);
        var area=Screen.FromPoint(origin).WorkingArea;
        int x=origin.X+Width+legend.Width+8<=area.Right?origin.X+Width+8:origin.X-legend.Width-8;
        legend.Location=new Point(Math.Max(area.Left,x),Math.Max(area.Top,Math.Min(origin.Y,area.Bottom-legend.Height)));
        legend.Activated+=delegate{Run(EnsureGroups,false);};
        if(DialogOwner!=null) legend.Show(DialogOwner);
        else legend.Show();
    }
    void DrawLegend(int[] groupValues) {
        legend.SuspendLayout();
        legend.Text=T("图例","Legend")+" · "+SchemeTitle;
        while(legend.Controls.Count>0) legend.Controls[0].Dispose();
        legend.AutoScrollPosition=Point.Empty;
        int width=332;
        int rowH=30;
        int bodyRows=Math.Min(10,Math.Max(1,keys.Length));
        int footerH=keys.Length>0?52:24;
        int height=34+rowH*bodyRows+footerH;
        legend.ClientSize=new Size((int)(width*scale),(int)(height*scale));
        legend.Controls.Add(new Label{Left=14,Top=9,Width=190,Height=20,ForeColor=TextMuted,Font=smallFont,Text=T("颜色与名称","Color & name")});
        legend.Controls.Add(new Label{Left=212,Top=9,Width=92,Height=20,ForeColor=TextMuted,Font=smallFont,TextAlign=ContentAlignment.TopRight,Text=T("几何体数","Count")});
        if(keys.Length==0) {
            legend.Controls.Add(new Label{Left=14,Top=36,Width=290,Height=24,ForeColor=TextSecondary,Text=T("暂无已着色对象","No colored items yet")});
        } else {
            for(int i=0;i<keys.Length;i++) {
                string hex=keys[i],name=LabelFor(hex);
                int y=32+rowH*i;
                var rowPanel=new Panel{Left=6,Top=y,Width=width-24,Height=rowH-2,BackColor=Color.White,Cursor=Cursors.Hand,Tag=hex};
                var chip=Chip(hex,8,5);
                var nameLbl=new Label{Left=34,Top=4,Width=174,Height=20,AutoEllipsis=true,UseMnemonic=false,ForeColor=TextPrimary,
                    Text=name==hex.Substring(1)?hex:name+"  "+hex,Cursor=Cursors.Hand};
                var cntLbl=new Label{Left=210,Top=4,Width=88,Height=20,TextAlign=ContentAlignment.TopRight,ForeColor=TextPrimary,Font=boldFont,
                    Text=groupValues[i].ToString("N0"),Cursor=Cursors.Hand};
                EventHandler enter=delegate{rowPanel.BackColor=Color.FromArgb(239,246,255);};
                EventHandler leave=delegate{rowPanel.BackColor=Color.White;};
                EventHandler click=delegate{SelectColorGroup(hex);};
                rowPanel.MouseEnter+=enter;rowPanel.MouseLeave+=leave;rowPanel.Click+=click;
                foreach(Control child in new Control[]{chip,nameLbl,cntLbl}) {
                    child.MouseEnter+=enter;child.MouseLeave+=leave;child.Click+=click;
                    rowPanel.Controls.Add(child);
                }
                legend.Controls.Add(rowPanel);
            }
            int fy=32+rowH*keys.Length+4;
            legend.Controls.Add(new Panel{Left=14,Top=fy,Width=width-38,Height=1,BackColor=Color.FromArgb(226,232,240)});
            legend.Controls.Add(new Label{Left=14,Top=fy+6,Width=180,Height=20,ForeColor=TextSecondary,Font=boldFont,
                Text=T("合计 ("+keys.Length+" 组)","Total ("+keys.Length+" groups)")});
            legend.Controls.Add(new Label{Left=200,Top=fy+6,Width=104,Height=20,TextAlign=ContentAlignment.TopRight,ForeColor=TextPrimary,Font=boldFont,
                Text=groupValues.Sum().ToString("N0")});
            legend.Controls.Add(new Label{Left=14,Top=fy+28,Width=290,Height=18,ForeColor=TextMuted,Font=smallFont,
                Text=T("提示：单击任意行可选中该颜色组","Tip: click any row to select that group")});
        }
        foreach(Control c in legend.Controls) c.Scale(new SizeF(scale,scale));
        legend.ResumeLayout(true);
    }
}
}
