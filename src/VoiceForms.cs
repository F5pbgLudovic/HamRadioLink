using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using HamRadioLink.Journal;

namespace HamRadioLink
{
    // Voix dans toutes les fenêtres (2.46) : le journal, ses fenêtres, celles des postes et des réglages se parcourent comme la fenêtre principale. Tab avance, la touche juste au-dessus revient en arrière, + et − règlent, tout est dit.
    // Une fenêtre n'a rien de particulier à faire : ses boutons, ses champs et ses listes sont lus tels que Windows les connaît. Ce qui est seulement dessiné (onglets du journal, règle du cluster…) se décrit par l'une de ces interfaces.
    public interface INavParts { void NavParts(List<NavStop> l); }      // élément dessiné qui contient plusieurs touches
    public interface INavPress { void NavPress(); }                     // bouton dessiné : ce que fait un clic gauche
    public interface INavMenu { void NavMenu(); }                       // élément qui a un menu au clic droit : la touche Menu l'ouvre aussi
    public interface INavKeys { bool NavOwns(Keys k); }                 // fenêtre qui se sert déjà de cette touche : la voix la lui laisse
    public interface INavBusy { bool NavBusy { get; } }                 // travail en cours : Échap ne ferme pas la fenêtre, la voix rappelle Alt + F4
    public interface INavAir { }                                        // fenêtre où l'on émet, avec son bouton « Abandonner » (étalonnage) : Échap coupe d'abord l'émission
    public interface INavColour { Color NavColour { get; } }            // échantillon de couleur
    public interface INavNote { string NavNote(Control c); }            // fenêtre qui a quelque chose à ajouter quand la saisie d'un champ se termine (indicatif : nom, pays, contacts précédents)
    public interface INavNews { string NavNews(); }                     // fenêtre qui dit elle-même ce qui change chez elle, à la place de ses étiquettes (pavé de fréquence)
    public class ColourBox : Panel, INavPress, INavColour { public Color NavColour { get { return BackColor; } } public void NavPress() { OnClick(EventArgs.Empty); } }      // carré de couleur sur lequel on clique pour en choisir une autre
    // palette de couleurs : un seul arrêt ; + et − passent d'une couleur à l'autre et la choisissent, comme un clic
    public class Palette : Panel, INavParts
    {
        int at = -1;
        public void NavParts(List<NavStop> l)
        {
            List<Control> c = new List<Control>(); foreach (Control x in Controls) if (x is INavColour && x is INavPress && x.Enabled) c.Add(x); if (c.Count == 0) return; if (at >= c.Count) at = -1;
            NavItem s = new NavItem("p:" + RuntimeHelpers.GetHashCode(this).ToString("X", CultureInfo.InvariantCulture), this, VoiceNames.Label(AccessibleName), delegate { return at < 0 ? "aucune couleur choisie" : VoiceNames.Colour(c[at]) + ", " + (at + 1) + " sur " + c.Count; }, delegate(int d) { int n = at < 0 ? 0 : at + d; if (n >= 0 && n < c.Count) { at = n; ((INavPress)c[n]).NavPress(); } return null; });
            s.Always = s.Rep = true; s.Part = delegate { return at < 0 ? ClientRectangle : c[at].Bounds; }; l.Add(s);
        }
    }
    // ce qu'une fenêtre ajoute à l'une de ses listes : comment se dit une ligne (null = ses premières cases remplies), ce que font Entrée et la touche Menu sur la ligne choisie
    public sealed class NavList
    {
        public Control Ok; public bool Live;      // sur une fenêtre, Ok : son bouton qui valide, si la touche Entrée ne le dit pas, et Enter : ce que valider veut dire quand aucun bouton ne le fait (VoiceTwice) ; Live : changer de ligne agit aussitôt
        public Func<int, string> Row; public Action Enter, Menu; static readonly ConditionalWeakTable<Control, NavList> all = new ConditionalWeakTable<Control, NavList>();
        public static NavList Of(Control c) { return all.GetValue(c, delegate { return new NavList(); }); }
        internal static NavList Find(Control c) { NavList l; return c != null && all.TryGetValue(c, out l) ? l : null; }
        internal static string Said(Control c, int row) { NavList l = Find(c); if (l == null || l.Row == null || row < 0) return null; try { return l.Row(row); } catch { return null; } }
    }

    // élément ordinaire d'une fenêtre
    public class FormStop : NavStop
    {
        [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, int m, IntPtr w, IntPtr l);
        readonly Control c; readonly List<RadioButton> group; string name; internal string Context = "";      // group : boutons ronds dont un seul est choisi, un seul arrêt ; Context : ce qui distingue deux éléments de même nom
        FormStop(Control c, List<RadioButton> group) { this.c = c; this.group = group; Key = Id(group != null ? group[0] : c); Box = group != null ? group.Find(delegate(RadioButton r) { return r.Checked; }) ?? group[0] : c; }
        static string Id(Control c) { return "f:" + RuntimeHelpers.GetHashCode(c).ToString("X", CultureInfo.InvariantCulture); }
        public static FormStop For(Control c)
        {
            RadioButton r = c as RadioButton; if (r == null || r.Parent == null) return new FormStop(c, null); List<RadioButton> g = new List<RadioButton>(); foreach (Control o in r.Parent.Controls) { RadioButton q = o as RadioButton; if (q != null && q.Visible && q.Enabled) g.Add(q); } return new FormStop(c, g.Count > 0 ? g : null);
        }
        public static bool Is(Control c) { return c is TextBoxBase || c is ButtonBase || c is ListControl || c is UpDownBase || c is DateTimePicker || c is TrackBar || c is ListView || c is DataGridView || c is TabControl || c is Btn || c is INavPress; }
        public Control C { get { return c; } } public List<RadioButton> Group { get { return group; } }
        public bool Has(Control x) { return x == c || (group != null && x is RadioButton && group.Contains((RadioButton)x)); }
        bool Push { get { return !(c is CheckBox) && group == null && (c is ButtonBase || c is Btn || c is INavPress); } }
        bool Toggle { get { Btn b = c as Btn; return b != null && b.Toggles; } }      // bouton dessiné qui reste enclenché
        static bool ReadOnly(Control c) { TextBoxBase t = c as TextBoxBase; return t != null && t.ReadOnly && !(t is KeyBox); }

        public override string Name { get { return name ?? (name = VoiceNames.Of(c, group)) + (Context.Length > 0 ? ", " + Context : ""); } }
        internal void Tell(string where) { if (where.Length > 0 && !Name.Contains(where)) { Context = where; name += ", " + where; } }
        public override string Role
        {
            get
            {
                DataGridView g = c as DataGridView; ListView v = c as ListView; ListBox b = c as ListBox; if (g != null) return "liste, " + VoiceNames.Lines(g.RowCount - (g.AllowUserToAddRows ? 1 : 0)); if (v != null) return "liste, " + VoiceNames.Lines(v.Items.Count); if (b != null) return "liste, " + VoiceNames.Lines(b.Items.Count);
                return c is INavColour ? (Name.IndexOf("couleur", StringComparison.Ordinal) >= 0 ? null : "couleur") : Push ? "bouton" : c is TextBoxBase ? (ReadOnly(c) ? "texte" : "saisie") : null;
            }
        }
        public override bool Free { get { return true; } }
        public override bool Held { get { return group == null && !(c is ButtonBase) && !Push && !(c is TabControl) && !(c is CheckedListBox); } }
        bool Asks { get { Btn b = c as Btn; return b != null && b.Asks; } }
        public override bool Slow { get { return Push && (!Toggle || Asks); } }
        public override bool Listed { get { return c is DataGridView || c is ListView || c is ListBox || (ReadOnly(c) && ((TextBoxBase)c).Multiline); } }
        public override string Care(int dir) { return dir > 0 && group == null && !(Toggle && ((Btn)c).Checked) && !string.IsNullOrEmpty(c.AccessibleDescription) ? "attention, " + c.AccessibleDescription + ", appuyez encore sur plus" : null; }      // bouton qui fait émettre, coupe un ampli… : décrit par AccessibleDescription
        // touche Entrée : ce que la fenêtre a prévu pour la ligne choisie, sinon comme un clic
        public override string Enter() { NavList l = NavList.Find(c); if (l == null || l.Enter == null) return Turn(1); c.BeginInvoke(l.Enter); return ""; }

