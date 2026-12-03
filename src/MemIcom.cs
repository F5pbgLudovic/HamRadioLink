using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;

namespace HamRadioLink
{
    // Mémoires des Icom par CI-V : « 1A 00 [préfixe] cc cc » lit le canal (la réponse reprend la commande puis les données), la même trame avec des données l'écrit (FB / FA),
    // « 08 cccc » rappelle le canal. Formats d'après les manuels CI-V (IC-7300 v5, IC-7300MK2, IC-7610, IC-7760, IC-7800, IC-7850/7851, IC-7600, IC-7700, IC-7410, IC-7200, IC-9700, IC-9100, IC-7100, IC-705, IC-905) :
    // voir _hors-github\memspec\icom.md. Les trames sont lues telles quelles et réécrites avec les seuls champs modifiés (le reste est conservé), la longueur lue décide de la disposition.
    // Non pris en charge (disposition non publiée par Icom ou pas de lecture du contenu) : IC-7000, IC-746, IC-746PRO, IC-7400, IC-756PRO, IC-910H et les anciens postes (08 / 09 / 0A / 0B seulement).
    public class MemIcom : MemBackend
    {
        // positions en octets après « 1A 00 » (0 = premier octet du préfixe ou du numéro de canal)
        class L
        {
            public int Len, Pre;               // longueur totale, nombre d'octets de préfixe (bande / banque / groupe)
            public int Sel;                    // octet [split | sélection] (-1 : aucun)
            public int Freq, Mode, Filt;       // fréquence (5 octets BCD, poids faible d'abord), mode, filtre
            public int Tone = -1, Dup = -1;    // octet de tonalité (quartet bas : 0 OFF, 1 TONE, 2 TSQL, 3 DTCS) ; quartet haut = duplex (Dup = Tone) pour les familles D-STAR
            public int ToneByteLow = 1;        // 1 : tonalité dans le quartet bas
            public int TxSrc = -1, TxLen, TxDst;   // copie TX (positions 4-17 recopiées après) pour les postes à split
            public int Name = -1, NameLen; public bool CallFields;   // nom ASCII ; champs UR / R1 / R2 (8 caractères chacun) à remplir d'espaces à la création
            public int UrPos;
        }
        static L Fam(string key, int len)
        {
            switch (key)
            {
                case "ic7300": if (len == 27) return A(10); if (len == 41) return B(10, 14, 0); break;
                case "ic7610": case "ic7760": case "ic7800": case "ic7850": case "ic7851": case "ic7600": if (len == 27) return A(10); break;
                case "ic7700": if (len == 41) return B(10, 14, 0); break;
                case "ic7300mk2": if (len == 47) return B(16, 14, 0); break;
                case "ic7410": if (len == 42) { L l = B(9, 15, 0); l.Tone = 11; l.TxSrc = 3; l.TxLen = 15; l.TxDst = 18; l.Name = 33; return l; } break;
                case "ic7200": if (len == 19) return new L { Len = 19, Pre = 0, Sel = 2, Freq = 3, Mode = 8, Filt = 9, TxSrc = 3, TxLen = 8, TxDst = 11 }; break;
                case "ic9700": case "ic7100": if (len == 114) return C(16); break;
                case "ic9100": if (len == 107) return C(9); break;
                case "ic705": if (len == 115) return D(true); break;
                case "ic905": if (len == 68) return D(false); break;
            }
            return null;
        }
        static L A(int nl) { return new L { Len = 27, Pre = 0, Sel = 2, Freq = 3, Mode = 8, Filt = 9, Tone = 10, Name = 17, NameLen = nl }; }
        static L B(int nl, int tx, int pre) { L l = new L { Len = 2 + 1 + tx * 2 + nl, Pre = pre, Sel = 2, Freq = 3, Mode = 8, Filt = 9, Tone = 10, TxSrc = 3, TxLen = tx, TxDst = 3 + tx, Name = 3 + tx * 2, NameLen = nl }; return l; }
        static L C(int nl) { return new L { Len = 51 + 47 + nl, Pre = 1, Sel = 3, Freq = 4, Mode = 9, Filt = 10, Tone = 12, Dup = 12, TxSrc = 4, TxLen = 47, TxDst = 51, Name = 98, NameLen = nl, CallFields = true, UrPos = 27 }; }
        static L D(bool tx) { L l = new L { Len = tx ? 115 : 68, Pre = 2, Sel = 4, Freq = 5, Mode = 10, Filt = 11, Tone = 13, Dup = 13, Name = tx ? 99 : 52, NameLen = 16, CallFields = true, UrPos = 28 }; if (tx) { l.TxSrc = 5; l.TxLen = 47; l.TxDst = 52; } return l; }

