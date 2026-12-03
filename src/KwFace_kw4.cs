using System;
using System.Collections.Generic;

namespace HamRadioLink
{
    // Faces avant Elecraft (K4, K3/K3S, KX3, KX2, K2) refaites comme le vrai poste (groupe kw4, 2026-12-02).
    // Sources : K4 Programmer's Reference (Manuels-CAT\k4.pdf : commande SW = émulation de chaque touche de la face avant, liste des codes),
    // K3 / KX3 / KX2 Programmer's Reference rev. G5 (Manuels-CAT\k3g5.pdf : commande SWT / SWH, tables 7, 8 et 8A), K2 : manuel KIO2.
    // Chaque touche sans état lisible est une action SW / SWT / SWH ; les fonctions qui ont une commande CAT à état restent des bascules / choix / potentiomètres.
    public static partial class Radios
    {
        // ---------------------------------------------------------------------------------------------------- outils de rangement
        static Ctl KfFrame(RadioDef r, string id, string title, int x, int y, int w, int h)
        {
            Ctl f = r.Find(id);
            if (f == null) { f = new Ctl(); f.K = Kind.Frame; f.Id = id; f.Local = true; r.C.Insert(0, f); }
            f.Label = title; f.X = x; f.Y = y; f.W = w; f.H = h; return f;
        }
        static void KfDel(RadioDef r, params string[] ids) { foreach (string id in ids) { Ctl c = r.Find(id); if (c != null) r.C.Remove(c); } }
        static Ctl KfAct(RadioDef r, string id, string label, string set, string hint)
        {
            Ctl c = r.Find(id); if (c == null) c = new Bld(r).Act(id, label, 0, 0, 100, 36, set); c.Hint = hint ?? ""; return c;
        }
        static Ctl KfTog(RadioDef r, string id, string label, string set, string read, string parse, string hint)
        {
            Ctl c = r.Find(id); if (c == null) c = new Bld(r).Tog(id, label, 0, 0, 100, 36, set, read, parse); c.Hint = hint ?? ""; return c;
        }
        static Ctl KfCho(RadioDef r, string id, string label, bool row, string items, string set, string read, string parse, string hint)
        {
            Ctl c = r.Find(id); if (c == null) { Bld b = new Bld(r); c = row ? b.Row(id, label, 0, 0, 200, 40, 1, items, set, read, parse) : b.Cho(id, label, 0, 0, 120, 60, items, set, read, parse); } c.Hint = hint ?? ""; return c;
        }
        static Ctl KfKnob(RadioDef r, string id, string label, int min, int max, int step, string set, string read, string parse, string fmt, string hint)
        {
            Ctl c = r.Find(id); if (c == null) c = new Bld(r).Knob(id, label, 0, 0, 90, 110, min, max, set, read, parse, fmt); c.Step = step; c.Hint = hint ?? ""; return c;
        }
        static Ctl KfLed(RadioDef r, string id, string label, string read, string parse, string hint)
        {
            Ctl c = r.Find(id); if (c == null) c = new Bld(r).LedRd(id, label, 0, 0, 80, 22, read, parse, "green"); c.Hint = hint ?? ""; return c;
        }
        static Ctl KfLedRef(RadioDef r, string id, string label, string refId, string on, string accent)
        {
            Ctl c = r.Find(id); if (c == null) c = new Bld(r).Led(id, label, 0, 0, 80, 22, refId, on, accent); return c;
        }
        static Ctl KfAt(RadioDef r, string id, int x, int y, int w, int h)
        {
            Ctl c = r.Find(id); if (c == null) return null; c.X = x; c.Y = y; c.W = w; c.H = h; c.Hidden = false; return c;
        }
        // Grille : chaque ligne = « [hNN:]id id*2 - id » (« - » = case vide, *N = N cases de large). Les potentiomètres gardent leur taille 90 x 110 dans leur case.
        // Retourne le bas (y) de la dernière ligne.
        static int KfGrid(RadioDef r, int x, int y, int cw, int gap, int rh, params string[] rows)
        {
            int cy = y;
            foreach (string row in rows)
            {
                int h = rh; string line = row; int p = row.IndexOf(':');
                if (p > 0 && row.StartsWith("h")) { int hh; if (int.TryParse(row.Substring(1, p - 1), out hh)) { h = hh; line = row.Substring(p + 1); } }
                int col = 0;
                foreach (string tok in line.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    string id = tok; int span = 1; int s = tok.IndexOf('*'); if (s > 0) { id = tok.Substring(0, s); span = int.Parse(tok.Substring(s + 1)); }
                    if (id != "-")
                    {
                        Ctl c = r.Find(id);
                        if (c != null) { c.Hidden = false; c.X = x + col * (cw + gap); c.Y = cy; if (c.K == Kind.Knob) { c.W = 90; c.H = h; } else { c.W = span * cw + (span - 1) * gap; c.H = h; } }
                    }
                    col += span;
                }
                cy += h + gap;
            }
            return cy - gap;
        }
        // Cadre + grille : le cadre fait « w » de large et se ferme 14 px sous la dernière ligne ; retourne son bas
        static int KfBox(RadioDef r, string id, string title, int x, int y, int w, int cw, int gap, int rh, params string[] rows)
        {
            int bottom = KfGrid(r, x + 14, y + 28, cw, gap, rh, rows);
            KfFrame(r, id, title, x, y, w, bottom + 14 - y); return bottom + 14;
        }
        // Touches de la face avant : pour chaque touche, une action « tap » et, dessous, une action « hold » (maintien) ; code = numéro de commande
        // key : "id|ÉTIQUETTE|commande tap|ÉTIQUETTE maintien|commande maintien"
        static void KfKeys(RadioDef r, string src, string[] keys)
        {
            foreach (string k in keys)
            {
                string[] p = k.Split('|');
                KfAct(r, p[0], p[1], p[2], src + " : touche " + p[1] + " (appui court) = " + p[2].TrimEnd(';') + ".");
                if (p.Length > 4 && p[4].Length > 0) KfAct(r, p[0] + "h", p[3], p[4], src + " : touche " + p[1] + " (maintien) = fonction " + p[3] + " (" + p[4].TrimEnd(';') + ").");
            }
        }
        // matrice de touches : lignes d'identifiants (« - » = vide) ; chaque touche a sa ligne « tap » puis sa ligne « hold »
        static int KfKeyMatrix(RadioDef r, int x, int y, int cw, int gap, int tapH, int holdH, string[][] lines)
        {
            int cy = y;
            foreach (string[] line in lines)
            {
                int col = 0;
                foreach (string id in line)
                {
                    if (id != "-")
                    {
                        Ctl t = KfAt(r, id, x + col * (cw + gap), cy, cw, tapH); Ctl h = KfAt(r, id + "h", x + col * (cw + gap), cy + tapH + 2, cw, holdH);
                        if (h != null) { h.Accent = "amber"; }
                    }
                    col++;
                }
                cy += tapH + 2 + holdH + gap;
            }
            return cy - gap;
        }

