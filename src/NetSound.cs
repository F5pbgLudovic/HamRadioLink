using System;
using System.Collections.Generic;
using System.Threading;

namespace HamRadioLink
{
    // Son d'un poste relié par le réseau (IC-7760, TS-890S) : le son reçu est joué sur la sortie d'écoute du PC, et le micro du PC est envoyé au poste pendant l'émission.
    // Les cartes son sont celles de Paramètres > Cartes son. Un réglage changé est pris tout de suite, sans refaire la liaison.
    public sealed class NetSound
    {
        static readonly Dictionary<string, NetSound> live = new Dictionary<string, NetSound>();
        public static NetSound Of(string key) { NetSound n; lock (live) return key != null && live.TryGetValue(key, out n) ? n : null; }
        public static void ApplyAll() { NetSound[] all; lock (live) { all = new NetSound[live.Count]; live.Values.CopyTo(all, 0); } foreach (NetSound n in all) n.Apply(); }

        public Func<bool> IsTx;                          // le poste émet ?
        public Func<int> Gap;                            // plus long silence récent du réseau (ms)
        public Func<float> Volume;                       // volume de l'écoute (0 à 1)
        public Func<string> Input;                       // d'où le poste prend sa modulation, en clair (« ATTENTION… » si ce n'est pas du réseau) ; vide : pas encore lu
        public bool Default; public int Gain0 = 50;      // écoute et micro en service d'office ? niveau du micro d'origine (%)
        readonly string key, label, pre; readonly int rate, frame; readonly Action<short[]> send; readonly object lk = new object();
        RigMonitor mon, mic; bool ended; int packets, sent; readonly Recent said = new Recent(500);
        short[] f; int k, tail, from; double t, acc; float last, top; bool on, warned; int told = Environment.TickCount - 5000, untold;
        readonly object mix = new object(); volatile TuneTone tone; int since; bool held;      // mix : un seul à la fois, le micro ou la tonalité du TUNE, remplit le paquet en cours ; since : début de l'émission

        // pre : début du nom des réglages (pre.audio, pre.txaudio, pre.txgain) ; frame : échantillons d'un envoi (20 ms)
        public NetSound(string key, string label, string pre, int rate, int frame, Action<short[]> send) { this.key = key; this.label = label; this.pre = pre; this.rate = rate; this.frame = frame; this.send = send; f = new short[frame]; lock (live) live[key] = this; Calm(); }
        // pendant qu'un son passe, le ménage de la mémoire se fait par petits bouts : fait d'un coup, il arrête tout le programme, son compris
        static void Calm() { bool any; lock (live) any = live.Count > 0; try { System.Runtime.GCSettings.LatencyMode = any ? System.Runtime.GCLatencyMode.SustainedLowLatency : System.Runtime.GCLatencyMode.Interactive; } catch { } }
        public bool RxOn { get { return Cfg.GetBool(pre + ".audio", Default); } set { Cfg.SetBool(pre + ".audio", value); SoundCards.Changed(); } }
        public bool TxOn { get { return Cfg.GetBool(pre + ".txaudio", Default); } set { Cfg.SetBool(pre + ".txaudio", value); SoundCards.Changed(); } }
        public bool Hears { get { return mon != null; } }
        public bool Talks { get { return mic != null; } }
        // la modulation du poste vient d'ailleurs, il l'a dit
        public bool Deaf { get { return From().StartsWith("ATTENTION"); } }
        // l'écoute et le micro passent par le même câble virtuel : pendant l'émission, le poste s'entendrait lui-même
        bool OneCable { get { RigMonitor m = mon; return m != null && mic != null && SoundCards.SameCable(SoundCards.MicName, m.OutputName ?? SoundCards.OutName); } }
        void Mute(bool tx) { RigMonitor m = mon; if (m == null) return; bool cut = tx && (RxAudio.TxCut(key) || OneCable); if (m.TxMute != cut) m.TxMute = cut; }
        public int Sent { get { return sent; } }
        public int Packets { get { return packets; } }
        public int Lag { get { RigMonitor m = mon; return m == null ? 0 : m.Late.Max; } }      // retard récent du fil du son (ms)
        public int Cuts { get { RigMonitor m = mon; SoundReserve r = m == null ? null : m.Reserve; return r == null ? 0 : r.Cuts; } }

