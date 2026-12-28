using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Reglages de l'ampli IC-PW2 du poste courant (rangés avec ceux de l'ampli : un ampli par poste).
    public static class Pw2Cfg
    {
        public const string Key = "ICPW2";
        public static bool Active { get { return AcomCfg.Type == Key; } }
        static string K(string n) { return AcomCfg.KeyOf("pw2." + n); }
        public static string Host { get { return Cfg.Get(K("host"), ""); } set { Cfg.Set(K("host"), value); } }
        public static int Port { get { return Math.Max(1, Math.Min(65535, Cfg.GetInt(K("port"), Pw2Proto.Port))); } set { Cfg.SetInt(K("port"), value); } }
        public static string User { get { return Cfg.Get(K("user"), ""); } set { Cfg.Set(K("user"), value); } }
        public static bool Supply230 { get { return Cfg.GetBool(K("mains"), false); } set { Cfg.SetBool(K("mains"), value); } }
        // le mot de passe est rangé chiffré pour l'utilisateur Windows (jamais en clair dans les réglages)
        public static string Password
        {
            get { string v = Cfg.Get(K("pass"), ""); if (v.Length == 0) return ""; try { return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(v), null, DataProtectionScope.CurrentUser)); } catch { return ""; } }
            set { if (string.IsNullOrEmpty(value)) Cfg.Set(K("pass"), ""); else Cfg.Set(K("pass"), Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(value), null, DataProtectionScope.CurrentUser))); }
        }
    }

    // Liaisons et panneaux IC-PW2, un par poste.
    public static class Pw2Hub
    {
        static readonly Dictionary<string, Pw2Link> links = new Dictionary<string, Pw2Link>();
        static readonly Dictionary<string, Pw2Form> panels = new Dictionary<string, Pw2Form>();
        public static Action Changed;
        public static Pw2Link LinkOf(string prof) { Pw2Link l; return links.TryGetValue(prof ?? "", out l) ? l : null; }
        public static ICollection<Pw2Link> Links { get { return links.Values; } } public static Pw2Form PanelOf(string prof) { Pw2Form f; return panels.TryGetValue(prof ?? "", out f) && f != null && !f.IsDisposed ? f : null; }      // voix (AmpVoice)
        public static bool Connected { get { Pw2Link l = LinkOf(AcomCfg.Prof); return l != null && l.Connected; } }
        static void Fire() { Action h = Changed; if (h != null) { try { h(); } catch { } } try { Action a = AcomHub.Changed; if (a != null) a(); } catch { } }

        public static Pw2Link EnsureLink(out string error)
        {
            error = null; string prof = AcomCfg.Prof;
            if (Pw2Cfg.Host.Trim().Length == 0) { error = "Saisissez l'adresse de l'IC-PW2 de ce poste (ou SIMULATEUR pour essayer) : clic droit sur la touche Ampli."; return null; }
            Pw2Link l = LinkOf(prof);
            if (l != null && (l.Host != Pw2Cfg.Host || l.Port != Pw2Cfg.Port || l.User != Pw2Cfg.User || l.Pass != Pw2Cfg.Password || l.MainsV != (Pw2Cfg.Supply230 ? 230 : 0)))
            {   // réglages changés : on repart d'une liaison neuve
                try { l.Disconnect(); } catch { } links.Remove(prof); l = null;
            }
            if (l == null)
            {
                l = new Pw2Link(); l.Host = Pw2Cfg.Host; l.Port = Pw2Cfg.Port; l.User = Pw2Cfg.User; l.Pass = Pw2Cfg.Password; l.MainsV = Pw2Cfg.Supply230 ? 230 : 0; l.Profile = prof; l.ProfName = AcomCfg.ProfName;
                l.Changed += delegate { Fire(); }; links[prof] = l;
            }
            return l;
        }
        public static string Report()
        {
            StringBuilder b = new StringBuilder(); int n = 0;
            foreach (KeyValuePair<string, Pw2Link> kv in links) { Pw2Link l = kv.Value; n++; b.AppendLine("poste " + kv.Key + " : hôte " + l.Host + ":" + l.Port + ", connecté=" + l.Connected + ", en cours=" + l.Connecting + ", état « " + l.Status + " », dernier résultat « " + l.LastResult + " »"); }
            b.AppendLine(n == 0 ? "aucune liaison IC-PW2 créée depuis le lancement" : "panneaux ouverts : " + panels.Count);
            return b.ToString().TrimEnd();
        }
        public static void ShowPanel(Form owner, Action manage)
        {
            string err; Pw2Link l = EnsureLink(out err);
            if (l == null) { AcomManagerForm.Hint = err; manage(); return; }
            string prof = AcomCfg.Prof, pname = AcomCfg.ProfName; Pw2Form old; panels.TryGetValue(prof, out old);
            if (old != null && !old.IsDisposed) { if (old.WindowState == FormWindowState.Minimized) old.WindowState = FormWindowState.Normal; old.Activate(); old.BringToFront(); return; }
            Pw2Form f = new Pw2Form(l, pname); f.ManageRequested = delegate { AcomCfg.Scope(prof, pname, manage); };
            panels[prof] = f; f.FormClosed += delegate { Pw2Form p; if (panels.TryGetValue(prof, out p) && p == f) panels.Remove(prof); };
            f.Show(); try { Journal.Skin.FrameFix(f); } catch { }
            if (!l.Connected && !l.Connecting) l.Connect();
        }
        public static void StartFor(Form owner, Action manage)
        {   // au démarrage : panneau et / ou connexion selon les réglages de l'ampli de ce poste
            try { CatLog.Event("ampli", "IC-PW2 au démarrage : poste " + AcomCfg.Prof + ", adresse " + (Pw2Cfg.Host.Trim().Length == 0 ? "non saisie" : "saisie") + ", panneau au démarrage=" + AcomCfg.ShowAtStart + ", connexion au démarrage=" + AcomCfg.ConnectAtStart); } catch { }
            if (Pw2Cfg.Host.Trim().Length == 0) return;
            if (AcomCfg.ShowAtStart) ShowPanel(owner, manage);
            else if (AcomCfg.ConnectAtStart) { string err; Pw2Link l = EnsureLink(out err); if (l != null && !l.Connected && !l.Connecting) l.Connect(); }
            if (AcomCfg.ShowAtStart || AcomCfg.ConnectAtStart) Retry(AcomCfg.Prof);
        }
        // réseau pas encore prêt au lancement, ou ampli qui garde encore la liaison d'avant (plus d'une minute) : nouvel essai toutes les 8 s, 20 fois au plus
        const int Tries = 20;
        // inutile d'insister : l'opérateur a déconnecté l'ampli, une autre application l'a pris, ou le compte est refusé
        internal static bool GiveUp(string status) { return status == "Déconnecté" || status.StartsWith("Une autre application") || status.StartsWith("L'ampli refuse"); }
        static void Retry(string prof)
        {
            int n = 0; System.Windows.Forms.Timer t = new System.Windows.Forms.Timer(); t.Interval = 8000;
            t.Tick += delegate
            {
                Pw2Link l = LinkOf(prof);
                if (++n > Tries || (l != null && (l.Connected || GiveUp(l.Status)))) { t.Stop(); t.Dispose(); return; }
                if (l != null && !l.Connecting) { try { CatLog.Event("ampli", "IC-PW2 : nouvel essai de connexion automatique (" + n + "/" + Tries + ")"); l.Connect(); } catch { } }
            };
            t.Start();
        }
        // l'ampli du poste n'est plus un IC-PW2 (ou plus d'ampli) : liaison et panneau fermés
        public static void Drop(string prof)
        {
            Pw2Link l = LinkOf(prof); if (l != null) { try { l.Disconnect(); } catch { } links.Remove(prof); }
            Pw2Form f; if (panels.TryGetValue(prof ?? "", out f) && f != null && !f.IsDisposed) { try { f.Close(); } catch { } }
            Fire();
        }
        public static void Shutdown()
        {
            foreach (Pw2Form f in new List<Pw2Form>(panels.Values)) { try { if (!f.IsDisposed) f.Close(); } catch { } }
            foreach (Pw2Link l in new List<Pw2Link>(links.Values)) { try { l.Disconnect(); } catch { } }
        }
    }

    // Panneau de l'IC-PW2 : alimentation, OPERATE / STANDBY, accordeur, entree, antennes, niveau, voyants et six vumetres.
    public class Pw2Form : Form, INavNews
    {
        // voix : les refus et ce qui est demandé à l'ampli ; ce qu'il fait ensuite est annoncé par AmpVoice, que cette fenêtre soit devant ou non. La ligne du bas (heure de l'ampli, air entrant) bouge sans cesse : elle est dans « mesures de l'ampli »
        public string NavNews() { string r = link.LastResult ?? ""; Pw2State s = link.State; string on = s != null ? s.Power : ""; return r.Length == 0 || r.StartsWith("Commande exécutée") || r.StartsWith("Déjà ") || (r.StartsWith("Arrêt") && on == "off") || (r.StartsWith("Mise sous tension") && on == "on") ? "" : VoiceText.Message(r.Replace("180–264 V", "de 180 à 264 volts").Replace("1 kW", "1 kilowatt")) + new string(' ', link.Results % 2); }      // une espace de plus une fois sur deux : le même refus se redit
        public bool OnMode { get { return bOper.Focused; } }
        readonly Pw2Link link; readonly Timer tmr = new Timer(); public Action ManageRequested; int lastVer = -1;
        Btn bDTx, bDProt, bDAuto; Label lbTitle, lbStatus, lbResult, lbFoot, lbF1, lbF2, lbWarn; Btn bConn, bOn, bOff, bOper, bTuner, bTune, bIn1, bIn2, b500, b1k, bManage; readonly Btn[] ant = new Btn[6]; Pw2View view;
        static Label L(Control p, string t, int x, int y, int w, int h, Color c, float size, FontStyle st)
        { Label l = new Label(); l.Text = t; l.SetBounds(x, y, w, h); l.ForeColor = c; l.BackColor = Color.Transparent; l.Font = new Font("Segoe UI", size, st); p.Controls.Add(l); return l; }
        Btn B(string t, int x, int y, int w, int h, Action a) { Btn b = new Btn(); b.Text = t; b.SetBounds(x, y, w, h); b.Click += delegate { a(); }; Controls.Add(b); return b; }

        public Pw2Form(Pw2Link l, string profName)
        {
            link = l; Text = "IC-PW2 - ampli du poste " + profName; BackColor = T.Panel; ForeColor = T.Text; Font = new Font("Segoe UI", 9f); FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.Manual;
            ClientSize = new Size(700, 560); TopMost = AcomCfg.KeepOnTop; ShowInTaskbar = true; DoubleBuffered = true;
            try { if (Application.OpenForms.Count > 0) Icon = Application.OpenForms[0].Icon; } catch { }
            int x = Cfg.GetInt("pw2.x", int.MinValue), y = Cfg.GetInt("pw2.y", int.MinValue);
            if (x != int.MinValue && Screen.GetWorkingArea(new Point(x, y)).Contains(new Point(x + 40, y + 20))) Location = new Point(x, y); else StartPosition = FormStartPosition.CenterScreen;

            lbTitle = L(this, "Icom IC-PW2", 14, 8, 260, 28, T.Amber, 14f, FontStyle.Bold);
            lbStatus = L(this, "", 14, 38, 520, 20, T.Dim, 9f, FontStyle.Regular);
            bConn = B("Connecter", 560, 10, 126, 32, delegate { if (link.Connected || link.Connecting) link.Disconnect(); else link.Connect(); });
            bManage = B("Réglages", 560, 46, 126, 28, delegate { Action a = ManageRequested; if (a != null) a(); });
            bDTx = B("Émission démo", 270, 12, 100, 28, delegate { if (link.Sim != null) link.Sim.ForceTx = !link.Sim.ForceTx; }); bDAuto = B("Cycle auto", 376, 12, 84, 28, delegate { if (link.Sim != null) link.Sim.AutoTx = !link.Sim.AutoTx; }); bDProt = B("Protection", 466, 12, 84, 28, delegate { if (link.Sim != null) link.Sim.Prot = !link.Sim.Prot; });

            L(this, "ALIMENTATION", 14, 74, 140, 18, T.Dim, 8f, FontStyle.Bold);
            bOn = B("ON", 14, 94, 66, 36, delegate { link.Command("power", "on", 0); }); bOn.Accent = T.Green;
            bOff = B("OFF", 86, 94, 66, 36, delegate { if (MessageBox.Show(this, "Éteindre l'ampli IC-PW2 ?", "IC-PW2", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes) link.Command("power", "off", 0); }); bOff.Accent = T.Red;

            L(this, "MODE", 180, 74, 140, 18, T.Dim, 8f, FontStyle.Bold);
            bOper = B("STANDBY", 180, 94, 120, 36, delegate { Pw2State s = link.State; link.Command("operate", s != null && s.Operate ? "stby" : "oper", 0); });
            bTuner = B("TUNER", 306, 94, 80, 36, delegate { Pw2State s = link.State; link.Command("tuner", s != null && s.TunerOn ? "off" : "on", 0); });
            bTune = B("TUNE", 392, 94, 80, 36, delegate { link.Command("tune", "", 0); }); bTune.Accent = T.Cyan;

            L(this, "NIVEAU", 500, 74, 100, 18, T.Dim, 8f, FontStyle.Bold);
            b500 = B("500 W", 500, 94, 90, 36, delegate { link.Command("level", "500", 0); }); b1k = B("1 kW", 596, 94, 90, 36, delegate { link.Command("level", "1k", 0); });

            L(this, "ENTRÉE RF", 14, 142, 140, 18, T.Dim, 8f, FontStyle.Bold);
            bIn1 = B("ENTRÉE 1", 14, 162, 120, 36, delegate { link.Command("input", "", 1); }); bIn2 = B("ENTRÉE 2", 140, 162, 120, 36, delegate { link.Command("input", "", 2); });
            lbF1 = L(this, "", 14, 200, 120, 18, T.Text, 9f, FontStyle.Regular); lbF2 = L(this, "", 140, 200, 120, 18, T.Text, 9f, FontStyle.Regular);
            L(this, "ANTENNE (de l'entrée active)", 290, 142, 260, 18, T.Dim, 8f, FontStyle.Bold);
            for (int i = 0; i < 6; i++) { int n = i + 1; ant[i] = B("ANT " + n, 290 + i * 66, 162, 62, 36, delegate { link.Command("antenna", "", n); }); }

            view = new Pw2View(link); view.SetBounds(14, 228, 672, 262); Controls.Add(view);
            lbResult = L(this, "", 14, 496, 672, 20, T.Amber, 9f, FontStyle.Regular);
            lbFoot = L(this, "", 14, 518, 672, 18, T.Dim, 9f, FontStyle.Regular);
            lbWarn = L(this, "Non essayé sur un vrai IC-PW2 (liaison reconstituée d'après des observations). Aucune commande n'est rejouée.", 14, 536, 672, 18, T.Dim, 8f, FontStyle.Italic);
            bOn.AccessibleName = "allumer l'ampli"; bOn.AccessibleDescription = "l'ampli va s'allumer"; bOff.AccessibleName = "éteindre l'ampli"; bOper.AccessibleName = "mode de l'ampli"; bOper.AccessibleDescription = "l'ampli va se mettre en marche"; bOper.Says = delegate { return bOper.Checked ? "en marche" : "en attente"; }; bTuner.AccessibleName = "accordeur de l'ampli"; bTune.AccessibleName = "lancer l'accord de l'ampli"; bTune.AccessibleDescription = "l'ampli va s'accorder";
            b500.AccessibleName = "niveau 500 watts"; b1k.AccessibleName = "niveau 1 kilowatt"; bIn1.AccessibleName = "entrée 1"; bIn2.AccessibleName = "entrée 2"; for (int i = 0; i < 6; i++) ant[i].AccessibleName = "antenne " + (i + 1); foreach (Btn b in new Btn[] { bOper, bTuner, bIn1, bIn2, b500, b1k, bDTx, bDAuto, bDProt }) b.Toggles = b.Asks = true; foreach (Btn b in ant) b.Toggles = b.Asks = true; bConn.Says = delegate { return null; };      // « Connecter » ou « Déconnecter » : son texte dit déjà tout
            link.Changed += OnChanged; tmr.Interval = 250; tmr.Tick += delegate { Refresh2(); }; tmr.Start();
            FormClosing += delegate { try { if (WindowState == FormWindowState.Normal) { Cfg.SetInt("pw2.x", Left); Cfg.SetInt("pw2.y", Top); } Cfg.Save(); } catch { } tmr.Stop(); try { link.Changed -= OnChanged; } catch { } };
            Refresh2();
        }
        void OnChanged() { try { if (IsHandleCreated && !IsDisposed) BeginInvoke((Action)delegate { Refresh2(); }); } catch { } }
        static string F(double f) { return f > 0 ? f.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + " MHz" : "—"; }
        void Refresh2()
        {
            if (IsDisposed) return; Pw2State s = link.State; bool c = link.Connected, on = c && s != null && s.Power == "on";
            lbStatus.Text = link.Status + (c && s != null && s.Power == "off" ? " - ampli éteint" : "");
            bConn.Text = c || link.Connecting ? "Déconnecter" : "Connecter"; bConn.Checked = c; bConn.Toggles = false;
            bOn.Enabled = c && (s == null || s.Power != "on"); bOff.Enabled = on;
            foreach (Btn b in new Btn[] { bOper, bTuner, bTune, bIn1, bIn2, b500, b1k }) b.Enabled = on;
            bOn.Checked = on; bOn.Fill = on ? Color.FromArgb(34, 130, 58) : Color.Empty; bool off = c && s != null && s.Power == "off"; bOff.Checked = off; bOff.Fill = off ? Color.FromArgb(160, 38, 38) : Color.Empty;
            bool oper = on && s.Operate; bOper.Text = oper ? "OPERATE" : "STANDBY"; bOper.Checked = oper; bOper.Accent = oper ? T.Green : T.Amber;
            bTuner.Checked = on && s.TunerOn; bTune.Checked = on && s.Tuning;
            bOn.Toggles = bOff.Toggles = false; bIn1.Checked = on && s.Input == 1; bIn2.Checked = on && s.Input == 2; b500.Checked = on && s.Level == "500"; b1k.Checked = on && s.Level == "1k";
            lbF1.Text = on ? F(s.FreqMHz[0]) : ""; lbF2.Text = on ? F(s.FreqMHz[1]) : "";
            int cur = on && s.Input >= 1 ? s.Ant[s.Input - 1] : 0; for (int i = 0; i < 6; i++) { ant[i].Enabled = on && s.Input >= 1; ant[i].Checked = cur == i + 1; }
            bool demo = link.IsSim; bDTx.Visible = bDAuto.Visible = bDProt.Visible = demo; if (demo) { Pw2Sim sm = link.Sim; bDTx.Enabled = bDAuto.Enabled = bDProt.Enabled = sm != null; bDTx.Checked = sm != null && sm.ForceTx; bDAuto.Checked = sm != null && sm.AutoTx; bDProt.Checked = sm != null && sm.Prot; }
            lbTitle.Text = demo ? "IC-PW2 - DÉMO" : "Icom IC-PW2"; lbResult.Text = link.LastResult;
            string f = ""; if (on) { f = (s.Band.Length > 0 ? s.Band + "   " : "") + (!double.IsNaN(s.Temp) ? "Air entrant " + s.Temp.ToString("0") + " °C" : "") + (!double.IsNaN(s.Humidity) ? ", " + s.Humidity.ToString("0") + " %" : "") + (s.Clock.Length > 0 ? "   Heure de l'ampli " + s.Clock : ""); }
            lbFoot.Text = f; view.Invalidate();
        }
        protected override void Dispose(bool d) { if (d) { try { tmr.Dispose(); } catch { } } base.Dispose(d); }
    }

    // Voyants et vumetres en barres de l'IC-PW2 (les valeurs en W, A, V et ROS sont des estimations d'apres l'echelle de l'afficheur).
    public class Pw2View : Control, INavParts
    {
        // voix : les voyants et les mesures, d'une traite
        public void NavParts(List<NavStop> l) { NavItem s = new NavItem("pw2", this, "mesures de l'ampli", Told, delegate { return null; }); s.Always = true; l.Add(s); }
        string Told()
        {
            Pw2State s = link.State; if (!link.Connected || s == null) return "déconnecté"; if (s.Power != "on") return "ampli éteint"; string t = (s.Protection ? "protection, " : "") + (s.Tuning ? "accord en cours, " : "") + (s.Operate ? "en marche" : "en attente") + (s.TxKnown ? s.Tx ? ", émission" : ", réception" : ""); if (!s.Bars) return t + ", mesures non transmises, afficheur en vue aiguille" + Rest(s);
            if (s.OutW >= 0) t += ", puissance " + AmpVoice.Count(s.OutW, "watt"); if (s.Swr > 0) t += ", R O S " + VoiceNames.Clean(s.Swr.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)); if (s.PaA >= 0) t += ", courant " + AmpVoice.Count(s.PaA, "ampère"); if (s.PaV > 0) t += ", tension " + AmpVoice.Count(s.PaV, "volt"); if (s.Raw[5] >= 0) t += ", température " + Math.Round(100 * Pw2Proto.Fill(s, 5)) + " pour cent"; return t + Rest(s);
        }
        // entrée, antenne et bande utilisées, dernière émission, air entrant : ce que la fenêtre montre ailleurs, en un seul arrêt
        string Rest(Pw2State s)
        {
            string b = s.Input >= 1 && s.FreqMHz[s.Input - 1] > 0 ? VoiceText.Band((long)(s.FreqMHz[s.Input - 1] * 1e6)) : ""; return (s.Tx ? "" : AmpVoice.LastTx(link)) + (s.Input >= 1 ? ", entrée " + s.Input : "") + (s.TxAnt >= 1 ? ", antenne " + s.TxAnt : "") + (b.Length > 0 ? ", " + b : "") + (!double.IsNaN(s.Temp) ? ", air entrant " + AmpVoice.Count(s.Temp, "degré") : "");
        }
        readonly Pw2Link link;
        public Pw2View(Pw2Link l) { link = l; SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true); BackColor = T.Bg; }
        static void Lamp(Graphics g, int x, int y, string t, bool on, Color c)
        {
            using (Brush b = new SolidBrush(on ? c : Color.FromArgb(40, 46, 56))) g.FillEllipse(b, x, y + 3, 14, 14);
            using (Pen p = new Pen(Color.FromArgb(90, 100, 115))) g.DrawEllipse(p, x, y + 3, 14, 14);
            using (Brush b = new SolidBrush(on ? T.Text : T.Dim)) g.DrawString(t, new Font("Segoe UI", 9f, FontStyle.Bold), b, x + 20, y + 1);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit; g.Clear(T.Bg);
            Pw2State s = link.State; bool on = link.Connected && s != null && s.Power == "on";
            using (Pen p = new Pen(T.Edge)) g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
            Lamp(g, 12, 6, "RX", on && s.TxKnown && !s.Tx, T.Green); Lamp(g, 80, 6, "TX", on && s.Tx, T.Red); Lamp(g, 148, 6, "OPERATE", on && s.Operate, T.Green);
            Lamp(g, 262, 6, "ACCORD", on && s.Tuning, T.Cyan); Lamp(g, 360, 6, "PROTECTION", on && s.Protection, T.Red);
            string[] unit = new string[6]; string[] val = new string[6];
            if (on && s.Bars)
            {
                val[0] = s.OutW >= 0 ? s.OutW.ToString("0") + " W" : ""; val[1] = s.Raw[1] >= 0 ? (100 * Pw2Proto.Fill(s, 1)).ToString("0") + " %" : ""; val[2] = s.Swr > 0 ? s.Swr.ToString("0.0") : "";
                val[3] = s.PaA >= 0 ? s.PaA.ToString("0") + " A" : ""; val[4] = s.PaV > 0 ? s.PaV.ToString("0") + " V" : ""; val[5] = s.Raw[5] >= 0 ? (100 * Pw2Proto.Fill(s, 5)).ToString("0") + " % (COOL→HOT)" : "";
            }
            string[] cap = { "Po (puissance)", "ALC", "ROS (SWR)", "Id (courant)", "Vd (tension)", "Température PA (relative)" };
            using (Font f = new Font("Segoe UI", 9f)) using (Font fb = new Font("Segoe UI", 10f, FontStyle.Bold))
            {
                for (int i = 0; i < 6; i++)
                {
                    int y = 38 + i * 36; g.DrawString(cap[i], f, new SolidBrush(T.Dim), 12, y + 4);
                    Rectangle r = new Rectangle(150, y + 2, Width - 150 - 170, 22); bool has = on && s.Bars && s.Raw[i] >= 0;
                    using (Brush b = new SolidBrush(Color.FromArgb(20, 25, 33))) g.FillRectangle(b, r);
                    double fill = has ? Pw2Proto.Fill(s, i) : 0; int segs = 40, lit = (int)Math.Round(fill * segs);
                    for (int k = 0; k < segs; k++)
                    {
                        Color c = k >= segs * 0.82 ? T.Red : (k >= segs * 0.62 ? T.Amber : T.Green); if (i == 4 || i == 5) c = k >= segs * 0.85 ? T.Red : T.Cyan;
                        using (Brush b = new SolidBrush(k < lit ? c : Color.FromArgb(34, 40, 50))) g.FillRectangle(b, r.X + 2 + k * (r.Width - 4) / segs, r.Y + 3, Math.Max(2, (r.Width - 4) / segs - 2), r.Height - 6);
                    }
                    using (Pen p = new Pen(Color.FromArgb(70, 80, 95))) g.DrawRectangle(p, r);
                    string v = has ? val[i] : "—"; g.DrawString(v, fb, new SolidBrush(has ? T.Text : T.Dim), r.Right + 10, y + 2);
                }
                if (on && !s.Bars) g.DrawString("Vue aiguille sur l'ampli : le réseau ne transmet les mesures qu'en vue barres. Passez l'afficheur de l'IC-PW2 en barres.", f, new SolidBrush(T.Amber), 12, Height - 24);
                else if (!on) g.DrawString(link.Connected ? "Ampli éteint." : "Non connecté.", f, new SolidBrush(T.Dim), 12, Height - 24);
            }
        }
    }
}
