using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Xml;

namespace HamRadioLink
{
    // Essai des langues (HRL_ONLY=voixl) : table des traductions, phrases entières, nombres, ordres parlés des 254 postes dans chaque langue, phrases tirées au hasard dans la grammaire et relues, moteur de Windows quand il est là. Rien n'est joué ni écouté.
    // HRL_LANGUES=en,de : seulement ces langues.
    public static class VoiceLangTest
    {
        static Action<bool, string> check; static Action<string> info;
        // HRL_ONLY=voixk, HRL_PHRASES=fichier : morceaux des phrases de ce fichier (une par ligne) qui n'ont pas encore de traduction ; écrits dans <fichier>.manque
        public static void Lacks(Action<string> i)
        {
            string f = Environment.GetEnvironmentVariable("HRL_PHRASES"); SortedDictionary<string, string> all = new SortedDictionary<string, string>(StringComparer.Ordinal); string[] t = File.ReadAllLines(f, Encoding.UTF8);
            string say = Environment.GetEnvironmentVariable("HRL_VOIX_LANGUE"); if (say != null) { Cfg.Set("voix.langue", say); List<string> o = new List<string>(); foreach (string s in t) { VoiceLang.Gaps = new HashSet<string>(); string d = VoiceLang.Say(VoiceNames.Loc(s)); o.Add(d); foreach (string g in VoiceLang.Gaps) if (g.StartsWith("~")) o.Add("      " + g); } VoiceLang.Gaps = null; File.WriteAllLines(f + ".dit", o.ToArray(), Encoding.UTF8); i("  (info) " + t.Length + " textes affichés, dits en " + say); return; }      // textes tels qu'affichés : ce que la voix en dit, et les phrases sans traduction
            foreach (string c in VoiceLang.Codes) { if (c == "fr") continue; VoiceLang.Gaps = new HashSet<string>(); foreach (string s in t) VoiceLang.To(c, s.Trim()); foreach (string g in VoiceLang.Gaps) all[g] = (all.ContainsKey(g) ? all[g] + "," : "") + c; }
            VoiceLang.Gaps = null; List<string> l = new List<string>(); foreach (KeyValuePair<string, string> k in all) l.Add(k.Key + "\t" + (k.Value.Split(',').Length == VoiceLang.Codes.Length - 1 ? "toutes" : k.Value)); File.WriteAllLines(f + ".manque", l.ToArray(), Encoding.UTF8); i("  (info) " + l.Count + " morceaux sans traduction"); VoiceLang.Unknown.Clear();
        }
        // essais des fenêtres : HRL_VOIX_LANGUE=en les fait parler anglais ; ce qui n'a pas de traduction est écrit dans <HRL_FEN>.manque (« ~ » : dit comme il est écrit à l'écran)
        public static void Tongue() { string l = Environment.GetEnvironmentVariable("HRL_VOIX_LANGUE") ?? "fr"; Cfg.Set("voix.langue", l); if (l != "fr") VoiceLang.Gaps = new HashSet<string>(); }
        public static void Lacking() { string f = Environment.GetEnvironmentVariable("HRL_FEN"); if (VoiceLang.Gaps == null || f == null) return; List<string> l = new List<string>(VoiceLang.Gaps); l.Sort(StringComparer.Ordinal); File.WriteAllLines(f + ".manque", l.ToArray(), Encoding.UTF8); }
        static string Few(List<string> l) { return l.Count + " (" + string.Join(" ; ", l.GetRange(0, Math.Min(14, l.Count)).ToArray()) + ")"; }
        public static void Run(Action<bool, string> c, Action<string> i)
        {
            check = c; info = i; if (!Cells()) return; Table(); Units(); Sentences(); Alerts(); string only = Environment.GetEnvironmentVariable("HRL_LANGUES"); foreach (string l in only != null ? Array.FindAll(only.Split(','), delegate(string x) { return Array.IndexOf(VoiceOrders.Langs, x) >= 0; }) : VoiceOrders.Langs) { Numbers(l); Orders(l); if (l != "fr") Phrases(l); Walk(l); }
        }

