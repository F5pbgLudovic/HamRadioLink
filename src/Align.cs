using System;
using System.Collections.Generic;
using System.Drawing;

namespace HamRadioLink
{
    // « Aligner » (vue config), deux façons :
    //  - Run(d) : dans chaque section, les boutons de même nature et de taille très proche prennent la même taille (la plus fréquente du groupe), de même pour les potentiomètres ; le centre de chaque élément ne bouge pas.
    //  - Run(d, zone, ref) : zone tracée à la souris + élément de référence cliqué (il ne bouge jamais) : les éléments de la zone prennent la taille de la référence (même nature),
    //    ceux d'une même rangée le même centre vertical, et les mêmes écarts que ceux de la référence. Tout se fait à l'unité de conception près.
    public static class Align
    {
        const double Tol = 0.35;                     // écart relatif maximal (largeur et hauteur) pour que deux éléments soient « de même forme »
        static int Cls(Ctl c)
        {
            if (c.K == Kind.Knob) return 2;
            if (c.K == Kind.Toggle || c.K == Kind.Action || (c.K == Kind.Choice && !c.Row)) return 1;
            return 0;
        }
        static bool Near(Ctl a, int w, int h) { return Math.Abs(a.W - w) <= Tol * w && Math.Abs(a.H - h) <= Tol * h; }
        // retourne le nombre d'éléments dont la taille a changé
        public static int Run(RadioDef d)
        {
            Dictionary<Ctl, int[]> orig = new Dictionary<Ctl, int[]>(); foreach (Ctl c in d.C) orig[c] = new int[] { c.W, c.H };
            HashSet<Ctl> moved = new HashSet<Ctl>(); int n, it = 0;
            do { n = Pass(d, orig, moved); } while (n > 0 && ++it < 8);     // plusieurs passes jusqu'à stabilité (un groupe fusionné peut en rejoindre un autre)
            return moved.Count;
        }

        // ---- zone + référence
        public static bool Eligible(Ctl c) { return c.K != Kind.Frame && !c.Hidden && !c.Removed && c.TailOf == null && c.W >= 8 && c.H >= 8; }
        public static List<Ctl> InZone(RadioDef d, Rectangle zone)
        {
            List<Ctl> l = new List<Ctl>(); foreach (Ctl c in d.C) if (Eligible(c) && zone.Contains(c.X + c.W / 2, c.Y + c.H / 2)) l.Add(c); return l;
        }
        public static int Run(RadioDef d, Rectangle zone, Ctl rf)
        {
            List<Ctl> l = InZone(d, zone); if (rf == null || !l.Contains(rf)) return 0; HashSet<Ctl> moved = new HashSet<Ctl>();
            // 1. tailles : même nature que la référence = même taille (le centre ne bouge pas)
            int k = Cls(rf);
            if (k != 0) foreach (Ctl c in l) if (c != rf && Cls(c) == k && (c.W != rf.W || c.H != rf.H)) { c.X += (c.W - rf.W) / 2; c.Y += (c.H - rf.H) / 2; c.W = rf.W; c.H = rf.H; moved.Add(c); }
            // 2. rangées (même centre vertical)
            l.Sort(delegate(Ctl a, Ctl b) { return (a.Y + a.H / 2).CompareTo(b.Y + b.H / 2); });
            List<List<Ctl>> rows = new List<List<Ctl>>();
            foreach (Ctl c in l)
            {
                List<Ctl> r = rows.Count > 0 ? rows[rows.Count - 1] : null;
                if (r != null) { double cy = 0; int mh = int.MaxValue; foreach (Ctl o in r) { cy += o.Y + o.H / 2.0; mh = Math.Min(mh, o.H); } cy /= r.Count; if (Math.Abs(c.Y + c.H / 2.0 - cy) > 0.5 * Math.Min(mh, c.H)) r = null; }
                if (r == null) { r = new List<Ctl>(); rows.Add(r); } r.Add(c);
            }
            List<Ctl> rr = rows.Find(delegate(List<Ctl> r) { return r.Contains(rf); }); if (rr == null) return moved.Count;
            rr.Sort(delegate(Ctl a, Ctl b) { return a.X.CompareTo(b.X); });
            int ri = rr.IndexOf(rf), gap = int.MinValue;      // écart de la référence avec son voisin le plus proche (à droite, sinon à gauche)
            if (ri + 1 < rr.Count) gap = rr[ri + 1].X - (rf.X + rf.W); else if (ri > 0) gap = rf.X - (rr[ri - 1].X + rr[ri - 1].W);
            int refLeft = rr[0].X, refCy = rf.Y + rf.H / 2;
            foreach (List<Ctl> r in rows)
            {
                int cy;
                if (r == rr) cy = refCy; else { List<int> cys = new List<int>(); foreach (Ctl c in r) cys.Add(c.Y + c.H / 2); cys.Sort(); cy = cys[cys.Count / 2]; }
                foreach (Ctl c in r) if (c != rf) { int ny = cy - c.H / 2; if (ny != c.Y) { c.Y = ny; moved.Add(c); } }
                if (gap == int.MinValue || r.Count < 2) continue;
                r.Sort(delegate(Ctl a, Ctl b) { return a.X.CompareTo(b.X); });
                int anchor = r == rr ? r.IndexOf(rf) : 0;
                if (r != rr && Math.Abs(r[0].X - refLeft) <= r[0].W / 2 && r[0].X != refLeft) { r[0].X = refLeft; moved.Add(r[0]); }      // même colonne de départ que la rangée de la référence
                for (int i = anchor + 1; i < r.Count; i++) { int nx = r[i - 1].X + r[i - 1].W + gap; if (nx != r[i].X) { r[i].X = nx; moved.Add(r[i]); } }
                for (int i = anchor - 1; i >= 0; i--) { int nx = r[i + 1].X - gap - r[i].W; if (nx != r[i].X) { r[i].X = nx; moved.Add(r[i]); } }
            }
            moved.Remove(rf); return moved.Count;
        }

