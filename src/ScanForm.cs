using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Threading;
using System.Windows.Forms;

namespace WebHamRadioLink
{
    /// <summary>Recherche automatique de HamRadioLink : ports 7800 à 7899 de l'adresse saisie, puis ports 7820 à 7829 de chaque PC du réseau local.
    /// Un port est retenu seulement si le serveur envoie le défi « C » de la télécommande (en clair, ou après une liaison TLS).</summary>
    class ScanForm : Form
    {
        class Hit { public string Host; public int Port; public bool Tls; public override string ToString() { return Tr.F(Tls ? "{0}:{1} — HamRadioLink (TLS)" : "{0}:{1} — HamRadioLink (en clair)", Host, Port); } }

        public string ResultHost; public int ResultPort; public bool ResultTls;
        readonly string host; readonly ListBox lb = new ListBox(); readonly Label st = new Label(); readonly Button again = new Button(), use = new Button();
        volatile bool busy, stop; int found;

        public ScanForm(string host)
        {
            this.host = host;
            Text = Tr.T("Rechercher HamRadioLink"); StartPosition = FormStartPosition.CenterParent; ClientSize = new Size(560, 330); ShowInTaskbar = false; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false;
            st.SetBounds(10, 8, 540, 40); Controls.Add(st);
            lb.SetBounds(10, 52, 540, 220); lb.Font = new Font("Segoe UI", 10f); Controls.Add(lb);
            use.Text = Tr.T("Utiliser la sélection"); use.SetBounds(10, 284, 190, 32); use.Enabled = false; use.Click += delegate { Use(); }; Controls.Add(use);
            again.Text = Tr.T("Relancer le test"); again.SetBounds(210, 284, 160, 32); again.Click += delegate { Start(); }; Controls.Add(again);
            Button cl = new Button(); cl.Text = Tr.T("Fermer"); cl.SetBounds(462, 284, 88, 32); cl.DialogResult = DialogResult.Cancel; Controls.Add(cl); CancelButton = cl;
            lb.SelectedIndexChanged += delegate { use.Enabled = lb.SelectedItem is Hit; };
            lb.DoubleClick += delegate { Use(); };
            Shown += delegate { Start(); };
            FormClosing += delegate { stop = true; };
        }

        void Use() { Hit h = lb.SelectedItem as Hit; if (h == null) return; ResultHost = h.Host; ResultPort = h.Port; ResultTls = h.Tls; DialogResult = DialogResult.OK; Close(); }

        void Ui(Action a) { try { BeginInvoke(a); } catch { } }

        void Start()
        {
            if (busy) return; busy = true; stop = false; found = 0; again.Enabled = false; lb.Items.Clear(); use.Enabled = false;
            Thread t = new Thread(delegate() { try { Run(); } catch { } finally { busy = false; Ui(delegate { again.Enabled = true; st.Text = found > 0 ? Tr.F("Recherche terminée : {0} trouvé(s).", found) : Tr.T("Rien trouvé. Vérifiez que HamRadioLink est lancé, que la télécommande est activée (Serveur > Télécommande Android) et l'adresse."); }); } });
            t.IsBackground = true; t.Start();
        }

        // lit le défi 'C' d'un serveur HamRadioLink : 0 = non, 1 = en clair, 2 = TLS
        internal static int Probe(IPAddress ip, int port, string name, int cms)
        {
            TcpClient tc = null;
            try
            {
                tc = new TcpClient(ip.AddressFamily); IAsyncResult ar = tc.BeginConnect(ip, port, null, null);
                if (!ar.AsyncWaitHandle.WaitOne(cms)) return 0; tc.EndConnect(ar);
                Stream s = tc.GetStream(); tc.ReceiveTimeout = 1200;
                if (ReadC(s)) return 1;
            }
            catch { }
            finally { try { if (tc != null) tc.Close(); } catch { } }
            try
            {
                tc = new TcpClient(ip.AddressFamily); IAsyncResult ar = tc.BeginConnect(ip, port, null, null);
                if (!ar.AsyncWaitHandle.WaitOne(cms)) return 0; tc.EndConnect(ar); tc.ReceiveTimeout = 3000; tc.SendTimeout = 3000;
                SslStream ss = new SslStream(tc.GetStream(), false, delegate { return true; }); ss.AuthenticateAsClient(name, null, SslProtocols.Tls12, false);
                if (ReadC(ss)) return 2;
            }
            catch { }
            finally { try { if (tc != null) tc.Close(); } catch { } }
            return 0;
        }

