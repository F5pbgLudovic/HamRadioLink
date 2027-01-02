using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;

namespace HamRadioLink
{
    // Bouton volant « Contest » (« Prio Phone ») : il change en un clic quelques réglages du poste, puis les remet comme avant au clic suivant, à la déconnexion ou à la fermeture du programme.
    // Une action = une clé, un état coché ou non, une valeur. Les quatre actions d'origine se traduisent selon le poste ; celles que l'opérateur ajoute désignent un réglage précis de son poste.
    // Le travail se fait hors du fil de l'affichage : tous les réglages sont d'abord relus sur le poste, puis seulement changés. Un réglage que le poste n'a pas donné n'est pas touché, on ne saurait pas le remettre.
    public static class Contest
    {
        public const string Soft = "ft8", Main = "main", Sub = "sub", TxB = "tx", Vox = "vox";
        public class Act { public string Id, Val; public bool On; public Act(string id, bool on, string val) { Id = id; On = on; Val = val; } }
        public static List<Act> Origin() { return new List<Act> { new Act(Soft, true, ""), new Act(Main, true, "0"), new Act(Sub, true, "20"), new Act(TxB, true, ""), new Act(Vox, true, "0") }; }

        // ------------------------------------------------------------ réglages du bouton
        public static bool Allowed { get { return Cfg.GetBool("contest.on", false); } set { Cfg.SetBool("contest.on", value); } }
        public static bool Shown { get { return Cfg.GetBool("contest.btn", false); } set { Cfg.SetBool("contest.btn", value); } }
        public static int Size { get { return Math.Max(0, Math.Min(2, Cfg.GetInt("contest.size", 1))); } set { Cfg.SetInt("contest.size", value); } }
        static string ActKey(RadioDef d) { return "contest.act." + d.Fk; }      // les faces d'un même poste partagent la même liste
        public static List<Act> Acts(RadioDef d)
        {
            List<Act> l = new List<Act>();
            foreach (string s in Cfg.Get(ActKey(d), "").Split(';')) { string[] p = s.Split(':'); if (p.Length == 3 && p[0].Length > 0 && !l.Exists(delegate(Act a) { return a.Id == p[0]; })) l.Add(new Act(p[0], p[1] == "1", p[2])); }
            List<Act> o = Origin(); for (int i = 0; i < o.Count; i++) { Act w = o[i]; if (!l.Exists(delegate(Act a) { return a.Id == w.Id; })) l.Insert(Math.Min(i, l.Count), w); } return l;
        }
        public static void SetActs(RadioDef d, List<Act> l) { List<string> o = new List<string>(); foreach (Act a in l) o.Add(a.Id + ":" + (a.On ? "1" : "0") + ":" + a.Val); Cfg.Set(ActKey(d), string.Join(";", o.ToArray())); }

