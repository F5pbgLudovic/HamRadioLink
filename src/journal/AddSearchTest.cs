using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

namespace HamRadioLink.Journal
{
    // Essai (HRL_ONLY=addsearch, HRL_ENGINE = dossier d'un MariaDB installé) : indicatifs proposés pendant la frappe dans « Add » et commentaire repris par un contact FT8.
    // Serveur MariaDB temporaire (moteur copié, données inventées, port libre) : aucune base réelle n'est touchée.
    public static class AddSearchTest
    {
        public static void Run(Action<bool, string> check, Action<string> info, string tmp)
        {
            string src = Environment.GetEnvironmentVariable("HRL_ENGINE") ?? ""; App.Init(); App.Cfg.Set("test.nosystem", true);
            if (!Directory.Exists(Path.Combine(src, "bin"))) { info("moteur d'essai introuvable (HRL_ENGINE)"); return; }
            Directory.CreateDirectory(Path.Combine(Embedded.EngineDir, "bin"));
            foreach (string f in Embedded.EngineFiles) { string s = Path.Combine(src, "bin", f); if (File.Exists(s)) File.Copy(s, Embedded.Bin(f), true); }
            if (!File.Exists(Embedded.Bin("mysqld.exe"))) File.Copy(Embedded.Bin("mariadbd.exe"), Embedded.Bin("mysqld.exe"));
            CopyDir(Path.Combine(src, "share"), Path.Combine(Embedded.EngineDir, "share"));
            int port = Embedded.FreePort(3417); string pass = Embedded.RandomPassword(); Embedded.InitData(pass); Embedded.Start(port, pass);
            try
            {
                App.Cfg.Set("db.mode", "external"); App.Cfg.Set("db.host", "127.0.0.1"); App.Cfg.Set("db.port", port); App.Cfg.Set("db.user", "root"); App.Cfg.Set("db.pass", pass); App.Cfg.Set("me.call", "F5TEST"); App.Cfg.Set("me.grid", "IN78TI");
                using (MySqlClient c = new MySqlClient("127.0.0.1", port, "root", pass, "mysql")) { c.Open(); LogSetup.EnsureTable(c, "essai", delegate(string s) { }); }
                App.Logs = new List<LogRef> { new LogRef { Name = "ESSAI", Schema = "essai" } }; App.CurrentLog = App.Logs[0]; App.ConnectDb(); string T = App.Log.TableRef();
                // 260 000 contacts : HB9 = 2600 contacts et 870 indicatifs, F5P = 960 et 110, le reste réparti
                string col = " (COL_CALL,COL_TIME_ON,COL_MODE,COL_BAND,COL_FREQ,COL_NAME,COL_COUNTRY,COL_COMMENT) ", d = "'2010-01-01'+INTERVAL seq*30 MINUTE,'FT8','20m',14074000,CONCAT('Nom ',seq%500),'Pays',IF(seq%15=0,CONCAT('note ',seq),NULL)";
                string suf = "CHAR(65+(k DIV 676)%26),CHAR(65+(k DIV 26)%26),CHAR(65+k%26)";
                App.Log.Db.Exec("INSERT INTO " + T + col + "SELECT CONCAT('HB9'," + suf + ")," + d + " FROM (SELECT seq, seq%870 k FROM seq_1_to_2600) z");
                App.Log.Db.Exec("INSERT INTO " + T + col + "SELECT CONCAT('F5P',CHAR(65+(k DIV 26)%26),CHAR(65+k%26))," + d + " FROM (SELECT seq, seq%110 k FROM seq_1_to_960) z");
                App.Log.Db.Exec("INSERT INTO " + T + col + "SELECT CONCAT(CHAR(71+k%13),CHAR(65+(k DIV 13)%26),k%10," + suf + ")," + d + " FROM (SELECT seq, seq*7919%90000 k FROM seq_1_to_256440) z");
                info("contacts inventés : " + App.Log.Count(""));

                BindingFlags bf = BindingFlags.NonPublic | BindingFlags.Instance; QsoForm fm = new QsoForm(null, "14074000", "FT8") { StartPosition = FormStartPosition.Manual }; fm.TrackOn = false;
                fm.Show(); foreach (Screen sc in Screen.AllScreens) if (!sc.Primary && sc.Bounds.Width > sc.Bounds.Height) fm.Location = new Point(sc.Bounds.X + 40, sc.Bounds.Y + 40); Pump(800);
                TextBox tc = (TextBox)typeof(QsoForm).GetField("tCall", bf).GetValue(fm), tn = (TextBox)typeof(QsoForm).GetField("tName", bf).GetValue(fm); DataGridView g = (DataGridView)typeof(QsoForm).GetField("prev", bf).GetValue(fm);
                tc.Focus(); tc.Text = "F5"; Pump(300); check(g.RowCount == 0, "2 caractères : rien n'est proposé");
                double worst = 0, first = -1; int bad = 0;
                foreach (string t in new[] { "F5P", "HB9", "GA0", "F5P", "HB9", "HB9A", "F5PA", "GA0", "HB9", "F5P" })
                {
                    typeof(QsoForm).GetField("slowCand", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, 0); tc.Text = ""; Pump(80); Stopwatch w = Stopwatch.StartNew(); tc.Text = t; while (g.RowCount == 0 && w.ElapsedMilliseconds < 1500) { Application.DoEvents(); Thread.Sleep(1); } Application.DoEvents(); foreach (Control k in new Control[] { g, tc, g.Parent }) k.Update(); double ms = w.Elapsed.TotalMilliseconds;
                    bool okc = g.RowCount > 0; foreach (DataGridViewRow r in g.Rows) if (!((string)r.Cells[2].Value).StartsWith(t)) okc = false; if (!okc) bad++; if (first < 0) first = ms; else worst = Math.Max(worst, ms);   // la toute première recherche (programme à froid) est notée à part
                    info(t + " : " + g.RowCount + " indicatifs, recherche + remplissage " + QsoForm.CandMs.ToString("0") + " ms, de la frappe à l'écran " + ms.ToString("0") + " ms (attente de fin de frappe comprise)");
                }
                check(bad == 0, "les indicatifs proposés commencent tous par le texte frappé"); check(worst <= 100, "de la frappe à l'écran : pire cas " + worst.ToString("0") + " ms (limite 100), première recherche après le lancement " + first.ToString("0") + " ms");
                check(tn.Text.Length == 0, "un indicatif incomplet ne remplit pas le nom");
                string shot = Environment.GetEnvironmentVariable("HRL_SHOTS"); if (shot != null) { Pump(200); using (Bitmap b = new Bitmap(fm.Width, fm.Height)) { fm.DrawToBitmap(b, new Rectangle(0, 0, fm.Width, fm.Height)); b.Save(Path.Combine(shot, "add.png")); } }
                string pick = (string)g.Rows[3].Cells[2].Value; typeof(QsoForm).GetMethod("CopyFromPrevious", bf).Invoke(fm, new object[] { 3 }); Pump(300);
                bool same = g.RowCount > 0; foreach (DataGridViewRow r in g.Rows) if ((string)r.Cells[2].Value != pick) same = false; check(tc.Text == pick && same && tn.Text.Length > 0, "clic sur " + pick + " : indicatif repris, ses anciens contacts et son nom affichés");
                fm.Close();

                // contact FT8 reçu
                Func<string, string, string, string> adi = delegate(string call, string time, string com) { return "<EOH><call:" + call.Length + ">" + call + " <mode:3>FT8 <qso_date:8>20261226 <time_on:6>" + time + " <band:3>20m <freq:9>14.074000 " + (com.Length > 0 ? "<comment:" + com.Length + ">" + com + " " : "") + "<eor>"; };
                Action<string, string, string> old = delegate(string call, string t, string com) { Qso q = new Qso(); q["COL_CALL"] = call; q["COL_TIME_ON"] = t; q["COL_MODE"] = "SSB"; q["COL_BAND"] = "40m"; if (com != null) q["COL_COMMENT"] = com; App.Log.Insert(q); };
                Func<string, string> got = delegate(string call) { return App.Log.Fetch("COL_CALL='" + call + "' AND COL_BAND='20m' AND COL_MODE='FT8'", "COL_TIME_ON DESC", 0, 1)[0].S("COL_COMMENT"); };
                old("ZZ1AA", "2020-01-01 10:00:00", "trop ancien"); old("ZZ1AA", "2022-01-01 10:00:00", "antenne été"); old("ZZ1AA", "2023-01-01 10:00:00", ""); old("ZZ1AA", "2024-01-01 10:00:00", null); old("ZZ1AAB", "2025-01-01 10:00:00", "autre station");
                int a, du; AdifImport.Live(App.Log, adi("ZZ1AA", "100000", ""), out a, out du); check(a == 1 && got("ZZ1AA") == "antenne été", "FT8 : derniers commentaires vides sautés, le plus récent écrit est repris");
                AdifImport.Live(App.Log, adi("ZZ1AA", "110000", "nouveau"), out a, out du); check(got("ZZ1AA") == "nouveau", "FT8 : un commentaire déjà présent dans le contact est gardé");
                AdifImport.Live(App.Log, adi("ZZ2BB", "100000", ""), out a, out du); check(a == 1 && got("ZZ2BB") == "", "FT8 : premier contact avec une station, commentaire vide");
                string file = Path.Combine(tmp, "f.adi"); File.WriteAllText(file, adi("ZZ1AA", "120000", "")); AdifImport.Run(App.Log, file, null, out a, out du); check(a == 1 && got("ZZ1AA") == "", "import d'un fichier ADIF : commentaire laissé tel quel");
                Stopwatch wl = Stopwatch.StartNew(); App.Log.LastComment("HB9AAA"); info("reprise du commentaire : " + wl.Elapsed.TotalMilliseconds.ToString("0.0") + " ms");
            }
            finally
            {
                try { using (MySqlClient c = new MySqlClient("127.0.0.1", port, "root", pass, "mysql")) { c.Open(); c.Exec("SHUTDOWN"); } } catch { }
                for (int i = 0; i < 60 && Embedded.PortOpen(port); i++) Thread.Sleep(500); check(!Embedded.PortOpen(port), "serveur d'essai arrêté");
            }
        }
        static void Pump(int ms) { DateTime end = DateTime.UtcNow.AddMilliseconds(ms); while (DateTime.UtcNow < end) { Application.DoEvents(); Thread.Sleep(5); } }
        static void CopyDir(string s, string d) { Directory.CreateDirectory(d); foreach (string f in Directory.GetFiles(s)) File.Copy(f, Path.Combine(d, Path.GetFileName(f)), true); foreach (string x in Directory.GetDirectories(s)) CopyDir(x, Path.Combine(d, Path.GetFileName(x))); }
    }
}
