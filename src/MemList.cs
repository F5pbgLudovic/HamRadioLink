using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Mémoires du poste : liste, rappel, modification, enregistrement / restauration de toute la configuration mémoire.
    // La fenêtre (MemListForm) est la même pour toutes les marques ; chaque famille de postes a son « moteur » (MemBackend) qui sait lire, écrire et rappeler un canal :
    //   MemYaesu (MemYaesu.cs, commandes CAT MR / MW / MT / MC), MemIcom (MemIcom.cs, CI-V 1A 00 / 08), MemKenwood (MemKenwood.cs, MR / MW / MC).
    public class MemRec
    {
        public string Pre = "";            // préfixe du canal (bande / banque / groupe : Icom, Kenwood) ; vide pour les Yaesu
        public int Ch, Off, Where = 1, Tone, Shift; public string Tag = "", Mode = "1", Tn = "00", Raw = ""; public long Freq; public bool Rx, Tx;   // Mode = code du mode ; Tn = numéro de tonalité (Yaesu anciens) ; Raw = trame lue (Icom, Kenwood), réécrite telle quelle avec les champs modifiés
        public string Key { get { return Pre + ":" + Ch.ToString("00000"); } }
        public string Pack() { return string.Join(",", new[] { Ch.ToString(), Uri.EscapeDataString(Tag ?? ""), Freq.ToString(), Off.ToString(), Rx ? "1" : "0", Tx ? "1" : "0", Mode, Where.ToString(), Tone.ToString(), Shift.ToString(), Tn, Pre, Raw }); }
        public static MemRec Unpack(string s)
        {
            string[] t = s.Split(','); if (t.Length < 10) return null; MemRec r = new MemRec(); long f;
            try { r.Ch = int.Parse(t[0]); r.Tag = Uri.UnescapeDataString(t[1]); long.TryParse(t[2], out f); r.Freq = f; r.Off = int.Parse(t[3]); r.Rx = t[4] == "1"; r.Tx = t[5] == "1"; r.Mode = t[6]; r.Where = int.Parse(t[7]); r.Tone = int.Parse(t[8]); r.Shift = int.Parse(t[9]); r.Tn = t.Length > 10 ? t[10] : "00"; r.Pre = t.Length > 11 ? t[11] : ""; r.Raw = t.Length > 12 ? t[12] : ""; } catch { return null; }
            return r;
        }
    }

    public abstract class MemBackend
    {
        public Rig Rig; public volatile bool Stop; public string Key;
        public bool HasName = true, HasClar, HasShift = true, HasTone = true; public int NameLen = 12, ChMax = 99, ChMin = 1; public double MaxMHz = 470;
        public string[] Shifts = { "Simplex", "Shift +", "Shift -" }, Tones = { "OFF", "CTCSS ENC/DEC", "CTCSS ENC", "DCS", "PR FREQ", "REV TONE" };
        public List<string[]> Modes = new List<string[]>();   // { code, libellé }
        public string Doc = "";                                // source du format (manuel)
        public abstract IEnumerable<string[]> Scan();           // { préfixe, libellé du groupe } : canaux 1 à ChMax dans chaque préfixe
        public abstract MemRec Read(string pre, int ch);        // null : canal vide ou sans réponse
        public abstract string Write(MemRec r);                 // null : pris par le poste, sinon motif
        public abstract void Recall(MemRec r);
        public abstract string Erase(MemRec r);                 // null : canal vidé (relu vide), sinon motif
        public abstract MemRec Template(string pre, int ch);    // enregistrement neuf (nouvelle mémoire)
        public string ModeName(string code) { foreach (string[] q in Modes) if (q[0] == code) return q[1]; return "?" + code; }
        public string[] Cols(MemRec r)
        {
            string cl = (r.Rx || r.Tx || r.Off != 0) ? (r.Off >= 0 ? "+" : "-") + Math.Abs(r.Off) + " Hz" + (r.Rx ? " RX" : "") + (r.Tx ? " TX" : "") : "";
            return new[] { (r.Pre.Length > 0 ? r.Pre + "-" : "") + r.Ch.ToString("000"), r.Tag, ModeName(r.Mode), r.Freq.ToString("N0"), r.Shift >= 0 && r.Shift < Shifts.Length ? Shifts[r.Shift] : "", r.Tone >= 0 && r.Tone < Tones.Length ? Tones[r.Tone] : "", cl, "Mémoire" };
        }
        public static string Kind(string key)
        {
            key = Radios.Fam(key); if (MemYaesu.Supports(key)) return "yaesu"; if (MemIcom.Supports(key)) return "icom"; if (MemKenwood.Supports(key)) return "kenwood"; return null;
        }
        public static MemBackend For(Rig rig, string key)
        {
            string k = Kind(key), f = Radios.Fam(key); MemBackend b = null; if (k == "yaesu") b = new MemYaesu(rig, f); else if (k == "icom") b = new MemIcom(rig, f); else if (k == "kenwood") b = new MemKenwood(rig, f);
            if (b != null) { b.Rig = rig; b.Key = key; } return b;
        }
    }

    // liste en double tampon : aucun clignotement quand son contenu change
    class FlickerFreeList : ListView
    {
        public FlickerFreeList() { DoubleBuffered = true; SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true); }
    }

    public class MemListForm : Form
    {
        static MemListForm inst;
        // mémoires déjà lues pendant cette session du logiciel (par poste) : une seule lecture au premier affichage, « Relire les mémoires » pour actualiser
        static readonly Dictionary<string, List<MemRec>> cache = new Dictionary<string, List<MemRec>>();
        bool reading; readonly Label wait;
        public static bool Supports(string key) { return MemBackend.Kind(key) != null; }
        public static void Open(Rig rig, Form owner)
        {
            if (inst != null && !inst.IsDisposed) { inst.WindowState = FormWindowState.Normal; inst.BringToFront(); inst.Activate(); return; }
            inst = new MemListForm(rig); inst.Show(owner);
        }

        readonly Rig rig; readonly string key; readonly MemBackend be;
        readonly ListView lv; readonly Label status; readonly Button bRead, bLoad, bEdit, bNew, bSave, bRest, bDel; Thread th;

        public MemListForm(Rig rig)
        {
            this.rig = rig; key = rig.Def != null ? rig.Def.Key : "ftx1"; be = MemBackend.For(rig, key) ?? MemBackend.For(rig, "ftx1");
            AutoScaleMode = AutoScaleMode.None; Text = "Mémoires — " + (rig.Def != null ? rig.Def.Name : ""); StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(1000, 596); MinimumSize = new Size(900, 320); BackColor = Color.FromArgb(58, 58, 58); ForeColor = Color.FromArgb(225, 225, 225); Font = new Font("Segoe UI", 9f);
            Icon = Application.OpenForms.Count > 0 ? Application.OpenForms[0].Icon : null;
            bLoad = Btn("Charger dans le poste", 8, 8, 190, AnchorStyles.Top | AnchorStyles.Left); bLoad.Click += delegate { Recall(); };
            bEdit = Btn("Modifier…", 206, 8, 130, AnchorStyles.Top | AnchorStyles.Left); bEdit.Click += delegate { EditSel(); };
            bNew = Btn("Nouvelle mémoire…", 344, 8, 160, AnchorStyles.Top | AnchorStyles.Left); bNew.Click += delegate { NewMem(); };
            bDel = Btn("Supprimer", 512, 8, 120, AnchorStyles.Top | AnchorStyles.Left); bDel.Click += delegate { DelSel(); };
            lv = new FlickerFreeList { Left = 8, Top = 44, Width = 984, Height = 506, View = View.Details, FullRowSelect = true, GridLines = true, MultiSelect = false, BackColor = Color.Black, ForeColor = Color.FromArgb(225, 225, 225), BorderStyle = BorderStyle.FixedSingle, HideSelection = false, Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right };
            lv.Columns.Add("Canal", 70); lv.Columns.Add("Nom", 140); lv.Columns.Add("Mode", 80); lv.Columns.Add("Fréquence (Hz)", 120, HorizontalAlignment.Right); lv.Columns.Add("Relais", 80);
            lv.Columns.Add("Tonalité", 110); lv.Columns.Add("Clarifier", 120); lv.Columns.Add("Type", 100); Controls.Add(lv);
            wait = new Label { Width = 600, Height = 64, Left = lv.Left + (lv.Width - 600) / 2, Top = lv.Top + (lv.Height - 64) / 2, Anchor = AnchorStyles.None, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 15f, FontStyle.Bold), ForeColor = Color.White, BackColor = Color.FromArgb(30, 90, 160), Text = "Chargement des mémoires en cours, patientez…", Visible = false, BorderStyle = BorderStyle.FixedSingle };
            Controls.Add(wait); wait.BringToFront();
            bSave = Btn("Enregistrer la configuration…", 8, 558, 220, AnchorStyles.Bottom | AnchorStyles.Left); bSave.Click += delegate { SaveConfig(); };
            bRest = Btn("Restaurer une configuration…", 236, 558, 210, AnchorStyles.Bottom | AnchorStyles.Left); bRest.Click += delegate { RestoreConfig(); };
            bRead = Btn("Relire les mémoires", 454, 558, 160, AnchorStyles.Bottom | AnchorStyles.Left); bRead.Click += delegate { ReadAll(); };
            Button close = Btn("Fermer", 892, 558, 100, AnchorStyles.Bottom | AnchorStyles.Right); close.Click += delegate { Close(); };
            status = new Label { Left = 622, Top = 563, Width = 262, Height = 20, Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right, ForeColor = Color.FromArgb(170, 170, 170) }; Controls.Add(status);
            lv.MouseDown += delegate(object s, MouseEventArgs e) { if (e.Button != MouseButtons.Left) return; ListViewItem it = lv.GetItemAt(e.X, e.Y); if (it == null) return; it.Selected = true; BeginInvoke((Action)Recall); };   // à l'appui (le MouseClick du ListView n'arrive pas avec les touchers du téléphone)   // un simple clic (ou un appui sur le téléphone) charge la mémoire
            lv.AccessibleName = "mémoires"; NavList nav = NavList.Of(lv); nav.Row = Spoken; nav.Enter = Recall;
            Shown += delegate { if (!LoadCache()) ReadAll(); }; FormClosed += delegate { be.Stop = true; SaveCache(); inst = null; };
        }
        // voix : « mémoire 12, R 0 F 5 Z Z Z, 145 mégahertz 500, F M » ; Entrée la charge dans le poste, comme un clic
        string Spoken(int i)
        {
            MemRec r = (MemRec)lv.Items[i].Tag; string[] c = be.Cols(r); string s = "mémoire " + (r.Pre.Length > 0 ? VoiceNames.Spell(r.Pre) + ", " : "") + r.Ch, tag = VoiceNames.Say(r.Tag, ""); if (tag.Length > 0) s += ", " + tag; s += ", " + VoiceText.Freq(r.Freq) + ", " + VoiceNames.Say(c[2], "");
            if (r.Shift > 0) s += ", " + VoiceNames.Say(c[4], ""); if (r.Tone > 0) s += ", tonalité " + VoiceNames.Say(c[5], ""); if (r.Rx || r.Tx) s += ", clarifier " + VoiceNames.Say(c[6], ""); return s;
        }
        void SaveCache() { if (reading || lv.Items.Count == 0) return; List<MemRec> l = new List<MemRec>(); foreach (ListViewItem x in lv.Items) l.Add((MemRec)x.Tag); cache[key] = l; }
        bool LoadCache()
        {
            List<MemRec> l; if (!cache.TryGetValue(key, out l) || l.Count == 0) return false;
            lv.BeginUpdate(); lv.Items.Clear(); foreach (MemRec r in l) { ListViewItem it = new ListViewItem(be.Cols(r)); it.Tag = r; lv.Items.Add(it); } lv.EndUpdate();
            status.Text = l.Count + " mémoire(s) (lues au début de la session ; « Relire les mémoires » pour actualiser)."; return true;
        }
        Button Btn(string text, int x, int y, int w, AnchorStyles a)
        {
            Button b = new Button { Text = text, Left = x, Top = y, Width = w, Height = 28, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(78, 78, 78), ForeColor = Color.FromArgb(225, 225, 225), UseVisualStyleBackColor = false, Anchor = a };
            b.FlatAppearance.BorderColor = Color.FromArgb(120, 120, 120); Controls.Add(b); return b;
        }
        void Busy(bool on) { foreach (Button b in new[] { bLoad, bEdit, bNew, bDel, bSave, bRest, bRead }) b.Enabled = !on; }

        void PutRow(MemRec r)
        {
            ListViewItem it = null; foreach (ListViewItem x in lv.Items) if (((MemRec)x.Tag).Key == r.Key) { it = x; break; }
            string[] c = be.Cols(r);
            if (it == null) { it = new ListViewItem(c); it.Tag = r; int pos = 0; while (pos < lv.Items.Count && string.CompareOrdinal(((MemRec)lv.Items[pos].Tag).Key, r.Key) < 0) pos++; lv.Items.Insert(pos, it); }
            else { it.Tag = r; for (int i = 0; i < c.Length && i < it.SubItems.Count; i++) it.SubItems[i].Text = c[i]; }
            it.Selected = true; it.EnsureVisible();
        }
        MemRec Sel() { return lv.SelectedItems.Count > 0 ? (MemRec)lv.SelectedItems[0].Tag : null; }

        // ---- rappel : le canal est chargé dans le poste
        void Recall()
        {
            MemRec r = Sel(); if (r == null) { status.Text = "Choisissez d'abord une mémoire."; return; }
            if (rig.Loading) { status.Text = "Le poste est encore en cours de lecture : rappel non envoyé."; return; }
            be.Recall(r); status.Text = "Mémoire " + be.Cols(r)[0] + " (" + r.Tag + ") chargée dans le poste."; CatLog.Event(key, "mémoire " + r.Key + " rappelée");
        }

        // ---- suppression : le canal est vidé dans le poste, puis relu pour vérifier
        void DelSel()
        {
            MemRec r = Sel(); if (r == null) { status.Text = "Choisissez d'abord une mémoire."; return; }
            if (rig.Loading) { status.Text = "Le poste est encore en cours de lecture."; return; }
            if (MessageBox.Show(this, "Supprimer la mémoire " + be.Cols(r)[0] + (r.Tag != null && r.Tag.Length > 0 ? " (" + r.Tag + ")" : "") + " du poste ?\nCette opération est définitive.", "Mémoires", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            Busy(true); status.Text = "Suppression en cours…"; MemRec rr = r;
            th = new Thread(delegate()
            {
                string err; try { err = be.Erase(rr); } catch (Exception ex) { err = ex.Message; }
                try
                {
                    BeginInvoke((Action)delegate
                    {
                        Busy(false);
                        if (err == null) { foreach (ListViewItem x in lv.Items) if (((MemRec)x.Tag).Key == rr.Key) { lv.Items.Remove(x); break; } status.Text = "Mémoire " + be.Cols(rr)[0] + " supprimée."; }
                        else { status.Text = "Suppression non faite : " + err; MessageBox.Show(this, "Suppression non faite :\n" + err, "Mémoires", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
                    });
                }
                catch { }
            }); th.IsBackground = true; th.Start();
        }

        // ---- modification
        void EditSel() { MemRec r = Sel(); if (r == null) { status.Text = "Choisissez d'abord une mémoire."; return; } Edit(r, false); }
        void NewMem()
        {
            string pre = ""; MemRec cur = Sel(); if (cur != null) pre = cur.Pre; else foreach (string[] g in be.Scan()) { pre = g[0]; break; }
            int free = be.ChMin; bool again = true; while (again) { again = false; foreach (ListViewItem x in lv.Items) { MemRec m = (MemRec)x.Tag; if (m.Pre == pre && m.Ch == free) { free++; again = true; } } }
            MemRec r = be.Template(pre, Math.Min(be.ChMax, free)); if (r == null) { status.Text = "Création impossible sur ce poste."; return; } Edit(r, true);
        }
        void Edit(MemRec src, bool isNew)
        {
            if (rig.Loading) { status.Text = "Le poste est encore en cours de lecture."; return; }
            using (Form f = new Form { Text = isNew ? "Nouvelle mémoire" : "Modifier la mémoire " + be.Cols(src)[0], FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent, ClientSize = new Size(420, 320), MaximizeBox = false, MinimizeBox = false, ShowInTaskbar = false, BackColor = Color.FromArgb(58, 58, 58), ForeColor = Color.FromArgb(225, 225, 225), Font = Font })
            {
                int y = 14; Func<string, Control, Control> row = delegate(string label, Control c) { f.Controls.Add(new Label { Text = label, Left = 12, Top = y + 3, Width = 130 }); c.Left = 150; c.Top = y; f.Controls.Add(c); y += 30; return c; };
                NumericUpDown nc = (NumericUpDown)row("Canal (" + be.ChMin + " à " + be.ChMax + ")", new NumericUpDown { Minimum = be.ChMin, Maximum = be.ChMax, Value = Math.Max(be.ChMin, Math.Min(be.ChMax, src.Ch)), Width = 70 });
                TextBox tn = (TextBox)row("Nom (" + be.NameLen + " caractères)", new TextBox { MaxLength = Math.Max(1, be.NameLen), Text = src.Tag, Width = 150, Enabled = be.HasName, AccessibleName = "nom de la mémoire (" + be.NameLen + " caractères)" });
                TextBox tf = (TextBox)row("Fréquence (MHz)", new TextBox { Text = (src.Freq / 1e6).ToString("0.000000", System.Globalization.CultureInfo.InvariantCulture), Width = 110 });
                ComboBox cm = (ComboBox)row("Mode", new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 110 }); List<string> mi = new List<string>(); foreach (string[] q in be.Modes) { cm.Items.Add(q[1]); mi.Add(q[0]); } int ms = mi.IndexOf(src.Mode); cm.SelectedIndex = ms >= 0 ? ms : 0;
                ComboBox cs = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 110 }; cs.Items.AddRange(be.Shifts); cs.SelectedIndex = Math.Max(0, Math.Min(src.Shift, be.Shifts.Length - 1)); if (be.HasShift) row("Relais", cs);
                ComboBox ct = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 130 }; ct.Items.AddRange(be.Tones); ct.SelectedIndex = Math.Max(0, Math.Min(src.Tone, ct.Items.Count - 1)); if (be.HasTone) row("Tonalité", ct);
                NumericUpDown no = new NumericUpDown { Minimum = -9990, Maximum = 9990, Increment = 10, Value = Math.Max(-9990, Math.Min(9990, src.Off)), Width = 80 }; CheckBox cr = new CheckBox { Checked = src.Rx, Width = 40 }, cx = new CheckBox { Checked = src.Tx, Width = 40 };
                if (be.HasClar) { row("Clarifier (Hz)", no); row("Clarifier RX", cr); row("Clarifier TX", cx); }
                Button ok = new Button { Text = "Enregistrer dans le poste", Left = 130, Top = y + 8, Width = 170, Height = 28, DialogResult = DialogResult.OK }, ca = new Button { Text = "Annuler", Left = 310, Top = y + 8, Width = 96, Height = 28, DialogResult = DialogResult.Cancel };
                f.Controls.Add(ok); f.Controls.Add(ca); f.AcceptButton = ok; f.CancelButton = ca; f.ClientSize = new Size(420, y + 48);
                if (f.ShowDialog(this) != DialogResult.OK) return;
                double mhz; if (!double.TryParse(tf.Text.Trim().Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out mhz) || mhz <= 0 || mhz > be.MaxMHz) { status.Text = "Fréquence illisible ou hors limites (MHz, exemple 145.500 ; au plus " + be.MaxMHz + ")."; return; }
                MemRec r = new MemRec(); r.Pre = src.Pre; r.Raw = src.Raw; r.Ch = (int)nc.Value; r.Tag = tn.Text.Trim(); r.Freq = (long)Math.Round(mhz * 1e6); r.Mode = mi[Math.Max(0, cm.SelectedIndex)]; r.Shift = be.HasShift ? cs.SelectedIndex : src.Shift; r.Tone = be.HasTone ? ct.SelectedIndex : src.Tone; r.Tn = src.Tn; r.Where = 1;
                if (be.HasClar) { r.Off = (int)no.Value; r.Rx = cr.Checked; r.Tx = cx.Checked; } else { r.Off = src.Off; r.Rx = src.Rx; r.Tx = src.Tx; }
                if (isNew || r.Ch != src.Ch) foreach (ListViewItem x in lv.Items) { MemRec m = (MemRec)x.Tag; if (m.Pre == r.Pre && m.Ch == r.Ch && MessageBox.Show(this, "La mémoire " + r.Ch.ToString("000") + " (" + m.Tag + ") existe déjà. La remplacer ?", "Mémoires", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return; }
                Busy(true); status.Text = "Écriture de la mémoire " + r.Ch.ToString("000") + "…";
                new Thread(delegate()
                {
                    string err = null; try { err = be.Write(r); } catch (Exception ex) { err = ex.Message; }
                    MemRec back = null; try { back = be.Read(r.Pre, r.Ch); } catch { }
                    try { BeginInvoke(new Action(delegate { if (back != null) PutRow(back); Busy(false); status.Text = err == null ? "Mémoire " + r.Ch.ToString("000") + " enregistrée dans le poste." : "Attention : " + err; })); } catch { }
                }) { IsBackground = true }.Start();
            }
        }

        // ---- configuration mémoire : instantané nommé de tous les canaux (conservé dans settings.ini), restauration dans le poste
        string SnapKey { get { return "memsnap." + key + "."; } }
        string Ask(string title, string label, string def)
        {
            using (Form f = new Form { Text = title, FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent, ClientSize = new Size(380, 100), MaximizeBox = false, MinimizeBox = false, ShowInTaskbar = false, BackColor = Color.FromArgb(58, 58, 58), ForeColor = Color.FromArgb(225, 225, 225), Font = Font })
            {
                f.Controls.Add(new Label { Text = label, Left = 12, Top = 10, Width = 356 }); TextBox tb = new TextBox { Left = 12, Top = 34, Width = 356, Text = def }; f.Controls.Add(tb);
                Button ok = new Button { Text = "OK", Left = 190, Top = 64, Width = 84, DialogResult = DialogResult.OK }, ca = new Button { Text = "Annuler", Left = 284, Top = 64, Width = 84, DialogResult = DialogResult.Cancel }; f.Controls.Add(ok); f.Controls.Add(ca); f.AcceptButton = ok; f.CancelButton = ca; tb.SelectAll();
                return f.ShowDialog(this) == DialogResult.OK && tb.Text.Trim().Length > 0 ? tb.Text.Trim() : null;
            }
        }
        void SaveConfig()
        {
            if (lv.Items.Count == 0) { status.Text = "Aucune mémoire à enregistrer (lisez d'abord les mémoires)."; return; }
            string nom = Ask("Enregistrer la configuration", "Nom de la configuration mémoire (" + lv.Items.Count + " mémoire(s)) :", "Mémoires " + DateTime.Now.ToString("dd-MM-yyyy HH:mm")); if (nom == null) return;
            List<string> l = new List<string>(); foreach (ListViewItem x in lv.Items) l.Add(((MemRec)x.Tag).Pack());
            int n = Cfg.GetInt(SnapKey + "n", 0); Cfg.Set(SnapKey + n + ".nom", nom); Cfg.Set(SnapKey + n + ".v", string.Join("|", l.ToArray())); Cfg.SetInt(SnapKey + "n", n + 1); Cfg.Save();
            status.Text = "Configuration « " + nom + " » enregistrée (" + l.Count + " mémoire(s)).";
        }
        void RestoreConfig()
        {
            int n = Cfg.GetInt(SnapKey + "n", 0); if (n == 0) { status.Text = "Aucune configuration enregistrée."; return; }
            using (Form f = new Form { Text = "Restaurer une configuration", FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent, ClientSize = new Size(400, 290), MaximizeBox = false, MinimizeBox = false, ShowInTaskbar = false, BackColor = Color.FromArgb(58, 58, 58), ForeColor = Color.FromArgb(225, 225, 225), Font = Font })
            {
                f.Controls.Add(new Label { Text = "Configuration à écrire dans le poste (les mémoires de même numéro sont remplacées) :", Left = 12, Top = 8, Width = 376, Height = 34 });
                ListBox lb = new ListBox { Left = 12, Top = 46, Width = 376, Height = 190, BackColor = Color.Black, ForeColor = Color.FromArgb(225, 225, 225) }; for (int i = 0; i < n; i++) lb.Items.Add(Cfg.Get(SnapKey + i + ".nom", "?")); lb.SelectedIndex = n - 1; f.Controls.Add(lb);
                Button ok = new Button { Text = "Restaurer", Left = 116, Top = 250, Width = 90, DialogResult = DialogResult.OK }, del = new Button { Text = "Supprimer", Left = 212, Top = 250, Width = 90 }, ca = new Button { Text = "Annuler", Left = 308, Top = 250, Width = 80, DialogResult = DialogResult.Cancel };
                del.Click += delegate
                {
                    int i = lb.SelectedIndex; if (i < 0) return; int cnt = Cfg.GetInt(SnapKey + "n", 0);
                    for (int j = i; j < cnt - 1; j++) { Cfg.Set(SnapKey + j + ".nom", Cfg.Get(SnapKey + (j + 1) + ".nom", "")); Cfg.Set(SnapKey + j + ".v", Cfg.Get(SnapKey + (j + 1) + ".v", "")); }
                    Cfg.RemovePrefix(SnapKey + (cnt - 1) + "."); Cfg.SetInt(SnapKey + "n", cnt - 1); Cfg.Save(); lb.Items.RemoveAt(i); if (lb.Items.Count > 0) lb.SelectedIndex = Math.Min(i, lb.Items.Count - 1);
                };
                f.Controls.Add(ok); f.Controls.Add(del); f.Controls.Add(ca); f.AcceptButton = ok; f.CancelButton = ca;
                if (f.ShowDialog(this) != DialogResult.OK || lb.SelectedIndex < 0) return;
                int sel = lb.SelectedIndex; string nom = Cfg.Get(SnapKey + sel + ".nom", "?"); List<MemRec> recs = new List<MemRec>();
                foreach (string s in Cfg.Get(SnapKey + sel + ".v", "").Split('|')) { MemRec r = MemRec.Unpack(s); if (r != null && r.Ch >= be.ChMin && r.Ch <= be.ChMax) recs.Add(r); }
                if (recs.Count == 0) { status.Text = "Configuration vide."; return; }
                if (MessageBox.Show(this, "Écrire " + recs.Count + " mémoire(s) de « " + nom + " » dans le poste ?\nLes mémoires de même numéro seront remplacées.", "Mémoires", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
                if (rig.Loading) { status.Text = "Le poste est encore en cours de lecture."; return; }
                Busy(true);
                new Thread(delegate()
                {
                    int bad = 0, done = 0; string first = null;
                    foreach (MemRec r in recs)
                    {
                        if (be.Stop) break; string err = null; try { err = be.Write(r); } catch (Exception ex) { err = ex.Message; } done++; if (err != null) { bad++; if (first == null) first = err; }
                        int d = done; try { BeginInvoke(new Action(delegate { status.Text = "Restauration… " + d + " / " + recs.Count; })); } catch { }
                    }
                    try { BeginInvoke(new Action(delegate { Busy(false); status.Text = done + " mémoire(s) écrite(s)" + (bad > 0 ? ", " + bad + " non confirmée(s) (" + first + ")" : "") + "."; ReadAll(); })); } catch { }
                }) { IsBackground = true }.Start();
            }
        }

        // ---- lecture de tous les canaux
        void ReadAll()
        {
            if (th != null && th.IsAlive) return; Busy(true); reading = true; wait.Visible = true; wait.BringToFront(); status.Text = "Lecture des mémoires…";
            th = new Thread(delegate()
            {
                int found = 0; List<ListViewItem> got = new List<ListViewItem>();   // la liste affichée reste en place pendant la lecture, puis est remplacée d'un coup (pas de clignotement)
                foreach (string[] g in be.Scan())
                {
                    int none = 0;
                    for (int c = be.ChMin; c <= be.ChMax && !be.Stop; c++)
                    {
                        MemRec r = null; try { r = be.Read(g[0], c); } catch { }
                        if (r == null) { none++; if (none >= 25 && found == 0) break; continue; }   // canal vide ou sans réponse ; 25 échecs de suite sans rien trouver : on arrête ce groupe
                        none = 0; found++; int cc = c; string gl = g[1];
                        ListViewItem it = new ListViewItem(be.Cols(r)); it.Tag = r; got.Add(it); int fnd = found;
                        try { BeginInvoke(new Action(delegate { status.Text = "Lecture… " + gl + " canal " + cc.ToString("000") + " (" + fnd + ")"; })); } catch { }
                    }
                }
                string fin = found + " mémoire(s) lue(s)." + (found == 0 ? " Aucune réponse exploitable : vérifiez la liaison ; format : " + be.Doc + "." : "");
                try
                {
                    BeginInvoke(new Action(delegate
                    {
                        string selKey = Sel() != null ? Sel().Key : null; int top = lv.TopItem != null ? lv.TopItem.Index : 0;
                        lv.BeginUpdate(); lv.Items.Clear(); lv.Items.AddRange(got.ToArray());
                        if (selKey != null) foreach (ListViewItem x in lv.Items) if (((MemRec)x.Tag).Key == selKey) { x.Selected = true; break; }
                        if (top > 0 && top < lv.Items.Count) lv.TopItem = lv.Items[top];
                        lv.EndUpdate(); status.Text = fin; Busy(false); reading = false; wait.Visible = false; if (!be.Stop) SaveCache();
                    }));
                }
                catch { }
            }) { IsBackground = true }; th.Start();
        }

        // image de la fenêtre avec des mémoires d'exemple (--memshot=fichier.png)
        public static void Shot(string path)
        {
            Rig r = new Rig(); MemListForm f = new MemListForm(r); f.StartPosition = FormStartPosition.Manual; f.Location = new Point(-3000, 0); f.Show(); f.be.Stop = true; Application.DoEvents(); Thread.Sleep(400); f.lv.Items.Clear();
            string[] tg = { "R0 F5ZZZ", "TV 430", "OM 7045" }; long[] fr = { 145500000, 433500000, 7045000 }; string[] md = { "4", "4", "2" };
            for (int i = 0; i < 3; i++) { MemRec m = new MemRec(); m.Ch = i + 1; m.Tag = tg[i]; m.Freq = fr[i]; m.Mode = md[i]; m.Shift = i == 0 ? 2 : i == 1 ? 1 : 0; m.Tone = i == 1 ? 1 : 0; m.Off = i == 2 ? 100 : 0; m.Rx = i == 2; ListViewItem it = new ListViewItem(f.be.Cols(m)); it.Tag = m; f.lv.Items.Add(it); }
            f.Busy(false); f.status.Text = "3 mémoire(s) lue(s)."; Application.DoEvents();
            using (Bitmap b = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(b, new Rectangle(0, 0, f.Width, f.Height)); b.Save(path, System.Drawing.Imaging.ImageFormat.Png); }
            f.Close();
        }
    }
}
