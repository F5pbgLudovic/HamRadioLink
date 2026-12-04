using System;
using System.Collections.Generic;
using System.Reflection;

namespace HamRadioLink
{
    // Faces avant des postes Yaesu récents refaites comme les vrais postes (groupe ya2) : FTdx101D/MP, FTdx3000, FTdx1200, FTdx9000, FTX-1, FTdx5000 (compléments).
    // Chaque méthode repositionne les éléments existants (ids conservés), ajoute cadres et touches dont la commande est dans le catalogue CAT du poste (Hint = source), puis range le tout.
    public static partial class Radios
    {
        // ---------------------------------------------------------------------------------------------------- outils communs
        static Ctl Y2Copy(Ctl s)
        {
            Ctl c = new Ctl();
            foreach (FieldInfo f in typeof(Ctl).GetFields(BindingFlags.Public | BindingFlags.Instance)) f.SetValue(c, f.GetValue(s));
            return c;
        }
        // copie d'un élément du récepteur principal vers le sous-récepteur : « code0 » devient « code1 » (P1 = 0 principal / 1 sous) dans Set, Read et Parse ; refusée si une commande n'est pas dans le catalogue
        static Ctl Y2Sub(RadioDef r, CatalogSim cs, string src, string id, string label, string code, string hint)
        {
            Ctl s = r.Find(src); if (s == null) return null; Ctl o = r.Find(id); if (o != null) return o;
            Ctl c = Y2Copy(s); c.Id = id; c.Label = c.DLabel = label; string a = code + "0", b = code + "1";
            c.Set = c.Set.Replace(a, b); c.Read = c.Read.Replace(a, b); c.Parse = c.Parse.Replace(a, b); c.Hint = hint; c.Hidden = false;
            if (!Conforms(cs, c)) { r.Notes.Add(id + " (" + label + ") : commande " + code + "1 absente du catalogue, élément non ajouté"); return null; }
            r.C.Add(c); return c;
        }
        static Ctl Y2Tog(RadioDef r, CatalogSim cs, string id, string label, string set, string read, string parse, string on, string off, string hint)
        {
            Ctl o = r.Find(id); if (o != null) return o;
            Ctl c = new Bld(r).Tog(id, label, 0, 0, 90, 40, set, read, parse, on, off); c.Hint = hint;
            if (!Conforms(cs, c)) { r.C.Remove(c); r.Notes.Add(id + " (" + label + ") : commande absente du catalogue, élément non ajouté"); return null; }
            return c;
        }
        static Ctl Y2Act(RadioDef r, CatalogSim cs, string id, string label, string set, string hint)
        {
            Ctl o = r.Find(id); if (o != null) return o;
            Ctl c = new Bld(r).Act(id, label, 0, 0, 90, 40, set); c.Hint = hint;
            if (!cs.Valid(set)) { r.C.Remove(c); r.Notes.Add(id + " (" + label + ") : commande " + set + " absente du catalogue, élément non ajouté"); return null; }
            return c;
        }
        static Ctl Y2Cho(RadioDef r, CatalogSim cs, string id, string label, string items, string set, string read, string parse, string hint)
        {
            Ctl o = r.Find(id); if (o != null) return o;
            Ctl c = new Bld(r).Cho(id, label, 0, 0, 130, 56, items, set, read, parse); c.Hint = hint; c.Period = 6000;
            if (!Conforms(cs, c)) { r.C.Remove(c); r.Notes.Add(id + " (" + label + ") : commande absente du catalogue, élément non ajouté"); return null; }
            return c;
        }
        static Ctl Y2Knob(RadioDef r, CatalogSim cs, string id, string label, int min, int max, int step, string set, string read, string parse, string fmt, string hint)
        {
            Ctl o = r.Find(id); if (o != null) return o;
            Ctl c = new Bld(r).Knob(id, label, 0, 0, 74, 100, min, max, set, read, parse, fmt); c.Step = step; c.Hint = hint; c.Period = 6000;
            if (!Conforms(cs, c)) { r.C.Remove(c); r.Notes.Add(id + " (" + label + ") : commande absente du catalogue, élément non ajouté"); return null; }
            return c;
        }
        static void Y2Label(RadioDef r, string id, string label) { Ctl c = r.Find(id); if (c != null) c.Label = label; }
        // contrôle de mise au point : éléments visibles qui se recouvrent (le S-mètre à aiguille recouvre exprès les barres sm / po / swr / vdd) -> notes « CHEVAUCHEMENT »
        static void Y2Check(RadioDef r)
        {
            List<Ctl> l = r.C.FindAll(delegate(Ctl c) { return c.K != Kind.Frame && !c.Hidden && c.W > 0 && c.H > 0; });
            for (int i = 0; i < l.Count; i++) for (int j = i + 1; j < l.Count; j++)
            {
                Ctl a = l[i], b = l[j]; if (a.Id == "bigmeter" || b.Id == "bigmeter" || a.Id == "ft8" || b.Id == "ft8") continue;
                if (a.X < b.X + b.W && a.X + a.W > b.X && a.Y < b.Y + b.H && a.Y + a.H > b.Y) r.Notes.Add("CHEVAUCHEMENT " + a.Id + " / " + b.Id);
            }
            foreach (Ctl c in l)
            {
                bool inside = false; foreach (Ctl f in r.C) if (f.K == Kind.Frame && c.X >= f.X && c.Y >= f.Y && c.X + c.W <= f.X + f.W && c.Y + c.H <= f.Y + f.H) { inside = true; break; }
                if (!inside) r.Notes.Add("SANS-CADRE " + c.Id);
            }
            foreach (Ctl c in l) if (c.X + c.W > 1852 || c.Y + c.H > 976 || c.X < 8) r.Notes.Add("HORS-CADRE " + c.Id);
        }
        static void Y2Hide(RadioDef r, params string[] ids) { foreach (string id in ids) { Ctl c = r.Find(id); if (c != null) { c.Hidden = true; c.X = c.Y = 0; } } }
        // touche FT8/FT4 : prend la case libre de la grille des modes (nombre de modes impair, sur 2 rangées), comme dans YaesuModel
        static void Y2Ft8(RadioDef r)
        {
            Ctl c = r.Find("ft8"), m0 = r.Find("md0"); if (c == null || m0 == null) return;
            int n = m0.ItemList.Length, cols = (n + 1) / 2; if (n % 2 == 0) return;
            float cw = (m0.W - 4 * (cols - 1)) / (float)cols, ch = (m0.H - 4) / 2f; int cx = n % cols, cy = n / cols;
            c.X = m0.X + (int)(cx * (cw + 4)); c.Y = m0.Y + (int)(cy * (ch + 4)); c.W = (int)cw; c.H = (int)ch;
        }
        // quelques éléments sont sous la main de tous les postes de cette famille : le sous-récepteur (P1 = 1) d'un poste à deux récepteurs
        static void Y2SubRx(RadioDef r, CatalogSim cs, string man)
        {
            Y2Sub(r, cs, "af", "af2", "AF", "AG", "AG P1 = 1 : gain BF du récepteur SUB (" + man + ", AG).");
            Y2Sub(r, cs, "rf", "rf2", "RF", "RG", "RG P1 = 1 : gain HF du récepteur SUB (" + man + ", RG).");
            Y2Sub(r, cs, "sql", "sql2", "SQL", "SQ", "SQ P1 = 1 : squelch du récepteur SUB (" + man + ", SQ).");
            Y2Sub(r, cs, "att", "att2", "ATT", "RA", "RA P1 = 1 : atténuateur du récepteur SUB (" + man + ", RA).");
            Y2Sub(r, cs, "ipo", "ipo2", "IPO", "PA", "PA P1 = 1 : IPO / AMP du récepteur SUB (" + man + ", PA).");
            Y2Sub(r, cs, "rfil", "rfil2", "R.FIL", "RF", "RF P1 = 1 : roofing filter du récepteur SUB (" + man + ", RF).");
            Y2Sub(r, cs, "agc", "agc2", "AGC", "GT", "GT P1 = 1 : AGC du récepteur SUB (" + man + ", GT).");
            Y2Sub(r, cs, "narrow", "narrow2", "NAR", "NA", "NA P1 = 1 : filtre étroit du récepteur SUB (" + man + ", NA).");
            Y2Sub(r, cs, "nb", "nb2", "NB", "NB", "NB P1 = 1 : Noise Blanker du récepteur SUB (" + man + ", NB).");
            Y2Sub(r, cs, "dnr", "dnr2", "DNR", "NR", "NR P1 = 1 : réduction de bruit du récepteur SUB (" + man + ", NR).");
            Y2Sub(r, cs, "dnrl", "dnrl2", "DNR niv.", "RL", "RL P1 = 1 : niveau de la réduction de bruit du récepteur SUB (" + man + ", RL).");
            Y2Sub(r, cs, "dnf", "dnf2", "DNF", "BC", "BC P1 = 1 : notch automatique (DNF) du récepteur SUB (" + man + ", BC).");
            Y2Sub(r, cs, "notch", "notch2", "NOTCH", "BP", "BP10 : notch manuel du récepteur SUB (" + man + ", BP).");
            Y2Sub(r, cs, "notchf", "notchf2", "NOTCH", "BP", "BP11 : fréquence du notch manuel du récepteur SUB (" + man + ", BP).");
            Y2Sub(r, cs, "cont", "cont2", "CONT", "CO", "CO10 : CONTOUR du récepteur SUB (" + man + ", CO).");
            Y2Sub(r, cs, "contf", "contf2", "CONT", "CO", "CO11 : fréquence du CONTOUR du récepteur SUB (" + man + ", CO).");
            Y2Sub(r, cs, "apf", "apf2", "APF", "CO", "CO12 : APF du récepteur SUB (" + man + ", CO).");
            Y2Sub(r, cs, "apff", "apff2", "APF", "CO", "CO13 : fréquence de l'APF du récepteur SUB (" + man + ", CO).");
            Y2Tog(r, cs, "vct", "VC-TUNE", "VT0{v}+0;", "VT0;", @"^VT0(?<v>[0-2])[0-9]{3}[0-2];$", "1|2", "0", "VT P1 = 0, P2 : 0 coupé, 1 actif, 2 réglage par défaut (VC-TUNE du récepteur MAIN, filtre d'entrée à variomètre ; " + man + ", VT). Réponse : VT P1 P2 P5P5P5 P6 ; l'écriture envoie un décalage +0.");
            Y2Sub(r, cs, "vct", "vct2", "VC-TUNE", "VT", "VT P1 = 1 : VC-TUNE du récepteur SUB (" + man + ", VT).");
            Y2Knob(r, cs, "vctf", "VC-TUNE", -81, 81, 1, "VT01{v:+1};", "VT0;", @"^VT0[0-2](?<v>[0-9]{3})[0-2];$", "raw", "Position du VC-TUNE du récepteur MAIN (VT P5, la barre graphique du poste : 8 tout à gauche, 84 au milieu, 169 tout à droite), recopiée du poste ; le potentiomètre affiche -81 (tout à gauche), 0 (milieu), +81 (tout à droite). Déplacer le potentiomètre envoie des pas relatifs (VT P1 P2 P3 P4 : signe, 0 à 9) et relit la position jusqu'à l'atteindre (" + man + ", VT).");
            Y2Sub(r, cs, "vctf", "vctf2", "VC-TUNE", "VT", "VT P1 = 1 : position du VC-TUNE du récepteur SUB, même fonctionnement (" + man + ", VT).");
            Y2Sub(r, cs, "shift", "shift2", "SHIFT", "IS", "IS P1 = 1 : IF SHIFT du récepteur SUB (" + man + ", IS).");
            Y2Sub(r, cs, "width", "width2", "WIDTH", "SH", "SH P1 = 1 : largeur de bande IF du récepteur SUB (" + man + ", SH).");
        }

