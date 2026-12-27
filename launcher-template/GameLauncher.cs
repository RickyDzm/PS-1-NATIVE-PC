using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace Ps1NativeLauncher
{
    internal sealed class GameManifest
    {
        public string title { get; set; }
        public string serial { get; set; }
        public string runner { get; set; }
        public string launcher { get; set; }
        public string gameDir { get; set; }
        public string memcardDir { get; set; }
        public string defaultDisc { get; set; }
        public string biosMode { get; set; }
        public bool defaultWidescreen { get; set; }
        public bool defaultFullscreen { get; set; }
        public int defaultScale { get; set; }
        public bool defaultPgxp { get; set; }
        public bool defaultFastCd { get; set; }
        public string defaultFilter { get; set; }
        public string defaultBackend { get; set; }
        public string defaultController { get; set; }
    }

    internal sealed class UserSettings
    {
        public string discPath { get; set; }
        public bool widescreen { get; set; }
        public bool fullscreen { get; set; }
        public int scale { get; set; }
        public bool pgxp { get; set; }
        public bool fastCd { get; set; }
        public bool audioEnabled { get; set; }
        public string filter { get; set; }
        public string backend { get; set; }
        public string controller { get; set; }
        public string biosMode { get; set; }
        public string language { get; set; }
    }

    internal static class Ui
    {
        public static readonly Color Bg = Color.FromArgb(11, 14, 20);
        public static readonly Color Surface = Color.FromArgb(20, 25, 36);
        public static readonly Color SurfaceHover = Color.FromArgb(27, 34, 48);
        public static readonly Color SurfaceSubtle = Color.FromArgb(15, 19, 28);
        public static readonly Color Border = Color.FromArgb(38, 47, 64);
        public static readonly Color BorderLight = Color.FromArgb(56, 70, 94);
        public static readonly Color Text = Color.FromArgb(236, 241, 248);
        public static readonly Color TextSecondary = Color.FromArgb(164, 176, 196);
        public static readonly Color TextMuted = Color.FromArgb(118, 132, 154);
        public static readonly Color StatusOk = Color.FromArgb(52, 211, 153);
        public static readonly Color StatusWarn = Color.FromArgb(251, 191, 36);

        public static GraphicsPath RoundRect(RectangleF r, float radius)
        {
            var p = new GraphicsPath();
            float d = radius * 2f;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }

    internal sealed class RoundButton : Control
    {
        public Color FillColor = Ui.Surface;
        public Color HoverFillColor = Ui.SurfaceHover;
        public Color BorderColor = Ui.Border;
        public float Radius = 8f;
        public bool ShowBorder = true;
        private bool _hover, _down;

        public RoundButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            ForeColor = Ui.Text;
            Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { _down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            var r = new RectangleF(0.5f, 0.5f, Width - 2f, Height - 2f);
            Color fill = _down ? ControlPaint.Dark(HoverFillColor, 0.08f) : (_hover ? HoverFillColor : FillColor);
            using (var path = Ui.RoundRect(r, Radius))
            using (var br = new SolidBrush(fill))
            {
                g.FillPath(br, path);
                if (ShowBorder)
                    using (var pen = new Pen(_hover ? Ui.BorderLight : BorderColor, 1f))
                        g.DrawPath(pen, path);
            }
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (var tb = new SolidBrush(ForeColor))
                g.DrawString(Text, Font, tb, r, sf);
        }
    }

    internal sealed class DarkDropdown : Control
    {
        public readonly List<string> Items = new List<string>();
        public Color AccentColor = Color.FromArgb(0, 178, 240);
        private int _selectedIndex;
        private bool _hover;
        public event EventHandler SelectedIndexChanged;

        public int SelectedIndex
        {
            get { return _selectedIndex; }
            set
            {
                if (value >= 0 && value < Items.Count)
                {
                    _selectedIndex = value;
                    Invalidate();
                    if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
                }
            }
        }

        public string SelectedText
        {
            get { return (_selectedIndex >= 0 && _selectedIndex < Items.Count) ? Items[_selectedIndex] : ""; }
        }

        public DarkDropdown()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Font = new Font("Segoe UI", 9.1f);
            Size = new Size(220, 34);
            Cursor = Cursors.Hand;
        }

        public void SelectByValue(string val)
        {
            for (int i = 0; i < Items.Count; i++)
                if (Items[i].Equals(val, StringComparison.OrdinalIgnoreCase)) { _selectedIndex = i; Invalidate(); return; }
            _selectedIndex = 0;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnClick(EventArgs e)
        {
            var menu = new ContextMenuStrip { BackColor = Ui.Surface, ForeColor = Ui.Text, ShowImageMargin = false, Font = Font };
            for (int i = 0; i < Items.Count; i++)
            {
                int idx = i;
                var mi = new ToolStripMenuItem(Items[i])
                {
                    BackColor = idx == _selectedIndex ? Ui.SurfaceHover : Ui.Surface,
                    ForeColor = idx == _selectedIndex ? AccentColor : Ui.Text
                };
                mi.Click += (s, ev) => { SelectedIndex = idx; };
                menu.Items.Add(mi);
            }
            menu.Show(this, new Point(0, Height + 2));
            base.OnClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            var r = new RectangleF(0.5f, 0.5f, Width - 2f, Height - 2f);
            using (var path = Ui.RoundRect(r, 7f))
            using (var br = new SolidBrush(_hover ? Ui.SurfaceHover : Ui.SurfaceSubtle))
            using (var pen = new Pen(_hover ? AccentColor : Ui.Border, 1f))
            {
                g.FillPath(br, path);
                g.DrawPath(pen, path);
            }
            using (var br = new SolidBrush(Ui.Text))
            using (var sf = new StringFormat { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter })
                g.DrawString(SelectedText, Font, br, new RectangleF(12, 0, Width - 34, Height), sf);
            using (var pen = new Pen(Ui.TextSecondary, 1.6f))
            {
                int cx = Width - 18, cy = Height / 2;
                g.DrawLines(pen, new Point[] { new Point(cx - 4, cy - 2), new Point(cx, cy + 2), new Point(cx + 4, cy - 2) });
            }
        }
    }

    internal sealed class ToggleSwitch : Control
    {
        public Color AccentColor = Color.FromArgb(0, 178, 240);
        private bool _checked;
        public event EventHandler CheckedChanged;

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked != value)
                {
                    _checked = value;
                    Invalidate();
                    if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
                }
            }
        }

        public ToggleSwitch()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Font = new Font("Segoe UI", 8.8f);
            ForeColor = Ui.Text;
            Size = new Size(160, 26);
            Cursor = Cursors.Hand;
        }

        protected override void OnClick(EventArgs e) { Checked = !Checked; base.OnClick(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            var tr = new RectangleF(1f, 3f, 36f, 20f);
            using (var tp = Ui.RoundRect(tr, 10f))
            using (var tbr = new SolidBrush(_checked ? AccentColor : Color.FromArgb(46, 56, 74)))
                g.FillPath(tbr, tp);

            float kx = _checked ? 19f : 3f;
            using (var kbr = new SolidBrush(Color.White))
                g.FillEllipse(kbr, kx, 5f, 16f, 16f);

            using (var br = new SolidBrush(_checked ? Ui.Text : Ui.TextSecondary))
            using (var sf = new StringFormat { LineAlignment = StringAlignment.Center })
                g.DrawString(Text, Font, br, new RectangleF(46, 0, Width - 48, Height), sf);
        }
    }

    internal static class Ps1DiscInspector
    {
        public static string NormalizeSerial(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new StringBuilder();
            foreach (char ch in s.ToUpperInvariant())
                if (char.IsLetterOrDigit(ch)) sb.Append(ch);
            return sb.ToString();
        }

        private static string ResolveCueBin(string cuePath)
        {
            try
            {
                string dir = Path.GetDirectoryName(cuePath) ?? "";
                foreach (string line in File.ReadAllLines(cuePath))
                {
                    var m = Regex.Match(line, "FILE\\s+\"([^\"]+)\"", RegexOptions.IgnoreCase);
                    if (m.Success)
                    {
                        string p = Path.Combine(dir, m.Groups[1].Value);
                        if (File.Exists(p)) return p;
                    }
                }
                string sib = Path.ChangeExtension(cuePath, ".bin");
                if (File.Exists(sib)) return sib;
            }
            catch { }
            return cuePath;
        }

        public static string TryReadSerial(string discPath)
        {
            if (string.IsNullOrEmpty(discPath) || !File.Exists(discPath)) return null;
            string dataPath = discPath.EndsWith(".cue", StringComparison.OrdinalIgnoreCase)
                ? ResolveCueBin(discPath)
                : discPath;
            if (!File.Exists(dataPath)) return null;

            try
            {
                using (var fs = new FileStream(dataPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    int[][] layouts = new int[][]
                    {
                        new int[] { 2352, 24 },
                        new int[] { 2048, 0 },
                        new int[] { 2352, 16 }
                    };
                    foreach (var lay in layouts)
                    {
                        int secSize = lay[0], dataOff = lay[1];
                        long pvdPos = (long)16 * secSize + dataOff;
                        if (pvdPos + 2048 > fs.Length) continue;
                        fs.Position = pvdPos;
                        byte[] pvd = new byte[2048];
                        if (fs.Read(pvd, 0, 2048) < 2048) continue;
                        if (Encoding.ASCII.GetString(pvd, 1, 5) != "CD001") continue;

                        int rootLba = BitConverter.ToInt32(pvd, 156 + 2);
                        int rootLen = BitConverter.ToInt32(pvd, 156 + 10);
                        byte[] rootData = ReadLogicalBytes(fs, secSize, dataOff, rootLba, Math.Min(rootLen, 16384));
                        int off = 0;
                        while (off < rootData.Length)
                        {
                            int recLen = rootData[off];
                            if (recLen == 0) { off = ((off / 2048) + 1) * 2048; continue; }
                            if (off + recLen > rootData.Length) break;
                            int nameLen = rootData[off + 32];
                            if (nameLen > 0 && off + 33 + nameLen <= rootData.Length)
                            {
                                string name = Encoding.ASCII.GetString(rootData, off + 33, nameLen);
                                if (name.StartsWith("SYSTEM.CNF", StringComparison.OrdinalIgnoreCase))
                                {
                                    int cnfLba = BitConverter.ToInt32(rootData, off + 2);
                                    int cnfLen = BitConverter.ToInt32(rootData, off + 10);
                                    byte[] cnf = ReadLogicalBytes(fs, secSize, dataOff, cnfLba, Math.Min(cnfLen, 4096));
                                    string text = Encoding.ASCII.GetString(cnf);
                                    var m = Regex.Match(text, @"(SLUS|SLES|SLPS|SCUS|SCES|SCPS|SLPM|SIPS)[_\-\.]?(\d{3})[\.]?(\d{2})", RegexOptions.IgnoreCase);
                                    if (m.Success)
                                        return m.Groups[1].Value.ToUpperInvariant() + "-" + m.Groups[2].Value + m.Groups[3].Value;
                                }
                            }
                            off += recLen;
                        }
                    }
                }
            }
            catch { }
            return null;
        }

        private static byte[] ReadLogicalBytes(FileStream fs, int sectorSize, int dataOffset, int startLba, int byteCount)
        {
            byte[] res = new byte[Math.Max(0, byteCount)];
            int written = 0, lba = startLba;
            byte[] buf = new byte[2048];
            while (written < res.Length)
            {
                long pos = (long)lba * sectorSize + dataOffset;
                if (pos + 2048 > fs.Length) break;
                fs.Position = pos;
                int got = fs.Read(buf, 0, 2048);
                if (got <= 0) break;
                int copy = Math.Min(got, res.Length - written);
                Buffer.BlockCopy(buf, 0, res, written, copy);
                written += copy;
                lba++;
            }
            return res;
        }
    }

    internal sealed class LauncherForm : Form
    {
        private const string AppVersion = "v1.0.0";
        private readonly string _rootDir;
        private readonly string _gameDir;
        private readonly string _settingsPath;
        private readonly JavaScriptSerializer _json = new JavaScriptSerializer();
        private GameManifest _manifest;
        private UserSettings _settings;

        private Color _accentA = Color.FromArgb(0, 178, 240);
        private Color _accentB = Color.FromArgb(90, 101, 119);

        private Image _banner;
        private Image _creatorLogo;
        private TextBox _discBox;
        private Panel _discPill;
        private string _discStatusText = "";
        private Color _discStatusColor = Ui.StatusWarn;
        private DarkDropdown _scaleBox, _filterBox, _backendBox, _ctrlBox, _biosBox;
        private ToggleSwitch _chkWide, _chkFull, _chkPgxp, _chkFastCd, _chkAudio;
        private CheckedListBox _cheatList;
        private Label _cheatLbl;
        private readonly List<string> _cheatSections = new List<string>();
        private string _cheatFile;

        public LauncherForm()
        {
            _rootDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\', '/');
            _settingsPath = Path.Combine(_rootDir, "launcher_settings.json");

            LoadManifest();
            _gameDir = Path.Combine(_rootDir, string.IsNullOrEmpty(_manifest.gameDir) ? "game" : _manifest.gameDir);
            ApplyTheme(_manifest.serial ?? "", _manifest.title ?? "");
            LoadSettings();
            LoadAssets();
            LoadCheats();
            BuildUi();
            RefreshDiscStatus();
        }

        private string Lang { get { return string.IsNullOrEmpty(_settings.language) ? "id" : _settings.language; } }
        private string T(string id, string en) { return Lang == "en" ? en : id; }

        private void ApplyTheme(string serial, string title)
        {
            string s = serial.ToUpperInvariant();
            string t = title.ToLowerInvariant();
            if (s.Contains("SCUS-94236") || t.Contains("tomba"))
            {
                _accentA = Color.FromArgb(255, 92, 146);
                _accentB = Color.FromArgb(0, 178, 240);
            }
            else
            {
                _accentA = Color.FromArgb(0, 178, 240);
                _accentB = Color.FromArgb(90, 101, 119);
            }
        }

        private void LoadManifest()
        {
            string mp = Path.Combine(_rootDir, "game.json");
            if (File.Exists(mp))
            {
                try { _manifest = _json.Deserialize<GameManifest>(File.ReadAllText(mp, Encoding.UTF8)); } catch { }
            }
            if (_manifest == null)
                _manifest = new GameManifest
                {
                    title = "PS1 Native Game",
                    serial = "SLUS-00000",
                    runner = @"bin\ps1run.exe",
                    gameDir = "game",
                    memcardDir = "saves",
                    defaultScale = 2,
                    defaultFilter = "Sharp",
                    defaultBackend = "Auto",
                    defaultController = "DualShock",
                    biosMode = "OpenBIOS"
                };
        }

        private void LoadSettings()
        {
            if (File.Exists(_settingsPath))
            {
                try { _settings = _json.Deserialize<UserSettings>(File.ReadAllText(_settingsPath, Encoding.UTF8)); } catch { }
            }
            if (_settings == null)
                _settings = new UserSettings
                {
                    discPath = _manifest.defaultDisc ?? "",
                    widescreen = _manifest.defaultWidescreen,
                    fullscreen = _manifest.defaultFullscreen,
                    scale = _manifest.defaultScale > 0 ? _manifest.defaultScale : 2,
                    pgxp = _manifest.defaultPgxp,
                    fastCd = _manifest.defaultFastCd,
                    audioEnabled = true,
                    filter = string.IsNullOrEmpty(_manifest.defaultFilter) ? "Sharp" : _manifest.defaultFilter,
                    backend = string.IsNullOrEmpty(_manifest.defaultBackend) ? "Auto" : _manifest.defaultBackend,
                    controller = string.IsNullOrEmpty(_manifest.defaultController) ? "DualShock" : _manifest.defaultController,
                    biosMode = string.IsNullOrEmpty(_manifest.biosMode) ? "OpenBIOS" : _manifest.biosMode,
                    language = "id"
                };
        }

        private void SaveSettings()
        {
            try
            {
                _settings.discPath = _discBox.Text.Trim();
                _settings.scale = _scaleBox.SelectedIndex + 1;
                _settings.filter = _filterBox.SelectedText;
                _settings.backend = _backendBox.SelectedText;
                _settings.controller = _ctrlBox.SelectedText;
                _settings.biosMode = _biosBox.SelectedText;
                _settings.widescreen = _chkWide.Checked;
                _settings.fullscreen = _chkFull.Checked;
                _settings.pgxp = _chkPgxp.Checked;
                _settings.fastCd = _chkFastCd.Checked;
                _settings.audioEnabled = _chkAudio.Checked;
                File.WriteAllText(_settingsPath, _json.Serialize(_settings), new UTF8Encoding(false));
            }
            catch { }
        }

        private void LoadAssets()
        {
            string bp = Path.Combine(_gameDir, "banner.jpg");
            if (!File.Exists(bp)) bp = Path.Combine(_gameDir, "banner.png");
            if (File.Exists(bp))
            {
                try { using (var fs = new FileStream(bp, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) using (var t = Image.FromStream(fs)) _banner = new Bitmap(t); } catch { }
            }
            string lp = Path.Combine(_gameDir, "creator_logo.png");
            if (!File.Exists(lp)) lp = Path.Combine(_rootDir, "creator_logo.png");
            if (File.Exists(lp))
            {
                try { using (var fs = new FileStream(lp, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) using (var t = Image.FromStream(fs)) _creatorLogo = new Bitmap(t); } catch { }
            }
            string ip = Path.Combine(_gameDir, "icon.ico");
            if (File.Exists(ip)) { try { Icon = new Icon(ip); } catch { } }
        }

        private void LoadCheats()
        {
            _cheatSections.Clear();
            string p1 = Path.Combine(_gameDir, "cheats.cht");
            string p2 = Path.Combine(_gameDir, "cheats.pnach");
            _cheatFile = File.Exists(p1) ? p1 : (File.Exists(p2) ? p2 : p1);
            if (!File.Exists(_cheatFile)) return;
            foreach (var raw in File.ReadAllLines(_cheatFile, Encoding.UTF8))
            {
                string line = raw.Trim();
                if (line.StartsWith("[") && line.EndsWith("]") && line.Length > 2)
                    _cheatSections.Add(line.Substring(1, line.Length - 2).Trim());
            }
        }

        private void SaveCheatDisabledList()
        {
            try
            {
                var disabled = new List<string>();
                for (int i = 0; i < _cheatList.Items.Count; i++)
                    if (!_cheatList.GetItemChecked(i)) disabled.Add(_cheatList.Items[i].ToString());
                File.WriteAllLines(Path.Combine(_gameDir, "cheats_disabled.txt"), disabled.ToArray(), new UTF8Encoding(false));
                UpdateCheatCount();
            }
            catch { }
        }

        private void UpdateCheatCount()
        {
            if (_cheatLbl == null || _cheatList == null) return;
            _cheatLbl.Text = string.Format("CHEATS  ({0}/{1})", _cheatList.CheckedItems.Count, _cheatList.Items.Count);
        }

        private void BuildUi()
        {
            Text = _manifest.title + " \u2014 PS1 Native Launcher " + AppVersion;
            Size = new Size(960, 650);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Ui.Bg;
            ForeColor = Ui.Text;
            Font = new Font("Segoe UI", 9.1f);
            DoubleBuffered = true;

            // Hero banner
            var hero = new Panel { Dock = DockStyle.Top, Height = 204 };
            hero.Paint += (s, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

                if (_banner != null)
                {
                    g.DrawImage(_banner, new Rectangle(0, 0, hero.Width, hero.Height));
                }
                else
                {
                    using (var lg = new LinearGradientBrush(hero.ClientRectangle,
                        Color.FromArgb(14, 48, 70), Ui.Bg, 28f))
                        g.FillRectangle(lg, hero.ClientRectangle);
                    // Subtle PlayStation geometric symbols
                    using (var pen = new Pen(Color.FromArgb(26, 200, 230, 255), 2f))
                    {
                        int rx = hero.Width - 270, ry = 54;
                        PointF[] tri = { new PointF(rx + 26, ry), new PointF(rx + 50, ry + 42), new PointF(rx + 2, ry + 42) };
                        g.DrawPolygon(pen, tri);
                        g.DrawEllipse(pen, rx + 70, ry + 2, 38, 38);
                        g.DrawLine(pen, rx + 132, ry + 4, rx + 168, ry + 40);
                        g.DrawLine(pen, rx + 168, ry + 4, rx + 132, ry + 40);
                        g.DrawRectangle(pen, rx + 190, ry + 2, 38, 38);
                    }
                }
                using (var leftFade = new LinearGradientBrush(new Rectangle(0, 0, 620, hero.Height),
                    Color.FromArgb(240, 11, 14, 20), Color.FromArgb(0, 11, 14, 20), 0f))
                    g.FillRectangle(leftFade, 0, 0, 620, hero.Height);
                using (var botFade = new LinearGradientBrush(new Rectangle(0, hero.Height - 64, hero.Width, 64),
                    Color.FromArgb(0, 11, 14, 20), Ui.Bg, 90f))
                    g.FillRectangle(botFade, 0, hero.Height - 64, hero.Width, 64);
                using (var lgLine = new LinearGradientBrush(new Rectangle(0, hero.Height - 2, hero.Width, 2),
                    _accentA, Color.FromArgb(30, _accentA.R, _accentA.G, _accentA.B), 0f))
                    g.FillRectangle(lgLine, 0, hero.Height - 2, hero.Width, 2);

                // Eyebrow badge
                using (var pill = Ui.RoundRect(new RectangleF(28, 36, 224, 24), 6f))
                using (var pbr = new SolidBrush(Color.FromArgb(40, _accentA.R, _accentA.G, _accentA.B)))
                    g.FillPath(pbr, pill);
                using (var fTag = new Font("Segoe UI", 7.6f, FontStyle.Bold))
                using (var bTag = new SolidBrush(_accentA))
                    g.DrawString("PS1 NATIVE  \u00B7  " + (_manifest.serial ?? "PSX") + "  \u00B7  " + AppVersion, fTag, bTag, 40, 42);

                using (var fTitle = new Font("Segoe UI", 26f, FontStyle.Bold))
                using (var bTitle = new SolidBrush(Ui.Text))
                    g.DrawString(_manifest.title, fTitle, bTitle, 26, 70);

                using (var fSub = new Font("Segoe UI", 9.6f))
                using (var bSub = new SolidBrush(Ui.TextSecondary))
                    g.DrawString(T("Berjalan native di PC Windows tanpa emulator  \u00B7  psxrecomp", "Runs natively on Windows PC without an emulator  \u00B7  psxrecomp"), fSub, bSub, 28, 124);
            };
            Controls.Add(hero);

            if (_creatorLogo != null)
            {
                hero.Controls.Add(new PictureBox
                {
                    Image = _creatorLogo,
                    SizeMode = PictureBoxSizeMode.Zoom,
                    Size = new Size(38, 38),
                    Location = new Point(Width - 74, 18),
                    BackColor = Color.Transparent
                });
            }

            // Disc selector row
            Controls.Add(new Label
            {
                Text = T("FILE DISC  (.CHD / .BIN / .CUE / .ISO / .IMG)", "DISC IMAGE  (.CHD / .BIN / .CUE / .ISO / .IMG)"),
                ForeColor = Ui.TextMuted,
                Font = new Font("Segoe UI", 7.6f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(28, 220)
            });

            var discWrap = new Panel { Location = new Point(28, 240), Size = new Size(640, 36), BackColor = Color.Transparent };
            discWrap.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var path = Ui.RoundRect(new RectangleF(0.5f, 0.5f, discWrap.Width - 2f, discWrap.Height - 2f), 8f))
                using (var br = new SolidBrush(Ui.SurfaceSubtle))
                using (var pen = new Pen(Ui.Border, 1f))
                {
                    e.Graphics.FillPath(br, path);
                    e.Graphics.DrawPath(pen, path);
                }
            };
            _discBox = new TextBox
            {
                Text = _settings.discPath ?? "",
                Location = new Point(12, 9),
                Width = 614,
                BackColor = Ui.SurfaceSubtle,
                ForeColor = Ui.Text,
                BorderStyle = BorderStyle.None,
                Font = new Font("Segoe UI", 9.2f)
            };
            _discBox.TextChanged += (s, e) => RefreshDiscStatus();
            discWrap.Controls.Add(_discBox);
            Controls.Add(discWrap);

            var btnBrowse = new RoundButton
            {
                Text = T("Pilih Disc...", "Browse..."),
                Location = new Point(678, 240),
                Size = new Size(106, 36),
                FillColor = Ui.Surface,
                HoverFillColor = Ui.SurfaceHover,
                BorderColor = Ui.BorderLight,
                Radius = 8f
            };
            btnBrowse.Click += (s, e) =>
            {
                using (var ofd = new OpenFileDialog { Filter = "PS1 Disc (*.chd;*.cue;*.bin;*.iso;*.img)|*.chd;*.cue;*.bin;*.iso;*.img|All (*.*)|*.*" })
                {
                    if (ofd.ShowDialog(this) == DialogResult.OK) _discBox.Text = ofd.FileName;
                }
            };
            Controls.Add(btnBrowse);

            _discPill = new Panel { Location = new Point(794, 240), Size = new Size(124, 36), BackColor = Color.Transparent };
            _discPill.Paint += (s, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                using (var path = Ui.RoundRect(new RectangleF(0.5f, 0.5f, _discPill.Width - 2f, _discPill.Height - 2f), 8f))
                using (var br = new SolidBrush(Color.FromArgb(26, _discStatusColor.R, _discStatusColor.G, _discStatusColor.B)))
                using (var pen = new Pen(Color.FromArgb(75, _discStatusColor.R, _discStatusColor.G, _discStatusColor.B), 1f))
                {
                    g.FillPath(br, path);
                    g.DrawPath(pen, path);
                }
                using (var dot = new SolidBrush(_discStatusColor))
                    g.FillEllipse(dot, 12, 14, 8, 8);
                using (var f = new Font("Segoe UI", 8.2f, FontStyle.Bold))
                using (var tb = new SolidBrush(_discStatusColor))
                    g.DrawString(_discStatusText, f, tb, 26, 10);
            };
            Controls.Add(_discPill);

            // Settings card
            var leftCard = new Panel { Location = new Point(28, 294), Size = new Size(540, 246), BackColor = Color.Transparent };
            leftCard.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var path = Ui.RoundRect(new RectangleF(0.5f, 0.5f, leftCard.Width - 2f, leftCard.Height - 2f), 12f))
                using (var br = new SolidBrush(Ui.Surface))
                using (var pen = new Pen(Ui.Border, 1f))
                {
                    e.Graphics.FillPath(br, path);
                    e.Graphics.DrawPath(pen, path);
                }
            };
            Controls.Add(leftCard);

            AddLabelDrop(leftCard, T("SKALA RESOLUSI", "RESOLUTION SCALE"), 20, 18, out _scaleBox, new[] { "1x (Native)", "2x (HD)", "3x (Full HD)", "4x (Ultra)" }, Math.Max(0, Math.Min(3, _settings.scale - 1)));
            AddLabelDrop(leftCard, T("FILTER GAMBAR", "IMAGE FILTER"), 280, 18, out _filterBox, new[] { "Sharp", "Smooth", "CRT" }, _settings.filter);
            AddLabelDrop(leftCard, "BACKEND", 20, 78, out _backendBox, new[] { "Auto", "OpenGL", "Software" }, _settings.backend);
            AddLabelDrop(leftCard, T("KONTROLER", "CONTROLLER"), 280, 78, out _ctrlBox, new[] { "DualShock", "Analog", "Digital" }, _settings.controller);
            AddLabelDrop(leftCard, "BIOS", 20, 138, out _biosBox, new[] { "OpenBIOS", "SCPH1001.BIN" }, _settings.biosMode);

            _chkWide = AddToggle(leftCard, "16:9 Wide", 280, 154, _settings.widescreen, 124);
            _chkFull = AddToggle(leftCard, "Fullscreen", 412, 154, _settings.fullscreen, 118);
            _chkPgxp = AddToggle(leftCard, "PGXP Anti-Wobble", 20, 202, _settings.pgxp, 174);
            _chkFastCd = AddToggle(leftCard, "Fast CD Loading", 206, 202, _settings.fastCd, 164);
            _chkAudio = AddToggle(leftCard, T("Audio Aktif", "Audio On"), 382, 202, _settings.audioEnabled, 136);

            // Cheats card
            var rightCard = new Panel { Location = new Point(584, 294), Size = new Size(334, 246), BackColor = Color.Transparent };
            rightCard.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var path = Ui.RoundRect(new RectangleF(0.5f, 0.5f, rightCard.Width - 2f, rightCard.Height - 2f), 12f))
                using (var br = new SolidBrush(Ui.Surface))
                using (var pen = new Pen(Ui.Border, 1f))
                {
                    e.Graphics.FillPath(br, path);
                    e.Graphics.DrawPath(pen, path);
                }
            };
            Controls.Add(rightCard);

            _cheatLbl = new Label { Text = "CHEATS  (0/0)", ForeColor = _accentA, Font = new Font("Segoe UI", 7.8f, FontStyle.Bold), AutoSize = true, Location = new Point(18, 16), BackColor = Color.Transparent };
            rightCard.Controls.Add(_cheatLbl);

            if (_cheatSections.Count > 0)
            {
                _cheatList = new CheckedListBox
                {
                    Location = new Point(16, 42),
                    Size = new Size(302, 188),
                    BackColor = Ui.SurfaceSubtle,
                    ForeColor = Ui.Text,
                    BorderStyle = BorderStyle.None,
                    CheckOnClick = true
                };
                var disabled = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                string dp = Path.Combine(_gameDir, "cheats_disabled.txt");
                if (File.Exists(dp))
                    foreach (var l in File.ReadAllLines(dp, Encoding.UTF8))
                        if (!string.IsNullOrWhiteSpace(l)) disabled.Add(l.Trim());
                foreach (var sec in _cheatSections)
                    _cheatList.Items.Add(sec, !disabled.Contains(sec));
                _cheatList.ItemCheck += (s, e) => BeginInvoke((Action)SaveCheatDisabledList);
                rightCard.Controls.Add(_cheatList);
            }
            else
            {
                var emptyCheat = new Label
                {
                    Text = T("Belum ada cheat.\n\nTambahkan kode di:\ngame\\cheats.cht\nformat [Nama Cheat]",
                             "No cheats yet.\n\nAdd codes in:\ngame\\cheats.cht\nusing [Cheat Name]"),
                    ForeColor = Ui.TextMuted,
                    Font = new Font("Segoe UI", 8.8f),
                    TextAlign = ContentAlignment.MiddleCenter,
                    Location = new Point(20, 62),
                    Size = new Size(294, 150),
                    BackColor = Color.Transparent
                };
                rightCard.Controls.Add(emptyCheat);
            }
            UpdateCheatCount();

            // Action bar
            var btnPlay = new RoundButton
            {
                Text = T("MAIN SEKARANG", "PLAY NOW"),
                Location = new Point(28, 558),
                Size = new Size(256, 44),
                FillColor = _accentA,
                HoverFillColor = ControlPaint.Light(_accentA, 0.14f),
                ForeColor = Color.FromArgb(8, 14, 22),
                ShowBorder = false,
                Radius = 9f,
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold)
            };
            btnPlay.Click += (s, e) => LaunchRunner();
            Controls.Add(btnPlay);

            var btnGameDir = MakeSecBtn(T("Folder Game", "Game Folder"), 298, 122);
            btnGameDir.Click += (s, e) => { try { Process.Start("explorer.exe", _rootDir); } catch { } };
            Controls.Add(btnGameDir);

            var btnSaves = MakeSecBtn(T("Folder Save", "Saves Folder"), 430, 122);
            btnSaves.Click += (s, e) =>
            {
                string sd = Path.Combine(_rootDir, string.IsNullOrEmpty(_manifest.memcardDir) ? "saves" : _manifest.memcardDir);
                Directory.CreateDirectory(sd);
                try { Process.Start("explorer.exe", sd); } catch { }
            };
            Controls.Add(btnSaves);

            var btnLang = MakeSecBtn(Lang == "en" ? "Bahasa: EN" : "Bahasa: ID", 794, 124);
            btnLang.Click += (s, e) =>
            {
                _settings.language = Lang == "en" ? "id" : "en";
                SaveSettings();
                Application.Restart();
            };
            Controls.Add(btnLang);
        }

        private RoundButton MakeSecBtn(string text, int x, int w)
        {
            return new RoundButton
            {
                Text = text,
                Location = new Point(x, 560),
                Size = new Size(w, 40),
                FillColor = Ui.Surface,
                HoverFillColor = Ui.SurfaceHover,
                BorderColor = Ui.Border,
                ForeColor = Ui.TextSecondary,
                Radius = 8f,
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold)
            };
        }

        private void AddLabelDrop(Control parent, string label, int x, int y, out DarkDropdown dd, string[] items, int selIdx)
        {
            parent.Controls.Add(new Label
            {
                Text = label,
                ForeColor = Ui.TextMuted,
                Font = new Font("Segoe UI", 7.4f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(x, y),
                BackColor = Color.Transparent
            });
            dd = new DarkDropdown { Location = new Point(x, y + 18), Size = new Size(240, 34), AccentColor = _accentA };
            dd.Items.AddRange(items);
            dd.SelectedIndex = Math.Max(0, Math.Min(items.Length - 1, selIdx));
            parent.Controls.Add(dd);
        }

        private void AddLabelDrop(Control parent, string label, int x, int y, out DarkDropdown dd, string[] items, string selected)
        {
            int idx = 0;
            for (int i = 0; i < items.Length; i++)
                if (items[i].Equals(selected, StringComparison.OrdinalIgnoreCase)) { idx = i; break; }
            AddLabelDrop(parent, label, x, y, out dd, items, idx);
        }

        private ToggleSwitch AddToggle(Control parent, string text, int x, int y, bool value, int width)
        {
            var t = new ToggleSwitch { Text = text, Checked = value, AccentColor = _accentA, Location = new Point(x, y), Size = new Size(width, 26) };
            parent.Controls.Add(t);
            return t;
        }

        private void RefreshDiscStatus()
        {
            string p = _discBox.Text.Trim();
            if (string.IsNullOrEmpty(p) || !File.Exists(p))
            {
                _discStatusText = T("Pilih disc", "Select disc");
                _discStatusColor = Ui.StatusWarn;
            }
            else if (p.EndsWith(".chd", StringComparison.OrdinalIgnoreCase))
            {
                _discStatusText = T("CHD siap", "CHD ready");
                _discStatusColor = Ui.StatusOk;
            }
            else
            {
                string detected = Ps1DiscInspector.TryReadSerial(p);
                string expected = Ps1DiscInspector.NormalizeSerial(_manifest.serial);
                if (!string.IsNullOrEmpty(detected) && !string.IsNullOrEmpty(expected) &&
                    Ps1DiscInspector.NormalizeSerial(detected) == expected)
                {
                    _discStatusText = "Disc ready";
                    _discStatusColor = Ui.StatusOk;
                }
                else if (!string.IsNullOrEmpty(detected))
                {
                    _discStatusText = detected;
                    _discStatusColor = Ui.StatusWarn;
                }
                else
                {
                    _discStatusText = T("File siap", "File ready");
                    _discStatusColor = Ui.StatusOk;
                }
            }
            if (_discPill != null) _discPill.Invalidate();
        }

        private void LaunchRunner()
        {
            SaveSettings();
            string runnerRel = string.IsNullOrEmpty(_manifest.runner) ? @"bin\ps1run.exe" : _manifest.runner;
            string runnerPath = Path.Combine(_rootDir, runnerRel);
            if (!File.Exists(runnerPath))
            {
                MessageBox.Show(this,
                    T("Executable native tidak ditemukan:\n", "Native executable not found:\n") + runnerPath,
                    "PS1 Native Launcher", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var args = new List<string>();
            if (!string.IsNullOrEmpty(_settings.discPath) && File.Exists(_settings.discPath))
                args.Add("--disc \"" + _settings.discPath + "\"");
            args.Add("--scale " + _settings.scale);
            if (_settings.widescreen) args.Add("--widescreen");
            if (_settings.fullscreen) args.Add("--fullscreen");
            if (_settings.pgxp) args.Add("--pgxp");
            if (_settings.fastCd) args.Add("--fast-cd");
            if (!_settings.audioEnabled) args.Add("--mute");

            var psi = new ProcessStartInfo(runnerPath, string.Join(" ", args.ToArray()))
            {
                WorkingDirectory = Path.GetDirectoryName(runnerPath) ?? _rootDir,
                UseShellExecute = false
            };
            try { Process.Start(psi); }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "Launch Error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }
    }

    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new LauncherForm());
        }
    }
}
