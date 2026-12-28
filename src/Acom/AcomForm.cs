using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Reglages de l'amplificateur (touche « Ampli » de la fenetre principale).
    public static class AcomCfg
    {
        // Un ampli par poste : les reglages de l ampli (type, port, securite de puissance) sont rangés par poste (cle du poste), l aspect (presentation, couleurs, crete, premier plan) est commun.
        public static string Prof = "", ProfName = "";
        static string K(string n) { return Prof.Length == 0 ? "amp." + n : "amp." + Prof + "." + n; }
        public static string KeyOf(string n) { return K(n); }
        public static void Scope(string prof, string name, Action a) { string p = Prof, n = ProfName; Prof = prof ?? ""; ProfName = name ?? ""; try { a(); } finally { Prof = p; ProfName = n; } }
        public static T Scope<T>(string prof, string name, Func<T> f) { string p = Prof, n = ProfName; Prof = prof ?? ""; ProfName = name ?? ""; try { return f(); } finally { Prof = p; ProfName = n; } }
        // reprise de l ancien reglage unique (1.48 et 1.49 d essai) pour le poste indique, une seule fois
        public static void Migrate(string prof)
        {
            if (Cfg.Get("amp.migrated", "") == "1") return; Cfg.Set("amp.migrated", "1");
            if (Cfg.Get("amp.com", "") == "" && Cfg.Get("amp.type", "") == "") { Cfg.Save(); return; }
            foreach (string n in new string[] { "type", "com", "showAtStart", "connectAtStart", "remotePowerOn", "guard", "pmax", "pmaxft8", "guard.soft", "guard.hard", "guard.alarm", "guard.f1", "guard.f2", "guard.sec" })
            { string v = Cfg.Get("amp." + n, ""); if (v.Length > 0) Cfg.Set("amp." + prof + "." + n, v); }
            Cfg.Save();
        }
        public static string Type { get { return Cfg.Get(K("type"), Prof.Length == 0 ? "ACOM500S" : "none"); } set { Cfg.Set(K("type"), value); } }
        public static string Com { get { return Cfg.Get(K("com"), ""); } set { Cfg.Set(K("com"), value); } }
        public static bool ShowAtStart { get { return Cfg.GetBool(K("showAtStart"), false); } set { Cfg.SetBool(K("showAtStart"), value); } }
        public static bool ConnectAtStart { get { return Cfg.GetBool(K("connectAtStart"), false); } set { Cfg.SetBool(K("connectAtStart"), value); } }
        public static bool RemotePowerOn { get { return Cfg.GetBool(K("remotePowerOn"), false); } set { Cfg.SetBool(K("remotePowerOn"), value); } }
        public static bool PeakHold { get { return Cfg.GetBool("amp.peak", true); } set { Cfg.SetBool("amp.peak", value); } }
        public static bool KeepOnTop { get { return Cfg.GetBool("amp.top", true); } set { Cfg.SetBool("amp.top", value); } }
        public static int Panel { get { int v = Cfg.GetInt("amp.panel", 0); return v < 0 || v > 2 ? 0 : v; } set { Cfg.SetInt("amp.panel", value); } }
        public static bool Enabled { get { return Type != "none"; } }
        // Securite de puissance (desactivee par defaut) ; ACOM 500S : Pmax 500 W, FT8/FT4 100 W
        public static bool FollowBand { get { return Cfg.GetBool(K("follow"), false); } set { Cfg.SetBool(K("follow"), value); } }   // l'ampli suit la bande du poste (commande de bande envoyee par HamRadioLink)
        public static bool GuardOn { get { return Cfg.GetBool(K("guard"), false); } set { Cfg.SetBool(K("guard"), value); } }
        public static int PMax { get { return Math.Max(1, Math.Min(5000, Cfg.GetInt(K("pmax"), AcomModel.ByKey(Type).PMax))); } set { Cfg.SetInt(K("pmax"), value); } }
        public static int PMaxFt8 { get { return Math.Max(1, Math.Min(5000, Cfg.GetInt(K("pmaxft8"), AcomModel.ByKey(Type).PMaxFt8))); } set { Cfg.SetInt(K("pmaxft8"), value); } }
        public static int Soft { get { return Math.Max(1, Math.Min(500, Cfg.GetInt(K("guard.soft"), 10))); } set { Cfg.SetInt(K("guard.soft"), value); } }
        public static int Hard { get { return Math.Max(Soft + 1, Math.Min(1000, Cfg.GetInt(K("guard.hard"), 50))); } set { Cfg.SetInt(K("guard.hard"), value); } }
        public static bool GuardAlarm { get { return Cfg.GetBool(K("guard.alarm"), true); } set { Cfg.SetBool(K("guard.alarm"), value); } }
        public static int Tone1 { get { return Math.Max(200, Math.Min(8000, Cfg.GetInt(K("guard.f1"), 1000))); } set { Cfg.SetInt(K("guard.f1"), value); } }
        public static int Tone2 { get { return Math.Max(200, Math.Min(8000, Cfg.GetInt(K("guard.f2"), 2000))); } set { Cfg.SetInt(K("guard.f2"), value); } }
        public static int AlarmSec { get { return Math.Max(15, Math.Min(300, Cfg.GetInt(K("guard.sec"), 15))); } set { Cfg.SetInt(K("guard.sec"), value); } }
        public static readonly string[] PanelNames = new string[] { "Complet (avec mesures)", "Intermédiaire", "Compact" };
    }

    // Couleurs du panneau de l'amplificateur (Parametres > Couleurs de l'interface) : modifiables, memorisees, appliquees tout de suite.
    public static class AcomColors
    {
        public static readonly string[] Names = {
            "Fond de la fen\u00eatre", "Cases et boutons", "Cases de mesure (fond)", "Texte des cases de mesure", "Titres et texte", "Graduations et rep\u00e8res",
            "Segments \u00e9teints", "Segments allum\u00e9s", "Zone rouge des vum\u00e8tres", "Valeur : puissance directe", "Valeur : temp\u00e9rature", "Valeur : puissance r\u00e9fl\u00e9chie",
            "Bandeau : ampli normal", "Bandeau : avertissement", "Bandeau : d\u00e9faut grave", "Voyant veille (STB)", "Voyant r\u00e9ception (RX)", "Voyant \u00e9mission (TX)" };
        static readonly Color[] def = {
            Color.FromArgb(20, 20, 20), Color.FromArgb(74, 74, 74), Color.FromArgb(217, 168, 94), Color.FromArgb(18, 18, 18), Color.FromArgb(250, 250, 250), Color.FromArgb(232, 232, 232),
            Color.FromArgb(40, 24, 24), Color.FromArgb(243, 152, 18), Color.FromArgb(235, 60, 40), Color.FromArgb(104, 222, 52), Color.FromArgb(255, 160, 40), Color.FromArgb(238, 222, 120),
            Color.FromArgb(46, 110, 52), Color.FromArgb(255, 235, 0), Color.FromArgb(220, 40, 30), Color.FromArgb(255, 30, 30), Color.FromArgb(112, 230, 50), Color.FromArgb(255, 60, 40) };
        static readonly Color[] cur = (Color[])def.Clone(); static bool loaded;
        static void Load() { if (loaded) return; loaded = true; for (int i = 0; i < def.Length; i++) { int v = Cfg.GetInt("amp.col." + i, 0); if (v != 0) cur[i] = Color.FromArgb(255, Color.FromArgb(v)); } }
        public static Color Get(int i) { Load(); return cur[i]; }
        public static Color Default(int i) { return def[i]; }
        public static void Set(int i, Color c) { Load(); c = Color.FromArgb(255, c); cur[i] = c; if (c.ToArgb() == def[i].ToArgb()) Cfg.Set("amp.col." + i, ""); else Cfg.SetInt("amp.col." + i, c.ToArgb()); Cfg.Save(); Refresh(); }
        public static void Reset() { Load(); for (int i = 0; i < def.Length; i++) { cur[i] = def[i]; Cfg.Set("amp.col." + i, ""); } Cfg.Save(); Refresh(); }
        public static Color Dim(Color c, double f) { return Color.FromArgb(255, (int)(c.R * f), (int)(c.G * f), (int)(c.B * f)); }
        public static Color Lift(Color c, int d) { return Color.FromArgb(255, Math.Min(255, c.R + d), Math.Min(255, c.G + d), Math.Min(255, c.B + d)); }
        static void Refresh() { try { AcomHub.EachPanel(delegate(AcomForm f) { f.ApplyColors(); }); } catch { } }
    }

    // Panneau de l'amplificateur ACOM 500S : trois tailles (complet, intermediaire, compact).
    public class AcomForm : Form, INavParts, INavMenu, INavNews
    {
        // ------------------------------------------------------------ voix : le panneau est dessiné ; son état, ses mesures, sa bande et ses touches font chacun un arrêt. Ce qui agit sur l'ampli demande un second appui.
        // Ce qui lui arrive (marche, défaut, liaison perdue) est annoncé par AmpVoice, que cette fenêtre soit devant ou non ; il ne reste ici que les messages du bandeau.
        public void NavMenu() { Menu(new Point(20, 20)); }
        public string NavNews() { return flash != null ? flashSaid : ""; }
        public void NavParts(List<NavStop> l)
        {
            NavItem a = new NavItem("acom", this, "ampli", Told, delegate { return null; }); a.Always = true; a.Part = delegate { return new Rectangle(4, 4, ClientSize.Width - 8, 60); }; l.Add(a); if (link.Ready)
            {
                NavItem o = new NavItem("acom:opr", this, "mode de l'ampli", delegate { AcomState s = link.State; return s != null && s.Operate ? "en marche" : "en attente"; }, delegate(int d) { AcomState s = link.State; if (s == null || s.Operate == d > 0) return null; Press("opr"); AmpVoice.Want(link, d > 0); return d > 0 ? "marche demandée" : "attente demandée"; });
                o.Always = true; o.Warn = delegate(int d) { AcomState s = link.State; return d > 0 && s != null && !s.Operate ? "attention, l'ampli va se mettre en marche, appuyez encore sur plus" : null; }; o.Part = delegate { return Where("opr"); }; l.Add(o);
                NavItem b = new NavItem("acom:band", this, "bande de l'ampli", BandTold, delegate(int d) { Press(d > 0 ? "up" : "dn"); return d > 0 ? "bande suivante" : "bande précédente"; }); b.Always = true; b.Part = delegate { return Rectangle.Union(Where("dn"), Where("up")); }; l.Add(b);
            }
            if (link.Connected) { NavItem m = new NavItem("acom:data", this, "mesures de l'ampli", Data, delegate { return null; }); m.Always = true; m.Part = delegate { return Where("data"); }; l.Add(m); }
            // la présentation compacte n'a pas la place de montrer ces trois touches : elles restent au clavier
            l.Add(NavItem.Push("acom:info", this, "informations sur l'ampli", ShowInfo, delegate { return Where("info"); })); if (!link.Connected && !link.Connecting) l.Add(NavItem.Push("acom:link", this, "connecter l'ampli", delegate { link.Connect(); }, delegate { return Where("banner"); }));
            if (link.Ready) { NavItem x = NavItem.Push("acom:off", this, "éteindre l'ampli", delegate { offArm = DateTime.UtcNow.AddSeconds(1); AskPowerOff(); }, delegate { return Where("off"); }); x.Warn = delegate(int d) { return d > 0 ? "attention, l'ampli va s'éteindre, appuyez encore sur plus" : null; }; l.Add(x); }
            if (!link.Connected) { NavItem x = NavItem.Push("acom:on", this, "allumer l'ampli", PowerOn, delegate { return Where("on"); }); x.Warn = delegate(int d) { return d > 0 ? "attention, l'ampli va s'allumer, appuyez encore sur plus" : null; }; l.Add(x); }
        }
        Rectangle Where(string h) { Rectangle r; return hit.TryGetValue(h, out r) ? r : ClientRectangle; }
        string Data()
        {
            AcomState s = link.State; if (!link.Connected || s == null) return "en attente des mesures"; string t = AmpVoice.Count(s.Pam1TempC, "degré") + AmpVoice.LastTx(link); if (s.InputPowerW >= 0.5) t += ", puissance d'entrée " + AmpVoice.Count(s.InputPowerW, "watt"); if (s.Tx && s.GainDb > 0) t += ", gain " + Figure(s.GainDb) + " décibels";
            if (s.Hv1V >= 0.5) t += ", tension " + AmpVoice.Count(s.Hv1V, "volt"); if (s.Id1A >= 0.05) t += ", courant " + Figure(s.Id1A) + (s.Id1A < 1.95 ? " ampère" : " ampères"); if (s.Tx && s.Pam1DissW >= 1.5) t += ", puissance dissipée " + AmpVoice.Count(s.Pam1DissW, "watt"); return t;
        }
        static string Figure(double v) { return VoiceNames.Clean(v.ToString("0.0", CultureInfo.InvariantCulture)); }
        string BandTold() { AcomBand b = link.Band; string n = b != null ? VoiceText.Band(b.Low1 * 1000L + 5000) : ""; return n.Length > 0 ? n : b != null ? b.Low1 + " à " + b.High1 + " kilohertz" : "inconnue"; }
        string Told()
        {
            AcomState s = link.State; if (!link.Connected) return link.Connecting ? "connexion en cours" : "déconnecté"; if (s == null) return "en attente des mesures"; string t = s.ShuttingDown ? "extinction en cours" : s.Tx ? "émission, " + AmpVoice.Count(s.ForwardPowerW, "watt") + (s.Swr > 0 ? ", R O S " + VoiceNames.Clean(s.Swr.ToString("0.0", CultureInfo.InvariantCulture)) : "") + ", puissance réfléchie " + AmpVoice.Count(s.ReflectedPowerW, "watt") : s.Operate ? "en marche, réception" : "en attente";
            return t + ", " + BandTold() + ", " + AmpVoice.Count(s.Pam1TempC, "degré") + (s.Fault != null ? ", " + AmpVoice.Fault(s.Fault) : "");
        }
        static Color Back { get { return AcomColors.Get(0); } }
        static Color CellC { get { return AcomColors.Get(1); } }
        static Color CellHi { get { return AcomColors.Lift(AcomColors.Get(1), 24); } }
        static Color CellOff { get { return AcomColors.Dim(AcomColors.Get(1), 0.76); } }
        static Color Tan { get { return AcomColors.Get(2); } }
        static Color Ink { get { return AcomColors.Get(3); } }
        static Color White { get { return AcomColors.Get(4); } }
        static Color Mark { get { return AcomColors.Get(5); } }
        static Color SegOff { get { return AcomColors.Get(6); } }
        static Color SegOn { get { return AcomColors.Get(7); } }
        static Color SegRed { get { return AcomColors.Get(8); } }
        static Color ValGreen { get { return AcomColors.Get(9); } }
        static Color ValOrange { get { return AcomColors.Get(10); } }
        static Color ValYellow { get { return AcomColors.Get(11); } }

        AcomLink link; readonly Timer tmr = new Timer(); int lastVer = -1; string hot; readonly Dictionary<string, Rectangle> hit = new Dictionary<string, Rectangle>();
        readonly double[] peak = new double[3]; readonly DateTime[] peakT = new DateTime[3]; bool disposedLink;
        public void ApplyColors() { BackColor = Back; Invalidate(); }
        public Action<string> Notice;   // message d'etat vers la fenetre principale
        readonly Dictionary<string, Font> fonts = new Dictionary<string, Font>();

        public AcomForm(AcomLink l)
        {
            link = l; prof = AcomCfg.Prof; profName = AcomCfg.ProfName; Text = Title(); DoubleBuffered = true; BackColor = Back; StartPosition = FormStartPosition.Manual; KeyPreview = false;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            TopMost = AcomCfg.KeepOnTop; MaximizeBox = false; FormBorderStyle = FormBorderStyle.Sizable; ShowInTaskbar = true;
            try { if (Application.OpenForms.Count > 0) Icon = Application.OpenForms[0].Icon; } catch { }
            ApplyMode(); int x = Cfg.GetInt("amp.x", int.MinValue), y = Cfg.GetInt("amp.y", int.MinValue);
            if (x != int.MinValue && Screen.GetWorkingArea(new Point(x, y)).Contains(new Point(x + 40, y + 20))) Location = new Point(x, y); else { StartPosition = FormStartPosition.CenterScreen; }
            tmr.Interval = 80; tmr.Tick += delegate { Tick(); }; tmr.Start();
            FormClosing += delegate { SavePos(); tmr.Stop(); };
            link.Changed += OnLinkChanged;
            MouseMove += delegate(object s, MouseEventArgs e) { string h = Hit(e.Location); if (h != hot) { hot = h; Invalidate(); } Cursor = h != null ? Cursors.Hand : Cursors.Default; };
            MouseLeave += delegate { if (hot != null) { hot = null; Invalidate(); } };
            MouseUp += OnMouseUp;
        }
        void OnLinkChanged() { try { if (IsHandleCreated && !IsDisposed) BeginInvoke((Action)delegate { Invalidate(); }); } catch { } }
        void SavePos() { try { if (WindowState == FormWindowState.Normal) { Cfg.SetInt("amp.x", Left); Cfg.SetInt("amp.y", Top); } Cfg.Save(); } catch { } }
        protected override void Dispose(bool d) { if (d) { try { if (info != null && !info.IsDisposed) info.Close(); } catch { } try { link.Changed -= OnLinkChanged; } catch { } tmr.Dispose(); foreach (Font f in fonts.Values) f.Dispose(); } base.Dispose(d); }

        // ---- taille de conception de chaque presentation
        Size Design(int mode) { int dy = Mod.Rcu ? 40 : 0; return mode == 2 ? new Size(760, 278) : (mode == 1 ? new Size(800, 452 + dy) : new Size(800, 712 + dy)); }
        public void ApplyMode()
        {
            Size d = Design(AcomCfg.Panel); float k = DeviceDpi / 96f; if (k < 1f) k = 1f;
            Size cs = new Size((int)(d.Width * k * 0.95f), (int)(d.Height * k * 0.95f));
            ClientSize = cs; MinimumSize = SizeFromClientSize(new Size(d.Width / 2, d.Height / 2)); Invalidate();
        }
        Font F(float px, bool bold) { string k = px.ToString("0.0", CultureInfo.InvariantCulture) + (bold ? "b" : "r"); Font f; if (!fonts.TryGetValue(k, out f)) { f = new Font("Segoe UI", px, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel); fonts[k] = f; } return f; }

        string lastModelKey, prof, profName; AcomModel Mod { get { return AcomModel.For(link, link.TypeKey); } }
        string Title() { return "Ampli " + Mod.Name + (profName.Length > 0 ? " - " + profName : ""); }
        void Tick()
        {
            { string mk = Mod.Key; if (lastModelKey == null) lastModelKey = mk; else if (mk != lastModelKey) { lastModelKey = mk; Text = Title(); ApplyMode(); } }
            AcomState s = link.State; bool decay = false; DateTime now = DateTime.UtcNow;
            for (int i = 0; i < 3; i++) if (peak[i] > 0 && (now - peakT[i]).TotalSeconds > 1.5) decay = true;
            bool msg = flash != null; if (msg && DateTime.UtcNow >= flashUntil) { flash = null; decay = true; } if (offArm != DateTime.MinValue && DateTime.UtcNow >= offArm) { offArm = DateTime.MinValue; decay = true; }
            if (link.Version != lastVer || decay) { lastVer = link.Version; Invalidate(); }
        }

        string Hit(Point p) { foreach (KeyValuePair<string, Rectangle> kv in hit) if (kv.Value.Contains(p)) return kv.Key; return null; }

        void OnMouseUp(object s, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right) { Menu(e.Location); return; }
            if (e.Button != MouseButtons.Left) return;
            Press(Hit(e.Location));
        }
        internal void Press(string h)
        {
            if (h == null) return;
            switch (h)
            {
                case "opr": link.ToggleMode(); break;
                case "dn": link.BandDown(); break;
                default: if (h.StartsWith("bk")) { int v; if (int.TryParse(h.Substring(2).TrimEnd((char)115), out v)) link.SetBand((byte)v); } break;
                case "up": link.BandUp(); break;
                case "info": ShowInfo(); break;
                case "off": AskPowerOff(); break;
                case "on": PowerOn(); break;
                case "banner": if (!link.Connected && !link.Connecting) link.Connect(); break;
            }
        }

        // Aucune boite de dialogue modale : les messages passent par le bandeau du panneau, la confirmation d'extinction par un second clic, INFO par une fenetre independante.
        string flash, flashSaid; DateTime flashUntil = DateTime.MinValue, offArm = DateTime.MinValue; AcomInfoForm info;
        void Flash(string m, string said) { flash = m; flashSaid = said; flashUntil = DateTime.UtcNow.AddSeconds(6); Invalidate(); }      // said : ce que la voix en dit
        void PowerOn()
        {
            if (!AcomCfg.Scope(prof, profName, () => AcomCfg.RemotePowerOn)) { Flash("MISE SOUS TENSION A DISTANCE DESACTIVEE (gestion des amplis)", "mise sous tension à distance désactivée dans la gestion des amplis"); return; }
            AcomLink.PowerOn(AcomCfg.Scope(prof, profName, () => AcomCfg.Com), delegate(string m) { try { BeginInvoke((Action)delegate { Flash(m, VoiceText.Message(m)); if (!link.Connected && !link.Connecting && !link.Port.IsOpen) { Timer t = new Timer(); t.Interval = 6000; t.Tick += delegate { t.Stop(); t.Dispose(); if (!IsDisposed) link.Connect(); }; t.Start(); } }); } catch { } });
        }
        void AskPowerOff()
        {
            if (!link.Ready) return;
            if (DateTime.UtcNow < offArm) { offArm = DateTime.MinValue; link.PowerOff(); Flash("EXTINCTION DEMANDEE", "extinction demandée"); return; }
            offArm = DateTime.UtcNow.AddSeconds(4); Flash("CLIQUER A NOUVEAU SUR POWER OFF POUR CONFIRMER", "cliquez encore pour confirmer"); Invalidate();
        }
        string InfoText()
        {
            AcomHw h = link.Hw; AcomState s = link.State; AcomBand b = link.Band; System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.AppendLine("Liaison : " + (link.PortName == AcomLink.SimName ? "ampli simul\u00e9" : link.PortName) + " (9600 bauds, 8N1)"); sb.AppendLine("\u00c9tat : " + link.Status);
            if (h != null) { sb.AppendLine(); sb.AppendLine("Mod\u00e8le : " + AcomProto.ModelName(h.Model)); sb.AppendLine("Num\u00e9ro de s\u00e9rie : " + h.Serial); sb.AppendLine("Micrologiciel : " + h.Firmware + "   CPU : " + h.Cpu); sb.AppendLine("Cartes : interface A " + h.PcbA + ", interface B " + h.PcbB + ", modem ATU " + h.PcbAtu + ", amor\u00e7age " + h.Boot); }
            if (s != null) { sb.AppendLine(); sb.AppendLine("D\u00e9faut en cours : " + (s.Fault == null ? "aucun" : s.Fault.Text + " (code " + s.FaultCode + ")")); sb.AppendLine("Temps de fonctionnement : " + Work(s.ClockSeconds)); }
            if (b != null) { sb.AppendLine("Bande n\u00b0 " + b.BandNumber + " : " + b.Low1 + " - " + b.High1 + " kHz (antenne " + b.Antenna + ")"); }
            return sb.ToString();
        }
        void ShowInfo()
        {
            if (info != null && !info.IsDisposed) { info.Activate(); return; }
            info = new AcomInfoForm(InfoText, Title() + " - informations"); info.TopMost = TopMost; info.Location = new Point(Left + 40, Top + 60); info.FormClosed += delegate { info = null; }; info.Show();
        }

        void Menu(Point p)
        {
            ContextMenuStrip m = new ContextMenuStrip();
            ToolStripMenuItem sub = new ToolStripMenuItem("Présentation");
            for (int i = 0; i < 3; i++) { int ii = i; ToolStripMenuItem it = new ToolStripMenuItem(AcomCfg.PanelNames[i]); it.Checked = AcomCfg.Panel == i; it.Click += delegate { AcomCfg.Panel = ii; Cfg.Save(); ApplyMode(); }; sub.DropDownItems.Add(it); }
            m.Items.Add(sub);
            ToolStripMenuItem top = new ToolStripMenuItem("Toujours au premier plan"); top.Checked = TopMost; top.Click += delegate { TopMost = !TopMost; AcomCfg.KeepOnTop = TopMost; Cfg.Save(); }; m.Items.Add(top);
            ToolStripMenuItem pk = new ToolStripMenuItem("Crête des vumètres"); pk.Checked = AcomCfg.PeakHold; pk.Click += delegate { AcomCfg.PeakHold = !AcomCfg.PeakHold; Cfg.Save(); Invalidate(); }; m.Items.Add(pk);
            m.Items.Add(new ToolStripSeparator());
            ToolStripMenuItem cn = new ToolStripMenuItem(link.Connected || link.Connecting ? "Déconnecter" : "Connecter"); cn.Click += delegate { if (link.Connected || link.Connecting) link.Disconnect(); else link.Connect(); }; m.Items.Add(cn);
            ToolStripMenuItem cfg = new ToolStripMenuItem("Gestion des amplis..."); cfg.Click += delegate { if (ManageRequested != null) ManageRequested(); }; m.Items.Add(cfg);
            m.Show(this, p);
        }
        public Action ManageRequested;

        // ---------------------------------------------------------------- dessin
        static string Work(long s) { TimeSpan t = TimeSpan.FromSeconds(s); return t.Days + "d " + t.Hours + "h " + t.Minutes + "m " + t.Seconds + "s"; }
        static string N(double v, string f) { return v.ToString(f, CultureInfo.CurrentCulture); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; g.Clear(Back); g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            int mode = AcomCfg.Panel; Size d = Design(mode); float sc = Math.Min(ClientSize.Width / (float)d.Width, ClientSize.Height / (float)d.Height); if (sc <= 0) return;
            float ox = (ClientSize.Width - d.Width * sc) / 2f, oy = (ClientSize.Height - d.Height * sc) / 2f;
            g.TranslateTransform(ox, oy); g.ScaleTransform(sc, sc); hit.Clear(); zoom = sc; left = ox; high = oy;
            AcomState s = link.State; AcomBand b = link.Band; bool conn = link.Connected;
            double fwd = s != null ? s.ForwardPowerW : 0, rfl = s != null ? s.ReflectedPowerW : 0, temp = s != null ? s.Pam1TempC : 0;
            if (!conn) { fwd = rfl = 0; }
            UpdatePeak(0, fwd); UpdatePeak(1, temp); UpdatePeak(2, rfl);
            AcomModel am = Mod; bool full = mode != 2; int dy = am.Rcu ? 40 : 0;
            if (full)
            {
                Meter(g, new Rectangle(0, 0, 800, 104), "FORWARD POWER", N(Math.Round(fwd), "0") + "W", ValGreen, am.FwdMax, fwd, am.FwdTicks, am.FwdRed, peak[0], 60);
                Meter(g, new Rectangle(0, 108, 398, 100), "PA TEMPERATURE", N(Math.Round(temp), "0") + "°C", ValOrange, 100, temp, new int[] { 0, 50, 75, 100 }, 76, peak[1], 30);
                Meter(g, new Rectangle(402, 108, 398, 100), "REFLECTED POWER", N(Math.Round(rfl), "0") + "W", ValYellow, am.RflMax, rfl, am.RflTicks, am.RflRed, peak[2], 30);
                Cell(g, new Rectangle(0, 212, 398, 34), "SWR:", s != null && s.Tx && s.Swr > 0 ? N(s.Swr, "0.00") : "0", Tan);
                Cell(g, new Rectangle(402, 212, 398, 34), "INPUT POWER:", (s != null ? N(Math.Round(s.InputPowerW), "0") : "0") + " W", Tan);
                Box(g, new Rectangle(0, 250, 800, 44), CellC, BandText(b, conn, am.Rcu), White, 22, true);
                if (am.Rcu) BandKeys(g, am, b, conn, new Rectangle(0, 298, 800, 36));
                Banner(g, new Rectangle(0, 298 + dy, 800, 36), s);
                Indicator(g, new Rectangle(0, 338 + dy, 198, 34), s != null && conn ? (s.ShuttingDown ? "SHUTDOWN" : (s.Operate ? "OPERATE" : "STANDBY")) : "---", Tan);
                Indicator(g, new Rectangle(202, 338 + dy, 198, 34), s != null && conn && s.Operate ? (s.Tx ? "TX" : "RX") : (s != null && conn ? "RX" : "---"), Tan);
                Led(g, new Rectangle(0, 376 + dy, 198, 14), conn && s != null && !s.Operate ? AcomColors.Get(15) : AcomColors.Dim(AcomColors.Get(15), 0.27));
                Led(g, new Rectangle(202, 376 + dy, 198, 14), conn && s != null && s.Operate && !s.Tx ? AcomColors.Get(16) : (conn && s != null && s.Tx ? AcomColors.Get(17) : AcomColors.Dim(AcomColors.Get(16), 0.27)));
                bool rdy = link.Ready;
                Button(g, "opr", new Rectangle(0, 396 + dy, 130, 52), "OPR/STB", rdy); Button(g, "dn", new Rectangle(134, 396 + dy, 130, 52), "BAND DN", rdy); Button(g, "up", new Rectangle(268, 396 + dy, 130, 52), "BAND UP", rdy);
                Button(g, "info", new Rectangle(484, 396 + dy, 150, 52), "INFO", true);
                if (conn) Button(g, "off", new Rectangle(638, 396 + dy, 162, 52), DateTime.UtcNow < offArm ? "CONFIRMER ?" : "POWER OFF", rdy, DateTime.UtcNow < offArm); else Button(g, "on", new Rectangle(638, 396 + dy, 162, 52), "POWER ON", true);
                if (mode == 0) { Table(g, s, 456 + dy); hit["data"] = Dev(new Rectangle(0, 456 + dy, 800, 250)); } else hit["data"] = Dev(new Rectangle(0, 0, 800, 246));
            }
            else
            {
                Meter(g, new Rectangle(0, 0, 760, 96), "FORWARD POWER", N(Math.Round(fwd), "0") + "W", ValGreen, am.FwdMax, fwd, am.FwdTicks, am.FwdRed, peak[0], 60);
                Meter(g, new Rectangle(0, 100, 378, 92), "PA TEMPERATURE", N(Math.Round(temp), "0") + "°C", ValOrange, 100, temp, new int[] { 0, 50, 75, 100 }, 76, peak[1], 30);
                Meter(g, new Rectangle(382, 100, 378, 92), "REFLECTED POWER", N(Math.Round(rfl), "0") + "W", ValYellow, am.RflMax, rfl, am.RflTicks, am.RflRed, peak[2], 30);
                Box(g, new Rectangle(0, 196, 398, 40), CellC, BandText(b, conn, am.Rcu), White, 18, true);
                bool rdy = link.Ready;
                Button(g, "opr", new Rectangle(402, 196, 120, 40), "OPR/STB", rdy); Button(g, "dn", new Rectangle(526, 196, 116, 40), "BAND DN", rdy); Button(g, "up", new Rectangle(646, 196, 114, 40), "BAND UP", rdy);
                Box(g, new Rectangle(0, 240, 98, 36), conn && s != null && !s.Operate ? AcomColors.Get(15) : AcomColors.Dim(AcomColors.Get(15), 0.3), conn && s != null && s.ShuttingDown ? "OFF" : "STB", Ink, 16, true);
                Box(g, new Rectangle(100, 240, 96, 36), conn && s != null && s.Operate ? (s.Tx ? AcomColors.Get(17) : AcomColors.Get(16)) : AcomColors.Dim(AcomColors.Get(16), 0.3), conn && s != null && s.Tx ? "TX" : "RX", Ink, 16, true);
                Banner(g, new Rectangle(198, 240, 198, 36), s);
                Cell(g, new Rectangle(398, 240, 160, 36), "SWR:", s != null && s.Tx && s.Swr > 0 ? N(s.Swr, "0.00") : "0", Tan);
                Cell(g, new Rectangle(562, 240, 198, 36), "PWR IN:", (s != null ? N(Math.Round(s.InputPowerW), "0") : "0") + " W", Tan); hit["data"] = Dev(new Rectangle(0, 0, 760, 192));
            }
        }

        // zone où la souris agit : là où la touche est dessinée, quelle que soit la taille du panneau
        float zoom = 1, left, high; Rectangle Dev(Rectangle r) { return Rectangle.Round(new RectangleF(left + r.X * zoom, high + r.Y * zoom, r.Width * zoom, r.Height * zoom)); }
        void UpdatePeak(int i, double v)
        {
            DateTime now = DateTime.UtcNow; if (v >= peak[i]) { peak[i] = v; peakT[i] = now; return; }
            if ((now - peakT[i]).TotalSeconds > 1.5) { peak[i] = Math.Max(v, peak[i] * 0.9 - 0.01); if (peak[i] < 0.01) peak[i] = 0; }
        }
        static string BandText(AcomBand b, bool conn, bool mhz) { if (b == null || !conn) return "-----"; if (mhz) return (b.Low1 / 1000.0).ToString("0.000", CultureInfo.InvariantCulture) + " - " + (b.High1 / 1000.0).ToString("0.000", CultureInfo.InvariantCulture) + " MHz"; return b.Low1 + " - " + b.High1 + " kHz"; }
        // ecran tactile (1400S, 2020S) : dix touches de bande ; la bande courante est en orange
        static readonly int[][] bandKhz = { new[] { 1800, 2000 }, new[] { 3500, 4000 }, new[] { 5000, 5500 }, new[] { 7000, 7300 }, new[] { 10100, 10150 }, new[] { 14000, 14350 }, new[] { 18068, 18168 }, new[] { 21000, 21450 }, new[] { 24890, 24990 }, new[] { 28000, 29700 }, new[] { 50000, 54000 } };
        static readonly string[] bandNames = { "160", "80", "60", "40", "30", "20", "17", "15", "12", "10", "6" }; static readonly int[] bandIds = { 1, 2, 3, 3, 4, 5, 6, 7, 8, 9, 10 };   // numero de bande de l ampli (60 m : meme numero que 40 m, non verifie)
        void BandKeys(Graphics g, AcomModel am, AcomBand b, bool conn, Rectangle r)
        {
            int cur = -1; if (b != null && conn) for (int i = 0; i < bandKhz.Length; i++) if (b.Low1 >= bandKhz[i][0] - 50 && b.Low1 < bandKhz[i][1]) cur = i;
            int n = am.Bands.Length; bool rdy = link.Ready;
            for (int i = 0; i < n; i++)
            {
                int k = Array.IndexOf(bandNames, am.Bands[i]); Rectangle q = new Rectangle(r.X + i * r.Width / n, r.Y, r.Width / n - 4, r.Height); string id = "bk" + bandIds[k] + (am.Bands[i] == "60" ? "s" : "");
                bool on = k == cur; hit[id] = Dev(q); Color bg = !rdy ? CellOff : (on ? SegOn : (hot == id ? CellHi : CellC));
                Box(g, q, bg, am.Bands[i], !rdy ? Color.FromArgb(130, 130, 130) : (on ? Ink : White), 20, true);
            }
        }

        void Meter(Graphics g, Rectangle r, string title, string val, Color valCol, double max, double v, int[] ticks, int redFrom, double pk, int segs)
        {
            using (Brush b = new SolidBrush(CellC)) g.FillRectangle(b, r);
            using (Brush w = new SolidBrush(White)) g.DrawString(title, F(21, false), w, r.X + 44, r.Y + 5);
            SizeF ts = g.MeasureString(title, F(21, false)); using (Brush c = new SolidBrush(valCol)) g.DrawString(val, F(19, true), c, r.X + 44 + ts.Width + 6, r.Y + 6);
            float x0 = r.X + 14, x1 = r.Right - 14, by = r.Y + r.Height - 40, bh = 22; float wAll = x1 - x0; float gap = 2f; float sw = (wAll - gap * (segs - 1)) / segs;
            int lit = (int)Math.Round(Math.Max(0, Math.Min(max, v)) / max * segs); int pkI = AcomCfg.PeakHold && pk > 0 ? (int)Math.Min(segs - 1, Math.Round(Math.Min(max, pk) / max * segs) - 1) : -1;
            int redI = (int)Math.Round(redFrom / max * segs);
            for (int i = 0; i < segs; i++)
            {
                Color c = SegOff; bool on = i < lit; if (on) c = i >= redI ? SegRed : SegOn; else if (i == pkI) c = i >= redI ? SegRed : Color.FromArgb(248, 236, 200);
                using (Brush bb = new SolidBrush(c)) g.FillRectangle(bb, x0 + i * (sw + gap), by, sw, bh);
            }
            // graduations et zone rouge
            using (Pen p = new Pen(Mark, 2f)) using (Brush tb = new SolidBrush(Mark))
                foreach (int t in ticks)
                {
                    float tx = x0 + (float)(t / max) * wAll; g.DrawLine(p, tx, by + bh + 2, tx, by + bh + 10);
                    string ls = t.ToString(CultureInfo.InvariantCulture); SizeF sz = g.MeasureString(ls, F(14, false)); float lx = t == 0 ? x0 - 2 : (t == (int)max ? x1 - sz.Width + 2 : tx - sz.Width / 2f);
                    g.DrawString(ls, F(14, false), tb, lx, by - 22);
                }
            using (Pen rp = new Pen(SegRed, 2f))
            {
                float rx = x0 + (float)(redFrom / max) * wAll; g.DrawLine(rp, rx, by + bh + 8, x1, by + bh + 8); g.DrawLine(rp, rx, by + bh + 2, rx, by + bh + 8); g.DrawLine(rp, x1, by + bh + 2, x1, by + bh + 8);
            }
        }

        void Cell(Graphics g, Rectangle r, string label, string val, Color bg)
        {
            using (Brush b = new SolidBrush(bg)) g.FillRectangle(b, r);
            using (Brush k = new SolidBrush(Ink)) { g.DrawString(label, F(r.Height * 0.55f, false), k, r.X + 12, r.Y + (r.Height - r.Height * 0.55f * 1.35f) / 2); StringFormat sf = new StringFormat(); sf.Alignment = StringAlignment.Far; g.DrawString(val, F(r.Height * 0.58f, true), k, new RectangleF(r.X, r.Y + (r.Height - r.Height * 0.58f * 1.35f) / 2, r.Width - 28, r.Height), sf); }
        }
        void Box(Graphics g, Rectangle r, Color bg, string text, Color fg, float px, bool bold)
        {
            using (Brush b = new SolidBrush(bg)) g.FillRectangle(b, r);
            using (Brush k = new SolidBrush(fg)) { StringFormat sf = new StringFormat(); sf.Alignment = StringAlignment.Center; sf.LineAlignment = StringAlignment.Center; g.DrawString(text, F(px, bold), k, new RectangleF(r.X, r.Y, r.Width, r.Height), sf); }
        }
        void Indicator(Graphics g, Rectangle r, string text, Color bg) { Box(g, r, bg, text, Ink, 21, false); }
        void Led(Graphics g, Rectangle r, Color c) { int w = 14; using (Brush b = new SolidBrush(c)) g.FillRectangle(b, r.X + (r.Width - w) / 2, r.Y, w, w); }
        void Button(Graphics g, string id, Rectangle r, string text, bool enabled) { Button(g, id, r, text, enabled, false); }
        void Button(Graphics g, string id, Rectangle r, string text, bool enabled, bool armed)
        {
            hit[id] = Dev(r); Color bg = !enabled ? CellOff : (armed ? Color.FromArgb(190, 50, 40) : (hot == id ? CellHi : CellC));
            Box(g, r, bg, text, enabled ? White : Color.FromArgb(130, 130, 130), 22, false);
        }
        void Banner(Graphics g, Rectangle r, AcomState s)
        {
            string text; Color bg, fg = Ink;
            if (flash != null && DateTime.UtcNow < flashUntil) { Box(g, r, Color.FromArgb(70, 110, 170), flash, White, Math.Min(r.Height * 0.46f, 17f), true); return; }
            if (!link.Connected) { bg = link.Connecting ? Color.FromArgb(70, 110, 170) : Color.FromArgb(90, 90, 90); fg = White; text = link.Connecting ? "CONNEXION..." : (link.Status != null && link.Status.StartsWith("Connect") || link.Status == "Déconnecté" ? "DÉCONNECTÉ - cliquer pour connecter" : link.Status); hit["banner"] = Dev(r); }
            else if (s == null) { bg = Color.FromArgb(90, 90, 90); fg = White; text = "EN ATTENTE DES MESURES..."; }
            else if (s.ShuttingDown) { bg = Color.FromArgb(255, 150, 20); text = "AMPLIFIER IS SHUTTING DOWN"; }
            else if (s.Fault == null) { bg = AcomColors.Get(12); fg = White; text = "AMPLIFIER NORMAL"; }
            else { text = s.Fault.Text; if (s.Fault.Severity >= 3) { bg = AcomColors.Get(14); fg = White; } else bg = AcomColors.Get(13); }
            Box(g, r, bg, text, fg, r.Height * 0.52f, true);
        }
        void Table(Graphics g, AcomState s, int y0)
        {
            bool c = link.Connected && s != null;
            string[][] left = new string[][] {
                new[] { "FORWARD POWER:", c ? N(Math.Round(s.ForwardPowerW), "0") + " W" : "0 W" }, new[] { "REFLECTED POWER:", c ? N(Math.Round(s.ReflectedPowerW), "0") + " W" : "0 W" },
                new[] { "CARRIER FREQ:", c ? s.CarrierKhz + " Khz" : "0 Khz" }, new[] { "GAIN:", c ? N(Math.Round(s.GainDb, 1), "0.0") + " dB" : "0,0 dB" },
                new[] { "VCC5:", c ? N(Math.Round(s.Vcc5V, 1), "0.0") + " V" : "0,0 V" }, new[] { "RELAY VOLTAGE:", c ? N(Math.Round(s.Vcc26V), "0") + " V" : "0 V" },
                new[] { "PA TEMP:", c ? N(Math.Round(s.Pam1TempC), "0") + " C" : "0 C" } };
            string[][] right = new string[][] {
                new[] { "PA DC VOLTAGE:", c ? N(s.Hv1V, "0.0") + " V" : "0,0 V" }, new[] { "PA DC CURRENT:", c ? N(Math.Round(s.Id1A, 1), "0.0") + " A" : "0,0 A" },
                new[] { "PA DC POWER:", c ? N(Math.Round(s.Pam1DcPowerW), "0") + " W" : "0 W" }, new[] { "PA DISSIPATED PWR:", c ? N(Math.Round(s.Pam1DissW), "0") + " W" : "0 W" },
                new[] { "PA BIAS LEFT:", c ? N(Math.Round(s.Bias[0] / 1000.0, 2), "0.##") + " V" : "0 V" }, new[] { "PA BIAS RIGHT:", c ? N(Math.Round(s.Bias[1] / 1000.0, 2), "0.##") + " V" : "0 V" },
                new[] { "WORKING TIME:", c ? Work(s.ClockSeconds) : "---" } };
            for (int i = 0; i < 7; i++)
            {
                Cell(g, new Rectangle(0, y0 + i * 36, 398, 34), left[i][0], left[i][1], Tan);
                Cell(g, new Rectangle(402, y0 + i * 36, 398, 34), right[i][0], right[i][1], Tan);
            }
        }
    }

    // Fenetre d'information de l'ampli : independante (non modale), mise a jour en direct.
    public class AcomInfoForm : Form
    {
        readonly Func<string> text; readonly Label lb = new Label(); readonly Timer tmr = new Timer();
        public AcomInfoForm(Func<string> t, string title)
        {
            text = t; Text = title; BackColor = Color.FromArgb(40, 40, 40); ForeColor = Color.White; StartPosition = FormStartPosition.Manual; FormBorderStyle = FormBorderStyle.SizableToolWindow; ShowInTaskbar = false;
            ClientSize = new Size(560, 250); lb.Dock = DockStyle.Fill; lb.Font = new Font("Segoe UI", 10f); lb.ForeColor = Color.White; lb.Padding = new Padding(12); Controls.Add(lb);
            tmr.Interval = 1000; tmr.Tick += delegate { Upd(); }; tmr.Start(); Upd();
        }
        void Upd() { string s = text(); if (lb.Text != s) lb.Text = s; }
        protected override void Dispose(bool d) { if (d) tmr.Dispose(); base.Dispose(d); }
    }
}