        // ------------------------------------------------------------ un réglage du poste : lecture, écriture, comparaison
        public class Slot
        {
            public string Key; public Ctl C; public Func<string> Read; public Action<string> Write; public Func<string, string, bool> Same; public Func<string, string> Check; public Func<string> Seen;      // Check : la valeur que le poste a prise, attendue au plus 1,5 s
        }
        static Slot OfCtl(Rig r, Ctl c)
        {
            if (c == null) return null; if (c.Share.Length > 0) c = r.Def.Find(c.Share) ?? c; Ctl k = c; Slot s = new Slot(); s.Key = "c." + c.Id; s.C = c;
            s.Read = delegate { return Canon(k, !string.IsNullOrEmpty(k.Read) ? r.ReadBack(k, null, 1500) : r.Get(k.Id) ?? (k.K == Kind.Toggle ? k.OffSend : null)); };      // split d'un ancien poste, qui ne se relit pas : il part de l'arrêt
            s.Write = delegate(string v) { mine = true; try { r.Set(k, v); } finally { mine = false; } }; s.Seen = delegate { return Canon(k, r.Get(k.Id)); }; s.Check = delegate(string v) { return Canon(k, r.ReadBack(k, v, 1500)); };
            s.Same = delegate(string a, string b) { return Rig.Same(k, a, b); }; return s;
        }
        // écriture que le poste accepte : « 1 » lu sur un FT-2000 en split se renvoie « 3 »
        static string Canon(Ctl c, string v)
        {
            if (v == null) return null; if (c.K == Kind.Toggle) return c.IsOn(v) ? c.OnSend : c.OffSend;
            if (c.K == Kind.Choice) foreach (Item it in c.AllItems) if (it.Match(v)) return it.Code; return v;
        }
        static Slot OfIc(Rig r, int rx, string key)
        {
            Slot s = new Slot(); s.Key = "i." + rx + "." + key; IC7760.Rig q = r.Ic;
            if (key == "split") { s.Read = delegate { return q.Split ? "1" : "0"; }; s.Write = delegate(string v) { q.SetSplit(v == "1"); }; }
            else if (key == "dual") { s.Read = delegate { return q.Dual ? "1" : "0"; }; s.Write = delegate(string v) { q.SetDual(v == "1"); }; }
            else
            {
                s.Read = delegate { int v; for (int i = 0; i < 30 && !q.Rx[rx].V.TryGetValue(key, out v); i++) { if (i == 0) q.Read(rx, key); Thread.Sleep(50); } return q.Rx[rx].V.TryGetValue(key, out v) ? v.ToString() : null; };
                s.Write = delegate(string v) { q.Write(rx, key, int.Parse(v)); };
            }
            s.Seen = delegate { int v; return key == "split" ? (q.Split ? "1" : "0") : key == "dual" ? (q.Dual ? "1" : "0") : q.Rx[rx].V.TryGetValue(key, out v) ? v.ToString() : null; }; s.Check = delegate { return s.Read(); }; s.Same = delegate(string a, string b) { return a == b; }; return s;      // sa propre liaison tient les valeurs à jour
        }
        static Slot ByKey(Rig r, string key)
        {
            if (key.StartsWith("c.")) return OfCtl(r, r.Def.Find(key.Substring(2))); string[] p = key.Split(new char[] { '.' }, 3); return r.Ic != null && p.Length == 3 && p[0] == "i" ? OfIc(r, p[1] == "1" ? 1 : 0, p[2]) : null;
        }

        // ------------------------------------------------------------ ce que le poste sait faire
        public static bool Own(RadioDef d) { return d.Key == "ic7760"; }      // poste commandé par sa propre fenêtre
        static Ctl First(RadioDef d, params string[] ids) { foreach (string id in ids) { Ctl c = d.Find(id); if (c != null && !string.IsNullOrEmpty(c.Set)) return c; } return null; }
        public static Ctl SubVol(RadioDef d) { return First(d, "afb", "af2", "afsub", "af_s", "sb_af"); }
        static Ctl MainVol(RadioDef d) { return d.Tci ? First(d, "rxvol") : First(d, "af"); }
        static Ctl SubOn(RadioDef d) { Ctl c = SubVol(d) == null ? null : First(d, "dual", "sub", "sb"); return c != null && !string.IsNullOrEmpty(c.Read) ? c : null; }      // mise en marche du second récepteur
        public static Ctl TxSel(RadioDef d)
        {
            Ctl c = First(d, "txsel"); if (c != null) return c; c = First(d, "ft"); if (c != null && c.K == Kind.Choice && c.Set == "FT{v};") return c; c = First(d, "split"); return c != null && c.K == Kind.Toggle && c.Label == "SPLIT" ? c : null;      // sans lecture du VFO en service (IC-7000, FT-857…), le split suffit : l'émission passe sur l'autre VFO
        }
        static Ctl VoxCtl(RadioDef d) { Ctl c = First(d, "vox"); return c != null && c.K == Kind.Toggle ? c : null; }
        // null : l'action se fait sur ce poste ; sinon la raison, en clair
        public static string Why(RadioDef d, string id)
        {
            if (id == Soft) return null; if (Own(d)) return id.StartsWith("+") && OwnSet(id) == null ? "réglage absent de ce poste" : null;
            switch (id)
            {
                case Main: return SubVol(d) == null ? "pas de volume SUB séparé : le son est laissé" : MainVol(d) == null ? "pas de volume par CAT" : null;
                case Sub: return SubVol(d) == null ? "pas de volume SUB par CAT" : null;
                case TxB: return TxSel(d) == null ? "pas de second VFO d'émission par CAT" : null;
                case Vox: return VoxCtl(d) == null ? "pas de VOX par CAT" : null;
            }
            Ctl c = Extra(d, id); return c == null ? "réglage absent de ce poste" : null;
        }
        public static bool SubStarts(RadioDef d) { return Own(d) || SubOn(d) != null; }

