using System;
using System.Collections.Generic;

namespace HamRadioLink
{
    // Faces avant propres aux postes Yaesu FT-891, FT-991A, FT-710, FT-950 et FT-450D (groupe ya1).
    public static partial class Radios
    {
        // ---------------------------------------------------------------------------------------------------- outils communs
        static Ctl Y1Ct(RadioDef r, CatalogSim cs, int x, int y, int w)
        {
            // CTCSS / DCS : CT (CT0 P2), CN00 (n° de tonalité), CN01 (n° de code DCS) : catalogues des manuels CAT (FM)
            if (r.Find("ctcss") != null) { K2Pos(r, "ctcss", x, y, w, 56); K2Pos(r, "ctone", x, y + 62, w, 56); K2Pos(r, "dcsc", x, y + 124, w, 56); return r.Find("ctcss"); }
            if (!cs.Valid("CT00;") || !cs.Valid("CN00000;")) return null;
            System.Text.StringBuilder t1 = new System.Text.StringBuilder(), t2 = new System.Text.StringBuilder(); int i = 0;
            foreach (string s in Y1_TONES.Split(' ')) t1.Append(i > 0 ? "," : "").Append(s).Append(" Hz=").Append((i++).ToString("000"));
            i = 0; foreach (string s in Y1_DCS.Split(' ')) t2.Append(i > 0 ? "," : "").Append("DCS ").Append(s).Append("=").Append((i++).ToString("000"));
            Bld b = new Bld(r); Ctl c;
            c = b.Cho("ctcss", "CTCSS / DCS", x, y, w, 56, "ARRÊT=0,CTCSS ENC/DEC=1,CTCSS ENC=2,DCS ENC/DEC=3,DCS ENC=4", "CT0{v};", "CT0;", @"^CT0(?<v>[0-4]);$"); c.Hint = "CT P1 P2 : sous-porteuse CTCSS ou code DCS (FM). ENC = émission seule, ENC/DEC = émission et squelch (manuel CAT du poste, commande CT).";
            c = b.Cho("ctone", "FRÉQ. CTCSS", x, y + 62, w, 56, t1.ToString(), "CN00{v};", "CN00;", @"^CN00(?<v>\d{3});$"); c.Hint = "CN P2 = 0 : numéro de la fréquence CTCSS, 67,0 à 254,1 Hz (manuel CAT du poste, commande CN).";
            c = b.Cho("dcsc", "CODE DCS", x, y + 124, w, 56, t2.ToString(), "CN01{v};", "CN01;", @"^CN01(?<v>\d{3});$"); c.Hint = "CN P2 = 1 : numéro du code DCS, 023 à 754 (manuel CAT du poste, commande CN).";
            return c;
        }
        static void Y1Fix(RadioDef r) { foreach (Ctl c in r.C) { c.DX = c.X; c.DY = c.Y; c.DW = c.W; c.DH = c.H; } }
        // contrôle : éléments qui se chevauchent (noté dans les notes du poste pour le dump)
        static void Y1Check(RadioDef r, string name)
        {
            List<string> bad = new List<string>();
            foreach (Ctl a in r.C)
            {
                if (a.Id == "ft8" || a.K == Kind.Frame || a.Hidden || a.K == Kind.Meter || a.K == Kind.Led || a.K == Kind.Gauge) continue;
                foreach (Ctl b in r.C)
                {
                    if (b == a || b.Id == "ft8" || b.K == Kind.Frame || b.Hidden || b.K == Kind.Meter || b.K == Kind.Led || b.K == Kind.Gauge || string.CompareOrdinal(a.Id, b.Id) > 0) continue;
                    if (a.X < b.X + b.W && a.X + a.W > b.X && a.Y < b.Y + b.H && a.Y + a.H > b.Y) bad.Add(a.Id + "/" + b.Id);
                }
            }
            if (bad.Count > 0) r.Notes.Add("YFACE-CHEVAUCHE " + name + " : " + string.Join(" ", bad.ToArray()));
        }