        // la table elle-même : une colonne par langue, mêmes repères que le français, toutes les formes d'une unité, rien de vide ni de répété (une correction envoyée par un utilisateur passe d'abord par ici)
        static string Holes(string s) { List<string> l = new List<string>(); foreach (Match m in Regex.Matches(s, @"\{[=#]?\d\}")) l.Add(m.Value); l.Sort(StringComparer.Ordinal); return string.Join("", l.ToArray()); }
        static bool Cells()
        {
            List<string> bad = new List<string>(); string[][] t = VoiceLang.All; HashSet<string> seen = new HashSet<string>(); if (string.Join(",", t[0]) != string.Join(",", VoiceLang.Codes)) bad.Add("première ligne");
            for (int i = 1; i < t.Length; i++)
            {
                string at = "ligne " + (i + 1) + " « " + t[i][0] + " »"; if (!seen.Add(t[i][0].ToLowerInvariant())) bad.Add(at + " en double"); if (t[i].Length != t[0].Length) { bad.Add(at + " : " + t[i].Length + " colonnes au lieu de " + t[0].Length); continue; }
                for (int k = 0; k < t[i].Length; k++)
                {
                    string v = t[i][k], l = at + ", " + t[0][k]; if (v.Length == 0 || v != v.Trim() || v.Contains("  ") || v.IndexOf('\u2019') >= 0) bad.Add(l + " : vide, espace en trop ou apostrophe courbe"); if (Holes(v) != Holes(t[i][0])) bad.Add(l + " : repères différents"); string rest = v;
                    foreach (Match m in Regex.Matches(v, @"\[[^\[\]]*\]")) { rest = rest.Replace(m.Value, ""); if (k == 0 || m.Value.Split(';').Length != VoiceLang.UnitForms(t[0][k])) bad.Add(l + " : " + m.Value + ", il faut " + VoiceLang.UnitForms(t[0][k]) + " formes"); } if (rest.IndexOfAny("[];".ToCharArray()) >= 0) bad.Add(l + " : crochet ou point-virgule en trop");
                }
            }
            check(bad.Count == 0, "langues, table : " + Few(bad)); return bad.Count == 0;
        }

        // l'unité s'accorde avec le nombre
        static void Units()
        {
            string[] s = {
                "pl", "1 mégahertz 850", "1 megaherc 850", "pl", "3 mégahertz 650", "3 megaherce 650", "pl", "14 mégahertz 230 virgule 5", "14 megaherców 230 przecinek 5", "pl", "21 mégahertz", "21 megaherców", "pl", "24 mégahertz 940", "24 megaherce 940", "pl", "112 watts", "112 watów", "pl", "1 virgule 5 kilohertz", "1 przecinek 5 kiloherca", "pl", "2 mètres", "2 metry",
                "cs", "1 mégahertz 850", "1 megahertz 850", "cs", "3 mégahertz 650", "3 megahertzy 650", "cs", "24 mégahertz", "24 megahertzů", "cs", "2 virgule zéro 5 watts", "2 celá nula 5 wattu", "sk", "3 mégahertz 650", "3 megahertze 650", "sk", "14 mégahertz zéro 74", "14 megahertzov nula 74", "sl", "101 watts", "101 vat", "sl", "2 mètres", "2 metra", "sl", "3 watts", "3 vati", "sl", "0 virgule 5 watts", "0 cela 5 vata", "sl", "100 watts", "100 vatov",
                "hr", "21 mégahertz 200", "21 megaherc 200", "hr", "40 mètres", "40 metara", "hr", "2 mètres", "2 metra", "hr", "11 secondes", "11 sekundi", "ro", "28 mégahertz 500", "28 de megaherți 500", "ro", "14 mégahertz 200", "14 megaherți 200", "ro", "100 watts", "100 de wați", "ro", "1 watts", "1 watt", "ro", "105 watts", "105 wați", "ro", "20 virgule 5 watts", "20 virgulă 5 wați",
                "bg", "1 mégahertz 850", "1 мегахерц 850", "bg", "2 virgule 1 watts", "2 цяло и 1 вата", "fi", "1 mégahertz 850", "1 megahertsi 850", "fi", "7 mégahertz 100", "7 megahertsiä 100", "es", "1 mégahertz 850", "1 megahercio 850", "es", "21 mégahertz", "21 megahercios", "en", "1 watts", "1 watt", "en", "1 virgule 1 watts", "1 point 1 watts", "en", "puissance 5 watts", "power 5 watts",
                "es", "Émission coupée automatiquement après 1 minutes.", "Transmisión cortada automáticamente después de 1 minuto.", "hr", "Émission coupée automatiquement après 3 minutes.", "Predaja automatski prekinuta nakon 3 minute.", "sl", "Puissance non rétablie après le TUNE : remettez 100 watts.", "Moč po uglaševanju ni obnovljena: znova nastavite 100 vatov.", "de", "Émission coupée automatiquement après 1 minutes.", "Sendung nach 1 Minute automatisch beendet." };
            List<string> bad = new List<string>(); for (int i = 0; i < s.Length; i += 3) { string t = VoiceLang.To(s[i], s[i + 1]); if (t != s[i + 2]) bad.Add(s[i] + " : « " + s[i + 1] + " » -> « " + t + " »"); } check(bad.Count == 0, "langues, unités : " + Few(bad));
        }

        static void Table()
        {
            List<string> bad = new List<string>(); foreach (string c in VoiceLang.Codes) if (Array.IndexOf(Journal.Tr.Codes, c) < 0 || VoiceLang.Name(c).Length == 0) bad.Add(c); check(bad.Count == 0, "langues : inconnues du journal : " + Few(bad)); bad.Clear(); int n = 0;
            foreach (string k in VoiceLang.Keys()) { n++; string s = Regex.Replace(k, @"\{[=#]?(\d)\}", "$1"); foreach (string c in VoiceLang.Codes) if (c != "fr" && Regex.IsMatch(VoiceLang.To(c, s), @"[\[\]{}|/]")) bad.Add(c + " : " + VoiceLang.To(c, s)); } check(bad.Count == 0, "langues, repères oubliés : " + Few(bad));
            foreach (string k in VoiceLang.Keys()) VoiceTest.Cover(Regex.Replace(k, @"\{[=#]?(\d)\}", "$1")); VoiceTest.Covered(check, "table"); info("  (info) langues : " + VoiceLang.Codes.Length + ", " + n + " textes");
        }

