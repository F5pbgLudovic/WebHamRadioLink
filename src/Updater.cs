using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace WebHamRadioLink
{
    /// <summary>Mise à jour par la dernière release GitHub du dépôt : recherche, téléchargement de WebHamRadioLink.exe, remplacement et relance.</summary>
    static class Updater
    {
        public class Info { public string Version, Url, Notes; public long Size; }

        public static Info Check(string[] err)
        {
            try
            {
                HttpWebRequest rq = (HttpWebRequest)WebRequest.Create(Cfg.Get("updurl", "https://api.github.com/repos/" + Program.Repo + "/releases/latest"));
                rq.UserAgent = "WebHamRadioLink"; rq.Accept = "application/vnd.github+json"; rq.Timeout = 10000;
                string json;
                try { using (HttpWebResponse rs = (HttpWebResponse)rq.GetResponse()) using (StreamReader sr = new StreamReader(rs.GetResponseStream(), Encoding.UTF8)) json = sr.ReadToEnd(); }
                catch (WebException we)
                {
                    HttpWebResponse r = we.Response as HttpWebResponse;
                    err[0] = r != null && r.StatusCode == HttpStatusCode.NotFound ? Tr.T("aucune version publiée") : we.Message; return null;
                }
                Dictionary<string, object> j = (Dictionary<string, object>)new JavaScriptSerializer().DeserializeObject(json);
                Info i = new Info();
                i.Version = (j.ContainsKey("tag_name") ? Convert.ToString(j["tag_name"]) : "").TrimStart('v', 'V');
                i.Notes = j.ContainsKey("body") ? Convert.ToString(j["body"]) : "";
                object[] assets = j.ContainsKey("assets") ? j["assets"] as object[] : null;
                if (assets != null) foreach (object o in assets)
                    {
                        Dictionary<string, object> a = (Dictionary<string, object>)o;
                        if (Convert.ToString(a["name"]).EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) { i.Url = Convert.ToString(a["browser_download_url"]); i.Size = Convert.ToInt64(a["size"]); break; }
                    }
                if (i.Version.Length == 0 || string.IsNullOrEmpty(i.Url)) { err[0] = Tr.T("release sans fichier .exe"); return null; }
                return i;
            }
            catch (Exception e) { err[0] = e.Message; return null; }
        }

        /// <summary>vrai si a est plus récente que b (comparaison numérique par segments : 1.10 &gt; 1.9).</summary>
        public static bool Newer(string a, string b)
        {
            string[] x = a.Split('.'), y = b.Split('.');
            for (int i = 0; i < Math.Max(x.Length, y.Length); i++)
            {
                int p = 0, q = 0; if (i < x.Length) int.TryParse(x[i], out p); if (i < y.Length) int.TryParse(y[i], out q);
                if (p != q) return p > q;
            }
            return false;
        }

        public static string Download(Info info, Action<long, long> progress)
        {
            string dst = Application.ExecutablePath + ".new";
            HttpWebRequest rq = (HttpWebRequest)WebRequest.Create(info.Url); rq.UserAgent = "WebHamRadioLink"; rq.Timeout = 15000; rq.AllowAutoRedirect = true;
            using (HttpWebResponse rs = (HttpWebResponse)rq.GetResponse())
            using (Stream src = rs.GetResponseStream())
            using (FileStream fs = new FileStream(dst, FileMode.Create))
            {
                long total = rs.ContentLength > 0 ? rs.ContentLength : info.Size, done = 0; byte[] b = new byte[32768]; int n;
                while ((n = src.Read(b, 0, b.Length)) > 0) { fs.Write(b, 0, n); done += n; if (progress != null) progress(done, total); }
            }
            if (new FileInfo(dst).Length < 20000) { File.Delete(dst); throw new Exception(Tr.T("fichier téléchargé trop petit")); }
            return dst;
        }

        /// <summary>Remplace l'exe en cours (renommé .old : permis pour un exe ouvert), le relance et quitte.</summary>
        public static void Apply(string newFile)
        {
            string exe = Application.ExecutablePath, old = exe + ".old";
            try { if (File.Exists(old)) File.Delete(old); } catch { }
            File.Move(exe, old); File.Move(newFile, exe);
            Process.Start(exe);
            Application.Exit();
        }
    }
}
