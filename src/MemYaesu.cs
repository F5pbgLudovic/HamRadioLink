using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading;

namespace HamRadioLink
{
    // Mémoires des Yaesu (commandes CAT MR / MW / MT / MC), format d'après les manuels CAT de chaque poste :
    //   MR c..c fff(8 ou 9) ±oooo rx tx mode vfo/mém ctcss nn(2) shift ;  MW : mêmes champs ;  MT : nom (selon le poste) ;  rappel MC [0] c..c ;
    //   FTX-1 : FTX-1_CAT_OM_ENG_2508-C p. 19 ; FT-710 : CAT OM 2212-B p. 16 ; FT-891 / FT-991A / FTdx10 / FTdx101 : « MEMORY CHANNEL READ / WRITE / TAG » (MT écrit tout) ; anciens (FT-450, FT-950, FT-2000,
    //   FTdx1200, FTdx3000, FTdx5000, FTdx9000) : fréquence sur 8 chiffres, pas de noms.
    public class MemYaesu : MemBackend
    {
        // Tag : none (pas de noms), full (MT écrit tout + nom), flag (FT-710 : MT canal + indicateur + nom), plain (FTX-1 : MT canal + nom) ; P7 = octet VFO / mémoire écrit
        class MProf { public int Chd, Fd; public string Tag, P7, FlagOn; public bool Ftx1; }
        static MProf Prof(string k)
        {
            switch (Radios.Fam(k))
            {
                case "ftx1": return new MProf { Chd = 5, Fd = 9, Tag = "plain", P7 = "1", Ftx1 = true };
                case "ft710": return new MProf { Chd = 3, Fd = 9, Tag = "flag", P7 = "1" };
                case "ft891": return new MProf { Chd = 3, Fd = 9, Tag = "full", P7 = "0", FlagOn = "1" };
                case "ft991a": case "ft991a-df5dp": case "ftdx10": case "ftdx101": return new MProf { Chd = 3, Fd = 9, Tag = "full", P7 = "0", FlagOn = "0" };
                case "ft450": case "ft950": case "ft2000": case "ftdx1200": case "ftdx3000": case "ftdx5000": case "ftdx5000-f9pk": case "ftdx9000": return new MProf { Chd = 3, Fd = 8, Tag = "none", P7 = "0" };
            }
            return null;
        }
        public static bool Supports(string key) { return Prof(key) != null; }

        readonly MProf pf; readonly Regex rx; readonly string key;
        static readonly string[] FallbackModes = { "-", "LSB", "USB", "CW-U", "FM", "AM", "RTTY-L", "CW-L", "DATA-L", "RTTY-U", "DATA-FM", "FM-N", "DATA-U", "AM-N", "PSK", "DATA-FM-N", "-", "C4FM-DN", "C4FM-VW" };

        public MemYaesu(Rig rig, string key)
        {
            this.key = Radios.Fam(key); pf = Prof(key) ?? Prof("ftx1"); HasName = pf.Tag != "none"; HasClar = true; NameLen = 12; MaxMHz = pf.Fd == 8 ? 99.999999 : 470;
            Doc = key == "ftx1" ? "manuel CAT FTX-1 (2508-C)" : key == "ft710" ? "manuel CAT FT-710 (2212-B)" : "manuel CAT du poste";
            rx = new Regex(@"^MR(?<c>\d{" + pf.Chd + @"})(?<f>\d{" + pf.Fd + @"})(?<d>[+-])(?<o>\d{4})(?<r>[01])(?<t>[01])(?<m>[0-9A-Z])(?<v>\d)(?<s>\d)(?<x>\d{2})(?<h>\d);$", RegexOptions.Compiled);
            Ctl md = rig != null && rig.Def != null ? rig.Def.Find("md0") : null;
            if (md != null) foreach (Item it in md.ItemList) { string c = it.Code; if (c != null && c.Length == 1 && !Modes.Exists(delegate(string[] q) { return q[0] == c; })) Modes.Add(new[] { c, it.Label }); }
            if (Modes.Count == 0) for (int i = 1; i < FallbackModes.Length; i++) if (FallbackModes[i] != "-") Modes.Add(new[] { ModeCh(i).ToString(), FallbackModes[i] });
            if (key != "ftx1" && key != "ft991a" && key != "ft991a-df5dp") Tones = new[] { "OFF", "CTCSS ENC/DEC", "CTCSS ENC" };
        }
        static char ModeCh(int i) { return i < 10 ? (char)('0' + i) : (char)('A' + i - 10); }
        string Ch(int c) { return c.ToString(new string('0', pf.Chd)); }

        public override IEnumerable<string[]> Scan() { yield return new[] { "", "mémoires" }; }