        // phrases entières, telles que le programme les fabrique
        static void Sentences()
        {
            string[,] s = {
                { "en", "V F O A, 14 mégahertz 230 virgule 5.", "V F O A, 14 megahertz 230 point 5." }, { "en", "Attention. F T 2000, liaison perdue.", "Warning. F T 2000, connection lost." }, { "en", "Puissance 100 watts ? Dites oui.", "Power 100 watts? Say yes." }, { "en", "14 heures 5, U T C.", "14 hours 5, U T C." }, { "en", "1 heure , U T C.", "1 hour, U T C." }, { "es", "1 heure 5, U T C.", "1 hora 5, U T C." }, { "cs", "3 heures 40, U T C.", "3 hodiny 40, U T C." }, { "hr", "21 heures 5, U T C.", "21 sat i 5, U T C." },
                { "en", "R O S 1 virgule 5 à la dernière émission.", "S W R 1 point 5 on the last transmission." }, { "en", "volume secondaire 50 pour cent", "sub volume 50 percent" }, { "en", "A G C secondaire lent", "Sub A G C slow" }, { "en", "Attention. Puissance max dépassée : 120 watts.", "Warning. Maximum power exceeded: 120 watts." },
                { "en", "Compris : fourteen two thirty, puis undo.", "Understood: fourteen two thirty, then undo." }, { "en", "Attention : le poste répond ID0570 mais « Yaesu FT-2000 » est choisi. Choisissez le bon poste.", "Warning: the radio answers ID0570 but « Yaesu FT-2000 » is selected. Choose the right radio." },
                { "en", "Attention. Message que personne n'avait prévu dans la table.", "Warning. See the screen." }, { "en", "bande active secondaire", "active band sub" }, { "en", "réception secondaire seul", "receive sub only" }, { "es", "antenne de réception secondaire 1", "antena de recepción secundaria 1" }, { "es", "volume secondaire 50", "volumen secundario 50" }, { "it", "largeur du notch large", "larghezza del notch larga" }, { "it", "A G C arrêt", "A G C spento" }, { "pt", "balayage arrêt", "varredura desligada" }, { "ro", "antenne marche", "antenă pornită" },
                { "pl", "gain H F secondaire 40", "wzmocnienie R F drugie 40" }, { "hr", "antenne secondaire", "antena druga" }, { "bg", "antenne secondaire", "антена втора" }, { "el", "antenne marche", "κεραία ενεργή" }, { "el", "A G C arrêt", "A G C ανενεργό" }, { "en", "Attention : le poste répond ID0570 mais « Yaesu FT-817/818 » est choisi. Choisissez le bon poste.", "Warning: the radio answers ID0570 but « Yaesu FT-817/818 » is selected. Choose the right radio." }, { "de", "préampli secondaire 2", "Vorverstärker Sub 2" }, { "de", "Puissance : de 5 à 100 watts.", "Leistung: von 5 bis 100 Watt." }, { "es", "Puissance 100 watts ? Dites oui.", "¿Potencia 100 vatios? Diga sí." }, { "el", "Puissance 100 watts ? Dites oui.", "Ισχύς 100 βατ; Πείτε ναι." },
                { "it", "20 mètres, 14 mégahertz 200, U S B", "20 metri, 14 megahertz 200, U S B" }, { "pt", "Annulé : puissance 50 watts.", "Desfeito: potência 50 watts." }, { "pl", "F T 2000 connecté.", "F T 2000 połączono." }, { "fr", "Puissance 100 watts ? Dites oui.", "Puissance 100 watts ? Dites oui." } };
            for (int i = 0; i < s.GetLength(0); i++) { string t = VoiceLang.To(s[i, 0], s[i, 1]); check(t == s[i, 2], "langues, " + s[i, 0] + " : « " + s[i, 1] + " » -> « " + t + " » au lieu de « " + s[i, 2] + " »"); } VoiceLang.Unknown.Clear();
            // « dites oui » doit être le mot attendu par les ordres de la même langue
            foreach (string l in VoiceOrders.Langs) { string t = VoiceLang.To(l, "dites oui, ou non"), y = VoiceOrders.YesNo(l, true), n = VoiceOrders.YesNo(l, false); check(Regex.IsMatch(t, "\\b" + y + "\\b") && Regex.IsMatch(t, "\\b" + n + "\\b"), "langues, " + l + " : « " + t + " » sans « " + y + " » et « " + n + " »"); }
        }

