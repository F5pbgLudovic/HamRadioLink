using System;
using System.Collections.Generic;

namespace HamRadioLink
{
    public static partial class Radios
    {
        // Rangement rectangulaire des faces avant : les cadres de premier niveau sont re-découpés pour former un rectangle plein (aucun trou : le plan est
        // coupé récursivement par des lignes qui ne traversent aucun cadre, chaque côté reçoit une part proportionnelle à son encombrement d'origine),
        // puis le contenu de chaque cadre est étalé sur toute sa surface (positions proportionnelles ; les tailles ne grossissent que de 35 % au plus, les
        // potentiomètres ne grossissent pas, la molette et le grand S-mètre gardent leur proportion). Appliqué à tous les postes sauf ceux que
        // l'utilisateur a réglés lui-même (FT-2000, FTdx10, FT-991A DF5DP). HRL_NOTIDY=1 le désactive (essais).
        static readonly string[] tidyKeep = { "ft2000", "ftdx10", "ft991a-df5dp", "ftdx5000-f9pk" };
        const double TFixZoom = 0.8; const int TidyGap = 10, TGapMax = 10, TGapSoft = 18, TBottom = 972;

        static int TArea(int[] r) { return r[2] * r[3]; }
        static bool TInside(int[] outer, int[] inner, int tol)
        {
            return inner[0] >= outer[0] - tol && inner[1] >= outer[1] - tol && inner[0] + inner[2] <= outer[0] + outer[2] + tol && inner[1] + inner[3] <= outer[1] + outer[3] + tol;
        }
        static bool TCenterIn(int[] outer, int[] r)
        {
            int cx = r[0] + r[2] / 2, cy = r[1] + r[3] / 2; return cx >= outer[0] && cx <= outer[0] + outer[2] && cy >= outer[1] && cy <= outer[1] + outer[3];
        }
        static int[] TBox(List<Ctl> l, Dictionary<Ctl, int[]> old)
        {
            int x0 = int.MaxValue, y0 = int.MaxValue, x1 = int.MinValue, y1 = int.MinValue;
            foreach (Ctl c in l) { int[] o = old[c]; x0 = Math.Min(x0, o[0]); y0 = Math.Min(y0, o[1]); x1 = Math.Max(x1, o[0] + o[2]); y1 = Math.Max(y1, o[1] + o[3]); }
            return new int[] { x0, y0, x1 - x0, y1 - y0 };
        }

