using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

namespace HamRadioLink
{
    // Langue de la voix (2.40). Partout dans le programme, les phrases sont fabriquées en français ; elles sont traduites ici au moment d'être dites, jamais pendant le suivi du poste.
    // Table VoiceLang.txt : une ligne par texte, une colonne par langue. {0} = un morceau à traduire aussi, {=0} = un morceau laissé tel quel (nom d'un poste, phrase entendue), {#0} = un nombre ; « a/b/c » = masculin/féminin/neutre ; « [a;b;c] » = formes d'une unité selon le nombre qui précède. En français, la phrase passe telle quelle.
    public static class VoiceLang
    {
        public static readonly string[] Codes = { "fr", "en", "de", "es", "it", "nl", "pt", "pl", "cs", "sk", "sl", "hr", "hu", "ro", "bg", "el", "sv", "da", "nb", "fi" };      // celles du journal pour lesquelles Windows a une voix (pas d'estonien, de letton ni de lituanien)
        static readonly int[] Primary = { 0x0C, 0x09, 0x07, 0x0A, 0x10, 0x13, 0x16, 0x15, 0x05, 0x1B, 0x24, 0x1A, 0x0E, 0x18, 0x02, 0x08, 0x1D, 0x06, 0x14, 0x0B };      // langue principale, dans la numérotation de Windows
        static readonly string[] Fem = "française,anglaise,allemande,espagnole,italienne,néerlandaise,portugaise,polonaise,tchèque,slovaque,slovène,croate,hongroise,roumaine,bulgare,grecque,suédoise,danoise,norvégienne,finnoise".Split(',');
        static readonly string[] Masc = "français,anglais,allemand,espagnol,italien,néerlandais,portugais,polonais,tchèque,slovaque,slovène,croate,hongrois,roumain,bulgare,grec,suédois,danois,norvégien,finnois".Split(',');
        static int At(string code) { return Math.Max(0, Array.IndexOf(Codes, code)); }
        public static int Id(string code) { return Primary[At(code)]; }
        public static string Name(string code) { return Journal.Tr.Names[Array.IndexOf(Journal.Tr.Codes, code)]; }      // « Deutsch »
        public static string Adj(string code) { return Fem[At(code)]; }          // « voix allemande »
        public static string Noun(string code) { return Masc[At(code)]; }        // « allemand »

        // langue choisie dans Paramètres > Voix ; sans choix, celle de Windows, ou l'anglais si elle n'est pas dans la liste
        public static string Code { get { string c = Cfg.Get("voix.langue", ""); return Array.IndexOf(Codes, c) >= 0 ? c : Windows; } }
        static readonly string Windows = OfWindows();
        static string OfWindows() { string c = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName; if (c == "no" || c == "nn") c = "nb"; return Array.IndexOf(Codes, c) >= 0 ? c : "en"; }
        // retenue dès que la voix ou les ordres parlés sont activés : changer la langue de Windows ne change plus celle de la voix
        public static void Keep() { if (Cfg.Get("voix.langue", "").Length == 0) Cfg.Set("voix.langue", Code); }
        // réglages venus de la 2.39, où la voix n'existait qu'en français : elle le reste
        public static void Upgrade() { if (Cfg.Get("voix.langue", "").Length == 0 && (Cfg.GetBool("voix.touches", false) || Cfg.GetBool("voix.ordres.touche", false))) Cfg.Set("voix.langue", "fr"); }

