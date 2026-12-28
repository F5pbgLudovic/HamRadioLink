using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Clavier, souris et fenêtre au premier plan, tels que Windows les voit, même quand un autre programme est devant (2.42). Down, Fore, Focus, Front, Switching, Lister et Picked sont remplacés pendant les essais automatiques : le clavier et les fenêtres de l'opérateur ne comptent pas.
    public static class Desk
    {
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int k);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, int what);
        [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
        [DllImport("user32.dll")] static extern IntPtr GetFocus();
        public static Func<int, bool> Down = delegate(int k) { return GetAsyncKeyState(k) < 0; };      // cette touche, ou ce bouton de souris, est-elle enfoncée ?
        public static Func<IntPtr> Fore = GetForegroundWindow;
        public static bool Click { get { return Down(1) || Down(2) || Down(4) || Down(5) || Down(6); } }      // un bouton de la souris est enfoncé
        public static IntPtr Root(IntPtr h) { if (!IsWindow(h)) return IntPtr.Zero; for (IntPtr o; (o = GetWindow(h, 4)) != IntPtr.Zero; ) h = o; return h; }      // la fenêtre elle-même, ou celle dont cette boîte de dialogue dépend (4 : propriétaire) ; zéro : elle n'existe plus
        public static Func<Control> Focus = delegate { return Control.FromHandle(GetFocus()); };      // élément de HamRadioLink qui a le clavier

        // ------------------------------------------------------------ passer devant (2.43) : seulement quand l'opérateur le demande (« aller sur… »)
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] static extern bool BringWindowToTop(IntPtr h);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int how);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsWindowEnabled(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsHungAppWindow(IntPtr h);
        [DllImport("user32.dll")] static extern int GetWindowThreadProcessId(IntPtr h, IntPtr pid);
        [DllImport("user32.dll")] static extern bool AttachThreadInput(int a, int b, bool on);
        [DllImport("kernel32.dll")] static extern int GetCurrentThreadId();
        public static bool Enabled(IntPtr h) { return IsWindowEnabled(h); }      // faux : une boîte de dialogue attend une réponse
        [DllImport("user32.dll")] static extern IntPtr GetActiveWindow();
        [DllImport("user32.dll")] static extern IntPtr SetActiveWindow(IntPtr h);
        // fenêtre qui se ferme (2.46) : celle qui l'a ouverte reprend le clavier. Sans cela, quand elle dépend elle-même d'une autre (étalonnage ouvert depuis les Paramètres), Windows choisit la fenêtre principale et la laisse ouverte derrière
        // o : celle qui l'a ouverte, retenue avant : une fiche de contact est déjà détruite quand on arrive ici, et il arrivait alors que plus aucune fenêtre n'ait le clavier (2.47)
        public static void Back(Form f, Form o) { if (f.Modal || o == null || o.IsDisposed || !o.Visible || !IsWindowEnabled(o.Handle)) return; IntPtr a = GetActiveWindow(); if (a == IntPtr.Zero || (f.IsHandleCreated && a == f.Handle)) SetActiveWindow(o.Handle); }
        // le clavier à cette fenêtre, quand celle qui l'avait vient de se fermer ou de se cacher sans que rien ne l'ait ouverte (journal, bandscope)
        public static void Give(IntPtr h) { SetActiveWindow(h); if (GetForegroundWindow() != h) Front(h); }
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i);
        // élément montré sur sa fenêtre, même quand elle est fermée (journal resté ouvert) : Visible répond alors non pour tout ce qu'elle contient
        public static bool Shown(Control c) { Form f = c.FindForm(); if (f == null || f.Visible) return c.Visible; for (; c != null && c != f; c = c.Parent) if (!c.IsHandleCreated || (GetWindowLong(c.Handle, -16) & 0x10000000) == 0) return false; return true; }
        // Windows refuse qu'un programme passe devant celui où l'opérateur tape, sauf s'ils partagent un instant le même clavier. Rend faux si la fenêtre n'a pas pu passer devant.
        public static Func<IntPtr, bool> Front = delegate(IntPtr h)
        {
            if (IsIconic(h)) ShowWindow(h, 9); if (SetForegroundWindow(h) && GetForegroundWindow() == h) return true; IntPtr f = GetForegroundWindow(); int me = GetCurrentThreadId(), other = f == IntPtr.Zero || IsHungAppWindow(f) ? 0 : GetWindowThreadProcessId(f, IntPtr.Zero);      // 9 : fenêtre réduite, remise à sa taille
            if (other != 0 && other != me && AttachThreadInput(me, other, true)) try { BringWindowToTop(h); SetForegroundWindow(h); } finally { AttachThreadInput(me, other, false); } return GetForegroundWindow() == h;
        };

        // ------------------------------------------------------------ liste Alt + Tab de Windows (2.43) : elle est seulement lue
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
        [DllImport("user32.dll")] static extern IntPtr GetLastActivePopup(IntPtr h);
        delegate bool EnumProc(IntPtr h, IntPtr p); [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc f, IntPtr p); [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        static readonly string[] Lists = { "MultitaskingViewFrame", "ForegroundStaging", "XamlExplorerHostIslandWindow", "TaskSwitcherWnd" };      // Windows 10, Windows 10 pendant l'ouverture, Windows 11, Windows 7 et 8
        static IntPtr seen; static bool list;
        // la liste des fenêtres est-elle à l'écran ? Demandé dix fois par seconde : le nom n'est relu que lorsque la fenêtre de devant change
        public static Func<bool> Switching = delegate { IntPtr h = GetForegroundWindow(); if (h == seen) return list; list = OfList(h); seen = h; return list; };
        static bool OfList(IntPtr h) { StringBuilder c = new StringBuilder(64); GetClassName(h, c, 64); return Array.IndexOf(Lists, c.ToString()) >= 0; }
        [DllImport("user32.dll")] static extern bool EnumThreadWindows(int thread, EnumProc f, IntPtr p);
        // ce fil d'exécution est-il celui de la liste ? Windows donne à HamRadioLink, quand il passe devant, le fil de la fenêtre qui y était : même une liste trop brève pour être vue se reconnaît ainsi
        public static Func<int, bool> Lister = delegate(int thread) { bool yes = false; if (thread != 0) EnumThreadWindows(thread, delegate(IntPtr h, IntPtr p) { yes = OfList(h); return !yes; }, IntPtr.Zero); return yes; };
        static string Title(IntPtr h) { StringBuilder s = new StringBuilder(300); GetWindowText(h, s, 300); return s.ToString(); }
        // noms sous lesquels cette fenêtre peut figurer dans la liste : le sien, et celui de sa boîte de dialogue ouverte ; pas un nom qu'une fenêtre d'un autre programme porte aussi (« Paramètres »)
        public static List<string> Titles(IntPtr h)
        {
            List<string> l = new List<string>(); l.Add(Title(h)); IntPtr p = GetLastActivePopup(h); if (p != h && IsWindowVisible(p)) l.Add(Title(p));
            EnumWindows(delegate(IntPtr w, IntPtr q) { if (IsWindowVisible(w) && Root(w) != h) l.Remove(Title(w)); return true; }, IntPtr.Zero); l.Remove(""); return l;
        }
        [ComImport, Guid("30cbe57d-d9d0-452a-ab13-7ac5ac4825ee"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IUia { void V1(); void V2(); void V3(); void V4(); void V5(); [PreserveSig] int GetFocusedElement(out IElem e); }
        [ComImport, Guid("d22108aa-8ac5-49a5-837b-37bbb3d7591e"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IElem { void V1(); void V2(); void V3(); void V4(); void V5(); void V6(); void V7(); [PreserveSig] int GetCurrentPropertyValue(int id, [MarshalAs(UnmanagedType.Struct)] out object v); }
        [ComImport, Guid("ff48dba4-60ef-4201-aa87-54103eef594e")] class Uia { }
        static IUia uia;
        // nom de la fenêtre choisie dans la liste, tel que Windows le donne aux lecteurs d'écran (UI Automation) ; null = aucune. À demander hors du fil de l'affichage : un dixième de seconde la première fois, une milliseconde ensuite.
        public static Func<string> Picked = delegate
        {
            IElem e = Elem(); if (e == null) return null; string s = Prop(e, 30005); Marshal.ReleaseComObject(e); return s;      // 30005 : le nom
        };
        static IElem Elem() { if (uia == null) uia = (IUia)new Uia(); IElem e; return uia.GetFocusedElement(out e) == 0 ? e : null; }
        static string Prop(IElem e, int id) { object v; return e.GetCurrentPropertyValue(id, out v) == 0 ? v as string : null; }
        // élément choisi dans une fenêtre de Windows (choix d'un fichier…) : son nom, sa nature, ce qu'il contient (2.46). Mêmes conditions.
        public static Func<string> Element = delegate
        {
            IElem e = Elem(); if (e == null) return null; string s = ""; foreach (int id in new int[] { 30005, 30004, 30045 }) { string p = Prop(e, id); if (!string.IsNullOrEmpty(p) && !s.Contains(p)) s += (s.Length > 0 ? ", " : "") + p; } Marshal.ReleaseComObject(e); return s;
        };
    }
}