        // réglages que l'opérateur peut ajouter : bascules, choix et boutons que le poste sait relire, sauf ce qui émet, accorde l'antenne ou n'est qu'affichage
        static readonly string[] NoIds = { "ptt", "mox", "tuner", "tune", "tu", "at", "txtest", "txw", "beacon", "tunedrv", "meter", "scan", "sc991", "band", "vm", "mv", "clar", "ritv", "ritoff", "xitoff", "ro", "dim", "split", "ft", "txsel", "vox" };
        static readonly string[] NoStarts = { "scp", "scope", "bscope", "jump", "mrec", "mtov", "sl_", "dk_", "vctf", "vrfpos", "rm" };
        static bool Addable(RadioDef d, Ctl c)
        {
            if ((c.K != Kind.Toggle && c.K != Kind.Knob && c.K != Kind.Choice) || c.Local || c.Hidden || c.Removed || c.Ghost || c.TxOnly || c.Share.Length > 0 || string.IsNullOrEmpty(c.Id) || string.IsNullOrEmpty(c.Set) || string.IsNullOrEmpty(c.Read) || c.Rx == null) return false;
            if (Array.IndexOf(NoIds, c.Id) >= 0 || c == MainVol(d) && SubVol(d) != null || c == SubVol(d)) return false; foreach (string s in NoStarts) if (c.Id.StartsWith(s, StringComparison.Ordinal)) return false; return true;
        }
        static Ctl Extra(RadioDef d, string id) { return id.StartsWith("+") ? d.Find(id.Substring(1)) : null; }
        // IC-7760 : réglages de sa propre fenêtre. Clé « +rx.commande », nom, valeurs (« % » = 0 à 255 affiché en %, « W » = puissance)
        static readonly string[,] OwnSets = {
            { "0.14 0A", "Puissance", "%" }, { "0.14 0B", "Gain micro", "%" }, { "0.16 44", "Compresseur", "01" }, { "0.14 0E", "Niveau du compresseur", "%" }, { "0.16 45", "Monitoring", "01" }, { "0.14 15", "Niveau du monitoring", "%" },
            { "0.14 02", "RF MAIN", "%" }, { "1.14 02", "RF SUB", "%" }, { "0.14 03", "SQL MAIN", "%" }, { "1.14 03", "SQL SUB", "%" }, { "0.16 22", "NB MAIN", "01" }, { "1.16 22", "NB SUB", "01" }, { "0.16 40", "NR MAIN", "01" }, { "1.16 40", "NR SUB", "01" }, { "0.16 41", "NOTCH AUTO MAIN", "01" }, { "1.16 41", "NOTCH AUTO SUB", "01" } };
        static string[] OwnSet(string id) { for (int i = 0; i < OwnSets.GetLength(0); i++) if ("+" + OwnSets[i, 0] == id) return new string[] { OwnSets[i, 1], OwnSets[i, 2] }; return null; }
        // ce qu'on peut ajouter à la liste : clé, nom
        public static List<KeyValuePair<string, string>> Extras(RadioDef d)
        {
            List<KeyValuePair<string, string>> l = new List<KeyValuePair<string, string>>(); if (Own(d)) { for (int i = 0; i < OwnSets.GetLength(0); i++) l.Add(new KeyValuePair<string, string>("+" + OwnSets[i, 0], OwnSets[i, 1])); return l; }
            foreach (Ctl c in d.C) if (Addable(d, c)) l.Add(new KeyValuePair<string, string>("+" + c.Id, NameOf(d, "+" + c.Id))); l.Sort(delegate(KeyValuePair<string, string> a, KeyValuePair<string, string> b) { return string.Compare(a.Value, b.Value, StringComparison.CurrentCultureIgnoreCase); }); return l;
        }
        // nom d'un réglage ajouté : sa touche sur la face, et ce qu'elle règle (« NB MAIN (anti parasites) »)
        public static string NameOf(RadioDef d, string id)
        {
            string[] o = Own(d) ? OwnSet(id) : null; if (o != null) return o[0]; Ctl c = Extra(d, id); if (c == null) return id.TrimStart('+'); string n = c.Label.Replace("\r", " ").Replace("\n", " ").Trim(), say = VoiceText.Name(d, c) ?? "", lg = Journal.Tr.Code; if (lg != "fr" && say.Length > 0) say = VoiceLang.To(Array.IndexOf(VoiceLang.Codes, lg) >= 0 ? lg : "en", say);
            return say.Length > 0 && !string.Equals(say, n, StringComparison.OrdinalIgnoreCase) ? n + " (" + say + ")" : n;
        }
        // valeurs proposées pour une action : texte affiché, valeur gardée. Un bouton à très nombreuses positions en propose 400 au plus.
        public static List<KeyValuePair<string, string>> Values(Rig r, string id)
        {
            List<KeyValuePair<string, string>> l = new List<KeyValuePair<string, string>>(); Action<string, string> add = delegate(string t, string v) { if (!l.Exists(delegate(KeyValuePair<string, string> x) { return x.Key == t; })) l.Add(new KeyValuePair<string, string>(t, v)); };
            RadioDef d = r.Def; string[] o = Own(d) ? OwnSet(id) : null; string kind = id == Main || id == Sub ? "%" : id == Vox ? "01" : id == TxB || id == Soft ? "" : o != null ? o[1] : null;
            if (kind == "%") { for (int i = 0; i <= 100; i++) add(i + " %", i.ToString()); return l; } if (kind == "01") { add("Arrêt", "0"); add("Marche", "1"); return l; } if (kind == "") return l;
            Ctl c = Extra(d, id); if (c == null) return l; if (c.K == Kind.Toggle) { add("Arrêt", "0"); add("Marche", "1"); return l; }
            if (c.K == Kind.Choice) { foreach (Item it in c.AllItems) if (!string.IsNullOrEmpty(it.Label)) add(it.Label, it.Code); return l; }
            int st = Math.Max(1, c.Step), top = Math.Max(c.Min, MeterCal.KnobMax(d, c)); while ((top - c.Min) / st > 400) st *= 2; for (int v = c.Min; v <= top; v += st) { string t = HW.FmtVal(c, v, r); add(string.IsNullOrEmpty(t) ? v.ToString() : t, v.ToString()); } return l;
        }

