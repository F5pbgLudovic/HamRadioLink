using System;
using System.Collections.Generic;
using System.Drawing;

namespace HamRadioLink
{
    // Vue config : une rangée de cases (bandes, modes, choix en ligne) est un seul bloc à l'écran ; « Éclater » la remplace par autant de cases indépendantes,
    // à la même place, à la même taille et au même dessin (une case = un choix à un seul libellé). Chacune peut ensuite être déplacée, supprimée ou réglée seule.
    // Les touches rangées dans la grille d'un maître (FT8/FT4, MODE SUB…) sont reposées à l'endroit où le maître les affichait.
    public static class RowSplit
    {
        public static bool Can(Ctl r) { return r != null && r.K == Kind.Choice && r.Row && r.ItemList.Length >= 2; }
        // une chaîne « Libellé=code|alias » par case
        public static string ItemText(Item it) { string s = it.Label + "=" + it.Code; foreach (string a in it.Alias) s += "|" + a; return s; }
        // Construit les nouvelles cases (non ajoutées au poste) d'après la disposition réelle de la rangée ; repose aussi les touches de grille du maître.
        // scale = pixels par unité de conception de la rangée affichée.
        public static List<Ctl> Build(RadioDef cur, HRow hr, float scale)
        {
            List<Ctl> res = new List<Ctl>(); Ctl r = hr.Def; if (!Can(r) || scale <= 0) return res;
            Rectangle[] cells = hr.TestCells(); Item[] its = r.ItemList; if (cells.Length != its.Length) return res;
            for (int i = 0; i < its.Length; i++)
            {
                Rectangle q = cells[i]; Ctl c = new Ctl(); c.K = Kind.Choice; c.Custom = true; c.Row = true; c.Rows = 1; c.Items = ItemText(its[i]); c.Label = its[i].Label;
                c.Set = r.Set; c.Read = r.Read; c.Parse = r.Parse; c.OnVal = r.OnVal; c.OffVal = r.OffVal; c.Min = r.Min; c.Max = r.Max; c.Fmt = r.Fmt; c.Step = r.Step; c.Accent = r.Accent; c.TxOnly = r.TxOnly; c.Hint = r.Hint; c.Period = Math.Max(r.Period, 5000);
                c.FontPct = r.FontPct; c.ColOn = r.ColOn; c.ColOff = r.ColOff; c.Share = r.Custom ? "" : r.Id;
                c.X = r.X + (int)Math.Round(q.X / scale); c.Y = r.Y + (int)Math.Round(q.Y / scale); c.W = Math.Max(8, (int)Math.Round(q.Width / scale)); c.H = Math.Max(8, (int)Math.Round(q.Height / scale));
                res.Add(c);
            }
            if (r.Tail != null)
            {
                Rectangle[] tl = new Rectangle[] { hr.TestTail1, hr.TestTail2 }; string[] ids = new string[] { r.Tail, r.Tail2 };
                for (int i = 0; i < 2; i++)
                {
                    Ctl t = ids[i] != null ? cur.Find(ids[i]) : null; if (t == null || tl[i].IsEmpty) continue;
                    t.X = r.X + (int)Math.Round(tl[i].X / scale); t.Y = r.Y + (int)Math.Round(tl[i].Y / scale); t.W = Math.Max(24, (int)Math.Round((tl[i].Width + 1) / scale)); t.H = Math.Max(16, (int)Math.Round((tl[i].Height + 1) / scale));
                }
            }
            return res;
        }
    }
}