        // ---------------------------------------------------------------------------------------------------- Elecraft K4
        // Face d'après la photo de la face avant (brochure K4, E:\...\Elecraft\K4 Brochure-print.pdf) : colonne gauche (POWER, TUNE, XMIT, ATU, VOX, ANT), écran, touches M1-M4 / PRE-NB-NR-NTCH-FIL /
        // A/B-A>B-SPOT-MODE, RIT / XIT, grosse molette VFO ; ici les touches sont les actions « SWnnn; » du K4 Programmer's Reference (commande SW, liste des codes de touches).
        static void KwFace_k4(RadioDef r)
        {
            const string S4 = "K4 Programmer's Reference (Manuels-CAT\\k4.pdf), commande SW";
            r.Init = "AI0;TM1;K41;";   // K41 : formats K4 (PA$, RA$, GT$, NB$, SM$ 00-42...) ; K40 = formats K3
            KfDel(r, "f_ext", "f_rx");

            // ---- éléments existants : mise à jour de leur libellé / de leur plage
            Ctl c = r.Find("lock"); if (c != null) { c.Label = "LOCK A"; c.Hint = "LK n : verrouillage du VFO A (K4 Programmer's Reference, LK$) ; touche LOCK A (SW63)."; }
            c = r.Find("ptt"); if (c != null) c.Label = "ÉMISSION (XMIT)";
            c = r.Find("poff"); if (c != null) { c.Label = "POWER (OFF)"; }
            c = r.Find("tu"); if (c != null) { c.Items = "OFF=0,TUNE=1,LP=2,ATU=3,EXT=4"; c.Parse = @"^TU(?<v>[0-4]);$"; c.Hint = "TU : 0 sortie, 1 TUNE (touche TUNE SW16), 2 TUNE LP (SW131), 3 ATU TUNE (SW40), 4 recherche étendue (2e appui ATU TUNE) (K4 Programmer's Reference, TU)."; }
            c = r.Find("at"); if (c != null) { c.Label = "ATU (BYPASS / AUTO)"; c.Hint = "AT : 1 BYPASS, 2 AUTO (K4 Programmer's Reference, AT) ; maintien de ATU TUNE (SW158)."; }
            c = r.Find("txtest"); if (c != null) { c.Label = "TEST (TX TEST)"; }
            c = r.Find("na"); if (c != null) { c.Label = "AUTO NOTCH"; c.Hint = "NA$ n : 0 / 1, modes SSB seulement (K4 Programmer's Reference, NA) ; touche NTCH (SW31)."; }
            c = r.Find("bu"); if (c != null) c.Hint = "BN+ : bande suivante (K4 Programmer's Reference, BN).";
            c = r.Find("bd"); if (c != null) c.Hint = "BN- : bande précédente (K4 Programmer's Reference, BN).";

            // ---- ajouts (état lisible)
            KfTog(r, "lockb", "LOCK B", "LK${v};", "LK$;", @"^LK\$(?<v>[01]);$", "LK$ n : verrouillage du VFO B (K4 Programmer's Reference, LK$) ; maintien de LOCK A (SW151).");
            KfTog(r, "bset", "B SET", "BS{v};", "BS;", @"^BS(?<v>[01])?;$", "BS n : touche B SET, le réglage du filtre / mode agit sur le VFO B (K4 Programmer's Reference, BSET).");
            KfTog(r, "bi", "BANDE B LIBRE", "BI{v};", "BI;", @"^BI(?<v>[01]);$", "BI 1 : le VFO B peut être sur une autre bande que le VFO A (K4 Programmer's Reference, BI).");
            KfTog(r, "ln", "LIEN VFO", "LN{v};", "LN;", @"^LN(?<v>[01]);$", "LN n : VFO A et B liés (K4 Programmer's Reference, LN).");
            KfTog(r, "sb", "SUB RX", "SB{v};", "SB;", @"^SB(?<v>[01]);$", "SB n : récepteur SUB (touche SUB SW83) (K4 Programmer's Reference, SB).");
            KfTog(r, "dv", "DIVERSITY", "DV{v};", "DV;", @"^DV(?<v>[01]);$", "DV n : mode diversity (K4D / K4HD) (K4 Programmer's Reference, DV) ; maintien de SUB (SW152).");
            KfAct(r, "a2b", "A ▶ B", "AB3;", "AB 3 : copie tous les paramètres du VFO A vers le VFO B (touche A>B) (K4 Programmer's Reference, AB).");
            KfAct(r, "b2a", "B ▶ A", "AB4;", "AB 4 : copie tous les paramètres du VFO B vers le VFO A (maintien de A>B) (K4 Programmer's Reference, AB).");
            KfAct(r, "swap", "A ⇄ B", "AB5;", "AB 5 : échange tous les paramètres des VFO A et B (touche A/B) (K4 Programmer's Reference, AB).");
            KfCho(r, "fx", "EFFETS AUDIO", true, "OFF=0,DÉLAI=1,PITCH MAP=2", "FX{v};", "FX;", @"^FX(?<v>[0-2]);$", "FX : 0 aucun, 1 retard (pseudo-stéréo), 2 pitch-map (K4 Programmer's Reference, FX).");
            KfCho(r, "dvr", "MESSAGES VOCAUX (DVR)", true, "STOP=0,MSG 1=1,MSG 2=2,MSG 3=3,MSG 4=4,MSG 5=5,MSG 6=6,MSG 7=7,MSG 8=8", "PB{v};", "", "", "PB n : lit le message vocal n (1 à 8) ; PB0 arrête (K4 Programmer's Reference, PB) ; touches M1-M4 / BANK (SW17...).");
            KfCho(r, "md1", "MODE B", true, "LSB=1,USB=2,CW=3,FM=4,AM=5,DATA=6,CW-R=7,DATA-R=9", "MD${v};", "MD$;", @"^MD\$(?<v>[1-9]);$", "MD$ : mode du VFO B / récepteur SUB (K4 Programmer's Reference, MD).");
            Ctl fb = r.Find("fb"); if (fb != null) fb.Ref = "md1";
            KfCho(r, "pre", "PRÉAMPLI", false, "OFF=00|10|20|30,PRE 1=11,PRE 2=21,PRE 3=31", "PA{v};", "PA;", @"^PA(?<v>\d\d);$", "PA$ nm : n = 0 coupé, 1 = 10 dB, 2 = 18 dB (HF) / LNA 20 dB (12-6 m), 3 = 10 dB + LNA (12-6 m) ; m = 0 / 1 (K4 Programmer's Reference, PA, mode K41) ; touche PRE (SW61).");
            KfCho(r, "att", "ATT (ATTN)", false, "OFF=000|030|060|090|120|150|180|210,3 dB=031,6 dB=061,9 dB=091,12 dB=121,15 dB=151,18 dB=181,21 dB=211", "RA{v:3};", "RA;", @"^RA(?<v>\d{3});$", "RA$ nnm : nn = 0/3/6/.../21 dB, m = 0 coupé / 1 actif (K4 Programmer's Reference, RA, mode K41) ; touche ATTN (maintien de PRE, SW141).");
            KfCho(r, "agc", "AGC", true, "OFF=0,SLOW=1,FAST=2", "GT{v};", "GT;", @"^GT(?<v>[0-2]);$", "GT$ n : 0 AGC coupé, 1 lent, 2 rapide (K4 Programmer's Reference, GT, mode K41).");
            KfCho(r, "apf", "APF (CW)", false, "OFF=00|01|02,30 Hz=10,50 Hz=11,150 Hz=12", "AP{v};", "AP;", @"^AP(?<v>\d\d);$", "AP$ mb : m = 0 / 1 (APF), b = 0 (30 Hz), 1 (50 Hz), 2 (150 Hz), CW seulement (K4 Programmer's Reference, AP) ; touche APF (maintien de FIL, SW144).");
            KfCho(r, "rxant", "ANT RX (MAIN)", false, "AUCUNE=0,XVTR/IN2=1,ANT TX=2,XVTR INT=3,RX IN1=4,ATU 1=5,ATU 2=6,ATU 3=7", "AR{v};", "AR;", @"^AR(?<v>[0-7]);$", "AR n : antenne de réception du récepteur principal, HF-6 m (K4 Programmer's Reference, AR) ; touche RX ANT (SW70).");
            KfCho(r, "rxantb", "ANT RX (SUB)", false, "AUCUNE=0,XVTR/IN2=1,ANT TX=2,XVTR INT=3,RX IN1=4,ATU 1=5,ATU 2=6,ATU 3=7", "AR${v};", "AR$;", @"^AR\$(?<v>[0-7]);$", "AR$ n : antenne de réception du récepteur SUB (K4 Programmer's Reference, AR) ; touche SUB ANT (SW157).");

            // ---- potentiomètres
            KfKnob(r, "afsub", "AF SUB", 0, 60, 1, "AG${v:3};", "AG$;", @"^AG\$(?<v>\d{3});$", "pct", "AG$ nnn : 000 à 060, volume du récepteur SUB (K4 Programmer's Reference, AG).");
            KfKnob(r, "rf", "RF GAIN (-dB)", 0, 60, 1, "RG-{v:2};", "RG;", @"^RG-(?<v>\d\d);$", "raw", "RG -nn : 00 (gain maxi) à -60 dB, gain RF numérique en amont du traitement (K4 Programmer's Reference, RG).");
            KfKnob(r, "sqlsub", "SQL SUB", 0, 40, 1, "SQ${v:3};", "SQ$;", @"^SQ\$(?<v>\d{3});$", "pct", "SQ$ nnn : 000 à 040, squelch du récepteur SUB (K4 Programmer's Reference, SQ).");
            KfKnob(r, "vg", "VOX GAIN", 0, 60, 1, "VGV{v:3};", "VGV;", @"^VGV(?<v>\d{3});$", "raw", "VG m nnn : m = V (voix), 000 à 060 (K4 Programmer's Reference, VG).");
            KfKnob(r, "vi", "ANTI-VOX", 0, 60, 1, "VI{v:3};", "VI;", @"^VI(?<v>\d{3});$", "raw", "VI nnn : 000 à 060 (K4 Programmer's Reference, VI).");
            KfKnob(r, "ml", "MON VOIX", 0, 100, 1, "ML2{v:3};", "ML2;", @"^ML2(?<v>\d{3});$", "pct", "ML m nnn : m = 2 (voix), 000 à 100 (niveau d'écoute d'émission) (K4 Programmer's Reference, ML).");
            KfKnob(r, "mlc", "MON CW", 0, 100, 1, "ML0{v:3};", "ML0;", @"^ML0(?<v>\d{3});$", "pct", "ML m nnn : m = 0 (CW), 000 à 100 (niveau de la tonalité d'émission) (K4 Programmer's Reference, ML).");
            KfKnob(r, "cw", "PITCH CW", 25, 95, 1, "CW{v:2};", "CW;", @"^CW(?<v>\d\d);$", "pitch10", "CW nn : tonalité CW, 25 à 95 (x 10 Hz) (K4 Programmer's Reference, CW).");
            KfKnob(r, "nbl", "NB NIVEAU", 0, 15, 1, "NB{v:2}1;", "NB;", @"^NB(?<v>\d\d)[01];$", "raw", "NB$ nnm : nn = niveau 0 à 15, m = 1 (le réglage met le NB en marche) (K4 Programmer's Reference, NB) ; touche NB (SW32), LEVEL = maintien.");
            KfKnob(r, "nrl", "NR NIVEAU", 0, 10, 1, "NR{v:2}1;", "NR;", @"^NR(?<v>\d\d)[01];$", "raw", "NR$ nnm : nn = niveau 0 à 10, m = 1 (le réglage met le NR en marche) (K4 Programmer's Reference, NR) ; touche NR (SW62), ADJ = maintien.");
            KfKnob(r, "ro", "RIT / XIT", -9990, 9990, 10, "RO{v:+4};", "RO;", @"^RO(?<v>[+-]\d{4});$", "sgn", "RO snnnn : décalage RIT / XIT en Hz, -9999 à +9999 (K4 Programmer's Reference, RO) ; RC remet à zéro.");
            // ---- voyants d'état
            KfLedRef(r, "l_sub", "SUB", "sb", "1", "green"); KfLedRef(r, "l_div", "DIV", "dv", "1", "green"); KfLedRef(r, "l_rit", "RIT", "rit", "1", "amber"); KfLedRef(r, "l_xit", "XIT", "xit", "1", "amber");
            KfLedRef(r, "l_split", "SPLIT", "split", "1", "blue"); KfLedRef(r, "l_na", "N.AUTO", "na", "1", "green");
            KfLed(r, "l_nb", "NB", "NB;", @"^NB\d\d(?<v>[01]);$", "NB$ nnm : m = 1 quand le NB est en marche (K4 Programmer's Reference, NB).");
            KfLed(r, "l_nr", "NR", "NR;", @"^NR\d\d(?<v>[01]);$", "NR$ nnm : m = 1 quand le NR est en marche (K4 Programmer's Reference, NR).");
            KfLed(r, "l_man", "N.MAN", "NM;", @"^NM\d{4}(?<v>[01]);$", "NM$ nnnnm : m = 1 quand le notch manuel est en marche (K4 Programmer's Reference, NM).");

            // ---- touches SW de la face avant (tap = appui court, hold = maintien)
            KfKeys(r, S4, new string[] {
                "k_m1|M1|SW17;|M1 RPT|SW162;", "k_m2|M2|SW51;|M2 RPT|SW163;", "k_m3|M3|SW18;|M3 RPT|SW164;", "k_m4|M4|SW52;|M4 RPT|SW165;", "k_rec|REC|SW19;|BANK|SW137;",
                "k_store|STORE|SW20;|AF REC|SW138;", "k_rcl|RCL|SW34;|AF PLAY|SW139;", "k_bset|B SET|SW44;|PF1|SW153;", "k_clr|CLR|SW64;|PF2|SW154;", "k_rit|RIT|SW54;|PF3|SW155;",
                "k_pre|PRE|SW61;|ATTN|SW141;", "k_nb|NB|SW32;|LEVEL|SW142;", "k_nr|NR|SW62;|ADJ|SW143;", "k_ntch|NTCH|SW31;|MANUAL|SW140;", "k_fil|FIL|SW33;|APF|SW144;",
                "k_xit|XIT|SW74;|PF4|SW156;", "k_fent|FREQ ENT|SW53;|SCAN|SW149;", "k_rate|RATE|SW73;|KHZ|SW150;", "k_locka|LOCK A|SW63;|LOCK B|SW151;", "k_sub|SUB|SW83;|DIV|SW152;",
                "k_ab|A/B|SW41;|SPLIT|SW145;", "k_a2b|A>B|SW72;|B>A|SW147;", "k_spot|SPOT|SW42;|AUTO|SW146;", "k_mode|MODE|SW43;|ALT|SW148;", "k_tune|TUNE|SW16;|TUNE LP|SW131;",
                "k_xmit|XMIT|SW30;|TEST|SW132;", "k_atut|ATU TUNE|SW40;|ATU|SW158;", "k_vox|VOX|SW50;|QSK|SW134;", "k_ant|ANT|SW60;|REM ANT|SW135;", "k_rxant|RX ANT|SW70;|SUB ANT|SW157;",
                "k_xmtr|XMTR|SW80;||", "k_filter|FILTER|SW81;||", "k_rfsql|RF/SQL|SW82;||", "k_mon|MON|SW128;||", "k_norm|NORM|SW129;||", "k_bal|BAL|SW130;||" });

            // ---------------------------------------------------------------------------------------------------- rangement
            // colonne A : alimentation / émission, molette, volumes
            int ay = 124;
            int b = KfBox(r, "f_pwr", "ALIMENTATION / ÉMISSION", 10, ay, 254, 112, 6, 38, "poff txtest", "lock lockb", "h60:ptt*2", "h46:tu*2", "at*2", "ant*2");
            KfFrame(r, "f_dial", "ACCORD", 10, b + 8, 254, 296);
            KfAt(r, "dial", 37, b + 8 + 28, 200, 200); KfAt(r, "step", 24, b + 8 + 28 + 208, 226, 44);
            int vy = b + 8 + 296 + 8;
            KfBox(r, "f_vol", "VOLUME (AF GAIN MAIN / SUB)", 10, vy, 254, 112, 6, 110, "af afsub");
            // colonne B : écran, mode, réception
            KfFrame(r, "f_scr", "ÉCRAN", 272, 124, 770, 332);
            KfAt(r, "fa", 286, 152, 364, 120); KfAt(r, "fb", 662, 152, 364, 120);
            KfAt(r, "sm", 286, 282, 480, 34); KfAt(r, "po", 286, 320, 480, 34); KfAt(r, "swr", 286, 358, 480, 34);
            KfAt(r, "alc", 778, 282, 248, 34); KfAt(r, "comp", 778, 320, 248, 34);
            string[][] led = new string[][] { new string[] { "l_tx", "l_sub", "l_div" }, new string[] { "l_rit", "l_xit", "l_split" }, new string[] { "l_nb", "l_nr", "l_na" }, new string[] { "l_man" } };
            for (int i = 0; i < led.Length; i++) for (int j = 0; j < led[i].Length; j++) KfAt(r, led[i][j], 778 + j * 86, 358 + i * 24, j == 2 ? 76 : 80, 20);
            KfFrame(r, "f_mode", "BANDE / MODE", 272, 464, 770, 256);
            KfAt(r, "band", 286, 492, 742, 44); KfAt(r, "md0", 286, 544, 742, 72); KfAt(r, "md1", 286, 624, 742, 40); KfAt(r, "dt", 286, 672, 742, 40);
            KfBox(r, "f_rx", "RÉCEPTION : PRÉAMPLI / ATT / AGC / APF / ANTENNES", 272, 728, 770, 100, 4, 76, "pre att agc*2 apf rxant rxantb");
            // colonne C : VFO, réglages, touches
            int cb = KfBox(r, "f_vfo", "VFO / RIT / XIT / SPLIT / MESSAGES", 1052, 124, 798, 120, 6, 40, "rit xit clr bset bi ln", "split a2b b2a swap sb dv", "bu bd na fx*2", "dvr*6");
            int kb = KfBox(r, "f_ext", "RÉGLAGES (POTENTIOMÈTRES)", 1052, cb + 8, 798, 90, 6, 110,
                "rf sql sqlsub mic pwr cp ks vg", "vi ml mlc bw cw nbl nrl ro");
            KfFrame(r, "f_keys", "TOUCHES DE LA FACE AVANT (appui court en haut, maintien en dessous)", 1052, kb + 8, 798, 0);
            int mb = KfKeyMatrix(r, 1066, kb + 8 + 28, 72, 5, 30, 22, new string[][] {
                new string[] { "k_m1", "k_m2", "k_m3", "k_m4", "k_rec", "k_store", "k_rcl", "k_bset", "k_clr", "k_rit" },
                new string[] { "k_pre", "k_nb", "k_nr", "k_ntch", "k_fil", "k_xit", "k_fent", "k_rate", "k_locka", "k_sub" },
                new string[] { "k_ab", "k_a2b", "k_spot", "k_mode", "k_tune", "k_xmit", "k_atut", "k_vox", "k_ant", "k_rxant" },
                new string[] { "k_xmtr", "k_filter", "k_rfsql", "k_mon", "k_norm", "k_bal" } });
            KfFrame(r, "f_keys", "TOUCHES DE LA FACE AVANT (appui court en haut, maintien en dessous)", 1052, kb + 8, 798, mb + 14 - (kb + 8));
            r.Notes.RemoveAll(delegate(string n) { return n.StartsWith("Elecraft K4 : face refaite d'après le manuel de programmation"); });
            r.Notes.Add("Elecraft K4 : face refaite d'après la photo de la face avant (brochure) et la commande SW du K4 Programmer's Reference (une touche = SWnnn;), mode K41 (K41; envoyé à la connexion : formats PA$ / RA$ / GT$ / NB$ / NR$ du K4). Jamais essayée sur le poste.");
        }

