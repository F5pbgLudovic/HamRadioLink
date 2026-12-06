using System;
using System.Collections.Generic;

namespace HamRadioLink
{
    // Poste « Rocket » (F5RCT) : émetteur-récepteur HF (LSB / USB / CW) construit sur le jeu de commandes du FT-817 (OmniRig : Rocket.ini).
    // Le jeu de commandes du FT-817 reste entier (le firmware évolue ; ce que le poste ne traite pas est simplement ignoré) : la face par défaut ne montre que ce qu'il fait.
    // Disposition d'après l'export de son constructeur (2026-12-05) : cases de bande et de mode séparées, voyant CONNECTÉ, aiguille Po graduée jusqu'à 10 W.
    public static partial class Radios
    {
        // id, x, y, largeur, hauteur
        const string RocketLayout = "af,140,292,183,124;f_pwr,124,132,211,368;ptt,140,164,183,120;f_scr,345,132,1014,368;fa,358,160,566,216;sm,943,248,402,28;po,356,424,990,49;f_vfo,1369,132,336,366;split,1308,882,136,79;swap,1312,710,136,128;clar,1382,160,136,79;l_vb,1312,534,136,120;clarf,1422,252,216,234;clar0,1534,160,152,79;f_mode,124,510,736,470;f_dial,898,508,560,470;dial,912,536,319,319;step,978,876,200,88;bigmeter,936,192,410,148"
            + ";rb1,138,536,148,164;rb2,314,536,148,164;rb3,482,536,148,164;rb4,654,536,176,164;rb5,138,736,136,188;rb6,294,736,144,188;rb7,454,736,116,188;rb8,590,736,108,188;rb9,714,736,112,188;rm1,1490,511,212,148;rm2,1490,675,216,160;rm3,1490,847,220,132;rconn,138,424,180,52";
        // police (%) des éléments de la face Rocket
        const string RocketFonts = "ptt,250;po,200;split,200;swap,250;clar,200;l_vb,250;clar0,200;step,200;rb1,200;rb2,200;rb3,200;rb4,200;rb5,250;rb6,250;rb7,250;rb8,250;rb9,250;rm1,200;rm2,200;rm3,200;rconn,200;clarf,220";
        // éléments du FT-817 que le Rocket n'a pas : retirés de la face (le catalogue « Ajouter » garde toutes les commandes du FT-817)
        static readonly string[] RocketHidden = { "lock", "pwroff", "pwron", "l_busy", "l_tx", "l_swr", "l_cu", "l_do", "ctcss", "tone", "dcs", "rpt", "rpto", "f_tone", "tunemic", "band", "md0" };

        static void Dflt(Ctl t) { t.DSet = t.Set; t.DRead = t.Read; t.DParse = t.Parse; t.DItems = t.Items; t.DOnVal = t.OnVal; t.DOffVal = t.OffVal; t.DMin = t.Min; t.DMax = t.Max; t.DLabel = t.Label; t.DX = t.X; t.DY = t.Y; t.DW = t.W; t.DH = t.H; }

        // case séparée d'une rangée (même commande, même lecture, état lu par la rangée d'origine)
        static void RocketCell(RadioDef r, Ctl m, string id, string label, string item)
        {
            if (m == null || r.Find(id) != null) return;
            Ctl c = new Ctl(); c.K = Kind.Choice; c.Id = id; c.Label = label; c.Row = true; c.Rows = 1; c.Items = item; c.Share = m.Id;
            c.Set = m.Set; c.Read = m.Read; c.Parse = m.Parse; c.OnVal = m.OnVal; c.OffVal = m.OffVal; c.Min = m.Min; c.Max = m.Max; c.Fmt = m.Fmt; c.Step = m.Step; c.Accent = m.Accent; c.Hint = m.Hint; c.Period = Math.Max(m.Period, 5000);
            c.X = 0; c.Y = 0; c.W = 100; c.H = 60; r.C.Add(c);
        }

        static void RocketFace(RadioDef r)
        {
            if (r.Key != "rocket" || r.Find("rb1") != null) return;
            Ctl band = r.Find("band"), mode = r.Find("md0");
            if (band != null) { int n = 1; foreach (Item it in band.ItemList) RocketCell(r, band, "rb" + n++, it.Label, RowSplit.ItemText(it)); }
            if (mode != null) { int n = 1; foreach (Item it in mode.ItemList) RocketCell(r, mode, "rm" + n++, it.Label, RowSplit.ItemText(it)); }
            Ctl led = new Ctl(); led.K = Kind.Led; led.Id = "rconn"; led.Label = "CONNECTÉ"; led.Local = true; led.Cond = "conn"; led.Accent = "green"; led.ColOn = "46E070"; led.Period = 500;
            led.Hint = "Voyant qui s'allume tout seul quand le poste répond ; fixe ou clignotant, couleur au choix par clic droit."; r.C.Add(led);
            foreach (string id in RocketHidden) { Ctl h = r.Find(id); if (h == null) continue; if (id == "band" || id == "md0") h.Hidden = h.Ghost = true; else r.C.Remove(h); }      // rangées bande / mode : jamais affichées, elles lisent le poste pour les cases séparées ; le reste du FT-817 est retiré
            if (r.Find("af") == null) { Ctl af = new Ctl(); af.K = Kind.Knob; af.Id = "af"; af.Label = "AF"; af.Fmt = "pct"; af.Min = 0; af.Max = 100; af.FontPct = 100; af.Step = 1; af.Local = true; af.Accent = "green"; af.Period = 1000; af.X = 0; af.Y = 0; af.W = 100; af.H = 100;
                af.Hint = "Volume de l'écoute du Rocket sur le PC (le poste n'a pas de volume par CAT) : clic droit > carte son (entrée MICRO de Windows reliée au poste) et « Écouter la réception du poste sur le PC »."; r.C.Add(af); }
            foreach (string it in RocketLayout.Split(';'))
            {
                string[] p = it.Split(','); Ctl c = r.Find(p[0]); if (c == null) continue;
                c.X = int.Parse(p[1]); c.Y = int.Parse(p[2]); c.W = int.Parse(p[3]); c.H = int.Parse(p[4]);
            }
            foreach (string it in RocketFonts.Split(';')) { string[] p = it.Split(','); Ctl c = r.Find(p[0]); if (c != null) c.FontPct = int.Parse(p[1]); }
            Ctl pt = r.Find("ptt"); if (pt != null) pt.Label = "Tx";
            foreach (Ctl c in r.C) { Dflt(c); c.DFontPct = c.FontPct; c.DColOn = c.ColOn; }
            r.Notes.Add("Rocket (F5RCT) : poste HF (LSB / USB / CW) construit sur le jeu de commandes du FT-817 ; mêmes commandes CAT (fréquence 01, mode 07, split 02 / 82, CLAR 05 / 85 et décalage F5, PTT 08 / 88, bascule VFO A/B 81, S-mètre E7, puissance F7), le firmware pouvant en traiter d'autres plus tard : celles que le poste ne traite pas sont ignorées. Puissance maximale 10 W (échelle Po réglable : Paramètres > Réglage S-mètre puissance). Réglages CW (hauteur de la tonalité 5E, délai 60, vitesse 62) : lecture d'EEPROM non encore reprise par le programme. Éléments du FT-817 absents du Rocket : retirés de la face (toutes les commandes restent dans « Ajouter »).");
        }
    }
}
