using System;
using System.Collections.Generic;

namespace HamRadioLink
{
    // Faces avant du groupe ia2 : IC-7610, IC-9700, IC-705, IC-7300, IC-7300MK2, IC-905, IC-7100, IC-7000, IC-7410, IC-7850 / 7851, IC-7760.
    // Sources : manuels d'utilisation (« Panel description / Front panel ») et manuels CI-V de chaque poste (voir le rapport report-ia2.md).
    public static partial class Radios
    {
        static Dictionary<string, string> IFD(params string[] kv)
        {
            Dictionary<string, string> d = new Dictionary<string, string>(); for (int i = 0; i + 1 < kv.Length; i += 2) d[kv[i]] = kv[i + 1]; return d;
        }
        static void IFStd(RadioDef r, IM m, Dictionary<string, string> over, string note) { IFStd(r, m, over, note, true); }
        static void IFStd(RadioDef r, IM m, Dictionary<string, string> over, string note, bool own)
        {
            IFExtras(r, m, own);
            IFPrefix(r, "apf", "APF "); IFPrefix(r, "nwid", "NOTCH "); IFPrefix(r, "txbw", "TX ");
            IFItems(r, "scps", "FAST=00,MID=01,SLOW=02"); IFItems(r, "scpv", "VBW ÉTR.=00,VBW LARGE=01"); IFItems(r, "scpr", "RBW LARGE=00,RBW MOY.=01,RBW ÉTR.=02");
            { Ctl t = r.Find("tstep"); if (t != null && t.Row) { t.Row = false; t.Rows = 1; t.W = 136; t.H = 56; } }
            { Ctl v = r.Find("vmem"); if (v != null) { v.Rows = 1; v.H = 36; } }
            IFLayout(r, m, over); IFCheck(r);
            if (note != null && note.Length > 0) r.Notes.Add(note);
        }

        static void IFace_ic7610(RadioDef r, IM m) { IFStd(r, m, null, "IC-7610 : face rangée comme le vrai poste (manuel d'utilisation de base, p. 1-1 et 1-2)."); }
        static void IFace_ic9700(RadioDef r, IM m) { IFStd(r, m, null, null); }
        static void IFace_ic705(RadioDef r, IM m) { IFStd(r, m, null, null); }
        static void IFace_ic7300(RadioDef r, IM m) { IFStd(r, m, null, null); }
        static void IFace_ic7300mk2(RadioDef r, IM m) { IFStd(r, m, null, null); }
        static void IFace_ic905(RadioDef r, IM m) { IFStd(r, m, null, null); }
        static void IFace_ic7100(RadioDef r, IM m) { IFStd(r, m, null, null); }
        static void IFace_ic7000(RadioDef r, IM m) { IFStd(r, m, null, null); }
        static void IFace_ic7410(RadioDef r, IM m) { IFStd(r, m, null, null); }
        static void IFace_ic7851(RadioDef r, IM m)
        {
            Ia4Add(r, m.Key);   // 3e vague : DATA 1A 06 (D1-D3), antennes 12 xx
            // IC-7850 / 7851 : pas de catalogue CI-V analysé ; le tableau des commandes du manuel d'utilisation (p. 18-3 / 18-4) sert de source (antennes 12 00-03, pas 10 00-08)
            IFRow(r, m, "ant", "ANTENNE", 340, "ANT1=0000,ANT2=0100,ANT3=0200,ANT4=0300", "12{v};", "", "", "Sélection de l'antenne 12 00 / 01 / 02 / 03 + donnée 00 (RX ANT coupé) (tableau des commandes du manuel IC-7850 / 7851 p. 18-3) ; le poste n'est pas relu.", 0);
            { Ctl c = new Bld(r).Cho("tstep", "PAS DU POSTE", 0, 0, 136, 56, "OFF=00,100 Hz=01,1 kHz=02,5 kHz=03,9 kHz=04,10 kHz=05,12.5 kHz=06,20 kHz=07,25 kHz=08", "10{v};", "10;", @"^10(?<v>\d{2});$"); c.Hint = "Pas d'accord du poste 10 : 00 OFF, 01 100 Hz, 02 1 kHz, 03 5 kHz, 04 9 kHz, 05 10 kHz, 06 12,5 kHz, 07 20 kHz, 08 25 kHz (tableau des commandes du manuel IC-7850 / 7851 p. 18-3)."; c.Period = 4000; }
            IFStd(r, m, IFD("mem", "scan:460:36/v2m,m2v,tstep,ant:560:36/icmenu,speech,vmem:560:36", "scope", "scp,scpt,scph,scpsel,scpdual/scpm:224:36,scps:165:36,scpv:160:36/scpa:340:36/scpc:460:36/scpsp:560:36"), "IC-7850 / 7851 : face rangée comme le vrai poste (manuel d'utilisation p. 1-x : CHANGE, SPLIT, DUALWATCH, NOTCH, FILTER, RIT / TX, DIGI-SEL...) ; commandes du tableau p. 18-3 / 18-4 du manuel, jamais essayées sur le poste", false);
        }
        static void IFace_ic7760(RadioDef r, IM m)
        {
            // IC-7760 (poste de l'utilisateur) : sa vraie face est celle de src\ic7760 (déjà complète : FIL1-3, DATA1-3, scope, RIT / XIT, mémoires vocales...) ; rien n'est modifié ici
        }
    }
}