        // ------------------------------------------------------------ valeur
        static bool Hidden(Control c) { TextBox t = c as TextBox; return t != null && (t.UseSystemPasswordChar || t.PasswordChar != '\0'); }
        // valeur brute, comparée dix fois par seconde : rien n'est mis en mots tant qu'elle ne change pas
        public string Raw()
        {
            if (group != null) { for (int i = 0; i < group.Count; i++) if (group[i].Checked) return "o" + i; return ""; } CheckBox k = c as CheckBox; if (k != null) return k.CheckState.ToString(); Btn b = c as Btn; if (b != null) return b.Checked ? "1" : "0";
            DataGridView g = c as DataGridView; if (g != null) { DataGridViewCell x = g.CurrentCell; return x == null ? g.RowCount.ToString() : x.RowIndex + ":" + x.ColumnIndex + ":" + g.RowCount; } TabControl t = c as TabControl; if (t != null) return t.SelectedIndex.ToString();
            ListView v = c as ListView; if (v != null) { ListViewItem f = v.FocusedItem; return v.Items.Count + ":" + (f != null ? f.Index : -1) + (f != null && v.CheckBoxes && f.Checked ? "x" : ""); } CheckedListBox q = c as CheckedListBox; ListBox l = c as ListBox; if (l != null) return l.Items.Count + ":" + l.SelectedIndex + (q != null && q.SelectedIndex >= 0 && q.GetItemChecked(q.SelectedIndex) ? "x" : "");
            ComboBox o = c as ComboBox; if (o != null) return o.DropDownStyle == ComboBoxStyle.DropDownList ? "#" + o.SelectedIndex : o.Text; TrackBar r = c as TrackBar; if (r != null) return r.Value.ToString(); TextBoxBase e = c as TextBoxBase; if (e != null) return Hidden(c) ? e.TextLength.ToString() : e.ReadOnly && e.Multiline ? e.TextLength + ":" + e.SelectionStart : e.Text; DateTimePicker w = c as DateTimePicker; if (w != null && w.ShowCheckBox && !w.Checked) return "";
            return Push ? "" : c.Text;
        }
        public override string State
        {
            get
            {
                if (group != null) { RadioButton on = group.Find(delegate(RadioButton r) { return r.Checked; }); return on != null ? VoiceNames.Of(on, null) : "aucun"; }
                CheckBox k = c as CheckBox; if (k != null) return k.CheckState == CheckState.Indeterminate ? "partiel" : k.Checked ? "marche" : "arrêt"; Btn b = c as Btn; if (b != null) return b.Says != null ? b.Says() : b.Checked ? "marche" : b.Toggles ? "arrêt" : null; if (Push) return VoiceNames.Colour(c);
                DataGridView g = c as DataGridView; if (g != null) return Row(g); ListView v = c as ListView; if (v != null) return v.FocusedItem != null ? Row(v, v.FocusedItem) : v.Items.Count == 0 ? null : "aucune ligne choisie";
                CheckedListBox q = c as CheckedListBox; ListBox l = c as ListBox; if (l != null) return l.SelectedIndex < 0 ? (l.Items.Count == 0 ? null : "aucune ligne choisie") : (NavList.Said(l, l.SelectedIndex) ?? VoiceNames.Say(l.GetItemText(l.SelectedItem), "")) + (q != null ? ", " + (q.GetItemChecked(q.SelectedIndex) ? "marche" : "arrêt") : "");
                TabControl t = c as TabControl; if (t != null) return t.SelectedTab != null ? VoiceNames.Label(t.SelectedTab.Text) : null; ComboBox o = c as ComboBox; if (o != null) { bool pick = o.DropDownStyle == ComboBoxStyle.DropDownList; string t0 = pick ? o.GetItemText(o.SelectedItem) : o.Text; return NavList.Said(o, o.SelectedIndex) ?? VoiceNames.Amount(c, t0, Name, !pick || App.IsLog(t0)); }
                TrackBar r0 = c as TrackBar; if (r0 != null) return VoiceNames.Beside(c) ?? r0.Value.ToString(); DateTimePicker d = c as DateTimePicker; if (d != null) return d.ShowCheckBox && !d.Checked ? "arrêt" : VoiceNames.Moment(d.Value, d.Format == DateTimePickerFormat.Custom ? d.CustomFormat ?? "" : d.Format == DateTimePickerFormat.Time ? "HH" : "dd");
                if (c is UpDownBase) return VoiceNames.Amount(c, c.Text, Name);
                TextBoxBase e = c as TextBoxBase; if (e == null) return null; if (Hidden(c)) return e.TextLength > 0 ? "rempli" : "vide"; if (e is KeyBox) return e.TextLength > 0 ? VoiceNames.Keys(e.Text) : "aucune touche"; if (e.Multiline) return Line(e, 0) ?? "vide";
                return VoiceNames.Amount(c, e.Text, Name, !e.ReadOnly);
            }
        }
        // ligne d'une liste : la fenêtre peut la dire elle-même (NavList) ; sinon ses huit premières cases remplies
        static string Row(DataGridView g)
        {
            DataGridViewCell x = g.CurrentCell; if (x == null) return g.RowCount > 0 ? "aucune ligne choisie" : null; string t = NavList.Said(g, x.RowIndex); if (t != null) return t;
            List<DataGridViewColumn> cs = new List<DataGridViewColumn>(); foreach (DataGridViewColumn q in g.Columns) if (q.Visible) cs.Add(q); cs.Sort(delegate(DataGridViewColumn a, DataGridViewColumn b) { return a.DisplayIndex.CompareTo(b.DisplayIndex); }); List<string> o = new List<string>();
            foreach (DataGridViewColumn q in cs) { string v = Cell(g, x.RowIndex, q); if (v.Length > 0) o.Add(v); if (o.Count == 8) break; } return o.Count > 0 ? string.Join(", ", o.ToArray()) : "ligne vide";
        }
        static string Cell(DataGridView g, int row, DataGridViewColumn q)
        {
            object v = null; try { v = g.Rows[row].Cells[q.Index].FormattedValue; } catch { } string h = VoiceNames.Label(q.HeaderText); if (v is bool || v is CheckState) { bool on = v is bool ? (bool)v : (CheckState)v == CheckState.Checked; return (h.Length > 0 ? h + " " : "") + (on ? "marche" : "arrêt"); } return v is string ? VoiceNames.Say((string)v, h) : "";
        }
        // la case choisie seule, après ← ou → : son titre de colonne puis ce qu'elle contient
        public string CellNow { get { DataGridView g = c as DataGridView; DataGridViewCell x = g != null ? g.CurrentCell : null; if (x == null) return null; string h = VoiceNames.Label(x.OwningColumn.HeaderText), v = Cell(g, x.RowIndex, x.OwningColumn); return h.Length == 0 ? v : v.StartsWith(h + " ") ? v : h + ", " + (v.Length > 0 ? v : "vide"); } }
        static string Row(ListView v, ListViewItem i)
        {
            string t = NavList.Said(v, i.Index); if (t != null) return t; List<string> o = new List<string>(); for (int k = 0; k < i.SubItems.Count && o.Count < 8; k++) { string s = VoiceNames.Say(i.SubItems[k].Text, k < v.Columns.Count ? VoiceNames.Label(v.Columns[k].Text) : ""); if (s.Length > 0) o.Add(s); } if (v.CheckBoxes) o.Add(i.Checked ? "marche" : "arrêt"); return o.Count > 0 ? string.Join(", ", o.ToArray()) : "ligne vide";
        }
        // texte de plusieurs lignes : celle du curseur, puis la suivante ou la précédente qui n'est pas vide ; null = il n'y en a pas
        static string Line(TextBoxBase e, int dir)
        {
            string t = e.Text; int p = Math.Min(e.SelectionStart, t.Length), a = p > 0 ? t.LastIndexOf('\n', p - 1) + 1 : 0; bool here = dir != 0; while (true)      // here : la ligne du curseur, déjà dite
            {
                int z = t.IndexOf('\n', a); if (z < 0) z = t.Length; string s = here ? "" : t.Substring(a, z - a).Trim(); here = false; if (s.Length > 0) { if (dir != 0) { e.Select(a, 0); e.ScrollToCaret(); } return VoiceNames.Loc(s); }
                if (dir < 0) { if (a < 2) return null; a = t.LastIndexOf('\n', a - 2) + 1; } else { if (z >= t.Length) return null; a = z + 1; }
            }
        }

