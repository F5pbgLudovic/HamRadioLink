using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Essai de la navigation vocale (HRL_ONLY=nav, ou une partie : navt = toutes les faces ; sur le poste virtuel : navs = parcours, navr = réglages, navb = bande et fréquence, nave = émission, navv = verrous et poste muet) : Tab, + et −, sans fenêtre ni son. HRL_NAVDUMP=<fichier> : écrit tout ce que la touche Tab dit, poste par poste.
    public static class VoiceNavTest
    {
        // face sans fenêtre : les éléments du poste sur un panneau, à leur place
        internal class Face : INavFace
        {
            public readonly Panel Stage = new Panel(); public readonly List<HW> W = new List<HW>(); public Rig R; public bool Typing, Taken; public int Focus, Links; public bool Linked;
            public Face(Rig r)
            {
                R = r; Stage.Size = new System.Drawing.Size(1900, 1000); HW big = null;
                foreach (Ctl c in r.Def.C) { if (c.Removed) continue; HW w = Make.For(c); w.Rig = r; w.Scale = 1; Stage.Controls.Add(w); w.ApplyBounds(); if (c.Hidden) w.Visible = false; W.Add(w); big = w; } if (big == null) throw new Exception("face vide");
            }
            public Control NavStage { get { return Stage; } } public Rig NavRig { get { return R; } } public bool Asked; public bool NavTyping(bool tab) { Asked = tab; return Typing; } public bool NavTaken(Keys k) { return Taken; } public void NavFocus() { Focus++; } public string ShowNo; public int Shows; public string NavShow() { Shows++; return ShowNo; }
            // les noms du bandeau et des pages des Paramètres, comme dans la vraie fenêtre
            const string Head = "poste,vue,postes côte à côte,postes l'un sous l'autre,heure,état,adresse,port réseau,adresse C I V,moniteur cat,aide,alertes,paramètres,import et export des réglages,liaison,port,vitesse du port,bits d'arrêt,R T S,D T R,réglages du réseau,serveur,journal de trafic,partage du poste,ampli,verrouillage du programme"; public string Opened;
            public List<NavStop> NavMore()
            {
                List<NavStop> l = new List<NavStop>(); l.Add(new NavItem("w:main", null, "HamRadioLink", null, delegate { return null; })); foreach (string s in Head.Split(',')) { string n = s; NavItem i = new NavItem("h:" + s, null, s, null, delegate { Opened = n; return "fenêtre ouverte"; }); i.Opens = true; l.Add(i); }
                if (VoiceLang.Code == "fr") for (int k = 0; k < OptionsDlg.Spoken.Length; k++) l.Add(new NavItem("o:" + k, null, "paramètres " + OptionsDlg.Spoken[k], null, delegate { return null; })); return l;
            }
            public List<NavStop> NavStops()
            {
                List<NavStop> l = new List<NavStop>(); NavCtl.Add(l, R, W); l.Add(new NavItem("h:connect", null, "connexion", delegate { return Linked ? "connecté" : "déconnecté"; }, delegate(int d) { Links++; Linked = d > 0; return d > 0 ? "connexion en cours" : "déconnecté"; })); return l;
            }
        }
        // endroits où « aller sur… » mène, pour ce poste
        internal static List<KeyValuePair<string, string>> PlacesOf(Rig r) { Face f = new Face(r); List<KeyValuePair<string, string>> l = VoiceNav.Places(f); f.Stage.Dispose(); return l; }
        // chaque nom, dit après « aller sur », doit mener à sa touche ; deux touches du même nom : à la première
        internal static int Going(Rig r, string code, List<KeyValuePair<string, string>> pl, List<string> bad)
        {
            VoiceOrders v = new VoiceOrders(r, code, pl); string head = code == "fr" ? "aller sur " : VoicePack.Get(code).Place.Split('|')[0].Replace("*", ""); Dictionary<string, string> first = new Dictionary<string, string>(); int n = 0;
            foreach (KeyValuePair<string, string> p in pl) { string s = code == "fr" ? p.Value : VoicePack.Get(code).SpellAll(VoiceLang.To(code, p.Value)); if (first.ContainsKey(s)) continue; first[s] = p.Key; VoiceOrder o = v.Parse(head + s); n++; if (o == null || o.Do != VoiceOrder.Act.Go || (o.What != p.Key && !pl.Exists(delegate(KeyValuePair<string, string> q) { return q.Key == o.What && VoiceOrders.Plain(q.Value) == VoiceOrders.Plain(p.Value); }) && code == "fr")) bad.Add(r.Def.Key + " " + code + " « " + head + s + " » -> " + (o == null ? "rien" : o.ToString()) + " au lieu de " + p.Key); }
            return n;
        }
        // liaison qui perd certains ordres : le poste n'en fait rien
        class Deaf : ILink, IWrap
        {
            readonly VirtualLink l; public ILink Inner { get { return l; } } public volatile string DropIs, MuteIs; public event Action<string> Data;
            public Deaf(RadioDef d) { l = new VirtualLink(d); l.Data += delegate(string s) { Action<string> h = Data; string m = MuteIs; if (h != null && (m == null || s.IndexOf(m, StringComparison.Ordinal) < 0)) h(s); }; }
            public string Name { get { return l.Name; } } public int Baud { get { return l.Baud; } } public bool Open(out string err) { return l.Open(out err); } public void Close() { l.Close(); }
            public void Send(string s) { string d = DropIs; if (d != null && Regex.IsMatch(s, d)) return; l.Send(s); }
        }
        static readonly List<string> heard = new List<string>();
        static string All() { lock (heard) return string.Join(" | ", heard.ToArray()); }
        static void Clear() { lock (heard) heard.Clear(); }

        public static void Run(Action<bool, string> check, Action<string> info, string part)
        {
            if (part == "navf") { VoiceWindowsTest.Run(check, info); return; } Cfg.Set("voix.langue", "fr"); bool gate = Rig.NoGate, save = HW.NoSave; HW.NoSave = true;
            try { if (part == "nav" || part == "navt") Faces(check, info); if (part != "navt") Live(check, info, part); }
            finally { VoiceNav.TestReset(); Voice.Sink = null; Voice.OnAir = false; Cfg.SetBool("voix.on", false); Rig.NoGate = gate; HW.NoSave = save; MainForm.AppLocked = false; }
        }

        // ------------------------------------------------------------ toutes les faces : chaque arrêt a un nom, prononçable, différent des autres et traduit ; liste des touches qui font émettre
        static void Faces(Action<bool, string> check, Action<string> info)
        {
            Regex clean = new Regex(@"^[a-zA-Zà-ÿ0-9 ',]+$"); StringBuilder o = new StringBuilder(); List<string> none = new List<string>(), odd = new List<string>(), twin = new List<string>(), few = new List<string>(), wild = new List<string>(); SortedDictionary<string, int> send = new SortedDictionary<string, int>(StringComparer.Ordinal), act = new SortedDictionary<string, int>(StringComparer.Ordinal); HashSet<string> said = new HashSet<string>(); int n = 0, stops = 0, max = 0, bands = 0; List<string> bad = new List<string>();
            Regex air = new Regex(@"\b(TX|TUNE|TUNING|CALL|PLAY|SEND|CQ|BEACON|PTT|MOX|MSG|VOICE|TONE|ÉMI|EMI|ENVOI)", RegexOptions.IgnoreCase); List<string> lost = new List<string>(); int went = 0; string[] tongues = { "en", "de", "es", "it", "pt" };
            foreach (RadioDef d in Radios.All())
            {
                d.LoadUser(); Rig r = new Rig(); r.Def = d; Face f = new Face(r); List<NavStop> l = new List<NavStop>(); NavCtl.Add(l, r, f.W); n++; stops += l.Count; max = Math.Max(max, l.Count); if (l.Count < 5) few.Add(d.Key + " " + l.Count); o.Append("\r\n=== " + d.Key + " (" + l.Count + ")\r\n"); Dictionary<string, string> names = new Dictionary<string, string>();
                // touches de bande : chacune se reconnaît au milieu de sa propre bande, et aucune hors des bandes amateurs (sauf « GEN »)
                Ctl bc = d.Find("band"); Item[] bi = bc != null && !bc.Removed && bc.K == Kind.Choice ? bc.ItemList : new Item[0]; for (int i = 0; i < bi.Length; i++) { bool one; long hz = Radios.BandHz(bi, bi[i], out one); if (bi[i].Label == "GEN") continue; bands++; if (hz <= 0 || Radios.BandAt(bi, hz) != i) bad.Add(d.Key + " [" + bi[i].Label + "] " + hz + " Hz : touche " + (hz > 0 ? Radios.BandAt(bi, hz) : -1) + " au lieu de " + i); }
                foreach (long hz in new long[] { 6100000, 12000000, 100000000 }) { int i = bi.Length > 0 ? Radios.BandAt(bi, hz) : -1; if (i >= 0 && bi[i].Label != "GEN") bad.Add(d.Key + " : [" + bi[i].Label + "] allumée à " + hz + " Hz"); }
                foreach (NavStop s in l)
                {
                    NavCtl k = (NavCtl)s; string nm = s.Name, id = k.C.Id, lb = (k.C.Label ?? "").Replace("\n", " ").Replace("\r", ""), state = null, at = d.Key + "." + id + " [" + lb + "]"; Item[] il = k.C.K == Kind.Choice ? k.C.ItemList : null;
                    if (il != null && il.Length > 0) { r.V[k.C.Share.Length > 0 ? k.C.Share : id] = il[0].Code; } else if (k.C.K == Kind.Knob) r.V[id] = Math.Max(k.C.Min, Math.Min(k.C.Max, (k.C.Min + k.C.Max) / 2)).ToString(); else if (k.C.K == Kind.Freq) r.V[id] = "14230500"; else r.V[id] = k.C.OnVal;
                    try { state = s.State; } catch (Exception ex) { odd.Add(at + " : " + ex.GetType().Name + " " + ex.Message); }
                    if (nm.Length == 0) none.Add(at); else if (!clean.IsMatch(nm) || (state != null && !clean.IsMatch(state))) odd.Add(at + " : « " + nm + " », « " + state + " »"); string was; if (names.TryGetValue(nm, out was)) twin.Add(d.Key + " « " + nm + " » : " + was + " et " + id + " [" + lb + "]"); else names[nm] = id + " [" + lb + "]"; if (!id.StartsWith("k_")) said.Add(nm); if (state != null) said.Add(state);
                    if (il != null && k.One == null) foreach (Item it in il) { string t = VoiceText.Choice(k.C, it); if (!string.IsNullOrEmpty(t)) said.Add(t); }
                    string key = id + " [" + (k.One != null ? k.One.Label : lb) + "] " + k.C.K; bool sends = false; if (k.One != null || k.C.K == Kind.Action || k.C.K == Kind.Toggle) { if (k.One == null) r.V[id] = k.C.OffVal; string c = s.Care(1); sends = c != null; SortedDictionary<string, int> q = sends ? send : k.One != null || k.C.K == Kind.Action ? act : null; if (q != null) { int m; q.TryGetValue(key, out m); q[key] = m + 1; } if (!sends && air.IsMatch(lb)) wild.Add(at); if (c != null) said.Add(c); }
                    else if (il != null && id != "md0" && id != "md1") foreach (Item it in il) if (air.IsMatch(it.Label ?? "")) { r.V[k.C.Share.Length > 0 ? k.C.Share : id] = il[Math.Max(0, Array.IndexOf(il, it) - 1)].Code; if (s.Care(1) == null) wild.Add(at + " choix " + it.Label); }
                    o.Append("  " + id + "  [" + lb + "]  " + k.C.K + "  =>  " + nm + (state != null ? ", " + state : "") + (sends ? "   (deux appuis)" : "") + "\r\n");
                }
                List<KeyValuePair<string, string>> pl = VoiceNav.Places(f); went += Going(r, "fr", pl, lost); if (n % 9 == 1) { pl.RemoveAll(delegate(KeyValuePair<string, string> p) { return p.Key.StartsWith("o:"); }); went += Going(r, tongues[n / 9 % 5], pl, lost); } f.Stage.Dispose();
            }
            check(lost.Count == 0, "« aller sur… » : " + lost.Count + " noms perdus : " + Few(lost)); info("  (info) « aller sur… » : " + went + " noms compris"); VoiceLang.Unknown.Clear();      // les touches qui gardent leur libellé anglais ne sont pas à traduire
            foreach (string t in NavCtl.Keys.Values) said.Add("touche " + t);      // touches Elecraft : celles qui gardent leur libellé anglais le gardent dans toutes les langues
            check(bad.Count == 0 && bands > 900, "touche de la bande en cours : " + bad.Count + " fausses sur " + bands + " : " + Few(bad)); check(none.Count == 0, "navigation : " + none.Count + " touches sans nom : " + Few(none)); check(odd.Count == 0, "navigation : " + odd.Count + " textes imprononçables : " + Few(odd)); check(few.Count == 0, "navigation : faces presque vides : " + Few(few));
            info("  (info) navigation : " + n + " postes, " + stops + " arrêts, " + max + " au plus sur une face, " + said.Count + " textes différents, " + twin.Count + " noms en double");
            o.Append("\r\n=== deux appuis demandés\r\n"); foreach (KeyValuePair<string, int> q in send) o.Append("  " + q.Key + "  x" + q.Value + "\r\n"); o.Append("\r\n=== actions en un appui\r\n"); foreach (KeyValuePair<string, int> q in act) o.Append("  " + q.Key + "  x" + q.Value + "\r\n"); o.Append("\r\n=== un seul appui, mais le libellé évoque l'émission\r\n"); foreach (string s in wild) o.Append("  " + s + "\r\n"); o.Append("\r\n=== noms en double\r\n"); foreach (string s in twin) o.Append("  " + s + "\r\n");
            string file = Environment.GetEnvironmentVariable("HRL_NAVDUMP"); if (file != null) File.WriteAllText(file, o.ToString(), Encoding.UTF8); foreach (string t in said) VoiceTest.Cover(t); VoiceTest.Covered(check, "touches de toutes les faces");
            // une vraie voix mot à mot (HRL_MOTS=<dossier>) : noms des touches qu'elle ne sait pas dire, pour les postes de HRL_POSTES
        }
        static string Few(List<string> l) { return string.Join(" ; ", l.GetRange(0, Math.Min(12, l.Count)).ToArray()); }

        // fenêtre principale d'une copie isolée (--shot=<image>,<ms>,nav) : nom, valeur et avertissement de chaque arrêt, bandeau compris, dans nav.txt à côté de l'exe ; puis + et − sur chaque réglage du poste simulé (rien qui émette, éteigne ou ouvre une fenêtre). HRL_NAVGO=<clé> : cadre jaune sur cet arrêt pour l'image.
        public static void Walk(INavFace f)
        {
            string file = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "nav.txt"), go = Environment.GetEnvironmentVariable("HRL_NAVGO"); List<NavStop> l = f.NavStops(); StringBuilder o = new StringBuilder(); HashSet<string> names = new HashSet<string>(); int i = 0, st = 0; string s0 = null, s1 = null;
            foreach (NavStop s in l) { string n = s.Name, v = s.State, c = s.Care(1); o.Append(s.Key + " => " + n + (v != null ? ", " + v : "") + (s.Locked ? ", verrouillé" : "") + (c != null ? "   (" + c + ")" : "") + (names.Add(n) ? "" : "   NOM EN DOUBLE") + "\r\n"); foreach (string t in new string[] { n, v, c }) if (!string.IsNullOrEmpty(t) && !(s.Key == "h:radio" || s.Key.StartsWith("h:tick"))) VoiceTest.Cover(t); }
            VoiceTest.Covered(delegate(bool ok, string t) { o.Append((ok ? "traductions : complètes" : "ÉCHEC : " + t) + "\r\n"); }, "fenêtre principale"); o.Append("\r\n=== + puis −\r\n"); File.WriteAllText(file, o.ToString(), Encoding.UTF8);
            if (go != null) { Voice.Sink = delegate { }; Cfg.SetBool("voix.on", true); for (int k = 0; k <= l.Count && (VoiceNav.Current == null || VoiceNav.Current.Key != go); k++) VoiceNav.Key(f, Keys.Tab, false); return; }
            System.Windows.Forms.Timer q = new System.Windows.Forms.Timer(); q.Interval = 130; q.Tick += delegate
            {
                while (i < l.Count && (l[i].Key.StartsWith("h:") || !l[i].Tells || l[i].Care(1) != null || l[i].Care(-1) != null)) i++; if (i >= l.Count) { q.Stop(); File.AppendAllText(file, "fin\r\n"); return; }
                NavStop s = l[i]; try { if (st == 0) { s0 = s.State; s1 = s.Turn(1); st = 1; return; } if (st == 1) { s1 = s.State + (s1 != null ? " [" + s1 + "]" : ""); string t = s.Turn(-1); st = 2; s1 += " puis " + (t != null ? "[" + t + "] " : ""); return; } File.AppendAllText(file, s.Name + " : " + s0 + " ; " + s1 + s.State + "\r\n", Encoding.UTF8); }
                catch (Exception ex) { File.AppendAllText(file, "ÉCHEC " + s.Key + " : " + ex.GetType().Name + " " + ex.Message + "\r\n", Encoding.UTF8); } st = 0; i++;
            }; q.Start();
        }

        // ------------------------------------------------------------ FT-2000 virtuel : mêmes appels que dans le programme
        static Rig rig; static Face face; static Action<bool, string> Check;
        static void Pump(int ms) { int t0 = Environment.TickCount; do { Application.DoEvents(); VoiceWatch.TestAir(); if (!VoiceNav.Busy) VoiceWatch.Tick(rig, Environment.TickCount); Thread.Sleep(15); } while (unchecked(Environment.TickCount - t0) < ms); }
        static bool Until(Func<bool> f, int ms) { int t0 = Environment.TickCount; while (unchecked(Environment.TickCount - t0) < ms) { if (f()) return true; Pump(30); } return f(); }
        static string Heard() { Until(delegate { return All().Length > 0; }, 4000); return All(); }      // PC très chargé : la phrase vient en retard, elle n'est pas perdue
        static string Tab(int dir = 1) { Clear(); VoiceNav.Key(face, dir > 0 ? Keys.Tab : Keys.Tab | Keys.Shift, false); Pump(200); return Heard(); }
        static string Side(Keys k = Keys.Apps) { Clear(); VoiceNav.Key(face, k, false); Pump(320); return Heard(); }
        static string Plus(int dir = 1, int wait = 260) { Clear(); VoiceNav.Key(face, dir > 0 ? Keys.Add : Keys.Subtract, false); Pump(wait); return Heard(); }
        static bool Go(string id) { string key = id.StartsWith("h:") ? id : "r:" + rig.Def.Key + ":" + id; int n = face.NavStops().Count; for (int i = 0; i <= n; i++) { if (VoiceNav.Current != null && VoiceNav.Current.Key == key) { Pump(100); Clear(); return true; } VoiceNav.Key(face, Keys.Tab, false); Pump(5); } Check(false, "navigation : « " + id + " » jamais atteint par Tab"); return false; }
        static void Said(string got, string want, string what) { Check(Regex.IsMatch(got, "^(" + want + ")$"), "navigation, " + what + " : « " + got + " » au lieu de « " + want + " »"); }

        static void Live(Action<bool, string> check, Action<string> info, string part)
        {
            Func<string, bool> on = delegate(string p) { return part == "nav" || part == p; }; Check = check; Rig.NoGate = false; string err; RadioDef d = Radios.ByKey("ft2000"); d.LoadUser(); Cfg.SetBool("voix.on", false); Cfg.SetBool("voix.casque", false); rig = new Rig(); rig.Def = d; face = new Face(rig); IntPtr hnd = face.Stage.Handle; if (hnd == IntPtr.Zero) return; Deaf link = new Deaf(d);
            VoiceWatch.TestReset(delegate { return rig; }, delegate { return new List<Rig> { rig }; }); Voice.Sink = delegate(string t, int p) { lock (heard) heard.Add(t); VoiceTest.Cover(t); }; VoiceNav.TestReset();
            if (on("navs")) {
            // voix coupée : Tab garde son rôle ; saisie en cours ou touche prise par l'opérateur : pareil
            check(!VoiceNav.Key(face, Keys.Tab, false) && !VoiceNav.Key(face, Keys.Add, false), "navigation : touches prises alors que la voix est coupée"); Cfg.SetBool("voix.on", true); face.Typing = true; check(!VoiceNav.Key(face, Keys.Tab, false) && !VoiceNav.Key(face, Keys.Add, false), "navigation : touches prises pendant une saisie"); face.Typing = false;
            face.Taken = true; check(!VoiceNav.Key(face, Keys.Tab, false), "navigation : touche prise alors que l'opérateur l'a donnée à autre chose"); face.Taken = false; check(!VoiceNav.Key(face, Keys.Control | Keys.Tab, false) && !VoiceNav.Key(face, Keys.Control | Keys.Add, false) && !VoiceNav.Key(face, Keys.F5, false), "navigation : une autre combinaison est prise");
            // sans poste : + ne règle rien ; Tab commence par la connexion
            Said(Plus(), "Aucune touche choisie, tabulation pour avancer\\.", "+ sans touche choisie"); Said(Tab(), "Connexion, déconnecté\\.", "premier Tab sans poste"); Said(Plus(), "Connexion en cours\\.", "+ sur la connexion"); check(face.Links == 1 && face.Linked, "navigation : + sur « connexion » ne connecte pas");
            Said(Tab(), "(?!Connexion).+\\.", "Tab sans poste : première touche de la face"); check(All().IndexOf(',') < 0, "navigation, sans poste : une valeur est dite (" + All() + ")"); Go("pwr"); Said(Plus(), "Aucun poste connecté\\.", "+ sans poste");
            }
            Cfg.SetBool("voix.on", true); VoiceNav.Leave(); check(rig.Connect(d, link, out err), "navigation : connexion virtuelle"); Until(delegate { return rig.Connected && !rig.Loading; }, 16000); face.Linked = true; Pump(2600); Clear(); List<NavStop> stops = face.NavStops(); string first;
            if (on("navs")) {
            // toute la face, dans l'ordre
            first = Tab(); check(VoiceNav.Current.Key == stops[0].Key, "navigation : le premier Tab n'est pas sur la première touche (" + VoiceNav.Current.Key + ")"); StringBuilder o = new StringBuilder("\r\n      " + first); int mute = 0; for (int i = 1; i < stops.Count; i++) { string t = Tab(); o.Append("\r\n      " + t); if (t.Length == 0 || t.IndexOf(" | ") >= 0) mute++; }
            info("  (info) navigation, FT-2000 : " + stops.Count + " arrêts :" + o); check(mute == 0, "navigation : " + mute + " arrêts muets ou dits deux fois"); check(Tab() == first, "navigation : après la dernière touche, Tab ne revient pas à la première (" + All() + ")"); Said(Tab(-1), "Connexion, connecté\\.", "Maj + Tab depuis la première");
            // la touche au-dessus de Tab (« ² ») revient en arrière ; dans une zone de saisie elle s'écrit
            Keys up = VoiceNav.AboveKey; check(up != Keys.None, "navigation : touche au-dessus de Tab inconnue sur ce clavier"); VoiceNav.Leave(); Tab(); Tab(); string two = Tab(), three = Tab(); check(face.Asked, "navigation : Tab dans une zone de saisie"); Clear(); check(VoiceNav.Key(face, up, false) && !face.Asked, "navigation : « ² » n'est pas prise"); Pump(200); check(All() == two && two != three, "navigation, « ² » : « " + All() + " » au lieu de « " + two + " »"); Said(Tab(), Regex.Escape(three), "Tab après « ² »");
            face.Typing = true; check(!VoiceNav.Key(face, up, false), "navigation : « ² » prise pendant une saisie"); face.Typing = false; face.Taken = true; check(!VoiceNav.Key(face, up, false), "navigation : « ² » prise alors que l'opérateur l'a donnée à autre chose"); face.Taken = false; check(!VoiceNav.Key(face, up | Keys.Shift, false) && !VoiceNav.Key(face, up | Keys.Control, false), "navigation : « ² » prise avec Maj ou Ctrl"); info("  (info) navigation : touche au-dessus de Tab = " + up);
            // « aller sur… » : la touche est choisie sans rien envoyer, puis + et − la règlent
            { int shows = face.Shows; string t = VoiceNav.GoTo(face, "r:ft2000:pwr"); check(Regex.IsMatch(t, "^puissance, \\d+ watts$") && VoiceNav.Current.Key == "r:ft2000:pwr" && face.Shows == shows + 1, "« aller sur puissance » : « " + t + " »"); Said(Plus(), "\\d+ watts\\.", "+ après « aller sur puissance »"); Pump(1200); t = VoiceNav.GoTo(face, "r:ft2000:ptt"); Pump(300); check(t == "émission, arrêt" && !rig.Tx, "« aller sur émission » : « " + t + " », en émission " + rig.Tx);
            face.ShowNo = "fermez d'abord la fenêtre ouverte"; t = VoiceNav.GoTo(face, "r:ft2000:pwr"); check(t == face.ShowNo && VoiceNav.Current.Key == "r:ft2000:ptt", "« aller sur » avec une boîte de dialogue ouverte : « " + t + " »"); face.ShowNo = null; VoiceTest.Cover(t); t = VoiceNav.GoTo(face, "r:ft2000:rien"); check(t == "cette touche n'est plus affichée", "« aller sur » une touche retirée : « " + t + " »"); t = VoiceNav.GoTo(face, "h:journal de trafic"); check(t == "journal de trafic, fenêtre ouverte" && face.Opened == "journal de trafic" && VoiceNav.Current.Key == "r:ft2000:ptt", "« aller sur le journal » : « " + t + " »"); face.Opened = null;
            MainForm.AppLocked = true; t = VoiceNav.GoTo(face, "h:paramètres"); check(t == "programme verrouillé" && face.Opened == null, "« aller sur les paramètres », programme verrouillé : « " + t + " »"); t = VoiceNav.GoTo(face, "r:ft2000:pwr"); check(t.StartsWith("puissance, "), "« aller sur puissance », programme verrouillé : « " + t + " »"); MainForm.AppLocked = false; Cfg.SetBool("voix.on", false); t = VoiceNav.GoTo(face, "r:ft2000:pwr"); VoiceTest.Cover(t); check(t.StartsWith("voix coupée"), "« aller sur puissance », voix coupée : « " + t + " »"); check(VoiceNav.GoTo(face, "w:main") == "HamRadioLink", "« aller sur HamRadioLink », voix coupée"); Cfg.SetBool("voix.on", true);
            System.Diagnostics.Stopwatch q = System.Diagnostics.Stopwatch.StartNew(); List<KeyValuePair<string, string>> pl = null; for (int i = 0; i < 20; i++) pl = VoiceNav.Places(face); info("  (info) « aller sur… » : " + pl.Count + " endroits relevés en " + (q.Elapsed.TotalMilliseconds / 20).ToString("0.0") + " ms"); Func<string> fr = delegate { return VoiceNav.Places(face).Find(delegate(KeyValuePair<string, string> p) { return p.Value == "fréquence"; }).Key; }; string fa = fr(); Ctl vs = VoiceOrders.VfoCtl(d); rig.SetRead(vs, "1", 3000); string fb = fr(); rig.SetRead(vs, "0", 3000); check(fa == "r:ft2000:fa" && fb == "r:ft2000:fb", "« aller sur la fréquence » : VFO A " + fa + ", VFO B " + fb); Pump(2800); }
            // Tab tenu ou appuis rapides : seule la dernière touche est dite
            VoiceNav.Leave(); Clear(); for (int i = 0; i < 6; i++) { VoiceNav.Key(face, Keys.Tab, i > 0); Pump(20); } Pump(250); check(VoiceNav.Current.Key == stops[5].Key && All().IndexOf('|') < 0 && All().StartsWith(VoiceOrders.Cap(stops[5].Name)), "navigation, six Tab rapides : « " + All() + " » au lieu de « " + stops[5].Name + " »");
            }
            if (on("navr")) {
            // potentiomètre : la valeur change à chaque appui, seule la dernière est dite, et le suivi du poste ne la répète pas
            Ctl pw = d.Find("pwr"); rig.Set(pw, "50"); Until(delegate { return rig.Get("pwr") == "50"; }, 3000); Pump(2600); Go("pwr"); int v0 = int.Parse(rig.Get("pwr")); Clear(); for (int i = 0; i < 5; i++) { VoiceNav.Key(face, Keys.Add, false); Pump(40); } string during = All(); int v1 = int.Parse(rig.Get("pwr")); Pump(3500);
            check(v1 > v0 + 4 && during == "" && Regex.IsMatch(All(), "^\\d+ watts\\.$"), "navigation, cinq appuis sur + : de " + v0 + " à " + v1 + ", dit pendant « " + during + " », après « " + All() + " »"); info("  (info) navigation, puissance : de " + v0 + " à " + v1 + ", « " + All() + " »");
            Said(Plus(-1, 3000), "\\d+ watts\\.", "− sur la puissance"); check(int.Parse(rig.Get("pwr")) < v1, "navigation : − ne baisse pas la puissance"); int v2 = int.Parse(rig.Get("pwr")); for (int i = 0; i < 4; i++) { VoiceNav.Key(face, Keys.Add, true); Pump(30); } check(int.Parse(rig.Get("pwr")) > v2 + 3, "navigation : + tenu ne répète pas sur un potentiomètre"); Pump(400);
            // bascule : + = marche, − = arrêt, touche tenue sans effet
            Ctl nb = d.Find("dnf"); if (rig.IsOn(nb)) rig.Set(nb, nb.OffSend); Pump(2800); Go("dnf"); Said(Plus(), "Marche\\.", "+ sur DNF"); check(rig.IsOn(nb), "navigation : + n'enclenche pas DNF"); Said(Plus(), "Marche\\.", "+ une seconde fois sur DNF"); check(rig.IsOn(nb), "navigation : un second + coupe DNF"); VoiceNav.Key(face, Keys.Subtract, true); Pump(100); check(rig.IsOn(nb), "navigation : − tenu agit sur une bascule"); Said(Plus(-1), "Arrêt\\.", "− sur DNF"); check(!rig.IsOn(nb), "navigation : − ne coupe pas DNF"); Pump(1500);
            // rangée : le mode, sans bouclage
            Ctl md = d.Find("md0"); rig.Set(md, md.ItemList[0].Code); Pump(2800); Go("md0"); string m0 = VoiceText.Choice(md, md.ItemList[0]), m1 = VoiceText.Choice(md, md.ItemList[1]); Said(Plus(), VoiceOrders.Cap(m1) + "\\.", "+ sur le mode"); Said(Plus(-1), VoiceOrders.Cap(m0) + "\\.", "− sur le mode"); Said(Plus(-1), VoiceOrders.Cap(m0) + "\\.", "− au bout de la rangée"); check(Item.At(md.ItemList, rig.Get("md0")) == 0, "navigation : la rangée des modes boucle"); Pump(1500);
            }
            if (on("navb")) {
            // bande : dite tout de suite, puis la fréquence où le poste s'est mis
            rig.Set(d.Find("fa"), "14200000"); Pump(2800); Go("band"); Clear(); VoiceNav.Key(face, Keys.Add, false); Pump(200); Said(All(), "17 mètres\\.", "+ sur la bande"); Until(delegate { return All().IndexOf('|') > 0; }, 4000); Pump(800); Said(All(), "17 mètres\\. \\| 18 mégahertz .+\\.", "bande, puis la fréquence du poste"); Clear(); for (int i = 0; i < 2; i++) { VoiceNav.Key(face, Keys.Add, false); Pump(60); } Pump(150); Said(All(), "12 mètres\\.", "deux appuis rapides sur la bande"); Pump(4000);
            // fréquence : un pas, relue ; hors des limites, rien
            rig.Set(d.Find("fa"), "14200000"); rig.V["step"] = "100"; Pump(2800); Go("fa"); Said(Plus(1, 1800), "14 mégahertz 200 virgule 1\\.", "+ sur la fréquence"); check(rig.GetL("fa") == 14200100, "navigation : pas de fréquence " + rig.GetL("fa"));
            }
            if (on("nave")) {
            // émission : deux appuis ; − coupe tout de suite
            Ctl ptt = d.Find("ptt"); Go("ptt"); Said(Plus(), "Appuyez encore sur plus pour émettre\\.", "premier + sur l'émission"); check(!rig.Tx && !rig.IsOn(ptt), "navigation : un seul appui fait émettre"); Pump(300); VoiceNav.Key(face, Keys.Add, false); Until(delegate { return rig.Tx; }, 2500); check(rig.Tx, "navigation : le second appui ne fait pas émettre"); Pump(400); VoiceNav.Key(face, Keys.Subtract, false); Until(delegate { return !rig.Tx; }, 2500); check(!rig.Tx, "navigation : − ne coupe pas l'émission"); Pump(2800);
            Said(Plus(), "Appuyez encore sur plus pour émettre\\.", "émission, de nouveau"); Pump(6500); Said(Plus(), "Appuyez encore sur plus pour émettre\\.", "émission : second appui trop tardif"); check(!rig.Tx, "navigation : un second appui tardif fait émettre"); Tab(); Tab(-1); Said(Plus(), "Appuyez encore sur plus pour émettre\\.", "émission : touche quittée entre les deux appuis"); check(!rig.Tx, "navigation : émission après avoir changé de touche"); VoiceNav.Key(face, Keys.Add, true); Pump(200); check(!rig.Tx, "navigation : + tenu fait émettre"); Pump(1500);
            }
            HW w = null; if (on("navv")) {
            // verrous
            first = Tab(); VoiceNav.Leave(); rig.Set(d.Find("pwr"), "50"); Pump(2800); Go("pwr"); w = face.W.Find(delegate(HW x) { return x.Def.Id == "pwr"; }); w.Locked = true; string p0 = rig.Get("pwr"); Said(Plus(), "Réglage verrouillé sur l'écran\\.", "+ sur un réglage verrouillé"); check(rig.Get("pwr") == p0, "navigation : un réglage verrouillé change"); Tab(-1); Said(Tab(), "Puissance, \\d+ watts, verrouillé\\.", "Tab sur un réglage verrouillé"); w.Locked = false; MainForm.AppLocked = true; Said(Plus(), "Programme verrouillé\\.", "+ programme verrouillé"); check(rig.Get("pwr") == p0, "navigation : le programme verrouillé laisse régler"); Said(Side(), "Programme verrouillé\\.", "touche Menu, programme verrouillé"); check(!w.Locked, "navigation : touche Menu, programme verrouillé : un verrou est posé"); MainForm.AppLocked = false;
            // touche Menu, Maj + F10 : ce que fait le clic droit (verrou de l'organe, ou de la seule case choisie) ; rien n'est envoyé au poste
            Said(Side(), "Puissance, verrouillage, marche\\.", "touche Menu sur la puissance"); check(w.Locked, "navigation : la touche Menu ne verrouille pas"); Said(Side(Keys.Shift | Keys.F10), "Puissance, verrouillage, arrêt\\.", "Maj + F10 sur la puissance"); check(!w.Locked && rig.Get("pwr") == p0, "navigation : Maj + F10 ne libère pas la puissance, ou la change");
            { Go("md0"); HRow row = face.W.Find(delegate(HW x) { return x.Def.Id == "md0"; }) as HRow; Ctl md = d.Find("md0"); int i = Item.At(md.ItemList, rig.Get("md0")); string m = "Mode principal, " + VoiceText.Choice(md, md.ItemList[i]) + ", verrouillage, "; Said(Side(), m + "marche\\.", "touche Menu sur le mode"); check(row != null && row.CellLocked(i) && row.LockCount == 1, "navigation : la touche Menu ne verrouille pas le mode choisi, ou en verrouille d'autres"); Said(Side(), m + "arrêt\\.", "touche Menu, seconde fois, sur le mode"); check(row != null && row.LockCount == 0, "navigation : le mode reste verrouillé"); }
            Go("h:connect"); Said(Side(), "Connexion, aucun menu\\.", "touche Menu sur une touche qui n'en a pas"); VoiceNav.Leave(); Said(Side(), "Aucune touche choisie, tabulation pour avancer\\.", "touche Menu sans touche choisie"); face.Typing = true; check(!VoiceNav.Key(face, Keys.Apps, false), "navigation : la touche Menu est prise pendant une saisie"); face.Typing = false; Go("pwr");
            // le poste ne suit pas, ou ne répond plus à la question : la voix le dit
            link.DropIs = "^PC\\d"; Pump(2600); for (int i = 0; i < 6; i++) { VoiceNav.Key(face, Keys.Add, false); Pump(20); } Said(Plus(1, 5000), "\\d+ watts\\. \\| Le poste est resté sur \\d+ watts\\.", "ordre perdu"); link.DropIs = null; Pump(1500); link.MuteIs = "PC"; Said(Plus(1, 5500), "\\d+ watts\\. \\| Le poste n'a pas répondu\\.", "question sans réponse"); link.MuteIs = null; Pump(2600);
            // touche retirée de l'écran, Échap, Tab suivant
            w.Visible = false; Said(Plus(), "Cette touche n'est plus affichée\\.", "touche masquée"); w.Visible = true; VoiceNav.Key(face, Keys.Escape, false); check(VoiceNav.Current == null, "navigation : Échap ne quitte pas la touche"); Said(Tab(), Regex.Escape(first), "Tab après Échap");
            // la phrase en cours s'arrête dès l'appui suivant
            Hush(); } rig.Disconnect(); Voice.Sink = null; face.Stage.Dispose(); VoiceTest.Covered(check, "navigation");
        }
        // vraie file de la voix, lecteur factice : une phrase « dure » une seconde ; + pendant la phrase la coupe et dit la valeur
        static void Hush()
        {
            Voice.PlayFn real = Voice.PlayWith; List<string> ends = new List<string>(); string playing = null; Voice.Sink = null; Go("pwr"); Pump(300);
            Voice.PlayWith = delegate(string dev, short[] pcm, int rate, float gain, Func<bool> stop) { string t = Voice.Last, e = t; Volatile.Write(ref playing, t); for (int i = 0; i < 100; i++) { if (stop()) { e = t + " (coupée)"; break; } Thread.Sleep(10); } lock (ends) ends.Add(e); Volatile.Write(ref playing, null); return null; };
            try
            {
                Voice.Say("une longue phrase", Voice.Info, null); if (!Until(delegate { return Volatile.Read(ref playing) == "une longue phrase"; }, 15000)) { Check(false, "navigation : la phrase d'essai n'a pas commencé (" + Voice.Error + ")"); return; }
                int t0 = Environment.TickCount; VoiceNav.Key(face, Keys.Add, false); Until(delegate { lock (ends) return ends.Count > 0; }, 3000); int cut = unchecked(Environment.TickCount - t0); Until(delegate { return Volatile.Read(ref playing) != null; }, 5000); VoiceNav.Key(face, Keys.Add, false); Pump(60); VoiceNav.Key(face, Keys.Add, false); Until(delegate { return !Voice.Busy && !VoiceNav.Busy; }, 12000);
                string s; lock (ends) s = string.Join(" | ", ends.ToArray()); Check(cut < 200 && Regex.IsMatch(s, "^une longue phrase \\(coupée\\) \\| \\d+ watts\\. \\(coupée\\) \\| \\d+ watts\\.$"), "navigation, + pendant une phrase : « " + s + " » (coupée en " + cut + " ms)");
            }
            finally { Voice.PlayWith = real; Voice.Stop(); }
        }
    }
}
