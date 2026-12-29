using System;
using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Essais de la fenêtre d'aide (HRL_ONLY=aide) : sur un grand et un petit écran, la barre de défilement est toujours là, la croix et « Fermer » aussi, la fin du texte se lit, Échap, Entrée et la croix ferment.
    public static class HelpTest
    {
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i); [DllImport("user32.dll")] static extern IntPtr GetSystemMenu(IntPtr h, bool revert); [DllImport("user32.dll")] static extern int GetMenuState(IntPtr m, int id, int flags); [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, int m, IntPtr w, IntPtr l);
        static void Pump(int ms) { int t = Environment.TickCount; do { Application.DoEvents(); System.Threading.Thread.Sleep(10); } while (unchecked(Environment.TickCount - t) < ms); }
        static T In<T>(Control p, string text) where T : Control { foreach (Control c in p.Controls) { T t = c as T; if (t != null && (text == null || t.Text == text)) return t; t = In<T>(c, text); if (t != null) return t; } return null; }

        public static void Run(Action<bool, string> check, Action<string> info)
        {
            string one = (string)typeof(MainForm).GetField("EditHelpText", BindingFlags.NonPublic | BindingFlags.Static).GetRawConstantValue(), end = "dernière ligne de l'aide", text = one + "\n\n" + one + "\n" + end; Func<Control, Rectangle> was = HelpForm.Area; Form main = new Form(); main.StartPosition = FormStartPosition.Manual; main.Bounds = new Rectangle(20, 20, 700, 500); main.Show(); int n = 0;
            try
            {
                foreach (Size z in new Size[] { new Size(1920, 1040), new Size(1366, 728), new Size(1280, 680), new Size(1024, 560), new Size(800, 460) }) foreach (string t in new string[] { text, "Une ligne.\n" + end })
                {
                    Rectangle s = new Rectangle(Point.Empty, z); HelpForm.Area = delegate { return s; }; string w = z.Width + "x" + z.Height + (t == text ? ", texte long" : ", texte court"); HelpForm f = HelpForm.Open(main, new HelpForm("essai", "Aide — essai", t, 52, true, "Une page (GitHub)", "http://127.0.0.1:9/")); Pump(120); n++; TextBox tb = In<TextBox>(f, null); Button ok = In<Button>(f, "Fermer"), web = In<Button>(f, "Une page (GitHub)");
                    check(f.Visible && s.Contains(f.Bounds), "aide, écran " + w + " : la fenêtre " + f.Bounds + " dépasse de l'écran"); check(!f.Modal && main.Enabled, "aide, " + w + " : elle bloque le programme"); check((GetWindowLong(tb.Handle, -16) & 0x200000) != 0, "aide, " + w + " : pas de barre de défilement");
                    int close = GetMenuState(GetSystemMenu(f.Handle, false), 0xF060, 0); check(f.ControlBox && f.FormBorderStyle == FormBorderStyle.Sizable && (close == -1 || (close & 3) == 0), "aide, " + w + " : croix absente ou grisée (" + close + ")");
                    foreach (Button b in new Button[] { ok, web }) check(b != null && f.ClientRectangle.Contains(f.RectangleToClient(b.RectangleToScreen(b.ClientRectangle))), "aide, " + w + " : bouton coupé"); check(!ok.Bounds.IntersectsWith(web.Bounds) && f.AcceptButton == ok, "aide, " + w + " : boutons");
                    tb.Select(tb.TextLength, 0); tb.ScrollToCaret(); Pump(30); Point p = tb.GetPositionFromCharIndex(tb.TextLength - 1); check(tb.Text.EndsWith(end) && p.Y >= 0 && p.Y + f.Font.Height <= tb.ClientSize.Height + 2, "aide, " + w + " : la dernière ligne n'est pas visible (" + p.Y + " sur " + tb.ClientSize.Height + ")");
                    int how = n % 3; string q = how == 0 ? "Échap" : how == 1 ? "Entrée" : "la croix"; if (how == 2) PostMessage(f.Handle, 0x112, (IntPtr)0xF060, IntPtr.Zero); else { PostMessage(tb.Handle, 0x100, (IntPtr)(how == 0 ? 27 : 13), (IntPtr)1); PostMessage(tb.Handle, 0x101, (IntPtr)(how == 0 ? 27 : 13), unchecked((IntPtr)(int)0xC0000001)); } Pump(120); check(f.IsDisposed || !f.Visible, "aide, " + w + " : " + q + " ne la ferme pas"); if (!f.IsDisposed) f.Dispose();
                }
                // une seule de chaque sorte ; un autre texte prend sa place
                HelpForm.Area = was; HelpForm a = HelpForm.Open(main, new HelpForm("essai", "A", "texte A", 30, true, null, null)), a2 = HelpForm.Open(main, new HelpForm("essai", "A", "texte A", 30, true, null, null)); check(a == a2 && !a.IsDisposed, "aide redemandée : une seconde fenêtre s'ouvre"); HelpForm c = HelpForm.Open(main, new HelpForm("essai", "B", "texte B", 30, true, null, null)); Pump(50); check(a.IsDisposed && c.Visible && In<TextBox>(c, null).Text == "texte B", "aide d'un autre sujet : le texte n'a pas changé"); HelpForm e = HelpForm.Open(main, new HelpForm("essai2", "C", "texte C", 30, true, null, null)); Pump(50); check(c.Visible && e.Visible, "deux aides de sortes différentes"); c.Close(); e.Close();
                // place mémorisée sur un grand écran : ramenée dans celui-ci
                Rectangle r = Screen.FromControl(main).WorkingArea; Cfg.Set("wp.HelpForm.essai3", "50,40," + (r.Width + 900) + "," + (r.Height + 700)); WinPlace.Install(); HelpForm g = HelpForm.Open(main, new HelpForm("essai3", "D", text, 52, true, null, null)); Pump(150); check(r.Contains(g.Bounds), "aide, place d'un plus grand écran : " + g.Bounds + " dans " + r); g.Close(); Pump(50); WinPlace.Remove(); Cfg.Set("wp.HelpForm.essai3", "");
                Short(check, main);
            }
            finally { HelpForm.Area = was; main.Dispose(); }
            info("  (info) aide : " + n + " fenêtres ouvertes, cinq tailles d'écran");
        }

        // toute autre fenêtre plus haute que l'écran : elle y est ramenée, et ses boutons s'atteignent
        static void Short(Action<bool, string> check, Form main)
        {
            Func<Form, Rectangle> was = WinPlace.Area; Rectangle s = new Rectangle(0, 0, 1366, 728); WinPlace.Area = delegate { return s; }; WinPlace.Install(); try
            {
                foreach (int tall in new int[] { 600, 900 }) foreach (bool sizable in new bool[] { false, true })
                {
                    string w = "fenêtre de " + tall + " points, " + (sizable ? "redimensionnable" : "fixe"); Form f = new Form(); f.Text = w; f.FormBorderStyle = sizable ? FormBorderStyle.Sizable : FormBorderStyle.FixedDialog; f.StartPosition = FormStartPosition.CenterParent; f.ClientSize = new Size(560, tall); TextBox t = new TextBox(); t.SetBounds(20, 20, 200, 24); Button ok = new Button(); ok.Text = "OK"; ok.SetBounds(440, tall - 44, 90, 30); if (sizable) ok.Anchor = AnchorStyles.Bottom | AnchorStyles.Right; Label foot = new Label(); foot.Dock = DockStyle.Bottom; foot.Height = 8; f.Controls.AddRange(new Control[] { t, ok, foot }); Size full = f.Size;
                    f.Show(main); Pump(120); bool cut = tall > 700; check(!cut || s.Contains(f.Bounds), w + " : " + f.Bounds + " dépasse de l'écran"); check(cut || f.Size == full, w + " : taille changée sans raison, " + f.Size); check(f.VerticalScroll.Visible == (cut && !sizable) && !f.HorizontalScroll.Visible, w + " : barres de défilement " + f.VerticalScroll.Visible + " / " + f.HorizontalScroll.Visible);
                    if (cut && !sizable) check(ok.Top == tall - 44 && foot.Bottom == tall, w + " : le contenu a bougé (" + ok.Top + ", " + foot.Bottom + ")"); f.ActiveControl = ok; Pump(60); check(f.ClientRectangle.Contains(ok.Bounds), w + " : le bouton OK reste hors de vue, " + ok.Bounds + " dans " + f.ClientSize);
                    if (!sizable)
                    {   // cachée puis rouverte ; puis elle change de taille d'elle-même
                        f.Hide(); f.Show(main); Pump(80); check(f.VerticalScroll.Visible == cut && (!cut || s.Contains(f.Bounds)), w + ", rouverte : barre de défilement " + f.VerticalScroll.Visible + ", " + f.Bounds); f.ClientSize = new Size(560, 500); Pump(60); check(!f.VerticalScroll.Visible && f.ClientSize.Height >= 500 && f.ClientSize.Height < 520 && t.Top == 20, w + ", ramenée à 500 : " + f.VerticalScroll.Visible + ", " + f.ClientSize + ", " + t.Top);
                        f.ClientSize = new Size(560, 900); Pump(60); check(f.VerticalScroll.Visible && s.Contains(f.Bounds) && f.DisplayRectangle.Height >= 900 && f.DisplayRectangle.Height < 920, w + ", agrandie à 900 : " + f.VerticalScroll.Visible + ", " + f.Bounds + ", " + f.DisplayRectangle);
                    }
                    f.Dispose(); Pump(30);
                }
            }
            finally { WinPlace.Remove(); WinPlace.Area = was; }
        }
    }
}
