using System;
using System.Collections.Generic;
using System.Text;

namespace HamRadioLink
{
    // Groupe ia4 (3e vague, 2026-12-02) : DATA (1A 04 / 1A 06) et antenne (12) des anciens Icom, balayage / VBW du scope IC-7850 / 7851, réglages propres aux IC-746PRO / 7400 / 756PRO*.
    // Appelé depuis IFace3 (anciens Icom) et IFace_ic7851, AVANT le rangement par cadres. Chaque élément cite sa page de manuel ; un élément n'est posé que si le manuel du poste le documente.
    public static partial class Radios
    {
        static Ctl Ia4Row(RadioDef r, string id, string label, int w, int rows, string items, string set, string read, string parse, string hint, int period)
        {
            if (r.Find(id) != null) return null; Ctl c = new Bld(r).Row(id, label, 0, 0, w, rows > 1 ? 76 : 40, rows, items, set, read, parse); c.Hint = hint; return IcTag(c, "cell2", period);
        }
        static Ctl Ia4Tog(RadioDef r, string id, string label, string cmd, string hint)
        {
            if (r.Find(id) != null) return null; return IcCell(r, id, label, cmd + "{v};", cmd + ";", "^" + cmd + @"(?<v>0[01]);$", "01", "00", hint);
        }
        static Ctl Ia4Knob(RadioDef r, string id, string label, string cmd, string hint)
        {
            if (r.Find(id) != null) return null; return IcKnob(r, id, label, 0, 255, cmd + "{v:4};", cmd + ";", "^" + cmd + @"(?<v>\d{4});$", "pct", hint);
        }

        // DATA : 1A 04 (IC-7200) ou 1A 06 ; 1er paramètre = mode données (00 OFF, 01 à 03 = D1 à D3 sur 7600 / 7700 / 7800 / 785x), 2e = filtre (00 si OFF, 01 à 03 = FIL1 à FIL3)
        static void Ia4Data(RadioDef r, string kind)
        {
            Ctl old = r.Find("data"); int w = 108;
            if (old != null) { r.C.Remove(old); w = old.W > 0 ? old.W : 108; }
            Ctl c;
            if (kind == "d3")
            {
                c = new Bld(r).Cho("data", "DATA", 0, 0, w, 40, "OFF=0000|00,DATA1=0101|01,DATA2=0201|02,DATA3=0301|03", "1A06{v};", "1A06;", @"^1A06(?<v>0[0-3])");
                c.Hint = "Mode données 1A 06 : 1er octet 00 = OFF, 01 / 02 / 03 = DATA 1 / 2 / 3 ; 2e octet = filtre (00 quand OFF, sinon 01 = FIL1). Le filtre est remis sur FIL1 à chaque changement. Manuel CI-V du poste (« Data mode with filter width setting »).";
            }
            else if (kind == "d1")
            {
                c = new Bld(r).Cho("data", "DATA", 0, 0, w, 40, "OFF=0000|00,DATA=0101|01", "1A04{v};", "1A04;", @"^1A04(?<v>0[01])");
                c.Hint = "Mode données 1A 04 (manuel IC-7200 p. 90-91, « Data mode with filter width setting ») : 1er octet 00 OFF / 01 ON, 2e octet = filtre (00 quand OFF, 01 à 03 = FIL1 à FIL3). Le filtre est remis sur FIL1 à chaque changement.";
            }
            else
            {
                c = new Bld(r).Cho("data", "DATA", 0, 0, w, 40, "OFF=00,DATA=01", "1A06{v};", "1A06;", @"^1A06(?<v>0[01]);$");
                c.Hint = "Mode données 1A 06 : 00 = OFF, 01 = ON (tableau des commandes du manuel CI-V du poste).";
            }
            c.Period = 3000; IcTag(c, "cell2", 3000);
        }