        MemRec Parse(string ans)
        {
            Match m = rx.Match(ans ?? ""); if (!m.Success) return null; MemRec r = new MemRec();
            r.Ch = int.Parse(m.Groups["c"].Value); r.Freq = long.Parse(m.Groups["f"].Value); r.Off = int.Parse(m.Groups["o"].Value) * (m.Groups["d"].Value == "-" ? -1 : 1); r.Rx = m.Groups["r"].Value == "1"; r.Tx = m.Groups["t"].Value == "1";
            r.Mode = m.Groups["m"].Value; r.Where = int.Parse(m.Groups["v"].Value); r.Tone = int.Parse(m.Groups["s"].Value); r.Tn = m.Groups["x"].Value; r.Shift = int.Parse(m.Groups["h"].Value); return r;
        }
        public override MemRec Read(string pre, int c)
        {
            string ch = Ch(c), a = null; for (int tr = 0; tr < 2 && a == null && !Stop; tr++) a = Rig.AskPrefix("MR" + ch + ";", "MR" + ch, 700);
            MemRec r = Parse(a); if (r == null || r.Freq <= 0) return null;
            if (pf.Tag != "none") { string t = null; for (int tr = 0; tr < 2 && t == null && !Stop; tr++) t = Rig.AskPrefix("MT" + ch + ";", "MT" + ch, 700); r.Tag = TagOf(t, ch); }
            return r;
        }
        // nom du canal d'après la réponse MT : full = 12 derniers caractères (MT reprend tout l'enregistrement), flag = indicateur puis 12 caractères, plain = 12 caractères
        string TagOf(string a, string ch)
        {
            if (a == null || !a.StartsWith("MT" + ch)) return ""; string p = a.TrimEnd(';');
            if (pf.Tag == "full") return p.Length >= 12 + 2 + ch.Length ? p.Substring(p.Length - 12).Trim() : "";
            p = p.Substring(2 + ch.Length); if (pf.Tag == "flag") { if (p.Length < 1 || p[0] != '1') return ""; p = p.Substring(1); } return p.Trim();
        }
        string Record(MemRec r)
        {
            return r.Freq.ToString(new string('0', pf.Fd)) + (r.Off < 0 ? "-" : "+") + Math.Abs(r.Off).ToString("0000") + (r.Rx ? "1" : "0") + (r.Tx && key != "ft891" ? "1" : "0") + r.Mode + pf.P7 + r.Tone + r.Tn + r.Shift;
        }
        public override string Write(MemRec r)
        {
            string ch = Ch(r.Ch), tag = (r.Tag ?? "").Replace(";", " "); if (tag.Length > 12) tag = tag.Substring(0, 12); string sent;
            if (pf.Tag == "full") { sent = "MT" + ch + Record(r) + (pf.FlagOn == "1" && tag.Length > 0 ? "1" : "0") + tag.PadRight(12) + ";"; Rig.Raw(sent); Thread.Sleep(300); }
            else
            {
                sent = "MW" + ch + Record(r) + ";"; Rig.Raw(sent); Thread.Sleep(250);
                if (pf.Tag != "none") { Rig.Raw("MT" + ch + (pf.Tag == "flag" ? (tag.Length > 0 ? "1" : "0") : "") + tag.PadRight(12) + ";"); Thread.Sleep(250); }
            }
            MemRec b = Read("", r.Ch); CatLog.Event(key, "mémoire " + ch + " écrite : " + sent);
            if (b == null) return "le poste n'a pas pris la mémoire " + ch;
            if (b.Freq != r.Freq || b.Mode != r.Mode) return "relu : " + b.Freq.ToString("N0") + " Hz, mode " + ModeName(b.Mode) + " (écrit : " + r.Freq.ToString("N0") + " Hz, mode " + ModeName(r.Mode) + ")";
            return null;
        }
        // effacement : aucune commande dédiée dans les manuels CAT Yaesu ; on écrit un canal à fréquence 0 puis on relit (le motif est rendu si le poste le garde)
        public override string Erase(MemRec r)
        {
            MemRec z = new MemRec(); z.Ch = r.Ch; z.Freq = 0; z.Mode = r.Mode; z.Where = r.Where; z.Tn = "00"; z.Tag = "";
            string ch = Ch(r.Ch), sent;
            if (pf.Tag == "full") { sent = "MT" + ch + Record(z) + "0" + "".PadRight(12) + ";"; Rig.Raw(sent); }
            else { sent = "MW" + ch + Record(z) + ";"; Rig.Raw(sent); Thread.Sleep(250); if (pf.Tag != "none") Rig.Raw("MT" + ch + (pf.Tag == "flag" ? "0" : "") + "".PadRight(12) + ";"); }
            Thread.Sleep(300); CatLog.Event(key, "mémoire " + ch + " effacée : " + sent);
            return Read("", r.Ch) == null ? null : "ce poste ne permet pas d'effacer une mémoire par CAT (il a gardé la mémoire " + ch + ")";
        }
        public override void Recall(MemRec r) { Rig.Raw((pf.Ftx1 ? "MC0" : "MC") + Ch(r.Ch) + ";"); }
        public override MemRec Template(string pre, int ch)
        {
            MemRec r = new MemRec(); r.Ch = ch; r.Freq = 145500000; if (pf.Fd == 8) r.Freq = 14074000; r.Mode = Modes.Exists(delegate(string[] q) { return q[0] == "4"; }) && pf.Fd == 9 ? "4" : Modes[Math.Min(1, Modes.Count - 1)][0]; return r;
        }
    }
}
