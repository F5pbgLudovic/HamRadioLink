using System;
using System.Collections.Generic;

namespace HamRadioLink
{
    // Faces avant propres au TS-590S/SG, TS-890S et TS-480HX/SAT : disposition spatiale du vrai poste (afficheur en haut, colonne alimentation / émission à gauche,
    // RIT / XIT / AGC à droite, puis en bas micro, bandes, modes, molette, touches DSP / VFO / mémoires et potentiomètres), en cadres logiques.
    // Appelées par KwFaceOwn (KwFace.cs) APRÈS KwPack. Source des touches : liste numérotée « Front panel » du manuel d'utilisation de chaque poste ;
    // les commandes viennent du manuel PC Command du poste (voir le Hint de chaque élément ajouté).
    public static partial class Radios
    {
        // ---- petits outils de disposition
        static Ctl KfF(RadioDef r, string id, string title, int x, int y, int w, int h)
        {
            Ctl f = r.Find(id);
            if (f == null) { f = new Ctl(); f.K = Kind.Frame; f.Id = id; f.Local = true; r.C.Insert(0, f); }
            f.Label = title; f.X = x; f.Y = y; f.W = w; f.H = h; f.Hidden = false; return f;
        }
        static Ctl KfP(RadioDef r, string id, int x, int y, int w, int h)
        {
            Ctl c = r.Find(id); if (c == null) return null; c.X = x; c.Y = y; c.W = w; c.H = h; c.Hidden = false; return c;
        }
        static Ctl KfR(RadioDef r, string id, string label, string items, int rows)   // choix présenté en rangée de touches (étiquettes explicites)
        {
            Ctl c = r.Find(id); if (c == null) return null; c.Row = true; c.Rows = rows; if (label != null) c.Label = label; if (items != null) c.Items = items; return c;
        }
        static Ctl KfT(RadioDef r, string id, string label, string set, string read, string parse, string on, string off, string hint)
        {
            Ctl c = r.Find(id); if (c != null) return c; c = new Bld(r).Tog(id, label, 0, 0, 100, 40, set, read, parse, on, off); c.Hint = hint; return c;
        }
        static Ctl KfA(RadioDef r, string id, string label, string set, string hint)
        {
            Ctl c = r.Find(id); if (c != null) return c; c = new Bld(r).Act(id, label, 0, 0, 100, 40, set); c.Hint = hint; return c;
        }
        static Ctl KfK(RadioDef r, string id, string label, int min, int max, int step, string set, string read, string parse, string fmt, string hint)
        {
            Ctl c = r.Find(id); if (c != null) return c; c = new Bld(r).Knob(id, label, 0, 0, 90, 110, min, max, set, read, parse, fmt); c.Step = step; c.Hint = hint; return c;
        }
        static Ctl KfC(RadioDef r, string id, string label, string items, int w, string set, string read, string parse, string hint)
        {
            Ctl c = r.Find(id); if (c != null) return c; c = new Bld(r).Row(id, label, 0, 0, w, 40, 1, items, set, read, parse); c.Hint = hint; return c;
        }
        static void KfDrop(RadioDef r, params string[] ids) { foreach (string id in ids) { Ctl c = r.Find(id); if (c != null) r.C.Remove(c); } }
        // rangée de touches : x, y, hauteur, écart ; chaque élément « id:largeur »
        static int KfRow(RadioDef r, int x, int y, int h, int gap, params string[] spec)
        {
            foreach (string s in spec)
            {
                string[] p = s.Split(':'); int w = int.Parse(p[1]); if (p[0].Length > 0) KfP(r, p[0], x, y, w, h); x += w + gap;
            }
            return y + h;
        }
        // rangée de potentiomètres 90 x 110 (ou largeur donnée par id:largeur)
        static void KfKnobs(RadioDef r, int x, int y, int pitch, params string[] ids)
        {
            foreach (string s in ids) { string[] p = s.Split(':'); int w = p.Length > 1 ? int.Parse(p[1]) : 90; KfP(r, p[0], x, y, w, 110); x += pitch; }
        }

