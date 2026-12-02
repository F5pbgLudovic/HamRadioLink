using System;
using System.Collections.Generic;

namespace HamRadioLink
{
    // Faces avant des anciens Kenwood (groupe kw3) : TS-850S, 450S, 690S, 50S, 60S, 790, 711, 811, 930S, 940S, 950S/SDX, 440S, 140S, 680S.
    // Appelées APRÈS KwPack (voir KwFace.cs) : on reconstruit les cadres et on replace les éléments comme sur le vrai poste (blocs de gauche à droite : émission, affichage,
    // mémoire / filtres, mode, accord, fonctions, RIT / XIT, bande).
    // Sources des commandes : TS-450S / 690S « External Control Instruction Manual » (tableau des commandes, 21 p.), TS-790A/E « External Control Instruction Manual » (24 p.) ;
    // TS-850S : liste des fonctions du chapitre 4-15 du manuel d'utilisation (IF-232C) + même tableau que TS-450S ; autres postes : jeu de commandes déjà présent (famille IF-232C), rien d'ajouté sans manuel.
    public static partial class Radios
    {
        sealed class KwO
        {
            public string Name = "";
            public bool Aip, Rm, Scan, Voice, Pitch, Mc, Lock, UpDn, Fine, Tone, Tn;   // commandes présentes (manuel)
            public string Order = "mem,mode,dial,fn,rit";                              // blocs de la rangée du bas, de gauche à droite (réel)
            public string Bands = ""; public bool BandKeys;                            // touches de bande : dans la rangée (BandKeys) ou en bas
            public string Modes = ""; public int SmMax = 30; public string ExtraCat = "";
            public string Titre = "";
        }

        static Ctl KwT(RadioDef r, string id, string label, string set, string read, string parse, string hint)
        {
            KDel(r, id); Ctl c = new Bld(r).Tog(id, label, 0, 0, 100, 48, set, read, parse); c.Hint = hint; return c;
        }
        static Ctl KwA(RadioDef r, string id, string label, string set, string hint)
        {
            KDel(r, id); Ctl c = new Bld(r).Act(id, label, 0, 0, 100, 48, set); c.Hint = hint; return c;
        }
        static Ctl KwC(RadioDef r, string id, string label, string items, string set, string read, string parse, string hint)
        {
            KDel(r, id); Ctl c = new Bld(r).Row(id, label, 0, 0, 100, 48, 1, items, set, read, parse); c.Hint = hint; return c;
        }
        static Ctl KwK(RadioDef r, string id, string label, int min, int max, string set, string read, string parse, string hint)
        {
            KDel(r, id); Ctl c = new Bld(r).Knob(id, label, 0, 0, 90, 110, min, max, set, read, parse, "raw"); c.Hint = hint; return c;
        }
        static Ctl KwM(RadioDef r, string id, string label, int max, string read, string parse, string hint)
        {
            KDel(r, id); Ctl c = new Bld(r).Meter(id, label, 0, 0, 480, 34, max, read, parse, "pct", true); c.Hint = hint; return c;
        }
        static Ctl KwSz(Ctl c, int w, int h) { if (c != null) { c.W = w; c.H = h; } return c; }
        static Ctl KwFr(RadioDef r, string id, string title, int x, int y, int w, int h)
        {
            Ctl f = new Bld(r).Frame(id, title, x, y, w, h); return f;
        }
        // range les éléments dans un cadre, de gauche à droite avec retour à la ligne ; null = retour à la ligne forcé ; rend le bas atteint
        static int KwFlow(Ctl fr, int gap, params Ctl[] items)
        {
            int x0 = fr.X + 14, x = x0, y = fr.Y + 28, rowH = 0, maxX = fr.X + fr.W - 14;
            foreach (Ctl c in items)
            {
                if (c == null) { if (rowH > 0) { x = x0; y += rowH + gap; rowH = 0; } continue; }
                if (c.Hidden) continue;
                if (x > x0 && x + c.W > maxX) { x = x0; y += rowH + gap; rowH = 0; }
                c.X = x; c.Y = y; x += c.W + gap; if (c.H > rowH) rowH = c.H;
            }
            return y + rowH;
        }
        static void KwPlace(Ctl c, int x, int y, int w, int h) { if (c != null) { c.X = x; c.Y = y; c.W = w; c.H = h; } }
        static void KwFinish(RadioDef r)
        {
            // cadres d'abord (peints sous les touches)
            List<Ctl> fl = r.C.FindAll(delegate(Ctl c) { return c.K == Kind.Frame; });
            r.C.RemoveAll(delegate(Ctl c) { return c.K == Kind.Frame; }); r.C.InsertRange(0, fl);
        }
        static void KwNote(RadioDef r, string s) { r.Notes.Add(s); }