        // ------------------------------------------------------------ + et −
        internal const string Use = "appuyez sur plus pour l'utiliser";
        void Post(Keys k) { PostMessage(c.Handle, 0x100, (IntPtr)(int)k, (IntPtr)1); PostMessage(c.Handle, 0x101, (IntPtr)(int)k, unchecked((IntPtr)(int)0xC0000001)); }      // comme si la flèche était tapée : la fenêtre réagit exactement comme au clavier
        void Click(Control x) { PostMessage(x.Handle, 0xF5, IntPtr.Zero, IntPtr.Zero); }      // le bouton est pressé après coup : une fenêtre qui s'ouvre n'arrête pas la voix
        public override string Turn(int dir)
        {
            if (group != null)
            {
                int i = group.FindIndex(delegate(RadioButton r) { return r.Checked; }), n = i < 0 ? (dir > 0 ? 0 : group.Count - 1) : i + dir; if (n < 0 || n >= group.Count) return null; FormFace.Take(group[n]); if (!group[n].Checked) group[n].PerformClick(); return null;
            }
            if (c is KeyBox) return "tapez la combinaison de touches voulue, retour arrière pour l'effacer"; CheckBox k = c as CheckBox; if (k != null) { if (k.Checked != dir > 0) Click(c); return null; } if (Push && dir < 0 && !Toggle) return Use;
            Btn b = c as Btn; if (b != null) { if (Toggle && b.Checked == dir > 0) return null; c.BeginInvoke(new Action(b.NavPress)); return Asks ? "demandé" : Toggle ? null : "fait"; } INavPress q = c as INavPress; if (q != null) { c.BeginInvoke(new Action(q.NavPress)); return "fait"; } if (c is ButtonBase) { Click(c); return "fait"; }
            ComboBox o = c as ComboBox; if (o != null) { int n = (o.SelectedIndex < 0 && o.Text.Length > 0 ? o.FindStringExact(o.Text) : o.SelectedIndex) + dir; if (n < 0 || n >= o.Items.Count) return null; if (o is INavArrows) Post(dir > 0 ? Keys.Down : Keys.Up); else o.SelectedIndex = n; return null; }
            TrackBar t = c as TrackBar; if (t != null) { Post(t.Orientation == Orientation.Vertical ? (dir > 0 ? Keys.Up : Keys.Down) : dir > 0 ? Keys.Right : Keys.Left); return null; } UpDownBase u = c as UpDownBase; if (u != null) { if (dir > 0) u.UpButton(); else u.DownButton(); return null; } DateTimePicker w = c as DateTimePicker; if (w != null) { if (!w.ShowCheckBox) Post(dir > 0 ? Keys.Up : Keys.Down); else if (w.Checked) w.Value = w.Value.AddDays(dir); else if (dir > 0) w.Checked = true; return null; }      // date facultative : + l'active, Espace l'enlève
            TabControl p = c as TabControl; if (p != null) { int n = p.SelectedIndex + dir; if (n >= 0 && n < p.TabCount) p.SelectedIndex = n; return null; } DataGridView g = c as DataGridView; if (g != null) { Step(g, dir); return null; }
            ListView v = c as ListView; if (v != null) { int n = v.FocusedItem != null ? v.FocusedItem.Index + dir : 0; if (n >= 0 && n < v.Items.Count) { v.SelectedIndices.Clear(); v.Items[n].Focused = v.Items[n].Selected = true; v.EnsureVisible(n); } return null; }
            CheckedListBox m = c as CheckedListBox; if (m != null) { if (m.SelectedIndex < 0 && m.Items.Count > 0) m.SelectedIndex = 0; else if (m.SelectedIndex >= 0) m.SetItemChecked(m.SelectedIndex, dir > 0); return null; }
            ListBox l = c as ListBox; if (l != null) { int n = l.SelectedIndex + dir; if (n >= 0 && n < l.Items.Count) { if (l.SelectionMode != SelectionMode.One) l.ClearSelected(); l.SelectedIndex = n; } return null; }
            TextBoxBase e = c as TextBoxBase; if (e != null && ReadOnly(c)) return Line(e, dir) ?? (dir > 0 ? "fin du texte" : "début du texte"); return null;
        }
        // ++ (VoiceTwice) : de quoi revenir là où l'on est si un second appui valide ; null : le premier appui ne se défait pas, il doit attendre
        internal Action Keep()
        {
            NavList own = NavList.Find(c); if (own != null && own.Live) return null; if (c is KeyBox) return delegate { };
            DataGridView g = c as DataGridView; if (g != null) { DataGridViewCell x = g.CurrentCell; if (x == null || g.IsCurrentCellInEditMode || g.SelectedRows.Count > 1) return null; int k = x.ColumnIndex, r = x.RowIndex; return delegate { if (r < g.RowCount && k < g.ColumnCount) g.CurrentCell = g[k, r]; }; }
            ListView v = c as ListView; if (v != null) { ListViewItem i = v.FocusedItem; if (i == null || !i.Selected || v.SelectedIndices.Count != 1) return null; return delegate { if (i.ListView != v) return; v.SelectedIndices.Clear(); i.Focused = i.Selected = true; i.EnsureVisible(); }; }
            ListBox l = c as ListBox; if (l != null) { int i = l.SelectedIndex; if (c is CheckedListBox || l.SelectedIndices.Count != 1) return null; return delegate { if (i >= l.Items.Count) return; if (l.SelectionMode != SelectionMode.One) l.ClearSelected(); l.SelectedIndex = i; }; }
            TabControl t = c as TabControl; if (t != null) { int i = t.SelectedIndex; return delegate { if (i < t.TabCount) t.SelectedIndex = i; }; }
            TextBoxBase e = c as TextBoxBase; if (e == null || !ReadOnly(c)) return null; int p = e.SelectionStart, n = e.SelectionLength; return delegate { e.Select(p, n); e.ScrollToCaret(); };
        }
        static void Step(DataGridView g, int dir)
        {
            if (g.RowCount == 0) return; int row = g.CurrentCell != null ? g.CurrentCell.RowIndex + dir : 0, col = g.CurrentCell != null ? g.CurrentCell.ColumnIndex : -1; while (row >= 0 && row < g.RowCount && !g.Rows.SharedRow(row).Visible) row += dir; if (row < 0 || row >= g.RowCount) return;
            if (col >= 0 && g.EditMode == DataGridViewEditMode.EditOnEnter && !g.ReadOnly && !g.Columns[col].ReadOnly) col = -1;      // y arriver ouvrirait la saisie : on descend le long d'une colonne qui se lit seulement
            if (col < 0) foreach (DataGridViewColumn q in g.Columns) if (q.Visible && (q.ReadOnly || g.EditMode != DataGridViewEditMode.EditOnEnter) && (col < 0 || q.DisplayIndex < g.Columns[col].DisplayIndex)) col = q.Index; if (col >= 0) g.CurrentCell = g[col, row];
        }
    }
    public interface INavArrows { }      // liste déroulante dont le choix ne compte que fait à la main (SelectionChangeCommitted) : + et − y passent par les flèches
    public class HandCombo : ComboBox, INavArrows { }

    // une fenêtre autre que la principale, vue par la navigation
    public sealed class FormFace : INavFace
    {
        [DllImport("user32.dll")] static extern bool GetKeyboardState(byte[] k); [DllImport("user32.dll")] static extern bool SetKeyboardState(byte[] k);
        public readonly Form F; NavStop drawn; Control held; public bool Told;      // drawn : partie dessinée choisie, held : l'élément qui avait le clavier à ce moment ; Told : titre déjà dit depuis son ouverture
        FormFace(Form f) { F = f; }
        static readonly Dictionary<Form, FormFace> all = new Dictionary<Form, FormFace>();
        public static FormFace Of(Form f)
        {
            FormFace w; if (all.TryGetValue(f, out w)) return w; w = new FormFace(f); all[f] = w; FormFace me = w; Form own = f.Owner; f.Disposed += delegate { all.Remove(f); VoiceNav.Forget(me); }; f.VisibleChanged += delegate { if (!f.Visible) me.Told = false; }; f.FormClosed += delegate(object s, FormClosedEventArgs e) { VoiceTwice.Closed(f); if (e.CloseReason == CloseReason.FormOwnerClosing || f.Modal) return; own = f.Owner ?? own; Form m = Home; if (own != null) Desk.Back(f, own); else if (m != null && f != m && Voice.On && !VoiceForms.ByMouse && f.IsHandleCreated && Desk.Fore() == f.Handle) m.BeginInvoke(new Action(Return)); }; return w;
        }