        public static void FaceTidy(RadioDef r)
        {
            foreach (string k in tidyKeep) if (r.Key == k) return;
            if (Environment.GetEnvironmentVariable("HRL_NOTIDY") == "1") return;
            List<Ctl> frames = new List<Ctl>();
            foreach (Ctl c in r.C) if (c.K == Kind.Frame && !c.Hidden && c.W > 40 && c.H > 40) frames.Add(c);
            if (frames.Count < 2) return;
            Dictionary<Ctl, int[]> old = new Dictionary<Ctl, int[]>();
            foreach (Ctl c in r.C) old[c] = new int[] { c.X, c.Y, c.W, c.H };
            // cadres de premier niveau (non contenus dans un autre cadre plus grand)
            List<Ctl> top = new List<Ctl>();
            foreach (Ctl f in frames)
            {
                bool nested = false;
                foreach (Ctl g in frames) if (g != f && TArea(old[g]) > TArea(old[f]) && TInside(old[g], old[f], 4)) { nested = true; break; }
                if (!nested) top.Add(f);
            }
            if (top.Count < 2) return;
            // parent de chaque élément : plus petit cadre qui le contient (par son centre) ; à défaut, le cadre de premier niveau le plus proche
            Dictionary<Ctl, List<Ctl>> kids = new Dictionary<Ctl, List<Ctl>>(); foreach (Ctl f in frames) kids[f] = new List<Ctl>();
            foreach (Ctl c in r.C)
            {
                if (c.Hidden || (c.K == Kind.Frame && top.Contains(c)) || !old.ContainsKey(c)) continue;
                Ctl best = null; int[] oc = old[c];
                foreach (Ctl f in frames)
                {
                    if (f == c) continue; int[] of = old[f];
                    if (c.K == Kind.Frame) { if (!(TArea(of) > TArea(oc) && TInside(of, oc, 4))) continue; } else if (!TCenterIn(of, oc)) continue;
                    if (best == null || TArea(of) < TArea(old[best])) best = f;
                }
                if (best == null)
                {
                    double bd = double.MaxValue; int cx = oc[0] + oc[2] / 2, cy = oc[1] + oc[3] / 2;
                    foreach (Ctl f in top)
                    {
                        int[] of = old[f]; int dx = Math.Max(0, Math.Max(of[0] - cx, cx - (of[0] + of[2]))), dy = Math.Max(0, Math.Max(of[1] - cy, cy - (of[1] + of[3])));
                        double d = Math.Sqrt((double)dx * dx + (double)dy * dy); if (d < bd) { bd = d; best = f; }
                    }
                }
                if (best != null) kids[best].Add(c);
            }
            // cadre vide (poste sans la commande prévue) : retiré, sinon il reste un trou dans le rectangle
            for (int i = top.Count - 1; i >= 0; i--) if (kids[top[i]].Count == 0) { top[i].Hidden = true; top.RemoveAt(i); }
            if (top.Count < 2) return;
            // taille naturelle de chaque cadre (contenu compacté + marges), arbre de découpe, rectangle d'ensemble réduit à l'encombrement naturel
            Dictionary<Ctl, double[]> nat = new Dictionary<Ctl, double[]>();
            foreach (Ctl f in top) nat[f] = TNat(f, old, kids);
            int[] r0 = TBox(top, old);
            int cw = Math.Max(300, 1860 - 2 * r0[0]), chh = Math.Max(300, TBottom - r0[1]);   // zoom : la face occupe tout l'espace utile de la fenêtre (mêmes proportions que l'écran)
            // deux découpages possibles (coupes horizontales d'abord ou verticales d'abord) : on garde celui qui déforme le moins les cadres par rapport à leur taille naturelle
            Dictionary<Ctl, int[]> nr = null; double bestSc = double.MaxValue;
            for (int v = 0; v < 2; v++)
            {
                tVertFirst = v == 1; TNode root = TTree(top, old, nat); Dictionary<Ctl, int[]> t = new Dictionary<Ctl, int[]>(); TAssign(root, r0[0], r0[1], cw, chh, t);
                double sc = 0; foreach (Ctl f in top) { int[] q = t[f]; double a = (double)Math.Max(1, q[2]) / Math.Max(1, q[3]), na = nat[f][0] / Math.Max(1, nat[f][1]); sc += (double)q[2] * q[3] * Math.Abs(Math.Log(a / na)); }
                if (sc < bestSc - 1e-6) { bestSc = sc; nr = t; }
            }
            tVertFirst = false;
            foreach (Ctl f in top) TFill(f, nr[f], old, kids);
            foreach (Ctl c in r.C) { int[] o = old[c]; if (c.X != o[0] || c.Y != o[1] || c.W != o[2] || c.H != o[3]) { c.DX = c.X; c.DY = c.Y; c.DW = c.W; c.DH = c.H; } }
        }

