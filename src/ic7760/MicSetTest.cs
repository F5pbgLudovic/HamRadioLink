using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace HamRadioLink.IC7760
{
    // Essai de la touche MIC SET dans la vraie fenêtre (action « mic7760 ») avec un poste virtuel : lecture, choix, changement fait sur le poste, voix, verrou, dispositions enregistrées par la 2.53
    public partial class MainForm
    {
        public string TestMicSet()
        {
            StringBuilder o = new StringBuilder(); int bad = 0; Action<bool, string> check = delegate(bool ok, string t) { if (!ok) bad++; o.AppendLine((ok ? "ok    " : "ECHEC ") + t); };
            Func<Func<bool>, int, int> wait = delegate(Func<bool> ok, int ms) { int t0 = Environment.TickCount; while (unchecked(Environment.TickCount - t0) < ms) { if (ok()) return unchecked(Environment.TickCount - t0); Application.DoEvents(); System.Threading.Thread.Sleep(10); } return -1; };
            int t1 = Environment.TickCount, last = t1; string gaps = "";      // trous de plus de 300 ms dans ce qui part vers le poste
            List<string> sent = new List<string>(); Action<string, bool> log = delegate(string s, bool tx) { if (!tx) return; int t = Environment.TickCount; if (unchecked(t - last) > 300) gaps += " " + unchecked(last - t1) + "->" + unchecked(t - t1) + " (" + (rig.Link == null ? "sans liaison" : rig.Link.GetHashCode().ToString()) + ")"; last = t; lock (sent) sent.Add(s); }; Func<string, int> count = delegate(string s) { lock (sent) return sent.FindAll(delegate(string x) { return x.Contains(s); }).Count; };
            Func<HamRadioLink.NavStop> stop = delegate { List<HamRadioLink.NavStop> l = new List<HamRadioLink.NavStop>(); NavStops(l, null); return l.Find(delegate(HamRadioLink.NavStop x) { return x.Name == "entrée micro"; }); };
            try
            {
                rig.Disconnect(); rig.Rx[0].V.Clear(); ShowMic(); check(bMicSet.Text == "MIC SET : ?" && stop() != null && stop().State == null, "sans poste : « " + bMicSet.Text + " », rien à dire"); bMicSet.NavStep(1); check(rig.MicSet == -1, "sans poste : + ne choisit rien au hasard");
                string err; VirtualLink vl = new VirtualLink(0xB2); rig.Log += log; rig.Connect(vl, 0xB2, out err); int ms = wait(delegate { return bMicSet.Text == "MIC SET : MIC"; }, 5000); check(ms >= 0, "réglage du poste lu tout seul après la connexion, en " + ms + " ms : " + bMicSet.Text);
                string[] show = { "MIC", "USB", "LINE-IN", "ACC", "MIC+USB", "MIC+LINE", "MIC+ACC", "MIC+USB+ACC", "MIC+LINE+ACC", "LAN" }, said = { "micro du poste", "U S B", "entrée ligne", "A C C", "micro du poste, U S B", "micro du poste, entrée ligne", "micro du poste, A C C", "micro du poste, U S B, A C C", "micro du poste, entrée ligne, A C C", "L A N" };
                using (Graphics g = CreateGraphics()) for (int i = 0; i < 10; i++)
                {
                    int v = i; ToolStripItem it = null; foreach (ToolStripItem x in MicMenu().Items) if (x.Enabled && x.Text == Rig.ModNames[v]) it = x; it.PerformClick(); string t = bMicSet.Text; ms = wait(delegate { return count("1A 05 01 29 0" + v + " FD") >= 1; }, 4000);
                    float w = g.MeasureString(t, T.Fn("Segoe UI Semibold", 8.5f)).Width, room = bMicSet.Width; check(t == "MIC SET : " + show[v] && ms >= 0 && stop().State == said[v] && w <= room, "menu, " + Rig.ModNames[v] + " : « " + t + " » (" + (int)w + " points sur " + (int)room + "), ordre envoyé en " + ms + " ms, dit « " + stop().State + " »");
                }
                wait(delegate { return false; }, 4500); check(bMicSet.Text == "MIC SET : LAN" && count("1A 05 01 29 FD") > 1, "relu dans le poste : le choix y est resté (" + bMicSet.Text + ", " + count("1A 05 01 29 FD") + " lectures)");
                vl.Radio.Receive(Civ.Build(0xB2, 0xE1, new byte[] { 0x1A, 0x05, 0x01, 0x29, 0x02 })); ms = wait(delegate { return bMicSet.Text == "MIC SET : LINE-IN"; }, 5000); check(ms >= 0, "changé sur le poste : la touche suit, en " + ms + " ms");
                string way = ""; SetMic(0); foreach (int d in new int[] { -1, 1, 1, 1, 1, 1, -1 }) { bMicSet.NavStep(d); way += bMicSet.Text.Substring(10) + " "; } check(way == "MIC USB LINE-IN ACC LAN LAN ACC ", "− + + + + + − : " + way); SetMic(6); bMicSet.NavStep(1); way = bMicSet.Text; SetMic(6); bMicSet.NavStep(-1); check(way + bMicSet.Text == "MIC SET : LANMIC SET : ACC", "depuis un mélange, + donne LAN et − donne ACC");
                way = ""; int on = 0; SetMic(9); foreach (ToolStripItem x in MicMenu().Items) { ToolStripMenuItem m = x as ToolStripMenuItem; way += m == null ? "| " : (m.Checked ? "*" : "") + m.Text + (m.Enabled ? "" : " (titre)") + " "; if (m != null && m.Checked) on++; } check(on == 1 && way.Contains("*LAN"), "menu : " + way);

                int clicks = 0; EventHandler eh = delegate { clicks++; }; bMicSet.Click += eh; bMicSet.Locked = true; bMicSet.PerformNav(); check(clicks == 0 && Cfg.Get("lock.micset", "") == "1" && stop().Locked, "verrouillée : le clic ne fait rien, verrou enregistré"); bMicSet.Locked = false; bMicSet.Click -= eh; check(Cfg.Get("lock.micset", "") == "0", "déverrouillée");
                Dictionary<Control, string> keys = new Dictionary<Control, string>(lockKeys); Control z = bMicSet.Parent; z.Controls.Remove(bMicSet); lockKeys.Clear(); lockN = 0; WalkLocks(this); int off = 0; foreach (KeyValuePair<Control, string> kv in lockKeys) if (keys[kv.Key].Split('.')[1] != kv.Value.Split('.')[1]) off++; check(off == 0 && keys.Count == lockKeys.Count + 1, "les verrous déjà enregistrés gardent leur touche (" + lockKeys.Count + " touches, " + off + " décalées)"); z.Controls.Add(bMicSet); lockKeys.Clear(); lockN = 0; WalkLocks(this);

                // dispositions telles que la 2.53 les enregistrait
                FreezeAll(); Action origin = delegate { foreach (KeyValuePair<Control, Orig> kv in origs) { if (kv.Key.Parent != kv.Value.P) kv.Key.Parent = kv.Value.P; snaps[kv.Key].B = kv.Value.B; ApplyOne(kv.Key); } };
                Func<Dictionary<Control, string>, int, string> old = delegate(Dictionary<Control, string> ch, int less) { StringBuilder sb = new StringBuilder("n=" + (paths.Count - less)); foreach (KeyValuePair<string, Control> kv in byPath) { if (kv.Value == bMicSet) continue; Rectangle b = origs[kv.Value].B; if (origs[kv.Value].P == z) b = Before254(b); string s; if (!ch.TryGetValue(kv.Value, out s)) s = b.X + "," + b.Y + "," + b.Width + "," + b.Height; sb.Append(';').Append(kv.Key).Append('=').Append(s); } return sb.ToString(); };
                Func<string> clash = delegate { Rectangle r = snaps[bMicSet].B; string s = new Rectangle(Point.Empty, snaps[z].B.Size).Contains(r) ? "" : "dehors "; foreach (Control c in z.Controls) if (c != bMicSet && snaps[c].B.IntersectsWith(r)) s += "sur " + c.Text + " "; return s; }; Func<bool, int> moved = delegate(bool was) { int k = 0; foreach (Control c in z.Controls) if (c != bMicSet && c != bPmax && !(c is Label) && snaps[c].B != (was ? Before254(origs[c].B) : origs[c].B)) k++; return k; };
                Dictionary<Control, string> chg = new Dictionary<Control, string>(); Rectangle kw = origs[kWidth].B; chg[kWidth] = kw.X + "," + (kw.Y + 6) + "," + kw.Width + "," + kw.Height; Cfg.Set("layout", old(chg, 1)); origin(); LoadSavedLayout();
                check(snaps[kWidth].B.Y == kw.Y + 6 && moved(false) == 0 && snaps[bPmax].B == origs[bPmax].B && snaps[bMicSet].B == MicPlace && clash() == "", "disposition 2.53, zone Émission d'origine : le reste est gardé, la zone prend sa nouvelle disposition (" + snaps[bMicSet].B + ")");
                chg.Clear(); chg[bPmax] = "290,158,100,28"; Cfg.Set("layout", old(chg, 1)); origin(); LoadSavedLayout(); check(snaps[bPmax].B == new Rectangle(290, 158, 100, 28) && moved(true) == 0 && clash() == "", "disposition 2.53, P.MAX déplacée : rien ne bouge, la touche va en " + snaps[bMicSet].B + " " + clash());
                string saved = SerializeLayout(); Rectangle place = snaps[bMicSet].B; Cfg.Set("layout", saved); origin(); LoadSavedLayout(); check(saved.StartsWith("n=" + paths.Count + ";") && snaps[bMicSet].B == place && snaps[bPmax].B.X == 290, "enregistrée par cette version, puis relue : inchangée");
                chg.Clear(); chg[bPmax] = "1700,700,100,28@s"; Cfg.Set("layout", old(chg, 1)); origin(); LoadSavedLayout(); check(bPmax.Parent == stage && moved(true) == 0 && clash() == "", "disposition 2.53, P.MAX sortie de la zone : la touche va en " + snaps[bMicSet].B + " " + clash());
                chg.Clear(); chg[z] = origs[z].B.X + "," + origs[z].B.Y + ",380,222"; Cfg.Set("layout", old(chg, 1)); origin(); LoadSavedLayout(); check(moved(true) == 0 && clash() == "", "disposition 2.53, zone rétrécie : la touche va en " + snaps[bMicSet].B + " " + clash());
                chg.Clear(); chg[bPmax] = "290,158,100,28"; Cfg.Set("layout", old(chg, 2)); origin(); LoadSavedLayout(); check(snaps[bPmax].B == origs[bPmax].B && moved(false) == 0, "autre structure : disposition ignorée, comme avant"); origin();
            }
            catch (Exception ex) { check(false, "EXCEPTION " + ex); }
            Cfg.Set("layout", ""); rig.Log -= log; o.AppendLine("      durée " + unchecked(Environment.TickCount - t1) + " ms ; trous dans l'envoi :" + (gaps.Length == 0 ? " aucun" : gaps)); o.AppendLine(bad == 0 ? "TOUS LES TESTS PASSENT" : bad + " ECHEC(S)"); return o.ToString();
        }
    }
}