        static readonly string[] Keys = { "ic7300", "ic7300mk2", "ic7610", "ic7760", "ic7800", "ic7850", "ic7851", "ic7600", "ic7700", "ic7410", "ic7200", "ic9700", "ic9100", "ic7100", "ic705", "ic905" };
        public static bool Supports(string key) { return Array.IndexOf(Keys, key) >= 0; }

        readonly string key; L lay;   // lay : disposition retenue après la première lecture

        public MemIcom(Rig rig, string key)
        {
            this.key = key; Doc = "manuel CI-V Icom (commande 1A 00)"; HasClar = false; MaxMHz = key == "ic905" ? 10500 : key.StartsWith("ic9") || key == "ic7100" || key == "ic705" ? 1300 : 60;
            if (key == "ic9700" || key == "ic7100" || key == "ic705" || key == "ic905" || key == "ic9100") { Shifts = new[] { "Simplex", "DUP-", "DUP+" }; HasShift = true; } else HasShift = false;
            bool dv = key == "ic9700" || key == "ic7100" || key == "ic705" || key == "ic905" || key == "ic9100", psk = key == "ic7610" || key == "ic7760" || key == "ic7800" || key == "ic7850" || key == "ic7851" || key == "ic7600" || key == "ic7700";
            Modes.Add(new[] { "00", "LSB" }); Modes.Add(new[] { "01", "USB" }); Modes.Add(new[] { "02", "AM" }); Modes.Add(new[] { "03", "CW" }); Modes.Add(new[] { "04", "RTTY" }); Modes.Add(new[] { "05", "FM" }); Modes.Add(new[] { "07", "CW-R" }); Modes.Add(new[] { "08", "RTTY-R" });
            if (psk) { Modes.Add(new[] { "12", "PSK" }); Modes.Add(new[] { "13", "PSK-R" }); } if (dv) Modes.Add(new[] { "17", "DV" });
            Tones = new[] { "OFF", "TONE", "TSQL", "DTCS" }; HasTone = key != "ic7200"; HasName = key != "ic7200"; NameLen = key == "ic7300mk2" || key == "ic9700" || key == "ic7100" || key == "ic705" || key == "ic905" ? 16 : key == "ic7410" || key == "ic9100" ? 9 : 10;
            ChMax = key == "ic7200" ? 199 : 99; ChMin = key == "ic705" || key == "ic905" ? 0 : 1;
        }

        public override IEnumerable<string[]> Scan()
        {
            if (key == "ic9700") { yield return new[] { "01", "144 MHz" }; yield return new[] { "02", "430 MHz" }; yield return new[] { "03", "1200 MHz" }; }
            else if (key == "ic9100") { yield return new[] { "00", "HF / 50 MHz" }; yield return new[] { "01", "144 MHz" }; yield return new[] { "02", "430 MHz" }; yield return new[] { "03", "1200 MHz" }; }
            else if (key == "ic7100") { yield return new[] { "01", "banque A" }; yield return new[] { "02", "banque B" }; yield return new[] { "03", "banque C" }; yield return new[] { "04", "banque D" }; yield return new[] { "05", "banque E" }; }
            else if (key == "ic705" || key == "ic905") yield return new[] { "0000", "groupe 0" };
            else yield return new[] { "", "mémoires" };
        }
        static string B2(int v) { return v.ToString("0000"); }   // numéro de canal en BCD sur 2 octets : 15 -> « 0015 »
        // canal en BCD sur 2 octets : 0001 à 0099 (IC-7200 : 0199) ; IC-705 / IC-905 : 0000 à 0099
        string ChHex(int c) { return B2(c); }

