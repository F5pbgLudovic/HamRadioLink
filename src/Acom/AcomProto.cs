using System;
using System.Collections.Generic;
using System.Text;

namespace HamRadioLink
{
    // Amplificateurs ACOM de la serie S (500S, 600S, 700S, 1200S, 1400S, 2020S) : protocole serie « moderne » (9600 bauds, 8N1, sans controle de flux).
    // Trame : 0x55, type, longueur TOTALE de la trame, contenu, somme de controle (complement a 256 de la somme des octets precedents).
    // Mesures recues : message 0x2F (etat et telemetrie), 0x27 (bande), 0x11 (identification) ; chaque message recu est acquitte (type 0x86 + numero).
    // Format releve sur le dialogue serie de ces amplificateurs ; jamais verifie sur l'amplificateur lui-meme avant la 1.48.
    public class AcomFault
    {
        public int Code; public string Text; public int Severity;   // gravite : 0 information, 1 avertissement, 2 defaut leger, 3 defaut grave
        public AcomFault(int code, string text, int sev) { Code = code; Text = text; Severity = sev; }
    }

    public class AcomState
    {
        public int Mode;                 // 5 veille, 6 marche, 7 emission, 10 arret en cours (162 : etat transitoire de mise en route)
        public int PowerOnSource;        // 0 inconnu, 1, 2, 3 (source de la mise sous tension)
        public double Pam1DcPowerW, Pam2DcPowerW, InputPowerW, ForwardPowerW, ReflectedPowerW, Swr, Pam1DissW, Pam2DissW;
        public double Vcc5V, Vcc26V, Hv1V, Hv2V, Id1A, Id2A;
        public double Pam1TempC, Pam2TempC;
        public long ClockSeconds;
        public int CarrierKhz, BData, Disbalance;
        public int[] Bias = new int[8];  // 1a 1b 1c 1d 2a 2b 2c 2d, en millivolts
        public AcomFault Fault;          // null : amplificateur normal
        public int FaultCode = 255;
        public double GainDb { get { double g = 10.0 * Math.Log10(ForwardPowerW / InputPowerW); return double.IsNaN(g) || double.IsInfinity(g) ? 0.0 : g; } }
        public bool Tx { get { return Mode == 7; } }
        public bool Operate { get { return Mode == 6 || Mode == 7; } }
        public bool Standby { get { return Mode == 5; } }
        public bool ShuttingDown { get { return Mode == 10; } }
    }

    public class AcomBand
    {
        public int Antenna, AntennaType, BandNumber, Segments, Segment;
        public int Low1, High1, Low2, High2;   // bornes (kHz) de la bande, pour l'affichage
    }

    public class AcomHw
    {
        public int Model; public string Firmware, Cpu, PcbA, PcbB, PcbAtu, Boot, Serial; public int Revision;
    }

    public static class AcomProto
    {
        public const byte Start = 0x55;
        public const byte MsgHw = 0x11, MsgBand = 0x27, MsgState = 0x2F;
        public const int ModelStandby = 5, ModelOperate = 6;
        public const int Model600S = 1, Model1200S = 2, Model500S = 3, Model700S = 4, Model2020S = 5, Model1400S = 6;

        public static string ModelName(int m)
        {
            switch (m) { case 1: return "ACOM 600S"; case 2: return "ACOM 1200S"; case 3: return "ACOM 500S"; case 4: return "ACOM 700S"; case 5: return "ACOM 2020S"; case 6: return "ACOM 1400S"; }
            return "ACOM (" + m + ")";
        }

        public static byte Checksum(byte[] f)
        {
            int s = 0; for (int i = 0; i < f.Length - 1; i++) s += f[i];
            int b = s & 255; return (byte)(b > 0 ? 256 - b : 0);
        }
        public static bool ChecksumOk(byte[] f) { return f != null && f.Length >= 4 && Checksum(f) == f[f.Length - 1]; }

        public static byte[] Frame(byte type, byte[] contents)
        {
            int n = 4 + (contents != null ? contents.Length : 0);
            byte[] f = new byte[n]; f[0] = Start; f[1] = type; f[2] = (byte)n;
            if (contents != null) Array.Copy(contents, 0, f, 3, contents.Length);
            f[n - 1] = Checksum(f); return f;
        }

