using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace HamRadioLink.Journal
{
    // Fenêtre sans bordure Windows : un cadre gris métal de 3 px entoure toute la fenêtre, barre de titre comprise (titre, réduire, agrandir, fermer).
    // La barre de titre sert à déplacer la fenêtre (double clic = agrandir) ; les bords et les coins servent à la redimensionner.
    public sealed class MetalTitleBar : Control
    {
        public const int Height0 = 28, Border = 3, Grip = 6;
        readonly Form f; int hover = -1, down = -1;   // 0 réduire, 1 agrandir, 2 fermer
        public MetalTitleBar(Form f)
        {
            this.f = f; Dock = DockStyle.Top; Height = Height0; DoubleBuffered = true; SetStyle(ControlStyles.ResizeRedraw | ControlStyles.Selectable, true); TabStop = false;
            f.TextChanged += delegate { Invalidate(); }; f.Resize += delegate { Invalidate(); };
        }
        Rectangle Btn(int i) { int w = 40; return new Rectangle(Width - (3 - i) * w, 0, w, Height); }
        int BtnAt(Point p) { for (int i = 0; i < 3; i++) if (Btn(i).Contains(p)) return i; return -1; }
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x84)   // WM_NCHITTEST : hors des boutons, le clic traverse jusqu'à la fenêtre (déplacement)
            {
                long lp = m.LParam.ToInt64(); Point p = PointToClient(new Point((short)(lp & 0xFFFF), (short)((lp >> 16) & 0xFFFF)));
                m.Result = BtnAt(p) >= 0 ? (IntPtr)1 : (IntPtr)(-1); return;
            }
            base.WndProc(ref m);
        }
        protected override void OnMouseMove(MouseEventArgs e) { int h = BtnAt(e.Location); if (h != hover) { hover = h; Invalidate(); } base.OnMouseMove(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = -1; down = -1; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { down = BtnAt(e.Location); Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            int b = BtnAt(e.Location); bool hit = e.Button == MouseButtons.Left && b >= 0 && b == down; down = -1; Invalidate();
            if (hit)
            {
                if (b == 0) f.WindowState = FormWindowState.Minimized;
                else if (b == 1) f.WindowState = f.WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized;
                else f.Close();
            }
            base.OnMouseUp(e);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; Rectangle r = ClientRectangle; g.SmoothingMode = SmoothingMode.AntiAlias;
            using (LinearGradientBrush lb = new LinearGradientBrush(r, Color.FromArgb(104, 110, 118), Color.FromArgb(66, 71, 78), 90f)) g.FillRectangle(lb, r);
            using (Pen p = new Pen(Color.FromArgb(150, 156, 164))) g.DrawLine(p, 0, 0, Width, 0);
            int x = 8; if (f.Icon != null) { try { g.DrawIcon(f.Icon, new Rectangle(8, (Height - 16) / 2, 16, 16)); } catch { } x = 30; }
            using (Font ft = new Font("Segoe UI", 9f)) using (Brush tb = new SolidBrush(Color.White)) using (StringFormat sf = new StringFormat { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                g.DrawString(f.Text, ft, tb, new RectangleF(x, 0, Width - x - 124, Height), sf);
            for (int i = 0; i < 3; i++)
            {
                Rectangle b = Btn(i); bool hv = hover == i, dn = down == i;
                if (hv || dn) using (Brush hb = new SolidBrush(i == 2 ? Color.FromArgb(dn ? 170 : 210, 196, 43, 28) : Color.FromArgb(dn ? 90 : 60, 255, 255, 255))) g.FillRectangle(hb, b);
                using (Pen gp = new Pen(Color.White, 1.2f))
                {
                    int cx = b.X + b.Width / 2, cy = b.Y + b.Height / 2;
                    if (i == 0) g.DrawLine(gp, cx - 5, cy + 3, cx + 5, cy + 3);
                    else if (i == 1)
                    {
                        if (f.WindowState == FormWindowState.Maximized) { g.DrawRectangle(gp, cx - 5, cy - 2, 7, 7); g.DrawLines(gp, new Point[] { new Point(cx - 2, cy - 2), new Point(cx - 2, cy - 5), new Point(cx + 5, cy - 5), new Point(cx + 5, cy + 2), new Point(cx + 2, cy + 2) }); }
                        else g.DrawRectangle(gp, cx - 5, cy - 5, 10, 10);
                    }
                    else { g.DrawLine(gp, cx - 5, cy - 5, cx + 5, cy + 5); g.DrawLine(gp, cx - 5, cy + 5, cx + 5, cy - 5); }
                }
            }
        }

        // ---- à appeler depuis la fenêtre
        [StructLayout(LayoutKind.Sequential)] struct PT { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)] struct MMI { public PT Reserved, MaxSize, MaxPos, MinTrack, MaxTrack; }
        public static CreateParams Params(CreateParams cp) { cp.Style |= 0x00020000 | 0x00010000 | 0x00080000 | 0x00040000; return cp; }   // MINIMIZEBOX | MAXIMIZEBOX | SYSMENU | THICKFRAME : réduction par la barre des tâches + accrochage Windows (bord haut = plein écran, côtés = moitié) ; le cadre natif est supprimé par WM_NCCALCSIZE
        // true si le message est traité (résultat dans m)
        public static bool Wnd(Form f, ref Message m)
        {
            if (m.Msg == 0x84)   // WM_NCHITTEST : bords et coins = redimensionnement, barre de titre = déplacement
            {
                long lp = m.LParam.ToInt64(); Point p = f.PointToClient(new Point((short)(lp & 0xFFFF), (short)((lp >> 16) & 0xFFFF)));
                if (f.WindowState == FormWindowState.Normal)
                {
                    bool l = p.X < Grip, r = p.X >= f.ClientSize.Width - Grip, t = p.Y < Grip, b = p.Y >= f.ClientSize.Height - Grip;
                    int h = t && l ? 13 : t && r ? 14 : b && l ? 16 : b && r ? 17 : l ? 10 : r ? 11 : t ? 12 : b ? 15 : 0;
                    if (h != 0) { m.Result = (IntPtr)h; return true; }
                }
                if (p.Y < Border + Height0) { m.Result = (IntPtr)2; return true; }   // HTCAPTION
                return false;
            }
            if (m.Msg == 0x83 && m.WParam != IntPtr.Zero) { m.Result = IntPtr.Zero; return true; }   // WM_NCCALCSIZE : pas de cadre natif (WS_THICKFRAME ne sert qu'à l'accrochage)
            if (m.Msg == 0x24)   // WM_GETMINMAXINFO : agrandir sans recouvrir la barre des tâches
            {
                MMI mi = (MMI)Marshal.PtrToStructure(m.LParam, typeof(MMI)); Screen sc = Screen.FromHandle(f.Handle); Rectangle wa = sc.WorkingArea, bd = sc.Bounds;
                mi.MaxPos.X = wa.X - bd.X; mi.MaxPos.Y = wa.Y - bd.Y; mi.MaxSize.X = wa.Width; mi.MaxSize.Y = wa.Height; mi.MinTrack.X = 600; mi.MinTrack.Y = 360; Marshal.StructureToPtr(mi, m.LParam, true); m.Result = IntPtr.Zero; return true;
            }
            return false;
        }
    }
}
