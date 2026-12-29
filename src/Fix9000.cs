using System;

namespace HamRadioLink
{
    // FTdx9000 : corrections d'après « FT DX 9000 SERIES CAT OPERATION REFERENCE » EH010H121 (commandes RM, KP, NL, SH, IS, ML), lu dans le PDF officiel :
    //  RM P1P1 ; = mètre à 2 chiffres (06 COMP, 07 ALC, 08 PO, 09 SWR, 10 ID, 11 VDD, 12 MIC) -> réponse RMppnnn (000-255) ; KP : 00-15 = 300 Hz + 50 Hz par pas ;
    //  NL P1 P2P2P2 : 000-255 ; SH P1 P2P2 : 00-31 ; IS P1 ±P2P2P2P2 : -1000 à +1000 Hz ; ML P1 P2P2P2 : ML0 = MONI 000 / 001, ML1 = niveau 001-255.
    public static partial class Radios
    {
        static void C9(Ctl c, string set, string read, string parse) { if (c == null) return; if (set != null) c.DSet = c.Set = set; if (read != null) { c.DRead = c.Read = read; c.DParse = c.Parse = parse; } }
        // Choix du VFO, avant le contrôle des commandes (YaesuFam.FixYaesu) : VS n'est pas dans le manuel. FR dit quel récepteur on entend (0 et 1 : VFO-A, 2 : les deux, 3 : VFO-B seul), FT lequel émet (0 : VFO-A, 1 : VFO-B).
        // Dans le programme, 0 = A et 1 = B, comme pour les autres postes ; l'émission suit le VFO choisi, comme sur le FT-2000 (Rig.Set).
        static void Ftdx9000Vfo(RadioDef r)
        {
            Ctl v = r.Find("vs"), s = r.Find("split");
            if (v != null) { v.Items = "A=0|FR,B=1|3"; v.Set = "FR{v:0=0|1=3};"; v.Read = "FR;"; v.Parse = @"^(?:(?<v>FR)[0-2]|FR(?<v>3));$"; v.Hint = "FR : 0 = on entend le VFO-A, 3 = le VFO-B seul ; FT suit : émission sur le même VFO (EH010H121)."; }
            if (s != null) { s.Parse = @"^FT(?<v>[01]);$"; s.OnVal = "1"; s.OffVal = "0"; s.Hint = "FT : 0 = émission sur le VFO-A, 1 = sur le VFO-B (EH010H121)."; }
        }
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
            // MD P1 : 0 = VFO-A, 1 = VFO-B (EH010H121) : le VFO-B a son propre mode, à la différence du FTdx3000 dont vient la base. Pas de touche en plus sur la face (visible seulement en vue config)
            Ctl ma = r.Find("md0"), fb = r.Find("fb");
            if (ma != null && fb != null && r.Find("md1") == null)
            {
                c = new Bld(r).Cho("md1", "MODE VFO-B", fb.X, fb.Y + fb.H + 4, 120, 40, ma.Items, "MD1{v};", "MD1;", @"^MD1(?<v>[0-9A-F]);$"); c.Hidden = true; c.Hint = "MD P1 = 1 : mode du VFO-B (EH010H121)."; c.Keep();
                fb.Ref = "md1"; fb.Hint = "FB : fréquence du VFO-B ; son mode est lu par MD1 (EH010H121)."; r.Notes.RemoveAll(delegate(string s) { return s.StartsWith("md1 :"); });
            }
            r.Notes.Add("FTdx9000 : mètres RM à 2 chiffres (RM06 COMP, RM07 ALC, RM08 PO, RM09 SWR, RM10 ID, RM11 VDD), KP 00-15, NL 000-255, SH 00-31, IS ±1000, ML0 à 3 chiffres : corrigés d'après la référence CAT officielle EH010H121. Non essayé sur le poste.");
        }
    }
}
