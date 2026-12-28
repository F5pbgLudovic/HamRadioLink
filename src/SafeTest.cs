using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace HamRadioLink
{
    // Essai automatique : réglages à l'abri d'une coupure de courant ou d'un fichier occupé, import, postes copiés, mise à jour qui s'arrête en route, No-IP.
    public static class SafeTest
    {
        static Action<bool, string> Check; static string dir, said; static bool lost;
        static string P(string n) { return Path.Combine(dir, n); }
        static string Txt(string f) { return File.Exists(f) ? File.ReadAllText(f, Encoding.UTF8) : null; }
        static string Get(string f) { return string.Join("|", SafeFile.Read(f, '=', out said, out lost)); }
        static bool Put(string f, string t) { return SafeFile.Write(f, t, Encoding.UTF8, true); }
        // fichier tenu par un autre programme, rendu au bout de ms (0 : quand l'essai le rend)
        static FileStream Hold(string f, int ms) { FileStream h = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.None); if (ms > 0) { Thread t = new Thread(delegate() { Thread.Sleep(ms); h.Dispose(); }); t.IsBackground = true; t.Start(); } return h; }

        public static void Run(Action<bool, string> check, Action<string> info)
        {
            Check = check; string home = Cfg.Dir; dir = Path.Combine(home, "abri"); Directory.CreateDirectory(dir);
            try { Files(); Bursts(); Settings(); Copies(); Downloads(); Names(); }
            finally { NoIp.Stop(); NoIp.Fake = null; Cfg.Load(home); }
            info("Réglages à l'abri : coupure, fichier occupé, copie de secours, enregistrement regroupé, import, postes copiés, mise à jour interrompue, No-IP");
        }

        static void Files()
        {
            string f = P("a.ini"), bak = f + ".bak", tmp = f + ".tmp";
            Check(Put(f, "a=1\r\n") && Txt(f) == "a=1\r\n" && !File.Exists(bak) && !File.Exists(tmp), "réglages : fichier neuf mal écrit");
            Check(Put(f, "a=2\r\n") && Txt(f) == "a=2\r\n" && Txt(bak) == "a=1\r\n" && !File.Exists(tmp), "réglages : la version d'avant n'est pas gardée en copie de secours");
            Check(Get(f) == "a=2" && said == null && !lost, "réglages : fichier sain mal lu");
            foreach (int n in new int[] { 0, 300 }) { File.WriteAllBytes(f, new byte[n]); Check(Get(f) == "a=1" && said != null && said.IndexOf("copie de secours") > 0 && !lost, "réglages : fichier " + (n == 0 ? "vidé" : "rempli de zéros") + " par une coupure, copie de secours non reprise"); }
            File.Delete(bak); Check(Get(f) == "" && said != null && !lost && File.Exists(f + ".abime"), "réglages : fichier abîmé sans copie de secours, rien n'est dit ou gardé");
            File.WriteAllText(f, "a=5\r\nb=6\r\n" + new string('\0', 40)); Check(Get(f) == "a=5|b=6" && said != null && !lost, "réglages : la partie lisible d'un fichier abîmé n'est pas reprise");
            File.WriteAllText(f, ""); Check(Get(f) == "" && said == null && !lost, "réglages : fichier vide sans copie, pris pour une panne");
            File.Delete(f); File.WriteAllText(tmp, "a=7\r\n"); Check(Get(f) == "a=7" && !lost, "réglages : remplacement coupé en route, nouveau fichier non repris");
            File.Delete(tmp); Check(Get(f) == "" && said == null && !lost, "réglages : premier démarrage pris pour une panne");
            File.WriteAllText(f, "a=8\r\n"); Hold(f, 350); Check(Get(f) == "a=8" && said == null && !lost, "réglages : fichier occupé un instant, non relu");
            File.WriteAllText(bak, "a=9\r\n"); using (Hold(f, 0)) Check(Get(f) == "a=9" && said != null && !lost, "réglages : fichier toujours occupé, copie de secours non reprise");
            File.Delete(bak); using (Hold(f, 0)) Check(Get(f) == "" && said != null && lost, "réglages : fichier illisible, rien n'empêche de l'écraser");
            File.WriteAllText(bak, "a=9\r\n"); Hold(f, 150); Check(Put(f, "a=10\r\n") && Txt(f) == "a=10\r\n" && Txt(bak) == "a=8\r\n", "réglages : fichier occupé un instant, non enregistré");
            bool ok; using (Hold(f, 0)) ok = Put(f, "a=11\r\n"); Check(!ok && Txt(f) == "a=10\r\n" && Txt(bak) == "a=8\r\n", "réglages : échec d'enregistrement caché, ou anciens fichiers perdus");
        }

        static void Bursts()
        {
            string f = P("b.ini"), body = ""; int made = 0; Saver s = new Saver(delegate { return f; }, delegate { made++; return body; });
            for (int i = 1; i <= 60; i++) { body = "n=" + i; s.Save(); Thread.Sleep(5); }
            Check(!File.Exists(f), "enregistrement : fichier écrit pendant la rafale"); Thread.Sleep(900); Check(Txt(f) == "n=60" && made == 1, "enregistrement : " + made + " écritures pour une rafale (" + Txt(f) + ")");
            s.Save(); s.Flush(); Check(!File.Exists(f + ".bak"), "enregistrement : réécrit alors que rien n'a changé");
            body = "n=61"; s.Save(); s.Flush(); Check(Txt(f) == "n=61" && Txt(f + ".bak") == "n=60", "enregistrement : pas fait tout de suite à la fermeture");
            using (Hold(f, 0)) { body = "n=62"; s.Save(); s.Flush(); } Check(Txt(f) == "n=61", "enregistrement : écrit dans un fichier occupé"); Thread.Sleep(3800); Check(Txt(f) == "n=62", "enregistrement : échec non retenté (" + Txt(f) + ")");
            s.Off = true; body = "n=63"; s.Save(); s.Flush(); Check(Txt(f) == "n=62", "enregistrement : fichier remplacé par un import, puis recouvert");
        }

        static void Settings()
        {
            // --data : la première fois, le dossier donné reçoit les réglages habituels ; ensuite il a les siens
            string mine = Path.Combine(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data"), "settings.ini"), d = P("ailleurs"), f = Path.Combine(d, "settings.ini"); bool made = !File.Exists(mine);
            if (made) { Directory.CreateDirectory(Path.GetDirectoryName(mine)); File.WriteAllText(mine, "essai.habituel=oui\r\n"); }
            string was = Txt(mine);
            try
            {
                Cfg.Load(d); Check(Cfg.Dir == d && (!made || Cfg.Get("essai.habituel", "") == "oui"), "--data : réglages habituels non repris la première fois");
                Cfg.Set("essai.ici", "1"); Cfg.Save(); Cfg.Flush(); Check((Txt(f) ?? "").IndexOf("essai.ici=1") >= 0 && Txt(mine) == was, "--data : réglages écrits ailleurs que dans le dossier donné");
                if (made) File.WriteAllText(mine, "essai.habituel=non\r\n"); Cfg.Load(d); Check(Cfg.Get("essai.ici", "") == "1" && (!made || Cfg.Get("essai.habituel", "") == "oui"), "--data : réglages du dossier donné non relus");
                Cfg.Set("essai.ici", "2"); Cfg.Save(); Cfg.Flush(); File.WriteAllBytes(f, new byte[500]); Cfg.Load(d); Check(Cfg.Get("essai.ici", "") == "1" && Cfg.Trouble != null, "coupure de courant : réglages perdus (" + Cfg.Trouble + ")");
                Cfg.Trouble = null; File.WriteAllText(f, "essai.ici=5\r\n"); File.Delete(f + ".bak"); using (Hold(f, 0)) Cfg.Load(d); Check(Cfg.Trouble != null, "réglages illisibles : rien n'est dit"); Cfg.Set("essai.ici", "6"); Cfg.Save(); Cfg.Flush(); Check(Txt(f) == "essai.ici=5\r\n", "réglages illisibles : recouverts par ceux d'origine");
            }
            finally { Cfg.Trouble = null; if (made) File.Delete(mine); }
            // import : tout est remplacé, sauf l'état du poste en ce moment (volume coupé, volume ou puissance à lui rendre)
            Cfg.Load(P("import")); Cfg.Set("afmute.ft2000.af", "1"); Cfg.Set("tune.pwrsave.ft2000", "50"); Cfg.Set("perdu", "1"); Cfg.Import("# HamRadioLink\r\na=1\r\nafmute.ft2000.af=0\r\nrx.ftdx10.afsave=33\r\n");
            Check(Cfg.Get("a", "") == "1" && Cfg.Get("perdu", "") == "", "import : réglages mal remplacés"); Check(Cfg.Get("afmute.ft2000.af", "") == "1" && Cfg.Get("tune.pwrsave.ft2000", "") == "50" && Cfg.Get("rx.ftdx10.afsave", "") == "", "import : volume ou puissance à rendre au poste, pris dans le fichier importé");
            IC7760.Cfg.Load(); IC7760.Cfg.Set("essai", "é1"); IC7760.Cfg.Save(); Cfg.Flush(); Check((Txt(Path.Combine(IC7760.Cfg.Dir, "ic7760.ini")) ?? "").IndexOf("essai=é1") >= 0, "IC-7760 : réglages non enregistrés à la fermeture"); IC7760.Cfg.RemovePrefix("essai");
        }

        static void Copies()
        {
            Cfg.Load(P("copies")); UserRadios.Add("u-essai", "ft2000", "Essai"); foreach (string s in new string[] { "auto.u-essai=1", "rx.u-essai.on=1", "rx.u-essai.afsave=55", "afmute.u-essai.af=1", "cal.u-essai.x=3", "srv.radio=u-essai", "srv2.radio=ft2000", "pins=ft2000,u-essai,ftdx10" }) { int i = s.IndexOf('='); Cfg.Set(s.Substring(0, i), s.Substring(i + 1)); }
            UserRadios.Apart("u-essai"); Check(!Cfg.GetBool("auto.u-essai", false) && !Cfg.GetBool("rx.u-essai.on", false) && Cfg.Get("rx.u-essai.afsave", "") == "" && Cfg.Get("afmute.u-essai.af", "") == "" && Cfg.Get("cal.u-essai.x", "") == "3", "poste copié : il se connecte ou coupe le volume tout seul, ou perd ses étalonnages");
            UserRadios.Remove("u-essai"); Check(Cfg.Get("srv.radio", "?") == "" && Cfg.Get("srv2.radio", "") == "ft2000" && Cfg.Get("pins", "") == "ft2000,ftdx10" && Cfg.Get("cal.u-essai.x", "") == "", "poste copié supprimé : il reste choisi pour un serveur ou dans les cases");
            UserRadios.Add("u-un", "ft2000", "Un"); string f = Path.Combine(Cfg.Dir, "userradios.ini"), was = Txt(f); UserRadios.SetPortrait("u-un", false);      // la liste sera relue
            using (Hold(f, 0)) UserRadios.Add("u-deux", "ft2000", "Deux"); Check(was != null && Txt(f) == was && UserRadios.Find("u-un") != null, "postes copiés : liste illisible, réécrite sans les anciens"); UserRadios.Remove("u-un");
        }

        // serveur web qui annonce 600000 octets, en envoie 1000, puis se tait
        static void Downloads()
        {
            TcpListener srv = new TcpListener(IPAddress.Loopback, 0); srv.Start(); List<TcpClient> open = new List<TcpClient>();
            Thread th = new Thread(delegate() { try { while (true) { TcpClient c = srv.AcceptTcpClient(); lock (open) open.Add(c); NetworkStream s = c.GetStream(); s.Read(new byte[2048], 0, 2048); byte[] h = Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Type: application/octet-stream\r\nContent-Length: 600000\r\n\r\n"); s.Write(h, 0, h.Length); s.Write(new byte[1000], 0, 1000); s.Flush(); } } catch { } }); th.IsBackground = true; th.Start();
            try
            {
                Updater.Info i = new Updater.Info(); i.Url = "http://127.0.0.1:" + ((IPEndPoint)srv.LocalEndpoint).Port + "/HamRadioLink.exe"; string err; int t = Environment.TickCount;
                string r = Updater.Download(i, dir, null, null, 1500, out err); t = Environment.TickCount - t; Check(r == null && err != null && t < 8000 && !File.Exists(P("HamRadioLink.maj")), "mise à jour : téléchargement arrêté en route, attente sans fin (" + t + " ms, " + err + ")");
                t = Environment.TickCount; int t0 = t; r = Updater.Download(i, dir, null, delegate { return Environment.TickCount - t0 > 500; }, 60000, out err); t = Environment.TickCount - t; Check(r == null && err == null && t < 4000 && !File.Exists(P("HamRadioLink.maj")), "mise à jour : Annuler reste sans effet (" + t + " ms, " + err + ")");
            }
            finally { srv.Stop(); lock (open) foreach (TcpClient c in open) c.Close(); }
        }

        static void Names()
        {
            string answer = "", code; int asked = 0, first0 = NoIp.First, every0 = NoIp.Every; NoIp.Fake = delegate(string u) { if (u.IndexOf("hostname=") < 0) return "192.0.2.4"; asked++; return answer; };
            NoIp.Update(0, "essai.example.net", "a", "b", "192.0.2.4", false, out code); Check(code == "" && asked == 0, "No-IP : service interrogé alors que l'adresse n'a pas changé");
            Cfg.SetBool("noip.on", true); Cfg.SetInt("noip.svc", 0); Cfg.Set("noip.host", "essai.example.net"); Cfg.Set("noip.user", "a"); Cfg.Set("noip.pw", "b"); NoIp.First = 20; NoIp.Every = 60;
            try
            {
                foreach (string a in new string[] { "badauth", "nohost", "badagent", "abuse", "911", "good 192.0.2.4" })
                {
                    answer = a; asked = 0; Cfg.Remove("noip.ip"); Cfg.Remove("noip.last"); NoIp.Start(); Thread.Sleep(600); Check(asked == 1, "No-IP : réponse « " + a + " », service interrogé " + asked + " fois"); Check(NoIp.Status.IndexOf("plus aucun essai") > 0 == (a[0] != '9' && a[0] != 'g'), "No-IP : réponse « " + a + " », état « " + NoIp.Status + " »"); NoIp.Stop();
                }
            }
            finally { NoIp.First = first0; NoIp.Every = every0; }
        }
    }
}
