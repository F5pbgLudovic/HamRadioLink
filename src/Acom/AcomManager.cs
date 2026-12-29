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
        public static string Hint; public event Action Applied; public readonly string Prof = AcomCfg.Prof, ProfName = AcomCfg.ProfName;
        Btn refresh; Label lbPort, lbHint2, lbUser, lbPass, lbPo; TextBox tbHost, tbUser, tbPass; CheckBox chDemo; NumericUpDown nTcp; CheckBox chSupply; DarkCombo cbType, cbCom, cbPanel; CheckBox chFollow, chShow, chConn, chPower, chPeak, chTop, chGuard, chAlarm; NumericUpDown nPm, nPm8, nSoft, nHard, nF1, nF2, nSec; Label lbWarn; Label lbInfo;
        static Label L(Form f, string t, int x, int y, int w, int h, Color c) { Label l = new Label(); l.Text = t; l.SetBounds(x, y, w, h); l.ForeColor = c; l.BackColor = Color.Transparent; f.Controls.Add(l); return l; }
        CheckBox C(string t, int x, int y, int w) { CheckBox c = new CheckBox(); c.Text = t; c.SetBounds(x, y, w, 24); c.ForeColor = T.Text; c.BackColor = Color.Transparent; Controls.Add(c); return c; }

        public AcomManagerForm()
        {
            Text = "Gestion des amplificateurs" + (ProfName.Length > 0 ? " - " + ProfName : ""); FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; StartPosition = FormStartPosition.CenterScreen; BackColor = T.Panel; ClientSize = new Size(560, 730); ShowInTaskbar = false; TopMost = AcomCfg.KeepOnTop;
            try { if (Application.OpenForms.Count > 0) Icon = Application.OpenForms[0].Icon; } catch { }
            L(this, "Ampli du poste « " + ProfName + " » (un ampli par poste, réglages propres à ce poste). Touche « Ampli » : clic gauche = panneau de l'ampli, clic droit = cette fenêtre. Port série indépendant de celui du poste.", 14, 10, 532, 44, T.Dim);
            L(this, "Amplificateur", 14, 66, 120, 24, T.Amber); cbType = new DarkCombo(); cbType.SetBounds(140, 64, 260, 26); Controls.Add(cbType);
            foreach (AcomModel am in AcomModel.All) cbType.Items.Add(am.Name); cbType.Items.Add("Icom IC-PW2 (par le réseau)"); cbType.Items.Add("Aucun (touche inactive)"); cbType.SelectedIndex = AcomCfg.Type == "none" ? AcomModel.All.Length + 1 : (AcomCfg.Type == Pw2Cfg.Key ? AcomModel.All.Length : Array.IndexOf(AcomModel.All, AcomModel.ByKey(AcomCfg.Type)));
            L(this, "Port série", 14, 100, 120, 24, T.Amber); cbCom = new DarkCombo(); cbCom.SetBounds(140, 98, 200, 26); Controls.Add(cbCom);
            refresh = new Btn(); refresh.Text = "Actualiser"; refresh.SetBounds(350, 96, 100, 30); refresh.Click += delegate { Ports(); }; Controls.Add(refresh);
            { ContextMenuStrip pm = new ContextMenuStrip(); pm.BackColor = T.Panel2; pm.ForeColor = T.Text; ToolStripItem pa = pm.Items.Add("Actualiser la liste des ports COM"); pa.Click += delegate { Ports(); }; cbCom.ContextMenuStrip = pm; }
            Ports();
            lbInfo = L(this, "", 140, 128, 400, 38, T.Dim);
            L(this, "Présentation", 14, 172, 120, 24, T.Amber); cbPanel = new DarkCombo(); cbPanel.SetBounds(140, 170, 260, 26); Controls.Add(cbPanel); foreach (string s in AcomCfg.PanelNames) cbPanel.Items.Add(s); cbPanel.SelectedIndex = AcomCfg.Panel;
            chShow = C("Afficher le panneau au démarrage de HamRadioLink", 14, 212, 520); chShow.Checked = AcomCfg.ShowAtStart;
            chConn = C("Se connecter à l'ampli au démarrage", 14, 240, 270); chConn.Checked = AcomCfg.ConnectAtStart;
            chFollow = C("Suivre la bande du poste", 290, 240, 256); chFollow.Checked = AcomCfg.FollowBand; new ToolTip().SetToolTip(chFollow, "Quand la fréquence du poste change de bande, HamRadioLink envoie la bande à l'ampli (jamais pendant l'émission).");
            chPower = C("Autoriser la mise sous tension à distance (DTR + RTS à l'état haut pendant 3 s)", 14, 268, 540); chPower.Checked = AcomCfg.RemotePowerOn;
            chPeak = C("Crête des vumètres (maintien du maximum)", 14, 296, 520); chPeak.Checked = AcomCfg.PeakHold;
            chTop = C("Panneau toujours au premier plan", 14, 324, 520); chTop.Checked = AcomCfg.KeepOnTop;
            L(this, "Pour essayer sans ampli, choisissez le port « " + AcomLink.SimName + " » : un ampli ACOM simulé (du modèle choisi) répond comme le vrai.", 14, 350, 532, 38, T.Dim);
            chGuard = C("Sécurité de puissance (désactivée par défaut : à régler par l'opérateur)", 14, 392, 540); chGuard.Checked = AcomCfg.GuardOn;
            nPm = N(this, "Puissance max (W)", 30, 420, AcomCfg.PMax, 1, 5000); nPm8 = N(this, "Puissance max en FT8/FT4 (W), touche FT8/FT4 active", 30, 448, AcomCfg.PMaxFt8, 1, 5000);
            nSoft = N(this, "Baisser le RF power de l'émetteur de 1 unité (1 W si réglé en watts) à la fois au-delà de Pmax + (W)", 30, 476, AcomCfg.Soft, 1, 500); nHard = N(this, "Ramener l'émetteur à la moitié à Pmax + (W)", 30, 504, AcomCfg.Hard, 2, 1000);
            chAlarm = C("Alarme sonore à la coupure à la moitié", 30, 534, 300); chAlarm.Checked = AcomCfg.GuardAlarm;
            L(this, "Durée (s, 15 mini)", 340, 536, 120, 22, T.Text); nSec = Num(15, 300, AcomCfg.AlarmSec, 465, 534, 70);
            L(this, "Tonalité 1 (Hz)", 30, 570, 110, 22, T.Text); nF1 = Num(200, 8000, AcomCfg.Tone1, 142, 568, 80);
            L(this, "Tonalité 2 (Hz)", 236, 570, 110, 22, T.Text); nF2 = Num(200, 8000, AcomCfg.Tone2, 348, 568, 80);
            Btn tst = new Btn(); tst.Text = "Test alarme"; tst.SetBounds(440, 565, 106, 30); tst.Click += delegate { AmpGuard.Test((int)nF1.Value, (int)nF2.Value); };
            Controls.Add(tst);
            L(this, "Au-delà de Pmax + 10 W : alerte (onglet /!\\, sans son). À Pmax + 50 W : moitié de puissance + alarme. L'émetteur reste réduit après coup.", 14, 598, 532, 24, T.Dim);
            lbWarn = L(this, "", 14, 654, 532, 30, T.Amber);
            Btn ok = new Btn(); ok.Text = "OK"; ok.Accent = T.Green; ok.SetBounds(340, 686, 100, 30); ok.Click += delegate { Save(); Action h = Applied; Close(); if (h != null) h(); }; Controls.Add(ok);
            Btn ca = new Btn(); ca.Text = "Annuler"; ca.SetBounds(450, 686, 96, 30); ca.Click += delegate { Close(); }; Controls.Add(ca);
            cbCom.TextChanged += delegate { Info(); Warn(); }; Warn(); prevType = cbType.SelectedIndex; cbType.SelectedIndexChanged += delegate { TypeChanged(); Info(); Warn(); ApplyTypeUi(); }; Info(); BuildPw2(); DemoUi(); ApplyTypeUi();
            if (!string.IsNullOrEmpty(Hint)) { Label hl = L(this, Hint, 14, 626, 532, 20, T.Amber); Hint = null; hl.BringToFront(); }
        }
        // ---- IC-PW2 : adresse reseau, identifiant, mot de passe, alimentation (a la place du port serie)
        void BuildPw2()
        {
            lbPort = L(this, "Adresse", 14, 100, 120, 24, T.Amber); tbHost = Tb(140, 98, 170, Pw2Cfg.Host); lbPo = L(this, "Port TCP", 322, 100, 70, 24, T.Text); nTcp = Num(1, 65535, Pw2Cfg.Port, 396, 98, 80);
            lbUser = L(this, "Identifiant", 14, 134, 120, 24, T.Amber); tbUser = Tb(140, 132, 130, Pw2Cfg.User); lbPass = L(this, "Mot de passe", 282, 134, 90, 24, T.Text); tbPass = Tb(374, 132, 130, Pw2Cfg.Password); tbPass.UseSystemPasswordChar = true;
            chDemo = C("Mode démo : ampli simulé (aucun ampli ni réseau nécessaire)", 14, 172, 540); chDemo.Checked = string.Equals(Pw2Cfg.Host, Pw2Link.SimName, StringComparison.OrdinalIgnoreCase); chDemo.CheckedChanged += delegate { DemoUi(); };
            chSupply = C("Alimentation de l'ampli en 180–264 V (autorise le niveau 1 kW)", 14, 268, 540); chSupply.Checked = Pw2Cfg.Supply230;
            lbHint2 = L(this, "IC-PW2 par son réseau (même liaison que le logiciel RS-PW2 d'Icom, à fermer avant). Identifiant et mot de passe : ceux de l'ampli. Le mot de passe est rangé chiffré pour votre session Windows. Pour essayer sans ampli : mode démo (case ci-dessus). Liaison non essayée sur un vrai IC-PW2 par ce programme.", 14, 350, 532, 62, T.Dim);
        }
        void DemoUi() { bool d = chDemo.Checked; if (d && !string.Equals(tbHost.Text.Trim(), Pw2Link.SimName, StringComparison.OrdinalIgnoreCase)) tbHost.Text = Pw2Link.SimName; else if (!d && string.Equals(tbHost.Text.Trim(), Pw2Link.SimName, StringComparison.OrdinalIgnoreCase)) tbHost.Text = ""; tbHost.Enabled = nTcp.Enabled = tbUser.Enabled = tbPass.Enabled = !d; }
        TextBox Tb(int x, int y, int w, string v) { TextBox t = new TextBox(); t.SetBounds(x, y, w, 24); t.BackColor = T.Bg; t.ForeColor = T.Text; t.Text = v; Controls.Add(t); return t; }
        void ApplyTypeUi()
        {
            AutoScrollPosition = Point.Empty;      // petit écran (WinPlace.Fit) : les hauteurs ci-dessous sont celles de la fenêtre non défilée
            bool pw = cbType.SelectedIndex == AcomModel.All.Length, none = cbType.SelectedIndex == AcomModel.All.Length + 1;
            foreach (Control c in new Control[] { lbPort, tbHost, lbPo, nTcp, lbUser, tbUser, lbPass, tbPass, chSupply, lbHint2, chDemo }) c.Visible = pw;
            cbCom.Visible = refresh.Visible = lbInfo.Visible = !pw; chPower.Visible = chFollow.Visible = chPeak.Visible = !pw;
            foreach (Control c in Controls) if (c.Top >= 346 && c.Top <= 600 && c != lbHint2 && c != lbWarn) { if (pw) c.Visible = false; else if (c != lbHint2) c.Visible = true; }
            foreach (Control c in new Control[] { lbPort, tbHost, lbPo, nTcp, lbUser, tbUser, lbPass, tbPass, chSupply, lbHint2, chDemo }) c.Visible = pw;
            foreach (Control c in Controls) { Label l = c as Label; if (l != null && (l.Text == "Port série" || l.Text == "Présentation")) l.Visible = !pw; } cbPanel.Visible = !pw;
            if (!pw) { chPower.Visible = chFollow.Visible = chPeak.Visible = true; Info(); }
        }
        void SavePw2()
        {
            if (cbType.SelectedIndex != AcomModel.All.Length) return;
            Pw2Cfg.Host = tbHost.Text.Trim(); Pw2Cfg.Port = (int)nTcp.Value; Pw2Cfg.User = tbUser.Text.Trim(); Pw2Cfg.Password = tbPass.Text; Pw2Cfg.Supply230 = chSupply.Checked;
        }
        NumericUpDown Num(int mn, int mx, int v, int x, int y, int w)
        {
            NumericUpDown n = new NumericUpDown(); n.Minimum = mn; n.Maximum = mx; n.Value = Math.Max(mn, Math.Min(mx, v)); n.SetBounds(x, y, w, 24); n.BackColor = T.Bg; n.ForeColor = T.Text; Controls.Add(n); return n;
        }
        NumericUpDown N(Form f, string t, int x, int y, int v, int mn, int mx) { Label l = L(f, t, x, y + 2, 400, 22, T.Text); if (TextRenderer.MeasureText(t, l.Font).Width > 400) l.SetBounds(x, y - 2, 400, 28); return Num(mn, mx, v, 440, y, 100); }      // texte trop long : sur deux lignes
        int prevType;
        void TypeChanged()
        {
            int i = cbType.SelectedIndex, n = AcomModel.All.Length; if (i >= n || prevType >= n) { prevType = i; return; }
            AcomModel o = AcomModel.All[prevType], m = AcomModel.All[i];
            if (nPm.Value == o.PMax) nPm.Value = Math.Min(nPm.Maximum, m.PMax); if (nPm8.Value == o.PMaxFt8) nPm8.Value = Math.Min(nPm8.Maximum, m.PMaxFt8); prevType = i;
        }
        void Ports()
        {
            string cur = cbCom.Text.Length > 0 ? cbCom.Text : AcomCfg.Com; cbCom.Items.Clear(); cbCom.Items.Add(AcomLink.SimName);
            try { foreach (string s in SerialPort.GetPortNames()) cbCom.Items.Add(s); } catch { }
            if (cur.Length > 0) cbCom.Text = cur; else if (cbCom.Items.Count > 1) cbCom.SelectedIndex = 1; else cbCom.SelectedIndex = 0;
        }
        void Warn()
        {
            string p = cbCom.Text, o = cbType.SelectedIndex >= AcomModel.All.Length ? null : AcomHub.ConfiguredElsewhere(Prof, p);
            lbWarn.Text = o == null ? "" : "Ce port (" + p + ") est aussi réglé pour : " + o + ". Un seul poste peut utiliser cet ampli : en validant, il sera désactivé sur ce poste-là (alerte).";
        }
        void Info()
        {
            bool none = cbType.SelectedIndex == AcomModel.All.Length + 1; string p = cbCom.Text;
            lbInfo.Text = none ? "Aucun amplificateur n'est télécommandé." : (p == AcomLink.SimName ? "Ampli simulé : aucune liaison réelle, aucun risque pour le matériel." : cbType.Text + " sur " + p + " : 9600 bauds, 8 bits, sans parité, sans contrôle de flux (câble RS-232 de l'ampli).");
        }
        void Save() { AcomCfg.Scope(Prof, ProfName, SaveIn); }
        void SaveIn()
        {
            AcomCfg.Type = cbType.SelectedIndex > AcomModel.All.Length ? "none" : (cbType.SelectedIndex == AcomModel.All.Length ? Pw2Cfg.Key : AcomModel.All[cbType.SelectedIndex].Key); AcomCfg.Com = cbType.SelectedIndex == AcomModel.All.Length ? "" : cbCom.Text.Trim(); SavePw2(); AcomCfg.Panel = Math.Max(0, cbPanel.SelectedIndex);
            AcomCfg.ShowAtStart = chShow.Checked; AcomCfg.ConnectAtStart = chConn.Checked; AcomCfg.RemotePowerOn = chPower.Checked; AcomCfg.PeakHold = chPeak.Checked; AcomCfg.KeepOnTop = chTop.Checked;
            if (AcomCfg.Enabled) AcomHub.TakeOver(Prof, AcomCfg.Com);
            AcomCfg.FollowBand = chFollow.Checked; AcomCfg.GuardOn = chGuard.Checked; AcomCfg.PMax = (int)nPm.Value; AcomCfg.PMaxFt8 = (int)nPm8.Value; AcomCfg.Soft = (int)nSoft.Value; AcomCfg.Hard = (int)nHard.Value; AcomCfg.GuardAlarm = chAlarm.Checked; AcomCfg.Tone1 = (int)nF1.Value; AcomCfg.Tone2 = (int)nF2.Value; AcomCfg.AlarmSec = (int)nSec.Value; Cfg.Save();
        }
    }

    // Controle des amplis pour la fenetre principale : un ampli (une liaison, un panneau) par poste ; le « poste courant » est AcomCfg.Prof.
    public static class AcomHub
    {
        static readonly Dictionary<string, AcomLink> links = new Dictionary<string, AcomLink>();
        static readonly Dictionary<string, AcomForm> panels = new Dictionary<string, AcomForm>();
        public static Action Changed;
        public static List<string[]> Rigs = new List<string[]>();     // (cle, nom) des postes ouverts, tenu a jour par la fenetre principale
        static AcomHub() { AcomLink.Busy = delegate(AcomLink me) { return me.PortName == AcomLink.SimName ? null : UsedElsewhere(me.Profile, me.PortName); }; }
        // le meme port est-il deja ouvert pour l'ampli d'un autre poste ? message pour l'operateur, sinon null
        public static string UsedElsewhere(string prof, string com)
        {
            if (string.IsNullOrEmpty(com) || com == AcomLink.SimName) return null;
            foreach (KeyValuePair<string, AcomLink> kv in links)
                if (kv.Key != prof && kv.Value != null && kv.Value.PortName == com && (kv.Value.Connected || kv.Value.Connecting))
                    return "Le même ampli (" + com + ") est déjà actif sur le poste « " + (kv.Value.ProfName ?? kv.Key) + " » : désactivez-le sur ce poste-là (clic droit sur Ampli > « Aucun »), puis réessayez ici.";
            return null;
        }
        // l'ampli (meme port) vient d'etre choisi pour le poste prof : il est desactive (« Aucun ») sur les autres postes, liaison et panneau fermes, operateur prevenu (onglet /!\ + message)
        public static List<string> TakeOver(string prof, string com)
        {
            List<string> names = new List<string>(); if (string.IsNullOrEmpty(com) || com == AcomLink.SimName) return names;
            foreach (string[] g in new List<string[]>(Rigs))
            {
                if (g[0] == prof) continue; string k = g[0], nm = g[1];
                if (!AcomCfg.Scope(k, nm, delegate { return AcomCfg.Enabled && AcomCfg.Com == com; })) continue;
                AcomCfg.Scope(k, nm, delegate { AcomCfg.Type = "none"; });
                AcomLink l = LinkOf(k); if (l != null) { try { l.Disconnect(); } catch { } links.Remove(k); }
                AcomForm f; if (panels.TryGetValue(k, out f) && f != null && !f.IsDisposed) { try { f.Close(); } catch { } }
                names.Add(nm);
                string msg = "Ampli : le même ampli (" + com + ") vient d'être sélectionné sur un autre poste ; il est désactivé sur « " + nm + " » (réglé sur « Aucun (touche inactive) »).";
                AlertLog.Add(nm, msg); CatLog.Event("ampli", msg); RosGuard.Notice = msg;
            }
            if (names.Count > 0) { Cfg.Save(); Fire(); }
            return names;
        }
        // postes (autres que prof) dont l'ampli est reglé sur le meme port
        public static string ConfiguredElsewhere(string prof, string com)
        {
            if (string.IsNullOrEmpty(com) || com == AcomLink.SimName) return null; string r = null;
            foreach (string[] g in Rigs) { if (g[0] == prof) continue; string k = g[0]; if (AcomCfg.Scope(k, g[1], delegate { return AcomCfg.Enabled && AcomCfg.Com == com; })) r = (r == null ? "" : r + ", ") + g[1]; }
            return r;
        }

        // le type d ampli du poste courant vient de changer : on ferme ce qui ne correspond plus (liaison ACOM ou IC-PW2)
        public static void Reconcile()
        {
            string p = AcomCfg.Prof;
            if (Pw2Cfg.Active) { AcomLink a = LinkOf(p); if (a != null) { try { a.Disconnect(); } catch { } links.Remove(p); } AcomForm f; if (panels.TryGetValue(p, out f) && f != null && !f.IsDisposed) { try { f.Close(); } catch { } } }
            else Pw2Hub.Drop(p);
            Fire();
        }
        static void Fire() { Action h = Changed; if (h != null) { try { h(); } catch { } } }
        public static AcomLink LinkOf(string prof) { AcomLink l; return links.TryGetValue(prof ?? "", out l) ? l : null; }
        public static AcomLink Link { get { return LinkOf(AcomCfg.Prof); } set { if (value == null) links.Remove(AcomCfg.Prof); else links[AcomCfg.Prof] = value; } }
        public static AcomForm Panel { get { AcomForm f; return panels.TryGetValue(AcomCfg.Prof, out f) ? f : null; } }
        public static ICollection<AcomLink> Links { get { return links.Values; } } public static AcomForm PanelOf(string prof) { AcomForm f; return panels.TryGetValue(prof ?? "", out f) && f != null && !f.IsDisposed ? f : null; }      // voix (AmpVoice) : tous les amplis, et la fenêtre de chacun
        public static void EachPanel(Action<AcomForm> a) { foreach (AcomForm f in new List<AcomForm>(panels.Values)) if (f != null && !f.IsDisposed) a(f); }
        public static bool Connected { get { if (Pw2Cfg.Active) return Pw2Hub.Connected; AcomLink l = Link; return l != null && l.Connected; } }

        public static AcomLink EnsureLink(out string error)
        {
            error = null; string com = AcomCfg.Com, prof = AcomCfg.Prof;
            if (!AcomCfg.Enabled) { error = "Aucun amplificateur pour ce poste : clic droit sur la touche Ampli."; return null; }
            if (com.Length == 0) { error = "Choisissez le port série de l'ampli de ce poste : clic droit sur la touche Ampli."; return null; }
            AcomLink l = Link;
            if (l != null && (l.PortName != com || l.TypeKey != AcomCfg.Type)) { try { l.Disconnect(); } catch { } Link = null; l = null; }
            if (l == null) { l = AcomLink.Create(com); l.TypeKey = AcomCfg.Type; l.Profile = prof; l.ProfName = AcomCfg.ProfName; l.Changed += delegate { Fire(); }; Link = l; }
            return l;
        }

        public static void ShowPanel(Form owner, Action manage)
        {
            if (Pw2Cfg.Active) { Pw2Hub.ShowPanel(owner, manage); return; }
            string err; AcomLink l = EnsureLink(out err);
            if (l == null) { AcomManagerForm.Hint = err; manage(); return; }
            AcomForm old = Panel;
            if (old != null && !old.IsDisposed) { if (old.WindowState == FormWindowState.Minimized) old.WindowState = FormWindowState.Normal; old.Activate(); old.BringToFront(); return; }
            string prof = AcomCfg.Prof, pname = AcomCfg.ProfName; AcomForm f = new AcomForm(l); f.ManageRequested = delegate { AcomCfg.Scope(prof, pname, manage); }; f.Notice = delegate(string m) { };
            panels[prof] = f; f.FormClosed += delegate { if (panels.ContainsKey(prof) && panels[prof] == f) panels.Remove(prof); };
            f.Show(); try { Journal.Skin.FrameFix(f); } catch { }
            if (!l.Connected && !l.Connecting) l.Connect();
        }

        // au demarrage : chaque poste dont l'ampli le demande (panneau et / ou connexion) ; rigs = (cle, nom) des postes ouverts
        public static void ConnectAtStart(Form owner, Action manage, IEnumerable<string[]> rigs)
        {
            foreach (string[] r in rigs)
                AcomCfg.Scope(r[0], r[1], delegate
                {
                    if (Pw2Cfg.Active) { try { Pw2Hub.StartFor(owner, manage); } catch (Exception ex) { try { CatLog.Event(r[0], "démarrage de l'ampli IC-PW2 impossible : " + ex.Message); } catch { } } return; }
                    if (!AcomCfg.Enabled || AcomCfg.Com.Length == 0) return;
                    string err; AcomLink l = EnsureLink(out err); if (l == null) return;
                    if (AcomCfg.ShowAtStart) ShowPanel(owner, manage); else if (AcomCfg.ConnectAtStart && !l.Connected && !l.Connecting) l.Connect();
                });
        }

        public static void Shutdown()
        {
            try { Pw2Hub.Shutdown(); } catch { }
            foreach (AcomForm f in new List<AcomForm>(panels.Values)) { try { if (!f.IsDisposed) f.Close(); } catch { } }
            foreach (AcomLink l in new List<AcomLink>(links.Values)) { try { l.Disconnect(); } catch { } }
        }
    }
}