        // ---------------------------------------------------------------------------------------------------- face « HF ancien » commune
        static void KwStd(RadioDef r, KwO o)
        {
            // cadres existants reconstruits (mêmes ids)
            r.C.RemoveAll(delegate(Ctl c) { return c.K == Kind.Frame; });
            Bld b = new Bld(r);
            r.Notes.RemoveAll(delegate(string n) { return n.StartsWith("ancien poste") || n.StartsWith("face avant de TS-480 réduite"); });
            // ---- éléments communs : échelle du S-mètre, bandes, modes
            Ctl sm = r.Find("sm");
            if (sm != null && o.SmMax > 0) { sm.Max = o.SmMax; sm.Hint = "SM; (sans paramètre) : 0000 à " + o.SmMax.ToString("0000") + " (manuel TS-450S / 690S, format 22 ; même jeu IF-232C pour les autres anciens Kenwood)."; }
            Ctl band = r.Find("band"); if (band != null && o.Bands.Length > 0) band.Items = o.Bands;
            Ctl md = r.Find("md0"); if (md != null && o.Modes.Length > 0) md.Items = o.Modes;

            // ---- commandes de la face réelle qui ont une commande au manuel
            Ctl aip = o.Aip ? KwT(r, "aip", "AIP", "MX{v};", "MX;", @"^MX(?<v>[01]);$", "AIP (Advanced Intercept Point) : MX P1 0/1 (manuel TS-450S / 690S, p. 14).") : null;
            Ctl meter = o.Rm ? KwC(r, "meter", "METER", "SWR=1,ALC=3,COMP=6", "RM{v};", "RM;", @"^RM(?<v>[0-9])\d{4};$", "Touche METER : RM P1 choisit la mesure d'émission (0 aucune, 1 ROS, 3 ALC, 6 compression en dB) (manuel TS-450S / 690S, p. 16).") : null;
            Ctl scan = o.Scan ? KwT(r, "scan", "SCAN", "SC{v};", "SC;", @"^SC(?<v>[01]);$", "SC P1 0/1 : balayage (manuel TS-450S / 690S, p. 18).") : null;
            Ctl voice = o.Voice ? KwA(r, "voice", "VOICE", "VR1;", "VR : annonce vocale de la fréquence ; demande l'option VS-2 (manuel TS-450S / 690S, p. 19 ; condition indiquée : mode FM).") : null;
            Ctl mc = o.Mc ? KwK(r, "mch", "M.CH", 0, 99, "MC1{v:2};", "", "", "MC P1 P2 : P1 = banque (« MC109; » = banque 1, canal 09 ; le TS-450S / 690S n'a pas besoin de banque), P2 = canal mémoire sur 2 chiffres ; pas de commande de lecture (manuel TS-450S / 690S, p. 4 et 12).") : null;
            Ctl pitch = o.Pitch ? KwK(r, "pitch", "PITCH", 0, 8, "PT{v:2};", "PT;", @"^PT(?<v>\d\d);$", "PT : hauteur CW 00 (grave) à 08 (aigu) (manuel TS-450S / 690S, p. 15).") : null;
            Ctl tn = o.Tn ? KwK(r, "tn", "SOUS-TON", 1, 38, "TN{v:2};", "TN;", @"^TN(?<v>\d\d);$", "TN : numéro de la fréquence de sous-tonalité 01 à 38 (67,0 Hz à 250,3 Hz) (liste des fonctions TS-850S, 4-15 ; format 14 du manuel TS-790).") : null;
            Ctl fine = o.Fine ? KwT(r, "fine", "FINE", "FS{v};", "FS;", @"^FS(?<v>[01]);$", "FS P1 0/1 : pas fin du VFO (manuel TS-450S / 690S, p. 10).") : null;
            Ctl tone = o.Tone ? KwT(r, "tone", "TONE", "TO{v};", "TO;", @"^TO(?<v>[01]);$", "TO P1 0/1 : sous-tonalité d'émission (manuel TS-450S / 690S, p. 19 ; condition indiquée : mode FM).") : null;
            Ctl lk = o.Lock ? KwT(r, "lock", "F.LOCK", "LK{v};", "LK;", @"^LK(?<v>[01]);$", "LK P1 0/1 : verrouillage de la fréquence (manuel TS-450S / 690S, p. 12).") : null;
            Ctl up = null, dn = null;
            if (o.UpDn)
            {
                up = KwA(r, "up", "▲ UP", "UP;", "UP : comme la touche UP du micro (manuel TS-450S / 690S, p. 8).");
                dn = KwA(r, "dn", "▼ DOWN", "DN;", "DN : comme la touche DOWN du micro (manuel TS-450S / 690S, p. 8).");
            }
            if (o.Rm)
            {
                KDel(r, "swr", "alc", "comp");
                KwM(r, "swr", "ROS", 30, "RM1;RM;", @"^RM1(?<v>\d{4});$", "RM1; choisit la mesure ROS puis RM; la lit (manuel TS-450S / 690S, p. 16) ; 0000 à 0030.");
                KwM(r, "alc", "ALC", 30, "RM3;RM;", @"^RM3(?<v>\d{4});$", "RM3; choisit l'ALC puis RM; la lit ; 0000 à 0030.");
                KwM(r, "comp", "COMP", 30, "RM6;RM;", @"^RM6(?<v>\d{4});$", "RM6; choisit la compression (dB) puis RM; la lit ; 0000 à 0030.");
            }

            // ---------------- rangée du haut : émission | affichage
            const int Y1 = 124, H1 = 190;
            Ctl fp = b.Frame("f_pwr", "ÉMISSION", 10, Y1, 230, H1);
            Ctl ptt = r.Find("ptt"); KwSz(ptt, 202, 96);
            KwFlow(fp, 8, ptt, null, aip);
            Ctl fs = b.Frame("f_scr", "AFFICHAGE", 250, Y1, 1600, H1);
            int ty = Y1 + 28;
            KwPlace(r.Find("sm"), 264, ty, 480, 34);
            if (o.Rm) { KwPlace(r.Find("swr"), 264, ty + 38, 480, 34); KwPlace(r.Find("alc"), 264, ty + 76, 480, 34); KwPlace(r.Find("comp"), 264, ty + 114, 480, 34); }
            KwPlace(r.Find("fa"), 754, ty, 590, 148); KwPlace(r.Find("fb"), 1354, ty, 330, 148);
            Ctl ltx = r.Find("l_tx"); if (o.Rm) KwPlace(ltx, 1700, ty, 110, 26); else KwPlace(ltx, 264, ty + 42, 110, 26);

            // ---------------- rangée du bas : de gauche à droite comme sur la face réelle
            const int Y2 = Y1 + H1 + 10, H2 = 406; int x = 10;
            foreach (string blk in o.Order.Split(','))
            {
                int w;
                if (blk == "mem")
                {
                    w = 330; Ctl f = b.Frame("f_mem", o.Voice || o.Scan ? "MESURE / SCAN / VOIX" : "MESURE / MÉMOIRE", x, Y2, w, H2);
                    KwSz(meter, 302, 48); KwSz(scan, 146, 48); KwSz(voice, 146, 48);
                    KwFlow(f, 8, meter, null, scan, voice, null, mc, pitch, tn);
                }
                else if (blk == "mode")
                {
                    w = 250; Ctl f = b.Frame("f_mode", "MODE", x, Y2, w, H2);
                    int n = md != null ? md.ItemList.Length : 4; int rows = Math.Max(1, (n + 1) / 2);
                    if (md != null) { md.Rows = rows; md.Row = true; KwPlace(md, x + 14, Y2 + 28, w - 28, 364); }
                }
                else if (blk == "dial")
                {
                    w = 360; b.Frame("f_dial", "ACCORD", x, Y2, w, H2);
                    KwPlace(r.Find("dial"), x + 30, Y2 + 28, 300, 300); KwPlace(r.Find("step"), x + 14, Y2 + 338, 332, 56);
                }
                else if (blk == "fn")
                {
                    w = 360; Ctl f = b.Frame("f_fn", "FONCTIONS", x, Y2, w, H2);
                    Ctl fr = KwSz(r.Find("fr"), 332, 48), ft = KwSz(r.Find("ft"), 332, 48);
                    if (fr != null) fr.Items = "RX A=0,RX B=1,RX MEM=2"; if (ft != null) ft.Items = "TX A=0,TX B=1,TX MEM=2";
                    bool nomem = o.Order.IndexOf("mem") < 0;
                    KwSz(lk, 160, 48); KwSz(fine, 160, 48); KwSz(tone, 160, 48); KwSz(up, 160, 56); KwSz(dn, 160, 56);
                    if (nomem) { KwSz(scan, 160, 48); KwSz(mc, 90, 110); }
                    KwFlow(f, 8, fr, null, ft, null, lk, nomem ? scan : null, fine, tone, null, up, dn, null, nomem ? mc : null);
                }
                else if (blk == "rit")
                {
                    w = 368; Ctl f = b.Frame("f_vfo", "RIT / XIT", x, Y2, w, H2);
                    KwFlow(f, 8, KwSz(r.Find("rit"), 108, 48), KwSz(r.Find("xit"), 108, 48), KwSz(r.Find("clr"), 108, 48), null, KwSz(r.Find("rup"), 108, 48), KwSz(r.Find("rdn"), 108, 48));
                }
                else if (blk == "bandk")
                {
                    w = 300; b.Frame("f_band", "BANDE", x, Y2, w, H2);
                    if (band != null) { band.Rows = 5; band.Row = true; KwPlace(band, x + 14, Y2 + 28, w - 28, 364); }
                }
                else if (blk == "rx")
                {
                    w = 420; Ctl f = b.Frame("f_rx", "RÉCEPTION / ÉMISSION", x, Y2, w, H2);
                    Ctl a1 = KwSz(r.Find("af"), 90, 110), a2 = KwSz(r.Find("rf"), 90, 110), a3 = KwSz(r.Find("sql"), 90, 110), a4 = KwSz(r.Find("mic"), 90, 110);
                    KwFlow(f, 8, a1, a2, a3, a4);
                }
                else continue;
                x += w + 10;
            }
            if (!o.BandKeys && band != null)
            {
                b.Frame("f_bnd", "BANDE (fréquence type de chaque bande)", 10, Y2 + H2 + 10, 1200, 100);
                band.Rows = 1; band.Row = true; KwPlace(band, 24, Y2 + H2 + 10 + 28, 1172, 56);
            }
            KwFinish(r);
        }