        // ================================================================================================ TS-590S / TS-590SG
        // Source : manuel d'utilisation TS-590S p. 4-6 (« Front Panel » A à H) + manuel PC Command (E:\...\kenwood\ts590\ts_590_pc_command_e.pdf).
        static void KwFace_ts590(RadioDef r)
        {
            // -- nouveaux éléments (touches de la face réelle qui ont une commande au manuel PC Command)
            KfK(r, "tonef", "TONE FRÉQ.", 0, 42, 1, "TN{v:2};", "TN;", @"^TN(?<v>\d\d);$", "raw", "TN P1 P1 : numéro de la fréquence de tonalité 00 à 42 (table du manuel PC Command TS-590) ; touche AGC/T (SEL) maintenue en FM.");
            KfK(r, "ctcssf", "CTCSS FRÉQ.", 0, 41, 1, "CN{v:2};", "CN;", @"^CN(?<v>\d\d);$", "raw", "CN P1 P1 : numéro de la fréquence CTCSS 00 à 41 (table du manuel PC Command TS-590) ; touche AGC/T (SEL) maintenue en FM.");
            KfT(r, "qmr", "Q-MR", "QR{v}0;", "QR;", @"^QR(?<v>[01])\d;$", "1", "0", "QR P1 P2 : P1 = 1 rappelle la mémoire rapide (canal 0), 0 la quitte (manuel PC Command TS-590, QR) ; touche [Q-MR] de la face avant. Autres canaux : catalogue « Ajouter ».");
            KfA(r, "m2v", "M>V", "SV;", "SV; : transfert mémoire vers VFO (manuel PC Command TS-590, SV) ; touche [M>V].");
            KfA(r, "pb4", "CH4 / RX4", "PB4;", "PB4; : lecture du message de la voie 4 (manuel PC Command TS-590, PB) ; touche [RX/4].");
            // -- forme des choix
            KfR(r, "fr", null, "RX A=0,RX B=1,RX MEM=2", 1); KfR(r, "ft", null, "TX A=0,TX B=1", 1);
            Ctl ft = r.Find("ft"); if (ft != null) ft.Hint = "FT P1 : 0 = VFO A, 1 = VFO B ; FR ≠ FT = split (le manuel : FT ne choisit pas la mémoire). Touche [SPLIT].";
            KfR(r, "fil", null, "FIL A=1,FIL B=2", 1);
            KfR(r, "nb", null, "NB OFF=0,NB 1=1,NB 2=2", 1); KfR(r, "nr", null, "NR OFF=0,NR 1=1,NR 2=2", 1); KfR(r, "bc", null, "BC OFF=0,BC 1=1,BC 2=2", 1);
            KfR(r, "notch", null, "NT OFF=0,NT AUTO=1,NT MAN.=2", 1); KfR(r, "agc", null, "AGC OFF=0,AGC SLOW=1,AGC FAST=2", 1);
            KfR(r, "ant", null, "ANT 1=0,ANT 2=1", 1); KfR(r, "mfab", null, "MENU A=0,MENU B=1", 1);
            KfR(r, "band", null, "1.8=00001840000|00,3.5=00003573000|01,7=00007074000|03,10=00010136000|04,14=00014074000|05,18=00018100000|06,21=00021074000|07,24=00024915000|08,28=00028074000|09,50=00050313000|10", 4);
            KfR(r, "md0", null, "LSB=1,USB=2,CW=3,CW-R=7,FSK=6,FSK-R=9,FM=4,AM=5", 4);
            Ctl bd = r.Find("band"); if (bd != null) bd.Hint = "Touches de bande [1.8] à [50] du clavier (manuel TS-590S p. 4-5) ; GENE, CLR et ENT n'ont pas de commande.";
            Ctl sh = r.Find("sh"); if (sh != null) sh.Label = "HI/SHIFT";
            Ctl sl = r.Find("sl"); if (sl != null) sl.Label = "LO/WIDTH";
            Ctl mic = r.Find("mic"); if (mic != null) mic.Label = "MIC";
            Ctl ks = r.Find("ks"); if (ks != null) ks.Label = "KEY";
            Ctl cg = r.Find("carrier"); if (cg != null) cg.Label = "CAR";
            Ctl ml = r.Find("monil"); if (ml != null) ml.Label = "TX MONI";
            Ctl pwr = r.Find("pwr"); if (pwr != null) pwr.Label = "PWR";
            Ctl nbl = r.Find("nbl"); if (nbl != null) nbl.Label = "NB LEV";
            Ctl nrl = r.Find("nrl"); if (nrl != null) nrl.Label = "NR LEV";
            Ctl tn = r.Find("tuner"); if (tn != null) tn.Label = "AT";
            Ctl nf = r.Find("notchf"); if (nf != null) nf.Label = "NOTCH";
            // -- cadres : A (alimentation / émission), afficheur, G (RIT / XIT / AGC / tonalité), B (micro), C-D (bandes / modes), E (molette), F (VFO / DSP / mémoires), H (potentiomètres)
            KfDrop(r, "f_ext", "f_rx");
            KfF(r, "f_pwr", "A  ALIMENTATION / ÉMISSION", 10, 124, 210, 342);
            KfF(r, "f_scr", "AFFICHEUR", 230, 124, 1010, 342);
            KfF(r, "f_vfo", "G  RIT / XIT / AGC / TONALITÉ", 1250, 124, 600, 342);
            KfF(r, "f_mic", "B  MICRO / PUISSANCE / MANIPULATEUR", 10, 474, 324, 500);
            KfF(r, "f_mode", "C D  BANDES / MODES", 344, 474, 300, 500);
            KfF(r, "f_dial", "VFO", 654, 474, 340, 500);
            KfF(r, "f_ext", "F  VFO / DSP / MÉMOIRES", 1004, 474, 596, 500);
            KfF(r, "f_rx", "H  RÉCEPTION", 1610, 474, 240, 500);
            // -- A : alimentation / émission
            KfRow(r, 24, 152, 42, 8, "onoff:118", "poff:56");
            KfRow(r, 24, 200, 40, 6, "tuner:88", "txtune:88");
            KfRow(r, 24, 246, 50, 2, "att:90", "pre:90");
            KfRow(r, 24, 304, 40, 10, "vox:86", "proc:86");
            KfP(r, "ant", 24, 352, 182, 36); KfP(r, "ptt", 24, 396, 182, 60);
            // -- afficheur (positions de la face d'origine : S-mètre à aiguille posé sur sm / swr)
            KfP(r, "fa", 244, 150, 640, 150); KfP(r, "fb", 894, 150, 336, 150);
            KfP(r, "sm", 244, 310, 480, 34); KfP(r, "swr", 244, 348, 480, 34); KfP(r, "comp", 736, 310, 494, 34); KfP(r, "alc", 736, 348, 494, 34);
            KfP(r, "l_busy", 744, 430, 110, 26); KfP(r, "l_tx", 862, 430, 110, 26);
            // -- G : RIT / XIT / AGC / tonalité
            KfRow(r, 1264, 152, 40, 8, "rit:108", "xit:108", "clr:108", "rup:108", "rdn:108");
            KfRow(r, 1264, 200, 40, 8, "agc:340", "ca:108");
            KfRow(r, 1264, 248, 40, 8, "tone:108", "ctcss:108");
            KfKnobs(r, 1264, 296, 100, "tonef", "ctcssf");
            // -- B : micro, puissance, manipulateur (touches MIC / PWR / KEY et leurs fonctions « maintenu »)
            KfKnobs(r, 22, 502, 102, "mic", "pwr:100", "ks");
            KfKnobs(r, 22, 620, 102, "carrier", "monil", "voxg");
            KfKnobs(r, 22, 738, 102, "vd", "sd");
            KfRow(r, 22, 856, 44, 8, "mup:90", "mdn:90");
            // -- C D : bandes, modes, DATA / FINE / F.LOCK
            KfP(r, "band", 358, 502, 272, 172); KfP(r, "md0", 358, 686, 272, 156);
            KfRow(r, 358, 852, 44, 8, "dataa:86", "fine:86", "lock:86");
            // -- E : molette, pas, MULTI/CH
            KfP(r, "dial", 674, 502, 300, 300); KfP(r, "step", 674, 810, 300, 56);
            KfRow(r, 674, 876, 44, 8, "chu:146", "chd:146");
            // -- F : VFO, filtres, DSP, mémoires, messages
            KfRow(r, 1018, 508, 40, 12, "fr:280", "ft:280");
            KfRow(r, 1018, 556, 40, 8, "fil:224", "ts:108", "a2b:108", "scan:108");
            KfRow(r, 1018, 604, 40, 12, "nb:280", "nr:280");
            KfRow(r, 1018, 652, 40, 12, "bc:280", "notch:280");
            KfRow(r, 1018, 700, 40, 8, "qmin:108", "qmr:108", "m2v:108", "mfab:224");
            KfRow(r, 1018, 748, 40, 8, "pb1:108", "pb2:108", "pb3:108", "pb4:108", "pb0:108");
            KfKnobs(r, 1018, 794, 108, "nbl", "nrl", "txeq", "rxeq");
            // -- H : AF / RF / SQL / NOTCH / HI-SHIFT / LO-WIDTH
            KfKnobs(r, 1624, 502, 108, "af:100", "rf:100"); KfKnobs(r, 1624, 620, 108, "sql:100", "notchf:100"); KfKnobs(r, 1624, 738, 108, "sh:100", "sl:100");
        }

