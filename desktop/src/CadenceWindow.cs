using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using System.Xml.Serialization;

namespace AdofaiAutoPlayer
{
    internal sealed class CadenceWindow : Form
    {
        private const int HotkeyToggle = 8108;
        private const int HotkeyStop = 8110;
        private const string RepoUrl = "https://github.com/20130507Zll/dsh-adofai-cadence";

        private readonly Playback playback = new Playback();
        private readonly Timer refresh = new Timer();
        private readonly NotifyIcon tray = new NotifyIcon();
        private readonly Icon appIcon;
        private readonly bool autoArm;
        private readonly bool[] pageReady = new bool[3];

        private Panel pagesHost;
        private Panel[] pages = new Panel[3];
        private NavButton[] nav = new NavButton[3];
        private Label pageTitle, pageSubtitle;
        private bool stopHotkeyReady;
        private bool armedOnShown;
        private int logLines;

        // Dashboard
        private RoundedPanel hero;
        private Panel heroSep;
        private RoundedPanel tipsPanel;
        private StatusPill statusChip;
        private Label songLabel, floorLabel, detailLabel, keysCaption, keysLabel;
        private GradientProgress progress;
        private ModernButton armButton, stopButton, dashDataButton;
        private Label statsSong, statsPresses, statsSpeed, statsEngine, statsEngineSub;
        private Label tipsMode;

        // Settings
        private Panel settingsScroll;
        private RoundedPanel keysCard, timingCard, dataCard;
        private ComboBox presetBox, modeBox;
        private TextBox leftKeys, rightKeys;
        private Switch exactSwitch;
        private NumericUpDown jitterNum, holdMinNum, holdMaxNum, spreadNum;
        private Label feelHint, dataPathLabel, dataHint, savedLabel;
        private ModernButton saveButton, reloadButton, precisionButton, naturalButton, settingsDataButton;
        private bool loadingSettings;
        private bool lastEnabledShown;

        // Log
        private TextBox logBox;
        private ModernButton logsFolderButton, clearLogButton;