        // ---------------------------------------------------------------------------------------------------- les postes
        const string KW_BANDS_HF = "1.8=00001840000|00,3.5=00003573000|01,5=00005357000|02,7=00007074000|03,10=00010136000|04,14=00014074000|05,18=00018100000|06,21=00021074000|07,24.9=00024915000|08,28=00028074000|09";
        const string KW_BANDS_HF6 = KW_BANDS_HF + ",50=00050313000|10";

        static void KwFace_ts850(RadioDef r)
        {
            KwO o = new KwO(); o.Aip = o.Rm = o.Scan = o.Voice = o.Pitch = o.Mc = o.Lock = o.UpDn = o.Tn = true; o.Bands = KW_BANDS_HF;
            KwStd(r, o);
            r.CatExtra = (r.CatExtra ?? "") + "\nRM|METER SELECT / READ|RMP1;|RM;|P1 0 none, 1 SWR, 3 ALC, 6 dB COMP ; réponse RMP1P2P2P2P2 (manuel TS-450S/690S, p.16)\nFS|FINE STEP|FSP1;|FS;|manuel TS-450S/690S p.10 (non listé dans les fonctions du TS-850S)";
            KwNote(r, "TS-850S : face refaite comme le vrai poste (manuel d'utilisation p. 9-15) : émission / affichage en haut, puis mémoire-filtres, mode, accord, fonctions, RIT-XIT ; commandes d'après le chapitre 4-15 (IF-232C) et le tableau TS-450S/690S ; sans CAT (non reprises) : POWER, DIM, VOX, FULL/SEMI, HIGH BOOST, THRU/AUTO, AT TUNE, AGC, PROC, MONI, ATT, 8.83/455, touches 1-9, TF-SET, A=B, 1 MHz, NOTCH, NB, potentiomètres AF/RF/SQL/MIC/PWR/KEY SPEED/SLOPE");
        }
        static void KwFace_ts450(RadioDef r)
        {
            KwO o = new KwO(); o.Aip = o.Rm = o.Scan = o.Voice = o.Pitch = o.Mc = o.Lock = o.UpDn = o.Fine = o.Tone = true; o.Bands = KW_BANDS_HF;
            KwStd(r, o);
            r.CatExtra = (r.CatExtra ?? "") + "\nFL|FILTER SELECT|FLP1P1P1P2P2P2;|FL;|P1 = filtre 8,83 MHz, P2 = filtre 455 kHz (manuel TS-450S/690S p.9)\nFS|FINE STEP|FSP1;|FS;|manuel p.10\nRM|METER SELECT / READ|RMP1;|RM;|manuel p.16\nTO|TONE ON/OFF|TOP1;|TO;|manuel p.19";
            KwNote(r, "TS-450S : face refaite d'après le manuel (p. 14-20) et l'« External Control » (tableau complet de 25 commandes) ; filtres 8,83 / 455 kHz (FL, deux paramètres de 3 chiffres selon le mode) laissés au catalogue « Ajouter » ; sans CAT : POWER, VOX, ATT, SEND/REC, THRU/AUTO, clavier 1-9, TF-SET, A/B, M/V, SPLIT, A=B, 1 MHz, AIP/NOTCH/AGC/NB/PROC (AIP repris : MX), potentiomètres");
        }
        static void KwFace_ts690(RadioDef r)
        {
            KwO o = new KwO(); o.Aip = o.Rm = o.Scan = o.Voice = o.Pitch = o.Mc = o.Lock = o.UpDn = o.Fine = o.Tone = true; o.Bands = KW_BANDS_HF6;
            KwStd(r, o);
            r.CatExtra = (r.CatExtra ?? "") + "\nFL|FILTER SELECT|FLP1P1P1P2P2P2;|FL;|P1 = filtre 8,83 MHz, P2 = filtre 455 kHz (manuel TS-450S/690S p.9)\nFS|FINE STEP|FSP1;|FS;|manuel p.10\nRM|METER SELECT / READ|RMP1;|RM;|manuel p.16\nTO|TONE ON/OFF|TOP1;|TO;|manuel p.19";
            KwNote(r, "TS-690S : même face que le TS-450S (manuel commun « TS-450S/690S » et External Control commun) plus la bande 50 MHz (TS-690S seulement)");
        }
    }
}
