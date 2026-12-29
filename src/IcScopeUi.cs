using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Réglages d'affichage du waterfall d'un poste (mémorisés par poste) : palette, contraste, moyennage, crêtes, plan de bandes, niveau du bruit, zoom...
    public sealed class ScopeUi
    {
        static readonly Dictionary<string, ScopeUi> hub = new Dictionary<string, ScopeUi>();
        public static ScopeUi For(string key) { lock (hub) { ScopeUi u; if (!hub.TryGetValue(key ?? "", out u)) { u = new ScopeUi(key ?? ""); hub[key ?? ""] = u; } return u; } }
        readonly string key;
        public int Pal, Avg; public double Gamma, Floor, Speed; public bool PeakHold, ShowPeaks, BandPlan, Fill, Auto;
        public double ViewLo, ViewHi;   // zoom local (0 = tout le scope)
        // affichage « riche » (waterfall à la manière de l'IC-7760, spectre Xiegu I/Q) : dB, heure UTC, bande passante d'émission, survol
        public bool Rich; public string Head = ""; public double PassLo, PassHi; public bool PassTx; public int HoverX = -1, HoverY = -1;
        public int RefTenth;            // niveau de référence demandé au poste (1/10 dB)
        public readonly List<KeyValuePair<RectangleF, double>> PeakHit = new List<KeyValuePair<RectangleF, double>>();
        ScopeUi(string k)
        {
            key = k; string p = "wf." + k + ".";
            Pal = Cfg.GetInt(p + "pal", 0); Gamma = Cfg.GetInt(p + "gamma", 850) / 1000.0; Avg = Math.Max(1, Cfg.GetInt(p + "avg", 2)); Floor = Cfg.GetInt(p + "floor", 70) / 1000.0; Speed = Cfg.GetInt(p + "speed", 1000) / 1000.0;
            PeakHold = Cfg.GetBool(p + "peakhold", true); ShowPeaks = Cfg.GetBool(p + "peaks", true); BandPlan = Cfg.GetBool(p + "plan", true); Fill = Cfg.GetBool(p + "fill", true); Auto = Cfg.GetBool(p + "auto", false);
        }
        public void Save()
        {
            string p = "wf." + key + ".";
            Cfg.SetInt(p + "pal", Pal); Cfg.SetInt(p + "gamma", (int)Math.Round(Gamma * 1000)); Cfg.SetInt(p + "avg", Avg); Cfg.SetInt(p + "floor", (int)Math.Round(Floor * 1000)); Cfg.SetInt(p + "speed", (int)Math.Round(Speed * 1000));
            Cfg.SetBool(p + "peakhold", PeakHold); Cfg.SetBool(p + "peaks", ShowPeaks); Cfg.SetBool(p + "plan", BandPlan); Cfg.SetBool(p + "fill", Fill); Cfg.SetBool(p + "auto", Auto); Cfg.Save();
        }
    }

    public static class ScopePaint
    {
        static int[] lut; static int lutPal = -1; static double lutGamma = -1; static int lutVer = -1;
        static int[] Lut(ScopeUi ui)
        {
            int ver = HamRadioLink.IC7760.Palettes.Version;
            if (lut == null || lutPal != ui.Pal || lutGamma != ui.Gamma || lutVer != ver) { try { lut = HamRadioLink.IC7760.Palettes.Build(ui.Pal, ui.Gamma); } catch { lut = new int[256]; for (int i = 0; i < 256; i++) lut[i] = unchecked((int)0xFF000000) | (i << 16) | (i << 8) | i; } lutPal = ui.Pal; lutGamma = ui.Gamma; lutVer = ver; }
            return lut;
        }
        static readonly double[] Steps = { 1000, 2000, 5000, 10000, 20000, 50000, 100000, 200000, 500000, 1000000 };
        // plage affichée : tout le scope, ou la fenêtre de zoom local si elle est valide
        public static bool Range(ScopeData d, ScopeUi ui, out double lo, out double hi)
        {
            lock (d.Lk)
            {
                lo = d.Lo; hi = d.Hi; if (!d.Valid) return false;
                if (ui.ViewHi > ui.ViewLo && ui.ViewLo >= d.Lo - 1 && ui.ViewHi <= d.Hi + 1 && ui.ViewHi - ui.ViewLo < (d.Hi - d.Lo) * 0.98) { lo = ui.ViewLo; hi = ui.ViewHi; }
                return true;
            }
        }
        public static double? FreqAt(ScopeData d, ScopeUi ui, int x, int width)
        {
            double lo, hi; if (width < 2 || !Range(d, ui, out lo, out hi)) return null; return lo + (hi - lo) * Math.Max(0, Math.Min(width - 1, x)) / (width - 1);
        }
        static double AutoFloor(byte[] line)
        {
            byte[] c = (byte[])line.Clone(); Array.Sort(c); return Math.Min(0.5, c[c.Length * 4 / 10] / (double)ScopeData.Full + 0.04);
        }
        public static double EffFloor(ScopeData d, ScopeUi ui) { if (!ui.Auto) return ui.Floor; lock (d.Lk) return d.Line.Length > 4 ? AutoFloor(d.Line) : ui.Floor; }

        // heure UTC qui descend avec la cascade : un repère à chaque changement de pas de temps (1, 2, 5, 10, 15, 30 ou 60 s), espacés d'au moins 38 px
        static void DrawTimes(Graphics g, Rectangle wf, List<DateTime> times, double spd, float k, Font f)
        {
            if (times.Count < 3) return; double dt = (times[0] - times[Math.Min(19, times.Count - 1)]).TotalSeconds; double rps = dt > 0.05 ? Math.Min(19, times.Count - 1) / dt : 10;
            double pxs = rps * spd; double step = 60; foreach (double s in new double[] { 1, 2, 5, 10, 15, 30, 60 }) if (pxs * s >= 38 * k) { step = s; break; }
            int lh = (int)Math.Ceiling(f.GetHeight()); float lastY = -1000;
            using (Brush tb = new SolidBrush(Color.FromArgb(185, 200, 215, 230))) using (Pen tp = new Pen(Color.FromArgb(90, 200, 215, 230))) using (Brush bb = new SolidBrush(Color.FromArgb(150, 4, 6, 10)))
                for (int i = 0; i + 1 < times.Count; i++)
                {
                    float y = wf.Y + (float)(i * spd); if (y > wf.Bottom - lh) break;
                    long a = (long)Math.Floor((times[i] - new DateTime(2000, 1, 1)).TotalSeconds / step), b = (long)Math.Floor((times[i + 1] - new DateTime(2000, 1, 1)).TotalSeconds / step);
                    if (a == b || y - lastY < 30 * k || y < wf.Y + lh / 2f) continue; lastY = y;
                    string txt = new DateTime(2000, 1, 1).AddSeconds(a * step).ToString("HH:mm:ss"); SizeF tsz = g.MeasureString(txt, f);
                    g.FillRectangle(bb, wf.X + 7, y - lh / 2f, tsz.Width, lh); g.DrawLine(tp, wf.X, y, wf.X + 6, y); g.DrawString(txt, f, tb, wf.X + 8, y - lh / 2f);
                }
        }
        public static void Draw(Graphics g, Rectangle r, ScopeData d, ScopeUi ui, double markHz, string msg, float k, string overlay)
        {
            using (Brush bb = new SolidBrush(Color.FromArgb(4, 6, 10))) g.FillRectangle(bb, r);
            byte[] line; List<byte[]> rows; List<DateTime> times; double fLo, fHi; bool ok;
            lock (d.Lk) { ok = d.Valid; line = d.Line; fLo = d.Lo; fHi = d.Hi; int need = Math.Max(Math.Max(10, r.Height), 40); rows = new List<byte[]>(d.Rows.GetRange(0, Math.Min(d.Rows.Count, need))); times = new List<DateTime>(d.RowT.GetRange(0, Math.Min(d.RowT.Count, rows.Count))); }
            Font f = T.Fn("Segoe UI", 7.5f); ui.PeakHit.Clear();
            if (!ok || line.Length < 2)
            {
                using (Brush b = new SolidBrush(Color.FromArgb(150, 170, 190))) using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    g.DrawString(msg, T.Fn("Segoe UI", 9f), b, r, sf);
                return;
            }
            double lo, hi; Range(d, ui, out lo, out hi); double span = hi - lo; int n = line.Length; double full = fHi - fLo; if (span <= 0 || full <= 0) return;
            int specH = (int)(r.Height * (ui.Rich ? 0.46 : 0.38)), axis = (int)(13 * k); Rectangle sp = new Rectangle(r.X, r.Y, r.Width, specH), wf = new Rectangle(r.X, r.Y + specH, r.Width, r.Height - specH);
            Rectangle plot = new Rectangle(sp.X, sp.Y + 2, sp.Width, sp.Height - axis - 2); int W = Math.Max(2, plot.Width);
            Func<double, float> X = delegate(double hz) { return (float)(r.X + (hz - lo) / span * (r.Width - 1)); };
            // courbe : moyenne des dernières lignes de même longueur ; crêtes : maximum sur les ~3 dernières secondes
            float[] cur = new float[n]; int na = 0; for (int q = 0; q < rows.Count && na < Math.Max(1, ui.Avg); q++) if (rows[q].Length == n) { for (int i = 0; i < n; i++) cur[i] += rows[q][i]; na++; }
            if (na == 0) { for (int i = 0; i < n; i++) cur[i] = line[i]; na = 1; } for (int i = 0; i < n; i++) cur[i] = Math.Min(1f, cur[i] / na / ScopeData.Full);
            float[] pk = null; if (ui.PeakHold) { pk = new float[n]; int c = 0; for (int q = 0; q < rows.Count && c < 30; q++) if (rows[q].Length == n) { for (int i = 0; i < n; i++) pk[i] = Math.Max(pk[i], rows[q][i] / (float)ScopeData.Full); c++; } }
            Region oldClip = g.Clip; g.SetClip(plot);
            if (ui.Rich)
            {   // grille tous les 10 dB (0,5 dB par unité, 160 = 0 dB) et étiquettes
                using (Pen gp = new Pen(Color.FromArgb(34, 44, 58))) using (Brush lb = new SolidBrush(Color.FromArgb(120, 150, 170, 190)))
                    for (int u = plot.Height < 120 * k ? 40 : 20; u < 160; u += plot.Height < 120 * k ? 40 : 20) { float y = plot.Bottom - u / 160f * plot.Height; g.DrawLine(gp, plot.X, y, plot.Right, y); if (y - plot.Y > 12 * k && plot.Bottom - y > 6 * k) g.DrawString(((u - 160) / 2).ToString() + " dB", f, lb, plot.X + 3, y - 12 * k); }
            }
            else using (Pen gp = new Pen(Color.FromArgb(40, 60, 80))) for (int q = 1; q < 4; q++) g.DrawLine(gp, plot.X, plot.Y + plot.Height * q / 4, plot.Right, plot.Y + plot.Height * q / 4);
            if (ui.Rich && ui.PassHi > ui.PassLo)
            {   // bande passante d'émission
                float px1 = X(ui.PassLo), px2 = X(ui.PassHi); Color pc = ui.PassTx ? Color.FromArgb(255, 90, 70) : Color.FromArgb(255, 200, 60);
                using (Brush pb = new SolidBrush(Color.FromArgb(ui.PassTx ? 70 : 40, pc))) g.FillRectangle(pb, Math.Min(px1, px2), plot.Y, Math.Max(2, Math.Abs(px2 - px1)), plot.Height);
            }
            int i0 = Math.Max(0, (int)Math.Floor((lo - fLo) / full * (n - 1)) - 1), i1 = Math.Min(n - 1, (int)Math.Ceiling((hi - fLo) / full * (n - 1)) + 1);
            if (i1 - i0 >= 1)
            {
                Func<int, double> FOf = delegate(int i) { return fLo + i * full / (n - 1); };
                PointF[] pts = new PointF[i1 - i0 + 1]; for (int i = i0; i <= i1; i++) pts[i - i0] = new PointF(X(FOf(i)), plot.Bottom - cur[i] * plot.Height);
                if (ui.Fill)
                {
                    PointF[] poly = new PointF[pts.Length + 2]; Array.Copy(pts, poly, pts.Length); poly[pts.Length] = new PointF(pts[pts.Length - 1].X, plot.Bottom); poly[pts.Length + 1] = new PointF(pts[0].X, plot.Bottom);
                    using (LinearGradientBrush fb = new LinearGradientBrush(plot, Color.FromArgb(150, 60, 200, 230), Color.FromArgb(20, 10, 40, 90), 90f)) g.FillPolygon(fb, poly);
                }
                if (pk != null) { PointF[] pp = new PointF[i1 - i0 + 1]; for (int i = i0; i <= i1; i++) pp[i - i0] = new PointF(X(FOf(i)), plot.Bottom - pk[i] * plot.Height); using (Pen ppn = new Pen(Color.FromArgb(120, 255, 200, 60), 1f)) g.DrawLines(ppn, pp); }
                using (Pen lp = new Pen(Color.FromArgb(230, 245, 250), 1f)) g.DrawLines(lp, pts);
                // fréquences des signaux : les plus forts maxima locaux, étiquetés (un clic dessus accorde le poste exactement)
                if (ui.ShowPeaks)
                {
                    float[] src = pk ?? cur; List<int> cand = new List<int>();
                    for (int i = Math.Max(i0, 6); i <= Math.Min(i1, n - 7); i++) { if (src[i] < 0.38f) continue; bool top = true; for (int j = i - 6; j <= i + 6 && top; j++) if (src[j] > src[i] || (src[j] == src[i] && j < i)) top = false; if (top) cand.Add(i); }
                    cand.Sort(delegate(int a, int b) { return src[b].CompareTo(src[a]); }); List<float> used = new List<float>(); int shown = 0;
                    foreach (int i in cand)
                    {
                        if (shown >= 6) break; float x = X(FOf(i)); bool near = false; foreach (float u in used) if (Math.Abs(u - x) < 52 * k) near = true; if (near || x < r.X + 24 || x > r.Right - 24) continue;
                        used.Add(x); shown++; string s = (FOf(i) / 1000.0).ToString("0.0", CultureInfo.InvariantCulture); SizeF sz = g.MeasureString(s, f); float y = Math.Max(plot.Y, plot.Bottom - src[i] * plot.Height - sz.Height - 2);
                        using (Brush tb = new SolidBrush(Color.FromArgb(255, 230, 120))) g.DrawString(s, f, tb, x - sz.Width / 2, y);
                        ui.PeakHit.Add(new KeyValuePair<RectangleF, double>(new RectangleF(x - sz.Width / 2 - 2, y - 2, sz.Width + 4, sz.Height + 4), FOf(i)));
                    }
                }
            }
            g.Clip = oldClip;
            double fl = EffFloor(d, ui);
            if (overlay != null) using (Pen np = new Pen(Color.FromArgb(220, 255, 140, 40), 1.2f) { DashStyle = DashStyle.Dash }) { float y = plot.Bottom - (float)fl * plot.Height; g.DrawLine(np, plot.X, y, plot.Right, y); }
            // plan de bandes (bande de 3 px sous la courbe)
            if (ui.BandPlan)
                foreach (int[] sg in HamRadioLink.IC7760.BandPlan.Seg)
                {
                    double a = sg[0] * 1000.0, b = sg[1] * 1000.0; if (b < lo || a > hi) continue; float x0 = X(Math.Max(a, lo)), x1 = X(Math.Min(b, hi));
                    using (Brush bp = new SolidBrush(HamRadioLink.IC7760.BandPlan.Col[sg[2]])) g.FillRectangle(bp, x0, plot.Bottom, Math.Max(1f, x1 - x0), 3 * k);
                }
            // axe des fréquences
            double step = Steps[Steps.Length - 1]; foreach (double s in Steps) if (span / s <= 9) { step = s; break; }
            using (Brush tb = new SolidBrush(Color.FromArgb(170, 190, 210))) using (Pen tp = new Pen(Color.FromArgb(70, 100, 130)))
                for (double fr = Math.Ceiling(lo / step) * step; fr <= hi; fr += step)
                {
                    float x = X(fr); g.DrawLine(tp, x, plot.Bottom, x, sp.Bottom); g.DrawLine(tp, x, wf.Y, x, wf.Y + 4);
                    string s = (fr / 1e6).ToString("0.0000", CultureInfo.InvariantCulture).TrimEnd('0').TrimEnd('.'); SizeF sz = g.MeasureString(s, f); if (x - sz.Width / 2 > r.X && x + sz.Width / 2 < r.Right) g.DrawString(s, f, tb, x - sz.Width / 2, plot.Bottom + 3 * k + 1);
                }
            // cascade
            int w = Math.Max(2, wf.Width), h = Math.Max(2, wf.Height); double spd = Math.Max(0.25, ui.Speed); int nrow = Math.Min((int)(rows.Count * spd), h);
            if (nrow > 0)
            {
                using (Bitmap bm = new Bitmap(w, nrow, PixelFormat.Format32bppArgb))
                {
                    BitmapData bd = bm.LockBits(new Rectangle(0, 0, w, nrow), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb); int[] L = Lut(ui); int[] px = new int[w * nrow]; double fc = Math.Min(0.6, fl);
                    for (int y = 0; y < nrow; y++)
                    {
                        byte[] rw = rows[Math.Min(rows.Count - 1, (int)(y / spd))];
                        for (int x = 0; x < w; x++) { double fq = lo + span * x / (w - 1); int idx = (int)Math.Max(0, Math.Min(rw.Length - 1, Math.Round((fq - fLo) / full * (rw.Length - 1)))); double v = Math.Max(0, Math.Min(1, (rw[idx] / (double)ScopeData.Full - fc) / (1 - fc))); px[y * w + x] = L[Math.Min(255, (int)(v * 255))]; }
                    }
                    System.Runtime.InteropServices.Marshal.Copy(px, 0, bd.Scan0, px.Length); bm.UnlockBits(bd);
                    g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half; g.DrawImage(bm, new Rectangle(wf.X, wf.Y, wf.Width, nrow));
                }
            }
            if (ui.Rich)
            {
                if (ui.PassHi > ui.PassLo)
                {
                    float px1 = X(ui.PassLo), px2 = X(ui.PassHi); Color pc = ui.PassTx ? Color.FromArgb(255, 90, 70) : Color.FromArgb(255, 200, 60);
                    using (Brush pb = new SolidBrush(Color.FromArgb(ui.PassTx ? 60 : 34, pc))) g.FillRectangle(pb, Math.Min(px1, px2), wf.Y, Math.Max(2, Math.Abs(px2 - px1)), wf.Height);
                    using (Pen pp = new Pen(Color.FromArgb(110, 255, 255, 255), 1f)) { g.DrawLine(pp, px1, wf.Y, px1, wf.Bottom); g.DrawLine(pp, px2, wf.Y, px2, wf.Bottom); }
                    string tx = "TX " + ((ui.PassHi - ui.PassLo) / 1000.0).ToString("0.#", CultureInfo.InvariantCulture) + " kHz"; SizeF tz = g.MeasureString(tx, f);
                    using (Brush tb = new SolidBrush(Color.FromArgb(230, ui.PassTx ? Color.FromArgb(255, 120, 100) : Color.FromArgb(255, 210, 90)))) g.DrawString(tx, f, tb, Math.Min(px1, px2), sp.Y + 2);
                }
                DrawTimes(g, wf, times, spd, k, f);
            }
            if (markHz >= lo && markHz <= hi)
            {
                float x = X(markHz);
                using (Pen mp = new Pen(Color.FromArgb(235, 255, 70, 60), 1.5f)) g.DrawLine(mp, x, r.Y, x, r.Bottom);
                using (Brush mb = new SolidBrush(Color.FromArgb(255, 70, 60))) g.FillPolygon(mb, new PointF[] { new PointF(x - 4 * k, r.Y), new PointF(x + 4 * k, r.Y), new PointF(x, r.Y + 6 * k) });
            }
            if (!ui.Rich) using (Brush ib = new SolidBrush(Color.FromArgb(170, 190, 210))) g.DrawString((span / 1000.0).ToString("0.#", CultureInfo.InvariantCulture) + " kHz" + (span < full * 0.98 ? " (zoom)" : ""), f, ib, r.X + 4, r.Y + 1);
            if (ui.Rich)
            {
                int rps = 0; if (times.Count > 4) { double dt = (times[0] - times[Math.Min(19, times.Count - 1)]).TotalSeconds; if (dt > 0.05) rps = (int)Math.Round(Math.Min(19, times.Count - 1) / dt); }
                string head = ui.Head + "   ±" + (span / 2000.0).ToString("0.#", CultureInfo.InvariantCulture) + " kHz   Moy " + ui.Avg + "   " + (rps > 0 ? rps + " img/s" : "—");
                Font fm = T.Fn("Segoe UI", 8.5f); using (Brush hb = new SolidBrush(Color.FromArgb(190, 210, 225, 240))) g.DrawString(head, fm, hb, r.Right - 10 - g.MeasureString(head, fm).Width, wf.Y + 3);
                if (ui.HoverX >= r.X && ui.HoverX < r.Right && ui.HoverY >= r.Y && ui.HoverY < r.Bottom && !(ui.HoverY >= plot.Bottom && ui.HoverY < wf.Y))
                {
                    double hf = lo + span * (ui.HoverX - r.X) / (double)Math.Max(1, r.Width - 1);
                    using (Pen hp = new Pen(Color.FromArgb(120, 255, 255, 255), 1f) { DashStyle = DashStyle.Dot }) g.DrawLine(hp, ui.HoverX, r.Y, ui.HoverX, r.Bottom);
                    string hs = (hf / 1e6).ToString("0.000", CultureInfo.InvariantCulture).Replace('.', ',') ; { long hz = (long)Math.Round(hf); hs = (hz / 1000000) + "." + ((hz / 1000) % 1000).ToString("000") + "." + (hz % 1000).ToString("000"); }
                    if (ui.HoverY < sp.Bottom) { int ix = (int)Math.Max(0, Math.Min(n - 1, Math.Round((hf - fLo) / full * (n - 1)))); hs += "   " + ((cur[ix] * ScopeData.Full - ScopeData.Full) / 2.0).ToString("0") + " dB"; }
                    long kk = (long)(hf / 1000); foreach (int[] sg in HamRadioLink.IC7760.BandPlan.Seg) if (kk >= sg[0] && kk < sg[1]) { hs += "   [" + HamRadioLink.IC7760.BandPlan.Nom[sg[2]] + "]"; break; }
                    SizeF hz2 = g.MeasureString(hs, fm); float tx2 = ui.HoverX + 14; if (tx2 + hz2.Width + 6 > r.Right) tx2 = ui.HoverX - hz2.Width - 18; float ty2 = Math.Max(r.Y + 4, ui.HoverY - 28);
                    using (Brush bb = new SolidBrush(Color.FromArgb(210, 14, 18, 26))) g.FillRectangle(bb, tx2 - 3, ty2 - 1, hz2.Width + 8, hz2.Height + 2);
                    using (Brush tb = new SolidBrush(Color.FromArgb(255, 255, 240, 150))) g.DrawString(hs, fm, tb, tx2, ty2);
                }
            }
            if (overlay != null) using (Brush ob = new SolidBrush(Color.FromArgb(255, 170, 60))) using (Brush bg = new SolidBrush(Color.FromArgb(170, 0, 0, 0)))
            { SizeF sz = g.MeasureString(overlay, T.Fn("Segoe UI Semibold", 10f)); g.FillRectangle(bg, r.X + r.Width / 2 - sz.Width / 2 - 6, r.Y + r.Height / 2 - sz.Height / 2 - 3, sz.Width + 12, sz.Height + 6); g.DrawString(overlay, T.Fn("Segoe UI Semibold", 10f), ob, r.X + r.Width / 2 - sz.Width / 2, r.Y + r.Height / 2 - sz.Height / 2); }
        }
    }

    // interactions communes à l'élément de la face et à la fenêtre séparée : clic = accord, clic soutenu + glisser = niveau du bruit, molette = étendue, clic droit = toutes les commandes
    public sealed class ScopeCtl
    {
        readonly Control host; readonly Func<Rig> getRig; readonly bool canDetach; readonly System.Windows.Forms.Timer hold = new System.Windows.Forms.Timer { Interval = 380 };
        Point down; bool downOn, moved, noise; double floor0;
        public ScopeCtl(Control host, Func<Rig> getRig, bool canDetach)
        {
            this.host = host; this.getRig = getRig; this.canDetach = canDetach;
            hold.Tick += delegate { hold.Stop(); Rig r = getRig(); if (downOn && !moved && r != null && r.Def != null) { ScopeUi ui = ScopeUi.For(r.Def.Key); ScopeData d = ScopeData.For(r.Def.Key); floor0 = ScopePaint.EffFloor(d, ui); ui.Auto = false; ui.Floor = floor0; noise = true; host.Cursor = Cursors.SizeNS; host.Invalidate(); } };
            host.Disposed += delegate { hold.Stop(); hold.Dispose(); };
        }
        // voix : une image ne se lit pas ; l'arrêt dit la plage affichée, + et − la resserrent ou l'élargissent comme la molette, la touche Menu ouvre les réglages
        internal NavItem Nav(string key, Control box, Rig r)
        {
            NavItem s = new NavItem(key, box, "image du bandscope", delegate { double lo, hi; return ScopePaint.Range(ScopeData.For(r.Def.Key), ScopeUi.For(r.Def.Key), out lo, out hi) ? VoiceText.Freq((long)lo) + " à " + VoiceText.Freq((long)hi) : "pas d'image"; }, delegate(int d) { Wheel(new MouseEventArgs(MouseButtons.None, 0, 0, 0, d * 120)); return null; });
            s.Always = true; s.Side = delegate { Down(new MouseEventArgs(MouseButtons.Right, 1, 20, 20, 0)); return ""; }; return s;
        }
        public string Overlay { get { Rig r = getRig(); return noise && r != null && r.Def != null ? "Niveau du bruit : " + (int)Math.Round(ScopeUi.For(r.Def.Key).Floor * 100) + " %  (glissez vers le haut / le bas)" : null; } }
        public void Paint(Graphics g, Rectangle area, float k, string msg)
        {
            Rig r = getRig(); if (r == null || r.Def == null) return;
            ScopeUi ui = ScopeUi.For(r.Def.Key); ui.Rich = true; XgPass(r, ui);
            ScopePaint.Draw(g, area, ScopeData.For(r.Def.Key), ui, r.ActiveHz, msg, k, Overlay);
        }
        // bande passante d'ÉMISSION du poste Xiegu d'après le mode : BLU 300 à 2700 Hz, AM ±3 kHz, FM ±5 kHz, CW ±150 Hz (décalage de la note)
        static void XgPass(Rig r, ScopeUi ui)
        {
            ui.Head = r.Def.Name; double f = r.GetL("fa"); int m = -1; try { string v = r.Get("md0"); if (!string.IsNullOrEmpty(v)) m = Convert.ToInt32(v.Length > 2 ? v.Substring(0, 2) : v, 16); } catch { }
            if (r.Def.Fk == "g90")
            {   // G90 : largeur selon le filtre FIL1 / FIL2 / FIL3 et le mode (valeurs supposées, le poste ne les donne pas)
                int fi = 0; try { string fv = r.Get("fil"); if (!string.IsNullOrEmpty(fv)) fi = Math.Max(0, Math.Min(2, Convert.ToInt32(fv, 16) - 1)); } catch { }
                double[] ssb = { 2700, 2400, 1800 }, am = { 6000, 4000, 3000 }, cw = { 500, 250, 100 };   // largeur en Hz : BLU (de 300 Hz à 300 Hz + largeur), AM (totale), CW (totale)
                switch (m)
                {
                    case 0: ui.PassHi = f - 300; ui.PassLo = ui.PassHi - ssb[fi]; break;
                    case 1: ui.PassLo = f + 300; ui.PassHi = ui.PassLo + ssb[fi]; break;
                    case 2: ui.PassLo = f - am[fi] / 2; ui.PassHi = f + am[fi] / 2; break;
                    case 3: case 7: ui.PassLo = f - cw[fi] / 2; ui.PassHi = f + cw[fi] / 2; break;
                    case 5: ui.PassLo = f - 5000; ui.PassHi = f + 5000; break;     // NFM : 10 kHz
                    case 6: ui.PassLo = f - 90000; ui.PassHi = f + 90000; break;   // WFM : 180 kHz (déborde du spectre)
                    default: ui.PassLo = f - 1200; ui.PassHi = f + 1200; break;
                }
                Ctl pt0 = r.Def.Find("ptt"); ui.PassTx = pt0 != null && r.Connected && r.IsOn(pt0); return;
            }
            switch (m)
            {
                case 0: ui.PassLo = f - 2700; ui.PassHi = f - 300; break;           // LSB
                case 1: ui.PassLo = f + 300; ui.PassHi = f + 2700; break;           // USB
                case 2: ui.PassLo = f - 3000; ui.PassHi = f + 3000; break;          // AM
                case 3: case 7: ui.PassLo = f - 150; ui.PassHi = f + 150; break;    // CW
                case 5: case 6: ui.PassLo = f - 5000; ui.PassHi = f + 5000; break;  // FM
                default: ui.PassLo = f - 1200; ui.PassHi = f + 1200; break;
            }
            Ctl pt = r.Def.Find("ptt"); ui.PassTx = pt != null && r.Connected && r.IsOn(pt);
        }
        public void Hover(Point p) { Rig r = getRig(); if (r == null || r.Def == null) return; ScopeUi ui = ScopeUi.For(r.Def.Key); if (!ui.Rich) return; ui.HoverX = p.X; ui.HoverY = p.Y; host.Invalidate(); }
        public void Leave() { Rig r = getRig(); if (r == null || r.Def == null) return; ScopeUi ui = ScopeUi.For(r.Def.Key); if (ui.HoverX >= 0) { ui.HoverX = ui.HoverY = -1; host.Invalidate(); } }
        public void Down(MouseEventArgs e)
        {
            Rig r = getRig(); if (r == null || r.Def == null) return;
            if (e.Button == MouseButtons.Right) { BuildMenu(r).Show(host, e.Location); return; }
            if (e.Button != MouseButtons.Left) return;
            down = e.Location; downOn = true; moved = false; noise = false; hold.Stop(); hold.Start();
        }
        public void Move(MouseEventArgs e)
        {
            Rig r = getRig(); if (r == null || r.Def == null) return; Hover(e.Location); if (!downOn) return;
            if (!noise && (Math.Abs(e.X - down.X) > 5 || Math.Abs(e.Y - down.Y) > 5)) { moved = true; hold.Stop(); }
            if (noise) { ScopeUi ui = ScopeUi.For(r.Def.Key); ui.Floor = Math.Max(0, Math.Min(0.6, floor0 + (down.Y - e.Y) / (double)Math.Max(80, host.Height) * 0.8)); host.Invalidate(); }
        }
        public void Up(MouseEventArgs e)
        {
            hold.Stop(); bool was = downOn; downOn = false; Rig r = getRig(); if (r == null || r.Def == null || e.Button != MouseButtons.Left) return;
            if (noise) { noise = false; host.Cursor = Cursors.Default; ScopeUi.For(r.Def.Key).Save(); host.Invalidate(); return; }
            if (was && !moved) Tune(r, e.Location);
        }
        void Tune(Rig r, Point p)
        {
            ScopeUi ui = ScopeUi.For(r.Def.Key); ScopeData d = ScopeData.For(r.Def.Key); Ctl vfo = r.ActiveFreq; if (vfo == null || !r.Connected || r.Loading) return;      // TS-890S : le VFO en service peut être le B
            double hz = double.NaN; foreach (KeyValuePair<RectangleF, double> kv in ui.PeakHit) if (kv.Key.Contains(p.X, p.Y)) { hz = kv.Value; break; }
            if (double.IsNaN(hz)) { double? f = ScopePaint.FreqAt(d, ui, p.X, host.Width); if (f == null) return; hz = Math.Round(f.Value / 100.0) * 100; } else hz = Math.Round(hz / 10.0) * 10;
            r.Set(vfo, ((long)hz).ToString(CultureInfo.InvariantCulture));
        }
        // molette : étendue du scope (SPAN, modes CENTER / SCROLL-C) ; dans les modes à bornes fixes, zoom d'affichage autour de la fréquence du poste
        public void Wheel(MouseEventArgs e)
        {
            Rig r = getRig(); if (r == null || r.Def == null) return; int dir = e.Delta > 0 ? 1 : -1; ScopeData d = ScopeData.For(r.Def.Key); ScopeUi ui = ScopeUi.For(r.Def.Key);
            Ctl spn = r.Def.Find("scpsp"); int mode; lock (d.Lk) mode = d.Mode;
            if (spn != null && (mode == 0 || mode == 2) && ui.ViewHi <= ui.ViewLo)
            {
                Item[] it = spn.ItemList; if (it.Length == 0) return; double half; lock (d.Lk) half = (d.Hi - d.Lo) / 2; int best = 0; double bd = double.MaxValue;
                for (int i = 0; i < it.Length; i++) { double v = SpanOf(it[i].Label); double dd = Math.Abs(v - half); if (dd < bd) { bd = dd; best = i; } }
                int ni = Math.Max(0, Math.Min(it.Length - 1, best - dir)); if (ni != best && r.Connected && !r.Loading) { r.Set(spn, it[ni].Code); ScopeUi.For(r.Def.Key).ViewLo = ScopeUi.For(r.Def.Key).ViewHi = 0; }
                return;
            }
            double lo, hi; if (!ScopePaint.Range(d, ui, out lo, out hi)) return; double fLo, fHi; lock (d.Lk) { fLo = d.Lo; fHi = d.Hi; }
            double w = (hi - lo) / (dir > 0 ? 2 : 0.5); if (w >= (fHi - fLo) * 0.98) { ui.ViewLo = ui.ViewHi = 0; host.Invalidate(); return; }
            double c = r.ActiveHz; if (c < lo || c > hi) c = (lo + hi) / 2; double a = Math.Max(fLo, Math.Min(fHi - w, c - w / 2)); ui.ViewLo = a; ui.ViewHi = a + w; host.Invalidate();
        }
        static double SpanOf(string label) { string s = label.Replace("±", "").Trim().ToLowerInvariant(); double m = 1; if (s.EndsWith("k")) { m = 1000; s = s.Substring(0, s.Length - 1); } else if (s.EndsWith("m")) { m = 1e6; s = s.Substring(0, s.Length - 1); } double v; return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v * m : 0; }

        // ---- menu du clic droit : commandes du scope du poste (CI-V 27 xx) puis réglages d'affichage
        ContextMenuStrip BuildMenu(Rig r)
        {
            ContextMenuStrip m = new ContextMenuStrip(); ScopeUi ui = ScopeUi.For(r.Def.Key); ScopeData d = ScopeData.For(r.Def.Key);
            Func<string, string, bool> tog = delegate(string id, string title) { Ctl c = r.Def.Find(id); if (c == null || c.K != Kind.Toggle) return false; ToolStripMenuItem it = new ToolStripMenuItem(title) { Checked = r.IsOn(c) }; it.Click += delegate { r.Set(c, r.IsOn(c) ? c.OffSend : c.OnSend); }; m.Items.Add(it); return true; };
            Func<string, string, bool> cho = delegate(string id, string title) { Ctl c = r.Def.Find(id); if (c == null || c.K != Kind.Choice) return false; ToolStripMenuItem sub = new ToolStripMenuItem(title); string cv = r.Get(id); foreach (Item q in c.ItemList) { Item qq = q; ToolStripMenuItem it = new ToolStripMenuItem(q.Label) { Checked = qq.Match(cv ?? "") }; it.Click += delegate { r.Set(c, qq.Code); }; sub.DropDownItems.Add(it); } m.Items.Add(sub); return true; };
            bool iq = IqSpectrum.Supports(r.Def.Key);
            if (iq)
            {   // Xiegu : spectre lu sur la sortie I/Q (prise jack stéréo) par une carte son
                string key = r.Def.Key; string ds = IqSpectrum.Describe(key); m.Items.Add(new ToolStripMenuItem("Spectre I/Q du poste" + (ds.Length > 0 ? " — " + ds.Replace("IQ ", "") : "")) { Enabled = false });
                ToolStripMenuItem cs = new ToolStripMenuItem("Carte son reliée à la prise I/Q"); string cur = IqSpectrum.CardId(key);
                ToolStripMenuItem none = new ToolStripMenuItem("Aucune (spectre arrêté)") { Checked = cur.Length == 0 }; none.Click += delegate { IqSpectrum.SetCard(key, "", ""); d.Clear(); host.Invalidate(); }; cs.DropDownItems.Add(none);
                foreach (AudioEndpoints.Endpoint e in IqSpectrum.Cards()) { AudioEndpoints.Endpoint ee = e; ToolStripMenuItem it = new ToolStripMenuItem(e.FullName) { Checked = cur == e.Id }; it.Click += delegate { IqSpectrum.SetCard(key, ee.Id, ee.FullName); d.Clear(); host.Invalidate(); }; cs.DropDownItems.Add(it); }
                m.Items.Add(cs);
                if (Radios.Fam(key) == "x6200")
                {
                    ToolStripMenuItem spx = new ToolStripMenuItem("Largeur du spectre (X6200)");
                    foreach (int hz in new int[] { 48000, 96000, 192000, 384000 }) { int h0 = hz; ToolStripMenuItem it = new ToolStripMenuItem(h0 / 1000 + " kHz (±" + h0 / 2000 + " kHz)") { Checked = IqSpectrum.SpanHz(key) == h0 }; it.Click += delegate { IqSpectrum.SetSpan(key, h0); d.Clear(); host.Invalidate(); }; spx.DropDownItems.Add(it); }
                    m.Items.Add(spx);
                }
                ToolStripMenuItem mir = new ToolStripMenuItem("Inverser le spectre (I/Q permutés)") { Checked = IqSpectrum.Mirror(key), CheckOnClick = true }; mir.Click += delegate { IqSpectrum.SetMirror(key, mir.Checked); d.Clear(); host.Invalidate(); }; m.Items.Add(mir);
                ToolStripMenuItem lv = new ToolStripMenuItem("Niveau du signal : " + (IqSpectrum.GainDb(key) >= 0 ? "+" : "") + IqSpectrum.GainDb(key) + " dB");
                foreach (int dg in new int[] { 10, 5, -5, -10, 0 }) { int g0 = dg; lv.DropDownItems.Add(g0 == 0 ? "Remettre à 0 dB" : (g0 > 0 ? "+ " : "− ") + Math.Abs(g0) + " dB", null, delegate { IqSpectrum.SetGainDb(key, g0 == 0 ? 0 : IqSpectrum.GainDb(key) + g0); host.Invalidate(); }); }
                m.Items.Add(lv); m.Items.Add(new ToolStripSeparator());
            }
            else { ToolStripMenuItem hd = new ToolStripMenuItem("Commandes du scope du poste") { Enabled = false }; m.Items.Add(hd); }
            tog("scp", "Scope actif"); cho("scpm", "Mode : CENTER / FIXED / SCROLL"); cho("scpsp", "Étendue (SPAN)"); cho("scps", "Vitesse de balayage"); cho("scpv", "VBW"); cho("scpr", "RBW"); cho("scpa", "Atténuateur du scope"); cho("scpc", "Centre du scope");
            tog("scph", "Maintien du scope (HOLD)"); tog("scpt", "Scope pendant l'émission"); tog("scpsel", "Scope du récepteur SUB"); tog("scpdual", "Double scope");
            if (!iq)
            {
                ToolStripMenuItem rf = new ToolStripMenuItem("Niveau de référence");
                foreach (int dt in new int[] { 50, -50, 0 }) { int t = dt; rf.DropDownItems.Add(t == 0 ? "RÉF 0 dB" : (t > 0 ? "RÉF + 5 dB" : "RÉF − 5 dB"), null, delegate { SetRef(r, ui, t == 0 ? 0 : ui.RefTenth + t); }); }
                m.Items.Add(rf); m.Items.Add(new ToolStripSeparator());
            }
            ToolStripMenuItem pal = new ToolStripMenuItem("Palette de la cascade"); string[] pn = HamRadioLink.IC7760.Palettes.Names;
            for (int i = 0; i < pn.Length; i++) { int k = i; pal.DropDownItems.Add(new ToolStripMenuItem(pn[i]) { Checked = ui.Pal == k }); ((ToolStripMenuItem)pal.DropDownItems[i]).Click += delegate { ui.Pal = k; ui.Save(); host.Invalidate(); }; }
            m.Items.Add(pal);
            ToolStripMenuItem gm = new ToolStripMenuItem("Contraste (gamma)"); double[] gv = { 0.6, 0.75, 0.85, 1.0, 1.25, 1.6 }; string[] gn = { "Très doux", "Doux", "Normal", "Linéaire", "Contrasté", "Très contrasté" };
            for (int i = 0; i < gv.Length; i++) { double k = gv[i]; ToolStripMenuItem it = new ToolStripMenuItem(gn[i]) { Checked = Math.Abs(ui.Gamma - k) < 0.001 }; it.Click += delegate { ui.Gamma = k; ui.Save(); host.Invalidate(); }; gm.DropDownItems.Add(it); }
            m.Items.Add(gm);
            ToolStripMenuItem av = new ToolStripMenuItem("Moyennage du spectre"); string[] an = { "Aucun", "2 trames", "3 trames", "4 trames", "6 trames" }; int[] avv = { 1, 2, 3, 4, 6 };
            for (int i = 0; i < an.Length; i++) { int k = avv[i]; ToolStripMenuItem it = new ToolStripMenuItem(an[i]) { Checked = ui.Avg == k }; it.Click += delegate { ui.Avg = k; ui.Save(); host.Invalidate(); }; av.DropDownItems.Add(it); }
            m.Items.Add(av);
            ToolStripMenuItem sv = new ToolStripMenuItem("Vitesse de la cascade"); double[] sp = { 0.5, 1, 2, 3 };
            foreach (double s0 in sp) { double s = s0; ToolStripMenuItem it = new ToolStripMenuItem(s.ToString("0.#", CultureInfo.InvariantCulture) + " ×") { Checked = Math.Abs(ui.Speed - s) < 0.01 }; it.Click += delegate { ui.Speed = s; ui.Save(); host.Invalidate(); }; sv.DropDownItems.Add(it); }
            m.Items.Add(sv);
            Action<string, Func<bool>, Action<bool>> loc = delegate(string t, Func<bool> get, Action<bool> set) { ToolStripMenuItem it = new ToolStripMenuItem(t) { Checked = get(), CheckOnClick = true }; it.Click += delegate { set(it.Checked); ui.Save(); host.Invalidate(); }; m.Items.Add(it); };
            loc("Niveau automatique du bruit", () => ui.Auto, v => ui.Auto = v); loc("Maintien des crêtes", () => ui.PeakHold, v => ui.PeakHold = v); loc("Plan de bandes", () => ui.BandPlan, v => ui.BandPlan = v);
            loc("Fréquences des signaux", () => ui.ShowPeaks, v => ui.ShowPeaks = v); loc("Remplissage du spectre", () => ui.Fill, v => ui.Fill = v);
            m.Items.Add(new ToolStripMenuItem("Niveau du bruit : clic gauche soutenu puis glisser") { Enabled = false }); m.Items.Add(new ToolStripMenuItem("Étendue : molette de la souris") { Enabled = false });
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add("Réinitialiser le zoom d'affichage", null, delegate { ui.ViewLo = ui.ViewHi = 0; host.Invalidate(); });
            m.Items.Add("Effacer la cascade", null, delegate { d.Clear(); host.Invalidate(); });
            m.Items.Add("Enregistrer l'image…", null, delegate { SaveImage(r); });
            if (canDetach) m.Items.Add("Détacher dans une fenêtre", null, delegate { ScopeForm.Open(r); });
            return m;
        }
        static void SetRef(Rig r, ScopeUi ui, int tenth)
        {
            tenth = Math.Max(-200, Math.Min(200, tenth)); ui.RefTenth = tenth;
            r.Raw(RefCmd(tenth));
        }
        // 27 19 : scope, dizaines et unités de dB, dixièmes et centièmes, signe (00 +, 01 −) ; -12,5 dB = 00 12 50 01
        public static string RefCmd(int tenth)
        {
            int a = Math.Abs(tenth); return "271900" + (a / 10).ToString("00") + (a % 10 * 10).ToString("00") + (tenth < 0 ? "01" : "00") + ";";
        }
        void SaveImage(Rig r)
        {
            using (SaveFileDialog sd = new SaveFileDialog())
            {
                sd.Filter = "PNG|*.png"; sd.FileName = r.Def.Key + "-waterfall-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".png"; if (sd.ShowDialog() != DialogResult.OK) return;
                using (Bitmap b = new Bitmap(Math.Max(2, host.Width), Math.Max(2, host.Height))) { host.DrawToBitmap(b, new Rectangle(0, 0, b.Width, b.Height)); b.Save(sd.FileName, ImageFormat.Png); }
            }
        }
    }

    // touches sous le waterfall (postes Xiegu I/Q) : PICS, PLAN, MOY, VITESSE, HOLD, EFFACER, ZOOM -, ZOOM +, PALETTE (identifiants « wf_... »)
    public static class ScopeBtn
    {
        public static readonly string[] Ids = { "wf_peaks", "wf_plan", "wf_avg", "wf_speed", "wf_hold", "wf_clear", "wf_zout", "wf_zin", "wf_pal" };
        static readonly int[] AvgV = { 1, 2, 3, 4, 6 }; static readonly double[] SpdV = { 0.5, 1, 2, 3 };
        public static bool Is(string id) { return id != null && id.StartsWith("wf_", StringComparison.Ordinal) && id != "wf"; }
        public static bool On(Rig r, string id)
        {
            if (r == null || r.Def == null) return false; ScopeUi ui = ScopeUi.For(r.Def.Key);
            switch (id) { case "wf_peaks": return ui.ShowPeaks; case "wf_plan": return ui.BandPlan; case "wf_hold": return ScopeData.For(r.Def.Key).Paused; case "wf_zout": case "wf_zin": return false; }
            return false;
        }
        public static string Label(Rig r, string id, string def)
        {
            if (r == null || r.Def == null) return def; ScopeUi ui = ScopeUi.For(r.Def.Key);
            if (id == "wf_avg") return "MOY " + ui.Avg; if (id == "wf_speed") return "DÉFIL. " + ui.Speed.ToString("0.#", CultureInfo.InvariantCulture) + "×";
            if (id == "wf_pal") { string[] pn = HamRadioLink.IC7760.Palettes.Names; return "PALETTE " + (ui.Pal + 1) + "/" + pn.Length; }
            return def;
        }
        public static void Click(Rig r, string id)
        {
            if (r == null || r.Def == null) return; ScopeUi ui = ScopeUi.For(r.Def.Key); ScopeData d = ScopeData.For(r.Def.Key);
            switch (id)
            {
                case "wf_peaks": ui.ShowPeaks = !ui.ShowPeaks; break;
                case "wf_plan": ui.BandPlan = !ui.BandPlan; break;
                case "wf_hold": d.Paused = !d.Paused; break;
                case "wf_clear": d.Clear(); break;
                case "wf_avg": { int i = Array.IndexOf(AvgV, ui.Avg); ui.Avg = AvgV[(i + 1) % AvgV.Length]; break; }
                case "wf_speed": { int i = 0; for (int q = 0; q < SpdV.Length; q++) if (Math.Abs(SpdV[q] - ui.Speed) < 0.01) i = q; ui.Speed = SpdV[(i + 1) % SpdV.Length]; break; }
                case "wf_pal": ui.Pal = (ui.Pal + 1) % Math.Max(1, HamRadioLink.IC7760.Palettes.Names.Length); break;
                case "wf_zin": Zoom(r, ui, d, 1); break;
                case "wf_zout": Zoom(r, ui, d, -1); break;
            }
            ui.Save(); d.Ver++;
        }
        // navigation vocale : un cran dans un sens ou dans l'autre, sans boucler
        public static void Step(Rig r, string id, int d)
        {
            ScopeUi ui = ScopeUi.For(r.Def.Key); int i = id == "wf_avg" ? Array.IndexOf(AvgV, ui.Avg) + d : id == "wf_speed" ? Array.FindIndex(SpdV, delegate(double x) { return Math.Abs(x - ui.Speed) < 0.01; }) + d : ui.Pal + d; if (i < 0 || i >= (id == "wf_avg" ? AvgV.Length : id == "wf_speed" ? SpdV.Length : HamRadioLink.IC7760.Palettes.Names.Length)) return;
            if (id == "wf_avg") ui.Avg = AvgV[i]; else if (id == "wf_speed") ui.Speed = SpdV[i]; else ui.Pal = i; ui.Save(); ScopeData.For(r.Def.Key).Ver++;
        }
        static void Zoom(Rig r, ScopeUi ui, ScopeData d, int dir)
        {
            double lo, hi; if (!ScopePaint.Range(d, ui, out lo, out hi)) return; double fLo, fHi; lock (d.Lk) { fLo = d.Lo; fHi = d.Hi; }
            double w = (hi - lo) / (dir > 0 ? 2 : 0.5); if (w >= (fHi - fLo) * 0.98) { ui.ViewLo = ui.ViewHi = 0; return; } if (w < 1500) return;
            double c = r.ActiveHz; if (c < lo || c > hi) c = (lo + hi) / 2; double a = Math.Max(fLo, Math.Min(fHi - w, c - w / 2)); ui.ViewLo = a; ui.ViewHi = a + w;
        }
    }

    // élément de la face avant : spectre et waterfall
    public class HScope : HW
    {
        System.Windows.Forms.Timer tm; int lastVer = -1; ScopeCtl sc;
        ScopeCtl Sc { get { if (sc == null) sc = new ScopeCtl(this, () => Rig, true); return sc; } }
        internal NavItem Nav() { return Sc.Nav("r:" + Rig.Def.Key + ":image", this, Rig); }
        public override void Sync() { Invalidate(); }
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e); if (tm != null) return; tm = new System.Windows.Forms.Timer { Interval = 100 };
            tm.Tick += delegate { try { if (Rig == null || Rig.Def == null) return; ScopeData d = ScopeData.For(Rig.Def.Key); if (!Edit) d.Keep(Rig); if (d.Ver != lastVer) { lastVer = d.Ver; Invalidate(); } } catch { } }; tm.Start();
        }
        protected override void Dispose(bool disposing) { if (disposing && tm != null) { tm.Stop(); tm.Dispose(); tm = null; } base.Dispose(disposing); }
        string Msg()
        {
            if (Rig == null || !Rig.Connected) return "Poste non connecté";
            ScopeData d = ScopeData.For(Rig.Def.Key);
            if (IqSpectrum.Supports(Rig.Def.Key))
            {
                string k = Rig.Def.Key; if (IqSpectrum.CardId(k).Length == 0) return "Spectre I/Q : clic droit > « Carte son reliée à la prise I/Q » pour choisir l'entrée ligne branchée sur la prise I/Q du poste.";
                string er = IqSpectrum.Status(k); return er != null ? "Spectre I/Q : " + er : "En attente du signal I/Q de la carte son…";
            }
            if (Rig.Def.Fk == Ts890Net.Key && !(Rig.Link is VirtualLink)) { string ts = Ts890Net.Status(Rig); return ts == null ? "Waterfall du TS-890S : il passe par la liaison LAN. Clic droit sur Liaison = compte KNS, puis la liaison « LAN Kenwood KNS » (avec ou sans « CAT sur COM »)." : (d.Valid ? ts : "En attente du bandscope : " + ts + " (DD0 = LAN, menu LAN du poste)"); }
            if (d.SlowLink(Rig)) return "Spectre absent ou saccadé : placez la liaison CI-V à 115200 bauds (poste et HamRadioLink).";
            return "En attente du spectre du poste (CI-V 27 00 par l'USB) : liaison à 115200 bauds requise ; sur IC-7851 / 7850 : « CI-V USB Port » = Unlink from [REMOTE].";
        }
        protected override void Draw(Graphics g)
        {
            g.Clear(Parent != null ? Parent.BackColor : T.Panel); Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            if (Rig != null && Rig.Def != null) Sc.Paint(g, r, T.Scale, Msg());
            using (Pen p = new Pen(Color.FromArgb(70, 90, 110))) g.DrawRectangle(p, r);
        }
        protected override void Down(MouseEventArgs e) { Sc.Down(e); }
        protected override void Moving(MouseEventArgs e) { Sc.Move(e); }
        protected override void Leaving() { Sc.Leave(); }
        protected override void Up(MouseEventArgs e) { Sc.Up(e); }
        protected override void Wheel(MouseEventArgs e) { Sc.Wheel(e); }
    }

    // fenêtre séparée (redimensionnable) : même spectre, mêmes commandes
    public sealed class ScopeForm : Form
    {
        static readonly Dictionary<Rig, ScopeForm> open = new Dictionary<Rig, ScopeForm>();
        public static void Open(Rig r)
        {
            ScopeForm f; if (open.TryGetValue(r, out f) && !f.IsDisposed) { f.Activate(); return; }
            f = new ScopeForm(r); open[r] = f; f.Show();
        }
        readonly Rig rig; readonly ScopeData data; readonly System.Windows.Forms.Timer tm = new System.Windows.Forms.Timer { Interval = 100 }; int lastVer = -1;
        sealed class Canvas : Control, INavParts, INavMenu { public ScopeCtl Sc; public Rig Of; public void NavMenu() { Sc.Down(new MouseEventArgs(MouseButtons.Right, 1, 20, 20, 0)); } public void NavParts(List<NavStop> l) { l.Add(Sc.Nav("scope", this, Of)); } public Canvas() { SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true); } }
        ScopeForm(Rig r)
        {
            rig = r; data = ScopeData.For(r.Def.Key); Text = "Spectre / waterfall — " + r.Def.Name; ClientSize = new Size(1000, 520); MinimumSize = new Size(400, 240); StartPosition = FormStartPosition.CenterScreen; BackColor = Color.Black; ShowInTaskbar = true;
            Canvas c = new Canvas { Dock = DockStyle.Fill }; Controls.Add(c); ScopeCtl sc = new ScopeCtl(c, () => rig, false); c.Sc = sc; c.Of = rig;
            c.Paint += delegate(object s, PaintEventArgs e) { e.Graphics.SmoothingMode = SmoothingMode.AntiAlias; sc.Paint(e.Graphics, new Rectangle(0, 0, c.Width, c.Height), 1f, rig.Connected ? (rig.Def.Fk == Ts890Net.Key && !(rig.Link is VirtualLink) ? (Ts890Net.Status(rig) ?? "Waterfall : activez la liaison LAN (clic droit sur Liaison)") : "En attente du spectre du poste…") : "Poste non connecté"); };
            c.MouseDown += delegate(object s, MouseEventArgs e) { sc.Down(e); }; c.MouseMove += delegate(object s, MouseEventArgs e) { sc.Move(e); }; c.MouseUp += delegate(object s, MouseEventArgs e) { sc.Up(e); }; c.MouseWheel += delegate(object s, MouseEventArgs e) { sc.Wheel(e); };
            c.MouseEnter += delegate { c.Focus(); };
            tm.Tick += delegate { try { data.Keep(rig); if (data.Ver != lastVer) { lastVer = data.Ver; c.Invalidate(); } } catch { } }; tm.Start();
            FormClosed += delegate { tm.Stop(); tm.Dispose(); open.Remove(rig); };
        }
    }
}