        // ---- commandes vers l'amplificateur
        static byte[] Cmd(byte a, byte arg) { return Frame(0x81, new byte[] { a, 0, arg, 0 }); }
        public static byte[] CmdRequestMessage(byte msg) { return Cmd(1, msg); }
        public static byte[] CmdMode(int mode) { return Cmd(2, (byte)mode); }      // 5 = veille, 6 = marche
        public static byte[] CmdOperate() { return CmdMode(ModelOperate); }
        public static byte[] CmdStandby() { return CmdMode(ModelStandby); }
        public static byte[] CmdPowerOff() { return Cmd(2, 10); }
        public static byte[] CmdRequestFault(byte n) { return Cmd(3, n); }
        public static byte[] CmdNextBand() { return Cmd(9, 128); }
        public static byte[] CmdPrevBand() { return Cmd(9, 64); }
        public static byte[] CmdSetBand(byte id) { return Cmd(9, id); }
        public static byte[] CmdAck(byte msgNumber) { return Frame(0x86, new byte[] { msgNumber }); }
        public static byte[] CmdTelemetryOn() { return Frame(0x92, null); }
        public static byte[] CmdTelemetryOff() { return Frame(0x91, null); }

        // ---- decodage des messages recus (frame = trame complete 0x55 ... somme)
        static int U16(byte[] d, int i) { return d[i] | (d[i + 1] << 8); }

        public static AcomState DecodeState(byte[] d)
        {
            if (d == null || d.Length < 68) return null;
            AcomState s = new AcomState();
            s.Mode = d[3] >> 4; if (d[3] == 162) s.Mode = 162;
            if ((d[4] & 4) == 4) s.PowerOnSource = 3; else if ((d[4] & 8) == 8) s.PowerOnSource = 2; else if ((d[4] & 16) == 16) s.PowerOnSource = 1; else s.PowerOnSource = 0;
            s.Pam1DcPowerW = U16(d, 8) / 10.0; s.Pam2DcPowerW = U16(d, 10) / 10.0;
            s.ClockSeconds = (long)U16(d, 12) * 65536L + U16(d, 14);
            s.Pam1TempC = U16(d, 16) - 273.15; s.Pam2TempC = U16(d, 18) - 273.15;
            s.InputPowerW = U16(d, 20) / 10.0;
            s.ForwardPowerW = s.Mode == 7 ? U16(d, 22) : 0; s.ReflectedPowerW = s.Mode == 7 ? U16(d, 24) : 0;
            s.Swr = U16(d, 26) / 100.0;
            s.Pam1DissW = U16(d, 28) / 10.0; s.Pam2DissW = U16(d, 30) / 10.0;
            s.BData = U16(d, 32); s.Disbalance = U16(d, 34);
            s.Vcc5V = U16(d, 36) / 1000.0; s.Vcc26V = U16(d, 38) / 10.0;
            s.Hv1V = U16(d, 40) / 10.0; s.Hv2V = U16(d, 42) / 10.0;
            s.Id1A = U16(d, 44) / 1000.0; s.Id2A = U16(d, 46) / 1000.0;
            s.CarrierKhz = U16(d, 48);
            for (int i = 0; i < 8; i++) s.Bias[i] = U16(d, 50 + 2 * i);
            s.FaultCode = d[66]; s.Fault = d[66] == 255 ? null : Fault(d[66]);
            return s;
        }

        public static AcomBand DecodeBand(byte[] d)
        {
            if (d == null || d.Length < 17) return null;
            AcomBand b = new AcomBand();
            b.Antenna = d[3]; b.AntennaType = d[4]; b.BandNumber = d[5]; b.Segments = d[6]; b.Segment = d[7];
            b.Low1 = U16(d, 8); b.High1 = U16(d, 10); b.Low2 = U16(d, 12); b.High2 = U16(d, 14);
            return b;
        }

        public static AcomHw DecodeHw(byte[] d)
        {
            if (d == null || d.Length < 29) return null;
            AcomHw h = new AcomHw(); h.Model = d[3];
            h.Firmware = d[5] + "." + d[4]; h.Cpu = d[7] + "." + d[6]; h.PcbA = d[9] + "." + d[8]; h.PcbB = d[11] + "." + d[10]; h.PcbAtu = d[13] + "." + d[12]; h.Boot = d[15] + "." + d[14];
            StringBuilder sb = new StringBuilder(); for (int i = 16; i < 28; i++) sb.Append((char)d[i]); h.Serial = sb.ToString().Trim('\0', ' ');
            h.Revision = d[28]; return h;
        }