        // Disposition commune « face de poste de bureau à écran » : barre de touches en haut, écran + molette, potentiomètres, réception, émission, antiparasites / FM,
        // colonne de droite (mémoires, bande / mode, DSP, CW / voix, outils). Chaque poste fournit sa barre de touches et ses rangées d'après sa vraie face avant.
        static void Y1Std(RadioDef r, CatalogSim cs, string topTitle, string topSpec, string mem1, string mem2, string dspKnobs, string dspTog, string lvl, string rcv, string tx1, string tx2, string note, Action<RadioDef> more)
        {
            K2Frames(r,
                "f_top|" + topTitle + "|10|124|1250|84", "f_scr|ÉCRAN (VFO A / VFO B / S-MÈTRE)|10|216|1000|322", "f_dial|VFO|1010|216|250|322",
                "f_lvl|POTENTIOMÈTRES : AF / RF / SQL ET RÉGLAGES MIC / PWR / PROC / MONI / VOX|10|548|810|140", "f_rcv|RÉCEPTION : ATT / IPO / AGC / NAR|830|548|430|140",
                "f_tx|ÉMISSION|10|696|560|284", "f_nb|ANTIPARASITES (NB / DNR / DNF) ET FM (CTCSS / DCS)|580|696|680|284",
                "f_mem|MÉMOIRES / SPLIT / BALAYAGE|1270|124|580|126", "f_mode|BANDE / MODE|1270|256|580|154", "f_dsp|DSP : SHIFT / WIDTH / CONTOUR / NOTCH / CLAR|1270|416|580|178",
                "f_cw|CW / MESSAGES VOCAUX|1270|600|580|190", "f_tools|OUTILS|1270|796|580|184");
            K2Line(r, 24, 152, 6, topSpec);
            K2Pos(r, "fa", 24, 244, 600, 134); K2Pos(r, "fb", 634, 244, 360, 134);
            K2Pos(r, "bigmeter", 24, 386, 480, 148); K2Pos(r, "sm", 24, 386, 480, 34); K2Pos(r, "po", 24, 424, 480, 34); K2Pos(r, "swr", 24, 462, 480, 34); K2Pos(r, "vdd", 24, 500, 480, 34);
            K2Pos(r, "alc", 516, 386, 478, 34); K2Pos(r, "comp", 516, 424, 478, 34); K2Pos(r, "idd", 516, 462, 478, 34);
            K2Pos(r, "l_busy", 516, 502, 110, 26); K2Pos(r, "l_tx", 634, 502, 110, 26); K2Pos(r, "l_mem", 752, 502, 110, 26); K2Pos(r, "l_split", 870, 502, 110, 26);
            K2Pos(r, "dial", 1025, 244, 220, 220); K2Pos(r, "step", 1025, 472, 220, 56);
            K2Line(r, 24, 576, 6, lvl); K2Line(r, 842, 580, 6, rcv);
            K2Line(r, 24, 724, 6, "ptt:176:92"); K2Line(r, 206, 724, 6, tx1); K2Line(r, 206, 772, 6, tx2); K2Line(r, 24, 826, 6, "meq:112:44");
            K2Line(r, 594, 724, 6, "nb:100:44,dnr:100:44,dnf:100:44"); K2Line(r, 594, 774, 6, "nbl:100:100,dnrl:100:100");
            Y1Ct(r, cs, 930, 724, 320); K2Pos(r, "os", 930, 910, 320, 56); K2Pos(r, "meter", 150, 826, 190, 56); K2Pos(r, "dtg", 350, 826, 94, 80);
            K2Line(r, 1284, 152, 6, mem1); K2Line(r, 1284, 198, 6, mem2);
            K2Pos(r, "band", 1284, 280, 556, 44); K2Pos(r, "md0", 1284, 328, 556, 76);
            K2Line(r, 1284, 444, 4, dspKnobs); K2Line(r, 1284, 546, 6, dspTog);
            K2Pos(r, "kr", 1284, 628, 104, 40); K2Pos(r, "bi", 1284, 672, 104, 40); K2Line(r, 1396, 628, 6, "ks:82:84,kp:82:84,vd:82:84,sd:82:84");
            K2Line(r, 1284, 718, 6, "ky1:70:34,ky2:70:34,ky3:70:34,ky4:70:34,ky5:70:34"); K2Line(r, 1284, 756, 6, "pb1:70:34,pb2:70:34,pb3:70:34,pb4:70:34,pb5:70:34,pb0:70:34");
            Ctl m0 = r.Find("md0"), f8 = r.Find("ft8");   // touche FT8/FT4 : case libre de la grille des modes (nombre de modes impair)
            if (m0 != null && f8 != null) { int n = m0.ItemList.Length, cols = (n + 1) / 2; float cw = (m0.W - 4 * (cols - 1)) / (float)cols, ch = (m0.H - 4) / 2f; f8.X = m0.X + (int)((n % cols) * (cw + 4)); f8.Y = m0.Y + (int)((n / cols) * (ch + 4)); f8.W = (int)cw; f8.H = (int)ch; }
            if (more != null) more(r);
            Y1Fix(r); Y1Check(r, r.Key); r.Notes.Add(note);
        }

