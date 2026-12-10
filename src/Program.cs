using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace WebHamRadioLink
{
    // Réglages : %APPDATA%\WebHamRadioLink\settings.ini (le mot de passe est protégé par Windows, compte de l'utilisateur seulement)
    public static class Cfg
    {
        static readonly Dictionary<string, string> d = new Dictionary<string, string>();
        static string path;
        public static string DataDir = null;       // option --data=dossier (essais sur une copie isolée)
        public static void Load()
        {
            string dir = DataDir ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WebHamRadioLink");
            try { Directory.CreateDirectory(dir); } catch { }
            path = Path.Combine(dir, "settings.ini");
            try { if (File.Exists(path)) foreach (string l in File.ReadAllLines(path, Encoding.UTF8)) { int i = l.IndexOf('='); if (i > 0) d[l.Substring(0, i)] = l.Substring(i + 1); } } catch { }
        }
        public static string Get(string k, string def) { string v; lock (d) return d.TryGetValue(k, out v) ? v : def; }
        public static void Set(string k, string v) { lock (d) d[k] = v; }
        public static bool GetBool(string k, bool def) { string v = Get(k, null); return v == null ? def : v == "1"; }
        public static void SetBool(string k, bool v) { Set(k, v ? "1" : "0"); }
        public static int GetInt(string k, int def) { int n; return int.TryParse(Get(k, ""), out n) ? n : def; }
        public static void Save()
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                lock (d) foreach (KeyValuePair<string, string> kv in d) sb.AppendLine(kv.Key + "=" + kv.Value);
                File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
            }
            catch { }
        }
        public static string Password
        {
            get
            {
                string s = Get("pw", ""); if (s.Length == 0) return "";
                try { return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(s), null, DataProtectionScope.CurrentUser)); } catch { return ""; }
            }
            set { Set("pw", value.Length == 0 ? "" : Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(value), null, DataProtectionScope.CurrentUser))); }
        }
    }

    static class Program
    {
        public const string Version = "1.10";
        public const string Repo = "F5pbgLudovic/WebHamRadioLink";

        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            System.Net.ServicePointManager.SecurityProtocol = (System.Net.SecurityProtocolType)3072;   // TLS 1.2
            // une seule instance ; après une mise à jour, l'ancienne instance a quelques secondes pour se fermer
            Mutex m = new Mutex(false, "WebHamRadioLink-single-instance"); bool got;
            try { got = m.WaitOne(4000, false); } catch (AbandonedMutexException) { got = true; }
            if (!got) return;
            foreach (string a in args) if (a.StartsWith("--data=")) Cfg.DataDir = a.Substring(7);
            try { Cfg.Load(); Application.Run(new MainForm()); }
            finally { try { m.ReleaseMutex(); } catch { } }
        }
    }
}
