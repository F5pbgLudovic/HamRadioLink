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
        [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int code, IntPtr w, IntPtr l);
        [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
        static HookProc proc; static IntPtr hook = IntPtr.Zero; static readonly HashSet<IntPtr> seen = new HashSet<IntPtr>();

        public static void Install()
        {
            if (hook != IntPtr.Zero) return;
            proc = Cb; hook = SetWindowsHookEx(5 /* WH_CBT */, proc, IntPtr.Zero, GetCurrentThreadId());
        }
        static IntPtr Cb(int code, IntPtr w, IntPtr l)
        {
            if (code == 5 /* HCBT_ACTIVATE */) { try { Fix(w); } catch { } }
            return CallNextHookEx(hook, code, w, l);
        }
        static void Fix(IntPtr h)
        {
            if (!seen.Add(h)) return;
            Form f = Control.FromHandle(h) as Form; if (f == null) return;
            f.HandleDestroyed += delegate { seen.Remove(h); };
            f.VisibleChanged += delegate { if (!f.Visible) seen.Remove(h); };   // fenêtre masquée puis ré-affichée (ex. Paramètres) : replacée à chaque ouverture
            if (f is MainForm || f.StartPosition == FormStartPosition.Manual || f.WindowState != FormWindowState.Normal) return;
            Form main = f.Owner; if (main == null) foreach (Form o in Application.OpenForms) if (o is MainForm) { main = o; break; }
            if (main == null || !main.Visible || main.WindowState == FormWindowState.Minimized) return;
            Screen ms = Screen.FromControl(main); if (Screen.FromControl(f).DeviceName == ms.DeviceName) return;
            Rectangle wa = ms.WorkingArea, b = f.Bounds;
            int x = main.Left + (main.Width - b.Width) / 2, y = main.Top + (main.Height - b.Height) / 2;
            x = Math.Max(wa.Left, Math.Min(x, wa.Right - b.Width)); y = Math.Max(wa.Top, Math.Min(y, wa.Bottom - b.Height));
            f.Location = new Point(x, y);
        }
    }
}
