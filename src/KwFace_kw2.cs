using System;
using System.Collections.Generic;

namespace HamRadioLink
{
    // Faces avant des Kenwood TS-990S, TS-2000 / TS-B2000, TS-870S et TS-570 : rangées comme les vrais postes (écran, accord, VFO / RIT, mode, émission, réception, DSP...).
    // Sources : manuels d'utilisation (TS-990S p. 2-1 à 2-8 et photos, TS-2000 p. 18 à 21 et photo, TS-870S p. 11 « Front panel », TS-570 « Front panel ») et manuels de commandes CAT (Manuels-CAT).
    // Chaque touche ajoutée cite sa commande dans son Hint ; tout ce qui n'a pas de commande CAT (jacks, PF, DISP, MENU interne, clavier numérique...) n'est pas représenté.
    public static partial class Radios
    {
        // ---------------------------------------------------------------------------------------------------- outils communs
        static void K2Pos(RadioDef r, string id, int x, int y, int w, int h) { Ctl c = r.Find(id); if (c == null) return; c.X = x; c.Y = y; c.W = w; c.H = h; }
        // une ligne d'éléments « id:largeur:hauteur » posés de gauche à droite à partir de x, sur la ligne y ; renvoie le bas de la ligne (0 si rien)
        static int K2Line(RadioDef r, int x, int y, int gap, string spec)
        {
            int bottom = 0;
            foreach (string s in spec.Split(','))
            {
                string[] p = s.Split(':'); Ctl c = r.Find(p[0]); if (c == null) continue;
                c.X = x; c.Y = y; c.W = int.Parse(p[1]); c.H = int.Parse(p[2]); x += c.W + gap; bottom = Math.Max(bottom, y + c.H); c.Hidden = false;
            }
            return bottom;
        }
        static void K2Frames(RadioDef r, params string[] spec)   // « id|titre|x|y|w|h » : remplace tous les cadres et les place en premier (dessinés sous les touches)
        {
            r.C.RemoveAll(delegate(Ctl c) { return c.K == Kind.Frame; });
            List<Ctl> fl = new List<Ctl>();
            foreach (string s in spec) { string[] p = s.Split('|'); Ctl f = new Ctl(); f.K = Kind.Frame; f.Id = p[0]; f.Label = p[1]; f.Local = true; f.X = int.Parse(p[2]); f.Y = int.Parse(p[3]); f.W = int.Parse(p[4]); f.H = int.Parse(p[5]); fl.Add(f); }
            r.C.InsertRange(0, fl);
        }
        static Ctl K2Tog(RadioDef r, string id, string label, string set, string read, string parse, string on, string off, string hint)
        { if (r.Find(id) != null) return r.Find(id); Ctl c = new Bld(r).Tog(id, label, 0, 0, 104, 40, set, read, parse, on, off); c.Hint = hint; return c; }
        static Ctl K2Act(RadioDef r, string id, string label, string set, string hint)
        { if (r.Find(id) != null) return r.Find(id); Ctl c = new Bld(r).Act(id, label, 0, 0, 104, 40, set); c.Hint = hint; return c; }
        static Ctl K2Cho(RadioDef r, string id, string label, string items, string set, string read, string parse, string hint)
        { if (r.Find(id) != null) return r.Find(id); Ctl c = new Bld(r).Cho(id, label, 0, 0, 136, 60, items, set, read, parse); c.Hint = hint; return c; }
        static Ctl K2Knob(RadioDef r, string id, string label, int min, int max, int step, string set, string read, string parse, string hint)
        { if (r.Find(id) != null) return r.Find(id); Ctl c = new Bld(r).Knob(id, label, 0, 0, 90, 110, min, max, set, read, parse, "raw"); c.Step = step; c.Hint = hint; return c; }
        static Ctl K2Meter(RadioDef r, string id, string label, int max, string read, string parse, string hint)
        { if (r.Find(id) != null) return r.Find(id); Ctl c = new Bld(r).Meter(id, label, 0, 0, 320, 34, max, read, parse, "s", false); c.Hint = hint; return c; }

