using System;
using System.Collections.Generic;
using System.Text;

namespace HamRadioLink
{
    // Corrections et ajouts des faces Icom / Xiegu d'après les manuels CI-V (rapports _hors-github\recherche-icom.md et recherche-xiegu-anciens-tci.md).
    // Chaque commande vient d'un manuel (catalogues analyse\civ pour IC-7000/7100/7300/7300MK2/7410/7610/7760/9700, manuels IC-705/905/7600/7700/7800/746PRO/7200/718,
    // manuels Xiegu X6100 v1.1.8 et X6200 V1.0.6) ; rien n'a été essayé sur un vrai poste. Pour les postes à catalogue (own), un ajout absent du catalogue du modèle est retiré
    // sans bruit (CivConforms) : la liste de IcFeat n'a donc pas besoin d'être exacte pour ces postes. Les éléments ajoutés portent Group = "ic:<région>" jusqu'à IcPack.
    // Rangement (IcPack) : potentiomètres 90 x 110 dans un cadre RÉGLAGES (1200, 564), bascules et choix en cases de 108 x 40 (pas 116 / 48) dans la partie libre du cadre VFO / RIT / XIT,
    // vumètres COMP / Vd / Id sous Po / ALC, voyant OVF à droite de TX, mémoires voix sous les potentiomètres de RÉGLAGES.
    public static partial class Radios
    {
        static void IcDel(RadioDef r, params string[] ids) { foreach (string id in ids) { Ctl c = r.Find(id); if (c != null) r.C.Remove(c); } }
        static Ctl IcTag(Ctl c, string reg, int period) { c.Group = "ic:" + reg; if (period > 0) c.Period = period; return c; }
        static Ctl IcKnob(RadioDef r, string id, string label, int min, int max, string set, string read, string parse, string fmt, string hint)
        {
            Ctl c = new Bld(r).Knob(id, label, 0, 0, 90, 110, min, max, set, read, parse, fmt); c.Hint = hint; return IcTag(c, "knob", 4000);
        }
        static Ctl IcTog(RadioDef r, string id, string label, string set, string read, string parse, string on, string off, string hint)
        {
            Ctl c = new Bld(r).Tog(id, label, 0, 0, 108, 40, set, read, parse, on, off); c.Hint = hint; return IcTag(c, "cell", 4000);
        }
        static Ctl IcRow(RadioDef r, string id, string label, string items, string set, string read, string parse, string hint)
        {
            Ctl c = new Bld(r).Row(id, label, 0, 0, 224, 40, 1, items, set, read, parse); c.Hint = hint; return IcTag(c, "cell", 4000);
        }
        static Ctl IcMeter(RadioDef r, string id, string label, int max, string read, string parse, string hint)
        {
            Ctl c = new Bld(r).Meter(id, label, 0, 0, 158, 34, max, read, parse, "pct", true); c.Hint = hint; return IcTag(c, "meter", 0);
        }