        // toutes les alertes que le programme peut annoncer (textes du journal des alertes), avec des valeurs d'exemple : traduites en entier dans chaque langue
        static void Alerts()
        {
            string[] a = { "Puissance max dépassée : 120 W (max 100 W)", "Puissance max dépassée (pointe 130 W, max 100 W) : RF Power abaissé automatiquement de 100 à 80.", "Puissance max dépassée (pointe 130 W, max 100 W) : RF Power inchangé.", "FT8/FT4 : RF Power ajusté automatiquement de 40 à 45 pour approcher la puissance max (30 W) sans la dépasser.",
                "Commande non prise par le poste après 4 essais : NAR", "Liaison impossible : aucune réponse du poste depuis la connexion (port COM, vitesse, câble, RTS)", "Perte de liaison : plus de réponse du poste depuis 6 s (câble, port COM ou poste éteint ?)", "ALERTE ROS déclenchée : ROS 3.2 détecté (seuil 3.0), puissance réduite de 100 à 10", "ALERTE ROS déclenchée : ROS 3.2 détecté (seuil 3.0)",
                "Serveur TCI : carte son du poste indisponible (accès refusé)", "Serveur TCI : carte son d'émission indisponible (accès refusé)", "Serveur TCI : émission avec le son du client demandée, mais aucune carte son d'émission n'est choisie (Paramètres > Cartes son)", "Puissance non rétablie après le TUNE : remettez 100 W.", "Émission coupée automatiquement après 3 min", "Émission coupée automatiquement après 45 s",
                "Attention : le poste répond à l'identifiant CI-V 94 (IC-7300) mais « Icom IC-7610 » est choisi. Choisissez le bon poste." };
            VoiceLang.Unknown.Clear(); foreach (string s in a) VoiceTest.Cover("Attention. " + VoiceText.Message(s) + "."); VoiceTest.Covered(check, "alertes"); List<string> bad = new List<string>(); foreach (string c in VoiceLang.Codes) foreach (string s in a) { string t = VoiceLang.To(c, VoiceText.Message(s) + "."); if (c != "fr" && t.IndexOf(VoiceLang.To(c, "voir l'écran"), StringComparison.OrdinalIgnoreCase) >= 0) bad.Add(c + " : " + s); } check(bad.Count == 0, "langues, alertes sans traduction : " + Few(bad));
            // raison donnée par Windows, jamais traduite : le début de la phrase reste dit
            string w = VoiceLang.To("en", VoiceText.Message("Carte son indisponible (micro vers le poste) : le périphérique a été retiré pendant son utilisation")); check(w == "Sound card not available: see the screen", "langues, message en partie inconnu : " + w); VoiceLang.Unknown.Clear();
            string file = Environment.GetEnvironmentVariable("HRL_ECHANTILLON"); if (file == null) return; StringBuilder o = new StringBuilder(); string[] u = { "V F O A, 14 mégahertz zéro 74 virgule 5.", "Mode U S B, largeur du filtre 2400 hertz.", "Puissance 50 watts.", "R O S 1 virgule 5 à la dernière émission.", "Signal S 9 plus 20 décibels.", "20 mètres.", "A G C lent.", "Notch automatique marche.", "Préampli arrêt.", "Atténuateur 12 décibels.", "Gain H F secondaire 80 pour cent.", "Antenne 2.", "Émission.", "Réception.", "F T 2000 connecté.", "F T 2000 déconnecté.", "Attention. F T 2000, liaison perdue.", "Attention. Alerte R O S déclenchée : R O S 3 virgule 2 détecté, puissance réduite de 100 à 10.", "14 heures 5, U T C.", "Puissance 100 watts ? Dites oui.", "Pas compris. Dites oui, ou non.", "Annulé : puissance 50 watts.", "Je n'ai rien entendu.", "Voix activée. Contrôle majuscule F 1, liste des touches.", "Le poste est resté sur mode U S B." };
            foreach (string s in u) { o.Append("\r\n" + s + "\r\n"); foreach (string c in VoiceLang.Codes) if (c != "fr") o.Append("  " + c + "  " + VoiceLang.To(c, s) + "\r\n"); } File.WriteAllText(file, o.ToString(), Encoding.UTF8); foreach (string m in VoiceLang.Unknown) info("      sans traduction : " + m); VoiceLang.Unknown.Clear();
        }

        static void Numbers(string l)
        {
            List<string> bad = new List<string>(); for (int n = 0; n < 10000; n++) { string s = VoiceOrders.TestSpell(l, n); int v = VoiceOrders.TestNumber(l, s); if (v != n) bad.Add(n + " = " + s + " -> " + v); } check(bad.Count == 0, "ordres " + l + ", nombres : " + Few(bad));
            info("  (info) ordres " + l + " : " + VoiceOrders.TestSpell(l, 21) + ", " + VoiceOrders.TestSpell(l, 230) + ", " + VoiceOrders.TestSpell(l, 2400) + ", " + VoiceOrders.TestSpell(l, 1001));
        }
        static Rig Fake(RadioDef d) { d.LoadUser(); Rig r = new Rig(); r.Def = d; r.V["fa"] = "14200000"; if (d.Find("md0") != null && d.Find("md0").K == Kind.Choice) foreach (Item it in d.Find("md0").AllItems) if (it.Label == "USB") r.V["md0"] = it.Code; return r; }
        static string Of(VoiceOrders v, string s) { VoiceOrder o = v.Parse(s); return o == null ? "?" : o.ToString(); }

