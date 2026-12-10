using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;

namespace WebHamRadioLink
{
    /// <summary>
    /// Liaison avec HamRadioLink (1.36 ou plus, serveur de télécommande) : TCP en clair (réseau local) ou TLS (Internet), défi-réponse HMAC-SHA256.
    /// Messages : [type 1 octet][longueur 4 octets grand-boutiste][données].
    /// </summary>
    public class Link
    {
        public event Action<string, bool> State;             // texte, connecté
        public event Action<byte[]> Frame;                   // image JPEG de la face avant
        public event Action<byte[]> AudioIn;                 // son de réception PCM 16 bits mono 16 kHz
        public event Action<Dictionary<string, string>> Info;
        public event Action<string> Menu;                    // menu à afficher : lignes « cc libellé » (coché, actif)
        public event Action<string> Error;
        public event Action<bool> Keyed;
        public event Action<string, byte[]> WinFrame;        // fenêtre annexe (id, JPEG)
        public event Action<string> WinClosed;
        public event Action<string> WinList;                 // lignes « id<TAB>titre »
        public Func<string, bool> TrustAsk;                  // première connexion TLS : demander de faire confiance à cette empreinte

        string host, user, pw; int port; bool tls;
        volatile bool run, fatal;
        Thread thread;
        BlockingCollection<byte[]> outq = new BlockingCollection<byte[]>();
        public volatile bool Connected; public bool Alive { get { return run; } }
        public volatile bool AudioOn = true, VideoOn = true;
        volatile bool pttDown; Thread pttThread;

        public void Start(string h, int p, string u, string password, bool useTls)
        {
            Stop();
            host = h; port = p; user = u ?? ""; pw = password; tls = useTls; run = true; fatal = false;
            thread = new Thread(Loop); thread.IsBackground = true; thread.Start();
        }

        public void Stop()
        {
            run = false; Ptt(false);
            try { outq.Add(null); } catch { }
        }

        static byte[] Msg(char type, byte[] d)
        {
            int n = d == null ? 0 : d.Length; byte[] m = new byte[5 + n];
            m[0] = (byte)type; m[1] = (byte)(n >> 24); m[2] = (byte)(n >> 16); m[3] = (byte)(n >> 8); m[4] = (byte)n;
            if (n > 0) Buffer.BlockCopy(d, 0, m, 5, n); return m;
        }

        public void Send(char type, byte[] d)
        {
            if (!Connected && type != 'H') return;
            if (type == 'M' && outq.Count > 60) return;
            try { outq.Add(Msg(type, d)); } catch { }
        }