        // ---------------------------------------------------------------------------------------------------- Elecraft K3 / K3S, KX3, KX2
        // Touches : tables 7 (K3), 8 (KX3) et 8A (KX2) de la commande SWT / SWH du K3 / KX3 / KX2 Programmer's Reference rev. G5 (Manuels-CAT\k3g5.pdf, pages 25-26) ;
        // SWTnn = appui court, SWHnn = maintien. Faces d'après les manuels d'utilisation (E:\...\Elecraft\K3\K3_Owner's_Man_Rev_D5, kx3\KX3_Owners_manual_Rev_B4).
        static string[] KeysK3()
        {
            return new string[] {
                "k_bandm|BAND-|SWT09;|VOX|SWH09;", "k_bandp|BAND+|SWT10;|QSK|SWH10;", "k_modem|MODE-|SWT17;|ALT|SWH17;", "k_modep|MODE+|SWT18;|TEST|SWH18;", "k_menu|MENU|SWT14;|CONFIG|SWH14;",
                "k_xmit|XMIT|SWT16;|TUNE|SWH16;", "k_rxant|RX ANT|SWT25;||", "k_disp|DISP|SWT08;|METER|SWH08;", "k_atu|ATU TUNE|SWT19;|ATU|SWH19;", "k_ant|ANT|SWT26;|ANT NAME|SWH26;",
                "k_shift|SHIFT/LO|SWT58;|NORM|SWH58;", "k_width|WIDTH/HI|SWT59;|I/II|SWH59;", "k_spdmic|SPD/MIC|SWT57;|DELAY|SWH57;", "k_cmppwr|CMP/PWR|SWT56;|MON|SWH56;", "k_fent|FREQ ENT|SWT41;|SCAN|SWH41;",
                "k_fine|FINE|SWT49;|COARSE|SWH49;", "k_rate|RATE|SWT50;|LOCK|SWH50;", "k_sub|SUB|SWT48;|DIVRSTY|SWH48;", "k_ab|A/B|SWT11;|BSET|SWH11;", "k_rev|REV|SWT12;||",
                "k_a2b|A>B|SWT13;|SPLIT|SWH13;", "k_pre|PRE|SWT24;|ATT|SWH24;", "k_agc|AGC|SWT27;|OFF|SWH27;", "k_xfil|XFIL|SWT29;|DUAL PB|SWH29;", "k_nb|NB|SWT33;|LEVEL|SWH33;",
                "k_nr|NR|SWT34;|ADJ|SWH34;", "k_ntch|NTCH|SWT32;|MANUAL|SWH32;", "k_spot|SPOT|SWT42;|PITCH|SWH42;", "k_cwt|CWT|SWT40;|TEXT DEC|SWH40;", "k_afx|AFX|SWT43;|DATA MD|SWH43;",
                "k_vm|V>M|SWT15;|AF REC|SWH15;", "k_mv|M>V|SWT23;|AF PLAY|SWH23;", "k_m1|M1|SWT21;|M1 RPT|SWH21;", "k_m2|M2|SWT31;|M2 RPT|SWH31;", "k_m3|M3|SWT35;|M3 RPT|SWH35;",
                "k_m4|M4|SWT39;|M4 RPT|SWH39;", "k_rec|REC|SWT37;|MSG BANK|SWH37;", "k_rit|RIT|SWT45;|PF1|SWH45;", "k_xit|XIT|SWT47;|PF2|SWH47;", "k_clr|CLR|SWT53;||" };
        }
        static string[] KeysKx3()
        {
            return new string[] {
                "k_bandp|BAND+|SWT08;|RCL|SWH08;", "k_bandm|BAND-|SWT41;|STORE|SWH41;", "k_fent|FREQ ENT|SWT10;|SCAN|SWH10;", "k_msg|MSG|SWT11;|REC|SWH11;", "k_atut|ATU TUNE|SWT44;|ANT|SWH44;",
                "k_xmit|XMIT|SWT16;|TUNE|SWH16;", "k_afrf|AF/RF-SQL|SWT32;|MON|SWH32;", "k_pre|PRE|SWT19;|NR|SWH19;", "k_attn|ATTN|SWT27;|NB|SWH27;", "k_apf|APF|SWT20;|NTCH|SWH20;",
                "k_spot|SPOT|SWT28;|CWT|SWH28;", "k_cmp|CMP|SWT21;|PITCH|SWH21;", "k_dly|DLY|SWT29;|VOX|SWH29;", "k_pbt|PBT I/II|SWT33;|NORM|SWH33;", "k_keyer|KEYER/MIC|SWT34;|PWR|SWH34;",
                "k_mode|MODE|SWT14;|ALT|SWH14;", "k_data|DATA|SWT17;|TEXT|SWH17;", "k_rit|RIT|SWT18;|PF1|SWH18;", "k_rate|RATE|SWT12;|KHZ|SWH12;", "k_ab|A/B|SWT24;|REV|SWH24;",
                "k_a2b|A>B|SWT25;|SPLIT|SWH25;", "k_xit|XIT|SWT26;|PF2|SWH26;", "k_disp|DISP|SWT09;|MENU|SWH09;", "k_ofsb|OFS/B|SWT35;|CLR|SWH35;" };
        }
        static string[] KeysKx2()
        {
            return new string[] {
                "k_afmon|AF/MON|SWT32;|NB|SWH32;", "k_pre|PRE/ATT|SWT19;|NR|SWH19;", "k_fil|FIL|SWT27;|APF/AN|SWH27;", "k_atu|ATU|SWT20;|PFn|SWH20;", "k_xmit|XMIT|SWT16;|TUNE|SWH16;",
                "k_kyr|KEYER/MIC|SWT34;|PWR|SWH34;", "k_data|DATA|SWT26;|TEXT|SWH26;", "k_msg|MSG|SWT11;|REC|SWH11;", "k_rate|RATE|SWT41;|FREQ/LOCK|SWH41;", "k_mode|MODE|SWT08;|RCL|SWH08;",
                "k_band|BAND|SWT14;|STORE|SWH14;", "k_ab|A/B|SWT44;|A>B|SWH44;", "k_rit|RIT|SWT18;|SPLIT|SWH18;", "k_disp|DISP|SWT09;|MENU|SWH09;", "k_ofsb|OFS/B|SWT35;|CLR|SWH35;" };
        }