        public void Apply()
        {
            lock (lk)
            {
                if (ended) return; string o = SoundCards.OutId, m = SoundCards.MicId; bool rx = RxOn, tx = TxOn && m.Length > 0;
                if (mon != null && (!rx || mon.OutputId != o)) { mon.Stop(); mon = null; }
                if (mic != null && (!tx || mic.CaptureId != m)) { mic.Stop(); mic = null; }
                if (rx && mon == null)
                {
                    RigMonitor r = RigMonitor.Net(o, rate, SoundCards.Ahead, label + " : son du poste"); r.Problem += delegate(string e) { Tell("écoute du poste", e); }; r.Cut += delegate(int ms) { OnCut(r, ms); }; mon = r;
                }
                if (tx && mic == null)
                {
                    from = 0; RigMonitor r = RigMonitor.Ear(m, label + " : micro", OnMic); r.Problem += delegate(string e) { Tell("micro vers le poste", e); }; mic = r;
                }
                if (mon != null) { mon.Ahead = SoundCards.Ahead; mon.Boost = RxAudio.AmpOf(key); if (Volume != null) mon.Gain = Volume(); }
            }
        }
        public void Stop()
        {
            lock (lk) { ended = true; if (mic != null) mic.Stop(); if (mon != null) mon.Stop(); mic = mon = null; }
            lock (live) { NetSound n; if (live.TryGetValue(key, out n) && n == this) live.Remove(key); } Calm();
        }
        public void SetVolume(float g) { RigMonitor m = mon; if (m != null) m.Gain = Math.Max(0f, Math.Min(1f, g)); }
        void Tell(string what, string e) { if (e == null) return; CatLog.Event(key, what + " : carte son indisponible : " + e); AlertLog.Add(key, "Carte son indisponible (" + what + ") : " + e); }

        // un paquet de son du poste, dans l'ordre
        public void Heard(short[] s)
        {
            packets++; RigMonitor m = mon; if (m == null) return; Mute(IsTx()); m.Feed(s);
        }
        // coupure de l'écoute : notée dans le journal (une fois toutes les 5 s au plus), avec sa cause
        void OnCut(RigMonitor m, int ms)
        {
            if (Environment.TickCount - told < 5000) { untold++; return; }
            told = Environment.TickCount; int late = m.Late.Max, gap = Gap == null ? 0 : Gap(); SoundReserve r = m.Reserve;
            CatLog.Event(key, "son reçu : coupure de " + ms + " ms ; " + (late > 60 && late * 2 > gap ? "l'ordinateur était occupé (" + late + " ms)" : "rien reçu du réseau pendant " + gap + " ms") + (untold > 0 ? " ; " + untold + " autres depuis la précédente note" : "") + (r != null ? " ; avance portée à " + r.Goal + " ms" : "")); untold = 0;
        }

        // le poste émet-il ? Le son part seulement pendant l'émission, puis une demi-seconde de silence : la fin d'un message ne reste pas dans le poste jusqu'au suivant
        void Gate()
        {
            bool tx = IsTx();
            if (tx && !on) { since = Environment.TickCount; if (tail == 0) k = 0; if (!warned && Deaf) { warned = true; CatLog.Event(key, From()); } }
            if (tx) tail = rate / 2 / frame; on = tx; Mute(tx);
        }
        // micro du PC, mis à la fréquence du poste
        void OnMic(float[] s, int n, int r)
        {
            lock (mix)
            {
                if (tone == null) { Gate(); held = on && OneCable && Environment.TickCount - since < 200; }      // un seul câble : ce qui restait de l'écoute ne part pas
                if (r != from) { from = r; t = acc = 0; if (tone == null) k = 0; } double step = r / (double)rate; float g = Cfg.GetInt(pre + ".txgain", Gain0) / 100f; top = 0;
                for (int i = 0; i < n; i++)
                {
                    float x = s[i] * g;
                    if (step <= 1) { while (t < 1) { Say(last + (x - last) * t); t += step; } t -= 1; last = x; }
                    else if (t + 1 < step) { acc += x; t += 1; }
                    else { double part = step - t; Say((acc + x * part) / step); t = 1 - part; acc = x * t; }      // moyenne des échantillons couverts : l'aigu que le poste ne peut pas porter ne se replie pas dans la voix
                }
                said.Add((int)(Math.Min(1f, top) * 100 + 0.5f));
            }
        }
        void Say(double v) { float a = (float)Math.Abs(v); if (a > top) top = a; if (tone == null) Put(held ? 0 : v); }
        void Put(double v)
        {
            if (!on && tail == 0) return; f[k++] = on ? (short)(Math.Max(-1, Math.Min(1, v)) * 32767) : (short)0; if (k < frame) return;
            k = 0; if (!on) tail--; short[] o = f; f = new short[frame]; sent++; send(o);
        }
        // Tonalité du TUNE : elle part à la place du micro, qui n'a pas besoin d'être choisi. Appelé par le fil de la tonalité ; l'horloge du PC donne la cadence.
        // Après la descente, du silence jusqu'à la fin de l'émission (1 s au plus) : le micro n'est pas ouvert entre la tonalité et le retour en réception.
        internal void Sing(TuneTone w)
        {
            System.Diagnostics.Stopwatch c = System.Diagnostics.Stopwatch.StartNew(); long done = 0, end = 0; double phase = 0, ramp = 0, turn = 2 * Math.PI * w.Freq / rate, edge = 100.0 / rate; lock (mix) tone = w;
            try
            {
                while (!ended)
                {
                    Thread.Sleep(5); long due = c.ElapsedTicks * rate / System.Diagnostics.Stopwatch.Frequency; if (due - done > rate / 5) done = due - rate / 100;      // ordinateur occupé : le retard n'est pas rattrapé d'un coup
                    lock (mix)
                    {
                        if (tone != w) return; Gate(); bool down = w.Ending; float level = Math.Max(0f, Math.Min(1f, w.Level)); if (on) w.FramesPlayed += due - done;
                        for (; done < due; done++) { ramp = on ? Math.Max(0, Math.Min(1, ramp + (down ? -edge : edge))) : 0; Put(Math.Sin(phase) * ramp * level); phase = (phase + turn) % (2 * Math.PI); }
                        if (!down || ramp > 0) continue; if (!w.Silent) { w.Silent = true; end = c.ElapsedMilliseconds; }
                        if (on ? c.ElapsedMilliseconds - end > 1000 : tail == 0 || mic != null) return;      // la demi-seconde de silence qui suit l'émission : le micro s'en charge s'il est en service
                    }
                }
            }
            finally { lock (mix) if (tone == w) tone = null; }
        }