        // ================================================================================================ TS-480HX / TS-480SAT
        // Source : manuel d'utilisation TS-480 p. 10-12 (« Remote control panel », touches numérotées 1 à 39) + manuel PC Control Command (E:\...\kenwood\TS480\ts_480_pc_control_command.pdf).
        // La face réelle n'a pas de touches de bande (seulement ▲ / ▼ = BU / BD et le clavier de fréquence) : les touches de bande de la face HamRadioLink sont gardées comme raccourcis.
        static void KwFace_ts480(RadioDef r)
        {
            KfK(r, "tonef", "TONE FRÉQ.", 0, 42, 1, "TN{v:2};", "TN;", @"^TN(?<v>\d\d);$", "raw", "TN P1 P1 : numéro de la fréquence de tonalité 00 à 42 (manuel PC Control Command TS-480, TN ; table p. 32 du manuel d'utilisation) ; touche NB/T maintenue en FM.");
            KfK(r, "ctcssf", "CTCSS FRÉQ.", 0, 41, 1, "CN{v:2};", "CN;", @"^CN(?<v>\d\d);$", "raw", "CN P1 P1 : numéro de la fréquence CTCSS 00 à 41 (manuel PC Control Command TS-480, CN ; table p. 33).");
            KfK(r, "ifs", "IF SHIFT", -1100, 1100, 50, "IS{v:+4};", "IS;", @"^IS(?<v>[+-]\d{4});$", "sgn", "IS P1 P2 : décalage du passe-bande FI de -1100 à +1100 Hz (manuel PC Control Command TS-480, IS) ; commande IF SHIFT de la face avant.");
            KfK(r, "dnll", "DNL NIV.", 0, 2, 1, "DL1{v:2};", "DL;", @"^DL[01](?<v>\d\d);$", "raw", "DL P1 P2 P2 : niveau du DNL 00 à 02 (niveaux 1 à 3) (manuel PC Control Command TS-480, DL) ; touche DNL maintenue.");
            KfA(r, "qmin", "QMI (Q-M.IN)", "QI;", "QI; : enregistre le réglage dans la mémoire rapide (manuel PC Control Command TS-480, QI) ; touche [QMI].");
            KfT(r, "qmr", "QMR", "QR{v}0;", "QR;", @"^QR(?<v>[01])\d;$", "1", "0", "QR P1 P2 : P1 = 1 rappelle la mémoire rapide (canal 0), 0 la quitte (manuel PC Control Command TS-480, QR) ; touche [QMR].");
            KfA(r, "m2v", "M>VFO", "SV;", "SV; : transfert mémoire vers VFO (manuel PC Control Command TS-480, SV) ; touche [QMR] maintenue.");
            KfC(r, "nar", "FIL / NAR", "FIL NORMAL=0000,FIL NAR=0001,FIL NAR2=0002", 280, "FW{v};", "FW;", @"^FW(?<v>\d{4});$", "FW P1 : 0000 normal, 0001 NAR, 0002 NAR2 en SSB / FM / AM (manuel PC Control Command TS-480, FW) ; touche [FIL/NAR] maintenue. En CW / FSK la valeur est une largeur en Hz.");
            KfR(r, "fr", null, "RX A=0,RX B=1,RX MEM=2", 1); KfR(r, "ft", null, "TX A=0,TX B=1,TX MEM=2", 1);
            KfR(r, "nr", null, "NR OFF=0,NR 1=1,NR 2=2", 1); KfR(r, "bc", null, "BC OFF=0,BC 1=1,BC 2=2", 1);
            KfR(r, "agc", null, "AGC OFF=000,AGC FAST=001,AGC SLOW=002", 1); KfR(r, "ant", null, "ANT 1=1,ANT 2=2", 1);
            KfR(r, "band", null, "1.8=00001840000|00,3.5=00003573000|01,7=00007074000|03,10=00010136000|04,14=00014074000|05,18=00018100000|06,21=00021074000|07,24=00024915000|08,28=00028074000|09,50=00050313000|10", 4);
            KfR(r, "md0", null, "USB=2,LSB=1,CW=3,CW-R=7,FSK=6,FSK-R=9,AM=5,FM=4", 4);
            Ctl bd = r.Find("band"); if (bd != null) bd.Hint = "Raccourcis de bande (FA avec la fréquence type) : la face réelle du TS-480 n'a que les touches ▲ / ▼ (BU / BD) et le clavier de fréquence.";
            Ctl sh = r.Find("sh"); if (sh != null) sh.Label = "FIL HAUT (SH)";
            Ctl sl = r.Find("sl"); if (sl != null) sl.Label = "FIL BAS (SL)";
            Ctl ks = r.Find("ks"); if (ks != null) ks.Label = "KEY";
            Ctl ml = r.Find("monil"); if (ml != null) ml.Label = "TX MONI";
            Ctl pwr = r.Find("pwr"); if (pwr != null) pwr.Label = "PWR";
            Ctl nbl = r.Find("nbl"); if (nbl != null) nbl.Label = "NB NIV.";
            Ctl tn = r.Find("tuner"); if (tn != null) tn.Label = "AT";
            Ctl nb = r.Find("nb"); if (nb != null) nb.Label = "NB/T";
            Ctl ca = r.Find("ca"); if (ca != null) ca.Label = "CW.T";
            Ctl bu = r.Find("bu"); if (bu != null) bu.Label = "BAND ▲";
            Ctl bdn = r.Find("bd"); if (bdn != null) bdn.Label = "BAND ▼";
            KfDrop(r, "f_ext", "f_rx");
            KfF(r, "f_pwr", "ALIMENTATION / ÉMISSION", 10, 124, 210, 342);
            KfF(r, "f_scr", "AFFICHEUR", 230, 124, 1010, 342);
            KfF(r, "f_vfo", "RIT / XIT / AGC / BANDE", 1250, 124, 600, 342);
            KfF(r, "f_mic", "MICRO / PUISSANCE / MANIPULATEUR", 10, 474, 324, 500);
            KfF(r, "f_mode", "BANDES / MODES", 344, 474, 300, 500);
            KfF(r, "f_dial", "VFO", 654, 474, 340, 500);
            KfF(r, "f_ext", "VFO / DSP / MÉMOIRES", 1004, 474, 596, 500);
            KfF(r, "f_rx", "RÉCEPTION", 1610, 474, 240, 500);
            KfRow(r, 24, 152, 42, 8, "onoff:118", "poff:56");
            KfRow(r, 24, 200, 40, 6, "tuner:88", "txtune:88");
            KfRow(r, 24, 246, 50, 2, "att:90", "pre:90");
            KfRow(r, 24, 304, 40, 10, "vox:86", "proc:86");
            KfP(r, "ant", 24, 352, 182, 36); KfP(r, "ptt", 24, 396, 182, 60);
            KfP(r, "fa", 244, 150, 640, 150); KfP(r, "fb", 894, 150, 336, 150);
            KfP(r, "sm", 244, 310, 480, 34); KfP(r, "swr", 244, 348, 480, 34); KfP(r, "comp", 736, 310, 494, 34); KfP(r, "alc", 736, 348, 494, 34);
            KfP(r, "l_busy", 744, 430, 110, 26); KfP(r, "l_tx", 862, 430, 110, 26);
            KfRow(r, 1264, 152, 40, 8, "rit:108", "xit:108", "clr:108", "rup:108", "rdn:108");
            KfRow(r, 1264, 200, 40, 8, "agc:340", "bu:108", "bd:108");
            KfRow(r, 1264, 248, 40, 8, "ca:108", "tone:108", "ctcss:108");
            KfKnobs(r, 1264, 296, 100, "tonef", "ctcssf");
            KfKnobs(r, 22, 502, 102, "mic", "pwr:100", "ks");
            KfKnobs(r, 22, 620, 102, "monil", "voxg", "vd");
            KfKnobs(r, 22, 738, 102, "sd");
            KfRow(r, 22, 856, 44, 8, "mup:90", "mdn:90");
            KfP(r, "band", 358, 502, 272, 172); KfP(r, "md0", 358, 686, 272, 156);
            KfRow(r, 358, 852, 44, 6, "fine:133", "lock:133");
            KfP(r, "dial", 674, 502, 300, 300); KfP(r, "step", 674, 810, 300, 56);
            KfRow(r, 674, 876, 44, 8, "chu:146", "chd:146");
            KfRow(r, 1018, 508, 40, 12, "fr:280", "ft:280");
            KfRow(r, 1018, 556, 40, 8, "ts:108", "a2b:108", "scan:108", "qmin:108", "qmr:108");
            KfRow(r, 1018, 604, 40, 8, "nb:108", "dnl:108", "nr:280");
            KfRow(r, 1018, 652, 40, 12, "bc:280", "nar:280");
            KfRow(r, 1018, 700, 40, 8, "m2v:108", "pb1:108", "pb2:108", "pb3:108", "pb0:108");
            KfKnobs(r, 1018, 760, 108, "nbl", "nrl", "dnll", "txeq", "rxeq");
            KfKnobs(r, 1624, 502, 108, "af:100", "rf:100"); KfKnobs(r, 1624, 620, 108, "sql:100", "ifs:100"); KfKnobs(r, 1624, 738, 108, "sh:100", "sl:100");
        }

