using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Égaliseur audio 10 bandes sur le PC : émission (micro vers le poste, avec compresseur / limiteur) et réception (son du poste rejoué sur le PC).
    // Fenêtre non bloquante ; chaque réglage agit tout de suite sur le son. Ouverte par un clic droit sur PTT (émission) ou sur le volume AF (réception).
    public class AudioFxForm : Form
    {
        static AudioFxForm inst;
        public static void Open(Form owner, bool tx)
        {
            if (inst != null && !inst.IsDisposed) { inst.Pick(tx); inst.WindowState = FormWindowState.Normal; inst.BringToFront(); inst.Activate(); return; }
            inst = new AudioFxForm(); inst.Pick(tx); inst.Show(owner);
        }

        static readonly Color Back = Color.FromArgb(58, 58, 58), Edit = Color.Black, Txt = Color.FromArgb(225, 225, 225), Pan = Color.FromArgb(64, 64, 64);
        static readonly string[] PresetNames = { "À plat", "Voix claire (présence)", "Graves coupés", "Chaleureux", "Aigus adoucis", "DX (médium renforcé)" };
        static readonly double[][] Presets = {
            new double[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
            new double[] { -6, -4, -2, 0, 1, 3, 4, 2, 0, -2 },
            new double[] { -12, -9, -4, -1, 0, 0, 0, 0, 0, 0 },
            new double[] { 2, 4, 3, 1, 0, -1, -2, -3, -4, -6 },
            new double[] { 0, 0, 0, 0, 0, 0, -1, -3, -6, -9 },
            new double[] { -12, -8, -3, 1, 4, 4, 2, -2, -6, -10 } };

        bool tx = true, loading;
        FxSet cur;
        readonly RadioButton rTx, rRx; readonly CheckBox cEq, cComp; readonly TrackBar[] tb = new TrackBar[10]; readonly Label[] lv = new Label[10];
        readonly NumericUpDown nThr, nRatio, nMake, nCeil, nAtt, nRel; readonly Panel comp, gate; readonly CheckBox cGate; readonly NumericUpDown nGThr, nGRange, nGAtt, nGHold, nGRel; readonly Plot plot; readonly Label status, gr; readonly Button close; readonly ComboBox presets;
        readonly Timer saveT = new Timer { Interval = 800 }, meterT = new Timer { Interval = 100 };

        public AudioFxForm()
        {
            AutoScaleMode = AutoScaleMode.None; Text = "Égaliseur audio 10 bandes — HamRadioLink"; FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(760, 640); BackColor = Back; ForeColor = Txt; Font = new Font("Segoe UI", 8.25f); Icon = Application.OpenForms.Count > 0 ? Application.OpenForms[0].Icon : null;
            rTx = new RadioButton { Text = "Émission (micro vers le poste)", Left = 14, Top = 10, Width = 240, Checked = true }; rRx = new RadioButton { Text = "Réception (son du poste sur le PC)", Left = 270, Top = 10, Width = 260 };
            rTx.AccessibleDescription = "son à régler"; Controls.Add(rTx); Controls.Add(rRx); rTx.CheckedChanged += delegate { if (!loading && rTx.Checked) Pick(true); }; rRx.CheckedChanged += delegate { if (!loading && rRx.Checked) Pick(false); };
            cEq = new CheckBox { Text = "Égaliseur actif", AccessibleName = "égaliseur", Left = 14, Top = 38, Width = 160, ForeColor = Color.White, Font = new Font(Font, FontStyle.Bold) }; Controls.Add(cEq);
            presets = new ComboBox { Left = 180, Top = 36, Width = 210, DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Edit, ForeColor = Txt, FlatStyle = FlatStyle.Flat };
            presets.AccessibleName = "préréglage de l'égaliseur"; Controls.Add(presets); FillPresets();
            Button flat = Flat("À plat", 396, 35, 56, 24); flat.Click += delegate { Apply(Presets[0]); }; Controls.Add(flat);
            Button add = Flat("Enregistrer…", 458, 35, 100, 24); add.Click += delegate { AddPreset(); }; Controls.Add(add);
            Button del = Flat("Supprimer…", 564, 35, 96, 24); del.Click += delegate { DeletePresetMenu(del); }; Controls.Add(del);
            presets.SelectedIndexChanged += delegate { int k = presets.SelectedIndex - 1; if (k >= 0) { Apply(k < Presets.Length ? Presets[k] : UserGains(k - Presets.Length)); if (!Voice.On || VoiceForms.ByMouse) presets.SelectedIndex = 0; } };      // au clavier, + et − passent d'un préréglage à l'autre
            plot = new Plot(this) { Left = 10, Top = 68, Width = 740, Height = 200 }; Controls.Add(plot);

            Panel pb = new Panel { Left = 10, Top = 274, Width = 740, Height = 190, BackColor = Pan }; Controls.Add(pb);
            for (int i = 0; i < 10; i++)
            {
                int x = 14 + i * 72, k = i;
                lv[i] = new Label { Left = x, Top = 6, Width = 64, Height = 16, TextAlign = ContentAlignment.MiddleCenter, ForeColor = Color.FromArgb(140, 215, 255), Text = "0,0 dB" }; pb.Controls.Add(lv[i]);
                TrackBar t = new TrackBar { Orientation = Orientation.Vertical, Minimum = -120, Maximum = 120, TickFrequency = 60, SmallChange = 5, LargeChange = 20, Left = x + 10, Top = 24, Width = 45, Height = 140, TickStyle = TickStyle.Both };
                t.ValueChanged += delegate { if (!loading) { Changed(k, t.Value / 10.0); } }; t.MouseDown += delegate(object s, MouseEventArgs e) { if (e.Button == MouseButtons.Right) { t.Value = 0; } }; NavList.Of(t).Menu = delegate { t.Value = 0; };
                pb.Controls.Add(t); tb[i] = t;
                int f = FxCfg.Freq[i]; t.AccessibleName = f >= 1000 ? (f / 1000.0).ToString("0.##") + " kHz" : f + " Hz"; pb.Controls.Add(new Label { Left = x, Top = 168, Width = 64, Height = 16, TextAlign = ContentAlignment.MiddleCenter, Text = f >= 1000 ? (f / 1000.0).ToString("0.##") + " kHz" : f + " Hz" });
            }

            comp = new Panel { Left = 10, Top = 470, Width = 740, Height = 110, BackColor = Pan }; Controls.Add(comp);
            cComp = new CheckBox { Text = "Compresseur / limiteur actif", AccessibleName = "compresseur et limiteur", Left = 14, Top = 6, Width = 260, ForeColor = Color.White, Font = new Font(Font, FontStyle.Bold) }; comp.Controls.Add(cComp);
            gr = new Label { Left = 400, Top = 8, Width = 320, Height = 18, TextAlign = ContentAlignment.MiddleRight, ForeColor = Color.FromArgb(160, 215, 50), Text = "Réduction : 0,0 dB" }; comp.Controls.Add(gr);
            nThr = Num(comp, "Seuil (dB)", 14, -40, 0, 0); nRatio = Num(comp, "Rapport (:1)", 134, 1, 20, 1); nMake = Num(comp, "Gain de sortie (dB)", 254, 0, 24, 1);
            nCeil = Num(comp, "Plafond limiteur (dB)", 374, -12, 0, 1); nAtt = Num(comp, "Attaque (ms)", 494, 1, 100, 0); nRel = Num(comp, "Relâche (ms)", 614, 20, 1500, 0);
            gate = new Panel { Left = 10, Top = 586, Width = 740, Height = 100, BackColor = Pan }; Controls.Add(gate);
            cGate = new CheckBox { Text = "Noise gate (silence entre les mots) actif", AccessibleName = "silence entre les mots", Left = 14, Top = 6, Width = 340, ForeColor = Color.White, Font = new Font(Font, FontStyle.Bold) }; gate.Controls.Add(cGate);
            nGThr = Num(gate, "Seuil (dB)", 14, -80, -10, 0); nGRange = Num(gate, "Atténuation (dB)", 134, -80, -6, 0); nGAtt = Num(gate, "Attaque (ms)", 254, 1, 50, 0); nGHold = Num(gate, "Maintien (ms)", 374, 0, 1000, 0); nGRel = Num(gate, "Relâche (ms)", 494, 20, 2000, 0);
            foreach (Control c in gate.Controls) if (c is NumericUpDown || c is Label) c.Top -= 8;

            status = new Label { Left = 14, Top = 692, Width = 560, Height = 40, ForeColor = Color.FromArgb(180, 180, 180) }; Controls.Add(status);
            close = Flat("Fermer", 650, 700, 100, 26); close.Click += delegate { Close(); }; Controls.Add(close); NavList.Of(this).Enter = Close;
            cEq.CheckedChanged += delegate { if (!loading) { cur.EqOn = cEq.Checked; Push(); } }; cComp.CheckedChanged += delegate { if (!loading) { cur.CompOn = cComp.Checked; Push(); } }; cGate.CheckedChanged += delegate { if (!loading) { cur.GateOn = cGate.Checked; Push(); } };
            nGThr.ValueChanged += delegate { Pc(); }; nGRange.ValueChanged += delegate { Pc(); }; nGAtt.ValueChanged += delegate { Pc(); }; nGHold.ValueChanged += delegate { Pc(); }; nGRel.ValueChanged += delegate { Pc(); };
            nThr.ValueChanged += delegate { Pc(); }; nRatio.ValueChanged += delegate { Pc(); }; nMake.ValueChanged += delegate { Pc(); }; nCeil.ValueChanged += delegate { Pc(); }; nAtt.ValueChanged += delegate { Pc(); }; nRel.ValueChanged += delegate { Pc(); };
            saveT.Tick += delegate { saveT.Stop(); Cfg.Save(); }; meterT.Tick += delegate { gr.Text = "Réduction : " + FxCfg.GrTx.ToString("0.0") + " dB"; }; meterT.Start();
            FormClosed += delegate { meterT.Stop(); if (saveT.Enabled) { saveT.Stop(); Cfg.Save(); } inst = null; };
        }

        void Pick(bool t)
        {
            AutoScrollPosition = Point.Empty;      // petit écran (WinPlace.Fit) : les hauteurs ci-dessous sont celles de la fenêtre non défilée
            tx = t; loading = true; (t ? rTx : rRx).Checked = true;
            cur = FxCfg.Clone(FxCfg.Get(tx)); cEq.Checked = cur.EqOn; cComp.Checked = cur.CompOn; cGate.Checked = cur.GateOn;
            for (int i = 0; i < 10; i++) { tb[i].Value = (int)Math.Round(cur.G[i] * 10); lv[i].Text = Db(cur.G[i]); }
            SetN(nThr, cur.Thr); SetN(nRatio, cur.Ratio); SetN(nMake, cur.Makeup); SetN(nCeil, cur.Ceil); SetN(nAtt, cur.Att); SetN(nRel, cur.Rel); SetN(nGThr, cur.GThr); SetN(nGRange, cur.GRange); SetN(nGAtt, cur.GAtt); SetN(nGHold, cur.GHold); SetN(nGRel, cur.GRel);
            comp.Visible = tx; gate.Visible = tx; gr.Visible = tx; status.Top = tx ? 692 : 478; close.Top = tx ? 700 : 488; ClientSize = new Size(760, tx ? 736 : 530); loading = false; plot.Invalidate();
            status.Text = tx ? "Appliqué au micro envoyé au poste : actif quand « Micro du PC vers le poste » est coché (clic droit sur PTT). Clic droit sur un curseur = remise à 0."
                : "Appliqué au son du poste rejoué sur le PC : actif quand « Écouter la réception du poste sur le PC » est coché (clic droit sur le volume AF). Clic droit sur un curseur = remise à 0.";
        }
        static string Db(double g) { return (g > 0 ? "+" : "") + g.ToString("0.0") + " dB"; }
        static void SetN(NumericUpDown n, double v) { n.Value = (decimal)Math.Max((double)n.Minimum, Math.Min((double)n.Maximum, v)); }
        void Changed(int i, double g) { cur.G[i] = g; lv[i].Text = Db(g); Push(); }
        void Pc() { if (loading) return; cur.Thr = (double)nThr.Value; cur.Ratio = (double)nRatio.Value; cur.Makeup = (double)nMake.Value; cur.Ceil = (double)nCeil.Value; cur.Att = (double)nAtt.Value; cur.Rel = (double)nRel.Value; cur.GThr = (double)nGThr.Value; cur.GRange = (double)nGRange.Value; cur.GAtt = (double)nGAtt.Value; cur.GHold = (double)nGHold.Value; cur.GRel = (double)nGRel.Value; Push(); }
        // préréglages de l'utilisateur : 10 au maximum, nom libre, communs à l'émission et à la réception (settings.ini : fxpre.n, fxpre.<i>.nom, fxpre.<i>.g)
        const int MaxUser = 10;
        static List<KeyValuePair<string, double[]>> UserPresets()
        {
            List<KeyValuePair<string, double[]>> l = new List<KeyValuePair<string, double[]>>(); int n = Math.Min(MaxUser, Cfg.GetInt("fxpre.n", 0));
            for (int i = 0; i < n; i++)
            {
                string nom = Cfg.Get("fxpre." + i + ".nom", ""); string[] v = Cfg.Get("fxpre." + i + ".g", "").Split(','); double[] g = new double[10]; bool ok = nom.Length > 0 && v.Length == 10;
                for (int k = 0; ok && k < 10; k++) ok = double.TryParse(v[k], NumberStyles.Float, CultureInfo.InvariantCulture, out g[k]);
                if (ok) l.Add(new KeyValuePair<string, double[]>(nom, g));
            }
            return l;
        }
        static void SaveUser(List<KeyValuePair<string, double[]>> l)
        {
            Cfg.RemovePrefix("fxpre."); Cfg.SetInt("fxpre.n", l.Count);
            for (int i = 0; i < l.Count; i++) { Cfg.Set("fxpre." + i + ".nom", l[i].Key); Cfg.Set("fxpre." + i + ".g", string.Join(",", l[i].Value.Select(x => x.ToString("0.0", CultureInfo.InvariantCulture)))); }
            Cfg.Save();
        }
        static double[] UserGains(int i) { List<KeyValuePair<string, double[]>> l = UserPresets(); return i >= 0 && i < l.Count ? l[i].Value : Presets[0]; }
        void FillPresets()
        {
            presets.Items.Clear(); presets.Items.Add("Préréglage…"); foreach (string p in PresetNames) presets.Items.Add(p);
            foreach (KeyValuePair<string, double[]> u in UserPresets()) presets.Items.Add(u.Key); presets.SelectedIndex = 0;
        }
        void AddPreset()
        {
            List<KeyValuePair<string, double[]>> l = UserPresets();
            string nom = Prompt.Ask("Nom du préréglage (24 caractères au plus) :", "Enregistrer le préréglage", "", this); if (nom == null) return;
            nom = nom.Trim(); if (nom.Length == 0) return; if (nom.Length > 24) nom = nom.Substring(0, 24);
            int at = l.FindIndex(u => string.Equals(u.Key, nom, StringComparison.CurrentCultureIgnoreCase));
            if (at < 0 && l.Count >= MaxUser) { MessageBox.Show(this, "10 préréglages au maximum : supprimez-en un d'abord (bouton Supprimer…), ou reprenez le nom d'un préréglage existant pour le remplacer.", "Préréglages", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            double[] g = (double[])cur.G.Clone(); KeyValuePair<string, double[]> kv = new KeyValuePair<string, double[]>(nom, g);
            if (at >= 0) l[at] = kv; else l.Add(kv);
            SaveUser(l); FillPresets(); status.Text = "Préréglage « " + nom + " » enregistré (" + l.Count + " sur " + MaxUser + ").";
        }
        void DeletePresetMenu(Control anchor)
        {
            List<KeyValuePair<string, double[]>> l = UserPresets(); ContextMenuStrip m = new ContextMenuStrip();
            if (l.Count == 0) { m.Items.Add("Aucun préréglage personnel").Enabled = false; }
            for (int i = 0; i < l.Count; i++) { string nom = l[i].Key; m.Items.Add("Supprimer « " + nom + " »", null, delegate { List<KeyValuePair<string, double[]>> c = UserPresets(); c.RemoveAll(u => u.Key == nom); SaveUser(c); FillPresets(); status.Text = "Préréglage « " + nom + " » supprimé."; }); }
            m.Show(anchor, new Point(0, anchor.Height));
        }
        void Apply(double[] g) { loading = true; for (int i = 0; i < 10; i++) { cur.G[i] = g[i]; tb[i].Value = (int)Math.Round(g[i] * 10); lv[i].Text = Db(g[i]); } loading = false; Push(); }
        // l'instantané modifié devient celui du fil audio ; un enregistrement sur disque suit 0,8 s après le dernier geste
        void Push() { FxSet s = FxCfg.Clone(cur); FxCfg.Store(tx, s); plot.Invalidate(); saveT.Stop(); saveT.Start(); }

        static Button Flat(string t, int x, int y, int w, int h) { Button b = new Button { Text = t, Left = x, Top = y, Width = w, Height = h, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(80, 80, 80), ForeColor = Txt }; b.FlatAppearance.BorderColor = Color.FromArgb(120, 120, 120); return b; }
        NumericUpDown Num(Panel p, string label, int x, int min, int max, int dec)
        {
            p.Controls.Add(new Label { Text = label, Left = x, Top = 36, Width = 112 });
            NumericUpDown n = new NumericUpDown { Left = x, Top = 56, Width = 80, Minimum = min, Maximum = max, DecimalPlaces = dec, Increment = dec > 0 ? 0.5m : 1, BackColor = Edit, ForeColor = Txt, AccessibleName = (p == comp ? "compresseur, " : "silence entre les mots, ") + label.ToLowerInvariant().Replace("db)", "dB)").Replace("rapport (:1)", "rapport de compression") }; p.Controls.Add(n); return n;
        }

        // courbe de réponse de l'égaliseur : 20 Hz à 20 kHz (échelle logarithmique), ±12 dB
        class Plot : Control
        {
            readonly AudioFxForm f; const double Span = 2.8;   // 20 Hz à environ 12,6 kHz
            public Plot(AudioFxForm f) { this.f = f; SetStyle(ControlStyles.UserPaint |ControlStyles.OptimizedDoubleBuffer, true); }
            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics; g.Clear(Color.Black); g.SmoothingMode = SmoothingMode.AntiAlias; FxSet s = f.cur; if (s == null) return;
                float L = 44, R = Width - 12, T = 12, B = Height - 24, W = R - L, H = B - T;
                using (Pen grid = new Pen(Color.FromArgb(50, 50, 50))) using (Brush tx = new SolidBrush(Color.FromArgb(150, 150, 150)))
                {
                    for (int d = -12; d <= 12; d += 6) { float y = T + H * (12 - d) / 24f; g.DrawLine(grid, L, y, R, y); g.DrawString((d > 0 ? "+" : "") + d, Font, tx, 6, y - 7); }
                    foreach (int fr in FxCfg.Freq) { float x = L + W * (float)(Math.Log10(fr / 20.0) / Span); g.DrawLine(grid, x, T, x, B); string t = fr >= 1000 ? (fr / 1000.0).ToString("0.##") + "k" : fr.ToString(); g.DrawString(t, Font, tx, x - 8, B + 4); }
                }
                PointF[] pts = new PointF[300];
                for (int i = 0; i < pts.Length; i++) { double fr = 20 * Math.Pow(Math.Pow(10, Span), i / (double)(pts.Length - 1)); double db = Math.Max(-12, Math.Min(12, s.EqOn ? FxCfg.Response(s, fr, 48000) : 0)); pts[i] = new PointF(L + W * i / (pts.Length - 1), T + H * (float)((12 - db) / 24.0)); }
                using (Pen p = new Pen(f.tx ? Color.FromArgb(70, 140, 255) : Color.FromArgb(160, 215, 50), 2.2f)) g.DrawLines(p, pts);
                for (int i = 0; i < 10; i++) { float x = L + W * (float)(Math.Log10(FxCfg.Freq[i] / 20.0) / Span), y = T + H * (float)((12 - Math.Max(-12, Math.Min(12, s.G[i]))) / 24.0); g.FillEllipse(Brushes.White, x - 3, y - 3, 6, 6); }
            }
        }
    }
}
