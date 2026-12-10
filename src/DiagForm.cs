using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace WebHamRadioLink
{
    /// <summary>Test de connexion pas à pas : adresse, port, TLS, serveur HamRadioLink, identifiant / mot de passe. Teste ce qui est saisi dans les Réglages (sans l'enregistrer).</summary>
    class DiagForm : Form
    {
        readonly string host, user, pw; readonly int port; readonly bool tls;
        readonly TextBox box = new TextBox(); readonly Button again = new Button();
        volatile bool busy;

        public DiagForm(string host, int port, bool tls, string user, string pw)
        {
            this.host = host; this.port = port; this.tls = tls; this.user = user; this.pw = pw;
            Text = Tr.T("Test de connexion") + " — " + host + ":" + port; StartPosition = FormStartPosition.CenterParent; ClientSize = new Size(640, 400); ShowInTaskbar = false;
            box.Multiline = true; box.ReadOnly = true; box.ScrollBars = ScrollBars.Vertical; box.SetBounds(8, 8, 624, 346); box.Font = new Font("Segoe UI", 10f); box.BackColor = Color.White; Controls.Add(box);
            again.Text = Tr.T("Relancer le test"); again.SetBounds(8, 362, 180, 30); again.Click += delegate { Start(); }; Controls.Add(again);
            Button cl = new Button(); cl.Text = Tr.T("Fermer"); cl.SetBounds(544, 362, 88, 30); cl.DialogResult = DialogResult.Cancel; Controls.Add(cl); CancelButton = cl;
            Shown += delegate { Start(); };
        }

        void Line(string s) { try { BeginInvoke(new Action(delegate { box.AppendText(s + "\r\n"); })); } catch { } }
        void Ok(string s) { Line("✔  " + s); }
        void Ko(string s) { Line("✘  " + s); }
        void Info(string s) { Line("•  " + s); }

        void Start()
        {
            if (busy) return; busy = true; again.Enabled = false; box.Text = Tr.T("Test en cours…") + "\r\n";
            Thread t = new Thread(delegate() { try { Run(); } catch (Exception ex) { Ko(ex.Message); } finally { busy = false; try { BeginInvoke(new Action(delegate { again.Enabled = true; })); } catch { } } });
            t.IsBackground = true; t.Start();
        }

        static bool Private(IPAddress a)
        {
            byte[] b = a.GetAddressBytes(); if (b.Length != 4) return a.IsIPv6LinkLocal || a.IsIPv6SiteLocal || IPAddress.IsLoopback(a);
            return b[0] == 10 || b[0] == 127 || (b[0] == 172 && b[1] >= 16 && b[1] <= 31) || (b[0] == 192 && b[1] == 168) || (b[0] == 169 && b[1] == 254);
        }

        static byte[] Msg(char type, byte[] d)
        {
            byte[] m = new byte[5 + d.Length]; m[0] = (byte)type; m[1] = (byte)(d.Length >> 24); m[2] = (byte)(d.Length >> 16); m[3] = (byte)(d.Length >> 8); m[4] = (byte)d.Length; Buffer.BlockCopy(d, 0, m, 5, d.Length); return m;
        }

        static void ReadExact(Stream s, byte[] b, int n) { int o = 0; while (o < n) { int k = s.Read(b, o, n - o); if (k <= 0) throw new IOException(Tr.T("liaison fermée")); o += k; } }

        void Run()
        {
            // 1. ce PC
            List<string> mine = new List<string>();
            try
            {
                foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up || ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    foreach (UnicastIPAddressInformation ua in ni.GetIPProperties().UnicastAddresses) if (ua.Address.AddressFamily == AddressFamily.InterNetwork) mine.Add(ua.Address.ToString());
                }
            }
            catch { }
            Info(Tr.F("Ce PC : {0}", mine.Count > 0 ? string.Join(", ", mine.ToArray()) : "?"));
            if (host.Length == 0) { Ko(Tr.T("Aucune adresse saisie.")); return; }

            // 2. adresse
            IPAddress[] ips;
            try { ips = Dns.GetHostAddresses(host); }
            catch (Exception ex) { Ko(Tr.F("Adresse introuvable : {0}", host) + " (" + ex.Message + ")"); return; }
            if (ips.Length == 0) { Ko(Tr.F("Adresse introuvable : {0}", host)); return; }
            IPAddress ip = ips[0]; foreach (IPAddress a in ips) if (a.AddressFamily == AddressFamily.InterNetwork) { ip = a; break; }
            Ok(Tr.F("Adresse {0} → {1}", host, ip.ToString()));
            Info(Private(ip) ? Tr.T("Adresse de réseau local (privée) : elle ne marche pas depuis Internet.") : Tr.T("Adresse publique (Internet) : la box doit rediriger le port vers le PC du poste."));

            // 3. port
            TcpClient tc = new TcpClient(ip.AddressFamily);
            try
            {
                Stopwatch sw = Stopwatch.StartNew();
                IAsyncResult ar = tc.BeginConnect(ip, port, null, null);
                if (!ar.AsyncWaitHandle.WaitOne(6000)) { Ko(Tr.F("Port {0} : délai dépassé. Le port n'est pas ouvert sur la box ou le pare-feu, ou l'adresse est fausse.", port)); return; }
                try { tc.EndConnect(ar); }
                catch (SocketException se)
                {
                    if (se.SocketErrorCode == SocketError.ConnectionRefused) Ko(Tr.F("Port {0} : refusé. Rien n'écoute sur ce port (HamRadioLink fermé, télécommande désactivée ou mauvais port).", port));
                    else Ko(Tr.F("Port {0} : injoignable", port) + " (" + se.Message + ")");
                    return;
                }
                Ok(Tr.F("Port {0} joignable ({1} ms)", port, sw.ElapsedMilliseconds));
                tc.NoDelay = true; Stream s = tc.GetStream();

                // 4. TLS
                if (tls)
                {
                    try
                    {
                        SslStream ss = new SslStream(s, false, delegate { return true; });
                        ss.AuthenticateAsClient(host, null, SslProtocols.Tls12, false); s = ss;
                        string fp; using (SHA256 sh = SHA256.Create()) fp = BitConverter.ToString(sh.ComputeHash(ss.RemoteCertificate.GetRawCertData())).Replace("-", "");
                        Ok(Tr.T("Liaison chiffrée (TLS) établie.") + " SHA-256 : " + fp);
                        string known = Cfg.Get("fp." + host + ":" + port, "");
                        if (known.Length == 0) Info(Tr.T("Certificat pas encore mémorisé (il sera demandé à la première connexion)."));
                        else if (known == fp) Ok(Tr.T("Certificat identique à celui mémorisé."));
                        else Ko(Tr.T("Certificat DIFFÉRENT de celui mémorisé : si c'est normal, utilisez « Oublier le certificat mémorisé »."));
                    }
                    catch (Exception ex) { Ko(Tr.T("Échec de la liaison chiffrée : ce port n'est probablement pas un port TLS, ou la case TLS ne correspond pas.") + " (" + ex.Message + ")"); return; }
                }
                else if (port == 7822) Info(Tr.T("Le port 7822 est en principe le port TLS : la case TLS est-elle cochée ?"));

                // 5. serveur HamRadioLink
                byte[] hd = new byte[5], nonce;
                try
                {
                    tc.ReceiveTimeout = 5000; tc.SendTimeout = 5000;
                    ReadExact(s, hd, 5); int n = (hd[1] << 24) | (hd[2] << 16) | (hd[3] << 8) | hd[4];
                    if (hd[0] != (byte)'C' || n < 8 || n > 4096) throw new Exception("?");
                    nonce = new byte[n]; ReadExact(s, nonce, n);
                }
                catch (Exception)
                {
                    Ko(Tr.T("Pas de réponse de HamRadioLink : ce port n'est pas celui de la télécommande, ou la case TLS ne correspond pas à ce port.")); return;
                }
                Ok(Tr.T("HamRadioLink répond (télécommande reconnue)."));

                // 6. identifiant / mot de passe
                if (pw.Length == 0) { Info(Tr.T("Pas de mot de passe saisi : test d'identification non fait.")); return; }
                byte[] h; using (HMACSHA256 m = new HMACSHA256(Encoding.UTF8.GetBytes(user.Length > 0 ? user + "\n" + pw : pw))) h = m.ComputeHash(nonce);
                byte[] name = Encoding.UTF8.GetBytes("WebHamRadioLink " + Program.Version + " (test)");
                byte[] all = new byte[h.Length + name.Length]; Buffer.BlockCopy(h, 0, all, 0, h.Length); Buffer.BlockCopy(name, 0, all, h.Length, name.Length);
                byte[] mm = Msg('H', all); s.Write(mm, 0, mm.Length); s.Flush();
                try
                {
                    ReadExact(s, hd, 5); int n = (hd[1] << 24) | (hd[2] << 16) | (hd[3] << 8) | hd[4]; byte[] d = new byte[Math.Max(0, Math.Min(n, 4096))]; if (d.Length > 0) ReadExact(s, d, d.Length);
                    if (hd[0] == (byte)'O') Ok(Tr.T("Identifiant et mot de passe acceptés : la liaison est possible."));
                    else if (hd[0] == (byte)'X') Ko(Tr.T("Identifiant ou mot de passe refusé."));
                    else Ko(Tr.T("Réponse inattendue du serveur."));
                }
                catch (Exception) { Ko(Tr.T("Pas de réponse du serveur à l'identification.")); }
            }
            catch (Exception ex) { Ko(ex.Message); }
            finally { try { tc.Close(); } catch { } }
        }
    }
}