        // ------------------------------------------------------------ ce qu'il faut faire, dans l'ordre : le VOX d'abord, le son en dernier
        class Step { public Slot S; public string Id, Old; public Func<string> Want; public bool Done; }
        static int Pct(Ctl c, string v) { int p; if (!int.TryParse(v, out p)) p = 0; p = Math.Max(0, Math.Min(100, p)); return c.Min + (int)Math.Round((c.Max - c.Min) * p / 100.0); }
        static void Add(List<Step> l, string id, Slot s, Func<string> to) { if (s == null || l.Exists(delegate(Step x) { return x.S.Key == s.Key; })) return; Step t = new Step(); t.Id = id; t.S = s; t.Want = to; l.Add(t); }
        static List<Step> Plan(Rig r)
        {
            RadioDef d = r.Def; List<Act> acts = Acts(d).FindAll(delegate(Act a) { return a.On && Why(d, a.Id) == null; }); List<Step> l = new List<Step>(); bool own = r.Ic != null;
            Func<string, Act> act = delegate(string id) { return acts.Find(delegate(Act a) { return a.Id == id; }); }; Act v = act(Vox), x = act(TxB), s = act(Sub), m = act(Main);
            if (v != null) { if (own) Add(l, Vox, OfIc(r, 0, "16 46"), delegate { return v.Val == "1" ? "1" : "0"; }); else { Ctl c = VoxCtl(d); Add(l, Vox, OfCtl(r, c), delegate { return v.Val == "1" ? c.OnSend : c.OffSend; }); } }
            foreach (Act a in acts)
            {
                if (!a.Id.StartsWith("+")) continue; string val = a.Val;
                if (own) { bool pc = OwnSet(a.Id)[1] == "%"; string[] p = a.Id.Substring(1).Split(new char[] { '.' }, 2); int n; if (!int.TryParse(val, out n)) continue; Add(l, a.Id, OfIc(r, p[0] == "1" ? 1 : 0, p[1]), delegate { return (pc ? (int)Math.Round(n * 2.55) : n).ToString(); }); continue; }
                Ctl c = Extra(d, a.Id); Add(l, a.Id, OfCtl(r, c), delegate { return c.K == Kind.Toggle ? (val == "1" ? c.OnSend : c.OffSend) : val; });
            }
            if (x != null) { if (own) Add(l, TxB, OfIc(r, 0, "split"), delegate { return r.Ic.Sel == 1 ? "0" : "1"; }); else { Ctl c = TxSel(d); Add(l, TxB, OfCtl(r, c), delegate { return TxTo(r, c); }); } }
            if (s != null)
            {
                if (own) { Add(l, Sub, OfIc(r, 1, "14 01"), delegate { return Math.Round(int.Parse(s.Val) * 2.55).ToString(); }); Add(l, Sub, OfIc(r, 0, "dual"), delegate { return "1"; }); }
                else
                {
                    Ctl c = SubVol(d), on = SubOn(d); Add(l, Sub, OfCtl(r, c), delegate { return Pct(c, s.Val).ToString(); });
                    if (on != null) Add(l, Sub, OfCtl(r, on), delegate { if (on.K == Kind.Toggle) return on.OnSend; string cur = r.Get(on.Id); return cur == "0" ? "2" : cur == "1" ? "3" : cur; });      // FT-2000 et FTdx5000 : MAIN seul -> DUAL, MAIN muet -> SUB seul
                }
            }
            if (m != null) { if (own) Add(l, Main, OfIc(r, 0, "14 01"), delegate { return Math.Round(int.Parse(m.Val) * 2.55).ToString(); }); else { Ctl c = MainVol(d); Add(l, Main, OfCtl(r, c), delegate { return Pct(c, m.Val).ToString(); }); } }
            return l;
        }
        // émission sur le VFO B (ou SUB). La commande le désigne elle-même sur certains postes ; ailleurs le split veut dire « sur l'autre VFO » : si le B est déjà en service, il n'en faut pas.
        static string TxTo(Rig r, Ctl c)
        {
            if (c.K == Kind.Choice) { foreach (Item it in c.AllItems) if (it.Label == "SUB" || it.Label == "TX B") return it.Code; return null; }
            if (c.Set.StartsWith("FT{v")) return c.OnSend; Ctl f = r.SpotFreq; return f != null && f.Id == "fb" ? c.OffSend : c.OnSend;
        }

