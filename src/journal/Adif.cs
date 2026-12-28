using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace HamRadioLink.Journal
{
    // Import / export ADIF <-> colonnes l'autre logiciel (COL_xxx)
    public static class Adif
    {
        static readonly HashSet<string> NoExport = new HashSet<string> { "COL_PRIMARY_KEY", "COL_TIME_ON", "COL_TIME_OFF", "COL_FREQ", "COL_FREQ_RX", "COL_FORCE_INIT", "COL_HRDCOUNTRYNO", "COL_ISMULTIPLIER", "COL_ROVERLOCATION", "COL_PUBLIC_KEY", "COL_BIOGRAPHY",
            "COL_USER_DEFINED_0","COL_USER_DEFINED_1","COL_USER_DEFINED_2","COL_USER_DEFINED_3","COL_USER_DEFINED_4","COL_USER_DEFINED_5","COL_USER_DEFINED_6","COL_USER_DEFINED_7","COL_USER_DEFINED_8","COL_USER_DEFINED_9" };

        static string AdifName(string col)
        {
            string n = col.Substring(4);
            switch (n) { case "CHECK": return "CHECK"; case "AGE": return "AGE"; default: return n; }
        }

        internal static string Field(string name, string v) { return "<" + name + ":" + Encoding.UTF8.GetByteCount(v) + ">" + v; }

        public static string Export(IEnumerable<Qso> qsos) { int bad; return Head() + Records(qsos, out bad); }
        public static string Head() { return Tr.T("HamRadioLink ADIF export\r\n") + Field("ADIF_VER", "3.1.4") + Field("PROGRAMID", "HamRadioLink") + "\r\n<EOH>\r\n\r\n"; }
        // Les fiches seules : un gros journal est écrit paquet par paquet
        public static string Records(IEnumerable<Qso> qsos, out int bad)
        {
            StringBuilder sb = new StringBuilder(); bad = 0;
            foreach (Qso q in qsos)
            {
                int mark = sb.Length;
                try { OneQso(sb, q); }
                catch { sb.Length = mark; bad++; }   // 1.13 : un contact défectueux est ignoré, l'export continue
            }
            return sb.ToString();
        }

        // Texte d'un fichier ou d'un message ADIF : UTF-8 s'il en est vraiment, sinon Windows-1252 (beaucoup de logiciels), sans quoi les accents seraient perdus.
        // Fichier mélangé (deux journaux mis bout à bout) : chaque ligne est lue pour elle-même.
        public static string Decode(byte[] b)
        {
            if (b.Length >= 3 && b[0] == 0xEF && b[1] == 0xBB && b[2] == 0xBF) return Encoding.UTF8.GetString(b, 3, b.Length - 3);
            if (b.Length >= 2 && b[0] == 0xFF && b[1] == 0xFE) return Encoding.Unicode.GetString(b, 2, b.Length - 2);
            if (b.Length >= 2 && b[0] == 0xFE && b[1] == 0xFF) return Encoding.BigEndianUnicode.GetString(b, 2, b.Length - 2);
            Encoding strict = new UTF8Encoding(false, true), win = Encoding.GetEncoding(1252);
            try { return strict.GetString(b); } catch (DecoderFallbackException) { }
            StringBuilder sb = new StringBuilder(b.Length);
            for (int i = 0; i < b.Length; )
            {
                int e = Array.IndexOf(b, (byte)10, i); e = e < 0 ? b.Length : e + 1;
                try { sb.Append(strict.GetString(b, i, e - i)); } catch (DecoderFallbackException) { sb.Append(win.GetString(b, i, e - i)); }
                i = e;
            }
            return sb.ToString();
        }
        public static string ReadFile(string path) { return Decode(File.ReadAllBytes(path)); }

        static void OneQso(StringBuilder sb, Qso q)
        {
            {
                DateTime on, off;
                if (DateTime.TryParse(q.S("COL_TIME_ON"), CultureInfo.InvariantCulture, DateTimeStyles.None, out on))
                { sb.Append(Field("QSO_DATE", on.ToString("yyyyMMdd"))).Append(Field("TIME_ON", on.ToString("HHmmss"))); }
                if (DateTime.TryParse(q.S("COL_TIME_OFF"), CultureInfo.InvariantCulture, DateTimeStyles.None, out off))
                { sb.Append(Field("QSO_DATE_OFF", off.ToString("yyyyMMdd"))).Append(Field("TIME_OFF", off.ToString("HHmmss"))); }
                long hz; double mhz;
                if (long.TryParse(q.S("COL_FREQ"), out hz) && hz > 0) sb.Append(Field("FREQ", (hz / 1e6).ToString("0.000000", CultureInfo.InvariantCulture)));
                if (long.TryParse(q.S("COL_FREQ_RX"), out hz) && hz > 0) sb.Append(Field("FREQ_RX", (hz / 1e6).ToString("0.000000", CultureInfo.InvariantCulture)));
                foreach (KeyValuePair<string, string> kv in q)
                {
                    if (NoExport.Contains(kv.Key) || string.IsNullOrEmpty(kv.Value) || kv.Value == "0" || kv.Value == "0.0") continue;
                    string v = kv.Value;
                    if (kv.Key.EndsWith("DATE") && kv.Key != "COL_QSO_DATE")
                    { DateTime d; if (DateTime.TryParse(v, CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) v = d.ToString("yyyyMMdd"); else continue; }
                    sb.Append(Field(AdifName(kv.Key), v));
                }
                sb.Append("<EOR>\r\n");
            }
        }

        // Lit un fichier ADIF : renvoie une liste de dictionnaires {NOM_ADIF -> valeur}
        public static List<Dictionary<string, string>> Parse(string text)
        {
            List<Dictionary<string, string>> list = new List<Dictionary<string, string>>();
            int i = text.IndexOf("<eoh>", StringComparison.OrdinalIgnoreCase);
            i = i < 0 ? 0 : i + 5;
            Dictionary<string, string> cur = new Dictionary<string, string>();
            while (i < text.Length)
            {
                int lt = text.IndexOf('<', i);
                if (lt < 0) break;
                int gt = text.IndexOf('>', lt);
                if (gt < 0) break;
                string tag = text.Substring(lt + 1, gt - lt - 1);
                string[] p = tag.Split(':');
                string name = p[0].ToUpperInvariant();
                if (name == "EOR") { if (cur.Count > 0) list.Add(cur); cur = new Dictionary<string, string>(); i = gt + 1; continue; }
                int len;
                if (p.Length >= 2 && int.TryParse(p[1], out len))
                {
                    int take = Take(text, gt + 1, Math.Max(0, len));
                    cur[name] = text.Substring(gt + 1, take); i = gt + 1 + take;
                }
                else i = gt + 1;
            }
            return list;
        }

        // Nombre de caractères de la valeur : la longueur ADIF est comptée en octets (UTF-8) par certains logiciels, en caractères par d'autres.
        // C'est la suite du texte qui tranche : une valeur est suivie d'un « < » (ou de la fin).
        static int Take(string s, int at, int len)
        {
            int chars = Math.Min(len, s.Length - at), n = 0, bytes = 0;
            while (n < chars)
            {
                char c = s[at + n]; bool pair = char.IsHighSurrogate(c) && at + n + 1 < s.Length; int w = c < 0x80 ? 1 : c < 0x800 ? 2 : pair ? 4 : 3;
                if (bytes + w > len) break; bytes += w; n += pair ? 2 : 1;
            }
            n = Math.Min(n, chars); return n == chars || Ends(s, at + n) || !Ends(s, at + chars) ? n : chars;
        }
        static bool Ends(string s, int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; return i >= s.Length || s[i] == '<'; }

        // Fréquence d'un ADIF en Hz. Norme : MHz (« 14.074 »), mais certains logiciels (OPSLOG...) écrivent des kHz, des Hz ou une virgule décimale :
        // on teste les trois échelles et on garde celle qui tombe dans la bande du contact (champ BAND) ; sans bande, une valeur de 1000 à 99999 est lue en kHz,
        // une valeur de 100000 et plus en Hz. Retourne -1 si la valeur est illisible, -2 si elle est incompatible avec la bande indiquée.
        static readonly string[] BandNames = { "2190m", "630m", "560m", "160m", "80m", "60m", "40m", "30m", "20m", "17m", "15m", "12m", "10m", "8m", "6m", "5m", "4m", "2m", "1.25m", "70cm", "33cm", "23cm", "13cm", "9cm", "6cm", "3cm", "1.25cm", "6mm", "4mm", "2.5mm", "2mm", "1mm" };
        static readonly double[][] BandMhz = { new[] { 0.13, 0.14 }, new[] { 0.47, 0.48 }, new[] { 0.5, 0.51 }, new[] { 1.8, 2.0 }, new[] { 3.5, 4.0 }, new[] { 5.06, 5.45 }, new[] { 7.0, 7.3 }, new[] { 10.1, 10.15 }, new[] { 14.0, 14.35 }, new[] { 18.068, 18.168 }, new[] { 21.0, 21.45 }, new[] { 24.89, 24.99 }, new[] { 28.0, 29.7 }, new[] { 40.0, 45.0 }, new[] { 50.0, 54.0 }, new[] { 54.000001, 69.9 }, new[] { 70.0, 71.0 }, new[] { 144.0, 148.0 }, new[] { 222.0, 225.0 }, new[] { 420.0, 450.0 }, new[] { 902.0, 928.0 }, new[] { 1240.0, 1300.0 }, new[] { 2300.0, 2450.0 }, new[] { 3300.0, 3500.0 }, new[] { 5650.0, 5925.0 }, new[] { 10000.0, 10500.0 }, new[] { 24000.0, 24250.0 }, new[] { 47000.0, 47200.0 }, new[] { 75500.0, 81000.0 }, new[] { 119980.0, 123000.0 }, new[] { 134000.0, 149000.0 }, new[] { 241000.0, 250000.0 } };
        public static long FreqHz(string value, string band)
        {
            double v; string s = (value ?? "").Trim().Replace(',', '.'); if (!double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) || v <= 0 || double.IsInfinity(v)) return -1;
            int bi = Array.IndexOf(BandNames, (band ?? "").Trim().ToLowerInvariant());
            double[] cand = { v, v / 1000.0, v / 1e6 };   // MHz, kHz, Hz
            if (bi >= 0) { foreach (double m in cand) if (m >= BandMhz[bi][0] * 0.95 && m <= BandMhz[bi][1] * 1.05) return (long)Math.Round(m * 1e6); return -2; }   // bande connue mais fréquence incompatible : saisie erronée, non enregistrée
            double mhz = v >= 100000 ? v / 1e6 : v >= 1000 && !(bi >= 0 && BandMhz[bi][0] >= 1000) ? v / 1000.0 : v;
            return (long)Math.Round(mhz * 1e6);
        }

        public static Qso ToQso(Dictionary<string, string> a, PeerLog log)
        {
            Qso q = new Qso();
            string on = FmtDt(Get(a, "QSO_DATE"), Get(a, "TIME_ON")), t2 = Get(a, "TIME_OFF").Trim(), off = t2.Length > 0 ? FmtDt(Get(a, "QSO_DATE_OFF"), t2) : null;
            if (on != null) q["COL_TIME_ON"] = on;
            if (off == null && on != null)      // fin sans date : le même jour, ou le lendemain si le contact a passé minuit
            {
                off = t2.Length > 0 ? FmtDt(Get(a, "QSO_DATE"), t2) : on;
                if (off != null && string.CompareOrdinal(off, on) < 0) off = DateTime.Parse(off, CultureInfo.InvariantCulture).AddDays(1).ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
            }
            if (off != null) q["COL_TIME_OFF"] = off;
            string big = null;
            foreach (KeyValuePair<string, string> kv in a)
            {
                string n = kv.Key, col = "COL_" + n;
                if (n == "QSO_DATE" || n == "TIME_ON" || n == "QSO_DATE_OFF" || n == "TIME_OFF") continue;
                if (n == "FREQ" || n == "FREQ_RX")
                {
                    long hz = FreqHz(kv.Value, Get(a, "BAND"));
                    if (hz == -2) { if (n == "FREQ") big = "[FREQ " + kv.Value.Trim() + " ?]"; }
                    else if (hz > int.MaxValue) { if (n == "FREQ") big = "[FREQ " + (hz / 1e6).ToString("0.######", CultureInfo.InvariantCulture) + " MHz]"; }   // la colonne COL_FREQ est un entier 32 bits (2,147 GHz au plus) : la valeur passe dans le commentaire
                    else if (hz > 0) q[col] = hz.ToString();
                    continue;
                }
                if (!log.Has(col)) continue;
                ColInfo c = log.Col(col);
                if (c.DateTime) { string dt = FmtDt(kv.Value, ""); if (dt != null) q[col] = dt; continue; }
                q[col] = kv.Value;
            }
            if (big != null) q["COL_COMMENT"] = (q.S("COL_COMMENT").Length > 0 ? q.S("COL_COMMENT") + " " : "") + big;
            return q;
        }

        static string Get(Dictionary<string, string> a, string k) { string v; return a.TryGetValue(k, out v) ? v : ""; }

        static string Digits(string s) { StringBuilder b = new StringBuilder(); foreach (char c in s ?? "") if (c >= '0' && c <= '9') b.Append(c); return b.ToString(); }      // « 2026-12-27 », « 14:05 » : écritures hors norme mais claires
        // « 20261227 » et « 1405 » ou « 140530 » -> « 2026-12-27 14:05:30 » ; null si la date ou l'heure n'existe pas
        static string FmtDt(string d, string t)
        {
            d = Digits(d); t = Digits(t); if (t.Length == 3) t = "0" + t; if (t.Length < 6) t = t.PadRight(6, '0'); DateTime x;
            return d.Length == 8 && DateTime.TryParseExact(d + t.Substring(0, 6), "yyyyMMddHHmmss", CultureInfo.InvariantCulture, DateTimeStyles.None, out x) && x.Year > 1900 ? x.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) : null;
        }
    }
}