        static Ctl IcCell(RadioDef r, string id, string label, string set, string read, string parse, string on, string off, string hint)
        {
            Ctl c = new Bld(r).Tog(id, label, 0, 0, 108, 40, set, read, parse, on, off); c.Hint = hint; return IcTag(c, "cell2", 4000);
        }
        static Ctl IcAct(RadioDef r, string id, string label, string send, string hint)
        {
            Ctl c = new Bld(r).Act(id, label, 0, 0, 108, 40, send); c.Hint = hint; return IcTag(c, "cell2", 0);
        }
        static string IcSpanItems()
        {
            // 27 15 00 + 5 octets BCD : [10 Hz|1 Hz] [1 kHz|100 Hz] [100 kHz|10 kHz] [10 MHz|1 MHz] [1 GHz|100 MHz] (manuel IC-7610 p. 13), ordre du fil = ordre du texte
            string[] lab = { "2.5k", "5k", "10k", "25k", "50k", "100k", "250k", "500k" };             // octets : 00 (MAIN) 00 [kHz|100Hz] [100k|10k] 00 00
            string[] kk = { "25", "50", "00", "50", "00", "00", "00", "00" }, hh = { "00", "00", "01", "02", "05", "10", "25", "50" };
            StringBuilder sb = new StringBuilder(); for (int i = 0; i < 8; i++) { if (i > 0) sb.Append(','); sb.Append("±" + lab[i] + "=00" + "00" + kk[i] + hh[i] + "0000"); } return sb.ToString();
        }
        // cadre SCOPE : commandes 27 xx (manuel CI-V du poste) ; l'octet 00 (= MAIN) précède chaque valeur
        static void IcScope(RadioDef r, string k)
        {
            bool scroll = k == "ic9700" || k == "ic7760" || k == "ic705" || k == "ic905" || k == "ic7300mk2";
            Ctl c = new Bld(r).Tog("scp", "SCOPE", 0, 0, 108, 40, "2710{v};", "2710;", @"^2710(?<v>0[01]);$", "01", "00"); c.Hint = "Scope marche / arrêt 27 10."; IcTag(c, "scope", 4000);
            c = new Bld(r).Tog("scpt", "SCOPE TX", 0, 0, 108, 40, "271B{v};", "271B;", @"^271B(?<v>0[01]);$", "01", "00"); c.Hint = "Scope pendant l'émission (mode CENTER) 27 1B."; IcTag(c, "scope", 4000);
            c = new Bld(r).Tog("scph", "HOLD", 0, 0, 108, 40, "271700{v};", "271700;", @"^271700(?<v>0[01]);$", "01", "00"); c.Hint = "Maintien du scope 27 17 (00 = MAIN, puis 00 / 01)."; IcTag(c, "scope", 4000);
            c = new Bld(r).Row("scpm", "MODE SCOPE", 0, 0, scroll ? 460 : 224, 40, 1, scroll ? "CENTER=00,FIXED=01,SCROLL-C=02,SCROLL-F=03" : "CENTER=00,FIXED=01", "271400{v};", "271400;", @"^271400(?<v>0[0-3]);$"); c.Hint = "Mode du scope 27 14 : 00 CENTER, 01 FIXED" + (scroll ? ", 02 SCROLL-C, 03 SCROLL-F." : "."); IcTag(c, "scope", 4000);
            c = new Bld(r).Row("scps", "BALAYAGE", 0, 0, 224, 40, 1, "RAPIDE=00,MOYEN=01,LENT=02", "271A00{v};", "271A00;", @"^271A00(?<v>0[0-2]);$"); c.Hint = "Vitesse de balayage 27 1A : 00 FAST, 01 MID, 02 SLOW."; IcTag(c, "scope", 4000);
            c = new Bld(r).Row("scpv", "VBW", 0, 0, 224, 40, 1, "ÉTROIT=00,LARGE=01", "271D00{v};", "271D00;", @"^271D00(?<v>0[01]);$"); c.Hint = "Largeur de bande vidéo du scope 27 1D : 00 étroit, 01 large."; IcTag(c, "scope", 4000);
            if (k == "ic7610" || k == "ic7760") { c = new Bld(r).Row("scpr", "RBW", 0, 0, 340, 40, 1, "LARGE=00,MOYEN=01,ÉTROIT=02", "271F00{v};", "271F00;", @"^271F00(?<v>0[0-2]);$"); c.Hint = "Résolution du scope 27 1F : 00 large, 01 moyen, 02 étroit (manuel IC-7610)."; IcTag(c, "scope", 4000); }
            if (k != "ic905") { c = new Bld(r).Row("scpsp", "SPAN", 0, 0, 580, 40, 1, IcSpanItems(), "2715{v};", "271500;", @"^2715(?<v>[0-9A-F]{12});$"); c.Hint = "Étendue du scope (mode CENTER) 27 15 : 00 (MAIN) + 5 octets BCD, de ±2,5 kHz à ±500 kHz (manuels IC-7610 p. 13 et IC-9700 / 705 / 7300MK2 / 7760)."; IcTag(c, "scope", 4000); }
        }
        // fonctions ajoutées par modèle (jetons de IcAdd). Pour les postes à catalogue, le catalogue tranche ; pour les autres, la liste est celle des manuels lus.
        static string IcFeat(string k)
        {
            switch (k)
            {
                case "ic7300": return "pbt notchf bkd ovox dim tpf ftype nwid txbw fwid agct cm vd id xfc ritv scope ippl7 vm speech";
                case "ic7300mk2": return "pbt notchf bkd ovox dim tpf ftype nwid txbw apf cm vd id ovf xfc ritv vmem scope ippl vm speech";
                case "ic7610": case "ic7760": return "pbt notchf bkd ovox dim tpf ftype nwid txbw apf drive cm vd id ovf xfc ritv vmem dw scope dsel ippl afm antrx trk vm";
                case "ic9700": return "pbt notchf bkd ovox dim tpf ftype nwid txbw cm vd id ovf xfc ritv vmem scope fm dup dws sat ippl vm tstep";
                case "ic705": return "pbt notchf bkd ovox dim tpf ftype nwid txbw cm vd id ovf xfc ritv scope fm dup vm speech tstep";
                case "ic905": return "pbt bkd ovox dim cm ovf xfc ritv scope fm dup vm";   // manuel CI-V IC-905 seulement survolé : fonctions « tous modèles » les plus sûres
                case "ic7000": return "pbt notchf ovox dim tpf fwid agct fm vm ritv";   // BK-IN délai exclu : 14 0F = 20~130 (à tester)
                case "ic7100": return "pbt notchf bkd ovox dim tpf ftype nwid txbw fwid agct cm vd id fm dup vm tstep ritv";
                case "ic7410": return "pbt notchf bkd ovox dim tpf ftype nwid txbw fwid agct cm vd id vm ritv";
                case "ic7850": case "ic7851": return "pbt notchf bkd ovox dim drive apf dsel scope";   // manuel IC-7850 / 7851 (tableau des commandes p. 18-3 / 18-4) : 14 05 / 07 / 08 / 0D / 0F / 13 / 14 / 17 / 19, 16 32, 16 4E
                case "ic7600": return "pbt notchf bkd ovox apf tpf ftype nwid txbw roof drive dim cm vd id xfc ritv fwid agct nbl nrl bal dw mw scan speech tstep2 vm";
                case "ic746pro": return "pbt notchf bkd apf tpf fwid agct nrl mw scan speech tstep2 fm dup vm";      // 14 0F = 20~130 (délai en dixièmes) : exclu
                case "ic7200": return "pbt notchf bkd ovox tpf nbl nrl fwid2 mw scan speech tstep2 vm";
                case "ic718": return "bkd mw scan tstep2 vm";
                case "ic7700": return "pbt notchf bkd ovox apf tpf ftype nwid txbw roof drive dim cm vd id xfc ritv fwid agct nbl nrl bal mw scan speech tstep2 vm";
                case "ic7800": return "pbt notchf bkd ovox apf tpf ftype nwid txbw roof drive dim cm vd id xfc ritv fwid agct nbl nrl bal dw mw scan speech tstep2 vm";
                case "ic9100": return "pbt notchf bkd ovox apf tpf ftype nwid txbw roof drive dim cm vd id ritv fwid agct nbl nrl mw scan speech tstep2 fm dup vm";
                case "ic7400": return "pbt notchf bkd ovox apf tpf fwid agct nbl nrl mw scan speech tstep2 fm dup vm";
                case "ic756pro": return "pbt notchf bkd apf mw scan speech tstep2 vm";   // IC-756PRO : tableau du manuel p. 79 (14 xx, 16 xx, 07 C0 / C1, pas de 1A 03 / 04 / 05)
                case "ic756proii": case "ic756proiii": return "pbt notchf bkd ovox apf tpf fwid agct nbl nrl mw scan speech tstep2 dup vm";
                case "ic746": return "notchf apf nrl mw scan speech tstep2 fm dup pbt vm";
                case "ic756": return "mw scan tstep2 vm";
                case "ic706": case "ic706mkii": case "ic706mkiig": return "mw scan tstep2 fm dup vm";
                case "ic703": return "mw scan tstep2 fm vm speech pbt bkd";   // manuel IC-703 p. 72-73 : pas de 0C / 0D / 0F 10-12 (duplex)
                case "g90": return "rit ritv";
                case "x6100": case "x6200": return "rit ritv vdd notchf bkd dim";   // dim = 14 19 luminosité (manuels X6100 p.118 / X6200 p.6 : 0000 = niveau 1, 0255 = niveau 10)
            }
            return "";
        }

