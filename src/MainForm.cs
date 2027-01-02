using System;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO.Ports;
using System.Text;
using System.Windows.Forms;

namespace HamRadioLink
{
    // petit bouton de l'en-tête (même style que les boutons de la face avant)
    public class Btn : Control, INavPress
    {
        bool chk; public bool Checked { get { return chk; } set { if (value) Toggles = true; if (chk != value) { chk = value; Invalidate(); } } } public bool Toggles, Asks; public Func<string> Says;      // Toggles : bouton qui reste enclenché (voix : « marche » ou « arrêt », ou ce que Says en dit) ; Asks : son nouvel état vient de l'appareil, un moment après (« demandé » s'il tarde)
        public void NavPress() { LastButton = MouseButtons.Left; OnClick(EventArgs.Empty); } public bool LockStyle; public Color Accent = T.Amber; bool hot, down; public int Icon; public string Badge; public Color Fill = Color.Empty; public MouseButtons LastButton; public event EventHandler RightClick;
        public Btn() { SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true); Cursor = Cursors.Hand; }
        protected override void OnMouseEnter(EventArgs e) { hot = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hot = false; down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { down = true; LastButton = e.Button; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); if (e.Button == MouseButtons.Right && RightClick != null && ClientRectangle.Contains(e.Location)) RightClick(this, EventArgs.Empty); }
        protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit; g.Clear(Parent != null ? Parent.BackColor : T.Panel);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 2, Height - 2);
            Color top = Checked ? Color.FromArgb(58, 66, 82) : Color.FromArgb(46, 55, 70), bot = Checked ? Color.FromArgb(34, 40, 52) : Color.FromArgb(28, 34, 45);
            bool lk = LockStyle && Checked; if (lk) { top = T.LockBtn; bot = ControlPaint.Dark(T.LockBtn, 0.2f); }
            if (Fill != Color.Empty) { top = ControlPaint.Light(Fill, 0.12f); bot = ControlPaint.Dark(Fill, 0.12f); }
            if (hot) { top = ControlPaint.Light(top, 0.15f); bot = ControlPaint.Light(bot, 0.1f); } if (down) { Color t = top; top = bot; bot = t; }
            using (GraphicsPath p = T.Round(r, 5 * T.Scale)) { using (LinearGradientBrush b = new LinearGradientBrush(r, top, bot, 90f)) g.FillPath(b, p); using (Pen pen = new Pen(lk ? ControlPaint.Light(T.LockBtn, 0.6f) : (Checked ? Accent : T.Edge), Checked ? 1.4f : 1f)) g.DrawPath(pen, p); }
            if (Icon == 3)   // panneau danger : triangle + point d'exclamation ; plein (allumé) quand il y a des alertes non lues, simple contour sinon
            {
                float k = T.Scale, cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2, hw = 9.5f * k, hh = 8.5f * k;
                PointF[] tri = { new PointF(cx, cy - hh), new PointF(cx + hw, cy + hh), new PointF(cx - hw, cy + hh) };
                if (Checked) using (Brush fb = new SolidBrush(Accent)) g.FillPolygon(fb, tri);
                using (Pen ip = new Pen(Checked ? Accent : T.Dim, Math.Max(1.5f, 1.6f * k))) { ip.LineJoin = LineJoin.Round; g.DrawPolygon(ip, tri); }
                Color ec = Checked ? Color.White : T.Dim;
                using (Pen ep = new Pen(ec, Math.Max(1.6f, 1.8f * k))) g.DrawLine(ep, cx, cy - 3.5f * k, cx, cy + 1.5f * k);
                using (Brush eb = new SolidBrush(ec)) g.FillEllipse(eb, cx - 1.1f * k, cy + 3.2f * k, 2.2f * k, 2.2f * k);
            }
            else if (Icon != 0)
            {
                float k = T.Scale; RectangleF ir = new RectangleF(r.X + r.Width / 2 - 10 * k, r.Y + r.Height / 2 - 8 * k, 20 * k, 16 * k);
                using (Pen ip = new Pen(Checked ? Accent : T.Dim, Math.Max(1.5f, 1.6f * k))) { g.DrawRectangle(ip, ir.X, ir.Y, ir.Width, ir.Height); if (Icon == 1) g.DrawLine(ip, ir.X + ir.Width / 2, ir.Y, ir.X + ir.Width / 2, ir.Bottom); else g.DrawLine(ip, ir.X, ir.Y + ir.Height / 2, ir.Right, ir.Y + ir.Height / 2); }
            }
            else using (StringFormat sf = T.Center()) using (Brush b = new SolidBrush(lk ? Color.White : (Checked ? T.Text : Color.FromArgb(196, 208, 222)))) g.DrawString(Text, T.Fn("Segoe UI Semibold", 9f), b, r, sf);
            if (Badge != null) using (Brush bb = new SolidBrush(T.Amber)) g.DrawString(Badge, T.Fn("Segoe UI", 7f, FontStyle.Bold), bb, r.X + 8 * T.Scale, r.Y + 2 * T.Scale);
                    }
    }

    public partial class MainForm : Form
    {
        public const string Version = "2.57";
        const int DesignW = 1860, DesignH = 938; const double Ratio = DesignW / (double)DesignH;
        readonly List<RadioDef> radios = Radios.All(); RadioDef cur; Rig rig = new Rig();      // cur / rig / widgets = poste ACTIF (plusieurs postes peuvent être connectés en même temps)
        readonly Panel stage = new Panel(); readonly ToolTip tip = new ToolTip(), tipLink = new ToolTip();
        List<HW> widgets = new List<HW>(); readonly Dictionary<Control, Rectangle> hdr = new Dictionary<Control, Rectangle>(); readonly Dictionary<Control, float> hdrPt = new Dictionary<Control, float>();
        readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        readonly Dictionary<Rig, SerialLink> serials = new Dictionary<Rig, SerialLink>();   // liaison COM ouverte de chaque poste (pour changer RTS / DTR en direct)
        DarkCombo cbRadio, cbView, cbIface, cbPort, cbBaud, cbStop; TextBox tbHost, tbPort, tbCiv; Label lbCiv; CheckBox chkRts, chkDtr;
        Btn btnAlert, btnOpt, btnExp, btnConnect, btnMon, btnHelp, btnDefLayout, btnOk, btnUndo, btnRedo, btnReset, btnAdd, btnAlign, btnSMeter, btnRot, btnEditHelp; List<string> undo = new List<string>(); string lastSnap = "", baseSnap = ""; Label lbRos, lbStatus, lbClock, lbHint, lbLink, lbRadio, lbView;
        MonitorForm monitor; int lastVer = -1, lastFull = Environment.TickCount - 10000; bool loading = true;
        IC7760.MainForm ic;
        // un poste ouvert = une session : son moteur (Rig), sa face avant (panneau) et ses éléments
        class Sess { public RadioDef Def; public Rig Rig = new Rig(); public List<HW> W = new List<HW>(); public Panel Pane = new Panel(); public Label Note; public float Scale = 1f; public int LastVer = -1; public bool PendingDone, Fresh = true, Shares; public string Port; }
        readonly List<Sess> sess = new List<Sess>(); Sess act; int split; Btn btnSplitV, btnSplitH; bool quiet, updSess; string notice; int noticeUntil;
        // postes « épinglés » : après une connexion réussie le poste garde son bouton en haut (même après fermeture du programme) ; clic droit = le retirer
        List<string> Pins() { List<string> l = new List<string>(); foreach (string k in Cfg.Get("pins", "").Split(',')) if (k.Length > 0 && !l.Contains(k)) l.Add(k); return l; }
        void SetPins(List<string> l) { Cfg.Set("pins", string.Join(",", l.ToArray())); Cfg.Save(); }
        void Pin(string key) { List<string> l = Pins(); if (!l.Contains(key)) { l.Add(key); SetPins(l); } }
        void UnpinTick(RadioDef d) { List<string> l = Pins(); if (l.Remove(d.Key)) SetPins(l); UpdateSessUi(); }
        // paramètres de liaison du poste affiché (port, vitesse, arrêt, RTS/DTR, adresse réseau, CI-V) : mémorisés POSTE PAR POSTE
        void SaveLink()
        {
            if (cur == null || cbIface == null || IfaceIdx < 0) return; string k = cur.Key, lk = "link." + k + "."; int i = IfaceIdx;
            Cfg.SetInt(lk + "iface", i); if (cbPort.Text.Length > 0 || Cfg.Get(lk + "port", null) == null) Cfg.Set(lk + "port", cbPort.Text); Cfg.Set(lk + "host", tbHost.Text); Cfg.Set(lk + "tcpport", tbPort.Text); Cfg.SetBool(lk + "rts", chkRts.Checked); Cfg.SetBool(lk + "dtr", chkDtr.Checked);
            if (cbBaud.Text.Length > 0) Cfg.Set("baud." + k, cbBaud.Text); Cfg.SetInt("stop." + k, cbStop.SelectedIndex); if (cur.Civ >= 0 && tbCiv.Text.Trim().Length > 0) Cfg.Set("civ." + k, tbCiv.Text.Trim());
            Cfg.Save();
        } readonly List<Btn> ticks = new List<Btn>();

        public MainForm()
        {
            AutoScaleMode = AutoScaleMode.None; try { using (Graphics gd = CreateGraphics()) T.Dpi = gd.DpiX; } catch { }
            WinPlace.Install(); BackColor = T.Bg; ForeColor = T.Text; Font = new Font("Segoe UI", 9f); ClientSize = new Size(DesignW, DesignH); StartPosition = FormStartPosition.CenterScreen; DoubleBuffered = true; KeyPreview = true;
            // taille de la fenêtre : plein écran au tout premier démarrage, ensuite celle de la dernière fermeture
            { int wl = Cfg.GetInt("win.w", 0); if (wl >= 400) { Rectangle wr = new Rectangle(Cfg.GetInt("win.x", 0), Cfg.GetInt("win.y", 0), wl, Cfg.GetInt("win.h", 300)); bool vis = false; foreach (Screen sc in Screen.AllScreens) if (sc.WorkingArea.IntersectsWith(wr)) vis = true;
                  // fenêtre agrandie : on la rouvre sur l'écran où elle était à la fermeture (nom mémorisé) ; si cet écran n'existe plus, position habituelle puis, à défaut, écran principal
                  if (Cfg.GetBool("win.max", false)) { string sn = Cfg.Get("win.screen", ""); foreach (Screen sc in Screen.AllScreens) if (sn.Length > 0 && sc.DeviceName == sn) { Rectangle wa = sc.WorkingArea; wr = new Rectangle(wa.X + 40, wa.Y + 40, Math.Min(wr.Width, wa.Width - 80), Math.Min(wr.Height, wa.Height - 80)); vis = true; break; } }
                  if (vis) { StartPosition = FormStartPosition.Manual; Bounds = wr; } if (Cfg.GetBool("win.max", false)) WindowState = FormWindowState.Maximized; } else WindowState = FormWindowState.Maximized; }
            Text = "HamRadioLink " + Version + " @F5PBG 2026"; try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            stage.BackColor = T.Bg; stage.Bounds = new Rectangle(0, 0, DesignW, DesignH); Controls.Add(stage);
            BuildHeader();
            string key = Cfg.Get("radio", radios[0].Key); cur = radios[0]; foreach (RadioDef r in radios) if (r.Key == key) cur = r;
            HandleCreated += delegate { DarkBar(); }; Shown += delegate { DarkBar(); ((INavFace)this).NavFocus(); if (Cfg.Trouble != null) BeginInvoke((Action)delegate { string t = Cfg.Trouble; Cfg.Trouble = null; if (t != null) MessageBox.Show(this, t, "Réglages", MessageBoxButtons.OK, MessageBoxIcon.Warning); }); }; Activated += delegate { DarkBar(); };
            BtLink.ActiveRig = delegate { return rig; }; BtLink.AllRigs = delegate { List<Rig> rl = new List<Rig>(); foreach (Sess z in sess) rl.Add(z.Rig); return rl; };
            SoundCards.Adopt(); SoundCards.OpenPage = delegate { ShowOptions(); optDlg.GoPage(OptionsDlg.SoundId); }; MicRoute.TxActive = delegate { Rig q = rig; if (q == null || q.Def == null) return false; return !RemoteSrv.Keyed && (q.Tx || q.PttByButton || (ic != null && cur != null && cur.Key == "ic7760" && ic.Transmitting)); };   // micro vers le poste : le son ne sort sur la carte que PTT enfoncé (jamais pour déclencher le VOX du poste)
            act = NewSess(cur); Activate(act);
            tip.InitialDelay = 500; tip.ReshowDelay = 200; tip.AutoPopDelay = 12000; tipLink.InitialDelay = 500; tipLink.ReshowDelay = 200; tipLink.AutoPopDelay = 12000; tipLink.Active = Cfg.GetBool("tips", true);
            Resize += delegate { Relayout(); };
            timer.Interval = 50; timer.Tick += OnTick; timer.Start();
            Load += delegate { GpsTime.Finder = delegate { foreach (Sess z in sess) if (Radios.Fam(z.Def.Key) == "ftx1" && z.Rig.Link != null) return z.Rig; return null; }; System.Windows.Forms.Timer gt = new System.Windows.Forms.Timer(); gt.Interval = 30000; gt.Tick += delegate { GpsTime.Tick(); }; gt.Start(); Restore(); try { { List<string[]> ar = new List<string[]>(); foreach (Sess z in sess) ar.Add(new string[] { z.Def.Key, z.Def.Name }); if (ar.Count > 0) AcomCfg.Migrate(act != null ? act.Def.Key : ar[0][0]); AcomCfg.Prof = act != null ? act.Def.Key : ar[0][0]; AcomCfg.ProfName = act != null ? act.Def.Name : ar[0][1]; AcomHub.ConnectAtStart(this, ManageAmp, ar); UpdateAmpBtn(); } } catch { } try { MicRoute.Update(); } catch { } try { BtLink.Start(); } catch { } try { RxAudio.StartAll(); } catch { } try { Journal.WsjtListener.Start(); } catch { } Journal.Skin.FrameFix(this); RosGuard.Start(delegate { List<Rig> rl = new List<Rig>(); foreach (Sess z in sess) rl.Add(z.Rig); return rl; }); PmaxGuard.Start(delegate { List<Rig> rl = new List<Rig>(); foreach (Sess z in sess) rl.Add(z.Rig); return rl; }); AmpGuard.Start(delegate { List<Rig> rl = new List<Rig>(); foreach (Sess z in sess) rl.Add(z.Rig); return rl; }); VoiceWatch.Start(BtLink.ActiveRig, BtLink.AllRigs); VoiceForms.StopTx = delegate { return StopAllTx("touche Échap, autre fenêtre"); }; VoiceCmd.Start(this, BtLink.ActiveRig, delegate(string s) { notice = s.Length > 0 ? "Ordre parlé : " + s : null; noticeUntil = Environment.TickCount + 10000; lastVer = -1; }); BeginInvoke((Action)delegate { try { InitLog(); Journal.Hub.Prepare(); } catch { } try { Updater.CheckAtStart(this); } catch { } }); }; FormClosed += delegate { VoiceCmd.Stop(); RosGuard.Stop(false); if (dde != null) { try { dde.Dispose(); } catch { } } TuneMic.Stop(null); MicRoute.Stop(); BtLink.Stop(); if (cmdSrv != null) { try { cmdSrv.Dispose(); } catch { } } if (cmdSrv2 != null) { try { cmdSrv2.Dispose(); } catch { } } }; FormClosing += OnClosing; loading = false;
        }

        // ============================================================ en-tête
        T0 Add<T0>(T0 c, int x, int y, int w, int h, float pt) where T0 : Control { stage.Controls.Add(c); hdr[c] = new Rectangle(x, y, w, h); hdrPt[c] = pt; c.VisibleChanged += delegate { StatusRoom(); }; return c; }
        // message d'état et réponses aux ordres parlés : quatre lignes si rien n'est affiché dessous ; sinon (cases des postes, alerte ROS, vue config) sa seule rangée, en lettres plus petites si le texte n'y tient pas, juste assez pour en montrer deux lignes
        float hdrK = 1;
        void StatusRoom()
        {
            Rectangle a; if (lbStatus == null || !hdr.TryGetValue(lbStatus, out a)) return; int low = 56; foreach (KeyValuePair<Control, Rectangle> kv in hdr) { Rectangle r = kv.Value; if (kv.Key != lbStatus && r.Right > a.X && r.X < a.Right && r.Y > 20 && r.Y < low && kv.Key.Visible) low = r.Y; }
            int h = (int)Math.Round((low < 56 ? a.Height : 54) * hdrK); if (lbStatus.Height != h) lbStatus.Height = h; float pt = hdrPt[lbStatus], old = T.Scale; T.Scale = hdrK; Font f = T.Fn("Segoe UI", pt); Size z = new Size(lbStatus.Width, int.MaxValue); while (pt > 6 && TextRenderer.MeasureText("Ép\nÉp", f).Height > h && TextRenderer.MeasureText(lbStatus.Text, f, z, TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl).Height > h) f = T.Fn("Segoe UI", pt -= 0.25f); T.Scale = old; if (lbStatus.Font != f) lbStatus.Font = f;
        }
        Label Lab(string t, int x, int y, int w, int h, float pt, Color col, bool bold)
        {
            Label l = new Label(); l.Text = t; l.ForeColor = col; l.BackColor = Color.Transparent; l.AutoSize = false; l.TextAlign = ContentAlignment.MiddleLeft; l.Font = new Font("Segoe UI", pt, bold ? FontStyle.Bold : FontStyle.Regular);
            return Add(l, x, y, w, h, pt);
        }
        DarkCombo Cmb(int x, int y, int w, params string[] items) { DarkCombo c = new DarkCombo(); foreach (string s in items) c.Items.Add(s); c.DropDownClosed += delegate { if (!c.ByKey && IsHandleCreated) BeginInvoke((Action)delegate { if (Focused(this) == c) ((INavFace)this).NavFocus(); }); }; return Add(c, x, y, w, 26, 9f); }      // choix fait à la souris : les flèches règlent de nouveau la fréquence, elles ne changent plus de poste
        Btn Bt(string t, int x, int y, int w, int h, Action a) { Btn b = new Btn(); b.Text = t; b.Click += delegate { if (b.LastButton != MouseButtons.Right) a(); }; return Add(b, x, y, w, h, 9f); }
        TextBox Tb(int x, int y, int w) { TextBox t = new TextBox(); t.BackColor = T.Panel2; t.ForeColor = T.Text; t.BorderStyle = BorderStyle.FixedSingle; return Add(t, x, y, w, 24, 9f); }
        CheckBox Chk(string t, int x, int y, int w) { CheckBox c = new DarkCheck(); c.Text = t; c.ForeColor = T.Text; c.BackColor = Color.Transparent; return Add(c, x, y, w, 24, 9f); }

        void BuildHeader()
        {
            lbRadio = Lab("Radio", 14, 0, 52, 26, 9f, T.Dim, false); cbRadio = Cmb(70, 0, 300);
            foreach (RadioDef r in radios) cbRadio.Items.Add(r.Name); cbRadio.MaxDropDownItems = 32;
            cbRadio.SelectedIndexChanged += delegate { if (!loading) SwitchRadio(); };
            lbView = Lab("Vue", 14, 25, 52, 26, 9f, T.Dim, false); cbView = Cmb(70, 25, 170, "normal", "vue config"); cbView.SelectedIndex = 0;
            cbView.SelectedIndexChanged += delegate
            {
                if (loading) return;
                if (ic != null && act != null && act.Def != null && act.Def.Key == "ic7760") { if (cbView.SelectedIndex == 1) { if (!skipViewWarn && MessageBox.Show(this, "Attention : la « vue config » permet de déplacer et redimensionner les éléments de ce poste.\nUne fausse manœuvre peut abîmer l'aspect (le « skin ») du poste.\n\nValider enregistre, « Réinit » remet l'aspect d'origine.\n\nPasser en vue config ?", "Vue config", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) { loading = true; cbView.SelectedIndex = 0; loading = false; return; } ic.BeginEdit(); IcView(true); } else if (!ic.EndEdit()) { loading = true; cbView.SelectedIndex = 1; loading = false; } return; }
                if (cbView.SelectedIndex == 1 && !skipViewWarn && MessageBox.Show(this, "Attention : la « vue config » permet de déplacer, redimensionner et modifier les éléments de ce poste (commandes CAT, noms, tailles).\nUne fausse manœuvre peut abîmer l'aspect (le « skin ») du poste.\n\nValider enregistre, « Réinit » remet l'aspect d'origine.\n\nPasser en vue config ?", "Vue config", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                { loading = true; cbView.SelectedIndex = 0; loading = false; return; }
                SetView(cbView.SelectedIndex == 1);
            };
            btnSplitV = Bt("", 508, 25, 36, 26, delegate { SetSplit(split == 1 ? 0 : 1); }); btnSplitH = Bt("", 550, 25, 36, 26, delegate { SetSplit(split == 2 ? 0 : 2); }); btnSplitV.Icon = 1; btnSplitH.Icon = 2; btnSplitV.Visible = btnSplitH.Visible = false;
            btnAdd = Bt("Ajouter", 250, 25, 90, 26, AddElement); btnAdd.Visible = false; btnOk = Bt("Valider", 346, 25, 90, 26, ValidateView); btnOk.Accent = T.Green; btnUndo = Bt("Retour arrière", 442, 25, 130, 26, UndoMove); btnRedo = Bt("Retour avant", 0, 25, 120, 26, RedoMove); btnRedo.Visible = false; btnReset = Bt("Réinit", 578, 25, 80, 26, ResetAll); btnReset.Accent = T.Red; btnDefLayout = btnReset; btnAlign = Bt("Aligner", 664, 25, 80, 26, AlignAll); btnSMeter = Bt("S-mètre", 750, 25, 80, 26, AddBigMeter); btnRot = Bt("Pivoter 90°", 836, 25, 110, 26, RotateSel); btnEditHelp = Bt("Aide", 952, 25, 70, 26, ShowEditHelp); btnRot.Visible = btnEditHelp.Visible = false; btnOk.Visible = btnUndo.Visible = btnReset.Visible = btnAlign.Visible = btnSMeter.Visible = false;
            HW.SelectedChanged = ShowSelInfo;
            lbHint = Lab("Clic = choisir (Suppr) · glisser = déplacer · coin = taille · clic droit = CAT", 840, 25, 400, 26, 9f, T.Amber, false); lbHint.Visible = false;
            btnMon = Bt("Moniteur CAT", 384, 0, 130, 26, ShowMonitor); btnHelp = Bt("?", 522, 0, 34, 26, ShowHelp); btnAlert = Bt("", 562, 0, 26, 26, ShowAlerts); btnAlert.Icon = 3; btnAlert.Accent = T.Red; btnOpt = Bt("\u2699", 592, 0, 34, 26, ShowOptions); btnExp = Bt("\u21C5", 632, 0, 34, 26, ShowExport);
            lbClock = Lab("", 672, 0, 104, 26, 10f, T.Cyan, true);
            lbLink = Lab("LIAISON", 1110, 0, 120, 14, 8.5f, T.Amber, true);
            cbIface = Cmb(1110, 14, 250, IfaceAll);
            cbIface.MouseUp += delegate(object so, MouseEventArgs me) { if (me.Button == MouseButtons.Right) IfaceRight(); };
            cbIface.SelectedIndexChanged += delegate { UpdateIface(); };
            btnConnect = Bt("CONNECTER", 1372, 10, 170, 30, ToggleConnect); btnConnect.Accent = T.Green;
            btnConnect.RightClick += delegate { FlipAuto(); };
            btnSrv = Bt("Serveur", 1672, 10, 110, 30, ShowServer); btnSrv.Accent = T.Cyan;
            btnLog = Bt("LOG", 1672, 42, 110, 30, ShowLog); btnLog.Accent = T.Cyan;
            btnLock = Bt("Lock", 1790, 10, 60, 30, ToggleAppLock); btnLock.LockStyle = true;
            btnShare = Bt("Partage", 1552, 10, 110, 30, ShowShare); btnShare.Accent = T.Cyan;
            btnAmp = Bt("Ampli", 1552, 42, 110, 30, delegate { AcomHub.ShowPanel(this, ManageAmp); }); btnAmp.Accent = T.Cyan; btnAmp.RightClick += delegate { ManageAmp(); };
            tip.SetToolTip(btnAmp, "Amplificateur : clic gauche = panneau de l'ampli (ACOM 500S), clic droit = gestion des amplis (choix de l'ampli, port série, options).");
            AcomHub.Changed = delegate { try { if (IsHandleCreated && !IsDisposed) BeginInvoke((Action)delegate { UpdateAmpBtn(); }); } catch { } };
            cbPort = Cmb(1110, 42, 138); cbBaud = Cmb(1256, 42, 100, "4800", "9600", "19200", "38400", "57600", "115200"); cbStop = Cmb(1364, 42, 56, "1", "2"); cbStop.SelectedIndex = 0; tipLink.SetToolTip(cbBaud, "Débit de la liaison série (bauds) : utilisez le débit le plus haut que permet le poste. Il doit être identique au réglage du poste (menu CAT RATE) ; en cas d'erreurs de lecture, baissez-le des deux côtés."); tipLink.SetToolTip(cbStop, "Bits d'arrêt (stop bits) de la liaison série : 1 ou 2. Généralement 1 bit d'arrêt (8 bits de données, sans parité) ; ne passer à 2 que si le poste l'exige (certains Yaesu).");
            chkRts = Chk("RTS", 1430, 42, 62); chkDtr = Chk("DTR", 1494, 42, 62); chkRts.Checked = true;
            EventHandler lines = (s, e) => { SerialLink sl; if (rig != null && serials.TryGetValue(rig, out sl) && sl.IsOpen) sl.SetLines(chkRts.Checked, chkDtr.Checked); };   // clic sur RTS / DTR : agit tout de suite sur la liaison COM ouverte du poste affiché (pas au simple changement de poste)
            chkRts.Click += lines; chkDtr.Click += lines;
            btnKns = Bt("Réglages LAN…", 1110, 42, 250, 24, delegate { OpenKns(false); }); btnKns.Visible = false;
            tbHost = Tb(1110, 42, 250); tbPort = Tb(1372, 42, 90); tbHost.Text = "127.0.0.1"; tbPort.Text = "4532";
            lbCiv = Lab("CI-V hex", 1560, 44, 62, 22, 9f, T.Dim, false); tbCiv = Tb(1624, 42, 44); lbCiv.Visible = tbCiv.Visible = false;
            lbStatus = Lab("", 784, 0, 316, 26, 8f, T.Dim, false); lbStatus.TextAlign = ContentAlignment.TopLeft; lbStatus.MouseUp += delegate(object o, MouseEventArgs me) { if (me.Button == MouseButtons.Right) StatusMenu(Control.MousePosition); }; lbStatus.TextChanged += delegate { StatusRoom(); };
            lbRos = Lab("ALERTE ROS", 784, 28, 316, 24, 12f, T.Red, true); lbRos.TextAlign = ContentAlignment.MiddleCenter; lbRos.Visible = false; lbRos.Paint += delegate(object o, PaintEventArgs pe) { using (Pen p = new Pen(T.Red, 3)) pe.Graphics.DrawRectangle(p, 1, 1, lbRos.Width - 3, lbRos.Height - 3); };
            { ContextMenuStrip pm = new ContextMenuStrip(); pm.BackColor = T.Panel2; pm.ForeColor = T.Text; ToolStripItem pa = pm.Items.Add("Actualiser la liste des ports COM"); pa.Click += delegate { RefreshPorts(); }; cbPort.ContextMenuStrip = pm; }   // clic droit sur le port COM : relit les ports présents
            RefreshPorts(); RefillIface(); IfaceSet(0); cbBaud.Text = "38400";
        }
        // clic droit sur la liaison : réglages du réseau (TS-890), compte du poste (IC-7760 par le réseau) ; faux = rien pour ce poste
        bool IfaceRight()
        {
            if (cur == null) return false; if (cur.Fk == Ts890Net.Key) { OpenKns(false); return true; } if (cur.Key != "ic7760" || IfaceIdx != 5) return false;
            string u0, p0; IcomLanDlg.Ask(this, true, "Compte du poste pour la liaison réseau : utilisateur et mot de passe réglés dans l'IC-7760 (Réseau > Utilisateur).", out u0, out p0); return true;
        }
        // clic droit sur CONNECTER : ce poste se connecte tout seul au lancement, ou non ; rend le nouveau choix
        bool FlipAuto()
        {
            string ak = "auto." + cur.Key; bool v = !Cfg.GetBool(ak, false); Cfg.SetBool(ak, v); Cfg.Save(); btnConnect.Badge = v ? "AUTO" : null; btnConnect.Invalidate(); tip.SetToolTip(btnConnect, "Clic droit : connexion automatique de ce poste au lancement (" + (v ? "activée" : "désactivée") + ")"); return v;
        }
        // clic droit sur le message d'état : ignorer un avertissement (identifiant du poste différent, « ?; reçus ») pour ce poste, ou les réafficher
        bool canIgnId, canIgnErr;
        void StatusMenu(Point at)
        {
            if (cur == null) return;
            ContextMenuStrip m = new ContextMenuStrip(); m.BackColor = T.Panel2; m.ForeColor = T.Text; string k = cur.Key, seen = rig != null ? rig.SeenId : "";
            ToolStripItem a = m.Items.Add("Ignorer l'avertissement « le poste répond un autre identifiant » (" + cur.Name + ")"); a.Enabled = canIgnId && seen.Length > 0;
            a.Click += delegate { Cfg.Set("ignore." + k + ".id", seen); Cfg.Save(); lastVer = -1; };
            ToolStripItem b = m.Items.Add("Ne plus afficher les « ?; reçus » (" + cur.Name + ")"); b.Enabled = canIgnErr;
            b.Click += delegate { Cfg.SetBool("ignore." + k + ".err", true); Cfg.Save(); lastVer = -1; };
            ToolStripItem c = m.Items.Add("Réafficher les messages ignorés (" + cur.Name + ")"); c.Enabled = Cfg.Get("ignore." + k + ".id", "").Length > 0 || Cfg.GetBool("ignore." + k + ".err", false);
            c.Click += delegate { Cfg.Set("ignore." + k + ".id", ""); Cfg.SetBool("ignore." + k + ".err", false); Cfg.Save(); lastVer = -1; };
            m.Items.Add(new ToolStripSeparator()); ToolStripItem d = m.Items.Add("Copier le message"); d.Click += delegate { try { Clipboard.SetText(lbStatus.Text); } catch { } };
            m.Show(at);
        }
        void RefreshPorts() { string p = cbPort.Text; cbPort.Items.Clear(); try { foreach (string s in SerialPort.GetPortNames()) cbPort.Items.Add(s); } catch { } if (p.Length > 0) SetPort(p); else if (cbPort.Items.Count > 0) cbPort.SelectedIndex = 0; }
        // choisit un port COM ; s'il n'est pas présent (poste éteint, USB absent) il est ajouté à la liste pour ne pas être remplacé : le port ne change que si l'utilisateur le change
        void SetPort(string p) { if (p == null || p.Length == 0) { cbPort.SelectedIndex = -1; return; } if (cbPort.Items.IndexOf(p) < 0) cbPort.Items.Add(p); cbPort.Text = p; }
        // liste « Liaison » : chaque poste ne propose que les liaisons qui le concernent. Les numéros d'origine (0 COM, 1 TCP, 2 virtuel, 3 TCI, 4 LAN Kenwood) restent ceux des réglages et du code.
        static readonly string[] IfaceAll = { "Port COM (CAT direct)", "CAT sur TCP (brut)", "Poste virtuel (simulateur)", "TCI (ExpertSDR3, Thetis…)", "LAN Kenwood KNS (CAT + waterfall + son)", "LAN Icom (câble réseau, sans USB)" };
        readonly List<int> ifaceMap = new List<int>();
        bool IfaceOk(int l) { if (cur != null && cur.Key == "ic7760") return l == 0 || l == 2 || l == 5; return l != 5; }   // IC-7760 : câble USB (CI-V), réseau Icom (UDP) ou poste virtuel seulement ; les autres postes n'ont pas la liaison réseau Icom
        void RefillIface()
        {
            bool ol = loading; loading = true; try { cbIface.Items.Clear(); ifaceMap.Clear(); for (int l = 0; l < IfaceAll.Length; l++) if (IfaceOk(l)) { ifaceMap.Add(l); cbIface.Items.Add(IfaceAll[l]); } } finally { loading = ol; }
        }
        int IfaceIdx { get { int s = cbIface.SelectedIndex; return s >= 0 && s < ifaceMap.Count ? ifaceMap[s] : -1; } }
        void IfaceSet(int l) { int p = ifaceMap.IndexOf(l); cbIface.SelectedIndex = p >= 0 ? p : (ifaceMap.Count > 0 ? 0 : -1); }
        void FixIface() { int i = IfaceIdx; if (cur != null && cur.Tci && (i == 0 || i == 1)) IfaceSet(3); else if (cur != null && !cur.Tci && i == 3) IfaceSet(0); }
        // la touche « Ampli » occupe la place sous « Partage » : quand le champ CI-V est affiché, la rangée port / vitesse se resserre pour lui laisser sa place
        void FitCivRow(bool civ)
        {
            if (hdr == null || !hdr.ContainsKey(cbPort)) return;
            if (civ) { hdr[cbPort] = new Rectangle(1110, 42, 112, 26); hdr[cbBaud] = new Rectangle(1226, 42, 84, 26); hdr[cbStop] = new Rectangle(1314, 42, 46, 26); hdr[chkRts] = new Rectangle(1364, 42, 56, 24); hdr[chkDtr] = new Rectangle(1422, 42, 56, 24); hdr[lbCiv] = new Rectangle(1480, 44, 36, 22); hdr[tbCiv] = new Rectangle(1516, 42, 32, 24); lbCiv.Text = "CI-V"; }
            else { hdr[cbPort] = new Rectangle(1110, 42, 138, 26); hdr[cbBaud] = new Rectangle(1256, 42, 100, 26); hdr[cbStop] = new Rectangle(1364, 42, 56, 26); hdr[chkRts] = new Rectangle(1430, 42, 62, 24); hdr[chkDtr] = new Rectangle(1494, 42, 62, 24); hdr[lbCiv] = new Rectangle(1560, 44, 62, 22); hdr[tbCiv] = new Rectangle(1624, 42, 44, 24); lbCiv.Text = "CI-V hex"; }
            Relayout();
        }
        void UpdateCiv() { if (cur == null || tbCiv == null) return; bool v = !HW.Edit && cur.Civ >= 0 && IfaceIdx >= 0 && IfaceIdx <= 1; lbCiv.Visible = tbCiv.Visible = v; FitCivRow(v); if (cur.Civ >= 0) tbCiv.Text = Cfg.Get("civ." + cur.Key, cur.Civ.ToString("X2")); }
        void UpdateIface()
        {
            int i = IfaceIdx; bool hide = HW.Edit; bool com = i == 0 && !hide, net = (i == 1 || i == 3 || i == 5) && !hide; lbLink.Visible = cbIface.Visible = !hide;   // en vue config, tout le bloc LIAISON est masqué pour gagner de la place
            cbPort.Visible = cbBaud.Visible = cbStop.Visible = chkRts.Visible = chkDtr.Visible = com; tbHost.Visible = tbPort.Visible = net; UpdateCiv();
            btnKns.Visible = i == 4 && !hide;   // LAN Kenwood : tout se règle dans la fenêtre « Réglages LAN » (ouverte seule à la première connexion)
            if (i == 3 && tbPort.Text == "4533") tbPort.Text = "40001"; if (i == 1 && tbPort.Text == "40001") tbPort.Text = "4533"; if (i == 5 && (tbPort.Text == "4533" || tbPort.Text == "40001")) tbPort.Text = "50001"; if (i != 5 && tbPort.Text == "50001") tbPort.Text = i == 3 ? "40001" : "4533";   // liaison réseau Icom : port de contrôle 50001
        }
        Btn btnKns;
        // fenêtre « Réglages LAN » du TS-890S : adresse, compte, CAT sur COM (port, débit, RTS, DTR), son ; ouverte seule tant que rien n'est réglé, ensuite par ce bouton ou par un clic droit sur Liaison
        bool OpenKns(bool need)
        {
            using (Ts890Dlg d = new Ts890Dlg(need)) { bool ok = d.ShowDialog(this) == DialogResult.OK; UpdateIface(); return ok; }
        }
        void SwitchRadio()
        {
            if (cbRadio.SelectedIndex < 0 || radios[cbRadio.SelectedIndex] == cur) return;
            if (!OpenRadio(radios[cbRadio.SelectedIndex])) { loading = true; cbRadio.SelectedItem = cur.Name; loading = false; }
        }
        // ouvre (ou réactive) un poste : un poste connecté reste ouvert à côté du nouveau ; un poste non connecté est remplacé
        bool OpenRadio(RadioDef want)
        {
            if (want == cur) return true; if (!Settle()) return false; bool ed = HW.Edit; if (ed) cur.SaveCat(); SaveLink();
            Sess old = act; Sess ns = sess.Find(delegate(Sess x) { return x.Def == want; }); if (ns == null) ns = NewSess(want);
            Activate(ns); if (old != ns && old.Rig.Link == null && !ServerBound(old.Def.Key) && !(old.Def.Key == "ic7760" && ic != null && ic.IsConnected)) DropSess(old);
            if (ed) { undo.Clear(); redo.Clear(); baseSnap = lastSnap = Snap(); ViewButtons(); AutoSplitAll(); }
            return true;
        }
        // poste « jumeau » d'un poste ouvert : même nom suivi de « Portable » (ou l'inverse) ; seul ce choix est offert au téléphone en plus des postes ouverts
        bool PortableTwin(RadioDef w)
        {
            foreach (Sess z in sess.ToArray()) { string a = z.Def.Name, b = w.Name; if (b == a + " Portable" || a == b + " Portable") return true; }
            return false;
        }
        Sess NewSess(RadioDef d) { CatLog.Event(d.Key, "poste ouvert"); Sess s = new Sess(); s.Def = d; s.Rig.Def = d; d.LoadUser(); s.Pane.BackColor = Color.Transparent; stage.Controls.Add(s.Pane); sess.Add(s); return s; }
        void DropSess(Sess s)
        {
            if (s == act) return; CatLog.Event(s.Def.Key, "poste fermé");
            foreach (HW w in s.W) { tip.SetToolTip(w, null); w.Dispose(); }
            s.W.Clear(); stage.Controls.Remove(s.Pane); s.Pane.Dispose(); sess.Remove(s); try { s.Rig.Disconnect(); } catch { }
            if (sess.Count < 2 && split != 0) split = 0; UpdateSessUi(); Relayout();
        }
        // poste « jumeau » (classique <-> Portable) : le poste quitté se déconnecte et le nouveau se connecte tout seul, avec la même liaison (même port COM)
        bool autoRun; Sess handoverTo, wantConn;   // wantConn : poste jumeau qui doit se connecter (pas encore connecté : si on repasse vite à l'autre, la connexion le suit quand même)
        bool SessConn(Sess s) { return s.Rig.Link != null || (s.Def.Key == "ic7760" && s == act && ic != null && ic.IsConnected); }   // l'IC-7760 classique se connecte par sa propre fenêtre (ic)
        void Handover(Sess old, Sess ns)
        {
            if (autoRun || old == null || old == ns || !(SessConn(old) || old == wantConn) || SessConn(ns) || !Radios.Twins(old.Def.Key, ns.Def.Key)) return;
            string a = "link." + old.Def.Key + ".", b = "link." + ns.Def.Key + ".";
            foreach (string sfx in new string[] { "iface", "port", "host", "tcpport", "rts", "dtr" }) { string v = Cfg.Get(a + sfx, null); if (v != null) Cfg.Set(b + sfx, v); }
            foreach (string p in new string[] { "baud.", "stop.", "civ." }) { string v = Cfg.Get(p + old.Def.Key, null); if (v != null) Cfg.Set(p + ns.Def.Key, v); }
            if (Cfg.GetBool("auto." + old.Def.Key, false)) { Cfg.SetBool("auto." + old.Def.Key, false); Cfg.SetBool("auto." + ns.Def.Key, true); }   // la connexion automatique suit le poste utilisé (un seul des deux jumeaux se connecte au lancement)
            Cfg.Save();
            try { if (old.Def.Key == "ic7760" && ic != null && old == act) ic.ConnectToggle(); else old.Rig.Disconnect(); } catch { } old.Port = null; old.Shares = false; handoverTo = ns;
        }
        void Activate(Sess s)
        {
            Handover(act, s);
            if (act != s) { if (monitor != null && !monitor.IsDisposed) monitor.Close(); if (optDlg != null && !optDlg.IsDisposed) optDlg.Close(); }
            act = s; cur = s.Def; rig = s.Rig; widgets = s.W; Cfg.Set("radio", cur.Key); AcomCfg.Prof = cur.Key; AcomCfg.ProfName = cur.Name; if (btnAmp != null) UpdateAmpBtn(); MicRoute.Key = cur.Key; try { MicRoute.Update(); } catch { }
            bool ol = loading; loading = true; cbRadio.SelectedIndex = radios.IndexOf(cur); loading = ol;
            if (s.Fresh) { s.Fresh = false; rig.V.Clear(); LocalDefaults(); BuildRadio(); }
            LoadLink(); UpdateSessUi(); UpdateIc(); Relayout(); lastVer = -1; UpdateConnColor();
            if (handoverTo == s) { handoverTo = null; wantConn = s; HandoverLater(s, 11, 350); }
        }
        // connexion du poste jumeau : le port COM vient d'être libéré, Windows peut le garder un instant ; en cas d'échec on réessaie (4 fois, toutes les 0,7 s)
        void HandoverLater(Sess s, int tries, int ms) { System.Windows.Forms.Timer rt = new System.Windows.Forms.Timer(); rt.Interval = ms; rt.Tick += delegate { rt.Stop(); rt.Dispose(); HandoverConnect(s, tries); }; rt.Start(); }
        void HandoverConnect(Sess s, int tries)
        {
            if (act != s) return;       // l'utilisateur est reparti ailleurs : wantConn reste, le retour vers le jumeau se reconnecte (Handover)
            if (SessConn(s)) { if (wantConn == s) wantConn = null; return; }
            bool q0 = quiet; quiet = true; try { ToggleConnect(); } finally { quiet = q0; }
            if (SessConn(s)) { if (wantConn == s) wantConn = null; CatLog.Event(s.Def.Key, "poste jumeau connecté"); return; }
            if (tries > 0) { lbStatus.Text = "Poste jumeau : la liaison n'est pas encore libre, nouvel essai… (" + tries + ")"; lbStatus.ForeColor = T.Amber; HandoverLater(s, tries - 1, 700); }
            else { CatLog.Event(s.Def.Key, "connexion du poste jumeau impossible après plusieurs essais"); lbStatus.Text = "Connexion de " + s.Def.Name + " impossible (port COM encore tenu ?) : cliquez sur CONNECTER."; lbStatus.ForeColor = T.Amber; }
        }        void NextSess() { if (sess.Count < 2) return; GoSess(sess[(sess.IndexOf(act) + 1) % sess.Count]); }
        void SetSplit(int mode) { split = sess.Count < 2 ? 0 : mode; UpdateSessUi(); Relayout(); }
        // une coche (☑ actif / ☐ autre) portant le nom de chaque poste ouvert, à droite de « Vue », dans toutes les vues ; un clic active le poste
        void UpdateSessUi()
        {
            if (btnSplitV == null || updSess) return; updSess = true;
            try
            {
                // une coche par poste mémorisé (connecté un jour) ou ouvert ; ☑ = poste actif ; verte = connecté ; clic = ouvrir / activer ; clic droit = retirer
                List<RadioDef> items = new List<RadioDef>();
                foreach (string pk in Pins()) { RadioDef d0 = radios.Find(delegate(RadioDef r) { return r.Key == pk; }); if (d0 != null && !items.Contains(d0)) items.Add(d0); }
                foreach (Sess z in sess) if (!items.Contains(z.Def)) items.Add(z.Def);
                bool multi = sess.Count >= 2 && !HW.Edit; int x = multi ? 336 : 250, ty = 26, lim = 1100; bool wrapped = false; List<Rectangle> row1 = new List<Rectangle>(); int col = 0;   // les deux icônes de scindement restent fixes derrière « Vue » ; les cases des radios suivent sur la même ligne tant que ça tient   // rangée « Vue » ; si les boutons dépassent : retour à la ligne sur la rangée du dessous (aucune ligne ajoutée au bandeau)
                while (ticks.Count < items.Count)
                {
                    Btn b = new Btn();
                    b.Click += delegate { RadioDef d1 = b.Tag as RadioDef; if (b.LastButton != MouseButtons.Right && d1 != null) OpenRadio(d1); };
                    b.RightClick += delegate { RadioDef d2 = b.Tag as RadioDef; if (d2 != null) UnpinTick(d2); };
                    Add(b, x, 26, 150, 24, 9f); ticks.Add(b);
                }
                for (int i = 0; i < ticks.Count; i++)
                {
                    Btn b = ticks[i]; bool show = i < items.Count && !HW.Edit; b.Visible = show; if (!show) { b.Tag = null; continue; }
                    RadioDef d = items[i]; Sess s = sess.Find(delegate(Sess q) { return q.Def == d; }); b.Tag = d;
                    b.Text = (s != null && s == act ? "\u2611  " : "\u2610  ") + CmdServer.ModelName(d); b.Checked = s != null && s == act; b.Accent = T.Amber;
                    b.Fill = s == null || (s.Rig.Link == null && !(s.Def.Key == "ic7760" && ic != null && ic.IsConnected)) ? Color.Empty
                        : (s == act ? Color.FromArgb(T.Green.R * 45 / 100, T.Green.G * 88 / 100, T.Green.B * 52 / 100)          // poste sélectionné : vert LUMINEUX
                                    : Color.FromArgb(T.Green.R * 20 / 100, T.Green.G * 38 / 100, T.Green.B * 24 / 100));          // autre poste connecté : vert SOMBRE ; ☑ et bord ambre = poste actif
                    tip.SetToolTip(b, "Clic : ouvrir ce poste (ses réglages de liaison sont rappelés)\nClic droit : retirer ce bouton");
                    int w; using (Graphics g = CreateGraphics()) w = (int)(g.MeasureString(b.Text, Font).Width * 96f / T.Dpi) + 34; w = Math.Max(110, w);
                    if (!wrapped && x + w > lim) { wrapped = true; ty = 51; col = 0; }
                    // rangée du dessous : chaque case se place pile sous celle de la rangée du dessus (mêmes colonnes, mêmes largeurs)
                    if (wrapped && col < row1.Count) { hdr[b] = new Rectangle(row1[col].X, ty, row1[col].Width, 24); x = row1[col].Right + 6; col++; }
                    else { if (wrapped && col == row1.Count && row1.Count > 0) x = row1[row1.Count - 1].Right + 6; hdr[b] = new Rectangle(x, ty, w, 24); x += w + 6; if (wrapped) col++; else row1.Add(hdr[b]); }
                    b.Invalidate();
                }
                btnSplitV.Visible = btnSplitH.Visible = multi;
                if (multi) { hdr[btnSplitV] = new Rectangle(246, 25, 36, 26); hdr[btnSplitH] = new Rectangle(288, 25, 36, 26); btnSplitV.Checked = split == 1; btnSplitH.Checked = split == 2; btnSplitV.Invalidate(); btnSplitH.Invalidate(); }
                int ex = x; hdr[btnAdd] = new Rectangle(ex, 25, 90, 26); ex += 96; hdr[btnOk] = new Rectangle(ex, 25, 90, 26); ex += 96; hdr[btnUndo] = new Rectangle(ex, 25, 130, 26); ex += 136; hdr[btnRedo] = new Rectangle(ex, 25, 120, 26); ex += 126; hdr[btnReset] = new Rectangle(ex, 25, 80, 26); ex += 86; hdr[btnAlign] = new Rectangle(ex, 25, 80, 26); ex += 86; hdr[btnSMeter] = new Rectangle(ex, 25, 80, 26); ex += 86; hdr[btnRot] = new Rectangle(ex, 25, 110, 26); ex += 116; hdr[btnEditHelp] = new Rectangle(ex, 25, 70, 26); ex += 76;
                Relayout();
            }
            finally { updSess = false; }
        }
        // change de poste actif (en vue config : propose d'abord d'enregistrer, puis repart de zéro)
        void GoSess(Sess s)
        {
            if (s == act || !sess.Contains(s)) return; if (!Settle()) return; bool ed = HW.Edit; if (ed) cur.SaveCat(); SaveLink();
            Activate(s); if (ed) { undo.Clear(); redo.Clear(); baseSnap = lastSnap = Snap(); ViewButtons(); AutoSplitAll(); }
        }
        // réglages de liaison propres à chaque poste (anciennes clés globales en repli)
        void LoadLink()
        {
            string k = cur.Key, lk = "link." + k + "."; bool ol = loading; loading = true;
            int i = Cfg.GetInt(lk + "iface", Cfg.GetInt("iface", cur.Tci ? 3 : 0)); if (Cfg.GetInt("ifacev", 1) < 2) { i = i == 3 ? 2 : (i == 2 ? 0 : i); Cfg.SetInt("ifacev", 2); }
            RefillIface(); if (i < 0 || i >= IfaceAll.Length) i = 0; IfaceSet(i); UpdateIface();
            SetPort(Cfg.Get(lk + "port", Cfg.Get(lk + "iface", null) != null ? "" : Cfg.Get("port", "")));   // le port COM du poste reste celui mémorisé, même s'il est absent (poste éteint)
            cbBaud.Text = Cfg.Get("baud." + k, cur.DefBaud.ToString()); cbStop.SelectedIndex = Math.Max(0, Math.Min(1, Cfg.GetInt("stop." + k, cur.Stop2 ? 1 : 0)));
            chkRts.Checked = Cfg.GetBool(lk + "rts", Cfg.GetBool("rts", true)); chkDtr.Checked = Cfg.GetBool(lk + "dtr", Cfg.GetBool("dtr", false)); tbHost.Text = Cfg.Get(lk + "host", Cfg.Get("host", "127.0.0.1"));
            tbPort.Text = Cfg.Get(lk + "tcpport", Cfg.Get("tcpport." + (i == 3 ? "3" : "1"), i == 3 ? "40001" : "4533"));
            FixIface(); UpdateCiv(); loading = ol;
            btnShare.Checked = ShareOpts.IsOn(k); btnShare.Invalidate(); btnConnect.Badge = Cfg.GetBool("auto." + k, false) ? "AUTO" : null; btnConnect.Checked = rig.Link != null; btnConnect.Text = rig.Link != null ? "DÉCONNECTER" : "CONNECTER"; btnConnect.Invalidate();
        }
        // lancement : les postes marqués « connexion automatique » (clic droit sur CONNECTER) se connectent, chacun avec sa liaison
        void AutoConnect()
        {
            List<RadioDef> list = radios.FindAll(delegate(RadioDef r) { return r.Key != "ic7760" && Cfg.GetBool("auto." + r.Key, false); });
            if (list.Count == 0) return; Sess keep = act; autoRun = true;
            foreach (RadioDef r in list)
            {
                Sess s = sess.Find(delegate(Sess x) { return x.Def == r; }) ?? NewSess(r); Activate(s);
                if (rig.Link == null) { quiet = true; try { ToggleConnect(); } finally { quiet = false; } }
            }
            autoRun = false;
            if (!list.Contains(keep.Def))
            {   // le poste mémorisé n'est pas en connexion automatique : on affiche le poste connecté (de préférence son jumeau classique / Portable)
                Sess alt = null; foreach (Sess z in sess) if (z.Rig.Link != null && list.Contains(z.Def)) { if (alt == null || Radios.Twins(z.Def.Key, keep.Def.Key)) alt = z; }
                if (alt != null && keep.Rig.Link == null) keep = alt;
            }
            Activate(keep);
        }
        // bouton CONNECTER / DÉCONNECTER : fond VERT quand le poste répond, ROUGE quand la connexion est absente ou perdue (couleurs réglables dans Paramètres)
        void UpdateConnColor()
        {
            if (btnConnect == null || rig == null || IcShown) return; Color fc = rig.Connected ? T.ConnOk : T.ConnKo;
            if (btnConnect.Fill != fc) { btnConnect.Fill = fc; btnConnect.Invalidate(); }
        }
        void Warn(string text, string caption) { if (quiet) { lbStatus.Text = caption + " : " + text; lbStatus.ForeColor = T.Amber; } else MessageBox.Show(this, text, caption); }
        void Warn(string text, string caption, MessageBoxButtons b, MessageBoxIcon ic0) { if (quiet) { lbStatus.Text = caption + " : " + text; lbStatus.ForeColor = T.Amber; } else MessageBox.Show(this, text, caption, b, ic0); }

        void LocalDefaults() { foreach (Ctl c in cur.C) if (c.Local && c.K == Kind.Choice) { string d = Cfg.Get("local." + c.Id, ""); rig.V[c.Id] = d.Length > 0 ? d : (c.ItemList.Length > 2 ? c.ItemList[2].Code : (c.ItemList.Length > 0 ? c.ItemList[0].Code : "")); } }

        // ============================================================ IC-7760 : interface complète reprise d'IC7760Link (cascade, vumètres, export/import, options)
        void UpdateIc()
        {
            bool want = cur != null && cur.Key == "ic7760";
            if (!want)
            {
                if (ic != null) { if (ic.IsConnected) ic.Visible = false; else IcClose(); }      // connecté : l'IC-7760 reste actif en arrière-plan (serveur IP, partage, téléphone, ampli) ; sinon on le ferme
                UpdateIface(); ApplyAppLock(); Text = "HamRadioLink " + Version + " @F5PBG 2026 - " + cur.Name; Relayout(); return;
            }
            if (rig.Link != null) { rig.Disconnect(); btnConnect.Checked = false; btnConnect.Text = "CONNECTER"; }
            // le bandeau commun (Radio, Vue, postes ouverts...) reste affiché ; la fenêtre de l'IC-7760 occupe la zone de la face, dessous, un peu plus petite
            if (ic == null)
            {
                IC7760.Cfg.Load();
                ic = new IC7760.MainForm(); ic.Taken = ((INavFace)this).NavTaken; ic.AfMenuHook = delegate(ContextMenuStrip mm) { if (act != null) RxAudio.AddItems(mm, act.Rig); }; ic.EditEnded += delegate { loading = true; cbView.SelectedIndex = 0; loading = false; IcView(false); }; ic.EditChanged += IcButtons; ic.TopLevel = false; ic.FormBorderStyle = FormBorderStyle.None; stage.Controls.Add(ic); ic.Show();
            }
            UpdateIface(); ApplyAppLock(); Text = "HamRadioLink " + Version + " @F5PBG 2026 - " + cur.Name; Relayout();
        }
        // ============================================================ face avant
        void BuildRadio()
        {
            foreach (HW w in widgets) { tip.SetToolTip(w, null); act.Pane.Controls.Remove(w); w.Dispose(); }
            widgets.Clear(); act.Pane.SuspendLayout();
            foreach (Ctl c in cur.C) if (c.K == Kind.Frame && !c.Removed && !c.Ghost) AddWidget(c);
            foreach (Ctl c in cur.C) if (c.K != Kind.Frame && !c.Removed && !c.Ghost) AddWidget(c);
            BigMeterCfg.Changed -= ApplyBigMeter; BigMeterCfg.Changed += ApplyBigMeter; ApplyBigMeter();
            foreach (HW w in widgets) if (w.Def.K == Kind.Frame) w.SendToBack(); foreach (HW w in widgets) if (w.Def.Id == "ft8") w.BringToFront(); ApplyZ();   // « FT8/FT4... » occupe la case libre de la grille des modes
            act.Pane.ResumeLayout(false); UpdateTips(); Text = "HamRadioLink " + Version + " @F5PBG 2026 - " + cur.Name;
        }
        // grand S-mètre à aiguille : quand il est affiché, il remplace les vumètres à barres qu'il recouvre (même chose en vue config)
        void ApplyBigMeter()
        {
            List<HW> bigs = new List<HW>(); foreach (HW w in widgets) if (w.Def.Id == "bigmeter" || w.Def.Id == "bigmeter2") bigs.Add(w); bool on = bigs.Count > 0 && BigMeterCfg.On(cur);   // même état en vue config qu'en vue normale : l'un ou l'autre, jamais les deux
            foreach (HW w in widgets)
            {
                if (bigs.Contains(w)) { w.Visible = on; continue; }
                if (w.Def.K != Kind.Meter) continue;
                foreach (HW big in bigs) { int cx = w.Def.X + w.Def.W / 2, cy = w.Def.Y + w.Def.H / 2; if (cx >= big.Def.X && cx <= big.Def.X + big.Def.W && cy >= big.Def.Y && cy <= big.Def.Y + big.Def.H) { w.Visible = !on; break; } }   // remplace les vumètres qu'il recouvre ; les autres restent en barres
            }
        }
        // « S-mètre » (vue config) : ajoute le grand S-mètre à aiguille au poste actif
        void AddBigMeter()
        {
            if (cur.Find("bigmeter") != null) { BigMeterCfg.Toggle(cur); lbStatus.Text = BigMeterCfg.On(cur) ? "S-mètre à aiguille affiché (les vumètres qu'il recouvre sont masqués) : vous pouvez le déplacer. Cliquez de nouveau sur « S-mètre » pour revenir aux barres." : "Barres affichées : cliquez sur « S-mètre » pour afficher le S-mètre à aiguille et le déplacer."; return; }
            Ctl c = new Ctl(); c.K = Kind.Gauge; c.Id = "bigmeter"; c.Label = c.DLabel = "S-MÈTRE"; c.Local = true; c.X = c.DX = 30; c.Y = c.DY = HW.HeaderH + 10; c.W = c.DW = 480; c.H = c.DH = 148;
            c.DSet = c.DRead = c.DParse = c.DItems = ""; c.DOnVal = "1"; c.DOffVal = "0"; c.Tip = "Grand S-mètre à aiguille : clic droit sur un vumètre pour l'afficher à la place des vumètres qu'il recouvre ; clic gauche = fonction suivante (PO / SWR / ALC...).";
            cur.AddCtl(c); AddWidget(c); Staged(); Cfg.SetBool("bigmeter." + cur.Key, true); foreach (HW w in widgets) if (w.Def == c) { w.BringToFront(); break; } ApplyBigMeter();
            lbStatus.Text = "S-mètre à aiguille ajouté : déplacez-le et dimensionnez-le sur les vumètres à remplacer, puis « Valider ».";
        }
        // « Ajouter » > S-mètre à aiguille du FT-2000 : le crée s'il n'existe pas (puis se pose à la souris), sinon le réaffiche et le sélectionne
        void AddBigMeterPlaced(string fns)
        {
            bool existed = cur.Find("bigmeter") != null; if (existed) cur.Find("bigmeter").Fns = fns;
            if (existed)
            {
                if (!BigMeterCfg.On(cur)) BigMeterCfg.Toggle(cur); Ctl b = cur.Find("bigmeter"); HW.Selected = b; foreach (HW x in widgets) x.Invalidate();
                lbStatus.Text = "Le S-mètre à aiguille est déjà sur la face (il remplace maintenant les vu-mètres à barres qu'il recouvre) : il est sélectionné, déplacez-le ou redimensionnez-le à la souris."; return;
            }
            AddBigMeter(); HW bw = widgets.Find(delegate(HW q) { return q.Def.Id == "bigmeter"; }); if (bw != null) { bw.Def.Fns = fns; StartPlace(bw); }
        }
        // double du grand S-mètre à aiguille : indépendant, suit le récepteur principal ou le second (SUB)
        void AddBigCopy(bool sub, string fns)
        {
            Ctl c = new Ctl(); c.Fns = sub ? "" : fns; c.K = Kind.Gauge; c.Custom = true; c.Id = cur.NewId(); c.Fn = sub ? "sub" : "big"; c.Label = sub ? "S-MÈTRE SUB" : "S-MÈTRE 2"; c.W = 480; c.H = 148; c.X = 30; c.Y = HW.HeaderH + 10;
            c.DSet = c.Set; c.DRead = c.Read; c.DParse = c.Parse; c.DItems = c.Items; c.DOnVal = c.OnVal; c.DOffVal = c.OffVal; c.DMin = c.Min; c.DMax = c.Max; c.DLabel = c.Label; c.DX = c.X; c.DY = c.Y; c.DW = c.W; c.DH = c.H;
            cur.AddCtl(c); AddWidget(c); HW nw = widgets.Find(delegate(HW q) { return q.Def == c; }); if (nw == null) { Staged(); return; } nw.BringToFront(); StartPlace(nw);
        }
        void AddWidget(Ctl c)
        {
            Sess owner = act; HW w = Make.For(c); w.Enabled = !AppLocked; w.Rig = rig; w.Scale = owner.Scale; w.LoadLock(); w.RequestEdit += EditCmd; w.RowDown = RowTouched; w.FrameStart = FrameGrab; w.FrameDelta = FrameMove; w.Changed += delegate(HW x) { if (Snap() != lastSnap) Staged(); ShowSelInfo(); };
            w.Touched += delegate { if (act != owner) GoSess(owner); };      // toucher l'élément d'un poste visible le rend actif
            owner.Pane.Controls.Add(w); widgets.Add(w); w.ApplyBounds(); if (c.Hidden) w.Visible = HW.Edit;
        }
        string TipFor(Ctl c)
        {
            if (!HW.Edit) return string.IsNullOrEmpty(c.Tip) ? null : c.Label + "\n" + c.Tip;
            StringBuilder sb = new StringBuilder(c.Label + "  [" + c.Id + "]");
            if (c.HasCat) { if (c.Set.Length > 0) sb.Append("\nSET : " + c.Set); if (c.Read.Length > 0) sb.Append("\nREAD : " + c.Read); if (c.Dirty) sb.Append("\n(modifié — clic droit puis Défaut pour revenir à l'origine)"); }
            sb.Append("\nClic droit : modifier la commande"); return sb.ToString();
        }
        void UpdateTips() { foreach (HW w in widgets) tip.SetToolTip(w, w.Def.K == Kind.Frame ? null : TipFor(w.Def)); }
        void EditCmd(HW w)
        {
            if (w.Def.K == Kind.Frame && false) return;
            using (CmdEditor ed = new CmdEditor(w.Def, rig, cur))
            {
                ed.ShowDialog(this);
                if (ed.Deleted) { DeleteCtl(w); return; }
                if (ed.Split) { SplitRow(w); return; }
                if (ed.KindChanged) { cur.SaveCat(); BuildRadio(); rig.V.Clear(); LocalDefaults(); rig.Version++; Staged(); return; }
                if (ed.Resized) { w.ApplyBounds(); w.Invalidate(); Staged(); }
                if (ed.Changed) { cur.SaveCat(); w.Invalidate(); UpdateTips(); rig.V.Clear(); LocalDefaults(); rig.Version++; if (Snap() != lastSnap) Staged(); }
            }
        }
        // Vue config : toutes les rangées de cases (bandes, modes…) sont éclatées d'office, chaque case étant un élément à part (même place, même dessin). Valider l'enregistre ; sortir sans rien changer le défait.
        string autoPre, autoPost;
        void AutoSplitAll()
        {
            autoPre = autoPost = null; string pre = Snap(); int n = 0;
            foreach (HW w in new List<HW>(widgets))
            {
                HRow hr = w as HRow; if (hr == null || w.Def.Removed || w.Def.Share.Length > 0 || !RowSplit.Can(w.Def)) continue;
                List<Ctl> cs = RowSplit.Build(cur, hr, hr.Scale > 0 ? hr.Scale : 1f); if (cs.Count == 0) continue;
                foreach (Ctl c in cs)
                {
                    c.Id = cur.NewId(); c.DSet = c.Set; c.DRead = c.Read; c.DParse = c.Parse; c.DItems = c.Items; c.DOnVal = c.OnVal; c.DOffVal = c.OffVal; c.DMin = c.Min; c.DMax = c.Max; c.DLabel = c.Label; c.DX = c.X; c.DY = c.Y; c.DW = c.W; c.DH = c.H; cur.AddCtl(c);
                }
                if (w.Def.Custom) cur.RemoveCtl(w.Def); else w.Def.Removed = true; n++;
            }
            if (n == 0) return;
            BuildRadio(); rig.Version++; autoPre = pre; autoPost = Snap(); baseSnap = pre; lastSnap = autoPost; ViewButtons();
        }
        // une zone déplacée à la souris emporte tous les éléments qu'elle contient (leur centre est dans la zone) ; Alt enfoncé = la zone seule
        List<Ctl> fmIn = new List<Ctl>(); Dictionary<Ctl, int[]> fmOrig = new Dictionary<Ctl, int[]>();
        void FrameGrab(HW fw)
        {
            fmIn.Clear(); fmOrig.Clear(); Ctl f = fw.Def;
            foreach (Ctl c in cur.C) { if (c == f || c.Removed) continue; int cx = c.X + c.W / 2, cy = c.Y + c.H / 2; if (cx >= f.X && cx < f.X + f.W && cy >= f.Y && cy < f.Y + f.H && !(c.K == Kind.Frame && c.W * c.H >= f.W * f.H)) { fmIn.Add(c); fmOrig[c] = new int[] { c.X, c.Y }; } }
        }
        void FrameMove(HW fw, int dx, int dy)
        {
            if (fmIn.Count == 0) return; foreach (Ctl c in fmIn) { int[] o = fmOrig[c]; c.X = o[0] + dx; c.Y = o[1] + dy; }
            foreach (HW w in widgets) if (w != fw && fmOrig.ContainsKey(w.Def)) w.ApplyBounds();
        }
        // ---- vue config : touche Suppr = supprime l'élément sélectionné (avec avertissement) ; un élément d'origine est seulement retiré de la face (Réinit ou Retour arrière le rend)
        void DeleteSelected()
        {
            if ((gMode == 4 || gMode == 2) && gSel.Count > 0) { GroupDelete(); return; }
            HW sel = null; foreach (HW w in widgets) if (w.Def == HW.Selected) { sel = w; break; }
            if (sel == null) return;
            string kind = sel.Def.K == Kind.Frame ? "la zone" : "l'élément";
            if (MessageBox.Show(this, "Supprimer " + kind + " « " + sel.Def.Label + " » ?\n\n« Retour arrière » peut l'annuler tant que vous n'avez pas cliqué sur « Valider ».", "Supprimer", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            DeleteCtl(sel);
        }
        void DeleteCtl(HW w)
        {
            if (w.Def.Custom) cur.RemoveCtl(w.Def); else w.Def.Removed = true;
            if (HW.Selected == w.Def) HW.Selected = null;
            tip.SetToolTip(w, null); act.Pane.Controls.Remove(w); widgets.Remove(w); w.Dispose(); Staged(); rig.Version++;
        }
        // « Éclater » : une rangée de cases (bandes, modes…) devient autant de cases indépendantes, chacune avec sa position, sa taille et sa commande
        Ctl SplitRow(HW w, int pick)
        {
            HRow hr = w as HRow; Ctl r = w.Def;
            if (hr == null || !RowSplit.Can(r)) { MessageBox.Show(this, "Cette zone ne peut pas être éclatée en cases séparées.", "Éclater"); return null; }
            List<Ctl> cs = RowSplit.Build(cur, hr, hr.Scale > 0 ? hr.Scale : (act.Scale > 0 ? act.Scale : 1f));
            if (cs.Count == 0) { MessageBox.Show(this, "Cette zone ne peut pas être éclatée en cases séparées.", "Éclater"); return null; }
            foreach (Ctl c in cs)
            {
                c.Id = cur.NewId();
                c.DSet = c.Set; c.DRead = c.Read; c.DParse = c.Parse; c.DItems = c.Items; c.DOnVal = c.OnVal; c.DOffVal = c.OffVal; c.DMin = c.Min; c.DMax = c.Max; c.DLabel = c.Label; c.DX = c.X; c.DY = c.Y; c.DW = c.W; c.DH = c.H;
                cur.AddCtl(c);
            }
            DeleteCtl(w); BuildRadio(); rig.V.Clear(); LocalDefaults(); rig.Version++;
            lbStatus.Text = "Zone éclatée en " + cs.Count + " cases indépendantes : chacune se sélectionne, se déplace, se supprime (Suppr) et se règle (clic droit). « Retour arrière » annule.";
            return pick >= 0 && pick < cs.Count ? cs[pick] : null;
        }
        void SplitRow(HW w) { SplitRow(w, -1); }
        // clic sur une rangée de cases en vue config : elle s'éclate (même dessin, même place) et la case touchée est sélectionnée, prête à être déplacée
        bool RowTouched(HW w, Point p)
        {
            HRow hr = w as HRow; if (hr == null || !RowSplit.Can(w.Def) || placing != null || alStage != 0) return false;
            Ctl nc = SplitRow(w, hr.CellIndexAt(p)); if (nc == null) return true;
            HW.Selected = nc; foreach (HW x in widgets) { if (x.Def == nc) x.StartDrag(); x.Invalidate(); }
            return true;
        }        // ---- vue config : sélection d'un groupe en « tirant » à la souris (bouton gauche maintenu, dans le vide ou à l'intérieur d'une zone), puis menu : déplacer, copier, supprimer, aligner
        int gMode; Point gP0; Rectangle gFrame, gZone; GroupFilter gFilter; List<Ctl> gSel = new List<Ctl>(); Dictionary<Ctl, int[]> gOrig = new Dictionary<Ctl, int[]>(); bool gCopies; ContextMenuStrip gMenu;
        class GroupFilter : IMessageFilter
        {
            readonly MainForm f; public GroupFilter(MainForm form) { f = form; }
            public bool PreFilterMessage(ref Message m)
            {
                if (!HW.Edit || Form.ActiveForm != f) return false;
                if (f.gMode == 4)      // groupe sélectionné : le tirer par l'un de ses éléments le déplace en entier ; clic droit = menu ; clic ailleurs = désélection
                {
                    if (f.alStage != 0 || f.placing != null) return false;
                    if (m.Msg == 0x100 && (int)m.WParam == 27) { f.GroupCancel(); return true; }
                    if (m.Msg == 0x201 || m.Msg == 0x204)
                    {
                        HW hw = Control.FromHandle(m.HWnd) as HW;
                        if (hw != null && f.gSel.Contains(hw.Def)) { if (m.Msg == 0x201) f.GroupGrab(); else f.GroupMenu(); return true; }
                        if (m.Msg == 0x201) f.GroupClear(); else return false;
                    }
                    else return false;
                }
                if (f.gMode == 0)
                {
                    if (m.Msg != 0x201 || f.alStage != 0 || f.placing != null) return false;
                    Control c = Control.FromHandle(m.HWnd); if (!f.GroupStartOk(c)) return false;
                    f.GroupDown(); return true;
                }
                switch (m.Msg)
                {
                    case 0x200: if (f.gMode == 1) f.GroupFrame(true); else if (f.gMode == 3 || f.gMode == 5) f.GroupMove(); return false;
                    case 0x201: if (f.gMode == 3) { f.GroupDrop(true); return true; } return f.gMode == 1;
                    case 0x202: if (f.gMode == 5) { f.GroupRelease(); return true; } if (f.gMode == 1) { f.GroupUp(); } return f.gMode != 0 && f.gMode != 2 && f.gMode != 4;
                    case 0x204: if (f.gMode == 1 || f.gMode == 3 || f.gMode == 5) { f.GroupCancel(); return true; } return false;
                    case 0x100: if ((int)m.WParam == 27 && (f.gMode == 1 || f.gMode == 3 || f.gMode == 5)) { f.GroupCancel(); return true; } return false;
                }
                return false;
            }
        }
        // le vide du plan, ou l'intérieur d'une zone (la zone se déplace en la saisissant par son titre ou son bord)
        bool GroupStartOk(Control c)
        {
            if (c == null) return false; if (c == act.Pane) return true;
            HFrame fr = c as HFrame; if (fr == null || fr.Parent != act.Pane) return false;
            Point p = fr.PointToClient(Control.MousePosition); float s = fr.Scale > 0 ? fr.Scale : 1f;
            return p.X > 10 * s && p.X < fr.Width - 10 * s && p.Y > 26 * s && p.Y < fr.Height - 16 * s;
        }
        void GroupInstall(bool on)
        {
            if (on && gFilter == null) { gFilter = new GroupFilter(this); Application.AddMessageFilter(gFilter); }
            if (!on) { if (gMode != 0) GroupCancel(); if (gFilter != null) { Application.RemoveMessageFilter(gFilter); gFilter = null; } }
        }
        void GroupFrame(bool show) { if (!gFrame.IsEmpty) ControlPaint.DrawReversibleFrame(gFrame, Color.White, FrameStyle.Dashed); gFrame = Rectangle.Empty; if (show) { gFrame = ScreenRect(gP0, Control.MousePosition); ControlPaint.DrawReversibleFrame(gFrame, Color.White, FrameStyle.Dashed); } }
        void GroupDown() { gP0 = Control.MousePosition; gMode = 1; HW.Selected = null; foreach (HW w in widgets) w.Invalidate(); Cursor = Cursors.Cross; }
        void GroupUp()
        {
            Point p1 = Control.MousePosition; GroupFrame(false); Cursor = Cursors.Default; gMode = 0;
            if (Math.Abs(p1.X - gP0.X) < 5 && Math.Abs(p1.Y - gP0.Y) < 5) return;      // simple clic : rien n'est sélectionné
            Point a = ToDesign(gP0), b = ToDesign(p1); gZone = new Rectangle(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));
            gSel = new List<Ctl>(); foreach (Ctl c in cur.C) if (!c.Removed && !c.Hidden && c.TailOf == null && (c.K == Kind.Frame ? gZone.Contains(new Rectangle(c.X, c.Y, c.W, c.H)) : gZone.Contains(c.X + c.W / 2, c.Y + c.H / 2))) gSel.Add(c);
            if (gSel.Count == 0) { lbStatus.Text = "Aucun élément dans la zone tracée."; return; }
            HW.AlignSet = new HashSet<Ctl>(gSel); foreach (HW w in widgets) w.Invalidate(); GroupMenu();
        }
        void GroupGrab() { gOrig.Clear(); foreach (Ctl c in gSel) gOrig[c] = new int[] { c.X, c.Y }; gP0 = Control.MousePosition; gMode = 5; }
        void GroupRelease() { gMode = 4; Staged(); lbStatus.Text = gSel.Count + " élément(s) déplacés avec le groupe. « Retour arrière » pour annuler. Le groupe reste sélectionné : tirez-le encore, clic droit = menu, Échap = désélectionner."; }
        void GroupClear() { gMode = 0; gSel = new List<Ctl>(); gCopies = false; GroupClearUi(); if (gMenu != null) { try { gMenu.Dispose(); } catch { } gMenu = null; } }
        void GroupMenu()
        {
            gMode = 2; if (gMenu != null) { try { gMenu.Dispose(); } catch { } }
            gMenu = new ContextMenuStrip(); gMenu.ShowImageMargin = false;
            ToolStripLabel hd = new ToolStripLabel(gSel.Count + " élément(s) sélectionné(s) :"); hd.ForeColor = Color.DimGray; gMenu.Items.Add(hd);
            gMenu.Items.Add("Déplacer le groupe", null, delegate { GroupBeginMove(false); });
            gMenu.Items.Add("Copier le groupe (puis le poser)", null, delegate { GroupBeginMove(true); });
            gMenu.Items.Add("Mettre au premier plan", null, delegate { ZOrder(new List<Ctl>(gSel), true); });
            gMenu.Items.Add("Mettre à l'arrière-plan", null, delegate { ZOrder(new List<Ctl>(gSel), false); });
            gMenu.Items.Add("Supprimer le groupe", null, delegate { GroupDelete(); });
            gMenu.Items.Add("Aligner sur un élément de référence…", null, delegate { GroupAlign(); });
            gMenu.Items.Add(new ToolStripSeparator()); gMenu.Items.Add("Annuler", null, delegate { GroupCancel(); });
            gMenu.Closed += delegate { BeginInvoke(new Action(delegate { if (gMode == 2) { gMode = 4; lbStatus.Text = gSel.Count + " élément(s) sélectionné(s) : tirez l'un d'eux pour déplacer tout le groupe, clic droit = menu, Échap = désélectionner."; } })); };
            gMenu.Show(Control.MousePosition);
            lbStatus.Text = gSel.Count + " élément(s) sélectionné(s) (entourés en bleu) : choisissez une action dans le menu.";
        }
        void GroupClearUi() { GroupFrame(false); HW.AlignSet = null; Cursor = Cursors.Default; foreach (HW w in widgets) w.Invalidate(); }
        void GroupCancel()
        {
            if (gMode == 3 || gMode == 5) { if (gCopies) { foreach (Ctl c in gSel) { HW w = widgets.Find(delegate(HW q) { return q.Def == c; }); cur.RemoveCtl(c); if (w != null) { tip.SetToolTip(w, null); act.Pane.Controls.Remove(w); widgets.Remove(w); w.Dispose(); } } } else { foreach (Ctl c in gSel) { int[] o; if (gOrig.TryGetValue(c, out o)) { c.X = o[0]; c.Y = o[1]; } } foreach (HW w in widgets) w.ApplyBounds(); } }
            gMode = 0; gSel = new List<Ctl>(); gCopies = false; GroupClearUi(); if (gMenu != null) { try { gMenu.Dispose(); } catch { } gMenu = null; }
            lbStatus.Text = "Sélection de groupe annulée.";
        }
        void GroupDelete()
        {
            int n = gSel.Count; List<Ctl> l = new List<Ctl>(gSel); gMode = 0; GroupClearUi();
            if (MessageBox.Show(this, "Supprimer ces " + n + " éléments ?\n\n« Retour arrière » peut l'annuler tant que vous n'avez pas cliqué sur « Valider ».", "Supprimer le groupe", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) { gSel = new List<Ctl>(); return; }
            foreach (Ctl c in l) { HW w = widgets.Find(delegate(HW q) { return q.Def == c; }); if (c.Custom) cur.RemoveCtl(c); else c.Removed = true; if (w != null) { tip.SetToolTip(w, null); act.Pane.Controls.Remove(w); widgets.Remove(w); w.Dispose(); } }
            HW.Selected = null; gSel = new List<Ctl>(); Staged(); rig.Version++; lbStatus.Text = n + " éléments supprimés. « Retour arrière » pour annuler, « Valider » pour enregistrer.";
        }
        void GroupAlign()
        {
            gMode = 0; List<Ctl> l = Align.InZone(cur, gZone); gSel = new List<Ctl>(); GroupClearUi();
            if (l.Count < 2) { lbStatus.Text = "Aligner : il faut au moins deux éléments dans la zone."; return; }
            alZone = gZone; HW.AlignSet = new HashSet<Ctl>(l); foreach (HW w in widgets) w.Invalidate(); alStage = 2; alFilter = new AlignFilter(this); Application.AddMessageFilter(alFilter);
            lbStatus.Text = "Aligner : " + l.Count + " éléments (entourés en bleu). Cliquez sur celui qui est bien placé : il ne bougera pas, les autres s'alignent sur lui. Échap pour annuler.";
        }
        // ---- vue config : Ctrl+Z retour arrière, Ctrl+Y retour avant, Ctrl+C copier, Ctrl+X couper, Ctrl+V coller (la copie suit la souris, un clic la pose)
        // plans : premier plan / arrière-plan d'un élément ou d'un groupe (Ctrl+PageHaut / Ctrl+PageBas) ; les zones restent derrière les éléments
        // information sur la sélection, flèches, tout sélectionner
        void ShowSelInfo()
        {
            if (!HW.Edit || HW.Selected == null || gMode == 2 || gMode == 4) return; Ctl c = HW.Selected;
            lbStatus.Text = "Sélection : « " + c.Label + " » — x " + c.X + ", y " + c.Y + ", " + c.W + " × " + c.H + ". Flèches = déplacer d'une unité (Maj = 10), Suppr, Ctrl+C / X / V, double clic ou clic droit = régler.";
        }
        long nudgeTick; 
        bool Nudge(int dx, int dy)
        {
            List<Ctl> sel = ZSel(); if (sel.Count == 0) return false;
            int minX = int.MaxValue, minY = int.MaxValue, maxR = int.MinValue, maxB = int.MinValue; foreach (Ctl c in sel) { minX = Math.Min(minX, c.X); minY = Math.Min(minY, c.Y); maxR = Math.Max(maxR, c.X + c.W); maxB = Math.Max(maxB, c.Y + c.H); }
            dx = Math.Max(-minX, Math.Min(1860 - maxR, dx)); dy = Math.Max(HW.HeaderH - minY, Math.Min(980 - maxB, dy)); if (dx == 0 && dy == 0) return true;
            foreach (Ctl c in sel) { c.X += dx; c.Y += dy; } foreach (HW w in widgets) if (sel.Contains(w.Def)) w.ApplyBounds();
            long now = Environment.TickCount; if (undo.Count > 0 && now - nudgeTick < 1200) { lastSnap = Snap(); redo.Clear(); ViewButtons(); } else Staged(); nudgeTick = now;      // une rafale de flèches = un seul pas d'historique
            if (sel.Count == 1) ShowSelInfo(); return true;
        }
        void SelectAllEls()
        {
            if (gMode != 0) GroupClear(); List<Ctl> l = new List<Ctl>(); foreach (Ctl c in cur.C) if (c.K != Kind.Frame && !c.Hidden && !c.Removed && c.TailOf == null) l.Add(c);
            if (l.Count == 0) return; gSel = l; HW.AlignSet = new HashSet<Ctl>(l); foreach (HW w in widgets) w.Invalidate(); gMode = 4; lbStatus.Text = l.Count + " éléments sélectionnés : tirez-en un pour tout déplacer, Suppr, Ctrl+C / X, clic droit = menu, Échap = désélectionner.";
        }
        List<Ctl> ZSel() { return gMode == 4 || gMode == 2 ? new List<Ctl>(gSel) : (HW.Selected != null ? new List<Ctl> { HW.Selected } : new List<Ctl>()); }
        void ZOrder(List<Ctl> sel, bool front)
        {
            if (sel.Count == 0) { lbStatus.Text = "Rien de sélectionné : cliquez sur un élément ou tracez une zone."; return; }
            foreach (bool frames in new bool[] { false, true })
            {
                List<Ctl> g = sel.FindAll(delegate(Ctl c) { return (c.K == Kind.Frame) == frames; }); if (g.Count == 0) continue;
                int mx = int.MinValue, mn = int.MaxValue; foreach (Ctl c in cur.C) if ((c.K == Kind.Frame) == frames) { mx = Math.Max(mx, c.Z); mn = Math.Min(mn, c.Z); }
                List<Ctl> srt = new List<Ctl>(g); srt.Sort(delegate(Ctl a, Ctl b) { int r = a.Z.CompareTo(b.Z); return r != 0 ? r : cur.C.IndexOf(b).CompareTo(cur.C.IndexOf(a)); });
                int b0 = front ? Math.Max(0, mx) + 1 : Math.Min(0, mn) - srt.Count; for (int i = 0; i < srt.Count; i++) srt[i].Z = b0 + i;
            }
            ApplyZ(); Staged(); lbStatus.Text = sel.Count + " élément(s) mis " + (front ? "au premier plan" : "à l'arrière-plan") + ". « Retour arrière » pour annuler.";
        }
        // ordre d'empilement complet quand au moins un élément a un plan réglé (sinon l'ordre d'origine est conservé)
        void ApplyZ()
        {
            bool any = false; foreach (HW w in widgets) if (w.Def.Z != 0) { any = true; break; } if (!any) return;
            List<HW> el = new List<HW>(), fr = new List<HW>(); for (int i = 0; i < widgets.Count; i++) (widgets[i].Def.K == Kind.Frame ? fr : el).Add(widgets[i]);
            Comparison<HW> cmp = delegate(HW a, HW b) { int r = a.Def.Z.CompareTo(b.Def.Z); return r != 0 ? r : widgets.IndexOf(b).CompareTo(widgets.IndexOf(a)); };
            el.Sort(cmp); foreach (HW w in el) w.BringToFront();
            fr.Sort(delegate(HW a, HW b) { int r = b.Def.Z.CompareTo(a.Def.Z); return r != 0 ? r : widgets.IndexOf(a).CompareTo(widgets.IndexOf(b)); }); foreach (HW w in fr) w.SendToBack();
            foreach (HW w in widgets) { HRow hr = w as HRow; if (hr != null && hr.Def.Tail != null) hr.PlaceTails(); if (w.Def.Id == "ft8") w.BringToFront(); }
        }
        List<Ctl> clip = new List<Ctl>();
        Ctl CloneCtl(Ctl o)
        {
            bool ok = Array.IndexOf(copyKinds, o.K) >= 0 && (o.K == Kind.Frame || o.K == Kind.Text || !o.Local) && o.Tail == null && o.Spans == null && o.TailOf == null && !o.Removed; if (!ok) return null;
            Ctl c = new Ctl(); c.K = o.K; c.Custom = true; c.Label = o.Label; c.Set = o.Set; c.Read = o.Read; c.Parse = o.Parse; c.Items = o.Items; c.OnVal = o.OnVal; c.OffVal = o.OffVal; c.Min = o.Min; c.Max = o.Max; c.Fmt = o.Fmt; c.Step = o.Step; c.Accent = o.Accent; c.TxOnly = o.TxOnly; c.Hint = o.Hint; c.Period = o.Period; c.Row = o.Row; c.Rows = o.Rows; c.FontPct = o.FontPct; c.ColOn = o.ColOn; c.ColOff = o.ColOff; c.Fn = o.Fn; c.Fns = o.Fns; c.Look = o.Look; c.Ref = o.Ref; if (o.K == Kind.Gauge && (o.Id == "bigmeter" || o.Id == "bigmeter2")) c.Fn = o.Id == "bigmeter2" ? "sub" : "big"; if (o.K == Kind.Freq) { c.Share = o.Share.Length > 0 ? o.Share : o.Id; c.Read = ""; c.Parse = ""; } c.Cond = o.Cond; c.Thr = o.Thr; c.Blink = o.Blink; if (c.Share.Length == 0) c.Share = o.Share; c.X = o.X; c.Y = o.Y; c.W = o.W; c.H = o.H;
            return c;
        }
        void ClipCopy(bool cut)
        {
            List<Ctl> src = gMode == 4 || gMode == 2 ? new List<Ctl>(gSel) : (HW.Selected != null ? new List<Ctl> { HW.Selected } : new List<Ctl>());
            List<Ctl> cl = new List<Ctl>(); int skipped = 0; foreach (Ctl o in src) { Ctl c = CloneCtl(o); if (c == null) skipped++; else cl.Add(c); }
            if (cl.Count == 0) { lbStatus.Text = src.Count == 0 ? "Rien de sélectionné : cliquez sur un élément ou tracez une zone." : "Ces éléments (VFO, S-mètre, éléments internes…) ne se copient pas."; return; }
            clip = cl; lbStatus.Text = cl.Count + " élément(s) " + (cut ? "coupés" : "copiés") + (skipped > 0 ? " (" + skipped + " non copiable(s) ignoré(s))" : "") + " : Ctrl+V pour coller.";
            if (!cut) return;
            foreach (Ctl o in src) { if (CloneCtl(o) == null) continue; HW w = widgets.Find(delegate(HW q) { return q.Def == o; }); if (o.Custom) cur.RemoveCtl(o); else o.Removed = true; if (w != null) { tip.SetToolTip(w, null); act.Pane.Controls.Remove(w); widgets.Remove(w); w.Dispose(); } }
            if (gMode != 0) GroupClear(); HW.Selected = null; Staged(); rig.Version++;
        }
        void ClipPaste()
        {
            if (clip.Count == 0) { lbStatus.Text = "Presse-papiers vide : Ctrl+C ou Ctrl+X d'abord."; return; }
            if (gMode != 0) GroupClear();
            List<Ctl> cp = new List<Ctl>();
            foreach (Ctl o in clip)
            {
                Ctl c = CloneCtl(o); if (c == null) continue; c.Removed = false; c.Id = cur.NewId();
                c.DSet = c.Set; c.DRead = c.Read; c.DParse = c.Parse; c.DItems = c.Items; c.DOnVal = c.OnVal; c.DOffVal = c.OffVal; c.DMin = c.Min; c.DMax = c.Max; c.DLabel = c.Label; c.DX = c.X; c.DY = c.Y; c.DW = c.W; c.DH = c.H;
                cur.AddCtl(c); AddWidget(c); cp.Add(c);
            }
            if (cp.Count == 0) return;
            foreach (HW w in widgets) if (cp.Contains(w.Def)) { if (w.Def.K == Kind.Frame) w.SendToBack(); else w.BringToFront(); }
            gSel = cp; gCopies = true; gOrig.Clear(); foreach (Ctl c in gSel) gOrig[c] = new int[] { c.X, c.Y }; HW.AlignSet = new HashSet<Ctl>(gSel); foreach (HW w in widgets) w.Invalidate();
            gP0 = Control.MousePosition; gMode = 3; lbStatus.Text = "Collage : bougez la souris, cliquez pour poser (Échap ou clic droit pour annuler).";
        }
        static readonly Kind[] copyKinds = { Kind.Toggle, Kind.Action, Kind.Choice, Kind.Knob, Kind.Meter, Kind.Led, Kind.Frame, Kind.Text, Kind.Freq, Kind.Gauge };
        void GroupBeginMove(bool copy)
        {
            List<Ctl> l = new List<Ctl>(gSel); gCopies = copy;
            if (copy)
            {
                List<Ctl> cp = new List<Ctl>(); int skipped = 0;
                foreach (Ctl o in l)
                {
                    bool ok = Array.IndexOf(copyKinds, o.K) >= 0 && (o.K == Kind.Frame || o.K == Kind.Text || !o.Local) && o.Tail == null && o.Spans == null;
                    if (!ok) { skipped++; continue; }
                    Ctl c = new Ctl(); c.K = o.K; c.Custom = true; c.Id = cur.NewId(); c.Label = o.Label; c.Set = o.Set; c.Read = o.Read; c.Parse = o.Parse; c.Items = o.Items; c.OnVal = o.OnVal; c.OffVal = o.OffVal; c.Min = o.Min; c.Max = o.Max; c.Fmt = o.Fmt; c.Step = o.Step; c.Accent = o.Accent; c.TxOnly = o.TxOnly; c.Hint = o.Hint; c.Period = o.Period; c.Row = o.Row; c.Rows = o.Rows; c.FontPct = o.FontPct; c.ColOn = o.ColOn; c.ColOff = o.ColOff; c.X = o.X; c.Y = o.Y; c.W = o.W; c.H = o.H;
                    c.DSet = c.Set; c.DRead = c.Read; c.DParse = c.Parse; c.DItems = c.Items; c.DOnVal = c.OnVal; c.DOffVal = c.OffVal; c.DMin = c.Min; c.DMax = c.Max; c.DLabel = c.Label; c.DX = c.X; c.DY = c.Y; c.DW = c.W; c.DH = c.H;
                    cur.AddCtl(c); AddWidget(c); cp.Add(c);
                }
                if (cp.Count == 0) { gMode = 0; gCopies = false; GroupClearUi(); gSel = new List<Ctl>(); lbStatus.Text = "Copie impossible : ces éléments (VFO, S-mètre, éléments internes…) ne se copient pas."; return; }
                foreach (HW w in widgets) if (cp.Contains(w.Def)) { if (w.Def.K == Kind.Frame) { w.SendToBack(); } else w.BringToFront(); }
                gSel = cp; if (skipped > 0) lbStatus.Text = skipped + " élément(s) non copiable(s) ignoré(s). ";
            }
            gOrig.Clear(); foreach (Ctl c in gSel) gOrig[c] = new int[] { c.X, c.Y }; HW.AlignSet = new HashSet<Ctl>(gSel); foreach (HW w in widgets) w.Invalidate();
            gP0 = Control.MousePosition; gMode = 3;
            lbStatus.Text += (copy ? "Copie : " : "Déplacement : ") + "bougez la souris, cliquez pour poser le groupe, Échap ou clic droit pour annuler.";
        }
        void GroupMove()
        {
            float s = act.Scale > 0 ? act.Scale : 1f; Point m = Control.MousePosition; int dx = (int)Math.Round((m.X - gP0.X) / s), dy = (int)Math.Round((m.Y - gP0.Y) / s);
            int minX = int.MaxValue, minY = int.MaxValue, maxR = int.MinValue, maxB = int.MinValue;
            foreach (Ctl c in gSel) { int[] o = gOrig[c]; minX = Math.Min(minX, o[0]); minY = Math.Min(minY, o[1]); maxR = Math.Max(maxR, o[0] + c.W); maxB = Math.Max(maxB, o[1] + c.H); }
            dx = Math.Max(-minX, Math.Min(1860 - maxR, dx)); dy = Math.Max(HW.HeaderH - minY, Math.Min(980 - maxB, dy));
            foreach (Ctl c in gSel) { int[] o = gOrig[c]; c.X = o[0] + dx; c.Y = o[1] + dy; }
            foreach (HW w in widgets) if (gSel.Contains(w.Def)) w.ApplyBounds();
        }
        void GroupDrop(bool ok)
        {
            int n = gSel.Count; bool cp = gCopies; gMode = 0; gSel = new List<Ctl>(); gCopies = false; GroupClearUi(); if (gMenu != null) { try { gMenu.Dispose(); } catch { } gMenu = null; }
            Staged(); if (cp) rig.Version++; lbStatus.Text = n + " élément(s) " + (cp ? "copiés" : "déplacés") + ". « Retour arrière » pour annuler, « Valider » pour enregistrer.";
        }        // ---- vue config : déplacements en attente (Valider / Retour arrière / Réinit)
        string Snap()
        {
            StringBuilder sb = new StringBuilder(); foreach (Ctl c in cur.C) sb.Append(c.Id).Append(':').Append(c.X).Append(',').Append(c.Y).Append(',').Append(c.W).Append(',').Append(c.H).Append(',').Append(c.Removed ? 1 : 0).Append(',').Append(c.Z).Append(',').Append(c.Rot).Append(';');
            sb.Append('\u0002').Append(string.Join("\u0003", cur.CustomLines())).Append('\u0004').Append(CatPart()); return sb.ToString();
        }
        // réglages des éléments d'origine modifiés (commande, nom, taille du texte, couleurs…) : pris dans l'historique Retour arrière / Retour avant
        string CatPart()
        {
            StringBuilder sb = new StringBuilder();
            foreach (Ctl c in cur.C)
            {
                if (c.Custom) continue;
                if (!(c.Dirty || !string.IsNullOrEmpty(c.Fns) || c.Label != c.DLabel || (c.DFmt != null && c.Fmt != c.DFmt) || c.FontPct != 100 || !string.IsNullOrEmpty(c.ColOn) || !string.IsNullOrEmpty(c.ColOff) || c.OrigK.HasValue)) continue;
                if (sb.Length > 0) sb.Append('\u0003');
                sb.Append(c.Id).Append('\u0005').Append(c.Set).Append('\u0005').Append(c.Read).Append('\u0005').Append(c.Parse).Append('\u0005').Append(c.Items).Append('\u0005').Append(c.OnVal).Append('\u0005').Append(c.OffVal).Append('\u0005').Append(c.Min).Append('\u0005').Append(c.Max).Append('\u0005').Append(c.Label).Append('\u0005').Append(c.Fmt).Append('\u0005').Append(c.FontPct).Append('\u0005').Append(c.ColOn ?? "").Append('\u0005').Append(c.ColOff ?? "").Append('\u0005').Append(c.K).Append('\u0005').Append(c.OrigK.HasValue ? c.OrigK.Value.ToString() : "").Append('\u0005').Append(c.Fns ?? "");
            }
            return sb.ToString();
        }
        void ApplyCat(string cat)
        {
            Dictionary<string, string[]> rec = new Dictionary<string, string[]>(); if (cat.Length > 0) foreach (string r in cat.Split('\u0003')) { string[] f = r.Split('\u0005'); if (f.Length >= 17) rec[f[0]] = f; }
            foreach (Ctl c in cur.C)
            {
                if (c.Custom) continue; string[] f;
                if (rec.TryGetValue(c.Id, out f))
                {
                    c.Set = f[1]; c.Read = f[2]; c.Parse = f[3]; c.Items = f[4]; c.OnVal = f[5]; c.OffVal = f[6]; int mn, mx, fp; if (int.TryParse(f[7], out mn)) c.Min = mn; if (int.TryParse(f[8], out mx)) c.Max = mx; c.Label = f[9];
                    if (c.DFmt == null) c.DFmt = c.Fmt; c.Fmt = f[10]; if (int.TryParse(f[11], out fp)) c.FontPct = fp; c.ColOn = f[12]; c.ColOff = f[13];
                    Kind k; if (Enum.TryParse<Kind>(f[14], out k)) c.K = k; Kind ok; c.OrigK = f[15].Length > 0 && Enum.TryParse<Kind>(f[15], out ok) ? (Kind?)ok : null; c.Fns = f[16];
                }
                else { c.ResetCat(); if (c.OrigK.HasValue) { c.K = c.OrigK.Value; c.OrigK = null; } }
            }
        }
        string CustIds() { StringBuilder sb = new StringBuilder(); foreach (Ctl c in cur.C) if (c.Custom) sb.Append(c.Id).Append(';'); return sb.ToString(); }
        void Restore(string s)
        {
            string[] parts = s.Split('\u0002'); string[] p2 = parts.Length > 1 ? parts[1].Split('\u0004') : new string[] { "" }; string catNew = p2.Length > 1 ? p2[1] : ""; string[] lines = p2[0].Length > 0 ? p2[0].Split('\u0003') : new string[0];
            bool catDiff = catNew != CatPart(); if (catDiff) ApplyCat(catNew);
            StringBuilder ids = new StringBuilder(); foreach (string ln in lines) ids.Append(ln.Split('\t')[0]).Append(';');
            bool rebuild = ids.ToString() != CustIds(); if (rebuild) cur.SetCustomLines(lines);
            foreach (string it in parts[0].Split(';'))
            {
                int k = it.IndexOf(':'); if (k < 0) continue; Ctl c = cur.Find(it.Substring(0, k)); if (c == null) continue; string[] p = it.Substring(k + 1).Split(',');
                int x, y, w, h; if (p.Length >= 4 && int.TryParse(p[0], out x) && int.TryParse(p[1], out y) && int.TryParse(p[2], out w) && int.TryParse(p[3], out h)) { c.X = x; c.Y = y; c.W = w; c.H = h; if (p.Length > 4 && c.Removed != (p[4] == "1")) { c.Removed = p[4] == "1"; rebuild = true; } int zi; if (p.Length > 5 && int.TryParse(p[5], out zi) && c.Z != zi) { c.Z = zi; rebuild = true; } int ri; if (p.Length > 6 && int.TryParse(p[6], out ri) && c.Rot != ri) { c.Rot = ri; rebuild = true; } }
            }
            if (rebuild || catDiff) { BuildRadio(); if (catDiff) { cur.SaveCat(); rig.V.Clear(); LocalDefaults(); UpdateTips(); } rig.Version++; } else foreach (HW w in widgets) w.ApplyBounds();
        }
        void AddElement()
        {
            if (placing != null) PlaceEnd(false);
            Ctl c; string special, bigFns = "";
            using (AddDialog d = new AddDialog(cur)) { if (d.ShowDialog(this) != DialogResult.OK) return; special = d.Special; bigFns = d.BigFns; if (special.Length == 0 && d.Result == null) return; c = d.Result; }
            if (special == "bigmeter") { AddBigMeterPlaced(bigFns); return; }
            if (special == "bigmeter-copy" || special == "bigmeter-sub") { AddBigCopy(special == "bigmeter-sub", bigFns); return; }
            c.Id = cur.NewId(); c.X = 30; c.Y = HW.HeaderH + 10;
            c.DSet = c.Set; c.DRead = c.Read; c.DParse = c.Parse; c.DItems = c.Items; c.DOnVal = c.OnVal; c.DOffVal = c.OffVal; c.DMin = c.Min; c.DMax = c.Max; c.DLabel = c.Label; c.DX = c.X; c.DY = c.Y; c.DW = c.W; c.DH = c.H;
            cur.AddCtl(c); AddWidget(c); HW nw = null; foreach (HW w in widgets) if (w.Def == c) nw = w;
            if (nw == null) { Staged(); return; }
            nw.BringToFront(); StartPlace(nw);
        }
        // ---- pose d'un élément ajouté : il suit la souris, un clic le dépose, Échap / clic droit annule ; la section qui l'accueille est entourée
        HW placing; PlaceFilter placeFilter;
        class PlaceFilter : IMessageFilter
        {
            readonly MainForm f; public PlaceFilter(MainForm form) { f = form; }
            public bool PreFilterMessage(ref Message m)
            {
                if (f.placing == null || Form.ActiveForm != f) return false;
                switch (m.Msg)
                {
                    case 0x200: f.PlaceMove(); return false;                         // WM_MOUSEMOVE
                    case 0x201: f.PlaceEnd(true); return true;                       // WM_LBUTTONDOWN : poser
                    case 0x202: case 0x205: return true;                             // boutons relâchés : ignorés
                    case 0x204: f.PlaceEnd(false); return true;                      // WM_RBUTTONDOWN : annuler
                    case 0x100: if ((int)m.WParam == 27) { f.PlaceEnd(false); return true; } return false;      // Échap
                }
                return false;
            }
        }
        void StartPlace(HW w)
        {
            placing = w; HW.PlaceNew = w.Def; placeFilter = new PlaceFilter(this); Application.AddMessageFilter(placeFilter);
            lbStatus.Text = "Déplacez la souris sur la face : l'élément la suit. Cliquez pour le poser (section entourée en bleu) — Échap ou clic droit pour annuler.";
            PlaceMove();
        }
        void PlaceMove()
        {
            if (placing == null) return; Ctl c = placing.Def; float s = act.Scale > 0 ? act.Scale : 1f; Point p = act.Pane.PointToClient(Control.MousePosition);
            c.X = HW.SnapV(Math.Max(0, Math.Min(1860 - c.W, (int)Math.Round(p.X / s) - c.W / 2))); c.Y = HW.SnapV(Math.Max(HW.HeaderH, Math.Min(980 - c.H, (int)Math.Round(p.Y / s) + HW.HeaderH - c.H / 2)));
            placing.ApplyBounds(); placing.BringToFront();
            Ctl best = null; int cx = c.X + c.W / 2, cy = c.Y + c.H / 2;
            foreach (Ctl f in cur.C) if (f.K == Kind.Frame && cx >= f.X && cx < f.X + f.W && cy >= f.Y && cy < f.Y + f.H && (best == null || (long)f.W * f.H < (long)best.W * best.H)) best = f;
            if (best != HW.PlaceFrame) { HW.PlaceFrame = best; foreach (HW w in widgets) if (w.Def.K == Kind.Frame) w.Invalidate(); }
            placing.Invalidate();
            lbStatus.Text = "Cliquez pour poser « " + c.Label + " »" + (best != null && best.Label.Length > 0 ? " dans la section « " + best.Label + " »" : (best != null ? " dans la section entourée" : " (hors de toute section)")) + " — Échap ou clic droit pour annuler.";
        }
        void PlaceEnd(bool ok)
        {
            HW w = placing; if (w == null) return; placing = null; Application.RemoveMessageFilter(placeFilter); placeFilter = null; HW.PlaceNew = null; HW.PlaceFrame = null;
            foreach (HW x in widgets) if (x.Def.K == Kind.Frame) x.Invalidate();
            if (ok) { w.Def.DX = w.Def.X; w.Def.DY = w.Def.Y; Staged(); w.Invalidate(); lbStatus.Text = "Élément « " + w.Def.Label + " » posé. Déplacez-le si besoin, clic droit pour régler sa commande, puis « Valider »."; }
            else { Ctl c = w.Def; cur.RemoveCtl(c); act.Pane.Controls.Remove(w); widgets.Remove(w); w.Dispose(); rig.Version++; lbStatus.Text = "Ajout annulé."; }
        }
        // « Aligner » : 1. tracer à la souris (bouton maintenu) la zone à aligner ; 2. cliquer sur l'élément de référence (il ne bouge pas) : les autres de la zone prennent sa taille,
        // se mettent à sa hauteur et aux mêmes écarts, à l'unité près. Échap ou clic droit annule. « Retour arrière » annule le résultat.
        int alStage; Point alP0; Rectangle alFrame, alZone; bool alDrag; AlignFilter alFilter;
        class AlignFilter : IMessageFilter
        {
            readonly MainForm f; public AlignFilter(MainForm form) { f = form; }
            public bool PreFilterMessage(ref Message m)
            {
                if (f.alStage == 0 || Form.ActiveForm != f) return false;
                switch (m.Msg)
                {
                    case 0x201: f.AlignDown(); return true;
                    case 0x200: f.AlignMove(); return false;
                    case 0x202: f.AlignUp(); return true;
                    case 0x204: case 0x205: f.AlignEnd(); return true;
                    case 0x100: if ((int)m.WParam == 27) { f.AlignEnd(); return true; } return false;
                }
                return false;
            }
        }
        // « Pivoter 90° » (vue config) : l'élément sélectionné (ou le groupe) tourne d'un quart de tour autour de son centre, texte et dessin compris ; quatre clics = retour à l'origine
        void RotateSel()
        {
            List<Ctl> l = new List<Ctl>(); if ((gMode == 4 || gMode == 2) && gSel.Count > 0) l.AddRange(gSel); else if (HW.Selected != null) l.Add(HW.Selected);
            if (l.Count == 0) { lbStatus.Text = "Pivoter : cliquez d'abord sur un élément (ou tracez une zone) puis sur « Pivoter 90° »."; return; }
            int n = 0;
            foreach (Ctl c in l)
            {
                HW w = widgets.Find(delegate(HW q) { return q.Def == c; }); if (w == null || !c.CanRot || w is HRow) continue;
                int cx = c.X + c.W / 2, cy = c.Y + c.H / 2, nw = c.H, nh = c.W; c.W = nw; c.H = nh; c.X = Math.Max(0, Math.Min(1860 - nw, cx - nw / 2)); c.Y = Math.Max(HW.HeaderH, Math.Min(980 - nh, cy - nh / 2)); c.Rot = (c.Rot + 1) & 3; n++;
            }
            if (n == 0) { lbStatus.Text = "Pivoter : les zones et les rangées de cases ne tournent pas (cliquez sur une rangée pour l'éclater en cases, puis faites tourner les cases)."; return; }
            foreach (HW w in widgets) { w.ApplyBounds(); w.Invalidate(); }
            Staged(); lbStatus.Text = n + " élément(s) pivoté(s) de 90° (4 clics = position d'origine). « Retour arrière » annule.";
        }
        // fenêtre d'aide de la vue config : toutes les commandes d'édition
        void ShowEditHelp()
        { if (IcEd) ic.EditHelp(); else HelpForm.Ask(this, EditHelp()); }
        static HelpForm EditHelp() { return new HelpForm("config", "Aide — vue config", EditHelpText, 44, true, null, null); }
        const string EditHelpText =
            "VUE CONFIG : COMMENT MODIFIER LA FACE D'UN POSTE\n\n" +
            "CHOISIR\n• Clic sur un élément : il est sélectionné (cadre blanc). Un clic sur une rangée de cases (bandes, modes…) l'éclate en cases indépendantes.\n• Tirer la souris dans le vide (bouton gauche maintenu) : trace une zone ; tous les éléments qu'elle contient sont sélectionnés (cadre bleu), puis un menu propose : déplacer, copier, premier plan, arrière-plan, supprimer, aligner.\n• Ctrl + A : tout sélectionner.\n\n" +
            "DÉPLACER\n• Tirer l'élément à la souris (la grille est de 4 unités).\n• Flèches du clavier : 1 unité ; Maj + flèche : 10 unités.\n• Une zone (cadre) emporte avec elle ce qu'elle contient ; Alt enfoncé = la zone seule.\n\n" +
            "REDIMENSIONNER\n• Tirer un bord ou un coin (le petit carré jaune en bas à droite). Un vu-mètre garde ses proportions.\n\n" +
            "PIVOTER\n• « Pivoter 90° » : l'élément sélectionné (ou le groupe) tourne d'un quart de tour, avec son texte et son dessin ; largeur et hauteur s'échangent autour du centre. Quatre clics = retour à l'origine. Les zones et les rangées de cases ne tournent pas (éclatez d'abord la rangée).\n• Sert à construire une face « smartphone » (portrait) à partir d'une face « paysage ».\n\n" +
            "ALIGNER\n• « Aligner » : tracez la zone à aligner, puis choisissez l'élément de référence et le type d'alignement (gauche, droite, haut, bas, centres, répartition).\n\n" +
            "AJOUTER, COPIER, SUPPRIMER\n• « Ajouter » : nouvelle touche, curseur, voyant, texte, vu-mètre… puis clic pour la poser.\n• « S-mètre » : ajoute / affiche le grand S-mètre à aiguille.\n• Ctrl + C copier, Ctrl + X couper, Ctrl + V coller (la copie suit la souris, un clic la pose).\n• Suppr : supprime l'élément sélectionné (un élément d'origine est seulement retiré de la face : Retour arrière ou Réinit le rend).\n• Ctrl + PgHaut / PgBas : premier plan / arrière-plan.\n\n" +
            "COMMANDES CAT\n• Clic droit (ou double-clic) sur un élément : éditeur de la commande (envoi, lecture, réponse, nom, taille du texte, couleurs). Une pastille verte marque un élément dont la commande a été modifiée.\n\n" +
            "ANNULER, ENREGISTRER\n• « Retour arrière » (Ctrl + Z) / « Retour avant » (Ctrl + Y) : défont et refont les modifications.\n• « Valider » : enregistre la face. « Réinit » : tout remet par défaut, comme à l'installation (annulable tant que vous restez en vue config).\n• Quitter la vue config avec des modifications non enregistrées : le programme demande d'enregistrer ou d'abandonner.\n\n" +
            "ÉCHANGER SA FACE\n• Bouton ⇅ (export / import) : « Exporter ce poste… » enregistre la face et les réglages ; « Copier ce poste sous un nouveau nom… » et « Importer un poste dans un nouveau poste… » créent un poste à part (au choix en paysage ou en portrait).";
        void AlignAll()        { if (IcEd) { ic.EditAlign(btnAlign); return; }
            if (alStage != 0) { AlignEnd(); return; }
            if (placing != null) PlaceEnd(false);
            alStage = 1; alDrag = false; alFilter = new AlignFilter(this); Application.AddMessageFilter(alFilter); Cursor = Cursors.Cross;
            lbStatus.Text = "Aligner : maintenez le bouton de la souris et tracez la zone à aligner. Échap ou clic droit pour annuler.";
        }
        Point ToDesign(Point screen) { float s = act.Scale > 0 ? act.Scale : 1f; Point p = act.Pane.PointToClient(screen); return new Point((int)Math.Round(p.X / s), (int)Math.Round(p.Y / s) + HW.HeaderH); }
        Rectangle ScreenRect(Point a, Point b) { return new Rectangle(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y)); }
        void AlignFrame(bool show) { if (!alFrame.IsEmpty) ControlPaint.DrawReversibleFrame(alFrame, Color.White, FrameStyle.Dashed); alFrame = Rectangle.Empty; if (show) { alFrame = ScreenRect(alP0, Control.MousePosition); ControlPaint.DrawReversibleFrame(alFrame, Color.White, FrameStyle.Dashed); } }
        void AlignDown()
        {
            if (alStage == 1) { alP0 = Control.MousePosition; alDrag = true; return; }
            Point d = ToDesign(Control.MousePosition); Ctl hit = null;
            foreach (Ctl c in Align.InZone(cur, alZone)) if (d.X >= c.X && d.X < c.X + c.W && d.Y >= c.Y && d.Y < c.Y + c.H && (hit == null || (long)c.W * c.H < (long)hit.W * hit.H)) hit = c;
            if (hit == null) { lbStatus.Text = "Aligner : cliquez sur l'un des éléments entourés en bleu (la référence), ou Échap pour annuler."; return; }
            int n = Align.Run(cur, alZone, hit); string nm = hit.Label; AlignEnd();
            if (n == 0) { lbStatus.Text = "Aligner : rien à modifier, la zone est déjà alignée sur « " + nm + " »."; return; }
            foreach (HW w in widgets) { w.ApplyBounds(); w.Invalidate(); }
            Staged(); lbStatus.Text = "Aligner : " + n + " élément(s) alignés sur « " + nm + " ». « Retour arrière » pour annuler, « Valider » pour enregistrer.";
        }
        void AlignMove() { if (alStage == 1 && alDrag) AlignFrame(true); }
        void AlignUp()
        {
            if (alStage != 1 || !alDrag) return; Point p1 = Control.MousePosition; AlignFrame(false); alDrag = false;
            Point a = ToDesign(alP0), b = ToDesign(p1); alZone = new Rectangle(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));
            List<Ctl> l = Align.InZone(cur, alZone);
            if (l.Count < 2) { lbStatus.Text = "Aligner : la zone doit contenir au moins deux éléments (le centre de l'élément doit être dans la zone). Tracez-la de nouveau."; return; }
            HW.AlignSet = new HashSet<Ctl>(l); foreach (HW w in widgets) w.Invalidate(); alStage = 2;
            lbStatus.Text = "Aligner : " + l.Count + " éléments dans la zone (entourés en bleu). Cliquez sur celui qui est bien placé : il ne bougera pas, les autres s'alignent sur lui. Échap pour annuler.";
        }
        void AlignEnd()
        {
            AlignFrame(false); if (alFilter != null) Application.RemoveMessageFilter(alFilter); alFilter = null; alStage = 0; alDrag = false; HW.AlignSet = null; Cursor = Cursors.Default;
            foreach (HW w in widgets) w.Invalidate(); if (lbStatus.Text.StartsWith("Aligner :") && !lbStatus.Text.Contains("alignés") && !lbStatus.Text.Contains("rien")) lbStatus.Text = "Aligner annulé.";
        }        List<string> redo = new List<string>();
        void Staged() { undo.Add(lastSnap); redo.Clear(); lastSnap = Snap(); ViewButtons(); }
        void ViewButtons() { btnRedo.Enabled = redo.Count > 0; btnRedo.Text = redo.Count > 0 ? "Retour avant (" + redo.Count + ")" : "Retour avant"; btnRedo.Invalidate(); btnUndo.Enabled = undo.Count > 0; btnOk.Enabled = lastSnap != baseSnap; btnUndo.Text = undo.Count > 0 ? "Retour arrière (" + undo.Count + ")" : "Retour arrière"; btnUndo.Invalidate(); btnOk.Invalidate(); }
        void UndoMove() { if (IcEd) { ic.EditUndo(); return; } if (undo.Count == 0) return; string s = undo[undo.Count - 1]; undo.RemoveAt(undo.Count - 1); redo.Add(lastSnap); Restore(s); lastSnap = s; ViewButtons(); }
        void RedoMove() { if (IcEd) { ic.EditRedo(); return; } if (redo.Count == 0) return; string s = redo[redo.Count - 1]; redo.RemoveAt(redo.Count - 1); undo.Add(lastSnap); Restore(s); lastSnap = s; ViewButtons(); }
        void ValidateView() { if (IcEd) { ic.EditValidate(); return; } cur.SaveCustom(); cur.SaveLayout(); cur.SaveCat(); undo.Clear(); redo.Clear(); autoPre = autoPost = null; baseSnap = lastSnap = Snap(); ViewButtons(); }
        // false = l'utilisateur annule l'action en cours
        // IC-7760 : sa vue config (dans sa fenêtre) utilise les mêmes boutons du bandeau que les autres postes
        bool IcEd { get { return ic != null && ic.Editing && act != null && act.Def != null && act.Def.Key == "ic7760"; } }
        void IcButtons() { if (ic == null) return; btnRedo.Enabled = ic.RedoCount > 0; btnRedo.Text = ic.RedoCount > 0 ? "Retour avant (" + ic.RedoCount + ")" : "Retour avant"; btnUndo.Enabled = ic.UndoCount > 0; btnUndo.Text = ic.UndoCount > 0 ? "Retour arrière (" + ic.UndoCount + ")" : "Retour arrière"; btnOk.Enabled = ic.Dirty; btnRedo.Invalidate(); btnUndo.Invalidate(); btnOk.Invalidate(); }
        void IcView(bool edit)
        {
            HW.Edit = edit; btnOk.Visible = btnUndo.Visible = btnRedo.Visible = btnReset.Visible = btnAlign.Visible = btnEditHelp.Visible = edit; btnAdd.Visible = btnSMeter.Visible = btnRot.Visible = false;
            UpdateIface(); UpdateSessUi(); UpdateTips(); if (edit) IcButtons();
        }
        bool Settle() { return Settle(true); }
        // ask = faux : Windows s'arrête, personne ne peut répondre ; les modifications sont alors enregistrées
        bool Settle(bool ask)
        {
            if (ic != null && ic.Editing && !ic.EndEdit()) return false;
            if (placing != null) PlaceEnd(false); if (alStage != 0) AlignEnd(); if (gMode != 0) GroupCancel();
            if (HW.Edit && autoPre != null && lastSnap == autoPost) { string pre0 = autoPre; autoPre = autoPost = null; Restore(pre0); lastSnap = baseSnap = Snap(); return true; }      // seul l'éclatement automatique des rangées a eu lieu : on le défait sans rien demander
            if (!HW.Edit || lastSnap == baseSnap) return true;
            DialogResult r = !ask ? DialogResult.Yes : MessageBox.Show(this, "Des modifications de la vue ne sont pas enregistrées.\n\nOui = enregistrer    Non = abandonner les modifications    Annuler = rester en vue config", "Vue config", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            if (r == DialogResult.Cancel) return false;
            if (r == DialogResult.Yes) ValidateView(); else { Restore(baseSnap); undo.Clear(); redo.Clear(); lastSnap = baseSnap; ViewButtons(); }
            return true;
        }
        void SetView(bool edit)
        {
            if (HW.Edit && !edit && !Settle()) { loading = true; cbView.SelectedIndex = 1; loading = false; return; }
            if (HW.Edit && !edit) cur.SaveCat();
            if (edit && split != 0) { split = 0; Relayout(); } HW.Edit = edit; GroupInstall(edit); btnAdd.Visible = btnOk.Visible = btnUndo.Visible = btnReset.Visible = btnRedo.Visible = btnAlign.Visible = btnSMeter.Visible = btnRot.Visible = btnEditHelp.Visible = edit; UpdateIface(); UpdateSessUi(); UpdateTips();   // en vue config, les cases de postes à droite de « Vue » cèdent la place aux commandes de la vue config (Ajouter…) ; en sortant, tout revient
            if (edit) { undo.Clear(); redo.Clear(); baseSnap = lastSnap = Snap(); ViewButtons(); AutoSplitAll(); }
            foreach (HW w in widgets) { if (w.Def.Hidden) w.Visible = edit; w.Invalidate(); } ApplyBigMeter(); Cursor = Cursors.Default;
        }
        void ResetAll()
        { if (IcEd) { ic.EditReset(); return; }
            if (MessageBox.Show(this, "Tout remettre par défaut, comme à l'installation ?\n\n• toutes les positions et tailles\n• toutes les commandes CAT modifiées\n\nCette action peut être annulée par « Retour arrière » tant que vous ne quittez pas la vue config, pour " + cur.Name + ".", "Réinit", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            foreach (Ctl c in cur.C) { c.ResetPos(); c.ResetCat(); c.Removed = c.DRemoved; }
            cur.RemoveCustoms(); cur.SaveCustom(); cur.SaveLayout(); cur.SaveCat();
            foreach (Ctl c in cur.C) if (c.Local) Cfg.Set("local." + c.Id, "");
            string preReset = lastSnap; redo.Clear(); BuildRadio(); rig.V.Clear(); LocalDefaults(); rig.Version++; baseSnap = lastSnap = Snap(); undo.Add(preReset); ViewButtons();      // Retour arrière rétablit l'état d'avant la réinitialisation (à valider pour l'enregistrer)
        }
        // ============================================================ connexion
        void IcClose() { try { ic.Shutdown(); } catch { } stage.Controls.Remove(ic); ic.Dispose(); ic = null; }
        bool IcShown { get { return ic != null && cur != null && cur.Key == "ic7760"; } }
        // IC-7760 : le bouton CONNECTER du bandeau commun pilote la liaison de sa fenêtre (port, débit et adresse repris du bandeau)
        void IcConnect()
        {
            if (!ic.IsConnected)
            {
                int i = IfaceIdx; if (i == 1 || i == 3) { Warn("L'IC-7760 se commande par son port USB (CI-V) ou par le réseau Icom : choisissez « Port COM », « LAN Icom » ou « Poste virtuel » dans Liaison.", "Liaison"); return; }
                ic.SetLink(i == 2, cbPort.Text, cbBaud.Text, tbCiv.Text.Trim());
                if (i == 5)
                {
                    string h = tbHost.Text.Trim(), lu, lp; int lport; if (h.Length == 0) { Warn("Saisissez l'adresse IP du poste (celle de l'écran Réseau de l'IC-7760).", "Liaison"); return; }
                    if (!int.TryParse(tbPort.Text.Trim(), out lport) || lport < 1 || lport > 65535) lport = 50001;
                    if (!IcomLanDlg.Ask(this, false, "Compte du poste pour la liaison réseau : utilisateur et mot de passe réglés dans l'IC-7760 (Réseau > Utilisateur).", out lu, out lp)) return;
                    ic.SetLan(new HamRadioLink.IC7760.LanLink(new IcomLanLink(h, lport, lu, lp))); Cfg.Set("iclan.last", h); SaveLink();
                }
            }
            bool was = ic.IsConnected; if (was) TuneMic.Leave(rig); ic.ConnectToggle();
            if (!was && cur != null) { Pin(cur.Key); UpdateSessUi(); }   // l'IC-7760 connecté (même en virtuel) reste dans le bandeau, comme les autres radios
        }
        void ToggleConnect()
        {
            if (ic != null && cur != null && cur.Key == "ic7760") { IcConnect(); return; }
            if (rig.Link != null) { bool lostRig = !rig.Connected && rig.Status.StartsWith("Plus de réponse"); rig.Disconnect(); act.Port = null; act.Shares = false; btnConnect.Checked = false; btnConnect.Text = "CONNECTER"; UpdateSessUi(); if (!lostRig) return; }
            ILink link; int i = IfaceIdx; SerialLink serialLink = null;
            if (cur.Tci && (i == 0 || i == 1)) { Warn("Ce poste se commande en TCI : choisissez « TCI » (serveur d'ExpertSDR3 ou de Thetis) ou « Poste virtuel » dans Liaison.", "Liaison"); return; }
            if (!cur.Tci && i == 3) { Warn("La liaison TCI ne sert qu'au « Poste commandé en TCI » (liste Radio). Pour un autre poste, choisissez Port COM, CAT sur TCP ou Poste virtuel.", "Liaison"); return; }
            try
            {
                if (i == 0)
                {
                    if (cbPort.Text.Length == 0) { Warn("Choisissez un port COM.", "Liaison"); return; }
                    int baud; if (!int.TryParse(cbBaud.Text, out baud)) { Warn("Vitesse invalide.", "Liaison"); return; }
                    serialLink = new SerialLink(cbPort.Text, baud, cbStop.SelectedIndex == 1 ? 2 : 1, chkRts.Checked, chkDtr.Checked); link = serialLink;
                }
                else if (i == 1)
                {
                    int p; if (!int.TryParse(tbPort.Text, out p) || p < 1 || p > 65535) { Warn("Port TCP invalide.", "Liaison"); return; }
                    link = new TcpLink(tbHost.Text.Trim(), p);
                }
                else if (i == 4)
                {
                    if (cur.Fk != Ts890Net.Key) { Warn("La liaison « LAN Kenwood KNS » ne sert qu'au poste « Kenwood TS-890S ».", "Liaison"); return; }
                    string why = Ts890Net.Missing(); if (why != null) { if (!OpenKns(true)) return; why = Ts890Net.Missing(); if (why != null) { Warn(why, "Liaison"); return; } }   // une seule fenêtre : tout y est vérifié ; Annuler = pas de connexion, sans autre message
                    string hs = Ts890Net.Host; int p = Ts890Net.Port;
                    if (Ts890Net.CatCom)
                    {   // CAT sur le port COM, LAN en compagnon (waterfall, son) : les deux liaisons en même temps
                        Ts890Net.Pending = Ts890Net.Make(hs, p, false); link = new SerialLink(Ts890Net.Com, Ts890Net.Baud, 1, Ts890Net.Rts, Ts890Net.Dtr);
                    }
                    else { Ts890Lan lan = Ts890Net.Make(hs, p, true); Ts890Net.Pending = lan; link = lan; }
                }
                else if (i == 3)
                {
                    int p; if (!int.TryParse(tbPort.Text, out p) || p < 1 || p > 65535) { Warn("Port TCI invalide.", "Liaison"); return; }
                    link = new TciLink(tbHost.Text.Trim(), p);
                }
                else link = cur.Tci ? (ILink)new TciVirtualLink() : new VirtualLink(cur);
                Framing fr = cur.Civ >= 0 ? Framing.Civ : (cur.Bin ? Framing.Fixed5 : Framing.Text); ShareOpts so = ShareOpts.Load(fr, cur.Key); so.LearnReads(cur); so.Owner = CmdServer.ModelName(cur);
                if (so.Any && (cur.Leg != null || cur.Tci)) { Warn("Le partage n'est pas disponible pour ce poste (" + (cur.Tci ? "poste commandé en TCI : le serveur TCI se partage déjà tout seul" : "ancien protocole à blocs d'état") + ") : décochez-le dans « Partage ».", "Partage"); return; }
                if (so.Com.Length > 0) { bool held; lock (ShareLink.Held) held = ShareLink.Held.ContainsKey(so.Com); if (held) { Warn("Le port " + so.Com + " est déjà tenu par le partage d'un autre poste : choisissez une autre paire pour ce poste (bouton Partage).", "Partage"); return; } }
                if (so.TcpPort > 0) { bool held; lock (ShareLink.HeldTcp) held = ShareLink.HeldTcp.Contains(so.TcpPort); if (held) { Warn("Le port TCP " + so.TcpPort + " est déjà tenu par le partage d'un autre poste : choisissez un autre port pour ce poste (bouton Partage).", "Partage"); return; } }
                act.Shares = so.Any;
                if (so.Any)
                {
                    if (i == 2 && fr != Framing.Text) { Warn("Le partage sur le poste virtuel n'est disponible que pour les postes à commandes texte (Yaesu, Kenwood, Elecraft). Décochez le partage ou choisissez un port COM / TCP.", "Partage"); return; }
                    link = new ShareLink(link, so);
                }
                if (cur.Civ >= 0 && (i == 0 || i == 1))
                {
                    int ad; if (!int.TryParse(tbCiv.Text.Trim(), System.Globalization.NumberStyles.HexNumber, null, out ad) || ad < 1 || ad > 0xDF) { Warn("Adresse CI-V invalide (hexadécimal, 01 à DF).", "Liaison"); return; }
                    Cfg.Set("civ." + cur.Key, ad.ToString("X2")); CivLink cvl = new CivLink(link, ad); cvl.ScopeFeed = ScopeData.For(cur.Key).Feed; link = cvl;
                }
                if (cur.Bin && (i == 0 || i == 1)) { Y5Link y5 = new Y5Link(link); if (cur.Fk == "rocket") y5.Settle = 1500; link = y5; }
                if (cur.Leg != null && (i == 0 || i == 1)) link = new YLegLink(link, cur.Leg);
            }
            catch (Exception ex) { Warn(ex.Message, "Liaison"); return; }
            string err; Cursor = Cursors.WaitCursor; bool ok = rig.Connect(cur, link, out err); Cursor = Cursors.Default; Ts890Net.Pending = null;
            if (ok) { if (serialLink != null) serials[rig] = serialLink; else serials.Remove(rig); }
            if (!ok) { Warn("Connexion impossible : " + err, "Liaison", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            act.Port = i == 0 ? cbPort.Text : (i == 4 && Ts890Net.CatCom ? Ts890Net.Com : null); btnConnect.Checked = true; btnConnect.Text = "DÉCONNECTER"; Pin(cur.Key); UpdateSessUi();
            Cfg.SetInt("iface", i); Cfg.Set("port", cbPort.Text); Cfg.Set("baud." + cur.Key, cbBaud.Text); Cfg.Set("host", tbHost.Text); Cfg.Set("tcpport." + i, tbPort.Text); Cfg.SetInt("stop." + cur.Key, cbStop.SelectedIndex); Cfg.SetBool("rts", chkRts.Checked); Cfg.SetBool("dtr", chkDtr.Checked);
            string lk = "link." + cur.Key + "."; Cfg.SetInt(lk + "iface", i); Cfg.Set(lk + "port", cbPort.Text); Cfg.Set(lk + "host", tbHost.Text); Cfg.Set(lk + "tcpport", tbPort.Text); Cfg.SetBool(lk + "rts", chkRts.Checked); Cfg.SetBool(lk + "dtr", chkDtr.Checked); Cfg.Save();
        }
        Btn btnShare, btnAmp;
        AcomManagerForm ampMgr;
        void UpdateAmpBtn()
        {   // la touche Ampli suit le poste actif : allumee quand l ampli de CE poste est connecte
            { List<string[]> rl = new List<string[]>(); foreach (Sess z in sess) rl.Add(new string[] { z.Def.Key, z.Def.Name }); AcomHub.Rigs = rl; }
            bool c = AcomHub.Connected; if (btnAmp.Checked != c) btnAmp.Checked = c; btnAmp.Invalidate();
            tip.SetToolTip(btnAmp, "Amplificateur du poste " + (cur != null ? cur.Name : "") + " (un ampli par poste) : clic gauche = panneau de l'ampli, clic droit = gestion de l'ampli de ce poste (type, port série, sécurité de puissance).");
        }
        void ManageAmp()
        {   // fenetre independante (non modale) : le reste du programme et le panneau de l'ampli restent utilisables
            if (ampMgr != null && !ampMgr.IsDisposed) { if (ampMgr.Prof == AcomCfg.Prof) { ampMgr.Activate(); ampMgr.BringToFront(); return; } ampMgr.Close(); }
            ampMgr = new AcomManagerForm(); AcomManagerForm mg = ampMgr;
            mg.Applied += delegate
            {
                AcomCfg.Scope(mg.Prof, mg.ProfName, delegate
                {
                    AcomHub.Reconcile();
                    if (!AcomCfg.Enabled && AcomHub.Link != null) { try { AcomHub.Link.Disconnect(); } catch { } AcomHub.Link = null; }   // ampli desactive sur ce poste : la liaison est liberee (un autre poste peut la prendre)
                    if (AcomHub.Link != null && AcomHub.Link.PortName != AcomCfg.Com && !AcomHub.Link.Connected && !AcomHub.Link.Connecting) AcomHub.Link = null;
                });
                AcomHub.EachPanel(delegate(AcomForm f) { f.TopMost = AcomCfg.KeepOnTop; f.ApplyMode(); });
                UpdateAmpBtn();
            };
            mg.FormClosed += delegate { if (ampMgr == mg) ampMgr = null; };
            mg.Show();
        }
        void ShowShare()
        {
            List<string> rp = new List<string>(); foreach (Sess z in sess) if (z.Port != null) rp.Add(z.Port); if (IfaceIdx == 0 && cbPort.Text.Length > 0) rp.Add(cbPort.Text); else if (IfaceIdx == 4 && Ts890Net.CatCom && Ts890Net.Com.Length > 0) rp.Add(Ts890Net.Com);
            using (ShareDlg d = new ShareDlg(cur.Key, CmdServer.ModelName(cur), rp.ToArray())) { if (d.ShowDialog(this) == DialogResult.OK) { btnShare.Checked = ShareOpts.IsOn(cur.Key); btnShare.Invalidate(); if (rig.Link != null) MessageBox.Show(this, "Le partage sera appliqué à la prochaine connexion (déconnectez puis reconnectez).", "Partage"); } }
        }
        OptionsDlg optDlg; bool importing, pendingDone;
        int LockCount() { int n = 0; foreach (HW w in widgets) n += w.LockCount; return n; }
        void ShowOptions()
        {
            if (optDlg == null || optDlg.IsDisposed)
            {
                optDlg = new OptionsDlg(rig, LockCount); optDlg.IcActive = delegate { return ic != null && cur != null && cur.Key == "ic7760"; }; optDlg.OpenIc = delegate(int pg) { if (ic == null) return; if (pg == 2) ic.ShowAdvanced(); else if (pg == 3) ic.ShowMon(); else ic.ShowOptionsPage(pg); };   // réglages avancés et monitoring s'ouvrent directement, sans fenêtre intermédiaire
                optDlg.ThemeChanged += delegate(Dictionary<int, Color> map) { Theme.Recolor(this, map); foreach (HW w in widgets) w.Invalidate(); Invalidate(true); };
                optDlg.AllMeters += delegate(bool on) { Cfg.SetBool("analog.all", on); foreach (HW w in widgets) { HMeter m = w as HMeter; if (m != null) { m.Analog = on; Cfg.SetBool("analog." + cur.Key + "." + m.Def.Id, on); m.Invalidate(); } } Cfg.Save(); };
                optDlg.UnlockAll += delegate { foreach (HW w in widgets) w.UnlockAll(); Cfg.Save(); };
                optDlg.OpenMonitor += ShowMonitor; optDlg.TipsChanged += delegate { tipLink.Active = Cfg.GetBool("tips", true); }; optDlg.RunUpdate += UpdateNow; optDlg.LookChanged += delegate { foreach (Sess z in sess) foreach (HW w in z.W) w.Invalidate(); if (ic != null) ic.Invalidate(true); };
                optDlg.VeilChanged += delegate { foreach (Sess z in sess) foreach (HW w in z.W) w.Invalidate(); };
                optDlg.ResetAllLocks += delegate { foreach (Sess z in sess) foreach (HW w in z.W) w.LoadLock(); };
            }
            optDlg.Show(this); optDlg.BringToFront();
        }
        void ShowExport()
        {
            if (ic != null && cur != null && cur.Key == "ic7760") { ic.ShowCfg(); return; }   // IC-7760 : export / import des réglages de son propre poste (liaison de sa fenêtre)
            using (ExportDlg d = new ExportDlg(cur, rig))
            {
                d.ShowDialog(this);
                if (d.Imported) Relaunch(true);
            }
        }
        // Réglages importés : le programme se ferme sans rien enregistrer de la session en cours, puis repart avec eux. files = les fichiers de réglages ont été remplacés sur le disque.
        public static void Relaunch(bool files)
        {
            if (files) IC7760.Cfg.Hold();
            foreach (Form f in Application.OpenForms) { MainForm m = f as MainForm; if (m == null) continue; m.importing = m.quitting = Program.Again = true; if (m.ic != null) m.ic.Importing = true; m.BeginInvoke((Action)m.Close); return; }
        }
        void ShowMonitor() { if (ic != null && cur != null && cur.Key == "ic7760") { ic.ShowMon(); return; } if (monitor == null || monitor.IsDisposed) { monitor = new MonitorForm(rig); monitor.Location = new Point(Left + 60, Top + 140); } monitor.Show(); monitor.BringToFront(); }
        AlertsForm alertsFrm;
        void ShowAlerts() { if (alertsFrm != null && !alertsFrm.IsDisposed) { alertsFrm.Activate(); return; } alertsFrm = new AlertsForm(); alertsFrm.FormClosed += delegate { btnAlert.Checked = false; btnAlert.Invalidate(); }; alertsFrm.Show(this); }
        void ShowHelp()
        {
            if (ic != null && cur != null && cur.Key == "ic7760") { ic.ShowHelpDlg(); return; }
            HelpForm.Open(this, new HelpForm("aide", "Aide — HamRadioLink " + Version,
                "UTILISATION NORMALE\n• Chaque élément reproduit une touche, un bouton ou un potentiomètre de la face avant et envoie la commande CAT correspondante.\n" +
                "• Potentiomètres : glisser verticalement, molette, double-clic = zéro (Maj = réglage fin).\n• Fréquence : clic en haut/bas d'un chiffre, molette, double-clic = saisie (14074 = kHz).\n" +
                "• Molette d'accord : glisser en rond ou molette ; le pas se choisit dessous. Elle règle le VFO entouré de jaune : cliquez dans la fenêtre du VFO A ou B pour le choisir.\n• Flèches ← → : pas, ↑ ↓ : 1 kHz. Échap coupe l'émission.\n\n" +
                "VUE « vue config »\n• Tous les éléments se déplacent à la souris (coin bas-droit = taille). Valider enregistre, Retour arrière annule le dernier déplacement, Réinit remet tout par défaut comme à l'installation.\n• Clic droit : voir et changer la commande CAT (envoi, lecture, réponse). Le bouton Défaut rétablit la valeur d'origine.\n• Une pastille verte marque un élément dont la commande a été modifiée.\n\n" +
                "LIAISON\n• FT-2000 : câble CAT RS-232 ou USB, vitesse réglée dans le menu 027 CAT RATE, RTS actif (menu 029).\n• FTdx5000 : prise CAT RS-232 (ou interface USB-série), vitesse réglée dans le menu CAT RATE, RTS actif.\n• FTdx10 : câble USB, port COM « Enhanced » pour le CAT, 38400 bauds (menu CAT RATE).\n• Poste virtuel : simulateur strict des manuels CAT pour essayer sans matériel.\n\nFichiers de personnalisation : dossier data (…cat.ini, …layout.ini).\n\n" +
                "PLUSIEURS POSTES EN MÊME TEMPS\n• Choisissez un autre poste dans la liste Radio alors que le premier est connecté : il reste connecté. À droite de « Vue », dans toutes les vues : une coche par poste ouvert (☑ actif, ☐ autre ; clic = activer ce poste) et deux icônes de scission (côte à côte / l'un sous l'autre) ; chaque face avant garde les proportions de l'ensemble. Toucher un élément d'un poste le rend actif. Clic droit sur CONNECTER = connexion automatique de ce poste au lancement (AUTO). Le bouton CONNECTER est vert quand le poste répond, rouge si la connexion est absente ou perdue (couleurs dans Paramètres). Paramètres → Verrous : niveau du voile. Clic droit sur PTT = délai de sécurité TX (jusqu'à 30 min, compte à rebours, coupure automatique). Après une connexion réussie, le bouton du poste reste en haut (clic = le rouvrir avec ses réglages de liaison, clic droit = le retirer). Le partage se règle poste par poste (une paire COM différente par poste).\n\n" +
                "TOUCHE LOCK ET PARAMÈTRES\n• Paramètres → Réinitialiser les verrous : tous les verrous sautent après confirmation. Paramètres → Journal des commandes : un fichier par jour (dossier logs). Les touches actives ont un fond bleu marine (réglable aussi). La touche Lock (en haut à droite) bloque TOUT le programme sauf elle-même (clic, molette, clavier ; le logiciel connecté au serveur garde la main) et passe en rouge ; un second clic déverrouille. Sa couleur se règle aussi dans Paramètres → Couleurs.\n\nVERROUS\n• Clic droit sur un organe (bouton, potentiomètre, choix, fréquence, molette) = verrouillé : voile rouge foncé (couleur réglable) et cadre rouge, il ne répond plus. Sur une rangée (bandes, modes) seule la touche cliquée est verrouillée. Ctrl + clic droit ouvre la liste d'un choix. Échap reste actif.\n\n" +
                "SERVEUR DE COMMANDE (bouton « Serveur »)\n• HamRadioLink ouvre un serveur de commande IP (port 7809) : WSJT-X, JTDX, JS8Call, SDRLink et les autres logiciels qui savent piloter un poste par un serveur IP pilotent le poste choisi ici (fréquence A/B, mode, PTT, split, volume), quel que soit son modèle. Dans ce logiciel : type de poste « serveur IP » (son nom exact dépend du logiciel), serveur 127.0.0.1, port 7809. Si un autre programme occupe déjà ce port, fermez-le.\n\n" +
                "PARTAGE DU POSTE (bouton « Partage »)\n• Un port COM virtuel (paire com0com, installée et créée pour vous si besoin) et / ou un serveur TCP laissent OmniRig, un logiciel de log, WSJT-X… piloter le même poste en même temps. La fenêtre indique le port à choisir dans l'autre logiciel.\n\n" +
                "POSTE COMMANDÉ EN TCI\n• Choisissez « Poste commandé en TCI » (ExpertSDR3, Thetis…) puis la liaison TCI (port 40001).\n\n" +
                "JOURNAL DE TRAFIC (bouton « LOG »)\n• Ouvre le journal : liste des QSO, recherche, filtres, Ajouter (Ctrl+A), onglets pour plusieurs journaux, import / export ADIF. « Base… » choisit la base MariaDB / MySQL et la teste (installée ? port ? base ? table ?) ; sans MariaDB, HamRadioLink utilise son MariaDB intégré. « Importer / partager… » reprend le journal MariaDB d'un autre logiciel (copie ou partage direct) ou un fichier ADIF.\n• DX Cluster : un clic sur un indicatif règle le VFO en service (celui que vous entendez), un double clic le VFO B.\n\n" +
                "TÉLÉCOMMANDE ANDROID\n• Serveur > « Télécommande Android » (port, mot de passe), puis application PhoneHamRadioLink sur le téléphone : https://github.com/F5pbgLudovic/PhoneHamRadioLink\n\n" +
                "CETTE FENÊTRE\n• La croix, « Fermer », Échap ou Entrée la ferment. Elle peut rester ouverte à côté du poste, et s'agrandit en tirant un bord.",
                52, true, "Page de PhoneHamRadioLink (GitHub)", "https://github.com/F5pbgLudovic/PhoneHamRadioLink"));
        }

        // ============================================================ boucle d'affichage
        void OnTick(object s, EventArgs e)
        {
            // fenêtre réduite et aucun téléphone ne regarde : plus de synchronisation ni de peinture des éléments, minuteur ralenti (les gardes, le PTT et les alarmes continuent)
            bool idle = WindowState == FormWindowState.Minimized && !RemoteSrv.Viewing; int wantIv = idle ? 250 : 50; if (timer.Interval != wantIv) timer.Interval = wantIv;
            int tick = Environment.TickCount; bool full = tick - lastFull > 90; if (full) lastFull = tick; bool anyTx = false;
            if (full && ic != null && cur != null && cur.Key == "ic7760" && btnConnect != null)
            {   // état de la liaison de l'IC-7760 reporté dans le bandeau commun
                bool cn = ic.IsConnected; if (btnConnect.Checked != cn) { btnConnect.Checked = cn; btnConnect.Text = cn ? "DÉCONNECTER" : "CONNECTER"; btnConnect.Invalidate(); }
                Color fc = ic.LinkOk ? T.ConnOk : T.ConnKo; if (btnConnect.Fill != fc) { btnConnect.Fill = fc; btnConnect.Invalidate(); }
                string icSt = ic.StatusLine; if (lbStatus.Text != icSt) lbStatus.Text = icSt;
            }
            if (ic != null && !IcShown && !ic.IsConnected) IcClose();      // IC-7760 en arrière-plan déconnecté : fermé
            foreach (Sess x in sess.ToArray())
            {
                if (x.Def.Key == "ic7760") { if (ic != null) { if (x.Rig.Ic != ic.CatRig) x.Rig.Ic = ic.CatRig; if (full) x.Rig.IcSync(ic.CatRig); } else if (x.Rig.Ic != null) { x.Rig.Ic = null; x.Rig.Connected = false; } }      // miroir de la liaison de l'IC-7760 dans le moteur commun
                if (x != act && x.Rig.Link == null && !ServerBound(x.Def.Key) && !(x.Def.Key == "ic7760" && ic != null && ic.IsConnected)) { DropSess(x); continue; }      // poste en arrière-plan déconnecté : fermé
                if (!x.Rig.Connected) x.PendingDone = false; else if (!x.PendingDone && !x.Rig.Loading) { x.PendingDone = true; try { Backup.ApplyPending(x.Def, x.Rig); } catch { } }      // après la lecture du poste : avant, aucun ordre ne part
                int v = x.Rig.Version; if (!idle && x.Pane.Visible && (v != x.LastVer || full)) { x.LastVer = v; foreach (HW w in x.W) w.Sync(); }
                if (full) Contest.Recover(x.Rig); Contest.Watch(x.Rig); if (x.Rig.Tx) anyTx = true; RxAudio.TxState(x.Def.Key, x.Rig.Tx);
                if (x.Rig.PttCheck()) { notice = "Émission coupée automatiquement après " + HW.TimeoutLabel(x.Rig.PttLimit) + " (délai de sécurité, clic droit sur PTT pour le régler) — " + CmdServer.ModelName(x.Def); noticeUntil = Environment.TickCount + 15000; VoiceWatch.Tell("Émission coupée automatiquement après " + HW.TimeoutLabel(x.Rig.PttLimit)); }
            }
            BackColor = anyTx ? Color.FromArgb(40, 8, 8) : T.Bg; stage.BackColor = BackColor; UpdateConnColor();
            { bool ra = RosGuard.Alarming; if (ra) { lbRos.Text = RosGuard.AlarmText; lbRos.ForeColor = (Environment.TickCount / 350) % 2 == 0 ? T.Red : Color.FromArgb(80, 0, 0); lbRos.BringToFront(); } if (lbRos.Visible != ra) lbRos.Visible = ra; }
            if (PmaxGuard.Notice != null) { notice = PmaxGuard.Notice; noticeUntil = Environment.TickCount + 20000; PmaxGuard.Notice = null; lastVer = -1; }
            if (RosGuard.Notice != null) { notice = RosGuard.Notice; noticeUntil = Environment.TickCount + 20000; RosGuard.Notice = null; lastVer = -1; }
            if (idle) return; int ver = rig.Version; if (ver == lastVer && !full) return; lastVer = ver;
            lbClock.Text = DateTime.UtcNow.ToString("HH:mm:ss") + " UTC"; RxAudio.Tick(rig); { bool unr = AlertLog.Unread; if (btnAlert.Checked != unr) { btnAlert.Checked = unr; btnAlert.Invalidate(); tip.SetToolTip(btnAlert, unr ? "Alertes : " + AlertLog.UnreadCount + " nouveau(x) message(s) - clic pour les lire" : "Alertes : aucun nouveau message (clic : voir l'historique)"); } }
            string st = rig.Status; Color col = rig.Connected ? T.Green : (rig.Link != null ? T.Amber : T.Dim);
            string idn = rig.SeenId.Length > 0 ? Rig.IdName(rig.SeenId) : null;
            canIgnId = false; canIgnErr = false;
            if (rig.Connected && rig.SeenId.Length > 0 && cur.IdValue.Length > 0 && rig.SeenId != cur.IdValue && (" " + cur.IdAlt + " ").IndexOf(" " + rig.SeenId + " ") < 0 && !(cur.Fk == "ft2000" && rig.SeenId == "0252") && Cfg.Get("ignore." + cur.Key + ".id", "") != rig.SeenId) { canIgnId = true; st = "Attention : le poste répond " + (cur.Civ >= 0 ? "à l'identifiant CI-V " : "ID") + rig.SeenId + (idn != null ? " (" + idn + ")" : "") + " mais « " + cur.Name + " » est choisi. Choisissez le bon poste."; col = T.Red; VoiceWatch.Warn(st); }
            else if (rig.Connected) { st = "Connecté — " + (rig.Link != null ? rig.Link.Name : "") + (rig.SeenId.Length > 0 ? "  (" + (cur.Civ >= 0 ? "identifiant " : "ID") + rig.SeenId + ")" : "") + (rig.Errors > 0 && !Cfg.GetBool("ignore." + cur.Key + ".err", false) ? "   ?; reçus : " + rig.Errors + " (dernier : " + rig.LastError + ")" : ""); canIgnErr = rig.Errors > 0 && !Cfg.GetBool("ignore." + cur.Key + ".err", false); }
            if (notice != null && Environment.TickCount - noticeUntil < 0) { st = notice; col = T.Amber; } if (!IcShown) { if (lbStatus.Text != st) { lbStatus.Text = st; tip.SetToolTip(lbStatus, st); } lbStatus.ForeColor = col; }
            if (IcShown) return;      // IC-7760 : le bouton CONNECTER et la ligne d'état viennent de sa propre liaison (bloc du début), pas du moteur CAT commun
            if (rig.Link == null && btnConnect.Checked) { btnConnect.Checked = false; btnConnect.Text = "CONNECTER"; }
            // poste qui ne répond plus : bouton rouge « CONNECTER » (un clic relance la connexion) ; s'il répond de nouveau : « DÉCONNECTER »
            else if (rig.Link != null && !rig.Connected && rig.Status.StartsWith("Plus de réponse")) { if (btnConnect.Text != "CONNECTER") { btnConnect.Checked = false; btnConnect.Text = "CONNECTER"; btnConnect.Invalidate(); } }
            else if (rig.Link != null && rig.Connected && btnConnect.Text == "CONNECTER") { btnConnect.Checked = true; btnConnect.Text = "DÉCONNECTER"; btnConnect.Invalidate(); }
        }

        bool IsLocked(string id) { foreach (HW w in widgets) if (w.Def.Id == id) return w.Locked; return false; }
        // ---- raccourcis clavier réglés par l'opérateur : les touches du poste passent par un vrai clic sur l'élément (verrous et confirmations respectés)
        Keys pttHoldKey = Keys.None; Rig pttHoldRig;      // PTT maintenu au clavier : la touche, et le poste qu'elle a mis en émission (l'opérateur peut changer de poste sans la relâcher)
        // coupe l'émission de tous les postes ouverts, tonalités et messages en mémoire compris ; faux = aucun n'émettait
        bool StopAllTx(string why)
        {
            bool any = false;
            foreach (Sess s in sess.ToArray())
            {
                Rig r = s.Rig; bool tone = TuneMic.ActiveFor(r) || TCall.ActiveFor(r); if (tone) { any = true; TuneMic.Leave(r); TCall.Leave(r); } if (r.Link == null || !(r.Tx || r.PttByButton || r.MoxOn)) continue; any = true;
                try { foreach (string id in new string[] { "cwstop", "pb0" }) { Ctl c = r.Def.Find(id); if (c != null && !c.DRemoved && c.K == Kind.Action && r.Tx) r.Set(c, null); } r.StopTx(why); } catch (Exception ex) { CatLog.Event(s.Def.Key, "arrêt de l'émission : " + ex.Message); }
            }
            if (ic != null && ic.Transmitting) { any = true; ic.CatRig.StopCw(); ic.CatRig.SetPtt(false); CatLog.Event("ic7760", "émission coupée : " + why); }
            return any;
        }
        void ClickEl(string id, MouseButtons b) { foreach (HW w in widgets) if (w.Def.Id == id && w.Visible) { w.SimClick(b); return; } }
        void StepFreq(long delta) { Ctl f = rig.TuneFreq; if (f == null || IsLocked(rig.FreqCase(f.Id))) return; long cf = rig.GetL(f.Id); if (cf > 0) rig.Set(f, (cf + delta).ToString()); }
        void RunShortcut(string id, Keys key)
        {
            Ctl p = cur.Find("ptt");
            switch (id)
            {
                case "ptt-toggle": ClickEl("ptt", MouseButtons.Left); return;
                case "ptt-hold": if (pttHoldKey == Keys.None && p != null && !rig.Tx) { pttHoldKey = key & Keys.KeyCode; pttHoldRig = rig; ClickEl("ptt", MouseButtons.Left); } return;
                case "ptt-off": StopAllTx("raccourci"); return;
                case "f-up": case "f-down": { long step = 100, sx; string sv = rig.Get("step"); if (sv != null && long.TryParse(sv, out sx)) step = sx; StepFreq(id == "f-up" ? step : -step); return; }
                case "f-up1k": StepFreq(1000); return;
                case "f-down1k": StepFreq(-1000); return;
                case "connect": ToggleConnect(); return;
                case "applock": ToggleAppLock(); return;
                case "log": ShowLog(); return;
                case "contest": ContestButton.Press(); return;
                case "server": ShowServer(); return;
                case "share": ShowShare(); return;
                case "amp": AcomHub.ShowPanel(this, ManageAmp); return;
                case "monitor": ShowMonitor(); return;
                case "alerts": ShowAlerts(); return;
                case "options": ShowOptions(); return;
            }
            if (id.Length < 3 || id[1] != ':') return; string cid = id.Substring(2); char kind = id[0]; Ctl c = cur.Find(cid); if (c == null) return;
            if (kind == 't' || kind == 'a') { ClickEl(cid, MouseButtons.Left); return; }
            if (kind == 'n' || kind == 'p')
            {
                if (IsLocked(cid)) return; Item[] it = c.ItemList; if (it.Length == 0) return; int ci = Item.At(it, rig.Get(cid));
                int n = kind == 'n' ? (ci + 1) % it.Length : (ci <= 0 ? it.Length - 1 : ci - 1); rig.Set(c, it[n].Code);
            }
        }
        protected override void OnKeyUp(KeyEventArgs e) { base.OnKeyUp(e); if (pttHoldKey != Keys.None && (e.KeyCode == pttHoldKey || (e.KeyCode == Keys.ControlKey || e.KeyCode == Keys.ShiftKey || e.KeyCode == Keys.Menu))) ReleasePttHold(); }
        protected override void OnDeactivate(EventArgs e) { base.OnDeactivate(e); VoiceCmd.Left(); if (pttHoldKey != Keys.None) ReleasePttHold(); }
        void ReleasePttHold() { Rig r = pttHoldRig; pttHoldKey = Keys.None; pttHoldRig = null; if (r != null && (r.Tx || r.PttByButton)) r.StopTx(null); }
        protected override bool ProcessCmdKey(ref Message msg, Keys key)
        {
            Control on = Focused(this); if (key == Keys.Escape) StopAllTx("touche Échap");      // avant tout le reste : aussi programme verrouillé, ou quand une liste ou une zone de saisie a le clavier
            if (VoiceCmd.Key(key, (msg.LParam.ToInt64() & 0x1000000L) != 0, (msg.LParam.ToInt64() & 0x40000000L) != 0)) return true;      // ordres parlés : touche tenue pendant que l'opérateur parle
            if (VoiceWatch.Key(key, (msg.LParam.ToInt64() & 0x40000000L) != 0)) return true;      // voix : elle ne fait que lire, ses touches répondent aussi programme verrouillé
            if (VoiceNav.Key(this, key, (msg.LParam.ToInt64() & 0x40000000L) != 0)) return true;      // voix : Tab, + et − (VoiceNav)
            if (AppLocked) return true;      // programme verrouillé : aucune touche du clavier n'agit
            if (!HW.Edit && cur != null && !(on is TextBox) && !(on is KeyBox) && !(on is ComboBox && ((ComboBox)on).DroppedDown)) { string scId = Shortcuts.Find(key, cur); if (scId != null) { if ((msg.LParam.ToInt64() & 0x40000000L) == 0 || scId.StartsWith("f-")) RunShortcut(scId, key); return true; } }   // raccourcis réglés par l'opérateur (Paramètres > Raccourcis)
            if (HW.Edit && placing == null && alStage == 0 && gMode != 1 && gMode != 3 && gMode != 5 && (key & Keys.Control) == 0 && (key & Keys.Alt) == 0 && !(ActiveControl is TextBox) && !(ActiveControl is ComboBox && ((ComboBox)ActiveControl).DroppedDown))
            {
                int st = (key & Keys.Shift) != 0 ? 10 : 1;      // flèches : déplace la sélection d'une unité (Maj = 10), au pixel près
                switch (key & Keys.KeyCode)
                {
                    case Keys.Left: if (Nudge(-st, 0)) return true; break;
                    case Keys.Right: if (Nudge(st, 0)) return true; break;
                    case Keys.Up: if (Nudge(0, -st)) return true; break;
                    case Keys.Down: if (Nudge(0, st)) return true; break;
                }
            }
            if (HW.Edit && placing == null && alStage == 0 && gMode != 1 && gMode != 3 && gMode != 5 && (key & Keys.Control) != 0 && !(ActiveControl is TextBox) && !(ActiveControl is ComboBox && ((ComboBox)ActiveControl).DroppedDown))
            {
                switch (key & Keys.KeyCode)
                {
                    case Keys.A: SelectAllEls(); return true;
                    case Keys.Z: UndoMove(); return true;
                    case Keys.Y: RedoMove(); return true;
                    case Keys.C: ClipCopy(false); return true;
                    case Keys.X: ClipCopy(true); return true;
                    case Keys.V: ClipPaste(); return true;
                    case Keys.PageUp: ZOrder(ZSel(), true); return true;
                    case Keys.PageDown: ZOrder(ZSel(), false); return true;
                }
            }
            if (HW.Edit && key == Keys.Delete && placing == null && HW.Selected != null && !(ActiveControl is TextBox) && !(ActiveControl is ComboBox && ((ComboBox)ActiveControl).DroppedDown)) { DeleteSelected(); return true; }
            if (on is TextBox || on is ComboBox || HW.Edit) return base.ProcessCmdKey(ref msg, key);
            Ctl f = rig.TuneFreq; if (f == null) return base.ProcessCmdKey(ref msg, key); long cf = rig.GetL(f.Id);
            long step = 100; string sv = rig.Get("step"); long sx; if (sv != null && long.TryParse(sv, out sx)) step = sx;
            bool fl = IsLocked(rig.FreqCase(f.Id));      // VFO verrouillé : les flèches ne changent plus la fréquence (Échap reste actif)
            if (fl && (key == Keys.Left || key == Keys.Right || key == Keys.Up || key == Keys.Down)) return true;
            switch (key)
            {
                case Keys.Left: if (cf > 0) rig.Set(f, (cf - step).ToString()); return true;
                case Keys.Right: if (cf > 0) rig.Set(f, (cf + step).ToString()); return true;
                case Keys.Down: if (cf > 0) rig.Set(f, (cf - 1000).ToString()); return true;
                case Keys.Up: if (cf > 0) rig.Set(f, (cf + 1000).ToString()); return true;
                case Keys.Escape: return true;
            }
            return base.ProcessCmdKey(ref msg, key);
        }

        // ============================================================ échelle de la fenêtre (rapport conservé, aucun ascenseur)
        void Relayout()
        {
            int cw = ClientSize.Width, ch = ClientSize.Height; if (cw < 50 || ch < 50 || WindowState == FormWindowState.Minimized) return;
            const int pad = 3; int chFull = ch; ch -= pad;   // 3 px entre la barre de titre et le bandeau
            float s = Math.Min(cw / (float)DesignW, ch / (float)DesignH); int sw = (int)Math.Round(DesignW * s), sh = (int)Math.Round(DesignH * s); if (sw > cw) sw = cw; if (sh > ch) sh = ch;
            stage.SuspendLayout(); T.Scale = s;
            foreach (KeyValuePair<Control, Rectangle> kv in hdr)
            {
                Control c = kv.Key; Rectangle r = kv.Value; c.Bounds = new Rectangle((int)Math.Round(r.X * s), (int)Math.Round(r.Y * s), (int)Math.Round(r.Width * s), (int)Math.Round(r.Height * s));
                c.Font = T.Fn(c is Label && ((Label)c).Font.Bold ? "Segoe UI Semibold" : "Segoe UI", hdrPt[c], FontStyle.Regular);
                DarkCombo dc = c as DarkCombo; if (dc != null) dc.ItemHeight = Math.Max(10, (int)Math.Round(20 * s));
            }
            hdrK = s; StatusRoom();
            // face avant : sous l'en-tête, un panneau par poste affiché ; en mode scindé chacun garde les proportions de l'ensemble
            int hdrH = HW.HeaderH - HW.Shift, bodyH = DesignH - hdrH; int top = (int)Math.Round(hdrH * s);
            // fenêtre plus haute que les proportions de la face : la face s'étire en hauteur (jusqu'à 25 %) au lieu de laisser des bandes vides en haut et en bas
            float by = s; if (split == 0 && !HW.Edit && ch > sh) { by = Math.Min(s * 1.25f, (ch - top) / (float)bodyH); if (by < s) by = s; sh = Math.Min(ch, top + (int)Math.Round(bodyH * by)); }
            Rectangle area = new Rectangle(0, top, sw, Math.Max(10, sh - top));
            List<Sess> vis = new List<Sess>(); vis.Add(act);
            if (split != 0 && sess.Count >= 2 && !HW.Edit) { Sess other = sess[(sess.IndexOf(act) + 1) % sess.Count]; vis.Add(other); if (sess.IndexOf(vis[0]) > sess.IndexOf(vis[1])) vis.Reverse(); }
            foreach (Sess x in sess) x.Pane.Visible = vis.Contains(x);
            for (int k = 0; k < vis.Count; k++)
            {
                Sess x = vis[k]; Rectangle slot = area; float ps = s;
                if (vis.Count == 2)
                {
                    slot = split == 1 ? new Rectangle(area.X + k * (area.Width / 2), area.Y, area.Width / 2, area.Height) : new Rectangle(area.X, area.Y + k * (area.Height / 2), area.Width, area.Height / 2);
                    ps = Math.Min(slot.Width / (float)DesignW, slot.Height / (float)bodyH);
                }
                float pyy = vis.Count == 1 ? by : ps; int pw = (int)Math.Round(DesignW * ps), ph = (int)Math.Round(bodyH * pyy); x.Scale = ps;
                x.Pane.Bounds = new Rectangle(slot.X + (slot.Width - pw) / 2, slot.Y + (slot.Height - ph) / 2, pw, ph);
                if (x.Def != null && x.Def.Key == "ic7760" && x == act && ic != null)
                {   // l'IC-7760 actif : sa fenêtre occupe la zone de la face, sous le bandeau commun
                    foreach (HW w in x.W) w.Visible = false; x.Pane.Visible = false; if (x.Note != null) x.Note.Visible = false;
                    Rectangle rr = x.Pane.Bounds; if (ic.Bounds != rr) ic.Bounds = rr; ic.Visible = true; ic.BringToFront(); continue;
                }
                if (x.Def != null && x.Def.Key == "ic7760")
                {   // l'IC-7760 a sa propre fenêtre (waterfall, vumètres) : en vue scindée on n'affiche pas une fausse face, seulement une explication
                    foreach (HW w in x.W) w.Visible = false;
                    if (x.Note == null) { x.Note = new Label(); x.Note.Dock = DockStyle.Fill; x.Note.TextAlign = ContentAlignment.MiddleCenter; x.Note.ForeColor = T.Dim; x.Note.BackColor = T.Panel; x.Note.Text = "IC-7760 : ce poste a sa propre interface (waterfall, vumètres, commandes) qui ne peut pas être affichée en vue scindée.\n\nCliquez sur « IC-7760 » à droite de « Vue » pour l'afficher en plein écran."; x.Pane.Controls.Add(x.Note); }
                    x.Note.Font = T.Fn("Segoe UI", Math.Max(11f, 14f * ps)); x.Note.Visible = true; x.Note.BringToFront(); continue;
                }
                foreach (HW w in x.W) { w.Scale = ps; w.ScaleY = vis.Count == 1 && by > s ? by : 0; w.ApplyBounds(); }
            }
            if (ic != null && !(act != null && act.Def != null && act.Def.Key == "ic7760")) ic.Visible = false;
            stage.Bounds = new Rectangle((cw - sw) / 2, pad + (by > s ? 0 : (ch - sh) / 2), sw, sh); stage.ResumeLayout(true); Invalidate(true);
        }
        const int MinW = 220;   // largeur mini de la face avant : tout se réduit proportionnellement
        Size FitClient(int w)
        {
            Rectangle wa = Screen.FromControl(this).WorkingArea; Size nc = new Size(Width - ClientSize.Width, Height - ClientSize.Height);
            int maxW = wa.Width - nc.Width, maxH = wa.Height - nc.Height; if (w > maxW) w = maxW; if ((int)(w / Ratio) > maxH) w = (int)(maxH * Ratio); if (w < MinW) w = MinW;
            return new Size(w, (int)Math.Round(w / Ratio));
        }
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        struct RECT { public int Left, Top, Right, Bottom; }
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0214)   // WM_SIZING : conserve le rapport de la fenêtre
            {
                RECT r = (RECT)System.Runtime.InteropServices.Marshal.PtrToStructure(m.LParam, typeof(RECT)); int edge = m.WParam.ToInt32();
                int ncw = Width - ClientSize.Width, nch = Height - ClientSize.Height; int cw = r.Right - r.Left - ncw, ch = r.Bottom - r.Top - nch;
                if (edge == 3 || edge == 6) cw = (int)Math.Round(ch * Ratio); else ch = (int)Math.Round(cw / Ratio);
                if (cw < MinW) { cw = MinW; ch = (int)Math.Round(cw / Ratio); }
                if (edge == 1 || edge == 4 || edge == 7) r.Left = r.Right - (cw + ncw); else r.Right = r.Left + cw + ncw;
                if (edge == 3 || edge == 4 || edge == 5) r.Top = r.Bottom - (ch + nch); else r.Bottom = r.Top + ch + nch;
                System.Runtime.InteropServices.Marshal.StructureToPtr(r, m.LParam, false); m.Result = (IntPtr)1; return;
            }
            base.WndProc(ref m); if (m.Msg == 0x001C) VoiceWatch.Window(this, m);      // la voix dit « HamRadioLink » quand on arrive sur la fenêtre par Alt + Tab
        }

        // ============================================================ réglages mémorisés
        // bandeau de titre noir avec écriture claire (là où se lit le numéro de version) : mode sombre de Windows 10 / 11, puis couleurs exactes sous Windows 11
        [System.Runtime.InteropServices.DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int val, int size);
        public static bool TitleDark { get { return Cfg.GetBool("titre.sombre", true); } }
        public static int TitleBack { get { return Cfg.GetInt("titre.fond", 0x000000); } }       // 0xRRGGBB
        public static int TitleText { get { return Cfg.GetInt("titre.texte", 0xF0F0F0); } }
        static int Ref(int rgb) { return ((rgb >> 16) & 255) | (rgb & 0xFF00) | ((rgb & 255) << 16); }
        public void DarkBar()
        {
            try
            {
                bool w11 = Environment.OSVersion.Version.Build >= 22000, d = TitleDark; int on = d ? 1 : 0;
                if (DwmSetWindowAttribute(Handle, 20, ref on, 4) != 0) DwmSetWindowAttribute(Handle, 19, ref on, 4);
                if (w11) { int bk = d ? Ref(TitleBack) : -1, tx = d ? Ref(TitleText) : -1; DwmSetWindowAttribute(Handle, 35, ref bk, 4); DwmSetWindowAttribute(Handle, 36, ref tx, 4); DwmSetWindowAttribute(Handle, 34, ref bk, 4); }
            }
            catch { }
        }
        void Restore()
        {
            ShareOpts.MigrateGlobal(Cfg.Get("radio", ""));
            LoadLink();
            int w = Cfg.GetInt("w", 0); if (w < MinW) w = (int)Math.Round(DesignW * T.Dpi / 96f * 0.9);
            Size nc = new Size(Width - ClientSize.Width, Height - ClientSize.Height); MinimumSize = new Size(nc.Width + MinW, nc.Height + (int)Math.Round(MinW / Ratio));
            if (WindowState == FormWindowState.Normal && StartPosition != FormStartPosition.Manual) { ClientSize = FitClient(w); CenterToScreen(); }   // Manual : place et taille de la dernière fermeture, déjà mises ; fenêtre déjà agrandie (plein écran) : on ne la remet pas à la taille d'origine, sinon la zone utile ne suit plus la fenêtre
            UpdateCiv(); Relayout(); StartServer(); AutoConnect(); StartupProgs.RunAtStart(); Contest.Active = delegate { return act != null ? act.Rig : null; }; Ft8Soft.Ports = PortsOf; ContestButton.Settings = delegate { Journal.ContestForm.Open(this); }; if (Contest.Allowed && Contest.Shown) ContestButton.Put(true);
        }
        // verrou général : tout le programme est bloqué sauf la touche Lock (rouge quand verrouillé)
        public static bool AppLocked; Btn btnLock;
        void ToggleAppLock() { AppLocked = !AppLocked; ApplyAppLock(); }
        void ApplyAppLock()
        {
            bool l = AppLocked; if (btnLock != null) { btnLock.Checked = l; btnLock.Invalidate(); }
            foreach (Control c in stage.Controls) { bool en = !l || c == btnLock || c == btnLog; if (c.Enabled != en) { c.Enabled = en; c.Invalidate(); } }
            if (ic != null) ic.Enabled = !l;
            foreach (Form f in Application.OpenForms) if (f != this && !(f.GetType().Namespace ?? "").StartsWith("HamRadioLink.Journal")) f.Enabled = !l;      // le journal (LOG) n'est jamais verrouillé
            Text = Text.Replace(" — VERROUILLÉ", "") + (l ? " — VERROUILLÉ" : "");
        }
        // serveur de commande IP (WSJT-X, JTDX, SDRLink…, port 7809)
        CmdServer cmdSrv, cmdSrv2; TciHost tciHost; DdeHrdServer dde; Btn btnSrv, btnLog;
        // Bouton LOG : le journal de trafic (base MariaDB), dans une fenêtre à part ; la fréquence et le mode du VFO en service (A ou B, celui du contact) sont proposés pour un nouveau QSO, et un clic sur un spot règle ce VFO-là.
        void ShowLog() { InitLog(); Journal.Hub.Open(this); }
        void InitLog()
        {
            Journal.RigState.NameFn = delegate { if (ic != null && cur != null && cur.Key == "ic7760") return ic.MainHz > 0 ? "IC-7760" : ""; return act == null ? "" : CmdServer.ModelName(act.Def); };
            Journal.RigState.HzFn = delegate { if (ic != null && cur != null && cur.Key == "ic7760") return ic.MainHz; return act == null ? 0 : act.Rig.ActiveHz; };
            Journal.RigState.HzAFn = delegate { return act == null || (ic != null && cur != null && cur.Key == "ic7760") ? Journal.RigState.Hz : act.Rig.GetL(act.Rig.Vfo("fa")); };
            Journal.RigState.TuneFn = delegate(long hz, string modes)
            {
                try
                {
                    if (Journal.RigState.Enabled && act != null) act.Rig.Spot(hz, modes);      // IC-7760 : par le miroir de sa liaison, sur la bande choisie
                }
                catch { }
            };
            Journal.RigState.TuneBFn = delegate(long hz, string modes)   // double clic sur un indicatif du cluster : VFO B
            {
                try
                {
                    if (!Journal.RigState.Enabled || act == null) return; bool sub = ic != null && cur != null && cur.Key == "ic7760" && ic.CatRig.Sel == 1; act.Rig.Spot(act.Def.Find(sub ? "fa" : act.Rig.Vfo("fb")), hz, modes);      // IC-7760 : « fa » y est la bande choisie, ici SUB
                }
                catch { }
            };
            Journal.Hub.ShowMain = BringBack;
            Journal.Hub.LogClosed = delegate { if (!Visible && !quitting) { quitting = true; Close(); } };
            Journal.RigState.HzBFn = delegate { if (ic != null && cur != null && cur.Key == "ic7760") return ic.SubHz; return act == null ? 0 : act.Rig.GetL(act.Rig.Vfo("fb")); };
            Journal.RigState.ModeFn = delegate { return act == null ? "" : ic != null && cur != null && cur.Key == "ic7760" ? act.Rig.ModeText(ic.MainMode) : act.Rig.ModeName; };
        }
        // un poste lié à un serveur de commande n'est jamais fermé automatiquement (le logiciel client verrait le poste changer)
        Func<IC7760.Rig> IcOf(string cfgKey) { return delegate { return ic != null && Cfg.Get(cfgKey, "") == "ic7760" ? ic.CatRig : null; }; }
        // poste servi aux logiciels (commandes IP, DDE, TCI) : celui choisi ; s'il n'a pas de liaison alors que son jumeau (classique <-> Portable) en a une, c'est le jumeau qui répond
        // (changer de face ne doit pas laisser le logiciel client lire les dernières valeurs d'un poste déconnecté)
        Rig ServerRig(string key, bool orFirst)
        {
            Sess[] all = sess.ToArray(); Sess x = null; foreach (Sess y in all) if (y.Def.Key == key) { x = y; break; }
            if (x != null && !SessConn(x))
                foreach (Sess z in all) { string a = z.Def.Name, b = x.Def.Name; if (z != x && (b == a + " Portable" || a == b + " Portable") && SessConn(z)) return z.Rig; }
            if (x == null && orFirst && all.Length > 0) x = all[0];
            return x != null ? x.Rig : null;
        }
        // ports des serveurs (commande IP, TCI) qui commandent ce poste : le bouton Contest y retrouve le logiciel FT8
        List<int> PortsOf(Rig r)
        {
            List<int> l = new List<int>(); Func<string, bool> mine = delegate(string k) { string v = Cfg.Get(k, ""); return v == r.Def.Key || ServerRig(v, false) == r; }; CmdServer a = cmdSrv, b = cmdSrv2; TciHost t = tciHost;
            if (a != null && mine("srv.radio")) l.Add(a.Port); if (b != null && mine("srv2.radio")) l.Add(b.Port); if (t != null && mine("srv.radio")) l.Add(t.Port); return l;
        }
        bool ServerBound(string key) { return (Cfg.GetBool("srv.on", false) && Cfg.Get("srv.radio", "") == key) || (Cfg.GetBool("srv2.on", false) && Cfg.Get("srv2.radio", "") == key); }
        // Télécommande Android (src\RemoteSrv.cs) : serveur Wi-Fi qui envoie la face avant du poste affiché + le son, et reçoit touchers, PTT et micro du téléphone
        RemoteSrv remote;
        void StartRemote() { StartRemote(0); }
        // port encore tenu par l'ancienne instance qui se ferme (mise à jour, arrêt/marche) : nouvelle tentative chaque seconde pendant 15 s avant d'avertir
        void StartRemote(int attempt)
        {
            if (remote != null) { try { remote.Dispose(); } catch { } remote = null; }
            if (!Cfg.GetBool("remote.on", false)) return;
            string pw = Cfg.Get("remote.pw", ""); if (pw.Length < 6) { CatLog.Event("télécommande", "mot de passe absent ou trop court (6 caractères au moins) : serveur non démarré"); return; }
            try
            {
                RemoteSrv r = new RemoteSrv(this, Cfg.GetInt("remote.port", 7820), pw, Cfg.Get("remote.user", ""), Cfg.GetBool("remote.tls", false) ? Cfg.GetInt("remote.tlsport", 7822) : 0, Cfg.GetBool("remote.tlsonly", false));
                r.GetPane = delegate { if (ic != null && cur != null && cur.Key == "ic7760") return ic.Face; return act != null ? act.Pane : null; }; r.GetRig = delegate { return rig; }; r.GetKey = delegate { return cur != null ? cur.Key : ""; }; r.GetPortrait = delegate { return cur != null && cur.Portrait; };
                r.GetRadios = delegate { List<string[]> l = new List<string[]>(); List<string> ks = new List<string>(); foreach (Sess z in sess.ToArray()) { l.Add(new string[] { z.Def.Key, CmdServer.ModelName(z.Def) }); ks.Add(z.Def.Key); } foreach (RadioDef z in radios) if (!ks.Contains(z.Key) && PortableTwin(z)) l.Add(new string[] { z.Key, CmdServer.ModelName(z) }); return l; };   // 2.09 : postes ouverts, plus le poste « jumeau » (même nom + Portable) de chacun : le bouton Poste du téléphone passe de FTX-1 à FTX-1 Portable
                r.Switch = delegate(string k) { Sess x = sess.Find(delegate(Sess y) { return y.Def.Key == k; }); if (x != null) { if (x != act) Activate(x); return; } RadioDef w = radios.Find(delegate(RadioDef y) { return y.Key == k; }); if (w != null && PortableTwin(w)) OpenRadio(w); };
                r.OpenWin = delegate(string id) { if (id == "ampli") { AcomHub.ShowPanel(this, ManageAmp); return true; } if (id == "cat") { ShowMonitor(); return true; } if (id == "journal") { Journal.App.Init(); if (!Journal.App.Cfg.GetBool("setup.done", false) && Journal.App.Cfg.Get("db.host", "").Length == 0) return false; ShowLog(); return true; } return false; };
                remote = r;
            }
            catch (Exception ex)
            {
                if (attempt < 15 && !IsDisposed) { System.Windows.Forms.Timer rt = new System.Windows.Forms.Timer(); rt.Interval = 1000; rt.Tick += delegate { rt.Stop(); rt.Dispose(); if (!IsDisposed && remote == null) StartRemote(attempt + 1); }; rt.Start(); return; }
                MessageBox.Show(this, "Télécommande Android impossible : " + ex.Message + "\n\n(un autre programme occupe-t-il déjà ce port ?)", "Télécommande Android", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        public string RemoteState() { return remote == null ? "Télécommande Android arrêtée." : "Télécommande Android : " + (remote.Port > 0 ? "port " + remote.Port : "") + (remote.TlsPort > 0 ? " TLS " + remote.TlsPort : "") + " — " + remote.Clients + " téléphone(s) connecté(s)" + (RemoteSrv.Keyed ? ", ÉMISSION en cours" : "") + "."; }
        void StartServer()
        {
            if (cmdSrv != null) { cmdSrv.Dispose(); cmdSrv = null; } if (cmdSrv2 != null) { cmdSrv2.Dispose(); cmdSrv2 = null; }
            StartRemote(); NoIp.Start();
            if (dde != null) { try { dde.Dispose(); } catch { } dde = null; }
            if (Cfg.GetBool("dde.on", false)) { try { dde = new DdeHrdServer(delegate { return ServerRig(Cfg.Get("srv.radio", ""), true); }); } catch (Exception ex) { MessageBox.Show(this, "Serveur DDE HRD impossible : " + ex.Message, "Serveur de commande"); } }
            if (Cfg.GetBool("srv.on", false) && Cfg.Get("srv.radio", "").Length == 0 && sess.Count > 0) { Cfg.Set("srv.radio", sess[0].Def.Key); Cfg.Save(); }      // le premier serveur est lié à UN poste, mémorisé
            if (btnSrv != null) { btnSrv.Checked = false; btnSrv.Invalidate(); }
            CmdServersUp(0);
        }
        // démarre les serveurs de commande ; port encore occupé (typiquement l'ancienne instance qui se ferme pendant une mise à jour) : nouvelle tentative chaque seconde pendant 15 s avant d'avertir
        void CmdServersUp(int attempt)
        {
            try
            {
                if (cmdSrv != null) { cmdSrv.Dispose(); cmdSrv = null; } if (cmdSrv2 != null) { cmdSrv2.Dispose(); cmdSrv2 = null; }
                // le premier serveur reste sur le PREMIER poste ouvert ; le second serveur (autre port) pilote le poste choisi dans la fenêtre Serveur
                if (Cfg.GetBool("srv.on", false)) cmdSrv = new CmdServer(delegate { return ServerRig(Cfg.Get("srv.radio", ""), false); }, Cfg.GetInt("srv.port", 7809), Cfg.GetBool("srv.net", false));
                if (cmdSrv != null) cmdSrv.IcRig = IcOf("srv.radio");
                if (Cfg.GetBool("srv2.on", false)) { string key = Cfg.Get("srv2.radio", ""); cmdSrv2 = new CmdServer(delegate { return ServerRig(key, false); }, Cfg.GetInt("srv2.port", 7810), Cfg.GetBool("srv.net", false)); cmdSrv2.IcRig = IcOf("srv2.radio"); }
                TciUp();
                if (btnSrv != null) { btnSrv.Checked = cmdSrv != null || cmdSrv2 != null; btnSrv.Invalidate(); }
            }
            catch (Exception ex)
            {
                if (cmdSrv != null) { try { cmdSrv.Dispose(); } catch { } cmdSrv = null; } if (cmdSrv2 != null) { try { cmdSrv2.Dispose(); } catch { } cmdSrv2 = null; }
                if (attempt < 15 && !IsDisposed) { System.Windows.Forms.Timer rt = new System.Windows.Forms.Timer(); rt.Interval = 1000; rt.Tick += delegate { rt.Stop(); rt.Dispose(); if (!IsDisposed) CmdServersUp(attempt + 1); }; rt.Start(); return; }
                string who = PortOwners(); MessageBox.Show(this, "Serveur de commande impossible : " + ex.Message + (who.Length > 0 ? "\n" + who : "") + "\n(un autre programme occupe-t-il déjà ce port ?)", "Serveur de commande", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        // serveur TCI (TciHost) : pilote le poste du premier serveur ; un port occupé est signalé sans bloquer les autres serveurs
        void TciUp()
        {
            if (tciHost != null) { try { tciHost.Dispose(); } catch { } tciHost = null; }
            if (!Cfg.GetBool("tci.on", false)) return;
            try
            {
                TciHost h = new TciHost(delegate { return ServerRig(Cfg.Get("srv.radio", ""), true); }, Cfg.GetInt("tci.port", 41002), Cfg.GetBool("tci.net", false));
                h.AllowTuning = Cfg.GetBool("tci.tune", true); h.AllowPtt = Cfg.GetBool("tci.ptt", true); h.AllowPower = Cfg.GetBool("tci.power", false); h.AllowVolume = Cfg.GetBool("tci.volume", false); h.AllowRxAudio = Cfg.GetBool("tci.rx", true); h.AllowTxAudio = Cfg.GetBool("tci.tx", false); h.Start(); tciHost = h;
            }
            catch (Exception ex) { CatLog.Event("TCI", "serveur TCI impossible : " + ex.Message); MessageBox.Show(this, "Serveur TCI impossible : " + ex.Message + "\n(un autre programme occupe-t-il déjà le port " + Cfg.GetInt("tci.port", 41002) + " ?)", "Serveur TCI", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        }
        // qui occupe les ports des serveurs de commande ? (netstat -ano : port en écoute -> PID -> nom du programme) ; texte vide si inconnu
        string PortOwners()
        {
            try
            {
                List<int> ports = new List<int>(); if (Cfg.GetBool("srv.on", false)) ports.Add(Cfg.GetInt("srv.port", 7809)); if (Cfg.GetBool("srv2.on", false)) ports.Add(Cfg.GetInt("srv2.port", 7810));
                System.Diagnostics.ProcessStartInfo psi = new System.Diagnostics.ProcessStartInfo("netstat.exe", "-ano -p TCP"); psi.CreateNoWindow = true; psi.UseShellExecute = false; psi.RedirectStandardOutput = true;
                string o; using (System.Diagnostics.Process pr = System.Diagnostics.Process.Start(psi)) { o = pr.StandardOutput.ReadToEnd(); pr.WaitForExit(4000); }
                StringBuilder sb = new StringBuilder(); int me = System.Diagnostics.Process.GetCurrentProcess().Id;
                foreach (string ln in o.Split('\n'))
                {
                    string[] f = ln.Split(new[] { ' ', '\t', '\r' }, StringSplitOptions.RemoveEmptyEntries); int pid, pt;
                    if (f.Length < 5 || f[3] != "LISTENING" || !int.TryParse(f[4], out pid) || f[1].LastIndexOf(':') < 0 || !int.TryParse(f[1].Substring(f[1].LastIndexOf(':') + 1), out pt) || !ports.Contains(pt) || pid == me) continue;
                    string nm = "?"; try { nm = System.Diagnostics.Process.GetProcessById(pid).ProcessName; } catch { }
                    sb.Append("Le port ").Append(pt).Append(" est occupé par « ").Append(nm).Append(" » (PID ").Append(pid).Append(nm.StartsWith("HamRadioLink", StringComparison.OrdinalIgnoreCase) ? ") : une autre instance de HamRadioLink est encore ouverte, fermez-la.\n" : ").\n");
                }
                return sb.ToString().Trim();
            }
            catch { return ""; }
        }
        void ShowServer()
        {
            ServerDlg.State = delegate
            {
                string a = cmdSrv == null ? "Serveur 1 arrêté." : "Serveur 1 (" + (sess.Count > 0 ? CmdServer.ModelName(sess[0].Def) : "") + ") : port " + cmdSrv.Port + " — " + cmdSrv.Clients + " logiciel(s) connecté(s), " + cmdSrv.Commands + " commande(s).";
                if (cmdSrv2 != null) a += "\nServeur 2 (" + Cfg.Get("srv2.radio", "?") + ") : port " + cmdSrv2.Port + " — " + cmdSrv2.Clients + " logiciel(s) connecté(s), " + cmdSrv2.Commands + " commande(s).";
                return a;
            };
            ServerDlg.RemState = delegate { return RemoteState(); };
            ServerDlg.TciState = delegate { return tciHost == null ? "Serveur TCI arrêté." : "Serveur TCI : port " + tciHost.Port + " — " + tciHost.ClientCount + " logiciel(s) connecté(s), " + tciHost.Commands + " commande(s)."; };
            ServerDlg.First = sess.Count > 0 ? sess[0].Def.Key : ""; ServerDlg.Others = new List<string[]>(); ServerDlg.AllRadios = new List<string[]>(); foreach (RadioDef rd in radios) ServerDlg.AllRadios.Add(new string[] { rd.Key, CmdServer.ModelName(rd) });
            foreach (Sess z in sess) ServerDlg.Others.Add(new string[] { z.Def.Key, CmdServer.ModelName(z.Def) });
            using (ServerDlg d = new ServerDlg()) { if (d.ShowDialog(this) == DialogResult.OK) StartServer(); }
        }
        bool quitting; bool skipViewWarn;
        public bool CanQuitForUpdate() { try { return Settle(); } catch { return true; } }
        public void QuitForUpdate() { quitting = true; Close(); }
        // Paramètres > Mise à jour > Vérifier : la réponse d'Internet est attendue hors du fil de l'affichage
        bool looking;
        public void UpdateNow()
        {
            if (looking) return; looking = true; Updater.Disabled = false; Action<bool> wait = delegate(bool w) { UseWaitCursor = w; if (optDlg != null && !optDlg.IsDisposed) optDlg.UseWaitCursor = w; }; wait(true);
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                string err; Updater.Info i = Updater.Check(out err);
                try { BeginInvoke((Action)delegate { looking = false; wait(false); if (i == null) MessageBox.Show(this, err, "Mise à jour"); else if (!Updater.IsNewer(i)) MessageBox.Show(this, "Vous avez la dernière version (" + MainForm.Version + ").", "Mise à jour"); else Updater.Propose(this, i, false); }); } catch { }
            });
        }
        // Télécommande fermée, journal resté ouvert : tous les postes sont déconnectés, et le restent quand elle revient
        void DisconnectForHide()
        {
            wantConn = handoverTo = null; foreach (Sess s in sess.ToArray()) { try { if (s.Rig.Link != null) s.Rig.Disconnect(); } catch { } s.Port = null; s.Shares = false; }
            try { if (ic != null && ic.IsConnected) ic.ConnectToggle(); } catch { } btnConnect.Checked = false; btnConnect.Text = "CONNECTER"; UpdateSessUi();
        }
        // Rappelle la télécommande masquée (clic sur le journal, ou second lancement du programme).
        public void BringBack() { if (quitting) return; Journal.RigState.Enabled = true; Show(); if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal; Activate(); }
        // place et taille de la fenêtre, pour la rouvrir au même endroit
        void SavePlace()
        {
            try { Rectangle wb = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds; if (wb.Width >= 400 && wb.Height >= 300) { Cfg.SetInt("win.x", wb.X); Cfg.SetInt("win.y", wb.Y); Cfg.SetInt("win.w", wb.Width); Cfg.SetInt("win.h", wb.Height); } Cfg.SetBool("win.max", WindowState == FormWindowState.Maximized); try { Cfg.Set("win.screen", Screen.FromControl(this).DeviceName); } catch { } Cfg.Save(); } catch { }
        }
        void OnClosing(object s, FormClosingEventArgs e)
        {
            if (!importing) SavePlace(); bool user = e.CloseReason == CloseReason.UserClosing;
            // Journal ouvert : fermer la télécommande la masque seulement ; le programme s'arrête à la fermeture du journal.
            if (!quitting && user && Journal.Hub.IsOpen)
            {
                e.Cancel = true; Journal.RigState.Enabled = false; StopAllTx("fenêtre du poste fermée"); DisconnectForHide(); Hide();
                Journal.Hub.ShowMain = BringBack;
                Journal.Hub.LogClosed = delegate { if (!Visible && !quitting) { quitting = true; Close(); } };
                return;
            }
            // les questions d'abord, pendant que tout marche encore : « Annuler » ne change rien
            bool stay = AppLocked && user && !importing && MessageBox.Show(this, "Le programme est verrouillé (touche Lock). Quitter quand même ?", "Verrouillé", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes;
            if (!stay && !importing) { try { stay = !Settle(user); } catch { } }
            if (stay) { e.Cancel = true; quitting = Program.Again = false; if (!Visible) BringBack(); return; }
            quitting = true; StopAllTx("fermeture du programme"); timer.Stop();      // l'émission avant tout le reste : la suite peut durer (sauvegarde du journal)
            try { if (remote != null) { remote.Dispose(); remote = null; } } catch { }
            if (!importing) try { SaveLink(); if (HW.Edit) cur.SaveCat(); Cfg.SetInt("w", ClientSize.Width); Cfg.Set("radio", cur.Key); Cfg.Save(); } catch { }
            try { Contest.LeaveAll(); ContestButton.Put(false); } catch { }      // « Prio Phone » : réglages d'avant remis pendant que la liaison est encore ouverte
            try { RxAudio.Shutdown(sess.ConvertAll(delegate(Sess x) { return x.Rig; })); } catch { }   // volume du poste rétabli, écoutes arrêtées
            try { if (ic != null) ic.Shutdown(); } catch { } foreach (Sess x in sess) try { x.Rig.Disconnect(); } catch { }
            try { AcomHub.Shutdown(); } catch { } Cfg.Flush(); Hide(); try { Journal.Hub.Shutdown(e.CloseReason == CloseReason.WindowsShutDown); } catch { }
            try { foreach (Form of in new List<Form>(Application.OpenForms.Cast<Form>())) if (of != this && !of.IsDisposed && !(of.GetType().Namespace ?? "").EndsWith("Journal")) of.Close(); } catch { }   // fenêtres encore ouvertes (saisies, réglages… ; jamais le journal) : elles se ferment avec le programme, aucune ne le retient
            Cfg.Flush();
        }

        // ============================================================ essais automatiques (captures d'écran)
        public void AutoStart(string how, string radio)
        {
            if (radio != null) for (int i = 0; i < radios.Count; i++) if (radios[i].Key == radio) cbRadio.SelectedIndex = i;
            if (ic != null) { if (how == "virtual") ic.AutoStart("virtual"); return; }
            if (how == "virtual") { IfaceSet(2); ToggleConnect(); }
        }
        public void ShotAndExit(string path, int ms, string actions)
        {
            System.Windows.Forms.Timer t = new System.Windows.Forms.Timer(); t.Interval = Math.Max(800, ms);
            if (actions != null && actions.Length > 0) { System.Windows.Forms.Timer a = new System.Windows.Forms.Timer(); a.Interval = Math.Max(400, ms / 2); a.Tick += delegate { a.Stop(); TestActions(actions); }; a.Start(); }
            t.Tick += delegate
            {
                t.Stop();
                try { using (Bitmap b = new Bitmap(Width, Height)) { if (Environment.GetEnvironmentVariable("HRL_SCREEN") == "1") { Activate(); Application.DoEvents(); using (Graphics sg = Graphics.FromImage(b)) sg.CopyFromScreen(Left, Top, 0, 0, b.Size); } else { DrawToBitmap(b, new Rectangle(0, 0, b.Width, b.Height)); ShotFix.Paint(this, stage, b); } b.Save(path, System.Drawing.Imaging.ImageFormat.Png); } ShotEditor(path); } catch (Exception ex) { System.IO.File.WriteAllText(path + ".err", ex.ToString()); }
                if (!keepOpen) Close();
            };
            t.Start();
        }
        Form shotEd; bool keepOpen;
        // Essai (--shot=…,echap) : Échap coupe l'émission quand une liste a le clavier et quand le programme est verrouillé ; PTT tenu au clavier, relâché après un changement de poste. Résultat dans <données>\echap.txt
        void EscapeTest()
        {
            string lg = System.IO.Path.Combine(Cfg.Dir ?? ".", "echap.txt"); Rig one = rig; Ctl p = cur.Find("ptt"); int step = 0; Action<string> say = delegate(string t) { System.IO.File.AppendAllText(lg, t + "\r\n"); };
            Func<bool> tx = delegate { return ic != null ? ic.CatRig.Ptt : one.Tx; }; Action on = delegate { if (ic != null) ic.CatRig.SetPtt(true); else one.Set(p, p.OnSend); };
            Action<Control> esc = delegate(Control c) { Message m = Message.Create(c.Handle, 0x100, (IntPtr)27, IntPtr.Zero); c.PreProcessMessage(ref m); };      // même chemin qu'une vraie touche
            System.Windows.Forms.Timer q = new System.Windows.Forms.Timer(); q.Interval = 700;
            q.Tick += delegate
            {
                if (step == 0 && ic == null && (!one.Connected || one.Loading)) return;      // le poste simulé n'a pas fini d'être lu
                switch (step++)
                {
                    case 0: ActiveControl = cbRadio; on(); break;
                    case 1: say("liste : émission " + tx()); esc(cbRadio); break;
                    case 2: say("liste, après Échap : émission " + tx()); ((INavFace)this).NavFocus(); on(); break;
                    case 3: say("face : émission " + tx()); esc(ic != null ? (Control)ic : this); break;
                    case 4: say("face, après Échap : émission " + tx()); on(); break;
                    case 5: ToggleAppLock(); say("verrouillé : émission " + tx()); esc(this); break;
                    case 6: say("verrouillé, après Échap : émission " + tx()); ToggleAppLock(); if (ic != null) { q.Stop(); say("fin"); } else RunShortcut("ptt-hold", Keys.F8); break;
                    case 7: say("PTT tenu : émission " + one.Tx); cbRadio.SelectedIndex = radios.FindIndex(delegate(RadioDef r) { return r.Key == (one.Def.Key == "ftdx10" ? "ft991a" : "ftdx10"); }); break;
                    case 8: say("autre poste choisi (" + cur.Key + ") : émission " + one.Tx); OnKeyUp(new KeyEventArgs(Keys.F8)); break;
                    case 9: say("touche relâchée : émission " + one.Tx); say("fin"); q.Stop(); break;
                }
            }; q.Start();
        }
        // Essai réel en émission (--shot=…,rostx) : TUNE sur le poste connecté, alerte ROS à seuil bas, puissance réduite puis rétablie ; journal dans <données>\rostx.txt
        void RosTxTest()
        {
            if (rig.Link == null) ToggleConnect();
            System.Windows.Forms.Timer w = new System.Windows.Forms.Timer(); w.Interval = 6000; w.Tick += delegate { w.Stop(); RosTxRun(); }; w.Start();
        }
        string rosOrig;
        void RosTxRun()
        {
            string log = System.IO.Path.Combine(Cfg.Dir ?? ".", "rostx.txt"); Action<string> L = delegate(string s) { try { System.IO.File.AppendAllText(log, DateTime.Now.ToString("HH:mm:ss.fff ") + s + "\r\n"); } catch { } };
            Ctl pc = RosGuard.PowerCtl(rig);
            if (!rig.Connected || pc == null) { L("ARRÊT : poste non connecté (" + rig.Status + ") ou sans réglage de puissance"); return; }
            string p0 = rosOrig ?? rig.Get(pc.Id); int pv; if (rig.Link != null && rig.Link.Name.ToLower().Contains("virtuel")) { L("ARRÊT : liaison virtuelle, pas le vrai poste"); return; }
            string cu = rig.Get(pc.Id); if (!int.TryParse(cu, out pv)) { L("ARRÊT : puissance illisible"); return; }
            if (pv > 25) { if (rosOrig != null) { L("ARRÊT sécurité : puissance " + cu + " toujours > 25, rétablissement " + rosOrig); rig.Set(pc, rosOrig); rosOrig = null; return; } rosOrig = p0; L("puissance réglée " + p0 + " : ramenée à 10 pour l'essai (rétablie à la fin)"); rig.Set(pc, "10"); System.Windows.Forms.Timer w2 = new System.Windows.Forms.Timer(); w2.Interval = 2500; w2.Tick += delegate { w2.Stop(); RosTxRun(); }; w2.Start(); return; }
            Cfg.SetBool("ros.on", true); Cfg.SetInt("ros.seuil", 110); Cfg.SetInt("ros.delai", 0); Cfg.SetBool("ros.chute", true); Cfg.SetInt("ros.pct", 50); Cfg.SetInt("ros.eteint", 2000); Cfg.SetBool("ros.garder", false); Cfg.SetInt("tune.duree", 14); Cfg.SetBool("tune.vox", true);
            L("avant : poste=" + cur.Key + " vsnow=" + rig.VsNow() + " fa=" + rig.Get("fa") + " pwr=" + p0 + " swr=" + rig.Get("swr") + " ros=" + RosGuard.Ratio(rig).ToString("0.00"));
            TuneMic.Toggle(rig); int n = 0, n0 = -1; System.Windows.Forms.Timer t = new System.Windows.Forms.Timer(); t.Interval = 400;
            t.Tick += delegate
            {
                n++; L("t=" + n + " tx=" + rig.Tx + " tune=" + TuneMic.ActiveFor(rig) + " swr=" + rig.Get("swr") + " ros=" + RosGuard.Ratio(rig).ToString("0.00") + " pwr=" + rig.Get(pc.Id) + " alarme=" + RosGuard.Alarming);
                if (RosGuard.Alarming && n0 < 0) { n0 = n; L("ALARME déclenchée"); }
                bool end = (n0 >= 0 && !RosGuard.Alarming) || n > 70 || (n0 < 0 && !TuneMic.ActiveFor(rig) && n > 3);
                if (!end) return; t.Stop(); RosGuard.Stop(true); TuneMic.Stop("essai terminé"); if (rosOrig != null) { System.Windows.Forms.Timer rt = new System.Windows.Forms.Timer(); rt.Interval = 1500; rt.Tick += delegate { rt.Stop(); rig.Set(pc, rosOrig); L("puissance remise à " + rosOrig); }; rt.Start(); }
                int fc = 0; System.Windows.Forms.Timer f = new System.Windows.Forms.Timer(); f.Interval = 3000; f.Tick += delegate { fc++; L("après +" + (3 * fc) + " s : tx=" + rig.Tx + " pwr=" + rig.Get(pc.Id) + " (avant : " + p0 + ") " + (rig.Get(pc.Id) == p0 ? "RÉTABLIE" : "DIFFÉRENTE")); if (fc >= 4) f.Stop(); }; f.Start();
            };
            t.Start();
        }
        void TestActions(string actions)
        {
            foreach (string a in actions.Split('+'))
            {
                switch (a)
                {
                    case "vfodial":
                        {   // essai : molette sur le VFO A, clic dans la fenêtre du VFO B (choix du VFO), molette ; elle doit faire bouger le VFO choisi. FTdx101 : VC-TUNE en plus
                            string lg = System.IO.Path.Combine(Cfg.Dir ?? ".", "vfodial.txt"); HDial dw = null; HFreq hb = null; foreach (HW w in widgets) { if (w is HDial) dw = (HDial)w; if (w is HFreq && w.Def.Id == "fb") hb = (HFreq)w; }
                            if (dw == null || hb == null) { System.IO.File.WriteAllText(lg, "pas de molette ou de case SUB"); break; }
                            int step = 0; System.Windows.Forms.Timer q = new System.Windows.Forms.Timer(); q.Interval = 1200;
                            q.Tick += delegate
                            {
                                System.IO.File.AppendAllText(lg, "etape " + step + " vs=" + rig.Get("vs") + " txsel=" + rig.Get("txsel") + " vsnow=" + rig.VsNow() + " fa=" + rig.Get("fa") + " fb=" + rig.Get("fb") + " vct=" + rig.Get("vct") + " vct2=" + rig.Get("vct2") + "\r\n");
                                if (step == 1) dw.TestBump(10); if (step == 2) hb.TestClick(); if (step == 4) dw.TestBump(10); if (step == 3) foreach (string vc in new string[] { "vct", "vct2" }) if (cur.Find(vc) != null) rig.Set(cur.Find(vc), "1");
                                step++; if (step > 6) q.Stop();
                            }; q.Start();
                        }
                        break;
                    case "spot":
                        {   // essai : clics sur des spots du cluster, tels que le journal les demande : VFO A en service, puis clic dans la fenêtre du VFO B, puis double clic, puis retour au VFO A ; à chaque étape, ce que le journal propose
                            string lg = System.IO.Path.Combine(Cfg.Dir ?? ".", "spot.txt"); InitLog(); HFreq[] h = new HFreq[2]; foreach (HW w in widgets) { HFreq x = w as HFreq; if (x != null && x.Def.Id == "fa") h[0] = x; if (x != null && x.Def.Id == "fb") h[1] = x; } int step = 0; System.Windows.Forms.Timer q = new System.Windows.Forms.Timer(); q.Interval = 1300;
                            Action<string> say = delegate(string t) { System.IO.File.AppendAllText(lg, t + " : journal " + Journal.RigState.Hz + " " + Journal.RigState.Mode + " ; VFO A " + Journal.RigState.HzA + ", B " + Journal.RigState.HzB + " ; en service " + (rig.VsNow() ?? "?") + ", molette " + (rig.TuneFreq != null ? rig.TuneFreq.Id : "?") + "\r\n"); };
                            bool own = ic != null && cur.Key == "ic7760"; q.Tick += delegate
                            {
                                if (step == 0 && !own && (rig.Loading || rig.GetL("fa") <= 0)) return; switch (step++)
                                {
                                    case 0: say("départ"); Journal.RigState.TuneFn(14025000, "CW"); break; case 1: say("spot 14025 CW"); if (own) ic.CatRig.SelectRx(1); else if (h[1] != null) h[1].TestClick(); break;
                                    case 2: say("clic dans la fenêtre B"); Journal.RigState.TuneFn(7030000, "CW"); break; case 3: say("spot 7030 CW"); Journal.RigState.TuneFn(7100000, "LSB"); break; case 4: say("spot 7100 LSB"); Journal.RigState.TuneBFn(21025000, "CW"); break;
                                    case 5: say("double clic 21025 CW"); if (own) ic.CatRig.SelectRx(0); else if (h[0] != null) h[0].TestClick(); break; case 6: say("clic dans la fenêtre A"); Journal.RigState.TuneFn(14200000, "USB"); break; case 7: say("spot 14200 USB"); q.Stop(); break;
                                }
                            }; q.Start();
                        }
                        break;
                    case "aide": case "aideconf":
                        {   // photo d'une fenêtre d'aide, à sa taille
                            HelpForm hf = null; if (a == "aide") { ShowHelp(); foreach (Form x in Application.OpenForms) if (x is HelpForm) hf = (HelpForm)x; } else { hf = EditHelp(); hf.Show(this); } System.Windows.Forms.Timer q = new System.Windows.Forms.Timer(); q.Interval = 1500; q.Tick += delegate { q.Stop(); if (hf == null) return; Journal.Ui.Snap(hf, System.IO.Path.Combine(Cfg.Dir ?? ".", "aide.png")); System.IO.File.WriteAllText(System.IO.Path.Combine(Cfg.Dir ?? ".", "aide.txt"), hf.Text + " : " + hf.Bounds + ", écran " + Screen.FromControl(hf).WorkingArea + ", bloque le programme : " + hf.Modal); }; q.Start();
                        }
                        break;
                    case "g90dial":
                        {   // essai de la molette du G90 : VFO A actif puis VFO B actif, la molette doit faire bouger le VFO actif seulement
                            string lg = System.IO.Path.Combine(Cfg.Dir ?? ".", "g90dial.txt"); HDial dw = null; foreach (HW w in widgets) if (w is HDial) dw = (HDial)w; Ctl sw = cur.Find("swap"); if (dw == null || sw == null) { System.IO.File.WriteAllText(lg, "pas de molette ou de touche A/B"); break; }
                            int step = 0; System.Windows.Forms.Timer q = new System.Windows.Forms.Timer(); q.Interval = 1200;
                            q.Tick += delegate
                            {
                                string st = "etape " + step + " B=" + rig.G90B + " fa(selectionne)=" + rig.Get("fa") + " fb(autre)=" + rig.Get("fb") + "\r\n"; Message km = new Message();
                                if (step == 1 || step == 4) dw.TestBump(10); if (step == 2) rig.Set(sw, ""); if (step == 5) RunShortcut("f-up1k", Keys.None); if (step >= 6) ActiveControl = null; if (step == 6) ProcessCmdKey(ref km, Keys.Up); if (step == 7) ProcessCmdKey(ref km, Keys.Left);
                                System.IO.File.AppendAllText(lg, st); step++; if (step > 8) q.Stop();
                            }; q.Start();
                        }
                        break;
                    case "amp0": case "amp1": case "amp2": case "amp0tx": case "amp1tx": case "amp2tx":
                        {   // essai du panneau de l'ampli avec l'ampli simule : capture du panneau seul dans amp_<n>.png
                            int pm = a[3] - '0'; bool tx = a.EndsWith("tx"); AcomCfg.Type = Environment.GetEnvironmentVariable("HRL_AMP") ?? "ACOM500S"; AcomCfg.FollowBand = Environment.GetEnvironmentVariable("HRL_FOLLOW") == "1"; AcomCfg.GuardOn = false; AcomCfg.Com = AcomLink.SimName; AcomCfg.Panel = pm; AcomCfg.KeepOnTop = false;
                            AcomHub.ShowPanel(this, ManageAmp); AcomForm pf = AcomHub.Panel; if (pf == null) break;
                            pf.Location = new Point(40, 40);
                            System.Windows.Forms.Timer q = new System.Windows.Forms.Timer(); q.Interval = 1800; int st = 0;
                            q.Tick += delegate
                            {
                                st++;
                                if (st == 1 && AcomHub.Link != null) { AcomLink lk = AcomHub.Link; lk.Operate(); AcomSimPort sp = lk.Port as AcomSimPort; if (sp != null) { sp.AutoTx = false; sp.ForceTx = tx; } }
                                if (st == 3) { q.Stop(); try { using (Bitmap bm = new Bitmap(pf.Width, pf.Height)) { pf.DrawToBitmap(bm, new Rectangle(0, 0, bm.Width, bm.Height)); bm.Save(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "amp_" + a.Substring(3) + ".png"), System.Drawing.Imaging.ImageFormat.Png); } } catch (Exception ex) { System.IO.File.WriteAllText(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "amp_err.txt"), ex.ToString()); } }
                            }; q.Start();
                        }
                        break;
                    case "comview": IfaceSet(0); UpdateIface(); break;
                    case "knsview": IfaceSet(4); UpdateIface(); break;
                    case "ampoff": case "ampinfo": case "ampmgr":
                        {   // essai des fenetres non bloquantes de l'ampli : captures amp_off.png, amp_info.png, amp_mgr.png
                            AcomCfg.Type = "ACOM500S"; AcomCfg.Com = AcomLink.SimName; AcomCfg.Panel = 1; AcomCfg.KeepOnTop = false;
                            AcomHub.ShowPanel(this, ManageAmp); AcomForm pf = AcomHub.Panel; if (pf == null) { System.IO.File.WriteAllText(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "amp_err.txt"), "pf null prof=" + AcomCfg.Prof + " type=" + AcomCfg.Type + " com=" + AcomCfg.Com); break; } pf.Location = new Point(40, 40); string an = a;
                            System.Windows.Forms.Timer q = new System.Windows.Forms.Timer(); q.Interval = 1500; int st = 0;
                            q.Tick += delegate
                            {
                                st++;
                                if (st == 1) { if (AcomHub.Link != null) AcomHub.Link.Operate(); }
                                if (st == 2) { if (an == "ampoff") { pf.Press("off"); } else if (an == "ampinfo") pf.Press("info"); else { try { ManageAmp(); } catch (Exception ex) { System.IO.File.WriteAllText(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "amp_err.txt"), ex.ToString()); } } }
                                if (st == 3) { pf.Press("noop"); this.Text += " [ok:fenetre principale encore active=" + this.Enabled + "]"; }
                                if (st == 4)
                                {
                                    q.Stop(); Form tgt = pf; if (an == "ampinfo") foreach (Form f in Application.OpenForms) if (f is AcomInfoForm) tgt = f; if (an == "ampmgr") foreach (Form f in Application.OpenForms) if (f is AcomManagerForm) tgt = f;
                                    try { using (Bitmap bm = new Bitmap(tgt.Width, tgt.Height)) { tgt.DrawToBitmap(bm, new Rectangle(0, 0, bm.Width, bm.Height)); bm.Save(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "amp_" + an.Substring(3) + ".png"), System.Drawing.Imaging.ImageFormat.Png); } System.IO.File.WriteAllText(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "amp_" + an.Substring(3) + ".txt"), "principale.Enabled=" + this.Enabled + " panneau.Enabled=" + pf.Enabled + " modal=" + (Form.ActiveForm != null)); } catch { }
                                }
                            }; q.Start();
                        }
                        break;
                    case "optcol": case "ampcol":
                        {   // couleurs de l'ampli : page des parametres (haut puis bas) ou panneau avec des couleurs changees
                            string an = a; AcomCfg.Type = "ACOM500S"; AcomCfg.Com = AcomLink.SimName; AcomCfg.Panel = 2; AcomCfg.KeepOnTop = false;
                            if (an == "ampcol") { AcomColors.Set(7, Color.FromArgb(60, 200, 255)); AcomColors.Set(2, Color.FromArgb(150, 200, 150)); AcomColors.Set(0, Color.FromArgb(10, 10, 40)); AcomColors.Set(12, Color.FromArgb(120, 40, 120)); AcomHub.ShowPanel(this, ManageAmp); if (AcomHub.Panel != null) AcomHub.Panel.Location = new Point(40, 40); }
                            else { ShowOptions(); optDlg.Location = new Point(40, 40); }
                            System.Windows.Forms.Timer q = new System.Windows.Forms.Timer(); q.Interval = 1600; int st = 0;
                            q.Tick += delegate
                            {
                                st++;
                                if (st == 1 && an == "ampcol" && AcomHub.Link != null) { AcomHub.Link.Operate(); AcomSimPort sp = AcomHub.Link.Port as AcomSimPort; if (sp != null) { sp.AutoTx = false; sp.ForceTx = true; } }
                                if (st == 2 || st == 3)
                                {
                                    Form tgt = an == "ampcol" ? (Form)AcomHub.Panel : optDlg; if (tgt == null) return; if (an == "optcol" && st == 3) optDlg.TestScroll(520); if (an == "optcol" && st == 1 && Environment.GetEnvironmentVariable("HRL_OPTPAGE") != null) optDlg.TestPage(int.Parse(Environment.GetEnvironmentVariable("HRL_OPTPAGE")));
                                    try { using (Bitmap bm = new Bitmap(tgt.Width, tgt.Height)) { tgt.DrawToBitmap(bm, new Rectangle(0, 0, bm.Width, bm.Height)); bm.Save(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "col_" + an.Substring(0, 3) + st + ".png"), System.Drawing.Imaging.ImageFormat.Png); } } catch { }
                                    if (st == 3) q.Stop();
                                }
                            }; q.Start();
                        }
                        break;
                    case "icmon": if (ic != null) ic.ShowMon(); break;
                    case "icopt": if (ic != null) ic.Test("optshot"); break;
                    case "pw2": case "pw2mgr":
                        {   // IC-PW2 simule : panneau (OPERATE, accord fini, emission 1 kW) ou fenetre de gestion, captures pw2_*.png dans le dossier de l'exe
                            string an = a; AcomCfg.Type = Pw2Cfg.Key; Pw2Cfg.Host = Pw2Link.SimName; Pw2Cfg.Supply230 = true; AcomCfg.KeepOnTop = false;
                            if (an == "pw2mgr") ManageAmp(); else AcomHub.ShowPanel(this, ManageAmp);
                            System.Windows.Forms.Timer q = new System.Windows.Forms.Timer(); q.Interval = 1500; int st = 0;
                            q.Tick += delegate
                            {
                                st++; Pw2Link lk = Pw2Hub.LinkOf(AcomCfg.Prof);
                                if (an == "pw2" && lk != null && lk.Sim != null)
                                {
                                    if (st == 1) { lk.Command("operate", "oper", 0); lk.Command("level", "1k", 0); lk.Sim.AutoTx = false; }
                                    if (st == 3) lk.Sim.ForceTx = true;
                                }
                                if (st == 5)
                                {
                                    q.Stop(); Form tgt = null; foreach (Form f in Application.OpenForms) if ((an == "pw2" && f is Pw2Form) || (an == "pw2mgr" && f is AcomManagerForm)) tgt = f; if (tgt == null) return;
                                    try { using (Bitmap bm = new Bitmap(tgt.Width, tgt.Height)) { tgt.DrawToBitmap(bm, new Rectangle(0, 0, bm.Width, bm.Height)); bm.Save(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "pw2_" + an + ".png"), System.Drawing.Imaging.ImageFormat.Png); } } catch { }
                                }
                            }; q.Start();
                        }
                        break;
                    case "ros": RosGuard.Test(rig); break;
                    case "rosmuet": RosGuard.Silent = true; RosGuard.Test(rig); break;      // alerte affichée dans le bandeau, sans bips ni fenêtre
                    case "rostx": RosTxTest(); break;
                    case "menu5": { RigMenu.Open(rig, this); System.Windows.Forms.Timer q = new System.Windows.Forms.Timer(); q.Interval = 9000; q.Tick += delegate { q.Stop(); foreach (Form f in Application.OpenForms) if (f is MenuDlg) { try { using (Bitmap bm = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(bm, new Rectangle(0, 0, bm.Width, bm.Height)); bm.Save(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "menu5.png")); } } catch { } } }; q.Start(); } break;
                    case "maj": UpdateNow(); break;
                    case "majdlg": { Updater.Info ui = new Updater.Info(); ui.Version = "1.5"; ui.Notes = "- Nouveauté A" + Environment.NewLine + "- Nouveauté B"; UpdateDlg ud = new UpdateDlg(ui, true); ud.StartPosition = FormStartPosition.CenterScreen; ud.Show(this); } break;
                    case "pwr060": { if (rig.Link == null) ToggleConnect(); string lg = System.IO.Path.Combine(Cfg.Dir ?? ".", "rostx.txt"); Ctl pcx = RosGuard.PowerCtl(rig); System.Windows.Forms.Timer q = new System.Windows.Forms.Timer(); q.Interval = 6000; int st2 = 0; q.Tick += delegate { string v = pcx == null ? "?" : rig.Get(pcx.Id); System.IO.File.AppendAllText(lg, DateTime.Now.ToString("HH:mm:ss") + " pwr=" + v + " etape " + st2 + Environment.NewLine); if (st2 == 0 && v != "060" && pcx != null) rig.Set(pcx, "60"); st2++; if (st2 >= 3) q.Stop(); }; q.Start(); } break;
                    case "longmsg": notice = "Attention : le poste répond ID0252 (FT-2000D) mais « Yaesu FT-2000 » est choisi. Choisissez le bon poste. Ceci est un long message de test pour vérifier le retour à la ligne. Troisième phrase."; noticeUntil = Environment.TickCount + 60000; lastVer = -1; break;
                    case "analog": foreach (HW w in widgets) { HMeter m = w as HMeter; if (m != null) m.Analog = true; } break;
                    case "lock": { int n = 0; foreach (HW w in widgets) if ((w.Def.K == Kind.Knob || w.Def.K == Kind.Toggle) && n++ < 3) w.Locked = true; } break;
                    case "opts": ShowOptions(); break;
                    case "share": { ShareDlg sd = new ShareDlg(cur.Key, CmdServer.ModelName(cur), new string[0]); sd.StartPosition = FormStartPosition.CenterScreen; sd.Show(this); } break;
                    case "refuse":
                        {   // essai : Windows refuse com0com (refus simulé, aucun port lu ni ouvert) ; la fenêtre Partage l'explique, puis on clique « Utiliser le serveur TCP » ; captures refuse_*.png et refuse.txt à côté de l'exe
                            Com0Com.TestCode = 52; Cfg.SetBool(ShareOpts.K(cur.Key, "comOn"), true); ShareDlg sd = new ShareDlg(cur.Key, CmdServer.ModelName(cur), new string[0]); sd.StartPosition = FormStartPosition.CenterScreen;
                            System.Windows.Forms.Timer q = new System.Windows.Forms.Timer(); q.Interval = 1500; int st = 0; string dir = AppDomain.CurrentDomain.BaseDirectory;
                            Action<Form, string> cap = delegate(Form f, string n) { using (Bitmap bm = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(bm, new Rectangle(0, 0, bm.Width, bm.Height)); bm.Save(System.IO.Path.Combine(dir, n), System.Drawing.Imaging.ImageFormat.Png); } };
                            q.Tick += delegate
                            {
                                st++; RefusedDlg rd = null; foreach (Form f in Application.OpenForms) if (f is RefusedDlg) rd = (RefusedDlg)f;
                                if (st == 1) { if (rd != null) { cap(rd, "refuse_1.png"); foreach (Control c in rd.Controls) if (c is Btn && c.Text.StartsWith("Utiliser")) typeof(Control).GetMethod("OnClick", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(c, new object[] { EventArgs.Empty }); } else System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "refuse.txt"), "ECHEC : fenêtre d'explication absente"); }
                                else if (st == 2) { cap(sd, "refuse_2.png"); string r = "fermée=" + (rd == null); foreach (Control c in sd.Controls) if (c is CheckBox) r += "\r\n" + (((CheckBox)c).Checked ? "[x] " : "[ ] ") + c.Text; System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "refuse.txt"), r); sd.Close(); q.Stop(); }
                            };
                            q.Start(); sd.Show(this);
                        }
                        break;
                    case "server": { ServerDlg sv = new ServerDlg(); sv.StartPosition = FormStartPosition.CenterScreen; sv.Show(this); } break;
                    case "applock": ToggleAppLock(); break;
                    case "nav": VoiceNavTest.Walk(this); break;
                    case "relance":      // essai : réglages importés, le programme se ferme sans rien écrire par-dessus, puis repart avec eux
                        System.IO.File.AppendAllText(System.IO.Path.Combine(Cfg.Dir ?? ".", "relance.txt"), "w=" + Cfg.Get("w", "") + " radio=" + Cfg.Get("radio", "") + " relance=" + Cfg.Get("essai.relance", "") + "\r\n");
                        if (Cfg.Get("essai.relance", "") == "") { Cfg.Import(Cfg.Dump() + "essai.relance=1\r\nw=1234\r\nradio=ftdx10\r\n"); Relaunch(true); } break;
                    case "echap": EscapeTest(); break;
                    case "masque":
                        {   // essai : journal ouvert, la croix de la fenêtre du poste la masque et déconnecte tout ; retour, puis fermeture du journal = fin du programme. Résultat dans <données>\masque.txt
                            string lg = System.IO.Path.Combine(Cfg.Dir ?? ".", "masque.txt"); int st = 0; Action<string> say = delegate(string t) { System.IO.File.AppendAllText(lg, t + " : fenêtre visible " + Visible + ", poste relié " + (ic != null ? ic.IsConnected : rig.Link != null) + ", émission " + (ic != null ? ic.Transmitting : rig.Tx) + ", bouton « " + btnConnect.Text + " », journal ouvert " + Journal.Hub.IsOpen + "\r\n"); };
                            MessageBox.Fake = delegate(string t, string c, MessageBoxButtons b) { System.IO.File.AppendAllText(lg, "message : " + t.Replace("\r", " ").Replace("\n", " ") + "\r\n"); return DialogResult.No; }; ShowLog();
                            System.Windows.Forms.Timer q = new System.Windows.Forms.Timer(); q.Interval = 1100; q.Tick += delegate
                            {
                                switch (st++)
                                {
                                    case 0: if (ic != null) ic.CatRig.SetPtt(true); else rig.Set(cur.Find("ptt"), cur.Find("ptt").OnSend); break;
                                    case 1: say("avant"); Close(); say("croix"); break;
                                    case 2: BringBack(); say("retour"); break;
                                    case 3: Close(); say("croix encore"); q.Stop(); foreach (Form f in new List<Form>(Application.OpenForms.Cast<Form>())) if (f.GetType().Name == "LogbookForm") f.Close(); System.IO.File.AppendAllText(lg, "journal fermé\r\n"); break;
                                }
                            }; q.Start();
                        }
                        break;
                    case "txbtn": { Ctl p = cur.Find("ptt"); if (p != null) { Cfg.SetInt("ptt.timeout." + cur.Key, 300); rig.Set(p, p.OnSend); rig.PttButtonStart(); } } break;
                    case "two": { int ix = radios.FindIndex(delegate(RadioDef r) { return r.Key == "ft991a"; }); cbRadio.SelectedIndex = ix; IfaceSet(2); ToggleConnect(); } break;
                    case "lay7760": System.IO.File.WriteAllText("lay7760.txt", ic.TestLayout()); break;
                    case "lay7760v": System.IO.File.WriteAllText("lay7760v.txt", ic.TestLayoutShot("lay-edit.png")); break;
                    case "wheelslider":
                        {   // essai : curseur de « Réglage molette souris » des Paramètres -> molette des potentiomètres de l'IC-7760
                            ShowOptions(); TrackBar tbw = null; Action<Control> fnd = null; fnd = delegate(Control c) { foreach (Control k in c.Controls) { if (tbw == null && k is TrackBar) tbw = (TrackBar)k; fnd(k); } }; fnd(optDlg);
                            string r0 = "avant HW=" + HW.WheelPct + " IC=" + HamRadioLink.IC7760.Knob.WheelPct; if (tbw != null) tbw.Value = 7;
                            System.IO.File.WriteAllText("wheelslider.txt", r0 + " ; curseur=" + (tbw != null) + " ; apres HW=" + HW.WheelPct + " IC=" + HamRadioLink.IC7760.Knob.WheelPct + "\n" + ic.TestWheel());
                        }
                        break;
                    case "voice7760": System.IO.File.WriteAllText("voice7760.txt", ic.TestVoice()); break;
                    case "wheel7760": System.IO.File.WriteAllText("wheel7760.txt", ic.TestWheel()); break;
                    case "lay7760n": System.IO.File.WriteAllText("lay7760n.txt", ic.TestLayoutShot("noedit-lay.png")); break;
                    case "lay7760m": System.IO.File.WriteAllText("lay7760m.txt", ic.TestLayoutMove("lay-move.png")); break;
                    case "lay7760e": System.IO.File.WriteAllText("lay7760e.txt", ic.TestLayoutHold()); break;
                    case "lay7760s": System.IO.File.WriteAllText("lay7760s.txt", ic.TestLayoutSave()); break;
                    case "lay7760c": System.IO.File.WriteAllText("lay7760c.txt", ic.TestLayoutCheck()); break;
                    case "mic7760": System.IO.File.WriteAllText("mic7760.txt", ic.TestMicSet()); break;
                    case "icface":
                        {   // essai : image de la face de l'IC-7760 telle que la télécommande du téléphone la construit (un élément après l'autre)
                            Control pane = ic != null ? ic.Face : null; if (pane == null) { System.IO.File.WriteAllText("icface.txt", "pas d'IC-7760"); break; }
                            using (Bitmap bmp = new Bitmap(pane.Width, pane.Height, System.Drawing.Imaging.PixelFormat.Format24bppRgb))
                            {
                                using (Graphics g = Graphics.FromImage(bmp)) g.Clear(T.Bg);
                                using (Graphics g = Graphics.FromImage(bmp)) for (int i = pane.Controls.Count - 1; i >= 0; i--) { Control c = pane.Controls[i]; if (!c.Visible || c.Width < 1 || c.Height < 1) continue; using (Bitmap tmp = new Bitmap(c.Width, c.Height, System.Drawing.Imaging.PixelFormat.Format24bppRgb)) { using (Graphics tg = Graphics.FromImage(tmp)) tg.DrawImage(bmp, new Rectangle(0, 0, c.Width, c.Height), new Rectangle(c.Left, c.Top, c.Width, c.Height), GraphicsUnit.Pixel); c.DrawToBitmap(tmp, new Rectangle(0, 0, c.Width, c.Height)); g.DrawImage(tmp, c.Left, c.Top); } }
                                bmp.Save(System.IO.Path.Combine(Cfg.Dir ?? ".", "icface.png"), System.Drawing.Imaging.ImageFormat.Png);
                            }
                            System.IO.File.WriteAllText(System.IO.Path.Combine(Cfg.Dir ?? ".", "icface.txt"), "ok " + pane.Width + "x" + pane.Height + " elements=" + pane.Controls.Count);
                        }
                        break;
                    case "icmir":
                        {   // essai : miroir de l'IC-7760 dans le moteur commun, ordres, puis passage à un autre poste (l'IC-7760 doit rester actif)
                            string lg = System.IO.Path.Combine(Cfg.Dir ?? ".", "icmir.txt"); StringBuilder ob = new StringBuilder();
                            Func<string, string> st = delegate(string t) { Sess x = sess.Find(delegate(Sess y) { return y.Def.Key == "ic7760"; }); string s = t + " : ic=" + (ic != null) + " conn=" + (ic != null && ic.IsConnected) + " visible=" + (ic != null && ic.Visible) + " sess=" + (x != null); if (x != null) { Ctl pt = x.Def.Find("ptt"); s += " miroir[Connected=" + x.Rig.Connected + " fa=" + x.Rig.GetL("fa") + " md0=" + x.Rig.Get("md0") + " Tx=" + x.Rig.Tx + " sm=" + x.Rig.Get("sm") + " pwr=" + x.Rig.Get("pwr") + "] icPtt=" + (ic != null && ic.CatRig.Ptt); if (cmdSrv != null) s += " serveurFreq=" + cmdSrv.Exec("get frequency"); } return s; };
                            ob.AppendLine(st("depart"));
                            { Sess x = sess.Find(delegate(Sess y) { return y.Def.Key == "ic7760"; }); if (x != null) { x.Rig.Set(x.Def.Find("fa"), "7074000"); x.Rig.Set(x.Def.Find("ptt"), "01"); ob.AppendLine("apres Set fa=7074000 + ptt=01 par le moteur commun : icPtt=" + ic.CatRig.Ptt + " icFreq=" + ic.CatRig.Rx[ic.CatRig.Sel].Freq); x.Rig.Set(x.Def.Find("ptt"), "00"); } }
                            System.Windows.Forms.Timer q = new System.Windows.Forms.Timer(); q.Interval = 2000; int stp = 0;
                            q.Tick += delegate { stp++; if (stp == 1) { ob.AppendLine(st("avant changement")); int ix = radios.FindIndex(delegate(RadioDef r) { return r.Key == "ft2000"; }); if (ix >= 0) cbRadio.SelectedIndex = ix; } else if (stp == 2) { ob.AppendLine(st("apres passage au FT-2000 (cur=" + cur.Key + ")")); } else { q.Stop(); ob.AppendLine(st("fin")); System.IO.File.WriteAllText(lg, ob.ToString()); } };
                            q.Start();
                        }
                        break;
                    case "two7760": { int ix = radios.FindIndex(delegate(RadioDef r) { return r.Key == "ic7760"; }); cbRadio.SelectedIndex = ix; IfaceSet(2); ToggleConnect(); } break;
                    case "twin": { Cfg.SetBool("auto." + cur.Key, true); if (rig.Link == null) { IfaceSet(2); ToggleConnect(); } string tn = cur.Name.EndsWith(" Portable") ? cur.Name.Substring(0, cur.Name.Length - 9) : cur.Name + " Portable"; RadioDef tw = radios.Find(delegate(RadioDef r) { return r.Name == tn; }); StringBuilder tb = new StringBuilder(); System.Windows.Forms.Timer tq = new System.Windows.Forms.Timer(); tq.Interval = 2500; int tstep = 0; RadioDef first = cur;
                        tq.Tick += delegate { if (tstep == 0) { OpenRadio(tw); tstep = 1; return; } if (tstep == 1) { foreach (Sess z in sess) tb.AppendLine("A ic=" + (ic != null && ic.IsConnected) + " " + z.Def.Key + " auto=" + Cfg.GetBool("auto." + z.Def.Key, false) + " lien=" + (z.Rig.Link != null) + " conn=" + z.Rig.Connected + " act=" + (z == act)); OpenRadio(first); tstep = 2; return; } tq.Stop(); foreach (Sess z in sess) tb.AppendLine("B ic=" + (ic != null && ic.IsConnected) + " " + z.Def.Key + " auto=" + Cfg.GetBool("auto." + z.Def.Key, false) + " lien=" + (z.Rig.Link != null) + " conn=" + z.Rig.Connected + " act=" + (z == act)); System.IO.File.WriteAllText("twin.txt", tb.ToString()); }; tq.Start(); } break;
                    case "twinq": { Cfg.SetBool("auto." + cur.Key, true); if (rig.Link == null) { IfaceSet(2); ToggleConnect(); } string tn = cur.Name.EndsWith(" Portable") ? cur.Name.Substring(0, cur.Name.Length - 9) : cur.Name + " Portable"; RadioDef tw = radios.Find(delegate(RadioDef r) { return r.Name == tn; }); RadioDef first = cur; System.Windows.Forms.Timer tq = new System.Windows.Forms.Timer(); tq.Interval = 2500; int tstep = 0;   // essai : aller au jumeau puis revenir AVANT qu'il soit connecté
                        tq.Tick += delegate { if (tstep == 0) { OpenRadio(tw); tq.Interval = 120; tstep = 1; return; } if (tstep == 1) { OpenRadio(first); tq.Interval = 4000; tstep = 2; return; } tq.Stop(); StringBuilder tb = new StringBuilder(); foreach (Sess z in sess) tb.AppendLine(z.Def.Key + " auto=" + Cfg.GetBool("auto." + z.Def.Key, false) + " lien=" + (z.Rig.Link != null) + " conn=" + z.Rig.Connected + " act=" + (z == act)); System.IO.File.WriteAllText("twinq.txt", tb.ToString()); }; tq.Start(); } break;
                    case "paudit": { StringBuilder pb = new StringBuilder(); foreach (string pk in new string[] { "ft2000p", "ftdx10p", "ft991ap", "ftdx5000p", "ft950p" }) { RadioDef pd = Radios.ByKey(pk), bd = Radios.ByKey(Radios.Fam(pk)); pb.Append(pk + " retires : "); foreach (Ctl c in bd.C) { Ctl q = pd.Find(c.Id); if (c.K != Kind.Frame && c.Id != null && (q == null || q.Removed) && c.HasCat) pb.Append(c.Id + "(" + c.Label + ") "); } pb.AppendLine(); } foreach (string pk2 in new string[] { "ft2000p", "ftdx10p", "ft991ap", "ftdx5000p", "ft950p" }) { RadioDef p2 = Radios.ByKey(pk2); pb.AppendLine("== " + pk2); foreach (Ctl c in p2.C) if (!c.Removed && c.HasCat && c.Id.StartsWith("u")) pb.AppendLine(c.Id + " " + c.K + " " + c.Label + " Set=" + c.Set + " Read=" + c.Read + " Items=" + c.Items); } System.IO.File.WriteAllText("paudit.txt", pb.ToString()); } break;
                    case "stale": keepOpen = true; PaintTest.Run(widgets, rig, System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "stale.txt"), delegate { Close(); }); break;
                    case "vsb": { System.Windows.Forms.Timer vq = new System.Windows.Forms.Timer(); vq.Interval = 800; vq.Tick += delegate { vq.Stop(); foreach (HW w in widgets) if (!w.Def.Removed && w.Def.Set == "VS{v};" && w.Def.Items.EndsWith("=1")) { rig.Set(w.Def, "1"); break; } System.Windows.Forms.Timer vq2 = new System.Windows.Forms.Timer(); vq2.Interval = 2000; vq2.Tick += delegate { vq2.Stop(); System.IO.File.WriteAllText("vsb.txt", "vs=" + rig.Get("vs") + " vsnow=" + rig.VsNow() + " fa=" + rig.Get("fa") + " fb=" + rig.Get("fb") + " split=" + rig.Get("split") + " link=" + (rig.Link != null)); }; vq2.Start(); }; vq.Start(); } break;
                    case "t5": { System.Windows.Forms.Timer q5 = new System.Windows.Forms.Timer(); q5.Interval = 800; q5.Tick += delegate { q5.Stop(); foreach (HW w in widgets) if (w.Def.Label == "5" && !w.Def.Removed) { if (Environment.GetEnvironmentVariable("T5RAW") == "1") rig.Raw("FA05357000;"); else if (w.Def.Id == "p5357") rig.Go5357(); else rig.Set(w.Def, null); break; } System.Windows.Forms.Timer q6 = new System.Windows.Forms.Timer(); q6.Interval = 7000; q6.Tick += delegate { q6.Stop(); string fw = ""; foreach (HW w in widgets) if (w.Def.Label == "5") fw += w.Def.Id + "/" + w.Def.K + "/" + w.Def.Removed + "/" + w.Def.Set + "/" + w.Visible + " "; System.IO.File.WriteAllText("t5.txt", "loading=" + rig.Loading + " fa=" + rig.Get("fa") + " md0=" + rig.Get("md0") + " found: " + fw); }; q6.Start(); }; q5.Start(); } break;
                    case "gpstest": { System.Threading.ThreadPool.QueueUserWorkItem(delegate { string m; try { m = GpsTime.Test(); } catch (Exception e) { m = "ERR " + e; } System.IO.File.WriteAllText("gpstest.txt", m); }); } break;
                    case "psurvey": { StringBuilder sv = new StringBuilder(); foreach (RadioDef d0 in Radios.All()) { if (Radios.IsPortable(d0.Key) || d0.Key.StartsWith("u-")) continue; string ids = ""; foreach (string id in new string[] { "fa", "fb", "md0", "band", "vs", "ptt", "bigmeter", "dial", "l_split", "tcall", "ant" }) ids += (d0.Find(id) != null ? id : "-") + " "; Ctl m = d0.Find("md0"); Ctl b = d0.Find("band"); sv.AppendLine(d0.Key + " | " + d0.Name + " | " + ids + "| md0=" + (m == null ? "" : m.K + ":" + m.Items.Substring(0, Math.Min(60, m.Items.Length))) + " | band=" + (b == null ? "" : b.K + ":" + b.Items.Substring(0, Math.Min(50, b.Items.Length)))); } System.IO.File.WriteAllText("psurvey.txt", sv.ToString()); } break;
                                        case "maxwin": WindowState = FormWindowState.Maximized; break;
                    case "normwin": WindowState = FormWindowState.Normal; break;
                    case "splitv": SetSplit(1); break;
                    case "splith": SetSplit(2); break;
                    case "next": NextSess(); break;
                    case "pair": { PairDlg pd = new PairDlg("COM22", "COM23"); pd.StartPosition = FormStartPosition.CenterScreen; pd.Show(this); } break;
                    case "mon": ShowMonitor(); System.Windows.Forms.Timer mt = new System.Windows.Forms.Timer(); mt.Interval = 2500; mt.Tick += delegate { mt.Stop(); System.IO.File.WriteAllText("mon.txt", "vis=" + monitor.Visible + " " + monitor.Bounds + " lines=" + monitor.Controls.Count); monitor.Close(); System.IO.File.AppendAllText("mon.txt", " closed=" + monitor.IsDisposed); }; mt.Start(); break;
                    case "backup": { string s = Backup.Dump(cur, rig); System.IO.File.WriteAllText("bk.txt", s); int n = Backup.Import(s); System.IO.File.AppendAllText("bk.txt", "# import=" + n + " pending=" + Cfg.Get("pending." + cur.Key, "").Length); } break;
                    case "noframes": foreach (HW w in widgets) if (w.Def.K == Kind.Frame) w.Visible = false; break;
                    case "allfaces":
                        {   // capture de la face de chaque poste (dossier faces\ à côté de l'exe) pour contrôler l'alignement
                            string dir = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "faces"); System.IO.Directory.CreateDirectory(dir); int ix = 0, ph = 0; keepOpen = true; try { WindowState = FormWindowState.Normal; StartPosition = FormStartPosition.Manual; Screen sc2 = null; foreach (Screen sc in Screen.AllScreens) if (!sc.Primary && sc.Bounds.Width > sc.Bounds.Height && sc2 == null) sc2 = sc; if (sc2 != null) Location = sc2.WorkingArea.Location; } catch { }   // l'autre écran paysage (non principal), choisi par l'utilisateur
                            System.Windows.Forms.Timer q = new System.Windows.Forms.Timer(); q.Interval = 1100;
                            q.Tick += delegate
                            {
                                if (ph == 1)
                                {
                                    try { using (Bitmap b = new Bitmap(Width, Height)) { DrawToBitmap(b, new Rectangle(0, 0, b.Width, b.Height)); ShotFix.Paint(this, stage, b); b.Save(System.IO.Path.Combine(dir, radios[ix - 1].Key + ".png"), System.Drawing.Imaging.ImageFormat.Png); } } catch { }
                                    ph = 0; if (ix >= radios.Count) { q.Stop(); Close(); return; }
                                }
                                if (ph == 0) { try { cbRadio.SelectedIndex = ix; } catch { } ix++; ph = 1; }
                            };
                            q.Start();
                        }
                        break;
                    case "dump": { StringBuilder sb = new StringBuilder(); sb.AppendLine("cur=" + cur.Key + " stage=" + stage.Visible + " " + stage.Bounds + " n=" + widgets.Count); int q = 0; foreach (HW w in widgets) if (q++ < 12) sb.AppendLine(w.Def.Id + " " + w.Def.K + " vis=" + w.Visible + " " + w.Bounds + " par=" + (w.Parent == stage)); foreach (HW w in widgets) if (w.Def.Id == "vox") { try { using (Bitmap bb = new Bitmap(w.Width, w.Height)) { w.DrawToBitmap(bb, new Rectangle(0, 0, w.Width, w.Height)); sb.AppendLine("paint ok idx=" + stage.Controls.GetChildIndex(w) + " frameidx=" + stage.Controls.GetChildIndex(widgets[0]) + " ctl=" + stage.Controls.Count); bb.Save("vox.png"); } } catch (Exception ex) { sb.AppendLine(ex.ToString()); } } System.IO.File.WriteAllText("dump.txt", sb.ToString()); } break;
                    case "align": AlignAll(); break;
                    case "log": ShowLog(); break;
                    case "contest": ContestTest.Live(this, rig, delegate { if (rig.Link == null) ToggleConnect(); }); break;
                    case "icons": { using (System.Drawing.Bitmap bm = new System.Drawing.Bitmap(200, 40)) using (System.Drawing.Graphics g = System.Drawing.Graphics.FromImage(bm)) { g.Clear(System.Drawing.Color.FromArgb(40, 44, 60)); HamRadioLink.Journal.LogZoom.Reset(g, new System.Drawing.Rectangle(8, 9, 22, 22), false); HamRadioLink.Journal.LogZoom.Circle(g, new System.Drawing.Rectangle(40, 9, 22, 22), false, false); HamRadioLink.Journal.LogZoom.Circle(g, new System.Drawing.Rectangle(72, 9, 22, 22), true, false); HamRadioLink.Journal.LogTabs.FitIcon(g, new System.Drawing.Rectangle(110, 7, 36, 26), System.Drawing.Color.White); bm.Save("icons.png"); } } break;
                    case "menu": { Dictionary<int, string> mv = new Dictionary<int, string>(); for (int n = 1; n <= 149; n++) { string v = RigMenu.Read(rig, n); if (v != null) mv[n] = v; } RigMenu.SaveVals(mv); RigMenu.Open(rig, this); } break;
                    case "dspa": foreach (HW w in widgets) if (w.Def.Id == "dsp_a") w.SimClick(MouseButtons.Left); break;
                    case "dspb": foreach (HW w in widgets) if (w.Def.Id == "dsp_b") { w.SimClick(MouseButtons.Left); w.SimClick(MouseButtons.Left); } break;
                    case "config": skipViewWarn = true; cbView.SelectedIndex = 1; break;
                    case "tx": { Ctl p = cur.Find("ptt"); if (p != null) rig.Set(p, p.OnSend); } break;
                    case "small": ClientSize = new Size(900, 474); break;
                    case "editor": { Ctl c = cur.Find("agc") ?? cur.Find("af"); shotEd = new CmdEditor(c, rig); shotEd.StartPosition = FormStartPosition.Manual; shotEd.Location = new Point(Left + 100, Top + 60); shotEd.Show(this); } break;
                    case "split": { HW rw = null; foreach (HW w in widgets) if (w is HRow && w.Def.Tail == null && w.Def.ItemList.Length >= 8) { rw = w; break; } if (rw != null) { SplitRow(rw); int n0 = cur.C.Count; HW.Selected = cur.C[cur.C.Count - 1]; DeleteCtl(widgets.Find(delegate(HW q) { return q.Def == HW.Selected; })); System.IO.File.WriteAllText("split.txt", "n0=" + n0 + " n1=" + cur.C.Count + " removed=" + cur.C.FindAll(delegate(Ctl q) { return q.Removed; }).Count); } } break;
                    case "cellclick": { HW rw = null; foreach (HW w in widgets) if (w is HRow && w.Def.Tail == null && w.Def.ItemList.Length >= 8) { rw = w; break; } if (rw != null) { HRow hr = (HRow)rw; Point cc = hr.CellCenter(2); rw.SimClickAt(MouseButtons.Left, cc); System.IO.File.WriteAllText("cell.txt", "sel=" + (HW.Selected != null ? HW.Selected.Label + " " + HW.Selected.Id : "-") + " n=" + cur.C.Count + " removed=" + cur.C.FindAll(delegate(Ctl q) { return q.Removed; }).Count); if (HW.Selected != null) { HW dw = widgets.Find(delegate(HW q) { return q.Def == HW.Selected; }); if (dw != null) DeleteCtl(dw); } } } break;
                    case "undocat": { Ctl ua = cur.Find("agc") ?? cur.Find("af"); string l0 = ua.Label; ua.FontPct = 150; ua.ColOn = "FF0000"; ua.Label = "ESSAI"; Staged(); UndoMove(); string r1 = ua.FontPct + "/" + ua.ColOn + "/" + ua.Label; RedoMove(); string r2 = ua.FontPct + "/" + ua.ColOn + "/" + ua.Label; System.IO.File.WriteAllText("undocat.txt", "orig=" + l0 + " apresUndo=" + r1 + " apresRedo=" + r2); } break;
                    case "pad": FreqPad.Shot("pad.png"); break;
                    case "bigcopy": AddBigCopy(false, "po,alc"); PlaceEnd(true); Cursor.Position = act.Pane.PointToScreen(new Point(100, 100)); AddBigCopy(true, ""); PlaceEnd(true); break;
                    case "place": { Ctl c = new Ctl(); c.K = Kind.Knob; c.Custom = true; c.Id = cur.NewId(); c.Label = "VOLUME"; c.W = 90; c.H = 110; c.Set = "AG{v:3};"; c.Read = "AG;"; c.Parse = "^AG(?<v>\\d{3});$"; c.Min = 0; c.Max = 255; c.Step = 1; c.X = 30; c.Y = HW.HeaderH + 10; cur.AddCtl(c); AddWidget(c); foreach (HW w in widgets) if (w.Def == c) { Cursor.Position = act.Pane.PointToScreen(new Point((int)(520 * act.Scale), (int)(160 * act.Scale))); StartPlace(w); break; } } break;
                    case "add": { shotEd = new AddDialog(cur); shotEd.StartPosition = FormStartPosition.Manual; shotEd.Location = new Point(Left + 100, Top + 60); shotEd.Show(this); } break;
                }
            }
        }
        public void ShotEditor(string path) { if (shotEd != null) using (Bitmap b = new Bitmap(shotEd.Width, shotEd.Height)) { shotEd.DrawToBitmap(b, new Rectangle(0, 0, b.Width, b.Height)); b.Save(path + ".editor.png", System.Drawing.Imaging.ImageFormat.Png); } }
    }
}

