using System;
using System.Collections.Generic;

namespace HamRadioLink
{
    // Suite de KwFace_kw3.cs : TS-50S / 60S, TS-790, TS-711 / 811, TS-930S / 940S / 950S / 950SDX, TS-440S / 140S / 680S.
    public static partial class Radios
    {
        const string KW_BANDS_2M = "144.0=00144000000|15,144.2=00144200000,145.0=00145000000,146.0=00146000000,147.0=00147000000";
        const string KW_BANDS_70 = "430=00430000000|16,432.2=00432200000,435=00435000000,438=00438000000,440=00440000000,446=00446000000";
        const string KW_NOCAT = "poste sans manuel CAT dans le dossier : seuls les éléments du jeu IF-232C déjà présents sont conservés (FA FB FR FT MD RT XT RU RD RC SM TX RX), les autres touches de la face réelle n'ont pas de commande vérifiée (catalogue « Ajouter » seulement)";

        static void KwFace_ts50(RadioDef r) { KwFace_ts5060(r, false); }
        static void KwFace_ts60(RadioDef r) { KwFace_ts5060(r, true); }
        static void KwFace_ts5060(RadioDef r, bool six)
        {
            KwO o = new KwO(); o.Scan = o.Lock = o.Mc = o.UpDn = true; o.SmMax = 0; o.Order = "rx,mode,dial,fn,rit";
            o.Bands = six ? KW_BANDS_HF6 : KW_BANDS_HF; o.Modes = "LSB=1,USB=2,CW=3,FM=4,AM=5,CW-R=7";
            KwStd(r, o);
            foreach (string id in new string[] { "scan", "lock", "mch", "up", "dn" }) { Ctl c = r.Find(id); if (c != null) c.Hint += " Famille IF-232C / IF-10D : non vérifié sur le TS-" + (six ? "60S" : "50S") + " (pas de manuel de commandes dans le dossier)."; }
            KwNote(r, "TS-" + (six ? "60S" : "50S") + " : face refaite d'après le manuel (chap. 2 : POWER, AT TUNE, AIP/ATT, NB, AF, SQL, RIT, IF SHIFT, touches RIT / SCAN / CLR / M.IN / M>V / M/V / F.LOCK / MHz / UP-DOWN / A/B / SPLIT / A=B / SSB-CW / FM-AM) ; reprises avec commande : A/B (FR/FT), RIT, XIT, SCAN, F.LOCK, canal mémoire, UP/DOWN, modes, AF/RF/SQL/MIC (catalogue « A VERIFIER ») ; les autres touches n'ont pas de commande vérifiée");
        }

