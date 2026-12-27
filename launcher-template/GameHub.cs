using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Runtime.InteropServices;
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

    internal static class Ps1Colors
    {
        public static readonly Color Bg = Color.FromArgb(12, 15, 20);
        public static readonly Color Header = Color.FromArgb(16, 20, 28);
        public static readonly Color Card = Color.FromArgb(20, 25, 34);
        public static readonly Color CardHover = Color.FromArgb(26, 33, 45);
        public static readonly Color Border = Color.FromArgb(39, 48, 64);
        public static readonly Color Accent = Color.FromArgb(0, 174, 239);
        public static readonly Color AccentDark = Color.FromArgb(0, 122, 178);
        public static readonly Color Silver = Color.FromArgb(138, 150, 168);
        public static readonly Color Text = Color.FromArgb(232, 238, 246);
        public static readonly Color Muted = Color.FromArgb(148, 160, 178);
        public static readonly Color Ok = Color.FromArgb(52, 211, 153);
        public static readonly Color Warn = Color.FromArgb(251, 191, 36);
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
            Width = 300;
            Height = 266;
            Margin = new Padding(8);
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
            var btnFav = new Button
            {
                Text = Stat.favorite ? "\u2605" : "\u2606",
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = Stat.favorite ? Ps1Colors.Warn : Ps1Colors.Text,
                BackColor = Color.FromArgb(180, 12, 15, 20),
                FlatStyle = FlatStyle.Flat,
                Size = new Size(34, 28),
                Location = new Point(Width - 44, 10),
                Cursor = Cursors.Hand
            };
            btnFav.FlatAppearance.BorderSize = 0;
            btnFav.Click += (s, e) => { if (OnToggleFav != null) OnToggleFav(Game); };
            Controls.Add(btnFav);

            var btnMain = new Button
            {
                Text = Installed
                    ? (HasUpdate ? T("UPDATE & MAIN", "UPDATE & PLAY") : T("MAIN", "PLAY"))
                    : T("UNDUH", "DOWNLOAD"),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Installed ? (HasUpdate ? Color.FromArgb(217, 119, 6) : Game.AccentA) : Ps1Colors.AccentDark,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(Installed ? 196 : 272, 34),
                Location = new Point(14, Height - 48),
                Cursor = Cursors.Hand
            };
            btnMain.FlatAppearance.BorderSize = 0;
            btnMain.Click += (s, e) =>
            {
                if (Installed && !HasUpdate) { if (OnPlay != null) OnPlay(Game); }
                else if (HasUpdate && OnDownload != null) OnDownload(Game);
                else if (OnDownload != null) OnDownload(Game);
            };
            Controls.Add(btnMain);

            if (Installed)
            {
                var btnDir = new Button
                {
                    Text = T("Folder", "Folder"),
                    Font = new Font("Segoe UI", 8.5f),
                    ForeColor = Ps1Colors.Text,
                    BackColor = Color.FromArgb(36, 44, 58),
                    FlatStyle = FlatStyle.Flat,
                    Size = new Size(68, 34),
                    Location = new Point(218, Height - 48),
                    Cursor = Cursors.Hand
                };
                btnDir.FlatAppearance.BorderSize = 0;
                btnDir.Click += (s, e) => { if (OnOpenFolder != null) OnOpenFolder(Game); };
                Controls.Add(btnDir);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var path = RoundRect(rect, 10))
            using (var bg = new SolidBrush(_hover ? Ps1Colors.CardHover : Ps1Colors.Card))
            using (var pen = new Pen(_hover ? Game.AccentA : Ps1Colors.Border, _hover ? 1.5f : 1f))
            {
                g.FillPath(bg, path);
                g.DrawPath(pen, path);
            }

            // Banner area
            var bRect = new Rectangle(1, 1, Width - 2, 138);
            using (var clip = RoundTopRect(bRect, 10))
            {
                g.SetClip(clip);
                if (Banner != null)
                {
                    g.DrawImage(Banner, bRect);
                }
                else
                {
                    using (var lg = new LinearGradientBrush(bRect, Game.AccentA, Color.FromArgb(14, 18, 26), 35f))
                        g.FillRectangle(lg, bRect);
                    using (var fBig = new Font("Segoe UI", 22f, FontStyle.Bold))
                    using (var br = new SolidBrush(Color.FromArgb(45, 255, 255, 255)))
                        g.DrawString("PS1", fBig, br, 16, 16);
                }
                using (var fade = new LinearGradientBrush(new Rectangle(0, 75, Width, 66),
                    Color.FromArgb(0, 20, 25, 34), Color.FromArgb(245, 20, 25, 34), 90f))
                    g.FillRectangle(fade, 0, 75, Width, 66);
                g.ResetClip();
            }

            // Status pill
            string statusTxt = Installed
                ? (HasUpdate ? T("UPDATE", "UPDATE") : T("TERPASANG", "INSTALLED"))
                : (string.IsNullOrEmpty(Game.SizeLabel) ? T("KATALOG", "CATALOG") : Game.SizeLabel);
            Color dotCol = Installed ? (HasUpdate ? Ps1Colors.Warn : Ps1Colors.Ok) : Ps1Colors.Accent;
            using (var br = new SolidBrush(Color.FromArgb(200, 12, 15, 20)))
            using (var pill = RoundRect(new Rectangle(12, 10, 96, 22), 6))
                g.FillPath(br, pill);
            using (var dot = new SolidBrush(dotCol))
                g.FillEllipse(dot, 20, 17, 8, 8);
            using (var f = new Font("Segoe UI", 7.2f, FontStyle.Bold))
            using (var tb = new SolidBrush(Ps1Colors.Text))
                g.DrawString(statusTxt, f, tb, 33, 14);

            // Title & meta
            using (var fTitle = new Font("Segoe UI", 11.2f, FontStyle.Bold))
            using (var brTitle = new SolidBrush(Ps1Colors.Text))
                g.DrawString(Game.Title, fTitle, brTitle, new RectangleF(14, 146, Width - 28, 28));

            string meta = (Game.Serial ?? "PSX") + (string.IsNullOrEmpty(Game.Tag) ? "" : "  \u00B7  " + Game.Tag);
            using (var fMeta = new Font("Segoe UI", 8.5f))
            using (var brMeta = new SolidBrush(Ps1Colors.Muted))
                g.DrawString(meta, fMeta, brMeta, 14, 174);

            string playTxt = Stat.playSeconds > 0
                ? string.Format(T("Waktu main: {0:0.0} jam", "Played: {0:0.0} hrs"), Stat.playSeconds / 3600.0)
                : (Installed ? T("Siap dimainkan native", "Ready to play natively") : T("Tersedia di GitHub Releases", "Available on GitHub Releases"));
            using (var fPlay = new Font("Segoe UI", 8f))
            using (var brPlay = new SolidBrush(Ps1Colors.Silver))
                g.DrawString(playTxt, fPlay, brPlay, 14, 196);
        }

        private static GraphicsPath RoundRect(Rectangle r, int rad)
        {
            var p = new GraphicsPath();
            int d = rad * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        private static GraphicsPath RoundTopRect(Rectangle r, int rad)
        {
            var p = new GraphicsPath();
            int d = rad * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddLine(r.Right, r.Bottom, r.X, r.Bottom);
            p.CloseFigure();
            return p;
        }
    }

    internal sealed class HubForm : Form
    {
        private const string AppVersion = "v1.0.0";
        private const string GhRepo = "RickyDzm/PS-1-NATIVE-PC";

        // Daftarkan port game PS1 resmi di katalog ini:
        private static readonly List<CatalogGame> Catalog = new List<CatalogGame>
        {
            // Contoh:
            // new CatalogGame("tomba", "Tomba!", "Tomba! (USA)", "SCUS-94236", "Platformer",
            //     "tomba-v1.0.0", "0 MB",
            //     "https://github.com/RickyDzm/PS-1-NATIVE-PC/releases/download/tomba-v1.0.0/Tomba!.v1.0.0.zip",
            //     "https://github.com/RickyDzm/PS-1-NATIVE-PC/releases/tag/tomba-v1.0.0",
            //     Color.FromArgb(0, 174, 239), Color.FromArgb(255, 118, 168))
        };

        private readonly string _rootDir;
        private readonly string _gamesDir;
        private readonly string _statePath;
        private readonly JavaScriptSerializer _json = new JavaScriptSerializer();
        private HubUserState _state;
        private readonly Dictionary<string, bool> _updates = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

        private FlowLayoutPanel _grid;
        private TextBox _searchBox;
        private ComboBox _sortBox;
        private Button _btnAll, _btnInst, _btnFav, _btnLang, _btnCheck;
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
            try
            {
                File.WriteAllText(_statePath, _json.Serialize(_state), new UTF8Encoding(false));
            }
            catch { }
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
            Text = "PS1 Native PC Hub " + AppVersion + " - by Ricky_Dzm";
            Size = new Size(1040, 700);
            MinimumSize = new Size(820, 560);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Ps1Colors.Bg;
            ForeColor = Ps1Colors.Text;
            Font = new Font("Segoe UI", 9.5f);
            DoubleBuffered = true;

            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            // Header
            var header = new Panel { Dock = DockStyle.Top, Height = 82, BackColor = Ps1Colors.Header };
            header.Paint += (s, e) =>
            {
                using (var pen = new Pen(Ps1Colors.Accent, 2f))
                    e.Graphics.DrawLine(pen, 0, header.Height - 1, header.Width, header.Height - 1);
            };
            Controls.Add(header);

            if (_logo != null)
            {
                header.Controls.Add(new PictureBox
                {
                    Image = _logo,
                    SizeMode = PictureBoxSizeMode.Zoom,
                    Size = new Size(48, 48),
                    Location = new Point(22, 16),
                    BackColor = Color.Transparent
                });
            }

            int titleX = _logo != null ? 82 : 24;
            header.Controls.Add(new Label
            {
                Text = "PS1 NATIVE PC HUB",
                Font = new Font("Segoe UI", 16f, FontStyle.Bold),
                ForeColor = Ps1Colors.Text,
                AutoSize = true,
                Location = new Point(titleX, 14)
            });
            header.Controls.Add(new Label
            {
                Text = T("Static Recompilation \u00B7 Tanpa Emulator \u00B7 psxrecomp \u00B7 ", "Static Recompilation \u00B7 No Emulator \u00B7 psxrecomp \u00B7 ") + AppVersion,
                Font = new Font("Segoe UI", 8.8f),
                ForeColor = Ps1Colors.Accent,
                AutoSize = true,
                Location = new Point(titleX + 2, 46)
            });

            _searchBox = new TextBox
            {
                Width = 200,
                Location = new Point(Width - 470, 26),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                BackColor = Color.FromArgb(24, 30, 42),
                ForeColor = Ps1Colors.Text,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 9.5f)
            };
            _searchBox.TextChanged += (s, e) => RenderGames();
            header.Controls.Add(_searchBox);

            _btnLang = MakeHeaderBtn(Lang == "en" ? "EN" : "ID", Width - 258, 52);
            _btnLang.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnLang.Click += (s, e) =>
            {
                _state.language = Lang == "en" ? "id" : "en";
                SaveState();
                _btnLang.Text = Lang == "en" ? "EN" : "ID";
                UpdateFilterLabels();
                RenderGames();
            };
            header.Controls.Add(_btnLang);

            _btnCheck = MakeHeaderBtn(T("Cek Update", "Check Update"), Width - 198, 102);
            _btnCheck.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnCheck.Click += async (s, e) => await CheckUpdatesAsync();
            header.Controls.Add(_btnCheck);

            var btnGh = MakeHeaderBtn("GitHub", Width - 88, 66);
            btnGh.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnGh.Click += (s, e) => { try { Process.Start("https://github.com/" + GhRepo); } catch { } };
            header.Controls.Add(btnGh);

            // Filter bar
            var bar = new Panel { Dock = DockStyle.Top, Height = 50, BackColor = Ps1Colors.Bg };
            Controls.Add(bar);

            _btnAll = MakeTabBtn(T("Semua", "All"), 20, "all");
            _btnInst = MakeTabBtn(T("Terpasang", "Installed"), 116, "installed");
            _btnFav = MakeTabBtn(T("Favorit", "Favorites"), 228, "fav");
            bar.Controls.AddRange(new Control[] { _btnAll, _btnInst, _btnFav });

            _sortBox = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Width = 170,
                Location = new Point(Width - 194, 12),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                BackColor = Color.FromArgb(24, 30, 42),
                ForeColor = Ps1Colors.Text,
                FlatStyle = FlatStyle.Flat
            };
            _sortBox.Items.AddRange(new object[] { T("Urut: Nama", "Sort: Name"), T("Urut: Waktu Main", "Sort: Playtime") });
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
                Padding = new Padding(14, 6, 14, 16),
                BackColor = Ps1Colors.Bg
            };
            Controls.Add(_grid);

            // Footer
            var footer = new Panel { Dock = DockStyle.Bottom, Height = 34, BackColor = Ps1Colors.Header };
            Controls.Add(footer);
            _statusLbl = new Label
            {
                Text = T("Siap \u00B7 PS1 Native PC Hub ", "Ready \u00B7 PS1 Native PC Hub ") + AppVersion + " \u00B7 by Ricky_Dzm",
                ForeColor = Ps1Colors.Silver,
                Font = new Font("Segoe UI", 8.5f),
                AutoSize = true,
                Location = new Point(20, 9)
            };
            footer.Controls.Add(_statusLbl);

            // Correct docking order
            header.BringToFront();
            bar.BringToFront();
            footer.BringToFront();
            _grid.BringToFront();
            UpdateFilterLabels();
        }

        private Button MakeHeaderBtn(string text, int x, int w)
        {
            var b = new Button
            {
                Text = text,
                Location = new Point(x, 24),
                Size = new Size(w, 30),
                BackColor = Color.FromArgb(26, 33, 46),
                ForeColor = Ps1Colors.Text,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            };
            b.FlatAppearance.BorderColor = Ps1Colors.Border;
            return b;
        }

        private Button MakeTabBtn(string text, int x, string tag)
        {
            var b = new Button
            {
                Text = text,
                Tag = tag,
                Location = new Point(x, 10),
                Size = new Size(tag == "installed" ? 104 : 88, 30),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold)
            };
            b.FlatAppearance.BorderSize = 0;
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
                b.BackColor = active ? Ps1Colors.Accent : Color.FromArgb(22, 28, 38);
                b.ForeColor = active ? Color.FromArgb(10, 14, 20) : Ps1Colors.Muted;
            }
        }

        private List<CatalogGame> BuildAllGames()
        {
            var list = new List<CatalogGame>(Catalog);
            var known = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var c in Catalog) known.Add(c.FolderName);

            // Auto-discover any local port inside Games\<Nama>\game.json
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
                            "Local Port",
                            "",
                            "",
                            "",
                            "",
                            Ps1Colors.Accent,
                            Ps1Colors.AccentDark);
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

            string q = (_searchBox.Text ?? "").Trim().ToLowerInvariant();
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
                var empty = new Panel
                {
                    Width = Math.Max(600, _grid.ClientSize.Width - 60),
                    Height = 260,
                    Margin = new Padding(12),
                    BackColor = Ps1Colors.Card
                };
                empty.Paint += (s, e) =>
                {
                    using (var pen = new Pen(Ps1Colors.Border, 1f))
                        e.Graphics.DrawRectangle(pen, 0, 0, empty.Width - 1, empty.Height - 1);
                    using (var accent = new SolidBrush(Ps1Colors.Accent))
                        e.Graphics.FillRectangle(accent, 0, 0, empty.Width, 3);
                };
                empty.Controls.Add(new Label
                {
                    Text = T("Belum Ada Game PS1 Native", "No PS1 Native Games Yet"),
                    Font = new Font("Segoe UI", 14f, FontStyle.Bold),
                    ForeColor = Ps1Colors.Text,
                    AutoSize = true,
                    Location = new Point(28, 36)
                });
                empty.Controls.Add(new Label
                {
                    Text = T(
                        "Hub PS1 Native PC sudah siap digunakan!\n\n" +
                        "\u2022 Engine static recompilation: RetroPortingToolKit/psxrecomp (MIT OpenBIOS)\n" +
                        "\u2022 Taruh hasil port game di folder Games\\<Nama Game>\\ lengkap dengan game.json\n" +
                        "\u2022 Atau ikuti panduan lengkap di ps1-native-recomp\\docs\\WORKFLOW.md\n" +
                        "\u2022 Rilis katalog akan otomatis muncul dari GitHub: " + GhRepo,
                        "PS1 Native PC Hub is ready!\n\n" +
                        "\u2022 Static recompilation engine: RetroPortingToolKit/psxrecomp (MIT OpenBIOS)\n" +
                        "\u2022 Place ported games in Games\\<Game Name>\\ with a game.json manifest\n" +
                        "\u2022 Or follow the full guide in ps1-native-recomp\\docs\\WORKFLOW.md\n" +
                        "\u2022 Catalog releases will sync automatically from GitHub: " + GhRepo),
                    Font = new Font("Segoe UI", 9.5f),
                    ForeColor = Ps1Colors.Muted,
                    AutoSize = true,
                    Location = new Point(28, 76)
                });
                var btnOpen = new Button
                {
                    Text = T("Buka Folder Games\\", "Open Games\\ Folder"),
                    Size = new Size(180, 34),
                    Location = new Point(28, 200),
                    BackColor = Ps1Colors.Accent,
                    ForeColor = Color.FromArgb(10, 14, 20),
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                    Cursor = Cursors.Hand
                };
                btnOpen.FlatAppearance.BorderSize = 0;
                btnOpen.Click += (s, e) => { try { Process.Start("explorer.exe", _gamesDir); } catch { } };
                empty.Controls.Add(btnOpen);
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
                T("Katalog: {0} game  \u00B7  Terpasang: {1}  \u00B7  Hub {2}  \u00B7  by Ricky_Dzm",
                  "Catalog: {0} games  \u00B7  Installed: {1}  \u00B7  Hub {2}  \u00B7  by Ricky_Dzm"),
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
                    string api = "https://api.github.com/repos/" + GhRepo + "/releases";
                    string raw = await wc.DownloadStringTaskAsync(api);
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
                            {
                                _statusLbl.Text = T("Update Hub tersedia: ", "Hub update available: ") + tag;
                                found++;
                            }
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
                if (!string.IsNullOrEmpty(g.ReleaseUrl))
                    try { Process.Start(g.ReleaseUrl); } catch { }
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