        // En-tête commun : écran (VFO A / B, vumètres), accord (molette) ; renvoie rien. meters = ids à gauche (sous la fréquence) et à droite.
        static void K2Screen(RadioDef r, string left, string right)
        {
            K2Pos(r, "fa", 240, 150, 500, 140); K2Pos(r, "fb", 750, 150, 300, 140);
            int y = 300; foreach (string id in left.Split(',')) { Ctl c = r.Find(id); if (c == null) continue; c.X = 240; c.Y = y; c.W = 480; c.H = 34; c.Hidden = false; y += 38; }
            y = 300; foreach (string id in right.Split(',')) { Ctl c = r.Find(id); if (c == null) continue; c.X = 730; c.Y = y; c.W = 320; c.H = 34; c.Hidden = false; y += 38; }
            K2Pos(r, "l_busy", 730, 430, 110, 26); K2Pos(r, "l_tx", 850, 430, 110, 26);
            K2Pos(r, "dial", 1086, 152, 270, 270); K2Pos(r, "step", 1086, 428, 270, 44);
        }
        // cases de 104 x 40 sur quatre colonnes dans un cadre : rows = lignes « id,id,id,id » séparées par « / » ; un id peut porter une largeur « id:224 »
        static void K2Grid(RadioDef r, int x0, int y0, int pitchX, string rows)
        {
            int y = y0;
            foreach (string row in rows.Split('/'))
            {
                int x = x0;
                foreach (string s in row.Split(','))
                {
                    string[] p = s.Split(':'); Ctl c = r.Find(p[0]); int w = p.Length > 1 ? int.Parse(p[1]) : 108; if (c == null) { continue; }
                    c.X = x; c.Y = y; c.W = w; c.H = 40; c.Hidden = false; x += w + (pitchX - 108);
                }
                y += 48;
            }
        }

