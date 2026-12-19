using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace HamRadioLink.Journal
{
    // Essai du journal (HRL_ONLY=journal) : un MariaDB intégré ISOLÉ (moteur copié dans le dossier d'essai, données vierges, port libre).
    // Aucune base réelle n'est touchée. Variable HRL_ENGINE = dossier d'un MariaDB installé dont on copie seulement bin et share.
    public static class JournalTest
    {
        public static void Run(Action<bool, string> check, Action<string> info, string tmp)
        {
            string src = Environment.GetEnvironmentVariable("HRL_ENGINE") ?? "";
            App.Init(); App.Cfg.Set("test.nosystem", true);
            check(Adif.FreqHz("14.074", "20m") == 14074000 && Adif.FreqHz("14074", "20m") == 14074000 && Adif.FreqHz("14074000", "20m") == 14074000 && Adif.FreqHz("14,074", "") == 14074000, "Journal : fréquence ADIF en MHz, kHz, Hz ou virgule décimale lue correctement (OPSLOG)");
            check(Adif.FreqHz("144.174", "2m") == 144174000 && Adif.FreqHz("7074", "") == 7074000 && Adif.FreqHz("10368.1", "3cm") == 10368100000L && Adif.FreqHz("abc", "") == -1, "Journal : fréquence ADIF : bande 2 m, kHz sans bande, 10 GHz (au-delà de 32 bits), valeur illisible");
            check(Adif.FreqHz("7061.000000", "40m") == 7061000 && Adif.FreqHz("145500.000000", "2m") == 145500000 && Adif.FreqHz("14257.000000", "20m") == 14257000, "Journal : fréquences OPSLOG en kHz (7061, 14257, 145500) lues en MHz");
            check(Adif.FreqHz("71007113.000000", "40m") == -2 && Adif.FreqHz("1424.000000", "20m") == -2 && Adif.FreqHz("71500.000000", "40m") == -2, "Journal : fréquences incompatibles avec la bande (71007113, 1424 en 20 m) écartées sans erreur");
            check(Embedded.SystemServer() == null, "Journal : un MariaDB déjà installé n'est pas vu (réglage d'essai)");
            check(!Embedded.EnginePresent, "Journal : moteur intégré absent au départ");
            if (!Directory.Exists(Path.Combine(src, "bin"))) { info("Journal : moteur d'essai introuvable (HRL_ENGINE) : essai de la base ignoré."); return; }
            foreach (string f in Embedded.EngineFiles) { string s = Path.Combine(src, "bin", f); if (File.Exists(s)) { Directory.CreateDirectory(Path.Combine(Embedded.EngineDir, "bin")); File.Copy(s, Embedded.Bin(f), true); } }
            if (!File.Exists(Embedded.Bin("mysqld.exe"))) File.Copy(Embedded.Bin("mariadbd.exe"), Embedded.Bin("mysqld.exe"));
            CopyDir(Path.Combine(src, "share"), Path.Combine(Embedded.EngineDir, "share"));
            check(Embedded.EnginePresent, "Journal : moteur intégré présent après copie");
            int port = Embedded.FreePort(3317); string pass = Embedded.RandomPassword();
            Embedded.InitData(pass); check(Embedded.DataReady, "Journal : données MariaDB intégrées créées");
            Embedded.Start(port, pass); check(Embedded.PortOpen(port), "Journal : serveur intégré démarré (port " + port + ")");
            info("Journal : version du moteur " + Embedded.InstalledVersion());
            App.Cfg.Set("db.mode", "embedded"); App.Cfg.Set("emb.port", port); App.Cfg.Set("emb.pass", pass); App.Cfg.Set("db.host", "127.0.0.1"); App.Cfg.Set("db.port", port); App.Cfg.Set("db.user", "root"); App.Cfg.Set("db.pass", pass);
            App.Cfg.Set("me.call", "F5TEST"); App.Cfg.Set("me.grid", "IN78TI");
            try
            {
                using (MySqlClient c = new MySqlClient("127.0.0.1", port, "root", pass, "mysql")) { c.Open(); LogSetup.EnsureTable(c, "hamradiolink", delegate(string s) { }); LogSetup.EnsureTable(c, "hamradiolink", delegate(string s) { }); }
                App.Logs = new List<LogRef> { new LogRef { Name = "F5TEST", Schema = "hamradiolink" } }; LogRef.SaveAll(App.Logs); App.CurrentLog = App.Logs[0]; App.ConnectDb();
                check(App.Log != null && App.Log.Count("") == 0, "Journal : base et table créées, vides");
                Qso q = new Qso(); q["COL_CALL"] = "DL1ABC"; q["COL_TIME_ON"] = "2026-11-18 10:00:00"; q["COL_FREQ"] = "7074000"; q["COL_MODE"] = "FT8"; q["COL_BAND"] = "40m"; q["COL_RST_SENT"] = "-10"; q["COL_RST_RCVD"] = "-12"; q["COL_COUNTRY"] = "Germany"; q["COL_COMMENT"] = "é à ç essai";
                App.Log.ApplyDefaults(q); int id = App.Log.Insert(q); check(id > 0 && App.Log.Count("") == 1, "Journal : un QSO enregistré");
                Qso b = App.Log.Get(id); check(b != null && b.S("COL_CALL") == "DL1ABC" && b.S("COL_COMMENT") == "é à ç essai", "Journal : QSO relu (accents conservés)");
                {   // Annuler / Refaire : modification puis suppression
                    Dictionary<int, Qso> bf = LogUndo.Snap(App.Log, new[] { id }); Qso ch = new Qso(); ch["COL_FREQ"] = "14074000"; App.Log.Update(id, ch); LogUndo.Record("t", App.Log, bf, new[] { id });
                    bool s1 = App.Log.Get(id).S("COL_FREQ") == "14074000"; LogUndo.Undo(); bool s2 = App.Log.Get(id).S("COL_FREQ") == "7074000"; LogUndo.Redo(); bool s3 = App.Log.Get(id).S("COL_FREQ") == "14074000";
                    LogUndo.Undo(); bf = LogUndo.Snap(App.Log, new[] { id }); App.Log.Delete(new[] { id }); LogUndo.Record("t", App.Log, bf, new[] { id }); bool s4 = App.Log.Get(id) == null;
                    LogUndo.Undo(); Qso rb = App.Log.Get(id); bool s5 = rb != null && rb.S("COL_CALL") == "DL1ABC" && rb.S("COL_COMMENT") == "é à ç essai" && App.Log.Count("") == 1;
                    check(s1 && s2 && s3 && s4 && s5 && LogUndo.CanRedo, "Annuler / Refaire : modification, suppression et rétablissement du contact (" + s1 + s2 + s3 + s4 + s5 + ")");
                }
                string adi = Path.Combine(tmp, "essai.adi"); File.WriteAllText(adi, "ADIF test\r\n<ADIF_VER:5>3.1.0 <EOH>\r\n<CALL:5>F6ABC <QSO_DATE:8>20261101 <TIME_ON:4>1230 <FREQ:5>14.07 <MODE:3>CW <BAND:3>20m <EOR>\r\n<CALL:5>F6ABD <QSO_DATE:8>20261102 <TIME_ON:4>0815 <FREQ:5>7.074 <MODE:3>FT8 <BAND:3>40m <EOR>\r\n");
                int a, du; AdifImport.Run(App.Log, adi, delegate(string s) { }, out a, out du); check(a == 2 && App.Log.Count("") == 3, "Journal : import ADIF (2 QSO ajoutés, total " + App.Log.Count("") + ")");
                AdifImport.Run(App.Log, adi, delegate(string s) { }, out a, out du); check(du == 2 && App.Log.Count("") == 3, "Journal : réimport ADIF : doublons ignorés (" + du + ")");
                string ex = Adif.Export(App.Log.Fetch("", "COL_PRIMARY_KEY ASC", 0, 100)); check(ex.Contains("DL1ABC") && ex.Contains("F6ABC") && ex.Contains("<EOH>"), "Journal : export ADIF");
                { List<Qso> cq = new List<Qso> { new Qso { { "COL_CALL", "F6TEST" }, { "COL_COMMENT", "texte-secret" }, { "COL_NOTES", "note-ok" } } }; bool sv = App.Cfg.GetBool("online.nocomment", false);
                  App.Cfg.Set("online.nocomment", "0"); string e0 = Online.ExportOnline(cq); App.Cfg.Set("online.nocomment", "1"); string e1 = Online.ExportOnline(cq); App.Cfg.Set("online.nocomment", sv ? "1" : "0");
                  check(e0.Contains("<COMMENT:12>texte-secret") && !e1.Contains("COMMENT") && !e1.Contains("texte-secret") && e1.Contains("note-ok") && e1.Contains("F6TEST"), "Envois en ligne : commentaire transmis par défaut, absent quand « Ne pas transmettre les commentaires » est coché"); }
                check(App.Log.Count(PeerLog.QuickWhere("F6AB")) == 2, "Journal : recherche rapide");
                {   // Sauvegarde sans mysqldump (2.15) : le moteur d'essai n'a pas mariadb-dump ; fichier .sql écrit par HamRadioLink puis restauré dans une autre base
                    App.Cfg.Set("bak.dir", Path.Combine(tmp, "sauv")); bool okb; string mb = DbBackup.One(App.Logs[0], out okb, false); info("Sauvegarde : " + mb);
                    string[] sq = Directory.Exists(Path.Combine(tmp, "sauv")) ? Directory.GetFiles(Path.Combine(tmp, "sauv"), "*.sql") : new string[0];
                    string body = sq.Length == 1 ? File.ReadAllText(sq[0], Encoding.UTF8) : "";
                    check(DbBackup.FindDump() == null && okb && sq.Length == 1 && body.Contains("CREATE TABLE") && body.Contains("DL1ABC") && body.Contains("F6ABC") && body.Contains("é à ç essai"), "Sauvegarde sans mysqldump : fichier .sql écrit par HamRadioLink (" + (sq.Length == 1 ? new FileInfo(sq[0]).Length + " octets" : "absent") + ")");
                    using (MySqlClient c2 = new MySqlClient("127.0.0.1", port, "root", pass, "mysql")) { c2.Open(); c2.Exec("CREATE DATABASE IF NOT EXISTS hrlrestore"); }
                    LogRef lr = new LogRef { Name = "RESTORE", Schema = "hrlrestore" }; bool okr = false; string mr = sq.Length == 1 ? DbBackup.Restore(lr, sq[0], out okr) : "pas de fichier"; info("Restauration : " + mr);
                    long nr = -1; using (MySqlClient c3 = new MySqlClient("127.0.0.1", port, "root", pass, "hrlrestore")) { c3.Open(); string cnt = c3.Scalar("SELECT COUNT(*) FROM `" + c3.Scalar("SHOW TABLES") + "`"); long.TryParse(cnt, out nr); }
                    check(okr && nr == App.Log.Count(""), "Sauvegarde sans mysqldump : restaurée dans une autre base, " + nr + " QSO retrouvés");
                }
                {   // Fermeture pendant une sauvegarde (2.17) : le programme attend la fin, avec l'encart, et le fichier .sql est complet
                    string bdir = Path.Combine(tmp, "sauv-fermeture"); App.Cfg.Set("bak.dir", bdir); App.Cfg.Set("bak.auto", "0");
                    using (MySqlClient cb = new MySqlClient("127.0.0.1", port, "root", pass, "hamradiolink")) { cb.Open(); cb.Exec("CREATE TABLE bigt (id INT PRIMARY KEY, txt VARCHAR(250))"); cb.Exec("INSERT INTO bigt SELECT seq, REPEAT('x', 200) FROM seq_1_to_600000"); }
                    bool seen = false; string shot = Path.Combine(Environment.GetEnvironmentVariable("HRL_SHOTS") ?? Path.Combine(tmp, "journal-shots"), "sauvegarde-en-cours.png"); Directory.CreateDirectory(Path.GetDirectoryName(shot));
                    System.Windows.Forms.Timer tq = new System.Windows.Forms.Timer { Interval = 300 };
                    tq.Tick += delegate { if (seen) return; foreach (Form of in Application.OpenForms) { foreach (Control ct in of.Controls) { if (ct is Label && ct.Text.StartsWith("Sauvegarde en cours")) { seen = true; try { Snap(of, shot); } catch { } } } } };
                    bool okq = false; string mq = ""; Thread bt = new Thread(() => { mq = DbBackup.One(App.Logs[0], out okq, false); }) { IsBackground = true }; bt.Start();
                    int w0 = 0; while (!Directory.Exists(bdir) && w0++ < 200) Thread.Sleep(10);   // la sauvegarde est lancée
                    tq.Start(); DateTime t0 = DateTime.Now; DbBackup.OnQuit(); double sec = (DateTime.Now - t0).TotalSeconds; tq.Stop(); tq.Dispose();
                    string[] sf = Directory.Exists(bdir) ? Directory.GetFiles(bdir, "*.sql") : new string[0]; string tail = ""; long sz = 0; if (sf.Length == 1) { sz = new FileInfo(sf[0]).Length; byte[] bb = File.ReadAllBytes(sf[0]); tail = Encoding.UTF8.GetString(bb, Math.Max(0, bb.Length - 120), Math.Min(120, bb.Length)); }
                    info("Fermeture pendant sauvegarde : attente " + sec.ToString("0.0") + " s, fichier " + (sz / 1024) + " Ko, encart vu = " + seen + ", " + mq);
                    check(!bt.IsAlive && okq && sf.Length == 1 && tail.Contains("SET UNIQUE_CHECKS=1;") && seen && sec > 0.3, "Fermeture pendant une sauvegarde : le programme attend la fin, encart affiché, fichier .sql complet (" + sec.ToString("0.0") + " s)");
                    using (MySqlClient cb = new MySqlClient("127.0.0.1", port, "root", pass, "hamradiolink")) { cb.Open(); cb.Exec("DROP TABLE bigt"); }
                    DateTime t1 = DateTime.Now; DbBackup.OnQuit(); check((DateTime.Now - t1).TotalSeconds < 1, "Fermeture sans sauvegarde en cours : aucun délai, aucun encart");
                }
                // fenêtres : construction hors écran, photographie
                string dir = Environment.GetEnvironmentVariable("HRL_SHOTS") ?? Path.Combine(tmp, "journal-shots"); Directory.CreateDirectory(dir);
                using (LogbookForm lb = new LogbookForm())
                {
                    lb.StartPosition = FormStartPosition.Manual; lb.Location = new Point(-3000, 0); lb.Show(); Pump(1500); Snap(lb, Path.Combine(dir, "journal.png"));
                    DataGridView g = (DataGridView)typeof(LogbookForm).GetField("grid", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(lb); check(g.RowCount == 3, "Journal : la liste affiche 3 QSO (" + g.RowCount + ")");
                    {
                        bool bgDone = false; long bgCount = -1; MethodInfo uc = typeof(LogbookForm).GetMethod("UpdateChunked", BindingFlags.NonPublic | BindingFlags.Static);
                        Bg.Run(lb, "Essai traitement", (lg, dbx, say, canc) => { say("en cours", 50); bgCount = lg.Count(""); uc.Invoke(null, new object[] { dbx, lg, "COL_COMMENT='essai-bg'", "COL_CALL='F6ABC'", canc, say }); return "ok"; }, () => { bgDone = true; });
                        for (int w = 0; w < 50 && !bgDone; w++) Pump(100); Pump(200);
                        check(bgDone && bgCount == 3 && App.Log.Count("COL_COMMENT='essai-bg'") == 1, "Traitement long : exécuté sur un autre fil avec sa propre connexion, modification par paquets (" + bgCount + " QSO vus)");
                        List<Form> bgf = new List<Form>(); foreach (Form bf in Application.OpenForms) if (bf is BgTaskForm) bgf.Add(bf); foreach (Form bf in bgf) bf.Dispose();
                    }
                    g.CurrentCell = g[0, 2]; typeof(LogbookForm).GetMethod("ReloadKeep", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(lb, null); Pump(200);
                    check(g.RowCount == 3 && g.CurrentCell != null && g.CurrentCell.RowIndex == 2, "Journal : après un envoi, la liste garde sa position (ligne 3 toujours courante)");
                    MethodInfo add = typeof(LogbookForm).GetMethod("AddQso", BindingFlags.NonPublic | BindingFlags.Instance); add.Invoke(lb, null); Pump(800);
                    DxCluster.RaiseSpotClicked(new Spot { Call = "DL9XYZ", Khz = 14074 }); Pump(400);
                    foreach (Form f in Application.OpenForms) if (f is QsoForm) { TextBox tc = (TextBox)typeof(QsoForm).GetField("tCall", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(f); check(tc.Text == "DL9XYZ", "Cluster : un clic sur un indicatif remplit la fenêtre Ajouter ouverte"); f.Location = new Point(-3000, 100); Snap(f, Path.Combine(dir, "qso.png")); f.Close(); break; }
                    for (int ti = 0; ti < Theme.All.Count; ti++)
                    {
                        Theme.Set(ti); Skin.ApplyAll(); Pump(400); Snap(lb, Path.Combine(dir, "theme-" + ti + "-journal.png"));
                        add.Invoke(lb, null); Pump(500); Skin.ApplyAll(); Pump(300);
                        foreach (Form f in Application.OpenForms) if (f is QsoForm) { f.Location = new Point(-3000, 100); Snap(f, Path.Combine(dir, "theme-" + ti + "-qso.png")); f.Close(); break; }
                    }
                    Theme.Set(1); int orig = Theme.All[1].Back; Theme.SetColor(1, false, 0, 0x112233); bool saved = App.Cfg.Get(Theme.Key(1, false, 0), "") == "112233" && Theme.Get("lb.back").ToArgb() == Theme.C(0x112233).ToArgb();
                    using (ColorsForm cf = new ColorsForm()) { cf.StartPosition = FormStartPosition.Manual; cf.Location = new Point(-3000, 0); cf.Show(); Skin.ApplyAll(); Pump(400); Snap(cf, Path.Combine(dir, "couleurs.png")); cf.Close(); }
                    using (ColorPicker cp = new ColorPicker("Fond des fenêtres", Theme.C(0x20C997))) { cp.StartPosition = FormStartPosition.Manual; cp.Location = new Point(-3000, 0); cp.Show(); Skin.ApplyAll(); Pump(400); Snap(cp, Path.Combine(dir, "selecteur.png")); cp.Close(); }
                    Theme.ResetTheme(1); check(saved && Theme.All[1].Back == orig && App.Cfg.Get(Theme.Key(1, false, 0), "") == "", "Couleurs du thème : personnalisée, mémorisée par thème, puis rétablie");
                    Theme.Set(0); Skin.ApplyAll(); check(Theme.All.Count >= 40, "Thèmes : " + Theme.All.Count + " thèmes disponibles, appliqués aux fenêtres sans erreur");
                {   // Thèmes 1.14 : tri par luminosité, création, export, import, suppression
                    bool sorted = true; for (int ti = 1; ti < Theme.All.Count; ti++) if (Theme.All[ti].Custom == false && Theme.All[ti - 1].Custom == false && (0.299 * ((Theme.All[ti].Back >> 16) & 255) + 0.587 * ((Theme.All[ti].Back >> 8) & 255) + 0.114 * (Theme.All[ti].Back & 255)) - 0.001 > (0.299 * ((Theme.All[ti - 1].Back >> 16) & 255) + 0.587 * ((Theme.All[ti - 1].Back >> 8) & 255) + 0.114 * (Theme.All[ti - 1].Back & 255))) sorted = false;
                    int n0 = Theme.All.Count; Theme.Set(Theme.IdxOf(1)); int tsrc = Theme.Index; int o1 = Theme.Cur.Back; Theme.SetColor(tsrc, false, 0, 0x123456);
                    int tnew = Theme.CreateFromCurrent("Essai thème 1.14"); bool created = Theme.All.Count == n0 + 1 && Theme.Cur.Custom && Theme.Cur.Back == 0x123456 && Theme.All[tsrc].Back == o1 && File.Exists(Theme.Cur.File);
                    string texp = Path.Combine(dir, "essai.hrltheme"); Theme.Export(texp); string oldFile = Theme.Cur.File; Theme.DeleteCurrent(); bool deleted = Theme.All.Count == n0 && !File.Exists(oldFile);
                    int ni = Theme.ImportFile(texp); bool imported = Theme.All.Count == n0 + 1 && Theme.All[ni].Back == 0x123456 && Theme.All[ni].Name == "essai"; Theme.DeleteCurrent();
                    check(sorted && created && deleted && imported && Theme.All.Count == n0 && Theme.All.Count >= 115, "Thèmes : triés par luminosité, créer / exporter / importer / supprimer un thème perso (" + Theme.All.Count + " thèmes)");
                    Theme.Set(Theme.IdxOf(0));
                }
                {   // Rotor 1.14 : décodage des réponses, trame SPID, dialogue avec un faux serveur de rotor réseau
                    double ra; bool pd = Rotor.ParseDigits("+0123\r", out ra) && ra == 123 && Rotor.ParseDigits("AZ=045", out ra) && ra == 45 && !Rotor.ParseDigits("+0999", out ra);
                    byte[] sf = Rotor.SpidFrame(90); bool spf = sf.Length == 13 && sf[0] == 0x57 && sf[1] == (byte)'0' && sf[2] == (byte)'4' && sf[3] == (byte)'5' && sf[4] == (byte)'0' && sf[11] == 0x2F && sf[12] == 0x20;
                    byte[] sr = { 0x58, 0, 4, 5, 0, 1, 0, 3, 6, 0, 1, 0x20 }; bool spd = Rotor.SpidDecode(sr, out ra) && Math.Abs(ra - 90) < 0.01;
                    System.Net.Sockets.TcpListener tl = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0); tl.Start(); int tp = ((System.Net.IPEndPoint)tl.LocalEndpoint).Port; string got = "0";
                    System.Threading.Thread th = new System.Threading.Thread(() =>
                    {
                        try { using (System.Net.Sockets.TcpClient c = tl.AcceptTcpClient()) using (StreamReader rd = new StreamReader(c.GetStream())) using (StreamWriter wr = new StreamWriter(c.GetStream()) { AutoFlush = true, NewLine = "\n" })
                            { string ln; while ((ln = rd.ReadLine()) != null) { if (ln.StartsWith("P ")) { got = ln.Split(' ')[1]; wr.WriteLine("RPRT 0"); } else if (ln == "p") { wr.WriteLine(got); wr.WriteLine("0.0"); } } } } catch { }
                    }); th.IsBackground = true; th.Start();
                    App.Cfg.Set("rotor.model", "Réseau Serveur de rotor (TCP)"); App.Cfg.Set("rotor.host", "127.0.0.1"); App.Cfg.Set("rotor.tport", tp.ToString());
                    double rb = -1; bool net = false; try { Rotor.GotoSync(123.4); net = Rotor.ReadSync(out rb) && Math.Abs(rb - 123.4) < 0.01; } catch { }
                    bool offOk = false; try { Rotor.SetOffset(10); Rotor.GotoSync(100); double r2; offOk = Rotor.ReadSync(out r2) && Math.Abs(r2 - 100) < 0.01 && got == "90.0"; } catch { } Rotor.SetOffset(0); net = net && offOk; Rotor.Disconnect(); tl.Stop(); App.Cfg.Set("rotor.model", "");
                    check(pd && spf && spd && net && Rotor.Models.Count >= 40, "Rotor : réponses décodées, trame SPID, commande, lecture et étalonnage par un faux serveur réseau (" + Rotor.Models.Count + " modèles)");
                    using (RotorForm rf = new RotorForm(null)) { rf.StartPosition = FormStartPosition.Manual; rf.Location = new Point(-3000, 0); rf.Show(); Skin.ApplyAll(); Pump(300); Snap(rf, Path.Combine(dir, "rotor.png")); rf.Close(); }
                    using (CalibForm cf2 = new CalibForm()) { cf2.StartPosition = FormStartPosition.Manual; cf2.Location = new Point(-3000, 0); cf2.Show(); Skin.ApplyAll(); Pump(300); Snap(cf2, Path.Combine(dir, "etalonnage.png")); cf2.Close(); }
                }
                {   // Langues du journal : chaque langue traduit, le français reste le texte d'origine
                    int ok = 0; string frT = "Fichiers ADIF à importer"; foreach (string lc in Tr.Codes) { Tr.Code = lc; string t = Tr.T(frT); if (lc == "fr" ? t == frT : (t != frT && t.Length > 3 && Tr.T("  Annuler ") .Trim().Length > 0)) ok++; }
                    Tr.Code = "fr"; check(ok == Tr.Codes.Length && Tr.T(frT) == frT, "Langues du journal : " + ok + " / " + Tr.Codes.Length + " langues traduisent, le français reste par défaut");
                }
                    lb.Close();
                }
                using (DbForm f = new DbForm())
                {
                    f.StartPosition = FormStartPosition.Manual; f.Location = new Point(-3000, 0); f.Show(); Pump(4000); Snap(f, Path.Combine(dir, "base.png"));
                    string rep = ((TextBox)typeof(DbForm).GetField("report", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(f)).Text; info("Journal : essais de la fenêtre Base :\r\n" + rep);
                    check(rep.Contains("4. Connexion : réussie") && rep.Contains("6. Table du journal : présente — 3 QSO") && rep.Contains("Tout est prêt"), "Journal : les essais de la fenêtre Base voient la base et ses 3 QSO");
                    f.Close();
                }
                using (EngineForm f = new EngineForm()) { f.StartPosition = FormStartPosition.Manual; f.Location = new Point(-3000, 0); f.Show(); Pump(500); Snap(f, Path.Combine(dir, "moteur.png")); f.Close(); }
                using (SetupForm f = new SetupForm(true))
                {
                    f.StartPosition = FormStartPosition.Manual; f.Location = new Point(-3000, 0); f.Show(); Pump(500); Snap(f, Path.Combine(dir, "assistant-1.png"));
                    MethodInfo sh = typeof(SetupForm).GetMethod("Show", BindingFlags.NonPublic | BindingFlags.Instance, null, new[] { typeof(int) }, null); sh.Invoke(f, new object[] { 2 }); Pump(500); Snap(f, Path.Combine(dir, "assistant-3.png")); f.Close();
                }
                // l'assistant de bout en bout : aucun journal d'un autre logiciel ici (essai isolé), un fichier ADIF devient un nouvel onglet
                App.Cfg.Set("test.adif", adi); App.Cfg.Set("test.peerport", 1);
                using (SetupForm f = new SetupForm(true))
                {
                    f.StartPosition = FormStartPosition.Manual; f.Location = new Point(-3000, 0); bool done = f.AutoRun("empty"); check(done, "Assistant : installation terminée (nouvel onglet depuis un fichier ADIF)"); f.Close();
                }
                check(App.Log != null && App.Log.Count("") == 2 && App.Logs.Count >= 1 && App.CurrentLog.Name == "Import test", "Assistant : l'onglet « Import test » contient les 2 QSO du fichier ADIF");
                // réception WSJT-X : un paquet UDP « Logged ADIF » (type 12) devient un QSO du journal courant
                int up = Embedded.FreePort(23237); int un = Embedded.FreePort(up + 1); HamRadioLink.Cfg.Set("jn.port.wsjt", up.ToString()); HamRadioLink.Cfg.Set("jn.port.n1mm", un.ToString()); HamRadioLink.Cfg.Set("jn.port.adif", "0");
                WsjtListener.Disabled = false; WsjtListener.Start(); check(WsjtListener.Open.Contains(up) && WsjtListener.Open.Contains(un), "WSJT-X : écoute UDP sur les ports " + up + " et " + un + " " + WsjtListener.Error);
                List<byte> pk = new List<byte>(); Action<uint> w32 = delegate(uint v) { pk.Add((byte)(v >> 24)); pk.Add((byte)(v >> 16)); pk.Add((byte)(v >> 8)); pk.Add((byte)v); };
                w32(0xadbccbda); w32(3); w32(12); byte[] idb = Encoding.UTF8.GetBytes("WSJT-X"); w32((uint)idb.Length); pk.AddRange(idb);
                byte[] ab = Encoding.UTF8.GetBytes("\n<adif_ver:5>3.1.0\n<programid:6>WSJT-X\n<EOH>\n<call:6>DL9XYZ <gridsquare:4>JO62 <mode:3>FT8 <rst_sent:3>-05 <rst_rcvd:3>-07 <qso_date:8>20261118 <time_on:6>153000 <band:3>20m <freq:9>14.074000 <station_callsign:6>F5TEST <EOR>\n"); w32((uint)ab.Length); pk.AddRange(ab);
                using (System.Net.Sockets.UdpClient uc = new System.Net.Sockets.UdpClient()) uc.Send(pk.ToArray(), pk.Count, "127.0.0.1", up);
                Pump(1500); check(App.Log.Count("COL_CALL='DL9XYZ'") == 1, "WSJT-X : le QSO reçu en UDP est dans le journal");
                string nx = "<?xml version=\"1.0\"?><contactinfo><app>WSJT-X</app><call>OK1ABC</call><timestamp>2026-11-18 16:10:00</timestamp><mycall>F5TEST</mycall><rxfreq>1407400</rxfreq><txfreq>1407400</txfreq><mode>FT8</mode><gridsquare>JN79</gridsquare><snt>-03</snt><rcv>-11</rcv></contactinfo>";
                using (System.Net.Sockets.UdpClient uc = new System.Net.Sockets.UdpClient()) { byte[] nb = Encoding.UTF8.GetBytes(nx); uc.Send(nb, nb.Length, "127.0.0.1", un); }
                Pump(1500); check(App.Log.Count("COL_CALL='OK1ABC' AND COL_BAND='20m'") == 1, "N1MM : le QSO reçu en XML est dans le journal (bande déduite de la fréquence)");
                List<Qso> dq = App.Log.Fetch("COL_CALL='DL9XYZ'", "COL_PRIMARY_KEY", 0, 1); double dkm; double.TryParse(dq.Count > 0 ? dq[0].S("COL_DISTANCE") : "", System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out dkm);
                check(dkm > 1250 && dkm < 1380, "Distance IN78TI -> JO62 calculée à la réception (" + dkm + " km)");
                typeof(DxCluster).GetMethod("Line", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { "DX de F5ABC:    14074.0  DL1XX        FT8 -10 dB                   1530Z JO62" });
                check(DxCluster.Spots.Count == 1 && DxCluster.Spots[0].Call == "DL1XX" && DxCluster.Spots[0].Band == "20m" && DxCluster.Frames.Count == 1, "DX Cluster : trame lue, spot DL1XX sur 20m");
                List<DxCluster.AlertLine> al = new List<DxCluster.AlertLine> { new DxCluster.AlertLine { Op = "ou", Text = "dl1" }, new DxCluster.AlertLine { Op = "et", Text = "ft8" } };
                List<DxCluster.AlertLine> al2 = new List<DxCluster.AlertLine> { new DxCluster.AlertLine { Op = "ou", Text = "dl1" }, new DxCluster.AlertLine { Op = "et", Text = "cw" } };
                check(DxCluster.Matches(DxCluster.Spots[0], al) && !DxCluster.Matches(DxCluster.Spots[0], al2), "Alertes : « dl1 et ft8 » correspond, « dl1 et cw » non");
                using (Form f = new Form { ClientSize = new Size(220, 420), StartPosition = FormStartPosition.Manual, Location = new Point(-3000, 0) }) { f.Controls.Add(new ClusterStrip()); f.Show(); Pump(900); Snap(f, Path.Combine(dir, "cluster.png")); f.Close(); }
                using (Form f = new Form { ClientSize = new Size(700, 150), StartPosition = FormStartPosition.Manual, Location = new Point(-3000, 0) }) { f.Controls.Add(new ClusterFrames()); f.Show(); Pump(600); Snap(f, Path.Combine(dir, "frames.png")); f.Close(); }
                using (AwardsForm f = new AwardsForm()) { f.StartPosition = FormStartPosition.Manual; f.Location = new Point(-3000, 0); f.Show(); Pump(500); Snap(f, Path.Combine(dir, "diplomes.png")); check(f.Controls.Count > 0 && ((TabControl)f.Controls[0]).TabPages.Count == 5, "Suivi des diplômes : 5 onglets (DXCC, WAZ, WAC, WAS, IOTA) construits sans erreur"); f.Close(); }
                {
                    List<Qso> ql = App.Log.Fetch("", "COL_PRIMARY_KEY ASC", 0, 100);
                    bool aRun = false, overlap = false; SendSvc sa = new SendSvc { Name = "Service A", Batch = 2, Fn = delegate(List<Qso> p) { aRun = true; System.Threading.Thread.Sleep(120); aRun = false; return "A : " + p.Count + " envoyés"; } };
                    int restN = -1; SendSvc sb2 = new SendSvc { Name = "Service B (erreur simulée)", Batch = 2, Fn = delegate(List<Qso> p) { System.Threading.Thread.Sleep(40); overlap = aRun; throw new Exception("refus simulé"); }, OnFail = delegate(SendSvc sx, string em, List<Qso> rest) { restN = rest.Count; } };
                    bool fin = false; SendAllForm sf = new SendAllForm(new List<SendSvc> { sa, sb2 }, ql) { StartPosition = FormStartPosition.Manual, Location = new Point(-3000, 0) }; sf.Finished = delegate(List<SendSvc> d) { fin = true; };
                    sf.Show(); sf.Start(); for (int w = 0; w < 40 && !fin; w++) Pump(200); Pump(300); Skin.ApplyAll(); Snap(sf, Path.Combine(dir, "envoi.png"));
                    int rc; string big = Online.RunTqsl("cmd.exe", "/c for /l %i in (1,1,4000) do @echo ligne %i de sortie volumineuse", 30000, out rc);
                    check(rc == 0 && big.Length > 60000, "Lancement de TQSL : sortie volumineuse lue sans blocage (" + big.Length + " caractères)");
                    int cl0 = ql[0].Id; bool before = ClubLogState.IsSent(cl0); ClubLogState.Mark(new[] { cl0 }); check(!before && ClubLogState.IsSent(cl0), "Club Log : état « envoyé » mémorisé localement (sans toucher à la table du journal)"); bool q0 = QrzState.IsSent(cl0); QrzState.Mark(new[] { cl0 }); check(!q0 && QrzState.IsSent(cl0) && !SentState.IsSent("autre", cl0), "QRZ.com : état « envoyé » mémorisé localement, séparé de Club Log"); SentState.Unmark("qrz", new[] { cl0 }); check(!QrzState.IsSent(cl0) && ClubLogState.IsSent(cl0), "Marquer « non envoyé » : QRZ.com retiré, Club Log inchangé");
                    check(fin && sa.Done.Count == ql.Count && sb2.Failed && sb2.Done.Count == 0 && restN == ql.Count, "Envoi aux logs en ligne : fenêtre non bloquante, service A complet, service B arrêté sur erreur avec la liste des QSO restants (repli QRZ)"); check(overlap, "Envoi aux logs en ligne : les services partent en même temps (B démarre pendant que A envoie)"); sf.Close();
                    {   // 2.23 : un nouvel envoi pendant qu'un autre tourne est ajouté à la fenêtre ouverte
                        int nd = 0, ne = 0; SendSvc sc = new SendSvc { Key = "tc", Name = "Service C (lent)", Batch = 1, Fn = delegate(List<Qso> p) { System.Threading.Thread.Sleep(400); return "C : " + p.Count; } };
                        SendSvc sd = new SendSvc { Key = "td", Name = "Service D (rapide)", Batch = 5, Fn = delegate(List<Qso> p) { nd += p.Count; return "D : " + p.Count; } };
                        bool fin2 = false; SendAllForm sj = new SendAllForm(new List<SendSvc> { sc, sd }, ql) { StartPosition = FormStartPosition.Manual, Location = new Point(-3000, 0) }; sj.Finished = delegate(List<SendSvc> d) { fin2 = true; };
                        int h0 = sj.Height; sj.Show(); sj.Start(); for (int w = 0; w < 40 && sd.Done.Count < ql.Count; w++) Pump(100);
                        bool cStill = sc.Done.Count < ql.Count;   // D est fini, C tourne encore
                        SendSvc sd2 = new SendSvc { Key = "td", Name = "Service D (rapide)", Batch = 5, Fn = null }; SendSvc se = new SendSvc { Key = "te", Name = "Service E (ajouté)", Batch = 5, Fn = delegate(List<Qso> p) { ne += p.Count; return "E : " + p.Count; } };
                        bool joined = SendAllForm.TryJoin(new List<SendSvc> { sd2, se }, ql);
                        for (int w = 0; w < 60 && !fin2; w++) Pump(200); Pump(300); Snap(sj, Path.Combine(dir, "envoi-ajout.png"));
                        check(cStill && joined && fin2 && sc.Done.Count == ql.Count && nd == 2 * ql.Count && ne == ql.Count && sj.Height > h0, "Envoi en cours + nouvel envoi : service D déjà terminé repart avec les nouveaux QSO (" + nd + "), service E ajouté à la fenêtre, C non perturbé");
                        check(!SendAllForm.TryJoin(new List<SendSvc> { sd2 }, ql), "Envoi terminé : un nouvel envoi n'est plus ajouté (nouvelle fenêtre)"); sj.Close();
                    }
                }
                using (AlertForm f = new AlertForm()) { f.StartPosition = FormStartPosition.Manual; f.Location = new Point(-3000, 0); f.Show(); Pump(300); Snap(f, Path.Combine(dir, "alertes.png")); f.Close(); }
                using (PortsForm f = new PortsForm()) { f.StartPosition = FormStartPosition.Manual; f.Location = new Point(-3000, 0); f.Show(); Pump(300); Snap(f, Path.Combine(dir, "ports.png")); f.Close(); }
                using (OptionsDlg f = new OptionsDlg(null, delegate { return 0; })) { f.StartPosition = FormStartPosition.Manual; f.Location = new Point(-3000, 0); f.Show(); typeof(OptionsDlg).GetMethod("PortsPage", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(f, null); Pump(300); Snap(f, Path.Combine(dir, "ports-param.png")); f.Close(); }
                WsjtListener.Stop();
                info("Journal : photos dans " + dir);
            }
            finally { App.Shutdown(); check(!Embedded.PortOpen(port), "Journal : serveur intégré arrêté proprement"); }
        }

        static void Pump(int ms) { DateTime end = DateTime.UtcNow.AddMilliseconds(ms); while (DateTime.UtcNow < end) { Application.DoEvents(); Thread.Sleep(30); } }
        static void Snap(Form f, string path) { try { using (Bitmap b = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(b, new Rectangle(0, 0, f.Width, f.Height)); b.Save(path); } } catch { } }
        static void CopyDir(string s, string d) { Directory.CreateDirectory(d); foreach (string f in Directory.GetFiles(s)) File.Copy(f, Path.Combine(d, Path.GetFileName(f)), true); foreach (string x in Directory.GetDirectories(s)) CopyDir(x, Path.Combine(d, Path.GetFileName(x))); }
    }
}
