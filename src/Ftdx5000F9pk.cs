using System;
using System.Collections.Generic;

namespace HamRadioLink
{
    // Poste « FTdx5000 F9PK » : mêmes commandes que le FTdx5000, autre face avant. La disposition reprend point par point celle d'une face de logiciel de commande à l'ancienne
    // (rangée du haut : interrupteur, S-mètre / ROS, afficheur VFD des deux récepteurs, clavier de bandes, touches de mode ; au milieu : touches, boutons à deux commandes concentriques,
    // grand cadran, groupes de fonctions SHIFT / WIDTH / CONT / NOTCH des deux récepteurs ; en bas : 25 curseurs et le bloc VFO B / SPLIT / QSX), dessinée ici à neuf avec le style du programme.
    public static partial class Radios
    {
        // id, x, y, largeur, hauteur dans le repère de la face d'origine (1149 x 479) ; multiplié par F9S pour la grille du programme
        const double F9S = 1.6; const int F9X = 4, F9Y = 126;
        const string F9Layout =
            "f9power,10,20,46,70;l_cat,10,96,46,18;f9meter,58,18,186,100;plate,58,121,186,14;f9vfd,256,18,486,112;fa,560,36,172,44;"
          + "f9keys,752,18,136,112;f9modes,896,18,104,112;f9nb,1008,18,62,36;cs,1074,18,62,36;kr,1008,57,62,36;bi,1074,57,62,36;mdn,1008,96,62,34;mup,1074,96,62,34;"
          + "dim,20,144,40,34;tuner,64,144,40,34;mox,20,182,40,34;moni,64,182,40,34;vox,20,220,40,34;proc,64,220,40,34;meq,64,258,40,34;"
          + "f9rx,112,144,46,44;f9ant,162,144,46,44;f9att,212,144,46,44;f9ipo,270,144,46,44;f9rfl,320,144,46,44;f9agc,370,144,46,44;f9rot,112,200,92,76;"
          + "dk_mon,210,200,76,90;dk_nbb,292,196,66,94;dk_nba,364,196,66,94;dk_mic,20,298,76,92;dk_spd,100,298,76,92;dk_vox,180,298,76,92;dk_afb,262,292,82,100;dk_afa,350,292,82,100;"
          + "vs,440,142,54,36;qmbs,440,182,54,26;qmb,440,210,54,26;nar,440,238,54,26;split,440,266,54,26;txw,440,294,54,26;classa,440,322,54,26;cust,440,350,54,26;dial,498,160,172,172;"
          + "l_rx,506,142,50,14;l_tx,618,142,50,14;lock,676,142,30,26;fast,708,142,30,26;a2b,676,172,62,28;swap,676,202,62,28;vm,676,232,62,28;m2v,676,262,62,28;v2m,676,292,62,28;menu,676,326,62,30;"
          + "fb,752,144,118,28;f9clar,752,176,118,70;dial2,752,252,118,118;f9fna,886,144,122,230;f9fnb,1020,144,122,230";
        // zone libre du bas à droite (cadre f_pan) : touches reprises du FT-2000, 6 par ligne
        const string F9Pan = "tunemic,750,402,60,26;rosmeas,814,402,60,26;ft8w,878,402,60,26;extgnd,942,402,60,26;txbpf,1006,402,60,26;notchw,1070,402,60,26;pb1,750,432,60,26;pb2,814,432,60,26;pb3,878,432,60,26;pb4,942,432,60,26;pb5,1006,432,60,26;pb0,1070,432,60,26;ky1,750,462,60,26;ky2,814,462,60,26;ky3,878,462,60,26;ky4,942,462,60,26;ky5,1006,462,60,26;memlist,1070,462,60,26;os,750,492,124,26;ctcss,878,492,124,26;lockpots,1006,492,124,26";
        // curseurs du bas, de gauche à droite : commande d'origine, libellé du haut, texte du bas (MAIN / SUB ou vide = valeur), repère bleu (sub), couleur de remplissage
        static readonly string[] F9Sliders = {
            "pwr:RF PWR::red", "mic:MIC::red", "procl:PROC::red", "voxg:VOX::red", "vd:DELAY::red", "monil:MONI::",
            "ks:SPEED::red", "kp:PITCH::red",
            "nbl:NB A:MAIN:", "nlb:NB B:SUB:", "rf:RF GAIN:MAIN:green", "rfb:RF GAIN:SUB:green", "af:AF GAIN:MAIN:green", "afb:AF GAIN:SUB:green",
            "sql:SQL:MAIN:", "sqlb:SQL:SUB:",
            "width:WIDTH::green", "shift:SHIFT::green", "widthb:WIDTH:sub:green", "shiftb:SHIFT:sub:green",
            "notchf:NOTCH::", "contf:CONT::", "dnrl:DNR::", "vrfpos:VRF/µ-T::",
            "clar:CLAR::green" };
        static readonly string[] F9Frames = { "f_top,2,8,740,130", "f_keys,744,8,400,130", "f_left,2,138,432,256", "f_ctr,434,138,308,256", "f_right,744,138,400,256", "f_mix,2,396,740,134", "f_pan,744,396,400,134" };
        // boutons à deux commandes : id, commande du centre, commande de l'anneau, repère (VFO-A / VFO-B)
        static readonly string[] F9Duals = { "dk_mon:monil:procl:", "dk_nbb:nlb:sqlb:VFO-B", "dk_nba:nbl:sql:VFO-A", "dk_mic:mic:pwr:", "dk_spd:ks:kp:", "dk_vox:voxg:vd:", "dk_afb:afb:rfb:VFO-B", "dk_afa:af:rf:VFO-A" };
        // boutons agissant sur le récepteur sélectionné : id, libellé, commande VFO-A, commande VFO-B
        static readonly string[] F9Sels = { "f9rx:RX ANT:rxbtn:rxbtnb", "f9ant:ANT 1-4:ant:antb", "f9att:ATT:att:attb", "f9ipo:IPO:ipo:ipob", "f9rfl:R.FLT:rfil:rfilb", "f9agc:AGC:agc:agcb", "f9nb:NB:nb:nbb" };