        // ---------------------------------------------------------------------------------------------------- TS-990S
        // Face réelle : colonne de gauche (POWER, SEND, AT/TUNE, VOX, PROC), grand écran + sous-écran, rangée de potentiomètres (MIC / VOX GAIN, PWR / CAR, KEY SPEED / DELAY, CW PITCH / MONITOR),
        // touches de mode (LSB/USB, CW, FSK/PSK, FM/AM, DATA), molette, RIT/XIT, puis deux colonnes de réglages RÉCEPTION PRINCIPALE (à gauche) et SOUS-RÉCEPTEUR (à droite) : NB1/NB2, NR1/NR2, NOTCH, BEF, BC, APF, AGC, FIL, AF/RF/SQL, MUTE, FINE, LOCK.
        static void KwFace_ts990(RadioDef r)
        {
            string man = "manuel de commandes TS-990S (PC Control Command), commande ";
            // ---- éléments ajoutés (chacun avec sa commande du manuel CAT)
            K2Knob(r, "rl1", "NR1 NIV.", 1, 10, 1, "RL10{v:2};", "RL10;", @"^RL10(?<v>\d\d);$", "RL1 P1 = 0 (principal) : niveau de NR1, 01 à 10 (" + man + "RL1).");
            K2Cho(r, "bc", "BEAT CANCEL", "OFF=0,BC 1=1,BC 2=2", "BC0{v};", "BC0;", @"^BC0(?<v>[0-2]);$", "BC P1 = 0 (principal) : 0 coupé, 1 BC1, 2 BC2 (" + man + "BC).");
            K2Cho(r, "fil", "FILTRE FI", "A=0,B=1,C=2", "FL00{v};", "FL00;", @"^FL00(?<v>[0-2]);$", "FL0 P1 = 0 (principal), P2 : 0 = A, 1 = B, 2 = C (touche FIL/SEL) (" + man + "FL0).");
            K2Tog(r, "nb2", "NB 2", "NB20{v};", "NB20;", @"^NB20(?<v>[01]);$", "1", "0", "NB2 P1 = 0 (principal) : Noise Blanker 2 (" + man + "NB2).");
            K2Tog(r, "apf", "APF", "AP00{v};", "AP00;", @"^AP00(?<v>[12]);$", "2", "1", "AP0 P1 = 0 (principal), P2 : 1 = APF coupé, 2 = APF actif (" + man + "AP0).");
            K2Tog(r, "ca", "CW T.", "CA0{v};", "CA0;", @"^CA0(?<v>[01]);$", "1", "0", "CA P1 = 0 (principal) : accord automatique sur la note CW (touche CW T.) (" + man + "CA).");
            K2Tog(r, "trk", "TRACKING", "TR{v};", "TR;", @"^TR(?<v>[01]);$", "1", "0", "TR : suivi de fréquence entre les deux bandes (touche TRACKING) (" + man + "TR).");
            K2Tog(r, "xvtr", "XVTR", "XV{v};", "XV;", @"^XV(?<v>[01]);$", "1", "0", "XV : transverter actif (touche XVTR) (" + man + "XV).");
            K2Cho(r, "mv", "MÉMOIRE / VFO", "VFO=0,MÉM=1,DUAL=2", "MV0{v};", "MV0;", @"^MV0(?<v>[0-2]);$", "MV P1 = 0 (principal) : 0 VFO, 1 canal mémoire, 2 double canal mémoire (touche M/V) (" + man + "MV).");
            K2Knob(r, "cg", "PORTEUSE (CAR)", 0, 255, 1, "CG{v:3};", "CG;", @"^CG(?<v>\d{3});$", "CG : niveau de la porteuse CW / FSK / PSK / AM, 000 à 255 (potentiomètre CAR) (" + man + "CG).");
            K2Knob(r, "sd", "DELAY (BK-IN)", 50, 1000, 50, "SD{v:4};", "SD;", @"^SD(?<v>\d{4});$", "SD : délai du break-in, 0050 à 1000 ms par pas de 50 (potentiomètre DELAY) (" + man + "SD).");
            K2Knob(r, "pt", "CW PITCH", 0, 80, 1, "PT{v:3};", "PT;", @"^PT(?<v>\d{3});$", "PT : 000 à 080 = 300 à 1100 Hz par pas de 10 Hz (potentiomètre CW PITCH) (" + man + "PT).");
            K2Tog(r, "sb_fine", "FINE (S)", "FS1{v};", "FS1;", @"^FS1(?<v>[01]);$", "1", "0", "FS P1 = 1 (sous-bande) : réglage fin (" + man + "FS).");
            K2Tog(r, "sb_mute", "MUTE (S)", "MU1{v};", "MU1;", @"^MU1(?<v>[01]);$", "1", "0", "MU P1 = 1 (sous-bande) : coupure du son (" + man + "MU).");
            K2Tog(r, "sb_nb1", "NB 1 (S)", "NB11{v};", "NB11;", @"^NB11(?<v>[01]);$", "1", "0", "NB1 P1 = 1 (sous-bande) (" + man + "NB1).");
            K2Tog(r, "sb_nb2", "NB 2 (S)", "NB21{v};", "NB21;", @"^NB21(?<v>[01]);$", "1", "0", "NB2 P1 = 1 (sous-bande) (" + man + "NB2).");
            K2Tog(r, "sb_apf", "APF (S)", "AP01{v};", "AP01;", @"^AP01(?<v>[12]);$", "2", "1", "AP0 P1 = 1 (sous-bande), P2 : 1 coupé, 2 actif (" + man + "AP0).");
            K2Tog(r, "sb_cw", "CW T. (S)", "CA1{v};", "CA1;", @"^CA1(?<v>[01]);$", "1", "0", "CA P1 = 1 (sous-bande) (" + man + "CA).");
            K2Knob(r, "sb_af", "AF (S)", 0, 255, 1, "AG1{v:3};", "AG1;", @"^AG1(?<v>\d{3});$", "AG P1 = 1 (sous-bande) : 000 à 255 (" + man + "AG).").Fmt = "pct";
            K2Knob(r, "sb_rf", "RF (S)", 0, 255, 1, "RG1{v:3};", "RG1;", @"^RG1(?<v>\d{3});$", "RG P1 = 1 (sous-bande) : 000 à 255 (" + man + "RG).").Fmt = "pct";
            K2Knob(r, "sb_sql", "SQL (S)", 0, 255, 1, "SQ1{v:3};", "SQ1;", @"^SQ1(?<v>\d{3});$", "SQ P1 = 1 (sous-bande) : 000 à 255 (" + man + "SQ).").Fmt = "pct";
            K2Knob(r, "sb_nbl", "NB niv. (S)", 1, 10, 1, "NL11{v:3};", "NL11;", @"^NL11(?<v>\d{3});$", "NL1 P1 = 1 (sous-bande) : 001 à 010 (" + man + "NL1).");
            K2Knob(r, "sb_rl1", "NR1 NIV. (S)", 1, 10, 1, "RL11{v:2};", "RL11;", @"^RL11(?<v>\d\d);$", "RL1 P1 = 1 (sous-bande) : 01 à 10 (" + man + "RL1).");
            K2Cho(r, "sb_agc", "AGC (S)", "OFF=0,SLOW=1,MID=2,FAST=3", "GC1{v};", "GC1;", @"^GC1(?<v>[0-3]);$", "GC P1 = 1 (sous-bande) (" + man + "GC).");
            K2Cho(r, "sb_nr", "NR (S)", "OFF=0,NR 1=1,NR 2=2", "NR1{v};", "NR1;", @"^NR1(?<v>[0-2]);$", "NR P1 = 1 (sous-bande) (" + man + "NR).");
            K2Cho(r, "sb_notch", "NOTCH / BEF (S)", "OFF=0,AUTO=1,MANUEL=2,BEF=3", "NT1{v};", "NT1;", @"^NT1(?<v>[0-3]);$", "NT P1 = 1 (sous-bande) (" + man + "NT).");
            K2Cho(r, "sb_bc", "BEAT CANCEL (S)", "OFF=0,BC 1=1,BC 2=2", "BC1{v};", "BC1;", @"^BC1(?<v>[0-2]);$", "BC P1 = 1 (sous-bande) (" + man + "BC).");
            K2Cho(r, "sb_fil", "FILTRE FI (S)", "A=0,B=1,C=2", "FL01{v};", "FL01;", @"^FL01(?<v>[0-2]);$", "FL0 P1 = 1 (sous-bande) (" + man + "FL0).");
            Ctl m1 = r.Find("md1"); if (m1 != null) { m1.Label = "MODE SOUS-RX"; m1.Hint = "OM1 : mode de la sous-bande (" + man + "OM)."; }

            // ---- cadres
            K2Frames(r,
                "f_pwr|ALIMENTATION / ÉMISSION|10|124|206|356", "f_scr|ÉCRAN PRINCIPAL (VFO A) / SOUS-ÉCRAN (VFO B)|226|124|840|356", "f_dial|ACCORD (MOLETTE PRINCIPALE)|1076|124|290|356",
                "f_vfo|RIT / XIT / SPLIT / BANDES|1376|124|474|356", "f_mode|BANDE / MODE|10|486|630|216", "f_tx|ÉMISSION / MICRO (potentiomètres du bas)|10|712|630|263",
                "f_main|RÉCEPTEUR PRINCIPAL (M) : NB / NR / NOTCH / AGC / FILTRE|650|486|600|386", "f_sub|SOUS-RÉCEPTEUR (S) : NB / NR / NOTCH / AGC / FILTRE|1260|486|590|386", "f_tools|OUTILS|650|880|1200|95");
            // ---- colonne gauche
            K2Line(r, 24, 152, 6, "onoff:92:40,poff:84:40"); K2Line(r, 24, 198, 6, "tuner:182:40"); K2Line(r, 24, 244, 6, "ptt:182:96");
            K2Line(r, 24, 348, 6, "vox:88:40,proc:88:40"); K2Line(r, 24, 394, 6, "moni:88:40,txtune:88:40");
            // ---- écran
            K2Screen(r, "sm,swr,idd,vdd", "alc,comp");
            // ---- RIT / XIT / SPLIT
            K2Grid(r, 1390, 152, 116, "rit,xit,clr,trk/rup,rdn,bu,bd/split,ts,a2b,swap/sub,scan,xvtr,presel/txeq,rxeq/bi:224,dvox:224");
            // ---- bande / mode
            K2Line(r, 24, 512, 6, "band:602:52"); K2Line(r, 24, 570, 6, "md0:602:76"); K2Line(r, 24, 654, 6, "mv:602:36");
            // ---- émission
            K2Line(r, 24, 740, 10, "mic:90:110,voxg:90:110,pwr:90:110,cg:90:110,monil:90:110,ks:90:110"); K2Line(r, 24, 858, 10, "sd:90:110,pt:90:110");
            // ---- récepteur principal
            K2Line(r, 664, 514, 12, "af:90:110,rf:90:110,sql:90:110,nbl:90:110,rl1:90:110");
            K2Line(r, 664, 634, 8, "att:136:60,pre:136:60,agc:136:60,nr:136:60"); K2Line(r, 664, 700, 8, "notch:136:60,bc:136:60,fil:136:60");
            K2Line(r, 664, 768, 8, "nb:104:40,nb2:104:40,apf:104:40,ca:104:40,mute:104:40"); K2Line(r, 664, 814, 8, "fine:104:40,lock:104:40");
            // ---- sous-récepteur
            K2Line(r, 1274, 514, 12, "sb_af:90:110,sb_rf:90:110,sb_sql:90:110,sb_nbl:90:110,sb_rl1:90:110");
            K2Line(r, 1274, 634, 8, "sb_agc:136:60,sb_nr:136:60,sb_notch:136:60,sb_bc:136:60"); K2Line(r, 1274, 700, 8, "sb_fil:136:60,md1:200:60");
            K2Line(r, 1274, 768, 8, "sb_nb1:104:40,sb_nb2:104:40,sb_apf:104:40,sb_cw:104:40,sb_mute:104:40"); K2Line(r, 1274, 814, 8, "sb_fine:104:40");
            r.Notes.Add("TS-990S : face refaite comme le vrai poste (colonne POWER / SEND / AT, écran principal + sous-écran, accord, RIT / XIT, rangée de potentiomètres du bas, réglages du récepteur principal et du sous-récepteur) d'après le manuel d'utilisation p. 2-1 à 2-8 ; commandes du manuel PC Control Command, non essayées sur le poste");
        }