        // ------------------------------------------------------------ marche et arrêt
        static readonly object sync = new object(); static volatile bool want, running, leaving; static volatile Rig rig; static List<Step> done = new List<Step>(); static volatile string fault = "";
        public static volatile int Version;
        public static bool On { get { return want; } } public static bool Busy { get { return running; } } public static string Fault { get { return fault; } }
        public static Func<Rig> Active;      // le poste affiché (fenêtre principale)
        static bool Ready(Rig r) { return r != null && r.Def != null && r.Live && r.Connected && (r.Ic == null || r.Ic.Connected); }
        // un clic : rend la raison d'un refus, en français (null = fait). L'arrêt n'est jamais refusé.
        public static string Toggle()
        {
            if (want) { Stop(); return null; }
            Rig r = Active != null ? Active() : null; if (!Allowed) return "Le bouton Contest n'est pas activé (clic droit)."; if (!Ready(r)) return "Poste non connecté."; if (r.Loading) return "Lecture du poste en cours : réessayez dans un instant.";
            if (running) return "Les réglages d'avant sont en train d'être remis : réessayez dans un instant."; if (Plan(r).Count == 0 && !(SoftOn(r) && Ft8Soft.Linked(r))) return "Aucune action à faire sur ce poste (clic droit).";
            lock (sync) { rig = r; want = true; fault = ""; } CatLog.Event(r.Def.Key, "Contest : Prio Phone"); Kick(); return null;
        }
        public static void Stop() { Rig r = rig; if (!want) return; want = false; if (r != null && r.Def != null) CatLog.Event(r.Def.Key, "Contest : arrêt, réglages d'avant remis"); Kick(); }
        static void Kick() { lock (sync) { Version++; if (running) return; running = true; } Thread t = new Thread(Work); t.IsBackground = true; t.Name = "Contest"; t.Start(); }
        static void Work()
        {
            bool inPlace = false;
            try
            {
                for (;;)
                {
                    Rig r = rig; bool go = want; if (r == null) break;
                    if (go && !inPlace) { inPlace = true; Engage(r); continue; }
                    if (!go) { Restore(r); Resume(r); rig = null; break; }
                    lock (sync) { if (want) { running = false; Version++; return; } }      // en place ; l'arrêt relancera le travail
                }
            }
            catch (Exception ex) { fault = ex.Message; CatLog.Event("?", "Contest : " + ex.Message); }
            lock (sync) { running = false; Version++; }
        }
        // rien n'est changé en pleine émission : le poste refuserait, ou changerait de VFO sous la modulation
        static void Quiet(Rig r, bool engage) { int t0 = Environment.TickCount; while (r.Tx && Ready(r) && (want || !engage) && unchecked(Environment.TickCount - t0) < (leaving ? 800 : 180000)) Thread.Sleep(50); }
        static void Engage(Rig r)
        {
            Pause(r); if (!want) return; Quiet(r, true); List<Step> l = Plan(r), bad = new List<Step>(); foreach (Step s in l) { if (!want) return; s.Old = s.S.Read(); }
            if (!want) return; lock (sync) done = l.FindAll(delegate(Step s) { return s.Old != null; }); pcMode = RxAudio.Active(r); foreach (Step s in l) if (s.Old == null) bad.Add(s);
            foreach (Step s in done) { if (!want) return; string w = s.Want(); if (w == null) { bad.Add(s); continue; } s.Done = true; Keep(r, s, w); if (!s.S.Same(s.Old, w)) s.S.Write(w); }
            foreach (Step s in done) { if (!want) return; string w; if (s.Done && applied.TryGetValue(s.S.Key, out w) && !Check(s.S, w)) bad.Add(s); }
            Report(r, bad, "action non prise par le poste : ");
        }
        // ------------------------------------------------------------ logiciel FT8 : arrêté avant tout le reste (il peut être en pleine émission), ses appels automatiques repris après tout le reste
        static Dictionary<int, byte> calls = new Dictionary<int, byte>();
        static bool SoftOn(Rig r) { return Acts(r.Def).Exists(delegate(Act a) { return a.Id == Soft && a.On; }); }
        static void Pause(Rig r)
        {
            calls = new Dictionary<int, byte>(); if (!SoftOn(r)) return; bool lit = r.Ft8Active(), no, any; calls = Ft8Soft.Stop(r, out no, out any); if (!any) return;
            CatLog.Event(r.Def.Key, "Contest : logiciel FT8, émission arrêtée" + (calls.Count > 0 ? ", appels automatiques coupés" : "")); if (no) SoftBad(r, "ordre non pris : ");
            if (calls.Count == 0 || !lit) return; int t0 = Environment.TickCount; while (want && Ready(r) && (r.Ft8Active() || r.Ft8Busy) && unchecked(Environment.TickCount - t0) < (r.Ft8Active() ? 6000 : 12000)) Thread.Sleep(50);      // il éteint lui-même la touche FT8/FT4 : les réglages qu'elle rend au poste passent avant la suite
        }
        static void Resume(Rig r)
        {
            Dictionary<int, byte> b = calls; calls = new Dictionary<int, byte>(); if (b.Count == 0) return;
            if (leaving || !Ready(r)) { CatLog.Event(r.Def.Key, "Contest : liaison du poste fermée, les appels automatiques du logiciel FT8 restent coupés"); return; }      // sans poste, il ne doit pas se remettre à appeler
            if (Ft8Soft.Resume(b)) CatLog.Event(r.Def.Key, "Contest : logiciel FT8, appels automatiques remis"); else SoftBad(r, "ordre non pris : ");
        }
        static void SoftBad(Rig r, string what) { Step s = new Step(); s.Id = Soft; List<Step> l = new List<Step>(); l.Add(s); Report(r, l, what); }
        static bool Check(Slot s, string w) { for (int i = 0; i < 2; i++) { if (s.Same(s.Check(w), w)) return true; if (i == 0) s.Write(w); } return false; }
        static bool pcMode;      // le volume MAIN mémorisé était celui de l'écoute sur le PC
        static void Restore(Rig r)
        {
            Quiet(r, false); List<Step> l; lock (sync) l = new List<Step>(done); l = l.FindAll(delegate(Step s) { return s.Done; }); if (l.Count == 0) { Forget(); return; } if (!Ready(r)) { lock (sync) done.Clear(); return; }      // poste muet : les valeurs restent sur disque, remises à la prochaine connexion (Recover)
            List<Step> q = new List<Step>(), bad = new List<Step>(); foreach (string id in new string[] { Main, Sub, "+", TxB, Vox }) for (int i = l.Count - 1; i >= 0; i--) if (id == "+" ? l[i].Id.StartsWith("+") : l[i].Id == id) q.Add(l[i]);      // dans l'autre sens ; le VFO d'émission après le choix du VFO, qui l'entraîne avec lui
            foreach (Step s in q) { if (s.Id == Main && s.S.C != null && s.S.C.Id == "af" && RxAudio.GiveBack(r, s.Old, pcMode)) { s.Done = false; continue; } s.S.Write(s.Old); }
            foreach (Step s in q) if (s.Done && !Check(s.S, s.Old)) bad.Add(s);
            if (bad.Count > 0 && !Ready(r)) { lock (sync) done.Clear(); return; } Forget(); Report(r, bad, "réglage d'avant non repris par le poste : ");
        }
        static void Report(Rig r, List<Step> bad, string what)
        {
            if (bad.Count == 0) return; List<string> n = new List<string>(), here = new List<string>(); foreach (Step s in bad) { string t = Title(r, s.Id); if (!n.Contains(t)) { n.Add(t); here.Add(Journal.Tr.T(t)); } }
            string all = what + string.Join(", ", n.ToArray()); fault = Journal.Tr.T(what) + string.Join(", ", here.ToArray()); CatLog.Event(r.Def.Key, "Contest : " + all); AlertLog.Add(r.Def.Name, "Bouton Contest : " + all); Version++;
        }
        static string Title(Rig r, string id) { switch (id) { case Soft: return "Logiciel FT8"; case Main: return "Volume du récepteur MAIN"; case Sub: return "Volume du récepteur SUB"; case TxB: return "Émission sur le second VFO"; case Vox: return "VOX"; } return NameOf(r.Def, id); }

