using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;

namespace HamRadioLink.Journal
{
    // Contacts reçus en direct : écrits dans un fichier dès leur arrivée, retirés une fois rangés dans la base.
    // Base arrêtée, réseau coupé ou programme fermé : rien n'est perdu, ils attendent. Un seul fil les range ; ni la réception ni l'interface n'attendent la base.
    public static class Inbox
    {
        const string Dest = "APP_HAMRADIOLINK_LOG";      // journal de destination, noté avec chaque contact
        static readonly object gate = new object(); static readonly List<Dictionary<string, string>> wait = new List<Dictionary<string, string>>();
        static readonly AutoResetEvent wake = new AutoResetEvent(false); static Thread worker; static volatile bool quit; static bool loaded; static SynchronizationContext ui;
        internal static int Retry = 30000;      // ms entre deux essais quand la base ne répond pas
        public static int Count { get { lock (gate) return wait.Count; } }
        internal static string WaitFile { get { return Path.Combine(App.DataDir, "contacts-en-attente.adi"); } }
        internal static string RefusedFile { get { return Path.Combine(App.DataDir, "contacts-refuses.adi"); } }

        public static void Start()
        {
            lock (gate)
            {
                if (SynchronizationContext.Current != null) ui = SynchronizationContext.Current; quit = false; if (worker != null && worker.IsAlive) return;
                worker = new Thread(Work) { IsBackground = true, Name = "contacts-recus" }; worker.Start();
            }
        }
        public static void Stop() { quit = true; wake.Set(); }

        // Contact reçu, en ADIF (n'importe quel fil). Destination : le journal choisi pour les contacts reçus, sinon celui affiché à ce moment-là. Aucun journal réglé sur ce PC : rien à garder.
        public static void Add(string adif)
        {
            if (!App.Cfg.GetBool("setup.done", false) && App.Cfg.Get("db.host", "").Length == 0) return;
            List<Dictionary<string, string>> recs = Adif.Parse(adif); if (recs.Count == 0) return;
            string to = HamRadioLink.Cfg.Get("wsjt.log", ""); LogRef cur = App.CurrentLog; if (to.Length == 0 && cur != null) to = cur.Name;
            lock (gate) { Load(); foreach (Dictionary<string, string> r in recs) { r[Dest] = to; wait.Add(r); } Save(); }
            wake.Set();
        }
        // Journal renommé : les contacts qui l'attendent le suivent
        public static void Renamed(string from, string to) { lock (gate) { Load(); int n = 0; foreach (Dictionary<string, string> r in wait) if (To(r) == from) { r[Dest] = to; n++; } if (n > 0) Save(); } }

        static string To(Dictionary<string, string> r) { string v; return r.TryGetValue(Dest, out v) ? v : ""; }
        static string Text(IEnumerable<Dictionary<string, string>> l)
        {
            StringBuilder b = new StringBuilder(); foreach (Dictionary<string, string> r in l) { foreach (KeyValuePair<string, string> kv in r) if (kv.Value.Length > 0) b.Append(Adif.Field(kv.Key, kv.Value)); b.Append("<EOR>\r\n"); }
            return b.ToString();
        }
        // --- sous « gate » : contacts laissés par la session d'avant, puis fichier tenu à jour (supprimé quand plus rien n'attend) ---
        static void Load()
        {
            if (loaded || App.DataDir == null) return; loaded = true;
            try { if (File.Exists(WaitFile)) wait.InsertRange(0, Adif.Parse(Adif.ReadFile(WaitFile))); }
            catch (Exception ex) { CatLog.Event("journal", "contacts en attente : fichier illisible, " + ex.Message); try { File.Copy(WaitFile, WaitFile + ".illisible", true); } catch { } }
        }
        static void Save()
        {
            if (!loaded) return;
            try { if (wait.Count == 0) File.Delete(WaitFile); else { Directory.CreateDirectory(App.DataDir); SafeFile.Write(WaitFile, Adif.Head() + Text(wait), new UTF8Encoding(false), false); } }
            catch (Exception ex) { CatLog.Event("journal", "contacts en attente : fichier non écrit, " + ex.Message); }
        }

        static void Work()
        {
            bool failed = false;
            while (!quit)
            {
                if (App.DataDir == null || DbBackup.Restoring) { wake.WaitOne(500); continue; }
                List<string> all = new List<string>(); string err = null; lock (gate) { Load(); foreach (Dictionary<string, string> r in wait) if (!all.Contains(To(r))) all.Add(To(r)); }
                if (all.Count == 0) { if (failed) { failed = false; Alerts.Clear("wait"); } wake.WaitOne(60000); continue; }
                foreach (string to in all) { if (quit) return; try { Store(to); } catch (Exception ex) { err = ex.Message; } }      // un journal dont le serveur est éteint ne retient pas les contacts des autres
                if (err == null || quit) continue; failed = true;
                Alerts.Set("wait", Count + Tr.T(" contact(s) reçu(s) en attente : la base du journal ne répond pas. Ils sont gardés et seront enregistrés dès qu'elle répondra. ") + err); wake.WaitOne(Retry);
            }
        }
        // Range tous les contacts qui attendent ce journal
        static void Store(string to)
        {
            LogRef lg = App.Logs == null ? null : new List<LogRef>(App.Logs).Find(l => l.Name == to);
            if (lg == null) { lg = App.CurrentLog; if (lg == null) throw new Exception(Tr.T("aucun journal dans la liste")); if (to.Length > 0) CatLog.Event("journal", "contact reçu pour « " + to + " », journal qui n'est plus dans la liste : rangé dans « " + lg.Name + " »"); }
            string h, u, p; int pt, added = 0, done = 0; App.ServerOf(lg, out h, out pt, out u, out p); Embedded.Wake(h, pt);
            try
            {
                using (MySqlClient db = new MySqlClient(h, pt, u, p, lg.Schema) { Quick = true })
                {
                    db.Open(); PeerLog log = new PeerLog(db, lg.Schema);
                    while (!quit && !DbBackup.Restoring)
                    {
                        Dictionary<string, string> r; lock (gate) r = wait.Find(x => To(x) == to); if (r == null) break;
                        AdifImport a = new AdifImport(); a.Add(log, new List<Dictionary<string, string>> { r }, true); added += a.Added; if (a.Bad > 0) Refused(r, a.Why.Count > 0 ? a.Why[0] : "");
                        lock (gate) { wait.Remove(r); if (++done % 25 == 0) Save(); }      // arrêt brutal entre-temps : un contact déjà rangé est reconnu comme doublon
                    }
                }
            }
            finally
            {
                if (done > 0) lock (gate) Save();
                SynchronizationContext c = ui; if (added > 0 && lg == App.CurrentLog && c != null && !quit) c.Post(delegate { Hub.Refresh(); }, null);
            }
        }
        // La base répond mais refuse ce contact : gardé à part (fichier ADIF ordinaire, à corriger puis importer), et dit une fois
        static void Refused(Dictionary<string, string> r, string why)
        {
            string f = RefusedFile; try { File.AppendAllText(f, (File.Exists(f) ? "" : Adif.Head()) + Text(new[] { r }), new UTF8Encoding(false)); } catch (Exception ex) { CatLog.Event("journal", "contact refusé non gardé : " + ex.Message); }
            Alerts.Set("refus", Tr.T("Contact reçu mais refusé par la base : ") + why + "\r\n" + Tr.T("Il est gardé dans ") + f);
        }
    }
}