        // ------------------------------------------------------------ élément qui a le clavier
        static Control Inner(Form f) { Control a = f.ActiveControl; while (true) { ContainerControl d = a as ContainerControl; if (d == null || d is UpDownBase || d.ActiveControl == null) return a; a = d.ActiveControl; } }
        // celui que l'opérateur connaît : la liste et non la case ouverte pour la saisie, l'élément dessiné entier et non son contenu
        static Control Focused(Form f) { Control a = Inner(f); for (Control p = a; p != null && p != f; p = p.Parent) if (p is DataGridView || p is UpDownBase || p is INavParts || (p != a && FormStop.Is(p) && !(p is TabControl))) return p; return a; }
        public NavStop Here()
        {
            Control c = Focused(F); if (drawn != null) { if (c == held && !Gone(drawn.Box)) return drawn; drawn = null; } if (c == null || Gone(c)) return null; if (FormStop.Is(c)) return FormStop.For(c); INavParts p = c as INavParts; if (p == null) return null; List<NavStop> l = new List<NavStop>(); p.NavParts(l); return l.Count > 0 ? l[0] : null;
        }
        static bool Gone(Control c) { return c == null || c.IsDisposed || !c.Visible; }
        public int At(List<NavStop> l)
        {
            NavStop h = Here(); return h == null ? -1 : l.FindIndex(delegate(NavStop s) { return s.Key == h.Key; });
        }
        // donne le clavier à un élément ; un bouton rond le prendrait pour un clic si la touche Tab n'était pas enfoncée (« ² », + ou −)
        public static void Take(Control c)
        {
            byte[] was = new byte[256], k = new byte[256]; bool ok = c is RadioButton && GetKeyboardState(was); if (ok) { was.CopyTo(k, 0); k[9] |= 0x80; SetKeyboardState(k); } try { c.Focus(); } finally { if (ok) SetKeyboardState(was); }
        }
        public void Focus(NavStop s)
        {
            FormStop q = s as FormStop; drawn = null; if (q != null) { Take(q.Box); if (Focused(F) != q.Box && !q.Has(Focused(F))) { F.ActiveControl = null; drawn = s; held = Focused(F); } return; }      // élément qui refuse le clavier (bouton dessiné) : + et Entrée agissent quand même sur lui
            Control b = s.Box; if (b != null && b.CanSelect && b.TabStop && !(b is ToolStrip)) b.Focus(); else F.ActiveControl = null; drawn = s; held = Focused(F);
        }
        // Entrée ou Espace sur un élément dessiné, qui ne connaît que la souris : comme un clic ; Entrée sur une liste : ce que la fenêtre a prévu (NavList)
        public bool Presses(Keys k)
        {
            if (k != Keys.Enter && k != Keys.Space) return false; NavStop s = Here(); if (s == null) return false; if (s == drawn) return true; FormStop q = s as FormStop; if (q == null) return false; if ((q.C is INavPress && !(q.C is ButtonBase)) || (q.Group == null && !string.IsNullOrEmpty(q.C.AccessibleDescription))) return true; if (k == Keys.Space) return false;      // bouton qui fait émettre : Entrée demande aussi un second appui
            NavList l = NavList.Find(q.C); DataGridView g = q.C as DataGridView; return l != null && l.Enter != null && !(g != null && g.IsCurrentCellInEditMode);
        }

        // ++ (VoiceTwice) : liste déroulée ; le bouton qui valide la fenêtre : celui qu'elle désigne (NavList), celui de sa touche Entrée, un bouton « OK » ; sinon « Fermer », s'il est seul
        public bool Dropped { get { ComboBox b = Inner(F) as ComboBox; return b != null && b.DroppedDown; } }
        public Control Ok
        {
            get
            {
                NavList l = NavList.Find(F); if (l != null && !Gone(l.Ok)) return l.Ok; Control a = F.AcceptButton as Control; if (!Gone(a)) return a;
                List<Control> p = new List<Control>(); Pushes(F, p); a = p.Find(delegate(Control c) { string t = c.Text.Replace("&", "").Trim(); return t == "OK" || t.StartsWith("OK : ", StringComparison.Ordinal); }); if (a != null || p.Count != 1) return a;
                return p[0].Text == Tr.T("Fermer") || string.Equals(VoiceNames.Of(p[0], null).Trim(VoiceLang.Mark), "fermer", StringComparison.OrdinalIgnoreCase) ? p[0] : null;
            }
        }
        static void Pushes(Control p, List<Control> l) { foreach (Control c in p.Controls) { if (!c.Visible) continue; Btn b = c as Btn; if (c is Button || (c is INavPress && !(c is INavColour) && !(b != null && b.Toggles))) l.Add(c); else Pushes(c, l); } }
        static Form Home { get { foreach (Form x in Application.OpenForms) if (x is MainForm) return x; return null; } }
        // fenêtre fermée au clavier et que rien n'avait ouverte (journal, bandscope, gestion des amplis) : Windows donnerait le clavier à n'importe quel programme, ou le laisserait au journal, qui est seulement caché
        static void Return() { Form m = Home, n = Control.FromHandle(Desk.Fore()) as Form; if (m != null && m.Visible && Desk.Enabled(m.Handle) && (n == null || !n.Visible)) Desk.Give(m.Handle); }

