using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Essais du VFO en service (HRL_ONLY=vfo), sur postes virtuels : le G90 ne connaît que « le VFO sélectionné » et « l'autre » ; les Yaesu ont un VFO A et un VFO B (commande VS) ; un poste Portable n'a qu'un afficheur.
    // Dans tous les cas, la molette, les flèches, la voix, le voyant « hors bande » et le suivi de bande de l'ampli doivent viser le VFO en service, et une case VFO A ou VFO B son propre VFO.
    public static class VfoTest
    {
        static bool Wait(Func<bool> f, int ms) { int t = 0; while (t < ms) { if (f()) return true; Thread.Sleep(30); t += 30; } return f(); }
        static HFreq Case(Rig r, string id) { return (HFreq)Any(r, id); }
        static HW Any(Rig r, string id) { HW w = Make.For(r.Def.Find(id)); w.Rig = r; w.Size = new Size(460, 120); w.Sync(); return w; }
        static void Digit(HFreq w) { w.Sync(); w.TestWheel(5, 1); }      // molette sur le chiffre des centaines de kHz : + 100 kHz

        // Essai au pixel (HRL_ONLY=chiffres) : sur chaque afficheur de fréquence de toutes les faces, les chiffres ne touchent pas l'indication du mode et restent dans le cadre
        static Rectangle Ink(int[] a, HW w)
        {
            int[] b = Shot(w); int W = w.Width, x0 = W, y0 = w.Height, x1 = -1, y1 = -1; for (int i = 0; i < b.Length; i++) { int p = a[i], q = b[i], d = 0; for (int s = 0; s < 24; s += 8) d += Math.Abs((p >> s & 255) - (q >> s & 255)); if (d <= 90) continue; x0 = Math.Min(x0, i % W); x1 = Math.Max(x1, i % W); y0 = Math.Min(y0, i / W); y1 = Math.Max(y1, i / W); }
            return x1 < 0 ? Rectangle.Empty : Rectangle.FromLTRB(x0, y0, x1 + 1, y1 + 1);
        }
        static int[] Shot(HW w)
        {
            using (Bitmap b = w.Render()) { System.Drawing.Imaging.BitmapData d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), System.Drawing.Imaging.ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppArgb); int[] p = new int[b.Width * b.Height]; System.Runtime.InteropServices.Marshal.Copy(d.Scan0, p, 0, p.Length); b.UnlockBits(d); return p; }
        }
        public static void Digits(Action<bool, string> check, Action<string> info)
        {
            int n = 0, bad = 0; float least = 99; string worst = "", old; List<RadioDef> all = new List<RadioDef>(Radios.All()); HashSet<string> drawn = new HashSet<string>();      // même taille, même nombre de chiffres et même mode : un seul dessin
            foreach (float s in new float[] { 0.7f, 0.9f, 1f, 1.5f }) foreach (RadioDef d in all) foreach (Ctl c in d.C)
            {
                if (c.K != Kind.Freq || c.Removed || c.Hidden || c.Fn == "bare") continue; Ctl m = d.Find(c.Ref); Rig r = new Rig(); r.Def = d; string id = c.Share.Length > 0 ? c.Share : c.Id, lab = "", code = null; if (m != null) foreach (Item it in m.ItemList) if ((it.Label ?? "").Length > lab.Length) { lab = it.Label; code = it.Code; } if (code == null) continue; n++; if (!drawn.Add(c.W + "x" + c.H + (d.MaxFreq >= 100000000 ? " 9 " : " 8 ") + lab + s)) continue;
                using (HW w = Make.For(c))
                {
                    w.Rig = r; w.Scale = s; w.Size = new Size((int)Math.Round(c.W * s), (int)Math.Round(c.H * s)); w.Sync(); int[] none = Shot(w); r.V[id] = new string('8', d.MaxFreq >= 100000000 ? 9 : 8); w.Sync(); Rectangle dig = Ink(none, w); r.V.TryRemove(id, out old); r.V[m.Id] = code; r.G90Modes[0] = r.G90Modes[1] = code; w.Sync(); Rectangle md = Ink(none, w); if (dig.IsEmpty || md.IsEmpty) { bad++; check(false, "chiffres : " + d.Key + "/" + c.Id + " : rien de dessiné"); continue; }
                    float gap = Math.Max(dig.X - md.Right, dig.Y - md.Bottom) / s; if (gap < least) { least = gap; worst = d.Key + "/" + c.Id + " [" + lab + "], échelle " + s; } if (gap >= 2.5 && dig.Bottom <= w.Height - 2) continue; if (++bad <= 12) check(false, "chiffres : " + d.Key + "/" + c.Id + " [" + lab + "], échelle " + s + " : écart " + gap.ToString("0.0") + ", mode " + md + ", chiffres " + dig + ", afficheur " + w.Size);
                }
            }
            check(n > 1000 && bad == 0, "chiffres : " + bad + " afficheur(s) sur " + n + " où les chiffres touchent le mode ou le cadre"); info("  (info) chiffres : " + n + " afficheurs, " + drawn.Count + " dessins, plus petit écart " + least.ToString("0.0") + " (" + worst + ")");
        }

        // HRL_ONLY=molette (HRL_RADIO : postes, HRL_PART=2/6 : une part) : un clic dans la fenêtre d'un VFO le fait régler, lui et lui seul, par la molette, les flèches et les touches de bande ; sur un poste sans commande de choix, le clic n'envoie rien.
        // Les fréquences sont demandées au poste simulé, jamais à l'affichage.
        static long At(VirtualLink vl, Ctl c) { foreach (string s in vl.Sim.Input(c.Read).Split(';')) { System.Text.RegularExpressions.Match m = c.Rx.Match(s + ";"); long f; if (m.Success && long.TryParse(m.Groups["v"].Value, out f)) return f; } return -1; }
        static string VsAt(VirtualLink vl, RadioDef d) { Ctl v = d.Find("vs") ?? VoiceOrders.VfoCtl(d); foreach (string s in vl.Sim.Input(v.Read).Split(';')) { System.Text.RegularExpressions.Match x = v.Rx.Match(s + ";"); if (x.Success) foreach (Item i in v.AllItems) if (i.Match(x.Groups["v"].Value)) return i.Code; } return "?"; }      // VFO choisi, demandé au poste simulé : 0 = A, 1 = B
        public static void Dials(Action<bool, string> check, Action<string> info, List<RadioDef> radios)
        {
            Rig.NoGate = true; HW.NoSave = true; string err; int two = 0, single = 0;
            foreach (RadioDef d0 in radios)
            {
                RadioDef d = d0; d.LoadUser(); string key = d.Key; Ctl fa = d.Find("fa"), fb = d.Find("fb"), band = d.Find("band"); if (Radios.Fam(key) == "g90") continue; if (fb == null) { Extra(check, info, d); continue; }
                HashSet<string> reads = new HashSet<string>(); foreach (Ctl c in d.C) foreach (string s in (c.Read ?? "").Split(';')) if (s.Length > 0) reads.Add(s + ";"); reads.Add(d.IdCmd); foreach (string s in (d.Init ?? "").Split(';')) reads.Add(s + ";");
                VirtualLink vl = new VirtualLink(d); Rig r = new Rig(); List<string> sent = new List<string>(); r.Log += delegate(string s, bool tx) { if (tx && !reads.Contains(s)) lock (sent) sent.Add(s); }; check(r.Connect(d, vl, out err), key + " : connexion virtuelle");
                Ctl vs = VoiceOrders.VfoCtl(d), fr = d.Find("fr") ?? d.Find("fn"), ms = d.Find("vsel"); string cmd = fr != null ? fr.Read.Substring(0, 2) : null;
                if (!Wait(delegate { return r.GetL("fa") > 0 && r.GetL("fb") > 0 && ((vs == null && fr == null) || r.VsNow() != null); }, 12000)) { check(false, key + " : fréquences ou VFO en service non lus (" + r.GetL("fa") + " / " + r.GetL("fb") + " / " + r.VsNow() + ")"); r.Disconnect(); continue; }
                long a = At(vl, fa), b = At(vl, fb), st; if (!long.TryParse(r.Get("step") ?? "", out st) || st < 1) st = 100; Func<string> seen = delegate { return " (A " + At(vl, fa) + ", B " + At(vl, fb) + ")"; }; Func<bool> ok = delegate { return At(vl, fa) == a && At(vl, fb) == b; };
                HDial dw = (HDial)Any(r, "dial"), dw2 = d.Find("dial2") != null ? (HDial)Any(r, "dial2") : null; HRow hr = band != null && band.K == Kind.Choice ? Any(r, "band") as HRow : null;
                Action<bool, string> dial = delegate(bool onB, string when) { dw.TestBump(7); if (onB && dw2 == null) b += 7 * st; else a += 7 * st; check(Wait(ok, 2500), key + ", " + when + " : la molette règle le VFO " + (onB && dw2 == null ? "B" : "A") + seen()); if (dw2 != null) { dw2.TestBump(5); b += 5 * st; check(Wait(ok, 2500), key + ", " + when + " : la molette SUB règle le VFO B" + seen()); } };
                Action<bool, string> arrows = delegate(bool onB, string when) { Ctl t = r.TuneFreq; r.Set(t, (r.GetL(t.Id) + 1000).ToString()); if (onB) b += 1000; else a += 1000; check(Wait(ok, 2500), key + ", " + when + " : les flèches règlent le VFO " + (onB ? "B" : "A") + seen()); };
                Action<bool, string> keys = delegate(bool onB, string when)
                {   // touche d'une autre bande : elle change le VFO réglé, l'autre ne bouge pas, et elle reste allumée
                    if (hr == null) return; string now = Radios.BandId(onB ? b : a); Item key2 = null; foreach (Item it in band.AllItems) { bool o; long hz = Radios.BandHz(band.AllItems, it, out o); if (hz > 0 && hz < d.MaxFreq && Radios.BandId(hz) != now && Radios.BandId(hz) != "-1") { key2 = it; break; } } if (key2 == null) return;
                    lock (sent) sent.Clear(); r.Set(band, key2.Code); bool bs = band.Set.StartsWith("BS"), moved = Wait(delegate { long f = At(vl, onB ? fb : fa); return f != (onB ? b : a); }, bs && d.Catalog != null ? 300 : 2500); string q; lock (sent) q = string.Join(" ", sent.ToArray());
                    if (bs && d.Catalog != null && !(onB && vs == null)) { check(q.Contains("BS") && !q.Contains("FA") && !q.Contains("FB") && ok(), key + ", " + when + " : touche de bande envoyée au poste, qui l'applique au VFO en service [" + q + "]"); return; }
                    if (onB) b = At(vl, fb); else a = At(vl, fa); bool other; long want = Radios.BandHz(band.AllItems, key2, out other); check(moved && ok() && Radios.BandId(onB ? b : a) == Radios.BandId(want), key + ", " + when + " : la touche " + key2.Label + " change le VFO " + (onB ? "B" : "A") + seen() + " [" + q + "]");
                    check(Wait(delegate { string lit = hr.Lit; Item on = Array.Find(band.AllItems, delegate(Item x) { return x.Code == lit; }); return on != null && on.Label == key2.Label; }, 3000), key + ", " + when + " : la touche " + key2.Label + " est allumée (" + hr.Lit + ")");
                };
                if (vs != null) r.Set(vs, "0"); Wait(delegate { return (r.VsNow() ?? "0") == "0"; }, 3000);
                if (!fb.Removed)
                {   // deux fenêtres
                    two++; HFreq wa = Case(r, "fa"), wb = Case(r, "fb"); Func<string> frame = delegate { wa.Sync(); wb.Sync(); return wa.Chosen && wb.Chosen ? "A et B" : wa.Chosen ? "A" : wb.Chosen ? "B" : "aucun"; }; check(frame() == "A", key + " : au départ, cadre jaune sur " + frame()); dial(false, "départ");
                    for (int tour = 0; tour < 2; tour++) foreach (string id in new string[] { "fb", "fa" })
                    {
                        bool onB = id == "fb"; string n = onB ? "B" : "A", t = "clic " + (tour == 0 ? "gauche" : "droit") + " dans la fenêtre " + n; if (tour == 1 && !onB) t = "retour sur la fenêtre A"; HFreq w = onB ? wb : wa; w.Sync(); lock (sent) sent.Clear();
                        FreqPad.Fake = delegate(double k, double max) { return null; }; w.TestDigit(3, tour == 1 && onB ? MouseButtons.Right : MouseButtons.Left); FreqPad.Fake = null; Thread.Sleep(180); string q; lock (sent) q = string.Join(" ", sent.ToArray());
                        check(ok() && frame() == n, key + ", " + t + " : cadre jaune sur " + frame() + ", aucune fréquence changée" + seen()); check(vs != null ? q.Contains(Tpl.Fill(vs.Set, onB ? "1" : "0")) : q.Length == 0, key + ", " + t + (vs != null ? " : le poste passe sur ce VFO [" : " : rien n'est envoyé au poste [") + q + "]");
                        dial(onB, t); arrows(onB, t); if (tour == 0) { w.Sync(); Wait(delegate { w.Sync(); return w.Shown == (onB ? b : a); }, 2500); w.TestDigit(3, MouseButtons.Left); if (onB) b += 1000; else a += 1000; check(Wait(ok, 2500), key + ", " + t + " : le clic suivant change le chiffre" + seen()); keys(onB, t); dial(onB, t + ", après la touche de bande"); }
                        if (vs != null) { if (d.Fk == "ft2000" && onB) Thread.Sleep(1300); if (d.Fk == "ft2000" || d.Fk == "ftdx9000") check(Wait(delegate { return At(vl, d.Find("split")) == (onB ? 1 : 0) && r.TxVfo == (onB ? "1" : "0"); }, 3000), key + ", " + t + " : l'émission passe sur le même VFO (FT " + At(vl, d.Find("split")) + ")"); check(Wait(delegate { return VsAt(vl, d) == (onB ? "1" : "0"); }, 1500) && r.VsNow() == (onB ? "1" : "0") && frame() == n, key + ", " + t + " : le poste reste sur le VFO " + n + " (VS " + r.VsNow() + ", cadre " + frame() + ")"); }
                    }
                    if (fr != null)
                    {   // Kenwood : le poste change lui-même de VFO (sa touche A / B)
                        vl.Sim.Input(cmd + "1;"); check(Wait(delegate { return r.VsNow() == "1" && frame() == "B"; }, 9000), key + ", VFO B choisi sur le poste : cadre jaune sur " + frame()); dial(true, "VFO B choisi sur le poste"); arrows(true, "VFO B choisi sur le poste"); keys(true, "VFO B choisi sur le poste"); check(r.ActiveFreq == fb, key + " : VFO en service = B");
                        wa.Sync(); wa.TestDigit(3, MouseButtons.Left); check(frame() == "A" && ok(), key + ", poste sur B, clic dans la fenêtre A : cadre jaune sur " + frame()); dial(false, "poste sur B, clic dans la fenêtre A"); check(r.ActiveFreq == fb, key + " : le VFO en service est toujours B");
                        vl.Sim.Input(cmd + "0;"); check(Wait(delegate { return r.VsNow() == "0" && frame() == "A"; }, 9000), key + ", VFO A choisi sur le poste : cadre jaune sur " + frame()); wb.Sync(); wb.TestDigit(3, MouseButtons.Left); check(frame() == "B", key + " : clic dans la fenêtre B, cadre jaune sur " + frame()); r.Set(fr, "0"); check(frame() == "A", key + " : une touche de choix du VFO l'emporte sur la fenêtre cliquée (" + frame() + ")"); dial(false, "touche VFO A");
                    }
                    if (ms != null) { bool fix = fa.Set.StartsWith("2500"); r.Set(ms, "D1"); check(frame() == (fix ? "B" : "A"), key + ", touche SUB : cadre jaune sur " + frame()); dial(fix, "touche SUB"); check(r.ActiveFreq == fa, key + " : VFO en service (ampli, hors bande) = MAIN"); r.Set(ms, "D0"); check(frame() == "A", key + ", touche MAIN : cadre jaune sur " + frame()); dial(false, "touche MAIN"); }
                    Ctl sw = d.Find("swap"); if (sw != null && vs == null && sw.K == Kind.Action) { wb.Sync(); wb.TestDigit(3, MouseButtons.Left); string was = frame(); r.Set(sw, null); check(was == "B" && frame() == "A", key + ", touche " + sw.Label + " : cadre jaune sur " + frame()); }
                    if (r.TxVfo != null)
                    {   // en émission, le rouge est sur le VFO qui émet, et l'ampli suit sa fréquence ; le jaune ne bouge pas
                        Ctl ptt = d.Find("ptt"), tx = d.Fk == "ft2000" || d.Fk == "ftdx9000" ? d.Find("split") : d.Find("ft"); if (vs != null) r.Set(vs, "0"); foreach (bool onB in new bool[] { true, false }) { r.Set(tx, tx.K == Kind.Toggle ? (onB ? tx.OnSend : tx.OffSend) : onB ? "1" : "0"); string old = r.Get("ptt"); r.V["ptt"] = ptt.OnSend; wa.Sync(); wb.Sync(); bool ra = wa.OnAir, rb = wb.OnAir; r.V["ptt"] = old ?? ptt.OffSend; check(ra == !onB && rb == onB && frame() == "A" && r.TxFreq == (onB ? fb : fa), key + ", émission sur " + (onB ? "B" : "A") + " : rouge sur " + (ra ? "A" : "") + (rb ? "B" : "") + ", jaune sur " + frame()); }
                    }
                }
                else
                {   // une seule fenêtre : elle montre le VFO réglé
                    single++; HFreq w = Case(r, "fa"); Action<bool, string> all = delegate(bool onB, string when)
                    {
                        check(Wait(delegate { w.Sync(); return w.Side == (onB ? "fb" : "fa") && w.Chosen && w.Shown == (onB ? b : a); }, 9000), key + ", " + when + " : l'afficheur montre le VFO " + (onB ? "B" : "A") + " (" + w.Side + " " + w.Shown + ")"); dial(onB, when); arrows(onB, when); keys(onB, when);
                        Wait(delegate { w.Sync(); return w.Shown == (onB ? b : a); }, 2500); w.TestDigit(3, MouseButtons.Left); if (onB) b += 1000; else a += 1000; check(Wait(ok, 2500), key + ", " + when + " : un clic sur un chiffre le change" + seen());
                    };
                    all(false, "départ"); Action<string, string> go = null, back = null; if (vs != null) go = back = delegate(string v, string x) { r.Set(vs, v); }; else if (fr != null) go = delegate(string v, string x) { vl.Sim.Input(cmd + v + ";"); }; else if (ms != null && fa.Set.StartsWith("2500")) go = delegate(string v, string x) { r.Set(ms, v == "1" ? "D1" : "D0"); };
                    if (go != null) { go("1", ""); all(true, "VFO B"); go("0", ""); all(false, "retour sur A"); }
                }
                r.Disconnect();
            }
            info("  (info) molette : " + two + " postes à deux fenêtres, " + single + " à une seule"); HW.NoSave = false;
        }
        // HRL_ONLY=charge : la fenêtre principale remet d'abord chaque commande à ses valeurs d'origine (LoadUser) ; une commande ajoutée sans elles y serait vidée. Aucune ne doit changer.
        static bool Loads(Action<bool, string> check, RadioDef d)
        {
            Dictionary<Ctl, string> made = new Dictionary<Ctl, string>(); foreach (Ctl c in d.C) made[c] = c.Sig; d.LoadUser(); List<string> lost = new List<string>(); foreach (Ctl c in d.C) { string w; if (!made.TryGetValue(c, out w)) lost.Add(c.Id + " [ajoutée]"); else if (w != c.Sig) lost.Add(c.Id + " [" + w + "] -> [" + c.Sig + "]"); }
            check(lost.Count == 0, d.Key + " : " + lost.Count + " commande(s) changée(s) par le chargement de la disposition : " + string.Join(" ; ", lost.ToArray())); return lost.Count == 0;
        }
        public static void Loads(Action<bool, string> check, Action<string> info, List<RadioDef> radios) { int n = 0, bad = 0; foreach (RadioDef d in radios) { n++; if (!Loads(check, d)) bad++; } info("  (info) chargement : " + n + " faces, " + bad + " où une commande change"); }
        // HRL_ONLY=spot (HRL_RADIO, HRL_PART) : un clic sur un spot règle le VFO que le poste écoute, fréquence et mode, l'autre ne bouge pas ; un double clic, le VFO B ; et le journal propose la fréquence et le mode du VFO en service.
        // Fréquences et modes sont demandés au poste simulé, jamais à l'affichage.
        static string Mode(VirtualLink vl, Ctl m) { foreach (string s in vl.Sim.Input(m.Read).Split(';')) { System.Text.RegularExpressions.Match x = m.Rx.Match(s + ";"); if (x.Success) return Name(m, x.Groups["v"].Value); } return "?"; }
        static string Name(Ctl m, string v) { foreach (Item i in m.AllItems) if (i.Match(v)) return i.Label; return "?"; }
        public static void Spots(Action<bool, string> check, Action<string> info, List<RadioDef> radios)
        {
            Rig.NoGate = true; HW.NoSave = true; string err; int one = 0, two = 0, both = 0, local = 0; SortedDictionary<string, string> logs = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (RadioDef d0 in radios)
            {
                RadioDef d = d0; string key = d.Key; bool g90 = Radios.Fam(key) == "g90"; Ctl fa = d.Find("fa"), fb = d.Find("fb"), m0 = d.Find("md0"), vs = VoiceOrders.VfoCtl(d), fr = d.Find("fr") ?? d.Find("fn"), ms = d.Find("vsel"), sw = d.Find("swap"); if (fa == null) continue;
                Loads(check, d);
                foreach (string id in new string[] { "md0", "md1" }) { Ctl m = d.Find(id); if (m != null && m.K == Kind.Choice) foreach (Item i in m.AllItems) logs[i.Label] = Journal.RigState.LogMode(i.Label); }
                VirtualLink vl = new VirtualLink(d); Rig r = new Rig(); check(r.Connect(d, vl, out err), key + " : connexion virtuelle");
                if (!Wait(delegate { return !r.Loading && r.GetL("fa") > 0 && (fb == null || r.GetL("fb") > 0) && (m0 == null || r.Get("md0") != null) && ((vs == null && fr == null) || fb == null || r.VsNow() != null); }, 25000)) { check(false, key + " : fréquence, mode ou VFO en service non lus (" + r.GetL("fa") + " / " + r.Get("md0") + " / " + r.VsNow() + ")"); r.Disconnect(); continue; }
                if (vs != null) { r.Set(vs, "0"); Wait(delegate { return (r.VsNow() ?? "0") == "0"; }, 3000); }
                long a = At(vl, fa), b = fb != null ? At(vl, fb) : 0; int n = 0; Func<string> seen = delegate { return " (A " + At(vl, fa) + ", B " + (fb != null ? At(vl, fb) : 0) + ")"; }; Func<bool> ok = delegate { return At(vl, fa) == a && (fb == null || At(vl, fb) == b); };
                Func<Ctl, Ctl> md = delegate(Ctl f) { return (string.IsNullOrEmpty(f.Ref) ? null : d.Find(f.Ref)) ?? m0; }; Func<Ctl, string, bool> has = delegate(Ctl m, string w) { return m != null && !string.IsNullOrEmpty(m.Set) && Array.Exists(m.ItemList, delegate(Item i) { return Journal.RigState.LogMode(i.Label) == w && i.Label.LastIndexOf(' ') < 2; }); };
                // onB : le spot doit aller sur le VFO B ; log : le journal doit proposer le VFO B
                Action<bool, bool, string> spot = delegate(bool onB, bool log, string when)
                {
                    foreach (string w in new string[] { "CW", "USB" })
                    {
                        Ctl f = onB ? fb : fa, m = md(f); long hz = (onB ? b : a) + 12300 + 100 * n++; if (hz > d.MaxFreq) hz = (onB ? b : a) - 12300 - 100 * n; if (onB) b = hz; else a = hz; r.Spot(hz, w); check(Wait(ok, 3000), key + ", " + when + " : le spot règle le VFO " + (onB ? "B" : "A") + seen() + ", attendu A " + a + ", B " + b);
                        if (has(m, w)) { string got = "?"; check(Wait(delegate { got = string.IsNullOrEmpty(m.Read) ? Name(m, r.Get(m.Id) ?? "") : Mode(vl, m); return Journal.RigState.LogMode(got) == w; }, 3000), key + ", " + when + " : mode " + w + " du spot (" + m.Id + " = " + got + ")"); }
                        Ctl lf = log ? fb : fa, lm = md(lf); check(Wait(delegate { return r.ActiveHz == (log ? b : a); }, 3000), key + ", " + when + " : le journal propose " + r.ActiveHz + ", VFO " + (log ? "B" : "A") + " = " + (log ? b : a)); if (log == onB && has(lm, w)) check(Wait(delegate { return Journal.RigState.LogMode(r.ModeName) == w; }, 3000), key + ", " + when + " : le journal propose le mode " + r.ModeName + " au lieu de " + w);
                        check(r.TuneFreq == f, key + ", " + when + " : la molette règle ensuite le VFO du spot (" + (r.TuneFreq != null ? r.TuneFreq.Id : "rien") + ")");
                    }
                };
                spot(false, false, "départ"); r.Spot(d.MaxFreq + 1000000, "CW"); r.Spot(0, "CW"); Thread.Sleep(150); check(ok(), key + " : spot hors des limites du poste, rien ne change" + seen());
                if (fb == null) { one++; r.Disconnect(); continue; } two++;
                if (g90)
                {   // « VFO sélectionné » et « l'autre » : le spot va toujours sur le premier, le double clic sur le VFO B, sélectionné ou non
                    long c = b + 5000; r.Spot(d.Find(r.Vfo("fb")), c, "CW"); b = c; check(Wait(ok, 3000), key + ", VFO A choisi, double clic : l'autre VFO est réglé" + seen()); if (sw != null) { r.Set(sw, null); c = a; a = b; b = c; check(Wait(ok, 3000), key + ", touche A ⇄ B" + seen()); spot(false, false, "VFO B choisi"); a += 5000; r.Spot(d.Find(r.Vfo("fb")), a, "CW"); check(Wait(ok, 3000), key + ", VFO B choisi, double clic : c'est lui qui est réglé" + seen()); }
                    r.Disconnect(); continue;
                }
                // double clic : VFO B, sans toucher au mode du VFO A
                Ctl ma = md(fa), mb = md(fb); string was = Mode(vl, ma), old = Mode(vl, mb); b += 25000; r.Spot(fb, b, "CW"); check(Wait(ok, 3000), key + ", double clic : le VFO B est réglé" + seen()); Thread.Sleep(250); check(Mode(vl, ma) == was, key + ", double clic : le mode du VFO A passe de " + was + " à " + Mode(vl, ma));
                if (mb != ma && has(mb, "CW") && !mb.Set.StartsWith("OM")) check(Journal.RigState.LogMode(Mode(vl, mb)) == "CW", key + ", double clic : mode du VFO B " + old + " -> " + Mode(vl, mb));
                // fenêtre B seulement cliquée : le poste écoute toujours le VFO A
                if (vs == null && !fb.Removed) { local++; r.Pick("fb"); check(r.TuneFreq == fb && r.ActiveHz == a, key + ", clic dans la fenêtre B : la molette règle " + r.TuneFreq.Id + ", le journal propose " + r.ActiveHz + seen()); spot(false, false, "clic dans la fenêtre B, puis un spot"); }
                // le poste passe sur le VFO B (sa touche, ou la nôtre)
                Action<string> go = null; if (vs != null) go = delegate(string v) { r.Set(vs, v); }; else if (fr != null) go = delegate(string v) { vl.Sim.Input(fr.Read.Substring(0, 2) + v + ";"); }; else if (ms != null && fa.Set.StartsWith("2500")) go = delegate(string v) { r.Set(ms, v == "1" ? "D1" : "D0"); };
                if (go != null)
                {
                    bool sub = vs == null && fr == null; both++; go("1"); if (!sub) check(Wait(delegate { return r.VsNow() == "1"; }, 9000), key + " : VFO B en service"); Thread.Sleep(sub ? 200 : 0); spot(true, !sub, sub ? "touche SUB" : "VFO B en service"); if (vs != null) { Thread.Sleep(300); check(VsAt(vl, d) == "1" && r.VsNow() == "1", key + ", VFO B en service : le poste y reste après le spot (VS " + VsAt(vl, d) + ")"); }
                    if (!fb.Removed && vs == null) { r.Pick("fa"); check(r.TuneFreq == fa, key + ", VFO B en service, clic dans la fenêtre A"); spot(true, !sub, "VFO B en service, clic dans la fenêtre A, puis un spot"); }
                    go("0"); if (!sub) check(Wait(delegate { return r.VsNow() == "0"; }, 9000), key + " : retour au VFO A"); spot(false, false, "retour au VFO A");
                }
                r.Disconnect();
            }
            List<string> t = new List<string>(); foreach (KeyValuePair<string, string> p in logs)
            {
                string l = p.Key.ToUpperInvariant(); if (l.StartsWith("B ")) l = l.Substring(2); string w = l.StartsWith("CW") ? "CW" : l.StartsWith("RTTY") || l.StartsWith("FSK") ? "RTTY" : System.Text.RegularExpressions.Regex.IsMatch(l, "DATA|PKT|DIG|PSK|USER|C4FM|DSB|^D[VD]$|-D\\d?$") ? "" : null; if (w != null) check(p.Value == w, "journal, mode « " + p.Key + " » : " + p.Value + " au lieu de " + w); else check(p.Value.Length > 0, "journal, mode « " + p.Key + " » non reconnu"); t.Add(p.Key + (p.Value == p.Key ? "" : p.Value.Length > 0 ? "=" + p.Value : "=(gardé)"));
            }
            info("  (info) spot : " + one + " postes à un VFO, " + two + " à deux, dont " + both + " qui passent sur le B et " + local + " où un clic dans la fenêtre B reste dans HamRadioLink"); info("  (info) spot, modes du journal : " + string.Join(", ", t.ToArray())); HW.NoSave = false;
        }
        // afficheurs en plus (FT-847 et FT-736R, satellites) : cliqué, chacun est réglé par la molette dès qu'il a une fréquence
        static void Extra(Action<bool, string> check, Action<string> info, RadioDef d)
        {
            List<Ctl> l = d.C.FindAll(delegate(Ctl c) { return c.K == Kind.Freq && c.Id != "fa" && !c.Removed; }); if (l.Count == 0) return; string err; VirtualLink vl = new VirtualLink(d); Rig r = new Rig(); check(r.Connect(d, vl, out err), d.Key + " : connexion virtuelle"); Wait(delegate { return r.GetL("fa") > 0; }, 9000);
            HFreq wa = Case(r, "fa"); HDial dw = (HDial)Any(r, "dial"); foreach (Ctl c in l)
            {
                HFreq w = Case(r, c.Id); w.TestDigit(3, MouseButtons.Left); if (r.GetL(c.Id) <= 0) check(r.TuneFreq.Id == "fa", d.Key + "/" + c.Id + " : sans fréquence, la molette reste au VFO"); r.Set(c, "145900000"); Thread.Sleep(300); w.Sync(); wa.Sync(); wa.TestDigit(3, MouseButtons.Left); wa.Sync(); long a = r.GetL("fa"); w.TestDigit(3, MouseButtons.Left); w.Sync(); wa.Sync();
                check(w.Chosen && !wa.Chosen, d.Key + "/" + c.Id + " : clic, cadre jaune sur cet afficheur"); long st; if (!long.TryParse(r.Get("step") ?? "", out st) || st < 1) st = 100; dw.TestBump(5); check(r.GetL(c.Id) == 145900000 + 5 * st && r.GetL("fa") == a, d.Key + "/" + c.Id + " : la molette règle cet afficheur (" + r.GetL(c.Id) + "), pas le VFO (" + r.GetL("fa") + ")");
            }
            r.Disconnect(); info("  (info) molette : " + d.Key + ", " + l.Count + " afficheurs en plus");
        }

        public static void Run(Action<bool, string> check, Action<string> info)
        {
            Rig.NoGate = true; HW.NoSave = true; string err;

            // ---- Xiegu G90
            string only = Environment.GetEnvironmentVariable("HRL_VFO") ?? "g90,g90-portable,ft2000,ft2000-portable,ftdx101,ftdx101-portable,ftx1"; string[] all = only.Split(',');      // HRL_VFO : postes à essayer
            foreach (string key in Array.FindAll(all, delegate(string k) { return Radios.Fam(k) == "g90"; }))
            {
                RadioDef d = Radios.ByKey(key); if (d == null) { info("pas de poste " + key); continue; } VirtualLink vl = new VirtualLink(d); Rig r = new Rig(); check(r.Connect(d, vl, out err), key + " : connexion virtuelle"); Func<string, string> ask = delegate(string q) { return vl.Sim.Input(q).TrimEnd(';'); };
                Func<long> sel = delegate { return long.Parse(ask("03;").Substring(2)); }, oth = delegate { return long.Parse(ask("2501;").Substring(4)); };
                Wait(delegate { return r.GetL("fa") > 0 && r.GetL("fb") > 0; }, 6000); long a = 14074000, b = 7074000; check(sel() == a && oth() == b && r.GetL("fa") == a && r.GetL("fb") == b, key + " : départ, VFO A 14074, VFO B 7074");
                Ctl sw = d.Find("swap"); info(key + " : cases " + (d.Find("fa").Removed ? "" : "A ") + (d.Find("fb").Removed ? "" : "B ") + ", touche A ⇄ B " + (sw == null ? "absente" : sw.Removed ? "retirée" : "présente")); if (sw == null) continue;
                for (int q = 0; q < 2; q++)
                {
                    bool vb = q == 1; string t = key + ", VFO " + (vb ? "B" : "A") + " en service : ";
                    if (vb) { r.Set(sw, null); check(Wait(delegate { return r.G90B && r.GetL("fa") == b && r.GetL("fb") == a; }, 4000), t + "relu (" + r.GetL("fa") + " / " + r.GetL("fb") + ")"); }
                    Func<long> now = delegate { return vb ? b : a; }; Action<long> plus = delegate(long n) { if (vb) b += n; else a += n; };
                    Func<bool> ok = delegate { return sel() == (vb ? b : a) && oth() == (vb ? a : b); }; Func<string> seen = delegate { return " (sélectionné " + sel() + ", autre " + oth() + ")"; };
                    HDial dw = (HDial)Any(r, "dial"); dw.TestBump(10); long st; if (!long.TryParse(r.Get("step") ?? "", out st)) st = 100; plus(10 * st); check(Wait(ok, 1500), t + "la molette règle le VFO en service" + seen());
                    r.Set(r.ActiveFreq, (now() + 1000).ToString()); plus(1000); check(Wait(ok, 1500) && r.ActiveHz == now(), t + "les flèches et les raccourcis règlent le VFO en service" + seen());
                    r.Set(d.Find("fa"), (now() + 2000).ToString()); plus(2000); check(Wait(ok, 1500), t + "un logiciel qui règle la fréquence règle celle qu'il lit" + seen());
                    string got = r.SetRead(VoiceText.FreqCtl(r), (now() + 3000).ToString(), 3000); plus(3000); check(ok() && Rig.Same(r.ActiveFreq, got, now().ToString()), t + "un ordre parlé règle le VFO en service" + seen() + ", relu " + got);
                    bool one = d.Find("fb").Removed; check(r.FreqCase(r.ActiveFreq.Id) == (vb && !one ? "fb" : "fa"), t + "le verrou est celui de la case qui montre ce VFO");
                    if (one) { Thread.Sleep(950); HFreq w = Case(r, "fa"); check(w.Side == (vb ? "fb" : "fa") && w.Shown == now(), t + "l'afficheur unique montre le VFO en service (" + w.Side + " " + w.Shown + ")"); Digit(w); plus(100000); check(Wait(ok, 1500), t + "l'afficheur unique règle le VFO en service" + seen()); }
                    else foreach (string id in new string[] { "fa", "fb" })
                    {   // chaque case garde son VFO : affichage, et réglage à la molette sur un chiffre
                        Thread.Sleep(950); HFreq w = Case(r, id); Wait(delegate { w.Sync(); return w.Shown == (id == "fa" ? a : b); }, 2500); check(w.Shown == (id == "fa" ? a : b), t + "la case " + (id == "fa" ? "A" : "B") + " montre " + w.Shown); Digit(w); if (id == "fa") a += 100000; else b += 100000; check(Wait(ok, 1500), t + "la case " + (id == "fa" ? "A" : "B") + " règle son VFO" + seen());
                    }
                    // hors bande : le VFO en service, pas l'autre
                    Ctl led = new Ctl(); led.K = Kind.Led; led.Cond = "outband"; long k0 = now(); r.Set(d.Find("fa"), "15000000"); check(LedCond.Eval(r, led), t + "voyant hors bande allumé à 15 MHz"); r.Set(d.Find("fa"), k0.ToString()); r.Set(d.Find("fb"), "15000000"); check(!LedCond.Eval(r, led), t + "voyant éteint quand seul l'autre VFO est hors bande"); r.Set(d.Find("fb"), (vb ? a : b).ToString()); Thread.Sleep(400); check(Wait(ok, 1500), t + "fréquences remises" + seen());
                }
                r.Disconnect();
            }

            // ---- Yaesu à VFO A / B, et sa version Portable
            foreach (string key in Array.FindAll(all, delegate(string k) { return Radios.Fam(k) != "g90"; }))
            {
                RadioDef d = Radios.ByKey(key); if (d == null) { info("pas de poste " + key); continue; } VirtualLink vl = new VirtualLink(d); Rig r = new Rig(); check(r.Connect(d, vl, out err), key + " : connexion virtuelle"); Wait(delegate { return r.GetL("fa") > 0 && r.GetL("fb") > 0 && r.VsNow() != null; }, 9000);
                Ctl vs = VoiceOrders.VfoCtl(d); if (vs == null || r.VsNow() == null) { info(key + " : pas de choix du VFO"); r.Disconnect(); continue; } Func<string, long> ask = delegate(string q) { return long.Parse(vl.Sim.Input(q + ";").TrimEnd(';').Substring(2)); };
                r.Set(vs, "1"); check(Wait(delegate { return r.VsNow() == "1"; }, 3000), key + " : VFO B en service"); long a = ask("FA"), b = ask("FB");
                r.Set(r.ActiveFreq, (b + 1000).ToString()); b += 1000; check(Wait(delegate { return ask("FB") == b; }, 1500) && ask("FA") == a, key + " : les flèches règlent le VFO B (A " + ask("FA") + ", B " + ask("FB") + ")");
                if (Radios.IsPortable(key)) { Thread.Sleep(1000); HFreq w = Case(r, "fa"); check(w.Shown == b, key + " : l'afficheur unique montre le VFO B (" + w.Shown + ")"); Digit(w); b += 100000; check(Wait(delegate { return ask("FB") == b; }, 1500) && ask("FA") == a, key + " : l'afficheur unique règle le VFO qu'il montre (A " + ask("FA") + ", B " + ask("FB") + ")"); }
                Ctl led = new Ctl(); led.K = Kind.Led; led.Cond = "outband"; r.Set(r.ActiveFreq, "15000000"); check(LedCond.Eval(r, led), key + " : voyant hors bande sur le VFO B en service"); r.Set(r.ActiveFreq, "7100000"); r.Set(d.Find("fa"), "15000000"); check(!LedCond.Eval(r, led), key + " : voyant éteint quand seul le VFO A est hors bande"); check(r.ActiveHz == 7100000, key + " : fréquence suivie par l'ampli = VFO B"); r.Disconnect();
            }
            HW.NoSave = false;
        }
    }
}
