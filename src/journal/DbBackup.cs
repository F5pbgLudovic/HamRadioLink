using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace HamRadioLink.Journal
{
    // Sauvegarde de la base MariaDB du journal avec l'outil de sauvegarde du serveur (mysqldump / mariadb-dump) : un fichier .sql daté par journal,
    // dans le dossier choisi, avec un nombre de copies conservé. Automatique (à la fermeture / chaque jour / semaine / mois) si la case est cochée.
    // Réglages settings.ini : bak.dir, bak.keep, bak.auto (0/1), bak.mode (0 fermeture, 1 jour, 2 semaine, 3 mois), bak.log ("" = tous), bak.dump (outil choisi à la main), bak.last.<journal> (dernière réussie), bak.err.<journal> (dernier échec, vide si tout va bien).
    public static class DbBackup
    {
        public static readonly string[] ModeNames = { "À la fermeture du programme", "Chaque jour", "Chaque semaine", "Chaque mois" };
        static volatile bool busy; static int running; static System.Windows.Forms.Timer tm;
        public static string Dir { get { string d = App.Cfg.Get("bak.dir", ""); return d.Length > 0 ? d : Path.Combine(App.DataDir, "sauvegardes"); } }
        public static int Keep { get { return Math.Max(1, App.Cfg.GetInt("bak.keep", 7)); } }

        // outil de sauvegarde : réglage manuel, moteur intégré, dossier du service Windows MariaDB/MySQL, Program Files
        public static string FindDump() { return FindTool(true); }
        public static string FindClient() { return FindTool(false); }
        static string FindTool(bool dumpTool)
        {
            string m = App.Cfg.Get("bak.dump", ""); if (m.Length > 0 && File.Exists(m)) { if (dumpTool) return m; string md = Path.GetDirectoryName(m); foreach (string x in new string[] { "mariadb.exe", "mysql.exe" }) if (File.Exists(Path.Combine(md, x))) return Path.Combine(md, x); }
            List<string> dirs = new List<string>();
            try { dirs.Add(Path.Combine(Embedded.EngineDir, "bin")); } catch { }
            if (App.Cfg.GetBool("test.nosystem", false)) { foreach (string d in dirs) foreach (string x in dumpTool ? new string[] { "mariadb-dump.exe", "mysqldump.exe" } : new string[] { "mariadb.exe", "mysql.exe" }) { try { string p = Path.Combine(d, x); if (File.Exists(p)) return p; } catch { } } return null; }   // essais : comme si aucun MariaDB n'était installé
            try
            {
                using (Microsoft.Win32.RegistryKey svc = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services"))
                    if (svc != null)
                        foreach (string n in svc.GetSubKeyNames())
                        {
                            if (n.IndexOf("maria", StringComparison.OrdinalIgnoreCase) < 0 && n.IndexOf("mysql", StringComparison.OrdinalIgnoreCase) < 0) continue;
                            using (Microsoft.Win32.RegistryKey k = svc.OpenSubKey(n))
                            {
                                string img = (k == null ? null : k.GetValue("ImagePath") as string) ?? ""; img = img.Trim();
                                string exe = img.StartsWith("\"") ? (img.IndexOf('"', 1) > 0 ? img.Substring(1, img.IndexOf('"', 1) - 1) : img.Substring(1)) : (img.IndexOf(".exe", StringComparison.OrdinalIgnoreCase) > 0 ? img.Substring(0, img.IndexOf(".exe", StringComparison.OrdinalIgnoreCase) + 4) : img);
                                try { if (exe.Length > 0) dirs.Add(Path.GetDirectoryName(exe)); } catch { }
                            }
                        }
            }
            catch { }
            foreach (string pf in new string[] { Environment.GetEnvironmentVariable("ProgramFiles"), Environment.GetEnvironmentVariable("ProgramFiles(x86)") })
            {
                if (string.IsNullOrEmpty(pf)) continue;
                try { foreach (string d in Directory.GetDirectories(pf)) { string n = Path.GetFileName(d); if (n.StartsWith("MariaDB", StringComparison.OrdinalIgnoreCase) || n.StartsWith("MySQL", StringComparison.OrdinalIgnoreCase)) dirs.Add(Path.Combine(d, "bin")); } } catch { }
            }
            foreach (string d in dirs) foreach (string x in dumpTool ? new string[] { "mariadb-dump.exe", "mysqldump.exe" } : new string[] { "mariadb.exe", "mysql.exe" }) { try { string p = Path.Combine(d, x); if (File.Exists(p)) return p; } catch { } }
            return null;
        }

        static string Safe(string s) { foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_'); return s.Trim().Length == 0 ? "journal" : s.Trim(); }
        // Journal rangé dans une base du serveur lui-même (« mysql »…) : seule sa table est sauvegardée et restaurée, jamais les comptes ni les réglages du serveur
        static readonly string[] SysSchemas = { "mysql", "information_schema", "performance_schema", "sys" };
        static bool Sys(LogRef l) { return Array.IndexOf(SysSchemas, l.Schema.ToLowerInvariant()) >= 0; }
        const string Before = "-avant-restauration", Stamp = @"-\d{4}-\d\d-\d\d_\d{4}(\d\d)?";

        // Sauvegarde un journal ; renvoie un message, ok = réussite, file = le fichier écrit. before : copie prise juste avant une restauration, gardée à part des sauvegardes ordinaires.
        public static string One(LogRef l, out bool ok, bool prune = true) { string f; return One(l, out ok, out f, false, prune); }
        static string One(LogRef l, out bool ok, out string file, bool before, bool prune)
        {
            Interlocked.Increment(ref running); string m;   // compté : à la fermeture du programme on attend la fin (OnQuit), jamais de fichier .sql coupé en deux
            try { m = OneCore(l, out ok, out file, before, prune); }
            catch (Exception ex) { ok = false; file = null; m = l.Name + " : " + ex.Message; }
            finally { Interlocked.Decrement(ref running); }
            HamRadioLink.CatLog.Event("sauvegarde", (ok ? "OK — " : "ERREUR — ") + m); if (before) return m;
            if (ok) { App.Cfg.Set("bak.last." + l.Name, DateTime.Now.Ticks.ToString()); App.Cfg.Set("bak.err." + l.Name, ""); Alerts.Clear("bak." + l.Name); }
            else { App.Cfg.Set("bak.err." + l.Name, DateTime.Now.ToString("dd/MM/yyyy HH:mm") + " : " + m.Replace('\r', ' ').Replace('\n', ' ')); Alert(l); }
            App.Cfg.Save(); return m;
        }
        static void Alert(LogRef l) { string e = App.Cfg.Get("bak.err." + l.Name, ""); if (e.Length > 0) Alerts.Set("bak." + l.Name, Tr.T("Sauvegarde du journal en échec, ") + e); }
        static string OneCore(LogRef l, out bool ok, out string file, bool before, bool prune)
        {
            string dir = Dir, name = Safe(l.Name), end = (before ? Before : "") + ".sql", why = null, dump = FindDump(); Directory.CreateDirectory(dir);
            for (; ; Thread.Sleep(300)) { file = Path.Combine(dir, name + "-" + DateTime.Now.ToString("yyyy-MM-dd_HHmmss", System.Globalization.CultureInfo.InvariantCulture) + end); if (!File.Exists(file)) break; }
            foreach (string t in Directory.GetFiles(dir, name + "-*.sql.tmp")) try { if (File.GetLastWriteTimeUtc(t) < DateTime.UtcNow.AddHours(-12)) File.Delete(t); } catch { }      // reste d'une sauvegarde coupée (PC arrêté)
            string host, user, pass, tmp = file + ".tmp"; int port; App.ServerOf(l, out host, out port, out user, out pass); Embedded.Wake(host, port);
            try
            {
                // le fichier ne prend son nom que lorsqu'il est complet
                if (dump != null) why = Dump(dump, l, host, port, user, pass, tmp);
                if (dump == null || why != null) Builtin(l, host, port, user, pass, tmp);   // pas de mysqldump (MariaDB intégré sans l'outil, ou aucun MariaDB installé), ou il a refusé : sauvegarde faite par HamRadioLink lui-même
                File.Move(tmp, file);
            }
            catch (Exception ex) { ok = false; return l.Name + " : " + (why != null && why != ex.Message ? why + " ; " : "") + ex.Message; }
            finally { try { File.Delete(tmp); } catch { } }
            int del = prune ? Prune(dir, name, before) : 0; ok = true;
            return l.Name + " : " + Path.GetFileName(file) + " (" + (new FileInfo(file).Length / 1024) + Tr.T(" Ko") + (dump == null || why != null ? Tr.T(", sauvegarde intégrée") : "") + ")" + (del > 0 ? ", " + del + Tr.T(" ancienne(s) copie(s) supprimée(s)") : "") + "." + (why != null ? " (" + Path.GetFileName(dump) + " : " + why + ")" : "");
        }

        // Lance un outil du serveur sans fenêtre, avec les identifiants dans un fichier temporaire (jamais sur la ligne de commande). null = réussi, sinon la raison.
        static string Tool(string exe, string host, int port, string user, string pass, string args, Action<Stream> input, int ms)
        {
            string cnf = Path.Combine(Path.GetTempPath(), "hrl-" + Guid.NewGuid().ToString("N") + ".cnf"); StringBuilder err = new StringBuilder(); Exception bad = null;
            try
            {
                File.WriteAllText(cnf, "[client]\nuser=\"" + user.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"\n" + (pass.Length > 0 ? "password=\"" + pass.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"\n" : ""), new UTF8Encoding(false));
                ProcessStartInfo psi = new ProcessStartInfo(exe, "--defaults-extra-file=\"" + cnf + "\" --protocol=tcp --host=" + host + " --port=" + port + " --default-character-set=utf8mb4 " + args) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true, RedirectStandardOutput = true, RedirectStandardInput = input != null };
                using (Process p = Process.Start(psi))
                {
                    try { p.PriorityClass = ProcessPriorityClass.BelowNormal; } catch { }
                    p.ErrorDataReceived += (s, e) => { if (e.Data != null) lock (err) err.AppendLine(e.Data); }; p.OutputDataReceived += (s, e) => { }; p.BeginErrorReadLine(); p.BeginOutputReadLine();
                    if (input != null) new Thread(() => { try { input(p.StandardInput.BaseStream); } catch (Exception ex) { bad = ex; } try { p.StandardInput.Close(); } catch { } }) { IsBackground = true }.Start();      // à part : si l'outil se fige, le délai joue quand même
                    if (!p.WaitForExit(ms)) { try { p.Kill(); } catch { } return Tr.T("délai dépassé"); }
                    p.WaitForExit(); if (p.ExitCode != 0) lock (err) return err.Length > 0 ? err.ToString().Trim() : "code " + p.ExitCode;
                    return bad != null ? bad.Message : null;
                }
            }
            catch (Exception ex) { return ex.Message; }
            finally { try { File.Delete(cnf); } catch { } }
        }
        static string Dump(string exe, LogRef l, string host, int port, string user, string pass, string file)
        {
            string e = Tool(exe, host, port, user, pass, "--single-transaction --no-tablespaces --comments --result-file=\"" + file + "\" \"" + l.Schema + "\"" + (Sys(l) ? " " + PeerLog.Table : ""), null, 600000);
            return e ?? (Complete(file) ? null : Tr.T("fichier incomplet"));
        }
        // Une sauvegarde menée à son terme finit par l'une de ces lignes (mysqldump, ou HamRadioLink)
        public static bool Complete(string file)
        {
            try { using (FileStream f = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) { byte[] b = new byte[(int)Math.Min(f.Length, 4096)]; f.Seek(-b.Length, SeekOrigin.End); int n = f.Read(b, 0, b.Length); string s = Encoding.ASCII.GetString(b, 0, n); return s.Contains("-- Dump completed") || s.Contains("SET UNIQUE_CHECKS=1;"); } } catch { return false; }
        }

        // Sauvegarde sans mysqldump : HamRadioLink lit lui-même les tables du journal et écrit un fichier .sql (structure + données), restaurable par « Restaurer ».
        static void Builtin(LogRef l, string host, int port, string user, string pass, string file)
        {
            using (MySqlClient c = new MySqlClient(host, port, user, pass, l.Schema))
            using (StreamWriter w = new StreamWriter(file, false, new UTF8Encoding(false)))
            {
                c.Open();
                try { c.Exec("START TRANSACTION WITH CONSISTENT SNAPSHOT"); } catch (MySqlException) { }
                w.WriteLine("-- Sauvegarde HamRadioLink " + MainForm.Version + " (sans mysqldump) " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                w.WriteLine("/*!40101 SET NAMES utf8mb4 */;\nSET FOREIGN_KEY_CHECKS=0;\nSET UNIQUE_CHECKS=0;\nSET SQL_MODE='NO_AUTO_VALUE_ON_ZERO';");
                List<string> tables = new List<string>(); foreach (string[] tr in c.Query("SHOW FULL TABLES WHERE Table_type='BASE TABLE'").Rows) if (!Sys(l) || tr[0] == PeerLog.Table) tables.Add(tr[0]);
                if (!tables.Contains(PeerLog.Table)) throw new Exception(Tr.T("la base « ") + l.Schema + Tr.T(" » ne contient pas de journal"));
                foreach (string tb in tables) Table(c, w, tb);
                w.WriteLine("\nSET FOREIGN_KEY_CHECKS=1;\nSET UNIQUE_CHECKS=1;");
                try { c.Exec("COMMIT"); } catch (MySqlException) { }
            }
        }
        // Une table : sa structure, puis ses lignes par paquets de 1000 (un journal de 300 000 contacts ne tient pas en mémoire)
        static void Table(MySqlClient c, StreamWriter w, string tb)
        {
            string id = MySqlClient.Ident(tb), key = null; w.WriteLine("\nDROP TABLE IF EXISTS " + id + ";\n" + c.Query("SHOW CREATE TABLE " + id).Rows[0][1] + ";");
            List<string> cols = new List<string>(), sel = new List<string>(), keys = new List<string>(); List<bool> hex = new List<bool>();
            foreach (string[] r in c.Query("SHOW COLUMNS FROM " + id).Rows)      // nom, type, null, clé, défaut, divers
            {
                string ty = r[1].ToLowerInvariant(), x = (r[5] ?? "").ToUpperInvariant(), n = MySqlClient.Ident(r[0]);
                if (r[3] == "PRI") { keys.Add(n); if (ty.Contains("int")) key = n; } if (x.Contains("VIRTUAL") || x.Contains("STORED") || x.Contains("PERSISTENT")) continue;      // colonne calculée par le serveur
                bool b = ty.Contains("blob") || ty.Contains("binary") || ty.StartsWith("bit"); cols.Add(n); sel.Add(b ? "HEX(" + n + ")" : n); hex.Add(b);
            }
            if (keys.Count != 1) key = null; string last = null, head = "INSERT INTO " + id + " (" + string.Join(",", cols.ToArray()) + ") VALUES\n";
            for (int off = 0; ; off += 1000)
            {
                // clé numérique : reprise après le dernier numéro lu ; sinon par position
                MySqlResult rs = c.Query("SELECT " + string.Join(",", sel.ToArray()) + (key != null ? "," + key : "") + " FROM " + id + (key != null && last != null ? " WHERE " + key + ">" + last : "") + (keys.Count > 0 ? " ORDER BY " + string.Join(",", keys.ToArray()) : "") + " LIMIT " + (key != null ? "" : off + ",") + "1000");
                for (int i = 0; i < rs.Rows.Count; i += 200)
                {
                    w.Write(head);
                    for (int j = i; j < Math.Min(i + 200, rs.Rows.Count); j++)
                    {
                        w.Write(j > i ? ",\n(" : "("); string[] row = rs.Rows[j];
                        for (int k = 0; k < cols.Count; k++) { if (k > 0) w.Write(','); w.Write(hex[k] && row[k] != null ? "UNHEX('" + row[k] + "')" : MySqlClient.Quote(row[k])); }
                        w.Write(")");
                    }
                    w.WriteLine(";");
                }
                if (rs.Rows.Count < 1000) return; if (key != null) last = rs.Rows[rs.Rows.Count - 1][cols.Count];
            }
        }

        // Ne garde que les N copies les plus récentes de ce journal ; celles prises avant une restauration sont comptées à part (3)
        static int Prune(string dir, string name, bool before)
        {
            int n = 0; try
            {
                System.Text.RegularExpressions.Regex rx = new System.Text.RegularExpressions.Regex("^" + System.Text.RegularExpressions.Regex.Escape(name) + Stamp + (before ? Before : "") + @"\.sql$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                List<string> fs = new List<string>(Directory.GetFiles(dir, name + "-*.sql")).FindAll(f => rx.IsMatch(Path.GetFileName(f))); fs.Sort(StringComparer.Ordinal); fs.Reverse();
                for (int i = before ? 3 : Keep; i < fs.Count; i++) { try { File.Delete(fs[i]); n++; } catch { } }
            }
            catch { }
            return n;
        }

        public static List<LogRef> Targets() { List<LogRef> r = new List<LogRef>(); string w = App.Cfg.Get("bak.log", ""); if (App.Logs != null) foreach (LogRef l in App.Logs) if (w.Length == 0 || l.Name == w) r.Add(l); return r; }

        public static void All(Action<string> say)
        {
            foreach (LogRef l in Targets()) { bool ok; string m = One(l, out ok); if (say != null) say((ok ? "OK — " : Tr.T("ERREUR — ")) + m); }
        }

        // Restaure un fichier .sql dans le journal l (les tables du fichier remplacent celles du journal) ; renvoie un message, ok = réussite.
        public static volatile bool Restoring;      // contacts reçus et envoi automatique attendent la fin
        public static string Restore(LogRef l, string sql, out bool ok)
        {
            Interlocked.Increment(ref running); Restoring = true; string m;
            try { m = RestoreCore(l, sql, out ok); } catch (Exception ex) { ok = false; m = l.Name + " : " + ex.Message; } finally { Restoring = false; Interlocked.Decrement(ref running); }
            HamRadioLink.CatLog.Event("restauration", (ok ? "OK — " : "ERREUR — ") + m); return m;
        }
        // Restauration complète : copie du journal d'abord ; si la restauration échoue, cette copie est remise. Comptée comme une seule opération : l'arrêt du programme en attend la fin.
        public static bool Replace(LogRef l, string sql, Action<string> say)
        {
            Interlocked.Increment(ref running);
            try
            {
                if (FindClient() == null) { say(Tr.T("ERREUR — ") + Tr.T(NoClient)); return false; }
                if (!HasLog(sql)) { say(Tr.T("ERREUR — ") + Path.GetFileName(sql) + Tr.T(" : ce fichier ne contient pas de journal. Rien n'a été changé.")); return false; }
                bool ok; string pre = null, host, user, pass; int port; App.ServerOf(l, out host, out port, out user, out pass); Embedded.Wake(host, port);
                using (MySqlClient c = new MySqlClient(host, port, user, pass, ""))
                {
                    c.Open(); if (c.Scalar("SELECT COUNT(*) FROM information_schema.schemata WHERE schema_name=" + MySqlClient.Quote(l.Schema)) != "1") c.Exec("CREATE DATABASE " + MySqlClient.Ident(l.Schema) + " CHARACTER SET utf8mb4");
                    if (c.Scalar("SELECT COUNT(*) FROM information_schema.tables WHERE table_schema=" + MySqlClient.Quote(l.Schema) + " AND table_name=" + MySqlClient.Quote(PeerLog.Table)) == "1")
                    {
                        string m0 = One(l, out ok, out pre, true, true); say((ok ? Tr.T("Sauvegarde préalable : ") : Tr.T("ERREUR sauvegarde préalable — ")) + m0);
                        if (!ok) { say(Tr.T("Restauration annulée (la sauvegarde préalable a échoué).")); return false; }
                    }
                }
                string m = Restore(l, sql, out ok); say((ok ? "OK — " : Tr.T("ERREUR — ")) + m); if (ok || pre == null) return ok;
                bool back; m = Restore(l, pre, out back);
                say(back ? Tr.T("Le journal d'avant a été remis en place : rien n'est perdu.") : Tr.T("ERREUR — ") + Tr.T("le journal d'avant n'a pas pu être remis en place. Il est dans ce fichier : ") + pre + " (" + m + ")");
                return false;
            }
            finally { Interlocked.Decrement(ref running); }
        }
        const string NoClient = "Client MariaDB (mariadb.exe / mysql.exe) introuvable : indiquez l'emplacement de mysqldump dans la fenêtre de sauvegarde, le client doit être dans le même dossier.";
        static string RestoreCore(LogRef l, string sql, out bool ok)
        {
            ok = false; string cli = FindClient(); if (cli == null) return Tr.T(NoClient);
            string host, user, pass; int port; App.ServerOf(l, out host, out port, out user, out pass); Embedded.Wake(host, port);
            Dictionary<string, string> was = Sample(l, null);
            string e = Tool(cli, host, port, user, pass, "\"" + l.Schema + "\"", s => Feed(sql, s, Sys(l)), 1800000); if (e != null) return l.Name + Tr.T(" : échec (") + e + ").";
            // Les numéros de contact viennent maintenant du fichier : les marques « envoyé » des numéros disparus sont oubliées (toutes, si c'est la sauvegarde d'un autre journal), et rien de ce qui est restauré ne passe pour un nouveau contact à envoyer
            Dictionary<string, string> now = Sample(l, was); int same = 0, other = 0, max = 0; foreach (KeyValuePair<string, string> k in was) { string v; if (now.TryGetValue(k.Key, out v)) { if (v == k.Value) same++; else other++; } }
            string mx; if (now.TryGetValue("max", out mx)) int.TryParse(mx, out max); SentState.Forget(l.Schema, other > same ? 0 : max); AutoSend.Restored(l.Name, max);
            ok = true; return l.Name + Tr.T(" : restauration de ") + Path.GetFileName(sql) + Tr.T(" terminée.");
        }
        // Quelques contacts répartis dans le journal (numéro -> indicatif et date), pour reconnaître après coup si c'est le même ; « max » = plus grand numéro. like : relire ces numéros-là
        static Dictionary<string, string> Sample(LogRef l, Dictionary<string, string> like)
        {
            Dictionary<string, string> d = new Dictionary<string, string>(); string host, user, pass; int port, max; App.ServerOf(l, out host, out port, out user, out pass);
            try
            {
                using (MySqlClient c = new MySqlClient(host, port, user, pass, ""))
                {
                    c.Open(); string t = MySqlClient.Ident(l.Schema) + "." + MySqlClient.Ident(PeerLog.Table); int.TryParse(c.Scalar("SELECT MAX(COL_PRIMARY_KEY) FROM " + t) ?? "", out max);
                    List<string> ids = new List<string>(); if (like != null) { foreach (string k in like.Keys) ids.Add(k); } else for (int i = 1; i <= 200 && max > 0; i++) { string k = Math.Max(1, (int)((long)max * i / 200)).ToString(); if (!ids.Contains(k)) ids.Add(k); }
                    if (ids.Count > 0) foreach (string[] r in c.Query("SELECT COL_PRIMARY_KEY, CONCAT(COL_CALL,' ',COL_TIME_ON) FROM " + t + " WHERE COL_PRIMARY_KEY IN (" + string.Join(",", ids.ToArray()) + ")").Rows) d[r[0]] = r[1] ?? "";
                    if (like != null) d["max"] = max.ToString();
                }
            }
            catch { }
            return d;
        }
        static readonly Encoding Raw = Encoding.GetEncoding(28591);      // un octet = un caractère : le contenu passe tel quel, quel que soit son codage
        static StreamReader Lines(string sql) { return new StreamReader(new FileStream(sql, FileMode.Open, FileAccess.Read, FileShare.ReadWrite), Raw, false, 1 << 16); }
        static bool Starts(string s, params string[] heads) { foreach (string h in heads) if (s.StartsWith(h, StringComparison.OrdinalIgnoreCase)) return true; return false; }
        static readonly string Mine = "`" + PeerLog.Table + "`";
        static bool HasLog(string sql) { using (StreamReader r = Lines(sql)) { string s; while ((s = r.ReadLine()) != null) if (Starts(s, "CREATE TABLE") && s.Contains(Mine)) return true; } return false; }
        // Donne le fichier au client, ligne par ligne. Écartés : un changement de base (« USE », « CREATE DATABASE »), qui restaurerait ailleurs que dans le journal choisi ;
        // only (journal rangé dans une base du serveur) : tout ce qui n'est pas la table du journal.
        static void Feed(string sql, Stream to, bool only)
        {
            using (StreamReader r = Lines(sql))
            {
                StreamWriter w = new StreamWriter(to, Raw, 1 << 16) { NewLine = "\n" }; string s; bool keep = true;
                while ((s = r.ReadLine()) != null)
                {
                    if (Starts(s, "USE ", "CREATE DATABASE", "/*!40000 DROP DATABASE")) continue;
                    if (only)
                    {
                        if (Starts(s, "DROP TABLE", "CREATE TABLE", "LOCK TABLES", "INSERT INTO", "/*!40000 ALTER TABLE", "-- Table structure for", "-- Dumping data for")) keep = s.Substring(0, Math.Min(s.Length, 200)).Contains(Mine);
                        else if (Starts(s, "-- Dumping", "-- Temporary", "-- Final view", "DELIMITER", "/*!50")) keep = false;
                    }
                    if (keep) w.WriteLine(s);
                }
                w.Flush();
            }
        }

        // ---- sauvegarde automatique ----
        public static void Attach()
        {
            if (tm != null) return; if (App.Cfg.GetBool("bak.auto", false)) foreach (LogRef l in Targets()) Alert(l);      // échec de la dernière fois (à la fermeture, personne ne l'a vu)
            tm = new System.Windows.Forms.Timer(); tm.Interval = 600000; tm.Tick += delegate { Check(); }; tm.Start();
            System.Windows.Forms.Timer first = new System.Windows.Forms.Timer { Interval = 60000 }; first.Tick += delegate { first.Stop(); first.Dispose(); Check(); }; first.Start();
        }
        static bool Due(LogRef l, int mode)
        {
            long t; DateTime last; if (!long.TryParse(App.Cfg.Get("bak.last." + l.Name, ""), out t)) return true; last = new DateTime(t);
            if (mode == 1) return last.Date < DateTime.Today; if (mode == 2) return (DateTime.Now - last).TotalDays >= 7; if (mode == 3) return last.AddMonths(1) <= DateTime.Now; return false;
        }
        static void Check()
        {
            try
            {
                if (busy || !App.Cfg.GetBool("bak.auto", false)) return; int mode = App.Cfg.GetInt("bak.mode", 1); if (mode < 1) return;
                List<LogRef> due = Targets().FindAll(l => Due(l, mode)); if (due.Count == 0) return;
                busy = true;
                new Thread(() => { try { foreach (LogRef l in due) { bool ok; One(l, out ok); } } catch { } finally { busy = false; } }) { IsBackground = true, Priority = ThreadPriority.BelowNormal }.Start();
            }
            catch { }
        }
        // arrêt du programme : une sauvegarde (ou restauration) en cours est TOUJOURS menée à son terme avant l'arrêt de la base, avec un encart d'attente ;
        // en mode « à la fermeture », la sauvegarde de sortie est lancée puis attendue de la même façon.
        public static void OnQuit()
        {
            try
            {
                if (App.Cfg.GetBool("bak.auto", false) && App.Cfg.GetInt("bak.mode", 1) == 0 && !busy)
                {
                    busy = true; Interlocked.Increment(ref running);   // compté avant le fil : l'attente ci-dessous ne peut pas passer à côté
                    new Thread(() => { try { All(null); } catch { } finally { busy = false; Interlocked.Decrement(ref running); } }) { IsBackground = true }.Start();
                }
                WaitRunning();
            }
            catch { }
        }
        static void WaitRunning()
        {
            if (Volatile.Read(ref running) <= 0) return;
            using (Form f = new Form { Text = "HamRadioLink", ClientSize = new Size(430, 110), StartPosition = FormStartPosition.CenterScreen, FormBorderStyle = FormBorderStyle.FixedDialog, ControlBox = false, MaximizeBox = false, MinimizeBox = false, ShowInTaskbar = true, TopMost = true, Font = Ui.Normal })
            {
                f.Controls.Add(new Label { Left = 16, Top = 16, Width = 398, Height = 80, TextAlign = ContentAlignment.MiddleCenter, Font = new Font(Tr.T("Segoe UI"), 11f, FontStyle.Bold), Text = Tr.T("Sauvegarde en cours, veuillez patienter...") + "\r\n\r\n" + Tr.T("HamRadioLink s'arrêtera dès qu'elle sera terminée.") });
                f.Show(); DateTime stop = DateTime.Now.AddMinutes(30);
                while (Volatile.Read(ref running) > 0 && DateTime.Now < stop) { Application.DoEvents(); Thread.Sleep(40); }
                f.Close();
            }
        }
    }

    // Fenêtre non bloquante : réglages + bouton « Sauvegarder maintenant ».
    public class DbBackupForm : Form
    {
        readonly ComboBox cbLog, cbMode; readonly TextBox tbDir, tbDump, tbKeep, log; readonly CheckBox auto; readonly Button go;
        public DbBackupForm(LogbookForm owner)
        {
            AutoScaleMode = AutoScaleMode.None; Text = Tr.T("Sauvegarder la base"); FormBorderStyle = FormBorderStyle.FixedDialog; StartPosition = FormStartPosition.CenterParent; MaximizeBox = false; MinimizeBox = false; ShowInTaskbar = false; Font = Ui.Normal; ClientSize = new Size(640, 470);
            int y = 14; Ui.Lbl(this, Tr.T("Journal à sauvegarder :"), 12, y + 3, 190);
            List<string> nm = new List<string>(); nm.Add(Tr.T("Tous les journaux")); if (App.Logs != null) foreach (LogRef l in App.Logs) nm.Add(l.Name);
            cbLog = Ui.Combo(this, 210, y, 300, nm); cbLog.DropDownStyle = ComboBoxStyle.DropDownList; { string w = App.Cfg.Get("bak.log", ""); int i = w.Length == 0 ? 0 : nm.IndexOf(w); cbLog.SelectedIndex = i < 0 ? 0 : i; }
            y += 36; Ui.Lbl(this, Tr.T("Dossier des sauvegardes :"), 12, y + 3, 190); tbDir = Ui.Txt(this, 210, y, 330); tbDir.Text = DbBackup.Dir;
            Ui.Btn(this, "...", 548, y - 1, 80, 26, (s, e) => { using (FolderBrowserDialog d = new FolderBrowserDialog { SelectedPath = tbDir.Text, Description = Tr.T("Dossier des sauvegardes") }) if (d.ShowDialog(this) == DialogResult.OK) tbDir.Text = d.SelectedPath; });
            y += 36; Ui.Lbl(this, Tr.T("Copies à conserver (par journal) :"), 12, y + 3, 190); tbKeep = Ui.Txt(this, 210, y, 60); tbKeep.Text = DbBackup.Keep.ToString();
            y += 36; Ui.Lbl(this, Tr.T("Outil mysqldump (facultatif) :"), 12, y + 3, 190); tbDump = Ui.Txt(this, 210, y, 330); string f = DbBackup.FindDump(); tbDump.Text = App.Cfg.Get("bak.dump", "").Length > 0 ? App.Cfg.Get("bak.dump", "") : (f ?? "");
            Ui.Btn(this, "...", 548, y - 1, 80, 26, (s, e) => { using (OpenFileDialog d = new OpenFileDialog { Filter = "mysqldump / mariadb-dump|mysqldump.exe;mariadb-dump.exe|*.exe|*.exe" }) if (d.ShowDialog(this) == DialogResult.OK) tbDump.Text = d.FileName; });
            y += 40; auto = Ui.Chk(this, Tr.T("Sauvegarde automatique :"), 12, y, 200); auto.Checked = App.Cfg.GetBool("bak.auto", false);
            List<string> md = new List<string>(); foreach (string s in DbBackup.ModeNames) md.Add(Tr.T(s)); cbMode = Ui.Combo(this, 210, y - 3, 300, md); cbMode.DropDownStyle = ComboBoxStyle.DropDownList; cbMode.SelectedIndex = Math.Max(0, Math.Min(3, App.Cfg.GetInt("bak.mode", 1))); cbMode.Enabled = auto.Checked;
            auto.CheckedChanged += (s, e) => cbMode.Enabled = auto.Checked;
            y += 40; go = Ui.Btn(this, Tr.T("Sauvegarder maintenant"), 12, y, 200, 30, (s, e) => Now()); Ui.Btn(this, Tr.T("Enregistrer les réglages"), 220, y, 200, 30, (s, e) => { Save(); log.AppendText(Tr.T("Réglages enregistrés.") + "\r\n"); }); Ui.Btn(this, Tr.T("Fermer"), 536, y, 92, 30, (s, e) => Close());
            y += 42; log = new TextBox { Left = 12, Top = y, Width = 616, Height = 470 - y - 12, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Font = Ui.Mono }; Controls.Add(log);
            log.Text = Tr.T("La sauvegarde est un fichier .sql daté (structure + QSO), restaurable avec le client MariaDB.") + "\r\n";
            foreach (LogRef l in DbBackup.Targets()) { long t; string er = App.Cfg.Get("bak.err." + l.Name, ""); log.Text += Tr.T("Dernière sauvegarde de « ") + l.Name + " » : " + (long.TryParse(App.Cfg.Get("bak.last." + l.Name, ""), out t) ? new DateTime(t).ToString("dd/MM/yyyy HH:mm") : Tr.T("jamais")) + (er.Length > 0 ? "\r\n   " + Tr.T("en échec, ") + er : "") + "\r\n"; }
            FormClosing += (s, e) => { try { Save(); } catch { } }; NavList.Of(this).Enter = Close;
        }
        void Save()
        {
            int k; if (!int.TryParse(tbKeep.Text.Trim(), out k) || k < 1) k = 7;
            App.Cfg.Set("bak.log", cbLog.SelectedIndex <= 0 ? "" : (string)cbLog.SelectedItem); App.Cfg.Set("bak.dir", tbDir.Text.Trim()); App.Cfg.Set("bak.keep", k.ToString());
            string found = DbBackup.FindDump(); App.Cfg.Set("bak.dump", tbDump.Text.Trim() == found ? App.Cfg.Get("bak.dump", "") : tbDump.Text.Trim());
            App.Cfg.Set("bak.auto", auto.Checked ? "1" : "0"); App.Cfg.Set("bak.mode", cbMode.SelectedIndex.ToString()); App.Cfg.Save();
        }
        void Now()
        {
            Save(); go.Enabled = false; log.AppendText(Tr.T("Sauvegarde en cours...") + "\r\n");
            new Thread(() =>
            {
                try { DbBackup.All(m => { try { BeginInvoke(new Action(() => log.AppendText(m + "\r\n"))); } catch { } }); }
                catch (Exception ex) { try { BeginInvoke(new Action(() => log.AppendText(ex.Message + "\r\n"))); } catch { } }
                try { BeginInvoke(new Action(() => { go.Enabled = true; log.AppendText(Tr.T("Terminé.") + "\r\n"); })); } catch { }
            }) { IsBackground = true }.Start();
        }
    }

    // Fenêtre non bloquante : restaure un fichier .sql dans un journal. Le dossier des sauvegardes est proposé en premier, un autre chemin peut être choisi.
    public class DbRestoreForm : Form
    {
        readonly LogbookForm owner; readonly ComboBox cbLog; readonly TextBox tbDir, log; readonly ListBox lst; readonly Button go; readonly List<string> files = new List<string>();
        public DbRestoreForm(LogbookForm o)
        {
            owner = o; AutoScaleMode = AutoScaleMode.None; Text = Tr.T("Restaurer la base"); FormBorderStyle = FormBorderStyle.FixedDialog; StartPosition = FormStartPosition.CenterParent; MaximizeBox = false; MinimizeBox = false; ShowInTaskbar = false; Font = Ui.Normal; ClientSize = new Size(660, 500);
            int y = 14; Ui.Lbl(this, Tr.T("Restaurer dans le journal :"), 12, y + 3, 200);
            List<string> nm = new List<string>(); if (App.Logs != null) foreach (LogRef l in App.Logs) nm.Add(l.Name);
            cbLog = Ui.Combo(this, 220, y, 300, nm); cbLog.DropDownStyle = ComboBoxStyle.DropDownList; cbLog.SelectedIndex = Math.Max(0, nm.IndexOf(App.CurrentLog == null ? "" : App.CurrentLog.Name));
            y += 36; Ui.Lbl(this, Tr.T("Dossier des sauvegardes :"), 12, y + 3, 200); tbDir = Ui.Txt(this, 220, y, 330); tbDir.Text = DbBackup.Dir;
            Ui.Btn(this, Tr.T("Parcourir..."), 558, y - 1, 90, 26, (s, e) => { using (FolderBrowserDialog d = new FolderBrowserDialog { SelectedPath = tbDir.Text, Description = Tr.T("Dossier contenant les sauvegardes") }) if (d.ShowDialog(this) == DialogResult.OK) { tbDir.Text = d.SelectedPath; Fill(); } });
            tbDir.Leave += (s, e) => Fill();
            y += 36; lst = new ListBox { Left = 12, Top = y, Width = 636, Height = 190, HorizontalScrollbar = true }; Controls.Add(lst);
            y += 198; Ui.Btn(this, Tr.T("Autre fichier .sql..."), 12, y, 170, 28, (s, e) => { using (OpenFileDialog d = new OpenFileDialog { Filter = "SQL (*.sql)|*.sql|*.*|*.*", InitialDirectory = Directory.Exists(tbDir.Text) ? tbDir.Text : null }) if (d.ShowDialog(this) == DialogResult.OK) { files.Insert(0, d.FileName); lst.Items.Insert(0, d.FileName); lst.SelectedIndex = 0; } });
            go = Ui.Btn(this, Tr.T("Restaurer maintenant"), 380, y, 170, 28, (s, e) => Go()); Ui.Btn(this, Tr.T("Fermer"), 558, y, 90, 28, (s, e) => Close());
            y += 38; log = new TextBox { Left = 12, Top = y, Width = 636, Height = 500 - y - 12, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Font = Ui.Mono }; Controls.Add(log);
            log.Text = Tr.T("Les tables du fichier remplacent celles du journal choisi. Une sauvegarde du journal est faite juste avant.") + "\r\n";
            Fill();
        }
        void Fill()
        {
            lst.Items.Clear(); files.Clear();
            try
            {
                if (Directory.Exists(tbDir.Text)) { List<string> fs = new List<string>(Directory.GetFiles(tbDir.Text, "*.sql")); fs.Sort((a, b) => File.GetLastWriteTime(b).CompareTo(File.GetLastWriteTime(a))); foreach (string f in fs) { files.Add(f); lst.Items.Add(Path.GetFileName(f) + "   (" + File.GetLastWriteTime(f).ToString("dd/MM/yyyy HH:mm") + ", " + (new FileInfo(f).Length / 1024) + " Ko)"); } }
            }
            catch { }
            if (lst.Items.Count > 0) lst.SelectedIndex = 0;
        }
        void Go()
        {
            if (lst.SelectedIndex < 0 || lst.SelectedIndex >= files.Count) { log.AppendText(Tr.T("Choisissez un fichier de sauvegarde.") + "\r\n"); return; }
            LogRef l = App.Logs.Find(x => x.Name == (string)cbLog.SelectedItem); if (l == null) return; string file = files[lst.SelectedIndex];
            if (MessageBox.Show(this, Tr.T("Restaurer « ") + Path.GetFileName(file) + Tr.T(" » dans le journal « ") + l.Name + Tr.T(" » ?\r\n\r\nLes QSO actuels de ce journal seront remplacés par ceux du fichier. Une sauvegarde du journal est faite avant.") + (DbBackup.Complete(file) ? "" : "\r\n\r\n" + Tr.T("ATTENTION : ce fichier semble incomplet (sauvegarde interrompue).")), Tr.T("Restaurer la base"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            go.Enabled = false; log.AppendText(Tr.T("Restauration en cours...") + "\r\n");
            new Thread(() =>
            {
                try { DbBackup.Replace(l, file, say); } catch (Exception ex) { say(ex.Message); }
                try { owner.BeginInvoke(new Action(() => { LogUndo.Forget(l); if (l != App.CurrentLog) return; try { App.ConnectTo(l); owner.ReloadFromOutside(); } catch (Exception ex) { say(ex.Message); } })); } catch { }
                try { BeginInvoke(new Action(() => go.Enabled = true)); } catch { }
            }) { IsBackground = true }.Start();
        }
        void say(string m) { try { BeginInvoke(new Action(() => log.AppendText(m + "\r\n"))); } catch { } }
    }
}
