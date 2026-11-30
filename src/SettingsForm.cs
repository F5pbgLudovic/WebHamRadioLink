using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace WebHamRadioLink
{
    /// <summary>Réglages à deux onglets : « Connexion » (adresse, port, identifiant, mot de passe, TLS) et « Mise à jour ».</summary>
    class SettingsForm : Form
    {
        TextBox tbHost, tbPort, tbUser, tbPw; CheckBox chTls, chAuto;
        Label lbStatus; ProgressBar pb; Button btnSearch, btnInstall;
        Updater.Info found;

        public SettingsForm(bool firstTime)
        {
            Text = "Réglages — WebHamRadioLink"; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(520, 360); ShowInTaskbar = false;
            TabControl tabs = new TabControl(); tabs.SetBounds(8, 8, 504, 304); Controls.Add(tabs);
            TabPage t1 = new TabPage("Connexion"), t2 = new TabPage("Mise à jour"); tabs.TabPages.Add(t1); tabs.TabPages.Add(t2);

            // ---- onglet Connexion
            AddLabel(t1, "Adresse de HamRadioLink (PC ou nom Internet)", 14, 14); tbHost = AddBox(t1, 14, 34, 300, Cfg.Get("host", ""));
            AddLabel(t1, "Port", 330, 14); tbPort = AddBox(t1, 330, 34, 80, Cfg.GetInt("port", 7820).ToString());
            AddLabel(t1, "Identifiant (facultatif)", 14, 70); tbUser = AddBox(t1, 14, 90, 200, Cfg.Get("user", ""));
            AddLabel(t1, "Mot de passe", 240, 70); tbPw = AddBox(t1, 240, 90, 170, Cfg.Password); tbPw.UseSystemPasswordChar = true;
            chTls = new CheckBox(); chTls.Text = "Liaison chiffrée (TLS) — obligatoire par Internet ; port TLS de HamRadioLink (7822 par défaut)"; chTls.SetBounds(14, 130, 470, 40); chTls.Checked = Cfg.GetBool("tls", false); t1.Controls.Add(chTls);
            Button forget = new Button(); forget.Text = "Oublier le certificat mémorisé"; forget.SetBounds(14, 176, 220, 28);
            forget.Click += delegate
            {
                string key = "fp." + tbHost.Text.Trim() + ":" + tbPort.Text.Trim(); Cfg.Set(key, ""); Cfg.Save();
                MessageBox.Show(this, "Le certificat de ce serveur sera de nouveau demandé à la prochaine connexion chiffrée.", "Certificat");
            };
            t1.Controls.Add(forget);
            Label note = new Label(); note.Text = "Dans HamRadioLink (1.36 ou plus) : bouton Serveur > Télécommande Android. Port en clair (réseau local) ou port TLS (Internet) ; même identifiant et même mot de passe. Pour Internet, ouvrez le port TLS sur votre box vers le PC.\r\n\r\nWebHamRadioLink " + Program.Version + " @F5PBG 2026";
            note.SetBounds(14, 212, 470, 84); note.ForeColor = SystemColors.GrayText; t1.Controls.Add(note);

            // ---- onglet Mise à jour
            AddLabel(t2, "Version installée : " + Program.Version, 14, 14).Font = new Font(Font.FontFamily, 11f);
            chAuto = new CheckBox(); chAuto.Text = "Mise à jour automatique (au démarrage, au plus toutes les 6 h)"; chAuto.SetBounds(14, 48, 470, 24); chAuto.Checked = Cfg.GetBool("autoupd", false); t2.Controls.Add(chAuto);
            btnSearch = new Button(); btnSearch.Text = "Rechercher une mise à jour"; btnSearch.SetBounds(14, 90, 220, 32); t2.Controls.Add(btnSearch);
            btnInstall = new Button(); btnInstall.Text = "Télécharger et installer"; btnInstall.SetBounds(250, 90, 220, 32); btnInstall.Visible = false; t2.Controls.Add(btnInstall);
            lbStatus = new Label(); lbStatus.SetBounds(14, 136, 470, 40); t2.Controls.Add(lbStatus);
            pb = new ProgressBar(); pb.SetBounds(14, 184, 470, 18); pb.Visible = false; t2.Controls.Add(pb);
            btnSearch.Click += delegate { Search(); };
            btnInstall.Click += delegate { Install(); };

            Button ok = new Button(); ok.Text = "Enregistrer"; ok.SetBounds(330, 320, 90, 30); ok.Click += delegate { Save(); }; Controls.Add(ok);
            Button ca = new Button(); ca.Text = "Fermer"; ca.SetBounds(426, 320, 86, 30); ca.DialogResult = DialogResult.Cancel; Controls.Add(ca);
            AcceptButton = ok; CancelButton = ca;
        }

        static Label AddLabel(Control p, string t, int x, int y) { Label l = new Label(); l.Text = t; l.AutoSize = true; l.Location = new Point(x, y); p.Controls.Add(l); return l; }
        static TextBox AddBox(Control p, int x, int y, int w, string v) { TextBox b = new TextBox(); b.SetBounds(x, y, w, 24); b.Text = v; p.Controls.Add(b); return b; }

        void Save()
        {
            int port; if (!int.TryParse(tbPort.Text.Trim(), out port) || port < 1 || port > 65535) { MessageBox.Show(this, "Port invalide.", "Réglages"); return; }
            if (tbHost.Text.Trim().Length == 0 || tbPw.Text.Length == 0) { MessageBox.Show(this, "Adresse et mot de passe sont nécessaires.", "Réglages"); return; }
            Cfg.Set("host", tbHost.Text.Trim()); Cfg.Set("port", port.ToString()); Cfg.Set("user", tbUser.Text.Trim()); Cfg.Password = tbPw.Text; Cfg.SetBool("tls", chTls.Checked); Cfg.SetBool("autoupd", chAuto.Checked);
            Cfg.Save(); DialogResult = DialogResult.OK; Close();
        }

        void Search()
        {
            Cfg.SetBool("autoupd", chAuto.Checked); Cfg.Save();
            lbStatus.Text = "Recherche en cours…"; btnInstall.Visible = false; btnSearch.Enabled = false;
            Thread t = new Thread(delegate()
            {
                string[] err = { "" }; Updater.Info i = Updater.Check(err);
                try
                {
                    BeginInvoke(new Action(delegate
                    {
                        btnSearch.Enabled = true;
                        if (i == null) { lbStatus.Text = "Recherche impossible : " + err[0]; return; }
                        Cfg.Set("lastchk", DateTime.UtcNow.Ticks.ToString()); Cfg.Save();
                        if (Updater.Newer(i.Version, Program.Version)) { found = i; lbStatus.Text = "Nouvelle version " + i.Version + " disponible (" + (i.Size / 1024) + " Ko)"; btnInstall.Visible = true; }
                        else lbStatus.Text = "Vous avez la dernière version (" + Program.Version + ").";
                    }));
                }
                catch { }
            });
            t.IsBackground = true; t.Start();
        }

        void Install()
        {
            if (found == null) return;
            btnInstall.Enabled = btnSearch.Enabled = false; pb.Visible = true; lbStatus.Text = "Téléchargement…";
            Updater.Info info = found;
            Thread t = new Thread(delegate()
            {
                try
                {
                    string f = Updater.Download(info, delegate(long done, long total) { try { BeginInvoke(new Action(delegate { if (total > 0) pb.Value = (int)Math.Min(100, done * 100 / total); lbStatus.Text = "Téléchargement : " + (done / 1024) + " Ko"; })); } catch { } });
                    BeginInvoke(new Action(delegate { lbStatus.Text = "Installation et redémarrage…"; Updater.Apply(f); }));
                }
                catch (Exception ex) { try { BeginInvoke(new Action(delegate { lbStatus.Text = "Échec : " + ex.Message; btnInstall.Enabled = btnSearch.Enabled = true; pb.Visible = false; })); } catch { } }
            });
            t.IsBackground = true; t.Start();
        }
    }
}