        static byte[] FromHex(string h) { byte[] b = new byte[h.Length / 2]; for (int i = 0; i < b.Length; i++) b[i] = Convert.ToByte(h.Substring(i * 2, 2), 16); return b; }
        static string ToHex(byte[] b) { StringBuilder s = new StringBuilder(); foreach (byte x in b) s.Append(x.ToString("X2")); return s.ToString(); }
        static long BcdFreq(byte[] b, int p) { long f = 0, m = 1; for (int i = 0; i < 5; i++) { int lo = b[p + i] & 15, hi = b[p + i] >> 4; f += (lo + hi * 10) * m; m *= 100; } return f; }
        static void PutFreq(byte[] b, int p, long f) { for (int i = 0; i < 5; i++) { int two = (int)(f % 100); f /= 100; b[p + i] = (byte)(((two / 10) << 4) | (two % 10)); } }

        // fixe la disposition d'après la longueur de la réponse ; null si inconnue
        L Layout(int len) { L l = Fam(key, len); return l; }

        public override MemRec Read(string pre, int ch)
        {
            string sel = pre + ChHex(ch), cmd = "1A00" + sel, a = null; for (int tr = 0; tr < 2 && a == null && !Stop; tr++) a = Rig.AskPrefix(cmd + ";", cmd, 900);
            if (a == null) return null; string h = a.TrimEnd(';'); if (!h.StartsWith("1A00") || h.Length < 8) return null; h = h.Substring(4);
            if (h.EndsWith("FF") && h.Length <= (2 + (pre.Length / 2)) * 2 + 2) return null;   // canal vide : numéro puis FF
            L l = Layout(h.Length / 2); if (l == null) { CatLog.Event(key, "mémoire " + sel + " : longueur de réponse inattendue (" + h.Length / 2 + " octets)"); return null; }
            lay = l; byte[] b = FromHex(h); MemRec r = new MemRec(); r.Pre = pre; r.Ch = ch; r.Raw = h;
            r.Freq = BcdFreq(b, l.Freq); if (r.Freq <= 0) return null; r.Mode = b[l.Mode].ToString("X2");
            if (l.Tone >= 0) { int t = b[l.Tone] & 15; r.Tone = t > 3 ? 3 : t; }
            if (l.Dup >= 0) { int d = b[l.Dup] >> 4; r.Shift = d > 2 ? 0 : d; }
            if (l.Name >= 0) r.Tag = Encoding.ASCII.GetString(b, l.Name, l.NameLen).Trim();
            if (l.Sel >= 0 && l.TxSrc >= 0) r.Tx = (b[l.Sel] >> 4) == 1;   // split activé (information seulement)
            return r;
        }

