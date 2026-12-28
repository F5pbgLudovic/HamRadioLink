using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace HamRadioLink
{
    // Ordres parlés dans une autre langue que le français (2.40). Les réglages, leurs valeurs et leurs limites sont ceux de VoiceOrders ; seuls les mots changent.
    // Le nom d'un réglage et les valeurs d'un choix sont ceux que la voix dit dans cette langue (VoiceLang) ; les tournures et les nombres viennent de VoicePack. L'ordre compris est le même objet : la suite du programme ne voit pas la langue.
    public partial class VoiceOrders
    {
        public static readonly string[] Langs = { "fr", "en", "de", "es", "it", "pt" };      // celles que Windows sait écouter
        public static bool Speaks(string code) { return Array.IndexOf(Langs, code) >= 0; }
        readonly VoicePack pk;      // null = français
        public string Code { get { return pk == null ? "fr" : pk.Code; } }

        // noms, valeurs et modes du poste dans la langue des ordres
        void Rename()
        {
            Dictionary<string, string> also = new Dictionary<string, string>(); foreach (string p in pk.Also.Split(';')) { int i = p.IndexOf('='); also[p.Substring(0, i)] = p.Substring(i + 1); }
            foreach (Word w in Words) { w.Say.Clear(); w.Say.Add(VoiceLang.To(pk.Code, w.Name)); } HashSet<string> had = new HashSet<string>(); foreach (Word w in Words) had.Add(pk.Fold(pk.SpellAll(w.Say[0])));
            string s; foreach (Word w in Words) if (also.TryGetValue(w.Name, out s)) foreach (string x in s.Split('|')) if (had.Add(pk.Fold(pk.SpellAll(x)))) w.Say.Add(x);      // autre nom : seulement s'il ne désigne pas déjà un réglage de ce poste
            foreach (Word w in Words) foreach (string x in w.Say) w.Keys.Add(pk.Fold(pk.SpellAll(x)));
            had.Clear(); bool data = Words.Exists(delegate(Word x) { return x.Name == "mode data"; });
            for (int i = 0; i < Modes.GetLength(0); i++) if (Modes[i, 0] == "blu" ? ModeItem("usb") != null && ModeItem("lsb") != null : ModeItem(Modes[i, 0]) != null || (Modes[i, 0] == "data" && data)) foreach (string x in pk.Modes[i].Split('|')) if (had.Add(pk.Fold(x))) modes.Add(new string[] { Modes[i, 0], x });
            if (md != null) foreach (Item it in md.AllItems) { if (string.IsNullOrEmpty(it.Label)) continue; string x = pk.SpellAll(VoiceLang.To(pk.Code, VoiceText.Speak(it.Label))); if (had.Add(pk.Fold(x))) modes.Add(new string[] { it.Label, x }); }
        }
        // valeur d'un choix : « rapide » -> « fast » ; « 10 décibels » -> « ten decibels », et « ten » seul
        void AddOther(Word w, string fr, Item it)
        {
            if (fr.Length == 0 || fr == "marche" || fr == "arrêt") return; List<string> l = new List<string>(); l.Add(pk.SpellAll(VoiceLang.To(pk.Code, fr))); Match m = Regex.Match(fr, "^(.+) (décibels|hertz)$"); if (m.Success) l.Add(pk.SpellAll(VoiceLang.To(pk.Code, m.Groups[1].Value))); string n = VoiceLang.To(pk.Code, w.Name), all = VoiceLang.To(pk.Code, w.Name + " " + fr); if (all.StartsWith(n + " ", StringComparison.Ordinal)) l.Add(pk.SpellAll(all.Substring(n.Length + 1)));      // et accordée avec le nom : « largura larga »
            foreach (string s in l) { string k = pk.Fold(s); if (!w.Other.Exists(delegate(KeyValuePair<string, Item> p) { return pk.Fold(p.Key) == k; })) w.Other.Add(new KeyValuePair<string, Item>(s, it)); }
        }
        int Lo(Range b) { return pk == null || !pk.Wide ? b.Lo : b.Lo == 1810 ? 1800 : b.Lo == 5351 ? 5330 : b.Lo == 430000 ? 420000 : b.Lo; }      // Amérique : 160, 80, 60, 40, 6 et 2 mètres, 70 centimètres plus larges
        int Hi(Range b) { return pk == null || !pk.Wide ? b.Hi : b.Hi == 3800 ? 4000 : b.Hi == 5367 ? 5410 : b.Hi == 7200 ? 7300 : b.Hi == 52000 ? 54000 : b.Hi == 146000 ? 148000 : b.Hi == 440000 ? 450000 : b.Hi; }

        // ------------------------------------------------------------ grammaire
        // « turn * off » et un nom -> les phrases possibles
        static string Star(string list, string inner) { return Any(Array.ConvertAll(Xml(list).Split('|'), delegate(string p) { return p.Replace("*", inner); })); }
        static string Heads(string list) { List<string> l = new List<string>(); foreach (string p in Xml(list).Split('|')) if (p.EndsWith(" *")) l.Add(p.Substring(0, p.Length - 2)); return Any(l); }      // seulement les mots placés devant
        List<string> Lows(int a, int z, int step) { List<string> l = new List<string>(); for (int n = a; n <= z; n += step) l.AddRange(pk.Low(n)); return l; }
        string Link(string more) { return pk.And.Length > 0 ? Opt(pk.And) + " " + more : more; }
        string NumberL(Rules r, double max, bool tens) { return Any(new string[] { pk.Low(0)[0], Above0L(r, max, tens) }); }
        string Above0L(Rules r, double max, bool tens)
        {
            string p = tens ? "d" : "n", n99 = tens ? r.Add("d10a90", Any(Lows(10, 90, 10))) : r.Add("n1a99", Any(Lows(1, 99, 1))); List<string> l = new List<string>(); if (max > 0 && max <= 999) return Any(new string[] { n99, CentsL(r, max, p, n99) });
            if (max > 999)
            {
                string below = r.Add(p + "999", Any(new string[] { n99, CentsL(r, 999, p, n99) })); l.Add(below); l.Add(Any(pk.OneThousand) + " " + Opt(Link(below))); l.Add(r.Add("n2a9", Any(Lows(2, 9, 1))) + " " + pk.Thousands + " " + Opt(Link(below)));
                if (pk.Code == "en") { List<string> h = new List<string>(); for (int n = 11; n < 100; n++) if (n % 10 != 0) h.Add(pk.Low(n)[0]); l.Add(r.Add("n11a99", Any(h)) + " hundred " + Opt(n99)); } return r.Add(p + "9999", Any(l));      // « twenty four hundred »
            }
            return n99;
        }
        string CentsL(Rules r, double max, string p, string n99)
        {
            List<string> l = new List<string>(); int top = Math.Min(9, (int)Math.Ceiling(max / 100));
            for (int k = 1; k <= top; k++) { bool more = k < top || max > k * 100 || top > 3; if (pk.Hundreds(k, true) == pk.Hundreds(k, false)) l.Add(Any(pk.Hundreds(k, true)) + (more ? " " + Opt(Link(n99)) : "")); else { l.Add(pk.Hundreds(k, true)); if (more) l.Add(pk.Hundreds(k, false) + " " + Link(n99)); } }
            return r.Add(p + "100a" + top * 100, Any(l));
        }
        string NameL(Word w)
        {
            List<string> l = new List<string>(); foreach (string s in w.Say) { string x = Xml(pk.SpellAll(s)); l.Add(Opt(Any(pk.Article)) + " " + x); if (pk.Code == "it" && "aeiouAEIOU".IndexOf(x[0]) >= 0) l.Add("l'" + x); } return Any(l);
        }
        // kHz possibles dans une bande : « two hundred thirty », « two thirty », « oh seventy four », « zero seven four »
        string KhzL(Rules r, int lo, int hi)
        {
            string n99 = r.Add("n1a99", Any(Lows(1, 99, 1))), n9 = r.Add("n0a9", Any(Lows(0, 9, 1))), n10 = r.Add("n10a99", Any(Lows(10, 99, 1))), zero = Any(pk.Low(0)), all; List<string> l = new List<string>();
            for (int h = lo / 100; h <= hi / 100; h++)
            {
                if (h == 0) { l.Add(zero + " " + n99); l.Add(zero + " " + zero + " " + n9); l.Add(zero + " " + n9 + " " + n9); continue; }
                all = pk.Hundreds(h, true); if (all == pk.Hundreds(h, false)) l.Add(Any(all) + " " + Opt(Link(n99))); else { l.Add(all); l.Add(pk.Hundreds(h, false) + " " + Link(n99)); } l.Add(Any(pk.Low(h)) + " " + Any(new string[] { n10, n9 + " " + n9 }));
            }
            return r.Add("k" + lo + "a" + hi, Any(l) + Opt(Any(Unit("virgule")) + " " + Opt(zero) + " " + n99));
        }
        string Unit(string fr) { foreach (string p in pk.Units.Split(';')) if (p.StartsWith(fr + "=")) return p.Substring(fr.Length + 1); return fr; }
        void FreqsL(Rules r, List<string> top)
        {
            string go = Opt(Heads(pk.Freq)), sep = Any(Unit("megahertz") + "|" + Unit("virgule")), mega = Any(Unit("megahertz")), kilo = Any(Unit("kilohertz")), all = KhzL(r, 0, 999), n99 = r.Add("n1a99", Any(Lows(1, 99, 1))); List<string> ham = new List<string>(), mhz = new List<string>();
            foreach (Range b in Bands) if (HasBand(b) && b.Hi < 1000000) for (int m = Lo(b) / 1000; m <= (Hi(b) - 1) / 1000; m++) ham.Add(Any(pk.MegaWays(m)) + " " + Opt(sep) + " " + KhzL(r, m == Lo(b) / 1000 ? Lo(b) % 1000 : 0, m == Hi(b) / 1000 ? Math.Min(999, Hi(b) % 1000) : 999));
            // anglais : les kHz en deux nombres, « thirty eight fifty » = 3850, « seventy two hundred » = 7200
            if (pk.Code == "en") { List<string> l = new List<string>(); foreach (int m in new int[] { 18, 19, 35, 36, 37, 38, 39, 70, 71, 72 }) l.Add(pk.Low(m)[0]); ham.Add(Any(l) + " " + Any(new string[] { r.Add("n10a99", Any(Lows(10, 99, 1))), "oh " + r.Add("n0a9", Any(Lows(0, 9, 1))), "hundred" })); }
            int top1 = (int)Math.Min(Def != null ? Def.MaxFreq / 1000000 : 30, 60); for (int m = 1; m <= top1; m++) mhz.AddRange(pk.MegaWays(m)); if (Def != null && Def.MaxFreq > 70000000) { mhz.AddRange(pk.MegaWays(70)); if (Def.MaxFreq > 100000000) for (int m = 144; m <= 450; m++) if (m <= 148 || m >= 420) mhz.AddRange(pk.MegaWays(m)); }
            string any = r.Add("mhz", Any(mhz)); if (ham.Count > 0) top.Add(r.Add("amateur", go + " " + Any(ham) + " " + Opt(Any(new string[] { mega, kilo }))));
            top.Add(r.Add("frequence", go + " " + any + " " + Any(new string[] { sep + " " + Any(new string[] { all, n99 }) + " " + Opt(mega), mega })));
            top.Add(r.Add("kilohertz", go + " " + CentsL(r, 999, "n", n99) + " " + kilo));
            string by = r.Add("ecart", Any(new string[] { n99 + " " + kilo, Above0L(r, 999, true) + " " + Any(Unit("hertz")) })); top.Add(r.Add("decale", Any(new string[] { Star(pk.Higher, by), Star(pk.Lower, by) })));
        }
        string SrgsL(string lang)
        {
            Rules r = new Rules(); List<string> top = new List<string>(), names = new List<string>(), on = new List<string>(); string to = Opt(Any(pk.To)), link = Any(pk.To + (pk.By.Length > 0 ? "|" + pk.By : ""));
            foreach (Word w in Words)
            {
                string n = r.Add("m" + Words.IndexOf(w), NameL(w)); names.Add(n); Ctl c = w.C;
                if (c.K == Kind.Toggle || (w.On != null && w.Off != null)) { on.Add(n); top.Add(n + " " + Any(pk.On + "|" + pk.Off)); }
                if (c.K == Kind.Choice && w.Other.Count > 0) { List<string> v = new List<string>(); foreach (KeyValuePair<string, Item> p in w.Other) v.Add(Xml(p.Key)); top.Add(Opt(Heads(pk.Put)) + " " + n + " " + to + " " + Any(v)); }
                if (c.K != Kind.Knob && c.K != Kind.Slide) continue;
                bool wide = Wide(w); string num = (w.Lo < 0 ? Opt(pk.Minus) + " " : "") + NumberL(r, wide ? (w.Lo > w.Hi || Math.Max(-w.Lo, w.Hi) > 999 ? 9999 : 999) : Math.Max(Math.Abs(w.Lo), Math.Abs(w.Hi)), wide); List<string> u = new List<string>(); foreach (string x in Units(w).Split('|')) if (x.Length > 0) u.Add(Any(Unit(x == "décibels" ? "decibels" : x)));
                num = r.Add("v" + Words.IndexOf(w), Units(w) == "hertz" ? Any(new string[] { num + " " + Opt(Any(u)), r.Add("n1a9", Any(Lows(1, 9, 1))) + " " + Any(Unit("kilohertz")) }) : num + (u.Count > 0 ? " " + Opt(Any(u)) : ""));
                top.Add(Opt(Heads(pk.Put)) + " " + n + " " + to + " " + num); top.Add(Any(new string[] { Heads(pk.Up), Heads(pk.Down) }) + " " + n + " " + Opt(link + " " + num)); if (pk.Up.Contains("* ") || pk.Down.Contains("* ")) { string tail = Tails(pk.Up + "|" + pk.Down, n); if (tail.Length > 0) top.Add(tail); }
            }
            List<string> ask = new List<string>(); foreach (string s in pk.Asks) ask.AddRange(Xml(s).Split('|')); string what = Any(names.Count > 0 ? new string[] { r.Add("lectures", Any(ask)), r.Add("noms", Any(names)) } : new string[] { r.Add("lectures", Any(ask)) }); top.Add(what); top.Add(Star(pk.Show, what));
            if (on.Count > 0) { string n = r.Add("marche", Any(on)); top.Add(Star(pk.TurnOn, n)); top.Add(Star(pk.TurnOff, n)); }
            if (Def != null)
            {
                FreqsL(r, top); List<string> bare = new List<string>(), full = new List<string>(); foreach (string[] m in modes) { full.Add(Xml(m[1])); if (Array.IndexOf(new string[] { "usb", "lsb", "cw", "am", "fm", "rtty" }, m[0]) >= 0) bare.Add(Xml(m[1])); }
                if (full.Count > 0) { string f = r.Add("modes", Any(full)); top.Add(r.Add("mode", Any(bare.Count > 0 ? new string[] { Star(pk.Mode, f), Any(bare) } : new string[] { Star(pk.Mode, f) }))); }
                List<string> bn = new List<string>(); foreach (Range b in Bands) if (HasBand(b)) { string s = VoiceLang.To(pk.Code, b.Name); int n = int.Parse(b.Name.Split(' ')[0]); if (b.Name.EndsWith("centimètres")) bn.Add(Xml(pk.SpellAll(s))); else foreach (string x in pk.MegaWays(n)) bn.Add(Star(pk.Band, x)); } if (bn.Count > 0) top.Add(r.Add("bande", Opt(Heads(pk.Go)) + " " + Any(bn)));
                if (vfos) top.Add(Opt(Heads(pk.Go)) + " V F O " + Any("A|B"));
            }
            if (spots.Count > 0) top.Add(r.Add("aller", Heads(pk.Place) + " " + SpotNames(pk.Article, pk.Code == "it"))); string alone = Alone(); if (alone.Length > 0) top.Add(r.Add("ici", alone));
            List<string> talk = new List<string>(); foreach (string s in new string[] { pk.Repeat, pk.Quiet, pk.Help, pk.Undo }) talk.AddRange(Xml(s).Split('|')); top.Add(r.Add("dire", Any(talk)));
            return Head(lang) + "<rule id=\"ordre\" scope=\"public\">" + Any(top) + "</rule>\n" + r + "</grammar>\n";
        }
        // tournures dont un mot suit le nom : « turn * up », « * erhöhen »
        static string Tails(string list, string n) { List<string> l = new List<string>(); foreach (string p in Xml(list).Split('|')) if (!p.EndsWith("*")) l.Add(p.Replace("*", n)); return l.Count > 0 ? Any(l) : ""; }
        // réponses attendues après une question
        public static string SrgsReply(string code, string lang) { string yes = Reply[0, 1], no = Reply[1, 1]; if (code != "fr") { VoicePack p = VoicePack.Get(code); yes = p.Yes; no = p.No; } return Head(lang) + "<rule id=\"ordre\" scope=\"public\">" + Any(yes + "|" + no) + "</rule>\n</grammar>\n"; }
        // « oui », « non », dans la langue des ordres
        public static string YesNo(string code, bool yes) { string s = code == "fr" ? Reply[yes ? 0 : 1, 1] : yes ? VoicePack.Get(code).Yes : VoicePack.Get(code).No; return s.Split('|')[0]; }

        // ------------------------------------------------------------ sens d'une phrase ; null = pas un ordre connu de ce poste
        VoiceOrder ParseL(string phrase)
        {
            string t = pk.Fold(pk.SpellAll(phrase ?? "")), q, r; if (t.Length == 0) return null; VoiceOrder o = new VoiceOrder(); o.Do = VoiceOrder.Act.Talk;
            string[] talk = { "oui", pk.Yes, "non", pk.No, "répète", pk.Repeat, "silence", pk.Quiet, "aide", pk.Help, "annule", pk.Undo }; for (int i = 0; i < talk.Length; i += 2) if (pk.Is(t, talk[i + 1])) { o.What = talk[i]; return o; }
            for (int i = 0; i < pk.Asks.Length; i++) if (pk.Is(t, pk.Asks[i])) { o.Do = VoiceOrder.Act.Read; o.What = Asks[i, 0]; return o; } q = t; bool show = pk.Fit(ref q, pk.Show);
            if (show) { for (int i = 0; i < pk.Asks.Length; i++) if (pk.Is(q, pk.Asks[i])) { o.Do = VoiceOrder.Act.Read; o.What = Asks[i, 0]; return o; } Word a = Named(q, out r); return a != null && r.Length == 0 ? SettingL(o, a, r, 0) : null; }
            foreach (string p in pk.Place.Split('|')) { q = t; if (spots.Count > 0 && pk.Fit(ref q, p) && Going(o, q) != null) return o; }
            if (Def == null) { for (int i = 0; i < Known.GetLength(0); i++) if (t == pk.Fold(pk.SpellAll(VoiceLang.To(pk.Code, Known[i, 0])))) { o.Do = VoiceOrder.Act.Read; return o; } return null; }
            // VFO, bande, mode, déplacement
            q = t; pk.Fit(ref q, pk.Go); if (vfos && (q == "vfoa" || q == "vfob")) { o.Do = VoiceOrder.Act.Vfo; o.What = q == "vfoa" ? "A" : "B"; return o; }
            for (int k = 0; k < 2; k++)
            {
                string b = k == 0 ? q : t; if (b.EndsWith(" " + pk.Fold(VoiceLang.To(pk.Code, "centimètres")), StringComparison.Ordinal)) { List<string> c = Cut(b); int n = pk.Num(c, 0, c.Count - 1); foreach (Range x in Bands) if (x.Name == n + " centimètres" && HasBand(x)) { o.Do = VoiceOrder.Act.Band; o.What = x.Name; return o; } }
                if (pk.Fit(ref b, pk.Band)) { List<string> c = Cut(b); int n = pk.Mega(c, 0, c.Count); foreach (Range x in Bands) if (x.Name == n + " mètres" && HasBand(x)) { o.Do = VoiceOrder.Act.Band; o.What = x.Name; return o; } }
            }
            q = t; pk.Fit(ref q, pk.Mode); foreach (string[] m in modes) { string s = pk.Fold(m[1]); if (s == q || s == t) { o.Do = VoiceOrder.Act.Mode; o.What = m[0]; return o; } }
            for (int k = 0; k < 2; k++) { q = t; if (!pk.Fit(ref q, k == 0 ? pk.Higher : pk.Lower)) continue; List<string> m = Cut(q); string u = m[m.Count - 1]; int n = u == "kilohertz" || u == "hertz" ? pk.Num(m, 0, m.Count - 1) : -1; if (n > 0) { o.Do = VoiceOrder.Act.Shift; o.Hz = (k == 0 ? 1 : -1) * n * (u == "hertz" ? 1L : 1000L); return o; } }
            // réglage du poste : le nom d'abord (« compresseur marche »), puis avec chaque verbe
            Word w = Named(t, out r); VoiceOrder v = w != null ? SettingL(o, w, r, 0) : null; if (v != null) return v; string[] verbs = { pk.Put, pk.Up, pk.Down, pk.TurnOn, pk.TurnOff };
            for (int k = 0; k < verbs.Length; k++) foreach (string p in verbs[k].Split('|')) { q = t; if (!pk.Fit(ref q, p) || (w = Named(q, out r)) == null) continue; if ((v = SettingL(o, w, r, k + 1)) != null) return v; }
            // fréquence
            q = t; pk.Fit(ref q, pk.Freq); if (q.StartsWith("@ ")) q = q.Substring(2); bool dt; long hz = Hertz(Cut(q), out dt); if (hz < 100000) return null; o.Do = VoiceOrder.Act.Freq; o.W = null; o.Hz = hz; o.Doubt = dt; return o;
        }
        int Mega(List<string> m, int a, int z) { return pk == null ? Number(m, a, z) : pk.Mega(m, a, z); }
        // anglais : une fréquence en kHz dite en deux nombres, « thirty eight fifty » = 3850 kHz, « eighteen hundred » = 1800 kHz
        void Pair(List<string> m, List<Way> r)
        {
            int n = pk.Num(m, 0, m.Count); if (n < 1800 || n > 7300) { n = -1; for (int k = 1; k < m.Count; k++) { int a = pk.Num(m, 0, k), b = pk.Num(m, k, m.Count); if (a > 17 && a < 73 && b > 9 && b < 100) n = a * 100 + b; if (a > 17 && a < 73 && k == m.Count - 2 && m[k] == "oh" && b < 0) { b = pk.Num(m, k + 1, m.Count); if (b > 0 && b < 10) n = a * 100 + b; } } }
            if (n > 0 && Ham(n * 1000.0)) { Way l = new Way(); l.C = n.ToString(CultureInfo.InvariantCulture); l.N = 1; l.Hz = n * 1000.0; r.Add(l); }
        }
        // réglage dont la phrase commence par le nom, le plus long d'abord ; rest : la suite
        Word Named(string t, out string rest) { Word w = null; int len = 0; rest = ""; foreach (Word x in Words) foreach (string k in x.Keys) { string r; if (k.Length > len && Starts(t, k, out r)) { w = x; len = k.Length; rest = r; } } return w; }
        // verb : 0 aucun, 1 régler, 2 augmenter, 3 baisser, 4 mettre en marche, 5 arrêter
        VoiceOrder SettingL(VoiceOrder o, Word w, string q, int verb)
        {
            o.W = w; bool knob = w.C.K == Kind.Knob || w.C.K == Kind.Slide, vary = verb == 2 || verb == 3;
            if (q.Length == 0) { if (vary) { if (!knob) return null; o.Do = VoiceOrder.Act.Vary; o.Value = verb == 2 ? 1 : -1; o.Bare = true; return o; } if (verb >= 4) return Turn(o, w, verb == 4); if (verb == 1) return null; o.Do = VoiceOrder.Act.Read; return o; }
            if (verb >= 4) return null; bool to = q.StartsWith("@ "); string v = to ? q.Substring(2) : q;
            if (!knob) { if (vary) return null; foreach (KeyValuePair<string, Item> p in w.Other) if (pk.Fold(p.Key) == v) { o.Do = VoiceOrder.Act.Choose; o.It = p.Value; return o; } return pk.Is(v, pk.On) ? Turn(o, w, true) : pk.Is(v, pk.Off) ? Turn(o, w, false) : null; }
            string unit = ""; foreach (string u in new string[] { "pour cent", "mots par minute", "watts", "hertz", "kilohertz", "millisecondes", "decibels" }) if (v.EndsWith(" " + u, StringComparison.Ordinal)) { unit = u == "decibels" ? "décibels" : u; v = v.Substring(0, v.Length - u.Length - 1); break; }
            List<string> m = Cut(v); int s = m.Count > 1 && pk.Is(m[0], pk.Minus) ? 1 : 0, n = pk.Num(m, s, m.Count); if (n < 0) return null; o.Unit = unit; o.Value = s == 1 ? -n : n; if (vary && !to) { o.Do = VoiceOrder.Act.Vary; if (verb == 3) o.Value = -o.Value; } else o.Do = VoiceOrder.Act.Set; return o;
        }

        // ------------------------------------------------------------ liste des phrases, pour l'opérateur
        string GuideL()
        {
            StringBuilder b = new StringBuilder(); string[] g = pk.Guide; Action<string, string> line = delegate(string h, string t) { b.Append(h + "\r\n    " + t + "\r\n\r\n"); }; line(g[0], g[1]); Action go = delegate { if (spots.Count > 0) line(g[19], g[20] + "\r\n    " + string.Join(", ", SpotList.ToArray())); }; if (Def == null) { go(); line(g[2], g[3]); return b.ToString(); } List<string> sw = new List<string>(), ch = new List<string>(), kn = new List<string>();
            foreach (Word w in Words)
            {
                string n = w.Say[0] + (w.Say.Count > 1 ? " (" + g[18] + " " + string.Join(", ", w.Say.GetRange(1, w.Say.Count - 1).ToArray()) + ")" : ""); if (w.C.K == Kind.Toggle) { sw.Add(n); continue; }
                if (w.C.K == Kind.Choice) { List<string> v = new List<string>(); foreach (Item it in w.C.AllItems) { string s = VoiceText.Choice(w.C, it); if (string.IsNullOrEmpty(s)) continue; s = VoiceLang.To(pk.Code, s); if (!v.Contains(s)) v.Add(s); } ch.Add(n + ": " + string.Join(", ", v.ToArray())); continue; }
                kn.Add(n + (w.Lo <= w.Hi ? ": " + VoiceLang.To(pk.Code, "de 1001 à 1002").Replace("1001", w.Lo.ToString("0.#", CultureInfo.InvariantCulture)).Replace("1002", w.Hi.ToString("0.#", CultureInfo.InvariantCulture)) + (w.Unit.Length > 0 ? " " + VoiceLang.To(pk.Code, w.Unit) : "") : ""));
            }
            line(g[4], g[5]); List<string> bn = new List<string>(), mn = new List<string>(); foreach (Range x in Bands) if (HasBand(x)) bn.Add(VoiceLang.To(pk.Code, x.Name)); line(g[6], g[7] + string.Join(", ", bn.ToArray())); foreach (string[] m in modes) mn.Add(m[1]); if (mn.Count > 0) line(g[8], g[9] + string.Join(", ", mn.ToArray())); if (vfos) line("VFO", "V F O A, V F O B");
            if (sw.Count > 0) line(g[10], g[11] + "\r\n    " + string.Join("\r\n    ", sw.ToArray())); if (ch.Count > 0) line(g[12], g[13] + "\r\n    " + string.Join("\r\n    ", ch.ToArray())); if (kn.Count > 0) line(g[14], g[15] + "\r\n    " + string.Join("\r\n    ", kn.ToArray())); go(); line(g[16], g[17]); return b.ToString();
        }
        public static string HelpText(string code) { return VoicePack.Get(code).Say; }
        // essais automatiques
        public static string TestSpell(string code, int n) { return code == "fr" ? Spell(n) : VoicePack.Get(code).Spell(n); }
        public static int TestNumber(string code, string s) { if (code == "fr") return Number(Cut(Plain(s)), 0, Cut(Plain(s)).Count); VoicePack p = VoicePack.Get(code); List<string> m = Cut(p.Fold(s)); return p.Num(m, 0, m.Count); }
    }
}