        // Échap, quand la fenêtre n'en fait rien elle-même : le bouton « Annuler » ou « Fermer », sinon comme sa croix (le journal, l'ampli et le spectre aussi depuis la 2.47). Si le poste émet, l'émission est coupée d'abord, comme dans la fenêtre principale
        public bool Stuck { get { Control a = Inner(F); ComboBox b = a as ComboBox; DataGridView g = Focused(F) as DataGridView; return F.CancelButton == null && !(a is KeyBox) && !(b != null && b.DroppedDown) && !(g != null && g.IsCurrentCellInEditMode); } }
        public void Dismiss()
        {
            if (F.IsDisposed || !F.Visible || Desk.Fore() != F.Handle || Control.MouseButtons != MouseButtons.None) return; INavBusy work = F as INavBusy; Form m = Home; bool air = VoiceForms.StopTx != null && VoiceForms.StopTx();
            if ((work != null && work.NavBusy) || (m != null && !m.Visible && F.Owner == null && !F.Modal)) { if (!air) Voice.Say("Alt F 4 pour fermer cette fenêtre.", Voice.Ask, null, Odd); return; }      // travail en cours, ou journal resté seul : le fermer quitterait le programme
            List<NavStop> l = NavStops();
            foreach (string n in new string[] { "annuler", "fermer", "abandonner", "plus tard", "fin du test", "arrêter l'alerte" }) { NavStop s = l.Find(delegate(NavStop x) { return x is FormStop && x.Role == "bouton" && string.Equals(x.Name.Trim(VoiceLang.Mark), n, StringComparison.OrdinalIgnoreCase); }); if (s != null) { s.Turn(1); return; } }
            if (air || !(F.ControlBox || F.FormBorderStyle == FormBorderStyle.None)) return; F.Close(); if (!F.Visible) Return();      // sans croix ni bouton pour refuser, elle attend la fin d'un travail
        }
        // ------------------------------------------------------------ INavFace
        public Control NavStage { get { return F; } } public Rig NavRig { get { return null; } } public bool NavTaken(Keys k) { INavKeys o = F as INavKeys; return o != null && o.NavOwns(k); } public void NavFocus() { }
        public string NavShow() { return !F.Visible ? VoiceNav.Gone : !Desk.Enabled(F.Handle) ? "fermez d'abord la fenêtre ouverte" : Desk.Fore() == F.Handle || Desk.Front(F.Handle) ? null : "HamRadioLink n'a pas pu passer devant l'autre fenêtre"; }
        // « aller sur… » mène aussi aux choix des menus : le menu s'ouvre là, + lance le choix
        public List<NavStop> NavMore()
        {
            List<NavStop> l = new List<NavStop>(); foreach (Control c in F.Controls) { MenuStrip b = c as MenuStrip; if (b != null && b.Visible && b.Enabled) foreach (ToolStripItem i in b.Items) Choices(b, i as ToolStripMenuItem, new ToolStripMenuItem[0], l); } return l;
        }
        static void Choices(MenuStrip b, ToolStripMenuItem m, ToolStripMenuItem[] path, List<NavStop> l)
        {
            if (m == null || !m.Available || !m.Enabled || !m.HasDropDownItems) return; ToolStripMenuItem[] p = new ToolStripMenuItem[path.Length + 1]; path.CopyTo(p, 0); p[path.Length] = m;
            foreach (ToolStripItem i in m.DropDownItems)
            {
                ToolStripItem t = i; if (!t.Available || !t.CanSelect || t is ToolStripSeparator) continue; string n = VoiceNames.Label(t.Text); if (n.Length == 0 || n.Length > 80) continue;
                NavItem s = new NavItem("m:" + RuntimeHelpers.GetHashCode(t), b, n, null, delegate { b.BeginInvoke(new Action(delegate { foreach (ToolStripMenuItem x in p) x.ShowDropDown(); t.Select(); })); return ""; }); s.Always = s.Opens = true; l.Add(s); Choices(b, t as ToolStripMenuItem, p, l);
            }
        }
        public bool Keying { get { return Inner(F) is KeyBox; } }      // case où l'on tape une combinaison : toutes les touches lui reviennent, sauf celles qui servent à se déplacer (la voix coupée, Tab y est refusé)
        public bool NavTyping(bool tab)
        {
            Control a = Inner(F); if (a is KeyBox) return false; ComboBox b = a as ComboBox; if (b != null && b.DroppedDown) return true; TextBoxBase t = a as TextBoxBase; if (tab) return t != null && t.AcceptsTab && t.Multiline && !t.ReadOnly; if (drawn != null && Focused(F) == held) return false;
            return b != null ? b.DropDownStyle != ComboBoxStyle.DropDownList && (b.Items.Count == 0 || (b.Text.Length > 0 && b.SelectionLength < b.Text.Length)) : t != null && !t.ReadOnly && !(t.Parent is UpDownBase);
        }
        public List<NavStop> NavStops()
        {
            List<NavStop> l = new List<NavStop>(); Dictionary<string, FormStop> names = new Dictionary<string, FormStop>(); Each(F, delegate(Control c, NavStop s)
            {
                if (s == null) return; l.Add(s); FormStop q = s as FormStop, o; if (q == null || q.C is INavColour) return; string n = q.Name; if (!names.TryGetValue(n, out o)) { names[n] = q; return; } if (o != null) { o.Tell(Where(o.C)); names[n] = null; } q.Tell(Where(q.C));      // le premier reçoit aussi sa précision
            }); int m = l.Count == 0 ? 0 : l.Count * 31 + RuntimeHelpers.GetHashCode(l[0].Box) + RuntimeHelpers.GetHashCode(l[l.Count / 2].Box) + RuntimeHelpers.GetHashCode(l[l.Count - 1].Box); if (m != mark) { stale = mark != -1; mark = m; places.Clear(); } return l;      // une autre page est affichée : ses étiquettes sont à suivre aussi
        }
        // ce qui distingue deux éléments de même nom ne change pas tant que la page reste la même : le chercher parmi 200 étiquettes à chaque appui sur Tab coûtait un dixième de seconde
        readonly Dictionary<Control, string> places = new Dictionary<Control, string>(); int mark = -1; bool stale;
        string Where(Control c) { string s; if (!places.TryGetValue(c, out s)) places[c] = s = VoiceNames.Where(c); return s; }
        // une seule voix du début à la fin de la fenêtre : celle de Windows si la voix enregistrée a trop peu de ses mots (la fréquence et les réglages du poste gardent la voix choisie)
        string voice; bool odd; public bool Odd { get { string v = Voice.VoiceId; if (v != voice) { voice = v; odd = Voice.Lacks(NavStops().ConvertAll(delegate(NavStop s) { return VoiceNav.Phrase(s, null, true, true); })); } return odd; } }
        // l'élément qui a le clavier, avec son nom complet
        public NavStop Now() { NavStop h = Here(); if (h == null) return null; List<NavStop> l = NavStops(); int i = l.FindIndex(delegate(NavStop s) { return s.Key == h.Key; }); return i >= 0 ? l[i] : h; }

        // tout ce que la fenêtre montre, dans l'ordre de la touche Tab de Windows (TabIndex, puis ordre d'ajout) : les éléments que l'on atteint, et les textes (s = null)
        delegate void Seen(Control c, NavStop s);
        static void Each(Control p, Seen f)
        {
            INavParts self = p is Form ? p as INavParts : null; if (self != null) { List<NavStop> l = new List<NavStop>(); self.NavParts(l); foreach (NavStop s in l) f(p, s); }      // fenêtre entièrement dessinée (ampli)
            List<Control> cs = new List<Control>(); foreach (Control c in p.Controls) if (c.Visible) cs.Add(c); HashSet<Control> rounds = new HashSet<Control>();
            foreach (Control c in cs.OrderBy(delegate(Control x) { return x.TabIndex; }))
            {
                INavParts q = c as INavParts; if (q != null) { if (c.Enabled) { List<NavStop> l = new List<NavStop>(); q.NavParts(l); foreach (NavStop s in l) f(c, s); } continue; }
                ToolStrip b = c as ToolStrip; if (b != null) { if (c.Enabled) foreach (NavStop s in Bar(b)) f(c, s); continue; } if (c is Label && !(c is LinkLabel)) { f(c, null); continue; }
                if (FormStop.Is(c)) { if (c.Enabled && !rounds.Contains(c)) { FormStop s = FormStop.For(c); if (s.Group != null) foreach (RadioButton r in s.Group) rounds.Add(r); f(c, s); } TabControl t = c as TabControl; if (t != null && t.SelectedTab != null) Each(t.SelectedTab, f); continue; }
                if (c.Controls.Count > 0) Each(c, f);
            }
        }
        // barres de Windows : chaque menu et chaque bouton fait un arrêt, la barre d'état un seul
        static List<NavStop> Bar(ToolStrip b)
        {
            List<NavStop> l = new List<NavStop>(); if (b is StatusStrip)
            {
                NavList more = NavList.Find(b); bool open = more != null && more.Enter != null; NavItem s = new NavItem("b:" + RuntimeHelpers.GetHashCode(b), b, "état", delegate { return StatusText(b) + (open ? ". entrée pour le détail" : ""); }, delegate { return null; }); s.Always = true; if (open) s.Go = delegate { b.BeginInvoke(more.Enter); return ""; };
                if (StatusText(b).Length > 0) l.Add(s); return l;
            }
            foreach (ToolStripItem i in b.Items)
            {
                ToolStripItem t = i; if (!t.Available || !t.Enabled || t is ToolStripSeparator || t is ToolStripLabel) continue; ToolStripDropDownItem d = t as ToolStripDropDownItem; bool menu = d != null && d.HasDropDownItems; string n = VoiceNames.Label(!string.IsNullOrEmpty(t.AccessibleName) ? t.AccessibleName : t.Text.Length > 0 ? t.Text : t.ToolTipText); if (n.Length == 0) continue;
                NavItem s = new NavItem("b:" + RuntimeHelpers.GetHashCode(t), b, n, null, delegate(int dir) { if (dir < 0) return FormStop.Use; if (menu) { b.BeginInvoke(new Action(delegate { d.ShowDropDown(); VoiceBoxes.First(d.DropDown); })); return ""; } b.BeginInvoke(new Action(t.PerformClick)); return "fait"; });
                s.Always = true; s.Part = delegate { return t.Bounds; }; s.Sort = menu ? "menu" : "bouton"; s.Late = !menu; s.Opens = menu || b is MenuStrip; l.Add(s);
            }
            return l;
        }
        static string StatusText(ToolStrip b) { List<string> o = new List<string>(); foreach (ToolStripItem i in b.Items) if (i.Available && i.Text.Trim().Length > 0 && !(i is ToolStripSeparator)) o.Add(VoiceNames.Label(!string.IsNullOrEmpty(i.AccessibleName) ? i.AccessibleName : i.Text)); return string.Join(". ", o.ToArray()); }

