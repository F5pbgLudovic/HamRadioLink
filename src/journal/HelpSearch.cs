using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Text;
using System.Windows.Forms;

namespace HamRadioLink.Journal
{
    // Aide > Rechercher une rubrique : index des menus du journal (Fichier à Rotor) + mots-clés ; la liste se resserre à chaque frappe, Entrée / double-clic lance la rubrique.
    public class HelpSearchForm : Form
    {
        class Ent { public string Title, Path, Words; public ToolStripItem Item; }
        readonly List<Ent> all = new List<Ent>(); readonly TextBox tb; readonly ListView lv; readonly Label st; List<Ent> shown = new List<Ent>();

        // mots que l'on peut taper pour retrouver une rubrique dont le texte du menu ne les cite pas (clé = morceau du chemin, comparé sans accent ni majuscule)
        static readonly string[][] Extra = {
            new[] { "services en ligne|online services", "online services qrz.com qrz logbook club log clublog eqsl lotw tqsl hrdlog hrdlog.net qrzcq hamqth world radio league wrl hamqso udp port personnel api cle jeton token mot de passe password identifiant ajouter supprimer service personnalise colonne sent envoye" },
            new[] { "station", "indicatif callsign locator grille gridsquare qth cq itu zone puissance antenne operateur" },
            new[] { "dx cluster", "cluster spot spots telnet filtre pays continent bande mode secours connexion tester" },
            new[] { "colonnes|columns", "colonne largeur affichage masquer afficher ordre width show hide order" },
            new[] { "import adif|importer un adif", "adif adi importer fichier journal file log" },
            new[] { "export adif", "adif adi exporter fichier sauvegarde selection file backup" },
            new[] { "langue|language", "language francais anglais traduction french english translation" },
            new[] { "doublons|duplicates", "doublon dupes duplicate" },
            new[] { "distances", "distance km locator grille" },
            new[] { "incoming", "qrz.com qrz nettoyer liste edge" },
            new[] { "importer / partager|import / share", "reglages exporter partager configuration fichier settings file" },
        };
        // rubriques qui ne sont pas dans un menu (clic droit sur un contact, fenêtres...) : information seulement
        static readonly string[][] Info = {
            new[] { "Sélectionner 4500 contacts vers le passé", "Clic droit sur un contact", "selection selectionner 4500 passe anciens contacts plage envoi hamqso" },
            new[] { "Envoyer la sélection à un service en ligne", "Clic droit sur un contact > Envoyer la sélection à", "envoyer televerser upload qrz.com club log eqsl lotw hrdlog qrzcq hamqth world radio league hamqso tous les services" },
            new[] { "Marquer envoyée / NON envoyée", "Clic droit sur un contact > Marquer", "marquer envoye non envoye sent service etat colonne" },
            new[] { "Envoyer sur le cluster", "Clic droit sur un contact", "spot cluster dx envoyer" },
            new[] { "Supprimer le contact", "Clic droit sur un contact", "supprimer effacer delete contact qso" },
        };