        // chaque réglage de chaque poste : son nom, marche et arrêt, chaque valeur, des nombres
        static void Orders(string l)
        {
            List<string> bad = new List<string>(); int posts = 0, words = 0, ph = 0; string on = l == "fr" ? "marche" : VoicePack.Get(l).On.Split('|')[0], off = l == "fr" ? "arrêt" : VoicePack.Get(l).Off.Split('|')[0]; HashSet<string> seen = new HashSet<string>();
            foreach (RadioDef d in Radios.All())
            {
                VoiceOrders v; posts++; try { v = new VoiceOrders(Fake(d), l); v.Guide(); } catch (Exception ex) { bad.Add(d.Key + " : " + ex.Message); continue; } HashSet<string> names = new HashSet<string>();
                foreach (VoiceOrders.Word w in v.Words)
                {
                    string n = w.Say[0], sp = l == "fr" ? n : VoicePack.Get(l).SpellAll(n); if (!names.Add(n)) bad.Add(d.Key + " : deux réglages nommés « " + n + " »"); if (!seen.Add(l + w.Name + w.C.K + w.Items.Count + w.Lo + w.Hi + w.Unit)) continue; words++; ph++; string t = Of(v, sp); if (w.Name != "mode data" && t != "lire " + w.Name) bad.Add(d.Key + " « " + sp + " » -> " + t);
                    if (w.Name != "mode data") foreach (string x in w.Say) if ((t = Of(v, l == "fr" ? x : VoicePack.Get(l).SpellAll(x))) != "lire " + w.Name) bad.Add(d.Key + " « " + x + " » -> " + t);
                    if (w.C.K == Kind.Toggle) { ph += 2; if ((t = Of(v, sp + " " + on)) != w.Name + " marche") bad.Add(d.Key + " « " + sp + " " + on + " » -> " + t); if ((t = Of(v, sp + " " + off)) != w.Name + " arrêt") bad.Add(d.Key + " « " + sp + " " + off + " » -> " + t); }
                    foreach (KeyValuePair<string, Item> p in l == "fr" ? w.Items : w.Other) { ph++; if ((t = Of(v, sp + " " + p.Key)) != w.Name + " = " + p.Value.Label && !(l == "fr" && (p.Key == "marche" || p.Key == "arrêt"))) bad.Add(d.Key + " « " + sp + " " + p.Key + " » -> " + t + " au lieu de " + p.Value.Label); }
                    if (w.C.K == Kind.Knob || w.C.K == Kind.Slide) foreach (int k in new int[] { 7, 71, 130, 2400 }) { ph++; if ((t = Of(v, sp + " " + VoiceOrders.TestSpell(l, k))) != "régler " + w.Name + " " + k) bad.Add(d.Key + " « " + sp + " " + VoiceOrders.TestSpell(l, k) + " » -> " + t); }
                }
            }
            check(bad.Count == 0, "ordres " + l + ", réglages : " + Few(bad)); info("  (info) ordres " + l + " : " + posts + " postes, " + words + " réglages différents, " + ph + " phrases");
        }