        // ------------------------------------------------------------ textes de la fenêtre
        // étiquettes qui ne servent pas de nom à un champ : ce qu'un opérateur voyant lirait d'un coup d'œil
        List<Control> Texts()
        {
            List<Control> t = new List<Control>(); HashSet<Control> used = new HashSet<Control>(); Each(F, delegate(Control c, NavStop s)
            {
                if (s == null) { if (c.Text.Trim().Length > 0 && c.AccessibleName != " ") t.Add(c); return; } FormStop q = s as FormStop; if (q == null) return; Control x = q.Group != null ? q.Group[0] : q.C; string own = q.Group == null && (x is ButtonBase || x is Btn) && VoiceNames.Label(x.Text).Length > 0 ? x.AccessibleName ?? "" : null; if (own == "") return; foreach (int side in new int[] { -1, 0, 1 }) { Label l = side == 0 && (used.Contains(VoiceNames.Near(x, -1))) ? null : VoiceNames.Near(x, side); if (l != null && (own == null || own.IndexOf(VoiceNames.Label(l.Text), StringComparison.OrdinalIgnoreCase) >= 0)) used.Add(l); } if (x is TrackBar) { Label v = VoiceNames.Near(x, 3); if (v != null) used.Add(v); }
            }); t.RemoveAll(delegate(Control c) { return used.Contains(c); }); return t;
        }
        // petite fenêtre (question, avis, avancement) : son texte est dit dès l'ouverture ; celui d'une fenêtre de travail (avec une liste), une seule fois depuis le lancement. Une fenêtre peut aussi donner elle-même ce texte (AccessibleDescription : la fréquence actuelle, dans le pavé)
        static readonly HashSet<string> told = new HashSet<string>();
        public string Intro()
        {
            if (!string.IsNullOrEmpty(F.AccessibleDescription)) return F.AccessibleDescription + ". "; List<NavStop> l = NavStops(); if (l.Count > 8) return ""; StringBuilder b = new StringBuilder(); foreach (Control c in Texts()) { string s = VoiceNames.Loc(c.Text); if (s.Length > 0) b.Append(s).Append(". "); if (b.Length > 400) break; } string t = b.ToString(); return t.Length > 0 && l.Exists(delegate(NavStop s) { return s.Listed; }) && !told.Add(F.GetType().Name + t) ? "" : t;
        }
        // touche « état complet » : la fenêtre entière, dans l'ordre
        public string All()
        {
            StringBuilder b = new StringBuilder(VoiceOrders.Cap(VoiceNames.TitleOf(F)) + ". "); HashSet<Control> free = new HashSet<Control>(Texts()); Each(F, delegate(Control c, NavStop s) { if (b.Length > 1500) return; string t = s != null ? VoiceNav.Phrase(s, null, true, true) : free.Contains(c) ? VoiceNames.Loc(c.Text) : ""; if (t.Length > 0) b.Append(VoiceOrders.Cap(t)).Append(". "); }); return b.ToString();
        }

        // ------------------------------------------------------------ étiquettes qui changent (avancement, résultat, refus) : dites une fois posées
        class Note { public Control C; public Func<string> Get; public string Now, Said; public int At; }      // C : l'élément qui le porte
        readonly List<Note> notes = new List<Note>(); int noteAt;
        void Add(Control c, Func<string> get) { Note n = new Note(); n.C = c; n.Get = get; n.Now = n.Said = get(); notes.Add(n); }
        void Gather(Control p)
        {
            HashSet<Control> own = new HashSet<Control>(); foreach (Control x in p.Controls) if (x is TrackBar) own.Add(VoiceNames.Near(x, 3) ?? x); foreach (Control x in p.Controls)      // own : le nombre à droite d'un curseur est sa valeur, le curseur la dit
            {
                Control c = x; if (own.Contains(c)) continue; if (c is Label) Add(c, delegate { return c.Visible ? c.Text : ""; }); else if (c is StatusStrip) foreach (ToolStripItem y in ((StatusStrip)c).Items) { ToolStripItem i = y; Add(c, delegate { return i.Available ? i.Text : ""; }); } else if (c.Controls.Count > 0 && !(c is DataGridView) && !(c is UpDownBase)) Gather(c);
            }
        }
        public void Base() { stale = false; notes.Clear(); INavNews own = F as INavNews; if (own != null) Add(F, own.NavNews); else Gather(F); noteAt = Environment.TickCount; }
        static string Letters(string s) { StringBuilder b = new StringBuilder(); foreach (char c in s) if (char.IsLetter(c)) b.Append(c); return b.ToString(); }
        // un texte de la fenêtre vient de changer et n'est pas encore dit
        public bool Due { get { return notes.Exists(delegate(Note n) { if (n.C.IsDisposed) return false; string t = n.Get(); return t != n.Said && t.Trim().Length > 0; }); } }
        // petite fenêtre que l'on retrouve : ce qui s'y est affiché pendant qu'une autre était devant (le résultat d'une mesure)
        public string Missed()
        {
            if (notes.Count == 0 || NavStops().Count > 8) return ""; StringBuilder b = new StringBuilder(); foreach (Note n in notes) { if (n.C.IsDisposed) continue; string t = n.Get(); if (t == n.Said || Letters(t) == Letters(n.Said ?? "")) continue; string s = VoiceNames.Loc(t); if (s.Length > 0) b.Append(VoiceOrders.Cap(s)).Append(". "); } return b.ToString();
        }
        // texte à dire, ou null ; asked : l'opérateur vient de taper une touche, un nombre qui change l'intéresse aussi
        public string News(int now, bool asked)
        {
            if (stale) Base(); if (unchecked(now - noteAt) < 300) return null; noteAt = now; string o = null; foreach (Note n in notes)
            {
                if (n.C.IsDisposed) continue; string t = n.Get(); if (t != n.Now) { n.Now = t; n.At = now; continue; } if (t == n.Said || unchecked(now - n.At) < 600) continue; bool digits = Letters(t) == Letters(n.Said ?? ""); n.Said = t; if (t.Trim().Length == 0 || (digits && !asked)) continue; string s = t.Length < 30 ? VoiceNames.Label(t) : VoiceNames.Loc(t); if (s.Length > 0) o = (o == null ? "" : o + ". ") + s;
            }
            return o;
        }
    }

    // écoute du clavier dans toutes les fenêtres, et annonce de ce qui y change
    public sealed class VoiceForms : IMessageFilter
    {
        public const string Kind = "fenetres"; public static Func<bool> StopTx;      // coupe l'émission de tous les postes (fenêtre principale) ; vrai si l'un d'eux émettait
        static bool started, mouse; static int keyAt = unchecked(Environment.TickCount - 100000), ui; static Keys lastKey; static Timer soon;
        public static bool OnUi { get { return System.Threading.Thread.CurrentThread.ManagedThreadId == ui; } }
        public static void Start()
        {
            if (started) return; started = true; ui = System.Threading.Thread.CurrentThread.ManagedThreadId; Application.AddMessageFilter(new VoiceForms()); soon = new Timer(); soon.Interval = 40; soon.Tick += delegate { soon.Stop(); Look(); }; Beat.Add(Look);
        }
        static bool Wants { get { return Voice.On && VoiceWatch.Wants(Kind); } }
        public static bool ByMouse { get { return mouse; } }
        internal static bool Asked(int now) { return !mouse && unchecked(now - keyAt) < 3000; } internal static int KeyAt { get { return keyAt; } }
        // l'opérateur vient de demander quelque chose sans la souris (touche, ordre parlé)
        public static void Typed(Keys k = Keys.None) { mouse = false; acts++; keyAt = Environment.TickCount; lastKey = k; VoiceTwice.Forget(); }

