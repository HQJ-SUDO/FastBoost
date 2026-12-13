using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace FastBoost
{
    public class MainForm : Form
    {
        private RuleStore store;
        private ListView lst;
        private TextBox txtFilter;
        private Button btnAddFile;
        private Button btnAddProc;
        private Button btnRemove;
        private Button btnBoost;
        private Button btnStop;
        private ComboBox cboPriority;
        private FlowLayoutPanel flpCores;
        private CheckBox chkNoLimit;
        private CheckBox chkTrim;
        private CheckBox chkIo;
        private CheckBox chkThrottle;
        private CheckBox chkAwake;
        private CheckBox chkAutoStart;
        private CheckBox chkHighPerf;
        private CheckBox chkMeasure;
        private TextBox txtLog;
        private Label lblStatus;
        private Label lblRuleTitle;
        private System.Windows.Forms.Timer timer;
        private ImageList icons;
        private Panel rightPanel;
        private GroupBox gbCpu;
        private GroupBox gbMem;
        private GroupBox gbGlobal;
        private Panel panelLeftHead;
        private SplitContainer split;

        private AppRule current;
        private bool syncing;
        private float dpiScale = 1f;
        private List<ListViewItem> items = new List<ListViewItem>();
        private Dictionary<string, FpsStats> lastStats = new Dictionary<string, FpsStats>();
        private bool measuring;

        private static readonly Color Accent = Color.FromArgb(37, 99, 235);
        private static readonly Color BgColor = Color.FromArgb(244, 246, 250);
        private static readonly Color TextDark = Color.FromArgb(55, 65, 81);

        public MainForm()
        {
            store = RuleStore.Load();
            BuildUi();
            LoadRulesToList();
            timer = new System.Windows.Forms.Timer();
            timer.Interval = 1500;
            timer.Tick += Timer_Tick;
            timer.Start();
            Log("就绪 · 管理员权限：" + (IsAdmin() ? "已获得" : "未获得，部分规则会失败"));
            if (store.Apps.Count == 0)
                Log("提示：点左上「＋ 添加 EXE」选一个程序，它会出现在左侧列表里。");
        }

        private bool IsAdmin()
        {
            try
            {
                System.Security.Principal.WindowsIdentity id = System.Security.Principal.WindowsIdentity.GetCurrent();
                System.Security.Principal.WindowsPrincipal p = new System.Security.Principal.WindowsPrincipal(id);
                return p.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
            }
            catch (Exception)
            {
                return false;
            }
        }

        // ---------------- 界面 ----------------

        private void BuildUi()
        {
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.None;

            Text = "FastBoost 进程加速器 · 绿色版";
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1000, 660);
            MinimumSize = new Size(900, 560);
            BackColor = BgColor;
            Font = new Font("Microsoft YaHei UI", 9F);
            try { Icon = new Icon(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "app.ico")); }
            catch (Exception) { }

            Panel top = new Panel();
            top.Dock = DockStyle.Top;
            top.Height = 64;
            top.BackColor = Color.White;
            Controls.Add(top);

            Label brand = new Label();
            brand.Text = "FastBoost";
            brand.Font = new Font("Microsoft YaHei UI", 16F, FontStyle.Bold);
            brand.ForeColor = Color.FromArgb(17, 24, 39);
            brand.AutoSize = true;
            brand.Location = new Point(20, 10);
            top.Controls.Add(brand);

            Label sub = new Label();
            sub.Text = "进程加速器 · 免安装绿色版 · Windows 10 · 双击左侧列表项可直接加速";
            sub.Font = new Font("Microsoft YaHei UI", 8.5F);
            sub.ForeColor = Color.FromArgb(107, 114, 128);
            sub.AutoSize = true;
            sub.Location = new Point(22, 42);
            top.Controls.Add(sub);

            lblStatus = new Label();
            lblStatus.Text = "";
            lblStatus.Font = new Font("Microsoft YaHei UI", 9F);
            lblStatus.ForeColor = Color.FromArgb(107, 114, 128);
            lblStatus.TextAlign = ContentAlignment.MiddleRight;
            lblStatus.SetBounds(540, 20, 440, 24);
            lblStatus.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            top.Controls.Add(lblStatus);

            split = new SplitContainer();
            split.Dock = DockStyle.Fill;
            split.Orientation = Orientation.Vertical;
            split.FixedPanel = FixedPanel.Panel1;
            split.SplitterWidth = 1;
            split.BackColor = Color.FromArgb(229, 231, 235);
            split.Panel1.BackColor = BgColor;
            split.Panel2.BackColor = BgColor;
            Controls.Add(split);
            split.BringToFront();
            split.SplitterDistance = 470;

            BuildLeft(split.Panel1);
            BuildRight(split.Panel2);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            float s = 1f;
            try { s = Native.GetDpiForWindow(Handle) / 96f; } catch (Exception) { }
            if (s <= 1.01f) s = 1f;
            dpiScale = s;
            if (s > 1.01f) ApplyDpiScale(s);
        }

        private void ApplyDpiScale(float s)
        {
            SuspendLayout();
            Scale(new SizeF(s, s));
            ClientSize = new Size((int)Math.Round(1000 * s), (int)Math.Round(660 * s));
            MinimumSize = new Size((int)Math.Round(900 * s), (int)Math.Round(560 * s));
            split.SplitterDistance = (int)Math.Round(470 * s);
            if (lst.Columns.Count == 3)
            {
                lst.Columns[0].Width = (int)Math.Round(236 * s);
                lst.Columns[1].Width = (int)Math.Round(86 * s);
                lst.Columns[2].Width = (int)Math.Round(62 * s);
            }
            icons.ImageSize = new Size((int)Math.Round(20 * s), (int)Math.Round(20 * s));
            lst.SmallImageList = null;
            lst.SmallImageList = icons;
            lst.Font = new Font("Microsoft YaHei UI", 9F);
            ResumeLayout(true);
            RefreshList();
            if (lst.Items.Count > 0) lst.Items[0].Selected = true;
        }

        private void BuildLeft(Panel host)
        {
            panelLeftHead = new Panel();
            panelLeftHead.Dock = DockStyle.Top;
            panelLeftHead.Height = 90;
            panelLeftHead.BackColor = BgColor;
            host.Controls.Add(panelLeftHead);

            txtFilter = new TextBox();
            txtFilter.SetBounds(14, 12, 440, 26);
            txtFilter.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            txtFilter.ForeColor = Color.FromArgb(107, 114, 128);
            txtFilter.Text = "搜索已添加的程序…";
            txtFilter.GotFocus += delegate
            {
                if (txtFilter.Text == "搜索已添加的程序…")
                {
                    txtFilter.Text = "";
                    txtFilter.ForeColor = Color.Black;
                }
            };
            txtFilter.LostFocus += delegate
            {
                if (txtFilter.Text.Trim().Length == 0)
                {
                    txtFilter.ForeColor = Color.FromArgb(107, 114, 128);
                    txtFilter.Text = "搜索已添加的程序…";
                }
            };
            txtFilter.TextChanged += delegate { RefreshFilter(); };
            panelLeftHead.Controls.Add(txtFilter);

            btnAddFile = MakeButton("＋ 添加 EXE", 14, 48, 140, Accent, Color.White);
            btnAddFile.Click += delegate { AddByFile(); };
            panelLeftHead.Controls.Add(btnAddFile);

            btnAddProc = MakeButton("从进程添加", 162, 48, 120, Color.White, TextDark);
            btnAddProc.FlatAppearance.BorderColor = Color.FromArgb(209, 213, 219);
            btnAddProc.Click += delegate { AddByProcess(); };
            panelLeftHead.Controls.Add(btnAddProc);

            btnRemove = MakeButton("移除", 290, 48, 74, Color.White, Color.FromArgb(220, 38, 38));
            btnRemove.FlatAppearance.BorderColor = Color.FromArgb(229, 231, 235);
            btnRemove.Click += delegate { RemoveCurrent(); };
            panelLeftHead.Controls.Add(btnRemove);

            icons = new ImageList();
            icons.ImageSize = new Size(20, 20);
            icons.ColorDepth = ColorDepth.Depth32Bit;

            lst = new ListView();
            lst.Dock = DockStyle.Fill;
            lst.View = View.Details;
            lst.FullRowSelect = true;
            lst.MultiSelect = false;
            lst.HideSelection = false;
            lst.BorderStyle = BorderStyle.None;
            lst.BackColor = Color.White;
            lst.Font = new Font("Microsoft YaHei UI", 9F);
            lst.SmallImageList = icons;
            lst.Columns.Add("程序", 236);
            lst.Columns.Add("状态", 86);
            lst.Columns.Add("PID", 62);
            lst.SelectedIndexChanged += delegate { BindRule(CurrentRule()); };
            lst.DoubleClick += delegate { DoBoost(); };
            host.Controls.Add(lst);
            lst.BringToFront();

            Panel pad = new Panel();
            pad.Dock = DockStyle.Bottom;
            pad.Height = 8;
            pad.BackColor = BgColor;
            host.Controls.Add(pad);
        }

        private void BuildRight(Panel host)
        {
            rightPanel = new Panel();
            rightPanel.Dock = DockStyle.Fill;
            rightPanel.AutoScroll = false;
            rightPanel.BackColor = BgColor;
            host.Controls.Add(rightPanel);

            lblRuleTitle = new Label();
            lblRuleTitle.Text = "加速规则";
            lblRuleTitle.Font = new Font("Microsoft YaHei UI", 13F, FontStyle.Bold);
            lblRuleTitle.ForeColor = Color.FromArgb(17, 24, 39);
            lblRuleTitle.AutoSize = true;
            lblRuleTitle.Location = new Point(18, 8);
            rightPanel.Controls.Add(lblRuleTitle);

            Label sub = new Label();
            sub.Text = "先在左侧选中一个程序，下面的规则会随程序一起保存";
            sub.Font = new Font("Microsoft YaHei UI", 8.5F);
            sub.ForeColor = Color.FromArgb(107, 114, 128);
            sub.AutoSize = true;
            sub.Location = new Point(20, 36);
            rightPanel.Controls.Add(sub);

            gbCpu = new GroupBox();
            gbCpu.Text = " CPU ";
            gbCpu.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold);
            gbCpu.ForeColor = TextDark;
            gbCpu.SetBounds(16, 56, 500, 156);
            gbCpu.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            rightPanel.Controls.Add(gbCpu);

            Label lp = new Label();
            lp.Text = "进程优先级";
            lp.AutoSize = true;
            lp.Font = new Font("Microsoft YaHei UI", 9F);
            lp.ForeColor = TextDark;
            lp.Location = new Point(16, 24);
            gbCpu.Controls.Add(lp);

            cboPriority = new ComboBox();
            cboPriority.DropDownStyle = ComboBoxStyle.DropDownList;
            cboPriority.SetBounds(112, 20, 180, 26);
            cboPriority.Items.Add("普通");
            cboPriority.Items.Add("高于正常");
            cboPriority.Items.Add("高");
            cboPriority.SelectedIndex = 2;
            cboPriority.SelectedIndexChanged += delegate { SaveCurrent(); };
            gbCpu.Controls.Add(cboPriority);

            Label la = new Label();
            la.Text = "CPU 绑核";
            la.AutoSize = true;
            la.Font = new Font("Microsoft YaHei UI", 9F);
            la.ForeColor = TextDark;
            la.Location = new Point(16, 56);
            gbCpu.Controls.Add(la);

            chkNoLimit = new CheckBox();
            chkNoLimit.Text = "不限制（使用全部核心）";
            chkNoLimit.AutoSize = true;
            chkNoLimit.Font = new Font("Microsoft YaHei UI", 9F);
            chkNoLimit.Location = new Point(112, 54);
            chkNoLimit.CheckedChanged += delegate
            {
                flpCores.Enabled = !chkNoLimit.Checked;
                SaveCurrent();
            };
            gbCpu.Controls.Add(chkNoLimit);

            flpCores = new FlowLayoutPanel();
            flpCores.SetBounds(112, 76, 372, 68);
            flpCores.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            flpCores.AutoScroll = true;
            flpCores.WrapContents = true;
            flpCores.BackColor = Color.White;
            flpCores.BorderStyle = BorderStyle.FixedSingle;
            flpCores.Font = new Font("Microsoft YaHei UI", 8.5F);
            gbCpu.Controls.Add(flpCores);

            int cores = Environment.ProcessorCount;
            if (cores > 64) cores = 64;
            for (int i = 0; i < cores; i++)
            {
                CheckBox cb = new CheckBox();
                cb.Text = "CPU" + i;
                cb.AutoSize = true;
                cb.Margin = new Padding(6, 4, 2, 2);
                cb.Tag = i;
                cb.CheckedChanged += delegate { SaveCurrent(); };
                flpCores.Controls.Add(cb);
            }

            gbMem = new GroupBox();
            gbMem.Text = " 内存 / IO / 调度 ";
            gbMem.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold);
            gbMem.ForeColor = TextDark;
            gbMem.SetBounds(16, 218, 500, 120);
            gbMem.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            rightPanel.Controls.Add(gbMem);

            chkTrim = MakeCheck("清理内存工作集（EmptyWorkingSet）", 16, 24);
            gbMem.Controls.Add(chkTrim);
            chkIo = MakeCheck("提升 IO 优先级", 270, 24);
            gbMem.Controls.Add(chkIo);
            chkThrottle = MakeCheck("关闭 Windows 电源节流", 16, 52);
            gbMem.Controls.Add(chkThrottle);
            chkAwake = MakeCheck("加速期间阻止睡眠 / 熄屏", 270, 52);
            gbMem.Controls.Add(chkAwake);
            chkAutoStart = MakeCheck("未运行时自动启动该程序", 16, 80);
            gbMem.Controls.Add(chkAutoStart);

            gbGlobal = new GroupBox();
            gbGlobal.Text = " 全局 ";
            gbGlobal.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold);
            gbGlobal.ForeColor = TextDark;
            gbGlobal.SetBounds(16, 344, 500, 82);
            gbGlobal.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            rightPanel.Controls.Add(gbGlobal);

            chkHighPerf = MakeCheck("把系统电源计划切到「高性能」覆盖（所有程序生效）", 16, 22);
            chkHighPerf.CheckedChanged += delegate { SaveCurrent(); };
            gbGlobal.Controls.Add(chkHighPerf);

            chkMeasure = MakeCheck("加速后自动测帧数（采样 5 秒，出帧时间折线）", 16, 52);
            chkMeasure.CheckedChanged += delegate { SaveCurrent(); };
            gbGlobal.Controls.Add(chkMeasure);

            btnBoost = MakeButton("一键加速", 16, 432, 180, Accent, Color.White);
            btnBoost.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
            btnBoost.Height = 40;
            btnBoost.Click += delegate { DoBoost(); };
            rightPanel.Controls.Add(btnBoost);

            btnStop = MakeButton("停止加速", 206, 432, 120, Color.White, TextDark);
            btnStop.Height = 40;
            btnStop.FlatAppearance.BorderColor = Color.FromArgb(209, 213, 219);
            btnStop.Click += delegate { DoStop(); };
            rightPanel.Controls.Add(btnStop);

            Label lbLog = new Label();
            lbLog.Text = "运行日志";
            lbLog.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold);
            lbLog.ForeColor = TextDark;
            lbLog.AutoSize = true;
            lbLog.Location = new Point(18, 476);
            rightPanel.Controls.Add(lbLog);

            txtLog = new TextBox();
            txtLog.SetBounds(16, 500, 500, 88);
            txtLog.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            txtLog.Multiline = true;
            txtLog.ReadOnly = true;
            txtLog.ScrollBars = ScrollBars.Vertical;
            txtLog.BackColor = Color.White;
            txtLog.BorderStyle = BorderStyle.FixedSingle;
            txtLog.Font = new Font("Consolas", 8.5F);
            rightPanel.Controls.Add(txtLog);

            chkTrim.CheckedChanged += delegate { SaveCurrent(); };
            chkIo.CheckedChanged += delegate { SaveCurrent(); };
            chkThrottle.CheckedChanged += delegate { SaveCurrent(); };
            chkAwake.CheckedChanged += delegate { SaveCurrent(); };
            chkAutoStart.CheckedChanged += delegate { SaveCurrent(); };
        }

        private Button MakeButton(string text, int x, int y, int w, Color back, Color fore)
        {
            Button b = new Button();
            b.Text = text;
            b.SetBounds(x, y, w, 32);
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.BorderColor = back;
            b.BackColor = back;
            b.ForeColor = fore;
            b.Cursor = Cursors.Hand;
            b.Font = new Font("Microsoft YaHei UI", 9F);
            return b;
        }

        private CheckBox MakeCheck(string text, int x, int y)
        {
            CheckBox c = new CheckBox();
            c.Text = text;
            c.AutoSize = true;
            c.Location = new Point(x, y);
            c.Font = new Font("Microsoft YaHei UI", 9F);
            c.ForeColor = TextDark;
            return c;
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            int w = Math.Min(ClientSize.Width, wa.Width - 12);
            int h = Math.Min(ClientSize.Height, wa.Height - 40);
            ClientSize = new Size(w, h);
            split.SplitterDistance = (int)Math.Round(470 * dpiScale);
            Location = new Point(wa.Left + (wa.Width - Width) / 2, wa.Top + (wa.Height - Height) / 2);
            if (lst.Items.Count > 0) { lst.Items[0].Selected = true; lst.Items[0].Focused = true; }
            lst.Focus();
        }

        // ---------------- 列表 ----------------

        private void LoadRulesToList()
        {
            chkHighPerf.Checked = store.HighPerfOverlay;
            RefreshList();
            if (lst.Items.Count > 0)
            {
                lst.Items[0].Selected = true;
                lst.Items[0].Focused = true;
            }
            else
            {
                BindRule(null);
            }
        }

        private void RefreshList()
        {
            string key = txtFilter == null ? "" : txtFilter.Text.Trim();
            if (key == "搜索已添加的程序…") key = "";
            lst.BeginUpdate();
            lst.Items.Clear();
            items.Clear();
            foreach (AppRule r in store.Apps)
            {
                if (key.Length > 0 && r.Name.IndexOf(key, StringComparison.OrdinalIgnoreCase) < 0) continue;
                ListViewItem it = new ListViewItem(r.Name);
                it.SubItems.Add("未运行");
                it.SubItems.Add("-");
                it.Tag = r;
                string k = IconKey(r.Path);
                if (k != null) it.ImageKey = k;
                lst.Items.Add(it);
                items.Add(it);
            }
            lst.EndUpdate();
            UpdateStatusRow();
        }

        private string IconKey(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
            try
            {
                string key = path.ToLowerInvariant();
                if (!icons.Images.ContainsKey(key))
                {
                    Icon ico = Icon.ExtractAssociatedIcon(path);
                    if (ico == null) return null;
                    icons.Images.Add(key, ico.ToBitmap());
                }
                return key;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private void RefreshFilter()
        {
            RefreshList();
        }

        private AppRule CurrentRule()
        {
            if (lst.SelectedItems.Count == 0) return null;
            return (AppRule)lst.SelectedItems[0].Tag;
        }

        private void AddByFile()
        {
            OpenFileDialog dlg = new OpenFileDialog();
            dlg.Title = "选择要加速的程序";
            dlg.Filter = "可执行文件 (*.exe)|*.exe|所有文件 (*.*)|*.*";
            dlg.Multiselect = true;
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            foreach (string f in dlg.FileNames) AddRule(f, Path.GetFileNameWithoutExtension(f));
        }

        private void AddByProcess()
        {
            using (ProcessPicker pk = new ProcessPicker())
            {
                if (pk.ShowDialog(this) != DialogResult.OK) return;
                AddRule(pk.SelectedPath, pk.SelectedName);
            }
        }

        private void AddRule(string path, string name)
        {
            foreach (AppRule r in store.Apps)
            {
                if (string.Equals(r.Path, path, StringComparison.OrdinalIgnoreCase))
                {
                    Log("该程序已在列表中：" + name);
                    return;
                }
            }
            AppRule nr = new AppRule();
            nr.Path = path;
            nr.Name = name;
            store.Apps.Add(nr);
            store.Save();

            ListViewItem it = new ListViewItem(name);
            it.SubItems.Add("未运行");
            it.SubItems.Add("-");
            it.Tag = nr;
            string key = IconKey(path);
            if (key != null) it.ImageKey = key;
            lst.Items.Add(it);
            items.Add(it);
            it.Selected = true;
            lst.EnsureVisible(lst.Items.Count - 1);
            Log("已添加：" + name + "  →  " + path);
        }

        private void RemoveCurrent()
        {
            AppRule r = CurrentRule();
            if (r == null) r = current;
            if (r == null) { Log("请先在左侧选中一个程序"); return; }
            if (MessageBox.Show("从列表移除「" + r.Name + "」？\n（不会删除磁盘上的程序文件）", "确认",
                MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;
            store.Apps.Remove(r);
            store.Save();
            LoadRulesToList();
            Log("已移除：" + r.Name);
        }

        // ---------------- 规则 ----------------

        private void BindRule(AppRule r)
        {
            syncing = true;
            current = r;
            if (r == null)
            {
                lblRuleTitle.Text = "加速规则";
                cboPriority.SelectedIndex = 0;
                chkNoLimit.Checked = true;
                chkTrim.Checked = false;
                chkIo.Checked = false;
                chkThrottle.Checked = false;
                chkAwake.Checked = false;
                chkAutoStart.Checked = false;
                chkMeasure.Checked = false;
                foreach (Control c in flpCores.Controls) ((CheckBox)c).Checked = false;
            }
            else
            {
                lblRuleTitle.Text = "加速规则 · " + r.Name;
                if (r.Priority == "高") cboPriority.SelectedIndex = 2;
                else if (r.Priority == "高于正常") cboPriority.SelectedIndex = 1;
                else cboPriority.SelectedIndex = 0;

                long mask = BoostEngine.ParseMask(r.AffinityMask);
                chkNoLimit.Checked = mask == 0;
                int idx = 0;
                foreach (Control c in flpCores.Controls)
                {
                    CheckBox cb = (CheckBox)c;
                    cb.Checked = (mask & (1L << idx)) != 0;
                    idx++;
                }
                chkTrim.Checked = r.TrimWorkingSet;
                chkIo.Checked = r.IoHigh;
                chkThrottle.Checked = r.NoPowerThrottle;
                chkAwake.Checked = r.KeepAwake;
                chkAutoStart.Checked = r.AutoStart;
                chkMeasure.Checked = r.MeasureFps;
            }
            flpCores.Enabled = !chkNoLimit.Checked;
            syncing = false;
        }

        private void SaveCurrent()
        {
            if (syncing) return;
            store.HighPerfOverlay = chkHighPerf.Checked;
            if (current != null)
            {
                if (cboPriority.SelectedIndex == 2) current.Priority = "高";
                else if (cboPriority.SelectedIndex == 1) current.Priority = "高于正常";
                else current.Priority = "普通";

                if (chkNoLimit.Checked)
                {
                    current.AffinityMask = "";
                }
                else
                {
                    long mask = 0;
                    int idx = 0;
                    foreach (Control c in flpCores.Controls)
                    {
                        CheckBox cb = (CheckBox)c;
                        if (cb.Checked) mask |= (1L << idx);
                        idx++;
                    }
                    current.AffinityMask = mask == 0 ? "" : "0x" + mask.ToString("X");
                }
                current.TrimWorkingSet = chkTrim.Checked;
                current.IoHigh = chkIo.Checked;
                current.NoPowerThrottle = chkThrottle.Checked;
                current.KeepAwake = chkAwake.Checked;
                current.AutoStart = chkAutoStart.Checked;
                current.MeasureFps = chkMeasure.Checked;
            }
            store.Save();
        }

        // ---------------- 加速 ----------------

        private Process FindProcess(AppRule r)
        {
            if (r == null || string.IsNullOrEmpty(r.Path)) return null;
            Process[] ps;
            try { ps = Process.GetProcessesByName(Path.GetFileNameWithoutExtension(r.Path)); }
            catch (Exception) { return null; }
            Process exact = null;
            foreach (Process p in ps)
            {
                try
                {
                    if (exact == null && string.Equals(p.MainModule.FileName, r.Path, StringComparison.OrdinalIgnoreCase))
                        exact = p;
                }
                catch (Exception) { }
            }
            return exact;
        }

        private void DoBoost()
        {
            AppRule r = CurrentRule();
            if (r == null) r = current;
            if (r == null) { Log("请先在左侧选中一个程序"); return; }
            SaveCurrent();

            Process p = FindProcess(r);
            if (p == null)
            {
                if (r.AutoStart && File.Exists(r.Path))
                {
                    try
                    {
                        Process.Start(r.Path);
                        Log("正在启动：" + r.Name + "，稍候应用规则…");
                        Application.DoEvents();
                        System.Threading.Thread.Sleep(1200);
                        p = FindProcess(r);
                    }
                    catch (Exception ex)
                    {
                        Log("启动失败：" + ex.Message);
                        return;
                    }
                }
                if (p == null)
                {
                    Log("× 「" + r.Name + "」当前没有运行。先启动它，或勾选「未运行时自动启动该程序」。");
                    return;
                }
            }

            Log("— 开始加速：" + r.Name);
            string outLog = BoostEngine.Apply(p, r, chkHighPerf.Checked);
            foreach (string line in outLog.Split(new string[] { "\r\n" }, StringSplitOptions.RemoveEmptyEntries))
                Log("  " + line.Trim());
            Log("— 加速完成");
            UpdateStatusRow();
            if (chkMeasure.Checked) StartMeasure(r);
        }

        private string PresentMonPath()
        {
            string p = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "PresentMon.exe");
            if (File.Exists(p)) return p;
            p = Path.Combine(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "工具"), "PresentMon.exe");
            if (File.Exists(p)) return p;
            return null;
        }

        private void StartMeasure(AppRule rule)
        {
            if (measuring) { Log("× 上一次采样还没结束，请稍等"); return; }
            string pm = PresentMonPath();
            if (pm == null)
            {
                Log("× 缺少 PresentMon.exe，测不了帧数。把它和 FastBoost.exe 放同一目录即可。");
                return;
            }
            measuring = true;
            btnBoost.Enabled = false;
            btnBoost.Text = "采样中…";
            Log("— 开始采样帧数：5 秒，目标 " + Path.GetFileName(rule.Path) + "（期间请保持该程序在前台运行）");

            AppRule r = rule;
            Thread th = new Thread(delegate()
            {
                string csv = Path.Combine(Path.GetTempPath(), "fastboost_fps_" + Guid.NewGuid().ToString("N") + ".csv");
                int exitCode = -1;
                string err = "";
                try
                {
                    ProcessStartInfo psi = new ProcessStartInfo();
                    psi.FileName = pm;
                    psi.Arguments = "--process_name \"" + Path.GetFileName(r.Path) + "\" --timed 5 --terminate_after_timed --output_file \"" + csv + "\" --no_console_stats";
                    psi.UseShellExecute = false;
                    psi.CreateNoWindow = true;
                    psi.WorkingDirectory = Path.GetDirectoryName(pm);
                    using (Process p = Process.Start(psi))
                    {
                        if (!p.WaitForExit(30000))
                        {
                            try { p.Kill(); } catch (Exception) { }
                            err = "采样进程超时被终止";
                        }
                        else
                        {
                            exitCode = p.ExitCode;
                        }
                    }
                }
                catch (Exception ex)
                {
                    err = ex.Message;
                }

                FpsStats st = null;
                try { if (File.Exists(csv)) st = ParseCsv(csv); }
                catch (Exception ex2) { err = ex2.Message; st = null; }
                try { if (File.Exists(csv)) File.Delete(csv); } catch (Exception) { }

                try
                {
                    BeginInvoke(new MethodInvoker(delegate { FinishMeasure(r, st, exitCode, err); }));
                }
                catch (Exception) { }
            });
            th.IsBackground = true;
            th.Start();
        }

        private void FinishMeasure(AppRule r, FpsStats st, int exitCode, string err)
        {
            measuring = false;
            btnBoost.Enabled = true;
            btnBoost.Text = "一键加速";

            if (st == null)
            {
                Log("× 本次没采到帧（退出码 " + exitCode + "）。常见原因：该程序不是 3D 渲染、走独占全屏、被反作弊保护，或采样期间已退出。");
                if (!string.IsNullOrEmpty(err)) Log("  细节：" + err);
                return;
            }

            Log("√ 采样完成：" + st.Frames + " 帧，平均 " + st.AvgFps.ToString("0.0") + " FPS，1% Low " + st.LowFps.ToString("0.0") + " FPS");

            string key = r.Path == null ? "" : r.Path.ToLowerInvariant();
            FpsStats prev = null;
            if (lastStats.ContainsKey(key)) prev = lastStats[key];
            lastStats[key] = st;

            using (ResultForm rf = new ResultForm(r.Name, st, prev, 5))
            {
                rf.ShowDialog(this);
                if (rf.RetestRequested) StartMeasure(r);
            }
        }

        private FpsStats ParseCsv(string path)
        {
            string[] lines = File.ReadAllLines(path);
            if (lines.Length < 2) return null;
            string[] head = lines[0].Split(',');
            int iMs = Array.IndexOf(head, "MsBetweenPresents");
            int iT = Array.IndexOf(head, "TimeInMs");
            if (iMs < 0) return null;

            List<double> vals = new List<double>();
            double t0 = -1, t1 = -1;
            for (int i = 1; i < lines.Length; i++)
            {
                string[] c = lines[i].Split(',');
                if (c.Length <= iMs) continue;
                double v;
                if (!double.TryParse(c[iMs], NumberStyles.Float, CultureInfo.InvariantCulture, out v)) continue;
                if (v <= 0 || v > 5000) continue;
                vals.Add(v);
                if (iT >= 0 && c.Length > iT)
                {
                    double t;
                    if (double.TryParse(c[iT], NumberStyles.Float, CultureInfo.InvariantCulture, out t))
                    {
                        if (t0 < 0) t0 = t;
                        t1 = t;
                    }
                }
            }
            if (vals.Count < 5) return null;

            FpsStats s = new FpsStats();
            s.Series = vals;
            s.Frames = vals.Count;
            s.Seconds = (t0 >= 0 && t1 > t0) ? (t1 - t0) / 1000.0 : 0;

            double sum = 0;
            for (int i = 0; i < vals.Count; i++) sum += vals[i];
            s.AvgMs = sum / vals.Count;
            s.AvgFps = 1000.0 / s.AvgMs;

            List<double> sorted = new List<double>(vals);
            sorted.Sort();
            s.WorstMs = sorted[sorted.Count - 1];
            s.WorstFps = 1000.0 / s.WorstMs;
            int idx = (int)Math.Floor((sorted.Count - 1) * 0.99);
            if (idx < 0) idx = 0;
            s.LowMs = sorted[idx];
            s.LowFps = 1000.0 / s.LowMs;
            return s;
        }

        private void DoStop()
        {
            AppRule r = CurrentRule();
            if (r == null) r = current;
            Process p = FindProcess(r);
            if (p == null) { Log("该程序未在运行，无需停止。"); return; }
            IntPtr h = Native.OpenProcess(Native.PROCESS_SET_INFORMATION | Native.PROCESS_QUERY_INFORMATION, false, p.Id);
            if (h == IntPtr.Zero) { Log("× 打开进程失败（" + Native.LastError() + "）"); return; }
            try
            {
                Native.SetPriorityClass(h, Native.NORMAL_PRIORITY_CLASS);
                IntPtr pm, sm;
                if (Native.GetProcessAffinityMask(h, out pm, out sm))
                    Native.SetProcessAffinityMask(h, sm);
                Native.PROCESS_POWER_THROTTLING_STATE st = new Native.PROCESS_POWER_THROTTLING_STATE();
                st.Version = Native.POWER_THROTTLING_VERSION;
                st.ControlMask = Native.POWER_THROTTLING_EXECUTION_SPEED;
                st.StateMask = Native.POWER_THROTTLING_EXECUTION_SPEED;
                Native.SetProcessInformation(h, Native.PROCESS_INFORMATION_CLASS_POWER_THROTTLING, ref st,
                    System.Runtime.InteropServices.Marshal.SizeOf(typeof(Native.PROCESS_POWER_THROTTLING_STATE)));
                Log("√ 已恢复：" + r.Name + "（优先级普通 / 全部核心 / 电源策略系统默认）");
            }
            finally
            {
                Native.CloseHandle(h);
            }
            BoostEngine.ReleaseKeepAwake();
            if (chkHighPerf.Checked) BoostEngine.ReleaseHighPerf();
        }

        private void UpdateStatusRow()
        {
            foreach (ListViewItem it in lst.Items)
            {
                AppRule r = (AppRule)it.Tag;
                Process p = FindProcess(r);
                if (p == null)
                {
                    it.SubItems[1].Text = "未运行";
                    it.SubItems[2].Text = "-";
                }
                else
                {
                    it.SubItems[1].Text = "运行中";
                    it.SubItems[2].Text = p.Id.ToString();
                }
            }
            int running = 0;
            foreach (ListViewItem it in lst.Items)
                if (it.SubItems[1].Text == "运行中") running++;
            lblStatus.Text = "已添加 " + store.Apps.Count + " 个程序 · 运行中 " + running;
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            try { UpdateStatusRow(); }
            catch (Exception) { }
        }

        private void Log(string line)
        {
            string s = DateTime.Now.ToString("HH:mm:ss") + "  " + line + "\r\n";
            txtLog.AppendText(s);
            if (txtLog.TextLength > 60000) txtLog.Text = txtLog.Text.Substring(txtLog.TextLength - 40000);
        }
    }
}