        /// <summary>action : 0 appui, 1 déplacement, 2 relâché, 3 clic droit, 4 molette.</summary>
        public void Touch(int act, float nx, float ny, int delta)
        {
            byte[] b = new byte[11]; b[0] = (byte)act;
            Buffer.BlockCopy(BitConverter.GetBytes(nx), 0, b, 1, 4); Buffer.BlockCopy(BitConverter.GetBytes(ny), 0, b, 5, 4);
            b[9] = (byte)(delta >> 8); b[10] = (byte)delta; Send('T', b);
        }
        static byte[] IdPlus(string id, byte[] rest) { byte[] b = Encoding.UTF8.GetBytes(id); byte[] m = new byte[1 + b.Length + (rest == null ? 0 : rest.Length)]; m[0] = (byte)b.Length; Buffer.BlockCopy(b, 0, m, 1, b.Length); if (rest != null) Buffer.BlockCopy(rest, 0, m, 1 + b.Length, rest.Length); return m; }
        /// <summary>Active (ou non) les fenêtres annexes : ampli, journal, etc.</summary>
        public void SetWins(bool on) { Send('W', new byte[] { (byte)(on ? 1 : 0) }); }
        public void WinTouch(string id, int act, float nx, float ny, int delta)
        {
            byte[] b = new byte[11]; b[0] = (byte)act;
            Buffer.BlockCopy(BitConverter.GetBytes(nx), 0, b, 1, 4); Buffer.BlockCopy(BitConverter.GetBytes(ny), 0, b, 5, 4);
            b[9] = (byte)(delta >> 8); b[10] = (byte)delta; Send('N', IdPlus(id, b));
        }
        /// <summary>Qualité vidéo : largeur max (0 = réelle), qualité JPEG (0 = automatique selon le débit).</summary>
        public void SetQuality(int maxW, int q) { Send('J', new byte[] { (byte)(maxW >> 8), (byte)maxW, (byte)q }); }
        /// <summary>Clavier vers une fenêtre (journal, fiche QSO) : texte rejoué, puis touche spéciale (1 Entrée, 2 Tab, 3 Retour arrière, 4 Suppr, 5-8 flèches G/D/H/B, 9 Début, 10 Fin, 11/12 Page haut/bas, 13 Maj+Tab, 14 Échap).</summary>
        public void WinKey(string id, int special, string text)
        {
            byte[] t = Encoding.UTF8.GetBytes(text ?? ""); byte[] r = new byte[1 + t.Length]; r[0] = (byte)special; Buffer.BlockCopy(t, 0, r, 1, t.Length); Send('X', IdPlus(id, r));
        }
        public void WinOpen(string id, bool open) { Send('B', IdPlus(id, new byte[] { (byte)(open ? 1 : 0) })); }
        public void SelectRadio(string key) { Send('R', Encoding.UTF8.GetBytes(key)); }
        public void Pick(int idx) { Send('Q', new byte[] { (byte)(idx >> 24), (byte)(idx >> 16), (byte)(idx >> 8), (byte)idx }); }
        public void SetAudio(bool on) { AudioOn = on; Send('A', new byte[] { (byte)(on ? 1 : 0) }); }
        public void SetVideo(bool on) { VideoOn = on; Send('V', new byte[] { (byte)(on ? 1 : 0) }); }
        public void Mic(byte[] pcm) { Send('M', pcm); }

        /// <summary>PTT maintenu : l'appui est renouvelé toutes les 350 ms (le serveur relâche au bout de 1,2 s sans renouvellement).</summary>
        public void Ptt(bool down)
        {
            if (down == pttDown) return;
            pttDown = down;
            if (down)
            {
                Send('P', new byte[] { 1 });
                pttThread = new Thread(delegate() { while (pttDown && run) { Thread.Sleep(350); if (pttDown) Send('P', new byte[] { 1 }); } });
                pttThread.IsBackground = true; pttThread.Start();
            }
            else { try { outq.Add(Msg('P', new byte[] { 0 })); } catch { } }
        }

        static string Fp(X509Certificate c)
        {
            using (SHA256 sh = SHA256.Create()) return BitConverter.ToString(sh.ComputeHash(c.GetRawCertData())).Replace("-", "");
        }

        bool Validate(object s, X509Certificate cert, X509Chain chain, SslPolicyErrors e)
        {
            string fp = Fp(cert), key = "fp." + host + ":" + port, known = Cfg.Get(key, "");
            if (known == fp) return true;
            if (known.Length > 0)
            {
                Raise(Error, Tr.T("Le certificat du serveur a changé (empreinte différente de celle mémorisée). Connexion refusée. Si c'est normal, oubliez le certificat dans Réglages."));
                fatal = true; return false;
            }
            Func<string, bool> ask = TrustAsk;
            if (ask != null && ask(fp)) { Cfg.Set(key, fp); Cfg.Save(); return true; }
            fatal = true; return false;
        }

        static void Raise<T>(Action<T> a, T v) { if (a != null) { try { a(v); } catch { } } }
        void St(string s, bool c) { Connected = c; Action<string, bool> h = State; if (h != null) { try { h(s, c); } catch { } } }

