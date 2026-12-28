using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Clavier à l'écran pour saisir une fréquence (clic dans la fenêtre d'un VFO, hors des chiffres, ou double clic).
    // Sa taille se règle avec les boutons A− / A+ (60 à 300 %, mémorisée). Le clavier de l'ordinateur marche aussi : chiffres, point, Retour, Entrée, Échap.
    // Un nombre inférieur à 100 est lu en MHz (14.074), sinon en kHz (14074) ; avec un point, il est aussi lu en MHz si le poste va jusque-là (145.500 sur un poste VHF).
    public class FreqPad : Form, INavNews
    {
        string text = ""; Label lbVal, lbInfo; int pct; readonly string title; readonly double startKHz, maxKHz;
        public double ResultKHz; public string NavNews() { double k; return text.Length == 0 ? "" : Parse(out k) ? VoiceText.Freq((long)Math.Round(k * 1000)) : text; }      // voix : le nombre tapé, dit en fréquence dès qu'il se lit ainsi
        internal static Func<double, double, double?> Fake;      // essais : réponse donnée sans ouvrir la fenêtre (fréquence actuelle, maximum du poste)
        public static double? Ask(IWin32Window owner, string title, double currentKHz, double maxKHz)
        {
            if (Fake != null) return Fake(currentKHz, maxKHz); using (FreqPad f = new FreqPad(title, currentKHz, maxKHz)) { return f.ShowDialog(owner) == DialogResult.OK ? (double?)f.ResultKHz : null; }
        }
        public static void Shot(string path) { using (FreqPad f = new FreqPad("VFO-A", 14074.0, 60000.0)) { f.text = "14.25"; f.Show2(); f.StartPosition = FormStartPosition.Manual; f.Location = new Point(50, 50); f.Show(); Application.DoEvents(); using (Bitmap b = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(b, new Rectangle(0, 0, b.Width, b.Height)); b.Save(path); } } }
        FreqPad(string ttl, double kHz, double maxKHz)
        {
            title = ttl; startKHz = kHz; this.maxKHz = maxKHz; pct = Math.Max(60, Math.Min(300, Cfg.GetInt("keypad.pct", 100)));
            FormBorderStyle = FormBorderStyle.FixedToolWindow; StartPosition = FormStartPosition.Manual; ShowInTaskbar = false; KeyPreview = true; BackColor = T.Panel; ForeColor = T.Text; TopMost = true;
            KeyPress += delegate(object s, KeyPressEventArgs e)
            {
                if (char.IsDigit(e.KeyChar)) Add(e.KeyChar.ToString()); else if (e.KeyChar == '.' || e.KeyChar == ',') Add("."); else if (e.KeyChar == (char)8) Back(); else if (e.KeyChar == (char)13) Ok(); else return; e.Handled = true;
            };
            KeyDown += delegate(object s, KeyEventArgs e) { if (e.KeyCode == Keys.Escape) { DialogResult = DialogResult.Cancel; Close(); } };
            Build(); Place(); string sv = System.Text.RegularExpressions.Regex.Replace(title, @"^.*\bVFO.?([AB])\b.*$", "VFO $1"); AccessibleName = VoiceLang.Code == "fr" ? "fréquence " + (sv.StartsWith("VFO") ? "" : "du ") + sv + ", tapez-la puis Entrée" : sv + ", fréquence, tapez-la puis entrée"; if (startKHz > 0) AccessibleDescription = VoiceText.Freq((long)Math.Round(startKHz * 1000));
        }
        void Place()
        {
            Point p = Cursor.Position; Rectangle wa = Screen.FromPoint(p).WorkingArea; int x = Math.Max(wa.Left, Math.Min(p.X - Width / 2, wa.Right - Width)), y = Math.Max(wa.Top, Math.Min(p.Y - 40, wa.Bottom - Height)); Location = new Point(x, y);
        }
        void Build()
        {
            SuspendLayout(); Controls.Clear(); float s = pct / 100f; int cell = (int)Math.Round(64 * s), gap = (int)Math.Round(6 * s), m = (int)Math.Round(10 * s); int w = m * 2 + cell * 3 + gap * 2;
            Text = title; Font f9 = new Font("Segoe UI", 9f * s), fBig = new Font("Consolas", 20f * s, FontStyle.Bold), fBtn = new Font("Segoe UI Semibold", 16f * s);
            int y = m;
            Button am = Mk("A−", m, y, (int)(34 * s), (int)(26 * s), f9), ap = Mk("A+", m + (int)(38 * s), y, (int)(34 * s), (int)(26 * s), f9);
            am.Click += delegate { Resize(-20); }; ap.Click += delegate { Resize(20); }; am.AccessibleName = "réduire cette fenêtre"; ap.AccessibleName = "agrandir cette fenêtre";
            Label lt = new Label(); lt.Text = "taille " + pct + " %"; lt.Font = f9; lt.ForeColor = T.Dim; lt.SetBounds(m + (int)(80 * s), y + (int)(4 * s), (int)(120 * s), (int)(20 * s)); Controls.Add(lt);
            y += (int)(32 * s);
            lbVal = new Label(); lbVal.Font = fBig; lbVal.ForeColor = Color.FromArgb(255, 226, 150); lbVal.BackColor = T.Bg; lbVal.TextAlign = ContentAlignment.MiddleRight; lbVal.SetBounds(m, y, w - 2 * m, (int)(46 * s)); Controls.Add(lbVal); y += (int)(48 * s);
            lbInfo = new Label(); lbInfo.Font = f9; lbInfo.ForeColor = T.Dim; lbInfo.TextAlign = ContentAlignment.MiddleRight; lbInfo.SetBounds(m, y, w - 2 * m, (int)(22 * s)); Controls.Add(lbInfo); y += (int)(26 * s);
            string[] keys = { "7", "8", "9", "4", "5", "6", "1", "2", "3", ".", "0", "⌫" };
            for (int i = 0; i < 12; i++)
            {
                string k = keys[i]; Button b = Mk(k, m + (i % 3) * (cell + gap), y + (i / 3) * (cell + gap), cell, cell, fBtn);
                b.Click += delegate { if (k == "⌫") Back(); else Add(k); }; b.AccessibleName = k == "." ? "point" : k == "⌫" ? "effacer le dernier chiffre" : k;
            }
            y += 4 * (cell + gap);
            Button c = Mk("C", m, y, cell, (int)(46 * s), fBtn), ok = Mk("OK", m + cell + gap, y, cell * 2 + gap, (int)(46 * s), fBtn); ok.BackColor = Color.FromArgb(28, 134, 50);
            c.Click += delegate { text = ""; Show2(); }; ok.Click += delegate { Ok(); }; c.AccessibleName = "tout effacer";
            y += (int)(46 * s) + m; ClientSize = new Size(w, y); ResumeLayout(); Show2();
        }
        Button Mk(string t, int x, int y, int w, int h, Font f) { Button b = new Button(); b.Text = t; b.Font = f; b.SetBounds(x, y, w, h); b.FlatStyle = FlatStyle.Flat; b.BackColor = T.Panel2; b.ForeColor = T.Text; b.FlatAppearance.BorderColor = T.Edge; b.TabStop = false; Controls.Add(b); return b; }
        void Resize(int d) { pct = Math.Max(60, Math.Min(300, pct + d)); Cfg.SetInt("keypad.pct", pct); Cfg.Save(); Point oc = Location; Build(); Location = oc; Rectangle wa = Screen.FromPoint(Location).WorkingArea; Location = new Point(Math.Max(wa.Left, Math.Min(Left, wa.Right - Width)), Math.Max(wa.Top, Math.Min(Top, wa.Bottom - Height))); }
        void Add(string k) { if (k == "." && (text.Contains(".") || text.Length == 0)) { if (text.Length == 0) text = "0"; else return; } if (text.Length >= 12) return; text += k; Show2(); }
        void Back() { if (text.Length > 0) text = text.Substring(0, text.Length - 1); Show2(); }
        bool Parse(out double kHz) { return Read(text, maxKHz, out kHz); }
        public static bool Read(string text, double maxKHz, out double kHz) { kHz = 0; double d; if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out d) || d <= 0) return false; kHz = d < 100 || (text.IndexOf('.') >= 0 && d * 1000 <= maxKHz) ? d * 1000 : d; return true; }
        void Show2()
        {
            lbVal.Text = text.Length > 0 ? text : (startKHz / 1000.0).ToString("0.######", CultureInfo.InvariantCulture); lbVal.ForeColor = text.Length > 0 ? Color.FromArgb(255, 226, 150) : T.Dim;
            double k; lbInfo.Text = Parse(out k) ? "= " + k.ToString("#,##0.###", CultureInfo.GetCultureInfo("fr-FR")) + " kHz" : "14.074 = MHz   ·   14074 = kHz";
        }
        void Ok() { double k; if (!Parse(out k)) return; ResultKHz = k; DialogResult = DialogResult.OK; Close(); }
    }
}