        // FTX-1 : « Mesure ROS » commence au niveau de KEYER ; METER, MENU et TUNE ont la même taille, alignés en bas à droite du cadre OUTILS / SCOPE, leur haut au niveau du haut de MARK et leur bas au niveau du bas de PEAK
        // touche MÉMOIRES des autres Yaesu : cherche une place libre dans le cadre des touches de mémoire (QMB, V/M, MCH…), la plus proche d'elles, à la taille de ces touches ; sinon dans un autre cadre
        static void AddMemFree(RadioDef r)
        {
            Ctl rf = null; foreach (string id in new[] { "qmb", "vm", "mchu", "m2v", "v2m", "bd", "band" }) { rf = r.Find(id); if (rf != null && !rf.Hidden && rf.W > 0) break; rf = null; }
            if (rf == null) foreach (Ctl c in r.C) if ((c.K == Kind.Action || c.K == Kind.Toggle) && !c.Hidden && c.W >= 60 && c.H >= 26) { rf = c; break; }   // pas de touche de mémoire connue : n'importe quelle touche
            if (rf == null) return;
            List<Ctl> items = new List<Ctl>(), frames = new List<Ctl>();
            foreach (Ctl c in r.C) { if (c.Hidden || c.W <= 0 || c.H <= 0) continue; if (c.K == Kind.Frame) frames.Add(c); else items.Add(c); }
            int rcx = rf.X + rf.W / 2, rcy = rf.Y + rf.H / 2; bool btn = rf.K == Kind.Action || rf.K == Kind.Toggle;
            int w0 = btn ? rf.W : 100, h0 = btn ? Math.Min(rf.H, 46) : 40;
            frames.Sort(delegate(Ctl a, Ctl b)
            {
                bool ia = rcx >= a.X && rcx <= a.X + a.W && rcy >= a.Y && rcy <= a.Y + a.H, ib = rcx >= b.X && rcx <= b.X + b.W && rcy >= b.Y && rcy <= b.Y + b.H;
                if (ia != ib) return ia ? -1 : 1;
                if (ia) return (a.W * a.H).CompareTo(b.W * b.H);
                bool ma = a.Label != null && a.Label.ToUpper().Contains("MÉMOIRE"), mb = b.Label != null && b.Label.ToUpper().Contains("MÉMOIRE"); if (ma != mb) return ma ? -1 : 1;   // un cadre MÉMOIRES passe d'abord
                return (Math.Abs(a.X + a.W / 2 - rcx) + Math.Abs(a.Y + a.H / 2 - rcy)).CompareTo(Math.Abs(b.X + b.W / 2 - rcx) + Math.Abs(b.Y + b.H / 2 - rcy));
            });
            for (double k = 1.0; k >= 0.6; k -= 0.2)
            {
                int w = (int)(w0 * k), h = (int)(h0 * k); if (w < 60 || h < 26) break;
                foreach (Ctl f in frames)
                {
                    int bx = -1, by = -1; double bd = double.MaxValue; List<Ctl> inner = frames.FindAll(delegate(Ctl g) { return g != f && g.X >= f.X && g.Y >= f.Y && g.X + g.W <= f.X + f.W && g.Y + g.H <= f.Y + f.H; }); List<int> no = new List<int>();
                    for (int y = f.Y + 26; y + h <= f.Y + f.H - 6; y += 2)
                    {
                        double far = 1.5 * Math.Abs(y + h / 2 - rcy); if (far >= bd) continue;      // toute la ligne est plus loin que la place déjà trouvée
                        // ce qui gêne sur cette ligne : intervalles de x interdits, bornes non comprises ; on saute d'un coup au-delà de chacun
                        no.Clear(); foreach (Ctl c in items) if (y < c.Y + c.H + 5 && y + h + 5 > c.Y) { no.Add(c.X - w - 5); no.Add(c.X + c.W + 5); } foreach (Ctl g in inner) if (y < g.Y + g.H && y + h > g.Y) { no.Add(g.X - w); no.Add(g.X + g.W); }
                        for (int x = f.X + 6; x + w <= f.X + f.W - 6; x += 2)
                        {
                            int end = x; for (int i = 0; i < no.Count; i += 2) if (x > no[i] && x < no[i + 1]) { end = no[i + 1]; break; }
                            if (end > x) { x += ((end - x + 1) / 2 - 1) * 2; continue; }
                            double d = Math.Abs(x + w / 2 - rcx) + far; if (d < bd) { bd = d; bx = x; by = y; }
                        }
                    }
                    if (bx >= 0) { MemCtl(r, bx, by, w, h); return; }
                }
            }
            // face pleine : on prend la place sur la touche large (Action / Toggle) la plus proche, rétrécie d'autant
            Ctl bestw = null; double bdist = double.MaxValue; int nw = Math.Max(70, w0 * 4 / 5), nh = 0;
            foreach (Ctl c in items) if ((c.K == Kind.Action || c.K == Kind.Toggle) && c.W >= nw * 2 + 10 && c.H >= 26) { double d = Math.Abs(c.X + c.W / 2 - rcx) + 1.5 * Math.Abs(c.Y + c.H / 2 - rcy); if (d < bdist) { bdist = d; bestw = c; } }
            if (bestw != null)
            {
                nh = bestw.H; bestw.W -= nw + 4; bestw.DW = bestw.W; MemCtl(r, bestw.X + bestw.W + 4, bestw.Y, nw, nh); return;
            }
            r.Notes.Add("MÉMOIRES : aucune place libre sur la face pour la touche (à placer en vue config)");
        }
        static void MemCtl(RadioDef r, int x, int y, int w, int h)
        {
            Ctl t = new Ctl(); t.K = Kind.Action; t.Id = "memlist"; t.Label = t.DLabel = "MÉMOIRES"; t.Local = true; t.X = t.DX = x; t.Y = t.DY = y; t.W = t.DW = w; t.H = t.DH = h;
            t.DSet = t.DRead = t.DParse = t.DItems = ""; t.DOnVal = "1"; t.DOffVal = "0";
            t.Tip = "Liste des mémoires du poste : nom, mode, fréquence, relais, tonalité, clarifier ; Charger, Modifier, enregistrement et restauration de la configuration (MR / MW / MT, manuel CAT)."; r.C.Add(t);
        }
        // touche MÉMOIRES (FTX-1) au-dessus de BAND ▼ : liste, rappel, modification des mémoires du poste (MemList.cs)
        static void AddMemKey(RadioDef r)
        {
            if (!MemListForm.Supports(r.Key) || r.Find("memlist") != null) return;
            if (r.Key != "ftx1") { AddMemFree(r); return; }
            Ctl bd = r.Find("bd");   // touche MÉMOIRES au-dessus de BAND ▼ : même colonne, même largeur, dans le vide qui reste entre BAND et ce qui est au-dessus
            if (bd != null && !bd.Hidden && r.Find("memlist") == null)
            {
                int top = 0; foreach (Ctl c in r.C) if (c != bd && !c.Hidden && c.K != Kind.Frame && c.W > 0 && c.X < bd.X + bd.W && c.X + c.W > bd.X && c.Y + c.H <= bd.Y + 2 && c.Y + c.H > top) top = c.Y + c.H;
                int gp = 6, hh = Math.Min(bd.H, bd.Y - gp - top - gp);
                if (hh >= 22)
                {
                    Ctl t = new Ctl(); t.K = Kind.Action; t.Id = "memlist"; t.Label = t.DLabel = "MÉMOIRES"; t.Local = true; t.X = t.DX = bd.X; t.W = t.DW = bd.W; t.H = t.DH = hh; t.Y = t.DY = bd.Y - gp - hh;
                    t.DSet = t.DRead = t.DParse = t.DItems = ""; t.DOnVal = "1"; t.DOffVal = "0";
                    t.Tip = "Liste des mémoires du poste (canaux 001 à 099) : nom, mode, fréquence, décalage de relais, tonalité, clarifier. Lecture par MR / MT (manuel CAT FTX-1 2508-C, FT-710 2212-B) ; Charger, Modifier, enregistrement et restauration de la configuration."; r.C.Add(t);
                }
            }
        }
        static void Ftx1Fix(RadioDef r)
        {
            if (r.Key != "ftx1") return;
            Ctl kr = r.Find("kr"), ros = r.Find("rosmeas"), mk = r.Find("scopemk"), me = r.Find("meter"), mn = r.Find("menu"), tu = r.Find("tunemic");
            Ctl bi = r.Find("bi");
            Ctl m0 = r.Find("md0"), m1 = r.Find("md1"), f8 = r.Find("ft8");   // modes : une seule grille exacte (HRow maitre) : 15 modes + FT8/FT4 en 2 rangees de 8 cases identiques, MODE SUB sur 2 colonnes x 2 rangees ; marges egales dans le cadre
            if (m0 != null && m1 != null && f8 != null && !m0.Hidden && !m1.Hidden)
            {
                Ctl mf = null; int mcx = m0.X + m0.W / 2, mcy = m0.Y + m0.H / 2;
                foreach (Ctl f in r.C) if (f.K == Kind.Frame && !f.Hidden && mcx >= f.X && mcx <= f.X + f.W && mcy >= f.Y && mcy <= f.Y + f.H && (mf == null || f.W * f.H < mf.W * mf.H)) mf = f;
                int rgt = m1.X + m1.W, bot = m0.Y + m0.H;
                if (mf != null) { int mg = Math.Max(6, m0.X - mf.X); rgt = mf.X + mf.W - mg; bot = Math.Min(bot, mf.Y + mf.H - mg); }
                m0.W = rgt - m0.X; m0.H = bot - m0.Y; m0.Rows = 2; m0.NoStretch = true; m0.Tail = "ft8"; m0.Tail2 = "md1"; f8.TailOf = "md0"; m1.TailOf = "md0";
                foreach (Ctl c in new Ctl[] { m0 }) { c.DX = c.X; c.DW = c.W; c.DH = c.H; }
            }
            if (ros != null && kr != null) { ros.X = kr.X; ros.DX = ros.X; if (bi != null && bi.X + bi.W > ros.X + 40) { ros.W = bi.X + bi.W - ros.X; ros.DW = ros.W; } }   // de KEYER (bord gauche) jusqu'au bord droit de BK-IN
            if (me == null || mk == null || mn == null || tu == null) return;
            Ctl fr = null; int cx = me.X + me.W / 2, cy = me.Y + me.H / 2;
            foreach (Ctl f in r.C) if (f.K == Kind.Frame && !f.Hidden && cx >= f.X && cx <= f.X + f.W && cy >= f.Y && cy <= f.Y + f.H && (fr == null || f.W * f.H < fr.W * fr.H)) fr = f;
            if (fr == null) return;
            Ctl pk = r.Find("scopepk"); int w = me.W, h = me.H, y = mk.Y, gap = 8, right = fr.X + fr.W - 10; if (pk != null) h = pk.Y + pk.H - y; h = Math.Min(h, fr.Y + fr.H - 8 - y); if (h < 20) return;   // haut = haut de MARK, bas = bas de PEAK w = Math.Min(w, (right - (mk.X + mk.W + gap) - 2 * gap) / 3); if (w < 40) return;   // les trois touches tiennent à droite de MARK, avec un écart
            // écart unique entre SCOPE, SPAN, MARK, METER, MENU et TUNE : celui qui sépare SCOPE de SPAN
            Ctl sm = r.Find("scopem"), sp = r.Find("scopesp"); if (sm != null && sp != null && sp.X > sm.X + sm.W) gap = sp.X - (sm.X + sm.W);
            if (sp != null) { mk.X = sp.X + sp.W + gap; mk.DX = mk.X; }
            int left = mk.X + mk.W + gap; w = Math.Min(me.W, (right - left - 2 * gap) / 3); if (w < 40) return; w = (right - left - 2 * gap) / 3;   // trois touches de même largeur, de MARK jusqu'au bord droit
            foreach (Ctl c in new Ctl[] { me, mn, tu }) { c.Y = y; c.W = w; c.H = h; }
            me.X = left; mn.X = me.X + w + gap; tu.X = mn.X + w + gap;
            foreach (Ctl c in new Ctl[] { me, mn, tu, ros, mk }) if (c != null) { c.DX = c.X; c.DY = c.Y; c.DW = c.W; c.DH = c.H; }
        }

