using System;
using System.Collections.Generic;
using System.Text;

namespace HamRadioLink
{
    // Catalogues CAT Yaesu complémentaires (famille « yaesu-a »), au même format que Catalogs.D : « commande|nom|envoi|lecture ».
    //  - ftdx1200 : manuel « FTDX1200 CAT Operation Reference Book » (1507-E0) : mêmes commandes que le FTdx3000 plus DT (date et heure) et ZI (CW AUTO ZERO IN).
    //  - ftdx9000 : manuel « FTDX9000 Operating Manual, CAT » : liste de 61 commandes (pas de AB, AI, BA, BI, BS, CO, CS, EX, FS, KP, MS, NA, PS, RA, RF, SF, SV, ST, TS, VF, VM ... ) plus DP (écran TFT).
    //  - ftx1 : FT-710 + ce que le dépôt Hamlib du FTX-1 (d'après le manuel FTX-1 CAT OM 2508-C) ajoute : FR (FR%02d), MX.
    //  - corrections de notation des catalogues FT-710 / FTdx101 / FTX-1 (signe IS, VD à 2 chiffres) et entrées préfixées SS04, CF000, CF001 qui permettent de valider
    //    LEVEL du scope, CLAR RX/TX et le décalage de CLAR, que la notation « P1P2... » du manuel ne sait pas exprimer (signe, point décimal).
    // Ensure() est appelée par YaesuModel (YaesuFam.cs) ; à l'intégration elle peut aussi l'être depuis le constructeur statique de Catalogs.
    public static class CatalogsY2
    {
        static bool done;
        // commandes du manuel FTdx9000 (liste « CONTROL COMMAND TABLES »)
        public const string C9000 = "AC AG AN BC BD BP BU BY CH CN CT DA DN DP FA FB FR FT GT IF IS KM KS KY LK MC MD MG ML MR MW NB NL NR OI OS PA PB PC PL PR QI QR RC RD RG RL RT RU SC SD SH SM SQ TX UL UP VD VG VX XT";

        public static void Ensure()
        {
            lock (typeof(CatalogsY2))
            {
                if (done) return; done = true;
                Dictionary<string, string> d = Catalogs.D;
                // --- corrections de notation FT-710 / FTdx101
                foreach (string k in new[] { "ft710", "ftdx101" })
                {
                    Put(d, k, "IS|IF-SHIFT|ISP1P2-/+P4P4P4P4;|ISP1;");                       // P3 = signe (+ / -), P4 = 0 à 1200 Hz par 20 Hz
                    Put(d, k, "VD|VOX DELAY TIME / DATA VOX DELAY TIME|VDP1P1;|VD;");        // manuel : « V D P1 P1 ; » = 2 chiffres, 00 (30 ms) à 33 (3000 ms)
                    Put(d, k, "SS04|SPECTRUM SCOPE LEVEL|SS04-/+P4P5.P7;|SS04;");           // SS P1=0 P2=4 (LEVEL) : signe, 2 chiffres, point, 1 chiffre (ex. SS04+10.0;)
                    Put(d, k, "CF000|CLAR RX / TX ON-OFF|CF000P4P5P6P7P8;|CF000;");        // CF P1=0 P2=0 P3=0 : P4 RX CLAR, P5 TX CLAR, P6 à P8 = 000
                    Put(d, k, "CF001|CLAR FREQUENCY|CF001-/+P5P6P7P8;|CF001;");            // CF P1=0 P2=0 P3=1 : signe et 4 chiffres (0000 à 9999 Hz)
                }
                Put(d, "ftdx101", "VT|VCT (VC TUNE)|VTP1P2-/+P4;|VTP1;");   // manuel CAT FTDX101 : P1 0 MAIN / 1 SUB, P2 0 OFF / 1 ON / 2 défaut, P3 signe, P4 0 à 9
                // --- FTdx1200
                string t3; if (d.TryGetValue("ftdx3000", out t3))
                {
                    StringBuilder b = new StringBuilder(t3.TrimEnd());
                    b.Append("\nDT|DATE AND TIME|DTP1P2P2P2P2P2P2;|DTP1;");
                    b.Append("\nZI|ZERO IN (CW AUTO ZERO IN)|ZI;|");
                    d["ftdx1200"] = b.ToString() + "\n";
                    // --- FTdx9000 : le chapitre CAT du manuel ne liste que 61 commandes (C9000) ; les autres (BS, PS, RM, AB...) ne sont pas confirmées mais gardées du FTdx3000
                    // (même génération) pour ne pas retirer de la face les touches du poste ; DP (écran TFT) vient du manuel FTdx9000.
                    d["ftdx9000"] = System.Text.RegularExpressions.Regex.Replace(System.Text.RegularExpressions.Regex.Replace(System.Text.RegularExpressions.Regex.Replace(t3.TrimEnd(), @"(?m)^RM\|READ METER\|\|RMP1;", "RM|READ METER||RMP1P1;"), @"(?m)^ML\|[^\r\n]*", "ML|MONITOR LEVEL|MLP1P2P2P2;|MLP1;"), @"(?m)^KP\|[^\r\n]*", "KP|KEY PITCH|KPP1P1;|KP;") + "\nDP|TFT DISPLAY SET|DPP1;|DP;\n";   // EH010H121 : RM à 2 chiffres, ML P2 sur 3 chiffres\n";
                }
                // --- FTX-1 : base FT-710 + commandes ajoutées par le manuel FTX-1
                string t7; if (d.TryGetValue("ft710", out t7))
                {
                    StringBuilder b1 = new StringBuilder(t7.TrimEnd());
                    b1.Append("\nFR|FUNCTION RX|FRP1P1;|FR;");
                    b1.Append("\nMX|MOX SET|MXP1;|MX;");
                    d["ftx1"] = b1.ToString() + "\n";
                    Put(d, "ftx1", "BS|BAND SELECT|BSP1P2P3;|");   // FTX-1 : BS P1 P2P3 (P1 = 0 MAIN / 1 SUB, puis code de bande sur 2 chiffres), code du depot Hamlib (CAT 2507-B)
                }
            }
        }
        // remplace la ligne de la commande (clé = texte avant le premier « | ») ou l'ajoute
        static void Put(Dictionary<string, string> d, string cat, string line)
        {
            string t; if (!d.TryGetValue(cat, out t)) return; string cmd = line.Substring(0, line.IndexOf('|') + 1);
            string[] ls = t.Split('\n'); bool found = false;
            for (int i = 0; i < ls.Length; i++) if (ls[i].StartsWith(cmd)) { ls[i] = line; found = true; break; }
            string r = string.Join("\n", ls); if (!found) r = r.TrimEnd('\n', '\r') + "\n" + line + "\n";
            d[cat] = r;
        }
    }
}