        void Loop()
        {
            while (run)
            {
                TcpClient tc = null; Thread wr = null;
                try
                {
                    St(Tr.F("Connexion à {0}:{1} …", host, port), false);
                    tc = new TcpClient();
                    IAsyncResult ar = tc.BeginConnect(host, port, null, null);
                    if (!ar.AsyncWaitHandle.WaitOne(6000)) throw new Exception(Tr.T("délai dépassé"));
                    tc.EndConnect(ar); tc.NoDelay = true;
                    Stream s = tc.GetStream();
                    if (tls)
                    {
                        SslStream ss = new SslStream(s, false, Validate);
                        ss.AuthenticateAsClient(host, null, SslProtocols.Tls12, false);
                        s = ss;
                    }
                    BlockingCollection<byte[]> q = new BlockingCollection<byte[]>(); outq = q;
                    Stream os = s;
                    wr = new Thread(delegate() { try { while (true) { byte[] m = q.Take(); if (m == null) break; os.Write(m, 0, m.Length); os.Flush(); } } catch { try { os.Close(); } catch { } } });
                    wr.IsBackground = true; wr.Start();
                    byte[] hd = new byte[5];
                    while (run)
                    {
                        ReadExact(s, hd, 5);
                        int n = (hd[1] << 24) | (hd[2] << 16) | (hd[3] << 8) | hd[4];
                        if (n < 0 || n > 8 << 20) throw new Exception(Tr.T("message invalide"));
                        byte[] d = new byte[n]; if (n > 0) ReadExact(s, d, n);
                        Handle((char)hd[0], d);
                    }
                }
                catch (Exception ex)
                {
                    if (run) St(Tr.T("Déconnecté") + " : " + (ex.Message ?? ex.GetType().Name), false);
                }
                Connected = false; pttDown = false;
                try { if (tc != null) tc.Close(); } catch { }
                try { outq.Add(null); } catch { }
                Raise(Keyed, false);
                if (fatal) { run = false; break; }
                for (int i = 0; i < 30 && run; i++) Thread.Sleep(100);
            }
        }

        static void ReadExact(Stream s, byte[] b, int n)
        {
            int o = 0; while (o < n) { int k = s.Read(b, o, n - o); if (k <= 0) throw new IOException(Tr.T("liaison fermée")); o += k; }
        }

        byte[] nonce;
        void Handle(char type, byte[] d)
        {
            switch (type)
            {
                case 'C':
                    {
                        nonce = d;
                        string key = user.Length > 0 ? user + "\n" + pw : pw;
                        byte[] h; using (HMACSHA256 m = new HMACSHA256(Encoding.UTF8.GetBytes(key))) h = m.ComputeHash(d);
                        byte[] name = Encoding.UTF8.GetBytes("WebHamRadioLink " + Program.Version + " (" + Environment.MachineName + ")");
                        byte[] all = new byte[h.Length + name.Length]; Buffer.BlockCopy(h, 0, all, 0, h.Length); Buffer.BlockCopy(name, 0, all, h.Length, name.Length);
                        outq.Add(Msg('H', all));
                        break;
                    }
                case 'O':
                    St(Tr.T("Connecté") + " — " + Encoding.UTF8.GetString(d), true);
                    Send('A', new byte[] { (byte)(AudioOn ? 1 : 0) }); if (!VideoOn) Send('V', new byte[] { 0 });
                    break;
                case 'X':
                    fatal = true; Raise(Error, Encoding.UTF8.GetString(d)); throw new Exception(Encoding.UTF8.GetString(d));
                case 'F': Raise(Frame, d); break;
                case 'S': if (AudioOn) Raise(AudioIn, d); break;
                case 'I':
                    {
                        Dictionary<string, string> m = new Dictionary<string, string>();
                        foreach (string line in Encoding.UTF8.GetString(d).Split('\n')) { int i = line.IndexOf('='); if (i > 0) m[line.Substring(0, i)] = line.Substring(i + 1); }
                        Raise(Info, m); break;
                    }
                case 'G': if (d.Length > 1 && d.Length > 1 + d[0]) { int l = d[0]; byte[] j = new byte[d.Length - 1 - l]; Buffer.BlockCopy(d, 1 + l, j, 0, j.Length); string id = Encoding.UTF8.GetString(d, 1, l); Action<string, byte[]> h = WinFrame; if (h != null) { try { h(id, j); } catch { } } } break;
                case 'D': Raise(WinClosed, Encoding.UTF8.GetString(d)); break;
                case 'L': Raise(WinList, Encoding.UTF8.GetString(d)); break;
                case 'U': Raise(Menu, Encoding.UTF8.GetString(d)); break;
                case 'E': Raise(Error, Encoding.UTF8.GetString(d)); break;
                case 'T': Raise(Keyed, d.Length > 0 && d[0] == (byte)'1'); break;
            }
        }
    }
}
