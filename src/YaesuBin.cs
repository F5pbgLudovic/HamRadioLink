using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace HamRadioLink
{
    // Yaesu à protocole binaire de 5 octets (FT-817, FT-818, FT-857, FT-897) : le moteur parle un « CAT texte » simple, Y5Link le traduit en trames
    //   P1 P2 P3 P4 CMD  (réponses sans en-tête, de longueur fixe selon la commande).
    // Texte (chaque commande finit par « ; ») :
    //   écriture : FAnnnnnnnnn (Hz, multiple de 10) · MDxx (mode) · TX0/TX1 · LK0/LK1 · SP0/SP1 · CL0/CL1 · VS (bascule VFO A/B)
    //   lecture  : FA; MD; (commande 03) · SM; BY; (E7 : S-mètre, squelch) · TX; PO; SW; (F7 : émission, puissance, SWR élevé)
    // Ajouts (rapport recherche-xiegu-anciens-tci.md) :
    //   écriture : CTxx (0A : mode CTCSS/DCS, xx = premier octet) · RPxx (09 : shift relais 89 simplex / 09 - / 49 +) · CF±dddd (F5 : décalage CLAR en Hz, ±9990) ·
    //              PF (8F : extinction) · SA0/SA1 (8E / 4E : satellite du FT-847)
    //   lecture  : EBaaaab (BB : EEPROM à l'adresse aaaa, bit b → réponse « EBaaaab:0; » ; LECTURE SEULE, jamais d'écriture d'EEPROM) ·
    //              S5; P5; (E7 / F7 du FT-847 : 5 bits) · FL; ML; TL; (FT-650 unidirectionnel : dernière fréquence / mode / état d'émission envoyés, rien n'est lu sur le fil)
    public static class Y5
    {
        public const string Modes = "LSB=00,USB=01,CW=02,CW-R=03,AM=04,FM=08,FM-N=88,DIG=0A,PKT FM=0C";        // FT-817/818/857/897 : valeurs d'écriture seulement (06 = WFM ne s'écrit pas)
        public const string Modes847 = "LSB=00,USB=01,CW=02,CW-R=03,AM=04,FM=08,CW-N=82,CWR-N=83,AM-N=84,FM-N=88";   // manuel FT-847 p.94
        // opcodes permis dans une trame brute : commandes d'écriture documentées par les manuels FT-817ND / FT-857D / FT-847 (verrou ou CAT, mode, CLAR, split, relais, CTCSS, DCS, satellite) ; ni BB / BC (EEPROM), ni allumage
        public const string RawOps = ",00,80,01,02,82,05,85,07,08,88,09,0A,0B,0C,11,17,1A,1B,1C,21,27,2A,2B,2C,4A,4E,8A,8E,81,8F,F5,F9,FA,";
        public const string Modes650 = "LSB=00,USB=01,CW=02,AM=04,FM=08,LSB 2.2 kHz=40,LSB 2.0 kHz=80,LSB 1.8 kHz=C0,USB 2.2 kHz=41,USB 2.0 kHz=81,USB 1.8 kHz=C1,CW 1.2 kHz=42,CW 600 Hz=82,CW 300 Hz=C2,AM ÉTROIT=84,FM ÉTROIT=88";      // FT-650 : manuel p.30, table « Bandwidth & Mode Codes (WM) » (pas de CW-R)
        public static string BcdFreq(long hz) { string d = (hz / 10).ToString(CultureInfo.InvariantCulture).PadLeft(8, '0'); return Hex(d); }
        // « 01425000 » → 4 caractères (un par octet)
        public static string Hex(string h) { StringBuilder sb = new StringBuilder(); for (int i = 0; i + 1 < h.Length; i += 2) sb.Append((char)Convert.ToInt32(h.Substring(i, 2), 16)); return sb.ToString(); }
        public static string Frame(string p4hex, int cmd) { return Hex(p4hex) + (char)cmd; }
        public static string FromBcd(string s, int n) { StringBuilder sb = new StringBuilder(); for (int i = 0; i < n; i++) sb.Append(((int)s[i]).ToString("X2")); return sb.ToString(); }

        // texte → trame ; read = nature de la réponse attendue (' ' = aucune), len = longueur de cette réponse. null = commande inconnue.
        public static string Encode(string tok, out char read, out int len)
        {
            read = ' '; len = 0; Match m;
            if ((m = Regex.Match(tok, @"^FA(\d{9})$")).Success) return BcdFreq(long.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture)) + (char)0x01;
            if ((m = Regex.Match(tok, @"^MD([0-9A-F]{2})$")).Success) return Frame(m.Groups[1].Value + "000000", 0x07);
            if (tok == "FA") { read = 'F'; len = 5; return Frame("00000000", 0x03); }
            if (tok == "MD") { read = 'M'; len = 5; return Frame("00000000", 0x03); }
            if (tok == "SM") { read = 'S'; len = 1; return Frame("00000000", 0xE7); }
            if (tok == "BY") { read = 'B'; len = 1; return Frame("00000000", 0xE7); }
            if (tok == "TX") { read = 'T'; len = 1; return Frame("00000000", 0xF7); }
            if (tok == "PO") { read = 'P'; len = 1; return Frame("00000000", 0xF7); }
            if (tok == "SW") { read = 'W'; len = 1; return Frame("00000000", 0xF7); }
            if (tok == "CU") { read = 'c'; len = 1; return Frame("00000000", 0xE7); }      // E7 bit 6 : code CTCSS / DCS non reconnu (manuel FT-857D p.116 note 3)
            if (tok == "DO") { read = 'd'; len = 1; return Frame("00000000", 0xE7); }      // E7 bit 5 : discriminateur hors centre
            if (tok == "F1") { read = 'g'; len = 5; return Frame("00000000", 0x13); }      // FT-847 : lecture du VFO RX satellite (13) puis du VFO TX satellite (23)
            if (tok == "M1") { read = 'h'; len = 5; return Frame("00000000", 0x13); }
            if (tok == "F2") { read = 'i'; len = 5; return Frame("00000000", 0x23); }
            if (tok == "M2") { read = 'j'; len = 5; return Frame("00000000", 0x23); }
            if ((m = Regex.Match(tok, @"^F([12])(\d{9})$")).Success) return BcdFreq(long.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture)) + (char)(m.Groups[1].Value == "1" ? 0x11 : 0x21);
            if ((m = Regex.Match(tok, @"^M([12])([0-9A-F]{2})$")).Success) return Frame(m.Groups[2].Value + "000000", m.Groups[1].Value == "1" ? 0x17 : 0x27);
            // trame brute « X » + 4 octets de paramètres + opcode, en hexadécimal, dans l'ordre d'envoi (tonalités, DCS, offset relais, CAT ON/OFF...) ; seulement les opcodes de RawOps : jamais d'écriture d'EEPROM
            if ((m = Regex.Match(tok, @"^X([0-9A-F]{8})([0-9A-F]{2})$")).Success) { if (RawOps.IndexOf("," + m.Groups[2].Value + ",") < 0) return null; return Frame(m.Groups[1].Value, Convert.ToInt32(m.Groups[2].Value, 16)); }
            if (tok == "S5") { read = 's'; len = 1; return Frame("00000000", 0xE7); }
            if (tok == "P5") { read = 'p'; len = 1; return Frame("00000000", 0xF7); }
            if ((m = Regex.Match(tok, @"^EB([0-9A-F]{4})([0-7])$")).Success) { read = 'E'; len = 2; return Frame(m.Groups[1].Value + "0000", 0xBB); }
            // EC : lecture d'EEPROM FT-857/897 : adresse paire demandée (sources publiques ft857.c : addr & 0xFE), l'octet voulu est le 1er ou le 2e de la réponse selon la parité
            if ((m = Regex.Match(tok, @"^EC([0-9A-F]{4})([0-7])$")).Success) { read = 'E'; len = 2; return Frame((Convert.ToInt32(m.Groups[1].Value, 16) & 0xFFFE).ToString("X4") + "0000", 0xBB); }
            if ((m = Regex.Match(tok, @"^CT([0-9A-F]{2})$")).Success) return Frame(m.Groups[1].Value + "000000", 0x0A);
            if ((m = Regex.Match(tok, @"^RP([0-9A-F]{2})$")).Success) return Frame(m.Groups[1].Value + "000000", 0x09);
            if ((m = Regex.Match(tok, @"^CF([+-])(\d{4})$")).Success) return Frame((m.Groups[1].Value == "-" ? "FF" : "00") + "00" + ClarDigits(m.Groups[2].Value), 0xF5);
            switch (tok)
            {
                case "TX1": return Frame("00000000", 0x08); case "TX0": return Frame("00000000", 0x88);
                case "LK1": return Frame("00000000", 0x00); case "LK0": return Frame("00000000", 0x80);
                case "SP1": return Frame("00000000", 0x02); case "SP0": return Frame("00000000", 0x82);
                case "CL1": return Frame("00000000", 0x05); case "CL0": return Frame("00000000", 0x85);
                case "VS": return Frame("00000000", 0x81);
                case "PF": return Frame("00000000", 0x8F);
                case "PN": return Frame("00000000", 0x00) + Frame("00000000", 0x0F);      // allumage FT-817/818 : 5 octets factices puis 0F (manuel FT-817ND p.73 note 6)
                case "SA1": return Frame("00000000", 0x4E); case "SA0": return Frame("00000000", 0x8E);
            }
            return null;
        }
        // CLAR F5 : P3-P4 = BCD de |décalage| / 10 sur 4 chiffres (12,34 kHz = « 12 34 » dans le manuel du FT-817, sources publiques ft817.c : |rit| / 10)
        static string ClarDigits(string dddd) { int hz = int.Parse(dddd, CultureInfo.InvariantCulture); if (hz > 9990) hz = 9990; return (hz / 10).ToString(CultureInfo.InvariantCulture).PadLeft(4, '0'); }
        public static int Smeter(int n) { n &= 0x0F; return n <= 9 ? n * 120 / 9 : 120 + (n - 9) * 121 / 6; }   // 0-15 du poste → 0-241 (S9 = 120)
        // FT-847 (sources publiques ft847.c) : 5 bits ; n < 4 : -54 + 2n dB ; 4 <= n < 20 : -48 + 3(n-3) ; au-delà 5(n-19) (dB par rapport à S9) → échelle du programme
        public static int Smeter847(int n)
        {
            n &= 0x1F; int db = n < 4 ? -54 + 2 * n : (n < 20 ? -48 + 3 * (n - 3) : 5 * (n - 19));
            int s = db <= 0 ? (int)Math.Round(120 + db * 120.0 / 54) : (int)Math.Round(120 + db * 121.0 / 60); return Math.Max(0, Math.Min(241, s));
        }
        public static string Decode(char kind, string b) { return Decode(kind, b, null); }
        // réponse binaire → texte ; arg = jeton demandé (lecture d'EEPROM : adresse et bit)
        public static string Decode(char kind, string b, string arg)
        {
            switch (kind)
            {
                case 's': return "SM" + Smeter847(b[0]) + ";";
                case 'p': return "PO" + (b[0] & 0x1F) + ";";
                case 'E': { Match m = Regex.Match(arg ?? "", @"^E([BC])([0-9A-F]{4})([0-7])$"); if (!m.Success || b.Length < 2) return ""; int bit = m.Groups[3].Value[0] - '0'; int ix = m.Groups[1].Value == "C" ? Convert.ToInt32(m.Groups[2].Value, 16) & 1 : 0; return "EB" + m.Groups[2].Value + bit + ":" + ((b[ix] >> bit) & 1) + ";"; }
                case 'F': { long hz = long.Parse(FromBcd(b, 4), CultureInfo.InvariantCulture) * 10; return "FA" + hz.ToString(CultureInfo.InvariantCulture).PadLeft(9, '0') + ";"; }
                case 'M': return "MD" + ((int)b[4]).ToString("X2") + ";";
                case 'S': return "SM" + Smeter(b[0]) + ";";
                case 'B': return "BY" + ((b[0] & 0x80) == 0 ? "1" : "0") + ";";        // bit 7 : 1 = squelch fermé
                case 'T': return "TX" + ((b[0] & 0x80) == 0 ? "1" : "0") + ";";        // bit 7 : 0 = en émission
                case 'P': return "PO" + (b[0] & 0x0F) + ";";
                case 'W': return "SW" + ((b[0] & 0x40) != 0 ? "1" : "0") + ";";        // bit 6 : SWR élevé
                case 'c': return "CU" + ((b[0] & 0x40) != 0 ? "1" : "0") + ";";
                case 'd': return "DO" + ((b[0] & 0x20) != 0 ? "1" : "0") + ";";
                case 'g': case 'i': { long hz = long.Parse(FromBcd(b, 4), CultureInfo.InvariantCulture) * 10; return (kind == 'g' ? "F1" : "F2") + hz.ToString(CultureInfo.InvariantCulture).PadLeft(9, '0') + ";"; }
                case 'h': case 'j': return (kind == 'h' ? "M1" : "M2") + ((int)b[4]).ToString("X2") + ";";
            }
            return "";
        }
    }

    // Liaison : texte du moteur ↔ trames de 5 octets
    public class Y5Link : ILink, IWrap
    {
        public ILink Inner { get { return inner; } }
        class Pend { public char K; public int Len; public long T; public string Arg; }
        string lastFa = "FA000000000;", lastMd = "MD01;", lastTx = "TX0;";      // FT-650 unidirectionnel : FL; ML; TL; répondent avec la dernière valeur envoyée, sans rien lire sur le fil
        readonly ILink inner; readonly StringBuilder rx = new StringBuilder(); readonly Queue<Pend> q = new Queue<Pend>(); readonly object lk = new object();
        readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
        public event Action<string> Data;
        public string Name { get { return inner.Name + " · Yaesu 5 octets"; } }
        public int Baud { get { return inner.Baud; } }
        public Y5Link(ILink inner) { this.inner = inner; }
        public int Settle;      // ms d'attente après l'ouverture du port (poste qui redémarre quand le port s'ouvre : octets parasites et fausse émission au démarrage)
        public bool Open(out string err) { inner.Data += OnRaw; if (inner.Open(out err)) { if (Settle > 0) { System.Threading.Thread.Sleep(Settle); lock (lk) { rx.Length = 0; q.Clear(); } } return true; } inner.Data -= OnRaw; return false; }
        public void Close() { inner.Data -= OnRaw; inner.Close(); }
        void Stale() { lock (lk) { while (q.Count > 0 && clock.ElapsedMilliseconds - q.Peek().T > 1800) { q.Dequeue(); rx.Length = 0; } } }
        public void Send(string s)
        {
            Stale();
            foreach (string t in s.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string tk = t.Trim().ToUpperInvariant();
                if (tk == "FL" || tk == "ML" || tk == "TL")
                {
                    string loc = tk == "FL" ? lastFa : (tk == "ML" ? lastMd : lastTx); if (loc.Length > 0 && Data != null) Data(loc); continue;
                }
                char rd; int len; string fr = Y5.Encode(tk, out rd, out len); if (fr == null) continue;
                if (tk.Length == 11 && tk.StartsWith("FA")) lastFa = tk + ";"; else if (tk.Length == 4 && tk.StartsWith("MD")) lastMd = tk + ";"; else if (tk == "TX1" || tk == "TX0") lastTx = tk + ";";
                if (rd != ' ')
                    lock (lk)
                    {   // les réponses n'ont pas de nom : une question ne part qu'une fois la précédente répondue (250 ms au plus) ; sans réponse, l'attente est oubliée au lieu de décaler toutes les lectures suivantes
                        long t0 = clock.ElapsedMilliseconds; while (q.Count > 0) { int left = (int)(250 - (clock.ElapsedMilliseconds - t0)); if (left <= 0) break; System.Threading.Monitor.Wait(lk, left); }
                        if (q.Count > 0) { q.Clear(); rx.Length = 0; }
                        Pend p = new Pend(); p.K = rd; p.Len = len; p.T = clock.ElapsedMilliseconds; p.Arg = tk; q.Enqueue(p);
                    }
                inner.Send(fr);
            }
        }
        void OnRaw(string s)
        {
            StringBuilder o = new StringBuilder();
            lock (lk)
            {
                Stale(); rx.Append(s);
                while (q.Count > 0 && rx.Length >= q.Peek().Len) { Pend p = q.Dequeue(); string b = rx.ToString(0, p.Len); rx.Remove(0, p.Len); o.Append(Y5.Decode(p.K, b, p.Arg)); }
                if (q.Count == 0) { rx.Length = 0; System.Threading.Monitor.PulseAll(lk); }      // rien n'est attendu : octets parasites
            }
            if (o.Length > 0 && Data != null) Data(o.ToString());
        }
    }

    // Poste simulé sur le fil (essais de Y5Link) : décode les trames de 5 octets et les passe au simulateur texte
    public class Y5WireLink : ILink
    {
        public readonly YaesuSim Sim; readonly StringBuilder rx = new StringBuilder(); public event Action<string> Data;
        public string Name { get { return "Poste Yaesu 5 octets simulé (fil)"; } }
        public int Baud { get { return 9600; } }
        public Y5WireLink(YaesuSim sim) { Sim = sim; }
        public bool Open(out string err) { err = null; return true; }
        public void Close() { }
        string Ask(string t) { return Sim.Input(t + ";"); }
        static string Val(string r) { Match m = Regex.Match(r, @"^[A-Z]{2}(\d+);$"); return m.Success ? m.Groups[1].Value : "0"; }
        public void Send(string s)
        {
            StringBuilder o = new StringBuilder(); rx.Append(s);
            while (rx.Length >= 5)
            {
                string f = rx.ToString(0, 5); rx.Remove(0, 5); int cmd = f[4]; string p = Y5.FromBcd(f, 4);
                switch (cmd)
                {
                    case 0x01: Ask("FA" + (long.Parse(p, CultureInfo.InvariantCulture) * 10).ToString(CultureInfo.InvariantCulture).PadLeft(9, '0')); break;
                    case 0x03: { string fa = Ask("FA"), md = Ask("MD"); if (fa.Length >= 12 && md.Length >= 5) o.Append(Y5.Hex((long.Parse(Val(fa)) / 10).ToString().PadLeft(8, '0'))).Append((char)Convert.ToInt32(md.Substring(2, 2), 16)); } break;
                    case 0x07: Ask("MD" + p.Substring(0, 2)); break;
                    case 0x08: Ask("TX1"); break; case 0x88: Ask("TX0"); break;
                    case 0x80: if (Sim.Def.Fk != "ft847") Ask("LK0"); else Ask("X" + p + "80"); break;
                    case 0x02: Ask("SP1"); break; case 0x82: Ask("SP0"); break;
                    case 0x05: Ask("CL1"); break; case 0x85: Ask("CL0"); break;
                    case 0x81: Ask("VS"); break;
                    case 0xE7: { bool w5 = Sim.Def.Fk == "ft847"; int n = w5 ? Y5Inv847(int.Parse(Val(Ask("S5")))) : Y5Inv(int.Parse(Val(Ask("SM")))); bool busy = Val(Ask("BY")) == "1"; int ex = w5 ? 0 : (Val(Ask("CU")) == "1" ? 0x40 : 0) | (Val(Ask("DO")) == "1" ? 0x20 : 0); o.Append((char)(n | (busy ? 0x80 : 0) | ex)); } break;
                    case 0x11: case 0x21: Ask("F" + (cmd == 0x11 ? "1" : "2") + (long.Parse(p, CultureInfo.InvariantCulture) * 10).ToString(CultureInfo.InvariantCulture).PadLeft(9, '0')); break;
                    case 0x17: case 0x27: Ask("M" + (cmd == 0x17 ? "1" : "2") + p.Substring(0, 2)); break;
                    case 0x13: case 0x23: { string d = cmd == 0x13 ? "1" : "2"; string fa = Ask("F" + d), md = Ask("M" + d); if (fa.Length >= 12 && md.Length >= 5) o.Append(Y5.Hex((long.Parse(fa.Substring(2, fa.Length - 3)) / 10).ToString().PadLeft(8, '0'))).Append((char)Convert.ToInt32(md.Substring(2, 2), 16)); } break;
                    case 0x00: if (p == "00000000" && Sim.Def.Fk != "ft847") { Ask("LK1"); } else Ask("X" + p + "00"); break;
                    case 0x0F: Ask("PN"); break;
                    case 0xF7:
                        if (Sim.Def.Fk == "ft847") { bool tx5 = Val(Ask("TX")) == "1"; int po5 = int.Parse(Val(Ask("P5"))); o.Append((char)((tx5 ? 0 : 0x80) | (po5 & 0x1F))); }
                        else { bool tx = Val(Ask("TX")) == "1"; int po = int.Parse(Val(Ask("PO"))); bool sw = Val(Ask("SW")) == "1"; o.Append((char)((tx ? 0 : 0x80) | (sw ? 0x40 : 0) | (po & 0x0F))); }
                        break;
                    case 0x0A: Ask("CT" + p.Substring(0, 2)); break;
                    case 0x09: Ask("RP" + p.Substring(0, 2)); break;
                    case 0x8F: Ask("PF"); break;
                    case 0x4E: Ask("SA1"); break; case 0x8E: Ask("SA0"); break;
                    case 0xF5: { int v = int.Parse(p.Substring(4, 4), CultureInfo.InvariantCulture) * 10; if (p.Substring(0, 2) == "FF") v = -v; Ask("CF" + (v < 0 ? "-" : "+") + Math.Abs(v).ToString().PadLeft(4, '0')); } break;
                    case 0xBB:
                        {
                            string ad = p.Substring(0, 4); int bv = 0;
                            if (Sim.Def.Fk == "ft857" || Sim.Def.Fk == "ft897")
                            {
                                // FT-857/897 : l'adresse demandée doit être paire, la réponse donne les octets adresse et adresse + 1
                                int av = Convert.ToInt32(ad, 16), b0 = 0, b1 = 0; bool any = false; if ((av & 1) != 0) Sim.Bad.Add("EEPROM FT-857/897 : adresse impaire demandée " + ad);
                                for (int k = 0; k < 2; k++)
                                {
                                    string a = (av + k).ToString("X4"); if (a != "0068" && a != "008D") continue; any = true; int v = 0;
                                    for (int bit = 0; bit < 8; bit++) { string r = Ask("EC" + a + bit); int ix = r.IndexOf(':'); if (ix > 0 && r.Length > ix + 1 && r[ix + 1] == '1') v |= 1 << bit; }
                                    if (k == 0) b0 = v; else b1 = v;
                                }
                                if (!any) Ask("EC" + ad + "0");
                                o.Append((char)b0).Append((char)b1);
                            }
                            else
                            {
                                for (int bit = 0; bit < 8; bit++) { string r = Ask("EB" + ad + bit); int ix = r.IndexOf(':'); if (ix > 0 && r.Length > ix + 1 && r[ix + 1] == '1') bv |= 1 << bit; }
                                o.Append((char)bv).Append((char)0);
                            }
                        }
                        break;
                    default: if (Y5.RawOps.IndexOf("," + cmd.ToString("X2") + ",") >= 0) Ask("X" + p + cmd.ToString("X2")); else Sim.Bad.Add("octet de commande inconnu " + cmd.ToString("X2")); break;
                }
            }
            if (o.Length > 0 && Data != null) Data(o.ToString());
        }
        static int Y5Inv(int scaled) { for (int n = 0; n < 16; n++) if (Y5.Smeter(n) >= scaled) return n; return 15; }
        static int Y5Inv847(int scaled) { for (int n = 0; n < 32; n++) if (Y5.Smeter847(n) >= scaled) return n; return 31; }
    }

    // Poste simulé (texte) : formats stricts
    public class Y5Sim
    {
        readonly RadioDef Def; readonly List<string> Bad, Seen; readonly Dictionary<string, string> S; public int Count;
        bool Demo() { return Def.Fk == "rocket" && Program.DemoSim; }      // démonstration du Rocket : S-mètre et puissance qui bougent
        public Y5Sim(RadioDef def, List<string> bad, List<string> seen, Dictionary<string, string> s)
        {
            Def = def; Bad = bad; Seen = seen; S = s;
            S["fa"] = "14074000"; S["md"] = "01"; S["tx"] = "0"; S["lk"] = "0"; S["sp"] = "0"; S["cl"] = "0"; S["vs"] = "0"; S["sm"] = def.Fk == "ft847" ? "19" : "9"; S["po"] = "0"; S["sw"] = "0"; S["by"] = "1";
            S["vf"] = "0"; S["cr"] = "0"; S["cx"] = "0"; S["tu"] = "0"; S["sa"] = "0"; S["ct"] = "8A"; S["rp"] = "89"; S["cf"] = "0"; S["pf"] = "0"; S["al"] = "40";
            S["f1"] = "145800000"; S["f2"] = "435200000"; S["m1"] = "01"; S["m2"] = "01"; S["cu"] = "0"; S["do"] = "0"; S["fb"] = "7100000"; S["sr"] = "20"; S["vc"] = "130"; S["ic"] = "30"; S["mi"] = "40";
        }
        readonly StringBuilder buf = new StringBuilder();
        public string Input(string s)
        {
            StringBuilder o = new StringBuilder();
            lock (buf)
            {
                buf.Append(s);
                while (true)
                {
                    string all = buf.ToString(); int i = all.IndexOf(';'); if (i < 0) { if (buf.Length > 200) buf.Length = 0; break; }
                    string cmd = all.Substring(0, i).Trim(); buf.Remove(0, i + 1); if (cmd.Length == 0) continue;
                    Count++; if (Seen.Count < 4000) Seen.Add(cmd + ";"); o.Append(One(cmd));
                }
            }
            return o.ToString();
        }
        string Fail(string c) { Bad.Add(c + ";"); return "?;"; }
        // codes de mode (ids hexadécimaux) déclarés par le profil d'un ancien poste : « LSB=00,USB=01,... » -> « 00|01|... »
        static string LegModeIds(LM lm) { List<string> l = new List<string>(); foreach (string e in lm.Modes.Split(',')) { int i = e.LastIndexOf('='); if (i >= 0) l.Add(e.Substring(i + 1)); } return string.Join("|", l.ToArray()); }
        string One(string c)
        {
            Match m;
            if ((m = Regex.Match(c, @"^FA(\d{9})$")).Success)
            {
                long hz = long.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture); if (hz < 100000 || hz > Def.MaxFreq || hz % 10 != 0) return Fail(c);
                S["fa"] = hz.ToString(CultureInfo.InvariantCulture); return "";
            }
            if ((m = Regex.Match(c, @"^MD([0-9A-F]{2})$")).Success)
            {
                string okm = Def.Fk == "ft847" ? "00|01|02|03|04|08|82|83|84|88" : Def.Fk == "ft650" ? "00|01|02|04|08|40|41|42|80|81|82|84|88|C0|C1|C2" : Def.Fk == "rocket" ? "00|01|02" : Def.Bin ? "00|01|02|03|04|08|88|0A|0C" : (Def.Leg != null ? LegModeIds(Def.Leg) : "00|01|02|03|04|06|08|0A|0C");
                if (!Regex.IsMatch(m.Groups[1].Value, "^(" + okm + ")$")) return Fail(c);
                S["md"] = m.Groups[1].Value; return "";
            }
            if ((m = Regex.Match(c, @"^(TX|LK|SP|CL|VF|CR|CX|TU|SA)([01])$")).Success) { S[m.Groups[1].Value.ToLowerInvariant()] = m.Groups[2].Value; return ""; }
            if ((m = Regex.Match(c, @"^CT([0-9A-F]{2})$")).Success) { S["ct"] = m.Groups[1].Value; return ""; }
            if ((m = Regex.Match(c, @"^RP([0-9A-F]{1,2})$")).Success) { S["rp"] = m.Groups[1].Value; return ""; }
            if ((m = Regex.Match(c, @"^CF([+-])(\d{4})$")).Success)
            {
                int v = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture); if (v > 9990 || v % 10 != 0) return Fail(c);
                S["cf"] = (m.Groups[1].Value == "-" ? -v : v).ToString(CultureInfo.InvariantCulture); return "";
            }
            if ((m = Regex.Match(c, @"^E([BC])([0-9A-F]{4})([0-7])$")).Success)
            {
                // EEPROM en lecture seule : adresses des FT-817/818 (VFO 0055 bit 0, split 007A bit 7, lecture EB) et FT-857/897 (VFO 0068 bit 0, split 008D bit 7, lecture alignée EC)
                bool f817 = Def.Fk == "ft817" || Def.Fk == "ft818" || Def.Fk == "rocket", f857 = Def.Fk == "ft857" || Def.Fk == "ft897"; if (!f817 && !f857) return Fail(c);
                if (m.Groups[1].Value == "C" ? !f857 : (f857 && m.Groups[2].Value == "008D")) return Fail(c);      // 857/897 : adresse impaire seulement par EC
                string ad = m.Groups[2].Value, va = f817 ? "0055" : "0068", sa = f817 ? "007A" : "008D"; int bit = m.Groups[3].Value[0] - '0'; if (ad != va && ad != sa) return Fail(c);
                string val = ad == va && bit == 0 ? S["vs"] : (ad == sa && bit == 7 ? S["sp"] : "0"); return "EB" + ad + bit + ":" + val + ";";
            }
            if ((m = Regex.Match(c, @"^F([12])(\d{9})$")).Success)
            {
                if (Def.Fk != "ft847") return Fail(c);
                long hz = long.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture); if (hz < 100000 || hz > Def.MaxFreq || hz % 10 != 0) return Fail(c);
                S["f" + m.Groups[1].Value] = hz.ToString(CultureInfo.InvariantCulture); return "";
            }
            if ((m = Regex.Match(c, @"^M([12])([0-9A-F]{2})$")).Success)
            {
                if (Def.Fk != "ft847" || !Regex.IsMatch(m.Groups[2].Value, "^(00|01|02|03|04|08|82|83|84|88)$")) return Fail(c);
                S["m" + m.Groups[1].Value] = m.Groups[2].Value; return "";
            }
            if ((m = Regex.Match(c, @"^(FX|FY|FO)(\d{9})$")).Success)
            {
                string fop = m.Groups[1].Value == "FX" ? "1E" : m.Groups[1].Value == "FY" ? "2E" : "F9"; if (Def.Leg == null || Def.Leg.Kind != 2 || !Def.Leg.RawHas(fop)) return Fail(c);
                long hz = long.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture); if (hz < 100000 || hz > Def.MaxFreq || hz % 10 != 0) return Fail(c);
                S["x" + fop] = hz.ToString(CultureInfo.InvariantCulture); return "";
            }
            if ((m = Regex.Match(c, @"^FB(\d{9})$")).Success)
            {
                if (Def.Leg == null || !Def.Leg.VfoB) return Fail(c);
                long hz = long.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture); if (hz < 100000 || hz > Def.MaxFreq || hz % 10 != 0) return Fail(c);
                S["fb"] = hz.ToString(CultureInfo.InvariantCulture); return "";
            }
            if ((m = Regex.Match(c, @"^X([0-9A-F]{8})([0-9A-F]{2})$")).Success)
            {
                string op = m.Groups[2].Value; bool okx = Def.Leg != null ? Def.Leg.RawHas(op) : Y5.RawOps.IndexOf("," + op + ",") >= 0; if (!okx) return Fail(c);
                S["x" + op] = m.Groups[1].Value; return "";
            }
            if (Def.Leg != null) { char rs; int ri, rk; if (Def.Leg.Reads(c, out rs, out ri, out rk)) { string k = c.ToLowerInvariant(); return c + (S.ContainsKey(k) ? S[k] : "1") + ";"; } }
            switch (c)
            {
                case "PN": S["pf"] = "0"; return "";
                case "F1": case "F2": if (Def.Fk != "ft847") return Fail(c); return c + S[c.ToLowerInvariant()].PadLeft(9, '0') + ";";
                case "M1": case "M2": if (Def.Fk != "ft847") return Fail(c); return c + S[c.ToLowerInvariant()] + ";";
                case "CU": case "DO": if (Def.Leg != null) return Fail(c); return c + S[c.ToLowerInvariant()] + ";";
                case "FB": if (Def.Leg == null || !Def.Leg.VfoB) return Fail(c); return "FB" + S["fb"].PadLeft(9, '0') + ";";
                case "SR": case "VC": case "IC": case "MI": if (Def.Leg == null || Def.Leg.MeterKind == 0) return Fail(c); return c + S[c.ToLowerInvariant()] + ";";
                case "VS": S["vs"] = S["vs"] == "0" ? "1" : "0"; return "";
                case "TG": return "";
                case "PF": S["pf"] = "1"; return "";
                case "FA": return "FA" + S["fa"].PadLeft(9, '0') + ";";
                case "MD": return "MD" + S["md"] + ";";
                case "FL": return "FA" + S["fa"].PadLeft(9, '0') + ";";
                case "ML": return "MD" + S["md"] + ";";
                case "TL": return "TX" + S["tx"] + ";";
                case "SM": return "SM" + Y5.Smeter(Demo() ? 2 + (int)(5 * (1 + Math.Sin(Environment.TickCount / 900.0))) : int.Parse(S["sm"])) + ";";
                case "S5": return "SM" + Y5.Smeter847(int.Parse(S["sm"])) + ";";
                case "BY": return "BY" + (S["tx"] == "1" ? "0" : S["by"]) + ";";
                case "TX": return "TX" + S["tx"] + ";";
                case "PO": return "PO" + (S["tx"] == "1" ? (Demo() ? (7 + (int)(4 * Math.Sin(Environment.TickCount / 500.0))).ToString() : "8") : "0") + ";";
                case "P5": return "PO" + (S["tx"] == "1" ? "16" : "0") + ";";
                case "SW": return "SW" + S["sw"] + ";";
                case "AL": return "AL" + S["al"] + ";";
                case "SP": case "VF": case "LK": case "CR": case "CX": case "TU": return c + S[c.ToLowerInvariant()] + ";";
            }
            return Fail(c);
        }
    }

    public static partial class Radios
    {
        class YM { public string Key, Name; public long Max; public int Baud = 9600; public YM(string k, string n, long max) { Key = k; Name = n; Max = max; } public YM(string k, string n, long max, int baud) { Key = k; Name = n; Max = max; Baud = baud; } }
        static List<YM> Y5Models()
        {
            List<YM> l = new List<YM>();
            l.Add(new YM("ft817", "FT-817 / FT-817ND", 470000000)); l.Add(new YM("ft818", "FT-818 / FT-818ND", 470000000));
            l.Add(new YM("ft857", "FT-857 / FT-857D", 470000000)); l.Add(new YM("ft897", "FT-897 / FT-897D", 470000000));
            l.Add(new YM("ft847", "FT-847", 470000000, 57600)); l.Add(new YM("ft650", "FT-650", 56000000, 4800)); l.Add(new YM("rocket", "Rocket (F5RCT)", 30000000, 38400));
            return l;
        }
        public static RadioDef Y5ByKey(string key) { foreach (YM m in Y5Models()) if (m.Key == key) return Yaesu5(m); return null; }
        static List<RadioDef> Y5All() { List<RadioDef> l = new List<RadioDef>(); foreach (YM m in Y5Models()) l.Add(Yaesu5(m)); return l; }

        const string Y5Bands = "1.8=001840000,3.5=003573000,7=007074000,10=010136000,14=014074000,18=018100000,21=021074000,24.9=024915000,28=028074000,50=050313000,144=144300000,430=433000000";

        // touches de bande utilisables : seules celles dont la fréquence type est dans la couverture du poste
        static string BandsFor(long max, long min)
        {
            List<string> l = new List<string>(); foreach (string p in Y5Bands.Split(',')) { long f = long.Parse(p.Substring(p.IndexOf('=') + 1)); if (f <= max && f >= min) l.Add(p); } return string.Join(",", l.ToArray());
        }
        static RadioDef Yaesu5(YM m)
        {
            bool k847 = m.Key == "ft847", k650 = m.Key == "ft650", fam = !k847 && !k650, k817 = m.Key == "ft817" || m.Key == "ft818" || m.Key == "rocket";
            string va = k817 ? "0055" : "0068", sa = k817 ? "007A" : "008D";        // EEPROM : VFO actif (bit 0), split (bit 7) ; lecture seule
            RadioDef r = new RadioDef(); r.Key = m.Key; r.Name = (m.Key == "rocket" ? "" : "Yaesu ") + m.Name; r.Bin = true; r.Stop2 = m.Key != "rocket"; r.DefBaud = m.Baud; r.FreqDigits = 9; r.MaxFreq = m.Max; r.IdCmd = k650 ? "FL;" : "FA;"; r.IdAnswer = ""; r.Init = "";
            if (fam) r.Notes.Add("protocole binaire 5 octets traduit par la liaison ; fréquence, mode (FM-N 88 ; WFM ne s'écrit pas), PTT, verrouillage, CLAR (marche + décalage F5), VFO A/B et SPLIT lus dans l'EEPROM (lecture seule, BB), CTCSS / DCS (0A), shift relais (09), extinction (8F), S-mètre, puissance, SWR élevé ; d'après le manuel du FT-817ND (p.73-74) et sources publiques ; NON ajoutés faute de source sûre : mètre TX BD (ordre des demi-octets en désaccord entre sources), fréquence de tonalité 0B, offset relais F9, allumage 0F ; rien n'est essayé sur un vrai poste ; tout se corrige par clic droit");
            else if (k847) r.Notes.Add("protocole binaire 5 octets (sources publiques ft847.c, manuel FT-847 p.94-95 partiel) : fréquence, mode (CW-N 82, CWR-N 83, AM-N 84, FM-N 88), PTT, satellite (4E / 8E, sans relecture), CTCSS / DCS et shift relais du récepteur principal ; S-mètre et puissance sur 5 bits ; PAS de LOCK (00 / 80 = CAT ON / OFF), de SPLIT, de CLAR ni de A/B sur ce poste ; rien n'est essayé sur un vrai poste ; tout se corrige par clic droit");
            else r.Notes.Add("FT-650 : d'après les sources publiques (ft847.c) le poste est UNIDIRECTIONNEL, il ne répond à aucune lecture : HamRadioLink affiche la dernière fréquence, le dernier mode et le dernier état d'émission envoyés (rien n'est lu sur le fil) ; AUCUN manuel CAT disponible : modes limités aux six communs, ni S-mètre, ni puissance, ni LOCK / SPLIT / CLAR ; à vérifier sur le poste, tout se corrige par clic droit");
            if (fam) r.Notes.Add("Ajouts d'après les manuels FT-817ND (p.72-73) et FT-857D (p.114-116) : tonalité CTCSS (0B), code DCS (0C), décalage relais (F9), CLAR à zéro, voyants E7 (code CTCSS / DCS non reconnu, discriminateur hors centre)" + (k817 ? ", allumage (0F, FT-817 / 818 seulement)" : "") + ". NON commandable par CAT : gains AF / RF, squelch, SHIFT, NB, NOTCH, DSP, AGC, ATT / IPO, VOX, puissance, bande (par la fréquence), mémoires (écriture), menus (seul l'EEPROM les contient : non documenté, jamais écrit par le programme).");
            if (k847) r.Notes.Add("Ajouts d'après le manuel FT-847 p.91-93 : VFO RX et TX du mode satellite (fréquence, mode, CTCSS / DCS, tonalité ; opcodes 11 / 17 / 13 / 1A / 1B et 21 / 27 / 23 / 2A / 2B), tonalité (0B), code DCS (0C), décalage relais (F9) du VFO principal. NON commandable par CAT : gains AF / RF, squelch, SHIFT, NB, DSP, AGC, ATT, puissance, mémoires, menus.");
            Bld b = new Bld(r); Ctl c;
            b.Frame("f_pwr", "ÉMISSION", 10, 124, 210, 330);
            c = b.Tog("ptt", "ÉMISSION (PTT)", 24, 152, 182, 60, "TX{v};", k650 ? "TL;" : "TX;", @"^TX(?<v>[01]);$", "1", "0"); c.Accent = "red"; c.Period = 250;
            if (fam)
            {
                b.Tog("lock", "LOCK", 24, 226, 182, 50, "LK{v};", "", "").Hint = "Verrouillage du poste (00 / 80) ; l'état n'est pas relu : le poste ne le renvoie pas.";
                if (k817) { c = b.Act("pwroff", "ALIM OFF", 24, 290, 182, 50, "PF;"); c.Accent = "red"; c.Hint = "Éteint le poste (commande 8F ; manuel FT-817ND p.72-73)."; }      // FT-857 / FT-897 : 8F absent des manuels (17 opcodes), proposé seulement dans le catalogue Ajouter
                if (k817) { c = b.Act("pwron", "ALIM ON", 24, 354, 182, 50, "PN;"); c.Accent = "green"; c.Hint = "Allumage (commande 0F précédée de 5 octets factices ; manuel FT-817ND p.73 note 6). À NE PAS utiliser avec des piles alcalines ni le pack FNB-85 (avertissement du manuel). Rien n'est essayé sur un vrai poste."; }
            }
            b.Frame("f_scr", "ÉCRAN", 230, 124, 1010, 330);
            b.Freq("fa", "VFO SÉLECTIONNÉ", 244, 150, 986, 150, "FA{v:9};", k650 ? "FL;" : "FA;", @"^FA(?<v>\d{9});$", "md0", "amber").Hint = k650 ? "9 chiffres en Hz ; le FT-650 ne répond pas : dernière fréquence envoyée." : "9 chiffres en Hz ; le poste travaille par pas de 10 Hz (le dernier chiffre est arrondi par la liaison).";
            if (!k650)
            {
                b.Meter("sm", "S", 244, 310, 986, 34, 241, k847 ? "S5;" : "SM;", @"^SM(?<v>\d+);$", "s", false).Hint = k847 ? "Octet E7 (bits 0-4 : 0 à 31, dB par rapport à S9 d'après les sources publiques) converti : 0 = S0, 120 = S9, 241 = S9+60 dB." : "Octet E7 (bits 0-3 : 0 à 15) converti : 0 = S0, 120 = S9, 241 = S9+60 dB.";
                b.Meter("po", "PO", 244, 350, 986, 34, k847 ? 31 : 15, k847 ? "P5;" : "PO;", @"^PO(?<v>\d+);$", "pct", true).Hint = k847 ? "Octet F7 (bits 0-4 : 0 à 31), relu seulement en émission." : "Octet F7 (bits 0-3 : 0 à 15), relu seulement en émission.";
                b.LedRd("l_busy", "SQUELCH", 244, 400, 140, 30, "BY;", @"^BY(?<v>[01]);$", "green");
            }
            b.Led("l_tx", "TX", k650 ? 244 : 396, 400, 110, 30, "ptt", "1", "red");
            if (fam) b.LedRd("l_swr", "SWR ÉLEVÉ", 518, 400, 160, 30, "SW;", @"^SW(?<v>[01]);$", "red");
            if (fam) { b.LedRd("l_cu", "CTCSS/DCS NON RECONNU", 690, 400, 230, 30, "CU;", @"^CU(?<v>[01]);$", "amber").Hint = "Octet E7, bit 6 (1 = code CTCSS / DCS reçu différent ; manuel FT-857D p.116 note 3)."; b.LedRd("l_do", "DISCRI HORS CENTRE", 932, 400, 200, 30, "DO;", @"^DO(?<v>[01]);$", "amber").Hint = "Octet E7, bit 5 (1 = discriminateur hors centre, FM seulement ; manuel FT-857D p.116 note 3)."; }
            if (fam || k847)
            {
                const int rx = 1264; bool f857 = m.Key == "ft857" || m.Key == "ft897";
                b.Frame("f_vfo", "VFO", 1250, 124, 600, fam ? 240 : 84);
                if (fam)
                {
                    b.Tog("split", "SPLIT", rx, 152, 108, 44, "SP{v};", (k817 ? "EB" : "EC") + sa + "7;", @"^EB" + sa + @"7:(?<v>[01]);$").Hint = "Commande 02 / 82 ; l'état est relu dans l'EEPROM du poste (adresse " + sa + ", bit 7), en lecture seule.";
                    b.Act("swap", "A ⇄ B", rx + 116, 152, 108, 44, "VS;").Hint = "Commande 81 (bascule A/B) ; le voyant VFO B se lit dans l'EEPROM (adresse " + va + ", bit 0).";
                    b.Tog("clar", "CLAR", rx + 232, 152, 108, 44, "CL{v};", "", "").Hint = "Commande 05 / 85 (marche / arrêt) ; le décalage se règle avec le bouton CLAR Hz.";
                    b.LedRd("l_vb", "VFO B", rx + 348, 152, 108, 44, (k817 ? "EB" : "EC") + va + "0;", @"^EB" + va + @"0:(?<v>[01]);$", "amber").Hint = "Lu dans l'EEPROM du poste (adresse " + va + ", bit 0 : 0 = VFO A, 1 = VFO B), en lecture seule.";
                }
                else b.Tog("sat", "SATELLITE", rx, 152 - 0, 108, 44, "SA{v};", "", "").Hint = "Commande 4E (marche) / 8E (arrêt) ; le poste ne renvoie pas l'état (manuel FT-847 p.92).";
                if (fam) { c = b.Knob("clarf", "CLAR Hz", rx, 212, 120, 130, -9990, 9990, "CF{v:+4};", "", "", "hz"); c.Step = 10; c.Hint = "Commande F5 : décalage CLAR de -9990 à +9990 Hz par pas de 10 Hz (P3-P4 = |décalage| / 10 en BCD, manuel FT-817 p.74 et sources publiques) ; le poste ne le renvoie pas."; }
                if (fam) { c = FaceKit.Act(b, "clar0", "CLAR 0", "CF+0000;", "Commande F5 avec un décalage nul : remet le décalage du CLAR à zéro."); c.X = rx + 140; c.Y = 212; }
                // cadre « TONALITÉ / RELAIS » : commandes à paramètre du manuel (CTCSS, DCS, shift et décalage relais)
                FGrp g = new FGrp("f_tone", "TONALITÉ / DCS / RELAIS");
                string ctItems = f857 ? "OFF=8A,CTCSS ENCODEUR=4A,CTCSS ENC+DEC=2A,CTCSS DÉCODEUR=3A,DCS ENC+DEC=0A,DCS DÉCODEUR=0B,DCS ENCODEUR=0C" : (k847 ? "OFF=8A,CTCSS ENCODEUR=4A,CTCSS ENC+DEC=2A,DCS=0A" : "OFF=8A,CTCSS ENCODEUR=4A,CTCSS ENC+DEC=2A,DCS=0A");
                c = b.Cho("ctcss", "CTCSS / DCS (mode)", 0, 0, 282, 56, ctItems, "CT{v};", "", ""); c.Hint = (f857 ? "Commande 0A (manuel FT-857D p.115) : 8A arrêt, 4A encodeur CTCSS, 2A encodeur + décodeur CTCSS, 3A décodeur CTCSS, 0A DCS encodeur + décodeur, 0B décodeur DCS, 0C encodeur DCS" : "Commande 0A : 8A arrêt, 4A encodeur, 2A encodeur + décodeur CTCSS, 0A DCS (manuel " + (k847 ? "FT-847 p.92" : "FT-817ND p.72") + ")") + " ; l'état n'est pas relu."; g.L.Add(c);
                if (fam)
                {
                    c = FaceKit.Cho(b, "tone", "TONALITÉ CTCSS", Y5T.ItemsBcdTone(), f857 ? "X{v}{v}0B;" : "X{v}00000B;", "Commande 0B : fréquence de tonalité en BCD (88,5 Hz = 08 85) ; " + (f857 ? "TX et RX identiques (P1P2 = TX, P3P4 = RX ; manuel FT-857D p.115)" : "P1P2 (manuel FT-817ND p.72-73)") + " ; l'état n'est pas relu."); g.L.Add(c);
                    c = FaceKit.Cho(b, "dcs", "CODE DCS", Y5T.ItemsBcdDcs(), f857 ? "X{v}{v}0C;" : "X{v}00000C;", "Commande 0C : code DCS en BCD (023 = 00 23) ; " + (f857 ? "TX et RX identiques (P1P2 = TX, P3P4 = RX)" : "P1P2") + " ; l'état n'est pas relu."); g.L.Add(c);
                }
                else
                {
                    c = FaceKit.Cho(b, "tone", "TONALITÉ CTCSS", Y5T.ItemsTone847(), "X{v}0000000B;", "Commande 0B, octet D1 de la table de la p.93 du manuel FT-847 ; l'état n'est pas relu."); g.L.Add(c);
                    c = FaceKit.Cho(b, "dcs", "CODE DCS", Y5T.ItemsBcdDcs(), "X{v}00000C;", "Commande 0C, deux chiffres BCD (07 54 = DCS 754 ; manuel FT-847 p.92) ; l'état n'est pas relu."); g.L.Add(c);
                }
                c = b.Cho("rpt", "SHIFT RELAIS", 0, 0, 282, 56, "SIMPLEX=89,RELAIS -=09,RELAIS +=49", "RP{v};", "", ""); c.Hint = "Commande 09 : 89 simplex, 09 shift négatif, 49 shift positif (FM) ; l'état n'est pas relu."; g.L.Add(c);
                c = FaceKit.Cho(b, "rpto", "DÉCALAGE RELAIS", "100 kHz=00010000,500 kHz=00050000,600 kHz=00060000,1.6 MHz=00160000,2.0 MHz=00200000,5.0 MHz=00500000,7.6 MHz=00760000", "X{v}F9;", "Commande F9 : décalage en pas de 10 Hz sur 8 chiffres BCD (00 06 00 00 = 600 kHz ; l'exemple du manuel FT-817ND, 05 43 21 00 = 5,4321 MHz, est incohérent avec celui du FT-847, 00 50 00 00 = 5 MHz) ; l'état n'est pas relu."); g.L.Add(c);
                List<FGrp> gs = new List<FGrp>(); gs.Add(g); FaceKit.Pack(b, gs, new FaceKit.Col(1250, 600, fam ? 374 : 94 + 124, 900));
                if (k847)
                {
                    // satellite : VFO RX (opcodes 11 / 17 / 13 / 1A / 1B / 1C) et VFO TX (21 / 27 / 23 / 2A / 2B / 2C), manuel FT-847 p.92
                    for (int sv = 1; sv <= 2; sv++)
                    {
                        string nm = sv == 1 ? "RX" : "TX"; string o = sv == 1 ? "1" : "2"; FGrp sg = new FGrp("f_sat" + sv, "SATELLITE : VFO " + nm); string rd = (sv == 1 ? "13" : "23");
                        c = b.Freq("f" + sv, "VFO " + nm + " SATELLITE", 0, 0, 382, 80, "F" + sv + "{v:9};", "F" + sv + ";", "^F" + sv + "(?<v>[0-9]{9});$", "m" + sv, "amber"); c.Hint = "Opcode " + (sv == 1 ? "11" : "21") + " (écriture) et " + rd + " (lecture) du manuel FT-847 p.92 : fréquence du VFO " + nm + " du mode satellite."; c.Period = 400; sg.L.Add(c);
                        c = b.Cho("m" + sv, "MODE " + nm, 0, 0, 186, 56, Y5.Modes847, "M" + sv + "{v};", "M" + sv + ";", "^M" + sv + "(?<v>[0-9A-F]{2});$"); c.Period = 1500; c.Hint = "Opcode " + (sv == 1 ? "17" : "27") + " / " + rd + " : mode du VFO " + nm + " satellite."; sg.L.Add(c);
                        c = b.Cho("ct" + sv, "CTCSS / DCS " + nm, 0, 0, 186, 56, "OFF=8A,CTCSS ENCODEUR=4A,CTCSS ENC+DEC=2A,DCS=0A", "X{v}000000" + (sv == 1 ? "1A" : "2A") + ";", "", ""); c.Hint = "Opcode " + (sv == 1 ? "1A" : "2A") + " : mode CTCSS / DCS du VFO " + nm + " satellite (manuel FT-847 p.92) ; l'état n'est pas relu."; sg.L.Add(c);
                        c = b.Cho("tn" + sv, "TONE " + nm, 0, 0, 186, 56, Y5T.ItemsTone847(), "X{v}000000" + (sv == 1 ? "1B" : "2B") + ";", "", ""); c.Hint = "Opcode " + (sv == 1 ? "1B" : "2B") + " : tonalité CTCSS du VFO " + nm + " satellite ; l'état n'est pas relu."; sg.L.Add(c);
                        List<FGrp> sl = new List<FGrp>(); sl.Add(sg); FaceKit.Pack(b, sl, new FaceKit.Col(sv == 1 ? 10 : 430, 410, 664, 930));
                    }
                }
            }
            if (k650)
            {
                // FT-650 (manuel p.30) : CTCSS (option FTS-8) et rappel de mémoire ; le poste ne répond à rien
                List<FGrp> g6 = new List<FGrp>(); FGrp q = new FGrp("f_tone", "CTCSS (option FTS-8) / MÉMOIRE"); g6.Add(q);
                FaceKit.Cho(b, "ctcss", "CTCSS (mode)", "OFF=8A,ÉMISSION SEULE=4A,ÉMISSION + RÉCEPTION=0A", "X00000000{v};", "Commandes 8A / 4A / 0A (manuel FT-650 p.30) : coupe le CTCSS, l'active en émission seule ou en émission + squelch ; nécessite l'option FTS-8 ; l'état n'est pas relu.").Rd(q);
                string t6 = ""; for (int i = 0; i < Y5T.ToneMp.Length; i++) { if (t6.Length > 0) t6 += ","; t6 += Y5T.ToneMp[i] + " Hz=" + (0x3E - i).ToString("X2"); }
                t6 += ",067.0 Hz (décodeur Q faible)=1D,071.9 Hz (Q faible)=1C,074.4 Hz (Q faible)=1B,077.0 Hz (Q faible)=1A,079.7 Hz (Q faible)=19,082.5 Hz (Q faible)=18,085.4 Hz (Q faible)=17,088.5 Hz (Q faible)=16,091.5 Hz (Q faible)=15";
                FaceKit.Cho(b, "tone", "TONALITÉ CTCSS", t6, "X{v}000000FA;", "Commande FA (p.30) : code de la tonalité (table « CTCSS Tone Code Table » ; les tonalités écrites avec un zéro devant sont les décodeurs à Q faible) ; l'état n'est pas relu.").Rd(q);
                string mm6 = ""; for (int i = 1; i <= 99; i++) { if (mm6.Length > 0) mm6 += ","; mm6 += "MÉMOIRE " + i + "=" + i.ToString("X2"); }
                mm6 += ",L1=64,L2=65,U1=66,U2=67,P1=68,P2=69";
                FaceKit.Cho(b, "mrec", "RAPPEL MÉMOIRE", mm6, "X{v}00000081;", "Commande 81 « Recall Memory » (p.30) : C = 01 à 63h pour les mémoires 1 à 99, 64h à 69h pour L1, L2, U1, U2, P1, P2 ; rappel seulement (la commande C1 « VFO > M » écrit une mémoire : non envoyée).").Rd(q);
                FaceKit.Pack(b, g6, new FaceKit.Col(1250, 600, 124, 454));
            }
            b.Frame("f_mode", "BANDE / MODE", 10, 464, 830, 190);
            c = b.Row("band", "BANDE", 24, 490, 802, 52, 1, BandsFor(m.Max, 0), "FA{v};", "", ""); c.Hint = "Chaque touche envoie la fréquence type de la bande au VFO entouré de jaune ; elle s'allume d'après sa fréquence.";
            c = b.Row("md0", "MODE", 24, 550, 802, 90, 2, k847 ? Y5.Modes847 : (k650 ? Y5.Modes650 : (m.Key == "rocket" ? "LSB=00,USB=01,CW=02" : Y5.Modes)), "MD{v};", k650 ? "ML;" : "MD;", @"^MD(?<v>[0-9A-F]{2});$"); c.Period = 1500;
            b.Frame("f_dial", "VFO", 850, 464, 340, 406); b.Dial("dial", "VFO", 870, 492, 300, 300, "fa", "step");
            c = b.Cho("step", "PAS", 870, 800, 300, 56, "10 Hz=10,100 Hz=100,500 Hz=500,1 kHz=1000,5 kHz=5000,10 kHz=10000,100 kHz=100000", "", "", ""); c.Local = true;
            b.Fin();
            return r;
        }
    }
}
