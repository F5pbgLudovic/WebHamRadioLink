using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace WebHamRadioLink
{
    /// <summary>Face avant du poste (image reçue) : la souris est rejouée sur les vrais organes de HamRadioLink.</summary>
    class FaceView : Control
    {
        public Image Img; public bool Locked; public Link Lnk;
        RectangleF dst; bool down; int lastMove;
        public FaceView() { SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.Selectable, true); BackColor = Color.FromArgb(12, 15, 21); TabStop = false; }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
            Image im = Img;
            if (im == null)
            {
                using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                using (Brush b = new SolidBrush(Color.FromArgb(180, 190, 205))) e.Graphics.DrawString(Status, Font, b, ClientRectangle, sf);
                dst = RectangleF.Empty; return;
            }
            float s = Math.Min(Width / (float)im.Width, Height / (float)im.Height), w = im.Width * s, h = im.Height * s;
            dst = new RectangleF((Width - w) / 2f, (Height - h) / 2f, w, h);
            e.Graphics.InterpolationMode = InterpolationMode.HighQualityBilinear;
            e.Graphics.DrawImage(im, dst);
            if (Locked) using (Brush b = new SolidBrush(Color.FromArgb(90, 0, 0, 0))) e.Graphics.FillRectangle(b, dst);
        }
        public string Status = Tr.T("Connexion…");
        protected override void OnResize(EventArgs e) { base.OnResize(e); Invalidate(); }

        bool Norm(Point p, out float nx, out float ny)
        {
            nx = ny = 0; if (dst.Width < 1) return false;
            nx = (p.X - dst.Left) / dst.Width; ny = (p.Y - dst.Top) / dst.Height;
            bool inside = nx >= 0 && nx <= 1 && ny >= 0 && ny <= 1;
            nx = Math.Max(0f, Math.Min(1f, nx)); ny = Math.Max(0f, Math.Min(1f, ny)); return inside;
        }
        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); Focus(); }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e); if (Locked || Lnk == null || e.Button != MouseButtons.Left) return;
            float nx, ny; if (Norm(e.Location, out nx, out ny)) { down = true; Capture = true; Lnk.Touch(0, nx, ny, 0); }
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e); if (!down || Locked || Lnk == null) return;
            int now = Environment.TickCount; if (now - lastMove < 25) return; lastMove = now;
            float nx, ny; Norm(e.Location, out nx, out ny); Lnk.Touch(1, nx, ny, 0);
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e); if (Locked || Lnk == null) return;
            float nx, ny; bool inside = Norm(e.Location, out nx, out ny);
            if (e.Button == MouseButtons.Left && down) { down = false; Capture = false; Lnk.Touch(2, nx, ny, 0); }
            else if (e.Button == MouseButtons.Right && inside) Lnk.Touch(3, nx, ny, 0);
        }
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e); if (Locked || Lnk == null) return;
            float nx, ny; if (Norm(e.Location, out nx, out ny)) Lnk.Touch(4, nx, ny, e.Delta > 0 ? 120 : -120);
        }
        public void Release() { if (down) { down = false; Capture = false; } }
    }

    class MainForm : Form
    {
        readonly Link link = new Link();
        volatile bool finding, closing; DateTime offlineSince = DateTime.MinValue, lastFind = DateTime.MinValue;   // recherche automatique sur le réseau local
        readonly FaceView view = new FaceView();
        readonly ComboBox cbRadio = new ComboBox();
        readonly Button btnSound = new Button(), btnLock = new Button(), btnSet = new Button(), btnWin = new Button(), btnQual = new Button(), btnPtt = new Button();
        readonly Label lbState = new Label();
        Player player; Recorder rec;
        bool locked, hasPtt = true, sound, keyed, updating, pttKey, frameBusy;
        readonly List<string> radioKeys = new List<string>();
        ContextMenuStrip menu; bool picked;
        readonly Dictionary<string, WinForm> wins = new Dictionary<string, WinForm>(); bool winsOn, resOn, winSrv; int qual;

        public MainForm()
        {
            Text = "WebHamRadioLink " + Program.Version + " @F5PBG 2026"; BackColor = Color.FromArgb(12, 15, 21); ForeColor = Color.White; KeyPreview = true;
            ClientSize = new Size(1280, 640); MinimumSize = new Size(640, 360); StartPosition = FormStartPosition.CenterScreen;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            Panel bar = new Panel(); bar.Dock = DockStyle.Top; bar.Height = 46; bar.BackColor = Color.FromArgb(22, 27, 36); Controls.Add(bar);
            cbRadio.DropDownStyle = ComboBoxStyle.DropDownList; cbRadio.SetBounds(8, 10, 210, 26); cbRadio.TabStop = false; bar.Controls.Add(cbRadio);
            cbRadio.SelectedIndexChanged += delegate { if (!updating && cbRadio.SelectedIndex >= 0 && cbRadio.SelectedIndex < radioKeys.Count) link.SelectRadio(radioKeys[cbRadio.SelectedIndex]); };
            sound = Cfg.GetBool("sound", true);
            Style(btnSound, Tr.T("Son"), 228, 80); btnSound.Click += delegate { sound = !sound; Cfg.SetBool("sound", sound); Cfg.Save(); link.SetAudio(sound); ShowSound(); }; bar.Controls.Add(btnSound);
            Style(btnLock, Tr.T("Verrouiller"), 316, 100); btnLock.Click += delegate { SetLocked(!locked); }; bar.Controls.Add(btnLock);
            Style(btnSet, Tr.T("Réglages"), 424, 90); btnSet.Click += delegate { Settings(false); }; bar.Controls.Add(btnSet);
            Style(btnWin, Tr.T("Fenêtres"), 522, 90); btnWin.Visible = false; btnWin.Click += delegate { WinMenu(); }; bar.Controls.Add(btnWin);
            qual = Cfg.GetInt("quality", 0); Style(btnQual, "", 618, 120); btnQual.Click += delegate { qual = (qual + 1) % 3; Cfg.Set("quality", qual.ToString()); Cfg.Save(); ShowQual(); SendQual(); }; bar.Controls.Add(btnQual); ShowQual();
            lbState.SetBounds(746, 14, 210, 22); lbState.ForeColor = Color.FromArgb(255, 180, 60); lbState.Text = Tr.T("Non connecté"); bar.Controls.Add(lbState);
            Style(btnPtt, Tr.T("PTT (maintenir, ou touche Espace)"), 960, 300); btnPtt.BackColor = Color.FromArgb(150, 40, 30); btnPtt.Anchor = AnchorStyles.Top | AnchorStyles.Right; bar.Controls.Add(btnPtt);
            btnPtt.MouseDown += delegate(object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) PttOn(); };
            btnPtt.MouseUp += delegate { PttOff(); }; btnPtt.MouseCaptureChanged += delegate { if (!btnPtt.Capture) PttOff(); };
            view.Dock = DockStyle.Fill; view.Lnk = link; Controls.Add(view); view.BringToFront();
            ShowSound();

            link.State += delegate(string s, bool c) { Ui(delegate { lbState.Text = s; lbState.ForeColor = c ? Color.FromArgb(70, 224, 112) : Color.FromArgb(255, 180, 60); view.Status = s; if (!c) { view.Img = null; winsOn = false; resOn = false; PttOff(); } view.Invalidate(); }); };
            link.Frame += OnFrame;
            link.AudioIn += delegate(byte[] d) { Player p = player; if (p != null) p.Write(d); };
            link.Info += OnInfo;
            link.WinList += delegate(string t) { Ui(delegate { WinList(t); }); };
            link.WinFrame += delegate(string id, byte[] j) { Ui(delegate { WinFrame(id, j); }); };
            link.WinClosed += delegate(string id) { Ui(delegate { WinForm w; if (wins.TryGetValue(id, out w)) { wins.Remove(id); w.Tag = "srv"; w.Close(); } }); };
            link.Menu += delegate(string m) { Ui(delegate { ShowMenu(m); }); };
            link.Error += delegate(string m) { Ui(delegate { lbState.Text = m; lbState.ForeColor = Color.FromArgb(255, 120, 100); }); };
            link.Keyed += delegate(bool k) { Ui(delegate { keyed = k; btnPtt.BackColor = k ? Color.FromArgb(235, 30, 30) : Color.FromArgb(150, 40, 30); btnPtt.Text = k ? Tr.T("ÉMISSION") : Tr.T("PTT (maintenir, ou touche Espace)"); }); };
            link.TrustAsk = delegate(string fp)
            {
                bool yes = false;
                Invoke(new Action(delegate { yes = MessageBox.Show(this, Tr.F("Première connexion chiffrée à {0}.\n\nEmpreinte SHA-256 du certificat du serveur :\n{1}\n\nComparez-la à celle affichée dans HamRadioLink (Serveur > Télécommande Android). Faire confiance à ce serveur ?", Cfg.Get("host", ""), fp), Tr.T("Certificat du serveur"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes; }));
                return yes;
            };
            // pas de liaison depuis plus de 15 s (réseau « LAN », mot de passe non refusé) : recherche silencieuse de HamRadioLink sur le réseau local, au plus toutes les 2 minutes
            System.Windows.Forms.Timer finder = new System.Windows.Forms.Timer(); finder.Interval = 3000;
            finder.Tick += delegate
            {
                if (link.Connected || !link.Alive || finding || Cfg.Get("host", "").Length == 0 || Cfg.Get("net", Cfg.GetBool("tls", false) ? "wan" : "lan") != "lan") { if (link.Connected) offlineSince = DateTime.MinValue; return; }
                if (offlineSince == DateTime.MinValue) { offlineSince = DateTime.Now; return; }
                if ((DateTime.Now - offlineSince).TotalSeconds < 15 || (DateTime.Now - lastFind).TotalSeconds < 120) return;
                finding = true; lastFind = DateTime.Now; string cur = Cfg.Get("host", "") + ":" + Cfg.GetInt("port", 7820);
                Thread th = new Thread(delegate()
                {
                    List<AutoFind.Hit> hits = null; try { hits = AutoFind.Lan(delegate { return closing; }, Cfg.GetBool("tls", false)); } catch { }
                    Ui(delegate
                    {
                        finding = false; if (hits == null || link.Connected || closing) return;
                        foreach (AutoFind.Hit h in hits) if (h.Host + ":" + h.Port == cur) return;   // le serveur actuel répond : le problème est ailleurs (mot de passe, TLS…)
                        if (hits.Count == 1)
                        {
                            AutoFind.Hit h = hits[0];
                            Cfg.Set("host", h.Host); Cfg.Set("port", h.Port.ToString()); Cfg.SetBool("tls", h.Tls); Cfg.Set("net", "lan");
                            Cfg.Set("lan.host", h.Host); Cfg.Set("lan.port", h.Port.ToString()); Cfg.SetBool("lan.tls", h.Tls); Cfg.Save();
                            Connect(); lbState.Text = Tr.F("HamRadioLink trouvé : {0}:{1}", h.Host, h.Port); lbState.ForeColor = Color.FromArgb(70, 224, 112);
                        }
                        else if (hits.Count > 1) { lbState.Text = Tr.T("Plusieurs HamRadioLink trouvés : Réglages > Rechercher"); lbState.ForeColor = Color.FromArgb(255, 180, 60); }
                    });
                });
                th.IsBackground = true; th.Start();
            };
            finder.Start();
            System.Windows.Forms.Timer diag = new System.Windows.Forms.Timer(); diag.Interval = 1000;
            diag.Tick += delegate
            {
                Player p = player; if (p == null) return;
                string t = p.OpenErr != 0 ? Tr.F("SORTIE AUDIO NON OUVERTE (erreur {0})", p.OpenErr) : Tr.F("reçu {0} paquets, niveau {1} %, jetés {2}, erreurs {3}", p.Packets, p.Peak * 100 / 32767, p.Dropped, p.WriteErr);
                p.Peak = 0; Text = "WebHamRadioLink " + Program.Version + " @F5PBG 2026 — " + Tr.T("son") + " : " + (sound ? t : Tr.T("coupé"));
            };
            diag.Start();
            Shown += delegate { Start(); };
            FormClosing += delegate { closing = true; PttOff(); link.Stop(); try { if (player != null) player.Dispose(); } catch { } };
            Deactivate += delegate { PttOff(); };
        }

        void Style(Button b, string t, int x, int w)
        {
            b.Text = t; b.SetBounds(x, 8, w, 30); b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderColor = Color.FromArgb(56, 68, 86); b.BackColor = Color.FromArgb(40, 50, 66); b.ForeColor = Color.White; b.TabStop = false;
        }
        void Ui(Action a) { try { if (IsHandleCreated) BeginInvoke(a); } catch { } }
        static readonly string[] QualNames = { Tr.T("Vidéo : auto"), Tr.T("Vidéo : pleine"), Tr.T("Vidéo : réduite") };
        void ShowQual() { btnQual.Text = QualNames[qual]; }
        void SendQual() { if (!resOn) return; if (qual == 0) link.SetQuality(0, 0); else if (qual == 1) link.SetQuality(0, 85); else link.SetQuality(800, 50); }
        void WinMenu()
        {
            ContextMenuStrip cm = new ContextMenuStrip();
            cm.Items.Add(Tr.T("Ampli"), null, delegate { link.WinOpen("ampli", true); });
            cm.Items.Add(Tr.T("Moniteur CAT"), null, delegate { link.WinOpen("cat", true); });
            cm.Items.Add(Tr.T("Journal (log)"), null, delegate { link.WinOpen("journal", true); });
            cm.Show(btnWin, new Point(0, btnWin.Height));
        }
        void ShowSound() { btnSound.Text = sound ? Tr.T("Son actif") : Tr.T("Son coupé"); btnSound.BackColor = sound ? Color.FromArgb(30, 110, 60) : Color.FromArgb(40, 50, 66); }

        void Start()
        {
            player = new Player();
            if (Cfg.Get("host", "").Length == 0 || Cfg.Password.Length == 0) { Settings(true); return; }
            Connect(); AutoUpdate();
        }

        void Connect()
        {
            link.AudioOn = sound; link.Start(Cfg.Get("host", ""), Cfg.GetInt("port", 7820), Cfg.Get("user", ""), Cfg.Password, Cfg.GetBool("tls", false));
        }

        void Settings(bool first)
        {
            using (SettingsForm f = new SettingsForm(first))
                if (f.ShowDialog(this) == DialogResult.OK) Connect();
        }

        // ---------------------------------------------------------------- image, infos, menus
        void OnFrame(byte[] jpg)
        {
            if (frameBusy) return; frameBusy = true;
            try
            {
                Bitmap bmp; using (MemoryStream ms = new MemoryStream(jpg)) using (Bitmap tmp = new Bitmap(ms)) bmp = new Bitmap(tmp);
                Ui(delegate { Image old = view.Img; view.Img = bmp; view.Invalidate(); frameBusy = false; if (old != null) old.Dispose(); });
            }
            catch { frameBusy = false; }
        }

        void OnInfo(Dictionary<string, string> m)
        {
            Ui(delegate
            {
                updating = true;
                string key = m.ContainsKey("key") ? m["key"] : "";
                cbRadio.Items.Clear(); radioKeys.Clear(); int sel = -1;
                string r = m.ContainsKey("radios") ? m["radios"] : "";
                if (r.Length > 0) foreach (string it in r.Split('|')) { int i = it.IndexOf(':'); if (i > 0) { if (it.Substring(0, i) == key) sel = radioKeys.Count; radioKeys.Add(it.Substring(0, i)); cbRadio.Items.Add(it.Substring(i + 1)); } }
                if (sel >= 0) cbRadio.SelectedIndex = sel;
                updating = false;
                if (m.ContainsKey("wins") && m["wins"] == "1" && !winsOn) { winsOn = true; link.SetWins(true); }
                winSrv = m.ContainsKey("wins") && m["wins"] == "1"; btnWin.Visible = winSrv;
                if (m.ContainsKey("res") && m["res"] == "1" && !resOn) { resOn = true; SendQual(); }
                hasPtt = m.ContainsKey("ptt") && m["ptt"] == "1"; btnPtt.Enabled = hasPtt && !locked;
                Text = "WebHamRadioLink " + Program.Version + " @F5PBG 2026" + (m.ContainsKey("name") && m["name"].Length > 0 ? " — " + m["name"] : "");
            });
        }

        // ---------------------------------------------------------------- fenêtres annexes (ampli, journal, etc.), si le serveur les gère
        string Title(string id) { string t; return titles.TryGetValue(id, out t) ? t : id; }
        readonly Dictionary<string, string> titles = new Dictionary<string, string>();
        void WinList(string text)
        {
            foreach (string l in text.Split('\n')) { int i = l.IndexOf('\t'); if (l.Length > 0) { if (i > 0) titles[l.Substring(0, i)] = l.Substring(i + 1); else titles[l] = l; } }
        }
        void WinFrame(string id, byte[] jpg)
        {
            WinForm w;
            if (!wins.TryGetValue(id, out w))
            {
                w = new WinForm(id, Title(id), link); w.Owner = this; w.IsLocked = delegate { return locked; };
                w.FormClosed += delegate { if (wins.ContainsKey(id) && wins[id] == w) wins.Remove(id); };
                wins[id] = w; w.Location = new Point(Left + 40 + 30 * wins.Count, Top + 80 + 30 * wins.Count); w.Show(this);
            }
            else if (titles.ContainsKey(id) && !w.Text.StartsWith(Title(id))) w.Text = Title(id) + " — HamRadioLink";
            w.SetFrame(jpg);
        }

        void ShowMenu(string text)
        {
            if (menu != null) { try { menu.Close(); } catch { } }
            ContextMenuStrip cm = new ContextMenuStrip(); picked = false; menu = cm; string[] lines = text.Split('\n'); int idx = 0;
            for (int n = 0; n < lines.Length; n++)
            {
                string l = lines[n]; if (l.Length < 2) continue; int id = idx++;
                ToolStripMenuItem mi = new ToolStripMenuItem(l.Substring(2)); mi.Checked = l[0] == '1'; mi.Enabled = l[1] == '1';
                mi.Click += delegate { picked = true; link.Pick(id); };
                cm.Items.Add(mi);
            }
            cm.Closed += delegate { BeginInvoke(new Action(delegate { if (!picked) { picked = true; link.Pick(-1); } })); };
            cm.Show(Cursor.Position);
        }

        // ---------------------------------------------------------------- verrou, PTT
        void SetLocked(bool l)
        {
            locked = l; view.Locked = l; if (l) PttOff();
            btnLock.Text = l ? Tr.T("VERROUILLÉ") : Tr.T("Verrouiller"); btnLock.BackColor = l ? Color.FromArgb(200, 120, 0) : Color.FromArgb(40, 50, 66);
            btnPtt.Enabled = hasPtt && !l; btnSound.Enabled = btnSet.Enabled = cbRadio.Enabled = !l; view.Invalidate();
        }

        void PttOn()
        {
            if (locked || !hasPtt || !link.Connected || rec != null) return;
            Recorder r = new Recorder();
            if (!r.Start()) { lbState.Text = Tr.T("Émission impossible") + " : " + r.Problem; lbState.ForeColor = Color.FromArgb(255, 120, 100); return; }
            r.Gain = Math.Max(10, Math.Min(200, Cfg.GetInt("micgain", 100))) / 100f;
            r.Data += delegate(byte[] d) { link.Mic(d); };
            rec = r; link.Ptt(true);
        }

        void PttOff()
        {
            link.Ptt(false);
            Recorder r = rec; rec = null;
            if (r != null)
            {
                int pk = r.Peak, cl = r.Clips;
                try { r.Dispose(); } catch { }
                if (pk > 0)
                {
                    double db = 20 * Math.Log10(pk / 32768.0);
                    lbState.Text = Tr.F("Micro : crête {0} dB avant gain", db.ToString("0")) + (cl > 0 ? " — " + Tr.T("saturé à l'entrée : baissez le volume du micro dans Windows") : "");
                    lbState.ForeColor = cl > 0 ? Color.FromArgb(255, 120, 100) : Color.FromArgb(170, 190, 210);
                }
            }
            view.Release();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space && !e.Control && !e.Alt) { e.Handled = e.SuppressKeyPress = true; if (!pttKey) { pttKey = true; PttOn(); } return; }
            base.OnKeyDown(e);
        }
        protected override void OnKeyUp(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space) { e.Handled = true; if (pttKey) { pttKey = false; PttOff(); } return; }
            base.OnKeyUp(e);
        }

        // ---------------------------------------------------------------- mise à jour automatique
        void AutoUpdate()
        {
            if (!Cfg.GetBool("autoupd", false)) return;
            long last; if (long.TryParse(Cfg.Get("lastchk", "0"), out last) && (DateTime.UtcNow - new DateTime(last, DateTimeKind.Utc)).TotalHours < 6) return;
            Thread t = new Thread(delegate()
            {
                string[] err = { "" }; Updater.Info i = Updater.Check(err); if (i == null) return;
                Cfg.Set("lastchk", DateTime.UtcNow.Ticks.ToString()); Cfg.Save();
                if (!Updater.Newer(i.Version, Program.Version)) return;
                Ui(delegate
                {
                    if (MessageBox.Show(this, Tr.F("La version {0} de WebHamRadioLink est disponible.\nLa télécharger et redémarrer maintenant ?", i.Version), Tr.T("Mise à jour"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                    Thread d = new Thread(delegate()
                    {
                        try { string f = Updater.Download(i, null); Ui(delegate { PttOff(); Updater.Apply(f); }); }
                        catch (Exception ex) { Ui(delegate { lbState.Text = Tr.T("Mise à jour") + " : " + ex.Message; }); }
                    });
                    d.IsBackground = true; d.Start();
                });
            });
            t.IsBackground = true; t.Start();
        }
    }
}
