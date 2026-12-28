using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace HamRadioLink
{
    // Anciens Yaesu à protocole binaire de 5 octets [P4 P3 P2 P1 CMD] avec lecture par « bloc d'état » :
    // FT-100, FT-600, FT-747GX, FT-757GXII, FT-840, FT-890, FT-900, FT-920 ; FT-990, FT-1000, FT-1000D, FT-1000MP et Mark-V ;
    // FT-767GX (échange avec écho et accusé) ; FT-757GX et FT-736R (le poste ne renvoie rien).
    // Les dispositions des blocs viennent de sources publiques : AUCUN manuel CAT n'a été vérifié, rien n'est essayé sur un vrai poste.
    // Le moteur parle son « CAT texte » habituel (FAnnnnnnnnn; MDxx; TX0; TX1; et les lectures FA; MD; TX;) ; YLegLink le traduit.
    public class LM
    {
        public string Key, Name, Modes, Send, Recv; public int Baud = 4800; public long Max = 30000000;
        public int Kind;                      // 0 = bloc d'état · 1 = FT-757GX (écriture seule) · 2 = FT-736R (écriture seule) · 3 = FT-767GX
        public int P1 = 0, Len, FOff, MOff, ModeMask = 0xFF; public char Fmt;   // lecture du bloc : P1 de la commande 10h, longueur, positions, codage de la fréquence
        public int TxMask, FlagP1 = -1, FlagLen, FlagByte;                       // émission : bit dans l'octet 0 du bloc, ou drapeaux FAh
        public bool CatPtt = true; public int ByteDelay, PostDelay = 20;
        // Ajouts (rapport recherche-xiegu-anciens-tci.md) : jetons texte pris en charge par la liaison et lectures d'état
        public string Cap = "";               // SP split · VF VFO A/B · LK verrou · CR CLAR RX · CX CLAR TX · TU tuner · TG lancer l'accord · RP shift relais · CT CTCSS (FT-736R)
        public string Rd = "";                // lectures d'état « JETON=SOURCE+OCTET:MASQUE » : F = drapeaux FA (FlagP1), B = bloc d'état ; ex. SP=F0:04,VF=B0:10
        public int MeterKind;                 // 1 = F7 du FT-1000MP (S) · 2 = F7 du FT-100 (S, Po, ALC) · 3 = S-mètre du FT-757GXII (10h P1=01) · 4 = FT-736R (E7 squelch, F7 S-mètre)
        public bool Rpt84;                    // shift relais par la commande 84 (FT-100, FT-990)
        public string Raw = "";               // opcodes permis dans une trame brute « X » + 10 chiffres hexadécimaux (5 octets dans l'ordre d'envoi), d'après les manuels ; jamais de commande d'écriture de mémoire
        public bool SplitInv;                 // FT-890 : le manuel donne SPLIT marche = T 0 (inversé par rapport aux autres)
        public bool VfoB;                     // lecture / écriture de la fréquence du VFO-B (10h U=3 : 2 x 16 octets, 8A)
        public bool RawHas(string op) { return ("," + Raw + ",").IndexOf("," + op + ",") >= 0; }
        public bool Has(string tok) { return ("," + Cap + ",").IndexOf("," + tok + ",") >= 0; }
        public bool Reads(string tok, out char src, out int idx, out int mask)
        {
            src = ' '; idx = 0; mask = 0;
            foreach (string e in Rd.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] kv = e.Split('='); if (kv[0] != tok) continue; src = kv[1][0]; string[] bm = kv[1].Substring(1).Split(':'); idx = int.Parse(bm[0], CultureInfo.InvariantCulture); mask = int.Parse(bm[1], NumberStyles.HexNumber); return true;
            }
            return false;
        }
        public bool TxReadable { get { return Kind == 0 && (TxMask != 0 || FlagP1 >= 0) || Kind == 3; } }
    }

    public static class LegCodec
    {
        public static Dictionary<int, int> Tab(string s)
        {
            Dictionary<int, int> d = new Dictionary<int, int>();
            foreach (string p in s.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries)) { string[] kv = p.Split('='); d[int.Parse(kv[0], NumberStyles.HexNumber)] = int.Parse(kv[1], NumberStyles.HexNumber); }
            return d;
        }
        static string Bcd4(long v) { string d = v.ToString(CultureInfo.InvariantCulture).PadLeft(8, '0'); if (d.Length > 8) d = d.Substring(d.Length - 8); StringBuilder sb = new StringBuilder(); for (int i = 0; i < 8; i += 2) sb.Append((char)(((d[i] - '0') << 4) | (d[i + 1] - '0'))); return sb.ToString(); }
        static string Rev(string s) { char[] c = s.ToCharArray(); Array.Reverse(c); return new string(c); }
        static long BcdVal(string b, int o, bool little) { long v = 0; for (int i = 0; i < 4; i++) { int x = b[little ? o + 3 - i : o + i]; v = v * 100 + ((x >> 4) & 15) * 10 + (x & 15); } return v; }
        static long U32(string b, int o) { return ((long)b[o] << 24) | ((long)b[o + 1] << 16) | ((long)b[o + 2] << 8) | b[o + 3]; }
        static string P32(long v) { return "" + (char)((v >> 24) & 255) + (char)((v >> 16) & 255) + (char)((v >> 8) & 255) + (char)(v & 255); }
        // fréquence lue dans un bloc d'état
        public static long GetFreq(LM m, string b)
        {
            int o = m.FOff;
            switch (m.Fmt)
            {
                case 'B': return BcdVal(b, o, false);
                case 'L': return BcdVal(b, o, true) * 10;
                case 'S': return BcdVal(b, o, false) * 10;
                case '3': return (((long)b[o] << 16) | ((long)b[o + 1] << 8) | b[o + 2]) * 10;
                case '4': return U32(b, o);
                case 'Q': return U32(b, o) * 5 / 4;
                default: return U32(b, o) * 10 / 16;
            }
        }
        // inverse : octets de la fréquence tels qu'ils sont dans le bloc
        public static string PutFreq(LM m, long hz)
        {
            switch (m.Fmt)
            {
                case 'B': return Bcd4(hz);
                case 'L': return Rev(Bcd4(hz / 10));
                case 'S': return Bcd4(hz / 10);
                case '3': { long v = hz / 10; return "" + (char)((v >> 16) & 255) + (char)((v >> 8) & 255) + (char)(v & 255); }
                case '4': return P32(hz);
                case 'Q': return P32(hz * 4 / 5);
                default: return P32(hz * 16 / 10);
            }
        }
        // commande « régler la fréquence » (5 octets)
        public static string FreqCmd(LM m, long hz)
        {
            if (m.Kind == 2) { string b = Bcd4((hz + 5) / 10); if (hz > 1200000000L) b = (char)((b[0] & 0x0F) | 0xC0) + b.Substring(1); return b + (char)0x01; }
            return Rev(Bcd4((hz + 5) / 10)) + (char)(m.Kind == 3 ? 0x08 : 0x0A);
        }
        public static long FromFreqCmd(LM m, string f)
        {
            if (m.Kind == 2) { string b = ((char)(f[0] & 0x0F)).ToString() + f.Substring(1, 3); long v = BcdVal(b, 0, false); long hz = v * 10; if ((f[0] & 0xC0) == 0xC0) hz += 1200000000L; return hz; }
            return BcdVal(f, 0, true) * 10;
        }
        public static string ModeCmd(LM m, int code)
        {
            if (m.Kind == 2) return "" + (char)code + (char)0 + (char)0 + (char)0 + (char)0x07;
            if (m.Kind == 3) return "" + (char)0 + (char)0 + (char)0 + (char)(0x10 + code) + (char)0x0A;
            return "" + (char)0 + (char)0 + (char)0 + (char)code + (char)0x0C;
        }
    }

    // Liaison : CAT texte du moteur ↔ ancien protocole binaire de 5 octets
    public class YLegLink : ILink, IWrap
    {
        public ILink Inner { get { return inner; } }
        public static bool NoDelay;      // essais : pas de pauses entre octets
        readonly ILink inner; readonly LM m; readonly StringBuilder rx = new StringBuilder(); readonly object lk = new object(), io = new object();
        readonly Dictionary<int, int> send, recv; readonly Stopwatch clock = Stopwatch.StartNew();
        string block; long blockT = -10000; long lastHz; string lastMode = "", lastTx = "0";
        string flags; long flagsT = -10000, meterT = -10000; string meterBlk; int meterFails; long meterOffT;      // drapeaux FA et mesures F7 en cache bref ; trois lectures de mesure sans réponse de suite : pause de 15 s (poste éteint un moment), puis nouvel essai
        public event Action<string> Data;
        public string Name { get { return inner.Name + " · " + m.Name; } }
        public int Baud { get { return inner.Baud; } }
        public YLegLink(ILink inner, LM m) { this.inner = inner; this.m = m; send = LegCodec.Tab(m.Send); recv = LegCodec.Tab(m.Recv); }
        public bool Open(out string err)
        {
            inner.Data += OnRaw; if (!inner.Open(out err)) { inner.Data -= OnRaw; return false; }
            if (m.Kind == 2) lock (io) Write("\0\0\0\0\0");     // CAT ON du FT-736R
            return true;
        }
        public void Close() { if (m.Kind == 2) { try { lock (io) Write("\u0080\u0080\u0080\u0080\u0080"); } catch { } } inner.Data -= OnRaw; inner.Close(); }
        void OnRaw(string s) { lock (lk) { rx.Append(s); Monitor.PulseAll(lk); } }
        void Pause(int ms) { if (!NoDelay && ms > 0) Thread.Sleep(ms); }
        void Write(string cmd)
        {
            if (m.ByteDelay == 0 || NoDelay) { inner.Send(cmd); return; }
            for (int i = 0; i < cmd.Length; i++) { inner.Send(cmd.Substring(i, 1)); Thread.Sleep(m.ByteDelay); }
        }
        string Take(int len, int min, int ms)
        {
            lock (lk)
            {
                int t0 = Environment.TickCount;
                while (rx.Length < len) { int left = ms - (Environment.TickCount - t0); if (left <= 0) break; Monitor.Wait(lk, left); }
                int n = Math.Min(len, rx.Length); if (n < min) { rx.Length = 0; return null; }
                string r = rx.ToString(0, n); rx.Remove(0, n); return r;
            }
        }
        string Cmd(int p1, int cmd, int len, int min)
        {
            lock (lk) rx.Length = 0;
            Write("" + (char)0 + (char)0 + (char)0 + (char)p1 + (char)cmd);
            if (len == 0) return null;
            return Take(len, min, 400 + len * 3 + (NoDelay ? 0 : 400));
        }
        // FT-767GX : commande, écho, accusé 0B, réponse renvoyée à l'envers
        string Exchange(string cmd, int replyLen)
        {
            lock (lk) rx.Length = 0; Write(cmd);
            string echo = Take(5, 5, 600); if (echo == null || echo != cmd) return null;
            Write("\0\0\0\0\u000B"); string r = Take(replyLen, replyLen, 800); if (r == null) return null;
            char[] c = r.ToCharArray(); Array.Reverse(c); return new string(c);
        }
        string Status767() { if (Exchange("\0\0\0\0\0", 86) == null) return null; return Exchange("\0\0\0\u0001\0", 86); }
        string Blk(bool cached)
        {
            long now = clock.ElapsedMilliseconds; if (cached && block != null && now - blockT < 500) return block;
            if (m.Kind == 3) block = Status767(); else block = Cmd(m.P1, 0x10, m.Len, Math.Max(m.FOff + 4, m.MOff + 1));
            blockT = clock.ElapsedMilliseconds; return block;
        }

        public void Send(string s)
        {
            foreach (string t in s.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string c = t.Trim().ToUpperInvariant(); string o = null; Match mm; char rs0; int ri0, rk0;
                lock (io)
                {
                    if ((mm = Regex.Match(c, @"^FA(\d{9})$")).Success) SetFreq(long.Parse(mm.Groups[1].Value, CultureInfo.InvariantCulture));
                    else if ((mm = Regex.Match(c, @"^MD([0-9A-F]{2})$")).Success) SetMode(mm.Groups[1].Value);
                    else if (c == "TX1" || c == "TX0") SetPtt(c == "TX1");
                    else if ((mm = Regex.Match(c, @"^(SP|VF|LK|CR|CX|TU)([01])$")).Success) SetOpt(mm.Groups[1].Value, int.Parse(mm.Groups[2].Value, CultureInfo.InvariantCulture));
                    else if (c == "TG") SetOpt("TG", 0);
                    else if ((mm = Regex.Match(c, @"^X([0-9A-F]{8})([0-9A-F]{2})$")).Success) { if (m.Kind == 3) { if (m.RawHas(mm.Groups[2].Value)) { string cmd3 = Y5.Hex(mm.Groups[1].Value) + Y5.Hex(mm.Groups[2].Value); if (!(cmd3[4] == 0x0A && (cmd3[3] == 0x60 || cmd3[3] == 0x70))) Status767Wrap(cmd3, Reply767(cmd3[4], cmd3[3])); } }      // jamais VFO > M (0A 60) ni échange VFO / mémoire (0A 70) : ils écrivent une mémoire
                        else if ((m.Kind == 0 || m.Kind == 2) && m.RawHas(mm.Groups[2].Value)) { Write(Y5.Hex(mm.Groups[1].Value) + Y5.Hex(mm.Groups[2].Value)); block = null; flags = null; Pause(m.PostDelay); } }
                    else if ((mm = Regex.Match(c, @"^(FX|FY|FO)(\d{9})$")).Success) { string fop = mm.Groups[1].Value == "FX" ? "1E" : mm.Groups[1].Value == "FY" ? "2E" : "F9"; if (m.Kind == 2 && m.RawHas(fop)) { Write(LegCodec.FreqCmd(m, long.Parse(mm.Groups[2].Value, CultureInfo.InvariantCulture)).Substring(0, 4) + (char)int.Parse(fop, NumberStyles.HexNumber)); Pause(m.PostDelay); } }      // FT-736R : fréquence RX / TX du duplex intégral (1E / 2E) et décalage relais (F9) : 8 chiffres BCD au pas de 10 Hz (manuel p.44-46)
                    else if ((mm = Regex.Match(c, @"^FB(\d{9})$")).Success) { if (m.VfoB) { Write(LegCodec.FreqCmd(m, long.Parse(mm.Groups[1].Value, CultureInfo.InvariantCulture)).Substring(0, 4) + (char)0x8A); block = null; Pause(m.PostDelay); } }
                    else if (c == "FB") o = ReadFreqB();
                    else if (m.Reads(c, out rs0, out ri0, out rk0)) o = ReadOpt(c);
                    else if ((mm = Regex.Match(c, @"^RP([0-2])$")).Success) SetOpt("RP", int.Parse(mm.Groups[1].Value, CultureInfo.InvariantCulture));
                    else if ((mm = Regex.Match(c, @"^CT([0-9A-F]{2})$")).Success) SetOpt("CT", int.Parse(mm.Groups[1].Value, NumberStyles.HexNumber));
                    else if (Regex.IsMatch(c, @"^(SP|VF|LK|CR|CX|TU)$")) o = ReadOpt(c);
                    else if (c == "SM" || c == "PO" || c == "AL" || c == "BY" || c == "SR" || c == "VC" || c == "IC" || c == "MI") o = ReadMeter(c);
                    else if (c == "FA") o = ReadFreq(); else if (c == "MD") o = ReadMode(); else if (c == "TX") o = ReadTx();
                }
                if (o != null && o.Length > 0 && Data != null) Data(o);
            }
        }
        // ---- ajouts : split, VFO A/B, verrou, CLAR, tuner, shift relais, CTCSS (jetons texte → trames) ; seulement pour les postes qui les déclarent dans LM.Cap
        static string F5(int p1, int cmd) { return "\0\0\0" + (char)p1 + (char)cmd; }
        void SetOpt(string tok, int v)
        {
            if (!m.Has(tok)) return; string f = null;
            if (m.Kind == 2)
            {
                if (tok == "SP") f = "\0\0\0\0" + (char)(v == 1 ? 0x0E : 0x8E);                                  // split / satellite plein duplex (FT-736R)
                else if (tok == "RP") f = "\0\0\0\0" + (char)(v == 0 ? 0x89 : (v == 1 ? 0x09 : 0x49));       // sens du décalage : l'opcode est le dernier octet : 09 moins, 49 plus ; simplex : le tableau du manuel écrit 88 (déjà PTT réception) : on envoie 89 comme les sources publiques
                else if (tok == "CT") f = "\0\0\0\0" + (char)v;                                              // CTCSS : l'opcode est le dernier octet : 4A encodeur, 0A encodeur + décodeur, 8A arrêt (manuel p.46)
            }
            else if (m.Kind == 3)
            {
                if (tok != "SP" && tok != "CR") return;     // FT-767GX : 0A 30 / 0A 40 sont des bascules : on lit l'état avant d'agir
                string b = Blk(false); if (b == null) return; int mask = tok == "SP" ? 0x08 : 0x40; if (((b[0] & mask) != 0) == (v == 1)) return;
                Status767Wrap(F5(tok == "SP" ? 0x30 : 0x40, 0x0A), 26); return;
            }
            else
            {
                switch (tok)
                {
                    case "SP": f = F5(m.SplitInv ? 1 - v : v, 0x01); break; case "VF": f = F5(v, 0x05); break; case "LK": f = F5(v, 0x04); break;
                    case "CR": f = F5(v, 0x09); break; case "CX": f = F5(0x80 | v, 0x09); break;
                    case "TU": f = F5(v, 0x81); break; case "TG": f = F5(0, 0x82); break; case "RP": f = F5(v, 0x84); break;
                }
            }
            if (f == null) return; Write(f); block = null; flags = null; Pause(m.PostDelay);
        }
        string ReadOpt(string tok)
        {
            char src; int idx, mask; if (!m.Reads(tok, out src, out idx, out mask)) return null;
            string b = src == 'F' ? Flags() : Blk(true); if (b == null || idx >= b.Length) return null;
            if (m.Key == "ft920" && tok == "SP") { int sv = b[idx] & 3; return "SP" + (sv == 1 || sv == 2 ? "1" : "0") + ";"; }      // FT-920 : bits 0-1 = 00 VFO A, 01 / 10 split, 11 VFO B (sources publiques ft920.c) : 11 n'est pas un split
            return tok + ((b[idx] & mask) != 0 ? "1" : "0") + ";";
        }
        string Flags()
        {
            long now = clock.ElapsedMilliseconds; if (flags != null && now - flagsT < 300) return flags;
            flags = m.FlagP1 >= 0 ? Cmd(m.FlagP1, 0xFA, m.FlagLen, m.FlagLen) : null; flagsT = clock.ElapsedMilliseconds; return flags;
        }
        // mesures F7 (FT-1000MP : S, FT-100 : S / Po / ALC), S-mètre du FT-757GXII, E7 / F7 du FT-736R : valeurs brutes du poste (0-255), sans étalonnage
        string ReadMeter(string tok)
        {
            if (m.MeterKind == 0) return null; string r = null; string s;
            if (meterFails >= 3) { if (clock.ElapsedMilliseconds - meterOffT < 15000) return null; meterFails = 2; }
            switch (m.MeterKind)
            {
                case 1:
                    {
                        int p1 = tok == "SM" ? 0 : tok == "PO" ? 0x80 : tok == "AL" ? 0x81 : tok == "SR" ? 0x85 : tok == "MI" ? 0x86 : tok == "IC" ? 0x83 : tok == "VC" ? 0x84 : -1;      // F7 du FT-1000MP : octet P1 = M (Mark-V p.96)
                        if (p1 < 0) return null; s = Cmd(p1, 0xF7, 5, 1); if (s != null) r = tok + (int)s[0] + ";";
                    }
                    break;
                case 5:
                    {
                        long now = clock.ElapsedMilliseconds; if (meterBlk == null || now - meterT > 120) { meterBlk = Cmd(0, 0xF7, 5, 4); meterT = clock.ElapsedMilliseconds; }      // FT-920 : F7 P1 = 00 : S/PO, ALC, tension, courant (note 12)
                        if (meterBlk != null) { int ix = tok == "SM" || tok == "PO" ? 0 : tok == "AL" ? 1 : tok == "VC" ? 2 : tok == "IC" ? 3 : -1; if (ix >= 0) r = tok + (int)meterBlk[ix] + ";"; else return null; }
                        else meterT = -10000;
                    }
                    break;
                case 2:
                    {
                        long now = clock.ElapsedMilliseconds; if (meterBlk == null || now - meterT > 120) { meterBlk = Cmd(0, 0xF7, 9, 9); meterT = clock.ElapsedMilliseconds; }
                        if (meterBlk != null) r = tok == "SM" ? "SM" + (int)meterBlk[3] + ";" : (tok == "PO" ? "PO" + (int)meterBlk[1] + ";" : (tok == "AL" ? "AL" + (int)meterBlk[8] + ";" : null));
                        else meterT = -10000;
                    }
                    break;
                case 7: case 6: if (tok != "SM") return null; s = Cmd(0, 0xF7, 5, 1); if (s != null) r = "SM" + (int)s[0] + ";"; break;      // FT-1000 : F7 renvoie 4 octets identiques puis F7 (manuel p.37)
                case 3: if (tok != "SM") return null; s = Cmd(1, 0x10, 1, 1); if (s != null) r = "SM" + (int)s[0] + ";"; break;
                case 4:
                    if (tok == "SM") { s = Cmd(0, 0xF7, 1, 1); if (s != null) r = "SM" + (int)s[0] + ";"; }
                    else if (tok == "BY") { s = Cmd(0, 0xE7, 1, 1); if (s != null) r = "BY" + (s[0] != 0 ? "1" : "0") + ";"; }     // E7 : 00 = squelch fermé, 80h = ouvert (manuel FT-736R p.46)
                    else return null;
                    break;
            }
            if (r == null) { meterFails++; meterOffT = clock.ElapsedMilliseconds; } else meterFails = 0; return r;
        }
        void SetFreq(long hz)
        {
            lastHz = hz / 10 * 10;
            if (m.Kind == 3) { Status767Wrap(LegCodec.FreqCmd(m, hz), 5); return; }
            Write(LegCodec.FreqCmd(m, hz)); block = null; Pause(m.PostDelay);
        }
        void SetMode(string code)
        {
            int e = int.Parse(code, NumberStyles.HexNumber), v; if (!send.TryGetValue(e, out v)) return; lastMode = code;
            if (m.Kind == 3) { Status767Wrap(LegCodec.ModeCmd(m, v), 8); return; }
            Write(LegCodec.ModeCmd(m, v)); block = null; Pause(m.PostDelay);
        }
        // FT-767GX (manuel p.34-35) : taille de la mise à jour renvoyée après chaque commande (5, 8, 26 ou 86 octets)
        public static int Reply767(int op, int p1)
        {
            if (op == 0x00 || op == 0x01) return 86; if (op == 0x0A) return p1 < 0x20 ? 8 : (p1 == 0x60 || p1 == 0x70 ? 86 : 26); if (op == 0x0C) return 26; return 5;
        }
        void Status767Wrap(string cmd, int reply)
        {
            if (Exchange("\0\0\0\0\0", 86) == null) return; Exchange(cmd, reply); Exchange("\0\0\0\u0001\0", 86); block = null;
        }
        void SetPtt(bool tx)
        {
            lastTx = tx ? "1" : "0"; if (!m.CatPtt) return;
            if (m.Kind == 2) Write("\0\0\0\0" + (char)(tx ? 0x08 : 0x88)); else Write("\0\0\0" + (char)(tx ? 1 : 0) + (char)0x0F);
            Pause(m.PostDelay);
        }
        string ReadFreqB()
        {
            if (!m.VfoB) return null; string b = Cmd(3, 0x10, 32, 20); if (b == null || b.Length < 32) return null; long hz = LegCodec.GetFreq(m, b.Substring(16)); if (hz <= 0) return null;
            return "FB" + hz.ToString(CultureInfo.InvariantCulture).PadLeft(9, '0') + ";";
        }
        string ReadFreq()
        {
            long hz;
            if (m.Kind == 1 || m.Kind == 2) hz = lastHz;      // le poste ne répond pas : dernière fréquence envoyée (0 au début)
            else { string b = Blk(true); if (b == null) return null; hz = LegCodec.GetFreq(m, b); if (hz <= 0) return null; }
            return "FA" + hz.ToString(CultureInfo.InvariantCulture).PadLeft(9, '0') + ";";
        }
        string ReadMode()
        {
            if (m.Kind == 1 || m.Kind == 2) return lastMode.Length > 0 ? "MD" + lastMode + ";" : null;
            string b = Blk(true); if (b == null) return null; int v; if (!recv.TryGetValue(b[m.MOff] & m.ModeMask, out v)) return null; return "MD" + v.ToString("X2") + ";";
        }
        string ReadTx()
        {
            if (m.Kind == 1 || m.Kind == 2 || !m.TxReadable) return "TX" + lastTx + ";";
            if (m.TxMask != 0 || m.Kind == 3) { string b = Blk(false); if (b == null) return null; return "TX" + ((b[0] & (m.Kind == 3 ? 1 : m.TxMask)) != 0 ? "1" : "0") + ";"; }
            string f = Cmd(m.FlagP1, 0xFA, m.FlagLen, m.FlagLen); if (f == null) return null; return "TX" + ((f[m.FlagByte] & 0x80) != 0 ? "1" : "0") + ";";
        }
    }

    // Poste simulé sur le fil, d'après le profil : mêmes tables que la liaison, donc cohérent avec elle (mais pas vérifié sur un vrai poste)
    public class LegWireLink : ILink
    {
        readonly LM m; readonly StringBuilder rx = new StringBuilder(); readonly Dictionary<int, int> send, recv; public event Action<string> Data;
        public long Hz = 14074000; public string Mode = "01"; public bool Tx, CatOn; public readonly List<string> Bad = new List<string>(); public int Cmds;
        string pendingCmd; int pendingReply;      // FT-767GX : une commande attend l'accusé
        public bool Split, VfoB, Lock, ClarRx, ClarTx, Tuner; public int Rpt = -1, Ct = -1;      // états des ajouts (split, VFO B, verrou, CLAR, tuner, shift relais, CTCSS du FT-736R)
        int curCmd; public long HzB = 7100000; public readonly List<string> RawSeen = new List<string>();
        bool Opt(string tok) { if (m.Has(tok) || m.RawHas(curCmd.ToString("X2"))) return true; Bad.Add("commande non prévue " + tok); return false; }
        // positionne dans un bloc (src = B) ou dans les drapeaux FA (src = F) les bits des lectures déclarées dans LM.Rd
        void Mark(char[] b, char src)
        {
            foreach (string e in m.Rd.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string tok = e.Split('=')[0]; char s; int idx, mask; if (!m.Reads(tok, out s, out idx, out mask) || s != src || idx >= b.Length) continue;
                bool on = tok == "SP" ? Split : tok == "VF" ? VfoB : tok == "LK" ? Lock : tok == "CR" ? ClarRx : tok == "CX" ? ClarTx : tok == "TU" ? Tuner : true; if (on) b[idx] = (char)(b[idx] | (m.Key == "ft920" && tok == "SP" ? 1 : mask));
            }
        }
        public string Name { get { return "Ancien Yaesu simulé (fil)"; } }
        public int Baud { get { return 4800; } }
        public LegWireLink(LM m) { this.m = m; send = LegCodec.Tab(m.Send); recv = LegCodec.Tab(m.Recv); }
        public bool Open(out string err) { err = null; return true; }
        public void Close() { }
        string Block()
        {
            char[] b = new char[m.Len]; string f = LegCodec.PutFreq(m, Hz); for (int i = 0; i < f.Length; i++) b[m.FOff + i] = f[i];
            foreach (KeyValuePair<int, int> kv in recv) if (kv.Value == int.Parse(Mode, NumberStyles.HexNumber)) { b[m.MOff] = (char)kv.Key; break; }
            if (m.TxMask != 0 && Tx) b[0] = (char)(b[0] | m.TxMask); if (m.Kind == 3 && Tx) b[0] = (char)(b[0] | 1);
            Mark(b, 'B'); return new string(b);
        }
        static string Reverse(string s) { char[] c = s.ToCharArray(); Array.Reverse(c); return new string(c); }
        public void Send(string s)
        {
            StringBuilder o = new StringBuilder(); lock (rx)
            {
                rx.Append(s);
                while (rx.Length >= 5)
                {
                    string f = rx.ToString(0, 5); rx.Remove(0, 5); Cmds++; int cmd = f[4]; curCmd = cmd;
                    if (m.Kind == 3) { Handshake(f, o); continue; }
                    if (m.Kind == 2)
                    {
                        if (cmd == 0x01) Hz = LegCodec.FromFreqCmd(m, f); else if (cmd == 0x07) { Mode = ModeOf(f[0]); } else if (cmd == 0x08 || cmd == 0x88) Tx = cmd == 0x08; else if (cmd == 0x09 || cmd == 0x49 || cmd == 0x89) { if (Opt("RP")) Rpt = cmd == 0x89 ? 0 : (cmd == 0x09 ? 1 : 2); } else if (cmd == 0x0A || cmd == 0x4A || cmd == 0x8A) { if (Opt("CT")) Ct = cmd; } else if (m.RawHas(cmd.ToString("X2"))) RawSeen.Add(Y5.FromBcd(f, 5)); else if (cmd == 0x00 && f == "\0\0\0\0\0") CatOn = true; else if (f == "\u0080\u0080\u0080\u0080\u0080") CatOn = false; else if (cmd == 0x0E || cmd == 0x8E) { if (Opt("SP")) Split = cmd == 0x0E; } else if (cmd == 0xE7) o.Append((char)0x80); else if (cmd == 0xF7) o.Append((char)77); else Bad.Add("commande FT-736R inconnue " + cmd.ToString("X2"));
                        continue;
                    }
                    switch (cmd)
                    {
                        case 0x0A: Hz = LegCodec.FromFreqCmd(m, f); break;
                        case 0x0C: Mode = ModeOf(f[3]); break;
                        case 0x0F: if (m.CatPtt && m.Kind != 1) Tx = f[3] == 1; else Bad.Add("PTT non prévu"); break;
                        case 0x10: if (m.Kind == 0 && m.VfoB && f[3] == 3) { long h0 = Hz; string ba = Block(); Hz = HzB; string bb = Block(); Hz = h0; o.Append(ba).Append(bb); } else if (m.Kind == 0 && f[3] == m.P1) o.Append(Block()); else if (m.Kind == 0 && m.MeterKind == 3 && f[3] == 1) o.Append((char)77); else Bad.Add("lecture de bloc non prévue " + (int)f[3]); break;
                        case 0xFA: if (m.Kind == 0 && m.FlagP1 == f[3]) { char[] b = new char[m.FlagLen]; if (Tx) b[m.FlagByte] = '\u0080'; Mark(b, 'F'); o.Append(new string(b)); } else Bad.Add("drapeaux non prévus"); break;
                        case 0x01: if (Opt("SP")) Split = (f[3] == 1) != m.SplitInv; break;
                        case 0x05: if (Opt("VF")) VfoB = f[3] == 1; break;
                        case 0x04: if (Opt("LK")) Lock = f[3] == 1; break;
                        case 0x09: if (f[3] == 0x80 || f[3] == 0x81) { if (Opt("CX")) ClarTx = f[3] == 0x81; } else if (Opt("CR")) ClarRx = f[3] == 1; break;
                        case 0x81: if (Opt("TU")) Tuner = f[3] == 1; break;
                        case 0x82: Opt("TG"); break;
                        case 0x84: if (Opt("RP")) Rpt = f[3]; break;
                        case 0x8A: if (m.VfoB) HzB = LegCodec.FromFreqCmd(m, f); else Bad.Add("VFO-B non prévu"); break;
                        case 0xF7:
                            if (m.MeterKind == 5) o.Append((char)77).Append((char)33).Append((char)66).Append((char)21).Append((char)0xF7);
                            else if (m.MeterKind == 6 || m.MeterKind == 7) o.Append((char)77, 4).Append((char)0xF7);
                            else if (m.MeterKind == 1) { int mv = f[3] == 0 ? 77 : f[3] == 0x80 ? 33 : f[3] == 0x81 ? 21 : f[3] == 0x85 ? 15 : 40; o.Append((char)mv, 4).Append((char)0xF7); } else if (m.MeterKind == 2) { char[] mb = new char[9]; mb[1] = (char)33; mb[3] = (char)77; mb[8] = (char)21; o.Append(new string(mb)); } else Bad.Add("mesure F7 non prévue");
                            break;
                        default: if (m.RawHas(cmd.ToString("X2"))) RawSeen.Add(Y5.FromBcd(f, 5)); else Bad.Add("octet de commande inconnu " + cmd.ToString("X2")); break;
                    }
                }
            }
            if (o.Length > 0 && Data != null) Data(o.ToString());
        }
        string ModeOf(int sent) { foreach (KeyValuePair<int, int> kv in send) if (kv.Value == sent) return kv.Key.ToString("X2"); Bad.Add("code de mode inconnu " + sent); return Mode; }
        void Handshake(string f, StringBuilder o)
        {
            if (pendingCmd != null)
            {
                if (f != "\0\0\0\0\u000B") { Bad.Add("accusé attendu"); pendingCmd = null; return; }
                string c = pendingCmd; pendingCmd = null; int cmd = c[4], n = pendingReply;
                string reply = new string('\0', n);
                if (cmd == 0x00) { string blk = Block(); reply = Reverse(blk); }
                else if (cmd == 0x08) Hz = LegCodec.FromFreqCmd(m, c);
                else if (cmd == 0x0A && c[3] == 0x30) { if (Opt("SP")) Split = !Split; }
                else if (cmd == 0x0A && c[3] == 0x40) { if (Opt("CR")) ClarRx = !ClarRx; }
                else if (cmd == 0x0A && c[3] >= 0x10 && c[3] <= 0x15) { int code = c[3] - 0x10; Mode = ModeOf(code); }
                else if (m.RawHas(cmd.ToString("X2"))) RawSeen.Add(Y5.FromBcd(c, 5));
                o.Append(cmd == 0x00 ? reply : reply); return;
            }
            o.Append(f); pendingCmd = f; pendingReply = YLegLink.Reply767(f[4], f[3]);
        }
    }

    public static partial class Radios
    {
        static LM L(string key, string name, string modes, string send, string recv) { LM m = new LM(); m.Key = key; m.Name = name; m.Modes = modes; m.Send = send; m.Recv = recv; return m; }
        const string LM5 = "LSB=00,USB=01,CW=02,AM=04,FM=08", LM3 = "LSB=00,USB=01,CW=02,CW-R=03,AM=04,FM=08,DIG=0A,PKT=0C";
        static List<LM> LegModels()
        {
            List<LM> l = new List<LM>(); LM m;
            m = L("ft747gx", "FT-747GX", "LSB=00,USB=01,CW=02,CW ÉTROIT=03,AM=04,AM ÉTROIT=05,FM=08,FM ÉTROIT=88", "00=00,01=01,02=02,03=03,04=04,05=05,08=06,88=07,0C=00,0A=01", "10=00,90=00,08=01,88=01,04=02,84=03,02=04,82=05,01=08,81=88"); m.P1 = 0; m.Len = 344; m.FOff = 1; m.Fmt = 'B'; m.MOff = 0x18; m.ModeMask = 0x9F; m.TxMask = 0x20; m.ByteDelay = 5; m.Cap = "SP,VF,LK,CR"; m.Rd = "LK=B0:01,SP=B0:02,CR=B0:04,VF=B0:08,MR=B0:10"; m.Raw = "02,06,07,08"; l.Add(m);      // FT-747GX : manuel p.27-29 (drapeaux, modes 0C : 03 CWN, 05 AMN, 07 FMN)
            m = L("ft757gx2", "FT-757GXII", "LSB=00,USB=01,CW=02,CW ÉTROIT=03,AM=04,FM=08", "00=00,01=01,02=02,03=03,04=04,08=05,0C=00,0A=01", "00=00,01=01,02=02,03=03,04=04,05=08"); m.P1 = 0; m.Len = 75; m.FOff = 5; m.Fmt = 'L'; m.MOff = 9; m.TxMask = 0x20; m.ByteDelay = 50; m.CatPtt = false; m.Cap = "SP,VF,LK,CR"; m.Rd = "LK=B0:01,SP=B0:02,CR=B0:04,VF=B0:08,MR=B0:10,HG=B0:40"; m.Raw = "02,06,07,08,0D"; m.MeterKind = 3; l.Add(m);      // FT-757GXII : manuel p.30-32 (opcodes, drapeaux de l'octet 1, modes 0C)
            foreach (string n in new string[] { "FT-840", "FT-890", "FT-900" })
            {
                m = L(n.Replace("-", "").ToLowerInvariant(), n, LM5, "00=00,01=01,02=02,03=02,04=04,08=06,0C=00,0A=01", "00=00,01=01,02=02,03=04,04=08"); m.P1 = 2; m.Len = 19; m.FOff = 2; m.Fmt = '3'; m.MOff = 7; m.ModeMask = 7; m.FlagP1 = 0; m.FlagLen = 5; m.FlagByte = 2; m.ByteDelay = n == "FT-900" ? 5 : 50; m.Cap = "SP,VF,CR,TU,TG";
                if (true) { m.Cap = "SP,VF,LK,CR,TU,TG,RP"; m.Rpt84 = true; m.Rd = "LK=F0:01,GN=F0:02,SP=F0:04,MR=F0:20,VF=F0:40,TU=F2:20"; m.MeterKind = 7; m.Raw = n == "FT-840" ? "02,06,07,08,0D,85,8E" : "02,06,07,08,0D,85,8E,90,F8"; m.SplitInv = n == "FT-890"; m.Modes = "LSB=00,USB=01,CW=02,CW ÉTROIT=03,AM=04,AM ÉTROIT=05,FM=08"; m.Send = "00=00,01=01,02=02,03=03,04=04,05=05,08=06,0C=00,0A=01"; }      // FT-890 (manuel p.32-34) et FT-900 (p.43-48) : opcodes et drapeaux ; FT-840 : manuel d'utilisation p.36-39 (ManualsLib, en ligne) : mêmes opcodes que le FT-890 sauf 90 et F8 absents, SPLIT T = 1 marche
                l.Add(m);
            }
            m = L("ft920", "FT-920", LM3, "00=00,01=01,02=02,03=03,04=04,08=06,0C=08,0A=0A", "00=00,01=03,02=04,03=08,06=08,04=0C,05=0A,40=01,41=02"); m.P1 = 2; m.Len = 28; m.FOff = 1; m.Fmt = '4'; m.MOff = 7; m.ModeMask = 0x47; m.FlagP1 = 1; m.FlagLen = 8; m.FlagByte = 0; m.PostDelay = 80; m.Max = 56000000; m.Cap = "SP,VF,CR,TU,TG,RP"; m.Rd = "SP=F0:03,TU=F2:02"; m.MeterKind = 5; m.Raw = "02,06,70,90"; l.Add(m);
            m = L("ft100", "FT-100 / FT-100D", LM3, "00=00,01=01,02=02,03=03,04=04,08=06,0C=00,0A=05", "00=00,01=01,02=02,03=03,04=04,05=0A,06=08,07=08"); m.P1 = 0; m.Len = 32; m.FOff = 1; m.Fmt = 'Q'; m.MOff = 5; m.ModeMask = 0x0F; m.FlagP1 = 1; m.FlagLen = 8; m.FlagByte = 0; m.PostDelay = 25; m.Max = 470000000; m.Cap = "SP,VF,RP"; m.Rd = "SP=F0:01,VF=F1:04,BZ=F6:08,AS=F6:20,AF=F6:40,HS=F5:80,BK=F5:02,KE=F5:04,AR=F5:01,PC=F7:20,NB=F7:40,VX=F7:80,NR=F4:08,NT=F4:04,BP=F4:02,PL=F4:10"; m.MeterKind = 2; m.Rpt84 = true; m.Raw = "8C,90,91,92"; l.Add(m);
            m = L("ft600", "FT-600", "LSB=00,USB=01,CW=02,CW ÉTROIT=03,AM=04,DIG=0A,PKT=0C", "00=00,01=01,02=02,03=03,04=04,0C=08,0A=09", "00=00,01=01,02=02,03=03,04=04,05=0A"); m.P1 = 2; m.Len = 19; m.FOff = 2; m.Fmt = '3'; m.MOff = 7; m.ModeMask = 7; m.FlagP1 = 0; m.FlagLen = 5; m.FlagByte = 2; m.ByteDelay = 5; m.PostDelay = 200; m.Max = 30000000; m.Rd = "LK=F0:01,MR=F0:20,TU=F2:20"; m.Raw = "02,05,85,8E"; m.MeterKind = 7; l.Add(m);      // FT-600 / System 600 : manuel dealer p.33-36 (ManualsLib, en ligne) : opcodes 02 03 05 0A 8A 0C 0F 10 50 85 8E F7 FA
            string omodes = "LSB=00,USB=01,CW=02,AM=04,FM=08,DIG=0A,PKT=0C", osend = "00=00,01=01,02=02,03=02,04=04,08=06,0C=0A,0A=01", orecv = "00=00,01=01,02=02,03=04,04=08,05=0A,06=0C";
            string[][] old = { new string[] { "ft990", "FT-990" }, new string[] { "ft1000", "FT-1000" }, new string[] { "ft1000d", "FT-1000D" }, new string[] { "ft1000mp", "FT-1000MP" }, new string[] { "ft1000mpv", "FT-1000MP Mark-V" }, new string[] { "ft1000mpvf", "FT-1000MP Mark-V Field" } };
            foreach (string[] o in old)
            {
                bool mp = o[1].Contains("MP"); m = L(o[0], o[1], mp ? omodes.Replace("CW=02,", "CW=02,CW-R=03,") : omodes, mp ? osend.Replace("03=02", "03=03") : osend, orecv);
                m.P1 = 2; m.Len = o[0] == "ft990" ? 32 : 16; m.FOff = 1; m.Fmt = mp ? 'M' : '3'; m.MOff = 7; m.ModeMask = 7; m.ByteDelay = o[0] == "ft990" ? 50 : (mp ? 5 : 0);
                if (!mp) { m.FlagP1 = 0; m.FlagLen = 5; m.FlagByte = 0; }
                if (mp) { m.Max = 30000000; m.Cap = "SP,VF,CR,CX"; m.Rd = "SP=B0:01,VF=B0:10"; m.MeterKind = 1; m.VfoB = true; m.Raw = "02,04,06,07,08,09,70,75,81,82,83,84,85,8C,8E,90"; }
                if (o[0] == "ft1000" || o[0] == "ft1000d")
                {
                    // FT-1000 / 1000D : manuel p.37-38 et addendum (commandes, mises à jour 16 octets, modes 0C)
                    m.Modes = "LSB=00,USB=01,CW=02,CW 500 Hz=03,AM=04,AM 2.4 kHz=05,FM=08,RTTY-LSB=06,RTTY-USB=07,PKT-LSB=0A,PKT-FM=0B"; m.Send = "00=00,01=01,02=02,03=03,04=04,05=05,08=06,06=08,07=09,0A=0A,0B=0B"; m.Recv = "00=00,01=01,02=02,03=04,04=08,05=06,06=0A";
                    m.Cap = "SP,VF,LK,CR,CX,TU,TG,RP"; m.Rpt84 = true; m.VfoB = true; m.MeterKind = 6; m.Max = 30000000;
                    m.Rd = "SP=F0:01,DU=F0:02,VF=F0:10,LK=F1:08,TU=F2:40,CR=B4:02,CX=B4:01"; m.Raw = "02,04,06,07,08,09,83,85,8C,8E,F8";
                }
                if (o[0] == "ft990") { m.Cap = "SP,VF,LK,CR,CX,TU,TG,RP"; m.Rpt84 = true; m.Raw = "85,8C,8E,F8,07,08"; }
                l.Add(m);
            }
            m = L("ft767gx", "FT-767GX", LM5 + ",FSK=0A", "00=00,01=01,02=02,03=02,04=03,08=04,0C=00,0A=05", "00=00,01=01,02=02,03=04,04=08,05=0A"); m.Kind = 3; m.Len = 86; m.FOff = 1; m.Fmt = 'S'; m.MOff = 6; m.ModeMask = 7; m.TxMask = 1; m.CatPtt = false; m.Max = 470000000; m.Cap = "SP,CR"; m.Rd = "SP=B0:08,CR=B0:40,VF=B0:10,HG=B0:02,MR=B0:20,TI=B0:04"; m.Raw = "02,03,04,05,06,07,09,0A,0C"; l.Add(m);      // FT-767GX : manuel p.34-36 (tableau des opcodes, drapeaux de l'octet 1, modes 10h à 15h)
            m = L("ft757gx", "FT-757GX", LM5, "00=00,01=01,02=02,03=02,04=04,08=05,0C=00,0A=01", "00=00"); m.Kind = 1; m.ByteDelay = 50; m.CatPtt = false; l.Add(m);
            m = L("ft736r", "FT-736R", "LSB=00,USB=01,CW=02,CW ÉTROIT=82,FM=08,FM ÉTROIT=88", "00=00,01=01,02=02,82=82,08=08,88=88", "00=00"); m.Kind = 2; m.ByteDelay = 50; m.Max = 470000000; m.Cap = "SP,RP,CT"; m.MeterKind = 4; m.Raw = "17,27,0B,8B,0C,8C,0D,1E,2E,F9,FA"; l.Add(m);      // FT-736R : manuel p.44-46 (octets espacés de 50 à 200 ms, tableau des opcodes)
            return l;
        }
        public static LM LegProfile(string key) { foreach (LM m in LegModels()) if (m.Key == key) return m; return null; }
        public static RadioDef LegByKey(string key) { LM m = LegProfile(key); return m == null ? null : LegDef(m); }
        static List<RadioDef> LegAll() { List<RadioDef> l = new List<RadioDef>(); foreach (LM m in LegModels()) l.Add(LegDef(m)); return l; }

        static string LegNote(LM m)
        {
            List<string> l = new List<string>(); if (m.Has("SP")) l.Add("split"); if (m.Has("VF")) l.Add("VFO A/B"); if (m.Has("LK")) l.Add("verrou"); if (m.Has("CR")) l.Add(m.Has("CX") ? "CLAR RX/TX (marche seulement, sans décalage)" : "CLAR (marche seulement)");
            if (m.Has("TU")) l.Add("tuner interne"); if (m.Has("RP")) l.Add("shift relais"); if (m.Has("CT")) l.Add("CTCSS"); if (m.MeterKind > 0) l.Add("mesures brutes de la commande F7 / E7 (non étalonnées)");
            string s = string.Join(", ", l.ToArray()); if (m.Rd.Length > 0) s += " (voyants relus dans les drapeaux du poste)"; return s + " : commandes d'après les sources publiques" + (m.Key == "ft1000mp" || m.Key == "ft1000mpv" || m.Key == "ft1000mpvf" ? " et le manuel du Mark-V" : "");
        }
        // mesures du poste (valeurs brutes 0-255, sans étalonnage connu) : S seul, ou S / Po / ALC (FT-100) avec le grand S-mètre
        static void LegMeters(Bld b, LM m)
        {
            Ctl c;
            if (m.MeterKind == 1)
            {
                c = b.Meter("sm", "S (brut)", 244, 300, 470, 30, 255, "SM;", @"^SM(?<v>\d+);$", "pct", false); c.Hint = "FT-1000MP : commande F7, P1 = 00 (S-mètre principal ; Mark-V p.96) ; valeur brute 0 à 255.";
                c = b.Meter("po", "PO (brut)", 244, 336, 470, 30, 255, "PO;", @"^PO(?<v>\d+);$", "pct", true); c.Hint = "FT-1000MP : commande F7, P1 = 80 (PO mètre ; Mark-V p.96) ; valeur brute 0 à 255.";
                c = b.Meter("alc", "ALC (brut)", 244, 372, 470, 30, 255, "AL;", @"^AL(?<v>\d+);$", "pct", true); c.Hint = "FT-1000MP : commande F7, P1 = 81 (ALC ; Mark-V p.96) ; valeur brute 0 à 255.";
                c = b.Meter("swr", "SWR (brut)", 244, 408, 470, 30, 255, "SR;", @"^SR(?<v>\d+);$", "pct", true); c.Hint = "FT-1000MP : commande F7, P1 = 85 (SWR ; Mark-V p.96) ; valeur brute 0 à 255.";
                c = b.Freq("fb", "VFO B (8A / 10h)", 730, 336, 500, 102, "FB{v:9};", "FB;", @"^FB(?<v>\d{9});$", "md0", "amber"); c.Period = 1500; c.Hint = "Fréquence du VFO-B : écriture par la commande 8A, lecture dans les données de VFO A et B (10h, U = 03, 2 x 16 octets) ; le mode du VFO-B se règle en le choisissant d'abord (touche VFO A / B)." ;
            }
            else if (m.MeterKind == 6)
            {
                c = b.Meter("sm", "MESURE (brut)", 244, 300, 470, 30, 255, "SM;", @"^SM(?<v>\d+);$", "pct", false); c.Hint = "FT-1000 : commande F7, « mesure numérisée » (4 octets identiques puis F7 ; manuel p.37) ; valeur brute 0 à 255.";
                c = b.Freq("fb", "VFO B (sous-cadran, 8A / 10h)", 730, 336, 500, 102, "FB{v:9};", "FB;", @"^FB(?<v>\d{9});$", "md0", "amber"); c.Period = 1500; c.Hint = "FT-1000 : fréquence du sous-VFO : écriture par la commande 8A, lecture dans les données de VFO (10h, P1 = 03, 2 x 16 octets ; manuel p.37-38 et addendum).";
            }
            else if (m.MeterKind == 5)
            {
                c = b.Meter("sm", "S (brut)", 244, 300, 470, 30, 255, "SM;", @"^SM(?<v>\d+);$", "pct", false); c.Hint = "FT-920 : commande F7, P1 = 00, 1er octet S / PO (manuel FT-920 p.87 note 12) ; valeur brute 0 à 255.";
                c = b.Meter("po", "PO (brut)", 244, 336, 470, 30, 255, "PO;", @"^PO(?<v>\d+);$", "pct", true); c.Hint = "FT-920 : commande F7, P1 = 00, 1er octet (S / PO ; p.87 note 12) ; valeur brute 0 à 255.";
                c = b.Meter("alc", "ALC (brut)", 244, 372, 470, 30, 255, "AL;", @"^AL(?<v>\d+);$", "pct", true); c.Hint = "FT-920 : commande F7, P1 = 00, 2e octet (ALC ; p.87 note 12) ; valeur brute 0 à 255.";
                c = b.Meter("vdd", "TENSION (brut)", 244, 408, 470, 30, 255, "VC;", @"^VC(?<v>\d+);$", "pct", false); c.Hint = "FT-920 : commande F7, P1 = 00, 3e octet (tension ; p.87 note 12) ; valeur brute 0 à 255.";
                c = b.Meter("idd", "COURANT (brut)", 740, 408, 470, 30, 255, "IC;", @"^IC(?<v>\d+);$", "pct", true); c.Hint = "FT-920 : commande F7, P1 = 00, 4e octet (courant PA ; p.87 note 12) ; valeur brute 0 à 255.";
            }
            else if (m.MeterKind == 7) { c = b.Meter("sm", "S / PO (brut)", 244, 310, 986, 34, 255, "SM;", @"^SM(?<v>\d+);$", "pct", false); c.Hint = "Commande F7 « Read Meter » (manuel : 4 octets identiques puis F7h ; réception = force du signal, émission = puissance) : valeur brute 0 à 255, échelle non fournie."; }
            else if (m.MeterKind == 3) { c = b.Meter("sm", "S (brut)", 244, 310, 986, 34, 255, "SM;", @"^SM(?<v>\d+);$", "pct", false); c.Hint = "Valeur brute de la mesure du poste (0 à 255) : l'échelle en points S n'est pas connue."; }
            else if (m.MeterKind == 2)
            {
                c = b.Meter("sm", "S (brut)", 244, 300, 470, 30, 255, "SM;", @"^SM(?<v>\d+);$", "pct", false); c.Hint = "FT-100 : commande F7, 4e octet (sources publiques ft100.c) ; valeur brute 0 à 255.";
                c = b.Meter("po", "PO (brut)", 244, 336, 470, 30, 255, "PO;", @"^PO(?<v>\d+);$", "pct", true); c.Hint = "FT-100 : commande F7, 2e octet (puissance directe), valeur brute 0 à 255.";
                c = b.Meter("alc", "ALC (brut)", 244, 372, 470, 30, 255, "AL;", @"^AL(?<v>\d+);$", "pct", true); c.Hint = "FT-100 : commande F7, 9e octet (ALC), valeur brute 0 à 255.";
            }
            else if (m.MeterKind == 4)
            {
                c = b.Meter("sm", "S (brut)", 244, 310, 986, 34, 255, "SM;", @"^SM(?<v>\d+);$", "pct", false); c.Hint = "FT-736R : commande F7 (1 octet, sources publiques ft736.c) ; valeur brute, échelle inconnue.";
                b.LedRd("l_busy", "SQUELCH", 396, 400, 140, 30, "BY;", @"^BY(?<v>[01]);$", "green").Hint = "FT-736R : commande E7 ; 00 = squelch ouvert (sources publiques ft736.c).";
            }
        }
        // cadre VFO : bascules de 108 x 44 (5 par rangée, pas 116 x 52), puis les choix ; seulement pour les postes qui déclarent ces commandes
        static void LegVfo(Bld b, LM m)
        {
            bool led = m.Rd.IndexOf("VF=") >= 0 && !m.Has("VF"); if (m.Cap.Length == 0 && !led) return;
            const int rx = 1264; int n = 0; Ctl c; b.Frame("f_vfo", "VFO", 1250, 124, 600, 330);
            string[][] tg = { new string[] { "SP", "split", m.Kind == 2 ? "DUPLEX (SAT)" : "SPLIT" }, new string[] { "VF", "vfob", "VFO B" }, new string[] { "LK", "lock", "LOCK" }, new string[] { "CR", "clarrx", m.Has("CX") ? "CLAR RX" : "CLAR" }, new string[] { "CX", "clartx", "CLAR TX" }, new string[] { "TU", "tuner", "TUNER" } };
            foreach (string[] t in tg)
            {
                if (!m.Has(t[0])) continue; char s; int i, k; bool rd = m.Reads(t[0], out s, out i, out k);
                c = b.Tog(t[1], t[2], rx + 116 * (n % 5), 152 + 52 * (n / 5), 108, 44, t[0] + "{v};", rd ? t[0] + ";" : "", rd ? "^" + t[0] + "(?<v>[01]);$" : "");
                c.Hint = LegHint(t[0], rd); n++;
            }
            if (m.Has("TG")) { c = b.Act("tunego", "ACCORD ATU", rx + 116 * (n % 5), 152 + 52 * (n / 5), 108, 44, "TG;"); c.Hint = "Lance l'accord du tuner interne (commande 82) : le poste émet pendant l'accord."; n++; }
            if (led) { c = b.LedRd("l_vb", "VFO B", rx + 116 * (n % 5), 152 + 52 * (n / 5), 108, 44, "VF;", "^VF(?<v>[01]);$", "amber"); c.Hint = "Lu dans les drapeaux d'état du poste (pas de commande de sélection sur ce poste)."; n++; }
            int y = 152 + 52 * ((n + 4) / 5);
            if (m.Has("RP")) { c = b.Cho("rpt", "SHIFT RELAIS", rx, y, 280, 56, "SIMPLEX=0,RELAIS -=1,RELAIS +=2", "RP{v};", "", ""); c.Hint = m.Kind == 2 ? "Commande 09 : 89 simplex, 09 shift négatif, 49 shift positif ; l'état n'est pas relu." : "Commande 84 : 00 simplex, 01 shift négatif, 02 shift positif ; l'état n'est pas relu."; }
            if (m.Has("CT")) { c = b.Cho("ctcss", "CTCSS", rx + 292, y, 280, 56, "OFF=8A,TONE=4A,TSQL=0A", "CT{v};", "", ""); c.Hint = "Commande 0A : 8A arrêt, 4A encodeur (TONE), 0A encodeur + décodeur (TSQL) ; la fréquence de tonalité n'est pas gérée ; l'état n'est pas relu."; }
        }
        static string LegHint(string tok, bool rd)
        {
            string h = tok == "SP" ? "Split (commande 01)" : tok == "VF" ? "Sélection du VFO A (arrêt) ou B (marche), commande 05" : tok == "LK" ? "Verrou du cadran (commande 04)" : tok == "CR" ? "CLAR en réception (commande 09 ; le décalage lui-même n'est pas réglé par HamRadioLink)" : tok == "CX" ? "CLAR en émission (commande 09, 80 / 81)" : "Tuner interne (commande 81 : en ligne / contourné)";
            return h + (rd ? " ; l'état est relu dans les drapeaux du poste." : " ; le poste ne le renvoie pas (ou pas de façon sûre) : l'état affiché est celui du dernier clic.");
        }
        static RadioDef LegDef(LM m)
        {
            RadioDef r = new RadioDef(); r.Key = m.Key; r.Name = "Yaesu " + m.Name; r.Leg = m; r.Stop2 = true; r.DefBaud = m.Baud; r.FreqDigits = 9; r.MaxFreq = m.Max; r.IdCmd = "FA;"; r.IdAnswer = ""; r.Init = "";
            r.Notes.Add("ancien protocole binaire (" + (m.Kind == 1 ? "le poste ne renvoie rien : HamRadioLink affiche la dernière valeur envoyée" : (m.Kind == 2 ? "le poste ne renvoie ni fréquence ni mode (dernière valeur envoyée affichée), seulement E7 = squelch et F7 = S-mètre (sources publiques ft736.c)" : "lecture par bloc d'état")) + ") traduit par la liaison ; d'après les sources publiques, AUCUN manuel CAT vérifié : fréquence et mode" + (m.CatPtt ? ", PTT" : "") + (m.Cap.Length > 0 || m.MeterKind > 0 ? ", " + LegNote(m) : "") + " ; à contrôler sur le poste, tout se corrige par clic droit");
            Bld b = new Bld(r); Ctl c;
            b.Frame("f_pwr", "ÉMISSION", 10, 124, 210, 330);
            if (m.CatPtt) { c = b.Tog("ptt", "ÉMISSION (PTT)", 24, 152, 182, 60, "TX{v};", m.TxReadable ? "TX;" : "", m.TxReadable ? @"^TX(?<v>[01]);$" : "", "1", "0"); c.Accent = "red"; if (m.TxReadable) c.Period = 400; }
            b.Frame("f_scr", "ÉCRAN", 230, 124, 1010, 330);
            b.Freq("fa", "VFO", 244, 150, 986, 150, "FA{v:9};", "FA;", @"^FA(?<v>\d{9});$", "md0", "amber").Hint = "9 chiffres en Hz ; la liaison arrondit à la résolution du poste.";
            if (m.CatPtt) b.Led("l_tx", "TX", m.MeterKind == 2 || m.MeterKind == 1 || m.MeterKind == 5 || m.MeterKind == 6 ? 740 : 244, m.MeterKind == 2 || m.MeterKind == 1 || m.MeterKind == 5 || m.MeterKind == 6 ? 300 : 400, 110, 30, "ptt", "1", "red");
            LegMeters(b, m);
            LegVfo(b, m);
            LegExtras(b, m);
            b.Frame("f_mode", "BANDE / MODE", 10, 464, 830, 190);
            c = b.Row("band", "BANDE", 24, 490, 802, 52, 1, m.Kind == 2 ? "50=050100000,144=144300000,220=222100000,430=433000000" : BandsFor(m.Max, 0), "FA{v};", "", ""); c.Hint = "Chaque touche envoie la fréquence type de la bande ; elle s'allume d'après la fréquence.";
            b.Row("md0", "MODE", 24, 550, 802, 90, 2, m.Modes, "MD{v};", "MD;", @"^MD(?<v>[0-9A-F]{2});$").Period = 1500;
            b.Frame("f_dial", "VFO", 850, 464, 340, 406); b.Dial("dial", "VFO", 870, 492, 300, 300, "fa", "step");
            c = b.Cho("step", "PAS", 870, 800, 300, 56, "10 Hz=10,100 Hz=100,500 Hz=500,1 kHz=1000,5 kHz=5000,10 kHz=10000,100 kHz=100000", "", "", ""); c.Local = true;
            b.Fin();
            return r;
        }
    }
}
