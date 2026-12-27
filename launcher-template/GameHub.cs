using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace Ps1NativeHub
{
    internal sealed class HubGameManifest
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

    internal sealed class GamePlayStat
    {
        public bool favorite { get; set; }
        public long playSeconds { get; set; }
        public string lastPlayedUtc { get; set; }
    }

    internal sealed class HubUserState
    {
        public string language { get; set; }
        public string sortBy { get; set; }
        public string lastDiscDir { get; set; }
        public Dictionary<string, GamePlayStat> stats { get; set; }
    }

    internal sealed class HubVersionInfo
    {
        public string tag { get; set; }
        public string name { get; set; }
        public long size { get; set; }
        public string updatedAt { get; set; }
    }

    internal sealed class CatalogGame
    {
        public string Slug;
        public string FolderName;
        public string Title;
        public string Serial;
        public string Tag;
        public string ReleaseTag;
        public string SizeLabel;
        public string DownloadUrl;
        public string ReleaseUrl;
        public Color AccentA;
        public Color AccentB;
        public bool LocalOnly;

        public CatalogGame(string slug, string folderName, string title, string serial, string tag,
            string releaseTag, string sizeLabel, string downloadUrl, string releaseUrl, Color accentA, Color accentB)
        {
            Slug = slug;
            FolderName = folderName;
            Title = title;
            Serial = serial;
            Tag = tag;
            ReleaseTag = releaseTag;
            SizeLabel = sizeLabel;
            DownloadUrl = downloadUrl;
            ReleaseUrl = releaseUrl;
            AccentA = accentA;
            AccentB = accentB;
        }
    }

    internal static class Theme
    {
        // Surface scale (dark slate with subtle blue undertone)
        public static readonly Color Bg = Color.FromArgb(11, 14, 20);
        public static readonly Color Header = Color.FromArgb(15, 19, 27);
        public static readonly Color Surface = Color.FromArgb(20, 25, 36);
        public static readonly Color SurfaceHover = Color.FromArgb(27, 34, 48);
        public static readonly Color SurfaceSubtle = Color.FromArgb(17, 21, 30);
        public static readonly Color Border = Color.FromArgb(38, 47, 64);
        public static readonly Color BorderLight = Color.FromArgb(56, 70, 94);

        // Single job per color:
        // Cyan = primary actions & active navigation
        public static readonly Color Accent = Color.FromArgb(0, 178, 240);
        public static readonly Color AccentHover = Color.FromArgb(38, 196, 250);
        public static readonly Color AccentDeep = Color.FromArgb(0, 126, 184);
        public static readonly Color AccentText = Color.FromArgb(8, 14, 22);

        // Text hierarchy (grayscale first, high contrast >= 4.5:1 on Surface)
        public static readonly Color Text = Color.FromArgb(236, 241, 248);
        public static readonly Color TextSecondary = Color.FromArgb(164, 176, 196);
        public static readonly Color TextMuted = Color.FromArgb(118, 132, 154);

        // Semantic status colors (never reused for generic buttons)
        public static readonly Color StatusOk = Color.FromArgb(52, 211, 153);
        public static readonly Color StatusWarn = Color.FromArgb(251, 191, 36);
        public static readonly Color StatusInfo = Color.FromArgb(96, 165, 250);

        public static GraphicsPath RoundRect(RectangleF r, float radius)
        {
            var path = new GraphicsPath();
            float d = radius * 2f;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static GraphicsPath RoundTopRect(RectangleF r, float radius)
        {
            var path = new GraphicsPath();
            float d = radius * 2f;
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddLine(r.Right, r.Bottom, r.X, r.Bottom);
            path.CloseFigure();
            return path;
        }

        public static void DrawPsGlyphs(Graphics g, Rectangle bounds, int alpha)
        {
            // Subtle PlayStation geometric symbols motif
            using (var pen = new Pen(Color.FromArgb(alpha, 160, 196, 232), 1.6f))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                int x0 = bounds.Right - 220;
                int y0 = bounds.Y + 28;
                // Triangle
                PointF[] tri = { new PointF(x0 + 18, y0), new PointF(x0 + 34, y0 + 28), new PointF(x0 + 2, y0 + 28) };
                g.DrawPolygon(pen, tri);
                // Circle
                g.DrawEllipse(pen, x0 + 56, y0 + 2, 26, 26);
                // Cross
                g.DrawLine(pen, x0 + 108, y0 + 4, x0 + 132, y0 + 28);
                g.DrawLine(pen, x0 + 132, y0 + 4, x0 + 108, y0 + 28);
                // Square
                g.DrawRectangle(pen, x0 + 158, y0 + 2, 26, 26);
            }
        }
    }

    internal sealed class RoundButton : Control
    {
        public Color FillColor = Theme.Surface;
        public Color HoverFillColor = Theme.SurfaceHover;
        public Color BorderColor = Theme.Border;
        public Color ActiveBorderColor = Theme.BorderLight;
        public float Radius = 8f;
        public bool ShowBorder = true;
        private bool _hover;
        private bool _down;

        public RoundButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            ForeColor = Theme.Text;
            Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            Cursor = Cursors.Hand;
            Size = new Size(100, 34);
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
            using (var path = Theme.RoundRect(r, Radius))
            using (var br = new SolidBrush(fill))
            {
                g.FillPath(br, path);
                if (ShowBorder)
                {
                    using (var pen = new Pen(_hover ? ActiveBorderColor : BorderColor, 1f))
                        g.DrawPath(pen, path);
                }
            }
            var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            using (var tb = new SolidBrush(ForeColor))
                g.DrawString(Text, Font, tb, r, sf);
        }
    }

    internal sealed class DarkSearchBox : Panel
    {
        public readonly TextBox Input;
        private readonly string _placeholder;
        private bool _focused;

        public DarkSearchBox(string placeholder)
        {
            _placeholder = placeholder;
            Height = 34;
            Width = 228;
            BackColor = Color.Transparent;
            DoubleBuffered = true;

            Input = new TextBox
            {
                BorderStyle = BorderStyle.None,
                BackColor = Theme.SurfaceSubtle,
                ForeColor = Theme.Text,
                Font = new Font("Segoe UI", 9.2f),
                Location = new Point(32, 9),
                Width = Width - 42
            };
            Input.GotFocus += (s, e) => { _focused = true; Invalidate(); };
            Input.LostFocus += (s, e) => { _focused = false; Invalidate(); };
            Input.TextChanged += (s, e) => Invalidate();
            Controls.Add(Input);
            Resize += (s, e) => { Input.Width = Math.Max(40, Width - 42); };
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new RectangleF(0.5f, 0.5f, Width - 2f, Height - 2f);
            using (var path = Theme.RoundRect(r, 8f))
            using (var br = new SolidBrush(Theme.SurfaceSubtle))
            using (var pen = new Pen(_focused ? Theme.Accent : Theme.Border, _focused ? 1.3f : 1f))
            {
                g.FillPath(br, path);
                g.DrawPath(pen, path);
            }
            // Magnifier icon
            using (var pen = new Pen(_focused ? Theme.Accent : Theme.TextMuted, 1.5f))
            {
                g.DrawEllipse(pen, 11, 10, 10, 10);
                g.DrawLine(pen, 19.5f, 18.5f, 23.5f, 22.5f);
            }
            if (string.IsNullOrEmpty(Input.Text) && !_focused)
            {
                using (var br = new SolidBrush(Theme.TextMuted))
                    g.DrawString(_placeholder, Input.Font, br, 32, 9);
            }
        }
    }

    internal sealed class DarkDropdown : Control
    {
        public readonly List<string> Items = new List<string>();
        private int _selectedIndex;
        private bool _hover;
        public event EventHandler SelectedIndexChanged;

        public int SelectedIndex
        {
            get { return _selectedIndex; }
            set
            {
                if (value >= 0 && value < Items.Count && value != _selectedIndex)
                {
                    _selectedIndex = value;
                    Invalidate();
                    if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
                }
            }
        }

        public DarkDropdown()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Font = new Font("Segoe UI", 8.8f);
            Size = new Size(184, 34);
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnClick(EventArgs e)
        {
            var menu = new ContextMenuStrip
            {
                BackColor = Theme.Surface,
                ForeColor = Theme.Text,
                ShowImageMargin = false,
                Font = Font
            };
            for (int i = 0; i < Items.Count; i++)
            {
                int idx = i;
                var mi = new ToolStripMenuItem(Items[i])
                {
                    BackColor = idx == _selectedIndex ? Theme.SurfaceHover : Theme.Surface,
                    ForeColor = idx == _selectedIndex ? Theme.Accent : Theme.Text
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
            using (var path = Theme.RoundRect(r, 8f))
            using (var br = new SolidBrush(_hover ? Theme.SurfaceHover : Theme.Surface))
            using (var pen = new Pen(_hover ? Theme.BorderLight : Theme.Border, 1f))
            {
                g.FillPath(br, path);
                g.DrawPath(pen, path);
            }
            string txt = (_selectedIndex >= 0 && _selectedIndex < Items.Count) ? Items[_selectedIndex] : "";
            using (var br = new SolidBrush(Theme.Text))
            using (var sf = new StringFormat { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter })
                g.DrawString(txt, Font, br, new RectangleF(12, 0, Width - 34, Height), sf);

            // Sleek chevron
            using (var pen = new Pen(Theme.TextSecondary, 1.6f))
            {
                int cx = Width - 18;
                int cy = Height / 2;
                g.DrawLines(pen, new Point[] { new Point(cx - 4, cy - 2), new Point(cx, cy + 2), new Point(cx + 4, cy - 2) });
            }
        }
    }

    internal sealed class GameCard : Panel
    {
        public CatalogGame Game;
        public bool Installed;
        public bool HasUpdate;
        public string FolderPath;
        public Image Banner;
        public GamePlayStat Stat;
        public Action<CatalogGame> OnPlay;
        public Action<CatalogGame> OnDownload;
        public Action<CatalogGame> OnOpenFolder;
        public Action<CatalogGame> OnToggleFav;
        private bool _hover;
        private readonly string _lang;

        public GameCard(CatalogGame g, bool installed, bool hasUpdate, string folderPath, GamePlayStat stat, string lang)
        {
            Game = g;
            Installed = installed;
            HasUpdate = hasUpdate;
            FolderPath = folderPath;
            Stat = stat ?? new GamePlayStat();
            _lang = lang;
            Width = 310;
            Height = 282;
            Margin = new Padding(0, 0, 16, 16);
            BackColor = Color.Transparent;
            DoubleBuffered = true;

            if (installed && !string.IsNullOrEmpty(folderPath))
            {
                string bp = Path.Combine(folderPath, "game", "banner.jpg");
                if (!File.Exists(bp)) bp = Path.Combine(folderPath, "game", "banner.png");
                if (File.Exists(bp))
                {
                    try
                    {
                        using (var fs = new FileStream(bp, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                        using (var tmp = Image.FromStream(fs))
                            Banner = new Bitmap(tmp);
                    }
                    catch { }
                }
            }

            BuildControls();
            MouseEnter += (s, e) => { _hover = true; Invalidate(); };
            MouseLeave += (s, e) => { _hover = false; Invalidate(); };
        }

        private string T(string id, string en) { return _lang == "en" ? en : id; }

        private void BuildControls()
        {
            var btnFav = new RoundButton
            {
                Text = Stat.favorite ? "\u2605" : "\u2606",
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                ForeColor = Stat.favorite ? Theme.StatusWarn : Theme.Text,
                FillColor = Color.FromArgb(185, 11, 14, 20),
                HoverFillColor = Color.FromArgb(225, 22, 28, 40),
                ShowBorder = false,
                Radius = 6f,
                Size = new Size(32, 28),
                Location = new Point(Width - 42, 10)
            };
            btnFav.Click += (s, e) => { if (OnToggleFav != null) OnToggleFav(Game); };
            Controls.Add(btnFav);

            var btnMain = new RoundButton
            {
                Text = Installed
                    ? (HasUpdate ? T("UPDATE", "UPDATE") : T("MAIN SEKARANG", "PLAY NOW"))
                    : T("UNDUH PORT", "DOWNLOAD"),
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
                ForeColor = Theme.AccentText,
                FillColor = Installed ? (HasUpdate ? Theme.StatusWarn : Game.AccentA) : Theme.Accent,
                HoverFillColor = Installed ? (HasUpdate ? Color.FromArgb(253, 210, 90) : ControlPaint.Light(Game.AccentA, 0.14f)) : Theme.AccentHover,
                ShowBorder = false,
                Radius = 8f,
                Size = new Size(Installed ? 196 : 278, 36),
                Location = new Point(16, Height - 52)
            };
            btnMain.Click += (s, e) =>
            {
                if (Installed && !HasUpdate) { if (OnPlay != null) OnPlay(Game); }
                else if (OnDownload != null) OnDownload(Game);
            };
            Controls.Add(btnMain);

            if (Installed)
            {
                var btnDir = new RoundButton
                {
                    Text = T("Folder", "Folder"),
                    Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                    ForeColor = Theme.TextSecondary,
                    FillColor = Theme.SurfaceSubtle,
                    HoverFillColor = Theme.SurfaceHover,
                    BorderColor = Theme.Border,
                    Radius = 8f,
                    Size = new Size(74, 36),
                    Location = new Point(220, Height - 52)
                };
                btnDir.Click += (s, e) => { if (OnOpenFolder != null) OnOpenFolder(Game); };
                Controls.Add(btnDir);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            var rect = new RectangleF(0.5f, 0.5f, Width - 2f, Height - 2f);
            using (var path = Theme.RoundRect(rect, 12f))
            using (var bg = new SolidBrush(_hover ? Theme.SurfaceHover : Theme.Surface))
            using (var pen = new Pen(_hover ? Game.AccentA : Theme.Border, _hover ? 1.4f : 1f))
            {
                g.FillPath(bg, path);
                g.DrawPath(pen, path);
            }

            // Banner artwork
            var bRect = new RectangleF(1, 1, Width - 3, 146);
            using (var clip = Theme.RoundTopRect(bRect, 12f))
            {
                g.SetClip(clip);
                if (Banner != null)
                {
                    g.DrawImage(Banner, bRect);
                }
                else
                {
                    using (var lg = new LinearGradientBrush(bRect, Color.FromArgb(24, 52, 74), Theme.Surface, 35f))
                        g.FillRectangle(lg, bRect);
                    Theme.DrawPsGlyphs(g, Rectangle.Round(bRect), 34);
                }
                using (var fade = new LinearGradientBrush(new Rectangle(0, 74, Width, 74),
                    Color.FromArgb(0, 20, 25, 36), Color.FromArgb(245, 20, 25, 36), 90f))
                    g.FillRectangle(fade, 0, 74, Width, 74);
                g.ResetClip();
            }

            // Semantic status pill
            string statusTxt = Installed
                ? (HasUpdate ? T("UPDATE", "UPDATE") : T("SIAP MAIN", "READY"))
                : (string.IsNullOrEmpty(Game.SizeLabel) ? T("KATALOG", "CATALOG") : Game.SizeLabel);
            Color dotCol = Installed ? (HasUpdate ? Theme.StatusWarn : Theme.StatusOk) : Theme.StatusInfo;
            using (var pill = Theme.RoundRect(new RectangleF(12, 10, 96, 24), 6f))
            using (var br = new SolidBrush(Color.FromArgb(195, 11, 14, 20)))
                g.FillPath(br, pill);
            using (var dot = new SolidBrush(dotCol))
                g.FillEllipse(dot, 21, 18, 8, 8);
            using (var f = new Font("Segoe UI", 7.2f, FontStyle.Bold))
            using (var tb = new SolidBrush(Theme.Text))
                g.DrawString(statusTxt, f, tb, 34, 15);

            // Title & metadata hierarchy
            using (var fTitle = new Font("Segoe UI", 11.5f, FontStyle.Bold))
            using (var brTitle = new SolidBrush(Theme.Text))
            using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                g.DrawString(Game.Title, fTitle, brTitle, new RectangleF(16, 156, Width - 32, 24), sf);

            string meta = (Game.Serial ?? "PSX") + (string.IsNullOrEmpty(Game.Tag) ? "" : "  \u00B7  " + Game.Tag);
            using (var fMeta = new Font("Segoe UI", 8.2f, FontStyle.Bold))
            using (var brMeta = new SolidBrush(Theme.TextSecondary))
                g.DrawString(meta, fMeta, brMeta, 16, 182);

            string playTxt = Stat.playSeconds > 0
                ? string.Format(T("Waktu main {0:0.0} jam", "Played {0:0.0} hrs"), Stat.playSeconds / 3600.0)
                : (Installed ? T("Berjalan native \u00B7 tanpa emulator", "Native PC \u00B7 no emulator") : T("Tersedia di GitHub Releases", "Available on GitHub Releases"));
            using (var fPlay = new Font("Segoe UI", 8f))
            using (var brPlay = new SolidBrush(Theme.TextMuted))
                g.DrawString(playTxt, fPlay, brPlay, 16, 202);
        }
    }

    internal sealed class HubForm : Form
    {
        private const string AppVersion = "v1.0.0";
        private const string GhRepo = "RickyDzm/PS-1-NATIVE-PC";

        // Daftarkan port game PS1 resmi di katalog ini:
        private static readonly List<CatalogGame> Catalog = new List<CatalogGame>();

        private readonly string _rootDir;
        private readonly string _gamesDir;
        private readonly string _statePath;
        private readonly JavaScriptSerializer _json = new JavaScriptSerializer();
        private HubUserState _state;
        private readonly Dictionary<string, bool> _updates = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

        private FlowLayoutPanel _grid;
        private DarkSearchBox _searchBox;
        private DarkDropdown _sortBox;
        private RoundButton _btnAll, _btnInst, _btnFav, _btnLang, _btnCheck;
        private Label _statusLbl;
        private string _filter = "all";
        private Image _logo;

        public HubForm()
        {
            _rootDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\', '/');
            _gamesDir = Path.Combine(_rootDir, "Games");
            _statePath = Path.Combine(_rootDir, ".hub_user_state.json");
            Directory.CreateDirectory(_gamesDir);
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls;

            LoadState();
            LoadLogo();
            BuildUi();
            RenderGames();
            Shown += (s, e) => { ActiveControl = _btnAll; };
        }

        private string Lang { get { return string.IsNullOrEmpty(_state.language) ? "id" : _state.language; } }
        private string T(string id, string en) { return Lang == "en" ? en : id; }

        private void LoadState()
        {
            try
            {
                if (File.Exists(_statePath))
                    _state = _json.Deserialize<HubUserState>(File.ReadAllText(_statePath, Encoding.UTF8));
            }
            catch { }
            if (_state == null) _state = new HubUserState();
            if (_state.stats == null) _state.stats = new Dictionary<string, GamePlayStat>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrEmpty(_state.language)) _state.language = "id";
            if (string.IsNullOrEmpty(_state.sortBy)) _state.sortBy = "name";
        }

        private void SaveState()
        {
            try { File.WriteAllText(_statePath, _json.Serialize(_state), new UTF8Encoding(false)); } catch { }
        }

        private void LoadLogo()
        {
            string p = Path.Combine(_rootDir, "creator_logo.png");
            if (File.Exists(p))
            {
                try
                {
                    using (var fs = new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    using (var tmp = Image.FromStream(fs))
                        _logo = new Bitmap(tmp);
                }
                catch { }
            }
        }

        private void BuildUi()
        {
            Text = "PS1 Native PC Hub " + AppVersion + " \u2014 Ricky_Dzm";
            Size = new Size(1064, 720);
            MinimumSize = new Size(860, 580);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            Font = new Font("Segoe UI", 9.2f);
            DoubleBuffered = true;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            // Header with subtle glow + PlayStation motif
            var header = new Panel { Dock = DockStyle.Top, Height = 88, BackColor = Theme.Header };
            header.Paint += (s, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Theme.DrawPsGlyphs(g, new Rectangle(0, 0, header.Width, header.Height), 14);
                using (var lg = new LinearGradientBrush(new Rectangle(0, header.Height - 2, header.Width, 2),
                    Theme.Accent, Color.FromArgb(40, 0, 178, 240), 0f))
                    g.FillRectangle(lg, 0, header.Height - 2, header.Width, 2);
            };
            Controls.Add(header);

            if (_logo != null)
            {
                header.Controls.Add(new PictureBox
                {
                    Image = _logo,
                    SizeMode = PictureBoxSizeMode.Zoom,
                    Size = new Size(48, 48),
                    Location = new Point(24, 20),
                    BackColor = Color.Transparent
                });
            }

            int titleX = _logo != null ? 84 : 24;
            header.Controls.Add(new Label
            {
                Text = "PS1 Native PC Hub",
                Font = new Font("Segoe UI", 16.5f, FontStyle.Bold),
                ForeColor = Theme.Text,
                AutoSize = true,
                Location = new Point(titleX, 17),
                BackColor = Color.Transparent
            });
            header.Controls.Add(new Label
            {
                Text = T("Static Recompilation  \u00B7  Tanpa Emulator  \u00B7  psxrecomp  \u00B7  ", "Static Recompilation  \u00B7  No Emulator  \u00B7  psxrecomp  \u00B7  ") + AppVersion,
                Font = new Font("Segoe UI", 8.6f),
                ForeColor = Theme.TextSecondary,
                AutoSize = true,
                Location = new Point(titleX + 2, 49),
                BackColor = Color.Transparent
            });

            _searchBox = new DarkSearchBox(T("Cari game / serial...", "Search game / serial..."))
            {
                Location = new Point(Width - 524, 27),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            _searchBox.Input.TextChanged += (s, e) => RenderGames();
            header.Controls.Add(_searchBox);

            _btnLang = new RoundButton
            {
                Text = Lang == "en" ? "EN" : "ID",
                Size = new Size(48, 34),
                Location = new Point(Width - 284, 27),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                FillColor = Theme.Surface,
                HoverFillColor = Theme.SurfaceHover,
                BorderColor = Theme.Border
            };
            _btnLang.Click += (s, e) =>
            {
                _state.language = Lang == "en" ? "id" : "en";
                SaveState();
                _btnLang.Text = Lang == "en" ? "EN" : "ID";
                UpdateFilterLabels();
                RenderGames();
            };
            header.Controls.Add(_btnLang);

            _btnCheck = new RoundButton
            {
                Text = T("Cek Update", "Check Update"),
                Size = new Size(106, 34),
                Location = new Point(Width - 226, 27),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                FillColor = Theme.Surface,
                HoverFillColor = Theme.SurfaceHover,
                BorderColor = Theme.Border
            };
            _btnCheck.Click += async (s, e) => await CheckUpdatesAsync();
            header.Controls.Add(_btnCheck);

            var btnGh = new RoundButton
            {
                Text = "GitHub",
                Size = new Size(76, 34),
                Location = new Point(Width - 110, 27),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                FillColor = Theme.Surface,
                HoverFillColor = Theme.SurfaceHover,
                BorderColor = Theme.Border
            };
            btnGh.Click += (s, e) => { try { Process.Start("https://github.com/" + GhRepo); } catch { } };
            header.Controls.Add(btnGh);

            // Filter toolbar
            var bar = new Panel { Dock = DockStyle.Top, Height = 58, BackColor = Theme.Bg };
            Controls.Add(bar);

            _btnAll = MakeTabBtn(T("Semua", "All"), 24, "all", 88);
            _btnInst = MakeTabBtn(T("Terpasang", "Installed"), 120, "installed", 104);
            _btnFav = MakeTabBtn(T("Favorit", "Favorites"), 232, "fav", 92);
            bar.Controls.AddRange(new Control[] { _btnAll, _btnInst, _btnFav });

            _sortBox = new DarkDropdown
            {
                Size = new Size(184, 34),
                Location = new Point(Width - 224, 14),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            _sortBox.Items.Add(T("Urut: Nama", "Sort: Name"));
            _sortBox.Items.Add(T("Urut: Waktu Main", "Sort: Playtime"));
            _sortBox.SelectedIndex = _state.sortBy == "playtime" ? 1 : 0;
            _sortBox.SelectedIndexChanged += (s, e) =>
            {
                _state.sortBy = _sortBox.SelectedIndex == 1 ? "playtime" : "name";
                SaveState();
                RenderGames();
            };
            bar.Controls.Add(_sortBox);

            // Grid
            _grid = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(24, 6, 16, 24),
                BackColor = Theme.Bg
            };
            Controls.Add(_grid);
            Resize += (s, e) => { if (Catalog.Count == 0 && BuildAllGames().Count == 0) RenderGames(); };

            // Footer
            var footer = new Panel { Dock = DockStyle.Bottom, Height = 38, BackColor = Theme.Header };
            footer.Paint += (s, e) =>
            {
                using (var pen = new Pen(Theme.Border, 1f))
                    e.Graphics.DrawLine(pen, 0, 0, footer.Width, 0);
            };
            Controls.Add(footer);
            _statusLbl = new Label
            {
                ForeColor = Theme.TextMuted,
                Font = new Font("Segoe UI", 8.4f),
                AutoSize = true,
                Location = new Point(24, 11)
            };
            footer.Controls.Add(_statusLbl);

            header.BringToFront();
            bar.BringToFront();
            footer.BringToFront();
            _grid.BringToFront();
            UpdateFilterLabels();
        }

        private RoundButton MakeTabBtn(string text, int x, string tag, int w)
        {
            var b = new RoundButton
            {
                Text = text,
                Tag = tag,
                Location = new Point(x, 14),
                Size = new Size(w, 34),
                Radius = 8f,
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold)
            };
            b.Click += (s, e) => { _filter = tag; UpdateFilterLabels(); RenderGames(); };
            return b;
        }

        private void UpdateFilterLabels()
        {
            _btnAll.Text = T("Semua", "All");
            _btnInst.Text = T("Terpasang", "Installed");
            _btnFav.Text = T("Favorit", "Favorites");
            _btnCheck.Text = T("Cek Update", "Check Update");
            foreach (var b in new[] { _btnAll, _btnInst, _btnFav })
            {
                bool active = (string)b.Tag == _filter;
                b.FillColor = active ? Theme.Accent : Theme.Surface;
                b.HoverFillColor = active ? Theme.AccentHover : Theme.SurfaceHover;
                b.ForeColor = active ? Theme.AccentText : Theme.TextSecondary;
                b.ShowBorder = !active;
                b.BorderColor = Theme.Border;
                b.Invalidate();
            }
        }

        private List<CatalogGame> BuildAllGames()
        {
            var list = new List<CatalogGame>(Catalog);
            var known = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var c in Catalog) known.Add(c.FolderName);
            if (Directory.Exists(_gamesDir))
            {
                foreach (var dir in Directory.GetDirectories(_gamesDir))
                {
                    string name = Path.GetFileName(dir);
                    if (known.Contains(name)) continue;
                    string gp = Path.Combine(dir, "game.json");
                    if (!File.Exists(gp)) continue;
                    try
                    {
                        var m = _json.Deserialize<HubGameManifest>(File.ReadAllText(gp, Encoding.UTF8));
                        if (m == null) continue;
                        var cg = new CatalogGame(
                            Regex.Replace(name.ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-'),
                            name,
                            string.IsNullOrEmpty(m.title) ? name : m.title,
                            string.IsNullOrEmpty(m.serial) ? "PSX" : m.serial,
                            "Local Port", "", "", "", "", Theme.Accent, Theme.AccentDeep);
                        cg.LocalOnly = true;
                        list.Add(cg);
                    }
                    catch { }
                }
            }
            return list;
        }

        private void RenderGames()
        {
            _grid.SuspendLayout();
            _grid.Controls.Clear();

            string q = (_searchBox.Input.Text ?? "").Trim().ToLowerInvariant();
            var games = BuildAllGames();
            var filtered = new List<CatalogGame>();
            int installedCount = 0;

            foreach (var g in games)
            {
                string folder = Path.Combine(_gamesDir, g.FolderName);
                bool inst = Directory.Exists(folder) && File.Exists(Path.Combine(folder, "game.json"));
                if (inst) installedCount++;
                GamePlayStat st;
                _state.stats.TryGetValue(g.Slug, out st);
                if (_filter == "installed" && !inst) continue;
                if (_filter == "fav" && (st == null || !st.favorite)) continue;
                if (!string.IsNullOrEmpty(q) &&
                    !g.Title.ToLowerInvariant().Contains(q) &&
                    !(g.Serial ?? "").ToLowerInvariant().Contains(q) &&
                    !(g.Tag ?? "").ToLowerInvariant().Contains(q))
                    continue;
                filtered.Add(g);
            }

            if (_state.sortBy == "playtime")
                filtered.Sort((a, b) =>
                {
                    long pa = _state.stats.ContainsKey(a.Slug) ? _state.stats[a.Slug].playSeconds : 0;
                    long pb = _state.stats.ContainsKey(b.Slug) ? _state.stats[b.Slug].playSeconds : 0;
                    int cmp = pb.CompareTo(pa);
                    return cmp != 0 ? cmp : string.Compare(a.Title, b.Title, StringComparison.OrdinalIgnoreCase);
                });
            else
                filtered.Sort((a, b) => string.Compare(a.Title, b.Title, StringComparison.OrdinalIgnoreCase));

            if (filtered.Count == 0)
            {
                int cw = Math.Max(680, _grid.ClientSize.Width - 48);
                var empty = new Panel { Width = cw, Height = 380, Margin = new Padding(0, 8, 0, 0), BackColor = Color.Transparent };
                empty.Paint += (s, e) =>
                {
                    var g = e.Graphics;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                    var rect = new RectangleF(0.5f, 0.5f, empty.Width - 2f, empty.Height - 2f);
                    using (var path = Theme.RoundRect(rect, 14f))
                    using (var bg = new SolidBrush(Theme.Surface))
                    using (var pen = new Pen(Theme.Border, 1f))
                    {
                        g.FillPath(bg, path);
                        g.DrawPath(pen, path);
                    }
                    // Subtle accent glow strip at top
                    using (var top = Theme.RoundTopRect(new RectangleF(1, 1, empty.Width - 3, 4), 14f))
                    using (var lg = new LinearGradientBrush(new Rectangle(0, 0, empty.Width, 6), Theme.Accent, Color.FromArgb(40, 0, 178, 240), 0f))
                        g.FillPath(lg, top);

                    Theme.DrawPsGlyphs(g, new Rectangle(0, 8, empty.Width - 16, 60), 26);

                    // Eyebrow pill
                    using (var pill = Theme.RoundRect(new RectangleF(32, 32, 182, 24), 6f))
                    using (var pbr = new SolidBrush(Color.FromArgb(30, 0, 178, 240)))
                        g.FillPath(pbr, pill);
                    using (var fEye = new Font("Segoe UI", 7.4f, FontStyle.Bold))
                    using (var bEye = new SolidBrush(Theme.Accent))
                        g.DrawString("ENGINE SIAP  \u00B7  PSXRECOMP", fEye, bEye, 42, 38);

                    using (var fH = new Font("Segoe UI", 18f, FontStyle.Bold))
                    using (var bH = new SolidBrush(Theme.Text))
                        g.DrawString(T("Mulai Port Game PS1 Native Pertama", "Start Your First Native PS1 Port"), fH, bH, 32, 70);

                    using (var fP = new Font("Segoe UI", 9.6f))
                    using (var bP = new SolidBrush(Theme.TextSecondary))
                        g.DrawString(T("Game dijalankan native di PC Windows tanpa emulator. Ikuti 3 langkah ringkas di bawah:",
                                       "Games run natively on Windows PC without an emulator. Follow the 3 quick steps below:"),
                            fP, bP, 32, 108);

                    // 3 onboarding step cards
                    int gap = 16;
                    int cardW = (empty.Width - 64 - gap * 2) / 3;
                    string[] nums = { "01", "02", "03" };
                    string[] titles = {
                        T("Siapkan Disc", "Prepare Disc"),
                        T("Static Recompile", "Static Recompile"),
                        T("Pack & Main", "Pack & Play")
                    };
                    string[] descs = {
                        T("Dukung .chd (native libchdr), .bin/.cue, .iso, atau .img.", "Supports .chd (native libchdr), .bin/.cue, .iso, or .img."),
                        T("Jalankan psxrecomp (MIT OpenBIOS) untuk menghasilkan EXE native.", "Run psxrecomp (MIT OpenBIOS) to build a native EXE."),
                        T("Taruh hasil di Games\\<Nama>\\ beserta game.json agar muncul di Hub.", "Place output in Games\\<Name>\\ with game.json to show here.")
                    };
                    for (int i = 0; i < 3; i++)
                    {
                        var cr = new RectangleF(32 + i * (cardW + gap), 152, cardW, 130);
                        using (var cp = Theme.RoundRect(cr, 10f))
                        using (var cbg = new SolidBrush(Theme.SurfaceSubtle))
                        using (var cpen = new Pen(Theme.Border, 1f))
                        {
                            g.FillPath(cbg, cp);
                            g.DrawPath(cpen, cp);
                        }
                        using (var fNum = new Font("Segoe UI", 8f, FontStyle.Bold))
                        using (var bNum = new SolidBrush(Theme.Accent))
                            g.DrawString(nums[i], fNum, bNum, cr.X + 16, cr.Y + 14);
                        using (var fT = new Font("Segoe UI", 10.5f, FontStyle.Bold))
                        using (var bT = new SolidBrush(Theme.Text))
                            g.DrawString(titles[i], fT, bT, cr.X + 16, cr.Y + 34);
                        using (var fD = new Font("Segoe UI", 8.6f))
                        using (var bD = new SolidBrush(Theme.TextSecondary))
                            g.DrawString(descs[i], fD, bD, new RectangleF(cr.X + 16, cr.Y + 62, cr.Width - 32, 56));
                    }
                };

                var btnOpen = new RoundButton
                {
                    Text = T("Buka Folder Games\\", "Open Games\\ Folder"),
                    FillColor = Theme.Accent,
                    HoverFillColor = Theme.AccentHover,
                    ForeColor = Theme.AccentText,
                    ShowBorder = false,
                    Radius = 8f,
                    Size = new Size(192, 40),
                    Location = new Point(32, 310)
                };
                btnOpen.Click += (s, e) => { try { Process.Start("explorer.exe", _gamesDir); } catch { } };
                empty.Controls.Add(btnOpen);

                var btnDocs = new RoundButton
                {
                    Text = T("Buka Panduan WORKFLOW.md", "Open WORKFLOW.md Guide"),
                    FillColor = Theme.SurfaceSubtle,
                    HoverFillColor = Theme.SurfaceHover,
                    BorderColor = Theme.BorderLight,
                    ForeColor = Theme.Text,
                    Radius = 8f,
                    Size = new Size(220, 40),
                    Location = new Point(236, 310)
                };
                btnDocs.Click += (s, e) =>
                {
                    string doc = Path.Combine(_rootDir, "ps1-native-recomp", "docs", "WORKFLOW.md");
                    if (File.Exists(doc)) try { Process.Start(doc); } catch { }
                    else try { Process.Start("https://github.com/" + GhRepo); } catch { }
                };
                empty.Controls.Add(btnDocs);
                _grid.Controls.Add(empty);
            }
            else
            {
                foreach (var g in filtered)
                {
                    string folder = Path.Combine(_gamesDir, g.FolderName);
                    bool inst = Directory.Exists(folder) && File.Exists(Path.Combine(folder, "game.json"));
                    bool upd = _updates.ContainsKey(g.Slug) && _updates[g.Slug];
                    GamePlayStat st;
                    _state.stats.TryGetValue(g.Slug, out st);
                    var card = new GameCard(g, inst, upd, folder, st, Lang);
                    card.OnPlay = LaunchGame;
                    card.OnOpenFolder = x => { try { Process.Start("explorer.exe", Path.Combine(_gamesDir, x.FolderName)); } catch { } };
                    card.OnToggleFav = x =>
                    {
                        if (!_state.stats.ContainsKey(x.Slug)) _state.stats[x.Slug] = new GamePlayStat();
                        _state.stats[x.Slug].favorite = !_state.stats[x.Slug].favorite;
                        SaveState();
                        RenderGames();
                    };
                    card.OnDownload = async x => await DownloadGameAsync(x);
                    _grid.Controls.Add(card);
                }
            }

            _statusLbl.Text = string.Format(
                T("Katalog: {0} game   \u00B7   Terpasang: {1}   \u00B7   Hub {2}   \u00B7   by Ricky_Dzm",
                  "Catalog: {0} games   \u00B7   Installed: {1}   \u00B7   Hub {2}   \u00B7   by Ricky_Dzm"),
                games.Count, installedCount, AppVersion);
            _grid.ResumeLayout();
        }

        private void LaunchGame(CatalogGame g)
        {
            string folder = Path.Combine(_gamesDir, g.FolderName);
            string launcherExe = null;
            try
            {
                var gp = Path.Combine(folder, "game.json");
                if (File.Exists(gp))
                {
                    var m = _json.Deserialize<HubGameManifest>(File.ReadAllText(gp, Encoding.UTF8));
                    if (m != null && !string.IsNullOrEmpty(m.launcher))
                    {
                        string p = Path.Combine(folder, m.launcher);
                        if (File.Exists(p)) launcherExe = p;
                    }
                }
                if (launcherExe == null)
                {
                    var exes = Directory.GetFiles(folder, "*Launcher*.exe");
                    if (exes.Length > 0) launcherExe = exes[0];
                }
                if (launcherExe == null)
                {
                    MessageBox.Show(this, T("File launcher tidak ditemukan di:\n", "Launcher executable not found in:\n") + folder,
                        "PS1 Native PC Hub", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                var psi = new ProcessStartInfo(launcherExe) { WorkingDirectory = folder, UseShellExecute = true };
                var start = DateTime.UtcNow;
                var proc = Process.Start(psi);
                if (!_state.stats.ContainsKey(g.Slug)) _state.stats[g.Slug] = new GamePlayStat();
                _state.stats[g.Slug].lastPlayedUtc = start.ToString("o");
                SaveState();
                if (proc != null)
                {
                    Task.Run(() =>
                    {
                        try
                        {
                            proc.WaitForExit();
                            long secs = (long)Math.Max(0, (DateTime.UtcNow - start).TotalSeconds);
                            BeginInvoke((Action)(() =>
                            {
                                _state.stats[g.Slug].playSeconds += secs;
                                SaveState();
                                RenderGames();
                            }));
                        }
                        catch { }
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Launch Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async Task CheckUpdatesAsync()
        {
            _statusLbl.Text = T("Memeriksa update dari GitHub Releases...", "Checking updates from GitHub Releases...");
            try
            {
                using (var wc = new WebClient())
                {
                    wc.Headers.Add("User-Agent", "PS1-Native-PC-Hub/" + AppVersion);
                    string raw = await wc.DownloadStringTaskAsync("https://api.github.com/repos/" + GhRepo + "/releases");
                    var arr = _json.Deserialize<List<Dictionary<string, object>>>(raw);
                    int found = 0;
                    if (arr != null)
                    {
                        foreach (var rel in arr)
                        {
                            string tag = rel.ContainsKey("tag_name") ? Convert.ToString(rel["tag_name"]) : "";
                            if (string.IsNullOrEmpty(tag)) continue;
                            if (tag.StartsWith("ps1-native-hub-v", StringComparison.OrdinalIgnoreCase) &&
                                !tag.EndsWith("-" + AppVersion, StringComparison.OrdinalIgnoreCase))
                                found++;
                            foreach (var g in Catalog)
                            {
                                if (!string.IsNullOrEmpty(g.ReleaseTag) && tag.Equals(g.ReleaseTag, StringComparison.OrdinalIgnoreCase))
                                {
                                    string hvPath = Path.Combine(_gamesDir, g.FolderName, ".hub_version.json");
                                    if (!File.Exists(hvPath)) continue;
                                    var local = _json.Deserialize<HubVersionInfo>(File.ReadAllText(hvPath, Encoding.UTF8));
                                    var assets = rel.ContainsKey("assets") ? rel["assets"] as System.Collections.ArrayList : null;
                                    if (assets != null && assets.Count > 0)
                                    {
                                        var a = assets[0] as Dictionary<string, object>;
                                        long rSize = a != null && a.ContainsKey("size") ? Convert.ToInt64(a["size"]) : 0;
                                        string rUpd = a != null && a.ContainsKey("updated_at") ? Convert.ToString(a["updated_at"]) : "";
                                        bool diff = local == null || local.size != rSize || local.updatedAt != rUpd;
                                        _updates[g.Slug] = diff;
                                        if (diff) found++;
                                    }
                                }
                            }
                        }
                    }
                    RenderGames();
                    _statusLbl.Text = found > 0
                        ? string.Format(T("Ditemukan {0} update tersedia.", "Found {0} available update(s)."), found)
                        : T("Semua sudah versi terbaru.", "Everything is up to date.");
                }
            }
            catch (Exception ex)
            {
                _statusLbl.Text = T("Gagal cek update: ", "Update check failed: ") + ex.Message;
            }
        }

        private async Task DownloadGameAsync(CatalogGame g)
        {
            if (string.IsNullOrEmpty(g.DownloadUrl))
            {
                if (!string.IsNullOrEmpty(g.ReleaseUrl)) try { Process.Start(g.ReleaseUrl); } catch { }
                return;
            }
            string tmpZip = Path.Combine(Path.GetTempPath(), g.Slug + ".zip");
            _statusLbl.Text = T("Mengunduh ", "Downloading ") + g.Title + "...";
            try
            {
                using (var wc = new WebClient())
                {
                    wc.Headers.Add("User-Agent", "PS1-Native-PC-Hub/" + AppVersion);
                    wc.DownloadProgressChanged += (s, e) =>
                        BeginInvoke((Action)(() => _statusLbl.Text = string.Format(T("Mengunduh {0}... {1}%", "Downloading {0}... {1}%"), g.Title, e.ProgressPercentage)));
                    await wc.DownloadFileTaskAsync(g.DownloadUrl, tmpZip);
                }
                _statusLbl.Text = T("Mengekstrak ", "Extracting ") + g.Title + "...";
                await Task.Run(() => ZipFile.ExtractToDirectory(tmpZip, _gamesDir));
                try { File.Delete(tmpZip); } catch { }
                _updates[g.Slug] = false;
                RenderGames();
                _statusLbl.Text = g.Title + T(" siap dimainkan!", " is ready to play!");
            }
            catch (Exception ex)
            {
                _statusLbl.Text = T("Gagal mengunduh: ", "Download failed: ") + ex.Message;
                MessageBox.Show(this, ex.Message, "Download Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new HubForm());
        }
    }
}
