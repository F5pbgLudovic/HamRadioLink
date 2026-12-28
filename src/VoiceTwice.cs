using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Voix (2.47) : dans une fenêtre autre que la principale, deux appuis rapides sur + valident, comme son bouton OK ou la touche Entrée. Ils ne changent pas la valeur de l'élément où l'on est.
    // Trois appuis et plus, ou la touche gardée enfoncée, restent des crans ; dans une fenêtre qui n'a rien à valider aussi.
    // Dans une liste, le premier appui avance tout de suite, et la validation revient à la ligne de départ. Ailleurs (case, valeur, zone de saisie), le premier appui attend un tiers de seconde, le temps de savoir si un autre le suit :
    // changer une valeur puis la remettre aurait pu en changer d'autres (la bande change la fréquence, l'indicatif vide le nom).
    static class VoiceTwice
    {
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, IntPtr l); [DllImport("user32.dll")] static extern int GetMessageTime();
        internal const int Gap = 350, Next = 500;      // ms : au plus entre les deux appuis ; pendant ce temps après un appui, un autre ne s'adresse pas à la fenêtre qui vient de s'ouvrir
        internal static int Time { get { return GetMessageTime(); } }      // l'heure de la frappe, pas celle où elle est traitée : un programme occupé un instant ne rapproche pas deux appuis
        static FormFace w; static string key, was; static Keys code; static IntPtr edit; static Action back; static int at, n, held; static Timer tm;      // n : appuis rapides à la suite ; held : ceux qui ne sont pas encore faits ; edit : zone de saisie où + s'écrit ; was : la ligne de départ
        static string Id(NavStop s) { return s != null ? s.Key : ""; }      // vide : aucun élément n'a le clavier (pavé de fréquence)
        static Action Keep(NavStop s) { FormStop q = s as FormStop; NavItem d = s as NavItem; return q != null ? q.Keep() : d != null && d.Keep != null ? d.Keep() : null; }
        static string Line(NavStop s) { FormStop q = s as FormStop; return q != null ? q.Raw() : s.State; }

        // touche + (ou écrite, dans une zone de saisie) d'une fenêtre ; vrai : elle est prise
        public static bool Key(FormFace f, Keys k, bool repeat, IntPtr h)
        {
            bool typing = f.NavTyping(false); if (typing ? !VoiceNav.Plus(k) : VoiceNav.Sign(k) <= 0) { Other(k); return false; }
            int now = Time, gap = unchecked(now - at); at = now; if (repeat) { if (n > 0 && n < 3) { Do(); n = 3; } return false; }      // gardée enfoncée : des crans
            NavStop s = f.Here(); string id = Id(s); if (n > 0 && !(f == w && id == key && gap <= Gap)) { Do(); n = 0; } if (n >= 3) return false; if (n == 2) { Do(); n = 3; return false; }
            if (n == 1) { n = 2; held++; VoiceNav.Still(); Wait(100 + gap * 3 / 2); return true; }      // un troisième appui, au même rythme, doit avoir le temps d'arriver
            string no; if (f.Dropped || (s != null && !typing && (s.Slow || s.Care(1) != null)) || (Of(f, s, out no) == null && no == null)) return false;      // un bouton est pressé par le premier appui ; ce qui fait émettre attend déjà un second appui
            w = f; key = id; code = k; edit = typing ? h : IntPtr.Zero; n = 1; back = typing ? null : Keep(s); was = back != null ? Line(s) : null; held = back == null ? 1 : 0; if (held == 0) return false; VoiceNav.Still(); Wait(Gap); return true;
        }
        // une autre touche : ce qui attendait est fait d'abord ; Échap l'abandonne
        public static void Other(Keys k) { place = 0; if (n == 0) return; if (k == Keys.Escape) held = 0; Do(); n = 0; }
        public static void Click() { Forget(); if (n == 2) held = 0; Other(Keys.None); }
        // pendant ce temps, la fenêtre ne dit pas la ligne où le premier appui a mené
        public static bool Waiting(FormFace f) { return n == 2 && f == w; }

        static void Wait(int ms) { if (tm == null) { tm = new Timer(); tm.Tick += delegate { Tick(); }; } tm.Stop(); tm.Interval = ms; tm.Start(); }
        static void Tick()
        {
            tm.Stop(); if (n == 1) { Do(); n = 0; return; } if (n != 2) return; if (Desk.Down((int)(code & Keys.KeyCode))) { Wait(40); return; }      // encore enfoncée : peut-être des crans
            Valid();
        }
        // les appuis retenus sont faits, là où ils ont été tapés ; le + s'écrit tout de suite (SendMessage), avant la touche qui le suit
        static void Do()
        {
            int m = held; held = 0; if (tm != null) tm.Stop(); FormFace f = w; if (m == 0 || f.F.IsDisposed) return; if (edit != IntPtr.Zero) { for (; m > 0; m--) SendMessage(edit, 0x102, (IntPtr)'+', (IntPtr)1); return; }
            for (; m > 0; m--) { if (Id(f.Here()) != key) return; VoiceNav.Key(f, code, false); }
        }

        // ------------------------------------------------------------ validation
        static void Valid()
        {
            FormFace f = w; if (f.F.IsDisposed || !f.F.Visible || Desk.Fore() != f.F.Handle || Id(f.Here()) != key) { n = held = 0; back = null; return; }
            NavStop s = f.Here(); FormStop q = s as FormStop; string no; Action b = back, go = Of(f, s, out no); if (go == null && no == null) { Do(); n = 0; return; }      // plus rien à valider : ce sont deux crans
            n = held = 0; back = null; if (b != null) { b(); VoiceForms.Known(f); if (Line(s) != was) { VoiceNav.Answer(f, s.State); return; } }      // la liste a changé entre-temps : la ligne où l'on est est dite, rien n'est validé
            if (go == null) { VoiceNav.Answer(f, no); return; } NumericUpDown u = q != null ? q.C as NumericUpDown : null; if (u != null) u.Value = u.Value;      // un nombre tapé est pris en compte
            done = f.F; VoiceNav.Late(f, "fait"); f.F.BeginInvoke(go);
        }
        // ce que valident deux appuis ; null : rien ici, ou pas maintenant (no : pourquoi)
        internal static Action Of(FormFace f, NavStop s, out string no)
        {
            no = null; FormStop q = s as FormStop; DataGridView g = q != null ? q.C as DataGridView : null; if (g != null && g.IsCurrentCellInEditMode) return delegate { g.EndEdit(); VoiceForms.Tell(f.F, q.CellNow); };      // saisie dans une case : elle se termine
            NavItem d = s as NavItem; if (d != null && d.Go != null) return delegate { VoiceNav.Enter(f); };
            NavList l = q != null ? NavList.Find(q.C) : null; if (l != null && l.Enter != null && q.State != null) return l.Enter;      // sans State : liste vide
            Control b = f.Ok; l = NavList.Find(f.F); if (l != null && l.Enter != null && (l.Ok == null || b != l.Ok)) return l.Enter; if (b == null) return null;
            if (!b.Enabled) { no = VoiceNames.Of(b, null) + ", indisponible"; return null; } if (!string.IsNullOrEmpty(b.AccessibleDescription)) return delegate { f.Focus(FormStop.For(b)); VoiceNav.Enter(f); };      // ce bouton fait émettre : il demande toujours son second appui
            return delegate { IButtonControl x = b as IButtonControl; if (x != null) x.PerformClick(); else ((INavPress)b).NavPress(); };
        }
        // fenêtre validée qui se ferme : « O K », dit avec la fenêtre où l'on revient, si elle n'a rien dit de plus précis
        static Form done; public static void Closed(Form f) { if (f != done) return; done = null; VoiceForms.Report("O K", true); }
        internal static void Forget() { done = null; }      // autre touche ou clic : elle se fermera pour une autre raison

        // ------------------------------------------------------------ appuis qui ne s'adressent à personne
        // le second appui, ou la touche restée enfoncée, quand le premier vient d'ouvrir ou de fermer une fenêtre, un menu ou un message. here : là où il arrive
        static int place, pressed;
        public static bool Stray(object here, bool repeat)
        {
            int id = here == null ? 0 : RuntimeHelpers.GetHashCode(here), now = Time; bool other = place != 0 && place != id; if (repeat) return other; bool stray = other && unchecked(now - pressed) < Next; pressed = now; if (!stray) place = id; return stray;
        }
        public static void TestReset() { n = held = place = 0; back = null; done = null; if (tm != null) tm.Stop(); }      // essais automatiques
    }
}
