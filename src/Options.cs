using System;
using System.Collections.Generic;
using System.Linq;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Couleurs de l'interface (reprise du principe d'IC7760Link) : modifiables, mémorisées, appliquées tout de suite
    public static class Theme
    {
        public static readonly string[] Names = { "Arrière-plan général", "Panneaux", "Boutons et champs", "Bordures", "Texte (avant-plan)", "Texte atténué", "Accent (titres, voyants)", "Cyan (infos)", "Rouge (émission, alertes)", "Vert (connexion, OK)", "Bleu", "Verrouillage (cadre rouge)", "(réservé)", "Touche Lock verrouillée", "Voile d'un organe verrouillé", "Touche active (fond)", "Bouton de connexion : connecté (OK)", "Bouton de connexion : perdue / absente", "Valeurs du S-mètre à aiguille (jaune)" };
        static readonly Color[] def; static Theme() { def = Snapshot(); }
        public static Color Get(int i)
        {
            switch (i) { case 0: return T.Bg; case 1: return T.Panel; case 2: return T.Panel2; case 3: return T.Edge; case 4: return T.Text; case 5: return T.Dim; case 6: return T.Amber; case 7: return T.Cyan; case 8: return T.Red; case 9: return T.Green; case 10: return T.Blue; case 11: return T.Lock; case 12: return T.PttBg; case 13: return T.LockBtn; case 14: return T.Veil; case 15: return T.OnBg; case 16: return T.ConnOk; case 17: return T.ConnKo; default: return T.SVal; }
        }
        public static void Set(int i, Color c)
        {
            c = Color.FromArgb(255, c);
            switch (i) { case 0: T.Bg = c; break; case 1: T.Panel = c; break; case 2: T.Panel2 = c; break; case 3: T.Edge = c; break; case 4: T.Text = c; break; case 5: T.Dim = c; break; case 6: T.Amber = c; break; case 7: T.Cyan = c; break; case 8: T.Red = c; break; case 9: T.Green = c; break; case 10: T.Blue = c; break; case 11: T.Lock = c; break; case 12: T.PttBg = c; break; case 13: T.LockBtn = c; break; case 14: T.Veil = c; break; case 15: T.OnBg = c; break; case 16: T.ConnOk = c; break; case 17: T.ConnKo = c; break; default: T.SVal = c; break; }
        }
        public static Color Default(int i) { return def[i]; }
        public static Color[] Snapshot() { Color[] a = new Color[Names.Length]; for (int i = 0; i < a.Length; i++) a[i] = Get(i); return a; }
        public static void Load() { for (int i = 0; i < Names.Length; i++) { int v = Cfg.GetInt("theme." + i, 0); if (i == 14 && (v == Color.FromArgb(255, 255, 140, 20).ToArgb() || v == Color.FromArgb(255, 52, 56, 64).ToArgb())) continue; if (v != 0) Set(i, Color.FromArgb(v)); } }      // 14 : anciens voiles orange / gris, remplacés par le rouge foncé      // 12 : emplacement réservé (non affiché), pour ne pas décaler les couleurs enregistrées
        public static void Save() { for (int i = 0; i < Names.Length; i++) Cfg.SetInt("theme." + i, Get(i).ToArgb()); Cfg.Save(); }
        public static Dictionary<int, Color> Map(Color[] before, Color[] after)
        {
            Dictionary<int, Color> m = new Dictionary<int, Color>(); for (int i = 0; i < before.Length; i++) if (before[i].ToArgb() != after[i].ToArgb() && !m.ContainsKey(before[i].ToArgb())) m[before[i].ToArgb()] = after[i]; return m;
        }
        static Color M(Dictionary<int, Color> m, Color c) { Color r; return m.TryGetValue(c.ToArgb(), out r) ? r : c; }
        public static void Recolor(Control c, Dictionary<int, Color> m)
        {
            if (c.BackColor.A == 255) { Color nb = M(m, c.BackColor); if (nb.ToArgb() != c.BackColor.ToArgb()) c.BackColor = nb; }
            Color nf = M(m, c.ForeColor); if (nf.ToArgb() != c.ForeColor.ToArgb()) c.ForeColor = nf;
            Btn b = c as Btn; if (b != null) b.Accent = M(m, b.Accent);
            foreach (Control ch in c.Controls) Recolor(ch, m);
            c.Invalidate();
        }
    }

    // Fenêtre des paramètres (menu à gauche, page à droite)
    public partial class OptionsDlg : Form
    {
        public event Action<Dictionary<int, Color>> ThemeChanged; public event Action<bool> AllMeters; public event Action UnlockAll; public event Action OpenMonitor, TipsChanged; public event Action ResetAllLocks, VeilChanged, RunUpdate, LookChanged;
        const int UpdId = 11, SearchId = 22; readonly List<string> pnames = new List<string>(); List<int> rowId; int lastRow;
        void SelectId(int id) { int r = rowId.IndexOf(id); if (r >= 0) menu.SelectedIndex = r; }
        readonly Panel page = new Panel(); ListBox menu; List<string[]> sidx; readonly Rig rig; readonly Func<int> lockCount;
        public OptionsDlg(Rig rig, Func<int> lockCount)
        {
            this.rig = rig; this.lockCount = lockCount;
            Text = "Paramètres"; BackColor = T.Bg; ForeColor = T.Text; Font = new Font("Segoe UI", 9f); ClientSize = new Size(940, 580); StartPosition = FormStartPosition.CenterParent; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; ShowInTaskbar = false;
            menu = new ListBox(); menu.SetBounds(0, 0, 300, 580); menu.BackColor = Color.FromArgb(14, 18, 26); menu.ForeColor = T.Text; menu.BorderStyle = BorderStyle.None; menu.Font = new Font("Segoe UI Semibold", 10f); menu.ItemHeight = 28; menu.IntegralHeight = false; Controls.Add(menu);
            foreach (string s in new string[] { "  Couleurs de l'interface", "  Vumètres", "  Réglage molette souris", "  Verrous", "  Commande manuelle", "  Réinitialiser les verrous", "  Journal des commandes", "  Réglages des ports", "  Micro vers le poste", "  Bouton TUNE", "  Alerte ROS", "  Mise à jour", "  Réglage S-mètre puissance et Pmax", "  Réglage autres S-mètres", "  Réglage Width / CONT / RF PWR", "  Touche FT8/FT4", "  Look des boutons", "  Gestion interface Bluetooth", "  Fenêtres survolées", "  Programmes au démarrage", "  Heure de l'ordinateur (GPS FTX-1)", "  Réglages complémentaires IC7760", "  Rechercher un réglage…", "  Log de dépannage", "  Raccourcis", "  Paramètres auto USB/LSB", "  Voix", "  Ordres parlés" }) pnames.Add(s.Trim());
            {   // ordre alphabétique ; « Mise à jour » est mise à part tout en bas, après une ligne vide (rowId : ligne du menu -> numéro de page, -1 = ligne vide)
                List<int> ids = new List<int>(); for (int k = 0; k < pnames.Count; k++) if (k != UpdId) ids.Add(k);
                ids.Sort(delegate(int a, int b) { return string.Compare(pnames[a], pnames[b], System.Globalization.CultureInfo.GetCultureInfo("fr-FR"), System.Globalization.CompareOptions.IgnoreCase); });
                ids.Add(-1); ids.Add(UpdId); rowId = ids;
                foreach (int k in ids) menu.Items.Add(k < 0 ? "" : "  " + pnames[k]);
            }
            menu.SelectedIndexChanged += delegate { if (menu.SelectedIndex < 0) return; int pid = rowId[menu.SelectedIndex]; if (pid < 0) { menu.SelectedIndex = lastRow; return; } lastRow = menu.SelectedIndex; ShowPage(pid); };
            FormClosed += delegate { Cfg.Save(); };
            page.SetBounds(310, 0, 630, 580); Controls.Add(page); { int op; SelectId(int.TryParse(Environment.GetEnvironmentVariable("HRL_OPTPAGE"), out op) ? op : rowId[0]); }
        }
        public Action<int> OpenIc; public Func<bool> IcActive;
        // page quittée : ses éléments sont libérés avec leurs minuteurs et leurs abonnements (Controls.Clear les gardait en mémoire), un peu après, car c'est parfois l'un d'eux qui vient d'être cliqué
        void Wipe()
        {
            Control[] old = new Control[page.Controls.Count]; page.Controls.CopyTo(old, 0); page.Controls.Clear(); if (old.Length == 0) return;
            Action free = delegate { foreach (Control c in old) { try { c.Dispose(); } catch { } } }; if (IsHandleCreated) BeginInvoke(free); else free();
        }
        // Raccourcis clavier : l'opérateur remplit lui-même la case en face de chaque commande (aucune combinaison fournie)
        void ShortPage()
        {
            Wipe(); RadioDef d = rig != null ? rig.Def : null;
            Head("Raccourcis", "Cliquez dans la case en face d'une commande, puis tapez la combinaison voulue (par exemple Ctrl + F5). Retour arrière ou Suppr = effacer. Actif quand HamRadioLink est devant (ordres parlés : partout). Les touches du poste valent pour le poste affiché" + (d != null ? " (" + d.Name + ")." : "."));
            Label msg = new Label(); msg.SetBounds(6, 96, 610, 20); msg.ForeColor = T.Red; page.Controls.Add(msg);
            Panel sp = new Panel(); sp.SetBounds(6, 120, 612, 450); sp.AutoScroll = true; sp.BackColor = T.Panel; page.Controls.Add(sp);
            List<Shortcuts.Cmd> all = Shortcuts.Fixed(); all.AddRange(Shortcuts.ForRig(d)); string cat = null; int y = 4;
            foreach (Shortcuts.Cmd c in all)
            {
                if (c.Cat != cat) { cat = c.Cat; Label h = new Label(); h.Text = cat; h.Font = new Font("Segoe UI Semibold", 10f); h.ForeColor = T.Amber; h.SetBounds(4, y + 4, 580, 22); sp.Controls.Add(h); y += 30; }
                Shortcuts.Cmd cc = c; Label l = new Label(); l.Text = c.Label; l.ForeColor = T.Text; l.SetBounds(12, y + 3, 330, 22); sp.Controls.Add(l);
                KeyBox kb = new KeyBox(); kb.SetBounds(348, y, 170, 26); kb.BackColor = T.Panel2; kb.ForeColor = T.Cyan; kb.Show(Shortcuts.Get(d, cc.Id)); kb.RightCtrl = cc.Id == VoiceCmd.KeyId; sp.Controls.Add(kb);
                kb.Accept = delegate(Keys k) { if (Shortcuts.Reserved(k)) return "Cette touche seule reste réservée (flèches, Échap, Tab, Entrée, Espace) : ajoutez Ctrl, Alt ou Maj."; string u = Shortcuts.UsedBy(d, k, cc.Id); return u != null ? "Combinaison déjà utilisée par : " + u : null; };
                kb.Refused = delegate(string why) { msg.Text = why; };
                kb.Changed = delegate(Keys k) { msg.Text = ""; Shortcuts.Set(d, cc.Id, k); };
                Button x = new Button(); x.Text = "Effacer"; x.SetBounds(524, y, 70, 26); x.FlatStyle = FlatStyle.Flat; x.BackColor = T.Panel2; x.ForeColor = T.Text; x.FlatAppearance.BorderColor = T.Edge; x.Click += delegate { msg.Text = ""; kb.Show(Keys.None); Shortcuts.Set(d, cc.Id, Keys.None); }; sp.Controls.Add(x);
                y += 32;
            }
        }
        // Paramètres auto USB/LSB : ce que HamRadioLink règle une fois quand le poste passe en USB / LSB, change de bande ou quand on reclique sur USB / LSB (moteur : RigAuto.cs)
        void AutoSsbPage()
        {
            Wipe(); RadioDef d = rig != null ? rig.Def : null;
            Head("Paramètres auto USB/LSB", "Cochez ce qui s'active tout seul, une seule fois, dès que le poste passe en USB ou en LSB, change de bande, ou quand vous recliquez sur USB ou LSB (même si le mode est déjà celui-là). Ce n'est pas une surveillance : après ce réglage, vous gardez la main.");
            Label nm = Lbl(d != null ? "Poste : " + d.Name + " (les réglages sont propres à chaque poste)" : "Aucun poste", 6, 96, 600); nm.ForeColor = T.Cyan;
            int y = 130; int n = 0;
            string[] lab = { "COMP / MIC EQ", "DNR", "CONT", "DNF", "Bande passante d'émission (TX BPF)" };
            string[] tip = { "Active le compresseur et l'égaliseur du micro ensemble (FT-2000 : PR1). Sur le FTdx5000, PROC et MIC EQ partagent une commande : seul PROC est activé.", "Réducteur de bruit numérique.", "Contour.", "Filtre notch numérique automatique.", "Choix du filtre passe-bande d'émission, appliqué s'il est différent de celui du poste." };
            ToolTip tt = new ToolTip();
            for (int i = 0; i < AutoSsb.Ids.Length; i++)
            {
                string id = AutoSsb.Ids[i]; if (d == null || !AutoSsb.Has(d, id)) continue; n++;
                string k = AutoSsb.Key(d, id); RadioDef dd = d;
                Label l = Lbl(lab[i], 6, y + 3, 250); tt.SetToolTip(l, tip[i]);
                CheckBox cb = new CheckBox(); cb.SetBounds(262, y, 24, 24); cb.ForeColor = T.Text; cb.Checked = Cfg.GetBool(k, false); page.Controls.Add(cb); tt.SetToolTip(cb, tip[i]);
                string kk = k; cb.CheckedChanged += delegate { Cfg.SetBool(kk, cb.Checked); Cfg.Save(); };
                if (id == "bpf")
                {
                    ComboBox bc = new ComboBox(); bc.DropDownStyle = ComboBoxStyle.DropDownList; bc.SetBounds(300, y, 130, 24); bc.BackColor = T.Panel2; bc.ForeColor = T.Text;
                    List<Item> its = AutoSsb.BpfItems(dd); foreach (Item it in its) bc.Items.Add(it.Label);
                    string cur = Cfg.Get(AutoSsb.Key(dd, "bpfv"), ""); int ix = its.FindIndex(delegate(Item it) { return it.Code == cur; }); if (ix < 0) { ix = Math.Min(1, its.Count - 1); Cfg.Set(AutoSsb.Key(dd, "bpfv"), its[ix].Code); Cfg.Save(); }
                    bc.SelectedIndex = ix; page.Controls.Add(bc);
                    bc.SelectedIndexChanged += delegate { if (bc.SelectedIndex >= 0) { Cfg.Set(AutoSsb.Key(dd, "bpfv"), its[bc.SelectedIndex].Code); Cfg.Save(); } };
                }
                y += 38;
            }
            if (n == 0) { Label none = Lbl("Ce poste n'a aucune de ces fonctions : rien à régler ici.", 6, y, 600); none.ForeColor = T.Dim; }
        }
        // réglages propres à l'IC-7760 (ses 5 pages d'options), ouverts depuis cette roue dentée commune
        void IcPage()
        {
            Wipe(); page.AutoScroll = false;
            Head("Réglages complémentaires IC7760", "Couleurs du waterfall et de l'interface, réglages avancés du poste, monitoring CI-V de la fenêtre IC-7760." + (IcActive != null && IcActive() ? "" : "\nLe poste actif n'est pas l'IC-7760 : choisissez-le dans la liste Radio."));
            string[] nm = { "Couleurs du waterfall", "Couleurs de l'interface", "Réglages avancés du poste", "Monitoring et détection CI-V" };
            for (int i = 0; i < nm.Length; i++)
            {
                int k = i; Button b = new Button(); b.Text = nm[i]; b.SetBounds(6, 110 + i * 46, 320, 36); b.FlatStyle = FlatStyle.Flat; b.BackColor = T.Panel2; b.ForeColor = T.Text; b.FlatAppearance.BorderColor = T.Edge;
                b.Enabled = OpenIc != null && IcActive != null && IcActive(); b.Click += delegate { if (OpenIc != null) OpenIc(k); }; page.Controls.Add(b);
            }
            // son de la liaison réseau Icom (pris en compte à la prochaine connexion)
            Label sh = Lbl("Son par le LAN Icom", 6, 300, 300); sh.Font = new Font("Segoe UI Semibold", 11f); sh.ForeColor = T.Amber;
            CheckBox ca = new CheckBox(); ca.Text = "Détection auto : LAN = son par le réseau, USB = carte son"; ca.SetBounds(6, 328, 600, 24); ca.ForeColor = T.Text; ca.Checked = Cfg.GetBool("iclan.auto", true); page.Controls.Add(ca); ca.CheckedChanged += delegate { Cfg.SetBool("iclan.auto", ca.Checked); Cfg.Save(); try { IcomLanAudio.Refresh(); } catch { } };
            CheckBox cr = new CheckBox(); cr.Text = "Son du poste par le LAN (réception)"; cr.SetBounds(6, 354, 400, 24); cr.ForeColor = T.Text; cr.Checked = Cfg.GetBool("iclan.audio", true); page.Controls.Add(cr); cr.CheckedChanged += delegate { Cfg.SetBool("iclan.audio", cr.Checked); Cfg.Save(); };
            CheckBox ct = new CheckBox(); ct.Text = "Micro du PC vers le poste par le LAN (émission)"; ct.SetBounds(6, 380, 400, 24); ct.ForeColor = T.Text; ct.Checked = Cfg.GetBool("iclan.txaudio", true); page.Controls.Add(ct); ct.CheckedChanged += delegate { Cfg.SetBool("iclan.txaudio", ct.Checked); Cfg.Save(); };
            Lbl("Niveau du micro (%)", 6, 410, 200); NumericUpDown cg = Num(1m, 200m, 5m, 0, Math.Max(1, Math.Min(200, Cfg.GetInt("iclan.txgain", 50))), 210, 408, 70); cg.ValueChanged += delegate { Cfg.SetInt("iclan.txgain", (int)cg.Value); Cfg.Save(); };
            LanCombo("Sortie du son reçu", false, "iclan.outid", "iclan.outname", "Sortie par défaut de Windows", 438);
            LanCombo("Micro envoyé au poste", true, "iclan.micid", "iclan.micname", "Celui de « Micro vers le poste » (clic droit sur PTT)", 466);
            CheckBox cle = new CheckBox(); cle.Text = "Octets du son inversés (à cocher si l'on n'entend qu'un souffle)"; cle.SetBounds(6, 494, 600, 24); cle.ForeColor = T.Text; cle.Checked = Cfg.GetBool("iclan.le", false); page.Controls.Add(cle); cle.CheckedChanged += delegate { Cfg.SetBool("iclan.le", cle.Checked); Cfg.Save(); };
            CheckBox cap = new CheckBox(); cap.Text = "Le bouton AF règle le volume du son LAN sur le PC (le poste n'est pas touché)"; cap.SetBounds(6, 520, 600, 24); cap.ForeColor = T.Text; cap.Checked = Cfg.GetBool("iclan.afpc", false); page.Controls.Add(cap); cap.CheckedChanged += delegate { Cfg.SetBool("iclan.afpc", cap.Checked); Cfg.Save(); };
            Label cs = Lbl(IcomLanAudio.Describe(IcActive != null && IcActive()), 6, 550, 590); cs.ForeColor = T.Dim; cs.Height = 52;
            System.Windows.Forms.Timer lt = new System.Windows.Forms.Timer(); lt.Interval = 1000; lt.Tick += delegate { if (cs.Parent == null || cs.IsDisposed) { lt.Stop(); lt.Dispose(); return; } cs.Text = IcomLanAudio.Describe(IcActive != null && IcActive()); }; lt.Start();
            page.AutoScroll = true; page.AutoScrollMinSize = new Size(0, 610);
        }
        // liste déroulante d'une entrée ou d'une sortie son de Windows (réglage id + nom dans settings.ini) ; l'étiquette, devant la liste à l'écran, s'arrête avant elle
        ComboBox LanCombo(string label, bool capture, string kId, string kName, string dflt, int y, int x = 210, int w = 400)
        {
            Lbl(label, 6, y + 3, x - 10); ComboBox cb = new ComboBox(); cb.DropDownStyle = ComboBoxStyle.DropDownList; cb.SetBounds(x, y, w, 24); List<string> ids = new List<string>(); ids.Add(""); cb.Items.Add(dflt);
            try { foreach (AudioEndpoints.Endpoint e in AudioEndpoints.All()) { if (e.Capture != capture) continue; ids.Add(e.Id); cb.Items.Add(e.FullName ?? e.Name ?? e.Id); } } catch { }
            string cur = Cfg.Get(kId, ""); int ix = ids.IndexOf(cur); if (ix < 0 && cur.Length > 0) { ids.Add(cur); cb.Items.Add(Cfg.Get(kName, cur) + " (absent)"); ix = ids.Count - 1; }
            cb.SelectedIndex = Math.Max(0, ix); page.Controls.Add(cb);
            cb.SelectedIndexChanged += delegate { int k = cb.SelectedIndex; if (k < 0) return; Cfg.Set(kId, ids[k]); Cfg.Set(kName, k == 0 ? "" : cb.Items[k].ToString()); Cfg.Save(); }; return cb;
        }
        void ShowPage(int i)
        {
            page.AutoScroll = false; page.AutoScrollMinSize = Size.Empty; page.AutoScrollPosition = Point.Empty;
            switch (i) { case 7: PortsPage(); break; case 8: MicPage(); break; case 9: TunePage(); break; case 10: RosPage(); break; case 11: UpdatePage(); break; case 12: ScalePage(); break; case 13: OtherScalePage(); break; case 14: KnobScalePage(); break; case 15: Ft8Page(); break; case 16: LookPage(); break; case 17: BtPage(); break; case 18: TipsPage(); break; case 19: StartPage(); break; case 20: GpsTimePage(); break; case 21: IcPage(); break; case 22: SearchPage(); break; case 23: DiagPage(); break; case 24: ShortPage(); break; case 25: AutoSsbPage(); break; case 26: VoicePage(); break; case 27: VoiceCmdPage(); break; case 1: Meters(); break; case 2: Wheel(); break; case 3: Locks(); break; case 4: Manual(); break; case 5: ResetLocks(); break; case 6: LogPage(); break; default: Colors(); break; }
        }
        // Recherche d'un réglage : l'index est fabriqué une fois en construisant chaque page (textes des étiquettes, boutons et cases)
        static string SNorm(string t) { if (t == null) return ""; string d = t.ToLowerInvariant().Normalize(System.Text.NormalizationForm.FormD); System.Text.StringBuilder b = new System.Text.StringBuilder(); foreach (char ch in d) if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch) != System.Globalization.UnicodeCategory.NonSpacingMark) b.Append(ch); return b.ToString(); }
        void SHarvest(Control c, int pi, string pn)
        {
            foreach (Control k in c.Controls)
            {
                if ((k is Label || k is Button || k is CheckBox || k is RadioButton || k is GroupBox) && k.Text != null && k.Text.Trim().Length > 1) sidx.Add(new string[] { pi.ToString(), pn, k.Text.Replace("\r", " ").Replace("\n", " ").Trim() });
                if (k.HasChildren) SHarvest(k, pi, pn);
            }
        }
        void SBuild()
        {
            sidx = new List<string[]>(); page.SuspendLayout();
            for (int i = 0; i < pnames.Count; i++)
            {
                if (i == SearchId) continue;
                string pn = pnames[i]; sidx.Add(new string[] { i.ToString(), pn, "" });
                try { ShowPage(i); SHarvest(page, i, pn); } catch { }
            }
            Wipe(); page.ResumeLayout();
        }
        void SearchPage()
        {
            if (sidx == null) { Cursor.Current = Cursors.WaitCursor; SBuild(); Cursor.Current = Cursors.Default; }
            Wipe(); page.AutoScroll = false; page.AutoScrollMinSize = Size.Empty; page.AutoScrollPosition = Point.Empty;
            Head("Rechercher un réglage", "Tapez un mot : les réglages correspondants s'affichent au fil de la frappe, avec le menu qui les contient. Cliquez sur une ligne (ou Entrée) pour ouvrir ce menu.");
            TextBox tb = new TextBox(); tb.SetBounds(6, 100, 586, 26); tb.Font = new Font("Segoe UI", 11f); tb.BackColor = T.Panel2; tb.ForeColor = T.Text; tb.BorderStyle = BorderStyle.FixedSingle; page.Controls.Add(tb);
            ListBox lb = new ListBox(); lb.SetBounds(6, 136, 586, 430); lb.BackColor = Color.FromArgb(14, 18, 26); lb.ForeColor = T.Text; lb.BorderStyle = BorderStyle.FixedSingle; lb.IntegralHeight = false; lb.ItemHeight = 20; page.Controls.Add(lb);
            List<string[]> res = new List<string[]>();
            Action refresh = delegate
            {
                string[] w = SNorm(tb.Text).Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); res.Clear(); lb.BeginUpdate(); lb.Items.Clear();
                foreach (string[] e in sidx)
                {
                    if (res.Count >= 300) break; string h = " " + System.Text.RegularExpressions.Regex.Replace(SNorm(e[1] + " " + e[2]), "[^a-z0-9]+", " "); bool ok = true; foreach (string x in w) if (h.IndexOf(" " + x, StringComparison.Ordinal) < 0) { ok = false; break; }
                    if (!ok || (w.Length > 0 && e[0] == "22") || (w.Length == 0 && e[2].Length > 0)) continue;
                    res.Add(e); string t = e[2].Length > 85 ? e[2].Substring(0, 85) + "…" : e[2]; lb.Items.Add(e[2].Length == 0 ? e[1] : e[1] + "   ›   " + t);
                }
                lb.EndUpdate();
            };
            Action<int> go = delegate (int n)
            {
                if (n < 0 || n >= res.Count) return; string[] e = res[n]; string want = e[2]; SelectId(int.Parse(e[0]));
                if (want.Length == 0) return; Control f = null; Action<Control> find = null; find = delegate (Control c) { foreach (Control k in c.Controls) { if (f == null && k.Text != null && k.Text.Replace("\r", " ").Replace("\n", " ").Trim() == want) f = k; if (f == null && k.HasChildren) find(k); } };
                find(page); if (f == null) return; try { page.ScrollControlIntoView(f); if (f.CanFocus) f.Focus(); } catch { }
                Color bc = f.BackColor, fc = f.ForeColor; int cnt = 0; System.Windows.Forms.Timer bl = new System.Windows.Forms.Timer(); bl.Interval = 220;
                bl.Tick += delegate { cnt++; if (cnt > 6 || f.IsDisposed) { bl.Stop(); bl.Dispose(); if (!f.IsDisposed) { f.BackColor = bc; f.ForeColor = fc; } return; } if (cnt % 2 == 1) { f.BackColor = T.Amber; f.ForeColor = Color.Black; } else { f.BackColor = bc; f.ForeColor = fc; } };
                bl.Start();
            };
            tb.TextChanged += delegate { refresh(); };
            tb.KeyDown += delegate (object o, KeyEventArgs ke) { if (ke.KeyCode == Keys.Enter) { ke.SuppressKeyPress = true; go(lb.SelectedIndex >= 0 ? lb.SelectedIndex : 0); } else if (ke.KeyCode == Keys.Down && lb.Items.Count > 0) { ke.Handled = true; lb.Focus(); if (lb.SelectedIndex < 0) lb.SelectedIndex = 0; } };
            lb.KeyDown += delegate (object o, KeyEventArgs ke) { if (ke.KeyCode == Keys.Enter) { ke.SuppressKeyPress = true; go(lb.SelectedIndex); } };
            lb.MouseUp += delegate (object o, MouseEventArgs me) { int n = lb.IndexFromPoint(me.Location); if (n >= 0) go(n); };
            string pre = Environment.GetEnvironmentVariable("HRL_OPTSEARCH"); if (!string.IsNullOrEmpty(pre)) tb.Text = pre; else refresh();
            tb.Select();
        }
        internal void TestPage(int i) { SelectId(i); } internal List<string> TestNames { get { return pnames; } } internal Panel TestShow(int i) { ShowPage(i); return page; }
        internal void TestScroll(int y) { page.AutoScrollPosition = new Point(0, y); page.Invalidate(true); }
        Label Head(string t, string sub) { Label h = new Label(); h.Text = t; h.Font = new Font("Segoe UI Semibold", 12f); h.ForeColor = T.Amber; h.SetBounds(6, 8, 400, 26); page.Controls.Add(h); Label d = new Label(); d.Text = sub; d.SetBounds(6, 38, 586, 52); page.Controls.Add(d); return d; }
        Button Mk(string t, int x, int y, int w) { Button b = new Button(); b.Text = t; b.SetBounds(x, y, w, 30); b.FlatStyle = FlatStyle.Flat; b.BackColor = T.Panel2; b.ForeColor = T.Text; b.FlatAppearance.BorderColor = T.Edge; page.Controls.Add(b); return b; }
        Color Ask(Color c, string title) { using (IC7760.ColorPickForm f = new IC7760.ColorPickForm(c, title)) return f.ShowDialog(this) == DialogResult.OK ? f.Result : c; }
        // bouton « Choisir le micro… » + rappel de la configuration actuelle juste en dessous (mis à jour à la fermeture du menu)
        void MicBlock(int y) { MicBlock(y, true); }
        void MicBlock(int y, bool state)
        {
            Button b = Mk("Choisir le micro, la carte son, activer…", 6, y, 300);
            Label cur = new Label(); cur.SetBounds(6, y + 36, 720, 66); cur.ForeColor = T.Amber; cur.Text = MicRoute.Summary(state); page.Controls.Add(cur);
            b.Click += delegate { ContextMenuStrip m = new ContextMenuStrip(); m.BackColor = T.Panel2; m.ForeColor = T.Text; MicRoute.AddItems(m); if (m.Items.Count > 0 && m.Items[0] is ToolStripSeparator) m.Items.RemoveAt(0); if (!state && m.Items.Count > 0) m.Items.RemoveAt(0); m.Closed += delegate { cur.Text = MicRoute.Summary(state); }; m.Show(b, new Point(0, b.Height)); };
        }
        // page Bouton TUNE : le choix de la carte son d'émission du poste, rien d'autre
        void CardBlock(int y)
        {
            Button b = Mk("Choisir la carte son d'émission…", 6, y, 300);
            Label cur = new Label(); cur.SetBounds(6, y + 36, 720, 26); cur.ForeColor = T.Amber; cur.Text = MicRoute.CardSummary(); page.Controls.Add(cur);
            b.Click += delegate { ContextMenuStrip m = new ContextMenuStrip(); m.BackColor = T.Panel2; m.ForeColor = T.Text; MicRoute.AddCardsOnly(m); m.Closed += delegate { cur.Text = MicRoute.CardSummary(); }; m.Show(b, new Point(0, b.Height)); };
        }
        // Gestion de l'interface Bluetooth (reprise de PartageCOM) : désactivée d'office ; activable seulement si le port COM du poste actif est relié à une interface Bluetooth
        // Fenêtres survolées (info-bulles) : une coche pour les afficher ou non, appliquée tout de suite
        void TipsPage()
        {
            Wipe(); Head("Fenêtres survolées", "Petites fenêtres d'aide qui s'ouvrent quand la souris reste sur le débit ou sur les bits d'arrêt de la liaison série.");
            CheckBox c = new CheckBox(); c.Text = "Afficher les fenêtres d'aide au survol (débit, bits d'arrêt)"; c.SetBounds(6, 100, 580, 24); c.ForeColor = T.Text; c.Checked = Cfg.GetBool("tips", true); page.Controls.Add(c);
            c.CheckedChanged += delegate { Cfg.SetBool("tips", c.Checked); Cfg.Save(); if (TipsChanged != null) TipsChanged(); };
        }
        // Heure de l'ordinateur d'après l'horloge du FTX-1 (module GPS FGPS-5) : utile pour un ordinateur sans internet
        void GpsTimePage()
        {
            Wipe(); Head("Heure de l'ordinateur (GPS FTX-1)", "Règle l'horloge de Windows sur celle du FTX-1 (lue par CAT, commandes DT). Le module GPS FGPS-5 doit être installé et « GPS TIME SET » du poste sur AUTO. Précision : environ une seconde.");
            bool adm; try { using (System.Security.Principal.WindowsIdentity id = System.Security.Principal.WindowsIdentity.GetCurrent()) adm = new System.Security.Principal.WindowsPrincipal(id).IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator); } catch { adm = false; }
            Label ad = new Label(); ad.SetBounds(6, 94, 590, 56); ad.Font = new Font("Segoe UI Semibold", 11f); ad.TextAlign = ContentAlignment.MiddleLeft; page.Controls.Add(ad);
            if (adm) { ad.Text = "HamRadioLink est lancé en administrateur : Windows acceptera le changement d'heure."; ad.ForeColor = Color.FromArgb(90, 220, 110); }
            else { ad.Text = "IMPORTANT : lancez HamRadioLink en administrateur (clic droit > Exécuter en tant qu'administrateur), sinon l'heure ne pourra pas être modifiée."; ad.ForeColor = Color.FromArgb(255, 60, 60); ad.BackColor = Color.FromArgb(50, 10, 10); ad.Font = new Font("Segoe UI Semibold", 10f); }            CheckBox on = new CheckBox(); on.Text = "Synchroniser l'heure de l'ordinateur sur le FTX-1 connecté"; on.SetBounds(6, 158, 580, 24); on.ForeColor = T.Text; on.Checked = GpsTime.On; page.Controls.Add(on);
            Lbl("Toutes les", 6, 194, 80); NumericUpDown mn = new NumericUpDown(); mn.SetBounds(92, 192, 60, 24); mn.Minimum = 5; mn.Maximum = 120; mn.Value = GpsTime.Minutes; mn.BackColor = T.Panel2; mn.ForeColor = T.Text; page.Controls.Add(mn); Lbl("minutes (5 à 120)", 158, 194, 200);
            Lbl("Heure affichée par le poste :", 6, 230, 200); ComboBox zc = new ComboBox(); zc.SetBounds(212, 228, 300, 24); zc.DropDownStyle = ComboBoxStyle.DropDownList; zc.BackColor = T.Panel2; zc.ForeColor = T.Text; page.Controls.Add(zc);
            zc.Items.Add("Même fuseau horaire que l'ordinateur"); for (int h = -120; h <= 140; h += 5) zc.Items.Add("UTC " + (h < 0 ? "-" : "+") + (Math.Abs(h) / 10) + (Math.Abs(h) % 10 == 5 ? "h30" : "h") + "  (fuseau du poste)");
            string zs = GpsTime.Zone; int zi = 0; if (zs.Length > 0) { int tn; if (int.TryParse(zs, out tn)) zi = 1 + (tn / 5 + 24); } zc.SelectedIndex = zi >= 0 && zi < zc.Items.Count ? zi : 0;
            Label st = Lbl(GpsTime.Last, 6, 314, 590); st.ForeColor = T.Amber; st.Height = 90;
            Button test = Mk("Tester (sans changer l'heure)", 6, 272, 230), now = Mk("Synchroniser maintenant", 252, 272, 200);
            test.Click += delegate { st.Text = "Test : lecture de l'horloge du poste…"; test.Enabled = false; System.Threading.ThreadPool.QueueUserWorkItem(delegate { string m; try { m = GpsTime.Test(); } catch (Exception e) { m = "Erreur : " + e.Message; } try { BeginInvoke((Action)delegate { st.Text = m; test.Enabled = true; }); } catch { } }); };
            on.CheckedChanged += delegate { GpsTime.On = on.Checked; Cfg.Save(); };
            mn.ValueChanged += delegate { GpsTime.Minutes = (int)mn.Value; Cfg.Save(); };
            zc.SelectedIndexChanged += delegate { GpsTime.Zone = zc.SelectedIndex <= 0 ? "" : ((zc.SelectedIndex - 1 - 24) * 5).ToString(); Cfg.Save(); };
            now.Click += delegate { st.Text = "Lecture du poste…"; now.Enabled = false; System.Threading.ThreadPool.QueueUserWorkItem(delegate { string m; try { m = GpsTime.Sync(); } catch (Exception e) { m = "Erreur : " + e.Message; } GpsTime.Last = m; try { BeginInvoke((Action)delegate { st.Text = m; now.Enabled = true; }); } catch { } }); };
        }
        // Programmes au démarrage : lancés en même temps que HamRadioLink (cases cochées), dans l'ordre de la liste
        void StartPage()
        {
            Wipe(); Head("Programmes au démarrage", "Programmes lancés en même temps que HamRadioLink (cochés = lancés). Un programme déjà ouvert n'est pas relancé. Rien n'est lancé sur le poste virtuel de test.");
            List<StartupProgs.Item> items = StartupProgs.Load();
            CheckedListBox lb = new CheckedListBox(); lb.SetBounds(6, 100, 590, 300); lb.BackColor = T.Panel2; lb.ForeColor = T.Text; lb.BorderStyle = BorderStyle.FixedSingle; lb.CheckOnClick = true; lb.HorizontalScrollbar = true; page.Controls.Add(lb);
            Label info = Lbl("", 6, 404, 590); info.ForeColor = T.Amber;
            Action fill = delegate { lb.Items.Clear(); foreach (StartupProgs.Item it in items) lb.Items.Add(StartupProgs.Name(it.Path) + "   —   " + it.Path, it.On); };
            Action save = delegate { StartupProgs.Save(items); };
            fill();
            lb.ItemCheck += delegate(object s, ItemCheckEventArgs e) { if (e.Index >= 0 && e.Index < items.Count) { items[e.Index].On = e.NewValue == CheckState.Checked; save(); } };
            Button bAdd = Mk("Ajouter un programme…", 6, 432, 170), bSug = Mk("Raccourcis proposés…", 182, 432, 170), bDel = Mk("Retirer", 358, 432, 90), bNow = Mk("Lancer maintenant", 454, 432, 142);
            bAdd.Click += delegate
            {
                using (OpenFileDialog d = new OpenFileDialog()) { d.Title = "Programme à lancer"; d.Filter = "Programmes et raccourcis|*.exe;*.lnk;*.bat;*.cmd|Tous les fichiers|*.*"; d.DereferenceLinks = false; if (d.ShowDialog(this) != DialogResult.OK) return; if (!items.Any(x => string.Equals(x.Path, d.FileName, StringComparison.OrdinalIgnoreCase))) { StartupProgs.Item it = new StartupProgs.Item(); it.Path = d.FileName; items.Add(it); save(); fill(); } }
            };
            bSug.Click += delegate
            {
                Cursor = Cursors.WaitCursor; List<string> sc; try { sc = StartupProgs.Shortcuts(); } finally { Cursor = Cursors.Default; }
                using (ShortcutPicker pk = new ShortcutPicker(sc)) { if (pk.ShowDialog(this) != DialogResult.OK) return; foreach (string p in pk.Picked) if (!items.Any(x => string.Equals(x.Path, p, StringComparison.OrdinalIgnoreCase))) { StartupProgs.Item it = new StartupProgs.Item(); it.Path = p; items.Add(it); } save(); fill(); }
            };
            bDel.Click += delegate { int i = lb.SelectedIndex; if (i < 0 || i >= items.Count) return; items.RemoveAt(i); save(); fill(); };
            bNow.Click += delegate { StartupProgs.LaunchNow(items.Where(x => x.On).ToList()); info.Text = "Lancement des programmes cochés…"; };
            Lbl("Délai entre deux programmes (secondes) :", 6, 474, 300);
            NumericUpDown dl = new NumericUpDown(); dl.SetBounds(310, 472, 60, 24); dl.Minimum = 0; dl.Maximum = 120; dl.Value = StartupProgs.Delay; dl.BackColor = T.Panel2; dl.ForeColor = T.Text; page.Controls.Add(dl);
            dl.ValueChanged += delegate { StartupProgs.Delay = (int)dl.Value; };
        }
        void BtPage()
        {
            Wipe(); Head("Gestion interface Bluetooth", "Pour un poste relié par un port COM Bluetooth : réinitialise la liaison (réouverture du port) à la main ou toutes les N heures, et peut redémarrer le périphérique Bluetooth. Pendant ce temps le partage vers les autres logiciels reste ouvert : aucune déconnexion visible. Désactivé par défaut.");
            Rig r = BtLink.ActiveRig != null ? BtLink.ActiveRig() : null; string port = BtLink.PortOf(r); bool bt = BtLink.IsBluetoothPort(port);
            CheckBox on = new CheckBox(); on.Text = "Activer la gestion de l'interface Bluetooth"; on.SetBounds(6, 100, 520, 24); on.ForeColor = T.Text; on.Checked = BtLink.On; page.Controls.Add(on);
            Label st = Lbl(bt ? "Port " + port + " : interface Bluetooth détectée." : (port.Length == 0 ? "Aucun port COM détecté : vous pouvez réinitialiser la liaison ou redémarrer l'interface Bluetooth ci-dessous." : "Port " + port + " : interface Bluetooth non reconnue sur ce port (les boutons restent utilisables)."), 6, 128, 720); st.ForeColor = bt ? T.Green : T.Amber;
            List<Control> grp = new List<Control>();
            Button bReset = Mk("Réinitialiser la liaison", 6, 168, 240); grp.Add(bReset);
            bReset.Click += delegate { BtLink.ReinitAll(true); };
            grp.Add(Lbl("Périphérique Bluetooth à redémarrer si nécessaire :", 6, 212, 480));
            TextBox id = new TextBox(); id.SetBounds(6, 238, 400, 24); id.Text = BtLink.Id; id.BackColor = T.Panel2; id.ForeColor = T.Text; page.Controls.Add(id); grp.Add(id);
            id.TextChanged += delegate { Cfg.Set("bt.id", id.Text.Trim()); Cfg.Save(); };
            Button bDet = Mk("Détecter…", 416, 236, 110); grp.Add(bDet);
            bDet.Click += delegate
            {
                Cursor = Cursors.WaitCursor; List<string[]> c; try { c = BtLink.Candidates(port); } finally { Cursor = Cursors.Default; }
                if (c.Count == 0) { MessageBox.Show(this, "Aucune interface Bluetooth" + (port.Length > 0 ? " associée au port " + port : "") + " n'a été trouvée. Saisissez l'identifiant à la main si besoin.", "Gestion interface Bluetooth"); return; }
                if (c.Count == 1) { id.Text = c[0][1]; return; }
                using (Form f = new Form())
                {
                    f.Text = "Choisir le périphérique Bluetooth à redémarrer"; f.StartPosition = FormStartPosition.CenterParent; f.ClientSize = new Size(700, 250); f.BackColor = T.Panel; f.ForeColor = T.Text;
                    ListBox lb = new ListBox(); lb.SetBounds(8, 8, 684, 190); lb.BackColor = T.Panel2; lb.ForeColor = T.Text; foreach (string[] e in c) lb.Items.Add(e[0] + "   |   " + e[1]); lb.SelectedIndex = 0; f.Controls.Add(lb);
                    Button ok = new Button(); ok.Text = "Choisir"; ok.SetBounds(500, 208, 90, 30); ok.DialogResult = DialogResult.OK; Button no = new Button(); no.Text = "Annuler"; no.SetBounds(600, 208, 90, 30); no.DialogResult = DialogResult.Cancel; f.Controls.Add(ok); f.Controls.Add(no); f.AcceptButton = ok; f.CancelButton = no;
                    if (f.ShowDialog(this) == DialogResult.OK && lb.SelectedIndex >= 0) id.Text = c[lb.SelectedIndex][1];
                }
            };
            Button bCyc = Mk("Redémarrer le périphérique Bluetooth maintenant", 6, 274, 380); grp.Add(bCyc);
            bCyc.Click += delegate { if (!BtLink.Admin && !System.IO.File.Exists(@"C:\USBDeview.exe")) { MessageBox.Show(this, "Le redémarrage du périphérique demande les droits administrateur : lancez HamRadioLink en administrateur (ou installez USBDeview sous C:\\USBDeview.exe).", "Gestion interface Bluetooth"); return; } BtLink.CycleNow(); };
            CheckBox au = new CheckBox(); au.Text = "Réinitialisation automatique Bluetooth toutes les"; au.SetBounds(6, 318, 400, 24); au.ForeColor = T.Text; au.Checked = BtLink.Auto; page.Controls.Add(au); grp.Add(au);
            ComboBox hh = new ComboBox(); hh.DropDownStyle = ComboBoxStyle.DropDownList; hh.SetBounds(410, 316, 55, 24); for (int i = 1; i <= 12; i++) hh.Items.Add(i.ToString()); hh.SelectedItem = BtLink.Hours.ToString(); page.Controls.Add(hh); grp.Add(hh);
            grp.Add(Lbl("heures", 472, 318, 60));
            au.CheckedChanged += delegate { Cfg.SetBool("bt.auto", au.Checked); Cfg.Save(); BtLink.Configure(); };
            hh.SelectedIndexChanged += delegate { Cfg.SetInt("bt.hours", int.Parse(hh.Text)); Cfg.Save(); BtLink.Configure(); };
            CheckBox lo = new CheckBox(); lo.Text = "En cas de perte subite de la liaison, réinitialiser le port COM au bout de"; lo.SetBounds(6, 350, 470, 24); lo.ForeColor = T.Text; lo.Checked = BtLink.Loss; page.Controls.Add(lo);
            ComboBox ls = new ComboBox(); ls.DropDownStyle = ComboBoxStyle.DropDownList; ls.SetBounds(480, 348, 60, 24); foreach (int v in new int[] { 3, 5, 10, 15, 20, 30, 60, 120 }) ls.Items.Add(v.ToString()); ls.SelectedItem = BtLink.LossSec.ToString(); if (ls.SelectedIndex < 0) ls.SelectedItem = "10"; page.Controls.Add(ls); page.Controls.Add(Lbl("secondes", 546, 352, 80));
            lo.CheckedChanged += delegate { Cfg.SetBool("bt.loss", lo.Checked); Cfg.Save(); };
            ls.SelectedIndexChanged += delegate { Cfg.SetInt("bt.losssec", int.Parse(ls.Text)); Cfg.Save(); };
            CheckBox bp = new CheckBox(); bp.Text = "Alerte sonore (bips) tant que la liaison est perdue"; bp.SetBounds(6, 388, 440, 24); bp.ForeColor = T.Text; bp.Checked = BtLink.Beep; page.Controls.Add(bp);
            page.Controls.Add(Lbl("Fréquence (Hz)", 6, 428, 110)); ComboBox cf = new ComboBox(); cf.DropDownStyle = ComboBoxStyle.DropDownList; cf.SetBounds(120, 425, 70, 24); for (int v = 400; v <= 3000; v += 100) cf.Items.Add(v.ToString()); cf.SelectedItem = BtLink.BeepHz.ToString(); if (cf.SelectedIndex < 0) cf.SelectedItem = "1000"; page.Controls.Add(cf);
            page.Controls.Add(Lbl("Largeur (ms)", 205, 428, 100)); ComboBox cw = new ComboBox(); cw.DropDownStyle = ComboBoxStyle.DropDownList; cw.SetBounds(310, 425, 70, 24); for (int v = 50; v <= 1000; v += 50) cw.Items.Add(v.ToString()); cw.SelectedItem = BtLink.BeepMs.ToString(); if (cw.SelectedIndex < 0) cw.SelectedItem = "200"; page.Controls.Add(cw);
            page.Controls.Add(Lbl("Espacement (ms)", 395, 428, 120)); ComboBox cg = new ComboBox(); cg.DropDownStyle = ComboBoxStyle.DropDownList; cg.SetBounds(520, 425, 70, 24); for (int v = 0; v <= 1000; v += 100) cg.Items.Add(v.ToString()); cg.SelectedItem = BtLink.BeepGap.ToString(); if (cg.SelectedIndex < 0) cg.SelectedItem = "300"; page.Controls.Add(cg);
            Button bt2 = Mk("Tester le bip", 452, 386, 140); page.Controls.Add(bt2); bt2.Click += delegate { BtLink.TestBeep(); };
            bp.CheckedChanged += delegate { Cfg.SetBool("bt.beep", bp.Checked); Cfg.Save(); };
            cf.SelectedIndexChanged += delegate { Cfg.SetInt("bt.beephz", int.Parse(cf.Text)); Cfg.Save(); };
            cw.SelectedIndexChanged += delegate { Cfg.SetInt("bt.beepms", int.Parse(cw.Text)); Cfg.Save(); };
            cg.SelectedIndexChanged += delegate { Cfg.SetInt("bt.beepgap", int.Parse(cg.Text)); Cfg.Save(); };
            Label msg = new Label(); msg.SetBounds(6, 462, 720, 44); msg.ForeColor = T.Amber; page.Controls.Add(msg);
            System.Windows.Forms.Timer tm = new System.Windows.Forms.Timer(); tm.Interval = 1000; tm.Tick += delegate { if (msg.IsDisposed) { tm.Stop(); tm.Dispose(); return; } msg.Text = BtLink.LastMsg; }; tm.Start();
            Action apply = delegate { foreach (Control c in grp) c.Enabled = true; };   // éléments grisés tant que la gestion est désactivée
            on.CheckedChanged += delegate { Cfg.SetBool("bt.on", on.Checked); Cfg.Save(); apply(); BtLink.Configure(); };
            apply();
        }
        void MicPage()
        {
            Wipe(); Head("Micro vers le poste", "Envoie le micro du PC sur la carte son reliée au poste, seulement pendant l'émission (PTT enfoncé, ou VOX du poste allumé). Micro commun ; la carte son se choisit pour chaque poste (celui qui est actif) ; aussi par clic droit sur la touche PTT.");
            MicBlock(100);
        }
        void Colors()
        {
            Wipe(); Head("Couleurs de l'interface", "Cliquez sur une couleur pour la modifier (palette 64 couleurs ou RVB). Le changement est immédiat et mémorisé.");
            for (int i = 0; i < Theme.Names.Length; i++)
            {
                if (i == 12) continue; int k = i; int j = i > 12 ? i - 1 : i; int x = 6 + (j / 9) * 296, y = 92 + (j % 9) * 32;
                Panel p = new Panel(); p.SetBounds(x, y, 60, 28); p.BorderStyle = BorderStyle.FixedSingle; p.Cursor = Cursors.Hand; p.BackColor = Theme.Get(k); page.Controls.Add(p);
                Label l = new Label(); l.Text = Theme.Names[k]; l.SetBounds(x + 66, y + 4, 222, 20); page.Controls.Add(l);
                p.Click += delegate
                {
                    Color[] before = Theme.Snapshot(); Color c = Ask(Theme.Get(k), Theme.Names[k]); if (c.ToArgb() == before[k].ToArgb()) return;
                    Theme.Set(k, c); Theme.Save(); p.BackColor = c; if (ThemeChanged != null) ThemeChanged(Theme.Map(before, Theme.Snapshot()));
                };
            }
            // bandeau de titre de la fenêtre (là où se lit la version) : sombre d'office ; les couleurs exactes ne se règlent que sous Windows 11
            CheckBox tb = new CheckBox(); tb.Text = "Bandeau de titre sombre (écriture claire)"; tb.SetBounds(250, 396, 340, 24); tb.ForeColor = T.Text; tb.Checked = MainForm.TitleDark; page.Controls.Add(tb);
            bool w11 = Environment.OSVersion.Version.Build >= 22000; Panel pb = null, pt = null;
            Action refreshTitle = delegate { foreach (Form f in Application.OpenForms) { MainForm mf = f as MainForm; if (mf != null) mf.DarkBar(); } };
            Label tl = new Label(); tl.Text = w11 ? "Fond du bandeau" : "Fond du bandeau (Windows 11 seulement)"; tl.SetBounds(76, 432, 250, 20); page.Controls.Add(tl);
            Label tl2 = new Label(); tl2.Text = w11 ? "Écriture du bandeau" : "Écriture du bandeau (Windows 11 seulement)"; tl2.SetBounds(76, 464, 250, 20); page.Controls.Add(tl2);
            pb = new Panel(); pb.SetBounds(6, 428, 60, 28); pb.BorderStyle = BorderStyle.FixedSingle; pb.Cursor = Cursors.Hand; pb.BackColor = Color.FromArgb(255, Color.FromArgb(MainForm.TitleBack)); page.Controls.Add(pb);
            pt = new Panel(); pt.SetBounds(6, 460, 60, 28); pt.BorderStyle = BorderStyle.FixedSingle; pt.Cursor = Cursors.Hand; pt.BackColor = Color.FromArgb(255, Color.FromArgb(MainForm.TitleText)); page.Controls.Add(pt);
            pb.Enabled = pt.Enabled = tl.Enabled = tl2.Enabled = w11 && tb.Checked;
            pb.Click += delegate { Color c = Ask(pb.BackColor, "Fond du bandeau de titre"); Cfg.SetInt("titre.fond", c.ToArgb() & 0xFFFFFF); Cfg.Save(); pb.BackColor = c; refreshTitle(); };
            pt.Click += delegate { Color c = Ask(pt.BackColor, "Écriture du bandeau de titre"); Cfg.SetInt("titre.texte", c.ToArgb() & 0xFFFFFF); Cfg.Save(); pt.BackColor = c; refreshTitle(); };
            tb.CheckedChanged += delegate { Cfg.SetBool("titre.sombre", tb.Checked); Cfg.Save(); pb.Enabled = pt.Enabled = tl.Enabled = tl2.Enabled = w11 && tb.Checked; refreshTitle(); };
            Button rs = Mk("Rétablir les couleurs par défaut", 6, 392, 230); rs.Click += delegate
            {
                Color[] before = Theme.Snapshot(); for (int i = 0; i < Theme.Names.Length; i++) Theme.Set(i, Theme.Default(i)); Theme.Save();
                if (ThemeChanged != null) ThemeChanged(Theme.Map(before, Theme.Snapshot())); Colors();
            };
            Button cl = Mk("Fermer", 500, 428, 90); cl.Click += delegate { Close(); };
            // couleurs du panneau de l'amplificateur ACOM : sous les couleurs de l'interface (la page defile)
            Label ah = new Label(); ah.Text = "Ampli ACOM (panneau de la touche Ampli)"; ah.Font = new Font("Segoe UI Semibold", 12f); ah.ForeColor = T.Amber; ah.SetBounds(6, 512, 520, 26); page.Controls.Add(ah);
            Label ad = new Label(); ad.Text = "Cliquez sur une couleur pour la modifier. Le panneau de l'ampli, s'il est ouvert, change tout de suite."; ad.ForeColor = T.Dim; ad.SetBounds(6, 540, 580, 20); page.Controls.Add(ad);
            for (int q = 0; q < AcomColors.Names.Length; q++)
            {
                int k = q; int x = 6 + (k / 9) * 296, y = 570 + (k % 9) * 32;
                Panel p = new Panel(); p.SetBounds(x, y, 60, 28); p.BorderStyle = BorderStyle.FixedSingle; p.Cursor = Cursors.Hand; p.BackColor = AcomColors.Get(k); page.Controls.Add(p);
                Label l = new Label(); l.Text = AcomColors.Names[k]; l.SetBounds(x + 66, y + 4, 222, 20); page.Controls.Add(l);
                p.Click += delegate { Color c = Ask(AcomColors.Get(k), AcomColors.Names[k]); if (c.ToArgb() == AcomColors.Get(k).ToArgb()) return; AcomColors.Set(k, c); p.BackColor = c; };
            }
            Button ar = Mk("R\u00e9tablir les couleurs de l'ampli", 6, 868, 260); ar.Click += delegate { AcomColors.Reset(); Colors(); };
            page.AutoScroll = true; page.AutoScrollMinSize = new Size(0, 916);
        }
        void Meters()
        {
            Wipe(); Head("Vumètres", "Clic droit sur un vumètre : bascule entre barres (bargraphe) et aiguille, mémorisé pour ce vumètre. Ces boutons changent tous les vumètres du poste d'un coup.");
            Button a = Mk("Tous en aiguille", 6, 110, 200); a.Click += delegate { if (AllMeters != null) AllMeters(true); };
            Button b = Mk("Tous en barres", 216, 110, 200); b.Click += delegate { if (AllMeters != null) AllMeters(false); };
            Label lh = new Label(); lh.Text = "Maintien de la valeur maximale (S-mètre et autres vumètres) : le repère et la valeur lue restent affichés ce temps-là avant de redescendre."; lh.ForeColor = T.Text; lh.SetBounds(6, 170, 584, 36); page.Controls.Add(lh);
            ComboBox ch = new ComboBox(); ch.DropDownStyle = ComboBoxStyle.DropDownList; ch.FlatStyle = FlatStyle.Flat; ch.BackColor = T.Panel2; ch.ForeColor = T.Text; ch.SetBounds(6, 212, 160, 26); page.Controls.Add(ch);
            List<int> hv = new List<int>(); hv.Add(500); for (int s = 1; s <= 20; s++) hv.Add(s * 1000);
            foreach (int ms in hv) ch.Items.Add(ms == 500 ? "0,5 s" : (ms / 1000) + " s");
            int cur = HMeter.HoldMs, ix = hv.IndexOf(cur); if (ix < 0) { ix = 0; for (int i = 0; i < hv.Count; i++) if (Math.Abs(hv[i] - cur) < Math.Abs(hv[ix] - cur)) ix = i; }
            ch.SelectedIndex = ix; ch.SelectedIndexChanged += delegate { Cfg.SetInt("meter.hold", hv[ch.SelectedIndex]); Cfg.Save(); };
            Button cl = Mk("Fermer", 500, 380, 90); cl.Click += delegate { Close(); };
        }
        void Wheel()
        {
            Wipe(); Head("Réglage molette souris", "Variation d'un potentiomètre pour un cran de molette, en % de sa course (1 à 10 %, 1 % par défaut). Maj + molette = pas plus fin.");
            Label lv = new Label(); lv.Font = new Font("Segoe UI Semibold", 11f); lv.ForeColor = T.Cyan; lv.SetBounds(500, 104, 90, 24); page.Controls.Add(lv);
            TrackBar tb = new TrackBar(); tb.Minimum = 1; tb.Maximum = 10; tb.TickFrequency = 1; tb.LargeChange = 1; tb.SetBounds(6, 96, 480, 45); tb.Value = Math.Max(1, Math.Min(10, HW.WheelPct)); page.Controls.Add(tb);
            lv.Text = tb.Value + " % / cran";
            tb.ValueChanged += delegate { HW.WheelPct = tb.Value; HamRadioLink.IC7760.Knob.WheelPct = tb.Value; Cfg.SetInt("wheelpct", tb.Value); Cfg.Save(); lv.Text = tb.Value + " % / cran"; };
            Button df = Mk("Valeur par défaut (1 %)", 6, 160, 200); df.Click += delegate { tb.Value = 1; };
            Button cl = Mk("Fermer", 500, 380, 90); cl.Click += delegate { Close(); };
        }
        void Locks()
        {
            Wipe(); Head("Verrous", "Clic droit sur un bouton ou un potentiomètre : il se verrouille (cadre rouge) et ne répond plus ; nouveau clic droit pour le libérer. Pour un choix à liste : Ctrl + clic droit. Mémorisé par poste.");
            Label n = new Label(); n.Font = new Font("Segoe UI Semibold", 11f); n.ForeColor = T.Cyan; n.SetBounds(6, 110, 400, 24); n.Text = lockCount() + " élément(s) verrouillé(s) sur ce poste"; page.Controls.Add(n);
            Button u = Mk("Tout déverrouiller", 6, 146, 200); u.Click += delegate { if (UnlockAll != null) UnlockAll(); n.Text = lockCount() + " élément(s) verrouillé(s) sur ce poste"; };
            // niveau du « flou » (voile) posé sur un organe verrouillé par clic droit
            Label lv0 = new Label(); lv0.Text = "Niveau du voile sur un organe verrouillé (sa couleur : Couleurs de l'interface)"; lv0.SetBounds(6, 196, 580, 22); page.Controls.Add(lv0);
            Label lv = new Label(); lv.Font = new Font("Segoe UI Semibold", 11f); lv.ForeColor = T.Cyan; lv.SetBounds(500, 224, 90, 24); page.Controls.Add(lv);
            TrackBar vt = new TrackBar(); vt.Minimum = 10; vt.Maximum = 100; vt.TickFrequency = 10; vt.SmallChange = 5; vt.LargeChange = 10; vt.SetBounds(6, 218, 480, 45); vt.Value = Math.Max(10, Math.Min(100, HW.VeilPct)); page.Controls.Add(vt); lv.Text = vt.Value + " %";
            vt.ValueChanged += delegate { HW.VeilPct = vt.Value; Cfg.SetInt("veil.pct", vt.Value); lv.Text = vt.Value + " %"; if (VeilChanged != null) VeilChanged(); };
            Button vr = Mk("Valeur par défaut (67 %)", 6, 268, 220); vr.Click += delegate { vt.Value = 67; };
            Button cl = Mk("Fermer", 500, 380, 90); cl.Click += delegate { Close(); };
        }
        // réinitialisation générale des verrous (tous les postes), après confirmation
        void ResetLocks()
        {
            Wipe(); Head("Réinitialiser les verrous", "Supprime TOUS les verrous posés par clic droit (organes entiers et touches d'une rangée de modes ou de bandes), sur TOUS les postes, après confirmation. La touche Lock du haut de la fenêtre n'est pas concernée.");
            Label n = new Label(); n.Font = new Font("Segoe UI Semibold", 11f); n.ForeColor = T.Cyan; n.SetBounds(6, 110, 560, 24); n.Text = Cfg.CountPrefix("lock.") + " verrou(s) enregistré(s), tous postes confondus"; page.Controls.Add(n);
            Button b = Mk("Réinitialiser tous les verrous…", 6, 146, 280);
            b.Click += delegate
            {
                int c = Cfg.CountPrefix("lock."); if (c == 0) { MessageBox.Show(this, "Aucun verrou n'est posé.", "Réinitialiser les verrous"); return; }
                if (MessageBox.Show(this, "Supprimer les " + c + " verrou(s) de tous les postes ?\n\nToutes les touches verrouillées répondront de nouveau. Cette action est immédiate.", "Réinitialiser les verrous", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
                Cfg.RemovePrefix("lock."); Cfg.Save(); CatLog.Event("programme", c + " verrou(s) réinitialisé(s)"); if (ResetAllLocks != null) ResetAllLocks(); n.Text = "0 verrou enregistré, tous postes confondus";
            };
            Button cl = Mk("Fermer", 500, 380, 90); cl.Click += delegate { Close(); };
        }
        // journal des commandes : un fichier par jour, les plus vieux sont supprimés
        void TunePage()
        {
            Wipe(); Head("Bouton TUNE", "Émet une tonalité de 1500 Hz sur la carte son d'émission du poste (celle de « Micro vers le poste »), avec le PTT par CAT ou le VOX du poste. Réglages communs à tous les postes.");
            Label l1 = new Label(); l1.Text = "Niveau de la tonalité (%)"; l1.SetBounds(6, 104, 220, 24); page.Controls.Add(l1);
            NumericUpDown n1 = new NumericUpDown(); n1.Minimum = 1; n1.Maximum = 100; n1.Value = TuneMic.Level; n1.SetBounds(230, 101, 70, 24); n1.BackColor = T.Panel2; n1.ForeColor = T.Text; page.Controls.Add(n1);
            n1.ValueChanged += delegate { Cfg.SetInt("tune.niveau", (int)n1.Value); Cfg.Save(); TuneMic.ApplyLevel(); };
            Button tst = Mk("Test (1 min max)", 310, 100, 230); tst.Click += delegate { TuneMic.StartTest(rig); };
            Action tstUpd = delegate { bool on = TuneMic.TestingFor(rig); tst.Text = on ? "Arrêter le test (" + TuneMic.Left + " s)" : "Test (1 min max)"; tst.BackColor = on ? TuneMic.ColOn : T.Panel2; };
            TuneMic.Changed += tstUpd; tst.Disposed += delegate { TuneMic.Changed -= tstUpd; }; tstUpd();
            Label l2 = new Label(); l2.Text = "Durée de l'émission (5 à 60 s)"; l2.SetBounds(6, 138, 220, 24); page.Controls.Add(l2);
            NumericUpDown n2 = new NumericUpDown(); n2.Minimum = 5; n2.Maximum = 60; n2.Value = TuneMic.Seconds; n2.SetBounds(230, 135, 70, 24); n2.BackColor = T.Panel2; n2.ForeColor = T.Text; page.Controls.Add(n2);
            n2.ValueChanged += delegate { Cfg.SetInt("tune.duree", (int)n2.Value); Cfg.Save(); };
            CheckBox vx = new CheckBox(); vx.Text = "VOX du poste (tonalité seule, sans PTT par CAT)"; vx.SetBounds(6, 172, 560, 24); vx.ForeColor = T.Text; vx.Checked = TuneMic.Vox; page.Controls.Add(vx);
            vx.CheckedChanged += delegate { Cfg.SetBool("tune.vox", vx.Checked); Cfg.Save(); };
            CheckBox pw = new CheckBox(); pw.Text = "Changer la puissance pendant le TUNE, puis la remettre :"; pw.SetBounds(6, 204, 470, 24); pw.ForeColor = T.Text; pw.Checked = Cfg.GetBool("tune.pwron", false); page.Controls.Add(pw);
            NumericUpDown pn = Num(1, 100, 1, 0, Cfg.GetInt("tune.pwr", 10), 482, 202, 60); Lbl("W", 548, 204, 30);
            pw.CheckedChanged += delegate { Cfg.SetBool("tune.pwron", pw.Checked); Cfg.Save(); }; pn.ValueChanged += delegate { Cfg.SetInt("tune.pwr", (int)pn.Value); Cfg.Save(); };
            Lbl("Carte son d'émission du poste (celle de « Micro vers le poste », propre à chaque poste) :", 6, 238, 700); CardBlock(264);
            Button c1 = Mk("Couleur au repos…", 6, 372, 200), c2 = Mk("Couleur pendant le TUNE…", 216, 372, 220), c3 = Mk("Couleurs par défaut (vert / rouge)", 6, 412, 300);
            c1.BackColor = TuneMic.ColOff; c2.BackColor = TuneMic.ColOn;
            c1.Click += delegate { Color c = Ask(TuneMic.ColOff, "TUNE : couleur au repos"); Cfg.SetInt("tune.coff", Color.FromArgb(255, c).ToArgb()); Cfg.Save(); c1.BackColor = c; TuneMic.Refresh(); };
            c2.Click += delegate { Color c = Ask(TuneMic.ColOn, "TUNE : couleur pendant le TUNE"); Cfg.SetInt("tune.con", Color.FromArgb(255, c).ToArgb()); Cfg.Save(); c2.BackColor = c; TuneMic.Refresh(); };
            c3.Click += delegate { Cfg.SetInt("tune.coff", 0); Cfg.SetInt("tune.con", 0); Cfg.Save(); c1.BackColor = TuneMic.ColOff; c2.BackColor = TuneMic.ColOn; TuneMic.Refresh(); };
        }
        // Touche FT8/FT4 du FT-2000 : chaque fonction se coche ; tout est actif par défaut
        // Look des boutons rotatifs et du vernier de CE poste : habituel (cadran sombre) ou acier brossé. Aucun autre poste n'est touché.
        void LookPage()
        {
            Wipe(); string key = rig != null && rig.Def != null ? rig.Def.Key : null;
            Head("Look des boutons", "Aspect des boutons rotatifs et du vernier de ce poste : cadran sombre habituel ou acier brossé. Choix mémorisé séparément pour chaque poste ; les autres postes ne changent pas.");
            if (key == null) { Label n = new Label(); n.Text = "Aucun poste sélectionné."; n.SetBounds(6, 110, 500, 24); page.Controls.Add(n); return; }
            CheckBox cb = new CheckBox(); cb.Text = "Boutons et vernier en acier brossé (poste " + (rig.Def.Name ?? key) + ")"; cb.AutoSize = true; cb.Location = new Point(6, 110); cb.Checked = Look.Enabled(key);
            cb.CheckedChanged += delegate { Cfg.SetBool("look.metal." + key, cb.Checked); Cfg.Save(); if (LookChanged != null) LookChanged(); }; page.Controls.Add(cb);
            Button cl = Mk("Fermer", 500, 380, 90); cl.Click += delegate { Close(); };
        }
        void Ft8Page()
        {
            Wipe(); Head("Touche FT8/FT4", "Touche « FT8/FT4 ... » du poste. Cochez ce qu'elle modifie ; au second clic, chaque fonction cochée retrouve son état et sa valeur d'avant. Seuls les réglages que possède le poste connecté sont listés. Si la touche était active à l'arrêt du programme, ses réglages sont vérifiés au démarrage, puis à l'intervalle choisi ; un réglage qui a changé est remis.").Height = 62;
            string rk0 = rig != null && rig.Def != null ? rig.Def.Key : "ft2000";
            string[][] all = { new[] { "md0", "VFO principal en USB" }, new[] { "txbpf", "TX BPF le plus large" }, new[] { "width", "WIDTH au maximum" }, new[] { "shift", "SHIFT à zéro" }, new[] { "notch", "NOTCH désactivé" }, new[] { "cont", "CONTOUR désactivé" }, new[] { "clarrx", "CLAR RX désactivé" }, new[] { "clartx", "CLAR TX désactivé" }, new[] { "dnf", "DNF désactivé" }, new[] { "dnr", "DNR désactivé" }, new[] { "extgnd", "EXT-GND PA désactivé (sortie PTT vers l'ampli)" }, new[] { "proc", "PROC désactivé" }, new[] { "meq", "MIC EQ désactivé" } };
            List<string[]> it = new List<string[]>();
            foreach (string[] a in all) if (rig == null || rig.Def == null || rig.Def.Find(a[0]) != null) it.Add(a);
            int sp = it.Count > 11 ? 26 : 34, y0 = 104;
            if (rig != null && rig.Def != null && rig.Def.Find("vs") != null)
            {
                string kv = "ft8w.vfoa." + rk0; CheckBox va = new CheckBox(); va.Text = "Mode numérique sur VFO A (si le poste est sur le VFO B, retour automatique sur le VFO A)"; va.SetBounds(6, 100, 640, 24); va.ForeColor = T.Text; va.Checked = Cfg.GetBool(kv, false); page.Controls.Add(va);
                va.CheckedChanged += delegate { Cfg.SetBool(kv, va.Checked); Cfg.Save(); }; y0 = 128;
            }
            { string kc = "ft8w.chk." + rk0; Lbl("Vérifier les réglages toutes les", 6, y0 + 4, 230); NumericUpDown nc = Num(0m, 240m, 1m, 0, Cfg.GetInt(kc, 5), 238, y0 + 2, 60); Lbl("minutes (0 = jamais)", 304, y0 + 4, 200);
              nc.ValueChanged += delegate { Cfg.SetInt(kc, (int)nc.Value); Cfg.Save(); }; y0 += 30; }
            y0 -= 104 - 104;
            for (int i = 0; i < it.Count; i++)
            {
                string k = Rig.Ft8Key(rk0, it[i][0]); bool dflt = Rig.Ft8Def(Radios.Fam(rk0), it[i][0]); CheckBox cb = new CheckBox(); cb.Text = it[i][1]; cb.SetBounds(6, y0 + sp * i, 580, 24); cb.ForeColor = T.Text; cb.Checked = Cfg.GetBool(k, dflt); page.Controls.Add(cb);
                cb.CheckedChanged += delegate { Cfg.SetBool(k, cb.Checked); Cfg.Save(); };
            }
            Button bd = Mk("Config par défaut", 6, y0 + sp * it.Count + 6, 220);
            bd.Click += delegate { foreach (string[] x in it) Cfg.SetBool(Rig.Ft8Key(rk0, x[0]), Rig.Ft8Def(Radios.Fam(rk0), x[0])); Cfg.Save(); Ft8Page(); };
        }
        NumericUpDown Num(decimal min, decimal max, decimal step, int dec, decimal val, int x, int y, int w)
        {
            NumericUpDown n = new NumericUpDown(); n.Minimum = min; n.Maximum = max; n.Increment = step; n.DecimalPlaces = dec; n.Value = Math.Max(min, Math.Min(max, val)); n.SetBounds(x, y, w, 24); n.BackColor = T.Panel2; n.ForeColor = T.Text; page.Controls.Add(n); return n;
        }
        Label Lbl(string t, int x, int y, int w) { Label l = new Label(); l.Text = t; l.SetBounds(x, y, w, 24); l.ForeColor = T.Text; page.Controls.Add(l); return l; }
        // ---- Réglage S-mètre puissance : puissance max de l'émetteur et étalonnage du wattmètre
        void ScalePage()
        {
            Wipe(); Head("Réglage S-mètre puissance et Pmax", "Indiquez la puissance maximale de l'émetteur : les vumètres Po, Vdd, Id, SWR, ALC et COMP sont gradués en conséquence. Le wattmètre Po peut ensuite être étalonné palier par palier (10 W, 20 W…).");
            if (rig == null || rig.Def == null || !MeterCal.Active(rig.Def)) { Lbl("Ce poste n'a pas de vumètre d'émission (Po, SWR, ALC, COMP, Id, Vdd) à graduer.", 6, 100, 580); return; }
            string key = rig.Def.Key; Lbl("Puissance maximale de l'émetteur (W)", 6, 100, 280); NumericUpDown pm = Num(5m, 2000m, 5m, 0, MeterCal.PMax(key), 290, 98, 80);
            Lbl("Puissance max de l'émetteur en FT8/FT4 (W)", 6, 132, 340); NumericUpDown pm8 = Num(5m, 2000m, 5m, 0, PmaxGuard.Ft8Max(key), 350, 130, 80); Lbl("(si la touche FT8/FT4 est active)", 434, 132, 196);
            pm8.ValueChanged += delegate { Cfg.SetInt("cal." + key + ".pmaxft8w", (int)pm8.Value); Cfg.Save(); };
            CheckBox pl = new CheckBox(); pl.Text = "Empêcher le dépassement de la Puissance max"; pl.SetBounds(6, 164, 400, 24); pl.ForeColor = T.Text; pl.Checked = PmaxGuard.Limit(key); page.Controls.Add(pl); pl.CheckedChanged += delegate { Cfg.SetBool("cal." + key + ".pmaxlim", pl.Checked); Cfg.Save(); };
            CheckBox pa = new CheckBox(); pa.Text = "Alerte"; pa.SetBounds(420, 164, 150, 24); pa.ForeColor = T.Text; pa.Checked = PmaxGuard.Alert(key); page.Controls.Add(pa); pa.CheckedChanged += delegate { Cfg.SetBool("cal." + key + ".pmaxalert", pa.Checked); Cfg.Save(); };
            Lbl("Pleine déviation Échelle Po / Potentiomètre RF Power (W)", 6, 226, 340); NumericUpDown pfn = Num(5m, 2000m, 5m, 0, MeterCal.PFull(key), 350, 224, 70); CheckBox pfm = new CheckBox(); pfm.Text = "Fonction du mode"; pfm.SetBounds(430, 224, 170, 24); pfm.ForeColor = T.Text; pfm.Checked = MeterCal.PFullAuto(key); page.Controls.Add(pfm); pfn.Enabled = !pfm.Checked;
            pfm.CheckedChanged += delegate { MeterCal.SetPFullAuto(key, pfm.Checked); pfn.Enabled = !pfm.Checked; pfn.Value = Math.Max(pfn.Minimum, Math.Min(pfn.Maximum, MeterCal.PFull(key))); };
            Lbl("Fixe : valeur saisie. Fonction du mode : puissance de l'étalonnage (S-mètre, vumètre, potentiomètre), ou puissance FT8/FT4 quand la touche FT8/FT4 est active.", 6, 254, 584).Height = 36;
            CheckBox pf = new CheckBox(); pf.Text = "Empêcher le dépassement de la puissance max en FT8/FT4..."; pf.SetBounds(6, 188, 560, 24); pf.ForeColor = T.Text; pf.Checked = PmaxGuard.Ft8Opt(key); page.Controls.Add(pf); pf.CheckedChanged += delegate { Cfg.SetBool("cal." + key + ".pmaxft8", pf.Checked); Cfg.Save(); };
            Label vd = Lbl("", 6, 294, 580); Label st = Lbl("", 6, 392, 584); st.Height = 120; Button cal = Mk("Étalonner le wattmètre…", 6, 356, 240), clr = Mk("Effacer l'étalonnage", 256, 356, 200);
            Action show = delegate
            {
                int p = MeterCal.PMax(key); vd.Text = "Vdd : pleine échelle " + MeterCal.VddFull(p).ToString("0") + " V, valeur nominale " + MeterCal.VddNominal(p).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " V (200 W = 50 V, sinon 13,8 V). Id : pleine déviation 15 A. COMP : 0 / 10 / 30 dB. SWR : 1 à ∞ (3 au milieu). ALC : bleu puis rouge à partir du milieu.";
                List<double[]> pts = MeterCal.Points(key); StringBuilder sb = new StringBuilder();
                if (pts.Count == 0) sb.Append("Wattmètre non étalonné : l'échelle Po est linéaire de 0 à " + p + " W (approximation).");
                else { sb.Append("Wattmètre étalonné (" + pts.Count + " points) :\n"); foreach (double[] x in pts) sb.Append("lecture " + x[0].ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " = " + x[1].ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " W    "); }
                bool idle = pts.Count == 0 && (pl.Checked || pa.Checked); if (idle) sb.Append("\nSans étalonnage, la puissance lue ne peut pas dépasser la puissance maximale réglée ici : « Empêcher le dépassement » et « Alerte » n'agissent pas, sauf en FT8/FT4. Étalonnez d'abord le wattmètre.");
                st.Text = sb.ToString(); st.ForeColor = idle ? T.Red : T.Text; clr.Enabled = pts.Count > 0;
            };
            vd.Height = 56; pm.ValueChanged += delegate { MeterCal.SetPMax(key, (int)pm.Value); pfn.Value = Math.Max(pfn.Minimum, Math.Min(pfn.Maximum, MeterCal.PFull(key))); show(); };
            pfn.ValueChanged += delegate { if (!pfm.Checked) MeterCal.SetPFull(key, (int)pfn.Value); };      // « Fonction du mode » : la valeur fixe enregistrée est gardée
            EventHandler lim = delegate { show(); }; pl.CheckedChanged += lim; pa.CheckedChanged += lim;
            cal.Click += delegate
            {
                if (!rig.Live) { MessageBox.Show(this, "Connectez d'abord le poste.", "Étalonnage"); return; }
                MeterCal.SetPMax(key, (int)pm.Value);
                if (MessageBox.Show(this, "L'étalonnage va demander " + string.Join(", ", MeterCal.Steps((int)pm.Value).ConvertAll<string>(delegate(int w) { return w + " W"; }).ToArray()) + ".\nVous réglez la puissance du poste et vous émettez une porteuse à chaque palier ; l'antenne doit être adaptée (ou une charge fictive). Continuer ?", "Étalonnage du wattmètre", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;
                { CalDlg d = new CalDlg(rig); d.FormClosed += delegate { show(); }; d.Show(this); }
            };
            clr.Click += delegate { MeterCal.SavePoints(key, new List<double[]>()); show(); };
            show(); if (!MeterCal.Has(rig.Def, "po")) { cal.Enabled = false; pfn.Enabled = false; clr.Enabled = false; }
        }
        // ---- Réglage autres S-mètres : SWR, ALC, COMP, Id, Vdd (valeur lue sur le poste <-> lecture brute, puis extrapolation)
        void OtherScalePage()
        {
            Wipe(); Head("Réglage autres S-mètres", "Pour chaque vumètre, vous émettez, vous lisez la valeur réelle sur le poste et vous la saisissez : le programme relie sa lecture à cette valeur puis extrapole toute l'échelle. Un point suffit, plusieurs sont plus justes.");
            if (rig == null || rig.Def == null || !MeterCal.Active(rig.Def)) { Lbl("Ce poste n'a pas de vumètre d'émission (Po, SWR, ALC, COMP, Id, Vdd) à graduer.", 6, 100, 580); return; }
            string key = rig.Def.Key; int y = 100;
            foreach (string id in MeterTestDlg.Ids)
            {
                if (!MeterCal.Has(rig.Def, id)) continue; string mid = id; Lbl(MeterTestDlg.Name(mid), 6, y + 3, 130); Label st = Lbl("", 140, y + 3, 190); Button b = Mk("Étalonner…", 336, y, 120), c = Mk("Effacer", 466, y, 100);
                Action show = delegate { int n = MeterCal.Points(key, mid).Count; st.Text = n == 0 ? "échelle par défaut" : "étalonné (" + n + " point" + (n > 1 ? "s" : "") + ")"; c.Enabled = n > 0; };
                b.Click += delegate
                {
                    if (!rig.Live) { MessageBox.Show(this, "Connectez d'abord le poste.", "Étalonnage"); return; }
                    { MeterTestDlg d = new MeterTestDlg(rig, mid); d.FormClosed += delegate { show(); }; d.Show(this); }
                };
                c.Click += delegate { MeterCal.SavePoints(key, mid, new List<double[]>()); show(); }; show(); y += 40;
            }
            Label h = Lbl("Valeurs d'origine : SWR 1 à ∞ (3 au milieu), ALC 0 à 100 %, COMP 0 / 10 / 30 dB, Id jusqu'à 15 A, Vdd jusqu'à la pleine échelle réglée dans « Réglage S-mètre puissance ».", 6, y + 8, 584); h.Height = 50; h.ForeColor = T.Dim;
        }
        // ---- Réglage Width / RF PWR (FT-2000) : le bouton affiche des Hz / des watts au lieu de la valeur brute du poste
        void KnobScalePage()
        {
            Wipe(); Head("Réglage Width / CONT / RF PWR", "Les boutons WIDTH et CONT affichent des fréquences en Hz et le bouton RF PWR la puissance en W, au lieu de la valeur interne du poste. Vous réglez le poste sur chaque valeur et le programme relève la position correspondante.");
            if (rig == null || rig.Def == null || !MeterCal.KnobAny(rig.Def)) { Lbl("Ce poste n'a pas de bouton Width, CONT ou RF PWR à graduer.", 6, 100, 580); return; }
            string key = rig.Def.Key; int y = 100;
            foreach (string kid in new string[] { "width", "widthcw", "contf", "rfpwr" })
            {
                if (!MeterCal.KnobActive(rig.Def, rig.Def.Find(kid == "rfpwr" ? "pwr" : kid == "widthcw" ? "width" : kid))) continue;
                string id = kid; Lbl(KnobCalDlg.Title(id), 6, y + 3, 200); Label st = Lbl("", 210, y + 3, 150); Button b = Mk("Étalonner…", 366, y, 120), c = Mk("Effacer", 496, y, 90);
                Action show = delegate { int n = MeterCal.Points(key, id).Count; st.Text = n == 0 ? "valeur brute du poste" : "étalonné (" + n + " point" + (n > 1 ? "s" : "") + ")"; c.Enabled = n > 0; };
                b.Click += delegate
                {
                    if (!rig.Live) { MessageBox.Show(this, "Connectez d'abord le poste.", "Étalonnage"); return; }
                    if (id == "rfpwr" && MessageBox.Show(this, "L'étalonnage de RF PWR demande " + string.Join(", ", MeterCal.Steps(MeterCal.PMax(key)).ConvertAll<string>(delegate(int w) { return w + " W"; }).ToArray()) + " (puissance max : " + MeterCal.PMax(key) + " W, réglable dans « Réglage S-mètre puissance »).\nVous réglez le bouton RF PWR du poste sur chaque valeur ; il n'y a pas d'émission. Continuer ?", "Étalonnage RF PWR", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;
                    { KnobCalDlg d = new KnobCalDlg(rig, id); d.FormClosed += delegate { show(); }; d.Show(this); }
                };
                c.Click += delegate { MeterCal.SavePoints(key, id, new List<double[]>()); show(); }; show(); y += 40;
            }
            { Ctl tb = rig.Def.Find("txbpf"); if (rig.Def.Fk == "ft2000" && tb != null) { CheckBox lim = new CheckBox(); lim.Text = "Limiter le TX BPF à 50-3000 en USB / LSB (sans la touche FT8/FT4)"; lim.SetBounds(6, y + 4, 584, 24); lim.ForeColor = T.Text; lim.Checked = Cfg.GetBool("txbpf.lim." + key, false); page.Controls.Add(lim); Label lh = Lbl("Coché : la position 50-4000 disparaît du TX BPF en USB et LSB tant que la touche FT8/FT4 est éteinte, et si le poste était sur 50-4000 il repasse automatiquement sur 50-3000.", 6, y + 30, 584); lh.Height = 40; lh.ForeColor = T.Dim; lim.CheckedChanged += delegate { Cfg.SetBool("txbpf.lim." + key, lim.Checked); Cfg.Save(); rig.TxbpfLimit(); }; y += 78; } }
            Label h = Lbl("Width SSB (USB, LSB, DATA-U, DATA-L) et Width CW (CW-U, CW-L) ont chacun leur étalonnage ; en AM et FM le WIDTH est inactif et sa valeur n'est pas affichée. Width CW d'origine : minimum du bouton = 25 Hz, milieu = 300 Hz, maximum = 2000 Hz (à étalonner). Width SSB d'origine : position 1 = 200 Hz, 16 = 2400 Hz, 31 = 4000 Hz (droites entre ces points, jamais au-delà de 4000 Hz). CONT d'origine : position 1 = 100 Hz, 20 = 2000 Hz, 40 = 4000 Hz (valeurs supposées, à étalonner). RF PWR : tant qu'il n'est pas étalonné, la valeur brute du poste est affichée en W ; une fois étalonné, la pleine échelle du bouton est la puissance max.", 6, y + 8, 584); h.Height = 140; h.ForeColor = T.Dim;
        }
        void RosPage()
        {
            Wipe(); Head("Alerte ROS", "En émission, si le ROS lu sur le poste dépasse le seuil, bips continus jusqu'à ce que vous les arrêtiez (bouton de la fenêtre d'alerte). Réglages communs à tous les postes ; sans lecture du ROS, rien ne se déclenche.");
            CheckBox on = new CheckBox(); on.Text = "Alerte ROS activée"; on.SetBounds(6, 96, 300, 24); on.ForeColor = T.Text; on.Checked = RosGuard.On; page.Controls.Add(on); on.CheckedChanged += delegate { Cfg.SetBool("ros.on", on.Checked); Cfg.Save(); };
            Lbl("Seuil de ROS", 6, 128, 200); NumericUpDown ns = Num(1.1m, 20m, 0.1m, 1, (decimal)RosGuard.Threshold, 230, 126, 70); ns.ValueChanged += delegate { Cfg.SetInt("ros.seuil", (int)Math.Round(ns.Value * 100)); Cfg.Save(); };
            Lbl("Délai avant déclenchement (s)", 6, 158, 220); NumericUpDown nd = Num(0m, 10m, 0.05m, 2, RosGuard.DelayMs / 1000m, 230, 156, 70); nd.ValueChanged += delegate { Cfg.SetInt("ros.delai", (int)Math.Round(nd.Value * 1000)); Cfg.Save(); };
            Lbl("0 = immédiat ; de 0,05 en 0,05 s jusqu'à 10 s", 310, 158, 280).ForeColor = T.Dim;
            Lbl("Fréquence des bips (Hz)", 6, 188, 220); NumericUpDown nf = Num(200m, 8000m, 50m, 0, RosGuard.Freq, 230, 186, 70); nf.ValueChanged += delegate { Cfg.SetInt("ros.freq", (int)nf.Value); Cfg.Save(); };
            Lbl("Volume des bips (%)", 6, 218, 220); NumericUpDown nv = Num(1m, 100m, 1m, 0, RosGuard.Volume, 230, 216, 70); nv.ValueChanged += delegate { Cfg.SetInt("ros.vol", (int)nv.Value); Cfg.Save(); };
            Lbl("Intervalle entre bips (s)", 6, 248, 220); NumericUpDown np = Num(0.05m, 2m, 0.05m, 2, RosGuard.IntervalMs / 1000m, 230, 246, 70); np.ValueChanged += delegate { Cfg.SetInt("ros.pause", (int)Math.Round(np.Value * 1000)); Cfg.Save(); };
            Lbl("Extinction seule après (s)", 330, 248, 170); NumericUpDown ne = Num(0.5m, 30m, 0.5m, 1, RosGuard.ClearMs / 1000m, 510, 246, 70); ne.ValueChanged += delegate { Cfg.SetInt("ros.eteint", (int)Math.Round(ne.Value * 1000)); Cfg.Save(); };
            CheckBox kp = new CheckBox(); kp.Text = "Laisser la puissance réduite de sécurité (sinon elle est rétablie quand l'alerte s'éteint)"; kp.SetBounds(6, 306, 584, 24); kp.ForeColor = T.Text; kp.Checked = RosGuard.KeepReduced; page.Controls.Add(kp); kp.CheckedChanged += delegate { Cfg.SetBool("ros.garder", kp.Checked); Cfg.Save(); };
            Button tb = Mk("Essai du bip", 320, 216, 130); tb.Click += delegate { RosGuard.TestBeep(); };
            CheckBox dr = new CheckBox(); dr.Text = "Faire chuter la puissance à (0 % = minimum du poste)"; dr.SetBounds(6, 280, 400, 24); dr.ForeColor = T.Text; dr.Checked = RosGuard.Drop; page.Controls.Add(dr); dr.CheckedChanged += delegate { Cfg.SetBool("ros.chute", dr.Checked); Cfg.Save(); };
            TrackBar npc = new TrackBar(); npc.Minimum = 0; npc.Maximum = 100; npc.TickFrequency = 5; npc.SmallChange = 1; npc.LargeChange = 5; npc.AutoSize = false; npc.SetBounds(410, 272, 130, 32); npc.Value = Math.Max(0, Math.Min(100, RosGuard.DropPct)); page.Controls.Add(npc);
            Label npl = Lbl(npc.Value + " %", 544, 282, 50);
            npc.ValueChanged += delegate { Cfg.SetInt("ros.pct", npc.Value); Cfg.Save(); npl.Text = npc.Value + " %"; RosGuard.ReapplyDrop(); };
            CheckBox tv = new CheckBox(); tv.Text = "Test en VOX du poste (sinon PTT par CAT)"; tv.SetBounds(6, 332, 380, 24); tv.ForeColor = T.Text; tv.Checked = RosGuard.TestVox; page.Controls.Add(tv); tv.CheckedChanged += delegate { Cfg.SetBool("ros.vox", tv.Checked); Cfg.Save(); };
            Button tt = Mk("Test : TUNE 1500 Hz à la puissance de sécurité", 6, 360, 380); tt.Click += delegate { TuneMic.StartSafe(rig, tv.Checked); };
            // rouge pendant l'émission du test (puissance de sécurité), comme le bouton TUNE
            Action recolor = delegate { bool act = TuneMic.SafeActiveFor(rig); tt.BackColor = act ? TuneMic.ColOn : T.Panel2; tt.Text = act ? "● TEST EN COURS (" + TuneMic.Left + " s) — cliquer pour arrêter" : "Test : TUNE 1500 Hz à la puissance de sécurité"; };
            Action rc = delegate { if (!tt.IsDisposed) { try { tt.BeginInvoke(recolor); } catch { } } }; TuneMic.Changed += rc; tt.Disposed += delegate { TuneMic.Changed -= rc; }; recolor();
            Label hint = Lbl("Le test émet le TUNE à la puissance réduite (durée et niveau : onglet Bouton TUNE) puis remet la puissance d'origine. Second clic = arrêt.", 6, 394, 584); hint.Height = 34; hint.ForeColor = T.Dim;
            // ---- étalonnage du ROS (tous les postes qui lisent le ROS) : la lecture du poste est calée sur le ROS réel ; l'alerte et les vumètres s'en servent
            Label ch = Lbl("Étalonnage du ROS", 6, 436, 300); ch.Font = new Font("Segoe UI Semibold", 11f); ch.ForeColor = T.Amber;
            Label cdesc = Lbl("Émettez sur une charge de ROS connu (ou lisez le ROS sur un appareil de mesure) et saisissez la valeur réelle : le programme la fait coïncider avec la lecture du poste. Plusieurs mesures sont possibles, « Passer » saute une étape, le reste est extrapolé.", 6, 462, 584); cdesc.Height = 48; cdesc.ForeColor = T.Dim;
            Label cst = Lbl("", 6, 520, 250); Button cbtn = Mk("Étalonner le ROS…", 262, 514, 190), cclr = Mk("Effacer", 460, 514, 110);
            Ctl swc = rig != null && rig.Def != null ? rig.Def.Find("swr") : null; bool hasSwr = swc != null && swc.HasCat; string rk = rig != null && rig.Def != null ? rig.Def.Key : "";
            Action cshow = delegate { if (!hasSwr) { cst.Text = "ce poste ne donne pas le ROS"; cbtn.Enabled = cclr.Enabled = false; return; } List<double[]> cp = MeterCal.Points(rk, "swr"); int n = cp.Count; cst.Text = n == 0 ? "échelle d'origine" : !MeterCal.SwrPtsOk(cp) ? "étalonnage à refaire (ignoré)" : "étalonné (" + n + " point" + (n > 1 ? "s" : "") + ")"; cclr.Enabled = n > 0; };
            cbtn.Click += delegate { if (!rig.Live) { MessageBox.Show(this, "Connectez d'abord le poste.", "Étalonnage du ROS"); return; } { SwrCalDlg d = new SwrCalDlg(rig); d.FormClosed += delegate { cshow(); }; d.Show(this); } };
            cclr.Click += delegate { MeterCal.SavePoints(rk, "swr", new List<double[]>()); cshow(); };
            cshow();
        }
        void UpdatePage()
        {
            Wipe(); Head("Mise à jour", "Version installée : " + MainForm.Version + ". La dernière version publiée sur GitHub peut être installée en un clic ; seul le programme est remplacé (réglages, dispositions, commandes et journal restent en place).");
            CheckBox au = new CheckBox(); au.Text = "Mise à jour automatique : vérifier la dernière version au démarrage"; au.SetBounds(6, 110, 580, 24); au.ForeColor = T.Text; au.Checked = Updater.AutoOn; page.Controls.Add(au);
            au.CheckedChanged += delegate { Cfg.SetBool("maj.auto", au.Checked); Cfg.Save(); };
            Label ex = Lbl("À jour : rien n'est dit. Sinon une fenêtre propose la mise à jour (un clic), avec la liste de ce qui peut être conservé ou remis à zéro, et une copie de sécurité des réglages.", 6, 140, 584); ex.Height = 54; ex.ForeColor = T.Dim;
            Button go = Mk("Vérifier et mettre à jour maintenant", 6, 210, 320); go.Click += delegate { Cursor = Cursors.WaitCursor; try { if (RunUpdate != null) RunUpdate(); } finally { Cursor = Cursors.Default; } };
            Button ig = Mk("Proposer de nouveau la version ignorée", 6, 252, 320); ig.Enabled = Cfg.Get("maj.ignore", "").Length > 0; ig.Click += delegate { Cfg.Set("maj.ignore", ""); Cfg.Save(); ig.Enabled = false; };
        }
        // Log de dépannage : rapport complet (ordinateur, réglages sans mots de passe, état de l'ampli et du son LAN, événements des dernières 24 h) à envoyer pour analyse
        void DiagPage()
        {
            Wipe(); Head("Log de dépannage", "Rapport de configuration et d'événements des dernières 24 h (les plus anciens sont effacés). Les mots de passe, jetons et clés sont masqués. Cliquez sur Exporter pour l'enregistrer dans un fichier à transmettre.");
            TextBox tb = new TextBox(); tb.Multiline = true; tb.ReadOnly = true; tb.ScrollBars = ScrollBars.Both; tb.WordWrap = false; tb.Font = new Font("Consolas", 8.5f); tb.BackColor = Color.FromArgb(14, 18, 26); tb.ForeColor = T.Text; tb.BorderStyle = BorderStyle.FixedSingle; tb.SetBounds(6, 142, 586, 420); page.Controls.Add(tb);
            Action fill = delegate { Cursor.Current = Cursors.WaitCursor; try { tb.Text = DiagLog.Build(); tb.SelectionStart = tb.TextLength; tb.ScrollToCaret(); } finally { Cursor.Current = Cursors.Default; } };
            Button rf = Mk("Actualiser", 6, 104, 120); rf.Click += delegate { fill(); };
            Button ex = Mk("Exporter…", 472, 104, 120); ex.Click += delegate
            {
                using (SaveFileDialog sd = new SaveFileDialog { Filter = "Texte (*.txt)|*.txt", FileName = "hamradiolink-depannage-" + DateTime.Now.ToString("yyyyMMdd-HHmm") + ".txt" })
                    if (sd.ShowDialog(this) == DialogResult.OK) { try { System.IO.File.WriteAllText(sd.FileName, DiagLog.Build(), new System.Text.UTF8Encoding(true)); MessageBox.Show(this, "Rapport enregistré :\n" + sd.FileName, "Log de dépannage", MessageBoxButtons.OK, MessageBoxIcon.Information); } catch (Exception er) { MessageBox.Show(this, "Enregistrement impossible : " + er.Message, "Log de dépannage"); } }
            };
            fill();
        }
        void LogPage()
        {
            Wipe(); Head("Journal des commandes", "Enregistre les commandes envoyées, les réponses du poste, les erreurs et les événements (connexion, partage, paires com0com, serveur) dans UN fichier par jour (dossier « logs » à côté du programme). Les fichiers plus vieux que la durée choisie sont supprimés.");
            CheckBox on = new CheckBox(); on.Text = "Écrire le journal"; on.SetBounds(6, 100, 400, 24); on.ForeColor = T.Text; on.Checked = Cfg.GetBool("log.on", true); page.Controls.Add(on);
            CheckBox det = new CheckBox(); det.Text = "Journal détaillé (toutes les relectures périodiques : fichier beaucoup plus gros)"; det.SetBounds(6, 130, 580, 24); det.ForeColor = T.Text; det.Checked = Cfg.GetBool("log.detail", false); page.Controls.Add(det);
            Label ld = new Label(); ld.Text = "Archives : 24 h au plus (réinitialisé à 25 Mo)"; ld.SetBounds(6, 166, 400, 24); page.Controls.Add(ld);
            NumericUpDown nd = new NumericUpDown(); nd.Minimum = 1; nd.Maximum = 60; nd.Value = Math.Max(1, Math.Min(60, Cfg.GetInt("log.days", 7))); nd.SetBounds(140, 163, 70, 24); nd.Visible = false; nd.BackColor = T.Panel2; nd.ForeColor = T.Text; page.Controls.Add(nd);
            Label info = new Label(); info.SetBounds(6, 204, 584, 60); info.ForeColor = T.Cyan; page.Controls.Add(info);
            Action upd = delegate { string f = CatLog.TodayFile; info.Text = "Fichier du jour : " + f + (System.IO.File.Exists(f) ? "  (" + (new System.IO.FileInfo(f).Length / 1024) + " Ko)" : "  (pas encore créé)"); };
            Action save = delegate { Cfg.SetBool("log.on", on.Checked); Cfg.SetBool("log.detail", det.Checked); Cfg.SetInt("log.days", (int)nd.Value); Cfg.Save(); CatLog.Reload(); upd(); };
            on.CheckedChanged += delegate { save(); }; det.CheckedChanged += delegate { save(); }; nd.ValueChanged += delegate { save(); }; upd();
            Button op = Mk("Ouvrir le dossier du journal", 6, 270, 260); op.Click += delegate { try { System.IO.Directory.CreateDirectory(CatLog.Dir); System.Diagnostics.Process.Start(CatLog.Dir); } catch { } };
            Button cl = Mk("Fermer", 500, 380, 90); cl.Click += delegate { Close(); };
        }
        // ports de réception des QSO du journal (WSJT-X, N1MM, ADIF) : mêmes ports par défaut que le logiciel remplacé
        void PortsPage()
        {
            Wipe(); Head("Réglages des ports", "Ports UDP où HamRadioLink reçoit les QSO enregistrés par WSJT-X (0 = inutilisé). Un même port ne peut être écouté que par un seul programme à la fois.");
            Journal.PortDef[] ps = Journal.WsjtListener.Ports; TextBox[] tb = new TextBox[ps.Length]; int y = 98;
            for (int i = 0; i < ps.Length; i++)
            {
                Label l = new Label(); l.Text = ps[i].Label; l.SetBounds(6, y + 4, 250, 34); page.Controls.Add(l);
                tb[i] = new TextBox(); tb[i].SetBounds(260, y, 64, 24); tb[i].Text = ps[i].Value.ToString(); tb[i].BackColor = T.Panel2; tb[i].ForeColor = T.Text; page.Controls.Add(tb[i]);
                Label e = new Label(); e.Text = "Défaut " + ps[i].Default + " — " + ps[i].Example; e.ForeColor = T.Dim; e.SetBounds(332, y + 4, 262, 34); page.Controls.Add(e); y += 40;
            }
            Label o = new Label(); o.Text = "Autres ports : serveur de commande IP 7809 (bouton Serveur) ; MariaDB installé 3306 (bouton Base… du journal) ; MariaDB intégré 3307."; o.ForeColor = T.Cyan; o.SetBounds(6, y + 4, 584, 36); page.Controls.Add(o);
            Label st = new Label(); st.SetBounds(6, y + 44, 584, 36); st.ForeColor = T.Cyan; page.Controls.Add(st);
            Action show = delegate { st.Text = Journal.WsjtListener.Open.Count == 0 ? "Aucun port ouvert. " + Journal.WsjtListener.Error.Replace("\r\n", " ") : "Ports ouverts : " + string.Join(", ", Journal.WsjtListener.Open.ConvertAll(x => x.ToString()).ToArray()) + (Journal.WsjtListener.Error.Length > 0 ? " — occupés : " + Journal.WsjtListener.Error.Replace("\r\n", " ") : ""); }; show();
            Button ap = Mk("Appliquer", 6, 380, 110); ap.Click += delegate
            {
                for (int i = 0; i < tb.Length; i++) { int v; if (!int.TryParse(tb[i].Text.Trim(), out v) || v < 0 || v > 65535) { MessageBox.Show(this, "Port invalide : " + ps[i].Label, "Ports"); return; } }
                for (int i = 0; i < tb.Length; i++) ps[i].Value = int.Parse(tb[i].Text.Trim());
                Cfg.Save(); Journal.WsjtListener.Restart(); show();
            };
            Button df = Mk("Valeurs par défaut", 126, 380, 150); df.Click += delegate { for (int i = 0; i < tb.Length; i++) tb[i].Text = ps[i].Default.ToString(); };
            Button cl = Mk("Fermer", 500, 380, 90); cl.Click += delegate { Close(); };
        }
        void Manual()
        {
            Wipe(); Head("Commande manuelle", "Envoie une commande brute au poste (CAT texte, ex. FA;  — pour un poste CI-V : octets en hexadécimal, ex. 03). Les réponses apparaissent dans le moniteur. À manier avec précaution : la commande agit sur le vrai poste.");
            TextBox t = new TextBox(); t.SetBounds(6, 100, 400, 24); t.BackColor = T.Panel2; t.ForeColor = T.Text; t.BorderStyle = BorderStyle.FixedSingle; page.Controls.Add(t);
            Button s = Mk("Envoyer", 416, 96, 110); s.Click += delegate { if (rig.Link == null) { MessageBox.Show(this, "Le poste n'est pas connecté.", "Commande"); return; } if (t.Text.Trim().Length > 0) rig.Raw(t.Text.Trim()); };
            Button m = Mk("Ouvrir le moniteur CAT", 6, 140, 220); m.Click += delegate { if (OpenMonitor != null) OpenMonitor(); };
            Button cl = Mk("Fermer", 500, 380, 90); cl.Click += delegate { Close(); };
        }
    }

    // Export / import par parties : réglages du logiciel et dispositions, réglages du poste (relevés en direct), menu interne du poste (Yaesu à menus « EXnnn »)
    public static class Backup
    {
        static readonly string[] noRadio = { "ptt", "mox", "beacon", "tune", "tunemic", "rosmeas", "meqwin", "tuner", "poff", "pon", "power_on", "pwr_off" };
        // postes dont le menu interne se lit / s'écrit par EXnnn (3 chiffres), d'après les catalogues des manuels
        static readonly string[] menuRadios = { "ft2000", "ftdx5000", "ftdx5000-f9pk", "ft450", "ft950", "ft991a", "ft991a-df5dp", "ftdx3000" };
        public static int MenuFrom = 1, MenuTo = 199;   // plage des menus lus (le test la réduit)
        public static bool HasMenu(RadioDef r) { return r != null && (Array.IndexOf(menuRadios, Radios.Fam(r.Key)) >= 0 || Radios.Fam(r.Key) == "ftdx10"); }

        public static string Dump(RadioDef cur, Rig rig) { return Dump(cur, rig, true, true, false, null, null); }
        public static string Dump(RadioDef cur, Rig rig, bool app, bool radio, bool menu, Action<string> say, Func<bool> cancelled)
        {
            StringBuilder sb = new StringBuilder(); sb.AppendLine("# HamRadioLink " + MainForm.Version + " - sauvegarde " + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + (cur != null ? " - poste " + cur.Key : ""));
            if (app)
            {
                sb.AppendLine("[[settings.ini]]"); sb.Append(Cfg.Dump());
                try
                {
                    foreach (string f in Directory.GetFiles(Cfg.Dir, "*.ini"))
                    {
                        string n = Path.GetFileName(f); if (n.Equals("settings.ini", StringComparison.OrdinalIgnoreCase)) continue;
                        sb.AppendLine("[[" + n + "]]"); foreach (string l in File.ReadAllLines(f, Encoding.UTF8)) if (l.Trim().Length > 0) sb.AppendLine(l);
                    }
                }
                catch { }
            }
            if (radio && rig.Link != null && cur != null)
            {
                sb.AppendLine("[[radio:" + cur.Key + "]]");
                foreach (Ctl c in cur.C)
                {
                    if (!c.HasCat || c.Set.Length == 0 || Array.IndexOf(noRadio, c.Id) >= 0) continue; string v = rig.Get(c.Id); if (v == null) continue;
                    if (c.K == Kind.Toggle) sb.AppendLine(c.Id + "=" + (rig.IsOn(c) ? "1" : "0"));
                    else if (c.K == Kind.Knob) sb.AppendLine(c.Id + "=" + v);
                    else if (c.K == Kind.Choice) { foreach (Item it in c.ItemList) if (it.Match(v)) { sb.AppendLine(c.Id + "=" + it.Code); break; } }
                }
            }
            if (menu && rig.Link != null && HasMenu(cur)) { sb.AppendLine("[[radiomenu:" + cur.Key + "]]"); if (cur.Fk == "ftdx10") ReadMenu10(rig, sb, say, cancelled ?? delegate { return false; }); else ReadMenu(rig, sb, say, cancelled ?? delegate { return false; }); }
            return sb.ToString();
        }

        // FTdx10 : menus à 6 chiffres (EXppssnn) lus d'après le tableau de la fenêtre Menu ; réponse brute gardée et renvoyée telle quelle
        static void ReadMenu10(Rig rig, StringBuilder sb, Action<string> say, Func<bool> cancelled)
        {
            int got = 0;
            for (int g = 0; g < MenuData.Groups.Length && !cancelled(); g++)
                for (int s = 0; s < MenuData.Subs[g].Length && !cancelled(); s++)
                    foreach (MenuLine l in MenuData.Lines(g, s))
                    {
                        if (cancelled()) break; if (l.Kind == "T") continue; if (say != null) say("Menu " + l.Cmd.Substring(2) + " (" + got + " lus)…");
                        string a = null; for (int i = 0; i < 3 && a == null; i++) a = rig.AskPrefix(l.Cmd + ";", l.Cmd, 700);
                        if (a != null && a.IndexOf(l.Cmd) >= 0) { string t = a.Substring(a.IndexOf(l.Cmd)).Trim(); if (t.Length > l.Cmd.Length + 1) { sb.AppendLine(t); got++; } }
                    }
        }
        // Lit les menus 001 à 199 : la réponse brute (ex. « EX0850; ») est gardée telle quelle et renvoyée telle quelle à la restauration. Arrêt après 20 numéros muets de suite (ou dès le menu 030 si le poste ne répond à aucun).
        static void ReadMenu(Rig rig, StringBuilder sb, Action<string> say, Func<bool> cancelled)
        {
            int miss = 0, got = 0;
            for (int n = MenuFrom; n <= MenuTo && !cancelled(); n++)
            {
                string pre = "EX" + n.ToString("000"); if (say != null) say("Menu " + n.ToString("000") + " (" + got + " lus)…");
                string a = rig.AskPrefix(pre + ";", pre, 700); if (a == null) a = rig.AskPrefix(pre + ";", pre, 700);
                if (a != null && a.StartsWith(pre) && a.Length > pre.Length) { sb.AppendLine(a.Trim()); got++; miss = 0; } else { miss++; if (got == 0 ? n - MenuFrom >= 29 : miss >= 20) break; }
            }
        }

        // Parties présentes dans un fichier : "app", "radio", "menu"
        public static List<string> Parts(string text)
        {
            List<string> l = new List<string>();
            foreach (string raw in text.Replace("\r\n", "\n").Split('\n')) { string s = raw.Trim(); if (!(s.StartsWith("[[") && s.EndsWith("]]"))) continue; string n = s.Substring(2, s.Length - 4); if (n.StartsWith("rig") && !n.EndsWith(".ini")) continue; string p =n.StartsWith("radiomenu:") ? "menu" : n.StartsWith("radio:") ? "radio" : "app"; if (!l.Contains(p)) l.Add(p); }
            return l;
        }
        // Poste d'origine du menu / des réglages (ex. « ft2000 »), vide si inconnu
        public static string RadioOf(string text) { System.Text.RegularExpressions.Match m = System.Text.RegularExpressions.Regex.Match(text, @"\[\[radio(?:menu)?:([^\]]+)\]\]"); return m.Success ? m.Groups[1].Value : ""; }

        // ----- Export / import d'UN poste : disposition (toutes fenêtres), commandes (CAT, personnalisées) et réglages d'affichage de ce poste -----
        static readonly string[] rigKinds = { "layout", "cat", "custom" };
        static readonly string[] rigPrefixes = { "analog.", "lock.", "cal.", "note." };
        public static string DumpRig(RadioDef r)
        {
            StringBuilder sb = new StringBuilder(); string k = r.Key;
            sb.AppendLine("# HamRadioLink " + MainForm.Version + " - poste seul " + k + " - " + DateTime.Now.ToString("yyyy-MM-dd HH:mm")); sb.AppendLine("[[rig:" + k + "]]");
            if (r.Portrait) sb.AppendLine("[[rigportrait:1]]");
            if (r.BaseKey != null) { sb.AppendLine("[[rigclone:" + r.BaseKey + "]]"); sb.AppendLine("[[rigname:" + UserRadios.CleanName(r.Name) + "]]"); }   // 2.04 : poste créé par copie
            foreach (string kind in rigKinds)
            {
                string f = Path.Combine(Cfg.Dir, k + "." + kind + ".ini"); if (!File.Exists(f)) continue;
                sb.AppendLine("[[rigfile:" + kind + "]]"); foreach (string l in File.ReadAllLines(f, Encoding.UTF8)) if (l.Trim().Length > 0) sb.AppendLine(l);
            }
            sb.AppendLine("[[rigcfg]]");
            if (r.BaseKey != null) { foreach (KeyValuePair<string, string> kv in UserRadios.CfgOf(k)) sb.AppendLine(kv.Key + "=" + kv.Value); }   // copie : TOUS les réglages du poste (annexes, paramètres)
            else foreach (string line in Cfg.Dump().Replace("\r\n", "\n").Split('\n')) foreach (string p in rigPrefixes) if (line.StartsWith(p + k + ".", StringComparison.Ordinal)) sb.AppendLine(line);
            return sb.ToString();
        }
        public static string CloneBase(string text) { System.Text.RegularExpressions.Match m = System.Text.RegularExpressions.Regex.Match(text, @"^\[\[rigclone:([^\]]+)\]\]", System.Text.RegularExpressions.RegexOptions.Multiline); return m.Success ? m.Groups[1].Value.Trim() : ""; }
        public static string CloneName(string text) { System.Text.RegularExpressions.Match m = System.Text.RegularExpressions.Regex.Match(text, @"^\[\[rigname:([^\]]+)\]\]", System.Text.RegularExpressions.RegexOptions.Multiline); return m.Success ? UserRadios.CleanName(m.Groups[1].Value) : ""; }
        // Poste d'un fichier « poste seul » (vide si ce n'en est pas un)
        public static string RigOf(string text) { System.Text.RegularExpressions.Match m = System.Text.RegularExpressions.Regex.Match(text, @"^\[\[rig:([^\]]+)\]\]", System.Text.RegularExpressions.RegexOptions.Multiline); return m.Success ? m.Groups[1].Value.Trim() : ""; }
        // Restaure ce seul poste ; retourne le nombre de blocs écrits (0 = fichier sans rien d'utile). Le reste de la configuration n'est pas touché.
        public static int ImportRig(string text)
        {
            string k = RigOf(text); if (k.Length == 0 || k != Path.GetFileName(k) || k.IndexOfAny(new[] { '/', '\\', ':' }) >= 0) return 0;
            string cbase = CloneBase(text); bool clone = cbase.Length > 0;
            if (clone) { if (!k.StartsWith("u-") || cbase.StartsWith("u-") || Radios.ByKey(cbase) == null) return 0; UserRadios.Add(k, cbase, CloneName(text).Length > 0 ? CloneName(text) : k); if (text.Contains("[[rigportrait:1]]")) UserRadios.SetPortrait(k, true); }   // 2.04 : le fichier crée (ou remplace) un poste copié
            Dictionary<string, StringBuilder> files = new Dictionary<string, StringBuilder>(); StringBuilder cfg = null, cur = null;
            foreach (string raw in text.Replace("\r\n", "\n").Split('\n'))
            {
                string l = raw.TrimEnd();
                if (l.StartsWith("[[") && l.EndsWith("]]"))
                {
                    string n = l.Substring(2, l.Length - 4); cur = null;
                    if (n.StartsWith("rigfile:")) { string kind = n.Substring(8); if (Array.IndexOf(rigKinds, kind) >= 0) { cur = new StringBuilder(); files[kind] = cur; } }
                    else if (n == "rigcfg") { cfg = new StringBuilder(); cur = cfg; }
                }
                else if (cur != null && l.Length > 0 && l[0] != '#') cur.AppendLine(l);
            }
            int c = 0;
            foreach (string kind in rigKinds)
            {
                string f = Path.Combine(Cfg.Dir, k + "." + kind + ".ini");
                try { if (files.ContainsKey(kind)) { File.WriteAllText(f, files[kind].ToString().Replace("\n", "\r\n"), Encoding.UTF8); c++; } else if (File.Exists(f)) File.Delete(f); } catch { }
            }
            if (clone) foreach (KeyValuePair<string, string> kv in UserRadios.CfgOf(k)) if (!Cfg.IsLive(kv.Key)) Cfg.Remove(kv.Key);
            foreach (string p in rigPrefixes) Cfg.RemovePrefix(p + k + ".");
            if (cfg != null) foreach (string line in cfg.ToString().Replace("\r\n", "\n").Split('\n')) { int i = line.IndexOf('='); if (i <= 0) continue; string key = line.Substring(0, i).Trim(); if (Cfg.IsLive(key)) continue; if (clone && UserRadios.Rename(key, k, k) != null) { Cfg.Set(key, line.Substring(i + 1)); c++; continue; } foreach (string p in rigPrefixes) if (key.StartsWith(p + k + ".", StringComparison.Ordinal)) { Cfg.Set(key, line.Substring(i + 1)); c++; } }
            Cfg.Save(); return c;
        }

        // 2.05 : « Importer un poste dans un nouveau poste » : le fichier d'un poste (officiel, ou copie d'une autre personne) crée un NOUVEAU poste « u-… » sans toucher à rien d'existant ; portrait = vue smartphone (face tournée d'un quart de tour). Retourne null si réussi, sinon le message d'erreur.
        public static string ImportAsNew(string text, string name, bool portrait)
        {
            string k = RigOf(text); if (k.Length == 0 || k != Path.GetFileName(k) || k.IndexOfAny(new[] { '/', '\\', ':' }) >= 0) return "Ce fichier n'est pas la sauvegarde d'un seul poste.";
            string cbase = CloneBase(text); string bs = cbase.Length > 0 ? cbase : k; RadioDef b0 = null; try { b0 = Radios.ByKey(bs); } catch { }
            if (b0 == null || bs.StartsWith("u-") || b0.BaseKey != null) return "Le poste d'origine « " + bs + " » de ce fichier n'existe pas dans cette version du logiciel.";
            name = UserRadios.CleanName(name); if (name.Length == 0) return "Nom vide.";
            foreach (RadioDef r in Radios.All()) if (string.Equals(r.Name, name, StringComparison.OrdinalIgnoreCase)) return "Un poste porte déjà ce nom.";
            Dictionary<string, StringBuilder> files = new Dictionary<string, StringBuilder>(); StringBuilder cfg = null, cur = null;
            foreach (string raw in text.Replace("\r\n", "\n").Split('\n'))
            {
                string l = raw.TrimEnd();
                if (l.StartsWith("[[") && l.EndsWith("]]"))
                {
                    string n = l.Substring(2, l.Length - 4); cur = null;
                    if (n.StartsWith("rigfile:")) { string kind = n.Substring(8); if (Array.IndexOf(rigKinds, kind) >= 0) { cur = new StringBuilder(); files[kind] = cur; } }
                    else if (n == "rigcfg") { cfg = new StringBuilder(); cur = cfg; }
                }
                else if (cur != null && l.Length > 0 && l[0] != '#') cur.AppendLine(l);
            }
            string nk = UserRadios.NewKey(name); UserRadios.Add(nk, bs, name);
            foreach (string kind in rigKinds) { if (!files.ContainsKey(kind)) continue; try { File.WriteAllText(Path.Combine(Cfg.Dir, nk + "." + kind + ".ini"), files[kind].ToString().Replace("\n", "\r\n"), Encoding.UTF8); } catch { } }
            if (cfg != null) foreach (string line in cfg.ToString().Replace("\r\n", "\n").Split('\n')) { int i = line.IndexOf('='); if (i <= 0) continue; string nn = UserRadios.Rename(line.Substring(0, i).Trim(), k, nk); if (nn != null) Cfg.Set(nn, line.Substring(i + 1)); }
            UserRadios.Apart(nk); Cfg.Save();
            bool already = text.Contains("[[rigportrait:1]]"); if (already) UserRadios.SetPortrait(nk, true);
            if (portrait && !already) { UserRadios.SetPortrait(nk, true); RadioDef d = Radios.ByKey(nk); if (d != null) { d.LoadUser(); UserRadios.Portrait(d); d.SaveLayout(); d.SaveCustom(); d.SaveCat(); } }
            return null;
        }
        public static int Import(string text) { return Import(text, true, true, true); }
        // écrit les fichiers (app) et garde les réglages / le menu du poste en attente (appliqués à la prochaine connexion, ou tout de suite par ApplyPending) ; retourne le nombre de blocs
        public static int Import(string text, bool app, bool radio, bool menu)
        {
            int n = 0; string name = null; StringBuilder body = new StringBuilder();
            Action flush = delegate
            {
                if (name == null) return;
                if (name.StartsWith("radiomenu:")) { if (menu) { Cfg.Set("pendingmenu." + name.Substring(10), Enc(body.ToString())); n++; } }
                else if (name.StartsWith("radio:")) { if (radio) { Cfg.Set("pending." + name.Substring(6), Enc(body.ToString())); n++; } }
                else if (name.StartsWith("rig") && !name.EndsWith(".ini")) { }
                else if (!app) { }
                else if (name == "settings.ini") { if (Cfg.Import(body.ToString()) > 0) n++; }
                else if (name.EndsWith(".ini") && name == Path.GetFileName(name)) { try { File.WriteAllText(Path.Combine(Cfg.Dir, name), body.ToString().Replace("\n", "\r\n"), Encoding.UTF8); n++; } catch { } }
                body.Length = 0;
            };
            foreach (string raw in text.Replace("\r\n", "\n").Split('\n'))
            {
                string l = raw.TrimEnd();
                if (l.StartsWith("[[") && l.EndsWith("]]")) { flush(); name = l.Substring(2, l.Length - 4); }
                else if (name != null && l.Length > 0 && l[0] != '#') body.AppendLine(l);
            }
            flush(); Cfg.Save(); return n;
        }
        static string Enc(string s) { return Uri.EscapeDataString(s); }
        // applique les réglages et le menu en attente du poste (après connexion) ; retourne le nombre de commandes envoyées
        public static int ApplyPending(RadioDef cur, Rig rig)
        {
            int n = 0; string k = "pending." + cur.Key, e = Cfg.Get(k, "");
            if (e.Length > 0)
            {
                Cfg.Set(k, ""); Cfg.Save();
                foreach (string l in Uri.UnescapeDataString(e).Replace("\r\n", "\n").Split('\n'))
                {
                    int i = l.IndexOf('='); if (i <= 0) continue; Ctl c = cur.Find(l.Substring(0, i)); if (c == null || !c.HasCat || c.Set.Length == 0 || Array.IndexOf(noRadio, c.Id) >= 0) continue; string v = l.Substring(i + 1);
                    if (c.K == Kind.Toggle) rig.Set(c, v == "1" ? c.OnSend : c.OffSend); else if (c.K == Kind.Knob || c.K == Kind.Choice) rig.Set(c, v); else continue; n++;
                }
            }
            string km = "pendingmenu." + cur.Key, em = Cfg.Get(km, "");
            if (em.Length > 0 && HasMenu(cur))
            {
                Cfg.Set(km, ""); Cfg.Save();
                foreach (string l in Uri.UnescapeDataString(em).Replace("\r\n", "\n").Split('\n')) { string s = l.Trim(); if (s.StartsWith("EX") && s.EndsWith(";") && s.Length > 6) { rig.Raw(s + "{wait:150}"); n++; } }
            }
            return n;
        }
    }

    // Petite fenêtre : cases à cocher des parties à exporter / importer
    public class PartsDlg : Form
    {
        readonly CheckBox[] cb;
        public PartsDlg(string title, string intro, string[] labels, bool[] on, bool[] enabled)
        {
            Text = title; BackColor = T.Bg; ForeColor = T.Text; Font = new Font("Segoe UI", 9f); FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; ShowInTaskbar = false; StartPosition = FormStartPosition.CenterParent;
            Label l = new Label(); l.SetBounds(12, 10, 456, 44); l.Text = intro; Controls.Add(l); cb = new CheckBox[labels.Length]; int y = 60;
            for (int i = 0; i < labels.Length; i++) { cb[i] = new CheckBox(); cb[i].SetBounds(16, y, 450, 40); cb[i].Text = labels[i]; cb[i].Checked = on[i] && enabled[i]; cb[i].Enabled = enabled[i]; cb[i].ForeColor = enabled[i] ? T.Text : T.Dim; Controls.Add(cb[i]); y += 44; }
            Button ok = new Button(); ok.Text = "OK"; ok.SetBounds(262, y + 6, 100, 30); ok.FlatStyle = FlatStyle.Flat; ok.BackColor = T.Panel2; ok.ForeColor = T.Text; ok.DialogResult = DialogResult.OK; Controls.Add(ok); AcceptButton = ok;
            Button no = new Button(); no.Text = "Annuler"; no.SetBounds(370, y + 6, 100, 30); no.FlatStyle = FlatStyle.Flat; no.BackColor = T.Panel2; no.ForeColor = T.Text; no.DialogResult = DialogResult.Cancel; Controls.Add(no); CancelButton = no;
            ClientSize = new Size(480, y + 48);
        }
        public bool Checked(int i) { return cb[i].Checked; }
    }

    public class ExportDlg : Form
    {
        public bool Imported; readonly RadioDef cur; readonly Rig rig; readonly bool connected; Label status; Button b1, b2, b3; volatile bool cancel;
        public ExportDlg(RadioDef cur, Rig rig)
        {
            this.cur = cur; this.rig = rig; connected = rig != null && rig.Link != null; Text = "Export / import"; BackColor = T.Bg; ForeColor = T.Text; ClientSize = new Size(420, 170); StartPosition = FormStartPosition.CenterParent; Font = new Font("Segoe UI", 9f);
            FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; ShowInTaskbar = false;
            Label l = new Label(); l.SetBounds(12, 10, 396, 70); Controls.Add(l);
            l.Text = "Exporter : choisissez les parties à enregistrer (logiciel et dispositions, réglages du poste" + (HasMenuPart() ? ", menu interne du poste" : "") + ").\nImporter : choisissez les parties à restaurer ; les réglages du poste sont envoyés au poste connecté (ou à la prochaine connexion).";
            b1 = B("Exporter…", 12, 96, 120); b1.Click += delegate { Export(); }; b2 = B("Importer…", 142, 96, 120); b2.Click += delegate { Open(); }; b3 = B("Annuler", 292, 96, 116); b3.Click += delegate { cancel = true; Close(); }; CancelButton = b3;
            Label l2 = new Label(); l2.SetBounds(12, 140, 396, 34); l2.ForeColor = T.Dim; l2.Text = "Un seul poste (" + CmdServer.ModelName(cur) + ") : sa disposition, ses commandes et ses réglages d'affichage, sans toucher au reste du logiciel."; Controls.Add(l2);
            Button b4 = B("Exporter ce poste…", 12, 178, 196), b5 = B("Importer un poste…", 214, 178, 194);
            b4.Click += delegate { ExportRig(); }; b5.Click += delegate { ImportRig(); };
            Button b8 = B("Importer un poste dans un nouveau poste…", 12, 258, 396); b8.Click += delegate { ImportNew(); };
            Button b6 = B("Copier ce poste sous un nouveau nom…", 12, 218, 242), b7 = B("Supprimer cette copie", 260, 218, 148); b6.Click += delegate { CopyRig(); }; b7.Click += delegate { DeleteCopy(); }; b7.Enabled = cur.BaseKey != null; b6.Enabled = cur.Key != "ic7760";
            Label l3 = new Label(); l3.SetBounds(12, 298, 396, 48); l3.ForeColor = T.Dim; l3.Text = "Copie : nouveau poste dans la liste, avec TOUT de celui-ci (face, commandes, réglages annexes, paramètres). « Exporter ce poste » donne ensuite un fichier à envoyer pour l'intégrer à la liste officielle."; Controls.Add(l3);
            status = new Label(); status.SetBounds(12, 350, 396, 24); status.ForeColor = T.Dim; Controls.Add(status); ClientSize = new Size(420, 378);
        }
        void ExportRig()
        {
            using (SaveFileDialog d = new SaveFileDialog())
            {
                d.Filter = "Poste HamRadioLink (*.ini)|*.ini|Tous les fichiers|*.*"; d.FileName = "HamRadioLink-poste-" + cur.Key + "-" + DateTime.Now.ToString("yyyy-MM-dd") + ".ini"; if (d.ShowDialog(this) != DialogResult.OK) return;
                try { try { cur.SaveLayout(); cur.SaveCustom(); cur.SaveCat(); } catch { } File.WriteAllText(d.FileName, Backup.DumpRig(cur).Replace("\r\n", "\n").Replace("\n", "\r\n"), Encoding.UTF8); MessageBox.Show(this, "Poste exporté :\n" + d.FileName, "Export"); Close(); }
                catch (Exception ex) { MessageBox.Show(this, ex.Message, "Erreur"); }
            }
        }
        void ImportRig()
        {
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Filter = "Poste HamRadioLink (*.ini)|*.ini|Tous les fichiers|*.*"; if (d.ShowDialog(this) != DialogResult.OK) return;
                string txt; try { txt = File.ReadAllText(d.FileName, Encoding.UTF8); } catch (Exception ex) { MessageBox.Show(this, ex.Message, "Erreur"); return; }
                string k = Backup.RigOf(txt); if (k.Length == 0) { MessageBox.Show(this, "Ce fichier n'est pas une sauvegarde d'un seul poste (utilisez « Importer… » pour une sauvegarde complète).", "Importer"); return; }
                RadioDef rd = null; try { rd = Radios.ByKey(k); } catch { }
                string cbase = Backup.CloneBase(txt); bool newClone = rd == null && cbase.Length > 0 && k.StartsWith("u-") && !cbase.StartsWith("u-") && Radios.ByKey(cbase) != null;
                if (newClone)
                {
                    if (MessageBox.Show(this, "Ce fichier crée le nouveau poste « " + Backup.CloneName(txt) + " » (copie de « " + cbase + " »), avec sa face, ses commandes et ses réglages. Le logiciel redémarre.\n\nContinuer ?", "Importer un poste", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;
                    if (Backup.ImportRig(txt) == 0) { MessageBox.Show(this, "Rien à restaurer dans ce fichier.", "Importer"); return; }
                    Imported = true; DialogResult = DialogResult.OK; Close(); return;
                }
                if (rd == null) { MessageBox.Show(this, "Le poste « " + k + " » de ce fichier n'existe pas dans cette version du logiciel : import impossible.", "Importer un poste"); return; }
                string nm = CmdServer.ModelName(rd) + " (" + k + ")";
                if (MessageBox.Show(this, "ATTENTION — ce fichier est la sauvegarde du poste :\n\n        " + nm + "\n\nSa disposition, ses commandes et ses réglages d'affichage vont ÉCRASER la configuration actuelle de ce poste (le poste est déterminé par le fichier, pas par la fenêtre en cours). Le reste du logiciel n'est pas touché. Le logiciel redémarre.\n\nContinuer ?", "Importer un poste", MessageBoxButtons.OKCancel, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.OK) return;
                if (Backup.ImportRig(txt) == 0) { MessageBox.Show(this, "Rien à restaurer dans ce fichier.", "Importer"); return; }
                Imported = true; DialogResult = DialogResult.OK; Close();
            }
        }
        // 2.05 : crée un NOUVEAU poste à partir d'un fichier de poste (de quelqu'un d'autre), en paysage (même vue) ou en portrait (vue smartphone)
        void ImportNew()
        {
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Filter = "Poste HamRadioLink (*.ini)|*.ini|Tous les fichiers|*.*"; if (d.ShowDialog(this) != DialogResult.OK) return;
                string txt; try { txt = File.ReadAllText(d.FileName, Encoding.UTF8); } catch (Exception ex) { MessageBox.Show(this, ex.Message, "Erreur"); return; }
                string k = Backup.RigOf(txt); if (k.Length == 0) { MessageBox.Show(this, "Ce fichier n'est pas la sauvegarde d'un seul poste (créé par « Exporter ce poste… »).", "Importer dans un nouveau poste"); return; }
                string def = Backup.CloneName(txt); if (def.Length == 0) { RadioDef rd = null; try { rd = Radios.ByKey(k); } catch { } def = (rd != null ? rd.Name : k) + " (importé)"; }
                string nm = HamRadioLink.Journal.Ui.Prompt(this, "Nom du nouveau poste :", def); nm = nm == null ? "" : UserRadios.CleanName(nm); if (nm.Length == 0) return;
                DialogResult r = MessageBox.Show(this, "Format du nouveau poste « " + nm + " » :\n\n• Oui = PAYSAGE : la même vue que le fichier.\n• Non = PORTRAIT (vue smartphone) : un écran étroit au centre de la fenêtre ; mêmes touches, mêmes proportions, textes horizontaux, réduites et rangées pour que tout rentre. Vous les réorganisez ensuite en vue config.\n• Annuler = ne rien créer.", "Importer dans un nouveau poste", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
                if (r == DialogResult.Cancel) return;
                string err = Backup.ImportAsNew(txt, nm, r == DialogResult.No); if (err != null) { MessageBox.Show(this, err, "Importer dans un nouveau poste"); return; }
                MessageBox.Show(this, "Poste « " + nm + " » créé. Le logiciel redémarre : choisissez-le ensuite dans la liste des postes.", "Importer dans un nouveau poste");
                Imported = true; DialogResult = DialogResult.OK; Close();
            }
        }
        // 2.04 : nouveau poste = copie complète du poste affiché (fichiers + tous les réglages dont le nom contient sa clé)
        void CopyRig()
        {
            string baseKey = cur.BaseKey ?? cur.Key;
            string nm = HamRadioLink.Journal.Ui.Prompt(this, "Nom du nouveau poste (copie complète de « " + CmdServer.ModelName(cur) + " » : face, commandes CAT, réglages annexes et paramètres) :", cur.Name + " (copie)");
            nm = nm == null ? "" : UserRadios.CleanName(nm); if (nm.Length == 0) return;
            foreach (RadioDef r in Radios.All()) if (string.Equals(r.Name, nm, StringComparison.OrdinalIgnoreCase)) { MessageBox.Show(this, "Un poste porte déjà ce nom : choisissez-en un autre.", "Copier ce poste"); return; }
            try { cur.SaveLayout(); cur.SaveCustom(); cur.SaveCat(); } catch { }
            string key = UserRadios.NewKey(nm); UserRadios.Add(key, baseKey, nm); UserRadios.CopyAll(cur.Key, key);
            MessageBox.Show(this, "Poste « " + nm + " » créé. Le logiciel redémarre : choisissez-le ensuite dans la liste des postes.", "Copier ce poste");
            Imported = true; DialogResult = DialogResult.OK; Close();
        }
        void DeleteCopy()
        {
            if (cur.BaseKey == null) return;
            if (MessageBox.Show(this, "Supprimer le poste « " + cur.Name + " » ?\n\nSa face, ses commandes et tous ses réglages seront effacés (le poste d'origine n'est pas touché). Le logiciel redémarre.", "Supprimer cette copie", MessageBoxButtons.OKCancel, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.OK) return;
            UserRadios.Remove(cur.Key); Imported = true; DialogResult = DialogResult.OK; Close();
        }
        bool HasMenuPart() { return Backup.HasMenu(cur); }
        Button B(string t, int x, int y, int w) { Button b = new Button(); b.Text = t; b.SetBounds(x, y, w, 34); b.FlatStyle = FlatStyle.Flat; b.BackColor = T.Panel2; b.ForeColor = T.Text; b.FlatAppearance.BorderColor = T.Edge; Controls.Add(b); return b; }
        void Export()
        {
            bool menu = HasMenuPart() && connected;
            using (PartsDlg p = new PartsDlg("Exporter", "Parties à enregistrer dans le fichier :", new[] { "Réglages du logiciel et dispositions de tous les postes", "Réglages du poste connecté (relevés en direct)" + (connected ? "" : " — poste non connecté"), "Menu interne du poste (EXnnn, une minute environ)" + (!HasMenuPart() ? " — non géré pour ce poste" : connected ? "" : " — poste non connecté") },
                new[] { true, true, false }, new[] { true, connected, menu })) { if (p.ShowDialog(this) != DialogResult.OK) return; bool a = p.Checked(0), r = p.Checked(1), m = p.Checked(2); if (!a && !r && !m) return; Save(a, r, m); }
        }
        void Save(bool a, bool r, bool m)
        {
            string file; using (SaveFileDialog d = new SaveFileDialog())
            {
                d.Filter = "Sauvegarde HamRadioLink (*.ini)|*.ini|Tous les fichiers|*.*"; d.FileName = "HamRadioLink-config-" + DateTime.Now.ToString("yyyy-MM-dd") + ".ini"; if (d.ShowDialog(this) != DialogResult.OK) return; file = d.FileName;
            }
            b1.Enabled = b2.Enabled = false; cancel = false;
            System.Threading.Thread th = new System.Threading.Thread(delegate()
            {
                string s = null, err = null;
                try { s = Backup.Dump(cur, rig, a, r, m, delegate(string t) { Say(t); }, delegate { return cancel; }); File.WriteAllText(file, s.Replace("\r\n", "\n").Replace("\n", "\r\n"), Encoding.UTF8); } catch (Exception ex) { err = ex.Message; }
                try { BeginInvoke(new Action(delegate { if (err != null) MessageBox.Show(this, err, "Erreur"); else { MessageBox.Show(this, "Configuration exportée :\n" + file + (a ? "\n\nCe fichier contient vos mots de passe et vos clés en clair (base du journal, services en ligne, serveur) : gardez-le pour vous. Pour envoyer une face à quelqu'un, utilisez « Exporter ce poste… »." : ""), "Export"); Close(); } })); } catch { }
            }); th.IsBackground = true; th.Start();
        }
        void Say(string t) { try { BeginInvoke(new Action(delegate { status.Text = t; })); } catch { } }
        void Open()
        {
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Filter = "Sauvegarde HamRadioLink (*.ini)|*.ini|Tous les fichiers|*.*"; if (d.ShowDialog(this) != DialogResult.OK) return;
                string txt; try { txt = File.ReadAllText(d.FileName, Encoding.UTF8); } catch (Exception ex) { MessageBox.Show(this, ex.Message, "Erreur"); return; }
                List<string> parts = Backup.Parts(txt); if (parts.Count == 0) { MessageBox.Show(this, "Aucun réglage valide dans ce fichier.", "Importer"); return; }
                string from = Backup.RadioOf(txt); bool same = from.Length == 0 || (cur != null && from == cur.Key);
                using (PartsDlg p = new PartsDlg("Importer", "Parties à restaurer depuis ce fichier" + (from.Length > 0 ? " (poste d'origine : " + from + ")" : "") + " :",
                    new[] { "Réglages du logiciel et dispositions (le logiciel redémarre)", "Réglages du poste" + (same ? "" : " — fichier d'un autre poste : non proposé"), "Menu interne du poste (EXnnn)" + (same ? "" : " — fichier d'un autre poste : non proposé") },
                    new[] { true, true, false }, new[] { parts.Contains("app"), parts.Contains("radio") && same, parts.Contains("menu") && same && Backup.HasMenu(cur) }))
                {
                    if (p.ShowDialog(this) != DialogResult.OK) return; bool a = p.Checked(0), r = p.Checked(1), m = p.Checked(2); if (!a && !r && !m) return;
                    if (m && MessageBox.Show(this, "Le menu interne du poste va être réécrit (valeurs relevées lors de l'export). Continuer ?", "Importer", MessageBoxButtons.OKCancel, MessageBoxIcon.Warning) != DialogResult.OK) return;
                    if (Backup.Import(txt, a, r, m) == 0) { MessageBox.Show(this, "Rien à restaurer dans les parties choisies.", "Importer"); return; }
                    if (a) { Imported = true; DialogResult = DialogResult.OK; Close(); return; }   // le logiciel redémarre (les réglages du poste suivent à la prochaine connexion)
                    int sent = connected && cur != null ? Backup.ApplyPending(cur, rig) : 0;
                    MessageBox.Show(this, sent > 0 ? sent + " commandes envoyées au poste." : "Les réglages du poste seront envoyés à la prochaine connexion.", "Importer"); Close();
                }
            }
        }
    }
}
