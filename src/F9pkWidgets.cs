using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Bouton à deux commandes concentriques (face « FTdx5000 F9PK ») : le centre règle la commande de l'élément (Def), l'anneau extérieur règle celle de Def.Outer.
    // Glisser ou molette sur le centre = commande intérieure ; sur l'anneau = commande extérieure ; double clic = retour au milieu. Maj = réglage fin.
    public class HKnob2 : HW
    {
        int vi, vo, dragY, dragV; bool dragging, dragOuter;
        string Cid { get { return Def.Share.Length > 0 ? Def.Share : Def.Id; } }
        Ctl Oc { get { return Rig != null && Rig.Def != null ? Rig.Def.Find(Def.Outer) : null; } }
        Ctl Pick(bool outer) { return outer ? Oc : Def; }
        int Mx(Ctl c) { return Rig != null && Rig.Def != null ? MeterCal.KnobMax(Rig.Def, c) : c.Max; }
        int Clamp(Ctl c, int v) { int mx = Mx(c); if (v < c.Min) v = c.Min; if (v > mx) v = mx; int st = Math.Max(1, c.Step); if (st > 1) v = (int)Math.Round(v / (double)st) * st; if (v < c.Min) v = c.Min; if (v > mx) v = mx; return v; }
        static int Rd(string s) { int v; return s != null && int.TryParse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out v) ? v : 0; }
        public override void Sync()
        {
            if (dragging || !Ready) return; Ctl o = Oc; int a = Rd(St(Cid)), b = o != null ? Rd(St(o.Id)) : 0;
            if (a != vi || b != vo) { vi = a; vo = b; Invalidate(); }
        }
        PointF Ctr { get { float k = T.Scale; float lh = 14 * k; float d = Dia; return new PointF(Width / 2f, TopH + 2 * k + d / 2f); } }
        float TopH { get { return Def.Fn.Length > 0 ? 26 * T.Scale : 13 * T.Scale; } }
        float Dia { get { float k = T.Scale; float lh = 14 * k; return Math.Max(10f, Math.Min(Width - 6 * k, Height - TopH - lh - 4 * k)); } }
        bool OnRing(Point p) { PointF c = Ctr; double r = Math.Sqrt((p.X - c.X) * (p.X - c.X) + (p.Y - c.Y) * (p.Y - c.Y)); return r > Dia * 0.30; }
        void User(bool outer, int v)
        {
            Ctl c = Pick(outer); if (c == null) return; v = Clamp(c, v); if (v == (outer ? vo : vi)) return;
            AfMute.Forget(Rig, c.Id); if (outer) vo = v; else vi = v; Invalidate(); if (Ready) Rig.Set(c, v.ToString());
        }
        protected override void Down(MouseEventArgs e) { Focus(); if (e.Button == MouseButtons.Left && (Def.Fn == "VFO-A" || Def.Fn == "VFO-B") && Ready) F9U.SelVfo(Rig, Def.Fn == "VFO-B"); if (e.Button == MouseButtons.Left) { dragOuter = OnRing(e.Location); dragging = true; dragY = e.Y; dragV = dragOuter ? vo : vi; Capture = true; } }
        protected override void Moving(MouseEventArgs e)
        {
            if (!dragging) return; Ctl c = Pick(dragOuter); if (c == null) return; double sens = (Control.ModifierKeys & Keys.Shift) != 0 ? 0.25 : 1.0;
            User(dragOuter, dragV + (int)((dragY - e.Y) * sens * (Mx(c) - c.Min) / (150.0 * T.Scale)));
        }
        protected override void Up(MouseEventArgs e) { dragging = false; Capture = false; }
        protected override void DblClick(MouseEventArgs e) { bool o = OnRing(e.Location); Ctl c = Pick(o); if (c == null) return; if (c.Mid != int.MinValue) User(o, c.Mid); else if (c.Min < 0 && c.Max > 0) User(o, 0); }
        protected override void Wheel(MouseEventArgs e)
        {
            Point p = PointToClient(Control.MousePosition); bool o = OnRing(p); Ctl c = Pick(o); if (c == null) return;
            int s = Math.Max(Math.Max(1, c.Step), (int)Math.Round((Mx(c) - c.Min) * WheelPct / 100.0)); if ((Control.ModifierKeys & Keys.Shift) != 0) s = Math.Max(Math.Max(1, c.Step), s / 4);
            User(o, (o ? vo : vi) + (e.Delta > 0 ? s : -s));
        }
        static double Frac(Ctl c, int v, int mx) { return mx > c.Min ? Math.Max(0, Math.Min(1, (v - c.Min) / (double)(mx - c.Min))) : 0; }
        protected override void Draw(Graphics g)
        {
            g.Clear(Parent != null ? Parent.BackColor : T.Panel); float k = T.Scale; float lh = 14 * k; float d = Dia; PointF c0 = Ctr; float cx = c0.X, cy = c0.Y; Ctl o = Oc;
            Color acc = Accent(T.Cyan), acc2 = Color.FromArgb(255, 176, 60);
            RectangleF R = new RectangleF(cx - d / 2, cy - d / 2, d, d);
            using (Brush b = new SolidBrush(Color.FromArgb(16, 18, 24))) g.FillEllipse(b, R);
            RectangleF ro = new RectangleF(R.X + 2.5f * k, R.Y + 2.5f * k, d - 5 * k, d - 5 * k);
            using (Pen p = new Pen(Color.FromArgb(58, 64, 76), 5f * k)) { p.StartCap = LineCap.Round; p.EndCap = LineCap.Round; g.DrawArc(p, ro, 135, 270); }
            if (o != null) { double t2 = Frac(o, vo, Mx(o)); using (Pen p = new Pen(acc2, 5f * k)) { p.StartCap = LineCap.Round; p.EndCap = LineCap.Round; if (t2 > 0.002) g.DrawArc(p, ro, 135, (float)(270 * t2)); } }
            float di = d * 0.56f; RectangleF ri = new RectangleF(cx - di / 2, cy - di / 2, di, di);
            using (Brush b = new SolidBrush(Color.FromArgb(40, 44, 54))) g.FillEllipse(b, ri);
            using (Pen p = new Pen(Color.FromArgb(96, 104, 120), 1.2f * k)) g.DrawEllipse(p, ri);
            double t = Frac(Def, vi, Mx(Def));
            RectangleF ai = new RectangleF(ri.X - 3 * k, ri.Y - 3 * k, di + 6 * k, di + 6 * k);
            using (Pen p = new Pen(acc, 2.5f * k)) { p.StartCap = LineCap.Round; p.EndCap = LineCap.Round; if (t > 0.002) g.DrawArc(p, ai, 135, (float)(270 * t)); }
            double ang = (135 + 270 * t) * Math.PI / 180.0; float rr = di / 2 - 3 * k;
            using (Pen p = new Pen(T.Text, 2f * k)) { p.EndCap = LineCap.Round; g.DrawLine(p, cx + (float)Math.Cos(ang) * rr * 0.25f, cy + (float)Math.Sin(ang) * rr * 0.25f, cx + (float)Math.Cos(ang) * rr, cy + (float)Math.Sin(ang) * rr); }
            bool have = Ready && St(Cid) != null, h2 = o != null && Ready && St(o.Id) != null; float ty = Def.Fn.Length > 0 ? 13 * k : 0;
            if (Def.Fn.Length > 0) F9U.Txt(g, Def.Fn, 6.5f, Def.Fn == "VFO-B" ? Color.Black : T.Text, new RectangleF(Width / 2f - 20 * k, 1 * k, 40 * k, 12 * k), StringAlignment.Center, true);
            F9U.Txt(g, Def.Label + " ⊙ " + (o != null ? o.Label : ""), FS(7f), T.Dim, new RectangleF(0, ty, Width, 12 * k), StringAlignment.Center, false);
            F9U.Txt(g, (have ? FmtVal(Def, vi, Rig) : "—") + " | " + (h2 ? FmtVal(o, vo, Rig) : "—"), FS(7f), acc, new RectangleF(0, Height - lh + 1 * k, Width, lh), StringAlignment.Center, true);
        }
    }

    // Curseur vertical (mélangeur du bas de la face « FTdx5000 F9PK ») : double d'une commande existante (Def.Share = identifiant du potentiomètre d'origine, qui reste seul à lire le poste).
    public class HSlide : HW
    {
        int val; bool dragging;
        Ctl Src { get { return Rig != null && Rig.Def != null ? Rig.Def.Find(Def.Share) : null; } }
        int Mx(Ctl c) { return Rig != null && Rig.Def != null ? MeterCal.KnobMax(Rig.Def, c) : c.Max; }
        int Clamp(Ctl c, int v) { int mx = Mx(c); if (v < c.Min) v = c.Min; if (v > mx) v = mx; int st = Math.Max(1, c.Step); if (st > 1) v = (int)Math.Round(v / (double)st) * st; if (v < c.Min) v = c.Min; if (v > mx) v = mx; return v; }
        public override void Sync()
        {
            if (dragging || !Ready) return; Ctl s = Src; if (s == null) return; string t = St(s.Id); int v;
            if (t != null && int.TryParse(t, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out v) && v != val) { val = v; Invalidate(); }
        }
        RectangleF Track { get { float k = T.Scale; return new RectangleF(Width / 2f - 3 * k, 16 * k, 6 * k, Height - 16 * k - 17 * k); } }
        void Set(int v) { Ctl s = Src; if (s == null) return; v = Clamp(s, v); string cur = St(s.Id); int rv; bool sent = Ready && !Rig.Loading; if (v == val && (!sent || cur == null || (int.TryParse(cur, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out rv) && rv == v))) return; AfMute.Forget(Rig, s.Id); val = v; Invalidate(); if (sent) Rig.Set(s, v.ToString()); }
        void At(Point p)
        {
            Ctl s = Src; if (s == null) return; RectangleF tr = Track; double f = 1.0 - (p.Y - tr.Y) / Math.Max(1.0, tr.Height); f = Math.Max(0, Math.Min(1, f));
            Set(s.Min + (int)Math.Round(f * (Mx(s) - s.Min)));
        }
        protected override void Down(MouseEventArgs e) { Focus(); if (e.Button == MouseButtons.Left && Ready && (Def.Fn == "MAIN" || Def.Fn == "SUB" || Def.Cond == "sub")) F9U.SelVfo(Rig, Def.Fn == "SUB" || Def.Cond == "sub"); if (e.Button == MouseButtons.Left && !LockPots) { dragging = true; Capture = true; At(e.Location); } }
        bool LockPots { get { return Rig != null && Rig.Get("lockpots") == "1"; } }   // touche « Lock pot. verticaux »
        protected override void Moving(MouseEventArgs e) { if (dragging && !LockPots) At(e.Location); }
        protected override void Up(MouseEventArgs e) { dragging = false; Capture = false; }
        protected override void DblClick(MouseEventArgs e) { Ctl s = Src; if (s == null || LockPots) return; if (s.Mid != int.MinValue) Set(s.Mid); else if (s.Min < 0 && s.Max > 0) Set(0); }
        protected override void Wheel(MouseEventArgs e)
        {
            Ctl s = Src; if (s == null || LockPots) return; int st = Math.Max(Math.Max(1, s.Step), (int)Math.Round((Mx(s) - s.Min) * WheelPct / 100.0)); if ((Control.ModifierKeys & Keys.Shift) != 0) st = Math.Max(Math.Max(1, s.Step), st / 4);
            Set(val + (e.Delta > 0 ? st : -st));
        }
        protected override void Draw(Graphics g)
        {
            g.Clear(Parent != null ? Parent.BackColor : T.Panel); float k = T.Scale; Ctl s = Src; if (s == null) return; RectangleF tr = Track; Color acc = Accent(T.Green);
            using (GraphicsPath p = T.Round(tr, 3 * k)) { using (Brush b = new SolidBrush(Color.FromArgb(12, 14, 18))) g.FillPath(b, p); using (Pen pn = new Pen(Color.FromArgb(70, 78, 92), 1f)) g.DrawPath(pn, p); }
            int mx = Mx(s); double f = mx > s.Min ? Math.Max(0, Math.Min(1, (val - s.Min) / (double)(mx - s.Min))) : 0; float y = tr.Bottom - (float)(f * tr.Height);
            using (Brush b = new SolidBrush(acc)) g.FillRectangle(b, tr.X + 1, y, tr.Width - 2, Math.Max(0, tr.Bottom - y));
            RectangleF hd = new RectangleF(Width / 2f - 9 * k, y - 5 * k, 18 * k, 10 * k);
            using (GraphicsPath p = T.Round(hd, 2 * k)) { using (Brush b = new SolidBrush(Color.FromArgb(150, 158, 172))) g.FillPath(b, p); using (Pen pn = new Pen(Color.FromArgb(230, 235, 245), 1f)) g.DrawPath(pn, p); }
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center; bool have = Ready && St(s.Id) != null;
                string bt = Def.Fn.Length > 0 ? Def.Fn : (have ? FmtVal(s, val, Rig) : "—"); Color bc = Def.Fn == "SUB" ? F9U.Cy : (have ? T.Text : T.Dim);
                using (Brush b = new SolidBrush(bc)) g.DrawString(bt, T.Fn("Segoe UI", FS(6.5f)), b, new RectangleF(-4 * k, Height - 15 * k, Width + 8 * k, 12 * k), sf);
                using (Brush b = new SolidBrush(Def.Fn == "SUB" || Def.Cond == "sub" ? F9U.Cy : T.Dim)) g.DrawString(Def.Label, T.Fn("Segoe UI", FS(6.5f)), b, new RectangleF(-4 * k, 1 * k, Width + 8 * k, 12 * k), sf);
            }
        }
    }
}
