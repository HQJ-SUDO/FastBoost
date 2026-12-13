using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace FastBoost
{
    public class FpsStats
    {
        public int Frames;
        public double Seconds;
        public double AvgMs;
        public double AvgFps;
        public double LowMs;
        public double LowFps;
        public double WorstMs;
        public double WorstFps;
        public List<double> Series = new List<double>();
    }

    public class FrameChart : Panel
    {
        public List<double> Values = new List<double>();
        public double TargetMs = 16.667;

        private static readonly Color AxisColor = Color.FromArgb(148, 163, 184);
        private static readonly Color GridColor = Color.FromArgb(238, 241, 245);
        private static readonly Color LineColor = Color.FromArgb(37, 99, 235);
        private static readonly Color AreaColor = Color.FromArgb(219, 234, 254);
        private static readonly Color SpikeColor = Color.FromArgb(191, 219, 254);
        private static readonly Color RefColor = Color.FromArgb(239, 68, 68);

        public FrameChart()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = Color.White;
        }

        private float Y(double ms, double maxMs, RectangleF plot)
        {
            return plot.Bottom - (float)(ms / maxMs) * plot.Height;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(Color.White);

            using (Font axisFont = new Font("Microsoft YaHei UI", 7.5F))
            using (SolidBrush axisBrush = new SolidBrush(AxisColor))
            using (Pen gridPen = new Pen(GridColor, 1f))
            {
                RectangleF plot = new RectangleF(50, 14, Width - 66, Height - 40);
                if (plot.Width < 20 || plot.Height < 20) return;

                double maxMs = 33.34;
                for (int i = 0; i < Values.Count; i++) if (Values[i] > maxMs) maxMs = Values[i];
                maxMs = Math.Ceiling(maxMs / 10.0) * 10.0;
                if (maxMs < 33.34) maxMs = 33.34;

                int steps = 4;
                for (int i = 0; i <= steps; i++)
                {
                    double val = maxMs * i / steps;
                    float y = Y(val, maxMs, plot);
                    g.DrawLine(gridPen, plot.Left, y, plot.Right, y);
                    string lbl = val.ToString("0") + " ms";
                    SizeF sz = g.MeasureString(lbl, axisFont);
                    g.DrawString(lbl, axisFont, axisBrush, plot.Left - sz.Width - 6, y - sz.Height / 2f);
                }

                if (Values.Count > 1)
                {
                    int n = Values.Count;
                    int w = (int)Math.Floor(plot.Width);
                    if (w < 2) return;

                    if (n <= w)
                    {
                        PointF[] pts = new PointF[n];
                        for (int i = 0; i < n; i++)
                        {
                            float x = plot.Left + (n == 1 ? 0 : (float)i / (n - 1) * plot.Width);
                            pts[i] = new PointF(x, Y(Values[i], maxMs, plot));
                        }
                        using (SolidBrush area = new SolidBrush(Color.FromArgb(60, AreaColor)))
                        {
                            PointF[] poly = new PointF[n + 2];
                            Array.Copy(pts, poly, n);
                            poly[n] = new PointF(pts[n - 1].X, plot.Bottom);
                            poly[n + 1] = new PointF(pts[0].X, plot.Bottom);
                            g.FillPolygon(area, poly);
                        }
                        using (Pen line = new Pen(LineColor, 1.6f))
                        {
                            line.LineJoin = LineJoin.Round;
                            g.DrawLines(line, pts);
                        }
                    }
                    else
                    {
                        PointF[] avg = new PointF[w];
                        using (Pen spike = new Pen(SpikeColor, 1f))
                        {
                            for (int px = 0; px < w; px++)
                            {
                                int a = (int)((long)px * n / w);
                                int b = (int)((long)(px + 1) * n / w);
                                if (b <= a) b = a + 1;
                                if (b > n) b = n;
                                double mn = double.MaxValue, mx = 0, sum = 0;
                                for (int k = a; k < b; k++)
                                {
                                    double v = Values[k];
                                    if (v < mn) mn = v;
                                    if (v > mx) mx = v;
                                    sum += v;
                                }
                                float x = plot.Left + px + 0.5f;
                                float y1 = Y(mn, maxMs, plot);
                                float y2 = Y(mx, maxMs, plot);
                                if (y2 - y1 > 0.5f) g.DrawLine(spike, x, y1, x, y2);
                                avg[px] = new PointF(x, Y(sum / (b - a), maxMs, plot));
                            }
                        }
                        using (Pen line = new Pen(LineColor, 1.4f))
                        {
                            line.LineJoin = LineJoin.Round;
                            g.DrawLines(line, avg);
                        }
                    }
                }

                // 60FPS 基准线
                if (TargetMs <= maxMs)
                {
                    float yr = Y(TargetMs, maxMs, plot);
                    using (Pen refPen = new Pen(RefColor, 1f))
                    {
                        refPen.DashStyle = DashStyle.Dash;
                        g.DrawLine(refPen, plot.Left, yr, plot.Right, yr);
                    }
                    string lbl = "60 FPS";
                    SizeF sz = g.MeasureString(lbl, axisFont);
                    using (SolidBrush b2 = new SolidBrush(RefColor))
                        g.DrawString(lbl, axisFont, b2, plot.Right - sz.Width - 2, yr - sz.Height - 1);
                }
            }
        }
    }

    public class ResultForm : Form
    {
        private FpsStats stats;
        private FpsStats prev;
        private bool scaled;
        public bool RetestRequested;

        public ResultForm(string appName, FpsStats s, FpsStats previous, int seconds)
        {
            stats = s;
            prev = previous;
            AutoScaleMode = AutoScaleMode.None;
            Text = "帧数测试结果 · " + appName;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(780, 482);
            MinimumSize = new Size(620, 400);
            BackColor = Color.FromArgb(244, 246, 250);
            Font = new Font("Microsoft YaHei UI", 9F);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            try { Icon = new Icon(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "app.ico")); }
            catch (Exception) { }

            Label title = new Label();
            title.Text = "帧数测试结果";
            title.Font = new Font("Microsoft YaHei UI", 15F, FontStyle.Bold);
            title.ForeColor = Color.FromArgb(17, 24, 39);
            title.AutoSize = true;
            title.Location = new Point(20, 12);
            Controls.Add(title);

            Label sub = new Label();
            string sec = stats.Seconds > 0 ? stats.Seconds.ToString("0.0") : seconds.ToString("0.0");
            sub.Text = appName + " · 采样 " + sec + " 秒 · " + stats.Frames + " 帧";
            sub.Font = new Font("Microsoft YaHei UI", 8.5F);
            sub.ForeColor = Color.FromArgb(107, 114, 128);
            sub.AutoSize = true;
            sub.Location = new Point(22, 46);
            Controls.Add(sub);

            AddCard("平均帧率 (FPS)", stats.AvgFps, 20, 70);
            AddCard("平均帧时间", stats.AvgMs, 207, 70);
            AddCard("1% Low (FPS)", stats.LowFps, 394, 70);
            AddCard("最差一帧", stats.WorstMs, 581, 70);

            if (prev != null)
            {
                Label d = new Label();
                double delta = stats.AvgFps - prev.AvgFps;
                string sign = delta >= 0 ? "+" : "";
                d.Text = "与上一次相比：平均帧率 " + prev.AvgFps.ToString("0.0") + " → " + stats.AvgFps.ToString("0.0")
                    + "（" + sign + delta.ToString("0.0") + "）   1% Low " + prev.LowFps.ToString("0.0") + " → " + stats.LowFps.ToString("0.0");
                d.Font = new Font("Microsoft YaHei UI", 8.5F);
                d.ForeColor = delta >= 0 ? Color.FromArgb(22, 163, 74) : Color.FromArgb(220, 38, 38);
                d.AutoSize = true;
                d.Location = new Point(22, 156);
                Controls.Add(d);
            }

            FrameChart chart = new FrameChart();
            chart.SetBounds(20, 180, 740, 218);
            chart.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            chart.BorderStyle = BorderStyle.FixedSingle;
            chart.Values = stats.Series;
            Controls.Add(chart);

            Label legend = new Label();
            legend.Text = "细线＝每帧耗时波动（越低越稳）    实线＝该区间的平均值    红虚线＝60 FPS 基准（16.7ms）";
            legend.Font = new Font("Microsoft YaHei UI", 8F);
            legend.ForeColor = Color.FromArgb(148, 163, 184);
            legend.AutoSize = true;
            legend.Location = new Point(22, 404);
            Controls.Add(legend);

            Button retest = new Button();
            retest.Text = "再测一次";
            retest.SetBounds(20, 424, 120, 34);
            retest.FlatStyle = FlatStyle.Flat;
            retest.BackColor = Color.White;
            retest.ForeColor = Color.FromArgb(55, 65, 81);
            retest.FlatAppearance.BorderColor = Color.FromArgb(209, 213, 219);
            retest.Click += delegate { RetestRequested = true; Close(); };
            Controls.Add(retest);

            Button close = new Button();
            close.Text = "关闭";
            close.SetBounds(660, 424, 100, 34);
            close.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            close.FlatStyle = FlatStyle.Flat;
            close.BackColor = Color.FromArgb(37, 99, 235);
            close.ForeColor = Color.White;
            close.FlatAppearance.BorderColor = Color.FromArgb(37, 99, 235);
            close.Click += delegate { Close(); };
            Controls.Add(close);
        }

        private void AddCard(string name, double value, int x, int y)
        {
            Panel card = new Panel();
            card.SetBounds(x, y, 177, 76);
            card.BackColor = Color.White;
            card.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(Color.FromArgb(229, 231, 235), 1f))
                    e.Graphics.DrawRectangle(p, 0, 0, card.Width - 1, card.Height - 1);
            };
            Controls.Add(card);

            Label lbl = new Label();
            lbl.Text = name;
            lbl.Font = new Font("Microsoft YaHei UI", 8F);
            lbl.ForeColor = Color.FromArgb(107, 114, 128);
            lbl.AutoSize = true;
            lbl.Location = new Point(12, 10);
            card.Controls.Add(lbl);

            Label val = new Label();
            val.Text = value.ToString("0.0");
            val.Font = new Font("Microsoft YaHei UI", 19F, FontStyle.Bold);
            val.ForeColor = Color.FromArgb(17, 24, 39);
            val.AutoSize = true;
            val.Location = new Point(10, 30);
            card.Controls.Add(val);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            if (scaled) return;
            scaled = true;
            float s = 1f;
            try
            {
                uint dpi = Native.GetDpiForWindow(Handle);
                s = dpi / 96f;
            }
            catch (Exception) { }
            if (s <= 1.01f) return;
            SuspendLayout();
            Scale(new SizeF(s, s));
            ClientSize = new Size((int)Math.Round(780 * s), (int)Math.Round(482 * s));
            ResumeLayout(true);
        }
    }
}