        class TNode { public Ctl Leaf; public TNode A, B; public bool Horiz; public double NW, NH; }
        static int[] TMarg(Ctl f, List<Ctl> ch, Dictionary<Ctl, int[]> old, out int[] cb)
        {
            int[] of = old[f]; cb = TBox(ch, old);
            return new int[] { Math.Max(6, Math.Min(14, cb[0] - of[0])), Math.Max(6, Math.Min(14, of[0] + of[2] - cb[0] - cb[2])), Math.Max(8, Math.Min(32, cb[1] - of[1])), Math.Max(6, Math.Min(14, of[1] + of[3] - cb[1] - cb[3])) };
        }
        // taille naturelle d'un cadre : bandes empilées (écarts compactés) ; largeur = bande la plus large
        static double[] TNat(Ctl f, Dictionary<Ctl, int[]> old, Dictionary<Ctl, List<Ctl>> kids)
        {
            List<Ctl> ch = kids.ContainsKey(f) ? kids[f] : null; int[] of = old[f];
            if (ch == null || ch.Count == 0) return new double[] { of[2], of[3] };
            int[] cb; int[] m = TMarg(f, ch, old, out cb);
            List<TSeg> bands = TSegs(ch, old, false); double h = 0, w = 0;
            for (int i = 0; i < bands.Count; i++)
            {
                h += bands[i].Hi - bands[i].Lo; if (i < bands.Count - 1) h += Math.Max(4, Math.Min(TGapMax, bands[i + 1].Lo - bands[i].Hi));
                List<TSeg> cols = TSegs(bands[i].Items, old, true); double bw = 0;
                for (int j = 0; j < cols.Count; j++) { bw += cols[j].Hi - cols[j].Lo; if (j < cols.Count - 1) bw += Math.Max(4, Math.Min(TGapMax, cols[j + 1].Lo - cols[j].Hi)); }
                w = Math.Max(w, bw);
            }
            return new double[] { w + m[0] + m[1], h + m[2] + m[3] };
        }
        static TNode TLeaf(Ctl f, Dictionary<Ctl, double[]> nat) { TNode n = new TNode(); n.Leaf = f; n.NW = nat[f][0]; n.NH = nat[f][1]; return n; }
        static TNode TJoin(TNode a, TNode b, bool horiz)
        {
            TNode n = new TNode(); n.A = a; n.B = b; n.Horiz = horiz;
            if (horiz) { n.NW = Math.Max(a.NW, b.NW); n.NH = a.NH + b.NH + TidyGap; } else { n.NW = a.NW + b.NW + TidyGap; n.NH = Math.Max(a.NH, b.NH); }
            return n;
        }
        static void TAssign(TNode n, int x, int y, int w, int h, Dictionary<Ctl, int[]> nr)
        {
            if (n.Leaf != null) { nr[n.Leaf] = new int[] { x, y, w, h }; return; }
            if (n.Horiz)
            {
                int h1 = (int)Math.Round((h - TidyGap) * n.A.NH / (n.A.NH + n.B.NH)); TAssign(n.A, x, y, w, h1, nr); TAssign(n.B, x, y + h1 + TidyGap, w, h - h1 - TidyGap, nr);
            }
            else
            {
                int w1 = (int)Math.Round((w - TidyGap) * n.A.NW / (n.A.NW + n.B.NW)); TAssign(n.A, x, y, w1, h, nr); TAssign(n.B, x + w1 + TidyGap, y, w - w1 - TidyGap, h, nr);
            }
        }
        // arbre de découpe : lignes de coupe libres (horizontales d'abord, puis verticales) ; à défaut, rangées par chevauchement vertical
        static bool tVertFirst;
        static TNode TTree(List<Ctl> fs, Dictionary<Ctl, int[]> old, Dictionary<Ctl, double[]> nat)
        {
            if (fs.Count == 1) return TLeaf(fs[0], nat);
            for (int pass = 0; pass < 2; pass++)
            {
                bool horiz = (pass == 0) != tVertFirst; List<Ctl> s = new List<Ctl>(fs);
                s.Sort(delegate(Ctl a, Ctl b) { int[] p = old[a], q = old[b]; int c = horiz ? p[1].CompareTo(q[1]) : p[0].CompareTo(q[0]); return c != 0 ? c : (horiz ? p[0].CompareTo(q[0]) : p[1].CompareTo(q[1])); });
                int maxEnd = int.MinValue;
                for (int i = 0; i < s.Count - 1; i++)
                {
                    int[] o = old[s[i]]; maxEnd = Math.Max(maxEnd, horiz ? o[1] + o[3] : o[0] + o[2]);
                    int[] n = old[s[i + 1]]; int nstart = horiz ? n[1] : n[0];
                    if (nstart < maxEnd - 2) continue;
                    return TJoin(TTree(s.GetRange(0, i + 1), old, nat), TTree(s.GetRange(i + 1, s.Count - i - 1), old, nat), horiz);
                }
            }
            List<Ctl> srt = new List<Ctl>(fs); srt.Sort(delegate(Ctl a, Ctl b) { return old[a][1].CompareTo(old[b][1]); });
            List<List<Ctl>> rows = new List<List<Ctl>>(); int rowBottom = int.MinValue;
            foreach (Ctl f in srt)
            {
                int[] o = old[f]; int cy = o[1] + o[3] / 2;
                if (rows.Count > 0 && cy < rowBottom) { rows[rows.Count - 1].Add(f); rowBottom = Math.Max(rowBottom, o[1] + o[3]); }
                else { List<Ctl> nrw = new List<Ctl>(); nrw.Add(f); rows.Add(nrw); rowBottom = o[1] + o[3]; }
            }
            List<TNode> rn = new List<TNode>();
            foreach (List<Ctl> row in rows)
            {
                row.Sort(delegate(Ctl a, Ctl b) { return old[a][0].CompareTo(old[b][0]); }); TNode cur = TLeaf(row[0], nat);
                for (int i = 1; i < row.Count; i++) cur = TJoin(cur, TLeaf(row[i], nat), false);
                rn.Add(cur);
            }
            TNode all = rn[0]; for (int i = 1; i < rn.Count; i++) all = TJoin(all, rn[i], true);
            return all;
        }
        // pose le cadre dans son rectangle puis justifie son contenu : bandes horizontales (éléments qui se recouvrent verticalement) étalées sur toute la
        // hauteur utile, et dans chaque bande les colonnes (éléments qui se recouvrent horizontalement) étalées sur toute la largeur ; les touches grossissent
        // de 35 % (hauteur) / 50 % (largeur) au plus, le reste va dans les espaces entre éléments ; potentiomètres, molette et grand S-mètre ne grossissent pas.
        class TSeg { public double Lo, Hi, NLo, NHi; public List<Ctl> Items = new List<Ctl>(); public bool Fix; public double Cap = TFixZoom; }
        static bool TFixed(Ctl c) { return c.K == Kind.Knob || c.K == Kind.Dial || (c.K == Kind.Gauge && (c.Id == "bigmeter" || c.Id == "bigmeter2")); }
        static List<TSeg> TSegs(List<Ctl> items, Dictionary<Ctl, int[]> old, bool horiz)
        {
            List<Ctl> s = new List<Ctl>(items); int ax = horiz ? 0 : 1, aw = horiz ? 2 : 3;
            s.Sort(delegate(Ctl a, Ctl b) { return old[a][ax].CompareTo(old[b][ax]); });
            List<TSeg> r = new List<TSeg>(); TSeg cur = null;
            foreach (Ctl c in s)
            {
                int[] o = old[c]; double lo = o[ax], hi = o[ax] + o[aw];
                if (cur != null && lo < cur.Hi - 1) { cur.Hi = Math.Max(cur.Hi, hi); cur.Items.Add(c); }
                else { cur = new TSeg(); cur.Lo = lo; cur.Hi = hi; cur.Items.Add(c); r.Add(cur); }
            }
            foreach (TSeg g in r) { g.Fix = true; foreach (Ctl c in g.Items) if (!TFixed(c)) { g.Fix = false; break; } }
            return r;
        }
        // potentiomètres / molette : l'agrandissement est limité par la place disponible dans l'autre sens (sinon espace vide autour)
        static void TCap(List<TSeg> segs, Dictionary<Ctl, int[]> old, double across, int dim)
        {
            foreach (TSeg g in segs) { if (!g.Fix) continue; double m = 1; foreach (Ctl c in g.Items) m = Math.Max(m, old[c][dim]); g.Cap = Math.Max(0, Math.Min(TFixZoom, across / m - 1)); }
        }
        static void TLayout(List<TSeg> segs, double start, double avail, double growCap)
        {
            int n = segs.Count; double sumW = 0, sumG = 0, stretchW = 0; double[] g = new double[Math.Max(1, n - 1)];
            for (int i = 0; i < n; i++) { double w = segs[i].Hi - segs[i].Lo; sumW += w; if (!segs[i].Fix) stretchW += w; if (i < n - 1) { g[i] = Math.Max(4, Math.Min(TGapMax, segs[i + 1].Lo - segs[i].Hi)); sumG += g[i]; } }
            double bas = sumW + sumG, cursor = start;
            if (avail < bas)
            {
                double sc = avail / bas;
                for (int i = 0; i < n; i++) { segs[i].NLo = cursor; segs[i].NHi = cursor + (segs[i].Hi - segs[i].Lo) * sc; cursor = segs[i].NHi + (i < n - 1 ? g[i] * sc : 0); }
                return;
            }
            double extra = avail - bas, totW = sumW, grow = Math.Min(extra, Math.Max(totW * growCap, n > 1 ? extra - TGapSoft * (n - 1) : 0)), z = grow / Math.Max(1, totW);
            double fixAct = 0; for (int i = 0; i < n; i++) if (segs[i].Fix) fixAct += (segs[i].Hi - segs[i].Lo) * Math.Min(z, segs[i].Cap);   // potentiomètres et molette : au plus 1,8 fois plus grands
            double nfGrow = stretchW > 0 ? Math.Max(0, grow - fixAct) : 0;
            if (stretchW <= 0) grow = fixAct; else grow = fixAct + nfGrow;
            double rest = extra - grow, gapAdd = n > 1 ? rest / (n - 1) : 0; if (n == 1) cursor += rest / 2;
            for (int i = 0; i < n; i++)
            {
                double w = segs[i].Hi - segs[i].Lo; double nw = w + (segs[i].Fix ? w * Math.Min(z, segs[i].Cap) : (stretchW > 0 ? nfGrow * w / stretchW : 0));
                segs[i].NLo = cursor; segs[i].NHi = cursor + nw; cursor = segs[i].NHi + (i < n - 1 ? g[i] + gapAdd : 0);
            }
        }
        static void TFill(Ctl f, int[] rect, Dictionary<Ctl, int[]> old, Dictionary<Ctl, List<Ctl>> kids)
        {
            f.X = rect[0]; f.Y = rect[1]; f.W = rect[2]; f.H = rect[3];
            List<Ctl> ch = kids.ContainsKey(f) ? kids[f] : null; if (ch == null || ch.Count == 0) return;
            int[] of = old[f], cb = TBox(ch, old);
            int ml = Math.Max(6, Math.Min(14, cb[0] - of[0])), mr = Math.Max(6, Math.Min(14, of[0] + of[2] - cb[0] - cb[2]));
            int mt = Math.Max(8, Math.Min(32, cb[1] - of[1])), mb = Math.Max(6, Math.Min(14, of[1] + of[3] - cb[1] - cb[3]));
            double tx = rect[0] + ml, ty = rect[1] + mt, tw = Math.Max(20, rect[2] - ml - mr), th = Math.Max(20, rect[3] - mt - mb);
            Dictionary<Ctl, double[]> nw = new Dictionary<Ctl, double[]>();   // x, y, w, h
            List<TSeg> bands = TSegs(ch, old, false); TCap(bands, old, tw, 2); TLayout(bands, ty, th, 1.0);
            foreach (TSeg b in bands)
            {
                double ry = (b.NHi - b.NLo) / Math.Max(1, b.Hi - b.Lo);
                List<TSeg> cols = TSegs(b.Items, old, true); TCap(cols, old, b.NHi - b.NLo, 3); TLayout(cols, tx, tw, 1.0);
                foreach (TSeg c in cols)
                {
                    double rx = (c.NHi - c.NLo) / Math.Max(1, c.Hi - c.Lo);
                    foreach (Ctl it in c.Items)
                    {
                        int[] o = old[it]; double ow = o[2] * rx, oh = o[3] * ry, cx = c.NLo + (o[0] + o[2] / 2.0 - c.Lo) * rx, cy = b.NLo + (o[1] + o[3] / 2.0 - b.Lo) * ry;
                        if (TFixed(it)) { double kz = Math.Max(0.3, Math.Min(TFixZoom + 1, Math.Min(rx, ry))); ow = o[2] * kz; oh = o[3] * kz; }
                        nw[it] = new double[] { cx - ow / 2, cy - oh / 2, ow, oh };
                    }
                }
            }
            foreach (Ctl it in ch)
            {
                double[] v = nw[it]; int nx = (int)Math.Round(v[0]), ny = (int)Math.Round(v[1]), nwid = Math.Max(8, (int)Math.Round(v[2])), nh = Math.Max(8, (int)Math.Round(v[3]));
                if (it.K == Kind.Frame) TFill(it, new int[] { nx, ny, nwid, nh }, old, kids); else { it.X = nx; it.Y = ny; it.W = nwid; it.H = nh; }
            }
        }
    }
}
