using System;
using System.Collections.Generic;
using System.Text;

namespace HamRadioLink
{
    public static partial class Radios
    {
        // Alignement au pixel : deux touches (ou potentiomètres) voisines sur une même rangée dont le haut ou le bas ne diffère que de 1 à 4 points reprennent la valeur
        // la plus fréquente parmi leurs voisines de rangée ; idem pour le bord gauche / droit des éléments d'une même colonne. Le changement n'est fait que s'il ne fait sortir
        // l'élément ni de son cadre ni sur un autre élément. HRL_NOSNAP=1 le désactive (essais).
        internal static int PosCls(Ctl c)
        {
            if (c.K != Kind.Knob && c.K != Kind.Toggle && c.K != Kind.Action && (c.K != Kind.Choice || c.Row)) return 0;
            if (c.Removed || c.Hidden || c.Ghost || c.Id == null || c.TailOf != null || c.W < 14 || c.H < 14) return 0;
            if (c.Id == "bigmeter" || c.Id == "bigmeter2" || c.Id == "tunemic" || c.Id == "rosmeas") return 0;
            return c.K == Kind.Knob ? 2 : 1;
        }
        // valeur retenue pour v parmi vals (voisines) : la plus fréquente dans ±4, à égalité la plus petite
        static int PosVote(int v, List<int> vals)
        {
            int best = v, bn = 1; Dictionary<int, int> cnt = new Dictionary<int, int>();
            foreach (int w in vals) if (Math.Abs(w - v) <= 4) { int n; cnt.TryGetValue(w, out n); cnt[w] = n + 1; }
            int own; cnt.TryGetValue(v, out own); bn = own + 1; // soi-même compte
            cnt[v] = bn;
            foreach (KeyValuePair<int, int> k in cnt) if (k.Value > cnt[best] || (k.Value == cnt[best] && k.Key < best)) best = k.Key;
            return best;
        }
        static int PosEdge(int v, List<int> vals, bool high) { int b = v; foreach (int w in vals) if (Math.Abs(w - v) <= 4 && (high ? w > b : w < b)) b = w; return b; }
        // dernière touche : deux voisines de même nature dont la largeur ou la hauteur diffère de 1 à 4 points prennent la plus petite (centre conservé, ne peut que rapetisser)
        static void SnapEqual(List<Ctl> b)
        {
            int[][] t = new int[b.Count][];
            for (int i = 0; i < b.Count; i++)
            {
                Ctl a = b[i]; int nw = a.W, nh = a.H;
                for (int j = 0; j < b.Count; j++)
                {
                    if (j == i) continue; Ctl o = b[j]; if (PosCls(o) != PosCls(a)) continue;
                    int ov = Math.Min(a.Y + a.H, o.Y + o.H) - Math.Max(a.Y, o.Y), oh = Math.Min(a.X + a.W, o.X + o.W) - Math.Max(a.X, o.X);
                    int gx = Math.Max(a.X, o.X) - Math.Min(a.X + a.W, o.X + o.W), gy = Math.Max(a.Y, o.Y) - Math.Min(a.Y + a.H, o.Y + o.H);
                    bool near = (ov > Math.Min(a.H, o.H) / 2 && gx <= 40) || (oh > Math.Min(a.W, o.W) / 2 && gy <= 40); if (!near) continue;
                    int dw = a.W - o.W, dh = a.H - o.H; if (dw >= 1 && dw <= 4 && o.W < nw) nw = o.W; if (dh >= 1 && dh <= 4 && o.H < nh) nh = o.H;
                }
                t[i] = new int[] { nw, nh };
            }
            for (int i = 0; i < b.Count; i++)
            {
                Ctl c = b[i]; int nw = t[i][0], nh = t[i][1]; if (nw == c.W && nh == c.H) continue;
                c.X = c.DX = c.X + (c.W - nw) / 2; c.Y = c.DY = c.Y + (c.H - nh) / 2; c.W = c.DW = nw; c.H = c.DH = nh;
            }
        }
        // ---- harmonie : rangées et colonnes régulières
        // groupes de touches de même nature alignées en rangée (même haut à 2 près, même hauteur à 6 près) ou en colonne (même gauche, même largeur) ; au moins 3 éléments
        internal static List<List<Ctl>> PosGroups(List<Ctl> b, bool rows)
        {
            List<List<Ctl>> gs = new List<List<Ctl>>(); HashSet<Ctl> used = new HashSet<Ctl>();
            foreach (Ctl a in b)
            {
                if (used.Contains(a)) continue; List<Ctl> g = new List<Ctl>(); g.Add(a);
                foreach (Ctl o in b) { if (o == a || used.Contains(o) || PosCls(o) != PosCls(a)) continue; bool same = rows ? (Math.Abs(o.Y - a.Y) <= 2 && Math.Abs(o.H - a.H) <= 6) : (Math.Abs(o.X - a.X) <= 2 && Math.Abs(o.W - a.W) <= 6); if (same) g.Add(o); }
                if (g.Count >= 3) { g.Sort(delegate(Ctl p, Ctl q) { return rows ? p.X.CompareTo(q.X) : p.Y.CompareTo(q.Y); }); gs.Add(g); foreach (Ctl c in g) used.Add(c); }
            }
            return gs;
        }
        // écarts d'une rangée / colonne triée ; renvoie null si un écart négatif ou trop grand (pas une vraie rangée)
        internal static int[] PosGaps(List<Ctl> g, bool rows)
        {
            int[] r = new int[g.Count - 1];
            for (int i = 0; i + 1 < g.Count; i++) { int gp = rows ? g[i + 1].X - (g[i].X + g[i].W) : g[i + 1].Y - (g[i].Y + g[i].H); if (gp < 0 || gp > 40) return null; r[i] = gp; }
            return r;
        }
        // tailles harmonisées : dans une rangée (largeurs) ou une colonne (hauteurs) de touches de même nature, les tailles qui ne diffèrent que de 8 points au plus (et 12 %) prennent la plus fréquente, le centre est gardé ; essai refusé s'il crée un écart ou un chevauchement
        static void SnapSizeHarmony(List<Ctl> b)
        {
            foreach (bool rows in new[] { true, false })
                foreach (List<Ctl> g in PosGroups(b, rows))
                {
                    Dictionary<int, int> cnt = new Dictionary<int, int>(); int mn = int.MaxValue, mx = 0;
                    foreach (Ctl c in g) { int s = rows ? c.W : c.H; int k; cnt.TryGetValue(s, out k); cnt[s] = k + 1; mn = Math.Min(mn, s); mx = Math.Max(mx, s); }
                    if (mx == mn || mx - mn > 8 || (mx - mn) * 100 > mx * 12) continue;
                    int tgt = mn, tc = -1; foreach (KeyValuePair<int, int> kv in cnt) if (kv.Value > tc || (kv.Value == tc && kv.Key < tgt)) { tc = kv.Value; tgt = kv.Key; }
                    int v0 = TotViol(b), o0 = TotOvl(b); int[][] old = new int[g.Count][];
                    for (int i = 0; i < g.Count; i++) { Ctl c = g[i]; old[i] = new[] { c.X, c.Y, c.W, c.H }; int s = rows ? c.W : c.H; if (s == tgt) continue; if (rows) { c.X += (c.W - tgt) / 2; c.W = tgt; } else { c.Y += (c.H - tgt) / 2; c.H = tgt; } }
                    if (TotViol(b) > v0 || TotOvl(b) > o0) { for (int i = 0; i < g.Count; i++) { g[i].X = old[i][0]; g[i].Y = old[i][1]; g[i].W = old[i][2]; g[i].H = old[i][3]; } }
                    else for (int i = 0; i < g.Count; i++) { Ctl c = g[i]; c.DX = c.X; c.DY = c.Y; c.DW = c.W; c.DH = c.H; }
                }
        }
        static int TotViol(List<Ctl> b) { int n = 0; foreach (Ctl a in b) n += PosViol(a, a.X, a.Y, a.W, a.H, b); return n; }
        static int TotOvl(List<Ctl> b) { int n = 0; for (int i = 0; i < b.Count; i++) for (int j = i + 1; j < b.Count; j++) { Ctl p = b[i], q = b[j]; if (Math.Min(p.X + p.W, q.X + q.W) - Math.Max(p.X, q.X) > 0 && Math.Min(p.Y + p.H, q.Y + q.H) - Math.Max(p.Y, q.Y) > 0) n++; } return n; }
        // rangées et colonnes régulières : les écarts deviennent égaux (premier ou dernier élément gardé en place) ; les rangées de même géométrie (grille) reçoivent la même correction ensemble,
        // et celle-ci n'est gardée que si elle ne crée ni écart d'alignement ni chevauchement
        static void SnapGaps(RadioDef r, List<Ctl> b, List<Ctl> frames)
        {
            foreach (bool rows in new[] { true, false })
            {
                Dictionary<string, List<List<Ctl>>> sets = new Dictionary<string, List<List<Ctl>>>();
                foreach (List<Ctl> g in PosGroups(b, rows))
                {
                    int[] gp = PosGaps(g, rows); if (gp == null) continue; int mn = int.MaxValue, mx = 0; foreach (int v in gp) { mn = Math.Min(mn, v); mx = Math.Max(mx, v); }
                    if (mx == mn || mx - mn > 10) continue;
                    StringBuilder k = new StringBuilder(); foreach (Ctl c in g) k.Append(rows ? c.X + ":" + c.W : c.Y + ":" + c.H).Append(','); string key = k.ToString();
                    List<List<Ctl>> l; if (!sets.TryGetValue(key, out l)) sets[key] = l = new List<List<Ctl>>(); l.Add(g);
                }
                foreach (KeyValuePair<string, List<List<Ctl>>> kv in sets)
                {
                    List<Ctl> g0 = kv.Value[0]; int n = g0.Count, sum = 0; foreach (Ctl c in g0) sum += rows ? c.W : c.H;
                    int start = rows ? g0[0].X : g0[0].Y, end = rows ? g0[n - 1].X + g0[n - 1].W : g0[n - 1].Y + g0[n - 1].H, free = end - start - sum; if (free < 0) continue;
                    int lo = free / (n - 1); int[] best = null; int bestMove = int.MaxValue; int v0 = TotViol(b), o0 = TotOvl(b);
                    foreach (int gapv in new[] { lo, lo + 1 })
                        foreach (bool anchorFirst in new[] { true, false })
                        {
                            int[] cp = new int[n]; int pos = anchorFirst ? start : end - sum - gapv * (n - 1); int move = 0;
                            for (int i = 0; i < n; i++) { cp[i] = pos; move += Math.Abs(pos - (rows ? g0[i].X : g0[i].Y)); pos += (rows ? g0[i].W : g0[i].H) + gapv; }
                            if (move >= bestMove) continue;
                            // essai sur toutes les rangées de la grille
                            int[][] old = new int[kv.Value.Count * n][]; int idx = 0;
                            foreach (List<Ctl> g in kv.Value) for (int i = 0; i < n; i++) { Ctl c = g[i]; old[idx++] = new[] { c.X, c.Y }; if (rows) c.X = cp[i]; else c.Y = cp[i]; }
                            bool ok = TotViol(b) <= v0 && TotOvl(b) <= o0;
                            if (ok) foreach (List<Ctl> g in kv.Value) for (int i = 0; i < n && ok; i++) { Ctl c = g[i]; if (cp[i] != (rows ? old[0][0] : old[0][1]) || true) { bool ins = true; Ctl par = null; foreach (Ctl f in frames) if (f.X <= c.X + 2 && f.Y <= c.Y + 2 && f.X + f.W >= c.X + c.W - 2 && f.Y + f.H >= c.Y + c.H - 2 && (par == null || f.W * f.H < par.W * par.H)) par = f; ins = par != null || frames.Count == 0; if (!ins && frames.Count > 0) ok = false; } }
                            idx = 0; foreach (List<Ctl> g in kv.Value) for (int i = 0; i < n; i++) { Ctl c = g[i]; c.X = old[idx][0]; c.Y = old[idx][1]; idx++; }
                            if (ok) { best = cp; bestMove = move; }
                        }
                    if (best == null) continue;
                    foreach (List<Ctl> g in kv.Value) for (int i = 0; i < n; i++) { Ctl c = g[i]; if (rows) c.X = c.DX = best[i]; else c.Y = c.DY = best[i]; }
                }
            }
        }        // dernier raffinement : nombre d'écarts de 1 à 4 points entre la boîte (x,y,w,h) de a et ses voisines (mêmes critères que l'audit)
        static int PosViol(Ctl a, int x, int y, int w, int h, List<Ctl> b)
        {
            int n = 0, cls = PosCls(a);
            for (int i = 0; i < b.Count; i++)
            {
                Ctl o = b[i]; int ov = Math.Min(y + h, o.Y + o.H) - Math.Max(y, o.Y), oh = Math.Min(x + w, o.X + o.W) - Math.Max(x, o.X);
                if ((ov <= 0 && oh <= 0) || o == a || PosCls(o) != cls) continue;      // ni sur la même rangée, ni dans la même colonne : rien à comparer
                int gx = Math.Max(x, o.X) - Math.Min(x + w, o.X + o.W), gy = Math.Max(y, o.Y) - Math.Min(y + h, o.Y + o.H);
                if (ov > Math.Min(h, o.H) / 2 && gx <= 40) { if (PosOff(y, o.Y)) n++; if (PosOff(y + h, o.Y + o.H)) n++; if (PosOff(h, o.H)) n++; }
                if (oh > Math.Min(w, o.W) / 2 && gy <= 40) { if (PosOff(x, o.X)) n++; if (PosOff(x + w, o.X + o.W)) n++; if (PosOff(w, o.W)) n++; }
            }
            return n;
        }
        static bool PosOff(int p, int q) { int d = Math.Abs(p - q); return d >= 1 && d <= 4; }
        // chaque touche qui garde des écarts essaie des retouches (bord ou taille alignés sur une voisine fautive) et garde la meilleure, seulement si elle fait baisser le nombre d'écarts
        static void SnapEqual3(RadioDef r, List<Ctl> b, List<Ctl> frames)
        {
            for (int round = 0; round < 3; round++)
            {
                bool any = false;
                foreach (Ctl a in b)
                {
                    int cur = PosViol(a, a.X, a.Y, a.W, a.H, b); if (cur == 0) continue;
                    int[] best = null; int bv = cur;
                    foreach (Ctl o in b)
                    {
                        if (o == a || PosCls(o) != PosCls(a)) continue;
                        List<int[]> cand = new List<int[]>();
                        int x1 = a.X + a.W, y1 = a.Y + a.H;
                        cand.Add(new[] { a.X, a.Y, a.W, o.H }); cand.Add(new[] { a.X, a.Y + a.H - o.H, a.W, o.H });          // même hauteur : haut ou bas gardé
                        cand.Add(new[] { a.X, a.Y, o.W, a.H }); cand.Add(new[] { a.X + a.W - o.W, a.Y, o.W, a.H });          // même largeur : gauche ou droite gardée
                        cand.Add(new[] { a.X, o.Y, a.W, y1 - o.Y }); cand.Add(new[] { a.X, a.Y, a.W, o.Y + o.H - a.Y });    // haut / bas alignés
                        cand.Add(new[] { o.X, a.Y, x1 - o.X, a.H }); cand.Add(new[] { a.X, a.Y, o.X + o.W - a.X, a.H });    // gauche / droite alignées
                        foreach (int[] q in cand)
                        {
                            if (q[2] < 14 || q[3] < 14 || (q[0] == a.X && q[1] == a.Y && q[2] == a.W && q[3] == a.H)) continue;
                            if (Math.Abs(q[0] - a.X) > 4 || Math.Abs(q[1] - a.Y) > 4 || Math.Abs(q[2] - a.W) > 4 || Math.Abs(q[3] - a.H) > 4) continue;
                            bool inside = q[0] >= a.X && q[1] >= a.Y && q[0] + q[2] <= a.X + a.W && q[1] + q[3] <= a.Y + a.H;
                            if (!inside && !SnapFits(r, a, q[0], q[1], q[2], q[3], frames)) continue;
                            int v = PosViol(a, q[0], q[1], q[2], q[3], b); if (v < bv) { bv = v; best = q; }
                        }
                    }
                    if (best != null) { a.X = a.DX = best[0]; a.Y = a.DY = best[1]; a.W = a.DW = best[2]; a.H = a.DH = best[3]; any = true; }
                }
                if (!any) break;
            }
        }
        static readonly bool noSnap = Environment.GetEnvironmentVariable("HRL_NOSNAP") == "1", noGaps = Environment.GetEnvironmentVariable("HRL_NOGAPS") == "1";
        public static void SnapPos(RadioDef r)
        {
            if (r == null || noSnap) return;
            List<Ctl> b = r.C.FindAll(delegate(Ctl c) { return PosCls(c) != 0; }); if (b.Count < 2) return;
            List<Ctl> frames = r.C.FindAll(delegate(Ctl c) { return c.K == Kind.Frame && !c.Removed && !c.Hidden; });
            SnapEqual(b); SnapEqual(b);   // d'abord les tailles, puis les bords (un bord aligné l'emporte sur la taille)
            for (int pass = 0; pass < 4; pass++)
            {
                int[][] t = new int[b.Count][];
                for (int i = 0; i < b.Count; i++)
                {
                    Ctl a = b[i]; List<int> tops = new List<int>(), bots = new List<int>(), lefts = new List<int>(), rights = new List<int>();
                    for (int j = 0; j < b.Count; j++)
                    {
                        if (j == i) continue; Ctl o = b[j]; if (PosCls(o) != PosCls(a)) continue;
                        int ov = Math.Min(a.Y + a.H, o.Y + o.H) - Math.Max(a.Y, o.Y), oh = Math.Min(a.X + a.W, o.X + o.W) - Math.Max(a.X, o.X);
                        if (ov > Math.Min(a.H, o.H) / 2) { tops.Add(o.Y); bots.Add(o.Y + o.H); }
                        if (oh > Math.Min(a.W, o.W) / 2) { lefts.Add(o.X); rights.Add(o.X + o.W); }
                    }
                    bool shrink = pass >= 2;   // 2e temps : si l'agrandissement ne tenait pas, on rapetisse (haut / gauche = le plus grand, bas / droite = le plus petit), ce qui tient toujours
                    int ny = shrink ? PosEdge(a.Y, tops, true) : PosVote(a.Y, tops), nb = shrink ? PosEdge(a.Y + a.H, bots, false) : PosVote(a.Y + a.H, bots), nx = shrink ? PosEdge(a.X, lefts, true) : PosVote(a.X, lefts), nr = shrink ? PosEdge(a.X + a.W, rights, false) : PosVote(a.X + a.W, rights);
                    t[i] = new int[] { nx, ny, nr - nx, nb - ny };
                }
                for (int i = 0; i < b.Count; i++)
                {
                    Ctl c = b[i]; int[] q = t[i]; if (q[2] < 14 || q[3] < 14) continue;
                    if (q[0] == c.X && q[1] == c.Y && q[2] == c.W && q[3] == c.H) continue;
                    bool inside = q[0] >= c.X && q[1] >= c.Y && q[0] + q[2] <= c.X + c.W && q[1] + q[3] <= c.Y + c.H;   // plus petit que l'ancien : rien de nouveau à heurter
                    if (!inside && !SnapFits(r, c, q[0], q[1], q[2], q[3], frames)) continue;
                    c.X = c.DX = q[0]; c.Y = c.DY = q[1]; c.W = c.DW = q[2]; c.H = c.DH = q[3];
                }
            }
            SnapEqual3(r, b, frames); SnapSizeHarmony(b); if (!noGaps) SnapGaps(r, b, frames);
        }
    }
}
