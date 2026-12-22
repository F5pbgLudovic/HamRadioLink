using System;
using System.Collections.Generic;

namespace HamRadioLink
{
    public static partial class Radios
    {
        // Alignement au pixel : deux touches (ou potentiomètres) voisines sur une même rangée dont le haut ou le bas ne diffère que de 1 à 4 points reprennent la valeur
        // la plus fréquente parmi leurs voisines de rangée ; idem pour le bord gauche / droit des éléments d'une même colonne. Le changement n'est fait que s'il ne fait sortir
        // l'élément ni de son cadre ni sur un autre élément. HRL_NOSNAP=1 le désactive (essais).
        internal static int PosCls(Ctl c)
        {
            if (c.Removed || c.Hidden || c.Ghost || c.Id == null || c.TailOf != null || c.W < 14 || c.H < 14) return 0;
            if (c.Id == "bigmeter" || c.Id == "bigmeter2" || c.Id == "tunemic" || c.Id == "rosmeas") return 0;
            if (c.K == Kind.Knob) return 2;
            if (c.K == Kind.Toggle || c.K == Kind.Action || (c.K == Kind.Choice && !c.Row)) return 1;
            return 0;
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
        public static void SnapPos(RadioDef r)
        {
            if (r == null || Environment.GetEnvironmentVariable("HRL_NOSNAP") == "1") return;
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
        }
    }
}