        static void IcExtras(RadioDef r, IM m)
        {
            string k = m.Key;
            if (m.Brand == "Xiegu")
            {
                // manuels X6100 v1.1.8 p.117-123, X6200 V1.0.6 p.5-10, G90 (Digirig) p.12-13 : A=B (07 A0) n'existe pas ; MIC / niveaux fixes à 255 sur G90 ; modes sans RTTY
                IcDel(r, "a2b");
                if (k == "g90") IcDel(r, "vox", "mon", "compl", "voxl", "monl", "alc", "mic", "bk");
                else if (k == "x6100") IcDel(r, "mnotch", "mon", "bk");
                else if (k == "x6200") IcDel(r, "mnotch", "mon", "bk", "vox", "voxl", "compl", "alc");
                Ctl n = r.Find("notch"); if (n != null) { n.Label = "DNF"; n.Hint = "DNF = notch automatique (16 41)."; }
                Ctl p = r.Find("pwr"); if (p != null && k == "x6200") p.Hint = "X6200 : 0000 = 0,5 W ; 0072 = 3 W ; 0145 = 5 W ; 0255 = 8 W (alimentation externe) : échelle non linéaire.";
                r.Notes.Add("Xiegu : ATT = 11 00 / 11 01 (le G90 répond 0C quand l'ATT est actif), modes sans RTTY (le drapeau DATA passe par 26 vv mm dd ff : non codé, il demande le mode courant), A=B retiré (07 A0 absent)" + (k == "g90" ? ", MIC / NB niveau / COMP niveau retirés du G90 (le poste renvoie 255 fixe)" : ""));
            }
            if (k == "ic905") r.Notes.Add("IC-905 : aucune commande de tuner dans le manuel CI-V (1C n'a que 00 et 02) : TUNER / TUNE retirés");
            if (k == "ic7600") r.Notes.Add("IC-7600 : fréquences MAIN / SUB lues par 25 00 / 25 01 (manuel IC-7600 ENG_4 p. 166 et 168) ; RIT / XIT par 21 (p. 165) ; DATA 1A 06 (D1 à D3 + filtre, p. 167)");
            if (k == "ic746pro") r.Notes.Add("IC-746PRO : ATT 11 = 0 / 1, AGC 1 SLOW 2 MID 3 FAST (inverse des postes récents), pas de 18 / 21 / 16 50 / 14 12 / 14 15 / 14 17 dans le tableau (manuel p. 95-98)");
            if (k == "ic7200") r.Notes.Add("IC-7200 : AGC 0 OFF 1 FAST 2 SLOW, 16 02 = 0 / 1, pas de 21 (RIT), de 16 45 (MONI) ni de 14 15 ; largeur de filtre = 1A 02 (non codée)");
            if (k == "ic718") r.Notes.Add("IC-718 : ATT 11 = 00 / 01 (20 dB), pas de 21 (RIT), de 14 07 / 08 (PBT), de 16 12 (AGC) ni de 18 ; TONALITÉ 14 09 = 0000-0255 pour 300-900 Hz (manuel p. 5-4)");
            foreach (string f in IcFeat(k).Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) IcAdd(r, f, k);
            if (k == "x6200") XgFace6200(r);
        }

