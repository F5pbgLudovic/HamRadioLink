using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace HamRadioLink.Journal
{
    // Barres d'outils / menus qui réagissent dès le premier clic (sans clic d'activation de la fenêtre).
    public class ClickToolStrip : ToolStrip { protected override void WndProc(ref Message m) { base.WndProc(ref m); if (m.Msg == 0x21 && m.Result == (IntPtr)2) m.Result = (IntPtr)1; } }
    public class ClickMenuStrip : MenuStrip { protected override void WndProc(ref Message m) { base.WndProc(ref m); if (m.Msg == 0x21 && m.Result == (IntPtr)2) m.Result = (IntPtr)1; } }

    public class ClusterDef
    {
        public string Name = "", Host = "", Login = "", Pass = ""; public int Port = 7300;
        public override string ToString() { return Name + "  (" + Host + ":" + Port + ")"; }
    }

    public class Spot { public string Call, Spotter, Comment, Band, Time, SpCont; public int SpDxcc; public double Khz; public DateTime Got = DateTime.Now; }

    // Client DX Cluster (telnet) : liste des clusters enregistrés, connexion, spots, trames brutes.
    public static class DxCluster
    {
        public static readonly List<Spot> Spots = new List<Spot>();
        // Deux connexions simultanées possibles (emplacement 0 = cluster actif, 1 = second cluster) ; chacune a ses trames et son cluster de secours en cours.
        public class ClSlot { public int Id; public volatile bool Run, Live; public int Gen; public TcpClient Tcp; public volatile Stream Cur; public ClusterDef Current; public string Status = Tr.T("Déconnecté"); public List<string> Names = new List<string>(); public readonly List<string> Frames = new List<string>(); public ClSlot(int id) { Id = id; } }
        public static readonly ClSlot[] Slots = { new ClSlot(0), new ClSlot(1) };
        public static int View;   // emplacement dont les trames sont affichées en bas du journal
        [ThreadStatic] static ClSlot curSlot;
        public static List<string> Frames { get { return Slots[View].Frames; } }
        public static ClusterDef Current { get { return Slots[View].Current; } }
        public static string Status { get { string a = Slots[0].Run ? Slots[0].Status : "", b = Slots[1].Run ? Slots[1].Status : ""; return a.Length > 0 && b.Length > 0 ? a + "\r\n" + b : a.Length > 0 ? a : b.Length > 0 ? b : Tr.T("Déconnecté"); } }
        // État de chaque cluster nommé : 1 connecté, 2 refus / erreur (avec la raison) ; absent = neutre
        static readonly Dictionary<string, string[]> ClStates = new Dictionary<string, string[]>();
        public static int StateOf(string name, out string msg) { lock (ClStates) { string[] v; if (name != null && ClStates.TryGetValue(name, out v)) { msg = v[1]; return int.Parse(v[0]); } } msg = ""; return 0; }
        static void SetState(string name, int st, string msg) { lock (ClStates) { if (st == 0) ClStates.Remove(name); else ClStates[name] = new[] { st.ToString(), msg ?? "" }; } }
        public static string Sel { get { return App.Cfg.Get("cl.sel", ""); } }
        public static string Sel2 { get { return App.Cfg.Get("cl.sel2", ""); } }
        public static int ReconSec { get { int v = App.Cfg.GetInt("cl.recos", 15); return v < 15 ? 15 : v > 90 ? 90 : v / 15 * 15; } set { App.Cfg.Set("cl.recos", value.ToString()); HamRadioLink.Cfg.Save(); } }
        public static event Action Changed; public static event Action<Spot> SpotClicked;   // clic sur un indicatif de la réglette : la fenêtre « Ajouter » ouverte le reprend
        public static void RaiseSpotClicked(Spot s) { Action<Spot> h = SpotClicked; if (h != null) h(s); }
        static SynchronizationContext ui;

        public static bool ShowStrip { get { return App.Cfg.Get("cl.strip", "1") == "1"; } set { Set("cl.strip", value); } }
        public static bool ShowFrames { get { return App.Cfg.Get("cl.frames", "1") == "1"; } set { Set("cl.frames", value); } }
        public static bool AutoConnect { get { return App.Cfg.Get("cl.auto", "1") == "1"; } set { Set("cl.auto", value); } }
        public static bool AutoReconnect { get { return App.Cfg.Get("cl.reco", "1") == "1"; } set { Set("cl.reco", value); } }
        public static bool ShowVfoA { get { return App.Cfg.Get("cl.vfoa", "1") == "1"; } set { Set("cl.vfoa", value); } }
        public static bool ShowVfoB { get { return App.Cfg.Get("cl.vfob", "1") == "1"; } set { Set("cl.vfob", value); } }
        // Filtres : 0 numérique, 1 CW, 2 phonie, 3 FreeDV (tout coché par défaut)
        public static bool Shows(int n) { return App.Cfg.Get("cl.f" + n, "1") == "1"; }
        public static void SetShows(int n, bool v) { Set("cl.f" + n, v); Hub.ClusterChanged(); }
        static readonly double[] Ft = { 1840, 1842, 3573, 3575, 5357, 7047.5, 7074, 10136, 10140, 14074, 14080, 18100, 18104, 21074, 21140, 24915, 24919, 28074, 28180, 50313, 50318, 144174 };
        static readonly double[][] CwBand = { new[] { 1810.0, 1838 }, new[] { 3500.0, 3570 }, new[] { 7000.0, 7040 }, new[] { 10100.0, 10130 }, new[] { 14000.0, 14070 }, new[] { 18068.0, 18095 }, new[] { 21000.0, 21070 }, new[] { 24890.0, 24915 }, new[] { 28000.0, 28070 } };
        // Les modes sont cherchés en mots entiers : « FT2000 », « FT817 » ou « FT450 » dans un commentaire est un poste, pas un mode numérique.
        static readonly Regex RxDigi = new Regex(@"\b(FT8|FT4|FT2|FST4W?|JT4|Q65|MSK144)\b|\bJS8|RTTY|PSK|JT65|JT9|MFSK", RegexOptions.Compiled), RxAm = new Regex(@"(?<![/\w])AM\b", RegexOptions.Compiled), RxFm = new Regex(@"\bFM\b", RegexOptions.Compiled);
        // « FM » veut souvent dire « from » dans un commentaire : ce n'est un mode que là où l'on trafique en FM
        static bool IsFm(Spot s, string c)
        {
            double k = s.Khz; if (k < 29000 || (k >= 50000 && k < 50500) || (k >= 70000 && k < 70250) || (k >= 144000 && k < 144500) || (k >= 432000 && k < 432500) || (k >= 1296000 && k < 1296500)) return false;
            return RxFm.IsMatch(c);
        }
        public static int KindOf(Spot s)
        {
            string c = (s.Comment ?? "").ToUpperInvariant();
            if (c.Contains("FREEDV") || c.Contains("RADE")) return 3;
            if (RxDigi.IsMatch(c)) return 0;
            if (Regex.IsMatch(c, @"\bCW\b")) return 1;
            if (c.Contains("SSB") || c.Contains("LSB") || c.Contains("USB") || RxAm.IsMatch(c) || IsFm(s, c)) return 2;
            if (Math.Abs(s.Khz - 14236) < 2 || Math.Abs(s.Khz - 7177) < 2) return 3;
            foreach (double f in Ft) if (Math.Abs(s.Khz - f) < 3) return 0;
            foreach (double[] r in CwBand) if (s.Khz >= r[0] && s.Khz <= r[1]) return 1;
            return 2;
        }
        // Filtre « spots envoyés par » : continents (EU, NA, SA, AS, AF, OC, AN ; tout coché par défaut) et/ou pays DXCC choisis de la station qui a posté le spot.
        // Un spot passe si le continent de son posteur est coché OU si son pays est dans la liste ; pour « seulement les USA » : décocher tous les continents et choisir les USA.
        public static readonly string[] Conts = { "EU", "NA", "SA", "AS", "AF", "OC", "AN" };
        public static bool SpotterCont(string c) { return App.Cfg.Get("cl.sp." + c, "1") == "1"; }
        public static void SetSpotterCont(string c, bool v) { Set("cl.sp." + c, v); Hub.ClusterChanged(); }
        static HashSet<int> spCountries = new HashSet<int>(); static string spKey = "";
        public static HashSet<int> SpCountries
        {
            get { string k = App.Cfg.Get("cl.spd", ""); if (k != spKey) { spKey = k; HashSet<int> h = new HashSet<int>(); foreach (string x in k.Split(',')) { int n; if (int.TryParse(x, out n)) h.Add(n); } spCountries = h; } return spCountries; }
        }
        public static void SetSpCountries(IEnumerable<int> l) { List<string> t = new List<string>(); foreach (int n in l) t.Add(n.ToString()); App.Cfg.Set("cl.spd", string.Join(",", t.ToArray())); HamRadioLink.Cfg.Save(); Hub.ClusterChanged(); }
        // Noms des pays choisis dont le continent n'est pas coché (ceux d'un continent coché sont déjà inclus), triés.
        public static List<string> SpCountryNames()
        {
            List<string> pn = new List<string>();
            foreach (int dx in SpCountries) { Country pc = null; foreach (Country x in Countries.All) if (x.Dxcc == dx && !x.Deleted) { pc = x; break; } if (pc != null && !(pc.Cont != null && SpotterCont(pc.Cont.ToUpperInvariant()))) pn.Add(pc.Name); }
            pn.Sort(StringComparer.CurrentCultureIgnoreCase); return pn;
        }
        static bool ContFilterOn() { foreach (string c in Conts) if (!SpotterCont(c)) return true; return SpCountries.Count > 0; }
        static void ContOf(Spot s)
        {
            string call = (s.Spotter ?? "").Trim().ToUpperInvariant(); int d = call.IndexOf('-'); if (d > 0) call = call.Substring(0, d);   // F5ABC-# (skimmer) -> F5ABC
            Country c = call.Length > 0 ? Countries.Find(call) : null; s.SpCont = c == null || c.Cont == null ? "" : c.Cont.ToUpperInvariant(); s.SpDxcc = c == null ? 0 : c.Dxcc;
        }
        // Sans table des pays chargée, rien n'est filtré ; un posteur inconnu est masqué dès qu'un filtre est actif.
        public static bool ContOk(Spot s)
        {
            if (!ContFilterOn() || !Countries.Loaded) return true;
            if (s.SpCont == null) ContOf(s);
            return (s.SpCont.Length > 0 && SpotterCont(s.SpCont)) || (s.SpDxcc != 0 && SpCountries.Contains(s.SpDxcc));
        }
        public static bool Allowed(Spot s) { return Shows(KindOf(s)) && ContOk(s); }
        // Modes à essayer sur le poste (le premier existant dans sa liste est retenu).
        public static string ModeCandidates(Spot s)
        {
            int k = KindOf(s); string c = (s.Comment ?? "").ToUpperInvariant();
            if (k == 1) return "CW";
            if (k == 0) return c.Contains("RTTY") ? Tr.T("RTTY|RTTY-L|DATA-LSB|LSB") : Tr.T("DATA-USB|USB-D|PKT-USB|USB");
            if (IsFm(s, c)) return "FM"; if (RxAm.IsMatch(c)) return "AM";
            if (c.Contains("LSB")) return "LSB"; if (c.Contains("USB")) return "USB";
            return s.Khz < 10000 && !(s.Khz >= 5000 && s.Khz < 5500) ? "LSB" : "USB";      // 60 m : USB partout
        }
        // Alertes : lignes « ou|texte » / « et|texte » (la 1re ligne n'a pas d'opérateur). Évaluées de haut en bas ; bip quand un spot en direct correspond.
        public class AlertLine { public string Op = "ou", Text = ""; }
        public static bool AlertsOn { get { return App.Cfg.Get("cl.alert", "1") == "1"; } set { Set("cl.alert", value); } }
        public static List<AlertLine> LoadAlerts()
        {
            List<AlertLine> l = new List<AlertLine>();
            foreach (string e in App.Cfg.Get("cl.alerts", "").Split(new[] { ";;" }, StringSplitOptions.RemoveEmptyEntries)) { int i = e.IndexOf('|'); if (i < 0) continue; l.Add(new AlertLine { Op = e.Substring(0, i) == "et" ? "et" : "ou", Text = e.Substring(i + 1) }); }
            return l;
        }
        public static void SaveAlerts(List<AlertLine> l)
        {
            List<string> s = new List<string>(); foreach (AlertLine a in l) if (a.Text.Trim().Length > 0) s.Add(a.Op + "|" + a.Text.Replace(";;", " ").Replace("\r", " ").Replace("\n", " "));
            App.Cfg.Set("cl.alerts", string.Join(";;", s.ToArray())); HamRadioLink.Cfg.Save();
        }
        public static bool Matches(Spot sp, List<AlertLine> l)
        {
            string hay = (sp.Call + " " + sp.Comment + " " + sp.Khz.ToString("0.0", CultureInfo.InvariantCulture)).ToUpperInvariant(); bool? r = null;
            foreach (AlertLine a in l)
            {
                string t = a.Text.Trim().ToUpperInvariant(); if (t.Length == 0) continue;
                bool m = hay.Contains(t); if (r == null) r = m; else r = a.Op == "et" ? (r.Value && m) : (r.Value || m);
            }
            return r == true;
        }
        public static void Beep() { ThreadPool.QueueUserWorkItem(delegate { try { Console.Beep(1100, 180); Console.Beep(1400, 180); } catch { } }); }
        static void Set(string k, bool v) { App.Cfg.Set(k, v ? "1" : "0"); HamRadioLink.Cfg.Save(); }

        // Liste : « nom|hôte|port|login|mot de passe » séparés par ;;
        // Clusters publics fournis d'office : toujours présents dans la liste, non supprimables (leur login reste modifiable).
        static readonly string[] Builtin = {
            "F4IAA|f4iaadx.ddns.net|7300", "W3LPL|dxc.w3lpl.net|7373", "VE7CC|ve7cc.net|23", "K1TTT|k1ttt.net|7373", "NC7J|dxc.nc7j.com|7373",
            "AE5E|dxc.ae5e.com|7300", "HamQTH|hamqth.com|7300", "DXFun|dxfun.com|8000", "WA9PIE|dxc.wa9pie.net|8000", "DXSpots|dxspots.com|7300" };
        public static bool IsBuiltin(string name) { foreach (string b in Builtin) if (b.Substring(0, b.IndexOf('|')) == name) return true; return false; }
        public static List<ClusterDef> Load()
        {
            List<ClusterDef> l = new List<ClusterDef>();
            foreach (string e in App.Cfg.Get("cl.list", "").Split(new[] { ";;" }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] f = e.Split('|'); if (f.Length < 3) continue; int p; int.TryParse(f[2], out p);
                l.Add(new ClusterDef { Name = f[0], Host = f[1], Port = p > 0 ? p : 7300, Login = f.Length > 3 ? f[3] : "", Pass = f.Length > 4 ? f[4] : "" });
            }
            foreach (string b in Builtin) { string[] f = b.Split('|'); if (!l.Exists(x => x.Name == f[0])) l.Add(new ClusterDef { Name = f[0], Host = f[1], Port = int.Parse(f[2]) }); }
            return l;
        }
        public static void Save(List<ClusterDef> l)
        {
            List<string> s = new List<string>(); foreach (ClusterDef c in l) s.Add(c.Name.Replace("|", " ") + "|" + c.Host + "|" + c.Port + "|" + c.Login + "|" + c.Pass);
            App.Cfg.Set("cl.list", string.Join(";;", s.ToArray())); HamRadioLink.Cfg.Save();
        }

        static void Raise() { Action a = Changed; if (a == null) return; if (ui != null) ui.Post(delegate { a(); }, null); else a(); }

        public static void AutoStart()
        {
            ui = SynchronizationContext.Current ?? ui;
            if (!AutoConnect || Connected) return;
            // On reconnecte les mêmes clusters que ceux connectés à l'arrêt (un seul ou les deux) ; s'ils ne répondent pas, le cluster de secours prend le relais.
            string o0 = App.Cfg.Get("cl.on0", ""), o1 = App.Cfg.Get("cl.on1", "");
            if (o0.Length == 0 && o1.Length == 0) { ConnectConfigured(); return; }   // pas encore d'historique : comme avant
            List<ClusterDef> l = Load(); ClusterDef d0 = o0 == "1" ? l.Find(x => x.Name == Sel) : null, d1 = o1 == "1" && Sel2.Length > 0 ? l.Find(x => x.Name == Sel2) : null;
            if (d0 != null) Connect(0, d0);
            if (d1 != null && (d0 == null || d1.Name != d0.Name)) Connect(1, d1);
        }
        // Déconnexion voulue par l'utilisateur : le cluster ne sera pas reconnecté au prochain démarrage (contrairement à la fermeture du programme).
        public static void UserDisconnect(int slot) { Disconnect(slot); App.Cfg.Set("cl.on" + slot, "0"); HamRadioLink.Cfg.Save(); }
        public static void UserDisconnect() { UserDisconnect(0); UserDisconnect(1); }
        // Connecte le cluster actif et, s'il est choisi, le second cluster.
        public static void ConnectConfigured()
        {
            List<ClusterDef> l = Load(); ClusterDef d = l.Find(x => x.Name == Sel) ?? (l.Count > 0 ? l[0] : null), d2 = Sel2.Length > 0 ? l.Find(x => x.Name == Sel2) : null;
            if (d != null) Connect(0, d);
            if (d2 != null && (d == null || d2.Name != d.Name)) Connect(1, d2); else UserDisconnect(1);
        }

        public static bool Connected { get { return Slots[0].Run || Slots[1].Run; } }
        // clusters de secours (priorité : celui choisi, puis secours 1, puis secours 2)
        public static string Rescue(int n) { return App.Cfg.Get("cl.rescue" + n, ""); }
        public static void SetRescue(int n, string name) { App.Cfg.Set("cl.rescue" + n, name ?? ""); HamRadioLink.Cfg.Save(); }
        public static bool AutoSearch { get { return App.Cfg.Get("cl.search", "0") == "1"; } set { Set("cl.search", value); } }
        static List<ClusterDef> Chain(ClusterDef d, int slot)
        {
            List<ClusterDef> l = new List<ClusterDef> { d }, all = Load(); ClSlot o = Slots[1 - slot]; string other = o.Run && o.Current != null ? o.Current.Name : "";
            for (int n = 1; n <= 2; n++) { string nm = Rescue(n); if (nm.Length == 0 || nm == other) continue; ClusterDef x = all.Find(y => y.Name == nm); if (x != null && !l.Exists(y => y.Name == x.Name)) l.Add(x); }
            if (AutoSearch) foreach (ClusterDef x in all) if (x.Name != other && !l.Exists(y => y.Name == x.Name)) l.Add(x);   // recherche automatique : tous les autres clusters connus, dans l'ordre de la liste
            return l;
        }
        // Découverte de nouveaux clusters : lecture d'un annuaire public de clusters telnet (une simple page web, aucune donnée personnelle envoyée),
        // puis test de connexion TCP de chaque adresse inconnue ; seuls les clusters qui répondent sont proposés.
        public const string DirUrl = "https://www.qsl.net/kl7jef/telnetcluster.htm";
        public static List<ClusterDef> Discover()
        {
            string html; using (System.Net.WebClient w = new System.Net.WebClient()) { w.Headers["User-Agent"] = "HamRadioLink"; w.Encoding = Encoding.UTF8; html = w.DownloadString(DirUrl); }
            List<ClusterDef> known = Load(), cand = new List<ClusterDef>(); HashSet<string> seen = new HashSet<string>();
            foreach (Match m in Regex.Matches(html, "telnet://([A-Za-z0-9.\\-]+):(\\d{2,5})\"[^>]*>([^<]{1,40})</a>"))
            {
                string host = m.Groups[1].Value.ToLowerInvariant(); int port = int.Parse(m.Groups[2].Value); if (port < 1 || port > 65535 || host.IndexOf('.') < 0) continue;
                if (!seen.Add(host + ":" + port) || known.Exists(k => k.Host.ToLowerInvariant() == host && k.Port == port)) continue;
                string nm = m.Groups[3].Value.Trim(); if (nm.Length == 0 || nm.Contains("|") || nm.Contains(";;")) nm = host;
                cand.Add(new ClusterDef { Name = nm, Host = host, Port = port });
            }
            List<ClusterDef> ok = new List<ClusterDef>(); object lk = new object();
            System.Threading.Tasks.Parallel.ForEach(cand, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 24 }, c => { if (Reachable(c)) lock (lk) ok.Add(c); });
            ok.Sort((a, b) => cand.IndexOf(a).CompareTo(cand.IndexOf(b)));
            foreach (ClusterDef c in ok) { string b = c.Name; int n = 2; while (known.Exists(k => k.Name == c.Name) || ok.Exists(o => o != c && o.Name == c.Name && ok.IndexOf(o) < ok.IndexOf(c))) c.Name = b + " " + n++; }
            return ok;
        }
        // Test d'un cluster sans rien lui envoyer : connexion TCP puis attente de son invite ; retourne null si le cluster répond, sinon la raison.
        public static string Probe(ClusterDef d)
        {
            try
            {
                using (TcpClient t = new TcpClient())
                {
                    IAsyncResult ar = t.BeginConnect(d.Host, d.Port, null, null); if (!ar.AsyncWaitHandle.WaitOne(5000)) return Tr.T("pas de réponse en 5 s");
                    t.EndConnect(ar); t.ReceiveTimeout = 6000; byte[] b = new byte[512]; int n = t.GetStream().Read(b, 0, b.Length); return n > 0 ? null : Tr.T("connexion fermée aussitôt");
                }
            }
            catch (SocketException ex) { return ex.Message; }
            catch (IOException) { return Tr.T("connecté, mais aucune invite reçue en 6 s"); }
            catch (Exception ex) { return ex.Message; }
        }
        static bool Reachable(ClusterDef d)
        {
            try { using (TcpClient t = new TcpClient()) { IAsyncResult ar = t.BeginConnect(d.Host, d.Port, null, null); bool ok = ar.AsyncWaitHandle.WaitOne(4000) && t.Connected; if (ok) t.EndConnect(ar); return ok; } } catch { return false; }
        }

        public static void Connect(ClusterDef d) { Connect(0, d); }
        public static void Connect(int slot, ClusterDef d)
        {
            ClSlot ot = Slots[1 - slot]; if (ot.Run && ot.Current != null && ot.Current.Name == d.Name) return;   // déjà connecté dans l'autre emplacement
            Disconnect(slot); ui = SynchronizationContext.Current ?? ui; ClSlot sl = Slots[slot]; sl.Current = d; sl.Run = true; int my = ++sl.Gen; App.Cfg.Set(slot == 0 ? "cl.sel" : "cl.sel2", d.Name); App.Cfg.Set("cl.on" + slot, "1"); HamRadioLink.Cfg.Save();
            List<ClusterDef> chain = Chain(d, slot); sl.Names = chain.ConvertAll(x => x.Name);
            sl.Status = d.Name + " : " + Tr.T("connexion à ") + d.Host + ":" + d.Port + "…"; Raise();
            Thread th = new Thread(delegate() { Loop(sl, chain, my); }) { IsBackground = true, Name = "dx-cluster" + slot }; th.Start();
        }

        public static void Disconnect() { Disconnect(0); Disconnect(1); }
        public static void Disconnect(int slot)
        {
            ClSlot sl = Slots[slot]; bool was = sl.Run; sl.Run = false; sl.Live = false; sl.Gen++; try { if (sl.Tcp != null) sl.Tcp.Close(); } catch { } sl.Tcp = null; sl.Cur = null; sl.Status = Tr.T("Déconnecté");
            foreach (string n in sl.Names) SetState(n, 0, ""); sl.Names = new List<string>(); if (was) Raise();
        }

        static bool Taken(ClSlot sl, string name) { ClSlot o = Slots[1 - sl.Id]; return o.Run && o.Live && o.Current != null && o.Current.Name == name; }
        static void Loop(ClSlot sl, List<ClusterDef> chain, int my)
        {
            curSlot = sl; int idx = 0, fails = 0; bool resc = chain.Count > 1, anyOk = false;   // fails : tours entièrement ratés d'affilée (attente doublée pour ne pas harceler les serveurs)
            while (sl.Run && sl.Gen == my)
            {
                ClusterDef d = chain[idx]; sl.Current = d; bool connected = false; string why = null; TcpClient c = new TcpClient();
                try
                {
                    c.Connect(d.Host, d.Port); NetUtil.KeepAlive(c.Client, 60000, 10000);      // liaison morte sans prévenir (box, veille) : reconnue en 2 minutes, au lieu de rester « connecté » sans plus recevoir de spot
                    if (!sl.Run || sl.Gen != my) { c.Close(); return; }      // déconnecté, ou un autre cluster choisi pendant l'attente
                    sl.Tcp = c; sl.Live = true; connected = true; anyOk = true; fails = 0; SetState(d.Name, 1, ""); sl.Status = Tr.T("Connecté à ") + d.Name + (idx > 0 ? " (" + Tr.T("secours") + " " + idx + ")" : ""); Raise();
                    if (idx > 0) ThreadPool.QueueUserWorkItem(delegate { try { while (sl.Run && my == sl.Gen && sl.Tcp == c) { for (int k = 0; k < 120 && sl.Run && my == sl.Gen && sl.Tcp == c; k++) Thread.Sleep(1000); if (sl.Run && my == sl.Gen && sl.Tcp == c && Reachable(chain[0])) { idx = -1; try { c.Close(); } catch { } } } } catch { } });   // sur un secours : on revient au cluster principal dès qu'il répond
                    Stream s = c.GetStream(); sl.Cur = s; byte[] buf = new byte[4096]; StringBuilder line = new StringBuilder(); bool sentL = false, sentP = false; int skip = 0;
                    string login = d.Login.Length > 0 ? d.Login : App.Cfg.Get("me.call", "");
                    ThreadPool.QueueUserWorkItem(delegate { try { for (int k = 0; k < 120 && !sentL && sl.Run && my == sl.Gen && sl.Tcp == c; k++) Thread.Sleep(500); Thread.Sleep(3000); if (sentL && sl.Run && my == sl.Gen && sl.Tcp == c) Send(s, "sh/dx 30"); } catch { } });   // une fois l'indicatif donné : derniers spots, puis le flux continu
                    while (sl.Run && my == sl.Gen)
                    {
                        int n = s.Read(buf, 0, buf.Length); if (n <= 0) { why = Tr.T("connexion fermée par le cluster"); break; }
                        for (int i = 0; i < n; i++)
                        {
                            byte b = buf[i];
                            if (skip > 0) { skip--; continue; } if (b == 255) { skip = 2; continue; }       // négociation telnet ignorée (trois octets, parfois coupés entre deux paquets)
                            if (b == '\n') { Line(line.ToString().TrimEnd('\r')); line.Length = 0; } else if (b != '\r') line.Append((char)b);
                        }
                        string p = line.ToString().ToLowerInvariant();
                        if (!sentL && login.Length > 0 && (p.TrimEnd().EndsWith("login:") || p.TrimEnd().EndsWith("call:") || p.TrimEnd().EndsWith("callsign:") || p.TrimEnd().EndsWith("call :"))) { Send(s, login); sentL = true; Line(line.ToString()); line.Length = 0; }
                        else if (!sentP && d.Pass.Length > 0 && p.TrimEnd().EndsWith("password:")) { Send(s, d.Pass); sentP = true; Line(line.ToString()); line.Length = 0; }
                    }
                }
                catch (Exception ex) { if (sl.Run && my == sl.Gen) { why = ex.Message; sl.Status = Tr.T("Erreur : ") + ex.Message; Raise(); } }
                try { c.Close(); } catch { }
                if (!sl.Run || my != sl.Gen) return; sl.Live = false;
                if (why != null) { SetState(d.Name, 2, why); Raise(); }
                if (idx == -1) { idx = 0; continue; }   // retour au principal
                int nx = idx + 1; while (nx < chain.Count && Taken(sl, chain[nx].Name)) nx++;   // un secours déjà utilisé par l'autre cluster est sauté : les secours servent indifféremment à l'un ou à l'autre
                if (resc && nx < chain.Count) { idx = nx; sl.Status = Tr.T("Cluster injoignable : bascule sur ") + chain[idx].Name; Raise(); Thread.Sleep(1500); continue; }   // cluster suivant dans la liste de priorité
                if (resc && !connected || resc) idx = 0;
                if (!AutoReconnect) { sl.Run = false; sl.Status = Tr.T("Déconnecté"); Raise(); return; }
                if (!anyOk) fails++; anyOk = false; int wait = (int)Math.Min(600, ReconSec * Math.Pow(2, Math.Min(fails - 1, 6) < 0 ? 0 : Math.Min(fails - 1, 6)));
                sl.Status = Tr.T("Reconnexion dans ") + wait + " s…"; Raise();
                for (int i = 0; i < wait && sl.Run && my == sl.Gen; i++) Thread.Sleep(1000);
            }
        }

        // Envoie un spot au cluster connecté (commande « DX fréquence_kHz indicatif commentaire ») ; retourne null si envoyé, sinon la raison
        public static string SendSpot(string call, double khz, string comment)
        {
            ClSlot sl = Slots[View].Run && Slots[View].Cur != null ? Slots[View] : (Slots[0].Run && Slots[0].Cur != null ? Slots[0] : Slots[1]); Stream s = sl.Cur; if (!sl.Run || sl.Tcp == null || s == null) return Tr.T("Aucun cluster connecté : choisissez-en un avec le bouton du cluster.");
            call = (call ?? "").Trim().ToUpperInvariant(); if (call.Length < 3 || call.IndexOfAny(new[] { ' ', '\r', '\n' }) >= 0) return Tr.T("Indicatif invalide.");
            if (khz < 100 || khz > 1500000) return Tr.T("Fréquence invalide (en kHz).");
            comment = (comment ?? "").Replace("\r", " ").Replace("\n", " ").Trim(); if (comment.Length > 80) comment = comment.Substring(0, 80);
            try { lock (s) Send(s, "DX " + khz.ToString("0.0", CultureInfo.InvariantCulture) + " " + call + (comment.Length > 0 ? " " + comment : "")); return null; }
            catch (Exception ex) { return ex.Message; }
        }

        static void Send(Stream s, string t) { byte[] b = Encoding.ASCII.GetBytes(t + "\r\n"); s.Write(b, 0, b.Length); }

        static readonly Regex Rx = new Regex(@"^DX de ([^:\s]+):\s*([\d.]+)\s+(\S+)\s+(.*?)\s*(\d{4})Z", RegexOptions.IgnoreCase);

        // Réponse à sh/dx :   14074.0  DL1XX  19-Nov-2026 0830Z  commentaire <F5ABC>
        static readonly Regex Rx2 = new Regex(@"^\s*([\d.]+)\s+(\S+)\s+\d+-\w+-\d+\s+(\d{4})Z\s*(.*?)\s*<([^>]+)>", RegexOptions.IgnoreCase);

        static void Line(string t)
        {
            if (t.Length == 0) return;
            ClSlot fs = curSlot ?? Slots[0]; lock (fs.Frames) { fs.Frames.Add(t); if (fs.Frames.Count > 300) fs.Frames.RemoveAt(0); }
            Match m = Rx.Match(t); Spot sp = null; double k;
            bool live = false;
            if (m.Success && double.TryParse(m.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out k))
            { sp = new Spot { Spotter = m.Groups[1].Value, Khz = k, Call = m.Groups[3].Value, Comment = m.Groups[4].Value, Time = m.Groups[5].Value }; live = true; }
            else { m = Rx2.Match(t); if (m.Success && double.TryParse(m.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out k)) sp = new Spot { Khz = k, Call = m.Groups[2].Value, Time = m.Groups[3].Value, Comment = m.Groups[4].Value, Spotter = m.Groups[5].Value }; }
            if (sp != null)
            {
                sp.Band = WsjtListener.BandOf((long)(sp.Khz * 1000));
                if (live && AlertsOn) { try { if (Matches(sp, LoadAlerts())) Beep(); } catch { } }
                lock (Spots) { Spots.RemoveAll(x => x.Call == sp.Call && Math.Abs(x.Khz - sp.Khz) < 0.5); Spots.Insert(0, sp); if (Spots.Count > 400) Spots.RemoveAt(Spots.Count - 1); }
            }
            Raise();
        }
    }

    // Réglette verticale à droite sur toute la hauteur : échelle de la bande (haut = bas de bande), indicatifs du cluster,
    // curseurs du VFO A (rouge) et du VFO B (bleu). Automatique = bande du VFO en service, ou bande choisie à la main.
    public class ClusterStrip : Panel
    {
        readonly ComboBox band, dur; readonly Panel top; readonly Ruler ruler; readonly Label state; readonly ZoomPair zp;
        // zoom du texte de la réglette (bande, indicatifs, état), propre à cette zone
        public void ApplyZoom() { float z = LogZoom.Factor("cl"); ruler.Zoom = z; Font fb = new Font(Ui.Normal.FontFamily, Ui.Normal.Size * z); band.Font = fb; dur.Font = fb; top.Height = band.Height; state.Font = fb; state.Height = (int)Math.Ceiling(fb.Height * 2.2); }
        public ClusterStrip()
        {
            Dock = DockStyle.Right; Width = 200; Font = Ui.Normal;
            top = new Panel { Dock = DockStyle.Top, Height = 24 };
            band = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList }; band.Items.Add(Tr.T("Auto (bande du poste)")); foreach (string s in WsjtListener.BandNames) band.Items.Add(s); band.SelectedIndex = 0;
            band.SelectedIndexChanged += delegate { Fill(); };
            // durée d'affichage d'un spot : 5 à 30 minutes (pas de 5), mémorisée
            dur = new ComboBox { Dock = DockStyle.Right, DropDownStyle = ComboBoxStyle.DropDownList, Width = 64 };
            for (int m = 5; m <= 30; m += 5) dur.Items.Add(m + " min");
            dur.SelectedIndex = Math.Max(0, Math.Min(5, App.Cfg.GetInt("cl.spotmin", 15) / 5 - 1));
            dur.SelectedIndexChanged += delegate { App.Cfg.Set("cl.spotmin", ((dur.SelectedIndex + 1) * 5).ToString()); try { App.Cfg.Save(); } catch { } Fill(); };
            top.Controls.Add(band); top.Controls.Add(dur);
            state = new Label { Dock = DockStyle.Bottom, Height = 34, ForeColor = SystemColors.GrayText };
            ruler = new Ruler { Dock = DockStyle.Fill };
            zp = new ZoomPair { Dock = DockStyle.Top, Height = 26, Right = true, Zone = "cl", Named = "taille du texte du cluster" }; zp.Step += delegate(int d) { LogZoom.Step("cl", d); ApplyZoom(); };
            Controls.Add(ruler); Controls.Add(zp); Controls.Add(top); Controls.Add(state); ApplyZoom(); band.AccessibleName = "bande du cluster"; dur.AccessibleName = "durée d'affichage des spots"; top.TabIndex = 0; ruler.TabIndex = 1; zp.TabIndex = 2; state.TabIndex = 3;
            DxCluster.Changed += Fill; Disposed += delegate { DxCluster.Changed -= Fill; };
            System.Windows.Forms.Timer t = new System.Windows.Forms.Timer { Interval = 700 }; t.Tick += delegate { Fill(); }; t.Start(); Disposed += delegate { t.Dispose(); };
            Fill();
        }
        // Bande affichée : choisie, sinon celle du VFO en service, sinon (poste non connecté) la dernière connue ou 20m.
        static string last = "20m";
        string CurBand() { if (band.SelectedIndex > 0) return (string)band.SelectedItem; string b = RigState.Hz > 0 ? WsjtListener.BandOf(RigState.Hz) : ""; if (b.Length > 0) last = b; return last; }
        void Fill()
        {
            string b = CurBand(); int bi = Array.IndexOf(WsjtListener.BandNames, b); if (bi < 0) return;
            state.Text = DxCluster.Status + (band.SelectedIndex == 0 ? Tr.T("\r\nBande : ") + b + (RigState.Hz > 0 ? "" : Tr.T(" (poste non connecté)")) : "");
            int hh = TextRenderer.MeasureText(state.Text, state.Font, new Size(Math.Max(20, state.Width), 2000), TextFormatFlags.WordBreak).Height + 6; if (state.Height != hh) state.Height = hh;   // hauteur selon le texte : deux clusters + bande = plusieurs lignes, rien n'est coupé
            List<Spot> l = new List<Spot>(); lock (DxCluster.Spots) { DateTime lim = DateTime.Now.AddMinutes(-(dur.SelectedIndex + 1) * 5); foreach (Spot s in DxCluster.Spots) if (s.Band == b && s.Got >= lim && DxCluster.Allowed(s)) l.Add(s); }
            ruler.Set(WsjtListener.Bands[bi][0] * 1000, WsjtListener.Bands[bi][1] * 1000, l, DxCluster.ShowVfoA ? RigState.HzA / 1000.0 : 0, DxCluster.ShowVfoB ? RigState.HzB / 1000.0 : 0);
        }
    }

    // Échelle verticale : molette = zoom (le texte garde sa taille, seule l'échelle s'étire), glisser = déplacer, clic sur un indicatif = régler le poste,
    // clic droit = filtres de modes.
    class Ruler : Control, INavParts, INavMenu
    {
        double lo, hi, vlo, vhi, a, bb; List<Spot> spots = new List<Spot>(); string key = ""; readonly List<KeyValuePair<RectangleF, Spot>> hits = new List<KeyValuePair<RectangleF, Spot>>();
        bool drag; int dragY; double dragLo; bool moved;
        public float Zoom { set { Font f0 = Font; Font = value == 1f ? Ui.Mono : new Font("Consolas", 9.5f * value); if (f0 != null && f0 != Ui.Mono) f0.Dispose(); key = ""; Invalidate(); } }
        public Ruler() { DoubleBuffered = true; Font = Ui.Mono; ResizeRedraw = true; Theme.Changed += Redo; Disposed += delegate { Theme.Changed -= Redo; }; }
        void Redo() { Invalidate(); }
        public void Set(double lo, double hi, List<Spot> s, double a, double b)
        {
            if (lo != this.lo || hi != this.hi) { this.lo = lo; this.hi = hi; vlo = lo; vhi = hi; }
            string k = a + "|" + b + "|" + s.Count + (s.Count > 0 ? s[0].Call + s[0].Khz : "") + "|" + vlo + "|" + vhi; if (k == key) return; key = k;
            this.a = a; this.bb = b; spots = s; Invalidate();
        }
        float Y(double khz) { return (float)((khz - vlo) / (vhi - vlo) * (Height - 20)) + 10; }
        double F(float y) { return vlo + (y - 10) / (Height - 20) * (vhi - vlo); }
        void View(double nlo, double span) { span = Math.Max((hi - lo) / 40, Math.Min(hi - lo, span)); nlo = Math.Max(lo, Math.Min(hi - span, nlo)); vlo = nlo; vhi = nlo + span; key = ""; Invalidate(); }
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if (hi <= lo) return; double f = F(e.Y), span = vhi - vlo, ns = span * (e.Delta > 0 ? 0.8 : 1.25), frac = (f - vlo) / span; View(f - frac * ns, ns);
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right) { Menu(e.Location); return; }
            drag = true; moved = false; dragY = e.Y; dragLo = vlo;
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (drag && Math.Abs(e.Y - dragY) > 3) moved = true;
            if (drag && moved) { double span = vhi - vlo; View(dragLo - (e.Y - dragY) / (double)(Height - 20) * span, span); return; }
            Cursor = HitAt(e.Location) != null ? Cursors.Hand : Cursors.Default;
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            bool was = drag && !moved; drag = false; if (dbl) { dbl = false; return; } if (!was || e.Button != MouseButtons.Left) return;
            Spot s = HitAt(e.Location); if (s == null) return;
            // clic simple : VFO en service, après le délai de double clic (un double clic règle le VFO B à la place)
            pending = s; if (clk == null) { clk = new System.Windows.Forms.Timer(); clk.Tick += delegate { clk.Stop(); Spot p = pending; pending = null; if (p == null) return; if (RigState.TuneFn != null) RigState.TuneFn((long)Math.Round(p.Khz * 1000), DxCluster.ModeCandidates(p)); DxCluster.RaiseSpotClicked(p); }; Disposed += delegate { clk.Dispose(); }; }
            clk.Stop(); clk.Interval = Math.Max(50, SystemInformation.DoubleClickTime); clk.Start();
        }
        Spot pending; System.Windows.Forms.Timer clk; bool dbl;
        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e); if (e.Button != MouseButtons.Left) return; dbl = true; if (clk != null) clk.Stop(); pending = null;
            Spot s = HitAt(e.Location); if (s != null && RigState.TuneBFn != null) RigState.TuneBFn((long)Math.Round(s.Khz * 1000), DxCluster.ModeCandidates(s));
        }
        Spot HitAt(Point p) { foreach (KeyValuePair<RectangleF, Spot> h in hits) if (h.Key.Contains(p)) return h.Value; return null; }
        // ---------- voix : un seul arrêt pour tous les spots ; + et − passent de l'un à l'autre dans l'ordre des fréquences, Entrée règle le poste dessus (comme un clic)
        Spot chosen; static bool Same(Spot p, Spot q) { return p == q || (p.Call == q.Call && Math.Abs(p.Khz - q.Khz) < 0.5); }
        public void NavMenu() { Menu(new Point(20, 40)); }
        public void NavParts(List<NavStop> l)
        {
            NavItem s = new NavItem("ruler", this, "spots du cluster", Said, Next); s.Always = s.Rep = true; s.Sort = "liste, " + VoiceNames.Lines(spots.Count); s.Go = Tune; s.Keep = delegate { Spot was = chosen; return delegate { chosen = was; Invalidate(); }; };
            s.Part = delegate { foreach (KeyValuePair<RectangleF, Spot> h in hits) if (chosen != null && Same(h.Value, chosen)) return Rectangle.Round(h.Key); return ClientRectangle; }; l.Add(s);
        }
        string Said()
        {
            if (chosen == null) return null; Country c = null; try { c = Countries.Find(chosen.Call); } catch { } string land = c != null ? VoiceNames.Place(c.Name, chosen.Call) : ""; return VoiceNames.Spell(chosen.Call) + ", " + VoiceText.Freq((long)Math.Round(chosen.Khz * 1000)) + (land.Length > 0 ? ", " + land : "");
        }
        string Next(int dir)
        {
            List<Spot> o = new List<Spot>(spots); if (o.Count == 0) { chosen = null; return "aucun spot"; } o.Sort((p, q) => p.Khz.CompareTo(q.Khz)); int i = chosen == null ? -1 : o.FindIndex(x => Same(x, chosen));
            if (i < 0) i = chosen == null ? (dir > 0 ? 0 : o.Count - 1) : Math.Max(0, Math.Min(o.Count - 1, o.FindAll(x => x.Khz < chosen.Khz).Count - (dir < 0 ? 1 : 0))); else i = Math.Max(0, Math.Min(o.Count - 1, i + dir));      // le spot choisi a disparu de la liste : son voisin
            chosen = o[i]; if (chosen.Khz < vlo || chosen.Khz > vhi) View(chosen.Khz - (vhi - vlo) / 2, vhi - vlo); return null;
        }
        string Tune()
        {
            if (chosen == null) return "aucune ligne choisie"; if (RigState.TuneFn == null || RigState.Hz <= 0) return "aucun poste connecté"; RigState.TuneFn((long)Math.Round(chosen.Khz * 1000), DxCluster.ModeCandidates(chosen)); DxCluster.RaiseSpotClicked(chosen); return "envoyé";
        }
        void Menu(Point p)
        {
            ContextMenuStrip m = new ContextMenuStrip();
            string[] t = { Tr.T("Afficher les contacts numériques (FT8, FT4, FT2, RTTY)"), Tr.T("Afficher les contacts CW (morse)"), Tr.T("Afficher les contacts phonie (LSB, USB, SSB, AM, FM)"), Tr.T("Afficher les contacts phonie FreeDV") };
            for (int i = 0; i < 4; i++) { int n = i; ToolStripMenuItem mi = new ToolStripMenuItem(t[i]) { Checked = DxCluster.Shows(n), CheckOnClick = true }; mi.Click += delegate { DxCluster.SetShows(n, mi.Checked); }; m.Items.Add(mi); }
            m.Items.Add(new ToolStripSeparator());
            ToolStripMenuItem sub = new ToolStripMenuItem(Tr.T("Spots envoyés par des stations de…"));
            string[] cn = { Tr.T("Europe (EU)"), Tr.T("Amérique du Nord (NA)"), Tr.T("Amérique du Sud (SA)"), Tr.T("Asie (AS)"), Tr.T("Afrique (AF)"), Tr.T("Océanie (OC)"), Tr.T("Antarctique (AN)") };
            // Pays choisis, sur une seule ligne, juste avant les continents ; un pays déjà couvert par un continent coché n'y figure plus.
            List<string> pn = DxCluster.SpCountryNames();
            if (pn.Count > 0) { sub.DropDownItems.Add(string.Join(" - ", pn.ToArray()), null, delegate { using (CountryPickForm f = new CountryPickForm()) f.ShowDialog(FindForm()); }); sub.DropDownItems.Add(new ToolStripSeparator()); }
            for (int i = 0; i < DxCluster.Conts.Length; i++) { string k = DxCluster.Conts[i]; ToolStripMenuItem ci = new ToolStripMenuItem(cn[i]) { Checked = DxCluster.SpotterCont(k), CheckOnClick = true }; ci.Click += delegate { DxCluster.SetSpotterCont(k, ci.Checked); }; sub.DropDownItems.Add(ci); }
            sub.DropDownItems.Add(new ToolStripSeparator()); sub.DropDownItems.Add(Tr.T("Europe seulement"), null, delegate { foreach (string k in DxCluster.Conts) DxCluster.SetSpotterCont(k, k == "EU"); }); sub.DropDownItems.Add(Tr.T("Tous les continents"), null, delegate { foreach (string k in DxCluster.Conts) DxCluster.SetSpotterCont(k, true); });
            sub.DropDownItems.Add(new ToolStripSeparator()); sub.DropDownItems.Add(Tr.T("Choisir des pays (USA…)…") + (DxCluster.SpCountries.Count > 0 ? "  [" + DxCluster.SpCountries.Count + "]" : ""), null, delegate { using (CountryPickForm f = new CountryPickForm()) f.ShowDialog(FindForm()); });
            m.Items.Add(sub); m.Items.Add(Tr.T("Zoom : tout voir"), null, delegate { View(lo, hi - lo); });
            m.Show(this, p);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; g.Clear(Theme.Get("lb.grid.back")); hits.Clear(); if (hi <= lo) return;
            using (Pen axis = new Pen(Theme.Mix(Theme.Get("lb.tool.text"), Theme.Get("lb.grid.back"), 0.5))) using (Brush txt = new SolidBrush(Theme.Get("lb.tool.text"))) using (Brush spot = new SolidBrush(Theme.Get("lb.spot")))
            {
                float zf = Font.Size / 9.5f; int x0 = (int)(52 * zf), lh = Math.Max(13, Font.Height - 2); g.DrawLine(axis, x0, 10, x0, Height - 10);
                double span = vhi - vlo, step = span > 1000 ? 100 : span > 300 ? 50 : span > 100 ? 10 : span > 40 ? 5 : span > 15 ? 1 : 0.5;
                for (double f = Math.Ceiling(vlo / step) * step; f <= vhi; f += step) { float y = Y(f); g.DrawLine(axis, x0 - 5, y, x0, y); g.DrawString(f.ToString(step < 1 ? "0.0" : "0", CultureInfo.InvariantCulture), Font, txt, 0, y - lh / 2f); }
                List<RectangleF> labels = new List<RectangleF>(); List<Spot> o = new List<Spot>(spots); o.Sort((p, q) => p.Khz.CompareTo(q.Khz)); float prev = -100;
                foreach (Spot s in o)
                {
                    if (s.Khz < vlo || s.Khz > vhi) continue; float y = Y(s.Khz), ty = Math.Max(y - lh / 2f, prev + lh); prev = ty;
                    g.DrawLine(axis, x0, y, x0 + 8, y); g.DrawLine(axis, x0 + 8, y, x0 + 14, ty + lh / 2f); g.DrawString(s.Call, Font, spot, x0 + 15, ty);
                    hits.Add(new KeyValuePair<RectangleF, Spot>(new RectangleF(x0 + 8, ty, Width - x0 - 8, lh), s)); labels.Add(new RectangleF(x0 + 15, ty, g.MeasureString(s.Call, Font).Width, lh));
                }
                Cursor1(g, a, Color.Red, "A", labels); Cursor1(g, bb, Color.DeepSkyBlue, "B", labels);   // les traits des VFO ne passent pas sur les indicatifs

            }
        }
        void Cursor1(Graphics g, double khz, Color c, string n, List<RectangleF> labels)
        {
            if (khz < vlo || khz > vhi) return; float y = Y(khz);
            using (Pen p = new Pen(c, 2)) using (Brush b = new SolidBrush(c)) using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Far })
            { System.Drawing.Drawing2D.GraphicsState gs = g.Save(); foreach (RectangleF r in labels) g.SetClip(r, System.Drawing.Drawing2D.CombineMode.Exclude); g.DrawLine(p, 36, y, Width, y); g.Restore(gs); g.FillPolygon(b, new[] { new PointF(30, y - 5), new PointF(30, y + 5), new PointF(42, y) }); g.DrawString(Tr.T("VFO ") + n + " " + khz.ToString("0.00", CultureInfo.InvariantCulture), Font, b, new RectangleF(40, y - 15, Width - 44, 14), sf); }
        }
    }

    // Trames brutes du cluster, partie basse du journal.
    // Bouton de même forme que les onglets du journal (F5PBG, +).
    class TabButton : Control, INavPress, INavMenu
    {
        public void NavPress() { if (Clicked != null) Clicked(); } public void NavMenu() { if (RightClicked != null) RightClicked(); }
        bool hot; public Action Clicked, RightClicked; public bool Active; MouseButtons lastBtn;
        public TabButton(string text, int w) { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); Text = text; Size = new Size(w, 28); Cursor = Cursors.Hand; Theme.Changed += Reshape; Disposed += delegate { Theme.Changed -= Reshape; }; }
        protected override void OnMouseEnter(EventArgs e) { hot = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { hot = false; Invalidate(); }
        protected override void OnTextChanged(EventArgs e) { Invalidate(); }
        // Forme du thème : coins arrondis (la forme de la fenêtre est un rectangle arrondi) ou angles droits
        void Reshape()
        {
            if (Width < 12 || Height < 12) return;
            if (Theme.Cur.Look != LookKind.Round) { Region = null; Invalidate(); return; }
            using (System.Drawing.Drawing2D.GraphicsPath p = new System.Drawing.Drawing2D.GraphicsPath())
            { int k = Math.Max(4, Theme.Cur.Radius * 2), w = Width, h = Height; p.AddArc(0, 0, k, k, 180, 90); p.AddArc(w - k, 0, k, k, 270, 90); p.AddArc(w - k, h - k, k, k, 0, 90); p.AddArc(0, h - k, k, k, 90, 90); p.CloseFigure(); Region = new Region(p); }
            Invalidate();
        }
        protected override void OnResize(EventArgs e) { base.OnResize(e); Reshape(); }
        protected override void OnMouseDown(MouseEventArgs e) { lastBtn = e.Button; base.OnMouseDown(e); }
        protected override void OnClick(EventArgs e) { Action a = lastBtn == MouseButtons.Right ? RightClicked : Clicked; if (a != null) a(); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; Color bg = Theme.Get("lb.btn.back"); g.Clear(hot ? Theme.Lift(bg, 0.25f) : bg); Rectangle r = new Rectangle(0, 0, Width + 1, Height + 1);
            using (Font f = new Font(Tr.T("Segoe UI"), 9.5f, FontStyle.Bold))
            { Color tc = Looks.DrawButton(g, r, null, Theme.Get("lb.btn.text"), hot, false, true, bg); TextRenderer.DrawText(g, Text, f, r, tc, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis); }
            if (Active) using (Pen pr = new Pen(Color.FromArgb(225, 30, 30), 3)) g.DrawRectangle(pr, 1, 1, Width - 3, Height - 3);   // cluster affiché : liseré rouge, fond inchangé
        }
    }
    // Activité des bandes (160 m à 70 cm) en équaliseur : une colonne de 10 petits rectangles par bande, qui monte avec le nombre de spots du cluster
    // reçus dans la durée d'affichage des spots. Fait partie de la zone des trames : pas de trames affichées = pas de bargraphes.
    class BandMeter : Control, INavParts
    {
        // voix : + et − passent d'une bande à l'autre, en commençant par la plus active
        int band = -1; int[] counts = new int[13];
        public void NavParts(List<NavStop> l)
        {
            NavItem s = new NavItem("bands", this, "activité des bandes", delegate { if (band < 0) { band = 0; for (int i = 1; i < 13; i++) if (counts[i] > counts[band]) band = i; } int n = counts[band]; return VoiceNames.Say(WsjtListener.BandNames[band], "") + ", " + (n == 0 ? "aucun spot" : n == 1 ? "1 spot" : n + " spots"); }, delegate(int d) { band = Math.Max(0, Math.Min(12, band + d)); return null; });
            s.Always = s.Rep = true; s.Part = delegate { int w = Math.Max(9, (Width - 8) / 13); return new Rectangle(4 + Math.Max(0, band) * w, 2, w, Height - 4); }; l.Add(s);
        }
        const int Seg = 10, ColW = 33; readonly float[] shown = new float[13]; readonly int[] target = new int[13]; Control like; readonly System.Windows.Forms.Timer tm;
        public BandMeter(Control like)
        {
            this.like = like; Dock = DockStyle.Right; Width = Math.Max(120, App.Cfg.GetInt("cl.mw", ColW * 13 + 8)); DoubleBuffered = true; ResizeRedraw = true; Cursor = Cursors.Default;
            tm = new System.Windows.Forms.Timer { Interval = 90 }; tm.Tick += delegate { Step(); }; tm.Start(); Disposed += delegate { tm.Dispose(); };
            Theme.Changed += Redo; Disposed += delegate { Theme.Changed -= Redo; };
        }
        void Redo() { Invalidate(); }
        static int Level(int n) { return n <= 0 ? 0 : Math.Min(Seg, 1 + (int)(Math.Log(n, 2) * 1.6)); }
        void Step()
        {
            if (!Visible || !DxCluster.ShowFrames) return;
            int[] cnt = new int[13]; DateTime lim = DateTime.Now.AddMinutes(-Math.Max(5, App.Cfg.GetInt("cl.spotmin", 15)));
            lock (DxCluster.Spots) foreach (Spot sp in DxCluster.Spots) { if (sp.Got < lim || !DxCluster.ContOk(sp)) continue; int i = Array.IndexOf(WsjtListener.BandNames, sp.Band); if (i >= 0) cnt[i]++; }
            bool ch = false; counts = cnt;
            for (int i = 0; i < 13; i++)
            {
                target[i] = Level(cnt[i]); float v = shown[i];
                if (v < target[i]) v = Math.Min(target[i], v + 1.5f); else if (v > target[i]) v = Math.Max(target[i], v - 0.25f);   // monte vite, retombe doucement
                if (v != shown[i]) { shown[i] = v; ch = true; }
            }
            if (ch) Invalidate();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; Color bg = like.BackColor, fg = like.ForeColor; g.Clear(bg);
            string cur = RigState.Hz > 0 ? WsjtListener.BandOf(RigState.Hz) : "";
            using (Font f = new Font("Segoe UI", 7.5f)) using (Font fb = new Font("Segoe UI", 7.5f, FontStyle.Bold))
            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
            {
                int lab = 14, top = 6, h = Height - lab - top - 4; if (h < Seg * 3) return; int sh = h / Seg, gap = Math.Max(1, sh / 5);
                for (int i = 0; i < 13; i++)
                {
                    int cwid = Math.Max(9, (Width - 8) / 13), x = 4 + i * cwid, w = cwid - 6; int on = (int)Math.Ceiling(shown[i] - 0.01f);
                    for (int k = 0; k < Seg; k++)
                    {
                        Color c = k < 6 ? Color.FromArgb(40, 205, 70) : k < 8 ? Color.FromArgb(235, 205, 30) : Color.FromArgb(230, 55, 45);
                        if (k >= on) c = Theme.Mix(c, bg, 0.86);
                        using (Brush b = new SolidBrush(c)) g.FillRectangle(b, x, top + h - (k + 1) * sh + gap, w, sh - gap);
                    }
                    bool me = WsjtListener.BandNames[i] == cur;
                    using (Brush t = new SolidBrush(me ? Color.Red : fg)) g.DrawString(WsjtListener.BandNames[i], me ? fb : f, t, new RectangleF(x - 4, top + h + 2, w + 8, lab), sf);
                }
            }
        }
    }
    // Fenêtre des trames du cluster (partie basse du journal) ; les boutons Cluster et Alerte sont en haut à droite, par-dessus le texte.
    public class ClusterFrames : Panel
    {
        readonly TextBox tb; readonly TabButton bCl, bCl2, bAl, bSp; readonly ZoomPair zp; readonly BandMeter meter;
        public ClusterFrames()
        {
            Dock = DockStyle.Bottom; Height = 120;
            tb = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Font = Ui.Mono, WordWrap = false };
            bAl = new TabButton("Alerte", 80) { Anchor = AnchorStyles.Top | AnchorStyles.Right }; bAl.Clicked = delegate { Ui.ShowFree(new AlertForm(), FindForm()); };
            bSp = new TabButton("SPOT", 64) { Anchor = AnchorStyles.Top | AnchorStyles.Right }; bSp.Clicked = delegate { Ui.ShowFree(new SpotForm("", 0, ""), FindForm()); };
            bCl = new TabButton(Tr.T("Aucun cluster"), 96) { Anchor = AnchorStyles.Top | AnchorStyles.Right }; bCl.Clicked = delegate { SetView(0); }; bCl.RightClicked = delegate { ClusterMenu(0); };
            bCl2 = new TabButton("2", 96) { Anchor = AnchorStyles.Top | AnchorStyles.Right, Visible = false }; bCl2.Clicked = delegate { SetView(1); }; bCl2.RightClicked = delegate { ClusterMenu(1); };
            zp = new ZoomPair { Width = 56, Zone = "bot", Named = "taille du texte des trames" }; zp.Step += delegate(int d) { LogZoom.Step("bot", d); ApplyZoom(); }; tb.AccessibleName = "trames du cluster"; bSp.AccessibleName = "envoyer un spot"; bAl.AccessibleName = "alertes du cluster";
            meter = new BandMeter(tb); Splitter sp = new Splitter { Dock = DockStyle.Right, Width = 4, MinSize = 120, MinExtra = 150, BackColor = Color.FromArgb(120, 126, 134), Cursor = Cursors.VSplit }; sp.SplitterMoved += delegate { App.Cfg.Set("cl.mw", meter.Width.ToString()); App.Cfg.Save(); meter.Invalidate(); };
            Controls.Add(tb); Controls.Add(sp); Controls.Add(meter); tb.BringToFront(); Controls.Add(bAl); Controls.Add(bSp); Controls.Add(bCl); Controls.Add(bCl2); Controls.Add(zp); bAl.BringToFront(); bSp.BringToFront(); bCl.BringToFront(); bCl2.BringToFront(); zp.BringToFront(); ApplyZoom();
            Layout += delegate { zp.Location = new Point(Width - meter.Width - zp.Width - 22, 0); bAl.Location = new Point(zp.Left - bAl.Width - 4, 2); bSp.Location = new Point(bAl.Left - bSp.Width - 4, 2); bCl.Location = new Point(bSp.Left - bCl.Width - 4, 2); bCl2.Location = new Point(bCl.Visible ? bCl.Left - bCl2.Width - 4 : bCl.Left, 2); };
            DxCluster.Changed += Fill; Disposed += delegate { DxCluster.Changed -= Fill; }; Fill();
        }
        public void ApplyZoom() { Font f0 = tb.Font; tb.Font = new Font("Consolas", 9.5f * LogZoom.Factor("bot")); if (f0 != null && f0 != Ui.Mono) f0.Dispose(); }
        // Boutons des clusters : un clic affiche le défilement de ce cluster ; clic droit = menu (se connecter / changer / déconnecter).
        void SetView(int slot) { DxCluster.View = slot; Fill(); }
        void ClusterMenu(int slot)
        {
            ContextMenuStrip m = new ContextMenuStrip(); DxCluster.ClSlot sl = DxCluster.Slots[slot];
            m.Items.Add(new ToolStripMenuItem(sl.Run && sl.Current != null ? Tr.T("Cluster consulté : ") + sl.Current.Name + " (" + sl.Current.Host + ":" + sl.Current.Port + ")" : Tr.T("Aucun cluster consulté")) { Enabled = false, AccessibleName = sl.Run && sl.Current != null ? Tr.T("Cluster consulté : ") + sl.Current.Name : null }); m.Items.Add(new ToolStripSeparator());
            foreach (ClusterDef d in DxCluster.Load())
            {
                ClusterDef c = d; ToolStripMenuItem mi = new ToolStripMenuItem(d.Name + "  (" + d.Host + ":" + d.Port + ")") { AccessibleName = d.Name, Checked = sl.Run && sl.Current != null && sl.Current.Name == d.Name, Enabled = !(DxCluster.Slots[1 - slot].Run && DxCluster.Slots[1 - slot].Current != null && DxCluster.Slots[1 - slot].Current.Name == d.Name) };
                int sn = slot; mi.Click += delegate { DxCluster.Connect(sn, c); }; m.Items.Add(mi);
            }
            m.Items.Add(new ToolStripSeparator());
            if (sl.Run) m.Items.Add(Tr.T("Déconnecter"), null, delegate { DxCluster.UserDisconnect(slot); });
            m.Items.Add(Tr.T("Configuration..."), null, delegate { Ui.ShowFree(new ClusterForm(), FindForm()); });
            m.Show(slot == 0 ? bCl : bCl2, new Point(0, bCl.Height));
        }
        void Fill()
        {
            DxCluster.ClSlot s0 = DxCluster.Slots[0], s1 = DxCluster.Slots[1];
            // Un bouton par cluster connecté ; aucun bouton quand aucun cluster n'est connecté
            bool v0 = s0.Run, v1 = s1.Run; if (DxCluster.View == 1 && !v1) DxCluster.View = 0; if (DxCluster.View == 0 && !v0 && v1) DxCluster.View = 1;
            string n0 = s0.Current != null ? s0.Current.Name : Tr.T("Aucun cluster"); if (bCl.Text != n0) bCl.Text = n0;
            string n1 = s1.Current != null ? s1.Current.Name : ""; if (n1.Length > 0 && bCl2.Text != n1) bCl2.Text = n1; bCl.AccessibleName = (s0.Current != null ? "cluster, " + n0 : "aucun cluster") + (bCl.Active ? ", affiché" : ""); bCl2.AccessibleName = "cluster, " + n1 + (bCl2.Active ? ", affiché" : "");
            if (bCl.Visible != v0 || bCl2.Visible != v1) { bCl.Visible = v0; bCl2.Visible = v1; PerformLayout(); }
            bCl.Active = v0 && v1 && DxCluster.View == 0; bCl2.Active = v0 && v1 && DxCluster.View == 1; bCl.Invalidate(); bCl2.Invalidate();
            string[] a; lock (DxCluster.Frames) a = DxCluster.Frames.ToArray(); int from = Math.Max(0, a.Length - 100); tb.Text = string.Join("\r\n", a, from, a.Length - from); tb.SelectionStart = tb.TextLength; tb.ScrollToCaret();
        }
    }

    // Envoi d'un spot au cluster : indicatif (corrigeable), fréquence en kHz, commentaire
    public class SpotForm : Form
    {
        readonly TextBox tc, tf, tm;
        public SpotForm(string call, double khz, string comment)
        {
            Text = Tr.T("Envoyer sur le cluster"); ClientSize = new Size(380, 190); StartPosition = FormStartPosition.CenterParent; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; Font = Ui.Normal; Icon = Ui.AppIcon;
            Ui.Lbl(this, Tr.T("Indicatif :"), 12, 14); tc = Ui.Txt(this, 140, 12, 150); tc.Text = call ?? ""; tc.CharacterCasing = CharacterCasing.Upper;
            Ui.Lbl(this, Tr.T("Fréquence (kHz) :"), 12, 48); tf = Ui.Txt(this, 140, 46, 150); tf.Text = khz > 0 ? khz.ToString("0.0", CultureInfo.InvariantCulture) : "";
            Ui.Lbl(this, Tr.T("Commentaire :"), 12, 82); tm = Ui.Txt(this, 140, 80, 228); tm.MaxLength = 80; tm.Text = comment ?? "";
            Label st = Ui.Lbl(this, DxCluster.Connected ? Tr.T("Cluster : ") + (DxCluster.Current != null ? DxCluster.Current.Name : "") : Tr.T("Aucun cluster connecté."), 12, 114, 356);
            Button ok = Ui.Btn(this, Tr.T("Envoyer"), 190, 148, 84, 28, (x, e) => Go()); Ui.Btn(this, Tr.T("Annuler"), 284, 148, 84, 28, (x, e) => Close()); AcceptButton = ok;
        }
        void Go()
        {
            double k; if (!double.TryParse(tf.Text.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out k)) k = 0;
            string r = DxCluster.SendSpot(tc.Text, k, tm.Text); if (r != null) { MessageBox.Show(this, r, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            Close();
        }
        // Ouvre la fenêtre pour un contact du journal (fréquence du contact, en kHz)
        public static void ForQso(IWin32Window owner, Qso q)
        {
            long hz; double khz = 0; if (q != null && long.TryParse(q.S("COL_FREQ"), out hz) && hz > 0) khz = hz / 1000.0;
            Ui.ShowFree(new SpotForm(q != null ? q.S("COL_CALL") : "", khz, ""), owner);
        }
    }

    // Alertes du cluster : plusieurs lignes de texte (indicatif, mot, série de lettres espaces compris) reliées par « ou » / « et ».
    public class AlertForm : Form
    {
        const int N = 8; readonly TextBox[] tb = new TextBox[N]; readonly ComboBox[] op = new ComboBox[N]; CheckBox on;
        public AlertForm()
        {
            Text = Tr.T("Alertes du DX Cluster"); ClientSize = new Size(560, 370); StartPosition = FormStartPosition.CenterParent; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; Font = Ui.Normal; Icon = Ui.AppIcon;
            on = Ui.Chk(this, Tr.T("Alertes actives : un bip retentit quand un spot en direct correspond"), 12, 12, 530); on.Checked = DxCluster.AlertsOn;
            Label l = Ui.Lbl(this, Tr.T("Chaque ligne cherche son texte dans l'indicatif, le commentaire et la fréquence du spot (majuscules ou minuscules, espaces compris). Les lignes sont combinées de haut en bas."), 12, 40, 536); l.Height = 38; l.ForeColor = SystemColors.GrayText;
            List<DxCluster.AlertLine> a = DxCluster.LoadAlerts(); int y = 90;
            for (int i = 0; i < N; i++)
            {
                op[i] = Ui.Combo(this, 12, y - 2, 60, new[] { Tr.T("ou"), Tr.T("et") }); op[i].DropDownStyle = ComboBoxStyle.DropDownList; op[i].SelectedIndex = i < a.Count && a[i].Op == "et" ? 1 : 0; op[i].AccessibleName = "entre " + i + " et " + (i + 1); if (i == 0) { op[i].Visible = false; Ui.Lbl(this, Tr.T("Alerte :"), 12, y); }
                tb[i] = Ui.Txt(this, 80, y - 2, 460); tb[i].Text = i < a.Count ? a[i].Text : ""; tb[i].AccessibleName = "texte cherché " + (i + 1); y += 30;
            }
            Ui.Btn(this, Tr.T("Tester le bip"), 12, 330, 110, 28, (s, e) => DxCluster.Beep());
            Button ok = Ui.Btn(this, "OK", 370, 330, 80, 28, (s, e) => Save()); Ui.Btn(this, Tr.T("Annuler"), 458, 330, 80, 28, (s, e) => Close()); AcceptButton = ok;
        }
        void Save()
        {
            List<DxCluster.AlertLine> l = new List<DxCluster.AlertLine>(); for (int i = 0; i < N; i++) l.Add(new DxCluster.AlertLine { Op = op[i].SelectedIndex == 1 ? "et" : "ou", Text = tb[i].Text });
            DxCluster.SaveAlerts(l); DxCluster.AlertsOn = on.Checked; Close();
        }
    }

    // Configuration > Station
    public class StationForm : Form
    {
        TextBox call, name, grid;
        public StationForm()
        {
            Text = Tr.T("Configuration : Station"); ClientSize = new Size(740, 230); StartPosition = FormStartPosition.CenterParent; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; Font = Ui.Normal; Icon = Ui.AppIcon;
            int y = 16;
            Ui.Lbl(this, Tr.T("Indicatif station :"), 12, y); call = Ui.Txt(this, 170, y - 2, 140); call.Text = App.Cfg.Get("me.call", ""); Label ex = Ui.Lbl(this, Tr.T("Radioamateur ou non, exemple : F5PBG  14VL73"), 320, y, 400); ex.AutoSize = false; ex.Width = 400; y += 38;
            Ui.Lbl(this, Tr.T("Prénom :"), 12, y); name = Ui.Txt(this, 170, y - 2, 200); name.Text = App.Cfg.Get("me.name", ""); y += 38;
            Ui.Lbl(this, Tr.T("QTH Locator (Grid) :"), 12, y); grid = Ui.Txt(this, 170, y - 2, 100); grid.Text = App.Cfg.Get("me.grid", ""); Ui.Lbl(this, "ex. IN78TI", 280, y); y += 30;
            Label l = Ui.Lbl(this, Tr.T("Ce locator sert à calculer la distance de chaque contact (colonne Distance) dès sa réception."), 12, y, 716); l.Height = 36; l.ForeColor = SystemColors.GrayText;
            Button ok = Ui.Btn(this, "OK", 550, 190, 80, 28, (s, e) => Save()); Ui.Btn(this, Tr.T("Annuler"), 638, 190, 80, 28, (s, e) => Close()); AcceptButton = ok;
        }
        void Save()
        {
            string g = grid.Text.Trim().ToUpperInvariant();
            if (g.Length > 0 && !Geo.Valid(g)) { MessageBox.Show(this, Tr.T("Locator invalide (ex. IN78TI).")); return; }
            App.Cfg.Set("me.call", call.Text.Trim().ToUpperInvariant()); App.Cfg.Set("me.name", name.Text.Trim()); App.Cfg.Set("me.grid", g); HamRadioLink.Cfg.Save(); Close();
        }
    }

    // Configuration > DX Cluster : quatre listes (cluster actif, second cluster simultané, deux clusters de secours) qui piochent dans la même liste d'enregistrés.
    public class ClusterForm : Form
    {
        // Voyant devant chaque liste : neutre (déconnecté), vert (connecté), rouge (connexion refusée : la raison s'affiche au survol)
        class Dot : Control
        {
            public int St;
            public Dot() { Size = new Size(18, 18); DoubleBuffered = true; }
            protected override void OnPaint(PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias; Rectangle r = new Rectangle(1, 1, Width - 3, Height - 3);
                Color c = St == 1 ? Color.FromArgb(40, 190, 70) : St == 2 ? Color.FromArgb(225, 50, 40) : Color.FromArgb(200, 200, 200);
                using (Brush b = new SolidBrush(c)) e.Graphics.FillEllipse(b, r); using (Pen pn = new Pen(Color.FromArgb(110, 110, 110))) e.Graphics.DrawEllipse(pn, r);
            }
        }
        List<ClusterDef> defs; readonly ComboBox[] cb = new ComboBox[4]; readonly Dot[] dot = new Dot[4]; readonly int[] prev = new int[4]; readonly ToolTip tip = new ToolTip { ShowAlways = true, AutoPopDelay = 20000, InitialDelay = 200 };
        int lastRow; bool loading;
        Label status, lCty; CheckBox cAuto, cReco, cSearch, cStrip, cFrames, cVa, cVb; ComboBox cSec; Button bConn, bDisc;
        static readonly string[] Cap = { "Cluster actif :", "Second cluster (simultané) :", "Cluster de secours 1 :", "Cluster de secours 2 :" };
        static readonly string[] Key = { "cl.sel", "cl.sel2", "cl.rescue1", "cl.rescue2" };
        public ClusterForm()
        {
            Text = Tr.T("Configuration : DX Cluster"); ClientSize = new Size(640, 566); StartPosition = FormStartPosition.CenterParent; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; Font = Ui.Normal; Icon = Ui.AppIcon;
            defs = DxCluster.Load();
            for (int r = 0; r < 4; r++)
            {
                int rr = r, y = 14 + r * 36; dot[r] = new Dot { Left = 12, Top = y + 3 }; Controls.Add(dot[r]);
                Label l = Ui.Lbl(this, Tr.T(Cap[r]), 36, y + 3); l.AutoSize = false; l.Width = 192; l.Height = 20;
                cb[r] = new ComboBox { Left = 232, Top = y, Width = 262, DropDownStyle = ComboBoxStyle.DropDownList }; Controls.Add(cb[r]); NavList.Of(cb[r]).Row = i => i > 0 || rr == 0 ? VoiceNames.Say(cb[rr].Items[i] as string, "", true) : null;      // voix : le nom d'un cluster
                cb[r].Enter += delegate { lastRow = rr; }; cb[r].SelectedIndexChanged += delegate
                {
                    if (loading) return; lastRow = rr; string n = Name(rr);
                    for (int q = 0; q < 4 && n.Length > 0; q++) if (q != rr && Name(q) == n)
                    {   // un même cluster ne peut pas être choisi dans deux listes : on revient au choix précédent
                        loading = true; cb[rr].SelectedIndex = prev[rr]; loading = false; MessageBox.Show(this, n + Tr.T(" est déjà choisi dans la liste « ") + Tr.T(Cap[q]).TrimEnd(' ', ':') + Tr.T(" ». Un cluster ne peut être connecté qu'une fois.")); return;
                    }
                    prev[rr] = cb[rr].SelectedIndex; SaveRows(); Stat();
                };
            }
            FillCombos(null, null);
            Label hint = Ui.Lbl(this, Tr.T("Modifier / Supprimer s'appliquent au cluster de la dernière liste utilisée ; Ajouter et Supprimer agissent sur la liste commune."), 12, 152); hint.AutoSize = false; hint.Width = 484; hint.Height = 36;
            Ui.Btn(this, Tr.T("Rechercher de nouveaux clusters..."), 12, 194, 290, 28, (s, e) => OpenSearch());
            bConn = Ui.Btn(this, Tr.T("Connecter"), 506, 12, 122, 28, (s, e) => ConnectAsk());
            bDisc = Ui.Btn(this, Tr.T("Déconnecter"), 506, 46, 122, 28, (s, e) => DisconnectAsk());
            Ui.Btn(this, Tr.T("Ajouter..."), 506, 80, 122, 28, (s, e) => Edit(null));
            Ui.Btn(this, Tr.T("Modifier..."), 506, 114, 122, 28, (s, e) => { ClusterDef d = Picked(); if (d != null) Edit(d); });
            Ui.Btn(this, Tr.T("Supprimer"), 506, 148, 122, 28, (s, e) => Remove());
            Ui.Btn(this, Tr.T("Tester..."), 506, 182, 122, 28, (s, e) => { using (ClusterTestForm f = new ClusterTestForm(defs, delegate { DxCluster.Save(defs); FillCombos(null, null); Stat(); })) f.ShowDialog(this); });
            cAuto = Ui.Chk(this, Tr.T("Connexion automatique au démarrage du journal"), 12, 232, 500); cAuto.Checked = DxCluster.AutoConnect;
            cReco = Ui.Chk(this, Tr.T("Reconnexion automatique toutes les"), 12, 260, 300); cReco.Checked = DxCluster.AutoReconnect;
            cSec = new ComboBox { Left = 316, Top = 258, Width = 70, DropDownStyle = ComboBoxStyle.DropDownList }; Controls.Add(cSec); for (int v = 15; v <= 90; v += 15) cSec.Items.Add(v + " s"); cSec.SelectedIndex = DxCluster.ReconSec / 15 - 1; cSec.AccessibleName = "délai avant de se reconnecter";
            cReco.CheckedChanged += delegate { cSec.Enabled = cReco.Checked; }; cSec.Enabled = cReco.Checked;
            cStrip = Ui.Chk(this, Tr.T("Afficher la réglette à droite (indicatifs de la bande ; Auto = bande du poste, ou bande choisie)"), 12, 288, 620); cStrip.Checked = DxCluster.ShowStrip;
            cFrames = Ui.Chk(this, Tr.T("Afficher les trames du cluster dans la partie basse du journal"), 12, 316, 620); cFrames.Checked = DxCluster.ShowFrames;
            cVa = Ui.Chk(this, Tr.T("Afficher le curseur du VFO A"), 12, 344, 300); cVa.Checked = DxCluster.ShowVfoA;
            cVb = Ui.Chk(this, Tr.T("Afficher le curseur du VFO B"), 320, 344, 300); cVb.Checked = DxCluster.ShowVfoB;
            cSearch = Ui.Chk(this, Tr.T("Recherche automatique : si le cluster et ses secours sont injoignables, essayer les autres clusters de la liste"), 12, 372, 620); cSearch.Checked = DxCluster.AutoSearch;
            // Filtre des spots : continents (cases) et pays (fenêtre) des stations qui postent les spots
            Ui.Lbl(this, Tr.T("Afficher les spots envoyés par des stations de (l'expéditeur du spot, pas la station spottée) :"), 12, 404).Width = 480;
            lCty = Ui.Lbl(this, "", 12, 430); lCty.AutoSize = false; lCty.Width = 616; lCty.Height = 20; CtyLine();
            Ui.Btn(this, Tr.T("Pays..."), 506, 398, 122, 28, (s, e) => { using (CountryPickForm f = new CountryPickForm()) f.ShowDialog(this); CtyLine(); });
            string[] cn = { Tr.T("Europe"), Tr.T("Am. Nord"), Tr.T("Am. Sud"), Tr.T("Asie"), Tr.T("Afrique"), Tr.T("Océanie"), Tr.T("Antarct.") }, whole = { "Europe", "Amérique du Nord", "Amérique du Sud", "Asie", "Afrique", "Océanie", "Antarctique" };
            for (int i = 0; i < DxCluster.Conts.Length; i++) { string k = DxCluster.Conts[i]; CheckBox cc = Ui.Chk(this, cn[i], 12 + i * 88, 454, 88); cc.AccessibleName = "spots envoyés depuis : " + whole[i]; cc.Checked = DxCluster.SpotterCont(k); cc.CheckedChanged += delegate { DxCluster.SetSpotterCont(k, cc.Checked); CtyLine(); }; }
            status = Ui.Lbl(this, "", 12, 488, 616); status.Height = 34;
            Ui.Btn(this, "OK", 460, 528, 80, 28, (s, e) => { Apply(); Close(); }); Ui.Btn(this, Tr.T("Annuler"), 548, 528, 80, 28, (s, e) => Close());
            DxCluster.Changed += Stat; Disposed += delegate { DxCluster.Changed -= Stat; tip.Dispose(); }; Stat();
        }
        // Fenêtre « lequel ? » : 0 = cluster actif, 1 = second cluster, 2 = les deux, -1 = annulé
        int Ask(string title, string name0, string name1)
        {
            int pick = -1;
            using (Form f = new Form { Text = title, ClientSize = new Size(420, 190), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, Font = Ui.Normal, ShowInTaskbar = false })
            {
                Label l = Ui.Lbl(f, Tr.T("Deux clusters sont concernés. Lequel ?"), 12, 12); l.AutoSize = false; l.Width = 396; l.Height = 22;
                Ui.Btn(f, name0 + " (" + Tr.T("cluster actif") + ")", 12, 44, 396, 28, (s, e) => { pick = 0; f.Close(); });
                Ui.Btn(f, name1 + " (" + Tr.T("second cluster") + ")", 12, 78, 396, 28, (s, e) => { pick = 1; f.Close(); });
                Ui.Btn(f, Tr.T("Les deux"), 12, 112, 396, 28, (s, e) => { pick = 2; f.Close(); });
                Ui.Btn(f, Tr.T("Annuler"), 12, 150, 396, 28, (s, e) => f.Close());
                f.ShowDialog(this);
            }
            return pick;
        }
        // Un seul cluster connecté : il est déconnecté ; deux connectés : on demande lequel (ou les deux).
        void DisconnectAsk()
        {
            DxCluster.ClSlot a = DxCluster.Slots[0], b = DxCluster.Slots[1];
            if (!(a.Run && b.Run)) { DxCluster.UserDisconnect(); return; }
            int pick = Ask(Tr.T("Déconnecter"), a.Current != null ? a.Current.Name : "1", b.Current != null ? b.Current.Name : "2");
            if (pick == 2) DxCluster.UserDisconnect(); else if (pick >= 0) DxCluster.UserDisconnect(pick);
            Stat();
        }
        // Un seul cluster choisi : il est connecté ; cluster actif et second choisis : on demande lequel (ou les deux).
        void ConnectAsk()
        {
            Apply(); string n0 = Name(0), n1 = Name(1); ClusterDef d0 = defs.Find(x => x.Name == n0), d1 = n1.Length > 0 ? defs.Find(x => x.Name == n1) : null;
            if (d0 == null) { MessageBox.Show(this, Tr.T("Choisissez d'abord un cluster actif.")); return; }
            if (d1 == null) { DxCluster.Connect(0, d0); return; }
            int pick = Ask(Tr.T("Connecter"), n0, n1);
            if (pick == 0) DxCluster.Connect(0, d0); else if (pick == 1) DxCluster.Connect(1, d1); else if (pick == 2) DxCluster.ConnectConfigured();
            Stat();
        }
        string Name(int r) { return cb[r].SelectedItem == null || (r > 0 && cb[r].SelectedIndex == 0) ? "" : (string)cb[r].SelectedItem; }
        ClusterDef Picked() { string n = Name(lastRow); ClusterDef d = defs.Find(x => x.Name == n); if (d == null) MessageBox.Show(this, Tr.T("Choisissez d'abord un cluster dans l'une des listes.")); return d; }
        // Remplit les quatre listes avec la même liste de clusters, en gardant les choix (un cluster renommé est suivi)
        void FillCombos(string oldName, string newName)
        {
            loading = true; string[] cur = new string[4]; for (int r = 0; r < 4; r++) { cur[r] = cb[r].Items.Count > 0 ? Name(r) : App.Cfg.Get(Key[r], ""); if (oldName != null && cur[r] == oldName) cur[r] = newName; }
            for (int r = 0; r < 4; r++)
            {
                cb[r].Items.Clear(); if (r > 0) cb[r].Items.Add(Tr.T("(aucun)")); foreach (ClusterDef c in defs) cb[r].Items.Add(c.Name);
                int ix = cb[r].Items.IndexOf(cur[r]); cb[r].SelectedIndex = ix >= 0 ? ix : 0; prev[r] = cb[r].SelectedIndex;
            }
            loading = false; SaveRows();
        }
        void SaveRows() { for (int r = 0; r < 4; r++) App.Cfg.Set(Key[r], Name(r)); HamRadioLink.Cfg.Save(); }
        // Ligne des pays choisis (hors continents cochés), juste avant les cases des continents
        void CtyLine() { List<string> n = DxCluster.SpCountryNames(); lCty.Text = n.Count == 0 ? "" : string.Join(" - ", n.ToArray()); }
        void Stat()
        {
            for (int r = 0; r < 4; r++)
            {
                string n = Name(r), msg; int st = n.Length == 0 ? 0 : DxCluster.StateOf(n, out msg); msg = ""; if (n.Length > 0) DxCluster.StateOf(n, out msg);
                dot[r].St = st; dot[r].Invalidate();
                tip.SetToolTip(dot[r], n.Length == 0 ? Tr.T("Aucun cluster choisi") : st == 1 ? n + " : " + Tr.T("connecté") : st == 2 ? n + " : " + Tr.T("connexion refusée ou perdue : ") + msg : n + " : " + Tr.T("déconnecté"));
            }
            status.Text = Tr.T("État : ") + DxCluster.Status; bDisc.Enabled = DxCluster.Connected;
        }
        void Remove()
        {
            ClusterDef d = Picked(); if (d == null) return;
            if (DxCluster.IsBuiltin(d.Name)) { MessageBox.Show(this, Tr.T("Ce cluster est fourni d'office : il ne peut pas être supprimé.")); return; }
            defs.Remove(d); DxCluster.Save(defs); FillCombos(null, null); Stat();
        }
        void Apply()
        {
            DxCluster.AutoConnect = cAuto.Checked; DxCluster.AutoReconnect = cReco.Checked; DxCluster.ReconSec = (cSec.SelectedIndex + 1) * 15; DxCluster.AutoSearch = cSearch.Checked; DxCluster.ShowStrip = cStrip.Checked; DxCluster.ShowFrames = cFrames.Checked; DxCluster.ShowVfoA = cVa.Checked; DxCluster.ShowVfoB = cVb.Checked;
            SaveRows(); Hub.ClusterChanged();
        }
        void OpenSearch()
        {
            using (ClusterSearchForm f = new ClusterSearchForm(found => { foreach (ClusterDef c in found) if (!defs.Exists(x => x.Name == c.Name)) defs.Add(c); DxCluster.Save(defs); FillCombos(null, null); Stat(); })) f.ShowDialog(this);
        }
        void Edit(ClusterDef d)
        {
            bool isNew = d == null; if (isNew) d = new ClusterDef(); string oldName = d.Name;
            using (Form f = new Form { Text = isNew ? Tr.T("Ajout de DX Cluster") : Tr.T("Modifier le DX Cluster"), ClientSize = new Size(440, 250), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, Font = Ui.Normal })
            {
                Ui.Lbl(f, Tr.T("Nom affiché :"), 12, 16); TextBox n = Ui.Txt(f, 150, 14, 270); n.Text = d.Name;
                Ui.Lbl(f, Tr.T("Hôte :"), 12, 52); TextBox h = Ui.Txt(f, 150, 50, 270); h.Text = d.Host;
                Ui.Lbl(f, Tr.T("Port :"), 12, 88); TextBox p = Ui.Txt(f, 150, 86, 80); p.Text = d.Port.ToString();
                if (!isNew && DxCluster.IsBuiltin(d.Name)) { n.ReadOnly = true; h.ReadOnly = true; p.ReadOnly = true; }
                Ui.Lbl(f, Tr.T("Login (facultatif) :"), 12, 124); TextBox lg = Ui.Txt(f, 150, 122, 160); lg.Text = d.Login;
                Ui.Lbl(f, Tr.T("Mot de passe (facultatif) :"), 12, 160); TextBox pw = Ui.Txt(f, 190, 158, 160); pw.Text = d.Pass; pw.UseSystemPasswordChar = true;
                Button ok = Ui.Btn(f, "OK", 250, 205, 80, 28, (s, e) => { int pt; if (n.Text.Trim().Length == 0 || h.Text.Trim().Length == 0 || !int.TryParse(p.Text.Trim(), out pt) || pt < 1 || pt > 65535) { MessageBox.Show(f, Tr.T("Nom, hôte et port (1-65535) obligatoires.")); return; } f.DialogResult = DialogResult.OK; });
                Ui.Btn(f, Tr.T("Annuler"), 338, 205, 80, 28, (s, e) => f.DialogResult = DialogResult.Cancel); f.AcceptButton = ok;
                if (f.ShowDialog(this) != DialogResult.OK) return;
                d.Name = n.Text.Trim(); d.Host = h.Text.Trim(); d.Port = int.Parse(p.Text.Trim()); d.Login = lg.Text.Trim(); d.Pass = pw.Text;
                if (isNew) defs.Add(d); DxCluster.Save(defs); FillCombos(isNew ? null : oldName, d.Name);
            }
        }
    }
    // Fenêtre « Rechercher de nouveaux clusters » : recherche sur Internet (en cours), puis liste des seuls clusters joignables à sélectionner et ajouter.
    class ClusterSearchForm : Form
    {
        readonly Action<List<ClusterDef>> add; readonly Label info; readonly ProgressBar bar; readonly CheckedListBox cl; readonly Button bAdd, bAll; readonly List<ClusterDef> found = new List<ClusterDef>();
        public ClusterSearchForm(Action<List<ClusterDef>> add)
        {
            this.add = add; Text = Tr.T("Rechercher de nouveaux clusters"); ClientSize = new Size(560, 420); StartPosition = FormStartPosition.CenterParent; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; Font = Ui.Normal; Icon = Ui.AppIcon;
            info = Ui.Lbl(this, Tr.T("Recherche en cours sur Internet (une minute environ)…"), 12, 12); info.AutoSize = false; info.Width = 536; info.Height = 36;
            bar = new ProgressBar { Left = 12, Top = 52, Width = 536, Height = 16, Style = ProgressBarStyle.Marquee }; Controls.Add(bar);
            cl = new CheckedListBox { Left = 12, Top = 76, Width = 536, Height = 290, CheckOnClick = true }; Controls.Add(cl);
            bAll = Ui.Btn(this, Tr.T("Tout cocher"), 12, 378, 110, 28, (s, e) => { for (int i = 0; i < cl.Items.Count; i++) cl.SetItemChecked(i, true); });
            bAdd = Ui.Btn(this, Tr.T("Ajouter"), 340, 378, 100, 28, (s, e) => Add());
            Ui.Btn(this, Tr.T("Fermer"), 448, 378, 100, 28, (s, e) => Close()); bAdd.Enabled = bAll.Enabled = false; NavList.Of(this).Ok = bAdd;
            Shown += delegate
            {
                ThreadPool.QueueUserWorkItem(delegate
                {
                    List<ClusterDef> f = null; string err = null; try { f = DxCluster.Discover(); } catch (Exception ex) { err = ex.Message; }
                    try { BeginInvoke((Action)delegate { Done(f, err); }); } catch { }
                });
            };
        }
        void Done(List<ClusterDef> f, string err)
        {
            if (IsDisposed) return; bar.Visible = false;
            if (err != null) { info.Text = Tr.T("Recherche impossible : ") + err; return; }
            found.AddRange(f); foreach (ClusterDef c in found) cl.Items.Add(c.ToString());
            info.Text = found.Count == 0 ? Tr.T("Aucun nouveau cluster joignable trouvé.") : found.Count + Tr.T(" nouveau(x) cluster(s) joignable(s) (source : annuaire public). Cochez ceux à ajouter, puis Ajouter : ils apparaîtront dans les listes déroulantes.");
            bAdd.Enabled = bAll.Enabled = found.Count > 0;
        }
        void Add()
        {
            List<ClusterDef> sel = new List<ClusterDef>(); foreach (int i in cl.CheckedIndices) sel.Add(found[i]);
            if (sel.Count == 0) { MessageBox.Show(this, Tr.T("Cochez d'abord les clusters à ajouter.")); return; }
            add(sel); foreach (ClusterDef c in sel) found.Remove(c); cl.Items.Clear(); foreach (ClusterDef c in found) cl.Items.Add(c.ToString());
            info.Text = sel.Count + Tr.T(" cluster(s) ajouté(s) aux listes déroulantes.") + (found.Count > 0 ? " " + found.Count + Tr.T(" restant(s).") : ""); bAdd.Enabled = bAll.Enabled = found.Count > 0;
        }
    }

    // Fenêtre « Tester » : vérifie que chaque cluster enregistré répond encore (connexion puis invite ; rien n'est envoyé au cluster).
    // Un cluster qui ne répond pas est comparé au test précédent (depuis quand il est muet : il est peut-être en maintenance).
    // Les clusters cochés peuvent être supprimés (sauf ceux fournis d'office).
    class ClusterTestForm : Form
    {
        readonly List<ClusterDef> defs; readonly Action changed; readonly ListView lv; readonly Button bGo, bDel; int running; List<ClusterDef> snap = new List<ClusterDef>();
        public ClusterTestForm(List<ClusterDef> defs, Action changed)
        {
            this.defs = defs; this.changed = changed; Text = Tr.T("Tester les clusters"); ClientSize = new Size(1040, 430); StartPosition = FormStartPosition.CenterParent; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; Font = Ui.Normal; Icon = Ui.AppIcon;
            lv = new ListView { Left = 12, Top = 12, Width = 1016, Height = 366, View = View.Details, FullRowSelect = true, GridLines = true, CheckBoxes = true }; Controls.Add(lv);
            lv.Columns.Add(Tr.T("Cluster"), 110); lv.Columns.Add(Tr.T("Adresse"), 200); lv.Columns.Add(Tr.T("Résultat"), 670);
            bDel = Ui.Btn(this, Tr.T("Supprimer"), 12, 390, 120, 28, (s, e) => Del());
            bGo = Ui.Btn(this, Tr.T("Tester"), 840, 390, 90, 28, (s, e) => Go()); Ui.Btn(this, Tr.T("Fermer"), 938, 390, 90, 28, (s, e) => Close());
            Shown += delegate { Go(); };
        }
        static string K(string kind, string name) { StringBuilder b = new StringBuilder("cl." + kind + "."); foreach (char c in name) b.Append(char.IsLetterOrDigit(c) ? c : '_'); return b.ToString(); }
        static string Ago(TimeSpan t)
        {
            if (t.TotalMinutes < 1) return Tr.T("moins d'une minute");
            if (t.TotalHours < 1) return (int)t.TotalMinutes + " min";
            if (t.TotalDays < 1) return (int)t.TotalHours + " h " + t.Minutes.ToString("00") + " min";
            return (int)t.TotalDays + Tr.T(" j ") + t.Hours + " h";
        }
        static bool Stamp(string key, out DateTime d) { return DateTime.TryParseExact(App.Cfg.Get(key, ""), "yyyyMMddHHmmss", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out d); }
        static string Now() { return DateTime.UtcNow.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture); }
        // Texte du résultat, et mise à jour de la mémoire des tests (dernier succès, premier échec de la série en cours)
        static string Report(string name, string r)
        {
            DateTime ok, bad; bool hasOk = Stamp(K("lastok", name), out ok), hasBad = Stamp(K("firstfail", name), out bad);
            if (r == null) { App.Cfg.Set(K("lastok", name), Now()); App.Cfg.Set(K("firstfail", name), ""); HamRadioLink.Cfg.Save(); return hasBad ? Tr.T("répond : fonctionnel (muet pendant ") + Ago(DateTime.UtcNow - bad) + Tr.T(" avant ce test)") : Tr.T("répond : fonctionnel"); }
            string t;
            if (hasBad) t = Tr.T("ne répond pas depuis ") + Ago(DateTime.UtcNow - bad) + Tr.T(" (1er échec constaté le ") + bad.ToLocalTime().ToString("dd/MM HH:mm") + ")";
            else { App.Cfg.Set(K("firstfail", name), Now()); HamRadioLink.Cfg.Save(); t = Tr.T("ne répond pas (aucun test précédent ; répondait ") + (hasOk ? Tr.T("il y a ") + Ago(DateTime.UtcNow - ok) : Tr.T("jamais constaté")) + ")"; }
            return t + " : " + r;
        }
        void Go()
        {
            if (running > 0) return; lv.Items.Clear(); bGo.Enabled = bDel.Enabled = false; snap = new List<ClusterDef>(defs);
            foreach (ClusterDef d in snap) { ListViewItem it = new ListViewItem(new[] { d.Name, d.Host + ":" + d.Port, Tr.T("test en cours…") }); it.ForeColor = SystemColors.GrayText; lv.Items.Add(it); }
            running = snap.Count; if (running == 0) { bGo.Enabled = bDel.Enabled = true; return; }
            for (int i = 0; i < snap.Count; i++)
            {
                int k = i; ClusterDef d = snap[i];
                ThreadPool.QueueUserWorkItem(delegate
                {
                    string r = DxCluster.Probe(d);
                    try { BeginInvoke((Action)delegate { if (IsDisposed) return; ListViewItem it = lv.Items[k]; it.SubItems[2].Text = Report(d.Name, r); it.ForeColor = r == null ? Color.FromArgb(0, 140, 40) : Color.FromArgb(200, 40, 30); if (--running == 0) bGo.Enabled = bDel.Enabled = true; }); } catch { }
                });
            }
        }
        void Del()
        {
            List<ClusterDef> del = new List<ClusterDef>(); bool locked = false;
            foreach (ListViewItem it in lv.CheckedItems) { ClusterDef d = snap[it.Index]; if (DxCluster.IsBuiltin(d.Name)) locked = true; else del.Add(d); }
            if (del.Count == 0) { MessageBox.Show(this, locked ? Tr.T("Les clusters fournis d'office ne peuvent pas être supprimés.") : Tr.T("Cochez d'abord les clusters à supprimer.")); return; }
            List<string> nm = new List<string>(); foreach (ClusterDef d in del) nm.Add(d.Name);
            if (MessageBox.Show(this, Tr.T("Supprimer de la liste : ") + string.Join(", ", nm.ToArray()) + " ?" + (locked ? "\n" + Tr.T("(les clusters fournis d'office cochés sont conservés)") : ""), Tr.T("Supprimer"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            foreach (ClusterDef d in del) { defs.Remove(d); App.Cfg.Set(K("lastok", d.Name), ""); App.Cfg.Set(K("firstfail", d.Name), ""); }
            HamRadioLink.Cfg.Save(); changed();
            for (int i = lv.Items.Count - 1; i >= 0; i--) if (del.Contains(snap[i])) lv.Items.RemoveAt(i);
            snap = new List<ClusterDef>(snap.FindAll(x => !del.Contains(x)));
        }
    }

    // Choix des pays dont les stations peuvent poster des spots affichés (filtre de la réglette et du bargraphe).
    class CountryPickForm : Form
    {
        readonly CheckedListBox cl = new CheckedListBox { Left = 12, Top = 70, Width = 436, Height = 290, CheckOnClick = true }; readonly TextBox find;
        readonly List<Country> shown = new List<Country>(); readonly HashSet<int> chk = new HashSet<int>(DxCluster.SpCountries); bool loading;
        public CountryPickForm()
        {
            Text = Tr.T("Pays des stations qui postent les spots"); ClientSize = new Size(460, 412); StartPosition = FormStartPosition.CenterParent; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; Font = Ui.Normal; Icon = Ui.AppIcon;
            Label l = Ui.Lbl(this, Tr.T("Cochez les pays dont on garde les spots (en plus des continents cochés). Pour seulement les USA : décochez tous les continents, puis cochez États-Unis."), 12, 8); l.AutoSize = false; l.Width = 436; l.Height = 36;
            Ui.Lbl(this, Tr.T("Chercher :"), 12, 46); find = Ui.Txt(this, 90, 43, 200); find.TextChanged += delegate { Refill(); };
            Controls.Add(cl); cl.ItemCheck += (s, e) => { if (loading || e.Index >= shown.Count) return; if (e.NewValue == CheckState.Checked) chk.Add(shown[e.Index].Dxcc); else chk.Remove(shown[e.Index].Dxcc); }; NavList.Of(cl).Row = i => { string p = VoiceNames.Spell(shown[i].Prefix), n = VoiceNames.Land(shown[i].Name, shown[i].Prefix); return n == p ? p : n + ", " + p; };
            Ui.Btn(this, Tr.T("Tout décocher"), 12, 372, 120, 28, (s, e) => { chk.Clear(); Refill(); });
            Ui.Btn(this, "OK", 280, 372, 80, 28, (s, e) => { DxCluster.SetSpCountries(chk); Close(); }); Ui.Btn(this, Tr.T("Annuler"), 368, 372, 80, 28, (s, e) => Close());
            if (!Countries.Loaded) { Ui.Lbl(this, Tr.T("La table des pays n'est pas encore chargée (téléchargement au lancement)."), 12, 346); }
            Refill();
        }
        void Refill()
        {
            loading = true; cl.Items.Clear(); shown.Clear(); string q = find.Text.Trim().ToUpperInvariant(); List<Country> all; lock (Countries.All) all = new List<Country>(Countries.All);
            all.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));
            foreach (Country c in all) { if (c.Deleted || c.Dxcc == 0) continue; if (q.Length > 0 && c.Name.ToUpperInvariant().IndexOf(q) < 0 && c.Prefix.ToUpperInvariant().IndexOf(q) < 0) continue; shown.Add(c); cl.Items.Add(c.Name + "  (" + c.Prefix + ", " + c.Cont + ")", chk.Contains(c.Dxcc)); }
            loading = false;
        }
    }
}