        // ANTENNE : commande 12
        static void Ia4Ant(RadioDef r, string k)
        {
            if (r.Find("ant") != null) { Ctl o = r.Find("ant"); if (k != "ic7850" && k != "ic7851") return; r.C.Remove(o); }
            switch (k)
            {
                case "ic7600": case "ic756pro": case "ic756proii": case "ic756proiii":
                    Ia4Row(r, "ant", "ANTENNE", 340, 1, "ANT1=0000|00,ANT1 RX=0001,ANT2=0100|01,ANT2 RX=0101", "12{v};", "12;", @"^12(?<v>\d{2,4});$", "Sélection de l'antenne, commande 12 : 1er octet 00 = ANT1, 01 = ANT2, 2e octet 00 / 01 = [RX ANT] coupé / actif (manuel CI-V du poste : « Add 0 or 1 to turn [RX ANT] OFF or ON »).", 0);
                    break;
                case "ic7700": case "ic7800": case "ic7850": case "ic7851":
                    Ia4Row(r, "ant", "ANTENNE", 560, 1, "ANT1=0000|00,ANT2=0100|01,ANT3=0200|02,ANT4=0300|03,ANT1 RX=0001,ANT2 RX=0101,ANT3 RX=0201", "12{v};", "", "", "Sélection de l'antenne, commande 12 00 à 12 03 = ANT1 à ANT4 suivie de 00 / 01 = [RX ANT] coupé / actif (ANT4 : 00 seulement) (manuel CI-V du poste) ; le poste n'est pas relu.", 0);
                    break;
                case "ic746":
                    Ia4Row(r, "ant", "ANTENNE", 224, 1, "ANT1=01,ANT2=02", "12{v};", "", "", "Choix de l'antenne 12 01 (ANT1) / 12 02 (ANT2) (tableau des commandes, manuel IC-746 p. 75) ; le poste n'est pas relu.", 0);
                    break;
                case "ic756":
                    Ia4Row(r, "ant", "ANTENNE", 340, 1, "ANT1=0000|00,ANT1 RX=0001,ANT2=0100|01,ANT2 RX=0101", "12{v};", "", "", "Choix de l'antenne 12 : 00 ou 0000 = ANT1, 01 ou 0100 = ANT2, 0001 = ANT1 + RX ANT, 0101 = ANT2 + RX ANT (manuel IC-756 p. 20) ; le poste n'est pas relu.", 0);
                    break;
                case "ic7400": case "ic746pro":
                    Ia4Row(r, "ant", "ANTENNE", 224, 1, "ANT1=00,ANT2=01", "12{v};", "12;", @"^12(?<v>0[01]);$", "Sélection de l'antenne 12 : 00 = ANT1, 01 = ANT2 (tableau des commandes, manuel IC-7400 p. 95 / IC-746PRO p. 96).", 0);
                    break;
                case "ic9100":
                    Ia4Row(r, "ant", "ANTENNE", 224, 1, "ANT1=00,ANT2=01", "12{v};", "", "", "Sélection de l'antenne 12 00 (ANT1) / 12 01 (ANT2) (manuel IC-9100, tableau des commandes) ; le poste n'est pas relu.", 0);
                    break;
            }
        }

        // dualwatch 07 C0 / 07 C1 (écriture seule : pas de 07 C2 dans les tableaux de ces anciens postes)
        static void Ia4Dw(RadioDef r, string manual)
        {
            if (r.Find("dw") != null) return; Ctl c = new Bld(r).Tog("dw", "DUALWATCH", 0, 0, 108, 40, "07C{v};", "", "", "1", "0"); c.Hint = "Dualwatch 07 C0 (arrêt) / 07 C1 (marche) (" + manual + ", tableau des commandes) ; le poste n'est pas relu."; IcTag(c, "cell2", 0);
        }
        // retire TUNER / TUNE et referme le trou dans le cadre ALIMENTATION / ÉMISSION
        static void Ia4NoTuner(RadioDef r)
        {
            Ctl tn = r.Find("tuner"), tu = r.Find("tune"); if (tn == null && tu == null) return; int gone = (tn != null ? tn.H + 10 : 0), ty = tn != null ? tn.Y : 0; Ctl fp = r.Find("f_pwr");
            IcDel(r, "tuner", "tune");
            if (fp != null && tn != null) foreach (Ctl c in r.C) if (c.K != Kind.Frame && c.X >= fp.X && c.X + c.W <= fp.X + fp.W && c.Y > ty && c.Y < fp.Y + fp.H) c.Y -= gone;
            r.Notes.Add("TUNER / TUNE retirés : la commande 1C 01 n'est pas dans le tableau du manuel du poste");
        }