        // ---------------------------------------------------------------------------------------------------- FT-891
        // Face réelle (manuel d'utilisation FT-891 p. 17 à 21 + photo) : barre du haut QMB, M>V, V>M, V/M, A/B, BAND (MODE), FAST, PWR/LOCK ; écran (A / mode / fréquence, IPO, NB, vumètre, VFO B,
        // touches écran SFT SCP NB CLA) ; à gauche AF et RF/SQL, MULTI ; en bas F, A, B, C, CLAR ; molette à droite.
        static void YFace_ft891(RadioDef r, CatalogSim cs)
        {
            Y1Std(r, cs, "BARRE DU HAUT : PWR/LOCK, FAST, QMB, M>V, V>M, V/M, A/B, BAND",
                "onoff:64:44,poff:56:44,lock:74:44,fine:74:44,qmb:88:44,qmbs:88:44,m2v:88:44,v2m:88:44,vm:88:44,swap:88:44,a2b:88:44,b2a:88:44,bd:88:44,bu:88:44",
                "split:104:40,txw:104:40,qs:104:40,zin:104:40,cs:104:40", "mchd:104:40,mchu:104:40,scanu:104:40,scand:104:40,scans:104:40",
                "shift:88:96,width:88:96,notchf:88:96,contf:88:96,apff:88:96,clar:88:96", "notch:104:40,cont:104:40,apf:104:40,clarrx:104:40,clr:104:40",
                "af:92:96,rf:92:96,sql:92:96,mic:92:96,pwr:92:96,procl:92:96,monil:92:96,voxg:92:96", "att:96:76,ipo:96:76,agc:120:76,narrow:80:76",
                "tuner:112:42,tunego:112:42,vox:112:42", "mox:112:44,moni:112:44,proc:112:44",
                "FT-891 : face refaite d'après la vraie face avant (manuel d'utilisation p. 17 à 21 : barre QMB / M>V / V>M / V/M / A/B / BAND / FAST / PWR-LOCK, écran, AF et RF/SQL, MULTI, F A B C CLAR, molette) ; CTCSS / DCS ajoutés (CT, CN) ; touches sans commande CAT (F, A, B, C, MULTI) non représentées.", null);
        }

        // ---------------------------------------------------------------------------------------------------- FT-991A (standard)
        // Face réelle (manuel d'utilisation FT-991A p. 20 à 24) : à gauche ON/OFF, KEY, PHONES, MIC, F (M-LIST), MENU, BAND, MODE, MULTI ; écran tactile ; au centre A=B, A/B, RCL/STO, TUNE, C.S, TXW ;
        // molette ; à droite FAST, LOCK, CLAR, V/M, A>M, SPLIT ; potentiomètres CLAR/VFO-B, RF GAIN / SQL, AF GAIN.
        static void YFace_ft991a(RadioDef r, CatalogSim cs)
        {
            Y1Std(r, cs, "TOUCHES : ON/OFF, BAND, A=B, A/B, RCL/STO, TUNE, C.S, TXW, FAST, LOCK, V/M, A>M, SPLIT",
                "onoff:60:44,poff:56:44,bd:74:44,bu:74:44,a2b:74:44,swap:74:44,qmb:74:44,tuner:74:44,cs:74:44,txw:74:44,fine:70:44,lock:70:44,vm:74:44,v2m:74:44,m2v:74:44,qmbs:74:44",
                "split:104:40,qs:104:40,zin:104:40,clr:104:40,b2a:104:40", "mchd:104:40,mchu:104:40,scanu:104:40,scand:104:40,scans:104:40",
                "shift:88:96,width:88:96,notchf:88:96,contf:88:96,apff:88:96,clar:88:96", "notch:104:40,cont:104:40,apf:104:40,clarrx:104:40,clartx:104:40",
                "af:92:96,rf:92:96,sql:92:96,mic:92:96,pwr:92:96,procl:92:96,monil:92:96,voxg:92:96", "att:96:76,ipo:96:76,agc:120:76,narrow:80:76",
                "tunego:112:42,vox:112:42", "mox:112:44,moni:112:44,proc:112:44",
                "FT-991A : face refaite d'après la vraie face avant (manuel d'utilisation p. 20 à 24 : ON/OFF, F, MENU, BAND, MODE, A=B, A/B, RCL/STO, TUNE, C.S, TXW, FAST, LOCK, CLAR, V/M, A>M, SPLIT, CLAR/VFO-B, RF GAIN, AF GAIN) ; bandes 144 / 430 MHz, CTCSS / DCS et DT GAIN conservés ; les écrans tactiles propres au C4FM n'ont pas de commande CAT.", null);
        }

