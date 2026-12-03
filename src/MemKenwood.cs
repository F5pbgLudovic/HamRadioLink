using System;
using System.Collections.Generic;
using System.Threading;

namespace HamRadioLink
{
    // Mémoires des Kenwood (commandes CAT MR / MW / MC, TS-890 : MA0 / MN / MV), formats d'après les manuels de commandes (voir _hors-github\memspec\kenwood-elecraft.md) :
    //  - famille A, trame de 24 caractères, sans noms : TS-450, TS-690, TS-850, TS-870, TS-570 ;
    //  - famille B, trame de 50 caractères, nom de 8 caractères : TS-480, TS-590S / SG, TS-2000 ;
    //  - famille C, TS-890S : « MA0 nnn » (enregistrement complet, nom de 10 caractères), rappel « MV1; MNnnn; ».
    // Non pris en charge : TS-440, TS-940, TS-950, TS-711 / 790 / 811 (formats non confirmés), TS-50 / 60 / 140 / 680 (rappel seulement), TS-930 ; Elecraft K3 / KX3 / KX2 : rappel MCnnn seulement (le contenu des mémoires ne se lit pas par CAT), K2 et K4 : aucune commande.
    public class MemKenwood : MemBackend
    {
        static readonly string[] FamA = { "ts450", "ts690", "ts850", "ts870", "ts570" }, FamB = { "ts480", "ts590", "ts2000" };
        public static bool Supports(string key) { return Array.IndexOf(FamA, key) >= 0 || Array.IndexOf(FamB, key) >= 0 || key == "ts890"; }

        readonly string key; readonly char fam;   // 'A', 'B', 'C'
        public MemKenwood(Rig rig, string key)
        {
            this.key = key; fam = Array.IndexOf(FamA, key) >= 0 ? 'A' : key == "ts890" ? 'C' : 'B'; ChMin = 0; MaxMHz = 60; HasClar = false;
            string[] md = fam == 'C' ? new[] { "1", "LSB", "2", "USB", "3", "CW", "4", "FM", "5", "AM", "6", "FSK", "7", "CW-R", "9", "FSK-R", "A", "PSK", "B", "PSK-R", "C", "LSB-D", "D", "USB-D", "E", "FM-D", "F", "AM-D" }
                : new[] { "1", "LSB", "2", "USB", "3", "CW", "4", "FM", "5", "AM", "6", "FSK", "7", "CW-R", "9", "FSK-R" };
            for (int i = 0; i < md.Length; i += 2) Modes.Add(new[] { md[i], md[i + 1] });
            if (fam == 'A') { HasName = false; HasShift = false; Tones = new[] { "OFF", "TONE" }; Doc = "manuel de commandes Kenwood (trame de 24 caractères)"; }
            else if (fam == 'B') { NameLen = 8; HasShift = key == "ts2000"; Tones = key == "ts2000" ? new[] { "OFF", "TONE", "CTCSS", "DCS" } : key == "ts590" ? new[] { "OFF", "TONE", "CTCSS", "CROSS" } : new[] { "OFF", "TONE", "CTCSS" }; Shifts = new[] { "Simplex", "Shift +", "Shift -", "Shift =" }; Doc = "manuel de commandes Kenwood (trame de 50 caractères)"; }
            else { NameLen = 10; HasShift = false; ChMax = 119; Tones = new[] { "OFF", "TONE", "CTCSS", "CROSS" }; Doc = "manuel de commandes TS-890S (MA0)"; }
        }

        public override IEnumerable<string[]> Scan() { yield return new[] { "", "mémoires" }; }
        static string Num(int v, int d) { return v.ToString(new string('0', d)); }
        static string Pad(string s, int n) { s = s ?? ""; return s.Length >= n ? s.Substring(0, n) : s.PadRight(n); }
        static string Clean(string n) { System.Text.StringBuilder b = new System.Text.StringBuilder(); foreach (char c in n ?? "") b.Append(c < 32 || c > 126 || c == ';' ? ' ' : c); return b.ToString(); }

        string ReadCmd(int c) { return fam == 'A' ? "MR0 " + Num(c, 2) : fam == 'B' ? "MR0" + (c / 100) + Num(c % 100, 2) : "MA0" + Num(c, 3); }

        public override MemRec Read(string pre, int c)
        {
            string cmd = ReadCmd(c), a = null; for (int tr = 0; tr < 2 && a == null && !Stop; tr++) a = Rig.AskPrefix(cmd + ";", cmd, 700);
            if (a == null) return null; string h = a.TrimEnd(';'); MemRec r = new MemRec(); r.Ch = c; r.Raw = h; long f;
            try
            {
                if (fam == 'A')
                {
                    if (h.Length < 22 || !long.TryParse(h.Substring(6, 11), out f) || f <= 0) return null;
                    r.Freq = f; r.Mode = h.Substring(17, 1); r.Tone = h[19] == '1' ? 1 : 0; r.Tn = h.Substring(20, 2);
                }
                else if (fam == 'B')
                {
                    if (h.Length < 41 || !long.TryParse(h.Substring(6, 11), out f) || f <= 0) return null;
                    r.Freq = f; r.Mode = h.Substring(17, 1); int t; int.TryParse(h.Substring(19, 1), out t); r.Tone = t; if (key == "ts2000") { int s; int.TryParse(h.Substring(28, 1), out s); r.Shift = s; }
                    r.Tag = h.Length > 41 ? h.Substring(41).Trim() : "";
                }
                else
                {
                    if (h.Length < 39 || !long.TryParse(h.Substring(6, 11).Trim(), out f) || f <= 0) return null;
                    r.Freq = f; r.Mode = h.Substring(17, 1); int t; int.TryParse(h.Substring(19, 1), out t); r.Tone = t; r.Tag = h.Length > 39 ? h.Substring(39).Trim() : "";
                }
            }
            catch { return null; }
            return r;
        }