        // ---------------------------------------------------------------------------------------------------- TS-790A/E (manuel External Control)
        static void KwFace_ts790(RadioDef r)
        {
            r.C.RemoveAll(delegate(Ctl c) { return c.K == Kind.Frame; });
            Bld b = new Bld(r); r.MaxFreq = 1300000000;
            r.Notes.RemoveAll(delegate(string n) { return n.StartsWith("ancien poste") || n.StartsWith("face avant de TS-480 réduite"); });
            KDel(r, "fr", "ft");   // FR / FT n'existent pas sur le TS-790 : le manuel donne FN (VFO A / B / mémoire / appel), SP (split) et DC (destination principal / sub)
            Ctl sm = r.Find("sm"); if (sm != null) { sm.Label = "S (SUB)"; sm.Max = 15; sm.Hint = "SM; : S-mètre du récepteur SUB, 0000 à 0015 (manuel TS-790A/E External Control, p. 18 ; format 22 : 0000 MIN à 0015 MAX)."; }
            Ctl md = r.Find("md0"); if (md != null) { md.Items = "LSB=1,USB=2,CW=3,CWN=7,FM=4"; md.Hint = "MD P1 : 1 LSB, 2 USB, 3 CW, 4 FM, 7 CWN (manuel TS-790A/E, format 2, p. 6)."; }
            Ctl band = r.Find("band"); if (band != null) { band.Items = "144=00144000000|15,430=00430000000|16,1200 (UT-10)=01296000000|11"; band.Hint = "Fréquences types des bandes 2 m / 70 cm / 23 cm (option UT-10)."; }
            Ctl ptt = r.Find("ptt");
            Ctl dc = KwC(r, "dc", "DESTINATION", "PRINCIPAL=0,SUB=1", "DC{v};", "DC;", @"^DC(?<v>[01]);$", "DC P1 : destination (0 principal, 1 sub) (manuel TS-790A/E, p. 9, format 21).");
            Ctl fn = KwC(r, "fn", "FONCTION", "VFO A=0,VFO B=1,MEM=2,CALL=3", "FN{v};", "FN;", @"^FN(?<v>[0-3]);$", "FN P1 : 0 VFO A, 1 VFO B, 2 mémoire, 3 appel (manuel TS-790A/E, p. 10, format 3).");
            Ctl sp = KwT(r, "split", "SPLIT", "SP{v};", "SP;", @"^SP(?<v>[01]);$", "SP P1 0/1 : split (manuel TS-790A/E, p. 19).");
            Ctl st = KwT(r, "stepon", "STEP", "ST{v};", "ST;", @"^ST(?<v>[01]);$", "ST P1 0/1 : fonction pas (STEP) (manuel TS-790A/E, p. 19).");
            Ctl lk = KwT(r, "lock", "F.LOCK", "LK{v};", "LK;", @"^LK(?<v>[01]);$", "LK P1 0/1 : verrouillage (manuel TS-790A/E, p. 12).");
            Ctl mt = KwT(r, "mute", "MUTE", "MT{v};", "MT;", @"^MT(?<v>[01]);$", "MT P1 0/1 : coupure du son (MUTE) (manuel TS-790A/E, p. 14).");
            Ctl alt = KwT(r, "alt", "ALT 1200", "LT{v};", "LT;", @"^LT(?<v>[01]);$", "LT P1 0/1 : verrouillage automatique de l'accord (ALT, option UT-10 1200 MHz) (manuel TS-790A/E, p. 12).");
            Ctl up = KwA(r, "up", "▲ UP", "UP;", "UP : comme la touche UP du micro (manuel TS-790A/E, p. 9).");
            Ctl dn = KwA(r, "dn", "▼ DOWN", "DN;", "DN : comme la touche DOWN du micro (manuel TS-790A/E, p. 9).");
            Ctl scan = KwT(r, "scan", "SCAN", "SC{v};", "SC;", @"^SC(?<v>[01]);$", "SC P1 0/1 : balayage (manuel TS-790A/E, p. 18).");
            Ctl voice = KwA(r, "voice", "VOICE", "VR1;", "VR : annonce vocale ; demande l'option VS-2 (manuel TS-790A/E, p. 21).");
            Ctl mc = KwK(r, "mch", "M.CH", 0, 99, "MC1{v:2};", "", "", "MC P1 P2 : P1 = banque (« MC109; » = banque 1, canal 09), P2 = canal sur 2 chiffres ; pas de commande de lecture (manuel TS-790A/E, p. 3 et 13).");
            Ctl tone = KwT(r, "tone", "TONE", "TO{v};", "TO;", @"^TO(?<v>[01]);$", "TO P1 0/1 : sous-tonalité d'émission (manuel TS-790A/E, p. 20).");
            Ctl ct = KwT(r, "ctcss", "CTCSS", "CT{v};", "CT;", @"^CT(?<v>[01]);$", "CT P1 0/1 : décodeur CTCSS (manuel TS-790A/E, p. 8).");
            Ctl tn = KwK(r, "tn", "TONE n°", 1, 38, "TN{v:2};", "TN;", @"^TN(?<v>\d\d);$", "TN : numéro de la fréquence de sous-tonalité 01 à 38 (67,0 à 250,3 Hz) (manuel TS-790A/E, p. 20).");
            Ctl cn = KwK(r, "cn", "CTCSS n°", 1, 38, "CN{v:2};", "CN;", @"^CN(?<v>\d\d);$", "CN : numéro de la fréquence CTCSS 01 à 38 (manuel TS-790A/E, p. 8 ; le 97,4 Hz ne sert pas au décodage).");
            Ctl os = KwC(r, "offset", "DÉCALAGE RELAIS", "SIMPLEX=0,+=1,-=2", "OS{v};", "OS;", @"^OS(?<v>[0-2]);$", "OS P1 : 0 simplex, 1 décalage +, 2 décalage - (manuel TS-790A/E, p. 15, format 13).");
            Ctl busy = b.LedRd("l_busy", "BUSY", 0, 0, 110, 26, "BY;", @"^BY(?<v>[01])\d?;$", "green"); busy.Hint = "BY : indicateur BUSY (manuel TS-790A/E, p. 7, format 20).";

            const int Y1 = 124, H1 = 190;
            Ctl fp = b.Frame("f_pwr", "ÉMISSION", 10, Y1, 230, H1);
            KwSz(ptt, 202, 96); KwSz(dc, 202, 48); KwFlow(fp, 8, ptt, null, dc);
            b.Frame("f_scr", "AFFICHAGE", 250, Y1, 1600, H1);
            int ty = Y1 + 28;
            KwPlace(sm, 264, ty, 480, 34); KwPlace(r.Find("l_tx"), 264, ty + 42, 110, 26); KwPlace(busy, 384, ty + 42, 110, 26);
            KwPlace(r.Find("fa"), 754, ty, 590, 148); KwPlace(r.Find("fb"), 1354, ty, 330, 148);
            const int Y2 = Y1 + H1 + 10, H2 = 406; int x = 10;
            // mode
            Ctl fm = b.Frame("f_mode", "MODE", x, Y2, 250, H2);
            if (md != null) { md.Rows = 5; md.Row = true; KwPlace(md, x + 14, Y2 + 28, 222, 364); }
            x += 260;
            b.Frame("f_dial", "ACCORD", x, Y2, 360, H2); KwPlace(r.Find("dial"), x + 30, Y2 + 28, 300, 300); KwPlace(r.Find("step"), x + 14, Y2 + 338, 332, 56); x += 370;
            Ctl ff = b.Frame("f_fn", "FONCTIONS", x, Y2, 360, H2);
            KwSz(fn, 332, 48); KwSz(sp, 160, 48); KwSz(st, 160, 48); KwSz(lk, 160, 48); KwSz(mt, 160, 48); KwSz(alt, 160, 48); KwSz(up, 160, 56); KwSz(dn, 160, 56);
            KwFlow(ff, 8, fn, null, sp, st, null, lk, mt, null, alt, null, up, dn); x += 370;
            Ctl ft = b.Frame("f_tone", "MÉMOIRE / TONALITÉ", x, Y2, 340, H2);
            KwSz(tone, 150, 48); KwSz(ct, 150, 48); KwSz(os, 308, 48); KwSz(scan, 150, 48); KwSz(voice, 150, 48);
            KwFlow(ft, 8, tone, ct, null, os, null, scan, voice, null, tn, cn, mc); x += 350;
            Ctl fv = b.Frame("f_vfo", "RIT / XIT", x, Y2, 368, H2);
            KwFlow(fv, 8, KwSz(r.Find("rit"), 108, 48), KwSz(r.Find("xit"), 108, 48), KwSz(r.Find("clr"), 108, 48), null, KwSz(r.Find("rup"), 108, 48), KwSz(r.Find("rdn"), 108, 48));
            if (band != null) { b.Frame("f_bnd", "BANDE (fréquence type de chaque bande)", 10, Y2 + H2 + 10, 700, 100); band.Rows = 1; band.Row = true; KwPlace(band, 24, Y2 + H2 + 38, 672, 56); }
            KwFinish(r);
            r.CatExtra = (r.CatExtra ?? "") + "\nBY|BUSY||BY;|manuel TS-790A/E p.7\nCN|CTCSS NUMBER|CNP1P1;|CN;|01 à 38 (p.8)\nCT|CTCSS ON/OFF|CTP1;|CT;|p.8\nDC|DESTINATION CODE|DCP1;|DC;|0 principal, 1 sub (p.9)\nFN|FUNCTION|FNP1;|FN;|0 VFO A, 1 VFO B, 2 MEM, 3 CALL (p.10)\nLT|AUTO LOCK TUNE|LTP1;|LT;|p.12\nMT|MUTE|MTP1;|MT;|p.14\nOS|OFFSET|OSP1;|OS;|0 simplex, 1 +, 2 - (p.15)\nSP|SPLIT|SPP1;|SP;|p.19\nST|STEP|STP1;|ST;|p.19\nTO|TONE|TOP1;|TO;|p.20";
            KwNote(r, "TS-790A/E : face refaite d'après le manuel d'utilisation (face avant, p. 8-15) et l'« External Control » (commandes AI BY CN CT DC DN/UP FA/FB FN ID IF LK LT MC MD MR MT MW OS RC RD/RU RT RX/TX SC SM SP ST TN TO VR) ; FR / FT retirés (absents du manuel : FN + SP à la place) ; modes LSB USB CW CWN FM ; SM = S-mètre SUB ; sans CAT : POWER, MAIN/SUB mute, AF/SQL principal et sub, MIC, PWR, IF SHIFT, ATT 144, AGC, NB, PROC, MHz, BAND, clavier, OFFSET/TONE/REV/CTCSS en touches mémoire");
        }

