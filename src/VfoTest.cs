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