        // ---- decoupage du flux : conserve les octets partiels, rend les trames valides (somme de controle exacte)
        public class Parser
        {
            readonly List<byte> buf = new List<byte>();
            public List<byte[]> Feed(byte[] data, int n)
            {
                List<byte[]> res = new List<byte[]>();
                for (int i = 0; i < n; i++) buf.Add(data[i]);
                int p = 0;
                while (p < buf.Count)
                {
                    if (buf[p] != Start) { p++; continue; }
                    if (p + 2 >= buf.Count) break;                    // longueur pas encore recue
                    int len = buf[p + 2];
                    if (len < 4) { p++; continue; }
                    if (p + len > buf.Count) break;                   // trame incomplete
                    byte[] f = new byte[len]; buf.CopyTo(p, f, 0, len);
                    if (ChecksumOk(f)) { res.Add(f); p += len; } else p++;
                }
                if (p > 0) buf.RemoveRange(0, Math.Min(p, buf.Count));
                if (buf.Count > 4096) buf.RemoveRange(0, buf.Count - 1024);
                return res;
            }
            public void Clear() { buf.Clear(); }
        }

        // ---- table des defauts (code -> texte, gravite)
        static readonly Dictionary<int, AcomFault> faults = new Dictionary<int, AcomFault>
        {
            { 0, new AcomFault(0, "HOT SWITCHING ATTEMPT", 1) },
            { 1, new AcomFault(1, "OUTPUT RELAY CLOSED IT SHOULD BE OPEN", 1) },
            { 2, new AcomFault(2, "OUTPUT RELAY OPEN IT SHOULD BE CLOSED", 3) },
            { 3, new AcomFault(3, "DRIVE POWER DETECTED AT WRONG TIME", 3) },
            { 4, new AcomFault(4, "REFLECTED POWER WARNING", 1) },
            { 5, new AcomFault(5, "EXCESSIVE REFLECTED POWER", 2) },
            { 6, new AcomFault(6, "DRIVE POWER TOO HIGH", 1) },
            { 7, new AcomFault(7, "EXCESSIVE DRIVE POWER", 2) },
            { 8, new AcomFault(8, "HOT SWITCHING ATTEMPT", 2) },
            { 9, new AcomFault(9, "DRIVE FREQUENCY OUT OF RANGE", 2) },
            { 10, new AcomFault(10, "FREQUENCY VIOLATION", 2) },
            { 11, new AcomFault(11, "OUTPUT DISBALANCE", 2) },
            { 12, new AcomFault(12, "DETECTED RF POWER AT WRONG TIME", 1) },
            { 13, new AcomFault(13, "PA LOAD SWR TOO HIGH", 2) },
            { 14, new AcomFault(14, "STOP TRANSMISSION FIRST", 1) },
            { 15, new AcomFault(15, "REMOVE DRIVE POWER IMMEDIATELY", 1) },
            { 16, new AcomFault(16, "5V TOO LOW", 3) },
            { 17, new AcomFault(17, "5V TOO HIGH", 3) },
            { 18, new AcomFault(18, "26V TOO LOW", 3) },
            { 19, new AcomFault(19, "26V TOO HIGH", 3) },
            { 21, new AcomFault(21, "PAM1 FAN SPEED TOO LOW", 3) },
            { 22, new AcomFault(22, "PAM2 FAN SPEED TOO LOW", 3) },
            { 23, new AcomFault(23, "LPF FAN SPEED TOO LOW", 3) },
            { 24, new AcomFault(24, "PAM1 DISSIPATION POWER TOO HIGH", 2) },
            { 25, new AcomFault(25, "PAM2 DISSIPATION POWER TOO HIGH", 2) },
            { 26, new AcomFault(26, "PAM1 DISSIPATION POWER WARNING", 1) },
            { 27, new AcomFault(27, "PAM2 DISSIPATION POWER WARNING", 1) },
            { 28, new AcomFault(28, "PAM1 TEMPERATURE TOO HIGH", 1) },
            { 29, new AcomFault(29, "PAM2 TEMPERATURE TOO HIGH", 1) },
            { 30, new AcomFault(30, "PAM1 EXCESSIVE TEMPERATURE", 1) },
            { 31, new AcomFault(31, "PAM2 EXCESSIVE TEMPERATURE", 1) },
            { 32, new AcomFault(32, "PAM1 HV TOO LOW", 3) },
            { 33, new AcomFault(33, "PAM1 HV TOO HIGH", 3) },
            { 34, new AcomFault(34, "PAM1 CURRENT = [d]mA SHOULD BE ZERO", 2) },
            { 35, new AcomFault(35, "PAM1 IDLE CURRENT TOO LOW", 2) },
            { 36, new AcomFault(36, "PAM1 CURRENT WARNING", 1) },
            { 37, new AcomFault(37, "PAM1 EXCESSIVE CURRENT", 2) },
            { 38, new AcomFault(38, "BIAS_1A VOLTAGE ERROR", 2) },
            { 39, new AcomFault(39, "BIAS_1B VOLTAGE ERROR", 2) },
            { 40, new AcomFault(40, "BIAS_1C VOLTAGE ERROR", 2) },
            { 41, new AcomFault(41, "BIAS_1D VOLTAGE ERROR", 2) },
            { 42, new AcomFault(42, "BIAS_1A = [d]V SHOULD BE ZERO", 3) },
            { 43, new AcomFault(43, "BIAS_1B = [d]V SHOULD BE ZERO", 3) },
            { 44, new AcomFault(44, "BIAS_1C = [d]V SHOULD BE ZERO", 3) },
            { 45, new AcomFault(45, "BIAS_1D = [d]V SHOULD BE ZERO", 3) },
            { 46, new AcomFault(46, "PAM1 GAIN TOO LOW", 2) },
            { 47, new AcomFault(47, "PAM1 GAIN TOO HIGH", 2) },
            { 48, new AcomFault(48, "PAM1 HV = [d]V SHOULD BE ZERO", 3) },
            { 49, new AcomFault(49, "PAM1 CURRENT = [d]mA SHOULD BE ZERO", 3) },
            { 50, new AcomFault(50, "PAM1 EXCESSIVE TEMPERATURE", 3) },
            { 51, new AcomFault(51, "PAM1 TEMPERATURE TOO HIGH", 1) },
            { 52, new AcomFault(52, "BIAS_1A = [d]V SHOULD BE ZERO", 3) },
            { 53, new AcomFault(53, "BIAS_1B = [d]V SHOULD BE ZERO", 3) },
            { 54, new AcomFault(54, "BIAS_1C = [d]V SHOULD BE ZERO", 3) },
            { 55, new AcomFault(55, "BIAS_1D = [d]V SHOULD BE ZERO", 3) },
            { 56, new AcomFault(56, "PSU1 EXCESSIVE TEMPERATURE", 1) },
            { 57, new AcomFault(57, "PAM1 EXCESSIVE CURRENT.CHECK SWR OR REDUCE DRIVE POWER", 2) },
            { 64, new AcomFault(64, "PAM2 HV TOO LOW", 3) },
            { 65, new AcomFault(65, "PAM2 HV TOO HIGH", 3) },
            { 66, new AcomFault(66, "PAM2 CURRENT = [d]mA SHOULD BE ZERO", 2) },
            { 67, new AcomFault(67, "PAM2 IDLE CURRENT TOO LOW", 2) },
            { 68, new AcomFault(68, "PAM2 CURRENT WARNING", 1) },
            { 69, new AcomFault(69, "PAM2 EXCESSIVE CURRENT", 2) },
            { 70, new AcomFault(70, "BIAS_2A VOLTAGE ERROR", 2) },
            { 71, new AcomFault(71, "BIAS_2B VOLTAGE ERROR", 2) },
            { 72, new AcomFault(72, "BIAS_2C VOLTAGE ERROR", 2) },
            { 73, new AcomFault(73, "BIAS_2D VOLTAGE ERROR", 2) },
            { 74, new AcomFault(74, "BIAS_2A = [d]V SHOULD BE ZERO", 3) },
            { 75, new AcomFault(75, "BIAS_2B = [d]V SHOULD BE ZERO", 3) },
            { 76, new AcomFault(76, "BIAS_2C = [d]V SHOULD BE ZERO", 3) },
            { 77, new AcomFault(77, "BIAS_2D = [d]V SHOULD BE ZERO", 3) },
            { 78, new AcomFault(78, "PAM2 GAIN TOO LOW", 2) },
            { 79, new AcomFault(79, "PAM2 GAIN TOO HIGH", 2) },
            { 80, new AcomFault(80, "PAM2 HV = [d]V SHOULD BE ZERO", 3) },
            { 81, new AcomFault(81, "PAM2 CURRENT = [d]mA SHOULD BE ZERO", 3) },
            { 82, new AcomFault(82, "PAM2 EXCESSIVE TEMPERATURE", 3) },
            { 83, new AcomFault(83, "PAM2 TEMPERATURE TOO HIGH", 1) },
            { 84, new AcomFault(84, "BIAS_2A = [d]V SHOULD BE ZERO", 3) },
            { 85, new AcomFault(85, "BIAS_2B = [d]V SHOULD BE ZERO", 3) },
            { 86, new AcomFault(86, "BIAS_2C = [d]V SHOULD BE ZERO", 3) },
            { 87, new AcomFault(87, "BIAS_2D = [d]V SHOULD BE ZERO", 3) },
            { 88, new AcomFault(88, "PSU2 EXCESSIVE TEMPERTURE", 1) },
            { 89, new AcomFault(89, "PAM2 EXCESSIVE CURRENT.CHECK SWR OR REDUCE DRIVE POWER", 2) },
            { 96, new AcomFault(96, "PSU1 / CONTROL MALFUNCTION", 3) },
            { 97, new AcomFault(97, "PSU2 / CONTROL MALFUNCTION", 3) },
            { 98, new AcomFault(98, "PSU1 EXCESSIVE TEMPERATURE", 2) },
            { 99, new AcomFault(99, "PSU2 EXCESSIVE TEMPERATURE", 2) },
            { 100, new AcomFault(100, "DISPLAY UNIT COMMUNICATION ERROR", 1) },
            { 101, new AcomFault(101, "ATU MODEM EXCESSIVE TEMPERATURE", 1) },
            { 102, new AcomFault(102, "ATU POWER SWITCH ALARM", 1) },
            { 103, new AcomFault(103, "ATU POWER SWITCH ALARM AT POWER ON", 1) },
            { 104, new AcomFault(104, "ETHERNET CONTROLLER NOT RESPONDING", 1) },
            { 105, new AcomFault(105, "AUDIO MEMORY NOT RESPONDING", 1) },
            { 106, new AcomFault(106, "", 2) },
            { 107, new AcomFault(107, "", 2) },
            { 108, new AcomFault(108, "LOSS OF AUDIO DATA", 1) },
            { 109, new AcomFault(109, "LOSS OF ETHERNET SETTINGS", 1) },
            { 110, new AcomFault(110, "LOSS OF EEPROM DATA", 1) },
            { 111, new AcomFault(111, "LOSS OF EEPROM DATA", 2) },
            { 112, new AcomFault(112, "CAT ERROR", 1) },
            { 128, new AcomFault(128, "ATU NOT RESPONDING", 1) },
            { 129, new AcomFault(129, "ATU - AMP COMMUNICATION ERROR", 1) },
            { 130, new AcomFault(130, "AMP - ATU COMMUNICATION ERROR", 1) },
            { 131, new AcomFault(131, "ASEL NOT RESPONDING", 1) },
            { 132, new AcomFault(132, "ASEL - AMP COMMUNICATION ERROR", 1) },
            { 133, new AcomFault(133, "AMP - ASEL COMMUNICATION ERROR", 1) },
            { 134, new AcomFault(134, "NO TUNUNG SETTINGS PREPARED", 1) },
            { 135, new AcomFault(135, "NO ANTENNA SETTINGS PREPARED", 1) },
            { 136, new AcomFault(136, "ATU CAN NOT BE RE-TUNED UNTIL RF POWER IS PRESENT", 1) },
            { 137, new AcomFault(137, "ANTENNA CAN NOT BE CHANGED UNTIL RF POWER IS PRESENT", 1) },
            { 138, new AcomFault(138, "ATU TUNING CYCLE UNSUCCESSFUL", 1) },
            { 139, new AcomFault(139, "ATU MEMORY FAIL", 1) },
            { 144, new AcomFault(144, "BIAS_1A = [d]V SHOULD BE BETWEEN L_TH V AND H_TH V.IF OK SELECT OFF", 1) },
            { 145, new AcomFault(145, "BIAS_1B = [d]V SHOULD BE BETWEEN L_TH V AND H_TH V.IF OK SELECT OFF", 1) },
            { 146, new AcomFault(146, "BIAS_1C = [d]V SHOULD BE BETWEEN L_TH V AND H_TH V.IF OK SELECT OFF", 1) },
            { 147, new AcomFault(147, "BIAS_1D = [d]V SHOULD BE BETWEEN L_TH V AND H_TH V.IF OK SELECT OFF", 1) },
            { 148, new AcomFault(148, "BIAS_2A = [d]V SHOULD BE BETWEEN L_TH V AND H_TH V.IF OK SELECT OFF", 1) },
            { 149, new AcomFault(149, "BIAS_2B = [d]V SHOULD BE BETWEEN L_TH V AND H_TH V.IF OK SELECT OFF", 1) },
            { 150, new AcomFault(150, "BIAS_2C = [d]V SHOULD BE BETWEEN L_TH V AND H_TH V.IF OK SELECT OFF", 1) },
            { 151, new AcomFault(151, "BIAS_2D = [d]V SHOULD BE BETWEEN L_TH V AND H_TH V.IF OK SELECT OFF", 1) },
            { 152, new AcomFault(152, "BIAS_1A = [d]V SHOULD BE BELOW H_TH V", 1) },
            { 153, new AcomFault(153, "BIAS_1B = [d]V SHOULD BE BELOW H_TH V", 1) },
            { 154, new AcomFault(154, "BIAS_1C = [d]V SHOULD BE BELOW H_TH V", 1) },
            { 155, new AcomFault(155, "BIAS_1D = [d]V SHOULD BE BELOW H_TH V", 1) },
            { 156, new AcomFault(156, "BIAS_2A = [d]V SHOULD BE BELOW H_TH V", 1) },
            { 157, new AcomFault(157, "BIAS_2B = [d]V SHOULD BE BELOW H_TH V", 1) },
            { 158, new AcomFault(158, "BIAS_2C = [d]V SHOULD BE BELOW H_TH V", 1) },
            { 159, new AcomFault(159, "BIAS_2D = [d]V SHOULD BE BELOW H_TH V", 1) },
            { 160, new AcomFault(160, "ATU / ASEL DC - INPUT VOLTAGE TOO HIGH", 3) },
            { 161, new AcomFault(161, "ATU / ASEL DC - INPUT VOLTAGE TOO LOW", 3) },
            { 162, new AcomFault(162, "ATU / ASEL INTERNAL + 5V TOO LOW", 3) },
            { 163, new AcomFault(163, "ATU / ASEL INTERNAL + 5V TOO HIGH", 3) },
            { 164, new AcomFault(164, "ANTENNA VOLTAGE TOO HIGH: REDUCE POWER", 2) },
            { 165, new AcomFault(165, "ANTENNA VOLTAGE TOO HIGH: ATU / ASEL IS OFF DUE TO DAMAGE RISK", 3) },
            { 166, new AcomFault(166, "ANTENNA CURRENT TOO HIGH: REDUCE POWER", 2) },
            { 167, new AcomFault(167, "ANTENNA CURRENT TOO HIGH: ATU / ASEL IS OFF DUE TO DAMAGE RISK", 3) },
            { 168, new AcomFault(168, "ANTENNA REFLECTED POWER TOO HIGH: ATU / ASEL DAMAGE RISK", 2) },
            { 169, new AcomFault(169, "ANTENNA REFLECTED POWER TOO HIGH: ATU / ASEL IS OFF DUE TO DAMAGE RISK", 3) },
            { 170, new AcomFault(170, "ATU / ASEL RF - INPUT POWER TOO HIGH: DAMAGE RISK", 2) },
            { 171, new AcomFault(171, "ATU / ASEL RF - INPUT POWER TOO HIGH: TURNED OFF DUE TO DAMAGE RISK", 3) },
            { 172, new AcomFault(172, "ANTENNA SWR TOO HIGH: ATU / ASEL DAMAGE RISK", 2) },
            { 173, new AcomFault(173, "ANTENNA SWR TOO HIGH: ATU / ASEL DAMAGE RISK", 1) },
            { 174, new AcomFault(174, "ATU / ASEL TEMPERATURE TOO HIGH: TURNED OFF DUE TO DAMAGE RISK", 3) },
            { 175, new AcomFault(175, "ATU / ASEL TEMPERATURE TOO LOW: TURNED OFF DUE TO DAMAGE RISK", 3) },
        };
        public static AcomFault Fault(int code)
        {
            AcomFault f; if (faults.TryGetValue(code, out f)) return f;
            return new AcomFault(code, "DEFAUT " + code, 2);
        }
        public static int FaultCount { get { return faults.Count; } }
    }
}