        string From() { try { return Input == null ? "" : Input(); } catch { return ""; } }

        // ce qui se passe maintenant, en clair (Paramètres > Cartes son)
        public string Describe()
        {
            RigMonitor o = mon, m = mic; SoundReserve r = o == null ? null : o.Reserve; bool tx = false; try { tx = IsTx(); } catch { }
            string a = o == null ? "arrêtée (case décochée)." : o.Fault.Length > 0 ? "la sortie choisie ne marche pas (" + o.Fault + ")." : packets == 0 ? "aucun son ne vient du poste." : "son reçu, niveau " + o.Level.Max + " %" + (r == null ? "" : ", " + r.Level + " ms d'avance, " + (r.Cuts == 0 ? "aucune coupure" : r.Cuts == 1 ? "1 coupure" : r.Cuts + " coupures")) + ", joué sur « " + (o.OutputName ?? SoundCards.OutName) + " ».";
            string b = tone != null ? "mis de côté, la tonalité du TUNE part à sa place." : !TxOn ? "pas envoyé (case décochée)." : SoundCards.MicId.Length == 0 ? "AUCUN CHOISI, rien ne partira en émission." : m == null ? "arrêté." : m.Fault.Length > 0 ? "le micro choisi ne marche pas (" + m.Fault + ")." : "niveau " + said.Max + " %, " + (tx ? "ENVOYÉ au poste." : "prêt ; il part seulement pendant l'émission.");
            string c = m == null && tone == null ? "" : From(); return "Écoute : " + a + "\nMicro : " + b + (c.Length > 0 ? "\n" + c : "") + SoundCards.More(key, o, OneCable);
        }
        // pour le log de dépannage
        public string Report()
        {
            RigMonitor o = mon, m = mic; SoundReserve r = o == null ? null : o.Reserve;
            return Describe().Replace("\n", "\r\n") + "\r\n" + label + " : " + rate + " Hz, " + packets + " paquets reçus, plus long silence du réseau " + (Gap == null ? 0 : Gap()) + " ms ; " + (r == null ? "pas de réserve" : "avance demandée " + r.Want + " ms, en service " + r.Goal + " ms, " + r.Cuts + " coupures (la dernière de " + r.Silence + " ms), " + r.Stops + " arrêts de plus d'une seconde, " + r.Skips + " sauts, fil du son en retard de " + o.Late.Top + " ms au plus")
                + " ; micro : " + sent + " paquets envoyés" + (m == null ? "" : ", pris sur « " + (m.CardName ?? "?") + " », fil du micro en retard de " + m.Late.Top + " ms au plus");
        }
    }

