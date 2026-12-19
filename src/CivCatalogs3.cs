using System;
using System.Collections.Generic;

namespace HamRadioLink
{
    // Catalogues CI-V relus dans les manuels des postes Icom (groupe ia3, 2026-12-02) : colonnes Cmd / Sub / Data / Description des tableaux « Command table » lus sur les pages des PDF
    // (extraction par position des mots, puis relecture visuelle). Format de ligne : commande|sous-commande|données|nom. IC-7200, 7600, 7700, 7800, 7850/7851, 9100, 7400, 746PRO, 756PRO/II/III, 718 :
    // manuel d'utilisation du poste (chapitre « Control command ») ; IC-746 et IC-756 : tableau du manuel (lu à l'œil) ; IC-706 / MKII / MKIIG et IC-703 : tableau du manuel IC-706MKIIG.
    public static class CivCatalogs3
    {
        const string T_ic7200 = @"
00||BCD 5 bytes frequency|Send frequency data. (for transceive operation)
01|00|none|Select LSB mode (for transceive operation)
01|01|none|Select USB mode (for transceive operation)
01|02|none|Select AM mode (for transceive operation)
01|03|none|Select CW mode (for transceive operation)
01|04|none|Select RTTY mode (for transceive operation)
01|07|none|Select CW-R mode (for transceive operation)
01|08|none|Select RTTY-R mode (for transceive operation)
02||none (read) -> 2x BCD 5 bytes with separator 2D|Read band edge frequencies
03||BCD 5 bytes frequency|Read operating frequency
04||mode byte + filter byte|Read operating mode
05||BCD 5 bytes frequency|Set operating frequency
06|00|none|Select LSB mode
06|01|none|Select USB mode
06|02|none|Select AM mode
06|03|none|Select CW mode
06|04|none|Select RTTY mode
06|07|none|Select CW-R mode
06|08|none|Select RTTY-R mode
07||none|Select VFO mode
07|00|none|Select VFO A
07|01|none|Select VFO B
07|A0|none|Equalize VFO A and VFO B
07|B0|none|Exchange VFO A and VFO B
09||none|Memory write
0A||none|Memory to VFO
0B||none|Memory clear
0E|00|none|Scan stop
0E|01|none|Programmed/memory scan start
0E|02|none|Programmed scan start
0E|22|none|Memory scan start
0E|D0|none|Set scan resume OFF
0E|D3|none|Set scan resume ON
0F|00|none|Turn the split function OFF
0F|01|none|Turn the split function ON
10|00|none|Select 10 Hz (or 1 Hz) tuning step
10|01|none|Select 100 Hz tuning step
10|02|none|Select 1 kHz tuning step
10|03|none|Select 5 kHz tuning step
10|04|none|Select 9 kHz tuning step
10|05|none|Select 10 kHz tuning step
11||00 to 20|Set/read attenuator. ( 0=OFF, 20=ON (20 dB))
13|00|00 to 02|Announce with voice synthesizer (00=all data, 01=frequency and S-meter, 02=receive mode)
14|01|0000 to 0255|[AF] level setting (0=max. CCW to 255=max. CW)
14|02|0000 to 0255|[RF] level setting (0=max. CCW to 255=11 o'clock)
14|03|0000 to 0255|[SQL] level setting (0=11 o'clock to 255=max. CW)
14|06|0000 to 0255|NR level setting (0=0% to 255=100%)
14|07|0000 to 0255|Inside [PBT] setting (0= max. CCW, 128=center, 255=max. CW)
14|08|0000 to 0255|Outside [PBT] setting (0= max. CCW, 128=center, 255=max. CW)
14|09|0000 to 0255|CW Pitch setting (0=300 Hz to 255=900 Hz (5 Hz steps))
14|0A|0000 to 0255|RF power setting (0=minimum to 255=100%)
14|0B|0000 to 0255|MIC gain setting (0=0% to 255=100%)
14|0C|0000 to 0255|Key speed level setting (0=6 wpm to 255=60 wpm)
14|0D|0000 to 0255|[MNF] setting (0=max. CCW, 128=center, 255=max. CW)
14|0E|0000 to 0255|COMP level setting (0=0 to 255=10)
14|0F|0000 to 0255|Break-IN delay setting (0=2.0 d to 255=13.0 d)
14|12|0000 to 0255|NB level setting (0=0% to 255=100%)
14|16|0000 to 0255|VOX gain setting (0=0% to 255=100%)
14|17|0000 to 0255|Anti VOX gain setting (0=0% to 255=100%)
15|01|1 byte 00/01|Read squelch condition
15|02|BCD 2 bytes 0000~0255|Read S-meter level
15|11|BCD 2 bytes 0000~0255|Read RF power meter
15|12|BCD 2 bytes 0000~0255|Read SWR meter
15|13|BCD 2 bytes 0000~0255|Read ALC meter
16|02|00/01|Preamp (0=OFF, 1=ON)
16|12|00 to 02|AGC selection (0=OFF, 1=Fast, 2=Slow.)
16|22|00/01|Noise blanker (0=OFF, 1=ON)
16|40|00/01|Noise reduction (0=OFF, 1=ON)
16|41|00/01|Auto notch (0=OFF, 1=ON)
16|44|00/01|Speech compressor (0=OFF, 1=ON)
16|46|00/01|VOX function (0=OFF, 1=ON)
16|47|00 to 02|Break-IN function (0=OFF, 1=semi BK-IN, 2=full BK-IN)
16|48|00/01|Manual notch (0=OFF, 1=ON)
16|4F|00/01|Twin peak filter (0=OFF, 1=ON)
16|50|00/01|Dial lock function (0=OFF, 1=ON)
19|00|none|Read the transceiver ID
1A|00||Set/read memory contents An additional code, 0001−0201 (0200=P1, 0201=P2), must be added to specify the memory channel.
1A|01||Set/read band stacking register contents (see p. 91 for details)
1A|02|00 to 39|Set/read the selected filter width ( SSB, CW, RTTY: 0=50 Hz to 40/31=3600/2700 Hz; AM: 0=200 Hz to 39=8 kHz)
1A|03 01|0000 to 0255|Set/read RF power setting (0=minimum to 255=100%)
1A|03 02|0000 to 0255|Set/read MIC gain setting (0=0% to 255=100%)
1A|03 03|0000 to 0255|Set/read Key speed level setting (0=6 wpm to 255=60 wpm)
1A|03 04|0000 to 0120|Set/read CW Pitch setting (0=300 Hz to 120=900 Hz; 5 Hz steps)
1A|03 05|0000 to 0255|Set/read CW side tone setting (0=0% to 255=100%)
1A|03 06|00/01|Set/read CW side tone level limit (0=OFF, 1=ON)
1A|03 07|00/01|Set/read Twin peak filter (0=OFF, 1=ON)
1A|03 08|00 to 02|Set/read RTTY mark frequency (0=1275 Hz, 1=1615 Hz, 2=2125 Hz)
1A|03 09|00 to 03|Set/read RTTY shift width ( 0=170 Hz, 1=200 Hz, 2=425 Hz, 3=850 Hz)
1A|03 10|00/01|Set/read RTTY keying polarity (0=Normal, 1=Reverse)
1A|03 11|00 to 02|Set/read LCD brightness (0=OFF, 1=Dark, 2=Bright)
1A|03 12|00/01|Set/read confirmation beep (0=OFF, 1=ON)
1A|03 13|00/01|Set/read band edge beep (0=OFF, 1=ON)
1A|03 14|0000 to 0255|Set/read beep gain (0=0% to 255=100%)
1A|03 15|00/01|Set/read beep gain limit (0=OFF, 1=ON)
1A|03 16|00 to 02|Set/read [RF/SQL] control set (0=Auto, 1=SQL, 2=RF+SQL)
1A|03 17|00/01|Set/read meter peak hold (0=OFF, 1=ON)
1A|03 18|00/01|Set/read quick split set (0=OFF, 1=ON)
1A|03 19|00/01|Set/read split lock set (0=OFF, 1=ON)
1A|03 20|00/01|Set/read transmit frequency monitor with [RIT] key set (0=OFF, 1=ON)
1A|03 21|00/01|Set/read tuner auto start set (0=OFF, 1=ON)
1A|03 22|00/01|Set/read PTT tune start set (0=OFF, 1=ON)
1A|03 23|00 to 03|Set/read MOD input connector during DATA OFF ( 0=MIC, 1=ACC, 2=MIC+ACC, 3=USB)
1A|03 24|00 to 03|Set/read MOD input connector during DATA ON ( 0=MIC, 1=ACC, 2=MIC+ACC, 3=USB)
1A|03 25|0000 to 0255|Set/read MOD input gain from USB (0=0% to 255=100%)
1A|03 26|0000 to 0255|Set/read speech level (0=0% to 255=100%)
1A|03 27|00/01|Set/read speech language (0=English, 1=Japanese)
1A|03 28|00/01|Set/read speech speed (0=Slow, 1=Fast)
1A|03 29|00/01|Set/read S-level speech (0=OFF, 1=ON)
1A|03 30|00/01|Set/read speech capability with [MODE] key operation (0=OFF, 1=ON)
1A|03 31|00/01|Set/read scan speed set (0=Slow, 1=Fast)
1A|03 32|00/01|Set/read scan resume set (0=OFF, 1=ON)
1A|03 33|00 to 02|Set/read main dial auto TS (0=OFF, 1=Low, 2=High)
1A|03 34|00/01|Set/read 1/4 dial speed set (0=OFF, 1=ON)
1A|03 35|00/01|Set/read mic. UP/DOWN speed (0=Low, 1=High)
1A|03 36|00/01|Set/read SSB/CW synchronous tuning function (0=OFF, 1=ON)
1A|03 37|00/01|Set/read CW carrier point set (0=LSB, 1=USB)
1A|03 38|00 to 02|Set/read break-in set (0=OFF, 1=semi BK-IN, 2=full BK-IN)
1A|03 39|0000 to 0130|Set/read break-in delay time set (20=2.0 d to 130=13.0 d)
1A|03 40|28 to 45|Set/read CW keyer dot/dash ratio (28=1:1:2.8 to 45=1:1:4.5)
1A|03 41|00/01|Set/read CW paddle polarity (0=Normal, 1=Reverse)
1A|03 42|00 to 02|Set/read CW keyer type ( 0=Straight, 1=Bug-key, 2=ELEC Key)
1A|03 43|00/01|Set/read MIC UP/DOWN keyer (HM-36) set (0=OFF, 1=ON)
1A|03 44|00/01|Set/read SSB mode selectability ( 0=OFF: inhibition, 1=ON: selectable)
1A|03 45|00/01|Set/read CW mode selectability ( 0=OFF: inhibition, 1=ON: selectable)
1A|03 46|00/01|Set/read RTTY mode selectability ( 0=OFF: inhibition, 1=ON: selectable)
1A|03 47|00/01|Set/read AM mode selectability ( 0=OFF: inhibition, 1=ON: selectable)
1A|03 48|00/01|Set/read CI-V transceive set (0=OFF, 1=ON)
1A|03 49|0000 to 0255|Set/read reference frequency set (0=0% to 255=100%)
1A|03 50|0000 to 0255|Set/read noise blanker level set (0=0% to 255=100%)
1A|03 51|0000 to 0255|Set/read noise blanker width set (0=0% to 255=100%)
1A|03 52|00 to 15|Set/read NR level set (0=0 to 15=15)
1A|03 53|0000 to 0255|Set/read VOX gain set (0=0% to 255=100%)
1A|03 54|0000 to 0255|Set/read Anti-VOX gain set (0=0%, 255=100%)
1A|03 55|00 to 20|Set/read VOX delay set (0=0.0 sec. to 20=2.0 sec.)
1A|03 56|00 to 10|Set/read speech compressor level (0=0 to 10=10)
1A|04||Send/read DATA mode with filter set (see next page for detail)
1A|05|00/01|Set/read DSP filter shape (0=Sharp, 1=Soft)
1A|06|00 to 02|Set/read manual notch width (0=Wide, 1=Mid., 2=Nar.)
1C|00|00/01|Set/read the transceiver's condition (0=Rx, 1=Tx)
1C|01|00 to 02|Set/read antenna tuner condition ( 0=OFF, 1=ON, 2=Start tuning or while tuning)
";
        const string T_ic7600 = @"
00||see p. 166|Send frequency data for transceive
01||see p. 166|Operating mode selection for transceive
02||see p. 168|Read band edge frequencies
03||see p. 166|Read operating frequency
04||see p. 166|Read operating mode
05||see p. 166|Set operating frequency
06||see p. 166|Operating mode selection
07||none|Select VFO mode
07|B0|none|Exchange main and sub bands
07|B1|none|Equalize main and sub bands
07|C0|none|Turn the dualwatch OFF
07|C1|none|Turn the dualwatch ON
07|C2|00/01|Send/read the dualwatch (00=OFF, 01=ON)
07|D0|none|Select main band
07|D1|none|Select sub band
07|D2|00/01|Send/read band selection (00=Main, 01=Sub)
08||0001 to 0099/0100/0101|Select (0001 to 0099=memory channel (0001=M-CH01, 0099=M-CH99), 0100=program scan edge channel P1, 0101=program scan edge channel P2)
09||none|Memory write
0A||none|Memory to VFO
0B||none|Memory clear
0E|00|none|Scan stop
0E|01|none|Programmed/memory scan start
0E|02|none|Programmed scan start
0E|03|none|:F scan start
0E|12|none|Fine programmed scan start
0E|13|none|Fine :F scan start
0E|22|none|Memory scan start
0E|23|none|Select memory scan start
0E|A1|none|Select :F scan span ±5 kHz
0E|A2|none|Select :F scan span ±10 kHz
0E|A3|none|Select :F scan span ±20 kHz
0E|A4|none|Select :F scan span ±50 kHz
0E|A5|none|Select :F scan span ±100 kHz
0E|A6|none|Select :F scan span ±500 kHz
0E|A7|none|Select :F scan span ±1 MHz
0E|B0|none|Set as non-select channel
0E|B1|01 to 03|Set as select channel (01=“★1”, 02=“★2”, 03=“★3”)
0E|B2|00 to 03|Set for select memory scan (00=“ALL”, 01=“★1”, 02=“★2”, 03=“★3”)
0E|D0|none|Set scan resume OFF
0E|D3|none|Set scan resume ON
0F||00/01|Read Split setting (00=OFF, 01=ON)
10||00 to 08|Send/read tuning step (00=10 Hz (1 Hz), 01=100 Hz, 02=1 kHz, 03=5 kHz, 04=9 kHz, 05=10 kHz, 06=12.5 kHz, 07=20 kHz, 08=25 kHz)
11||00 to 18|Send/read (00=attenuator OFF, 06=6 dB attenuator, 12=12 dB attenuator, 18=18 dB attenuator)
12||0000/0001/0100/0101|Send/read (0000=ANT1 selection (RX ANT OFF), 0001=ANT1 selection (RX ANT ON), 0100=ANT2 selection (RX ANT OFF), 0101=ANT2 selection (RX ANT ON))
13|00|none|Announce all data with voice synthesizer
13|01|none|Announce frequency and S-meter level with voice synthesizer
13|02|none|Announce receive mode with voice synthesizer
14|01|0000 to 0255|Send/read [AF] level (0000=max. CCW, 0255=max. CW)
14|02|0000 to 0255|Send/read [RF] level (0000=max. CCW, 0255=11 o'clock)
14|03|0000 to 0255|Send/read [SQL] level (0000=11 o'clock, 0255=max. CW)
14|06|0000 to 0255|Send/read [NR] level (0000=0%, 0255=100%)
14|07|0000 to 0255|Send/read inner [TWIN PBT] position (0000=max. CCW, 0128=center, 0255=max. CW)
14|08|0000 to 0255|Send/read outer [TWIN PBT] position (0000=max. CCW, 0128=center, 0255=max. CW)
14|09|0000 to 0255|Send/read CW pitch ( 0000=300 Hz, 0128=600 Hz, 0255=900 Hz; 5 Hz steps)
14|0A|0000 to 0255|Send/read [RF POWER] level (0000=max. CCW, 0255=max. CW)
14|0B|0000 to 0255|Send/read [MIC GAIN] level (0000=max. CCW, 0255=max. CW)
14|0C|0000 to 0255|Send/read [KEY SPEED] level (0000=max. CCW, 0255=max. CW)
14|0D|0000 to 0255|Send/read [NOTCH] position (0000=max. CCW, 0128=center, 0255=max. CW)
14|0E|0000 to 0255|Send/read COMP level (0000=0, 0255=10)
14|0F|0000 to 0255|Send/read [BK-IN DELAY] position (0000=max. CCW, 0255=max. CW)
14|10|0000 to 0255|Send/read [BAL] position (0000=max. CCW, 0128=center, 0255=max. CW)
14|12|0000 to 0255|Send/read NB level (0000=0%, 0255=100%)
14|14|0000 to 0255|Send/read DRIVE gain (0000=0%, 0255=100%)
14|15|0000 to 0255|Send/read Monitor gain (0000=0%, 0255=100%)
14|16|0000 to 0255|Send/read VOX gain (0000=0%, 0255=100%)
14|17|0000 to 0255|Send/read Anti VOX gain (0000=0%, 0255=100%)
14|19|0000 to 0255|Send/read BRIGHT level (0000=0%, 0255=100%)
15|01|00/01|Read squelch condition (squelch (00=close), (01=open))
15|02|0000 to 0255|Read S-meter level (0000=S0, 0120=S9, 0241=S9+60 dB)
15|05|00/01|Read various squelch (tone squelch, and so on) status (00=squelch close, 01=squelch open)
15|11|0000 to 0255|Read RF power meter (0000=0%, 0143=50%, 0213=100%)
15|12|0000 to 0255|Read SWR meter ( 0000=SWR1.0, 0048=SWR1.5, 0080=SWR2.0)
15|13|0000 to 0255|Read ALC meter (0000=0, 0120=Max.)
15|14|0000 to 0255|Read COMP meter (0000=0 dB, 0130=15 dB, 0241=30 dB)
15|15|0000 to 0255|Read VD meter (0152=10 V, 0181=13 V, 0212=16 V)
15|16|0000 to 0255|Read ID meter (0000=0 A, 0097=10 A, 0241=25 A)
16|02|00 to 02|Preamp (00=OFF, 01=1 ON, 02=2 ON)
16|12|00 to 02|AGC selection (00=FAST, 01=MID, 02=SLOW)
16|22|00/01|Noise blanker (00=OFF, 01=ON)
16|32|00 to 03|Audio peak filter (00=OFF, 01=WIDE ON (320 Hz is selected when SHARP APF is se, 02=MID ON (160 Hz is selected when SHARP APF is se, 03=NAR ON (80 Hz is selected when SHARP APF is set))
16|40|00/01|Noise reduction (00=OFF, 01=ON)
16|41|00/01|Auto notch function (00=OFF, 01=ON)
16|42|00/01|Repeater tone (00=OFF, 01=ON)
16|43|00/01|Tone squelch (00=OFF, 01=ON)
16|44|00/01|Speech compressor (00=OFF, 01=ON)
16|45|00/01|Monitor function (00=OFF, 01=ON)
16|46|00/01|VOX function (00=OFF, 01=ON)
16|47|00 to 02|BK-IN function OFF, (01=Semi BK-IN function ON, 02=Full BK-IN function ON)
16|48|00/01|Manual notch function (00=OFF, 01=ON)
16|4F|00/01|Twin peak filter (00=OFF, 01=ON)
16|50|00/01|Dial lock function (00=OFF, 01=ON)
16|55|00 to 02|kHz roofing filter selection (00=15, 01=6, 02=3)
16|56|00/01|selection for DSP filter type (00=SHARP, 01=SOFT)
16|57|00 to 02|selection for manual notch width (00=WIDE, 01=MID, 02=NAR)
16|58|00 to 02|selection for SSB transmit bandwidth (00=WIDE, 01=MID, 02=NAR)
17||see p. 167|Send CW messages
18|00|none|Turn OFF the transceiver
18|01|none|Turn ON the transceiver
19|00|none|Read the transceiver ID
1A|00|see p. 169|Send/read memory contents
1A|01|see p. 166|Send/read band stacking register contents
1A|02|see p. 166|Send/read memory keyer contents
1A|03|00 to 49|Send/read the selected filter width ( SSB, CW, PSK: 00=50 Hz, 40=3600 Hz; RTTY: 00=50 Hz, 31=2700 Hz; AM: 00=200 Hz, 49=10 kHz)
1A|04|00 to 13|Send/read the selected AGC time constant ( 00=OFF, 01=0.1/0.3 seconds, 13=6.0/8.0 seconds)
1A|05 00 01|see p. 168|Send/read SSB RX HPF/LPF
1A|05 00 02|00 to 10|Send/read SSB RX Tone (Bass) level (00=–5, 10=+5)
1A|05 00 03|00 to 10|Send/read SSB RX Tone (Treble) level (00=–5, 10=+5)
1A|05 00 04|see p. 168|Send/read AM RX HPF/LPF
1A|05 00 05|00 to 10|Send/read AM RX tone (Bass) level (00=–5, 10=+5)
1A|05 00 06|00 to 10|Send/read AM RX Tone (Treble) level (00=–5, 10=+5)
1A|05 00 07|see p. 168|Send/read FM RX HPF/LPF
1A|05 00 08|00 to 10|Send/read FM RX tone (Bass) level (00=–5, 10=+5)
1A|05 00 09|00 to 10|Send/read FM RX Tone (Treble) level (00=–5, 10=+5)
1A|05 00 10|see p. 168|Send/read CW RX HPF/LPF
1A|05 00 11|see p. 168|Send/read RTTY RX HPF/LPF
1A|05 00 12|see p. 168|Send/read PSK RX HPF/LPF
1A|05 00 13|00 to 10|Send/read SSB TX Tone (Bass) level (00=–5, 10=+5)
1A|05 00 14|00 to 10|Send/read SSB TX Tone (Treble) level (00=–5, 10=+5)
1A|05 00 15|00 to 10|Send/read AM TX Tone (Bass) level (00=–5, 10=+5)
1A|05 00 16|00 to 10|Send/read AM TX Tone (Treble) level (00=–5, 10=+5)
1A|05 00 17|00 to 10|Send/read FM TX Tone (Bass) level (00=–5, 10=+5)
1A|05 00 18|00 to 10|Send/read FM TX Tone (Treble) level (00=–5, 10=+5)
1A|05 00 19|see p. 168|Send/read SSB TX bandwidth for WIDE
1A|05 00 20|see p. 168|Send/read SSB TX bandwidth for MID.
1A|05 00 21|see p. 168|Send/read SSB TX bandwidth for NARROW
1A|05 00 22|0000 to 0255|Send/read DRIVE gain (0000=0%, 0255=100%)
1A|05 00 23|0000 to 0255|Send/read speech level (0000=0%, 0255=100%)
1A|05 00 24|0000 to 0255|Send/read CW sidetone level (0000=0%, 0255=100%)
1A|05 00 25|00/01|CW sidetone level limit (00=OFF, 01=ON)
1A|05 00 26|0000 to 0255|Send/read beep level (0000=0%, 0255=100%)
1A|05 00 27|00/01|Beep level limit (00=OFF, 01=ON)
1A|05 00 28|00/01|Squelch mute effect for audio output from USB-B connector (00=OFF (squelch is fixed open), 01=ON)
1A|05 00 29|0000 to 0255|Send/read modulation level for audio input to USB-B connector (0000=0%, 0255=100%)
1A|05 00 30|00 to 03|selection for MOD input connector during DATA OFF (00=[MIC], 01=[ACC], 02=Both [MIC] and [ACC], 03=[USB])
1A|05 00 31|00 to 03|selection for MOD input connector during DATA1 (00=[MIC], 01=[ACC], 02=Both [MIC] and [ACC], 03=[USB])
1A|05 00 32|00 to 03|selection for MOD input connector during DATA2 (00=[MIC], 01=[ACC], 02=Both [MIC] and [ACC], 03=[USB])
1A|05 00 33|00 to 03|selection for MOD input connector during DATA3 (00=[MIC], 01=[ACC], 02=Both [MIC] and [ACC], 03=[USB])
1A|05 00 34|00/01|selection for SEND relay type (00=Reed, 01=MOS-FET)
1A|05 00 35|00 to 07|Auto selection for external meter output, (01=S (receiving signal strength) selection for external meter output, 02=Po (RF power) selection for external meter selection, 03=SWR selection for external meter output, 04=ALC selection for external meter output, 05=COMP selection for external meter output, 06=Vd selection for external meter output, 07=Id selection for external meter output)
1A|05 00 36|0000 to 0255|Send/read external meter output level (see page 133)
1A|05 00 37|0000 to 0255|Send/read reference frequency (0000=0%, 0255=100%)
1A|05 00 38|0000 to 0255|Send/read LCD backlight brightness level (0000=0% (dark), 0255=100% (bright))
1A|05 00 39|0000 to 0255|Send/read key backlight brightness level (0000=1 (dark), 0255=100 (bright))
1A|05 00 40|00/01|Display type selection (00=A, 01=B)
1A|05 00 41|00 to 02|font selection (00=Basic, 01=Italic, 02=Round)
1A|05 00 42|00 to 02|selection for meter response (00=SLOW, 01=MID, 02=FAST)
1A|05 00 43|00 to 02|meter selection for normal screen indication (00=Standard, 01=Edgewise, 02=Bar)
1A|05 00 44|00/01|meter selection for wide screen indication (00=Edgewise, 01=Bar)
1A|05 00 45|00/01|Meter peak hold function for Bar meter (00=OFF, 01=ON)
1A|05 00 46|00/01|Memory name indication (00=OFF, 01=ON)
1A|05 00 47|00/01|Audio peak filter width pop-up indication (00=OFF, 01=ON)
1A|05 00 48|00/01|Manual notch filter width pop-up indication (00=OFF, 01=ON)
1A|05 00 49|00 to 03|Screen saver OFF, (01=15 minutes selection for screen saver, 02=30 minutes selection for screen saver, 03=60 minutes selection for screen saver)
1A|05 00 50|00 to 02|selection for screen saver type (00=Bound, 01=Round, 02=Twist)
1A|05 00 51|00/01|Opening screen indication (00=OFF, 01=ON)
1A|05 00 52|see p. 167|Send/read opening screen contents.
1A|05 00 53|20000101|Send/read date, to (20991231=( 20000101=1st Jan. 2000, 20991231=31st Dec. 2099))
1A|05 00 54|0000 to 2359|Send/read time (0000=00:00, 2359=23:59)
1A|05 00 55|00/01|Clock 2 (00=OFF, 01=ON)
1A|05 00 56|see p. 166|Send/read offset time for clock 2
1A|05 00 57|see p. 167|Send/read clock 2 name (Up to 3 characters)
1A|05 00 58|00/01|Calibration marker (00=OFF, 01=ON)
1A|05 00 59|00/01|Confirmation beep (00=OFF, 01=ON)
1A|05 00 60|00 to 03|Band edge beep (00=OFF, 01=ON (Beep sounds with a default amateur band), 02=with user setting ON, 03=with user setting/TX limit ON)
1A|05 00 61|0050 to 0200|Send/read beep audio frequency (0050=500 Hz, 0200=2000 Hz)
1A|05 00 62|00 to 02|selection for [RF/SQL] (00=Auto, 01=SQL, 02=RF+SQL)
1A|05 00 63|00/01|Quick dualwatch (00=OFF, 01=ON)
1A|05 00 64|00/01|Quick split function (00=OFF, 01=ON)
1A|05 00 65|see p. 167|FM split offset frequency setting for HF
1A|05 00 66|see p. 167|FM split offset frequency setting for 50 MHz
1A|05 00 67|00/01|Split lock function (00=OFF, 01=ON)
1A|05 00 68|00/01|Tuner auto start (00=OFF, 01=ON)
1A|05 00 69|00/01|PTT tune (00=OFF, 01=ON)
1A|05 00 70|00 to 02|Antenna selection OFF, (01=Manual antenna selection, 02=Auto antenna selection)
1A|05 00 71|00/01|Transverter (00=functions automatically, 01=function ON)
1A|05 00 72|see p. 167|Transverter offset frequency
1A|05 00 73|00 to 02|Hz selection for RTTY mark frequency (00=1275, 01=1615, 02=2125)
1A|05 00 74|00 to 02|Hz selection for RTTY shift width (00=170, 01=200, 02=425)
1A|05 00 75|00/01|RTTY keying with polarity (00=normal, 01=reverse)
1A|05 00 76|00 to 02|Hz selection for PSK tone frequency (00=1000, 01=1500, 02=2000)
1A|05 00 77|00/01|selection for voice synthesizer speech language (00=English, 01=Japanese)
1A|05 00 78|00/01|Speech speed (00=slow, 01=fast)
1A|05 00 79|00/01|S-meter (00=level announcement OFF, 01=announcement ON 12)
1A|05 00 80|00/01|Operating mode announcement (after pushing mode switch) (00=OFF, 01=ON)
1A|05 00 81|00/01|[SPEECH/LOCK] key function setting ( Push (00=momentariliy=SPEECH, Hold down=LOCK), (01=momentariliy=LOCK, Hold down=SPEECH))
1A|05 00 82|00/01|Number of memo pad channels (00=5, 01=10)
1A|05 00 83|00 to 02|Auto TS for main dial (00=OFF, 01=ON with LOW, 02=ON with HIGH)
1A|05 00 84|00/01|selection for microphone Up/Down speed (00=LOW, 01=HIGH)
1A|05 00 85|00/01|Quick RIT/:TX clear (00=OFF, 01=ON)
1A|05 00 86|00 to 02|notch selection for SSB operation (00=Auto, 01=Manual, 02=Auto/Manual)
1A|05 00 87|00 to 02|notch selection for AM operation (00=Auto, 01=Manual, 02=Auto/Manual)
1A|05 00 88|00/01|SSB/CW synchronous tuning function (00=OFF, 01=ON 162)
1A|05 00 89|00/01|selection for CW normal side set (00=LSB, 01=USB)
1A|05 00 90|00/01|selection for APF type (00=SHARP, 01=SOFT)
1A|05 00 91|00/01|Voice memory transmission keypad (00=OFF with external, 01=ON with externa)
1A|05 00 92|00/01|Memory keyer transmission keypad (00=OFF with external, 01=ON with externa)
1A|05 00 93|00/01|RTTY memory transmission keypad (00=OFF with external, 01=ON with externa)
1A|05 00 94|00/01|PSK memory transmission keypad (00=OFF with externa, 01=ON with external)
1A|05 00 95|00/01|Voice memory transmission on the keyboard (00=OFF with [F1]–[F4], 01=ON with [F1]– [F4])
1A|05 00 96|00/01|Memory keyer transmission on the keyboard (00=OFF with [F1]–[F4], 01=ON with [F1]– [F4])
1A|05 00 97|00/01|CI-V transceive (00=OFF, 01=ON)
1A|05 00 98|00/01|selection for [USB-B] usage (00=CI-V, 01=Decode)
1A|05 00 99|00 to 04|bps selection for decode speed (00=300, 01=1200, 02=4800, 03=9600, 04=19200)
1A|05 01 00|00 to 10|keyboard selection (00=English, 01=Japanese, 02=United Kingdom, 03=French, 04=French (Canadian), 05=German, 06=Portuguese, 07=Portuguese (Brazilian), 08=Spanish, 09=Spanish (Latin American), 10=Italian)
1A|05 01 01|0010 to 0100|Send/read keyboard repeat delay ( 0010=100 milliseconds, 0100=1000 milliseconds 50 millisecond steps)
1A|05 01 02|00 to 31|Send/read keyboard repeat speed (00=2.0 cps, 31=30.0 cps)
1A|05 01 03|00/01|Scope indication during TX (00=OFF, 01=ON)
1A|05 01 04|00/01|Scope max. hold function (00=OFF, 01=ON)
1A|05 01 05|00 to 02|scope center frequency (center mode only) (00=Filter center selection for, 01=Carrier point center selection for, 02=Carrier point center (Abs. Freq.) selection fo)
1A|05 01 06|see p. 167|Send/read waveform color for receiving signal
1A|05 01 07|see p. 167|Send/read waveform color for max. hold
1A|05 01 08|00 to 02|selection for scope sweep speed in ±2.5 kHz span (00=SLOW, 01=MID, 02=FAST)
1A|05 01 09|00 to 02|selection for scope sweep speed in ±5 kHz span (00=SLOW, 01=MID, 02=FAST)
1A|05 01 10|00 to 02|selection for scope sweep speed in ±10 kHz span (00=SLOW, 01=MID, 02=FAST)
1A|05 01 11|00 to 02|selection for scope sweep speed in ±25 kHz span (00=SLOW, 01=MID, 02=FAST)
1A|05 01 12|00 to 02|selection for scope sweep speed in ±50 kHz span (00=SLOW, 01=MID, 02=FAST)
1A|05 01 13|00 to 02|selection for scope sweep speed in ±100 kHz span (00=SLOW, 01=MID, 02=FAST)
1A|05 01 14|00 to 02|selection for scope sweep speed in ±250 kHz span (00=SLOW, 01=MID, 02=FAST)
1A|05 01 15|see p. 167|Scope edge frequencies for 0.03 to 1.60 MHz band
1A|05 01 16|see p. 167|Scope edge frequencies for 1.60 MHz to 2.00 MHz band
1A|05 01 17|see p. 167|Scope edge frequencies for 2.00 MHz to 6.00 MHz band
1A|05 01 18|see p. 167|Scope edge frequencies for 6.00 MHz to 8.00 MHz band
1A|05 01 19|see p. 167|Scope edge frequencies for 8.00 MHz to 11.00 MHz band
1A|05 01 20|see p. 167|Scope edge frequencies for 11.00 MHz to 15.00 MHz band
1A|05 01 21|see p. 167|Scope edge frequencies for 15.00 MHz to 20.00 MHz band
1A|05 01 22|see p. 167|Scope edge frequencies for 20.00 MHz to 22.00 MHz band
1A|05 01 23|see p. 167|Scope edge frequencies for 22.00 MHz to 26.00 MHz band
1A|05 01 24|see p. 167|Scope edge frequencies for 26.00 MHz to 30.00 MHz band
1A|05 01 25|see p. 167|Scope edge frequencies for 30.00 MHz to 45.00 MHz band
1A|05 01 26|see p. 167|Scope edge frequencies for 45.00 MHz to 60.00 MHz band
1A|05 01 27|00/01|Auto monitor function during voice memory transmission (00=OFF, 01=ON)
1A|05 01 28|03 to 10|Send/read voice memory short play time (03=3 seconds, 10=10 seconds)
1A|05 01 29|05 to 15|Send/read voice memory normal record time (05=5 seconds, 15=15 seconds)
1A|05 01 30|00 to 04|selection for contest number style (00=Normal, 01=“190→ANO”, 02=“190→ANT”, 03=“90→NO”, 04=“90→NT”)
1A|05 01 31|01 to 04|selection for count up trigger channel (01=M1, 02=M2, 03=M3, 04=M4)
1A|05 01 32|0001 to 9999|Send/read present number (0001=1, 9999=9999)
1A|05 01 33|01 to 60|Send/read CW keyer repeat time (01=1 second, 60=60 seconds)
1A|05 01 34|28 to 45|Send/read CW keyer dot/dash ratio (28=1:1:2.8, 45=1:1:4.5)
1A|05 01 35|00 to 04|milliseconds selection for rise time of the transmitted CW envelope (00=2, 01=4, 02=6, 03=8, 04=10)
1A|05 01 36|00/01|selection for paddle polarity (00=Normal, 01=Reverse)
1A|05 01 37|00 to 02|selection for keyer type (00=Straight, 01=BUG-KEY, 02=ELEC-KEY)
1A|05 01 38|00/01|Mic. up/down keyer function (00=OFF, 01=ON)
1A|05 01 39|00 to 03|RTTY decoder FFT scope averaging function OFF, (01=Number 2 selection for RTTY decoder FFT scope averaging function, 02=Number 3 selection for RTTY decoder FFT scope averaging function, 03=Number 4 selection for RTTY decoder FFT scope averaging function)
1A|05 01 40|see p. 167|Set/read FFT scope waveform color set for RTTY decoder
1A|05 01 41|00/01|RTTY decode USOS function (00=OFF, 01=ON)
1A|05 01 42|00/01|selection for RTTY decode new line code (00=“CR,LF,CR+LF”, 01=“CR+LF”)
1A|05 01 43|00 to 02|selection for RTTY diddle (00=OFF, 01=BLANK, 02=LTRS)
1A|05 01 44|00/01|RTTY encode USOS function (00=OFF, 01=ON)
1A|05 01 45|00/01|RTTY auto CR+LF by keyboard’s [F12] (00=OFF, 01=ON)
1A|05 01 46|00/01|RTTY time stamp (00=OFF, 01=ON)
1A|05 01 47|00/01|selection for RTTY time stamp (00=Local time, 01=Clock2)
1A|05 01 48|00/01|Frequency stamp for RTTY time stamp (00=OFF, 01=ON)
1A|05 01 49|see p. 167|Send/read received text font color for RTTY decoder
1A|05 01 50|see p. 167|Send/read transmitted text font color (RTTY)
1A|05 01 51|see p. 167|Send/read time stamp text font color (RTTY)
1A|05 01 52|see p. 167|Send/read text font color in TX buffer (RTTY)
1A|05 01 53|00 to 03|PSK decoder FFT scope averaging function OFF, (01=Number 2 selection for PSK decoder FFT scope averaging function, 02=Number 3 selection for PSK decoder FFT scope averaging function, 03=Number 4 selection for PSK decoder FFT scope averaging function)
1A|05 01 54|see p. 167|Set/read FFT scope waveform color set for PSK decoder
1A|05 01 55|00/01|Hz selection for PSK AFC function tuning range (00=±8, 01=±15)
1A|05 01 56|00/01|PSK time stamp (00=OFF, 01=ON)
1A|05 01 57|00/01|selection for PSK time stamp (00=Local time, 01=Clock2)
1A|05 01 58|00/01|Frequency stamp for PSK time stamp (00=OFF, 01=ON)
1A|05 01 59|see p. 167|Send/read received text font color for PSK decoder
1A|05 01 60|see p. 167|Send/read transmitted text font color (PSK)
1A|05 01 61|see p. 167|Send/read time stamp text font color (PSK)
1A|05 01 62|see p. 167|Send/read text font color in TX buffer (PSK)
1A|05 01 63|00/01|scan speed selection (00=LOW, 01=HIGH)
1A|05 01 64|00/01|Scan resume (00=OFF, 01=ON)
1A|05 01 65|0000 to 0255|Send/read VOX gain (0000=0%, 0255=100%)
1A|05 01 66|0000 to 0255|Send/read ANTI-VOX gain (0000=0%, 0255=100%)
1A|05 01 67|00 to 20|Send/read VOX delay time (00=0.0 sec, 20=2.0 sec)
1A|05 01 68|00 to 03|VOX voice delay function OFF, (01=Short selection for VOX voice delay, 02=Mid selection for VOX voice delay, 03=Long selection for VOX voice delay)
1A|05 01 69|0000 to 0255|Send/read NB level (0000=0%, 0255=100%)
1A|05 01 70|00 to 09|Send/read NB depth (00=1, 09=10)
1A|05 01 71|0000 to 0255|Send/read NB width (0000=1, 0255=100)
1A|05 01 72|0000 to 0255|Send/read MONITOR gain (0000=0%, 0255=100%)
1A|05 01 73|00 to 05|Send/read time-out timer ( 00=OFF, 01=3 min, 02=5 min, 03=10 min, 04=20 min, 05=30 min)
1A|05 01 74|00 to 06|Send/read audio output level at APF ON (00=0 dB, 06=+6 dB)
1A|05 01 75|00 to 05|Send/read the TX Delay setting (HF) ( 00=OFF, 01=10 ms, 02=15 ms, 03=20 ms, 04=25 ms, 05=30 ms)
1A|05 01 76|00 to 05|Send/read the TX Delay setting (50 M) ( 00=OFF, 01=10 ms, 02=15 ms, 03=20 ms, 04=25 ms, 05=30 ms)
1A|05 01 77|00/01|Send/read the Shutdown function is (00=Shutdown, 01=Standby/Shutdown 12)
1A|05 01 78|00/01|Send/read command to to output the antenna controller status (frequency and so on) from [REMOTE]. (00=disable, 01=enable)
1A|05 01 79|00/01|Send/read the spectrum display type is (00=Fill, 01=Fill+Line)
1A|05 01 80|see p. 167|Send/read spectrum line color
1A|05 01 81|00/01|Send/read waterfall set for spectrum scope (00=OFF, 01=ON)
1A|05 01 82|00 to 06|Send/read peak color level set for waterfall of the spectrum scope ( 00=Grid 1, 01=Grid 2, 02=Grid 3, 03=Grid 4, 04=Grid 5, 05=Grid 6, 06=Grid 7)
1A|06|see p. 167|Send/read DATA mode with filter set
1A|07|00 to 02|selection for SSB transmit bandwidth (00=WIDE, 01=MID, 02=NAR)
1A|08|00/01|selection for DSP filter type (00=SHARP, 01=SOFT)
1A|09|00 to 02|kHz roofing filter selection (00=3, 01=6, 02=15)
1A|0A|00 to 02|selection for manual notch width (00=WIDE, 01=MID, 02=NAR)
1B|00|see p. 168|Send/read repeater tone frequency
1B|01|see p. 168|Send/read tone squelch frequency 164
1C|00|00/01|Send/read transceiver’s status When “CI-V Output (for ANT)” (Command: 1C 04) is set to “ON,” automatically outputs when changed. (00=(RX), 01=(TX))
1C|01|00 to 02|Antenna tuner OFF (through), (01=Antenna tuner ON, 02=Tuning)
1C|02|00/01|Send/read transmit frequency monitor settin (00=OFF, 01=ON)
1C|03|see p. 166|Read transmit frequency When “CI-V Output (for ANT)” (Command: 1C 04) is set to “ON,” automatically outputs when changed.
1C|04|00/01|Send/read command to to output the antenna controller status (frequency and so on) from [REMOTE]. (00=disable, 01=enable)
1E|00|none|Read number of available TX frequency ban
1E|01|see p. 168|Read TX band edge frequencies
1E|02|none|Read number of user-set TX frequency band
1E|03|see p. 168|Send/read user-set TX band edge frequencies
21|00|see p. 168|Send/read RIT frequency
21|01|00/01|Send/read RIT setting is (00=OFF, 01=ON)
21|02|00/01|Send/read ∂TX setting is (00=OFF, 01=ON)
25||see p. 168|Send/read the Main or Sub band frequency
26||see p. 168|Send/read the selected operating mode and filter
";
        const string T_ic7700 = @"
00||see p. 14-10|Send frequency data for transceive
01||see p. 14-10|Send mode data for transceive
02||see p. 14-12|Read band edge frequencies
03||see p. 14-10|Read operating frequency
04||see p. 14-10|Read operating mode
05||see p. 14-10|Set operating frequency
06||see p. 14-10|Operating mode selection
07||none|Select VFO mode
07|00|none|Select VFO-A
07|01|none|Select VFO-B
07|A0|none|Equalize VFO-A and VFO-B
07|B0|none|Exchange VFO-A and VFO-B
08||0001 to 0099/0100/0101|Select (0001 to 0099=memory channel (0001=M-CH01, 0099=M-CH99), 0100=program scan edge channel P1, 0101=program scan edge channel P2)
09||none|Memory write
0A||none|Memory to VFO
0B||none|Memory clear
0E|00|none|Scan stop
0E|01|none|Programmed/memory scan start
0E|02|none|Programmed scan start
0E|03|none|:F scan start
0E|12|none|Fine programmed scan start
0E|13|none|Fine :F scan start
0E|22|none|Memory scan start
0E|23|none|Select memory scan start
0E|A1|none|Select :F scan span ±5 kHz
0E|A2|none|Select :F scan span ±10 kHz
0E|A3|none|Select :F scan span ±20 kHz
0E|A4|none|Select :F scan span ±50 kHz
0E|A5|none|Select :F scan span ±100 kHz
0E|A6|none|Select :F scan span ±500 kHz
0E|A7|none|Select :F scan span ±1 MHz
0E|B0|none|Set as non-select channel
0E|B1|01 to 03|Set as select channel (01=“★1”, 02=“★2”, 03=“★3”)
0E|B2|00 to 03|Set for select memory scan (00=“ALL”, 01=“★1”, 02=“★2”, 03=“★3”)
0E|D0|none|Set scan resume OFF
0E|D3|none|Set scan resume ON
0F||00/01|Read split setting (00=OFF, 01=ON)
0F|00|none|Turn the split function OFF
0F|01|none|Turn the split function ON
10||00 to 08|Send/read tuning step (00=10 Hz (1 Hz), 01=100 Hz, 02=1 kHz, 03=5 kHz, 04=9 kHz, 05=10 kHz, 06=12.5 kHz, 07=20 kHz, 08=25 kHz)
11||00 to 18|Send/read (00=attenuator OFF, 06=6 dB attenuator, 12=12 dB attenuator, 18=18 dB attenuator)
12|00|00/01|Select/read ANT1 selection (00=RX ANT OFF; 01=RX ANT ON)
12|01|00/01|Select/read ANT2 selection (00=RX ANT OFF; 01=RX ANT ON)
12|02|00/01|Select/read ANT3 selection (00=RX ANT OFF; 01=RX ANT ON)
12|03|00|Select/read ANT4 selection (00=RX ANT OFF; fix)
13|00|none|Announce all data with voice synthesizer
13|01|none|Announce frequency and S-meter level with voice synthesizer
13|02|none|Announce receive mode with voice synthesizer
14|01|0000 to 0255|Send/read [AF] level (0000=max. CCW, 0255=max. CW)
14|02|0000 to 0255|Send/read [RF] level (0000=max. CCW, 0255=max. CW)
14|03|0000 to 0255|Send/read [SQL] level (0000=max. CCW, 0255=max. CW)
14|05|0000 to 0255|Send/read [APF] position (0000=Pitch–550 Hz, 0128=Pitch, 0255=Pitch+550 Hz; 10 Hz steps)
14|06|0000 to 0255|Send/read [NR] level (0000=0%, 0255=100%)
14|07|0000 to 0255|Send/read inner [TWIN PBT] position (0000=max. CCW, 0128=center, 0255=max. CW)
14|08|0000 to 0255|Send/read outer [TWIN PBT] position (0000=max. CCW, 0128=center, 0255=max. CW)
14|09|0000 to 0255|Send/read CW pitch 0255 ( 0000=300 Hz, 0128=600 Hz, 0255=900 Hz; 5 Hz steps)
14|0A|0000 to 0255|Send/read [RF POWER] level (0000=max. CCW, 0255=max. CW)
14|0B|0000 to 0255|Send/read [MIC GAIN] level (0000=max. CCW, 0255=max. CW)
14|0C|0000 to 0255|Send/read [KEY SPEED] level (0000=6 WPM, 0255=48 WPM)
14|0D|0000 to 0255|Send/read [NOTCH] position (0000=max. CCW, 0128=center, 0255=max. CW)
14|0E|0000 to 0255|Send/read [COMP] level (0000=0, 0255=10)
14|0F|0000 to 0255|Send/read [DELAY] position (0000=2.0d, 0255=13.0d)
14|11|0000 to 0255|Send/read [AGC] level (0000=max. CCW to 0255=max. CW)
14|12|0000 to 0255|Send/read NB level (0000=0%, 0255=100%)
14|13|0000 to 0255|Send/read [DIGI-SEL] position (0000=max. CCW to 0255=max. CW)
14|14|0000 to 0255|Send/read DRIVE gain (0000=0%, 0255=100%)
14|15|0000 to 0255|Send/read Monitor gain (0000=0%, 0255=100%)
14|16|0000 to 0255|Send/read VOX gain (0000=0%, 0255=100%)
14|17|0000 to 0255|Send/read Anti VOX gain (0000=0%, 0255=100%)
14|18|0000 to 0255|Send/read [CONTRAST] level (0=max. CCW to 255=max. CW)
14|19|0000 to 0255|Send/read BRIGHT level (0000=0%, 0255=100%)
15|01|00/01|Read squelch condition (squelch (00=close), (01=open))
15|02|0000 to 0255|Read S-meter level (0000=S0, 0120=S9, 0241=S9+60 dB)
15|05|00/01|Read noise, S-meter squelch TSQL or VSC status (squelch (00=close), (01=open))
15|11|0000 to 0255|Read RF power meter (0000=0 W, 0143=100 W, 0212=200 W)
15|12|0000 to 0080|Read SWR meter 0255 ( 0000=SWR1.0, 0048=SWR1.5, 0080=SWR2.0)
15|13|0000 to 0255|Read ALC meter (0000=0, 0120=Max.)
15|14|0000 to 0255|Read COMP meter (0000=0 dB, 0130=15 dB, 0241=30 dB)
15|15|0000 to 0255|Read VD meter (0151=44 V, 0180=48 V, 0211=52 V)
15|16|0000 to 0255|Read ID meter (0000=0 A, 0165=10 A, 0241=15 A)
16|02|00 to 02|Preamp (00=OFF, 01=1 ON, 02=2 ON)
16|12|00 to 03|AGC selection (00=OFF, 01=FAST, 02=MID, 03=SLOW)
16|22|00/01|Noise blanker (00=OFF, 01=ON)
16|32|00 to 03|Audio peak filter (00=OFF, 01=WIDE ON (320 Hz is selected when SHARP APF is set), 02=MID ON (160 Hz is selected when SHARP APF is set), 03=NAR ON (80 Hz is selected when SHARP APF is set))
16|40|00/01|Noise reduction (00=OFF, 01=ON)
16|41|00/01|Auto notch function (00=OFF, 01=ON)
16|42|00/01|Repeater tone (00=OFF *, 01=ON)
16|43|00/01|Tone squelch (00=OFF *, 01=ON 14-4)
16|44|00/01|Speech compressor (00=OFF, 01=ON)
16|45|00/01|Monitor function (00=OFF, 01=ON)
16|46|00/01|VOX function (00=OFF, 01=ON)
16|47|00 to 02|BK-IN function OFF, (01=Semi BK-IN function ON, 02=Full BK-IN function ON)
16|48|00/01|Manual notch function (00=OFF, 01=ON)
16|4C|00/01|VSC function (00=OFF, 01=ON)
16|4D|00/01|AGC VR function (00=OFF, 01=ON)
16|4E|00/01|DIGI-SEL function (00=OFF, 01=ON)
16|4F|00/01|Twin peak filter (00=OFF, 01=ON)
16|50|00/01|Dial lock function (00=OFF, 01=ON)
16|53|00/01|ANT RX-I/O function (00=OFF, 01=ON)
16|55|00 to 02|kHz roofing filter selection (00=15, 01=6, 02=3)
16|56|00/01|selection for DSP filter type (00=SHARP, 01=SOFT)
16|57|00 to 02|selection for manual notch width (00=WIDE, 01=MID, 02=NAR)
16|58|00 to 02|WIDE selection for SSB transmit bandwidh, (01=MID selection for SSB transmit bandwidth, 02=NAR selection for SSB transmit bandwidth)
17||see p. 14-12|Send CW messages
18|00|none|Turn ON the transceiver.
18|01|none|Turn OFF the transceiver.
19|00|none|Read the transceiver ID
1A|00|see p. 14-13|Send/read memory contents
1A|01|see p. 14-10|Send/read band stacking register contents
1A|02|see p. 14-10|Send/read memory keyer contents
1A|03|00 to 49|Send/read the selected filter width ( SSB, CW, PSK: 00=50 Hz to 40=3600 Hz; RTTY: 00=50 Hz to 31=2700 Hz; AM: 00=200 Hz to 49=10 kHz)
1A|04|00 to 13|Send/read the selected AGC time constant (00=OFF, 01=0.1/0.3 sec., 13=6.0/8.0 sec.)
1A|05 00 01|see p. 12-4|Send/read SSB RX HPF/LPF ( HPF: 0=Through, 1=100 to 20=2000, LPF: 5=500 to 24=2400, 25=Through)
1A|05 00 02|00 to 10|Send/read SSB RX Tone (Bass) level (00 =–5 to 10=+5)
1A|05 00 03|00 to 10|Send/read SSB RX Tone (Treble) level (00=–5 to 10=+5)
1A|05 00 04|see p. 12-4|Send/read AM RX HPF/LPF (HPF: 00=Through, 01=100 to 20=2000, LPF: 5=500 to 24=2400, 25=Through)
1A|05 00 05|00 to 10|Send/read AM RX Tone (Bass) level (00 =–5 to 10=+5)
1A|05 00 06|00 to 10|Send/read AM RX Tone (Treble) level (00=–5 to 10=+5)
1A|05 00 07|see p. 12-4|Send/read FM RX HPF/LPF (HPF: 00=Through, 01=100 to 20=2000, LPF: 5=500 to 24=2400, 25=Through)
1A|05 00 08|00 to 10|Send/read FM RX Tone (Bass) level (00 =–5 to 10=+5)
1A|05 00 09|00 to 10|Send/read FM RX Tone (Treble) level (00=–5 to 10=+5)
1A|05 00 10|see p. 12-5|Send/read CW RX HPF/LPF (HPF: 00=Through, 01=100 to 20=2000, LPF: 5=500 to 24=2400, 25=Through)
1A|05 00 11|see p. 12-5|Send/read RTTY RX HPF/LPF (HPF: 00=Through, 01=100 to 20=2000, LPF: 5=500 to 24=2400, 25=Through)
1A|05 00 12|see p. 12-5|Send/read PSK RX HPF/LPF (HPF: 00=Through, 01=100 to 20=2000, LPF: 5=500 to 24=2400, 25=Through)
1A|05 00 13|00 to 10|Send/read SSB TX Tone (Bass) level (00 =–5 to 10=+5)
1A|05 00 14|00 to 10|Send/read SSB TX Tone (Treble) level (00=–5 to 10=+5)
1A|05 00 15|00 to 10|Send/read AM TX Tone (Bass) level (00 =–5 to 10=+5)
1A|05 00 16|00 to 10|Send/read AM TX Tone (Treble) level (00=–5 to 10=+5)
1A|05 00 17|00 to 10|Send/read FM TX Tone (Bass) level (00 =–5 to 10=+5)
1A|05 00 18|00 to 10|Send/read FM TX Tone (Treble) level (00=–5 to 10=+5)
1A|05 00 19|see p. 14-12|Send/read SSB TX bandwidth for wide
1A|05 00 20|see p. 14-12|Send/read SSB TX bandwidth for mid
1A|05 00 21|see p. 14-12|Send/read SSB TX bandwidth for narrow
1A|05 00 22|0000 to 0255|Send/read speech level (0000=0% to 0255=100%)
1A|05 00 23|0000 to 0255|Send/read CW side tone gain (0000=min. to 0255=max.)
1A|05 00 24|00/01|Send/read CW side tone gain limit (00=OFF, 01=ON)
1A|05 00 25|0000 to 0255|Send/read beep gain (0000=min. to 0255=max.)
1A|05 00 26|00/01|Send/read beep gain limit (00=OFF, 01=ON)
1A|05 00 27|0000 to 0255|Send/read headphones output ratio (0000=0.60 to 0255=1.40)
1A|05 00 28|0000 to 0255|Send/read AF output level to ACC (0000=0% to 0255=100%)
1A|05 00 29|0000 to 0255|Send/read S/P DIF output level (0000=0% to 0255=100%)
1A|05 00 30|0000 to 0255|Send/read MOD output level to ACC (0000=0% to 0255=100%)
1A|05 00 31|0000 to 0255|Send/read S/P DIF MOD output level (0000=0% to 0255=100%)
1A|05 00 32|00 to 03|Send/read MOD input connector during DATA OFF ( 00=MIC; 01=ACC; 02=MIC/ACC; 03=S/P DIF; 04=LAN)
1A|05 00 33|00 to 03|Send/read MOD input connector during DATA1 ( 00=MIC; 01=ACC; 02=MIC/ACC; 03=S/P DIF; 04=LAN)
1A|05 00 34|00 to 03|Send/read MOD input connector during DATA2 ( 00=MIC; 01=ACC; 02=MIC/ACC; 03=S/P DIF; 04=LAN)
1A|05 00 35|00 to 03|Send/read MOD input connector during DATA3 ( 00=MIC; 01=ACC; 02=MIC/ACC; 03=S/P DIF; 04=LAN)
1A|05 00 36|00/01|Send/read relay type selection (00=Reed, 01=MOS-FET)
1A|05 00 37|00 to 07|Send/read external meter output selection (00=Auto, 01=S, 02=Po, 03=SWR, 04=ALC, 05=COMP, 06=VD, 07=ID)
1A|05 00 38|0000 to 0255|Send/read external meter output level (0000=0% to 0255=100%)
1A|05 00 39|00 to 02|Send/read reference signal in/out setting (00=IN, 01=OFF, 02=OUT)
1A|05 00 40|0000 to 0255|Send/read reference signal frequency setting (0000=0% to 0255=100%)
1A|05 00 41|0000 to 0255|Send/read LCD unit backlight brightness (0000=0% to 0255=100%)
1A|05 00 42|0000 to 0255|Send/read switch indicator brightness (0000=1 to 0255=100)
1A|05 00 43|00 to 01|Send/read screen image type (00=A, 01=B)
1A|05 00 44|00 to 04|Send/read frequency readout font (00=Basic (1), 01=Basic (2), 02=Italic, 03=Round, 04=Slim)
1A|05 00 45|00 to 02|Send/read meter response setting (00=SLOW, 01=MID, 02=FAST)
1A|05 00 46|00 to 02|Send/read meter type (00=Standard, 01=Edgewise, 02=Bar)
1A|05 00 47|00/01|Send/read meter type during wide screen or mini scope display (00=Edgewise, 01=Bar)
1A|05 00 48|00/01|Send/read peak hold set for Bar meter (00=OFF, 01=ON)
1A|05 00 49|00/01|Send/read memory name display setting (00=OFF, 01=ON)
1A|05 00 50|00/01|Send/read audio peak filter width pop-up display setting (00=OFF, 01=ON)
1A|05 00 51|00/01|Send/read manual notch width pop-up display setting (00=OFF, 01=ON)
1A|05 00 52|00 to 03|Send/read screen saver set (0=OFF, 01=15 min., 02=30 min., 03=60 min.)
1A|05 00 53|00 to 02|Set/read screen saver type (00=Bound, 01=Rotation, 02=Twist)
1A|05 00 54|00/01|Send/read output signal setting for external display (00=OFF, 01=ON)
1A|05 00 55|00/01|Send/read synchronous pulse level setting (00=L, 01=H)
1A|05 00 56|00/01|Send/read opening message display (00=OFF, 01=ON)
1A|05 00 57|see p. 14-11|Send/read opening message contents
1A|05 00 58|20000101|Send/read date, to (20991231=(20000101=1st Jan. 2000 to 20991231=31st Dec. 2099))
1A|05 00 59|0000 to 2359|Send/read time (0000=00:00 to 2359=23:59)
1A|05 00 60|00/01|Send/read CLOCK2 function (00=OFF, 01=ON)
1A|05 00 61|see p. 14-10|Send/read offset time for CLOCK2 (240001=–24:00 to 240000=+24:00)
1A|05 00 62|see p. 14-11|Send/read CLOCK2 name (up to 3-character)
1A|05 00 63|00/01|Send/read calibration marker (00=OFF, 01=ON)
1A|05 00 64|00/01|Send/read confirmation beep (00=OFF, 01=ON)
1A|05 00 65|00 to 03|Band edge beep (00=OFF, 01=ON (Beep sounds with a default amateur band), 02=with user setting ON, 03=with user setting/TX limit ON)
1A|05 00 66|0050 to 0200|Send/read beep audio frequency (0050=500 Hz to 0200=2000 Hz)
1A|05 00 67|00/01|Send/read quick split set (00=OFF, 01=ON)
1A|05 00 68|see p. 14-11|Send/read FM split offset –9.999 to +9.999 MHz for HF
1A|05 00 69|see p. 14-11|Send/read FM split offset –9.999 to +9.999 MHz for 50 MHz
1A|05 00 70|00/01|Send/read split lock set (00=OFF, 01=ON)
1A|05 00 71|00/01|Send/read tuner auto start set (00=OFF, 01=ON)
1A|05 00 72|00/01|Send/read PTT tune set (00=OFF, 01=ON)
1A|05 00 73|00/01|Send/read transverter set (00=Auto, 01=ON)
1A|05 00 74|see p. 14-11|Send/read transverter offset
1A|05 00 75|00 to 02|Send/read RTTY mark frequency ( 00=1275 Hz, 01=1615 Hz, 02=2125 Hz)
1A|05 00 76|00 to 02|Send/read RTTY shift width (00=170 Hz, 01=200 Hz, 02=425 Hz)
1A|05 00 77|00/01|Send/read RTTY keying polarity (00=Normal, 01=Reverse)
1A|05 00 78|00 to 02|Send/read PSK tone frequency ( 00=1000 Hz, 01=1500 Hz, 02=2000 Hz)
1A|05 00 79|00/01|Send/read speech language (00=English, 01=Japanese)
1A|05 00 80|00/01|Send/read speech speed (00=Slow, 01=Fast)
1A|05 00 81|00/01|Send/read S-level speech (00=OFF, 01=ON)
1A|05 00 82|00/01|Send/read speech with a mode switch operation (00=OFF, 01=ON)
1A|05 00 83|00/01|Send/read memo pad numbers (00=5 ch, 01=10 ch) 14-6
1A|05 00 84|00 to 02|Send/read main dial auto TS (00=OFF, 01=Low, 02=High)
1A|05 00 85|00/01|Send/read mic. up/down speed (00=Low, 01=High)
1A|05 00 86|00/01|Send/read quick RIT/:TX clear function (00=OFF, 01=ON)
1A|05 00 87|00 to 02|Send/read SSB notch operation (00=Auto, 01=Manual, 02=Auto/Manual)
1A|05 00 88|00 to 02|Send/read AM notch operation (00=Auto, 01=Manual, 02=Auto/Manual)
1A|05 00 89|00/01|Send/read DIGI-SEL control function (00=DIGI-SEL, 01=APF)
1A|05 00 90|00/01|Send/read SSB/CW synchronous tuning function (00=OFF, 01=ON)
1A|05 00 91|00/01|Send/read CW normal side set (00=LSB, 01=USB)
1A|05 00 92|00/01|Set/read APF type (00=SHARP, 01=SOFT)
1A|05 00 93|00/01|Send/read external keypad set for voice memory (00=OFF, 01=ON)
1A|05 00 94|00/01|Send/read external keypad set for keyer memory (00=OFF, 01=ON)
1A|05 00 95|00/01|Send/read CI-V transceive set (00=OFF, 01=ON)
1A|05 00 96|00/01|Send/read RS-232C function (00=CI-V, 01=Decode)
1A|05 00 97|00 to 04|Send/read RS-232C decode Baud rate (00=300, 01=1200, 02=4800, 03=9600, 04=19200)
1A|05 00 98|00 to 10|Send/read keyboard type (00=English, 01=Japanese, 02=United Kingdom, 03=French, 04=French (Canadian), 05=German, 06=Portuguese, 07=Portuguese (Brazilian), 08=Spanish, 09=Spanish (Latin American), 10=Italian)
1A|05 00 99|0010 to 0100|Send/read keyboard repeat delay 0100 ( 0010=100 msec., 0100=1000 msec.; 50 msec. steps)
1A|05 01 00|00 to 31|Send/read keyboard repeat rate (00=2.0 cps to 31=30.0 cps)
1A|05 01 01|–|Send/read IP address set (0000000000000001=0.0.0.1 to 0255025502550254=255.255.255.254)
1A|05 01 02|01 to 30|Send/read subnet mask (01=128.0.0.0 to 30=255.255.255.252)
1A|05 01 03|00/01|Send/read scope display during TX (00=OFF, 01=ON)
1A|05 01 04|00/01|Send/read scope max. hold (00=OFF, 01=ON)
1A|05 01 05|00 to 02|Send/read scope center frequency set (00=Filter center, 01=Carrier point center, 02=Carrier point center (Abs. Freq.))
1A|05 01 06|see p. 14-11|Send/read waveform color for receiving signal
1A|05 01 07|see p. 14-11|Send/read waveform color for max. hold
1A|05 01 08|00 to 02|Send/read scope sweep speed for ±2.5 kHz span (00=Slow, 01=Mid., 02=Fast)
1A|05 01 09|00 to 02|Send/read scope sweep speed for ±5 kHz span (00=Slow, 01=Mid., 02=Fast)
1A|05 01 10|00 to 02|Send/read scope sweep speed for ±10 kHz span (00=Slow, 01=Mid., 02=Fast)
1A|05 01 11|00 to 02|Send/read scope sweep speed for ±25 kHz span (00=Slow, 01=Mid., 02=Fast)
1A|05 01 12|00 to 02|Send/read scope sweep speed for ±50 kHz span (00=Slow, 01=Mid., 02=Fast)
1A|05 01 13|00 to 02|Send/read scope sweep speed for ±100 kHz span (00=Slow, 01=Mid., 02=Fast)
1A|05 01 14|00 to 02|Send/read scope sweep speed for ±250 kHz span (00=Slow, 01=Mid., 02=Fast)
1A|05 01 15|see p. 14-11|Send/read scope edge frequencies for 0.03 to 1.60 MHz band
1A|05 01 16|see p. 14-11|Send/read scope edge frequencies for 1.60 to 2.00 MHz band
1A|05 01 17|see p. 14-11|Send/read scope edge frequencies for 2.00 to 6.00 MHz band
1A|05 01 18|see p. 14-11|Send/read scope edge frequencies for 6.00 to 8.00 MHz band
1A|05 01 19|see p. 14-11|Send/read scope edge frequencies for 8.00 to 11.00 MHz band
1A|05 01 20|see p. 14-11|Send/read scope edge frequencies for 11.00 to 15.00 MHz band
1A|05 01 21|see p. 14-11|Send/read scope edge frequencies for 15.00 to 20.00 MHz band
1A|05 01 22|see p. 14-11|Send/read scope edge frequencies for 20.00 to 22.00 MHz band
1A|05 01 23|see p. 14-11|Send/read scope edge frequencies for 22.00 to 26.00 MHz band
1A|05 01 24|see p. 14-11|Send/read scope edge frequencies for 26.00 to 30.00 MHz band
1A|05 01 25|see p. 14-11|Send/read scope edge frequencies for 30.00 to 45.00 MHz band
1A|05 01 26|see p. 14-11|Send/read scope edge frequencies for 45.00 to 60.00 MHz band
1A|05 01 27|00/01|Send/read auto voice monitor set (00=OFF, 01=ON)
1A|05 01 28|03 to 10|Send/read voice memory short play time (03=3 sec. to 10=10 sec.)
1A|05 01 29|05 to 15|Send/read voice memory normal record time (05= 5 sec. to 30=30 sec.)
1A|05 01 30|00 to 04|Send/read contest number style (00=Normal, 01=190->ANO, 02=190->ANT, 03=90->NO, 04=90->NT)
1A|05 01 31|01 to 04|Send/read count up trigger channel (01=M1, 02=M2, 03=M3, 04=M4)
1A|05 01 32|0001 to 9999|Send/read present number (0001=1, 9999=9999)
1A|05 01 33|01 to 60|Send/read CW keyer repeat time (01=1 sec. to 60=60 sec.)
1A|05 01 34|28 to 45|Send/read CW keyer dot/dash ratio (28=1:1:2.8 to 45=1:1:4.5)
1A|05 01 35|00 to 03|Send/read rise time (00=2 msec., 01=4 msec., 02=6 msec., 03=8 msec.)
1A|05 01 36|00/01|Send/read paddle polarity (00=Normal, 01=Reverse)
1A|05 01 37|00 to 02|Send/read keyer type (00=Straight, 01=Bug-key, 02=ELEC-Key)
1A|05 01 38|00/01|Send/read mic. up/down keyer set (00=OFF, 01=ON)
1A|05 01 39|00 to 03|Send/read FFT scope averaging set for RTTY decoder (00=OFF, 01=2, 02=3, 03=4)
1A|05 01 40|see p. 14-11|Send/read FFT scope waveform color set for RTTY decoder
1A|05 01 41|00/01|Send/read RTTY decode USOS (00=OFF, 01=ON)
1A|05 01 42|00/01|Send/read RTTY decode new line code (00=CR,LF,CR+LF, 01=CR+LF)
1A|05 01 43|00 to 02|Send/read RTTY diddle (00=OFF, 01=Blank, 02=LTRS (Letter code))
1A|05 01 44|00/01|Send/read RTTY TX USOS (00=OFF, 01=ON)
1A|05 01 45|00/01|Send/read RTTY auto CR+LF by TX (00=OFF, 01=ON)
1A|05 01 46|00/01|Send/read RTTY time stamp set (00=OFF, 01=ON)
1A|05 01 47|00/01|Send/read clock selection for time stamp(0=Local time, 1=CLOCK2)
1A|05 01 48|00/01|Send/read frequency stamp (00=OFF, 01=ON)
1A|05 01 49|see p. 14-11|Send/read received text font color
1A|05 01 50|see p. 14-11|Send/read transmitted text font color
1A|05 01 51|see p. 14-11|Send/read time stamp text font color
1A|05 01 52|see p. 14-11|Send/read text font color in TX buffer
1A|05 01 53|–|Send/read FFT scope averaging set for PSK decoder (00=OFF, 01=2, 02=3, 03=4)
1A|05 01 54|see p. 14-11|Send/read FFT scope waveform color set for PSK decoder
1A|05 01 55|00/01|Send/read PSK AFC function tuning range (00=±8 Hz, 01=±15 Hz)
1A|05 01 56|00/01|Send/read PSK time stamp set (00=OFF, 01=ON)
1A|05 01 57|00/01|Send/read clock selection for time stamp (00=Local time, 01=CLOCK2)
1A|05 01 58|00/01|Send/read frequency stamp (00=OFF, 01=ON)
1A|05 01 59|see p. 14-11|Send/read received text font color for PSK decoder
1A|05 01 60|see p. 14-11|Send/read transmitted text font color (PSK)
1A|05 01 61|see p. 14-11|Send/read time stamp text font color (PSK)
1A|05 01 62|see p. 14-11|Send/read text font color in TX buffer (PSK)
1A|05 01 63|00/01|Send/read scan speed (00=Low, 01=High)
1A|05 01 64|00/01|Send/read scan resume (00=OFF, 01=ON)
1A|05 01 65|see p. 14-12|Send/read antenna selection for 0.03 to 1.60 MHz band
1A|05 01 66|see p. 14-12|Send/read antenna selection for 1.60 to 2.00 MHz band
1A|05 01 67|see p. 14-12|Send/read antenna selection for 2.00 to 6.00 MHz band
1A|05 01 68|see p. 14-12|Send/read antenna selection for 6.00 to 8.00 MHz band
1A|05 01 69|see p. 14-12|Send/read antenna selection for 8.00 to 11.00 MHz band
1A|05 01 70|see p. 14-12|Send/read antenna selection for 11.00 to 15.00 MHz band
1A|05 01 71|see p. 14-12|Send/read antenna selection for 15.00 to 20.00 MHz band
1A|05 01 72|see p. 14-12|Send/read antenna selection for 20.00 to 22.00 MHz band
1A|05 01 73|see p. 14-12|Send/read antenna selection for 22.00 to 26.00 MHz band
1A|05 01 74|see p. 14-12|Send/read antenna selection for 26.00 to 30.00 MHz band
1A|05 01 75|see p. 14-12|Send/read antenna selection for 30.00 to 45.00 MHz band
1A|05 01 76|see p. 14-12|Send/read antenna selection for 45.00 to 60.00 MHz band
1A|05 01 77|00/01|Send/read antenna temporary memory set (00=OFF, 01=ON)
1A|05 01 78|00 to 02|Send/read antenna selection (00=OFF, 01=Manual, 02=Auto)
1A|05 01 79|00/01|Send/read usage for ANT2 (00=OFF, 01=TX/RX)
1A|05 01 80|00/01|Send/read usage for ANT3 (00=OFF, 01=TX/RX)
1A|05 01 81|00 to 02|Send/read usage for ANT4 (00=OFF, 01=TX/RX, 02= RX)
1A|05 01 82|00 to 20|Send/read VOX delay (00=0.0 sec. to 20=2.0 sec.)
1A|05 01 83|00 to 03|Send/read VOX voice delay (00=OFF, 01=Short, 02=Mid., 03=Long)
1A|05 01 84|00 to 09|Send/read NB depth (00=1 to 09=10)
1A|05 01 85|0000 to 0255|Send/read NB width (0000=0 to 0255=255)
1A|05 01 86|00/01|Send/read external keypad set for RTTY memory (00=OFF, 01=ON)
1A|05 01 87|00/01|Send/read external keypad set for PSK memory (00=OFF, 01=ON)
1A|05 01 88|00/01|Voice memory transmission set for [F1]– [F4] on the keyboard (00=OFF, 01=ON)
1A|05 01 89|00/01|Memory keyer transmission set for [F1]– [F4] on the keyboard (00=OFF, 01=ON)
1A|05 01 90|00 to 05|Send/read (00=time-out timer OFF, 01=3 min. time-out timer, 02=5 min. time-out timer, 03=10 min. time-out timer, 04=20 min. time-out timer, 05=30 min. time-out timer)
1A|05 01 91|00 to 06|Send/read APF AF level. (00=0 dB to 06=+6dB)
1A|05 01 92|0000 to 0255|Send/read LAN MOD output level (0000=0% to 0255=100%)
1A|05 01 93|00 to 05|Send/read the TX Delay setting (HF) ( 00=OFF, 01=10 ms, 02=15 ms, 03=20 ms, 04=25 ms, 05=30 ms)
1A|05 01 94|00 to 05|Send/read the TX Delay setting (50M) ( 00=OFF, 01=10 ms, 02=15 ms, 03=20 ms, 04=25 ms, 05=30 ms)
1A|05 01 95|00/01|Send/read the Shutdown function. ( 00=Shutdown, 01=Standby/Shut- down)
1A|05 01 96|0000 to 0223|Send/read the transceive CI-V Ad- dress for LAN to REMOTE in hexa- decimal code. (0000=00h to 0223=DFh)
1A|05 01 97||Send/read the default gateway set ( 0000000000000001=0.0.0.1 to 0255 025502550254=255.255.255.254, or FF=Blank)
1A|05 01 98|00/01|Send/read the remote control capabil- ity. (00=OFF, 01=ON)
1A|05 01 99|000001 to 065535|Send/read the control port setting by accessing from internet. (000001=1 to 065535=65535)
1A|05 02 00|000001 to 065535|Send/read the serial port setting by accessing from internet. (000001=1 to 065535=65535)
1A|05 02 01|000001 to 065535|Send/read the audio port setting by accessing from internet. (000001=1 to 065535=65535) 14-8
1A|05 02 02|00/01|Send/read the internet access line setting. ( 00=FTTH (Fiber To The Home), 01=ADSL/CATV)
1A|05 02 03|see p. 14-14|Send/read Network radio name (up to 16-character)
1A|05 02 04|00 to 04|Send/read the maximum AF sample rates for remote stations. ( 00=8 kHz, 01=12 kHz, 02=16 kHz, 03=24 kHz, 04=48 kHz)
1A|05 02 05|00 to 02|Send/read the AF codecs for remote stations. ( 00=LPCM 8bit, 01=LPCM 8bit, u-law 8bit, 02=LPCM 8bit, u-law 8bit, LPCM 16bit)
1A|05 02 06|00/01|Send/read the network TX audio set- ting for remote stations. (00=OFF, 01=ON)
1A|05 02 07|00 to 04|Send/read the maximum modulation sample rates for remote stations. ( 00=8 kHz, 01=12 kHz, 02=16 kHz, 03=24 kHz, 04=48 kHz)
1A|05 02 08|00 to 02|Send/read the modulation codecs for remote stations. ( 00=LPCM 8bit, 01=LPCM 8bit, u-law 8bit, 02=LPCM 8bit, u-law 8bit, LPCM 16bit)
1A|05 02 09|00/01|Send/read the waveform outline indi- cation on the spectrum scope. (00=Fill, 01=Fill+Line)
1A|05 02 10|see p. 14-11|Send/read the waveform outline color for receiving signal.
1A|05 02 11|00/01|Send/read the waterfall display on the Spectrum scope. (00=OFF, 01=ON)
1A|05 02 12|00 to 07|Send/read the peak color level for displaying the waterfall. 00=Grid 1, 01=Grid 2, 02=Grid 3, 03=Grid 4, 04=Grid 5, 05=Grid 6, 06=Grid 7, 07=Grid 8
1A|05 02 13|00/01|Send/read waveform type on the Audio FFT scope. (00=Fill, 01=Line)
1A|05 02 14|see p. 14-11|Send/read waveform color for Audio FFT scope.
1A|05 02 15|00/01|Send/read the waterfall display on the Audio FFT scope. (00=OFF, 01=ON)
1A|05 02 16|see p. 14-11|Send/read waveform color for Audio Oscilloscope scope.
1A|05 02 17|00/01|Send/read the voice 1st menu. (00=VOICE-Root, 01=VOICE-PLAY)
1A|05 02 18|01 to 15|Send/read the repeat interval to transmit the recorded voice audio. (01=1 sec. to 15=15 sec.)
1A|05 02 19|00/01|Send/read the recording mode. (00=TX&RX, 01=RX Only)
1A|05 02 20|00/01|Send/read the squelch status for the RX voice audio recording (00=Always, 01=Squelch Auto)
1A|05 02 21|00/01|Send/read the QSO audio record file Split function setting. (00=OFF, 01=ON)
1A|05 02 22|00/01|Send/read the PTT Automatic Re- cording function setting. (00=OFF, 01=ON)
1A|05 02 23|00 to 03|Send/read QSO PLAY Skip time. ( 00=3 sec., 01=5 sec., 02=10 sec., 03=30 sec.)
1A|05 02 24|00/01|Send/read antenna controller status (frequency, and so on) data output from [REMOTE] (00=OFF, 01=ON)
1A|05 02 25|see p. 14-12|Select the SSB-D transmit bandwidth
1A|06|see p. 14-11|Send/read DATA mode with filter set
1A|07|00 to 02|selection for SSB transmit bandwidth (00=WIDE, 01=MID, 02=NAR)
1A|08|00/01|selection for DSP filter type (00=SHARP, 01=SOFT)
1A|09|00 to 02|kHz roofing filter selection (00=3, 01=6, 02=15)
1A|0A|00 to 02|selection for manual notch width (00=WIDE, 01=MID, 02=NAR)
1B|00|see p. 14-11|Send/read repeater tone frequency
1B|01|see p. 14-11|Send/read TSQL tone frequency
1C|00|00/01|Send/read transceiver’s status When “CI-V Output (for ANT)” (Command: 1C 04) is set to “ON,” automatically outputs when changed. (00=(RX), 01=(TX))
1C|01|00 to 02|Antenna tuner OFF (through), (01=Antenna tuner ON, 02=Tuning)
1C|02|00/01|Send/read transmit frequency monitor setting (00=OFF, 01=ON)
1C|03|see p. 14-10|Read transmit frequency When “CI-V Output (for ANT)” (Command: 1C 04) is set to “ON,” automatically outputs when changed.
1C|04|00/01|Send/read command to to output the antenna controller status (frequency and so on) from [REMOTE]. (00=disable, 01=enable)
1E|00|–|Read number of available TX frequency band
1E|01|see p. 14-12|Read TX band edge frequencies
1E|02|–|Read number of user-set TX frequency band
1E|03|see p. 14-12|Send/read user-set TX band edge frequencies
21|00|see p. 14-12|Send/read RIT frequency.
21|01|00/01|Send/read RIT setting. (00=OFF, 01=ON)
21|02|00/01|Send/read ∂TX setting. (00=OFF, 01=ON)
25||see p. 14-14|Send/read the selected or unselected VFO frequency.
26||see p. 14-14|Send/read the selected or unselected VFO’s operating mode and filter.
";
        const string T_ic7800 = @"
00||see p. 14-10|Send frequency data (transceive)
01||see p. 14-10|Send mode data (transceive)
02||see p. 14-12|Read band edge frequencies
03||see p. 14-10|Read operating frequency
04||see p. 14-10|Read operating mode
05||see p. 14-10|Set operating frequency
06||see p. 14-10|Operating mode selection for trans- ceive
07||none|Select VFO mode
07|B0|none|Exchange main and sub bands
07|B1|none|Equalize main and sub bands
07|C0|none|Turn the dualwatch OFF
07|C1|00|Send/read the dualwatch setting OFF Sub command, C0, is also usable for only setting.
07|C2|01|Send/read the dualwatch setting ON Sub command, C1, is also usable for only setting.
07|D0|none|Select main band
07|D1|00|Send/read Main band selection Sub command, D0, is also usable for only setting.
07|D2|01|Send/read Main band selection Sub command, D1, is also usable for only setting.
08||0001 to 0099/0100/0101|Select (0001 to 0099=memory channel (0001=M-CH01, 0099=M-CH99), 0100=program scan edge channel P1, 0101=program scan edge channel P2)
09||none|Memory write
0A||none|Memory to VFO
0B||none|Memory clear
0E|00|none|Scan stop
0E|01|none|Programmed/memory scan start
0E|02|none|Programmed scan start
0E|03|none|⊿F scan start
0E|12|none|Fine programmed scan start
0E|13|none|Fine ⊿F scan start
0E|22|none|Memory scan start
0E|23|none|Select memory scan start
0E|A1|none|Select ⊿F scan span ±5 kHz
0E|A2|none|Select ⊿F scan span ±10 kHz
0E|A3|none|Select ⊿F scan span ±20 kHz
0E|A4|none|Select ⊿F scan span ±50 kHz
0E|A5|none|Select ⊿F scan span ±100 kHz
0E|A6|none|Select ⊿F scan span ±500 kHz
0E|A7|none|Select ⊿F scan span ±1 MHz
0E|B0|none|Set as non-select channel
0E|B1|01 to 03|Set as select channel (01=“★1”, 02=“★2”, 03=“★3”)
0E|B2|00 to 03|Set for select memory scan (00=“ALL”, 01=“★1”, 02=“★2”, 03=“★3”)
0E|D0|none|Set scan resume OFF
0E|D3|none|Set scan resume ON
0F||00/01|Read split setting (00=OFF, 01=ON)
0F|00|none|Turn the split function OFF
0F|01|none|Turn the split function ON
10||00 to 08|Send/read (00=tuning step OFF, 01=100 Hz tuning step, 02=1 kHz tuning step, 03=5 kHz tuning step, 04=9 kHz tuning step, 05=10 kHz tuning step, 06=12.5 kHz tuning step, 07=20 kHz tuning step, 08=25 kHz tuning step)
11||00 to 21|Send/read (00=attenuator OFF, 03=3 dB attenuator, 06=6 dB attenuator, 09=9 dB attenuator, 12=12 dB attenuator, 15=15 dB attenuator, 18=18 dB attenuator, 21=21 dB attenuator)
12|00|00/01|Select/read ANT1 selection (00=RX ANT OFF; 01=RX ANT ON)
12|01|00/01|Select/read ANT2 selection (00=RX ANT OFF; 01=RX ANT ON)
12|02|00/01|Select/read ANT3 selection (00=RX ANT OFF; 01=RX ANT ON)
12|03|00|Select/read ANT4 selection (00=RX ANT OFF; fix)
13|00|none|Announce all data with voice synthe- sizer
13|01|none|Announce frequency and S-meter level with voice synthesizer
13|02|none|Announce receive mode with voice synthesizer
14|01|0000 to 0255|Send/read [AF] level (0000=max. CCW, 0255=max. CW)
14|02|0000 to 0255|Send/read [RF] level (0000=max. CCW, 0255=max. CW)
14|03|0000 to 0255|Send/read [SQL] level (0000=max. CCW, 0255=max. CW)
14|05|0000 to 0255|Send/read [APF] level (0000=Pitch–550 Hz, 0128=Pitch, 0255=Pitch+550 Hz; 10 Hz steps)
14|06|0000 to 0255|Send/read [NR] level (0000=0%, 0255=100%)
14|07|0000 to 0255|Send/read inner [TWIN PBT] position (0000=max. CCW, 0128=center, 0255=max. CW)
14|08|0000 to 0255|Send/read outer [TWIN PBT] position (0000=max. CCW, 0128=center, 0255=max. CW)
14|09|0000 to 0255|Send/read CW pitch (0000=300 Hz, 0128=600 Hz, 0255=900 Hz; 5 Hz steps)
14|0A|0000 to 0255|Send/read [RF PWR] position (0000=max. CCW, 0255=max. CW)
14|0B|0000 to 0255|Send/read [MIC] position (0000=max. CCW, 0255=max. CW)
14|0C|0000 to 0255|Send/read [KEY SPEED] level (0000=6 wpm, 0255=48 wpm)
14|0D|0000 to 0255|Send/read [NOTCH] position (0000=max. CCW, 0128=center, 0255=max. CW)
14|0E|0000 to 0255|Send/read COMP level (0000=0, 0255=10)
14|0F|0000 to 0255|Send/read [DELAY] position (0000=max. CCW, 0255=max. CW)
14|11|0000 to 0255|Send/read [AGC] level (0000=max. CCW to 0255=max. CW)
14|12|0000 to 0255|Send/read NB level (0000=0%, 0255=100%)
14|13|0000 to 0255|Send/read [DIGI-SEL] position (0000=max. CCW to 0255=max. CW)
14|14|0000 to 0255|Send/read DRIVE gain (0000=0%, 0255=100%)
14|15|0000 to 0255|Send/read Monitor gain (0000=0%, 0255=100%)
14|16|0000 to 0255|Send/read VOX gain (0000=0%, 0255=100%)
14|17|0000 to 0255|Send/read Anti VOX gain (0000=0%, 0255=100%)
14|18|0000 to 0255|Send/read [CONTRAST] position (0000=max. CCW to 0255=max. CW)
14|19|0000 to 0255|Send/read BRIGHT level (0000=0%, 0255=100%)
15|01|00/01|Read squelch condition (squelch (00=close), (01=open))
15|02|0000 to 0255|Read S-meter level (0000=S0, 0120=S9, 0241=S9+60 dB)
15|05|00/01|Read noise, S-meter squelch TSQL or VSC status (squelch (00=close), (01=open))
15|11|0000 to 0255|Read RF power meter (0000=0 W, 0143=100 W, 0212=200 W)
15|12|0000 to 0080|Read SWR meter (0000=SWR1.0, 0048=SWR1.5, 0080=SWR2.0)
15|13|0000 to 0255|Read ALC meter (0000=0, 0120=Max.)
15|14|0000 to 0255|Read COMP meter (0000=0 dB, 0130=15 dB, 0241=30 dB)
15|15|0000 to 0255|Read VD meter (0151=44 V, 0180=48 V, 0211=52 V)
15|16|0000 to 0255|Read ID meter (0000=0 A, 0165=10 A, 0241=15 A)
16|02|00 to 02|Preamp (00=OFF, 01=1 ON, 02=2 ON)
16|12|00 to 03|AGC selection (00=OFF, 01=FAST, 02=MID, 03=SLOW)
16|22|00/01|Noise blanker (00=OFF, 01=ON)
16|32|00 to 03|Audio peak filter (00=OFF, (01=WIDE ON 320 Hz is selected when SHARP APF is set), 02=MID ON 160 Hz is selected when SHARP APF is set), 03=NAR ON 80 Hz is selected when SHARP APF is set))
16|40|00/01|Noise reduction (00=OFF *, 01=ON)
16|41|00/01|Auto notch function (00=OFF, 01=ON * 14-4)
16|42|00/01|Repeater tone (00=OFF, 01=ON)
16|43|00/01|Tone squelch (00=OFF, 01=ON)
16|44|00/01|Speech compressor (00=OFF, 01=ON)
16|45|00/01|Monitor function (00=OFF, 01=ON)
16|46|00/01|VOX function (00=OFF, 01=ON)
16|47|00 to 02|BK-IN function OFF, (01=Semi BK-IN function ON, 02=Full BK-IN function ON)
16|48|00/01|Manual notch function (00=OFF, 01=ON)
16|4C|00/01|VSC function (00=OFF, 01=ON)
16|4D|00/01|AGC VR function (00=OFF, 01=ON)
16|4E|00/01|DIGI-SEL function (00=OFF, 01=ON)
16|4F|00/01|Twin peak filter (00=OFF, 01=ON)
16|50|00/01|Dial lock function (00=OFF, 01=ON)
16|55|00|15 kHz roofing filter selection, 01 (6=kHz roofing filter selection, 02 3=kHz roofing filter selection)
16|56|00/01|selection for DSP filter type (00=SHARP, 01=SOFT)
16|57|00 to 02|selection for manual notch width (00=WIDE, 01=MID, 02=NAR)
16|58|00 to 02|WIDE selection for SSB transmit bandwidth, (01=MID selection for SSB transmit band- width, 02=NAR selection for SSB transmit band- width)
17||see p. 14-12|Send CW messages
18|00|none|Turn OFF the transceiver.
18|01|none|Turn ON the transceiver.
19|00|none|Read the transceiver ID
1A|00|see p. 14-13|Send/read memory contents
1A|01|see p. 14-10|Send/read band stacking register con- tents
1A|02|see p. 14-10|Send/read memory keyer contents
1A|03|00 to 49|Send/read the selected filter width SSB, CW, PSK: (00=50 Hz to 40=3600 Hz; RTTY: 00=50 Hz to 31=2700 Hz; AM: 00=200 Hz to 49=10 kHz)
1A|04|00 to 13|Send/read the selected AGC time constant (00=OFF, 01=0.1/0.3 sec., 13=6.0/8.0 sec.)
1A|05 00 01|see p. 14-12|Send/read SSB RX HPF/LPF
1A|05 00 02|00 to 10|Send/read SSB TX Tone (Treble) level (00=–5 to 10=+5)
1A|05 00 03|00 to 10|Send/read SSB RX Tone (Bass) level (00 =–5 to 10=+5)
1A|05 00 04|00 to 10|Send/read SSB RX Tone (Treble) level (00=–5 to 10=+5)
1A|05 00 05|00 to 10|Send/read AM TX Tone (Bass) level (00 =–5 to 10=+5)
1A|05 00 06|00 to 10|Send/read AM TX Tone (Treble) level (00=–5 to 10=+5)
1A|05 00 07|00 to 10|Send/read AM RX Tone (Bass) level (00 =–5 to 10=+5)
1A|05 00 08|00 to 10|Send/read AM RX Tone (Treble) level (00=–5 to 10=+5)
1A|05 00 09|00 to 10|Send/read FM TX Tone (Bass) level (00 =–5 to 10=+5)
1A|05 00 10|00 to 10|Send/read FM TX Tone (Treble) level (00=–5 to 10=+5)
1A|05 00 11|00 to 10|Send/read FM RX Tone (Bass) level (00 =–5 to 10=+5)
1A|05 00 12|00 to 10|Send/read FM RX Tone (Treble) level (00=–5 to 10=+5)
1A|05 00 13|see p. 14-12|Send/read SSB TX bandwidth for wide
1A|05 00 14|see p. 14-12|Send/read SSB TX bandwidth for mid.
1A|05 00 15|see p. 14-12|Send/read SSB TX bandwidth for narrow
1A|05 00 16|0000 to 0255|Send/read speech level (0000=0% to 0255=100%)
1A|05 00 17|0000 to 0255|Send/read CW side tone gain (0000=0% to 0255=100%)
1A|05 00 18|00/01|Send/read CW side tone gain limit (00=OFF, 01=ON)
1A|05 00 19|0000 to 0255|Send/read beep gain (0000=min. to 0255=max.)
1A|05 00 20|00/01|Send/read beep gain limit (00=OFF, 01=ON)
1A|05 00 21|0000 to 0255|Send/read headphones output ratio (0000=0.60 to 0255=1.40)
1A|05 00 22|00/01|Send/read headphone output selection (00=separated, 01=mixed)
1A|05 00 23|00/01|Send/read AF/SQL signal output to ACC-A (00=Main; 01=Sub)
1A|05 00 24|00/01|Send/read AF/SQL signal output to ACC-B (00=Main; 01=Sub)
1A|05 00 25|0000 to 0255|Send/read AF output level to ACC-A (0000=0% to 0255=100%)
1A|05 00 26|0000 to 0255|Send/read AF output level to ACC-B (0000=0% to 0255=100%)
1A|05 00 27|0000 to 0255|Send/read S/P DIF output level (0000=0% to 0255=100%)
1A|05 00 28|0000 to 0255 A|Send/read MOD output level to ACC- (0000=0% to 0255=100%)
1A|05 00 29|0000 to 0255 B|Send/read MOD output level to ACC- (0000=0% to 0255=100%)
1A|05 00 30|0000 to 0255|Send/read S/P DIF MOD output level (0000=0% to 0255=100%)
1A|05 00 31|00 to 08|Send/read MOD input connector dur- ing DATA OFF (00=MIC; 01=ACC-A; 02=ACC-B; 03=MIC/ACC-A; 04=MIC/ACC-B; 05=ACC-A/ACC-B; 06=MIC/ACCA/ ACC-B; 07=S/P DIF, 08=LAN)
1A|05 00 32|00 to 08|Send/read MOD input connector dur- ing DATA1 (00=MIC; 01=ACC-A; 02=ACC-B; 03=MIC/ACC-A; 04=MIC/ACC-B; 05=ACC-A/ACC-B; 06=MIC/ACCA/ ACC-B; 07=S/P DIF, 08=LAN)
1A|05 00 33|00 to 08|Send/read MOD input connector dur- ing DATA2 (00=MIC; 01=ACC-A; 02=ACC-B; 03=MIC/ACC-A; 04=MIC/ACC-B; 05=ACC-A/ACC-B; 06=MIC/ACCA/ ACC-B; 07=S/P DIF, 08=LAN)
1A|05 00 34|00 to 08|Send/read MOD input connector dur- ing DATA3 (00=MIC; 01=ACC-A; 02=ACC-B; 03=MIC/ACC-A; 04=MIC/ACC-B; 05=ACC-A/ACC-B; 06=MIC/ACCA/ ACC-B; 07=S/P DIF, 08=LAN)
1A|05 00 35|00 to 02|Send/read the band selection for oper- ating frequency band signal output to ACC-A (00=MAIN, 01=SUB, 02=TX)
1A|05 00 36|00 to 02|Send/read the band selection for oper- ating frequency band signal output to ACC-A (00=MAIN, 01=SUB, 02=TX)
1A|05 00 37|00/01|Send/read relay type selection (00=Reed, 01=MOS-FET)
1A|05 00 38|00 to 07|Send/read main band’s external meter output selection (00=Auto, 01=S (main), 02=Po, 03=SWR, 04=ALC, 05=COMP, 06=VD, 07=ID)
1A|05 00 39|00 to 07|Send/read sub band’s external meter output selection (00=Auto, 01=S (sub), 02=Po, 03=SWR, 04=ALC, 05=COMP, 06=VD, 07=ID)
1A|05 00 40|0000 to 0255|Send/read main band’s external meter output level (0000=0% to 0255=100%)
1A|05 00 41|0000 to 0255|Send/read sub band’s external meter output level (0000=0% to 0255=100%)
1A|05 00 42|00 to 02|Send/read reference signal in/out set- ting (00=IN, 01=OFF, 02=OUT)
1A|05 00 43|0000 to 0255|Send/read reference signal frequency setting (0000=0% to 0255=100%)
1A|05 00 44|0000 to 0255|Send/read LCD unit backlight bright- ness (0000=0% to 0255=100%)
1A|05 00 45|0000 to 0255|Send/read switch indicator brightness (0000=1 to 0255=100)
1A|05 00 46|00 to 02|Send/read screen image type (00=A, 01=B, 02=C)
1A|05 00 47|00 to 03/07 to 09/10 to 13/14 to 17|Send/read frequency readout font (00=Italic (1), 01=Italic (2),, 07 to 09=02=Italic (3), 03=Italic (4),, 10 to 13=04=Round (1), 05=Round (2),, 14 to 17=06=Round (3), 07=Shadow (1), 08=Shadow (2), 09=Shadow (3), 10=Qubic (1), 11=Qubic (2), 12=Qubic (3), 13=Qubic (4), 14=IC-780 (1), 15=IC-780 (2), 16=IC-780 (3), 17=IC-780 (4)))
1A|05 00 48|00/01|Send/read font for other than fre- quency readout (00=Normal, 01=Slim)
1A|05 00 49|00 to 02|Send/read meter type (00=Standard, 01=Edgewise, 02=Bar)
1A|05 00 50|00/01|Send/read meter type during wide screen or mini scope indication (00=Edgewise, 01=Bar)
1A|05 00 51|00/01|Send/read peak hold set for Bar meter (00=OFF, 01=ON)
1A|05 00 52|00/01|Send/read memory name indication setting (00=OFF, 01=ON)
1A|05 00 53|00/01|Send/read audio peak filter width pop- up indication setting (00=OFF, 01=ON)
1A|05 00 54|00/01|Send/read manual notch width pop-up indication setting (00=OFF, 01=ON)
1A|05 00 55|00/01|Send/read output signal setting for ex- ternal display (00=OFF, 01=ON)
1A|05 00 56|00/01|Send/read synchronous pulse level setting (00=L, 01=H)
1A|05 00 57|00/01|Send/read opening message indica- tion (00=OFF, 01=ON)
1A|05 00 58|see p. 14-11|Send/read opening message contents
1A|05 00 59|20000101/20991231|Send/read date (20000101=1st Jan. 2000 to, 20991231=20991231=31st Dec. 2099))
1A|05 00 60|0000 to 2359|Send/read time (0000=00:00 to 2359=23:59)
1A|05 00 61|00/01|Send/read CLOCK2 function (00=OFF, 01=ON)
1A|05 00 62|see p. 14-10|Send/read offset time for CLOCK2 (240001=–24:00 to 240000=+24:00)
1A|05 00 63|see p. 14-11|Send/read CLOCK2 name (up to 3-character)
1A|05 00 64|00/01|Send/read calibration marker (00=OFF, 01=ON)
1A|05 00 65|00/01|Send/read confirmation beep (00=OFF, 01=ON)
1A|05 00 66|00 to 03|Band edge beep (00=OFF, 01=ON (Beep sounds with a default amateur band), 02=with user setting ON, 03=with user setting/TX limit ON)
1A|05 00 67|0050 to 0200|Send/read main band’s beep audio fre- quency (0050=500 Hz to 0200=2000 Hz)
1A|05 00 68|0050 to 0200|Send/read sub band’s beep audio fre- quency (0050=500 Hz to 0200=2000 Hz)
1A|05 00 69|00/01|Send/read quick dualwatch function (00=OFF, 01=ON)
1A|05 00 70|00/01|Send/read quick split set (00=OFF, 01=ON)
1A|05 00 71|see p. 14-11|Send/read FM split offset –9.999 to +9.999 MHz for HF
1A|05 00 72|see p. 14-11|Send/read FM split offset –9.999 to +9.999 MHz for 50 MHz
1A|05 00 73|00/01|Send/read split lock set (00=OFF, 01=ON)
1A|05 00 74|00/01|Send/read tuner auto start set (00=OFF, 01=ON)
1A|05 00 75|00/01|Send/read PTT tune set (00=OFF, 01=ON)
1A|05 00 76|00/01|Send/read transverter set (00=OFF, 01=ON)
1A|05 00 77|see p. 14-11|Send/read transverter offset
1A|05 00 78|00 to 02|Send/read RTTY mark frequency (00=1275 Hz, 01=1615 Hz, 02=2125 Hz)
1A|05 00 79|00 to 02|Send/read RTTY shift width (00=170 Hz, 01=200 Hz, 02=425 Hz)
1A|05 00 80|00/01|Send/read RTTY keying polarity (00=Normal, 01=Reverse)
1A|05 00 81|00 to 02|Send/read PSK tone frequency (00=1000 Hz, 01=1500 Hz, 02=2000 Hz)
1A|05 00 82|00/01|Send/read speech language (00=English, 01=Japanese)
1A|05 00 83|00/01|Send/read speech speed (00=Slow, 01=Fast)
1A|05 00 84|00/01|Send/read S-level speech (00=OFF, 01=ON) 14-6
1A|05 00 85|00/01|Send/read speech with a mode switch operation (00=OFF, 01=ON)
1A|05 00 86|00/01|Send/read memo pad numbers (00=5 ch, 01=10 ch)
1A|05 00 87|00/01|Send/read main dial function (00=MAIN, 01=MAIN+SUB)
1A|05 00 88|00 to 02|Send/read main dial auto TS (00=OFF, 01=Low, 02=High)
1A|05 00 89|00 to 02|Send/read sub dial auto TS (00=OFF, 01=Low, 02=High)
1A|05 00 90|00/01|Send/read mic. up/down speed (00=Low, 01=High)
1A|05 00 91|00/01|Send/read quick RIT/⊿TX clear func- tion (00=OFF, 01=ON)
1A|05 00 92|00 to 02|Send/read SSB notch operation (00=Auto, 01=Manual, 02=Auto/Manual)
1A|05 00 93|00 to 02|Send/read AM notch operation (00=Auto, 01=Manual, 02=Auto/Manual)
1A|05 00 94|00/01|Send/read DIGI-SEL control function (00=DIGI-SEL, 01=APF)
1A|05 00 95|00/01|Send/read band indication for filter set screen (00=Fix, 01=Auto)
1A|05 00 96|00/01|Send/read SSB/CW synchronous tun- ing function (00=OFF, 01=ON)
1A|05 00 97|00/01|Send/read CW normal side set (00=LSB, 01=USB)
1A|05 00 98|00/01|Send/read band setting for audio out- put from mic. connector (00=MAIN+SUB, 01=SUB)
1A|05 00 99|00/01|Send/read external keypad set for voice memory (00=OFF, 01=ON)
1A|05 01 00|00/01|Send/read external keypad set for keyer memory (00=OFF, 01=ON)
1A|05 01 01|00/01|Send/read CI-V transceive set (00=OFF, 01=ON)
1A|05 01 02|00/01|Send/read RS-232C function (00=CI-V, 01=Decode)
1A|05 01 03|00 to 04|Send/read RS-232C decode speed (00=300, 01=1200, 02=4800, 03=9600, 04=19200)
1A|05 01 04|00 to 10|Send/read keyboard type (00=English, 01=Japanese, 02=United Kingdom, 03=French, 04=French (Canadian), 05=German, 06=Portuguese, 07=Portuguese (Bra- zilian), 08=Spanish, 09=Spanish (Latin American), 10=Italian)
1A|05 01 05|0010 to 0100|Send/read keyboard repeat delay (0010=100 msec., 0100=1000 msec.; 50 msec. steps)
1A|05 01 06|00 to 31|Send/read keyboard repeat rate (00=2.0 cps to 31=30.0 cps)
1A|05 01 07||Send/read IP address set (0000000000000001=0.0.0.1 to 0255 025502550254=255.255.255.254)
1A|05 01 08|01 to 30|Send/read subnet mask (01=128.0.0.0 to 30=255.255.255.252)
1A|05 01 09|00/01|Send/read scope indication during TX (00=OFF, 01=ON)
1A|05 01 10|00/01|Send/read scope max. hold (00=OFF, 01=ON)
1A|05 01 11|00 to 02|Send/read scope center frequency set (00=Filter center, 01=Carrier point center, 02=Carrier point center (Abs. Freq.))
1A|05 01 12|see p. 14-11|Send/read waveform color for receiv- ing signal
1A|05 01 13|see p. 14-11|Send/read waveform color for max. hold
1A|05 01 14|00 to 02|Send/read scope sweep speed for ±2.5 kHz span (00=Slow, 01=Mid., 02=Fast)
1A|05 01 15|00 to 02|Send/read scope sweep speed for ±5 kHz span (00=Slow, 01=Mid., 02=Fast)
1A|05 01 16|00 to 02|Send/read scope sweep speed for ±10 kHz span (00=Slow, 01=Mid., 02=Fast)
1A|05 01 17|00 to 02|Send/read scope sweep speed for ±25 kHz span (00=Slow, 01=Mid., 02=Fast)
1A|05 01 18|00 to 02|Send/read scope sweep speed for ±50 kHz span (00=Slow, 01=Mid., 02=Fast)
1A|05 01 19|00 to 02|Send/read scope sweep speed for ±100 kHz span (00=Slow, 01=Mid., 02=Fast)
1A|05 01 20|00 to 02|Send/read scope sweep speed for ±250 kHz span (00=Slow, 01=Mid., 02=Fast)
1A|05 01 21|see p. 14-11|Send/read scope edge frequencies for 0.03 to 1.60 MHz band
1A|05 01 22|see p. 14-11|Send/read scope edge frequencies for 1.60 to 2.00 MHz band
1A|05 01 23|see p. 14-11|Send/read scope edge frequencies for 2.00 to 6.00 MHz band
1A|05 01 24|see p. 14-11|Send/read scope edge frequencies for 6.00 to 8.00 MHz band
1A|05 01 25|see p. 14-11|Send/read scope edge frequencies for 8.00 to 11.00 MHz band
1A|05 01 26|see p. 14-11|Send/read scope edge frequencies for 11.00 to 15.00 MHz band
1A|05 01 27|see p. 14-11|Send/read scope edge frequencies for 15.00 to 20.00 MHz band
1A|05 01 28|see p. 14-11|Send/read scope edge frequencies for 20.00 to 22.00 MHz band
1A|05 01 29|see p. 14-11|Send/read scope edge frequencies for 22.00 to 26.00 MHz band
1A|05 01 30|see p. 14-11|Send/read scope edge frequencies for 26.00 to 30.00 MHz band
1A|05 01 31|see p. 14-11|Send/read scope edge frequencies for 30.00 to 45.00 MHz band
1A|05 01 32|see p. 14-11|Send/read scope edge frequencies for 45.00 to 60.00 MHz band
1A|05 01 33|00/01|Send/read auto voice monitor set (00=OFF, 01=ON)
1A|05 01 34|03 to 10|Send/read voice memory short play time (03=3 sec. to 10=10 sec.)
1A|05 01 35|05 to 30|Send/read voice memory normal re- cord time (05= 5 sec. to 30=30 sec.)
1A|05 01 36|00 to 04|Send/read contest number style (00=Normal, 01=190->ANO, 02=190->ANT, 03=90->NO, 04=90->NT)
1A|05 01 37|01 to 04|Send/read count up trigger channel (01=M1, 02=M2, 03=M3, 04=M4)
1A|05 01 38|0001 to 9999|Send/read present number (0001=1, 9999=9999)
1A|05 01 39|01 to 60|Send/read CW keyer repeat time (01=1 sec. to 60=60 sec.)
1A|05 01 40|28 to 45|Send/read CW keyer dot/dash ratio (28=1:1:2.8 to 45=1:1:4.5)
1A|05 01 41|00 to 03|Send/read rise time (00=2 msec., 01=4 msec., 02=6 msec., 03=8 msec.)
1A|05 01 42|00/01|Send/read paddle polarity (00=Normal, 01=Reverse)
1A|05 01 43|00 to 02|Send/read keyer type (00=Straight, 01=Bug-key, 02=ELEC-Key)
1A|05 01 44|00/01|Send/read mic. up/down keyer set (00=OFF, 01=ON)
1A|05 01 45|00/01|Send/read RTTY decode USOS (00=OFF, 01=ON)
1A|05 01 46|00/01|Send/read RTTY decode new line code (00=CR,LF,CR+LF, 01=CR+LF)
1A|05 01 47|00 to 02|Send/read RTTY diddle (00=OFF, 01=Blank, 02=LTRS (Letter code))
1A|05 01 48|00/01|Send/read RTTY TX USOS (00=OFF, 01=ON)
1A|05 01 49|00/01|Send/read RTTY auto CR+LF by TX (00=OFF, 01=ON)
1A|05 01 50|00/01|Send/read RTTY time stamp set (00=OFF, 01=ON)
1A|05 01 51|00/01|Send/read clock selection for time stamp (0=Local time, 1=CLOCK2)
1A|05 01 52|00/01|Send/read frequency stamp (00=OFF, 01=ON)
1A|05 01 53|see p. 14-11|Send/read received text font color
1A|05 01 54|see p. 14-11|Send/read transmitted text font color
1A|05 01 55|see p. 14-11|Send/read time stamp text font color
1A|05 01 56|see p. 14-11|Send/read text font color in TX buffer
1A|05 01 57|00/01|Send/read PSK time stamp set (00=OFF, 01=ON)
1A|05 01 58|00/01|Send/read clock selection for time stamp (00=Local time, 01=Clock 2)
1A|05 01 59|00/01|Send/read frequency stamp (00=OFF, 01=ON)
1A|05 01 60|see p. 14-11|Send/read received text font color for PSK decoder
1A|05 01 61|see p. 14-11|Send/read transmitted text font color (PSK)
1A|05 01 62|see p. 14-11|Send/read time stamp text font color (PSK)
1A|05 01 63|see p. 14-11|Send/read text font color in TX buffer (PSK)
1A|05 01 64|00/01|Send/read scan speed (00=Low, 01=High)
1A|05 01 65|00/01|Send/read scan resume (00=OFF, 01=ON)
1A|05 01 66|see p. 14-12|(see p. 14-12=Send/read antenna selection for 0.03, to=1.60 MHz band)
1A|05 01 67|see p. 14-12|(see p. 14-12=Send/read antenna selection for 1.60, to=2.00 MHz band)
1A|05 01 68|see p. 14-12|(see p. 14-12=Send/read antenna selection for 2.00, to=6.00 MHz band)
1A|05 01 69|see p. 14-12|(see p. 14-12=Send/read antenna selection for 6.00, to=8.00 MHz band)
1A|05 01 70|see p. 14-12|(see p. 14-12=Send/read antenna selection for 8.00, to=11.00 MHz band)
1A|05 01 71|see p. 14-12|(see p. 14-12=Send/read antenna selection for 11.00, to=15.00 MHz band)
1A|05 01 72|see p. 14-12|(see p. 14-12=Send/read antenna selection for 15.00, to=20.00 MHz band)
1A|05 01 73|see p. 14-12|(see p. 14-12=Send/read antenna selection for 20.00, to=22.00 MHz band)
1A|05 01 74|see p. 14-12|(see p. 14-12=Send/read antenna selection for 22.00, to=26.00 MHz band)
1A|05 01 75|see p. 14-12|(see p. 14-12=Send/read antenna selection for 26.00, to=30.00 MHz band)
1A|05 01 76|see p. 14-12|(see p. 14-12=Send/read antenna selection for 30.00, to=45.00 MHz band)
1A|05 01 77|see p. 14-12|(see p. 14-12=Send/read antenna selection for 45.00, to=60.00 MHz band)
1A|05 01 78|00/01|Send/read antenna temporary mem- ory set (00=OFF, 01=ON)
1A|05 01 79|00 to 02|Send/read antenna selection (00=OFF, 01=Manual, 02=Auto)
1A|05 01 80|00/01|Send/read usage for ANT2 (00=OFF, 01=TX/RX)
1A|05 01 81|00/01|Send/read usage for ANT3 (00=OFF, 01=TX/RX)
1A|05 01 82|00 to 02|Send/read usage for ANT4 (00=OFF, 01=TX/RX, 02= RX)
1A|05 01 83|00 to 20|Send/read VOX delay (00=0.0 sec. to 20=2.0 sec.)
1A|05 01 84|00 to 03|Send/read VOX voice delay (00=OFF, 01=Short, 02=Mid., 03=Long)
1A|05 01 85|00 to 09|Send/read NB depth (00=1 to 09=10)
1A|05 01 86|0000 to 0255|Send/read NB width (0000=1 to 0255=100)
1A|05 01 87|00 to 03|Send/read screen saver set (00=OFF, 01=15 min., 02=30 min., 03=60 min.)
1A|05 01 88|00 to 02|Set/read screen saver type (00=Bound, 01=Rotation, 02=Twist)
1A|05 01 89|00 to 02|Set/read meter response setting (00=SLOW, 01=MID, 02=FAST)
1A|05 01 90|00 to 03|Set/read FFT scope averaging set for RTTY decoder (00=OFF, 01=2, 02=3, 03=4)
1A|05 01 91|see p. 14-11|Set/read FFT scope waveform color set for RTTY decoder
1A|05 01 92|00 to 03|Set/read FFT scope averaging set for PSK decoder (00=OFF, 01=2, 02=3, 03=4)
1A|05 01 93|see p. 14-11|Set/read FFT scope waveform color set for PSK decoder
1A|05 01 94|00/01|Set/read PSK AFC function tuning range (00=±8 Hz, 01=±15 Hz)
1A|05 01 95|00/01|Set/read APF type (00=SHARP, 01=SOFT)
1A|05 01 96|00/01|Send/read external keypad set for RTTY memory (00=OFF, 01=ON)
1A|05 01 97|00/01|Send/read external keypad set for PSK memory (00=OFF, 01=ON)
1A|05 01 98|00/01|Voice memory transmission set for [F1]–[F4] on the keyboard (00=OFF, 01=ON)
1A|05 01 99|00/01|Memory keyer transmission set for [F1]–[F4] on the keyboard (00=OFF, 01=ON)
1A|05 02 00|00 to 05|Send/read (00=time-out timer OFF, 01=3 min. time-out timer, 02=5 min. time-out timer, 03=10 min. time-out timer, 04=20 min. time-out timer, 05=30 min. time-out timer)
1A|05 02 01|00 to 06|Send/read APF AF level. (00=0 dB to 06=+6dB) 14-8
1A|05 02 02|0000 to 0255|Send/read LAN MOD output level (0000=0% to 0255=100%)
1A|05 02 03|00 to 05|Send/read the TX Delay setting (HF) (00=OFF, 01=10 ms, 02=15 ms, 03=20 ms, 04=25 ms, 05=30 ms)
1A|05 02 04|00 to 05|Send/read the TX Delay setting (50M) (00=OFF, 01=10 ms, 02=15 ms, 03=20 ms, 04=25 ms, 05=30 ms)
1A|05 02 05|00/01|Send/read the Shutdown function. (00=Shutdown, 01=Standby/Shut- down)
1A|05 02 06|0000 to 0223|Send/read the transceive CI-V Ad- dress for LAN to REMOTE in hexadec- imal code. (0000=00h to 0223=DFh)
1A|05 02 07||Send/read the default gateway set (0000000000000001=0.0.0.1 to 0255 025502550254=255.255.255.254, or FF=Blank)
1A|05 02 08|00/01|Send/read the remote control capabil- ity. (00=OFF, 01=ON)
1A|05 02 09|000001 to 065535|Send/read the control port setting by accessing from internet. (000001=1 to 065535=65535)
1A|05 02 10|000001 to 065535|Send/read the serial port setting by accessing from internet. (000001=1 to 065535=65535)
1A|05 02 11|000001 to 065535|Send/read the audio port setting by accessing from internet. (000001=1 to 065535=65535)
1A|05 02 12|00/01|Send/read the internet access line setting. (00=FTTH (Fiber To The Home), 01=ADSL/CATV)
1A|05 02 13|see p. 14-13|Send/read Network radio name (up to 16-character)
1A|05 02 14|00 to 04|Send/read the maximum AF sample rates for remote stations. (00=8 kHz, 01=12 kHz, 02=16 kHz, 03=24 kHz, 04=48 kHz)
1A|05 02 15|00 to 02|Send/read the AF codecs for remote stations. (00=LPCM 8bit, 01=LPCM 8bit, u-law 8bit, 02=LPCM 8bit, u-law 8bit, LPCM 16bit)
1A|05 02 16|00/01|Send/read the stereo operation capa- bility for remote stations. (00=1ch, 01=2ch)
1A|05 02 17|00/01|Send/read the network TX audio set- ting for remote stations. (00=OFF, 01=ON)
1A|05 02 18|00 to 04|Send/read the maximum modulation sample rates for remote stations. (00=8 kHz, 01=12 kHz, 02=16 kHz, 03=24 kHz, 04=48 kHz)
1A|05 02 19|00 to 02|Send/read the modulation codecs for remote stations. (00=LPCM 8bit, 01=LPCM 8bit, u-law 8bit, 02=LPCM 8bit, u-law 8bit, LPCM 16bit)
1A|05 02 20|00/01|Send/read the waveform outline indi- cation on the spectrum scope. (00=Fill, 01=Fill+Line)
1A|05 02 21|see p. 14-11|Send/read the waveform outline color for receiving signal.
1A|05 02 22|00/01|Send/read the waterfall display on the Spectrum scope. (00=OFF, 01=ON)
1A|05 02 23|00 to 07|Send/read the peak color level for dis- playing the waterfall. 00=Grid 1, 01=Grid 2, 02=Grid 3, 03=Grid 4, 04=Grid 5, 05=Grid 6, 06=Grid 7, 07=Grid 8
1A|05 02 24|00/01|Send/read waveform type on the Audio FFT scope. (00=Fill, 01=Line)
1A|05 02 25|see p. 14-11|Send/read waveform color for Audio FFT scope.
1A|05 02 26|00/01|Send/read the waterfall display on the Audio FFT scope. (00=OFF, 01=ON)
1A|05 02 27|see p. 14-11|Send/read waveform color for Audio Oscilloscope scope.
1A|05 02 28|00/01|Send/read the voice 1st menu. (00=VOICE-Root, 01=VOICE-PLAY)
1A|05 02 29|01 to 15|Send/read the repeat interval to trans- mit the recorded voice audio. (01=1 sec. to 15=15 sec.)
1A|05 02 30|00/01|Send/read the QSO recording device setting. (00=CF memory card, 01=USB flash drive)
1A|05 02 31|00/01|Send/read the recording mode. (00=TX&RX, 01=RX Only)
1A|05 02 32|00/01|Send/read the squelch status for the RX voice audio recording (00=Always, 01=Squelch Auto)
1A|05 02 33|00/01|Send/read the QSO audio record file Split function setting. (00=OFF, 01=ON)
1A|05 02 34|00/01|Send/read the PTT Automatic Record- ing function setting. (00=OFF, 01=ON)
1A|05 02 35|00 to 03|Send/read QSO PLAY Skip time. (00=3 sec., 01=5 sec., 02=10 sec., 03=30 sec.)
1A|05 02 36|00/01|Send/read command to to out- put the antenna controller status (fre- quency and so on) from [REMOTE]. (00=disable, 01=enable)
1A|06|see p. 14-11|Send/read DATA mode with filter set
1A|07|00 to 02|WIDE selection for SSB transmit bandwidth, (01=MID selection for SSB transmit band- width, 02=NAR selection for SSB transmit band- width)
1A|08|00/01|selection for DSP filter type (00=SHARP, 01=SOFT)
1A|09|02 to 06|(00 3=kHz roofing filter selection, 01 6=kHz roofing filter selection, 02=15 kHz roofing filter selection)
1A|0A|00 to 02|selection for manual notch width (00=WIDE, 01=MID, 02=NAR)
1B|00|see p. 14-11|Send/read repeater tone frequency
1B|01|see p. 14-11|Set/read TSQL tone frequency
1C|00|00/01|Send/read transceiver’s status When “CI-V Output (for ANT)” (Com- mand: 1C 04) is set to “ON,” automati- cally outputs when changed. (00=(RX)., 01=(TX).)
1C|01|00 to 02|Antenna tuner OFF (through), (01=Antenna tuner ON, 02=Tuning)
1C|02|00/01|Send/read transmit frequency moni- tor setting (00=OFF, 01=ON)
1C|03|see p. 14-10|Read transmit frequency. When “CI-V Output (for ANT)” (Com- mand: 1C 04) is set to “ON,” automati- cally outputs when changed.
1C|04|00/01|Send/read command to to out- put the antenna controller status (fre- quency and so on) from [REMOTE]. (00=disable, 01=enable)
1E|00|none|Read number of available TX fre- quency band
1E|01|see p. 14-12|Read TX band edge frequencies
1E|02|none|Read number of user-set TX fre- quency band
1E|03|see p. 14-12|Send/read user-set TX band edge fre- quencies
21|00|see p. 14-12|Send/read RIT frequency.
21|01|00/01|Send/read RIT setting. (00=OFF, 01=ON)
21|02|00/01|Send/read ∂TX setting. (00=OFF, 01=ON)
25||see p. 14-14|Send/read the Main or Sub band fre- quency.
26||see p. 14-14|Send/read the Main or Sub band op- erating mode and filter.
";
        const string T_ic7851 = @"
00||see p. 18-11|Send frequency data (transceive)
01||see p. 18-11|Send mode data (transceive)
02||see p. 18-13|Read band edge frequencies
03||see p. 18-11|Read operating frequency
04||see p. 18-11|Read operating mode
05||see p. 18-11|Set operating frequency
06||see p. 18-11|Operating mode selection for transceive
07||none|Select VFO mode
07|B0|none|Exchange the Main and Sub bands
07|B1|none|Equalize the Main and Sub bands
07|C2|00/01|Send/read the dualwatch setting (00=OFF, 01=ON)
07|C0|none|Turn the dualwatch OFF
07|C1|none|Turn the dualwatch ON
07|D2|00/01|Send/read is also usable for only setting. (00=Main band selection * Sub command, D0,, 01=Sub band selection * Sub command, D1,)
07|D0|none|Select main band
07|D1|none|Select sub band
08||0001 to 0099/0100/0101|Select (0001 to 0099=memory channel (0001=M-CH01, 0099=M-CH99), 0100=program scan edge channel P1, 0101=program scan edge channel P2)
09||none|Memory write
0A||none|Memory to VFO
0B||none|Memory clear
0E|00|none|Scan stop
0E|01|none|Programmed/memory scan start
0E|02|none|Programmed scan start
0E|03|none|∂F scan start
0E|12|none|Fine programmed scan start
0E|13|none|Fine ∂F scan start
0E|22|none|Memory scan start
0E|23|none|Select memory scan start
0E|A1|none|Select ∂F scan span ±5 kHz
0E|A2|none|Select ∂F scan span ±10 kHz
0E|A3|none|Select ∂F scan span ±20 kHz
0E|A4|none|Select ∂F scan span ±50 kHz
0E|A5|none|Select ∂F scan span ±100 kHz
0E|A6|none|Select ∂F scan span ±500 kHz
0E|A7|none|Select ∂F scan span ±1 MHz
0E|B0|none|Set as non-select channel
0E|B1|01 to 03|Set as select channel (01=“★1”, 02=“★2”, 03=“★3”)
0E|B2|00 to 03|Set for select memory scan (00=“ALL”, 01=“★1”, 02=“★2”, 03=“★3”)
0E|D0|none|Set scan resume OFF
0E|D3|none|Set scan resume ON
0F||00/01|Read split setting (00=OFF, 01=ON)
0F|00|none|Turn the split function OFF
0F|01|none|Turn the split function ON
10||00 to 08|Send/read (00=tuning step OFF, 01=100 Hz tuning step, 02=1 kHz tuning step, 03=5 kHz tuning step, 04=9 kHz tuning step, 05=10 kHz tuning step, 06=12.5 kHz tuning step, 07=20 kHz tuning step, 08=25 kHz tuning step)
11||00 to 21|Send/read (00=attenuator OFF, 03=3 dB attenuator, 06=6 dB attenuator, 09=9 dB attenuator, 12=12 dB attenuator, 15=15 dB attenuator, 18=18 dB attenuator, 21=21 dB attenuator)
12|00|00/01|Select/read ANT1 selection (00=RX ANT OFF; 01=RX ANT ON)
12|01|00/01|Select/read ANT2 selection (00=RX ANT OFF; 01=RX ANT ON)
12|02|00/01|Select/read ANT3 selection (00=RX ANT OFF; 01=RX ANT ON)
12|03|00|Select/read ANT4 selection (00=RX ANT OFF; fix)
13|00|none|Announce all data with voice synthesizer
13|01|none|Announce frequency and S-meter level with voice synthesizer
13|02|none|Announce receive mode with voice synthesizer
14|01|0000 to 0255|Send/read [AF] level (0000=max. CCW, 0255=max. CW)
14|02|0000 to 0255|Send/read [RF] level (0000=max. CCW, 0255=max. CW)
14|03|0000 to 0255|Send/read [SQL] level (0000=max. CCW, 0255=max. CW)
14|05|0000 to 0255|Send/read [APF] position (0000=Pitch–550 Hz, 0128=Pitch, 0255=Pitch+550 Hz; 10 Hz steps)
14|06|0000 to 0255|Send/read [NR] level (0000=0%, 0255=100%)
14|07|0000 to 0255|Send/read inner [TWIN PBT] position ( 0000=max. CCW, 0128=center, 0255=max. CW)
14|08|0000 to 0255|Send/read outer [TWIN PBT] position ( 0000=max. CCW, 0128=center, 0255=max. CW)
14|09|0000 to 0255|Send/read CW pitch ( 0000=300 Hz, 0128=600 Hz, 0255=900 Hz; 5 Hz steps)
14|0A|0000 to 0255|Send/read [RF PWR] position (0000=max. CCW, 0255=max. CW)
14|0B|0000 to 0255|Send/read [MIC] position (0000=max. CCW, 0255=max. CW)
14|0C|0000 to 0255|Send/read [KEY SPEED] level (0000=6 wpm, 0255=48 wpm)
14|0D|0000 to 0255|Send/read [NOTCH] position ( 0000=max. CCW, 0128=center, 0255=max. CW)
14|0E|0000 to 0255|Send/read COMP level (0000=0, 0255=10)
14|0F|0000 to 0255|Send/read [DELAY] position (0000=2.0d, 0255=13.0d)
14|11|0000 to 0255|Send/read [AGC] level (0000=max. CCW to 0255=max. CW)
14|12|0000 to 0255|Send/read NB level (0000=0%, 0255=100%)
14|13|0000 to 0255|Send/read [DIGI-SEL] position (0000=max. CCW to 0255=max. CW)
14|14|0000 to 0255|Send/read DRIVE gain (0000=0%, 0255=100%)
14|15|0000 to 0255|Send/read Monitor gain (0000=0%, 0255=100%)
14|16|0000 to 0255|Send/read VOX gain (0000=0%, 0255=100%)
14|17|0000 to 0255|Send/read Anti VOX gain (0000=0%, 0255=100%)
14|18|0000 to 0255|Send/read [CONTRAST] position (0000=max. CCW to 0255=max. CW)
14|19|0000 to 0255|Send/read BRIGHT level (0000=0%, 0255=100%)
15|01|00/01|Read noise or S-meter squelch status (00=1 (squelch close), 01=(squelch open))
15|02|0000 to 0255|Read S-meter level (0000=S0, 0120=S9, 0241=S9+60 dB)
15|05|00/01|Read various squelch (tone squelch, and so on) status (squelch (00=close), (01=open))
15|11|0000 to 0255|Read RF power meter (0000=0 W, 0143=100 W, 0213=200 W)
15|12|0000 to 0255|Read SWR meter ( 0000=SWR1.0, 0048=SWR1.5, 0080=SWR2.0, 0120=SWR3.0)
15|13|0000 to 0255|Read ALC meter (0000=0, 0120=Max.)
15|14|0000 to 0255|Read COMP meter (0000=0 dB, 0130=15 dB, 0241=30 dB)
15|15|0000 to 0255|Read VD meter 1 (0151=44 V, 0180=48 V, 0211=52 V)
15|16|0000 to 0255|Read ID meter 1 ( 0000=0 A, 0165=10 A, 0241=15 A)
16|02|00 to 02|Preamp (00=OFF, 01=1 ON, 02=2 ON)
16|12|00 to 03|AGC selection (00=OFF, 01=FAST, 02=MID, 03=SLOW)
16|22|00/01|Noise blanker (00=OFF, 01=ON)
16|32|00 to 03|Audio peak filter (00=OFF, 01=WIDE ON (320 Hz is selected when SHARP APF is set), 02=MID ON (160 Hz is selected when SHARP APF is set), 03=NAR ON (80 Hz is selected when SHARP APF is set))
16|40|00/01|Noise reduction (00=OFF, 01=ON)
16|41|00/01|Auto notch function (00=OFF, 01=ON)
16|42|00/01|Repeater tone (00=OFF, 01=ON)
16|43|00/01|Tone squelch (00=OFF, 01=ON)
16|44|00/01|Speech compressor (00=OFF, 01=ON)
16|45|00/01|Monitor function (00=OFF, 01=ON)
16|46|00/01|VOX function (00=OFF, 01=ON)
16|47|00 to 02|BK-IN function OFF, (01=Semi BK-IN function ON, 02=Full BK-IN function ON)
16|48|00/01|Manual notch function (00=OFF, 01=ON)
16|4C|00/01|VSC function (00=OFF, 01=ON)
16|4D|00/01|AGC VR function (00=OFF, 01=ON)
16|4E|00/01|DIGI-SEL function (00=OFF, 01=ON)
16|4F|00/01|Twin peak filter (00=OFF, 01=ON ( Can be turned ON only when Mark and Shift * are set to 2125 Hz and 170 Hz, respectively))
16|50|00/01|Dial lock function (00=OFF, 01=ON)
16|53|00 to 02|ANT-RX I/O setting (00=OFF, 01=“A”, 02=“B”)
16|55|00 to 03|kHz roofing filter selection (00=15, 01=6, 02=3, 03=1.2)
16|56|00/01|selection for DSP filter type (00=SHARP, 01=SOFT)
16|57|00 to 02|selection for manual notch width (00=WIDE, 01=MID, 02=NAR)
16|58|00 to 02|selection for SSB transmit bandwidth (00=WIDE, 01=MID, 02=NAR)
16|5E|00/01|Main/Sub band tracking function (00=OFF, 01=ON)
17||see p. 18-13|Send CW messages
18|00|none|Turn OFF the transceiver
18|01|none|Turn ON the transceiver
19|00|none|Read the transceiver ID
1A|00|see p. 18-12|Send/read memory contents
1A|01|see p. 18-11|Send/read band stacking register contents
1A|02|see p. 18-11|Send/read memory keyer contents
1A|03|00 to 49|Send/read the selected filter width ( AM: 00=200 Hz to 49=10 kHz; Other than AM: 00=50 Hz to 31=2700 Hz/40=3600 Hz)
1A|04|00 to 13|Send/read the selected AGC time constant ( 00=OFF, AM: 01=0.1 sec. to 13=6.0 sec., SSB, CW, RTTY, PSK: 01=0.3 sec. to 13=6.0/8.0 sec.)
1A|05 00 01|see p. 18-12|Send/read SSB RX HPF/LPF settings
1A|05 00 02|00 to 10|Send/read SSB RX Tone (Bass) level (00 =–5 to 10=+5)
1A|05 00 03|00 to 10|Send/read SSB RX Tone (Treble) level (00=–5 to 10=+5)
1A|05 00 04|see p. 18-12|Send/read AM RX HPF/LPF settings
1A|05 00 05|00 to 10|Send/read AM RX Tone (Bass) level (00 =–5 to 10=+5)
1A|05 00 06|00 to 10|Send/read AM RX Tone (Treble) level (00=–5 to 10=+5)
1A|05 00 07|see p. 18-12|Send/read FM RX HPF/LPF settings
1A|05 00 08|00 to 10|Send/read FM RX Tone (Bass) level (00 =–5 to 10=+5)
1A|05 00 09|00 to 10|Send/read FM RX Tone (Treble) level (00=–5 to 10=+5)
1A|05 00 10|see p. 18-12|Send/read CW RX HPF/LPF settings
1A|05 00 11|see p. 18-12|Send/read RTTY RX HPF/LPF settings
1A|05 00 12|see p. 18-12|Send/read PSK RX HPF/LPF settings
1A|05 00 13|00 to 10|Send/read SSB TX Tone (Bass) level (00 =–5 to 10=+5)
1A|05 00 14|00 to 10|Send/read SSB TX Tone (Treble) level (00=–5 to 10=+5)
1A|05 00 15|00 to 10|Send/read AM TX Tone (Bass) level (00 =–5 to 10=+5)
1A|05 00 16|00 to 10|Send/read AM TX Tone (Treble) level (00=–5 to 10=+5)
1A|05 00 17|00 to 10|Send/read FM TX Tone (Bass) level (00 =–5 to 10=+5)
1A|05 00 18|00 to 10|Send/read FM TX Tone (Treble) level (00=–5 to 10=+5)
1A|05 00 19|see p. 18-13|Send/read SSB TX bandwidth for wide
1A|05 00 20|see p. 18-13|Send/read SSB TX bandwidth for mid.
1A|05 00 21|see p. 18-13|Send/read SSB TX bandwidth for narrow
1A|05 00 22|0000 to 0255|Send/read speech level (0000=0%, 0255=100%)
1A|05 00 23|0000 to 0255|Send/read CW side tone gain (0000=0% to 0255=100%)
1A|05 00 24|00/01|Send/read CW side tone gain limit (00=OFF, 01=ON)
1A|05 00 25|00 to 06|Send/read audio output level at APF ON (00=0 dB, 06=+6 dB)
1A|05 00 26|0000 to 0255|Send/read beep gain (0000=min. to 0255=max.)
1A|05 00 27|00/01|Send/read beep gain limit (00=OFF, 01=ON)
1A|05 00 28|00 to 30|Send/read headphones output ratio for the volume level (00=–15 dB to 30=+15 dB)
1A|05 00 29|00/01|Send/read headphone output selection (00=separated, 01=mixed)
1A|05 00 30|00/01|Send/read AF/SQL signal output to ACC-A (00=MAIN; 01=SUB)
1A|05 00 31|00/01|Send/read AF/SQL signal output to ACC-B (00=MAIN; 01=SUB)
1A|05 00 32|00/01|Send/read AF/IF signal output to ACC-A (00=AF; 01=IF)
1A|05 00 33|00/01|Send/read the band selection for AF/IF signa output to ACC-A (While holding down [XFC] during split frequency operation) (00=Main band, 01=Sub band)
1A|05 00 34|0000 to 0255|Send/read AF output level to ACC-A (0000=0% to 0255=100%)
1A|05 00 35|00/01|Send/read squelch function for the AF signal output to ACC-A (00=OFF (Open), 01=ON)
1A|05 00 36|00/01|Send/read voice synthesizer and beep outpu setting to ACC-A (when audio output is set) (00=OFF, 01=ON)
1A|05 00 37|0000 to 0255|Send/read IF signal output level to ACC-A (0000=0%, 0255=100%)
1A|05 00 38|00/01|Send/read AF/IF signal output to ACC-B (00=AF; 01=IF)
1A|05 00 39|00/01|Send/read the band selection for AF/IF signa output to ACC-B (While holding down [XFC] during split frequency operation) (00=Main band, 01=Sub band)
1A|05 00 40|0000 to 0255|Send/read AF output level to ACC-B (0000=0% to 0255=100%)
1A|05 00 41|00/01|Send/read squelch function for the AF signal output to ACC-B (00=OFF (Open), 01=ON)
1A|05 00 42|00/01|Send/read voice synthesizer and beep outpu setting to ACC-B (when audio output is set) (00=OFF, 01=ON)
1A|05 00 43|0000 to 0255|Send/read IF signal output level to ACC-B (0000=0%, 0255=100%)
1A|05 00 44|00/01|Send/read AF/IF signal output to S/P DIF (00=AF, 01=IF)
1A|05 00 45|00/01|Send/read the band selection for AF/IF signa output to S/P DIF (While holding down [XFC] during split frequency operation) (00=Main band, 01=Sub band)
1A|05 00 46|0000 to 0255|Send/read AF output level to S/P DIF (0000=0% to 0255=100%)
1A|05 00 47|00/01|Send/read squelch function for the AF signal output to S/P DIF (00=OFF (Open), 01=ON)
1A|05 00 48|00/01|Send/read voice synthesizer and beep outpu setting to S/P DIF (when audio output is set) (00=OFF, 01=ON)
1A|05 00 49|0000 to 0255|Send/read IF signal output level to S/P DIF (0000=0%, 0255=100%)
1A|05 00 50|00/01|Send/read AF/IF signal output to USB B (00=AF, 01=IF)
1A|05 00 51|00/01|Send/read the band selection for AF/IF signa output to USB B (While holding down [XFC] during split frequency operation) (00=Main band, 01=Sub band)
1A|05 00 52|0000 to 0255|Send/read AF output level to USB B (0000=0% to 0255=100%)
1A|05 00 53|00/01|Send/read squelch function for the AF signal output to USB B (00=OFF (Open), 01=ON)
1A|05 00 54|00/01|Send/read voice synthesizer and beep output setting to USB B (when audio output is set) (00=OFF, 01=ON)
1A|05 00 55|0000 to 0255|Send/read IF signal output level to USB B (0000=0%, 0255=100%)
1A|05 00 56|00/01|Send/read AF/IF signal output to LAN (00=AF, 01=IF)
1A|05 00 57|00/01|Send/read the band selection for AF/IF signal output to LAN (While holding down [XFC] during split frequency operation) (00=Main band, 01=Sub band)
1A|05 00 58|0000 to 0255|Send/read MOD input level from ACC-A (0000=0% to 0255=100%)
1A|05 00 59|0000 to 0255|Send/read MOD input level from ACC-B (0000=0% to 0255=100%)
1A|05 00 60|0000 to 0255|Send/read MOD input level from S/P DIF (0000=0% to 0255=100%)
1A|05 00 61|0000 to 0255|Send/read MOD input level from USB B (0000=0% to 0255=100%)
1A|05 00 62|0000 to 0255|Send/read MOD input level from LAN (0000=0% to 0255=100%)
1A|05 00 63|00 to 10|Send/read MOD input connector during DATA OFF ( 00=MIC, 01=ACC-A, 02=ACC-B, 03=MIC/ ACC-A, 04=MIC/ACC-B, 05=ACC-A/ACC- B, 06=MIC/ACCA/ACC-B, 07=S/P DIF, 08=USB, 09=LAN, 10=MIC/USB)
1A|05 00 64|00 to 10|Send/read MOD input connector during DATA1 ( 00=MIC, 01=ACC-A, 02=ACC-B, 03=MIC/ ACC-A, 04=MIC/ACC-B, 05=ACC-A/ACC- B, 06=MIC/ACCA/ACC-B, 07=S/P DIF, 08=USB, 09=LAN, 10=MIC/USB)
1A|05 00 65|00 to 10|Send/read MOD input connector during DATA2 ( 00=MIC, 01=ACC-A, 02=ACC-B, 03=MIC/ ACC-A, 04=MIC/ACC-B, 05=ACC-A/ACC- B, 06=MIC/ACCA/ACC-B, 07=S/P DIF, 08=USB, 09=LAN, 10=MIC/USB)
1A|05 00 66|00 to 10|Send/read MOD input connector during DATA3 ( 00=MIC, 01=ACC-A, 02=ACC-B, 03=MIC/ ACC-A, 04=MIC/ACC-B, 05=ACC-A/ACC- B, 06=MIC/ACCA/ACC-B, 07=S/P DIF, 08=USB, 09=LAN, 10=MIC/USB)
1A|05 00 67|00 to 02|Send/read the band selection for operating frequency band signal output to ACC-A (00=MAIN, 01=SUB, 02=TX)
1A|05 00 68|00 to 02|Send/read the band selection for operating frequency band signal output to ACC-B (00=MAIN, 01=SUB, 02=TX)
1A|05 00 69|00/01|Send/read relay type selection (00=Reed, 01=MOS-FET)
1A|05 00 70|00 to 07|Send/read the Main band’s external meter output selection ( 00=Auto, 01=S (Main), 02=Po, 03=SWR, 04=ALC, 05=COMP, 06=VD, 07=ID)
1A|05 00 71|00 to 07|Send/read the Sub band’s external meter output selection ( 00=Auto, 01=S (Sub), 02=Po, 03=SWR, 04=ALC, 05=COMP, 06=VD, 07=ID)
1A|05 00 72|0000 to 0255|Send/read the Main band’s external meter output level (0000=0% to 0255=100%)
1A|05 00 73|0000 to 0255|Send/read the Sub band’s external meter output level (0000=0% to 0255=100%)
1A|05 00 74|00 to 02|Send/read reference signal in/out setting (00=IN, 01=OFF, 02=OUT)
1A|05 00 75|0000 to 0255|Send/read reference signal frequency setting (0000=0% to 0255=100%)
1A|05 00 76|0000 to 0255|Send/read LCD unit backlight brightness (0000=0% to 0255=100%)
1A|05 00 77|0000 to 0255|Send/read switch indicator brightness (0000=1 to 0255=100)
1A|05 00 78|00 to 02|Send/read screen image type 1 ( 00=A, 01=B, 02=50th Anniversary for only IC-7850)
1A|05 00 79|00 to 08|Send/read frequency readout font ( 00=Basic (1), 01=Basic (2), 02=Basic (3), 03=Italic (1), 04=Italic (2), 05=Italic (3), 06=Round (1), 07=Round (2), 08=Round (3))
1A|05 00 80|00 to 02|Send/Read response speed for Standard and Edgewise meter needle (00=Slow, 01=Mid, 02=Fast)
1A|05 00 81|00 to 02|Send/read meter type (00=Standard, 01=Edgewise, 02=Bar)
1A|05 00 82|00/01|Send/read meter type during expanded screen (00=Edgewise, 01=Bar)
1A|05 00 83|00/01|Send/read peak hold set for Bar meter (00=OFF, 01=ON)
1A|05 00 84|00/01|Send/read memory name indication setting (00=OFF, 01=ON)
1A|05 00 85|00/01|Send/read audio peak filter width popup indication setting (00=OFF, 01=ON)
1A|05 00 86|00/01|Send/read manual notch width pop-up indication setting (00=OFF, 01=ON)
1A|05 00 87|00 to 03|Send/read screen saver function ( 00=OFF, 01=15 minutes, 02=30 minutes, 03=60 minutes)
1A|05 00 88|00 to 03|Send/read screen saver type ( 00=Bounce, 01=Rotation, 02=Twist, 03=Sleep)
1A|05 00 89|00/01|Send/read output signal setting for external display (00=OFF, 01=ON)
1A|05 00 90|00/01|Send/read flame rate shift setting for external display (00=OFF, 01=ON)
1A|05 00 91|00/01|Send/read image resolution for external display (00=800x480, 01=800x600)
1A|05 00 92|00/01|Send/read synchronous pulse level setting (00=L, 01=H)
1A|05 00 93|00/01|Send/read opening message indication (00=OFF, 01=ON)
1A|05 00 94|see p. 18-12|Send/read opening message contents (up to 10-character)
1A|05 00 95|20000101/20991231|to Send/read date, (20991231=( 20000101=1st Jan. 2000 to 20991231=31st Dec. 2099))
1A|05 00 96|0000 to 2359|Send/read time (0000=00:00 to 2359=23:59)
1A|05 00 97|00/01|Send/read NTP (Network Time Protocol) function setting (00=OFF, 01=ON)
1A|05 00 98|see p. 18-12|Send/read NTP server address setting
1A|05 00 99|see p. 18-11|Send/read UTC offset time
1A|05 01 00|00/01|Send/read CLOCK2 function (00=OFF, 01=ON)
1A|05 01 01|see p. 18-11|Send/read UTC offset time for CLOCK2
1A|05 01 02|see p. 18-12|Send/read CLOCK2 name (up to 3-character)
1A|05 01 03|00/01|Send/read calibration marker (00=OFF, 01=ON)
1A|05 01 04|00/01|Send/read confirmation beep (00=OFF, 01=ON)
1A|05 01 05|00 to 03|Send/read the band edge beep (00=OFF, 01=ON (Beep sounds with a default amateur band), 02=with user setting ON, 03=with user setting/TX limit ON)
1A|05 01 06|0050 to 0200|Send/read the Main band’s beep audio frequency (0050=500 Hz to 0200=2000 Hz)
1A|05 01 07|0050 to 0200|Send/read the Sub band’s beep audio frequency (0050=500 Hz to 0200=2000 Hz)
1A|05 01 08|00/01|Send/read TX output power limit function (00=OFF, 01=ON) 18-6
1A|05 01 09|00 to 05|Send/read the TX Delay setting (HF) ( 00=OFF, 01=10 ms, 02=15 ms, 03=20 ms, 04=25 ms, 05=30 ms)
1A|05 01 10|00 to 05|Send/read the TX Delay setting (50 MHz) ( 00=OFF, 01=10 ms, 02=15 ms, 03=20 ms, 04=25 ms, 05=30 ms)
1A|05 01 11|00 to 05|Send/read TOT setting for remote or the [TRANSMIT] key operation ( 00=OFF, 01=3 minutes, 02=5 minutes, 03=10 minutes, 04=20 minutes, 05=30 minutes)
1A|05 01 12|00/01|Send/read quick dualwatch function (00=OFF, 01=ON)
1A|05 01 13|00/01|Send/read quick split set (00=OFF, 01=ON)
1A|05 01 14|see p. 18-12|Send/read FM split offset –9.999 to +9.999 MHz for HF
1A|05 01 15|see p. 18-12|Send/read FM split offset –9.999 to +9.999 MHz for 50 MHz
1A|05 01 16|00/01|Send/read split lock set (00=OFF, 01=ON)
1A|05 01 17|00/01|Send/read tuner auto start set (00=OFF, 01=ON)
1A|05 01 18|00/01|Send/read PTT tune set (00=OFF, 01=ON)
1A|05 01 19|00/01|Send/read transverter set (00=OFF, 01=ON)
1A|05 01 20|see p. 18-12|Send/read transverter offset
1A|05 01 21|00 to 02|Send/read RTTY mark frequency (00=1275 Hz, 01=1615 Hz, 02=2125 Hz)
1A|05 01 22|00 to 02|Send/read RTTY shift width (00=170 Hz, 01=200 Hz, 02=425 Hz)
1A|05 01 23|00/01|Send/read RTTY keying polarity (00=Normal, 01=Reverse)
1A|05 01 24|00 to 02|Send/read PSK tone frequency (00=1000 Hz, 01=1500 Hz, 02=2000 Hz)
1A|05 01 25|00/01|Send/read speech language (00=English, 01=Japanese)
1A|05 01 26|00/01|Send/read speech speed (00=Low, 01=High)
1A|05 01 27|00/01|Send/read S-level speech (00=OFF, 01=ON)
1A|05 01 28|00/01|Send/read speech with a mode switch operation (00=OFF, 01=ON)
1A|05 01 29|00/01|Send/read memo pad numbers (00=5 ch, 01=10 ch)
1A|05 01 30|00/01|Send/read [MAIN DIAL] function (00=MAIN, 01=MAIN+SUB)
1A|05 01 31|00 to 02|Send/read [MAIN DIAL] auto TS (00=OFF, 01=Low, 02=High)
1A|05 01 32|00 to 02|Send/read [SUB DIAL] auto TS (00=OFF, 01=Low, 02=High)
1A|05 01 33|00/01|Send/read mic. up/down speed (00=Low, 01=High)
1A|05 01 34|00/01|Send/read quick RIT/∂TX clear function (00=OFF, 01=ON)
1A|05 01 35|00 to 02|Send/read SSB notch operation (00=Auto, 01=Manual, 02=Auto/Manual)
1A|05 01 36|00 to 02|Send/read AM notch operation (00=Auto, 01=Manual, 02=Auto/Manual)
1A|05 01 37|00/01|Send/read DIGI-SEL control function (00=DIGI-SEL, 01=APF)
1A|05 01 38|00/01|Send/read band indication for Filter screen (00=Fix, 01=Auto)
1A|05 01 39|00/01|Send/read SSB/CW synchronous tuning function (00=OFF, 01=ON)
1A|05 01 40|00/01|Send/read CW normal side set (00=LSB, 01=USB)
1A|05 01 41|00/01|Set/read APF type (00=SHARP, 01=SOFT)
1A|05 01 42|00/01|Send/read band setting for audio output from mic. connector (00=MAIN+SUB, 01=SUB)
1A|05 01 43|00/01|Send/read bias voltage output for mic. audio input ([MIC]; pin 1) (00=OFF, 01=ON)
1A|05 01 44|00/01|Send/read external keypad set for RTTY memory (00=OFF, 01=ON)
1A|05 01 45|00/01|Send/read external keypad set for PSK memory (00=OFF, 01=ON)
1A|05 01 46|00/01|Send/read the voice memory transmission set for [F1] to [F8] on the keyboard (00=OFF, 01=ON)
1A|05 01 47|00/01|Send/read the memory keyer transmission set for [F1] to [F8] on the keyboard (00=OFF, 01=ON)
1A|05 01 48|00/01|Send/read external keypad set for voice memory (00=OFF, 01=ON)
1A|05 01 49|00/01|Send/read external keypad set for memory keyer (00=OFF, 01=ON)
1A|05 01 50|00/01|Send/read screen capture by the [POWER] switch (00=OFF, 01=ON)
1A|05 01 51|00/01|Send/read screen capture by the [Print Screen] key on the keyboard (00=OFF, 01=ON)
1A|05 01 52|00/01|Send/read captured screen image data saving memory device (00=SD card, 01=USB flash drive)
1A|05 01 53|00/01|Send/read screen capture image data saving format (00=PNG format, 01=BMP format)
1A|05 01 54|00/01|Send/read the Shutdown function (00=Shutdown, 01=Standby/Shutdown)
1A|05 01 55|00/01|Send/read CI-V transceive set (00=OFF, 01=ON)
1A|05 01 56|0000 to 0223|Send/read the transceive CI-V Address for LAN to REMOTE in hexadecimal code (0000=00h to 0223=DFh)
1A|05 01 57|00/01|Send/read antenna controller status (frequency, and so on) data output from [REMOTE] (00=OFF, 01=ON)
1A|05 01 58|00/01|Send/read echo back setting for CI-V operation (00=OFF, 01=ON)
1A|05 01 59|00 to 03|Send/read data transfer speed for RTTY or PSK decode output from USB B ( 00=4800 bps, 01=9600 bps, 02=19200 bps, 03=38400 bps)
1A|05 01 60|00 to 04|Send/read transmission control line setting for USB B ( 00=OFF, 01=USB1 DTR, 02=USB1 RTS, 03=USB2 DTR, 04=USB2 RTS)
1A|05 01 61|00 to 04|Send/read CW keying line setting for USB B ( 00=OFF, 01=USB1 DTR, 02=USB1 RTS, 03=USB2 DTR, 04=USB2 RTS)
1A|05 01 62|00 to 04|Send/read RTTY (FSK) line setting for USB B ( 00=OFF, 01=USB1 DTR, 02=USB1 RTS, 03=USB2 DTR, 04=USB2 RTS)
1A|05 01 63|00 to 10|Send/read keyboard type ( 00=English, 01=Japanese, 02=United Kingdom, 03=French, 04=French (Canadian), 05=German, 06=Portuguese, 07=Portuguese (Brazilian), 08=Spanish, 09=Spanish (Latin American), 10=Italian)
1A|05 01 64|0010 to 0100|Send/read keyboard repeat delay ( 0010=100 msec., 0100=1000 msec. ; 50 msec. steps)
1A|05 01 65|00 to 31|Send/read keyboard repeat rate (00=2.0 cps to 31=30.0 cps)
1A|05 01 66|00 to 02|Send/read mouse pointer speed (00=Slow, 01=Mid, 02=Fast)
1A|05 01 67|00/01|Send/read mouse pointer speed acceleration (00=OFF, 01=ON)
1A|05 01 68|00/01|Send/read DHCP client setting (auto IP address setting using DHCP server) (00=OFF, 01=ON)
1A|05 01 69||Send/read IP address setting (fixed setting) ( 0000000000000001 (0.0.0.1) to 0255025502550254 (255.255.255.254)) *Usable when the DHCP client setting is OFF
1A|05 01 70||Read the IP address set by the DHCP server ( 0000000000000001 (0.0.0.1) to 0255025502550254 (255.255.255.254))
1A|05 01 71|01 to 30|Send/read subnet mask (01=128.0.0.0 to 30=255.255.255.252)
1A|05 01 72||Send/read default gateway ( 0000000000000001 (0.0.0.1) to 0255025502550254 (255.255.255.254), FF=Blank) *Usable when the DHCP client setting is OFF
1A|05 01 73||Send/read primary DNS (Domain Name System) server address ( 0000000000000001 (0.0.0.1) to 0255025502550254 (255.255.255.254), FF=Blank) *Usable when the DHCP client setting is OFF
1A|05 01 74||Send/read secondly DNS (Domain Name System) server address ( 0000000000000001 (0.0.0.1) to 0255025502550254 (255.255.255.254), FF=Blank) *Usable when the DHCP client setting is OFF
1A|05 01 75|see p. 18-12|Send/read network name when remotely operating using the optional RS-BA1 (up to 15-character)
1A|05 01 76|00/01|Send/read the remote control setting (00=OFF, 01=ON)
1A|05 01 77|000001/065535|to Send/read the control port setting by, (065535=accessing from internet (000001=1 to 065535=65535))
1A|05 01 78|000001/065535|to Send/read the serial port setting by, (065535=accessing from internet (000001=1 to 065535=65535))
1A|05 01 79|000001/065535|to Send/read the audio port setting by, (065535=accessing from internet (000001=1 to 065535=65535))
1A|05 01 80|00/01|Send/read the internet access line setting ( 00=FTTH (Fiber To The Home), 01=ADSL/CATV)
1A|05 01 81|see p. 18-12|Send/read Network radio name (up to 16-character)
1A|05 01 82|00/01|Send/read scope indication during TX (00=OFF, 01=ON)
1A|05 01 83|00 to 02|Send/read scope max. hold (00=OFF, 01=ON)
1A|05 01 84|00 to 02|Send/read scope center frequency set ( 00=Filter center, 01=Carrier point center, 02=Carrier point center (Abs. Freq.))
1A|05 01 85|00/01|Send/read scope marker position setting during fix type scope (00=Filter center, 01 Carrier point)
1A|05 01 86|00/01|Send/read external monitor signal width (00=Narrow, 01=Wide)
1A|05 01 87|00 to 03|Send/read averaging function for spectrum scope ( 00=OFF, 01=Averaging the two observations, 02=Averaging the three observations, 03=Averaging the four observations)
1A|05 01 88|00/01|Send/read spectrum display type (00=Fill, 01=Fill+Line)
1A|05 01 89|see p. 18-12|Send/read spectrum fill color
1A|05 01 90|see p. 18-12|Send/read spectrum line color
1A|05 01 91|see p. 18-12|Send/read spectrum color for peak hold
1A|05 01 92|00/01|Send/read waterfall set for spectrum scope (00=OFF, 01=ON)
1A|05 01 93|00 to 02|Send/read waterfall speed (00=Slow, 01=Mid, 02=Fast)
1A|05 01 94|00 to 02|Send/read waterfall height when expanded scope is selected (00=Small, 01=Mid, 02=Larger)
1A|05 01 95|00 to 09|Send/read peak color level set for waterfall of 1 the spectrum scope ( 00=Grid 1, 01=Grid 2, 02=Grid 3, 03=Grid 4, 04=Grid 5, 05=Grid 6, 06=Grid 7, 07=Grid 8, 08=Grid 9, 09=Grid 10)
1A|05 01 96|00/01|Send/read the Main and Sub scope screen arrangement during dual scope (00=Up and down, 01=Left and right)
1A|05 01 97|00/01|Send/read the Main/Sub scope access setting linked to the [MAIN]/[SUB] key operation (00=OFF, 01=ON)
1A|05 01 98|see p. 18-12|Send/read scope edge 1 frequencies for 0.03 to 1.60 MHz band
1A|05 01 99|see p. 18-12|Send/read scope edge 2 frequencies for 0.03 to 1.60 MHz band
1A|05 02 00|see p. 18-12|Send/read scope edge 3 frequencies for 0.03 to 1.60 MHz band
1A|05 02 01|see p. 18-12|Send/read scope edge 1 frequencies for 1.60 to 2.00 MHz band
1A|05 02 02|see p. 18-12|Send/read scope edge 2 frequencies for 1.60 to 2.00 MHz band
1A|05 02 03|see p. 18-12|Send/read scope edge 3 frequencies for 1.60 to 2.00 MHz band
1A|05 02 04|see p. 18-12|Send/read scope edge 1 frequencies for 2.00 to 6.00 MHz band
1A|05 02 05|see p. 18-12|Send/read scope edge 2 frequencies for 2.00 to 6.00 MHz band
1A|05 02 06|see p. 18-12|Send/read scope edge 3 frequencies for 2.00 to 6.00 MHz band
1A|05 02 07|see p. 18-12|Send/read scope edge 1 frequencies for 6.00 to 8.00 MHz band
1A|05 02 08|see p. 18-12|Send/read scope edge 2 frequencies for 6.00 to 8.00 MHz band
1A|05 02 09|see p. 18-12|Send/read scope edge 3 frequencies for 6.00 to 8.00 MHz band
1A|05 02 10|see p. 18-12|Send/read scope edge 1 frequencies for 8.00 to 11.00 MHz band
1A|05 02 11|see p. 18-12|Send/read scope edge 2 frequencies for 8.00 to 11.00 MHz band
1A|05 02 12|see p. 18-12|Send/read scope edge 3 frequencies for 8.00 to 11.00 MHz band
1A|05 02 13|see p. 18-12|Send/read scope edge 1 frequencies for 11.00 to 15.00 MHz band
1A|05 02 14|see p. 18-12|Send/read scope edge 2 frequencies for 11.00 to 15.00 MHz band
1A|05 02 15|see p. 18-12|Send/read scope edge 3 frequencies for 11.00 to 15.00 MHz band
1A|05 02 16|see p. 18-12|Send/read scope edge 1 frequencies for 15.00 to 20.00 MHz band
1A|05 02 17|see p. 18-12|Send/read scope edge 2 frequencies for 15.00 to 20.00 MHz band
1A|05 02 18|see p. 18-12|Send/read scope edge 3 frequencies for 15.00 to 20.00 MHz band
1A|05 02 19|see p. 18-12|Send/read scope edge 1 frequencies for 20.00 to 22.00 MHz band
1A|05 02 20|see p. 18-12|Send/read scope edge 2 frequencies for 20.00 to 22.00 MHz band
1A|05 02 21|see p. 18-12|Send/read scope edge 3 frequencies for 20.00 to 22.00 MHz band
1A|05 02 22|see p. 18-12|Send/read scope edge 1 frequencies for 22.00 to 26.00 MHz band
1A|05 02 23|see p. 18-12|Send/read scope edge 2 frequencies for 22.00 to 26.00 MHz band
1A|05 02 24|see p. 18-12|Send/read scope edge 3 frequencies for 22.00 to 26.00 MHz band
1A|05 02 25|see p. 18-12|Send/read scope edge 1 frequencies for 26.00 to 30.00 MHz band
1A|05 02 26|see p. 18-12|Send/read scope edge 2 frequencies for 26.00 to 30.00 MHz band
1A|05 02 27|see p. 18-12|Send/read scope edge 3 frequencies for 26.00 to 30.00 MHz band †
1A|05 02 28|see p. 18-12|Send/read scope edge 1 frequencies for 30.00 to 45.00 MHz band 18-8
1A|05 02 29|see p. 18-12|Send/read scope edge 2 frequencies for 30.00 to 45.00 MHz band
1A|05 02 30|see p. 18-12|Send/read scope edge 2 frequencies for 30.00 to 45.00 MHz band
1A|05 02 31|see p. 18-12|Send/read scope edge 1 frequencies for 45.00 to 60.00 MHz band
1A|05 02 32|see p. 18-12|Send/read scope edge 2 frequencies for 45.00 to 60.00 MHz band
1A|05 02 33|see p. 18-12|Send/read scope edge 3 frequencies for 45.00 to 60.00 MHz band
1A|05 02 34|00/01|Send/read the voice 1st menu. (00=VOICE-Root, 01=VOICE-PLAY)
1A|05 02 35|00/01|Send/read the auto monitor function setting when transmitting a recorded voice memory (00=OFF, 01=ON)
1A|05 02 36|01 to 15|Send/read the repeat interval to transmit the recorded voice audio (01=1 sec. to 15=15 sec.)
1A|05 02 37|00/01|Send/read the QSO recording device setting (00=SD card, 01=USB flash drive)
1A|05 02 38|00/01|Send/read the recording mode. (00=TX&RX, 01=RX Only)
1A|05 02 39|00/01|Send/read recording TX audio for the QSO recorder (00=Microphone audio, 01=TX monitor audio)
1A|05 02 40|00/01|Send/read the squelch relation to recording RX audio for the QSO recorder (00=Always, 01=Squelch Auto)
1A|05 02 41|00/01|Send/read the QSO record file split function setting (00=OFF, 01=ON)
1A|05 02 42|00/01|Send/read the PTT Automatic Recording function setting (00=OFF, 01=ON)
1A|05 02 43|00 to 03|Send/read the RX audio recording status for the PTT Automatic Recording function ( 00=OFF (records no RX audio), 01=Records the RX audio just before 5 sec., 02=Records the RX audio just before 10 sec., 03=Records the RX audio just before 15 sec.)
1A|05 02 44|00 to 03|Send/read QSO PLAY Skip time (00=3 sec., 01=5 sec., 02=10 sec., 03=30 sec.)
1A|05 02 45|05 to 30|Send/read the instant record time when [REC] is pushed (05=5 sec. to 30=30 sec.)
1A|05 02 46|03 to 10|Send/read the instant playback time when [PLAY] is pushed (03=3 sec. to 10=10 sec.)
1A|05 02 47|00 to 04|selection for contest number style (00=Normal, 01=“190→ANO”, 02=“190→ANT”, 03=“90→NO”, 04=“90→NT”)
1A|05 02 48|01 to 08|Send/read count up trigger channel ( 01=M1, 02=M2, 03=M3, 04=M4, 05=M5, 06=M6, 07=M7, 08=M8)
1A|05 02 49|0001 to 9999|Send/read present number (0001=1 to 9999=9999)
1A|05 02 50|01 to 60|Send/read CW keyer repeat time (01=1 sec. to 60=60 sec.)
1A|05 02 51|28 to 45|Send/read CW keyer dot/dash ratio (28=1:1:2.8 to 45=1:1:4.5)
1A|05 02 52|00 to 03|Send/read rise time ( 00=2 msec., 01=4 msec., 02=6 msec., 03=8 msec.)
1A|05 02 53|00/01|Send/read paddle polarity (00=Normal, 01=Reverse)
1A|05 02 54|00 to 02|Send/read keyer type (00=Straight, 01=Bug-key, 02=ELEC-Key)
1A|05 02 55|00/01|Send/read mic. up/down keyer set (00=OFF, 01=ON)
1A|05 02 56|00 to 03|Send/read averaging function for RTTY FFT scope ( 00=OFF, 01=Averaging the two observations, 02=Averaging the three observations, 03=Averaging the four observations)
1A|05 02 57|see p. 18-12|Send/read RTTY FFT scope waveform color
1A|05 02 58|00/01|Send/read RTTY decode USOS (00=OFF, 01=ON)
1A|05 02 59|00/01|Send/read RTTY decode new line code (00=CR,LF,CR+LF, 01=CR+LF)
1A|05 02 60|00 to 02|Send/read RTTY diddle (00=OFF, 01=Blank, 02=LTRS (Letter code))
1A|05 02 61|00/01|Send/read RTTY TX USOS (00=OFF, 01=ON)
1A|05 02 62|00/01|Send/read RTTY auto CR+LF by TX using the [F12] key on the keyboard (00=OFF, 01=ON)
1A|05 02 63|00/01|Send/read RTTY time stamp set (00=OFF, 01=ON)
1A|05 02 64|00/01|Send/read clock selection for RTTY time stamp (0=Local time, 1=CLOCK2)
1A|05 02 65|00/01|Send/read RTTY frequency stamp (00=OFF, 01=ON)
1A|05 02 66|see p. 18-12|Send/read received RTTY text font color
1A|05 02 67|see p. 18-12|Send/read transmitted RTTY text font color
1A|05 02 68|see p. 18-12|Send/read RTTY time stamp text font color
1A|05 02 69|see p. 18-12|Send/read text font color in RTTY TX buffer
1A|05 02 70|00/01|Send/read the RTTY log function (00=OFF, 01=ON)
1A|05 02 71|00/01|Send/read the file saving format for the RTTY log (00=Text, 01=HTML)
1A|05 02 72|00/01|Send/read the file saving memory device for the RTTY log (00=SD card, 01=USB flash drive)
1A|05 02 73|00 to 03|Send/read averaging function for PSK FFT scope ( 00=OFF, 01=Averaging the two observations, 02=Averaging the three observations, 03=Averaging the four observations)
1A|05 02 74|see p. 18-12|Send/read PSK FFT scope waveform color
1A|05 02 75|00/01|Set/read PSK AFC function tuning range (00=±8 Hz, 01=±15 Hz)
1A|05 02 76|00/01|Send/read PSK time stamp set (00=OFF, 01=ON)
1A|05 02 77|00/01|Send/read clock selection for PSK time stamp (0=Local time, 1=CLOCK2)
1A|05 02 78|00/01|Send/read PSK frequency stamp (00=OFF, 01=ON)
1A|05 02 79|see p. 18-12|Send/read received PSK text font color
1A|05 02 80|see p. 18-12|Send/read transmitted PSK text font color
1A|05 02 81|see p. 18-12|Send/read PSK time stamp text font color
1A|05 02 82|see p. 18-12|Send/read text font color in PSK TX buffer
1A|05 02 83|00/01|Send/read the PSK log function (00=OFF, 01=ON)
1A|05 02 84|00/01|Send/read the file saving format for the PSK log (00=Text, 01=HTML)
1A|05 02 85|00/01|Send/read the file saving memory device for the PSK log (00=SD card, 01=USB flash drive)
1A|05 02 86|00/01|Send/read scan speed (00=Low, 01=High)
1A|05 02 87|00/01|Send/read scan resume (00=OFF, 01=ON)
1A|05 02 88|00/01|Send/read audio FFT scope display type (00=Fill, 01=Fill+Line)
1A|05 02 89|see p. 18-12|Send/read the Audio FFT scope waveform color
1A|05 02 90|00/01|Send/read the Audio FFT scope waterfall display (00=OFF, 01=ON)
1A|05 02 91|see p. 18-12|Send/read the Audio Oscilloscope scope waveform color
1A|05 02 92||(see p.=18-13 Send/read antenna selection for 0.03 to 1.60 MHz band, @9 Command=29 supported)
1A|05 02 93|see p. 18-13|Send/read antenna selection for 1.60 to 2.00 MHz band
1A|05 02 94|see p. 18-13|Send/read antenna selection for 2.00 to 6.00 MHz band
1A|05 02 95|see p. 18-13|Send/read antenna selection for 6.00 to 8.00 MHz band
1A|05 02 96|see p. 18-13|Send/read antenna selection for 8.00 to 11.00 MHz band
1A|05 02 97|see p. 18-13|Send/read antenna selection for 11.00 to 15.00 MHz band
1A|05 02 98|see p. 18-13|Send/read antenna selection for 15.00 to 20.00 MHz band
1A|05 02 99|see p. 18-13|Send/read antenna selection for 20.00 to 22.00 MHz band
1A|05 03 00|see p. 18-13|Send/read antenna selection for 22.00 to 26.00 MHz band
1A|05 03 01|see p. 18-13|Send/read antenna selection for 26.00 to 30.00 MHz band
1A|05 03 02|see p. 18-13|Send/read antenna selection for 30.00 to 45.00 MHz band
1A|05 03 03|see p. 18-13|Send/read antenna selection for 45.00 to 60.00 MHz band
1A|05 03 04|00/01|Send/read antenna temporary memory set (00=OFF, 01=ON)
1A|05 03 05|00 to 02|Send/read antenna selection ( 00=[ANT]: Auto/[RX-I/O]: Auto, 01=[ANT]: Auto/[RX-I/O]: Manual, 02=[ANT]: Manual/[RX-I/O]: Manual)
1A|05 03 06|00/01|Send/read usage for ANT2 (00=OFF, 01=TX/RX)
1A|05 03 07|00/01|Send/read usage for ANT3 (00=OFF, 01=TX/RX)
1A|05 03 08|00 to 02|Send/read usage for ANT4 (00=OFF, 01=TX/RX, 02= RX)
1A|05 03 09|00 to 20|Send/read VOX delay (00=0.0 sec. to 20=2.0 sec.)
1A|05 03 10|00 to 03|Send/read VOX voice delay ( 00=OFF, 01=Short, 02=Mid., 03=Long)
1A|05 03 11|00 to 09|Send/read NB depth (00=1 to 09=10)
1A|05 03 12|0000 to 0255|Send/read NB width (0000=1 to 0255=100)
1A|05 03 13|00/01|Read the CI-V command link setting with [REMOTE] for USB port 00=Link to [REMOTE], 01=Unlink from [REMOTE]
1A|05 03 14|00/01|MAIN/SUB band Tracking function is enable or disabled. 00=MAIN/SUB Tracking function is disabled. 01=Assigns the function to the [MAIN] key
1A|05 03 15|00/01|Send/read the Waterfall Marker Auto-hide set (00=OFF, 01=ON)
1A|05 03 16|00/01|Send/read the RC-28’s main dial function. (00=Sub only, 01=Main/Sub)
1A|05 03 17|00 to 02|Send/read the Auto TS setting on the RC- 28’s main dial. (00=OFF, 01=Low, 02=High)
1A|05 03 18|00/01|Send/read the [TRANSMIT] key action on the RC-28. (00=Push to toggle, 01=Hold down to transmit)
1A|05 03 19|0000 to 0255|Send/read the Transmit voice level for the VOICE TX function. (0000=0% to 0255=100%)
1A|05 03 20|see p. 18-13|Send/read the transmission passband width for the SSB-D mode.
1A|05 03 21|00/01|Send/read the timer setting of the USB SEND/Keying Inhibit at Connection. (00=OFF, 01=ON)
1A|06|see p. 18-12|Send/read DATA mode with filter set
1A|07|00/01|Send/read 1.2 kHz filter calibration (00=Stop, 01=Start)
1A|08|00 to 02|Read 1.2 kHz filter calibration result ( 00=Calibrating, or has not been calibrated after Power ON, 01=Succeeded, 02=Failed)
1A|09|0000 to 0440|Send/read 1.2 kHz filter calibration adjusted value (0000=0% to 0440=100%)
1A|0A|see p. 18-13|Send/read limited TX output power level for 2 the TX power limit function
1A|0B|00/01|Send/read NTP server access (00=Stop, 01=Start)
1A|0C|00 to 02|Read NTP server access result ( 00=Accessing, or has not been accessed after Power ON, 01=Succeeded, 02=Failed)
1B|00|see p. 18-13|Send/read repeater tone frequency
1B|01|see p. 18-13|Set/read TSQL tone frequency
1C|00|00/01|Send/read transceiver’s status * When “CI-V Output (for ANT)” (Command: 1C 04) is set to “ON,” automatically outputs when changed. (00=(RX), 01=(TX))
1C|01|00 to 02|Send/read (00=the antenna tuner OFF (through), 01=the antenna tuner ON, 02=to tuning)
1C|02|00/01|Send/read transmit frequency monitor setting (00=OFF, 01=ON)
1C|03|see p. 18-11|Read transmit frequency * When “CI-V Output (for ANT)” (Command: 1C 04) is set to “ON,” automatically outputs when changed.
1C|04|00/01|Send/read command to to output the antenna controller status (frequency and so on) from [REMOTE] (00=disable, 01=enable)
1E|00|none|Read number of available TX frequency band
1E|01|see p. 18-13|Read TX band edge frequencies
1E|02|none|Read number of user-set TX frequency band 2
1E|03|see p. 18-13|Send/read user-set TX band edge frequencies
21|00|see p. 18-13|Send/read RIT frequency 2
21|01|00/01|Send/read RIT setting (00=OFF, 01=ON)
21|02|00/01|Send/read ∂TX setting (00=OFF, 01=ON)
25||see p. 18-14|Send/read the Main or Sub band frequency
26||see p. 18-14|Send/read the selected operating mode and † filter 18-10
27|00|see p. 18-15|Read the Scope waveform data * Only when “Scope ON/OFF status” (Command: 27 10) and “Scope data output” (Command: 27 20) are set to “ON,” outputs the waveform data to the controller.
27|10|00/01|Send/read the Scope ON/OFF status (00=Scope OFF, 01=Scope ON)
27|11|00/01|Send/read the Scope data output (00=Output OFF, 01=Output ON)
27|12|00/01|Send/read the Main or Sub scope setting (00=Main scope, 01=Sub scope)
27|13|00/01|Send/read the Single/Dual scope setting (00=Single scope, 01=Dual scope)
27|14|2 bytes (00 MAIN/01 SUB + 1 octet)|Send/read the Scope Center mode or Fixed mode setting
27|15|6 bytes (00 MAIN/01 SUB + 5 octets)|Send/read the span setting in the Center mode Scope
27|16|2 bytes (00 MAIN/01 SUB + 1 octet)|Send/read the Edge number setting in the Fixed mode Scope
27|17|2 bytes (00 MAIN/01 SUB + 1 octet)|Send/read the Scope hold function ON or OFF
27|18|2 bytes (00 MAIN/01 SUB + 1 octet)|Send/read the Scope Attenuator setting
27|19|see p. 18-16|Send/read the Scope Reference level setting
27|1A|2 bytes (00 MAIN/01 SUB + 1 octet)|Send/read the Sweep speed setting
27|1B|00/01|Send/read the Scope indication during TX in the Center mode (00=OFF, 01=ON)
27|1C|00 to 02|Send/read scope center frequency setting in the Center mode ( 00=Filter center, 01=Carrier point center, 02=Carrier point center (Abs. Freq.))
27|1D|2 bytes (00 MAIN/01 SUB + 1 octet)|Send/read the Scope VBW setting
27|1E|see p. 18-16|Send/read the Scope Fixed edge frequencies
28|00|00 to 08|Transmits the Voice TX memory content (00=T1 to 08=T8, 0x00=Cancel TX)
";
        const string T_ic9100 = @"
00||see p. 190|Send operating frequency for transceive
01||see p. 190|Send operating mode for transceive
02||see p. 191|Read band edge frequencies
03||see p. 190|Read operating frequency
04||see p. 190|Read operating mode
05||see p. 190|Send operating frequency
06||see p. 190|Send operating mode
07||none|Select VFO mode
07|00|none|Select VFO A
07|01|none|Select VFO B
07|A0|none|Equalize VFO A and VFO B
07|B0|none|Exchange MAIN and SUB Bands
07|D0|none|Select MAIN Band
07|D1|none|Select SUB Band
08||0001 to 0106|Select memory channel (0001=M-CH01 to 0099=M-CH99, 0100=1A, 0101=1b, 0102=2A, 0103=2b, 0104=3A, 0105=3b, 0106=call channel)
09||none|Memory write
0A||none|Memory copy to VFO
0B||none|Memory clear
0C||BCD 3 bytes|Read offset frequency
0D||BCD 3 bytes|Send offset frequency
0E|00|none|Scan stop
0E|01|none|Programmed/memory scan start
0E|02|none|Programmed scan start
0E|03|none|∂F scan start
0E|12|none|Fine programmed scan start
0E|13|none|Fine ∂F scan start
0E|22|none|Memory scan start
0E|23|none|Select memory scan start
0E|24|none|Mode select scan start
0E|A1|none|Set ∂F scan span ±5 kHz
0E|A2|none|Set ∂F scan span ±10 kHz
0E|A3|none|Set ∂F scan span ±20 kHz
0E|A4|none|Set ∂F scan span ±50 kHz
0E|A5|none|Set ∂F scan span ±100 kHz
0E|A6|none|Set ∂F scan span ±500 kHz
0E|A7|none|Set ∂F scan span ±1 MHz
0E|B0|none|Set as non-select channel
0E|B1|(|The previously set number by CI-V is set after turning power ON, or “1” is selected if no selection is performed.
0E|D0|none|Set scan resume OFF
0E|D3|none|Set scan resume ON
0F||00 to 12|Read Split function or duplex setting (00=OFF, 01=ON, 11=DUP–, 12=DUP+)
0F|00|none|Set the Split function OFF
0F|01|none|Set the Split function ON
0F|10|none|Set simplex operation
0F|11|none|Set DUP– operation
0F|12|none|Set DUP+ operation
10||00 to 12|Send/read the tuning step (00=10 Hz (1 Hz), 01=100 Hz, 02=1 kHz, 03=5 kHz, 04=6.25 kHz, 05=9 kHz, 06=10 kHz, 07=12.5 kHz, 08=20 kHz, 09=25 kHz, 10=50 kHz, 11=100 kHz, 12=1 MHz (except 1 for HF/50 MHz band))
11||00/20|Send/read (00=attenuator OFF 2, 20=20 dB attenuator)
12|00|none|Send/read ANT1 selection
12|01|none|Send/read ANT2 selection 3
13|00|none|Announce operating frequency, operating mode and S-meter level with voice syn- thesizer 4
13|01|none|Announce operating frequency and S- meter level with voice synthesizer 5
13|02|none|Announce operating mode with voice syn- thesizer
14|01|0000 to 0255|Send/read [AF] position 6 (0000=max. CCW, 0255=max. CW)
14|02|0000 to 0255|Send/read [RF/SQL] position (RF gain level) 7 (0000=max. CCW, 0255=11 o’clock)
14|03|0000 to 0255|Send/read [RF/SQL] position (squelch 8 level) (0000=11 o’clock, 0255=max. CW)
14|06|0000 to 0255|Send/read [NR] position 9 (0000=max. CCW, 0255=max. CW)
14|07|0000 to 0255 (|Send/read inner [TWIN PBT] position (0000=max. CCW, 0128=center, 10 0255=max. CW)
14|08|0000 to 0255 (|Send/read outer [TWIN PBT] position (0000=max. CCW, 0128=center, 11 0255=max. CW)
14|09|0000 to 0255 (|Send/read [CW PITCH] position (0000=max. CCW, 0128=center, 12 0255=max. CW)
14|0A|0000 to 0255|Send/read [RF POWER] position 13 (0000=max. CCW to 0255=max. CW)
14|0B|0000 to 0255|Send/read [MIC GAIN] position (0000=max. CCW to 0255=max. CW)
14|0C|0000 to 0255|Send/read [KEY SPEED] position (0000=max. CCW to 0255=max. CW)
14|0D|0000 to 0255 (|Send/read [NOTCH] position 15 (0000=max. CCW, 0128=center, 0255=max. CW)
14|0E|0000 to 0255|Send/read COMP level 16 (0000=0 to 0255=10)
14|0F|0000 to 0255|Send/read Break-IN Delay setting 17 (0000=2.0d to 0255=13.0d)
14|12|0000 to 0255|Send/read NB level (0000=0% to 0255=100%)
14|15|0000 to 0255|Send/read Monitor gain (0000=0% to 0255=100%)
14|16|0000 to 0255|Send/read VOX gain 19 (0000=0% to 0255=100%)
14|17|0000 to 0255|Send/read Anti VOX gain 20 (0000=0% to 0255=100%)
14|18|0000 to 0255|Send/read CONTRAST level (0000=0% to 0255=100%)
14|19|0000 to 0255|Send/read BRIGHT level (0000=0% to 0255=100%)
15|01|00/01|Read squelch status (squelch (00=close), (01=open))
15|02|0000 to 0255|Read S-meter level (0000=S0, 0120=S9, 0240=S9+60 dB)
15|11|0000 to 0255|Read RF power meter (0000=0%, 0141=50%, 0215=100%)
15|12|0000 to 0255 (|Read SWR meter (0000=SWR1.0, 0041=SWR1.5, 0081=SWR2.0, 0120=SWR3.0)
15|13|0000 to 0255|Read ALC meter (0000=Min. to 0120=Max.)
15|14|0000 to 0255|Read COMP meter (0000=0 dB, 0120=15 dB, 0240=30 dB)
16|02|00 to 02|Send/read Preamp (00=OFF, 01=ON (144/430/1200 MHz) Send/read Preamp 1 ON (HF/50 MHz), 02=2 ON (HF/50 MHz))
16|12|01 to 03|Send/read AGC (01=FAST, 02=MID, 03=SLOW)
16|22|00/01|Send/read Noise Blanker (00=OFF, 01=ON)
16|40|00/01|Send/read Noise Reduction (00=OFF, 01=ON)
16|41|00/01|Send/read Auto Notch function (00=OFF, 01=ON)
16|42|00/01|Send/read Repeater tone (00=OFF, 01=ON)
16|43|00/01|Send/read Tone squelch (00=OFF, 01=ON)
16|44|00/01|Send/read Speech compressor (00=OFF, 01=ON)
16|45|00/01|Send/read Monitor function (00=OFF, 01=ON)
16|46|00/01|Send/read VOX function (00=OFF, 01=ON)
16|47|00 to 02|Send/read (00=BK-IN function OFF, 01=Semi BK-IN function ON, 02=Full BK-IN function ON)
16|48|00/01|Send/read Manual notch function (00=OFF, 01=ON)
16|4A|00/01|Send/read AFC function (00=OFF, 01=ON)
16|4B|00/01|Send/read DTCS (00=OFF, 01=ON)
16|4C|00/01|Send/read VSC function (00=OFF, 01=ON)
16|4F|00/01|Send/read Twin Peak Filter (00=OFF, 01=ON)
16|50|00/01|Send/read Dial lock function (00=OFF, 01=ON)
16|55|00 to 02|Send/read 1st IF filter kHz (00=3, 01=6, 02=15)
16|56|00/01|Send/read DSP filter type (00=SHARP, 01=SOFT)
16|57|00 to 02|Send/read manual notch width (00=WIDE, 01=MID, 02=NAR)
16|58|00 to 02|Send/read SSB transmit bandwidth (00=WIDE, 01=MID, 02=NAR)
16|59|00/01|Send/read Sub band (00=OFF, 01=ON)
16|5A|00/01|Send/read Satellite mode (00=OFF, 01=ON)
16|5B|00 to 02|Send/read (DV mode only) (00=DSQL/CSQL OFF, 01=DSQL ON, 02=CSQL ON)
17||see p. 191|Send CW messages
19|00|none|Read the transceiver ID
1A|00|see p. 195|Send/read memory contents
1A|01|see p. 191|Send/read band stacking register con- tents
1A|02|see p. 191|Send/read memory keyer contents
1A|03|00 to 49|Send/read the selected filter width, (=AM: (00=200 Hz to 49=10 kHz; other than AM modes: 00=50 Hz to 40/31=3600 Hz/2700 Hz))
1A|04|00 to 13|Send/read the selected AGC time constant, (=00=OFF, AM: (01=0.3 sec. to 13=8.0 sec. SSB/CW/RTTY: 01=0.1 sec. to 13=6.0 sec.))
1A|05 00 01|0000 to 0255|Send/read LCD contrast level (0000=0% (low) to 0255=100% (high))
1A|05 00 02|0000 to 0255|Send/read LCD backlight brightness level (0000=0% (dark) to 0255=100% (bright))
1A|05 00 03|0000 to 0255|Send/read beep level (0000=0% to 0255=100%)
1A|05 00 04|00/01|Send/read beep level limit (00=OFF, 01=ON)
1A|05 00 05|00/01|Send/read confirmation beep (00=OFF, 01=ON)
1A|05 00 06|00 to 03|Send/read band edge beep (00=OFF, 01=ON (Beep sounds with a default band), 02=with user set- ting ON, 03=with user set- ting/TX limit ON)
1A|05 00 07|0050 to 0200|Send/read beep audio frequency for MAIN Band (0050=500 Hz to 0200=2000 Hz)
1A|05 00 08|0050 to 0200|Send/read beep audio frequency for SUB Band (0050=500 Hz to 0200=2000 Hz)
1A|05 00 09|00 to 02|Send/read selection for [RF/SQL] (00=Auto, 01=SQL, 02=RF+SQL)
1A|05 00 10|00/01|Send/read Meter Peak Hold function (00=OFF, 01=ON)
1A|05 00 11|00/01|Send/read FM/DV Center Error function (00=OFF, 01=ON)
1A|05 00 12|00 to 05|Send/read (00=Time-Out Timer OFF, 01=3 min. Time-Out Timer, 02=5 min. Time-Out Timer, 03=10 min. Time-Out Timer, 04=20 min. Time-Out Timer, 05=30 min. Time-Out Timer)
1A|05 00 13|00/01|Send/read PTT Lock function (00=OFF, 01=ON)
1A|05 00 14|00/01|Send/read Quick Split function (00=OFF, 01=ON)
1A|05 00 15|see p. 192|Send/read Split offset frequency
1A|05 00 16|00/01|Send/read Split Lock function (00=OFF, 01=ON)
1A|05 00 17|see p. 192|Send/read Duplex offset frequency
1A|05 00 18|00/01|Send/read One Touch Repeater (00=DUP–, 01=DUP+)
1A|05 00 19|00 to 02|Send/read Auto Repeater (00=OFF, 01=ON-1 (for USA version) or ON (for Korea version), 02=ON-2 (for USA version))
1A|05 00 20|00/01|Send/read Tuner Auto Start (00=OFF, 01=ON)
1A|05 00 21|00/01|Send/read PTT Tune (00=OFF, 01=ON)
1A|05 00 22|00 to 02|Send/read (00=antenna selection OFF, 01=manual antenna selection, 02=auto antenna selection)
1A|05 00 23|0000 to 0255|Send/read voice synthesizer level (0000=0% to 0255=100%)
1A|05 00 24|00/01|Send/read speech language (00=English selection for voice syn- thesizer, 01=Japanese selection for voice synthesizer)
1A|05 00 25|00/01|Send/read speech speed (00=slow, 01=fast)
1A|05 00 26|00/01|Send/read S-meter level announcement (00=OFF, 01=ON)
1A|05 00 27|00/01|Send/read operating mode announce- ment (after pushing mode switch) (00=OFF, 01=ON)
1A|05 00 28|00/01|Send/read [SPEECH/LOCK] key function setting (00=(Push=SPEECH, Hold down=LOCK), 01=(Push=LOCK, Hold down=SPEECH))
1A|05 00 29|00|Send/read number of memo pad channels, (5=, 01=Send/read number of memo pad channels 10)
1A|05 00 30|00 to 02|Send/read auto TS for [MAIN DIAL] (00=OFF, 01=Low, 02=High)
1A|05 00 31|00/01|Send/read selection for microphone Up/Down speed (00=Low, 01=High)
1A|05 00 32|00/01|Send/read Quick RIT/∂TX clear (00=OFF, 01=ON)
1A|05 00 33|00/01|Send/read AFC functioning range limit (00=OFF, 01=ON)
1A|05 00 34|00 to 02|Send/read selection for SSB mode (00=Auto Notch, 01=Manual notch, 02=Auto/Manual Notch)
1A|05 00 35|00 to 02|Send/read Notch selection for AM mode (00=Auto, 01=Manual, 02=Auto/Manual)
1A|05 00 36|00/01|Send/read Manual Notch filter width pop- up (00=OFF, 01=ON)
1A|05 00 37|00/01|Send/read BW Popup (PBT) setting (00=OFF, 01=ON)
1A|05 00 38|00/01|Send/read BW Popup (FIL) setting (00=OFF, 01=ON)
1A|05 00 39|00/01|Send/read SSB/CW Synchronous Tuning function (00=OFF, 01=ON)
1A|05 00 40|00/01|Send/read (00=LSB selection for CW normal 1 side, 01=USB selection for CW normal side 2)
1A|05 00 41|00/01|Send/read keyer 1st menu (00=KEYER-Root selection for, 01=KEYER-SEND selection for 3)
1A|05 00 42|00/01|Send/read (00=GPS-Root selection for GPS 1st Menu 4, 01=GPS-POS selection for GPS 1st Menu 5)
1A|05 00 43|00/01|Send/read external preamplifier (AG-25) (00=control for 144 MHz band OFF, 01=6 control for 144 MHz band ON)
1A|05 00 44|00/01|Send/read external preamplifier (AG-35) control for 430 MHz band (00=OFF 7, 01=ON 8)
1A|05 00 45|00/01|Send/read external preamplifier (AG- (00=1200) control for 1200 MHz band OFF, (01=9 1200) control for 1200 MHz band ON)
1A|05 00 46|00/01|Send/read (00=Separate selection for the ex- ternal speaker output method 10, 01=Mix selection for the external speaker output method 11)
1A|05 00 47|00 to 02|Send/read (00=Separate selection for the headphone audio output method, 01=Mix selection for the head- 12 phone audio output method, 02=Auto selection for the head- phone audio output method 13)
1A|05 00 48|00/01|Send/read SUB Band audio mute during (00=transmit on the main band OFF, 01=14 transmit on the main band ON)
1A|05 00 49|00/01|Send/read (00=MAIN selection for the [ACC] 15 AF/SQL line output, 01=SUB selection for the [ACC] AF/SQL line output 16)
1A|05 00 50|00/01|Send/read AF/SQL line output (00=MAIN selection for the [DATA], 01=SUB selection for the [DATA] 17)
1A|05 00 51|00 to 02|Send/read (00=VSEND select OFF 18, 01=UHF Only selection for VSEND, 02=VSEND select ON)
1A|05 00 52|00/01|Send/read (00=external keypad OFF 19, 01=KEYER SEND selection for the external keypad 20)
1A|05 00 53|00/01|Send/read USB audio squelch (00=OFF (OPEN), 01=ON 21 186)
1A|05 00 54|0000 to 0255|Send/read USB modulation level (0000=0% to 0255=100%)
1A|05 00 55|00/01|Send/read 9600 bps mode (00=OFF, 01=ON)
1A|05 00 56|00 to 03|Send/read input during DATA mode OFF (00=MIC selection for the modula- tion, 01=ACC selection for the modula- tion, 02=MIC+ACC selection for the modulation, 03=USB selection for the modula- tion)
1A|05 00 57|00 to 03|Send/read input during DATA mode ON (00=MIC selection for the modula- tion, 01=ACC selection for the modula- tion, 02=MIC+ACC selection for the modulation, 03=USB selection for the modula- tion)
1A|05 00 58|00/01|Send/read CI-V transceive (00=OFF, 01=ON)
1A|05 00 59|00 to 02|Send/read selection for “USB2” (COM port) function (00=no function, 01=RTTY, 02=DVdat)
1A|05 00 60|00 to 02|Send/read selection for [DATA1] function (00=no function, 01=RTTY, 02=DVdat)
1A|05 00 61|00/01|Send/read selection for GPS Out (00=OFF, 01=DATA->USB2)
1A|05 00 62|00/01|Send/read bps selection for GPS position data transmission speed of [DATA1] (00=4800, 01=9600)
1A|05 00 63|00 to 04|Send/read bps selection for RTTY Decode Baud rate (00=300, 01=1200, 02=4800, 03=9600, 04=19200)
1A|05 00 64|00/01|Send/read Calibration marker (00=OFF, 01=ON)
1A|05 00 65|0000 to 0255|Send/read reference frequency (0000=0% to 0255=100%)
1A|05 00 66|00 to 10|Send/read COMP level (00= Minimum to 10= Maximum)
1A|05 00 67|see p. 192|Send/read SSB RX HPF/LPF setting
1A|05 00 68|00 to 10|Send/read SSB RX Tone (Bass) level (00=–5 to 10=+5)
1A|05 00 69|00 to 10|Send/read SSB RX Tone (Treble) level (00=–5 to 10=+5)
1A|05 00 70|00 to 10|Send/read SSB TX Tone (Bass) level (00=–5 to 10=+5)
1A|05 00 71|00 to 10|Send/read SSB TX Tone (Treble) level (00=–5 to 10=+5)
1A|05 00 72|see p. 192|Send/read SSB TX bandwidth for WIDE
1A|05 00 73|see p. 192|Send/read SSB TX bandwidth for MID
1A|05 00 74|see p. 192|Send/read SSB TX bandwidth for NAR- ROW
1A|05 00 75|see p. 192|Send/read AM RX HPF/LPF setting
1A|05 00 76|00 to 10|Send/read AM RX tone (Bass) level (00=–5 to 10=+5)
1A|05 00 77|00 to 10|Send/read AM RX Tone (Treble) level (00=–5 to 10=+5)
1A|05 00 78|00 to 10|Send/read AM TX tone (Bass) level (00=–5 to 10=+5)
1A|05 00 79|00 to 10|Send/read AM TX Tone (Treble) level (00=–5 to 10=+5)
1A|05 00 80|see p. 192|Send/read FM RX HPF/LPF setting
1A|05 00 81|00 to 10|Send/read FM RX tone (Bass) level (00=–5 to 10=+5)
1A|05 00 82|00 to 10|Send/read FM RX Tone (Treble) level (00=–5 to 10=+5)
1A|05 00 83|00 to 10|Send/read FM TX tone (Bass) level (00=–5 to 10=+5)
1A|05 00 84|00 to 10|Send/read FM TX Tone (Treble) level (00=–5 to 10=+5)
1A|05 00 85|see p. 192|Send/read DV RX HPF/LPF setting
1A|05 00 86|00 to 10|Send/read DV RX tone (Bass) level (00=–5 to 10=+5)
1A|05 00 87|00 to 10|Send/read DV RX Tone (Treble) level (00=–5 to 10=+5)
1A|05 00 88|00 to 10|Send/read DV TX tone (Bass) level (00=–5 to 10=+5)
1A|05 00 89|00 to 10|Send/read DV TX Tone (Treble) level (00=–5 to 10=+5)
1A|05 00 90|see p. 192|Send/read CW RX HPF/LPF setting
1A|05 00 91|see p. 192|Send/read RTTY RX HPF/LPF setting
1A|05 00 92|00 to 04|Send/read number style (00=Normal selection for contest, 01=“190 →ANO” selection for con- test, 02=“190 →ANT” selection for con- test, 03=“90 →NO” selection for con- test, 04=“90 →NT” selection for contest)
1A|05 00 93|01 to 04|Send/read selection for count up trig- ger channel (01=M1, 02=M2, 03=M3, 04=M4)
1A|05 00 94|0001 to 9999|Send/read present number (0001=1 to 9999=9999)
1A|05 00 95|0000 to 0255|Send/read CW sidetone gain (0000=0% to 0255=100%)
1A|05 00 96|00/01|Send/read CW sidetone gain limit (00=OFF, 01=ON)
1A|05 00 97|01 to 60|Send/read CW keyer repeat time (01=1 sec. to 60=60 sec.)
1A|05 00 98|00/01|Send/read display (00=Normal selection for message, 01=Message selection for mes- sage)
1A|05 00 99|28 to 45|Send/read CW keyer dot/dash ratio (28=1:1:2.8 to 45=1:1:4.5)
1A|05 01 00|00 to 03|Send/read msec. selection for CW Rise time (00=2, 01=4, 02=6, 03=8)
1A|05 01 01|00/01|Send/read selection for paddle polarity (00=Normal, 01=Reverse)
1A|05 01 02|00 to 02|Send/read selection for keyer type (00=Straight, 01=BUG-Key, 02=ELEC-Key)
1A|05 01 03|00/01|Send/read Mic. up/down keyer (00=OFF, 01=ON)
1A|05 01 04|00 to 02|Send/read Hz selection for RTTY mark frequency (00=1275, 01=1615, 02=2125)
1A|05 01 05|00 to 02|Send/read Hz selection for RTTY shift width (00=170, 01=200, 02=425)
1A|05 01 06|00/01|Send/read selection for RTTY keying polarity (00=Normal, 01=Reverse)
1A|05 01 07|00/01|Send/read RTTY decode USOS (00=OFF, 01=ON)
1A|05 01 08|00/01|Send/read selection for RTTY decode new line code (00=“CR,LF,CR+LF”, 01=“CR+LF”)
1A|05 01 09|00/01|Send/read lines selection for number of RTTY decoder line (00=2, 01=3)
1A|05 01 10|00/01|Send/read Scan speed (00=Low, 01=High)
1A|05 01 11|00/01|Send/read Scan resume (00=OFF, 01=ON)
1A|05 01 12|00/01|Send/read selection for MAIN DIAL function during a scan (00=OFF, 01=Up/Down)
1A|05 01 13|0000 to 0255|Send/read NB level (HF/50 MHz) (0000=0% to 0255=100%)
1A|05 01 14|00 to 09|Send/read NB depth (HF/50 MHz) (00=1 to 09=10)
1A|05 01 15|0000 to 0255|Send/read NB width (HF/50 MHz) (0000=1 to 0255=100)
1A|05 01 16|0000 to 0255|Send/read NB level (144 MHz) (0000=0% to 0255=100%)
1A|05 01 17|00 to 09|Send/read NB depth (144 MHz) (00=1 to 09=10)
1A|05 01 18|0000 to 0255|Send/read NB width (144 MHz) (0000=1 to 0255=100)
1A|05 01 19|0000 to 0255|Send/read NB level (430 MHz) (0000=0% to 0255=100%)
1A|05 01 20|00 to 09|Send/read NB depth (430 MHz) (00=1 to 09=10)
1A|05 01 21|0000 to 0255|Send/read NB width (430 MHz) (0000=1 to 0255=100)
1A|05 01 22|0000 to 0255|Send/read NB level (1200 MHz) (0000=0% to 0255=100%)
1A|05 01 23|00 to 09|Send/read NB depth (1200 MHz) (00=1 to 09=10)
1A|05 01 24|0000 to 0255|Send/read NB width (1200 MHz) (0000=1 to 0255=100)
1A|05 01 25|0000 to 0255|Send/read VOX gain (0000=0% to 0255=100%)
1A|05 01 26|0000 to 0255|Send/read ANTI-VOX gain (0000=0% to 0255=100%)
1A|05 01 27|00 to 20|Send/read VOX delay time (00=0.0 sec. to 20=2.0 sec.)
1A|05 01 28|00 to 03|Send/read (00=VOX voice delay OFF, 01=Short selection for VOX voice delay, 02=Mid selection for VOX voice delay, 03=Long selection for VOX voice delay)
1A|05 01 29|0020 to 0130|Send/read BK-IN delay time 1 (0020=2.0d to 0130=13.0d)
1A|05 01 30|0000 to 0255|Send/read MONITOR gain 2 (0000=0% to 0255=100%)
1A|05 01 31|00 to 02|Send/read (00=Standby Beep OFF, 01=ON-1 selection for Standby 3 Beep, 02=ON-2 selection for Standby Beep 4)
1A|05 01 32|00/01|Send/read Auto Reply (00=OFF, 01=ON 5)
1A|05 01 33|00/01|Send/read selection for DV Data TX (00=PTT, 01=Auto)
1A|05 01 34|00 to 02|Send/read (00=Auto selection for Digital Moni- 6 tor, 01=Digital selection for Digital Monitor 7, 02=Analog selection for Digital Monitor 8)
1A|05 01 35|00/01|Send/read Digital RPT Set (00=OFF, 01=ON)
1A|05 01 36|00/01|Send/read (00=RX Call Sign Auto Write OFF 9, 01=Auto selection for RX Call Sign Auto Write 10)
1A|05 01 37|00/01|Send/read (00=RX RPT Call Sign Auto Write OFF, 01=Auto selection for RX RPT Call 11 Sign Auto Write)
1A|05 01 38|00/01|Send/read DV Auto Detect (00=OFF, 01=ON 12)
1A|05 01 39|00 to 02|Send/read (00=Call Sign Edit Record OFF, 01=Select selection for Call Sign 13 Edit Record, 02=Auto selection for Call Sign Edit Record 14)
1A|05 01 40|00/01|Send/read (00=Gateway Auto Set OFF, 01=Auto selection for Gateway Auto Set 15)
1A|05 01 41|00/01|Send/read (00=ALL selection for RX Record (RPT) 16, 01=Latest Only selection for RX Record (RPT))
1A|05 01 42|00/01|Send/read (00=RX Call Sign Auto Display OFF 17, 01=Auto selection for RX Call Sign Auto Display 18)
1A|05 01 43|00 to 02|Send/read (00=TX Call Sign Display OFF, 01=UR selection for TX Call Sign Display 19, 02=MY selection for TX Call Sign Display)
1A|05 01 44|00/01|Send/read (00=RX Message Display OFF 20, 01=Auto selection for RX Message Display 21)
1A|05 01 45|00/01|Send/read Scrolling speed (00=slow, 01=fast 188)
1A|05 01 46|00/01|Send/read DR Call Sign Popup (00=OFF, 01=ON)
1A|05 01 47|00/01|Send/read Opening Call Sign (00=OFF, 01=ON)
1A|05 01 48|00/01|Send/read BK function (00=OFF, 01=ON)
1A|05 01 49|00/01|Send/read EMR mode (00=OFF, 01=ON)
1A|05 01 50|0000 to 0255|Send/read EMR AF Level (0000=0% to 0255=100%)
1A|05 01 51|00/01|Send/read bps selection for GPS Receiver Baud (00=4800, 01=9600)
1A|05 01 52|00/01|Send/read Format (00=ddd˚mm.mm’ selection for Po- sition, 01=ddd˚mm’ss” selection for Posi- tion)
1A|05 01 53|00/01|Send/read unit (00=Meter selection for the display- ing, 01=Feet/Mile selection for the dis- playing)
1A|05 01 54|00/01|Send/read REF selection for com- pass direction (00=North, 01=South)
1A|05 01 55|see p. 192|Send/read UTC Offset
1A|05 01 56|00/01|Send/read GPS Indicator (00=OFF, 01=ON)
1A|05 01 57|00/01|Send/read input method (00=GPS selection for MY Position, 01=Manual selection for MY Posi- tion)
1A|05 01 58|see p. 192|Send/read my position information
1A|05 01 59|see p. 193|Send/read Alarm Area1
1A|05 01 60|00 to 02|Send/read selection for Alarm Area2 (00=Limited, 01=Extended, 02=Both)
1A|05 01 61|00 to 08|Send/read (00=GPS Auto TX OFF, 01=5 sec. selection for GPS Auto TX interval, 02=10 sec. selection for GPS Auto TX interval, 03=30 sec. selection for GPS Auto TX interval, 04=1 min. selection for GPS Auto TX interval, 05=3 min. selection for GPS Auto TX interval, 06=5 min. selection for GPS Auto TX interval, 07=10 min. selection for GPS Auto TX interval, 08=30 min. selection for GPS Auto TX interval)
1A|05 01 62|00 to 02|Send/read selection for GPS TX Mode (00=Disable, 01=GPS, 02=GPS-A)
1A|05 01 63|00/01|Send/read GPS Sentence (RMC) (00=OFF, 01=ON)
1A|05 01 64|00/01|Send/read GPS Sentence (GGA) (00=OFF, 01=ON)
1A|05 01 65|00/01|Send/read GPS Sentence (GLL) (00=OFF, 01=ON)
1A|05 01 66|00/01|Send/read GPS Sentence (GSA) (00=OFF, 01=ON)
1A|05 01 67|00/01|Send/read GPS Sentence (VTG) (00=OFF, 01=ON)
1A|05 01 68|00/01|Send/read GPS Sentence (GSV) (00=OFF, 01=ON)
1A|05 01 69|see p. 193|Send/read Unproto Address
1A|05 01 70|00/01|Send/read (00=position data extension OFF, 01=Course/Speed selection for position data extension)
1A|05 01 71|00 to 02|Send/read (00=Time Stamp OFF, 01=DHM selection for Time Stamp, 02=HMS selection for Time Stamp)
1A|05 01 72|00 to 16|Send/read GPS-A Symbol, (=00=Ambulance, (01=Bus, 02=Fire Truck, 03=Bicycle, 04=Yacht, 05=Helicopter, 06=Small Aircraft, 07=Ship, 08=Car, 09=Motorcycle, 10=Balloon, 11=Jeep, 12=RV, 13=Truck, 14=Van, 15=House QTH(VHF), 16=Other))
1A|05 01 73|see p. 193|Send/read GPS-A Symbol Other
1A|05 01 74|00 to 16|Send/read GPS-A SSID (00=--, 01=(-0), 02=-1 to 16, -15)
1A|05 01 75|see p. 193|Send/read Comment
1A|05 01 76|see p. 193|Send/read Comment (Extension)
1A|05 01 77|see p. 193|Send/read GPS TX Message
1A|06|see p. 193|Send/read DATA mode selection
1A|07|see p. 196|Send/read Satellite memory contents
1B|00|see p. 193|Send/read Repeater tone frequency
1B|01|see p. 193|Send/read Tone squelch frequency
1B|02|see p. 193|Send/read DTCS code and polarity
1B|07|see p. 193|Send/read CSQL code (DV mode)
1C|00|00/01|Send/read Transceiver’s status (00=(RX), 01=(TX))
1C|01|00 to 02|Send/read (00=Antenna tuner OFF (through), 01=Antenna tuner ON, 02=Manual tuning selection)
1C|02|00/01|Send/read Transmit frequency monitor check (00=OFF, 01=ON)
1E|00|none|Read number of available TX frequency band
1E|01|see p. 191|Read TX band edge frequencies
1E|02|none|Read number of user-set TX frequency band
1E|03|see p. 191|Send/read User-set TX band edge fre- quencies
1F|00|see p. 193|Send/read DV MY call sign
1F|01|see p. 194|Send/read DV TX call signs
1F|02|see p. 194|Send/read DV TX message
20|0000|02 to 02|Send/read Auto DV RX Callsigns output (00*2=OFF, 01*2=ON)
20|01|see p. 194|Output DV RX Callsigns
20|02|see p. 194|Read DV RX Callsigns
20|0100|02 to 02|Send/read Auto DV RX message output (00*2=OFF, 01*2=ON)
20|0200|02 to 02|Send/read Auto DV RX status output (00*2=OFF, 01*2=ON)
";
        const string T_ic7400 = @"
00||BCD 5 bytes frequency|Send frequency data
01|Same|none|as Send mode data 06
02||none (read) -> 2x BCD 5 bytes with separator 2D|Read band edge frequencies
03||BCD 5 bytes frequency|Read operating frequency
04||mode byte + filter byte|Read operating mode
05||BCD 5 bytes frequency|Set operating frequency
06|00|none|Select LSB
06|01|none|Select USB
06|02|none|Select AM
06|03|none|Select CW
06|04|none|Select RTTY
06|05|none|Select FM
06|07|none|Select CW-R
06|08|none|Select RTTY-R
07||none|Select VFO mode
07|00|none|Select VFO A
07|01|none|Select VFO B
07|A0|none|Equalize VFO A and VFO B
07|B0|none|Exchange VFO A and VFO B
08||BCD 2 bytes memory channel|Select memory mode
08|0001–0101|none|Select memory channel *P1=0100, P2=0101
08|0102|none|Select the call channel
09||none|Memory write
0A||none|Memory to VFO
0B||none|Memory clear
0C||BCD 3 bytes|Read offset frequency
0D||BCD 3 bytes|Set offset frequency
0E|00|none|Scan stop
0E|01|none|Programmed/memory scan start
0E|02|none|Programmed scan start
0E|03|none|∂F scan start
0E|12|none|Fine programmed scan start
0E|13|none|Fine ∂F scan start
0E|22|none|Memory scan start
0E|23|none|Select memory scan start
0E|A1–A7|01 to 07|Set ∂F scan span (A1=±5 kHz, A2=±10 kHz, A3=±20 kHz, A4=±50 kHz, A5=±100 kHz, A6=±500 kHz, A7=±1 MHz)
0E|B0|none|Set as non-select channel
0E|B1|none|Set as select channel
0E|D0|none|Set scan resume OFF
0E|D3|none|Set scan resume ON
0F|00|none|Turn the split function OFF
0F|01|none|Turn the split function ON
0F|10|none|Select simplex operation
0F|11|none|Select –DUP operation
0F|12|none|Select +DUP operation
10|00|none|Select 10 Hz (1 Hz) tuning step
10|01|none|Select 100 Hz tuning step
10|02|none|Select 1 kHz tuning step
10|03|none|Select 5 kHz tuning step
10|04|none|Select 9 kHz tuning step
10|05|none|Select 10 kHz tuning step
10|06|none|Select 12.5 kHz tuning step
10|07|none|Select 20 kHz tuning step
10|08|none|Select 25 kHz tuning step
11||00/01|Select/read attenuator (0=OFF, 1=ON)
12||00/01|Select/read antenna selection (0=ANT1, 1=ANT2)
13|00|00 to 02|Announce with voice synthesizer (00=all data, 01=frequency and S-meter, 02=receive mode)
14|01|0000 to 0255|[AF] level setting (0=max. CCW to 255=max. CW)
14|02|0000 to 0255|[RF] level setting (0=max. CCW to 255=11 o’clock)
14|03|0000 to 0255|[SQL] level setting (0=11 o’clock to 255=max. CW)
14|06|0000 to 0255|[NR] level setting (0=min. to 255=max.)
14|07|0000 to 0255|Inside [TWIN PBT] setting or IF shift setting (0=max. CCW, 128=center, 255=max. CW)
14|08|0000 to 0255|Outside [TWIN PBT] setting (0=max. CCW, 128=center, 255=max. CW)
14|09|0000 to 0255|[CW PITCH] setting (0=300 Hz, 128=600 Hz, 255=900 Hz)
14|0A|0000 to 0255|[RF PWR] setting (0=mini. to 255=max.)
14|0B|0000 to 0255|[MIC GAIN] setting (0=mini. to 255=max.)
14|0C|0000 to 0255|[KEY SPEED] setting (0=slow to 255=fast)
14|0D|0000 to 0255|[NOTCH] setting (0=low freq. to 255=high freq.)
14|0E|00 to 10|COMP Level Delay setting (0=0 to 10=10)
14|0F|0000 to 0130|Break-IN DELAY setting (20=2.0d to 130=13.0d)
15|01|1 byte 00/01|Read squelch condition
15|02|BCD 2 bytes 0000~0255|Read S-meter level
15|11|BCD 2 bytes 0000~0255|Read RF power meter
15|12|BCD 2 bytes 0000~0255|Read SWR meter
15|13|BCD 2 bytes 0000~0255|Read ALC meter
16|02|00 to 02|Preamp (0=OFF; 1=preamp 1; 2=preamp 2)
16|12|00 to 03|AGC selection (0=OFF; 1=Slow; 2=Mid; 3=Fast)
16|22|00/01|Noise blanker (0=OFF; 1=ON)
16|40|00/01|Noise reduction (0=OFF; 1=ON)
16|41|00/01|Auto notch (0=OFF; 1=ON)
16|42|00/01|Repeater tone (0=OFF; 1=ON)
16|43|00/01|Tone squelch (0=OFF; 1=ON)
16|44|00/01|Speech compressor (0=OFF; 1=ON)
16|45|00/01|Monitor (0=OFF; 1=ON)
16|46|00/01|VOX function (0=OFF; 1=ON)
16|47|00 to 02|Break-in (0=OFF; 1=semi break- in; 2=full break-in)
16|48|00/01|Manual notch (0=OFF; 1=ON)
16|49|00/01|RTTY ﬁlter (0=OFF; 1=ON)
16|4B|00/01|DTCS (0=OFF; 1=ON)
16|4C|00/01|VSC (0=OFF; 1=ON)
19|00|none|Read the transceiver ID
1A|00||Send/read memory contents (see p. 97 for details)
1A|01||Send/read band stacking register contents (see p. 97 for details)
1A|02||Send/read memory keyer con- tents (see p. 97 for details)
1A|03|00 to 31|Send/read the selected ﬁlter width (0=50 Hz to 40/31=3600/2700 Hz)
1A|04|00 to 13|Send/read the selected AGC time constant (0=OFF, 1=0.1/0.3 sec. to 13=6.0/8.0 sec.)
1A|05 01|0000 to 0255|Send/read LCD contrast (0=0% to 255=100%)
1A|05 02|0000 to 0255|Send/read LCD backlight (0=0% to 255=100%)
1A|05 03|0000 to 0255|Send/read beep gain (0=min. to 255=max.)
1A|05 04|00/01|Send/read beep gain limit (0=OFF, 1=ON)
1A|05 05|00/01|Send/read calibration marker (0=OFF, 1=ON)
1A|05 06|00/01|Send/read conﬁrmation beep (0=OFF, 1=ON)
1A|05 07|00/01|Send/read band edge beep (0=OFF, 1=ON)
1A|05 08|00 to 02|Send/read RF/SQL control set (0=Auto, 1=SQL, 2=RF+SQL)
1A|05 09|00/01|Send/read meter peak hold set (0=OFF, 1=ON)
1A|05 10|00/01|Send/read COMP meter set (0=OFF, 1=ON)
1A|05 11|00/01|Send/read quick split set (0=OFF, 1=ON)
1A|05 12||Send/read split offset –9.999 to +9.999 MHz (see p. 98 for details)
1A|05 13|00/01|Send/read split lock set (0=OFF, 1=ON)
1A|05 14||Send/read duplex offset 0.000 to 9.999 MHz for HF (see p. 98 for details)
1A|05 15||Send/read duplex offset 0.000 to 9.999 MHz for 50 MHz band (see p. 98 for details)
1A|05 16||Send/read duplex offset 0.000 to 9.999 MHz for 144 MHz band (see p. 98 for details)
1A|05 17|00/01|Send/read one touch repeater set (0=DUP–, 1=DUP+)
1A|05 18|00 to 02|Send/read auto repeater set (0=OFF, 1=ON-1, 2=ON-2)
1A|05 19|00/01|Send/read tuner auto start set (0=OFF, 1=ON)
1A|05 20|00/01|Send/read PTT tune set (0=OFF, 1=ON)
1A|05 21|00/01|Send/read 9600 bps mode set (0=OFF, 1=ON)
1A|05 22|00 to 02|Send/read antenna selection (0=OFF, 1=Manual, 2=Auto)
1A|05 23|00/01|Send/read speech language (0=English, 1=Japanese)
1A|05 24|00/01|Send/read speech speed (0=Slow, 1=Fast)
1A|05 25|00/01|Send/read S-level speech (0=OFF, 1=ON)
1A|05 26|00/01|Send/read memo pad numbers (0=5 ch, 1=10 ch)
1A|05 27|00 to 02|Send/read main dial auto TS (0=OFF, 1=Low, 2=High)
1A|05 28|00/01|Send/read mic. up/down speed (0=Low, 1=High)
1A|05 29|00/01|Send/read quick RIT/∂TX clear function (0=OFF, 1=ON)
1A|05 30|00/01|Send/read PBT shifting value popup set (0=OFF, 1=ON)
1A|05 31|00/01|Send/read IF ﬁlter width popup set (0=OFF, 1=ON)
1A|05 32|00/01|Send/read SSB/CW synchronous tuning function (0=OFF, 1=ON)
1A|05 33|00/01|Send/read CW normal side set (0=LSB, 1=USB)
1A|05 34|00/01|Send/read keyer 1st menu set (0=Keyer-root, 1=Keyer-send)
1A|05 35|00/01|Send/read external keypad set (0=OFF, 1=Keyer send)
1A|05 36|00/01|Send/read CI-V transceive set (0=OFF, 1=ON)
1A|05 37|00/01|Send/read CI-V 731 mode set (0=OFF, 1=ON)
1A|05 38|00 to 10|Send/read speech compressor level set (0=0 to 10=10)
1A|05 39|00 to 10|Send/read SSB TX Tone (Bass) level (0 =–5 to 10=+5)
1A|05 40|00 to 10|Send/read SSB TX Tone (Treble) level (0=–5 to 10=+5)
1A|05 41|00 to 10|Send/read SSB RX Tone (Bass) level (0 =–5 to 10=+5)
1A|05 42|00 to 10|Send/read SSB RX Tone (Treble) level (0=–5 to 10=+5)
1A|05 43|00 to 10|Send/read AM TX Tone (Bass) level (0 =–5 to 10=+5)
1A|05 44|00 to 10|Send/read AM TX Tone (Treble) level (0=–5 to 10=+5)
1A|05 45|00 to 10|Send/read AM RX Tone (Bass) level (0 =–5 to 10=+5)
1A|05 46|00 to 10|Send/read AM RX Tone (Treble) level (0=–5 to 10=+5)
1A|05 47|00 to 10|Send/read FM TX Tone (Bass) level (0 =–5 to 10=+5)
1A|05 48|00 to 10|Send/read FM TX Tone (Treble) level (0=–5 to 10=+5)
1A|05 49|00 to 10|Send/read FM RX Tone (Bass) level (0 =–5 to 10=+5)
1A|05 50|00 to 10|Send/read FM RX Tone (Treble) level (0=–5 to 10=+5)
1A|05 51|00 to 04|Send/read contact number style (0=Normal, 1=190→ANO, 2=190→ANT, 3=90→NO, 4=90→NT)
1A|05 52|01 to 04|Send/read count up trigger chan- nel (1=M1, 2=M2, 3=M3, 4=M4)
1A|05 53||Send/read present number (1–9999)
1A|05 54|0000 to 0255|Send/read CW side tone gain (0=min. to 255=max.)
1A|05 55|00/01|Send/read CW side tone gain limit (0=OFF, 1=ON)
1A|05 56|01 to 60|Send/read CW keyer repeat time (1=1 sec. to 60=60 sec.)
1A|05 57|28 to 45|Send/read CW keyer dot/dash ratio (28=1:1:2.8 to 45=1:1:4.5)
1A|05 58|00 to 03|Send/read rise time (0=2 msec., 1=4 msec., 2=6 msec., 3=8 msec.)
1A|05 59|00/01|Send/read paddle polarity (0=Normal, 1=Reverse)
1A|05 60|00 to 02|Send/read keyer type (0=Straight, 1=Bug-key, 2=ELEC-Key)
1A|05 61|00/01|Send/read mic. up/down keyer set (0=OFF, 1=ON)
1A|05 62|00 to 04|Send/read RTTY ﬁlter bandwidth (0=250 Hz, 1=300 Hz, 2=350 Hz, 3=500 Hz, 4=1 kHz)
1A|05 63|00/01|Send/read twin peak ﬁlter (0=OFF, 1=ON)
1A|05 64|00 to 02|Send/read RTTY mark frequency (0=1275 Hz, 1=1615 Hz, 2=2125 Hz)
1A|05 65|00 to 02|Send/read RTTY shift width (0=170 Hz, 1=200 Hz, 2=425 Hz)
1A|05 66|00/01|Send/read RTTY keying polarity (0=Normal, 1=Reverse)
1A|05 67|00/01|Send/read RTTY decode USOS (0=OFF, 1=ON)
1A|05 68|00/01|Send/read RTTY decode new line code (0=CR,LF,CR+LF, 1=CR+LF)
1A|05 69|00/01|Send/read number of RTTY de- coder line (0=2 lines, 1=3 lines)
1A|05 70|00/01|Send/read scan speed (0=Low, 1=High)
1A|05 71|00/01|Send/read scan resume (0=OFF, 1=ON)
1A|05 72|0000 to 0255|Send/read NB level (0=0% to 255=100%)
1A|05 73|0000 to 0255|Send/read VOX gain (0=0% to 255=100%)
1A|05 74|0000 to 0255|Send/read anti VOX gain (0=0% to 255=100%)
1A|05 75|00 to 20|Send/read VOX delay (0=0.0 sec. to 20=2.0 sec.)
1A|05 76|0000 to 0130|Send/read Break-IN delay set (20=2.0d to 130=13.0d)
1A|05 77|0000 to 0255|Send/read MONITOR level (0=0% to 255=100%)
1A|06|00/01|Send/read DATA mode (0=OFF, 1=ON)
1A|07|00 to 02|Send/read SSB transmit band- width (0=WIDE, 1=MID, 2=NAR)
1A|08|00/01|Send/read DSP ﬁlter shape (0= sharp, 1= soft)
1B|00|BCD 3 bytes|Set/read repeater tone frequency (see p. 98 for details)
1B|01|BCD 3 bytes|Set/read TSQL tone frequency (see p. 98 for details)
1B|02|BCD 3 bytes|Set/read DTCS code and polarity (see p. 98 for details)
1C|00|00/01|Set/read the transceiver’s condi- tion (0=Rx; 1=Tx)
1C|01|00 to 02|Send/read antenna tuner condition (00=OFF, 01=ON, 02=start tuning)
";
        const string T_ic746pro = @"
00||BCD 5 bytes frequency|Send frequency data
01|Same|none|as Send mode data 06
02||none (read) -> 2x BCD 5 bytes with separator 2D|Read band edge frequencies
03||BCD 5 bytes frequency|Read operating frequency
04||mode byte + filter byte|Read operating mode
05||BCD 5 bytes frequency|Set operating frequency
06|00|none|Select LSB
06|01|none|Select USB
06|02|none|Select AM
06|03|none|Select CW
06|04|none|Select RTTY
06|05|none|Select FM
06|07|none|Select CW-R
06|08|none|Select RTTY-R
07||none|Select VFO mode
07|00|none|Select VFO A
07|01|none|Select VFO B
07|A0|none|Equalize VFO A and VFO B
07|B0|none|Exchange VFO A and VFO B
08||BCD 2 bytes memory channel|Select memory mode
08|0001–0101|none|Select memory channel *P1=0100, P2=0101
08|0102|none|Select the call channel
09||none|Memory write
0A||none|Memory to VFO
0B||none|Memory clear
0C||BCD 3 bytes|Read offset frequency
0D||BCD 3 bytes|Set offset frequency
0E|00|none|Scan stop
0E|01|none|Programmed/memory scan start
0E|02|none|Programmed scan start
0E|03|none|∂F scan start
0E|12|none|Fine programmed scan start
0E|13|none|Fine ∂F scan start
0E|22|none|Memory scan start
0E|23|none|Select memory scan start
0E|A1–A7|01 to 07|Set ∂F scan span (A1=±5 kHz, A2=±10 kHz, A3=±20 kHz, A4=±50 kHz, A5=±100 kHz, A6=±500 kHz, A7=±1 MHz)
0E|B0|none|Set as non-select channel
0E|B1|none|Set as select channel
0E|D0|none|Set scan resume OFF
0E|D3|none|Set scan resume ON
0F|00|none|Turn the split function OFF
0F|01|none|Turn the split function ON
0F|10|none|Select simplex operation
0F|11|none|Select –DUP operation
0F|12|none|Select +DUP operation
10|00|none|Select 10 Hz (1 Hz) tuning step
10|01|none|Select 100 Hz tuning step
10|02|none|Select 1 kHz tuning step
10|03|none|Select 5 kHz tuning step
10|04|none|Select 9 kHz tuning step
10|05|none|Select 10 kHz tuning step
10|06|none|Select 12.5 kHz tuning step
10|07|none|Select 20 kHz tuning step
10|08|none|Select 25 kHz tuning step
11||00/01|Select/read attenuator (0=OFF, 1=ON)
12||00/01|Select/read antenna selection (0=ANT1, 1=ANT2)
13|00|00 to 02|Announce with voice synthesizer (00=all data, 01=frequency and S-meter, 02=receive mode)
14|01|0000 to 0255|[AF] level setting (0=max. CCW to 255=max. CW)
14|02|0000 to 0255|[RF] level setting (0=max. CCW to 255=11 o’clock)
14|03|0000 to 0255|[SQL] level setting (0=11 o’clock to 255=max. CW)
14|06|0000 to 0255|[NR] level setting (0=min. to 255=max.)
14|07|0000 to 0255|Inside [TWIN PBT] setting or IF shift setting (0=max. CCW, 128=center, 255=max. CW)
14|08|0000 to 0255|Outside [TWIN PBT] setting (0=max. CCW, 128=center, 255=max. CW)
14|09|0000 to 0255|[CW PITCH] setting (0=300 Hz, 128=600 Hz, 255=900 Hz)
14|0A|0000 to 0255|[RF PWR] setting (0=mini. to 255=max.)
14|0B|0000 to 0255|[MIC GAIN] setting (0=mini. to 255=max.)
14|0C|0000 to 0255|[KEY SPEED] setting (0=slow to 255=fast)
14|0D|0000 to 0255|[NOTCH] setting (0=low freq. to 255=high freq.)
14|0E|00 to 10|COMP Level Delay setting (0=0 to 10=10)
14|0F|0000 to 0130|Break-IN DELAY setting (20=2.0d to 130=13.0d)
15|01|1 byte 00/01|Read squelch condition
15|02|BCD 2 bytes 0000~0255|Read S-meter level
15|11|BCD 2 bytes 0000~0255|Read RF power meter
15|12|BCD 2 bytes 0000~0255|Read SWR meter
15|13|BCD 2 bytes 0000~0255|Read ALC meter
16|02|00 to 02|Preamp (0=OFF; 1=preamp 1; 2=preamp 2)
16|12|00 to 03|AGC selection (0=OFF; 1=Slow; 2=Mid; 3=Fast)
16|22|00/01|Noise blanker (0=OFF; 1=ON)
16|40|00/01|Noise reduction (0=OFF; 1=ON)
16|41|00/01|Auto notch (0=OFF; 1=ON)
16|42|00/01|Repeater tone (0=OFF; 1=ON)
16|43|00/01|Tone squelch (0=OFF; 1=ON)
16|44|00/01|Speech compressor (0=OFF; 1=ON)
16|45|00/01|Monitor (0=OFF; 1=ON)
16|46|00/01|VOX function (0=OFF; 1=ON)
16|47|00 to 02|Break-in (0=OFF; 1=semi break- in; 2=full break-in)
16|48|00/01|Manual notch (0=OFF; 1=ON)
16|49|00/01|RTTY ﬁlter (0=OFF; 1=ON)
16|4B|00/01|DTCS (0=OFF; 1=ON)
16|4C|00/01|VSC (0=OFF; 1=ON)
19|00|none|Read the transceiver ID
1A|00||Send/read memory contents (see p. 97 for details)
1A|01||Send/read band stacking register contents (see p. 97 for details)
1A|02||Send/read memory keyer con- tents (see p. 97 for details)
1A|03|00 to 31|Send/read the selected ﬁlter width (0=50 Hz to 40/31=3600/2700 Hz)
1A|04|00 to 13|Send/read the selected AGC time constant (0=OFF, 1=0.1/0.3 sec. to 13=6.0/8.0 sec.)
1A|05 01|0000 to 0255|Send/read LCD contrast (0=0% to 255=100%)
1A|05 02|0000 to 0255|Send/read LCD backlight (0=0% to 255=100%)
1A|05 03|0000 to 0255|Send/read beep gain (0=min. to 255=max.)
1A|05 04|00/01|Send/read beep gain limit (0=OFF, 1=ON)
1A|05 05|00/01|Send/read calibration marker (0=OFF, 1=ON)
1A|05 06|00/01|Send/read conﬁrmation beep (0=OFF, 1=ON)
1A|05 07|00/01|Send/read band edge beep (0=OFF, 1=ON)
1A|05 08|00 to 02|Send/read RF/SQL control set (0=Auto, 1=SQL, 2=RF+SQL)
1A|05 09|00/01|Send/read meter peak hold set (0=OFF, 1=ON)
1A|05 10|00/01|Send/read COMP meter set (0=OFF, 1=ON)
1A|05 11|00/01|Send/read quick split set (0=OFF, 1=ON)
1A|05 12||Send/read split offset –9.999 to +9.999 MHz (see p. 98 for details)
1A|05 13|00/01|Send/read split lock set (0=OFF, 1=ON)
1A|05 14||Send/read duplex offset 0.000 to 9.999 MHz for HF (see p. 98 for details)
1A|05 15||Send/read duplex offset 0.000 to 9.999 MHz for 50 MHz band (see p. 98 for details)
1A|05 16||Send/read duplex offset 0.000 to 9.999 MHz for 144 MHz band (see p. 98 for details)
1A|05 17|00/01|Send/read one touch repeater set (0=DUP–, 1=DUP+)
1A|05 18|00 to 02|Send/read auto repeater set (0=OFF, 1=ON-1, 2=ON-2)
1A|05 19|00/01|Send/read tuner auto start set (0=OFF, 1=ON)
1A|05 20|00/01|Send/read PTT tune set (0=OFF, 1=ON)
1A|05 21|00/01|Send/read 9600 bps mode set (0=OFF, 1=ON)
1A|05 22|00 to 02|Send/read antenna selection (0=OFF, 1=Manual, 2=Auto)
1A|05 23|00/01|Send/read speech language (0=English, 1=Japanese)
1A|05 24|00/01|Send/read speech speed (0=Slow, 1=Fast)
1A|05 25|00/01|Send/read S-level speech (0=OFF, 1=ON)
1A|05 26|00/01|Send/read memo pad numbers (0=5 ch, 1=10 ch)
1A|05 27|00 to 02|Send/read main dial auto TS (0=OFF, 1=Low, 2=High)
1A|05 28|00/01|Send/read mic. up/down speed (0=Low, 1=High)
1A|05 29|00/01|Send/read quick RIT/∂TX clear function (0=OFF, 1=ON)
1A|05 30|00/01|Send/read PBT shifting value popup set (0=OFF, 1=ON)
1A|05 31|00/01|Send/read IF ﬁlter width popup set (0=OFF, 1=ON)
1A|05 32|00/01|Send/read SSB/CW synchronous tuning function (0=OFF, 1=ON)
1A|05 33|00/01|Send/read CW normal side set (0=LSB, 1=USB)
1A|05 34|00/01|Send/read keyer 1st menu set (0=Keyer-root, 1=Keyer-send)
1A|05 35|00/01|Send/read external keypad set (0=OFF, 1=Keyer send)
1A|05 36|00/01|Send/read CI-V transceive set (0=OFF, 1=ON)
1A|05 37|00/01|Send/read CI-V 731 mode set (0=OFF, 1=ON)
1A|05 38|00 to 10|Send/read speech compressor level set (0=0 to 10=10)
1A|05 39|00 to 10|Send/read SSB TX Tone (Bass) level (0 =–5 to 10=+5)
1A|05 40|00 to 10|Send/read SSB TX Tone (Treble) level (0=–5 to 10=+5)
1A|05 41|00 to 10|Send/read SSB RX Tone (Bass) level (0 =–5 to 10=+5)
1A|05 42|00 to 10|Send/read SSB RX Tone (Treble) level (0=–5 to 10=+5)
1A|05 43|00 to 10|Send/read AM TX Tone (Bass) level (0 =–5 to 10=+5)
1A|05 44|00 to 10|Send/read AM TX Tone (Treble) level (0=–5 to 10=+5)
1A|05 45|00 to 10|Send/read AM RX Tone (Bass) level (0 =–5 to 10=+5)
1A|05 46|00 to 10|Send/read AM RX Tone (Treble) level (0=–5 to 10=+5)
1A|05 47|00 to 10|Send/read FM TX Tone (Bass) level (0 =–5 to 10=+5)
1A|05 48|00 to 10|Send/read FM TX Tone (Treble) level (0=–5 to 10=+5)
1A|05 49|00 to 10|Send/read FM RX Tone (Bass) level (0 =–5 to 10=+5)
1A|05 50|00 to 10|Send/read FM RX Tone (Treble) level (0=–5 to 10=+5)
1A|05 51|00 to 04|Send/read contact number style (0=Normal, 1=190→ANO, 2=190→ANT, 3=90→NO, 4=90→NT)
1A|05 52|01 to 04|Send/read count up trigger chan- nel (1=M1, 2=M2, 3=M3, 4=M4)
1A|05 53||Send/read present number (1–9999)
1A|05 54|0000 to 0255|Send/read CW side tone gain (0=min. to 255=max.)
1A|05 55|00/01|Send/read CW side tone gain limit (0=OFF, 1=ON)
1A|05 56|01 to 60|Send/read CW keyer repeat time (1=1 sec. to 60=60 sec.)
1A|05 57|28 to 45|Send/read CW keyer dot/dash ratio (28=1:1:2.8 to 45=1:1:4.5)
1A|05 58|00 to 03|Send/read rise time (0=2 msec., 1=4 msec., 2=6 msec., 3=8 msec.)
1A|05 59|00/01|Send/read paddle polarity (0=Normal, 1=Reverse)
1A|05 60|00 to 02|Send/read keyer type (0=Straight, 1=Bug-key, 2=ELEC-Key)
1A|05 61|00/01|Send/read mic. up/down keyer set (0=OFF, 1=ON)
1A|05 62|00 to 04|Send/read RTTY ﬁlter bandwidth (0=250 Hz, 1=300 Hz, 2=350 Hz, 3=500 Hz, 4=1 kHz)
1A|05 63|00/01|Send/read twin peak ﬁlter (0=OFF, 1=ON)
1A|05 64|00 to 02|Send/read RTTY mark frequency (0=1275 Hz, 1=1615 Hz, 2=2125 Hz)
1A|05 65|00 to 02|Send/read RTTY shift width (0=170 Hz, 1=200 Hz, 2=425 Hz)
1A|05 66|00/01|Send/read RTTY keying polarity (0=Normal, 1=Reverse)
1A|05 67|00/01|Send/read RTTY decode USOS (0=OFF, 1=ON)
1A|05 68|00/01|Send/read RTTY decode new line code (0=CR,LF,CR+LF, 1=CR+LF)
1A|05 69|00/01|Send/read number of RTTY de- coder line (0=2 lines, 1=3 lines)
1A|05 70|00/01|Send/read scan speed (0=Low, 1=High)
1A|05 71|00/01|Send/read scan resume (0=OFF, 1=ON)
1A|05 72|0000 to 0255|Send/read NB level (0=0% to 255=100%)
1A|05 73|0000 to 0255|Send/read VOX gain (0=0% to 255=100%)
1A|05 74|0000 to 0255|Send/read anti VOX gain (0=0% to 255=100%)
1A|05 75|00 to 20|Send/read VOX delay (0=0.0 sec. to 20=2.0 sec.)
1A|05 76|0000 to 0130|Send/read Break-IN delay set (20=2.0d to 130=13.0d)
1A|05 77|0000 to 0255|Send/read MONITOR level (0=0% to 255=100%)
1A|06|00/01|Send/read DATA mode (0=OFF, 1=ON)
1A|07|00 to 02|Send/read SSB transmit band- width (0=WIDE, 1=MID, 2=NAR)
1A|08|00/01|Send/read DSP ﬁlter shape (0= sharp, 1= soft)
1B|00|BCD 3 bytes|Set/read repeater tone frequency (see p. 98 for details)
1B|01|BCD 3 bytes|Set/read TSQL tone frequency (see p. 98 for details)
1B|02|BCD 3 bytes|Set/read DTCS code and polarity (see p. 98 for details)
1C|00|00/01|Set/read the transceiver’s condi- tion (0=Rx; 1=Tx)
1C|01|00 to 02|Send/read antenna tuner condition (00=OFF, 01=ON, 02=start tuning)
";
        const string T_ic756pro = @"
00||BCD 5 bytes frequency|Send frequency data
01|Same|none|as Send mode data 06
02||none (read) -> 2x BCD 5 bytes with separator 2D|Read band edge frequencies
03||BCD 5 bytes frequency|Read operating frequency
04||mode byte + filter byte|Read operating mode
05||BCD 5 bytes frequency|Set frequency data
06|00|none|Select LSB
06|01|none|Select USB
06|02|none|Select AM
06|03|none|Select CW
06|04|none|Select RTTY
06|05|none|Select FM
06|07|none|Select CW-R
06|08|none|Select RTTY-R
07||none|Select VFO mode
07|B0|none|Exchange main and sub readouts
07|B1|none|Equalize main and sub readouts
07|C0|none|Turn the dualwatch OFF
07|C1|none|Turn the dualwatch ON
07|D0|none|Select main readout
07|D1|none|Select sub readout
08||BCD 2 bytes memory channel|Select memory mode
08|0001–0101|none|Select memory channel P1=0100, P2=0101
09||none|Memory write
0A||none|Memory to VFO
0B||none|Memory clear
0E|00|none|Scan stop
0E|01|none|Programmed/memory scan start
0E|02|none|Programmed scan start
0E|03|none|∂F scan start
0E|12|none|Fine programmed scan start
0E|13|none|Fine ∂F scan start
0E|22|none|Memory scan start
0E|23|none|Select memory scan start 79
0E|A1–A7|01 to 07|Set ∂F scan span (A1=±5 kHz, A2=±10 kHz, A3=±20 kHz, A4=±50 kHz, A5=±100 kHz, A6=±500 kHz, A7=±1 MHz)
0E|B0|none|Set as non-select channel
0E|B1|none|Set as select channel
0E|D0|none|Set scan resume OFF
0E|D3|none|Set scan resume ON
0F|00|none|Turn the split function OFF
0F|01|none|Turn the split function ON
10|00|none|Select 10 Hz (1 Hz) tuning step
10|01|none|Select 100 Hz tuning step
10|02|none|Select 1 kHz tuning step
10|03|none|Select 5 kHz tuning step
10|04|none|Select 9 kHz tuning step
10|05|none|Select 10 kHz tuning step
10|06|none|Select 12.5 kHz tuning step
10|07|none|Select 20 kHz tuning step
10|08|none|Select 25 kHz tuning step
11|00|none|Attenuator OFF
11|06|none|Attenuator ON (6 dB)
11|12|none|Attenuator ON (12 dB)
11|18|none|Attenuator ON (18 dB)
12||0000/0001/0100/0101|Select/read antenna selection (00=ANT1, 01=ANT2 : add 0 or 1 to turn [RX ANT] OFF or ON, respectively)
13|00|00 to 02|Announce with voice synthesizer (00=all data, 01=frequency and S-meter, 02=receive mode)
14|01|0000 to 0255|[AF] level setting (0=max. CCW to 255=max. CW)
14|02|0000 to 0255|[RF] level setting (0=max. CCW to 255=11 o’clock)
14|03|0000 to 0255|[SQL] level setting (0=11 o’clock to 255=max. CW)
14|06|0000 to 0255|[NR] level setting (0=min. to 255=max.)
14|07|0000 to 0255|Inside [TWIN PBT] setting or IF shift setting (0=max. CCW, 128=center, 255=max. CW)
14|08|0000 to 0255|Outside [TWIN PBT] setting (0=max. CCW, 128=center, 255=max. CW)
14|09|0000 to 0255|[CW PITCH] setting (0=low pitch to 255=high pitch)
14|0A|0000 to 0255|[RF POWER] setting (0=mini. to 255=max.)
14|0B|0000 to 0255|[MIC GAIN] setting (0=mini. to 255=max.)
14|0C|0000 to 0255|[KEY SPEED] setting (0=slow to 255=fast)
14|0D|0000 to 0255|[NOTCH] setting (0=low freq. to 255=high freq.)
14|0E|0000 to 0255|[COMP] setting (0=mini. to 255=max.)
14|0F|0000 to 0255|[BK-IN DELAY] setting (0=short delay to 255=long delay)
14|10|0000 to 0255|[BAL] level setting (0=max. CCW, 128=center, 255=max. CW)
15|01|1 byte 00/01|Read squelch condition
15|02|BCD 2 bytes 0000~0255|Read S-meter level
16|02|00 to 02|Preamp (0=OFF; 1=preamp 1; 2=preamp 2)
16|12|01 to 03|AGC selection (1=Fast; 2=Mid; 3=Slow)
16|22|00/01|Noise blanker (0=OFF; 1=ON)
16|40|00/01|Noise reduction (0=OFF; 1=ON)
16|41|00/01|Auto notch (0=OFF; 1=ON)
16|42|00/01|Repeater tone (0=OFF; 1=ON)
16|43|00/01|Tone squelch (0=OFF; 1=ON)
16|44|00/01|Speech compressor (0=OFF; 1=ON)
16|45|00/01|Monitor (0=OFF; 1=ON)
16|46|00/01|VOX function (0=OFF; 1=ON)
16|47|00 to 02|Break-in (0=OFF; 1=semi break- in; 2=full break-in)
16|48|00/01|Manual notch (0=OFF; 1=ON)
16|49|00/01|RTTY ﬁlter (0=OFF; 1=ON)
19|00|none|Read the transceiver ID
1A|00||Send/read memory contents (see p. 82 for details)
1A|01||Send/read band stacking register contents (see p. 82 for details)
1A|02||Send/read memory keyer con- tents (see p. 82 for details)
1B|00|BCD 3 bytes|Set repeater tone frequency
1B|01|BCD 3 bytes|Set tone squelch tone frequency
1C|00|00/01|Set the transceiver to receive or transmit condition (0=Rx; 1=Tx)
1C|01|00 to 02|Send/read tuner function (00=OFF, 01=ON, 02=manual tune)
";
        const string T_ic756proii = @"
00||BCD 5 bytes frequency|Send frequency data
01|Same|none|as Send mode data 06
02||none (read) -> 2x BCD 5 bytes with separator 2D|Read band edge frequencies
03||BCD 5 bytes frequency|Read operating frequency
04||mode byte + filter byte|Read operating mode
05||BCD 5 bytes frequency|Set frequency data
06|00|none|Select LSB
06|01|none|Select USB
06|02|none|Select AM
06|03|none|Select CW
06|04|none|Select RTTY
06|05|none|Select FM
06|07|none|Select CW-R
06|08|none|Select RTTY-R
07||none|Select VFO mode
07|B0|none|Exchange main and sub readouts
07|B1|none|Equalize main and sub readouts
07|C0|none|Turn the dualwatch OFF
07|C1|none|Turn the dualwatch ON
07|D0|none|Select main readout
07|D1|none|Select sub readout
08||BCD 2 bytes memory channel|Select memory mode
08|0001–0101|none|Select memory channel P1=0100, P2=0101
09||none|Memory write
0A||none|Memory to VFO
0B||none|Memory clear
0E|00|none|Scan stop
0E|01|none|Programmed/memory scan start
0E|02|none|Programmed scan start
0E|03|none|∂F scan start
0E|12|none|Fine programmed scan start
0E|13|none|Fine ∂F scan start
0E|22|none|Memory scan start
0E|23|none|Select memory scan start 79
0E|A1–A7|01 to 07|Set ∂F scan span (A1=±5 kHz, A2=±10 kHz, A3=±20 kHz, A4=±50 kHz, A5=±100 kHz, A6=±500 kHz, A7=±1 MHz)
0E|B0|none|Set as non-select channel
0E|B1|none|Set as select channel
0E|D0|none|Set scan resume OFF
0E|D3|none|Set scan resume ON
0F|00|none|Turn the split function OFF
0F|01|none|Turn the split function ON
10|00|none|Select 10 Hz (1 Hz) tuning step
10|01|none|Select 100 Hz tuning step
10|02|none|Select 1 kHz tuning step
10|03|none|Select 5 kHz tuning step
10|04|none|Select 9 kHz tuning step
10|05|none|Select 10 kHz tuning step
10|06|none|Select 12.5 kHz tuning step
10|07|none|Select 20 kHz tuning step
10|08|none|Select 25 kHz tuning step
11|00|none|Attenuator OFF
11|06|none|Attenuator ON (6 dB)
11|12|none|Attenuator ON (12 dB)
11|18|none|Attenuator ON (18 dB)
12||0000/0001/0100/0101|Select/read antenna selection (00=ANT1, 01=ANT2 : add 0 or 1 to turn [RX ANT] OFF or ON, respectively)
13|00|00 to 02|Announce with voice synthesizer (00=all data, 01=frequency and S-meter, 02=receive mode)
14|01|0000 to 0255|[AF] level setting (0=max. CCW to 255=max. CW)
14|02|0000 to 0255|[RF] level setting (0=max. CCW to 255=11 o’clock)
14|03|0000 to 0255|[SQL] level setting (0=11 o’clock to 255=max. CW)
14|06|0000 to 0255|[NR] level setting (0=min. to 255=max.)
14|07|0000 to 0255|Inside [TWIN PBT] setting or IF shift setting (0=max. CCW, 128=center, 255=max. CW)
14|08|0000 to 0255|Outside [TWIN PBT] setting (0=max. CCW, 128=center, 255=max. CW)
14|09|0000 to 0255|[CW PITCH] setting (0=low pitch to 255=high pitch)
14|0A|0000 to 0255|[RF POWER] setting (0=mini. to 255=max.)
14|0B|0000 to 0255|[MIC GAIN] setting (0=mini. to 255=max.)
14|0C|0000 to 0255|[KEY SPEED] setting (0=slow to 255=fast)
14|0D|0000 to 0255|[NOTCH] setting (0=low freq. to 255=high freq.)
14|0E|0000 to 0255|[COMP] setting (0=mini. to 255=max.)
14|0F|0000 to 0255|[BK-IN DELAY] setting (0=short delay to 255=long delay)
14|10|0000 to 0255|[BAL] level setting (0=max. CCW, 128=center, 255=max. CW)
15|01|1 byte 00/01|Read squelch condition
15|02|BCD 2 bytes 0000~0255|Read S-meter level
16|02|00 to 02|Preamp (0=OFF; 1=preamp 1; 2=preamp 2)
16|12|01 to 03|AGC selection (1=Fast; 2=Mid; 3=Slow)
16|22|00/01|Noise blanker (0=OFF; 1=ON)
16|40|00/01|Noise reduction (0=OFF; 1=ON)
16|41|00/01|Auto notch (0=OFF; 1=ON)
16|42|00/01|Repeater tone (0=OFF; 1=ON)
16|43|00/01|Tone squelch (0=OFF; 1=ON)
16|44|00/01|Speech compressor (0=OFF; 1=ON)
16|45|00/01|Monitor (0=OFF; 1=ON)
16|46|00/01|VOX function (0=OFF; 1=ON)
16|47|00 to 02|Break-in (0=OFF; 1=semi break- in; 2=full break-in)
16|48|00/01|Manual notch (0=OFF; 1=ON)
16|49|00/01|RTTY ﬁlter (0=OFF; 1=ON)
19|00|none|Read the transceiver ID
1A|00||Send/read memory contents (see p. 82 for details)
1A|01||Send/read band stacking register contents (see p. 82 for details)
1A|02||Send/read memory keyer con- tents (see p. 82 for details)
1A|03|00 to 31|Send/read the selected ﬁlter width (0=50 Hz to 40/31=3600/2700 Hz)
1A|04|00 to 13|Send/read the selected AGC time constant (0=OFF, 1=0.1/0.3 sec. to 13=6.0/8.0 sec.)
1A|05 01|00 to 10|Send/read SSB TX Tone (Bass) level (0 =min. to 10=max.)
1A|05 02|00 to 10|Send/read SSB TX Tone (Treble) level (0=min. to 10=max.)
1A|05 03|0000 to 0255|Send/read MONITOR gain (0=min. to 255=max.)
1A|05 04|0000 to 0255|Send/read CW side tone gain (0=min. to 255=max.)
1A|05 05|00/01|Send/read CW side tone gain limit (0=OFF, 1=ON)
1A|05 06|0000 to 0255|Send/read beep gain (0=min. to 255=max.)
1A|05 07|00/01|Send/read beep gain limit (0=OFF, 1=ON)
1A|05 08|0000 to 0255|Send/read LCD contrast (0=0% to 255=100%)
1A|05 09|0000 to 0255|Send/read LCD backlight (0=0% to 255=100%)
1A|05 10|00 to 07|Send/read LCD horizontal position (0=1 to 7=8)
1A|05 11|00 to 07|Send/read switch backlight (0=1 to 7=8)
1A|05 12|00 to 07|Send/read display type (0=A, 1=B, 2=C, 3=D, 4=E, 5=F, 6=G, 7=H)
1A|05 13|00 to 06|Send/read display font (0=Basic1, 1=Basic2, 2=Pop, 3=7seg, 4=Italic1, 5=italic2, 6=Classic)
1A|05 14|00/01|Send/read memory name (0=OFF, 1=ON)
1A|05 15||Send/read my call setting (10-char- acter: see p. 82)
1A|05 16||Send/read current time (0000 to 2359)
1A|05 17||Send/read power-ON timer set (0000 to 2359)
1A|05 18|0000 to 0120|Send/read power-OFF period (5=5 min. to 120=120 min. in 5 min. step)
1A|05 19|00/01|Send/read calibration marker (0=OFF, 1=ON)
1A|05 20|00/01|Send/read conﬁrmation beep (0=OFF, 1=ON)
1A|05 21|00/01|Send/read band edge beep (0=OFF, 1=ON)
1A|05 22|00 to 02|Send/read RF/SQL control set (0=Auto, 1=SQL, 2=RF+SQL)
1A|05 23|00/01|Send/read quick dualwatch set (0=OFF, 1=ON)
1A|05 24|00/01|Send/read quick split set (0=OFF, 1=ON)
1A|05 25||Send/read FM split offset (HF) –4.000 to +4.000 MHz (see p. 82 for details)
1A|05 26||Send/read FM split offset (50 MHz) –4.000 to +4.000 MHz (see p. 82 for details)
1A|05 27|00/01|Send/read split lock set (0=OFF, 1=ON)
1A|05 28|00/01|Send/read tuner auto start set (0=OFF, 1=ON)
1A|05 29|00/01|Send/read PTT tune set (0=OFF, 1=ON)
1A|05 30|00 to 02|Send/read antenna selection (0=OFF, 1=Manual, 2=Auto)
1A|05 31|00 to 02|Send/read RTTY mark frequency (0=1275 Hz, 1=1615 Hz, 2=2125 Hz)
1A|05 32|00 to 02|Send/read RTTY shift width (0=170 Hz, 1=200 Hz, 2=425 Hz)
1A|05 33|00/01|Send/read RTTY keying polarity (0=Normal, 1=Reverse)
1A|05 34|00/01|Send/read RTTY decode USOS (0=OFF, 1=ON)
1A|05 35|00/01|Send/read RTTY decode new line code (0=CR,LF,CR+LF, 1=CR+LF)
1A|05 36|00/01|Send/read speech language (0=English, 1=Japanese)
1A|05 37|00/01|Send/read speech speed (0=slow, 1=fast)
1A|05 38|00/01|Send/read S-level speech (0=OFF, 1=ON)
1A|05 39|00/01|Send/read memo pad numbers (0=5 ch, 1=10 ch)
1A|05 40|00 to 02|Send/read main dial auto TS (0=OFF, 1=Low, 2=High)
1A|05 41|00/01|Send/read mic. up/down speed (0=Low, 1=High)
1A|05 42|00/01|Send/read CI-V transceive set (0=OFF, 1=ON)
1A|05 43|00/01|Send/read CI-V 731 mode set (0=OFF, 1=ON)
1A|05 44|00/01|Send/read TX spectrum scope set (0=OFF, 1=ON)
1A|05 45|00/01|Send/read spectrum scope max. hold set (0=OFF, 1=ON)
1A|05 46|00/01|Send/read voice auto monitor set (0=OFF, 1=ON)
1A|05 47|00 to 04|Send/read cut number style (0=Normal, 1=190→ANO, 2=90→ON, 3=190→ANT, 4=90→NT)
1A|05 48|01 to 04|Send/read count up trigger chan- nel (1=M1, 2=M2, 3=M3, 4=M4)
1A|05 49||Send/read present number (1–9999)
1A|05 50|01 to 60|Send/read CW keyer repeat time (1=1 sec. to 60=60 sec.)
1A|05 51|28 to 45|Send/read CW keyer dot/dash ratio (28=1:1:2.8 to 45=1:1:4.5)
1A|05 52|00 to 03|Send/read rise time (0=2 msec., 1=4 msec., 2=6 msec., 3=8 msec.)
1A|05 53|00/01|Send/read paddle polarity (0=Normal, 1=Reverse)
1A|05 54|00 to 02|Send/read keyer type (0=Straight, 1=Bug-key, 2=ELEC-Key)
1A|05 55|00/01|Send/read mic. up/down keyer set (0=OFF, 1=ON)
1A|05 56|00/01|Send/read scan speed (0=low, 1=high)
1A|05 57|00/01|Send/read scan resume (0=OFF, 1=ON)
1A|05 58|0000 to 0255|Send/read VOX gain (0=0% to 255=100%)
1A|05 59|0000 to 0255|Send/read anti VOX gain (0=0% to 255=100%)
1A|05 60|00 to 20|Send/read VOX delay (0=0.0 sec. to 20=2.0 sec.)
1A|05 61|00 to 04|Send/read RTTY ﬁlter bandwidth (0=250 Hz, 1=300 Hz, 2=350 Hz, 3=500 Hz, 4=1 kHz)
1A|05 62|00/01|Send/read twin peak ﬁlter (0=OFF, 1=ON)
1A|05 63|00/01|Send/read timer functions (0=OFF, 1=ON)
1A|05 64|00 to 03|Send/read DSP ﬁlter type (0=SSB: sharp; CW: sharp, 1=SSB: sharp; CW: soft, 2=SSB: soft CW: sharp, 3=SSB: soft CW: soft)
1A|05 65|00/01|Send/read quick RIT/∂TX clear function (0=OFF, 1=ON)
1A|05 66|00/01|Send/read SSB/CW synchronous tuning function (0=OFF, 1=ON)
1A|05 67|00/01|Send/read CW normal side set (0=LSB, 1=USB)
1A|05 68|00 to 03|Send/read external keypad type (0=OFF, 1=Keyer send, 2=Voice play (Tx), 3=Auto)
1A|05 69|0000 to 0255|Send/read NB level (0=0% to 255=100%)
1A|06|00/01|Send/read DATA mode (0=OFF, 1=ON)
1A|07|00 to 02|Send/read SSB transmit band- width (0=Wide, 1=Middle, 2=Nar- row)
1B|00|BCD 3 bytes|Set repeater tone frequency
1B|01|BCD 3 bytes|Set tone squelch tone frequency
1C|00|00/01|Set the transceiver to receive or transmit condition (0=Rx; 1=Tx)
1C|01|00 to 02|Send/read tuner function (00=OFF, 01=ON, 02=manual tune)
";
        const string T_ic756proiii = @"
00||BCD 5 bytes frequency|Send frequency data
01|Same|none|as Send mode data 06
02||none (read) -> 2x BCD 5 bytes with separator 2D|Read band edge frequencies
03||BCD 5 bytes frequency|Read operating frequency
04||mode byte + filter byte|Read operating mode
05||BCD 5 bytes frequency|Set frequency data
06|00|none|Select LSB
06|01|none|Select USB
06|02|none|Select AM
06|03|none|Select CW
06|04|none|Select RTTY
06|05|none|Select FM
06|07|none|Select CW-R
06|08|none|Select RTTY-R
07||none|Select VFO mode
07|B0|none|Exchange main and sub readouts
07|B1|none|Equalize main and sub readouts
07|C0|none|Turn the dualwatch OFF
07|C1|none|Turn the dualwatch ON
07|D0|none|Select main readout
07|D1|none|Select sub readout
08||BCD 2 bytes memory channel|Select memory mode
08|0001–0101|none|Select memory channel P1=0100, P2=0101
09||none|Memory write
0A||none|Memory to VFO
0B||none|Memory clear
0E|00|none|Scan stop
0E|01|none|Programmed/memory scan start
0E|02|none|Programmed scan start
0E|03|none|∂F scan start
0E|12|none|Fine programmed scan start
0E|13|none|Fine ∂F scan start
0E|22|none|Memory scan start
0E|23|none|Select memory scan start
0E|A1–A7|01 to 07|Set ∂F scan span (A1=±5 kHz, A2=±10 kHz, A3=±20 kHz, A4=±50 kHz, A5=±100 kHz, A6=±500 kHz, A7=±1 MHz)
0E|B0|none|Set as non-select channel
0E|B1|none|Set as select channel
0E|D0|none|Set scan resume OFF
0E|D3|none|Set scan resume ON
0F|00|none|Turn the split function OFF
0F|01|none|Turn the split function ON
10|00|none|Select 10 Hz (1 Hz) tuning step
10|01|none|Select 100 Hz tuning step
10|02|none|Select 1 kHz tuning step
10|03|none|Select 5 kHz tuning step
10|04|none|Select 9 kHz tuning step
10|05|none|Select 10 kHz tuning step
10|06|none|Select 12.5 kHz tuning step
10|07|none|Select 20 kHz tuning step
10|08|none|Select 25 kHz tuning step
11|00|none|Attenuator OFF
11|06|none|Attenuator ON (6 dB)
11|12|none|Attenuator ON (12 dB)
11|18|none|Attenuator ON (18 dB)
12||0000/0001/0100/0101|Select/read antenna selection (00=ANT1, 01=ANT2 : add 0 or 1 to turn [RX ANT] OFF or ON, respectively)
13|00|00 to 02|Announce with voice synthesizer (00=all data, 01=frequency and S-meter, 02=receive mode)
14|01|0000 to 0255|[AF] level setting (0=max. CCW to 255=max. CW)
14|02|0000 to 0255|[RF] level setting (0=max. CCW to 255=11 o’clock)
14|03|0000 to 0255|[SQL] level setting (0=11 o’clock to 255=max. CW)
14|06|0000 to 0255|[NR] level setting (0=min. to 255=max.)
14|07|0000 to 0255|Inside [TWIN PBT] setting or IF shift setting (0=max. CCW, 128=center, 255=max. CW)
14|08|0000 to 0255|Outside [TWIN PBT] setting (0=max. CCW, 128=center, 255=max. CW)
14|09|0000 to 0255|[CW PITCH] setting (0=low pitch to 255=high pitch)
14|0A|0000 to 0255|[RF POWER] setting (0=mini. to 255=max.)
14|0B|0000 to 0255|[MIC GAIN] setting (0=mini. to 255=max.)
14|0C|0000 to 0255|[KEY SPEED] setting (0=slow to 255=fast)
14|0D|0000 to 0255|[NOTCH] setting (0=low freq. to 255=high freq.)
14|0E|0000 to 0255|[COMP] setting (0=mini. to 255=max.)
14|0F|0000 to 0255|[BK-IN DELAY] setting (0=short delay to 255=long delay)
14|10|0000 to 0255|[BAL] level setting (0=max. CCW, 128=center, 255=max. CW)
14|12|0000 to 0255|[NB] level setting (0=mini. to 255=max.)
14|15|0000 to 0255|Monitor gain setting (0=0% to 255=100%)
14|16|0000 to 0255|VOX gain setting (0=0% to 255=100%)
14|17|0000 to 0255|Anti-VOX gain setting (0=0% to 255=100%)
14|18|0000 to 0255|LCD contrast setting (0=0% to 255=100%)
14|19|0000 to 0255|LCD bright setting (0=0% to 255=100%)
15|01|1 byte 00/01|Read squelch condition
15|02|BCD 2 bytes 0000~0255|Read S-meter level
15|11|BCD 2 bytes 0000~0255|Read Po meter level
15|12|BCD 2 bytes 0000~0255|Read SWR meter level
15|13|BCD 2 bytes 0000~0255|Read ALC meter level
15|14|BCD 2 bytes 0000~0255|Read COMP meter level
16|02|00 to 02|Preamp (0=OFF; 1=preamp 1; 2=preamp 2)
16|12|01 to 03|AGC selection (1=Fast; 2=Mid; 3=Slow)
16|22|00/01|Noise blanker (0=OFF; 1=ON)
16|40|00/01|Noise reduction (0=OFF; 1=ON)
16|41|00/01|Auto notch (0=OFF; 1=ON)
16|42|00/01|Repeater tone (0=OFF; 1=ON)
16|43|00/01|Tone squelch (0=OFF; 1=ON)
16|44|00/01|Speech compressor (0=OFF; 1=ON)
16|45|00/01|Monitor (0=OFF; 1=ON)
16|46|00/01|VOX function (0=OFF; 1=ON)
16|47|00 to 02|Break-in (0=OFF; 1=semi break- in; 2=full break-in)
16|48|00/01|Manual notch (0=OFF; 1=ON)
16|49|00/01|RTTY ﬁlter (0=OFF; 1=ON)
16|4F|00/01|Twin peak ﬁlter (0=OFF; 1=ON)
16|50|00/01|Dial lock (0=OFF; 1=ON)
19|00|none|Read the transceiver ID
1A|00||Send/read memory contents (see p. 112 for details)
1A|01||Send/read band stacking register contents (see p. 112 for details)
1A|02||Send/read memory keyer con- tents (see p. 112 for details)
1A|03|00 to 31|Send/read the selected ﬁlter width (0=50 Hz to 40/31=3600/2700 Hz)
1A|04|00 to 13|Send/read the selected AGC time constant (0=OFF, 1=0.1/0.3 sec. to 13=6.0/8.0 sec.)
1A|05 01|00 to 10|Send/read SSB TX Tone (Bass) level (0 =min. to 10=max.)
1A|05 02|00 to 10|Send/read SSB TX Tone (Treble) level (0=min. to 10=max.)
1A|05 03|0000 to 0255|Send/read MONITOR gain (0=min. to 255=max.)
1A|05 04|0000 to 0255|Send/read CW side tone gain (0=min. to 255=max.)
1A|05 05|00/01|Send/read CW side tone gain limit (0=OFF, 1=ON)
1A|05 06|0000 to 0255|Send/read beep gain (0=min. to 255=max.)
1A|05 07|00/01|Send/read beep gain limit (0=OFF, 1=ON)
1A|05 08|0000 to 0255|Send/read LCD contrast (0=0% to 255=100%)
1A|05 09|0000 to 0255|Send/read LCD backlight (0=0% to 255=100%)
1A|05 10|00 to 07|Send/read LCD horizontal position (0=1 to 7=8)
1A|05 11|00 to 07|Send/read switch backlight (0=1 to 7=8)
1A|05 12|00 to 07|Send/read display type (0=A, 1=B, 2=C, 3=D, 4=E, 5=F, 6=G, 7=H)
1A|05 13|00 to 06|Send/read display font (0=Basic1, 1=Basic2, 2=Pop, 3=7seg, 4=Italic1, 5=italic2, 6=Classic)
1A|05 14|00/01|Send/read memory name (0=OFF, 1=ON)
1A|05 15||Send/read my call setting (10-char- acter: see p. 112)
1A|05 16||Send/read current time (0000 to 2359)
1A|05 17||Send/read power-ON timer set (0000 to 2359)
1A|05 18|0000 to 0120|Send/read power-OFF period (5=5 min. to 120=120 min. in 5 min. step)
1A|05 19|00/01|Send/read calibration marker (0=OFF, 1=ON)
1A|05 20|00/01|Send/read conﬁrmation beep (0=OFF, 1=ON)
1A|05 21|00/01|Send/read band edge beep (0=OFF, 1=ON)
1A|05 22|00 to 02|Send/read RF/SQL control set (0=Auto, 1=SQL, 2=RF+SQL)
1A|05 23|00/01|Send/read quick dualwatch set (0=OFF, 1=ON)
1A|05 24|00/01|Send/read quick split set (0=OFF, 1=ON)
1A|05 25||Send/read FM split offset (HF) –4.000 to +4.000 MHz (see p. 112 for details)
1A|05 26||Send/read FM split offset (50 MHz) –4.000 to +4.000 MHz (see p. 112 for details)
1A|05 27|00/01|Send/read split lock set (0=OFF, 1=ON)
1A|05 28|00/01|Send/read tuner auto start set (0=OFF, 1=ON)
1A|05 29|00/01|Send/read PTT tune set (0=OFF, 1=ON)
1A|05 30|00 to 02|Send/read antenna selection (0=OFF, 1=Manual, 2=Auto)
1A|05 31|00 to 02|Send/read RTTY mark frequency (0=1275 Hz, 1=1615 Hz, 2=2125 Hz)
1A|05 32|00 to 02|Send/read RTTY shift width (0=170 Hz, 1=200 Hz, 2=425 Hz)
1A|05 33|00/01|Send/read RTTY keying polarity (0=Normal, 1=Reverse)
1A|05 34|00/01|Send/read RTTY decode USOS (0=OFF, 1=ON)
1A|05 35|00/01|Send/read RTTY decode new line code (0=CR,LF,CR+LF, 1=CR+LF)
1A|05 36|00/01|Send/read speech language (0=English, 1=Japanese)
1A|05 37|00/01|Send/read speech speed (0=slow, 1=fast)
1A|05 38|00/01|Send/read S-level speech (0=OFF, 1=ON)
1A|05 39|00/01|Send/read memo pad numbers (0=5 ch, 1=10 ch)
1A|05 40|00 to 02|Send/read main dial auto TS (0=OFF, 1=Low, 2=High)
1A|05 41|00/01|Send/read mic. up/down speed (0=Low, 1=High)
1A|05 42|00/01|Send/read CI-V transceive set (0=OFF, 1=ON)
1A|05 43|00/01|Send/read CI-V 731 mode set (0=OFF, 1=ON)
1A|05 44|00/01|Send/read TX spectrum scope set (0=OFF, 1=ON)
1A|05 45|00/01|Send/read spectrum scope max. hold set (0=OFF, 1=ON)
1A|05 46|00/01|Send/read voice auto monitor set (0=OFF, 1=ON)
1A|05 47|00 to 04|Send/read cut number style (0=Normal, 1=190→ANO, 2=190→ANT, 3=90→NO, 4=90→NT)
1A|05 48|01 to 04|Send/read count up trigger chan- nel (1=M1, 2=M2, 3=M3, 4=M4)
1A|05 49||Send/read present number (1–9999)
1A|05 50|01 to 60|Send/read CW keyer repeat time (1=1 sec. to 60=60 sec.)
1A|05 51|28 to 45|Send/read CW keyer dot/dash ratio (28=1:1:2.8 to 45=1:1:4.5)
1A|05 52|00 to 03|Send/read rise time (0=2 msec., 1=4 msec., 2=6 msec., 3=8 msec.)
1A|05 53|00/01|Send/read paddle polarity (0=Normal, 1=Reverse)
1A|05 54|00 to 02|Send/read keyer type (0=Straight, 1=Bug-key, 2=ELEC-Key)
1A|05 55|00/01|Send/read mic. up/down keyer set (0=OFF, 1=ON)
1A|05 56|00/01|Send/read scan speed (0=low, 1=high)
1A|05 57|00/01|Send/read scan resume (0=OFF, 1=ON)
1A|05 58|0000 to 0255|Send/read VOX gain (0=0% to 255=100%)
1A|05 59|0000 to 0255|Send/read anti VOX gain (0=0% to 255=100%)
1A|05 60|00 to 20|Send/read VOX delay (0=0.0 sec. to 20=2.0 sec.)
1A|05 61|00 to 04|Send/read RTTY ﬁlter bandwidth (0=250 Hz, 1=300 Hz, 2=350 Hz, 3=500 Hz, 4=1 kHz)
1A|05 62|00/01|Send/read twin peak ﬁlter (0=OFF, 1=ON)
1A|05 63|00/01|Send/read timer functions (0=OFF, 1=ON)
1A|05 64|00 to 03|Send/read DSP ﬁlter type (0=SSB: sharp; CW: sharp, 1=SSB: sharp; CW: soft, 2=SSB: soft CW: sharp, 3=SSB: soft CW: soft)
1A|05 65|00/01|Send/read quick RIT/∂TX clear function (0=OFF, 1=ON)
1A|05 66|00/01|Send/read SSB/CW synchronous tuning function (0=OFF, 1=ON)
1A|05 67|00/01|Send/read CW normal side set (0=LSB, 1=USB)
1A|05 68|00 to 03|Send/read external keypad type (0=OFF, 1=Keyer send, 2=Voice play (Tx), 3=Auto)
1A|05 69|0000 to 0255|Send/read NB level (0=0% to 255=100%)
1A|05 70||Send/read SSB transmit band- width-WIDE (Low: 100 Hz, High: 2900 Hz)
1A|05 71||Send/read SSB transmit band- width-MID (Low: 300 Hz, High: 2700 Hz)
1A|05 72||Send/read SSB transmit band- width-NAR (Low: 500 Hz, High: 2500 Hz)
1A|05 73|00/01|Send/read clock2 function (0=OFF, 1=ON)
1A|05 74||Send/read offset time for clock2 (240001=–24:00, 240000=+24:00)
1A|05 75|00 to 03|Send/read screen saver setting (0=OFF, 1=15 min, 2=30 min, 3=60 min)
1A|05 76|00/01|Send/read RTTY TX USOS (0=OFF, 1=ON)
1A|06|00/01|Send/read DATA mode (0=OFF, 1=ON)
1A|07|00 to 02|Send/read SSB transmit band- width (0=Wide, 1=Middle, 2=Nar- row)
1B|00|BCD 3 bytes|Set repeater tone frequency
1B|01|BCD 3 bytes|Set tone squelch tone frequency
1C|00|00/01|Set the transceiver to receive or transmit condition (0=Rx; 1=Tx)
1C|01|00 to 02|Send/read tuner function (00=OFF, 01=ON, 02=manual tune)
";
        const string T_ic718 = @"
00||See p. 5-5|Send frequency data (transceive)
01||See p. 5-5|Send mode data (transceive)
02||See p. 5-5|Read the band edge frequencies
03||See p. 5-5|Read the operating frequency
04||See p. 5-5|Read the operating mode
05||See p. 5-5|Set the operating frequency
06||See p. 5-5|Set the operating mode
07||none|Select the VFO mode
07|00|none|Select VFO A
07|01|none|Select VFO B
07|A0|none|Equalize VFO A and B LValid only in the VFO mode.
07|B0|none|Exchange VFO A and B LValid only in the VFO mode.
08||00 to 99|(00 01 ~ 00 99=Set Memory CH (00 01=M-CH01, 00 99=M-CH99), 01 00=Select program scan edge channel P1, 01 01=Select program scan edge channel P2)
09||none|Memory write
0A||none|Memory copy to VFO
0B||none|Memory clear
0E|00|none|Cancel the Scan
0E|01|none|Start a Program/Memory scan
0E|D0|none|Set Scan Resume function OFF
0E|D3|none|Set Scan Resume function ON
0F|00|none|Set Split function OFF
0F|01|none|Set Split function ON
10||00 ~ 06|Send/read the tuning step (00=OFF (10Hz or 1Hz), 01=100Hz, 02=1kHz, 03=5kHz, 04=9kHz, 05=10kHz, 06=100kHz)
11|00|00/01|Send/read attenuator OFF setting (00=OFF (0dB), 01=20dB)
14|01|00 00 ~ 02 55|Send/read the AF gain (00 00=Minimum ~ 02 55=Maximum)
14|02|00 00 ~ 02 55|Send/read the RF gain (00 00=Minimum ~ 02 55=Maximum)
14|03|00 00 ~ 02 55|Send/read the squelch level (00 00=Minimum ~ 02 55=Maximum)
14|06|00 00 ~ 02 55|Send/read the NR level (00 00=Minimum ~ 02 55=Maximum)
14|09|00 00 ~|Send/read CW pitch 00 (00=300Hz ~ 01 28=600Hz ~ 02 55=900Hz (in 10Hz steps))
14|0A|00 00 ~ 02 55|Send/read the selected band’s RF Power (00 00=Minimum ~ 02 55=Maximum)
14|0B|00 00 ~ 02 55|Send/read the MIC gain (00 00=Minimum ~ 02 55=Maximum)
14|0C|00 00 ~ 02 55|Send/Read the KEY speed (00 00=6 wpm ~ 02 55=60 wpm)
14|0F|00 00 ~ 02 55|Send/Read the BK-IN Delay (00 00=Minimum ~ 02 55=Maximum) 5-
15|01|00/01|Read SQL Open/Close (00=Close, 01=Open)
15|02|00 00 ~|Read S-meter level 00 (00=less than S0, 02 55=S9+60 or over)
15|11|00 00 ~|Read Po meter level 00 (00=no transmission, 02 31=100 W (approximate))
15|12|00 00 ~ 02 55|Read SWR meter level (00 00=SWR1, 02 55=antenna open)
15|13|00 00 ~|Read ALC meter level 00 (00=minimum, 01 20=S9 (approximate))
16|02|00/01|Read/send Preamplifier (00=OFF, 01=ON)
16|22|00/01|Read/send Noise blanker (00=OFF, 01=ON)
16|40|00/01|Read/send Noise reduction (00=OFF, 01=ON)
16|41|00/01|Read/send the Auto Notch function (00=OFF, 01=ON)
16|44|00/01|Read/send the Compressor function (00=OFF, 01=ON)
16|46|00/01|Read/send the VOX function (00=OFF, 01=ON)
16|47|00|(00/01/=Read/send the Break-In function, 02=(00=OFF, 01=SEMI, 02=FULL))
19|00|none|Read the transceiver ID
1A|01 01|00 00 ~ 02 55|Read/send VOX gain (00 00=1 ~ 02 51=99, 02 55=H)
1A|01 02|00 00 ~ 00 20|Read/send VOX delay (00 00=0, 00 20=20 second)
1A|01 03|00 00 ~ 02 55|Read/send Anti VOX level (00 00=1 ~ 02 51=99, 02 55=H)
1A|01 04|00 28 ~ 00 45|Read/send Key ratio (00 28=2.8 ~ 00 45=4.5)
1A|01 05|00 ~ 02|Read/send RTTY mark tone (00=1275, 01=1615, 02=2125)
1A|01 06|00 ~ 03|Read/send RTTY shift (00=170, 01=200, 02=425, 03:850)
1A|01 07|00 ~ 02|Read/send Dimmer (00=OFF, 01=Lo, 02=Hi)
1A|01 08|00 00 ~ 02 55|Read/send Noise blanker level (00 00=1 ~ 02 51=99, 02 55=H)
1A|01 09|00 ~ 02|Read/send Meter function (00=Po, 01=ALC, 02=SWR)
1A|01 10|See|Read/send Mode select 00=OFF, 01=RX, 02=RX&TX
1A|01 11|00 00 ~ 02 55|Read/send RF/SQL VR (00=SQL, 01=AUTO, 02=RF&SQL)
1A|01 12|00/01|Read/send Beep setting (00=OFF, 01=ON)
1A|01 13|00 00 ~ 02 55|Read/send Beep level (00 00=1 ~ 02 55=99)
1A|01 14|00/01|Read/send Band Edge Beep setting (00=OFF, 01=ON)
1A|01 15|00 00 ~ 02 55|Read/send Side Tone level (00 00=1 ~ 02 55=99)
1A|01 16|00/01|Read/send Meter peak hold setting (00=OFF, 01=ON)
1A|01 17|00/01|Read/send Scan speed (00=Lo, 01=Hi)
1A|01 18|00/01|Read/send AM Noise Blanker setting (00=OFF, 01=ON)
1A|01 19|00/01|Read/send Auto TS setting (00=OFF, 01=ON)
1A|01 20|00 ~ 03|Read/send KeyType (00=n, 01=r, 02=oF, 03=ud)
1A|01 21|00/01|Read/send Auto tune setting (00=OFF, 01=ON)
1A|01 22|00/01|Read/send PTT Tune setting (00=OFF, 01=ON)
1A|01 23|00/01|Read/send Speech Language (00=En (English), 01=JP (Japanese))
1A|01 24|00/01|Read/send Speech Speed (00=Lo (slow), 01=HI (Fast))
1A|01 25|00/01|Read/send Speech S-meter level setting (00=OFF, 01=ON)
1A|01 26|00/01|Read/send CI-V Transceive setting (00=OFF, 01=ON)
1A|01 27|00/01|Read/send CI-V 731 mode (00=OFF, 01=ON)
1A|01 28|00 ~ 05|Read/send Optional Filter selection (00=no, 01=52A, 02=53A, 03=96, 04=222, 05=257)
1A|01 29|00/01|Read/send Filter Expansion (00=OFF, 01= ON)
1A|01 30|00 ~ 07|Read/send Expanded filter selection (Wide) (00=no, 01=52A, 02=53A, 03=96, 04=222, 05=257, 06=NoR, 07=THU)
1A|01 31|00 ~ 07|Read/send Expanded filter selection (Narrow) (00=no, 01=52A, 02=53A, 03=96, 04=222, 05=257, 06=NoR, 07=THU) 5-
1C|01|00/01|Send/read the transceiver’s status (00=RX, 01=TX)
";
        const string T_ic746 = @"
00||BCD 5 bytes frequency|Send frequency data (transceive)
01||mode byte|Send mode data (transceive)
02||none|Read band edge frequencies
03||none|Read display frequency
04||none|Read display mode
05||BCD 5 bytes frequency|Set frequency data
06|00|none|Sets LSB mode
06|01|none|Sets USB mode
06|02|none|Sets AM mode
06|03|none|Sets CW mode
06|04|none|Sets RTTY mode
06|05|none|Sets FM mode
06|07|none|Sets CW-R mode
06|08|none|Sets RTTY-R mode
07||none|Selects VFO operation
07|00|none|Sets VFO A
07|01|none|Sets VFO B
07|A0|none|Sets VFO A=B
07|B0|none|Exchanges VFO A and B
08||none|Select memory operation
08||BCD 2 bytes (P1=0100, P2=0101, C=0102)|Sets a M-CH
09||none|Writes to memory
0A||none|Transfers contents from memory to VFO
0B||none|Clears the memory channel
0C||BCD 3 bytes|Reads the duplex offset frequency
0D||BCD 3 bytes|Sets the duplex offset frequency
0E|00|none|Stops scan
0E|01|none|Starts program/memory scan
0E|02|none|Starts program scan
0E|03|none|Starts delta-F scan
0E|12|none|Starts fine program scan
0E|13|none|Starts fine delta-F scan
0E|22|none|Starts memory scan
0E|23|none|Starts select memory scan
0E|A1|none|Sets the range for delta-F scan (A1 to A7: +-5 kHz, +-10 kHz, +-20 kHz, +-50 kHz, +-100 kHz, +-500 kHz, +-1 MHz)
0E|B0|none|Turns a select setting OFF
0E|B1|none|Turns a select setting ON
0E|D0|none|Turns scan resume OFF
0E|D3|none|Turns scan resume ON
0F|00|none|Turns split operation OFF
0F|01|none|Turns split operation ON
0F|10|none|Selects simplex operation
0F|11|none|Selects -duplex operation
0F|12|none|Selects +duplex operation
10|00|none|Sets 10 Hz tuning step (1 Hz when fine tuning is set)
10|01|none|Sets 100 Hz tuning step
10|02|none|Sets 1 kHz tuning step
10|03|none|Sets 5 kHz tuning step
10|04|none|Sets 9 kHz tuning step
10|05|none|Sets 10 kHz tuning step
10|06|none|Sets 12.5 kHz tuning step
10|07|none|Sets 20 kHz tuning step
10|08|none|Sets 25 kHz tuning step
11||00/20|Toggles [ATT] ON/OFF (0=OFF, 20=ON)
12|01|none|Selects [ANT1] connector
12|02|none|Selects [ANT2] connector
13|00|none|Sets UT-102 for S-level + freq. + mode
13|01|none|Sets UT-102 for S-level + freq.
13|02|none|Sets UT-102 for mode
14|01|0000 to 0255|Sets AF level (0 to 255)
14|02|0000 to 0255|Sets RF gain (0=max. CCW, 255=11 o'clock)
14|03|0000 to 0255|Sets squelch (0=11 o'clock CCW, 255=max. CW)
14|05|0000 to 0255|Sets APF level (0 to 255)
14|06|0000 to 0255|Sets NR level (0 to 255)
14|07|0000 to 0255|Sets [TWIN PBT] (inside) (0=narrows upper side, 128=center, 255=narrows lower side)
14|08|0000 to 0255|Sets [TWIN PBT] (outside) (0=narrows upper side, 128=center, 255=narrows lower side)
14|09|0000 to 0255|Sets the CW PITCH level (0 to 255)
14|0A|0000 to 0255|Sets RF PWR (0 to 255)
14|0B|0000 to 0255|Sets the MIC GAIN level (0 to 255)
14|0C|0000 to 0255|Sets the KEY SPEED level (0 to 255)
15|01|00/01|Reads the squelch condition (open/closed)
15|02|BCD 2 bytes 0000 to 0255|Reads the S-meter squelch level
16|02|00 to 02|Sets the pre-amp (0=OFF, 1=P.AMP1, 2=P.AMP2)
16|12|00 to 02|Sets the AGC (0=OFF, 1=AGC-F, 2=AGC-S)
16|22|00/01|Sets the NB (0=OFF, 1=ON)
16|32|00/01|Sets the APF (0=OFF, 1=ON)
16|40|00/01|Sets the NR (0=OFF, 1=ON)
16|41|00/01|Sets the ANF (0=OFF, 1=ON)
16|42|00/01|Sets the TONE (0=OFF, 1=ON)
16|43|00/01|Sets the TSQL (0=OFF, 1=ON)
16|44|00/01|Sets the COMP (0=OFF, 1=ON)
16|45|00/01|Sets the MONITOR (0=OFF, 1=ON)
16|46|00/01|Sets the VOX (0=OFF, 1=ON)
16|47|00 to 02|Sets the BK-IN (0=OFF, 1=semi BK-IN, 2=full BK-IN)
19|00|none|Reads the transceiver's ID code
1A|00|BCD 2 bytes + data|Sets memory channel contents
1A|01|band code + data|Sets bandstacking register contents
1A|02|channel + data|Sets memory keyer contents
1A|03|none|Reads the IF filter setting
1B|00|BCD 3 bytes|Sets the tone frequency for repeater use
1B|01|BCD 3 bytes|Sets the tone frequency for tone squelch
1C|00|00/01|Exchanges transmit and receive (0=Rx, 1=Tx)
";
        const string T_ic756 = @"
00||BCD 5 bytes frequency|Send frequency data (transceive)
01||mode byte|Send mode data (transceive)
02||none|Read band edge frequencies
03||none|Read display frequency
04||none|Read display mode
05||BCD 5 bytes frequency|Set frequency data
06|00|none|LSB
06|01|none|USB
06|02|none|AM
06|03|none|CW
06|04|none|RTTY
06|05|none|FM
07||none|VFO mode selection
07|B0|none|MAIN <-> SUB
07|B1|none|MAIN = SUB
07|C0|none|Dualwatch OFF
07|C1|none|Dualwatch ON
07|D0|none|Main readout selection
07|D1|none|Sub readout selection
08||none|Memory mode selection
08||BCD 2 bytes memory channel (P1=0100, P2=0101)|Memory channel selection
09||none|Memory write
0A||none|Memory transfer to VFO
0B||none|Memory clear
0E|00|none|Scan stop
0E|01|none|Start programmed/memory scan
0E|02|none|Start programmed scan
0E|03|none|Start delta-F scan
0E|12|none|Start fine programmed scan
0E|13|none|Start fine delta-F scan
0E|22|none|Start memory scan
0E|23|none|Start select memory scan
0F|00|none|Split OFF
0F|01|none|Split ON
10|00|none|TS OFF (10 or 1 Hz step)
10|01|none|TS ON (1 kHz step)
10|02|none|TS ON (5 kHz step)
10|03|none|TS ON (9 kHz step)
10|04|none|TS ON (10 kHz step)
12||00/01/0000/0001/0100/0101|Select antenna (00 or 0000=ANT1, 01 or 0100=ANT2, 0001=ANT1/RX, 0101=ANT2/RX)
";
        const string T_ic706 = @"
00||BCD 5 bytes frequency|Send frequency data (transceive)
01||mode byte|Send mode data (transceive)
02||none|Read band edge frequencies
03||none|Read display frequency
04||none|Read display mode
05||BCD 5 bytes frequency|Set frequency data
06|00|none|Set LSB (add 00 wide / 01 normal filter byte where available)
06|01|none|Set USB
06|02|none|Set AM
06|03|none|Set CW
06|04|none|Set RTTY
06|05|none|Set FM
06|06|none|Set WFM
07||none|Set to VFO
07|00|none|Set to VFO A
07|01|none|Set to VFO B
07|A0|none|VFO A=B
07|B0|none|Switch VFO A and B
08||none|Set to memory mode
08||BCD 2 bytes memory channel (1A=0100, 1b=0101, 2A=0102, 2b=0103, 3A=0104, 3b=0105, C1=0106, C2=0107)|Select memory channel
09||none|Memory write
0A||none|Memory to VFO
0B||none|Memory clear
0C||BCD 3 bytes|Read duplex offset frequency
0D||BCD 3 bytes|Set duplex offset frequency
0E|00|none|Scan stop
0E|01|none|Scan start
0F|00|none|Split OFF
0F|01|none|Split ON
0F|10|none|Simplex mode
0F|11|none|Duplex - mode
0F|12|none|Duplex + mode
10|00|none|10 Hz tuning step
10|01|none|100 Hz tuning step
10|02|none|1 kHz tuning step
10|03|none|5 kHz tuning step
10|04|none|9 kHz tuning step
10|05|none|10 kHz tuning step
10|06|none|12.5 kHz tuning step
10|07|none|20 kHz tuning step
10|08|none|25 kHz tuning step
10|09|none|100 kHz tuning step
11||00/20|ATT ON/OFF (00=OFF, 20=ON)
15|01|00/01|Read squelch condition
15|02|BCD 2 bytes|Read S-meter level
16|02|00/01|Preamp setting
16|12|00/01|AGC setting
16|22|00/01|NB setting
16|42|00/01|TONE setting
16|43|00/01|TSQL setting
16|44|00/01|COMP setting
16|46|00/01|VOX setting
16|47|00/01|BK-IN setting
19|00|none|Read transceiver ID code
";
        const string T_ic706mkii = @"
00||BCD 5 bytes frequency|Send frequency data (transceive)
01||mode byte|Send mode data (transceive)
02||none|Read band edge frequencies
03||none|Read display frequency
04||none|Read display mode
05||BCD 5 bytes frequency|Set frequency data
06|00|none|Set LSB (add 00 wide / 01 normal filter byte where available)
06|01|none|Set USB
06|02|none|Set AM
06|03|none|Set CW
06|04|none|Set RTTY
06|05|none|Set FM
06|06|none|Set WFM
07||none|Set to VFO
07|00|none|Set to VFO A
07|01|none|Set to VFO B
07|A0|none|VFO A=B
07|B0|none|Switch VFO A and B
08||none|Set to memory mode
08||BCD 2 bytes memory channel (1A=0100, 1b=0101, 2A=0102, 2b=0103, 3A=0104, 3b=0105, C1=0106, C2=0107)|Select memory channel
09||none|Memory write
0A||none|Memory to VFO
0B||none|Memory clear
0C||BCD 3 bytes|Read duplex offset frequency
0D||BCD 3 bytes|Set duplex offset frequency
0E|00|none|Scan stop
0E|01|none|Scan start
0F|00|none|Split OFF
0F|01|none|Split ON
0F|10|none|Simplex mode
0F|11|none|Duplex - mode
0F|12|none|Duplex + mode
10|00|none|10 Hz tuning step
10|01|none|100 Hz tuning step
10|02|none|1 kHz tuning step
10|03|none|5 kHz tuning step
10|04|none|9 kHz tuning step
10|05|none|10 kHz tuning step
10|06|none|12.5 kHz tuning step
10|07|none|20 kHz tuning step
10|08|none|25 kHz tuning step
10|09|none|100 kHz tuning step
11||00/20|ATT ON/OFF (00=OFF, 20=ON)
15|01|00/01|Read squelch condition
15|02|BCD 2 bytes|Read S-meter level
16|02|00/01|Preamp setting
16|12|00/01|AGC setting
16|22|00/01|NB setting
16|42|00/01|TONE setting
16|43|00/01|TSQL setting
16|44|00/01|COMP setting
16|46|00/01|VOX setting
16|47|00/01|BK-IN setting
19|00|none|Read transceiver ID code
";
        const string T_ic706mkiig = @"
00||BCD 5 bytes frequency|Send frequency data (transceive)
01||mode byte|Send mode data (transceive)
02||none|Read band edge frequencies
03||none|Read display frequency
04||none|Read display mode
05||BCD 5 bytes frequency|Set frequency data
06|00|none|Set LSB (add 00 wide / 01 normal filter byte where available)
06|01|none|Set USB
06|02|none|Set AM
06|03|none|Set CW
06|04|none|Set RTTY
06|05|none|Set FM
06|06|none|Set WFM
07||none|Set to VFO
07|00|none|Set to VFO A
07|01|none|Set to VFO B
07|A0|none|VFO A=B
07|B0|none|Switch VFO A and B
08||none|Set to memory mode
08||BCD 2 bytes memory channel (1A=0100, 1b=0101, 2A=0102, 2b=0103, 3A=0104, 3b=0105, C1=0106, C2=0107)|Select memory channel
09||none|Memory write
0A||none|Memory to VFO
0B||none|Memory clear
0C||BCD 3 bytes|Read duplex offset frequency
0D||BCD 3 bytes|Set duplex offset frequency
0E|00|none|Scan stop
0E|01|none|Scan start
0F|00|none|Split OFF
0F|01|none|Split ON
0F|10|none|Simplex mode
0F|11|none|Duplex - mode
0F|12|none|Duplex + mode
10|00|none|10 Hz tuning step
10|01|none|100 Hz tuning step
10|02|none|1 kHz tuning step
10|03|none|5 kHz tuning step
10|04|none|9 kHz tuning step
10|05|none|10 kHz tuning step
10|06|none|12.5 kHz tuning step
10|07|none|20 kHz tuning step
10|08|none|25 kHz tuning step
10|09|none|100 kHz tuning step
11||00/20|ATT ON/OFF (00=OFF, 20=ON)
15|01|00/01|Read squelch condition
15|02|BCD 2 bytes|Read S-meter level
16|02|00/01|Preamp setting
16|12|00/01|AGC setting
16|22|00/01|NB setting
16|42|00/01|TONE setting
16|43|00/01|TSQL setting
16|44|00/01|COMP setting
16|46|00/01|VOX setting
16|47|00/01|BK-IN setting
19|00|none|Read transceiver ID code
";
        const string T_ic703 = @"
00||BCD 5 bytes frequency|Send frequency data (transceive)
01||mode byte|Send mode data (transceive)
02||none|Read band edge frequencies
03||none|Read operating frequency
04||none|Read operating mode
05||BCD 5 bytes frequency|Set operating frequency
06|00|none|Select LSB
06|01|none|Select USB
06|02|none|Select AM
06|03|none|Select CW
06|04|none|Select RTTY
06|05|none|Select FM
06|07|none|Select CW-R
06|08|none|Select RTTY-R
07||none|Select VFO mode
07|00|none|Select VFO A
07|01|none|Select VFO B
07|A0|none|Equalize VFO A and VFO B
07|B0|none|Exchange VFO A and VFO B
08||none|Select memory mode
08||BCD 2 bytes 0001-0105|Select memory channel (0001-0105: 1A=0100, 3b=0105)
09||none|Memory write
0A||none|Memory to VFO
0B||none|Memory clear
0E|00|none|Scan stop
0E|01|none|Programmed/memory scan start
0F|00|none|Turn the split function OFF
0F|01|none|Turn the split function ON
10|00|none|Select 10 Hz (1 Hz) tuning step
10|01|none|Select 100 Hz tuning step
10|02|none|Select 1 kHz tuning step
10|03|none|Select 5 kHz tuning step
10|04|none|Select 9 kHz tuning step
10|05|none|Select 10 kHz tuning step
10|06|none|Select 12.5 kHz tuning step
10|07|none|Select 20 kHz tuning step
10|08|none|Select 25 kHz tuning step
10|09|none|Select 100 kHz tuning step
11||00/20|Select/read attenuator (00=OFF, 20=ON (20 dB))
13|00|none|Announce with voice synthesizer (00=all data)
13|01|none|Announce with voice synthesizer (01=frequency and S-meter level)
13|02|none|Announce with voice synthesizer (02=operating mode)
14|01|0000 to 0255|[AF] level setting (0=max. CCW to 255=max. CW)
14|02|0000 to 0255|[RF] level setting (0=max. CCW to 255=11 o'clock)
14|03|0000 to 0255|[SQL] level setting (0=11 o'clock to 255=max. CW)
14|04|0000 to 0255|[IF SHIFT] position setting (0=max. CCW, 128=center, 255=max. CW)
14|06|0000 to 0255|Noise reduction level setting (0=min. to 255=max.)
14|07|0000 to 0255|Twin PBT (inside) setting (0=max. CCW, 128=center, 255=max. CW)
14|08|0000 to 0255|Twin PBT (outside) setting (0=max. CCW, 128=center, 255=max. CW)
14|09|0000 to 0255|CW pitch setting (0=300 Hz, 128=600 Hz, 255=900 Hz)
14|0A|0000 to 0255|RF power setting (0=mini. to 255=max.)
14|0B|0000 to 0255|Microphone gain setting (0=mini. to 255=max.)
14|0C|0000 to 0255|Key speed setting (0=slow to 255=fast)
14|0E|0000 to 0255|COMP level setting (0=0 to 10=10)
14|0F|0000 to 0255|Break-IN DELAY setting (20=2.0d to 130=13.0d)
15|01|00/01|Read squelch condition
15|02|0000 to 0255|Read S-meter level
15|11|0000 to 0255|Read RF power meter
15|12|0000 to 0255|Read SWR meter
15|13|0000 to 0255|Read ALC meter
16|02|00 to 02|Preamp (0=OFF; 1=preamp 1; 2=preamp 2)
16|12|00 to 02|AGC selection (1=Fast; 2=Slow)
16|22|00/01|Noise blanker (0=OFF; 1=ON)
16|40|00/01|Noise reduction (0=OFF; 1=ON)
16|41|00/01|Auto notch (0=OFF; 1=ON)
16|42|00/01|Subaudible tone (0=OFF; 1=ON)
16|43|00/01|Tone squelch (0=OFF; 1=ON)
16|44|00/01|Speech compressor (0=OFF; 1=ON)
16|45|00/01|Monitor (0=OFF; 1=ON)
16|46|00/01|VOX function (0=OFF; 1=ON)
16|47|00 to 02|Break-in (0=OFF; 1=semi break-in; 2=full break-in)
19|00|none|Read the transceiver ID
1A|00||Send/read memory contents
1A|01||Send/read band stacking register contents
1A|02||Send/read memory keyer contents
1A|0301|00/01|[Menu] Beep emission set (0=OFF, 1=ON)
1A|0302|00/01|[Menu] Band edge beep set (0=OFF, 1=ON)
1A|0303|0000 to 0255|[Menu] Beep output level set (0=min. to 255=max.)
1A|0304|00/01|[Menu] Beep limit set (0=OFF, 1=ON)
1A|0305|00/01|[Menu] CW carrier point set (0=LSB, 1=USB)
1A|0306|0000 to 0255|[Menu] CW side tone level set (0=min. to 255=max.)
1A|0307|00/01|[Menu] CW side tone limit set (0=OFF, 1=ON)
1A|0308|00/01|[Menu] 9600 bps mode set (0=OFF, 1=ON)
1A|0309|0000 to 0255|[Menu] VOX gain set (0=min. to 255=max.)
1A|0310|0000 to 0255|[Menu] Anti VOX gain set (0=min. to 255=max.)
1A|0311|00 to 20|[Menu] VOX delay time set (0=0 sec. to 20=2.0 sec.)
1A|0312|00 to 03|[Menu] Meter selection (0=Power, 1=SWR, 3=ALC)
1A|0313|00 to 40|[Menu] SSB carrier frequency (00=-200 Hz to 40=+200 Hz; 10 Hz steps)
1A|0314|00 to 02|[Menu] RTTY marker frequency (0=1275 Hz, 1=1615 Hz, 2=2125 Hz)
1A|0315|00 to 02|[Menu] RTTY shift width (0=170 Hz, 1=200 Hz, 2=425 Hz)
1A|0316|00/01|[Menu] RTTY keying polarity (0=Normal, 1=Reverse)
1A|0317|0000 to 0255|[Menu] Noise blanker level (0=min. to 255=max.)
1A|0318|00 to 04|[Menu] Key type (0=Normal, 1=Reverse, 2=Bug, 3=OFF, 4=Mic. [UP]/[DN])
1A|0319|28 to 45|[Menu] CW keyer dot/dash ratio (28=1:1:2.8 to 45=1:1:4.5)
1A|0320|01 to 60|[Menu] CW keyer repeat time (01=1 sec. to 60=60 sec.)
1A|0321|00 to 02|[Menu] CW keyer transmission indication (0=Normal, 1=First 3-character, 2=First 3-character+contact number)
1A|0322|00 to 04|[Menu] Contact number style (0=Normal, 1=190>ANO, 2=190>ANT, 3=90>NO, 4=90>NT)
1A|0323|01 to 03|[Menu] Count up trigger channel (1=MK1, 2=MK2, 3=MK3)
1A|0324|0001 to 0999|[Menu] Present number (1-999)
1A|04|00/01|Send/read DATA mode (0=OFF, 1=ON)
1B|00|BCD 3 bytes|Set/read repeater tone frequency
1B|01|BCD 3 bytes|Set/read TSQL tone frequency
1C|00|00/01|Set/read the transceiver's condition (0=Rx; 1=Tx)
1C|01|00 to 02|Set/read antenna tuner condition (0=OFF, 1=ON, 2=Start tuning or while tuning)
";
        const string T_ic7850 = @"
00||see p. 18-11|Send frequency data (transceive)
01||see p. 18-11|Send mode data (transceive)
02||see p. 18-13|Read band edge frequencies
03||see p. 18-11|Read operating frequency
04||see p. 18-11|Read operating mode
05||see p. 18-11|Set operating frequency
06||see p. 18-11|Operating mode selection for transceive
07||none|Select VFO mode
07|B0|none|Exchange the Main and Sub bands
07|C0|none|Turn the dualwatch OFF
07|C1|none|Turn the dualwatch ON
07|B1|none|Equalize the Main and Sub bands
07|C2|00/01|Send/read the dualwatch setting (00=OFF, 01=ON)
07|D2|00/01|Send/read is also usable for only setting. (00=Main band selection * Sub command, D0,, 01=Sub band selection * Sub command, D1,)
07|D0|none|Select main band
07|D1|none|Select sub band
08||0001 to 0099/0100/0101|Select (0001 to 0099=memory channel (0001=M-CH01, 0099=M-CH99), 0100=program scan edge channel P1, 0101=program scan edge channel P2)
09||none|Memory write
0A||none|Memory to VFO
0B||none|Memory clear
0E|00|none|Scan stop
0E|01|none|Programmed/memory scan start
0E|02|none|Programmed scan start
0E|03|none|∂F scan start
0E|12|none|Fine programmed scan start
0E|13|none|Fine ∂F scan start
0E|22|none|Memory scan start
0E|23|none|Select memory scan start
0E|A1|none|Select ∂F scan span ±5 kHz
0E|A2|none|Select ∂F scan span ±10 kHz
0E|A3|none|Select ∂F scan span ±20 kHz
0E|A4|none|Select ∂F scan span ±50 kHz
0E|A5|none|Select ∂F scan span ±100 kHz
0E|A6|none|Select ∂F scan span ±500 kHz
0E|A7|none|Select ∂F scan span ±1 MHz
0E|B0|none|Set as non-select channel
0E|B1|01 to 03|Set as select channel (01=“★1”, 02=“★2”, 03=“★3”)
0E|B2|00 to 03|Set for select memory scan (00=“ALL”, 01=“★1”, 02=“★2”, 03=“★3”)
0E|D0|none|Set scan resume OFF
0E|D3|none|Set scan resume ON
0F||00/01|Read split setting (00=OFF, 01=ON)
0F|00|none|Turn the split function OFF
0F|01|none|Turn the split function ON
10||00 to 08|Send/read (00=tuning step OFF, 01=100 Hz tuning step, 02=1 kHz tuning step, 03=5 kHz tuning step, 04=9 kHz tuning step, 05=10 kHz tuning step, 06=12.5 kHz tuning step, 07=20 kHz tuning step, 08=25 kHz tuning step)
11||00 to 21|Send/read (00=attenuator OFF, 03=3 dB attenuator, 06=6 dB attenuator, 09=9 dB attenuator, 12=12 dB attenuator, 15=15 dB attenuator, 18=18 dB attenuator, 21=21 dB attenuator)
12|00|00/01|Select/read ANT1 selection (00=RX ANT OFF; 01=RX ANT ON)
12|01|00/01|Select/read ANT2 selection (00=RX ANT OFF; 01=RX ANT ON)
12|02|00/01|Select/read ANT3 selection (00=RX ANT OFF; 01=RX ANT ON)
12|03|00|Select/read ANT4 selection (00=RX ANT OFF; fix)
13|00|none|Announce all data with voice synthesizer
13|01|none|Announce frequency and S-meter level with voice synthesizer
13|02|none|Announce receive mode with voice synthesizer
14|01|0000 to 0255|Send/read [AF] level (0000=max. CCW, 0255=max. CW)
14|02|0000 to 0255|Send/read [RF] level (0000=max. CCW, 0255=max. CW)
14|03|0000 to 0255|Send/read [SQL] level (0000=max. CCW, 0255=max. CW)
14|05|0000 to 0255|Send/read [APF] position (0000=Pitch–550 Hz, 0128=Pitch, 0255=Pitch+550 Hz; 10 Hz steps)
14|06|0000 to 0255|Send/read [NR] level (0000=0%, 0255=100%)
14|07|0000 to 0255|Send/read inner [TWIN PBT] position ( 0000=max. CCW, 0128=center, 0255=max. CW)
14|08|0000 to 0255|Send/read outer [TWIN PBT] position ( 0000=max. CCW, 0128=center, 0255=max. CW)
14|09|0000 to 0255|Send/read CW pitch ( 0000=300 Hz, 0128=600 Hz, 0255=900 Hz; 5 Hz steps)
14|0A|0000 to 0255|Send/read [RF PWR] position (0000=max. CCW, 0255=max. CW)
14|0B|0000 to 0255|Send/read [MIC] position (0000=max. CCW, 0255=max. CW)
14|0C|0000 to 0255|Send/read [KEY SPEED] level (0000=6 wpm, 0255=48 wpm)
14|0D|0000 to 0255|Send/read [NOTCH] position ( 0000=max. CCW, 0128=center, 0255=max. CW)
14|0E|0000 to 0255|Send/read COMP level (0000=0, 0255=10)
14|0F|0000 to 0255|Send/read [DELAY] position (0000=2.0d, 0255=13.0d)
14|11|0000 to 0255|Send/read [AGC] level (0000=max. CCW to 0255=max. CW)
14|12|0000 to 0255|Send/read NB level (0000=0%, 0255=100%)
14|13|0000 to 0255|Send/read [DIGI-SEL] position (0000=max. CCW to 0255=max. CW)
14|14|0000 to 0255|Send/read DRIVE gain (0000=0%, 0255=100%)
14|15|0000 to 0255|Send/read Monitor gain (0000=0%, 0255=100%)
14|16|0000 to 0255|Send/read VOX gain (0000=0%, 0255=100%)
14|17|0000 to 0255|Send/read Anti VOX gain (0000=0%, 0255=100%)
14|18|0000 to 0255|Send/read [CONTRAST] position (0000=max. CCW to 0255=max. CW)
14|19|0000 to 0255|Send/read BRIGHT level (0000=0%, 0255=100%)
15|01|00/01|Read noise or S-meter squelch status (00=1 (squelch close), 01=(squelch open))
15|02|0000 to 0255|Read S-meter level (0000=S0, 0120=S9, 0241=S9+60 dB)
15|05|00/01|Read various squelch (tone squelch, and so on) status (squelch (00=close), (01=open))
15|11|0000 to 0255|Read RF power meter (0000=0 W, 0143=100 W, 0213=200 W)
15|12|0000 to 0255|Read SWR meter ( 0000=SWR1.0, 0048=SWR1.5, 0080=SWR2.0, 0120=SWR3.0)
15|13|0000 to 0255|Read ALC meter (0000=0, 0120=Max.)
15|14|0000 to 0255|Read COMP meter (0000=0 dB, 0130=15 dB, 0241=30 dB)
15|15|0000 to 0255|Read VD meter 1 (0151=44 V, 0180=48 V, 0211=52 V)
15|16|0000 to 0255|Read ID meter 1 ( 0000=0 A, 0165=10 A, 0241=15 A)
16|02|00 to 02|Preamp (00=OFF, 01=1 ON, 02=2 ON)
16|12|00 to 03|AGC selection (00=OFF, 01=FAST, 02=MID, 03=SLOW)
16|22|00/01|Noise blanker (00=OFF, 01=ON)
16|32|00 to 03|Audio peak filter (00=OFF, 01=WIDE ON (320 Hz is selected when SHARP APF is set), 02=MID ON (160 Hz is selected when SHARP APF is set), 03=NAR ON (80 Hz is selected when SHARP APF is set))
16|40|00/01|Noise reduction (00=OFF, 01=ON)
16|41|00/01|Auto notch function (00=OFF, 01=ON)
16|42|00/01|Repeater tone (00=OFF, 01=ON)
16|43|00/01|Tone squelch (00=OFF, 01=ON)
16|44|00/01|Speech compressor (00=OFF, 01=ON)
16|45|00/01|Monitor function (00=OFF, 01=ON)
16|46|00/01|VOX function (00=OFF, 01=ON)
16|47|00 to 02|BK-IN function OFF, (01=Semi BK-IN function ON, 02=Full BK-IN function ON)
16|48|00/01|Manual notch function (00=OFF, 01=ON)
16|4C|00/01|VSC function (00=OFF, 01=ON)
16|4D|00/01|AGC VR function (00=OFF, 01=ON)
16|4E|00/01|DIGI-SEL function (00=OFF, 01=ON)
16|4F|00/01|Twin peak filter (00=OFF, 01=ON ( Can be turned ON only when Mark and Shift * are set to 2125 Hz and 170 Hz, respectively))
16|50|00/01|Dial lock function (00=OFF, 01=ON)
16|53|00 to 02|ANT-RX I/O setting (00=OFF, 01=“A”, 02=“B”)
16|55|00 to 03|kHz roofing filter selection (00=15, 01=6, 02=3, 03=1.2)
16|56|00/01|selection for DSP filter type (00=SHARP, 01=SOFT)
16|57|00 to 02|selection for manual notch width (00=WIDE, 01=MID, 02=NAR)
16|58|00 to 02|selection for SSB transmit bandwidth (00=WIDE, 01=MID, 02=NAR)
16|5E|00/01|Main/Sub band tracking function (00=OFF, 01=ON)
17||see p. 18-13|Send CW messages
18|00|none|Turn OFF the transceiver
18|01|none|Turn ON the transceiver
19|00|none|Read the transceiver ID
1A|00|see p. 18-12|Send/read memory contents
1A|01|see p. 18-11|Send/read band stacking register contents
1A|02|see p. 18-11|Send/read memory keyer contents
1A|03|00 to 49|Send/read the selected filter width ( AM: 00=200 Hz to 49=10 kHz; Other than AM: 00=50 Hz to 31=2700 Hz/40=3600 Hz)
1A|04|00 to 13|Send/read the selected AGC time constant ( 00=OFF, AM: 01=0.1 sec. to 13=6.0 sec., SSB, CW, RTTY, PSK: 01=0.3 sec. to 13=6.0/8.0 sec.)
1A|05 00 01|see p. 18-12|Send/read SSB RX HPF/LPF settings
1A|05 00 02|00 to 10|Send/read SSB RX Tone (Bass) level (00 =–5 to 10=+5)
1A|05 00 03|00 to 10|Send/read SSB RX Tone (Treble) level (00=–5 to 10=+5)
1A|05 00 04|see p. 18-12|Send/read AM RX HPF/LPF settings
1A|05 00 05|00 to 10|Send/read AM RX Tone (Bass) level (00 =–5 to 10=+5)
1A|05 00 06|00 to 10|Send/read AM RX Tone (Treble) level (00=–5 to 10=+5)
1A|05 00 07|see p. 18-12|Send/read FM RX HPF/LPF settings
1A|05 00 08|00 to 10|Send/read FM RX Tone (Bass) level (00 =–5 to 10=+5)
1A|05 00 09|00 to 10|Send/read FM RX Tone (Treble) level (00=–5 to 10=+5)
1A|05 00 10|see p. 18-12|Send/read CW RX HPF/LPF settings
1A|05 00 11|see p. 18-12|Send/read RTTY RX HPF/LPF settings
1A|05 00 12|see p. 18-12|Send/read PSK RX HPF/LPF settings
1A|05 00 13|00 to 10|Send/read SSB TX Tone (Bass) level (00 =–5 to 10=+5)
1A|05 00 14|00 to 10|Send/read SSB TX Tone (Treble) level (00=–5 to 10=+5)
1A|05 00 15|00 to 10|Send/read AM TX Tone (Bass) level (00 =–5 to 10=+5)
1A|05 00 16|00 to 10|Send/read AM TX Tone (Treble) level (00=–5 to 10=+5)
1A|05 00 17|00 to 10|Send/read FM TX Tone (Bass) level (00 =–5 to 10=+5)
1A|05 00 18|00 to 10|Send/read FM TX Tone (Treble) level (00=–5 to 10=+5)
1A|05 00 19|see p. 18-13|Send/read SSB TX bandwidth for wide
1A|05 00 20|see p. 18-13|Send/read SSB TX bandwidth for mid.
1A|05 00 21|see p. 18-13|Send/read SSB TX bandwidth for narrow
1A|05 00 22|0000 to 0255|Send/read speech level (0000=0%, 0255=100%)
1A|05 00 23|0000 to 0255|Send/read CW side tone gain (0000=0% to 0255=100%)
1A|05 00 24|00/01|Send/read CW side tone gain limit (00=OFF, 01=ON)
1A|05 00 25|00 to 06|Send/read audio output level at APF ON (00=0 dB, 06=+6 dB)
1A|05 00 26|0000 to 0255|Send/read beep gain (0000=min. to 0255=max.)
1A|05 00 27|00/01|Send/read beep gain limit (00=OFF, 01=ON)
1A|05 00 28|00 to 30|Send/read headphones output ratio for the volume level (00=–15 dB to 30=+15 dB)
1A|05 00 29|00/01|Send/read headphone output selection (00=separated, 01=mixed)
1A|05 00 30|00/01|Send/read AF/SQL signal output to ACC-A (00=MAIN; 01=SUB)
1A|05 00 31|00/01|Send/read AF/SQL signal output to ACC-B (00=MAIN; 01=SUB)
1A|05 00 32|00/01|Send/read AF/IF signal output to ACC-A (00=AF; 01=IF)
1A|05 00 33|00/01|Send/read the band selection for AF/IF signa output to ACC-A (While holding down [XFC] during split frequency operation) (00=Main band, 01=Sub band)
1A|05 00 34|0000 to 0255|Send/read AF output level to ACC-A (0000=0% to 0255=100%)
1A|05 00 35|00/01|Send/read squelch function for the AF signal output to ACC-A (00=OFF (Open), 01=ON)
1A|05 00 36|00/01|Send/read voice synthesizer and beep outpu setting to ACC-A (when audio output is set) (00=OFF, 01=ON)
1A|05 00 37|0000 to 0255|Send/read IF signal output level to ACC-A (0000=0%, 0255=100%)
1A|05 00 38|00/01|Send/read AF/IF signal output to ACC-B (00=AF; 01=IF)
1A|05 00 39|00/01|Send/read the band selection for AF/IF signa output to ACC-B (While holding down [XFC] during split frequency operation) (00=Main band, 01=Sub band)
1A|05 00 40|0000 to 0255|Send/read AF output level to ACC-B (0000=0% to 0255=100%)
1A|05 00 41|00/01|Send/read squelch function for the AF signal output to ACC-B (00=OFF (Open), 01=ON)
1A|05 00 42|00/01|Send/read voice synthesizer and beep outpu setting to ACC-B (when audio output is set) (00=OFF, 01=ON)
1A|05 00 43|0000 to 0255|Send/read IF signal output level to ACC-B (0000=0%, 0255=100%)
1A|05 00 44|00/01|Send/read AF/IF signal output to S/P DIF (00=AF, 01=IF)
1A|05 00 45|00/01|Send/read the band selection for AF/IF signa output to S/P DIF (While holding down [XFC] during split frequency operation) (00=Main band, 01=Sub band)
1A|05 00 46|0000 to 0255|Send/read AF output level to S/P DIF (0000=0% to 0255=100%)
1A|05 00 47|00/01|Send/read squelch function for the AF signal output to S/P DIF (00=OFF (Open), 01=ON)
1A|05 00 48|00/01|Send/read voice synthesizer and beep outpu setting to S/P DIF (when audio output is set) (00=OFF, 01=ON)
1A|05 00 49|0000 to 0255|Send/read IF signal output level to S/P DIF (0000=0%, 0255=100%)
1A|05 00 50|00/01|Send/read AF/IF signal output to USB B (00=AF, 01=IF)
1A|05 00 51|00/01|Send/read the band selection for AF/IF signa output to USB B (While holding down [XFC] during split frequency operation) (00=Main band, 01=Sub band)
1A|05 00 52|0000 to 0255|Send/read AF output level to USB B (0000=0% to 0255=100%)
1A|05 00 53|00/01|Send/read squelch function for the AF signal output to USB B (00=OFF (Open), 01=ON)
1A|05 00 54|00/01|Send/read voice synthesizer and beep output setting to USB B (when audio output is set) (00=OFF, 01=ON)
1A|05 00 55|0000 to 0255|Send/read IF signal output level to USB B (0000=0%, 0255=100%)
1A|05 00 56|00/01|Send/read AF/IF signal output to LAN (00=AF, 01=IF)
1A|05 00 57|00/01|Send/read the band selection for AF/IF signal output to LAN (While holding down [XFC] during split frequency operation) (00=Main band, 01=Sub band)
1A|05 00 58|0000 to 0255|Send/read MOD input level from ACC-A (0000=0% to 0255=100%)
1A|05 00 59|0000 to 0255|Send/read MOD input level from ACC-B (0000=0% to 0255=100%)
1A|05 00 60|0000 to 0255|Send/read MOD input level from S/P DIF (0000=0% to 0255=100%)
1A|05 00 61|0000 to 0255|Send/read MOD input level from USB B (0000=0% to 0255=100%)
1A|05 00 62|0000 to 0255|Send/read MOD input level from LAN (0000=0% to 0255=100%)
1A|05 00 63|00 to 10|Send/read MOD input connector during DATA OFF ( 00=MIC, 01=ACC-A, 02=ACC-B, 03=MIC/ ACC-A, 04=MIC/ACC-B, 05=ACC-A/ACC- B, 06=MIC/ACCA/ACC-B, 07=S/P DIF, 08=USB, 09=LAN, 10=MIC/USB)
1A|05 00 64|00 to 10|Send/read MOD input connector during DATA1 ( 00=MIC, 01=ACC-A, 02=ACC-B, 03=MIC/ ACC-A, 04=MIC/ACC-B, 05=ACC-A/ACC- B, 06=MIC/ACCA/ACC-B, 07=S/P DIF, 08=USB, 09=LAN, 10=MIC/USB)
1A|05 00 65|00 to 10|Send/read MOD input connector during DATA2 ( 00=MIC, 01=ACC-A, 02=ACC-B, 03=MIC/ ACC-A, 04=MIC/ACC-B, 05=ACC-A/ACC- B, 06=MIC/ACCA/ACC-B, 07=S/P DIF, 08=USB, 09=LAN, 10=MIC/USB)
1A|05 00 66|00 to 10|Send/read MOD input connector during DATA3 ( 00=MIC, 01=ACC-A, 02=ACC-B, 03=MIC/ ACC-A, 04=MIC/ACC-B, 05=ACC-A/ACC- B, 06=MIC/ACCA/ACC-B, 07=S/P DIF, 08=USB, 09=LAN, 10=MIC/USB)
1A|05 00 67|00 to 02|Send/read the band selection for operating frequency band signal output to ACC-A (00=MAIN, 01=SUB, 02=TX)
1A|05 00 68|00 to 02|Send/read the band selection for operating frequency band signal output to ACC-B (00=MAIN, 01=SUB, 02=TX)
1A|05 00 69|00/01|Send/read relay type selection (00=Reed, 01=MOS-FET)
1A|05 00 70|00 to 07|Send/read the Main band’s external meter output selection ( 00=Auto, 01=S (Main), 02=Po, 03=SWR, 04=ALC, 05=COMP, 06=VD, 07=ID)
1A|05 00 71|00 to 07|Send/read the Sub band’s external meter output selection ( 00=Auto, 01=S (Sub), 02=Po, 03=SWR, 04=ALC, 05=COMP, 06=VD, 07=ID)
1A|05 00 72|0000 to 0255|Send/read the Main band’s external meter output level (0000=0% to 0255=100%)
1A|05 00 73|0000 to 0255|Send/read the Sub band’s external meter output level (0000=0% to 0255=100%)
1A|05 00 74|00 to 02|Send/read reference signal in/out setting (00=IN, 01=OFF, 02=OUT)
1A|05 00 75|0000 to 0255|Send/read reference signal frequency setting (0000=0% to 0255=100%)
1A|05 00 76|0000 to 0255|Send/read LCD unit backlight brightness (0000=0% to 0255=100%)
1A|05 00 77|0000 to 0255|Send/read switch indicator brightness (0000=1 to 0255=100)
1A|05 00 78|00 to 02|Send/read screen image type 1 ( 00=A, 01=B, 02=50th Anniversary for only IC-7850)
1A|05 00 79|00 to 08|Send/read frequency readout font ( 00=Basic (1), 01=Basic (2), 02=Basic (3), 03=Italic (1), 04=Italic (2), 05=Italic (3), 06=Round (1), 07=Round (2), 08=Round (3))
1A|05 00 80|00 to 02|Send/Read response speed for Standard and Edgewise meter needle (00=Slow, 01=Mid, 02=Fast)
1A|05 00 81|00 to 02|Send/read meter type (00=Standard, 01=Edgewise, 02=Bar)
1A|05 00 82|00/01|Send/read meter type during expanded screen (00=Edgewise, 01=Bar)
1A|05 00 83|00/01|Send/read peak hold set for Bar meter (00=OFF, 01=ON)
1A|05 00 84|00/01|Send/read memory name indication setting (00=OFF, 01=ON)
1A|05 00 85|00/01|Send/read audio peak filter width popup indication setting (00=OFF, 01=ON)
1A|05 00 86|00/01|Send/read manual notch width pop-up indication setting (00=OFF, 01=ON)
1A|05 00 87|00 to 03|Send/read screen saver function ( 00=OFF, 01=15 minutes, 02=30 minutes, 03=60 minutes)
1A|05 00 88|00 to 03|Send/read screen saver type ( 00=Bounce, 01=Rotation, 02=Twist, 03=Sleep)
1A|05 00 89|00/01|Send/read output signal setting for external display (00=OFF, 01=ON)
1A|05 00 90|00/01|Send/read flame rate shift setting for external display (00=OFF, 01=ON)
1A|05 00 91|00/01|Send/read image resolution for external display (00=800x480, 01=800x600)
1A|05 00 92|00/01|Send/read synchronous pulse level setting (00=L, 01=H)
1A|05 00 93|00/01|Send/read opening message indication (00=OFF, 01=ON)
1A|05 00 94|see p. 18-12|Send/read opening message contents (up to 10-character)
1A|05 00 95|20000101/20991231|to Send/read date, (20991231=( 20000101=1st Jan. 2000 to 20991231=31st Dec. 2099))
1A|05 00 96|0000 to 2359|Send/read time (0000=00:00 to 2359=23:59)
1A|05 00 97|00/01|Send/read NTP (Network Time Protocol) function setting (00=OFF, 01=ON)
1A|05 00 98|see p. 18-12|Send/read NTP server address setting
1A|05 00 99|see p. 18-11|Send/read UTC offset time
1A|05 01 00|00/01|Send/read CLOCK2 function (00=OFF, 01=ON)
1A|05 01 01|see p. 18-11|Send/read UTC offset time for CLOCK2
1A|05 01 02|see p. 18-12|Send/read CLOCK2 name (up to 3-character)
1A|05 01 03|00/01|Send/read calibration marker (00=OFF, 01=ON)
1A|05 01 04|00/01|Send/read confirmation beep (00=OFF, 01=ON)
1A|05 01 05|00 to 03|Send/read the band edge beep (00=OFF, 01=ON (Beep sounds with a default amateur band), 02=with user setting ON, 03=with user setting/TX limit ON)
1A|05 01 06|0050 to 0200|Send/read the Main band’s beep audio frequency (0050=500 Hz to 0200=2000 Hz)
1A|05 01 07|0050 to 0200|Send/read the Sub band’s beep audio frequency (0050=500 Hz to 0200=2000 Hz)
1A|05 01 08|00/01|Send/read TX output power limit function (00=OFF, 01=ON) 18-6
1A|05 01 09|00 to 05|Send/read the TX Delay setting (HF) ( 00=OFF, 01=10 ms, 02=15 ms, 03=20 ms, 04=25 ms, 05=30 ms)
1A|05 01 10|00 to 05|Send/read the TX Delay setting (50 MHz) ( 00=OFF, 01=10 ms, 02=15 ms, 03=20 ms, 04=25 ms, 05=30 ms)
1A|05 01 11|00 to 05|Send/read TOT setting for remote or the [TRANSMIT] key operation ( 00=OFF, 01=3 minutes, 02=5 minutes, 03=10 minutes, 04=20 minutes, 05=30 minutes)
1A|05 01 12|00/01|Send/read quick dualwatch function (00=OFF, 01=ON)
1A|05 01 13|00/01|Send/read quick split set (00=OFF, 01=ON)
1A|05 01 14|see p. 18-12|Send/read FM split offset –9.999 to +9.999 MHz for HF
1A|05 01 15|see p. 18-12|Send/read FM split offset –9.999 to +9.999 MHz for 50 MHz
1A|05 01 16|00/01|Send/read split lock set (00=OFF, 01=ON)
1A|05 01 17|00/01|Send/read tuner auto start set (00=OFF, 01=ON)
1A|05 01 18|00/01|Send/read PTT tune set (00=OFF, 01=ON)
1A|05 01 19|00/01|Send/read transverter set (00=OFF, 01=ON)
1A|05 01 20|see p. 18-12|Send/read transverter offset
1A|05 01 21|00 to 02|Send/read RTTY mark frequency (00=1275 Hz, 01=1615 Hz, 02=2125 Hz)
1A|05 01 22|00 to 02|Send/read RTTY shift width (00=170 Hz, 01=200 Hz, 02=425 Hz)
1A|05 01 23|00/01|Send/read RTTY keying polarity (00=Normal, 01=Reverse)
1A|05 01 24|00 to 02|Send/read PSK tone frequency (00=1000 Hz, 01=1500 Hz, 02=2000 Hz)
1A|05 01 25|00/01|Send/read speech language (00=English, 01=Japanese)
1A|05 01 26|00/01|Send/read speech speed (00=Low, 01=High)
1A|05 01 27|00/01|Send/read S-level speech (00=OFF, 01=ON)
1A|05 01 28|00/01|Send/read speech with a mode switch operation (00=OFF, 01=ON)
1A|05 01 29|00/01|Send/read memo pad numbers (00=5 ch, 01=10 ch)
1A|05 01 30|00/01|Send/read [MAIN DIAL] function (00=MAIN, 01=MAIN+SUB)
1A|05 01 31|00 to 02|Send/read [MAIN DIAL] auto TS (00=OFF, 01=Low, 02=High)
1A|05 01 32|00 to 02|Send/read [SUB DIAL] auto TS (00=OFF, 01=Low, 02=High)
1A|05 01 33|00/01|Send/read mic. up/down speed (00=Low, 01=High)
1A|05 01 34|00/01|Send/read quick RIT/∂TX clear function (00=OFF, 01=ON)
1A|05 01 35|00 to 02|Send/read SSB notch operation (00=Auto, 01=Manual, 02=Auto/Manual)
1A|05 01 36|00 to 02|Send/read AM notch operation (00=Auto, 01=Manual, 02=Auto/Manual)
1A|05 01 37|00/01|Send/read DIGI-SEL control function (00=DIGI-SEL, 01=APF)
1A|05 01 38|00/01|Send/read band indication for Filter screen (00=Fix, 01=Auto)
1A|05 01 39|00/01|Send/read SSB/CW synchronous tuning function (00=OFF, 01=ON)
1A|05 01 40|00/01|Send/read CW normal side set (00=LSB, 01=USB)
1A|05 01 41|00/01|Set/read APF type (00=SHARP, 01=SOFT)
1A|05 01 42|00/01|Send/read band setting for audio output from mic. connector (00=MAIN+SUB, 01=SUB)
1A|05 01 43|00/01|Send/read bias voltage output for mic. audio input ([MIC]; pin 1) (00=OFF, 01=ON)
1A|05 01 44|00/01|Send/read external keypad set for RTTY memory (00=OFF, 01=ON)
1A|05 01 45|00/01|Send/read external keypad set for PSK memory (00=OFF, 01=ON)
1A|05 01 46|00/01|Send/read the voice memory transmission set for [F1] to [F8] on the keyboard (00=OFF, 01=ON)
1A|05 01 47|00/01|Send/read the memory keyer transmission set for [F1] to [F8] on the keyboard (00=OFF, 01=ON)
1A|05 01 48|00/01|Send/read external keypad set for voice memory (00=OFF, 01=ON)
1A|05 01 49|00/01|Send/read external keypad set for memory keyer (00=OFF, 01=ON)
1A|05 01 50|00/01|Send/read screen capture by the [POWER] switch (00=OFF, 01=ON)
1A|05 01 51|00/01|Send/read screen capture by the [Print Screen] key on the keyboard (00=OFF, 01=ON)
1A|05 01 52|00/01|Send/read captured screen image data saving memory device (00=SD card, 01=USB flash drive)
1A|05 01 53|00/01|Send/read screen capture image data saving format (00=PNG format, 01=BMP format)
1A|05 01 54|00/01|Send/read the Shutdown function (00=Shutdown, 01=Standby/Shutdown)
1A|05 01 55|00/01|Send/read CI-V transceive set (00=OFF, 01=ON)
1A|05 01 56|0000 to 0223|Send/read the transceive CI-V Address for LAN to REMOTE in hexadecimal code (0000=00h to 0223=DFh)
1A|05 01 57|00/01|Send/read antenna controller status (frequency, and so on) data output from [REMOTE] (00=OFF, 01=ON)
1A|05 01 58|00/01|Send/read echo back setting for CI-V operation (00=OFF, 01=ON)
1A|05 01 59|00 to 03|Send/read data transfer speed for RTTY or PSK decode output from USB B ( 00=4800 bps, 01=9600 bps, 02=19200 bps, 03=38400 bps)
1A|05 01 60|00 to 04|Send/read transmission control line setting for USB B ( 00=OFF, 01=USB1 DTR, 02=USB1 RTS, 03=USB2 DTR, 04=USB2 RTS)
1A|05 01 61|00 to 04|Send/read CW keying line setting for USB B ( 00=OFF, 01=USB1 DTR, 02=USB1 RTS, 03=USB2 DTR, 04=USB2 RTS)
1A|05 01 62|00 to 04|Send/read RTTY (FSK) line setting for USB B ( 00=OFF, 01=USB1 DTR, 02=USB1 RTS, 03=USB2 DTR, 04=USB2 RTS)
1A|05 01 63|00 to 10|Send/read keyboard type ( 00=English, 01=Japanese, 02=United Kingdom, 03=French, 04=French (Canadian), 05=German, 06=Portuguese, 07=Portuguese (Brazilian), 08=Spanish, 09=Spanish (Latin American), 10=Italian)
1A|05 01 64|0010 to 0100|Send/read keyboard repeat delay ( 0010=100 msec., 0100=1000 msec. ; 50 msec. steps)
1A|05 01 65|00 to 31|Send/read keyboard repeat rate (00=2.0 cps to 31=30.0 cps)
1A|05 01 66|00 to 02|Send/read mouse pointer speed (00=Slow, 01=Mid, 02=Fast)
1A|05 01 67|00/01|Send/read mouse pointer speed acceleration (00=OFF, 01=ON)
1A|05 01 68|00/01|Send/read DHCP client setting (auto IP address setting using DHCP server) (00=OFF, 01=ON)
1A|05 01 69||Send/read IP address setting (fixed setting) ( 0000000000000001 (0.0.0.1) to 0255025502550254 (255.255.255.254)) *Usable when the DHCP client setting is OFF
1A|05 01 70||Read the IP address set by the DHCP server ( 0000000000000001 (0.0.0.1) to 0255025502550254 (255.255.255.254))
1A|05 01 71|01 to 30|Send/read subnet mask (01=128.0.0.0 to 30=255.255.255.252)
1A|05 01 72||Send/read default gateway ( 0000000000000001 (0.0.0.1) to 0255025502550254 (255.255.255.254), FF=Blank) *Usable when the DHCP client setting is OFF
1A|05 01 73||Send/read primary DNS (Domain Name System) server address ( 0000000000000001 (0.0.0.1) to 0255025502550254 (255.255.255.254), FF=Blank) *Usable when the DHCP client setting is OFF
1A|05 01 74||Send/read secondly DNS (Domain Name System) server address ( 0000000000000001 (0.0.0.1) to 0255025502550254 (255.255.255.254), FF=Blank) *Usable when the DHCP client setting is OFF
1A|05 01 75|see p. 18-12|Send/read network name when remotely operating using the optional RS-BA1 (up to 15-character)
1A|05 01 76|00/01|Send/read the remote control setting (00=OFF, 01=ON)
1A|05 01 77|000001/065535|to Send/read the control port setting by, (065535=accessing from internet (000001=1 to 065535=65535))
1A|05 01 78|000001/065535|to Send/read the serial port setting by, (065535=accessing from internet (000001=1 to 065535=65535))
1A|05 01 79|000001/065535|to Send/read the audio port setting by, (065535=accessing from internet (000001=1 to 065535=65535))
1A|05 01 80|00/01|Send/read the internet access line setting ( 00=FTTH (Fiber To The Home), 01=ADSL/CATV)
1A|05 01 81|see p. 18-12|Send/read Network radio name (up to 16-character)
1A|05 01 82|00/01|Send/read scope indication during TX (00=OFF, 01=ON)
1A|05 01 83|00 to 02|Send/read scope max. hold (00=OFF, 01=ON)
1A|05 01 84|00 to 02|Send/read scope center frequency set ( 00=Filter center, 01=Carrier point center, 02=Carrier point center (Abs. Freq.))
1A|05 01 85|00/01|Send/read scope marker position setting during fix type scope (00=Filter center, 01 Carrier point)
1A|05 01 86|00/01|Send/read external monitor signal width (00=Narrow, 01=Wide)
1A|05 01 87|00 to 03|Send/read averaging function for spectrum scope ( 00=OFF, 01=Averaging the two observations, 02=Averaging the three observations, 03=Averaging the four observations)
1A|05 01 88|00/01|Send/read spectrum display type (00=Fill, 01=Fill+Line)
1A|05 01 89|see p. 18-12|Send/read spectrum fill color
1A|05 01 90|see p. 18-12|Send/read spectrum line color
1A|05 01 91|see p. 18-12|Send/read spectrum color for peak hold
1A|05 01 92|00/01|Send/read waterfall set for spectrum scope (00=OFF, 01=ON)
1A|05 01 93|00 to 02|Send/read waterfall speed (00=Slow, 01=Mid, 02=Fast)
1A|05 01 94|00 to 02|Send/read waterfall height when expanded scope is selected (00=Small, 01=Mid, 02=Larger)
1A|05 01 95|00 to 09|Send/read peak color level set for waterfall of 1 the spectrum scope ( 00=Grid 1, 01=Grid 2, 02=Grid 3, 03=Grid 4, 04=Grid 5, 05=Grid 6, 06=Grid 7, 07=Grid 8, 08=Grid 9, 09=Grid 10)
1A|05 01 96|00/01|Send/read the Main and Sub scope screen arrangement during dual scope (00=Up and down, 01=Left and right)
1A|05 01 97|00/01|Send/read the Main/Sub scope access setting linked to the [MAIN]/[SUB] key operation (00=OFF, 01=ON)
1A|05 01 98|see p. 18-12|Send/read scope edge 1 frequencies for 0.03 to 1.60 MHz band
1A|05 01 99|see p. 18-12|Send/read scope edge 2 frequencies for 0.03 to 1.60 MHz band
1A|05 02 00|see p. 18-12|Send/read scope edge 3 frequencies for 0.03 to 1.60 MHz band
1A|05 02 01|see p. 18-12|Send/read scope edge 1 frequencies for 1.60 to 2.00 MHz band
1A|05 02 02|see p. 18-12|Send/read scope edge 2 frequencies for 1.60 to 2.00 MHz band
1A|05 02 03|see p. 18-12|Send/read scope edge 3 frequencies for 1.60 to 2.00 MHz band
1A|05 02 04|see p. 18-12|Send/read scope edge 1 frequencies for 2.00 to 6.00 MHz band
1A|05 02 05|see p. 18-12|Send/read scope edge 2 frequencies for 2.00 to 6.00 MHz band
1A|05 02 06|see p. 18-12|Send/read scope edge 3 frequencies for 2.00 to 6.00 MHz band
1A|05 02 07|see p. 18-12|Send/read scope edge 1 frequencies for 6.00 to 8.00 MHz band
1A|05 02 08|see p. 18-12|Send/read scope edge 2 frequencies for 6.00 to 8.00 MHz band
1A|05 02 09|see p. 18-12|Send/read scope edge 3 frequencies for 6.00 to 8.00 MHz band
1A|05 02 10|see p. 18-12|Send/read scope edge 1 frequencies for 8.00 to 11.00 MHz band
1A|05 02 11|see p. 18-12|Send/read scope edge 2 frequencies for 8.00 to 11.00 MHz band
1A|05 02 12|see p. 18-12|Send/read scope edge 3 frequencies for 8.00 to 11.00 MHz band
1A|05 02 13|see p. 18-12|Send/read scope edge 1 frequencies for 11.00 to 15.00 MHz band
1A|05 02 14|see p. 18-12|Send/read scope edge 2 frequencies for 11.00 to 15.00 MHz band
1A|05 02 15|see p. 18-12|Send/read scope edge 3 frequencies for 11.00 to 15.00 MHz band
1A|05 02 16|see p. 18-12|Send/read scope edge 1 frequencies for 15.00 to 20.00 MHz band
1A|05 02 17|see p. 18-12|Send/read scope edge 2 frequencies for 15.00 to 20.00 MHz band
1A|05 02 18|see p. 18-12|Send/read scope edge 3 frequencies for 15.00 to 20.00 MHz band
1A|05 02 19|see p. 18-12|Send/read scope edge 1 frequencies for 20.00 to 22.00 MHz band
1A|05 02 20|see p. 18-12|Send/read scope edge 2 frequencies for 20.00 to 22.00 MHz band
1A|05 02 21|see p. 18-12|Send/read scope edge 3 frequencies for 20.00 to 22.00 MHz band
1A|05 02 22|see p. 18-12|Send/read scope edge 1 frequencies for 22.00 to 26.00 MHz band
1A|05 02 23|see p. 18-12|Send/read scope edge 2 frequencies for 22.00 to 26.00 MHz band
1A|05 02 24|see p. 18-12|Send/read scope edge 3 frequencies for 22.00 to 26.00 MHz band
1A|05 02 25|see p. 18-12|Send/read scope edge 1 frequencies for 26.00 to 30.00 MHz band
1A|05 02 26|see p. 18-12|Send/read scope edge 2 frequencies for 26.00 to 30.00 MHz band
1A|05 02 27|see p. 18-12|Send/read scope edge 3 frequencies for 26.00 to 30.00 MHz band †
1A|05 02 28|see p. 18-12|Send/read scope edge 1 frequencies for 30.00 to 45.00 MHz band 18-8
1A|05 02 29|see p. 18-12|Send/read scope edge 2 frequencies for 30.00 to 45.00 MHz band
1A|05 02 30|see p. 18-12|Send/read scope edge 2 frequencies for 30.00 to 45.00 MHz band
1A|05 02 31|see p. 18-12|Send/read scope edge 1 frequencies for 45.00 to 60.00 MHz band
1A|05 02 32|see p. 18-12|Send/read scope edge 2 frequencies for 45.00 to 60.00 MHz band
1A|05 02 33|see p. 18-12|Send/read scope edge 3 frequencies for 45.00 to 60.00 MHz band
1A|05 02 34|00/01|Send/read the voice 1st menu. (00=VOICE-Root, 01=VOICE-PLAY)
1A|05 02 35|00/01|Send/read the auto monitor function setting when transmitting a recorded voice memory (00=OFF, 01=ON)
1A|05 02 36|01 to 15|Send/read the repeat interval to transmit the recorded voice audio (01=1 sec. to 15=15 sec.)
1A|05 02 37|00/01|Send/read the QSO recording device setting (00=SD card, 01=USB flash drive)
1A|05 02 38|00/01|Send/read the recording mode. (00=TX&RX, 01=RX Only)
1A|05 02 39|00/01|Send/read recording TX audio for the QSO recorder (00=Microphone audio, 01=TX monitor audio)
1A|05 02 40|00/01|Send/read the squelch relation to recording RX audio for the QSO recorder (00=Always, 01=Squelch Auto)
1A|05 02 41|00/01|Send/read the QSO record file split function setting (00=OFF, 01=ON)
1A|05 02 42|00/01|Send/read the PTT Automatic Recording function setting (00=OFF, 01=ON)
1A|05 02 43|00 to 03|Send/read the RX audio recording status for the PTT Automatic Recording function ( 00=OFF (records no RX audio), 01=Records the RX audio just before 5 sec., 02=Records the RX audio just before 10 sec., 03=Records the RX audio just before 15 sec.)
1A|05 02 44|00 to 03|Send/read QSO PLAY Skip time (00=3 sec., 01=5 sec., 02=10 sec., 03=30 sec.)
1A|05 02 45|05 to 30|Send/read the instant record time when [REC] is pushed (05=5 sec. to 30=30 sec.)
1A|05 02 46|03 to 10|Send/read the instant playback time when [PLAY] is pushed (03=3 sec. to 10=10 sec.)
1A|05 02 47|00 to 04|selection for contest number style (00=Normal, 01=“190→ANO”, 02=“190→ANT”, 03=“90→NO”, 04=“90→NT”)
1A|05 02 48|01 to 08|Send/read count up trigger channel ( 01=M1, 02=M2, 03=M3, 04=M4, 05=M5, 06=M6, 07=M7, 08=M8)
1A|05 02 49|0001 to 9999|Send/read present number (0001=1 to 9999=9999)
1A|05 02 50|01 to 60|Send/read CW keyer repeat time (01=1 sec. to 60=60 sec.)
1A|05 02 51|28 to 45|Send/read CW keyer dot/dash ratio (28=1:1:2.8 to 45=1:1:4.5)
1A|05 02 52|00 to 03|Send/read rise time ( 00=2 msec., 01=4 msec., 02=6 msec., 03=8 msec.)
1A|05 02 53|00/01|Send/read paddle polarity (00=Normal, 01=Reverse)
1A|05 02 54|00 to 02|Send/read keyer type (00=Straight, 01=Bug-key, 02=ELEC-Key)
1A|05 02 55|00/01|Send/read mic. up/down keyer set (00=OFF, 01=ON)
1A|05 02 56|00 to 03|Send/read averaging function for RTTY FFT scope ( 00=OFF, 01=Averaging the two observations, 02=Averaging the three observations, 03=Averaging the four observations)
1A|05 02 57|see p. 18-12|Send/read RTTY FFT scope waveform color
1A|05 02 58|00/01|Send/read RTTY decode USOS (00=OFF, 01=ON)
1A|05 02 59|00/01|Send/read RTTY decode new line code (00=CR,LF,CR+LF, 01=CR+LF)
1A|05 02 60|00 to 02|Send/read RTTY diddle (00=OFF, 01=Blank, 02=LTRS (Letter code))
1A|05 02 61|00/01|Send/read RTTY TX USOS (00=OFF, 01=ON)
1A|05 02 62|00/01|Send/read RTTY auto CR+LF by TX using the [F12] key on the keyboard (00=OFF, 01=ON)
1A|05 02 63|00/01|Send/read RTTY time stamp set (00=OFF, 01=ON)
1A|05 02 64|00/01|Send/read clock selection for RTTY time stamp (0=Local time, 1=CLOCK2)
1A|05 02 65|00/01|Send/read RTTY frequency stamp (00=OFF, 01=ON)
1A|05 02 66|see p. 18-12|Send/read received RTTY text font color
1A|05 02 67|see p. 18-12|Send/read transmitted RTTY text font color
1A|05 02 68|see p. 18-12|Send/read RTTY time stamp text font color
1A|05 02 69|see p. 18-12|Send/read text font color in RTTY TX buffer
1A|05 02 70|00/01|Send/read the RTTY log function (00=OFF, 01=ON)
1A|05 02 71|00/01|Send/read the file saving format for the RTTY log (00=Text, 01=HTML)
1A|05 02 72|00/01|Send/read the file saving memory device for the RTTY log (00=SD card, 01=USB flash drive)
1A|05 02 73|00 to 03|Send/read averaging function for PSK FFT scope ( 00=OFF, 01=Averaging the two observations, 02=Averaging the three observations, 03=Averaging the four observations)
1A|05 02 74|see p. 18-12|Send/read PSK FFT scope waveform color
1A|05 02 75|00/01|Set/read PSK AFC function tuning range (00=±8 Hz, 01=±15 Hz)
1A|05 02 76|00/01|Send/read PSK time stamp set (00=OFF, 01=ON)
1A|05 02 77|00/01|Send/read clock selection for PSK time stamp (0=Local time, 1=CLOCK2)
1A|05 02 78|00/01|Send/read PSK frequency stamp (00=OFF, 01=ON)
1A|05 02 79|see p. 18-12|Send/read received PSK text font color
1A|05 02 80|see p. 18-12|Send/read transmitted PSK text font color
1A|05 02 81|see p. 18-12|Send/read PSK time stamp text font color
1A|05 02 82|see p. 18-12|Send/read text font color in PSK TX buffer
1A|05 02 83|00/01|Send/read the PSK log function (00=OFF, 01=ON)
1A|05 02 84|00/01|Send/read the file saving format for the PSK log (00=Text, 01=HTML)
1A|05 02 85|00/01|Send/read the file saving memory device for the PSK log (00=SD card, 01=USB flash drive)
1A|05 02 86|00/01|Send/read scan speed (00=Low, 01=High)
1A|05 02 87|00/01|Send/read scan resume (00=OFF, 01=ON)
1A|05 02 88|00/01|Send/read audio FFT scope display type (00=Fill, 01=Fill+Line)
1A|05 02 89|see p. 18-12|Send/read the Audio FFT scope waveform color
1A|05 02 90|00/01|Send/read the Audio FFT scope waterfall display (00=OFF, 01=ON)
1A|05 02 91|see p. 18-12|Send/read the Audio Oscilloscope scope waveform color
1A|05 02 92||(see p.=18-13 Send/read antenna selection for 0.03 to 1.60 MHz band, @9 Command=29 supported)
1A|05 02 93|see p. 18-13|Send/read antenna selection for 1.60 to 2.00 MHz band
1A|05 02 94|see p. 18-13|Send/read antenna selection for 2.00 to 6.00 MHz band
1A|05 02 95|see p. 18-13|Send/read antenna selection for 6.00 to 8.00 MHz band
1A|05 02 96|see p. 18-13|Send/read antenna selection for 8.00 to 11.00 MHz band
1A|05 02 97|see p. 18-13|Send/read antenna selection for 11.00 to 15.00 MHz band
1A|05 02 98|see p. 18-13|Send/read antenna selection for 15.00 to 20.00 MHz band
1A|05 02 99|see p. 18-13|Send/read antenna selection for 20.00 to 22.00 MHz band
1A|05 03 00|see p. 18-13|Send/read antenna selection for 22.00 to 26.00 MHz band
1A|05 03 01|see p. 18-13|Send/read antenna selection for 26.00 to 30.00 MHz band
1A|05 03 02|see p. 18-13|Send/read antenna selection for 30.00 to 45.00 MHz band
1A|05 03 03|see p. 18-13|Send/read antenna selection for 45.00 to 60.00 MHz band
1A|05 03 04|00/01|Send/read antenna temporary memory set (00=OFF, 01=ON)
1A|05 03 05|00 to 02|Send/read antenna selection ( 00=[ANT]: Auto/[RX-I/O]: Auto, 01=[ANT]: Auto/[RX-I/O]: Manual, 02=[ANT]: Manual/[RX-I/O]: Manual)
1A|05 03 06|00/01|Send/read usage for ANT2 (00=OFF, 01=TX/RX)
1A|05 03 07|00/01|Send/read usage for ANT3 (00=OFF, 01=TX/RX)
1A|05 03 08|00 to 02|Send/read usage for ANT4 (00=OFF, 01=TX/RX, 02= RX)
1A|05 03 09|00 to 20|Send/read VOX delay (00=0.0 sec. to 20=2.0 sec.)
1A|05 03 10|00 to 03|Send/read VOX voice delay ( 00=OFF, 01=Short, 02=Mid., 03=Long)
1A|05 03 11|00 to 09|Send/read NB depth (00=1 to 09=10)
1A|05 03 12|0000 to 0255|Send/read NB width (0000=1 to 0255=100)
1A|05 03 13|00/01|Read the CI-V command link setting with [REMOTE] for USB port 00=Link to [REMOTE], 01=Unlink from [REMOTE]
1A|05 03 14|00/01|MAIN/SUB band Tracking function is enable or disabled. 00=MAIN/SUB Tracking function is disabled. 01=Assigns the function to the [MAIN] key
1A|05 03 15|00/01|Send/read the Waterfall Marker Auto-hide set (00=OFF, 01=ON)
1A|05 03 16|00/01|Send/read the RC-28’s main dial function. (00=Sub only, 01=Main/Sub)
1A|05 03 17|00 to 02|Send/read the Auto TS setting on the RC- 28’s main dial. (00=OFF, 01=Low, 02=High)
1A|05 03 18|00/01|Send/read the [TRANSMIT] key action on the RC-28. (00=Push to toggle, 01=Hold down to transmit)
1A|05 03 19|0000 to 0255|Send/read the Transmit voice level for the VOICE TX function. (0000=0% to 0255=100%)
1A|05 03 20|see p. 18-13|Send/read the transmission passband width for the SSB-D mode.
1A|05 03 21|00/01|Send/read the timer setting of the USB SEND/Keying Inhibit at Connection. (00=OFF, 01=ON)
1A|06|see p. 18-12|Send/read DATA mode with filter set
1A|07|00/01|Send/read 1.2 kHz filter calibration (00=Stop, 01=Start)
1A|08|00 to 02|Read 1.2 kHz filter calibration result ( 00=Calibrating, or has not been calibrated after Power ON, 01=Succeeded, 02=Failed)
1A|09|0000 to 0440|Send/read 1.2 kHz filter calibration adjusted value (0000=0% to 0440=100%)
1A|0A|see p. 18-13|Send/read limited TX output power level for 2 the TX power limit function
1A|0B|00/01|Send/read NTP server access (00=Stop, 01=Start)
1A|0C|00 to 02|Read NTP server access result ( 00=Accessing, or has not been accessed after Power ON, 01=Succeeded, 02=Failed)
1B|00|see p. 18-13|Send/read repeater tone frequency
1B|01|see p. 18-13|Set/read TSQL tone frequency
1C|00|00/01|Send/read transceiver’s status * When “CI-V Output (for ANT)” (Command: 1C 04) is set to “ON,” automatically outputs when changed. (00=(RX), 01=(TX))
1C|01|00 to 02|Send/read (00=the antenna tuner OFF (through), 01=the antenna tuner ON, 02=to tuning)
1C|02|00/01|Send/read transmit frequency monitor setting (00=OFF, 01=ON)
1C|03|see p. 18-11|Read transmit frequency * When “CI-V Output (for ANT)” (Command: 1C 04) is set to “ON,” automatically outputs when changed.
1C|04|00/01|Send/read command to to output the antenna controller status (frequency and so on) from [REMOTE] (00=disable, 01=enable)
1E|00|none|Read number of available TX frequency band
1E|01|see p. 18-13|Read TX band edge frequencies
1E|02|none|Read number of user-set TX frequency band 2
1E|03|see p. 18-13|Send/read user-set TX band edge frequencies
21|00|see p. 18-13|Send/read RIT frequency 2
21|01|00/01|Send/read RIT setting (00=OFF, 01=ON)
21|02|00/01|Send/read ∂TX setting (00=OFF, 01=ON)
25||see p. 18-14|Send/read the Main or Sub band frequency
26||see p. 18-14|Send/read the selected operating mode and † filter 18-10
27|00|see p. 18-15|Read the Scope waveform data * Only when “Scope ON/OFF status” (Command: 27 10) and “Scope data output” (Command: 27 20) are set to “ON,” outputs the waveform data to the controller.
27|10|00/01|Send/read the Scope ON/OFF status (00=Scope OFF, 01=Scope ON)
27|11|00/01|Send/read the Scope data output (00=Output OFF, 01=Output ON)
27|12|00/01|Send/read the Main or Sub scope setting (00=Main scope, 01=Sub scope)
27|13|00/01|Send/read the Single/Dual scope setting (00=Single scope, 01=Dual scope)
27|14|2 bytes (00 MAIN/01 SUB + 1 octet)|Send/read the Scope Center mode or Fixed mode setting
27|15|6 bytes (00 MAIN/01 SUB + 5 octets)|Send/read the span setting in the Center mode Scope
27|16|2 bytes (00 MAIN/01 SUB + 1 octet)|Send/read the Edge number setting in the Fixed mode Scope
27|17|2 bytes (00 MAIN/01 SUB + 1 octet)|Send/read the Scope hold function ON or OFF
27|18|2 bytes (00 MAIN/01 SUB + 1 octet)|Send/read the Scope Attenuator setting
27|19|see p. 18-16|Send/read the Scope Reference level setting
27|1A|2 bytes (00 MAIN/01 SUB + 1 octet)|Send/read the Sweep speed setting
27|1B|00/01|Send/read the Scope indication during TX in the Center mode (00=OFF, 01=ON)
27|1C|00 to 02|Send/read scope center frequency setting in the Center mode ( 00=Filter center, 01=Carrier point center, 02=Carrier point center (Abs. Freq.))
27|1D|2 bytes (00 MAIN/01 SUB + 1 octet)|Send/read the Scope VBW setting
27|1E|see p. 18-16|Send/read the Scope Fixed edge frequencies
28|00|00 to 08|Transmits the Voice TX memory content (00=T1 to 08=T8, 0x00=Cancel TX)
";
        public static void Add(Dictionary<string, string> d)
        {
            d["ic7200"] = T_ic7200;
            d["ic7600"] = T_ic7600;
            d["ic7700"] = T_ic7700;
            d["ic7800"] = T_ic7800;
            d["ic7851"] = T_ic7851;
            d["ic9100"] = T_ic9100;
            d["ic7400"] = T_ic7400;
            d["ic746pro"] = T_ic746pro;
            d["ic756pro"] = T_ic756pro;
            d["ic756proii"] = T_ic756proii;
            d["ic756proiii"] = T_ic756proiii;
            d["ic718"] = T_ic718;
            d["ic746"] = T_ic746;
            d["ic756"] = T_ic756;
            d["ic706"] = T_ic706;
            d["ic706mkii"] = T_ic706mkii;
            d["ic706mkiig"] = T_ic706mkiig;
            d["ic703"] = T_ic703;
            d["ic7850"] = T_ic7850;
        }
    }
}