        static void Ia4Add(RadioDef r, string k)
        {
            switch (k)
            {
                case "ic7200":
                    Ia4Data(r, "d1");
                    Ia4Row(r, "ftype", "FILTRE DSP", 224, 1, "SHARP=00,SOFT=01", "1A05{v};", "1A05;", @"^1A05(?<v>0[01]);$", "Forme du filtre DSP 1A 05 : 00 = SHARP, 01 = SOFT (manuel IC-7200 p. 90).", 4000);
                    Ia4Row(r, "nwid", "NOTCH LARG.", 300, 1, "WIDE=00,MID=01,NAR=02", "1A06{v};", "1A06;", @"^1A06(?<v>0[0-2]);$", "Largeur du notch manuel 1A 06 : 00 = large, 01 = moyen, 02 = étroit (manuel IC-7200 p. 90).", 4000);
                    break;
                case "ic7600": case "ic7700": case "ic7800":
                    Ia4Data(r, "d3"); Ia4Ant(r, k); break;
                case "ic7850": case "ic7851":
                    Ia4Data(r, "d3"); Ia4Ant(r, k);
                    Ia4Tog(r, "scpsel", "SCOPE SUB", "2712", "Scope du récepteur SUB 27 12 : 00 = MAIN, 01 = SUB (manuel IC-7850 / 7851 p. 18-3).");
                    Ia4Tog(r, "scpdual", "SCOPE x2", "2713", "Scope double 27 13 : 00 = simple, 01 = double (manuel IC-7850 / 7851 p. 18-3).");
                    Ia4Row(r, "scpa", "ATT SCOPE", 340, 1, "ATT OFF=00,ATT 10 dB=10,ATT 20 dB=20,ATT 30 dB=30", "271800{v};", "271800;", @"^271800(?<v>\d{2});$", "Atténuateur du scope 27 18 (00 = MAIN, puis 00 OFF / 10 / 20 / 30 dB ; manuel IC-7850 / 7851 p. 18-16).", 4000);
                    Ia4Row(r, "scpc", "CENTRE SCOPE", 460, 1, "CENTRE FILTRE=00,CENTRE PORTEUSE=01,CENTRE ABS.=02", "271C{v};", "271C;", @"^271C(?<v>0[0-2]);$", "Centre du scope en mode CENTER 27 1C : 00 = centre du filtre, 01 = porteuse, 02 = porteuse (fréquence absolue) (manuel IC-7850 / 7851 p. 18-3).", 4000);
                    break;
                case "ic9100":
                    Ia4Ant(r, k); break;
                case "ic718":
                    // IC-718 (manuel p. 5-3 / 5-4) : PTT = 1C 01 (00 RX, 01 TX) ; réglages 1A 01 xx : VOX gain 01, anti-VOX 03, dimmer 07, niveau du NB 08
                    if (r.Find("ptt") == null)
                    {
                        Ctl fp = r.Find("f_pwr"); int y = fp != null ? fp.Y + 28 : 306; foreach (Ctl q in r.C) if (fp != null && q.K != Kind.Frame && q.X >= fp.X && q.X + q.W <= fp.X + fp.W && q.Y >= fp.Y && q.Y < fp.Y + fp.H) y = Math.Max(y, q.Y + q.H + 10);
                        Ctl p = new Bld(r).Tog("ptt", "ÉMISSION (PTT)", fp != null ? fp.X + 14 : 24, y, 182, 54, "1C01{v};", "1C01;", @"^1C01(?<v>0[01]);$", "01", "00"); p.Accent = "red"; p.Period = 250; p.Hint = "Émission 1C 01 : 00 = réception, 01 = émission (manuel IC-718 p. 5-4).";
                        if (r.Find("l_tx") == null) { Ctl l = new Bld(r).Led("l_tx", "TX", 862, 430, 110, 26, "ptt", "01", "red"); l.Hint = "Voyant d'émission (1C 01)."; }
                    }
                    Ia4Knob(r, "voxl", "VOX gain", "1A0101", "Gain VOX 1A 01 01 : 0000 = 1 à 0251 = 99, 0255 = H (manuel IC-718 p. 5-4).");
                    Ia4Knob(r, "ovox", "ANTI-VOX", "1A0103", "Niveau anti-VOX 1A 01 03 : 0000 = 1 à 0251 = 99, 0255 = H (manuel IC-718 p. 5-4).");
                    Ia4Knob(r, "nbl", "NB niv.", "1A0108", "Niveau du NB 1A 01 08 : 0000 = 1 à 0251 = 99, 0255 = H (manuel IC-718 p. 5-4).");
                    Ia4Row(r, "dim", "LUMINOSITÉ", 224, 1, "OFF=00,LO=01,HI=02", "1A0107{v};", "1A0107;", @"^1A0107(?<v>0[0-2]);$", "Luminosité (dimmer) 1A 01 07 : 00 = OFF, 01 = Lo, 02 = Hi (manuel IC-718 p. 5-4).", 4000);
                    break;
                case "ic703":
                    { Ctl c = new Bld(r).Cho("data", "DATA", 0, 0, 108, 40, "OFF=00,DATA=01", "1A04{v};", "1A04;", @"^1A04(?<v>0[01]);$"); c.Hint = "Mode données 1A 04 : 00 = OFF, 01 = ON (tableau des commandes du manuel IC-703 p. 73)."; IcTag(c, "cell2", 3000); }
                    break;
                case "ic746":
                    Ia4Ant(r, k); break;
                case "ic756":
                    Ia4Ant(r, k);
                    Ia4Dw(r, "manuel IC-756 p. 20");
                    {   // manuel IC-756 p. 20 : modes 06 = LSB, USB, AM, CW, RTTY, FM (pas de CW-R ni RTTY-R) ; 10 = TS : 00 OFF, 01 1 kHz, 02 5 kHz, 03 9 kHz, 04 10 kHz
                        Ctl md = r.Find("md0"); if (md != null) { System.Collections.Generic.List<string> keep = new System.Collections.Generic.List<string>(); foreach (string it in md.Items.Split(',')) { string u = it.ToUpperInvariant(); if (u.StartsWith("CW-R") || u.StartsWith("RTTY-R")) continue; keep.Add(it); } md.DItems = md.Items = string.Join(",", keep.ToArray()); }
                        Ctl ts = r.Find("tstep2"); if (ts != null) { ts.DItems = ts.Items = "OFF=00,1 kHz=01,5 kHz=02,9 kHz=03,10 kHz=04"; ts.Hint = "TS 10 : 00 = OFF, 01 = 1 kHz, 02 = 5 kHz, 03 = 9 kHz, 04 = 10 kHz (manuel IC-756 p. 20)."; }
                    }
                    break;
                case "ic7400": case "ic746pro":
                    Ia4Data(r, "d0"); Ia4Ant(r, k);
                    Ia4Row(r, "txbw", "TX SSB", 300, 1, "WIDE=00,MID=01,NAR=02", "1A07{v};", "1A07;", @"^1A07(?<v>0[0-2]);$", "Bande passante d'émission SSB 1A 07 : 00 = large, 01 = moyen, 02 = étroit (manuel CI-V, p. 97).", 4000);
                    Ia4Row(r, "ftype", "FILTRE DSP", 224, 1, "SHARP=00,SOFT=01", "1A08{v};", "1A08;", @"^1A08(?<v>0[01]);$", "Forme du filtre DSP 1A 08 : 00 = SHARP, 01 = SOFT (manuel CI-V, p. 97).", 4000);
                    Ia4Tog(r, "rttyf", "FILTRE RTTY", "1649", "Filtre RTTY 16 49 (tableau des commandes du manuel CI-V).");
                    Ia4Tog(r, "vsc", "VSC", "164C", "VSC (voice squelch control) 16 4C (tableau des commandes du manuel CI-V).");
                    Ia4Knob(r, "nbl", "NB niv.", "1A0572", "Niveau du NB 1A 05 72 : 0000 à 0255 (manuel CI-V, p. 97).");
                    Ia4Knob(r, "voxl", "VOX gain", "1A0573", "Gain VOX 1A 05 73 : 0000 à 0255 (manuel CI-V, p. 97).");
                    Ia4Knob(r, "ovox", "ANTI-VOX", "1A0574", "Gain anti-VOX 1A 05 74 : 0000 à 0255 (manuel CI-V, p. 97).");
                    Ia4Knob(r, "monl", "MONI niv.", "1A0577", "Niveau du moniteur 1A 05 77 : 0000 à 0255 (manuel CI-V, p. 97).");
                    break;
                case "ic756pro":
                    // IC-756PRO (manuel p. 79) : tableau plus court que celui du PRO II : ni 1A 03 / 04 / 05 / 06 / 07, ni 1C 01
                    Ia4NoTuner(r); Ia4Ant(r, k); Ia4Dw(r, "manuel IC-756PRO p. 79");
                    Ia4Tog(r, "rttyf", "FILTRE RTTY", "1649", "Filtre RTTY (notch) 16 49 (manuel IC-756PRO p. 79).");
                    Ia4Knob(r, "bal", "BAL", "1410", "Balance 14 10 : 0000 = butée anti-horaire, 0128 = centre, 0255 = butée horaire (manuel IC-756PRO p. 79).");
                    Ia4Tog(r, "tone", "TONE", "1642", "Tonalité subaudible 16 42 : 00 / 01 (manuel IC-756PRO p. 79).");
                    Ia4Tog(r, "tsql", "TSQL", "1643", "Squelch à tonalité 16 43 : 00 / 01 (manuel IC-756PRO p. 79).");
                    break;
                case "ic756proii": case "ic756proiii":
                    if (k != "ic756proiii") Ia4NoTuner(r);
                    Ia4Dw(r, "manuel IC-756PRO II p. 80");   // 1C 01 (tuner) absent du tableau du manuel IC-756PRO II p. 81 (présent dans celui du PRO III)
                    Ia4Data(r, "d0"); Ia4Ant(r, k);
                    Ia4Row(r, "txbw", "TX SSB", 300, 1, "WIDE=00,MID=01,NAR=02", "1A07{v};", "1A07;", @"^1A07(?<v>0[0-2]);$", "Bande passante d'émission SSB 1A 07 : 00 = large, 01 = moyen, 02 = étroit (manuel IC-756PRO II p. 81).", 4000);
                    Ia4Row(r, "ftype", "FILTRE DSP", 580, 1, "SSB S/CW S=00,SSB S/CW D=01,SSB D/CW S=02,SSB D/CW D=03", "1A0564{v};", "1A0564;", @"^1A0564(?<v>0[0-3]);$", "Type de filtre DSP 1A 05 64 : 00 = SSB net / CW net, 01 = SSB net / CW doux, 02 = SSB doux / CW net, 03 = SSB doux / CW doux (S = sharp, D = doux ; manuel IC-756PRO II p. 81).", 4000);
                    Ia4Tog(r, "rttyf", "FILTRE RTTY", "1649", "Filtre RTTY 16 49 (manuel IC-756PRO II p. 80).");
                    Ia4Knob(r, "nbl", "NB niv.", "1A0569", "Niveau du NB 1A 05 69 : 0000 à 0255 (manuel IC-756PRO II p. 81).");
                    Ia4Knob(r, "voxl", "VOX gain", "1A0558", "Gain VOX 1A 05 58 : 0000 à 0255 (manuel IC-756PRO II p. 81).");
                    Ia4Knob(r, "ovox", "ANTI-VOX", "1A0559", "Gain anti-VOX 1A 05 59 : 0000 à 0255 (manuel IC-756PRO II p. 81).");
                    Ia4Knob(r, "monl", "MONI niv.", "1A0503", "Gain du moniteur 1A 05 03 : 0000 à 0255 (manuel IC-756PRO II p. 80).");
                    Ia4Knob(r, "bal", "BAL", "1410", "Balance 14 10 : 0000 = butée anti-horaire, 0128 = centre, 0255 = butée horaire (tableau des commandes du manuel IC-756PRO II / III).");
                    Ia4Tog(r, "tone", "TONE", "1642", "Tonalité subaudible 16 42 : 00 / 01 (tableau des commandes du manuel).");
                    Ia4Tog(r, "tsql", "TSQL", "1643", "Squelch à tonalité 16 43 : 00 / 01 (tableau des commandes du manuel).");
                    break;
            }
        }
    }
}