        // applique les champs de r sur la trame d'origine r.Raw (ou une trame neuve) et renvoie les octets à envoyer
        // essai hors poste : construit une trame pour chaque famille et la relit (fréquence BCD, nom, copie TX)
        public static string SelfTest()
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            foreach (string[] t in new[] { new[] { "ic7610", "27" }, new[] { "ic7300", "41" }, new[] { "ic7300mk2", "47" }, new[] { "ic7410", "42" }, new[] { "ic7200", "19" }, new[] { "ic9700", "114" }, new[] { "ic9100", "107" }, new[] { "ic705", "115" }, new[] { "ic905", "68" } })
            {
                MemIcom m = new MemIcom(null, t[0]); L l = Fam(t[0], int.Parse(t[1])); if (l == null) { sb.AppendLine("ECHEC " + t[0] + " : pas de disposition pour " + t[1]); continue; }
                MemRec r = new MemRec(); r.Pre = t[0] == "ic9700" ? "02" : t[0] == "ic9100" ? "01" : t[0] == "ic705" || t[0] == "ic905" ? "0000" : ""; r.Ch = 12; r.Freq = 14074000; r.Mode = "01"; r.Tag = "TESTNAME"; r.Tone = 1; r.Shift = 2;
                byte[] b = m.Build(r, l); bool ok = b.Length == l.Len && BcdFreq(b, l.Freq) == 14074000 && b[l.Mode] == 1 && (l.Name < 0 || Encoding.ASCII.GetString(b, l.Name, 8) == "TESTNAME") && b[l.Pre + 1] == 0x12 && (l.TxSrc < 0 || BcdFreq(b, l.TxDst) == 14074000);
                sb.AppendLine((ok ? "OK    " : "ECHEC ") + t[0] + " : " + b.Length + " octets, 1A00" + ToHex(b).Substring(0, 24) + "…");
            }
            return sb.ToString();
        }
        byte[] Build(MemRec r, L l)
        {
            byte[] b = r.Raw.Length == l.Len * 2 ? FromHex(r.Raw) : null;
            if (b == null) { b = new byte[l.Len]; }
            if (l.Pre > 0) { byte[] p = FromHex(r.Pre); Array.Copy(p, 0, b, 0, Math.Min(p.Length, l.Pre)); }
            byte[] c = FromHex(ChHex(r.Ch)); b[l.Pre] = c[0]; b[l.Pre + 1] = c[1];
            PutFreq(b, l.Freq, r.Freq); b[l.Mode] = Convert.ToByte(r.Mode, 16); if (r.Raw.Length != l.Len * 2) b[l.Filt] = 1;
            if (l.Tone >= 0 && Tones.Length > r.Tone) { if (l.Dup == l.Tone) b[l.Tone] = (byte)((b[l.Tone] & 0x0F) | 0); b[l.Tone] = (byte)((b[l.Tone] & 0xF0) | r.Tone); }
            if (l.Dup >= 0) b[l.Dup] = (byte)((b[l.Dup] & 0x0F) | (r.Shift << 4));
            if (l.Name >= 0) { string n = (r.Tag ?? "").PadRight(l.NameLen).Substring(0, l.NameLen); for (int i = 0; i < l.NameLen; i++) { char ch = n[i]; b[l.Name + i] = (byte)(ch < 32 || ch > 126 ? 32 : ch); } }
            if (r.Raw.Length != l.Len * 2 && l.CallFields) for (int i = 0; i < 24; i++) b[l.UrPos + i] = 32;
            if (l.TxSrc >= 0) { Array.Copy(b, l.TxSrc, b, l.TxDst, l.TxLen); if (l.Sel >= 0) b[l.Sel] = (byte)(b[l.Sel] & 0x0F); }   // la copie TX reprend l'émission = réception (split coupé)
            return b;
        }

        public override string Write(MemRec r)
        {
            L l = lay; if (l == null) { foreach (int n in new[] { 27, 41, 47, 42, 19, 114, 107, 115, 68 }) { l = Layout(n); if (l != null) break; } }
            if (l == null) return "disposition inconnue pour ce poste"; string sel = r.Pre + ChHex(r.Ch);
            byte[] b = Build(r, l); Rig.Raw("1A00" + ToHex(b) + ";"); Thread.Sleep(350);
            MemRec back = Read(r.Pre, r.Ch); CatLog.Event(key, "mémoire " + sel + " écrite : 1A00" + ToHex(b));
            if (back == null) return "le poste n'a pas pris la mémoire " + sel + " (FA)";
            if (back.Freq != r.Freq) return "relu : " + back.Freq.ToString("N0") + " Hz (écrit : " + r.Freq.ToString("N0") + " Hz)";
            return null;
        }
        // effacement : « 1A 00 [groupe] cccc FF » (manuels Icom : le canal suivi de FF)
        public override string Erase(MemRec r)
        {
            string sel = r.Pre + ChHex(r.Ch); Rig.Raw("1A00" + sel + "FF;"); Thread.Sleep(350);
            CatLog.Event(key, "mémoire " + sel + " effacée : 1A00" + sel + "FF");
            return Read(r.Pre, r.Ch) == null ? null : "le poste a gardé la mémoire " + sel;
        }
        public override void Recall(MemRec r)
        {
            if (key == "ic705" || key == "ic905") Rig.Raw("08A0" + r.Pre + ";");   // groupe puis canal
            else if (key == "ic7100") Rig.Raw("08A0" + r.Pre + ";");              // banque A à E
            Rig.Raw("08" + ChHex(r.Ch) + ";");
        }
        public override MemRec Template(string pre, int ch)
        {
            L l = lay; if (l == null) foreach (int n in new[] { 27, 41, 47, 42, 19, 114, 107, 115, 68 }) { l = Layout(n); if (l != null) break; }
            if (l == null) return null; MemRec r = new MemRec(); r.Pre = pre; r.Ch = ch; r.Freq = 145500000; if (MaxMHz < 100) r.Freq = 14074000; r.Mode = r.Freq > 100000000 && Modes.Exists(delegate(string[] q) { return q[0] == "05"; }) ? "05" : "01"; return r;
        }
    }
}
