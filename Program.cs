using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AntigravitySkillsInstaller
{
    static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        static void Main(string[] args)
        {
            try { SetProcessDPIAware(); } catch { }
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls;

            bool autoStart = false;
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], "--auto", StringComparison.OrdinalIgnoreCase))
                {
                    autoStart = true;
                }
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new InstallerForm(autoStart));
        }
    }

    public class RoundedPanel : Panel
    {
        public int CornerRadius { get; set; }
        public Color BorderColor { get; set; }
        public Color FillColor { get; set; }

        public RoundedPanel()
        {
            CornerRadius = 10;
            BorderColor = Color.FromArgb(36, 44, 61);
            FillColor = Color.FromArgb(21, 26, 37);
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = CreateRoundedPath(rect, CornerRadius))
            using (SolidBrush brush = new SolidBrush(FillColor))
            using (Pen pen = new Pen(BorderColor, 1f))
            {
                e.Graphics.FillPath(brush, path);
                e.Graphics.DrawPath(pen, path);
            }
        }

        public static GraphicsPath CreateRoundedPath(Rectangle rect, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int d = Math.Max(1, radius * 2);
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    public class RoundedButton : Control
    {
        public int CornerRadius { get; set; }
        public Color NormalColor { get; set; }
        public Color HoverColor { get; set; }
        public Color PressedColor { get; set; }
        public Color DisabledColor { get; set; }
        public Color BorderColor { get; set; }
        public Color DisabledForeColor { get; set; }

        private bool isHover;
        private bool isPressed;

        public RoundedButton()
        {
            CornerRadius = 8;
            NormalColor = Color.FromArgb(59, 130, 246);
            HoverColor = Color.FromArgb(79, 146, 255);
            PressedColor = Color.FromArgb(37, 99, 235);
            DisabledColor = Color.FromArgb(30, 36, 50);
            BorderColor = Color.Transparent;
            DisabledForeColor = Color.FromArgb(100, 112, 136);
            ForeColor = Color.White;
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); isHover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); isHover = false; isPressed = false; Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && Enabled) { isPressed = true; Invalidate(); }
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (isPressed) { isPressed = false; Invalidate(); }
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);

            Color fill = !Enabled ? DisabledColor : (isPressed ? PressedColor : (isHover ? HoverColor : NormalColor));
            Color textCol = Enabled ? ForeColor : DisabledForeColor;

            using (GraphicsPath path = RoundedPanel.CreateRoundedPath(rect, CornerRadius))
            using (SolidBrush brush = new SolidBrush(fill))
            {
                e.Graphics.FillPath(brush, path);
                if (BorderColor != Color.Transparent)
                {
                    using (Pen pen = new Pen(BorderColor, 1f))
                    {
                        e.Graphics.DrawPath(pen, path);
                    }
                }
            }

            TextRenderer.DrawText(
                e.Graphics,
                Text,
                Font,
                ClientRectangle,
                textCol,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis
            );
        }
    }

    public class ModernProgressBar : Control
    {
        private int value;
        private bool indeterminate;
        private int marqueeOffset;
        private System.Windows.Forms.Timer timer;

        public Color TrackColor { get; set; }
        public Color FillStartColor { get; set; }
        public Color FillEndColor { get; set; }

        public int Value
        {
            get { return value; }
            set
            {
                int clamped = Math.Max(0, Math.Min(100, value));
                if (this.value != clamped)
                {
                    this.value = clamped;
                    Invalidate();
                }
            }
        }

        public bool Indeterminate
        {
            get { return indeterminate; }
            set
            {
                if (indeterminate == value) return;
                indeterminate = value;
                if (indeterminate) timer.Start();
                else timer.Stop();
                Invalidate();
            }
        }

        public ModernProgressBar()
        {
            TrackColor = Color.FromArgb(26, 32, 46);
            FillStartColor = Color.FromArgb(59, 130, 246);
            FillEndColor = Color.FromArgb(129, 140, 248);
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Height = 10;
            timer = new System.Windows.Forms.Timer();
            timer.Interval = 24;
            timer.Tick += (s, e) =>
            {
                marqueeOffset = (marqueeOffset + 6) % Math.Max(1, Width + 120);
                Invalidate();
            };
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && timer != null)
            {
                timer.Stop();
                timer.Dispose();
                timer = null;
            }
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle track = new Rectangle(0, 0, Width - 1, Height - 1);
            int radius = Math.Max(2, Height / 2);

            using (GraphicsPath trackPath = RoundedPanel.CreateRoundedPath(track, radius))
            using (SolidBrush trackBrush = new SolidBrush(TrackColor))
            {
                e.Graphics.FillPath(trackBrush, trackPath);
                e.Graphics.SetClip(trackPath);

                if (indeterminate)
                {
                    int segWidth = Math.Max(80, Width / 3);
                    int x = marqueeOffset - segWidth;
                    Rectangle seg = new Rectangle(x, 0, segWidth, Height);
                    using (LinearGradientBrush lgb = new LinearGradientBrush(seg, FillStartColor, FillEndColor, 0f))
                    {
                        e.Graphics.FillRectangle(lgb, seg);
                    }
                }
                else if (value > 0)
                {
                    int fillWidth = (int)Math.Round((Width * value) / 100.0);
                    if (fillWidth > 0)
                    {
                        Rectangle fillRect = new Rectangle(0, 0, Math.Max(Height, fillWidth), Height);
                        using (LinearGradientBrush lgb = new LinearGradientBrush(new Rectangle(0, 0, Math.Max(1, Width), Height), FillStartColor, FillEndColor, 0f))
                        {
                            e.Graphics.FillRectangle(lgb, fillRect);
                        }
                    }
                }

                e.Graphics.ResetClip();
            }
        }
    }

    public class InstallerForm : Form
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private const string DefaultRepo = "https://github.com/benjaminasterA/antigravity-awesome-skills";
        private const string BundledResourceName = "bundled-skills.zip";

        private TextBox txtRepo;
        private TextBox txtTarget;
        private RoundedButton btnBrowse;
        private CheckBox chkBundled;
        private CheckBox chkOverwrite;
        private RoundedButton btnInstall;
        private RoundedButton btnCancel;
        private RoundedButton btnOpenFolder;
        private ModernProgressBar progressBar;
        private Label lblStatus;
        private Label lblStatInstalled;
        private Label lblStatUpdated;
        private Label lblStatTotal;
        private TextBox txtLog;

        private CancellationTokenSource cts;
        private bool isRunning;
        private readonly bool autoStart;

        public InstallerForm(bool autoStart)
        {
            this.autoStart = autoStart;
            InitializeUi();
            RefreshCurrentSkillCount();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                int dark = 1;
                DwmSetWindowAttribute(this.Handle, 20, ref dark, sizeof(int));
            }
            catch { }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (autoStart)
            {
                StartInstall();
            }
        }

        private void InitializeUi()
        {
            Color bg = Color.FromArgb(13, 16, 23);
            Color cardBg = Color.FromArgb(21, 26, 37);
            Color inputBg = Color.FromArgb(15, 19, 28);
            Color border = Color.FromArgb(36, 44, 61);
            Color fg = Color.FromArgb(241, 245, 249);
            Color muted = Color.FromArgb(148, 163, 184);
            Color accent = Color.FromArgb(59, 130, 246);
            Color emerald = Color.FromArgb(52, 211, 153);
            Color amber = Color.FromArgb(251, 191, 36);
            Color sky = Color.FromArgb(96, 165, 250);

            this.Text = "Antigravity Skills Installer";
            this.ClientSize = new Size(700, 560);
            this.MinimumSize = new Size(660, 530);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = bg;
            this.ForeColor = fg;
            this.Font = new Font("Segoe UI", 9.5f);

            // Header Logo Box
            Panel logoBox = new Panel();
            logoBox.Location = new Point(26, 22);
            logoBox.Size = new Size(44, 44);
            logoBox.BackColor = Color.Transparent;
            logoBox.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle r = new Rectangle(0, 0, 43, 43);
                using (GraphicsPath path = RoundedPanel.CreateRoundedPath(r, 11))
                using (LinearGradientBrush brush = new LinearGradientBrush(r, Color.FromArgb(59, 130, 246), Color.FromArgb(139, 92, 246), 45f))
                {
                    e.Graphics.FillPath(brush, path);
                }
                // Stylized "A" / spark chevron
                using (Pen pen = new Pen(Color.White, 2.6f))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    pen.LineJoin = LineJoin.Round;
                    e.Graphics.DrawLines(pen, new PointF[] {
                        new PointF(13f, 31f),
                        new PointF(22f, 12f),
                        new PointF(31f, 31f)
                    });
                    e.Graphics.DrawLine(pen, new PointF(16.5f, 25f), new PointF(27.5f, 25f));
                }
            };
            this.Controls.Add(logoBox);

            Label lblTitle = new Label();
            lblTitle.Text = "Antigravity Skills Installer";
            lblTitle.Font = new Font("Segoe UI Semibold", 15.5f);
            lblTitle.ForeColor = fg;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(82, 18);
            this.Controls.Add(lblTitle);

            Label lblSubtitle = new Label();
            lblSubtitle.Text = "One-click installer for 876+ Antigravity agent skills on Windows";
            lblSubtitle.ForeColor = muted;
            lblSubtitle.AutoSize = true;
            lblSubtitle.Location = new Point(84, 47);
            this.Controls.Add(lblSubtitle);

            // Version Pill
            RoundedPanel versionPill = new RoundedPanel();
            versionPill.Size = new Size(102, 26);
            versionPill.Location = new Point(572, 28);
            versionPill.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            versionPill.CornerRadius = 13;
            versionPill.FillColor = Color.FromArgb(24, 33, 52);
            versionPill.BorderColor = Color.FromArgb(46, 62, 94);
            Label lblVer = new Label();
            lblVer.Text = "v1.0 · Win64";
            lblVer.Font = new Font("Segoe UI Semibold", 8.2f);
            lblVer.ForeColor = sky;
            lblVer.Dock = DockStyle.Fill;
            lblVer.TextAlign = ContentAlignment.MiddleCenter;
            versionPill.Controls.Add(lblVer);
            this.Controls.Add(versionPill);

            // Configuration Card
            RoundedPanel configCard = new RoundedPanel();
            configCard.Location = new Point(26, 84);
            configCard.Size = new Size(648, 178);
            configCard.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            configCard.FillColor = cardBg;
            configCard.BorderColor = border;
            configCard.CornerRadius = 12;
            this.Controls.Add(configCard);

            Label lblRepo = new Label();
            lblRepo.Text = "GitHub Repository or ZIP Archive URL";
            lblRepo.Font = new Font("Segoe UI Semibold", 8.8f);
            lblRepo.ForeColor = muted;
            lblRepo.AutoSize = true;
            lblRepo.Location = new Point(18, 14);
            configCard.Controls.Add(lblRepo);

            txtRepo = new TextBox();
            txtRepo.Text = DefaultRepo;
            txtRepo.Location = new Point(18, 35);
            txtRepo.Size = new Size(612, 26);
            txtRepo.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            txtRepo.BackColor = inputBg;
            txtRepo.ForeColor = fg;
            txtRepo.BorderStyle = BorderStyle.FixedSingle;
            configCard.Controls.Add(txtRepo);

            Label lblTarget = new Label();
            lblTarget.Text = "Antigravity Global Skills Folder";
            lblTarget.Font = new Font("Segoe UI Semibold", 8.8f);
            lblTarget.ForeColor = muted;
            lblTarget.AutoSize = true;
            lblTarget.Location = new Point(18, 70);
            configCard.Controls.Add(lblTarget);

            string defaultTarget = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                ".gemini", "config", "skills"
            );

            txtTarget = new TextBox();
            txtTarget.Text = defaultTarget;
            txtTarget.Location = new Point(18, 91);
            txtTarget.Size = new Size(524, 26);
            txtTarget.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            txtTarget.BackColor = inputBg;
            txtTarget.ForeColor = fg;
            txtTarget.BorderStyle = BorderStyle.FixedSingle;
            txtTarget.TextChanged += (s, e) => RefreshCurrentSkillCount();
            configCard.Controls.Add(txtTarget);

            btnBrowse = new RoundedButton();
            btnBrowse.Text = "Browse";
            btnBrowse.Font = new Font("Segoe UI Semibold", 8.8f);
            btnBrowse.Location = new Point(550, 90);
            btnBrowse.Size = new Size(80, 26);
            btnBrowse.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnBrowse.CornerRadius = 6;
            btnBrowse.NormalColor = Color.FromArgb(30, 38, 54);
            btnBrowse.HoverColor = Color.FromArgb(42, 52, 74);
            btnBrowse.PressedColor = Color.FromArgb(24, 30, 44);
            btnBrowse.BorderColor = border;
            btnBrowse.Click += BtnBrowse_Click;
            configCard.Controls.Add(btnBrowse);

            chkBundled = new CheckBox();
            chkBundled.Text = "Include bundled extra skills (antislop, computer-use)";
            chkBundled.ForeColor = fg;
            chkBundled.AutoSize = true;
            chkBundled.Location = new Point(18, 127);
            chkBundled.Checked = true;
            configCard.Controls.Add(chkBundled);

            chkOverwrite = new CheckBox();
            chkOverwrite.Text = "Overwrite existing skills (update already installed skills)";
            chkOverwrite.ForeColor = muted;
            chkOverwrite.AutoSize = true;
            chkOverwrite.Location = new Point(18, 150);
            chkOverwrite.Checked = false;
            configCard.Controls.Add(chkOverwrite);

            // Stats Strip (3 Metric Tiles)
            TableLayoutPanel statsGrid = new TableLayoutPanel();
            statsGrid.Location = new Point(26, 274);
            statsGrid.Size = new Size(648, 60);
            statsGrid.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            statsGrid.ColumnCount = 3;
            statsGrid.RowCount = 1;
            statsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            statsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            statsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34f));
            statsGrid.BackColor = Color.Transparent;
            this.Controls.Add(statsGrid);

            lblStatInstalled = CreateMetricTile(statsGrid, 0, "NEWLY INSTALLED", "0", emerald, cardBg, border, muted);
            lblStatUpdated = CreateMetricTile(statsGrid, 1, "UPDATED / SKIPPED", "0 / 0", amber, cardBg, border, muted);
            lblStatTotal = CreateMetricTile(statsGrid, 2, "TOTAL IN FOLDER", "0", sky, cardBg, border, muted);

            // Action Buttons
            btnInstall = new RoundedButton();
            btnInstall.Text = "Install All Skills";
            btnInstall.Font = new Font("Segoe UI Semibold", 9.8f);
            btnInstall.Location = new Point(26, 348);
            btnInstall.Size = new Size(195, 38);
            btnInstall.CornerRadius = 9;
            btnInstall.NormalColor = accent;
            btnInstall.HoverColor = Color.FromArgb(79, 146, 255);
            btnInstall.PressedColor = Color.FromArgb(37, 99, 235);
            btnInstall.Click += (s, e) => StartInstall();
            this.Controls.Add(btnInstall);

            btnCancel = new RoundedButton();
            btnCancel.Text = "Cancel";
            btnCancel.Font = new Font("Segoe UI Semibold", 9.2f);
            btnCancel.Location = new Point(231, 348);
            btnCancel.Size = new Size(92, 38);
            btnCancel.CornerRadius = 9;
            btnCancel.NormalColor = cardBg;
            btnCancel.HoverColor = Color.FromArgb(34, 42, 60);
            btnCancel.PressedColor = Color.FromArgb(18, 22, 32);
            btnCancel.BorderColor = border;
            btnCancel.Enabled = false;
            btnCancel.Click += (s, e) => { if (cts != null) cts.Cancel(); };
            this.Controls.Add(btnCancel);

            btnOpenFolder = new RoundedButton();
            btnOpenFolder.Text = "Open Skills Folder";
            btnOpenFolder.Font = new Font("Segoe UI Semibold", 9.2f);
            btnOpenFolder.Location = new Point(524, 348);
            btnOpenFolder.Size = new Size(150, 38);
            btnOpenFolder.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnOpenFolder.CornerRadius = 9;
            btnOpenFolder.NormalColor = cardBg;
            btnOpenFolder.HoverColor = Color.FromArgb(34, 42, 60);
            btnOpenFolder.PressedColor = Color.FromArgb(18, 22, 32);
            btnOpenFolder.BorderColor = border;
            btnOpenFolder.Click += BtnOpenFolder_Click;
            this.Controls.Add(btnOpenFolder);

            // Progress Section
            lblStatus = new Label();
            lblStatus.Text = "Ready. Click \"Install All Skills\" to download and install into Antigravity.";
            lblStatus.ForeColor = muted;
            lblStatus.Location = new Point(26, 398);
            lblStatus.Size = new Size(648, 20);
            lblStatus.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            this.Controls.Add(lblStatus);

            progressBar = new ModernProgressBar();
            progressBar.Location = new Point(26, 422);
            progressBar.Size = new Size(648, 10);
            progressBar.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            this.Controls.Add(progressBar);

            // Log Console Card
            RoundedPanel logCard = new RoundedPanel();
            logCard.Location = new Point(26, 444);
            logCard.Size = new Size(648, 96);
            logCard.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            logCard.FillColor = Color.FromArgb(10, 12, 18);
            logCard.BorderColor = border;
            logCard.CornerRadius = 10;
            logCard.Padding = new Padding(10, 8, 10, 8);
            this.Controls.Add(logCard);

            txtLog = new TextBox();
            txtLog.Multiline = true;
            txtLog.ReadOnly = true;
            txtLog.ScrollBars = ScrollBars.Vertical;
            txtLog.Dock = DockStyle.Fill;
            txtLog.BackColor = Color.FromArgb(10, 12, 18);
            txtLog.ForeColor = Color.FromArgb(180, 194, 218);
            txtLog.BorderStyle = BorderStyle.None;
            txtLog.Font = new Font("Consolas", 8.5f);
            logCard.Controls.Add(txtLog);
        }

        private Label CreateMetricTile(TableLayoutPanel parent, int col, string caption, string initialValue, Color valueColor, Color cardBg, Color border, Color muted)
        {
            RoundedPanel tile = new RoundedPanel();
            tile.Dock = DockStyle.Fill;
            tile.Margin = new Padding(col == 0 ? 0 : 5, 0, col == 2 ? 0 : 5, 0);
            tile.FillColor = cardBg;
            tile.BorderColor = border;
            tile.CornerRadius = 10;

            Label lblCap = new Label();
            lblCap.Text = caption;
            lblCap.Font = new Font("Segoe UI Semibold", 7.4f);
            lblCap.ForeColor = muted;
            lblCap.AutoSize = true;
            lblCap.Location = new Point(14, 9);
            tile.Controls.Add(lblCap);

            Label lblVal = new Label();
            lblVal.Text = initialValue;
            lblVal.Font = new Font("Segoe UI Semibold", 13.5f);
            lblVal.ForeColor = valueColor;
            lblVal.AutoSize = true;
            lblVal.Location = new Point(12, 26);
            tile.Controls.Add(lblVal);

            parent.Controls.Add(tile, col, 0);
            return lblVal;
        }

        private void RefreshCurrentSkillCount()
        {
            string target = txtTarget != null ? txtTarget.Text.Trim() : "";
            int count = CountSkillsInFolder(target);
            if (lblStatTotal != null)
            {
                lblStatTotal.Text = count.ToString();
            }
        }

        private static int CountSkillsInFolder(string targetDir)
        {
            if (string.IsNullOrEmpty(targetDir) || !Directory.Exists(targetDir)) return 0;
            int count = 0;
            try
            {
                foreach (string dir in Directory.GetDirectories(targetDir))
                {
                    if (File.Exists(Path.Combine(dir, "SKILL.md")))
                    {
                        count++;
                    }
                }
            }
            catch { }
            return count;
        }

        private void BtnBrowse_Click(object sender, EventArgs e)
        {
            using (FolderBrowserDialog dlg = new FolderBrowserDialog())
            {
                dlg.Description = "Select your Antigravity skills destination folder";
                if (Directory.Exists(txtTarget.Text))
                {
                    dlg.SelectedPath = txtTarget.Text;
                }
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    txtTarget.Text = dlg.SelectedPath;
                }
            }
        }

        private void BtnOpenFolder_Click(object sender, EventArgs e)
        {
            string target = txtTarget.Text.Trim();
            if (string.IsNullOrEmpty(target)) return;
            try
            {
                if (!Directory.Exists(target)) Directory.CreateDirectory(target);
                Process.Start("explorer.exe", "\"" + target + "\"");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Could not open folder: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void AppendLog(string message)
        {
            if (this.IsDisposed) return;
            if (this.InvokeRequired)
            {
                this.BeginInvoke(new Action<string>(AppendLog), message);
                return;
            }
            txtLog.AppendText(string.Format("[{0:HH:mm:ss}] {1}{2}", DateTime.Now, message, Environment.NewLine));
        }

        private void SetStatus(string text, int progressPercent, bool indeterminate)
        {
            if (this.IsDisposed) return;
            if (this.InvokeRequired)
            {
                this.BeginInvoke(new Action<string, int, bool>(SetStatus), text, progressPercent, indeterminate);
                return;
            }
            lblStatus.Text = text;
            progressBar.Indeterminate = indeterminate;
            if (!indeterminate)
            {
                progressBar.Value = progressPercent;
            }
        }

        private void UpdateStats(int installed, int updated, int skipped, int totalInTarget)
        {
            if (this.IsDisposed) return;
            if (this.InvokeRequired)
            {
                this.BeginInvoke(new Action<int, int, int, int>(UpdateStats), installed, updated, skipped, totalInTarget);
                return;
            }
            lblStatInstalled.Text = installed.ToString();
            lblStatUpdated.Text = string.Format("{0} / {1}", updated, skipped);
            lblStatTotal.Text = totalInTarget.ToString();
        }

        private void SetBusy(bool busy)
        {
            isRunning = busy;
            btnInstall.Enabled = !busy;
            btnBrowse.Enabled = !busy;
            txtRepo.Enabled = !busy;
            txtTarget.Enabled = !busy;
            chkBundled.Enabled = !busy;
            chkOverwrite.Enabled = !busy;
            btnCancel.Enabled = busy;
        }

        private static string ResolveZipUrl(string input)
        {
            string url = (input ?? "").Trim();
            if (url.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
            {
                return url;
            }
            if (url.EndsWith(".git", StringComparison.OrdinalIgnoreCase))
            {
                url = url.Substring(0, url.Length - 4);
            }
            url = url.TrimEnd('/');
            return url + "/archive/refs/heads/main.zip";
        }

        private async void StartInstall()
        {
            if (isRunning) return;

            string repoInput = txtRepo.Text.Trim();
            string targetDir = txtTarget.Text.Trim();
            bool includeBundled = chkBundled.Checked;
            bool overwrite = chkOverwrite.Checked;

            if (string.IsNullOrEmpty(repoInput) || string.IsNullOrEmpty(targetDir))
            {
                MessageBox.Show(this, "Repository URL and destination folder cannot be empty.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string zipUrl = ResolveZipUrl(repoInput);
            txtLog.Clear();
            UpdateStats(0, 0, 0, CountSkillsInFolder(targetDir));
            SetBusy(true);
            cts = new CancellationTokenSource();
            CancellationToken token = cts.Token;

            string tempZip = Path.Combine(Path.GetTempPath(), "antigravity-skills-" + Guid.NewGuid().ToString("N") + ".zip");

            try
            {
                AppendLog("Archive URL: " + zipUrl);
                AppendLog("Destination: " + targetDir);
                SetStatus("Connecting to GitHub and downloading skills archive...", 0, true);

                await DownloadFileAsync(zipUrl, tempZip, token);
                token.ThrowIfCancellationRequested();

                AppendLog("Download complete. Extracting valid skills...");
                SetStatus("Extracting skills into Antigravity...", 0, false);

                InstallSummary summary = await Task.Run(() =>
                {
                    InstallSummary s = ExtractSkillsFromRepoZip(tempZip, targetDir, overwrite, token);
                    if (includeBundled)
                    {
                        ExtractBundledSkills(targetDir, overwrite, s, token);
                    }
                    s.TotalInTarget = CountSkillsInFolder(targetDir);
                    return s;
                }, token);

                UpdateStats(summary.Installed, summary.Updated, summary.Skipped, summary.TotalInTarget);
                SetStatus(
                    string.Format("Completed! Installed: {0} | Updated: {1} | Skipped: {2} | Total in folder: {3}",
                        summary.Installed, summary.Updated, summary.Skipped, summary.TotalInTarget),
                    100,
                    false
                );
                AppendLog(string.Format("DONE! Installed: {0} | Updated: {1} | Skipped: {2} | Total skills: {3}",
                    summary.Installed, summary.Updated, summary.Skipped, summary.TotalInTarget));
                AppendLog("Open a new chat or restart Antigravity to load all installed skills.");
            }
            catch (OperationCanceledException)
            {
                SetStatus("Installation cancelled.", 0, false);
                AppendLog("Installation cancelled by user.");
            }
            catch (Exception ex)
            {
                SetStatus("Error: " + ex.Message, 0, false);
                AppendLog("ERROR: " + ex.Message);
                MessageBox.Show(this, "Installation failed:\n" + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                try { if (File.Exists(tempZip)) File.Delete(tempZip); } catch { }
                if (cts != null)
                {
                    cts.Dispose();
                    cts = null;
                }
                SetBusy(false);
            }
        }

        private async Task DownloadFileAsync(string url, string destinationPath, CancellationToken token)
        {
            using (HttpClient client = new HttpClient())
            {
                client.DefaultRequestHeaders.UserAgent.ParseAdd("AntigravitySkillsInstaller/1.0");
                client.Timeout = TimeSpan.FromMinutes(10);

                using (HttpResponseMessage response = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, token))
                {
                    response.EnsureSuccessStatusCode();
                    long? totalBytes = response.Content.Headers.ContentLength;

                    using (Stream contentStream = await response.Content.ReadAsStreamAsync())
                    using (FileStream fileStream = new FileStream(destinationPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, true))
                    {
                        byte[] buffer = new byte[81920];
                        long totalRead = 0;
                        int read;
                        DateTime lastUpdate = DateTime.MinValue;

                        while ((read = await contentStream.ReadAsync(buffer, 0, buffer.Length, token)) > 0)
                        {
                            await fileStream.WriteAsync(buffer, 0, read, token);
                            totalRead += read;

                            if ((DateTime.UtcNow - lastUpdate).TotalMilliseconds >= 100)
                            {
                                lastUpdate = DateTime.UtcNow;
                                double mb = totalRead / (1024.0 * 1024.0);
                                if (totalBytes.HasValue && totalBytes.Value > 0)
                                {
                                    int pct = (int)((totalRead * 100L) / totalBytes.Value);
                                    double totalMb = totalBytes.Value / (1024.0 * 1024.0);
                                    SetStatus(string.Format("Downloading archive... {0:0.0} MB / {1:0.0} MB ({2}%)", mb, totalMb, pct), pct, false);
                                }
                                else
                                {
                                    SetStatus(string.Format("Downloading archive... {0:0.0} MB", mb), 0, true);
                                }
                            }
                        }

                        AppendLog(string.Format("Downloaded {0:0.00} MB.", totalRead / (1024.0 * 1024.0)));
                    }
                }
            }
        }

        private class InstallSummary
        {
            public int Installed;
            public int Updated;
            public int Skipped;
            public int TotalInTarget;
        }

        private InstallSummary ExtractSkillsFromRepoZip(string zipPath, string targetDir, bool overwrite, CancellationToken token)
        {
            Directory.CreateDirectory(targetDir);
            string targetFullRoot = Path.GetFullPath(targetDir).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            InstallSummary summary = new InstallSummary();

            using (ZipArchive archive = ZipFile.OpenRead(zipPath))
            {
                HashSet<string> validSkills = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                string skillsPrefix = null;

                foreach (ZipArchiveEntry entry in archive.Entries)
                {
                    string normalized = entry.FullName.Replace('\\', '/');
                    int idx = normalized.IndexOf("/skills/", StringComparison.OrdinalIgnoreCase);
                    if (idx < 0) continue;

                    if (skillsPrefix == null)
                    {
                        skillsPrefix = normalized.Substring(0, idx + "/skills/".Length);
                    }

                    if (!normalized.StartsWith(skillsPrefix, StringComparison.OrdinalIgnoreCase)) continue;
                    string rel = normalized.Substring(skillsPrefix.Length);
                    string[] parts = rel.Split('/');
                    if (parts.Length == 2 && string.Equals(parts[1], "SKILL.md", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(parts[0]))
                    {
                        validSkills.Add(parts[0]);
                    }
                }

                AppendLog(string.Format("Found {0} valid skills in repository archive.", validSkills.Count));

                if (validSkills.Count == 0 || skillsPrefix == null)
                {
                    throw new InvalidOperationException("No valid skills/*/SKILL.md directories were found in the downloaded archive.");
                }

                Dictionary<string, List<ZipArchiveEntry>> skillEntries = new Dictionary<string, List<ZipArchiveEntry>>(StringComparer.OrdinalIgnoreCase);
                foreach (ZipArchiveEntry entry in archive.Entries)
                {
                    string normalized = entry.FullName.Replace('\\', '/');
                    if (!normalized.StartsWith(skillsPrefix, StringComparison.OrdinalIgnoreCase)) continue;
                    if (normalized.EndsWith("/")) continue;

                    string rel = normalized.Substring(skillsPrefix.Length);
                    int slash = rel.IndexOf('/');
                    if (slash <= 0) continue;

                    string skillName = rel.Substring(0, slash);
                    if (!validSkills.Contains(skillName)) continue;

                    List<ZipArchiveEntry> list;
                    if (!skillEntries.TryGetValue(skillName, out list))
                    {
                        list = new List<ZipArchiveEntry>();
                        skillEntries[skillName] = list;
                    }
                    list.Add(entry);
                }

                int totalSkills = skillEntries.Count;
                int processed = 0;

                foreach (KeyValuePair<string, List<ZipArchiveEntry>> kv in skillEntries)
                {
                    token.ThrowIfCancellationRequested();

                    string skillName = kv.Key;
                    string skillDestDir = Path.Combine(targetDir, skillName);
                    bool existed = Directory.Exists(skillDestDir);

                    if (existed && !overwrite)
                    {
                        summary.Skipped++;
                    }
                    else
                    {
                        foreach (ZipArchiveEntry entry in kv.Value)
                        {
                            string normalized = entry.FullName.Replace('\\', '/');
                            string rel = normalized.Substring(skillsPrefix.Length);
                            string destFile = Path.GetFullPath(Path.Combine(targetDir, rel.Replace('/', Path.DirectorySeparatorChar)));

                            if (!destFile.StartsWith(targetFullRoot, StringComparison.OrdinalIgnoreCase))
                            {
                                continue;
                            }

                            string dir = Path.GetDirectoryName(destFile);
                            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                            {
                                Directory.CreateDirectory(dir);
                            }

                            entry.ExtractToFile(destFile, true);
                        }

                        if (existed) summary.Updated++;
                        else summary.Installed++;
                    }

                    processed++;
                    if (processed % 20 == 0 || processed == totalSkills)
                    {
                        int pct = (int)((processed * 95L) / Math.Max(1, totalSkills));
                        SetStatus(string.Format("Installing repository skills... {0} / {1} ({2}%)", processed, totalSkills, pct), pct, false);
                        UpdateStats(summary.Installed, summary.Updated, summary.Skipped, CountSkillsInFolder(targetDir));
                    }
                }
            }

            return summary;
        }

        private void ExtractBundledSkills(string targetDir, bool overwrite, InstallSummary summary, CancellationToken token)
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream stream = asm.GetManifestResourceStream(BundledResourceName))
            {
                if (stream == null)
                {
                    AppendLog("No embedded extra skills found in executable.");
                    return;
                }

                SetStatus("Installing bundled extra skills (antislop, computer-use)...", 97, false);
                string targetFullRoot = Path.GetFullPath(targetDir).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;

                using (ZipArchive archive = new ZipArchive(stream, ZipArchiveMode.Read))
                {
                    Dictionary<string, List<ZipArchiveEntry>> skillEntries = new Dictionary<string, List<ZipArchiveEntry>>(StringComparer.OrdinalIgnoreCase);

                    foreach (ZipArchiveEntry entry in archive.Entries)
                    {
                        string normalized = entry.FullName.Replace('\\', '/').TrimStart('/');
                        if (string.IsNullOrEmpty(normalized) || normalized.EndsWith("/")) continue;

                        int slash = normalized.IndexOf('/');
                        if (slash <= 0) continue;

                        string skillName = normalized.Substring(0, slash);
                        List<ZipArchiveEntry> list;
                        if (!skillEntries.TryGetValue(skillName, out list))
                        {
                            list = new List<ZipArchiveEntry>();
                            skillEntries[skillName] = list;
                        }
                        list.Add(entry);
                    }

                    foreach (KeyValuePair<string, List<ZipArchiveEntry>> kv in skillEntries)
                    {
                        token.ThrowIfCancellationRequested();
                        string skillName = kv.Key;
                        string skillDestDir = Path.Combine(targetDir, skillName);
                        bool existed = Directory.Exists(skillDestDir);

                        if (existed && !overwrite)
                        {
                            summary.Skipped++;
                            continue;
                        }

                        foreach (ZipArchiveEntry entry in kv.Value)
                        {
                            string normalized = entry.FullName.Replace('\\', '/').TrimStart('/');
                            string destFile = Path.GetFullPath(Path.Combine(targetDir, normalized.Replace('/', Path.DirectorySeparatorChar)));
                            if (!destFile.StartsWith(targetFullRoot, StringComparison.OrdinalIgnoreCase)) continue;

                            string dir = Path.GetDirectoryName(destFile);
                            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                            {
                                Directory.CreateDirectory(dir);
                            }
                            entry.ExtractToFile(destFile, true);
                        }

                        if (existed) summary.Updated++;
                        else summary.Installed++;
                    }

                    AppendLog(string.Format("Processed {0} bundled extra skill(s).", skillEntries.Count));
                }
            }
        }
    }
}