    // Cartes son du PC : tout se choisit dans Paramètres > Cartes son ; les menus du clic droit (PTT, AF) montrent et changent les mêmes réglages.
    public static class SoundCards
    {
        public static string MicId { get { return Cfg.Get("micro.id", ""); } }
        public static string MicName { get { return Cfg.Get("micro.nom", ""); } }
        public static string OutId { get { string s = Cfg.Get("ecoute.id", ""); return s.Length > 0 ? s : null; } }      // null : sortie par défaut de Windows
        public static string OutName { get { return OutId == null ? "sortie par défaut de Windows" : Cfg.Get("ecoute.nom", ""); } }
        public static int Ahead { get { return Math.Max(50, Math.Min(500, Cfg.GetInt("lan.reserve", 150))); } }      // son gardé d'avance contre les retards du réseau (ms)
        public static Action OpenPage;                   // ouvre Paramètres > Cartes son (fenêtre principale)

        // un choix vient de changer : l'écoute, le micro et la liaison réseau le prennent tout de suite
        public static void Changed() { Cfg.Save(); RxAudio.StartAll(); MicRoute.Update(); NetSound.ApplyAll(); IcomLanAudio.Handover(); }
        public static void Pick(string id, string name, string idKey, string nameKey) { Cfg.Set(idKey, id); Cfg.Set(nameKey, name); CatLog.Event("cartes son", idKey + " : « " + (name.Length > 0 ? name : "aucune ou par défaut") + " »"); Changed(); }

        // écouter le poste sur le PC, envoyer le micro du PC : chaque liaison (réseau, carte son) garde ses deux réglages ; ici, ceux de la liaison en service
        public static bool Hears(string key) { NetSound n = NetSound.Of(key); return n != null ? n.RxOn : RxAudio.On(key); }
        public static bool Talks(string key) { NetSound n = NetSound.Of(key); return n != null ? n.TxOn : MicRoute.On; }
        public static void Hear(string key, bool on) { NetSound n = NetSound.Of(key); if (n != null) n.RxOn = on; else RxAudio.Put(key, on); }
        public static void Talk(string key, bool on) { NetSound n = NetSound.Of(key); if (n != null) n.TxOn = on; else MicRoute.Put(on); }

        // ce qui est en service pour ce poste, en clair
        public static string Now(string key)
        {
            NetSound n = NetSound.Of(key); if (n != null) return "Le son passe par le réseau.\n" + n.Describe();
            if (key == "ic7760" && IcomLanAudio.NoSound) return "Liaison par le réseau, mais le poste n'a pas ouvert son flux audio : pas de son. Déconnectez puis reconnectez.";
            RigMonitor o = RxAudio.Of(key); const string Ring = " la carte son du poste sont les deux bouts du même câble virtuel, le son tournerait en rond.";
            return "Le son passe par la carte son du poste.\nÉcoute : " + (!RxAudio.On(key) ? "arrêtée (case décochée)." : RxAudio.CardId(key).Length == 0 ? "la carte son du poste n'est pas choisie." : RxAudio.Ring(key) ? "ATTENTION, arrêtée : la sortie pour l'écoute et" + Ring : o == null ? "arrêtée." : o.Fault.Length > 0 ? "la carte son du poste ne marche pas (" + o.Fault + ")." : "son reçu, niveau " + o.Level.Max + " %, joué sur « " + (o.OutputName ?? OutName) + " ».")
                + "\nMicro : " + (!MicRoute.On ? "pas envoyé (case décochée)." : MicId.Length == 0 ? "AUCUN CHOISI, rien ne partira en émission." : MicRoute.CardFor(key).Length == 0 ? "la carte son du poste n'est pas choisie, rien ne partira en émission." : MicRoute.Ring ? "ATTENTION, arrêté : le micro et" + Ring : MicRoute.Fault.Length > 0 ? "le micro ou la carte son du poste ne marche pas (" + MicRoute.Fault + ")." : MicRoute.Sending ? "ENVOYÉ au poste." : "prêt ; il part seulement pendant l'émission.") + More(key, o, RxAudio.OneCable(key));
        }
        // ce qu'il est utile de savoir en plus ; o : l'écoute en service
        public static string More(string key, RigMonitor o, bool oneCable)
        {
            return (oneCable ? "\nUn seul câble virtuel pour l'écoute et le micro : l'écoute est coupée pendant l'émission." : "") + (o != null && o.Boost > 1.001f && o.Squash.Max >= 5 ? "\nL'ampli BF de l'écoute (+" + RxAudio.AmpDb(key) + " dB) est trop fort, le son est écrasé : baissez-le (clic droit sur le volume AF)." : "");
        }

