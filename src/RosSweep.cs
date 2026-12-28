using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Touche « Mesure ROS » (FT-2000, FTdx10) : balayage de la bande en cours, de 10 kHz en 10 kHz, avec la puissance de la touche TUNE ; courbe du ROS, lecture à la souris, export PDF.
    public static class RosSweep
    {
        static bool busy; static Form curForm;
        static readonly int[][] Bands = {
            new[] { 1810, 2000 }, new[] { 3500, 3800 }, new[] { 5351, 5367 }, new[] { 7000, 7200 }, new[] { 10100, 10150 }, new[] { 14000, 14350 },
            new[] { 18068, 18168 }, new[] { 21000, 21450 }, new[] { 24890, 24990 }, new[] { 28000, 29700 }, new[] { 50000, 52000 }, new[] { 70000, 70500 } };
        static long customStep;
        public static long StepOf(long lo, long hi) { if (customStep > 0) return customStep; return hi - lo < 60000 ? 5000 : 10000; }   // bandes de moins de 60 kHz : un point tous les 5 kHz
        public static bool BandOf(long hz, out long lo, out long hi) { lo = hi = 0; foreach (int[] b in Bands) if (hz >= b[0] * 1000L - 5000 && hz <= b[1] * 1000L + 5000) { lo = b[0] * 1000L; hi = b[1] * 1000L; return true; } return false; }

        public static void Open(Rig r, Form owner)
        {
            if (busy) { try { if (curForm != null && !curForm.IsDisposed) { if (curForm.WindowState == FormWindowState.Minimized) curForm.WindowState = FormWindowState.Normal; curForm.Activate(); } } catch { } return; }
            if (r == null || r.Def == null || !r.Live || !r.Connected || r.Loading) { MessageBox.Show(owner, "Connectez d'abord le poste (et attendez la fin de la lecture de ses réglages).", "Mesure ROS"); return; }
            if (TuneMic.ActiveFor(r)) { MessageBox.Show(owner, "Un TUNE est en cours : arrêtez-le d'abord.", "Mesure ROS"); return; }
            if (r.Def.Find("swr") == null || r.Def.Find("fa") == null) { MessageBox.Show(owner, "Ce poste ne donne pas le ROS ou la fréquence par CAT.", "Mesure ROS"); return; }
            bool vox = TuneMic.ByVox(r.Def.Key); Ctl ptt = r.Def.Find("ptt");
            if (TuneTone.Net(r.Def.Key) == null && MicRoute.CardFor(r.Def.Key).Length == 0) { MessageBox.Show(owner, "Choisissez d'abord la carte son d'émission du poste (Paramètres > Cartes son).", "Mesure ROS"); return; }
            if (!vox && (ptt == null || ptt.K != Kind.Toggle)) { MessageBox.Show(owner, "Ce poste n'a pas de touche PTT : choisissez « VOX du poste » dans Paramètres > TUNE.", "Mesure ROS"); return; }
            long f0 = r.ActiveHz, lo, hi; customStep = 0;
            if (!BandOf(f0, out lo, out hi))
            {
                long cs; if (!AskRange(owner, f0, out lo, out hi, out cs)) return; customStep = cs;
                if (MessageBox.Show(owner, "Mesure du ROS de " + (lo / 1000) + " à " + (hi / 1000) + " kHz, par pas de " + (cs / 1000) + " kHz, avec la puissance de la touche TUNE.\nLe poste va émettre une porteuse à chaque pas. Branchez la charge ou l'antenne voulue. Continuer ?", "Mesure ROS", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            }
            else if (MessageBox.Show(owner, "Mesure du ROS sur la bande en cours : " + (lo / 1e6).ToString("0.###", CultureInfo.InvariantCulture) + " à " + (hi / 1e6).ToString("0.###", CultureInfo.InvariantCulture) + " MHz, par pas de " + (StepOf(lo, hi) / 1000) + " kHz, avec la puissance de la touche TUNE.\nLe poste va émettre une porteuse à chaque pas. Branchez la charge ou l'antenne voulue. Continuer ?", "Mesure ROS", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            busy = true; try { RosForm rf = new RosForm(r, lo, hi, f0); curForm = rf; rf.FormClosed += delegate { busy = false; if (curForm == rf) curForm = null; }; rf.Show(owner); } catch { busy = false; curForm = null; throw; }   // fenêtre non bloquante : la fenêtre principale reste utilisable pendant la mesure
        }

        public const int MaxPoints = 2000;
        // contrôle des valeurs saisies (en kHz) : départ < arrivée, fréquences de 10 à 1 000 000 kHz, pas de 1 à 1000 kHz ; null si tout est correct, sinon la raison du refus
        public static string CheckRange(long startK, long endK, long stepK)
        {
            if (startK < 10 || startK > 1000000 || endK < 10 || endK > 1000000) return "Les fréquences doivent être comprises entre 10 et 1 000 000 kHz.";
            if (startK >= endK) return "La fréquence de départ doit être inférieure à la fréquence de fin.";
            if (stepK < 1 || stepK > 1000) return "Le pas doit être compris entre 1 et 1000 kHz.";
            if ((endK - startK) / stepK + 1 > MaxPoints) return "Trop de mesures (" + ((endK - startK) / stepK + 1) + ", maximum " + MaxPoints + ") : augmentez le pas ou réduisez la plage.";
            return null;
        }
        static bool AskRange(Form owner, long f0, out long lo, out long hi, out long step)
        {
            lo = hi = step = 0;
            using (Form d = new Form())
            {
                d.Text = "Mesure ROS — plage à mesurer"; d.FormBorderStyle = FormBorderStyle.FixedDialog; d.StartPosition = FormStartPosition.CenterParent; d.MaximizeBox = d.MinimizeBox = false; d.ShowInTaskbar = false;
                d.ClientSize = new Size(640, 400); d.BackColor = T.Bg; d.ForeColor = T.Text; d.Font = new Font("Segoe UI", 10f);
                Label inf = new Label(); inf.SetBounds(16, 12, 608, 30); inf.Font = new Font("Segoe UI", 11f); inf.Text = "La fréquence du poste (" + (f0 / 1e6).ToString("0.000", CultureInfo.InvariantCulture) + " MHz) n'est pas dans une bande radioamateur connue. Indiquez la plage à mesurer."; inf.Height = 50; d.Controls.Add(inf);
                Label rules = new Label(); rules.SetBounds(16, 68, 608, 120); rules.Font = new Font("Segoe UI", 14f, FontStyle.Bold); rules.ForeColor = Color.FromArgb(255, 200, 80);
                rules.Text = "TOUTES LES VALEURS EN KILOHERTZ (kHz)\r\n• Fréquences : de 10 à 1 000 000 kHz\r\n• Départ inférieur à la fin\r\n• Pas : de 1 à 1000 kHz"; d.Controls.Add(rules);
                string[] nm = { "Fréquence de départ (kHz)", "Fréquence de fin (kHz)", "Pas entre deux mesures (kHz)" }; string[] dv = { "14000", "14350", "10" }; TextBox[] tb = new TextBox[3];
                for (int i = 0; i < 3; i++)
                {
                    Label l = new Label(); l.SetBounds(16, 206 + i * 44, 330, 28); l.Font = new Font("Segoe UI", 12f, FontStyle.Bold); l.Text = nm[i]; d.Controls.Add(l);
                    TextBox t = new TextBox(); t.SetBounds(360, 202 + i * 44, 180, 30); t.Font = new Font("Segoe UI", 13f); t.Text = dv[i]; t.TextAlign = HorizontalAlignment.Right; tb[i] = t; d.Controls.Add(t);
                }
                Button ok = new Button(), ca = new Button(); ok.Text = "Mesurer"; ca.Text = "Annuler"; ok.SetBounds(360, 346, 120, 36); ca.SetBounds(490, 346, 120, 36); ca.DialogResult = DialogResult.Cancel; d.Controls.Add(ok); d.Controls.Add(ca); d.CancelButton = ca; d.AcceptButton = ok;
                long a = 0, e = 0, s = 0;
                ok.Click += delegate
                {
                    long x0, x1, x2;
                    if (!long.TryParse(tb[0].Text.Replace(" ", "").Trim(), out x0) || !long.TryParse(tb[1].Text.Replace(" ", "").Trim(), out x1) || !long.TryParse(tb[2].Text.Replace(" ", "").Trim(), out x2)) { MessageBox.Show(d, "Saisissez trois nombres entiers (en kHz). Aucune mesure n'est faite.", "Mesure ROS", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                    string err = CheckRange(x0, x1, x2); if (err != null) { MessageBox.Show(d, err + "\nAucune mesure n'est faite.", "Mesure ROS", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                    a = x0; e = x1; s = x2; d.DialogResult = DialogResult.OK;
                };
                if (d.ShowDialog(owner) != DialogResult.OK) return false;
                lo = a * 1000L; hi = e * 1000L; step = s * 1000L; return true;
            }
        }

        sealed class RosForm : Form
        {
            readonly Rig rig; readonly long lo, hi, f0; readonly List<double[]> pts = new List<double[]>();   // { Hz, ROS }
            readonly Panel chart = new DoubleBuf(); readonly Label status = new Label(); readonly Button bSave = new Button(), bExit = new Button();
            volatile bool cancel, done; int hover = -1, view = 0; readonly Button bV3 = new Button(), bVH = new Button(); readonly DateTime started = DateTime.Now; string powerInfo = "", saveMsg = "";
            Thread th; ManualResetEvent answerEv = new ManualResetEvent(false); volatile bool retry;
            sealed class DoubleBuf : Panel, INavParts { public Action<List<NavStop>> Parts; public DoubleBuf() { DoubleBuffered = true; ResizeRedraw = true; } public void NavParts(List<NavStop> l) { if (Parts != null) Parts(l); } }
            // voix : la courbe fait un arrêt ; + et − vont d'un point mesuré à l'autre, en partant du plus bas
            int Best() { int b = 0; lock (pts) for (int i = 1; i < pts.Count; i++) if (pts[i][1] < pts[b][1]) b = i; return b; }
            string Told(int i) { double[] p; lock (pts) { if (i < 0 || i >= pts.Count) return null; p = pts[i]; } return VoiceText.Freq((long)p[0]) + ", R O S " + VoiceNames.Clean(p[1].ToString("0.0", CultureInfo.InvariantCulture)); }
            void Curve(List<NavStop> l)
            {
                int n; lock (pts) n = pts.Count; if (n == 0) return; NavItem s = new NavItem("ros", chart, "courbe du R O S", delegate { return Told(hover < 0 ? Best() : hover); }, delegate(int d) { int i = (hover < 0 ? Best() : hover) + d; if (i >= 0 && i < n) { hover = i; chart.Invalidate(); } return null; }); s.Always = s.Rep = true; l.Add(s);
            }

            public RosForm(Rig r, long lo, long hi, long f0)
            {
                rig = r; this.lo = lo; this.hi = hi; this.f0 = f0;
                Text = "Mesure ROS — " + r.Def.Name; StartPosition = FormStartPosition.CenterParent; ClientSize = new Size(960, 580); MinimumSize = new Size(640, 420); BackColor = T.Bg; ForeColor = T.Text; Font = new Font("Segoe UI", 9.5f);
                status.Dock = DockStyle.Top; status.Height = 30; status.Padding = new Padding(10, 6, 0, 0); status.ForeColor = T.Amber;
                Panel bar = new Panel(); bar.Dock = DockStyle.Bottom; bar.Height = 48; bar.BackColor = T.Panel;
                foreach (Button b in new[] { bSave, bExit, bV3, bVH }) { b.FlatStyle = FlatStyle.Flat; b.BackColor = T.Panel2; b.ForeColor = T.Text; b.Width = 130; b.Height = 32; b.Top = 8; b.FlatAppearance.BorderColor = T.Edge; }
                bSave.Text = "Enregistrer (PDF)"; bSave.Left = 12; bSave.Enabled = false; bExit.Text = "Exit"; bExit.Left = 152; bV3.Text = "Vue ROS Max 3"; bV3.Left = 330; bV3.Width = 140; bVH.Text = "Vue ROS > 3"; bVH.AccessibleName = "vue ROS au-dessus de 3"; bVH.Left = 480; bVH.Width = 140; bVH.Enabled = false;
                bV3.Click += delegate { view = 0; hover = -1; chart.Invalidate(); }; bVH.Click += delegate { view = 1; hover = -1; chart.Invalidate(); };
                bSave.Click += delegate { SavePdf(); }; bExit.Click += delegate { Close(); };
                bar.Controls.Add(bSave); bar.Controls.Add(bExit); bar.Controls.Add(bV3); bar.Controls.Add(bVH);
                chart.Dock = DockStyle.Fill; chart.BackColor = T.Bg; chart.Paint += Paint; chart.MouseMove += delegate(object s, MouseEventArgs e) { Hover(e.X); }; chart.MouseLeave += delegate { hover = -1; chart.Invalidate(); };
                Controls.Add(chart); Controls.Add(status); Controls.Add(bar); ((DoubleBuf)chart).Parts = Curve;
                Shown += delegate { th = new Thread(Run); th.IsBackground = true; th.Start(); };
                FormClosing += delegate(object s, FormClosingEventArgs e) { if (!done) { cancel = true; answerEv.Set(); if (th != null) th.Join(15000); } };
            }

            void UI(Action a) { try { if (IsHandleCreated && !IsDisposed) BeginInvoke(a); } catch { } }
            void Status(string s) { UI(delegate { status.Text = s; }); }

            // ---------------------------------------------------------------- mesure
            void Run()
            {
                Ctl fa = rig.ActiveFreq, ptt = rig.Def.Find("ptt"), pc = null, gnd = rig.Def.Find("extgnd"); bool vox = TuneMic.ByVox(rig.Def.Key), pttOn = false; string pOrig = null, gOrig = null; bool aborted = false;
                try
                {
                    if (Cfg.GetBool("tune.pwron", false)) { pc = RosGuard.PowerCtl(rig); int o; pOrig = pc != null ? rig.Get(pc.Id) : null; if (pc != null && pOrig != null && int.TryParse(pOrig, out o)) { int w = Math.Max(pc.Min, Math.Min(pc.Max, Cfg.GetInt("tune.pwr", 10))); rig.SetNow(pc, w.ToString()); powerInfo = w + " W (puissance de la touche TUNE)"; Thread.Sleep(700); } else { pc = null; pOrig = null; } }
                    if (powerInfo.Length == 0) { Ctl p0 = RosGuard.PowerCtl(rig); string pv = p0 != null ? rig.Get(p0.Id) : null; powerInfo = pv != null ? pv + " W (réglage du poste)" : "puissance du poste"; }
                    if (gnd != null) { gOrig = rig.Get(gnd.Id); if (gOrig == gnd.OnSend) { rig.SetNow(gnd, gnd.OffSend); Thread.Sleep(400); } else gOrig = null; }
                    List<long> fl = new List<long>(); long stp = StepOf(lo, hi); for (long f = lo; f <= hi; f += stp) fl.Add(f); if (hi - fl[fl.Count - 1] >= stp / 3) fl.Add(hi);
                    for (int i = 0; i < fl.Count && !cancel; )
                    {
                        long f = fl[i]; double ros = -1;
                        for (int a = 0; a < 2 && !cancel && ros < 0; a++) { Status("Mesure " + (i + 1) + "/" + fl.Count + " — " + (f / 1e6).ToString("0.000", CultureInfo.InvariantCulture) + " MHz" + (a > 0 ? " (nouvel essai)" : "")); ros = Point(fa, ptt, vox, f, ref pttOn); }
                        if (cancel) break;
                        if (ros < 0)
                        {
                            retry = false; answerEv.Reset(); long ff = f; UI(delegate { Ask(ff); }); answerEv.WaitOne();
                            if (cancel) break; if (retry) continue; aborted = true; break;   // « Réessayer » : on refait ce point
                        }
                        lock (pts) pts.Add(new double[] { f, ros }); UI(delegate { if (MaxRos() > 3) bVH.Enabled = true; chart.Invalidate(); }); i++;
                    }
                }
                catch (Exception ex) { Status("Mesure interrompue : " + ex.Message); aborted = true; }
                finally
                {
                    try { if (pttOn && ptt != null) { rig.Set(ptt, ptt.OffSend); rig.PttButtonStop(); } } catch { }
                    try { if (pc != null && pOrig != null) rig.SetNow(pc, pOrig); } catch { }
                    try { if (gnd != null && gOrig != null) rig.SetNow(gnd, gOrig); } catch { }
                    try { if (fa != null && rig.Live) rig.SetNow(fa, f0.ToString()); } catch { }
                    done = true;
                }
                int n; lock (pts) n = pts.Count;
                UI(delegate
                {
                    bSave.Enabled = n > 0; double mn = double.MaxValue, fm = 0; lock (pts) foreach (double[] p in pts) if (p[1] < mn) { mn = p[1]; fm = p[0]; }
                    status.Text = (cancel ? "Mesure arrêtée" : aborted ? "Test terminé (échec de mesure)" : "Mesure terminée") + " — " + n + " points" + (n > 0 ? " — ROS mini " + mn.ToString("0.00", CultureInfo.InvariantCulture) + " à " + (fm / 1e6).ToString("0.000", CultureInfo.InvariantCulture) + " MHz. Survolez la courbe pour lire les valeurs" : "") + ".";
                    chart.Invalidate();
                });
            }

            void Ask(long f)
            {
                Form d = new Form(); d.FormBorderStyle = FormBorderStyle.FixedDialog; d.StartPosition = FormStartPosition.CenterParent; d.ControlBox = false; d.ClientSize = new Size(380, 130); d.BackColor = T.Panel; d.ForeColor = T.Text; d.Text = "Mesure ROS";
                Label l = new Label(); l.Text = "La mesure à " + (f / 1e6).ToString("0.000", CultureInfo.InvariantCulture) + " MHz a échoué deux fois (ROS illisible ou poste qui n'émet pas).\nRéessayer ou arrêter le test ?"; l.SetBounds(14, 12, 352, 60); d.Controls.Add(l);
                Button b1 = new Button(), b2 = new Button(); b1.Text = "Réessayer"; b2.Text = "Fin du test"; b1.SetBounds(60, 84, 110, 32); b2.SetBounds(210, 84, 110, 32);
                foreach (Button b in new[] { b1, b2 }) { b.FlatStyle = FlatStyle.Flat; b.BackColor = T.Panel2; b.ForeColor = T.Text; d.Controls.Add(b); }
                b1.Click += delegate { retry = true; d.Close(); }; b2.Click += delegate { retry = false; d.Close(); };
                d.FormClosed += delegate { answerEv.Set(); }; d.Show(this);
            }

            // règle la fréquence par le chemin normal du programme puis la relit sur le poste (FA;) : jusqu'à 3 essais
            bool SetFreq(Ctl fa, long f)
            {
                for (int t = 0; t < 3 && !cancel; t++)
                {
                    rig.Set(fa, f.ToString()); Thread.Sleep(450);
                    if (rig.Ic != null) { if (rig.ReadBack(fa, f.ToString(), 1500) == f.ToString()) { CatLog.Event("rosmeas", "fréquence réglée : " + f); return true; } continue; }      // IC-7760 : sa propre liaison relit la fréquence
                    string rd = fa.Read, pf = rd.TrimEnd(';'); string a = rig.AskPrefix(rd, pf, 1500); System.Text.RegularExpressions.Match m = a != null ? System.Text.RegularExpressions.Regex.Match(a, System.Text.RegularExpressions.Regex.Escape(pf) + @"(\d+)") : null;
                    long got; if (m != null && m.Success && long.TryParse(m.Groups[1].Value, out got) && got == f) { CatLog.Event("rosmeas", "fréquence réglée : " + f); return true; }
                    CatLog.Event("rosmeas", "réglage " + f + " : le poste répond " + (a ?? "rien"));
                }
                return false;
            }

            // un point : fréquence, porteuse, lecture du ROS ; -1 = échec
            double Point(Ctl fa, Ctl ptt, bool vox, long f, ref bool pttOn)
            {
                TuneTone tone = null; double res = -1;
                try
                {
                    if (!SetFreq(fa, f)) { CatLog.Event("rosmeas", "fréquence " + f + " non prise par le poste"); return -1; } Thread.Sleep(200);
                    if (cancel) return -1;
                    if (!vox) { if (!rig.Tx) { rig.Set(ptt, ptt.OnSend); rig.PttButtonStart(); pttOn = true; } }
                    tone = TuneTone.For(rig.Def.Key, 1500, TuneMic.Level / 100f); tone.Start();
                    Thread.Sleep(800); if (tone.Error != null) return -1;
                    List<double> v = new List<double>(); bool po = rig.Def.Find("po") != null, sawPo = false;
                    for (int i = 0; i < 7 && !cancel; i++) { Thread.Sleep(100); double q = RosGuard.Ratio(rig); if (q >= 1) v.Add(q); string ps; int pi; if (po && (ps = rig.Get("po")) != null && int.TryParse(ps, out pi) && pi > 0) sawPo = true; }
                    if (v.Count >= 3 && (!po || sawPo)) { v.Sort(); res = v[v.Count / 2]; }
                }
                catch { res = -1; }
                finally
                {
                    try { if (tone != null) tone.Stop(); } catch { }
                    try { if (pttOn && ptt != null) { rig.Set(ptt, ptt.OffSend); rig.PttButtonStop(); pttOn = false; } } catch { }
                    Thread.Sleep(250);
                }
                return res;
            }

            // ---------------------------------------------------------------- courbe
            RectangleF Plot() { return new RectangleF(62, 18, Math.Max(50, chart.Width - 82), Math.Max(50, chart.Height - 64)); }
            double MaxRos() { double m = 1; lock (pts) foreach (double[] p in pts) if (p[1] > m) m = p[1]; return m; }
            void Range(out double y0, out double y1) { if (view == 1 && MaxRos() > 3) { y0 = 3; y1 = Math.Max(3.2, Math.Ceiling(MaxRos() * 10) / 10); } else { y0 = 1; y1 = 3; } }
            static double TickStep(double span) { return span <= 1 ? 0.2 : span <= 2.5 ? 0.5 : span <= 6 ? 1 : 2; }
            double YMax() { double m = 2; lock (pts) foreach (double[] p in pts) if (p[1] > m) m = p[1]; return m <= 3 ? 3 : Math.Min(10, Math.Ceiling(m)); }
            float PX(RectangleF r, double hz) { return r.Left + (float)((hz - lo) / (double)(hi - lo) * r.Width); }
            float PY(RectangleF r, double ros, double y0, double ym) { ros = Math.Max(y0, Math.Min(ros, ym)); return r.Bottom - (float)((ros - y0) / (ym - y0) * r.Height); }
            void Hover(int x)
            {
                RectangleF r = Plot(); int best = -1; double bd = 1e9; lock (pts) for (int i = 0; i < pts.Count; i++) { double d = Math.Abs(PX(r, pts[i][0]) - x); if (d < bd) { bd = d; best = i; } }
                if (best != hover) { hover = best; chart.Invalidate(); }
            }
            void Paint(object s, PaintEventArgs e)
            {
                Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; RectangleF r = Plot(); double y0, ym; Range(out y0, out ym); g.Clear(T.Bg);
                using (Font f = new Font("Segoe UI", 9f)) using (Brush tb = new SolidBrush(T.Dim)) using (Pen gp = new Pen(Color.FromArgb(40, 50, 64)))
                {
                    double step = TickStep(ym - y0); for (double y = Math.Ceiling(y0 / step - 1e-9) * step; y <= ym + 0.001; y += step) { float py = PY(r, y, y0, ym); g.DrawLine(gp, r.Left, py, r.Right, py); g.DrawString(y.ToString("0.0#", CultureInfo.InvariantCulture), f, tb, 18, py - 8); }
                    double span = (hi - lo) / 1e6, xs = span <= 0.3 ? 0.05 : span <= 1 ? 0.1 : span <= 3 ? 0.25 : 0.5; for (double m = Math.Ceiling(lo / 1e6 / xs) * xs; m <= hi / 1e6 + 1e-9; m += xs) { float px = PX(r, m * 1e6); g.DrawLine(gp, px, r.Top, px, r.Bottom); g.DrawString(m.ToString("0.###", CultureInfo.InvariantCulture), f, tb, px - 14, r.Bottom + 4); }
                    g.DrawString("MHz", f, tb, r.Right - 24, r.Bottom + 22); g.DrawString("ROS", f, tb, 10, 0);
                    foreach (double lim in new[] { 1.5, 2.0, 3.0 }) if (lim > y0 && lim < ym) using (Pen lp = new Pen(lim == 2.0 ? Color.FromArgb(150, 255, 66, 58) : Color.FromArgb(150, 255, 178, 20)) { DashStyle = DashStyle.Dash }) g.DrawLine(lp, r.Left, PY(r, lim, y0, ym), r.Right, PY(r, lim, y0, ym));
                    using (Pen ep = new Pen(T.Edge)) g.DrawRectangle(ep, r.X, r.Y, r.Width, r.Height);
                    double[][] a; lock (pts) a = pts.ToArray();
                    if (a.Length > 1) { PointF[] pp = new PointF[a.Length]; for (int i = 0; i < a.Length; i++) pp[i] = new PointF(PX(r, a[i][0]), PY(r, a[i][1], y0, ym)); using (Pen cp = new Pen(T.Cyan, 2f)) g.DrawLines(cp, pp); }
                    foreach (double[] p in a) using (Brush b = new SolidBrush(T.Cyan)) g.FillEllipse(b, PX(r, p[0]) - 2.5f, PY(r, p[1], y0, ym) - 2.5f, 5, 5);
                    if (hover >= 0 && hover < a.Length)
                    {
                        double[] p = a[hover]; float px = PX(r, p[0]), py = PY(r, p[1], y0, ym);
                        using (Pen vp = new Pen(Color.FromArgb(120, T.Text))) g.DrawLine(vp, px, r.Top, px, r.Bottom);
                        using (Brush b = new SolidBrush(T.Amber)) g.FillEllipse(b, px - 5, py - 5, 10, 10);
                        string t = (p[0] / 1e6).ToString("0.000", CultureInfo.InvariantCulture) + " MHz   ROS " + p[1].ToString("0.00", CultureInfo.InvariantCulture); SizeF sz = g.MeasureString(t, Font); float bx = Math.Min(Math.Max(r.Left, px - sz.Width / 2), r.Right - sz.Width - 6);
                        using (Brush b = new SolidBrush(Color.FromArgb(235, T.Panel2))) g.FillRectangle(b, bx, r.Top + 4, sz.Width + 8, sz.Height + 4);
                        using (Brush b = new SolidBrush(T.Text)) g.DrawString(t, Font, b, bx + 4, r.Top + 6);
                    }
                    if (saveMsg.Length > 0) g.DrawString(saveMsg, f, tb, r.Left, chart.Height - 18);
                }
            }

            // ---------------------------------------------------------------- PDF
            void SavePdf()
            {
                try
                {
                    using (SaveFileDialog d = new SaveFileDialog())
                    {
                        d.Filter = "PDF (*.pdf)|*.pdf"; d.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                        d.FileName = "ROS_" + rig.Def.Key + "_" + (lo / 1000000.0).ToString("0.#", CultureInfo.InvariantCulture) + "MHz_" + started.ToString("yyyyMMdd_HHmm") + ".pdf";
                        if (d.ShowDialog(this) != DialogResult.OK) return;
                        double[][] a; lock (pts) a = pts.ToArray();
                        File.WriteAllBytes(d.FileName, Pdf.Build(rig.Def.Name, started, lo, hi, a, powerInfo));
                        saveMsg = "Enregistré : " + d.FileName; chart.Invalidate();
                    }
                }
                catch (Exception ex) { MessageBox.Show(this, "Enregistrement impossible : " + ex.Message, "Mesure ROS"); }
            }
        }

        // PDF minimal écrit à la main : une page A4 paysage, texte Helvetica et tracé vectoriel
        static class Pdf
        {
            static readonly Encoding W = Encoding.GetEncoding(1252);
            static string Esc(string s) { StringBuilder b = new StringBuilder(); foreach (byte c in W.GetBytes(s)) { if (c == '(' || c == ')' || c == '\\') b.Append('\\').Append((char)c); else if (c < 32 || c > 126) b.Append('\\').Append(Convert.ToString(c, 8).PadLeft(3, '0')); else b.Append((char)c); } return b.ToString(); }
            static string N(double v) { return v.ToString("0.##", CultureInfo.InvariantCulture); }
            public static byte[] Build(string radio, DateTime when, long lo, long hi, double[][] a, string power)
            {
                double mxr = 1; foreach (double[] p in a) if (p[1] > mxr) mxr = p[1]; List<byte[]> pages = new List<byte[]>();
                for (int pv = 0; pv < (mxr > 3 ? 2 : 1); pv++)
                {
                StringBuilder c = new StringBuilder(); double y0 = pv == 0 ? 1 : 3, ym = pv == 0 ? 3 : Math.Max(3.2, Math.Ceiling(mxr * 10) / 10), tks = ym - y0 <= 1 ? 0.2 : ym - y0 <= 2.5 ? 0.5 : ym - y0 <= 6 ? 1 : 2;
                double L = 70, R = 800, B = 110, Tp = 440, w = R - L, h = Tp - B;
                Func<double, double> X = delegate(double hz) { return L + (hz - lo) / (double)(hi - lo) * w; }; Func<double, double> Y = delegate(double ros) { return B + (Math.Max(y0, Math.Min(ros, ym)) - y0) / (ym - y0) * h; };
                Action<double, double, string, int> Txt = delegate(double x, double y, string s, int sz) { c.Append("BT /F1 " + sz + " Tf " + N(x) + " " + N(y) + " Td (" + Esc(s) + ") Tj ET\n"); };
                string band = (lo / 1e6).ToString("0.###", CultureInfo.InvariantCulture) + " – " + (hi / 1e6).ToString("0.###", CultureInfo.InvariantCulture) + " MHz";
                Txt(L, 550, "Mesure du ROS en fonction de la fréquence" + (pv == 0 ? " — vue ROS max 3" : " — vue ROS > 3"), 20);
                Txt(L, 528, "Poste : " + radio + "     Bande : " + band + "     Pas : " + (StepOf(lo, hi) / 1000) + " kHz", 11);
                Txt(L, 512, "Date : " + when.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) + "     Heure : " + when.ToString("HH:mm:ss", CultureInfo.InvariantCulture) + "     Puissance : " + power, 11);
                double mn = double.MaxValue, fm = 0, mx = 0, sum = 0; foreach (double[] p in a) { if (p[1] < mn) { mn = p[1]; fm = p[0]; } if (p[1] > mx) mx = p[1]; sum += p[1]; }
                if (a.Length > 0) Txt(L, 496, "ROS mini : " + N(Math.Round(mn, 2)) + " à " + (fm / 1e6).ToString("0.000", CultureInfo.InvariantCulture) + " MHz     ROS maxi : " + N(Math.Round(mx, 2)) + "     Moyenne : " + N(Math.Round(sum / a.Length, 2)) + "     Points : " + a.Length, 11);
                c.Append("0.8 w 0.85 G\n"); for (double y = Math.Ceiling(y0 / tks - 1e-9) * tks; y <= ym + 0.001; y += tks) { c.Append(N(L) + " " + N(Y(y)) + " m " + N(R) + " " + N(Y(y)) + " l S\n"); Txt(L - 28, Y(y) - 3, y.ToString("0.0#", CultureInfo.InvariantCulture), 9); }
                double span = (hi - lo) / 1e6, xs = span <= 0.3 ? 0.05 : span <= 1 ? 0.1 : span <= 3 ? 0.25 : 0.5;
                for (double m = Math.Ceiling(lo / 1e6 / xs) * xs; m <= hi / 1e6 + 1e-9; m += xs) { c.Append(N(X(m * 1e6)) + " " + N(B) + " m " + N(X(m * 1e6)) + " " + N(Tp) + " l S\n"); Txt(X(m * 1e6) - 10, B - 14, m.ToString("0.###", CultureInfo.InvariantCulture), 9); }
                Txt(R - 20, B - 28, "MHz", 9); Txt(L - 28, Tp + 10, "ROS", 9);
                foreach (double lim in new[] { 1.5, 2.0, 3.0 }) if (lim > y0 && lim < ym) { c.Append("[4 3] 0 d 1 " + (lim >= 2.0 ? "0.2 0.2" : "0.6 0") + " RG 1 w " + N(L) + " " + N(Y(lim)) + " m " + N(R) + " " + N(Y(lim)) + " l S [] 0 d\n"); }
                c.Append("0 G 1 w " + N(L) + " " + N(B) + " " + N(w) + " " + N(h) + " re S\n");
                if (a.Length > 0) { c.Append("0 0.45 0.75 RG 1.6 w "); for (int i = 0; i < a.Length; i++) c.Append(N(X(a[i][0])) + " " + N(Y(a[i][1])) + (i == 0 ? " m " : " l ")); c.Append("S\n"); }
                Txt(L, 60, "Lignes pointillées : ROS 1,5 (orange), 2 et 3 (rouge). Mesure faite par HamRadioLink (touche Mesure ROS).", 9);
                pages.Add(Encoding.ASCII.GetBytes(c.ToString()));
                }
                MemoryStream ms = new MemoryStream(); List<int> off = new List<int>(); int np = pages.Count;
                Action<string> S = delegate(string s0) { byte[] bb = Encoding.ASCII.GetBytes(s0); ms.Write(bb, 0, bb.Length); };
                S("%PDF-1.4\n");
                StringBuilder kids = new StringBuilder(); for (int i = 0; i < np; i++) kids.Append((6 + 2 * i) + " 0 R ");
                string[] objs = { "<< /Type /Catalog /Pages 2 0 R >>", "<< /Type /Pages /Kids [" + kids + "] /Count " + np + " >>", "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>" };
                for (int i = 0; i < 2; i++) { off.Add((int)ms.Length); S((i + 1) + " 0 obj\n" + objs[i] + "\nendobj\n"); }
                off.Add((int)ms.Length); S("3 0 obj\n" + objs[2] + "\nendobj\n");
                for (int i = 0; i < np; i++)
                {
                    off.Add((int)ms.Length); S((6 + 2 * i) + " 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 842 595] /Resources << /Font << /F1 3 0 R >> >> /Contents " + (7 + 2 * i) + " 0 R >>\nendobj\n");
                    off.Add((int)ms.Length); S((7 + 2 * i) + " 0 obj\n<< /Length " + pages[i].Length + " >>\nstream\n"); ms.Write(pages[i], 0, pages[i].Length); S("\nendstream\nendobj\n");
                }
                int xr = (int)ms.Length, tot = 6 + 2 * np; S("xref\n0 " + tot + "\n0000000000 65535 f \n");
                foreach (int o in off.GetRange(0, 3)) S(o.ToString("0000000000") + " 00000 n \n");
                S("0000000000 65535 f \n0000000000 65535 f \n");
                foreach (int o in off.GetRange(3, off.Count - 3)) S(o.ToString("0000000000") + " 00000 n \n");
                S("trailer\n<< /Size " + tot + " /Root 1 0 R >>\nstartxref\n" + xr + "\n%%EOF\n");
                return ms.ToArray();
            }
        }
    }
}