        static bool ReadC(Stream s)
        {
            try
            {
                byte[] hd = new byte[5]; int o = 0; while (o < 5) { int k = s.Read(hd, o, 5 - o); if (k <= 0) return false; o += k; }
                int n = (hd[1] << 24) | (hd[2] << 16) | (hd[3] << 8) | hd[4]; return hd[0] == (byte)'C' && n >= 8 && n <= 4096;
            }
            catch { return false; }
        }

        void Scan(List<KeyValuePair<IPAddress, string>> hosts, int p1, int p2, int cms, int nth)
        {
            Queue<KeyValuePair<IPAddress, KeyValuePair<string, int>>> q = new Queue<KeyValuePair<IPAddress, KeyValuePair<string, int>>>();
            foreach (KeyValuePair<IPAddress, string> h in hosts) for (int p = p1; p <= p2; p++) q.Enqueue(new KeyValuePair<IPAddress, KeyValuePair<string, int>>(h.Key, new KeyValuePair<string, int>(h.Value, p)));
            List<Thread> ths = new List<Thread>();
            for (int i = 0; i < nth; i++)
            {
                Thread t = new Thread(delegate()
                {
                    while (!stop)
                    {
                        KeyValuePair<IPAddress, KeyValuePair<string, int>> job;
                        lock (q) { if (q.Count == 0) return; job = q.Dequeue(); }
                        int r = Probe(job.Key, job.Value.Value, job.Value.Key, cms);
                        if (r > 0) { Hit h = new Hit(); h.Host = job.Value.Key; h.Port = job.Value.Value; h.Tls = r == 2; Interlocked.Increment(ref found); Ui(delegate { lb.Items.Add(h); if (lb.SelectedIndex < 0) lb.SelectedIndex = 0; }); }
                    }
                });
                t.IsBackground = true; t.Start(); ths.Add(t);
            }
            foreach (Thread t in ths) t.Join();
        }

        void Run()
        {
            // 1. l'adresse saisie (nom Internet ou IP) : ports 7800 à 7899
            if (host.Length > 0)
            {
                IPAddress[] ips = null; try { ips = Dns.GetHostAddresses(host); } catch { }
                if (ips != null && ips.Length > 0)
                {
                    IPAddress ip = ips[0]; foreach (IPAddress a in ips) if (a.AddressFamily == AddressFamily.InterNetwork) { ip = a; break; }
                    Ui(delegate { st.Text = Tr.F("Recherche sur {0}, ports {1} à {2}…", host, 7800, 7899); });
                    List<KeyValuePair<IPAddress, string>> one = new List<KeyValuePair<IPAddress, string>>(); one.Add(new KeyValuePair<IPAddress, string>(ip, host));
                    Scan(one, 7800, 7899, 1500, 64);
                }
            }
            if (stop) return;
            // 2. réseau local : chaque /24 de ce PC, ports 7820 à 7829
            List<KeyValuePair<IPAddress, string>> lan = new List<KeyValuePair<IPAddress, string>>(); List<string> nets = new List<string>();
            try
            {
                foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up || ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    foreach (UnicastIPAddressInformation ua in ni.GetIPProperties().UnicastAddresses)
                    {
                        if (ua.Address.AddressFamily != AddressFamily.InterNetwork) continue; byte[] b = ua.Address.GetAddressBytes();
                        bool priv = b[0] == 10 || (b[0] == 172 && b[1] >= 16 && b[1] <= 31) || (b[0] == 192 && b[1] == 168); if (!priv) continue;
                        string net = b[0] + "." + b[1] + "." + b[2]; if (nets.Contains(net)) continue; nets.Add(net);
                        for (int i = 1; i < 255; i++) { IPAddress a = new IPAddress(new byte[] { b[0], b[1], b[2], (byte)i }); lan.Add(new KeyValuePair<IPAddress, string>(a, a.ToString())); }
                    }
                }
            }
            catch { }
            if (lan.Count > 0 && !stop)
            {
                Ui(delegate { st.Text = Tr.F("Recherche sur le réseau local ({0}), ports {1} à {2}…", string.Join(", ", nets.ConvertAll<string>(delegate(string n) { return n + ".x"; }).ToArray()), 7820, 7829); });
                Scan(lan, 7820, 7829, 500, 250);
            }
        }
    }
}