        // phrases et sens attendu, sur un FT-2000
        static string[] Said(string l)
        {
            return l == "en" ? new string[] {
                "fourteen two thirty", "fréquence 14230000", "fourteen megahertz two hundred and thirty", "fréquence 14230000", "fourteen point two three zero", "fréquence 14230000", "seven oh seventy four", "fréquence 7074000", "seven zero seven four", "fréquence 7074000", "twenty one two eighty five", "fréquence 21285000", "fifty one fifty", "fréquence 50150000", "fifty one one fifty", "fréquence 51150000",
                "thirty eight fifty", "fréquence 3850000", "eighteen forty", "fréquence 1840000", "seventy two hundred", "fréquence 7200000", "three five seven three", "fréquence 3573000", "twenty eight four hundred", "fréquence 28400000", "frequency fourteen two thirty point five", "fréquence 14230500", "nine megahertz four twenty", "fréquence 9420000", "four hundred seventy five kilohertz", "fréquence 475000", "go to seven one fifty", "fréquence 7150000",
                "twenty meters", "bande 20 mètres", "go to twenty meters", "bande 20 mètres", "one sixty meters", "bande 160 mètres", "forty meter band", "bande 40 mètres", "V F O B", "vfo B", "switch to V F O A", "vfo A", "U S B", "mode usb", "U S B mode", "mode usb", "switch to C W", "mode cw", "mode lower sideband", "mode lsb",
                "power", "lire puissance", "what is the power", "lire puissance", "power fifty watts", "régler puissance 50 watts", "set power to fifty watts", "régler puissance 50 watts", "increase the volume", "varier volume +", "turn the volume down", "varier volume -", "decrease the power by ten", "varier puissance -10", "increase volume to forty", "régler volume 40", "power fifty percent", "régler puissance 50 pour cent",
                "turn on the noise blanker", "anti parasites = NB", "compressor on", "compresseur marche", "turn the compressor off", "compresseur arrêt", "noise reduction", "lire réducteur de bruit", "up five kilohertz", "décaler 5000", "go down five hundred hertz", "décaler -500", "frequency", "dire v-freq", "what's the frequency", "dire v-freq", "what time is it", "dire v-heure", "S W R", "dire v-ros", "undo", "dire annule", "yes", "dire oui", "blah", "?" }
            : l == "de" ? new string[] {
                "vierzehn zwei dreißig", "fréquence 14230000", "vierzehn Megahertz zwei hundert dreißig", "fréquence 14230000", "vierzehn Komma zwei drei null", "fréquence 14230000", "sieben null vierundsiebzig", "fréquence 7074000", "einundzwanzig zwei fünfundachtzig", "fréquence 21285000", "fünfzig eins fünfzig", "fréquence 50150000", "drei sieben null null", "fréquence 3700000",
                "zwanzig Meter", "bande 20 mètres", "gehe auf vierzig Meter", "bande 40 mètres", "ein hundert sechzig Meter", "bande 160 mètres", "V F O B", "vfo B", "Betriebsart U S B", "mode usb", "schalte auf C W", "mode cw", "Leistung", "lire puissance", "wie hoch ist die Leistung", "lire puissance", "Leistung fünfzig Watt", "régler puissance 50 watts", "stelle die Leistung auf fünfzig Watt", "régler puissance 50 watts",
                "erhöhe die Lautstärke", "varier volume +", "verringere die Leistung um zehn", "varier puissance -10", "erhöhe die Lautstärke auf vierzig", "régler volume 40", "Kompressor ein", "compresseur marche", "schalte den Kompressor aus", "compresseur arrêt", "hoch um fünf Kilohertz", "décaler 5000", "fünf Kilohertz tiefer", "décaler -5000", "Frequenz", "dire v-freq", "wie spät ist es", "dire v-heure", "rückgängig", "dire annule", "ja", "dire oui" }
            : l == "es" ? new string[] {
                "catorce doscientos treinta", "fréquence 14230000", "catorce dos treinta", "fréquence 14230000", "catorce punto dos tres cero", "fréquence 14230000", "siete cero setenta y cuatro", "fréquence 7074000", "veintiuno doscientos ochenta y cinco", "fréquence 21285000", "cincuenta ciento cincuenta", "fréquence 50150000", "siete doscientos cincuenta", "fréquence 7250000",
                "veinte metros", "bande 20 mètres", "banda de cuarenta metros", "bande 40 mètres", "pasa a ochenta metros", "bande 80 mètres", "ciento sesenta metros", "bande 160 mètres", "V F O A", "vfo A", "modo U S B", "mode usb", "pasa a C W", "mode cw", "potencia", "lire puissance", "cuál es la potencia", "lire puissance", "potencia cincuenta vatios", "régler puissance 50 watts", "pon la potencia a cincuenta vatios", "régler puissance 50 watts",
                "aumenta el volumen", "varier volume +", "baja la potencia en diez", "varier puissance -10", "sube el volumen a cuarenta", "régler volume 40", "compresor activado", "compresseur marche", "desactiva el compresor", "compresseur arrêt", "sube cinco kilohercios", "décaler 5000", "baja quinientos hercios", "décaler -500", "frecuencia", "dire v-freq", "qué hora es", "dire v-heure", "anula", "dire annule", "sí", "dire oui", "A G C lento", "A G C = SLOW" }
            : l == "it" ? new string[] {
                "quattordici due cento trenta", "fréquence 14230000", "quattordici due trenta", "fréquence 14230000", "quattordici virgola due tre zero", "fréquence 14230000", "sette zero settantaquattro", "fréquence 7074000", "ventuno due cento ottantacinque", "fréquence 21285000", "venti metri", "bande 20 mètres", "passa ai quaranta metri", "bande 40 mètres", "cento sessanta metri", "bande 160 mètres", "V F O B", "vfo B", "modo U S B", "mode usb", "passa a C W", "mode cw",
                "potenza", "lire puissance", "qual è la potenza", "lire puissance", "potenza cinquanta watt", "régler puissance 50 watts", "imposta la potenza a cinquanta watt", "régler puissance 50 watts", "aumenta il volume", "varier volume +", "abbassa la potenza di dieci", "varier puissance -10", "alza il volume a quaranta", "régler volume 40", "compressore acceso", "compresseur marche", "disattiva il compressore", "compresseur arrêt",
                "sali di cinque kilohertz", "décaler 5000", "scendi di cinque cento hertz", "décaler -500", "frequenza", "dire v-freq", "che ore sono", "dire v-heure", "annulla", "dire annule", "sì", "dire oui", "potenza cinquanta per cento", "régler puissance 50 pour cent" }
            : new string[] {
                "quatorze duzentos e trinta", "fréquence 14230000", "quatorze dois trinta", "fréquence 14230000", "quatorze ponto dois três zero", "fréquence 14230000", "sete zero setenta e quatro", "fréquence 7074000", "vinte e um duzentos e oitenta e cinco", "fréquence 21285000", "cinquenta cento e cinquenta", "fréquence 50150000", "sete cento e meia", "fréquence 7106000", "vinte metros", "bande 20 mètres", "passe para quarenta metros", "bande 40 mètres", "cento e sessenta metros", "bande 160 mètres",
                "V F O A", "vfo A", "modo U S B", "mode usb", "mude para C W", "mode cw", "potência", "lire puissance", "qual é a potência", "lire puissance", "potência cinquenta watts", "régler puissance 50 watts", "ajuste a potência para cinquenta watts", "régler puissance 50 watts", "aumente o volume", "varier volume +", "abaixe a potência em dez", "varier puissance -10", "aumente o volume para quarenta", "régler volume 40",
                "compressor ligado", "compresseur marche", "desligue o compressor", "compresseur arrêt", "suba cinco quilohertz", "décaler 5000", "desça quinhentos hertz", "décaler -500", "frequência", "dire v-freq", "que horas são", "dire v-heure", "desfaça", "dire annule", "sim", "dire oui" };
        }
        static void Phrases(string l)
        {
            string[] p = Said(l); VoiceOrders v = new VoiceOrders(Fake(Radios.ByKey("ft2000")), l); List<string> bad = new List<string>(); for (int i = 0; i < p.Length; i += 2) { string t = Of(v, p[i]); if (t.StartsWith("lire v-")) t = "dire" + t.Substring(4); if (t.StartsWith("anti parasites =")) t = "anti parasites = NB"; if (t != p[i + 1]) bad.Add("« " + p[i] + " » -> " + t + " au lieu de " + p[i + 1]); } check(bad.Count == 0, "ordres " + l + ", phrases : " + Few(bad)); info("  (info) ordres " + l + " : " + p.Length / 2 + " phrases relues");
        }