        static void KwFace_k3(RadioDef r, string key)
        {
            bool k3 = key == "k3", kx3 = key == "kx3", kx2 = key == "kx2"; string nm = k3 ? "K3" : (kx3 ? "KX3" : "KX2");
            string S3 = "K3 / KX3 / KX2 Programmer's Reference rev. G5 (Manuels-CAT\\k3g5.pdf), " + (k3 ? "table 7" : (kx3 ? "table 8" : "table 8A")) + " de SWT / SWH";
            string P3 = "K3 / KX3 / KX2 Programmer's Reference rev. G5 (Manuels-CAT\\k3g5.pdf)";
            KfDel(r, "f_ext", "f_rx");
            Ctl c = r.Find("lock"); if (c != null) { c.Label = k3 ? "LOCK A" : "LOCK"; c.Hint = "LK n : verrouillage du VFO A (" + P3 + ", LK)."; }
            c = r.Find("ptt"); if (c != null) c.Label = "ÉMISSION (XMIT)";
            c = r.Find("poff"); if (c != null) c.Label = "POWER (OFF)";
            c = r.Find("bu"); if (c != null) c.Label = "BAND ▲"; c = r.Find("bd"); if (c != null) c.Label = "BAND ▼";
            c = r.Find("a2b"); if (c != null) c.Label = "A ▶ B"; c = r.Find("swap"); if (c != null) c.Label = "A ⇄ B";
            KfAct(r, "txtune", "TUNE (XMIT maintenu)", "SWH16;", P3 + ", table des touches : maintien de XMIT = TUNE (SWH16) : émet une porteuse d'accord ; revenir en réception avec la touche ÉMISSION.");
            KfTog(r, "sb", k3 ? "SUB RX" : "DOUBLE ÉCOUTE", "SB{v};", "SB;", @"^SB(?<v>[01]);$", P3 + ", SB n : récepteur SUB (K3) ou double écoute (KX3 / KX2).");
            KfCho(r, "md1", "MODE B", true, k3 ? "LSB=1,USB=2,CW=3,FM=4,AM=5,DATA=6,CW-R=7,DATA-R=9" : (kx2 ? "LSB=1,USB=2,CW=3,AM=5,DATA=6,CW-R=7,DATA-R=9" : "LSB=1,USB=2,CW=3,FM=4,AM=5,DATA=6,CW-R=7,DATA-R=9"), "MD${v};", "MD$;", @"^MD\$(?<v>[1-9]);$", "MD$ : mode du VFO B (" + P3 + ", MD).");
            Ctl fb = r.Find("fb"); if (fb != null) fb.Ref = "md1";
            KfKnob(r, "ro", "RIT / XIT", -9990, 9990, 10, "RO{v:+4};", "RO;", @"^RO(?<v>[+-]\d{4});$", "sgn", "RO snnnn : décalage RIT / XIT en Hz, -9999 à +9999 (" + P3 + ", RO) ; RC remet à zéro.");
            if (k3)
            {
                KfTog(r, "es", "ESSB", "ES{v};", "ES;", @"^ES(?<v>[01]);$", P3 + ", ES n : mode ESSB (LSB ou USB seulement).");
                KfTog(r, "dv", "DIVERSITY", "DV{v};", "DV;", @"^DV(?<v>[01]);$", P3 + ", DV n : mode diversity (K3 avec sous-récepteur KRX3) ; maintien de SUB (SWH48).");
                KfKnob(r, "afsub", "AF SUB", 0, 255, 1, "AG${v:3};", "AG$;", @"^AG\$(?<v>\d{3});$", "pct", "AG$ nnn : 000 à 255, volume du récepteur SUB (" + P3 + ", AG).");
                KfKnob(r, "rfsub", "RF SUB", 0, 250, 1, "RG${v:3};", "RG$;", @"^RG\$(?<v>\d{3});$", "pct", "RG$ nnn : 000 à 250, gain RF du récepteur SUB (" + P3 + ", RG).");
                KfKnob(r, "sqsub", "SQL SUB", 0, 29, 1, "SQ${v:3};", "SQ$;", @"^SQ\$(?<v>\d{3});$", "pct", "SQ$ nnn : 000 à 029, squelch du récepteur SUB (" + P3 + ", SQ).");
            }
            if (kx3)
            {
                KfAct(r, "bu", "BAND ▲", "SWT08;", S3 + " : BAND+ = SWT08."); KfAct(r, "bd", "BAND ▼", "SWT41;", S3 + " : BAND- = SWT41.");
                KfAct(r, "swap", "A ⇄ B", "SWT24;", S3 + " : touche A/B = SWT24."); KfAct(r, "a2b", "A ▶ B", "SWT25;", S3 + " : touche A>B = SWT25."); KfAct(r, "spot", "SPOT", "SWT28;", S3 + " : touche SPOT = SWT28.");
            }
            if (kx2)
            {
                KfAct(r, "bu", "BAND", "SWT14;", S3 + " : touche BAND = SWT14 (bande suivante)."); KfAct(r, "swap", "A ⇄ B", "SWT44;", S3 + " : touche A/B = SWT44."); KfAct(r, "a2b", "A ▶ B", "SWH44;", S3 + " : maintien de A/B (A>B) = SWH44.");
            }
            // voyants d'état
            KfLedRef(r, "l_sub", k3 ? "SUB" : "DUAL", "sb", "1", "green"); KfLedRef(r, "l_rit", "RIT", "rit", "1", "amber"); KfLedRef(r, "l_xit", "XIT", "xit", "1", "amber"); KfLedRef(r, "l_split", "SPLIT", "split", "1", "blue");
            KfLedRef(r, "l_lock", "LOCK", "lock", "1", "red");
            if (k3) { KfLedRef(r, "l_vox", "VOX", "vox", "1", "green"); KfLedRef(r, "l_lnk", "LIEN", "lnk", "1", "green"); KfLedRef(r, "l_apf", "APF", "apf", "1", "green"); }
            else { KfLedRef(r, "l_apf", "APF", "apf", "1", "green"); }
            KfKeys(r, S3, k3 ? KeysK3() : (kx3 ? KeysKx3() : KeysKx2()));

            // ---------------------------------------------------------------------------------------------------- rangement
            int b = KfBox(r, "f_pwr", "ALIMENTATION / ÉMISSION", 10, 124, 254, 112, 6, 38, "poff lock", k3 ? "vox es" : "-", "h60:ptt*2", "txtune*2", k3 ? "ant*2" : "ant*2");
            if (!k3) { Ctl v = r.Find("vox"); }
            KfFrame(r, "f_dial", "ACCORD", 10, b + 8, 254, 296);
            KfAt(r, "dial", 37, b + 8 + 28, 200, 200); KfAt(r, "step", 24, b + 8 + 28 + 208, 226, 44);
            int vy = b + 8 + 296 + 8;
            KfBox(r, "f_vol", k3 ? "VOLUME (AF GAIN MAIN / SUB)" : "VOLUME (AF GAIN)", 10, vy, 254, 112, 6, 110, k3 ? "af afsub" : "af");
            KfFrame(r, "f_scr", "ÉCRAN", 272, 124, 770, 332);
            KfAt(r, "fa", 286, 152, 364, 120); KfAt(r, "fb", 662, 152, 364, 120);
            KfAt(r, "sm", 286, 282, 480, 34);
            if (k3) KfAt(r, "swr", 286, 320, 480, 34); else { KfAt(r, "po", 286, 320, 480, 34); KfAt(r, "swr", 286, 358, 480, 34); }
            string[][] led = k3 ? new string[][] { new string[] { "l_tx", "l_sub", "l_lnk" }, new string[] { "l_rit", "l_xit", "l_split" }, new string[] { "l_lock", "l_vox", "l_apf" } }
                                : new string[][] { new string[] { "l_tx", "l_sub", "l_apf" }, new string[] { "l_rit", "l_xit", "l_split" }, new string[] { "l_lock" } };
            for (int i = 0; i < led.Length; i++) for (int j = 0; j < led[i].Length; j++) KfAt(r, led[i][j], 778 + j * 86, 282 + i * 24, j == 2 ? 76 : 80, 20);
            KfFrame(r, "f_mode", "BANDE / MODE", 272, 464, 770, 256);
            KfAt(r, "band", 286, 492, 742, 44); KfAt(r, "md0", 286, 544, 742, 72); KfAt(r, "md1", 286, 624, 742, 40); KfAt(r, "dt", 286, 672, 742, 40);
            KfBox(r, "f_rx", "RÉCEPTION : PRÉAMPLI / ATT / AGC / NB / APF" + (k3 ? " / ANT RX" : ""), 272, 728, 770, 118, 4, 76, k3 ? "pre att agc nb apf rxant" : "pre att agc nb apf");
            int cb = KfBox(r, "f_vfo", "VFO / RIT / XIT / SPLIT", 1052, 124, 798, 120, 6, 40, "rit xit clr rup rdn " + (k3 ? "lnk" : "-"), "split swap a2b " + (k3 ? "sb dv" : "sb -") + (kx2 ? " -" : " spot"), kx2 ? "bu" : "bu bd");
            int kb = KfBox(r, "f_ext", "RÉGLAGES (POTENTIOMÈTRES)", 1052, cb + 8, 798, 90, 6, 110, k3 ? "rf rfsub sql sqsub mic pwr cp monil" : "rf sql mic pwr cp monil bw ks", k3 ? "bw ks ro" : "ro");
            string[][] mat = k3 ? new string[][] {
                new string[] { "k_bandm", "k_bandp", "k_modem", "k_modep", "k_menu", "k_xmit", "k_rxant", "k_disp", "k_atu", "k_ant" },
                new string[] { "k_shift", "k_width", "k_spdmic", "k_cmppwr", "k_fent", "k_fine", "k_rate", "k_sub", "k_ab", "k_rev" },
                new string[] { "k_a2b", "k_pre", "k_agc", "k_xfil", "k_nb", "k_nr", "k_ntch", "k_spot", "k_cwt", "k_afx" },
                new string[] { "k_vm", "k_mv", "k_m1", "k_m2", "k_m3", "k_m4", "k_rec", "k_rit", "k_xit", "k_clr" } }
              : (kx3 ? new string[][] {
                new string[] { "k_bandp", "k_bandm", "k_fent", "k_msg", "k_atut", "k_xmit", "k_afrf", "k_mode", "k_data", "k_disp" },
                new string[] { "k_pre", "k_attn", "k_apf", "k_spot", "k_cmp", "k_dly", "k_pbt", "k_keyer", "k_rit", "k_xit" },
                new string[] { "k_rate", "k_ab", "k_a2b", "k_ofsb" } }
              : new string[][] {
                new string[] { "k_band", "k_mode", "k_data", "k_msg", "k_xmit", "k_kyr", "k_afmon", "k_pre", "k_fil", "k_atu" },
                new string[] { "k_ab", "k_rit", "k_rate", "k_disp", "k_ofsb" } });
            KfFrame(r, "f_keys", "TOUCHES DE LA FACE AVANT (appui court en haut, maintien en dessous)", 1052, kb + 8, 798, 0);
            int mb = KfKeyMatrix(r, 1066, kb + 8 + 28, 72, 5, 30, 22, mat);
            KfFrame(r, "f_keys", "TOUCHES DE LA FACE AVANT (appui court en haut, maintien en dessous)", 1052, kb + 8, 798, mb + 14 - (kb + 8));
            r.Notes.Add("Elecraft " + nm + " : face refaite d'après la face avant du poste : touches = commandes SWTnn; (appui court) / SWHnn; (maintien) de la " + (k3 ? "table 7" : (kx3 ? "table 8" : "table 8A")) + " du Programmer's Reference rev. G5. Jamais essayée sur le poste.");
        }

