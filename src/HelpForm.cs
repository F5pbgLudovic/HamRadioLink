using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Fenêtre d'aide (2.53). Avant, l'aide était un message de Windows : plus haut que l'écran, il cachait sa fin et ses boutons, sa croix était grisée, et Entrée ouvrait une page Internet.
    // Ici, dans tous les cas : barre de défilement toujours visible, croix, bouton Fermer, Échap ou Entrée ; la fenêtre tient dans l'écran, se redimensionne, et retrouve sa place (WinPlace).
    public class HelpForm : Form
    {
        readonly TextBox tb = new TextBox(); readonly Panel body = new Panel(), bar = new Panel(); readonly Button ok = new Button(), web; readonly int u;      // u : hauteur d'une ligne, l'unité des tailles (elle suit l'agrandissement de Windows)
        static readonly Dictionary<string, HelpForm> open = new Dictionary<string, HelpForm>();

        // name : sa place est mémorisée sous ce nom ; cols : largeur du texte, en hauteurs de ligne ; link et url : bouton qui ouvre une page Internet (facultatif) ; own : couleurs de la fenêtre principale, sinon celles du journal
        public HelpForm(string name, string title, string text, int cols, bool own, string link, string url)
        {
            Name = name; Text = title; AutoScaleMode = AutoScaleMode.None; Font = new Font("Segoe UI", 10f); u = Font.Height; FormBorderStyle = FormBorderStyle.Sizable; MinimizeBox = false; ShowIcon = false; ShowInTaskbar = false; StartPosition = FormStartPosition.CenterParent;
            if (own) { BackColor = T.Panel; ForeColor = T.Text; tb.BackColor = T.Bg; tb.ForeColor = T.Text; } else tb.BackColor = SystemColors.Window;
            tb.Multiline = true; tb.ReadOnly = true; tb.WordWrap = true; tb.ScrollBars = ScrollBars.Vertical; tb.BorderStyle = BorderStyle.None; tb.Dock = DockStyle.Fill; tb.TabIndex = 0; tb.AccessibleName = "texte de l'aide"; tb.Text = text.Replace("\r\n", "\n").Replace("\n", "\r\n"); tb.BackColorChanged += delegate { body.BackColor = tb.BackColor; };
            body.Dock = DockStyle.Fill; body.Padding = new Padding(u * 2 / 3, u / 2, 0, 0); body.BackColor = tb.BackColor; body.TabIndex = 0; body.Controls.Add(tb); bar.Dock = DockStyle.Bottom; bar.Height = u * 5 / 2; bar.TabIndex = 1;
            Push(ok, own ? "Fermer" : Journal.Tr.T("Fermer")); ok.TabIndex = 1; ok.Click += delegate { Close(); }; if (url != null) { web = new Button(); Push(web, link); web.TabIndex = 0; web.Click += delegate { try { System.Diagnostics.Process.Start(url); } catch { } }; }
            bar.Layout += delegate { int y = (bar.Height - ok.Height) / 2; ok.Location = new Point(bar.Width - ok.Width - u / 2, y); if (web != null) web.Location = new Point(u / 2, y); }; Controls.Add(body); Controls.Add(bar); AcceptButton = CancelButton = ok; ActiveControl = tb;
            int w = u * cols, h = TextRenderer.MeasureText(tb.Text, Font, new Size(w - body.Padding.Left - SystemInformation.VerticalScrollBarWidth - u / 2, 1 << 20), TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPrefix).Height;
            ClientSize = new Size(w, Math.Min(h + u * 3 / 2, u * 38) + bar.Height); MinimumSize = new Size(Math.Max(u * 18, ok.Width + (web != null ? web.Width : 0) + u * 3), u * 10); tb.Select(0, 0);
        }
        void Push(Button b, string t) { b.Text = t; b.Font = Font; b.FlatStyle = FlatStyle.System; b.Size = new Size(Math.Max(u * 6, TextRenderer.MeasureText(t, Font).Width + u * 2), u * 7 / 4); bar.Controls.Add(b); }
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, IntPtr l);
        protected override void OnLoad(EventArgs e) { base.OnLoad(e); SendMessage(tb.Handle, 0xD3, (IntPtr)2, (IntPtr)(u / 2 << 16)); }      // EM_SETMARGINS : le texte ne touche pas la barre de défilement
        // au milieu de la fenêtre qui l'ouvre, et jamais plus grande que l'écran
        internal static Func<Control, Rectangle> Area = delegate(Control c) { return Screen.FromControl(c).WorkingArea; };      // essais : un petit écran
        HelpForm At(Control o)
        {
            Rectangle s = Area(o), p = (o.TopLevelControl ?? o).Bounds; Size = new Size(Math.Min(Width, s.Width), Math.Min(Height, s.Height)); StartPosition = FormStartPosition.Manual;
            Location = new Point(Math.Max(s.Left, Math.Min(p.Left + (p.Width - Width) / 2, s.Right - Width)), Math.Max(s.Top, Math.Min(p.Top + (p.Height - Height) / 2, s.Bottom - Height))); return this;
        }

        // sans bloquer le programme ; une seule de chaque sorte : redemandée, elle revient devant ; un autre texte (l'aide d'un autre service en ligne) prend sa place
        public static HelpForm Open(Control o, HelpForm f)
        {
            HelpForm was; if (open.TryGetValue(f.Name, out was) && !was.IsDisposed) { if (was.tb.Text == f.tb.Text) { f.Dispose(); was.Activate(); return was; } was.Close(); }
            open[f.Name] = f.At(o); f.Show(o); return f;
        }
        // en vue config, où les clics servent à déplacer les éléments : la fenêtre bloque le programme, comme avant
        public static void Ask(Control o, HelpForm f) { using (f) f.At(o).ShowDialog(o); }
    }
}
