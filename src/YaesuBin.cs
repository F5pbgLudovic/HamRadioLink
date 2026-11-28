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
        public const string Modes650 = "LSB=00,USB=01,CW=02,CW-R=03,AM=04,FM=08";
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
            }
            return "";
        }
    }

    // Liaison : texte du moteur ↔ trames de 5 octets
    public class Y5Link : ILink
    {
        class Pend { public char K; public int Len; public long T; public string Arg; }
        string lastFa = "FA000000000;", lastMd = "MD01;", lastTx = "TX0;";      // FT-650 unidirectionnel : FL; ML; TL; répondent avec la dernière valeur envoyée, sans rien lire sur le fil
        readonly ILink inner; readonly StringBuilder rx = new StringBuilder(); readonly Queue<Pend> q = new Queue<Pend>(); readonly object lk = new object();
        readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
        public event Action<string> Data;
        public string Name { get { return inner.Name + " · Yaesu 5 octets"; } }
        public int Baud { get { return inner.Baud; } }
        public Y5Link(ILink inner) { this.inner = inner; }
        public bool Open(out string err) { inner.Data += OnRaw; if (inner.Open(out err)) return true; inner.Data -= OnRaw; return false; }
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
                if (rd != ' ') lock (lk) { Pend p = new Pend(); p.K = rd; p.Len = len; p.T = clock.ElapsedMilliseconds; p.Arg = tk; q.Enqueue(p); }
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
                if (q.Count == 0) rx.Length = 0;      // rien n'est attendu : octets parasites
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
                    case 0x00: Ask("LK1"); break; case 0x80: Ask("LK0"); break;
                    case 0x02: Ask("SP1"); break; case 0x82: Ask("SP0"); break;
                    case 0x05: Ask("CL1"); break; case 0x85: Ask("CL0"); break;
                    case 0x81: Ask("VS"); break;
                    case 0xE7: { bool w5 = Sim.Def.Key == "ft847"; int n = w5 ? Y5Inv847(int.Parse(Val(Ask("S5")))) : Y5Inv(int.Parse(Val(Ask("SM")))); bool busy = Val(Ask("BY")) == "1"; o.Append((char)(n | (busy ? 0x80 : 0))); } break;
                    case 0xF7:
                        if (Sim.Def.Key == "ft847") { bool tx5 = Val(Ask("TX")) == "1"; int po5 = int.Parse(Val(Ask("P5"))); o.Append((char)((tx5 ? 0 : 0x80) | (po5 & 0x1F))); }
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
                            if (Sim.Def.Key == "ft857" || Sim.Def.Key == "ft897")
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
                    default: Sim.Bad.Add("octet de commande inconnu " + cmd.ToString("X2")); break;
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
        public Y5Sim(RadioDef def, List<string> bad, List<string> seen, Dictionary<string, string> s)
        {
            Def = def; Bad = bad; Seen = seen; S = s;
            S["fa"] = "14074000"; S["md"] = "01"; S["tx"] = "0"; S["lk"] = "0"; S["sp"] = "0"; S["cl"] = "0"; S["vs"] = "0"; S["sm"] = def.Key == "ft847" ? "19" : "9"; S["po"] = "0"; S["sw"] = "0"; S["by"] = "1";
            S["vf"] = "0"; S["cr"] = "0"; S["cx"] = "0"; S["tu"] = "0"; S["sa"] = "0"; S["ct"] = "8A"; S["rp"] = "89"; S["cf"] = "0"; S["pf"] = "0"; S["al"] = "40";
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
                string okm = Def.Key == "ft847" ? "00|01|02|03|04|08|82|83|84|88" : Def.Key == "ft650" ? "00|01|02|03|04|08" : Def.Bin ? "00|01|02|03|04|08|88|0A|0C" : "00|01|02|03|04|06|08|0A|0C";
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
                bool f817 = Def.Key == "ft817" || Def.Key == "ft818", f857 = Def.Key == "ft857" || Def.Key == "ft897"; if (!f817 && !f857) return Fail(c);
                if (m.Groups[1].Value == "C" ? !f857 : (f857 && m.Groups[2].Value == "008D")) return Fail(c);      // 857/897 : adresse impaire seulement par EC
                string ad = m.Groups[2].Value, va = f817 ? "0055" : "0068", sa = f817 ? "007A" : "008D"; int bit = m.Groups[3].Value[0] - '0'; if (ad != va && ad != sa) return Fail(c);
                string val = ad == va && bit == 0 ? S["vs"] : (ad == sa && bit == 7 ? S["sp"] : "0"); return "EB" + ad + bit + ":" + val + ";";
            }
            switch (c)
            {
                case "VS": S["vs"] = S["vs"] == "0" ? "1" : "0"; return "";
                case "TG": return "";
                case "PF": S["pf"] = "1"; return "";
                case "FA": return "FA" + S["fa"].PadLeft(9, '0') + ";";
                case "MD": return "MD" + S["md"] + ";";
                case "FL": return "FA" + S["fa"].PadLeft(9, '0') + ";";
                case "ML": return "MD" + S["md"] + ";";
                case "TL": return "TX" + S["tx"] + ";";
                case "SM": return "SM" + Y5.Smeter(int.Parse(S["sm"])) + ";";
                case "S5": return "SM" + Y5.Smeter847(int.Parse(S["sm"])) + ";";
                case "BY": return "BY" + (S["tx"] == "1" ? "0" : S["by"]) + ";";
                case "TX": return "TX" + S["tx"] + ";";
                case "PO": return "PO" + (S["tx"] == "1" ? "8" : "0") + ";";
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
            l.Add(new YM("ft847", "FT-847", 470000000, 57600)); l.Add(new YM("ft650", "FT-650", 56000000, 4800));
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
            bool k847 = m.Key == "ft847", k650 = m.Key == "ft650", fam = !k847 && !k650, k817 = m.Key == "ft817" || m.Key == "ft818";
            string va = k817 ? "0055" : "0068", sa = k817 ? "007A" : "008D";        // EEPROM : VFO actif (bit 0), split (bit 7) ; lecture seule
            RadioDef r = new RadioDef(); r.Key = m.Key; r.Name = "Yaesu " + m.Name; r.Bin = true; r.Stop2 = true; r.DefBaud = m.Baud; r.FreqDigits = 9; r.MaxFreq = m.Max; r.IdCmd = k650 ? "FL;" : "FA;"; r.IdAnswer = ""; r.Init = "";
            if (fam) r.Notes.Add("protocole binaire 5 octets traduit par la liaison ; fréquence, mode (FM-N 88 ; WFM ne s'écrit pas), PTT, verrouillage, CLAR (marche + décalage F5), VFO A/B et SPLIT lus dans l'EEPROM (lecture seule, BB), CTCSS / DCS (0A), shift relais (09), extinction (8F), S-mètre, puissance, SWR élevé ; d'après le manuel du FT-817ND (p.73-74) et sources publiques ; NON ajoutés faute de source sûre : mètre TX BD (ordre des demi-octets en désaccord entre sources), fréquence de tonalité 0B, offset relais F9, allumage 0F ; rien n'est essayé sur un vrai poste ; tout se corrige par clic droit");
            else if (k847) r.Notes.Add("protocole binaire 5 octets (sources publiques ft847.c, manuel FT-847 p.94-95 partiel) : fréquence, mode (CW-N 82, CWR-N 83, AM-N 84, FM-N 88), PTT, satellite (4E / 8E, sans relecture), CTCSS / DCS et shift relais du récepteur principal ; S-mètre et puissance sur 5 bits ; PAS de LOCK (00 / 80 = CAT ON / OFF), de SPLIT, de CLAR ni de A/B sur ce poste ; rien n'est essayé sur un vrai poste ; tout se corrige par clic droit");
            else r.Notes.Add("FT-650 : d'après les sources publiques (ft847.c) le poste est UNIDIRECTIONNEL, il ne répond à aucune lecture : HamRadioLink affiche la dernière fréquence, le dernier mode et le dernier état d'émission envoyés (rien n'est lu sur le fil) ; AUCUN manuel CAT disponible : modes limités aux six communs, ni S-mètre, ni puissance, ni LOCK / SPLIT / CLAR ; à vérifier sur le poste, tout se corrige par clic droit");
            Bld b = new Bld(r); Ctl c;
            b.Frame("f_pwr", "ÉMISSION", 10, 124, 210, 330);
            c = b.Tog("ptt", "ÉMISSION (PTT)", 24, 152, 182, 60, "TX{v};", k650 ? "TL;" : "TX;", @"^TX(?<v>[01]);$", "1", "0"); c.Accent = "red"; c.Period = 250;
            if (fam)
            {
                b.Tog("lock", "LOCK", 24, 226, 182, 50, "LK{v};", "", "").Hint = "Verrouillage du poste (00 / 80) ; l'état n'est pas relu : le poste ne le renvoie pas.";
                c = b.Act("pwroff", "ALIM OFF", 24, 290, 182, 50, "PF;"); c.Accent = "red"; c.Hint = "Éteint le poste (commande 8F). Pas de bouton d'allumage : la trame de réveil (FF x5 puis 0F) n'est pas assez sûre.";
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
            if (fam || k847)
            {
                const int rx = 1264;
                b.Frame("f_vfo", "VFO", 1250, 124, 600, 330);
                if (fam)
                {
                    b.Tog("split", "SPLIT", rx, 152, 108, 44, "SP{v};", (k817 ? "EB" : "EC") + sa + "7;", @"^EB" + sa + @"7:(?<v>[01]);$").Hint = "Commande 02 / 82 ; l'état est relu dans l'EEPROM du poste (adresse " + sa + ", bit 7), en lecture seule.";
                    b.Act("swap", "A ⇄ B", rx + 116, 152, 108, 44, "VS;").Hint = "Commande 81 (bascule A/B) ; le voyant VFO B se lit dans l'EEPROM (adresse " + va + ", bit 0).";
                    b.Tog("clar", "CLAR", rx + 232, 152, 108, 44, "CL{v};", "", "").Hint = "Commande 05 / 85 (marche / arrêt) ; le décalage se règle avec le bouton CLAR Hz.";
                    b.LedRd("l_vb", "VFO B", rx + 348, 152, 108, 44, (k817 ? "EB" : "EC") + va + "0;", @"^EB" + va + @"0:(?<v>[01]);$", "amber").Hint = "Lu dans l'EEPROM du poste (adresse " + va + ", bit 0 : 0 = VFO A, 1 = VFO B), en lecture seule.";
                }
                else b.Tog("sat", "SATELLITE", rx, 152, 108, 44, "SA{v};", "", "").Hint = "Commande 4E (marche) / 8E (arrêt) ; le poste ne renvoie pas l'état.";
                c = b.Cho("ctcss", "CTCSS / DCS", rx, 212, 280, 56, "OFF=8A,TONE ENC=4A,CTCSS ENC+DEC=2A,DCS=0A", "CT{v};", "", ""); c.Hint = "Commande 0A : 8A arrêt, 4A encodeur, 2A encodeur + décodeur CTCSS, 0A DCS ; l'état n'est pas relu. La fréquence de tonalité (0B) n'est pas gérée.";
                c = b.Cho("rpt", "SHIFT RELAIS", rx + 292, 212, 280, 56, "SIMPLEX=89,RELAIS -=09,RELAIS +=49", "RP{v};", "", ""); c.Hint = "Commande 09 : 89 simplex, 09 shift négatif, 49 shift positif (FM) ; l'état n'est pas relu.";
                if (fam) { c = b.Knob("clarf", "CLAR Hz", rx, 282, 120, 130, -9990, 9990, "CF{v:+4};", "", "", "hz"); c.Step = 10; c.Hint = "Commande F5 : décalage CLAR de -9990 à +9990 Hz par pas de 10 Hz (P3-P4 = |décalage| / 10 en BCD, manuel FT-817 p.74 et sources publiques) ; le poste ne le renvoie pas."; }
            }
            b.Frame("f_mode", "BANDE / MODE", 10, 464, 830, 190);
            c = b.Row("band", "BANDE", 24, 490, 802, 52, 1, BandsFor(m.Max, 0), "FA{v};", "", ""); c.Hint = "Chaque touche envoie la fréquence type de la bande au VFO sélectionné ; elle s'allume d'après la fréquence.";
            c = b.Row("md0", "MODE", 24, 550, 802, 90, 2, k847 ? Y5.Modes847 : (k650 ? Y5.Modes650 : Y5.Modes), "MD{v};", k650 ? "ML;" : "MD;", @"^MD(?<v>[0-9A-F]{2});$"); c.Period = 1500;
            b.Frame("f_dial", "ACCORD", 850, 464, 340, 406); b.Dial("dial", "VFO", 870, 492, 300, 300, "fa", "step");
            c = b.Cho("step", "PAS", 870, 800, 300, 56, "10 Hz=10,100 Hz=100,500 Hz=500,1 kHz=1000,5 kHz=5000,10 kHz=10000,100 kHz=100000", "", "", ""); c.Local = true;
            b.Fin();
            return r;
        }
    }
}
