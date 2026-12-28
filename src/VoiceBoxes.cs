using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Voix (2.46) : ce que Windows affiche lui-même pour le programme. Menus : chaque choix est dit, + l'ouvre et − referme. Messages : titre, texte et bouton proposé, puis chaque bouton ; + l'accepte. Choix d'un fichier : lu au passage, avec les touches de Windows.
    public static class VoiceBoxes
    {
        static bool Wants { get { return Voice.On && VoiceWatch.Wants(VoiceForms.Kind); } }
        static bool odd;      // ce menu ou ce message a trop de mots que la voix enregistrée n'a pas : dit tout entier par la voix de Windows
        static void Say(string t) { if (string.IsNullOrEmpty(t)) return; VoiceNav.Cancel(); Voice.Say(VoiceOrders.Cap(t) + (t.EndsWith(".") ? "" : "."), Voice.Ask, null, odd); }
        [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, int m, IntPtr w, IntPtr l);

        // ------------------------------------------------------------ menus (barre de menus, clic droit)
        static readonly Func<bool> inMenu; static readonly Func<ToolStrip> active; static readonly Action leave; static ToolStrip open; static ToolStripItem item; static bool leaving;
        static VoiceBoxes()
        {
            try      // Windows Forms tient ce menu à jour pour lui-même ; sans ces deux réponses, les menus restent muets, rien d'autre ne change
            {
                Type t = typeof(ToolStripManager).GetNestedType("ModalMenuFilter", BindingFlags.NonPublic); BindingFlags f = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
                active = (Func<ToolStrip>)Delegate.CreateDelegate(typeof(Func<ToolStrip>), t.GetMethod("GetActiveToolStrip", f)); inMenu = (Func<bool>)Delegate.CreateDelegate(typeof(Func<bool>), t.GetProperty("InMenuMode", f).GetGetMethod(true));
                leave = (Action)Delegate.CreateDelegate(typeof(Action), t.GetMethod("ExitMenuMode", f));
            }
            catch { }
        }
        internal static object Open { get { return Active; } }      // menu ouvert, qui reçoit les touches
        static ToolStrip Active { get { try { ToolStrip t = inMenu != null && active != null && inMenu() ? active() : null; return t != null && !t.IsDisposed && t.Visible ? t : null; } catch { return null; } } }
        // un menu refermé par la voix rend le clavier à la fenêtre : sinon Tab tournerait en rond dans la barre de menus
        static void Leave() { leaving = false; try { if (leave != null) leave(); } catch { } }
        static ToolStripItem Chosen(ToolStrip t) { foreach (ToolStripItem i in t.Items) if (i.Selected) return i; return null; }
        public static void First(ToolStrip t) { ToolStripItem a = null; foreach (ToolStripItem i in t.Items) if (i.Available && i.CanSelect && !(i is ToolStripSeparator)) { if (i.Enabled) { i.Select(); return; } if (a == null) a = i; } if (a != null) a.Select(); }
        static string head;      // titre du menu (première ligne grisée, suivie d'un trait) : dit une fois, avant le premier choix
        // vrai tant qu'un menu est ouvert : c'est lui que l'opérateur écoute
        public static bool Menu()
        {
            ToolStrip t = Active; if (leaving && t != null && !(t is ToolStripDropDown)) { Leave(); t = Active; } if (t == null) { leaving = false; if (open != null) { open = null; item = null; VoiceForms.Back(); } return false; } if (t != open) { open = t; item = null; head = t is ToolStripDropDown && t.Items.Count > 2 && !t.Items[0].Enabled && t.Items[1] is ToolStripSeparator ? VoiceNames.Label(t.Items[0].Text) : null; List<string> all = new List<string>(); foreach (ToolStripItem i in t.Items) if (i.Available && !(i is ToolStripSeparator)) all.Add(Said(i)); odd = Voice.Lacks(all); if (!VoiceForms.ByMouse && t is ToolStripDropDown && Chosen(t) == null) First(t); }
            ToolStripItem s = Chosen(t); if (s == item) return true; item = s; if (s != null && !VoiceForms.ByMouse && Wants) { string h = string.IsNullOrEmpty(head) ? "" : VoiceOrders.Cap(head) + ". "; head = null; Say(h + VoiceOrders.Cap(Said(s))); } return true;
        }
        // nom accessible d'un choix : le nom d'une chose de l'opérateur (un cluster), dit sans son adresse
        internal static string Said(ToolStripItem i)
        {
            ToolStripMenuItem m = i as ToolStripMenuItem; ToolStripDropDownItem d = i as ToolStripDropDownItem; string n = !string.IsNullOrEmpty(i.AccessibleName) ? VoiceNames.Own(i.AccessibleName) : VoiceNames.Label(i.Text.Length > 0 ? i.Text : i.ToolTipText ?? ""); return (n.Length > 0 ? n : "choix") + (m != null && m.Checked ? ", marche" : m != null && m.CheckOnClick ? ", arrêt" : "") + (d != null && d.HasDropDownItems ? ", menu" : "") + (i.Enabled ? "" : ", indisponible");
        }
        // menu ouvert : Tab descend, la touche au-dessus de Tab remonte, + choisit, − referme ; les flèches et Entrée gardent leur rôle. Échap referme, et quitte aussi la barre de menus : sinon le suivant s'adresserait encore à elle
        public static bool MenuKey(IntPtr h, Keys k)
        {
            ToolStrip t = Active; if (t == null) return false; bool down = t is ToolStripDropDown, out1 = k == Keys.Escape; int go = VoiceNav.Way(k), sign = go != 0 ? 0 : out1 ? -1 : VoiceNav.Sign(k); if (go == 0 && sign == 0) return false; if (!down && (go != 0 || sign < 0)) { Leave(); open = null; item = null; if (out1) VoiceForms.Back(); return out1; } leaving = sign < 0 && ((ToolStripDropDown)t).OwnerItem != null && !(((ToolStripDropDown)t).OwnerItem.Owner is ToolStripDropDown); if (out1) return false;
            Keys p = go > 0 ? (down ? Keys.Down : Keys.Right) : go < 0 ? (down ? Keys.Up : Keys.Left) : sign > 0 ? Keys.Enter : Keys.Escape; PostMessage(h, 0x100, (IntPtr)(int)p, (IntPtr)1); return true;
        }

        // ------------------------------------------------------------ messages du programme (question, avertissement, erreur)
        [DllImport("user32.dll")] static extern int GetWindowThreadProcessId(IntPtr h, IntPtr pid); [DllImport("kernel32.dll")] static extern int GetCurrentThreadId(); [DllImport("user32.dll")] static extern IntPtr GetFocus(); [DllImport("user32.dll")] static extern int GetDlgCtrlID(IntPtr h);
        delegate bool EnumProc(IntPtr h, IntPtr p); [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr h, EnumProc f, IntPtr p); [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n); [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
        static int asking; static string asked = ""; static IntPtr box, on; static int openAt; static bool ours; static readonly List<BoxButton> hooked = new List<BoxButton>();
        static string Named(int id) { switch (id) { case 1: return "O K"; case 2: return "annuler"; case 3: return "abandonner"; case 4: case 10: return "réessayer"; case 5: return "ignorer"; case 6: return "oui"; case 7: return "non"; case 8: return "fermer"; case 9: return "aide"; case 11: return "continuer"; } return null; }
        static readonly int[][] Ids = { new int[] { 1 }, new int[] { 1, 2 }, new int[] { 3, 4, 5 }, new int[] { 6, 7, 2 }, new int[] { 6, 7 }, new int[] { 4, 2 } };      // mêmes numéros que MessageBoxButtons
        static string Button(int id) { string n = hooked.Count == 1 ? "O K" : Named(id); return n != null ? n + ", bouton" : null; }      // seul bouton : Windows lui donne le numéro d'« annuler »
        // dit avant même que le message s'affiche : titre, texte, puis le bouton proposé
        public static void Ask(string text, string title, MessageBoxButtons b, MessageBoxDefaultButton d)
        {
            Interlocked.Increment(ref asking); if (!Wants) return; try
            {
                int[] ids = Ids[(int)b]; int i = d == MessageBoxDefaultButton.Button2 ? 1 : d == MessageBoxDefaultButton.Button3 ? 2 : 0; string h = VoiceNames.Head(title), t = VoiceNames.Loc(text); if (t.Length > 1200) t = t.Substring(0, 1200);
                asked = (h.Length > 0 && !t.StartsWith(h) ? h + ". " : "") + (t.Length > 0 ? VoiceOrders.Cap(t) + ". " : ""); string all = asked + VoiceOrders.Cap(Button(ids[Math.Min(i, ids.Length - 1)])); odd = Voice.Lacks(new string[] { all }); Say(all);
            }
            catch (Exception ex) { CatLog.Event("voix", "message : " + ErrLog.Say(ex)); }      // le message s'affiche quoi qu'il arrive
        }
        public static void Answered() { Interlocked.Decrement(ref asking); }

        // fenêtre de devant qui n'est pas à Windows Forms : vrai si elle appartient quand même au programme
        public static bool Box(IntPtr h)
        {
            if (GetWindowThreadProcessId(h, IntPtr.Zero) != GetCurrentThreadId()) { Close(); return false; }
            if (h != box) { Close(); box = h; openAt = Environment.TickCount; StringBuilder c = new StringBuilder(64); GetClassName(h, c, 64); ours = asking > 0 && c.ToString() == "#32770"; if (ours) Hook(h); else Browse(h); }
            if (ours) { IntPtr q = GetFocus(); if (q != on) { bool first = on == IntPtr.Zero; on = q; string n = Button(GetDlgCtrlID(q)); if (!first && n != null && Wants) Say(n); } } return true;
        }
        static void Close() { box = on = IntPtr.Zero; hooked.Clear(); }
        static void Hook(IntPtr h) { EnumChildWindows(h, delegate(IntPtr c, IntPtr p) { StringBuilder s = new StringBuilder(16); GetClassName(c, s, 16); if (s.ToString() == "Button") hooked.Add(new BoxButton(c)); return true; }, IntPtr.Zero); }
        sealed class BoxButton : NativeWindow
        {
            public BoxButton(IntPtr h) { AssignHandle(h); }
            protected override void WndProc(ref Message m)
            {
                if (m.Msg == 0x100 && Key(Handle, (Keys)(int)m.WParam.ToInt64() | Control.ModifierKeys, (m.LParam.ToInt64() & 0x40000000L) != 0)) return;
                if (m.Msg == 0x87 && m.LParam != IntPtr.Zero && Marshal.ReadInt32(m.LParam, IntPtr.Size) == 0x100 && Marshal.ReadIntPtr(m.LParam, 2 * IntPtr.Size).ToInt64() == 27 && GetDlgItem(box, 2) == IntPtr.Zero) { m.Result = (IntPtr)4; return; }      // Échap devant « oui / non » : à nous, Windows n'en ferait rien
                if (m.Msg == 0x87 && m.LParam != IntPtr.Zero && Marshal.ReadInt32(m.LParam, IntPtr.Size) == 0x102) { char c = (char)Marshal.ReadIntPtr(m.LParam, 2 * IntPtr.Size).ToInt64(); if (!char.IsLetter(c) && c > ' ') { m.Result = (IntPtr)4; return; } }      // « + » ou « ² » : Windows chercherait un bouton de ce nom et ferait un bruit
                base.WndProc(ref m);
            }
        }
        [DllImport("user32.dll")] static extern IntPtr GetDlgItem(IntPtr h, int id);
        // − ou Échap : « annuler », sinon « non » (Windows ignore Échap devant un simple « oui / non »), sinon le seul bouton
        static bool Refuse(bool repeat)
        {
            int id = 0; foreach (int i in new int[] { 2, 7, 1 }) if (id == 0 && GetDlgItem(box, i) != IntPtr.Zero && (i != 1 || hooked.Count == 1)) id = i; if (id == 0) return false; if (!repeat && unchecked(Environment.TickCount - openAt) > 500) PostMessage(box, 0x111, (IntPtr)id, GetDlgItem(box, id)); return true;
        }
        // + accepte le bouton choisi, jamais dans la demi-seconde où le message apparaît (touche restée enfoncée)
        static bool Key(IntPtr h, Keys k, bool repeat)
        {
            VoiceForms.Typed(k); if (!Voice.On) return false; int go = VoiceNav.Way(k), sign = VoiceNav.Sign(k); if (sign <= 0 && !VoiceForms.Bare(k)) VoiceTwice.Other(k); if (go < 0) { PostMessage(box, 0x28, (IntPtr)1, IntPtr.Zero); return true; } if (sign > 0) { if (!VoiceTwice.Stray(hooked, repeat) && !repeat && unchecked(Environment.TickCount - openAt) > 500) PostMessage(h, 0xF5, IntPtr.Zero, IntPtr.Zero); return true; } if ((k == Keys.Escape || sign < 0) && Refuse(repeat)) return true;
            string id = Shortcuts.Find(k, null); if (id == "v-stop") { Voice.Stop(); return true; } if (id == "v-tout" || id == "v-repete") { Say(asked + Button(GetDlgCtrlID(h))); return true; } return false;
        }

        // ------------------------------------------------------------ fenêtres de Windows (choix d'un fichier, d'un dossier, d'une couleur) : l'élément choisi, tel que Windows le donne aux lecteurs d'écran
        static int browsing;
        static void Browse(IntPtr h)
        {
            StringBuilder t = new StringBuilder(300); GetWindowText(h, t, 300); if (!Wants) return; odd = true; if (t.Length > 0) Say(VoiceNames.Loc(t.ToString())); if (Interlocked.CompareExchange(ref browsing, 1, 0) != 0) return;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try { string was = null; while (Desk.Fore() == h && Voice.On) { string s = Desk.Element(); if (s != null && s != was) { bool first = was == null; was = s; if (!VoiceForms.ByMouse && s.Length > 0) Voice.Say(VoiceNames.Raw(s) + ".", first ? Voice.Info : Voice.Ask, null, true); } Thread.Sleep(80); } }
                catch (Exception ex) { CatLog.Event("voix", "fenêtre de Windows : " + ErrLog.Say(ex)); } finally { Interlocked.Exchange(ref browsing, 0); }
            });
        }
    }
}