        // ---------------------------------------------------------------------------------------------------- TS-2000 / TS-B2000
        // Face réelle : colonne de gauche (POWER, ATT, PRE, VOX, PROC, SEND, AT / ANT1/2, N.R. / A.N. / B.C.), potentiomètres HI/SHIFT et LO/WIDTH, clavier / touches de fonction,
        // modes (LSB/USB/AUTO, CW/FSK/REV, FM/AM/NAR), molette, MAIN / SUB, MENU, TF-SET, CALL, A/B, A=B, SPLIT, M/S, REV, TRACE, VFO/CH, mémoires, RIT / XIT / CLEAR / CW TUNE, RF GAIN, AF / SQL principal et sous-récepteur.
        static void KwFace_ts2000(RadioDef r)
        {
            string man = "manuel de commandes TS-2000 (PC Command), commande ";
            K2Knob(r, "af_s", "AF (SUB)", 0, 255, 1, "AG1{v:3};", "AG1;", @"^AG1(?<v>\d{3});$", "AG P1 = 1 : gain BF du sous-récepteur, 000 à 255 (potentiomètre AF SUB) (" + man + "AG).").Fmt = "pct";
            K2Knob(r, "sql_s", "SQL (SUB)", 0, 255, 1, "SQ1{v:3};", "SQ1;", @"^SQ1(?<v>\d{3});$", "SQ P1 = 1 : squelch du sous-récepteur, 000 à 255 (potentiomètre SQL SUB) (" + man + "SQ).").Fmt = "pct";
            K2Cho(r, "os", "SHIFT FM", "OFF=0,+=1,-=2", "OS{v};", "OS;", @"^OS(?<v>[0-3]);$", "OS P1 : 0 simplex, 1 +, 2 -, 3 = (touche 0 / SHIFT-OFFSET) ; FM seulement, split coupé (" + man + "OS).");
            K2Knob(r, "tn", "TONE N°", 1, 39, 1, "TN{v:2};", "TN;", @"^TN(?<v>\d\d);$", "TN : numéro de la fréquence de tonalité FM, 01 à 39 (touche 4 / TONE-SEL, tableau p. 35 du manuel) (" + man + "TN).");
            K2Knob(r, "cn", "CTCSS N°", 1, 38, 1, "CN{v:2};", "CN;", @"^CN(?<v>\d\d);$", "CN : numéro de la fréquence CTCSS, 01 à 38 (touche 6 / CTCSS-SEL, tableau p. 35 du manuel) (" + man + "CN).");
            K2Cho(r, "ctrl", "CTRL / TX", "MAIN=00,SUB=11", "DC{v};", "DC;", @"^DC(?<v>[01][01]);$", "DC P1 P2 : bande d'émission et bande de commande, 00 = MAIN, 11 = SUB (touches MAIN / SUB, CTRL) (" + man + "DC).");
            K2Act(r, "qmin", "Q-M.IN", "QI;", "QI; : écrit le réglage dans la mémoire rapide (touche M.IN de QUICK MEMO) (" + man + "QI).");
            K2Frames(r,
                "f_pwr|ALIMENTATION / ÉMISSION|10|124|206|356", "f_scr|ÉCRAN (MAIN : VFO A / SUB : VFO B)|226|124|840|356", "f_dial|ACCORD (MOLETTE)|1076|124|290|356",
                "f_vfo|RIT / XIT / VFO / SUB|1376|124|474|356", "f_mode|BANDE / MODE|10|486|630|216", "f_tx|ÉMISSION / MICRO|10|712|630|263",
                "f_rx|RÉCEPTION (AF / RF / SQL) ET FM|650|486|600|386", "f_dsp|DSP : NR / NB / NOTCH / BC / FILTRES|1260|486|590|386", "f_tools|OUTILS|650|880|1200|95");
            K2Line(r, 24, 152, 6, "onoff:92:40,poff:84:40"); K2Line(r, 24, 198, 6, "tuner:182:40"); K2Line(r, 24, 244, 6, "ant:182:40"); K2Line(r, 24, 290, 6, "ptt:182:90");
            K2Line(r, 24, 388, 6, "vox:88:40,proc:88:40"); K2Line(r, 24, 434, 6, "lock:88:40,fine:88:40");
            K2Screen(r, "sm,swr", "comp,alc");
            K2Grid(r, 1390, 152, 116, "rit,xit,clr,ca/rup,rdn,bu,bd/fr:224,ft:224/ts,a2b,sub,ctrl/scan,alt,amode,qmin");
            K2Line(r, 24, 512, 6, "band:602:52"); K2Line(r, 24, 570, 6, "md0:602:120");
            K2Line(r, 24, 740, 10, "mic:90:110,pwr:90:110,carrier:90:110,monil:90:110,voxg:90:110,ks:90:110"); K2Line(r, 24, 858, 10, "vd:90:110");
            K2Line(r, 664, 514, 8, "af:90:110,rf:90:110,sql:90:110,af_s:90:110,sql_s:90:110,agc:90:110");
            K2Line(r, 664, 634, 8, "att:136:60,pre:136:60,os:136:60"); K2Line(r, 664, 700, 8, "tone:104:40,ctcss:104:40,dcs:104:40"); K2Line(r, 664, 748, 12, "tn:90:110,cn:90:110");
            K2Line(r, 1274, 514, 12, "sh:90:110,sl:90:110,nbl:90:110,nrl:90:110,ntl:90:110");
            K2Line(r, 1274, 634, 8, "nr:136:60,bc:136:60"); K2Line(r, 1274, 700, 8, "nb:104:40,nt:104:40");
            r.Notes.Add("TS-2000 / TS-B2000 : face refaite comme le vrai poste (photo p. 18 du manuel : colonne ATT / PRE / VOX / PROC / SEND / AT, DSP N.R. / A.N. / B.C., modes, MAIN / SUB, RIT / XIT, potentiomètres AF / SQL / RF principal et sous-récepteur) ; commandes du manuel PC Command, non essayées sur le poste");
        }

