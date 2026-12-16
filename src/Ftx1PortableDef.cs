using System;
using System.Collections.Generic;

namespace HamRadioLink
{
    public static partial class Radios
    {
        public const string Ftx1pKey = "ftx1p";
        // famille d'un poste : « FTx1 Portable » se comporte comme le FTX-1 (menu, mémoires, VOX, égaliseur…)
        public static string Fam(string key) { return key == Ftx1pKey ? "ftx1" : key; }

        // Poste « FTx1 Portable » : la face complète du FTX-1 (clé d'origine pour toute la construction), puis les données en dur (Ftx1Portable_data) par-dessus ; sans réglage de la personne, c'est cette face qui s'affiche
        static RadioDef Ftx1Portable()
        {
            RadioDef r = Ftx1(); Harmonize(r);
            r.Key = Ftx1pKey; r.Name = "Yaesu FTX-1 Portable"; r.Portrait = true;
            r.C.RemoveAll(delegate(Ctl c) { return c.Id == "ant"; });   // bouton ANT du FTX-1 classique : le portable a le sien (u35, même commande)
            r.SetCustomLines(Ftx1pCustom);
            foreach (Ctl c in r.C) if (c.Custom) c.Custom = false;   // éléments du poste (pas des ajouts de la personne) : ils restent quand ses fichiers de réglages sont lus
            foreach (string line in Ftx1pCat)
            {
                string[] p = line.Split('\t'); if (p.Length < 3) continue; Ctl c = r.Find(p[0]); if (c == null) continue;
                switch (p[1])
                {
                    case "Removed": c.Removed = c.DRemoved = p[2] == "1"; break;
                    case "FontPct": { int v; if (int.TryParse(p[2], out v)) c.FontPct = c.DFontPct = Math.Max(40, Math.Min(300, v)); break; }
                    case "Label": c.Label = c.DLabel = p[2]; break;
                }
            }
            foreach (string line in Ftx1pLayout)
            {
                string[] p = line.Split('\t'); if (p.Length < 5) continue; Ctl c = r.Find(p[0]); if (c == null) continue;
                int x, y, w, h; if (!(int.TryParse(p[1], out x) && int.TryParse(p[2], out y) && int.TryParse(p[3], out w) && int.TryParse(p[4], out h))) continue;
                c.X = c.DX = x; c.Y = c.DY = y; c.W = c.DW = Math.Max(20, w); c.H = c.DH = Math.Max(14, h);
            }
            return r;
        }
        // « FTx1 Portable » juste après « Yaesu FTX-1 » dans la liste des postes
        static List<RadioDef> WithFtx1p(List<RadioDef> l)
        {
            int i = l.FindIndex(delegate(RadioDef x) { return x.Key == "ftx1"; });
            RadioDef p = Ftx1Portable(); if (i >= 0) l.Insert(i + 1, p); else l.Add(p);
            return l;
        }
    }
}
