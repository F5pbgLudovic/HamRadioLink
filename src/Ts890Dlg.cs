using System;
using System.Drawing;
using System.IO.Ports;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Réglages LAN du TS-890S : adresse et compte KNS du poste, CAT sur un port COM en plus du LAN (port, débit, RTS, DTR), son.
    // S'ouvre seule à la première connexion en « LAN Kenwood KNS » tant que rien n'est réglé, puis par le bouton « Réglages LAN » ou un clic droit sur Liaison.
    // Enregistré dans settings.ini (le mot de passe est protégé pour le compte Windows).
    public sealed class Ts890Dlg : Form
    {
        TextBox host, port, user, pass, gain; CheckBox admin, cat, rts, dtr, rx, tx, swap; ComboBox com, baud, fmt; readonly bool need; Label err;
        Label L(string t, int x, int y, int w) { Label l = new Label(); l.AutoSize = false; l.Text = t; l.Left = x; l.Top = y + 3; l.Width = w; l.Height = 20; l.ForeColor = Color.Gainsboro; Controls.Add(l); return l; }
        TextBox Tb(int x, int y, int w, string v) { TextBox t = new TextBox(); t.Left = x; t.Top = y; t.Width = w; t.Text = v; Controls.Add(t); return t; }
        CheckBox Cb(string t, int x, int y, int w, bool v) { CheckBox c = new CheckBox(); c.AutoSize = false; c.Height = 24; c.Text = t; c.Left = x; c.Top = y; c.Width = w; c.Checked = v; c.ForeColor = Color.Gainsboro; Controls.Add(c); return c; }
        ComboBox Cmb(int x, int y, int w, string v, params string[] items) { ComboBox c = new ComboBox(); c.Left = x; c.Top = y; c.Width = w; c.Items.AddRange(items); c.Text = v; Controls.Add(c); return c; }
        Button Btn(string t, int x, int y, Color back, Color border) { Button b = new Button(); b.Text = t; b.Left = x; b.Top = y; b.Width = 120; b.Height = 36; b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderColor = border; b.BackColor = back; b.ForeColor = Color.White; b.Font = new Font("Segoe UI Semibold", 10f); Controls.Add(b); return b; }

        // need : ouverte par CONNECTER (adresse, compte et mot de passe obligatoires, vérifiés ici : une seule fenêtre, pas de message à la suite)
        public Ts890Dlg(bool need)
        {
            this.need = need; ShowInTaskbar = false;
            Text = "TS-890S : réglages LAN (KNS), CAT sur COM, son"; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; StartPosition = FormStartPosition.CenterScreen;
            BackColor = T.Panel; ClientSize = new Size(600, 560);
            L("Adresse IP du poste", 14, 14, 150); host = Tb(170, 12, 170, Ts890Net.Host == "127.0.0.1" ? "" : Ts890Net.Host); L("Port", 350, 14, 40); port = Tb(392, 12, 60, Ts890Net.Port.ToString());
            L("Compte KNS", 14, 46, 150); user = Tb(170, 44, 170, Ts890Net.User); admin = Cb("administrateur", 350, 44, 190, Cfg.GetBool("ts890.admin", true));
            L("Mot de passe", 14, 78, 150); pass = Tb(170, 76, 170, Ts890Net.Pass(Cfg.Get("ts890.pass", ""))); pass.UseSystemPasswordChar = true;
            L("Compte créé dans le menu LAN du poste (administrateur, ou utilisateur de la liste KNS). Le poste n'accepte qu'une seule liaison KNS à la fois : fermez tout autre logiciel qui l'utilise.", 14, 108, 572).Height = 40;

            cat = Cb("CAT sur un port COM (le LAN ne sert alors qu'au waterfall et au son)", 14, 158, 572, Ts890Net.CatCom);
            L("Port COM", 34, 190, 70); com = Cmb(108, 188, 100, Ts890Net.Com); try { foreach (string s in SerialPort.GetPortNames()) com.Items.Add(s); } catch { }
            L("Débit", 226, 190, 46); baud = Cmb(274, 188, 92, Ts890Net.Baud.ToString(), "4800", "9600", "19200", "38400", "57600", "115200");
            rts = Cb("RTS", 390, 187, 56, Ts890Net.Rts); dtr = Cb("DTR", 452, 187, 56, Ts890Net.Dtr);
            L("Décoché : tout le CAT passe par le réseau. Coché : le débit doit être celui réglé sur le poste (menu de communication).", 34, 218, 552).Height = 36;

            rx = Cb("Son du poste dans les haut-parleurs du PC (VoIP du poste : menu LAN, KNS Voip = ON)", 14, 262, 572, Cfg.GetBool("ts890.audio", false));
            tx = Cb("Micro du PC vers le poste pendant l'émission (essayer sur charge fictive : format non vérifié)", 14, 290, 572, Cfg.GetBool("ts890.txaudio", false));
            L("Niveau d'émission (%)", 34, 320, 150); gain = Tb(190, 318, 50, Cfg.GetInt("ts890.txgain", 25).ToString());
            L("Format", 260, 320, 50); fmt = new ComboBox(); fmt.DropDownStyle = ComboBoxStyle.DropDownList; fmt.Items.AddRange(new object[] { "0 : binaire décalé, gros-boutiste", "1 : signé, gros-boutiste", "2 : signé, petit-boutiste" }); fmt.Left = 314; fmt.Top = 318; fmt.Width = 230;
            fmt.SelectedIndex = Math.Max(0, Math.Min(2, Cfg.GetInt("ts890.txfmt", 0))); Controls.Add(fmt);
            swap = Cb("Inverser l'ordre des octets du son reçu (si la réception sonne comme du bruit)", 14, 350, 572, Cfg.GetBool("ts890.swap", false));
            L("Le micro et la sortie d'écoute se choisissent dans Paramètres > Cartes son. Le waterfall est lu dans les messages ##DD2 du poste (commande DD0). Rien n'est envoyé au poste tant que vous ne cliquez pas sur CONNECTER.", 14, 384, 572).Height = 48;
            err = L("", 14, 440, 572); err.ForeColor = Color.FromArgb(255, 120, 100);
            Button ok = Btn("Enregistrer", 336, 500, Color.FromArgb(30, 130, 70), Color.FromArgb(120, 220, 150)); ok.DialogResult = DialogResult.OK;
            ok.Click += delegate(object so, EventArgs ea) { if (!Check()) { DialogResult = DialogResult.None; return; } Save(); }; AcceptButton = ok;
            Button no = Btn("Annuler", 466, 500, Color.FromArgb(70, 80, 100), Color.FromArgb(150, 160, 180)); no.DialogResult = DialogResult.Cancel; CancelButton = no;
        }
        bool Check()
        {
            string m = null;
            if (need)
            {
                if (host.Text.Trim().Length == 0 || host.Text.Trim() == "127.0.0.1") m = "Indiquez l'adresse IP du poste (menu LAN du poste).";
                else if (user.Text.Trim().Length == 0) m = "Indiquez le compte KNS du poste.";
                else if (pass.Text.Length == 0) m = "Indiquez le mot de passe du compte KNS.";
            }
            if (m == null && cat.Checked) { int b; if (com.Text.Trim().Length == 0) m = "Choisissez le port COM (ou décochez « CAT sur un port COM »)."; else if (!int.TryParse(baud.Text.Trim(), out b) || b < 300) m = "Débit invalide."; }
            err.Text = m ?? ""; return m == null;
        }
        void Save()
        {
            int p, g, b; if (!int.TryParse(port.Text.Trim(), out p) || p < 1 || p > 65535) p = 60000; if (!int.TryParse(gain.Text.Trim(), out g) || g < 1 || g > 200) g = 25; if (!int.TryParse(baud.Text.Trim(), out b) || b < 300) b = 115200;
            Cfg.Set("ts890.host", host.Text.Trim()); Cfg.SetInt("ts890.port", p); Cfg.Set("ts890.user", user.Text.Trim()); Cfg.Set("ts890.pass", Ts890Net.Protect(pass.Text)); Cfg.SetBool("ts890.admin", admin.Checked);
            Cfg.SetBool("ts890.catcom", cat.Checked); Cfg.Set("ts890.com", com.Text.Trim()); Cfg.SetInt("ts890.baud", b); Cfg.SetBool("ts890.rts", rts.Checked); Cfg.SetBool("ts890.dtr", dtr.Checked);
            Cfg.SetBool("ts890.audio", rx.Checked); Cfg.SetBool("ts890.txaudio", tx.Checked); Cfg.SetInt("ts890.txgain", g); Cfg.SetInt("ts890.txfmt", fmt.SelectedIndex); Cfg.SetBool("ts890.swap", swap.Checked); Cfg.Save();
        }
    }
}
