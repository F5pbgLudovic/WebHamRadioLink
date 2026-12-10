using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace WebHamRadioLink
{
    /// <summary>Réglages à deux onglets : « Connexion » (adresse, port, identifiant, mot de passe, TLS) et « Mise à jour ».</summary>
    class SettingsForm : Form
    {
        TextBox tbHost, tbPort, tbUser, tbPw; CheckBox chTls, chAuto; ComboBox cbLang; NumericUpDown nuMic;
        Label lbStatus; ProgressBar pb; Button btnSearch, btnInstall;
        Updater.Info found;

        public SettingsForm(bool firstTime)
        {
            Text = Tr.T("Réglages") + " — WebHamRadioLink"; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(520, 440); ShowInTaskbar = false;
            TabControl tabs = new TabControl(); tabs.SetBounds(8, 8, 504, 384); Controls.Add(tabs);
            TabPage t1 = new TabPage(Tr.T("Connexion")), t2 = new TabPage(Tr.T("Mise à jour")); tabs.TabPages.Add(t1); tabs.TabPages.Add(t2);

            // ---- onglet Connexion
            AddLabel(t1, Tr.T("Adresse de HamRadioLink (PC ou nom Internet)"), 14, 14); tbHost = AddBox(t1, 14, 34, 300, Cfg.Get("host", ""));
            AddLabel(t1, Tr.T("Port"), 330, 14); tbPort = AddBox(t1, 330, 34, 80, Cfg.GetInt("port", 7820).ToString());
            AddLabel(t1, Tr.T("Identifiant (facultatif)"), 14, 70); tbUser = AddBox(t1, 14, 90, 200, Cfg.Get("user", ""));
            AddLabel(t1, Tr.T("Mot de passe"), 240, 70); tbPw = AddBox(t1, 240, 90, 170, Cfg.Password); tbPw.UseSystemPasswordChar = true;
            chTls = new CheckBox(); chTls.Text = Tr.T("Liaison chiffrée (TLS) — obligatoire par Internet ; port TLS de HamRadioLink (7822 par défaut)"); chTls.SetBounds(14, 130, 470, 40); chTls.Checked = Cfg.GetBool("tls", false); t1.Controls.Add(chTls);
            Button forget = new Button(); forget.Text = Tr.T("Oublier le certificat mémorisé"); forget.SetBounds(14, 176, 220, 28);
            forget.Click += delegate
            {
                string key = "fp." + tbHost.Text.Trim() + ":" + tbPort.Text.Trim(); Cfg.Set(key, ""); Cfg.Save();
                MessageBox.Show(this, Tr.T("Le certificat de ce serveur sera de nouveau demandé à la prochaine connexion chiffrée."), Tr.T("Certificat"));
            };
            t1.Controls.Add(forget);
            AddLabel(t1, "Langue / Language", 250, 182); cbLang = new ComboBox(); cbLang.DropDownStyle = ComboBoxStyle.DropDownList; cbLang.SetBounds(372, 178, 120, 24); cbLang.MaxDropDownItems = 16;
            foreach (string n in Tr.Names) cbLang.Items.Add(n); cbLang.SelectedIndex = Math.Max(0, Array.IndexOf(Tr.Codes, Tr.Code)); t1.Controls.Add(cbLang);
            AddLabel(t1, Tr.T("Gain micro (%) — 100 = inchangé"), 14, 216); nuMic = new NumericUpDown(); nuMic.SetBounds(250, 212, 70, 24); nuMic.Minimum = 10; nuMic.Maximum = 200;
            nuMic.Value = Math.Max(10, Math.Min(200, Cfg.GetInt("micgain", 100))); t1.Controls.Add(nuMic);
            Label note = new Label(); note.Text = Tr.T("Dans HamRadioLink (1.36 ou plus) : bouton Serveur > Télécommande Android. Port en clair (réseau local) ou port TLS (Internet) ; même identifiant et même mot de passe. Pour Internet, ouvrez le port TLS sur votre box vers le PC.") + "\r\n\r\nWebHamRadioLink " + Program.Version + " @F5PBG 2026";
            note.SetBounds(14, 240, 470, 66); note.ForeColor = SystemColors.GrayText; t1.Controls.Add(note);
            foreach (Control c in t1.Controls) c.Top += 40;
            // bouton réseau : LAN (local) ou WAN (Internet) ; adresse, port et TLS de chaque réseau restent en mémoire
            MigrateNet(); net = Cfg.Get("net", "lan");
            btnNet = new Button(); btnNet.SetBounds(8, 10, 164, 30); btnNet.Click += delegate { StoreNet(); net = net == "wan" ? "lan" : "wan"; LoadNet(); }; t1.Controls.Add(btnNet);
            LoadNet();
            Button btnTest = new Button(); btnTest.Text = Tr.T("Tester la connexion"); btnTest.SetBounds(176, 10, 150, 30);
            btnTest.Click += delegate
            {
                int p; if (!int.TryParse(tbPort.Text.Trim(), out p) || p < 1 || p > 65535) { MessageBox.Show(this, Tr.T("Port invalide."), Tr.T("Réglages")); return; }
                using (DiagForm f = new DiagForm(tbHost.Text.Trim(), p, chTls.Checked, tbUser.Text.Trim(), tbPw.Text)) f.ShowDialog(this);
            };
            t1.Controls.Add(btnTest);
            Button btnScan = new Button(); btnScan.Text = Tr.T("Rechercher HamRadioLink"); btnScan.SetBounds(330, 10, 160, 30);
            btnScan.Click += delegate
            {
                using (ScanForm f = new ScanForm(tbHost.Text.Trim()))
                    if (f.ShowDialog(this) == DialogResult.OK) { tbHost.Text = f.ResultHost; tbPort.Text = f.ResultPort.ToString(); chTls.Checked = f.ResultTls; }
            };
            t1.Controls.Add(btnScan);

            // ---- onglet Mise à jour
            AddLabel(t2, Tr.T("Version installée") + " : " + Program.Version, 14, 14).Font = new Font(Font.FontFamily, 11f);
            chAuto = new CheckBox(); chAuto.Text = Tr.T("Mise à jour automatique (au démarrage, au plus toutes les 6 h)"); chAuto.SetBounds(14, 48, 470, 24); chAuto.Checked = Cfg.GetBool("autoupd", false); t2.Controls.Add(chAuto);
            btnSearch = new Button(); btnSearch.Text = Tr.T("Rechercher une mise à jour"); btnSearch.SetBounds(14, 90, 220, 32); t2.Controls.Add(btnSearch);
            btnInstall = new Button(); btnInstall.Text = Tr.T("Télécharger et installer"); btnInstall.SetBounds(250, 90, 220, 32); btnInstall.Visible = false; t2.Controls.Add(btnInstall);
            lbStatus = new Label(); lbStatus.SetBounds(14, 136, 470, 40); t2.Controls.Add(lbStatus);
            pb = new ProgressBar(); pb.SetBounds(14, 184, 470, 18); pb.Visible = false; t2.Controls.Add(pb);
            btnSearch.Click += delegate { Search(); };
            btnInstall.Click += delegate { Install(); };

            Button ok = new Button(); ok.Text = Tr.T("Enregistrer"); ok.SetBounds(330, 400, 90, 30); ok.Click += delegate { Save(); }; Controls.Add(ok);
            Button ca = new Button(); ca.Text = Tr.T("Fermer"); ca.SetBounds(426, 400, 86, 30); ca.DialogResult = DialogResult.Cancel; Controls.Add(ca);
            AcceptButton = ok; CancelButton = ca;
        }

        string net = "lan"; Button btnNet;
        // anciens réglages (host / port / tls) : rangés dans le réseau qui leur correspond (TLS = WAN)
        static void MigrateNet()
        {
            if (Cfg.Get("net", "").Length > 0) return;
            string n = Cfg.GetBool("tls", false) ? "wan" : "lan";
            Cfg.Set("net", n); Cfg.Set(n + ".host", Cfg.Get("host", "")); Cfg.Set(n + ".port", Cfg.GetInt("port", n == "wan" ? 7822 : 7820).ToString()); Cfg.SetBool(n + ".tls", n == "wan");
            Cfg.Save();
        }
        void StoreNet() { int p; if (!int.TryParse(tbPort.Text.Trim(), out p)) p = net == "wan" ? 7822 : 7820; Cfg.Set(net + ".host", tbHost.Text.Trim()); Cfg.Set(net + ".port", p.ToString()); Cfg.SetBool(net + ".tls", chTls.Checked); }
        void LoadNet()
        {
            bool w = net == "wan";
            tbHost.Text = Cfg.Get(net + ".host", ""); tbPort.Text = Cfg.GetInt(net + ".port", w ? 7822 : 7820).ToString(); chTls.Checked = Cfg.GetBool(net + ".tls", w);
            btnNet.Text = w ? Tr.T("Réseau WAN (internet)") : Tr.T("Réseau LAN (local)"); btnNet.BackColor = w ? Color.FromArgb(255, 220, 170) : Color.FromArgb(190, 230, 190);
        }

        static Label AddLabel(Control p, string t, int x, int y) { Label l = new Label(); l.Text = t; l.AutoSize = true; l.Location = new Point(x, y); p.Controls.Add(l); return l; }
        static TextBox AddBox(Control p, int x, int y, int w, string v) { TextBox b = new TextBox(); b.SetBounds(x, y, w, 24); b.Text = v; p.Controls.Add(b); return b; }

        void Save()
        {
            int port; if (!int.TryParse(tbPort.Text.Trim(), out port) || port < 1 || port > 65535) { MessageBox.Show(this, Tr.T("Port invalide."), Tr.T("Réglages")); return; }
            if (tbHost.Text.Trim().Length == 0 || tbPw.Text.Length == 0) { MessageBox.Show(this, Tr.T("Adresse et mot de passe sont nécessaires."), Tr.T("Réglages")); return; }
            StoreNet(); Cfg.Set("net", net);
            Cfg.Set("host", tbHost.Text.Trim()); Cfg.Set("port", port.ToString()); Cfg.Set("user", tbUser.Text.Trim()); Cfg.Password = tbPw.Text; Cfg.SetBool("tls", chTls.Checked); Cfg.SetBool("autoupd", chAuto.Checked); Cfg.Set("micgain", ((int)nuMic.Value).ToString());
            Cfg.Save();
            string nl = Tr.Codes[Math.Max(0, cbLang.SelectedIndex)];
            if (nl != Tr.Code) { Tr.Code = nl; MessageBox.Show(this, Tr.T("La langue sera appliquée au prochain démarrage de WebHamRadioLink."), "WebHamRadioLink"); }
            DialogResult = DialogResult.OK; Close();
        }

        void Search()
        {
            Cfg.SetBool("autoupd", chAuto.Checked); Cfg.Save();
            lbStatus.Text = Tr.T("Recherche en cours…"); btnInstall.Visible = false; btnSearch.Enabled = false;
            Thread t = new Thread(delegate()
            {
                string[] err = { "" }; Updater.Info i = Updater.Check(err);
                try
                {
                    BeginInvoke(new Action(delegate
                    {
                        btnSearch.Enabled = true;
                        if (i == null) { lbStatus.Text = Tr.T("Recherche impossible") + " : " + err[0]; return; }
                        Cfg.Set("lastchk", DateTime.UtcNow.Ticks.ToString()); Cfg.Save();
                        if (Updater.Newer(i.Version, Program.Version)) { found = i; lbStatus.Text = Tr.F("Nouvelle version {0} disponible ({1} Ko)", i.Version, i.Size / 1024); btnInstall.Visible = true; }
                        else lbStatus.Text = Tr.F("Vous avez la dernière version ({0}).", Program.Version);
                    }));
                }
                catch { }
            });
            t.IsBackground = true; t.Start();
        }

        void Install()
        {
            if (found == null) return;
            btnInstall.Enabled = btnSearch.Enabled = false; pb.Visible = true; lbStatus.Text = Tr.T("Téléchargement…");
            Updater.Info info = found;
            Thread t = new Thread(delegate()
            {
                try
                {
                    string f = Updater.Download(info, delegate(long done, long total) { try { BeginInvoke(new Action(delegate { if (total > 0) pb.Value = (int)Math.Min(100, done * 100 / total); lbStatus.Text = Tr.F("Téléchargement : {0} Ko", done / 1024); })); } catch { } });
                    BeginInvoke(new Action(delegate { lbStatus.Text = Tr.T("Installation et redémarrage…"); Updater.Apply(f); }));
                }
                catch (Exception ex) { try { BeginInvoke(new Action(delegate { lbStatus.Text = Tr.T("Échec") + " : " + ex.Message; btnInstall.Enabled = btnSearch.Enabled = true; pb.Visible = false; })); } catch { } }
            });
            t.IsBackground = true; t.Start();
        }
    }
}
