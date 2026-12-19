using System;
using System.Collections.Generic;
using System.Text;

namespace HamRadioLink
{
    // Compléments aux catalogues CI-V (fenêtre « Ajouter » de la vue config, poste simulé, fenêtre MENU des postes Icom). Appelé en fin de CivCatalogs (après CivMini).
    //  1. IC-705 et IC-905 : catalogue = commandes du IC-9700 (même famille, mêmes numéros 14 / 15 / 16 / 27...) SANS ses réglages 1A 05, remplacés par ceux du manuel CI-V propre
    //     (IC-705_ENG_CI-V_6.pdf, IC-905_ENG_CI-V_2.pdf) extraits du texte du PDF par un script ; quelques numéros manquent (voir le rapport report-icom-a.md).
    //  2. Les commandes de scope 27 14 / 16 / 17 / 1A / 1D / 1F de tous les catalogues portent l'octet « 00 = MAIN » en tête (manuel IC-7610 p. 13-14) : leur donnée est de 2 octets.
    //  3. IC-7200 / 7600 / 7700 / 7800 / 746PRO / 718 : les lignes « command of the manual table » (CivMini) reçoivent le nom de la même commande d'un catalogue voisin.
    public static class CivCatalogs2
    {
        static readonly string[] ScopeSel = { "14", "16", "17", "1A", "1D", "1F" };
        const string Span = "6 bytes: 00 (MAIN) + span 5 bytes (BCD)", One = "2 bytes: 00 (MAIN) + value";
        public static void Add(Dictionary<string, string> d)
        {
            if (d.ContainsKey("ic9700")) { d["ic705"] = Without05(d["ic9700"]) + Ex705 + Ic705; d["ic905"] = Without05(d["ic9700"]) + Ex905 + Ic905; }
            // IC-7000 / 7100 / 7410 : le catalogue extrait n'a pas la commande 21 (RIT / delta TX), pourtant présente sur ces postes et dans les catalogues IC-7300 / 7610 / 7760 (mêmes octets 21 00 / 21 01 / 21 02)
            foreach (string kk in new string[0])   /* RIT / XIT 21 : absent des manuels IC-7000 / 7100 / 7410 (audit du 2026-12-19), plus ajouté */
                if (d.ContainsKey(kk) && d[kk].IndexOf("\n21|00|", StringComparison.Ordinal) < 0)
                    d[kk] += "21|00|BCD RIT frequency (3 bytes: 10 Hz/1 Hz, 1 kHz/100 Hz, sign 00/01)|Send/read RIT/delta-TX frequency (added: standard Icom command, absent from the extracted table)\n21|01|1 byte 00/01|Send/read RIT setting (added)\n21|02|1 byte 00/01|Send/read TX (delta TX) setting (added)\n";
            foreach (string k in new List<string>(d.Keys)) d[k] = PatchScope(d[k]);
            NameMini(d, new string[] { "ic7700", "ic7800", "ic7600", "ic746pro", "ic7200", "ic718" });
        }
        static string Without05(string t)
        {
            StringBuilder sb = new StringBuilder();
            foreach (string l in t.Split('\n')) { if (l.StartsWith("1A|05")) continue; sb.Append(l.TrimEnd('\r')).Append('\n'); }
            return sb.ToString();
        }
        static string PatchScope(string t)
        {
            StringBuilder sb = new StringBuilder();
            foreach (string l0 in t.Split('\n'))
            {
                string l = l0.TrimEnd('\r'); string[] p = l.Split('|');
                if (p.Length >= 4 && p[0] == "27") { string s = p[1].Replace(" ", ""); if (s == "15") { p[2] = Span; l = string.Join("|", p); } else if (Array.IndexOf(ScopeSel, s) >= 0) { p[2] = One; l = string.Join("|", p); } }
                sb.Append(l).Append('\n');
            }
            return sb.ToString();
        }
        static void NameMini(Dictionary<string, string> d, string[] keys)
        {
            Dictionary<string, string> names = new Dictionary<string, string>();
            foreach (string nk in new string[] { "ic7610", "ic7410", "ic7100", "ic7000", "ic7300" })
            {
                string t; if (!d.TryGetValue(nk, out t)) continue;
                foreach (string l in t.Split('\n')) { string[] p = l.TrimEnd('\r').Split('|'); if (p.Length < 4 || p[0].Length != 2) continue; string k = p[0] + "|" + p[1].Replace(" ", ""); if (!names.ContainsKey(k)) names[k] = p[3]; }
            }
            foreach (string key in keys)
            {
                string t; if (!d.TryGetValue(key, out t)) continue; StringBuilder sb = new StringBuilder();
                foreach (string l0 in t.Split('\n'))
                {
                    string l = l0.TrimEnd('\r'); string[] p = l.Split('|');
                    if (p.Length >= 4 && p[3] == "command of the manual table") { string n; if (names.TryGetValue(p[0] + "|" + p[1].Replace(" ", ""), out n)) { p[3] = n + " (command of the manual table)"; l = string.Join("|", p); } }
                    if (l.Length > 0) sb.Append(l).Append('\n');
                }
                d[key] = "\n" + sb.ToString();
            }
        }

