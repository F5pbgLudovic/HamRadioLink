using System;
using System.Drawing;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Compte et mot de passe du poste pour la liaison réseau Icom (réglés dans le poste : Réglages > Réseau > Utilisateur). Le mot de passe est gardé chiffré pour cet utilisateur Windows.
    public class IcomLanDlg : Form
    {
        TextBox tbUser, tbPass; CheckBox chk;
        public string User, Pass;
        public static string SavedUser { get { return Cfg.Get("iclan.user", ""); } }
        public static string SavedPass { get { return Ts890Net.Pass(Cfg.Get("iclan.pass", "")); } }
        public static bool Have { get { return SavedUser.Length > 0 && SavedPass.Length > 0; } }
        IcomLanDlg(string why)
        {
            Text = "Liaison réseau Icom"; FormBorderStyle = FormBorderStyle.FixedDialog; StartPosition = FormStartPosition.CenterParent; MaximizeBox = MinimizeBox = false; ShowInTaskbar = false;
            ClientSize = new Size(430, 200); Font = new Font("Segoe UI", 9f);
            Label l0 = new Label(); l0.Left = 14; l0.Top = 12; l0.Width = 400; l0.Height = 44; l0.Text = why; Controls.Add(l0);
            Label l1 = new Label(); l1.Text = "Utilisateur"; l1.Left = 14; l1.Top = 66; l1.Width = 110; Controls.Add(l1);
            tbUser = new TextBox(); tbUser.Left = 130; tbUser.Top = 62; tbUser.Width = 280; tbUser.MaxLength = 16; tbUser.Text = SavedUser; Controls.Add(tbUser);
            Label l2 = new Label(); l2.Text = "Mot de passe"; l2.Left = 14; l2.Top = 98; l2.Width = 110; Controls.Add(l2);
            tbPass = new TextBox(); tbPass.Left = 130; tbPass.Top = 94; tbPass.Width = 280; tbPass.MaxLength = 16; tbPass.UseSystemPasswordChar = true; tbPass.Text = SavedPass; Controls.Add(tbPass);
            chk = new CheckBox(); chk.Left = 130; chk.Top = 126; chk.Width = 280; chk.Text = "Mémoriser (mot de passe chiffré)"; chk.Checked = true; Controls.Add(chk);
            Button ok = new Button(); ok.Text = "OK"; ok.Left = 240; ok.Top = 160; ok.Width = 80; ok.DialogResult = DialogResult.OK; Controls.Add(ok); AcceptButton = ok;
            Button no = new Button(); no.Text = "Annuler"; no.Left = 330; no.Top = 160; no.Width = 80; no.DialogResult = DialogResult.Cancel; Controls.Add(no); CancelButton = no;
            FormClosing += delegate(object s, FormClosingEventArgs e)
            {
                if (DialogResult != DialogResult.OK) return;
                if (tbUser.Text.Trim().Length == 0 || tbPass.Text.Length == 0) { MessageBox.Show(this, "Saisissez l'utilisateur et le mot de passe du poste.", Text); e.Cancel = true; return; }
                User = tbUser.Text.Trim(); Pass = tbPass.Text;
                if (chk.Checked) { Cfg.Set("iclan.user", User); Cfg.Set("iclan.pass", Ts890Net.Protect(Pass)); Cfg.Save(); }
            };
        }
        // demande le compte ; null si annulé. force = redemander même si un compte est mémorisé
        public static bool Ask(IWin32Window owner, bool force, string why, out string user, out string pass)
        {
            user = SavedUser; pass = SavedPass; if (!force && Have) return true;
            using (IcomLanDlg d = new IcomLanDlg(why)) { if (d.ShowDialog(owner) != DialogResult.OK) return false; user = d.User; pass = d.Pass; return true; }
        }
    }
}
