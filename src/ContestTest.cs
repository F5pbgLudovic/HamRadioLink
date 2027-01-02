using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Essais du bouton Contest (HRL_ONLY=contest, HRL_RADIO, HRL_PART), sur postes virtuels : ce que fait « Prio Phone » sur chaque poste, et le retour EXACT à l'état d'avant.
    // L'état est demandé au poste simulé (toute sa mémoire est comparée), jamais à l'affichage.
    public static class ContestTest
    {
        static bool Wait(Func<bool> f, int ms) { int t0 = Environment.TickCount; while (unchecked(Environment.TickCount - t0) < ms) { if (f()) return true; Thread.Sleep(20); } return f(); }
        // toute la mémoire du poste simulé, et les réglages touchés, lus par sa liaison (certains postes simulés ne mémorisent un réglage qu'une fois écrit : « - »)
        static Dictionary<string, string> Mem(VirtualLink vl)
        {
            Dictionary<string, string> m = null; for (int i = 0; m == null; i++) try { m = new Dictionary<string, string>(vl.Sim.S); } catch (InvalidOperationException) { if (i > 50) throw; Thread.Sleep(5); }
            foreach (string id in new string[] { "af", "rxvol", "afb", "af2", "afsub", "af_s", "sb_af", "dual", "sub", "sb", "txsel", "ft", "split", "vox" }) { Ctl c = vl.Sim.Def.Find(id); if (c != null && !string.IsNullOrEmpty(c.Read) && c.Rx != null) m["cat." + id] = At(vl, c); } return m;
        }
        static bool Even(Ctl c, string a, string b) { if (c.K == Kind.Choice) foreach (Item i in c.AllItems) if (i.Match(a) && i.Match(b)) return true; return Rig.Same(c, a, b); }
        static RadioDef Def;      // FT0 et FT2 : même état, deux écritures
        static string Diff(Dictionary<string, string> a, Dictionary<string, string> b) { return Diff(a, b, false); }
        static string Diff(Dictionary<string, string> a, Dictionary<string, string> b, bool born)
        {
            List<string> o = new List<string>(); foreach (KeyValuePair<string, string> p in b) { string v; if (!a.TryGetValue(p.Key, out v)) v = "-"; string id = p.Key.StartsWith("cat.") ? p.Key.Substring(4) : ""; if (v != p.Value && !(id.Length > 0 && Def != null && Even(Def.Find(id), v, p.Value)) && (born || v != "-") && !p.Key.StartsWith("rm") && !p.Key.StartsWith("sm")) o.Add(p.Key + " " + v + "->" + p.Value); } o.Sort(StringComparer.Ordinal); return string.Join(", ", o.ToArray());
        }
        static string At(VirtualLink vl, Ctl c) { foreach (string s in vl.Sim.Input(c.Read).Split(';')) { System.Text.RegularExpressions.Match m = c.Rx.Match(s + ";"); if (m.Success) return m.Groups["v"].Value; } return "?"; }
        static bool Idle(int ms) { return Wait(delegate { return !Contest.Busy; }, ms); }

        // plusieurs faces d'un même poste, mêmes commandes : un seul essai
        public static string Sign(RadioDef d) { string s = d.Fk; foreach (string id in new string[] { "fa", "fb", "af", "rxvol", "afb", "af2", "afsub", "af_s", "sb_af", "dual", "sub", "sb", "txsel", "ft", "split", "vox", "vs" }) { Ctl c = d.Find(id); if (c != null) s += "|" + id + c.Set + c.Read + c.Rx + c.Min + c.Max + c.OnVal + c.OffVal; } return s; }
        public static void Run(Action<bool, string> check, Action<string> info, List<RadioDef> radios)
        {
            Rig.NoGate = true; HW.NoSave = true; string err; int n = 0; Rig cur = null; Contest.Active = delegate { return cur; };
            check(!Contest.Allowed && !Contest.Shown, "désactivé par défaut"); SortedDictionary<string, int> skipped = new SortedDictionary<string, int>(StringComparer.Ordinal);
            foreach (RadioDef d in radios)
            {
                if (Contest.Own(d) || d.C.Count == 0) continue; n++; int t0 = Environment.TickCount; string key = d.Key; Def = d; VirtualLink vl = new VirtualLink(d); Rig r = new Rig(); cur = r; Contest.Allowed = false;
                check(Contest.Toggle() != null && !Contest.On, key + " : pas activé, le clic est refusé"); Contest.Allowed = true; check(Contest.Toggle() == "Poste non connecté." && !Contest.On, key + " : sans liaison, le clic est refusé");
                check(r.Connect(d, vl, out err), key + " : connexion virtuelle"); if (!Wait(delegate { return r.Live && !r.Loading && (d.Find("fa") == null || r.GetL("fa") > 0); }, 30000)) { check(false, key + " : poste non lu"); r.Disconnect(); continue; }
                Ctl vox = d.Find("vox"), sub = Contest.SubVol(d); foreach (string id in new string[] { "main", "sub", "tx", "vox" }) { string w = Contest.Why(d, id); if (w != null) { string k = id + " : " + w; int c; skipped.TryGetValue(k, out c); skipped[k] = c + 1; } }
                if (Contest.Why(d, "vox") == null) { r.Set(vox, vox.OnSend); Wait(delegate { return vox.IsOn(At(vl, vox)); }, 1500); }      // VOX en marche avant le clic
                foreach (Ctl k in new Ctl[] { d.Find(d.Tci ? "rxvol" : "af"), sub }) if (k != null && !string.IsNullOrEmpty(k.Set) && !string.IsNullOrEmpty(k.Read)) { string w = (k.Min + (k.Max - k.Min) * (k == sub ? 3 : 4) / 10).ToString(); r.Set(k, w); Ctl q = k; Wait(delegate { return Rig.Same(q, At(vl, q), w); }, 1500); }      // MAIN à 40 %, SUB à 30 %
                Ctl vs = d.Find("fb") != null ? VoiceOrders.VfoCtl(d) : null;
                for (int tour = 0; tour < (vs != null ? 4 : 3); tour++)
                {
                    if (Environment.GetEnvironmentVariable("HRL_RADIO") != null) { foreach (KeyValuePair<string, string> p in Mem(vl)) if (p.Key.StartsWith("cat.")) info("    " + tour + " " + p.Key + " = " + p.Value); } string when = key + (tour == 0 ? "" : tour == 1 ? ", fermeture pendant Prio Phone" : tour == 2 ? ", arrêt brutal" : ", VFO B en service"); if (tour == 3) { r.Set(vs, "1"); Wait(delegate { return r.VsNow() == "1"; }, 3000); Thread.Sleep(500); }
                    Thread.Sleep(60); Dictionary<string, string> a = Mem(vl); string no = Contest.Toggle(); if (no == "Aucune action à faire sur ce poste (clic droit).") { check(Contest.Why(d, "main") != null && Contest.Why(d, "sub") != null && Contest.Why(d, "tx") != null && Contest.Why(d, "vox") != null, when + " : rien à faire"); info("  (info) " + key + " : aucune des 4 actions"); break; }
                    check(no == null && Contest.On, when + " : marche acceptée (" + no + ")"); check(Idle(20000), when + " : mise en place terminée"); check(Contest.Fault == "", when + " : " + Contest.Fault); Dictionary<string, string> b = Mem(vl); string df = Diff(a, b, true); if (tour == 0 || tour == 3) info("  (info) " + when + " : " + df);
                    if (sub != null) { Ctl af = d.Find(d.Tci ? "rxvol" : "af"); check(int.Parse(At(vl, sub)) == sub.Min + (int)Math.Round((sub.Max - sub.Min) * 0.2), when + " : volume SUB à 20 % (" + At(vl, sub) + ")"); check(int.Parse(At(vl, af)) == af.Min, when + " : son MAIN coupé (" + At(vl, af) + ")"); }
                    if (Contest.Why(d, "vox") == null) check(!vox.IsOn(At(vl, vox)), when + " : VOX coupé (" + At(vl, vox) + ")"); check(df.Length > 0 || Contest.Why(d, "vox") != null, when + " : quelque chose a changé");
                    if (tour == 1) { r.Disconnect(); check(!Contest.On, when + " : arrêté"); }
                    else if (tour == 2) { Contest.TestCrash(); check(Diff(b, Mem(vl)) == "", when + " : rien de remis par le programme arrêté"); r.Disconnect(); Thread.Sleep(50); }
                    else { check(Contest.Toggle() == null && !Contest.On, when + " : arrêt accepté"); check(Idle(20000), when + " : retour terminé"); check(Contest.Fault == "", when + " : " + Contest.Fault); }
                    if (tour == 1 || tour == 2)
                    {
                        if (tour == 1) { string z = Diff(a, Mem(vl)); check(z == "", when + " : retour à l'état d'avant [" + z + "]"); } r = new Rig(); cur = r; check(r.Connect(d, vl, out err), when + " : nouvelle liaison"); if (!Wait(delegate { return r.Live && !r.Loading && (d.Find("fa") == null || r.GetL("fa") > 0); }, 30000)) { check(false, when + " : poste non relu"); break; }
                        if (tour == 2) { Contest.Recover(r); check(Idle(20000), when + " : reprise terminée"); check(!Contest.On, when + " : bouton à l'arrêt"); }
                    }
                    string y = Diff(a, Mem(vl)); if (y.Length > 0) { Thread.Sleep(300); y = Diff(a, Mem(vl)); } check(y == "", when + " : état d'avant retrouvé [" + y + "]");
                }
                lock (vl.Sim.Bad) check(vl.Sim.Bad.Count == 0, key + " : commande refusée par le poste [" + string.Join(" ", vl.Sim.Bad.ToArray()) + "]"); r.Disconnect(); info("  (info) " + key + " : " + unchecked(Environment.TickCount - t0) + " ms");
            }
            info("  (info) bouton Contest : " + n + " postes"); foreach (KeyValuePair<string, int> p in skipped) info("  (info) " + p.Value + " postes sans " + p.Key);
        }

        // HRL_FENETRE=prise : « Prio Phone » passe avant les autres touches. Touche FT8/FT4 enclenchée avec « Mode numérique sur VFO A », touches A / B, échange, SPLIT, émission, VOX, et changement fait sur le poste lui-même.
        static bool OnB(VirtualLink vl, RadioDef d, Ctl tx)
        {
            string v = At(vl, tx); if (tx.K == Kind.Choice) { foreach (Item i in tx.AllItems) if (i.Match(v)) return i.Label == "SUB" || i.Label == "TX B"; return false; } if (tx.Set.StartsWith("FT{v") || d.Find("fb") == null) return tx.IsOn(v);
            Ctl vs = VoiceOrders.VfoCtl(d); string s = vs == null ? "0" : At(vl, vs); bool b = false; if (vs != null) foreach (Item i in vs.AllItems) if (i.Match(s)) b = i.Code == "1"; return tx.IsOn(v) != b;
        }
        public static void First(Action<bool, string> check, Action<string> info, List<RadioDef> radios)
        {
            Rig.NoGate = true; HW.NoSave = true; string err; int n = 0, f = 0; Rig cur = null; Contest.Active = delegate { return cur; }; Contest.Allowed = true;
            foreach (RadioDef d in radios)
            {
                Ctl tx = Contest.TxSel(d), vox = d.Find("vox"), vs = d.Find("fb") != null ? VoiceOrders.VfoCtl(d) : null, ft8 = d.Find("ft8w") ?? d.Find("ft8"), swap = d.Find("swap"); if (Contest.Own(d) || d.C.Count == 0 || tx == null || string.IsNullOrEmpty(tx.Read)) continue; Def = d; n++; string key = d.Key; bool hasVox = Contest.Why(d, "vox") == null;
                VirtualLink vl = new VirtualLink(d); Rig r = new Rig(); cur = r; check(r.Connect(d, vl, out err), key + " : connexion virtuelle"); if (!Wait(delegate { return r.Live && !r.Loading && (d.Find("fa") == null || r.GetL("fa") > 0); }, 30000)) { check(false, key + " : poste non lu"); r.Disconnect(); continue; }
                Func<Func<bool>, int, bool> run = delegate(Func<bool> ok, int ms) { int t0 = Environment.TickCount; while (unchecked(Environment.TickCount - t0) < ms) { Contest.Watch(r); if (ok()) return true; Thread.Sleep(20); } return ok(); }; bool eight = ft8 != null && ft8.K == Kind.Toggle && ft8.Local && d.Find("vs") != null;
                if (eight) { f++; Cfg.SetBool("ft8w.vfoa." + d.Key, true); r.Set(ft8, ft8.OnSend); run(delegate { return !r.Ft8Busy; }, 9000); check(r.Ft8Active(), key + " : touche FT8/FT4 enclenchée"); } if (hasVox) { r.Set(vox, vox.OnSend); run(delegate { return vox.IsOn(At(vl, vox)); }, 1500); } Thread.Sleep(100);
                Dictionary<string, string> a = Mem(vl); check(Contest.Toggle() == null && Idle(20000) && Contest.Fault == "" && OnB(vl, d, tx), key + " : Prio Phone, émission sur B (" + Contest.Fault + ")");
                if (eight) { bool left = run(delegate { return !OnB(vl, d, tx); }, 4000); check(!left, key + " : touche FT8/FT4 enclenchée, l'émission reste sur B pendant 4 s"); }
                string bad = ""; Action<string> still = delegate(string what) { run(delegate { return false; }, 150); if (!run(delegate { return OnB(vl, d, tx) && (!hasVox || !vox.IsOn(At(vl, vox))); }, 9000)) bad += what + " "; };
                if (tx.K == Kind.Toggle) { r.Set(tx, tx.OffSend); still("SPLIT-coupé"); } else foreach (Item i in tx.AllItems) { r.Set(tx, i.Code); still("TX-" + i.Label); } if (hasVox) { r.Set(vox, vox.OnSend); still("VOX"); }
                if (vs != null) foreach (string v in new string[] { "1", "0" }) { r.Set(vs, v); string z = v; run(delegate { return r.VsNow() == z; }, 2500); still(v == "1" ? "touche-B" : "touche-A"); } if (swap != null && vs != null) { r.Set(swap, swap.OnSend); still("échange"); r.Set(swap, swap.OnSend); still("échange-2"); }
                string raw = tx.Set.IndexOf("{v}") >= 0 ? tx.Set.Replace("{v}", tx.K == Kind.Toggle ? tx.OffSend : "") : ""; if (tx.K == Kind.Toggle && raw.Length > 0) { vl.Sim.Input(raw); check(!OnB(vl, d, tx), key + " : émission remise sur A sur le poste même"); int t1 = Environment.TickCount; still("changé-sur-le-poste"); info("    " + key + " : remis en " + unchecked(Environment.TickCount - t1) + " ms, lu " + r.Get(tx.Id) + ", poste " + At(vl, tx)); }
                check(bad == "" && Contest.Fault == "", key + " : l'émission reste sur B et le VOX coupé, quoi qu'on touche [" + bad + "] " + Contest.Fault);
                if (vs != null) { r.Set(vs, "0"); run(delegate { return r.VsNow() == "0"; }, 2500); } check(Contest.Toggle() == null && Idle(20000) && Contest.Fault == "", key + " : arrêt " + Contest.Fault); string y = ""; run(delegate { y = Diff(a, Mem(vl)); return y == ""; }, 2500); check(y == "", key + " : état d'avant retrouvé [" + y + "]"); r.Disconnect();
            }
            info("  (info) priorité du bouton Contest : " + n + " postes, dont " + f + " avec la touche FT8/FT4 et un VFO B");
        }

        // HRL_FENETRE=logiciel : faux logiciel FT8 relié au serveur de commande. Émission et appels automatiques arrêtés avant le changement de VFO, remis au second clic, avec la touche FT8/FT4 qu'il commande.
        public static void Soft(Action<bool, string> check, Action<string> info, List<RadioDef> radios)
        {
            Rig.NoGate = true; HW.NoSave = true; Ft8Soft.TestSelf = true; Crowd(check); string err; Rig cur = null; Contest.Active = delegate { return cur; }; Contest.Allowed = true;
            foreach (RadioDef d in radios)
            {
                Ctl ft8 = d.Find("ft8") ?? d.Find("ft8w"), tx = Contest.TxSel(d); if (Contest.Own(d) || d.C.Count == 0 || tx == null || string.IsNullOrEmpty(tx.Read)) continue; Def = d; string key = d.Key; bool eight = ft8 != null && ft8.K == Kind.Toggle && ft8.Local && !ft8.Hidden;      // touche masquée : le serveur ne la commande pas
                VirtualLink vl = new VirtualLink(d); Rig r = new Rig(); cur = r; check(r.Connect(d, vl, out err), key + " : connexion virtuelle"); if (!Wait(delegate { return r.Live && !r.Loading && (d.Find("fa") == null || r.GetL("fa") > 0); }, 30000)) { check(false, key + " : poste non lu"); r.Disconnect(); continue; }
                using (CmdServer srv = new CmdServer(r, 0, false)) using (Ft8Soft.Fake f = new Ft8Soft.Fake(srv.Port))
                {
                    Ft8Soft.Ports = delegate(Rig x) { return new List<int> { srv.Port }; }; Rig q = r; Cfg.SetBool("ft8w.vfoa." + key, true); int late = 300; bool keyed = false, early = false, full = Environment.GetEnvironmentVariable("HRL_RADIO") != null; if (eight) foreach (string v in new string[] { ft8.OnSend, ft8.OffSend }) { r.Set(ft8, v); Wait(delegate { return !q.Ft8Busy; }, 9000); Thread.Sleep(300); }      // la touche ne change que les réglages déjà lus : un tour à vide
                    f.Changed = delegate(int a) { if (!OnB(vl, d, tx)) early = false; else early = true; Thread t = new Thread(delegate() { Thread.Sleep(late); if (a == 0 && keyed) srv.Exec("set button-select TX 0"); if (eight) srv.Exec("set button-select FT8 " + (a == 0 ? "0" : "1")); }); t.IsBackground = true; t.Start(); };
                    Action<string, int, int> tour = delegate(string what, int auto, int user)
                    {
                        f.Auto = auto; if (eight) { q.Set(ft8, auto > 0 ? ft8.OnSend : ft8.OffSend); Wait(delegate { return !q.Ft8Busy; }, 9000); } Thread.Sleep(400); int h = f.Halts, t0 = Environment.TickCount; bool was = q.Ft8Active(); Dictionary<string, string> a = Mem(vl); if (keyed) { srv.Exec("set button-select TX 1"); Wait(delegate { return q.Tx; }, 3000); check(q.Tx, key + what + " : le poste émet"); }
                        string no = Contest.Toggle(); check(no == null && Idle(25000) && Contest.Fault == "", key + what + " : Prio Phone (" + no + Contest.Fault + ")"); int ms = unchecked(Environment.TickCount - t0); check(f.Auto == 0 && f.Halts == h + 1, key + what + " : appels automatiques coupés, émission arrêtée (" + f.Auto + ", " + (f.Halts - h) + ")"); check(!early, key + what + " : arrêté avant le changement de VFO");
                        check(OnB(vl, d, tx), key + what + " : émission sur B"); check(Wait(delegate { return !q.Tx; }, 1000), key + what + " : le poste n'émet plus"); if (eight && auto > 0) check(!q.Ft8Active(), key + what + " : touche FT8/FT4 éteinte"); if (user > 0) f.Auto = user; t0 = Environment.TickCount; check(Contest.Toggle() == null && Idle(25000) && Contest.Fault == "", key + what + " : arrêt " + Contest.Fault); info("  (info) " + key + what + " : en place en " + ms + " ms, remis en " + unchecked(Environment.TickCount - t0) + " ms");
                        check(f.Auto == (user > 0 ? user : auto), key + what + " : appels automatiques comme avant (" + f.Auto + ")"); if (eight && user == 0) check(Wait(delegate { return q.Ft8Active() == was && !q.Ft8Busy; }, 9000), key + what + " : touche FT8/FT4 comme avant"); string y = ""; if (user == 0) Wait(delegate { y = Diff(a, Mem(vl)); return y == ""; }, 5000); check(y == "", key + what + " : état d'avant retrouvé [" + y + "]");
                    };
                    tour(", appel automatique", 1, 0); if (full) { tour(", CQ automatique", 2, 0); tour(", rien d'automatique", 0, 0); tour(", relancé à la main", 1, 2); } if (d.Find("ptt") != null) { keyed = true; tour(", en pleine émission", 1, 0); keyed = false; }
                    if (!full) { r.Disconnect(); continue; } f.Auto = 1; int h0 = f.Halts; List<Contest.Act> l = Contest.Acts(d); l.Find(delegate(Contest.Act x) { return x.Id == Contest.Soft; }).On = false; Contest.SetActs(d, l); Contest.Toggle(); Idle(25000); check(f.Auto == 1 && f.Halts == h0, key + ", action décochée : logiciel laissé tranquille"); Contest.Toggle(); Idle(25000); Contest.SetActs(d, Contest.Origin());
                    f.Auto = 0; f.Old = true; f.Speak(); int t1 = Environment.TickCount; Contest.Toggle(); Idle(25000); Wait(delegate { return f.Halts > h0; }, 500); check(f.Halts == h0 + 1, key + ", logiciel qui ne connaît que « Halt Tx » : émission arrêtée"); Contest.Toggle(); Idle(25000); f.Old = false;
                    f.Auto = 1; f.Deaf = true; Contest.Toggle(); Idle(25000); check(Contest.Fault.Length > 0 && OnB(vl, d, tx), key + ", logiciel muet : signalé (" + Contest.Fault + "), le poste est réglé quand même"); Contest.Toggle(); Idle(25000); f.Deaf = false;
                    Contest.Toggle(); Idle(25000); check(f.Auto == 0, key + ", avant la fermeture : coupé"); r.Disconnect(); Thread.Sleep(600); check(!Contest.On && f.Auto == 0, key + ", liaison du poste fermée : les appels ne reprennent pas sans poste"); check(f.Foreign <= 3, key + " : messages compris (" + f.Foreign + ")");
                }
                Ft8Soft.Ports = null; r = new Rig(); cur = r; r.Connect(d, vl, out err); Wait(delegate { return r.Live && !r.Loading && (d.Find("fa") == null || r.GetL("fa") > 0); }, 30000); int t2 = Environment.TickCount; Contest.Toggle(); Idle(25000); check(Contest.On && Contest.Fault == "", key + ", aucun logiciel relié : rien de signalé"); Contest.Toggle(); Idle(25000); r.Disconnect();
            }
        }

        // HRL_FENETRE=vrai, HRL_PORT : un vrai logiciel FT8 (copie isolée, sans carte son) est lancé à part et se relie à ce port ; ses appels automatiques sont en marche et il a allumé la touche FT8/FT4 du poste simulé
        public static void Real(Action<bool, string> check, Action<string> info, List<RadioDef> radios)
        {
            Rig.NoGate = true; HW.NoSave = true; string err; RadioDef d = Radios.ByKey(Environment.GetEnvironmentVariable("HRL_RADIO") ?? "ft2000"); Def = d; Ctl tx = Contest.TxSel(d); Rig r = new Rig(); VirtualLink vl = new VirtualLink(d); Contest.Active = delegate { return r; }; Contest.Allowed = true; Cfg.SetBool("ft8w.vfoa." + d.Key, true);
            check(r.Connect(d, vl, out err), "connexion virtuelle"); Wait(delegate { return r.Live && !r.Loading && r.GetL("fa") > 0; }, 30000);
            using (CmdServer srv = new CmdServer(r, int.Parse(Environment.GetEnvironmentVariable("HRL_PORT")), false))
            {
                Ft8Soft.Ports = delegate { return new List<int> { srv.Port }; }; int t0 = Environment.TickCount; check(Wait(delegate { return srv.Clients > 0; }, 60000) && Wait(delegate { return Ft8Soft.Linked(r); }, 5000), "logiciel FT8 relié, ses ports sont trouvés"); check(Wait(delegate { return r.Ft8Active() && !r.Ft8Busy; }, 60000), "il a allumé la touche FT8/FT4 (" + unchecked(Environment.TickCount - t0) + " ms)"); Thread.Sleep(3000);
                for (int i = 1; i <= 2; i++)
                {
                    t0 = Environment.TickCount; string no = Contest.Toggle(); check(no == null && Idle(30000) && Contest.Fault == "", "tour " + i + " : Prio Phone (" + no + Contest.Fault + ")"); check(!r.Ft8Active() && OnB(vl, d, tx), "tour " + i + " : touche FT8/FT4 éteinte par le logiciel, émission sur B"); info("  (info) en place en " + unchecked(Environment.TickCount - t0) + " ms"); Thread.Sleep(6000); check(!r.Ft8Active() && OnB(vl, d, tx) && !r.Tx, "tour " + i + " : rien ne change pendant 6 s");
                    check(Contest.Toggle() == null && Idle(30000) && Contest.Fault == "", "tour " + i + " : arrêt " + Contest.Fault); check(Wait(delegate { return r.Ft8Active(); }, 8000), "tour " + i + " : appels automatiques repris, touche FT8/FT4 rallumée"); Wait(delegate { return !r.Ft8Busy; }, 9000); Thread.Sleep(2000);
                }
                info("  (info) ordres reçus : " + srv.Commands); lock (srv.Bad) check(srv.Bad.Count == 0, "ordres compris [" + string.Join(" ; ", srv.Bad.ToArray()) + "]");
            }
            r.Disconnect();
        }

        // plusieurs fils règlent le même poste en même temps (clics, logiciel relié, bouton Contest) : aucun ordre ne doit échouer
        static void Crowd(Action<bool, string> check)
        {
            RadioDef d = Radios.ByKey("ft2000"); List<Ctl> k = d.C.FindAll(delegate(Ctl c) { return c.K == Kind.Knob && !c.Local; }); int bad = 0, n = 0; string first = "";
            for (int tour = 0; tour < 400; tour++)
            {
                Rig r = new Rig(); r.Def = d; List<Thread> l = new List<Thread>(); ManualResetEvent go = new ManualResetEvent(false);
                for (int i = 0; i < 4; i++) { int at = i; Thread t = new Thread(delegate() { go.WaitOne(); for (int j = 0; j < k.Count; j++) try { r.SetRadio(k[(j + at * k.Count / 4) % k.Count], "10"); Interlocked.Increment(ref n); } catch (Exception e) { bad++; first = e.Message; } }); t.Start(); l.Add(t); } go.Set(); foreach (Thread t in l) t.Join();
            }
            check(bad == 0 && n == 1600 * k.Count, "ordres de quatre fils à la fois : " + n + " passés, " + bad + " en échec " + first);
        }

        // IC-7760, par sa propre liaison : état lu dans la mémoire du poste simulé
        static string Ic(IC7760.VirtualRadio v)
        {
            System.Reflection.BindingFlags b = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance; Type t = typeof(IC7760.VirtualRadio); Dictionary<string, int> m = (Dictionary<string, int>)t.GetField("vals", b).GetValue(v); List<string> o = new List<string>();
            foreach (KeyValuePair<string, int> p in new Dictionary<string, int>(m)) if (p.Key.Contains("14 0") || p.Key.Contains("16 4") || p.Key.Contains("16 2")) o.Add(p.Key + "=" + p.Value); o.Sort(StringComparer.Ordinal); return "split=" + t.GetField("split", b).GetValue(v) + " dual=" + t.GetField("dualwatch", b).GetValue(v) + " " + string.Join(" ", o.ToArray());
        }
        public static void Ic7760(Action<bool, string> check, Action<string> info)
        {
            string err; IC7760.VirtualLink vl = new IC7760.VirtualLink(0xB2); IC7760.Rig z = new IC7760.Rig(); check(z.Connect(vl, 0xB2, out err), "ic7760 : connexion virtuelle"); Rig m = new Rig(); m.Def = Radios.ByKey("ic7760"); m.Ic = z; Contest.Active = delegate { return m; }; Contest.Allowed = true;
            check(Wait(delegate { m.IcSync(z); return m.Connected && m.Live && z.Rx[0].Get("14 0A") > 0; }, 8000), "ic7760 : réglages lus"); z.Write(0, "16 46", 1); z.Write(0, "14 01", 128); z.Write(1, "14 01", 90); z.Write(1, "16 22", 0); z.SetDual(false); Thread.Sleep(600);
            for (int tour = 0; tour < 3; tour++)
            {
                string when = "ic7760, tour " + (tour + 1); if (tour == 1) { List<Contest.Act> l = Contest.Acts(m.Def); l.Add(new Contest.Act("+0.14 0A", true, "30")); l.Add(new Contest.Act("+1.16 22", true, "1")); Contest.SetActs(m.Def, l); } string a = Ic(vl.Radio); string no = Contest.Toggle(); check(no == null, when + " : marche (" + no + ")"); check(Idle(20000), when + " : en place"); Thread.Sleep(200); string b = Ic(vl.Radio);
                info("  (info) avant : " + a); info("  (info) après : " + b); check(Contest.Fault == "", when + " : " + Contest.Fault); check(b.Contains("split=True") && b.Contains("dual=True") && z.Rx[0].Get("14 01") == 0 && z.Rx[1].Get("14 01") == 51 && z.Rx[0].Get("16 46") == 0, when + " : MAIN coupé, SUB 20 %, split, VOX coupé"); if (tour == 1) check(z.Rx[0].Get("14 0A") == 76 && z.Rx[1].Get("16 22") == 1, when + " : actions ajoutées faites");
                if (tour == 2) z.Disconnect(); else check(Contest.Toggle() == null, when + " : arrêt"); check(Idle(20000) && !Contest.On, when + " : retour terminé"); Thread.Sleep(200); string c = Ic(vl.Radio); check(c == a, when + (tour == 2 ? ", liaison fermée" : "") + " : état d'avant [" + (c == a ? "" : c) + "]");
            }
        }

        // Dans la vraie fenêtre (action « contest », poste virtuel, copie isolée) : menu, réglages, bouton gris puis rouge, images, et fermeture du programme pendant « Prio Phone ». Résultat : contest.txt et c-*.png.
        static void Shot(Control f, string name) { using (Bitmap b = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(b, new Rectangle(0, 0, b.Width, b.Height)); b.Save(name + ".png", System.Drawing.Imaging.ImageFormat.Png); } }
        static T One<T>(Control p, Predicate<T> ok) where T : Control { foreach (Control c in p.Controls) { T t = c as T; if (t != null && ok(t)) return t; t = One<T>(c, ok); if (t != null) return t; } return null; }
        public static void Live(Form owner, Rig rig, Action connect)
        {
            StringBuilder o = new StringBuilder(); int bad = 0; Action<bool, string> check = delegate(bool ok, string t) { if (!ok) bad++; o.AppendLine((ok ? "ok    " : "ECHEC ") + t); };
            Func<Func<bool>, int, bool> wait = delegate(Func<bool> f, int ms) { int t0 = Environment.TickCount; while (unchecked(Environment.TickCount - t0) < ms) { Application.DoEvents(); if (f()) return true; Thread.Sleep(15); } return f(); }; Action<int> pause = delegate(int ms) { wait(delegate { return false; }, ms); };
            Func<Journal.ContestForm> form = delegate { foreach (Form f in Application.OpenForms) { Journal.ContestForm c = f as Journal.ContestForm; if (c != null && c.Visible) return c; } return null; }; Action<Form, string> press = delegate(Form f, string t) { One<Button>(f, delegate(Button b) { return b.Text == Journal.Tr.T(t); }).PerformClick(); pause(80); };
            try
            {
                connect(); VirtualLink vl = rig.Link as VirtualLink; RadioDef d = rig.Def; Def = d; wait(delegate { return rig.Live && !rig.Loading && rig.GetL("fa") > 0; }, 25000); pause(300);
                check(Journal.Tr.Code == Cfg.Get("jn.lang", "fr"), "langue du journal gardée d'un démarrage à l'autre (" + Journal.Tr.Code + ")"); check(!Contest.Allowed && !ContestButton.Here, "au départ : pas activé, pas de bouton"); Journal.ContestForm.Menu(owner, false); pause(200); Journal.ContestForm w = form(); check(w != null && !ContestButton.Here, "« Contest » pas encore activé : ses réglages s'ouvrent"); Shot(w, "c-form1");
                CheckBox on = One<CheckBox>(w, delegate { return true; }); CheckedListBox li = One<CheckedListBox>(w, delegate { return true; }); check(!on.Checked && li.Items.Count == 5 && li.CheckedItems.Count == 5, "réglages d'origine : bouton désactivé, 5 actions cochées"); foreach (object x in li.Items) o.AppendLine("      " + x);
                press(w, "Annuler"); check(form() == null && !Contest.Allowed && !ContestButton.Here, "Annuler : rien de changé"); Journal.ContestForm.Menu(owner, false); pause(200); w = form(); on = One<CheckBox>(w, delegate { return true; }); li = One<CheckedListBox>(w, delegate { return true; }); on.Checked = true;
                ComboBox what = One<ComboBox>(w, delegate(ComboBox c) { return c.DropDownWidth == 340; }); o.AppendLine("      " + what.Items.Count + " réglages à ajouter :"); StringBuilder all = new StringBuilder(); HashSet<string> twice = new HashSet<string>(); int dup = 0; foreach (object x in what.Items) { if (!twice.Add(x.ToString())) dup++; all.Append(x + " / "); } o.AppendLine("      " + all); check(dup == 0, "aucun nom en double dans la liste (" + dup + ")");
                int nb = -1; for (int i = 0; i < what.Items.Count && nb < 0; i++) if (what.Items[i].ToString().StartsWith("NB")) nb = i; what.SelectedIndex = nb; pause(50); press(w, "Ajouter"); check(li.Items.Count == 6 && li.GetItemChecked(5), "action ajoutée : " + li.Items[5]); pause(100); Shot(w, "c-form2"); press(w, "OK");
                check(Contest.Allowed && ContestButton.Here, "OK : bouton à l'écran"); pause(200); ContestButton b0 = ContestButton.One; Shot(b0, "c-gris"); for (int s = 0; s < 3; s += 2) { Contest.Size = s; ContestButton.Put(true); Shot(b0, "c-gris" + s); } Contest.Size = 1; ContestButton.Put(true); check(b0.TopMost && !b0.ShowInTaskbar, "toujours au premier plan, pas dans la barre des tâches");
                // couleurs : Annuler ne change rien, OK les applique au bouton à l'écran, « Couleurs d'origine » les rend ; la couleur est lue dans l'image du bouton
                Func<Color> back = delegate { using (Bitmap b = new Bitmap(b0.Width, b0.Height)) { b0.DrawToBitmap(b, new Rectangle(0, 0, b.Width, b.Height)); return b.GetPixel(b.Width / 2, b.Height / 7); } }; Color was = back(); Color?[] mine = { Color.FromArgb(20, 90, 160), Color.FromArgb(255, 240, 120), Color.FromArgb(0, 120, 60), Color.Black };
                foreach (string end in new string[] { "Annuler", "OK" }) { ContestButton.Settings(); pause(150); w = form(); w.TestCols(mine); pause(80); if (end == "OK") Shot(w, "c-form4"); press(w, end); Color now = back(); check((now.ToArgb() == (end == "OK" ? mine[0].Value : was).ToArgb()), "couleurs, " + end + " : arrière-plan " + now); } Shot(b0, "c-couleur");
                if (vl != null) { b0.TestMouse(MouseButtons.Left); wait(delegate { return !Contest.Busy; }, 15000); pause(200); check(back().ToArgb() == mine[2].Value.ToArgb(), "couleurs de Prio Phone"); Shot(b0, "c-couleur-on"); b0.TestMouse(MouseButtons.Left); wait(delegate { return !Contest.Busy; }, 15000); pause(200); }
                check(Cfg.Get("contest.col.fond", "") == "145AA0" && ContestButton.Cols[1].Value.ToArgb() == mine[1].Value.ToArgb(), "couleurs mémorisées"); ContestButton.Settings(); pause(150); press(form(), "Couleurs d'origine"); press(form(), "OK"); check(back().ToArgb() == was.ToArgb() && Cfg.Get("contest.col.fond", "") == "", "couleurs d'origine remises");
                if (vl != null)
                {
                    Dictionary<string, string> a = Mem(vl); b0.TestMouse(MouseButtons.Left); check(Contest.On, "clic : Prio Phone"); wait(delegate { return !Contest.Busy; }, 15000); pause(300); Shot(b0, "c-rouge"); o.AppendLine("      " + Diff(a, Mem(vl), true)); check(Contest.Fault == "", "aucune action refusée (" + Contest.Fault + ")"); Shot(owner, "c-face");
                    b0.TestMouse(MouseButtons.Left); wait(delegate { return !Contest.Busy; }, 15000); pause(300); string z = Diff(a, Mem(vl)); check(!Contest.On && z == "", "second clic : état d'avant [" + z + "]");
                    for (int i = 0; i < 7; i++) { b0.TestMouse(MouseButtons.Left); pause(i * 40); } for (int i = 0; i < 3 && Contest.On; i++) { b0.TestMouse(MouseButtons.Left); pause(50); } wait(delegate { return !Contest.Busy; }, 15000); pause(300); z = Diff(a, Mem(vl)); check(!Contest.On && z == "", "clics rapides : état d'avant [" + z + "]");
                    b0.TestMouse(MouseButtons.Left); wait(delegate { return !Contest.Busy; }, 15000); Journal.ContestForm.Menu(owner, false); wait(delegate { return !Contest.Busy && !ContestButton.Here; }, 15000); z = Diff(a, Mem(vl)); check(!ContestButton.Here && !Contest.On && z == "", "« Contest » dans le menu, bouton rouge : bouton enlevé et état d'avant [" + z + "]"); Journal.ContestForm.Menu(owner, false); pause(150); check(ContestButton.Here, "« Contest » dans le menu : bouton revenu");
                    ContestButton.One.TestMouse(MouseButtons.Right); pause(200); check(form() != null && !Contest.On, "clic droit sur le bouton : ses réglages"); Shot(form(), "c-form3"); press(form(), "Annuler");
                    ContestButton.One.TestMouse(MouseButtons.Left); wait(delegate { return !Contest.Busy; }, 15000); check(Contest.On, "Prio Phone en marche, fermeture du programme");
                    owner.FormClosed += delegate { string y = Diff(a, Mem(vl)); check(!Contest.On && y == "", "programme fermé pendant Prio Phone : état d'avant [" + y + "]"); check(Contest.Shown && Cfg.Get("contest.save", "") == "", "le bouton reviendra au prochain démarrage, rien à reprendre"); System.IO.File.WriteAllText("contest.txt", o + (bad == 0 ? "TOUT PASSE" : bad + " ECHEC(S)")); };
                }
            }
            catch (Exception e) { bad++; o.AppendLine("ECHEC " + e); }
            System.IO.File.WriteAllText("contest.txt", o + (bad == 0 ? "TOUT PASSE" : bad + " ECHEC(S)") + " (avant fermeture)");
        }
    }
}
