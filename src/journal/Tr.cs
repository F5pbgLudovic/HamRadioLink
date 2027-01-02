using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;

namespace HamRadioLink.Journal
{
    // Langue du journal : les textes sont écrits en français dans le code ; les autres langues les traduisent (TrData.cs, texte français = clé).
    // Une traduction manquante laisse le texte français. Le choix se fait dans Configuration > Langue (réglage « jn.lang »).
    public static class Tr
    {
        public static readonly string[] Codes = { "fr", "en", "de", "es", "it", "nl", "pt", "pl", "cs", "sk", "sl", "hr", "hu", "ro", "bg", "el", "sv", "da", "nb", "fi", "et", "lv", "lt" };
        public static readonly string[] Names = { "Français", "English", "Deutsch", "Español", "Italiano", "Nederlands", "Português", "Polski", "Čeština", "Slovenčina", "Slovenščina", "Hrvatski", "Magyar", "Română", "Български", "Ελληνικά", "Svenska", "Dansk", "Norsk", "Suomi", "Eesti", "Latviešu", "Lietuvių" };
        static string code; static Dictionary<string, string> table, english;   // english : secours d'un texte pas encore traduit dans la langue choisie
        const char BS = (char)92;

        public static string Code
        {
            get { if (code == null) { if (HamRadioLink.Cfg.Dir == null) return "fr"; Load(ReadSetting()); } return code; }      // rien n'est retenu tant que les réglages ne sont pas lus : le journal revenait au français à chaque démarrage
            set { Load(value); try { HamRadioLink.Cfg.Set("jn.lang", code); HamRadioLink.Cfg.Save(); } catch { } }
        }
        static string ReadSetting() { try { return HamRadioLink.Cfg.Get("jn.lang", "fr"); } catch { return "fr"; } }
        static void Load(string c)
        {
            string k = Array.IndexOf(Codes, c) >= 0 ? c : "fr"; Dictionary<string, string> t = null, e = null;
            if (k != "fr") { t = Table(k); e = k == "en" ? t : Table("en"); }
            table = t; english = e; code = k;   // la langue en dernier : un autre fil ne la voit qu'une fois ses textes prêts
        }
        static Dictionary<string, string> Table(string k) { try { string gz; return TrData.Gz.TryGetValue(k, out gz) ? Parse(gz) : null; } catch { return null; } }
        static Dictionary<string, string> Parse(string b64)
        {
            Dictionary<string, string> d = new Dictionary<string, string>(StringComparer.Ordinal);
            using (GZipStream z = new GZipStream(new MemoryStream(Convert.FromBase64String(b64)), CompressionMode.Decompress))
            using (StreamReader r = new StreamReader(z, Encoding.UTF8))
            {
                string line; while ((line = r.ReadLine()) != null) { int t = line.IndexOf((char)9); if (t <= 0) continue; d[Unesc(line.Substring(0, t))] = Unesc(line.Substring(t + 1)); }
            }
            return d;
        }
        // la voix (2.46) peut parler une autre langue que celle du journal : texte français -> traduction dans la langue lang ; null = pas de traduction
        static readonly Dictionary<string, Dictionary<string, string>> spoken = new Dictionary<string, Dictionary<string, string>>(); static Dictionary<string, string> back; static string backOf;
        public static string In(string lang, string fr)
        {
            Dictionary<string, string> d; string t; lock (spoken) if (!spoken.TryGetValue(lang, out d)) spoken[lang] = d = Table(lang); return d != null && fr != null && d.TryGetValue(fr.Trim(), out t) && t.Length > 0 ? t : null;
        }
        // mots et courtes expressions de cette table, en minuscules et sans ponctuation finale : la voix s'en sert pour ce que sa propre table n'a pas ; pas les morceaux de phrase (« Les », « Connexion à »)
        static readonly Regex Piece = new Regex(@"(^|\s)(le|la|les|un|une|de|du|des|à|au|aux|dans|sur|par|pour|et|ou|en|depuis|vers)$|^le port$", RegexOptions.CultureInvariant);
        public static IEnumerable<KeyValuePair<string, string>> Terms(string lang)
        {
            Dictionary<string, string> d = Table(lang); if (d == null) yield break; char[] end = { ' ', ':', '.', '…', '*' }; foreach (KeyValuePair<string, string> p in d)
            {
                string k = p.Key.Trim().TrimEnd(end).Replace('’', '\'').ToLowerInvariant(), v = p.Value.Trim().TrimEnd(end).Replace('’', '\''); if (k.Length < 2 || k.Length > 60 || v.Length == 0 || v.IndexOfAny("/[]{}|\n;".ToCharArray()) >= 0) continue; bool plain = true; foreach (char c in k) if (!char.IsLetter(c) && c != ' ' && c != '\'' && c != '-') plain = false; if (plain && !Piece.IsMatch(k)) yield return new KeyValuePair<string, string>(k, v);
            }
        }
        // texte affiché, dans la langue du journal -> texte français d'origine ; null = il n'est pas traduit
        public static string Back(string shown)
        {
            string c = Code; Dictionary<string, string> d = table, e = english; if (c == "fr" || d == null) return null; if (backOf != c) { back = new Dictionary<string, string>(StringComparer.Ordinal); foreach (Dictionary<string, string> x in new Dictionary<string, string>[] { d, e }) if (x != null) foreach (KeyValuePair<string, string> p in x) if (!back.ContainsKey(p.Value)) back[p.Value] = p.Key; backOf = c; }
            string t; return back.TryGetValue((shown ?? "").Trim(), out t) ? t : null;
        }
        // fichier de traduction : une ligne « texte français TAB traduction », avec BS BS, BS n, BS r, BS t pour les caractères spéciaux
        public static string Esc(string s)
        {
            StringBuilder b = new StringBuilder();
            foreach (char c in s) { if (c == BS) { b.Append(BS); b.Append(BS); } else if (c == (char)10) { b.Append(BS); b.Append('n'); } else if (c == (char)13) { b.Append(BS); b.Append('r'); } else if (c == (char)9) { b.Append(BS); b.Append('t'); } else b.Append(c); }
            return b.ToString();
        }
        public static string Unesc(string s)
        {
            if (s.IndexOf(BS) < 0) return s; StringBuilder b = new StringBuilder();
            for (int i = 0; i < s.Length; i++) { char c = s[i]; if (c == BS && i + 1 < s.Length) { char n = s[++i]; b.Append(n == 'n' ? (char)10 : n == 'r' ? (char)13 : n == 't' ? (char)9 : n); } else b.Append(c); }
            return b.ToString();
        }