        // ------------------------------------------------------------ anglais (HRL_ONLY=voixa) : la voix de Windows dit les ordres dans un fichier, le moteur de Windows les écoute ; même sens à l'arrivée. HRL_PLUS=100 : cent phrases de plus, tirées au hasard dans la grammaire.
        public static void Speech(Action<bool, string> c, Action<string> i)
        {
            check = c; info = i; string tag, why, tok = VoiceEngine.Find("en", out tag, out why); Cfg.Set("voix.langue", "en"); if (tok == null || Voice.Voices().Count == 0) { info("  (info) anglais : " + (why ?? Voice.NoVoice) + " ; essai sauté"); return; }
            Rig rs = Fake(Radios.ByKey("ft2000")); VoiceOrders v = new VoiceOrders(rs, "en", VoiceNavTest.PlacesOf(rs)); string gr = v.Srgs(tag); List<string> say = new List<string>(); string[] p = Said("en"); for (int k = 0; k < p.Length; k += 2) if (p[k + 1] != "?" && p[k] != "yes") say.Add(p[k]); int plus; int.TryParse(Environment.GetEnvironmentVariable("HRL_PLUS"), out plus);
            if (plus > 0) { XmlDocument x = new XmlDocument(); x.LoadXml(gr); rules = new Dictionary<string, XmlNode>(); foreach (XmlNode r in x.DocumentElement.ChildNodes) if (r.LocalName == "rule") rules[r.Attributes["id"].Value] = r; rnd = new Random(11); XmlNodeList top = rules["ordre"].FirstChild.ChildNodes; while (plus-- > 0) say.Add(Draw(top[rnd.Next(top.Count)])); }
            List<short[]> snd = new List<short[]>(); say.AddRange(new string[] { "go to power", "go to the volume", "go to squelch", "go to noise reduction", "go to frequency", "go to logbook", "go to settings", "go to connection" }); foreach (string s in say) snd.Add(VoiceEar.Pad(VoiceEar.To16(VoiceCmdTest.At48(s)))); List<string> bad = new List<string>(), low = new List<string>(); int ok = 0, sure = 0; long ms = 0; string e = null;
            Thread th = new Thread((ThreadStart)delegate
            {
                try
                {
                    VoiceEngine g = new VoiceEngine(tok); string f = Path.Combine(Cfg.Dir, "essai-en.grxml"); File.WriteAllText(f, gr, new UTF8Encoding(false)); g.Load(1, f); g.Use(1, true); File.Delete(f);
                    for (int k = 0; k < say.Count; k++)
                    {
                        VoiceEngine.Result r = g.Listen(snd[k], 8000); ms += r.Ms; string t = "", want = Of(v, say[k]), got = ""; double note = 1; foreach (VoiceEngine.Heard h in r.Phrases) { double s = h.Conf > 0 ? Math.Max(0.5, h.Score) : h.Score; if (h.Rejected || s < 0.3) continue; t += (t.Length > 0 ? " + " : "") + h.Text; got += (got.Length > 0 ? " + " : "") + Of(v, h.Text); note = Math.Min(note, s); }
                        if (got != want) { bad.Add("« " + say[k] + " » entendu « " + t + " » (" + note.ToString("0.00") + ")"); continue; } ok++; if (note >= 0.5) sure++; else low.Add(say[k]);
                    } g.Close();
                }
                catch (Exception ex) { e = ex.Message; }
            }); th.SetApartmentState(ApartmentState.MTA); th.Start(); th.Join(110000);
            info("  (info) anglais : " + ok + " phrases comprises sur " + say.Count + ", " + sure + " sans demander « yes », " + ms / Math.Max(1, say.Count) + " ms par phrase ; à confirmer : " + string.Join(" ; ", low.ToArray())); foreach (string s in bad) info("      " + s); check(e == null && ok >= say.Count * 0.9, "anglais, voix de Windows : " + ok + " phrases comprises sur " + say.Count + " (" + e + ")");
        }

