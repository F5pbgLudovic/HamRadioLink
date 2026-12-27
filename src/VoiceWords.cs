using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace HamRadioLink
{
    // Voix enregistrée mot à mot (2.39) : un dossier « data\voix\<nom> » contient un fichier WAV par mot (16 bits, mono), nommé d'après le mot sans accents : « megahertz.wav », « deux_cent.wav », « boite_d_accord.wav ».
    // La phrase est assemblée à partir de ces fichiers. Un mot manque : null, et la phrase entière est dite par une voix de Windows. Rien n'est fourni avec le programme.
    public static class VoiceWords
    {
        public const string Prefix = "mots:"; public const int Least = 40;      // un dossier de moins de 40 mots n'est pas proposé comme voix
        public static bool Is(string voiceId) { return voiceId != null && voiceId.StartsWith(Prefix, StringComparison.Ordinal); }
        public static volatile string Missing;                        // mot absent de la dernière phrase demandée (journal), null = phrase complète
        static string Root { get { return Path.Combine(Cfg.Dir ?? "", "voix"); } }

        // une voix = son dossier ; la liste des mots est relue quand le dossier change
        class Bank { public string Dir; public DateTime Stamp; public readonly Dictionary<string, string> Files = new Dictionary<string, string>(); public readonly Dictionary<string, short[]> Pcm = new Dictionary<string, short[]>(); public int Rate; public int Longest; }
        static readonly Dictionary<string, Bank> banks = new Dictionary<string, Bank>(StringComparer.OrdinalIgnoreCase);
        static Bank Load(string name)
        {
            string dir = Path.Combine(Root, name); lock (banks)
            {
                Bank b; if (!Directory.Exists(dir)) { banks.Remove(name); return null; } DateTime t = Directory.GetLastWriteTimeUtc(dir); if (banks.TryGetValue(name, out b) && b.Stamp == t) return b; b = new Bank(); b.Dir = dir; b.Stamp = t;
                foreach (string f in Directory.GetFiles(dir, "*.wav")) { string k = Path.GetFileNameWithoutExtension(f).ToLowerInvariant(); b.Files[k] = f; b.Longest = Math.Max(b.Longest, k.Split('_').Length); } banks[name] = b; return b;
            }
        }
        public static List<Voice.Installed> List()
        {
            List<Voice.Installed> r = new List<Voice.Installed>(); try { if (Directory.Exists(Root)) foreach (string d in Directory.GetDirectories(Root)) { string n = Path.GetFileName(d); Bank b = Load(n); if (b == null || b.Files.Count < Least) continue; Voice.Installed v = new Voice.Installed(); v.Id = Prefix + n; v.Name = n; r.Add(v); } } catch { } return r;
        }

        // voix rangée dans les réglages -> voix à utiliser : son dossier a changé de nom et il n'y a qu'une voix enregistrée, c'est elle
        public static string Real(string id)
        {
            if (!Is(id) || Directory.Exists(Path.Combine(Root, id.Substring(Prefix.Length)))) return id; List<Voice.Installed> l = List(); return l.Count == 1 ? l[0].Id : id;
        }

        // ------------------------------------------------------------ phrase -> suite de mots enregistrés
        // un mot en clair -> nom de son fichier : sans accents, en minuscules, tout le reste en « _ »
        public static string Key(string s) { StringBuilder b = new StringBuilder(); foreach (char c in s.Normalize(NormalizationForm.FormD)) if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) b.Append(char.IsLetterOrDigit(c) ? char.ToLowerInvariant(c) : '_'); return b.ToString(); }
        static readonly string[] Ones = "zéro,un,deux,trois,quatre,cinq,six,sept,huit,neuf,dix,onze,douze,treize,quatorze,quinze,seize,dix-sept,dix-huit,dix-neuf".Split(','), Tens = ",,vingt,trente,quarante,cinquante,soixante,soixante,quatre-vingt,quatre-vingt".Split(',');
        static string Two(int n) { if (n < 20) return Ones[n]; if (n == 80) return "quatre-vingts"; int d = n / 10, u = n % 10 + (d == 7 || d == 9 ? 10 : 0); return u == 0 ? Tens[d] : Tens[d] + ((u == 1 || u == 11) && d < 8 ? " et " : "-") + Ones[u]; }
        // 230 -> « deux cent », « trente » ; 2400 -> « deux mille », « quatre cent » ; 10489 -> « dix », « mille », « quatre cent », « quatre-vingt-neuf »
        public static List<string> Number(long n)
        {
            List<string> r = new List<string>(); if (n >= 1000) { long k = n / 1000; if (k == 1) r.Add("mille"); else if (k < 10) r.Add(Ones[k] + " mille"); else { r.AddRange(Number(k)); r.Add("mille"); } n %= 1000; if (n == 0) return r; }
            if (n >= 100) { r.Add(n < 200 ? "cent" : Ones[n / 100] + " cent"); n %= 100; if (n == 0) return r; } r.Add(Two((int)n)); return r;
        }
        // au singulier ou au pluriel, un mot se prononce pareil : « 1 heure » se dit avec l'enregistrement « heures »
        static string Take(Bank b, string k) { if (b.Files.ContainsKey(k)) return k; if (k.Length < 4) return null; string o = k.EndsWith("s") ? k.Substring(0, k.Length - 1) : k + "s"; return b.Files.ContainsKey(o) ? o : null; }
        class Piece { public string Key; public int Num; }            // Num : numéro du nombre d'où vient ce mot (0 = pas un nombre) ; Key null = pause courte, "" = pause longue
        static readonly Regex Tok = new Regex(@"\d+|[A-Za-zÀ-ÿ'’\-]+|[,;:.!?]", RegexOptions.CultureInvariant);
        // rend les clés des fichiers à enchaîner (null = virgule, "" = point) ; null si un mot n'est pas enregistré
        public static List<string> Plan(string text, string name) { Bank b = Load(name); return b == null ? null : Plan(text, b); }
        static List<string> Plan(string text, Bank b)
        {
            Missing = null; List<Piece> w = new List<Piece>(); int num = 0;
            foreach (Match m in Tok.Matches(text))
            {
                string t = m.Value; char c = t[0]; if (char.IsDigit(c)) { long n; if (t.Length > 9 || !long.TryParse(t, out n)) { Missing = t; return null; } num++; foreach (string p in Number(n)) foreach (string q in Key(p).Split('_')) w.Add(new Piece { Key = q, Num = num }); }
                else if (char.IsLetter(c)) foreach (string q in t.Trim('-', '\'').Split('-')) { if (q.Length > 0) w.Add(new Piece { Key = Key(q), Num = 0 }); } else if (w.Count > 0 && !string.IsNullOrEmpty(w[w.Count - 1].Key)) w.Add(new Piece { Key = c == ',' ? null : "", Num = 0 });
            }
            // le plus long enregistrement qui convient à chaque endroit (« largeur du filtre » avant « largeur ») ; jamais à cheval sur deux nombres
            List<string> r = new List<string>(); for (int i = 0; i < w.Count; )
            {
                if (string.IsNullOrEmpty(w[i].Key)) { r.Add(w[i].Key); i++; continue; } string k = "", best = null; int len = 0, first = 0;
                for (int j = i; j < w.Count && j - i < b.Longest && !string.IsNullOrEmpty(w[j].Key); j++) { if (w[j].Num > 0) { if (first == 0) first = w[j].Num; else if (first != w[j].Num) break; } k += (j > i ? "_" : "") + w[j].Key; string f = Take(b, k); if (f != null) { best = f; len = j - i + 1; } }
                if (best == null) { Missing = w[i].Key; return null; } r.Add(best); i += len;
            }
            while (r.Count > 0 && string.IsNullOrEmpty(r[r.Count - 1])) r.RemoveAt(r.Count - 1);
            // « dix mètres », « six mégahertz » : devant une consonne, le « s » final ne se dit pas ; enregistrement « dix_ » s'il existe
            for (int i = 0; i + 1 < r.Count; i++) { string k = r[i], n = r[i + 1]; if (string.IsNullOrEmpty(k) || string.IsNullOrEmpty(n) || !(k.EndsWith("six") || k.EndsWith("dix")) || n == "virgule" || n.Length < 3 || (n != "mille" && numKeys.Contains(n)) || "aeiouyh".IndexOf(n[0]) >= 0) continue; if (b.Files.ContainsKey(k + "_")) r[i] = k + "_"; }
            return r;
        }

        // ------------------------------------------------------------ assemblage du son
        static short[] Sound(Bank b, string key)
        {
            short[] s; lock (b.Pcm) if (b.Pcm.TryGetValue(key, out s)) return s; byte[] d = File.ReadAllBytes(b.Files[key]); int rate = 0; s = null;
            if (d.Length > 44 && Encoding.ASCII.GetString(d, 0, 4) == "RIFF") for (int p = 12; p + 8 <= d.Length; ) { string id = Encoding.ASCII.GetString(d, p, 4); int n = BitConverter.ToInt32(d, p + 4); if (n < 0) break; n = Math.Min(n, d.Length - p - 8); if (id == "fmt " && n >= 16) { if (BitConverter.ToInt16(d, p + 8) != 1 || BitConverter.ToInt16(d, p + 10) != 1 || BitConverter.ToInt16(d, p + 22) != 16) break; rate = BitConverter.ToInt32(d, p + 12); } else if (id == "data" && rate > 0) { s = new short[n / 2]; Buffer.BlockCopy(d, p + 8, s, 0, s.Length * 2); break; } p += 8 + n + (n & 1); }
            if (s == null || s.Length == 0 || (b.Rate != 0 && b.Rate != rate)) throw new IOException("son illisible : " + Path.GetFileName(b.Files[key]) + " (attendu : WAV 16 bits mono, même fréquence pour tous)"); b.Rate = rate; lock (b.Pcm) b.Pcm[key] = s; return s;
        }
        // phrase -> son ; null = un mot manque (Missing) ou un fichier est illisible
        public static short[] Make(string text, string voiceId, int speed, out int rate)
        {
            rate = 0; Bank b = Load(voiceId.Substring(Prefix.Length)); if (b == null) { Missing = "dossier de la voix absent"; return null; } List<string> l = Plan(text, b); if (l == null) return null; List<short[]> s = new List<short[]>();
            try { foreach (string k in l) s.Add(string.IsNullOrEmpty(k) ? null : Sound(b, k)); } catch (Exception ex) { Missing = ex.Message; return null; }
            rate = b.Rate; if (rate <= 0) { Missing = "phrase vide"; return null; } double f = Math.Pow(1.08, speed); List<short> o = new List<short>(rate * 3);
            for (int i = 0; i < l.Count; i++)
            {
                if (s[i] == null) { o.AddRange(new short[(int)((l[i] == null ? 0.16 : 0.30) * rate / f)]); continue; } o.AddRange(Math.Abs(f - 1) < 0.01 ? s[i] : Stretch(s[i], rate, f));
                if (i + 1 < l.Count && s[i + 1] != null) o.AddRange(new short[(int)(Gap(l[i], l[i + 1]) * rate / f)]);
            }
            return o.ToArray();
        }
        // silence entre deux mots (secondes) : très court dans un nombre (« deux cent » « trente ») et entre des lettres épelées, un peu plus long ailleurs
        static readonly HashSet<string> numKeys = MakeNum(); static HashSet<string> MakeNum() { HashSet<string> h = new HashSet<string>(); for (int i = 0; i < 100; i++) h.Add(Key(Two(i))); for (int i = 1; i < 10; i++) { h.Add(Key((i > 1 ? Ones[i] + " " : "") + "cent")); h.Add(Key((i > 1 ? Ones[i] + " " : "") + "mille")); } return h; }
        static double Gap(string a, string z) { bool na = numKeys.Contains(a.TrimEnd('_')), nz = numKeys.Contains(z); return na && nz ? 0.02 : a.Length == 1 && z.Length == 1 ? 0.035 : na || z == "virgule" || a == "virgule" ? 0.035 : 0.055; }

        // plus vite ou plus lentement sans changer la hauteur de la voix : morceaux de 25 ms, recollés là où les ondes se ressemblent (WSOLA)
        public static short[] Stretch(short[] x, int rate, double f)
        {
            int W = rate / 40 * 2, H = W / 2, S = rate / 160; if (x.Length < 2 * W) return x; int n = (int)(x.Length / f); double[] o = new double[n + 2 * W]; double[] w = new double[W]; for (int i = 0; i < W; i++) w[i] = 0.5 - 0.5 * Math.Cos(2 * Math.PI * (i + 0.5) / W); int prev = -H;
            for (int k = 0; k * H < n + H; k++)
            {
                int want = (int)Math.Round((k - 1) * H * f), at = want;
                if (k > 0)
                {   // suite naturelle du morceau précédent : le morceau choisi est celui qui lui ressemble le plus, à 6 ms près ; recherche grossière puis fine
                    int nat = prev + H; double best = double.MinValue; for (int pass = 0; pass < 2; pass++) { int c = at, st = pass == 0 ? 6 : 1, sp = pass == 0 ? S : 5; for (int d = -sp; d <= sp; d += st) { int p = (pass == 0 ? want : c) + d; double u = 0, e = 1; for (int i = 0; i < H; i += 4) { int a = p + i, z = nat + i; if (a < 0 || z < 0 || a >= x.Length || z >= x.Length) continue; u += (double)x[a] * x[z]; e += (double)x[a] * x[a]; } u /= Math.Sqrt(e); if (u > best) { best = u; at = p; } } }
                }
                for (int i = 0; i < W; i++) { int a = at + i, z = k * H + i - H; if (a >= 0 && a < x.Length && z >= 0 && z < o.Length) o[z] += x[a] * w[i]; } prev = at;
            }
            short[] r = new short[n]; for (int i = 0; i < n; i++) r[i] = (short)Math.Max(-32768, Math.Min(32767, Math.Round(o[i]))); int q = Math.Min(n / 4, rate / 100); for (int i = 0; i < q; i++) { r[n - 1 - i] = (short)(r[n - 1 - i] * i / q); } return r;
        }
    }
}