        // ------------------------------------------------------------ « Prio Phone » passe avant les autres touches
        // Tant que le bouton est rouge, l'émission reste sur le second VFO et le VOX comme demandé : une autre touche, un logiciel relié, ou la surveillance de la touche FT8/FT4 (« Mode numérique sur VFO A ») ne les changent plus.
        [ThreadStatic] static bool mine;      // ordre donné par le bouton lui-même
        public static bool Holds(Rig r) { return r != null && rig == r && (want || running); }
        static List<Step> Held(Rig r) { List<Step> l = new List<Step>(); if (rig == r && want) lock (sync) foreach (Step s in done) if (s.Done && (s.Id == TxB || s.Id == Vox)) l.Add(s); return l; }
        // ordre venu d'ailleurs, sur un réglage tenu : il n'est pas envoyé au poste
        public static bool Refuses(Rig r, Ctl c, string v)
        {
            if (mine || !want || rig != r || c == null || v == null) return false;
            foreach (Step s in Held(r)) { if (s.S.C != c) continue; string w = s.Want(); if (w == null || s.S.Same(v, w)) return false; CatLog.Event(r.Def.Key, "Contest : « " + Title(r, s.Id) + " » est tenu par Prio Phone, ordre " + v + " non envoyé"); Version++; return true; } return false;
        }
        // changé malgré tout (sur le poste lui-même, commande directe d'un logiciel) : remis dès que la lecture du poste le montre (quelques secondes), hors émission. Trois essais sans effet : signalé, sans insister.
        static int watchAt, off, tries; static string offKey = "";
        public static void Watch(Rig r)
        {
            int t = Environment.TickCount; if (!want || running || rig != r || unchecked(t - watchAt) < 500) return; watchAt = t; if (!Ready(r) || r.Tx || r.Loading) { off = 0; return; }
            foreach (Step s in Held(r))
            {
                string w = s.Want(), now = s.S.Seen(); if (w == null || now == null || s.S.Same(now, w)) { if (offKey == s.S.Key) { offKey = ""; off = tries = 0; } continue; }
                if (offKey != s.S.Key) { offKey = s.S.Key; off = tries = 0; } if (++off < 3 || tries > 3) return; off = 0;
                if (++tries > 3) { List<Step> bad = new List<Step>(); bad.Add(s); Report(r, bad, "action non prise par le poste : "); return; }
                CatLog.Event(r.Def.Key, "Contest : « " + Title(r, s.Id) + " » avait changé, remis"); s.S.Write(w); return;
            }
        }