        // Traduit un texte français (les espaces de début et de fin sont conservés).
        // clés restées en anglais : ce que l'interface française en montre (2.50) ; les autres langues gardent leur traduction
        static readonly Dictionary<string, string> frenchText = new Dictionary<string, string>(StringComparer.Ordinal) { { "Layout : colonnes affichées", "Colonnes affichées" }, { "Check for updates", "Chercher une mise à jour" }, { "Update now", "Mettre à jour" }, { "Backups folder", "Sauvegardes" }, { "MariaDB engine", "Moteur MariaDB" } };
        static string InFrench(string s) { string t; return frenchText.TryGetValue(s, out t) ? t : s.IndexOf("Online services", StringComparison.Ordinal) < 0 ? s : s.Replace("Tools > ", "Outils > ").Replace("Online services", "Services en ligne"); }
        public static string T(string fr)
        {
            if (string.IsNullOrEmpty(fr)) return fr; if (Code == "fr") return InFrench(fr); Dictionary<string, string> d = table, e = english; if (d == null && e == null) return fr;
            int a = 0, z = fr.Length; while (a < z && char.IsWhiteSpace(fr[a])) a++; while (z > a && char.IsWhiteSpace(fr[z - 1])) z--; if (a == z) return fr;
            string core = fr.Substring(a, z - a), t = null; if ((d == null || !d.TryGetValue(core, out t) || t.Length == 0) && (e == null || !e.TryGetValue(core, out t) || t.Length == 0)) return fr;
            return fr.Substring(0, a) + t + fr.Substring(z);
        }
    }
}
