﻿using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace HamRadioLink
{
    // FTX-1, zone MODE (MAIN / SUB) : toutes les touches ont la meme taille EN PIXELS DESSINES, ecart egal, MODE SUB plus grande (2 colonnes x 2 rangees), rien ne sort du cadre, a toutes les echelles.
    // Les touches sont mesurees sur l'image reellement dessinee (fond noir, les ecarts restent noirs).
    public static class Ftx1ModeTest
    {
        static List<int[]> Runs(Bitmap b, bool horizontal, int fixedPos, int from, int to)
        {   // plages continues de pixels non noirs : [debut, fin]
            List<int[]> r = new List<int[]>(); int start = -1;
            for (int i = from; i < to; i++)
            {
                Color c = horizontal ? b.GetPixel(i, fixedPos) : b.GetPixel(fixedPos, i); bool nz = c.R != 0 || c.G != 0 || c.B != 0;
                if (nz && start < 0) start = i; if (!nz && start >= 0) { r.Add(new int[] { start, i - 1 }); start = -1; }
            }
            if (start >= 0) r.Add(new int[] { start, to - 1 }); return r;
        }

        public static void Run(Action<bool, string> check)
        {
            RadioDef d = Radios.ByKey("ftx1"); Ctl m0 = d.Find("md0"), m1 = d.Find("md1"), f8 = d.Find("ft8");
            check(m0 != null && m1 != null && f8 != null && m0.Tail == "ft8" && m0.Tail2 == "md1" && f8.TailOf == "md0" && m1.TailOf == "md0", "FTX-1 modes : grille unique (FT8/FT4 et MODE SUB placees par la grille)");
            Ctl fr = null; int cx = m0.X + m0.W / 2, cy = m0.Y + m0.H / 2;
            foreach (Ctl f in d.C) if (f.K == Kind.Frame && !f.Hidden && cx >= f.X && cx <= f.X + f.W && cy >= f.Y && cy <= f.Y + f.H && (fr == null || f.W * f.H < fr.W * fr.H)) fr = f;
            check(fr != null, "FTX-1 modes : cadre de la zone trouve");
            int bad = 0, nb = 0; string first = ""; List<string> all2 = new List<string>(); int nc = (m0.ItemList.Length + 2) / 2;   // colonnes de cases : les modes et FT8/FT4 sur deux rangees ; MODE SUB vient ensuite
            for (int order = 0; order < 2; order++)
                for (float s = 0.6f; s <= 2.01f; s += 0.1f)
                {
                    Panel pane = new Panel(); pane.BackColor = Color.Black; HW w0 = Make.For(m0), w1 = Make.For(m1), w8 = Make.For(f8); HW[] all = order == 0 ? new HW[] { w0, w1, w8 } : new HW[] { w8, w1, w0 };
                    foreach (HW w in all) { pane.Controls.Add(w); w.Scale = s; }
                    foreach (HW w in all) w.ApplyBounds(); foreach (HW w in all) w.ApplyBounds();   // un second passage (relayout) ne doit rien changer
                    Rectangle frame = new Rectangle((int)Math.Round(fr.X * s), (int)Math.Round((fr.Y - HW.HeaderH) * s), (int)Math.Round(fr.W * s), (int)Math.Round(fr.H * s));
                    Rectangle zone = Rectangle.Union(Rectangle.Union(w0.Bounds, w1.Bounds), w8.Bounds); nb++; string why = "";
                    pane.SetBounds(0, 0, zone.Right + 4, zone.Bottom + 4); foreach (HW w in all) w.Visible = true;
                    using (Bitmap bm = new Bitmap(pane.Width, pane.Height))
                    {
                        using (Graphics gg = Graphics.FromImage(bm))
                        {   // meme composition que l'application : la grille (maitre) d'abord, puis FT8/FT4 et MODE SUB par-dessus
                            gg.Clear(Color.Black);
                            foreach (HW w in new HW[] { w0, w1, w8 }) using (Bitmap tmp = new Bitmap(w.Width, w.Height)) { w.DrawToBitmap(tmp, new Rectangle(0, 0, tmp.Width, tmp.Height)); gg.DrawImage(tmp, w.Left, w.Top); }
                        }
                        // la zone est entierement dans le cadre
                        if (!frame.Contains(zone)) why = "la zone sort du cadre " + zone + " / " + frame;
                        int ym1 = w0.Top + w0.Height / 4, ym2 = w0.Top + w0.Height * 3 / 4;
                        List<int[]> r1 = Runs(bm, true, ym1, w0.Left, w0.Right), r2 = Runs(bm, true, ym2, w0.Left, w0.Right);
                        bool full = (m0.ItemList.Length + 1) % 2 == 0;   // nombre impair de modes : FT8/FT4 finit la seconde rangee ; sinon sa derniere case reste vide
                        if (why == "" && (r1.Count != nc + 1 || r2.Count != nc + (full ? 1 : 0))) why = "nombre de touches mesurees : " + r1.Count + " et " + r2.Count + " (" + (nc + 1) + " attendues par rangee)";
                        if (why == "")
                        {
                            int cw = r1[0][1] - r1[0][0] + 1, gx = r1[1][0] - r1[0][1] - 1;
                            for (int i = 0; i < nc && why == ""; i++)
                                foreach (List<int[]> rr in new List<int[]>[] { r1, r2 })
                                {
                                    if (rr[i][1] - rr[i][0] + 1 != cw) { why = "largeur " + (rr[i][1] - rr[i][0] + 1) + " px au lieu de " + cw + " (colonne " + i + ", rangee " + (rr == r1 ? 1 : 2) + ")"; break; }
                                    if (rr[i][0] != r1[0][0] + i * (cw + gx)) { why = "ecart horizontal inegal (colonne " + i + ")"; break; }
                                }
                            int sw = r1[nc][1] - r1[nc][0] + 1, sw2 = r2[nc][1] - r2[nc][0] + 1;
                            if (why == "" && (sw != 2 * cw + gx || sw2 != sw || r1[nc][0] - r1[nc - 1][1] - 1 != gx)) why = "MODE SUB : largeur " + sw + " px au lieu de " + (2 * cw + gx) + " ou ecart different";
                            // hauteurs : colonne 0 (modes), colonne 7 (DATA-L / FT8-FT4), colonne MODE SUB
                            int xa = (r1[0][0] + r1[0][1]) / 2, xb = (r1[nc - 1][0] + r1[nc - 1][1]) / 2, xc = (r1[nc][0] + r1[nc][1]) / 2;
                            List<int[]> va = Runs(bm, false, xa, w0.Top, w0.Bottom), vb = Runs(bm, false, xb, w0.Top, w0.Bottom), vc = Runs(bm, false, xc, w0.Top, w0.Bottom);
                            if (why == "" && (va.Count != 2 || vb.Count != 2 || vc.Count != 1)) why = "mesure verticale : " + va.Count + ", " + vb.Count + ", " + vc.Count + " plages";
                            if (why == "")
                            {
                                int ch = va[0][1] - va[0][0] + 1, gy = va[1][0] - va[0][1] - 1;
                                foreach (List<int[]> vv in new List<int[]>[] { va, vb }) for (int k = 0; k < 2; k++) if (vv[k][1] - vv[k][0] + 1 != ch) { why = "hauteur " + (vv[k][1] - vv[k][0] + 1) + " px au lieu de " + ch + (vv == vb ? " (colonne DATA-L / FT8-FT4)" : ""); }
                                if (why == "" && (vb[0][0] != va[0][0] || vb[1][0] != va[1][0])) why = "rangees decalees";
                                if (why == "" && gx != gy) why = "ecart horizontal " + gx + " px different du vertical " + gy + " px";
                                if (why == "" && vc[0][1] - vc[0][0] + 1 != 2 * ch + gy) why = "MODE SUB : hauteur " + (vc[0][1] - vc[0][0] + 1) + " px au lieu de " + (2 * ch + gy);
                                if (why == "" && vc[0][0] != va[0][0]) why = "MODE SUB non alignee en haut";
                            }
                        }
                    }
                    if (why != "") { bad++; all2.Add(s.ToString("0.0") + "/" + order + ": " + why); if (first == "") first = "echelle " + s.ToString("0.0") + " ordre " + order + " : " + why; }
                    pane.Dispose();
                }
            check(bad == 0, "FTX-1 modes : touches de meme taille en pixels dessines, ecarts egaux, MODE SUB plus grande (2 x 2), dans le cadre, " + nb + " essais" + (bad > 0 ? " (" + bad + " en defaut, premier : " + first + ")" : ""));
        }
    }
}
