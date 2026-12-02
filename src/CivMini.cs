using System;
using System.Collections.Generic;
using System.Text;

namespace HamRadioLink
{
    // Catalogues CI-V « réduits » des postes dont le tableau des commandes a été relu dans le manuel (rapport _hors-github\recherche-icom.md) mais n'a pas de .civ transcrit :
    // IC-7200, IC-7600, IC-7700, IC-7800, IC-746PRO, IC-718. Ils servent au contrôle de conformité de la face avant (CivConforms) et au poste simulé ; seules les commandes
    // et sous-commandes du tableau y figurent (les données ne sont pas décrites sauf niveaux 14 xx / 15 xx : BCD 2 octets 0000-0255).
    // Syntaxe : jetons séparés par des espaces ; « CC » = commande seule, « CC.SS » = commande + sous-commande, « CC.SS-TT » = plage hexadécimale de sous-commandes.
    public static class CivMini
    {
        // IC-7700 / IC-7800 (manuel IC-7700 p. 14-3 à 14-9 ; le tableau du 7800 est identique)
        const string C7700 = "00 01 02 03 04 05 06 07 08 09 0A 0B 0C 0D 0E 0F 10 11 12.00-03 13 14.01-03 14.05-0F 14.11-19 15.01 15.02 15.05 15.11-16 16.02 16.12 16.22 16.32 16.40-48 16.4C-4F 16.50 16.53 16.55-58 17 18.00-01 19 1A.00-0A 1B 1C.00-04 1E 21.00-02 25 26";
        // IC-7600 (manuel IC-7600 p. 12-2 à 12-8) : mêmes 14 / 15 / 16 que le 7700 ; ni 18, ni 21, ni 25 / 26 dans le tableau
        const string C7600 = "00 01 02 03 04 05 06 07 08 09 0A 0B 0C 0D 0E 0F 10 11 12.00-03 13 14.01-03 14.05-0F 14.11-19 15.01 15.02 15.05 15.11-16 16.02 16.12 16.22 16.32 16.40-48 16.4C-4F 16.50 16.53 16.55-58 17 19 1A.00-0A 1B 1C.00-02 1E";
        // IC-746PRO (manuel p. 95-98) : pas de 16 50 (lock), de 18, de 21, de 14 12 / 14 15 / 14 17
        const string C746 = "00 01 02 03 04 05 06 07 08 09 0A 0B 0C 0D 0E 0F 10 11 12 14.01-0F 15.01 15.02 15.11-13 16.02 16.12 16.22 16.40-49 16.4B-4C 19 1A.00-05 1C.00-01";
        // IC-7200 (manuel p. 89-91) : ni 21, ni 12, ni 16 45, ni 14 15 ; largeur de filtre = 1A 02
        const string C7200 = "00 01 02 03 04 05 06 07 08 09 0A 0B 0E 0F 10 11 14.01-0F 14.12 14.16 14.17 15.01 15.02 15.11-13 16.02 16.12 16.22 16.40 16.41 16.44 16.46-48 16.4F 16.50 18.00-01 19 1A.02-05 1C.00-02";
        // IC-718 (manuel p. 5-3 à 5-5) : ni 18, ni 21, ni 12, ni PBT, ni 16 12, 16 32, 16 45, 16 48, 16 50 ; 1C 01 = état émission
        const string C718 = "00 01 02 03 04 05 06 07 08 09 0A 0B 0E 0F 10 11 14.01-03 14.06 14.09-0C 14.0F 15.01 15.02 15.11-13 16.02 16.22 16.40 16.41 16.44 16.46 16.47 19 1A.01 1C.00-01";

        public static void Load(Dictionary<string, string> d)
        {
            d["ic7700"] = Build(C7700); d["ic7800"] = Build(C7700); d["ic7600"] = Build(C7600); d["ic746pro"] = Build(C746); d["ic7200"] = Build(C7200); d["ic718"] = Build(C718);
            Radios.OldCatalogs(d);   // anciens Icom (IcomOld.cs)
        }
        static string Build(string spec)
        {
            StringBuilder sb = new StringBuilder("\n");
            foreach (string tok in spec.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string cmd = tok.Substring(0, 2);
                if (tok.Length == 2) { sb.Append(cmd).Append("||see manual|command of the manual table\n"); continue; }
                string r = tok.Substring(3); int lo, hi; int dash = r.IndexOf('-');
                lo = Convert.ToInt32(dash < 0 ? r : r.Substring(0, dash), 16); hi = dash < 0 ? lo : Convert.ToInt32(r.Substring(dash + 1), 16);
                for (int s = lo; s <= hi; s++)
                {
                    string data = "see manual";
                    if (cmd == "14" || (cmd == "15" && s != 0x01 && s != 0x05 && s != 0x07)) data = "BCD 2 bytes 0000~0255";
                    else if (cmd == "16") data = "1 byte";
                    else if (cmd == "18") data = "none";
                    sb.Append(cmd).Append('|').Append(s.ToString("X2")).Append('|').Append(data).Append("|command of the manual table\n");
                }
            }
            return sb.ToString();
        }
    }
}
