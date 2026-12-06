using System;
using System.Collections.Generic;

namespace HamRadioLink
{
    // Catalogues de commandes CAT (fenêtre « Ajouter ») des Yaesu à protocole binaire de 5 octets, dans le même format que Catalogs.D :
    //   « commande | nom | envoi | lecture ». Les jetons d'envoi sont ceux du « CAT texte » de Y5Link / YLegLink (FA, MD, TX1, CL1, SA1... et « X » + 10 chiffres hexadécimaux = trame brute
    //   dans l'ordre d'envoi, P1 P2 P3 P4 puis l'opcode pour les FT-8xx, « 4e octet = P1 » pour les anciens postes à bloc d'état) ; un espace sépare les groupes P pour que le modèle de la fenêtre Ajouter les lise.
    // Sources : manuels d'utilisation FT-817ND (p.72-73), FT-857D (p.114-116), FT-847 (p.91-93), FT-100D en français (p.96-101), FT-920 (p.85-87), FT-1000MP Mark-V (p.86, 94-97), FT-990 (p.40-43, pages lues à l'écran).
    public static class CatalogsY5
    {
        // clef du catalogue d'un poste Yaesu à trames de 5 octets (null si le poste n'en a pas) ; enregistre les catalogues dans Catalogs.D au premier appel
        public static string Key(RadioDef d)
        {
            if (d == null || !(d.Bin || d.Leg != null)) return null; Add(Catalogs.D);
            switch (d.Key)
            {
                case "ft817": case "ft818": case "rocket": return "y5-ft817";
                case "ft857": case "ft897": return "y5-ft857";
                case "ft847": return "y5-ft847";
                case "ft650": return "y5-ft650";
                case "ft100": return "leg-ft100";
                case "ft920": return "leg-ft920";
                case "ft1000mp": case "ft1000mpv": case "ft1000mpvf": return "leg-ftmp";
                case "ft990": return "leg-ft990";
                case "ft1000": case "ft1000d": return "leg-ft1000";
                case "ft736r": return "leg-ft736";
                case "ft767gx": return "leg-ft767";
                case "ft757gx2": return "leg-ft757";
                case "ft747gx": return "leg-ft747";
                case "ft890": return "leg-ft890";
                case "ft840": return "leg-ft840";
                case "ft900": return "leg-ft900";
                case "ft600": return "leg-ft600";
            }
            return "leg-base";
        }