        static void IcAdd(RadioDef r, string f, string k)
        {
            bool xg = k == "x6100" || k == "x6200";
            switch (f)
            {
                // ---- ajouts de la passe « faces » (2026-12-02) : chaque commande vient du manuel CI-V du poste (catalogue), les modèles à catalogue complet filtrent d'eux-mêmes (CivConforms)
                case "vm":
                    IcAct(r, "vfom", "VFO", "07;", "Retour en mode VFO (commande 07, manuel CI-V ; touche V/M de la face avant).");
                    IcAct(r, "memm", "MÉMOIRE", "08;", "Mode mémoire (commande 08, manuel CI-V ; touche V/M de la face avant).");
                    break;
                case "fil":
                    { Ctl c = new Bld(r).Row("fil", "FILTRE FI", 0, 0, 224, 40, 1, "FIL1=01,FIL2=02,FIL3=03", "06@{v};", "04;", "^0[14][0-9A-F]{2}(?<v>0[1-3]);$"); c.Hint = "Touche FILTER : FIL1 / FIL2 / FIL3 du mode courant (lecture 04, écriture 06 mm ff avec le mode relu ; manuel CI-V)."; IcTag(c, "cell", 2500); }
                    break;
                case "speech": IcAct(r, "speech", "ANNONCE", "1300;", "Annonce vocale de la fréquence, du mode et du S-mètre (commande 13 00, touche SPEECH/LOCK)."); break;
                case "ippl7": IcCell(r, "ippl", "IP+", "1A07{v};", "1A07;", @"^1A07(?<v>0[01]);$", "01", "00", "Fonction IP+ 1A 07 (manuel CI-V IC-7300)."); break;
                case "ippl": IcCell(r, "ippl", "IP+", "1665{v};", "1665;", @"^1665(?<v>0[01]);$", "01", "00", "Fonction IP+ 16 65."); break;
                case "afm": IcCell(r, "afm", "AF MUTE", "1A09{v};", "1A09;", @"^1A09(?<v>0[01]);$", "01", "00", "Coupure du son AF 1A 09."); break;
                case "antrx": IcCell(r, "antrx", "ANT-RX", "1653{v};", "1653;", @"^1653(?<v>0[01]);$", "01", "00", "Entrée / sortie ANT-RX 16 53."); break;
                case "trk": IcCell(r, "trk", "TRACKING", "165E{v};", "165E;", @"^165E(?<v>0[01]);$", "01", "00", "Suivi MAIN / SUB (TRACKING) 16 5E."); break;
                case "dsel":
                    IcCell(r, "dsel", "DIGI-SEL", "164E{v};", "164E;", @"^164E(?<v>0[01]);$", "01", "00", "DIGI-SEL 16 4E.");
                    IcKnob(r, "dsell", "DIGI-SEL niv.", 0, 255, "1413{v:4};", "1413;", @"^1413(?<v>\d{4});$", "raw", "Décalage DIGI-SEL 14 13 : 0000 à 0255.");
                    break;
                case "fm":
                    IcCell(r, "rptr", "TONE", "1642{v};", "1642;", @"^1642(?<v>0[01]);$", "01", "00", "Tonalité du répéteur 16 42.");
                    IcCell(r, "tsql", "TSQL", "1643{v};", "1643;", @"^1643(?<v>0[01]);$", "01", "00", "Squelch à tonalité 16 43.");
                    IcCell(r, "dtcs", "DTCS", "164B{v};", "164B;", @"^164B(?<v>0[01]);$", "01", "00", "DTCS 16 4B.");
                    break;
                case "dup":
                    { Ctl c = new Bld(r).Row("dup", "DUPLEX", 0, 0, 224, 40, 1, "SIMPLEX=10,DUP-=11,DUP+=12", "0F{v};", "", ""); c.Hint = "Décalage de répéteur 0F 10 / 11 / 12 (manuel CI-V)."; IcTag(c, "cell2", 0); }
                    break;
                case "dws": IcCell(r, "dws", "DUALWATCH", "1659{v};", "1659;", @"^1659(?<v>0[01]);$", "01", "00", "Bande secondaire / dualwatch 16 59 (IC-9700)."); break;
                case "sat": IcCell(r, "sat", "SATELLITE", "165A{v};", "165A;", @"^165A(?<v>0[01]);$", "01", "00", "Mode satellite 16 5A (IC-9700)."); break;
                case "tstep":
                    { Ctl c = new Bld(r).Row("tstep", "PAS DU POSTE", 0, 0, 580, 40, 1, "OFF=00,100 Hz=01,500 Hz=02,1 kHz=03,5 kHz=04,6.25 kHz=05,8.33 kHz=06,9 kHz=07,10 kHz=08,12.5 kHz=09,20 kHz=10,25 kHz=11,50 kHz=12,100 kHz=13", "10{v};", "10;", @"^10(?<v>\d{2});$"); c.Hint = "Pas d'accord du poste 10 (manuel CI-V IC-705 : 00 = OFF, 01 = 100 Hz ... 13 = 100 kHz)."; IcTag(c, "cell2", 4000); }
                    break;
                case "scope":
                    IcScope(r, k);
                    break;
                case "pbt":
                    IcKnob(r, "pbt1", "PBT INT.", 0, 255, "1407{v:4};", "1407;", @"^1407(?<v>\d{4});$", "raw", "PBT interne (IF SHIFT) 14 07 : 0000 = sens anti-horaire, 0128 = centre, 0255 = sens horaire.");
                    IcKnob(r, "pbt2", "PBT EXT.", 0, 255, "1408{v:4};", "1408;", @"^1408(?<v>\d{4});$", "raw", "PBT externe 14 08 : 0000 à 0255, centre 0128.");
                    break;
                case "notchf":
                    IcKnob(r, "notchf", xg ? "DNF FRÉQ." : "NOTCH FRÉQ.", 0, 255, "140D{v:4};", "140D;", @"^140D(?<v>\d{4});$", "raw", xg ? "Fréquence du DNF 14 0D : 0000 = 100 Hz, 0255 = 3000 Hz." : "Position du notch manuel 14 0D : 0000 à 0255.");
                    break;
                case "bkd":
                    IcKnob(r, "bkd", xg ? "QSK DÉLAI" : "BK DÉLAI", 0, 255, "140F{v:4};", "140F;", @"^140F(?<v>\d{4});$", "raw", xg ? "Délai QSK 14 0F : 0000 = 0 ms, 0255 = 1000 ms." : "Délai du break-in 14 0F : 0000 = 2,0 d, 0255 = 13,0 d.");
                    break;
                case "ovox": IcKnob(r, "ovox", "ANTI-VOX", 0, 255, "1417{v:4};", "1417;", @"^1417(?<v>\d{4});$", "raw", "Anti-VOX 14 17 : 0000 à 0255."); break;
                case "dim": IcKnob(r, "dim", "LCD", 0, 255, "1419{v:4};", "1419;", @"^1419(?<v>\d{4});$", "raw", xg ? "Luminosité de l'écran 14 19 : 0000 = niveau 1, 0255 = niveau 10 (manuel X6200 p.6, X6100 p.118)." : "Luminosité de l'écran du poste (BRIGHT) 14 19 : 0000 à 0255."); break;
                case "drive": IcKnob(r, "drive", "DRIVE", 0, 255, "1414{v:4};", "1414;", @"^1414(?<v>\d{4});$", "raw", "Gain DRIVE 14 14 : 0000 à 0255."); break;
                case "apf":
                    IcRow(r, "apf", "APF", "OFF=00,WIDE=01,MID=02,NAR=03", "1632{v};", "1632;", @"^1632(?<v>0[0-3]);$", "Audio peak filter 16 32 : 00 OFF, 01 WIDE, 02 MID, 03 NAR.");
                    IcKnob(r, "apfl", "APF POS.", 0, 255, "1405{v:4};", "1405;", @"^1405(?<v>\d{4});$", "raw", "Position de l'APF 14 05 : 0000 = note - 550 Hz, 0128 = note, 0255 = note + 550 Hz.");
                    break;
                case "fwid":
                    IcKnob(r, "fwid", "LARGEUR", 0, 49, "1A03{v:2};", "1A03;", @"^1A03(?<v>\d{2,4});$", "raw", "Largeur du filtre sélectionné 1A 03 : 00 à 49 (SSB / CW : 00-09 = 50-500 Hz par 50 Hz, 10-40 = 600-3600 Hz par 100 Hz ; AM : 200 Hz à 10 kHz par 200 Hz). Une donnée d'un octet, comme dans le catalogue du poste.");
                    break;
                case "agct": IcKnob(r, "agct", "AGC CSTE", 0, 13, "1A04{v:2};", "1A04;", @"^1A04(?<v>\d{2,4});$", "raw", "Constante de temps AGC du mode courant 1A 04 : 00 = OFF, 01 à 13 = 0,1 s à 6,0 s (SSB / CW / RTTY), 0,3 s à 8,0 s (AM)."); break;
                case "tpf": IcTog(r, "tpf", "TPF", "164F{v};", "164F;", @"^164F(?<v>0[01]);$", "01", "00", "Twin Peak Filter 16 4F (RTTY)."); break;
                case "ftype": IcRow(r, "ftype", "FILTRE DSP", "SHARP=00,SOFT=01", "1656{v};", "1656;", @"^1656(?<v>0[01]);$", "Forme du filtre FI 16 56 : 00 SHARP, 01 SOFT."); break;
                case "nwid": IcRow(r, "nwid", "NOTCH LARG.", "WIDE=00,MID=01,NAR=02", "1657{v};", "1657;", @"^1657(?<v>0[0-2]);$", "Largeur du notch manuel 16 57."); break;
                case "txbw": IcRow(r, "txbw", "TX SSB", "WIDE=00,MID=01,NAR=02", "1658{v};", "1658;", @"^1658(?<v>0[0-2]);$", "Bande passante d'émission SSB 16 58."); break;
                case "roof": IcRow(r, "roof", "ROOFING", "15 kHz=00,6 kHz=01,3 kHz=02", "1655{v};", "1655;", @"^1655(?<v>0[0-2]);$", "Filtre de roofing 16 55 : 00 = 15 kHz, 01 = 6 kHz, 02 = 3 kHz (IC-7600 / 7700 / 7800)."); break;
                case "xfc": IcTog(r, "xfc", "XFC", "1C02{v};", "1C02;", @"^1C02(?<v>0[01]);$", "01", "00", "XFC : écoute de la fréquence d'émission 1C 02."); break;
                case "dw": IcTog(r, "dw", "DUALWATCH", "07C{v};", "07C2;", @"^07C2(?<v>0[01]);$", "1|01", "0|00", "Dualwatch : 07 C1 marche, 07 C0 arrêt, lecture 07 C2."); break;
                case "cm": IcMeter(r, "compm", "COMP", 241, "1514;", @"^1514(?<v>\d{4});$", "Compression 15 14 : 0000 = 0 dB, 0130 = 15 dB, 0241 = 30 dB."); break;
                case "vd": IcMeter(r, "vdd", "Vd", 241, "1515;", @"^1515(?<v>\d{4});$", "Tension d'alimentation 15 15 : 0000 = 0 V, 0013 = 10 V, 0241 = 16 V (IC-705 : 0075 = 5 V)."); break;
                case "vdd": IcMeter(r, "vdd", "Vd", 241, "1515;", @"^1515(?<v>\d{4});$", "Tension 15 15 : 0000 = 0 V, 0075 = 5 V, 0241 = 16 V (manuel X6200 p.7)."); break;
                case "id": IcMeter(r, "idd", "Id", 241, "1516;", @"^1516(?<v>\d{4});$", "Courant 15 16 : 0000 = 0 A, 0097 = 10 A, 0146 = 15 A, 0241 = 25 A (IC-705 : 0241 = 4 A)."); break;
                case "ovf":
                    { Ctl c = new Bld(r).LedRd("l_ovf", "OVF", 0, 0, 110, 26, "1507;", @"^1507(?<v>0[01]);$", "red"); c.Hint = "Dépassement du récepteur (OVF) 15 07."; IcTag(c, "led", 0); }
                    break;
                case "vmem":
                    { Ctl c = new Bld(r).Row("vmem", "MÉMOIRES VOIX", 0, 0, 340, 88, 2, "STOP=00,T1=01,T2=02,T3=03,T4=04,T5=05,T6=06,T7=07,T8=08", "2800{v};", "", ""); c.Hint = "Mémoires voix d'émission 28 00 : 01 à 08 = T1 à T8, 00 = arrêt."; IcTag(c, "vmem", 0); }
                    break;
                case "rit":
                    { Ctl c = new Bld(r).Tog("rit", "RIT", 0, 0, 108, 40, "2101{v};", "2101;", @"^2101(?<v>0[01]);$", "01", "00"); c.Hint = "RIT marche / arrêt 21 01."; IcTag(c, "ritrow", 6000); }
                    break;
                case "ritv":
                    {
                        bool g = k == "g90"; int lim = g ? 500 : 9999;
                        Ctl c = new Bld(r).Knob("ritv", "RIT / ΔTX", 0, 0, 80, 90, -lim, lim, "2100{v:+4};", "2100;", @"^2100(?<v>[+-]\d{4});$", "hz"); c.Step = 10;
                        c.Hint = "Décalage RIT / ΔTX 21 00 : 3 octets BCD (10 Hz|1 Hz, 1 kHz|100 Hz, signe 00 = +, 01 = -), " + (g ? "±500 Hz sur le G90." : "±9999 Hz.") + " Le programme écrit « 2100+0123 » et CivLink le convertit en octets du fil.";
                        IcTag(c, "rit", 3000);
                    }
                    break;
                default: IaAdd(r, f, k); break;
            }
        }

