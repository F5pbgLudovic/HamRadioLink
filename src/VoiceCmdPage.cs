using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Paramètres > Ordres parlés (2.39)
    public partial class OptionsDlg
    {
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int k);
        void VoiceCmdPage()
        {
            page.Controls.Clear(); Head("Ordres parlés", "Tenez une touche, dites un ordre, lâchez la touche : HamRadioLink règle le poste, le relit et vous dit ce qu'il a pris. « Fréquence ? », « 14 230 », « mode U S B », « puissance 50 watts », « annule »… Émission, accord d'antenne, VOX et ampli ne se commandent pas à la voix.").Height = 45;
            CheckBox on = new CheckBox(); on.Text = "Activer les ordres parlés"; on.Font = new Font("Segoe UI Semibold", 10f); on.SetBounds(6, 94, 230, 26); on.ForeColor = T.Text; on.Checked = VoiceCmd.On; page.Controls.Add(on); Label st = Lbl("", 236, 83, 386); st.Height = 45; st.TextAlign = ContentAlignment.MiddleLeft;
            LanCombo("Micro", true, "voix.micro", "voix.micronom", "Micro par défaut de Windows", 128, 130, 480).AccessibleName = "Micro des ordres parlés";
            Lbl("Touche à tenir", 6, 163, 120); KeyBox kb = new KeyBox(); kb.AccessibleName = "Touche à tenir en parlant"; kb.RightCtrl = true; kb.SetBounds(130, 160, 150, 26); kb.BackColor = T.Panel2; kb.ForeColor = T.Cyan; kb.Show(Shortcuts.Get(null, VoiceCmd.KeyId)); page.Controls.Add(kb); VoiceCheck("Bip quand le micro est ouvert", "voix.bip", true, 300, 161, 300);
            Label kh = Lbl("", 6, 190, 610); string how = "Cliquez dans la case et appuyez sur la touche voulue. Elle agit quand la fenêtre principale est active."; Action<string> say = delegate(string bad) { kh.Text = bad ?? how; kh.ForeColor = bad != null ? T.Red : T.Dim; }; say(null);
            kb.Accept = delegate(Keys k) { if (Shortcuts.Reserved(k)) return "Cette touche seule est réservée (flèches, Échap, Tab, Entrée, Espace)."; string u = Shortcuts.UsedBy(rig != null ? rig.Def : null, k, VoiceCmd.KeyId); return u != null ? "Touche déjà utilisée par : " + u : null; }; kb.Refused = say; kb.Changed = delegate(Keys k) { say(null); Shortcuts.Set(null, VoiceCmd.KeyId, k); };
            // ---- essai : ce qui est entendu et compris, sans rien envoyer
            Label h = Lbl("Essayer", 6, 220, 100); h.Font = new Font("Segoe UI Semibold", 11f); h.ForeColor = T.Amber; Button b = Mk("Tenir et parler", 6, 246, 150); Label r = Lbl("Gardez le bouton enfoncé (souris ou barre d'espace) pendant que vous parlez. Rien n'est envoyé au poste.", 168, 237, 452); r.Height = 48; r.TextAlign = ContentAlignment.MiddleLeft;
            Panel bar = new Panel(); bar.SetBounds(6, 280, 150, 6); bar.BackColor = T.Panel2; page.Controls.Add(bar); bar.Paint += delegate(object o, PaintEventArgs e) { using (Brush q = new SolidBrush(T.Green)) e.Graphics.FillRectangle(q, 0, 0, (int)(bar.Width * Math.Sqrt(VoiceCmd.Level / 100.0)), bar.Height); };
            Action<string> heard = delegate(string s) { if (!r.IsDisposed) r.Text = s; }; b.MouseDown += delegate(object o, MouseEventArgs e) { if (e.Button == MouseButtons.Left) { r.Text = "Parlez après le bip…"; VoiceCmd.Press(delegate { return (Control.MouseButtons & MouseButtons.Left) != 0; }, heard); } }; b.KeyDown += delegate(object o, KeyEventArgs e) { if (e.KeyCode == Keys.Space && !e.Handled) { e.Handled = true; VoiceCmd.Press(delegate { return GetAsyncKeyState(0x20) < 0; }, heard); } };
            // ---- phrases du poste affiché
            Label g = Lbl("Ce que vous pouvez dire" + (rig != null && rig.Def != null ? " au " + CmdServer.ModelName(rig.Def) : ""), 6, 296, 600); g.Font = new Font("Segoe UI Semibold", 11f); g.ForeColor = T.Amber;
            TextBox t = new TextBox(); t.AccessibleName = "Liste des phrases"; t.Multiline = true; t.ReadOnly = true; t.ScrollBars = ScrollBars.Vertical; t.BackColor = T.Panel; t.ForeColor = T.Text; t.BorderStyle = BorderStyle.None; t.SetBounds(6, 322, 612, 226); t.Text = new VoiceOrders(rig).Guide(); page.Controls.Add(t);
            Lbl("Le son reste sur ce PC : il n'est ni enregistré ni envoyé sur Internet.", 6, 554, 610).ForeColor = T.Dim;
            // ---- état, rafraîchi pendant que la page est ouverte
            Timer tm = new Timer(); tm.Interval = 100; int seen = -1; Action show = delegate { bool ok = VoiceCmd.On; string bad = VoiceCmd.Trouble; st.Text = !ok ? "" : bad != null ? "Impossible : " + bad : VoiceCmd.Ready ? "Prêt" : "Préparation de l'écoute…"; st.ForeColor = bad != null ? T.Red : VoiceCmd.Ready ? T.Green : T.Dim; if (seen != VoiceCmd.Level) { seen = VoiceCmd.Level; bar.Invalidate(); } };
            tm.Tick += delegate { if (st.IsDisposed || st.Parent == null) { tm.Dispose(); return; } show(); }; tm.Start(); show();
            on.CheckedChanged += delegate { if (on.Checked) VoiceCmd.TurnOn(); else VoiceCmd.TurnOff(); kb.Show(Shortcuts.Get(null, VoiceCmd.KeyId)); };
        }
    }
}