        // commandes des manuels IC-705 / IC-905 absentes du IC-9700 (tuner AH-705, XIT)
        const string Ex705 = "1C|01|00 to 02|Send/read the Antenna tuner's status (00=OFF, 01=ON, 02=Tune) (IC-705 manual)\n21|02|00/01|Send/read the TX (delta TX) setting (IC-705 manual)\n";
        const string Ex905 = "21|02|00/01|Send/read the TX (delta TX) setting (IC-905 manual)\n";
        const string Ic705 = @"
1A|05 00 01|See p. 20.|[SET > Tone Control/TBW] RX > SSB > Send/read RX HPF/LPF settings
1A|05 00 02|00 ~ 10|[SET > Tone Control/TBW] RX > SSB > Send/read RX Tone (Bass) level (00=–5 ~ 10=+5)
1A|05 00 03|00 ~ 10|[SET > Tone Control/TBW] RX > SSB > Send/read RX Tone (Treble) level (00=–5 ~ 10=+5)
1A|05 00 04|See p. 20.|[SET > Tone Control/TBW] RX > AM > Send/read RX HPF/LPF settings
1A|05 00 05|00 ~ 10|[SET > Tone Control/TBW] RX > AM > Send/read RX Tone (Bass) level (00=–5 ~ 10=+5)
1A|05 00 06|00 ~ 10|[SET > Tone Control/TBW] RX > AM > Send/read RX Tone (Treble) level (00=–5 ~ 10=+5)
1A|05 00 07|See p. 20.|[SET > Tone Control/TBW] RX > FM > Send/read RX HPF/LPF settings
1A|05 00 08|00 ~ 10|[SET > Tone Control/TBW] RX > FM > Send/read RX Tone (Bass) level (00=–5 ~ 10=+5)
1A|05 00 09|00 ~ 10|[SET > Tone Control/TBW] RX > FM > Send/read RX Tone (Treble) level (00=–5 ~ 10=+5)
1A|05 00 10|See p. 20.|[SET > Tone Control/TBW] RX > DV > Send/read RX HPF/LPF settings
1A|05 00 11|00 ~ 10|[SET > Tone Control/TBW] RX > DV > Send/read RX Tone (Bass) level (00=–5 ~ 10=+5)
1A|05 00 12|00 ~ 10|[SET > Tone Control/TBW] RX > DV > Send/read RX Tone (Treble) level (00=–5 ~ 10=+5)
1A|05 00 13|00 ~ 10|[SET > Tone Control/TBW] RX > WFM > Send/read RX Tone (Bass) level (00=–5 ~ 10=+5)
1A|05 00 14|00 ~ 10|[SET > Tone Control/TBW] RX > WFM > Send/read RX Tone (Treble) level (00=–5 ~ 10=+5)
1A|05 00 15|See p. 20.|[SET > Tone Control/TBW] RX > CW > Send/read RX HPF/LPF settings
1A|05 00 16|See p. 20.|[SET > Tone Control/TBW] RX > RTTY > Send/read RX HPF/LPF settings
1A|05 00 17|00 ~ 10|[SET > Tone Control/TBW] TX > SSB > Send/read TX Tone (Bass) level (00=–5 ~ 10=+5)
1A|05 00 18|00 ~ 10|[SET > Tone Control/TBW] TX > SSB > Send/read TX Tone (Treble) level (00=–5 ~ 10=+5)
1A|05 00 19|See p. 20.|[SET > Tone Control/TBW] TX > SSB > Send/read TX bandwidth for wide
1A|05 00 20|See p. 20.|[SET > Tone Control/TBW] TX > SSB > Send/read TX bandwidth for mid
1A|05 00 21|See p. 20.|[SET > Tone Control/TBW] TX > SSB > Send/read TX bandwidth for narrow
1A|05 00 22|See p. 20.|[SET > Tone Control/TBW] TX > SSB-D > Send/read TX bandwidth
1A|05 00 23|00 ~ 10|[SET > Tone Control/TBW] TX > AM > Send/read TX Tone (Bass) level (00=–5 ~ 10=+5)
1A|05 00 24|00 ~ 10|[SET > Tone Control/TBW] TX > AM > Send/read TX Tone (Treble) level (00=–5 ~ 10=+5)
1A|05 00 25|00 ~ 10|[SET > Tone Control/TBW] TX > FM > Send/read TX Tone (Bass) level (00=–5 ~ 10=+5)
1A|05 00 26|00 ~ 10|[SET > Tone Control/TBW] TX > FM > Send/read TX Tone (Treble) level (00=–5 ~ 10=+5)
1A|05 00 27|00 ~ 10|[SET > Tone Control/TBW] TX > DV > Send/read TX Tone (Bass) level (00=–5 ~ 10=+5)
1A|05 00 28|00 ~ 10|[SET > Tone Control/TBW] TX > DV > Send/read TX Tone (Treble) level (00=–5 ~ 10=+5)
1A|05 00 29|0000 ~ 0255|[SET > Function] Send/read the Beep Level setting (0000=Minimum ~ 0255=Maximum)
1A|05 00 30|00/01|[SET > Function] Send/read the Beep Level Limit setting (00=OFF, 01=ON)
1A|05 00 31|00/01|[SET > Function] Send/read the Beep (Confirmation) setting (00=OFF, 01=ON)
1A|05 00 32|00/01|[SET > Function] Send/read the Home CH Beep setting (00=OFF, 01=ON)
1A|05 00 33|00 ~ 03|[SET > Function] Send/read the Band Edge Beep setting (00=OFF, 01=ON (Default), 02=ON (User), 03=ON (User) & TX Limit)
1A|05 00 34|00 ~ 04|[SET > Function] Send/read the Auto Power OFF setting (00=OFF, 01=30 min, 02=60 min, 03=90 min, 04=120 min)
1A|05 00 35|00 ~ 03|[SET > Function] Send/read the Power Save setting (00=OFF, 01=Auto (Short), 02=Auto (Middle), 03=Auto (Long))
1A|05 00 36|00 ~ 03|[SET > Function] Send/read the Max TX Power (Battery Pack) setting (00=0.5 W, 01=1 W, 02=2.5 W, 03=5 W)
1A|05 00 37|00 ~ 04|[SET > Function] Send/read the Max TX Power (DC 13.8V) setting (00=0.5 W, 01=1 W, 02=2.5 W, 03=5 W, 04=10 W)
1A|05 00 38|00 ~ 05|[SET > Function] Send/read the TX Delay (HF) setting (00=OFF, 01=10 ms, 02=15 ms, 03=20 ms, 04=25 ms, 05=30 ms)
1A|05 00 39|00 ~ 05|[SET > Function] Send/read the TX Delay (50 MHz) setting (00=OFF, 01=10 ms, 02=15 ms, 03=20 ms, 04=25 ms, 05=30 ms)
1A|05 00 41|00 ~ 05|[SET > Function] Send/read the TX Delay (144 MHz) setting (00=OFF, 01=10 ms, 02=15 ms, 03=20 ms, 04=25 ms, 05=30 ms)
1A|05 00 42|00 ~ 05|[SET > Function] Send/read the TX Delay (430 MHz) setting (00=OFF, 01=10 ms, 02=15 ms, 03=20 ms, 04=25 ms, 05=30 ms)
1A|05 00 43|00 ~ 05|[SET > Function] Send/read the Time-Out Timer setting (00=OFF, 01=3 min, 02=5 min, 03=10 min, 04=20 min, 05=30 min)
1A|05 00 44|00/01|[SET > Function] Send/read the PTT Lock setting (00=OFF, 01=ON)
1A|05 00 45|00/01|[SET > Function] SPLIT > Send/read the Quick SPLIT setting (00=OFF, 01=ON)
1A|05 00 46|See p. 20.|[SET > Function] SPLIT > Send/read the SPLIT Offset setting
1A|05 00 47|00/01|[SET > Function] SPLIT > Send/read the SPLIT LOCK setting (00=OFF, 01=ON)
1A|05 00 48|00/01|[SET > Function] Tuner > Send/read the PTT Start setting (00=OFF, 01=ON)
1A|05 00 49|00 ~ 02|[SET > Function] Send/read the Auto Repeater setting (00=OFF, 01=ON (DUP), 02=ON (DUP,TONE))
1A|05 00 50|00 ~ 02|[SET > Function] Send/read the RTTY Mark Frequency setting (00=1275 Hz, 01=1615 Hz, 02=2125 Hz)
1A|05 00 51|00 ~ 02|[SET > Function] Send/read the RTTY Shift Width setting (00=170 Hz, 01=200 Hz, 02=425 Hz)
1A|05 00 52|00/01|[SET > Function] Send/read the RTTY Keying Polarity setting (00=Normal, 01=Reverse)
1A|05 00 53|00/01|[SET > Function] SPEECH > Send/read the SPEECH Language setting (00=Japanese, 01=English)
1A|05 00 54|00/01|[SET > Function] SPEECH > Send/read the Alphabet setting (00=Normal, 01=Phonetic Code)
1A|05 00 55|00/01|[SET > Function] SPEECH > Send/read the SPEECH Speed setting (00=Slow, 01=Fast)
1A|05 00 56|00 ~ 02|[SET > Function] SPEECH > Send/read the RX Call Sign SPEECH setting (00=OFF, 01=ON (Kerchunk), 02=ON (All))
1A|05 00 57|00/01|[SET > Function] SPEECH > Send/read the RX>CS SPEECH setting (00=OFF, 01=ON)
1A|05 00 58|00/01|[SET > Function] SPEECH > Send/read the MIC Up/Down SPEECH setting (00=OFF, 01=ON)
1A|05 00 59|00/01|[SET > Function] SPEECH > Send/read the S-Level SPEECH setting (00=OFF, 01=ON)
1A|05 00 60|00/01|[SET > Function] SPEECH > Send/read the MODE SPEECH setting (00=OFF, 01=ON)
1A|05 00 61|0000 ~ 0255|[SET > Function] SPEECH > Send/read the SPEECH Level setting (0000=0% ~ 0255=100%)
1A|05 00 62|00/01|[SET > Function] Send/read the [SPEECH/LOCK] Switch setting (00=SPEECH/LOCK, 01=LOCK/SPEECH)
1A|05 00 63|00/01|[SET > Function] Send/read the Lock Function setting (00=MAIN DIAL, 01=PANEL)
1A|05 00 64|00/01|[SET > Function] Send/read the Memo Pad Quantity setting (00=5 ch, 01=10 ch)
1A|05 00 65|00 ~ 02|[SET > Function] Send/read the MAIN DIAL Auto TS setting (00=OFF, 01=Low, 02=High)
1A|05 00 66|00/01|[SET > Function] Send/read the MIC Up/Down Speed setting (00=Slow, 01=Fast)
1A|05 00 67|00 ~ 02|[SET > Function] Send/read the [NOTCH] Switch (SSB) setting (00=Auto, 01=Manual, 02=Auto/Manual)
1A|05 00 68|00 ~ 02|[SET > Function] Send/read the [NOTCH] Switch (AM) setting (00=Auto, 01=Manual, 02=Auto/Manual)
1A|05 00 69|00/01|[SET > Function] Send/read the SSB/CW Synchronous Tuning setting (00=OFF, 01=ON)
1A|05 00 70|00/01|[SET > Function] Send/read the CW Normal Side setting (00=LSB, 01=USB)
1A|05 00 71|00/01|[SET > Function] Send/read the Charging (Power ON) setting (00=OFF, 01=ON)
1A|05 00 72|00/01|[SET > Function] Send/read the USB Power Input (Phone, Tablet, PC) setting (00=OFF, 01=ON)
1A|05 00 73|00/01|[SET > Function] Send/read the Power OFF Setting (for Remote Control) setting (00=Shutdown only, 01=Standby/Shutdown)
1A|05 00 74|See p. 21.|[SET > Function > Remote MIC Key] Send/read the [A] setting
1A|05 00 75|See p. 21.|[SET > Function > Remote MIC Key] Send/read the [B] setting
1A|05 00 76|See p. 21.|[SET > Function > Remote MIC Key] Send/read the [  ] setting
1A|05 00 77|See p. 21.|[SET > Function > Remote MIC Key] Send/read the [  ] setting
1A|05 00 78|00/01|[SET > Function > Remote MIC Key] Send/read the Mode Select (SSB) setting (00=OFF, 01=ON)
1A|05 00 79|00/01|[SET > Function > Remote MIC Key] Send/read the Mode Select (CW) setting (00=OFF, 01=ON)
1A|05 00 80|00/01|[SET > Function > Remote MIC Key] Send/read the Mode Select (RTTY) setting (00=OFF, 01=ON)
1A|05 00 81|00/01|[SET > Function > Remote MIC Key] Send/read the Mode Select (AM) setting (00=OFF, 01=ON)
1A|05 00 82|00/01|[SET > Function > Remote MIC Key] Send/read the Mode Select (FM) setting (00=OFF, 01=ON)
1A|05 00 83|00/01|[SET > Function > Remote MIC Key] Send/read the Mode Select (DV) setting (00=OFF, 01=ON)
1A|05 00 84|00/01 Function|[SET > Function > Remote MIC Key] Send/read the Mode Select (WFM) setting (00=OFF, 01=ON)
1A|05 00 85|00/01|[SET >] Send/read the Keyboard Type setting (00=Ten-key, 01=Full Keyboard)
1A|05 00 86|00 ~ 02|[SET >] Send/read the Full Keyboard Layout setting (00=English, 01=German, 02=French)
1A|05 00 87|00/01|[SET >] Send/read the Screen Capture [POWER] Switch setting (00=OFF, 01=ON)
1A|05 00 88|00/01|[SET >] Send/read the Screen Capture File Type setting (00=PNG, 01=BMP)
1A|05 00 89|0000 ~ 0511|[SET >] Send/read the REF Adjust setting (0000=0% ~ 0511=100%)
1A|05 00 90|00 ~ 03|[SET > DV Set] Send/read the Standby Beep setting (00=OFF, 01=ON, 02=ON (to me:High Tone), 03=ON (to me:Alarm/High Tone))
1A|05 00 91|00 ~ 03|[SET > DV Set] Send/read the Auto Reply setting (00=OFF, 01=ON, 02=Voice, 03=Position)
1A|05 00 92|00/01|[SET > DV Set] Send/read the DV Data TX setting (00=PTT, 01=Auto)
1A|05 00 93|00/01|[SET > DV Set] DV Fast Data > Send/read the Fast Data setting (00=OFF, 01=ON)
1A|05 00 94|00/01|[SET > DV Set] DV Fast Data > Send/read the GPS Data Speed setting (00=Slow, 01=Fast)
1A|05 00 95|00 ~ 10|[SET > DV Set] DV Fast Data > Send/read the TX Delay (PTT) setting (00=OFF, 01=1sec ~ 10=10sec)
1A|05 00 96|00 ~ 02|[SET > DV Set] Send/read the Digital Monitor setting (00=Auto, 01=Digital, 02=Analog)
1A|05 00 97|00/01|[SET > DV Set] Send/read the Digital Repeater Set setting (00=OFF, 01=ON)
1A|05 00 98|00/01|[SET > DV Set] Send/read the DV Auto Detect setting (00=OFF, 01=ON)
1A|05 00 99|00/01|[SET > DV Set] Send/read the RX Record (RPT) setting (00=ALL, 01=Latest Only)
1A|05 01 00|00/01|[SET > DV Set] Send/read the BK setting (00=OFF, 01=ON)
1A|05 01 01|00/01|[SET > DV Set] Send/read the EMR setting (00=OFF, 01=ON)
1A|05 01 02|0000 ~ 0255|[SET > DV Set] Send/read the EMR AF Level setting (0000=0% ~ 0255=100%)
1A|05 01 03|00/01|[SET > QSO/RX Log] Send/read the QSO Log setting (00=OFF, 01=ON)
1A|05 01 04|00/01|[SET > QSO/RX Log] Send/read the RX History Log setting (00=OFF, 01=ON)
1A|05 01 05|00 ~ 02|[SET > QSO/RX Log] CSV Format > Send/read the Separator/Decimal setting (00=Separator is “ , ” and Decimal is “ . ,” 01=Separator is “ ; ” and Decimal is “ . ,” 02=Separator is “ ; ” and Decimal is “ , ”)
1A|05 01 06|00 ~ 02|[SET > QSO/RX Log] CSV Format > Send/read the Date setting (00=“yyyy/mm/dd,” 01=“mm/dd/yyyy,” 02=“dd/mm/yyyy”)
1A|05 01 07|00 ~ 02|[SET > Connectors] Send/read the SP Jack Function setting (00=Speaker, 01=Phone, 02=Phone (L+R))
1A|05 01 08|00 ~ 30|[SET > Connectors] Send/read the Phones Level setting (00=–15 ~ 30=+15)
1A|05 01 09|00/01|[SET > Connectors] USB AF/IF Output > Send/read the Output Select setting (00=AF, 01=IF)
1A|05 01 10|0000 ~ 0255|[SET > Connectors] USB AF/IF Output > Send/read the AF Output Level setting (0000=0% ~ 0255=100%)
1A|05 01 11|00/01|[SET > Connectors] USB AF/IF Output > Send/read the AF SQL setting (00=OFF (Open), 01=ON)
1A|05 01 12|00/01|[SET > Connectors] USB AF/IF Output > Send/read the AF Beep/Speech... Output setting (00=OFF, 01=ON)
1A|05 01 13|0000 ~ 0255|[SET > Connectors] USB AF/IF Output > Send/read the IF Output Level setting (0000=0% ~ 0255=100%)
1A|05 01 14|00/01|[SET > Connectors] WLAN AF/IF Output > Send/read the Output Select setting (00=AF, 01=IF)
1A|05 01 15|00/01|[SET > Connectors] WLAN AF/IF Output > Send/read the AF SQL setting (00=OFF (Open), 01=ON)
1A|05 01 16|0000 ~ 0255|[SET > Connectors] MOD Input > Send/read the USB MOD Level setting (0000=0% ~ 0255=100%)
1A|05 01 17|0000 ~ 0255|[SET > Connectors] MOD Input > Send/read the WLAN MOD Level setting (0000=0% ~ 0255=100%)
1A|05 01 18|00 ~ 03|[SET > Connectors] MOD Input > Send/read the DATA OFF MOD setting (00=MIC, 01=USB, 02=MIC, USB, 03=WLAN)
1A|05 01 19|00 ~ 03|[SET > Connectors] MOD Input > Send/read the DATA MOD setting (00=MIC, 01=USB, 02=MIC, USB, 03=WLAN)
1A|05 01 20|00/01|[SET > Connectors] SEND Output > Send/read the HF setting (00=OFF, 01=ON)
1A|05 01 21|00/01|[SET > Connectors] SEND Output > Send/read the 50M setting (00=OFF, 01=ON)
1A|05 01 23|00/01|[SET > Connectors] SEND Output > Send/read the 144M setting (00=OFF, 01=ON)
1A|05 01 24|00/01|[SET > Connectors] SEND Output > Send/read the 430M setting (00=OFF, 01=ON)
1A|05 01 25|00 ~ 04|[SET > Connectors] USB SEND/Keying > Send/read the USB SEND setting (00=OFF, 01=USB (A) DTR, 02=USB (A) RTS, 03=USB (B) DTR, 04=USB (B) RTS) Note: You cannot select the terminal L which is already selected in the “USB Keying (CW)” or “USB Keying (RTTY)” item.
1A|05 01 26|00 ~ 04|[SET > Connectors] USB SEND/Keying > Send/read the USB Keying (CW) setting (00=OFF, 01=USB (A) DTR, 02=USB (A) RTS, 03=USB (B) DTR, 04=USB (B) RTS) Note: You cannot select the terminal L which is already selected in the “USB SEND” or “USB Keying (RTTY)” item.
1A|05 01 27|00 ~ 04|[SET > Connectors] USB SEND/Keying > Send/read the USB Keying (RTTY) setting (00=OFF, 01=USB (A) DTR, 02=USB (A) RTS, 03=USB (B) DTR, 04=USB (B) RTS) Note: You cannot select the terminal L which is already selected in the “USB SEND” or “USB Keying (CW)” item.
1A|05 01 28|00/01|[SET > Connectors] External Keypad > Send/read the VOICE setting (00=OFF, 01=ON)
1A|05 01 29|00/01|[SET > Connectors] External Keypad > Send/read the KEYER setting (00=OFF, 01=ON)
1A|05 01 30|00/01|[SET > Connectors] External Keypad > Send/read the RTTY setting (00=OFF, 01=ON)
1A|05 01 31|00/01|[SET > Connectors] CI-V > Send/read the CI-V Transceive setting (00=OFF, 01=ON)
1A|05 01 32|00/01|[SET > Connectors] CI-V > Send/read the CI-V USB Echo Back setting (00=OFF, 01=ON)
1A|05 01 33|00 ~ 03|[SET > Connectors] USB (B) Function > Send/read the USB (B) Function setting (00=OFF, 01=RTTY Decode, 02=DV Data, 03=Weather)
1A|05 01 34|00/01|[SET > Connectors] USB (B) Function > Send/read the GPS Out setting (00=OFF, 01=ON) L It is valid when “USB (B) Function” is set to “OFF” or “DV Data.”
1A|05 01 35|00/01|[SET > Connectors] Send/read the MIC Jack 8V Output setting (00=OFF, 01=ON)
1A|05 01 36|0000 ~ 0255|[SET > Display] Send/read the LCD Backlight setting (0000=0% ~ 0255=100%)
1A|05 01 37|00/01|[SET > Display] Send/read the LCD Backlight Auto Adjust setting (00=OFF, 01=ON)
1A|05 01 38|00 ~ 06|[SET > Display] Send/read the Screen Saver (Battery Pack) setting (00=OFF, 01=1min, 02=2min, 03=5min, 04=15min, 05=30min, 06=60min)
1A|05 01 39|00 ~ 06|[SET > Display] Send/read the Screen Saver (DC 13.8 V) setting (00=OFF, 01=1min, 02=2min, 03=5min, 04=15min, 05=30min, 06=60min)
1A|05 01 40|00/01|[SET > Display] Send/read the Screen OFF [POWER] Switch setting (00=OFF, 01=ON)
1A|05 01 41|00/01|[SET > Display] Send/read the RX LED setting (00=OFF, 01=ON)
1A|05 01 42|00/01|[SET > Display] Send/read the Meter Peak Hold setting (00=OFF, 01=ON)
1A|05 01 43|00/01|[SET > Display] Send/read the Memory Name setting (00=OFF, 01=ON)
1A|05 01 44|00/01|[SET > Display] Send/read the Group Name Popup setting (00=OFF, 01=ON)
1A|05 01 45|00 ~ 03|[SET > Display] Send/read the RX Call Sign Display setting (00=OFF, 01=Normal, 02=RX Hold, 03=Hold)
1A|05 01 46|00/01|[SET > Display] Send/read the RX Position Indicator setting (00=OFF, 01=ON)
1A|05 01 47|00/01|[SET > Display] Send/read the RX Position Display setting (00=OFF, 01=ON)
1A|05 01 48|00 ~ 04|[SET > Display] Send/read the RX Position Display Timer setting (00=5sec, 01=10sec, 02=15sec, 03=30sec, 04=Hold)
1A|05 01 49|00/01|[SET > Display] Send/read the Reply Position Display setting (00=OFF, 01=ON)
1A|05 01 50|00/01|[SET > Display] Send/read the RX Picture Indicator setting (00=OFF, 01=ON)
1A|05 01 51|00/01|[SET > Display] Send/read the DV RX Backlight setting (00=OFF, 01=ON)
1A|05 01 52|00 ~ 02|[SET > Display] Send/read the TX Call Sign Display setting (00=OFF, 01=Your Call Sign, 02=My Call Sign)
1A|05 01 53|00/01|[SET > Display] Send/read the Scroll Speed setting (00=Slow, 01=Fast)
1A|05 01 54|00/01|[SET > Display] Send/read the Opening Message setting (00=OFF, 01=ON)
1A|05 01 55|00/01|[SET > Display] Send/read the Power ON Check setting (00=OFF, 01=ON)
1A|05 01 56|00 ~ 02|[SET > Display] Display Unit > Send/read the Latitude/Longitude setting (00=ddd°mm.mm′, 01=ddd°mm′ss″, 02=ddd.dddd°)
1A|05 01 57|00/01|[SET > Display] Display Unit > Send/read the Altitude/Distance setting (00=m, 01=ft/mi)
1A|05 01 58|00 ~ 02|[SET > Display] Display Unit > Send/read the Speed setting (00=km/h, 01=mph, 02=knots)
1A|05 01 59|00/01|[SET > Display] Display Unit > Send/read the Temperature setting (00=°C, 01=°F)
1A|05 01 60|00 ~ 03|[SET > Display] Display Unit > Send/read the Barometric setting (00=hPa, 01=mb, 02=mmHg, 03=inHg)
1A|05 01 61|00/01|[SET > Display] Display Unit > Send/read the Rainfall setting (00=mm, 01=inch)
1A|05 01 62|00 ~ 03|[SET > Display] Display Unit > Send/read the Wind Speed setting (00=m/s, 01=km/h, 02=mph, 03=knots)
1A|05 01 63|00/01|[SET > Display] Send/read the Display Language setting (00=English, 01=Japanese)
1A|05 01 64|00/01|[SET > Display] Send/read the System Language setting (00=English, 01=Japanese)
1A|05 01 65|20200101 ~ 20991231|[SET > Time Set] Date/Time > Send/read the Date setting (20200101=2020/1/1~ 20991231=2099/12/31)
1A|05 01 66|0000 ~ 2359|[SET > Time Set] Date/Time > Send/read the Time setting (0000=00:00 ~ 2359=23:59)
1A|05 01 67|00/01|[SET > Time Set] Date/Time > Send/read the NTP Function setting (00=OFF, 01=ON)
1A|05 01 68|See p. 19.|[SET > Time Set] Date/Time > Send/read the NTP Server Address setting (Up to 64 characters)
1A|05 01 69|00/01|[SET > Time Set] Date/Time > Send/read the GPS Time Correct setting (00=OFF, 01=Auto)
1A|05 01 70|See p. 21.|[SET > Time Set] Send/read the UTC Offset setting
1A|05 01 71|00 ~ 02|[SET > SD Card] Import/Export > CSV Format > Send/read the Separator/Decimal setting (00=Separator is “ , ” and Decimal is “ . ,” 01=Separator is “ ; ” and Decimal is “ . ,” 02=Separator is “ ; ” and Decimal is “ , ”)
1A|05 01 72|00 ~ 02|[SET > SD Card] Import/Export > CSV Format > Send/read the Date setting (00=“yyyy/mm/dd,” 01=“mm/dd/yyyy,” 02=“dd/mm/yyyy”)
1A|05 01 73|00/01|[SCOPE > SCOPE SET] Send/read the Scope during Tx (CENTER Type) setting (00=OFF, 01=ON)
1A|05 01 74|00 ~ 02|[SCOPE > SCOPE SET] Send/read the Max Hold setting (00=OFF, 01=10s Hold, 02=ON)
1A|05 01 75|00 ~ 02|[SCOPE > SCOPE SET] Send/read the CENTER Type Display setting (00=Filter Center, 01= Carrier Point Center, 02= Carrier Point Center (Abs. Freq.))
1A|05 01 76|00/01|[SCOPE > SCOPE SET] Send/read the Marker Position (FIX Type/SCROLL Type) setting (00=Filter Center, 01=Carrier Point)
1A|05 01 77|00/01|[SCOPE > SCOPE SET] Send/read the VBW setting (00=Narrow, 01=Wide)
1A|05 01 78|00 ~ 03|[SCOPE > SCOPE SET] Send/read the Averaging setting (00=OFF, 01=2, 02=3, 03=4)
1A|05 01 79|00/01|[SCOPE > SCOPE SET] Send/read the Waveform Type setting (00=Fill, 01=Fill+Line)
1A|05 01 80|See p. 21.|[SCOPE > SCOPE SET] Send/read the Waveform Color (Current) setting
1A|05 01 81|See p. 21.|[SCOPE > SCOPE SET] Send/read the Waveform Color (Line) setting
1A|05 01 82|See p. 21.|[SCOPE > SCOPE SET] Send/read the Waveform Color (Max Hold) setting
1A|05 01 83|00/01|[SCOPE > SCOPE SET] Send/read the Waterfall Display setting (00=OFF, 01=ON)
1A|05 01 84|00 ~ 02|[SCOPE > SCOPE SET] Send/read the Waterfall Speed setting (00=Slow, 01=Mid, 02=Fast)
1A|05 01 85|00 ~ 02|[SCOPE > SCOPE SET] Send/read the Waterfall Size (Expand Screen) setting (00=Small, 01=Mid, 02=Large)
1A|05 01 86|00 ~ 07|[SCOPE > SCOPE SET] Send/read the Waterfall Peak Color Level setting (00=Grid1 ~ 07=Grid8)
1A|05 01 87|00/01|[SCOPE > SCOPE SET] Send/read the Waterfall Marker Auto-hide setting (00=OFF, 01=ON)
1A|05 01 88|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 0.03 - 1.60 > Send/read the No.1 setting
1A|05 01 89|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 0.03 - 1.60 > Send/read the No.2 setting
1A|05 01 90|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 0.03 - 1.60 > Send/read the No.3 setting
1A|05 01 91|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 1.60 - 2.00 > Send/read the No.1 setting
1A|05 01 92|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 1.60 - 2.00 > Send/read the No.2 setting
1A|05 01 93|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 1.60 - 2.00 > Send/read the No.3 setting
1A|05 01 94|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 2.00 - 6.00 > Send/read the No.1 setting
1A|05 01 95|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 2.00 - 6.00 > Send/read the No.2 setting
1A|05 01 96|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 2.00 - 6.00 > Send/read the No.3 setting
1A|05 01 97|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 6.00 - 8.00 > Send/read the No.1 setting
1A|05 01 98|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 6.00 - 8.00 > Send/read the No.2 setting
1A|05 01 99|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 6.00 - 8.00 > Send/read the No.3 setting
1A|05 02 00|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 8.00 - 11.00 > Send/read the No.1 setting
1A|05 02 01|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 8.00 - 11.00 > Send/read the No.2 setting
1A|05 02 02|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 8.00 - 11.00 > Send/read the No.3 setting
1A|05 02 03|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 11.00 - 15.00 > Send/read the No.1 setting
1A|05 02 04|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 11.00 - 15.00 > Send/read the No.2 setting
1A|05 02 05|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 11.00 - 15.00 > Send/read the No.3 setting
1A|05 02 06|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 15.00 - 20.00 > Send/read the No.1 setting
1A|05 02 07|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 15.00 - 20.00 > Send/read the No.2 setting
1A|05 02 08|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 15.00 - 20.00 > Send/read the No.3 setting
1A|05 02 09|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 20.00 - 22.00 > Send/read the No.1 setting
1A|05 02 10|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 20.00 - 22.00 > Send/read the No.2 setting
1A|05 02 11|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 20.00 - 22.00 > Send/read the No.3 setting
1A|05 02 12|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 22.00 - 26.00 > Send/read the No.1 setting
1A|05 02 13|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 22.00 - 26.00 > Send/read the No.2 setting
1A|05 02 14|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 22.00 - 26.00 > Send/read the No.3 setting
1A|05 02 15|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 26.00 - 30.00 > Send/read the No.1 setting
1A|05 02 16|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 26.00 - 30.00 > Send/read the No.2 setting
1A|05 02 17|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 26.00 - 30.00 > Send/read the No.3 setting
1A|05 02 18|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 30.00 - 45.00 > Send/read the No.1 setting
1A|05 02 19|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 30.00 - 45.00 > Send/read the No.2 setting
1A|05 02 20|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 30.00 - 45.00 > Send/read the No.3 setting
1A|05 02 21|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 45.00 - 60.00 > Send/read the No.1 setting
1A|05 02 22|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 45.00 - 60.00 > Send/read the No.2 setting
1A|05 02 23|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 45.00 - 60.00 > Send/read the No.3 setting
1A|05 02 24|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 60.00 - 74.80 > Send/read the No.1 setting
1A|05 02 25|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 60.00 - 74.80 > Send/read the No.2 setting
1A|05 02 26|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 60.00 - 74.80 > Send/read the No.3 setting
1A|05 02 27|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 74.80 - 108.00 > Send/read the No.1 setting
1A|05 02 28|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 74.80 - 108.00 > Send/read the No.2 setting
1A|05 02 29|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 74.80 - 108.00 > Send/read the No.3 setting
1A|05 02 30|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 108.00 - 137.00 > Send/read the No.1 setting
1A|05 02 31|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 108.00 - 137.00 > Send/read the No.2 setting
1A|05 02 32|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 108.00 - 137.00 > Send/read the No.3 setting
1A|05 02 33|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 137.00 - 200.00 > Send/read the No.1 setting
1A|05 02 34|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 137.00 - 200.00 > Send/read the No.2 setting
1A|05 02 35|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 137.00 - 200.00 > Send/read the No.3 setting
1A|05 02 36|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 400.00 - 470.00 > Send/read the No.1 setting
1A|05 02 37|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 400.00 - 470.00 > Send/read the No.2 setting
1A|05 02 38|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 400.00 - 470.00 > Send/read the No.3 setting
1A|05 02 39|00/01|[AUDIO > AUDIO SCOPE SET] Send/read the FFT Scope Waveform Type setting (00=Line, 01=Fill)
1A|05 02 40|See p. 21.|[AUDIO > AUDIO SCOPE SET] Send/read the FFT Scope Waveform Color setting
1A|05 02 41|00/01|[AUDIO > AUDIO SCOPE SET] Send/read the FFT Scope Waterfall Display setting (00=OFF, 01=ON)
1A|05 02 42|See p. 21.|[AUDIO > AUDIO SCOPE SET] Send/read the Oscilloscope Waveform Color setting
1A|05 02 43|0000 ~ 0255|[VOICE] Send/read the TX LEVEL setting (0000=0% ~ 0255=100%)
1A|05 02 44|00/01|[VOICE] VOICE TX SET > Send/read the Auto Monitor setting (00=OFF, 01=ON)
1A|05 02 45|01 ~ 15|[VOICE] VOICE TX SET > Send/read the Repeat Time setting (01=1sec ~ 15=15sec)
1A|05 02 46|00 ~ 04|[KEYER > KEYER 001] Send/read the Number Style setting (00=Normal, 01=190→ANO, 02=190→ANT, 03=90→NO, 04=90→NT)
1A|05 02 47|01 ~ 08|[KEYER > KEYER 001] Send/read the Count Up Trigger setting (01=M1 ~ 08=M8)
1A|05 02 48|0001 ~ 9999|[KEYER > KEYER 001] Send/read Present Number setting (0001=1 ~ 9999=9999)
1A|05 02 49|0000 ~ 0255|[KEYER > CW-KEY SET] Send/read Side Tone Level setting (0000=0% ~ 0255=100%)
1A|05 02 50|00/01|[KEYER > CW-KEY SET] Send/read Side Tone Level Limit setting (00=OFF, 01=ON)
1A|05 02 51|01 ~ 60|[KEYER > CW-KEY SET] Send/read Keyer Repeat Time setting (01=1sec ~ 60=60sec)
1A|05 02 52|28 ~ 45|[KEYER > CW-KEY SET] Send/read Dot/Dash Ratio setting (28=1:1:2.8 ~ 45=1:1:4.5 in 0.1 steps)
1A|05 02 53|00 ~ 03|[KEYER > CW-KEY SET] Send/read Rise Time setting (00=2ms, 01=4ms, 02=6ms, 03=8ms)
1A|05 02 54|00/01|[KEYER > CW-KEY SET] Send/read Paddle Polarity setting (00=Normal, 01=Reverse)
1A|05 02 55|00 ~ 02|[KEYER > CW-KEY SET] Send/read Key Type setting (00=Straight, 01=Bug, 02=Paddle)
1A|05 02 56|00 ~ 02 RTTY DECODE SET|[KEYER > CW-KEY SET] Send/read MIC Up/Down Keyer setting (00=OFF, 01=ON (UP/DOWN), 02=ON (A/B))
1A|05 02 57|00 ~ 03|[DECODE >] Send/read the FFT Scope Averaging setting (00=OFF, 01=2, 02=3, 03=4)
1A|05 02 58|See p. 21.|[DECODE >] Send/read the FFT Scope Waveform Color setting
1A|05 02 59|00/01|[DECODE >] Send/read the Decode USOS setting (00=OFF, 01=ON)
1A|05 02 60|00/01|[DECODE > RTTY DECODE SET] Send/read the Decode New Line Code setting (00=CR,LF,CR+LF, 01=CR+LF)
1A|05 02 61|00/01|[DECODE > RTTY DECODE SET] Send/read the TX USOS setting (00=OFF, 01=ON)
1A|05 02 62|See p. 21.|[DECODE > RTTY DECODE SET] Send/read the Font Color (Receive) setting
1A|05 02 63|See p. 21.|[DECODE > RTTY DECODE SET] Send/read the Font Color (Transmit) setting
1A|05 02 64|00/01|[DECODE > RTTY DECODE LOG] Send/read the Decode Log setting (00=OFF, 01=ON)
1A|05 02 65|00/01|[DECODE > RTTY DECODE LOG] Log Set > Send/read the File Type setting (00=Text, 01=HTML)
1A|05 02 66|00/01|[DECODE > RTTY DECODE LOG] Log Set > Send/read the Time Stamp setting (00=OFF, 01=ON)
1A|05 02 67|00/01|[DECODE > RTTY DECODE LOG] Log Set > Send/read the Time Stamp (Time) setting (00=Local, 01=UTC)
1A|05 02 68|00/01|[DECODE > RTTY DECODE LOG] Log Set > Send/read the Time Stamp (Frequency) setting (00=OFF, 01=ON)
1A|05 02 69|00/01|[RECORD > Recorder Set] Send/read the TX REC Audio setting (00=Direct, 01= Monitor)
1A|05 02 70|00/01|[RECORD > Recorder Set] Send/read the RX REC Condition setting (00=Always, 01=Squelch Auto)
1A|05 02 71|00/01|[RECORD > Recorder Set] Send/read the File Split setting (00=OFF, 01=ON)
1A|05 02 72|00/01|[RECORD > Recorder Set] Send/read the PTT Auto REC setting (00=OFF, 01=ON)
1A|05 02 73|00 ~ 03|[RECORD > Recorder Set] Send/read the PRE-REC for PTT Auto REC setting (00=OFF, 01=5sec, 02=10sec, 03=15sec)
1A|05 02 74|00 ~ 03|[RECORD > Player Set] Send/read the Skip Time setting (00=3sec, 01=5sec, 02=10sec, 03=30sec)
1A|05 02 75|00/01|[SCAN > SCAN SET] Send/read the SCAN Speed setting (00=Slow, 01=Fast)
1A|05 02 76|00/01|[SCAN > SCAN SET] Send/read the SCAN Resume setting (00=OFF, 01=ON)
1A|05 02 77|00 ~ 10|[SCAN > SCAN SET] Send/read the Pause Timer setting (00=2sec ~ 09=20sec in 2 seconds, 10=HOLD)
1A|05 02 78|00 ~ 06|[SCAN > SCAN SET] Send/read the Resume Timer setting (00=0sec ~ 05=5sec, 06=HOLD)
1A|05 02 79|00 ~ 04|[SCAN > SCAN SET] Send/read the Temporary Skip Timer setting (00=5min, 01=10min, 02=15min, 03=While Scanning, 04=While Powered ON)
1A|05 02 80|00/01|[SCAN > SCAN SET] Send/read the MAIN DIAL Operation (SCAN) setting (00=OFF, 01=Up/Down)
1A|05 02 81|00 ~ 02|[GPS] GPS Set > Send/read the GPS Select setting (00=OFF, 01=ON, 02=Manual)
1A|05 02 82|00/01|[GPS] GPS Set > GPS Option > Send/read the SBAS setting (00=OFF, 01=ON)
1A|05 02 83|00/01|[GPS] GPS Set > GPS Option > Send/read the GLONASS setting (00=OFF, 01=ON)
1A|05 02 84|00 ~ 05|[GPS] GPS Set > GPS Option > Send/read the Power Save setting (00=OFF, 01=1min, 02=2min, 03=4min, 04=8min, 05=Auto)
1A|05 02 85|00/01|[GPS] GPS Set > GPS Option > Send/read the Satellite Information Out setting (00= GPS/QZSS/GLONASS, 01=GPS Only)
1A|05 02 86|See p. 22.|[GPS] GPS Set > Send/read the Manual Position setting
1A|05 02 87|00 ~ 02|[GPS] Send/read the GPS TX Mode setting (00=OFF, 01=D-PRS, 02=NMEA)
1A|05 02 88|See p. 19.|[GPS > GPS TX Mode > D-PRS] Send/read the Unproto Address setting (Up to 56 characters)
1A|05 02 89|00 ~ 03|[GPS > GPS TX Mode > D-PRS] Send/read the TX Format setting (00=Position, 01=Object, 02=Item, 03=Weather)
1A|05 02 90|00 ~ 03|[GPS > GPS TX Mode > D-PRS > TX Format > Position] Send/read the Symbol setting (00=No.1, 01=No.2, 02=No.3, 03=No.4)
1A|05 02 91|See pp. 19 and 22.|[GPS > GPS TX Mode > D-PRS > TX Format > Position] Send/read the Symbol No.1 setting (2 characters)
1A|05 02 92|See pp. 19 and 22.|[GPS > GPS TX Mode > D-PRS > TX Format > Position] Send/read the Symbol No.2 setting (2 characters)
1A|05 02 93|See pp. 19 and 22.|[GPS > GPS TX Mode > D-PRS > TX Format > Position] Send/read the Symbol No.3 setting (2 characters)
1A|05 02 94|See pp. 19 and 22.|[GPS > GPS TX Mode > D-PRS > TX Format > Position] Send/read the Symbol No.4 setting (2 characters)
1A|05 02 95|00 ~ 42|[GPS > GPS TX Mode > D-PRS > TX Format > Position] Send/read the SSID setting (00= - - -, 01=(- 0), 02= -1 ~ 16= -15, 17= -A ~ 42=-Z)
1A|05 02 96|00 ~ 03|[GPS > GPS TX Mode > D-PRS > TX Format > Position] Send/read the Comment setting (00=No.1, 01=No.2, 02=No.3, 03=No.4)
1A|05 02 97|See p. 19.|[GPS > GPS TX Mode > D-PRS > TX Format > Position] Send/read the Comment No.1 setting (Up to 43 characters)
1A|05 02 98|See p. 19.|[GPS > GPS TX Mode > D-PRS > TX Format > Position] Send/read the Comment No.2 setting (Up to 43 characters)
1A|05 02 99|See p. 19.|[GPS > GPS TX Mode > D-PRS > TX Format > Position] Send/read the Comment No.3 setting (Up to 43 characters)
1A|05 03 00|See p. 19.|[GPS > GPS TX Mode > D-PRS > TX Format > Position] Send/read the Comment No.4 setting (Up to 43 characters)
1A|05 03 01|00 ~ 02|[GPS > GPS TX Mode > D-PRS > TX Format > Position] Send/read the Time Stamp setting (00=OFF, 01=DHM, 02=HMS)
1A|05 03 02|00/01|[GPS > GPS TX Mode > D-PRS > TX Format > Position] Send/read the Altitude setting (00=OFF, 01=ON)
1A|05 03 03|00 ~ 02|[GPS > GPS TX Mode > D-PRS > TX Format > Position] Send/read the Data Extension setting (00=OFF, 01=Course/Speed, 02= Power/Height/Gain/Directivity)
1A|05 03 04|00 ~ 09|[GPS > GPS TX Mode > D-PRS > TX Format > Position] Send/read the Power setting (00=0W, 01=1W, 02=4W, 03=9W, 04=16W, 05=25W, 06=36W, 07=49W, 08=64W, 09=81W)
1A|05 03 05|00 ~ 09|[GPS > GPS TX Mode > D-PRS > TX Format > Position] Send/read the Height setting (00=3m, 01=6m, 02=12m, 03=24m, 04=49m, 05=98m, 06=195m, 07=390m, 08=780m, 09=1561m)
1A|05 03 06|00 ~ 09|[GPS > GPS TX Mode > D-PRS > TX Format > Position] Send/read the Gain setting (00=0dB ~ 09=9dB)
1A|05 03 07|00 ~ 08|[GPS > GPS TX Mode > D-PRS > TX Format > Position] Send/read the Directivity setting (00=Omni, 01=45ºNE, 02=90ºE, 03=135ºSE, 04=180ºS, 05= 225ºSW , 06=270ºW, 07= 315ºNW, 08=360ºN) Object
1A|05 03 08|See p. 19.|[GPS > GPS TX Mode > D-PRS > TX Format >] Send/read the Object Name setting (Up to 9 characters)
1A|05 03 09|00/01|[GPS > GPS TX Mode > D-PRS > TX Format >] Send/read the Data Type setting (00=Live Object, 01=Kill Object)
1A|05 03 10|See pp. 19 and 22.|[GPS > GPS TX Mode > D-PRS > TX Format >] Send/read the Symbol setting (2 characters)
1A|05 03 11|See p. 19.|[GPS > GPS TX Mode > D-PRS > TX Format >] Send/read the Comment setting (Up to 43 characters)
1A|05 03 12|See p. 22.|[GPS > GPS TX Mode > D-PRS > TX Format >] Send/read the Position setting
1A|05 03 13|00 ~ 02|[GPS > GPS TX Mode > D-PRS > TX Format >] Send/read the Data Extension setting (00=OFF, 01=Course/Speed, 02= Power/Height/Gain/Directivity)
1A|05 03 14|000 ~ 360|[GPS > GPS TX Mode > D-PRS > TX Format >] Send/read the Course setting (000=0º ~ 360=360º)
1A|05 03 15|0000 ~ 1850|[GPS > GPS TX Mode > D-PRS > TX Format >] Send/read the Speed setting (0000=0km/h ~ 1850=1850km/h)
1A|05 03 16|00 ~ 09|[GPS > GPS TX Mode > D-PRS > TX Format >] Send/read the Power setting (00=0W, 01=1W, 02=4W, 03=9W, 04=16W, 05=25W, 06=36W, 07=49W, 08=64W, 09=81W)
1A|05 03 17|00 ~ 09|[GPS > GPS TX Mode > D-PRS > TX Format >] Send/read the Height setting (00=3m, 01=6m, 02=12m, 03=24m, 04=49m, 05=98m, 06=195m, 07=390m, 08=780m, 09=1561m)
1A|05 03 18|00 ~ 09|[GPS > GPS TX Mode > D-PRS > TX Format >] Send/read the Gain setting (00=0dB ~ 09=9dB)
1A|05 03 19|00 ~ 08|[GPS > GPS TX Mode > D-PRS > TX Format >] Send/read the Directivity setting (00=Omni, 01=45ºNE, 02=90ºE, 03=135ºSE, 04=180ºS, 05= 225ºSW , 06=270ºW, 07= 315ºNW, 08=360ºN)
1A|05 03 20|00 ~ 42|[GPS > GPS TX Mode > D-PRS > TX Format >] Send/read the SSID setting (00= - - -, 01=(- 0), 02= -1 ~ 16= -15, 17= -A ~ 42= -Z)
1A|05 03 21|00/01|[GPS > GPS TX Mode > D-PRS > TX Format >] Send/read the Time Stamp setting (00=DHM, 01=HMS)
1A|05 03 22|See p. 19.|[GPS > GPS TX Mode > D-PRS > TX Format > Item] Send/read the Item Name setting (Up to 9 characters)
1A|05 03 23|00/01|[GPS > GPS TX Mode > D-PRS > TX Format > Item] Send/read the Data Type setting (00=Live Item, 01=Killed Item)
1A|05 03 24|See pp. 19 and 22.|[GPS > GPS TX Mode > D-PRS > TX Format > Item] Send/read the Symbol setting (2 characters)
1A|05 03 25|See p. 19.|[GPS > GPS TX Mode > D-PRS > TX Format > Item] Send/read the Comment setting (Up to 43 characters)
1A|05 03 26|See p. 22.|[GPS > GPS TX Mode > D-PRS > TX Format > Item] Send/read the Position setting
1A|05 03 27|00 ~ 02|[GPS > GPS TX Mode > D-PRS > TX Format > Item] Send/read the Data Extension setting (00=OFF, 01=Course/Speed, 02= Power/Height/Gain/Directivity)
1A|05 03 28|000 ~ 360|[GPS > GPS TX Mode > D-PRS > TX Format > Item] Send/read the Course setting (000 ~ 360=0º ~ 360º)
1A|05 03 29|0000 ~ 1850|[GPS > GPS TX Mode > D-PRS > TX Format > Item] Send/read the Speed setting (0000=0km/h ~ 1850=1850km/h)
1A|05 03 30|00 ~ 09|[GPS > GPS TX Mode > D-PRS > TX Format > Item] Send/read the Power setting (00=0W, 01=1W, 02=4W, 03=9W, 04=16W, 05=25W, 06=36W, 07=49W, 08=64W, 09=81W)
1A|05 03 31|00 ~ 09|[GPS > GPS TX Mode > D-PRS > TX Format > Item] Send/read the Height setting (00=3m, 01=6m, 02=12m, 03=24m, 04=49m, 05=98m, 06=195m, 07=390m, 08=780m, 09=1561m)
1A|05 03 32|00 ~ 09|[GPS > GPS TX Mode > D-PRS > TX Format > Item] Send/read the Gain setting (00=0dB ~ 09=9dB)
1A|05 03 33|00 ~ 08|[GPS > GPS TX Mode > D-PRS > TX Format > Item] Send/read the Directivity setting (00=Omni, 01=45ºNE, 02=90ºE, 03=135ºSE, 04=180ºS, 05= 225ºSW , 06=270ºW, 07= 315ºNW, 08=360ºN)
1A|05 03 34|00 ~ 42|[GPS > GPS TX Mode > D-PRS > TX Format > Item] Send/read the SSID setting (00= - - -, 01=(- 0), 02= -1 ~ 16= -15, 17= -A ~ 42= -Z)
1A|05 03 35|See pp. 19 and 22.|[GPS > GPS TX Mode > D-PRS > TX Format > Weather] Send/read the Symbol setting (2 characters)
1A|05 03 36|00 ~ 42|[GPS > GPS TX Mode > D-PRS > TX Format > Weather] Send/read the SSID setting (00= - - -, 01=(- 0), 02= -1 ~ 16= -15, 17= -A ~ 42= -Z)
1A|05 03 37|See p. 19.|[GPS > GPS TX Mode > D-PRS > TX Format > Weather] Send/read the Comment setting (Up to 43 characters)
1A|05 03 38|00 ~ 02|[GPS > GPS TX Mode > D-PRS > TX Format > Weather] Send/read the Time Stamp setting (00=OFF, 01=DHM, 02=HMS)
1A|05 03 39|00/01|[GPS > GPS TX Mode > NMEA] GPS Sentence > Send/read the RMC setting (00=OFF, 01=ON)
1A|05 03 40|00/01|[GPS > GPS TX Mode > NMEA] GPS Sentence > Send/read the GGA setting (00=OFF, 01=ON)
1A|05 03 41|00/01|[GPS > GPS TX Mode > NMEA] GPS Sentence > Send/read the GLL setting (00=OFF, 01=ON)
1A|05 03 42|00/01|[GPS > GPS TX Mode > NMEA] GPS Sentence > Send/read the GSA setting (00=OFF, 01=ON)
1A|05 03 43|00/01|[GPS > GPS TX Mode > NMEA] GPS Sentence > Send/read the VTG setting (00=OFF, 01=ON)
1A|05 03 44|00/01|[GPS > GPS TX Mode > NMEA] GPS Sentence > Send/read the GSV setting (00=OFF, 01=ON)
1A|05 03 45|See p. 19.|[GPS > GPS TX Mode > NMEA] Send/read the GPS Message setting (Up to 20 characters)
1A|05 03 46|See p. 22.|[GPS > GPS Alarm] Send/read the Alarm Area (Group) setting
1A|05 03 47|00 ~ 02|[GPS > GPS Alarm] Send/read the Alarm Area (RX/ Memory) setting (00=Limited, 01=Extended, 02=Both)
1A|05 03 48|00/01|[GPS > GPS Logger] Send/read the GPS Logger setting (00=OFF, 01=ON)
1A|05 03 49|00 ~ 06|[GPS > GPS Logger] Send/read the Record Interval setting (00=1sec, 01=5sec, 02=10sec, 03=30sec, 04=1min, 05=5min, 06=10min)
1A|05 03 50|00/01|[GPS > GPS Logger] Record Sentence > Send/read the RMC setting (00=OFF, 01=ON)
1A|05 03 51|00/01|[GPS > GPS Logger] Record Sentence > Send/read the GGA setting (00=OFF, 01=ON)
1A|05 03 52|00/01|[GPS > GPS Logger] Record Sentence > Send/read the VTG setting (00=OFF, 01=ON)
1A|05 03 53|00/01|[GPS > GPS Logger] Record Sentence > Send/read the GSA setting (00=OFF, 01=ON)
1A|05 03 54|00 ~ 06 DTMF SET|[GPS] Send/read the GPS Auto TX setting (00=OFF, 01=30sec, 02=1min, 03=3min, 04=5min, 05=10min, 06=30min)
1A|05 03 55|00 ~ 03|[DTMF >] Send/read the DTMF Speed setting (00=100ms, 01=200ms, 02=300ms, 03=500ms)
1A|05 03 56|0000 ~ 0255|[NB] Send/read the NB LEVEL setting (0000=0% ~ 0255=100%)
1A|05 03 57|00 ~ 09|[NB] Send/read the NB DEPTH setting (00=1 ~ 09=10)
1A|05 03 58|0000 ~ 0255|[NB] Send/read the NB WIDTH setting (0000=1 ~ 0255=100)
1A|05 03 59|00 ~ 20|[VOX] Send/read the VOX DELAY setting (00=0.0s ~ 20=2.0s in 0.1s steps)
1A|05 03 60|00 ~ 03|[VOX] Send/read the VOICE DELAY setting (00=OFF, 01=SHORT, 02=MID, 03=LONG)
1A|05 03 61|00/01|[CD] Send/read the Call Sign Display/ Name Display setting (00=Call Sign Display, 01=Name Display)
1A|05 03 62|00 ~ 02|[GPS Position] Send/read the Compass Direction setting (00=Heading Up, 01=North Up, 02=South Up)
1A|05 03 63|00/01|[SET > Function] Send/read the Battery Pack Select setting (00=BP-272, 01=BP-307)
1A|05 03 64|00/01|[SET > Function] Send/read the Battery Pack Confirmation setting (00=OFF, 01=ON)
1A|05 03 65|00/01|[SET > Function > Tuner] Send/read the Tuner Select setting (00=AH-705, 01=Others)
1A|05 03 66|00/01|[SET > Function > Tuner] AH-705 > Send/read the Tune Memory setting (00=OFF, 01=ON)
1A|05 03 67|See p. 21.|[SET > Function > Front Key Customize] Send/read the [VOX/BK-IN] setting
1A|05 03 68|See p. 22.|[SET > Function > Front Key Customize] Send/read the [AUTOTUNE/RX>CS] setting
1A|05 03 69|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 0.03 - 1.60 > Send/read the No.4 setting
1A|05 03 70|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 1.60 - 2.00 > Send/read the No.4 setting
1A|05 03 71|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 2.00 - 6.00 > Send/read the No.4 setting
1A|05 03 72|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 6.00 - 8.00 > Send/read the No.4 setting
1A|05 03 73|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 8.00 - 11.00 > Send/read the No.4 setting
1A|05 03 74|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 11.00 - 15.00 > Send/read the No.4 setting
1A|05 03 75|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 15.00 - 20.00 > Send/read the No.4 setting
1A|05 03 76|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 20.00 - 22.00 > Send/read the No.4 setting
1A|05 03 77|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 22.00 - 26.00 > Send/read the No.4 setting
1A|05 03 78|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 26.00 - 30.00 > Send/read the No.4 setting
1A|05 03 79|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 30.00 - 45.00 > Send/read the No.4 setting
1A|05 03 80|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 45.00 - 60.00 > Send/read the No.4 setting
1A|05 03 81|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 60.00 - 74.80 > Send/read the No.4 setting
1A|05 03 82|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 74.80 - 108.00 > Send/read the No.4 setting
1A|05 03 83|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 108.00 - 137.00 > Send/read the No.4 setting
1A|05 03 84|See p. 21.|[SCOPE > SCOPE SET] FIX Edges > 137.00 - 200.00 > Send/read the No.4 setting
1A|05 03 85|See p. 21. See p. 22. 00/0100 ~ 0200/0100 ~ 0200/01 00/01 See p. 22. See p. 22. See p. 22. See p. 23. 00/0100 ~ 0200/01 See p. 17. See p. 17. See p. 17.|[SCOPE > SCOPE SET] FIX Edges > 400.00 - 470.00 > Send/read the No.4 setting Send/read the DATA mode setting Send/read the NTP server access (00=Terminate, 01=Initiate) Read NTP server access result (00=Accessing, or have not accessed after Power ON, 01=Succeeded, 02=Failed) Read the OVF indicator status (00=OFF, 01=ON) Send/read the Share Pictures function status (00=OFF, 01=ON, 02=ON (Repeat)) L While transmitting the picture L using the DV Fast Data function, sends ON even if the status is set to OFF. Read the type of power supply based on the current voltage (00=External power supply, 01=Battery pack) Send/read the PRT MONI setting (00=OFF, 01=ON) Send/read the Repeater tone frequency Send/read the TSQL tone frequency Send/read the DTCS code and polarity Send/read the CSQL code (DV mode) Send/read the transceiver’s status (00=RX, 01=TX) Send/read the Antenna tuner's status (00=OFF, 01=ON, 02=Tune) Send/read the Transmit frequency monitor (XFC) (00=OFF, 01=ON) Read the transmit frequency Read number of available TX frequency band Read TX band edge frequencies Read number of user-set TX frequency band Send/read the user-set TX band edge frequencies
";
        const string Ic905 = @"
1A|05 00 01|See p. 20.|[SET > Tone Control/TBW] RX > SSB > Send/read RX HPF/LPF settings
1A|05 00 02|00 ~ 10|[SET > Tone Control/TBW] RX > SSB > Send/read RX Tone (Bass) level (00=–5 ~ 10=+5)
1A|05 00 03|00 ~ 10|[SET > Tone Control/TBW] RX > SSB > Send/read RX Tone (Treble) level (00=–5 ~ 10=+5)
1A|05 00 04|See p. 20.|[SET > Tone Control/TBW] RX > AM > Send/read RX HPF/LPF settings
1A|05 00 05|00 ~ 10|[SET > Tone Control/TBW] RX > AM > Send/read RX Tone (Bass) level (00=–5 ~ 10=+5)
1A|05 00 06|00 ~ 10|[SET > Tone Control/TBW] RX > AM > Send/read RX Tone (Treble) level (00=–5 ~ 10=+5)
1A|05 00 07|See p. 20.|[SET > Tone Control/TBW] RX > FM > Send/read RX HPF/LPF settings
1A|05 00 08|00 ~ 10|[SET > Tone Control/TBW] RX > FM > Send/read RX Tone (Bass) level (00=–5 ~ 10=+5)
1A|05 00 09|00 ~ 10|[SET > Tone Control/TBW] RX > FM > Send/read RX Tone (Treble) level (00=–5 ~ 10=+5)
1A|05 00 10|See p. 20.|[SET > Tone Control/TBW] RX > DV > Send/read RX HPF/LPF settings
1A|05 00 11|00 ~ 10|[SET > Tone Control/TBW] RX > DV > Send/read RX Tone (Bass) level (00=–5 ~ 10=+5)
1A|05 00 12|00 ~ 10|[SET > Tone Control/TBW] RX > DV > Send/read RX Tone (Treble) level (00=–5 ~ 10=+5)
1A|05 00 13|00 ~ 10|[SET > Tone Control/TBW] RX > AM > Send/read RX Tone (Bass) level (00=–5 ~ 10=+5)
1A|05 00 14|00 ~ 10|[SET > Tone Control/TBW] RX > AM > Send/read RX Tone (Treble) level (00=–5 ~ 10=+5)
1A|05 00 15|See p. 20.|[SET > Tone Control/TBW] RX > CW > Send/read RX HPF/LPF settings
1A|05 00 16|See p. 20.|[SET > Tone Control/TBW] RX > RTTY > Send/read RX HPF/LPF settings
1A|05 00 17|00 ~ 10|[SET > Tone Control/TBW] TX > SSB > Send/read TX Tone (Bass) level (00=–5 ~ 10=+5)
1A|05 00 18|00 ~ 10|[SET > Tone Control/TBW] TX > SSB > Send/read TX Tone (Treble) level (00=–5 ~ 10=+5)
1A|05 00 19|See p. 20.|[SET > Tone Control/TBW] TX > SSB > Send/read TX bandwidth for wide
1A|05 00 20|See p. 20.|[SET > Tone Control/TBW] TX > SSB > Send/read TX bandwidth for mid
1A|05 00 21|See p. 20.|[SET > Tone Control/TBW] TX > SSB > Send/read TX bandwidth for narrow
1A|05 00 22|See p. 20.|[SET > Tone Control/TBW] TX > SSB-D > Send/read TX bandwidth
1A|05 00 23|00 ~ 10|[SET > Tone Control/TBW] TX > AM > Send/read TX Tone (Bass) level (00=–5 ~ 10=+5)
1A|05 00 24|00 ~ 10|[SET > Tone Control/TBW] TX > AM > Send/read TX Tone (Treble) level (00=–5 ~ 10=+5)
1A|05 00 25|00 ~ 10|[SET > Tone Control/TBW] TX > FM > Send/read TX Tone (Bass) level (00=–5 ~ 10=+5)
1A|05 00 26|00 ~ 10|[SET > Tone Control/TBW] TX > FM > Send/read TX Tone (Treble) level (00=–5 ~ 10=+5)
1A|05 00 27|00 ~ 10|[SET > Tone Control/TBW] TX > DV > Send/read TX Tone (Bass) level (00=–5 ~ 10=+5)
1A|05 00 28|00 ~ 10|[SET > Tone Control/TBW] TX > DV > Send/read TX Tone (Treble) level (00=–5 ~ 10=+5)
1A|05 00 29|00 ~ 10|[SET > Tone Control/TBW] TX > ATV > Send/read TX Tone (Bass) level (00=–5 ~ 10=+5)
1A|05 00 30|00 ~ 10|[SET > Tone Control/TBW] TX > ATV > Send/read TX Tone (Treble) level (00=–5 ~ 10=+5)
1A|05 00 31|0000 ~ 0255|[SET > Function] Send/read the Beep Level setting (0000=Minimum ~ 0255=Maximum)
1A|05 00 32|00/01|[SET > Function] Send/read the Beep Level Limit setting (00=OFF, 01=ON)
1A|05 00 33|00/01|[SET > Function] Send/read the Beep (Confirmation) setting (00=OFF, 01=ON)
1A|05 00 34|00/01|[SET > Function] Send/read the Home CH Beep setting (00=OFF, 01=ON)
1A|05 00 35|00 ~ 03|[SET > Function] Send/read the Band Edge Beep setting (00=OFF, 01=ON (Default), 02=ON (User), 03=ON (User) & TX Limit)
1A|05 00 36|00/01|[SET > Function] Send/read the FM/DV Center Error setting (00=OFF, 01=ON)
1A|05 00 37|00 ~ 04|[SET > Function] Send/read the Auto Power OFF setting (00=OFF, 01=30 min, 02=60 min, 03=90 min, 04=120 min)
1A|05 00 38|00 ~ 05|[SET > Function] Send/read the TX Delay (144M) setting (00=OFF, 01=10 ms, 02=15 ms, 03=20 ms, 04=25 ms, 05=30 ms)
1A|05 00 39|00 ~ 05|[SET > Function] Send/read the TX Delay (430M) setting (00=OFF, 01=10 ms, 02=15 ms, 03=20 ms, 04=25 ms, 05=30 ms)
1A|05 00 40|00 ~ 05|[SET > Function] Send/read the TX Delay (1200M) setting (00=OFF, 01=10 ms, 02=15 ms, 03=20 ms, 04=25 ms, 05=30 ms)
1A|05 00 41|00 ~ 05|[SET > Function] Send/read the TX Delay (2400M) setting (00=OFF, 01=10 ms, 02=15 ms, 03=20 ms, 04=25 ms, 05=30 ms)
1A|05 00 42|00 ~ 05|[SET > Function] Send/read the TX Delay (5600M) setting (00=OFF, 01=10 ms, 02=15 ms, 03=20 ms, 04=25 ms, 05=30 ms)
1A|05 00 43|00 ~ 05|[SET > Function] Send/read the TX Delay (10G) setting (00=OFF, 01=10 ms, 02=15 ms, 03=20 ms, 04=25 ms, 05=30 ms)
1A|05 00 44|00 ~ 05|[SET > Function] Send/read the Time-Out Timer setting (00=OFF, 01=3 min, 02=5 min, 03=10 min, 04=20 min, 05=30 min)
1A|05 00 45|00/01|[SET > Function] Send/read the PTT Lock setting (00=OFF, 01=ON)
1A|05 00 46|00/01|[SET > Function] SPLIT > Send/read the Quick SPLIT setting (00=OFF, 01=ON)
1A|05 00 47|See p. 20.|[SET > Function] SPLIT > Send/read the SPLIT Offset setting
1A|05 00 48|00/01|[SET > Function] SPLIT > Send/read the SPLIT LOCK setting (00=OFF, 01=ON)
1A|05 00 49|00/01|[SET > Function] Send/read the Auto Repeater setting (00=OFF, 01=ON (DUP), 02=ON (DUP,TONE))
1A|05 00 50|00 ~ 02|[SET > Function] Send/read the RTTY Mark Frequency setting (00=1275 Hz, 01=1615 Hz, 02=2125 Hz)
1A|05 00 51|00 ~ 02|[SET > Function] Send/read the RTTY Shift Width setting (00=170 Hz, 01=200 Hz, 02=425 Hz)
1A|05 00 52|00/01|[SET > Function] Send/read the RTTY Keying Polarity setting (00=Normal, 01=Reverse)
1A|05 00 53|00 ~ 06|[SET > Function] Send/read the ATV Audio Sub Carrier Frequency setting (00=OFF, 01=4.5 MHz, 02=5.5 MHz, 03=6.0 MHz, 04=6.5 MHz, 05=7.02 MHz, 06=7.2 MHz)
1A|05 00 54|00/01|[SET > Function] SPEECH > Send/read the SPEECH Language setting (00=Japanese, 01=English)
1A|05 00 55|00/01|[SET > Function] SPEECH > Send/read the Alphabet setting (00=Normal, 01=Phonetic Code)
1A|05 00 56|00/01|[SET > Function] SPEECH > Send/read the SPEECH Speed setting (00=Slow, 01=Fast)
1A|05 00 57|00 ~ 02|[SET > Function] SPEECH > Send/read the RX Call Sign SPEECH setting (00=OFF, 01=ON (Kerchunk), 02=ON (All))
1A|05 00 58|00/01|[SET > Function] SPEECH > Send/read the RX>CS SPEECH setting (00=OFF, 01=ON)
1A|05 00 59|00/01|[SET > Function] SPEECH > Send/read the MIC Up/Down SPEECH setting (00=OFF, 01=ON)
1A|05 00 60|00/01|[SET > Function] SPEECH > Send/read the S-Level SPEECH setting (00=OFF, 01=ON)
1A|05 00 61|00/01|[SET > Function] SPEECH > Send/read the MODE SPEECH setting (00=OFF, 01=ON)
1A|05 00 62|0000 ~ 0255|[SET > Function] SPEECH > Send/read the SPEECH Level setting (0000=0% ~ 0255=100%)
1A|05 00 63|00/01|[SET > Function] Send/read the [SPEECH/LOCK] Switch setting (00=SPEECH/LOCK, 01=LOCK/SPEECH)
1A|05 00 64|00/01|[SET > Function] Send/read the Lock Function setting (00=MAIN DIAL, 01=PANEL)
1A|05 00 65|00/01|[SET > Function] Send/read the Memo Pad Quantity setting (00=5 ch, 01=10 ch)
1A|05 00 66|00/01|[SET > Function] Send/read the Function of Touch for 1 sec MHz Digits setting (00=Band Stacking Register, 01=1 MHz Step Tuning)
1A|05 00 67|00 ~ 02|[SET > Function] Send/read the MAIN DIAL Auto TS setting (00=OFF, 01=Low, 02=High)
1A|05 00 68|00/01|[SET > Function] Send/read the MIC Up/Down Speed setting (00=Slow, 01=Fast)
1A|05 00 69|00/01|[SET > Function] Send/read the AFC Limit setting (00=OFF, 01=ON)
1A|05 00 70|00 ~ 02|[SET > Function] Send/read the [NOTCH] Switch (SSB) setting (00=Auto, 01=Manual, 02=Auto/Manual)
1A|05 00 71|00 ~ 02|[SET > Function] Send/read the [NOTCH] Switch (AM) setting (00=Auto, 01=Manual, 02=Auto/Manual)
1A|05 00 72|00/01|[SET > Function] Send/read the SSB/CW Synchronous Tuning setting (00=OFF, 01=ON)
1A|05 00 73|00/01|[SET > Function] Send/read the CW Normal Side setting (00=LSB, 01=USB)
1A|05 00 74|00/01|[SET > Function] Send/read the Power OFF Setting (for Remote Control) setting (00=Shutdown only, 01=Standby/Shutdown)
1A|05 00 75|See p. 22.|[SET > Function] Front Key Customize > [VOX/BK-IN] setting
1A|05 00 76|See p. 22.|[SET > Function] Front Key Customize > [AUTOTUNE/RX>CS/AFC] setting
1A|05 00 77|See p. 22.|[SET > Function] Send/read the [A] setting
1A|05 00 78|See p. 22.|[SET > Function] Send/read the [B] setting
1A|05 00 79|See p. 22.|[SET > Function] Send/read the [ ] setting 
1A|05 00 80|See p. 22.|[SET > Function] Send/read the [ ] setting 
1A|05 00 81|00/01|[SET > Function] Remote MIC Key > Mode Select > SSB setting (00=OFF, 01=ON)
1A|05 00 82|00/01|[SET > Function] Remote MIC Key > Mode Select > CW setting (00=OFF, 01=ON)
1A|05 00 83|00/01|[SET > Function] Remote MIC Key > Mode Select > RTTY setting (00=OFF, 01=ON)
1A|05 00 84|00/01|[SET > Function] Remote MIC Key > Mode Select > AM setting (00=OFF, 01=ON)
1A|05 00 85|00/01|[SET > Function] Remote MIC Key > Mode Select > FM setting (00=OFF, 01=ON)
1A|05 00 86|00/01|[SET > Function] Remote MIC Key > Mode Select > DV setting (00=OFF, 01=ON)
1A|05 00 87|00/01|[SET > Function] Remote MIC Key > Mode Select > DD setting (00=OFF, 01=ON)
1A|05 00 88|00/01|[SET > Function] Remote MIC Key > Mode Select > ATV setting (00=OFF, 01=ON)
1A|05 00 89|00/01|[SET > Function] Send/read the Keyboard Type setting (00=Ten-key, 01=Full Keyboard)
1A|05 00 90|00 ~ 02|[SET > Function] Send/read the Full Keyboard Layout setting (00=English, 01=German, 02=French)
1A|05 00 91|00/01|[SET > Function] Send/read the Screen Capture [POWER] Switch setting (00=OFF, 01=ON)
1A|05 00 92|00/01|[SET > Function] Send/read the Screen Capture File Type setting (00=PNG, 01=BMP)
1A|05 00 93|0000 ~ 0255|[SET > Function] Send/read the REF Adjust setting (0000=0% ~ 0255=100%)
1A|05 00 94|0000 ~ 0255 DV/DD|[SET > Function] Send/read the REF Adjust (FINE) setting (0000=0% ~ 0255=100%)
1A|05 00 95|00 ~ 03|[SET > Function] Send/read the Standby Beep setting (00=OFF, 01=ON, 02=ON (to me:High Tone), 03=ON (to me:Alarm/High Tone))
1A|05 00 96|00 ~ 02|[SET > DV/DD] Send/read the Auto Reply setting (00=OFF, 01=ON, 02=Voice)
1A|05 00 97|00/01|[SET > DV/DD] Send/read the DV Data TX setting (00=PTT, 01=Auto)
1A|05 00 98|00/01|[SET > DV/DD] DV Fast Data > Send/read the Fast Data setting (00=OFF, 01=ON)
1A|05 00 99|00/01|[SET > DV/DD] DV Fast Data > Send/read the GPS Data Speed setting (00=Slow, 01=Fast)
1A|05 01 00|00 ~ 10|[SET > DV/DD] DV Fast Data > Send/read the TX Delay (PTT) setting (00=OFF, 01=1sec ~ 10=10sec)
1A|05 01 01|00 ~ 02|[SET > DV/DD] Send/read the Digital Monitor setting (00=Auto, 01=Digital, 02=Analog)
1A|05 01 02|00/01|[SET > DV/DD] Send/read the Digital Repeater Set setting (00=OFF, 01=ON)
1A|05 01 03|00/01|[SET > DV/DD] Send/read the DV Auto Detect setting (00=OFF, 01=ON)
1A|05 01 04|00/01|[SET > DV/DD] Send/read the RX Record (RPT) setting (00=ALL, 01=Latest Only)
1A|05 01 05|00/01|[SET > DV/DD] Send/read the BK setting (00=OFF, 01=ON)
1A|05 01 06|00/01|[SET > DV/DD] Send/read the EMR setting (00=OFF, 01=ON)
1A|05 01 07|0000 ~ 0255|[SET > DV/DD] Send/read the EMR AF Level setting (0000=0% ~ 0255=100%)
1A|05 01 08|00/01|[SET > DV/DD] Send/read the DD TX Inhibit (Power ON) setting (00=OFF, 01=ON)
1A|05 01 09|00/01|[SET > DV/DD] Send/read the DD Packet Output setting (00=Normal, 01=All)
1A|05 01 10|00/01|[SET > QSO/RX Log] Send/read the QSO Log setting (00=OFF, 01=ON)
1A|05 01 11|00/01|[SET > QSO/RX Log] Send/read the RX History Log setting (00=OFF, 01=ON)
1A|05 01 12|00 ~ 02|[SET > QSO/RX Log] CSV Format > Send/read the Separator/Decimal setting (00=Separator is “ , ” and Decimal is “ . ,” 01=Separator is “ ; ” and Decimal is “ . ,” 02=Separator is “ ; ” and Decimal is “ , ”)
1A|05 01 13|00 ~ 02|[SET > QSO/RX Log] CSV Format > Send/read the Date setting (00=“yyyy/mm/dd,” 01=“mm/dd/yyyy,” 02=“dd/mm/yyyy”)
1A|05 01 15|00 ~ 02|[SET > Connectors] Send/read the SP Jack Function setting (00=Speaker, 01=Phone, 02=Phone (L+R))
1A|05 01 16|00 ~ 30|[SET > Connectors] Send/read the Phones Level setting (00=–15 ~ 30=+15)
1A|05 01 17|00/01|[SET > Connectors] USB/AV-OUT AF/IF Output > Send/read the Output Select setting (00=AF, 01=IF)
1A|05 01 18|0000 ~ 0255|[SET > Connectors] USB/AV-OUT AF/IF Output > Send/read the AF Output Level setting (0000=0% ~ 0255=100%)
1A|05 01 19|00/01|[SET > Connectors] USB/AV-OUT AF/IF Output > Send/read the AF SQL setting (00=OFF (Open), 01=ON)
1A|05 01 20|00/01|[SET > Connectors] USB/AV-OUT AF/IF Output > Send/read the AF Beep/Speech... Output setting (00=OFF, 01=ON)
1A|05 01 21|0000 ~ 0255|[SET > Connectors] USB/AV-OUT AF/IF Output > Send/read the IF Output Level setting (0000=0% ~ 0255=100%)
1A|05 01 22|00/01|[SET > Connectors] LAN AF/IF Output > Send/read the Output Select setting (00=AF, 01=IF)
1A|05 01 23|00/01|[SET > Connectors] LAN AF/IF Output > Send/read the AF SQL setting (00=OFF (Open), 01=ON)
1A|05 01 24|0000 ~ 0255|[SET > Connectors] MOD Input > Send/read the USB MOD Level setting (0000=0% ~ 0255=100%)
1A|05 01 25|0000 ~ 0255|[SET > Connectors] MOD Input > Send/read the LAN MOD Level setting (0000=0% ~ 0255=100%)
1A|05 01 26|00 ~ 03|[SET > Connectors] MOD Input > Send/read the DATA OFF MOD setting (00=MIC, 01=USB, 02=MIC, USB, 03=LAN)
1A|05 01 27|00 ~ 03|[SET > Connectors] MOD Input > Send/read the DATA MOD setting (00=MIC, 01=USB, 02=MIC, USB, 03=LAN)
1A|05 01 28|0000 ~ 0255|[SET > Connectors] MOD Input > Send/read the AV-IN MOD Level setting (0000=0% ~ 0255=100%)
1A|05 01 29|00 ~ 05|[SET > Connectors] MOD Input > Send/read the ATV MOD setting (00=MIC, 01=AV-IN, 02=MIC, AV-IN, 03=USB, 04=MIC, USB, 05=LAN)
1A|05 01 30|00/01|[SET > Connectors] SEND Output > Send/read the 144M setting (00=OFF, 01=ON)
1A|05 01 31|00/01|[SET > Connectors] SEND Output > Send/read the 430M setting (00=OFF, 01=ON)
1A|05 01 32|00/01|[SET > Connectors] SEND Output > Send/read the 1200M setting (00=OFF, 01=ON)
1A|05 01 33|00/01|[SET > Connectors] SEND Output > Send/read the 2400M setting (00=OFF, 01=ON)
1A|05 01 34|00/01|[SET > Connectors] SEND Output > Send/read the 5600M setting (00=OFF, 01=ON)
1A|05 01 35|00/01|[SET > Connectors] SEND Output > Send/read the 10G setting (00=OFF, 01=ON)
1A|05 01 36|00 ~ 04|[SET > Connectors] USB SEND/Keying > Send/read the USB SEND setting (00=OFF, 01=USB (A) DTR, 02=USB (A) RTS, 03=USB (B) DTR, 04=USB (B) RTS) You cannot select the terminal L which is already selected in the “USB Keying (CW)” or “USB Keying (RTTY)” item.
1A|05 01 37|00 ~ 04|[SET > Connectors] USB SEND/Keying > Send/read the USB Keying (CW) setting (00=OFF, 01=USB (A) DTR, 02=USB (A) RTS, 03=USB (B) DTR, 04=USB (B) RTS) You cannot select the terminal L which is already selected in the “USB SEND” item.
1A|05 01 38|00 ~ 04|[SET > Connectors] USB SEND/Keying > Send/read the USB Keying (RTTY) setting (00=OFF, 01=USB (A) DTR, 02=USB (A) RTS, 03=USB (B) DTR, 04=USB (B) RTS) You cannot select the terminal L which is already selected in the “USB SEND” item.
1A|05 01 39|00/01|[SET > Connectors] External Keypad > Send/read the VOICE setting (00=OFF, 01=ON)
1A|05 01 40|00/01|[SET > Connectors] External Keypad > Send/read the KEYER setting (00=OFF, 01=ON)
1A|05 01 41|00/01|[SET > Connectors] External Keypad > Send/read the RTTY setting (00=OFF, 01=ON)
1A|05 01 42|00/01|[SET > Connectors] CI-V > Send/read the CI-V Transceive setting (00=OFF, 01=ON)
1A|05 01 43|00/01|[SET > Connectors] CI-V > Send/read the CI-V USB Echo Back setting (00=OFF, 01=ON)
1A|05 01 44|00 ~ 03|[SET > Connectors] USB (B) Function > Send/read the USB (B) Function setting (00=OFF, 01=RTTY Decode, 02=DV Data, 03=Weather)
1A|05 01 45|00/01|[SET > Connectors] USB (B) Function > Send/read the GPS Out setting (00=OFF, 01=ON) It is valid when “USB (B) Function” L is set to “OFF” or “DV Data.”
1A|05 01 46|00/01|[SET > Connectors] Send/read the MIC Jack 8V Output setting (00=OFF, 01=ON)
1A|05 01 47|00/01|[SET > Connectors] Send/read the REF OUT setting (00=Auto (CX-10G:ON), 01=ON)
1A|05 01 48|0000 ~ 0255|[SET > Display] Send/read the LCD Backlight setting (0000=0% ~ 0255=100%)
1A|05 01 49|00/01|[SET > Display] Send/read the LCD Backlight Auto Adjust setting (00=OFF, 01=ON)
1A|05 01 50|00 ~ 06|[SET > Display] Send/read the Screen Saver setting (00=OFF, 01=1min, 02=2min, 03=5min, 04=15min, 05=30min, 06=60min)
1A|05 01 51|00/01|[SET > Display] Send/read the Screen OFF [POWER] Switch setting (00=OFF, 01=ON)
1A|05 01 52|00/01|[SET > Display] Send/read the Meter Peak Hold setting (00=OFF, 01=ON)
1A|05 01 53|00/01|[SET > Display] Send/read the Multi-func. Meter Voltage Display setting (00=DC IN, 01=Vd)
1A|05 01 54|00/01|[SET > Display] Send/read the Memory Name setting (00=OFF, 01=ON)
1A|05 01 55|00/01|[SET > Display] Send/read the Group Name Popup setting (00=OFF, 01=ON)
1A|05 01 56|00 ~ 03|[SET > Display] Send/read the RX Call Sign Display setting (00=OFF, 01=Normal, 02=RX Hold, 03=Hold)
1A|05 01 57|00/01|[SET > Display] Send/read the RX Position Indicator setting (00=OFF, 01=ON)
1A|05 01 58|00/01|[SET > Display] Send/read the RX Position Display setting (00=OFF, 01=ON)
1A|05 01 59|00 ~ 04|[SET > Display] Send/read the RX Position Display Timer setting (00=5sec, 01=10sec, 02=15sec, 03=30sec, 04=Hold)
1A|05 01 60|00/01|[SET > Display] Send/read the Reply Position Display setting (00=OFF, 01=ON)
1A|05 01 61|00/01|[SET > Display] Send/read the RX Picture Indicator setting (00=OFF, 01=ON)
1A|05 01 62|00/01|[SET > Display] Send/read the DV RX Backlight setting (00=OFF, 01=ON)
1A|05 01 63|00 ~ 02|[SET > Display] Send/read the TX Call Sign Display setting (00=OFF, 01=Your Call Sign, 02=My Call Sign)
1A|05 01 64|00/01|[SET > Display] Send/read the Scroll Speed setting (00=Slow, 01=Fast)
1A|05 01 65|00/01|[SET > Display] Send/read the Opening Message setting (00=OFF, 01=ON)
1A|05 01 66|00/01|[SET > Display] Send/read the Power ON Check setting (00=OFF, 01=ON)
1A|05 01 67|00 ~ 02|[SET > Display] Display Unit > Send/read the Latitude/Longitude setting (00=ddd°mm.mm′, 01=ddd°mm′ss″, 02=ddd.dddd°)
1A|05 01 68|00/01|[SET > Display] Display Unit > Send/read the Altitude/Distance setting (00=m, 01=ft/mi)
1A|05 01 69|00 ~ 02|[SET > Display] Display Unit > Send/read the Speed setting (00=km/h, 01=mph, 02=knots)
1A|05 01 70|00/01|[SET > Display] Display Unit > Send/read the Temperature setting (00=°C, 01=°F)
1A|05 01 71|00 ~ 03|[SET > Display] Display Unit > Send/read the Barometric setting (00=hPa, 01=mb, 02=mmHg, 03=inHg)
1A|05 01 72|00/01|[SET > Display] Display Unit > Send/read the Rainfall setting (00=mm, 01=inch)
1A|05 01 73|00 ~ 03|[SET > Display] Display Unit > Send/read the Wind Speed setting (00=m/s, 01=km/h, 02=mph, 03=knots)
1A|05 01 74|00/01|[SET > Display] Send/read the Display Language setting (00=English, 01=Japanese)
1A|05 01 75|00/01|[SET > Display] Send/read the System Language setting (00=English, 01=Japanese)
1A|05 01 76|20 20 0101 ~ 2099 12 31|[SET > Time Set] Date/Time > Send/read the Date setting (20 20 0101=2020/1/1 ~ 20 99 1231=2099/12/31)
1A|05 01 77|0000 ~ 2359|[SET > Time Set] Date/Time > Send/read the Time setting (0000=00:00 ~ 2359=23:59)
1A|05 01 78|00/01|[SET > Time Set] Date/Time > Send/read the NTP Function setting (00=OFF, 01=ON)
1A|05 01 79|See p. 19.|[SET > Time Set] Date/Time > Send/read the NTP Server Address setting (Up to 64 characters)
1A|05 01 80|00/01|[SET > Time Set] Date/Time > Send/read the GPS Time Correct setting (00=OFF, 01=Auto)
1A|05 01 81|See p. 21.|[SET > Time Set] Send/read the UTC Offset setting
1A|05 01 82|00 ~ 02|[SET > SD Card] Import/Export > CSV Format > Send/read the Separator/Decimal setting (00=Separator is “ , ” and Decimal is “ . ,” 01=Separator is “ ; ” and Decimal is “ . ,” 02=Separator is “ ; ” and Decimal is “ , ”)
1A|05 01 83|00 ~ 02|[SET > SD Card] Import/Export > CSV Format > Send/read the Date setting (00=“yyyy/mm/dd,” 01=“mm/dd/yyyy,” 02=“dd/mm/yyyy”)
1A|05 01 84|00/01|[SCOPE > SCOPE SET] Send/read the Scope during Tx (CENTER Type) setting (00=OFF, 01=ON)
1A|05 01 85|00 ~ 02|[SCOPE > SCOPE SET] Send/read the Max Hold setting (00=OFF, 01=10s Hold, 02=ON)
1A|05 01 86|00 ~ 02|[SCOPE > SCOPE SET] Send/read the CENTER Type Display setting (00=Filter Center, 01=Carrier Point Center, 02=Carrier Point Center (Abs. Freq.))
1A|05 01 87|00/01|[SCOPE > SCOPE SET] Send/read the Marker Position (FIX Type/SCROLL Type) setting (00=Filter Center, 01=Carrier Point)
1A|05 01 88|00/01|[SCOPE > SCOPE SET] Send/read the VBW setting (00=Narrow, 01=Wide)
1A|05 01 89|00 ~ 03|[SCOPE > SCOPE SET] Send/read the Averaging setting (00=OFF, 01=2, 02=3, 03=4)
1A|05 01 90|00/01|[SCOPE > SCOPE SET] Send/read the Waveform Type setting (00=Fill, 01=Fill+Line)
1A|05 01 91|See p. 21.|[SCOPE > SCOPE SET] Send/read the Waveform Color (Current) setting
1A|05 01 92|See p. 21.|[SCOPE > SCOPE SET] Send/read the Waveform Color (Line) setting
1A|05 01 93|See p. 21.|[SCOPE > SCOPE SET] Send/read the Waveform Color (Max Hold) setting
1A|05 01 94|00/01|[SCOPE > SCOPE SET] Send/read the Waterfall Display setting (00=OFF, 01=ON)
1A|05 01 95|00 ~ 02|[SCOPE > SCOPE SET] Send/read the Waterfall Speed setting (00=Slow, 01=Mid, 02=Fast)
1A|05 01 96|00 ~ 02|[SCOPE > SCOPE SET] Send/read the Waterfall Size (Expand Screen) setting (00=Small, 01=Mid, 02=Large)
1A|05 01 97|00 ~ 07|[SCOPE > SCOPE SET] Send/read the Waterfall Peak Color Level setting (00=Grid1 ~ 07=Grid8)
1A|05 01 98|00/01|[SCOPE > SCOPE SET] Send/read the Waterfall Marker Auto-hide setting (00=OFF, 01=ON)
1A|05 01 99|See p. 21.|[SCOPE > SCOPE SET] Fixed Edges > 144M > Send/read the No.1 setting
1A|05 02 00|See p. 21.|[SCOPE > SCOPE SET] Fixed Edges > 144M > Send/read the No.2 setting
1A|05 02 01|See p. 21.|[SCOPE > SCOPE SET] Fixed Edges > 144M > Send/read the No.3 setting
1A|05 02 02|See p. 21.|[SCOPE > SCOPE SET] Fixed Edges > 144M > Send/read the No.4 setting
1A|05 02 03|See p. 21.|[SCOPE > SCOPE SET] Fixed Edges > 430M > Send/read the No.1 setting
1A|05 02 04|See p. 21.|[SCOPE > SCOPE SET] Fixed Edges > 430M > Send/read the No.2 setting
1A|05 02 05|See p. 21.|[SCOPE > SCOPE SET] Fixed Edges > 430M > Send/read the No.3 setting
1A|05 02 06|See p. 21.|[SCOPE > SCOPE SET] Fixed Edges > 430M > Send/read the No.4 setting
1A|05 02 07|See p. 21.|[SCOPE > SCOPE SET] Fixed Edges > 1200M > Send/read the No.1 setting
1A|05 02 08|See p. 21.|[SCOPE > SCOPE SET] Fixed Edges > 1200M > Send/read the No.2 setting
1A|05 02 09|See p. 21.|[SCOPE > SCOPE SET] Fixed Edges > 1200M > Send/read the No.3 setting
1A|05 02 10|See p. 21.|[SCOPE > SCOPE SET] Fixed Edges > 1200M > Send/read the No.4 setting
1A|05 02 11|See p. 21.|[SCOPE > SCOPE SET] Fixed Edges > 2400M > Send/read the No.1 setting
1A|05 02 12|See p. 21.|[SCOPE > SCOPE SET] Fixed Edges > 2400M > Send/read the No.2 setting
1A|05 02 13|See p. 21.|[SCOPE > SCOPE SET] Fixed Edges > 2400M > Send/read the No.3 setting
1A|05 02 14|See p. 21.|[SCOPE > SCOPE SET] Fixed Edges > 2400M > Send/read the No.4 setting
1A|05 02 15|See p. 21.|[SCOPE > SCOPE SET] Fixed Edges > 5600M > Send/read the No.1 setting
1A|05 02 16|See p. 21.|[SCOPE > SCOPE SET] Fixed Edges > 5600M > Send/read the No.2 setting
1A|05 02 17|See p. 21.|[SCOPE > SCOPE SET] Fixed Edges > 5600M > Send/read the No.3 setting
1A|05 02 18|See p. 21.|[SCOPE > SCOPE SET] Fixed Edges > 5600M > Send/read the No.4 setting
1A|05 02 19|See p. 21.|[SCOPE > SCOPE SET] Fixed Edges > 10G > Send/read the No.1 setting
1A|05 02 20|See p. 21.|[SCOPE > SCOPE SET] Fixed Edges > 10G > Send/read the No.2 setting
1A|05 02 21|See p. 21.|[SCOPE > SCOPE SET] Fixed Edges > 10G > Send/read the No.3 setting
1A|05 02 22|See p. 21.|[SCOPE > SCOPE SET] Fixed Edges > 10G > Send/read the No.4 setting
1A|05 02 23|00/01|[AUDIO > AUDIO SCOPE SET] Send/read the FFT Scope Waveform Type setting (00=Line, 01=Fill)
1A|05 02 24|See p. 21.|[AUDIO > AUDIO SCOPE SET] Send/read the FFT Scope Waveform Color setting
1A|05 02 25|00/01|[AUDIO > AUDIO SCOPE SET] Send/read the FFT Scope Waterfall Display setting (00=OFF, 01=ON)
1A|05 02 26|See p. 21.|[AUDIO > AUDIO SCOPE SET] Send/read the Oscilloscope Waveform Color setting
1A|05 02 27|0000 ~ 0255|[VOICE] Send/read the TX LEVEL setting (0000=0% ~ 0255=100%)
1A|05 02 28|00/01|[VOICE] VOICE TX SET > Send/read the Auto Monitor setting (00=OFF, 01=ON)
1A|05 02 29|01 ~ 15 KEYER 001|[VOICE] VOICE TX SET > Send/read the Repeat Time setting (01=1sec ~ 15=15sec)
1A|05 02 30|00 ~ 04|[KEYER >] Send/read the Number Style setting (00=Normal, 01=190→ANO, 02=190→ANT, 03=90→NO, 04=90→NT)
1A|05 02 31|01 ~ 08|[KEYER >] Send/read the Count Up Trigger setting (01=M1 ~ 08=M8)
1A|05 02 32|0001 ~ 9999 CW-KEY SET|[KEYER >] Send/read Present Number setting (0001=1 ~ 9999=9999)
1A|05 02 33|0000 ~ 0255|[KEYER >] Send/read Side Tone Level setting (0000=0% ~ 0255=100%)
1A|05 02 34|00/01|[KEYER > CW-KEY SET] Send/read Side Tone Level Limit setting (00=OFF, 01=ON)
1A|05 02 35|01 ~ 60|[KEYER > CW-KEY SET] Send/read Keyer Repeat Time setting (01=1sec ~ 60=60sec)
1A|05 02 36|28 ~ 45|[KEYER > CW-KEY SET] Send/read Dot/Dash Ratio setting (28=1:1:2.8 ~ 45=1:1:4.5 in 0.1 steps)
1A|05 02 37|00 ~ 03|[KEYER > CW-KEY SET] Send/read Rise Time setting (00=2ms, 01=4ms, 02=6ms, 03=8ms)
1A|05 02 38|00/01|[KEYER > CW-KEY SET] Send/read Paddle Polarity setting (00=Normal, 01=Reverse)
1A|05 02 39|00 ~ 02|[KEYER > CW-KEY SET] Send/read Key Type setting (00=Straight, 01=Bug, 02=Paddle)
1A|05 02 40|00 ~ 02 RTTY DECODE SET|[KEYER > CW-KEY SET] Send/read MIC Up/Down Keyer setting (00=OFF, 01=ON (UP/DOWN), 02=ON (A/B))
1A|05 02 41|00 ~ 03|[DECODE >] Send/read the FFT Scope Averaging setting (00=OFF, 01=2, 02=3, 03=4)
1A|05 02 42|See p. 21.|[DECODE >] Send/read the FFT Scope Waveform Color setting
1A|05 02 43|00/01|[DECODE >] Send/read the Decode USOS setting (00=OFF, 01=ON)
1A|05 02 44|00/01|[DECODE >] Send/read the Decode New Line Code setting (00=OFF, 01=ON)
1A|05 02 45|00/01|[DECODE >] Send/read the TX USOS setting (00=OFF, 01=ON)
1A|05 02 46|See p. 21.|[DECODE >] Send/read the Font Color (Receive) setting
1A|05 02 47|See p. 21.|[DECODE >] Send/read the Font Color (Transmit) setting
1A|05 02 48|00/01|[DECODE > RTTY DECODE LOG] Send/read the Decode Log setting (00=OFF, 01=ON)
1A|05 02 49|00/01|[DECODE > RTTY DECODE LOG] Log Set > Send/read the File Type setting (00=Text, 01=HTML)
1A|05 02 50|00/01|[DECODE > RTTY DECODE LOG] Log Set > Send/read the Time Stamp setting (00=OFF, 01=ON)
1A|05 02 51|00/01|[DECODE > RTTY DECODE LOG] Log Set > Send/read the Time Stamp (Time) setting (00=Local, 01=UTC)
1A|05 02 52|00/01 Recorder Set|[DECODE > RTTY DECODE LOG] Log Set > Send/read the Time Stamp (Frequency) setting (00=OFF, 01=ON)
1A|05 02 53|00/01|[RECORD >] Send/read the TX REC Audio setting (00=Direct, 01= Monitor)
1A|05 02 54|00/01|[RECORD >] Send/read the RX REC Condition setting (00=Always, 01=Squelch Auto)
1A|05 02 55|00/01|[RECORD >] Send/read the File Split setting (00=OFF, 01=ON)
1A|05 02 56|00/01|[RECORD > Recorder Set] Send/read the PTT Auto REC setting (00=OFF, 01=ON)
1A|05 02 57|00 ~ 03|[RECORD > Recorder Set] Send/read the PRE-REC for PTT Auto REC setting (00=OFF, 01=5sec, 02=10sec, 03=15sec)
1A|05 02 58|00 ~ 03|[RECORD > Player Set] Send/read the Skip Time setting (00=3sec, 01=5sec, 02=10sec, 03=30sec)
1A|05 02 59|00/01|[SCAN > SCAN SET] Send/read the SCAN Speed setting (00=Slow, 01=Fast)
1A|05 02 60|00/01|[SCAN > SCAN SET] Send/read the SCAN Resume setting (00=OFF, 01=ON)
1A|05 02 61|00 ~ 10|[SCAN > SCAN SET] Send/read the Pause Timer setting (00=2sec ~ 09=20sec in 2 seconds, 10=HOLD)
1A|05 02 62|00 ~ 06|[SCAN > SCAN SET] Send/read the Resume Timer setting (00=0sec ~ 05=5sec, 06=HOLD)
1A|05 02 63|00 ~ 04|[SCAN > SCAN SET] Send/read the Temporary Skip Timer setting (00=5min, 01=10min, 02=15min, 03=While Scanning, 04=While Powered ON)
1A|05 02 64|00/01|[SCAN > SCAN SET] Send/read the MAIN DIAL Operation (SCAN) setting (00=OFF, 01=Up/Down)
1A|05 02 65|00/01|[GPS] GPS Set > Send/read the Position Input setting (00=Internal GPS, 01=Manual)
1A|05 02 66|00/01|[GPS] GPS Set > GPS Option > Send/read the SBAS setting (00=OFF, 01=ON)
1A|05 02 67|00/01|[GPS] GPS Set > GPS Option > Send/read the GLONASS setting (00=OFF, 01=ON)
1A|05 02 68|00/01|[GPS] GPS Set > GPS Option > Send/read the Satellite Information Out setting (00= GPS/QZSS/GLONASS, 01=GPS Only)
1A|05 02 69|See p. 21.|[GPS] GPS Set > Send/read the Manual Position setting
1A|05 02 70|00 ~ 02|[GPS] Send/read the GPS TX Mode setting (00=OFF, 01=D-PRS, 02=NMEA)
1A|05 02 71|See p. 19.|[GPS > GPS TX Mode > D-PRS] Send/read the Unproto Address setting (Up to 56 characters)
1A|05 02 72|00 ~ 03|[GPS > GPS TX Mode > D-PRS] Send/read the TX Format setting (00=Position, 01=Object, 02=Item, 03=Weather)
1A|05 02 73|00 ~ 03|[GPS > GPS TX Mode > D-PRS > TX Format > Position] Send/read the Symbol setting (00=No.1, 01=No.2, 02=No.3, 03=No.4)
1A|05 02 74|See pp. 19 and 21.|[GPS > GPS TX Mode > D-PRS > TX Format > Position] Send/read the Symbol No.1 setting (2 characters)
1A|05 02 75|See pp. 19 and 21.|[GPS > GPS TX Mode > D-PRS > TX Format > Position] Send/read the Symbol No.2 setting (2 characters)
1A|05 02 76|See pp. 19 and 21.|[GPS > GPS TX Mode > D-PRS > TX Format > Position] Send/read the Symbol No.3 setting (2 characters)
1A|05 02 77|See pp. 19 and 21.|[GPS > GPS TX Mode > D-PRS > TX Format > Position] Send/read the Symbol No.4 setting (2 characters)
1A|05 02 78|00 ~ 42|[GPS > GPS TX Mode > D-PRS > TX Format > Position] Send/read the SSID setting (00= - - -, 01=(- 0), 02= -1 ~ 16= -15, 17= -A ~ 42=-Z)
1A|05 02 79|00 ~ 03|[GPS > GPS TX Mode > D-PRS > TX Format > Position] Send/read the Comment setting (00=No.1, 01=No.2, 02=No.3, 03=No.4)
1A|05 02 80|See p. 19.|[GPS > GPS TX Mode > D-PRS > TX Format > Position] Send/read the Comment No.1 setting (Up to 43 characters)
1A|05 02 81|See p. 19.|[GPS > GPS TX Mode > D-PRS > TX Format > Position] Send/read the Comment No.2 setting (Up to 43 characters)
1A|05 02 82|See p. 19.|[GPS > GPS TX Mode > D-PRS > TX Format > Position] Send/read the Comment No.3 setting (Up to 43 characters)
1A|05 02 83|See p. 19.|[GPS > GPS TX Mode > D-PRS > TX Format > Position] Send/read the Comment No.4 setting (Up to 43 characters)
1A|05 02 84|00 ~ 02|[GPS > GPS TX Mode > D-PRS > TX Format > Position] Send/read the Time Stamp setting (00=OFF, 01=DHM, 02=HMS)
1A|05 02 85|00/01|[GPS > GPS TX Mode > D-PRS > TX Format > Position] Send/read the Altitude setting (00=OFF, 01=ON)
1A|05 02 86|00 ~ 02|[GPS > GPS TX Mode > D-PRS > TX Format > Position] Send/read the Data Extension setting (00=OFF, 01=Course/Speed, 02=Power/Height/Gain/Directivity)
1A|05 02 87|00 ~ 09|[GPS > GPS TX Mode > D-PRS > TX Format > Position] Send/read the Power setting (00=0W, 01=1W, 02=4W, 03=9W, 04=16W, 05=25W, 06=36W, 07=49W, 08=64W, 09=81W)
1A|05 02 88|00 ~ 09|[GPS > GPS TX Mode > D-PRS > TX Format > Position] Send/read the Height setting (00=3m, 01=6m, 02=12m, 03=24m, 04=49m, 05=98m, 06=195m, 07=390m, 08=780m, 09=1561m)
1A|05 02 89|00 ~ 09|[GPS > GPS TX Mode > D-PRS > TX Format > Position] Send/read the Gain setting (00=0dB ~ 09=9dB)
1A|05 02 90|00 ~ 08|[GPS > GPS TX Mode > D-PRS > TX Format > Position] Send/read the Directivity setting (00=Omni, 01=45ºNE, 02=90ºE, 03=135ºSE, 04=180ºS, 05=225ºSW, 06=270ºW, 07=315ºNW, 08=360ºN)
1A|05 02 91|See p. 19.|[GPS > GPS TX Mode > D-PRS > TX Format > Object] Send/read the Object Name setting (Up to 9 characters)
1A|05 02 92|00/01|[GPS > GPS TX Mode > D-PRS > TX Format > Object] Send/read the Data Type setting (00=Live Object, 01=Kill Object)
1A|05 02 93|See pp. 19 and 21.|[GPS > GPS TX Mode > D-PRS > TX Format > Object] Send/read the Symbol setting (2 characters)
1A|05 02 94|See p. 19.|[GPS > GPS TX Mode > D-PRS > TX Format > Object] Send/read the Comment setting (Up to 43 characters)
1A|05 02 95|See p. 21.|[GPS > GPS TX Mode > D-PRS > TX Format > Object] Send/read the Position setting
1A|05 02 96|00 ~ 02|[GPS > GPS TX Mode > D-PRS > TX Format > Object] Send/read the Data Extension setting (00=OFF, 01=Course/Speed, 02= Power/Height/Gain/Directivity)
1A|05 02 97|0000 ~ 0360|[GPS > GPS TX Mode > D-PRS > TX Format > Object] Send/read the Course setting (0000=0º ~ 0360=360º)
1A|05 02 98|0000 ~ 1850|[GPS > GPS TX Mode > D-PRS > TX Format > Object] Send/read the Speed setting (0000=0km/h ~ 1850=1850km/h)
1A|05 02 99|00 ~ 09|[GPS > GPS TX Mode > D-PRS > TX Format > Object] Send/read the Power setting (00=0W, 01=1W, 02=4W, 03=9W, 04=16W, 05=25W, 06=36W, 07=49W, 08=64W, 09=81W)
1A|05 03 00|00 ~ 09|[GPS > GPS TX Mode > D-PRS > TX Format > Object] Send/read the Height setting (00=3m, 01=6m, 02=12m, 03=24m, 04=49m, 05=98m, 06=195m, 07=390m, 08=780m, 09=1561m)
1A|05 03 01|00 ~ 09|[GPS > GPS TX Mode > D-PRS > TX Format > Object] Send/read the Gain setting (00=0dB ~ 09=9dB)
1A|05 03 02|00 ~ 08|[GPS > GPS TX Mode > D-PRS > TX Format > Object] Send/read the Directivity setting (00=Omni, 01=45ºNE, 02=90ºE, 03=135ºSE, 04=180ºS, 05=225ºSW, 06=270ºW, 07=315ºNW, 08=360ºN)
1A|05 03 03|00 ~ 42|[GPS > GPS TX Mode > D-PRS > TX Format > Object] Send/read the SSID setting (00= - - -, 01=(- 0), 02= -1 ~ 16= -15, 17= -A ~ 42= -Z)
1A|05 03 04|00/01|[GPS > GPS TX Mode > D-PRS > TX Format > Object] Send/read the Time Stamp setting (00=DHM, 01=HMS) Item
1A|05 03 05|See p. 19.|[GPS > GPS TX Mode > D-PRS > TX Format >] Send/read the Item Name setting (Up to 9 characters)
1A|05 03 06|00/01|[GPS > GPS TX Mode > D-PRS > TX Format >] Send/read the Data Type setting (00=Live Item, 01=Killed Item)
1A|05 03 07|See pp. 19 and 21.|[GPS > GPS TX Mode > D-PRS > TX Format >] Send/read the Symbol setting (2 characters)
1A|05 03 08|See p. 19.|[GPS > GPS TX Mode > D-PRS > TX Format >] Send/read the Comment setting (Up to 43 characters)
1A|05 03 09|See p. 21.|[GPS > GPS TX Mode > D-PRS > TX Format >] Send/read the Position setting
1A|05 03 10|00 ~ 02|[GPS > GPS TX Mode > D-PRS > TX Format >] Send/read the Data Extension setting (00=OFF, 01=Course/Speed, 02=Power/Height/Gain/Directivity)
1A|05 03 11|0000 ~ 0360|[GPS > GPS TX Mode > D-PRS > TX Format >] Send/read the Course setting (00 00 ~ 0360=0º ~ 360º)
1A|05 03 12|0000 ~ 1850|[GPS > GPS TX Mode > D-PRS > TX Format >] Send/read the Speed setting (0000=0km/h ~ 1850=1850km/h)
1A|05 03 13|00 ~ 09|[GPS > GPS TX Mode > D-PRS > TX Format >] Send/read the Power setting (00=0W, 01=1W, 02=4W, 03=9W, 04=16W, 05=25W, 06=36W, 07=49W, 08=64W, 09=81W)
1A|05 03 14|00 ~ 09|[GPS > GPS TX Mode > D-PRS > TX Format >] Send/read the Height setting (00=3m, 01=6m, 02=12m, 03=24m, 04=49m, 05=98m, 06=195m, 07=390m, 08=780m, 09=1561m)
1A|05 03 15|00 ~ 09|[GPS > GPS TX Mode > D-PRS > TX Format >] Send/read the Gain setting (00=0dB ~ 09=9dB)
1A|05 03 16|00 ~ 08|[GPS > GPS TX Mode > D-PRS > TX Format >] Send/read the Directivity setting (00=Omni, 01=45ºNE, 02=90ºE, 03=135ºSE, 04=180ºS, 05=225ºSW, 06=270ºW, 07=315ºNW, 08=360ºN)
1A|05 03 17|00 ~ 42|[GPS > GPS TX Mode > D-PRS > TX Format >] Send/read the SSID setting (00= - - -, 01=(- 0), 02= -1 ~ 16= -15, 17= -A ~ 42= -Z)
1A|05 03 18|See pp. 19 and 21.|[GPS > GPS TX Mode > D-PRS > TX Format > Weather] Send/read the Symbol setting (2 characters)
1A|05 03 19|00 ~ 42|[GPS > GPS TX Mode > D-PRS > TX Format > Weather] Send/read the SSID setting (00= - - -, 01=(- 0), 02= -1 ~ 16= -15, 17= -A ~ 42= -Z)
1A|05 03 20|See p. 19.|[GPS > GPS TX Mode > D-PRS > TX Format > Weather] Send/read the Comment setting (Up to 43 characters)
1A|05 03 21|00 ~ 02|[GPS > GPS TX Mode > D-PRS > TX Format > Weather] Send/read the Time Stamp setting (00=OFF, 01=DHM, 02=HMS)
1A|05 03 22|00/01|[GPS > GPS TX Mode > NMEA] GPS Sentence > Send/read the RMC setting (00=OFF, 01=ON)
1A|05 03 23|00/01|[GPS > GPS TX Mode > NMEA] GPS Sentence > Send/read the GGA setting (00=OFF, 01=ON)
1A|05 03 24|00/01|[GPS > GPS TX Mode > NMEA] GPS Sentence > Send/read the GLL setting (00=OFF, 01=ON)
1A|05 03 25|00/01|[GPS > GPS TX Mode > NMEA] GPS Sentence > Send/read the GSA setting (00=OFF, 01=ON)
1A|05 03 26|00/01|[GPS > GPS TX Mode > NMEA] GPS Sentence > Send/read the VTG setting (00=OFF, 01=ON)
1A|05 03 27|00/01|[GPS > GPS TX Mode > NMEA] GPS Sentence > Send/read the GSV setting (00=OFF, 01=ON)
1A|05 03 28|See p. 19.|[GPS > GPS TX Mode > NMEA] Send/read the GPS Message setting (Up to 20 characters)
1A|05 03 29|See p. 21.|[GPS > GPS Alarm] Send/read the Alarm Area (Group) setting
1A|05 03 30|00 ~ 02|[GPS > GPS Alarm] Send/read the Alarm Area (RX/ Memory) setting (00=Limited, 01=Extended, 02=Both)
1A|05 03 31|00 ~ 06|[GPS] Send/read the GPS Auto TX setting (00=OFF, 01=30sec, 02=1min, 03=3min, 04=5min, 05=10min, 06=30min)
1A|05 03 32|00 ~ 03|[DTMF > DTMF SET] Send/read the DTMF Speed setting (00=100ms, 01=200ms, 02=300ms, 03=500ms)
1A|05 03 33|0000 ~ 0255|[VIDEO > VIDEO SET] Send/read the AV-IN Video Input Level setting (0000=0% ~ 0255=100%)
1A|05 03 34|0000 ~ 0255|[VIDEO > VIDEO SET] Send/read the AV-OUT Video Output Level setting (0000=0% ~ 0255=100%)
1A|05 03 35|00 ~ 02|[VIDEO > VIDEO SET] Send/read the View Mode setting (00=Normal, 01=Full, 02=Zoom)
1A|05 03 36|0000 ~ 0255|[NB] Send/read the NB LEVEL setting (0000=0% ~ 0255=100%)
1A|05 03 37|00 ~ 09|[NB] Send/read the NB DEPTH setting (00=1 ~ 09=10)
1A|05 03 38|0000 ~ 0255|[NB] Send/read the NB WIDTH setting (0000=1 ~ 0255=100)
1A|05 03 39|00 ~ 20|[VOX] Send/read the VOX DELAY setting (00=0.0s ~ 20=2.0s in 0.1s steps)
1A|05 03 40|00 ~ 03|[VOX] Send/read the VOICE DELAY setting (00=OFF, 01=SHORT, 02=MID, 03=LONG)
1A|05 03 41|00/01|[TX PWR LIMIT] Send/read the TX PWR LIMIT (144M) function setting (00=OFF, 01=ON)
1A|05 03 42|0000 ~ 0255|[TX PWR LIMIT] Send/read the TX PWR LIMIT (144M) setting (0000=0 ~ 0255=100)
1A|05 03 43|00/01|[TX PWR LIMIT] Send/read the TX PWR LIMIT (430M) function setting (00=OFF, 01=ON)
1A|05 03 44|0000 ~ 0255|[TX PWR LIMIT] Send/read the TX PWR LIMIT (430M) setting (0000=0 ~ 0255=100)
1A|05 03 45|00/01|[TX PWR LIMIT] Send/read the TX PWR LIMIT (1200M) function setting (00=OFF, 01=ON)
1A|05 03 46|0000 ~ 0255|[TX PWR LIMIT] Send/read the TX PWR LIMIT (1200M) setting (0000=0 ~ 0255=100)
1A|05 03 47|00/01|[TX PWR LIMIT] Send/read the TX PWR LIMIT (2400M) function setting (00=OFF, 01=ON)
1A|05 03 48|0000 ~ 0255|[TX PWR LIMIT] Send/read the TX PWR LIMIT (2400M) setting (0000=0 ~ 0255=100)
1A|05 03 49|00/01|[TX PWR LIMIT] Send/read the TX PWR LIMIT (5600M) function setting (00=OFF, 01=ON)
1A|05 03 50|0000 ~ 0255|[TX PWR LIMIT] Send/read the TX PWR LIMIT (5600M) setting (0000=0 ~ 0255=100)
1A|05 03 51|00/01|[TX PWR LIMIT] Send/read the TX PWR LIMIT (10G) function setting (00=OFF, 01=ON)
1A|05 03 52|0000 ~ 0255|[TX PWR LIMIT] Send/read the TX PWR LIMIT (10G) setting (0000=0 ~ 0255=100)
1A|05 03 53|00/01|[CD] Send/read the Call Sign Display/ Name Display setting (00=Call Sign Display, 01=Name Display)
1A|05 03 54|00 ~ 02|[GPS Position] Send/read the Compass Direction setting (00=Heading Up, 01=North Up, 02=South Up)
";
    }
}
