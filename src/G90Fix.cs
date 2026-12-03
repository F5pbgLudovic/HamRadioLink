using System;
using System.Collections.Generic;

namespace HamRadioLink
{
    // Xiegu G90 : colonne ALIMENTATION / ÉMISSION de touches de même largeur (LOCK, TUNER, TUNE, COMP, ÉMISSION), vumètres S / Po / Swr à droite de l'aiguille,
    // « Tone CW » à la place de « Tonalité », touches du waterfall (PICS, PLAN, MOY, VITESSE, HOLD, EFFACER, ZOOM, PALETTE) au niveau de TUNE.
    public static partial class Radios
    {
        static void Pos(Ctl c, int x, int y, int w, int h) { c.X = c.DX = x; c.Y = c.DY = y; c.W = c.DW = w; c.H = c.DH = h; }
        static void G90Fix(RadioDef r)
        {
            Ctl tm0 = r.Find("tunemic"); bool g = r.Key == "g90" && tm0 != null; int ty = g ? tm0.Y : -1, th = g ? tm0.H : 0;
            ScopeRow(r, ty, th);
            if (r.Key != "g90") return;
            // 1. colonne d'alimentation / émission
            Ctl fp = r.Find("f_pwr"); Ctl lk = r.Find("lock"), tn = r.Find("tuner"), tu = r.Find("tune"), cp = r.Find("comp"), pt = r.Find("ptt");
            if (fp != null && lk != null && tn != null && tu != null && cp != null && pt != null)
            {
                int x = fp.X + 14, w = fp.W - 28, h = 40, gap = 8, y = fp.Y + 30;
                foreach (Ctl c in new[] { lk, tn, tu, cp }) { Pos(c, x, y, w, h); y += h + gap; }
                Pos(pt, x, y, w, Math.Max(50, fp.Y + fp.H - 12 - y));
            }
            // 2. vumètres à barres S, Po, Swr à droite de l'aiguille
            Ctl fs = r.Find("f_scr"), bm = r.Find("bigmeter"), sm = r.Find("sm"), po = r.Find("po"), sw = r.Find("swr"), ls = r.Find("l_busy"), lt = r.Find("l_tx");
            if (fs != null && bm != null && sm != null && po != null && sw != null)
            {
                int x = bm.X + bm.W + 12, w = fs.X + fs.W - 14 - x, top = bm.Y, attTop = int.MaxValue;
                foreach (string id in new[] { "att", "pre", "agc", "nb" }) { Ctl c = r.Find(id); if (c != null && c.Y > top) attTop = Math.Min(attTop, c.Y); }
                if (attTop == int.MaxValue) attTop = top + bm.H + 6;
                int avail = attTop - 6 - top, gap = 6, ledH = 18, h = Math.Max(20, Math.Min(34, (avail - 3 * gap - ledH) / 3));
                if (w > 120)
                {
                    sm.Label = sm.DLabel = "S"; po.Label = po.DLabel = "Po"; sw.Label = sw.DLabel = "Swr";
                    int y = top + 2; foreach (Ctl c in new[] { sm, po, sw }) { Pos(c, x, y, w, h); y += h + gap; }
                    if (ls != null && lt != null) { int lw = (w - 10) / 2; Pos(ls, x, y, lw, ledH); Pos(lt, x + lw + 10, y, lw, ledH); }
                }
            }
            // 2b. rangée FIL, ATT, PRÉAMPLI, AGC, NB : FIL ajouté à gauche d'ATT, cinq touches de même largeur
            { Ctl at = r.Find("att"), pr = r.Find("pre"), ag = r.Find("agc"), nb = r.Find("nb");
              if (fs != null && at != null && pr != null && ag != null && nb != null)
              {
                  if (r.Find("fil") == null)
                  {
                      Ctl f = new Bld(r).Cho("fil", "FIL", 0, 0, 100, at.H, "FIL1=01,FIL2=02,FIL3=03", "06@{v};", "04;", @"^0[14][0-9A-F]{2}(?<v>0[1-3]);$");
                      f.DSet = f.Set; f.DRead = f.Read; f.DParse = f.Parse; f.DItems = f.Items; f.DOnVal = f.OnVal; f.DOffVal = f.OffVal; f.DMin = f.Min; f.DMax = f.Max; f.DLabel = f.Label; f.DX = f.X; f.DY = f.Y; f.DW = f.W; f.DH = f.H;
                      f.Hint = "Filtre FI du mode courant : FIL1 / FIL2 / FIL3 (CI-V 06 : mode + filtre, lecture 04). Commande standard Icom, non confirmée sur le G90 : essai à faire sur le poste."; f.Tip = f.Hint;
                  }
                  Ctl fl = r.Find("fil"); int gap = 6, x0 = fs.X + 14, wAll = (fs.W - 28 - 4 * gap) / 5, y0 = at.Y, h0 = at.H; int xx = x0;
                  foreach (Ctl c in new[] { fl, at, pr, ag, nb }) { Pos(c, xx, y0, wAll, h0); xx += wAll + gap; }
              } }
            // 2c. deux cases de fréquence : VFO A et VFO B (VFO sélectionné lu par 03, l'autre par 25 01)
            { Ctl fa = r.Find("fa"); if (fa != null && fs != null)
              {
                  if (r.Find("fb") == null)
                  {
                      Ctl b2 = new Bld(r).Freq("fb", "VFO NON SÉLECT.", 0, 0, 100, 100, "2501{v:10};", "2501;", @"^2501(?<v>\d{10});$", "md0", "blue");
                      b2.DSet = b2.Set; b2.DRead = b2.Read; b2.DParse = b2.Parse; b2.DItems = b2.Items; b2.DOnVal = b2.OnVal; b2.DOffVal = b2.OffVal; b2.DMin = b2.Min; b2.DMax = b2.Max; b2.DLabel = b2.Label;
                      b2.Hint = "Fréquence de l'autre VFO (CI-V 25 01). Commande non confirmée sur le G90 : essai à faire sur le poste.";
                  }
                  Ctl fbq = r.Find("fb"); int gp = 10, w2 = (fa.W - gp) / 2; Pos(fbq, fa.X + w2 + gp, fa.Y, fa.W - w2 - gp, fa.H); Pos(fa, fa.X, fa.Y, w2, fa.H);
              } }
            // 2d. rangée des modes : USB | LSB | DATA-U | DATA-L | AM sur la 1re ligne, CW | NFM | WFM | CW-R sur la 2e
            { Ctl md = r.Find("md0"); if (md != null && md.K == Kind.Choice)
              {
                  md.Items = md.DItems = "USB=01,LSB=00,DATA-U=D1,DATA-L=D0,AM=02,CW=03,NFM=05,WFM=06,CW-R=07"; md.Spans = new[] { 1, 1, 1, 1, 2, 2, 1, 1, 2 }; md.Rows = 2;
                  md.Hint = "Modes : LSB, USB, DATA-U (USB données) et DATA-L (LSB données) par CI-V 26 00, AM, CW, NFM, WFM (06), CW-R. DATA-U / DATA-L et WFM : non confirmés sur le G90.";
              } }
            // 3. nom du bouton de note CW
            Ctl kp = r.Find("kp"); if (kp != null) { kp.Label = kp.DLabel = "Tone CW"; }
            Ctl ks = r.Find("ks"); if (ks != null) { ks.Label = ks.DLabel = "CW WPM"; }
            // 3b. cadre ACCORD : le gros bouton de fréquence à droite, sur toute la hauteur (de sa position haute au bas actuel de PAS), PAS à sa gauche
            Ctl fd = r.Find("f_dial"), dl = r.Find("dial"), st = r.Find("step");
            if (fd != null && dl != null && st != null)
            {
                int right = fd.X + fd.W - 14, left = fd.X + 14, top = dl.Y, bottom = st.Y + st.H, side = bottom - top;
                if (side > dl.W && right - side - 14 - left >= 80)
                {
                    Pos(dl, right - side, top, side, side); int sw2 = right - side - 14 - left; Ctl tz = r.Find("tunemic"); int th2 = 30, grp = tz != null ? st.H + 8 + th2 : st.H, gy = top + (side - grp) / 2;
                    Pos(st, left, gy, sw2, st.H); if (tz != null) Pos(tz, left, gy + st.H + 8, sw2, th2);   // TUNE (vert) sous PAS, même largeur, moins haut
                }
            }
        }
        // touches du waterfall (tous les postes à spectre), à la hauteur de TUNE sous le waterfall : à gauche et à droite de TUNE
        static void ScopeRow(RadioDef r, int fixY, int fixH)
        {
            if (r.Find("wf") == null) return;
            // 4. touches du waterfall, à la hauteur de TUNE (sous le waterfall) : à gauche et à droite de TUNE
            Ctl fw = r.Find("f_wf"), tm = r.Find("tunemic"), wfc = r.Find("wf");
            if (fw != null && wfc != null && (fixY >= 0 || tm == null || tm.Y < fw.Y || tm.Y + tm.H > fw.Y + fw.H))
            {   // TUNE n'est pas sous le waterfall : rangée de touches en bas du cadre, le spectre perd la hauteur de la rangée
                string[][] all = { new[] { "wf_peaks", "PICS", "Étiquettes des fréquences des signaux (clic = accorde le poste)." }, new[] { "wf_plan", "PLAN", "Plan de bandes sous le spectre (CW / numérique / phonie / balises)." }, new[] { "wf_avg", "MOY", "Moyennage du spectre : 1, 2, 3, 4 ou 6 trames." }, new[] { "wf_speed", "DÉFIL.", "Vitesse de la cascade : 0,5 ×, 1 ×, 2 ×, 3 ×." }, new[] { "wf_hold", "HOLD", "Fige le spectre et la cascade." }, new[] { "wf_clear", "EFFACER", "Efface la cascade." }, new[] { "wf_zout", "ZOOM −", "Élargit la plage affichée." }, new[] { "wf_zin", "ZOOM +", "Réduit la plage affichée autour de la fréquence du poste." }, new[] { "wf_pal", "PALETTE", "Change la palette de couleurs de la cascade." } };
                int n = all.Length, gap = 8, bh = fixY >= 0 ? fixH : 34, x0 = fw.X + 14, w = Math.Min(150, (fw.W - 28 - (n - 1) * gap) / n), by = fixY >= 0 ? fixY : fw.Y + fw.H - 8 - bh;
                if (w >= 56 && by - wfc.Y > 90)
                {
                    int total = n * w + (n - 1) * gap, xs = fw.X + (fw.W - total) / 2; if (fixY < 0) wfc.H = wfc.DH = by - 6 - wfc.Y;
                    for (int i = 0; i < n; i++)
                    {
                        if (r.Find(all[i][0]) != null) continue;
                        Ctl b = new Ctl(); b.K = Kind.Action; b.Id = all[i][0]; b.Label = b.DLabel = all[i][1]; b.Local = true; b.Tip = all[i][2];
                        b.DSet = b.DRead = b.DParse = b.DItems = ""; b.DOnVal = "1"; b.DOffVal = "0"; Pos(b, xs + i * (w + gap), by, w, bh); r.C.Add(b);
                    }
                }
            }
            else if (fw != null && tm != null)
            {
                string[][] left = { new[] { "wf_peaks", "PICS", "Étiquettes des fréquences des signaux (clic = accorde le poste)." }, new[] { "wf_plan", "PLAN", "Plan de bandes sous le spectre (CW / numérique / phonie / balises)." }, new[] { "wf_avg", "MOY", "Moyennage du spectre : 1, 2, 3, 4 ou 6 trames." }, new[] { "wf_speed", "DÉFIL.", "Vitesse de la cascade : 0,5 ×, 1 ×, 2 ×, 3 ×." } };
                string[][] right = { new[] { "wf_hold", "HOLD", "Fige le spectre et la cascade." }, new[] { "wf_clear", "EFFACER", "Efface la cascade." }, new[] { "wf_zout", "ZOOM −", "Élargit la plage affichée." }, new[] { "wf_zin", "ZOOM +", "Réduit la plage affichée autour de la fréquence du poste." }, new[] { "wf_pal", "PALETTE", "Change la palette de couleurs de la cascade." } };
                Action<string[][], int, int> row = delegate(string[][] defs, int x0, int x1)
                {
                    int n = defs.Length, gap = 8, w = Math.Min(150, (x1 - x0 - (n - 1) * gap) / n); if (w < 56) return; int total = n * w + (n - 1) * gap, xs = defs == left ? x1 - total : x0;
                    for (int i = 0; i < n; i++)
                    {
                        if (r.Find(defs[i][0]) != null) continue;
                        Ctl b = new Ctl(); b.K = Kind.Action; b.Id = defs[i][0]; b.Label = b.DLabel = defs[i][1]; b.Local = true; b.Tip = defs[i][2];
                        b.DSet = b.DRead = b.DParse = b.DItems = ""; b.DOnVal = "1"; b.DOffVal = "0"; Pos(b, xs + i * (w + gap), tm.Y, w, tm.H); r.C.Add(b);
                    }
                };
                row(left, fw.X + 14, tm.X - 12); row(right, tm.X + tm.W + 12, fw.X + fw.W - 14);
            }
        }
    }
}