        // ------------------------------------------------------------ phrases tirées au hasard dans la grammaire donnée à Windows : chacune doit être comprise
        static Random rnd; static Dictionary<string, XmlNode> rules;
        static string Draw(XmlNode n)
        {
            StringBuilder b = new StringBuilder();
            foreach (XmlNode c in n.ChildNodes)
            {
                if (c is XmlText || c is XmlWhitespace) { b.Append(" " + c.Value + " "); continue; } string name = c.LocalName; if (name == "ruleref") b.Append(" " + Draw(rules[c.Attributes["uri"].Value.Substring(1)]) + " ");
                else if (name == "one-of") b.Append(" " + Draw(c.ChildNodes[rnd.Next(c.ChildNodes.Count)]) + " "); else if (name == "item") { if (c.Attributes["repeat"] == null || rnd.Next(2) == 0) b.Append(" " + Draw(c) + " "); }
            }
            return Regex.Replace(b.ToString(), @"\s+", " ").Trim();
        }
        static void Walk(string l)
        {
            rnd = new Random(7); List<string> bad = new List<string>(); int n = 0; string tag = l == "en" ? "en-US" : l == "pt" ? "pt-BR" : l + "-" + l.ToUpperInvariant(), engine, why; string file = Environment.GetEnvironmentVariable("HRL_TIRAGE"); StringBuilder o = new StringBuilder();
            foreach (string key in new string[] { "ft2000", "ftdx101", "ic7300", "ic9700", "ts590", "k4", "ic7760", "ft100" })
            {
                RadioDef d = Radios.ByKey(key); if (d == null) { bad.Add("poste " + key + " absent"); continue; } Rig rf = Fake(d); VoiceOrders v = new VoiceOrders(rf, l, VoiceNavTest.PlacesOf(rf)); XmlDocument x = new XmlDocument(); x.LoadXml(v.Srgs(tag)); rules = new Dictionary<string, XmlNode>(); foreach (XmlNode r in x.DocumentElement.ChildNodes) if (r.LocalName == "rule") rules[r.Attributes["id"].Value] = r;
                foreach (XmlNode top in rules["ordre"].FirstChild.ChildNodes) for (int i = 0; i < 12; i++) { string s = Draw(top); n++; VoiceOrder a = v.Parse(s); if (a == null) bad.Add(key + " « " + s + " »"); if (key == "ft2000") o.Append(s + "  ->  " + (a == null ? "?" : a.ToString()) + "\r\n"); }
            }
            check(bad.Count == 0, "ordres " + l + ", phrases tirées de la grammaire : " + Few(bad)); info("  (info) ordres " + l + " : " + n + " phrases tirées au hasard dans la grammaire"); if (file != null) File.WriteAllText(Path.Combine(file, "tirage-" + l + ".txt"), o.ToString(), Encoding.UTF8);
            // le moteur de Windows, s'il est installé dans cette langue, accepte-t-il la liste ?
            string tok = VoiceEngine.Find(l, out engine, out why); if (tok == null) { info("  (info) ordres " + l + " : " + why); return; } string e = null; long ms = 0;
            Rig ry = Fake(Radios.ByKey("ft2000")); List<KeyValuePair<string, string>> pl = VoiceNavTest.PlacesOf(ry); Thread th = new Thread((ThreadStart)delegate { try { VoiceEngine g = new VoiceEngine(tok); string f = Path.Combine(Cfg.Dir, "essai-" + l + ".grxml"); File.WriteAllText(f, new VoiceOrders(ry, l, pl).Srgs(engine), new UTF8Encoding(false)); System.Diagnostics.Stopwatch q = System.Diagnostics.Stopwatch.StartNew(); g.Load(1, f); ms = q.ElapsedMilliseconds; File.WriteAllText(f, VoiceOrders.SrgsReply(l, engine), new UTF8Encoding(false)); g.Load(0, f); File.Delete(f); g.Close(); } catch (Exception ex) { e = ex.Message; } }); th.SetApartmentState(ApartmentState.MTA); th.Start(); th.Join(30000);
            check(e == null, "ordres " + l + ", liste refusée par le moteur de Windows : " + e); info("  (info) ordres " + l + " : liste acceptée par le moteur " + engine + " en " + ms + " ms");
        }
    }
}