        // ------------------------------------------------------------ mémoire sur disque : un arrêt brutal ne laisse pas le poste avec les réglages du bouton
        static readonly Dictionary<string, string> applied = new Dictionary<string, string>();
        static void Keep(Rig r, Step s, string w)
        {
            lock (sync) { applied[s.S.Key] = w; StringBuilder sb = new StringBuilder(r.Def.Fk + "|" + (pcMode ? "1" : "0")); foreach (Step x in done) if (x.Done) sb.Append('|').Append(x.S.Key).Append('>').Append(x.Old).Append('>').Append(applied[x.S.Key]); Cfg.Set(SaveKey, sb.ToString()); } Cfg.Save();
        }
        const string SaveKey = "contest.save";
        static void Forget() { lock (sync) { done.Clear(); applied.Clear(); Cfg.Set(SaveKey, ""); } Cfg.Save(); }
        // Programme arrêté ou liaison perdue pendant « Prio Phone » : à la connexion suivante du même poste, les réglages encore tels que le bouton les a laissés sont remis comme avant ; ceux que l'opérateur a changés depuis sont gardés.
        public static void Recover(Rig r)
        {
            string v = Cfg.Get(SaveKey, ""); if (v.Length == 0 || want || running || !Ready(r) || r.Loading || r.Tx) return; string[] p = v.Split('|'); if (p[0] != r.Def.Fk || p.Length < 2) return;
            lock (sync) { if (running) return; running = true; } pcMode = p[1] == "1";
            Thread t = new Thread(delegate()
            {
                try
                {
                    int n = 0; for (int i = p.Length - 1; i >= 2; i--) { string[] q = p[i].Split('>'); Slot s = q.Length == 3 ? ByKey(r, q[0]) : null; if (s == null) continue; string cur = s.Read(); if (cur == null || !s.Same(cur, q[2]) || s.Same(cur, q[1])) continue; if (q[0] == "c.af" && RxAudio.GiveBack(r, q[1], pcMode)) { n++; continue; } s.Write(q[1]); s.Check(q[1]); n++; }
                    if (Ready(r)) { Forget(); CatLog.Event(r.Def.Key, "Contest : programme arrêté pendant Prio Phone, " + n + " réglage(s) remis comme avant"); }
                }
                catch (Exception ex) { CatLog.Event(r.Def.Key, "Contest : " + ex.Message); }
                finally { lock (sync) { running = false; Version++; } }
            }); t.IsBackground = true; t.Name = "Contest"; t.Start();
        }
        // La liaison de ce poste va être fermée (déconnexion, fermeture du programme) : ses réglages lui sont rendus avant. Attend 4 s au plus.
        public static void Leave(Rig r)
        {
            if (r == null || rig != r || (!want && !running)) return; leaving = true;
            try { if (want) Stop(); int t0 = Environment.TickCount; while (running && unchecked(Environment.TickCount - t0) < 4000) Thread.Sleep(10); } finally { leaving = false; }
        }
        // pour les essais : programme arrêté net, sans rien remettre
        public static void TestCrash() { lock (sync) { want = false; rig = null; done.Clear(); applied.Clear(); } }
        public static void LeaveAll() { Leave(rig); }
        public static void Leave(IC7760.Rig q) { Rig r = rig; if (r != null && r.Ic == q) Leave(r); }
    }
}