        // ---------------------------------------------------------------------------------------------------- FTdx101D / FTdx101MP
        // Face réelle (photo Face-av.jpg du dossier FTdx101, manuel d'utilisation EH068H214 « Front Panel Controls & Switches » p. 31-39, manuel CAT 2205-J) : à gauche ON/OFF et prises,
        // grand écran tactile TFT (fréquences MAIN / SUB, S-mètre, scope) avec 7 touches dessous (TUNE, VOX, MOX, ZIN/SPOT, DISP, S.MENU, FUNC), molette MAIN au centre, rangée de bandes,
        // MODE / SSB / CW / BK-IN / MONI, SYNC / SPLIT / CLAR, QMB, MAIN / SUB, FAST / LOCK / FINE TUNING, MEMORY (V/M, M-V, V-M), puis à droite les deux jeux de réglages MAIN et SUB
        // (NB, DNR, W/N, NOTCH, CONT, APF, SHIFT / WIDTH, NOTCH / CONT / APF, AF / RF / SQL).
        static void YFace_ftdx101(RadioDef r, CatalogSim cs, bool ftx1)
        {
            string man = ftx1 ? "manuel CAT FTX-1 (2508-C, dépôt Hamlib)" : "manuel CAT FTDX101 (2205-J)";
            // ---- éléments ajoutés
            Y2SubRx(r, cs, man);
            if (!ftx1) { Ctl pr = r.Find("proc"); if (pr != null) { pr.OnVal = "2"; pr.OffVal = "1|0"; pr.Hint = "PR P1 = 0 (processeur de parole), P2 : 1 = OFF, 2 = ON (" + man + ", PR) : allumé envoie PR02;, éteint PR01;. Le FTdx10, lui, répond à PR01 = marche et PR00 = arrêt (essai sur un vrai poste)."; } }   // FTdx101 : valeurs du manuel (la face de base reprenait celles du FTdx10)
            Y2Tog(r, cs, "sy", "SYNC", "SY{v};", "SY;", @"^SY(?<v>[0-2]);$", "1|2", "0", "SY P1 : 0 SYNC coupé, 1 SYNC (la fréquence SUB suit la MAIN), 2 SYNC + copie fréquence et mode (touche SYNC ; " + man + ", SY).");
            Ctl f1 = Y2Tog(r, cs, "fast", "FAST MAIN", "FS{v};", "FS;", @"^FS(?<v>[0-7]);$", "1|5|7", "0|4|6", "FS P1 : 0 / 1 = touche FAST du MAIN coupée / active (les réponses 4 à 7 donnent l'état MAIN + SUB) (touche FAST ; " + man + ", FS).");
            Ctl f2 = Y2Tog(r, cs, "fast2", "FAST SUB", "FS{v};", "FS;", @"^FS(?<v>[0-7]);$", "3|6|7", "2|4|5", "FS P1 : 2 / 3 = touche FAST du SUB coupée / active (touche FAST du sous-récepteur ; " + man + ", FS).");
            if (f1 != null) { f1.OnVal = "1|5|7"; f1.OffVal = "0|4|6"; }
            Ctl ft = Y2Cho(r, cs, "txsel", "ÉMISSION SUR", "MAIN=2|0,SUB=3|1", "FT{v};", "FT;", @"^FT(?<v>[0-3]);$", "FT P1 = 2 : émission sur la bande MAIN, 3 : sur la bande SUB (touches TX MAIN / TX SUB ; " + man + ", FT) ; la réponse donne 0 / 2 (MAIN) ou 1 / 3 (SUB).");
            Y2Label(r, "fa", "MAIN (VFO-A)"); Y2Label(r, "fb", "SUB (VFO-B)"); Y2Label(r, "swap", "MAIN ⇄ SUB"); Y2Label(r, "a2b", "MAIN ▶ SUB"); Y2Label(r, "b2a", "SUB ▶ MAIN"); Y2Label(r, "vs", "RX / TX ACTIF"); Y2Label(r, "md1", "MODE SUB");
            { Ctl vs = r.Find("vs"); if (vs != null) { vs.Items = vs.Items.Replace("A=", "MAIN=").Replace("B=", "SUB="); } }
            // ---- cadres
            K2Frames(r,
                "f_pwr|ALIMENTATION|10|124|130|316", "f_scr|ÉCRAN TACTILE : MAIN / SUB / S-MÈTRE|150|124|750|316", "f_keys|TOUCHES SOUS L'ÉCRAN|150|446|750|70",
                "f_dial|VFO|10|522|340|453", "f_tx|ÉMISSION / MICRO|356|522|544|200", "f_cw|CW / MESSAGES / BREAK-IN|356|728|544|247",
                "f_band|BANDES (MAIN)|910|124|940|76", "f_mode|MODE (MAIN / SUB)|910|206|940|120", "f_vfo|MAIN / SUB / SPLIT / MÉMOIRES|910|332|290|528",
                "f_main|RÉCEPTEUR MAIN|1206|332|324|528", "f_sub|RÉCEPTEUR SUB|1536|332|314|528", "f_tools|OUTILS / SCOPE|910|866|940|109");
            // ---- colonne de gauche : ON/OFF et touches d'accord
            K2Line(r, 22, 150, 4, "onoff:106:40"); K2Line(r, 22, 196, 4, "poff:106:40"); K2Line(r, 22, 244, 4, "lock:106:40"); K2Line(r, 22, 290, 4, "fine:106:40");
            K2Line(r, 22, 336, 4, "fast:106:40"); K2Line(r, 22, 382, 4, "fast2:106:40");
            // ---- écran
            K2Pos(r, "fa", 162, 150, 370, 125); K2Pos(r, "fb", 540, 150, 348, 125);
            K2Pos(r, "sm", 162, 282, 370, 34); K2Pos(r, "po", 162, 320, 370, 34); K2Pos(r, "swr", 162, 358, 370, 34); K2Pos(r, "vdd", 162, 396, 370, 34); K2Pos(r, "bigmeter", 162, 282, 370, 148);
            K2Pos(r, "alc", 540, 282, 348, 34); K2Pos(r, "comp", 540, 320, 348, 34); K2Pos(r, "idd", 540, 358, 348, 34); K2Pos(r, "sm1", 540, 396, 348, 34);
            K2Line(r, 540, 400, 4, "l_busy:84:26,l_tx:84:26,l_mem:84:26,l_split:84:26");
            // ---- touches sous l'écran
            K2Line(r, 162, 474, 6, "tuner:112:40,tunego:112:40,vox:112:40,mox:112:40,zin:112:40,cs:112:40");
            // ---- bandes et modes
            K2Line(r, 922, 150, 4, "band:916:44"); K2Line(r, 922, 232, 4, "md0:640:86,md1:270:86"); Y2Ft8(r);
            // ---- MAIN / SUB / SPLIT / mémoires
            K2Line(r, 922, 360, 4, "vs:266:42"); K2Line(r, 922, 408, 4, "swap:86:38,a2b:86:38,b2a:86:38"); K2Line(r, 922, 450, 4, "sy:86:38,split:86:38,qs:86:38");
            K2Line(r, 922, 492, 4, "txsel:266:44"); K2Line(r, 922, 542, 4, "clarrx:86:38,clartx:86:38,clr:86:38"); K2Line(r, 922, 586, 8, r.Find("txw") != null ? "clar:86:100,os:84:44,txw:84:44" : "clar:86:100,os:172:44");
            K2Line(r, 922, 690, 4, "bu:86:38,bd:86:38,qmb:86:38"); K2Line(r, 922, 732, 4, "qmbs:86:38,vm:86:38,m2v:86:38"); K2Line(r, 922, 774, 4, "v2m:86:38,mchu:86:38,mchd:86:38");
            K2Line(r, 922, 816, 4, "scanu:86:38,scand:86:38,scans:86:38");
            // ---- récepteurs MAIN (x 1216) et SUB (x 1546)
            Y2RxCol(r, 1216, 78, 74, 360, "af,rf,sql,nbl", "att,ipo", "rfil,agc", "nb,dnr,dnf,narrow", "notch,cont,apf,vct", "shift,width,notchf,contf", "apff,vctf,dnrl");
            Y2RxCol(r, 1546, 76, 72, 360, "af2,rf2,sql2", "att2,ipo2", "rfil2,agc2", "nb2,dnr2,dnf2,narrow2", "notch2,cont2,apf2,vct2", "shift2,width2,notchf2,contf2", "apff2,vctf2,dnrl2");
            // ---- dial
            K2Pos(r, "dial", 25, 552, 310, 310); K2Pos(r, "step", 25, 874, 310, 52);
            // ---- émission
            K2Line(r, 368, 550, 6, "ptt:120:150"); K2Line(r, 498, 550, 4, ftx1 ? "mic:62:100,pwr:62:100,procl:62:100,monil:62:100,voxg:62:100,amc:62:100" : "mic:76:100,pwr:76:100,procl:76:100,monil:76:100,voxg:76:100"); K2Line(r, 498, 656, 6, "proc:126:44,moni:126:44,meq:126:44");
            // ---- CW / messages
            K2Line(r, 368, 756, 6, "kr:88:44,bi:88:44"); K2Line(r, 556, 756, 4, "ks:78:100,kp:78:100,vd:78:100,sd:78:100");
            K2Line(r, 368, 866, 6, "ky1:96:36,ky2:96:36,ky3:96:36,ky4:96:36,ky5:96:36"); K2Line(r, 368, 908, 6, "pb1:78:36,pb2:78:36,pb3:78:36,pb4:78:36,pb5:78:36,pb0:78:36");
            // ---- scope et mesures
            K2Line(r, 922, 894, 8, "scopel:56:66"); K2Pos(r, "scopem", 982, 892, 92, 34); Y2Scope(r, cs, ftx1 ? "manuel CAT FTX-1 2507-B" : "manuel CAT FTDX101 2205-J", ftx1, ftx1); K2Pos(r, "scopesp", 1078, 892, 74, 34); K2Pos(r, "scopemk", 1156, 892, 54, 34); K2Pos(r, "scopesd", 982, 930, 92, 34); K2Pos(r, "scopepk", 1078, 930, 74, 34);
            if (!ftx1) foreach (string wid in new[] { "width", "width2" }) { Ctl wc = r.Find(wid); if (wc != null) wc.Mid = 15; }   // WIDTH à point milieu : 15 = 2400 Hz, défaut SSB
            Y2Check(r);
            r.Notes.Add((ftx1 ? "FTX-1 : face refaite sur le modèle de la tête FTX-1 (deux récepteurs MAIN / SUB, manuel d'utilisation « Field Head Controls & Switches ») : " : "FTdx101D/MP : face refaite comme la vraie face avant ") + "(photo Face-av.jpg du FTdx101, manuel EH068H214 p. 31-39) : écran tactile, touches sous l'écran, molette, bandes, MODE, SYNC / SPLIT / CLAR, QMB, MEMORY, deux colonnes MAIN et SUB (AF / RF / SQL, ATT, IPO, R.FIL, AGC, NB, DNR, DNF, NAR, NOTCH, CONT, APF, SHIFT / WIDTH) ; jamais essayée sur le poste.");
        }

