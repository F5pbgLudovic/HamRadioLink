using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace HamRadioLink
{
    // Faces avant et catalogues CI-V des anciens Icom (groupe icom-b, 2026-12-02).
    // SOURCE UNIQUE des commandes : « CI-V Reference Manual » Icom 1993 (Manuels-CAT\CIV_manual_1993_v3.pdf), tableaux 4-1 à 4-3 (p. 4-1 à 4-3) et § 7-1 à 7-15 ;
    // colonnes relevées sur le PDF : [IC-735] [IC-R7000] [IC-575 / 275 / 375 / 475 / 1275] [IC-751 / 751A / 761 / R71] [IC-271 / 471 / 1271] [IC-725 / 726 / 728 / 729] (tableau 4-1)
    // et [IC-781] [R9000] [IC-765] [IC-970] [R72] [R7100] [IC-737] (tableaux 4-2 / 4-3) ; scan 0E : § 7-11 (IC-725, 726, 737, 765, 575, 275, 375, 475, 1275, 970 : sous-commandes 00 et 01 ;
    // IC-735, 751, 761, 271, 471 : pas de commande de balayage) ; antenne 12 : § 7-14 (IC-737 : 00 = ANT 1, 01 = ANT 2).
    // IC-775 / 775DSP : tableau « COMMAND TABLE » p. 20 du manuel d'utilisation (modes, VFO MAIN / SUB, dualwatch, mémoires, balayage, split, [TS], antenne, 17 = manipulateur).
    // Les anciens postes n'ont AUCUNE commande de niveau (14), de mètre (15), de PTT (1C) ni de préampli / AGC / NB (16) : leur face ne porte que ce que le poste accepte.
    public static partial class Radios
    {
        class OS { public string Key, Modes, Tok, Src; public int Mem; public OS(string key, string modes, string tok, int mem, string src) { Key = key; Modes = modes; Tok = tok; Mem = mem; Src = src; } }
        const string M5 = "LSB=00,USB=01,CW=03,AM=02,FM=05", M4 = "LSB=00,USB=01,CW=03,FM=05", M6 = "LSB=00,USB=01,CW=03,RTTY=04,AM=02,FM=05";
        static Dictionary<string, OS> oldSpecs;
        static Dictionary<string, OS> OldSpecs()
        {
            if (oldSpecs != null) return oldSpecs;
            Dictionary<string, OS> d = new Dictionary<string, OS>();
            string T41 = "tableau 4-1 du manuel CI-V 1993", T42 = "tableaux 4-2 / 4-3 du manuel CI-V 1993";
            // groupe [IC-735] : 07 00 / 01, 08, 08 mc, 09, 0A (ni 0B, ni scan, ni split)
            d["ic735"] = new OS("ic735", M5, "vfo mem mch mw m2v", 12, T41);
            // groupe [IC-751 / 751A / 761] : 07 seul (« Selects VFO mode »), mémoires, pas de scan ni de split
            d["ic751"] = new OS("ic751", M6, "vfom mem mch mw m2v", 32, T41); d["ic761"] = new OS("ic761", M6, "vfom mem mch mw m2v", 0, T41);
            // groupe [IC-271 / 471] : 07 seul, mémoires, décalage de relais 0C / 0D, pas de scan
            d["ic271"] = new OS("ic271", M4, "vfom mem mch mw m2v offs", 0, T41); d["ic471"] = new OS("ic471", M4, "vfom mem mch mw m2v offs", 0, T41);
            // groupe [IC-575 / 275 / 375 / 475 / 1275] : 07 00 / 01, mémoires + 0B, décalage 0C / 0D, scan 0E 00 / 01
            string g3 = "vfo mem mch mw m2v mclr offs scan p12", g3c = g3 + " call";   // canaux spéciaux 08 0100 = P1, 0101 = P2 (tous), 0102 = CALL (IC-275 / 375 / 475 ; l'IC-575 n'a pas de canal d'appel : tableau 6-3 du manuel CI-V)
            d["ic575"] = new OS("ic575", M5, g3, 0, T41); d["ic275"] = new OS("ic275", M4, g3c, 0, T41); d["ic375"] = new OS("ic375", M4, g3c, 0, T41);
            d["ic475"] = new OS("ic475", M4, g3c, 0, T41); d["ic1275"] = new OS("ic1275", M4, g3, 0, T41);
            // groupe [IC-725 / 726 / 728 / 729] : 07 00 / 01 / A0, mémoires + 0B, scan 0E 00 / 01, split 0F 00 / 01
            string g6 = "vfo a2b mem mch mw m2v mclr scan split";
            d["ic725"] = new OS("ic725", M5, g6, 26, T41); d["ic726"] = new OS("ic726", M5, g6, 26, T41); d["ic728"] = new OS("ic728", M5, g6, 26, T41); d["ic729"] = new OS("ic729", M5, g6, 26, T41);
            d["ic737"] = new OS("ic737", M5, "vfo a2b mem mch mw m2v scan split ant", 0, T42);       // 737 : pas de 0B (colonne absente du tableau 4-2), antenne 12 00 / 01
            d["ic765"] = new OS("ic765", M6, "vfo a2b mem mch mw m2v mclr scan split", 0, T42);
            d["ic781"] = new OS("ic781", M6, "vfo a2b swp dw mem mch mw m2v mclr scan split", 0, T42);
            d["ic970"] = new OS("ic970", M4, "vfo a2b swp ms mem mch mw m2v mclr offs scan split dup", 0, T42);
            // IC-821H : tableau « COMMAND TABLE » p. 42 du manuel d'utilisation (CW normal 03 01, CW étroit 03 02, 07 00 / 01 / A0 / B0 / D0 / D1, 0B, 0C / 0D, 0E, 0F 00 / 01 / 10 / 11 / 12, canaux spéciaux P1 0100, P2 0101, CALL 0102)
            string M821 = "LSB=00,USB=01,CW=0301|03,CW-N=0302,FM=05", g821 = "vfo a2b swp ms mem mch mw m2v mclr offs scan split dup p12 call", s821 = "tableau CI-V p. 42 du manuel d'utilisation de l'IC-821H";
            d["ic821h"] = new OS("ic821h", M821, g821, 0, s821);
            d["ic820h"] = new OS("ic820h", M821, g821, 0, "table CI-V de l'IC-821H (même famille ; manuel de l'IC-820H non disponible, à confirmer)");
            // IC-910H : tableau CI-V p. 78-79 du manuel d'utilisation (texte complet, voir IcOld910)
            d["ic910h"] = new OS("ic910h", "LSB=00,USB=01,CW=03,FM=05|04", "vfo a2b swp ms mem mch mw m2v mclr offs scan split dup", 0, "tableau CI-V p. 78-79 du manuel d'utilisation de l'IC-910H");
            // IC-707 / IC-736 / IC-738 / IC-78 : AUCUN tableau CI-V disponible (manuels d'utilisation sans tableau) ; jeu limité d'après les définitions Hamlib (rigs/icom/ic707.c, ic736.c, ic738.c, ic78.c : fonctions / niveaux / opérations de VFO / scan déclarés) : source secondaire, à confirmer sur le poste
            string h707 = "source secondaire : définition Hamlib rigs/icom/ic707.c (aucun tableau CI-V disponible)";
            d["ic707"] = new OS("ic707", M5, "vfo a2b mem mch mw m2v scan split", 32, h707);
            d["ic736"] = new OS("ic736", M5, "vfo a2b mem mch mw m2v scan split", 99, "source secondaire : définition Hamlib rigs/icom/ic736.c (aucun tableau CI-V disponible)");
            d["ic738"] = new OS("ic738", M5, "vfo a2b mem mch mw m2v scan split", 99, "source secondaire : définition Hamlib rigs/icom/ic738.c (aucun tableau CI-V disponible)");
            d["ic78"] = new OS("ic78", "LSB=00,USB=01,AM=02,CW=03,CW-R=07,RTTY=04,RTTY-R=08", "vfo mem mch scan x78", 99, "manuel d'utilisation de l'IC-78 (A-5658H-1EX) p. 41-42, tableau des commandes CI-V (19 commandes)");
            d["ic775"] = new OS("ic775", M6, "swp a2bs dw mem mch mw m2v mclr scan split ts ant", 0, "tableau CI-V p. 20 du manuel d'utilisation de l'IC-775DSP");
            oldSpecs = d; return d;
        }
        static bool IcOldHas(string key) { return OldSpecs().ContainsKey(key); }
        static bool HasTok(OS o, string t) { return (" " + o.Tok + " ").IndexOf(" " + t + " ") >= 0; }

        // catalogue « Ajouter » : chaque commande du poste (ligne « cmd|sous-cmd|données|nom|notes »)
        internal static void OldCatalogs(Dictionary<string, string> d)
        {
            foreach (KeyValuePair<string, OS> kv in OldSpecs())
            {
                OS o = kv.Value; StringBuilder sb = new StringBuilder("\n"); IM m = null; foreach (IM x in IcomModels()) if (x.Key == o.Key) m = x;
                int nb = m != null ? m.Digits / 2 : 5;
                sb.Append("00||BCD ").Append(nb).Append(" bytes|Transfer operating frequency (transceive)|" + o.Src + "\n");
                sb.Append("01||mode|Transfer operating mode (transceive)|" + o.Src + "\n");
                sb.Append("02||none|Read band edge frequencies|" + o.Src + "\n");
                sb.Append("03||none|Read operating frequency|" + o.Src + "\n");
                sb.Append("04||none|Read operating mode|" + o.Src + "\n");
                sb.Append("05||BCD ").Append(nb).Append(" bytes|Write operating frequency|" + o.Src + "\n");
                sb.Append("06||mode|Write operating mode (00 LSB, 01 USB, 02 AM, 03 CW, 04 RTTY, 05 FM)|" + o.Src + "\n");
                if (HasTok(o, "vfom")) sb.Append("07||none|Select VFO mode|" + o.Src + "\n");
                if (HasTok(o, "vfo")) { sb.Append("07|00|none|Select VFO A|" + o.Src + "\n"); sb.Append("07|01|none|Select VFO B|" + o.Src + "\n"); }
                if (HasTok(o, "a2b")) sb.Append("07|A0|none|VFO A = VFO B|" + o.Src + "\n");
                if (HasTok(o, "a2bs")) sb.Append("07|B1|none|MAIN = SUB|" + o.Src + "\n");
                if (HasTok(o, "swp")) sb.Append("07|B0|none|Exchange VFO A / VFO B (MAIN / SUB)|" + o.Src + "\n");
                if (HasTok(o, "dw")) { sb.Append("07|C0|none|Dualwatch OFF|" + o.Src + "\n"); sb.Append("07|C1|none|Dualwatch ON|" + o.Src + "\n"); }
                if (HasTok(o, "ms")) { sb.Append("07|D0|none|Access MAIN band|" + o.Src + "\n"); sb.Append("07|D1|none|Access SUB band|" + o.Src + "\n"); }
                if (HasTok(o, "mem")) sb.Append("08||BCD 1 byte 00~99 or none|Select MEMORY mode / memory channel (special channels 0100 = P1, 0101 = P2, 0102 = CALL on some models)|" + o.Src + "\n");
                if (HasTok(o, "mw")) sb.Append("09||none|Memory write|" + o.Src + "\n");
                if (HasTok(o, "m2v")) sb.Append("0A||none|Memory channel to VFO|" + o.Src + "\n");
                if (HasTok(o, "mclr")) sb.Append("0B||none|Memory clear|" + o.Src + "\n");
                if (HasTok(o, "offs")) { sb.Append("0C||none|Read offset frequency (BCD 3 bytes, 100 Hz)|" + o.Src + "\n"); sb.Append("0D||BCD 3 bytes|Write offset frequency|" + o.Src + "\n"); }
                if (HasTok(o, "scan")) { sb.Append("0E|00|none|Scan stop|" + o.Src + "\n"); sb.Append("0E|01|none|Programmed / memory scan start|" + o.Src + "\n"); }
                if (HasTok(o, "split")) { sb.Append("0F|00|none|Split OFF|" + o.Src + "\n"); sb.Append("0F|01|none|Split ON|" + o.Src + "\n"); }
                if (HasTok(o, "dup")) { sb.Append("0F|10|none|Simplex|" + o.Src + "\n"); sb.Append("0F|11|none|DUP-|" + o.Src + "\n"); sb.Append("0F|12|none|DUP+|" + o.Src + "\n"); }
                if (HasTok(o, "ts")) { sb.Append("10|00|none|[TS] OFF (10 Hz step)|" + o.Src + "\n"); sb.Append("10|01|none|[TS] ON (1-10 kHz steps)|" + o.Src + "\n"); }
                if (HasTok(o, "ant")) { sb.Append("12|00|none|Select [ANT 1]|" + o.Src + "\n"); sb.Append("12|01|none|Select [ANT 2]|" + o.Src + "\n"); }
                if (o.Key == "ic775") sb.Append("17||ASCII|Electronic keyer input (A-Z, 0-9, / ? . - ( ) and space)|" + o.Src + "\n");
                if (HasTok(o, "x78")) foreach (string l in new string[] { "11||1 byte|Attenuator (00 OFF, 20 = 20 dB)", "14|01|BCD 2 bytes 0000~0255|AF level", "14|02|BCD 2 bytes 0000~0255|RF gain level", "14|03|BCD 2 bytes 0000~0255|Squelch level", "15|01|1 byte|Read squelch open / close", "15|02|BCD 2 bytes 0000~0255|S-meter level", "16|02|1 byte|Pre-amp (00 OFF, 01)", "19|00|none|Read ID", "16|22|1 byte|Noise blanker (00 / 01)", "16|44|1 byte|Speech compressor (00 / 01)" }) sb.Append(l).Append('|').Append(o.Src).Append('\n');
                if (o.Key == "ic910h") Cat910(sb, o.Src);
                d[o.Key] = sb.ToString();
            }
        }

        // ---- IC-910H : tout le tableau CI-V du manuel d'utilisation (p. 78-79), moins les lignes déjà produites par les jetons
        static void Cat910(StringBuilder sb, string src)
        {
            string[] L = {
                "0E|D0|none|Set scan resume OFF", "0E|D3|none|Set scan resume ON",
                "10||BCD 1 byte|Tuning step: 00 1 Hz, 01 10 Hz, 02 50 Hz, 03 100 Hz, 04 1 kHz, 05 5 kHz, 06 6.25 kHz, 07 10 kHz, 08 12.5 kHz, 09 20 kHz, 10 25 kHz, 11 100 kHz",
                "11||1 byte|Attenuator: 00 OFF, 10 / 20 / 30 ON",
                "13|00|none|Announce all S-meter levels, displayed frequency and mode (speech)", "13|01|none|Announce displayed frequency (speech)", "13|02|none|Announce operating mode (speech)",
                "14|01|BCD 2 bytes 0000~0255|[AF] level (128 = center)", "14|02|BCD 2 bytes 0000~0255|[RF GAIN] level", "14|03|BCD 2 bytes 0000~0255|[SQL] level",
                "14|04|BCD 2 bytes 0000~0255|[IF SHIFT] level (128 = center)", "14|06|BCD 2 bytes 0000~0255|Noise reduction level (0 = 0 %, 255 = 100 %)",
                "14|09|BCD 2 bytes 0000~0255|CW pitch (0 = 300 Hz, 255 = 900 Hz)", "14|0A|BCD 2 bytes 0000~0255|[RF PWR] level", "14|0B|BCD 2 bytes 0000~0255|[MIC GAIN] level",
                "14|0C|BCD 2 bytes 0000~0255|Key speed (0 = 6 wpm, 255 = 60 wpm)", "14|0E|BCD 2 bytes 0000~0255|Mic compressor level (0 = 0 %, 255 = 100 %)", "14|0F|BCD 2 bytes 0000~0255|Break-in delay (0 = 2.0 s, 255 = 13.0 s)",
                "15|01|1 byte|Read squelch condition (open / closed)", "15|02|BCD 2 bytes 0000~0255|Read S-meter level",
                "16|02|1 byte|Pre-amp (0 OFF, 1 ON)", "16|12|1 byte|AGC (0 slow, 1 fast)", "16|22|1 byte|Noise blanker (0 OFF, 1 ON)", "16|40|1 byte|Noise reduction level (0 OFF, 1-15 ON)",
                "16|41|1 byte|Auto notch filter (0 OFF, 1 ON)", "16|42|1 byte|Subaudible tone (0 OFF, 1 ON)", "16|43|1 byte|Tone squelch (0 OFF, 1 ON)", "16|44|1 byte|Mic compressor (0 OFF, 1 ON)",
                "16|46|1 byte|VOX (0 OFF, 1 ON)", "16|47|1 byte|Break-in (0 OFF, 1 ON)", "16|4A|1 byte|AFC (0 OFF, 1 ON)",
                "19|00|none|Read the transceiver ID",
                "1A|00|see manual|Read / write memory channel", "1A|01|see manual|Set satellite memory", "1A|02|BCD 2 bytes 0000~0255|VOX gain level", "1A|03|BCD 2 bytes|VOX delay (0 = 0 s, 20 = 2.0 s)",
                "1A|04|BCD 2 bytes 0000~0255|Anti-VOX level", "1A|05|BCD 2 bytes 0000~0255|Attenuation level setting (as printed in the manual)", "1A|06|1 byte|RIT (0 OFF, 1 ON, 2 Sub dial)",
                "1A|07|1 byte|Satellite mode (0 OFF, 1 ON)", "1A|08|1 byte|Simple bandscope (0 OFF, 1 ON)" };
            foreach (string l in L) sb.Append(l).Append('|').Append(src).Append('\n');
        }

        static Ctl OKnob(Bld b, string id, string label, int x, int y, int min, int max, string cmd, string hint)
        {
            string cc = cmd.Substring(0, 4); Ctl c = b.Knob(id, label, x, y, 96, 108, min, max, cc + "{v:4};", cc + ";", "^" + cc + @"(?<v>\d{4});$", "raw"); c.Hint = hint; c.Period = 4000; return c;
        }
        static Ctl OTog(Bld b, string id, string label, int x, int y, string cmd, string hint)
        {
            Ctl c = b.Tog(id, label, x, y, 108, 44, cmd + "{v};", cmd + ";", "^" + cmd + @"(?<v>0[01]);$", "01", "00"); c.Hint = hint; c.Period = 4000; return c;
        }
        // IC-910H : niveaux 14 xx, mètres 15 xx, fonctions 16 xx, 1A xx, 10 / 11 (manuel d'utilisation p. 78-79) ; aucune commande 1C (pas de PTT par CI-V), ni 21 (RIT par 1A 06)
        static void IcOld910(RadioDef r, Bld b, IM m)
        {
            string src = "manuel de l'IC-910H p. 78-79"; Ctl c;
            r.Notes.Add("IC-910H : FM = code 05 (le tableau du manuel p. 79 imprime « 04 Set FM » : 05 est le code standard, 04 est reconnu en lecture) ; pas de commande 1C (PTT / tuner) ni 21 (RIT : 1A 06) dans le tableau du manuel");
            Ctl fa = r.Find("fa"); fa.H = 110; fa.Label = "BANDE ACTIVE (MAIN / SUB)";
            c = b.Meter("sm", "S", 24, 270, 800, 34, 241, "1502;", @"^1502(?<v>\d{4});$", "s", false); c.Hint = "Niveau du signal 15 02 : BCD 2 octets 0000-0255 (échelle exacte non donnée par le manuel).";
            b.LedRd("l_busy", "SQUELCH", 840, 274, 110, 26, "1501;", @"^1501(?<v>0[01]);$", "green").Hint = "État du squelch 15 01 (" + src + ").";
            b.Frame("f_lvl", "NIVEAUX", 360, 524, 1490, 150); int x = 374;
            string[][] kn = { new string[] { "af", "AF", "1401", "[AF] 14 01 : 0000 = sens anti-horaire, 0128 = centre, 0255 = sens horaire." }, new string[] { "rf", "RF", "1402", "[RF GAIN] 14 02 : 0000 à 0255." }, new string[] { "sql", "SQL", "1403", "[SQL] 14 03 : 0000 à 0255." },
                new string[] { "ifs", "IF SHIFT", "1404", "[IF SHIFT] 14 04 : 0000 à 0255, centre 0128." }, new string[] { "nrl", "NR niv.", "1406", "Niveau de réduction de bruit 14 06 : 0000 = 0 %, 0255 = 100 %." }, new string[] { "kp", "TONALITÉ", "1409", "Tonalité CW 14 09 : 0000 = 300 Hz, 0255 = 900 Hz." },
                new string[] { "pwr", "PUISSANCE", "140A", "[RF PWR] 14 0A : 0000 à 0255." }, new string[] { "mic", "MIC", "140B", "[MIC GAIN] 14 0B : 0000 à 0255." }, new string[] { "ks", "VITESSE", "140C", "Vitesse du manipulateur 14 0C : 0000 = 6 wpm, 0255 = 60 wpm." },
                new string[] { "compl", "COMP niv.", "140E", "Niveau du compresseur 14 0E : 0000 = 0 %, 0255 = 100 %." }, new string[] { "bkd", "BK DÉLAI", "140F", "Délai du break-in 14 0F : 0000 = 2,0 s, 0255 = 13,0 s." } };
            foreach (string[] k in kn) { OKnob(b, k[0], k[1], x, 550, 0, 255, k[2], k[3] + " (" + src + ")"); x += 104; }
            b.Frame("f_fn", "RÉCEPTION / ÉMISSION", 360, 684, 1490, 246); x = 374; int y = 712;
            c = b.Cho("att", "ATT", x, y, 300, 56, "OFF=00,10 dB=10,20 dB=20,30 dB=30", "11{v};", "11;", @"^11(?<v>[0-9]{2});$"); c.Hint = "Atténuateur 11 : 00 = OFF, 10 / 20 / 30 = ON (" + src + ")."; c.Period = 4000;
            c = b.Cho("agc", "AGC", x + 312, y, 200, 56, "SLOW=00,FAST=01", "1612{v};", "1612;", @"^1612(?<v>0[01]);$"); c.Hint = "AGC 16 12 : 0 = lent, 1 = rapide (" + src + ")."; c.Period = 4000;
            OTog(b, "pre", "PRÉAMPLI", x + 524, y, "1602", "Préampli 16 02 : 0 / 1 (" + src + ").");
            OTog(b, "nb", "NB", x + 640, y, "1622", "Noise blanker 16 22 (" + src + ").");
            OTog(b, "anf", "NOTCH AUTO", x + 756, y, "1641", "Notch automatique 16 41 (" + src + ").");
            OTog(b, "afc", "AFC", x + 872, y, "164A", "AFC 16 4A (" + src + ").");
            c = b.Knob("nrw", "NR", x + 1180, y - 4, 96, 108, 0, 15, "1640{v:2};", "1640;", @"^1640(?<v>\d{2});$", "raw"); c.Hint = "Réduction de bruit 16 40 : 0 = OFF, 1 à 15 = ON au niveau choisi (" + src + ")."; c.Period = 4000;
            y = 780;
            OTog(b, "tone", "TONE", x, y, "1642", "Tonalité subaudible 16 42 (" + src + ").");
            OTog(b, "tsql", "TSQL", x + 116, y, "1643", "Squelch à tonalité 16 43 (" + src + ").");
            OTog(b, "comp", "COMP", x + 232, y, "1644", "Compresseur micro 16 44 (" + src + ").");
            OTog(b, "vox", "VOX", x + 348, y, "1646", "VOX 16 46 (" + src + ").");
            OTog(b, "bki", "BK-IN", x + 464, y, "1647", "Break-in 16 47 (" + src + ").");
            c = b.Row("rit", "RIT", x + 580, y, 340, 44, 1, "OFF=00,ON=01,SUB DIAL=02", "1A06{v};", "1A06;", @"^1A06(?<v>0[0-2]);$"); c.Hint = "RIT 1A 06 : 0 = OFF, 1 = ON, 2 = cadran SUB (" + src + ")."; c.Period = 4000;
            OTog(b, "sat", "SATELLITE", x + 932, y, "1A07", "Mode satellite 1A 07 (" + src + ").");
            OTog(b, "bscope", "BANDSCOPE", x + 1048, y, "1A08", "Bandscope simple 1A 08 (" + src + ").");
            y = 836;
            c = b.Cho("tstep", "PAS D'ACCORD DU POSTE", x, y, 1100, 56, "1 Hz=00,10 Hz=01,50 Hz=02,100 Hz=03,1 kHz=04,5 kHz=05,6.25 kHz=06,10 kHz=07,12.5 kHz=08,20 kHz=09,25 kHz=10,100 kHz=11", "10{v};", "", ""); c.Hint = "Pas d'accord du poste, commande 10 (" + src + ")."; c.Period = 0;
            { string r910 = "manuel de l'IC-910H p. 78-79";
              c = b.Knob("voxg", "VOX GAIN", 374 + 11 * 104, 550, 96, 108, 0, 255, "1A02{v:4};", "1A02;", @"^1A02(?<v>\d{4});$", "raw"); c.Hint = "Gain VOX 1A 02 : 0000 à 0255 (" + r910 + ")."; c.Period = 4000;
              c = b.Knob("avox", "ANTI-VOX", 374 + 12 * 104, 550, 96, 108, 0, 255, "1A04{v:4};", "1A04;", @"^1A04(?<v>\d{4});$", "raw"); c.Hint = "Anti-VOX 1A 04 : 0000 à 0255 (" + r910 + ")."; c.Period = 4000;
              c = b.Knob("voxd", "VOX DÉLAI", 374 + 13 * 104, 550, 96, 108, 0, 20, "1A03{v:4};", "1A03;", @"^1A03(?<v>\d{4});$", "raw"); c.Hint = "Délai VOX 1A 03 (BCD 2 octets) : 0 = 0,0 s à 20 = 2,0 s (" + r910 + ")."; c.Period = 4000;
              c = b.Row("scanres", "REPRISE DU SCAN", x, 900, 330, 56, 1, "REPRISE OFF=D0,REPRISE ON=D3", "0E{v};", "", ""); c.Hint = "Reprise du balayage 0E D0 (arrêt) / 0E D3 (marche) (" + r910 + ").";
              b.Act("spk2", "ANN. FRÉQ.", x + 1304, y + 6, 100, 44, "1301;").Hint = "Annonce de la fréquence 13 01 (" + r910 + ").";
              b.Act("spk3", "ANN. MODE", x + 1412, y + 6, 100, 44, "1302;").Hint = "Annonce du mode 13 02 (" + r910 + "). "; }
            b.Act("spk1", "ANNONCE F + MODE", x + 1112, y + 6, 180, 44, "1300;").Hint = "Synthèse vocale : annonce tous les niveaux S, la fréquence et le mode (13 00, " + src + ").";
        }

        static void IcOld78(RadioDef r, Bld b, IM m)
        {
            string src = "manuel de l'IC-78 p. 41-42"; Ctl c; int x = 374;
            r.Notes.Add("IC-78 : face d'après la face avant du poste ; seules les 19 commandes du tableau CI-V du manuel (p. 41-42) sont proposées : fréquence, mode, mémoires (08), balayage (0E), ATT (11), AF / RF / SQL (14 01-03), squelch et S-mètre (15 01-02), préampli (16 02), NB (16 22), compresseur (16 44) ; formats de données non donnés par le manuel (convention Icom). Le poste n'a PAS de PTT, tuner, RIT, VFO A/B, split, mémoire écrite ni émulation de touches en CI-V : ces touches de la face avant ne sont pas reprises. S-mètre à aiguille du FT-2000 posé à côté de la fréquence.");
            Ctl fa = r.Find("fa"); fa.H = 140;
            c = b.Meter("sm", "S", 1130, 600, 480, 34, 241, "1502;", @"^1502(?<v>\d{4});$", "s", false); c.Hint = "Niveau du signal 15 02 : BCD 2 octets 0000-0255 (" + src + ").";
            b.LedRd("l_busy", "SQUELCH", 930, 564, 110, 26, "1501;", @"^1501(?<v>0[01]);$", "green").Hint = "État du squelch 15 01 (" + src + ").";
            b.Frame("f_lvl", "RÉCEPTION", 360, 524, 1490, 200);
            string[][] kn = { new string[] { "af", "AF", "1401" }, new string[] { "rf", "RF", "1402" }, new string[] { "sql", "SQL", "1403" } };
            foreach (string[] k in kn) { OKnob(b, k[0], k[1], x, 552, 0, 255, k[2], "Niveau " + k[1] + " (14 " + k[2].Substring(2) + ", 0000 à 0255 ; " + src + ")"); x += 104; }
            c = b.Cho("att", "ATT", x + 20, 552, 200, 56, "OFF=00,20 dB=20", "11{v};", "11;", @"^11(?<v>[0-9]{2});$"); c.Hint = "Atténuateur 11 : 00 / 20 dB (" + src + ")."; c.Period = 4000;
            OTog(b, "pre", "P.AMP", 374, 672, "1602", "Préampli 16 02 : 00 / 01 (" + src + ").");
            OTog(b, "nb", "NB", 490, 672, "1622", "Noise blanker 16 22 (" + src + ").");
            OTog(b, "comp", "COMP", 606, 672, "1644", "Compresseur 16 44 (" + src + ").");
        }

        static Ctl OAct(Bld b, string id, string label, int x, int y, int w, string cmd, string hint) { Ctl c = b.Act(id, label, x, y, w, 44, cmd); c.Hint = hint; return c; }

        static RadioDef IcOldFace(IM m)
        {
            OS o = OldSpecs()[m.Key]; int D = m.Digits;
            RadioDef r = new RadioDef(); r.Key = m.Key; r.Name = m.Brand + " " + m.Name; r.Civ = m.Addr; r.CivCat = m.Key; r.IdCmd = "1900;"; r.IdAnswer = "1900" + m.Addr.ToString("X2") + ";";
            r.Init = ""; r.DefBaud = m.Baud; r.FreqDigits = D; r.MaxFreq = MaxHz(m.Bands);
            Bld b = new Bld(r); Ctl c; string fz = "^0[03](?<v>\\d{" + D + "});$"; string src = o.Src;
            r.Notes.Add(m.Name + " : face reconstruite d'après le manuel CI-V Icom 1993 (" + src + ") : seules les commandes que le poste accepte y figurent (fréquence, mode, VFO, mémoires, balayage, split selon le modèle) ; ni niveaux, ni mètres, ni PTT en CI-V sur ce poste ; jamais essayé sur un vrai poste");
            // ---- écran
            b.Frame("f_scr", "ÉCRAN", 10, 124, 1230, 190);
            c = b.Freq("fa", "VFO SÉLECTIONNÉ", 24, 150, 1202, 150, "05{v:" + D + "};", "03;", fz, "md0", "amber"); c.Hint = D + " chiffres en Hz (" + (D / 2) + " octets BCD, commande 05 / 03 : " + src + ") ; envoyé en BCD par CivLink.";
            // ---- bande / mode
            b.Frame("f_mode", "BANDE / MODE", 10, 324, 1230, 190);
            string bands = BandItems(m.Bands); if (D != 10) bands = Regex.Replace(bands, @"=\d{2}(\d{" + D + "})", "=$1");
            c = b.Row("band", "BANDE", 24, 350, 1202, 52, 1, bands, "05{v};", "", ""); c.Hint = "Chaque touche envoie la fréquence type de la bande au VFO sélectionné (commande 05) ; elle s'allume d'après la fréquence.";
            c = b.Row("md0", "MODE", 24, 410, 1202, 90, 1, o.Modes, "06{v};", "04;", o.Modes.IndexOf("0302") >= 0 ? @"^0[14](?<v>03[0-9A-F]{2}|[0-9A-F]{2})" : @"^0[14](?<v>[0-9A-F]{2})"); c.Period = 1500; c.Hint = "Commandes 06 / 04, codes de mode 00 LSB, 01 USB, 02 AM, 03 CW, 04 RTTY, 05 FM (" + src + " ; modes du poste d'après son manuel d'utilisation).";
            // ---- VFO / split
            b.Frame("f_vfo", "VFO / SPLIT", 1250, 124, 600, 190); const int rx = 1264; int x = rx, y = 152; int step = 116;
            if (HasTok(o, "vfo")) { OAct(b, "vfoa", "VFO A", x, y, 108, "0700;", "Sélectionne le VFO A (07 00, " + src + ")"); x += step; OAct(b, "vfob", "VFO B", x, y, 108, "0701;", "Sélectionne le VFO B (07 01, " + src + ")"); x += step; }
            if (HasTok(o, "vfom")) { OAct(b, "vfom", "VFO", x, y, 108, "07;", "Sélectionne le mode VFO (07 sans sous-commande, « Selects VFO mode », " + src + ")"); x += step; }
            if (HasTok(o, "a2b")) { OAct(b, "a2b", "A = B", x, y, 108, "07A0;", "VFO A = VFO B (07 A0, " + src + ")"); x += step; }
            if (HasTok(o, "a2bs")) { OAct(b, "a2b", "MAIN = SUB", x, y, 108, "07B1;", "MAIN = SUB (07 B1, " + src + ")"); x += step; }
            if (HasTok(o, "swp")) { OAct(b, "swap", (HasTok(o, "dw") || HasTok(o, "ms")) && o.Key != "ic781" && o.Key != "ic910h" ? "MAIN ⇄ SUB" : "A ⇄ B", x, y, 108, "07B0;", "Échange les deux VFO (07 B0, " + src + ")"); x += step; }
            y = 204; x = rx;
            if (HasTok(o, "split")) { c = b.Tog("split", "SPLIT", x, y, 108, 44, "0F{v};", "", "", "01", "00"); c.Hint = "Split marche / arrêt (0F 01 / 0F 00, " + src + ") ; le poste ne renvoie pas son état par CI-V : le voyant suit la dernière commande envoyée."; x += step; }
            if (HasTok(o, "dw")) { c = b.Tog("dw", "DUALWATCH", x, y, 108, 44, "07C{v};", "", "", "1", "0"); c.Hint = "Dualwatch marche / arrêt (07 C1 / 07 C0, " + src + ")."; x += step; }
            y = 256; x = rx;
            if (HasTok(o, "ms")) { c = b.Row("msel", "BANDE ACTIVE", x, y, 224, 44, 1, "MAIN=D0,SUB=D1", "07{v};", "", ""); c.Hint = "Accède à la bande MAIN / SUB (07 D0 / 07 D1, " + src + ")."; x += 232; }
            if (HasTok(o, "dup")) { c = b.Row("dup", "DUPLEX", x, y, 340, 44, 1, "SIMPLEX=10,DUP-=11,DUP+=12", "0F{v};", "", ""); c.Hint = "Duplex (0F 10 simplex, 0F 11 DUP-, 0F 12 DUP+, " + src + ")."; }
            if (HasTok(o, "ant")) { c = b.Row("ant", "ANTENNE", x, y, 224, 44, 1, "ANT 1=00,ANT 2=01", "12{v};", "", ""); c.Hint = "Sélection de l'antenne (12 00 = [ANT 1], 12 01 = [ANT 2] ; sur l'IC-737 le réglage « Ant SEL » du mode SET doit être « on ») : " + src + "."; x += 232; }
            if (HasTok(o, "ts")) { c = b.Tog("ts", "[TS]", x, y, 108, 44, "10{v};", "", "", "01", "00"); c.Hint = "[TS] : 10 00 = pas de 10 Hz, 10 01 = pas de 1 à 10 kHz (" + src + ")."; }
            // ---- mémoires / balayage
            if (HasTok(o, "mem"))
            {
                b.Frame("f_mem", "MÉMOIRES / BALAYAGE", 1250, 324, 600, 196); x = rx; y = 352;
                OAct(b, "memo", "MEMO", x, y, 108, "08;", "Mode mémoire (08 sans numéro, « Selects MEMORY mode », " + src + ")"); x += step;
                if (HasTok(o, "mw")) { OAct(b, "mw", "MW", x, y, 108, "09;", "Écrit l'affichage dans la mémoire (09, " + src + ")"); x += step; }
                if (HasTok(o, "m2v")) { OAct(b, "m2v", "MÉM → VFO", x, y, 108, "0A;", "Mémoire vers VFO (0A, " + src + ")"); x += step; }
                if (HasTok(o, "mclr")) { OAct(b, "mclr", "EFFACER", x, y, 108, "0B;", "Efface la mémoire affichée (0B, " + src + ")"); x += step; }
                c = b.Knob("mch", "CANAL", rx, 404, 100, 100, 0, o.Mem > 0 && o.Mem < 99 ? o.Mem : 99, "08{v:2};", "", "", "raw"); c.Hint = "Sélection du canal mémoire 00 à 99 (08 + numéro BCD, " + src + ")" + (o.Mem > 0 ? " ; le " + m.Name + " a " + o.Mem + " canaux (manuel d'utilisation)" : "") + " : le poste répond NG pour un canal absent.";
                x = rx + 116;
                if (HasTok(o, "scan")) { OAct(b, "scan", "SCAN", x, 420, 108, "0E01;", "Démarre le balayage programmé / mémoire (0E 01, " + src + ")"); OAct(b, "scanx", "STOP SCAN", x + 116, 420, 108, "0E00;", "Arrête le balayage (0E 00, " + src + ")"); }
            }
            // ---- accord
            if (HasTok(o, "p12")) { OAct(b, "p1", "P1", rx + 116, 470, 70, "080100;", "Canal de bord de balayage P1 (08 0100, " + src + ")"); OAct(b, "p2", "P2", rx + 192, 470, 70, "080101;", "Canal de bord de balayage P2 (08 0101, " + src + ")"); }
            if (HasTok(o, "call")) OAct(b, "call", "CALL", rx + 268, 470, 90, "080102;", "Canal d'appel (08 0102, " + src + ")");
            if (m.Key == "ic910h") IcOld910(r, b, m);
            if (HasTok(o, "x78")) IcOld78(r, b, m);
            b.Frame("f_dial", "ACCORD", 10, 524, 340, 406); b.Dial("dial", "VFO", 30, 552, 300, 300, "fa", "step");
            c = b.Cho("step", "PAS", 30, 860, 300, 56, "10 Hz=10,100 Hz=100,1 kHz=1000,5 kHz=5000,10 kHz=10000,25 kHz=25000,100 kHz=100000", "", "", ""); c.Local = true; c.Hint = "Pas de la molette de l'écran (réglage local : le poste n'a pas de commande de pas utilisable ici).";
            b.Fin();
            return r;
        }
    }
}