        // ------------------------------------------------------------ touches
        internal static bool Bare(Keys k) { Keys c = k & Keys.KeyCode; return c == Keys.ShiftKey || c == Keys.ControlKey || c == Keys.Menu || c == Keys.LWin || c == Keys.RWin || c == Keys.CapsLock || c == Keys.NumLock; }
        static bool Function(Keys k) { Keys c = k & Keys.KeyCode; return (c >= Keys.F1 && c <= Keys.F24) || (k & (Keys.Control | Keys.Alt)) != 0; }
        public bool PreFilterMessage(ref Message m)
        {
            int w = m.Msg; if (w == 0x201 || w == 0x204 || w == 0x207 || w == 0xA1 || w == 0xA4) { mouse = true; acts++; VoiceTwice.Click(); return false; } if (w != 0x100 && w != 0x104) return false; Keys k = (Keys)(int)m.WParam.ToInt64() | Control.ModifierKeys; if (Bare(k)) return false; return Handle(Control.FromChildHandle(m.HWnd), k, (m.LParam.ToInt64() & 0x40000000L) != 0, m.HWnd);
        }
        // vrai : la voix a pris la touche
        public static bool Handle(Control on, Keys k, bool repeat, IntPtr h)
        {
            Typed(k); Form f = on == null ? null : on.TopLevelControl as Form; if (Voice.On) { object here = VoiceBoxes.Open ?? (object)f; if (VoiceNav.Sign(k) <= 0) VoiceTwice.Other(k); else if (here != null && VoiceTwice.Stray(here, repeat)) return true; if (VoiceBoxes.MenuKey(h, k)) return true; if (k == Keys.Escape && here is ToolStrip) { Soon(); return false; } }      // Échap dans un menu ne ferme que lui
            if (f == null || f is MainForm) { Soon(); return false; }      // la fenêtre principale a ses propres règles
            FormFace w = FormFace.Of(f); if (!w.Keying && !w.NavTaken(k) && (Function(k) || !w.NavTyping(false)) && (VoiceWatch.Key(k, repeat, w) || VoiceCmd.Key(k, false, repeat))) return true; if (!Voice.On) return false; if (k == Keys.Apps || k == (Keys.Shift | Keys.F10)) { if (Menu(w)) return true; }
            if (k == Keys.Escape && !repeat && f is INavAir && StopTx != null && StopTx()) return true; if (k == Keys.Escape && !repeat && !w.NavTaken(k) && w.Stuck) f.BeginInvoke(new Action(w.Dismiss)); DateTimePicker day = on as DateTimePicker; if (k == Keys.Space && day != null && day.ShowCheckBox) { if (!repeat) day.Checked = !day.Checked; Soon(); return true; }
            if (!w.NavTaken(k) && VoiceTwice.Key(w, k, repeat, h)) return true; if (w.Presses(k)) { if (!repeat) VoiceNav.Enter(w); return true; } if (VoiceNav.Key(w, k, repeat)) return true; Soon(); return false;
        }
        static bool Menu(FormFace w) { NavStop s = w.Here(); for (Control c = s != null ? s.Box : w.F; c != null; c = c.Parent) { NavList l = NavList.Find(c); if (l != null && l.Menu != null) { c.BeginInvoke(l.Menu); return true; } INavMenu m = c as INavMenu; if (m != null) { c.BeginInvoke(new Action(m.NavMenu)); return true; } if (c.ContextMenuStrip != null) return false; } return false; }      // un menu de Windows s'ouvre tout seul
        static void Soon() { if (soon == null || !Voice.On) return; soon.Stop(); soon.Start(); }

        // ------------------------------------------------------------ dix fois par seconde, et juste après une touche : qu'est-ce qui a changé ?
        internal static bool Coming { get { IntPtr h = Desk.Fore(); return Wants && front != null && front.IsHandleCreated && h != IntPtr.Zero && h != front.Handle && Control.FromHandle(h) is Form; } }      // une fenêtre vient de s'ouvrir : son titre va être dit
        static Form front, seen; static int seenAt; static bool away = true; static string elKey, elRaw, elText; static int elAt, caret, backAt; static bool dirty, back;
        // un menu vient de se refermer : redire où l'on est, sauf si le choix ouvre une fenêtre
        public static void Back() { back = true; backAt = Environment.TickCount; if (front is MainForm) { boxed = true; homeSaid = Voice.Count; homeName = false; } }
        public static void Reset() { front = seen = null; away = true; elKey = elRaw = elText = null; dirty = boxed = false; homeAt = 0; }
        // un message vient de se refermer : dire où l'on est revenu, sauf si la réponse a fait dire autre chose ou ouvert une fenêtre
        static bool boxed, homeName; static int homeAt, homeSaid;      // homeName : pas de nom après un menu, on n'a pas quitté la fenêtre
        // la fenêtre principale et sa touche choisie ; la touche seule si la voix enregistrée n'a pas ce nom : la phrase entière changerait de voix
        static string Main(bool name) { const string N = "fenêtre de télécommande"; string c = VoiceNav.Chosen(); if (!name || (c.Length > 0 && Voice.Lacks(new string[] { N }))) return c.TrimStart(',', ' '); return N + c; }
        static bool Home(Form f, int now)
        {
            if (boxed) { boxed = false; homeAt = mouse || f != front ? 0 : now == 0 ? 1 : now; } if (homeAt == 0 || f != front || unchecked(now - homeAt) < 800) return false; homeAt = 0; if (Voice.Count != homeSaid || report != null || mouse || !Wants) return false;
            Say(f is MainForm ? Main(homeName) : On(FormFace.Of(f))); return true;
        }
        static void Say(string t) { if (string.IsNullOrEmpty(t)) return; VoiceNav.Cancel(); Voice.Say(VoiceOrders.Cap(t) + (t.EndsWith(".") ? "" : "."), Voice.Ask, null, front != null && !(front is MainForm) && FormFace.Of(front).Odd); }
        public static void Look()
        {
            if (!Voice.On) { if (front != null || !away) Reset(); return; } IntPtr h = Desk.Fore(); if (h == IntPtr.Zero || VoiceBoxes.Menu()) return; int now = Environment.TickCount;
            Form f = Control.FromHandle(h) as Form; if (f == null) { seen = null; if (VoiceBoxes.Box(h)) { boxed = homeName = true; homeSaid = Voice.Count; return; } boxed = false; homeAt = 0; away = true; front = null; return; }
            if (away) { away = false; front = seen = f; seenAt = now; Sync(f); return; }      // retour d'un autre programme : seul Alt + Tab se dit (VoiceWatch)
            if (report != null && f == front && unchecked(now - reportAt) > 700) Say(Report()); if (Home(f, now)) return;
            if (f != front) { if (f != seen) { seen = f; seenAt = now; } if (unchecked(now - seenAt) < 250) return; Form was = front; front = f; Enter(f, was); return; }
            if (!(f is MainForm)) Inside(FormFace.Of(f), now);
        }
        // ce qu'a donné une action qui ferme sa fenêtre (« contact enregistré ») : dit avec la fenêtre qui suit, ou seul s'il n'y en a pas
        static string report, cut; static int reportAt, cutAt, cutAct, acts;      // acts : touches et clics de l'opérateur
        public static void Report(string t, bool weak = false) { if (!Wants || (weak && report != null)) return; report = t; reportAt = Environment.TickCount; }      // weak : seulement si rien de plus précis n'est à dire
        static string Report() { string t = report; report = null; int now = Environment.TickCount; if (t == null || unchecked(now - reportAt) > 5000) return ""; cut = t; cutAt = now; cutAct = acts; return t; }
        static string Before() { string r = Report(); return r.Length > 0 ? VoiceOrders.Cap(r) + ". " : ""; }
        // la fenêtre de derrière a commencé à le dire, puis la fiche suivante s'ouvre toute seule et lui coupe la parole (journal long à relire, PC chargé) : il est redit avec elle (2.50)
        static string Again() { string c = cut; cut = null; return c != null && cutAct == acts && unchecked(Environment.TickCount - cutAt) < 2500 ? VoiceOrders.Cap(c) + ". " : ""; }
        // une autre fenêtre du programme vient de passer devant : son titre, son texte si elle est petite, et l'élément qui a le clavier
        static void Enter(Form f, Form was)
        {
            string missed = f is MainForm || !FormFace.Of(f).Told ? "" : FormFace.Of(f).Missed(); Sync(f); if (!Wants) return; string r = Before(); if (r.Length == 0) r = Again(); if (f is MainForm) { if (!mouse && was != null) Say(r + VoiceOrders.Cap(Main(true))); else if (r.Length > 0) Say(r); return; }
            FormFace w = FormFace.Of(f); bool again = w.Told; w.Told = true; string n = VoiceOrders.Cap(VoiceNames.TitleOf(f)); if (mouse) { if (!again || r.Length > 0) Say(r + (again ? "" : n)); return; } Say(r + (n.Length > 0 ? n + ". " : "") + (again ? missed : w.Intro()) + On(w));
        }
        static string On(FormFace w) { NavStop s = w.Now(); return s != null ? VoiceOrders.Cap(VoiceNav.Phrase(s, null, true, true)) : ""; }
        // Alt + Tab vers une fenêtre qui n'est pas la principale ; told : son titre vient d'être dit dans la liste
        public static void Arrived(Form f, bool told, bool after)      // after : « HamRadioLink » est en train d'être dit, la suite attend son tour
        {
            away = false; front = seen = f; Sync(f); if (f is MainForm) return; FormFace w = FormFace.Of(f); w.Told = true; string s = On(w), n = told ? "" : VoiceNames.TitleOf(f), t = (n.Length > 0 ? n + ". " : "") + s; if (t.Length > 0) Voice.Say(VoiceOrders.Cap(t) + (t.EndsWith(".") ? "" : "."), after ? Voice.Info : Voice.Ask, after ? "arrivee" : null, w.Odd);
        }
        // ce que la fenêtre montre maintenant est connu : seule la suite sera dite
        static void Sync(Form f) { dirty = back = false; elKey = elRaw = elText = null; if (f is MainForm) return; FormFace w = FormFace.Of(f); w.Base(); Known(w); }
        public static void Known(FormFace w) { dirty = false; NavStop s = w.Here(); FormStop q = s as FormStop; elKey = s != null ? s.Key : null; elRaw = q != null ? q.Raw() : null; elText = Typing(q) != null ? q.C.Text : null; caret = Caret(q); told = q != null ? q.State ?? q.Name : null; toldAt = keyAt; }
        static string told; static int toldAt;      // dernier état dit de cet élément, et la touche qui l'a demandé : une liste qui se remplit seule ne le répète pas
        static bool Fed(FormStop q, string a, string b) { return (q.C is ListBox || q.C is ListView) && a != null && b != null && a.EndsWith(":-1") && b.EndsWith(":-1") && !a.StartsWith("0:") && !b.StartsWith("0:"); }
        static TextBoxBase Typing(FormStop q) { TextBoxBase t = q != null ? q.C as TextBoxBase : null; return t != null && !t.ReadOnly && !t.Multiline ? t : null; }
        static int Caret(FormStop q) { TextBoxBase t = q != null ? q.C as TextBoxBase : null; return t != null && t.SelectionLength == 0 ? t.SelectionStart : -1; }

