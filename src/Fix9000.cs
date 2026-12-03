using System;

namespace HamRadioLink
{
    // FTdx9000 : corrections d'après « FT DX 9000 SERIES CAT OPERATION REFERENCE » EH010H121 (commandes RM, KP, NL, SH, IS, ML), lu dans le PDF officiel :
    //  RM P1P1 ; = mètre à 2 chiffres (06 COMP, 07 ALC, 08 PO, 09 SWR, 10 ID, 11 VDD, 12 MIC) -> réponse RMppnnn (000-255) ; KP : 00-15 = 300 Hz + 50 Hz par pas ;
    //  NL P1 P2P2P2 : 000-255 ; SH P1 P2P2 : 00-31 ; IS P1 ±P2P2P2P2 : -1000 à +1000 Hz ; ML P1 P2P2P2 : ML0 = MONI 000 / 001, ML1 = niveau 001-255.
    public static partial class Radios
    {
        static void C9(Ctl c, string set, string read, string parse) { if (c == null) return; if (set != null) c.DSet = c.Set = set; if (read != null) { c.DRead = c.Read = read; c.DParse = c.Parse = parse; } }
        static void Ftdx9000Fix(RadioDef r)
        {
            if (r.Key != "ftdx9000") return;
            string[][] m = { new[] { "comp", "06" }, new[] { "alc", "07" }, new[] { "po", "08" }, new[] { "swr", "09" }, new[] { "idd", "10" }, new[] { "vdd", "11" } };
            foreach (string[] x in m) C9(r.Find(x[0]), null, "RM" + x[1] + ";", "^RM" + x[1] + @"(?<v>\d{3});$");
            Ctl c = r.Find("moni"); if (c != null) { C9(c, "ML0{v:3};", null, null); c.Hint = "ML0 : MONI 000 = OFF, 001 = ON (FT DX 9000 CAT Operation Reference EH010H121)."; }
            c = r.Find("kp"); if (c != null) { c.DMax = c.Max = 15; c.DMin = c.Min = 0; c.Step = 1; c.DFmt = c.Fmt = "pitch50"; c.Hint = "KP : 00 = 300 Hz, +50 Hz par pas, 15 = 1050 Hz (EH010H121)."; }
            c = r.Find("nbl"); if (c != null) { c.DMax = c.Max = 255; c.DMin = c.Min = 0; c.Hint = "NL P1 : 000 à 255 (EH010H121)."; }
            c = r.Find("width"); if (c != null) { c.DMax = c.Max = 31; c.DMin = c.Min = 0; c.Hint = "SH P1 : 00 (anti-horaire) à 31, 16 = centre (EH010H121)."; }
            c = r.Find("shift"); if (c != null) { c.DMax = c.Max = 1000; c.DMin = c.Min = -1000; c.Hint = "IS P1 : -1000 à +1000 Hz (EH010H121)."; }
            r.Notes.Add("FTdx9000 : mètres RM à 2 chiffres (RM06 COMP, RM07 ALC, RM08 PO, RM09 SWR, RM10 ID, RM11 VDD), KP 00-15, NL 000-255, SH 00-31, IS ±1000, ML0 à 3 chiffres : corrigés d'après la référence CAT officielle EH010H121. Non essayé sur le poste.");
        }
    }
}