        public HelpSearchForm(MenuStrip ms)
        {
            Text = Tr.T("Rechercher une rubrique"); ClientSize = new Size(760, 520); MinimumSize = new Size(480, 300); StartPosition = FormStartPosition.CenterParent; Font = Ui.Normal; Icon = Ui.AppIcon; ShowInTaskbar = false;
            Label l = new Label { Left = 12, Top = 14, Width = 90, Text = Tr.T("Rechercher :") }; Controls.Add(l);
            tb = new TextBox { Left = 104, Top = 10, Width = 644, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right }; Controls.Add(tb);
            lv = new ListView { Left = 12, Top = 44, Width = 736, Height = 436, View = View.Details, FullRowSelect = true, MultiSelect = false, HideSelection = false, Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right };
            lv.Columns.Add(Tr.T("Rubrique"), 280); lv.Columns.Add(Tr.T("Où la trouver"), 430); Controls.Add(lv);
            st = new Label { Left = 12, Top = 490, Width = 736, Height = 22, Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right }; Controls.Add(st);
            foreach (ToolStripItem it in ms.Items) { ToolStripMenuItem t = it as ToolStripMenuItem; if (t != null && t.Tag as string != "helpsearch") Walk(t, Clean(t.Text), true); }
            foreach (string[] i in Info) { string t0 = Tr.T(i[0]), p0 = Tr.T(i[1]); all.Add(new Ent { Title = t0, Path = p0, Words = Norm(t0 + " " + p0 + " " + i[0] + " " + i[2]) }); }
            tb.TextChanged += (a, b) => Refilter();
            tb.KeyDown += (a, b) =>
            {
                if (b.KeyCode == Keys.Down && lv.Items.Count > 0) { int n = lv.SelectedIndices.Count > 0 ? Math.Min(lv.Items.Count - 1, lv.SelectedIndices[0] + 1) : 0; Select(n); b.Handled = true; }
                else if (b.KeyCode == Keys.Up && lv.Items.Count > 0) { int n = lv.SelectedIndices.Count > 0 ? Math.Max(0, lv.SelectedIndices[0] - 1) : 0; Select(n); b.Handled = true; }
                else if (b.KeyCode == Keys.Enter) { Launch(); b.Handled = b.SuppressKeyPress = true; }
                else if (b.KeyCode == Keys.Escape) { Close(); b.Handled = b.SuppressKeyPress = true; }
            };
            lv.DoubleClick += (a, b) => Launch(); NavList.Of(this).Enter = NavList.Of(lv).Enter = Launch; lv.KeyDown += (a, b) => { if (b.KeyCode == Keys.Enter) { Launch(); b.Handled = b.SuppressKeyPress = true; } };
            Shown += (a, b) => tb.Focus();
            Refilter();
        }
        static string Clean(string s) { return (s ?? "").Replace("&", ""); }
        void Walk(ToolStripMenuItem m, string path, bool top)
        {
            if (m.DropDownItems.Count == 0 || (top && Clean(m.Text) == Clean(Tr.T("Thèmes")))) { all.Add(new Ent { Title = Clean(m.Text), Path = path, Item = m, Words = Words(path) }); return; }
            foreach (ToolStripItem c in m.DropDownItems) { ToolStripMenuItem cm = c as ToolStripMenuItem; if (cm == null || cm.Tag is string || cm.Tag as string == "helpsearch") continue; Walk(cm, path + " > " + Clean(cm.Text), false); }
        }
        static string Words(string path)
        {
            string n = Norm(path), w = n; foreach (string[] e in Extra) if (Array.Exists(e[0].Split('|'), n.Contains)) w += " " + e[1];
            return w;
        }
        static string Norm(string s)
        {
            string d = (s ?? "").ToLowerInvariant().Normalize(NormalizationForm.FormD); StringBuilder sb = new StringBuilder();
            foreach (char c in d) if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
            return sb.ToString();
        }
        void Refilter()
        {
            string[] terms = Norm(tb.Text).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); List<Ent> a = new List<Ent>(), b = new List<Ent>();
            foreach (Ent e in all)
            {
                string t = Norm(e.Title), p = Norm(e.Path), w = e.Words ?? p; bool ok = true, inTitle = true;
                foreach (string x in terms) { if (!(w.Contains(x) || p.Contains(x) || t.Contains(x))) { ok = false; break; } if (!t.Contains(x)) inTitle = false; }
                if (ok) (inTitle ? a : b).Add(e);
            }
            a.AddRange(b); shown = a; lv.BeginUpdate(); lv.Items.Clear();
            foreach (Ent e in a) lv.Items.Add(new ListViewItem(new[] { e.Title, e.Path }));
            lv.EndUpdate(); if (lv.Items.Count > 0) Select(0);
            st.Text = terms.Length == 0 ? Tr.T("Tapez un mot (par exemple qrz.com, adif, cluster) : la liste se resserre à chaque lettre. Entrée ou double-clic = ouvrir la rubrique.") : a.Count + Tr.T(" rubrique(s) trouvée(s). Entrée ou double-clic = ouvrir.");
        }
        void Select(int i) { lv.SelectedIndices.Clear(); lv.SelectedIndices.Add(i); lv.EnsureVisible(i); }
        void Launch()
        {
            if (lv.SelectedIndices.Count == 0) return; Ent e = shown[lv.SelectedIndices[0]];
            if (e.Item == null) { MessageBox.Show(this, e.Path, e.Title); return; }
            ToolStripMenuItem m = e.Item as ToolStripMenuItem;
            if (m != null && m.DropDownItems.Count > 0) { m.ShowDropDown(); return; }
            if (e.Item.Enabled) e.Item.PerformClick();
        }
    }
}
