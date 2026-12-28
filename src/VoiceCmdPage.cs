using System;
using System.Drawing;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Paramètres > Ordres parlés (2.39)
    public partial class OptionsDlg
    {
        // « aller sur paramètres… » : nom parlé de chaque page, dans l'ordre de leurs numéros
        internal static readonly string[] Spoken = { "couleurs", "vumètres", "molette de la souris", "verrous", "commande manuelle", "réinitialiser les verrous", "journal des commandes", "ports", "cartes son", "bouton tune", "alerte R O S", "mise à jour", "S mètre et puissance", "autres S mètres", "largeur du filtre", "touche F T 8", "look des boutons",
            "bluetooth", "fenêtres survolées", "programmes au démarrage", "heure de l'ordinateur", "I C 7760", "rechercher un réglage", "log de dépannage", "raccourcis", "U S B L S B automatique", "voix", "ordres parlés" };
        internal void GoPage(int id) { SelectId(id); }
        void VoiceCmdPage()
        {
            Wipe(); Head("Ordres parlés", "Tenez une touche, dites un ordre, lâchez la touche : HamRadioLink règle le poste, le relit et vous dit ce qu'il a pris. « Fréquence ? », « 14 230 », « mode U S B », « puissance 50 watts », « aller sur le journal », « annule »… Émission, accord d'antenne, VOX et ampli ne se commandent pas à la voix.").Height = 45;
            CheckBox on = new CheckBox(); on.Text = "Activer les ordres parlés"; on.Font = new Font("Segoe UI Semibold", 10f); on.SetBounds(6, 94, 230, 26); on.ForeColor = T.Text; on.Checked = VoiceCmd.On; page.Controls.Add(on); Label st = Lbl("", 236, 83, 386); st.Height = 45; st.TextAlign = ContentAlignment.MiddleLeft;
            LanCombo("Micro", true, "voix.micro", "voix.micronom", "Micro par défaut de Windows", 128, 130, 300).AccessibleName = "Micro des ordres parlés";
            Lbl("Langue", 440, 131, 50); ComboBox lg = new ComboBox(); lg.DropDownStyle = ComboBoxStyle.DropDownList; lg.AccessibleName = "Langue des ordres parlés"; lg.SetBounds(492, 128, 118, 24); foreach (string c in VoiceOrders.Langs) lg.Items.Add(VoiceLang.Name(c)); lg.SelectedIndex = Array.IndexOf(VoiceOrders.Langs, VoiceCmd.Lang); page.Controls.Add(lg);
            Lbl("Touche à tenir", 6, 163, 120); KeyBox kb = new KeyBox(); kb.AccessibleName = "Touche à tenir en parlant"; kb.RightCtrl = true; kb.SetBounds(130, 160, 150, 26); kb.BackColor = T.Panel2; kb.ForeColor = T.Cyan; kb.Show(Shortcuts.Get(null, VoiceCmd.KeyId)); page.Controls.Add(kb); VoiceCheck("Bip quand le micro est ouvert", "voix.bip", true, 300, 161, 300);
            CheckBox wide = VoiceCheck("Même quand une autre fenêtre est devant", "voix.ordres.partout", true, 130, 188, 480); Label kh = Lbl("", 6, 213, 610); const string pick = "Cliquez dans la case et appuyez sur la touche voulue. ", good = "Ctrl de droite et F13 à F24 agissent partout.";
            Func<string> how = delegate { return !wide.Checked ? pick + "Elle agit quand la fenêtre principale est active." : VoiceCmd.Harmless(kb.Value) ? pick + "Celle-ci agit partout, si elle est tenue seule." : (kb.Value == Keys.None ? pick : "Cette touche n'agit que dans la fenêtre principale. ") + good; };
            Action<string> say = delegate(string bad) { kh.Text = bad ?? how(); kh.ForeColor = bad != null ? T.Red : T.Dim; }; say(null); wide.CheckedChanged += delegate { say(null); };
            kb.Accept = delegate(Keys k) { if (Shortcuts.Reserved(k)) return "Cette touche seule est réservée (flèches, Échap, Tab, Entrée, Espace)."; string u = Shortcuts.UsedBy(rig != null ? rig.Def : null, k, VoiceCmd.KeyId); return u != null ? "Touche déjà utilisée par : " + u : null; }; kb.Refused = say; kb.Changed = delegate(Keys k) { say(null); Shortcuts.Set(null, VoiceCmd.KeyId, k); };
            // ---- essai : ce qui est entendu et compris, sans rien envoyer
            Label h = Lbl("Essayer", 6, 242, 100); h.Font = new Font("Segoe UI Semibold", 11f); h.ForeColor = T.Amber; Button b = Mk("Tenir et parler", 6, 268, 150); Label r = Lbl("Gardez le bouton enfoncé (souris ou barre d'espace) pendant que vous parlez. Rien n'est envoyé au poste.", 168, 259, 452); r.Height = 48; r.TextAlign = ContentAlignment.MiddleLeft;
            Panel bar = new Panel(); bar.SetBounds(6, 302, 150, 6); bar.BackColor = T.Panel2; page.Controls.Add(bar); bar.Paint += delegate(object o, PaintEventArgs e) { using (Brush q = new SolidBrush(T.Green)) e.Graphics.FillRectangle(q, 0, 0, (int)(bar.Width * Math.Sqrt(VoiceCmd.Level / 100.0)), bar.Height); };
            Action<string> heard = delegate(string s) { if (!r.IsDisposed) r.Text = s; }; b.MouseDown += delegate(object o, MouseEventArgs e) { if (e.Button == MouseButtons.Left) { r.Text = "Parlez après le bip…"; VoiceCmd.Press(delegate { return (Control.MouseButtons & MouseButtons.Left) != 0; }, heard); } }; b.KeyDown += delegate(object o, KeyEventArgs e) { if (e.KeyCode == Keys.Space && !e.Handled) { e.Handled = true; VoiceCmd.Press(delegate { return Desk.Down(0x20); }, heard); } };
            // ---- phrases du poste affiché
            Label g = Lbl("Ce que vous pouvez dire" + (rig != null && rig.Def != null ? " au " + CmdServer.ModelName(rig.Def) : ""), 6, 318, 600); g.Font = new Font("Segoe UI Semibold", 11f); g.ForeColor = T.Amber;
            TextBox t = new TextBox(); t.AccessibleName = "Liste des phrases"; t.Multiline = true; t.ReadOnly = true; t.ScrollBars = ScrollBars.Vertical; t.BackColor = T.Panel; t.ForeColor = T.Text; t.BorderStyle = BorderStyle.None; t.SetBounds(6, 344, 612, 204); t.Text = new VoiceOrders(rig, VoiceCmd.Lang, VoiceCmd.Places).Guide(); page.Controls.Add(t);
            lg.SelectedIndexChanged += delegate { Cfg.Set("voix.ordres.langue", VoiceOrders.Langs[lg.SelectedIndex]); Cfg.Save(); VoiceCmd.LangChanged(); t.Text = new VoiceOrders(rig, VoiceCmd.Lang, VoiceCmd.Places).Guide(); };
            Lbl("Le son reste sur ce PC : il n'est ni enregistré ni envoyé sur Internet.", 6, 554, 610).ForeColor = T.Dim;
            // ---- état, rafraîchi pendant que la page est ouverte
            Timer tm = new Timer(); tm.Interval = 100; int seen = -1; Action show = delegate { bool ok = VoiceCmd.On; string bad = VoiceCmd.Trouble; st.Text = !ok ? "" : bad != null ? "Impossible : " + bad : VoiceCmd.Ready ? "Prêt" : "Préparation de l'écoute…"; st.ForeColor = bad != null ? T.Red : VoiceCmd.Ready ? T.Green : T.Dim; if (seen != VoiceCmd.Level) { seen = VoiceCmd.Level; bar.Invalidate(); } };
            tm.Tick += delegate { if (st.IsDisposed || st.Parent == null) { tm.Dispose(); return; } show(); }; tm.Start(); show();
            on.CheckedChanged += delegate { if (on.Checked) VoiceCmd.TurnOn(); else VoiceCmd.TurnOff(); kb.Show(Shortcuts.Get(null, VoiceCmd.KeyId)); say(null); };
        }
    }
}
