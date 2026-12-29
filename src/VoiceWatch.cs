using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Voix (2.39) : quand parler. Compare dix fois par seconde ce que le poste actif renvoie avec ce qui a déjà été dit, et répond aux touches « Dire… ».
    // Rien n'est jamais envoyé au poste : la voix ne fait que lire.
    public static class VoiceWatch
    {
        // annonces, chacune avec sa case dans Paramètres > Voix : clé, libellé
        public static readonly string[,] Kinds = {
            { "freq", "Fréquence (quand le cadran s'arrête)" }, { "bande", "Changement de bande" }, { "mode", "Mode" }, { "vfo", "VFO actif et split" }, { "pwr", "Puissance" },
            { "autres", "Autres réglages du poste" }, { "tx", "Émission et réception" }, { "alerte", "Alertes (ROS, puissance, son)" }, { "liaison", "Poste connecté, liaison perdue" }, { Voice.Place, "Arrivée sur la fenêtre (Alt + Tab)" }, { VoiceForms.Kind, "Autres fenêtres, listes et messages" }, { AmpVoice.Kind, "Ampli (connexion, mode et défauts)" } };
        public static bool Wants(string kind) { return Cfg.GetBool("voix.dire." + kind, true); }

        const int StillFreq = 600, StillSet = 500, StillMode = 300, Around = 2500;      // durée (ms) sans changement avant de dire une valeur ; Around : réglages que le poste rappelle seul après un changement de VFO, de bande ou de mode
        static Rig rig; static bool up, live, ready, tx, txSaid, linked, bigSet; static string status = "", vfo, mode, modeSaid, split;
        static long freq, freqSaid; static int freqAt, modeAt, bigAt, txAt, txEnd, ver = -1;
        static readonly Dictionary<string, string> said = new Dictionary<string, string>(), last = new Dictionary<string, string>(), told = new Dictionary<string, string>(); static readonly Dictionary<string, int> moved = new Dictionary<string, int>();      // valeur déjà connue, dernière valeur lue, dernière phrase dite, instant du dernier mouvement
        static double rosTx = -1; static readonly List<int> flips = new List<int>(); static readonly List<int[]> sig = new List<int[]>();
        static Func<Rig> active; static Func<List<Rig>> all;

        public static void Start(Func<Rig> act, Func<List<Rig>> rigs)
        {
            if (active != null) return; active = act; all = rigs; VoiceLang.Upgrade(); AlertLog.Added += Alarm; VoiceForms.Start();
            Beat.Add(delegate { if (Voice.On) AmpVoice.Tick(active(), Environment.TickCount); else AmpVoice.Forget(); if (!Voice.On && !VoiceCmd.On) { if (rig != null) Forget(); return; } Air(); List(); if (!Quiet && !VoiceNav.Busy) Tick(active(), Environment.TickCount); });      // annonces coupées mais ordres parlés activés : le suivi continue sans rien dire (ROS de la dernière émission, signal)
            if (Voice.On) Voice.Say("HamRadioLink, prêt.", Voice.Info, null);
        }

        // Arrivée par Alt + Tab sur la fenêtre principale, ou sur l'une de ses boîtes de dialogue (2.42) : « HamRadioLink » dit à l'opérateur où il est, sans regarder l'écran.
        // Seulement par Alt + Tab (2.43) : rien quand un autre programme, ou le journal, se ferme et laisse HamRadioLink devant ; rien après un clic ; rien au lancement, qui dit « HamRadioLink, prêt. »
        static bool coming;
        public static void Window(Control w, Message m)      // WM_ACTIVATEAPP : 0 = un autre programme passe devant, 1 = HamRadioLink revient ; LParam = fil d'exécution de la fenêtre qui était devant
        {
            win = w; if (m.WParam == IntPtr.Zero) { Told(null); return; } if (coming || !(Volatile.Read(ref listing) != 0 || unchecked(Environment.TickCount - Volatile.Read(ref listEnd)) < 400 || Desk.Lister((int)m.LParam.ToInt64()))) return;
            coming = true; try { w.BeginInvoke(new Action(delegate { coming = false; Arrived(w); })); } catch { coming = false; }      // après coup : Windows n'a pas fini de changer de fenêtre
        }
        const string Home = "HamRadioLink";
        public static bool Arrived() { if (!Voice.On || !Wants(Voice.Place) || Fresh(Home)) return false; Voice.Hush(Voice.Info); Voice.Say(Home + ".", Voice.Info, Voice.Place); return true; }      // à la place de l'annonce en cours ; une réponse ou une alerte finit d'abord
        static void Arrived(Control w)
        {
            IntPtr h = Desk.Fore(), top = Desk.Root(h); Form f = Control.FromHandle(h) as Form; if (top == w.Handle) { bool now = Arrived(); if (f != null && h != top) VoiceForms.Arrived(f, false, now); return; }
            Form t = Control.FromHandle(top) as Form; if (f != null && t != null && Voice.On && Wants(Voice.Place)) VoiceForms.Arrived(f, Fresh(VoiceNames.TitleOf(t)) && f == t, false);      // boîte de dialogue, ou autre fenêtre du programme (2.46) : où l'on se trouve
        }
        // l'opérateur vient d'entendre où il arrive, dans la liste : l'arrivée ne le redit pas
        static readonly object gate = new object(); static string here; static int hereAt;
        public static void Told(string what) { lock (gate) { here = what; hereAt = Environment.TickCount; } }
        static bool Fresh(string what) { lock (gate) { if (here == what && unchecked(Environment.TickCount - hereAt) < 2000) return true; here = what; hereAt = Environment.TickCount; return false; } }
        // noms des fenêtres du programme dans la liste, et ce que la voix en dit : « HamRadioLink » pour la principale, son titre pour une autre (2.46 : le journal…)
        static Dictionary<string, string> Names(IntPtr main)
        {
            Dictionary<string, string> d = new Dictionary<string, string>(); foreach (Form f in Application.OpenForms) if (f.TopLevel && f.Visible && f.IsHandleCreated && f.Handle != main && Desk.Root(f.Handle) == f.Handle) { string s = VoiceNames.TitleOf(f); if (s.Length > 0) foreach (string t in Desk.Titles(f.Handle)) d[t] = s; }
            foreach (string t in Desk.Titles(main)) d[t] = Home; return d;
        }

        // Liste Alt + Tab (2.43) : tant qu'Alt est tenu, Windows montre la liste des fenêtres et Tab passe de l'une à l'autre. « HamRadioLink » est dit dès que son tour arrive : c'est le moment de lâcher les touches. S'il est dépassé, l'annonce s'arrête.
        // La liste est à Windows, HamRadioLink ne fait que la lire ; à part, et seulement pendant qu'elle est à l'écran. Trop brève pour s'afficher (Alt + Tab lâché aussitôt) : c'est l'arrivée sur la fenêtre qui est annoncée.
        static Control win; static int listing, listEnd = unchecked(Environment.TickCount - 100000);      // liste en cours de lecture, instant où la dernière a disparu
        static void List()
        {
            Control w = win; if (w == null || !Voice.On || !Wants(Voice.Place) || !Desk.Switching() || Interlocked.CompareExchange(ref listing, 1, 0) != 0) return; Dictionary<string, string> names; try { names = Names(w.Handle); } catch { Interlocked.Exchange(ref listing, 0); return; } Told(null);
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    string was = null, before = null; int still = 0;
                    while (Desk.Switching())
                    {
                        string s = Desk.Picked(), now = null; if (s != null) names.TryGetValue(s, out now); still = s == was ? still + 1 : 0; was = s;
                        if (now != null && now != before) { CatLog.Event("voix", "liste Alt + Tab : " + now.Replace(VoiceLang.Mark.ToString(), "") + " choisi"); Voice.Hush(Voice.Info); Voice.Say(VoiceOrders.Cap(now) + ".", Voice.Info, Voice.Place); } if (now != null) Told(now); else if (before != null) { Told(null); Voice.Drop(Voice.Place); }
                        before = now; Thread.Sleep(still < 100 ? 25 : 200);      // liste laissée ouverte (Ctrl + Alt + Tab) : cinq fois par seconde suffisent
                    }
                }
                catch (Exception ex) { CatLog.Event("voix", "liste Alt + Tab : " + ErrLog.Say(ex)); } finally { Volatile.Write(ref listEnd, Environment.TickCount); Interlocked.Exchange(ref listing, 0); }
            });
        }

        // Un ordre parlé est en cours : c'est lui qui dira le résultat. À la fin, ce que le poste a maintenant n'est plus une nouveauté.
        public static bool Quiet; public static void Resume() { Quiet = false; Rebase(); }
        // ce que le poste a maintenant est connu de l'opérateur : seule la suite sera annoncée
        public static void Rebase() { Rig r = rig; if (r != null && live && r.Def != null) { Base(r); Big(Environment.TickCount); } }
        static bool Is(Rig r, string radio) { return r != null && r.Def != null && (radio == r.Def.Name || radio == r.Def.Key); }
        static void Alarm(string radio, string text)
        {
            if (!Voice.On || !Wants("alerte")) return; Rig a = active(); string who = ""; bool mine = Is(a, radio); if (mine && Wants("liaison") && (text.StartsWith("Perte de liaison") || text.StartsWith("Liaison impossible"))) return;      // déjà dit par le suivi de la liaison
            if (!mine) foreach (Rig r in all()) if (Is(r, radio)) { who = VoiceText.RadioName(r.Def) + ". "; break; }
            Voice.Say("Attention. " + who + VoiceText.Message(text) + ".", Voice.Alert, "a:" + radio + text.Substring(0, Math.Min(12, text.Length)));      // de deux alertes de même nature qui attendent, seule la dernière est dite
        }

        // message affiché en haut de la fenêtre principale sans passer par les alertes (délai d'émission dépassé…)
        public static void Tell(string text) { if (Voice.On && Wants("alerte")) Voice.Say("Attention. " + VoiceText.Message(text) + ".", Voice.Alert, null); }
        // avertissement permanent de la ligne d'état (« le poste répond ID… ») : dit une fois par connexion
        static string warned;
        public static void Warn(string text) { if (text == warned) return; warned = text; if (Voice.On && Wants("alerte")) Voice.Say(VoiceText.Message(text) + ".", Voice.Alert, "id"); }

        // Le poste émet, ou son VOX écoute le micro : la voix du haut-parleur partirait sur l'air. Tous les postes connectés comptent, pas seulement celui affiché.
        public static bool OnAir(Rig r)
        {
            if (r == null || r.Def == null || !r.Live) return false; if (r.Tx || r.PttByButton) return true;
            Ctl v = r.Def.Find("vox"); return v != null && v.K == Kind.Toggle && r.IsOn(v) && (r.VoxSrc ?? r.Get("voxsrc")) != "1";      // source « data » du VOX : le micro n'est pas écouté
        }
        static void Air() { bool a = false; if (all != null) foreach (Rig r in all()) if (OnAir(r)) { a = true; break; } Voice.OnAir = a; }

        static void Forget() { rig = null; up = live = ready = tx = txSaid = linked = bigSet = false; said.Clear(); last.Clear(); told.Clear(); moved.Clear(); flips.Clear(); sig.Clear(); tops.Clear(); rosTx = -1; ver = -1; freq = freqSaid = 0; vfo = mode = modeSaid = split = null; status = ""; }
        static bool Since(int t, int now, int ms) { return unchecked(now - t) >= ms; }
        static void Big(int now) { bigAt = now; bigSet = true; }
        static bool Near(int now) { return bigSet && !Since(bigAt, now, Around); }
        static void Say(string kind, string text) { if (Wants(kind)) Voice.Say(text, Voice.Info, kind); }

        // réglages suivis par « Autres réglages » ; ceux qui ont leur propre annonce et ceux de l'affichage (bandscope, luminosité) n'y sont pas
        public static bool Followed(Ctl c)
        {
            if (c.Hidden || c.Removed || c.Ghost || c.TxOnly || c.Share.Length > 0 || string.IsNullOrEmpty(c.Id)) return false; if (c.K != Kind.Toggle && c.K != Kind.Knob && c.K != Kind.Choice && c.K != Kind.Slide) return false;
            foreach (string s in NotIds) if (c.Id == s) return false; foreach (string s in NotStarts) if (c.Id.StartsWith(s, StringComparison.Ordinal)) return false; return true;
        }
        static readonly string[] NotIds = { "ptt", "mox", "tune", "tu", "txtest", "vs", "fr", "ft", "split", "band", "md0", "meter" }, NotStarts = { "scp", "scope", "dim", "jump", "mrec", "mtov", "sl_", "dk_", "sb_" };
        // Suivi dix fois par seconde dans le fil de l'affichage : le nom du poste et la liste des réglages suivis sont calculés une fois, un tour ne fait que comparer (quelques microsecondes).
        static RadioDef nameDef; static string nameText; static readonly List<Ctl> watch = new List<Ctl>();
        static string NameOf(RadioDef d) { if (d != nameDef) { nameDef = d; nameText = VoiceText.RadioName(d); } return nameText; }
        // point de départ : ce que le poste a maintenant n'est pas une nouveauté
        static void Known(Rig r) { ready = true; said.Clear(); last.Clear(); told.Clear(); moved.Clear(); watch.Clear(); ver = r.Version; foreach (Ctl c in r.Def.C) if (Followed(c)) { watch.Add(c); string v = r.Get(c.Id); if (v != null) said[c.Id] = v; } }
        static void Base(Rig r)
        {
            sig.Clear(); ready = false;
            Ctl f = VoiceText.FreqCtl(r); freq = freqSaid = f != null ? r.GetL(f.Id) : 0; vfo = r.TuneVfo; mode = modeSaid = VoiceText.Mode(r); split = r.Get("split"); tx = txSaid = r.Tx; bigSet = false;
        }

        public static void Tick(Rig r, int now)
        {
            if (r == null || r.Def == null) return; string name = NameOf(r.Def);
            bool on = r.Live && r.Connected;
            if (r != rig)
            {   // autre poste affiché : son nom, et où il en est
                bool first = rig == null; Forget(); rig = r; status = r.Status ?? ""; if (!first && !on) Say("liaison", name + " déconnecté."); if (!first && on) { up = linked = true; Say("liaison", name + "."); }
            }
            if (!on)
            {
                string st = r.Status ?? ""; bool was = up; up = live = false; warned = null;
                if (was) { bool lost = r.Link != null || (r.Ic != null && r.Ic.Link != null); if (!lost) linked = false; if (Wants("liaison")) Voice.Say(lost ? "Attention. " + name + ", liaison perdue." : name + " déconnecté.", lost ? Voice.Alert : Voice.Info, "liaison"); }
                else if (st != status && (st.StartsWith("Échec") || st.StartsWith("Aucune réponse"))) Say("liaison", VoiceText.Message(st) + ".");      // connexion qui n'aboutit pas : la raison affichée est dite une fois
                status = st; return;
            }
            if (!up) { up = true; Say("liaison", name + (linked ? ", liaison rétablie." : " connecté.")); linked = true; }
            if (!live)
            {   // première lecture du poste (jusqu'à 15 s) : la fréquence et le mode sont dits dès qu'ils sont lus, les autres réglages attendent la fin (ils montrent encore la session précédente)
                Ctl f0 = VoiceText.FreqCtl(r); if (r.Loading && (f0 == null || r.GetL(f0.Id) <= 0 || VoiceText.Mode(r) == null)) return; live = true; Base(r); if (freq > 0 && Wants("liaison")) Voice.Say(VoiceText.Freq(freq) + (mode != null ? ", " + mode : "") + ".", Voice.Info, "freq"); return;
            }
            Transmit(r, now); Meters(r, now); if (tx) return;      // pendant l'émission, les valeurs lues bougent d'elles-mêmes (split, puissance de sécurité…)

            // ---- VFO et split
            string vf = r.TuneVfo; if (vf != vfo) { bool known = vfo != null && vf != null; vfo = vf; if (known) { Big(now); Ctl a = VoiceText.FreqCtl(r); freq = freqSaid = a != null ? r.GetL(a.Id) : 0; if (Wants("vfo")) Voice.Say(Vfo(r) + (freq > 0 ? ", " + VoiceText.Freq(freq) : ""), Voice.Info, "freq"); } }
            string sp = r.Get("split"); if (sp != split) { Ctl sc = r.Def.Find("split"); if (split != null && sp != null && sc != null && sc.K == Kind.Toggle && !Near(now)) Say("vfo", "split " + (sc.IsOn(sp) ? "marche" : "arrêt")); split = sp; }
            // ---- fréquence et bande
            Ctl f = VoiceText.FreqCtl(r); long hz = f != null ? r.GetL(f.Id) : 0; if (hz != freq) { if (VoiceText.Band(hz) != VoiceText.Band(freq)) Big(now); freq = hz; freqAt = now; }
            if (freq != freqSaid && freq > 0 && Since(freqAt, now, StillFreq))
            {
                string b = VoiceText.Band(freq), b0 = VoiceText.Band(freqSaid), t = ""; bool same = b == b0 && freq / 1000000 == freqSaid / 1000000, tiny = r.Ft8Active() && same && Math.Abs(freq - freqSaid) < 3000; freqSaid = freq;      // modes numériques : le logiciel décale la fréquence à chaque émission
                if (b != b0) { Big(now); if (Wants("bande")) t = b.Length > 0 ? b : "hors bande amateur"; } if (Wants("freq")) t += (t.Length > 0 ? ", " : "") + VoiceText.Freq(freq); if (!tiny) Voice.Say(t, Voice.Info, "freq");
            }
            // ---- mode
            string md = VoiceText.Mode(r); if (md != null && md != mode) { mode = md; modeAt = now; Big(now); } if (mode != modeSaid && Since(modeAt, now, StillMode)) { modeSaid = mode; Say("mode", mode); }
            // ---- puissance et autres réglages : dits quand plus rien ne bouge
            if (r.Loading) return; if (!ready) { Known(r); return; }
            if (r.Version != ver) { ver = r.Version; foreach (Ctl c in watch) if (!c.Hidden && !c.Removed) Compare(r, c, now); }
            if (moved.Count == 0) return; foreach (int t in moved.Values) if (!Since(t, now, StillSet)) return;
            List<Ctl> done = new List<Ctl>(); foreach (string id in moved.Keys) { Ctl c = r.Def.Find(id); if (c != null) { said[id] = r.Get(id); done.Add(c); } } moved.Clear();
            Ctl pw = RosGuard.PowerCtl(r); int others = done.Count - (done.Contains(pw) ? 1 : 0); bool recall = Near(now);      // le poste vient de rappeler les réglages du VFO, de la bande ou du mode : rien à dire
            foreach (Ctl c in done) { if (recall || (c != pw && others > 2)) { told.Remove(c.Id); continue; } string t = VoiceText.Setting(r, c), t0; if (t == null || (told.TryGetValue(c.Id, out t0) && t == t0)) continue; told[c.Id] = t; if (Wants(c == pw ? "pwr" : "autres")) Voice.Say(t, Voice.Info, "r:" + c.Id); }      // plus de deux d'un coup : rappel automatique, pas une main sur un bouton
        }
        static bool Same(string v, string o) { int a, b; return v == o || (int.TryParse(v, out a) && int.TryParse(o, out b) && a == b); }      // ordre envoyé « 50 », réponse du poste « 050 »
        static void Compare(Rig r, Ctl c, int now)
        {
            string v = r.Get(c.Id), o, l; if (v == null) return; if (!said.TryGetValue(c.Id, out o)) { said[c.Id] = v; return; } if (Same(v, o)) { moved.Remove(c.Id); return; }
            int a, b; if ((c.K == Kind.Knob || c.K == Kind.Slide) && c.Id != "pwr" && c.Max - c.Min > 60 && int.TryParse(v, out a) && int.TryParse(o, out b) && Math.Abs(a - b) < 2) return;      // un potentiomètre lu sur le poste tremble d'un cran : pas une nouveauté
            last.TryGetValue(c.Id, out l); if (Same(l, v) && moved.ContainsKey(c.Id)) return; if (VoiceText.Value(r, c) == null) return; last[c.Id] = v; moved[c.Id] = now;
        }
        static void Transmit(Rig r, int now)
        {
            bool t = r.Tx; if (t != tx) { tx = t; flips.Add(now); if (t) { txAt = now; rosTx = -1; tops.Clear(); } else { txEnd = now; Big(now); } } while (flips.Count > 0 && Since(flips[0], now, 20000)) flips.RemoveAt(0);
            bool chatter = flips.Count > 6 || r.Ft8Active();      // break-in, VOX nerveux, modes numériques : la voix ne suit pas chaque bascule
            if (tx && !txSaid && Since(txAt, now, 150)) { txSaid = true; if (!chatter) Say("tx", "émission"); }      // au haut-parleur, le micro ouvert reprendrait la voix : Voice ne le dit qu'au casque
            if (!tx && txSaid && Since(txEnd, now, 700)) { txSaid = false; if (!chatter) Say("tx", "réception"); }
        }
        static void Meters(Rig r, int now)
        {
            if (tx) { if (Since(txAt, now, 500)) { rosTx = Math.Max(rosTx, RosGuard.Ratio(r)); Peaks(r); } }      // la première demi-seconde peut encore donner la mesure de l'émission précédente
            else { Ctl s = r.Def.Find("sm"); int v; if (s != null && int.TryParse(r.Get("sm") ?? "", out v)) sig.Add(new int[] { now, v }); }
            while (sig.Count > 0 && Since(sig[0][0], now, 1500)) sig.RemoveAt(0);
        }
        static string Vfo(Rig r) { return "V F O " + (r.TuneVfo == "1" ? "B" : "A"); }

        // ------------------------------------------------------------ arrêt « mesures » de la fenêtre principale (2.48) : le signal reçu, puis ce que les vumètres ont montré de plus fort pendant l'émission en cours ou la dernière ; la tension, de plus bas
        static readonly string[,] Gauges = { { "po", "puissance" }, { "swr", "R O S" }, { "alc", "A L C" }, { "comp", "compression" }, { "idd", "courant" }, { "vdd", "tension" } }; static readonly Dictionary<string, int> tops = new Dictionary<string, int>();
        static void Peaks(Rig r) { for (int i = 0; i < Gauges.GetLength(0); i++) { string id = Gauges[i, 0]; int v, o; if (id != "swr" && int.TryParse(r.Get(id) ?? "", out v) && (!tops.TryGetValue(id, out o) || (id == "vdd" ? v < o : v > o))) tops[id] = v; } }
        public static string Measures()
        {
            Rig r = active != null ? active() : rig; if (!Connected(r)) return null; string s = Signal(r), o = ""; for (int i = 0; i < Gauges.GetLength(0); i++)
            {
                string id = Gauges[i, 0], t = null; int v; Ctl c = r.Def.Find(id); if (id == "swr") t = rosTx > 0 ? VoiceText.Swr(rosTx) : null; else if (c != null && tops.TryGetValue(id, out v)) { Sc k = MeterCal.Scale(r.Def, c); t = VoiceText.Speak(k == null ? (int)Math.Round(Math.Min(v, c.Max) * 100.0 / Math.Max(1, c.Max)) + "%" : id == "alc" && k.Frac(v) >= 1 ? "100%" : k.Text(v)); t = Regex.Replace(Regex.Replace(t, " A$", " ampères"), " V$", " volts"); }
                if (!string.IsNullOrEmpty(t)) o += ", " + Gauges[i, 1] + " " + t;
            }
            return (s != null ? "signal " + s + ", " : "") + (o.Length == 0 ? "pas encore d'émission" : (r.Tx ? "en émission" : "à la dernière émission") + o);
        }

        // ------------------------------------------------------------ touches « Dire… » : commande, libellé, nom dit par l'aide, touche proposée
        // F1 à F4 ne sont pas proposées : dans la fenêtre de l'IC-7760 elles envoient les messages CW. F5 à F8 et F9 à F12 forment deux groupes de quatre, faciles à trouver au toucher.
        public static readonly string[,] Reads = {
            { "v-freq", "Dire la fréquence", "fréquence" }, { "v-mode", "Dire le mode et le filtre", "mode et filtre" }, { "v-pwr", "Dire la puissance", "puissance" }, { "v-ros", "Dire le ROS", "R O S" },
            { "v-signal", "Dire le signal reçu", "signal" }, { "v-volume", "Dire le volume", "volume" }, { "v-tout", "Dire l'état complet du poste", "état complet" }, { "v-stop", "Faire taire la voix", "silence" },
            { "v-aide", "Dire la liste des touches de la voix", "liste des touches" }, { "v-heure", "Dire l'heure UTC", "heure" }, { "v-casque", "Écoute au casque : oui / non", "écoute au casque, oui ou non" }, { "v-repete", "Répéter la dernière phrase", "répéter" } };
        static readonly Keys[] Proposed = { Keys.F5, Keys.F6, Keys.F7, Keys.F8, Keys.F9, Keys.F10, Keys.F11, Keys.F12, Keys.Shift | Keys.F5, Keys.Shift | Keys.F6, Keys.Shift | Keys.F7, Keys.Shift | Keys.F11 };
        public const Keys ToggleKey = Keys.Control | Keys.Shift | Keys.V;      // seule combinaison fournie d'office : sans elle, il faudrait voir l'écran pour mettre la voix en marche

        // touche tapée dans la fenêtre principale, ou dans une autre (w) : vrai si la voix l'a prise
        public static bool Key(Keys k, bool repeat, FormFace w = null)
        {
            if (k == ToggleKey) { Rig r = active != null ? active() : null; if (Shortcuts.Find(k, r != null ? r.Def : null) != null) return false; if (!repeat) Toggle(); return true; }      // combinaison que l'opérateur avait déjà donnée à autre chose : elle garde son rôle
            if (!Voice.On) return false;
            string id = Shortcuts.Find(k, null); if (id == null || !id.StartsWith("v-") || id == VoiceCmd.KeyId) return false; if (repeat) return true; if (w != null && id == "v-tout") { Air(); Voice.Say(w.All(), Voice.Ask, null, w.Odd); } else Read(id); return true;      // « état complet » : celui de la fenêtre où l'on est
        }
        public static void Toggle()
        {
            Air(); if (Voice.On) { TurnOff(); return; } TurnOn(); Rig r = active != null ? active() : null;
            Voice.Say("Voix activée. " + (KeyOf("v-aide").Length > 0 ? KeyOf("v-aide") + ", liste des touches. " : "") + (Connected(r) ? "" : "Aucun poste connecté."), Voice.Ask, null);
        }
        public static void TurnOff() { Voice.Stop(); Cfg.SetBool("voix.on", false); Cfg.Save(); Voice.Say("Voix coupée.", Voice.Ask, null); }
        public static void TurnOn() { VoiceLang.Keep(); Cfg.SetBool("voix.on", true); if (!Cfg.GetBool("voix.touches", false)) { ProposeKeys(); Cfg.SetBool("voix.touches", true); } Cfg.Save(); }
        // pose les touches proposées : seulement sur les commandes sans touche, jamais à la place d'une combinaison déjà prise ; rend le nombre de touches posées
        public static int ProposeKeys()
        {
            int n = 0; for (int i = 0; i < Proposed.Length; i++) { if (Shortcuts.Get(null, Reads[i, 0]) != Keys.None || Taken(Proposed[i])) continue; Shortcuts.Set(null, Reads[i, 0], Proposed[i]); n++; } return n;
        }
        static bool Taken(Keys k) { string v = ((int)k).ToString(); foreach (KeyValuePair<string, string> kv in Cfg.WithPrefix("sc.")) if (kv.Value == v) return true; return false; }      // tous les postes : leurs raccourcis sont rangés poste par poste
        static string KeyOf(string id) { return Regex.Replace(Shortcuts.Name(Shortcuts.Get(null, id)).Replace("Ctrl", "contrôle").Replace("Shift", "majuscule").Replace("Maj", "majuscule").Replace("+", " "), @"\bF(\d+)\b", "F $1"); }
        // « F5  fréquence » : liste montrée dans Paramètres > Voix
        public static string KeyList() { string s = ""; for (int i = 0; i < Reads.GetLength(0); i++) { string k = Shortcuts.Name(Shortcuts.Get(null, Reads[i, 0])).Replace("Shift", "Maj"); s += (i == 0 ? "" : i % 2 == 0 ? "\n" : "\t") + (k.Length > 0 ? k : "(aucune)") + " : " + Reads[i, 2].Replace("R O S", "ROS"); } return s; }
        static bool Connected(Rig r) { return r != null && r.Def != null && r.Live && r.Connected; }

        public static void Read(string id)
        {
            Air(); if (id == "v-stop") { Voice.Stop(); return; } string t; try { t = Answer(id); } catch (Exception ex) { CatLog.Event("voix", id + " : " + ex.Message); t = "Valeur illisible."; } Voice.Say(t, Voice.Ask, null);
        }
        // une phrase que la voix enregistrée n'a pas encore : laissée de côté, sinon toute l'aide serait dite par la voix de Windows
        static string Known(string s) { return Voice.Lacks(new string[] { s }) ? "" : s; }
        public static string Answer(string id)
        {
            switch (id)
            {
                case "v-heure": { DateTime u = DateTime.UtcNow; return u.Hour + (u.Hour < 2 ? " heure " : " heures ") + (u.Minute > 0 ? u.Minute.ToString() : "") + ", U T C."; }
                case "v-repete": return Voice.Last.Length > 0 ? Voice.Last : "Rien à répéter.";
                case "v-casque": { bool c = !Voice.Headset; Cfg.SetBool("voix.casque", c); Cfg.Save(); return c ? "Écoute au casque : la voix parle aussi pendant l'émission." : "Écoute au haut-parleur : la voix se tait pendant l'émission et quand le vox écoute le micro."; }
                case "v-aide": { string s = ""; for (int i = 0; i < Reads.GetLength(0); i++) if (KeyOf(Reads[i, 0]).Length > 0) s += KeyOf(Reads[i, 0]) + ", " + Reads[i, 2] + ". "; if (VoiceCmd.On && KeyOf(VoiceCmd.KeyId).Length > 0) s += KeyOf(VoiceCmd.KeyId) + " à tenir, ordre parlé. "; return s + "Tabulation, touche suivante. Juste au-dessus, touche précédente. Plus ou moins, régler la touche choisie. Touche menu, menu ou verrouillage. " + (KeyOf("v-tout").Length > 0 ? Known("Dans une autre fenêtre, " + KeyOf("v-tout") + " la lit en entier. ") : "") + "Contrôle majuscule V, voix marche ou arrêt."; }
            }
            Rig r = active != null ? active() : rig; if (!Connected(r)) return "Aucun poste connecté."; RadioDef d = r.Def; if (r.Loading && (!live || (id != "v-freq" && id != "v-mode"))) return "Lecture du poste en cours.";
            switch (id)
            {
                case "v-freq": { Ctl f = VoiceText.FreqCtl(r); return (d.Find("fb") != null && r.TuneVfo != null ? Vfo(r) + ", " : "") + VoiceText.Freq(f != null ? r.GetL(f.Id) : 0) + "."; }
                case "v-mode": { string w = r.Loading ? null : Filter(r); return (VoiceText.Mode(r) ?? "mode inconnu") + (w != null ? ", " + w : "") + "."; }
                case "v-band": { Ctl f = VoiceText.FreqCtl(r); string b = VoiceText.Band(f != null ? r.GetL(f.Id) : 0); return (b.Length > 0 ? b : "Hors bande amateur") + "."; }
                case "v-vfo": { Ctl sc = d.Find("split"); return (d.Find("fb") != null && r.TuneVfo != null ? Vfo(r) : "Un seul V F O") + (sc != null && sc.K == Kind.Toggle && r.IsOn(sc) ? ", split marche" : "") + "."; }
                case "v-pwr": return Setting(r, RosGuard.PowerCtl(r), "Puissance", "la puissance");
                case "v-volume": return Setting(r, d.Find("af"), "Volume", "le volume");
                case "v-signal": { string t = Signal(r); return t != null ? "Signal " + t + "." : r.Tx ? "Poste en émission." : "Ce poste ne donne pas le signal."; }
                case "v-ros": { if (d.Find("swr") == null) return "Ce poste ne donne pas le R O S."; double q = RosGuard.Ratio(r); return r.Tx && q > 0 ? "R O S " + VoiceText.Swr(q) + "." : rosTx > 0 ? "R O S " + VoiceText.Swr(rosTx) + " à la dernière émission." : "R O S, pas encore d'émission."; }
                case "v-tout":
                    {
                        string s = VoiceText.RadioName(d) + ". " + (r.Tx ? "En émission. " : "") + Answer("v-freq") + " " + Answer("v-mode"); Ctl sc = d.Find("split"), pw = RosGuard.PowerCtl(r), af = d.Find("af"); if (sc != null && sc.K == Kind.Toggle && r.IsOn(sc)) s += " Split marche.";
                        if (pw != null && VoiceText.Value(r, pw) != null) s += " " + Answer("v-pwr"); if (af != null && VoiceText.Value(r, af) != null) s += " " + Answer("v-volume"); if (Signal(r) != null) s += " " + Answer("v-signal"); string am = AmpVoice.Brief(d.Key, true); if (am != null) s += " Ampli, " + am + "."; return s;
                    }
            }
            return "Commande inconnue.";
        }
        static string Setting(Rig r, Ctl c, string name, string what) { string t = c != null ? VoiceText.Value(r, c) : null; return string.IsNullOrEmpty(t) ? "Ce poste ne donne pas " + what + "." : name + " " + t + "."; }
        static string Filter(Rig r)
        {
            foreach (string id in new string[] { "width", "fwid", "fil", "bw", "nar" }) { Ctl c = r.Def.Find(id); if (c == null || c.Hidden || c.Removed) continue; string t = VoiceText.Value(r, c); if (string.IsNullOrEmpty(t)) continue; if (id == "nar") return c.IsOn(r.Get(id)) ? "filtre étroit" : null; if (c.K == Kind.Knob && Regex.IsMatch(t, @"^\d+$")) t = "position " + t + " sur " + c.Max; return t.StartsWith("filtre") ? t : "filtre " + t; }      // poste qui ne donne qu'un numéro : où il se trouve sur la course du bouton
            return null;
        }
        // le signal bouge sans cesse : la plus forte valeur de la dernière seconde et demie
        static string Signal(Rig r)
        {
            Ctl c = r.Def.Find("sm"); if (c == null || r.Tx) return null; int top = -1; foreach (int[] p in sig) top = Math.Max(top, p[1]); if (top < 0 && !int.TryParse(r.Get("sm") ?? "", out top)) return null;
            double q = top / (double)(c.Max > 0 ? c.Max : 255); int db = (int)Math.Round((q - 0.5) / 0.5 * 12) * 5; return q <= 0.5 ? "S " + (int)Math.Round(q / 0.5 * 9) : db > 0 ? "S 9 plus " + db + " décibels" : "S 9";      // de 5 en 5 dB : l'aiguille bouge sans cesse
        }
        public static void TestReset(Func<Rig> act, Func<List<Rig>> rigs) { Forget(); AmpVoice.Forget(); active = act; all = rigs; }      // essais automatiques
        public static void TestList(Control w) { win = w; List(); } public static bool TestListing { get { return Volatile.Read(ref listing) != 0; } }
        public static void TestAir() { Air(); }
        public static void TestAlarm(string radio, string text) { Alarm(radio, text); }
    }
}
