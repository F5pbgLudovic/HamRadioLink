using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace HamRadioLink
{
    // Moteur CAT : envoie les commandes, lit en boucle l'état du poste et le range dans un dictionnaire id -> texte.
    public partial class Rig
    {
        public RadioDef Def; public ILink Link;
        public readonly ConcurrentDictionary<string, string> V = new ConcurrentDictionary<string, string>();
        public volatile int Version; public volatile bool Connected; public string Status = "Déconnecté — choisissez l'interface et le port en haut à droite, puis CONNECTER (le poste virtuel sert de démonstration)"; public string SeenId = "";
        public event Action<string, bool> Log;            // ligne, true = envoyée
        public int Errors;                                // réponses « ?; » reçues
        public string LastError = "";
        public int Gap = 25;                              // pause entre deux commandes (ms)

        readonly object sync = new object();
        readonly Queue<string> outq = new Queue<string>();
        readonly Dictionary<string, string> coal = new Dictionary<string, string>();
        readonly Dictionary<string, long> lastCoal = new Dictionary<string, long>();
        readonly ConcurrentDictionary<string, long> hold = new ConcurrentDictionary<string, long>();      // écrit par plusieurs fils à la fois (clics, logiciels reliés, bouton Contest)
        readonly Dictionary<Ctl, long> next = new Dictionary<Ctl, long>();
        readonly Dictionary<Ctl, int> fails = new Dictionary<Ctl, int>();
        readonly HashSet<Ctl> dead = new HashSet<Ctl>(); readonly Dictionary<Ctl, long> deadAt = new Dictionary<Ctl, long>();
        readonly HashSet<Ctl> got = new HashSet<Ctl>(); volatile bool loaded; long lastSave, lastLoadMsg; int loadTotal, loadDone;
        readonly StringBuilder rx = new StringBuilder();
        readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
        volatile bool sendPoll; volatile Thread th; volatile bool run; Ctl lastRead; long lastSentT, lastRxT, startT; string lastCmd = "";
        static readonly Regex IdRx = new Regex(@"^(?:ID(\d{3,4})|1900([0-9A-F]{2}));$");

        public string Get(string id) { string v; return V.TryGetValue(id, out v) ? v : null; }
        public long GetL(string id) { long n; string v = Get(id); return v != null && long.TryParse(v, System.Globalization.NumberStyles.AllowLeadingSign, System.Globalization.CultureInfo.InvariantCulture, out n) ? n : 0; }
        public bool IsOn(Ctl c) { return c.IsOn(Get(c.Id)); }
                // délai de sécurité TX (comme le PTT de SDRLink) : une émission LANCÉE PAR LA TOUCHE PTT est coupée au bout du délai choisi (clic droit sur PTT ; 0 = désactivé)
        public volatile bool Reiniting;   // liaison en cours de réinitialisation (Bluetooth) : pas de « plus de réponse », rien n'est montré aux logiciels partagés
        // rouvre la liaison avec le poste (port COM) en gardant le partage ouvert ; between = attente ou action entre la fermeture et la réouverture (redémarrage du dongle)
        public bool ReopenLink(Action between, out string err)
        {
            err = null; ILink l = Link; if (l == null || Def == null) { err = "poste non connecté"; return false; }
            Reiniting = true;
            try
            {
                bool mox = MoxOn; if (Tx || PttByButton || mox) { CatLog.Event(Def.Key, "émission arrêtée avant la réouverture du port"); PttByButton = false; WriteOff(l, mox); Thread.Sleep(150); OffAsked(); }      // jamais de port fermé en laissant le poste en émission
                bool ok; ShareLink sl = Links.Share(l);
                if (sl != null) ok = sl.Reopen(between, out err);
                else { l.Close(); if (between != null) between(); else Thread.Sleep(1500); ok = l.Open(out err); }
                if (ok && Link != l) { try { if (offWanted || mox) { WriteOff(l, mox); Thread.Sleep(150); } l.Close(); } catch { } err = "poste déconnecté pendant la réinitialisation"; return false; }      // déconnecté entre-temps : le port n'est pas laissé ouvert
                if (ok) { if (offWanted) WriteOff(l, mox); Raw(Def.IdCmd); if (!string.IsNullOrEmpty(Def.Init)) Raw(Def.Init); }      // arrêt demandé pendant que le port était fermé : il part maintenant
                return ok;
            }
            finally { lastRxT = clock.ElapsedMilliseconds; Reiniting = false; }
        }
        // ---- arrêt de l'émission : il n'est jamais laissé à la seule file des commandes ----
        // Un arrêt demandé reste « attendu » jusqu'à ce que le poste réponde qu'il est en réception. Tant qu'il répond encore « en émission » (ordre perdu : port rouvert, trame abîmée, poste occupé),
        // l'ordre est renvoyé toutes les 2 s ; si la liaison se ferme entre-temps, il est écrit une dernière fois avant la fermeture ; si le poste s'est tu (câble débranché), il part dès qu'il répond de nouveau.
        volatile bool offWanted; long offAt; int offTries; public static int OffEvery = 2000, OffForget = 10000;
        void OffAsked() { offAt = clock.ElapsedMilliseconds; offTries = 0; offWanted = true; }
        void TxAsked(Ctl c, string v) { if (c == null || c.Id != "ptt" || v == null) return; if (v == c.OffSend) OffAsked(); else offWanted = false; }
        internal bool MoxOn { get { Ctl m = Def != null ? Def.Find("mox") : null; return m != null && m.K == Kind.Toggle && IsOn(m); } }
        // écrit l'arrêt (PTT, et MOX s'il est enclenché) directement sur la liaison, deux fois de suite
        void WriteOff(ILink l, bool mox)
        {
            RadioDef d = Def; if (l == null || d == null) return;
            for (int n = 0; n < 2; n++)
                foreach (string id in new string[] { "mox", "ptt" })
                {
                    Ctl c = d.Find(id); if (c == null || c.K != Kind.Toggle || string.IsNullOrEmpty(c.Set) || string.IsNullOrEmpty(c.OffSend) || (id == "mox" && !mox)) continue;
                    try { SendTo(l, Tpl.Fill(c.Set, c.OffSend)); } catch { } Thread.Sleep(Math.Max(20, Gap));
                }
        }
        // arrêt décidé par le programme (délai de sécurité, logiciel ou téléphone disparu, fermeture) : PTT, et MOX s'il est enclenché
        public void StopTx(string why)
        {
            if (Def == null) return; PttByButton = false; Ctl p = Def.Find("ptt"), m = Def.Find("mox");
            try { if (p != null) Set(p, p.OffSend); if (m != null && m.K == Kind.Toggle && IsOn(m)) Set(m, m.OffSend); } catch (Exception ex) { CatLog.Event(Def.Key, "arrêt de l'émission : " + ex.Message); }
            if (why != null) CatLog.Event(Def.Key, "émission coupée : " + why);
        }
        void OffWatch(long now)
        {
            if (!offWanted || Reiniting || !Connected || now - offAt < OffEvery) return;
            Ctl p = Def.Find("ptt"); if (!Tx) { if (now - offAt > OffForget && (p == null || string.IsNullOrEmpty(p.Read) || p.NoPoll || dead.Contains(p))) offWanted = false; return; }      // rien ne dit que le poste émet : on attend sa réponse, sauf s'il ne sait pas la donner
            if (p == null || string.IsNullOrEmpty(p.Set) || (Def.Civ < 0 && Get("ptt") == "2")) { offWanted = false; return; }      // Yaesu : « 2 » = émission lancée sur le poste lui-même (micro), plus par le CAT
            if (++offTries > 15) { offWanted = false; string w = "Le poste émet toujours malgré 15 ordres d'arrêt : arrêtez l'émission sur le poste."; CatLog.Event(Def.Key, w); AlertLog.Add(Def.Name, w); return; }
            OffAgain(now, "le poste émet encore après l'ordre d'arrêt : ordre renvoyé (" + offTries + ")");
        }
        void OffAgain(long now, string why) { Ctl p = Def.Find("ptt"); if (p == null || string.IsNullOrEmpty(p.Set)) return; offAt = now; CatLog.Event(Def.Key, why); Raw(Tpl.Fill(p.Set, p.OffSend)); }
        // ordres déjà donnés (file des commandes, réglages regroupés) : le temps de partir avant que la liaison se ferme
        void Drain(int ms) { int t0 = Environment.TickCount; while (unchecked(Environment.TickCount - t0) < ms) { lock (sync) if (outq.Count == 0 && coal.Count == 0) return; Thread.Sleep(10); } }
        public string VoxSrc;   // source audio du VOX lue sur le poste (FT-2000, FTdx10) : "0" micro, "1" data
        public bool PttByButton; long pttSince; bool pttSaw;
        public int PttLimit { get { return Def != null ? Cfg.GetInt("ptt.timeout." + Def.Key, Def.Fk == "ft2000" ? 30 : 0) : 0; } }
        public void PttButtonStart() { pttSince = clock.ElapsedMilliseconds; PttByButton = true; pttSaw = false; }
        public void PttButtonStop() { PttByButton = false; }
        public int PttLeft { get { int lim = PttLimit; if (!PttByButton || lim <= 0) return -1; return Math.Max(0, lim - (int)((clock.ElapsedMilliseconds - pttSince) / 1000)); } }
        // à appeler souvent : coupe l'émission à l'échéance ; true = coupée à l'instant
        public bool PttCheck()
        {
            if (!PttByButton) return false; Ctl p = Def != null ? Def.Find("ptt") : null; if (p == null) { PttByButton = false; return false; }
            long el = clock.ElapsedMilliseconds - pttSince;
            if (Tx) pttSaw = true; else if (pttSaw || (el > 5000 && Link != null && Connected)) { PttByButton = false; return false; }      // fin d'émission (touche, Échap, poste…) ou le poste n'a jamais émis
            int lim = PttLimit; if (lim <= 0 || el < lim * 1000L) return false;
            StopTx("délai de sécurité TX de " + lim + " s"); return true;
        }
        public bool Tx { get { Ctl p = Def != null ? Def.Find("ptt") : null; return p != null && p.IsOn(Get("ptt")); } }
        public void Feed(string s) { OnData(s); }
        public bool ReadDisabled(Ctl c) { return dead.Contains(c); }

        // ---- FTdx10 : deux réglages de clarifier indépendants (CLAR RX / CLAR TX). Le poste n'a qu'un décalage : le programme garde chaque position et envoie celle du bouton tourné,
        // avec le clarifier correspondant seul actif. Les positions sont mémorisées (settings.ini) et suivent les changements faits sur le poste.
        public int ClarRx, ClarTx; int clarSent = int.MinValue; bool inClar;
        void ClarSave() { if (Def == null) return; Cfg.SetInt("clar." + Def.Key + ".rx", ClarRx); Cfg.SetInt("clar." + Def.Key + ".tx", ClarTx); }
        public void ClarMove(bool tx, int v)
        {
            Ctl rx = Def.Find("clarrx"), txc = Def.Find("clartx"), cl = Def.Find("clar"); if (rx == null || txc == null || cl == null) return;
            if (tx) ClarTx = v; else ClarRx = v; ClarSave();
            inClar = true;
            try
            {
                if (tx) { if (!IsOn(txc)) Set(txc, txc.OnSend); if (IsOn(rx)) Set(rx, rx.OffSend); } else { if (!IsOn(rx)) Set(rx, rx.OnSend); if (IsOn(txc)) Set(txc, txc.OffSend); }
                clarSent = v; Set(cl, v.ToString());
            }
            finally { inClar = false; }
        }
        // décalage lu sur le poste : s'il ne vient pas de nous, il a été changé sur le poste -> mis dans la position du clarifier actif
        void ClarSeen()
        {
            Ctl rx = Def.Find("clarrx"), txc = Def.Find("clartx"); int v; string s = Get("clar");
            if (rx == null || txc == null || s == null || !int.TryParse(s, System.Globalization.NumberStyles.AllowLeadingSign, System.Globalization.CultureInfo.InvariantCulture, out v) || v == clarSent) return;
            clarSent = v; bool r = IsOn(rx), t = IsOn(txc);
            if (t && !r) ClarTx = v; else if (r && !t) ClarRx = v; else { ClarRx = v; if (r && t) ClarTx = v; }
            ClarSave();
        }

        // ---- chargement initial : toutes les commandes sont refusées tant que le poste n'a pas été lu en entier ; les positions de la dernière session s'affichent entre-temps ----
        public static bool NoGate;   // essais automatiques : pas de blocage pendant la lecture initiale
        public bool Loading { get { return !NoGate && Link != null && !loaded; } }
        string StateFile { get { return System.IO.Path.Combine(Cfg.Dir ?? ".", "etat-" + (Def != null ? Def.Key : "poste") + ".txt"); } }
        static bool Remembered(Ctl c) { return c != null && !c.Local && c.Id != "ptt" && !c.TxOnly && c.K != Kind.Freq && !c.Id.StartsWith("md") && c.Id != "fa" && c.Id != "fb" && c.K != Kind.Meter && c.K != Kind.Gauge && c.K != Kind.Led && c.K != Kind.Action; }
        public void SaveState()
        {
            try
            {
                if (Def == null || !loaded) return; StringBuilder sb = new StringBuilder();
                foreach (KeyValuePair<string, string> kv in V) { if (kv.Value == null || kv.Value.IndexOfAny(new char[] { '\r', '\n' }) >= 0) continue; if (Remembered(Def.Find(kv.Key))) sb.Append(kv.Key).Append('=').Append(kv.Value).Append('\n'); }
                System.IO.File.WriteAllText(StateFile, sb.ToString(), new UTF8Encoding(false)); lastSave = clock.ElapsedMilliseconds;
            }
            catch { }
        }
        void LoadState(RadioDef def)
        {
            try
            {
                string p = StateFile; if (!System.IO.File.Exists(p)) return;
                foreach (string l in System.IO.File.ReadAllLines(p, Encoding.UTF8)) { int i = l.IndexOf('='); if (i <= 0) continue; string id = l.Substring(0, i); if (Remembered(def.Find(id)) && !V.ContainsKey(id)) V[id] = l.Substring(i + 1); }
            }
            catch { }
        }
        // appelée par la boucle : le chargement est terminé quand chaque valeur lue en continu a répondu une fois (ou après 15 s)
        void CheckLoaded(long now)
        {
            if (loaded || !Connected || Def == null) return;
            int tot = 0, ok = 0; lock (got) { foreach (Ctl c in Def.C) { if (string.IsNullOrEmpty(c.Read) || c.NoPoll || c.Period >= 6000 || c.Share.Length > 0 || c.TxOnly || dead.Contains(c)) continue; tot++; if (got.Contains(c)) ok++; } }
            loadTotal = tot; loadDone = ok;
            if (ok >= tot || now - startT > 15000) { loaded = true; Status = "Connecté"; Version++; string miss = ""; if (ok < tot) lock (got) { foreach (Ctl c in Def.C) { if (string.IsNullOrEmpty(c.Read) || c.NoPoll || c.Period >= 6000 || c.Share.Length > 0 || c.TxOnly || dead.Contains(c) || got.Contains(c)) continue; miss += " " + c.Id; } } CatLog.Event(Def.Key, "paramètres du poste lus (" + ok + "/" + tot + ") : commandes autorisées" + (miss.Length > 0 ? " ; sans réponse :" + miss : "")); SaveState(); }
            else if (now - lastLoadMsg > 400) { lastLoadMsg = now; Status = "Lecture des paramètres du poste… " + ok + "/" + tot + " — commandes bloquées jusqu'à la fin"; Version++; }
        }
        void Fire(string s, bool tx) { Action<string, bool> l = Log; if (l != null) l(s, tx); }

        // ------------------------------------------------------------- connexion
        public bool Connect(RadioDef def, ILink link, out string err)
        {
            Disconnect();
            Def = def; Link = link; foreach (string k in new List<string>(V.Keys)) { Ctl lc = def.Find(k); string rm; if (lc == null || !lc.Local) V.TryRemove(k, out rm); } { Ctl f8 = def.Find("ft8"); if (f8 != null && f8.Local && Cfg.Get("ft8." + def.Key + ".act", "") == "1") V[f8.Id] = f8.OnSend; } { Ctl f8w = def.Find("ft8w"); if (f8w != null && f8w.Local && Cfg.Get("ft8w." + def.Key, "").Length > 0) V[f8w.Id] = f8w.OnSend; }   /* FT8w actif à l'arrêt : idem (l'état d'avant est sur disque) */ /* FT8 était actif à l'arrêt : le bouton le montre, un clic remet l'état d'avant */ loaded = false; pick = null; ft8ChkAt = 0; ft8Next = 0; AutoReset(); TxbpfHook(); lock (got) got.Clear(); LoadState(def); { string pk0 = Cfg.Get("pl." + def.Key, ""); if (pk0.Length > 0) plKeep = pk0; }   if (def.Fk == "ftdx10") { ClarRx = Cfg.GetInt("clar.ftdx10.rx", 0); ClarTx = Cfg.GetInt("clar.ftdx10.tx", 0); clarSent = int.MinValue; } next.Clear(); fails.Clear(); dead.Clear(); deadAt.Clear(); hold.Clear(); coal.Clear(); lock (sync) outq.Clear(); lock (rx) rx.Length = 0;
            Errors = 0; LastError = ""; SeenId = ""; Gap = link.Baud >= 38400 ? 22 : (link.Baud >= 9600 ? 35 : 60);
            link.Data += OnData;
            if (!link.Open(out err)) { link.Data -= OnData; Link = null; Status = "Échec : " + err; Version++; CatLog.Event(def.Key, "connexion impossible : " + err + " (" + link.Name + ")"); return false; }
            CatLog.Event(def.Key, "connexion ouverte : " + link.Name);
            if (def.Fk == Ts890Net.Key) { try { Ts890Net.Attach(this); } catch { } }   // TS-890S : bandscope et son par le LAN (Ts890Lan.cs)
            Status = "Connexion à " + link.Name + "…"; Connected = false; startT = lastRxT = clock.ElapsedMilliseconds;
            run = true; th = new Thread(Loop); th.IsBackground = true; th.Name = "CatLoop"; th.Priority = System.Threading.ThreadPriority.AboveNormal; th.Start();
            Raw(def.IdCmd); if (!string.IsNullOrEmpty(def.Init)) Raw(def.Init);
            Version++; return true;
        }
        public void Disconnect()
        {
            if (Link != null && th != Thread.CurrentThread) { TuneMic.Leave(this); TCall.Leave(this); Contest.Leave(this); RxAudio.Leave(this); }      // réglages provisoires (puissance du TUNE, bouton Contest, volume coupé par l'écoute sur le PC) : rendus au poste avant de le quitter
            SaveState(); ILink l = Link; Thread t = th; bool own = t == null || t == Thread.CurrentThread; bool mox = l != null && MoxOn, tx = l != null && (Tx || PttByButton || offWanted);
            if (l != null && !own && Connected && !Reiniting) Drain(400);
            run = false; th = null; if (Def != null && Def.Fk == Ts890Net.Key) { try { Ts890Net.Detach(this); } catch { } } Link = null; if (l != null) CatLog.Event(Def != null ? Def.Key : "?", "déconnexion de " + l.Name);
            if (l != null)
            {
                if (!own) { try { t.Join(tx || mox ? 1500 : 600); } catch { } }      // la boucle n'écrit plus rien après l'arrêt
                if (tx || mox) { CatLog.Event(Def.Key, "émission arrêtée avant la fermeture de la liaison"); try { WriteOff(l, mox); Thread.Sleep(150); } catch { } }      // un poste n'est jamais quitté en émission ; 150 ms : le temps que les octets partent (fermer le port jette ceux qui attendent)
                try { l.Data -= OnData; l.Close(); } catch { }
            }
            PttByButton = false; offWanted = false; lock (sync) { outq.Clear(); coal.Clear(); }
            Connected = false; Status = "Déconnecté — choisissez l'interface et le port en haut à droite, puis CONNECTER (le poste virtuel sert de démonstration)"; Version++;
            string oldPtt; V.TryRemove("ptt", out oldPtt); if (mox) V.TryRemove("mox", out oldPtt);      // plus de liaison : l'état émission n'est plus connu (sinon la dernière valeur restait servie aux logiciels, « TX = 1 » à l'infini)
        }

        // ------------------------------------------------------------- écriture
        // v : valeur à placer dans {v} (pour une action : null). La mise à jour locale est immédiate.
        public string[] G90Modes = new string[2]; public int G90SwapTick = Environment.TickCount - 10000;   // G90 : dernier mode connu de chaque VFO (A, B), sauvegardé dans settings.ini (g90.modeA / g90.modeB)
        public bool G90Data;   // G90 : mode données (DATA-U / DATA-L) activé par la face
        public bool G90B;   // G90 : VFO B sélectionné (suivi des touches A ⇄ B, le poste ne le dit pas)
        // G90 : le poste ne connaît que « le VFO sélectionné » (élément fa) et « l'autre » (élément fb), à la lecture comme à l'écriture. Une case VFO A ou VFO B de la face désigne donc l'un ou l'autre selon le VFO actif ;
        // la même correspondance sert dans les deux sens. Autres postes : l'élément lui-même.
        public string Vfo(string id) { return G90B && Def != null && Def.Fk == "g90" ? (id == "fa" ? "fb" : id == "fb" ? "fa" : id) : id; }
        // case de la face qui montre un élément de fréquence (pour son verrou) ; un poste Portable n'en a qu'une, « fa », pour les deux VFO
        public string FreqCase(string id) { string s = Vfo(id); Ctl b = s == "fb" && Def != null && IsPortableRig ? Def.Find("fb") : null; return b != null && b.Removed ? "fa" : s; }
        // élément de fréquence du VFO en service : celui que règlent les flèches, les raccourcis, la voix…
        public Ctl ActiveFreq { get { if (Def == null) return null; Ctl b = Def.Find("fb"); return b != null && VsNow() == "1" ? b : Def.Find("fa"); } }
        public long ActiveHz { get { Ctl f = ActiveFreq; return f != null ? GetL(f.Id) : 0; } }
        // VFO réglé, entouré de jaune : celui que règlent la molette, les flèches, les raccourcis, les touches de bande et la voix. C'est le VFO en service, sauf sur un poste sans commande pour en changer (Kenwood, Elecraft, Icom…)
        // quand l'opérateur a cliqué dans la fenêtre d'un autre VFO : ce choix reste dans HamRadioLink, rien n'est envoyé au poste, qui continue à recevoir où il était (split compris).
        // Le choix s'efface quand le poste change lui-même de VFO, quand une touche de la face en choisit un, et à la connexion.
        volatile string pick, pickOn = "0";
        public Ctl TuneFreq { get { if (Def == null) return null; string p = pick; if (p != null && pickOn != (VsNow() ?? "0")) p = pick = null; return (p != null ? Def.Find(p) : null) ?? ActiveFreq; } }
        public long TuneHz { get { Ctl f = TuneFreq; return f != null ? GetL(f.Id) : 0; } }
        public string TuneVfo { get { Ctl f = TuneFreq; return pick == null ? VsNow() : f == null ? null : f.Id == "fb" ? "1" : f.Id == "fa" ? "0" : null; } }      // 0 = A, 1 = B ; null : le poste ne le dit pas
        public void Pick(string id)
        {
            if (Def == null) return; Ctl a = ActiveFreq; pickOn = VsNow() ?? "0"; pick = id == null || (a != null && a.Id == id) ? null : id; Version++; Ctl t = TuneFreq; CatLog.Event(Def.Key, "VFO réglé par la molette : " + (t != null ? t.Label : "?") + (pick != null ? " (choisi dans HamRadioLink, le poste ne change pas de VFO)" : ""));
        }
        // touche de la face qui choisit un VFO sur le poste : elle l'emporte sur la fenêtre cliquée. MAIN / SUB d'un Icom : le poste ne dit pas laquelle est choisie, la touche fait foi ;
        // seulement si les deux fréquences sont fixes (25 00 = MAIN, 25 01 = SUB) : sur l'IC-9700, la première (03 / 05) suit d'elle-même la bande choisie
        void PickKey(Ctl c, string v)
        {
            switch (c.Id)
            {
                case "vsel": case "msel": { Ctl a = Def.Find("fa"), b = Def.Find("fb"); if (a != null && b != null) Pick(v == "D1" && a.Set.StartsWith("2500") ? "fb" : null); break; }
                case "fr": case "fn": case "vab": case "vfoa": case "vfob": case "swap": if (pick != null) Pick(null); break;
            }
        }
        // mode d'un VFO : le sien si le poste en a un (MODE B, MODE SUB), sinon celui du poste, qui est le mode du VFO en service
        public Ctl ModeOf(Ctl f) { if (Def == null) return null; Ctl m = f != null && !string.IsNullOrEmpty(f.Ref) ? Def.Find(f.Ref) : null; if (m == null || Get(m.Id) == null) m = Def.Find("md0"); return m != null && m.K == Kind.Choice ? m : null; }
        public string ModeName { get { Ctl m = ModeOf(ActiveFreq); return m == null ? "" : ModeLabelOf(m, Get(m.Id)) ?? ""; } }      // USB, CW… du VFO en service
        public string ModeText(string v) { return Def == null ? "" : ModeLabelOf(Def.Find("md0"), v) ?? ""; }
        // VFO où va un spot du cluster : celui que le poste écoute, pas celui d'une fenêtre seulement cliquée. Icom à deux bandes fixes (25 00 = MAIN, 25 01 = SUB) : celle de la dernière touche MAIN / SUB, que règle aussi le bouton du poste
        public Ctl SpotFreq { get { Ctl f = ActiveFreq; return (f != null && f.Set.StartsWith("2500") && Get("vsel") == "D1" ? Def.Find("fb") : null) ?? f; } }
        public void Spot(long hz, string modes) { Ctl f = SpotFreq; if (f == null) return; if (TuneFreq != f) Pick(f.Id); Spot(f, hz, modes); }      // la molette affine ensuite ce VFO-là
        // un VFO précis : fréquence, puis mode (« mode1|mode2 » : le premier que le poste connaît). Le mode n'est pas envoyé quand la commande agirait sur un autre VFO : MD et 06 règlent celui qui est en service, OM aussi (TS-890S : P1 ignoré à l'envoi)
        public void Spot(Ctl f, long hz, string modes)
        {
            if (f == null || Def == null) return; bool no = hz < 30000 || hz > Def.MaxFreq; CatLog.Event(Def.Key, "spot du cluster : " + hz + " Hz, " + f.Label + (no ? " : hors des limites du poste" : "")); if (no) return; Set(f, hz.ToString());
            Ctl m = (string.IsNullOrEmpty(f.Ref) ? null : Def.Find(f.Ref)) ?? Def.Find("md0"); if (m == null || m.K != Kind.Choice || string.IsNullOrEmpty(m.Set) || string.IsNullOrEmpty(modes)) return;
            if (f != SpotFreq && (m.Id == "md0" || m.Set.StartsWith("OM"))) return;
            foreach (string want in modes.Split('|')) foreach (Item it in m.ItemList) if (ModeIs(it.Label, want)) { Set(m, it.Code); return; }
        }
        // le même mode porte un autre nom sur certains postes : CW-U (Yaesu récents), NFM (TCI, G90), FSK (Kenwood), RTTY-LSB (FT-1000) ; « B CW » : touche de mode du VFO B d'un Elecraft
        static bool ModeIs(string lab, string want) { lab = lab.StartsWith("B ") ? lab.Substring(2) : lab; return string.Equals(lab, want, StringComparison.OrdinalIgnoreCase) || (want == "CW" && lab == "CW-U") || (want == "FM" && lab == "NFM") || (want == "RTTY" && (lab == "FSK" || lab == "RTTY-LSB")); }
        // touche de bande d'un poste : elle change le VFO en service (FA : toujours le VFO A). Quand un autre VFO est réglé, c'est lui qui reçoit une fréquence de la bande ; 0 = la touche agit déjà sur le bon VFO
        long BandFor(Ctl band, string v, Ctl t)
        {
            bool fa = band.Set.StartsWith("FA{v"), hz = fa || band.Set.StartsWith("vfo:"); Ctl a = fa ? Def.Find("fa") : ActiveFreq; if (t == null || a == null || t == a) return 0;
            long f; if (hz) return long.TryParse(v, out f) ? f : 0; Item[] l = band.AllItems; int i = Item.At(l, v); bool one; return i < 0 ? 0 : Radios.BandHz(l, l[i], out one);
        }
        // VFO qui émet, quand le poste le dit (FT-2000 et Kenwood : commande FT) : 0 = A, 1 = B, sinon null. L'ampli, le voyant hors bande et la mesure du ROS suivent sa fréquence
        bool TxByFt { get { return Def != null && (Def.Fk == "ft2000" || Def.Fk == "ftdx9000"); } }      // FT choisit le VFO qui émet : le programme le fait suivre le VFO choisi
        public string TxVfo
        {
            get
            {
                if (Def == null || Def.Find("fb") == null) return null; if (TxByFt) { Ctl s = Def.Find("split"); string v = Get("split"); return s == null || v == null ? null : s.IsOn(v) ? "1" : "0"; }
                Ctl ft = Def.Find("ft"); string w = ft != null && ft.K == Kind.Choice && ft.Set == "FT{v};" ? Get("ft") : null; return w == "0" || w == "1" ? w : null;
            }
        }
        public Ctl TxFreq { get { string t = TxVfo; return t == null ? ActiveFreq : Def.Find(t == "1" ? "fb" : "fa"); } }
        public long TxHz { get { Ctl f = TxFreq; return f != null ? GetL(f.Id) : 0; } }
        public void Set(Ctl c, string v)
        {
            if (Ic != null) { IcSet(c, v); return; }      // IC-7760 : l'ordre part vers la liaison de sa propre fenêtre
            if (c != null && c.Share.Length > 0 && Def != null) { Ctl mc = Def.Find(c.Share); if (mc != null) c = mc; }      // case d'une rangée éclatée : la commande passe par la rangée d'origine (mêmes règles du poste)
            if (c != null && Def != null && Def.Fk == "g90" && c.Id == "swap") { G90B = !G90B; G90SwapTick = Environment.TickCount; }
            if (c != null && TxByFt && c.Id == "swap" && !Loading) { Ctl v2 = Def.Find("vs"); if (v2 != null) { Set(v2, Get("vs") == "1" ? "0" : "1"); return; } }   // FT-2000 : A/B = changer de VFO actif (VS) ; l'émission suit (FT2 / FT3), plus de SV (échange des VFO)
            if (c != null && Def != null && !Loading) PickKey(c, v);
            if (c != null && v != null && Def != null && c.Id == "band" && c.K == Kind.Choice) { Ctl t = TuneFreq; long hz = BandFor(c, v, t); if (hz > 0) { c = t; v = hz.ToString(); } }
            if (c != null && (c.Id == "ft8" || c.Id == "ft8w") && !ft8Quiet && clock.ElapsedMilliseconds < ft8Until) return;   // FT8/FT4 : pas de nouveau clic tant que les commandes précédentes ne sont pas toutes passées
            if (c != null && Def != null && v != null && !ft8Quiet && NoLsb(c, v)) { CatLog.Event(Def.Key, "LSB refusé : la touche FT8/FT4 est enclenchée"); return; }   // FT8/FT4 : pas de LSB (ni DATA-L) tant que la touche est active
            bool autoMd = c != null && v != null && Def != null && c.Id == "md0" && AutoNoteMode(c, v);   // Paramètres auto USB/LSB : ordre de mode USB / LSB (aussi quand le poste y est déjà)
            Set0(c, v);
            if (autoMd) AutoSoon();
            if (c != null && v != null && Def != null && (c.Id == "fa" || c.Id == "fb")) AutoWatch();   // fréquence donnée depuis le programme : la bande est comparée tout de suite (la valeur est déjà à jour, la lecture ne la verra pas changer)
            if (c != null && v != null && IsVs(c) && TxByFt && !Loading) { Ctl sp = Def.Find("split"); if (sp != null) Set0(sp, Def.Fk == "ft2000" ? (v == "1" ? "3" : "2") : v == "1" ? sp.OnSend : sp.OffSend); }   // FT-2000 : l'émission passe sur le VFO choisi (FT3 = VFO-B, FT2 = VFO-A), clic sur A / B ou dans la fenêtre du VFO
            if (c != null && v != null && IsVs(c) && Def != null && !Loading) { Ctl tx = Def.Find("txsel"); if (tx != null) { Item to = Array.Find(tx.ItemList, delegate(Item i) { return i.Label == (v == "1" ? "SUB" : "MAIN"); }); Set0(tx, to != null ? to.Code : v == "1" ? "3" : "2"); } }   // poste à deux récepteurs (FTdx101 : FT P1 = 2 MAIN / 3 SUB ; FTX-1 : 0 / 1) : l'émission se fait sur le VFO sélectionné
        }
        // VFO en service (0 = A, 1 = B ; null : le poste ne le dit pas) : la commande VS du poste, ou, sur un poste Portable où elle est retirée, la valeur lue par la touche A / B.
        // Kenwood : le VFO de réception (FR, ou FN sur le TS-790) ; en mémoire ou en appel, aucun des deux
        public string VsNow()
        {
            if (Def == null) return Get("vs"); if (IsPortableRig) foreach (Ctl c in Def.C) if (c.K == Kind.Choice && c.Set == "VS{v};" && !c.Removed) return Get(c.Id);
            string s = Get("vs"); if (s != null) return s; Ctl k = Def.Find("fr") ?? Def.Find("fn"); if (k == null || k.K != Kind.Choice || (k.Set != "FR{v};" && k.Set != "FN{v};") || Def.Find("fb") == null) return null; s = Get(k.Id); return s == "0" || s == "1" ? s : null;
        }
        bool IsPortableRig { get { return Def != null && Radios.IsPortable(Def.Key); } }
        // touche « 5 » d'un poste Portable sans la bande 5 MHz : mode USB puis 5,357 MHz (sur le VFO B quand il est actif)
        public void Go5357()
        {
            if (Def == null) return; Ctl md = Def.Find("md0"); if (md != null) foreach (Item q in md.AllItems) if (q.Label == "USB") { Set(md, q.Code); break; }
            Ctl fq = TuneFreq; if (fq != null) Set(fq, "5357000");
        }
        static bool IsVs(Ctl c) { return c.Id == "vs" || (c.K == Kind.Choice && c.Set == "VS{v};"); }   // touche A / B d'un poste Portable = même effet que la commande VS du poste classique
        void Set0(Ctl c, string v)
        {
            if (Loading && !(c != null && c.Id == "ptt" && v == c.OffSend) && !(c != null && c.Id == "lockpots" && c.Local)) return;   // rien n'est envoyé au poste avant la fin de la lecture de tous ses paramètres (sauf le verrou des potentiomètres, purement local)
            if (Contest.Refuses(this, c, v)) return;      // « Prio Phone » : émission et VOX tenus par le bouton Contest
            if (v != null && Def != null && RxAudio.Local(this, c, v)) { V[c.Id] = v; Version++; return; }   // volume AF = volume de l'écoute sur le PC quand le haut-parleur du poste est coupé
            SetRadio(c, v);
        }
        public void ShowLocal(string id, string v) { V[id] = v; Version++; }
        // écriture réelle vers le poste (sans détour par le volume de l'écoute sur le PC)
        public void SetRadio(Ctl c, string v)
        {
            if (Def != null && Def.Fk == "ftdx10" && !Loading)
            {
                if (c.Id == "clrclar" || c.Id == "clr") { ClarRx = ClarTx = 0; ClarSave(); clarSent = 0; }   // CLEAR CLAR : les deux positions et le décalage du poste à 0
                else if (!inClar && v != null && (c.Id == "clarrx" || c.Id == "clartx") && c.IsOn(v))
                { Ctl cl = Def.Find("clar"); int o = c.Id == "clarrx" ? ClarRx : ClarTx; if (cl != null) { clarSent = o; Raw(Tpl.Fill(cl.Set, o.ToString())); } }   // le clarifier qu'on allume reprend sa propre position
            }
            if (Loading && !(c != null && c.Id == "ptt" && v == c.OffSend) && !(c != null && c.Id == "lockpots" && c.Local)) return;
            if (Def != null && Def.Fk == "g90" && c != null && c.Id == "md0" && v != null)
            {   // G90 : DATA-U / DATA-L = USB / LSB + drapeau données (CI-V 26 00 mode données filtre) ; tout autre mode coupe le drapeau
                if (v == "D1" || v == "D0") { G90Data = true; V[c.Id] = v == "D1" ? "01" : "00"; Version++; Raw("2600" + (v == "D1" ? "01" : "00") + "0101;"); return; }
                G90Data = false;
            }
            TxAsked(c, v); if (v != null) V[c.Id] = v; if (c.Id == "clar0" && Def != null && Def.Bin && Def.Find("clarf") != null) V["clarf"] = "0";      // FT-817 et assimilés : CLAR 0 remet aussi le décalage affiché à zéro (le poste ne le renvoie pas)
            Version++;
            Hooks(c, v);
            if (c.Local) { if (c.K == Kind.Choice && v != null) Cfg.Set("local." + c.Id, v); return; }
            hold[c.Id] = clock.ElapsedMilliseconds + 900;
            if (c.K == Kind.Action && (c.Id == "mchu" || c.Id == "mchd" || c.Id == "vm" || c.Id == "m2v" || c.Id == "v2m")) reread = 1;
            if (c.Id == "band" && v == "13" && Def.Fk == "ftdx10") { Raw((VsNow() == "1" ? "FB" : "FA") + "070000000;"); return; }   // touche 70 : début de la bande 70 MHz (Europe : 70,000 à 70,500 MHz), pas de code BS pour cette bande
            if (string.IsNullOrEmpty(c.Set)) return;
            if (v != null && IsVct(c.Id)) { VctGo(c, v); return; }   // VC-TUNE FTdx101 : position 0-255 lue, pas relatifs envoyes puis relecture
            if (c.K == Kind.Knob || c.K == Kind.Freq) { lock (sync) coal[c.Id] = v; return; }
            Raw(Tpl.Fill(c.Set, v));
            if (v != null && c.K != Kind.Action && c.Id != "ptt" && !c.TxOnly && !string.IsNullOrEmpty(c.Read) && c.Rx != null && !dead.Contains(c))
            {   // commande isolée : même vérification que les séries (poste en émission = ordre refusé, renvoyé à la fin de l'émission)
                List<KeyValuePair<Ctl, string>> one = new List<KeyValuePair<Ctl, string>>(); one.Add(new KeyValuePair<Ctl, string>(c, v)); bool txNow = Tx;
                lock (want) want[c.Id] = v;
                System.Threading.ThreadPool.QueueUserWorkItem(delegate { try { Verify(one, 1, txNow); } catch { } });
            }
        }
        // VC-TUNE (FTdx101, VT P1 P2 P3 P4 / lecture P5 0-255) : ecriture = pas relatifs (signe, 0 a 9), la taille reelle d'un pas est mesuree puis la position relue jusqu'a la cible
        readonly Dictionary<string, int[]> vct = new Dictionary<string, int[]>();   // id -> { cible, derniere position, pas envoyes, unite x100, essais }
        const int VctOff = 84;   // position du poste 8 (tout a gauche) a 169 (tout a droite), milieu 84 : le potentiometre affiche la position - 84
        static bool IsVct(string id) { return id.StartsWith("vctf") || id.StartsWith("vrfpos"); }
        static bool IsVf(Ctl c) { return c.Id.StartsWith("vrfpos"); }   // VRF du FTdx5000 (VF P1 P2 P3 P4, position 0-255 lue) : même réglage par pas relatifs que le VC-TUNE
        static string VctP1(Ctl c) { return c.Id == "vctf2" || c.Id == "vrfposb" ? "1" : "0"; }
        static int VctShow(int r) { return (int)Math.Round((r - VctOff) * 81.0 / (r < VctOff ? 76 : 85)); }   // position poste 8 / 84 / 169 -> affichage -81 / 0 / +81
        static int VctReal(int d) { return VctOff + (int)Math.Round(d * (d < 0 ? 76 : 85) / 81.0); }
        void VctGo(Ctl c, string v)
        {
            int t; if (!int.TryParse(v, out t)) return; t = IsVf(c) ? Math.Max(0, Math.Min(255, t)) : Math.Max(8, Math.Min(169, VctReal(t))); string p1 = VctP1(c); string pre = IsVf(c) ? "VF" : "VT"; long h;
            lock (vct)
            {
                int[] o; if (vct.TryGetValue(c.Id, out o) && hold.TryGetValue(c.Id, out h) && clock.ElapsedMilliseconds < h) { o[0] = t; o[4] = 0; return; }   // reglage en cours : seule la cible change (une seule chaine d'envois, pas de depassement)
                vct[c.Id] = new int[] { t, -1, 0, 100, 0 };
            }
            Raw(pre + p1 + ";");
        }
        void VctStep(Ctl c, int cur)
        {
            int[] s; lock (vct) { if (!vct.TryGetValue(c.Id, out s)) return; }
            int d = s[0] - cur; string p1 = VctP1(c); string pre = IsVf(c) ? "VF" : "VT";
            if (s[1] >= 0 && s[2] > 0 && cur != s[1]) s[3] = Math.Max(20, Math.Abs(cur - s[1]) * 100 / s[2]);   // unite mesuree (position par pas)
            if (Math.Abs(d) <= 1 || ++s[4] > 40) { lock (vct) vct.Remove(c.Id); hold[c.Id] = clock.ElapsedMilliseconds + 300; CatLog.Event(Def.Key, "VC-TUNE " + p1 + " : position " + cur + " pour la cible " + s[0] + " (" + s[4] + " envois)"); return; }
            hold[c.Id] = clock.ElapsedMilliseconds + 900;   // pendant le reglage l'affichage garde la cible (pas de positions intermediaires)
            int n = Math.Max(1, Math.Min(9, Math.Abs(d) * 100 / s[3])); s[1] = cur; s[2] = n;
            Raw(pre + p1 + "1" + (d > 0 ? "+" : "-") + n + ";"); Raw(pre + p1 + ";");
        }
        readonly Dictionary<string, string> want = new Dictionary<string, string>();
        // Enchaînements propres au poste : PROC retrouve son niveau ; « FT8 / FT4 » met en USB et coupe PROC / MIC EQ, puis les remet
        string plKeep, ft8Mode; bool ft8Proc, ft8Eq, ft8Quiet;
        // niveau de PROC à retrouver : seul un niveau lu PROC allumé (> 0) est retenu, et mémorisé sur disque (FTdx10 : PROC coupé, le poste lit 000 et, à la remise en marche,
        // revient à son niveau de menu s'il n'est pas réécrit)
        void KeepPl(string cur) { long n; if (Def == null || string.IsNullOrEmpty(cur) || !long.TryParse(cur, out n) || n <= 0) return; plKeep = cur; Cfg.Set("pl." + Def.Key, cur); }
        void Hooks(Ctl c, string v)
        {
            if (Def == null || v == null) return;
            if (c.Id == "lockpots" && c.Local) { CatLog.Event(Def.Key, "lock potentiomètres verticaux : " + (c.IsOn(v) ? "actif" : "libre")); return; }
            if (c.Id == "proc" && !c.Local)
            {
                if (c.IsOn(v)) { Ctl pl = Def.Find("procl"); if (pl != null && !string.IsNullOrEmpty(plKeep)) Set(pl, plKeep); }
                else { string cur = Get("procl"); KeepPl(cur); }
            }
            else if (c.Id == "ft8" && c.Local)
            { Ft8w(c, v);
                Ctl pr = Def.Find("proc"), eq = Def.Find("meq"), md = Def.Find("md0");
                if (c.IsOn(v))
                {
                    string fk = "ft8." + Def.Key + ".";
                    if (Cfg.Get(fk + "act", "") == "1")
                    {   // FT8 déjà actif au moment de l'arrêt du programme : on garde l'état d'avant (PROC, MIC EQ, mode, niveau de PROC)
                        ft8Proc = Cfg.Get(fk + "proc", "") == "1"; ft8Eq = Cfg.Get(fk + "eq", "") == "1"; ft8Mode = Cfg.Get(fk + "mode", ""); string pk = Cfg.Get(fk + "pl", ""); if (pk.Length > 0) plKeep = pk;
                    }
                    else
                    {
                        ft8Proc = pr != null && IsOn(pr) && Ft8Opt("proc"); ft8Eq = eq != null && IsOn(eq) && Ft8Opt("meq"); ft8Mode = Ft8Opt("md0") ? Get("md0") : ""; string cur0 = Get("procl"); if (ft8Proc) KeepPl(cur0);
                        Cfg.Set(fk + "act", "1"); Cfg.Set(fk + "proc", ft8Proc ? "1" : "0"); Cfg.Set(fk + "eq", ft8Eq ? "1" : "0"); Cfg.Set(fk + "mode", ft8Mode ?? ""); Cfg.Set(fk + "pl", plKeep ?? ""); Cfg.Save();   // mémorisé : survit à l'arrêt du programme
                    }
                    List<KeyValuePair<Ctl, string>> q = new List<KeyValuePair<Ctl, string>>();
                    if (md != null && Ft8Opt("md0")) q.Add(new KeyValuePair<Ctl, string>(md, "2"));
                    if (ft8Proc) q.Add(new KeyValuePair<Ctl, string>(pr, pr.OffSend));
                    if (ft8Eq) q.Add(new KeyValuePair<Ctl, string>(eq, eq.OffSend));
                    Seq(q);
                }
                else
                {
                    string fk0 = "ft8." + Def.Key + ".";
                    if (!ft8Proc && !ft8Eq && string.IsNullOrEmpty(ft8Mode) && Cfg.Get(fk0 + "act", "") == "1")
                    {   // le programme a été relancé pendant FT8 : on reprend l'état mémorisé
                        ft8Proc = Cfg.Get(fk0 + "proc", "") == "1"; ft8Eq = Cfg.Get(fk0 + "eq", "") == "1"; ft8Mode = Cfg.Get(fk0 + "mode", ""); string pk = Cfg.Get(fk0 + "pl", ""); if (pk.Length > 0) plKeep = pk;
                    }
                    List<KeyValuePair<Ctl, string>> q = new List<KeyValuePair<Ctl, string>>();
                    if (!ft8Quiet && md != null && !string.IsNullOrEmpty(ft8Mode)) q.Add(new KeyValuePair<Ctl, string>(md, ft8Mode));
                    if (ft8Proc && pr != null) q.Add(new KeyValuePair<Ctl, string>(pr, pr.OnSend));
                    if (ft8Eq && eq != null) q.Add(new KeyValuePair<Ctl, string>(eq, eq.OnSend));
                    Seq(q); ft8Proc = ft8Eq = false; ft8Mode = null;
                    string fk = "ft8." + Def.Key + "."; if (Cfg.Get(fk + "act", "") == "1") { Cfg.Set(fk + "act", ""); Cfg.Save(); }
                }
            }
            else if (c.Id == "ft8w" && c.Local) Ft8w(c, v);
            else if (c.Id == "md0" && v != "2" && v != "C") { Ctl f = Def.Find("ft8"); if (f != null && IsOn(f)) { ft8Quiet = true; try { Set(f, f.OffSend); } finally { ft8Quiet = false; } } }
        }
        public static string Ft8Key(string radio, string id) { return radio == "ft2000" ? "ft8w.opt." + id : "ft8w.opt." + radio + "." + id; }
        public static bool Ft8Def(string radio, string id) { return !((radio == "ft2000" || radio == "ftdx5000" || radio == "ftdx5000-f9pk") && id == "proc"); }   // config par défaut de chaque poste : tout coché, sauf PROC sur FT-2000 et FTdx5000
        bool Ft8Opt(string id) { return Cfg.GetBool(Ft8Key(Def.Key, id), Ft8Def(Def.Fk, id)); }
        public static readonly string[] Ft8Ids = { "md0", "txbpf", "width", "shift", "notch", "cont", "clarrx", "clartx", "extgnd", "proc", "dnf", "dnr", "meq" };
        // Touche FT8/FT4 : USB, TX BPF le plus large, WIDTH au maximum, SHIFT 0, NOTCH / CONTOUR / CLAR RX / CLAR TX / DNF / DNR / EXT-GND PA / PROC / MIC EQ coupés (selon ce que le poste possède et les cases des paramètres) ;
        // un second clic remet l'état d'avant (mémorisé aussi sur disque). Touche « ft8 » (grille des modes) : USB, PROC et MIC EQ sont traités par la branche de Hooks ; touche « ft8w » : tout est traité ici.
        string[] ft8wSave;
        static bool IsTg(string id) { return id == "notch" || id == "cont" || id == "clarrx" || id == "clartx" || id == "extgnd" || id == "proc" || id == "dnf" || id == "dnr" || id == "meq"; }
        string Ft8Usb() { Ctl m = Def.Find("md0"); if (m != null) foreach (Item it in m.ItemList) if (it.Label == "USB") return it.Code; return "2"; }
        // choix du TX BPF le plus large (étendue la plus grande lue dans le libellé : « 50-4000 », « 3000 WB »...)
        static string Ft8Widest(Ctl x)
        {
            string best = null; int bs = -1;
            foreach (Item it in x.ItemList)
            {
                System.Text.RegularExpressions.MatchCollection mc = System.Text.RegularExpressions.Regex.Matches(it.Label, @"\d+"); int lo = 0, hi = 0;
                if (mc.Count >= 2) { lo = int.Parse(mc[0].Value); hi = int.Parse(mc[1].Value); } else if (mc.Count == 1) hi = int.Parse(mc[0].Value);
                if (hi - lo > bs) { bs = hi - lo; best = it.Code; }
            }
            return best;
        }
        void Ft8w(Ctl c, string v)
        {
            string[] ids = Ft8Ids; string fk = "ft8w." + Def.Key; bool old = c.Id == "ft8", dx = Def.Fk == "ftdx10", f2 = Def.Fk == "ft2000";
            List<KeyValuePair<Ctl, string>> q = new List<KeyValuePair<Ctl, string>>();
            if (c.IsOn(v))
            {
                string kept = Cfg.Get(fk, "");
                if (kept.Length > 0 && ft8wSave == null) ft8wSave = kept.Split('|');   // déjà actif lors de l'arrêt du programme : on garde l'état d'avant
                if (ft8wSave == null || ft8wSave.Length != ids.Length)
                {
                    ft8wSave = new string[ids.Length];
                    for (int i = 0; i < ids.Length; i++)
                    {
                        Ctl x = Def.Find(ids[i]); string g = Get(ids[i]) ?? "";
                        bool skip = x == null || (old && (ids[i] == "md0" || ids[i] == "proc" || ids[i] == "meq")) || !Ft8Opt(ids[i]);
                        ft8wSave[i] = skip ? "" : IsTg(ids[i]) ? (x.IsOn(g) ? "1" : "0") : (ids[i] == "txbpf" && dx && g.Length == 0 ? "?" : g.Replace("|", ""));
                    }
                    Cfg.Set(fk, string.Join("|", ft8wSave)); Cfg.Save();
                }
                Ctl md = Def.Find("md0"), w = Def.Find("width"), sh = Def.Find("shift");
                if (md != null && ft8wSave[0].Length > 0) q.Add(new KeyValuePair<Ctl, string>(md, Ft8Usb()));
                if (w != null && ft8wSave[2].Length > 0) q.Add(new KeyValuePair<Ctl, string>(w, w.Max.ToString()));
                if (sh != null && ft8wSave[3].Length > 0) q.Add(new KeyValuePair<Ctl, string>(sh, "0"));
                foreach (string id in new[] { "notch", "cont", "clarrx", "clartx", "extgnd", "proc", "dnf", "dnr", "meq" }) { Ctl x = Def.Find(id); if (x != null && ft8wSave[Array.IndexOf(ids, id)] == "1") q.Add(new KeyValuePair<Ctl, string>(x, x.OffSend)); }
                Ctl bp = Def.Find("txbpf");
                if (bp != null && !dx && !f2 && ft8wSave[1].Length > 0) { string wd = Ft8Widest(bp); if (wd != null) q.Add(new KeyValuePair<Ctl, string>(bp, wd)); }
                Seq(q);
                int qn = q.Count; Ft8Hold(400 * (qn + 1) + 2800); if (dx && ft8wSave[1].Length > 0) System.Threading.ThreadPool.QueueUserWorkItem(delegate { try { Thread.Sleep(400 * (qn + 1)); string a = AskPrefix("EX010112;", "EX010112", 1500); if (a != null && a.Length >= 9) { ft8wSave[1] = a.Substring(8, 1); Cfg.Set(fk, string.Join("|", ft8wSave)); Cfg.Save(); Raw("EX0101120;"); V["txbpf"] = "0"; hold["txbpf"] = clock.ElapsedMilliseconds + 2500; Version++; } else ft8wSave[1] = ""; } catch { } });   // FTdx10 : menu 01-01-12 TX BPF SEL, 0 = 50 ~ 3050 (la plus large)
                if (bp != null && f2 && ft8wSave[1].Length > 0) System.Threading.ThreadPool.QueueUserWorkItem(delegate
                {   // FT-2000 : 50-4000 (5) ; si le poste ne l'accepte pas, la largeur la plus grande qui reste (0 = 50-3000)
                    try
                    {
                        Thread.Sleep(400 * (qn + 1)); Raw("EX0855;{wait:300}"); string a = AskPrefix("EX085;", "EX085", 1500);
                        if (a == null || a.Trim() != "EX0855;") { Raw("EX0850;"); V["txbpf"] = "0"; } else V["txbpf"] = "5";
                        hold["txbpf"] = clock.ElapsedMilliseconds + 2500; Version++;
                    }
                    catch { }
                });
                CatLog.Event(Def.Key, "FT8/FT4 : réglages numériques appliqués");
            }
            else
            {
                if (ft8wSave == null) { string kept = Cfg.Get(fk, ""); if (kept.Length > 0) ft8wSave = kept.Split('|'); }
                if (ft8wSave != null && ft8wSave.Length == ids.Length)
                {
                    for (int i = 0; i < ids.Length; i++)
                    {
                        Ctl x = Def.Find(ids[i]); string s = ft8wSave[i]; if (s.Length == 0 || s == "?") continue;
                        if (ids[i] == "txbpf" && dx) { Ft8Hold(1200); Raw("EX010112" + s + ";{wait:350}"); V["txbpf"] = s; hold["txbpf"] = clock.ElapsedMilliseconds + 2500; continue; }
                        if (x == null) continue;
                        if (IsTg(ids[i])) { if (s == "1") q.Add(new KeyValuePair<Ctl, string>(x, x.OnSend)); }   // seuls ceux qui étaient allumés sont rallumés
                        else if (ids[i] == "txbpf" && f2) { Ft8Hold(1200); Raw("EX085" + s + ";{wait:350}"); V["txbpf"] = s; hold["txbpf"] = clock.ElapsedMilliseconds + 2500; }
                        else q.Add(new KeyValuePair<Ctl, string>(x, s));
                    }
                    Seq(q); CatLog.Event(Def.Key, "FT8/FT4 terminé : état d'avant rétabli");
                }
                ft8wSave = null; Cfg.Set(fk, ""); Cfg.Save();
            }
        }
        // Plusieurs ordres à la suite, avec une pause entre chacun : le poste en laisse tomber s'ils arrivent trop vite
        long ft8Until;
        void Ft8Hold(int ms) { long t = clock.ElapsedMilliseconds + ms; if (t > ft8Until) ft8Until = t; }
        // FT-2000, touche PROC (relevé sur le vrai poste, 2026-12-07) : PR0 = rien, PR2 = MIC EQ seul, PR1 = MIC EQ + PROC ; la touche du poste fait 0 -> 2 -> 1 -> 0
        public void Ft2000ProcCycle(string to = null)      // to : état voulu, sinon le suivant du cycle
        {
            Ctl pr = Def.Find("proc"); if (pr == null) return;
            string cur = Get("proc"); string nx = to ?? (cur == "2" ? "1" : cur == "1" ? "0" : "2");
            SetRadio(pr, nx);
        }
        void Seq(List<KeyValuePair<Ctl, string>> q)
        {
            StringBuilder sb = new StringBuilder(); long now = clock.ElapsedMilliseconds;
            foreach (KeyValuePair<Ctl, string> p in q)
            {
                Ctl c = p.Key; string v = p.Value; if (c == null || string.IsNullOrEmpty(c.Set)) continue;
                if (Def.Fk == "ft2000" && c.Id == "meq" && c.IsOn(v) && q.Exists(delegate(KeyValuePair<Ctl, string> k) { return k.Key != null && k.Key.Id == "proc" && k.Key.IsOn(k.Value); })) continue;   // PR1 = PROC + MIC EQ : rien à ajouter
                V[c.Id] = v; lock (want) want[c.Id] = v; hold[c.Id] = now + 4000 + 400 * q.Count; sb.Append(Tpl.Fill(c.Set, v)).Append("{wait:350}");
                if (c.Id == "proc")
                {
                    Ctl pl = Def.Find("procl");
                    if (!c.IsOn(v)) { string cur = Get("procl"); KeepPl(cur); }
                    else if (pl != null && !string.IsNullOrEmpty(plKeep) && !string.IsNullOrEmpty(pl.Set)) { V[pl.Id] = plKeep; hold[pl.Id] = now + 4000 + 400 * q.Count; sb.Append(Tpl.Fill(pl.Set, plKeep)).Append("{wait:350}"); }
                }
            }
            bool txAtSend = Tx; Ft8Hold(400 * q.Count + 800); Version++; Raw(sb.ToString());
            if (q.Count > 0) { List<KeyValuePair<Ctl, string>> chk = new List<KeyValuePair<Ctl, string>>(q); int qn = q.Count; System.Threading.ThreadPool.QueueUserWorkItem(delegate { try { Verify(chk, qn, txAtSend); } catch { } }); }
        }
        // Le poste refuse en général les ordres pendant l'émission : après l'envoi on attend la fin de l'émission, on relit chaque valeur
        // et on renvoie celles que le poste n'a pas prises (4 essais au plus, ~2 min d'attente d'émission au plus)
        void Verify(List<KeyValuePair<Ctl, string>> q, int qn, bool txAtSend)
        {
            Thread.Sleep(400 * (qn + 1) + 600);
            for (int tryN = 0; tryN < 4 && run && Link != null; tryN++)
            {
                bool wasTx = txAtSend || Tx; long t0 = clock.ElapsedMilliseconds;
                while (run && Tx && clock.ElapsedMilliseconds - t0 < 120000) { wasTx = true; Thread.Sleep(300); }
                if (wasTx || tryN > 0) Thread.Sleep(700);   // le poste reprend les ordres un instant après la fin de l'émission
                List<KeyValuePair<Ctl, string>> bad = new List<KeyValuePair<Ctl, string>>();
                foreach (KeyValuePair<Ctl, string> p in q)
                {
                    Ctl c = p.Key; if (c == null || string.IsNullOrEmpty(c.Read) || c.Rx == null) continue;
                    string wv; lock (want) { if (want.TryGetValue(c.Id, out wv) && wv != p.Value) continue; }   // remplacée par un ordre plus récent : on ne renvoie pas l'ancien
                    string pre = c.Read.TrimEnd(';'); string a = AskPrefix(c.Read, pre, 1200); if (a == null) { bad.Add(p); continue; }
                    Match mt = c.Rx.Match(a); if (!mt.Success) continue;
                    Group g = mt.Groups["v"]; if (!g.Success) g = mt.Groups[c.Id]; if (!g.Success) continue;
                    string val = g.Value; if (c.K == Kind.Choice) foreach (Item it in c.ItemList) if (it.Match(val)) { val = it.Code; break; }
                    if (!Same(c, val, p.Value)) bad.Add(p);
                }
                if (bad.Count == 0) { if (tryN > 0) CatLog.Event(Def.Key, "commandes vérifiées : prises après " + tryN + " renvoi(s)"); return; }
                if (tryN == 3) { CatLog.Event(Def.Key, "ERREUR : " + bad.Count + " commande(s) non prise(s) par le poste (" + bad[0].Key.Label + "…)"); AlertLog.Add(Def.Name, "Commande non prise par le poste après 4 essais : " + bad[0].Key.Label); return; }
                CatLog.Event(Def.Key, "commandes non prises (" + bad.Count + ")" + (wasTx ? ", poste en émission" : "") + " : renvoi");
                StringBuilder rs = new StringBuilder(); long now = clock.ElapsedMilliseconds;
                foreach (KeyValuePair<Ctl, string> p in bad) { hold[p.Key.Id] = now + 4000; rs.Append(Tpl.Fill(p.Key.Set, p.Value)).Append("{wait:350}"); }
                Raw(rs.ToString()); Thread.Sleep(400 * (bad.Count + 1) + 600); q = bad;
            }
        }
        // deux écritures de la même valeur : « 050 » et « 50 », les deux codes « marche » d'une bascule
        public static bool Same(Ctl c, string a, string b) { if (a == null || b == null) return a == b; if (c.K == Kind.Toggle ? c.IsOn(a) == c.IsOn(b) : a == b) return true; long x, y; return long.TryParse(a, out x) && long.TryParse(b, out y) && x == y; }

        // ---- ordres parlés (VoiceCmd) : envoyer un réglage puis relire le poste, pour annoncer ce qu'il a vraiment pris. Ces fonctions attendent la réponse : à appeler hors du fil de l'affichage.
        volatile Ctl readNow; volatile int handled;      // lecture demandée tout de suite, avant les lectures périodiques ; nombre de messages traités
        bool Waiting(string id) { lock (sync) return outq.Count > 0 || coal.ContainsKey(id); }
        public string SetRead(Ctl c, string v, int timeoutMs)
        {
            if (c.Share.Length > 0) c = Def.Find(c.Share) ?? c; string want = Def.Fk == "g90" && c.Id == "md0" && (v == "D1" || v == "D0") ? (v == "D1" ? "01" : "00") : v;      // G90 : DATA-U et DATA-L se relisent USB et LSB
            Set(c, v); return ReadBack(c, want, timeoutMs);
        }
        // valeur que le poste donne maintenant ; want : celle que l'on attend, relue deux ou trois fois si le poste n'en est pas encore là (null = la première venue). Rend null si le poste n'a pas répondu.
        public string ReadBack(Ctl c, string want, int timeoutMs)
        {
            long end = clock.ElapsedMilliseconds + timeoutMs;
            if (Ic != null) { while (clock.ElapsedMilliseconds < end && (want == null || !Same(c, Get(c.Id), want))) Thread.Sleep(40); return Get(c.Id); }      // IC-7760 : sa propre liaison tient les valeurs à jour
            if (c.Local || string.IsNullOrEmpty(c.Read) || c.Rx == null || dead.Contains(c) || IsVct(c.Id) || (c.Id == "af" && (RxAudio.Active(this) || RxAudio.LanPc(this)))) return Get(c.Id);      // réglage que le poste ne sait pas relire, ou qui reste sur le PC
            while (Link != null && Waiting(c.Id) && clock.ElapsedMilliseconds < end) Thread.Sleep(10);
            AutoResetEvent ev = new AutoResetEvent(false); int at = 0; Regex rx = c.Rx; Action<string, bool> h = delegate(string s, bool tx) { if (!tx && rx.IsMatch(s)) { at = handled; ev.Set(); } }; bool got = false; Log += h;
            try
            {
                for (int n = 0; n < 5 && Link != null && clock.ElapsedMilliseconds < end; n++)
                {
                    Thread.Sleep(n == 0 ? 100 : 160); ev.Reset(); readNow = c; if (!ev.WaitOne(700)) continue; for (int k = 0; k < 50 && handled == at; k++) Thread.Sleep(2);      // la valeur est rangée juste après l'arrivée du message
                    got = true; if (want == null || Same(c, Get(c.Id), want)) break;
                }
            }
            finally { Log -= h; readNow = null; ev.Close(); }
            return got ? Get(c.Id) : null;
        }
        // envoi immédiat d'un réglage, sans regroupement avec les suivants : l'ordre part avant les commandes qui viennent après
        public void SetNow(Ctl c, string v)
        {
            if (Ic != null) { IcSet(c, v); return; }
            if (c == null || string.IsNullOrEmpty(c.Set) || v == null) return;
            if (Loading && !(c.Id == "ptt" && v == c.OffSend)) return;
            TxAsked(c, v); V[c.Id] = v; hold[c.Id] = clock.ElapsedMilliseconds + 2500; Version++; Raw(Tpl.Fill(c.Set, v));
        }
        // texte brut (déjà complet, peut contenir {wait:ms})
        public void Raw(string text) { if (string.IsNullOrEmpty(text)) return; lock (sync) outq.Enqueue(text); }

        // Envoie tout de suite la lecture d'un élément et attend la réponse (essais, éditeur de commande)
        public string Ask(string cmd, int timeoutMs)
        {
            ManualResetEvent ev = new ManualResetEvent(false); string got = null; Action<string, bool> h = delegate(string s, bool tx) { if (!tx && got == null) { got = s; ev.Set(); } };
            Log += h; try { Raw(cmd); ev.WaitOne(timeoutMs); } finally { Log -= h; }
            return got;
        }

        // Comme Ask, mais n'accepte que la réponse commençant par « prefix » (les relectures périodiques du poste ne sont pas prises pour la réponse) ; « ?; » = refusé
        public string AskPrefix(string cmd, string prefix, int timeoutMs)
        {
            ManualResetEvent ev = new ManualResetEvent(false); string got = null; Action<string, bool> h = delegate(string s, bool tx) { if (!tx && got == null && s != null && (s.StartsWith(prefix) || s.Trim() == "?;")) { got = s; ev.Set(); } };
            Log += h; try { Raw(cmd); ev.WaitOne(timeoutMs); } finally { Log -= h; }
            return got != null && got.StartsWith(prefix) ? got : null;
        }
        // ------------------------------------------------------------- boucle
        void Loop()
        {
            while (run && th == Thread.CurrentThread)      // une reconnexion immédiate démarre une nouvelle boucle : l'ancienne s'arrête, jamais deux à la fois
            {
                try
                {
                    string cmd = null; long now = clock.ElapsedMilliseconds;
                    lock (sync)
                    {
                        if (outq.Count > 0) cmd = outq.Dequeue();
                        else if (coal.Count > 0)
                        {
                            foreach (KeyValuePair<string, string> kv in coal)
                            {
                                long lc; lastCoal.TryGetValue(kv.Key, out lc);
                                if (now - lc >= 45) { Ctl c = Def.Find(kv.Key); if (c != null) { cmd = Tpl.Fill(c.Set, kv.Value); } lastCoal[kv.Key] = now; coal.Remove(kv.Key); break; }
                            }
                        }
                    }
                    CheckLoaded(now); if (loaded && now - lastSave > 15000) SaveState(); if (loaded) Ft8Watch(now); OffWatch(now);
                    bool poll = false; if (cmd == null) { cmd = NextPoll(now); poll = cmd != null; } sendPoll = poll;
                    if (cmd != null) SendText(cmd);
                    Thread.Sleep(Gap);
                    // pas de réponse du tout
                    if (!Connected && clock.ElapsedMilliseconds - startT > 3500 && Status.StartsWith("Connexion")) { Status = "Aucune réponse du poste : vérifiez le port COM, la vitesse (menu CAT RATE), RTS et le câble."; Version++; CatLog.Event(Def != null ? Def.Key : "?", "aucune réponse du poste depuis la connexion"); AlertLog.Add(Def != null ? Def.Name : "?", "Liaison impossible : aucune réponse du poste depuis la connexion (port COM, vitesse, câble, RTS)"); }
                    if (Connected && !Reiniting && clock.ElapsedMilliseconds - lastRxT > 6000) { Connected = false; Status = "Plus de réponse du poste"; Version++; CatLog.Event(Def != null ? Def.Key : "?", "plus de réponse du poste depuis 6 s"); AlertLog.Add(Def != null ? Def.Name : "?", "Perte de liaison : plus de réponse du poste depuis 6 s (câble, port COM ou poste éteint ?)"); }
                }
                catch (ThreadAbortException) { return; }
                catch (Exception ex) { Fire("ERREUR " + ex.Message, false); CatLog.Event(Def != null ? Def.Key : "?", "ERREUR " + ex.Message); }
            }
        }

        volatile int reread;
        string NextPoll(long now)
        {
            long hx; if (reread != 0) { reread = 0; foreach (Ctl rc in Def.C) if (rc.Id == "fa" || rc.Id == "fb" || rc.Id == "md0" || rc.Id == "md1" || rc.Id == "vm") { next[rc] = 0; hold.TryRemove(rc.Id, out hx); } }   // après une commande de mémoire / V-M : les deux fréquences et modes sont relus tout de suite
            { Ctl rn = readNow; if (rn != null && !string.IsNullOrEmpty(rn.Read)) { readNow = null; hold.TryRemove(rn.Id, out hx); lastRead = rn; return rn.Read; } }      // ordre parlé : la valeur est relue tout de suite
            Ctl best = null; long bt = long.MaxValue; bool tx = Tx;
            foreach (Ctl c in Def.C)
            {
                if (string.IsNullOrEmpty(c.Read) || c.NoPoll || c.Share.Length > 0) continue;
                if (dead.Contains(c)) { long da; if (deadAt.TryGetValue(c, out da) && now - da > 15000) { dead.Remove(c); fails[c] = 2; } else continue; }   // une lecture refusée 3 fois (poste occupé au démarrage) est retentée toutes les 15 s
                if (c.TxOnly && !tx) continue;
                long h; if (hold.TryGetValue(c.Id, out h) && now < h) continue;
                long n; if (!next.TryGetValue(c, out n)) n = 0;
                if (n <= now && n < bt) { bt = n; best = c; }
            }
            if (best == null) return null;
            double slow = Math.Max(1.0, Gap / 22.0); int period = (int)(best.Period * slow); if (!best.TxOnly && best.K != Kind.Freq && best.Period >= 1500) period += (int)(Def.C.Count * 6 * slow);
            next[best] = now + period; lastRead = best; return best.Read;
        }

        void SendText(string text) { SendTo(Link, text); }
        void SendTo(ILink l, string text)
        {
            if (l == null) return;
            foreach (string st in Tpl.Steps(text))
            {
                if (st.Length > 0 && st[0] == '\0') { Thread.Sleep(Math.Min(5000, int.Parse(st.Substring(1)))); continue; }
                // une commande à la fois : on coupe après chaque « ; »
                int i = 0;
                while (i < st.Length)
                {
                    int j = st.IndexOf(';', i); string one = j < 0 ? st.Substring(i) : st.Substring(i, j - i + 1); i = j < 0 ? st.Length : j + 1;
                    if (one.Length == 0) continue;
                    lastCmd = one; lastSentT = clock.ElapsedMilliseconds; Fire(one, true); CatLog.Tx(Def != null ? Def.Key : "?", one, sendPoll); l.Send(one);
                    if (i < st.Length) Thread.Sleep(Gap);
                }
            }
        }

        // ------------------------------------------------------------- réception
        void OnData(string s)
        {
            List<string> msgs = new List<string>();
            lock (rx)
            {
                foreach (char ch in s) { if (ch == '\r' || ch == '\n' || ch == '\0') continue; rx.Append(ch); if (ch == ';') { msgs.Add(rx.ToString()); rx.Length = 0; } }
                if (rx.Length > 300) rx.Length = 0;
            }
            foreach (string m in msgs) { try { Handle(m); } finally { handled++; } }
        }

        void Handle(string m)
        {
            Fire(m, false); CatLog.Rx(Def != null ? Def.Key : "?", m); long now = clock.ElapsedMilliseconds; lastRxT = now;
            if (m == "?;" || m == "E;" || m == "O;")
            {
                Errors++; LastError = lastCmd + " → " + m;
                if (lastRead != null && now - lastSentT < 500 && lastCmd == lastRead.Read)
                { int f; fails.TryGetValue(lastRead, out f); fails[lastRead] = ++f; if (f >= 3) { dead.Add(lastRead); deadAt[lastRead] = now; Fire("Lecture de « " + lastRead.Label + " » (" + lastRead.Read + ") refusée 3 fois : lecture désactivée.", false); } }
                return;
            }
            Match idm = IdRx.Match(m);
            if (idm.Success) { SeenId = idm.Groups[1].Success ? idm.Groups[1].Value : idm.Groups[2].Value; }
            if (!Connected)
            {
                Connected = true; Status = "Connecté"; if (offWanted && !Reiniting) OffAgain(now, "arrêt de l'émission demandé pendant que le poste ne répondait plus : ordre renvoyé");
                if (loaded && !Reiniting) { CatLog.Event(Def.Key, "le poste répond de nouveau"); if (!string.IsNullOrEmpty(Def.Init)) Raw(Def.Init); }      // poste éteint puis rallumé : ses ordres de départ (information automatique, choix des mesures…) sont à redonner
            }
            bool any = false;
            string pre = m.Substring(0, Math.Min(2, m.Length));
            foreach (Ctl c in Def.C)
            {
                Regex re = c.Rx; if (re == null) continue;
                Match mt = re.Match(m); if (!mt.Success) continue; fails.Remove(c);
                if (IsVct(c.Id) && mt.Groups["v"].Success) VctStep(c, int.Parse(mt.Groups["v"].Value)); if (!loaded) lock (got) got.Add(c);
                foreach (string gn in re.GetGroupNames())
                {
                    if (char.IsDigit(gn[0])) continue; string key = gn == "v" ? c.Id : gn; Group g = mt.Groups[gn]; if (!g.Success) continue;
                    if (offWanted && key == "ptt") { Ctl pk = Def.Find("ptt"); if (pk != null && !pk.IsOn(g.Value)) offWanted = false; }      // le poste confirme qu'il est en réception
                    long h; if (hold.TryGetValue(key, out h) && now < h) continue;
                    if (key == "af" && RxAudio.Active(this) && RxAudio.Held(Def.Key)) continue;   // volume AF affiché = volume de l'écoute sur le PC (le poste, lui, est à 0)
                    string val = g.Value; if (key.StartsWith("vctf")) { int vr; if (int.TryParse(val, out vr)) val = VctShow(vr).ToString(); } Ctl tgt = key == c.Id ? c : Def.Find(key);
                    if (tgt != null && tgt.K == Kind.Choice) { foreach (Item it in tgt.ItemList) if (it.Match(val)) { val = it.Code; break; } }
                    string old; if (!V.TryGetValue(key, out old) || old != val) { V[key] = val; any = true; }
                    if (key == "procl") { Ctl pc = Def.Find("proc"); if (pc != null && pc.IsOn(Get("proc"))) KeepPl(val); }   // dernier niveau de PROC lu PROC allumé
                }
            }
            if (any && Def.Fk == "ftdx10") ClarSeen();
            if (any) { Version++; TxbpfLimit(); AutoWatch(); }
        }
        // Touche FT8/FT4 active : « Mode numérique sur VFO A » (retour sur A si le poste est sur B) et vérification des réglages (au démarrage, puis toutes les x minutes ; 0 = jamais)
        long ft8Next, ft8ChkAt;
        void Ft8Watch(long now)
        {
            if (now < ft8Next || Def == null) return; ft8Next = now + 1000; if (Contest.Holds(this)) return;      // « Prio Phone » passe avant : ni retour sur le VFO A, ni remise en place
            Ctl f = Def.Find("ft8w") ?? Def.Find("ft8"); if (f == null || !IsOn(f) || Tx || ft8Quiet || now < ft8Until) return;
            Ctl vs = Def.Find("vs"); if (vs != null && Cfg.GetBool("ft8w.vfoa." + Def.Key, false) && (Get("vs") == "1" || (TxByFt && Get("split") == "1"))) { CatLog.Event(Def.Key, "FT8/FT4 : le poste était sur le VFO B (réception ou émission), retour sur le VFO A"); Set(vs, "0"); return; }
            int min = Cfg.GetInt("ft8w.chk." + Def.Key, 5);
            if (ft8ChkAt == 0) { ft8ChkAt = now + (min > 0 ? min * 60000L : long.MaxValue / 2); if (Ft8Drift()) { CatLog.Event(Def.Key, "FT8/FT4 actif au démarrage : réglages modifiés, remise en place"); Set(f, f.OnSend); } return; }
            if (min > 0 && now >= ft8ChkAt) { ft8ChkAt = now + min * 60000L; if (Ft8Drift()) { CatLog.Event(Def.Key, "FT8/FT4 : un réglage a changé, remise en place"); Set(f, f.OnSend); } }
        }
        static bool SameInt(string v, int n) { int x; return !int.TryParse(v, System.Globalization.NumberStyles.AllowLeadingSign, System.Globalization.CultureInfo.InvariantCulture, out x) || x == n; }
        bool Ft8Drift()
        {
            Ctl md = Def.Find("md0"), w = Def.Find("width"), sh = Def.Find("shift"), bp = Def.Find("txbpf"); string v;
            if (md != null && Ft8Opt("md0") && (v = Get("md0")) != null && v != "2" && v != "C" && v != Ft8Usb()) return true;
            if (w != null && Ft8Opt("width") && (v = Get("width")) != null && !SameInt(v, w.Max)) return true;
            if (sh != null && Ft8Opt("shift") && (v = Get("shift")) != null && !SameInt(v, 0)) return true;
            if (bp != null && Def.Fk != "ftdx10" && Ft8Opt("txbpf") && (v = Get("txbpf")) != null) { string wd = Ft8Widest(bp); if (wd != null && v != wd) return true; }
            foreach (string id in new[] { "notch", "cont", "clarrx", "clartx", "extgnd", "proc", "dnf", "dnr", "meq" }) { Ctl x = Def.Find(id); if (x != null && Ft8Opt(id) && Get(id) != null && IsOn(x)) return true; }
            return false;
        }
        public bool Ft8Active() { Ctl f = Def.Find("ft8w") ?? Def.Find("ft8"); Ctl g = Def.Find("ft8"); return (f != null && IsOn(f)) || (g != null && IsOn(g)); }
        public bool NoLsb(Ctl c, string v) { return c.Id == "md0" && Ft8Active() && IsLsbMode(c, v); }      // la touche FT8/FT4 est enclenchée : LSB refusé
        public bool Ft8Busy { get { return clock.ElapsedMilliseconds < ft8Until; } }      // les commandes de la touche FT8/FT4 sont encore en train de partir
        static bool IsLsbMode(Ctl md, string v) { foreach (Item it in md.AllItems) if (it.Match(v)) { string l = it.Label.ToUpperInvariant(); return l.StartsWith("LSB") || l == "DATA-L" || l == "PKT-L"; } return false; }
        // Limitation du TX BPF (FT-2000, case de Paramètres > Réglage Width / CONT / RF PWR) : en USB ou LSB sans FT8/FT4 actif, la position 50-4000 est masquée et remplacée par 50-3000
        long bpfAt;
        bool TxbpfLim { get { return Def != null && Def.Fk == "ft2000" && Cfg.GetBool("txbpf.lim." + Def.Key, false); } }
        bool BpfLimited()
        {
            Ctl md = Def.Find("md0"); string m = Get("md0"); if (md == null || m == null) return false; string lab = ""; foreach (Item it in md.AllItems) if (it.Match(m)) lab = it.Label;
            if (lab != "USB" && lab != "LSB") return false; Ctl f = Def.Find("ft8w") ?? Def.Find("ft8"); return f == null || !IsOn(f);
        }
        void TxbpfHook() { Ctl bp = Def == null ? null : Def.Find("txbpf"); if (bp != null && Def.Fk == "ft2000" && bp.ItemHidden == null) bp.ItemHidden = delegate(Item it) { return it.Label == "50-4000" && TxbpfLim && BpfLimited(); }; }
        public void TxbpfLimit()
        {
            if (!TxbpfLim || Link == null) return; Ctl bp = Def.Find("txbpf"); string v = Get("txbpf"); if (bp == null || v == null || !BpfLimited()) return;
            string big = null, small = null; foreach (Item it in bp.AllItems) { if (it.Label == "50-4000") big = it.Code; else if (it.Label == "50-3000") small = it.Code; }
            if (big == null || small == null || v != big) return; long now = clock.ElapsedMilliseconds; if (now - bpfAt < 2000) return; bpfAt = now;
            CatLog.Event(Def.Key, "TX BPF 50-4000 en USB/LSB hors FT8/FT4 : retour à 50-3000"); Set(bp, small);
        }

        // ------------------------------------------------------------- aides
        // Nom du poste d'après l'identifiant ID reçu
        public static string IdName(string id)
        {
            switch (id) { case "0761": return "FTdx10"; case "0251": return "FT-2000"; case "0252": return "FT-2000D"; case "0570": return "FT-991"; case "0310": return "FT-950"; case "020": return "TS-480"; case "024": return "TS-890"; default: return null; }
        }
    }
}
