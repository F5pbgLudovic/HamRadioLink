using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace HamRadioLink.Journal
{
    // Essais du journal sur une vraie base, isolée (HRL_ONLY=jbase, HRL_PART=a à e, HRL_ENGINE = dossier d'un MariaDB installé) :
    // a = import, export, doublons, liste ; b = envois ; c = base coupée puis revenue ; d = sauvegarde et restauration ; e = fiche de contact, ouverture d'une base, rotor.
    // Serveur temporaire (moteur copié, port libre), contacts inventés, services et messages simulés, fenêtres sur un bureau Windows à part : rien ne s'affiche et rien ne part sur Internet.
    public static class BaseTest
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr CreateDesktop(string name, IntPtr dev, IntPtr mode, int flags, uint access, IntPtr sa);
        [DllImport("user32.dll", SetLastError = true)] static extern bool SetThreadDesktop(IntPtr h);

        static Action<bool, string> check; static Action<string> info; static string tmp, pass, host = "127.0.0.1"; static int port;
        static readonly List<string> said = new List<string>(); static DialogResult answer = DialogResult.Yes; static Win w; static LogRef A, B;

        sealed class Win : LogbookForm { protected override bool ShowWithoutActivation { get { return true; } } }

        public static void Run(Action<bool, string> c, Action<string> i, string t)
        {
            check = c; if (Environment.GetEnvironmentVariable("HRL_TOUT") == "1") check = delegate(bool good, string text) { if (good) i("ok : " + text); c(good, text); }; info = i; tmp = t; string src = Environment.GetEnvironmentVariable("HRL_ENGINE") ?? "", part = Environment.GetEnvironmentVariable("HRL_PART") ?? "a";
            if (!Directory.Exists(Path.Combine(src, "bin"))) { info("moteur d'essai introuvable (HRL_ENGINE)"); return; }
            string dir = Path.Combine(HamRadioLink.Cfg.Dir, "journal"); Directory.CreateDirectory(dir); File.WriteAllLines(Path.Combine(dir, "cty.csv"), Cty, new UTF8Encoding(false));      // table des pays réduite, écrite avant App.Init : rien n'est téléchargé
            App.OffScreen = true; App.Init(); App.Cfg.Set("test.nosystem", true); App.Cfg.Set("cl.auto", "0"); App.Cfg.Set("cl.strip", "0"); App.Cfg.Set("cl.frames", "0"); App.Cfg.Set("setup.done", true);
            Engine(src); int shift; int.TryParse(Environment.GetEnvironmentVariable("HRL_PORT"), out shift); port = Embedded.FreePort(3417 + part[0] % 16 * 10 + shift); pass = Embedded.RandomPassword(); Embedded.InitData(pass); Embedded.Start(port, pass);
            App.Cfg.Set("db.mode", "external"); App.Cfg.Set("db.host", host); App.Cfg.Set("db.port", port); App.Cfg.Set("db.user", "root"); App.Cfg.Set("db.pass", pass); App.Cfg.Set("me.call", "F5TEST"); App.Cfg.Set("me.grid", "IN78TI");
            using (MySqlClient db = Sql()) { LogSetup.EnsureTable(db, "essai_a", Nothing); LogSetup.EnsureTable(db, "essai_b", Nothing); }
            A = new LogRef { Name = "ESSAI A", Schema = "essai_a" }; B = new LogRef { Name = "ESSAI B", Schema = "essai_b" }; App.Logs = new List<LogRef> { A, B }; LogRef.SaveAll(App.Logs); App.CurrentLog = A;
            HamRadioLink.MessageBox.Fake = delegate(string text, string cap, MessageBoxButtons b) { lock (said) said.Add(text); return b == MessageBoxButtons.OK ? DialogResult.OK : answer; };
            Online.Fake = delegate(string m, string u, string body, out int code) { throw new NetDown("aucun service pendant cet essai"); };
            Thread th = new Thread(delegate()
            {
                IntPtr d = CreateDesktop(Environment.GetEnvironmentVariable("HRL_BUREAU") ?? "HamRadioLink-essai-" + System.Diagnostics.Process.GetCurrentProcess().Id, IntPtr.Zero, IntPtr.Zero, 0, 0x10000000, IntPtr.Zero); if (d == IntPtr.Zero || !SetThreadDesktop(d)) { check(false, "bureau à part impossible, erreur " + Marshal.GetLastWin32Error()); return; }
                Form start = new Form(); IntPtr hd = start.Handle;
                start.BeginInvoke(new Action(delegate
                {
                    try
                    {
                        string lg = Environment.GetEnvironmentVariable("HRL_LANG"); if (!string.IsNullOrEmpty(lg)) Tr.Code = lg;
                        App.ConnectDb(); w = new Win { StartPosition = FormStartPosition.Manual }; w.Show(); Pump(200);
                        switch (part) { case "a": PartA(); break; case "b": PartB(); break; case "c": PartC(); break; case "d": PartD(); break; case "e": PartE(); break; case "f": PartF(); break; case "g": PartG(); break; case "v": PartV(); break; case "w": PartW(); break; }
                    }
                    catch (Exception ex) { check(false, "essai arrêté : " + Inner(ex)); }
                    finally { try { w.Close(); } catch { } Application.ExitThread(); }
                }));
                Application.Run();
            }) { IsBackground = true, Name = "essai-journal" };
            th.SetApartmentState(ApartmentState.STA); th.Start(); if (!th.Join(420000)) check(false, "essai trop long");
            try { Inbox.Stop(); } catch { } HamRadioLink.MessageBox.Fake = null; Online.Fake = null;
            foreach (string m in said) info("message : " + m.Replace("\r\n", " / ").Replace("\n", " / "));
            try { if (App.Db != null) App.Db.Dispose(); } catch { } Embedded.Held = true;
            try { using (MySqlClient db = Sql()) db.Exec("SHUTDOWN"); } catch { }
            for (int k = 0; k < 60 && Embedded.PortOpen(port); k++) Thread.Sleep(500); check(!Embedded.PortOpen(port), "serveur d'essai arrêté");
        }

        // ---------------- outils ----------------
        static readonly string[] Cty =
        {
            "F,France,227,EU,14,27,46.00,-2.00,-1.0,F TH TM TO;", "HB,Switzerland,287,EU,14,28,46.87,-8.12,-1.0,HB HE;", "JA,Japan,339,AS,25,45,36.40,-138.38,-9.0,JA JE JF JH JR 7K;",
            "K,United States,291,NA,5,8,37.53,91.67,5.0,K N W AA;", "EA,Spain,281,EU,14,37,40.37,4.88,-1.0,EA EB EC;", "LU,Argentina,100,SA,13,14,-34.80,65.92,3.0,LU;"
        };
        static void Nothing(string s) { }
        static string Inner(Exception ex) { while (ex.InnerException != null) ex = ex.InnerException; string[] at = (ex.StackTrace ?? "").Split('\n'); return ex.GetType().Name + " : " + ex.Message + " [" + (at.Length > 0 ? at[0].Trim() : "") + (at.Length > 1 ? " ; " + at[1].Trim() : "") + "]"; }
        static MySqlClient Sql(string schema = "") { MySqlClient c = new MySqlClient(host, port, "root", pass, schema); c.Open(); return c; }
        static void Engine(string src, params string[] more)
        {
            Directory.CreateDirectory(Path.Combine(Embedded.EngineDir, "bin"));
            foreach (string f in more.Length > 0 ? more : Embedded.EngineFiles) { string s = Path.Combine(src, "bin", f); if (File.Exists(s)) File.Copy(s, Embedded.Bin(f), true); }
            if (!File.Exists(Embedded.Bin("mysqld.exe"))) File.Copy(Embedded.Bin("mariadbd.exe"), Embedded.Bin("mysqld.exe")); if (more.Length == 0) CopyDir(Path.Combine(src, "share"), Path.Combine(Embedded.EngineDir, "share"));
        }
        static void CopyDir(string s, string d) { Directory.CreateDirectory(d); foreach (string f in Directory.GetFiles(s)) File.Copy(f, Path.Combine(d, Path.GetFileName(f)), true); foreach (string x in Directory.GetDirectories(s)) CopyDir(x, Path.Combine(d, Path.GetFileName(x))); }
        static void Pump(int ms) { DateTime end = DateTime.UtcNow.AddMilliseconds(ms); do { Application.DoEvents(); Thread.Sleep(5); } while (DateTime.UtcNow < end); }
        static bool Wait(int ms, Func<bool> ok) { DateTime end = DateTime.UtcNow.AddMilliseconds(ms); while (DateTime.UtcNow < end) { if (ok()) return true; Pump(20); } return ok(); }
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        internal static FieldInfo Fld(Type t, string f) { for (; t != null; t = t.BaseType) { FieldInfo i = t.GetField(f, Any); if (i != null) return i; } throw new Exception("champ absent : " + f); }
        static T Get<T>(object o, string f) { return (T)Fld(o.GetType(), f).GetValue(o); }
        static T Got<T>(Type t, string f) { return (T)Fld(t, f).GetValue(null); }
        internal static object Do(object o, string m, params object[] a) { for (Type t = o.GetType(); t != null; t = t.BaseType) { MethodInfo i = t.GetMethod(m, Any | BindingFlags.DeclaredOnly); if (i != null) return i.Invoke(o, a); } throw new Exception("fonction absente : " + m); }
        internal static object Did(Type t, string m, params object[] a) { return t.GetMethod(m, Any).Invoke(null, a); }
        static List<Form> Forms() { List<Form> l = new List<Form>(); foreach (Form f in Application.OpenForms) l.Add(f); return l; }
        // Attend la fin des travaux en arrière-plan, ferme leur fenêtre et renvoie leur dernier message
        static string Bgs(int ms = 60000)
        {
            string last = ""; DateTime end = DateTime.UtcNow.AddMilliseconds(ms);
            for (bool any = true; any && DateTime.UtcNow < end; )
            {
                Pump(30); any = false;
                foreach (Form f in Forms()) { BgTaskForm b = f as BgTaskForm; if (b == null || b.IsDisposed) continue; any = true; if (Get<bool>(b, "running")) continue; Pump(30); if (!b.IsDisposed) { last = Get<Label>(b, "lbl").Text; b.Close(); } }
            }
            Pump(60); return last;
        }
        static Dictionary<string, string> Row(PeerLog l, string where) { List<Qso> q = l.Fetch(where, "COL_PRIMARY_KEY ASC", 0, 1); return q.Count > 0 ? q[0] : new Qso(); }
        static string Val(PeerLog l, string call, string col) { string v; return Row(l, "COL_CALL=" + MySqlClient.Quote(call)).TryGetValue(col, out v) ? v ?? "NULL" : "(aucun)"; }
        static int Put(PeerLog l, string call, string on, string band, params string[] more)
        {
            Qso q = new Qso(); q["COL_CALL"] = call; q["COL_TIME_ON"] = on; q["COL_BAND"] = band; q["COL_MODE"] = "SSB"; for (int i = 0; i + 1 < more.Length; i += 2) q["COL_" + more[i]] = more[i + 1]; return l.Insert(q);
        }
        static string Dump(PeerLog l) { StringBuilder b = new StringBuilder(); foreach (Qso q in l.Fetch("", "COL_PRIMARY_KEY ASC", 0, 100000)) { foreach (KeyValuePair<string, string> kv in q) b.Append(kv.Value ?? "~").Append('|'); b.Append('\n'); } return b.ToString(); }
        static string Tag(string n, string v, int len) { return "<" + n + ":" + len + ">" + v; }
        static string Tag(string n, string v) { return Tag(n, v, v.Length); }
        static string Rec(string call, string date, string time, params string[] more) { StringBuilder b = new StringBuilder(); if (call != null) b.Append(Tag("CALL", call)); b.Append(Tag("QSO_DATE", date)).Append(Tag("TIME_ON", time)).Append(Tag("BAND", "20m")).Append(Tag("MODE", "SSB")); for (int i = 0; i + 1 < more.Length; i += 2) b.Append(Tag(more[i], more[i + 1])); return b.Append("<EOR>\r\n").ToString(); }
        static byte[] Join(params byte[][] p) { List<byte> l = new List<byte>(); foreach (byte[] x in p) l.AddRange(x); return l.ToArray(); }
        static string Drop(string f, byte[] b) { string p = Path.Combine(tmp, f); File.WriteAllBytes(p, b); return p; }

        // ---------------- a : import, export, doublons, liste ----------------
        static void PartA()
        {
            Encoding win = Encoding.GetEncoding(1252), utf = new UTF8Encoding(false); byte[] head = utf.GetBytes("essai<EOH>\r\n");
            AdifImport a = AdifImport.File(App.Log, Drop("w.adi", Join(head, win.GetBytes(Rec("F5WIN", "20260105", "1015", "NAME", "Hélène", "QTH", "Besançon", "COMMENT", "à +1 €")))), null);
            check(a.Added == 1 && Val(App.Log, "F5WIN", "COL_NAME") == "Hélène" && Val(App.Log, "F5WIN", "COL_QTH") == "Besançon" && Val(App.Log, "F5WIN", "COL_COMMENT") == "à +1 €", "import Windows-1252 : accents gardés (" + Val(App.Log, "F5WIN", "COL_NAME") + ", " + Val(App.Log, "F5WIN", "COL_COMMENT") + ")");
            string name = "Émile Zoé", oct = "<EOH>" + Tag("CALL", "F5OCT") + Tag("QSO_DATE", "20260105") + Tag("TIME_ON", "101500") + Tag("NAME", name, utf.GetByteCount(name)) + Tag("QTH", "Nîmes", 6) + "<EOR>", car = "<EOH>" + Tag("CALL", "F5CAR") + Tag("QSO_DATE", "20260105") + Tag("TIME_ON", "101500") + Tag("NAME", name) + Tag("QTH", "Nîmes") + "<EOR>";
            AdifImport.File(App.Log, Drop("o.adi", utf.GetBytes(oct)), null); AdifImport.File(App.Log, Drop("c.adi", utf.GetBytes(car)), null);
            check(Val(App.Log, "F5OCT", "COL_NAME") == name && Val(App.Log, "F5OCT", "COL_QTH") == "Nîmes", "import UTF-8, longueurs en octets"); check(Val(App.Log, "F5CAR", "COL_NAME") == name && Val(App.Log, "F5CAR", "COL_QTH") == "Nîmes", "import UTF-8, longueurs en caractères");
            AdifImport.File(App.Log, Drop("m.adi", Join(head, win.GetBytes(Rec("F5MWA", "20260105", "1015", "NAME", "Gérard")), utf.GetBytes("<CALL:5>F5MUT<QSO_DATE:8>20260105<TIME_ON:4>1015<NAME:7>Gérard<EOR>\r\n"))), null);
            check(Val(App.Log, "F5MWA", "COL_NAME") == "Gérard" && Val(App.Log, "F5MUT", "COL_NAME") == "Gérard", "import d'un fichier mélangé (deux codages) : accents gardés");
            a = AdifImport.File(App.Log, Drop("r.adi", utf.GetBytes("<EOH>" + Rec("F5DBL", "20260201", "1200") + Rec("F5DBL", "20260201", "1200") + Rec("F5DAT", "20260231", "1200") + Rec(null, "20260201", "1300") + Rec("F5HEU", "20260201", "2575") + Rec("F5FIN", "20260201", "235500", "TIME_OFF", "0005") + "<EOR>")), null);
            check(a.Added == 2 && a.Dup == 1 && a.Bad == 3 && a.Why.Count == 3, "import : date impossible, heure impossible et indicatif absent refusés, doublon ignoré (" + a.Report().Replace("\r\n", " / ") + ")"); check(Val(App.Log, "F5FIN", "COL_TIME_OFF") == "2026-02-02 00:05:00", "fin après minuit : le lendemain (" + Val(App.Log, "F5FIN", "COL_TIME_OFF") + ")");
            string smile = char.ConvertFromUtf32(0x1F600); AdifImport.File(App.Log, Drop("e.adi", utf.GetBytes("<EOH>" + Tag("CALL", "F5EMO") + Tag("QSO_DATE", "20260105") + Tag("TIME_ON", "101500") + Tag("COMMENT", "73 " + smile + " ok", 10) + Tag("NAME", "日本", 6) + "<EOR>")), null);
            check(Val(App.Log, "F5EMO", "COL_COMMENT") == "73 ? ok" && Val(App.Log, "F5EMO", "COL_NAME") == "日本", "émoticône dans un commentaire : contact enregistré quand même (« " + Val(App.Log, "F5EMO", "COL_COMMENT") + " », « " + Val(App.Log, "F5EMO", "COL_NAME") + " »)");

            RoundTrip(); Duplicates(); List(); Columns();
        }

        // Toutes les colonnes remplies, exportées par la fenêtre, puis importées dans un autre journal : ce qui se perd en route est listé
        static void RoundTrip()
        {
            App.Log.Db.Exec("DELETE FROM " + App.Log.TableRef()); List<ColInfo> cols = App.Log.Cols;
            for (int k = 0; k < 3; k++)
            {
                Qso q = new Qso(); int n = 0;
                foreach (ColInfo c in cols)
                {
                    n++; if (c.Name == "COL_PRIMARY_KEY") continue; string v; int cut = 200, p = c.Type.IndexOf('('); if (p > 0 && c.Type.StartsWith("varchar")) cut = int.Parse(c.Type.Substring(p + 1, c.Type.IndexOf(')') - p - 1));
                    if (c.DateTime) v = "2026-0" + (1 + n % 8) + "-1" + k + " 00:00:00"; else if (c.Numeric) v = c.Type.StartsWith("double") ? (n + 0.5).ToString(CultureInfo.InvariantCulture) : (n + k).ToString(); else { v = "é<" + k + ">:&\"" + c.Name.Substring(4); if (k == 2) v = "ligne 1\r\nligne 2 " + v; if (v.Length > cut) v = v.Substring(0, cut); }
                    q[c.Name] = v;
                }
                q["COL_CALL"] = "F5TOU" + k; q["COL_BAND"] = "20m"; q["COL_FREQ"] = "14250123"; q["COL_FREQ_RX"] = "14255000"; q["COL_MODE"] = "SSB"; q["COL_TIME_ON"] = "2026-03-0" + (k + 1) + " 10:20:30"; q["COL_TIME_OFF"] = "2026-03-0" + (k + 1) + " 10:25:31"; App.Log.Insert(q);
            }
            string f = Path.Combine(tmp, "export.adi"); w.Reload(); Get<DataGridView>(w, "grid").ClearSelection(); Do(w, "ExportTo", f, true, false); string end = Bgs(); check(end.StartsWith("3 QSO") && !File.Exists(f + ".tmp"), "export de tout le journal : " + end.Replace("\r\n", " / "));
            using (MySqlClient db = Sql("essai_b"))
            {
                PeerLog lb = new PeerLog(db, "essai_b"); AdifImport a = AdifImport.File(lb, f, null); check(a.Added == 3 && a.Bad == 0, "réimport de l'export : " + a.Report().Replace("\r\n", " / "));
                List<string> lost = new List<string>(); List<Qso> x = App.Log.Fetch("", "COL_TIME_ON ASC", 0, 9), y = lb.Fetch("", "COL_TIME_ON ASC", 0, 9);
                for (int i = 0; i < Math.Min(x.Count, y.Count); i++) foreach (ColInfo c in cols) if (c.Name != "COL_PRIMARY_KEY" && x[i].S(c.Name) != y[i].S(c.Name) && !lost.Contains(c.Name)) { lost.Add(c.Name); info("  colonne différente après export et import : " + c.Name + " « " + x[i].S(c.Name).Replace("\r\n", "\\n") + " » -> « " + y[i].S(c.Name).Replace("\r\n", "\\n") + " »"); }
                string[] own = { "COL_USER_DEFINED_", "COL_FORCE_INIT", "COL_HRDCOUNTRYNO", "COL_ISMULTIPLIER", "COL_ROVERLOCATION", "COL_PUBLIC_KEY", "COL_BIOGRAPHY" };      // propres à la base, sans équivalent ADIF : jamais exportées
                lost.RemoveAll(c => Array.Exists(own, o => c.StartsWith(o))); check(lost.Count == 0, "aller et retour : toutes les colonnes ADIF identiques" + (lost.Count > 0 ? ", sauf " + string.Join(", ", lost.ToArray()) : "")); db.Exec("DELETE FROM " + lb.TableRef());
            }
            // par le menu Importer : question, fil à part, liste relue
            SwitchTo(B); said.Clear(); Do(w, "ImportFrom", f); end = Bgs(); check(end.StartsWith("3 ") && Get<DataGridView>(w, "grid").RowCount == 3, "import par la fenêtre du journal : " + end); SwitchTo(A); App.Log.Db.Exec("DELETE FROM essai_b." + PeerLog.Table);
            // export d'un filtre et d'une sélection
            App.Log.Db.Exec("DELETE FROM " + App.Log.TableRef()); App.Log.Db.Exec("INSERT INTO " + App.Log.TableRef() + " (COL_CALL,COL_TIME_ON,COL_BAND,COL_MODE,COL_FREQ) SELECT CONCAT(IF(seq%2=0,'F5P','HB9'),seq),'2026-01-01'+INTERVAL (seq DIV 3) MINUTE,'20m','FT8',14074000 FROM seq_1_to_1300");
            Do(w, "SetFilter", "COL_CALL LIKE 'F5P%'"); Do(w, "ExportTo", f, false, false); end = Bgs(); List<Dictionary<string, string>> r = Adif.Parse(Adif.ReadFile(f)); HashSet<string> seen = new HashSet<string>(); foreach (Dictionary<string, string> z in r) seen.Add(z["CALL"]);
            check(r.Count == 650 && seen.Count == 650, "export d'une liste filtrée, 3 contacts par minute : " + r.Count + " fiches, " + seen.Count + " indicatifs différents (650 attendus)"); Do(w, "SetFilter", "");
            DataGridView g = Get<DataGridView>(w, "grid"); g.ClearSelection(); for (int i = 10; i < 20; i++) g.Rows[i].Selected = true; Do(w, "ExportTo", f, false, true); end = Bgs(); r = Adif.Parse(Adif.ReadFile(f)); check(r.Count == 10, "export de la sélection : " + r.Count + " fiches (10 attendues)");
            g.ClearSelection(); for (int i = 0; i < 900; i++) g.Rows[i].Selected = true; List<Qso> big = (List<Qso>)Do(w, "SelectedProgress", "essai"); Bgs(); check(big.Count == 900 && w.Enabled, "lecture d'une grande sélection : " + big.Count + " contacts");
        }
        static void SwitchTo(LogRef r) { Do(w, "SwitchLog", r); Pump(50); check(App.CurrentLog == r && App.Log.Schema == r.Schema, "journal affiché : " + r.Name); }

        static void Duplicates()
        {
            PeerLog l = App.Log; l.Db.Exec("DELETE FROM " + l.TableRef());
            int d1 = Put(l, "F5DUP", "2026-02-01 10:00:00", "20m", "COMMENT", "court"), d2 = Put(l, "F5DUP", "2026-02-01 10:01:30", "20m", "NAME", "Jean", "QTH", "Brest", "GRIDSQUARE", "IN78"), d3 = Put(l, "F5DUP", "2026-02-01 10:05:00", "20m"), d4 = Put(l, "F5DUP", "2026-02-01 10:00:30", "40m");
            l.Update(d1, new Qso { { "COL_QSL_SENT", "Y" }, { "COL_QSLSDATE", "2026-02-10 00:00:00" }, { "COL_LOTW_QSL_RCVD", "Y" } });
            int e1 = Put(l, "F5TRI", "2026-02-02 12:00:00", "20m", "IOTA", "EU-032"), e2 = Put(l, "f5tri", "2026-02-02 12:01:00", "20m", "NAME", "Paul", "QTH", "Lyon"), e3 = Put(l, "F5TRI", "2026-02-02 12:02:30", "20m", "STATE", "69", "WEB", "exemple", "EMAIL", "x@exemple", "CONT", "EU", "COUNTRY", "France");
            int g1 = Put(l, "F5ENV", "2026-02-03 08:00:00", "15m"), g2 = Put(l, "F5ENV", "2026-02-03 08:00:00", "15m", "NAME", "Luc"), h1 = Put(l, "F5SUP", "2026-02-04 08:00:00", "15m"), h2 = Put(l, "F5SUP", "2026-02-04 08:00:00", "15m", "NAME", "Marc"), u1 = Put(l, "F5SEU", "2026-02-05 08:00:00", "15m"), u2 = Put(l, "F5SEV", "2026-02-05 08:00:00", "15m");
            SentState.Mark("qrz", new[] { g1 }, l); w.Reload(); Do(w, "CheckDuplicates"); string end = Bgs(); Form dw = Get<Form>(w, "dupWin"); check(end.StartsWith("5 doublon") && dw != null && dw.Visible, "doublons trouvés : " + end); if (dw == null) return;
            check(l.Count("") == 13, "analyse des doublons : rien n'est modifié"); l.Delete(new[] { h1 }); string before = Dump(l);
            SwitchTo(B); Button red = null; foreach (Control c in dw.Controls) foreach (Control k in c.Controls) if (k is Button && k.BackColor == System.Drawing.Color.Firebrick) red = (Button)k; answer = DialogResult.Yes; red.PerformClick(); end = Bgs();
            check(end.StartsWith("4 doublon") && end.Contains("1 laissé"), "suppression des doublons : " + end); check(App.CurrentLog == B && App.Log.Count("") == 0, "l'autre journal, affiché entre-temps, n'est pas touché");
            using (MySqlClient db = Sql("essai_a"))
            {
                PeerLog x = new PeerLog(db, "essai_a"); Qso q = x.Get(d2); check(q != null && x.Get(d1) == null && q.S("COL_COMMENT") == "court" && q.S("COL_QSL_SENT") == "Y" && q.S("COL_QSLSDATE").StartsWith("2026-02-10") && q.S("COL_LOTW_QSL_RCVD") == "Y" && q.S("COL_NAME") == "Jean", "le contact gardé reprend le commentaire, la carte envoyée et sa date, LoTW");
                check(x.Get(d3) != null && x.Get(d4) != null && x.Get(u1) != null && x.Get(u2) != null, "autre bande, heure trop éloignée ou autre indicatif : gardés"); q = x.Get(e3);
                check(q != null && x.Get(e1) == null && x.Get(e2) == null && q.S("COL_IOTA") == "EU-032" && q.S("COL_NAME") == "Paul" && q.S("COL_QTH") == "Lyon" && q.S("COL_STATE") == "69", "trois contacts qui s'enchaînent : un seul reste, avec ce que savaient les deux autres");
                check(SentState.IsSent("qrz", g2, x), "la marque « envoyé » du contact supprimé passe à celui qui reste"); check(x.Get(h2) != null, "contact supprimé entre l'analyse et la confirmation : son jumeau est laissé");
                string after = Dump(x); Do(w, "DoUndo", true); Pump(100); check(App.CurrentLog == A && Dump(App.Log) == before, "Annuler : le bon journal est affiché et retrouvé à l'identique"); Do(w, "DoUndo", false); check(Dump(App.Log) == after, "Refaire : même résultat que la première fois"); Do(w, "DoUndo", true); check(Dump(App.Log) == before, "Annuler encore : à l'identique");
            }
        }

        // La liste après un ajout, une suppression, un tri : la sélection reste sur les mêmes contacts
        static void List()
        {
            PeerLog l = App.Log; l.Db.Exec("DELETE FROM " + l.TableRef()); l.Db.Exec("INSERT INTO " + l.TableRef() + " (COL_CALL,COL_TIME_ON,COL_BAND,COL_MODE,COL_NAME) SELECT CONCAT('F5',LPAD(seq,5,'0')),'2026-01-01'+INTERVAL (seq DIV 2) MINUTE,'20m','FT8',IF(seq%7=0,NULL,CONCAT('N',seq%13)) FROM seq_1_to_5000");
            DataGridView g = Get<DataGridView>(w, "grid"); w.Reload(); Func<List<string>> sel = delegate { List<string> s = new List<string>(); foreach (Qso q in (List<Qso>)Do(w, "Selected")) s.Add(q.S("COL_CALL")); return s; }; Action<int[]> pick = delegate(int[] r) { g.CurrentCell = g[g.CurrentCell == null ? 0 : g.CurrentCell.ColumnIndex, r[0]]; g.ClearSelection(); foreach (int i in r) g.Rows[i].Selected = true; };
            foreach (string col in new[] { "COL_TIME_ON", "COL_NAME" })
            {
                if (col == "COL_NAME") { int ci = -1; foreach (DataGridViewColumn c in g.Columns) { ColDef cd = c.Tag as ColDef; if (cd != null && cd.Sql == col) ci = c.Index; } Do(w, "SortBy", ci); }
                string how = col == "COL_NAME" ? " (trié par nom, noms vides compris)" : ""; pick(new[] { 12, 10, 700 }); g.FirstDisplayedScrollingRowIndex = 8; List<string> s0 = sel(); string top = ((Qso)Do(w, "RowQso", 8)).S("COL_CALL"), cur = ((Qso)Do(w, "RowQso", 12)).S("COL_CALL");
                int id = Put(l, "F5NEUF", "2027-01-01 00:00:00", "20m", "NAME", "A"); w.ReloadKeep(); string c1 = ((Qso)Do(w, "RowQso", g.CurrentCell.RowIndex)).S("COL_CALL"), t1 = ((Qso)Do(w, "RowQso", g.FirstDisplayedScrollingRowIndex)).S("COL_CALL");
                check(string.Join(",", sel().ToArray()) == string.Join(",", s0.ToArray()), "contact reçu : la sélection reste sur les mêmes contacts" + how); check(c1 == cur && t1 == top, "contact reçu : même contact courant et même haut de liste" + how);
                l.Delete(new[] { id }); w.ReloadKeep(); check(string.Join(",", sel().ToArray()) == string.Join(",", s0.ToArray()), "contact supprimé ailleurs : sélection gardée" + how);
                int[] many = new int[1000]; for (int i = 0; i < 1000; i++) many[i] = 100 + i; pick(many); s0 = sel(); id = Put(l, "F5NEUF", "2027-01-01 00:00:00", "20m", "NAME", "Z"); w.ReloadKeep(); List<string> s1 = sel();
                check(s1.Count == 1000 && string.Join(",", s1.ToArray()) == string.Join(",", s0.ToArray()), "grande sélection (1000) : mêmes contacts après un ajout" + how); l.Delete(new[] { id }); w.ReloadKeep(); pick(many); int gone = ((Qso)Do(w, "RowQso", 400)).Id; l.Delete(new[] { gone }); w.ReloadKeep(); s1 = sel();
                bool sub = true; HashSet<string> s0h = new HashSet<string>(s0); foreach (string x in s1) if (!s0h.Contains(x)) sub = false; check(s1.Count == 0 || sub && s1.Count >= 999, "contact supprimé au milieu d'une grande sélection : elle est vidée plutôt que de glisser (" + s1.Count + ")" + how);
            }
            pick(new[] { 50 }); string next = ((Qso)Do(w, "RowQso", 51)).S("COL_CALL"); answer = DialogResult.Yes; Do(w, "DeleteSelected"); Pump(50); check(string.Join(",", sel().ToArray()) == next && g.CurrentCell.RowIndex == 50, "suppression d'un contact : le suivant prend sa place, sélectionné"); Do(w, "DoUndo", true); check(l.Count("") == 4998, "suppression annulée (" + l.Count("") + ")");
            string go = (string)Do(w, "GotoId", ((Qso)Do(w, "RowQso", 3000)).Id, ""); check(g.CurrentCell.RowIndex == 3000, "aller au contact d'un numéro : " + go); Do(w, "SetFilter", "COL_CALL='F500010'"); Do(w, "GotoId", ((Qso)Row(l, "COL_CALL='F500020'")).Id, ""); check(((Qso)Do(w, "RowQso", g.CurrentCell.RowIndex)).S("COL_CALL") == "F500020", "contact caché par le filtre : filtre retiré, contact trouvé");
        }

        // Colonnes choisies, ordre et largeurs : gardés quand on change de langue, et repris des réglages d'avant
        static void Columns()
        {
            Func<Win> open = delegate { Win x = new Win { StartPosition = FormStartPosition.Manual }; x.Show(); Pump(80); return x; }; Func<Win, string, ColDef> col = delegate(Win x, string s) { return Get<List<ColDef>>(x, "cols").Find(c => c.Sql == s); };
            try
            {
                App.Cfg.Set("lb.cols2", ""); App.Cfg.Set("lb.colw2", ""); App.Cfg.Set("lb.cols", "Call,Date/Time,Nom,Name"); App.Cfg.Set("lb.colw", "Call=177"); Win x = open(); check(col(x, "COL_CALL").Visible && !col(x, "COL_QTH").Visible, "colonnes d'une version précédente reprises");
                col(x, "COL_QTH").Visible = true; col(x, "COL_CALL").Width = 188; Do(x, "SaveCols"); x.Close();
                foreach (string lang in new[] { "de", "el", "en", "fr" }) { Tr.Code = lang; x = open(); check(col(x, "COL_QTH").Visible && col(x, "COL_CALL").Visible && !col(x, "COL_IOTA").Visible && Math.Abs(col(x, "COL_CALL").Width - 188) < 2, "colonnes gardées en « " + lang + " » (largeur " + col(x, "COL_CALL").Width + ")"); x.Close(); }
            }
            finally { Tr.Code = "fr"; }
        }

        // ---------------- b : envois ----------------
        static string mode = "ok"; static int hits; static readonly object fk = new object();
        // Faux services : « ok » (F5REF refusé, F5DEJ déjà présent), « panne », « cle » (compte refusé)
        static string Service(string method, string url, string body, out int code)
        {
            lock (fk) hits++; code = 200; string b = Uri.UnescapeDataString(body.Replace('+', ' ')); if (mode == "panne") throw new NetDown("service d'essai en panne"); if (mode == "lent") Thread.Sleep(120); bool no = b.Contains("F5REF"), dup = b.Contains("F5DEJ");
            if (mode == "500") { code = 503; return "<html><title>503</title>Service Unavailable</html>"; }
            if (url.Contains("logbook.qrz.com")) return mode == "cle" ? "RESULT=AUTH&REASON=invalid+api+key" : no ? "STATUS=FAIL&RESULT=FAIL&REASON=wrong+band&EXTENDED=" : dup ? "STATUS=FAIL&RESULT=FAIL&REASON=Unable+to+add+QSO+to+database%3A+duplicate&EXTENDED=" : "LOGID=1&RESULT=OK&COUNT=1";
            if (url.Contains("clublog.org"))
            {
                if (mode == "cle") { code = 401; return "{\"error\":\"unauthorised\"}"; }
                StringBuilder s = new StringBuilder("{\"results\":["); int n = 0; foreach (string p in b.Split(new[] { "\"adif\":" }, StringSplitOptions.None)) { if (n++ == 0) continue; s.Append(n > 2 ? "," : "").Append(p.Contains("F5REF") ? "{\"status\":\"error\",\"error\":\"bad call\"}" : p.Contains("F5DEJ") ? "{\"status\":\"duplicate\"}" : "{\"status\":\"created\"}"); }
                return s + "]}";
            }
            if (url.Contains("eqsl.cc")) return mode == "cle" ? "Error: No match on eQSL_User/eQSL_Pswd" : no ? "Result: 0 out of 1 records added. Warning: Bad record: bad mode" : dup ? "Warning: Y=2026 M=01 D=01 F5DEJ 20M SSB Bad record: Duplicate" : "Result: 1 out of 1 records added";
            if (url.Contains("hrdlog.net")) return mode == "cle" ? "<HrdLog><NewEntry><error>Unknown user</error></NewEntry></HrdLog>" : no ? "<HrdLog><NewEntry><error>Unable to parse</error></NewEntry></HrdLog>" : dup ? "<HrdLog><NewEntry><insert>0</insert></NewEntry></HrdLog>" : "<HrdLog><NewEntry><insert>1</insert></NewEntry></HrdLog>";
            if (url.Contains("qrzcq.com")) { if (mode == "cle") { code = 403; return "{\"status\":\"ERROR\",\"message\":\"wrong key\"}"; } return no ? "{\"status\":\"ERROR\",\"message\":\"bad record\"}" : "{\"status\":\"OK\"}"; }
            if (url.Contains("hamqth.com")) return mode == "cle" ? "Forbidden" : no ? "QSO rejected: unknown band" : "QSO inserted";
            code = 404; return "?";
        }
        static void Services()
        {
            foreach (string kv in new[] { "qrzlog.key=CLE-ESSAI", "clublog.token=cl_essai", "clublog.call=F5TEST", "eqsl.user=F5TEST", "eqsl.pass=essai-mdp", "hrdlog.call=F5TEST", "hrdlog.code=code-essai", "qrzcq.call=F5TEST", "qrzcq.key=cle-qrzcq", "hamqth.user=F5TEST", "hamqth.pass=essai-mdp", "lookup.service=QRZ.com" }) App.Cfg.Set(kv.Substring(0, kv.IndexOf('=')), kv.Substring(kv.IndexOf('=') + 1)); Online.Fake = Service;
        }
        static List<SendSvc> Svcs(params string[] keys) { List<string> sk = new List<string>(); return w.BuildSvcs(null, sk, true).FindAll(x => Array.IndexOf(keys, x.Key) >= 0); }
        static bool AllSent(PeerLog l, string key, params int[] ids) { foreach (int i in ids) { Qso q = l.Get(i); if (q == null || !LogbookForm.IsSentTo(key, q, l)) return false; } return true; }
        static bool NoneSent(PeerLog l, string key, params int[] ids) { foreach (int i in ids) { Qso q = l.Get(i); if (q != null && LogbookForm.IsSentTo(key, q, l)) return false; } return true; }
        static SendAllForm Sending() { foreach (Form f in Forms()) { SendAllForm s = f as SendAllForm; if (s != null && !s.IsDisposed) return s; } return null; }
        static string Finish(int ms = 60000) { SendAllForm f = Sending(); if (f == null) return "(pas de fenêtre d'envoi)"; Wait(ms, () => !Get<bool>(f, "running")); Pump(150); string t = Get<TextBox>(f, "log").Text; f.Close(); return t; }
        static bool AutoDone() { return Wait(40000, () => !Got<bool>(typeof(AutoSend), "busy")); }

        static void PartB()
        {
            Services(); string[] keys = { "qrz", "clublog", "eqsl", "hrdlog", "qrzcq", "hamqth" }; PeerLog l = App.Log;
            // chaque service seul : accepté, déjà présent, refusé
            foreach (string k in keys)
            {
                List<Qso> five = new List<Qso>(); string[] calls = { "F5AAA", "F5DEJ", "F5REF", "F5BBB", "F5CCC" }; for (int i = 0; i < 5; i++) { Qso q = new Qso(); q["COL_PRIMARY_KEY"] = (i + 1).ToString(); q["COL_CALL"] = calls[i]; q["COL_TIME_ON"] = "2026-01-01 10:0" + i + ":00"; q["COL_BAND"] = "20m"; q["COL_MODE"] = "SSB"; q["COL_COMMENT"] = "été à 100 % & + « ok »"; five.Add(q); }
                SendSvc s = Svcs(k)[0]; mode = "ok"; Online.Begin(); string m; if (k == "qrzcq") { string e = ""; try { s.Fn(five); } catch (Exception ex) { e = ex.Message; } check(e.Length > 0 && Online.Accepted.Count == 0, "qrzcq : lot refusé en entier, dit comme une erreur (" + e + ")"); Online.Begin(); m = ""; foreach (Qso q in five) { HashSet<int> r0 = new HashSet<int>(Online.Refused), a0 = new HashSet<int>(Online.Accepted); m = s.Fn(new List<Qso> { q }); foreach (int i in r0) Online.Refused.Add(i); foreach (int i in a0) Online.Accepted.Add(i); } } else m = s.Fn(five);
                check(Online.Refused.Count == 1 && Online.Refused.Contains(3) && Online.Accepted.Count == 4, k + " : 4 acceptés ou déjà présents, 1 refusé (" + m + ")");
                foreach (string bad in new[] { "panne", "500", "cle" }) { mode = bad; Online.Begin(); Exception ex = null; try { s.Fn(new List<Qso> { five[0] }); } catch (Exception x) { ex = x; } check(ex != null && (ex is NetDown) == (bad != "cle") && Online.Accepted.Count == 0 && Online.Refused.Count == 0, k + ", " + (bad == "cle" ? "compte refusé : l'envoi s'arrête" : "service en panne : rien n'est compté comme refusé") + " (" + (ex == null ? "aucune erreur" : ex.Message) + ")"); }
            }
            mode = "ok";
            // envoi par la fenêtre
            int[] id = new int[12]; for (int i = 0; i < 12; i++) id[i] = Put(l, i == 5 ? "F5REF" : i == 7 ? "F5DEJ" : "F5S" + (char)('A' + i), "2026-01-02 10:" + (10 + i) + ":00", "20m"); Func<int[], List<Qso>> read = delegate(int[] x) { List<Qso> r = new List<Qso>(); foreach (int i in x) r.Add(l.Get(i)); return r; }; int[] good = Array.FindAll(id, x => x != id[5]);
            Do(w, "SendNow", Svcs("qrz", "clublog", "eqsl"), read(id), true); string log = Finish(); check(AllSent(l, "qrz", good) && NoneSent(l, "qrz", id[5]) && AllSent(l, "clublog", good) && NoneSent(l, "clublog", id[5]) && AllSent(l, "eqsl", good) && NoneSent(l, "eqsl", id[5]), "envoi de 12 contacts à 3 services : 11 marqués « envoyés », le refusé non marqué"); if (!log.Contains("refus")) info(log);
            hits = 0; Do(w, "SendNow", Svcs("qrz", "clublog", "eqsl"), read(id), true); Finish(); check(hits == 3, "second envoi : seul le contact refusé est renvoyé (" + hits + " demandes, 3 attendues)");
            // panne au milieu : ce qui est parti reste marqué, rien d'autre
            int[] two = new int[20]; for (int i = 0; i < 20; i++) two[i] = Put(l, "F5T" + (char)('A' + i), "2026-01-03 10:" + (10 + i) + ":00", "20m"); hits = 0; Online.FakeHttp cut = delegate(string m, string u, string b, out int c) { if (hits >= 7) { c = 0; throw new NetDown("réseau coupé"); } return Service(m, u, b, out c); };
            Online.Fake = cut; List<SendSvc> one = Svcs("qrz"); int manual = 0; one[0].OnFail = delegate { manual++; }; Do(w, "SendNow", one, read(two), true); Finish(); int done = 0; foreach (int i in two) if (AllSent(l, "qrz", i)) done++; check(done == 7 && manual == 0, "réseau coupé au milieu d'un envoi : 7 contacts partis, 7 marqués (" + done + "), pas de fenêtre d'import manuel"); Online.Fake = Service;
            mode = "cle"; one = Svcs("qrz"); int rest = -1; one[0].OnFail = delegate(SendSvc s, string e, List<Qso> r) { rest = r.Count; }; Do(w, "SendNow", one, read(two), true); Finish(); check(rest == 13, "clé refusée : les 13 contacts restants sont proposés pour un import manuel (" + rest + ")"); mode = "ok";
            // ajout pendant un envoi, et changement de journal pendant l'envoi
            mode = "lent"; Do(w, "SendNow", Svcs("hrdlog"), read(id), true); SendAllForm first = Sending(); Pump(300); Do(w, "SendNow", Svcs("hrdlog"), read(two), true); int open = 0; foreach (Form f in Forms()) if (f is SendAllForm) open++; check(open == 1 && Sending() == first, "second envoi pendant le premier : ajouté à la même fenêtre");
            SwitchTo(B); Finish(); mode = "ok"; using (MySqlClient db = Sql("essai_a")) { PeerLog x = new PeerLog(db, "essai_a"); check(AllSent(x, "hrdlog", good) && AllSent(x, "hrdlog", two) && NoneSent(x, "hrdlog", id[5]), "journal changé pendant l'envoi : c'est le journal d'origine qui est marqué"); using (MySqlClient d2 = Sql("essai_b")) check(NoneSent(new PeerLog(d2, "essai_b"), "hrdlog", id[0], two[0]) && !SentState.IsSent("hrdlog", id[0], new PeerLog(d2, "essai_b")), "l'autre journal ne reçoit aucune marque"); }
            SwitchTo(A); l = App.Log; Auto(); Lotw(); States();
        }

        static void Auto()
        {
            PeerLog l = App.Log; Services(); mode = "ok"; App.Cfg.Set("auto.on", "1"); App.Cfg.Set("auto.svc", "qrz,eqsl"); App.Cfg.Set("auto.delay", "0"); Fld(typeof(AutoSend), "owner").SetValue(null, w); AutoSend.Changed(); hits = 0; AutoSend.Tick(false, false); AutoDone(); long wm = long.Parse(App.Cfg.Get("auto.wm.ESSAI A", "0"));
            check(hits == 0 && wm == long.Parse(l.Db.Scalar("SELECT MAX(COL_PRIMARY_KEY) FROM " + l.TableRef())), "envoi automatique mis en marche : l'historique n'est pas envoyé"); int a = Put(l, "F5UAA", "2026-01-04 10:00:00", "20m"), b = Put(l, "F5REF", "2026-01-04 10:01:00", "20m"), c = Put(l, "F5UBB", "2026-01-04 10:02:00", "20m");
            AutoSend.Tick(false, false); check(AutoDone() && AllSent(l, "qrz", a, c) && AllSent(l, "eqsl", a, c) && NoneSent(l, "qrz", b) && NoneSent(l, "eqsl", b), "envoi automatique : le contact refusé n'arrête pas les autres"); Pump(100); check(App.Cfg.Get("auto.wm.ESSAI A", "") == c.ToString(), "envoi automatique : tout est traité"); hits = 0; AutoSend.Tick(false, false); AutoDone(); check(hits == 0, "contact refusé : pas renvoyé tout seul");
            // un service en panne : il attend, l'autre continue
            Online.Fake = delegate(string m, string u, string body, out int code) { if (u.Contains("eqsl")) { code = 0; throw new NetDown("eQSL en panne"); } return Service(m, u, body, out code); };
            int d = Put(l, "F5UCC", "2026-01-04 10:03:00", "20m"); AutoSend.Tick(false, false); AutoDone(); Pump(150); check(AllSent(l, "qrz", d) && NoneSent(l, "eqsl", d) && Alerts.All.Contains("eQSL en panne"), "un service en panne : l'autre est servi, et la panne est dite en rouge"); Online.Fake = Service; hits = 0; AutoSend.Tick(false, false); AutoDone(); check(hits == 0, "nouvel essai 5 minutes plus tard, pas tout de suite");
            AutoSend.Changed(); AutoSend.Tick(false, false); AutoDone(); Pump(150); check(AllSent(l, "eqsl", d) && hits == 1 && !Alerts.All.Contains("eQSL en panne"), "service revenu : seul ce qui manquait est envoyé, l'alerte disparaît (" + hits + " demande)");
            Online.Fake = delegate(string m, string u, string body, out int code) { if (u.Contains("eqsl")) { code = 200; return "Error: No match on eQSL_User/eQSL_Pswd"; } return Service(m, u, body, out code); }; int e = Put(l, "F5UDD", "2026-01-04 10:04:00", "20m"); AutoSend.Tick(false, false); AutoDone(); Pump(150); check(AllSent(l, "qrz", e) && Alerts.All.Contains("eQSL"), "mot de passe refusé par un service : dit, les autres continuent"); Online.Fake = Service; AutoSend.Changed(); AutoSend.Tick(false, false); AutoDone(); Pump(100); check(AllSent(l, "eqsl", e), "réglage corrigé : le contact part");
            // restauration : les contacts revenus ne sont pas de nouveaux contacts
            AutoSend.Restored("ESSAI A", 1000000); hits = 0; AutoSend.Tick(false, false); AutoDone(); check(hits == 0, "après une restauration, rien n'est renvoyé"); AutoSend.Restored("ESSAI A", e);
            // délai, puis fermeture du programme
            App.Cfg.Set("auto.delay", "30"); int f1 = Put(l, "F5UEE", "2026-01-04 10:05:00", "20m"); hits = 0; AutoSend.Tick(false, false); AutoDone(); check(hits == 0, "envoi après 30 minutes : rien ne part tout de suite"); AutoSend.Tick(true, true); check(AllSent(l, "qrz", f1) && AllSent(l, "eqsl", f1), "arrêt du programme : ce qui attendait est envoyé avant"); App.Cfg.Set("auto.on", "0");
        }

        // Faux TQSL : un petit fichier de commandes qui rend le code voulu et, s'il le faut, un fichier signé préparé
        static void Lotw()
        {
            PeerLog l = App.Log; int a = Put(l, "F5LAA", "2026-01-05 10:00:00", "20m"), b = Put(l, "F5LBB", "2026-01-05 10:01:00", "20m"), c = Put(l, "F5LCC", "2026-01-05 10:02:00", "20m"); string cmd = Path.Combine(tmp, "faux-tqsl.cmd"), tq8 = Path.Combine(tmp, "signe.tq8"); App.Cfg.Set("lotw.tqsl", cmd); App.Cfg.Set("lotw.location", "Essai");
            using (FileStream fs = File.Create(tq8)) using (System.IO.Compression.GZipStream z = new System.IO.Compression.GZipStream(fs, System.IO.Compression.CompressionMode.Compress)) { StringBuilder s = new StringBuilder(); foreach (string x in new[] { "F5LAA|10:00:00", "F5LCC|10:02:00" }) s.Append("<Rec_Type:8>tCONTACT\n<CALL:5>" + x.Substring(0, 5) + "\n<BAND:3>20M\n<MODE:3>SSB\n<QSO_DATE:10>2026-01-05\n<QSO_TIME:9>" + x.Substring(6) + "Z\n<eor>\n"); s.Append("<!-- " + new string('x', 400) + " -->"); byte[] raw = Encoding.ASCII.GetBytes(s.ToString()); z.Write(raw, 0, raw.Length); }
            Action<int> make = delegate(int code) { File.WriteAllText(cmd, "@echo off\r\nif \"%~7\"==\"-o\" copy /y \"" + tq8 + "\" %8 >nul\r\nexit /b " + code + "\r\n", Encoding.Default); }; Func<List<Qso>> three = delegate { return new List<Qso> { l.Get(a), l.Get(b), l.Get(c) }; };
            make(9); Online.Begin(); string m = Online.UploadLotw(three()); check(Online.Accepted.Contains(a) && Online.Accepted.Contains(c) && Online.Refused.Contains(b) && Online.Refused.Count == 1, "LoTW, un contact laissé de côté par TQSL : lui seul n'est pas marqué (" + m + ")");
            make(8); Online.Begin(); Online.UploadLotw(three()); check(Online.Refused.Count == 3 && Online.Accepted.Count == 0, "LoTW, aucun contact signé : aucun n'est marqué"); make(11); Exception ex = null; try { Online.UploadLotw(three()); } catch (Exception x) { ex = x; } check(ex is NetDown, "LoTW, serveur injoignable : on réessaiera"); make(5); ex = null; try { Online.UploadLotw(three()); } catch (Exception x) { ex = x; } check(ex != null && !(ex is NetDown), "LoTW, erreur de TQSL : " + (ex == null ? "" : ex.Message));
            make(0); Do(w, "SendNow", Svcs("lotw"), three(), true); Finish(); check(AllSent(l, "lotw", a, b, c), "LoTW, tout est signé et envoyé : les 3 contacts sont marqués dans la base");
        }

        static void States()
        {
            PeerLog l = App.Log; SentState.Forget("essai_a", 0); check(!File.Exists(Path.Combine(App.DataDir, "qrz-essai_a.txt")) && !SentState.IsSent("qrz", 1, l), "base recréée : marques « envoyé » oubliées"); SentState.Mark("qrz", new[] { 5, 10, 15 }, l); SentState.Mark("clublog", new[] { 12 }, l); SentState.Forget("essai_a", 10);
            check(SentState.IsSent("qrz", 5, l) && SentState.IsSent("qrz", 10, l) && !SentState.IsSent("qrz", 15, l) && !SentState.IsSent("clublog", 12, l), "base restaurée : seules les marques des numéros disparus sont oubliées"); check(File.ReadAllLines(Path.Combine(App.DataDir, "qrz-essai_a.txt")).Length == 2, "le fichier des marques suit");
            SentState.Merge(5, 7, l); check(SentState.IsSent("qrz", 7, l) && !SentState.IsSent("clublog", 7, l), "contact fusionné : il reprend les marques de l'autre");
        }

        // ---------------- c : base coupée puis revenue ----------------
        static void StopDb() { try { using (MySqlClient c = Sql()) c.Exec("SHUTDOWN"); } catch { } for (int i = 0; i < 80 && Embedded.PortOpen(port); i++) Thread.Sleep(250); Thread.Sleep(500); }
        static void PartC()
        {
            PeerLog l = App.Log; DataGridView g = Get<DataGridView>(w, "grid"); string wait = Path.Combine(App.DataDir, "contacts-en-attente.adi"), refused = Path.Combine(App.DataDir, "contacts-refuses.adi"); for (int i = 0; i < 30; i++) Put(l, "F5C" + (10 + i), "2026-01-01 10:" + (10 + i) + ":00", "20m"); w.Reload();
            l.Db.Exec("ALTER TABLE " + l.TableRef() + " ADD UNIQUE KEY essai (COL_STATE)");      // de quoi faire refuser un contact par la base elle-même
            Fld(typeof(Inbox), "Retry").SetValue(null, 700); Inbox.Start(); Inbox.Add("<EOH>" + Rec("F5DIR", "20260601", "100000")); check(Wait(8000, () => l.Count("COL_CALL='F5DIR'") == 1) && Wait(2000, () => !File.Exists(wait)), "contact reçu, base en marche : enregistré, fichier d'attente retiré");
            Put(l, "F5C99", "2026-01-01 11:00:00", "20m", "STATE", "29"); Inbox.Add("<EOH>" + Rec("F5NON", "20260601", "100100", "STATE", "29") + Rec("F5OUI", "20260601", "100200", "STATE", "69")); check(Wait(8000, () => l.Count("COL_CALL='F5OUI'") == 1 && Inbox.Count == 0), "contact refusé par la base : le suivant est enregistré"); check(File.Exists(refused) && File.ReadAllText(refused).Contains("F5NON") && Alerts.All.Contains("F5NON"), "contact refusé : gardé à part et dit en rouge");
            // moteur arrêté, sans relance possible (serveur extérieur)
            w.Reload(); StopDb(); said.Clear(); w.Reload(true); check(said.Count == 0 && Alerts.All.Contains("injoignable") && g.RowCount == 33, "base arrêtée : un mot en rouge, la liste reste affichée, aucune fenêtre (" + said.Count + ")"); check(Get<ToolStripStatusLabel>(w, "lblDb").AccessibleName == "base non connectée", "base arrêtée : dit par la voix"); Inbox.Add("<EOH>" + Rec("F5AT1", "20260601", "110000", "NAME", "Zoé") + Rec("F5AT2", "20260601", "110100")); Inbox.Add("<EOH>" + Rec("F5AT3", "20260601", "110200"));
            check(Wait(9000, () => Alerts.All.Contains("en attente")) && Inbox.Count == 3 && File.Exists(wait) && File.ReadAllText(wait).Contains("Zoé"), "base arrêtée : les 3 contacts reçus sont gardés dans un fichier, et c'est dit"); Pump(300); check(w.Enabled && Forms().FindAll(f => f is BgTaskForm).Count == 0, "la fenêtre reste utilisable");
            // fiche de contact pendant l'arrêt : dit, rien de perdu
            QsoForm q = new QsoForm(null, "14250000", "SSB"); Do(w, "ShowQso", q, null); Pump(100); Get<TextBox>(q, "tCall").Text = "F5FIC"; Pump(200); said.Clear(); Do(q, "Commit"); check(!q.IsDisposed && q.Visible && said.Count > 0 && said[said.Count - 1].Contains("Gardez cette fenêtre ouverte"), "fiche validée base arrêtée : elle reste ouverte (" + (said.Count > 0 ? said[said.Count - 1].Replace("\r\n", " ") : "aucun message") + ")");
            // programme fermé et relancé base arrêtée : la file repart du fichier (l'ancien fil est vraiment parti, et son mot en rouge avec lui, comme dans un programme qui démarre)
            Thread old = Got<Thread>(typeof(Inbox), "worker"); Inbox.Stop(); Wait(9000, () => !old.IsAlive); Alerts.Clear("wait"); Got<List<Dictionary<string, string>>>(typeof(Inbox), "wait").Clear(); Fld(typeof(Inbox), "loaded").SetValue(null, false); Inbox.Start(); check(Wait(4000, () => Inbox.Count == 3), "programme relancé : les contacts en attente sont relus dans le fichier"); Inbox.Renamed("ESSAI A", "MAISON"); string on = A.Name; A.Name = "MAISON"; check(File.ReadAllText(wait).Contains("MAISON"), "journal renommé : les contacts en attente le suivent");
            Fld(typeof(Hub), "win").SetValue(null, w);      // le journal du programme : la file lui demande de se relire quand elle a rangé des contacts
            Embedded.Start(port, pass); DateTime t0 = DateTime.UtcNow; check(Wait(12000, () => !Alerts.All.Contains("en attente") && Inbox.Count == 0), "base revenue : la file se vide toute seule (" + Inbox.Count + " en attente ; mot affiché : " + Alerts.All.Replace("\r\n", " ") + ")"); using (MySqlClient db = Sql("essai_a")) { PeerLog x = new PeerLog(db, "essai_a"); check(x.Count("COL_CALL LIKE 'F5AT%'") == 3 && Val(x, "F5AT1", "COL_NAME") == "Zoé", "les 3 contacts reçus pendant l'arrêt sont dans la base"); }
            check(Wait(16000, () => !Alerts.All.Contains("injoignable")) && Wait(3000, () => g.RowCount == 36), "la liste se remet à jour toute seule en " + (DateTime.UtcNow - t0).TotalSeconds.ToString("0") + " s (" + g.RowCount + " contacts, 36 attendus)"); check(Get<ToolStripStatusLabel>(w, "lblDb").AccessibleName == "base connectée", "base revenue : dit par la voix");
            said.Clear(); Do(q, "Commit"); Pump(100); using (MySqlClient db = Sql("essai_a")) { long k = new PeerLog(db, "essai_a").Count("COL_CALL='F5FIC'"); check(k == 1 && !q.Visible, "la même fiche, validée de nouveau, est enregistrée une seule fois (" + k + ", fenêtre " + (q.Visible ? "ouverte" : "fermée") + ", " + (said.Count > 0 ? said[said.Count - 1] : "aucun message") + ")"); } check(Wait(3000, () => g.RowCount == 37), "la fiche enregistrée paraît dans la liste (" + g.RowCount + " contacts, 37 attendus)"); A.Name = on; Fld(typeof(Hub), "win").SetValue(null, null);
            // liaison coupée côté serveur (connexion oubliée pendant la nuit) : la prochaine lecture se reconnecte
            using (MySqlClient db = Sql()) foreach (string[] r in db.Query("SHOW PROCESSLIST").Rows) if (r[3] == "essai_a") try { db.Exec("KILL " + r[0]); } catch { } said.Clear(); check(w.Reload() && said.Count == 0, "connexion coupée par le serveur : reprise sans rien dire"); int before = (int)App.Log.Count("");
            using (MySqlClient db = Sql()) foreach (string[] r in db.Query("SHOW PROCESSLIST").Rows) if (r[3] == "essai_a") try { db.Exec("KILL " + r[0]); } catch { } bool err = false; try { Put(App.Log, "F5COU", "2026-07-01 10:00:00", "20m"); } catch { err = true; } long n = App.Log.Count("COL_CALL='F5COU'"); check(err ? n <= 1 : n == 1, "écriture sur une connexion coupée : jamais en double (" + n + (err ? ", erreur dite" : "") + ")"); info("contacts : " + before + " -> " + App.Log.Count(""));
            // deux journaux, un serveur éteint : l'autre reçoit quand même
            LogRef far = new LogRef { Name = "LOIN", Host = host, Port = Embedded.FreePort(3990), User = "root", Pass = "x", Schema = "loin" }; App.Logs.Add(far); HamRadioLink.Cfg.Set("wsjt.log", "LOIN"); Inbox.Add("<EOH>" + Rec("F5LOI", "20260601", "120000")); HamRadioLink.Cfg.Set("wsjt.log", "ESSAI B"); Inbox.Add("<EOH>" + Rec("F5PRE", "20260601", "120100"));
            check(Wait(12000, () => { using (MySqlClient db = Sql("essai_b")) return new PeerLog(db, "essai_b").Count("COL_CALL='F5PRE'") == 1 && Inbox.Count == 1; }), "un serveur éteint ne retient pas les contacts des autres journaux"); App.Logs.Remove(far); HamRadioLink.Cfg.Set("wsjt.log", ""); check(Wait(12000, () => Inbox.Count == 0) && App.Log.Count("COL_CALL='F5LOI'") == 1, "journal retiré de la liste : ses contacts en attente vont dans le journal affiché");
            // moteur intégré arrêté en cours de route : relancé tout seul
            App.Cfg.Set("emb.port", port); App.Cfg.Set("emb.pass", pass); StopDb(); said.Clear(); Inbox.Add("<EOH>" + Rec("F5REV", "20260601", "130000")); check(Wait(25000, () => Inbox.Count == 0) && Embedded.PortOpen(port), "moteur intégré arrêté : un contact reçu le relance"); w.Reload(true); Do(w, "Probe"); check(Wait(8000, () => !Alerts.All.Contains("injoignable") && g.RowCount > 0) && App.Log.Count("COL_CALL='F5REV'") == 1, "le contact est enregistré, la liste suit");
            Embedded.Held = true; StopDb(); bool refusedUp = false; try { Embedded.EnsureRunning(); } catch { refusedUp = true; } check(refusedUp && !Embedded.PortOpen(port), "arrêt du programme ou mise à jour du moteur : personne ne le relance"); Embedded.Held = false; Embedded.Start(port, pass);
            // liste des journaux : mots de passe particuliers
            LogRef odd = new LogRef { Name = "Été 100 %|7C", Host = "nas", Port = 3307, User = "a|b", Pass = "p|%7C%25é=;#", Schema = "s" }, back = LogRef.Parse(odd.Serialize()); check(back.Name == odd.Name && back.User == odd.User && back.Pass == odd.Pass && back.Port == 3307 && back.Schema == "s", "liste des journaux : « | » et « % » gardés dans les mots de passe"); LogRef plain = LogRef.Parse("Log|h|3306|u|50%25|s"); check(plain.Pass == "50%25", "ligne d'une version précédente lue telle quelle"); List<LogRef> two = new List<LogRef> { A, odd }; LogRef.SaveAll(two); List<LogRef> re = LogRef.LoadAll(); check(re.Count == 2 && re[1].Pass == odd.Pass, "liste écrite puis relue"); LogRef.SaveAll(App.Logs);
        }

        // ---------------- d : sauvegarde et restauration ----------------
        static void PartD()
        {
            string dir = Path.Combine(tmp, "sauvegardes"), src = Environment.GetEnvironmentVariable("HRL_ENGINE"), dumpExe = Embedded.Bin("mariadb-dump.exe"); App.Cfg.Set("bak.dir", dir); App.Cfg.Set("bak.keep", "2"); Engine(src, "mariadb-dump.exe", "mariadb.exe"); PeerLog l = App.Log; int last = 0; for (int i = 0; i < 40; i++) last = Put(l, "F5D" + (10 + i), "2026-01-01 10:" + (10 + i) + ":00", "20m", "NAME", "Zoé \\ ' \" %" + i, "COMMENT", "ligne 1\r\nligne 2 ; -- é");
            string full = Dump(l); bool ok; string[] f; List<string> say = new List<string>(); Action<string> tell = delegate(string s) { lock (say) say.Add(s); };
            foreach (string how in new[] { "mariadb-dump", "intégrée" })
            {
                if (how == "intégrée") { File.Delete(dumpExe); foreach (string x in Directory.GetFiles(dir)) File.Delete(x); }
                string m = DbBackup.One(A, out ok); f = Directory.GetFiles(dir, "*.sql"); check(ok && f.Length == 1 && DbBackup.Complete(f[0]) && Directory.GetFiles(dir, "*.tmp").Length == 0 && m.Contains("intégrée") == (how == "intégrée"), "sauvegarde " + how + " : " + m);
                // le journal change, puis on restaure
                l.Delete(new[] { 1, 2, 3 }); l.Update(5, new Qso { { "COL_NAME", "changé" } }); int extra = Put(l, "F5APR", "2026-05-01 10:00:00", "20m"); SentState.Mark("qrz", new[] { 5, extra }, l); App.Cfg.Set("auto.wm.ESSAI A", extra.ToString()); say.Clear(); bool r = DbBackup.Replace(A, f[0], tell); App.ConnectTo(A); l = App.Log;
                check(r && Dump(l) == full, "restauration " + how + " : le journal est retrouvé à l'identique (" + string.Join(" / ", say.ToArray()) + ")"); check(SentState.IsSent("qrz", 5, l) && !SentState.IsSent("qrz", extra, l) && App.Cfg.Get("auto.wm.ESSAI A", "") == last.ToString(), "restauration : marques des contacts disparus oubliées, rien à renvoyer"); check(Directory.GetFiles(dir, "*-avant-restauration.sql").Length == 1, "copie faite juste avant la restauration, gardée à part");
                // un fichier abîmé : le journal d'avant est remis
                string bad = Path.Combine(tmp, "abime.sql"), txt = File.ReadAllText(f[0], Encoding.UTF8); int at = txt.IndexOf("INSERT INTO"); File.WriteAllText(bad, txt.Substring(0, at) + "INSERT INTO `" + PeerLog.Table + "` VALUES (oups);\n", new UTF8Encoding(false)); say.Clear(); r = DbBackup.Replace(A, bad, tell); App.ConnectTo(A); l = App.Log; check(!r && Dump(l) == full, "fichier abîmé : le journal d'avant est remis en place (" + string.Join(" / ", say.ToArray()) + ")"); check(!DbBackup.Complete(bad), "fichier abîmé reconnu avant de restaurer");
                foreach (string x in Directory.GetFiles(dir, "*-avant-restauration.sql")) File.Delete(x);
            }
            File.WriteAllText(Path.Combine(tmp, "autre.sql"), "CREATE TABLE `x` (`a` int);\n"); say.Clear(); check(!DbBackup.Replace(A, Path.Combine(tmp, "autre.sql"), tell) && Dump(l) == full, "fichier sans journal : refusé, rien n'est changé (" + string.Join(" / ", say.ToArray()) + ")"); Engine(src, "mariadb-dump.exe", "mariadb.exe");
            // élagage : les 2 dernières de CE journal, celles des autres intactes
            foreach (string x in Directory.GetFiles(dir)) File.Delete(x); foreach (string n in new[] { "ESSAI A-2026-01-01_100000", "ESSAI A-2026-01-02_100000", "ESSAI A-2026-01-03_100000", "ESSAI A 2-2026-01-01_100000", "ESSAI A-bis-2026-01-01_100000", "ESSAI A-2026-01-01_100000-avant-restauration", "ESSAI A-garder" }) File.WriteAllText(Path.Combine(dir, n + ".sql"), "x"); DbBackup.One(A, out ok); List<string> left = new List<string>(); foreach (string x in Directory.GetFiles(dir)) left.Add(Path.GetFileNameWithoutExtension(x));
            check(ok && left.FindAll(x => System.Text.RegularExpressions.Regex.IsMatch(x, @"^ESSAI A-\d{4}-\d\d-\d\d_\d+$")).Count == 2 && left.Contains("ESSAI A-2026-01-03_100000") && left.Contains("ESSAI A 2-2026-01-01_100000") && left.Contains("ESSAI A-bis-2026-01-01_100000") && left.Contains("ESSAI A-garder") && left.Contains("ESSAI A-2026-01-01_100000-avant-restauration"), "copies en trop effacées, celles des autres journaux gardées (" + string.Join(", ", left.ToArray()) + ")");
            // échec : dit, et la date de la dernière réussie ne bouge pas
            string was = App.Cfg.Get("bak.last.ESSAI A", ""); LogRef ghost = new LogRef { Name = "ABSENT", Schema = "nulle_part" }; string g = DbBackup.One(ghost, out ok); check(!ok && Alerts.All.Contains("ABSENT") && App.Cfg.Get("bak.err.ABSENT", "").Length > 0 && Directory.GetFiles(dir, "ABSENT*").Length == 0, "sauvegarde en échec : dit en rouge, aucun fichier laissé (" + g + ")"); check(App.Cfg.Get("bak.last.ESSAI A", "") == was, "la dernière sauvegarde réussie de l'autre journal reste notée");
            // sauvegarde d'un AUTRE journal restaurée ici : toutes les marques sont oubliées
            using (MySqlClient db = Sql("essai_b")) { PeerLog x = new PeerLog(db, "essai_b"); for (int i = 0; i < 40; i++) Put(x, "HB9" + (100 + i), "2025-01-01 10:" + (10 + i) + ":00", "40m"); } foreach (string x in Directory.GetFiles(dir)) File.Delete(x); DbBackup.One(B, out ok); f = Directory.GetFiles(dir, "ESSAI B*.sql"); SentState.Mark("qrz", new[] { 1, 2, 3 }, l); say.Clear(); bool rr = DbBackup.Replace(A, f[0], tell); App.ConnectTo(A); l = App.Log; check(rr && Val(l, "HB9100", "COL_BAND") == "40m" && !SentState.IsSent("qrz", 1, l) && !SentState.IsSent("qrz", 3, l), "sauvegarde d'un autre journal restaurée : ses contacts ne passent pas pour déjà envoyés"); using (MySqlClient db = Sql("essai_b")) check(new PeerLog(db, "essai_b").Count("") == 40, "le journal d'origine n'a pas bougé");
            // journal rangé dans la base du serveur : ni les comptes ni les réglages du serveur ne sont touchés
            using (MySqlClient db = Sql()) LogSetup.EnsureTable(db, "mysql", Nothing); LogRef sys = new LogRef { Name = "SYS", Schema = "mysql" }; App.Logs.Add(sys); using (MySqlClient db = Sql("mysql")) Put(new PeerLog(db, "mysql"), "F5SYS", "2026-01-01 10:00:00", "20m"); DbBackup.One(sys, out ok); f = Directory.GetFiles(dir, "SYS*.sql"); string st = f.Length > 0 ? File.ReadAllText(f[0]) : ""; check(ok && st.Contains(PeerLog.Table) && !st.Contains("global_priv"), "journal dans la base « mysql » : seule sa table est sauvegardée");
            using (MySqlClient db = Sql("mysql")) { db.Exec("DELETE FROM " + PeerLog.Table); db.Exec("CREATE USER 'essai'@'localhost' IDENTIFIED BY 'x'"); } say.Clear(); rr = f.Length > 0 && DbBackup.Replace(sys, f[0], tell); using (MySqlClient db = Sql("mysql")) check(rr && new PeerLog(db, "mysql").Count("COL_CALL='F5SYS'") == 1 && db.Scalar("SELECT COUNT(*) FROM global_priv WHERE User='essai'") == "1", "restauration dans la base « mysql » : le contact revient, les comptes du serveur restent (" + string.Join(" / ", say.ToArray()) + ")"); App.Logs.Remove(sys);
            // la fenêtre du journal : supprimer, retirer, recréer sous le même nom
            SwitchTo(B); SentState.Mark("qrz", new[] { 1 }, App.Log); App.Cfg.Set("auto.wm.ESSAI B", "40"); App.Cfg.Set("bak.log", "ESSAI B"); HamRadioLink.Cfg.Set("wsjt.log", "ESSAI B"); answer = DialogResult.Yes; Do(w, "RemoveLog", B); Pump(50); check(App.CurrentLog == A && App.Logs.Count == 1 && App.Cfg.Get("auto.wm.ESSAI B", "") == "" && App.Cfg.Get("bak.log", "") == "" && HamRadioLink.Cfg.Get("wsjt.log", "") == "", "journal retiré de la liste : ses réglages partent, l'autre s'affiche"); using (MySqlClient db = Sql("essai_b")) check(new PeerLog(db, "essai_b").Count("") == 40, "journal retiré : ses contacts restent dans la base"); check(LogRef.LoadAll().Count == 1, "liste des journaux à jour sur le disque");
        }

        // ---------------- f : chaque fenêtre ouverte et fermée en boucle : rien ne reste en mémoire ----------------
        [DllImport("user32.dll")] static extern int GetGuiResources(IntPtr h, int f);
        static int Gui(int kind) { GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); Pump(20); return GetGuiResources(System.Diagnostics.Process.GetCurrentProcess().Handle, kind); }
        static void PartF()
        {
            for (int i = 0; i < 30; i++) Put(App.Log, "F5F" + (10 + i), "2026-01-01 10:" + (10 + i) + ":00", "20m"); w.Reload(); Qso one = App.Log.Get(3);
            Rig rig = new Rig(); RadioDef d = Radios.ByKey("ftdx10"); string err; rig.Connect(d, new VirtualLink(d), out err); Pump(1500);
            Dictionary<string, Func<Form>> l = Windows(rig, d, one);
            { System.Diagnostics.Stopwatch s = System.Diagnostics.Stopwatch.StartNew(); int nf = 0; foreach (System.Drawing.FontFamily ff in System.Drawing.FontFamily.Families) nf++; long t1 = s.ElapsedMilliseconds; QsoForm q = new QsoForm(null, "14250000", "SSB"); long t2 = s.ElapsedMilliseconds; q.Show(w); long t3 = s.ElapsedMilliseconds; Pump(1); long t4 = s.ElapsedMilliseconds; q.Close(); q.Dispose(); info("fiche : liste des " + nf + " polices " + t1 + " ms, construction " + (t2 - t1) + ", affichage " + (t3 - t2) + ", dessin " + (t4 - t3) + ", fermeture " + (s.ElapsedMilliseconds - t4)); }
            { DataGridView g = Get<DataGridView>(w, "grid"); g.Refresh(); System.Diagnostics.Stopwatch s = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 10; i++) g.Refresh(); info("liste du journal (" + g.Width + " x " + g.Height + ") redessinée en " + s.ElapsedMilliseconds / 10 + " ms"); }
            string pick = Environment.GetEnvironmentVariable("HRL_FENETRE");
            foreach (KeyValuePair<string, Func<Form>> kv in l)
            {
                if (pick != null && kv.Key != pick) continue; try
                {
                    if (pick != null) Sampled(kv.Key, 14, () => { for (int i = 0; i < 6; i++) Show(kv.Value); });
                    for (int i = 0; i < 2; i++) Show(kv.Value); int g = Gui(0), u = Gui(1); System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 10; i++) Show(kv.Value); long ms = sw.ElapsedMilliseconds; int g2 = Gui(0), u2 = Gui(1); if (g2 - g >= 6 || u2 - u >= 6) { g = g2; u = u2; for (int i = 0; i < 10; i++) Show(kv.Value); g2 = Gui(0); u2 = Gui(1); }      // réserve de polices de Windows qui se remplit : seule une hausse qui continue compte
                    check(g2 - g < 6 && u2 - u < 6, kv.Key + " : ouverte et fermée 10 fois, il reste " + (g2 - g) + " objets de dessin et " + (u2 - u) + " fenêtres"); info(kv.Key + " : " + g + " -> " + g2 + ", " + u + " -> " + u2 + ", " + ms / 10 + " ms par ouverture");
                }
                catch (Exception ex) { check(false, kv.Key + " : " + Inner(ex)); }
            }
            rig.Disconnect();
        }
        static Dictionary<string, Func<Form>> Windows(Rig rig, RadioDef d, Qso one)
        {
            Dictionary<string, Func<Form>> l = new Dictionary<string, Func<Form>>();
            l["fiche neuve"] = () => new QsoForm(null, "14250000", "SSB"); l["fiche d'un contact"] = () => new QsoForm(one, "", ""); l["ouvrir une base"] = () => new DbForm(); l["moteur"] = () => new EngineForm(); l["assistant"] = () => new SetupForm(); l["diplômes"] = () => new AwardsForm();
            l["alertes DX"] = () => new AlertForm(); l["ports"] = () => new PortsForm(); l["rotor"] = () => new RotorForm(() => one); l["calage du rotor"] = () => new CalibForm(); l["couleurs"] = () => new ColorsForm(); l["une couleur"] = () => new ColorPicker("Essai", System.Drawing.Color.Red); l["thèmes"] = () => new ThemePicker(Nop); l["service ajouté"] = () => new CustomSvcForm(new CustomSvc());
            l["sauvegarde"] = () => new DbBackupForm(w); l["restauration"] = () => new DbRestoreForm(w); l["recherche"] = () => new SearchForm(w); l["nouveau journal"] = () => new NewLogForm(); l["langue du journal"] = () => new LangForm(); l["services"] = () => new OnlineForm(); l["ménage QRZ"] = () => new QrzCleanForm(); l["envoi automatique"] = () => new AutoSendDlg(w);
            l["pays"] = () => new CountryPickForm(); l["spot"] = () => new SpotForm("F5ABC", 14200, "essai"); l["ma station"] = () => new StationForm(); l["cluster"] = () => new ClusterForm();
            l["alertes du poste"] = () => new AlertsForm(); l["moniteur CAT"] = () => new MonitorForm(rig); l["saisie de fréquence"] = () => (Form)Activator.CreateInstance(typeof(FreqPad), Any, null, new object[] { "Essai", 14200.0, 60000.0 }, null); l["mémoires"] = () => new MemListForm(rig); l["menus du poste"] = () => new MenuDlg(rig); l["égaliseur"] = () => new MicEqForm(rig);
            l["étalonnage"] = () => new CalDlg(rig); l["étalonnage du ROS"] = () => new SwrCalDlg(rig); l["étalonnage d'un bouton"] = () => new KnobCalDlg(rig, "pwr"); l["paramètres"] = () => new OptionsDlg(rig, () => 0); l["exporter"] = () => new ExportDlg(d, rig); l["ajouter un poste"] = () => new AddDialog(d); l["élément de la face"] = () => new CmdEditor(d.Find("pwr"), rig);
            return l;
        }

        // ---------------- w : le journal au clavier, avec la voix ----------------
        static void PartW()
        {
            Put(App.Log, "F5VVV", DateTime.Now.Year + "-01-01 10:10:00", "20m", "NAME", "JEAN", "COUNTRY", "FRANCE", "RST_SENT", "59", "RST_RCVD", "57", "GRIDSQUARE", "JN18DU"); Put(App.Log, "F4XYZ", DateTime.Now.Year + "-01-02 11:20:00", "40m", "NAME", "PAUL", "COUNTRY", "FRANCE"); Put(App.Log, "HB9ABC", DateTime.Now.Year + "-01-03 12:30:00", "15m", "NAME", "URS", "COUNTRY", "SWITZERLAND"); w.Reload(); if (Environment.GetEnvironmentVariable("HRL_FENETRE") == "cluster") { DxCluster.ShowStrip = DxCluster.ShowFrames = true; ((LogbookForm)w).ApplyCluster(); string[] c = { "K1XYZ", "F5ABC", "JA1XYZ" }; double[] f = { 14260, 14025, 14195 }; lock (DxCluster.Spots) for (int i = 0; i < 3; i++) DxCluster.Spots.Add(new Spot { Call = c[i], Khz = f[i], Band = "20m", Spotter = "F4JKL", Comment = "CQ", Time = "1200Z" }); } Pump(1200);
            Func<string, string, MessageBoxButtons, DialogResult> no = HamRadioLink.MessageBox.Fake; HamRadioLink.MessageBox.Fake = null; try { VoiceWindowsTest.Journal(w, check, info, Pump); } finally { HamRadioLink.MessageBox.Fake = no; }
        }
        // ---------------- v : la voix dans toutes les fenêtres ----------------
        internal static Form Owner { get { return w; } }
        static void PartV()
        {
            Put(App.Log, "F5VVV", "2026-01-01 10:10:00", "20m"); Put(App.Log, "F4XYZ", "2026-01-02 11:20:00", "40m"); w.Reload(); Rig rig = new Rig(); RadioDef d = Radios.ByKey("ftdx10"); string err; rig.Connect(d, new VirtualLink(d), out err); Pump(1500); try { VoiceFormsTest.Walk(Windows(rig, d, App.Log.Get(3)), rig, d, App.Log.Get(3), check, info, Pump); } finally { rig.Disconnect(); }
        }

        // ---------------- g : textes coupés ou posés l'un sur l'autre, dans chaque langue ----------------
        static void PartG()
        {
            Put(App.Log, "F5GGG", "2026-01-01 10:10:00", "20m"); w.Reload(); Qso one = App.Log.Get(3); Rig rig = new Rig(); RadioDef d = Radios.ByKey("ftdx10"); string err; rig.Connect(d, new VirtualLink(d), out err); Pump(1500);
            string pick = Environment.GetEnvironmentVariable("HRL_FENETRE"); Dictionary<string, Func<Form>> l = Windows(rig, d, one);
            if (Tr.Code != "fr") foreach (string x in FrenchIn(w)) if (seenFr.Add(x)) info(Tr.Code + ", fenêtre du journal, en français : " + x.Replace("\r", "").Replace("\n", " / "));
            try
            {
                foreach (string lang in (Environment.GetEnvironmentVariable("HRL_LANGUES") ?? "fr,en").Split(','))
                {
                    Tr.Code = lang; foreach (KeyValuePair<string, Func<Form>> kv in l)
                    {
                        if (pick != null && kv.Key != pick) continue; try
                        {
                            Form f = kv.Value(); f.StartPosition = FormStartPosition.Manual; f.Show(w); Pump(120); List<string> bad = new List<string>(); Cut(f, bad); if (lang != "fr") foreach (string x in FrenchIn(f)) if (seenFr.Add(x)) info(lang + ", " + kv.Key + ", en français : " + x.Replace("\r", "").Replace("\n", " / ")); string shots = Environment.GetEnvironmentVariable("HRL_PHOTO"); if (!string.IsNullOrEmpty(shots)) { try { Directory.CreateDirectory(shots); Ui.Snap(f, Path.Combine(shots, lang + "-" + kv.Key.Replace(' ', '_').Replace("'", "") + ".png")); } catch { } } f.Close(); if (!f.IsDisposed) f.Dispose(); Pump(5);
                            check(bad.Count == 0, lang + ", " + kv.Key + (bad.Count == 0 ? " : tous les textes sont entiers" : " : " + bad.Count + " texte(s) coupé(s)\r\n        " + string.Join("\r\n        ", bad.ToArray())));
                        }
                        catch (Exception ex) { check(false, lang + ", " + kv.Key + " : " + Inner(ex)); }
                    }
                }
            }
            finally { Tr.Code = "fr"; rig.Disconnect(); }
        }
        // Textes restés en français dans une fenêtre affichée dans une autre langue (relevé, pas un échec : les fenêtres du poste sont en français)
        static readonly HashSet<string> seenFr = new HashSet<string>();
        static List<string> FrenchIn(Form f)
        {
            List<string> all = new List<string>(), r = new List<string>(); all.Add(f.Text); Action<Control> walk = null; Action<ToolStripItemCollection> menu = null;
            menu = l => { foreach (ToolStripItem i in l) { all.Add(i.Text); all.Add(i.ToolTipText); ToolStripDropDownItem d = i as ToolStripDropDownItem; if (d != null) menu(d.DropDownItems); } };
            walk = c =>
            {
                foreach (Control k in c.Controls)
                {
                    if (!(k is TextBoxBase) || ((TextBoxBase)k).ReadOnly) all.Add(k.Text); ComboBox b = k as ComboBox; if (b != null) foreach (object o in b.Items) all.Add(Convert.ToString(o)); ListView v = k as ListView; if (v != null) { foreach (ColumnHeader h in v.Columns) all.Add(h.Text); foreach (ListViewItem i in v.Items) foreach (ListViewItem.ListViewSubItem q in i.SubItems) all.Add(q.Text); }
                    ListBox m = k as ListBox; if (m != null) foreach (object o in m.Items) all.Add(m.GetItemText(o)); DataGridView g = k as DataGridView; if (g != null) foreach (DataGridViewColumn h in g.Columns) { all.Add(h.HeaderText); all.Add(h.ToolTipText); } ToolStrip t = k as ToolStrip; if (t != null) menu(t.Items); walk(k);
                }
            };
            walk(f); foreach (string s in all) if (!string.IsNullOrEmpty(s) && System.Text.RegularExpressions.Regex.IsMatch(s, "[éèêàùçôîâûœ]|\\b(le|la|les|des|du|un|une|et|ou|pour|dans|avec|sur|par|pas|est|aucun|choisir|fichier|journal|dossier|poste|nom|mot|jour|tous|toutes|annuler|fermer|envoi|ouvrir|supprimer|ajouter|vitesse|adresse)\\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase)) r.Add(s);
            return r;
        }
        static void Cut(Control root, List<string> bad)
        {
            foreach (Control c in root.Controls)
            {
                if (!c.Visible) continue; Cut(c, bad); string t = c.Text ?? ""; if (t.Trim().Length == 0 || t.Length > 1500) continue; string who = c.GetType().Name + " « " + (t.Length > 60 ? t.Substring(0, 60) + "…" : t).Replace("\r", "").Replace("\n", " / ") + " » ";
                bool btn = c is Button, box = c is CheckBox || c is RadioButton; Label lb = c as Label; if (!btn && !box && lb == null) continue;
                if (btn || box)
                {
                    int room = c.Width - (btn ? 6 : 19); Size one = TextRenderer.MeasureText(t, c.Font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding); if (one.Width <= room || c.AutoSize) { if (!c.AutoSize) continue; }
                    else { Size many = TextRenderer.MeasureText(t, c.Font, new Size(room, int.MaxValue), TextFormatFlags.NoPadding | TextFormatFlags.WordBreak); if (many.Width > room + 1 || many.Height > c.Height - (btn ? 4 : 0)) bad.Add(who + one.Width + " > " + room + " (hauteur " + many.Height + " / " + c.Height + ")"); continue; }
                }
                else if (!lb.AutoSize) { if (lb.AutoEllipsis) continue; Size n = TextRenderer.MeasureText(t, c.Font, new Size(c.Width, int.MaxValue), TextFormatFlags.WordBreak); if (n.Height > c.Height + 3 || n.Width > c.Width + 6) bad.Add(who + n.Width + " x " + n.Height + " dans " + c.Width + " x " + c.Height); continue; }
                // taille automatique : ne doit ni sortir de la fenêtre ni passer sur un voisin
                if (c.Dock == DockStyle.None && c.Parent.ClientSize.Width > 50 && c.Right > c.Parent.ClientSize.Width + 2 && !(c.Parent is ScrollableControl && ((ScrollableControl)c.Parent).AutoScroll)) bad.Add(who + "sort de " + (c.Right - c.Parent.ClientSize.Width) + " à droite");
                foreach (Control o in c.Parent.Controls) if (o != c && o.Visible && !(o is GroupBox) && !(o is Panel) && !(o is TabControl)) { Rectangle r = Rectangle.Intersect(o.Bounds, c.Bounds); if (r.Width > 3 && r.Height > 4 && (o.Text ?? "").Length + (o is Label ? 0 : 1) > 0) bad.Add(who + "recouvre " + o.GetType().Name + " « " + (o.Text ?? "") + " » de " + r.Width + " x " + r.Height); }
            }
        }
        // Où passe le temps du fil d'interface pendant « run » : une photo de la pile toutes les 5 ms, comptée par fonction du programme (la plus proche du sommet) et par chemin
        static void Sampled(string what, int top, Action run)
        {
            Thread ui = Thread.CurrentThread; bool stop = false; int n = 0; Dictionary<string, int> own = new Dictionary<string, int>(), path = new Dictionary<string, int>(), sys = new Dictionary<string, int>();
            Thread t = new Thread(delegate()
            {
                while (!stop)
                {
                    Thread.Sleep(5); System.Diagnostics.StackTrace st = null;
#pragma warning disable 618
                    try { ui.Suspend(); try { st = new System.Diagnostics.StackTrace(ui, false); } finally { ui.Resume(); } } catch { }
#pragma warning restore 618
                    if (st == null) continue; n++; string first = null; List<string> p = new List<string>(), y = new List<string>();
                    foreach (System.Diagnostics.StackFrame f in st.GetFrames() ?? new System.Diagnostics.StackFrame[0]) { MethodBase m = f.GetMethod(); if (m == null || m.DeclaringType == null) continue; string s = m.DeclaringType.Name + "." + m.Name; if (first == null) first = s; if (y.Count < 16 && !s.StartsWith("Gdip") && !s.StartsWith("Control.") && !s.StartsWith("NativeWindow") && !s.StartsWith("ControlNativeWindow")) y.Add(s); if ((m.DeclaringType.FullName ?? "").StartsWith("HamRadioLink") && !s.StartsWith("BaseTest")) { if (p.Count < 3) p.Add(s); } }
                    string k = p.Count > 0 ? p[0] : "(système) " + first; int c; own[k] = own.TryGetValue(k, out c) ? c + 1 : 1; k = string.Join(" < ", p.ToArray()) + " [" + first + "]"; path[k] = path.TryGetValue(k, out c) ? c + 1 : 1; k = string.Join(" < ", y.ToArray()); sys[k] = sys.TryGetValue(k, out c) ? c + 1 : 1;
                }
            }) { IsBackground = true };
            t.Start(); System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew(); try { run(); } finally { stop = true; t.Join(500); } info(what + " : " + sw.ElapsedMilliseconds + " ms, " + n + " photos");
            foreach (Dictionary<string, int> d in new[] { own, path, sys }) { List<KeyValuePair<string, int>> l = new List<KeyValuePair<string, int>>(d); l.Sort((a, b) => b.Value - a.Value); for (int i = 0; i < Math.Min(top, l.Count); i++) info("   " + (100.0 * l[i].Value / Math.Max(1, n)).ToString("0") + " % " + l[i].Key); info("   --"); }
        }
        static void Nop() { }
        static void Show(Func<Form> make) { Form f = make(); f.StartPosition = FormStartPosition.Manual; f.Show(w); Pump(40); f.Close(); if (!f.IsDisposed) f.Dispose(); Pump(5); }

        // ---------------- e : fiche de contact, ouverture d'une base, rotor ----------------
        static void PartE()
        {
            foreach (string x in new[] { "7.074=7074000", "7,0742=7074200", "7074=7074000", "7 074 200=7074200", "7.074.200=7074200", "14.074.5=14074500", "1296.2=1296200000", "3500=3500000", "10120=10120000", "10368.1=10368100000", "14074000=14074000", "145500=145500000", "145.500=145500000", "14074 kHz=14074000", "7.1 MHz=7100000", "10.368 GHz=10368000000", "50313=50313000", "432.174=432174000", "0=0", "=0", "abc=-1", "7.0.7.4=-1", "-7=-1", "14,074,000=14074000" })
            { string t = x.Substring(0, x.LastIndexOf('=')); long want = long.Parse(x.Substring(x.LastIndexOf('=') + 1)), got = QsoForm.ParseFreq(t, ""); check(got == want, "fréquence écrite « " + t + " » : " + got + (got == want ? "" : " au lieu de " + want)); }
            check(QsoForm.ParseFreq("10120", "3cm") == 10120000000 && QsoForm.ParseFreq("10120", "30m") == 10120000, "la bande choisie départage : 10120 en 3 cm ou en 30 m");
            NewContact(); OldContact(); OpenBase(); RotorTest();
        }
        static QsoForm Card(Qso q, string hz, string mode) { QsoForm f = new QsoForm(q, hz, mode) { StartPosition = FormStartPosition.Manual }; f.Show(w); Pump(150); return f; }
        static void Type(QsoForm f, string box, string text) { Get<TextBox>(f, box).Text = text; }
        static void NewContact()
        {
            PeerLog l = App.Log; QsoForm f = Card(null, "14250000", "SSB"); Type(f, "tCall", "ja1abc"); Do(f, "Commit"); Pump(60); Qso q = (Qso)Row(l, "COL_CALL='JA1ABC'"); double d; double.TryParse(q.S("COL_DISTANCE"), NumberStyles.Float, CultureInfo.InvariantCulture, out d);
            check(!f.Visible && q.S("COL_COUNTRY") == "Japan" && q.S("COL_CQZ") == "25" && q.S("COL_FREQ") == "14250000" && q.S("COL_BAND") == "20m", "validé aussitôt l'indicatif tapé : pays, zone, fréquence et bande enregistrés"); check(d > 9500 && d < 10500, "distance sans locator, d'après le centre du pays : " + d + " km (Brest - Japon : environ 10 000)");
            double la, lo; Geo.MyPos(out la, out lo); info("azimut vers le Japon : " + Geo.Bearing(la, lo, 36.40, 138.38).ToString("0") + "°"); foreach (string[] t in new[] { new[] { "K1ABC", "FN42" }, new[] { "LU1AAA", "" }, new[] { "F5ABC", "JN18DU" } })
            {
                f = Card(null, "21200000", "SSB"); Type(f, "tCall", t[0]); Do(f, "OnCallLeft"); if (t[1].Length > 0) { Type(f, "tLoc", t[1]); Pump(50); } string km = Get<TextBox>(f, "tDist").Text, az = Get<TextBox>(f, "tAz").Text; double r = t[0][0] == 'K' ? 290 : t[0][0] == 'L' ? 225 : 88, a; double.TryParse(az.Replace("°", ""), out a);
                check(Math.Abs(a - r) < 12, "azimut de " + t[0] + (t[1].Length > 0 ? " en " + t[1] : ", sans locator") + " : " + az + " (attendu vers " + r + "°), " + km + " km"); f.Close();
            }
            f = Card(null, "", ""); Type(f, "tCall", "F5FRQ"); Type(f, "tFreq", "n'importe quoi"); said.Clear(); Do(f, "Commit"); check(f.Visible && said.Count == 1 && l.Count("COL_CALL='F5FRQ'") == 0, "fréquence illisible : dit, rien n'est enregistré"); Type(f, "tFreq", "10368.1"); Get<ComboBox>(f, "cBand").Text = "3cm"; Do(f, "Commit"); Pump(50); q = (Qso)Row(l, "COL_CALL='F5FRQ'"); check(q.S("COL_FREQ") == "0" && q.S("COL_COMMENT").Contains("10368.1 MHz") && q.S("COL_BAND") == "3cm", "fréquence trop grande pour la base : notée dans le commentaire (« " + q.S("COL_COMMENT") + " »)");
            f = Card(null, "7074000", "SSB"); Type(f, "tCall", ""); said.Clear(); Do(f, "Commit"); check(f.Visible && said.Count == 1, "indicatif absent : dit"); f.Close();
            // minuit : le début remis à maintenant change aussi la date
            f = Card(null, "7074000", "SSB"); DateTimePicker dd = Get<DateTimePicker>(f, "dDate"); dd.Value = DateTime.UtcNow.Date.AddDays(-1); Do(f, "StartNow"); check(dd.Value.Date == DateTime.UtcNow.Date, "F2 : la date suit l'heure"); f.Close(); check(f.IsDisposed, "fiche fermée");
        }
        static void OldContact()
        {
            PeerLog l = App.Log; int id = Put(l, "F5VUE", "2026-02-01 10:00:00", "20m", "NAME", "Jean", "FREQ", "14250123", "QSL_RCVD", "V", "SUBMODE", "USB", "NOTES", "ligne 1\r\nligne 2", "TIME_OFF", "2026-02-01 10:07:00", "USER_DEFINED_1", "gardé"); Qso was = l.Get(id);
            QsoForm f = Card(was, null, null); Do(f, "Commit"); Pump(50); Qso now = l.Get(id); List<string> ch = new List<string>(); foreach (KeyValuePair<string, string> kv in was) if (kv.Value != now[kv.Key]) ch.Add(kv.Key); check(ch.Count == 0, "fiche ouverte puis validée sans rien toucher : aucune colonne ne change" + (ch.Count > 0 ? " sauf " + string.Join(", ", ch.ToArray()) : ""));
            f = Card(l.Get(id), null, null); l.Update(id, new Qso { { "COL_LOTW_QSL_RCVD", "Y" }, { "COL_QTH", "Brest" } }); Type(f, "tName", "Jeanne"); Do(f, "Commit"); Pump(50); now = l.Get(id); check(now.S("COL_NAME") == "Jeanne" && now.S("COL_LOTW_QSL_RCVD") == "Y" && now.S("COL_QTH") == "Brest" && now.S("COL_QSL_RCVD") == "V" && now.S("COL_USER_DEFINED_1") == "gardé", "seul le nom, changé dans la fiche, est écrit : une QSL reçue entre-temps n'est pas effacée");
            Do(w, "DoUndo", true); now = l.Get(id); check(now.S("COL_NAME") == "Jean" && now.S("COL_LOTW_QSL_RCVD") == "Y", "annuler ne remet que le nom"); int sans = Put(l, "F5SFI", "2026-02-01 11:00:00", "20m"); f = Card(l.Get(sans), null, null); Type(f, "tName", "X"); Do(f, "Commit"); Pump(50); check(!l.Get(sans).S("COL_TIME_OFF").StartsWith(DateTime.UtcNow.ToString("yyyy-MM-dd")), "contact sans heure de fin : elle ne devient pas l'heure actuelle (« " + l.Get(sans).S("COL_TIME_OFF") + " »)");
        }
        static void OpenBase()
        {
            string set = App.Cfg.Get("db.host", "") + App.Cfg.Get("db.port", "") + App.Cfg.Get("db.user", "") + App.Cfg.Get("db.pass", "") + App.Cfg.Get("db.schema", ""); int n = App.Logs.Count; DbForm f = new DbForm { StartPosition = FormStartPosition.Manual }; f.Show(w); Pump(300); Wait(8000, () => !Get<bool>(f, "busy")); string rep = Get<TextBox>(f, "report").Text; check(rep.Contains("Tout est prêt"), "« Ouvrir une base » : la base en service est reconnue");
            Get<TextBox>(f, "pass").Text = "faux"; Get<TextBox>(f, "schema").Text = "nouvelle"; Get<TextBox>(f, "name").Text = "NOUVEAU"; said.Clear(); Do(f, "Go"); check(said.Count == 1 && !f.IsDisposed && App.Logs.Count == n && set == App.Cfg.Get("db.host", "") + App.Cfg.Get("db.port", "") + App.Cfg.Get("db.user", "") + App.Cfg.Get("db.pass", "") + App.Cfg.Get("db.schema", "") && App.Log.Count("") >= 0, "mot de passe faux : dit, aucun réglage ne change");
            Get<TextBox>(f, "pass").Text = pass; Do(f, "Go"); Pump(80); check(App.Logs.Count == n + 1 && App.CurrentLog.Name == "NOUVEAU" && App.Log.Schema == "nouvelle" && App.CurrentLog.Host == "", "bonne réponse : la base est créée, un onglet de plus, les autres journaux restent"); check(LogRef.LoadAll().Count == n + 1, "liste des journaux enregistrée");
            f = new DbForm { StartPosition = FormStartPosition.Manual }; f.Show(w); Pump(200); Wait(8000, () => !Get<bool>(f, "busy")); Get<TextBox>(f, "schema").Text = "essai_a"; Get<TextBox>(f, "name").Text = "AUTRE NOM"; Do(f, "Go"); Pump(80); check(App.Logs.Count == n + 1 && App.CurrentLog == A, "base qui a déjà son onglet : c'est lui qui s'ouvre, pas un second");
            // serveur principal changé : les autres journaux gardent le leur
            LogRef z = new LogRef { Name = "Z", Schema = "z" }; App.Logs.Add(z); App.SetMain("192.0.2.9", 3306, "u", "p"); string h, u, p; int pt; App.ServerOf(z, out h, out pt, out u, out p); check(h == host && pt == port && p == pass, "serveur principal changé : les journaux existants gardent leur serveur"); App.SetMain(host, port, "root", pass); App.Logs.Remove(z);
        }

        // Faux serveur de rotor (commandes texte), et trames des contrôleurs SPID
        static void RotorTest()
        {
            bool rd, fr; Rotor.SpidCheck(out rd, out fr); check(rd && fr, "SPID : position lue et consigne écrite comme dans les exemples publiés"); System.Net.Sockets.TcpListener ls = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0); ls.Start(); int tp = ((System.Net.IPEndPoint)ls.LocalEndpoint).Port; List<string> got = new List<string>(); string reply = "RPRT 0\n"; double at = 123; bool cut = false, quit = false;
            Thread th = new Thread(delegate() { while (!quit) { try { using (System.Net.Sockets.TcpClient c = ls.AcceptTcpClient()) using (StreamReader r = new StreamReader(c.GetStream())) { Stream o = c.GetStream(); string line; while ((line = r.ReadLine()) != null) { lock (got) got.Add(line.Trim()); if (cut) { cut = false; break; } string a = line.Trim(); if (a == "p" || a.EndsWith("get_pos")) a = at.ToString("0.000000", CultureInfo.InvariantCulture) + "\n0.000000\n"; else { if (reply.Length > 0 && reply.EndsWith("0\n") && (a.StartsWith("P ") || a.StartsWith("set_pos") || a.StartsWith("\\set_pos"))) double.TryParse(a.Split(' ')[1], NumberStyles.Float, CultureInfo.InvariantCulture, out at); a = reply; } byte[] b = Encoding.ASCII.GetBytes(a); if (b.Length > 0) o.Write(b, 0, b.Length); } } } catch { if (quit) return; } } }) { IsBackground = true }; th.Start();
            RotorModel net = Rotor.Models.Find(m => m.Proto.ToString().IndexOf("Net", StringComparison.OrdinalIgnoreCase) >= 0 || m.Proto.ToString().IndexOf("Rotctl", StringComparison.OrdinalIgnoreCase) >= 0 || m.Proto.ToString().IndexOf("Tcp", StringComparison.OrdinalIgnoreCase) >= 0); if (net == null) { check(false, "modèle de rotor réseau introuvable"); return; }
            App.Cfg.Set("rotor.model", net.ToString()); App.Cfg.Set("rotor.host", "127.0.0.1"); App.Cfg.Set("rotor.tport", tp.ToString()); if (Rotor.Current == null || Rotor.Current.Proto != net.Proto) { info("modèle de rotor non pris : " + net); } double az; bool okr = Rotor.ReadSync(out az); check(okr && Math.Abs(az - 123) < 0.6, "rotor réseau : position lue (" + az + "°)");
            Rotor.GotoSync(200); check(Math.Abs(at - 200) < 0.6, "rotor réseau : ordre reçu (" + at + "°)"); reply = "RPRT -1\n"; string e = ""; try { Rotor.GotoSync(90); } catch (Exception ex) { e = ex.Message; } check(e.Length > 0, "ordre refusé par le serveur : dit (" + e + ")"); reply = "RPRT 0\n"; lock (got) check(got.FindAll(x => x.Contains("90.0")).Count == 1, "ordre refusé : envoyé une seule fois"); Rotor.ReadSync(out az); cut = true; e = ""; try { Rotor.GotoSync(45); } catch (Exception ex) { e = ex.Message; } check(e.Length == 0 && Math.Abs(at - 45) < 0.6, "liaison coupée : reconnexion et ordre envoyé" + (e.Length > 0 ? " (" + e + ")" : "")); Rotor.StopSync(); check(got.Exists(x => x == "S" || x.EndsWith("stop")), "arrêt envoyé");
            // suivi automatique : un ordre raté est renvoyé
            quit = true; ls.Stop(); Rotor.Disconnect(); e = ""; try { Rotor.GotoSync(10); } catch (Exception ex) { e = ex.Message; } check(e.Length > 0, "serveur arrêté : dit (" + e + ")"); App.Cfg.Set("rotor.model", "");
        }
    }
}
