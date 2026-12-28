using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Fenêtre « Ajouter » de la vue config : choisir un type d'élément et une commande CAT parmi toutes celles connues du programme
    // (éléments de tous les postes + catalogues des manuels). Le résultat est un Ctl prêt à être placé ; le clic droit permet ensuite de l'ajuster.
    public class AddDialog : Form
    {
        public class Entry
        {
            public string Origin, Name, Set = "", Read = "", Parse = "", Items = "", On = "1", Off = "0", Fmt = "raw", Hint = ""; public int Min, Max = 255, Step = 1; public bool FromCtl, Meter; public Kind Orig = Kind.Action; public string Cond = "", Thr = "", Short = "", Color = "", Src = "", Ref = "", Accent = "", Special = ""; public int Blink; public override string ToString() { return FromCtl ? Name : Name + "   [" + (Set.Length > 0 ? Set : Read) + "]"; }
        }
        public Ctl Result;
        readonly List<Entry> all = new List<Entry>(); readonly List<Entry> shown = new List<Entry>();
        ComboBox cbType, cbFn, cbLook; Label lbFn; bool allMode = true, fnUser; Kind? typeFilter; TextBox tbName, tbFind; ListView lv; Label lbInfo; CheckBox chAdv;
        static readonly string[] TypeNames = { "Bouton (envoie une commande)", "Touche de fonction (allumé / éteint)", "Potentiomètre (réglage)", "Choix (rangée de touches)", "Vu-mètre (barre lue sur le poste)", "Voyant (lu sur le poste)", "Fenêtre VFO (fréquence + mode)", "Grand S-mètre à aiguille (comme le FT-2000)" };
        static readonly string[] TypeShort = { "Bouton", "Touche allumé/éteint", "Potentiomètre", "Choix", "Vu-mètre", "Voyant", "Fenêtre VFO", "S-mètre à aiguille" };
        static readonly Kind[] TypeKinds = { Kind.Action, Kind.Toggle, Kind.Knob, Kind.Choice, Kind.Meter, Kind.Led, Kind.Freq, Kind.Gauge };

        public AddDialog(RadioDef current)
        {
            Text = "Ajouter un élément — " + current.Name; FormBorderStyle = FormBorderStyle.FixedDialog; StartPosition = FormStartPosition.CenterParent; MaximizeBox = false; MinimizeBox = false; ShowInTaskbar = false;
            BackColor = T.Panel; ForeColor = T.Text; Font = new Font("Segoe UI", 9f); ClientSize = new Size(940, 640);
            Lab("1. Choisissez la fonction à ajouter (commandes connues du " + current.Name + ") — tapez un mot pour filtrer :", 12, 10, 700); tbFind = new TextBox(); tbFind.SetBounds(12, 32, 420, 26); Skin(tbFind); Controls.Add(tbFind);
            chAdv = new CheckBox(); chAdv.Text = "Afficher le code CAT (avancé)"; chAdv.SetBounds(450, 34, 260, 24); chAdv.ForeColor = T.Dim; chAdv.CheckedChanged += delegate { Cols(); }; Controls.Add(chAdv);
            lv = new ListView(); lv.View = View.Details; lv.FullRowSelect = true; lv.HideSelection = false; lv.MultiSelect = false; lv.SetBounds(12, 66, 916, 400); lv.BackColor = T.Bg; lv.ForeColor = T.Text; lv.BorderStyle = BorderStyle.FixedSingle; lv.Font = new Font("Segoe UI", 9f);
            lv.Columns.Add("Fonction", 420); lv.Columns.Add("Type proposé", 170); lv.Columns.Add("Origine", 290); lv.Columns.Add("Envoi", 0); lv.Columns.Add("Lecture", 0); Controls.Add(lv);
            lbInfo = Lab("", 12, 474, 916); lbInfo.ForeColor = T.Dim; lbInfo.Height = 40;
            Lab("2. Nom affiché sur la face", 12, 522, 300); tbName = new TextBox(); tbName.SetBounds(12, 544, 300, 26); Skin(tbName); Controls.Add(tbName);
            Lab("3. Type d'élément (filtre la liste, puis types possibles)", 330, 522, 300); cbType = new HandCombo(); cbType.DropDownStyle = ComboBoxStyle.DropDownList; cbType.SetBounds(330, 544, 300, 26); Skin(cbType); Controls.Add(cbType); AllTypes();
            lbFn = Lab("4. Fonction du vu-mètre", 640, 522, 290); cbFn = new HandCombo(); cbFn.DropDownStyle = ComboBoxStyle.DropDownList; cbFn.Items.AddRange(MeterFn.Names); cbFn.SelectedIndex = 0; cbFn.SetBounds(640, 544, 288, 26); Skin(cbFn); Controls.Add(cbFn); lbFn.Visible = cbFn.Visible = false; cbFn.SelectionChangeCommitted += delegate { fnUser = true; };
            pnBig = new Panel(); pnBig.SetBounds(640, 544, 290, 52); cbBig = new CheckBox[MeterFn.BigIds.Length];
            for (int i = 0; i < cbBig.Length; i++) { CheckBox k = new CheckBox(); k.Text = MeterFn.BigNames[i]; k.Checked = true; k.ForeColor = T.Text; k.FlatStyle = FlatStyle.Flat; k.SetBounds((i % 3) * 96, (i / 3) * 24, 96, 24); k.Font = new Font("Segoe UI", 8f); pnBig.Controls.Add(k); cbBig[i] = k; }
            Controls.Add(pnBig); pnBig.Visible = false;
            cbLook = new ComboBox(); cbLook.DropDownStyle = ComboBoxStyle.DropDownList; cbLook.Items.AddRange(new string[] { "Affichage : barres (bargraphe)", "Affichage : aiguille" }); cbLook.SelectedIndex = 0; cbLook.AccessibleName = "aspect du vumètre"; cbLook.SetBounds(330, 574, 300, 26); Skin(cbLook); Controls.Add(cbLook); cbLook.Visible = false;
            Button ok = new Button(); ok.Text = "Choisir l'emplacement ›"; ok.SetBounds(668, 598, 170, 30); Skin(ok); ok.Click += delegate { Make(); };
            Button ca = new Button(); ca.Text = "Annuler"; ca.SetBounds(848, 598, 80, 30); Skin(ca); ca.DialogResult = DialogResult.Cancel; CancelButton = ca;
            Controls.Add(ok); Controls.Add(ca);
            Collect(current, all); Fill(); tbFind.TextChanged += delegate { Fill(); };
            lv.SelectedIndexChanged += delegate
            {
                Entry e = Sel(); if (e == null) { if (!allMode) AllTypes(); lbFn.Visible = cbFn.Visible = cbLook.Visible = false; pnBig.Visible = false; Info(); return; }
                if (tbName.Text.Length == 0 || tbName.Tag as string == "auto") { tbName.Text = e.Short.Length > 0 ? e.Short : e.Name; tbName.Tag = "auto"; }
                LoadTypes(e);
                Info();
            };
            tbName.KeyPress += delegate { tbName.Tag = "user"; };
            cbType.SelectionChangeCommitted += delegate { if (allMode) { typeFilter = cbType.SelectedIndex <= 0 ? (Kind?)null : TypeKinds[cbType.SelectedIndex - 1]; Fill(); } else { chosen = SelKind(); FnUi(); Info(); } };
        }
        // aucune fonction choisie : tous les types sont proposés (et filtrent la liste) ; une fonction choisie : seuls les types compatibles restent
        void AllTypes()
        {
            allMode = true; opts.Clear(); cbType.Items.Clear(); cbType.Items.Add("— tous les types —"); foreach (string n in TypeNames) cbType.Items.Add(n);
            cbType.SelectedIndex = typeFilter.HasValue ? 1 + Array.IndexOf(TypeKinds, typeFilter.Value) : 0; cbType.Enabled = true;
        }
        // vu-mètre : choix de la fonction (S, PO, ROS, ALC…) proposé d'après le nom de la commande
        void FnUi()
        {
            Entry e = Sel(); bool show = !allMode && e != null && SelKind() == Kind.Meter; lbFn.Visible = cbFn.Visible = cbLook.Visible = show;
            bool big = !allMode && e != null && e.Special.Length > 0 && e.Special != "bigmeter-sub"; pnBig.Visible = big; if (big) { lbFn.Text = "4. Fonctions du clic gauche (décochez pour en retirer)"; lbFn.Visible = true; } else lbFn.Text = "4. Fonction du vu-mètre";
            if (show && !fnUser) cbFn.SelectedIndex = MeterFn.Index(AddDialog.IsS(e) ? "sm" : MeterFn.Detect(e.Name));
        }
        void Cols() { bool a = chAdv.Checked; lv.Columns[0].Width = a ? 300 : 420; lv.Columns[1].Width = a ? 130 : 170; lv.Columns[2].Width = a ? 130 : 290; lv.Columns[3].Width = a ? 170 : 0; lv.Columns[4].Width = a ? 170 : 0; lv.Font = new Font(a ? "Consolas" : "Segoe UI", 9f); }
        // message en clair pour un débutant : ce qui sera ajouté, et la suite (pose à la souris)
        void Info()
        {
            Entry e = Sel(); if (e == null) { lbInfo.Text = ""; return; } Kind k = SelKind(); Kind g = Guess(e); int ik = Array.IndexOf(TypeKinds, k);
            string s = "Sera ajouté : " + TypeShort[ik].ToLowerInvariant() + (k == g ? " (type conseillé pour cette fonction)" : " (le type conseillé serait : " + TypeShort[Array.IndexOf(TypeKinds, g)].ToLowerInvariant() + ")") + ". Rien à écrire : le code CAT est repris automatiquement"
                + (e.FromCtl ? "." : " d'après le manuel du poste (modifiable plus tard par clic droit).") + "\nEnsuite l'élément suit la souris : cliquez à l'endroit voulu pour le poser (la section qui l'accueille est entourée en bleu), Échap pour annuler.";
            if (chAdv.Checked && e.Hint.Length > 0) s += "\nNote du manuel : " + e.Hint;
            lbInfo.Text = s;
        }
        // type d'élément conseillé d'après la fonction : réglage = potentiomètre, marche/arrêt = touche, mesure = vu-mètre, liste de valeurs = choix, simple ordre = bouton
        // seuls les types cohérents avec la commande sont proposés : sans lecture = bouton ; lecture seule = vu-mètre ou voyant ; réglage numérique = potentiomètre ; marche/arrêt = touche ; liste de valeurs = choix
        public static List<Kind> Allowed(Entry e)
        {
            if (e.Cond.Length > 0) return new List<Kind> { Kind.Led };
            if (e.Special.Length > 0) return new List<Kind> { Kind.Gauge };
            if (e.FromCtl && e.Orig == Kind.Freq) return new List<Kind> { Kind.Freq };
            List<Kind> l = new List<Kind>(); bool hasSet = e.Set.Length > 0, hasRead = e.Read.Length > 0, val = e.Set.Contains("{");
            if (!hasSet) { if (hasRead) { l.Add(Kind.Meter); l.Add(Kind.Led); } else l.Add(Kind.Action); return l; }
            l.Add(Kind.Action);
            if (e.FromCtl) { if (e.Orig != Kind.Action && Array.IndexOf(TypeKinds, e.Orig) >= 0 && hasRead && !l.Contains(e.Orig)) l.Add(e.Orig); }
            else if (hasRead && val)
            {
                int n = e.Items.Length > 0 ? e.Items.Split(',').Length : 0;
                if (n == 0 || n <= 2) l.Add(Kind.Toggle);
                if (n == 0 && (e.Max >= 2 || e.Fmt == "pct" || e.Fmt == "hz")) l.Add(Kind.Knob);
                if (n >= 2) l.Add(Kind.Choice);
            }
            l.Sort(delegate(Kind a, Kind b) { return Array.IndexOf(TypeKinds, a) - Array.IndexOf(TypeKinds, b); });
            return l;
        }
        readonly List<Kind> opts = new List<Kind>(); Kind? chosen;
        Kind SelKind() { return cbType.SelectedIndex >= 0 && cbType.SelectedIndex < opts.Count ? opts[cbType.SelectedIndex] : Kind.Action; }
        void LoadTypes(Entry e)
        {
            List<Kind> a = Allowed(e); opts.Clear(); cbType.Items.Clear(); foreach (Kind k in a) { opts.Add(k); cbType.Items.Add(TypeNames[Array.IndexOf(TypeKinds, k)]); }
            Kind? pref = chosen ?? typeFilter; Kind want = pref.HasValue && a.Contains(pref.Value) ? pref.Value : Guess(e); allMode = false; cbType.SelectedIndex = Math.Max(0, a.IndexOf(want)); cbType.Enabled = a.Count > 1; fnUser = false; FnUi();
        }
        public static Kind Guess(Entry e) { Kind g = GuessRaw(e); List<Kind> a = Allowed(e); return a.Contains(g) ? g : a[0]; }
        static Kind GuessRaw(Entry e)
        {
            if (e.FromCtl)
            {
                switch (e.Orig) { case Kind.Toggle: case Kind.Knob: case Kind.Choice: case Kind.Meter: case Kind.Led: case Kind.Action: return e.Orig; }
                return e.Read.Length > 0 && e.Set.Contains("{") ? Kind.Knob : Kind.Action;
            }
            if (e.Meter) return Kind.Meter;
            if (e.Set.Length == 0) return e.Read.Length == 0 ? Kind.Action : (Regex.IsMatch(e.Name ?? "", @"(?i)status|état|etat|busy|lock|verrou|indicat|voyant|\btx\b|\brx\b") ? Kind.Led : Kind.Meter);
            if (e.Read.Length == 0 || !e.Set.Contains("{")) return Kind.Action;
            string n = e.Name ?? "";
            if (e.Items.Length > 0) return e.Items.Split(',').Length <= 2 ? Kind.Toggle : Kind.Choice;
            if (Regex.IsMatch(n, @"(?i)on\s*/\s*off|marche|\bswitch\b|enable|activ")) return Kind.Toggle;
            if (e.Fmt == "pct" || e.Fmt == "hz" || e.Max >= 99 || Regex.IsMatch(n, @"(?i)volume|gain|level|niveau|power|puissance|squelch|width|largeur|shift|threshold|seuil|balance|speed|vitesse|depth|delay|d[ée]lai|pitch|contour|\bnr\b|\bnb\b")) return Kind.Knob;
            return Kind.Toggle;
        }
        Label Lab(string t, int x, int y, int w) { Label l = new Label(); l.Text = t; l.SetBounds(x, y, w, 20); l.ForeColor = T.Dim; if (t.Length == 0) l.Height = 36; Controls.Add(l); return l; }
        void Skin(Control c) { c.BackColor = T.Panel2; c.ForeColor = T.Text; if (c is Button) { Button b = (Button)c; b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderColor = T.Edge; } else if (c is TextBox) ((TextBox)c).BorderStyle = BorderStyle.FixedSingle; else if (c is ComboBox) ((ComboBox)c).FlatStyle = FlatStyle.Flat; }
        Entry Sel() { return lv.SelectedIndices.Count > 0 ? shown[lv.SelectedIndices[0]] : null; }

        // ---- les commandes du poste choisi seulement : ses éléments, puis le catalogue de son manuel (ou du modèle voisin)
        static string Neighbour(RadioDef d)
        {
            if (d.Catalog != null) return d.Catalog;
            string y5k = CatalogsY5.Key(d); if (y5k != null) return y5k;      // Yaesu à trames de 5 octets : catalogues des manuels (CatalogsY5.cs)
            switch (Radios.Fam(d.Key)) { case "ftdx10": return "ftdx101"; case "ft2000": return "ft950"; case "ftdx5000": case "ftdx5000-f9pk": return "ftdx3000"; }
            return null;
        }
        // commande de mesure du signal reçu (S-mètre) : d'après son nom au manuel
        public static bool IsSName(Entry e) { return Regex.IsMatch(e.Name ?? "", @"(?i)\bs[-\s]?m[eè]tre?\b|\bs[-\s]?meter|\bsmeter|\bs[-\s]?level|niveau s\b"); }
        // un S-mètre s'affiche avec l'échelle S1…S9+60 : format « s »
        public static bool IsS(Entry e) { return e.Meter && (e.Fmt == "s" || IsSName(e) || e.FromCtl && Regex.IsMatch(e.Name ?? "", @"(?i)^s\b|\bs[-\s]?m")); }
        public static List<Entry> Entries(RadioDef cur) { List<Entry> l = new List<Entry>(); Collect(cur, l); return l; }
        static void Collect(RadioDef cur, List<Entry> all)
        {
            HashSet<string> seen = new HashSet<string>();
            foreach (Ctl c in cur.C)
            {
                if (!c.HasCat || c.Hidden || (c.Set.Length == 0 && c.Read.Length == 0)) continue; string k = c.Set + "|" + c.Read; if (!seen.Add(k)) continue;
                Entry e = new Entry(); e.FromCtl = true; e.Origin = cur.Name + " · " + c.K; e.Name = c.Label; e.Set = c.Set; e.Read = c.Read; e.Parse = c.Parse; e.Items = c.Items; e.On = c.OnVal; e.Off = c.OffVal; e.Min = c.Min; e.Max = c.Max; e.Fmt = c.Fmt; e.Step = c.Step; e.Hint = c.Hint; e.Meter = c.K == Kind.Meter; e.Orig = c.K; e.Src = c.Id; e.Ref = c.Ref; e.Accent = c.Accent; all.Add(e);
            }
            if (cur.Civ >= 0)
            {
                string key = cur.CivCat ?? "*"; string txt = Civ.CatText(key);
                string org = key == "*" ? "Catalogue CI-V générique (8 manuels Icom ; pas de manuel analysé pour ce poste)" : "Catalogue CI-V du manuel " + cur.Name;
                foreach (string line in txt.Split('\n'))
                {
                    string[] p = line.TrimEnd('\r').Split('|'); if (p.Length < 4 || p[0].Length != 2) continue;
                    string k = p[0] + p[1].Replace(" ", ""); if (!seen.Add("V|" + k)) continue;
                    Entry e = new Entry(); e.Origin = org; e.Name = k + " — " + p[3]; CivTemplate(e, k, p[2], cur.FreqDigits); e.Meter = IsSName(e); all.Add(e);
                }
            }
            else
            {
                string cat = Neighbour(cur); string txt;
                if (cat != null && Catalogs.D.TryGetValue(cat, out txt))
                    foreach (string line in txt.Split('\n'))
                    {
                        string[] p = line.TrimEnd('\r').Split('|'); if (p.Length < 4 || p[2].Length == 0 && p[3].Length == 0) continue;
                        string k = "C|" + p[2] + "|" + p[3]; if (!seen.Add(k)) continue;
                        Entry e = new Entry(); e.Origin = "Catalogue " + cat.ToUpperInvariant() + (cat == cur.Catalog || cat == CatalogsY5.Key(cur) ? "" : " (modèle voisin)"); e.Name = p[0] + " — " + p[1]; Template(e, p[2], p[3]); e.Meter = IsSName(e); all.Add(e);
                    }
            }
            { Entry e = new Entry(); e.Origin = "Face avant (modèle FT-2000)"; e.Name = "S-mètre à aiguille du FT-2000 (S, PO, ALC, SWR… au choix par clic)"; e.Special = "bigmeter"; e.Hint = "Le grand vu-mètre à aiguille du FT-2000 : S en réception, puissance / ALC / ROS… en émission."; all.Add(e); }
            if (cur.Find("bigmeter") != null) { Entry e2 = new Entry(); e2.Origin = "Face avant (modèle FT-2000)"; e2.Name = "Second S-mètre à aiguille (un double du premier, à poser où vous voulez)"; e2.Special = "bigmeter-copy"; e2.Hint = "Un autre grand vu-mètre à aiguille, indépendant (fonction S / PO / ALC… choisie séparément)."; all.Add(e2); }
            if (cur.Find("sm1") != null) { Entry e3 = new Entry(); e3.Origin = "Face avant (modèle FT-2000)"; e3.Name = "S-mètre à aiguille du second VFO / récepteur SUB"; e3.Special = "bigmeter-sub"; e3.Hint = "Grand vu-mètre à aiguille qui suit le second récepteur (S du SUB)."; all.Add(e3); }
            foreach (LedCond lc in LedCond.All)
            {
                Entry e = new Entry(); e.Origin = "Voyants intelligents (condition sur l'état du poste)"; e.Name = "Voyant · " + lc.Name; e.Short = lc.Short; e.Cond = lc.Id; e.Thr = lc.ThrDef.ToString(System.Globalization.CultureInfo.InvariantCulture); e.Blink = lc.Blink; e.Color = lc.Color;
                e.Hint = "Voyant qui s'allume tout seul quand la condition est vraie" + (lc.HasThr ? " (seuil réglable par clic droit : " + lc.Unit + ")" : "") + " ; fixe ou clignotant, couleur au choix par clic droit."; all.Add(e);
            }
            all.Sort(delegate(Entry a, Entry b) { if (a.FromCtl != b.FromCtl) return a.FromCtl ? -1 : 1; return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase); });
        }
        // modèle CI-V d'après la ligne du manuel : « 1401 / BCD 2 bytes 0000~0255 » -> envoi 1401{v:4}; lecture 1401; réponse ^1401(?<v>\d{4});
        static void CivTemplate(Entry e, string key, string spec, int digits)
        {
            e.Hint = spec; Match m = Regex.Match(spec, @"BCD (\d+) bytes?", RegexOptions.IgnoreCase); string s = spec.Trim();
            if (s == "none") { e.Set = key + ";"; return; }
            if (m.Success && m.Groups[1].Value == "5") { e.Set = key + "{v:" + digits + "};"; e.Read = key + ";"; e.Parse = "^" + key + @"(?<v>\d{" + digits + "});$"; e.Fmt = "hz"; e.Max = 100000; return; }
            if (m.Success && m.Groups[1].Value == "2") { e.Set = key + "{v:4};"; e.Read = key + ";"; e.Parse = "^" + key + @"(?<v>\d{4});$"; e.Fmt = "pct"; e.Max = 255; return; }
            if (Regex.IsMatch(s, @"^1 byte")) { e.Set = key + "{v};"; e.Read = key + ";"; e.Parse = "^" + key + "(?<v>[0-9A-F]{2});$"; e.On = "01"; e.Off = "00"; e.Items = "OFF=00,ON=01"; return; }
            e.Set = key + "{v};"; e.Read = key + ";"; e.Parse = "^" + key + "(?<v>[0-9A-F]+);$"; e.On = "01"; e.Off = "00";
        }
        // modèle d'après le format du manuel : XXP1P2P2P2; -> « XX0{v:3}; » (dernier groupe = valeur, autres paramètres à 0)
        static void Template(Entry e, string setF, string readF)
        {
            List<string> toks = Toks(setF); int last = -1; for (int i = toks.Count - 1; i >= 0; i--) if (toks[i].StartsWith("P")) { last = i; break; }
            string name = last >= 0 ? toks[last] : ""; int n = 0; int first = last; while (first >= 0 && toks[first] == name) { n++; first--; } first++;
            StringBuilder set = new StringBuilder(), prs = new StringBuilder("^");
            for (int i = 0; i < toks.Count; i++)
            {
                string t = toks[i];
                if (last >= 0 && i == first) { set.Append("{v:" + n + "}"); prs.Append("(?<v>\\d{" + n + "})"); }
                if (last >= 0 && i >= first && i <= last) continue;
                if (t.StartsWith("P")) { set.Append('0'); prs.Append('0'); } else if (t == "S") { set.Append('+'); prs.Append("[+-]"); } else { set.Append(t); prs.Append(Regex.Escape(t)); }
            }
            if (last < 0) { e.Set = setF; } else { e.Set = set.ToString() + ";"; e.Parse = prs.ToString() + ";$"; }
            if (last >= 0) e.Fmt = "raw";
            StringBuilder rd = new StringBuilder(); foreach (string t in Toks(readF)) rd.Append(t.StartsWith("P") ? "0" : (t == "S" ? "+" : t)); e.Read = readF.Length > 0 ? rd.ToString() + ";" : "";
            if (e.Read.Length == 0) e.Parse = "";
            e.Max = n >= 3 ? 255 : (n == 2 ? 99 : 9);
        }
        static List<string> Toks(string f)
        {
            List<string> l = new List<string>(); if (f.EndsWith(";")) f = f.Substring(0, f.Length - 1); int i = 0;
            while (i < f.Length)
            {
                if (f[i] == 'P' && i + 1 < f.Length && char.IsDigit(f[i + 1])) { int j = i + 1; while (j < f.Length && char.IsDigit(f[j])) j++; l.Add(f.Substring(i, j - i)); i = j; continue; }
                if (f.Substring(i).StartsWith("-/+")) { l.Add("S"); i += 3; continue; }
                if (f[i] == '~' || f[i] == ' ') { i++; continue; }
                l.Add(f[i].ToString()); i++;
            }
            return l;
        }

        void Fill()
        {
            string f = tbFind.Text.Trim().ToLowerInvariant(); shown.Clear(); lv.BeginUpdate(); lv.Items.Clear();
            foreach (Entry e in all)
            {
                if (f.Length > 0 && (e.Origin + " " + e.Name + " " + e.Set + " " + e.Read).ToLowerInvariant().IndexOf(f) < 0) continue;
                if (typeFilter.HasValue && !Allowed(e).Contains(typeFilter.Value)) continue;
                shown.Add(e); ListViewItem it = new ListViewItem(e.Name); it.SubItems.Add(TypeShort[Math.Max(0, Array.IndexOf(TypeKinds, Guess(e)))]); it.SubItems.Add(e.FromCtl ? "Face avant du poste" : e.Origin); it.SubItems.Add(e.Set); it.SubItems.Add(e.Read); lv.Items.Add(it);
                if (shown.Count >= 3000) break;
            }
            lv.EndUpdate(); Text = Text.Split('(')[0].TrimEnd() + " (" + shown.Count + " fonctions)";
        }

        public string Special = "", BigFns = "";
        Panel pnBig; CheckBox[] cbBig;
        void Make()
        {
            Entry e = Sel(); if (e == null) { MessageBox.Show(this, "Choisissez une commande dans la liste.", "Ajouter"); return; }
            if (e.Special.Length > 0) { Special = e.Special; if (cbBig != null) { bool[] on = new bool[cbBig.Length]; for (int i = 0; i < on.Length; i++) on[i] = cbBig[i].Checked; BigFns = MeterFn.BigPack(on); } DialogResult = DialogResult.OK; Close(); return; }
            Kind k = SelKind(); Ctl c = new Ctl(); c.K = k; c.Custom = true; c.Label = tbName.Text.Trim().Length > 0 ? tbName.Text.Trim() : e.Name;
            c.Set = e.Set; c.Read = e.Read; c.Parse = e.Parse; c.Items = e.Items; c.OnVal = e.On; c.OffVal = e.Off; c.Min = e.Min; c.Max = e.Max; c.Fmt = e.Fmt; c.Step = Math.Max(1, e.Step); c.Hint = e.Hint;
            switch (k)
            {
                case Kind.Freq: c.Share = e.Src; c.Ref = e.Ref; c.Accent = e.Accent; c.Read = ""; c.Parse = ""; c.W = 560; c.H = 140; c.Period = 160; break;
                case Kind.Action: c.Read = ""; c.Parse = ""; c.W = 120; c.H = 40; if (c.Set.Contains("{")) c.Set = Tpl.Fill(c.Set, c.OnSend); break;
                case Kind.Toggle: c.W = 110; c.H = 40; c.Period = 2200; break;
                case Kind.Knob: c.W = 90; c.H = 110; c.Period = 2200; if (c.Max <= c.Min) { c.Min = 0; c.Max = 255; } break;
                case Kind.Choice: c.Row = true; c.Rows = 1; c.W = 400; c.H = 44; c.Period = 2200; if (c.Items.Length == 0) c.Items = "OFF=0,ON=1"; break;
                case Kind.Meter: c.W = 480; c.H = 34; c.Period = 300; c.Set = ""; c.Fmt = "pct"; c.Max = e.Max > 1 ? e.Max : 255; MeterFn.Apply(c, MeterFn.Ids[Math.Max(0, cbFn.SelectedIndex)]); c.Look = cbLook.SelectedIndex + 1; if (c.Look == 2) { c.W = 320; c.H = 96; } break;
                case Kind.Led: c.W = 110; c.H = 26; c.Set = ""; c.Period = 500; c.OnVal = "1"; c.Accent = "green"; if (e.Cond.Length > 0) { c.Cond = e.Cond; c.Thr = e.Thr; c.Blink = e.Blink; c.ColOn = e.Color; c.Read = ""; c.Parse = ""; c.W = 150; } break;
            }
            if ((k == Kind.Meter || k == Kind.Led || k == Kind.Toggle || k == Kind.Knob || k == Kind.Choice) && c.Read.Length == 0 && e.Cond.Length == 0) { MessageBox.Show(this, "Cette fonction ne peut pas être lue sur le poste : l'élément ne pourra pas afficher son état.\nChoisissez plutôt « Bouton », ou une autre fonction.", "Ajouter"); if (k == Kind.Meter || k == Kind.Led) return; }
            Result = c; DialogResult = DialogResult.OK; Close();
        }
    }
}