        // l'état dit-il que quelque chose empêche le son de passer ?
        public static bool Wrong(string state) { foreach (string s in new string[] { "ATTENTION", "AUCUN CHOISI", "ne marche pas", "aucun son ne vient", "pas de son", "n'est pas choisie", "trop fort" }) if (state.Contains(s)) return true; return false; }

        // pour le log de dépannage : les choix, puis l'état
        public static string Report(string key)
        {
            NetSound n = NetSound.Of(key); return "micro du PC : " + (MicId.Length > 0 ? MicName : "(aucun)") + " ; écoute : " + OutName + " ; carte du poste " + key + " : reçoit « " + RxAudio.CardName(key) + " », envoie « " + MicRoute.CardNameFor(key) + " »\r\n" + (n != null ? n.Report() : Now(key).Replace("\n", "\r\n"));
        }

        // liste des entrées ou des sorties son de Windows, pour les menus du clic droit
        public static System.Windows.Forms.ToolStripMenuItem Menu(string title, bool input, string idKey, string nameKey, string cur, string dflt)
        {
            System.Windows.Forms.ToolStripMenuItem top = new System.Windows.Forms.ToolStripMenuItem(title);
            Action<string, string, string> add = delegate(string text, string id, string name) { System.Windows.Forms.ToolStripMenuItem it = new System.Windows.Forms.ToolStripMenuItem(text); it.Checked = id == cur; it.Click += delegate { Pick(id, name, idKey, nameKey); }; top.DropDownItems.Add(it); };
            if (dflt != null) add(dflt, "", "");
            try { foreach (AudioEndpoints.Endpoint e in AudioEndpoints.All()) if (e.Capture == input) { string name = e.FullName ?? e.Name ?? e.Id; add(name, e.Id, name); } } catch (Exception ex) { CatLog.Event("cartes son", "lecture des cartes son impossible : " + ex.Message); }
            if (top.DropDownItems.Count == 0) top.DropDownItems.Add(new System.Windows.Forms.ToolStripMenuItem(input ? "Aucune entrée son trouvée dans Windows" : "Aucune sortie son trouvée dans Windows") { Enabled = false });
            return top;
        }
        public static void AddPage(System.Windows.Forms.ContextMenuStrip m)
        {
            if (OpenPage == null) return; System.Windows.Forms.ToolStripMenuItem p = new System.Windows.Forms.ToolStripMenuItem("Toutes les cartes son…"); p.Click += delegate { OpenPage(); }; m.Items.Add(p);
        }

        // Câble son virtuel : ce qui sort par un bout (une sortie de Windows) revient par l'autre (une entrée). Les deux bouts ont le même nom de pilote, entre parenthèses ; plusieurs câbles du même pilote sont numérotés (« Line 1 », « Line 2 »).
        public static bool IsCable(string name) { return Cable(name).Length > 0; }
        public static bool SameCable(string a, string b) { string c = Cable(a); return c.Length > 0 && c == Cable(b); }
        static string Cable(string n)
        {
            if (n == null || n.IndexOf("cable", StringComparison.OrdinalIgnoreCase) < 0) return ""; int i = n.LastIndexOf('('), j = n.LastIndexOf(')'); if (i <= 0 || j < i) return "";
            string head = n.Substring(0, i).TrimEnd(); int d = head.Length; while (d > 0 && char.IsDigit(head[d - 1])) d--; return n.Substring(i + 1, j - i - 1) + "#" + head.Substring(d);
        }
        // nom de la sortie d'écoute ; celle de Windows est cherchée, elle peut être un câble elle aussi
        public static string OutReal()
        {
            if (OutId != null) return OutName; try { string id = AudioEndpoints.DefaultOutputId(); foreach (AudioEndpoints.Endpoint e in AudioEndpoints.All()) if (e.Id == id) return e.FullName ?? ""; } catch { } return "";
        }

        // réglages d'avant la 2.49 : les cartes de la liaison réseau avaient leurs propres listes
        public static void Adopt()
        {
            if (MicId.Length == 0 && Cfg.Get("iclan.micid", "").Length > 0) { Cfg.Set("micro.id", Cfg.Get("iclan.micid", "")); Cfg.Set("micro.nom", Cfg.Get("iclan.micname", "")); }
            if (OutId == null && Cfg.Get("iclan.outid", "").Length > 0) { Cfg.Set("ecoute.id", Cfg.Get("iclan.outid", "")); Cfg.Set("ecoute.nom", Cfg.Get("iclan.outname", "")); }
            foreach (string s in new string[] { "iclan.micid", "iclan.micname", "iclan.outid", "iclan.outname", "iclan.le" }) Cfg.Remove(s);
        }
    }
}