        // ---------------------------------------------------------------------------------------------------- FT-710
        // Face réelle (manuel d'utilisation FT-710 p. 30 à 34 + photo) : à gauche ON/OFF (LOCK), TUNE, VOX/MOX, PHONES, MIC ; écran tactile (S-mètre, VFO-A / VFO-B, mode, SCOPE) ; en haut M>V, V/M, A/B, BAND, QMB ;
        // puis FUNC, DNR, NB, NAR, RF GAIN/SQL ; STEP/MCH (DSP), DSP RESET, FINE/FAST, AF GAIN ; molette MAIN.
        static void YFace_ft710(RadioDef r, CatalogSim cs)
        {
            Y1Std(r, cs, "TOUCHES : ON/OFF-LOCK, TUNE, VOX, M>V, V/M, A/B, BAND, QMB, FINE/FAST",
                "onoff:60:44,poff:56:44,lock:70:44,tuner:70:44,vox:64:44,m2v:84:44,v2m:84:44,vm:70:44,swap:70:44,a2b:70:44,b2a:70:44,bd:74:44,bu:74:44,qmb:70:44,qmbs:80:44,fine:74:44",
                "split:104:40,txw:104:40,vs:104:40,zin:104:40,cs:104:40", "mchd:104:40,mchu:104:40,scanu:104:40,scand:104:40,scans:104:40",
                "shift:88:96,width:88:96,notchf:88:96,contf:88:96,apff:88:96,clar:88:96", "notch:104:40,cont:104:40,apf:104:40,clr:104:40",
                "af:72:96,rf:72:96,sql:72:96,mic:72:96,pwr:72:96,procl:72:96,monil:72:96,voxg:72:96,amc:72:96,avox:72:96", "att:96:76,ipo:96:76,agc:120:76,narrow:80:76",
                "tunego:112:42", "mox:112:44,moni:112:44,proc:112:44",
                "FT-710 : face refaite d'après la vraie face avant (manuel d'utilisation p. 30 à 34 : ON/OFF-LOCK, TUNE, VOX/MOX, M>V, V/M, A/B, BAND, QMB, DNR, NB, NAR, RF GAIN/SQL, AF GAIN, FINE/FAST, STEP/MCH, DSP RESET) ; SCOPE de l'écran en haut de l'écran ; FUNC, DSP RESET et les touches de l'écran tactile sans commande CAT non représentés.",
                delegate(RadioDef q)
                {
                    K2Pos(q, "scopem", 880, 496, 112, 34); Y2Scope(q, cs, "manuel CAT FT-710 2212-B", true, false); K2Pos(q, "scopesp", 1290, 836, 108, 36); K2Pos(q, "scopesd", 1406, 836, 108, 36); K2Pos(q, "scopepk", 1522, 836, 108, 36); K2Pos(q, "scopemk", 1638, 836, 108, 36); K2Pos(q, "scopel", 814, 774, 100, 100); K2Pos(q, "md1", 594, 882, 326, 88); K2Pos(q, "clarrx", 350, 826, 210, 56);
                    Ctl t = q.Find("l_tx"); if (t != null) { K2Pos(q, "l_tx", 516, 502, 110, 26); K2Pos(q, "l_mem", 634, 502, 110, 26); K2Pos(q, "l_split", 752, 502, 110, 26); }
                });
        }

