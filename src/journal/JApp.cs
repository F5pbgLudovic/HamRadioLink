using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace HamRadioLink.Journal
{
    // Le gestionnaire de journal (logbook) : un journal de trafic dans une base MariaDB / MySQL (la sienne, intégrée, ou celle d'un autre logiciel).
    // Tout ce qui est dans ce dossier vit dans l'espace de noms HamRadioLink.Journal ; ses réglages sont dans settings.ini sous « jn.* ».

    // Un journal : nom affiché (onglet) et base. Host vide = le serveur principal (réglages db.* / MariaDB intégré).
    public class LogRef
    {
        public string Name = "", Host = "", User = "", Pass = "", Schema = ""; public int Port;
        public bool Hidden { get { return App.Cfg.GetBool("log.hidden." + Name, false); } set { App.Cfg.Set("log.hidden." + Name, value); App.Cfg.Save(); } }      // onglet masqué (Affichage > Masquer le journal …)
        public static string FilePath { get { return Path.Combine(App.DataDir, "logs.txt"); } }
        // Une barre « | » dans un champ (mot de passe surtout) est écrite %7C et la ligne se termine alors par « |% » ; les autres lignes gardent la forme d'origine
        static string Esc(string s, bool coded) { s = (s ?? "").Replace("\r", " ").Replace("\n", " "); return coded ? s.Replace("%", "%25").Replace("|", "%7C") : s; }
        static string Dec(string s) { return s.Replace("%7C", "|").Replace("%25", "%"); }
        public string Serialize() { bool c = (Name + Host + User + Pass + Schema).IndexOf('|') >= 0; return string.Join("|", new[] { Esc(Name, c), Esc(Host, c), Port.ToString(), Esc(User, c), Esc(Pass, c), Esc(Schema, c) }) + (c ? "|%" : ""); }
        public static LogRef Parse(string l) { string[] p = l.Split('|'); if (p.Length < 6) return null; int port; int.TryParse(p[2], out port); if (p.Length > 6 && p[6] == "%") for (int i = 0; i < 6; i++) p[i] = Dec(p[i]); return new LogRef { Name = p[0], Host = p[1], Port = port, User = p[3], Pass = p[4], Schema = p[5] }; }
        public static List<LogRef> LoadAll()
        {
            List<LogRef> l = new List<LogRef>();
            string said; bool lost; foreach (string x in SafeFile.Read(FilePath, '|', out said, out lost)) { LogRef r = Parse(x); if (r != null) l.Add(r); }
            unread = lost; if (said != null) HamRadioLink.CatLog.Event("journal", said); return l;
        }
        static bool unread;      // liste des journaux présente mais illisible : elle n'est pas réécrite
        public static void SaveAll(List<LogRef> l)
        {
            if (unread) { HamRadioLink.CatLog.Event("journal", "liste des journaux illisible : elle n'est pas réécrite"); return; }
            StringBuilder o = new StringBuilder("# journaux\r\n"); foreach (LogRef r in l) o.Append(r.Serialize() + "\r\n"); SafeFile.Write(FilePath, o.ToString(), new UTF8Encoding(false), true);
        }
    }

    // Réglages du journal : rangés dans les réglages de HamRadioLink avec le préfixe « jn. » (la langue est toujours le français).
    public class Ini
    {
        const string P = "jn.";
        public string Get(string k, string def) { if (k == "lang") return Tr.Code; return HamRadioLink.Cfg.Get(P + k, def); }
        public int GetInt(string k, int def) { return HamRadioLink.Cfg.GetInt(P + k, def); }
        public bool GetBool(string k, bool def) { return HamRadioLink.Cfg.GetBool(P + k, def); }
        public void Set(string k, object v) { string s = v is bool ? ((bool)v ? "1" : "0") : Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture); HamRadioLink.Cfg.Set(P + k, s ?? ""); }
        public void Save() { HamRadioLink.Cfg.Save(); }
    }

    public class InstInfo { public int N; public long Hwnd; public string Name = ""; public bool Online; public bool Alive = true; public long Hz; public string Mode = ""; }

    // Le poste actuellement choisi dans HamRadioLink : fréquence et mode proposés dans la fenêtre d'un QSO (branchés par la fenêtre principale).
    public static class RigState
    {
        public static Func<long> HzFn; public static Func<string> ModeFn; public static Func<string> NameFn;
        public static long Hz { get { try { return Enabled && HzFn != null ? HzFn() : 0; } catch { return 0; } } }
        public static bool Enabled = true;   // faux quand la télécommande est fermée : plus aucun lien avec le poste
        public static Func<long> HzAFn, HzBFn; public static Action<long, string> TuneFn, TuneBFn;   // TuneFn(Hz, « mode1|mode2 ») : VFO en service ; TuneBFn : VFO B
        public static long HzA { get { try { return Enabled && HzAFn != null ? HzAFn() : 0; } catch { return 0; } } }      // VFO A, même quand le VFO B est en service (Hz = fréquence de travail)
        public static long HzB { get { try { return Enabled && HzBFn != null ? HzBFn() : 0; } catch { return 0; } } }
        public static string Mode { get { try { return Enabled && ModeFn != null ? ModeFn() : ""; } catch { return ""; } } }
        public static string Radio { get { try { return Enabled && NameFn != null ? NameFn() : ""; } catch { return ""; } } }
        // mode du contact d'après celui du poste, dont le nom change d'une marque à l'autre : CW-U, CW-R, CWN = CW ; FSK = RTTY ; NFM, FM-N = FM. "" : mode numérique (DATA, PKT…) ou inconnu, le contact garde le mode choisi (FT8, PSK…)
        public static string LogMode(string m)
        {
            m = (m ?? "").ToUpperInvariant(); if (m.StartsWith("B ")) m = m.Substring(2); if (m.StartsWith("CW")) return "CW"; if (m.StartsWith("RTTY") || m.StartsWith("FSK")) return "RTTY"; Match x = Regex.Match(m, @"^[NWS]?(LSB|USB|AM|FM)(-N| .*)?$"); return x.Success ? x.Groups[1].Value : "";
        }
    }

    public static class App
    {
        public static string Root = AppDomain.CurrentDomain.BaseDirectory;
        public static string DataDir;
        public static Ini Cfg = new Ini();
        public static MySqlClient Db;
        public static PeerLog Log;
        public static string Version { get { return MainForm.Version; } }
        public static bool OffScreen;
        public static int Instance = 1;
        public static Action<long, string> Tune;
        public static List<LogRef> Logs = new List<LogRef>();
        public static bool IsLog(string name) { return Logs != null && Logs.Exists(l => l.Name == name); }      // voix : le nom d'un journal, dans une liste de choix
        public static LogRef CurrentLog;

        public static void Init()
        {
            if (DataDir != null) return;
            DataDir = Path.Combine(HamRadioLink.Cfg.Dir ?? ".", "journal"); Directory.CreateDirectory(DataDir);
            try { Countries.Load(); new System.Threading.Thread(delegate() { try { if (Countries.Fetch(false)) Countries.Load(); } catch { } }) { IsBackground = true }.Start(); } catch { } try { Skin.Install(); } catch { }
        }
        public static bool OtherInstancesAlive() { return false; }
        public static List<InstInfo> Instances() { List<InstInfo> l = new List<InstInfo>(); string n = RigState.Radio; if (n.Length > 0) l.Add(new InstInfo { N = 1, Name = n, Online = true, Hz = RigState.Hz, Mode = RigState.Mode }); return l; }

        // Charge la liste des journaux ; la crée à partir des réglages db.* si elle n'existe pas encore.
        public static void LoadLogs()
        {
            List<LogRef> old = Logs; Logs = LogRef.LoadAll();
            for (int i = 0; i < Logs.Count; i++) { string s = Logs[i].Serialize(); LogRef o = old.Find(x => x.Serialize() == s); if (o != null) Logs[i] = o; }      // journal déjà connu : même objet (onglet affiché, annulation)
            if (Logs.Count == 0 && Cfg.Get("db.host", "").Length > 0) { Logs.Add(new LogRef { Name = Cfg.Get("db.name", "Log"), Schema = Cfg.Get("db.schema", "mysql") }); LogRef.SaveAll(Logs); }
            string cur = Cfg.Get("log.current", ""); CurrentLog = Logs.Find(x => x.Name == cur) ?? (Logs.Count > 0 ? Logs[0] : null);
        }

        public static void ServerOf(LogRef r, out string host, out int port, out string user, out string pass)
        {
            if (r.Host.Length > 0) { host = r.Host; port = r.Port; user = r.User; pass = r.Pass; }
            else { host = Cfg.Get("db.host", "127.0.0.1"); port = Cfg.GetInt("db.port", 3306); user = Cfg.Get("db.user", "root"); pass = Cfg.Get("db.pass", ""); }
        }

        static string NormHost(string h) { h = (h ?? "").Trim().ToLowerInvariant(); return h.Length == 0 || h == "localhost" || h == "::1" || h == "." ? "127.0.0.1" : h; }
        public static bool SameServer(string h1, int p1, string h2, int p2) { return NormHost(h1) == NormHost(h2) && (p1 == 0 ? 3306 : p1) == (p2 == 0 ? 3306 : p2); }
        // Deux onglets sur la même base (même serveur, même port, même nom de base) ?
        public static bool SameBase(LogRef a, LogRef b)
        {
            if (a == null || b == null) return false; string ha, hb, u, p; int pa, pb; ServerOf(a, out ha, out pa, out u, out p); ServerOf(b, out hb, out pb, out u, out p);
            return SameServer(ha, pa, hb, pb) && string.Equals(a.Schema, b.Schema, StringComparison.OrdinalIgnoreCase);
        }
        // Serveur principal, celui des journaux sans serveur propre. S'il change, ces journaux gardent l'ancien : sinon leur onglet s'ouvrirait sur un serveur où leur base n'existe pas.
        public static void SetMain(string host, int port, string user, string pass)
        {
            string oh = Cfg.Get("db.host", ""); int op = Cfg.GetInt("db.port", 3306); bool ch = false;
            if (oh.Length > 0 && !SameServer(oh, op, host, port)) foreach (LogRef l in Logs) if (l.Host.Length == 0) { l.Host = oh; l.Port = op; l.User = Cfg.Get("db.user", "root"); l.Pass = Cfg.Get("db.pass", ""); ch = true; }
            if (ch) LogRef.SaveAll(Logs); Cfg.Set("db.host", host); Cfg.Set("db.port", port); Cfg.Set("db.user", user); Cfg.Set("db.pass", pass);
        }

        public static void ConnectDb() { if (Logs.Count == 0) LoadLogs(); ConnectTo(CurrentLog); }

        // Connexion au journal « r ». En cas d'échec rien ne change : le journal déjà affiché reste en service.
        public static void ConnectTo(LogRef r)
        {
            string schema = r == null ? Cfg.Get("db.schema", "mysql") : r.Schema, host, user, pass; int port;
            if (r != null) ServerOf(r, out host, out port, out user, out pass); else { host = Cfg.Get("db.host", "127.0.0.1"); port = Cfg.GetInt("db.port", 3306); user = Cfg.Get("db.user", "root"); pass = Cfg.Get("db.pass", ""); }
            Embedded.Wake(host, port); MySqlClient db = new MySqlClient(host, port, user, pass, schema) { Quick = true }; PeerLog lg;
            try { db.Open(); lg = new PeerLog(db, schema); } catch { db.Dispose(); throw; }
            Use(db, lg);
            if (r != null) { CurrentLog = r; Cfg.Set("log.current", r.Name); Cfg.Set("db.name", r.Name); Cfg.Set("db.schema", schema); Cfg.Save(); }
        }
        // Met en service une connexion déjà ouverte ; l'ancienne est fermée
        public static void Use(MySqlClient db, PeerLog lg) { MySqlClient old = Db; Db = db; Log = lg; if (old != null) try { old.Dispose(); } catch { } }

        public static void Shutdown()
        {
            try { if (Db != null) Db.Dispose(); } catch { }
            Db = null; Log = null; Embedded.Held = true;
            try { if (DataDir != null) Embedded.Stop(); } catch { }
        }
    }

    // Point d'entrée : le bouton LOG de la fenêtre principale.
    public static class Hub
    {
        static LogbookForm win;
        public static Action ShowMain, LogClosed;   // fournis par la fenêtre de télécommande
        public static bool IsOpen { get { return win != null && !win.IsDisposed && win.Visible; } }
        static volatile bool quit;
        // Le journal vit dès le démarrage, fenêtre masquée : il reçoit les QSO des logiciels (WSJT-X…) et le cluster tourne.
        // La croix de la fenêtre la masque seulement ; le bouton LOG la rouvre.
        // Journal vide au démarrage (aucune base réglée) : si un ancien dossier de données (réglages du journal, MariaDB intégré) existe ailleurs
        // — programme lancé depuis un autre dossier après une mise à jour —, on le signale et on propose de l'ouvrir. Rien n'est copié ni modifié.
        static string FindOldData()
        {
            string cur = ""; try { cur = Path.GetFullPath(HamRadioLink.Cfg.Dir ?? "."); } catch { }
            List<string> cand = new List<string>(); string exe = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
            cand.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "HamRadioLink"));
            cand.Add(Path.Combine(exe, "data"));
            List<string> bases = new List<string>();
            try { string p = Path.GetDirectoryName(exe); if (!string.IsNullOrEmpty(p)) bases.Add(p); } catch { }
            string up = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            bases.Add(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)); bases.Add(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)); bases.Add(Path.Combine(up, "Downloads"));
            foreach (string b in bases)
            {
                if (string.IsNullOrEmpty(b)) continue;
                try { cand.Add(Path.Combine(b, "data")); foreach (string d in Directory.GetDirectories(b)) { if ((File.GetAttributes(d) & FileAttributes.ReparsePoint) != 0) continue; /* « Ma musique », « Mes images »… : simples renvois, interdits à la lecture */ cand.Add(Path.Combine(d, "data")); try { foreach (string d2 in Directory.GetDirectories(d)) if (Path.GetFileName(d2).StartsWith("HamRadioLink", StringComparison.OrdinalIgnoreCase)) cand.Add(Path.Combine(d2, "data")); } catch { } } } catch { }
            }
            string best = null; DateTime bt = DateTime.MinValue;
            foreach (string c in cand)
            {
                try
                {
                    string full = Path.GetFullPath(c); if (string.Equals(full, cur, StringComparison.OrdinalIgnoreCase)) continue;
                    string ini = Path.Combine(full, "settings.ini"); if (!File.Exists(ini)) continue;
                    string s = File.ReadAllText(ini, Encoding.UTF8);
                    bool has = Regex.IsMatch(s, @"^(?:jn\.)?db\.host=[^\r\n]", RegexOptions.Multiline) || Regex.IsMatch(s, @"^(?:jn\.)?setup\.done=(1|true)", RegexOptions.Multiline | RegexOptions.IgnoreCase) || Directory.Exists(Path.Combine(full, "mariadb", "data"));
                    if (!has) continue; DateTime w = File.GetLastWriteTime(ini); if (w > bt) { bt = w; best = full; }
                }
                catch { }
            }
            return best;
        }
        // Copie l'ancien dossier de données dans le dossier actuel : réglages fusionnés (l'ancien l'emporte ; sauvegarde settings-avant-recuperation.ini), fichiers copiés (l'existant différent est gardé en .avant).
        static void Recover(string old, string cur, ref int n, ref int bad)
        {
            try
            {
                string oi = Path.Combine(old, "settings.ini");
                try { string ci = Path.Combine(cur, "settings.ini"); if (File.Exists(ci)) File.Copy(ci, Path.Combine(cur, "settings-avant-recuperation.ini"), true); } catch { }
                foreach (string line in File.ReadAllText(oi, Encoding.UTF8).Replace("\r\n", "\n").Split('\n')) { int i = line.IndexOf('='); if (i > 0 && line[0] != '#') { string k = line.Substring(0, i).Trim(); if (!k.EndsWith("old.warned", StringComparison.Ordinal) && !HamRadioLink.Cfg.IsLive(k)) HamRadioLink.Cfg.Set(k, line.Substring(i + 1)); } }
                HamRadioLink.Cfg.Save(); n++;
            }
            catch { bad++; }
            foreach (string e in Directory.GetFileSystemEntries(old))
            {
                string nm = Path.GetFileName(e);
                if (nm.Equals("settings.ini", StringComparison.OrdinalIgnoreCase) || nm.Equals("logs", StringComparison.OrdinalIgnoreCase) || nm.StartsWith("sauvegarde-avant-MAJ", StringComparison.OrdinalIgnoreCase) || nm.EndsWith(".avant", StringComparison.OrdinalIgnoreCase)) continue;
                CopyTree(e, Path.Combine(cur, nm), ref n, ref bad);
            }
        }
        static void CopyTree(string src, string dst, ref int n, ref int bad)
        {
            try
            {
                if (Directory.Exists(src)) { Directory.CreateDirectory(dst); foreach (string e in Directory.GetFileSystemEntries(src)) CopyTree(e, Path.Combine(dst, Path.GetFileName(e)), ref n, ref bad); return; }
                if (File.Exists(dst)) { if (new FileInfo(dst).Length == new FileInfo(src).Length && File.GetLastWriteTimeUtc(dst) == File.GetLastWriteTimeUtc(src)) return; File.Copy(dst, dst + ".avant", true); }
                File.Copy(src, dst, true); n++;
            }
            catch { bad++; }
        }
        static bool noticed;
        static void OldDataNotice()
        {
            if (noticed || HamRadioLink.Updater.Disabled) return; noticed = true;      // Disabled : essais automatiques
            try
            {
                string old = FindOldData(); if (old == null) return;
                if (App.Cfg.Get("old.warned", "") == old) return;       // déjà signalé pour ce dossier
                App.Cfg.Set("old.warned", old); App.Cfg.Save();
                string cur = Path.GetFullPath(HamRadioLink.Cfg.Dir ?? ".");
                string msg = Tr.T("Le journal est vide : aucune base n'est réglée dans le dossier de données actuel,\n") + cur + "\n\n" +
                    Tr.T("Une ancienne base de données (réglages, journal, MariaDB intégré) a été retrouvée ici :\n") + old + "\n\n" +
                    Tr.T("C'est le cas quand le programme est lancé depuis un autre dossier après une mise à jour.\n\nRécupérer cette base maintenant ? Les réglages et le journal retrouvés sont copiés ici (l'ancien dossier n'est pas modifié ; ce qui serait remplacé ici est gardé en .avant). Fermez d'abord l'ancien HamRadioLink s'il tourne encore.");
                if (MessageBox.Show(msg, Tr.T("Journal : ancienne base retrouvée"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                int n = 0, bad = 0; Recover(old, cur, ref n, ref bad);
                MessageBox.Show(Tr.T("Récupération terminée : ") + n + Tr.T(" fichier(s) copié(s)") + (bad > 0 ? ", " + bad + Tr.T(" en erreur (fichier utilisé ?)") : "") + ".\n\n" + Tr.T("Fermez puis relancez HamRadioLink pour retrouver votre journal."), Tr.T("Journal"), MessageBoxButtons.OK, bad > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
            }            catch { }
        }
        public static void Prepare()
        {
            try
            {
                if (WsjtListener.Disabled || (win != null && !win.IsDisposed)) return;
                App.Init();
                if (!App.Cfg.GetBool("setup.done", false) && App.Cfg.Get("db.host", "").Length == 0) { OldDataNotice(); return; }
                App.LoadLogs(); Background(0);
            }
            catch { }
        }
        // Moteur intégré démarré et base essayée hors de l'interface : le poste se commande pendant ce temps, même si le serveur du journal est éteint.
        // Sans réponse : nouvel essai toutes les 20 secondes ; le journal (contacts reçus, cluster, envoi automatique) se met en route dès qu'elle répond.
        static volatile bool preparing;
        static void Background(int wait)
        {
            System.Threading.SynchronizationContext ui = System.Threading.SynchronizationContext.Current; if (ui == null || preparing || quit) return; preparing = true;
            new System.Threading.Thread(delegate()
            {
                for (; ; wait = 20)
                {
                    for (int i = 0; i < wait * 10 && !quit && win == null; i++) System.Threading.Thread.Sleep(100);
                    if (quit || win != null) { preparing = false; return; }
                    string err = null;
                    try
                    {
                        FixMode(); if (App.Cfg.Get("db.mode", "") == "embedded") Embedded.EnsureRunning();
                        LogRef r = App.CurrentLog; if (r == null) throw new Exception(Tr.T("aucun journal dans la liste"));
                        string h, u, p; int pt; App.ServerOf(r, out h, out pt, out u, out p); Embedded.Wake(h, pt);
                        using (MySqlClient db = new MySqlClient(h, pt, u, p, r.Schema)) { db.Open(); new PeerLog(db, r.Schema); }
                    }
                    catch (Exception ex) { err = ex.Message; }
                    if (err == null) break; Alerts.Set("db", Tr.T("Base du journal injoignable, nouvel essai toutes les 20 secondes : ") + err);
                }
                ui.Post(delegate
                {
                    preparing = false; if (quit || (win != null && !win.IsDisposed)) return;
                    try { if (Connect(null)) { Alerts.Clear("db"); Create(); DxCluster.AutoStart(); } else Background(20); } catch { }
                }, null);
            }) { IsBackground = true, Name = "journal-demarrage" }.Start();
        }
        // mode « embedded » perdu ou remplacé par « external » alors que la base visée est le moteur intégré (127.0.0.1, port du moteur, mot de passe du moteur connu) et que personne n'écoute : on le redémarre
        static void FixMode()
        {
            if (App.Cfg.Get("db.mode", "") == "embedded" || !Embedded.EnginePresent || !Embedded.DataReady || App.Cfg.Get("emb.pass", "").Length == 0) return;
            string h = App.Cfg.Get("db.host", ""); int ep = App.Cfg.GetInt("emb.port", 3307), dp = App.Cfg.GetInt("db.port", 0);
            if ((h.Length == 0 || h == "127.0.0.1" || h == "localhost") && (dp == 0 || dp == ep) && !Embedded.PortOpen(ep)) { App.Cfg.Set("db.mode", "embedded"); App.Cfg.Save(); }
        }
        // Un autre journal vient d'être mis en service (assistant) : la fenêtre du journal le montre
        public static void LogChanged() { if (win != null && !win.IsDisposed) win.LogShown(); }
        static void Create()
        {
            win = new LogbookForm();
            win.FormClosing += (s, e) => { if (!quit && e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; win.Hide(); Action a = LogClosed; if (a != null) a(); AutoSend.OnLogClosed(); } };
            win.FormClosed += delegate { Action a = LogClosed; if (a != null) a(); };
            IntPtr h = win.Handle;      // crée la fenêtre sans l'afficher
            AutoSend.Attach(win); DbBackup.Attach();
        }
        // le journal s'ouvre sur l'écran de la fenêtre de commande du poste, avec ses dimensions mémorisées (plein écran compris)
        static void PlaceOnOwnerScreen(IWin32Window owner)
        {
            try
            {
                Control oc = owner as Control; Form of = oc != null ? oc.FindForm() : null; if (of == null || win == null || win.IsDisposed || App.OffScreen) return;
                Screen target = Screen.FromControl(of); if (Screen.FromControl(win).DeviceName == target.DeviceName) return;
                bool max = win.WindowState == FormWindowState.Maximized; Size sz = win.WindowState == FormWindowState.Normal ? win.Size : win.RestoreBounds.Size;
                Rectangle wa = target.WorkingArea; sz = new Size(Math.Min(sz.Width, wa.Width), Math.Min(sz.Height, wa.Height));
                win.WindowState = FormWindowState.Normal; win.StartPosition = FormStartPosition.Manual;
                win.Bounds = new Rectangle(wa.X + (wa.Width - sz.Width) / 2, wa.Y + (wa.Height - sz.Height) / 2, sz.Width, sz.Height);
                if (max) win.WindowState = FormWindowState.Maximized;
            }
            catch { }
        }
        public static void Open(IWin32Window owner)
        {
            try
            {
                if (win != null && !win.IsDisposed) { bool was = win.Visible; win.Show(); if (!was) win.Reload(); if (win.WindowState == FormWindowState.Minimized) win.WindowState = FormWindowState.Normal; PlaceOnOwnerScreen(owner); win.BringToFront(); win.Activate(); return; }
                App.Init();
                if (!App.Cfg.GetBool("setup.done", false))
                {
                    if (App.Cfg.Get("db.host", "").Length > 0) { App.Cfg.Set("setup.done", true); App.Cfg.Save(); }
                    else { using (SetupForm f = new SetupForm()) f.ShowDialog(owner); if (!App.Cfg.GetBool("setup.done", false)) return; }
                }
                Connect(owner);
                Create(); win.Show(); PlaceOnOwnerScreen(owner);
            }
            catch (Exception ex) { MessageBox.Show(owner, ex.Message, Tr.T("Journal"), MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        }

        // Connexion à la base du journal (MariaDB intégré démarré au besoin). owner = null : en silence (réception WSJT-X sans fenêtre).
        public static bool Connect(IWin32Window owner)
        {
            App.Init();
            if (App.Db != null && App.Log != null) return true;
            if (!App.Cfg.GetBool("setup.done", false) && App.Cfg.Get("db.host", "").Length == 0) return false;
            FixMode(); if (App.Cfg.Get("db.mode", "") == "embedded") { try { Embedded.EnsureRunning(); } catch (Exception ex) { if (owner != null) MessageBox.Show(owner, Tr.T("MariaDB intégré : ") + ex.Message, Tr.T("Journal")); else return false; } }
            if (App.Cfg.Get("db.host", "").Length > 0) { try { App.ConnectDb(); } catch (Exception ex) { if (owner != null) MessageBox.Show(owner, Tr.T("Connexion au journal impossible : ") + ex.Message + Tr.T("\r\n\r\nChoisissez la base dans la fenêtre suivante."), Tr.T("Journal")); return false; } }
            return App.Log != null;
        }

        // Après un QSO reçu : rafraîchit la fenêtre du journal si elle est ouverte.
        public static void Refresh() { try { if (win != null && !win.IsDisposed) win.ReloadKeep(); } catch { } }
        public static void ClusterChanged() { try { if (win != null && !win.IsDisposed) win.ApplyCluster(); } catch { } }
        // quick : Windows s'arrête et n'attend que quelques secondes ; pas d'envoi ni de sauvegarde, ils seront faits la prochaine fois
        public static void Shutdown(bool quick) { if (!quick) { try { AutoSend.OnQuit(); } catch { } try { DbBackup.OnQuit(); } catch { } } quit = true; WsjtListener.Stop(); Inbox.Stop(); try { DxCluster.Disconnect(); } catch { } try { if (win != null && !win.IsDisposed) win.Close(); } catch { } try { if (win != null && !win.IsDisposed) win.Dispose(); } catch { } try { List<Form> all = new List<Form>(); foreach (Form x in Application.OpenForms) all.Add(x); foreach (Form f in all) if (f != null && !f.IsDisposed && (f.GetType().Namespace ?? "").StartsWith("HamRadioLink.Journal")) f.Dispose(); } catch { } App.Shutdown(); }
    }

}