        // ================================================================================================ TS-890S
        // Source : manuel d'utilisation TS-890S p. 2-1 à 2-5 (« Panel Key Behavior », « List of Function Key Behaviors », « List of Control Knob Behaviors ») + manuel PC Command (E:\\...\\kenwood\\TS890\\TS-890_PC_Command.pdf).
        // Touches sans commande CAT, omises : PF A / PF B / PF C, ESC, F1 à F7, MHz, GENE (couvert par la touche de bande 5), FIL CLR, CLR, ENT, M.IN (MA0 : écriture complète d'un canal), M>VFO, DRV et RX ANT (AN avec des 9 = « inchangé » : refusé par le simulateur strict, voir le catalogue « Ajouter »), PROC niveaux (PL a deux niveaux dans une seule commande).
        static void KwFace_ts890(RadioDef r)
        {
            KfK(r, "tonef", "TONE FRÉQ.", 0, 50, 1, "TN{v:2};", "TN;", @"^TN(?<v>\d\d);$", "raw", "TN P1 P1 : numéro de la fréquence de tonalité FM (table du manuel PC Command TS-890) ; touche F4 [TONE] maintenue.");
            KfK(r, "ctcssf", "CTCSS FRÉQ.", 0, 49, 1, "CN{v:2};", "CN;", @"^CN(?<v>\d\d);$", "raw", "CN P1 P1 : numéro de la fréquence CTCSS 00 à 49 (table du manuel PC Command TS-890) ; touche F4 [TONE] maintenue.");
            KfK(r, "carrier", "CAR", 0, 100, 1, "CG{v:3};", "CG;", @"^CG(?<v>\d{3});$", "raw", "CG P1 P1 P1 : niveau de porteuse CW / FSK / AM, 000 à 100 (manuel PC Command TS-890, CG) ; touche [CAR].");
            KfC(r, "tone", "TONE", "TONE OFF=0,TONE=1,CTCSS=2,CROSS=3", 272, "TO{v};", "TO;", @"^TO(?<v>[0-3]);$", "TO P1 : 0 coupé, 1 Tone, 2 CTCSS, 3 Cross Tone (manuel PC Command TS-890, TO) ; touche F4 [TONE], mode FM.");
            KfT(r, "mv", "M/V", "MV{v};", "MV;", @"^MV(?<v>[01]);$", "1", "0", "MV P1 : 0 = mode VFO, 1 = mode canal mémoire (manuel PC Command TS-890, MV) ; touche [M/V].");
            KfA(r, "qmin", "Q-M.IN", "QI;", "QI; : enregistre un canal de mémoire rapide (manuel PC Command TS-890, QI) ; touche [<Q-M.IN].");
            KfT(r, "qmr", "Q-MR", "QR{v}0;", "QR;", @"^QR(?<v>[01])\d;$", "1", "0", "QR P1 P2 : P1 = 1 rappelle la mémoire rapide (canal 0), 0 la quitte (manuel PC Command TS-890, QR) ; touche [Q-MR>].");
            KfT(r, "scan", "SCAN", "SC0{v};", "SC0;", @"^SC0(?<v>[01])\d?;$", "1", "0", "SC0 P1 : 0 balayage arrêté, 1 en marche (manuel PC Command TS-890, SC0) ; touche F5 [SCAN].");
            KfT(r, "nb2", "NB 2", "NB2{v};", "NB2;", @"^NB2(?<v>[01]);$", "1", "0", "NB2 P1 0/1 : Noise Blanker 2 (manuel PC Command TS-890, NB2) ; touche [NB2].");
            KfC(r, "bc", "BC", "BC OFF=0,BC 1=1,BC 2=2", 224, "BC{v};", "BC;", @"^BC(?<v>[0-2]);$", "BC P1 : 0 coupé, 1 BC1, 2 BC2 (manuel PC Command TS-890, BC) ; touche [BC].");
            KfC(r, "nw", "LARGEUR NCH", "NCH N=0,NCH M=1,NCH W=2", 224, "NW{v};", "NW;", @"^NW(?<v>[0-2]);$", "NW P1 : 0 normal, 1 moyen, 2 large (manuel PC Command TS-890, NW) ; touche [NCH] maintenue.");
            KfC(r, "fil", "IF FIL", "FIL A=0,FIL B=1,FIL C=2", 224, "FL0{v};", "FL0;", @"^FL0(?<v>[0-2])[01]?;$", "FL0 P1 : 0 = A, 1 = B, 2 = C (manuel PC Command TS-890, FL0) ; touche [IF FIL]. C refusé si le menu 6-10 = 2.");
            KfK(r, "notchf", "NOTCH", 0, 255, 1, "BP{v:3};", "BP;", @"^BP(?<v>\d{3});$", "raw", "BP P1 P1 P1 : fréquence du notch, 000 à 255 (manuel PC Command TS-890, BP) ; commande NOTCH.");
            KfT(r, "lp", "MAX-Po", "LP2{v};", "LP2;", @"^LP2(?<v>[01]);$", "1", "0", "LP2 P1 0/1 : limiteur de puissance d'émission (manuel PC Command TS-890, LP2) ; touche F [MAX-Po]. Les limites par bande : LP1 (catalogue « Ajouter »).");
            KfC(r, "meter", "METER", "PO=0,ALC=1,SWR=2,COMP=3,ID=4,VDD=5", 572, "MT{v};", "MT;", @"^MT(?<v>\d)\d?;$", "MT P1 : 0 PO, 1 ALC, 2 SWR, 3 COMP, 4 ID, 5 VD (manuel PC Command TS-890, MT) ; touche F [METER].");
            KfT(r, "ca", "CW T.", "CA{v};", "CA;", @"^CA(?<v>[01]);$", "1", "0", "CA P1 : 1 lance l'accord automatique CW (manuel PC Command TS-890, CA) ; touche [CW T.].");
            KfT(r, "scp", "SCP", "BS0{v};", "BS0;", @"^BS0(?<v>[01]);$", "1", "0", "BS0 P1 0/1 : affichage du scope (manuel PC Command TS-890, BS0) ; touche [SCP].");
            KfT(r, "fmn", "FM-N", "FW0{v};", "FW0;", @"^FW[01](?<v>[01]);$", "1", "0", "FW P1 P2 : P2 = 0 FM normal, 1 FM étroit (manuel PC Command TS-890, FW) ; touche [FM/AM] maintenue. FM seulement.");
            KfA(r, "rec", "● REC", "RE1;", "RE1; : début d'enregistrement manuel (manuel PC Command TS-890, RE) ; touche [●].");
            KfA(r, "recstop", "■ STOP", "RE0;", "RE0; : arrêt de l'enregistrement / lecture (manuel PC Command TS-890, RE) ; touche [■].");
            KfA(r, "play", "▶ PLAY", "RE3;", "RE3; : lecture rapide (manuel PC Command TS-890, RE) ; touche [▶].");
            // -- forme des choix
            KfR(r, "fr", null, "RX A=0,RX B=1", 1); KfR(r, "ft", null, "TX A=0,TX B=1", 1);
            KfR(r, "pre", "PRÉAMPLI", "PRE OFF=0,PRE 1=1,PRE 2=2", 1); KfR(r, "ant", "ANTENNE", "ANT 1=1,ANT 2=2", 1);
            KfR(r, "att", "ATT", "ATT OFF=0,ATT 6 dB=1,ATT 12 dB=2,ATT 18 dB=3", 1);
            KfR(r, "agc", null, "AGC OFF=0,AGC SLOW=1,AGC MID=2,AGC FAST=3", 1);
            KfR(r, "nr", null, "NR OFF=0,NR 1=1,NR 2=2", 1);
            KfR(r, "band", null, "1.8=00001840000|00,3.5=00003573000|01,7=00007074000|03,10=00010136000|04,14=00014074000|05,18=00018100000|06,21=00021074000|07,24=00024915000|08,28=00028074000|09,50=00050313000|10,5=00005357000|02", 2);
            KfR(r, "md0", null, "LSB=1,USB=2,CW=3,CW-R=7,FSK=6,FSK-R=9,PSK=A,PSK-R=B,FM=4,AM=5,LSB-D=C,USB-D=D,FM-D=E,AM-D=F", 4);
            Ctl bd = r.Find("band"); if (bd != null) bd.Hint = "Touches [1.8] à [50] et [GENE] du clavier (manuel TS-890S p. 2-2) ; la touche GENE choisit la bande 5 MHz ici (autres bandes générales : clavier).";
            Ctl sh = r.Find("sh"); if (sh != null) sh.Label = "HI/SHIFT";
            Ctl sl = r.Find("sl"); if (sl != null) sl.Label = "LO/WIDTH";
            Ctl mic = r.Find("mic"); if (mic != null) mic.Label = "MIC";
            Ctl ks = r.Find("ks"); if (ks != null) ks.Label = "KEY";
            Ctl ml = r.Find("monil"); if (ml != null) ml.Label = "MONI NIV.";
            Ctl pwr = r.Find("pwr"); if (pwr != null) pwr.Label = "POWER";
            Ctl pt = r.Find("pitch"); if (pt != null) pt.Label = "PITCH";
            Ctl vd = r.Find("vd"); if (vd != null) vd.Label = "DELAY (VOX)";
            Ctl sd = r.Find("sd"); if (sd != null) sd.Label = "DELAY (BK-IN)";
            Ctl nb = r.Find("nb"); if (nb != null) nb.Label = "NB1";
            Ctl nl = r.Find("nbl"); if (nl != null) nl.Label = "NB1 NIV.";
            Ctl nrl = r.Find("nrl"); if (nrl != null) nrl.Label = "NR1 NIV.";
            Ctl tn = r.Find("tuner"); if (tn != null) tn.Label = "AT";
            Ctl nc = r.Find("notch"); if (nc != null) nc.Label = "NCH";
            Ctl ap = r.Find("apf"); if (ap != null) ap.Label = "APF";
            Ctl sw = r.Find("swap"); if (sw != null) sw.Label = "A/B";
            Ctl mo = r.Find("moni"); if (mo != null) mo.Label = "MONI";
            KfDrop(r, "f_ext", "f_rx");
            KfF(r, "f_pwr", "ALIMENTATION / ÉMISSION", 10, 124, 210, 342);
            KfF(r, "f_scr", "AFFICHEUR", 230, 124, 1010, 342);
            KfF(r, "f_vfo", "TOUCHES F / RIT / XIT", 1250, 124, 600, 342);
            KfF(r, "f_mic", "MICRO / PUISSANCE / MANIPULATEUR", 10, 474, 324, 500);
            KfF(r, "f_mode", "BANDES / MODES / TONALITÉ", 344, 474, 300, 500);
            KfF(r, "f_dial", "VFO", 654, 474, 340, 500);
            KfF(r, "f_ext", "VFO / MÉMOIRES / DSP", 1004, 474, 596, 500);
            KfF(r, "f_rx", "RÉCEPTION", 1610, 474, 240, 500);
            // -- colonne de gauche : [power] [VOX] [SEND] [AT]
            KfRow(r, 24, 152, 42, 8, "onoff:118", "poff:56");
            KfRow(r, 24, 200, 40, 6, "tuner:88", "txtune:88");
            KfRow(r, 24, 246, 40, 10, "vox:86", "bi:86");
            KfP(r, "ptt", 24, 296, 182, 100);
            // -- afficheur : positions d'origine (S-mètre à aiguille posé sur sm / swr / idd / vdd)
            KfP(r, "fa", 244, 150, 640, 150); KfP(r, "fb", 894, 150, 336, 150);
            KfP(r, "sm", 244, 310, 480, 34); KfP(r, "swr", 244, 348, 480, 34); KfP(r, "idd", 244, 386, 480, 34); KfP(r, "vdd", 244, 424, 480, 34);
            KfP(r, "alc", 736, 310, 494, 34); KfP(r, "comp", 736, 348, 494, 34);
            KfP(r, "l_busy", 744, 430, 110, 26); KfP(r, "l_tx", 862, 430, 110, 26);
            // -- touches F verticales (à droite de l'écran), RIT / XIT / CL, bande
            KfRow(r, 1264, 152, 40, 12, "pre:280", "ant:280");
            KfRow(r, 1264, 200, 40, 8, "att:340", "rxeq:108", "txeq:108");
            KfRow(r, 1264, 248, 40, 8, "lp:108", "proc:108", "mute:108");
            KfP(r, "meter", 1264, 296, 572, 40);
            KfRow(r, 1264, 344, 40, 8, "rit:108", "xit:108", "clr:108", "rup:108", "rdn:108");
            KfRow(r, 1264, 392, 40, 8, "bu:108", "bd:108", "scp:108");
            // -- B : micro / puissance / manipulateur
            KfKnobs(r, 22, 502, 102, "mic", "pwr:100", "ks");
            KfKnobs(r, 22, 620, 102, "pitch", "carrier", "monil");
            KfKnobs(r, 22, 738, 102, "voxg", "vd", "sd");
            KfP(r, "moni", 22, 856, 90, 44); KfP(r, "md1", 290, 910, 30, 20);
            // -- C D : bandes (clavier), modes, FINE / FM-N, tonalité FM
            KfP(r, "band", 358, 502, 272, 84); KfP(r, "md0", 358, 596, 272, 144);
            KfRow(r, 358, 748, 40, 6, "fine:133", "fmn:133");
            KfP(r, "tone", 358, 796, 272, 36);
            KfKnobs(r, 358, 842, 100, "tonef", "ctcssf");
            // -- E : molette, pas, MULTI/CH
            KfP(r, "dial", 674, 502, 300, 300); KfP(r, "step", 674, 810, 300, 56);
            KfRow(r, 674, 876, 44, 8, "chu:146", "chd:146");
            // -- F : VFO, mémoires, AGC, DSP, filtres, enregistreur
            KfRow(r, 1018, 508, 40, 8, "split:108", "swap:108", "a2b:108", "ts:108", "lock:108");
            KfRow(r, 1018, 556, 40, 12, "fr:280", "ft:280");
            KfRow(r, 1018, 604, 40, 8, "mv:108", "qmin:108", "qmr:108", "scan:108");
            KfRow(r, 1018, 652, 40, 8, "agc:340", "ca:108", "apf:108");
            KfRow(r, 1018, 700, 40, 8, "nr:280", "nb:108", "nb2:108");
            KfRow(r, 1018, 748, 40, 8, "bc:224", "notch:108", "nw:224");
            KfRow(r, 1018, 796, 40, 8, "fil:224", "rec:108", "recstop:108", "play:108");
            // -- H : AF / RF / SQL / NOTCH / HI-SHIFT / LO-WIDTH / niveaux NB, NR
            KfKnobs(r, 1624, 502, 108, "af:100", "rf:100"); KfKnobs(r, 1624, 620, 108, "sql:100", "notchf:100"); KfKnobs(r, 1624, 738, 108, "sh:100", "sl:100"); KfKnobs(r, 1624, 856, 108, "nbl:100", "nrl:100");
        }
    }
}
