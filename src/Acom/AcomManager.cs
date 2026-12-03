using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO.Ports;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Gestion des amplificateurs : choix de l'ampli telecommande, de son port serie et des options (clic droit sur la touche « Ampli »).
    public class AcomManagerForm : Form
    {
        public static string Hint; public event Action Applied;
        DarkCombo cbType, cbCom, cbPanel; CheckBox chShow, chConn, chPower, chPeak, chTop; Label lbInfo;
        static Label L(Form f, string t, int x, int y, int w, int h, Color c) { Label l = new Label(); l.Text = t; l.SetBounds(x, y, w, h); l.ForeColor = c; l.BackColor = Color.Transparent; f.Controls.Add(l); return l; }
        CheckBox C(string t, int x, int y, int w) { CheckBox c = new CheckBox(); c.Text = t; c.SetBounds(x, y, w, 24); c.ForeColor = T.Text; c.BackColor = Color.Transparent; Controls.Add(c); return c; }

        public AcomManagerForm()
        {
            Text = "Gestion des amplificateurs"; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; StartPosition = FormStartPosition.CenterScreen; BackColor = T.Panel; ClientSize = new Size(560, 466); ShowInTaskbar = false; TopMost = AcomCfg.KeepOnTop;
            try { if (Application.OpenForms.Count > 0) Icon = Application.OpenForms[0].Icon; } catch { }
            L(this, "L'amplificateur choisi ici est télécommandé par la touche « Ampli » : clic gauche = panneau de l'ampli, clic droit = cette fenêtre. Il a son propre port série, indépendant de celui du poste.", 14, 10, 532, 44, T.Dim);
            L(this, "Amplificateur", 14, 66, 120, 24, T.Amber); cbType = new DarkCombo(); cbType.SetBounds(140, 64, 260, 26); Controls.Add(cbType);
            cbType.Items.Add("ACOM 500S"); cbType.Items.Add("Aucun (touche inactive)"); cbType.SelectedIndex = AcomCfg.Type == "none" ? 1 : 0;
            L(this, "Port série", 14, 100, 120, 24, T.Amber); cbCom = new DarkCombo(); cbCom.SetBounds(140, 98, 200, 26); Controls.Add(cbCom);
            Btn refresh = new Btn(); refresh.Text = "Actualiser"; refresh.SetBounds(350, 96, 100, 30); refresh.Click += delegate { Ports(); }; Controls.Add(refresh);
            Ports();
            lbInfo = L(this, "", 140, 128, 400, 38, T.Dim);
            L(this, "Présentation", 14, 172, 120, 24, T.Amber); cbPanel = new DarkCombo(); cbPanel.SetBounds(140, 170, 260, 26); Controls.Add(cbPanel); foreach (string s in AcomCfg.PanelNames) cbPanel.Items.Add(s); cbPanel.SelectedIndex = AcomCfg.Panel;
            chShow = C("Afficher le panneau au démarrage de HamRadioLink", 14, 212, 520); chShow.Checked = AcomCfg.ShowAtStart;
            chConn = C("Se connecter à l'ampli au démarrage", 14, 240, 520); chConn.Checked = AcomCfg.ConnectAtStart;
            chPower = C("Autoriser la mise sous tension à distance (DTR + RTS à l'état haut pendant 3 s)", 14, 268, 540); chPower.Checked = AcomCfg.RemotePowerOn;
            chPeak = C("Crête des vumètres (maintien du maximum)", 14, 296, 520); chPeak.Checked = AcomCfg.PeakHold;
            chTop = C("Panneau toujours au premier plan", 14, 324, 520); chTop.Checked = AcomCfg.KeepOnTop;
            L(this, "Pour essayer sans ampli, choisissez le port « " + AcomLink.SimName + " » : un ampli ACOM 500S simulé répond comme le vrai.", 14, 350, 532, 38, T.Dim);
            Btn ok = new Btn(); ok.Text = "OK"; ok.Accent = T.Green; ok.SetBounds(340, 424, 100, 30); ok.Click += delegate { Save(); Action h = Applied; Close(); if (h != null) h(); }; Controls.Add(ok);
            Btn ca = new Btn(); ca.Text = "Annuler"; ca.SetBounds(450, 424, 96, 30); ca.Click += delegate { Close(); }; Controls.Add(ca);
            cbCom.TextChanged += delegate { Info(); }; cbType.SelectedIndexChanged += delegate { Info(); }; Info();
            if (!string.IsNullOrEmpty(Hint)) { Label hl = L(this, Hint, 14, 392, 532, 20, T.Amber); Hint = null; hl.BringToFront(); }
        }
        void Ports()
        {
            string cur = cbCom.Text.Length > 0 ? cbCom.Text : AcomCfg.Com; cbCom.Items.Clear(); cbCom.Items.Add(AcomLink.SimName);
            try { foreach (string s in SerialPort.GetPortNames()) cbCom.Items.Add(s); } catch { }
            if (cur.Length > 0) cbCom.Text = cur; else if (cbCom.Items.Count > 1) cbCom.SelectedIndex = 1; else cbCom.SelectedIndex = 0;
        }
        void Info()
        {
            bool none = cbType.SelectedIndex == 1; string p = cbCom.Text;
            lbInfo.Text = none ? "Aucun amplificateur n'est télécommandé." : (p == AcomLink.SimName ? "Ampli simulé : aucune liaison réelle, aucun risque pour le matériel." : "ACOM 500S sur " + p + " : 9600 bauds, 8 bits, sans parité, sans contrôle de flux (câble RS-232 de l'ampli).");
        }
        void Save()
        {
            AcomCfg.Type = cbType.SelectedIndex == 1 ? "none" : "ACOM500S"; AcomCfg.Com = cbCom.Text.Trim(); AcomCfg.Panel = Math.Max(0, cbPanel.SelectedIndex);
            AcomCfg.ShowAtStart = chShow.Checked; AcomCfg.ConnectAtStart = chConn.Checked; AcomCfg.RemotePowerOn = chPower.Checked; AcomCfg.PeakHold = chPeak.Checked; AcomCfg.KeepOnTop = chTop.Checked; Cfg.Save();
        }
    }

    // Controle de l'ampli pour la fenetre principale : une seule liaison et un seul panneau.
    public static class AcomHub
    {
        public static AcomLink Link; public static AcomForm Panel; public static Action Changed;

        static void Fire() { Action h = Changed; if (h != null) { try { h(); } catch { } } }
        public static bool Connected { get { return Link != null && Link.Connected; } }

        public static AcomLink EnsureLink(out string error)
        {
            error = null; string com = AcomCfg.Com;
            if (!AcomCfg.Enabled) { error = "Aucun amplificateur choisi : clic droit sur la touche Ampli."; return null; }
            if (com.Length == 0) { error = "Choisissez le port série de l'ampli : clic droit sur la touche Ampli."; return null; }
            if (Link != null && Link.PortName != com) { try { Link.Disconnect(); } catch { } Link = null; }
            if (Link == null) { Link = AcomLink.Create(com); Link.Changed += delegate { Fire(); }; }
            return Link;
        }

        public static void ShowPanel(Form owner, Action manage)
        {
            string err; AcomLink l = EnsureLink(out err);
            if (l == null) { AcomManagerForm.Hint = err; manage(); return; }
            if (Panel != null && !Panel.IsDisposed) { if (Panel.WindowState == FormWindowState.Minimized) Panel.WindowState = FormWindowState.Normal; Panel.Activate(); Panel.BringToFront(); return; }
            Panel = new AcomForm(l); Panel.ManageRequested = manage; Panel.Notice = delegate(string m) { };
            Panel.FormClosed += delegate { Panel = null; };
            Panel.Show(); try { Journal.Skin.FrameFix(Panel); } catch { }
            if (!l.Connected && !l.Connecting) l.Connect();
        }

        public static void ConnectAtStart(Form owner, Action manage)
        {
            if (!AcomCfg.Enabled || AcomCfg.Com.Length == 0) return;
            string err; AcomLink l = EnsureLink(out err); if (l == null) return;
            if (AcomCfg.ShowAtStart) ShowPanel(owner, manage); else if (AcomCfg.ConnectAtStart && !l.Connected && !l.Connecting) l.Connect();
        }

        public static void Shutdown() { try { if (Panel != null && !Panel.IsDisposed) Panel.Close(); } catch { } try { if (Link != null) Link.Disconnect(); } catch { } }
    }
}
