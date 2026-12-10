using System;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading;

namespace WebHamRadioLink
{
    /// <summary>Recherche silencieuse de HamRadioLink sur le réseau local quand la liaison est perdue : ports 7820 à 7829 de chaque PC des réseaux privés (/24) de ce PC.</summary>
    static class AutoFind
    {
        public class Hit { public string Host; public int Port; public bool Tls; public string Name = ""; }

        public static List<Hit> Lan(Func<bool> stop, bool wantTls)
        {
            List<Hit> u = Udp(wantTls); if (u.Count > 0) return u;
            return Collapse(Tcp(stop), wantTls);
        }

        static List<Hit> Tcp(Func<bool> stop)
        {
            List<IPAddress> ips = new List<IPAddress>(); List<string> nets = new List<string>();
            try
            {
                foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up || ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    foreach (UnicastIPAddressInformation ua in ni.GetIPProperties().UnicastAddresses)
                    {
                        if (ua.Address.AddressFamily != AddressFamily.InterNetwork) continue; byte[] b = ua.Address.GetAddressBytes();
                        if (!(b[0] == 10 || (b[0] == 172 && b[1] >= 16 && b[1] <= 31) || (b[0] == 192 && b[1] == 168))) continue;
                        string net = b[0] + "." + b[1] + "." + b[2]; if (nets.Contains(net)) continue; nets.Add(net);
                        for (int i = 1; i < 255; i++) ips.Add(new IPAddress(new byte[] { b[0], b[1], b[2], (byte)i }));
                    }
                }
            }
            catch { }
            List<Hit> hits = new List<Hit>(); Queue<KeyValuePair<IPAddress, int>> q = new Queue<KeyValuePair<IPAddress, int>>();
            foreach (IPAddress a in ips) for (int p = 7820; p <= 7829; p++) q.Enqueue(new KeyValuePair<IPAddress, int>(a, p));
            List<Thread> ths = new List<Thread>();
            for (int i = 0; i < 150; i++)
            {
                Thread t = new Thread(delegate()
                {
                    while (!stop())
                    {
                        KeyValuePair<IPAddress, int> j; lock (q) { if (q.Count == 0) return; j = q.Dequeue(); }
                        int r = ScanForm.Probe(j.Key, j.Value, j.Key.ToString(), 500);
                        if (r > 0) { Hit h = new Hit(); h.Host = j.Key.ToString(); h.Port = j.Value; h.Tls = r == 2; lock (hits) hits.Add(h); }
                    }
                });
                t.IsBackground = true; t.Start(); ths.Add(t);
            }
            foreach (Thread t in ths) t.Join();
            // un PC qui a plusieurs adresses (cartes virtuelles…) répond plusieurs fois : un seul résultat par port et par PC
            List<string> mine = new List<string>();
            try { foreach (IPAddress a in Dns.GetHostAddresses(Dns.GetHostName())) mine.Add(a.ToString()); } catch { }
            List<Hit> res = new List<Hit>(); List<string> localSeen = new List<string>();
            hits.Sort(delegate(Hit x, Hit y) { return string.CompareOrdinal(x.Host, y.Host); });
            foreach (Hit h in hits)
            {
                if (mine.Contains(h.Host)) { string k = h.Port + (h.Tls ? "t" : "c"); if (localSeen.Contains(k)) continue; localSeen.Add(k); }
                res.Add(h);
            }
            return res;
        }

        // un seul résultat par PC : le port du mode demandé (TLS ou clair) s'il existe, sinon l'autre
        static List<Hit> Collapse(List<Hit> hits, bool wantTls)
        {
            List<Hit> res = new List<Hit>();
            foreach (Hit h in hits)
            {
                Hit same = res.Find(delegate(Hit x) { return h.Name.Length > 0 ? x.Name == h.Name : x.Host == h.Host; });
                if (same == null) res.Add(h); else if (same.Tls != wantTls && h.Tls == wantTls) { res.Remove(same); res.Add(h); }
            }
            return res;
        }

        /// <summary>Découverte par diffusion UDP (HamRadioLink 1.97 ou plus) : « HRL? » vers le port 7823, réponse « HRL1 TAB portClair TAB portTLS TAB nomPC » (0 = désactivé).</summary>
        static List<Hit> Udp(bool wantTls)
        {
            List<Hit> hits = new List<Hit>();
            try
            {
                List<IPAddress> targets = new List<IPAddress>(); targets.Add(IPAddress.Broadcast);
                foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up || ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    foreach (UnicastIPAddressInformation ua in ni.GetIPProperties().UnicastAddresses)
                    {
                        if (ua.Address.AddressFamily != AddressFamily.InterNetwork || ua.IPv4Mask == null) continue;
                        byte[] a = ua.Address.GetAddressBytes(), m = ua.IPv4Mask.GetAddressBytes(), b = new byte[4];
                        for (int i = 0; i < 4; i++) b[i] = (byte)(a[i] | ~m[i]); targets.Add(new IPAddress(b));
                    }
                }
                using (UdpClient uc = new UdpClient(new IPEndPoint(IPAddress.Any, 0)))
                {
                    uc.EnableBroadcast = true; byte[] q = System.Text.Encoding.ASCII.GetBytes("HRL?");
                    foreach (IPAddress t in targets) { try { uc.Send(q, q.Length, new IPEndPoint(t, 7823)); } catch { } }
                    DateTime end = DateTime.Now.AddMilliseconds(1200);
                    while (DateTime.Now < end)
                    {
                        int left = (int)(end - DateTime.Now).TotalMilliseconds; if (left <= 0) break;
                        uc.Client.ReceiveTimeout = left; IPEndPoint from = new IPEndPoint(IPAddress.Any, 0); byte[] r;
                        try { r = uc.Receive(ref from); } catch { break; }
                        string[] f = System.Text.Encoding.UTF8.GetString(r).Split('\t');
                        int pc, pt; if (f.Length < 3 || f[0] != "HRL1" || !int.TryParse(f[1], out pc) || !int.TryParse(f[2], out pt)) continue;
                        string host = from.Address.ToString();
                        string nm = f.Length > 3 ? f[3].Trim() : ""; if (pc > 0) { Hit h = new Hit(); h.Host = host; h.Port = pc; h.Tls = false; h.Name = nm; hits.Add(h); }
                        if (pt > 0) { Hit h = new Hit(); h.Host = host; h.Port = pt; h.Tls = true; h.Name = nm; hits.Add(h); }
                    }
                }
            }
            catch { }
            return Collapse(hits, wantTls);
        }
    }
}