        static Ctl F9El(RadioDef r, string id, string fn, string label)
        {
            Ctl c = new Ctl(); c.K = Kind.F9; c.Id = id; c.Fn = fn; c.Label = label; c.Local = true; c.X = 0; c.Y = 0; c.W = 100; c.H = 100; r.C.Add(c); return c;
        }

        static RadioDef Ftdx5000F9pk()
        {
            RadioDef r = Ftdx5000(); r.Key = "ftdx5000-f9pk"; r.Name = "Yaesu FTdx5000 F9PK";
            Bld b = new Bld(r); Ctl c;
            c = b.Act("mdn", "DOWN", 0, 0, 100, 60, "DN;"); c.Hint = "Commande DN du FTdx5000 : touche DOWN du micro (fréquence vers le bas d'un pas).";
            c = b.Act("mup", "UP", 0, 0, 100, 60, "UP;"); c.Hint = "Commande UP du FTdx5000 : touche UP du micro (fréquence vers le haut d'un pas).";
            c = b.Knob("vrfpos", "VRF/µ-T", 0, 0, 100, 100, 0, 255, "VF01+0;", "VF0;", @"^VF0\d(?<v>\d{3})[01];$", "raw"); c.Mid = 128; c.Hint = "Position du VRF du récepteur main (VF P5 : 000 à 255, 128 au milieu), lue au poste ; la changer envoie des pas relatifs (VF P1 P2 P3 P4) puis relit la position.";
            c = b.Knob("vrfposb", "VRF/µ-T", 0, 0, 100, 100, 0, 255, "VF11+0;", "VF1;", @"^VF1\d(?<v>\d{3})[01];$", "raw"); c.Mid = 128; c.Hint = "Position du VRF du récepteur sub (VF P1 = 1).";
            c = b.Tog("cust", "C.S", 0, 0, 100, 60, "", "", "", "1", "0"); c.Local = true; c.Hint = "C.S (sélection personnalisée de la face d'origine) : mémorisé ici seulement, aucune commande CAT correspondante dans le manuel du FTdx5000.";
            string dh = " Menu du FTdx5000 (valeur 0 à 15, 8 par défaut), numéro relevé dans le manuel, non essayé sur un vrai poste. Clic droit sur DIM : choix de la valeur.";
            c = b.Knob("dimmtr", "DIM MTR", 0, 0, 100, 100, 0, 15, "EX008{v:2};", "EX008;", @"^EX008(?<v>\d{2});$", "raw"); c.Hint = "Menu 008 DIM MTR : luminosité du S-mètre." + dh; c.Mid = 8;
            c = b.Knob("dimvfd", "DIM VFD", 0, 0, 100, 100, 0, 15, "EX009{v:2};", "EX009;", @"^EX009(?<v>\d{2});$", "raw"); c.Hint = "Menu 009 DIM VFD : luminosité de l'afficheur VFD." + dh; c.Mid = 8;
            c = b.Knob("dimole", "DIM OLE", 0, 0, 100, 100, 0, 15, "EX010{v:2};", "EX010;", @"^EX010(?<v>\d{2});$", "raw"); c.Hint = "Menu 010 DIM OLE : luminosité des afficheurs OLED." + dh; c.Mid = 8;
            c = b.Knob("dimelcd", "DIM ELCD", 0, 0, 100, 100, 0, 15, "EX011{v:2};", "EX011;", @"^EX011(?<v>\d{2});$", "raw"); c.Hint = "Menu 011 DIM ELCD : luminosité de l'afficheur ELCD." + dh; c.Mid = 8;
            b.Dial("dial2", "SUB", 0, 0, 100, 100, "fb", "step");
            b.Led("l_rx", "RX", 0, 0, 100, 22, "ptt", "0", "green");
            b.Text("plate", "YAESU  HF/50MHz TRANSCEIVER  FTdx5000", 0, 0, 100, 20);
            b.Fin();
            Ctl cat = new Ctl(); cat.K = Kind.Led; cat.Id = "l_cat"; cat.Label = "CAT"; cat.Local = true; cat.Cond = "conn"; cat.Accent = "amber"; cat.ColOn = "FFC81E"; cat.Period = 500; cat.Hint = "S'allume quand le poste répond."; r.C.Add(cat);
            F9El(r, "f9power", "power", "ON/OFF").Hint = "Interrupteur : moitié haute = allumer, moitié basse = éteindre (avec confirmation).";
            F9El(r, "f9meter", "meter", "S / ROS").Hint = "S-mètre en réception, fonction choisie par le sélecteur METER en émission ; barre ROS dessous.";
            F9El(r, "f9vfd", "vfd", "VFD").Hint = "Afficheur VFD : schéma ANT / ATT / FLT / IPO / R.FLT / AGC des deux récepteurs (le cadre blanc entoure le récepteur sélectionné), états TX / mode / BUSY / NAR / FAST / LOCK / NB, indicateurs, repère du clarifier.";
            F9El(r, "f9keys", "keys", "BANDES").Hint = "Touches de bande (la pile de trois réglages par bande est tenue par le poste : appuis successifs) ; ENT ouvre la saisie directe d'une fréquence : chiffres (touches 1 à 9, GEN = point, 50 = 0) puis ENT ; ENT maintenu 2 s = commande du rotor (3.5 / 7.0 = gauche / droite maintenus, 14 / 18 = vitesse - / +, ENT bref pour sortir).";
            F9El(r, "f9modes", "modes", "MODES").Hint = "Touches de mode du récepteur sélectionné ; un second appui passe au mode voisin (CW / CW-R, AM / FM / FM-N, RTTY-L / U, PKT-L / U / FM).";
            { Ctl ro = F9El(r, "f9rot", "rot", "METER"); ro.Share = "meter"; ro.Hint = "Sélecteur METER : COMP, ALC, PO, SWR, ID, VDD. Un clic (ou la molette vers le haut) = fonction suivante, clic droit (ou molette vers le bas) = précédente ; le S-mètre change en conséquence."; }
            foreach (string it in F9Sels) { string[] q = it.Split(':'); Ctl s = F9El(r, q[0], "sel", q[1]); s.Share = q[2]; s.Outer = q[3]; s.Hint = (q[0] == "f9rx" ? "RX ANT : antenne de réception (bascule), pour le récepteur sélectionné (touches A / B)." : q[0] == "f9nb" ? "NB : un appui = NB, le suivant = NB+W, le suivant = coupé (récepteur sélectionné)." : "Levier : haut / bas ou molette = valeur voisine, appui au milieu = valeur par défaut" + (q[0] == "f9agc" ? "; haut ou bas maintenu 2 s = AGC coupé." : ".")) + " Agit sur le récepteur sélectionné (touches A / B)."; }
            Ctl fa = F9El(r, "f9fna", "fn", "VFO-A"); fa.Ref = "a"; fa.Hint = "Fonctions du récepteur A : SHIFT, WIDTH, CONT / APF, NOTCH, VRF choisissent la fonction du bouton ; RESET la remet par défaut ; DNR et DNF s'activent.";
            Ctl fb2 = F9El(r, "f9fnb", "fn", "VFO-B"); fb2.Ref = "b"; fb2.Hint = "Fonctions du récepteur B (mêmes touches que le A).";
            F9El(r, "f9clar", "clar", "CLAR").Hint = "RX CLAR / CLEAR / TX CLAR (clic droit : FAST / LOCK du VFO-B), CLAR/GRP, BAND/MCH (le cadran du VFO-B change de bande ou de mémoire), A/B.";
            F9El(r, "f9panel", "panel", "VFO B").Hint = "VFO B, SPLIT, QSX (écart VFO-B moins VFO-A en kHz), échelle de fréquence du VFO-B (clic = accord), décalages rapides.";
            // boutons à deux commandes : centre = Def, anneau = Outer
            foreach (string it in F9Duals)
            {
                string[] q = it.Split(':'); Ctl a = r.Find(q[1]); if (a == null || r.Find(q[2]) == null) continue;
                Ctl d = new Ctl(); d.K = Kind.Knob; d.Id = q[0]; d.Label = a.Label; d.Share = q[1]; d.Min = a.Min; d.Max = a.Max; d.Step = a.Step; d.Fmt = a.Fmt; d.Mid = a.Mid; d.Local = true; d.Outer = q[2]; d.Fn = q[3]; d.X = 0; d.Y = 0; d.W = 100; d.H = 100; d.Hint = "Bouton à deux commandes : centre = " + a.Label + ", anneau = " + r.Find(q[2]).Label + "."; r.C.Add(d);
            }
            return r;
        }

