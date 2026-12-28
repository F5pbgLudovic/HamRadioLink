using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Voix (2.46) : comment dire ce qu'une fenêtre montre. Le nom d'un élément est son nom accessible, son propre texte, ou l'étiquette écrite à sa gauche ou au-dessus de lui ;
    // sa valeur est mise en mots : indicatifs épelés, fréquences, bandes, dates et heures. Un mot de passe n'est jamais dit.
    public static class VoiceNames
    {
        static Dictionary<string, string> Map(string s) { Dictionary<string, string> d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); foreach (string p in s.Split(';')) { int i = p.LastIndexOf('='); foreach (string k in p.Substring(0, i).Split('|')) d[k] = p.Substring(i + 1); } return d; }
        static readonly RegexOptions Rx = RegexOptions.CultureInvariant;

        // ------------------------------------------------------------ texte de l'écran -> mots
        static readonly Regex Arrows = new Regex("[\u2190-\u21FF\u2300-\u27BF\u2B00-\u2BFF\u25A0-\u25FF\u2022\u00AB\u00BB\u201C\u201D\uE000-\uF8FF\uFE0F]+", Rx), Path = new Regex(@"[A-Za-z]:\\(?:[^\\/:*?""<>|\r\n]+\\)*([^\\/:*?""<>|\r\n]*)", Rx), Ip = new Regex(@"\b\d{1,3}(?:\.\d{1,3}){3}\b", Rx), Hertz = new Regex(@"\b(\d{1,3})\.(\d{3})\.(\d{3})\b", Rx),
            Mega = new Regex(@"\b(\d+)[.,](\d{1,6})\s*MHz\b", Rx), Clock = new Regex(@"\b(\d{1,2}):(\d{2})(?::\d{2})?\b", Rx), Day = new Regex(@"\b(\d{1,2})/(\d{1,2})/(\d{4})\b", Rx), Iso = new Regex(@"\b(\d{4})-(\d{2})-(\d{2})\b", Rx), Units = new Regex(@"(?<=[\d\s,.(]|^)(?<!(?:^|\s)[A-Z]\s)(MHz|kHz|Hz|dB|km|ms|min|px|W|s|h|%|°C|°)(?![A-Za-zÀ-ÿ'’])", Rx), Edge = new Regex(@"(\s*[,.;:]){2,}", Rx), Grouped = new Regex(@"(?<![\d.,])\d{1,3}(?:[ \u00A0\u202F]\d{3})+(?![\d.,]*\d)", Rx), Twice = new Regex(@"\b(\p{L}{4,}), \1\b", Rx | RegexOptions.IgnoreCase);
        static string Joined(Match m) { string s = m.Value; return s.IndexOfAny(new char[] { '\u00A0', '\u202F' }) >= 0 || s.Length > 7 || s.EndsWith("000") ? Regex.Replace(s, @"[ \u00A0\u202F]", "", Rx) : s; }      // « 1 000 000 » est un seul nombre ; « 59 001 » (report et numéro) en est deux
        static string Unit(string u) { switch (u) { case "MHz": return "mégahertz"; case "kHz": return "kilohertz"; case "Hz": return "hertz"; case "dB": return "décibels"; case "km": return "kilomètres"; case "ms": return "millisecondes"; case "min": return "minutes"; case "px": return "points"; case "W": return "watts"; case "s": return "secondes"; case "h": return "heures"; case "%": return "pour cent"; default: return "degrés"; } }
        static string Tidy(string s) { return Regex.Replace(Edge.Replace(s, delegate(Match m) { return m.Value.IndexOf('.') >= 0 ? "." : ","; }), @"\s+", " ", Rx).Trim(' ', ',', ':', ';', '.', '-'); }
        static readonly Regex Undo = new Regex(@"\s+\p{L}{1,5}\s+[\u21B6\u21B7]", Rx), Gap = new Regex(@"(?<=\S)[ \u00A0]{2,}(?=\S)", Rx), Lone = new Regex(@"(?<![\w.,])1[ \u00A0]\p{L}[^\d\n.,;:]*", Rx);      // « (Ctrl+Z ou ↶ pour annuler) » ; colonnes séparées par des espaces
        // texte affiché, dans n'importe quelle langue : d'une traite, sans signes ni chemins complets
        static string Plain(string s)
        {
            if (string.IsNullOrEmpty(s)) return ""; s = s.Replace("\r", "").Replace("&&", "\u0002").Replace("&", "").Replace('\u0002', '&'); if (s.Length > 2000) s = s.Substring(0, 2000);
            s = Grouped.Replace(s, Joined); s = Gap.Replace(Undo.Replace(s, ""), ", "); s = Path.Replace(s, "$1"); s = Regex.Replace(s, @"https?://(www\.)?", "", Rx); s = Regex.Replace(Lone.Replace(s, delegate(Match m) { return m.Value.Replace("(s)", "").Replace("(es)", "").Replace("(x)", ""); }), @"(?<=\p{L})\((e?s|e|x)\)", "$1", Rx); s = Regex.Replace(s, @"\s*\*+(?=\s|$)", "", Rx); s = Arrows.Replace(s, " "); s = Regex.Replace(s, @"\s*\n+\s*", ". ", Rx).Replace("[", "(").Replace("]", ")"); s = Regex.Replace(Regex.Replace(s, @"(?<=[.?!…])\s*\(\s*", " ", Rx), @"\s*\(\s*", ", ", Rx); s = Regex.Replace(s, @"\s*\)", ", ", Rx); s = Regex.Replace(Regex.Replace(s, @"(?<=\d)\s*/\s*(?=\d)", " sur ", Rx), @"(^|\s)[<>](\s|$)", ", ", Rx);
            return Tidy(Regex.Replace(s, @"\s+[—–]\s+", ", ", Rx).Replace("…", ".").Replace("...", ".").Replace("|", ", ").Replace("\t", " "));
        }
        // dans une phrase : indicatifs, bandes et raccourcis du clavier
        static readonly Regex Calls = new Regex(@"(?<![\w/.\-])(?:[A-Z0-9]{1,3}/)?(?:[A-Z]{1,2}|\d[A-Z])\d{1,2}[A-Z]{1,4}(?:/[A-Z0-9]{1,3})?(?![\w/])", Rx), Metres = new Regex(@"(?<![\w.,])(160|80|60|40|30|20|17|15|12|10|6|4|2|1[.,]25)\s?m(?![\w/])", Rx), Centi = new Regex(@"(?<![\w.,])(70|33|23|13)\s?cm(?!\w)", Rx),
            Combo = new Regex(@"\b(?:(?:Ctrl|Maj|Alt|Shift)\s*\+\s*)+(?:F\d{1,2}|[A-Z0-9]|\p{L}+)(?!\w)", Rx);
        // texte français affiché (étiquette, message) : de plus, les unités, les nombres, les dates et les sigles en mots
        public static string Clean(string s)
        {
            List<string> kept = new List<string>(); Func<string, string> keep = delegate(string t) { kept.Add(t); return ((char)(0xE8FF + kept.Count)).ToString(); };      // déjà en mots : plus rien n'y touche (le « W » d'un indicatif n'est pas un watt)
            s = Regex.Replace(Day.Replace(s ?? "", delegate(Match m) { return Date(m.Groups[3].Value, m.Groups[2].Value, m.Groups[1].Value, "fr") ?? m.Value; }), @"(?<=\d)\s*→\s*(?=[\d+-])", " devient ", Rx); s = Plain(s); if (s.Length == 0) return ""; s = Combo.Replace(s, delegate(Match m) { return keep(Keys(m.Value)); }); s = Calls.Replace(s, delegate(Match m) { return kept.Count < 200 && Model.Match(m.Value).Length < m.Length ? keep(Spell(m.Value)) : m.Value; }); s = Centi.Replace(Metres.Replace(s, "$1 mètres"), "$1 centimètres"); s = Ip.Replace(s, delegate(Match m) { return m.Value.Replace(".", " point "); });
            s = Hertz.Replace(s, delegate(Match m) { return VoiceText.Freq(long.Parse(m.Groups[1].Value + m.Groups[2].Value + m.Groups[3].Value, CultureInfo.InvariantCulture)); }); s = Mega.Replace(s, delegate(Match m) { return VoiceText.Freq(long.Parse(m.Groups[1].Value + m.Groups[2].Value.PadRight(6, '0'), CultureInfo.InvariantCulture)); });
            s = Iso.Replace(s, delegate(Match m) { return Date(m.Groups[1].Value, m.Groups[2].Value, m.Groups[3].Value, "fr") ?? m.Value; }); s = Clock.Replace(s, delegate(Match m) { return Time(m.Groups[1].Value, m.Groups[2].Value); });
            s = Regex.Replace(s, @"(?<![\w.,:])0+(?=\d)", "", Rx); string all = s; s = Units.Replace(s, delegate(Match m) { string u = Unit(m.Value); return " " + (u.EndsWith("s") && One.IsMatch(all.Substring(0, m.Index)) ? u.TrimEnd('s') : u); }); s = Regex.Replace(s, @"(?<!\w)ANT(?=\s?\d)", "antenne ", Rx).Replace("n°", "numéro ").Replace("N°", "numéro ").Replace(" / ", ", ").Replace(" = ", ", ").Replace("·", ", ");
            s = Regex.Replace(VoiceText.Message(s), @"(?<=[\p{L}\d])/(?=\p{L})", ", ", Rx); s = Model.Replace(s, delegate(Match m) { return Apart(m.Groups[1].Value + m.Groups[2].Value) + " " + m.Groups[3].Value + (m.Groups[4].Length > 0 ? " " + Apart(m.Groups[4].Value) : ""); });
            s = Tidy(Twice.Replace(Letters.Replace(s, delegate(Match m) { return Apart(m.Value); }), "$1")); for (int i = 0; i < kept.Count; i++) s = s.Replace(((char)(0xE900 + i)).ToString(), kept[i]); return s;
        }
        static string Apart(string s) { string o = ""; foreach (char c in s) if (c != '-') o += (o.Length > 0 ? " " : "") + char.ToUpperInvariant(c); return o; }
        // noms de postes et modes : « IC-7300 » -> « I C 7300 », « FTdx10 » -> « F T D X 10 », « FT8 » -> « F T 8 »
        static readonly Regex Model = new Regex(@"(?<![\w'’-])(IC|FT|TS|TM|TH|ID|FTDX|FTdx|FTX|FTM)-?(PW)?(\d+)([A-Z]{0,3})(?![A-Za-zÀ-ÿ])", Rx);
        // sigles : dits lettre par lettre quand ils n'ont que des consonnes, ou quand ils sont dans cette liste (« QSO » serait lu comme un mot)
        static readonly Regex Letters = new Regex(@"(?<![\w'’])(?:[BCDFGHJKLMNPQRSTVWXYZ]{2,5}|FT(?=\d)|QSO|eQSL|LoTW|UDP|URL|USB|VFO|AGC|ALC|UTC|CI-V|IPO|APF|HTTPS?|GPS|IP)(?![A-Za-zÀ-ÿ])", Rx);
        static readonly Regex One = new Regex(@"(^|[^\d.,])[01]\s*$", Rx);      // « 1 minute », « 0 seconde »
        static string Time(string h, string m) { int a = int.Parse(h, CultureInfo.InvariantCulture), b = int.Parse(m, CultureInfo.InvariantCulture); return a + (a < 2 ? " heure" : " heures") + (b > 0 ? " " + b : ""); }
        // « 28 décembre » ; l'année seulement si ce n'est pas celle en cours
        static string Date(string y, string m, string d, string code)
        {
            int a, b, c; if (!int.TryParse(y, out a) || !int.TryParse(m, out b) || !int.TryParse(d, out c) || a < 1 || a > 9999 || b < 1 || b > 12 || c < 1 || c > DateTime.DaysInMonth(a, b)) return null; return Date(new DateTime(a, b, c), code);
        }
        static string Date(DateTime t, string code) { CultureInfo k = CultureInfo.GetCultureInfo(code); string s = t.ToString(t.Year == DateTime.UtcNow.Year ? "%d " + "MMMM" : "d MMMM yyyy", k); return code == "fr" && t.Day == 1 ? "premier" + s.Substring(1) : s; }
        public static string Date(DateTime t) { string c = VoiceLang.Code; return c == "fr" ? Date(t, c) : Raw(Date(t, c)); }
        // champ de date, d'heure, ou des deux, d'après son format
        public static string Moment(DateTime t, string format)
        {
            bool h = format.IndexOf('H') >= 0 || format.IndexOf('h') >= 0, d = format.IndexOf('d') >= 0 || !h; return (d ? Date(t) : "") + (d && h ? ", " : "") + (h ? Time(t.Hour.ToString(), t.Minute.ToString()) : "");
        }
        public static string Lines(int n) { return n <= 0 ? "vide" : n == 1 ? "1 ligne" : n + " lignes"; }
        // échantillon de couleur : son nom, à peu près
        public static string Colour(Control c)
        {
            INavColour q = c as INavColour; if (q == null) return null; Color x = q.NavColour; float h = x.GetHue(), s = x.GetSaturation(), l = x.GetBrightness(); if (l < 0.08) return "noir"; if (l > 0.95) return "blanc"; string shade = l < 0.35 ? " foncé" : l > 0.7 ? " clair" : ""; if (s < 0.12) return "gris" + shade;
            return (h < 15 || h >= 345 ? "rouge" : h < 42 ? (l < 0.35 ? "marron" : "orange") : h < 68 ? "jaune" : h < 160 ? "vert" : h < 195 ? "turquoise" : h < 255 ? "bleu" : h < 290 ? "violet" : "rose") + (h >= 15 && h < 42 && l < 0.35 ? "" : shade);
        }

        // ------------------------------------------------------------ langue : l'écran est en français (le journal, dans sa propre langue), la voix peut parler une autre langue
        // texte à dire tel quel, sans le traduire
        public static string Raw(string s) { s = (s ?? "").Replace(VoiceLang.Mark.ToString(), "").Trim(); return s.Length == 0 || VoiceLang.Code == "fr" ? s : VoiceLang.Mark + s + VoiceLang.Mark; }
        // texte de l'opérateur ou de son journal (nom, ville, commentaire, nom d'un journal) : la voix enregistrée épelle les mots qu'elle n'a pas (2.50) ; une voix de Windows le lit comme avant
        public static string Own(string s) { string t = VoiceLang.Code == "fr" ? Proper(Clean(s), 4) : ""; return t.Length > 0 ? VoiceLang.Mark + t + VoiceLang.Mark : Loc(s); }
        // « JEAN » : une voix de Windows peut l'épeler ou le lire de travers, « Jean » non
        static string Proper(string s, int least) { return Regex.Replace(s, @"(?<!\p{L})\p{Lu}{" + least + @",}(?!\p{L})", delegate(Match m) { return m.Value.IndexOfAny("AEIOUYÀÂÄÉÈÊËÎÏÔÖÙÛÜ".ToCharArray()) >= 0 ? m.Value[0] + m.Value.Substring(1).ToLowerInvariant() : m.Value; }, Rx); }
        static readonly HashSet<string> Typed = new HashSet<string>("nom,prénom,Q T H,commentaire,notes,courriel,message,opérateur,Q S L via,état ou région,concours,satellite,poste,station,étiquette".Split(','), StringComparer.OrdinalIgnoreCase);      // champs et colonnes que l'opérateur remplit
        static bool Able(string s) { string id = Voice.VoiceId; return VoiceLang.Code != "fr" || !VoiceWords.Is(id) || VoiceWords.Has(s, id); }
        // dans une ligne de contacts, un nom ou un pays que la voix enregistrée ne sait pas dire est abrégé ou laissé de côté, plutôt que de faire lire toute la ligne par une autre voix ; le champ et la colonne, eux, donnent tout
        public static string Person(string s)
        {
            if (VoiceLang.Code != "fr") return Raw(s); s = Proper((s ?? "").Trim(), 3); if (Able(s)) return s; List<string> k = new List<string>(); string first = null; foreach (string w in s.Split(' ')) { if (w.Length < 3 || Array.IndexOf(new string[] { "des", "les", "van", "von", "der", "den", "del" }, w.ToLowerInvariant()) >= 0) continue; if (first == null) first = w; if (Able(w)) k.Add(w); }
            string t = k.Count > 0 ? string.Join(" ", k.ToArray()) : Own(first ?? s); return Able(t) ? t : "";
        }
        // pays, écrit en anglais dans le journal et dans la table des pays : en français quand la voix parle français
        public static string Land(string s) { s = (s ?? "").Trim(); return VoiceLang.Code != "fr" ? Raw(s) : VoiceLands.French(s) ?? Own(s); }
        // liste de pays : celui que la voix enregistrée n'a pas est dit par son préfixe
        public static string Land(string s, string prefix) { string t = Land(s); return VoiceLang.Code != "fr" || string.IsNullOrEmpty(prefix) || Able(t) ? t : Spell(prefix); }
        static readonly Dictionary<string, string> Parts = Map("EU=Europe;NA=Amérique du Nord;SA=Amérique du Sud;AS=Asie;AF=Afrique;OC=Océanie;AN=Antarctique");      // champ et colonne « continent »
        public static string Place(string s, string call)
        {
            if (VoiceLang.Code != "fr" || string.IsNullOrEmpty(s)) return Raw(s); string f = VoiceLands.French(s); if (f == null) try { Journal.Country c = Journal.Countries.Find(call); f = c != null ? VoiceLands.French(c.Name) : null; } catch { } f = f ?? s.Trim(); return Able(f) ? f : "";
        }
        // français : noms de sites, sigles du métier et mots anglais restés à l'écran, dits comme un opérateur les dit (2.50). Les autres langues ont leur propre table, qui part du texte tel qu'il est écrit
        static readonly Dictionary<string, string> Easy = Map("Langue / Language|Langue du journal / Log language=langue du journal;QTH Locator (Grid)=locator;Rouvrir Add après validation=rouvrir nouveau contact après validation;Suivre automatiquement le correspondant (fenêtre Add)=suivre automatiquement le correspondant;Changer le report Sent de la sélection=changer le report envoyé de la sélection;"
            + "Afficher dans le journal la colonne « nom sent » (envoyé / non envoyé à ce service)=afficher dans le journal la colonne de ce service;Jeton (cl_…)=jeton;Masquer le « + » d'ajout de journal=masquer le bouton nouveau journal;English=anglais;Deutsch=allemand;Español=espagnol;Italiano=italien;Nederlands=néerlandais;Português=portugais;Polski=polonais;Čeština=tchèque;Slovenčina=slovaque;Slovenščina=slovène;Hrvatski=croate;Magyar=hongrois;Română=roumain;Български=bulgare;Ελληνικά=grec;Svenska=suédois;Dansk=danois;Norsk=norvégien;Suomi=finnois;Eesti=estonien;Latviešu=letton;Lietuvių=lituanien;Rig=aucun;Appliquée à la réouverture du journal (fermez-le puis rouvrez-le). / Applied when the log is reopened=appliquée à la réouverture du journal, fermez-le puis rouvrez-le");
        static readonly Regex Skin = new Regex(@"^Thème IA n°(\d+)(?: [–-] (.+))?$", Rx);      // nom d'un thème du journal
        static readonly Regex Site = new Regex(@"\b(QRZCQ|QRZ|eQSL|HRDLog|HamQTH|mariadb)\.(?:com|cc|net|org)\b", Rx), Files = new Regex(@"\btqsl\.exe\b|\s*\.sql\b", Rx), Trade = new Regex(@"(?<![\w'’])(HRDLog|HamQTH|HamQSO|LOTW|WAZ|WAC|WAS|API|AM|USA|MySQL|mysqldump)(?![A-Za-zÀ-ÿ])", Rx), Slot = new Regex(@"\s*\{(?:USER|PASS|KEY|CALL)\}|(?<=\p{L})\s*\((?:EU|NA|SA|AS|AF|OC|AN)\)", Rx),
            Less = new Regex(@"(?<![\w+\-−–.,)])[-−](?=\d)", Rx), More = new Regex(@"(?<![\w+\-−–.,)])\+(?=\d)|(?<=\s)(?<!(?:Ctrl|Maj|Alt|Shift)\s*)\+(?=\s)", Rx);
        static readonly Regex Ident = new Regex(@"(?<=\b(?:gardé|supprimé)) id \d+(?! ?champ)", Rx), Carried = new Regex(@"\breporté : ([A-Z0-9_]+(?:,[A-Z0-9_]+)*)", Rx);      // rapport des doublons : numéros internes et noms de colonnes de la base, sans intérêt à l'oreille
        static readonly Regex Told = new Regex(@"\bde la (?:«\s?)?Station Location(?:\s?»)?|\bTools(?=\s?>)|\bOnline services\b|\b[Ee]x\.(?=\s)", Rx);      // dans un message : chemin de menu resté en anglais, « ex. »
        static string Tell(Match m) { switch (m.Value[0]) { case 'd': return "du lieu de la station"; case 'T': return "Outils"; case 'O': return "services en ligne"; default: return "exemple"; } }
        static string Easier(string s)
        {
            s = Told.Replace(Carried.Replace(Ident.Replace(s ?? "", ""), delegate(Match m) { int n = m.Groups[1].Value.Split(',').Length; return "reporté, " + n + (n > 1 ? " champs" : " champ"); }), Tell);
            s = Files.Replace(Site.Replace(s, "$1"), delegate(Match m) { return m.Value[0] == 't' ? "TQSL" : " SQL"; }).Replace("report Sent", "report envoyé"); return More.Replace(Less.Replace(Slot.Replace(s, ""), "moins "), "plus ").Replace("plus  ", "plus ");
        }
        static string Trader(Match m) { switch (m.Value) { case "HRDLog": return "H R D Log"; case "HamQTH": return "Ham Q T H"; case "HamQSO": return "Ham Q S O"; case "MySQL": return "my S Q L"; case "mysqldump": return "my S Q L dump"; default: return Apart(m.Value); } }
        // texte français du programme, pour la langue de la voix
        static string Fr(string s)
        {
            string e; if (VoiceLang.Code != "fr") return Clean(s); if (Easy.TryGetValue(Strip(s), out e)) return e; Match m = Skin.Match(s ?? ""); if (m.Success) { e = "thème " + m.Groups[1].Value; string all = m.Groups[2].Length > 0 ? e + ", " + Fr(m.Groups[2].Value) : e; return Able(all) ? all : e; }      // une voix enregistrée qui n'a pas ce nom dit au moins son numéro
            return Trade.Replace(Clean(Easier(s)), Trader);      // les sigles après les unités : le « W » de « W A Z » n'est pas un watt
        }
        // « enregistrer » est aussi le nom de la touche REC : hors du français, le bouton d'une fenêtre se dit autrement (« save », pas « record »)
        static string Kept(string s) { return VoiceLang.Code != "fr" ? Regex.Replace(s, @"\benregistrer\b", "sauver", Rx | RegexOptions.IgnoreCase) : s; }
        // texte à dire tel qu'il est écrit : les sigles et les noms de postes, lettre par lettre
        static string Shown(string s) { return Raw(Letters.Replace(Model.Replace(s, delegate(Match m) { return Apart(m.Groups[1].Value + m.Groups[2].Value) + " " + m.Groups[3].Value + (m.Groups[4].Length > 0 ? " " + Apart(m.Groups[4].Value) : ""); }), delegate(Match m) { return Apart(m.Value); })); }
        // texte du programme : traduit quand sa traduction existe, sinon dit tel qu'il est écrit à l'écran
        public static string Loc(string shown)
        {
            string code = VoiceLang.Code, back = Journal.Tr.Back(shown), fr = back ?? shown; if (code == "fr") return Fr(fr); if (back != null && code == Journal.Tr.Code) return Shown(Plain(shown));
            string c = Kept(Clean(fr)); if (VoiceLang.Knows(c)) return c; string t = Journal.Tr.In(code, fr); if (t != null) return Shown(Plain(t)); string[] p = Regex.Split(Plain(shown), @"(?<=[.?!])\s+(?=\S)", Rx); if (p.Length > 1) { for (int i = 0; i < p.Length; i++) { char e = p[i][p[i].Length - 1]; p[i] = Loc(p[i]); if (i < p.Length - 1 && !p[i].TrimEnd(VoiceLang.Mark).EndsWith(e.ToString())) p[i] += e; } return string.Join(" ", p); }      // plusieurs phrases : chacune à part, une seule inconnue ne laisse plus les autres en français
            if (VoiceLang.Gaps != null) VoiceLang.Gaps.Add("~" + c); p = Regex.Split(Plain(shown), "(, | [:;] )", Rx); for (int i = 0; i < p.Length; i++) { string q = Kept(Clean(p[i])); p[i] = i % 2 == 1 ? (p[i] == " : " ? p[i] : ", ") : p.Length > 1 && VoiceLang.Knows(q) ? q : Shown(p[i]); } return string.Concat(p);      // « effacer, Ouvrir le Log » : ce qui a une traduction est traduit
        }
        // le journal garde beaucoup de mots anglais du métier, abrégés : ce qu'ils veulent dire
        static readonly Dictionary<string, string> Jargon = Map("QSO date|Date=date;Time on|Start=heure de début;Time off|End=heure de fin;now=heure de fin automatique;Call=indicatif;Name=nom;QTH=Q T H;Freq|Freq (MHz)=fréquence;Submode=sous-mode;Sent|RST Sent|Report envoyé=report envoyé;Rcvd|RST Rcvd=report reçu;Country=pays;Comment=commentaire;Band=bande;track=suivre le poste;State=état ou région;DXCC=D X C C;CQ=zone C Q;ITU=zone I T U;IOTA=iota;WPX=préfixe W P X;"
            + "Power=puissance;Rig|Radio=poste;Contest=concours;Operator=opérateur;Prefix=préfixe;Via|QSL via=Q S L via;Sent nr=numéro envoyé;Rcvd nr=numéro reçu;Exit=fermer;Load=charger;SWL report=report d'écouteur;Logbook=journal;Notes=notes;Azimut|Azimuth=azimut;OK=O K;Log=journal;E-mail=courriel;Callsign=indicatif;Password=mot de passe;Host=adresse;Port=port;User=utilisateur;Locator=locator;Message=message;Distance=distance;Mode=mode;Station=station;Continent=continent;Satellite=satellite;"
            + "Add=ajouter;Cancel=annuler;Reset=réinitialiser;Delete=supprimer;Edit=modifier;Save=enregistrer;Close=fermer;Open=ouvrir;Find|Search=chercher;Help=aide;Yes=oui;No=non;All=tous les contacts;Filtered=contacts filtrés;Filter=filtrer;Awards Tracking=suivi des diplômes;Online services=services en ligne;MariaDB engine=moteur MariaDB;Station Location=lieu de la station;QRZ.com|qrz.com=Q R Z;QRZCQ|qrzcq=Q R Z C Q;"
            + "Set Microphone Equalizer with=régler l'égaliseur avec;Speech Processor off=compresseur arrêt;Speech Processor on=compresseur marche;Restore old menu settings=remettre les réglages d'avant;Presets=réglages enregistrés;Save current settings=enregistrer les réglages actuels;Load selected=charger le réglage choisi;- off -|off=arrêt;Bass=graves;Treble=aigus;"
            + "Microphone Equalizer=égaliseur du micro;Noise Blanker (NB)=réducteur de parasites;Digital Noise Reduction (DNR)=réducteur de bruit;Plot=tracé;Lines=courbes;Bars=barres;Rename=renommer;Rename preset=renommer le réglage");
        // boutons dont le texte n'est qu'un signe
        static readonly Dictionary<string, string> Signs = Map("+=plus;-|−|–=moins;…|...=choisir;?=aide;X|×|✕|✖=fermer;▲|↑=monter;▼|↓=descendre;◄|◀|<|←|«=précédent;►|▶|>|→|»=suivant;↺|⟲=remettre à zéro;↻|⟳|\uE72C=actualiser;⚙=réglages");
        static bool Wordy(string s) { foreach (char c in s) if (char.IsLetterOrDigit(c)) return true; return false; }
        // « (F5) Call: » -> « Call » ; « Add (F7) » -> « Add »
        static string Strip(string s) { return Regex.Replace(Regex.Replace((s ?? "").Replace("&&", "\u0002").Replace("&", "").Replace('\u0002', '&').Replace("\r", "").Replace('\n', ' '), @"\s*\((F\d+|Ctrl[^)]*|Maj[^)]*)\)\s*", " ", Rx), @"\s+", " ", Rx).Trim().TrimEnd(':', '…', '.', ' ').Trim(); }
        // étiquette, bouton, titre de colonne ou élément de menu ; « MCH ▲ » -> « MCH plus » ; gardé en mémoire : une page de 200 éléments les redemande à chaque appui sur Tab
        static readonly Dictionary<string, string> known = new Dictionary<string, string>(); static string knownIn;
        public static string Label(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return ""; string lang = VoiceLang.Code + Journal.Tr.Code, s; lock (known) { if (knownIn != lang || known.Count > 3000) { known.Clear(); knownIn = lang; } if (known.TryGetValue(raw, out s)) return s; } s = Worded(raw); lock (known) if (knownIn == lang) known[raw] = s; return s;
        }
        static string Worded(string raw)
        {
            string s = raw.Trim(), j; if (s == "…" || s == "...") return "choisir"; s = Strip(raw); if (s.Length == 0) return ""; if (Jargon.TryGetValue(s, out j) || VoiceText.Known(s, out j)) return Kept(j); if (!Wordy(s) || s == "X") return Signs.TryGetValue(s, out j) ? j : ""; char end = s[s.Length - 1]; if (end == '▲' || end == '▼') return Label(s.TrimEnd('▲', '▼')) + (end == '▲' ? " plus" : " moins");
            if (Journal.Tr.Code != "fr") { string fr = Journal.Tr.Back(s) ?? Journal.Tr.Back(raw.Trim()); if (fr != null && Jargon.TryGetValue(Strip(fr), out j)) return Kept(j); }
            Match m = Regex.Match(s, "^(.+) (sent|rcvd)$", Rx); if (m.Success && Journal.Tr.Code == "fr") return Fr(m.Groups[1].Value) + (m.Groups[2].Value == "sent" ? " envoyé" : " reçu"); return Loc(s);
        }

        // ------------------------------------------------------------ valeurs : ce que l'opérateur ou le poste y a mis
        // valeur d'un champ, avec l'unité écrite à sa droite : « 300 [ms] » -> « 300 millisecondes », « 1 minute »
        public static string Amount(Control c, string shown, string name, bool own = false)      // own : tapé par l'opérateur
        {
            string s = (shown ?? "").Trim(), u = UnitOf(c); if (s.Length == 0) return "vide"; string v = Say(s, u.Length > 0 ? name + " " + u : name, own || Typed.Contains(name ?? "")); if (u.Length == 0 || v.Contains("hertz") || v.TrimEnd(VoiceLang.Mark).EndsWith(u) || !Regex.IsMatch(s, @"\d", Rx)) return v;      // « off » : pas d'unité
            return v + " " + (u.EndsWith("s") && (s == "0" || s == "1") ? u.TrimEnd('s') : u);
        }
        static readonly Regex Sign = new Regex(@"^(?=.*[0-9])(?=.*[A-Z])[A-Z0-9]{2,}(/[A-Z0-9]+)*$|^[A-Z0-9]{1,4}(/[A-Z0-9]+)+$", Rx), BandRx = new Regex(@"^(\d+(?:\.\d+)?)(m|cm)$", Rx), Caps = new Regex(@"^[A-Z]{2,5}$", Rx), Num = new Regex(@"^[+\-−]?\d+(?:[.,]\d+)?\s*(%|W|dB|Hz|kHz)?$", Rx), Com = new Regex(@"^COM(\d+)", Rx);
        const string Marks = "/ -.,@_:;?!+*=(){}[]<>&%$#\\|\"'^"; static readonly string[] MarkNames = "barre,espace,tiret,point,virgule,arobase,souligné,deux points,point virgule,point d'interrogation,point d'exclamation,plus,étoile,égal,parenthèse ouvrante,parenthèse fermante,accolade ouvrante,accolade fermante,crochet ouvrant,crochet fermant,inférieur,supérieur,et commercial,pour cent,dollar,dièse,barre inverse,barre verticale,guillemet,apostrophe,accent circonflexe".Split(',');
        public static string Spell(string s) { string o = ""; foreach (char c in s) { int i = Marks.IndexOf(c); o += (o.Length > 0 ? " " : "") + (i >= 0 ? MarkNames[i] : c.ToString().ToUpperInvariant()); } return o; }
        // indicatif ou locator : des capitales et des chiffres d'un seul tenant
        public static bool IsCall(string s) { return s.Length >= 3 && s.Length <= 16 && Sign.IsMatch(s); }
        public static string Say(string s, string name, bool own = false)
        {
            s = (s ?? "").Trim(); if (s.Length == 0) return ""; Match m; long hz; name = name ?? ""; own = own || Typed.Contains(name); if (VoiceLang.Code == "fr" && name.StartsWith("pays", StringComparison.OrdinalIgnoreCase)) { string land = VoiceLands.French(s); if (land != null) return Able(land) ? land : Own(land); } if (VoiceLang.Code == "fr" && s.Length == 2 && name.StartsWith("continent", StringComparison.OrdinalIgnoreCase) && Parts.ContainsKey(s)) return Parts[s]; string bare = s.Trim('-', ' ').ToLowerInvariant(); if (bare == "off") return "arrêt"; if (bare == "on") return "marche"; if (s.Length <= 40 && (s.IndexOf('{') >= 0 || s[0] == '^' || Regex.IsMatch(s, "^#[0-9A-Fa-f]{6}$", Rx))) return Spell(s);      // commande CAT, code de couleur
            if ((m = BandRx.Match(s)).Success) return m.Groups[1].Value.Replace(".", " virgule ") + (m.Groups[2].Value == "cm" ? " centimètres" : " mètres"); if ((m = Com.Match(s)).Success) return "com " + m.Groups[1].Value + (s.Length > m.Length ? ", " + Raw(Clean(s.Substring(m.Length))) : "");
            if (name.StartsWith("indicatif", StringComparison.OrdinalIgnoreCase) && IsCall(s.ToUpperInvariant())) return Spell(s); if (name.StartsWith("report") && Regex.IsMatch(s, @"^\d{2,3}(\+\d+)?$", Rx)) return Spell(Regex.Match(s, @"^\d+", Rx).Value) + (s.IndexOf('+') > 0 ? " plus " + s.Substring(s.IndexOf('+') + 1) : "");
            if (name.StartsWith("fréquence", StringComparison.OrdinalIgnoreCase) && (hz = Freq(s, name)) > 0) return VoiceText.Freq(hz); if ((m = Hertz.Match(s)).Success && m.Length == s.Length) return VoiceText.Freq(long.Parse(s.Replace(".", ""), CultureInfo.InvariantCulture));
            if ((m = Day.Match(s)).Success && m.Length == s.Length) { DateTime t; if (DateTime.TryParseExact(s, new string[] { "dd/MM/yyyy", "d/M/yyyy" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out t)) return Date(t); }
            if ((m = Clock.Match(s)).Success && m.Length == s.Length) return Time(m.Groups[1].Value, m.Groups[2].Value); s = Regex.Replace(s, @"^([+\-−]?)0+(?=\d)", "$1", Rx); if (Num.IsMatch(s) || (Caps.IsMatch(s) && !(own && VoiceLang.Code == "fr"))) return VoiceText.Speak(s.Replace('−', '-')); if (IsCall(s)) return Spell(s); if (s.IndexOf('@') > 0 && s.IndexOf(' ') < 0) return own ? Own(s) : Raw(s);
            return own ? Own(s) : Loc(s);
        }
        // « Ctrl+Shift+V » -> « contrôle majuscule V » ; « F5 » -> « F 5 »
        public static string Keys(string s) { return Regex.Replace((s ?? "").Replace("Ctrl droite", "contrôle de droite").Replace("Ctrl", "contrôle").Replace("Shift", "majuscule").Replace("Maj", "majuscule").Replace("+", " "), @"\bF(\d+)\b", "F $1", Rx).Replace("  ", " ").Replace("  ", " "); }
        // « 14.074.000 », « 14.074 » (MHz), « 14074 » (kHz si le nom le dit) -> hertz ; 0 = autre chose (« Fréquence des bips (Hz) » est un simple nombre)
        static long Freq(string s, string name)
        {
            string t = s.Replace(" ", "").Replace(',', '.'); string[] p = t.Split('.'); double v; if (name.Contains("hertz") && !name.Contains("kilohertz") && !name.Contains("mégahertz")) return 0; if (p.Length == 3 && p[1].Length == 3 && p[2].Length == 3) { long hz; return long.TryParse(t.Replace(".", ""), NumberStyles.None, CultureInfo.InvariantCulture, out hz) ? hz : 0; }
            if (p.Length > 2 || !double.TryParse(t, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out v) || v <= 0) return 0; return (long)Math.Round(name.Contains("kilohertz") || v > 30000 && v < 3000000 ? v * 1e3 : v < 3000 ? v * 1e6 : v < 30000 ? v * 1e3 : v);
        }

        // ------------------------------------------------------------ nom d'un élément
        static bool Field(Control c) { return !(c is Label) && c.Visible && c.TabStop && (c is TextBoxBase || c is ComboBox || c is UpDownBase || c is ButtonBase || c is ListControl || c is DateTimePicker || c is TrackBar || c is Btn || c is INavParts || c is INavPress); }
        // place du texte dans son étiquette : une étiquette est souvent plus large que ce qu'elle dit
        static Rectangle Ink(Label l)
        {
            Rectangle r = l.Bounds; if (l.AutoSize) return r; Size n = TextRenderer.MeasureText(l.Text, l.Font, new Size(Math.Max(10, l.Width), 2000), TextFormatFlags.WordBreak); int w = Math.Min(l.Width, n.Width), a = (int)l.TextAlign, x = (a & 0x444) != 0 ? r.Right - w : (a & 0x222) != 0 ? r.Left + (r.Width - w) / 2 : r.Left; return new Rectangle(x, r.Top, w, r.Height);
        }
        // side : -1 à gauche, 0 au-dessus, 1 à droite et tout près (unité), 2 à droite (carré de couleur : son nom est écrit après lui), 3 à droite, un nombre (valeur d'un curseur)
        static readonly Regex Figure = new Regex(@"^\s*[+\-−]?\d", Rx);
        internal static Label Near(Control c, int side)
        {
            Control p = c.Parent; if (p == null) return null; Label best = null; int bd = side == 0 ? 26 : side < 0 ? 330 : side == 1 ? 14 : 60, mid = c.Top + Math.Min(c.Height, 34) / 2;
            foreach (Control o in p.Controls)
            {
                Label l = o as Label; if (l == null) continue; int up = l.Top, low = l.Bottom; if (side == 0 ? c.Top - low < -8 || c.Top - low >= bd || up >= c.Top : up - 5 > mid || low + 5 < mid) continue;      // sa place d'abord : lire et mesurer le texte des cent autres coûtait un dixième de seconde dans les Paramètres
                if (!l.Visible || (side == 3 ? l.Text.Length > 20 || !Figure.IsMatch(l.Text) : side != 1 && !Wordy(l.Text)) || l.Text.Length == 0) continue; Rectangle r = Ink(l); int d;
                if (side == 0) { d = c.Top - r.Bottom; if (d < -8 || r.Top >= c.Top || r.Left >= c.Right - 4 || r.Right <= c.Left + 2 || r.Left < c.Left - 60) continue; d = Math.Max(0, d); if (d >= bd || Taken(p, c, l, r)) continue; }
                else { if (r.Top - 5 > mid || r.Bottom + 5 < mid) continue; d = side < 0 ? c.Left - r.Right : r.Left - c.Right; if (d < -10 || (side < 0 ? r.Left >= c.Left : r.Left < c.Left || (side == 1 && (l.Text.Length > 60 || !UnitRx.IsMatch(l.Text))))) continue; d = Math.Max(0, d); }
                if (d >= bd) continue; bool cut = false; foreach (Control q in p.Controls) if (q != c && (side == 0 ? q.Top >= r.Bottom - 6 && q.Bottom <= c.Top + 6 && q.Left < r.Right && q.Right > r.Left : q.Top < mid && q.Bottom > mid && (side < 0 ? q.Left >= r.Right - 8 && q.Right <= c.Left + 4 : q.Left >= c.Right - 4 && q.Right <= r.Left + 4)) && Field(q)) { cut = true; break; }      // un autre champ entre les deux : cette étiquette est la sienne
                if (!cut) { bd = d; best = l; }
            }
            return best;
        }
        // l'étiquette écrite au-dessus sert déjà à un champ de sa propre ligne : elle le nomme, ou dit son unité
        static bool Taken(Control p, Control c, Label l, Rectangle r) { foreach (Control q in p.Controls) if (q != c && q.Top < r.Bottom - 4 && q.Bottom > r.Top + 4 && (q.Left >= r.Right - 10 || q.Right <= r.Left + 10) && Field(q) && (Near(q, -1) == l || Near(q, 1) == l)) return true; return false; }
        static readonly Regex UnitRx = new Regex(@"^\s*[\[(]?\s*((?:MHz|kHz|Hz|dBm?|W|V|A|ms|s|min|h|km|mm|cm|px|Mo|Ko|Go|bauds?|bits?|jours?|heures?|minutes?|secondes?|watts?|lignes?|fois|degrés?|contacts?|QSO)(?![A-Za-zÀ-ÿ])|%|°C?|/\s*\d+)", Rx);
        // élément à gauche, sur la même ligne : « Reconnexion automatique toutes les » [15 s]
        static Control Before(Control c)
        {
            Control best = null; if (c.Parent == null) return null; int mid = c.Top + Math.Min(c.Height, 34) / 2; foreach (Control q in c.Parent.Controls) if (q != c && q.Visible && FormStop.Is(q) && q.Right <= c.Left + 8 && q.Top <= mid && q.Bottom >= mid && (best == null || q.Right > best.Right)) best = q; return best;
        }
        // plusieurs éléments portent le même nom (« Effacer », « Mot de passe ») : ce qui les distingue, écrit au début de leur ligne, ou le titre de leur partie
        internal static string Where(Control c)
        {
            if (c.Parent == null) return ""; int mid = c.Top + Math.Min(c.Height, 34) / 2, at = int.MinValue; Label own = Near(c, -1) ?? Near(c, 0), row = null, head = null; foreach (Control o in c.Parent.Controls)
            {
                Label l = o as Label; if (l == null || l == own || !l.Visible || !Wordy(l.Text)) continue; Rectangle r = Ink(l); if (r.Top - 5 <= mid && r.Bottom + 5 >= mid && r.Right <= c.Left + 10) { if (row == null || r.Left < Ink(row).Left) row = l; continue; }
                if (r.Bottom > c.Top + 4 || r.Left > c.Left + 10 || l.Text.Length > 60 || r.Bottom + (l.Font.Bold ? 5000 : 0) <= at) continue; bool names = false; foreach (Control q in c.Parent.Controls) if (Field(q) && q.Top < r.Bottom && q.Bottom > r.Top && q.Left >= r.Right - 8 && q.Left - r.Right < 330) { names = true; break; } if (!names) { at = r.Bottom + (l.Font.Bold ? 5000 : 0); head = l; }      // un titre en gras l'emporte sur une remarque
            }
            Control b = row == null ? Before(c) : null; if (b != null && !(b is Button)) { string n = Of(b, null); if (!Unnamed(n)) return n; } row = row ?? head; return row != null ? Short(Label(row.Text)) : Title(c);
        }
        static string Title(Control c) { for (Control p = c.Parent; p != null && !(p is Form); p = p.Parent) { if (p is GroupBox && Wordy(p.Text)) return Label(p.Text); if (p is TabPage) break; } return ""; }
        // unité écrite dans l'étiquette elle-même : « Durée (s) » se dit « Durée, 10 secondes »
        static readonly Regex Tail = new Regex(@"\s*[\(\[]\s*(MHz|kHz|Hz|dBm?|W|V|A|ms|s|min|h|km|mm|cm|px|%|°C?|Mo|Ko|Go|watts?|secondes?|minutes?|heures?|jours?|points?|degrés?)\s*[\)\]]\s*:?\s*$", Rx);
        static string Named(string raw) { return Short(Label(Tail.Replace(raw ?? "", ""))); }
        static string Short(string s) { if (s.Length <= 90) return s; int i = s.IndexOfAny(new char[] { '.', ':', ',' }, 12); s = s.Substring(0, i > 0 && i < 110 ? i : 90).Trim(); return s.Split(VoiceLang.Mark).Length % 2 == 0 ? s + VoiceLang.Mark : s; }      // coupé dans un texte à dire tel quel : la marque de sa fin est remise
        // group : boutons ronds dont un seul est choisi ; ils font un seul arrêt (ce qu'ils choisissent : AccessibleDescription de l'un d'eux, sinon le titre de leur cadre ou l'étiquette voisine)
        public static string Of(Control c, List<RadioButton> group)
        {
            if (group != null) { foreach (RadioButton r in group) if (!string.IsNullOrEmpty(r.AccessibleDescription)) return Loc(r.AccessibleDescription); string g = group[0].Parent is GroupBox ? Label(group[0].Parent.Text) : ""; if (g.Length == 0) { Label a = Near(group[0], -1) ?? Near(group[0], 0); if (a != null) g = Named(a.Text); } return g.Length > 0 ? g : "choix"; }
            if (!string.IsNullOrEmpty(c.AccessibleName)) return Label(Tail.Replace(c.AccessibleName, "")); bool push = c is ButtonBase || c is Btn || c is INavPress; Label l; if (c is INavColour) { l = Near(c, 2); if (l == null || l.Text.TrimStart().StartsWith("#")) l = Near(c, -1) ?? Near(c, 0) ?? l; string n = l != null ? Short(Label(l.Text)) : ""; return n.Length > 0 ? n : "couleur"; }      // « #FF8000 » : son code, pas son nom
            if (push && c.Text.Length > 0)
            {
                string t = Short(Label(c.Text)); if (Wordy(Strip(c.Text)) && t.Length > 0) return t; l = Near(c, -1) ?? Near(c, 0); string n = l != null ? Short(Label(l.Text)) : Title(c); if (n.Length > 0 || t.Length > 0) return n + (n.Length > 0 && t.Length > 0 ? ", " : "") + t;
            }
            l = Near(c, -1) ?? Near(c, 0); if (l != null) { string n = Named(l.Text); if (n.Length > 0) return n; } string k = Title(c); if (k.Length > 0) return k; Control b = push ? null : Before(c); if (b != null && !(b is Button)) { string n = Of(b, null); if (!Unnamed(n)) return n + ", valeur"; } return Kind(c);      // case à cocher suivie de son champ : « Reconnexion automatique toutes les, valeur »
        }
        static string Kind(Control c) { return c is TextBoxBase ? "texte" : c is TrackBar ? "curseur" : c is DateTimePicker ? "date" : c is TabControl ? "onglets" : c is DataGridView || c is ListBox || c is ListView ? "liste" : c is ComboBox || c is UpDownBase ? "choix" : c is CheckBox ? "case" : "bouton"; }
        internal static bool Unnamed(string n) { return n.Length == 0 || Array.IndexOf(new string[] { "texte", "curseur", "date", "onglets", "liste", "choix", "case", "bouton" }, n) >= 0; }      // essai « fen » : rien n'a été trouvé, il faut un nom accessible
        // unité écrite à droite d'un champ : « 300 [ms] », ou dans son étiquette : « Durée (s) »
        public static string UnitOf(Control c)
        {
            Label l = Near(c, 1); string u, t = c.AccessibleName; if (l != null) u = UnitRx.Match(l.Text).Groups[1].Value; else { if (string.IsNullOrEmpty(t)) { l = Near(c, -1) ?? Near(c, 0); t = l != null ? l.Text : ""; } u = Tail.Match(t).Groups[1].Value; }
            switch (u) { case "V": return "volts"; case "A": return "ampères"; case "mm": return "millimètres"; case "cm": return "centimètres"; case "dBm": return "d B m"; } return Clean(u);
        }
        // un curseur montre souvent sa valeur dans une étiquette voisine : « 80 % »
        public static string Beside(Control c)
        {
            foreach (int side in new int[] { 3, -1, 0 })
            {
                Label l = Near(c, side); if (l == null || l.Text.Length >= 40 || !Regex.IsMatch(l.Text, @"\d", Rx)) continue; Match m = Regex.Match(l.Text, @"[:=]\s*(.*\d.*)$", Rx); if (m.Success || side == 3 || Num.IsMatch(l.Text.Trim())) return Clean((m.Success ? m.Groups[1].Value : l.Text).Replace(" / ", " par "));      // « Niveau (0 à 10) » : c'est le nom, pas la valeur
            }
            return null;
        }
        // titre d'une fenêtre ; le nom du programme n'est dit que par Alt + Tab
        public static string TitleOf(Form f)
        {
            if (!string.IsNullOrEmpty(f.AccessibleName)) return Loc(f.AccessibleName); return Head(f.Text);
        }
        public static string Head(string t)
        {
            t = Regex.Replace(t ?? "", @"HamRadioLink( \d+\.\d+)?", "", Rx).Trim(' ', '-', '—', ':'); if (t.Length == 0) return ""; if (VoiceLang.Code != "fr" && (Journal.Tr.Back(t) != null || Journal.Tr.In(VoiceLang.Code, t) != null)) return Loc(t);
            List<string> o = new List<string>(); foreach (string p in Regex.Split(t, @"\s+[—–-]\s+", Rx)) { string s = Label(p); if (s.Length > 0) o.Add(s); } return string.Join(", ", o.ToArray());      // « Microphone Equalizer — Yaesu FTdx10 » : chaque partie a son nom
        }
    }
}
