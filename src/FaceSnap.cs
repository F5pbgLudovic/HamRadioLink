using System;
using System.Collections.Generic;

namespace HamRadioLink
{
    public static partial class Radios
    {
        // Harmonisation des touches : deux touches dont la largeur (ou la hauteur) ne diffère que de quelques points prennent la même valeur, celle qui revient le plus souvent
        // dans la face. La touche garde son centre ; le changement n'est fait que s'il ne la fait pas sortir de son cadre ni chevaucher un autre élément. HRL_NOSNAP=1 le désactive (essais).
        static bool SnapBtn(Ctl c)
        {
            if (c.Removed || c.Hidden || c.Ghost || c.Id == null) return false;
            if (c.K != Kind.Toggle && c.K != Kind.Choice && c.K != Kind.Action) return false;
            if (c.K == Kind.Choice && c.Row && c.AllItems.Length > 1) return false;
            if (c.Id == "step" || c.Id == "ptt" || c.Id == "tunemic" || c.Id == "rosmeas" || c.Id == "bigmeter" || c.Id == "bigmeter2") return false;
            return c.W >= 18 && c.W <= 400 && c.H >= 14 && c.H <= 90;
        }
        static int SnapTol(int v) { return Math.Max(2, Math.Min(6, (int)Math.Round(v * 0.08))); }
        // valeur de référence de chaque taille : on prend la plus fréquente, on lui rattache les tailles voisines, on recommence avec le reste
        static Dictionary<int, int> SnapMap(List<int> vals)
        {
            Dictionary<int, int> cnt = new Dictionary<int, int>(); foreach (int v in vals) { int n; cnt.TryGetValue(v, out n); cnt[v] = n + 1; }
            Dictionary<int, int> map = new Dictionary<int, int>(); List<int> left = new List<int>(cnt.Keys);
            while (left.Count > 0)
            {
                int best = left[0]; foreach (int v in left) if (cnt[v] > cnt[best] || (cnt[v] == cnt[best] && v > best)) best = v;
                int tol = SnapTol(best); List<int> take = new List<int>(); foreach (int v in left) if (Math.Abs(v - best) <= tol) take.Add(v);
                foreach (int v in take) { map[v] = best; left.Remove(v); }
            }
            return map;
        }
        static bool SnapFits(RadioDef r, Ctl c, int x, int y, int w, int h, List<Ctl> frames)
        {
            // reste dans le cadre qui le contenait
            Ctl par = null; foreach (Ctl f in frames) if (c.X >= f.X - 2 && c.Y >= f.Y - 2 && c.X + c.W <= f.X + f.W + 2 && c.Y + c.H <= f.Y + f.H + 2 && (par == null || f.W * f.H < par.W * par.H)) par = f;
            if (par != null && (x < par.X || y < par.Y || x + w > par.X + par.W || y + h > par.Y + par.H)) return false;
            foreach (Ctl o in r.C)
            {
                if (o == c || o.K == Kind.Frame || o.Ghost || o.Hidden || o.Removed || o.Id == "bigmeter" || o.Id == "bigmeter2" || o.Id == "tunemic" || o.Id == "rosmeas" || o.Id == "step") continue;
                if (x < o.X + o.W && o.X < x + w && y < o.Y + o.H && o.Y < y + h) return false;
            }
            return true;
        }
        public static void SnapSizes(RadioDef r)
        {
            if (r == null || Environment.GetEnvironmentVariable("HRL_NOSNAP") == "1") return;
            if (Array.IndexOf(tidyKeep, r.Key) >= 0) return;   // faces réglées à la main par l'utilisateur
            List<Ctl> b = r.C.FindAll(SnapBtn); if (b.Count < 2) return;
            List<Ctl> frames = r.C.FindAll(delegate(Ctl c) { return c.K == Kind.Frame && !c.Removed && !c.Hidden; });
            List<int> ws = new List<int>(), hs = new List<int>(); foreach (Ctl c in b) { ws.Add(c.W); hs.Add(c.H); }
            Dictionary<int, int> mw = SnapMap(ws), mh = SnapMap(hs);
            foreach (Ctl c in b)
            {
                int nw = mw[c.W], nh = mh[c.H]; if (nw == c.W && nh == c.H) continue;
                int nx = c.X + (c.W - nw) / 2, ny = c.Y + (c.H - nh) / 2;
                if (nw < c.W && nh < c.H || SnapFits(r, c, nx, ny, nw, nh, frames)) { c.X = c.DX = nx; c.Y = c.DY = ny; c.W = c.DW = nw; c.H = c.DH = nh; continue; }
                if (nw != c.W && SnapFits(r, c, c.X + (c.W - nw) / 2, c.Y, nw, c.H, frames)) { c.X = c.DX = c.X + (c.W - nw) / 2; c.W = c.DW = nw; }
                if (nh != c.H && SnapFits(r, c, c.X, c.Y + (c.H - nh) / 2, c.W, nh, frames)) { c.Y = c.DY = c.Y + (c.H - nh) / 2; c.H = c.DH = nh; }
            }
        }
    }
}