        // ------------------------------------------------------------ table des textes
        class Pattern { public Regex Rx; public string To; public string[] Tag; public bool[] Raw; public int Size; }
        class Table { public string Code; public readonly Dictionary<string, string> Map = new Dictionary<string, string>(); public readonly List<Pattern> Pats = new List<Pattern>(); public int Longest; public string Sub, Then, See, Zero, Comma; }
        static string[][] rows; static readonly Dictionary<string, Table> tables = new Dictionary<string, Table>(); static readonly Regex Hole = new Regex(@"\{([=#]?)\d\}", RegexOptions.CultureInvariant);
        static string[][] Rows()
        {
            if (rows != null) return rows; List<string[]> l = new List<string[]>(); using (StreamReader r = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("voix-langues.txt"), Encoding.UTF8)) { string s; while ((s = r.ReadLine()) != null) if (s.Length > 0) l.Add(s.Split('|')); }
            return rows = l.ToArray();
        }
        static Table Get(string code)
        {
            lock (tables)
            {
                Table t; if (tables.TryGetValue(code, out t)) return t; t = new Table(); t.Code = code; int col = Array.IndexOf(Rows()[0], code);
                for (int i = 1; i < rows.Length; i++)
                {
                    string fr = rows[i][0].ToLowerInvariant().Replace("heure ", "heures "), to = rows[i][col]; MatchCollection m = Hole.Matches(fr); if (m.Count == 0) { t.Map[fr] = to; t.Longest = Math.Max(t.Longest, fr.Split(' ').Length); continue; }
                    Pattern p = new Pattern(); p.To = to; p.Tag = new string[m.Count]; p.Raw = new bool[m.Count]; StringBuilder b = new StringBuilder("^"); int at = 0; for (int k = 0; k < m.Count; k++) { b.Append(Regex.Escape(fr.Substring(at, m[k].Index - at)) + (m[k].Groups[1].Value == "#" ? @"(\d+)" : "(.+?)")); at = m[k].Index + m[k].Length; p.Tag[k] = m[k].Value; p.Raw[k] = m[k].Groups[1].Length > 0; }
                    p.Size = fr.Length; p.Rx = new Regex(b + Regex.Escape(fr.Substring(at)) + "$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant); t.Pats.Add(p); if (fr == "{0} secondaire") t.Sub = to;
                }
                foreach (KeyValuePair<string, string> p in Journal.Tr.Terms(code)) { string k = p.Key.Replace("heure ", "heures "); if (!t.Map.ContainsKey(k)) { t.Map[k] = p.Value; t.Longest = Math.Max(t.Longest, k.Split(' ').Length); } }      // mots du journal, déjà traduits
                t.Pats.Sort(delegate(Pattern a, Pattern z) { return z.Size.CompareTo(a.Size); }); t.Then = t.Map["puis"]; t.See = t.Map["voir l'écran"]; t.Zero = t.Map["zéro"]; t.Comma = t.Map["virgule"]; return tables[code] = t;      // la phrase la plus précise d'abord
            }
        }
        public static IEnumerable<string> Keys() { for (int i = 1; i < Rows().Length; i++) yield return rows[i][0]; }
        public static string[][] All { get { return Rows(); } }

        // ------------------------------------------------------------ traduction
        public static string Say(string fr) { return To(Code, fr); }
        static readonly Regex End = new Regex(@"\s*([.?!…]+)(?:\s+|$)", RegexOptions.CultureInvariant);
        public const char Mark = '\u0001';      // entre deux marques : texte déjà écrit dans la langue de la voix
        static readonly Regex Rim = new Regex(@"^([\s,.:;]*)(.*?)([\s,.:;]*)$", RegexOptions.CultureInvariant | RegexOptions.Singleline);
        // ce texte français a-t-il une traduction complète dans la langue de la voix ?
        public static bool Knows(string fr) { return Knows(Code, fr); }
        public static bool Knows(string c, string fr)
        {
            if (c == "fr" || string.IsNullOrEmpty(fr)) return true; Table t = Get(c); foreach (string s in End.Split(fr)) { if (s.Trim(' ', '.', '?', '!', '…').Length == 0) continue; List<string> miss = new List<string>(); if (Phrase(t, s.Trim(), miss).Contains(t.See) || miss.Count > 0) return false; } return true;
        }
        public static string To(string code, string fr)
        {
            if (string.IsNullOrEmpty(fr)) return fr;
            if (fr.IndexOf(Mark) >= 0)
            {
                string[] q = fr.Split(Mark); StringBuilder all = new StringBuilder(); for (int i = 0; i < q.Length; i++)
                {
                    string a = "", x = q[i], z = ""; if (i % 2 == 0) { Match m = Rim.Match(x); a = m.Groups[1].Value.Trim(); z = m.Groups[3].Value.Trim(); x = To(code, m.Groups[2].Value); }      // la ponctuation reste collée au texte qui la précède
                    all.Append(a); if (x.Length > 0) all.Append(all.Length > 0 ? " " : "").Append(x); all.Append(z);
                }
                return all.ToString();
            }
            if (code == "fr") return fr; Table t = Get(code); StringBuilder b = new StringBuilder(); int p = 0; foreach (Match m in End.Matches(fr)) { Add(b, t, fr.Substring(p, m.Index - p), m.Groups[1].Value); p = m.Index + m.Length; } if (p < fr.Length) Add(b, t, fr.Substring(p), ""); return b.ToString();
        }
        static void Add(StringBuilder b, Table t, string s, string end)
        {
            s = s.Trim(); if (s.Length == 0) return; List<string> miss = new List<string>(); string r = Phrase(t, s, miss); Note(miss);
            r = miss.Count > 2 ? t.See : Count(t, r);      // message libre, jamais prévu ici : pas de français lu par une voix étrangère
            if (char.IsUpper(s[0])) r = VoiceOrders.Cap(r); if (end.IndexOf('?') >= 0) { if (t.Code == "el") end = end.Replace('?', ';'); if (t.Code == "es") r = "¿" + r; } b.Append(b.Length > 0 ? " " : "").Append(r).Append(end);
        }
        static readonly Regex One = new Regex(@"(?<=(?:^|[ ,])[01](?: virgule \d+)? )(ligne|contact|spot|mémoire|caractère|coupure|point(?! \d)|valeur(?= lue|,|$)|réglage(?= envoyé)|non confirmée|décibel|milliseconde|seconde|minute|watt|degré|kilomètre|centimètre|millimètre|volt|ampère)(?: (supprimé|copié|coupé|collé|envoyé|lue?|écrite))?(?=[ ,]|$)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        static string Phrase(Table t, string s, List<string> miss)
        {
            string r; s = s.Replace(" ,", ",").Replace('’', '\'').Replace('\u00A0', ' ').Replace("heure ", "heures ").Replace("Heure ", "Heures ").Replace("heure,", "heures,").Trim(); if (s.IndexOf("0 ", StringComparison.Ordinal) >= 0 || s.IndexOf("1 ", StringComparison.Ordinal) >= 0) s = One.Replace(s, delegate(Match m) { return m.Groups[1].Value + "s" + (m.Groups[2].Length > 0 ? " " + m.Groups[2].Value + "s" : ""); });      // la table ne connaît que le pluriel : « 1 contact supprimé »
            if (t.Map.TryGetValue(s.ToLowerInvariant(), out r)) return Agree(t.Code, r, "");
            foreach (Pattern p in t.Pats)
            {
                Match m = p.Rx.Match(s); if (!m.Success || m.Groups[1].Value.EndsWith(",") || (p.To == t.Sub && Valued.Contains(m.Groups[1].Value.ToLowerInvariant()))) continue; string[] v = new string[p.Tag.Length]; string noun = ""; for (int k = 0; k < v.Length; k++) { v[k] = m.Groups[k + 1].Value; if (p.Raw[k]) { v[k] = v[k].Replace(", puis ", ", " + t.Then + " "); continue; } v[k] = Phrase(t, v[k], miss); if (noun.Length == 0) noun = v[k]; }
                r = Agree(t.Code, p.To, noun); for (int k = 0; k < v.Length; k++) r = r.Replace(p.Tag[k], v[k]); return r;
            }
            int i = s.IndexOf(" ; ", StringComparison.Ordinal); if (i > 0) return Part(t, s.Substring(0, i), miss) + ", " + Part(t, s.Substring(i + 3), miss);      // une virgule : en grec, le point-virgule est le point d'interrogation
            i = s.IndexOf(" : ", StringComparison.Ordinal); if (i > 0) return Part(t, s.Substring(0, i), miss) + ": " + Part(t, s.Substring(i + 3), miss);
            i = s.IndexOf(", ", StringComparison.Ordinal); return i > 0 ? Part(t, s.Substring(0, i), miss) + ", " + Part(t, s.Substring(i + 2), miss) : Words(t, s, miss);
        }
        // morceau d'une phrase : s'il est inconnu, lui seul est remplacé par « voir l'écran »
        static string Part(Table t, string s, List<string> miss) { List<string> m = new List<string>(); string r = Phrase(t, s, m); if (m.Count <= 2) { miss.AddRange(m); return r; } Note(m); return t.See; }
        // suite de mots : à chaque endroit, le plus long texte connu (« largeur du filtre » avant « largeur ») ; les nombres et les lettres épelées passent tels quels
        static string Words(Table t, string s, List<string> miss)
        {
            string[] w = s.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); List<string> o = new List<string>(); int had = miss.Count;
            for (int i = 0; i < w.Length; )
            {
                string k = "", hit = null, r; int len = 1; for (int j = i; j < w.Length && j - i < t.Longest; j++) { k += (j > i ? " " : "") + w[j].ToLowerInvariant(); if (t.Map.TryGetValue(k, out r)) { hit = r; len = j - i + 1; } }
                string noun = string.Join(" ", o.ToArray()); if (hit != null && len == 1 && w[i] == "secondaire" && i > 0 && i + 1 < w.Length && !Valued.Contains(string.Join(" ", w, 0, i).ToLowerInvariant())) { o.Clear(); o.Add(Agree(t.Code, t.Sub, noun).Replace("{0}", noun)); }      // « volume secondaire 50 » : l'adjectif porte sur tout le nom
                else { if (hit == null && !Free(w[i])) miss.Add(w[i]); o.Add(hit != null ? Agree(t.Code, hit, noun) : w[i]); } i += len;
            }
            if (Gaps != null && miss.Count > had) Gaps.Add(s); return string.Join(" ", o.ToArray());
        }
        public static HashSet<string> Gaps;      // essais : morceaux de phrase dont un mot au moins n'a pas de traduction
        static readonly HashSet<string> Valued = new HashSet<string>("bande active,bande de commande,destination,émission sur,réception".Split(','));      // réglages dont « secondaire » est une valeur
        // accord : la table porte « secundario/secundaria » (masculin/féminin/neutre) ; le genre se lit à la fin du premier mot du nom
        static readonly Regex Forms = new Regex(@"([^\s/]+)/([^\s/]+)(?:/([^\s/]+))?", RegexOptions.CultureInvariant);
        static string Agree(string code, string s, string noun)
        {
            if (s.IndexOf('/') < 0) return s; int g = Gender(code, noun); return Forms.Replace(s, delegate(Match m) { return m.Groups[g == 2 && !m.Groups[3].Success ? 1 : g + 1].Value; });
        }
        static int Gender(string code, string noun)
        {
            string w = ""; foreach (string x in noun.ToLowerInvariant().Split(' ')) if (x.Length > 1) { w = x; break; } if (w.Length == 0) return code == "el" ? 2 : 0; Func<string, bool> end = delegate(string l) { foreach (string e in l.Split(' ')) if (w.EndsWith(e, StringComparison.Ordinal)) return true; return false; };
            switch (code)
            {
                case "es": return end("a ción sión dad") && !end("ma") ? 1 : 0;
                case "it": return end("a zione sione tà") && !end("ma") ? 1 : 0;
                case "pt": return end("a ção são dade") && !end("ma") ? 1 : 0;
                case "ro": return end("ă a e") ? 1 : 0;
                case "pl": return end("a ość moc") ? 1 : end("o e ę") ? 2 : 0;
                case "sk": return end("a osť eň") ? 1 : end("o e é") ? 2 : 0;
                case "sl": return end("a ost raven tev moč") ? 1 : end("o e") ? 2 : 0;
                case "hr": return end("a ost") ? 1 : end("o e") ? 2 : 0;
                case "bg": return end("а я") ? 1 : end("о е") ? 2 : 0;
                case "el": return end("πλάτος") ? 2 : end("ος ός ής") ? 0 : end("α ά η ή") && !end("μα") ? 1 : 2;
            }
            return 0;
        }
        // unité : « [megaherc;megaherce;megaherców;megaherca] » dans la table ; 3 megaherce, 14 megaherców, 1 przecinek 5 megaherca
        static string Count(Table t, string s)
        {
            for (int a, from = 0; (a = s.IndexOf('[', from)) >= 0; )
            {
                int z = s.IndexOf(']', a), n; string[] f = z < 0 ? new string[0] : s.Substring(a + 1, z - a - 1).Split(';'); if (f.Length != UnitForms(t.Code)) { from = a + 1; continue; } string[] w = s.Substring(0, a).Trim().Split(' '); int k = w.Length - 1; if (!Digits(w[k]) || !int.TryParse(w[k], NumberStyles.None, CultureInfo.InvariantCulture, out n)) n = -1;
                while (k > 0 && (w[k] == t.Zero || Digits(w[k]))) k--; bool dec = k < w.Length - 1 && string.Join(" ", w, 0, k + 1).EndsWith(" " + t.Comma, StringComparison.Ordinal);
                s = s.Substring(0, a) + f[Form(t.Code, n, dec)] + s.Substring(z + 1);
            }
            return s;
        }
        static bool Digits(string w) { foreach (char c in w) if (c < '0' || c > '9') return false; return w.Length > 0; }
        // nombre de formes d'une unité dans la table : 1 ; 2 à 4 ; le reste ; après une virgule (polonais, tchèque, slovaque), 1 ; 2 ; 3 et 4 ; le reste ; après une virgule (slovène), trois en croate et en roumain, sinon 1 et le reste
        public static int UnitForms(string code) { return code == "sl" ? 5 : code == "pl" || code == "cs" || code == "sk" ? 4 : code == "hr" || code == "ro" ? 3 : 2; }
        static int Form(string code, int n, bool dec)      // n = -1 : aucun nombre devant
        {
            int d = n % 10, h = n % 100; bool few = d >= 2 && d <= 4 && (h < 12 || h > 14);
            switch (code)
            {
                case "pl": return dec ? 3 : n == 1 ? 0 : few ? 1 : 2;
                case "cs": case "sk": return dec ? 3 : n == 1 ? 0 : n >= 2 && n <= 4 ? 1 : 2;
                case "sl": return dec ? 4 : h == 1 ? 0 : h == 2 ? 1 : h == 3 || h == 4 ? 2 : 3;
                case "hr": return dec ? 1 : d == 1 && h != 11 ? 0 : few ? 1 : 2;
                case "ro": return dec || n <= 0 ? 1 : n == 1 ? 0 : h >= 1 && h <= 19 ? 1 : 2;      // « 28 de megaherți »
            }
            return n == 1 && !dec ? 0 : 1;
        }
        // mots des faces des postes, les mêmes dans toutes les langues
        static readonly HashSet<string> Same = new HashSet<string>("hamradiolink,vox,anti,split,break,in,binaural,data,duplex,bypass,bandscope,menu,mark,pro,portable,field,rocket,gain,alt,set,bias,code,dig,digi,sel,diversity,satellite,step,tracking,gen,semi,call,pitch,map,user,cal,dot,inp,port,po,rant,rates,ssba,shift,dial,cross,mox,com,iota,locator,station,notes,distance,ports,via,rotor,cluster".Split(','));
        static bool Free(string w) { if (w.Length == 1) return true; foreach (char c in w) if (!char.IsDigit(c)) return Same.Contains(w.ToLowerInvariant()); return true; }
        public static readonly HashSet<string> Unknown = new HashSet<string>();      // mots français restés sans traduction (essais automatiques)
        static void Note(List<string> l) { lock (Unknown) foreach (string w in l) if (Unknown.Count < 200) Unknown.Add(w); }
    }
}