        static void Inside(FormFace w, int now)
        {
            bool asked = Asked(now); if (VoiceNav.Pending(w) || VoiceTwice.Waiting(w)) return; if (back) { if (unchecked(now - backAt) < 400) return; back = false; elKey = null; } NavStop s = w.Here(); FormStop q = s as FormStop; string key = s != null ? s.Key : null, raw = q != null ? q.Raw() : null;
            if (key != elKey) { Known(w); if (asked && Wants && s != null) { Say(Before() + VoiceOrders.Cap(VoiceNav.Phrase(w.Now(), null, true, true))); return; } }      // le clavier est passé ailleurs (Entrée, flèche, ouverture d'une page)
            else if (raw != elRaw) { bool cell = elRaw != null && raw != null && q.CellNow != null && Same(elRaw, raw); if (!Fed(q, elRaw, raw)) { elAt = now; dirty = true; } elRaw = raw; if (cell) { dirty = false; if (asked && Wants) { Say(q.CellNow); return; } } }
            else if (asked && q != null && !dirty && (lastKey == Keys.Left || lastKey == Keys.Right || lastKey == Keys.Home || lastKey == Keys.End)) { int p = Caret(q); if (p >= 0 && p != caret) { caret = p; string t = q.C.Text; Say(p < t.Length ? VoiceNames.Spell(t[p].ToString()) : "fin"); return; } }
            if (dirty && unchecked(now - elAt) >= (Typing(q) != null || (q != null && q.C is ComboBox && raw != null && !raw.StartsWith("#")) ? 700 : 90))
            {
                dirty = false; caret = Caret(q); string was = elText, t = Typing(q) != null ? q.C.Text : null; elText = t; if (asked && Wants)
                {
                    string r = Before(), all = (s.State ?? s.Name) + Note(w, q); if (r.Length == 0 && all == told && toldAt == keyAt) return; told = all; toldAt = keyAt;
                    Say(r + VoiceOrders.Cap(t != null && was != null && t.Length > 14 && was.Length > 0 && t.StartsWith(was, StringComparison.Ordinal) ? VoiceNames.Say(t.Substring(was.LastIndexOf(' ') + 1), "", true) : all)); return;
                }      // texte long : seulement ce qui vient d'être ajouté
            }
            string n = w.News(now, asked && (s == null || s.State == null)); if (n != null && Wants) { VoiceNav.Cancel(); Voice.Say(VoiceOrders.Cap(n) + ".", asked ? Voice.Ask : Voice.Info, "note", w.Odd); }
        }
        static string Note(FormFace w, FormStop q) { INavNote o = w.F as INavNote; string t = o != null && q != null ? o.NavNote(q.C) : null; return string.IsNullOrEmpty(t) ? "" : ". " + t; }
        // même ligne de la liste, autre colonne
        static bool Same(string a, string b) { int i = a.IndexOf(':'), j = b.IndexOf(':'); return i > 0 && i == j && string.CompareOrdinal(a, 0, b, 0, i + 1) == 0 && a.IndexOf(':', i + 1) > 0 && a.Substring(a.LastIndexOf(':')) == b.Substring(b.LastIndexOf(':')); }

        // nouvelle qu'une fenêtre donne elle-même (contact trouvé, enregistré…) : dite seulement si l'opérateur y est
        public static void Tell(Form f, string text) { if (Wants && !string.IsNullOrEmpty(text) && (front == f || Desk.Fore() == (f.IsHandleCreated ? f.Handle : IntPtr.Zero))) Say(text); }
        // touche « état complet » dans une autre fenêtre : la lire en entier
        public static string Whole(FormFace w) { return w.All(); }
    }

    // cadre jaune autour de l'élément choisi, par-dessus n'importe quelle fenêtre : il ne prend ni le clavier ni les clics
    sealed class NavRing : NativeWindow
    {
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, int flags); [DllImport("user32.dll")] static extern int SetWindowRgn(IntPtr h, IntPtr rgn, bool redraw);
        IntPtr owner; Rectangle at; bool shown;
        public void Show(Form f, Rectangle r, int t)
        {
            if (Handle != IntPtr.Zero && owner != f.Handle) DestroyHandle(); if (Handle == IntPtr.Zero) { CreateParams p = new CreateParams(); p.Parent = owner = f.Handle; p.Style = unchecked((int)0x80000000); p.ExStyle = 0x08000000 | 0x20 | 0x80; p.X = r.X; p.Y = r.Y; p.Width = r.Width; p.Height = r.Height; CreateHandle(p); at = Rectangle.Empty; shown = false; }      // fenêtre sans titre, jamais active, absente d'Alt + Tab
            if (shown && at == r) return; if (at.Size != r.Size) using (Region g = new Region(new Rectangle(0, 0, r.Width, r.Height))) using (Graphics x = Graphics.FromHwnd(Handle)) { g.Exclude(new Rectangle(t, t, r.Width - 2 * t, r.Height - 2 * t)); SetWindowRgn(Handle, g.GetHrgn(x), true); }
            SetWindowPos(Handle, IntPtr.Zero, r.X, r.Y, r.Width, r.Height, 0x10 | 0x40 | 0x4 | 0x200); at = r; shown = true;
        }
        public void Hide() { if (shown && Handle != IntPtr.Zero) SetWindowPos(Handle, IntPtr.Zero, 0, 0, 0, 0, 0x80 | 0x10 | 0x1 | 0x2 | 0x4 | 0x200); shown = false; }
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x14) { using (Graphics g = Graphics.FromHdc(m.WParam)) g.Clear(Color.FromArgb(255, 235, 59)); m.Result = (IntPtr)1; return; } if (m.Msg == 0x84) { m.Result = (IntPtr)(-1); return; } if (m.Msg == 0x21) { m.Result = (IntPtr)3; return; } base.WndProc(ref m);
        }
    }
}