        // réglages du scope par la commande SS (P1 = 0 : bande principale ; P2 : 0 SPEED, 1 PEAK, 2 MARKER, 5 SPAN ; P3 = valeur, P4 à P7 = 0) : FTdx101 (manuel CAT 2205-J p. 21), FTX-1 (CAT 2507-B p. 25), FT-710 (CAT 2212-B p. 21).
        // Ajoute les éléments scopesp / scopesd / scopepk / scopemk (comme LEVEL et SCOPE du FTdx10) ; refusés (note) si le catalogue ne connaît pas la commande. La lecture « SS0P2; » est celle du FTX-1 et du FT-710 ; le FTdx101 ne décrit que « SS; » (lecture non confirmée).
        static void Y2Scope(RadioDef r, CatalogSim cs, string man, bool stop, bool span2)
        {
            string src = "Scope : SS P1=0, P2=%P2%, P3 = valeur, P4 à P7 = 0 (" + man + ", SS).";
            Ctl c;
            c = Y2Cho(r, cs, "scopesp", "SPAN", (span2 ? "" : "1 kHz=0,2 kHz=1,") + "5 kHz=2,10 kHz=3,20 kHz=4,50 kHz=5,100 kHz=6,200 kHz=7,500 kHz=8,1 MHz=9", "SS05{v}0000;", "SS05;", @"^SS05(?<v>[0-9])0000;$", "SPAN du scope (menu SCOPE de l'écran). " + src.Replace("%P2%", "5"));
            c = Y2Cho(r, cs, "scopesd", "VITESSE", "SLOW1=0,SLOW2=1,FAST1=2,FAST2=3,FAST3=4" + (stop ? ",STOP=5" : ""), "SS00{v}0000;", "SS00;", @"^SS00(?<v>[0-9])0000;$", "Vitesse de balayage du scope (SPEED). " + src.Replace("%P2%", "0"));
            c = Y2Cho(r, cs, "scopepk", "PEAK", "LV1=0,LV2=1,LV3=2,LV4=3,LV5=4", "SS01{v}0000;", "SS01;", @"^SS01(?<v>[0-4])0000;$", "Niveau de maintien des crêtes du scope (PEAK). " + src.Replace("%P2%", "1"));
            c = Y2Tog(r, cs, "scopemk", "MARK", "SS02{v}0000;", "SS02;", @"^SS02(?<v>[01])0000;$", "1", "0", "Marqueur du scope (MARKER OFF / ON). " + src.Replace("%P2%", "2"));
        }
        // ---------------------------------------------------------------------------------------------------- FTdx3000 / FTdx1200
        // Face réelle (manuels d'utilisation FTdx3000 EH046H201 p. 16-26 et FTdx1200 EH058H204 « Front Panel Controls & Switches », manuels CAT) : à gauche POWER, TUNE, prises ; colonne de touches de réception ANT / IPO / ATT / R.FLT / NB / AGC
        // à gauche du grand écran ; molette principale en bas ; MIC/SPEED et PROC/CAR sous l'écran, MOX ; potentiomètres NOTCH, CONT/APF, SHIFT, WIDTH, AF/RF ; touches VFO-A / VFO-B (RX / TX), NAR, STO / RCL, C.S, A/B, V/M, MODE, BAND, CLAR.
        // Un seul récepteur (pas de sous-récepteur) : les deux postes partagent la même disposition (is1200 : pas de commande SCOPE, DNF-APF absents selon le catalogue).
        static void YFace_ftdx3000(RadioDef r, CatalogSim cs, bool is1200, bool is9000)
        {
            string man = is1200 ? "manuel CAT FTDX1200 (1507-E0)" : is9000 ? "manuel CAT FTDX9000" : "manuel CAT FTDX3000";
            if (is9000) Y2SubRx(r, cs, man);
            Y2Cho(r, cs, "ant", "ANT", "ANT 1=1,ANT 2=2,ANT 3=3", "AN0{v};", "AN0;", @"^AN0(?<v>[1-3])[1-3]?0?;$", "AN P1 = 0, P2 : numéro de l'antenne 1 à 3 (touche ANT ; " + man + ", AN).");
            Y2Label(r, "fa", "VFO-A (RX)"); Y2Label(r, "fb", "VFO-B"); Y2Label(r, "fine", "FAST"); Y2Label(r, "nb", "NB");
            K2Frames(r,
                "f_pwr|ALIMENTATION|10|124|150|366", "f_rxk|RÉCEPTION|166|124|150|366", "f_scr|ÉCRAN : VFO-A / VFO-B / S-MÈTRE|322|124|708|366",
                "f_dial|VFO|10|496|330|479", "f_tx|ÉMISSION / MICRO / MOX|346|496|684|190", "f_msg|" + (is9000 ? "CW / MESSAGES / BREAK-IN" : "MESSAGES CW / VOIX") + "|346|692|684|283",
                "f_band|BANDES|1036|124|814|76", "f_mode|MODE|1036|206|814|120", "f_vfo|VFO / SPLIT / CLAR / MÉMOIRES|1036|332|286|528", "f_dsp|DSP / RÉCEPTION" + (is9000 ? " (MAIN)" : "") + "|1328|332|522|292", is9000 ? "f_sub|SOUS-RÉCEPTEUR (VFO-B)|1328|630|522|230" : "f_cw|CW / BREAK-IN|1328|630|522|230", "f_tools|OUTILS|1036|866|814|109");
            // ---- colonne de gauche
            K2Line(r, 22, 152, 4, "onoff:60:40,poff:60:40"); K2Line(r, 22, 200, 4, "tuner:126:44"); K2Line(r, 22, 250, 4, "tunego:126:40"); K2Line(r, 22, 296, 4, "lock:126:40"); K2Line(r, 22, 342, 4, "fine:126:40");
            // ---- touches de réception
            int y = 152; foreach (string id in new[] { "ant", "ipo", "att", "rfil", "nb", "agc" }) { K2Line(r, 176, y, 4, id + ":130:52"); y += 56; }
            // ---- écran
            K2Pos(r, "fa", 334, 150, 370, 120); K2Pos(r, "fb", 712, 150, 306, 120);
            K2Pos(r, "sm", 334, 276, 370, 34); K2Pos(r, "po", 334, 314, 370, 34); K2Pos(r, "swr", 334, 352, 370, 34); K2Pos(r, "vdd", 334, 390, 370, 34); K2Pos(r, "bigmeter", 334, 276, 370, 148);
            K2Pos(r, "alc", 712, 276, 306, 34); K2Pos(r, "comp", 712, 314, 306, 34); K2Pos(r, "idd", 712, 352, 306, 34);
            if (is9000 && r.Find("bigmeter2") == null)
            {   // 2e S-mètre à aiguille (sous-récepteur : S en réception, ALC en émission), posé sur les barres ALC / COMP / Id comme sur la face avant réelle (compteur de droite)
                Ctl t2 = new Ctl(); t2.K = Kind.Gauge; t2.Id = "bigmeter2"; t2.Label = t2.DLabel = "S-MÈTRE SUB / ALC"; t2.Local = true; t2.X = t2.DX = 712; t2.Y = t2.DY = 276; t2.W = t2.DW = 306; t2.H = t2.DH = 110; t2.DSet = t2.DRead = t2.DParse = t2.DItems = ""; t2.DOnVal = "1"; t2.DOffVal = "0";
                t2.Hint = "S-mètre à aiguille du sous-récepteur (S en réception, ALC en émission) ; clic droit = retour aux barres."; r.C.Add(t2);
            }
            K2Line(r, 334, 430, 4, "l_busy:84:26,l_tx:84:26,l_mem:84:26,l_split:84:26"); K2Line(r, 712, 392, 4, "meter:306:44");
            // ---- bandes et mode
            K2Line(r, 1048, 150, 4, "band:790:44"); K2Line(r, 1048, 232, 4, "md0:790:86"); Y2Ft8(r);
            // ---- VFO / split / clar / mémoires
            K2Line(r, 1048, 360, 4, "vs:262:40"); K2Line(r, 1048, 404, 4, "swap:84:38,a2b:84:38,b2a:84:38"); K2Line(r, 1048, 446, 4, "split:84:38,txw:84:38,qs:84:38"); K2Line(r, 1048, 488, 4, "clarrx:84:38,clartx:84:38,clr:84:38");
            K2Line(r, 1048, 532, 8, "clar:84:96,os:170:44"); K2Line(r, 1048, 636, 4, "vm:84:38,m2v:84:38,v2m:84:38"); K2Line(r, 1048, 678, 4, "mchu:84:38,mchd:84:38,qmb:84:38"); K2Line(r, 1048, 720, 4, "qmbs:84:38,bu:84:38,bd:84:38");
            K2Line(r, 1048, 762, 4, "scanu:84:38,scand:84:38,scans:84:38"); K2Line(r, 1048, 804, 4, "cs:84:38,zin:84:38");
            // ---- DSP / réception
            Y2Row(r, 1340, 360, 85, 80, 100, "af,rf,sql,shift,width,notchf"); Y2Row(r, 1340, 466, 85, 80, 100, "nbl,dnrl,contf,apff");
            Y2Row(r, 1340, 572, 85, 80, 40, "notch,cont,dnf,dnr,narrow,apf");
            // ---- dial
            K2Pos(r, "dial", 25, 526, 300, 300); K2Pos(r, "step", 25, 838, 300, 52);
            // ---- émission
            K2Line(r, 358, 524, 6, "ptt:118:140"); K2Line(r, 490, 524, 4, "mic:80:100,pwr:80:100,procl:80:100,monil:80:100,voxg:80:100");
            K2Line(r, 490, 630, 6, "vox:102:44,mox:102:44,moni:102:44,proc:102:44,meq:102:44");
            // ---- CW / messages
            if (is9000)
            {
                K2Line(r, 358, 724, 6, "kr:88:44,bi:88:44"); K2Line(r, 556, 724, 4, "ks:80:100,kp:80:100,vd:80:100,sd:80:100");
                K2Line(r, 358, 836, 6, "ky1:126:40,ky2:126:40,ky3:126:40,ky4:126:40,ky5:126:40"); K2Line(r, 358, 884, 6, "pb1:104:40,pb2:104:40,pb3:104:40,pb4:104:40,pb5:104:40,pb0:104:40");
                Y2Row(r, 1340, 656, 85, 80, 96, "af2,rf2,sql2,shift2,width2,notchf2"); Y2Row(r, 1340, 756, 128, 124, 50, "ipo2,att2,rfil2,agc2"); Y2Row(r, 1340, 812, 85, 80, 40, "nb2,dnr2,notch2,dnf2,narrow2"); Y2Hide(r, "dnrl2", "cont2", "contf2", "apf2", "apff2"); r.C.RemoveAll(delegate(Ctl q) { return q.Id == "dnrl2" || q.Id == "cont2" || q.Id == "contf2" || q.Id == "apf2" || q.Id == "apff2"; });
            }
            else
            {
                K2Line(r, 1340, 660, 6, "kr:80:44,bi:80:44"); K2Line(r, 1510, 660, 0, "ks:80:100,kp:80:100,vd:80:100,sd:80:100");
                K2Line(r, 358, 730, 6, "ky1:126:70,ky2:126:70,ky3:126:70,ky4:126:70,ky5:126:70"); K2Line(r, 358, 812, 6, "pb1:104:70,pb2:104:70,pb3:104:70,pb4:104:70,pb5:104:70,pb0:104:70");
            }
            Y2Check(r);
            r.Notes.Add((is1200 ? "FTdx1200" : is9000 ? "FTdx9000" : "FTdx3000") + " : face refaite comme la vraie face avant (manuel d'utilisation, « Front Panel Controls & Switches ») : colonne ANT / IPO / ATT / R.FLT / NB / AGC, écran, molette, MIC / PROC / PWR, CLAR, VFO-A / VFO-B ; jamais essayée sur le poste.");
        }

