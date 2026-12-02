using System;
using System.Collections.Generic;
using System.Text;

namespace HamRadioLink
{
    // Anciens Yaesu à bloc d'état : commandes ajoutées à la face avant d'après les manuels (FT-100D en français, FT-920, FT-990, FT-1000MP Mark-V).
    // Les trames brutes « X » + 5 octets en hexadécimal (dans l'ordre d'envoi) servent aux commandes à paramètre : seuls les opcodes de LM.Raw passent.
    public static partial class Radios
    {
        static string StrNum(int a, int b, string pre) { StringBuilder sb = new StringBuilder(); for (int i = a; i <= b; i++) { if (sb.Length > 0) sb.Append(','); sb.Append(pre + i + "=" + i.ToString("X2")); } return sb.ToString(); }
        const string KeyerItems = "MESSAGE 0=00,MESSAGE 1=01,MESSAGE 2=02,MESSAGE 3=03,MESSAGE CQ / ID=04,NUMÉRO DE CONTEST=05,N° DE CONTEST -1=06,N° DE CONTEST +1=07,REJOUER SANS ÉMETTRE=08";

        static void LegExtras(Bld b, LM m)
        {
            List<FGrp> gs = new List<FGrp>(); string K = m.Key; FGrp g; Ctl c;
            bool mp = K == "ft1000mp" || K == "ft1000mpv" || K == "ft1000mpvf";
            if (mp)
            {
                g = new FGrp("f_vm", "VFO / CADRAN"); gs.Add(g);
                FaceKit.Act(b, "a2b", "A = B", "X0000000085;", "Commande 85 : copie le VFO affiché dans l'autre VFO (Mark-V p.96).").Rd(g);
                FaceKit.Act(b, "clrclar", "CLAR 0", "X000000FF09;", "Commande 09, C4 = FF : remet le décalage du CLAR à zéro (Mark-V p.94).").Rd(g);
                FaceKit.Cho(b, "dlock", "VERROU DU CADRAN", "CADRAN PRINCIPAL VERROUILLÉ=00,CADRAN PRINCIPAL LIBRE=01,SOUS-CADRAN VERROUILLÉ=02,SOUS-CADRAN LIBRE=03", "X000000{v}04;", "Commande 04 (Mark-V p.94 ; le manuel écrit « Main » pour 03 par erreur, c'est le sous-cadran) ; l'état n'est pas relu.").Rd(g);
                FaceKit.Cho(b, "stepa", "PAS MINI VFO-A", "HAUT=00,BAS=01", "X000000{v}8E;", "Commande 8E : monte (00) ou descend (01) la fréquence du VFO-A d'un pas minimal (Mark-V p.96).").Rd(g);
                FaceKit.Cho(b, "jumpup", "SAUT + (100 kHz / 1 MHz)", "VFO-A +100 kHz=0000,VFO-B +100 kHz=0001,VFO-A +1 MHz=0100,VFO-B +1 MHz=0101", "X0000{v}07;", "Commande 07 : U = 00 / 01 pour 100 kHz / 1 MHz, V = 00 / 01 pour VFO-A / B (Mark-V p.94).").Rd(g);
                FaceKit.Cho(b, "jumpdn", "SAUT - (100 kHz / 1 MHz)", "VFO-A -100 kHz=0000,VFO-B -100 kHz=0001,VFO-A -1 MHz=0100,VFO-B -1 MHz=0101", "X0000{v}08;", "Commande 08 : U = 00 / 01 pour 100 kHz / 1 MHz, V = 00 / 01 pour VFO-A / B (Mark-V p.94).").Rd(g);
                string mpm = ""; for (int i = 1; i <= 99; i++) { if (mpm.Length > 0) mpm += ","; mpm += "MÉMOIRE " + i + "=" + i.ToString("X2"); }
                for (int i = 1; i <= 9; i++) mpm += ",P" + i + "=" + (0x63 + i).ToString("X2"); for (int i = 1; i <= 5; i++) mpm += ",QMB " + i + "=" + (0x6C + i).ToString("X2");
                FaceKit.Cho(b, "mrec", "RAPPEL MÉMOIRE", mpm, "X000000{v}02;", "Commande 02 « Recall Memory » (Mark-V p.94) : X = 01h à 71h pour les mémoires 1 à 99, P1 à P9 et QMB 1 à 5 ; rappel seulement.").Rd(g);
                FaceKit.Cho(b, "mtov", "MÉMOIRE > VFO", mpm, "X000000{v}06;", "Commande 06 « M > VFO » (Mark-V p.94) : copie la mémoire X dans le dernier VFO utilisé.").Rd(g);
                g = new FGrp("f_ant", "TUNER / RELAIS / DUAL"); gs.Add(g);
                FaceKit.Tog(b, "tuner", "TUNER", "X000000{v}81;", "01", "00", "Commande 81 : tuner d'antenne en service (01) ou contourné (00) ; l'état n'est pas relu (Mark-V p.96).").Rd(g);
                FaceKit.Act(b, "tunego", "ACCORD ATU", "X0000000082;", "Commande 82 : lance l'accord du tuner d'antenne ; le poste émet pendant l'accord (Mark-V p.96).").Rd(g);
                FaceKit.Tog(b, "dual", "DUAL RX", "X000000{v}83;", "01", "00", "Commande 83 : double réception en service (01) ou non (00) ; l'état n'est pas relu (Mark-V p.96).").Rd(g);
                FaceKit.Cho(b, "rpt", "SHIFT RELAIS", "SIMPLEX=00,RELAIS -=01,RELAIS +=02", "X000000{v}84;", "Commande 84 : simplex, shift négatif, shift positif (Mark-V p.96). Le décalage (F9, 0 à 500 kHz) est dans le catalogue de la fenêtre Ajouter.").Rd(g);
                g = new FGrp("f_dsp", "FILTRES / EDSP"); gs.Add(g);
                FaceKit.Cho(b, "if2", "FILTRE 2e FI (8,2 MHz)", "THRU=09,2.4 kHz=00,2.0 kHz=01,500 Hz=02,500 Hz (bis)=03", "X000000{v}8C;", "Commande 8C, X4 pour la 2e FI 8,2 MHz (Mark-V p.96), appliqué aux deux VFO (X1 = 00) ; l'état n'est pas relu.").Rd(g);
                FaceKit.Cho(b, "if3", "FILTRE 3e FI (455 kHz)", "6.0 kHz=84,2.4 kHz=80,2.0 kHz=81,500 Hz=82,500 Hz (bis)=83", "X000000{v}8C;", "Commande 8C, X4 pour la 3e FI 455 kHz (Mark-V p.96), appliqué aux deux VFO (X1 = 00) ; l'état n'est pas relu.").Rd(g);
                FaceKit.Cho(b, "edsprx", "EDSP RÉCEPTION", "EDSP RX COUPÉ=0030,DÉMODULATION AM=0031,USB/LSB 100-3100 Hz=0032,USB/LSB 300-2800 Hz=1032,FILTRE AF COUPÉ=0040,BRUIT ALÉATOIRE COUPÉ=004A,NOTCH AUDIO COUPÉ=004B,NOTCH AUDIO MARCHE=104B,ÉGALISEUR AF COUPÉ=004E,ÉGALISEUR BANQUE 1=104E,ÉGALISEUR BANQUE 2=204E,ÉGALISEUR BANQUE 3=304E,ÉGALISEUR BANQUE 4=404E", "X0000{v}75;", "Commande 75, P1 P2 (Mark-V p.95) : P2 = fonction (30 EDSP coupé, 31 AM, 32 SSB, 40 filtre AF, 4A bruit, 4B notch, 4E égaliseur), P1 = paramètre ; l'état n'est pas relu.").Rd(g);
                FaceKit.Cho(b, "edsptx", "EDSP ÉMISSION", "EDSP TX COUPÉ=00B0,USB 100-3100 Hz=10B2,USB 50-3100 Hz=20B2,USB 200-3100 Hz=30B2,USB 300-3100 Hz=40B2,LSB 100-3100 Hz=10B3,LSB 150-3100 Hz=20B3,LSB 200-3100 Hz=30B3,LSB 300-3100 Hz=40B3", "X0000{v}75;", "Commande 75, P2 = B0 / B2 / B3 (Mark-V p.95) : modulation EDSP à l'émission ; l'état n'est pas relu.").Rd(g);
                g = new FGrp("f_key", "MANIPULATEUR CW"); gs.Add(g);
                c = FaceKit.Cho(b, "keyer", "MESSAGES DU KEYER", KeyerItems, "X00{v}011B70;", "Commande 70 (K1 = 00, K2 = fonction, K3 = 01, K4 = 1B ; Mark-V p.95) : ATTENTION, lance l'émission du message en CW. L'écriture d'un message (09) n'est pas proposée."); c.Rd(g);
                FaceKit.Cho(b, "ctcss", "TONE CTCSS ENCODEUR", Y5T.ItemsIndex(Y5T.ToneMp, 0), "X{v}{v}{v}{v}90;", "Commande 90 : une des 33 tonalités CTCSS (E = 00 à 20 hex ; Mark-V p.96) ; l'état n'est pas relu.").Rd(g);
            }
            else if (K == "ft920")
            {
                g = new FGrp("f_tone", "TONALITÉ CTCSS / MANIPULATEUR"); gs.Add(g);
                FaceKit.Cho(b, "ctcss", "TONE ENCODEUR + DÉCODEUR", Y5T.ItemsIndex(Y5T.Tones, 1), "X0000{v}{v}90;", "Commande 90 (manuel FT-920 p.87 note 11) : P1 = tonalité de l'encodeur, P2 = tonalité du décodeur (01 à 27 hex = 67,0 à 250,3 Hz, 00 = arrêt) ; ici les deux identiques ; l'état n'est pas relu.").Rd(g);
                FaceKit.Cho(b, "ctcsse", "TONE ENCODEUR SEUL (décodeur coupé)", "OFF=00," + Y5T.ItemsIndex(Y5T.Tones, 1) + ",1750 Hz=28", "X000000{v}90;", "Commande 90 : P1 = encodeur (00 à 28 hex ; 28 = 1750 Hz), P2 = 00 (décodeur coupé) ; l'état n'est pas relu.").Rd(g);
                FaceKit.Cho(b, "keyer", "MESSAGES DU KEYER", KeyerItems, "X00{v}011B70;", "Commande 70, P1 = 1B, P2 = 01, P3 = fonction (manuel FT-920 p.86-87 note 8) : ATTENTION, lance l'émission du message en CW. L'écriture (09) n'est pas proposée.").Rd(g);
            }
            else if (K == "ft100")
            {
                g = new FGrp("f_ft", "FILTRE / CTCSS / DCS"); gs.Add(g);
                FaceKit.Cho(b, "filt", "FILTRE", "2.4 kHz=00,6.0 kHz=01,500 Hz=02,300 Hz=03", "X000000{v}8C;", "Commande 8C (manuel FT-100D en français p.98) ; l'état n'est pas relu.").Rd(g);
                FaceKit.Cho(b, "cmode", "MODE CTCSS / DCS", "ARRÊT=00,CTCSS ENCODEUR=01,CTCSS TSQ=02,DCS=03", "X000000{v}92;", "Commande 92 (p.98) ; l'état est lisible dans le bloc d'état (octet +6) mais n'est pas relu ici.").Rd(g);
                FaceKit.Cho(b, "ctone", "TONALITÉ CTCSS", Y5T.ItemsIndex(Y5T.Tones, 0), "X000000{v}90;", "Commande 90, P1 = 00 à 26 hex (tableau p.100).").Rd(g);
                FaceKit.Cho(b, "dcs", "CODE DCS", Y5T.ItemsDcsIndex(), "X000000{v}91;", "Commande 91, P1 = 00 à 67 hex (tableau p.100).").Rd(g);
                g = new FGrp("f_st", "ÉTAT DU POSTE (drapeaux FA 01)"); gs.Add(g);
                string[][] lt = { new[] { "BZ", "BUSY", "green", "Status 6 bit 3" }, new[] { "AS", "AGC LENT", "amber", "Status 6 bit 5" }, new[] { "AF", "AGC RAPIDE", "amber", "Status 6 bit 6" }, new[] { "HS", "ROS ÉLEVÉ", "red", "Status 5 bit 7" },
                    new[] { "BK", "BREAK-IN", "amber", "Status 5 bit 1" }, new[] { "KE", "KEYER", "amber", "Status 5 bit 2" }, new[] { "AR", "ARTS", "amber", "Status 5 bit 0" }, new[] { "PC", "PROC", "amber", "Status 7 bit 5" },
                    new[] { "NB", "NB", "amber", "Status 7 bit 6" }, new[] { "VX", "VOX", "amber", "Status 7 bit 7" }, new[] { "NR", "DSP NR", "amber", "Status 4 bit 3" }, new[] { "NT", "DSP NOTCH", "amber", "Status 4 bit 2" },
                    new[] { "BP", "DSP BPF", "amber", "Status 4 bit 1" }, new[] { "PL", "VERROU PANNEAU", "amber", "Status 4 bit 4" } };
                foreach (string[] t in lt) FaceKit.Led(b, "l_" + t[0].ToLowerInvariant(), t[1], t[0] + ";", "^" + t[0] + "(?<v>[01]);$", t[2], "Voyant lu dans les drapeaux du poste (commande FA 01, 8 octets ; manuel FT-100D en français p.101, note 6 : " + t[3] + ").").Rd(g);
            }
            else if (K == "ft990")
            {
                g = new FGrp("f_vm", "VFO / CADRAN / FILTRE"); gs.Add(g);
                FaceKit.Act(b, "a2b", "A = B", "X0000000085;", "Commande 85 : copie le VFO affiché dans l'autre VFO (manuel FT-990 p.41).").Rd(g);
                FaceKit.Cho(b, "bw", "FILTRE", "2.4 kHz=00,2.0 kHz=01,500 Hz=02,250 Hz=03", "X000000{v}8C;", "Commande 8C, B = 0 à 3 (manuel FT-990 p.41) ; l'état n'est pas relu.").Rd(g);
                FaceKit.Cho(b, "stepa", "PAS MINI", "HAUT=00,BAS=01", "X000000{v}8E;", "Commande 8E : monte (0) ou descend (1) la fréquence d'un pas minimal de 10 ou 100 Hz (manuel FT-990 p.41).").Rd(g);
                FaceKit.Cho(b, "jump", "SAUT 100 kHz / 1 MHz", "+100 kHz=0000000007,+1 MHz=0000010007,-100 kHz=0000000008,-1 MHz=0000010008", "X{v};", "Commandes 07 / 08 : S = 0 pour 100 kHz, 1 pour 1 MHz (manuel FT-990 p.41).").Rd(g);
                FaceKit.Cho(b, "dim", "LUMINOSITÉ AFFICHEUR", StrNum(1, 13, "NIVEAU "), "X000000{v}F8;", "Commande F8, L = 01 (le plus sombre) à 0D (le plus clair) (manuel FT-990 p.41).").Rd(g);
            }
            else if (K == "ft736r")
            {
                const string m736 = "LSB=00,USB=01,CW=02,CW ÉTROIT=82,FM=08,FM ÉTROIT=88";
                g = new FGrp("f_sat", "DUPLEX INTÉGRAL (SATELLITE)"); gs.Add(g);
                FaceKit.Cho(b, "satrxm", "MODE RX (duplex)", m736, "X{v}00000017;", "Commande 17 (manuel FT-736R p.46) : mode de la réception en duplex intégral, mêmes codes que la commande 07 ; l'état n'est pas relu (le poste ne renvoie que E7 et F7).").Rd(g);
                FaceKit.Cho(b, "sattxm", "MODE TX (duplex)", m736, "X{v}00000027;", "Commande 27 (p.46) : mode de l'émission en duplex intégral ; l'état n'est pas relu.").Rd(g);
                c = b.Freq("satrx", "FRÉQUENCE RX (duplex)", 0, 0, 382, 90, "FX{v:9};", "", "", "md0", "amber"); c.Hint = "Commande 1E (p.46) : fréquence de réception en duplex intégral, 8 chiffres BCD au pas de 10 Hz ; à envoyer après le choix du duplex ; le poste ne la renvoie pas."; c.Rd(g);
                c = b.Freq("sattx", "FRÉQUENCE TX (duplex)", 0, 0, 382, 90, "FY{v:9};", "", "", "md0", "amber"); c.Hint = "Commande 2E (p.46) : fréquence d'émission en duplex intégral, 8 chiffres BCD au pas de 10 Hz ; le poste ne la renvoie pas."; c.Rd(g);
                g = new FGrp("f_rpt", "CTCSS (FTS-8) / DÉCALAGE / AQS"); gs.Add(g);
                string t736 = ""; for (int i = 0; i < Y5T.ToneMp.Length; i++) { if (t736.Length > 0) t736 += ","; t736 += Y5T.ToneMp[i] + " Hz=" + (0x3E - i).ToString("X2"); }
                t736 += ",C67.0 Hz (Q élevé)=1D,C71.9 Hz=1C,C74.4 Hz=1B,C77.0 Hz=1A,C79.7 Hz=19,C82.5 Hz=18,C85.4 Hz=17,C88.5 Hz=16,C91.5 Hz=15";
                FaceKit.Cho(b, "ctone", "TONALITÉ CTCSS", t736, "X{v}000000FA;", "Commande FA (p.45-46) : code de la tonalité (table « CTCSS TONE CODES ») ; nécessite l'option FTS-8 et le mode FM ; l'état n'est pas relu.").Rd(g);
                FaceKit.Cho(b, "rpto", "DÉCALAGE RELAIS", "100 kHz=00010000,500 kHz=00050000,600 kHz=00060000,1.6 MHz=00160000,5.0 MHz=00500000,7.6 MHz=00760000", "X{v}F9;", "Commande F9 (p.46) : décalage en pas de 10 Hz sur 8 chiffres BCD (600 kHz = 00 06 00 00) ; à vérifier dans la bande courante (note ** du manuel).").Rd(g);
                FaceKit.Cho(b, "aqs", "AQS (appel sélectif)", "AQS MARCHE=0B,AQS ARRÊT=8B,SQUELCH NUMÉRIQUE MARCHE=0C,SQUELCH NUMÉRIQUE ARRÊT=8C", "X00000000{v};", "Commandes 0B / 8B et 0C / 8C (p.46) : l'AQS doit être mis en marche avant les autres commandes AQS ; les codes d'indicatif (05, F5, n4, n5, 16, 26, 36) et la mémoire d'appel ne sont pas envoyés.").Rd(g);
            }
            else if (K == "ft767gx")
            {
                g = new FGrp("f_vm", "VFO / MÉMOIRE / BANDE"); gs.Add(g);
                FaceKit.Cho(b, "vfomr", "VFO / MÉMOIRE", "VFO A=00,VFO B=01,MÉMOIRE (MR)=02", "X000000{v}09;", "Commande 09 « VFOMR » (manuel FT-767GX p.35) : 00 VFO A, 01 VFO B, 02 mémoire ; l'état VFO A/B est relu dans l'octet de drapeaux.").Rd(g);
                FaceKit.Cho(b, "memsel", "RAPPEL MÉMOIRE", StrNum(0, 9, "MÉMOIRE "), "X000000{v}0A;", "Commande 0A « MEMSEL » : P1 = numéro de mémoire 0 à 9 (p.35) ; rappel seulement, aucune écriture.").Rd(g);
                FaceKit.Act(b, "mtov", "MÉMOIRE > VFO", "X000000500A;", "Commande 0A, P1 = 50h « MTOV » (p.35) : copie la mémoire sélectionnée dans le VFO.").Rd(g);
                FaceKit.Cho(b, "hgsel", "HAM / GEN", "RADIOAMATEUR=20,GÉNÉRAL=21", "X000000{v}0A;", "Commande 0A, P1 = 20h (HAM) ou 21h (GEN) « HGSEL » (p.35) ; l'état se lit dans l'octet de drapeaux (bit 1).").Rd(g);
                FaceKit.Act(b, "aclr", "RAZ SPLIT/CLAR", "X000000800A;", "Commande 0A, P1 = 80h « ACLR » (p.35) : coupe le split, le clarifier et le décalage relais.").Rd(g);
                FaceKit.Act(b, "bandup", "BANDE +", "X0000000006;", "Commande 06 « BAND UP » (p.35) : bande suivante (radioamateur ou pas de 0,5 MHz selon HAM / GEN).").Rd(g);
                FaceKit.Act(b, "banddn", "BANDE -", "X0000000007;", "Commande 07 « BAND DN » (p.35).").Rd(g);
                FaceKit.Act(b, "up10", "+ 10 Hz", "X0000000002;", "Commande 02 « UP10Hz » (p.35).").Rd(g);
                FaceKit.Act(b, "dn10", "- 10 Hz", "X0000000003;", "Commande 03 « DN10Hz » (p.35).").Rd(g);
                g = new FGrp("f_st", "ÉTAT DU POSTE (octet de drapeaux, p.36)"); gs.Add(g);
                FaceKit.Led(b, "l_gen", "HAM (0) / GÉNÉRAL (1)", "HG;", "^HG(?<v>[01]);$", "amber", "Octet 1 de la mise à jour, bit 1 (tableau 1 p.36) : 1 = couverture générale.").Rd(g);
                FaceKit.Led(b, "l_mr", "MÉMOIRE", "MR;", "^MR(?<v>[01]);$", "amber", "Octet 1, bit 5 : rappel de mémoire actif.").Rd(g);
                FaceKit.Led(b, "l_ti", "TX INHIBÉ", "TI;", "^TI(?<v>[01]);$", "red", "Octet 1, bit 2 : émission interdite (hors bande).").Rd(g);
                g = new FGrp("f_tone", "CTCSS (FTS-8)"); gs.Add(g);
                string t767 = ""; foreach (string t in Y5T.ToneMp) { string d = t.Replace(".", "").PadLeft(4, '0'); if (t767.Length > 0) t767 += ","; t767 += t + " Hz=" + d.Substring(2) + d.Substring(0, 2); }
                FaceKit.Cho(b, "tonel", "TONALITÉ (décodeur Q faible)", t767, "X0000{v}0C;", "Commande 0C « TONE SET » (p.35) : P1 P2 = fréquence x 10 en BCD (06 70 = 67,0 Hz), P3 = 00 (Q faible) ; envoyé dans l'ordre inverse ; option FTS-8, mode FM ; l'état n'est pas relu.").Rd(g);
                FaceKit.Cho(b, "toneh", "TONALITÉ (décodeur Q élevé)", t767, "X0001{v}0C;", "Commande 0C, P3 = 01 (Q élevé) ; même table.").Rd(g);
            }
            else if (K == "ft757gx2")
            {
                g = new FGrp("f_vm", "VFO / MÉMOIRE / BANDE"); gs.Add(g);
                FaceKit.Cho(b, "mrec", "RAPPEL MÉMOIRE (MR)", StrNum(0, 9, "MÉMOIRE "), "X000000{v}02;", "Commande 02 « MR » (manuel FT-757GXII p.31) : P1 = canal 00 à 09 ; rappel seulement.").Rd(g);
                FaceKit.Cho(b, "mtov", "MÉMOIRE > VFO", StrNum(0, 9, "MÉMOIRE "), "X000000{v}06;", "Commande 06 « M - VFO » (p.31) : copie la mémoire dans le VFO.").Rd(g);
                FaceKit.Cho(b, "hgsel", "HAM / GEN", "GÉNÉRAL=00,RADIOAMATEUR=01", "X000000{v}0D;", "Commande 0D « HGSEL » (p.31) : 00 = général (GEN), 01 = radioamateur (HAM) ; l'état se lit dans l'octet 1 (bit 6).").Rd(g);
                FaceKit.Act(b, "bandup", "BANDE +", "X0000000007;", "Commande 07 « BAND UP » (p.31).").Rd(g);
                FaceKit.Act(b, "banddn", "BANDE -", "X0000000008;", "Commande 08 « BAND DWN » (p.31).").Rd(g);
                g = new FGrp("f_st", "ÉTAT DU POSTE (octet 1, tableau 1 p.32)"); gs.Add(g);
                FaceKit.Led(b, "l_mr", "MÉMOIRE", "MR;", "^MR(?<v>[01]);$", "amber", "Octet 1, bit 4 : 1 = fonctionnement sur mémoire.").Rd(g);
                FaceKit.Led(b, "l_gen", "HAM (1) / GEN (0)", "HG;", "^HG(?<v>[01]);$", "amber", "Octet 1, bit 6 : 1 = pas radioamateur (HAM), 0 = général.").Rd(g);
            }
            else if (K == "ft747gx")
            {
                g = new FGrp("f_vm", "MÉMOIRE / PAS DE 500 kHz"); gs.Add(g);
                FaceKit.Cho(b, "mrec", "RAPPEL MÉMOIRE", StrNum(0, 19, "MÉMOIRE "), "X000000{v}02;", "Commande 02 « MEMORY » (manuel FT-747GX p.29) : canal 00 à 13h (20 mémoires) ; rappel seulement.").Rd(g);
                FaceKit.Cho(b, "mtov", "MÉMOIRE > VFO", StrNum(0, 19, "MÉMOIRE "), "X000000{v}06;", "Commande 06 « M_TO_VFO » (p.29) : copie la mémoire dans le VFO.").Rd(g);
                FaceKit.Act(b, "up500", "+ 500 kHz", "X0000000007;", "Commande 07 « UP500K » (p.29).").Rd(g);
                FaceKit.Act(b, "dn500", "- 500 kHz", "X0000000008;", "Commande 08 « DN500K » (p.29).").Rd(g);
                g = new FGrp("f_st", "ÉTAT DU POSTE (octet de drapeaux, p.27)"); gs.Add(g);
                FaceKit.Led(b, "l_mr", "MÉMOIRE", "MR;", "^MR(?<v>[01]);$", "amber", "Octet de drapeaux affichés, bit 4 : 1 = fonctionnement sur mémoire (0 = VFO).").Rd(g);
            }
            else if (K == "ft890" || K == "ft900" || K == "ft840")
            {
                bool k9 = K != "ft890"; string who = K == "ft900" ? "manuel FT-900 p.43-48" : K == "ft840" ? "manuel FT-840 p.36-39" : "manuel FT-890 p.32-35";
                g = new FGrp("f_vm", "MÉMOIRES / VFO / PAS"); gs.Add(g);
                string mi = k9 ? StrNum(1, 100, "MÉMOIRE ") : StrNum(1, 30, "MÉMOIRE ") + ",P1=1F,P2=20";
                FaceKit.Cho(b, "mrec", "RAPPEL MÉMOIRE", mi, "X000000{v}02;", "Commande 02 « Recall Memory » (" + who + ") : CH = " + (k9 ? "1 à 64h (mémoires 1 à " + (K == "ft840" ? "100" : "99, P0") + ")" : "1 à 20h (mémoires 1 à 30, P1, P2)") + " ; rappel seulement.").Rd(g);
                FaceKit.Cho(b, "mtov", "MÉMOIRE > VFO", mi, "X000000{v}06;", "Commande 06 « M > VFO » (" + who + ") : copie la mémoire dans le dernier VFO utilisé.").Rd(g);
                FaceKit.Cho(b, "jumpup", "SAUT + (100 kHz / 1 MHz)", "100 kHz=00,1 MHz=01", "X0000{v}0007;", "Commande 07 « UP » (" + who + ") : S = 0 pour 100 kHz, 1 pour 1 MHz.").Rd(g);
                FaceKit.Cho(b, "jumpdn", "SAUT - (100 kHz / 1 MHz)", "100 kHz=00,1 MHz=01", "X0000{v}0008;", "Commande 08 « DOWN » (" + who + ").").Rd(g);
                FaceKit.Cho(b, "stepa", "PAS MINI", "HAUT=00,BAS=01", "X000000{v}8E;", "Commande 8E « Step Op Freq » (" + who + ") : monte (0) ou descend (1) d'un pas minimal de 10 ou 100 Hz.").Rd(g);
                FaceKit.Cho(b, "hgsel", "HAM / GEN", "RADIOAMATEUR=00,GÉNÉRAL=01", "X000000{v}0D;", "Commande 0D « HAM/GEN » (" + who + ") : H/G = 0 / 1 ; l'état se lit dans les drapeaux (bit 1 de l'octet 1).").Rd(g);
                FaceKit.Act(b, "a2b", "A = B", "X0000000085;", "Commande 85 « A=B » (" + who + ") : copie le VFO affiché dans l'autre VFO.").Rd(g);
                if (K != "ft840")
                {
                g = new FGrp("f_ct", "CTCSS / AFFICHEUR"); gs.Add(g);
                FaceKit.Cho(b, "ctcss", "TONALITÉ CTCSS (relais)", Y5T.ItemsIndex(Y5T.ToneMp, 0), "X000000{v}90;", "Commande 90 « CTCSS / Encoder Frequency » (" + who + ") : code 00 à 20h (67,0 à 250,3 Hz, table du manuel) ; l'état n'est pas relu.").Rd(g);
                FaceKit.Cho(b, "dim", "LUMINOSITÉ AFFICHEUR", StrNum(0, 7, "NIVEAU "), "X000000{v}F8;", "Commande F8 « Display Brightness » (" + who + ") : 0 à 7 (le plus clair).").Rd(g);
                }
                g = new FGrp("f_st", "ÉTAT DU POSTE (drapeaux FA)"); gs.Add(g);
                FaceKit.Led(b, "l_gen", "GEN", "GN;", "^GN(?<v>[01]);$", "amber", "Commande FA, premier octet de drapeaux, bit 1 (" + who + ") : fonctionnement GEN.").Rd(g);
                FaceKit.Led(b, "l_mr", "MÉMOIRE", "MR;", "^MR(?<v>[01]);$", "amber", "Commande FA, premier octet, bit 5 : fonctionnement sur mémoire.").Rd(g);
            }
            else if (K == "ft600")
            {
                string who = "manuel FT-600 / System 600 p.33-36";
                g = new FGrp("f_vm", "MÉMOIRES / VFO"); gs.Add(g);
                FaceKit.Cho(b, "mrec", "RAPPEL MÉMOIRE", StrNum(1, 100, "MÉMOIRE "), "X000000{v}02;", "Commande 02 « Recall Memory » (" + who + ") : CH = 1 à 64h (mémoires 1 à 100) ; rappel seulement.").Rd(g);
                FaceKit.Act(b, "vforec", "RAPPEL VFO", "X0000000005;", "Commande 05 « Recall VFO » (" + who + ") : revient au dernier VFO utilisé.").Rd(g);
                FaceKit.Act(b, "rx2tx", "FRÉQ. RX > TX", "X0000000085;", "Commande 85 « VFO Rx -> Tx » (" + who + ") : copie la fréquence de réception dans la fréquence d'émission.").Rd(g);
                FaceKit.Cho(b, "stepa", "PAS MINI", "HAUT=00,BAS=01", "X000000{v}8E;", "Commande 8E « Step Op Freq » (" + who + ") : monte (0) ou descend (1) d'un pas minimal de 10 ou 100 Hz.").Rd(g);
                g = new FGrp("f_st", "ÉTAT DU POSTE (drapeaux FA)"); gs.Add(g);
                FaceKit.Led(b, "l_lk", "VERROU", "LK;", "^LK(?<v>[01]);$", "amber", "Commande FA, 1er octet, bit 0 (" + who + ") : verrou du panneau actif.").Rd(g);
                FaceKit.Led(b, "l_mr", "MÉMOIRE", "MR;", "^MR(?<v>[01]);$", "amber", "Commande FA, 1er octet, bit 5 : fonctionnement sur mémoire (bit 7 = VFO).").Rd(g);
                FaceKit.Led(b, "l_tu", "ATU EN ACCORD", "TU;", "^TU(?<v>[01]);$", "amber", "Commande FA, 3e octet, bit 5 : accord de l'antenne en cours.").Rd(g);
            }
            else if (K == "ft1000" || K == "ft1000d")
            {
                g = new FGrp("f_vm", "VFO / MÉMOIRE / CADRAN"); gs.Add(g);
                FaceKit.Act(b, "a2b", "A = B", "X0000000085;", "Commande 85 « A > B » (manuel FT-1000 p.37) : copie le VFO principal dans le sous-VFO.").Rd(g);
                FaceKit.Act(b, "clrclar", "CLAR 0", "X000000FF09;", "Commande 09, C1 = FFh (p.37) : remet le décalage du clarifier à zéro.").Rd(g);
                FaceKit.Cho(b, "dlock", "VERROU DU CADRAN", "CADRAN PRINCIPAL VERROUILLÉ=01,CADRAN PRINCIPAL LIBRE=00,SOUS-CADRAN VERROUILLÉ=81,SOUS-CADRAN LIBRE=80", "X000000{v}04;", "Commande 04 « LOCK » (p.37) : P = 1 / 0 pour le cadran principal, 81h / 80h pour le sous-cadran ; l'état principal est relu dans les drapeaux.").Rd(g);
                FaceKit.Cho(b, "stepa", "PAS MINI VFO-A", "HAUT=00,BAS=01", "X000000{v}8E;", "Commande 8E « Step main vfo (A) » (p.37) : d'un pas minimal de 10 ou 100 Hz.").Rd(g);
                FaceKit.Cho(b, "jumpup", "SAUT + (100 kHz / 1 MHz)", "VFO principal +100 kHz=0000,VFO sous +100 kHz=0001,VFO principal +1 MHz=0100,VFO sous +1 MHz=0101", "X0000{v}07;", "Commande 07 « UP » (p.37) : V = 0 principal / 1 sous-VFO, S = 0 pour 100 kHz, 1 pour 1 MHz.").Rd(g);
                FaceKit.Cho(b, "jumpdn", "SAUT - (100 kHz / 1 MHz)", "VFO principal -100 kHz=0000,VFO sous -100 kHz=0001,VFO principal -1 MHz=0100,VFO sous -1 MHz=0101", "X0000{v}08;", "Commande 08 « DOWN » (p.37).").Rd(g);
                string mem = ""; for (int i = 1; i <= 99; i++) { if (mem.Length > 0) mem += ","; mem += "MÉMOIRE " + i + "=" + (i - 1).ToString("X2"); }
                FaceKit.Cho(b, "mrec", "RAPPEL MÉMOIRE", mem, "X000000{v}02;", "Commande 02 « Recall Memory » (p.37) : CH = 0 à 63h pour les mémoires 1 à 99 ; rappel seulement.").Rd(g);
                FaceKit.Cho(b, "mtov", "MÉMOIRE > VFO A", mem, "X000000{v}06;", "Commande 06 « M > VFO A » (p.37) : copie la mémoire dans le VFO principal.").Rd(g);
                g = new FGrp("f_ant", "DUAL / FILTRES / AFFICHEUR"); gs.Add(g);
                FaceKit.Tog(b, "dual", "DUAL RX", "X000000{v}83;", "01", "00", "Commande 83 « DUAL » (p.37) : double réception en service (01) ou non (00) ; l'état est relu dans les drapeaux (octet 1, bit 1).").Rd(g);
                FaceKit.Cho(b, "bw", "FILTRE (principal / sous-VFO)", "PRINCIPAL 2.4 kHz=00,PRINCIPAL 2.0 kHz=01,PRINCIPAL 500 Hz=02,PRINCIPAL 250 Hz=03,SOUS-VFO 2.4 kHz=80,SOUS-VFO 2.0 kHz=81,SOUS-VFO 500 Hz=82,SOUS-VFO 250 Hz=83", "X000000{v}8C;", "Commande 8C « BANDWIDTH » (p.37) : filtre du VFO principal (0 à 3), du sous-VFO avec le bit 80h ; l'état n'est pas relu.").Rd(g);
                FaceKit.Cho(b, "dim", "LUMINOSITÉ AFFICHEUR", StrNum(1, 19, "NIVEAU "), "X000000{v}F8;", "Commande F8 « DIM Level » (p.37) : 1 à 13h (le plus clair).").Rd(g);
            }
            string nc = null;
            if (mp) nc = "NON commandable par CAT sur le FT-1000MP (manuel Mark-V p.86-97) : gains AF / RF, squelch, SHIFT / WIDTH, contour, NB, NOTCH, AGC, IPO / ATT, VOX, MONITOR, puissance, bande (la bande se choisit par la fréquence), mémoires (écriture : commande 03 / 8D refusées par le programme), menu. Les mesures F7 M = 01 / 83 / 84 / 86 / 87 / F0-F6 et le décalage relais F9 (0 à 500 kHz) sont dans le catalogue de la fenêtre Ajouter.";
            else if (K == "ft920") nc = "NON commandable par CAT sur le FT-920 (manuel p.85-87) : gains AF / RF, squelch, SHIFT / WIDTH, NB, NOTCH, AGC, IPO / ATT, VOX, puissance, menu, écriture des mémoires (03 : non envoyée), filtre 8C (note 10 ambiguë : catalogue seulement), VFO-B (8A : catalogue seulement), rappel de mémoire 02 (catalogue seulement).";
            else if (K == "ft100") nc = "NON commandable par CAT sur le FT-100 / 100D (manuel en français p.96-101) : gains AF / RF, squelch, SHIFT, NB, NOTCH, DSP, AGC, ATT / IPO, VOX, puissance, menu, mémoires, bande. Les drapeaux d'état Status 0-7 sont lisibles : seuls ceux dont la position du bit est sans ambiguïté sont des voyants (Status 2 et 3 non repris, texte du manuel confus).";
            else if (K == "ft990") nc = "NON commandable par CAT sur le FT-990 (manuel p.40-43) : gains AF / RF, squelch, SHIFT, WIDTH, NB, NOTCH, AGC, ATT, VOX, puissance, menu, mémoires (03, 06, 8D : non envoyées), décalage relais F9 (catalogue seulement).";
            else if (K == "ft1000" || K == "ft1000d") nc = "FT-1000 / FT-1000D (manuel FT-1000 p.37-38 et addendum « Revision 6.0+ EPROM ») : commandes 01 à 0F, 10, 81 à 85, 8A, 8C, 8E, F7, F8, F9, FA proposées ; NON commandable par CAT : gains AF / RF, squelch, SHIFT / WIDTH, NB, NOTCH, AGC, IPO / ATT, VOX, puissance, contour, menu. Non envoyées (elles écrivent dans les mémoires) : 03 VFO > M et 8D saut de mémoire. Le décalage relais F9 (0 à 19999 Hz) est dans le catalogue de la fenêtre Ajouter. Le FT-1000D est supposé identique (même manuel).";
            else if (K == "ft736r") nc = "FT-736R (manuel p.44-46, 25 opcodes) : NON commandable par CAT : gains AF / RF, squelch (le seuil), SQL / TONE, MIC / DRIVE, SHIFT / NOTCH, NB, PROC, KEYER, BURST, MONITOR, AGC, VOX, ATT, préampli, bande (par la fréquence), canaux mémoire (0x02 / 0x03 de l'AQS ne sont pas des mémoires de fréquence : non envoyés), écriture des indicatifs AQS (05, F5, n4, n5) et du message numérique (16, 26, 36) non envoyés. Le poste ne renvoie que E7 (squelch : 00 fermé, 80h ouvert) et F7 (S-mètre 30h à ADh).";
            else if (K == "ft767gx") nc = "FT-767GX (manuel p.34-36, 17 opcodes) : NON commandable par CAT : gains AF / RF, squelch, SHIFT / NOTCH, NB, PROC, KEYER, AGC, ATT, VOX, puissance, PTT par le CAT (le PTT se commande par la broche 4 de la prise CAT, pas par une trame : rien n'est envoyé), écriture des mémoires (0A 60 VFO > M et 0A 70 échange VFO / mémoire non envoyés). Voir le bloc d'état de 86 octets : fréquences, modes, drapeaux.";
            else if (K == "ft757gx2") nc = "FT-757GXII (manuel p.30-32, 12 opcodes) : NON commandable par CAT : gains AF / RF, squelch, SHIFT, NOTCH, NB, PROC, KEYER, AGC, ATT, VOX, PTT (broche 4 de la prise CAT), SCAN, FAST, écriture des mémoires (03 « M » et 0B « SWAP » non envoyés). FT-757GX (premier modèle) : le manuel disponible (supplément technique) ne contient pas de chapitre CAT.";
            else if (K == "ft747gx") nc = "FT-747GX (manuel p.27-30, 14 opcodes) : NON commandable par CAT : gains AF / RF, squelch, SHIFT, NB, ATT, AGC, FAST, PRI, SCAN ; écriture des mémoires (03 « VFO_TO_M ») non envoyée. Pas de commande PACING (0E) envoyée.";
            else if (K == "ft600") nc = "FT-600 / System 600 (manuel dealer en ligne p.33-36, 13 opcodes) : NON commandable par CAT : gains, squelch, SHIFT, NB, AGC, ATT, VOX, puissance, SPLIT, VFO A/B, verrou, tuner (aucun opcode) ; non envoyés : 03 (écrit une mémoire), 50 (point de porteuse, W = 0 écrit en mémoire), 8A (fréquence d'émission : catalogue seulement). Modes lus : 00 LSB, 01 USB, 02 CW large, 03 CW étroit, 04 AM, 05 J2B.";
            else if (K == "ft890" || K == "ft900") nc = (K == "ft890" ? "FT-890 (manuel p.32-35)" : "FT-900 (manuel p.43-48)") + " : NON commandable par CAT : gains AF / RF, squelch, SHIFT / WIDTH, NB, NOTCH, AGC, ATT, VOX, puissance, PROC, menu ; non envoyées (écrivent dans les mémoires) : 03 VFO > M et 8D saut de mémoire. Le décalage relais F9 (0 à " + (K == "ft890" ? "200 kHz" : "500 kHz") + ") est dans le catalogue." + (K == "ft890" ? " ATTENTION : le manuel FT-890 donne SPLIT marche = T 0 (inverse des FT-900 / 990 / 1000) : appliqué ici, le voyant lu dans les drapeaux (bit 2) permet de le vérifier." : "");
            else if (K == "ft840") nc = "FT-840 (manuel d'utilisation p.36-39, 24 opcodes ; chapitre CAT absent du scan local, lu sur ManualsLib) : NON commandable par CAT : gains AF / RF, squelch, SHIFT / WIDTH, NB, NOTCH, AGC, ATT, VOX, puissance, menu, CTCSS et luminosité (opcodes 90 et F8 absents du FT-840) ; non envoyées (écrivent dans les mémoires) : 03 VFO > M et 8D saut de mémoire.";
            else nc = "Manuel d'utilisation sans texte exploitable (page numérisée) ou sans chapitre CAT : seules les commandes déjà utilisées par le programme (d'après des sources publiques) sont proposées ; rien de plus n'a été ajouté à la face avant.";
            b.R.Notes.Add(nc);
            if (gs.Count > 0) { FaceKit.Pack(b, gs, new FaceKit.Col(1250, 600, 464, 900), new FaceKit.Col(10, 830, 660, 900)); }
        }
    }
}
