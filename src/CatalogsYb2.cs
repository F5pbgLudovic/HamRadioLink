using System;
using System.Collections.Generic;

namespace HamRadioLink
{
    // Catalogues « Ajouter » des anciens Yaesu relus dans leurs manuels numérisés (groupe yb2, 2026-12-02) : FT-736R, FT-767GX, FT-757GXII, FT-747GX, FT-890, FT-900, FT-1000 / 1000D, FT-650.
    // Même format que CatalogsY5 : « opcode | nom | envoi | lecture » ; les trames brutes « X » sont dans l'ordre d'envoi (P4 P3 P2 P1 puis l'opcode pour les postes à paramètres inversés, P1 P2 P3 P4 puis l'opcode pour le FT-736R).
    // Les commandes qui écrivent dans une mémoire sont listées pour information avec la mention « NON ENVOYÉ ».
    public static class CatalogsYb2
    {
        public static void Add(Dictionary<string, string> D)
        {
            D["leg-ft736"] = @"
00|CAT ON (00h) / OFF (80h) : envoyé par la liaison à l'ouverture et à la fermeture||
01|FREQUENCY SET (8 chiffres BCD, pas de 10 Hz ; 1200 MHz : premier quartet C)|FAP1P1P1P1P1P1P1P1P1;|
07|MODE SET (00 LSB, 01 USB, 02 CW, 82 CWN, 08 FM, 88 FMN)|MDP1P1;|
08|TX/RX : émission (08h)|TX1;|
88|TX/RX : réception (88h)|TX0;|
09|SPLIT DIRECTION : 09 moins, 49 plus, simplex = 88 dans le tableau du manuel (c'est aussi la réception : 89 d'après les sources publiques)|RPP1;|
F9|SPLIT OFFSET (8 chiffres BCD, pas de 10 Hz, dans la bande courante)|FOP1P1P1P1P1P1P1P1P1;|
0A|CTCSS STATUS (0A encodeur + décodeur, 4A encodeur, 8A arrêt ; option FTS-8)|CTP1P1;|
FA|CTCSS TONE CODE (P1 = code de la table p.45 : 3Eh = 67,0 Hz à 1Eh = 250,3 Hz ; 1Dh à 15h = tonalités C à Q élevé)|X P1P1 000000 FA;|
0E|FULL DUPLEX ON|SP1;|
8E|FULL DUPLEX OFF|SP0;|
17|FULL DUP RX MODE (codes de MODE SET)|X P1P1 000000 17;|
27|FULL DUP TX MODE (codes de MODE SET)|X P1P1 000000 27;|
1E|FULL DUP RX FREQ (8 chiffres BCD, pas de 10 Hz)|FXP1P1P1P1P1P1P1P1P1;|
2E|FULL DUP TX FREQ (8 chiffres BCD, pas de 10 Hz)|FYP1P1P1P1P1P1P1P1P1;|
0B|AQS ON (nécessaire avant les commandes AQS suivantes)|X 00000000 0B;|
8B|AQS OFF|X 00000000 8B;|
0C|DIGITAL SQUELCH ON|X 00000000 0C;|
8C|DIGITAL SQUELCH OFF|X 00000000 8C;|
0D|CAC : émet un appel d'accès au canal (ÉMET)||
8D|AQS RESET FUNCTION : NON ENVOYÉ||
02|CONTROL FREQ SET (AQS) : NON ENVOYÉ||
03|COMM FREQ SET (AQS) : NON ENVOYÉ||
05|ID CALLSIGN SET (AQS, 05h puis F5h) / CALLSIGN MEM SET (n5h) / GROUP CODE SET (n4h) : écrivent des mémoires, NON ENVOYÉS||
16|SEND DIGITAL MESSAGE (16h, 26h, 36h : 14 caractères ASCII) : NON ENVOYÉ||
E7|TEST SQUELCH STATUS (renvoie 4 fois 00 = fermé ou 80h = ouvert, puis E7h)||BY;
F7|TEST S-METER (renvoie 4 fois un niveau de 30h à ADh, puis F7h)||SM;
";
            D["leg-ft767"] = @"
00|CAT SW (P1 = 00 ON, 01 OFF) : fait par la liaison||
01|CHECK : renvoie l'état seulement (86 octets)||FA;
02|UP 10 Hz|X0000000002;|
03|DOWN 10 Hz|X0000000003;|
04|PROG UP (P1 P2 = pas de 0 à 99,99 kHz en BCD ; ordre P1 / P2 non confirmé)|X 0000 P1P1P1P1 04;|
05|PROG DN (idem)|X 0000 P1P1P1P1 05;|
06|BAND UP (bande radioamateur ou pas de 0,5 MHz)|X0000000006;|
07|BAND DN|X0000000007;|
08|FREQ SET (4 octets BCD, LSD en premier, chiffre des 100 MHz présent)|FAP1P1P1P1P1P1P1P1P1;|FA;
09|VFOMR (P1 = 00 VFO A, 01 VFO B, 02 MR)|X 000000 P1P1 09;|
0A|MEMSEL (P1 = numéro de mémoire 0 à 9)|X 000000 P1P1 0A;|
0A|MODESEL (P1 = 10h LSB, 11h USB, 12h CW, 13h AM, 14h FM, 15h FSK)|MDP1P1;|MD;
0A|HGSEL (P1 = 20h HAM, 21h GEN)|X 000000 P1P1 0A;|
0A|SPLIT TOG (P1 = 30h : bascule ; la liaison lit l'état avant d'agir)|SPP1;|SP;
0A|CLAR TOG (P1 = 40h : bascule ; la liaison lit l'état avant d'agir)|CRP1;|CR;
0A|MTOV (P1 = 50h : mémoire vers VFO)|X000000500A;|
0A|VTOM (P1 = 60h : VFO vers mémoire) : NON ENVOYÉ, écrit une mémoire||
0A|SWAP (P1 = 70h : échange VFO / mémoire) : NON ENVOYÉ, écrit une mémoire||
0A|ACLR (P1 = 80h : coupe split, clarifier et décalage)|X000000800A;|
0C|TONE SET (P1 P2 = fréquence x 10 en BCD, P3 = 00 Q faible / 01 Q élevé ; envoyé P3 P2 P1)|X 00 00 P1P1P1P1 0C;|
0B|ACK : envoyé par la liaison après chaque écho||
00|STATUS UPDATE 86 octets : octet 1 = drapeaux (bit 0 PTT, 1 HAM/GEN, 2 TX inhibé, 3 split, 4 VFO B, 5 mémoire, 6 clarifier, 7 CAT) ; 2-5 fréquence ; 7 mode||FA;
";
            D["leg-ft757"] = @"
01|SPLIT (P1 = 00 arrêt, 01 marche)|SPP1;|SP;
02|MR : rappel de mémoire (P1 = 00 à 09)|X 000000 P1P1 02;|
03|M : mémorisation (P1 = canal 00 à 09) : NON ENVOYÉ, écrit une mémoire||
04|D LOCK (P1 = 00 arrêt, 01 marche)|LKP1;|LK;
05|VFO A/B (P1 = 00 A, 01 B)|VFP1;|VF;
06|M - VFO (P1 = canal 00 à 09)|X 000000 P1P1 06;|
07|BAND UP|X0000000007;|
08|BAND DWN|X0000000008;|
09|CLARIFIER (P1 = 00 arrêt, 01 marche)|CRP1;|CR;
0A|FREQ SET (4 octets BCD, LSD en premier)|FAP1P1P1P1P1P1P1P1P1;|FA;
0B|SWAP VFO et mémoire : NON ENVOYÉ, écrit une mémoire||
0C|MODESEL (00 LSB, 01 USB, 02 CWW, 03 CWN, 04 AM, 05 FM)|MDP1P1;|MD;
0D|HGSEL (P1 = 00 GEN, 01 HAM)|X 000000 P1P1 0D;|
0E|RETURN DELAY (délai entre octets de la réponse) : NON ENVOYÉ||
10|READ STATUS (P1 = 00 : 75 octets ; P1 = 01 : S-mètre seul, 0 à 0Fh)||FA;
10|READ STATUS P1 = 01 : S-mètre (0 à 0Fh)||SM;
";
            D["leg-ft747"] = @"
01|SPLIT (yy = 00 arrêt, 01 marche)|SPP1;|SP;
02|MEMORY : rappel (mm = 00 à 13h)|X 000000 P1P1 02;|
03|VFO_TO_M : écrit une mémoire, NON ENVOYÉ||
04|DLOCK (yy = 00 / 01)|LKP1;|LK;
05|A_BVFO (yy = 00 A, 01 B)|VFP1;|VF;
06|M_TO_VFO (mm = 00 à 13h)|X 000000 P1P1 06;|
07|UP500K|X0000000007;|
08|DN500K|X0000000008;|
09|CLAR (yy = 00 / 01)|CRP1;|CR;
0A|FREQ_SET (f7f8 f5f6 f3f4 0f2 ; 7 chiffres, LSD en premier ; le poste arrondit à 25 Hz)|FAP1P1P1P1P1P1P1P1P1;|FA;
0C|MODE_SET (zz = 00 LSB, 01 USB, 02 CWW, 03 CWN, 04 AMW, 05 AMN, 06 FMW, 07 FMN)|MDP1P1;|MD;
0E|PACING (pp x 5 ms par octet) : NON ENVOYÉ||
0F|PTT (yy = 00 réception, 01 émission)|TXP1;|TX;
10|UPDATE : renvoie 345 octets (drapeaux, fréquence, bande, VFO A, VFO B, mémoires, mode)||FA;
";
            D["leg-ft840"] = @"
01|SPLIT (T = 1 marche, 0 arrêt ; manuel FT-840)|SPP1;|SP;
02|RECALL MEMORY (CH = 1 à 64h : mémoires 1 à 100)|X 000000 P1P1 02;|
03|VFO > M (P2 = 0 copie, 1 masque, 2 démasque) : écrit une mémoire, NON ENVOYÉ||
04|LOCK (P = 1 verrouillé, 0 libre)|LKP1;|LK;
05|A/B (V = 0 VFO A, 1 VFO B)|VFP1;|VF;
06|M > VFO (CH = 1 à 64h)|X 000000 P1P1 06;|
07|UP (S = 0 : 100 kHz, 1 : 1 MHz)|X 0000 P1P1 0007;|
08|DOWN (S = 0 : 100 kHz, 1 : 1 MHz)|X 0000 P1P1 0008;|
09|CLAR (C1 = 1 marche, 0 arrêt, FFh efface le décalage ; C2 = 0 haut / 1 bas, C3 kHz, C4 Hz)|CRP1;|CR;
0A|SET OP FREQ (F1 à F4 en BCD ; envoyé dans l'ordre inverse)|FAP1P1P1P1P1P1P1P1P1;|FA;
0C|MODE (0 LSB, 1 USB, 2 CW large, 3 CW étroit, 4 AM large, 5 AM étroit, 6 ou 7 FM)|MDP1P1;|MD;
0D|HAM/GEN (H/G = 0 / 1)|X 000000 P1P1 0D;|
0E|PACING (N ms entre octets) : NON ENVOYÉ||
0F|PTT (T = 1 émission, 0 réception)|TXP1;|TX;
10|STATUS UPDATE (U = 1 : 1 octet, 2 : 18 / 19 octets, 3 : VFO A et B, 4 : mémoire CH ; sans paramètre 649 octets)||FA;
81|TUNER (T = 1 / 0)|TUP1;|TU;
82|START (accord du tuner)|TG;|
84|RPT/T (R = 0 simplex, 1 -, 2 +)|RPP1;|
85|A=B|X0000000085;|
8D|MEMORY SCAN SKIP (CH, T) : écrit un drapeau de mémoire, NON ENVOYÉ||
8E|STEP OP FREQ (D = 0 haut, 1 bas)|X 000000 P1P1 8E;|
F7|READ METER (4 octets répétés puis F7h)||SM;
F9|RPTR OFFSET (S2 S3 S4 en BCD, 0 à 500 000 Hz ; P1 = 0)|X 00 P1P1P1P1P1P1 F9;|
FA|READ FLAGS (5 octets : 3 octets de drapeaux puis 08h 41h) : octet 1 bit 0 LOCK, 1 GEN, 2 SPLIT, 5 MEM, 6 VFO B ; octet 3 bit 5 TUNER, bit 7 émission||
";

            D["leg-ft600"] = @"
02|RECALL MEMORY (CH = 1 à 64h : mémoires 1 à 100)|X 000000 P1P1 02;|
03|WRITE VFO TO MEMORY (P2 = 0 écrit, 1 masque) : écrit une mémoire, NON ENVOYÉ||
05|RECALL VFO (dernier VFO utilisé)|X0000000005;|
0A|SET RECEIVE FREQ (F1 à F4 en BCD ; envoyé dans l'ordre inverse)|FAP1P1P1P1P1P1P1P1P1;|FA;
8A|SET TRANSMIT FREQ (F1 à F4 en BCD) : fréquence d'émission distincte, NON ENVOYÉ||
0C|MODE (0 LSB, 1 USB, 2 CW large, 3 CW étroit, 4 AM, 8 J2B-LSB large, 9 J2B-USB large, 0E J2B-LSB étroit, 0F J2B-USB étroit)|MDP1P1;|MD;
0F|PTT (T = 1 émission, 0 réception)|TXP1;|TX;
10|STATUS UPDATE (U = 1 : 1 octet, 2 : 19 octets, 3 : 18 octets, 4 : mémoire CH ; sans paramètre 1941 octets)||FA;
50|CARRIER POINT (W = 0 écrit en mémoire, S = 1 applique ; F1 F2 = décalage signé en 10 Hz) : NON ENVOYÉ||
85|VFO Rx > Tx (copie la fréquence RX dans la fréquence TX)|X0000000085;|
8E|STEP OP FREQ (D = 0 haut, 1 bas)|X 000000 P1P1 8E;|
F7|READ METER (4 octets répétés puis F7h)||SM;
FA|READ FLAGS (5 octets : 3 octets de drapeaux puis 06h 04h) : octet 1 bit 0 LOCK, 5 MEM, 7 VFO ; octet 2 bit 0 PTT CAT, 1 pause scan, 3 J2B étroit, 4 A1A étroit, 5 J2B ; octet 3 bit 1 sortie 10 W, 5 tuner, 7 émission||
";
            D["leg-ft890"] = @"
01|SPLIT (T = 0 marche, 1 arrêt : écrit ainsi dans le manuel FT-890 ; l'inverse sur FT-900 / 990 / 1000)|SPP1;|SP;
02|RECALL MEMORY (CH = 1 à 20h : mémoires 1 à 30, P1, P2)|X 000000 P1P1 02;|
03|VFO > M (P2 = 0 copie, 1 masque, 2 démasque) : écrit une mémoire, NON ENVOYÉ||
04|LOCK (P = 1 verrouillé, 0 libre)|LKP1;|LK;
05|A/B (V = 0 VFO A, 1 VFO B)|VFP1;|VF;
06|M > VFO (CH = 1 à 20h)|X 000000 P1P1 06;|
07|UP (S = 0 : 100 kHz, 1 : 1 MHz)|X 0000 P1P1 0007;|
08|DOWN (S = 0 : 100 kHz, 1 : 1 MHz)|X 0000 P1P1 0008;|
09|CLAR (C1 = 1 marche, 0 arrêt, FFh efface le décalage ; C2 = 0 haut / 1 bas, C3 kHz, C4 Hz)|CRP1;|CR;
0A|SET OP FREQ (F1 à F4 en BCD ; envoyé dans l'ordre inverse)|FAP1P1P1P1P1P1P1P1P1;|FA;
0C|MODE (0 LSB, 1 USB, 2 CW large, 3 CW étroit, 4 AM large, 5 AM étroit, 6 ou 7 FM)|MDP1P1;|MD;
0D|HAM/GEN (H/G = 0 / 1)|X 000000 P1P1 0D;|
0E|PACING (N ms entre octets) : NON ENVOYÉ||
0F|PTT (T = 1 émission, 0 réception)|TXP1;|TX;
10|STATUS UPDATE (U = 1 : 1 octet, 2 : 18 / 19 octets, 3 : VFO A et B, 4 : mémoire CH ; sans paramètre 649 octets)||FA;
81|TUNER (T = 1 / 0)|TUP1;|TU;
82|START (accord du tuner)|TG;|
84|RPT/T (R = 0 simplex, 1 -, 2 +)|RPP1;|
85|A=B|X0000000085;|
8D|MEMORY SCAN SKIP (CH, T) : écrit un drapeau de mémoire, NON ENVOYÉ||
8E|STEP OP FREQ (D = 0 haut, 1 bas)|X 000000 P1P1 8E;|
90|CTCSS FREQ (CC = 00 à 20h, table p.35 : 00 = 67,0 Hz)|X 000000 P1P1 90;|
F7|READ METER (4 octets répétés puis F7h)||SM;
F8|DISPLAY BRIGHTNESS (L = 0 à 7)|X 000000 P1P1 F8;|
F9|RPTR OFFSET (S2 S3 S4 en BCD, 0 à 200 000 Hz ; P1 = 0)|X 00 P1P1P1P1P1P1 F9;|
FA|READ FLAGS (5 octets : 3 octets de drapeaux puis 08h 41h) : octet 1 bit 0 LOCK, 1 GEN, 2 SPLIT, 5 MEM, 6 VFO B ; octet 3 bit 5 TUNER, bit 7 émission||
";
            D["leg-ft900"] = @"
01|SPLIT (T = 1 marche, 0 arrêt)|SPP1;|SP;
02|RECALL MEMORY (CH = 1 à 64h : mémoires 1 à 99, P0)|X 000000 P1P1 02;|
03|V > M (P2 = 0 affiche, 1 masque, 2 démasque) : écrit une mémoire, NON ENVOYÉ||
04|LOCK (P = 1 / 0)|LKP1;|LK;
05|A/B (V = 0 VFO A, 1 VFO B)|VFP1;|VF;
06|M > V (CH = 1 à 64h)|X 000000 P1P1 06;|
07|UP (S = 0 : 100 kHz, 1 : 1 MHz)|X 0000 P1P1 0007;|
08|DOWN (S = 0 : 100 kHz, 1 : 1 MHz)|X 0000 P1P1 0008;|
09|CLAR (C = 1 / 0 / FFh ; C1 à C3 = décalage en BCD)|CRP1;|CR;
0A|SET OP FREQ (F1 à F4 en BCD ; envoyé dans l'ordre inverse)|FAP1P1P1P1P1P1P1P1P1;|FA;
0C|MODE (0 LSB, 1 USB, 2 CW large, 3 CW étroit, 4 AM large, 5 AM étroit, 6 ou 7 FM)|MDP1P1;|MD;
0D|HAM/GEN (H/G = 0 / 1)|X 000000 P1P1 0D;|
0E|PACING (N ms entre octets) : NON ENVOYÉ||
0F|PTT (T = 1 / 0)|TXP1;|TX;
10|STATUS UPDATE (U = 1, 2, 3, 4 ; sans paramètre 1941 octets)||FA;
81|TUNER (T = 1 / 0)|TUP1;|TU;
82|TUNER START|TG;|
84|REPEATER OFFSET (R = 0 simplex, 1 -, 2 +)|RPP1;|
85|VFO-A = VFO-B|X0000000085;|
8D|MEMORY SCAN SKIP : écrit un drapeau de mémoire, NON ENVOYÉ||
8E|STEP OP FREQ (D = 0 haut, 1 bas)|X 000000 P1P1 8E;|
90|ENCODER FREQUENCY SELECT (S = 00 à 20h)|X 000000 P1P1 90;|
F7|READ S/PO METER (4 octets répétés puis F7h)||SM;
F9|REPEATER OFFSET (S2 S3 S4 en BCD, 0 à 500 000 Hz ; P1 = 0)|X 00 P1P1P1P1P1P1 F9;|
FA|READ FLAGS (5 octets, même disposition que le FT-890)||
";
            D["leg-ft1000"] = @"
01|SPLIT (T = 1 marche, 0 arrêt)|SPP1;|SP;
02|RECALL MEMORY (CH = 0 à 63h : mémoires 1 à 99)|X 000000 P1P1 02;|
03|VFO A > M (P2 = 0 copie, 1 efface, 2 restaure) : écrit une mémoire, NON ENVOYÉ||
04|LOCK (P = 1 / 0 cadran principal, 81h / 80h sous-cadran)|LKP1;|LK;
05|SELECT VFO A/B (V = 0 principal, 1 sous-VFO)|VFP1;|VF;
06|M > VFO A (CH = 0 à 63h)|X 000000 P1P1 06;|
07|UP (V = 0 principal / 1 sous-VFO, S = 0 : 100 kHz, 1 : 1 MHz)|X 0000 P1P1P1P1 07;|
08|DOWN (V, S comme UP)|X 0000 P1P1P1P1 08;|
09|CLARIFIER (C1 = 1 / 0 RX, 81h / 80h TX, FFh efface le décalage)|CRP1;|CR;
09|CLARIFIER CLEAR|X000000FF09;|
0A|SET MAIN VFO FREQ (F1 à F4 en BCD ; envoyé dans l'ordre inverse)|FAP1P1P1P1P1P1P1P1P1;|FA;
0C|SELECT MODE (0 LSB, 1 USB, 2 CW 2,4k, 3 CW 500, 4 AM 6k, 5 AM 2,4k, 6 ou 7 FM, 8 RTTY-LSB, 9 RTTY-USB, 0Ah PKT-LSB, 0Bh PKT-FM ; sous-VFO : OU 80h)|MDP1P1;|MD;
0E|PACING (N ms entre octets) : NON ENVOYÉ||
0F|PTT (T = 1 / 0)|TXP1;|TX;
10|UPDATE (rév. 6.0+ : P1 = 0 : 1636 octets, 1 : numéro de mémoire, 2 : 16 octets en cours, 3 : 2 x 16 octets VFO principal et sous-VFO, 4 : mémoire P4)||FA;
81|TUNER (T = 1 / 0)|TUP1;|TU;
82|START (accord du tuner)|TG;|
83|DUAL (T = 1 / 0)|X 000000 P1P1 83;|
84|RPT (R = 0 simplex, 1 -, 2 +)|RPP1;|
85|A > B (principal vers sous-VFO)|X0000000085;|
8A|SET SUB VFO FREQ (F1 à F4 en BCD)|FBP1P1P1P1P1P1P1P1P1;|FB;
8C|BANDWIDTH (B = 0 : 2,4 kHz, 1 : 2,0 kHz, 2 : 500 Hz, 3 : 250 Hz ; sous-VFO : OU 80h)|X 000000 P1P1 8C;|
8D|MEMORY SCAN SKIP (CH, T) : écrit un drapeau de mémoire, NON ENVOYÉ||
8E|STEP MAIN VFO (A) (D = 0 haut, 1 bas)|X 000000 P1P1 8E;|
F7|READ METER (4 octets répétés puis F7h)||SM;
F8|DIM LEVEL (L = 1 à 13h)|X 000000 P1P1 F8;|
F9|RPTR OFFSET (S2 S3 S4 en BCD, 0 à 19 999 Hz ; P1 = 0)|X 00 P1P1P1P1P1P1 F9;|
FA|READ FLAGS (5 octets : octet 1 bit 0 split, 1 dual, 4 VFO B, 7 émission ; octet 2 bit 3 cadran principal verrouillé ; octet 3 bit 6 tuner ; octets 4-5 = 10h 00h)||
";
            D["y5-ft650"] = @"
00|CAT ON (opération ramenée sur le VFO si une mémoire est affichée) : fait par la liaison||
80|CAT OFF||
01|SET OP. FREQ (F1 à F4 en BCD ; 8 chiffres, pas de 10 Hz)|FAP1P1P1P1P1P1P1P1P1;|FL;
81|RECALL MEMORY (C = 01 à 63h : mémoires 1 à 99 ; 64h L1, 65h L2, 66h U1, 67h U2, 68h P1, 69h P2)|X P1P1 00000081;|
C1|VFO > M (C = canal) : écrit une mémoire, NON ENVOYÉ||
07|SET BANDWIDTH AND MODE (octet WM : W = 0 large, 4 = 2,2 kHz SSB / 1,2 kHz CW, 8 = étroit, C = 1,8 kHz SSB / 300 Hz CW ; M = 0 LSB, 1 USB, 2 CW, 4 AM, 8 FM ; table p.30)|MDP1P1;|ML;
08|TRANSMIT (ferme le PTT)|TX1;|TL;
88|RETURN TO RECEIVE (ouvre le PTT)|TX0;|TL;
0A|CTCSS SQUELCH ON (émission + réception ; option FTS-8)|X 00000000 0A;|
4A|CTCSS TX ONLY (option FTS-8)|X 00000000 4A;|
8A|CTCSS OFF|X 00000000 8A;|
FA|SET CTCSS FREQ (T = code de la table p.30 : 3Eh = 67,0 Hz à 1Eh = 250,3 Hz ; 1Dh à 15h = décodeur Q faible)|X P1P1 000000 FA;|
";
        }
    }
}