        // colonne d'un récepteur : x0 = premier x, pitch / w = pas et largeur des petits éléments, y0 = première ligne ; une spécification par rangée « id,id,... » (placement automatique, hauteurs par rangée)
        static void Y2RxCol(RadioDef r, int x0, int pitch, int w, int y0, string knobs1, string ch1, string ch2, string tg1, string tg2, string knobs2, string knobs3)
        {
            int y = y0; int cw = pitch * 2 - 4;
            Y2Row(r, x0, y, pitch, w, 92, knobs1); y += 98;
            Y2Row(r, x0, y, cw + 4, cw, 52, ch1); y += 56;
            Y2Row(r, x0, y, cw + 4, cw, 52, ch2); y += 58;
            Y2Row(r, x0, y, pitch, w, 40, tg1); y += 46;
            Y2Row(r, x0, y, pitch, w, 40, tg2); y += 46;
            Y2Row(r, x0, y, pitch, w, 92, knobs2); y += 98;
            Y2Row(r, x0, y, pitch, w, 92, knobs3);
        }
        static void Y2Row(RadioDef r, int x, int y, int pitch, int w, int h, string ids)
        {
            foreach (string id in ids.Split(','))
            {
                Ctl c = r.Find(id); if (c == null) continue; c.X = x; c.Y = y; c.W = w; c.H = h; c.Hidden = false; x += pitch;
            }
        }
    }
}