        static void F9pkFace(RadioDef r)
        {
            if (r.Key != "ftdx5000-f9pk" || r.Find("sl_pwr") != null) return;
            // les boutons à deux commandes lisent les commandes d'origine par leur identifiant : le centre est donc l'élément d'origine lui-même
            foreach (string it in F9Duals) { string[] q = it.Split(':'); Ctl d = r.Find(q[0]); Ctl a = r.Find(q[1]); if (d == null || a == null) continue; d.Id = q[0]; }
            foreach (string it in F9Sliders)
            {
                string[] q = it.Split(':'); Ctl s = r.Find(q[0]); if (s == null) continue;
                Ctl c = new Ctl(); c.K = Kind.Slide; c.Id = "sl_" + q[0]; c.Label = q[1]; c.Fn = q[2] == "sub" ? "" : q[2]; if (q[2] == "sub") c.Cond = "sub"; c.Share = q[0]; c.Min = s.Min; c.Max = s.Max; c.Step = s.Step; c.Fmt = s.Fmt; c.Mid = s.Mid; c.Accent = q.Length > 3 && q[3].Length > 0 ? q[3] : "blue"; c.Local = true; c.Hint = "Curseur : double de « " + s.Label + " » (même commande du poste)."; c.X = 0; c.Y = 0; c.W = 100; c.H = 100; r.C.Add(c);
            }
            if (r.Find("extgnd") == null)
            {   // EXT-GND PA du FT-2000 = menu 172 « EXT AMP TX-GND » du FTdx5000 (0 invalide, 1 valide) : sortie de masse vers l'ampli à l'émission
                Ctl g = new Ctl(); g.K = Kind.Toggle; g.Id = "extgnd"; g.Label = g.DLabel = "EXT-GND PA"; g.Set = g.DSet = "EX173{v};"; g.Read = g.DRead = "EX173;"; g.Parse = g.DParse = @"^EX173(?<v>[01]);$"; g.OnVal = g.DOnVal = "1"; g.OffVal = g.DOffVal = "0"; g.Period = 6000;
                g.Hint = "Menu 172 EXT AMP TX-GND du FTdx5000 (0 invalide, 1 valide) : sortie de masse vers l'ampli à l'émission. Coupée pendant TUNE par la carte son, comme sur le FT-2000. Non essayé sur un vrai FTdx5000."; g.X = g.W = g.H = 100; r.C.Add(g);
            }
            foreach (string rp in new[] { "081", "082" })
                if (r.Find("rpt" + rp) == null) { Ctl rq = new Ctl(); rq.K = Kind.Knob; rq.Id = "rpt" + rp; rq.Label = rq.DLabel = "RPT SHIFT " + (rp == "081" ? "28" : "50") + " MHz"; rq.Min = 0; rq.Max = rp == "081" ? 1000 : 4000; rq.Set = rq.DSet = "EX" + rp + "{v:4};"; rq.Read = rq.DRead = "EX" + rp + ";"; rq.Parse = rq.DParse = @"^EX" + rp + @"(?<v>\d{4});$"; rq.Fmt = "raw"; rq.Period = 6000; rq.Hint = "Menu " + rp + " : décalage relais en kHz (affiché sur la touche DÉCALAGE FM) ; choisi par clic droit sur DÉCALAGE FM."; rq.X = rq.W = rq.H = 100; r.C.Add(rq); }
            if (r.Find("cn") == null) { Ctl cn = new Ctl(); cn.K = Kind.Knob; cn.Id = "cn"; cn.Label = cn.DLabel = "CTCSS TONE"; cn.Min = 0; cn.Max = 49; cn.Set = cn.DSet = "CN0{v:2};"; cn.Read = cn.DRead = "CN0;"; cn.Parse = cn.DParse = @"^CN0(?<v>\d{2});$"; cn.Fmt = "raw"; cn.Period = 6000; cn.Hint = "CN P1 P2 : numéro de la tonalité CTCSS du récepteur main (00 à 49, tableau du manuel CAT) ; choisie par clic droit sur CTCSS."; cn.X = cn.W = cn.H = 100; r.C.Add(cn); }
            if (r.Find("lockpots") == null) { Ctl lp = new Ctl(); lp.K = Kind.Toggle; lp.Id = "lockpots"; lp.Label = lp.DLabel = "Lock potentiomètres verticaux"; lp.Local = true; lp.Accent = "red"; lp.Hint = "Verrouille les curseurs verticaux du bas (clic, glisser, molette, double-clic sans effet). Au démarrage les curseurs sont libres : le verrou n'est pas mémorisé."; lp.X = lp.W = lp.H = 100; r.C.Add(lp); }
            { Ctl tm = r.Find("tunemic"); if (tm != null) tm.Label = tm.DLabel = "TUNE audio"; }
            { Ctl rm = r.Find("rosmeas"); if (rm != null) { rm.Label = rm.DLabel = "ROS"; rm.Hint = "ROS (mesures) : balayage de la bande en cours (pas de 10 kHz) avec la puissance de la touche TUNE SON ; courbe du ROS, lecture à la souris, export PDF."; } }
            HashSet<string> frNew = new HashSet<string>(); foreach (string it in F9Frames) frNew.Add(it.Split(',')[0]);
            foreach (string it in F9Frames) { string[] q = it.Split(','); Ctl f = r.Find(q[0]); if (f == null) { f = new Ctl(); f.K = Kind.Frame; f.Id = q[0]; f.Local = true; f.Label = ""; r.C.Add(f); } F9Pos(f, int.Parse(q[1]), int.Parse(q[2]), int.Parse(q[3]), int.Parse(q[4])); }
            r.C.RemoveAll(delegate(Ctl q) { return q.K == Kind.Frame && !frNew.Contains(q.Id); });
            HashSet<string> placed = new HashSet<string>();
            foreach (string it in (F9Layout + ";" + F9Pan).Split(';')) { string[] q = it.Split(','); Ctl c = r.Find(q[0]); if (c == null) continue; F9Pos(c, int.Parse(q[1]), int.Parse(q[2]), int.Parse(q[3]), int.Parse(q[4])); placed.Add(q[0]); c.Hidden = false; }
            for (int i = 0; i < F9Sliders.Length; i++) { Ctl c = r.Find("sl_" + F9Sliders[i].Split(':')[0]); if (c == null) continue; F9Pos(c, 8 + (int)Math.Round(i * 29.2), 402, 28, 124); placed.Add(c.Id); }
            foreach (Ctl c in r.C) { if (c.K == Kind.Frame || placed.Contains(c.Id)) continue; c.Hidden = true; if (c.K == Kind.Meter) F9Pos(c, 60 + (c.Id.Length * 7) % 40, 20 + (c.Id.Length * 11) % 60, 60, 20); else { c.X = 1700; c.Y = 130; } }      // non posés : cachés (vue config), hors de la face
            Ctl bg = r.Find("bigmeter"); if (bg != null) { F9Pos(bg, 58, 18, 186, 100); bg.Hidden = true; }   // caché sous le S-mètre de la face (les vumètres cachés restent sous lui)
            string[][] nm = { new[] { "a2b", "A▶B" }, new[] { "swap", "A⇄B" }, new[] { "m2v", "M▶A" }, new[] { "v2m", "A▶M" }, new[] { "qmbs", "STO" }, new[] { "qmb", "RCL" }, new[] { "cs", "SPOT" } };
            foreach (string[] q in nm) { Ctl c = r.Find(q[0]); if (c != null) c.Label = q[1]; }
            Ctl fa = r.Find("fa"); if (fa != null) { fa.Fn = "bare"; fa.Fmt = "oled"; }
            Ctl fb = r.Find("fb"); if (fb != null) { fb.Fn = "bare"; fb.Fmt = "oled"; }
            Ctl vsr = r.Find("vs"); if (vsr != null) vsr.Rows = 2; Ctl rc = r.Find("l_rx"); if (rc != null) rc.Hidden = false;
            Ctl hx = r.Find("txw"); if (hx != null) hx.Hint = "TXW : maintenu, écoute la fréquence d'émission en split ; relâché, retour à la normale (TS).";
            hx = r.Find("proc"); if (hx != null) hx.Hint = "PROC : processeur de parole (PR 0 / 1). L'égaliseur de micro a son propre bouton MIC EQ dessous.";
            hx = r.Find("meq"); if (hx != null) hx.Hint = "MIC EQ : égaliseur paramétrique du micro (PR 0 / 2). Clic droit = fenêtre des courbes d'égalisation (3 bandes, avec ou sans PROC, menus 151 à 168).";
            hx = r.Find("split"); if (hx != null) hx.Hint = "SPLIT : bref = split ; maintenu 2 s = Quick Split (VFO-B = VFO-A + écart du menu 037, même mode) ; clic droit = choix de l'écart.";
            hx = r.Find("tuner"); if (hx != null) hx.Hint = "TUNE : bref = tuner inséré / retiré ; maintenu 0,5 s = accord (AC002).";
            Ctl cla = r.Find("classa"); if (cla != null) { cla.Accent = "red"; cla.ColOn = "C81E1E"; cla.Hint = "CLASS-A : émission en classe A (75 W maximum), très faible distorsion en SSB. DANGER pour l'émetteur : 10 A de polarisation en permanence, l'étage final chauffe fortement ; un avertissement est demandé avant l'activation, le bouton passe au rouge quand elle est active. Niveau BIAS = menu 169."; }
            foreach (Ctl c in r.C) { Dflt(c); c.DFontPct = c.FontPct; c.DColOn = c.ColOn; }
            r.Notes.Add("FTdx5000 F9PK : mêmes commandes CAT que le FTdx5000, face avant à l'ancienne. Le clavier ENT ouvre la saisie directe d'une fréquence. Les touches RX-ANT, ANT, ATT, IPO, R.FLT, AGC, NB et mode agissent sur le récepteur sélectionné (touches A / B). Boutons à deux commandes (centre + anneau). Mélangeur de 25 curseurs. C.S et CLAR/GRP sont mémorisés ici seulement (pas de commande CAT correspondante).");
        }
        static void F9Pos(Ctl c, int x, int y, int w, int h) { c.X = F9X + (int)Math.Round(x * F9S); c.Y = F9Y + (int)Math.Round(y * F9S); c.W = (int)Math.Round(w * F9S); c.H = (int)Math.Round(h * F9S); }
    }
}
