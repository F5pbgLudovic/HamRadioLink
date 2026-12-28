using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Éléments propres à la face « FTdx5000 F9PK » (Kind.F9, Ctl.Fn = nom de l'élément). Tous lisent et écrivent les commandes déjà définies du FTdx5000.
    public static class F9U
    {
        public static readonly Color Lime = Color.FromArgb(150, 230, 40), Cy = Color.FromArgb(110, 215, 245), Off = Color.FromArgb(78, 86, 100), Face = Color.FromArgb(18, 21, 28), Edge = Color.FromArgb(96, 106, 124), Red = Color.FromArgb(255, 80, 64), Orange = Color.FromArgb(255, 150, 40);
        public static void Txt(Graphics g, string s, float pt, Color c, RectangleF r, StringAlignment al, bool bold)
        {
            using (StringFormat sf = new StringFormat()) { sf.Alignment = al; sf.LineAlignment = StringAlignment.Center; sf.FormatFlags = StringFormatFlags.NoWrap; sf.Trimming = StringTrimming.None; using (Brush b = new SolidBrush(c)) g.DrawString(s, T.Fn(bold ? "Segoe UI Semibold" : "Segoe UI", pt), b, r, sf); }
        }
        public static void Key(Graphics g, RectangleF r, string s, bool on, Color acc, float pt, float k)
        {
            using (GraphicsPath p = T.Round(r, 3 * k))
            {
                using (Brush b = new SolidBrush(on ? Color.FromArgb(70, acc) : Color.FromArgb(30, 34, 44))) g.FillPath(b, p);
                using (Pen pn = new Pen(on ? acc : Edge, 1.2f)) g.DrawPath(pn, p);
            }
            Txt(g, s, pt, on ? Color.White : T.Text, r, StringAlignment.Center, true);
        }
        public static void Led(Graphics g, float x, float y, float d, bool on, Color c)
        {
            using (Brush b = new SolidBrush(on ? c : Color.FromArgb(54, 58, 66))) g.FillEllipse(b, x, y, d, d);
            using (Pen p = new Pen(Color.FromArgb(10, 12, 16), 1f)) g.DrawEllipse(p, x, y, d, d);
        }
        // un clic dans la zone d'un récepteur le sélectionne (comme la touche A / B)
        public static void SelVfo(Rig rig, bool b) { Ctl c = C(rig, "vs"); if (c != null && B(rig) != b) rig.Set(c, b ? "1" : "0"); }
        public static bool B(Rig rig) { return rig != null && rig.Get("vs") == "1"; }
        public static Ctl C(Rig rig, string id) { return rig != null && rig.Def != null ? rig.Def.Find(id) : null; }
        public static string V(Rig rig, string id) { return rig != null ? rig.Get(id) : null; }
        public static int N(Rig rig, string id) { int v; return int.TryParse(V(rig, id), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out v) ? v : 0; }
        public static bool On(Rig rig, string id) { Ctl c = C(rig, id); return c != null && rig.IsOn(c); }
        public static void SetOn(Rig rig, string id, bool on) { Ctl c = C(rig, id); if (c != null && rig.IsOn(c) != on) rig.Set(c, on ? c.OnSend : c.OffSend); }
        public static void Flip(Rig rig, string id) { Ctl c = C(rig, id); if (c != null) rig.Set(c, rig.IsOn(c) ? c.OffSend : c.OnSend); }
        public static void Do(Rig rig, string id) { Ctl c = C(rig, id); if (c != null) rig.Set(c, null); }
        public static string Label(Rig rig, string id)
        {
            Ctl c = C(rig, id); if (c == null) return ""; string v = V(rig, id); if (v == null) return "";
            if (c.K != Kind.Choice) return ""; Item[] l = c.ItemList; int i = Item.At(l, v); return i < 0 ? "" : l[i].Label;
        }
        // valeur suivante / précédente d'un choix (rotation)
        public static void Cycle(Rig rig, string id, int dir)
        {
            Ctl c = C(rig, id); if (c == null) return;
            if (c.K == Kind.Toggle) { Flip(rig, id); return; }
            if (c.K == Kind.Action) { rig.Set(c, null); return; }
            Item[] it = c.ItemList; if (it.Length == 0) return; int i = Item.At(it, V(rig, id));
            i = i < 0 ? 0 : (i + dir + it.Length) % it.Length; rig.Set(c, it[i].Code);
        }
        public static string Num(Rig rig, string id, int v) { Ctl c = C(rig, id); return c == null ? v.ToString() : HW.FmtVal(c, v, rig); }
    }

    // ------------------------------------------------------------------ bouton agissant sur le récepteur sélectionné (Share = commande du VFO-A, Outer = commande du VFO-B)
    // un clic = valeur suivante, la molette = valeur suivante ou précédente
    public class F9Sel : HW
    {
        string Cur { get { return F9U.B(Rig) && Def.Outer.Length > 0 ? Def.Outer : Def.Share; } }
        public override void Sync() { Invalidate(); }
        protected override void Down(MouseEventArgs e) { if (!Ready || e.Button != MouseButtons.Left) return; F9U.Cycle(Rig, Cur, 1); Invalidate(); }
        protected override void Wheel(MouseEventArgs e) { if (!Ready) return; F9U.Cycle(Rig, Cur, e.Delta > 0 ? 1 : -1); }
        protected override void Draw(Graphics g)
        {
            g.Clear(Parent != null ? Parent.BackColor : T.Panel); float k = T.Scale; Ctl c = Ready ? F9U.C(Rig, Cur) : null;
            bool on = Ready && c != null && ((c.K == Kind.Toggle && Rig.IsOn(c)) || (c.K == Kind.Choice && F9U.V(Rig, Cur) != null && F9U.Label(Rig, Cur).Length > 0 && F9U.Label(Rig, Cur) != "OFF"));
            RectangleF r = new RectangleF(1, 1, Width - 3, Height - 3); string val = c != null && c.K == Kind.Choice ? F9U.Label(Rig, Cur) : "";
            F9U.Key(g, r, "", on, F9U.Cy, 8f, k);
            F9U.Txt(g, Def.Label, FS(7f), T.Dim, new RectangleF(0, 3 * k, Width, Height * 0.4f), StringAlignment.Center, false);
            if (val.Length > 0) F9U.Txt(g, val, FS(9f), on ? Color.White : T.Text, new RectangleF(0, Height * 0.38f, Width, Height * 0.55f), StringAlignment.Center, true);
        }
    }

    // ------------------------------------------------------------------ interrupteur ON / OFF (haut = allumer, bas = éteindre avec confirmation)
    public class F9Power : HW
    {
        public override void Sync() { }
        protected override void Down(MouseEventArgs e)
        {
            if (!Ready || e.Button != MouseButtons.Left) return;
            if (e.Y < Height / 2) F9U.Do(Rig, "onoff"); else if (MessageBox.Show(FindForm(), "Éteindre le poste ?", "Poste", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes) F9U.Do(Rig, "poff");
        }
        protected override void Draw(Graphics g)
        {
            g.Clear(Parent != null ? Parent.BackColor : T.Panel); float k = T.Scale; RectangleF r = new RectangleF(2, 2, Width - 5, Height - 5);
            using (GraphicsPath p = T.Round(r, 4 * k)) { using (Brush b = new SolidBrush(Color.FromArgb(40, 44, 54))) g.FillPath(b, p); using (Pen pn = new Pen(F9U.Edge, 1.2f)) g.DrawPath(pn, p); }
            float d = Math.Min(Width, Height / 2f) * 0.5f, cx = Width / 2f, cy = Height / 2f;
            using (Pen p = new Pen(T.Text, 2f * k)) { g.DrawArc(p, cx - d / 2, cy - d / 2, d, d, -60, 300); g.DrawLine(p, cx, cy - d / 2 - 2 * k, cx, cy - 1 * k); }
            F9U.Txt(g, "ON", 6.5f, T.Dim, new RectangleF(0, 2 * k, Width, 12 * k), StringAlignment.Center, false); F9U.Txt(g, "OFF", 6.5f, T.Dim, new RectangleF(0, Height - 14 * k, Width, 12 * k), StringAlignment.Center, false);
        }
    }

    // ------------------------------------------------------------------ sélecteur rotatif METER (COMP ALC PO SWR ID VDD)
    public class F9Rot : HW
    {
        static readonly string[] nm = { "COMP", "ALC", "PO", "SWR", "ID", "VDD" };
        static readonly double[] an = { 200, 235, 270, 305, 340, 20 };
        public override void Sync() { Invalidate(); }
        int Cur { get { int v = F9U.N(Rig, Def.Share); return v < 0 || v > 5 ? 0 : v; } }
        PointF Ctr { get { return new PointF(Width / 2f, Height * 0.56f); } }
        float Rad { get { return Math.Min(Width * 0.22f, Height * 0.26f); } }
        void Go(int d) { Ctl m = F9U.C(Rig, Def.Share); if (m != null) Rig.Set(m, ((Cur + d + 6) % 6).ToString()); Invalidate(); }
        protected override void Down(MouseEventArgs e) { if (!Ready) return; if (e.Button == MouseButtons.Left) Go(1); else if (e.Button == MouseButtons.Right) Go(-1); }
        protected override void Wheel(MouseEventArgs e) { if (!Ready) return; Go(e.Delta > 0 ? 1 : -1); }
        protected override void Draw(Graphics g)
        {
            g.Clear(Parent != null ? Parent.BackColor : T.Panel); float k = T.Scale; PointF c = Ctr; float r = Rad; int cur = Ready ? Cur : 0;
            F9U.Txt(g, "METER", 7f, T.Dim, new RectangleF(0, 0, Width, 12 * k), StringAlignment.Center, false);
            using (Brush b = new SolidBrush(Color.FromArgb(16, 18, 24))) g.FillEllipse(b, c.X - r, c.Y - r, 2 * r, 2 * r);
            using (Pen p = new Pen(F9U.Edge, 1.5f * k)) g.DrawEllipse(p, c.X - r, c.Y - r, 2 * r, 2 * r);
            double ca = an[cur] * Math.PI / 180; using (Pen p = new Pen(F9U.Red, 2.5f * k)) g.DrawLine(p, c.X + (float)Math.Cos(ca) * r * 0.3f, c.Y + (float)Math.Sin(ca) * r * 0.3f, c.X + (float)Math.Cos(ca) * r * 0.95f, c.Y + (float)Math.Sin(ca) * r * 0.95f);
            for (int i = 0; i < 6; i++)
            {
                double a = an[i] * Math.PI / 180; float tx = c.X + (float)Math.Cos(a) * (r + 15 * k), ty = c.Y + (float)Math.Sin(a) * (r + 11 * k);
                F9U.Txt(g, nm[i], 6.5f, i == cur ? Color.White : T.Dim, new RectangleF(tx - 18 * k, ty - 6 * k, 36 * k, 12 * k), StringAlignment.Center, i == cur);
            }
        }
    }

    // ------------------------------------------------------------------ S-mètre et ROS à barres (haut gauche)
    public class F9Meter : HW
    {
        public override void Sync() { Invalidate(); }
        static readonly string[] sl = { "1", "3", "5", "7", "9", "+20", "+40", "+60" }; static readonly double[] sp = { 0.07, 0.19, 0.31, 0.43, 0.5, 0.67, 0.83, 1.0 };
        void Bar(Graphics g, RectangleF r, double f, bool sMode, float k)
        {
            int seg = Math.Max(3, (int)(3 * k)), gp = Math.Max(1, (int)k), n = Math.Max(1, (int)(r.Width / (seg + gp))), lit = (int)Math.Round(Math.Max(0, Math.Min(1, f)) * n);
            for (int q = 0; q < n; q++) { double pp = (q + 0.5) / n; Color c = sMode ? (pp > 0.5 ? F9U.Red : Color.White) : (pp > 0.62 ? F9U.Red : Color.White); if (q >= lit) c = Color.FromArgb(40, 150, 150, 150); using (Brush b = new SolidBrush(c)) g.FillRectangle(b, r.X + q * (seg + gp), r.Y, seg, r.Height); }
        }
        protected override void Draw(Graphics g)
        {
            g.Clear(Color.Black); float k = T.Scale; bool tx = Ready && Rig.Tx; int mt = Ready ? F9U.N(Rig, "meter") : 0; string[] ids = { "comp", "alc", "po", "swr", "idd", "vdd" }; string[] nm = { "COMP", "ALC", "PO", "SWR", "ID", "VDD" };
            double v = Ready ? (tx ? F9U.N(Rig, ids[Math.Max(0, Math.Min(5, mt))]) : F9U.N(Rig, "sm")) : 0;
            F9U.Txt(g, tx ? nm[Math.Max(0, Math.Min(5, mt))] : "S", 8f, Color.White, new RectangleF(4 * k, 6 * k, 38 * k, 16 * k), StringAlignment.Near, true);
            float x0 = 44 * k, w = Width - x0 - 14 * k; RectangleF br = new RectangleF(x0, 30 * k, w, 8 * k); Bar(g, br, v / 255.0, true, k);
            if (!tx) for (int i = 0; i < sl.Length; i++) F9U.Txt(g, sl[i], 6.5f, i >= 5 ? F9U.Red : Color.White, new RectangleF(x0 + (float)(sp[i] * w) - 14 * k, 16 * k, 28 * k, 12 * k), StringAlignment.Center, false);
            F9U.Txt(g, "dB", 5.5f, F9U.Red, new RectangleF(Width - 24 * k, 4 * k, 22 * k, 10 * k), StringAlignment.Far, false);
            double sw = Ready ? F9U.N(Rig, "swr") / 255.0 : 0; RectangleF sr = new RectangleF(x0, Height * 0.66f, w, 8 * k); Bar(g, sr, sw, false, k);
            F9U.Txt(g, "SWR", 6.5f, Color.White, new RectangleF(4 * k, Height * 0.66f - 4 * k, 40 * k, 14 * k), StringAlignment.Near, true);
            string[] ss = { "1.0", "1.5", "2.0", "3.0" }; double[] sq = { 0.0, 0.19, 0.37, 0.62 };
            for (int i = 0; i < 4; i++) F9U.Txt(g, ss[i], 6.5f, Color.White, new RectangleF(x0 + (float)(sq[i] * w) - 12 * k, Height * 0.66f + 10 * k, 24 * k, 12 * k), StringAlignment.Center, false);
        }
    }

    // ------------------------------------------------------------------ afficheur VFD : schéma des deux récepteurs, états, repères du clarifier
    public class F9Vfd : HW
    {
        public override void Sync() { Invalidate(); }
        protected override void Down(MouseEventArgs e) { if (!Ready || e.Button != MouseButtons.Left) return; F9U.SelVfo(Rig, e.Y > Height * 0.52f); Invalidate(); }
        static readonly string[] hd = { "ANT", "ATT", "FLT", "IPO", "R.FLT", "AGC" };
        void Col(Graphics g, RectangleF r, string[] items, int act, float k, bool dim)
        {
            float h = r.Height / items.Length;
            for (int i = 0; i < items.Length; i++) F9U.Txt(g, items[i], 6.5f, i == act ? F9U.Lime : Color.FromArgb(dim ? 40 : 64, 90, 100, 110), new RectangleF(r.X, r.Y + i * h, r.Width, h), StringAlignment.Center, i == act);
        }
        void Rx(Graphics g, RectangleF r, bool b, bool sel, float k)
        {
            string s = b ? "b" : ""; Rig rg = Rig;
            if (sel) using (Pen p = new Pen(Color.White, 1.5f)) g.DrawRectangle(p, r.X, r.Y, r.Width, r.Height);
            F9U.Led(g, r.X + 3 * k, r.Y + r.Height * 0.3f, 12 * k, true, Color.FromArgb(70, 130, 200)); F9U.Txt(g, b ? "B" : "A", 6.5f, Color.White, new RectangleF(r.X + 3 * k, r.Y + r.Height * 0.3f, 12 * k, 12 * k), StringAlignment.Center, true);
            float x = r.X + 20 * k, cw = (r.Width - 22 * k) / 6f; int ant = F9U.N(rg, "ant" + s) - 1; bool rxa = F9U.V(rg, "rxant" + s) == "1";
            Col(g, new RectangleF(x, r.Y + 2 * k, cw, r.Height - 4 * k), new[] { "1", "2", "3", "4", "RX" }, rxa ? 4 : ant, k, false);
            string at = F9U.Label(rg, "att" + s); Col(g, new RectangleF(x + cw, r.Y + 2 * k, cw, r.Height - 4 * k), new[] { "OFF", "-6dB", "-12dB", "-18dB" }, at == "OFF" ? 0 : at == "6 dB" ? 1 : at == "12 dB" ? 2 : at == "18 dB" ? 3 : -1, k, false);
            Col(g, new RectangleF(x + 2 * cw, r.Y + 2 * k, cw, r.Height - 4 * k), new[] { "VRF", "µ-T", "THRU" }, F9U.On(rg, b ? "vrfs" : "vrf") ? 0 : 2, k, false);
            string ip = F9U.Label(rg, "ipo" + s); Col(g, new RectangleF(x + 3 * cw, r.Y + 2 * k, cw, r.Height - 4 * k), new[] { "AMP1", "AMP2", "IPO1", "IPO2" }, ip == "AMP 1" ? 0 : ip == "AMP 2" ? 1 : ip == "IPO 1" ? 2 : ip == "IPO 2" ? 3 : -1, k, false);
            string rf = F9U.Label(rg, "rfil" + s); Col(g, new RectangleF(x + 4 * cw, r.Y + 2 * k, cw, r.Height - 4 * k - 10 * k), new[] { "300", "600", "3k", "6k", "15k" }, rf == "300 Hz" ? 0 : rf == "600 Hz" ? 1 : rf == "3 kHz" ? 2 : rf == "6 kHz" ? 3 : rf == "15 kHz" ? 4 : -1, k, false);
            F9U.Txt(g, "AUTO", 6.5f, rf == "AUTO" ? F9U.Lime : Color.FromArgb(64, 90, 100, 110), new RectangleF(x + 4 * cw - 4 * k, r.Bottom - 12 * k, cw + 8 * k, 10 * k), StringAlignment.Center, rf == "AUTO");
            string ag = F9U.Label(rg, "agc" + s); Col(g, new RectangleF(x + 5 * cw, r.Y + 2 * k, cw, r.Height - 4 * k), new[] { "AUTO", "FAST", "MID", "SLOW" }, ag == "AUTO" ? 0 : ag == "FAST" ? 1 : ag == "MID" ? 2 : ag == "SLOW" ? 3 : -1, k, false);
        }
        void Flags(Graphics g, RectangleF r, bool b, float k)
        {
            string s = b ? "b" : ""; string md = F9U.V(Rig, b ? "md1" : "md0") ?? ""; bool tx = Rig.Tx && (F9U.B(Rig) == b);
            bool lsb = md == "1", usb = md == "2", cw = md == "3" || md == "7", am = md == "5", fm = md == "4" || md == "B", rtty = md == "6" || md == "9", pkt = md == "8" || md == "C" || md == "A";
            string[][] rows = { new[] { "TX", "LSB", "USB", "CW" }, new[] { "BUSY", "AM", "FM", "NAR" }, new[] { "FAST", "RTTY", "PKT", "" }, new[] { "LOCK", "NB", "W", "" } };
            bool[][] st = { new[] { tx, lsb, usb, cw }, new[] { F9U.V(Rig, "busy" + (b ? "b" : "")) == "1", am, fm, F9U.On(Rig, "nar" + s) }, new[] { !b && F9U.On(Rig, "fast"), rtty, pkt, false }, new[] { !b && F9U.On(Rig, "lock"), F9U.V(Rig, "nb" + s) == "1" || F9U.V(Rig, "nb" + s) == "2", F9U.V(Rig, "nb" + s) == "2", false } };
            float rh = r.Height / 4f, cw4 = r.Width / 4f;
            for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) if (rows[i][j].Length > 0) F9U.Txt(g, rows[i][j], 6.5f, st[i][j] ? F9U.Lime : Color.FromArgb(70, 100, 140, 150), new RectangleF(r.X + j * cw4, r.Y + i * rh, cw4, rh), StringAlignment.Center, st[i][j]);
            for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) if (rows[i][j].Length > 0 && st[i][j]) { }
        }
        protected override void Draw(Graphics g)
        {
            g.Clear(Color.Black); if (!Ready) return; float k = T.Scale; bool selB = F9U.B(Rig); float w = Width, h = Height;
            using (Pen p = new Pen(Color.FromArgb(90, 110, 130), 1f)) g.DrawRectangle(p, 0, 0, w - 1, h - 1);
            float sx = 4 * k, schW = w * 0.40f; float hy = 4 * k, hh = 11 * k; float cw = (schW - 22 * k) / 6f;
            for (int i = 0; i < 6; i++) { RectangleF hr = new RectangleF(sx + 20 * k + i * cw + 1, hy, cw - 2, hh); using (Pen p = new Pen(F9U.Cy, 1f)) g.DrawRectangle(p, hr.X, hr.Y, hr.Width, hr.Height); F9U.Txt(g, hd[i], 5.5f, F9U.Cy, hr, StringAlignment.Center, false); }
            float ry = hy + hh + 3 * k, rhh = (h - ry - 4 * k) / 2f;
            Rx(g, new RectangleF(sx, ry, schW, rhh - 2 * k), false, !selB, k); Rx(g, new RectangleF(sx, ry + rhh, schW, rhh - 2 * k), true, selB, k);
            // S-mètre du récepteur sub (ligne en tête de son cadre)
            double s1 = F9U.N(Rig, "sm1") / 255.0; { float x0 = sx + 20 * k, wd = schW - 24 * k, y0 = ry + rhh - 1 * k; int n = 28, lit = (int)Math.Round(Math.Max(0, Math.Min(1, s1)) * n); for (int q = 0; q < n; q++) { Color c = q < lit ? (q > n / 2 ? F9U.Red : Color.White) : Color.FromArgb(40, 150, 150, 150); using (Brush b = new SolidBrush(c)) g.FillRectangle(b, x0 + q * wd / n, y0, wd / n - 1, 3 * k); } }
            float fx = sx + schW + 6 * k, fw = w * 0.20f;
            Flags(g, new RectangleF(fx, ry, fw, rhh - 4 * k), false, k); Flags(g, new RectangleF(fx, ry + rhh, fw, rhh - 4 * k), true, k);
            // indicateurs du haut et du bas
            float ix = fx + fw + 6 * k, iw = w - ix - 4 * k;
            string[] top = { "MONI", "KEYER", "BK-IN", "PROC", "TUNER", "HI-SWR" }; bool[] tv = { F9U.On(Rig, "moni"), F9U.On(Rig, "kr"), F9U.On(Rig, "bi"), F9U.On(Rig, "proc"), F9U.On(Rig, "tuner"), F9U.N(Rig, "swr") > 150 };
            for (int i = 0; i < 6; i++) F9U.Txt(g, top[i], 6f, tv[i] ? F9U.Lime : Color.FromArgb(70, 100, 140, 150), new RectangleF(ix + i * iw / 6f, 3 * k, iw / 6f, 11 * k), StringAlignment.Center, tv[i]);
            string[] bt = { "REC", "PLAY", "MIC EQ", "CLASS-A" }; bool[] bv = { false, false, F9U.On(Rig, "meq"), F9U.On(Rig, "classa") };
            for (int i = 0; i < 4; i++) F9U.Txt(g, bt[i], 6f, bv[i] ? F9U.Lime : Color.FromArgb(70, 100, 140, 150), new RectangleF(ix + i * iw / 4f, h * 0.585f, iw / 4f, 11 * k), StringAlignment.Center, bv[i]);
            // cadre du clarifier
            RectangleF cb = new RectangleF(ix + iw * 0.02f, h * 0.70f, iw * 0.98f, h * 0.27f); using (Pen p = new Pen(F9U.Cy, 1.2f)) g.DrawRectangle(p, cb.X, cb.Y, cb.Width, cb.Height);
            int off = F9U.N(Rig, "clar"); float mid = cb.X + cb.Width * 0.30f, sc = cb.Width * 0.50f;
            using (Pen p = new Pen(F9U.Cy, 1f)) { g.DrawLine(p, cb.X + 6 * k, cb.Y + 6 * k, mid + sc / 2 + 4 * k, cb.Y + 6 * k); for (int i = 0; i <= 10; i++) g.DrawLine(p, cb.X + 6 * k + i * (sc + 4 * k) / 10f, cb.Y + 6 * k, cb.X + 6 * k + i * (sc + 4 * k) / 10f, cb.Y + 6 * k + (i % 5 == 0 ? 5 : 3) * k); }
            float mx = cb.X + 6 * k + (float)((off + 9999) / 19998.0 * (sc + 4 * k)); using (Brush b = new SolidBrush(F9U.Orange)) g.FillRectangle(b, mx - 1.5f * k, cb.Y + 2 * k, 3 * k, 10 * k);
            bool cl = F9U.On(Rig, "clarrx") || F9U.On(Rig, "clartx"); string vm = F9U.V(Rig, "vm") ?? "0";
            F9U.Txt(g, "CLAR", 6f, cl ? F9U.Cy : Color.FromArgb(70, 100, 140, 150), new RectangleF(cb.X + cb.Width * 0.62f, cb.Y + 2 * k, 28 * k, 10 * k), StringAlignment.Near, cl);
            F9U.Txt(g, "MR", 6f, vm == "1" ? F9U.Cy : Color.FromArgb(70, 100, 140, 150), new RectangleF(cb.X + cb.Width * 0.77f, cb.Y + 2 * k, 20 * k, 10 * k), StringAlignment.Near, vm == "1");
            F9U.Txt(g, "MT", 6f, vm == "2" ? F9U.Cy : Color.FromArgb(70, 100, 140, 150), new RectangleF(cb.X + cb.Width * 0.89f, cb.Y + 2 * k, 20 * k, 10 * k), StringAlignment.Near, vm == "2");
            F9U.Txt(g, (off / 1000.0).ToString("0.000", CultureInfo.InvariantCulture), 11f, F9U.Lime, new RectangleF(cb.X + cb.Width * 0.5f, cb.Y + cb.Height * 0.38f, cb.Width * 0.48f, cb.Height * 0.58f), StringAlignment.Far, true);
        }
    }

    // ------------------------------------------------------------------ clavier : touches de bande ; ENT ouvre la saisie directe d'une fréquence (chiffres puis ENT)
    public class F9Keys : HW
    {
        static readonly string[] lab = { "1.8", "3.5", "7.0", "10", "14", "18", "21", "24.5", "28/29", "GEN", "50", "ENT" };
        static readonly string[] dig = { "1", "2", "3", "4", "5", "6", "7", "8", "9", ".", "0", "" };
        static readonly string[] bnd = { "1.8", "3.5", "7", "10", "14", "18", "21", "24.5", "28", "GEN", "50", "" };
        bool entry, rot; string buf = ""; int entAt, rotHeld = -1;   // rot = commande du rotor (ENT maintenu 2 s) : touches 3.5 / 7.0 = gauche / droite, 14 / 18 = vitesse - / +
        public override void Sync() { Invalidate(); }
        RectangleF Cell(int i) { float k = T.Scale; float top = 14 * k, w = (Width - 4 * k) / 3f, h = (Height - top - 2 * k) / 4f; return new RectangleF(2 * k + (i % 3) * w + 2, top + (i / 3) * h + 2, w - 4, h - 4); }
        protected override void Down(MouseEventArgs e)
        {
            if (!Ready || e.Button != MouseButtons.Left) return; int hit = -1; for (int i = 0; i < 12; i++) if (Cell(i).Contains(e.Location)) hit = i; if (hit < 0) return;
            if (hit == 11) { entAt = Environment.TickCount; rotHeld = 11; return; }   // ENT : bref = saisie directe, 2 s = commande du rotor (traité au relâchement)
            if (rot) { int cm = hit == 1 ? 1 : hit == 2 ? 2 : hit == 4 ? 3 : hit == 5 ? 4 : -1; if (cm > 0) { Rig.Raw("RO" + cm + ";"); rotHeld = hit; } Invalidate(); return; }
            if (entry) { if (hit == 9) { if (buf.IndexOf('.') < 0) buf += "."; } else if (buf.Length < 8) buf += dig[hit]; Invalidate(); return; }
            Ctl bd = F9U.C(Rig, "band"); if (bd == null) return; foreach (Item it in bd.ItemList) if (it.Label == bnd[hit]) { Rig.Set(bd, it.Code); break; }
        }
        protected override void Up(MouseEventArgs e)
        {
            if (rotHeld < 0 || !Ready) return; int h = rotHeld; rotHeld = -1;
            if (h == 11) { if (Environment.TickCount - entAt >= 2000) { rot = true; entry = false; } else if (rot) { rot = false; Rig.Raw("RO0;"); } else if (!entry) { entry = true; buf = ""; } else { entry = false; Commit(); } }
            else if (h == 1 || h == 2) Rig.Raw("RO0;");   // la rotation s'arrête au relâchement
            Invalidate();
        }
        void Commit()
        {
            if (buf.Length == 0) return; double v; if (!double.TryParse(buf, NumberStyles.Float, CultureInfo.InvariantCulture, out v)) return; bool dot = buf.IndexOf('.') >= 0;
            long hz = dot || buf.Length <= 2 ? (long)Math.Round(v * 1000000) : (long)Math.Round(v * 1000); Ctl f = F9U.C(Rig, F9U.B(Rig) ? "fb" : "fa"); if (f == null || hz < 30000 || hz > Rig.Def.MaxFreq) return; Rig.Set(f, hz.ToString());
        }
        protected override void Draw(Graphics g)
        {
            g.Clear(Parent != null ? Parent.BackColor : T.Panel); float k = T.Scale;
            F9U.Txt(g, rot ? "ROTOR  ◄ 3.5  7.0 ►  vitesse 14 −  18 +" : entry ? "ENT  " + buf : "BAND", 7.5f, entry || rot ? F9U.Orange : T.Dim, new RectangleF(2 * k, 0, Width - 4 * k, 14 * k), StringAlignment.Near, entry);
            Ctl bd = Ready ? F9U.C(Rig, "band") : null; int bi = bd == null ? -1 : Radios.BandAt(bd.ItemList, Rig.GetL(F9U.B(Rig) ? "fb" : "fa")); string cur = bi < 0 ? "" : bd.ItemList[bi].Label;      // le poste ne donne pas sa bande : elle vient de la fréquence, pas de la dernière touche
            for (int i = 0; i < 12; i++) { RectangleF c = Cell(i); bool on = (i == 11 && (entry || rot)) || (!entry && i < 11 && bnd[i].Length > 0 && cur == bnd[i]); F9U.Key(g, c, lab[i], on, i == 11 ? F9U.Orange : F9U.Cy, FS(9f), k); if (dig[i].Length > 0) F9U.Txt(g, dig[i], 6f, F9U.Red, new RectangleF(c.Right - 12 * k, c.Bottom - 12 * k, 11 * k, 11 * k), StringAlignment.Far, false); }
        }
    }

    // ------------------------------------------------------------------ touches de mode : un second appui sur la même touche passe au mode voisin (CW / CW-R, AM / FM / FM-N, RTTY-L / RTTY-U, PKT-L / PKT-U / PKT-FM)
    public class F9Modes : HW
    {
        static readonly string[] nm = { "LSB", "USB", "CW", "AM/FM", "RTTY", "PKT" };
        static readonly string[][] cd = { new[] { "1" }, new[] { "2" }, new[] { "3", "7" }, new[] { "5", "4", "B" }, new[] { "6", "9" }, new[] { "8", "C", "A" } };
        public override void Sync() { Invalidate(); }
        string Id { get { return F9U.B(Rig) ? "md1" : "md0"; } }
        RectangleF Cell(int i) { float w = Width / 2f, h = Height / 3f; return new RectangleF((i % 2) * w + 2, (i / 2) * h + 2, w - 4, h - 4); }
        int Which(string md) { for (int i = 0; i < 6; i++) foreach (string c in cd[i]) if (c == md) return i; return -1; }
        protected override void Down(MouseEventArgs e)
        {
            if (!Ready || e.Button != MouseButtons.Left) return; Ctl m = F9U.C(Rig, Id); if (m == null) return; string md = F9U.V(Rig, Id) ?? "";
            for (int i = 0; i < 6; i++) if (Cell(i).Contains(e.Location)) { string[] l = cd[i]; int j = Array.IndexOf(l, md); Rig.Set(m, l[j < 0 ? 0 : (j + 1) % l.Length]); Invalidate(); return; }
        }
        protected override void Draw(Graphics g)
        {
            g.Clear(Parent != null ? Parent.BackColor : T.Panel); float k = T.Scale; string md = Ready ? (F9U.V(Rig, Id) ?? "") : ""; int cur = Which(md);
            for (int i = 0; i < 6; i++) { string t = nm[i]; if (i == cur && cd[i].Length > 1) t = F9U.Label(Rig, Id); F9U.Key(g, Cell(i), t, i == cur, F9U.Cy, FS(9f), k); }
        }
    }

    // ------------------------------------------------------------------ groupe de fonctions d'un récepteur (afficheur + 9 touches + bouton multifonction) : Ref = "a" ou "b"
    public class F9Fn : HW
    {
        int sel = 1; bool dragging; int dragY, dragV;
        static readonly string[] nm = { "SHIFT", "WIDTH", "CONT", "NOTCH", "VRF" };
        string S { get { return Def.Ref == "b" ? "b" : ""; } }
        string KId(int f) { switch (f) { case 0: return "shift" + S; case 1: return "width" + S; case 2: return "contf" + (S == "b" ? "b" : ""); case 3: return "notchf" + S; default: return "vrfpos" + S; } }
        Ctl Kc { get { return F9U.C(Rig, KId(sel)); } }
        public override void Sync() { Invalidate(); }
        RectangleF Disp { get { return new RectangleF(0, 0, Width, Height * 0.14f); } }
        RectangleF Btn(int i) { float w = (Width - 4) / 3f, top = Height * 0.17f, h = Height * 0.105f; return new RectangleF(2 + (i % 3) * w + 2, top + (i / 3) * (h + 3) , w - 4, h); }
        PointF KC { get { return new PointF(Width / 2f, Height * 0.77f); } }
        float KD { get { return Math.Min(Width * 0.92f, Height * 0.40f); } }
        int Mx(Ctl c) { return MeterCal.KnobMax(Rig.Def, c); }
        int Clamp(Ctl c, int v) { int mx = Mx(c); if (v < c.Min) v = c.Min; if (v > mx) v = mx; int st = Math.Max(1, c.Step); if (st > 1) v = (int)Math.Round(v / (double)st) * st; return Math.Max(c.Min, Math.Min(mx, v)); }
        void Put(int d) { Ctl c = Kc; if (c == null) return; int v = F9U.N(Rig, c.Id); Rig.Set(c, Clamp(c, v + d).ToString()); Invalidate(); }
        void Reset()
        {
            Ctl c = Kc; if (c == null) return;
            if (sel == 0) Rig.Set(c, "0"); else if (sel == 1) Rig.Set(c, "0");   // WIDTH : P2 = 00 = largeur par défaut du mode (manuel CAT, commande SH) else if (sel == 2) Rig.Set(c, "10"); else if (sel == 3) Rig.Set(c, "150"); else Rig.Raw("VF" + (S == "b" ? "1" : "0") + "2+0;");
        }
        protected override void Down(MouseEventArgs e)
        {
            if (!Ready || e.Button != MouseButtons.Left) return; F9U.SelVfo(Rig, S == "b");
            for (int i = 0; i < 9; i++) if (Btn(i).Contains(e.Location))
            {
                string vrf = S == "b" ? "vrfs" : "vrf", nt = "notch" + S, cn = "cont" + S;
                switch (i)
                {
                    case 0: if (sel == 4) F9U.Flip(Rig, vrf); else { sel = 4; F9U.SetOn(Rig, vrf, true); } break;
                    case 1: sel = 0; break;
                    case 2: if (sel == 2) F9U.Cycle(Rig, cn, 1); else { sel = 2; if (F9U.V(Rig, cn) == "00") F9U.Cycle(Rig, cn, 1); } break;
                    case 3: if (sel == 3) F9U.Flip(Rig, nt); else { sel = 3; F9U.SetOn(Rig, nt, true); } break;
                    case 4: sel = 1; break;
                    case 5: Reset(); break;
                    case 6: F9U.Flip(Rig, "dnr" + S); break;
                    case 8: F9U.Flip(Rig, "dnf" + S); break;
                }
                Invalidate(); return;
            }
            PointF c = KC; double r = Math.Sqrt((e.X - c.X) * (e.X - c.X) + (e.Y - c.Y) * (e.Y - c.Y)); if (r <= KD / 2) { dragging = true; dragY = e.Y; Ctl kc = Kc; dragV = kc != null ? F9U.N(Rig, kc.Id) : 0; Capture = true; }
        }
        protected override void Moving(MouseEventArgs e) { if (!dragging) return; Ctl c = Kc; if (c == null) return; double sens = (Control.ModifierKeys & Keys.Shift) != 0 ? 0.25 : 1.0; int v = Clamp(c, dragV + (int)((dragY - e.Y) * sens * (Mx(c) - c.Min) / (150.0 * T.Scale))); if (v != F9U.N(Rig, c.Id)) Rig.Set(c, v.ToString()); Invalidate(); }
        protected override void Up(MouseEventArgs e) { dragging = false; Capture = false; }
        protected override void Wheel(MouseEventArgs e) { Ctl c = Kc; if (!Ready || c == null) return; int s = HKnob.NotchOf(c, Mx(c)); if ((Control.ModifierKeys & Keys.Shift) != 0) s = Math.Max(Math.Max(1, c.Step), s / 4); Put(e.Delta > 0 ? s : -s); }
        protected override void Draw(Graphics g)
        {
            g.Clear(Parent != null ? Parent.BackColor : T.Panel); float k = T.Scale; if (!Ready) return; bool b = S == "b";
            using (Brush bb = new SolidBrush(Color.Black)) g.FillRectangle(bb, Disp); using (Pen p = new Pen(F9U.Edge, 1f)) g.DrawRectangle(p, Disp.X, Disp.Y, Disp.Width - 1, Disp.Height - 1);
            string name = nm[sel]; if (sel == 2 && F9U.V(Rig, "cont" + S) == "02") name = "APF"; Ctl kc = Kc; int v = kc != null ? F9U.N(Rig, kc.Id) : 0; string val = kc != null ? HW.FmtVal(kc, v, Rig) : "";
            F9U.Txt(g, name, FS(12f), Color.FromArgb(40, 120, 170), new RectangleF(6 * k, 0, Width * 0.5f, Disp.Height), StringAlignment.Near, true); F9U.Txt(g, val, FS(12f), Color.FromArgb(40, 120, 170), new RectangleF(Width * 0.4f, 0, Width * 0.58f, Disp.Height), StringAlignment.Far, true);
            string[] bl = { "VRF/µ-T", "SHIFT", "CONT/APF", "NOTCH", "WIDTH", "RESET", "DNR", b ? "VFO-B" : "VFO-A", "DNF" };
            bool[] on = { F9U.On(Rig, b ? "vrfs" : "vrf"), sel == 0, F9U.V(Rig, "cont" + S) != "00" && F9U.V(Rig, "cont" + S) != null, F9U.On(Rig, "notch" + S), sel == 1, false, F9U.On(Rig, "dnr" + S), false, F9U.On(Rig, "dnf" + S) };
            bool[] cur = { sel == 4, sel == 0, sel == 2, sel == 3, sel == 1, false, false, false, false };
            for (int i = 0; i < 9; i++)
            {
                RectangleF r = Btn(i); if (i == 7) { F9U.Txt(g, bl[i], 6.5f, F9U.Cy, r, StringAlignment.Center, true); continue; }
                F9U.Key(g, r, "", cur[i] || on[i], cur[i] ? F9U.Red : F9U.Cy, 7f, k); F9U.Txt(g, bl[i], FS(6.5f), T.Text, r, StringAlignment.Center, true);
                F9U.Led(g, r.X + 3 * k, r.Y + r.Height / 2f - 2.5f * k, 5 * k, cur[i] || on[i], cur[i] ? F9U.Red : F9U.Lime);
            }
            PointF c = KC; float d = KD; Ctl kk = Kc; double t = kk != null && Mx(kk) > kk.Min ? Math.Max(0, Math.Min(1, (v - kk.Min) / (double)(Mx(kk) - kk.Min))) : 0;
            using (Brush bb = new SolidBrush(Color.FromArgb(16, 18, 24))) g.FillEllipse(bb, c.X - d / 2, c.Y - d / 2, d, d); using (Pen p = new Pen(F9U.Edge, 2f * k)) g.DrawEllipse(p, c.X - d / 2, c.Y - d / 2, d, d);
            RectangleF ar = new RectangleF(c.X - d / 2 + 4 * k, c.Y - d / 2 + 4 * k, d - 8 * k, d - 8 * k); using (Pen p = new Pen(Color.FromArgb(60, 66, 78), 3f * k)) g.DrawArc(p, ar, 135, 270); using (Pen p = new Pen(b ? F9U.Cy : F9U.Lime, 3f * k)) if (t > 0.002) g.DrawArc(p, ar, 135, (float)(270 * t));
            double an = (135 + 270 * t) * Math.PI / 180; using (Pen p = new Pen(Color.White, 2.5f * k)) g.DrawLine(p, c.X + (float)Math.Cos(an) * d * 0.18f, c.Y + (float)Math.Sin(an) * d * 0.18f, c.X + (float)Math.Cos(an) * d * 0.40f, c.Y + (float)Math.Sin(an) * d * 0.40f);
        }
    }

    // ------------------------------------------------------------------ boutons du bloc de droite sous l'afficheur de fréquence : CLAR RX / CLEAR / CLAR TX, CLAR/GRP, BAND/MCH, A/B
    public static class F9State { public static int SubMode; public static bool Grp; }
    public class F9Clar : HW
    {
        public override void Sync() { Invalidate(); }
        RectangleF Btn(int i) { float w = (Width - 4) / 3f, h = Height * 0.24f; return new RectangleF(2 + (i % 3) * w + 2, Height * 0.12f + (i / 3) * Height * 0.46f, w - 4, h); }
        int hold = -1, holdAt;
        // CLAR/GRP : appui bref = clarifier, 1 s = groupe ; BAND/MCH : appui bref = bande, 1 s = canal mémoire (manuel d'utilisation)
        protected override void Up(MouseEventArgs e)
        {
            if (hold < 0) return; bool lg = Environment.TickCount - holdAt >= 1000; int h = hold; hold = -1;
            if (h == 3) F9State.Grp = lg && !F9State.Grp; else if (h == 4) { int nv = lg ? 2 : 1; F9State.SubMode = F9State.SubMode == nv ? 0 : nv; }
            Invalidate();
        }
        void Sub2(string pre, bool on) { Rig.Raw(pre + (on ? "3" : "2") + ";"); }
        protected override void Down(MouseEventArgs e)
        {
            if (!Ready) return; for (int i = 0; i < 6; i++) if (Btn(i).Contains(e.Location))
            {
                bool right = e.Button == MouseButtons.Right;
                switch (i)
                {
                    case 0: if (right) Sub2("FS", !(F9U.N(Rig, "fast") >= 6)); else F9U.Flip(Rig, "clarrx"); break;
                    case 1: F9U.Do(Rig, "clr"); break;
                    case 2: if (right) Sub2("LK", !(F9U.N(Rig, "lock") >= 6)); else F9U.Flip(Rig, "clartx"); break;
                    case 3: case 4: if (!right) { hold = i; holdAt = Environment.TickCount; } break;   // appui bref ou d'une seconde : traité au relâchement
                    case 5: F9U.Cycle(Rig, "vs", 1); break;
                }
                Invalidate(); return;
            }
        }
        protected override void Draw(Graphics g)
        {
            g.Clear(Parent != null ? Parent.BackColor : T.Panel); float k = T.Scale; if (!Ready) return; bool selB = F9U.B(Rig);
            string[] top = { "RX CLAR", "CLEAR", "TX CLAR" }, sec = { "FAST", "", "LOCK" }, bl = { F9State.Grp ? "GRP" : "CLAR/GRP", "BAND/MCH", "A/B" };
            bool[] on = { F9U.On(Rig, "clarrx"), false, F9U.On(Rig, "clartx"), F9State.Grp, F9State.SubMode != 0, selB };
            for (int i = 0; i < 6; i++)
            {
                RectangleF r = Btn(i); string t = i < 3 ? top[i] : (i == 4 ? (F9State.SubMode == 1 ? "BAND" : F9State.SubMode == 2 ? "MCH" : "BAND/MCH") : bl[i - 3]);
                F9U.Key(g, r, "", on[i], i == 5 ? F9U.Orange : F9U.Cy, 7f, k); F9U.Txt(g, t, FS(6.5f), T.Text, r, StringAlignment.Center, true);
            }
            F9U.Txt(g, sec[0], 6f, F9U.N(Rig, "fast") >= 6 ? F9U.Cy : T.Dim, new RectangleF(2, 0, Width / 3f, Height * 0.12f), StringAlignment.Center, false);
            F9U.Txt(g, sec[2], 6f, F9U.N(Rig, "lock") >= 6 ? F9U.Cy : T.Dim, new RectangleF(Width * 2 / 3f, 0, Width / 3f, Height * 0.12f), StringAlignment.Center, false);
            F9U.Txt(g, "RX", 6.5f, T.Dim, new RectangleF(2, Height * 0.84f, Width / 3f, Height * 0.15f), StringAlignment.Center, false);
            F9U.Txt(g, "CLAR", 6.5f, T.Dim, new RectangleF(Width / 3f - 8 * k, Height * 0.84f, Width / 6f, Height * 0.15f), StringAlignment.Center, false);
            F9U.Txt(g, "VFO-B", 6.5f, selB ? Color.Black : F9U.Cy, new RectangleF(Width / 2f - 12 * k, Height * 0.84f, 34 * k, Height * 0.15f), StringAlignment.Center, true);
            F9U.Txt(g, "TX", 6.5f, T.Dim, new RectangleF(Width * 2 / 3f, Height * 0.84f, Width / 3f, Height * 0.15f), StringAlignment.Center, false);
        }
    }

    // ------------------------------------------------------------------ bloc du bas à droite : VFO B, SPLIT, QSX, échelle de fréquence du VFO-B, décalages rapides
    public class F9Panel : HW
    {
        static readonly int[] spans = { 1, 3, 10, 30 }; static readonly int[] offs = { -10, -5, -3, -2, -1, 0, 1, 2, 3, 5, 10 }; int span = 1;
        public override void Sync() { Invalidate(); }
        RectangleF R(float x, float y, float w, float h) { return new RectangleF(x * Width, y * Height, w * Width, h * Height); }
        RectangleF Ruler { get { return R(0.0f, 0.38f, 1.0f, 0.30f); } }
        RectangleF Row(int i) { float w = 1f / 13f; return R(i * w, 0.76f, w * 0.94f, 0.20f); }
        double Qsx { get { long a = Rig.GetL("fa"), b = Rig.GetL("fb"); return (b - a) / 1000.0; } }
        void SetOff(double kHz) { Ctl f = F9U.C(Rig, "fb"); long a = Rig.GetL("fa"); if (f == null || a <= 0) return; long nf = a + (long)Math.Round(kHz * 1000); if (nf < 30000 || nf > Rig.Def.MaxFreq) return; F9U.SetOn(Rig, "split", true); Rig.Set(f, nf.ToString()); }
        protected override void Down(MouseEventArgs e)
        {
            if (!Ready || e.Button != MouseButtons.Left) return;
            if (R(0.0f, 0.04f, 0.17f, 0.26f).Contains(e.Location)) { F9U.Cycle(Rig, "vs", 1); return; }
            if (R(0.27f, 0.04f, 0.17f, 0.26f).Contains(e.Location)) { F9U.Flip(Rig, "split"); return; }
            if (R(0.84f, 0.04f, 0.07f, 0.26f).Contains(e.Location)) { int i = Array.IndexOf(spans, span); span = spans[(Math.Max(0, i) + spans.Length - 1) % spans.Length]; Invalidate(); return; }
            if (R(0.92f, 0.04f, 0.07f, 0.26f).Contains(e.Location)) { int i = Array.IndexOf(spans, span); span = spans[(Math.Max(0, i) + 1) % spans.Length]; Invalidate(); return; }
            if (Ruler.Contains(e.Location)) { long fb = Rig.GetL("fb"); Ctl f = F9U.C(Rig, "fb"); if (f == null || fb <= 0) return; long nf = fb + (long)Math.Round((e.X / (double)Width) * span * 1000.0 * 1.15); nf = nf / 100 * 100; if (nf >= 30000 && nf <= Rig.Def.MaxFreq) Rig.Set(f, nf.ToString()); return; }
            if (Row(0).Contains(e.Location)) { SetOff(Math.Round(Qsx - 0.1, 2)); return; }
            if (Row(12).Contains(e.Location)) { SetOff(Math.Round(Qsx + 0.1, 2)); return; }
            for (int i = 0; i < 11; i++) if (Row(i + 1).Contains(e.Location)) { SetOff(offs[i]); return; }
        }
        protected override void Draw(Graphics g)
        {
            g.Clear(Color.Black); float k = T.Scale; if (!Ready) return; bool selB = F9U.B(Rig), sp = F9U.On(Rig, "split"); Color c = Color.FromArgb(40, 140, 180);
            RectangleF vb = R(0.0f, 0.04f, 0.17f, 0.26f); F9U.Key(g, vb, "VFO B", selB, c, 9f, k);
            RectangleF sb = R(0.27f, 0.04f, 0.17f, 0.26f); F9U.Key(g, sb, "SPLIT", sp, c, 9f, k);
            RectangleF qb = R(0.46f, 0.04f, 0.30f, 0.26f); using (Pen p = new Pen(Color.FromArgb(150, 220, 240), 1.2f)) g.DrawRectangle(p, qb.X, qb.Y, qb.Width, qb.Height);
            F9U.Txt(g, "QSX", 10f, Color.White, new RectangleF(qb.X + 4 * k, qb.Y, qb.Width * 0.4f, qb.Height), StringAlignment.Near, false); F9U.Txt(g, (Qsx >= 0 ? "+" : "") + Qsx.ToString("0.00", CultureInfo.InvariantCulture), 10f, Color.White, new RectangleF(qb.X + qb.Width * 0.3f, qb.Y, qb.Width * 0.68f, qb.Height), StringAlignment.Far, false);
            F9U.Txt(g, span + " kHz", 8f, c, R(0.76f, 0.04f, 0.09f, 0.26f), StringAlignment.Far, false); F9U.Txt(g, "▼", 10f, c, R(0.84f, 0.04f, 0.07f, 0.26f), StringAlignment.Center, true); F9U.Txt(g, "▲", 10f, c, R(0.92f, 0.04f, 0.07f, 0.26f), StringAlignment.Center, true);
            RectangleF rl = Ruler; long fb = Rig.GetL("fb"); double kb = fb / 1000.0; double sp2 = span * 1.15; double k0 = Math.Floor(kb);
            using (Pen p = new Pen(Color.FromArgb(160, 220, 240), 1f)) { g.DrawLine(p, rl.X, rl.Y + 8 * k, rl.Right, rl.Y + 8 * k); g.DrawLine(p, rl.X, rl.Bottom, rl.Right, rl.Bottom); }
            for (int t = 0; t <= (int)(sp2 * 10); t++) { float x = rl.X + (float)(t / 10.0 / sp2 * rl.Width); using (Pen p = new Pen(Color.FromArgb(160, 220, 240), 1f)) g.DrawLine(p, x, rl.Y + 8 * k, x, rl.Y + (t % 10 == 0 ? 15 : 12) * k); }
            for (int t = 0; t <= (int)sp2; t++) { double kk = Math.Floor(kb) + t; string s = ((long)kk / 1000).ToString() + " " + ((long)kk % 1000).ToString("000") + " 0"; float x = rl.X + (float)((kk - kb) / sp2 * rl.Width); if (x - 28 * k < 0 || x + 28 * k > Width) continue; F9U.Txt(g, s, 9f, Color.White, new RectangleF(x - 30 * k, rl.Y - 8 * k, 60 * k, 14 * k), StringAlignment.Center, false); }
            using (Brush b = new SolidBrush(Color.FromArgb(0, 200, 40))) g.FillRectangle(b, rl.X, rl.Y + 20 * k, rl.Width, 4 * k); using (Brush b = new SolidBrush(Color.FromArgb(120, 255, 90))) g.FillRectangle(b, rl.X, rl.Y + 15 * k, 5 * k, 14 * k);
            F9U.Txt(g, "B", 8f, F9U.Lime, new RectangleF(rl.X - 4 * k, rl.Y + 28 * k, 14 * k, 12 * k), StringAlignment.Center, false);
            for (int i = 0; i < 13; i++) { string t = i == 0 ? "down" : i == 12 ? "up" : (offs[i - 1] == 0 ? "0" : Math.Abs(offs[i - 1]).ToString()); F9U.Key(g, Row(i), t, false, c, 7.5f, k); }
        }
    }
}