        // ---------------------------------------------------------------------------------------------------- TS-870S
        // Face réelle (manuel p. 11) : POWER, ATT, ANT, VOX, AT TUNE, SEND, METER, PROC, MONI, potentiomètres AGC / KEY SPEED, CAR / DELAY, PROC / MONI, MIC / PWR, touches mémoires et CH 1 à 4, molette,
        // modes (LSB/USB, CW, FSK, FM/AM), A/B, A=B, MENU, RX / TX (A, B, M.CH), bloc DSP (AUTO NOTCH, BEAT CANCEL, NR, TX EQ), RIT / XIT / CLEAR / NB, RIT/XIT, AF / RF, NB / SQL.
        static void KwFace_ts870(RadioDef r)
        {
            K2Frames(r,
                "f_pwr|ALIMENTATION / ÉMISSION|10|124|206|356", "f_scr|ÉCRAN|226|124|840|356", "f_dial|ACCORD (MOLETTE)|1076|124|290|356",
                "f_vfo|VFO / RIT / XIT|1376|124|474|356", "f_mode|BANDE / MODE|10|486|630|216", "f_tx|ÉMISSION / MICRO|10|712|630|263",
                "f_rx|RÉCEPTION|650|486|600|300", "f_dsp|DSP : AUTO NOTCH / BEAT CANCEL / NR / EQ|1260|486|590|300", "f_tools|OUTILS|650|880|1200|95");
            K2Line(r, 24, 152, 6, "onoff:92:40,poff:84:40"); K2Line(r, 24, 198, 6, "vox:88:40,lock:88:40"); K2Line(r, 24, 244, 6, "ptt:182:110"); K2Line(r, 24, 362, 6, "fine:88:40");
            K2Screen(r, "sm,swr", "comp,alc");
            K2Grid(r, 1390, 152, 116, "fr:224,ft:224/rit,xit,clr,scan/rup,rdn");
            K2Line(r, 24, 512, 6, "band:602:52"); K2Line(r, 24, 570, 6, "md0:602:120");
            K2Line(r, 24, 740, 10, "mic:90:110,pwr:90:110,cg:90:110,ks:90:110,vd:90:110,monil:90:110"); K2Line(r, 24, 858, 8, "proc:104:40,moni:104:40,eq:104:40");
            K2Line(r, 664, 514, 12, "af:90:110,rf:90:110,sql:90:110,agc:90:110,nbl:90:110"); K2Line(r, 664, 634, 8, "att:136:60,nb:104:40");
            K2Line(r, 1274, 514, 8, "nr:136:60,bc:136:60,nt:104:40");
            r.Notes.Add("TS-870S : face refaite comme le vrai poste (manuel p. 11 : colonne POWER / VOX / SEND, potentiomètres du bas, molette, modes, bloc DSP, RIT / XIT, AF / RF / SQL) ; commandes de l'annexe du manuel, non essayées sur le poste");
        }