        public static void Add(Dictionary<string, string> D)
        {
            D["y5-ft817"] = @"
00|LOCK ON|LK1;|
80|LOCK OFF|LK0;|
01|SET FREQUENCY (P1-P4 = 8 chiffres BCD, pas de 10 Hz)|FAP1P1P1P1P1P1P1P1P1;|FA;
02|SPLIT ON|SP1;|
82|SPLIT OFF|SP0;|
03|READ FREQUENCY & MODE STATUS (5 octets)||FA;
03|READ MODE (5e octet de la lecture 03)||MD;
05|CLAR ON|CL1;|
85|CLAR OFF|CL0;|
F5|CLAR FREQUENCY (signe + ; P3 P4 = kHz / 100 Hz BCD)|CF+P1P1P1P1;|
07|OPERATING MODE (00 LSB 01 USB 02 CW 03 CWR 04 AM 08 FM 0A DIG 0C PKT ; 88 = FM étroit FT-857/897)|MDP1P1;|MD;
08|PTT ON|TX1;|TX;
88|PTT OFF|TX0;|TX;
09|REPEATER OFFSET DIRECTION (09 - / 49 + / 89 simplex)|RPP1P1;|
F9|REPEATER OFFSET FREQUENCY (8 chiffres BCD, pas de 10 Hz ; exemple du manuel incohérent)|X P1P1P1P1P1P1P1P1 F9;|
0A|CTCSS/DCS MODE (0A DCS / 2A CTCSS / 4A encodeur / 8A arrêt)|CTP1P1;|
0B|CTCSS TONE FREQUENCY (P1 P2 = fréquence x 10 en BCD : 0885 = 88,5 Hz)|X P1P1P1P1 00000B;|
0C|DCS CODE (P1 P2 : 0023 = DCS 023)|X P1P1P1P1 00000C;|
81|VFO A/B (bascule)|VS;|
E7|READ RX STATUS : S-MÈTRE (bits 0-3)||SM;
E7|READ RX STATUS : SQUELCH (bit 7)||BY;
E7|READ RX STATUS : CODE CTCSS/DCS NON RECONNU (bit 6)||CU;
E7|READ RX STATUS : DISCRIMINATEUR HORS CENTRE (bit 5)||DO;
F7|READ TX STATUS : ÉMISSION (bit 7)||TX;
F7|READ TX STATUS : PUISSANCE PO (bits 0-3)||PO;
F7|READ TX STATUS : SWR ÉLEVÉ (bit 6)||SW;
0F|POWER ON (5 octets factices puis 0F ; pas avec piles alcalines ni FNB-85)|PN;|
8F|POWER OFF|PF;|
BB|LECTURE EEPROM, VFO A/B : adresse 0055 bit 0 (non documenté par le manuel ; lecture seule)||EB00550;
BB|LECTURE EEPROM, SPLIT : adresse 007A bit 7 (non documenté ; lecture seule)||EB007A7;
";
            D["y5-ft857"] = @"
00|LOCK ON|LK1;|
80|LOCK OFF|LK0;|
01|SET FREQUENCY (P1-P4 = 8 chiffres BCD, pas de 10 Hz)|FAP1P1P1P1P1P1P1P1P1;|FA;
02|SPLIT ON|SP1;|
82|SPLIT OFF|SP0;|
03|READ FREQUENCY & MODE STATUS (5 octets)||FA;
03|READ MODE (5e octet de la lecture 03 ; 82 = CW étroit, 06 = WFM, 88 = FM étroit)||MD;
05|CLAR ON|CL1;|
85|CLAR OFF|CL0;|
F5|CLAR FREQUENCY (signe + ; P3 P4 = kHz / 100 Hz BCD)|CF+P1P1P1P1;|
07|OPERATING MODE (00 LSB 01 USB 02 CW 03 CWR 04 AM 08 FM 88 FM-N 0A DIG 0C PKT)|MDP1P1;|MD;
08|PTT ON|TX1;|TX;
88|PTT OFF|TX0;|TX;
09|REPEATER OFFSET DIRECTION (09 - / 49 + / 89 simplex)|RPP1P1;|
F9|REPEATER OFFSET FREQUENCY (8 chiffres BCD, pas de 10 Hz)|X P1P1P1P1P1P1P1P1 F9;|
0A|CTCSS/DCS MODE (0A DCS / 0B décodeur DCS / 0C encodeur DCS / 2A CTCSS / 3A décodeur CTCSS / 4A encodeur CTCSS / 8A arrêt)|CTP1P1;|
0B|CTCSS TONE FREQUENCY (P1P2 = TX, P3P4 = RX, fréquence x 10 en BCD : 08851000 = 88,5 TX / 100,0 RX)|X P1P1P1P1P1P1P1P1 0B;|
0C|DCS CODE (P1P2 = TX, P3P4 = RX : 00230371 = 023 TX / 371 RX)|X P1P1P1P1P1P1P1P1 0C;|
81|VFO A/B (bascule)|VS;|
E7|READ RX STATUS : S-MÈTRE (bits 0-3)||SM;
E7|READ RX STATUS : SQUELCH (bit 7)||BY;
E7|READ RX STATUS : CODE CTCSS/DCS NON RECONNU (bit 6)||CU;
E7|READ RX STATUS : DISCRIMINATEUR HORS CENTRE (bit 5)||DO;
F7|READ TX STATUS : ÉMISSION (bit 7)||TX;
F7|READ TX STATUS : PUISSANCE PO (bits 0-3)||PO;
F7|READ TX STATUS : SWR ÉLEVÉ (bit 6)||SW;
8F|POWER OFF (sources publiques, pas dans le manuel FT-857D)|PF;|
BB|LECTURE EEPROM, VFO A/B : adresse 0068 bit 0 (non documenté ; lecture seule)||EC00680;
BB|LECTURE EEPROM, SPLIT : adresse 008D bit 7 (non documenté ; lecture seule)||EC008D7;
";
            D["y5-ft847"] = @"
00|CAT ON|X0000000000;|
80|CAT OFF|X0000000080;|
08|PTT ON (TX)|TX1;|TX;
88|PTT OFF (RX)|TX0;|TX;
4E|SATELLITE MODE ON|SA1;|
8E|SATELLITE MODE OFF|SA0;|
01|SET MAIN VFO FREQUENCY (8 chiffres BCD, pas de 10 Hz)|FAP1P1P1P1P1P1P1P1P1;|FA;
11|SET SAT RX VFO FREQUENCY|F1P1P1P1P1P1P1P1P1P1;|F1;
21|SET SAT TX VFO FREQUENCY|F2P1P1P1P1P1P1P1P1P1;|F2;
07|SET MAIN VFO MODE (00 LSB 01 USB 02 CW 03 CWR 04 AM 08 FM 82 CWN 83 CWRN 84 AMN 88 FMN)|MDP1P1;|MD;
17|SET SAT RX VFO MODE|M1P1P1;|M1;
27|SET SAT TX VFO MODE|M2P1P1;|M2;
0A|MAIN VFO CTCSS/DCS MODE (0A DCS / 2A CTCSS ENC+DEC / 4A CTCSS ENC / 8A arrêt)|CTP1P1;|
1A|SAT RX VFO CTCSS/DCS MODE|X P1P1 000000 1A;|
2A|SAT TX VFO CTCSS/DCS MODE|X P1P1 000000 2A;|
0B|MAIN VFO CTCSS TONE FREQUENCY (octet D1, table p.93 : 0D = 100,0 Hz)|X P1P1 000000 0B;|
1B|SAT RX VFO CTCSS TONE FREQUENCY|X P1P1 000000 1B;|
2B|SAT TX VFO CTCSS TONE FREQUENCY|X P1P1 000000 2B;|
0C|MAIN VFO DCS CODE (2 octets BCD : 0754 = DCS 754)|X P1P1P1P1 0000 0C;|
1C|SAT RX VFO DCS CODE|X P1P1P1P1 0000 1C;|
2C|SAT TX VFO DCS CODE|X P1P1P1P1 0000 2C;|
09|REPEATER SHIFT (09 - / 49 + / 89 simplex)|RPP1P1;|
F9|REPEATER OFFSET (8 chiffres BCD, pas de 10 Hz : 00500000 = 5 MHz)|X P1P1P1P1P1P1P1P1 F9;|
E7|RECEIVER STATUS : S-MÈTRE (5 bits)||S5;
E7|RECEIVER STATUS : SQUELCH (bit 7)||BY;
F7|TRANSMIT STATUS : ÉMISSION (bit 7)||TX;
F7|TRANSMIT STATUS : PUISSANCE PO (5 bits)||P5;
03|READ MAIN VFO FREQUENCY & MODE||FA;
03|READ MAIN VFO MODE||MD;
13|READ SAT RX VFO FREQUENCY & MODE||F1;
13|READ SAT RX VFO MODE||M1;
23|READ SAT TX VFO FREQUENCY & MODE||F2;
23|READ SAT TX VFO MODE||M2;
";
            D["y5-ft650"] = @"
01|SET FREQUENCY|FAP1P1P1P1P1P1P1P1P1;|FL;
07|OPERATING MODE (00 LSB 01 USB 02 CW 03 CWR 04 AM 08 FM)|MDP1P1;|ML;
08|PTT ON|TX1;|TL;
88|PTT OFF|TX0;|TL;
";
            D["leg-ft100"] = @"
01|SPLIT ON/OFF (P1 = 00 arrêt, 01 marche)|SPP1;|SP;
05|MODE VFO : VFO-A (00) / VFO-B (01)|VFP1;|VF;
0A|SET FREQUENCY (4 octets BCD, 1,25 Hz par pas ; envoyé dans l'ordre inverse)|FAP1P1P1P1P1P1P1P1P1;|FA;
0C|OPERATING MODE (00 LSB 01 USB 02 CW 03 CWR 04 AM 05 DIG 06 FM 07 WFM)|MDP1P1;|MD;
0F|PTT ON/OFF (P1 = 01 émission, 00 réception)|TXP1;|TX;
10|MISE A JOUR STATUT (32 octets : fréquence, mode, CTCSS, DCS, drapeaux, CLAR, pas, filtre)||FA;
10|STATUT : MODE (octet +4, bits 0-3)||MD;
84|DÉCALAGE RELAIS (00 simplex, 01 -, 02 +)|RPP1P1;|
8C|SÉLECTION FILTRE (00 2,4 kHz, 01 6,0 kHz, 02 500 Hz, 03 300 Hz)|X 000000 P1P1 8C;|
90|TONALITÉ CTCSS (P1 = 00 à 26 hex, tableau p.100)|X 000000 P1P1 90;|
91|CODE DCS (P1 = 00 à 67 hex, tableau p.100)|X 000000 P1P1 91;|
92|MODE CTCSS/DCS (00 arrêt, 01 CTCSS ENC, 02 CTCSS TSQ, 03 DCS)|X 000000 P1P1 92;|
F7|READ METER : S-MÈTRE (octet +3)||SM;
F7|READ METER : PUISSANCE DIRECTE (octet +1)||PO;
F7|READ METER : ALC (octet +8)||AL;
F7|READ METER : MICRO, SQUELCH, TEMPÉRATURE, COURANT (octets +4 à +7, +2 REV) : non repris||
FA|READ STATUS FLAGS : SPLIT (Status 0 bit 0)||SP;
FA|READ STATUS FLAGS : VFO B (Status 1 bit 2)||VF;
FA|READ STATUS FLAGS : BUSY (Status 6 bit 3)||BZ;
FA|READ STATUS FLAGS : AGC LENT (Status 6 bit 5)||AS;
FA|READ STATUS FLAGS : AGC RAPIDE (Status 6 bit 6)||AF;
FA|READ STATUS FLAGS : ROS ÉLEVÉ (Status 5 bit 7)||HS;
FA|READ STATUS FLAGS : BREAK-IN (Status 5 bit 1)||BK;
FA|READ STATUS FLAGS : KEYER (Status 5 bit 2)||KE;
FA|READ STATUS FLAGS : ARTS (Status 5 bit 0)||AR;
FA|READ STATUS FLAGS : PROC (Status 7 bit 5)||PC;
FA|READ STATUS FLAGS : NB (Status 7 bit 6)||NB;
FA|READ STATUS FLAGS : VOX (Status 7 bit 7)||VX;
FA|READ STATUS FLAGS : DSP NR (Status 4 bit 3)||NR;
FA|READ STATUS FLAGS : DSP NOTCH (Status 4 bit 2)||NT;
FA|READ STATUS FLAGS : DSP BPF (Status 4 bit 1)||BP;
FA|READ STATUS FLAGS : VERROU PANNEAU (Status 4 bit 4)||PL;
";
            D["leg-ft920"] = @"
01|SPLIT ON/OFF (P1 = 00 / 01)|SPP1;|SP;
02|RECALL MEMORY (P1 = 01 à 7A hex ; non repris : ne s'envoie pas depuis le programme)||
03|MEMORY OPERATIONS (P1 = canal, P2 = 00 stocker, 01 effacer, 02 rappeler) : NON ENVOYÉ, modifie les mémoires||
05|RECALL VFO (P1 = 00 VFO-A, 01 VFO-B)|VFP1;|VF;
06|COPY MEMORY DATA TO VFO-A (P1 = canal 01 à 7A hex)|X 000000 P1P1 06;|
09|CLARIFIER OPERATIONS (P1 = 00/01 RX arrêt/marche, 80/81 TX, FF réglage ; P2 = 00 +, FF - ; P3 = kHz ; P4 = 100/10 Hz)|CRP1;|CR;
0A|SET VFO-A FREQUENCY|FAP1P1P1P1P1P1P1P1P1;|FA;
0C|MODE SETTING (VFO-A : 00 LSB 01 USB 02 CW-USB 03 CW-LSB 04 AM 06 FM 07 FM-N 08 DATA-LSB 0A DATA-USB 0B DATA-FM)|MDP1P1;|MD;
0E|UPDATE INTERVAL PACING (pause entre octets) : NON ENVOYÉ||
0F|PTT ON/OFF|TXP1;|TX;
10|STATUS UPDATE (P1 = 01 canal, 02 données VFO/MEM 28 octets, 03 VFO A et B, 04 mémoire)||FA;
70|KEYER COMMANDS (1B 01 P3 : 00-03 mémoires, 04 ID, 05 contest, 06 bas, 07 haut, 08 lecture sans émettre, 09 écriture NON ENVOYÉ)|X 00 P1P1 011B 70;|
81|TUNER ON/OFF (P1 = 00 / 01)|TUP1;|TU;
82|TUNER START|TG;|
84|REPEATER SHIFT (00 simplex, 01 -, 02 +)|RPP1P1;|
8A|SET VFO-B FREQUENCY (non repris : pas de lecture du VFO-B sur ce poste dans le programme)||
8C|BANDWIDTH (P1 = paramètre de mode VFO-A 00-04 / VFO-B 80-84, Large ou Étroit ; note 10 ambiguë)||
90|TONE FREQUENCY (P1 = encodeur 00 à 28 hex, P2 = décodeur 00 à 27 hex ; 00 = arrêt)|X 0000 P1P1P1P1 90;|
F7|READ METER (P1 = 00 : S/PO, ALC, tension, courant)||SM;
F7|READ METER : ALC||AL;
F7|READ METER : TENSION||VC;
F7|READ METER : COURANT||IC;
F7|READ METER (P1 = 01 FWD REV SHIFT PITCH ; 02 SQL HPF LPF ; 03 NR PROC DISC RMC) : non repris||
FA|READ STATUS FLAGS : SPLIT (octet 0)||SP;
FA|READ STATUS FLAGS : TUNER (octet 2)||TU;
";
            D["leg-ftmp"] = @"
01|SPLIT ON/OFF (T = 01 marche, 00 arrêt)|SPP1;|SP;
02|RECALL MEMORY (X = 01 à 71 hex = mémoires 1-99, P1-P9, QMB 1-5)|X 000000 P1P1 02;|
03|MEMORY CHANNEL ENTER / MASK / UNMASK : NON ENVOYÉ, modifie les mémoires||
04|TUNING KNOB LOCK (P = 00 principal verrouillé, 01 libre, 02 sous-cadran verrouillé, 03 libre)|X 000000 P1P1 04;|
05|SELECT VFO (V = 00 VFO-A, 01 VFO-B)|VFP1;|VF;
06|COPY MEMORY X TO LAST-USED VFO|X 000000 P1P1 06;|
07|STEP VFO-A/B UP (U = 00 100 kHz / 01 1 MHz, V = 00 VFO-A / 01 VFO-B)|X 0000 P1P1P1P1 07;|
08|STEP VFO-A/B DOWN (U, V comme 07)|X 0000 P1P1P1P1 08;|
09|CLARIFIER (C1 C2 C3 offset ; C4 = 00/01 RX, 80/81 TX, FF effacer)|CRP1;|CR;
09|CLARIFIER CLEAR|X 000000 FF 09;|
0A|SET VFO-A FREQUENCY|FAP1P1P1P1P1P1P1P1P1;|FA;
0C|OPERATING MODE (00 LSB 01 USB 02 CW 03 CW-R 04 AM 05 AM sync 06 FM 07 FM-W 08 RTTY-L 09 RTTY-U 0A PKT-L 0B PKT-F)|MDP1P1;|MD;
0E|ADD N-MILLISECS DELAY BETWEEN BYTES : NON ENVOYÉ||
0F|TRANSMITTER ON/OFF|TXP1;|TX;
10|STATUS UPDATE (U = 00 1863 octets, 01 canal, 02 données de fonctionnement 16 octets, 03 VFO A et B 32 octets, 04 mémoire)||FA;
70|ELECTRONIC KEYER (K2 = 00-03 messages, 04 CQ/ID, 05 numéro, 06 -1, 07 +1, 08 lecture sans émettre, 09 écriture NON ENVOYÉ)|X 00 P1P1 011B 70;|
75|EDSP (P1 P2 : P2 = 30 RX coupé, 31 AM, 32 SSB, 40-4E filtres AF / bruit / notch / égaliseur, B0-B3 émission)|X 0000 P1P1P1P1 75;|
81|TUNER ON/OFF (T = 01 / 00)|X 000000 P1P1 81;|
82|TUNER START|X0000000082;|
83|DUAL RECEIVE ON/OFF (D = 01 / 00)|X 000000 P1P1 83;|
84|REPEATER SHIFT (R = 00 simplex, 01 -, 02 +)|X 000000 P1P1 84;|
85|COPY VFO DISPLAY A TO B / B TO A|X0000000085;|
8A|SET VFO-B FREQUENCY|FBP1P1P1P1P1P1P1P1P1;|FB;
8C|BANDWIDTH 2e et 3e FI (X4 : 09 THRU, 00/01/02/03 à 8,2 MHz ; 84/80/81/82/83 à 455 kHz)|X 000000 P1P1 8C;|
8D|MEM CHANNEL SCAN SKIP : NON ENVOYÉ, modifie les mémoires||
8E|STEP VFO-A UP (00) / DOWN (01)|X 000000 P1P1 8E;|
90|CTCSS ENCODER TONE (E = 00 à 20 hex, 33 tonalités ; envoyé 4 fois)|X P1P1P1P1P1P1P1P1 90;|
F7|READ METER : S-MÈTRE PRINCIPAL (M = 00)||SM;
F7|READ METER : PO (M = 80)||PO;
F7|READ METER : ALC (M = 81)||AL;
F7|READ METER : SWR (M = 85)||SR;
F7|READ METER : SOUS S-MÈTRE (01), IC (83), VCC (84), MIC (86), TUN (87), cadran (F0), pitch CW (F1), SHIFT (F3), WIDTH (F4), contour EDSP (F5), NR EDSP (F6) : non repris||
F9|REPEATER OFFSET (X1 = 10/100 Hz, X2 = 1/10 kHz, X3 = 00-02, X4 = 00 ; 0 à 500 kHz)|X P1P1P1P1P1P1P1P1 F9;|
FA|READ INTERNAL STATUS FLAGS : SPLIT||SP;
FA|READ INTERNAL STATUS FLAGS : VFO B||VF;
";
            D["leg-ft990"] = @"
01|SPLIT (T = 1 marche, 0 arrêt)|SPP1;|SP;
02|RECALL MEMORY (CH = 01 à 5A hex)||
03|VFO > M (copie, cache ou affiche le canal CH) : NON ENVOYÉ, modifie les mémoires||
04|LOCK (tuning knob lock/unlock P = 1/0)|LKP1;|LK;
05|SELECT VFO A/B (V = 0 / 1)|VFP1;|VF;
06|M > VFO (canal CH vers le dernier VFO)||
07|UP (S = 0 : 100 kHz, 1 : 1 MHz)|X P1P1P1P1P1P1P1P1 07;|
08|DOWN (S = 0 : 100 kHz, 1 : 1 MHz)|X P1P1P1P1P1P1P1P1 08;|
09|CLARIFIER (C1 = 1/0 RX, 81h/80h TX, FFh effacer)|CRP1;|CR;
0A|SET OP FREQ (F1-F4 en BCD ; envoyé dans l'ordre inverse)|FAP1P1P1P1P1P1P1P1P1;|FA;
0C|SELECT OP MODE (LSB 0, USB 1, CW 2,4k 2 / 500 Hz 3, AM 6k 4 / 2,4k 5, FM 6 ou 7, RTTY-L 8, RTTY-U 9, PKT-L 0A, PKT-FM 0B)|MDP1P1;|MD;
0E|PACING (délai entre octets) : NON ENVOYÉ||
0F|PTT (T = 1 / 0)|TXP1;|TX;
10|UPDATE (U = 0 : 1508 octets, 1 : 1 octet canal, 2 : 16 octets, 3 : 2 x 16 octets VFO A / B, 4 : 16 octets mémoire)||FA;
81|TUNER (T = 1 / 0)|TUP1;|TU;
82|START (accord du tuner)|TG;|
84|RPT (R = 0 simplex, 1 -, 2 +)|RPP1;|
85|A = B|X0000000085;|
8C|BANDWIDTH (B = 0 : 2,4 kHz, 1 : 2,0 kHz, 2 : 500 Hz, 3 : 250 Hz)|X 000000 P1P1 8C;|
8D|MEMORY SCAN SKIP : NON ENVOYÉ, modifie les mémoires||
8E|STEP OP FREQ (D = 0 haut, 1 bas, pas de 10 ou 100 Hz)|X 000000 P1P1 8E;|
F7|READ METER (4 octets répétés puis F7)||SM;
F8|DIM LEVEL (L = 01 à 0D hex)|X 000000 P1P1 F8;|
F9|RPTR OFFSET (S2 S3 S4 en BCD, 0 à 19999 Hz ; P1 = 00)|X 00 P1P1P1P1P1P1 F9;|
FA|READ FLAGS (3 octets d'état + 2 octets d'identification 09h 90h)||
";
            CatalogsYb2.Add(D);      // anciens Yaesu relus dans leurs manuels (yb2) : écrase y5-ft650
            D["leg-base"] = @"
0A|SET FREQUENCY (4 octets BCD ; envoyé dans l'ordre inverse selon le poste)|FAP1P1P1P1P1P1P1P1P1;|FA;
0C|OPERATING MODE (codes propres au poste)|MDP1P1;|MD;
0F|PTT ON/OFF|TXP1;|TX;
";
        }
    }
}
