using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Toute fenêtre du logiciel qui s'ouvre (Paramètres, Serveur, Partage…) apparaît sur l'écran où se trouve la fenêtre principale,
    // même si elle n'a pas de fenêtre parente. Les fenêtres à position mémorisée (StartPosition manuelle) ne sont pas touchées.
    public static class WinPlace
    {
        delegate IntPtr HookProc(int code, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] static extern IntPtr SetWindowsHookEx(int id, HookProc p, IntPtr mod, uint thread);
        [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
        [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int code, IntPtr w, IntPtr l);
        [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
        static HookProc proc; static IntPtr hook = IntPtr.Zero; static readonly HashSet<IntPtr> seen = new HashSet<IntPtr>();

        public static void Install()
        {
            if (hook != IntPtr.Zero) return;
            proc = Cb; hook = SetWindowsHookEx(5 /* WH_CBT */, proc, IntPtr.Zero, GetCurrentThreadId());
        }
        // à la fin du programme : Windows ferme encore des fenêtres alors que .NET est déjà arrêté ; un rappel resté en place faisait alors finir le programme sur une erreur
        public static void Remove() { if (hook != IntPtr.Zero) { UnhookWindowsHookEx(hook); hook = IntPtr.Zero; } }
        static IntPtr Cb(int code, IntPtr w, IntPtr l)
        {
            if (code == 5 /* HCBT_ACTIVATE */) { try { Fix(w); } catch { } }
            return CallNextHookEx(hook, code, w, l);
        }
        // Mémoire de position : chaque fenêtre du logiciel (Moniteur CAT, spectre, alertes, serveur…) se rouvre à la taille et sur l'écran de sa dernière fermeture.
        static readonly HashSet<Form> hooked = new HashSet<Form>();
        static bool Mine(Form f)
        {
            string ns = f.GetType().Namespace; if (ns != "HamRadioLink" && ns != "HamRadioLink.IC7760") return false;
            return !(f is MainForm) && !(f is FreqPad) && !(f is IC7760.MainForm) && f.TopLevel && f.ControlBox && f.FormBorderStyle != FormBorderStyle.None;
        }
        static void Remember(Form f)
        {
            try
            {
                if (!Mine(f) || f.WindowState != FormWindowState.Normal) return;
                string key = "wp." + f.GetType().Name + (f is HelpForm ? "." + f.Name : "");      // chaque aide a sa place : leurs tailles n'ont rien à voir
                bool sizable = Sizable(f);
                string[] p = Cfg.Get(key, "").Split(','); int x, y, w, hh;
                if (p.Length >= 4 && int.TryParse(p[0], out x) && int.TryParse(p[1], out y) && int.TryParse(p[2], out w) && int.TryParse(p[3], out hh) && w >= 200 && hh >= 120)
                {
                    Rectangle r = new Rectangle(x, y, sizable ? w : f.Width, sizable ? hh : f.Height), best = Rectangle.Empty; bool on = false;
                    foreach (Screen sc in Screen.AllScreens) if (sc.WorkingArea.IntersectsWith(Rectangle.Inflate(r, -40, -20))) { on = true; best = sc.WorkingArea; break; }
                    if (on)
                    {
                        if (sizable) { r.Width = Math.Min(r.Width, best.Width); r.Height = Math.Min(r.Height, best.Height); }      // les autres : Fit, qui leur donne une barre de défilement
                        r.X = Math.Max(best.Left, Math.Min(r.X, best.Right - r.Width)); r.Y = Math.Max(best.Top, Math.Min(r.Y, best.Bottom - r.Height));
                        f.StartPosition = FormStartPosition.Manual; f.Bounds = r;
                    }
                }
                if (!hooked.Add(f)) return;
                Action save = delegate { try { if (f.WindowState == FormWindowState.Normal && f.Visible) { Rectangle b = f.Bounds; Cfg.Set(key, b.X + "," + b.Y + "," + b.Width + "," + b.Height); Cfg.Save(); } } catch { } };
                f.FormClosing += delegate { save(); };
                f.VisibleChanged += delegate { if (!f.Visible) save(); };
                f.Disposed += delegate { hooked.Remove(f); };
            }
            catch { }
        }
        // Fenêtre plus haute ou plus large que l'écran (petit portable) : ramenée à sa taille. Si elle ne se redimensionne pas, une barre de défilement mène à ses boutons, qui restaient hors de vue ; son contenu garde sa place.
        internal static Func<Form, Rectangle> Area = delegate(Form f) { return Screen.FromControl(f).WorkingArea; };      // essais : un petit écran
        static readonly Dictionary<Form, Size> cut = new Dictionary<Form, Size>(); static readonly HashSet<Form> watched = new HashSet<Form>(); static bool fitting;      // cut : fenêtres raccourcies ici, avec la taille donnée
        static bool Sizable(Form f) { return f.FormBorderStyle == FormBorderStyle.Sizable || f.FormBorderStyle == FormBorderStyle.SizableToolWindow; }
        internal static void Fit(Form f)
        {
            if (fitting || f is MainForm || f is FreqPad || f is IC7760.MainForm || f.FormBorderStyle == FormBorderStyle.None || f.WindowState != FormWindowState.Normal) return; bool own = false; Size given;
            if (!Sizable(f) && watched.Add(f)) { f.SizeChanged += delegate { if (!fitting && f.IsHandleCreated) f.BeginInvoke((Action)delegate { if (!f.IsDisposed) Fit(f); }); }; f.Disposed += delegate { watched.Remove(f); cut.Remove(f); }; }      // après coup : au milieu de son changement de taille, les barres de défilement ne suivent pas
            fitting = true; try
            {
                if (cut.TryGetValue(f, out given)) { if (given == f.Size) return; cut.Remove(f); f.AutoScrollPosition = Point.Empty; f.AutoScrollMinSize = Size.Empty; f.AutoScroll = false; }      // elle a changé de taille d'elle-même (égaliseur audio : réception / émission) : on repart de cette taille
                Rectangle a = Area(f); bool tall = f.Height > a.Height, wide = f.Width > a.Width; if (!tall && !wide) return; int w = f.Width, h = f.Height;
                if (Sizable(f)) f.MinimumSize = new Size(Math.Min(f.MinimumSize.Width, a.Width), Math.Min(f.MinimumSize.Height, a.Height));
                else if (!f.AutoScroll)
                {
                    Size c = f.ClientSize - new Size(f.Padding.Right, f.Padding.Bottom); foreach (Control x in f.Controls) if (x.Visible) { if (x.Dock == DockStyle.Bottom) c.Height -= x.Height; if (x.Dock == DockStyle.Right) c.Width -= x.Width; }      // Windows Forms ajoute de lui-même les bandeaux du bas et de droite
                    own = true; f.AutoScrollMinSize = new Size(Math.Max(1, c.Width), Math.Max(1, c.Height)); f.AutoScroll = true; if (tall) w += SystemInformation.VerticalScrollBarWidth; if (wide) h += SystemInformation.HorizontalScrollBarHeight;
                }
                f.Size = new Size(Math.Min(w, a.Width), Math.Min(h, a.Height)); f.Location = new Point(Math.Max(a.Left, Math.Min(f.Left, a.Right - f.Width)), Math.Max(a.Top, Math.Min(f.Top, a.Bottom - f.Height))); if (own) cut[f] = f.Size;
            }
            finally { fitting = false; }
        }
        static void Fix(IntPtr h)
        {
            if (!seen.Add(h)) return;
            Form f = Control.FromHandle(h) as Form; if (f == null) return;
            f.HandleDestroyed += delegate { seen.Remove(h); };
            f.VisibleChanged += delegate { if (!f.Visible) seen.Remove(h); };   // fenêtre masquée puis ré-affichée (ex. Paramètres) : replacée à chaque ouverture
            Remember(f); Fit(f);
            if (f is MainForm || f.StartPosition == FormStartPosition.Manual || f.WindowState != FormWindowState.Normal) return;
            Form main = f.Owner; if (main == null) foreach (Form o in Application.OpenForms) if (o is MainForm) { main = o; break; }
            if (main == null || !main.Visible || main.WindowState == FormWindowState.Minimized) return;
            Screen ms = Screen.FromControl(main); if (Screen.FromControl(f).DeviceName == ms.DeviceName) return;
            Rectangle wa = ms.WorkingArea, b = f.Bounds;
            int x = main.Left + (main.Width - b.Width) / 2, y = main.Top + (main.Height - b.Height) / 2;
            x = Math.Max(wa.Left, Math.Min(x, wa.Right - b.Width)); y = Math.Max(wa.Top, Math.Min(y, wa.Bottom - b.Height));
            f.Location = new Point(x, y); Fit(f);
        }
    }
}
