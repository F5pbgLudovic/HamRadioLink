using System;
using System.Collections.Generic;
namespace HamRadioLink
{
    // Menus du poste (commande EX) de TS-2000 / TS-B2000, TS-870S et TS-570 pour la fenêtre « Menu du poste » (export / import TXT). Le numéro de la fenêtre est un rang (001...) ; le numéro du menu du poste est entre crochets.
    // TS-2000 : manuel PC Command (Manuels-CAT\ts2000cmd, annexe 21 p. 119-122) : EX P1P1P1 P2P2 P3 P4 P5... ; P1 = numéro du menu (3 chiffres), P2 = lettre du sous-menu (A = 00, B = 01...), P3 / P4 = 0 ; P5 = rang de la valeur (1 chiffre, 2 chiffres pour 29B, 31, 33, 51A-E, 59, 62C, 3 pour 61C, texte pour 62A-B).
    // Le menu 45A (mémoires DTMF, P3 / P4 = canal / type) n'est pas repris. TS-570 : manuel d'utilisation TS-570D/S/G, annexe p. 73-74 (« Menu Selection Table for EX Command ») : EX + numéro de menu (3 chiffres, 000 à 051) + valeur (4 chiffres, 0000 = première colonne du tableau).
    // TS-870S : manuel d'utilisation, annexe p. 84-87 (formats 35 / 36, « Menu selection table for EX command, parameter 36 ») : même forme que le TS-570 (EX + menu 3 chiffres + valeur 4 chiffres). Non essayé sur un vrai poste.
    public static class KwMenu2
    {
        public static bool Has(string key) { return key == "ts2000" || key == "tsb2000" || key == "ts570" || key == "ts870"; }
        public static string Pre(string key, int n)
        {
            if (key == "ts570" || key == "ts870") return "EX" + (n - 1).ToString("000");
            string[] t = Table(key); if (n < 1 || n > t.Length) return "EX99900000";
            string tag = t[n - 1].Split('|')[1]; tag = tag.Substring(1, tag.IndexOf(']') - 1);   // « 19B »
            int num = int.Parse(tag.Substring(0, 2)); int sub = tag.Length > 2 ? tag[2] - 'A' : 0;
            return "EX" + num.ToString("000") + sub.ToString("00") + "00";
        }
        public static string[] Table(string key) { return key == "ts570" ? T570 : (key == "ts870" ? T870 : T2000); }
        static readonly string[] T2000 = {
            "001|[00] Display brightness|0: OFF 1: 1 2: 2 3: 3 4: 4",
            "002|[01] Key illumination|0: OFF 1: ON",
            "003|[02] Tuning control change per revolution|0: 500 1: 1000",
            "004|[03] Tuning with the MULTI/CH control|0: OFF 1: ON",
            "005|[04] Rounds off VFO frequencies changed by using the MULTI/CH control|0: OFF 1: ON",
            "006|[05] 9 kHz frequency step size for the MULTI/CH control in AM mode on the AM broadcast band|0: OFF 1: ON",
            "007|[06A] Memory-VFO split operation|0: OFF 1: ON",
            "008|[06B] Tunable (ON) or fixed (OFF) memory channel frequencies|0: OFF 1: ON",
            "009|[07] Program scan partially slowed|0: OFF 1: ON",
            "010|[08] Slow down frequency range for the Program scan (Hz)|0: 100 1: 200 2: 300 3: 400 4: 500",
            "011|[09] Program scan hold|0: OFF 1: ON",
            "012|[10] Scan resume method|0: TO 1: CO",
            "013|[11] Visual scan range|0: 31 1: 61 2: 91 3: 181",
            "014|[12] Beep output level|0: OFF 1: 1 2: 2 3: 3 4: 4 5: 5 6: 6 7: 7 8: 8 9: 9",
            "015|[13] TX sidetone volume|0: OFF 1: 1 2: 2 3: 3 4: 4 5: 5 6: 6 7: 7 8: 8 9: 9",
            "016|[14] DRU-3A playback volume|0: OFF 1: 1 2: 2 3: 3 4: 4 5: 5 6: 6 7: 7 8: 8",
            "017|[15] VS-3 playback volume|0: OFF 1: 1 2: 2 3: 3 4: 4 5: 5 6: 6 7: 7 8: 8",
            "018|[16] Audio output configuration for EXT.SP2 or headphone|0: 0 1: 1 2: 2",
            "019|[17] Reverses the EXT.SP1 and EXT.SP2 (headphone jack L/R channels) audio outputs|0: OFF 1: ON",
            "020|[18] Enable an input from the HF RX ANT connector|0: OFF 1: ON",
            "021|[19A] S-meter squelch|0: OFF 1: ON",
            "022|[19B] Hang time for S-meter squelch (ms)|0: OFF 1: 125 2: 250 3: 500",
            "023|[20] DSP RX equalizer|0: OFF 1: H BOOST 2: F PASS 3: B BOOST 4: CONVEN 5: USER",
            "024|[21] DSP TX equalizer|0: OFF 1: H BOOST 2: F PASS 3: B BOOST 4: CONVEN 5: USER",
            "025|[22] DSP TX filter bandwidth for SSB or AM (kHz)|0: 2.0 1: 2.2 2: 2.4 3: 2.6 4: 2.8 5: 3.0",
            "026|[23] Fine transmit power tuning|0: OFF 1: ON",
            "027|[24] Time-out Timer (min)|0: OFF 1: 3 2: 5 3: 10 4: 20 5: 30",
            "028|[25] Transverter frequency display|0: OFF 1: ON",
            "029|[26] TX hold when AT completes the tuning|0: OFF 1: ON",
            "030|[27] In-line AT while receiving|0: OFF 1: ON",
            "031|[28A] Linear amplifier control delay for HF band|0: OFF 1: 1 2: 2",
            "032|[28B] Linear amplifier control delay for 50 MHz band|0: OFF 1: 1 2: 2",
            "033|[28C] Linear amplifier control delay for 144 MHz band|0: OFF 1: 1 2: 2",
            "034|[28D] Linear amplifier control delay for 430/440 MHz band|0: OFF 1: 1 2: 2",
            "035|[28E] Linear amplifier control delay for 1.2 GHz band|0: OFF 1: 1 2: 2",
            "036|[29A] Repeat the playback|0: OFF 1: ON",
            "037|[29B] Interval time for repeating the playback (s) (2 chiffres)|00 ~ 60 (pas de 1)",
            "038|[30] Keying priority over playback|0: OFF 1: ON",
            "039|[31] CW RX pitch / TX sidetone frequency (Hz) (2 chiffres)|0: 400 1: 450 2: 500 3: 550 4: 600 5: 650 6: 700 7: 750 8: 800 9: 850 ... 10 = 900 jusqu'a 1000 par pas de 50",
            "040|[32] CW rise time (ms)|0: 1 1: 2 2: 4 3: 6",
            "041|[33] CW keying dot, dash weight ratio (2 chiffres)|0: AUTO 1: 2.5 2: 2.6 3: 2.7 ... jusqu'a 4.0 par pas de 0.1 (voir manuel)",
            "042|[34] Reverse CW keying auto weight ratio|0: OFF 1: ON",
            "043|[35] Bug key mode|0: OFF 1: ON",
            "044|[36] Auto CW TX in SSB mode|0: OFF 1: ON",
            "045|[37] Frequency correction for changing SSB to CW|0: OFF 1: ON",
            "046|[38] FSK shift (Hz)|0: 170 1: 200 2: 425 3: 850",
            "047|[39] FSK keying polarity|0: NORMAL 1: INVERS",
            "048|[40] FSK tone frequency (Hz)|0: 1275 1: 2125",
            "049|[41] Mic gain for FM|0: LOW 1: MID 2: HIGH",
            "050|[42] Sub-tone mode for FM|0: BURST 1: CONT",
            "051|[43] Auto repeater offset|0: OFF 1: ON",
            "052|[44] TX hold: 1750 Hz tone|0: OFF 1: ON",
            "053|[45B] TX speed for stored DTMF number|0: SLOW 1: FAST",
            "054|[45C] Pause duration for stored DTMF number (ms)|0: 100 1: 250",
            "055|[45D] Enable Mic remote control|0: OFF 1: ON",
            "056|[46] MAIN/SUB band: Internal TNC|0: MAIN 1: SUB",
            "057|[47] Data transfer speed: Internal TNC (bps)|0: 1200 1: 9600",
            "058|[48] DCD sensing band|0: TNC BAND 1: MAIN & SUB",
            "059|[49A] Packet Cluster Tune mode|0: AUTO 1: MANUAL",
            "060|[49B] Packet Cluster RX confirmation tone|0: OFF 1: MORSE 2: VOICE",
            "061|[50A] Packet filter bandwidth|0: OFF 1: ON",
            "062|[50B] AF input level for Packet|0: 0 1: 1",
            "063|[50C] MAIN band AF output level for packet operation|0: 0 1: 1",
            "064|[50D] SUB band AF output level for packet operation|0: 0 1: 1",
            "065|[50E] MAIN/SUB band: External TNC|0: MAIN 1: SUB",
            "066|[50F] Data transfer speed: External TNC (bps)|0: 1200 1: 9600",
            "067|[51A] Front panel PF key|00 ~ 99 (2 chiffres) : 0 ~ 62 = numero de menu, 63: VOICE1, 64: VOICE2, 65: RX MONI, 66: DSP MONI, 67: QUICK MEMO MR, 68: QUICK MEMO M.IN, 69: SPLIT, 70: TF-SET, 71: A/B, 72: VFO/M, 73: A=B, 74: SCAN, 75: M>VFO, 76: M.IN, 77: CW TUNE, 78: CH1, 79: CH2, 80: CH3, 81: FINE, 82: CLR, 83: CALL, 84: CTRL, 85: 1MHz, 86: ANT1/2, 87: NB, 88: N.R., 89: B.C., 90: A.N., 99: aucune fonction",
            "068|[51B] Microphone PF1 key|00 ~ 99 (2 chiffres) : 0 ~ 62 = numero de menu, 63: VOICE1, 64: VOICE2, 65: RX MONI, 66: DSP MONI, 67: QUICK MEMO MR, 68: QUICK MEMO M.IN, 69: SPLIT, 70: TF-SET, 71: A/B, 72: VFO/M, 73: A=B, 74: SCAN, 75: M>VFO, 76: M.IN, 77: CW TUNE, 78: CH1, 79: CH2, 80: CH3, 81: FINE, 82: CLR, 83: CALL, 84: CTRL, 85: 1MHz, 86: ANT1/2, 87: NB, 88: N.R., 89: B.C., 90: A.N., 99: aucune fonction",
            "069|[51C] Microphone PF2 key|00 ~ 99 (2 chiffres) : 0 ~ 62 = numero de menu, 63: VOICE1, 64: VOICE2, 65: RX MONI, 66: DSP MONI, 67: QUICK MEMO MR, 68: QUICK MEMO M.IN, 69: SPLIT, 70: TF-SET, 71: A/B, 72: VFO/M, 73: A=B, 74: SCAN, 75: M>VFO, 76: M.IN, 77: CW TUNE, 78: CH1, 79: CH2, 80: CH3, 81: FINE, 82: CLR, 83: CALL, 84: CTRL, 85: 1MHz, 86: ANT1/2, 87: NB, 88: N.R., 89: B.C., 90: A.N., 99: aucune fonction",
            "070|[51D] Microphone PF3 key|00 ~ 99 (2 chiffres) : 0 ~ 62 = numero de menu, 63: VOICE1, 64: VOICE2, 65: RX MONI, 66: DSP MONI, 67: QUICK MEMO MR, 68: QUICK MEMO M.IN, 69: SPLIT, 70: TF-SET, 71: A/B, 72: VFO/M, 73: A=B, 74: SCAN, 75: M>VFO, 76: M.IN, 77: CW TUNE, 78: CH1, 79: CH2, 80: CH3, 81: FINE, 82: CLR, 83: CALL, 84: CTRL, 85: 1MHz, 86: ANT1/2, 87: NB, 88: N.R., 89: B.C., 90: A.N., 99: aucune fonction",
            "071|[51E] Microphone PF4 key|00 ~ 99 (2 chiffres) : 0 ~ 62 = numero de menu, 63: VOICE1, 64: VOICE2, 65: RX MONI, 66: DSP MONI, 67: QUICK MEMO MR, 68: QUICK MEMO M.IN, 69: SPLIT, 70: TF-SET, 71: A/B, 72: VFO/M, 73: A=B, 74: SCAN, 75: M>VFO, 76: M.IN, 77: CW TUNE, 78: CH1, 79: CH2, 80: CH3, 81: FINE, 82: CLR, 83: CALL, 84: CTRL, 85: 1MHz, 86: ANT1/2, 87: NB, 88: N.R., 89: B.C., 90: A.N., 99: aucune fonction",
            "072|[52] Split frequency transfer in master/slave operation|0: OFF 1: ON",
            "073|[53] Permit to write the transferred Split frequencies to the target VFOs|0: OFF 1: ON",
            "074|[54] TX inhibit|0: OFF 1: ON",
            "075|[55] Packet communication mode (ON possible par EX, OFF seulement par TC 1;)|0: OFF 1: ON",
            "076|[56] COM port communication speed (bps)|0: 4800 1: 9600",
            "077|[57] APO (Auto Power Off) function (min)|0: OFF 1: 60",
            "078|[58] RC-2000 font in easy operation mode|0: FONT-1 1: FONT-2",
            "079|[59] RC-2000 panel / TS-2000(X) dot-matrix display contrast (2 chiffres)|0: 1 1: 2 ... (voir manuel)",
            "080|[60] Display mode for RC-2000|0: NEGATIVE 1: POSITIVE",
            "081|[61A] Repeater mode select|0: OFF 1: LOCKED 2: CROSS",
            "082|[61B] Repeater TX hold|0: OFF 1: ON",
            "083|[61C] Remote control ID code (3 chiffres)|000 ~ 999",
            "084|[61D] Acknowledgement signal in external remote control mode|0: OFF 1: ON",
            "085|[61E] External remote control|0: OFF 1: ON",
            "086|[62A] Commander callsign for Sky Command II+|Texte de 8 caracteres au plus",
            "087|[62B] Transporter callsign for Sky Command II+|Texte de 8 caracteres au plus",
            "088|[62C] Sky Command II+ tone frequency (2 chiffres, numero de tonalite)|01 ~ 39 (voir manuel p. 35)",
            "089|[62D] Sky Command II+ communication speed (bps)|0: 1200 1: 9600",
            "090|[62E] Sky Command II+ mode|0: OFF 1: CLIENT 2: COMMAND 3: TRANSPORTER",
        };
        static readonly string[] T870 = {
            "001|[00] MENU.A/B|0: A 1: B",
            "002|[01] AUT/MAN|0: OFF 1: ON",
            "003|[02] AGC SSB|0: OFF 1: 1 2: 2 3: 3 4: 4 5: 5 6: 6 7: 7 8: 8 9: 9 10: 10 11: 11 12: 12 13: 13 14: 14 15: 15 16: 16 17: 17 18: 18 19: 19 20: 20",
            "004|[03] AGC CW|0: OFF 1: 1 2: 2 3: 3 4: 4 5: 5 6: 6 7: 7 8: 8 9: 9 10: 10 11: 11 12: 12 13: 13 14: 14 15: 15 16: 16 17: 17 18: 18 19: 19 20: 20",
            "005|[04] AGC FSK|0: OFF 1: 1 2: 2 3: 3 4: 4 5: 5 6: 6 7: 7 8: 8 9: 9 10: 10 11: 11 12: 12 13: 13 14: 14 15: 15 16: 16 17: 17 18: 18 19: 19 20: 20",
            "006|[05] AGC AM|0: OFF 1: 1 2: 2 3: 3 4: 4 5: 5 6: 6 7: 7 8: 8 9: 9 10: 10 11: 11 12: 12 13: 13 14: 14 15: 15 16: 16 17: 17 18: 18 19: 19 20: 20",
            "007|[06] AF.AGC|0: Slow 1: Med 2: Fast",
            "008|[07] AF.AGC.LV|0: OFF 1: Min 2: Med 3: High 4: Max",
            "009|[08] RX AT|0: OFF 1: ON",
            "010|[09] P HOLD|0: OFF 1: ON",
            "011|[10] Delta FREQ|0: OFF 1: ON",
            "012|[11] AIP.GAIN|0: OFF 1: ON",
            "013|[12] FM.S-MET|0: OFF 1: ON",
            "014|[13] LINE.ENH|0: OFF 1: ON",
            "015|[14] LINE.ENH (vitesse)|0: 0 (Fast) 1: 1 2: 2 3: 3 4: 4 (Slow)",
            "016|[15] SPAC (ms)|0: 2 1: 5 2: 10 3: 17",
            "017|[16] SP.BEAT|0: 0 (Fast) 1: 1 2: 2 3: 3 4: 4 (Slow)",
            "018|[17] SP.NOTCH|0: 0 (Fast) 1: 1 2: 2 3: 3 4: 4 (Slow)",
            "019|[18] TRACK|0: OFF 1: ON",
            "020|[19] PKT.FIL|0: OFF 1: 1200 2: 300 3: P",
            "021|[20] PKT.IN (mV)|0: 100 1: 30 2: 10",
            "022|[21] PKT.OUT|0: 0 1: 1 2: 2 3: 3 4: 4 5: 5 6: 6 7: 7 8: 8 9: 9",
            "023|[22] MIC AGC|0: Slow 1: Med 2: Fast",
            "024|[23] CW RISE (ms)|0: 2 1: 4 2: 6 3: 8",
            "025|[24] PITCH (Hz)|0: 400 1: 450 2: 500 3: 550 4: 600 5: 650 6: 700 7: 750 8: 800 9: 850 10: 900 11: 950 12: 1000",
            "026|[25] PROC.LOW|0: -6 1: -3 2: 0 3: +3 4: +6",
            "027|[26] PROC.HI|0: -6 1: -3 2: 0 3: +3 4: +6",
            "028|[27] TX INH|0: OFF 1: ON",
            "029|[28] VOX.GAIN|0: 0 (Min) 1: 1 2: 2 3: 3 4: 4 5: 5 6: 6 7: 7 (Max)",
            "030|[29] TX.WIDTH (Hz)|0: 1800 1: 2000 2: 2300 3: 2600 4: 3000",
            "031|[30] TX.SHIFT (Hz)|0: 0 1: 100 2: 200 3: 300 4: 400 5: 500",
            "032|[31] TX EQ.|0: High 1: Comb 2: Bass",
            "033|[32] AUTO.RET|0: OFF 1: ON",
            "034|[33] TUN.WIDE|0: OFF 1: ON",
            "035|[34] AUT.MODE|0: OFF 1: ON",
            "036|[35] BEEP|0: OFF 1: ON",
            "037|[36] BP. MODE|0: OFF 1: ON",
            "038|[37] WARN. BP|0: OFF 1: ON",
            "039|[38] BP LV|0: 0 1: 1 2: 2 3: 3 4: 4 5: 5 6: 6 7: 7 8: 8 9: 9",
            "040|[39] REPEAT|0: OFF 1: ON",
            "041|[40] REP.TIME (sec)|0: 1 1: 2 2: 3 3: 4 4: 5 5: 10 6: 15 7: 20 8: 25 9: 30 10: 35 11: 40 12: 45 13: 50 14: 55 15: 60",
            "042|[41] F.STEP (kHz)|0: 5 1: 10",
            "043|[42] BC. STEP|0: OFF 1: ON",
            "044|[43] CH. STEP (kHz)|0: 1 1: 5 2: 10",
            "045|[44] STEP.ADJ|0: OFF 1: ON",
            "046|[45] PF.KEY.UL|0000: OFF ; 0001 ~ 0069 : numéros de menu 00 a 68 ; 0070 ~ 0074 : fonctions 69 a 73 (voir manuel TS-870S p. 87)",
            "047|[46] PF.KEY.UR|0000: OFF ; 0001 ~ 0069 : numéros de menu 00 a 68 ; 0070 ~ 0074 : fonctions 69 a 73 (voir manuel TS-870S p. 87)",
            "048|[47] PF.KEY.LR|0000: OFF ; 0001 ~ 0069 : numéros de menu 00 a 68 ; 0070 ~ 0074 : fonctions 69 a 73 (voir manuel TS-870S p. 87)",
            "049|[48] PF.KEY.LL|0000: OFF ; 0001 ~ 0069 : numéros de menu 00 a 68 ; 0070 ~ 0074 : fonctions 69 a 73 (voir manuel TS-870S p. 87)",
            "050|[49] CH.SHIFT|0: OFF 1: ON",
            "051|[50] DIMMER|0: Low 1: High",
        };
        static readonly string[] T570 = {
            "001|[00] Display brightness|0: OFF 1: d4 2: d3 3: d2 4: d1",
            "002|[01] Beep output level|0: OFF 1: 1 2: 2 3: 3 4: 4 5: 5 6: 6 7: 7 8: 8 9: 9",
            "003|[02] [UP]/[DOWN] step (Hz)|0: 100 1: 500 2: 1000",
            "004|[03] MULTI/CH control (SSB/CW/FSK/AM) (kHz)|0: 1 1: 5 2: 10",
            "005|[04] MULTI/CH control (FM) (kHz)|0: 1 1: 5 2: 10 3: 12.5 4: 20 5: 25",
            "006|[05] MULTI/CH control (rounds off freq.)|0: OFF 1: ON",
            "007|[06] MULTI/CH control (AM broadcast band) (kHz)|0: 10 1: 9",
            "008|[07] Memory-VFO split|0: OFF 1: ON",
            "009|[08] Tunable/fixed freq.|0: OFF 1: ON",
            "010|[09] Program Scan Hold|0: OFF 1: ON",
            "011|[10] Scan resume|0: TO 1: CO",
            "012|[11] Antenna tuner in RX mode|0: OFF 1: ON",
            "013|[12] NR2 Time constant (ms)|0: 7.5 1: 20",
            "014|[13] TX filter (SSB/AM) (kHz)|0: 2.4 1: 2.0",
            "015|[14] TX equalizer|0: OFF 1: HB 2: FP 3: BB 4: C",
            "016|[15] Speech processor|0: 0 1: 5 2: 10 3: 15 4: 20 5: 25",
            "017|[16] VOX gain|0: 0 1: 1 2: 2 3: 3 4: 4 5: 5 6: 6 7: 7 8: 8 9: 9",
            "018|[17] MIC gain (FM)|0: Low 1: High",
            "019|[18] Subtone freq. (numero de tonalite)|0001 ~ 0039 (numero 01 a 39 du tableau des tonalites)",
            "020|[19] Subtone type|0: B 1: C",
            "021|[20] CW RX pitch / TX sidetone (Hz)|0: 400 1: 450 2: 500 3: 550 4: 600 5: 650 6: 700 7: 750 8: 800 9: 850 10: 900 11: 950 12: 1000",
            "022|[21] TX sidetone volume|0: OFF 1: 1 2: 2 3: 3 4: 4 5: 5 6: 6 7: 7 8: 8 9: 9",
            "023|[22] Semi-automatic key|0: OFF 1: ON",
            "024|[23] Playback repeat|0: OFF 1: ON",
            "025|[24] Playback repeat interval (s)|0000 ~ 0060",
            "026|[25] Playback volume|0: OFF 1: 1 2: 2 3: 3 4: 4 5: 5 6: 6 7: 7 8: 8 9: 9",
            "027|[26] Auto weighting|0: OFF 1: ON",
            "028|[27] Auto weighting reversed|0: OFF 1: ON",
            "029|[28] Keying priority over playback|0: OFF 1: ON",
            "030|[29] FSK shift (Hz)|0: 170 1: 200 2: 425 3: 850",
            "031|[30] FSK polarity|0: OFF 1: ON",
            "032|[31] FSK tone freq. (Hz)|0: 1275 1: 2125",
            "033|[32] Digital operation filter|0: OFF 1: 1200 2: 300 3: PSK",
            "034|[33] AF input level (MCP/TNC TX)|0: 0 1: 1 2: 2 3: 3 4: 4 5: 5 6: 6 7: 7 8: 8 9: 9",
            "035|[34] AF output level (MCP/TNC RX)|0: 0 1: 1 2: 2 3: 3 4: 4 5: 5 6: 6 7: 7 8: 8 9: 9",
            "036|[35] COM communication parameters|0: 12-1 1: 24-1 2: 48-1 3: 48-2 4: 96-1 5: 192-1 6: 384-1 7: 576-1",
            "037|[36] Data transfer enable|0: OFF 1: ON",
            "038|[37] Data transfer method|0: OFF 1: ON",
            "039|[38] TX inhibit|0: OFF 1: ON",
            "040|[39] Linear amplifier relay|0: OFF 1: ON",
            "041|[40] Transverter|0: OFF 1: 50 2: 144 3: 430",
            "042|[41] [PF] panel key|0000 ~ 0040 : numeros de menu 00 a 40 ; 0080 ~ 0083 : menus 48 a 51 ; 0050 ~ 0053 et 0060 ~ 0076 : fonctions ; 0099 : OFF",
            "043|[42] Mic [PF1]|(comme [PF] : 0000 ~ 0040, 0050 ~ 0053, 0060 ~ 0076, 0080 ~ 0083, 0099 = OFF)",
            "044|[43] Mic [PF2]|(comme [PF])",
            "045|[44] Mic [PF3]|(comme [PF])",
            "046|[45] Mic [PF4]|(comme [PF])",
            "047|[46] IF filter (Hz)|0: OFF 1: 1800 2: 500 3: 270",
            "048|[47] Transmitted-signal monitor volume|0: OFF 1: 1 2: 2 3: 3 4: 4 5: 5 6: 6 7: 7 8: 8 9: 9",
            "049|[48] Auto zero-beat with RIT|0: OFF 1: ON",
            "050|[49] Keyer locked-weight change (2.5:1 ~ 4.0:1)|0000 ~ 0015",
            "051|[50] RX equalizer|0: OFF 1: HB 2: FP 3: BB 4: C",
            "052|[51] Noise reduction 1 level change|0: Auto 1: 1 2: 2 3: 3 4: 4 5: 5 6: 6 7: 7 8: 8 9: 9",
        };
    }