        static int Pass(RadioDef d, Dictionary<Ctl, int[]> orig, HashSet<Ctl> moved)
        {
            List<Ctl> frames = new List<Ctl>(); foreach (Ctl c in d.C) if (c.K == Kind.Frame) frames.Add(c);
            Dictionary<string, List<Ctl>> groups = new Dictionary<string, List<Ctl>>();
            foreach (Ctl c in d.C)
            {
                int k = Cls(c); if (k == 0 || c.Hidden || c.Removed || c.W < 8 || c.H < 8) continue;
                int fi = -1; long best = long.MaxValue; double cx = c.X + c.W / 2.0, cy = c.Y + c.H / 2.0;
                for (int i = 0; i < frames.Count; i++) { Ctl f = frames[i]; if (cx >= f.X && cx <= f.X + f.W && cy >= f.Y && cy <= f.Y + f.H) { long a = (long)f.W * f.H; if (a < best) { best = a; fi = i; } } }
                string key = fi + "/" + k; List<Ctl> l; if (!groups.TryGetValue(key, out l)) groups[key] = l = new List<Ctl>(); l.Add(c);
            }
            int changed = 0;
            foreach (List<Ctl> g in groups.Values)
            {
                List<Ctl> rest = new List<Ctl>(g);
                while (rest.Count >= 2)
                {
                    // élément autour duquel se regroupent le plus de voisins de taille proche
                    Ctl seed = null; int bestN = 0;
                    foreach (Ctl s in rest) { int n = 0; foreach (Ctl o in rest) if (Near(o, s.W, s.H)) n++; if (n > bestN) { bestN = n; seed = s; } }
                    if (seed == null || bestN < 2) break;
                    List<Ctl> cl = rest.FindAll(delegate(Ctl o) { return Near(o, seed.W, seed.H); }); rest.RemoveAll(delegate(Ctl o) { return cl.Contains(o); });
                    // taille cible : la plus fréquente, à égalité la plus grande
                    int tw = 0, th = 0, cnt = 0;
                    foreach (Ctl a in cl) { int n = 0; foreach (Ctl b in cl) if (b.W == a.W && b.H == a.H) n++; if (n > cnt || (n == cnt && (long)a.W * a.H > (long)tw * th)) { cnt = n; tw = a.W; th = a.H; } }
                    foreach (Ctl c in cl)
                    {
                        if (c.W == tw && c.H == th) continue;
                        int[] o0 = orig[c]; if (Math.Abs(o0[0] - tw) > Tol * tw || Math.Abs(o0[1] - th) > Tol * th) continue;   // jamais plus de 35 % d'écart avec la taille d'origine
                        c.X += (c.W - tw) / 2; c.Y += (c.H - th) / 2; c.W = tw; c.H = th; changed++; moved.Add(c);
                    }
                }
            }
            return changed;
        }
    }
}
