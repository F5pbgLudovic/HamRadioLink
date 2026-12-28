using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Essai des pages des Paramètres (HRL_ONLY=pages) : aucun élément n'en cache un autre, aucun texte n'est coupé, rien ne sort de la page.
    // À l'écran, l'élément ajouté le premier est DEVANT les suivants : une étiquette trop large cache ce qui est posé après elle. DrawToBitmap dessine dans l'ordre inverse : une capture faite ainsi ne montre pas ce défaut.
    public static class PageTest
    {
        static readonly MethodInfo state = typeof(Control).GetMethod("GetState", BindingFlags.Instance | BindingFlags.NonPublic);
        static bool Shown(Control c) { return (bool)state.Invoke(c, new object[] { 2 }); }      // visible dans sa page, même si la fenêtre n'est pas ouverte
        static string Name(Control c) { string t = (c.Text ?? "").Replace("\r", " ").Replace("\n", " ").Trim(); return c.GetType().Name + (t.Length > 0 ? " « " + (t.Length > 60 ? t.Substring(0, 60) + "…" : t) + " »" : (c.AccessibleName ?? "").Length > 0 ? " (" + c.AccessibleName + ")" : "") + " " + c.Left + "," + c.Top + " " + c.Width + "x" + c.Height; }
        // ce qui se voit d'un élément : son texte pour une étiquette ou une case, tout son cadre pour les autres
        static Rectangle Ink(Control c)
        {
            bool label = c is Label, box = c is CheckBox || c is RadioButton; if (!label && !box) return c.Bounds; if ((c.Text ?? "").Trim().Length == 0) return Rectangle.Empty; if (c.AutoSize) return c.Bounds;
            int glyph = box ? 17 : 0; Size s = TextRenderer.MeasureText(c.Text, c.Font, new Size(c.Width - glyph, int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl); ContentAlignment a = label ? ((Label)c).TextAlign : ContentAlignment.MiddleLeft; int al = (int)a, w = Math.Min(c.Width, s.Width + glyph);
            int x = (al & 0x444) != 0 ? c.Right - w : (al & 0x222) != 0 ? c.Left + (c.Width - w) / 2 : c.Left, y = (al & 0x700) != 0 ? c.Bottom - s.Height : (al & 0x70) != 0 ? c.Top + (c.Height - s.Height) / 2 : c.Top; return new Rectangle(x, y, w, s.Height);
        }
        static void Look(Control box, int right, int bottom, string where, List<string> bad)
        {
            Control[] all = new Control[box.Controls.Count]; box.Controls.CopyTo(all, 0);
            for (int j = 0; j < all.Length; j++)
            {
                Control b = all[j]; if (!Shown(b)) continue; if (bottom == 9999 && right < 9999 && b.Right > right) bad.Add(where + " : barre de défilement horizontale (" + b.Right + " pour " + right + ") : " + Name(b)); Rectangle k = Ink(b); if (k.IsEmpty) continue;
                if (k.Height > b.Height + 1) bad.Add(where + " : texte coupé (" + k.Height + " de haut pour " + b.Height + ") : " + Name(b)); Button u = b as Button; if (u != null && TextRenderer.MeasureText(u.Text, u.Font, new Size(u.Width - 8, int.MaxValue), TextFormatFlags.WordBreak).Height > u.Height - 4) bad.Add(where + " : texte coupé : " + Name(b));
                if (k.Right > right + 2 || k.Bottom > bottom + 2) bad.Add(where + " : sort de la page (" + right + "x" + bottom + ") : " + Name(b));
                for (int i = 0; i < j; i++) { if (!Shown(all[i])) continue; Rectangle x = Rectangle.Intersect(all[i].Bounds, k); if (x.Width > 2 && x.Height > 2) bad.Add(where + " : " + Name(all[i]) + "  CACHE " + x.Width + "x" + x.Height + " de  " + Name(b)); }
            }
            foreach (Control c in all) if (Shown(c) && c.Controls.Count > 0 && !(c is NumericUpDown)) { ScrollableControl sc = c as ScrollableControl; bool roll = sc != null && sc.AutoScroll; Look(c, roll ? 9999 : c.ClientSize.Width, roll ? 9999 : c.ClientSize.Height, where, bad); }
        }
        [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr h, IntPtr dc, uint f);
        sealed class Quiet : OptionsDlg { public Quiet(Rig r) : base(r, delegate { return 0; }) { StartPosition = FormStartPosition.Manual; Location = new Point(40, 40); } protected override bool ShowWithoutActivation { get { return true; } } }
        // images des pages telles que Windows les affiche (HRL_IMAGES=<dossier>) : la fenêtre s'ouvre quelques secondes sans prendre le clavier
        static void Shots(string dir, RadioDef d)
        {
            Rig r = new Rig(); r.Def = d; using (Quiet o = new Quiet(r))
            {
                o.Show(); for (int i = 0; i < o.TestNames.Count; i++) { o.TestPage(i); for (int n = 0; n < 6; n++) { Application.DoEvents(); System.Threading.Thread.Sleep(15); } using (Bitmap b = new Bitmap(o.Width, o.Height)) { using (Graphics g = Graphics.FromImage(b)) { IntPtr dc = g.GetHdc(); PrintWindow(o.Handle, dc, 2); g.ReleaseHdc(dc); } b.Save(System.IO.Path.Combine(dir, i.ToString("00") + ".png")); } if (o.TestNames[i] == Orders && VoiceCmd.Trouble == null) { Longest(true); i--; dir = System.IO.Path.Combine(dir, "long"); System.IO.Directory.CreateDirectory(dir); } }
                Longest(false);
            }
        }
        // page Ordres parlés avec ses plus longs messages : reconnaissance vocale absente de Windows (rien n'est ouvert)
        const string Orders = "Ordres parlés"; static void Longest(bool on) { Cfg.SetBool("voix.ordres", on); VoiceCmd.TestTrouble(on ? VoiceEngine.None("en") : null); }
        public static void Run(Action<bool, string> check, Action<string> info)
        {
            string img = Environment.GetEnvironmentVariable("HRL_IMAGES"), cut = Environment.GetEnvironmentVariable("HRL_TRANCHE");      // HRL_TRANCHE=1/3 : un poste sur trois, à partir du premier
            string only = Environment.GetEnvironmentVariable("HRL_POSTES"); List<string> keys = new List<string>(); if (only != null) keys.AddRange(only.Split(',')); else { HashSet<string> fam = new HashSet<string>(); foreach (RadioDef d in Radios.All()) if (d.Leg == null && fam.Add(Radios.Fam(d.Key))) keys.Add(d.Key); }
            if (cut != null) { string[] q = cut.Split('/'); int a = int.Parse(q[0]) - 1, m = int.Parse(q[1]); List<string> part = new List<string>(); for (int i = a; i < keys.Count; i += m) part.Add(keys[i]); keys = part; } if (img != null) Shots(img, Radios.ByKey(keys[0]));
            HashSet<string> seen = new HashSet<string>(); int pages = 0;
            foreach (string key in keys)
            {
                RadioDef d = Radios.ByKey(key); if (d == null) { check(false, "pages : pas de poste " + key); continue; } Rig r = new Rig(); r.Def = d;
                using (OptionsDlg o = new OptionsDlg(r, delegate { return 0; })) for (int i = 0; i < o.TestNames.Count; i++)
                {
                    if (o.TestNames[i] == Orders) { Longest(true); Panel q = o.TestShow(i); foreach (Control c in q.Controls) if (c is Label && c.Text.StartsWith("Gardez le bouton")) c.Text = "Écoute impossible : " + VoiceEngine.None("en") + "."; List<string> cutm = new List<string>(); Look(q, q.Width, q.Height, "Ordres parlés, message long", cutm); Longest(false); foreach (string b in cutm) if (seen.Add(b)) check(false, b + "  [" + key + "]"); }
                    Panel p = o.TestShow(i); pages++; List<string> bad = new List<string>(); bool roll = p.AutoScroll; Look(p, p.Width - (roll ? SystemInformation.VerticalScrollBarWidth : 0), roll ? 9999 : p.Height, o.TestNames[i], bad); foreach (string b in bad) if (seen.Add(b)) check(false, b + "  [" + key + "]");
                }
            }
            using (Font f = new Font("Segoe UI", 9f)) check(TextRenderer.MeasureText("Voix impossible : " + Voice.NoVoice, f, new Size(590, int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl).Height <= 30, "pages : Voix, message « aucune voix française » sur deux lignes au plus");
            check(pages > 20 && seen.Count == 0, "pages : " + seen.Count + " défaut(s) sur " + pages + " pages"); info("  (info) pages : " + pages + " pages, " + keys.Count + " poste(s)");
        }
    }
}
