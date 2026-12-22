using System;
using System.Collections.Generic;
using System.Text;

namespace HamRadioLink
{
    // Contrôle d'alignement au pixel près (HRL_ONLY=alignaudit) : repère les éléments voisins qui devraient être alignés ou de même taille à 1-4 unités près.
    public static class AlignAudit
    {
        const int Lo = 1, Hi = 4;
        static bool Off(int a, int b) { int d = Math.Abs(a - b); return d >= Lo && d <= Hi; }
        static int Cl(Ctl c) { return c.K == Kind.Knob ? 2 : (c.K == Kind.Toggle || c.K == Kind.Action || (c.K == Kind.Choice && !c.Row)) ? 1 : 0; }
        public static List<string> Find(RadioDef d)
        {
            List<string> o = new List<string>(); List<Ctl> l = new List<Ctl>();
            foreach (Ctl c in d.C) if (Align.Eligible(c) && Radios.PosCls(c) != 0) l.Add(c);
            for (int i = 0; i < l.Count; i++)
                for (int j = i + 1; j < l.Count; j++)
                {
                    Ctl a = l[i], b = l[j]; if (Cl(a) != Cl(b)) continue;
                    int ov = Math.Min(a.Y + a.H, b.Y + b.H) - Math.Max(a.Y, b.Y), oh = Math.Min(a.X + a.W, b.X + b.W) - Math.Max(a.X, b.X);
                    int gx = Math.Max(a.X, b.X) - Math.Min(a.X + a.W, b.X + b.W), gy = Math.Max(a.Y, b.Y) - Math.Min(a.Y + a.H, b.Y + b.H);
                    bool sameRow = ov > Math.Min(a.H, b.H) / 2 && gx <= 40, sameCol = oh > Math.Min(a.W, b.W) / 2 && gy <= 40;   // voisines seulement
                    string n = a.Id + "[" + a.X + "," + a.Y + "," + a.W + "," + a.H + "]/" + b.Id + "[" + b.X + "," + b.Y + "," + b.W + "," + b.H + "]"; List<string> p = new List<string>();
                    if (sameRow) { if (Off(a.Y, b.Y)) p.Add("haut " + a.Y + "/" + b.Y); if (Off(a.Y + a.H, b.Y + b.H)) p.Add("bas " + (a.Y + a.H) + "/" + (b.Y + b.H)); if (Off(a.H, b.H)) p.Add("hauteur " + a.H + "/" + b.H); }
                    if (sameCol) { if (Off(a.X, b.X)) p.Add("gauche " + a.X + "/" + b.X); if (Off(a.X + a.W, b.X + b.W)) p.Add("droite " + (a.X + a.W) + "/" + (b.X + b.W)); if (Off(a.W, b.W)) p.Add("largeur " + a.W + "/" + b.W); }
                    if (p.Count > 0) o.Add(d.Key + " " + n + " : " + string.Join(", ", p.ToArray()));
                }
            return o;
        }
        // touches / potentiomètres qui se recouvrent (plus de 2 points dans les deux sens)
        public static List<string> Overlaps(RadioDef d)
        {
            List<string> o = new List<string>(); List<Ctl> l = new List<Ctl>();
            foreach (Ctl c in d.C) if (Align.Eligible(c) && !c.Ghost && c.Id != null && c.Id != "bigmeter" && c.Id != "bigmeter2" && c.Id != "tunemic" && c.Id != "rosmeas" && (c.K == Kind.Knob || c.K == Kind.Toggle || c.K == Kind.Action || c.K == Kind.Choice)) l.Add(c);
            for (int i = 0; i < l.Count; i++) for (int j = i + 1; j < l.Count; j++)
            {
                Ctl a = l[i], b = l[j]; int ox = Math.Min(a.X + a.W, b.X + b.W) - Math.Max(a.X, b.X), oy = Math.Min(a.Y + a.H, b.Y + b.H) - Math.Max(a.Y, b.Y);
                if (ox > 2 && oy > 2) o.Add(d.Key + " CHEVAUCHE " + a.Id + "[" + a.X + "," + a.Y + "," + a.W + "," + a.H + "]/" + b.Id + "[" + b.X + "," + b.Y + "," + b.W + "," + b.H + "] recouvrement " + ox + "x" + oy);
            }
            return o;
        }
        // rangées / colonnes de 3 touches ou plus dont les espaces ne sont pas égaux (de 1 à 10 points d'écart entre le plus petit et le plus grand)
        public static List<string> Gaps(RadioDef d)
        {
            List<string> o = new List<string>(); List<Ctl> l = new List<Ctl>(); foreach (Ctl c in d.C) if (Align.Eligible(c) && Radios.PosCls(c) != 0) l.Add(c);
            foreach (bool rows in new[] { true, false })
                foreach (List<Ctl> g in Radios.PosGroups(l, rows))
                {
                    int[] gp = Radios.PosGaps(g, rows); if (gp == null) continue; int mn = int.MaxValue, mx = 0; foreach (int v in gp) { mn = Math.Min(mn, v); mx = Math.Max(mx, v); }
                    if (mx > mn && mx - mn <= 10) o.Add(d.Key + (rows ? " RANGEE " : " COLONNE ") + g[0].Id + ".." + g[g.Count - 1].Id + " espaces " + string.Join(",", Array.ConvertAll(gp, delegate(int v) { return v.ToString(); })));
                }
            return o;
        }
        public static void RunGaps(Action<string> info) { int n = 0; foreach (RadioDef d in Radios.All()) foreach (string s in Gaps(d)) { n++; info(s); } info("TOTAL espaces irréguliers : " + n); }
        public static void RunOverlaps(Action<string> info) { int n = 0; foreach (RadioDef d in Radios.All()) foreach (string s in Overlaps(d)) { n++; info(s); } info("TOTAL chevauchements : " + n); }
        public static void Run(Action<string> info)
        {
            int tot = 0; foreach (RadioDef d in Radios.All()) { List<string> r = Find(d); tot += r.Count; foreach (string s in r) info(s); }
            info("TOTAL écarts : " + tot);
        }
    }
}