        public CadenceWindow(bool autoArm)
        {
            this.autoArm = autoArm;
            Text = "Cadence — ADOFAI Live Autoplay";
            Font = UiFont.Make(9f, false);
            BackColor = Palette.Bg;
            ForeColor = Palette.Text;
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(1180, 800);
            MinimumSize = new Size(1040, 760);
            StartPosition = FormStartPosition.CenterScreen;
            DoubleBuffered = true;

            appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            if (appIcon == null) appIcon = SystemIcons.Application;
            Icon = appIcon;

            BuildShell();
            BuildDashboard();
            BuildSettings();
            BuildLog();
            ShowPage(0);
            LoadSettings();
            try { playback.Configure(ReadSettings().ToPlanner()); }
            catch (Exception ex) { AppendLog("初始配置未应用：" + ex.Message); }

            refresh.Interval = 100;
            refresh.Tick += delegate { RefreshStatus(); };
            refresh.Start();

            tray.Icon = appIcon;
            tray.Text = "Cadence — ADOFAI Live Autoplay";
            tray.Visible = true;
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Items.Add("打开 Cadence", null, delegate { RestoreWindow(); });
            menu.Items.Add("启用 / 停止  F8", null, delegate { TogglePlayback(); });
            menu.Items.Add("紧急停止  F10", null, delegate { playback.SetEnabled(false); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("退出", null, delegate { Close(); });
            tray.ContextMenuStrip = menu;
            tray.MouseClick += delegate(object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) RestoreWindow(); };
            tray.DoubleClick += delegate { RestoreWindow(); };

            AppendLog("Cadence v1.1.0 已启动。");
            RefreshStatus();
        }

        // ------------------------------------------------------------------ shell
        private void BuildShell()
        {
            Panel sidebar = new Panel { Dock = DockStyle.Left, Width = 236, BackColor = Palette.Sidebar };
            Controls.Add(sidebar);
            Panel edge = new Panel { Dock = DockStyle.Left, Width = 1, BackColor = Palette.SidebarLine };
            Controls.Add(edge);

            Panel main = new Panel { Dock = DockStyle.Fill, BackColor = Palette.Bg, Padding = new Padding(34, 22, 34, 24) };
            Controls.Add(main);
            main.BringToFront();

            BrandGlyph logo = new BrandGlyph { Location = new Point(24, 24) };
            sidebar.Controls.Add(logo);
            Label brand = new Label { Text = "CADENCE", Font = UiFont.Latin(17.5f, true), ForeColor = Palette.Text,
                BackColor = Palette.Sidebar, AutoSize = true, Location = new Point(88, 23) };
            Label tag = new Label { Text = "ADOFAI LIVE AUTOPLAY", Font = UiFont.Latin(7.3f, true), ForeColor = Palette.Dim,
                BackColor = Palette.Sidebar, AutoSize = true, Location = new Point(89, 54) };
            sidebar.Controls.Add(brand); sidebar.Controls.Add(tag);

            Label section = new Label { Text = "WORKSPACE", Font = UiFont.Latin(7.5f, true), ForeColor = Palette.Dim,
                BackColor = Palette.Sidebar, AutoSize = true, Location = new Point(27, 108) };
            sidebar.Controls.Add(section);

            string[] names = { "总览", "设置", "活动日志" };
            int[] ys = { 138, 194, 250 };
            for (int i = 0; i < names.Length; i++)
            {
                int idx = i;
                NavButton b = new NavButton { Text = names[i], Location = new Point(15, ys[i]), Width = 206 };
                b.Click += delegate { ShowPage(idx); };
                sidebar.Controls.Add(b);
                nav[i] = b;
            }

            Panel sideLine = new Panel { BackColor = Palette.SidebarLine, Location = new Point(24, 652), Size = new Size(188, 1) };
            sidebar.Controls.Add(sideLine);
            Label healthTitle = new Label { Text = "PRECISION ENGINE", Font = UiFont.Latin(7.5f, true), ForeColor = Palette.Dim,
                BackColor = Palette.Sidebar, AutoSize = true, Location = new Point(27, 670) };
            Label healthText = new Label { Text = "本地实时对拍 · 真实键盘输入", Font = UiFont.Make(8.3f, false), ForeColor = Palette.Muted,
                BackColor = Palette.Sidebar, AutoSize = true, Location = new Point(27, 690) };
            sidebar.Controls.Add(healthTitle); sidebar.Controls.Add(healthText);

            ModernButton github = new ModernButton { Text = "GitHub  ↗", Location = new Point(24, 722), Size = new Size(188, 36),
                NormalColor = Palette.Sidebar, HoverColor = Palette.CardAlt, PressedColor = Palette.Card, TextColor = Palette.Muted,
                OutlineColor = Palette.SidebarLine, Bold = false, Radius = 10 };
            github.Click += delegate { OpenUrl(RepoUrl); };
            sidebar.Controls.Add(github);
            Label ver = new Label { Text = "v1.1.0  ·  MIT License", Font = UiFont.Latin(8f, false), ForeColor = Palette.Dim,
                BackColor = Palette.Sidebar, AutoSize = true, Location = new Point(26, 770) };
            sidebar.Controls.Add(ver);

            Panel topbar = new Panel { Dock = DockStyle.Top, Height = 78, BackColor = Palette.Bg };
            main.Controls.Add(topbar);
            pageTitle = new Label { Text = "总览", Font = UiFont.Make(21f, true), ForeColor = Palette.Text,
                BackColor = Palette.Bg, AutoSize = true, Location = new Point(0, 4) };
            pageSubtitle = new Label { Text = "", Font = UiFont.Make(9.3f, false), ForeColor = Palette.Muted,
                BackColor = Palette.Bg, AutoSize = true, Location = new Point(2, 46) };
            topbar.Controls.Add(pageTitle); topbar.Controls.Add(pageSubtitle);

            pagesHost = new Panel { Dock = DockStyle.Fill, BackColor = Palette.Bg };
            main.Controls.Add(pagesHost);
            pagesHost.BringToFront();
        }

        private void ShowPage(int index)
        {
            for (int i = 0; i < nav.Length; i++)
            {
                nav[i].Selected = i == index;
                nav[i].Invalidate();
                if (pages[i] != null) pages[i].Visible = i == index;
            }
            if (index == 0) { pageTitle.Text = "总览"; pageSubtitle.Text = "看看引擎和游戏此刻在做什么。"; }
            else if (index == 1) { pageTitle.Text = "设置"; pageSubtitle.Text = "按键、指法与节奏精度。修改后点“保存并应用”。"; }
            else { pageTitle.Text = "活动日志"; pageSubtitle.Text = "最近事件、结算与错误信息。"; }
        }

        // -------------------------------------------------------------- dashboard
        private void BuildDashboard()
        {
            Panel page = new Panel { Dock = DockStyle.Fill, BackColor = Palette.Bg };
            pages[0] = page; pagesHost.Controls.Add(page);

            TableLayoutPanel root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 7,
                BackColor = Palette.Bg, Margin = Padding.Empty, Padding = Padding.Empty };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 244));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 16));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 16));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 128));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 16));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            page.Controls.Add(root);

            hero = new RoundedPanel { Dock = DockStyle.Fill, FillColor = Color.FromArgb(20, 29, 52),
                BorderColor = Palette.Border, Radius = 20, Margin = Padding.Empty };
            root.Controls.Add(hero, 0, 0);
            statusChip = new StatusPill { Location = new Point(26, 22), Width = 250, BackColor = Color.FromArgb(20, 29, 52) };
            hero.Controls.Add(statusChip);

            songLabel = new Label { Text = "等待游戏", Font = UiFont.Make(23f, true), ForeColor = Palette.Text,
                BackColor = Color.Transparent, AutoEllipsis = true, Location = new Point(28, 62), Size = new Size(560, 44) };
            floorLabel = new Label { Text = "— / —", Font = UiFont.Latin(30f, true), ForeColor = Palette.Text,
                BackColor = Color.Transparent, AutoSize = true, Location = new Point(26, 102) };
            progress = new GradientProgress { Location = new Point(28, 163), Height = 12, Width = 600,
                BackColor = Color.FromArgb(20, 29, 52) };
            detailLabel = new Label { Text = "打开游戏后会自动识别当前关卡。", Font = UiFont.Make(9.3f, false), ForeColor = Palette.Muted,
                BackColor = Color.Transparent, AutoEllipsis = true, Location = new Point(29, 190), Size = new Size(560, 24) };
            hero.Controls.Add(songLabel); hero.Controls.Add(floorLabel); hero.Controls.Add(progress); hero.Controls.Add(detailLabel);

            Panel sep = new Panel { BackColor = Palette.BorderSoft, Width = 1, Height = 184, Location = new Point(700, 28) };
            heroSep = sep;
            hero.Controls.Add(sep);
            keysCaption = new Label { Text = "当前按键", Font = UiFont.Make(8.5f, false), ForeColor = Palette.Muted,
                BackColor = Color.Transparent, AutoSize = true, TextAlign = ContentAlignment.MiddleRight };
            keysLabel = new Label { Text = "—", Font = UiFont.Latin(31f, true), ForeColor = Palette.Cyan,
                BackColor = Color.Transparent, AutoSize = true, TextAlign = ContentAlignment.MiddleRight };
            hero.Controls.Add(keysCaption); hero.Controls.Add(keysLabel);
            hero.Resize += delegate { LayoutHero(sep); };

            Panel actions = new Panel { Dock = DockStyle.Fill, BackColor = Palette.Bg, Margin = Padding.Empty };
            root.Controls.Add(actions, 0, 2);
            armButton = new ModernButton { Text = "启用自动演奏   F8", Location = new Point(0, 2), Size = new Size(224, 44),
                NormalColor = Palette.Cyan, HoverColor = Color.FromArgb(127, 245, 239), PressedColor = Color.FromArgb(46, 193, 191),
                TextColor = Color.FromArgb(7, 20, 26) };
            armButton.Click += delegate { TogglePlayback(); };
            stopButton = new ModernButton { Text = "紧急停止   F10", Location = new Point(238, 2), Size = new Size(176, 44),
                NormalColor = Palette.RedDark, HoverColor = Color.FromArgb(96, 46, 60), PressedColor = Color.FromArgb(62, 30, 42),
                TextColor = Palette.RedText, OutlineColor = Color.FromArgb(104, 58, 73) };
            stopButton.Click += delegate { playback.SetEnabled(false); };
            dashDataButton = new ModernButton { Text = "打开数据文件夹", Size = new Size(168, 38),
                NormalColor = Palette.Card, HoverColor = Palette.CardAlt, TextColor = Palette.Muted,
                OutlineColor = Palette.Border, Bold = false, Radius = 10 };
            dashDataButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            dashDataButton.Location = new Point(Math.Max(0, actions.ClientSize.Width - 168), 5);
            dashDataButton.Click += delegate { OpenDataFolder(); };
            actions.Resize += delegate { dashDataButton.Left = Math.Max(430, actions.ClientSize.Width - dashDataButton.Width); };
            actions.Controls.Add(armButton); actions.Controls.Add(stopButton); actions.Controls.Add(dashDataButton);

            TableLayoutPanel stats = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1,
                BackColor = Palette.Bg, Margin = Padding.Empty };
            for (int i = 0; i < 4; i++) stats.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            stats.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            root.Controls.Add(stats, 0, 4);
            Label sub;
            statsSong = AddStatCard(stats, 0, "CURRENT CHART", "等待游戏", "当前谱面", out sub);
            statsPresses = AddStatCard(stats, 1, "KEY PRESSES", "0", "已发送的真实按键", out sub);
            statsSpeed = AddStatCard(stats, 2, "PLAYBACK SPEED", "—", "当前歌曲速率", out sub);
            statsEngine = AddStatCard(stats, 3, "ENGINE PROFILE", "Precision", "Exact timing · 0 ms jitter", out statsEngineSub, false);

            RoundedPanel tips = new RoundedPanel { Dock = DockStyle.Fill, FillColor = Palette.Card, BorderColor = Palette.BorderSoft, Margin = Padding.Empty };
            tipsPanel = tips;
            root.Controls.Add(tips, 0, 6);
            Label tipTitle = new Label { Text = "快速开始", Font = UiFont.Make(12f, true), ForeColor = Palette.Text,
                BackColor = Palette.Card, AutoSize = true, Location = new Point(24, 17) };
            Label s1 = new Label { Text = "01    打开《冰与火之舞》，进入想打的关卡。", Font = UiFont.Make(9.8f, false), ForeColor = Palette.Text,
                BackColor = Palette.Card, AutoSize = true, Location = new Point(24, 56) };
            Label s2 = new Label { Text = "02    按 F8 或点击「启用自动演奏」。游戏开始后，Cadence 会跟住时钟自动跟拍。", Font = UiFont.Make(9.8f, false), ForeColor = Palette.Text,
                BackColor = Palette.Card, AutoSize = true, Location = new Point(24, 86) };
            Label s3 = new Label { Text = "03    游戏中按 F10 可随时紧急停止；关闭 Cadence 会立刻松开所有按键。", Font = UiFont.Make(9.8f, false), ForeColor = Palette.Text,
                BackColor = Palette.Card, AutoSize = true, Location = new Point(24, 116) };
            Label tipFoot = new Label { Text = "保持游戏在前台  ·  支持官方内置关卡与工坊关卡  ·  仅限单人自娱", Font = UiFont.Make(8.5f, false),
                ForeColor = Palette.Dim, BackColor = Palette.Card, AutoSize = true, Location = new Point(24, 153) };
            tipsMode = new Label { Text = "Precision · Exact · Hold 10–18 ms", Font = UiFont.Latin(8.5f, false), ForeColor = Palette.Muted,
                BackColor = Palette.Card, AutoSize = true, TextAlign = ContentAlignment.MiddleRight };
            tips.Controls.Add(tipTitle); tips.Controls.Add(s1); tips.Controls.Add(s2); tips.Controls.Add(s3); tips.Controls.Add(tipFoot); tips.Controls.Add(tipsMode);
            tips.Resize += delegate { LayoutTipsMode(); };
        }

        private Label AddStatCard(TableLayoutPanel parent, int col, string caption, string value, string sub, out Label subLabel)
        {
            return AddStatCard(parent, col, caption, value, sub, out subLabel, true);
        }

        private Label AddStatCard(TableLayoutPanel parent, int col, string caption, string value, string sub, out Label subLabel, bool last)
        {
            RoundedPanel card = new RoundedPanel { Dock = DockStyle.Fill, FillColor = Palette.Card, BorderColor = Palette.BorderSoft };
            card.Margin = new Padding(0, 0, last ? 0 : 12, 0);
            parent.Controls.Add(card, col, 0);
            Label cap = new Label { Text = caption, Font = UiFont.Latin(7.6f, true), ForeColor = Palette.Dim,
                BackColor = Palette.Card, AutoSize = true, Location = new Point(20, 17) };
            Label val = new Label { Text = value, Font = UiFont.Make(18f, true), ForeColor = Palette.Text,
                BackColor = Palette.Card, AutoEllipsis = true, Location = new Point(19, 42), Size = new Size(180, 34) };
            Label subLbl = new Label { Text = sub, Font = UiFont.Make(8.4f, false), ForeColor = Palette.Muted,
                BackColor = Palette.Card, AutoEllipsis = true, Location = new Point(20, 88), Size = new Size(180, 24) };
            subLabel = subLbl;
            card.Controls.Add(cap); card.Controls.Add(val); card.Controls.Add(subLbl);
            card.Resize += delegate { val.Width = Math.Max(60, card.ClientSize.Width - 38); subLbl.Width = Math.Max(60, card.ClientSize.Width - 38); };
            return val;
        }

        private void LayoutHero(Panel sep)
        {
            int w = hero.ClientSize.Width;
            int right = w - 28;
            sep.Left = right - 258;
            sep.Top = 28; sep.Height = Math.Max(120, hero.ClientSize.Height - 56);
            keysCaption.AutoSize = true;
            keysCaption.Location = new Point(Math.Max(0, right - 230), 58);
            keysCaption.Width = 230;
            keysLabel.AutoSize = true;
            keysLabel.Location = new Point(Math.Max(0, right - 230), 90);
            keysLabel.Width = 230;
            keysLabel.TextAlign = ContentAlignment.MiddleRight;
            int textWidth = Math.Max(200, sep.Left - 48);
            songLabel.Width = textWidth;
            progress.Width = Math.Max(120, sep.Left - 56);
            detailLabel.Width = textWidth;
        }

        // --------------------------------------------------------------- settings
        private void BuildSettings()
        {
            Panel page = new Panel { Dock = DockStyle.Fill, BackColor = Palette.Bg };
            pages[1] = page; pagesHost.Controls.Add(page);

            Panel bottom = new Panel { Dock = DockStyle.Bottom, Height = 58, BackColor = Palette.Bg };
            page.Controls.Add(bottom);
            saveButton = new ModernButton { Text = "保存并应用", Location = new Point(0, 9), Size = new Size(164, 42),
                NormalColor = Palette.Cyan, HoverColor = Color.FromArgb(127, 245, 239), PressedColor = Color.FromArgb(46, 193, 191),
                TextColor = Color.FromArgb(7, 20, 26) };
            saveButton.Click += delegate { SaveFromUi(true); };
            reloadButton = new ModernButton { Text = "重新载入", Location = new Point(176, 9), Size = new Size(124, 42),
                NormalColor = Palette.CardAlt, HoverColor = Palette.CardHover, TextColor = Palette.Text, OutlineColor = Palette.Border };
            reloadButton.Click += delegate { LoadSettings(); savedLabel.Text = "已重新载入已保存的设置。"; AppendLog("已重新载入设置。"); };
            savedLabel = new Label { Text = "", Font = UiFont.Make(9f, false), ForeColor = Palette.Muted, BackColor = Palette.Bg,
                AutoSize = true, Location = new Point(318, 20) };
            bottom.Controls.Add(saveButton); bottom.Controls.Add(reloadButton); bottom.Controls.Add(savedLabel);

            settingsScroll = new Panel { Dock = DockStyle.Fill, BackColor = Palette.Bg, AutoScroll = true };
            page.Controls.Add(settingsScroll);
            settingsScroll.BringToFront();
            settingsScroll.Resize += delegate { LayoutSettingsCards(); };
            settingsScroll.MouseWheel += delegate(object s, MouseEventArgs e) { };

            // Keys & fingering
            keysCard = MakeSettingsCard("按键与指法", "KEYS & FINGERING");
            settingsScroll.Controls.Add(keysCard);
            AddInlineLabel(keysCard, "按键预设", 26, 73);
            presetBox = new ComboBox();
            StyleCombo(presetBox);
            presetBox.Location = new Point(132, 68); presetBox.Width = 356;
            presetBox.Items.AddRange(new object[] { "八键  A S D F / J K L ;", "四键  D F / J K", "自定义" });
            presetBox.SelectedIndexChanged += PresetChanged;
            keysCard.Controls.Add(presetBox);
            AddInlineLabel(keysCard, "左手按键", 26, 118);
            leftKeys = new TextBox { Location = new Point(132, 113), Width = 244 };
            StyleTextBox(leftKeys);
            AddInlineLabel(keysCard, "右手按键", 26, 161);
            rightKeys = new TextBox { Location = new Point(132, 156), Width = 244 };
            StyleTextBox(rightKeys);
            AddInlineLabel(keysCard, "指法模式", 26, 204);
            modeBox = new ComboBox { Location = new Point(132, 199), Width = 356 };
            StyleCombo(modeBox);
            modeBox.Items.AddRange(new object[] { "节奏指法（推荐）", "始终交替双手", "按顺序循环", "单键演奏" });
            keysCard.Controls.Add(leftKeys); keysCard.Controls.Add(rightKeys); keysCard.Controls.Add(modeBox);
            Label keyHelp = new Label
            {
                Text = "八键配合短按，是高密度谱面的稳妥选择。\n\nCtrl 快捷键：\nF8 启用 / 停止     F10 紧急停止\n\n可将逗号键写成 COMMA，分号键写成 SEMICOLON。",
                Font = UiFont.Make(8.8f, false), ForeColor = Palette.Muted, BackColor = Palette.Card, AutoSize = false,
                Location = new Point(516, 64), Size = new Size(320, 180)
            };
            keysCard.Controls.Add(keyHelp);

            // Timing
            timingCard = MakeSettingsCard("节奏精度", "TIMING PROFILE");
            settingsScroll.Controls.Add(timingCard);
            precisionButton = new ModernButton { Text = "Precision 推荐", Size = new Size(148, 32),
                NormalColor = Palette.CardAlt, HoverColor = Palette.CardHover, TextColor = Palette.Cyan, OutlineColor = Palette.Border,
                Bold = false, Radius = 9, FontSize = 9.2f };
            precisionButton.Click += delegate { ApplyPrecisionPreset(); };
            naturalButton = new ModernButton { Text = "自然手感", Size = new Size(124, 32),
                NormalColor = Palette.CardAlt, HoverColor = Palette.CardHover, TextColor = Palette.Muted, OutlineColor = Palette.Border,
                Bold = false, Radius = 9, FontSize = 9.2f };
            naturalButton.Click += delegate { ApplyNaturalPreset(); };
            timingCard.Controls.Add(precisionButton); timingCard.Controls.Add(naturalButton);

            exactSwitch = new Switch { Location = new Point(136, 71), BackColor = Palette.Card };
            exactSwitch.CheckedChanged += delegate { UpdateFeelState(); };
            Label exactLabel = new Label { Text = "精准模式", Font = UiFont.Make(9.6f, true), ForeColor = Palette.Text,
                BackColor = Palette.Card, AutoSize = true, Location = new Point(26, 73) };
            Label exactHint = new Label { Text = "关闭随机时差与和弦散开", Font = UiFont.Make(8.6f, false), ForeColor = Palette.Muted,
                BackColor = Palette.Card, AutoSize = true, Location = new Point(197, 75) };
            timingCard.Controls.Add(exactLabel); timingCard.Controls.Add(exactHint); timingCard.Controls.Add(exactSwitch);

            AddInlineLabel(timingCard, "随机时差上限", 26, 123);
            jitterNum = MakeNum(152, 118, 76, 0, 80, 1);
            timingCard.Controls.Add(jitterNum);
            timingCard.Controls.Add(MakeUnit("ms", 234, 123));

            AddInlineLabel(timingCard, "最短按压", 310, 123);
            holdMinNum = MakeNum(396, 118, 76, 1, 500, 1);
            timingCard.Controls.Add(holdMinNum); timingCard.Controls.Add(MakeUnit("ms", 478, 123));

            AddInlineLabel(timingCard, "最长按压", 540, 123);
            holdMaxNum = MakeNum(626, 118, 76, 1, 500, 1);
            timingCard.Controls.Add(holdMaxNum); timingCard.Controls.Add(MakeUnit("ms", 708, 123));

            AddInlineLabel(timingCard, "和弦展开", 26, 170);
            spreadNum = MakeNum(152, 165, 76, 0, 15, 0.5m, 1);
            timingCard.Controls.Add(spreadNum); timingCard.Controls.Add(MakeUnit("ms", 234, 170));

            feelHint = new Label { Text = "", Font = UiFont.Make(8.8f, false), ForeColor = Palette.Muted, BackColor = Palette.Card,
                AutoSize = false, Location = new Point(26, 214), Size = new Size(760, 42) };
            timingCard.Controls.Add(feelHint);

            // Data card
            dataCard = MakeSettingsCard("数据与存储", "LOCAL DATA");
            settingsScroll.Controls.Add(dataCard);
            dataPathLabel = new Label { Font = UiFont.Make(9.5f, false), ForeColor = Palette.Text, BackColor = Palette.Card,
                AutoSize = false, Location = new Point(26, 68), Size = new Size(620, 24), AutoEllipsis = true, Text = Program.DataDirectory };
            dataHint = new Label
            {
                Text = "设置保存在 settings.xml；活动日志与逐音符遥测在 logs 文件夹。\n数据只在本机，不上传任何账号或游戏数据。",
                Font = UiFont.Make(8.7f, false), ForeColor = Palette.Muted, BackColor = Palette.Card, AutoSize = false,
                Location = new Point(26, 96), Size = new Size(620, 46)
            };
            settingsDataButton = new ModernButton { Text = "打开文件夹", Size = new Size(132, 36),
                NormalColor = Palette.CardAlt, HoverColor = Palette.CardHover, TextColor = Palette.Text, OutlineColor = Palette.Border,
                Bold = false, Radius = 9 };
            settingsDataButton.Click += delegate { OpenDataFolder(); };
            dataCard.Controls.Add(dataPathLabel); dataCard.Controls.Add(dataHint); dataCard.Controls.Add(settingsDataButton);
        }

        private RoundedPanel MakeSettingsCard(string title, string english)
        {
            RoundedPanel card = new RoundedPanel { FillColor = Palette.Card, BorderColor = Palette.BorderSoft, Radius = 18 };
            Label t = new Label { Text = title, Font = UiFont.Make(12.5f, true), ForeColor = Palette.Text, BackColor = Palette.Card,
                AutoSize = true, Location = new Point(24, 17) };
            Label e = new Label { Text = english, Font = UiFont.Latin(7.5f, true), ForeColor = Palette.Dim, BackColor = Palette.Card,
                AutoSize = true, Location = new Point(25, 44) };
            card.Controls.Add(t); card.Controls.Add(e);
            return card;
        }

        private static void AddInlineLabel(Control parent, string text, int x, int y)
        {
            Label ls = new Label { Text = text, Font = UiFont.Make(9.2f, false), ForeColor = Palette.Muted, BackColor = Palette.Card,
                AutoSize = true, Location = new Point(x, y) };
            parent.Controls.Add(ls);
        }

        private static Label MakeUnit(string text, int x, int y)
        {
            return new Label { Text = text, Font = UiFont.Latin(8.8f, false), ForeColor = Palette.Dim, BackColor = Palette.Card,
                AutoSize = true, Location = new Point(x, y) };
        }

        private static NumericUpDown MakeNum(int x, int y, int w, decimal min, decimal max, decimal inc)
        {
            return MakeNum(x, y, w, min, max, inc, 0);
        }

        private static NumericUpDown MakeNum(int x, int y, int w, decimal min, decimal max, decimal inc, int decimals)
        {
            NumericUpDown n = new NumericUpDown
            {
                Location = new Point(x, y), Width = w, Minimum = min, Maximum = max, Increment = inc, DecimalPlaces = decimals,
                BackColor = Palette.Field, ForeColor = Palette.Text, BorderStyle = BorderStyle.FixedSingle,
                Font = UiFont.Make(9.5f, false), TextAlign = HorizontalAlignment.Right
            };
            return n;
        }

        private static void StyleTextBox(TextBox box)
        {
            box.BackColor = Palette.Field; box.ForeColor = Palette.Text; box.BorderStyle = BorderStyle.FixedSingle;
            box.Font = UiFont.Make(9.8f, false);
        }

        private static void StyleCombo(ComboBox combo)
        {
            combo.BackColor = Palette.Field; combo.ForeColor = Palette.Text; combo.FlatStyle = FlatStyle.Flat;
            combo.DropDownStyle = ComboBoxStyle.DropDownList; combo.Font = UiFont.Make(9.5f, false);
        }

        private void LayoutSettingsCards()
        {
            int w = Math.Max(660, settingsScroll.ClientSize.Width - 28);
            int y = 0;
            keysCard.Location = new Point(0, y); keysCard.Size = new Size(w, 266); y += 280;
            timingCard.Location = new Point(0, y); timingCard.Size = new Size(w, 274); y += 288;
            dataCard.Location = new Point(0, y); dataCard.Size = new Size(w, 160); y += 174;
            settingsScroll.AutoScrollMinSize = new Size(0, y + 8);
            timingCard.Width = w;
            precisionButton.Left = Math.Max(492, w - 294); precisionButton.Top = 22;
            naturalButton.Left = Math.Max(648, w - 138); naturalButton.Top = 22;
            settingsDataButton.Left = Math.Max(640, w - 156); settingsDataButton.Top = 70;
            dataPathLabel.Width = Math.Max(240, settingsDataButton.Left - 40);
            dataHint.Width = Math.Max(240, settingsDataButton.Left - 40);
        }

        // -------------------------------------------------------------------- log
        private void BuildLog()
        {
            Panel page = new Panel { Dock = DockStyle.Fill, BackColor = Palette.Bg };
            pages[2] = page; pagesHost.Controls.Add(page);
            TableLayoutPanel root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2,
                BackColor = Palette.Bg, Margin = Padding.Empty };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            page.Controls.Add(root);

            Panel bar = new Panel { Dock = DockStyle.Fill, BackColor = Palette.Bg };
            root.Controls.Add(bar, 0, 0);
            clearLogButton = new ModernButton { Text = "清空显示", Location = new Point(0, 4), Size = new Size(116, 38),
                NormalColor = Palette.CardAlt, HoverColor = Palette.CardHover, TextColor = Palette.Text, OutlineColor = Palette.Border,
                Bold = false, Radius = 9 };
            clearLogButton.Click += delegate { logBox.Clear(); logLines = 0; };
            logsFolderButton = new ModernButton { Text = "打开日志文件夹", Location = new Point(128, 4), Size = new Size(168, 38),
                NormalColor = Palette.CardAlt, HoverColor = Palette.CardHover, TextColor = Palette.Text, OutlineColor = Palette.Border,
                Bold = false, Radius = 9 };
            logsFolderButton.Click += delegate { OpenLogFolder(); };
            bar.Controls.Add(clearLogButton); bar.Controls.Add(logsFolderButton);

            RoundedPanel holder = new RoundedPanel { Dock = DockStyle.Fill, FillColor = Color.FromArgb(11, 16, 29),
                BorderColor = Palette.BorderSoft, Radius = 14, Padding = new Padding(16, 12, 16, 12) };
            root.Controls.Add(holder, 0, 1);
            logBox = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, BorderStyle = BorderStyle.None,
                BackColor = Color.FromArgb(11, 16, 29), ForeColor = Color.FromArgb(185, 202, 223), Font = new Font("Consolas", 9f),
                ScrollBars = ScrollBars.Vertical, WordWrap = false };
            holder.Controls.Add(logBox);
        }

        // -------------------------------------------------------------- load/save
        private void LoadSettings()
        {
            loadingSettings = true;
            AppSettings value = new AppSettings();
            try
            {
                if (File.Exists(Program.SettingsFile))
                    using (FileStream fs = File.OpenRead(Program.SettingsFile))
                        value = (AppSettings)new XmlSerializer(typeof(AppSettings)).Deserialize(fs);
            }
            catch (Exception ex) { AppendLog("设置读取失败，使用默认 Precision 配置：" + ex.Message); value = new AppSettings(); }

            leftKeys.Text = value.LeftKeys ?? "A,S,D,F";
            rightKeys.Text = value.RightKeys ?? "J,K,L,SEMICOLON";
            string[] names = { "Adaptive", "Alternate", "Cycle", "Single" };
            modeBox.SelectedIndex = Math.Max(0, Array.IndexOf(names, value.Mode));
            int pi = 2;
            if (NormalizeKeys(value.LeftKeys ?? "") == "A,S,D,F" && NormalizeKeys(value.RightKeys ?? "") == "J,K,L,SEMICOLON") pi = 0;
            else if (NormalizeKeys(value.LeftKeys ?? "") == "D,F" && NormalizeKeys(value.RightKeys ?? "") == "J,K") pi = 1;
            presetBox.SelectedIndex = pi;
            exactSwitch.Checked = value.ExactTiming;
            jitterNum.Value = Clamp(value.JitterMs, jitterNum.Minimum, jitterNum.Maximum);
            holdMinNum.Value = Clamp(value.HoldMinMs, holdMinNum.Minimum, holdMinNum.Maximum);
            holdMaxNum.Value = Clamp(value.HoldMaxMs, holdMaxNum.Minimum, holdMaxNum.Maximum);
            spreadNum.Value = Clamp(value.ChordSpreadMs, spreadNum.Minimum, spreadNum.Maximum);
            loadingSettings = false;
            UpdateFeelState();
            savedLabel.Text = "";
        }

        private static decimal Clamp(double value, decimal min, decimal max)
        {
            if (Double.IsNaN(value) || Double.IsInfinity(value)) return min;
            decimal d = (decimal)value;
            return Math.Max(min, Math.Min(max, d));
        }

        private static string NormalizeKeys(string text)
        {
            if (text == null) return "";
            return text.Replace(" ", "").ToUpperInvariant().Replace("；", ";");
        }

        private AppSettings ReadSettings()
        {
            string[] names = { "Adaptive", "Alternate", "Cycle", "Single" };
            return new AppSettings
            {
                SchemaVersion = 2,
                LeftKeys = leftKeys.Text.Trim(),
                RightKeys = rightKeys.Text.Trim(),
                Mode = names[Math.Max(0, modeBox.SelectedIndex)],
                Humanize = true,
                ExactTiming = exactSwitch.Checked,
                JitterMs = (double)jitterNum.Value,
                HoldMinMs = (double)holdMinNum.Value,
                HoldMaxMs = (double)holdMaxNum.Value,
                ChordSpreadMs = (double)spreadNum.Value
            };
        }

        private static void SaveSettingsFile(AppSettings value)
        {
            Directory.CreateDirectory(Program.DataDirectory);
            string tmp = Program.SettingsFile + ".tmp";
            using (FileStream fs = File.Create(tmp)) new XmlSerializer(typeof(AppSettings)).Serialize(fs, value);
            if (File.Exists(Program.SettingsFile)) File.Copy(tmp, Program.SettingsFile, true);
            else File.Move(tmp, Program.SettingsFile);
            try { File.Delete(tmp); } catch { }
        }

        private void PresetChanged(object sender, EventArgs e)
        {
            if (loadingSettings) return;
            if (presetBox.SelectedIndex == 0) { leftKeys.Text = "A,S,D,F"; rightKeys.Text = "J,K,L,SEMICOLON"; }
            else if (presetBox.SelectedIndex == 1) { leftKeys.Text = "D,F"; rightKeys.Text = "J,K"; }
        }

        private void UpdateFeelState()
        {
            bool exact = exactSwitch.Checked;
            jitterNum.Enabled = !exact;
            spreadNum.Enabled = !exact;
            if (feelHint == null) return;
            feelHint.Text = exact
                ? "精准时序：关闭随机时差与和弦散开。按压时长 " + holdMinNum.Value.ToString("0") + "–" + holdMaxNum.Value.ToString("0") + " ms；仍会按音符密度自动缩短。"
                : "自然时序：随机时差上限 " + jitterNum.Value.ToString("0.#") + " ms，按压 " + holdMinNum.Value.ToString("0") + "–" + holdMaxNum.Value.ToString("0") + " ms。";
            if (statsEngineSub != null)
                statsEngineSub.Text = exact ? "Exact · Hold " + holdMinNum.Value.ToString("0") + "–" + holdMaxNum.Value.ToString("0") + " ms"
                    : "Natural · ±" + jitterNum.Value.ToString("0.#") + " ms";
            if (statsEngine != null) statsEngine.Text = exact ? "Precision" : "Natural";
            if (tipsMode != null)
                tipsMode.Text = (exact ? "Precision" : "Natural") + " · Hold " + holdMinNum.Value.ToString("0") + "–" + holdMaxNum.Value.ToString("0") + " ms";
            LayoutTipsMode();
        }

        private void LayoutTipsMode()
        {
            if (tipsPanel == null || tipsMode == null) return;
            tipsMode.Location = new Point(Math.Max(24, tipsPanel.ClientSize.Width - tipsMode.Width - 26), 18);
        }

        private void ApplyPrecisionPreset()
        {
            exactSwitch.Checked = true; jitterNum.Value = 0; holdMinNum.Value = 10; holdMaxNum.Value = 18; spreadNum.Value = 0;
            UpdateFeelState(); savedLabel.Text = "已填入 Precision 推荐值，记得保存。";
        }

        private void ApplyNaturalPreset()
        {
            exactSwitch.Checked = false; jitterNum.Value = 72; holdMinNum.Value = 65; holdMaxNum.Value = 125; spreadNum.Value = 2.5m;
            UpdateFeelState(); savedLabel.Text = "已填入自然手感预设，记得保存。";
        }

        private bool SaveFromUi(bool announce)
        {
            try
            {
                AppSettings value = ReadSettings();
                playback.Configure(value.ToPlanner());
                SaveSettingsFile(value);
                savedLabel.Text = "已保存 · 下次启用时生效。";
                UpdateFeelState();
                AppendLog("设置已保存：" + (value.ExactTiming ? "Precision" : "Natural") +
                          " · 按压 " + value.HoldMinMs.ToString("0") + "–" + value.HoldMaxMs.ToString("0") + " ms。");
                return true;
            }
            catch (Exception ex)
            {
                savedLabel.Text = "保存失败：" + ex.Message;
                if (announce) MessageBox.Show(this, "设置无效或保存失败：\n" + ex.Message, "Cadence", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
        }

        // --------------------------------------------------------------- playback
        private void ArmPlayback(bool quiet)
        {
            if (playback.Enabled) return;
            if (!stopHotkeyReady)
            {
                if (!quiet) MessageBox.Show(this, "F10 紧急停止热键被其他程序占用，暂不启用。\n请关闭占用 F10 的程序后重开 Cadence。", "Cadence",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try
            {
                AppSettings settings = ReadSettings();
                playback.Configure(settings.ToPlanner());
                SaveSettingsFile(settings);
                playback.SetEnabled(true);
            }
            catch (Exception ex)
            {
                AppendLog("无法启用：" + ex.Message);
                if (!quiet) MessageBox.Show(this, "无法启用：\n" + ex.Message, "请检查设置", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void TogglePlayback()
        {
            if (playback.Enabled) playback.SetEnabled(false);
            else ArmPlayback(false);
        }

        // ----------------------------------------------------------------- status
        private void RefreshStatus()
        {
            PlayerStatus s = playback.GetStatus();
            if (!s.Connected && s.Enabled)
            {
                statusChip.Set("已待命 · 等待游戏", Palette.Cyan, Palette.Cyan, Color.FromArgb(20, 48, 58));
            }
            else if (!s.Connected)
            {
                statusChip.Set("等待游戏", Palette.Amber, Palette.Amber, Color.FromArgb(38, 35, 42));
            }
            else if (s.Running)
            {
                statusChip.Set("演奏中", Palette.Pink, Palette.Pink, Color.FromArgb(54, 29, 49));
            }
            else if (s.Enabled)
            {
                statusChip.Set(s.Ready ? "已待命 · 等待开始" : "已启用 · 等待关卡", Palette.Cyan, Palette.Cyan, Color.FromArgb(20, 48, 58));
            }
            else
            {
                statusChip.Set(s.Ready ? "已连接 · 尚未启用" : "已连接 · 等待关卡", Palette.Muted, Palette.Muted, Color.FromArgb(31, 40, 58));
            }

            string song = String.IsNullOrWhiteSpace(s.Song) ? "等待游戏" : s.Song;
            if (songLabel.Text != song) songLabel.Text = song;
            string fl = s.TotalFloors > 0 ? s.Floor + " / " + s.TotalFloors : "— / —";
            if (floorLabel.Text != fl) floorLabel.Text = fl;
            string detail = s.Detail ?? "";
            if (detailLabel.Text != detail) detailLabel.Text = detail;
            progress.Value = s.TotalFloors > 0 ? (int)Math.Round(1000.0 * Math.Max(0, Math.Min(s.TotalFloors, s.Floor)) / s.TotalFloors) : 0;
            string keys = String.IsNullOrWhiteSpace(s.CurrentKeys) ? "—" : s.CurrentKeys;
            if (keysLabel.Text != keys) keysLabel.Text = keys;
            statsSong.Text = song;
            statsPresses.Text = s.Presses.ToString("N0");
            statsSpeed.Text = s.Connected ? s.Pitch.ToString("0.##") + "×" : "—";

            bool enabled = s.Enabled;
            armButton.Text = enabled ? "停止自动演奏   F8" : "启用自动演奏   F8";
            armButton.NormalColor = enabled ? Color.FromArgb(241, 195, 108) : Palette.Cyan;
            armButton.HoverColor = enabled ? Color.FromArgb(255, 212, 138) : Color.FromArgb(127, 245, 239);
            armButton.PressedColor = enabled ? Color.FromArgb(194, 149, 75) : Color.FromArgb(46, 193, 191);
            armButton.TextColor = enabled ? Color.FromArgb(28, 21, 10) : Color.FromArgb(7, 20, 26);
            armButton.Invalidate();
            stopButton.Enabled = enabled || s.Running;
            stopButton.Invalidate();
            settingsScroll.Enabled = !enabled;
            settingsDataButton.Enabled = true;
            saveButton.Enabled = !enabled;
            reloadButton.Enabled = !enabled;
            precisionButton.Enabled = !enabled;
            naturalButton.Enabled = !enabled;
            if (lastEnabledShown != enabled)
            {
                lastEnabledShown = enabled;
                savedLabel.Text = enabled ? "演奏已启用 · 修改设置前请先按 F8 停止" : "";
                LayoutSettingsCards();
            }

            string[] logs = playback.DrainLogs();
            for (int i = 0; i < logs.Length; i++)
            {
                if (String.IsNullOrWhiteSpace(logs[i])) continue;
                string trimmed = logs[i].TrimEnd();
                // The engine emits an occasional empty-message line ("HH:mm:ss  ").
                if (trimmed.Length == 8 && trimmed[2] == ':' && trimmed[5] == ':') continue;
                AppendLogLine(logs[i]);
            }
        }

        private void AppendLog(string text)
        {
            string line = DateTime.Now.ToString("HH:mm:ss") + "  " + text;
            AppendLogLine(line);
        }

        private void AppendLogLine(string line)
        {
            if (logBox == null) return;
            logBox.AppendText(line + Environment.NewLine);
            logLines++;
            if (logLines > 800)
            {
                string[] all = logBox.Lines;
                StringBuilder sb = new StringBuilder();
                for (int i = Math.Max(0, all.Length - 400); i < all.Length; i++) sb.AppendLine(all[i]);
                logBox.Text = sb.ToString();
                logLines = 400;
            }
            logBox.SelectionStart = logBox.TextLength;
            logBox.ScrollToCaret();
        }

        // ------------------------------------------------------------------ shell
        private void RestoreWindow()
        {
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Show();
            Activate();
        }

        private void OpenDataFolder() { OpenWithExplorer(Program.DataDirectory); }
        private void OpenLogFolder()
        {
            string dir = Path.Combine(Program.DataDirectory, "logs");
            Directory.CreateDirectory(dir);
            OpenWithExplorer(dir);
        }
        private static void OpenWithExplorer(string path)
        {
            try { Process.Start(new ProcessStartInfo("explorer.exe", "\"" + path + "\"") { UseShellExecute = true }); } catch { }
        }
        private static void OpenUrl(string url)
        {
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch { }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                int on = 1;
                DwmSetWindowAttribute(Handle, 20, ref on, 4);
                DwmSetWindowAttribute(Handle, 19, ref on, 4);
            }
            catch { }
            bool toggleReady = RegisterHotKey(Handle, HotkeyToggle, 0x4000, 0x77);
            stopHotkeyReady = RegisterHotKey(Handle, HotkeyStop, 0x4000, 0x79);
            if (!toggleReady) AppendLog("F8 被其他软件占用；仍可点击界面按钮启用。");
            if (!stopHotkeyReady) AppendLog("F10 被其他软件占用；请解除占用后重新打开 Cadence。");
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0312 && playback != null)
            {
                if (m.WParam.ToInt32() == HotkeyToggle) TogglePlayback();
                if (m.WParam.ToInt32() == HotkeyStop) playback.SetEnabled(false);
            }
            base.WndProc(ref m);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            LayoutHero(heroSep);
            LayoutSettingsCards();
            LayoutTipsMode();
            if (autoArm && !armedOnShown) { armedOnShown = true; ArmPlayback(true); }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (WindowState == FormWindowState.Minimized && Visible)
            {
                Hide();
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            refresh.Stop();
            try { SaveSettingsFile(ReadSettings()); } catch { }
            try { playback.SetEnabled(false); } catch { }
            try { playback.Dispose(); } catch { }
            tray.Visible = false; tray.Dispose();
            UnregisterHotKey(Handle, HotkeyToggle);
            UnregisterHotKey(Handle, HotkeyStop);
            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                try { refresh.Dispose(); } catch { }
                try { appIcon.Dispose(); } catch { }
            }
            base.Dispose(disposing);
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);
        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint modifiers, uint vk);
        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
    }
}
