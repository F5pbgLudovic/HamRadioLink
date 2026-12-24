using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Text;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Essai (--shot=…,<ms>,stale) : sur le poste simulé, change des réglages un à un et vérifie que chaque touche / rangée de touches affichée est repeinte
    // sans attendre le rafraîchissement de sécurité : la dernière peinture réelle doit être identique à un rendu neuf, pendant plus de deux relevés de suite.
    public static class PaintTest
    {
        static readonly string[] Skip = { "ptt", "mox", "tune", "tunemic", "tcall", "beacon", "ft8", "ft8w", "connect", "lock" };
        static int Diff(Bitmap a, Bitmap b)
        {
            if (a.Size != b.Size) return -1; Rectangle r = new Rectangle(0, 0, a.Width, a.Height);
            BitmapData da = a.LockBits(r, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb), db = b.LockBits(r, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                int n = Math.Abs(da.Stride) * a.Height; byte[] x = new byte[n], y = new byte[n]; System.Runtime.InteropServices.Marshal.Copy(da.Scan0, x, 0, n); System.Runtime.InteropServices.Marshal.Copy(db.Scan0, y, 0, n);
                int d = 0; for (int i = 0; i < n; i++) if (x[i] != y[i]) d++; return d;
            }
            finally { a.UnlockBits(da); b.UnlockBits(db); }
        }
        public static void Run(List<HW> widgets, Rig rig, string outPath, Action done)
        {
            Rig.NoGate = true; HW.Record = true;
            List<HW> ws = new List<HW>(); foreach (HW w in widgets) if ((w is HBtn || w is HRow) && !w.Def.Removed) ws.Add(w);
            List<Ctl> acts = new List<Ctl>();
            foreach (Ctl c in rig.Def.C) { if ((c.K != Kind.Toggle && c.K != Kind.Choice) || c.Hidden || c.Removed || !c.HasCat || Array.IndexOf(Skip, c.Id) >= 0) continue; acts.Add(c); }
            StringBuilder log = new StringBuilder(); HashSet<string> prev = new HashSet<string>(); Dictionary<string, int> stale = new Dictionary<string, int>();
            int tick = 0, ai = 0, checks = 0, tested = 0, noPaint = 0, changed = 0; Timer t = new Timer(); t.Interval = 250;
            t.Tick += delegate
            {
                tick++; HashSet<string> cur = new HashSet<string>(); tested = 0; noPaint = 0;
                foreach (HW w in ws)
                {
                    if (!w.Visible || w.Painted == null) { noPaint++; continue; } tested++;
                    using (Bitmap fresh = w.Render()) { if (Diff(w.Painted, fresh) != 0) cur.Add(w.Def.Id + "/" + w.GetType().Name); }
                }
                checks++; foreach (string s in cur) if (prev.Contains(s)) { int n; stale.TryGetValue(s, out n); stale[s] = n + 1; }
                prev = cur;
                if (tick % 4 == 0 && ai < acts.Count)
                {
                    Ctl c = acts[ai++];
                    try
                    {
                        if (c.K == Kind.Choice) { Item[] it = c.ItemList; if (it.Length > 1) { string v = rig.Get(c.Id); int k = -1; for (int i = 0; i < it.Length; i++) if (it[i].Match(v ?? "\u0001")) k = i; rig.Set(c, it[(k + 1) % it.Length].Code); changed++; } }
                        else { rig.Set(c, rig.IsOn(c) ? c.OffSend : c.OnSend); changed++; }
                    }
                    catch (Exception ex) { log.AppendLine("erreur " + c.Id + " : " + ex.Message); }
                }
                if (ai >= acts.Count && tick % 4 == 3 && tick > 4 * acts.Count + 12)
                {
                    t.Stop(); HW.Record = false;
                    log.Insert(0, "ESSAI REPEINTURE : " + checks + " relevés, " + ws.Count + " touches/rangées (" + tested + " peintes, " + noPaint + " non visibles), " + changed + " changements envoyés au poste simulé\r\n");
                    log.AppendLine(stale.Count == 0 ? "RESULTAT : AUCUNE touche figée" : "RESULTAT : TOUCHES FIGÉES (relevés consécutifs) :");
                    foreach (KeyValuePair<string, int> kv in stale) log.AppendLine("  " + kv.Key + " x" + kv.Value);
                    try { System.IO.File.WriteAllText(outPath, log.ToString(), Encoding.UTF8); } catch { }
                    done();
                }
            };
            t.Start();
        }
    }
}