        // ---------------------------------------------------------------------------------------------------- FT-950
        // Face réelle (manuel d'utilisation FT-950 p. 16 à 30 « Front Panel Controls & Switches ») : POWER, ANT 1-2, MOX, VOX, MONI, PROC, TUNE, SPOT, BK-IN, KEYER, AGC, ATT, IPO, R.FLT, NB, NAR, NOTCH, SHIFT, WIDTH, CONT, CLEAR,
        // SELECT, SPLIT, TXW, C.S, MENU, QMB STO / RCL, LOCK, FAST, A>B, A<>B, V/M, M>A, A>M, BAND, MODE (SSB, CW, AM/FM, RTTY/PKT), METER, MIC GAIN, SPEED, MONI, SQL, AF GAIN / RF GAIN, CLAR/VFO-B, MAIN DIAL.
        static void YFace_ft950(RadioDef r, CatalogSim cs)
        {
            Y1Std(r, cs, "TOUCHES : POWER, LOCK, FAST, V/M, A/B, A=B, QMB (STO / RCL), M>A / A>M, C.S, TXW, SPLIT",
                "onoff:64:44,poff:56:44,lock:74:44,fine:74:44,vm:70:44,swap:70:44,a2b:70:44,qmb:70:44,qmbs:76:44,v2m:84:44,m2v:84:44,cs:80:44,txw:70:44,split:80:44",
                "qs:104:40,vs:104:40,clr:104:40,bd:104:40,bu:104:40", "mchd:104:40,mchu:104:40,scanu:104:40,scand:104:40,scans:104:40",
                "shift:88:96,width:88:96,notchf:88:96,clar:88:96", "notch:104:40,cont:104:40,clarrx:104:40,clartx:104:40",
                "af:92:96,rf:92:96,sql:92:96,mic:92:96,pwr:92:96,procl:92:96,monil:92:96,voxg:92:96", "att:74:76,ipo:74:76,agc:90:76,narrow:62:76,rfil:90:76",
                "tuner:112:42,tunego:112:42,vox:112:42", "mox:112:44,moni:112:44,proc:112:44",
                "FT-950 : face refaite d'après la vraie face avant (manuel d'utilisation, « Front Panel Controls & Switches » : POWER, MOX, VOX, MONI, PROC, TUNE, AGC, ATT, IPO, R.FLT, NB, NAR, NOTCH, SHIFT, WIDTH, CONT, CLEAR, SPLIT, TXW, C.S, QMB, LOCK, FAST, A/B, V/M, BAND, MODE, METER, AF / RF GAIN, SQL, MIC GAIN, SPEED, CLAR/VFO-B) ; touches sans commande CAT (SELECT, ANT 1-2, SPOT, MENU interne) non représentées.", null);
        }

        // ---------------------------------------------------------------------------------------------------- FT-450D
        // Face réelle (manuel d'utilisation FT-450 « Front Panel Switches and Knobs ») : ATT/IPO, AGC, NB, DSP, ON/OFF, VOICE/C.S, MW/V/M, HOME/RCL, VOX/STO, STEP/SPLIT, PMS/SCAN, TUNE, F, METER/DIM, BAND, MODE, KEYER, CLAR, A/B, A=B,
        // LOCK, FAST ; potentiomètres SHIFT, DSP/SEL, SQL/RF GAIN, AF GAIN, MAIN DIAL.
        static void YFace_ft450(RadioDef r, CatalogSim cs)
        {
            Y1Std(r, cs, "TOUCHES : ON/OFF, TUNE, LOCK, FAST, A/B, V/M, HOME/RCL, VOX/STO, C.S, STEP/SPLIT, BAND",
                "onoff:64:44,poff:56:44,tuner:76:44,lock:74:44,fine:74:44,swap:76:44,vm:76:44,qmb:76:44,qmbs:76:44,cs:80:44,split:80:44,txw:70:44,bd:76:44,bu:76:44",
                "qs:104:40,vs:104:40,clr:104:40,clarrx:104:40,mchd:104:40", "mchu:104:40,scanu:104:40,scand:104:40,scans:104:40",
                "width:88:96,notchf:88:96,clar:88:96", "notch:104:40,cont:104:40",
                "af:92:96,rf:92:96,sql:92:96,mic:92:96,pwr:92:96,voxg:92:96", "att:96:76,ipo:96:76,agc:120:76,narrow:80:76",
                "tunego:112:42,vox:112:42", "moni:112:44",
                "FT-450D : face refaite d'après la vraie face avant (manuel d'utilisation FT-450, « Front Panel Switches and Knobs » : ATT/IPO, AGC, NB, DSP, ON/OFF, VOICE/C.S, MW/V/M, HOME/RCL, VOX/STO, STEP/SPLIT, PMS/SCAN, TUNE, METER/DIM, BAND, MODE, KEYER, CLAR, A/B, LOCK, FAST, SHIFT, DSP/SEL, SQL/RF GAIN, AF GAIN) ; la touche F, DSP/SEL et les doubles fonctions sans commande CAT ne sont pas représentées.", null);
        }
    }
}
