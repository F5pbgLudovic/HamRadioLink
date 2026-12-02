using System;
using System.Collections.Generic;

namespace HamRadioLink
{
    public static partial class Radios
    {
        // Xiegu X6200 : fonctions du tableau CI-V « Implementation of Firmware V1.0.6 » (Radioddity, 2025-06-20) absentes de la face de la famille Icom :
        //  - mode, drapeau DATA et filtre FIL1-3 : une seule commande 26 00 <mode> <data> <filtre> (le tableau ne donne ni 04 ni 06) ;
        //  - VFO A / VFO B (07 00 / 07 01), A = B (copie de la fréquence et du mode dans l'autre VFO, par 25 01 et 26 01) ;
        //  - largeur du filtre FI (1A 03, tableau 5 : lecture seule).
        // Le menu du poste (réglages 1 / 2, affichage, système, mémoire) n'a AUCUNE commande CI-V dans ce tableau : pas d'accès menu possible.
        static void XgFace6200(RadioDef r)
        {
            Ctl md = r.Find("md0");
            if (md != null)
            {
                md.Read = md.DRead = "2600;"; md.Parse = md.DParse = @"^2600(?<v>[0-9A-F]{2})[0-9A-F]{4};$"; md.Set = md.DSet = "26@M{v};";
                md.Hint = md.Hint + " X6200 : mode par 26 00 <mode> <data> <filtre> (tableau 3 du manuel CI-V : 00 LSB, 01 USB, 02 AM, 03 CW, 05 NFM, 07 CW-R) ; le drapeau DATA et le filtre sont conservés.";
            }
            Bld b = new Bld(r); Ctl c;
            c = b.Tog("xdata", "DATA", 1264, 248, 108, 40, "26@D{v};", "2600;", @"^2600[0-9A-F]{2}(?<v>0[01])[0-9A-F]{2};$", "01", "00");
            c.Hint = "Mode DATA (LSB-D / USB-D) : 2e octet de 26 00 (00 = mode normal, 01 = DATA ; tableau 3 du manuel CI-V X6200). Réservé à LSB et USB.";
            c = b.Row("xfil", "FILTRE FI", 1380, 248, 330, 40, 1, "FIL1=01,FIL2=02,FIL3=03", "26@F{v};", "2600;", @"^2600[0-9A-F]{4}(?<v>0[1-3]);$");
            c.Hint = "Filtre FIL1 / FIL2 / FIL3 : 3e octet de 26 00 (tableau 3 du manuel CI-V X6200). Le filtre change pour les deux VFO.";
            c = b.Act("vfoa", "VFO A", 1380, 200, 108, 40, "0700;"); c.Hint = "07 00 : sélectionne le VFO A comme VFO principal (tableau 1 du manuel CI-V X6200).";
            c = b.Act("vfob", "VFO B", 1496, 200, 108, 40, "0701;"); c.Hint = "07 01 : sélectionne le VFO B comme VFO principal (tableau 1 du manuel CI-V X6200).";
            c = b.Act("a2bx", "A = B", 1496, 152, 108, 40, "07@A2B;"); c.Hint = "Copie la fréquence et le mode du VFO sélectionné dans l'autre VFO (le poste n'a pas de commande 07 A0 : 25 01 puis 26 01, comme l'appui long sur la touche A/B).";
            c = b.Act("ft8x", "FT8/FT4", 1612, 152, 108, 40, "26@UD;164100;164000;162200;164400;");
            c.Hint = "Réglage rapide pour les modes numériques (d'après la touche FT8/FT4 du FT-2000) : USB + DATA (26 00), DNF, NR, NB et COMP coupés (16 41, 16 40, 16 22, 16 44). Le filtre est conservé. Puissance : le manuel X6200 conseille 5 W au plus en modes numériques.";
            c = b.Knob("xgw", "LARGEUR FI", 1714, 300, 80, 90, 0, 49, "", "1A03;", @"^1A03(?<v>[0-9]{2,4});$", "xgw");
            c.Hint = "Largeur du filtre FI (1A 03, tableau 5 du manuel CI-V X6200 : SSB / CW 0 à 9 = 50 à 500 Hz, 10 à 40 = 600 à 3600 Hz ; AM / NFM 0 à 49 = 200 à 10000 Hz). Lecture seule : le tableau ne donne pas de commande d'écriture.";
            r.Notes.Add("X6200 (CI-V V1.0.6) : mode / DATA / filtre par 26 00, VFO A / B (07 00 / 07 01), A = B (25 01 + 26 01), largeur du filtre FI (1A 03, lecture). Menu du poste : aucune commande CI-V, pas d'accès possible.");
        }
    }
}