        // ---------------------------------------------------------------------------------------------------- rangement
        static string IcReg(Ctl c) { string g = c.Group ?? ""; return g.StartsWith("ic:") ? g.Substring(3) : ""; }
        static void IcPack(RadioDef r, IM m)
        {
            // 1. colonne ALIMENTATION / ÉMISSION : sans trou quand une ligne manque (les positions d'origine sont gardées si tout est là)
            Ctl fp = r.Find("f_pwr");
            if (fp != null)
            {
                List<List<Ctl>> rows = new List<List<Ctl>>();
                foreach (string[] row in new string[][] { new string[] { "onoff", "poff" }, new string[] { "tuner" }, new string[] { "vox", "lock" }, new string[] { "ptt" }, new string[] { "comp", "mon" }, new string[] { "bk" }, new string[] { "tune" } })
                {
                    List<Ctl> l = new List<Ctl>(); foreach (string id in row) { Ctl c = r.Find(id); if (c != null && c.X >= fp.X && c.X + c.W <= fp.X + fp.W) l.Add(c); } if (l.Count > 0) rows.Add(l);
                }
                if (rows.Count < 7) { int y = fp.Y + 28; foreach (List<Ctl> l in rows) { int h = 0; foreach (Ctl c in l) { c.Y = y; h = Math.Max(h, c.H); } y += h + 10; } }
            }
            // 2. rangée de choix de l'écran (ATT, PRÉAMPLI, AGC, NB, NR, NOTCH) : contiguë, écart de 6
            Ctl fs = r.Find("f_scr");
            if (fs != null)
            {
                List<Ctl> l = new List<Ctl>(); foreach (Ctl c in r.C) if (c.K != Kind.Frame && !c.Hidden && c.Y == 470 && c.H == 76 && c.X >= fs.X) l.Add(c);
                l.Sort(delegate(Ctl a, Ctl b) { return a.X.CompareTo(b.X); }); int x = fs.X + 14; foreach (Ctl c in l) { c.X = x; x += c.W + 6; }
            }
            // 3. rangée de potentiomètres RÉCEPTION / ÉMISSION : contiguë, écart de 8
            Ctl fr = r.Find("f_rx");
            if (fr != null)
            {
                List<Ctl> l = new List<Ctl>(); foreach (Ctl c in r.C) if (c.K == Kind.Knob && c.Y == 792 && c.X >= fr.X && c.X + c.W <= fr.X + fr.W) l.Add(c);
                l.Sort(delegate(Ctl a, Ctl b) { return a.X.CompareTo(b.X); }); int x = fr.X + 14; foreach (Ctl c in l) { c.X = x; x += c.W + 8; }
            }
            // 4. cadre VFO / RIT / XIT : potentiomètres de 80 x 90 (VITESSE, TONALITÉ, NB, NR, puis RIT), RIT à bascule, puis cases de 108 x 40
            Ctl fv = r.Find("f_vfo");
            if (fv != null)
            {
                int rx = fv.X + 14;
                List<Ctl> kn = new List<Ctl>(); foreach (Ctl c in r.C) if (c.K == Kind.Knob && c.Y == 300 && c.H == 90 && c.X >= fv.X && c.X + c.W <= fv.X + fv.W) kn.Add(c);
                kn.Sort(delegate(Ctl a, Ctl b) { return a.X.CompareTo(b.X); });
                foreach (Ctl c in r.C) if (IcReg(c) == "rit") kn.Add(c);
                for (int i = 0; i < kn.Count && i < 6; i++) { kn[i].X = rx + i * 90; kn[i].Y = 300; }
                foreach (Ctl c in r.C) if (IcReg(c) == "ritrow") { c.X = rx; c.Y = 200; }
                int col = 0, row = 0;
                foreach (Ctl c in new List<Ctl>(r.C))
                {
                    if (IcReg(c) != "cell") continue; int span = (c.W + 8 + 115) / 116;
                    if (col + span > 5) { col = 0; row++; }
                    if (row > 2 && !IFHandles(m.Key)) { r.C.Remove(c); r.Notes.Add(c.Id + " (" + c.Label + ") : plus de place dans le cadre VFO / RIT / XIT, élément non affiché"); continue; }
                    c.X = rx + col * 116; c.Y = 400 + row * 48; col += span;
                }
            }
            // 5. vumètres COMP / Vd / Id sous Po / ALC, voyant OVF à droite de TX
            if (fs != null)
            {
                List<Ctl> ms = new List<Ctl>(); foreach (Ctl c in r.C) if (IcReg(c) == "meter") ms.Add(c);
                for (int i = 0; i < ms.Count; i++) { ms[i].W = (494 - (ms.Count - 1) * 8) / ms.Count; ms[i].X = 736 + i * (ms[i].W + 8); ms[i].Y = 386; }
                foreach (Ctl c in r.C) if (IcReg(c) == "led") { c.X = 980; c.Y = 430; }
            }
            // 6. cadre RÉGLAGES : potentiomètres 80 x 90 (7 par rangée), puis les mémoires voix ; sous eux, des rangées de cases pour MENU, SCOPE et les fonctions ajoutées (7.)
            List<Ctl> kk = new List<Ctl>(); Ctl vm = null; foreach (Ctl c in r.C) { string g = IcReg(c); if (g == "knob") kk.Add(c); else if (g == "vmem") vm = c; }
            List<Ctl> q = new List<Ctl>(); string[] prio = { "scp", "scpm", "scpsp", "scph", "scps", "scpv", "vfom", "memm", "speech", "ippl", "dsel", "afm", "rptr", "tsql", "dup", "dws", "sat", "tstep", "antrx", "trk", "dtcs", "scpt", "scpr" };
            { string t0; int nMenu = 0; if (CivCatalogs.D.TryGetValue(m.Key, out t0)) foreach (string l in t0.Split((char)10)) if (l.StartsWith("1A|05") || ((m.Key == "ic7200" || m.Key == "ic703") && l.StartsWith("1A|03")) || (m.Key == "ic718" && l.StartsWith("1A|01 "))) nMenu++;
              if (nMenu >= 20 && r.Find("icmenu") == null)
              { Ctl mb = new Bld(r).Act("icmenu", "MENU", 0, 0, 108, 40, ""); mb.Local = true; mb.Tip = "Menu du poste (SET, 1A 05 xxxx) : " + nMenu + " réglages du manuel CI-V, lus dans le poste et modifiables ; export / import TXT."; mb.DSet = mb.DRead = mb.DParse = mb.DItems = ""; q.Add(mb); } }
            foreach (string id in prio) { Ctl c = r.Find(id); if (c != null && (IcReg(c) == "cell2" || IcReg(c) == "scope")) q.Add(c); }
            foreach (Ctl c in r.C) if ((IcReg(c) == "cell2" || IcReg(c) == "scope") && !q.Contains(c)) q.Add(c);
            Ctl frx = r.Find("f_rx"); int bottom = 592;
            if (kk.Count > 0 || vm != null || q.Count > 0)
            {
                int rowsK = (kk.Count + 6) / 7; for (int i = 0; i < kk.Count; i++) { kk[i].W = 80; kk[i].H = 90; kk[i].X = 1214 + (i % 7) * 88; kk[i].Y = 592 + (i / 7) * 98; }
                bottom = rowsK == 0 ? 592 : 592 + rowsK * 98 - 8;
                if (vm != null) { vm.X = 1214; vm.Y = rowsK == 0 ? 592 : bottom + 8; bottom = vm.Y + vm.H; }
                // rangées libres : en bas de RÉCEPTION / ÉMISSION (cases de 40, 8 colonnes), puis sous les potentiomètres de RÉGLAGES (cases de 36, 6 colonnes) jusqu'à 966 ; pas de 102, case de 96
                List<int[]> rowz = new List<int[]>();   // x0, y, colonnes, hauteur, colonnes prises
                if (frx != null) { int lowest = frx.Y + 28; foreach (Ctl c in r.C) if (c.K != Kind.Frame && !c.Hidden && c.X >= frx.X && c.X + c.W <= frx.X + frx.W && c.Y >= frx.Y && !q.Contains(c)) lowest = Math.Max(lowest, c.Y + c.H); if (lowest + 8 + 40 <= frx.Y + frx.H - 4) rowz.Add(new int[] { frx.X + 14, lowest + 8, 8, 40, 0 }); }
                for (int y = bottom + 8; y + 36 <= 966; y += 40) rowz.Add(new int[] { 1214, y, 6, 36, 0 });
                foreach (Ctl c in new List<Ctl>(q))
                {
                    int span = Math.Max(1, (c.W + 12) / 116); int ri = rowz.FindIndex(delegate(int[] z) { return z[2] - z[4] >= span; });
                    if (ri < 0 && IFHandles(m.Key)) { ri = 0; rowz.Add(new int[] { 1214, 990, 6, 36, 0 }); ri = rowz.Count - 1; }
                    if (ri < 0) { r.C.Remove(c); r.Notes.Add(c.Id + " (" + c.Label + ") : plus de place sur la face (980 px), élément non affiché"); continue; }
                    int[] rz = rowz[ri]; c.X = rz[0] + rz[4] * 102; c.Y = rz[1]; c.H = rz[3]; c.W = span * 102 - 6; rz[4] += span;
                    if (!(frx != null && ri == 0)) bottom = Math.Max(bottom, c.Y + c.H);
                }
                Ctl f = new Ctl(); f.K = Kind.Frame; f.Id = "f_ext"; f.Label = "RÉGLAGES"; f.Local = true; f.X = 1200; f.Y = 564; f.W = 650; f.H = Math.Min(980, bottom + 14) - 564; r.C.Insert(0, f);
            }
            foreach (Ctl c in r.C) if (IcReg(c).Length > 0) c.Group = "";
        }
    }
}
