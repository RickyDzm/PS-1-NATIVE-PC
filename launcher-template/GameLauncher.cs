using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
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
                        new int[] { 2352, 24 }, // Mode 2 Form 1 (PS1 BIN/IMG)
                        new int[] { 2048, 0 },  // Standard ISO
                        new int[] { 2352, 16 }  // Mode 1 raw
                    };
                    foreach (var lay in layouts)
                    {
                        int secSize = lay[0];
                        int dataOff = lay[1];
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

        private Color _accentA = Color.FromArgb(0, 174, 239);
        private Color _accentB = Color.FromArgb(90, 101, 119);
        private readonly Color _bg = Color.FromArgb(12, 15, 20);
        private readonly Color _card = Color.FromArgb(20, 25, 34);
        private readonly Color _border = Color.FromArgb(39, 48, 64);
        private readonly Color _text = Color.FromArgb(232, 238, 246);
        private readonly Color _muted = Color.FromArgb(148, 160, 178);

        private Image _banner;
        private Image _creatorLogo;
        private TextBox _discBox;
        private Label _discLed;
        private ComboBox _scaleBox, _filterBox, _backendBox, _ctrlBox, _biosBox;
        private CheckBox _chkWide, _chkFull, _chkPgxp, _chkFastCd, _chkAudio;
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
            // Tambahkan blok else if untuk tema warna unik per game:
            if (s.Contains("SCUS-94236") || t.Contains("tomba"))
            {
                _accentA = Color.FromArgb(255, 86, 138);
                _accentB = Color.FromArgb(0, 174, 239);
            }
            else
            {
                _accentA = Color.FromArgb(0, 174, 239); // PS1 cyan default
                _accentB = Color.FromArgb(90, 101, 119); // PS1 silver slate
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
                _settings.filter = _filterBox.Text;
                _settings.backend = _backendBox.Text;
                _settings.controller = _ctrlBox.Text;
                _settings.biosMode = _biosBox.Text;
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
            _cheatLbl.Text = string.Format("Cheats ({0}/{1})", _cheatList.CheckedItems.Count, _cheatList.Items.Count);
        }

        private void BuildUi()
        {
            Text = _manifest.title + " - PS1 Native Launcher " + AppVersion;
            Size = new Size(920, 600);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = _bg;
            ForeColor = _text;
            Font = new Font("Segoe UI", 9.2f);
            DoubleBuffered = true;

            // Hero banner
            var hero = new Panel { Dock = DockStyle.Top, Height = 190 };
            hero.Paint += (s, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                if (_banner != null) g.DrawImage(_banner, new Rectangle(0, 0, hero.Width, hero.Height));
                else
                {
                    using (var lg = new LinearGradientBrush(hero.ClientRectangle, _accentA, _bg, 25f))
                        g.FillRectangle(lg, hero.ClientRectangle);
                }
                using (var leftFade = new LinearGradientBrush(new Rectangle(0, 0, 560, hero.Height),
                    Color.FromArgb(240, 12, 15, 20), Color.FromArgb(0, 12, 15, 20), 0f))
                    g.FillRectangle(leftFade, 0, 0, 560, hero.Height);
                using (var botFade = new LinearGradientBrush(new Rectangle(0, hero.Height - 50, hero.Width, 50),
                    Color.FromArgb(0, 12, 15, 20), _bg, 90f))
                    g.FillRectangle(botFade, 0, hero.Height - 50, hero.Width, 50);
                using (var pen = new Pen(_accentA, 2f))
                    g.DrawLine(pen, 0, hero.Height - 1, hero.Width, hero.Height - 1);

                using (var fTag = new Font("Segoe UI", 8.2f, FontStyle.Bold))
                using (var bTag = new SolidBrush(_accentA))
                    g.DrawString("PS1 NATIVE PC  \u00B7  " + (_manifest.serial ?? "PSX") + "  \u00B7  " + AppVersion, fTag, bTag, 26, 48);
                using (var fTitle = new Font("Segoe UI", 24f, FontStyle.Bold))
                using (var bTitle = new SolidBrush(_text))
                    g.DrawString(_manifest.title, fTitle, bTitle, 24, 72);
                using (var fSub = new Font("Segoe UI", 9.5f))
                using (var bSub = new SolidBrush(_muted))
                    g.DrawString(T("Berjalan native di PC tanpa emulator (psxrecomp)", "Runs natively on PC without an emulator (psxrecomp)"), fSub, bSub, 26, 120);
            };
            Controls.Add(hero);

            if (_creatorLogo != null)
            {
                hero.Controls.Add(new PictureBox
                {
                    Image = _creatorLogo,
                    SizeMode = PictureBoxSizeMode.Zoom,
                    Size = new Size(36, 36),
                    Location = new Point(Width - 68, 16),
                    BackColor = Color.Transparent
                });
            }

            // Disc row
            Controls.Add(new Label { Text = T("File Disc (.chd / .bin / .cue / .iso / .img)", "Disc Image (.chd / .bin / .cue / .iso / .img)"), ForeColor = _muted, AutoSize = true, Location = new Point(26, 204) });
            _discBox = new TextBox
            {
                Text = _settings.discPath ?? "",
                Location = new Point(26, 226),
                Width = 650,
                BackColor = _card,
                ForeColor = _text,
                BorderStyle = BorderStyle.FixedSingle
            };
            _discBox.TextChanged += (s, e) => RefreshDiscStatus();
            Controls.Add(_discBox);

            var btnBrowse = new Button
            {
                Text = T("Pilih Disc...", "Browse..."),
                Location = new Point(686, 224),
                Size = new Size(106, 27),
                BackColor = Color.FromArgb(30, 38, 52),
                ForeColor = _text,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnBrowse.FlatAppearance.BorderColor = _border;
            btnBrowse.Click += (s, e) =>
            {
                using (var ofd = new OpenFileDialog { Filter = "PS1 Disc (*.chd;*.cue;*.bin;*.iso;*.img)|*.chd;*.cue;*.bin;*.iso;*.img|All (*.*)|*.*" })
                {
                    if (ofd.ShowDialog(this) == DialogResult.OK) _discBox.Text = ofd.FileName;
                }
            };
            Controls.Add(btnBrowse);

            _discLed = new Label { Location = new Point(802, 229), AutoSize = true, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), ForeColor = _muted };
            Controls.Add(_discLed);

            // Settings card
            var leftCard = new Panel { Location = new Point(26, 266), Size = new Size(510, 222), BackColor = _card };
            leftCard.Paint += (s, e) => { using (var p = new Pen(_border)) e.Graphics.DrawRectangle(p, 0, 0, leftCard.Width - 1, leftCard.Height - 1); };
            Controls.Add(leftCard);

            AddLabelCombo(leftCard, T("Skala Resolusi", "Resolution Scale"), 18, 18, out _scaleBox, new[] { "1x (Native)", "2x", "3x", "4x" }, Math.Max(0, Math.Min(3, _settings.scale - 1)));
            AddLabelCombo(leftCard, T("Filter Gambar", "Image Filter"), 264, 18, out _filterBox, new[] { "Sharp", "Smooth", "CRT" }, _settings.filter);
            AddLabelCombo(leftCard, "Backend", 18, 74, out _backendBox, new[] { "Auto", "OpenGL", "Software" }, _settings.backend);
            AddLabelCombo(leftCard, T("Kontroler", "Controller"), 264, 74, out _ctrlBox, new[] { "DualShock", "Analog", "Digital" }, _settings.controller);
            AddLabelCombo(leftCard, "BIOS", 18, 130, out _biosBox, new[] { "OpenBIOS", "SCPH1001.BIN" }, _settings.biosMode);

            _chkWide = AddChk(leftCard, "Widescreen 16:9", 264, 136, _settings.widescreen);
            _chkFull = AddChk(leftCard, "Fullscreen", 264, 162, _settings.fullscreen);
            _chkPgxp = AddChk(leftCard, "PGXP Anti-Wobble", 18, 186, _settings.pgxp);
            _chkFastCd = AddChk(leftCard, "Fast CD Loading", 184, 186, _settings.fastCd);
            _chkAudio = AddChk(leftCard, T("Audio Aktif", "Audio On"), 340, 186, _settings.audioEnabled);

            // Cheats card
            var rightCard = new Panel { Location = new Point(552, 266), Size = new Size(328, 222), BackColor = _card };
            rightCard.Paint += (s, e) => { using (var p = new Pen(_border)) e.Graphics.DrawRectangle(p, 0, 0, rightCard.Width - 1, rightCard.Height - 1); };
            Controls.Add(rightCard);

            _cheatLbl = new Label { Text = "Cheats (0/0)", ForeColor = _accentA, Font = new Font("Segoe UI", 9.2f, FontStyle.Bold), AutoSize = true, Location = new Point(14, 12) };
            rightCard.Controls.Add(_cheatLbl);

            _cheatList = new CheckedListBox
            {
                Location = new Point(14, 38),
                Size = new Size(300, 168),
                BackColor = Color.FromArgb(14, 18, 26),
                ForeColor = _text,
                BorderStyle = BorderStyle.FixedSingle,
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
            UpdateCheatCount();

            // Action bar
            var btnPlay = new Button
            {
                Text = T("MAIN SEKARANG", "PLAY NOW"),
                Location = new Point(26, 502),
                Size = new Size(250, 44),
                BackColor = _accentA,
                ForeColor = Color.FromArgb(10, 14, 20),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnPlay.FlatAppearance.BorderSize = 0;
            btnPlay.Click += (s, e) => LaunchRunner();
            Controls.Add(btnPlay);

            var btnGameDir = MakeSmallBtn(T("Folder Game", "Game Folder"), 290);
            btnGameDir.Click += (s, e) => { try { Process.Start("explorer.exe", _rootDir); } catch { } };
            Controls.Add(btnGameDir);

            var btnSaves = MakeSmallBtn(T("Folder Save", "Saves Folder"), 416);
            btnSaves.Click += (s, e) =>
            {
                string sd = Path.Combine(_rootDir, string.IsNullOrEmpty(_manifest.memcardDir) ? "saves" : _manifest.memcardDir);
                Directory.CreateDirectory(sd);
                try { Process.Start("explorer.exe", sd); } catch { }
            };
            Controls.Add(btnSaves);

            var btnLang = MakeSmallBtn(Lang == "en" ? "Bahasa: EN" : "Bahasa: ID", 754);
            btnLang.Width = 126;
            btnLang.Click += (s, e) =>
            {
                _settings.language = Lang == "en" ? "id" : "en";
                SaveSettings();
                Application.Restart();
            };
            Controls.Add(btnLang);
        }

        private Button MakeSmallBtn(string text, int x)
        {
            var b = new Button
            {
                Text = text,
                Location = new Point(x, 506),
                Size = new Size(116, 36),
                BackColor = Color.FromArgb(26, 33, 46),
                ForeColor = _text,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderColor = _border;
            return b;
        }

        private void AddLabelCombo(Control parent, string label, int x, int y, out ComboBox cb, string[] items, int selIdx)
        {
            parent.Controls.Add(new Label { Text = label, ForeColor = _muted, AutoSize = true, Location = new Point(x, y) });
            cb = new ComboBox
            {
                Location = new Point(x, y + 20),
                Width = 224,
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(14, 18, 26),
                ForeColor = _text,
                FlatStyle = FlatStyle.Flat
            };
            cb.Items.AddRange(items);
            cb.SelectedIndex = Math.Max(0, Math.Min(items.Length - 1, selIdx));
            parent.Controls.Add(cb);
        }

        private void AddLabelCombo(Control parent, string label, int x, int y, out ComboBox cb, string[] items, string selected)
        {
            int idx = 0;
            for (int i = 0; i < items.Length; i++)
                if (items[i].Equals(selected, StringComparison.OrdinalIgnoreCase)) { idx = i; break; }
            AddLabelCombo(parent, label, x, y, out cb, items, idx);
        }

        private CheckBox AddChk(Control parent, string text, int x, int y, bool value)
        {
            var c = new CheckBox { Text = text, Checked = value, ForeColor = _text, AutoSize = true, Location = new Point(x, y) };
            parent.Controls.Add(c);
            return c;
        }

        private void RefreshDiscStatus()
        {
            string p = _discBox.Text.Trim();
            if (string.IsNullOrEmpty(p) || !File.Exists(p))
            {
                _discLed.Text = "\u25CF " + T("Pilih disc", "Select disc");
                _discLed.ForeColor = Color.FromArgb(251, 191, 36);
                return;
            }
            if (p.EndsWith(".chd", StringComparison.OrdinalIgnoreCase))
            {
                _discLed.Text = "\u25CF " + T("CHD siap", "CHD ready");
                _discLed.ForeColor = Color.FromArgb(52, 211, 153);
                return;
            }
            string detected = Ps1DiscInspector.TryReadSerial(p);
            string expected = Ps1DiscInspector.NormalizeSerial(_manifest.serial);
            if (!string.IsNullOrEmpty(detected) && !string.IsNullOrEmpty(expected) &&
                Ps1DiscInspector.NormalizeSerial(detected) == expected)
            {
                _discLed.Text = "\u25CF Disc ready";
                _discLed.ForeColor = Color.FromArgb(52, 211, 153);
            }
            else if (!string.IsNullOrEmpty(detected))
            {
                _discLed.Text = "\u25CF " + detected;
                _discLed.ForeColor = Color.FromArgb(251, 191, 36);
            }
            else
            {
                _discLed.Text = "\u25CF File siap";
                _discLed.ForeColor = Color.FromArgb(52, 211, 153);
            }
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
            try
            {
                Process.Start(psi);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Launch Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
            Application.Run(new LauncherForm());
        }
    }
}