    // Poste simulé (CatSim) : lecture / écriture EX des menus TS-990 / TS-2000 / TS-B2000 / TS-570 ; null = commande non concernée
    public static class KwMenu2Sim
    {
        public static string Handle(string key, string cmd, Dictionary<string, string> st)
        {
            if (key == "k3" || key == "kx3" || key == "kx2")
            {
                if (cmd.StartsWith("MN") && cmd.Length == 5) { st["KMN"] = cmd.Substring(2); return ""; }
                if (cmd == "MP") { string sel, v; if (!st.TryGetValue("KMN", out sel)) sel = "255"; return sel == "255" ? "?;" : "MP" + (st.TryGetValue("KMP" + sel, out v) ? v : "000") + ";"; }
                if (cmd.StartsWith("MP") && cmd.Length == 5) { string sel; if (st.TryGetValue("KMN", out sel) && sel != "255") st["KMP" + sel] = cmd.Substring(2); return ""; }
                return null;
            }
            if (key == "k4")
            {
                if (cmd.StartsWith("MEDF") && cmd.Length == 8) return "MEDF" + cmd.Substring(4) + "Essai " + cmd.Substring(4) + ",DEC,0,9,0;";   // forme simulée : nom + format
                if (cmd.StartsWith("ME") && cmd.Length >= 7 && cmd[6] == '.') { string id = cmd.Substring(2, 4), v; if (cmd.Length == 7) return "ME" + id + "." + (st.TryGetValue("KME" + id, out v) ? v : "0") + ";"; st["KME" + id] = cmd.Substring(7); return ""; }
                if (cmd.StartsWith("ME") && cmd.Length == 6) { string id = cmd.Substring(2, 4), v; return "ME" + id + "." + (st.TryGetValue("KME" + id, out v) ? v : "0") + ";"; }
                return null;
            }
            if (!cmd.StartsWith("EX")) return null;
            if (key == "ts990")
            {
                if (cmd.Length < 7) return null; string id = cmd.Substring(2, 5);
                if (cmd.Length == 7) { string v; return "EX" + id + " " + (st.TryGetValue("KX" + id, out v) ? v : "000") + ";"; }
                st["KX" + id] = cmd.Substring(8); return "";
            }
            if (key == "ts2000" || key == "tsb2000")
            {
                if (cmd.Length < 9) return null; string id = cmd.Substring(2, 7);
                if (cmd.Length == 9) { string v; return "EX" + id + (st.TryGetValue("KX" + id, out v) ? v : "0") + ";"; }
                st["KX" + id] = cmd.Substring(9); return "";
            }
            if (key == "ts570" || key == "ts870")
            {
                if (cmd.Length < 5) return null; string id = cmd.Substring(2, 3);
                if (cmd.Length == 5) { string v; return "EX" + id + (st.TryGetValue("KX" + id, out v) ? v : "0000") + ";"; }
                st["KX" + id] = cmd.Substring(5); return "";
            }
            return null;
        }
    }
    // Essais des menus (appelés par l'autotest Kenwood)
    public static class KwMenu2Test
    {
        public static void Run(System.Action<bool, string> Check)
        {
            string[] keys = { "ts990", "ts2000", "tsb2000", "ts570", "ts870" }; int[] counts = { 183, 0, 0, 52, 51 };
            for (int i = 0; i < keys.Length; i++)
            {
                string k = keys[i]; RigMenu.Key = k; int cnt = RigMenu.Count; int named = 0, withVals = 0; for (int n = 1; n <= cnt; n++) { if (RigMenu.ManualName(n).Length > 0) named++; if (RigMenu.ManualChoices(n, false).Count > 0) withVals++; }
                Check(cnt > 50 && named == cnt && withVals >= cnt / 2 && (counts[i] == 0 || cnt == counts[i]), "Menu " + k + " : table (" + cnt + " menus, " + withVals + " listes de valeurs)");
                Check(KwMenu.Has(k) && RigMenu.Applies(Radios.ByKey(k)), "Menu " + k + " : fenêtre disponible");
                RadioDef t = Radios.ByKey(k); Rig rig = new Rig(); VirtualLink vl = new VirtualLink(t); string err; Check(rig.Connect(t, vl, out err), "Menu " + k + " : connexion virtuelle");
                RigMenu.Key = k; string v0 = RigMenu.Read(rig, 4); Check(v0 != null, "Menu " + k + " : lecture du menu 004 (" + v0 + ")");
                string cur = v0 ?? "0"; string nv = RigMenu.Format(cur, "1"); string v1 = RigMenu.Write(rig, 4, nv ?? "1"); Check(v1 == (nv ?? "1"), "Menu " + k + " : écriture / relecture du menu 004 (" + nv + " -> " + v1 + ")"); rig.Disconnect();
            }
            // menus Elecraft : K3 / KX3 / KX2 (MN / MP) et K4 (MEDF / ME) par le poste simulé
            foreach (string k in new[] { "k3", "kx3", "kx2", "k4" })
            {
                RadioDef t = Radios.ByKey(k); Check(KwElMenu.Has(k) && RigMenu.Applies(t), "Menu " + k + " : fenêtre disponible"); Rig rig = new Rig(); VirtualLink vl = new VirtualLink(t); string err; Check(rig.Connect(t, vl, out err), "Menu " + k + " : connexion virtuelle");
                if (k == "k4")
                {
                    string d1 = KwElMenu.DefK4(rig, 7); Check(d1 != null && d1.StartsWith("Essai"), "Menu k4 : définition MEDF0007 (" + d1 + ")");
                    string w = KwElMenu.WriteK4(rig, 7, "5"); Check(w == "5", "Menu k4 : écriture / relecture ME0007 (" + w + ")");
                }
                else
                {
                    string[] tb = KwElMenuData.For(k); string mp = null; foreach (string e in tb) if (e.EndsWith("|1")) { mp = e.Split('|')[0]; break; }
                    Check(tb.Length > 50 && mp != null, "Menu " + k + " : table MN (" + tb.Length + " entrées, première lisible " + mp + ")");
                    int n = int.Parse(mp); string w = KwElMenu.WriteK3(rig, n, "7"); Check(w == "007", "Menu " + k + " : écriture / relecture MP de l'entrée " + mp + " (" + w + ")"); KwElMenu.CloseK3(rig);
                    string v2 = KwElMenu.ReadK3(rig, n); Check(v2 == "007", "Menu " + k + " : relecture après MN255 (" + v2 + ")");
                }
                rig.Disconnect();
            }
            RigMenu.Key = "ts990"; Check(KwMenu.Pre(1) == "EX00000 " && KwMenu.Pre(2) == "EX00001 ", "Menu ts990 : préfixe EX avec espace P4 (" + KwMenu.Pre(1) + ")");
            RigMenu.Key = "ts2000"; Check(KwMenu.Pre(1) == "EX0000000" && RigMenu.ManualName(22).StartsWith("[19B]") && KwMenu.Pre(22) == "EX0190100", "Menu ts2000 : préfixe EX (" + KwMenu.Pre(1) + " / " + KwMenu.Pre(22) + ")");
            RigMenu.Key = "ts570"; Check(KwMenu.Pre(1) == "EX000" && KwMenu.Pre(52) == "EX051", "Menu ts570 : préfixe EX (" + KwMenu.Pre(52) + ")");
        }
    }
}
