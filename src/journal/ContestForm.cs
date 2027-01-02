using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace HamRadioLink.Journal
{
    // Réglages du bouton volant Contest (clic droit sur le bouton, ou sur « Contest » dans le menu du journal) : l'activer, choisir ses actions, en ajouter.
    class ContestForm : Form
    {
        readonly Rig rig; readonly RadioDef def; readonly List<Contest.Act> acts; readonly CheckBox on; readonly CheckedListBox list; readonly ComboBox val, what, much, size; readonly Button del; readonly Label note;
        List<KeyValuePair<string, string>> vals = new List<KeyValuePair<string, string>>(), adds = new List<KeyValuePair<string, string>>(), extras; bool filling;
        readonly Color?[] cols = ContestButton.Cols; readonly Swatch[] sw = new Swatch[4]; readonly Look[] seen = new Look[2];
        // aperçu du bouton, avec les couleurs en cours de choix
        class Look : Control
        {
            readonly Color?[] cols; readonly bool on; public Look(Color?[] c, bool o) { cols = c; on = o; Enabled = false; SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); }
            protected override void OnPaint(PaintEventArgs e) { ContestButton.Draw(e.Graphics, ClientRectangle, T.Dpi / 96f, on, true, false, cols, false); }
        }

        public static void Open(IWin32Window owner) { Rig r = Contest.Active != null ? Contest.Active() : null; if (r == null || r.Def == null) { Rig z = new Rig(); z.Def = RadioNow(); r = z; } Ui.ShowFree(new ContestForm(r), owner); }
        static RadioDef RadioNow() { return Radios.ByKey(HamRadioLink.Cfg.Get("radio", "")) ?? Radios.All()[0]; }

        public ContestForm(Rig r)
        {
            rig = r; def = r.Def; acts = Contest.Acts(def); extras = Contest.Extras(def);
            Text = Tr.T("Bouton Contest"); ClientSize = new Size(600, 612); StartPosition = FormStartPosition.CenterParent; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; Font = Ui.Normal; Icon = Ui.AppIcon;
            on = Ui.Chk(this, Tr.T("Activer le bouton Contest"), 14, 12); on.Font = new Font(Ui.Normal, FontStyle.Bold); on.Checked = Contest.Allowed;
            Ui.Lbl(this, Tr.T("Un clic : le bouton passe en rouge (« Prio Phone ») et fait les actions cochées. Second clic, déconnexion ou fermeture de HamRadioLink : les réglages d'avant sont remis."), 12, 36, 576).Height = 36;
            Ui.Lbl(this, Tr.T("Actions pour :") + " " + def.Model, 12, 80, 576);
            list = new CheckedListBox { Left = 14, Top = 104, Width = 572, Height = 164, CheckOnClick = false, IntegralHeight = false, HorizontalScrollbar = true, AccessibleName = Tr.T("Actions") }; Controls.Add(list);
            list.ItemCheck += (s, e) => { if (!filling) acts[e.Index].On = e.NewValue == CheckState.Checked; }; list.SelectedIndexChanged += (s, e) => { if (!filling) Chosen(); };
            Ui.Lbl(this, Tr.T("Valeur de l'action choisie :"), 12, 278); val = Ui.Combo(this, 230, 275, 130, null); val.MaxDropDownItems = 16; val.SelectedIndexChanged += (s, e) => { int i = list.SelectedIndex; if (filling || i < 0 || val.SelectedIndex < 0) return; acts[i].Val = vals[val.SelectedIndex].Value; Fill(i); };
            del = Ui.Btn(this, Tr.T("Supprimer"), 372, 274, 90, 26, (s, e) => { int i = list.SelectedIndex; if (i < 0 || !acts[i].Id.StartsWith("+")) return; acts.RemoveAt(i); Fill(Math.Min(i, acts.Count - 1)); Chosen(); FillAdds(); });
            note = Ui.Lbl(this, "", 12, 306, 576); note.Height = 34; note.ForeColor = SystemColors.GrayText;
            GroupBox g = new GroupBox { Left = 12, Top = 344, Width = 576, Height = 64, Text = Tr.T("Ajouter une action") }; Controls.Add(g);
            Label lw = Ui.Lbl(g, Tr.T("Réglage :"), 10, 24), lm = Ui.Lbl(g, Tr.T("Valeur :"), 314, 24); what = Ui.Combo(g, 76, 24, 230, null); what.MaxDropDownItems = 20; much = Ui.Combo(g, 370, 24, 88, null); much.MaxDropDownItems = 16; much.DropDownWidth = 130; what.DropDownWidth = 340;
            what.SelectedIndexChanged += (s, e) => { much.Items.Clear(); int i = what.SelectedIndex; if (i < 0) return; adds = Contest.Values(rig, extras[i].Key); foreach (KeyValuePair<string, string> p in adds) much.Items.Add(Said(p.Key)); string now = Now(extras[i].Key); int k = adds.FindIndex(p => p.Value == now); much.SelectedIndex = k >= 0 ? k : much.Items.Count > 0 ? 0 : -1; };
            Ui.Btn(g, Tr.T("Ajouter"), 466, 22, 100, 26, (s, e) => { int i = what.SelectedIndex, k = much.SelectedIndex; if (i < 0 || k < 0) return; string id = extras[i].Key; int at = acts.FindIndex(a => a.Id == id); if (at < 0) { acts.Add(new Contest.Act(id, true, adds[k].Value)); at = acts.Count - 1; } else { acts[at].Val = adds[k].Value; acts[at].On = true; } Fill(at); Chosen(); });
            Ui.Lbl(this, Tr.T("Taille du bouton :"), 12, 420); size = Ui.Combo(this, 134, 417, 100, new[] { Tr.T("Petite"), Tr.T("Moyenne"), Tr.T("Grande") }); size.SelectedIndex = Contest.Size;
            Ui.Btn(this, Tr.T("Remettre les actions d'origine"), 372, 416, 214, 28, (s, e) => { acts.Clear(); acts.AddRange(Contest.Origin()); Fill(0); Chosen(); });
            GroupBox h = new GroupBox { Left = 12, Top = 450, Width = 576, Height = 112, Text = Tr.T("Couleurs du bouton") }; Controls.Add(h); Ui.Lbl(h, Tr.T("Arrière-plan"), 130, 18, 100); Ui.Lbl(h, Tr.T("Texte"), 236, 18, 90); string[] said = { "arrière-plan au repos", "texte au repos", "arrière-plan de Prio Phone", "texte de Prio Phone" };
            for (int i = 0; i < 4; i++) { int k = i, y = 40 + i / 2 * 34; if (i % 2 == 0) { Ui.Lbl(h, i == 0 ? Tr.T("Au repos :") : "Prio Phone :", 10, y + 5, 118); seen[i / 2] = new Look(cols, i == 2) { Left = 330, Top = y - 1, Width = 92, Height = 30 }; h.Controls.Add(seen[i / 2]); } sw[i] = new Swatch { Left = i % 2 == 0 ? 130 : 236, Top = y, Width = 84, Height = 28, AccessibleName = said[i] }; sw[i].Click += (s, e) => Pick(k); h.Controls.Add(sw[i]); }
            Ui.Btn(h, Tr.T("Couleurs d'origine"), 434, 73, 132, 28, (s, e) => { for (int i = 0; i < 4; i++) cols[i] = null; Tint(); }); Tint();
            Button ok = Ui.Btn(this, "OK", 408, 572, 84, 28, (s, e) => { Store(); Close(); }); Button no = Ui.Btn(this, Tr.T("Annuler"), 502, 572, 84, 28, (s, e) => Close()); AcceptButton = ok; CancelButton = no;
            FillAdds(); Fill(0); Chosen();
        }
        void Pick(int i) { using (ColorPicker p = new ColorPicker("Contest : " + Tr.T(i % 2 == 0 ? "Arrière-plan" : "Texte"), ContestButton.Shown(cols, i))) if (p.ShowDialog(this) == DialogResult.OK) { cols[i] = p.Result; Tint(); } }
        void Tint() { for (int i = 0; i < 4; i++) { sw[i].Col = ContestButton.Shown(cols, i); sw[i].Invalidate(); } foreach (Look l in seen) l.Invalidate(); }
        public void TestCols(Color?[] c) { for (int i = 0; i < 4; i++) cols[i] = c[i]; Tint(); }      // pour les essais : comme quatre choix dans le sélecteur
        string Now(string id) { if (Contest.Own(def)) return null; Ctl c = def.Find(id.Substring(1)); string v = c != null ? rig.Get(c.Id) : null; return v == null ? null : c.K == Kind.Toggle ? (c.IsOn(v) ? "0" : "1") : v; }      // valeur proposée d'office : la présente, ou l'inverse pour une bascule
        static string Said(string v) { return v == "Marche" || v == "Arrêt" ? Tr.T(v) : v; }
        void FillAdds() { what.Items.Clear(); foreach (KeyValuePair<string, string> p in extras) what.Items.Add(p.Value); if (what.Items.Count > 0) what.SelectedIndex = 0; }
        string Line(Contest.Act a)
        {
            string v = a.Val; KeyValuePair<string, string> p = Contest.Values(rig, a.Id).Find(x => x.Value == a.Val); if (p.Key != null) v = Said(p.Key); string t;
            switch (a.Id)
            {
                case Contest.Soft: t = Tr.T("Logiciel FT8 : arrêter l'émission et les appels automatiques"); break;
                case Contest.Main: t = a.Val == "0" ? Tr.T("Couper le son du récepteur MAIN") : Tr.T("Volume du récepteur MAIN") + " : " + v; break;
                case Contest.Sub: t = Tr.T("Volume du récepteur SUB") + " : " + v; break;
                case Contest.TxB: t = Tr.T("Émission sur le second VFO"); break;
                case Contest.Vox: t = a.Val == "1" ? Tr.T("Mettre le VOX en marche") : Tr.T("Couper le VOX"); break;
                default: t = Contest.NameOf(def, a.Id) + " : " + v; break;
            }
            string no = Contest.Why(def, a.Id); return no == null ? t : t + "  (" + Tr.T(no) + ")";
        }
        void Fill(int sel)
        {
            filling = true; int top = list.TopIndex; list.BeginUpdate(); list.Items.Clear(); foreach (Contest.Act a in acts) list.Items.Add(Line(a), a.On); list.EndUpdate(); if (sel >= 0 && sel < acts.Count) list.SelectedIndex = sel; if (top > 0 && top < acts.Count) list.TopIndex = top; filling = false;
        }
        void Chosen()
        {
            int i = list.SelectedIndex; Contest.Act a = i >= 0 ? acts[i] : null; filling = true; val.Items.Clear(); vals = a == null ? new List<KeyValuePair<string, string>>() : Contest.Values(rig, a.Id); foreach (KeyValuePair<string, string> p in vals) val.Items.Add(Said(p.Key)); val.Enabled = vals.Count > 0; if (a != null) val.SelectedIndex = vals.FindIndex(p => p.Value == a.Val); filling = false; del.Enabled = a != null && a.Id.StartsWith("+");
            note.Text = a == null ? "" : a.Id == Contest.Soft ? Tr.T("Les appels automatiques sont remis au second clic, si le logiciel FT8 relié sait le faire. Sinon, seule son émission est arrêtée.") : a.Id == Contest.Sub && Contest.SubStarts(def) && Contest.Why(def, a.Id) == null ? Tr.T("Le récepteur SUB est aussi mis en marche s'il était arrêté.") : a.Id == Contest.Main && Contest.Why(def, a.Id) != null ? Tr.T("Ce poste n'a qu'un volume : le couper couperait aussi le second VFO.") : a.Id == Contest.Vox && a.Val == "1" ? Tr.T("Attention : avec le VOX en marche, le poste émet dès que le micro entend un son.") : "";
        }
        void Store()
        {
            Contest.SetActs(def, acts); Contest.Size = size.SelectedIndex; ContestButton.Cols = cols; bool was = Contest.Allowed; Contest.Allowed = on.Checked; if (on.Checked && !was) Contest.Shown = true; HamRadioLink.Cfg.Save(); ContestButton.Put(Contest.Allowed && Contest.Shown);
        }
        // « Contest » dans le menu du journal : affiche ou cache le bouton volant ; pas encore activé, ouvre ses réglages
        public static void Menu(IWin32Window owner, bool right)
        {
            if (right || !Contest.Allowed) { Open(owner); return; } Contest.Shown = !ContestButton.Here; HamRadioLink.Cfg.Save(); ContestButton.Put(Contest.Shown);
        }
    }
}