        // ---------------------------------------------------------------------------------------------------- Elecraft K2
        // Source : K2 / KIO2 Programmer's Reference rev. E (liste des commandes du K2 : AN, GT, LK, NB, PA, RA, RT, XT, FT, KS, PC, SQ...). Pas de commande d'émulation de touches vérifiée pour le K2 : seules les commandes à état sont proposées.
        static void KwFace_k2(RadioDef r)
        {
            const string P2 = "K2 / KIO2 Programmer's Reference rev. E (recherche-kenwood-elecraft.md §12)";
            KfDel(r, "f_ext", "f_rx");
            KfTog(r, "nb", "NB", "NB{v};", "NB;", @"^NB(?<v>[01])0?;$", P2 + ", NB n : 0 / 1 (réponse étendue NBnm en mode K22).");
            KfTog(r, "pre", "PRÉAMPLI", "PA{v};", "PA;", @"^PA(?<v>[01]);$", P2 + ", PA n : 0 / 1.");
            KfTog(r, "att", "ATT", "RA{v:2};", "RA;", @"^RA(?<v>\d\d);$", P2 + ", RA nn : 00 / 01.");
            Ctl a = r.Find("att"); if (a != null) { a.OnVal = "01"; a.OffVal = "00"; }
            KfCho(r, "agc", "AGC", true, "FAST=002,SLOW=004", "GT{v:3};", "GT;", @"^GT(?<v>\d{3});$", P2 + ", GT nnn : 002 rapide, 004 lent.");
            KfLedRef(r, "l_rit", "RIT", "rit", "1", "amber"); KfLedRef(r, "l_xit", "XIT", "xit", "1", "amber"); KfLedRef(r, "l_split", "SPLIT", "split", "1", "blue"); KfLedRef(r, "l_lock", "LOCK", "lock", "1", "red");
            Ctl pt = r.Find("ptt"); if (pt != null) pt.Label = "ÉMISSION (XMIT)";
            int b = KfBox(r, "f_pwr", "ÉMISSION", 10, 124, 254, 112, 6, 38, "h60:ptt*2", "lock split", "ant*2");
            KfFrame(r, "f_dial", "ACCORD", 10, b + 8, 254, 296);
            KfAt(r, "dial", 37, b + 8 + 28, 200, 200); KfAt(r, "step", 24, b + 8 + 28 + 208, 226, 44);
            KfFrame(r, "f_scr", "ÉCRAN", 272, 124, 770, 320);
            KfAt(r, "fa", 286, 152, 364, 120); KfAt(r, "fb", 662, 152, 364, 120); KfAt(r, "sm", 286, 282, 480, 34);
            if (r.Find("bigmeter") == null)
            {   // S-mètre à aiguille comme celui du FT-2000 (image de l'afficheur, aiguille redessinée) : en réception le signal S
                Ctl t = new Ctl(); t.K = Kind.Gauge; t.Id = "bigmeter"; t.Label = t.DLabel = "S-MÈTRE"; t.Local = true; t.X = t.DX = 286; t.Y = t.DY = 282; t.W = t.DW = 480; t.H = t.DH = 148;
                t.DSet = t.DRead = t.DParse = t.DItems = ""; t.DOnVal = "1"; t.DOffVal = "0"; t.Hint = "Grand S-mètre à aiguille (clic droit dessus pour revenir à la barre ; clic gauche = fonction suivante)."; r.C.Add(t);
            }
            string[][] led = new string[][] { new string[] { "l_tx", "l_rit" }, new string[] { "l_xit", "l_split" }, new string[] { "l_lock" } };
            for (int i = 0; i < led.Length; i++) for (int j = 0; j < led[i].Length; j++) KfAt(r, led[i][j], 778 + j * 86, 282 + i * 24, 80, 20);
            KfFrame(r, "f_mode", "BANDE / MODE", 272, 452, 770, 190);
            KfAt(r, "band", 286, 480, 742, 44); KfAt(r, "md0", 286, 532, 742, 72);
            KfBox(r, "f_rx", "RÉCEPTION : NB / PRÉAMPLI / ATT / AGC", 272, 650, 770, 118, 4, 76, "nb pre att agc*2");
            int cb = KfBox(r, "f_vfo", "RIT / XIT", 1052, 124, 798, 120, 6, 40, "rit xit clr rup rdn");
            int kb = KfBox(r, "f_ext", "RÉGLAGES (POTENTIOMÈTRES)", 1052, cb + 8, 798, 90, 6, 110, "sql pwr ks");
            // ---- touches de la face avant : SW nn; (tableau 3 du manuel : appui court nn, maintien nn + 16 ; chiffres du clavier = RATE 0, MODE 1, A/B 2, A=B 3, PRE/ATT 4, AGC 5, XFIL 6, RIT 7, XIT 8, MSG 9)
            const string SW = "K2 / KIO2 Programmer's Reference rev. E, commande SW (tables 3 à 5)";
            KfKeys(r, SW, new string[] {
                "k_bandp|BAND+|SW01;|RCL|SW17;", "k_bandm|BAND-|SW03;|STORE|SW19;", "k_disp|DISPLAY|SW02;|RF/ALC|SW18;", "k_ant|ANT 1/2|SW04;|TUNE|SW20;", "k_menu|MENU|SW05;|EDIT|SW21;",
                "k_nbk|NB|SW06;|LEVEL|SW22;", "k_rate|RATE|SW07;|LOCK|SW23;", "k_mode|MODE|SW08;|VOX|SW24;",
                "k_ab|A/B|SW09;|REV|SW25;", "k_a2b|A=B|SW10;|SPLIT|SW26;", "k_pre|PRE/ATT|SW11;|SPOT|SW27;", "k_agck|AGC|SW12;|CW RV|SW28;", "k_xfil|XFIL|SW13;|AFIL|SW29;",
                "k_ritk|RIT|SW14;|PF1|SW30;", "k_xitk|XIT|SW15;|PF2|SW31;", "k_msg|MSG|SW16;|REC|SW32;",
                "k_fine|FINE RIT|SW33;||", "k_fent|FREQ ENT|SW34;||", "k_pwrm|PUISS. AV/RÉF|SW35;||", "k_agcof|AGC ON/OFF|SW36;||", "k_xfst|XFIL/AFIL ÉTAT|SW37;||", "k_notch|NOTCH (KDSP2)|SW80;||", "k_nred|NR (KDSP2)|SW81;||" });
            KfFrame(r, "f_keys", "TOUCHES DE LA FACE AVANT (appui court en haut, maintien en dessous)", 1052, kb + 8, 798, 0);
            int mb = KfKeyMatrix(r, 1066, kb + 8 + 28, 84, 8, 30, 22, new string[][] {
                new string[] { "k_bandp", "k_bandm", "k_menu", "k_nbk", "k_disp", "k_ant", "k_rate", "k_mode" },
                new string[] { "k_ab", "k_a2b", "k_pre", "k_agck", "k_xfil", "k_ritk", "k_xitk", "k_msg" } });
            string[] ex = { "k_fine", "k_fent", "k_pwrm", "k_agcof", "k_xfst", "k_notch", "k_nred" };
            for (int i = 0; i < ex.Length; i++) KfAt(r, ex[i], 1066 + (i % 8) * 92, mb + 8 + (i / 8) * 34, 84, 30);
            KfCho(r, "menusel", "MENU : ENTRÉE DIRECTE", false, "ST L=38,ST P=39,T-R=40,INP=41,RPT=42,IAB=43,SSBA=44,SSBC=45,LCD=46,GRPH=47,OPT=48,ATU=49,RANT=50,CAL=51,PF1=52,PF2=53,SLCH=54,RATES=55,DOT=56,FPLY=57,PORT=58,SPLT=59,Po28=60,RTTY=61,RTC=62,RIT=63,ACC=64,AT2=65,PA=66,TRN1=67,TRN2=68,TRN3=69", "SW{v:2};", "", "", SW + ", table 5 : sélection directe d'une entrée du menu ; ensuite MENU / EDIT / BAND+ / BAND- règlent la valeur.");
            KfAt(r, "menusel", 1066, mb + 8 + 38, 360, 56);
            KfFrame(r, "f_keys", "TOUCHES DE LA FACE AVANT (appui court en haut, maintien en dessous)", 1052, kb + 8, 798, mb + 8 + 38 + 56 + 14 - (kb + 8));
            r.Notes.Add("Elecraft K2 : face refaite d'après la face avant du poste ; touches = commande SW nn; du KIO2 Programmer's Reference rev. E (tables 3 à 5, lu dans le PDF officiel) : appui court nn, maintien nn+16, déduit de la mise en page du tableau ; S-mètre à aiguille du FT-2000 ; AF GAIN / RF GAIN non pilotables par CAT (manuel). Jamais essayée sur le poste.");
        }
    }
}
