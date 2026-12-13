using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace FastBoost
{
    public class ProcessPicker : Form
    {
        private TextBox txtSearch;
        private ListView lst;
        private List<Process> items = new List<Process>();

        public string SelectedPath = "";
        public string SelectedName = "";

        public ProcessPicker()
        {
            Text = "从运行中的进程添加";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(560, 470);
            MinimumSize = new Size(480, 380);
            Font = new Font("Microsoft YaHei UI", 9F);
            BackColor = Color.White;

            txtSearch = new TextBox();
            txtSearch.SetBounds(14, 14, 532, 26);
            txtSearch.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            txtSearch.TextChanged += delegate { Reload(); };
            Controls.Add(txtSearch);

            lst = new ListView();
            lst.SetBounds(14, 50, 532, 360);
            lst.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            lst.View = View.Details;
            lst.FullRowSelect = true;
            lst.MultiSelect = false;
            lst.HideSelection = false;
            lst.Columns.Add("进程名", 200);
            lst.Columns.Add("PID", 70);
            lst.Columns.Add("窗口标题", 240);
            lst.DoubleClick += delegate { Accept(); };
            Controls.Add(lst);

            Button ok = new Button();
            ok.Text = "添加到列表";
            ok.SetBounds(352, 420, 110, 32);
            ok.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            ok.Click += delegate { Accept(); };
            Controls.Add(ok);

            Button cancel = new Button();
            cancel.Text = "取消";
            cancel.SetBounds(470, 420, 76, 32);
            cancel.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            cancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(cancel);

            Reload();
        }

        private bool Match(Process p, string key)
        {
            string name = "";
            string title = "";
            try { name = p.ProcessName; } catch (Exception) { return false; }
            try { title = p.MainWindowTitle; } catch (Exception) { title = ""; }
            if (key.Length == 0) return true;
            return name.IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0
                || title.IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void Reload()
        {
            if (lst == null) return;
            string key = txtSearch == null ? "" : txtSearch.Text.Trim();
            lst.BeginUpdate();
            lst.Items.Clear();
            items.Clear();
            Process[] ps = Process.GetProcesses();
            Array.Sort(ps, delegate(Process a, Process b)
            {
                string an = "", bn = "";
                try { an = a.ProcessName; } catch (Exception) { }
                try { bn = b.ProcessName; } catch (Exception) { }
                return string.Compare(an, bn, StringComparison.OrdinalIgnoreCase);
            });
            foreach (Process p in ps)
            {
                if (!Match(p, key)) continue;
                string name = "", title = "";
                try { name = p.ProcessName; } catch (Exception) { }
                try { title = p.MainWindowTitle; } catch (Exception) { }
                ListViewItem it = new ListViewItem(name);
                it.SubItems.Add(p.Id.ToString());
                it.SubItems.Add(title);
                lst.Items.Add(it);
                items.Add(p);
            }
            lst.EndUpdate();
            if (lst.Items.Count > 0) lst.Items[0].Selected = true;
        }

        private void Accept()
        {
            if (lst.SelectedIndices.Count == 0) return;
            int idx = lst.SelectedIndices[0];
            if (idx < 0 || idx >= items.Count) return;
            Process p = items[idx];
            string path = "";
            try { path = p.MainModule.FileName; }
            catch (Exception) { path = ""; }
            if (string.IsNullOrEmpty(path))
            {
                MessageBox.Show("无法读取该进程的路径（可能是系统进程或权限不足）。\n请改用「添加 EXE」直接选择程序文件。",
                    "无法添加", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            SelectedPath = path;
            SelectedName = p.ProcessName;
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