        // reconstruit la trame d'écriture : trame d'origine (ou modèle) avec fréquence, mode, tonalité, relais et nom remplacés
        // essai hors poste : trames d'écriture des trois familles
        public static string SelfTest()
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            foreach (string k in new[] { "ts870", "ts480", "ts590", "ts2000", "ts890" })
            {
                MemKenwood m = new MemKenwood(null, k); MemRec r = new MemRec(); r.Ch = 5; r.Freq = 14230000; r.Mode = "2"; r.Tag = "DX NET"; r.Tone = 1; string s = m.Frame(r);
                int want = m.fam == 'A' ? 24 : m.fam == 'B' ? 50 : 46 + 0; bool ok = m.fam == 'C' ? s.StartsWith("MA0005" + "00014230000" + "2") && s.Contains("DX NET") : s.Length == want && s.Contains("00014230000") && s.StartsWith(m.fam == 'A' ? "MW0 05" : "MW0005");
                sb.AppendLine((ok ? "OK    " : "ECHEC ") + k + " : " + s.Length + " car. « " + s + " »");
            }
            return sb.ToString();
        }
        string Frame(MemRec r)
        {
            string freq = r.Freq.ToString("00000000000");
            string h = r.Raw ?? "";
            if (fam == 'A')
            {
                string tn = h.Length >= 22 ? h.Substring(20, 2) : (key == "ts450" || key == "ts690" ? "  " : "01");
                return "MW0 " + Num(r.Ch, 2) + freq + r.Mode + (h.Length >= 19 ? h.Substring(18, 1) : "0") + (r.Tone == 1 ? "1" : "0") + tn + " ;";
            }
            if (fam == 'B')
            {
                string rest = h.Length >= 41 ? h : "MR00" + Num(r.Ch, 2) + "00000000000" + "1" + "0" + "0" + "08" + "08" + "000" + "0" + "0" + "000000000" + "00" + "0";
                string o = "MW0" + (r.Ch / 100) + Num(r.Ch % 100, 2) + freq + r.Mode + rest.Substring(18, 1) + r.Tone.ToString() + rest.Substring(20, 8) + (key == "ts2000" ? r.Shift.ToString() : rest.Substring(28, 1)) + rest.Substring(29, 12) + Pad(Clean(r.Tag), 8) + ";";
                return o;
            }
            string rec = h.Length >= 39 ? h : "MA0" + Num(r.Ch, 3) + "00000000000" + "1" + "0" + "0" + "08" + "08" + "00000000000" + "1" + "0" + "0" + "0";
            return "MA0" + Num(r.Ch, 3) + freq + r.Mode + rec.Substring(18, 1) + r.Tone.ToString() + rec.Substring(20, 4) + rec.Substring(24, 11).Replace(' ', '0') + rec.Substring(35, 1).Replace(' ', '1') + rec.Substring(36, 1).Replace(' ', '0') + "0" + rec.Substring(38, 1).Replace(' ', '0') + Pad(Clean(r.Tag), 10).TrimEnd() + ";";
        }

        public override string Write(MemRec r)
        {
            string s = Frame(r); Rig.Raw(s); Thread.Sleep(350);
            MemRec b = Read("", r.Ch); CatLog.Event(key, "mémoire " + Num(r.Ch, 3) + " écrite : " + s);
            if (b == null) return "le poste n'a pas pris la mémoire " + Num(r.Ch, 3);
            if (b.Freq != r.Freq || b.Mode != r.Mode) return "relu : " + b.Freq.ToString("N0") + " Hz, mode " + ModeName(b.Mode) + " (écrit : " + r.Freq.ToString("N0") + " Hz, mode " + ModeName(r.Mode) + ")";
            return null;
        }
        // effacement : TS-890 « MA5nnn; » ; autres : écriture de la fréquence 0 (manuels : tous les chiffres à 0 = canal vide)
        public override string Erase(MemRec r)
        {
            string s;
            if (fam == 'C') s = "MA5" + Num(r.Ch, 3) + ";";
            else { MemRec z = new MemRec(); z.Ch = r.Ch; z.Freq = 0; z.Mode = r.Mode; z.Tone = 0; z.Raw = r.Raw; z.Tag = ""; s = Frame(z); }
            Rig.Raw(s); Thread.Sleep(350); CatLog.Event(key, "mémoire " + Num(r.Ch, 3) + " effacée : " + s);
            return Read("", r.Ch) == null ? null : "le poste a gardé la mémoire " + Num(r.Ch, 3);
        }
        public override void Recall(MemRec r)
        {
            if (fam == 'C') { Rig.Raw("MV1;"); Rig.Raw("MN" + Num(r.Ch, 3) + ";"); return; }
            Rig.Raw("FR2;"); Rig.Raw(fam == 'A' ? "MC " + Num(r.Ch, 2) + ";" : "MC" + (r.Ch / 100) + Num(r.Ch % 100, 2) + ";");
        }
        public override MemRec Template(string pre, int ch) { MemRec r = new MemRec(); r.Ch = ch; r.Freq = 14074000; r.Mode = "2"; return r; }
    }
}
