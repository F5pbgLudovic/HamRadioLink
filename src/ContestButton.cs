using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Bouton volant « Contest » : petite fenêtre toujours au premier plan, qui ne prend ni le clavier ni la main à la fenêtre où l'on travaille. Clic : marche / arrêt ; glisser : le placer ; clic droit : ses réglages.
    public class ContestButton : Form
    {
        static ContestButton one; static readonly int[,] Sizes = { { 92, 30 }, { 124, 40 }, { 168, 54 } };
        readonly ToolTip tip = new ToolTip(); readonly Timer tm = new Timer(); int ver = -1; bool live, hot, moving; Point grab, from; MouseButtons held;

        public static bool Here { get { return one != null && !one.IsDisposed && one.Visible; } }
        public static ContestButton One { get { return one; } }
        // l'affiche ou l'enlève ; enlevé = « Prio Phone » arrêté, le poste n'est jamais laissé modifié sans rien à l'écran pour le dire
        public static void Put(bool on)
        {
            if (on) { if (one == null || one.IsDisposed) { one = new ContestButton(); one.Show(); } else one.Fit(); return; }
            Contest.Stop(); if (one != null) { ContestButton b = one; one = null; b.Close(); b.Dispose(); }
        }
        // raccourci clavier : même effet que le clic, dit par la voix
        public static void Press()
        {
            string no = Contest.Toggle(); if (Here) one.Tell(no); if (no != null && !Here) CatLog.Event("?", "Contest : " + no); if (Voice.On) Voice.Say(no ?? (Contest.On ? "Prio Phone, marche." : "Prio Phone, arrêt."), Voice.Info, null);
        }
        public static Action Settings;      // ouvre la fenêtre de réglage

        ContestButton()
        {
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; AutoScaleMode = AutoScaleMode.None; Text = "Contest"; AccessibleName = "Contest"; AccessibleRole = AccessibleRole.PushButton; Cursor = Cursors.Hand; DoubleBuffered = true; SetStyle(ControlStyles.ResizeRedraw, true);
            tip.ShowAlways = true; tip.AutoPopDelay = 12000; tip.SetToolTip(this, Help()); Fit(); tm.Interval = 120; tm.Tick += delegate { Look(); }; tm.Start(); Disposed += delegate { tm.Dispose(); tip.Dispose(); };
        }
        static string Help() { return Journal.Tr.T("Clic : Prio Phone, second clic : réglages d'avant") + "\n" + Journal.Tr.T("Clic droit : choisir les actions") + "\n" + Journal.Tr.T("Glisser : déplacer le bouton"); }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams { get { CreateParams p = base.CreateParams; p.ExStyle |= 0x08000000 | 0x80; return p; } }      // sans activation, absent de Alt + Tab
        protected override void WndProc(ref Message m) { if (m.Msg == 0x21) { m.Result = (IntPtr)3; return; } base.WndProc(ref m); }
        // taille choisie et place gardée ; un écran débranché depuis ne le fait pas disparaître
        void Fit()
        {
            float k = T.Dpi / 96f; int s = Contest.Size; Size = new Size((int)Math.Round(Sizes[s, 0] * k), (int)Math.Round(Sizes[s, 1] * k)); using (GraphicsPath p = T.Round(new RectangleF(0, 0, Width, Height), 7 * k)) Region = new Region(p);
            Rectangle wa = Screen.PrimaryScreen.WorkingArea; int x = Cfg.GetInt("contest.x", int.MinValue), y = Cfg.GetInt("contest.y", int.MinValue);
            if (x == int.MinValue || y == int.MinValue) { foreach (Form f in Application.OpenForms) if (f is Journal.LogbookForm && f.Visible) wa = Screen.FromControl(f).WorkingArea; x = wa.Right - Width - 60; y = wa.Top + 90; }
            wa = Screen.FromRectangle(new Rectangle(x, y, Width, Height)).WorkingArea; Location = new Point(Math.Max(wa.Left, Math.Min(x, wa.Right - Width)), Math.Max(wa.Top, Math.Min(y, wa.Bottom - Height))); Invalidate();
        }
        void Look()
        {
            Rig r = Contest.Active != null ? Contest.Active() : null; bool l = r != null && r.Connected; if (ver == Contest.Version && l == live) return; ver = Contest.Version; live = l; AccessibleName = Contest.On ? "Prio Phone" : "Contest"; tip.SetToolTip(this, Contest.Fault.Length > 0 ? Contest.Fault + "\n\n" + Help() : Help()); Invalidate();
        }
        void Tell(string why) { Look(); if (why != null) tip.Show(Journal.Tr.T(why), this, 0, Height + 4, 4000); }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hot = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hot = false; Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); held = e.Clicks > 1 ? MouseButtons.None : e.Button; grab = Cursor.Position; from = Location; moving = false; }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e); if (held != MouseButtons.Left) return; Point p = Cursor.Position; int dx = p.X - grab.X, dy = p.Y - grab.Y; if (!moving && Math.Abs(dx) < 5 && Math.Abs(dy) < 5) return; moving = true; Location = new Point(from.X + dx, from.Y + dy);
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e); MouseButtons h = held; held = MouseButtons.None; if (moving) { moving = false; Cfg.SetInt("contest.x", Left); Cfg.SetInt("contest.y", Top); Cfg.Save(); return; }
            if (h != e.Button || !ClientRectangle.Contains(e.Location)) return; if (h == MouseButtons.Left) Tell(Contest.Toggle()); else if (h == MouseButtons.Right && Settings != null) Settings();
        }
        public void TestMouse(MouseButtons b) { Point c = new Point(Width / 2, Height / 2); OnMouseDown(new MouseEventArgs(b, 1, c.X, c.Y, 0)); OnMouseUp(new MouseEventArgs(b, 1, c.X, c.Y, 0)); }      // pour les essais : un clic, sans toucher à la souris
        // couleurs choisies par l'opérateur, dans l'ordre : arrière-plan et texte au repos, arrière-plan et texte de « Prio Phone ». Rien d'écrit = couleur d'origine.
        static readonly string[] ColKeys = { "contest.col.fond", "contest.col.texte", "contest.col.fond.on", "contest.col.texte.on" }; static readonly Color[] ColDefs = { Color.FromArgb(48, 56, 72), Color.FromArgb(226, 233, 242), Color.FromArgb(200, 31, 27), Color.White };
        public static Color?[] Cols { get { Color?[] c = new Color?[4]; for (int i = 0; i < 4; i++) c[i] = T.Hex(Cfg.Get(ColKeys[i], "")); return c; } set { for (int i = 0; i < 4; i++) Cfg.Set(ColKeys[i], value[i].HasValue ? T.ToHex(value[i].Value) : ""); } }
        public static Color Shown(Color?[] c, int i) { return c[i] ?? ColDefs[i]; }
        static Color Mix(Color a, Color b, float p) { return Color.FromArgb((int)(a.R + (b.R - a.R) * p), (int)(a.G + (b.G - a.G) * p), (int)(a.B + (b.B - a.B) * p)); }
        protected override void OnPaint(PaintEventArgs e) { Draw(e.Graphics, ClientRectangle, T.Dpi / 96f, Contest.On, live, hot, Cols, Contest.Fault.Length > 0); }
        // le bouton, dessiné aussi dans sa fenêtre de réglage (aperçu des couleurs)
        public static void Draw(Graphics g, Rectangle r, float k, bool on, bool live, bool hot, Color?[] cols, bool fault)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit; Color? back = cols[on ? 2 : 0], text = cols[on ? 3 : 1];
            Color top = back ?? (on ? Color.FromArgb(232, 48, 40) : Color.FromArgb(62, 72, 90)), bot = back ?? (on ? Color.FromArgb(168, 14, 14) : Color.FromArgb(34, 41, 54)), fore = text.HasValue ? on || live ? text.Value : Mix(text.Value, Mix(top, bot, 0.5f), 0.4f) : on ? Color.White : live ? Color.FromArgb(226, 233, 242) : Color.FromArgb(150, 160, 174); if (hot) { top = ControlPaint.Light(top, 0.2f); bot = ControlPaint.Light(bot, 0.15f); }
            Color edge = back.HasValue || text.HasValue ? Mix(Mix(top, bot, 0.5f), fore, 0.5f) : on ? Color.FromArgb(255, 176, 168) : Color.FromArgb(120, 132, 152); using (LinearGradientBrush b = new LinearGradientBrush(r, top, bot, 90f)) g.FillRectangle(b, r); using (GraphicsPath p = T.Round(new RectangleF(1, 1, r.Width - 3, r.Height - 3), 6 * k)) using (Pen pen = new Pen(edge, 1.4f * k)) g.DrawPath(pen, p);
            string t = on ? "Prio Phone" : "Contest"; float px = r.Height * 0.44f; Font f = new Font("Segoe UI", px, FontStyle.Bold, GraphicsUnit.Pixel); while (px > 8 && g.MeasureString(t, f).Width > r.Width - 10 * k) { f.Dispose(); px -= 0.5f; f = new Font("Segoe UI", px, FontStyle.Bold, GraphicsUnit.Pixel); }
            using (f) using (StringFormat sf = T.Center()) using (Brush b = new SolidBrush(fore)) g.DrawString(t, f, b, new RectangleF(0, 0, r.Width, r.Height), sf);
            if (fault) { float d = r.Height * 0.3f; using (Brush b = new SolidBrush(Color.FromArgb(255, 190, 40))) g.FillEllipse(b, r.Width - d - 4 * k, 4 * k, d, d); using (Font q = new Font("Segoe UI", d * 0.75f, FontStyle.Bold, GraphicsUnit.Pixel)) using (StringFormat sf = T.Center()) g.DrawString("!", q, Brushes.Black, new RectangleF(r.Width - d - 4 * k, 4 * k, d, d), sf); }      // une action n'a pas pu se faire : le détail est dans l'info-bulle
        }
    }
}