        // ---------------------------------------------------------------------------------------------------- TS-711 / 811
        static void KwFace_ts711(RadioDef r) { KwO o = new KwO(); o.SmMax = 0; o.Order = "mode,dial,fn,rit"; o.Bands = KW_BANDS_2M; o.Modes = "LSB=1,USB=2,CW=3,FM=4,AM=5"; KwStd(r, o); KwNote(r, "TS-711 (2 m tous modes) : face refaite comme le vrai poste (mode, accord, A/B, RIT / XIT, bande 144) ; " + KW_NOCAT); }
        static void KwFace_ts811(RadioDef r) { KwO o = new KwO(); o.SmMax = 0; o.Order = "mode,dial,fn,rit"; o.Bands = KW_BANDS_70; o.Modes = "LSB=1,USB=2,CW=3,FM=4,AM=5"; KwStd(r, o); KwNote(r, "TS-811 (70 cm tous modes) : face refaite comme le vrai poste (mode, accord, A/B, RIT / XIT, bande 430) ; " + KW_NOCAT); }

        // ---------------------------------------------------------------------------------------------------- TS-930S / 940S / 950S / 950SDX / 440S / 140S / 680S
        static void KwFace_ts930(RadioDef r) { KwFace_hf(r, "TS-930S", "mode,dial,fn,bandk,rit", true, KW_BANDS_HF, "LSB=1,USB=2,CW=3,FM=4,AM=5,FSK=6"); }
        static void KwFace_ts940(RadioDef r) { KwFace_hf(r, "TS-940S", "mode,dial,fn,bandk,rit", true, KW_BANDS_HF + ",29=00029000000", "LSB=1,USB=2,CW=3,FM=4,AM=5,FSK=6"); }
        static void KwFace_ts950(RadioDef r) { KwFace_hf(r, "TS-950S", "mode,dial,fn,bandk,rit", true, KW_BANDS_HF, "LSB=1,USB=2,CW=3,FM=4,AM=5,FSK=6"); }
        static void KwFace_ts950sdx(RadioDef r) { KwFace_hf(r, "TS-950SDX", "mode,dial,fn,bandk,rit", true, KW_BANDS_HF, "LSB=1,USB=2,CW=3,FM=4,AM=5,FSK=6"); }
        static void KwFace_ts440(RadioDef r) { KwFace_hf(r, "TS-440S", "mode,dial,fn,rit", false, KW_BANDS_HF, "LSB=1,USB=2,CW=3,FM=4,AM=5,FSK=6"); }
        static void KwFace_ts140(RadioDef r) { KwFace_hf(r, "TS-140S", "mode,dial,fn,rit", false, KW_BANDS_HF, "LSB=1,USB=2,CW=3,FM=4,AM=5,FSK=6"); }
        static void KwFace_ts680(RadioDef r) { KwFace_hf(r, "TS-680S", "mode,dial,fn,rit", false, KW_BANDS_HF6, "LSB=1,USB=2,CW=3,FM=4,AM=5,FSK=6"); }
        static void KwFace_hf(RadioDef r, string name, string order, bool keys, string bands, string modes)
        {
            KwO o = new KwO(); o.SmMax = 0; o.Order = order; o.BandKeys = keys; o.Bands = bands; o.Modes = modes; KwStd(r, o);
            KwNote(r, name + " : face refaite comme le vrai poste (mode, accord, A/B, RIT / XIT, " + (keys ? "touches de bande à droite du cadran" : "bande en bas") + ") ; " + KW_NOCAT);
        }
    }
}
