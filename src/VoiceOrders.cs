using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace HamRadioLink
{
    // Un ordre parlé, compris : quoi faire, sur quel réglage, avec quelle valeur.
    public class VoiceOrder
    {
        public enum Act { Read, Set, Vary, Switch, Choose, Freq, Shift, Mode, Band, Vfo, Go, Talk }
        public Act Do; public string What = "";      // Read : commande de VoiceWatch (« v-freq »…), vide = le réglage W ; Mode : « usb »… ou libellé du poste ; Go : clé de l'endroit (VoiceNav) ; Talk : oui, non, annule, répète, silence, aide
        public VoiceOrders.Word W; public Item It;   // réglage du poste, choix demandé
        public double Value; public string Unit = ""; public bool Bare;      // nombre dit, son unité ; Bare : « augmente le volume », sans dire de combien
        public long Hz; public bool Doubt;           // fréquence ; Doubt : les mots dits peuvent vouloir dire plusieurs fréquences
        public bool Near;                            // Go : endroit de la fenêtre de devant (VoiceOrders.Ahead), pas de la fenêtre principale
        // écriture courte d'un ordre (journal, essais)
        public override string ToString()
        {
            string v = Value.ToString(CultureInfo.InvariantCulture) + (Unit.Length > 0 ? " " + Unit : ""), n = W != null ? W.Name : What;
            switch (Do) { case Act.Read: return "lire " + n; case Act.Set: return "régler " + n + " " + v; case Act.Vary: return "varier " + n + " " + (Bare ? (Value > 0 ? "+" : "-") : (Value > 0 ? "+" : "") + v); case Act.Switch: return n + (Value > 0 ? " marche" : " arrêt"); case Act.Choose: return n + " = " + It.Label;
                case Act.Go: return "aller sur " + What; case Act.Freq: return "fréquence " + Hz + (Doubt ? " ?" : ""); case Act.Shift: return "décaler " + Hz; case Act.Mode: return "mode " + What; case Act.Band: return "bande " + What; case Act.Vfo: return "vfo " + What; }
            return "dire " + What;
        }
    }

    // Ordres parlés (2.39) : les phrases attendues, données au moteur de reconnaissance de Windows (norme SRGS), et le sens de la phrase reconnue.
    // Un réglage porte le nom que la voix lui donne (VoiceText.Name) : ce que HamRadioLink annonce quand un réglage change, on peut le lui dire. La liste est refaite pour chaque poste, avec ses propres réglages et leurs valeurs.
    // Ici, les phrases françaises et ce qui ne dépend pas de la langue ; les autres langues : VoiceOrdersLang.cs.
    public partial class VoiceOrders
    {
        // Réglages qui se commandent à la voix, sous leur nom parlé ; article ; autres façons de les nommer. N'y sont pas, exprès : émission, accord d'antenne, VOX, ampli, puissance maximale.
        static readonly string[,] Known = {
            { "puissance", "la", "" }, { "volume", "le", "" }, { "gain micro", "le", "" }, { "gain H F", "le", "" }, { "squelch", "le", "" }, { "niveau du squelch", "le", "squelch" }, { "sourdine", "la", "" },
            { "anti parasites", "l'", "noise blanker|N B" }, { "anti parasites 1", "l'", "anti parasites|noise blanker|N B" }, { "anti parasites 2", "l'", "" }, { "niveau anti parasites", "le", "" },
            { "réducteur de bruit", "le", "D N R|N R" }, { "niveau du réducteur de bruit", "le", "" }, { "notch automatique", "le", "D N F" }, { "notch", "le", "" }, { "notch manuel", "le", "notch" }, { "fréquence du notch", "la", "" }, { "suppresseur de battements", "le", "" },
            { "contour", "le", "" }, { "fréquence du contour", "la", "" }, { "préampli", "le", "" }, { "atténuateur", "l'", "" }, { "A G C", "l'", "" }, { "compresseur", "le", "processeur" }, { "niveau du compresseur", "le", "" }, { "égaliseur du micro", "l'", "" }, { "égaliseur d'émission", "l'", "" },
            { "filtre", "le", "" }, { "filtre étroit", "le", "" }, { "filtre de tête", "le", "" }, { "largeur du filtre", "la", "largeur" }, { "décalage du filtre", "le", "" }, { "coupure basse", "la", "" }, { "coupure haute", "la", "" },
            { "clarifier", "le", "" }, { "clarifier réception", "le", "" }, { "clarifier émission", "le", "" }, { "R I T", "le", "" }, { "X I T", "le", "" }, { "split", "le", "" }, { "break in", "le", "" }, { "vitesse C W", "la", "" }, { "tonalité C W", "la", "" },
            { "monitoring", "le", "" }, { "niveau du monitoring", "le", "" }, { "verrouillage", "le", "" }, { "antenne", "l'", "" }, { "antenne de réception", "l'", "" }, { "pas rapide", "le", "" }, { "double écoute", "la", "" }, { "récepteur secondaire", "le", "" }, { "présélecteur", "le", "" },
            { "mode data", "le", "" }, { "mode F T 8", "le", "F T 8" } };
        // lectures qui ne sont pas un réglage : commande de VoiceWatch, façons de la demander
        static readonly string[,] Asks = {
            { "v-freq", "fréquence|la fréquence" }, { "v-mode", "mode|le mode" }, { "v-band", "bande|la bande" }, { "v-vfo", "V F O|le V F O" }, { "v-ros", "R O S|le R O S|le ros" }, { "v-signal", "signal|le signal|S mètre|le S mètre" },
            { "v-tout", "état complet|l'état complet|état du poste|l'état du poste" }, { "v-heure", "heure|l'heure|quelle heure est-il" } };
        static readonly string[,] Talks = { { "répète", "répète" }, { "silence", "silence|tais-toi" }, { "aide", "aide" }, { "annule", "annule" } };
        static readonly string[,] Reply = { { "oui", "oui|confirme" }, { "non", "non" } };      // attendus seulement quand HamRadioLink a posé une question : un « oui » isolé se confond trop facilement avec un bruit
        // modes : nom interne, façons de le dire, libellés possibles sur les postes, du préféré au moins bon
        static readonly string[,] Modes = {
            { "usb", "U S B|bande latérale supérieure", "USB;USB .*" }, { "lsb", "L S B|bande latérale inférieure", "LSB;LSB .*" }, { "blu", "B L U|phonie", "" }, { "cw", "C W|télégraphie", "CW;CW-?U;CW-?L;CW .*;CW.*" }, { "am", "A M", "AM;AM .*" }, { "fm", "F M", "FM;NFM;FM-?N;FM.*" },
            { "rtty", "R T T Y|télétype", "RTTY;RTTY-L(SB)?;FSK;RTTY.*" }, { "data", "data|numérique", "DATA-U;USB-D1?;PKT-U(SB)?;DIGU;DATA;PKT;DIG;USB-D.*;PKT.*;DATA.*" } };
        const string GoTo = "aller sur|va sur|aller à|va à|aller au|va au|aller aux|va aux|aller dans|va dans";      // devant le nom d'un endroit de la fenêtre
        const string Show = "donne-moi|dis-moi|demande|quelle est", Put = "mets|règle", Up = "augmente|monte", Down = "baisse|diminue|descends", TurnOn = "active|allume", TurnOff = "coupe|désactive|arrête", On = "marche|en marche", Off = "arrêt|à l'arrêt";
        // bandes : nom parlé, bas et haut (kHz, partie amateur en France), fréquence prise si le poste n'a pas de touche pour cette bande, libellés possibles de cette touche
        class Range { public string Name; public int Lo, Hi, Def; public string Keys; public Range(string n, int lo, int hi, int def, string keys) { Name = n; Lo = lo; Hi = hi; Def = def; Keys = keys; } }
        static readonly Range[] Bands = {
            new Range("160 mètres", 1810, 2000, 1840, "1.8"), new Range("80 mètres", 3500, 3800, 3700, "3.5"), new Range("60 mètres", 5351, 5367, 5357, "5"), new Range("40 mètres", 7000, 7200, 7100, "7"), new Range("30 mètres", 10100, 10150, 10120, "10"), new Range("20 mètres", 14000, 14350, 14200, "14"),
            new Range("17 mètres", 18068, 18168, 18130, "18"), new Range("15 mètres", 21000, 21450, 21250, "21"), new Range("12 mètres", 24890, 24990, 24950, "24|24.5|24.9"), new Range("10 mètres", 28000, 29700, 28500, "28"), new Range("6 mètres", 50000, 52000, 50150, "50"), new Range("4 mètres", 70000, 70500, 70200, "70"),
            new Range("2 mètres", 144000, 146000, 144300, "144"), new Range("70 centimètres", 430000, 440000, 432200, "430|432"), new Range("23 centimètres", 1240000, 1300000, 1296200, "1200|1296|1240") };

        // ------------------------------------------------------------ nombres en lettres
        static readonly string[] U = { "zéro", "un", "deux", "trois", "quatre", "cinq", "six", "sept", "huit", "neuf", "dix", "onze", "douze", "treize", "quatorze", "quinze", "seize", "dix-sept", "dix-huit", "dix-neuf" };
        static readonly string[] D = { "", "", "vingt", "trente", "quarante", "cinquante", "soixante", "soixante", "quatre-vingt", "quatre-vingt" };
        public static string Spell(int n)
        {
            if (n < 20) return U[n];
            if (n < 100) { int d = n / 10, u = n % 10; if (d == 7 || d == 9) u += 10; if (u == 0) return D[d] + (d == 8 ? "s" : ""); return D[d] + ((u == 1 || u == 11) && d < 8 ? " et " : "-") + U[u]; }
            if (n < 1000) return (n < 200 ? "" : U[n / 100] + " ") + "cent" + (n % 100 == 0 ? "" : " " + Spell(n % 100));      // « cent » sans s : les deux se prononcent pareil, un seul est donné au moteur
            return (n < 2000 ? "" : Spell(n / 1000) + " ") + "mille" + (n % 1000 == 0 ? "" : " " + Spell(n % 1000));
        }
        // « 2 virgule 4 kilohertz » -> « deux virgule quatre kilohertz »
        static string SpellAll(string s) { return Regex.Replace(s, @"\d+", delegate(Match m) { int n; return int.TryParse(m.Value, out n) && n < 10000 ? Spell(n) : m.Value; }); }
        // Belgique et Suisse seulement : septante, huitante, octante, nonante (ailleurs, ces mots en plus se confondraient avec les autres)
        static readonly bool Septante = Array.IndexOf(new string[] { "BE", "CH", "LU" }, RegionInfo.CurrentRegion.TwoLetterISORegionName) >= 0;
        static IEnumerable<string> Ways(int n)
        {
            yield return Spell(n); if (!Septante || n < 70 || n > 99) yield break; int d = n / 10, u = n % 10;
            foreach (string b in d == 7 ? new string[] { "septante" } : d == 8 ? new string[] { "huitante", "octante" } : new string[] { "nonante" }) yield return b + (u == 0 ? "" : u == 1 ? " et un" : "-" + U[u]);
        }

        // ------------------------------------------------------------ vocabulaire du poste
        public class Word
        {
            public string Name, Article; public List<string> Say = new List<string>(), Keys = new List<string>();      // nom, façons de le dire, et les mêmes simplifiées pour la lecture
            public Ctl C; public Item On, Off; public readonly List<KeyValuePair<string, Item>> Items = new List<KeyValuePair<string, Item>>();      // valeurs d'un choix, en mots
            public double Lo, Hi; public string Unit = "";      // bornes et unité affichées d'un potentiomètre
            public readonly List<KeyValuePair<string, Item>> Other = new List<KeyValuePair<string, Item>>();      // valeurs d'un choix dans la langue des ordres, si ce n'est pas le français
        }
        public readonly RadioDef Def; public readonly List<Word> Words = new List<Word>(); readonly Rig rig; readonly Ctl md, bd; readonly bool vfos;
        readonly List<string[]> modes = new List<string[]>();      // nom interne ou libellé, façon de le dire

        // code : langue des ordres, « fr », « en »… ; places : clé et nom des endroits où l'on peut aller (VoiceNav.Places) ; near : ceux de la fenêtre du programme qui est devant (journal…), qui l'emportent
        public INavFace Ahead;
        public VoiceOrders(Rig r, string code, List<KeyValuePair<string, string>> places = null, List<KeyValuePair<string, string>> near = null) : this(r, code) { if (near != null) Spots(near, true); if (places != null) Spots(places, false); }
        VoiceOrders(Rig r, string code)
        {
            pk = code == "fr" ? null : VoicePack.Get(code); rig = r; Def = r != null ? r.Def : null; if (Def == null) return; md = VoiceText.ModeCtl(r) ?? Def.Find("md0"); if (md != null && md.K != Kind.Choice) md = null; bd = Def.Find("band"); if (bd != null && (bd.K != Kind.Choice || Own)) bd = null; vfos = VfoCtl(Def) != null && !Own;
            foreach (Ctl c in Def.C)
            {
                if (!Usable(c) || (Own && c.Id != "pwr" && c.Id != "af" && c.Id != "split")) continue; string n = VoiceText.Name(Def, c); if (Words.Exists(delegate(Word x) { return x.Name == n; })) continue;
                for (int i = 0; i < Known.GetLength(0); i++) if (Known[i, 0] == n) { Word w = new Word(); w.Name = n; w.Article = Known[i, 1]; w.C = c; w.Say.Add(n); if (Values(w)) Words.Add(w); break; }
            }
            if (pk != null) { Rename(); return; }
            // autres noms : seulement ceux qui ne désignent pas déjà un autre réglage de ce poste
            foreach (Word w in Words.ToArray()) for (int i = 0; i < Known.GetLength(0); i++) if (Known[i, 0] == w.Name && Known[i, 2].Length > 0) foreach (string s in Known[i, 2].Split('|')) if (!Words.Exists(delegate(Word x) { return x.Say.Contains(s); })) w.Say.Add(s);
            foreach (Word w in Words) foreach (string s in w.Say) w.Keys.Add(Plain(SpellAll(s)));
            // modes : les noms courants que ce poste a, puis chacun de ses libellés
            HashSet<string> had = new HashSet<string>(); Word data = Words.Find(delegate(Word x) { return x.Name == "mode data"; });
            for (int i = 0; i < Modes.GetLength(0); i++) if (Modes[i, 0] == "blu" ? ModeItem("usb") != null && ModeItem("lsb") != null : ModeItem(Modes[i, 0]) != null || (Modes[i, 0] == "data" && data != null)) foreach (string s in Modes[i, 1].Split('|')) { modes.Add(new string[] { Modes[i, 0], s }); had.Add(Plain(s)); }
            if (md != null) foreach (Item it in md.AllItems) { if (string.IsNullOrEmpty(it.Label)) continue; string s = SpellAll(VoiceText.Speak(it.Label)); if (had.Add(Plain(s))) modes.Add(new string[] { it.Label, s }); }
        }
        // endroits de la fenêtre (2.43) : chaque touche sous le nom que Tab lui donne, et les autres noms de ce réglage quand ils ne désignent rien d'autre
        class Spot { public string Key, Name; public bool Near; public readonly List<string> Say = new List<string>(), Keys = new List<string>(); }
        readonly List<Spot> spots = new List<Spot>(); readonly HashSet<string> taken = new HashSet<string>();      // taken : noms déjà pris, le premier l'emporte
        static readonly string[,] Alias = { { "journal de trafic", "journal|log|carnet de trafic" }, { "paramètres", "réglages|options" }, { "moniteur cat", "moniteur" }, { "partage du poste", "partage" }, { "réglages du réseau", "réseau" }, { "changement de bande", "bandes" }, { "HamRadioLink", "la fenêtre principale" } };
        void Spots(List<KeyValuePair<string, string>> l, bool near)
        {
            Action<Spot, string> add = delegate(Spot s, string say) { say = pk == null ? SpellAll(say) : pk.SpellAll(say); string k = pk == null ? Plain(say) : pk.Fold(say); if (k.Length == 0 || !taken.Add(k)) return; s.Say.Add(say); s.Keys.Add(k); };
            foreach (KeyValuePair<string, string> p in l) { string n = near ? Heard(p.Value) : pk == null ? p.Value : VoiceLang.To(pk.Code, p.Value); if (n == null) continue; Spot s = new Spot(); s.Key = p.Key; s.Name = p.Value; s.Near = near; add(s, n); if (s.Say.Count > 0) spots.Add(s); }
            if (!near) foreach (Spot s in spots.FindAll(delegate(Spot x) { return !x.Near; })) { Word w = Words.Find(delegate(Word x) { return x.Name == s.Name; }); if (w != null) foreach (string x in w.Say) add(s, x); if (pk == null) for (int i = 0; i < Alias.GetLength(0); i++) if (Alias[i, 0] == s.Name) foreach (string x in Alias[i, 1].Split('|')) add(s, x); }
        }
        // nom d'un endroit de la fenêtre de devant (2.47), dans la langue des ordres ; null : on ne saurait pas le dire (signes, autre alphabet, mot sans traduction, grand nombre)
        static readonly Regex Latin = new Regex(@"^[\p{IsBasicLatin}\p{IsLatin-1Supplement}\p{IsLatinExtended-A}]+$", RegexOptions.CultureInvariant);
        string Heard(string n)
        {
            string c = pk == null ? "fr" : pk.Code; if (n.IndexOf(VoiceLang.Mark) >= 0 ? VoiceLang.Code != c : !VoiceLang.Knows(c, n)) return null;
            n = Regex.Replace(Regex.Replace(VoiceLang.To(c, n).Replace('’', '\''), @"[^\p{L}\p{Nd}'-]+|(?<!\p{L})['-]|['-](?!\p{L})", " "), " +", " ").Trim(); return n.Length == 0 || n.Length > 80 || !Latin.IsMatch(n) || Regex.IsMatch(n, @"\d{5}") ? null : n;
        }
        // les mêmes noms dits seuls, sans « aller sur » ; « annuler » se confondrait avec l'ordre « annule »
        string Alone() { List<string> l = new List<string>(); foreach (Spot s in spots) if (s.Near && s.Name.Trim(VoiceLang.Mark) != "annuler") foreach (string x in s.Say) l.Add(Xml(x)); return l.Count > 0 ? Any(l) : ""; }
        VoiceOrder Lone(string phrase) { string t = pk == null ? Plain(SpellAll(phrase ?? "")) : pk.Fold(pk.SpellAll(phrase ?? "")); VoiceOrder o = spots.Exists(delegate(Spot x) { return x.Near && x.Keys.Contains(t); }) ? Going(new VoiceOrder(), t) : null; return o != null && o.Near ? o : null; }
        // les noms, précédés ou non d'un article ; l' devant une voyelle (français, italien)
        string SpotNames(string article, bool elide) { List<string> l = new List<string>(), v = new List<string>(); foreach (Spot s in spots) foreach (string x in s.Say) { l.Add(Xml(x)); if (elide && "aeiouéèêà".IndexOf(char.ToLowerInvariant(x[0])) >= 0) v.Add("l'" + Xml(x)); } string all = Opt(Any(article)) + " " + Any(l); return v.Count == 0 ? all : Any(new string[] { all, Any(v) }); }
        VoiceOrder Going(VoiceOrder o, string t) { if (t.StartsWith("@ ")) t = t.Substring(2); Spot s = spots.Find(delegate(Spot x) { return x.Keys.Contains(t); }); if (s == null) return null; o.Do = VoiceOrder.Act.Go; o.What = s.Key; o.Near = s.Near; return o; }
        public List<string> SpotList { get { List<string> l = new List<string>(); foreach (Spot s in spots) l.Add(s.Say[0]); return l; } }
        bool Own { get { return Def.Key == "ic7760"; } }      // poste commandé par sa propre fenêtre : elle ne reçoit du reste du programme que fréquence, mode, puissance, volume et split (IcSet)
        static bool Usable(Ctl c)
        {
            if (c.Id == "split" ? c.Hidden || c.Removed || c.K != Kind.Toggle : !VoiceWatch.Followed(c)) return false;
            return c.Local ? c.Id == "ft8" || c.Id == "ft8w" : !string.IsNullOrEmpty(c.Set);
        }
        // valeurs possibles du réglage ; faux = rien que la voix puisse demander
        bool Values(Word w)
        {
            Ctl c = w.C; if (c.K == Kind.Toggle) return true;
            if (c.K == Kind.Choice)
            {
                foreach (Item it in c.AllItems)
                {
                    string t = VoiceText.Choice(c, it); if (string.IsNullOrEmpty(t)) continue; bool off = t == "arrêt" || t.StartsWith("coupé"); if (off) { if (w.Off == null) w.Off = it; } else if (w.On == null || t == "automatique" && w.Name == "A G C" || t == "marche") w.On = it;
                    foreach (string p in t.Split(',')) { if (pk != null) AddOther(w, p.Trim(), it); string s = SpellAll(p.Trim()); if (s.Length == 0) continue; Add(w, s, it); Match m = Regex.Match(s, "^(.+) (décibels|hertz)$"); if (m.Success) Add(w, m.Groups[1].Value, it); }
                }
                return w.Items.Count > 1;
            }
            bool any = false; double x; string u; w.Lo = double.MaxValue; w.Hi = double.MinValue; for (int v = c.Min; v <= Top(c); v += Math.Max(1, c.Step)) if (Shown(rig, c, v, out x, out u)) { any = true; w.Lo = Math.Min(w.Lo, x); w.Hi = Math.Max(w.Hi, x); w.Unit = u; }
            return any || Wide(w);      // largeur du filtre : rien d'affiché en AM et en FM, mais elle existe dans les autres modes
        }
        static void Add(Word w, string say, Item it) { string k = Plain(say); if (!w.Items.Exists(delegate(KeyValuePair<string, Item> p) { return Plain(p.Key) == k; })) w.Items.Add(new KeyValuePair<string, Item>(say, it)); }
        static bool Wide(Word w) { return w.Name.StartsWith("largeur") || w.Name.StartsWith("fréquence") || w.Name.StartsWith("décalage") || w.Name.StartsWith("coupure") || w.Name.StartsWith("tonalité"); }
        public int Top(Ctl c) { return MeterCal.KnobMax(Def, c); }

        // ------------------------------------------------------------ valeur affichée d'un potentiomètre : nombre et unité (« 50 W », « 2.4 kHz » = 2400 Hz, « 40% »)
        static readonly Regex ShownRx = new Regex(@"^([+-]?\d+(?:[.,]\d+)?)\s*(%|[A-Za-z]*)$", RegexOptions.CultureInvariant);
        public static bool Shown(Rig r, Ctl c, int v, out double x, out string unit)
        {
            x = 0; unit = ""; string t = VoiceText.Shown(r, c, v); if (string.IsNullOrEmpty(t)) return false; Match m = ShownRx.Match(t.Trim()); if (!m.Success) return false; x = double.Parse(m.Groups[1].Value.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture);
            switch (m.Groups[2].Value) { case "%": unit = "pour cent"; break; case "W": unit = "watts"; break; case "kHz": x *= 1000; unit = "hertz"; break; case "Hz": unit = "hertz"; break; case "dB": unit = "décibels"; break; case "ms": unit = "millisecondes"; break; case "wpm": unit = "mots par minute"; break; }
            return true;
        }
        // Valeur à envoyer pour que le poste affiche le nombre demandé. Le nombre que la voix annonce est donc celui que l'on dit, quel que soit le poste ; sinon, la raison du refus.
        public bool Raw(Word w, double want, string unit, out int raw, out string why)
        {
            Ctl c = w.C; int lo = c.Min, hi = Top(c), st = Math.Max(1, c.Step); raw = lo; why = null; double x, a = double.MaxValue, z = double.MinValue; string u, uu = "";
            for (int v = lo; v <= hi; v += st) if (Shown(rig, c, v, out x, out u)) { a = Math.Min(a, x); z = Math.Max(z, x); uu = u; } if (a > z) { why = Cap(w.Name) + " sans effet dans ce mode."; return false; }
            if (unit == "kilohertz") { want *= 1000; unit = "hertz"; }
            if (unit == "pour cent" && uu != "pour cent") { if (want < 0 || want > 100) { why = Limits(w, 0, 100, unit); return false; } raw = Snap(lo + (hi - lo) * want / 100, lo, hi, st); return true; }
            if (unit == "watts" && uu != "watts") { if (uu != "pour cent" && uu != "") { why = Cap(w.Name) + " ne se règle pas en watts."; return false; } double top = MeterCal.PMax(Def.Key); if (want > top) { why = Limits(w, 0, top, unit); return false; } raw = Snap(lo + (hi - lo) * want / top, lo, hi, st); return true; }
            if (want < a || want > z) { why = Limits(w, a, z, uu); return false; }
            raw = Near(c, want, lo); return true;
        }
        // position du bouton dont la valeur affichée est la plus proche du nombre voulu
        int Near(Ctl c, double want, int none) { int best = none, st = Math.Max(1, c.Step); double x, gap = double.MaxValue; string u; for (int v = c.Min; v <= Top(c); v += st) if (Shown(rig, c, v, out x, out u) && Math.Abs(x - want) < gap) { gap = Math.Abs(x - want); best = v; } return best; }
        // « baisse la puissance de 10 » : à partir de la valeur affichée, jusqu'au bout de la course au plus
        public bool Vary(Word w, int cur, double delta, string unit, out int raw, out string why)
        {
            Ctl c = w.C; int lo = c.Min, hi = Top(c), st = Math.Max(1, c.Step); double x; string u; raw = cur; why = null; if (!Shown(rig, c, cur, out x, out u)) { why = Cap(w.Name) + " sans effet dans ce mode."; return false; }
            if (unit == "kilohertz") delta *= 1000; else if ((unit == "pour cent" || unit == "watts") && unit != u) { raw = Snap(cur + (hi - lo) * delta / (unit == "watts" ? MeterCal.PMax(Def.Key) : 100), lo, hi, st); return true; } raw = Near(c, x + delta, cur); return true;
        }
        static int Snap(double v, int lo, int hi, int st) { return Math.Max(lo, Math.Min(hi, lo + (int)Math.Round((v - lo) / st) * st)); }
        static string Limits(Word w, double a, double z, string unit) { return Cap(w.Name) + " : de " + VoiceText.Speak(a.ToString("0.#", CultureInfo.InvariantCulture)) + " à " + VoiceText.Speak(z.ToString("0.#", CultureInfo.InvariantCulture)) + (unit.Length > 0 ? " " + unit : "") + "."; }
        public static string Cap(string s) { int i = s.Length > 1 && s[0] == VoiceLang.Mark ? 1 : 0; return s.Length == 0 ? s : s.Substring(0, i) + char.ToUpper(s[i]) + s.Substring(i + 1); }
        // « augmente », « baisse » sans dire de combien : à peu près un dixième de la course ; un cran quand la course n'en a que quelques dizaines
        public int Notch(Word w, int cur, int sens)
        {
            Ctl c = w.C; int lo = c.Min, hi = Top(c), st = Math.Max(1, c.Step), n = (hi - lo) / st; if (n <= 50) return Math.Max(lo, Math.Min(hi, cur + sens * st * Math.Max(1, n / 20)));
            double x; string u; if (!Shown(rig, c, cur, out x, out u)) return Snap(cur + sens * (hi - lo) / 10.0, lo, hi, st);
            double d = Nice((w.Hi - w.Lo) / 10); if (u == "watts" && (sens < 0 ? x <= 20 : x < 20)) d = 5; return Near(c, x + sens * d, cur);
        }
        static double Nice(double d) { double p = Math.Pow(10, Math.Floor(Math.Log10(Math.Max(1, d)))), m = d / p; return Math.Max(1, (m < 1.5 ? 1 : m < 3.5 ? 2 : m < 7.5 ? 5 : 10) * p); }

        // ------------------------------------------------------------ mode, bande et VFO du poste
        public Item ModeItem(string name)
        {
            if (md == null) return null; Item[] l = md.AllItems; for (int i = 0; i < Modes.GetLength(0); i++) if (Modes[i, 0] == name) { foreach (string p in Modes[i, 2].Split(';')) { if (p.Length == 0) continue; Regex x = new Regex("^(?:" + p + ")$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant); foreach (Item it in l) if (x.IsMatch(it.Label ?? "")) return it; } return null; }
            return Array.Find(l, delegate(Item it) { return it.Label == name; });
        }
        bool HasBand(Range b) { return b.Lo * 1000L < Def.MaxFreq && (BandKey(b) != null || bd == null || Def.MaxFreq < 100000000); }      // poste HF : toutes ses bandes, même sans touche ; au-dessus de 100 MHz, celles de ses touches
        Item BandKey(Range b) { if (bd == null) return null; string[] k = b.Keys.Split('|'); foreach (Item it in bd.AllItems) if (Array.IndexOf(k, it.Label.Split(' ')[0]) >= 0) return it; return null; }
        // touche de bande du poste, sinon une fréquence de cette bande
        public bool BandTarget(string name, out Item key, out long hz) { key = null; hz = 0; foreach (Range b in Bands) if (b.Name == name) { key = BandKey(b); hz = b.Def * 1000L; return true; } return false; }
        public Ctl BandCtl { get { return bd; } } public Ctl ModeC { get { return md; } }
        // touche de choix du VFO : la commande VS du poste, ou la touche A / B d'un poste Portable
        public static Ctl VfoCtl(RadioDef d) { if (d == null || d.Find("fb") == null) return null; Ctl v = d.Find("vs"); if (v != null && !v.Removed && v.K == Kind.Choice && !string.IsNullOrEmpty(v.Set)) return v; foreach (Ctl c in d.C) if (c.K == Kind.Choice && (c.Set == "VS{v};" || c.Share == "vs") && !c.Removed) return c; return null; }

        // ------------------------------------------------------------ grammaire (norme SRGS) donnée au moteur de Windows
        static string Xml(string s) { return s.Replace("&", "&amp;").Replace("<", "&lt;"); }
        static string Any(IEnumerable<string> l) { StringBuilder b = new StringBuilder("<one-of>"); foreach (string s in l) b.Append("<item>" + s + "</item>"); return b.Append("</one-of>").ToString(); }
        static string Any(string list) { return Any(Xml(list).Split('|')); }
        static string Opt(string x) { return "<item repeat=\"0-1\">" + x + "</item>"; }
        static string Ref(string rule) { return "<ruleref uri=\"#" + rule + "\"/>"; }
        class Rules { readonly StringBuilder b = new StringBuilder(); readonly HashSet<string> had = new HashSet<string>(); public string Add(string id, string body) { if (had.Add(id)) b.Append("<rule id=\"" + id + "\">" + body + "</rule>\n"); return Ref(id); } public override string ToString() { return b.ToString(); } }
        static List<string> Range2(int a, int z) { List<string> l = new List<string>(); for (int n = a; n <= z; n++) l.AddRange(Ways(n)); return l; }
        // nombres de 0 à max (arrondi à la centaine, ou à 9999) : moins de nombres possibles, moins d'erreurs. tens : seulement les dizaines (largeurs et fréquences en hertz : « 1670 » ne se confond plus avec « 1677 »)
        static string Number(Rules r, double max, bool tens) { return Any(new string[] { "zéro", Above0(r, max, tens) }); }
        static string Above0(Rules r, double max, bool tens)
        {
            string p = tens ? "d" : "n", n99 = tens ? r.Add("d10a90", Any(Tens10())) : r.Add("n1a99", Any(Range2(1, 99))); if (max <= 0) return n99; if (max <= 999) return Any(new string[] { n99, Cents(r, max, p, n99) });
            string below = r.Add(p + "999", Any(new string[] { n99, Cents(r, 999, p, n99) })); return r.Add(p + "9999", Any(new string[] { below, "mille " + Opt(below), r.Add("n2a9", Any(Range2(2, 9))) + " mille " + Opt(below) }));
        }
        // « cent », « deux cent trente » : de 100 à max
        static string Cents(Rules r, double max, string p, string n99) { int h = Math.Min(9, (int)Math.Ceiling(max / 100)); List<string> l = new List<string>(); for (int k = 1; k <= h; k++) l.Add((k > 1 ? U[k] + " " : "") + "cent" + (k < h || max > k * 100 || h > 3 ? " " + Opt(n99) : "")); return r.Add(p + "100a" + h * 100, Any(l)); }
        static List<string> Tens10() { List<string> l = new List<string>(); for (int n = 10; n < 100; n += 10) l.AddRange(Ways(n)); return l; }
        static string Say(Word w) { List<string> l = new List<string>(); foreach (string s in w.Say) { string x = Xml(SpellAll(s)); if (w.Article == "l'") { if (s != w.Name) { l.Add(Opt("le") + " " + x); continue; } l.Add("l'" + x); l.Add(x); } else l.Add(Opt(s == w.Name || s == "largeur" ? w.Article : "le") + " " + x); } return Any(l); }

        // hz de kHz possibles dans une bande : « deux cent trente », « deux trente », « zéro soixante-quatorze », « zéro sept quatre »
        static string Khz(Rules r, int lo, int hi)
        {
            string n99 = r.Add("n1a99", Any(Range2(1, 99))), n9 = r.Add("n0a9", Any(Range2(0, 9))), n10 = r.Add("n10a99", Any(Range2(10, 99))); List<string> l = new List<string>();
            for (int h = lo / 100; h <= hi / 100; h++) { if (h == 0) { l.Add("zéro " + n99); l.Add("zéro zéro " + n9); l.Add("zéro " + n9 + " " + n9); continue; } l.Add((h > 1 ? U[h] + " " : "") + "cent " + Opt(n99)); l.Add(U[h] + " " + Any(new string[] { n10, n9 + " " + n9 })); }
            return r.Add("k" + lo + "a" + hi, Any(l) + Opt(Any("virgule|point") + " " + Opt("zéro") + " " + n99));
        }
        void Freqs(Rules r, List<string> top)
        {
            string go = Opt(Any("fréquence|la fréquence|va sur|aller sur|passe sur|mets la fréquence à")), sep = Any("mégahertz|virgule|point"), all = Khz(r, 0, 999), n99 = r.Add("n1a99", Any(Range2(1, 99))); List<string> ham = new List<string>(), mhz = new List<string>(); HashSet<int> had = new HashSet<int>();
            // dans une bande amateur : MHz et kHz se suivent, sans mot entre les deux ; seuls les kHz de la bande sont attendus
            foreach (Range b in Bands) if (HasBand(b) && b.Hi < 1000000) for (int m = b.Lo / 1000; m <= (b.Hi - 1) / 1000; m++) { had.Add(m); ham.Add(Any(Ways0(m)) + " " + Opt(sep) + " " + Khz(r, m == b.Lo / 1000 ? b.Lo % 1000 : 0, m == b.Hi / 1000 ? Math.Min(999, b.Hi % 1000) : 999)); }
            // ailleurs : « mégahertz » ou « virgule » obligatoire
            int top1 = (int)Math.Min(Def != null ? Def.MaxFreq / 1000000 : 30, 60); for (int m = 1; m <= top1; m++) mhz.AddRange(Ways0(m)); if (Def != null && Def.MaxFreq > 70000000) { mhz.AddRange(Ways0(70)); if (Def.MaxFreq > 100000000) foreach (int m in new int[] { 144, 145, 146, 430, 431, 432, 433, 434, 435, 436, 437, 438, 439, 440 }) mhz.AddRange(Ways0(m)); }
            string any = r.Add("mhz", Any(mhz)); if (ham.Count > 0) top.Add(r.Add("amateur", go + " " + Any(ham) + " " + Opt(Any("mégahertz|kilohertz"))));
            top.Add(r.Add("frequence", go + " " + any + " " + Any(new string[] { sep + " " + Any(new string[] { all, n99 }) + " " + Opt("mégahertz"), "mégahertz" })));
            top.Add(r.Add("kilohertz", go + " " + Cents(r, 999, "n", n99) + " kilohertz"));
            top.Add(r.Add("decale", Any("monte de|descends de") + " " + Any(new string[] { n99 + " kilohertz", Above0(r, 999, true) + " hertz" })));      // jusqu'à 99 kHz : « cinq » et « cent » se ressemblent trop
        }
        static List<string> Ways0(int n) { return new List<string>(Ways(n)); }

        // les phrases attendues pour ce poste ; langue = celle du moteur (fr-FR, fr-CA…)
        public string Srgs(string lang)
        {
            if (pk != null) return SrgsL(lang); Rules r = new Rules(); List<string> top = new List<string>(), ask = new List<string>(); for (int i = 0; i < Asks.GetLength(0); i++) ask.AddRange(Asks[i, 1].Split('|')); List<string> names = new List<string>(), on = new List<string>(), off = new List<string>();
            foreach (Word w in Words)
            {
                string n = r.Add("m" + Words.IndexOf(w), Say(w)); names.Add(n); Ctl c = w.C;
                if (c.K == Kind.Toggle || (w.On != null && w.Off != null)) { on.Add(n); off.Add(n); top.Add(n + " " + Any(On + "|" + Off)); }
                if (c.K == Kind.Choice) { List<string> v = new List<string>(); foreach (KeyValuePair<string, Item> p in w.Items) if (p.Key != "marche" && p.Key != "arrêt") v.Add(Xml(p.Key)); if (v.Count > 0) top.Add(Opt(Any("mets|passe")) + " " + n + " " + Any(v)); }
                if (c.K != Kind.Knob && c.K != Kind.Slide) continue;
                string num = (w.Lo < 0 ? Opt("moins") + " " : "") + Number(r, Wide(w) ? (w.Lo > w.Hi || Math.Max(-w.Lo, w.Hi) > 999 ? 9999 : 999) : Math.Max(Math.Abs(w.Lo), Math.Abs(w.Hi)), Wide(w)), unit = Units(w); num = r.Add("v" + Words.IndexOf(w), unit == "hertz" ? Any(new string[] { num + " " + Opt("hertz"), r.Add("n1a9", Any(Range2(1, 9))) + " kilohertz" }) : num + (unit.Length > 0 ? " " + Opt(Any(unit)) : ""));
                top.Add(Opt(Any(Put)) + " " + n + " " + Opt("à") + " " + num); top.Add(Any(Up + "|" + Down) + " " + n + " " + Opt(Any("de|à") + " " + num));
            }
            top.Add(Opt(Any(Show)) + " " + Any(new string[] { r.Add("lectures", Any(ask.ConvertAll<string>(Xml))), names.Count > 0 ? r.Add("noms", Any(names)) : "signal" }));
            if (on.Count > 0) { top.Add(Any(TurnOn) + " " + r.Add("marche", Any(on))); top.Add(Any(TurnOff) + " " + r.Add("arret", Any(off))); }
            if (Def != null)
            {
                Freqs(r, top); List<string> bare = new List<string>(), full = new List<string>(); foreach (string[] m in modes) { full.Add(Xml(m[1])); if (Array.IndexOf(new string[] { "usb", "lsb", "cw", "am", "fm", "rtty" }, m[0]) >= 0) bare.Add(Xml(m[1])); }
                if (full.Count > 0) top.Add(r.Add("mode", Any(new string[] { Any("mode|passe en|passe en mode|mets le mode") + " " + Any(full), bare.Count > 0 ? Any(bare) : "mode" })));
                List<string> bn = new List<string>(); foreach (Range b in Bands) if (HasBand(b)) bn.Add(SpellAll(b.Name)); if (bn.Count > 0) top.Add(r.Add("bande", Opt(Any("bande des|bande|passe sur|passe sur les|passe sur la bande des|va sur|va sur les|va sur la bande des|aller sur|aller sur les|aller sur la bande des|les")) + " " + Any(bn)));
                if (vfos) top.Add(Opt(Any("passe sur le|va sur le|aller sur le|mets le|le")) + " V F O " + Any("A|B"));
            }
            if (spots.Count > 0) top.Add(r.Add("aller", Any(GoTo) + " " + SpotNames("le|la|les", true))); string alone = Alone(); if (alone.Length > 0) top.Add(r.Add("ici", alone));
            List<string> talk = new List<string>(); for (int i = 0; i < Talks.GetLength(0); i++) talk.AddRange(Talks[i, 1].Split('|')); top.Add(r.Add("dire", Any(talk)));
            return Head(lang) + "<rule id=\"ordre\" scope=\"public\">" + Any(top) + "</rule>\n" + r + "</grammar>\n";
        }
        static string Head(string lang) { return "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<grammar version=\"1.0\" xml:lang=\"" + lang + "\" root=\"ordre\" mode=\"voice\" xmlns=\"http://www.w3.org/2001/06/grammar\">\n"; }
        static string Units(Word w) { if (w.Name == "puissance") return "watts|pour cent"; if (Wide(w)) return "hertz"; if (w.Unit.Length == 0) return w.Lo >= 0 ? "pour cent" : ""; return w.Unit == "hertz" || w.Unit == "pour cent" ? w.Unit : w.Unit + "|pour cent"; }

        // ------------------------------------------------------------ texte reconnu -> mots simples : minuscules sans accent, articles retirés, lettres isolées recollées (« U S B » = « usb »), « à » gardé à part (« @ »)
        static readonly HashSet<string> Small = new HashSet<string>("le,la,les,l,du,de,des,d,en".Split(','));
        public static string Plain(string s)
        {
            s = Regex.Replace((s ?? "").ToLowerInvariant().Replace('’', '\'').Replace("œ", "oe"), @"\b[ld]'", ""); StringBuilder b = new StringBuilder();
            foreach (string w in s.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) { if (w == "à") { b.Append(" @ "); continue; } foreach (char c in w.Normalize(NormalizationForm.FormD)) if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) b.Append(char.IsLetterOrDigit(c) ? c : ' '); b.Append(' '); }
            StringBuilder r = new StringBuilder(); bool prev = false; foreach (string m in b.ToString().Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) { if (Small.Contains(m)) { prev = false; continue; } bool one = m.Length == 1 && char.IsLetter(m[0]); if (r.Length > 0 && !(prev && one)) r.Append(' '); r.Append(m); prev = one; }
            return r.ToString();
        }
        static bool Starts(string t, string head, out string rest) { rest = t; if (head.Length == 0 || !t.StartsWith(head, StringComparison.Ordinal) || (t.Length > head.Length && t[head.Length] != ' ')) return false; rest = t.Substring(head.Length).Trim(); return true; }
        // mots des listes ci-dessus, simplifiés une seule fois
        static readonly Dictionary<string, string[]> plain = new Dictionary<string, string[]>(); static string[] Keys(string list) { lock (plain) { string[] k; if (!plain.TryGetValue(list, out k)) plain[list] = k = Array.ConvertAll(list.Split('|'), Plain); return k; } }
        static bool Verb(ref string t, string list) { foreach (string s in Keys(list)) { string r; if (Starts(t, s, out r)) { t = r; return true; } } return false; }
        static bool Is(string t, string list) { return Array.IndexOf(Keys(list), t) >= 0; }
        static List<string> Cut(string t) { return new List<string>(t.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)); }

        // sens d'une phrase ; null = pas un ordre connu de ce poste
        public VoiceOrder Parse(string phrase) { return (pk != null ? ParseL(phrase) : ParseF(phrase)) ?? Lone(phrase); }      // un nom dit seul : les ordres du poste passent d'abord
        VoiceOrder ParseF(string phrase)
        {
            string t = Plain(SpellAll(phrase ?? "")), q; if (t.Length == 0) return null; VoiceOrder o = new VoiceOrder(); o.Do = VoiceOrder.Act.Talk;
            for (int i = 0; i < Reply.GetLength(0); i++) if (Is(t, Reply[i, 1])) { o.What = Reply[i, 0]; return o; } for (int i = 0; i < Talks.GetLength(0); i++) if (Is(t, Talks[i, 1])) { o.What = Talks[i, 0]; return o; }
            q = t; if (Verb(ref q, GoTo) && Going(o, q) != null) return o;
            // verbe du début
            bool show = Verb(ref t, Show + "|quel est"), up = !show && Verb(ref t, Up), down = !show && !up && Verb(ref t, Down), on = !show && !up && !down && Verb(ref t, TurnOn), off = !show && !up && !down && !on && Verb(ref t, TurnOff), put = !show && !up && !down && !on && !off && Verb(ref t, "passe sur|va sur|aller sur|passe|" + Put); if (t.Length == 0) return null;
            bool plain = !up && !down && !on && !off;
            // lecture simple
            if (plain && !put) for (int i = 0; i < Asks.GetLength(0); i++) if (Is(t, Asks[i, 1])) { o.Do = VoiceOrder.Act.Read; o.What = Asks[i, 0]; return o; }
            if (Def == null) return Named(t) != null ? Reading(o) : null;
            // VFO, bande
            if (plain && !show && vfos && (t == "vfoa" || t == "vfob")) { o.Do = VoiceOrder.Act.Vfo; o.What = t == "vfoa" ? "A" : "B"; return o; }
            if (plain && !show && (t.EndsWith(" metres") || t.EndsWith(" metre"))) { List<string> m = Cut(t); if (m[0] == "bande") m.RemoveAt(0); int n = m.Count > 1 ? Number(m, 0, m.Count - 1) : -1; foreach (Range b in Bands) if (b.Name == n + " mètres" && HasBand(b)) { o.Do = VoiceOrder.Act.Band; o.What = b.Name; return o; } return null; }
            if (plain && !show && t.EndsWith(" centimetres")) { List<string> m = Cut(t); if (m[0] == "bande") m.RemoveAt(0); int n = m.Count > 1 ? Number(m, 0, m.Count - 1) : -1; foreach (Range b in Bands) if (b.Name == n + " centimètres" && HasBand(b)) { o.Do = VoiceOrder.Act.Band; o.What = b.Name; return o; } return null; }
            // mode : « mode U S B », « passe en C W », « U S B »
            if (plain && !show) { string md0; if (!Starts(t, "mode", out md0)) md0 = t; foreach (string[] m in modes) if (md0 == Keys(m[1])[0]) { o.Do = VoiceOrder.Act.Mode; o.What = m[0]; return o; } }
            // déplacement : « monte de cinq kilohertz »
            if (up || down) { List<string> m = Cut(t); string u = m[m.Count - 1]; if (u == "kilohertz" || u == "hertz") { int n = Number(m, 0, m.Count - 1); if (n > 0) { o.Do = VoiceOrder.Act.Shift; o.Hz = (up ? 1 : -1) * n * (u == "hertz" ? 1L : 1000L); return o; } } }
            // réglage du poste, le nom le plus long d'abord : « niveau du réducteur de bruit » avant « réducteur de bruit »
            Word w = null; int len = 0; q = ""; foreach (Word x in Words) foreach (string k in x.Keys) { string r; if (k.Length > len && Starts(t, k, out r)) { w = x; len = k.Length; q = r; } }
            if (w != null) { VoiceOrder a = Setting(o, w, q, show, up, down, on, off, put); if (a != null) return a; }
            // fréquence
            if (!plain || show) return null; string f; if (!Starts(t, "frequence", out f)) f = t; if (f.StartsWith("@ ")) f = f.Substring(2); bool dt; long hz = Hertz(Cut(f), out dt); if (hz < 100000) return null; o.Do = VoiceOrder.Act.Freq; o.Hz = hz; o.Doubt = dt; return o;
        }
        static string Named(string t) { for (int i = 0; i < Known.GetLength(0); i++) if (t == Keys(SpellAll(Known[i, 0]))[0]) return Known[i, 0]; return null; }
        static VoiceOrder Reading(VoiceOrder o) { o.Do = VoiceOrder.Act.Read; return o; }
        VoiceOrder Setting(VoiceOrder o, Word w, string q, bool show, bool up, bool down, bool on, bool off, bool put)
        {
            o.W = w; bool knob = w.C.K == Kind.Knob || w.C.K == Kind.Slide;
            if (q.Length == 0)
            {
                if (up || down) { if (!knob) return null; o.Do = VoiceOrder.Act.Vary; o.Value = up ? 1 : -1; o.Bare = true; return o; }
                if (on || off || (put && !knob)) return Turn(o, w, !off); if (put) return null; o.Do = VoiceOrder.Act.Read; return o;
            }
            if (show || on || off) return null; bool to = q.StartsWith("@ "); string v = to ? q.Substring(2) : q;
            if (!knob)
            {
                if (up || down) return null; foreach (KeyValuePair<string, Item> p in w.Items) if (Keys(p.Key)[0] == v || Keys(p.Key)[0] == q) { o.Do = VoiceOrder.Act.Choose; o.It = p.Value; return o; }
                return Is(q, On) || v == "marche" ? Turn(o, w, true) : v == "arret" ? Turn(o, w, false) : null;
            }
            List<string> m = Cut(v); string unit = ""; int z = m.Count;
            if (z > 2 && m[z - 2] == "pour" && m[z - 1] == "cent") { unit = "pour cent"; z -= 2; } else if (z > 3 && m[z - 1] == "minute") { unit = "mots par minute"; z -= 3; } else if (z > 1) { switch (m[z - 1]) { case "watts": case "watt": unit = "watts"; z--; break; case "hertz": case "kilohertz": case "millisecondes": unit = m[z - 1]; z--; break; case "decibels": unit = "décibels"; z--; break; } }
            int s = z > 1 && m[0] == "moins" ? 1 : 0, n = Number(m, s, z); if (n < 0) return null; o.Unit = unit; o.Value = s == 1 ? -n : n; if ((up || down) && !to) { o.Do = VoiceOrder.Act.Vary; if (down) o.Value = -o.Value; } else o.Do = VoiceOrder.Act.Set; return o;
        }
        static VoiceOrder Turn(VoiceOrder o, Word w, bool on)
        {
            if (w.C.K == Kind.Toggle) { o.Do = VoiceOrder.Act.Switch; o.Value = on ? 1 : 0; return o; } o.It = on ? w.On : w.Off; if (o.It == null || w.Off == null) return null; o.Do = VoiceOrder.Act.Choose; return o;
        }

        // ------------------------------------------------------------ nombres dits
        static readonly Dictionary<string, int> Small20 = Dict20(), Tens = DictTens();
        static Dictionary<string, int> Dict20() { Dictionary<string, int> d = new Dictionary<string, int>(); for (int i = 0; i <= 16; i++) d[Plain(U[i])] = i; d["une"] = 1; return d; }
        static Dictionary<string, int> DictTens() { Dictionary<string, int> d = new Dictionary<string, int>(); d["vingt"] = 20; d["vingts"] = 20; d["trente"] = 30; d["quarante"] = 40; d["cinquante"] = 50; d["soixante"] = 60; d["septante"] = 70; d["huitante"] = 80; d["octante"] = 80; d["nonante"] = 90; return d; }
        // les mots a à z (exclu) forment-ils exactement un nombre ? Rend -1 si non
        static int Number(List<string> m, int a, int z)
        {
            if (z <= a) return -1; int v; if (z - a == 1 && m[a].Length < 6 && int.TryParse(m[a], out v)) return v;
            for (int i = a; i < z; i++) if (m[i] == "mille") { int g = i == a ? 1 : Number(m, a, i), r = i + 1 == z ? 0 : Number(m, i + 1, z); return g < 1 || g > 999 || r < 0 || r > 999 || (i + 1 < z && r == 0) ? -1 : g * 1000 + r; }
            for (int i = a; i < z; i++) if (m[i] == "cent" || m[i] == "cents") { int g = i == a ? 1 : Below100(m, a, i), r = i + 1 == z ? 0 : Below100(m, i + 1, z); return g < 1 || g > 9 || r < 0 || (i + 1 < z && r == 0) ? -1 : g * 100 + r; }
            return Below100(m, a, z);
        }
        static int Below100(List<string> m, int a, int z)
        {
            int n = z - a, v, w; if (n < 1) return -1; if (n == 1) return Small20.TryGetValue(m[a], out v) || Tens.TryGetValue(m[a], out v) ? v : -1;
            if (m[a] == "dix") return n == 2 && Small20.TryGetValue(m[a + 1], out v) && v >= 7 && v <= 9 ? 10 + v : -1;
            if (m[a] == "quatre" && m[a + 1].StartsWith("vingt")) { if (n == 2) return 80; int s = m[a + 2] == "et" ? a + 3 : a + 2; w = Below100(m, s, z); return w > 0 && w < 20 ? 80 + w : -1; }
            if (!Tens.TryGetValue(m[a], out v)) return -1; int d = m[a + 1] == "et" ? a + 2 : a + 1; w = Below100(m, d, z); return w > 0 && (w < 10 || (v == 60 && w < 20)) ? v + w : -1;
        }

        // ------------------------------------------------------------ fréquence dite, en hertz
        // une lecture possible des kHz : les chiffres, et en combien de nombres les mots ont été coupés. La moins coupée est la bonne : « soixante-quatorze » = 74, pas 60 puis 14
        class Way { public string C; public double Hz; public int N; }
        // suites de un à trois chiffres que ces mots peuvent dire : « deux quatre-vingt-cinq » = 285, « zéro quatre-vingt-dix » = 090
        int Num(List<string> m, int a, int z) { return pk == null ? Number(m, a, z) : pk.Num(m, a, z); }      // dans la langue des ordres
        List<Way> Digits(List<string> m, int a, int z) { List<Way> r = new List<Way>(); Digits(m, a, z, "", 0, r); return r; }
        void Digits(List<string> m, int a, int z, string head, int n, List<Way> r)
        {
            if (a == z) { if (head.Length > 0) { Way l = new Way(); l.C = head; l.N = n; r.Add(l); } return; }
            for (int e = a + 1; e <= z; e++) { int v = Num(m, a, e); if (v >= 0 && (head + v).Length <= 3) Digits(m, e, z, head + v, n + 1, r); }
        }
        bool Ham(double hz) { if ((hz >= 135700 && hz <= 137800) || (hz >= 472000 && hz <= 479000)) return true; foreach (Range b in Bands) if (hz >= Lo(b) * 1000.0 && hz <= Hi(b) * 1000.0) return true; return false; }
        static bool Sep(string s) { return s == "megahertz" || s == "virgule" || s == "point"; }
        // fin de la fréquence en kHz : trois chiffres = kHz, deux chiffres = kHz (« sept mégahertz quatre-vingt-dix »), un seul = centaines (« trois virgule sept »)
        static double Kilo(string c, bool comma) { double v = double.Parse(c, CultureInfo.InvariantCulture); return comma ? v * 1000 / Math.Pow(10, c.Length) : c.Length == 1 ? v * 100 : v; }
        long Hertz(List<string> m, out bool doubt)
        {
            doubt = false; if (m.Count > 0 && m[m.Count - 1] == "kilohertz") { int k = Num(m, 0, m.Count - 1); if (k > 0) return k * 1000L; m.RemoveAt(m.Count - 1); }
            int s1 = m.FindIndex(Sep), s2 = s1 < 0 ? -1 : m.FindIndex(s1 + 1, Sep); List<Way> all = new List<Way>();
            if (s1 > 0 && s1 == m.Count - 1) { if (m[s1] != "megahertz") return 0; m.RemoveAt(s1); int n = Num(m, 0, m.Count); if (n > 0) return n * 1000000L; s1 = -1; }      // « quatorze mégahertz »
            if (s2 == m.Count - 1 && s2 > 0) { m.RemoveAt(s2); s2 = -1; }
            if (s1 > 0)
            {
                int g = Mega(m, 0, s1), end = s2 > 0 ? s2 : m.Count; if (g > 0) foreach (Way l in Digits(m, s1 + 1, end)) { l.Hz = g * 1e6 + Kilo(l.C, m[s1] != "megahertz") * 1e3 + Fraction(m, s2); all.Add(l); }
                if (all.Count == 0) Split(m, s1, all, Fraction(m, s1));      // « quatorze deux cent trente virgule cinq » : la virgule est celle des kHz
            }
            else { Split(m, m.Count, all, 0); if (pk != null) { foreach (Way l in all) if (l.C.Length < 3) l.N += 2; if (pk.Code == "en") Pair(m, all); } }      // « fifty one fifty » : 50 et 150, pas 51 et 50
            List<Way> good = all.FindAll(delegate(Way l) { return Ham(l.Hz) && (Def == null || l.Hz <= Def.MaxFreq); }); if (good.Count == 0) good = all; if (good.Count == 0) return 0;      // dans une bande amateur d'abord
            int min = int.MaxValue; foreach (Way l in good) min = Math.Min(min, l.N); good.RemoveAll(delegate(Way l) { return l.N > min; }); foreach (Way l in good) if (l.Hz != good[0].Hz) doubt = true; return (long)Math.Round(good[0].Hz);
        }
        // après la virgule des kHz : « virgule cinq » = 500 Hz
        double Fraction(List<string> m, int s) { if (s < 0) return 0; List<Way> c = Digits(m, s + 1, m.Count); return c.Count == 0 ? 0 : double.Parse(c[0].C, CultureInfo.InvariantCulture) * 1000 / Math.Pow(10, c[0].C.Length); }
        // sans mot entre MHz et kHz : tous les partages possibles
        void Split(List<string> m, int z, List<Way> r, double plus) { for (int k = z - 1; k > 0; k--) { int g = Mega(m, 0, k); if (g > 0) foreach (Way l in Digits(m, k, z)) { l.Hz = g * 1e6 + Kilo(l.C, false) * 1e3 + plus; r.Add(l); } } }

        // ------------------------------------------------------------ liste des phrases, pour l'opérateur (Paramètres > Ordres parlés)
        public string Guide()
        {
            if (pk != null) return GuideL(); StringBuilder b = new StringBuilder(); Action<string, string> line = delegate(string h, string t) { b.Append(h + "\r\n    " + t + "\r\n\r\n"); }; List<string> sw = new List<string>(), ch = new List<string>(), kn = new List<string>(), nm = new List<string>();
            foreach (Word w in Words)
            {
                string alt = w.Say.Count > 1 ? " (ou " + string.Join(", ", w.Say.GetRange(1, w.Say.Count - 1).ToArray()) + ")" : ""; nm.Add(w.Name); if (w.C.K == Kind.Toggle) { sw.Add(w.Name + alt); continue; }
                if (w.C.K == Kind.Choice) { List<string> v = new List<string>(); foreach (Item it in w.C.AllItems) { string s = VoiceText.Choice(w.C, it); if (!string.IsNullOrEmpty(s) && !v.Contains(s)) v.Add(s); } ch.Add(w.Name + alt + " : " + string.Join(", ", v.ToArray())); continue; }
                kn.Add(w.Name + alt + (w.Lo <= w.Hi ? " : de " + w.Lo.ToString("0.#") + " à " + w.Hi.ToString("0.#") + (w.Unit.Length > 0 ? " " + w.Unit : "") : ""));
            }
            line("Demander", "Dites seulement le nom : fréquence, mode, bande, V F O, R O S, signal, heure, état complet, ou le nom d'un réglage ci-dessous.\r\n    « Puissance ? », « Donne-moi le signal », « Réducteur de bruit ? »");
            Action go = delegate { if (spots.Count > 0) line("Aller à une touche ou à une fenêtre", "« Aller sur puissance », « Aller sur le journal ». La touche est choisie : + et − la règlent. Une fenêtre s'ouvre. Dans le journal et les autres fenêtres, leurs propres touches aussi, et leur nom seul suffit : « Supprimer », « Ajouter ».\r\n    " + string.Join(", ", SpotList.ToArray())); }; if (Def == null) { go(); line("Le poste", "Connectez un poste : la liste montrera ses réglages."); return b.ToString(); }
            line("Fréquence", "« 14 230 », « 14 mégahertz 230 », « 7 zéro 90 », « 21 virgule 285 », « monte de 5 kilohertz », « descends de 500 hertz »\r\n    Hors des bandes amateur, dites « mégahertz » ou « virgule » : « 9 mégahertz 420 »."); List<string> bn = new List<string>(); foreach (Range x in Bands) if (HasBand(x)) bn.Add(x.Name); line("Bande", "« Bande des 40 mètres », « Passe sur 20 mètres » : " + string.Join(", ", bn.ToArray()));
            List<string> mn = new List<string>(); foreach (string[] m in modes) mn.Add(m[1]); if (mn.Count > 0) line("Mode", "« Mode U S B », « Passe en C W » : " + string.Join(", ", mn.ToArray())); if (vfos) line("VFO", "« V F O A », « V F O B »");
            if (sw.Count > 0) line("Marche, arrêt", "« Compresseur marche », « Coupe le compresseur » :\r\n    " + string.Join("\r\n    ", sw.ToArray())); if (ch.Count > 0) line("Choix", "« A G C lent » :\r\n    " + string.Join("\r\n    ", ch.ToArray()));
            if (kn.Count > 0) line("Valeurs", "« Puissance 50 watts », « Volume 40 », « Augmente le volume », « Baisse la puissance de 10 » :\r\n    " + string.Join("\r\n    ", kn.ToArray())); go(); line("Et aussi", "« Annule » (remet la valeur d'avant), « Répète », « Silence », « Aide »"); return b.ToString();
        }
    }
}
