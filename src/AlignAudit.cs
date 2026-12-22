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
        public static void Run(Action<string> info)
        {
            int tot = 0; foreach (RadioDef d in Radios.All()) { List<string> r = Find(d); tot += r.Count; foreach (string s in r) info(s); }
            info("TOTAL écarts : " + tot);
        }
    }
}