        // ---------------------------------------------------------------------------------------------------- TS-570
        static void KwFace_ts570(RadioDef r)
        {
            K2Frames(r,
                "f_pwr|ALIMENTATION / ÉMISSION|10|124|206|356", "f_scr|ÉCRAN|226|124|840|356", "f_dial|ACCORD (MOLETTE)|1076|124|290|356",
                "f_vfo|VFO / RIT / XIT|1376|124|474|356", "f_mode|BANDE / MODE|10|486|630|216", "f_tx|ÉMISSION / MICRO|10|712|630|263",
                "f_rx|RÉCEPTION|650|486|600|300", "f_dsp|DSP : NR / BEAT CANCEL / NB|1260|486|590|300", "f_tools|OUTILS|650|880|1200|95");
            K2Line(r, 24, 152, 6, "onoff:92:40,poff:84:40"); K2Line(r, 24, 198, 6, "ptt:182:110"); K2Line(r, 24, 316, 6, "fine:88:40");
            K2Screen(r, "sm,swr", "comp,alc");
            K2Grid(r, 1390, 152, 116, "fr:224,ft:224/rit,xit,clr,scan/rup,rdn,ca:224/ctcss");
            K2Line(r, 24, 512, 6, "band:602:52"); K2Line(r, 24, 570, 6, "md0:602:120");
            K2Line(r, 24, 740, 10, "mic:90:110,pwr:90:110,ks:90:110"); K2Line(r, 24, 858, 8, "proc:104:40");
            K2Line(r, 664, 514, 12, "af:90:110,rf:90:110,sql:90:110"); K2Line(r, 664, 634, 8, "att:136:60,pre:136:60,nb:104:40");
            K2Line(r, 1274, 514, 8, "nr:136:60,bc:136:60");
            r.Notes.Add("TS-570 : face refaite comme le vrai poste (colonne POWER / SEND, écran, molette, RIT / XIT, AF / RF / SQL, DSP NR / BC) ; commandes de l'annexe du manuel, non essayées sur le poste");
        }
    }
}
