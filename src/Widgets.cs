using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.Windows.Forms;

namespace HamRadioLink
{
    public static class T
    {
        // échelle de la fenêtre (1 = taille de conception) et résolution de l'écran
        public static float Scale = 1f, Dpi = 96f;
        static readonly Dictionary<string, Font> fc = new Dictionary<string, Font>();
        public static Font Fn(string name, float pt) { return Fn(name, pt, FontStyle.Regular); }
        public static Font Fn(string name, float pt, FontStyle st)
        {
            string k = name + "|" + pt + "|" + (int)st + "|" + Scale.ToString("0.000"); Font f;
            lock (fc) { if (!fc.TryGetValue(k, out f)) { if (fc.Count > 300) fc.Clear(); f = new Font(name, Math.Max(4f, pt * Scale * 96f / Dpi), st); fc[k] = f; } }
            return f;
        }
        public static Color Bg = Color.FromArgb(12, 15, 21), Panel = Color.FromArgb(22, 27, 36), Panel2 = Color.FromArgb(30, 37, 49), Edge = Color.FromArgb(56, 68, 86);
        public static Color Text = Color.FromArgb(222, 230, 238), Dim = Color.FromArgb(128, 145, 163), Amber = Color.FromArgb(255, 178, 20), Cyan = Color.FromArgb(40, 205, 235);
        public static Color Red = Color.FromArgb(255, 66, 58), Green = Color.FromArgb(70, 224, 112), Blue = Color.FromArgb(70, 150, 255), Lock = Color.FromArgb(235, 30, 30), PttBg = Color.FromArgb(150, 64, 6), LockBtn = Color.FromArgb(225, 35, 35), Veil = Color.FromArgb(120, 18, 18), OnBg = Color.FromArgb(14, 36, 92), ConnOk = Color.FromArgb(28, 134, 50), ConnKo = Color.FromArgb(176, 34, 30), SVal = Color.FromArgb(255, 220, 40);
        public static Color? Hex(string s) { if (string.IsNullOrEmpty(s) || s.Length != 6) return null; int v; if (!int.TryParse(s, System.Globalization.NumberStyles.HexNumber, null, out v)) return null; return Color.FromArgb((v >> 16) & 255, (v >> 8) & 255, v & 255); }
        public static string ToHex(Color c) { return c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2"); }
        public static Color Acc(string n, Color def)
        {
            switch (n) { case "amber": return Amber; case "cyan": return Cyan; case "red": return Red; case "green": return Green; case "blue": return Blue; default: return def; }
        }
        public static GraphicsPath Round(RectangleF r, float rad)
        {
            GraphicsPath p = new GraphicsPath(); float d = Math.Max(1f, rad * 2); if (d > r.Width) d = r.Width; if (d > r.Height) d = r.Height;
            p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure(); return p;
        }
        public static StringFormat Center() { StringFormat sf = new StringFormat(); sf.Alignment = StringAlignment.Center; sf.LineAlignment = StringAlignment.Center; sf.Trimming = StringTrimming.EllipsisCharacter; sf.FormatFlags = StringFormatFlags.NoWrap; return sf; }
    }

    // ------------------------------------------------------------------ base des éléments de la face avant
    // En « vue config », tous se déplacent à la souris (coin bas-droit = taille) et le clic droit ouvre l'éditeur de commande CAT.
    public abstract class HW : Control
    {
        public static bool Edit; public static int HeaderH = 118, Shift = 42; public static int WheelPct = 1, VeilPct = 67;      // VeilPct : opacité (10 à 100 %) du voile posé sur un organe verrouillé
        public static int VeilAlpha { get { return (int)Math.Round(Math.Max(10, Math.Min(100, VeilPct)) * 2.55); } }
        // verrou (clic droit sur un bouton ou un potentiomètre ; Ctrl + clic droit pour un choix) : bloque l'action, mémorisé par poste
        bool locked; public bool Locked { get { return locked; } set { if (locked != value) { locked = value; Invalidate(); } } }
        // FT-991A DF5DP : sur CTCSS ENC, FREQ CTCSS et CODE DCS, le clic droit ouvre la liste de toutes les valeurs au lieu de verrouiller
        bool DropOnRight { get { return Def.K == Kind.Choice && Rig != null && Rig.Def != null && ((Rig.Def.Fk == "ft991a-df5dp" && (Def.Id == "ctcss" || Def.Id == "ctone" || Def.Id == "dcsc")) || (Radios.Fam(Rig.Def.Key) == "ftx1" && Def.Id == "md1")); } }   // FTX-1 : MODE SUB, clic droit = liste déroulante des modes
        protected bool StepLike { get { return Def.K == Kind.Choice && (Def.Id == "step" || Def.Id == "scopem"); } }   // bouton PAS : clic gauche = valeur suivante, clic droit = précédente, Ctrl + clic droit = verrou
        protected bool LeftDrop { get { return Def.K == Kind.Choice && Def.Id == "md1" && Rig != null && Rig.Def != null && Rig.Def.Fk == "ftdx10"; } }   // mode du second VFO : clic gauche = liste déroulante
        internal bool CtrlLocks { get { return StepLike || DropOnRight; } }      // clic droit = liste ou valeur précédente ; Ctrl + clic droit = verrou
        internal bool Lockable { get { return Def.K == Kind.Toggle || Def.K == Kind.Action || Def.K == Kind.Knob || Def.K == Kind.Choice || Def.K == Kind.Chain || Def.K == Kind.Dsp || Def.K == Kind.Freq || Def.K == Kind.Dial; } }
        // essais automatiques : simulent un clic ou une molette sur l'élément (Ctrl simulé par CtrlOverride)
        public static bool CtrlOverride, NoSave;
        // Ctrl enfoncé (pendant les essais automatiques, seul CtrlOverride compte : le clavier réel de l'utilisateur ne doit pas fausser un essai)
        static bool CtrlHeld { get { return NoSave ? CtrlOverride : (CtrlOverride || (Control.ModifierKeys & Keys.Control) != 0); } }
        public void SimClick(MouseButtons b) { MouseEventArgs e = new MouseEventArgs(b, 1, 4, 4, 0); OnMouseDown(e); OnMouseUp(e); }
        public void SimWheel(int d) { OnMouseWheel(new MouseEventArgs(MouseButtons.None, 0, 4, 4, d)); }
        public string LockKey { get { return "lock." + (Rig != null && Rig.Def != null ? Rig.Def.Key : "") + "." + Def.Id; } }
        public Ctl Def; public Rig Rig; public float Scale = 1f;      // Scale : pixels par unité de conception (chaque poste affiché a la sienne)
        public event Action<HW> RequestEdit, Changed, Touched;
        // verrous : un organe entier, ou une case d'une rangée (HRow) ; nombre de verrous posés
        public virtual int LockCount { get { return locked ? 1 : 0; } }
        public virtual void LoadLock() { Locked = Cfg.GetBool(LockKey, false); }
        public virtual void UnlockAll() { if (locked) { Locked = false; Cfg.SetBool(LockKey, false); } }
        public void SimClickAt(MouseButtons b, Point p) { MouseEventArgs e = new MouseEventArgs(b, 1, p.X, p.Y, 0); OnMouseDown(e); OnMouseUp(e); }
        public static readonly int[] PttTimeouts = { 0, 30, 60, 120, 180, 300, 600, 900, 1200, 1500, 1800 };
        public static string TimeoutLabel(int sec) { return sec == 0 ? "Désactivé" : (sec < 60 ? sec + " s" : (sec / 60) + " min"); }
        void F9ValueMenu(Point p, bool bias)
        {
            ContextMenuStrip mn = new ContextMenuStrip(); mn.BackColor = T.Panel2; mn.ForeColor = T.Text;
            ToolStripMenuItem t = new ToolStripMenuItem(bias ? "Niveau BIAS de la classe A (menu 169 : 1 = classe AB, 100 = classe A pleine)" : "Écart du Quick Split (menu 037, en kHz)"); t.Enabled = false; mn.Items.Add(t); mn.Items.Add(new ToolStripSeparator());
            if (bias) foreach (int v in new[] { 1, 10, 25, 50, 75, 100 }) { int v2 = v; ToolStripMenuItem it = new ToolStripMenuItem(v.ToString()); it.Click += delegate { Rig.Raw("CA1" + v2.ToString("000") + ";"); CatLog.Event(Rig.Def.Key, "BIAS classe A : " + v2); }; mn.Items.Add(it); }
            else for (int v = -20; v <= 20; v++) { int v2 = v; ToolStripMenuItem it = new ToolStripMenuItem((v > 0 ? "+" : "") + v + " kHz"); it.Click += delegate { Rig.Raw("EX037" + (v2 < 0 ? "-" : "+") + Math.Abs(v2).ToString("00") + ";"); CatLog.Event(Rig.Def.Key, "Quick Split : " + v2 + " kHz"); }; mn.Items.Add(it); }
            RemoteSrv.Popup(mn, this, p);
        }
        public static readonly string[] CtcssTones = { "67.0", "69.3", "71.9", "74.4", "77.0", "79.7", "82.5", "85.4", "88.5", "91.5", "94.8", "97.4", "100.0", "103.5", "107.2", "110.9", "114.8", "118.8", "123.0", "127.3", "131.8", "136.5", "141.3", "146.2", "151.4", "156.7", "159.8", "162.2", "165.5", "167.9", "171.3", "173.8", "177.3", "179.9", "183.5", "186.2", "189.9", "192.8", "196.6", "199.5", "203.5", "206.5", "210.7", "218.1", "225.7", "229.1", "233.6", "241.8", "250.3", "254.1" };
        // clic droit sur CTCSS (FTdx5000) : les 50 tonalités normalisées (CN P1 P2P2, tableau du manuel CAT) en menu déroulant, 4 colonnes
        void CtcssMenu(Point p)
        {
            Ctl cn = Rig.Def.Find("cn"); if (cn == null) return; string cur = Rig.Get("cn"); int cv; if (cur == null || !int.TryParse(cur, out cv)) cv = -1;
            ContextMenuStrip mn = new ContextMenuStrip(); mn.BackColor = T.Panel2; mn.ForeColor = T.Text;
            ToolStripMenuItem t = new ToolStripMenuItem("Tonalité CTCSS (récepteur main)"); t.Enabled = false; mn.Items.Add(t); mn.Items.Add(new ToolStripSeparator());
            for (int g = 0; g < 5; g++)
            {   // 5 sous-menus de 10 tonalités
                ToolStripMenuItem sub = new ToolStripMenuItem(CtcssTones[g * 10] + " à " + CtcssTones[g * 10 + 9] + " Hz"); sub.BackColor = T.Panel2; sub.ForeColor = T.Text; sub.Checked = cv >= g * 10 && cv < g * 10 + 10;
                for (int i = g * 10; i < g * 10 + 10; i++) { int i2 = i; ToolStripMenuItem it = new ToolStripMenuItem(CtcssTones[i] + " Hz"); it.Checked = i == cv; it.Click += delegate { Rig.Set(cn, i2.ToString()); }; sub.DropDownItems.Add(it); }
                mn.Items.Add(sub);
            }
            RemoteSrv.Popup(mn, this, p);
        }
        // clic droit sur DÉCALAGE FM (FTdx5000) : valeur du décalage relais en kHz, menu 081 (28 MHz) ou 082 (50 MHz) selon la fréquence du VFO-A (4 chiffres, kHz)
        void RptMenu(Point p)
        {
            long hz; string fa = Rig.Get("fa"); if (fa == null || !long.TryParse(fa.Trim(), out hz)) hz = 0; bool m50 = hz >= 40000000L; string mnu = m50 ? "082" : "081";
            ContextMenuStrip mn = new ContextMenuStrip(); mn.BackColor = T.Panel2; mn.ForeColor = T.Text;
            ToolStripMenuItem t = new ToolStripMenuItem("Décalage relais " + (m50 ? "50 MHz" : "28 MHz") + " (menu " + mnu + ", en kHz)"); t.Enabled = false; mn.Items.Add(t); mn.Items.Add(new ToolStripSeparator());
            int[] vals = m50 ? new[] { 0, 500, 600, 700, 800, 900, 1000, 1200, 1500, 1700, 2000, 2500, 3000, 3500, 4000 } : new[] { 0, 100, 200, 300, 400, 500, 600, 700, 800, 900, 1000 };
            int cur = -1; { string rs = Rig.Get("rpt" + mnu); int ri; if (rs != null && int.TryParse(rs, out ri)) cur = ri; }
            foreach (int v in vals) { int v2 = v; ToolStripMenuItem it = new ToolStripMenuItem(v == 0 ? "0 kHz" : v + " kHz" + (!m50 && v == 100 ? "  (usuel)" : "")); it.Checked = cur == v; it.Click += delegate { Ctl rq = Rig.Def.Find("rpt" + mnu); if (rq != null) Rig.Set(rq, v2.ToString()); else Rig.Raw("EX" + mnu + v2.ToString("0000") + ";"); CatLog.Event(Rig.Def.Key, "décalage relais " + (m50 ? "50" : "28") + " MHz : " + v2 + " kHz"); }; mn.Items.Add(it); }
            RemoteSrv.Popup(mn, this, p);
        }
        void DimMenu(Point p)
        {
            ContextMenuStrip mn = new ContextMenuStrip(); mn.BackColor = T.Panel2; mn.ForeColor = T.Text;
            foreach (string id in new[] { "dimmtr", "dimvfd", "dimole", "dimelcd" })
            {
                Ctl c = Rig.Def.Find(id); if (c == null) continue; string cur = Rig.Get(id); ToolStripMenuItem sub = new ToolStripMenuItem(c.Label + (cur != null ? "  (" + cur.TrimStart('0').PadLeft(1, '0') + ")" : "")); sub.BackColor = T.Panel2; sub.ForeColor = T.Text;
                for (int v = 0; v <= 15; v++) { int v2 = v; ToolStripMenuItem it = new ToolStripMenuItem(v.ToString()); it.Checked = cur != null && cur.TrimStart('0').PadLeft(1, '0') == v.ToString(); it.Click += delegate { Rig.Set(c, v2.ToString()); }; sub.DropDownItems.Add(it); }
                mn.Items.Add(sub);
            }
            RemoteSrv.Popup(mn, this, p);
        }
        void TCallMenu(Point p)
        {
            ContextMenuStrip mn = new ContextMenuStrip(); mn.BackColor = T.Panel2; mn.ForeColor = T.Text;
            ToolStripMenuItem t = new ToolStripMenuItem("T-CALL : tonalité de 1750 Hz par la carte son d'émission"); t.Enabled = false; mn.Items.Add(t); mn.Items.Add(new ToolStripSeparator());
            ToolStripMenuItem pt = new ToolStripMenuItem("Émission : PTT par CAT"), vx = new ToolStripMenuItem("Émission : VOX du poste (tonalité seule)"); pt.Checked = !TCall.Vox; vx.Checked = TCall.Vox;
            pt.Click += delegate { TCall.SetVox(false); }; vx.Click += delegate { TCall.SetVox(true); }; mn.Items.Add(pt); mn.Items.Add(vx); mn.Items.Add(new ToolStripSeparator());
            foreach (int ms in new[] { 500, 1000, 1500, 2000, 3000 })
            {
                int m2 = ms; ToolStripMenuItem it = new ToolStripMenuItem("Durée : " + (ms / 1000.0).ToString("0.0") + " s"); it.Checked = TCall.Ms == ms; it.Click += delegate { TCall.SetMs(m2); }; mn.Items.Add(it);
            }
            mn.Items.Add(new ToolStripSeparator());
            foreach (int lv in new[] { 5, 10, 15, 25, 40, 60 })
            {
                int l2 = lv; ToolStripMenuItem it = new ToolStripMenuItem("Niveau : " + lv + " %"); it.Checked = TCall.Level == lv; it.Click += delegate { TCall.SetLevel(l2); }; mn.Items.Add(it);
            }
            MicRoute.AddItems(mn);
            RemoteSrv.Popup(mn, this, p);
        }
        void PttMenu(Point p)
        {
            ContextMenuStrip mn = new ContextMenuStrip(); mn.BackColor = T.Panel2; mn.ForeColor = T.Text;
            ToolStripMenuItem t = new ToolStripMenuItem("Délai de sécurité TX (touche PTT, jusqu'à 30 min)"); t.Enabled = false; mn.Items.Add(t); mn.Items.Add(new ToolStripSeparator());
            int cur = Rig.PttLimit; string rk = Rig.Def.Key;
            foreach (int sec in PttTimeouts)
            {
                int s2 = sec; ToolStripMenuItem it = new ToolStripMenuItem(TimeoutLabel(sec)); it.Checked = cur == sec;
                it.Click += delegate { Cfg.SetInt("ptt.timeout." + rk, s2); Cfg.Save(); CatLog.Event(rk, "délai de sécurité TX : " + TimeoutLabel(s2)); Invalidate(); };
                mn.Items.Add(it);
            }
            MicRoute.AddItems(mn);
            mn.Items.Add(new ToolStripSeparator()); ToolStripMenuItem lk = new ToolStripMenuItem(locked ? "Déverrouiller la touche" : "Verrouiller la touche");
            lk.Click += delegate { Locked = !locked; Cfg.SetBool(LockKey, locked); Cfg.Save(); }; mn.Items.Add(lk);
            RemoteSrv.Popup(mn, this, p);
        }
        // FTdx10 : source audio du VOX (menu EX030405 « VOX SELECT » : 0 = micro, 1 = data)
        // menu du poste qui choisit la source audio du VOX (0 micro, 1 data) : FT-2000 148, FTdx10 03-04-05, FT-991A 142 (manuel CAT), FTdx5000 174, FTdx3000 180
        public static string VoxEx(string key) { switch (Radios.Fam(key)) { case "ft2000": return "EX148"; case "ftdx10": return "EX030405"; case "ft991a": case "ft991a-df5dp": return "EX142"; case "ftx1": return "EX030510"; case "ftdx5000": case "ftdx5000-f9pk": return "EX175"; case "ftdx3000": return "EX180"; } return null; }
        void VoxMenu(Point p)
        {
            ContextMenuStrip mn = new ContextMenuStrip(); mn.BackColor = T.Panel2; mn.ForeColor = T.Text;
            ToolStripMenuItem t = new ToolStripMenuItem("Source audio du VOX"); t.Enabled = false; mn.Items.Add(t); mn.Items.Add(new ToolStripSeparator());
            ToolStripMenuItem mic = new ToolStripMenuItem("VOX micro (MIC)"), dat = new ToolStripMenuItem("VOX data (DATA)"); mn.Items.Add(mic); mn.Items.Add(dat);
            string ex = VoxEx(Rig.Def.Key);
            Rig rg = Rig; Action<int> send = delegate(int v) { if (rg.Loading) return; rg.Raw(ex + v + ";"); rg.VoxSrc = v.ToString(); Invalidate(); CatLog.Event(rg.Def.Key, "VOX : source " + (v == 0 ? "micro" : "data")); };
            mic.Click += delegate { send(0); }; dat.Click += delegate { send(1); };
            mn.Items.Add(new ToolStripSeparator()); ToolStripMenuItem lk = new ToolStripMenuItem(locked ? "Déverrouiller la touche (Ctrl + clic droit)" : "Verrouiller la touche (Ctrl + clic droit)");
            lk.Click += delegate { Locked = !locked; Cfg.SetBool(LockKey, locked); Cfg.Save(); }; mn.Items.Add(lk);
            new System.Threading.Thread(delegate()
            {   // état actuel lu sur le poste, la coche apparaît dès la réponse
                string a = null; for (int i = 0; i < 2 && a == null; i++) a = rg.AskPrefix(ex + ";", ex, 700);
                int v; if (a != null && int.TryParse(a.Substring(a.IndexOf(ex) + ex.Length).TrimEnd(';'), out v))
                    try { BeginInvoke(new Action(delegate { mic.Checked = v == 0; dat.Checked = v == 1; })); } catch { }
            }) { IsBackground = true }.Start();
            RemoteSrv.Popup(mn, this, p);
        }
        void AfMenu(Point p)
        {
            ContextMenuStrip mn = new ContextMenuStrip(); mn.BackColor = T.Panel2; mn.ForeColor = T.Text;
            RxAudio.AddItems(mn, Rig);
            mn.Items.Add(new ToolStripSeparator()); ToolStripMenuItem lk = new ToolStripMenuItem(locked ? "Déverrouiller le bouton" : "Verrouiller le bouton");
            lk.Click += delegate { Locked = !locked; Cfg.SetBool(LockKey, locked); Cfg.Save(); }; mn.Items.Add(lk);
            RemoteSrv.Popup(mn, this, p);
        }
        protected internal float UseScale() { float o = T.Scale; T.Scale = Scale; return o; }
        int mode, edge; Point p0; Rectangle r0; const int Grid = 4;      // mode 1 = déplacer, 3 = redimensionner (edge : 1 gauche, 2 haut, 4 droite, 8 bas)
        bool KeepRatio { get { return Def.K == Kind.Meter || Def.K == Kind.Gauge; } }      // un vu-mètre garde ses proportions quand on change sa taille
        int EdgeAt(Point p) { int b = (int)Math.Round(7 * (Scale > 0 ? Scale : 1f)); b = Math.Max(5, b); int m = 0; if (p.X <= b) m |= 1; if (p.X >= base.Width - b) m |= 4; if (p.Y <= b) m |= 2; if (p.Y >= base.Height - b) m |= 8; if (p.X > base.Width - 14 && p.Y > base.Height - 14) m = 12; return m; }
        static Cursor EdgeCursor(int m) { switch (m) { case 1: case 4: return Cursors.SizeWE; case 2: case 8: return Cursors.SizeNS; case 5: case 10: return Cursors.SizeNESW; case 3: case 12: return m == 3 ? Cursors.SizeNWSE : Cursors.SizeNWSE; case 6: case 9: return Cursors.SizeNESW; default: return Cursors.SizeAll; } }
        // pivotement (Def.Rot, vue config) : le dessin et la souris travaillent dans le repère « logique » (largeur et hauteur échangées pour 90° / 270°) ; Width / Height / ClientRectangle y renvoient donc la taille logique
        int RotN { get { return Def != null ? Def.Rot & 3 : 0; } }
        public new int Width { get { return (RotN & 1) != 0 ? base.Height : base.Width; } set { if ((RotN & 1) != 0) base.Height = value; else base.Width = value; } }
        public new int Height { get { return (RotN & 1) != 0 ? base.Width : base.Height; } set { if ((RotN & 1) != 0) base.Width = value; else base.Height = value; } }
        public new Rectangle ClientRectangle { get { return new Rectangle(0, 0, Width, Height); } }
        Point Unrot(Point p) { int dw = base.Width, dh = base.Height; switch (RotN) { case 1: return new Point(p.Y, dw - p.X); case 2: return new Point(dw - p.X, dh - p.Y); case 3: return new Point(dh - p.Y, p.X); } return p; }
        MouseEventArgs Unrot(MouseEventArgs e) { if (RotN == 0 || Edit) return e; Point q = Unrot(e.Location); return new MouseEventArgs(e.Button, e.Clicks, q.X, q.Y, e.Delta); }
        protected HW() { SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true); }
        public abstract void Sync();
        protected abstract void Draw(Graphics g);
        protected virtual void Down(MouseEventArgs e) { }
        protected virtual void Moving(MouseEventArgs e) { }
        protected virtual void Up(MouseEventArgs e) { }
        protected virtual void Wheel(MouseEventArgs e) { }
        protected virtual void DblClick(MouseEventArgs e) { }
        protected virtual void Leaving() { }
        protected bool Ready { get { return Rig != null; } }
        // une touche placee par un maitre (HRow) : le maitre calcule sa position exacte dans sa grille
        bool PlacedByMaster() { if (Def.TailOf == null || Parent == null) return false; foreach (Control c in Parent.Controls) { HRow m = c as HRow; if (m != null && m.Def.TailOf == null && (m.Def.Tail == Def.Id || m.Def.Tail2 == Def.Id)) { m.PlaceTails(); return true; } } return false; }
        protected virtual void AfterBounds() { }
        public void ApplyBounds() { if (PlacedByMaster()) return; float s = Scale > 0 ? Scale : T.Scale, sy = ScaleY > 0 ? ScaleY : s; Bounds = new Rectangle((int)Math.Round(Def.X * s), (int)Math.Round((Def.Y - HeaderH) * sy), Math.Max(4, (int)Math.Round(Def.W * s)), Math.Max(4, (int)Math.Round(Def.H * sy))); AfterBounds(); }
        public float ScaleY;   // échelle verticale de la face quand la fenêtre est plus haute que les proportions (0 = même échelle qu'en largeur)

        // essais seulement : instantané de la dernière peinture réelle, comparé à un rendu neuf pour repérer une touche restée figée (PaintTest)
        public static bool Record; public Bitmap Painted;
        void SnapPainted() { if (Width < 2 || Height < 2) return; Record = false; try { Bitmap b = Render(); if (Painted != null) Painted.Dispose(); Painted = b; } finally { Record = true; } }
        public Bitmap Render() { Bitmap b = new Bitmap(Width, Height); using (Graphics g = Graphics.FromImage(b)) { float o = UseScale(); try { PaintInner(new PaintEventArgs(g, new Rectangle(0, 0, Width, Height))); } finally { T.Scale = o; } } return b; }
        protected override void OnPaint(PaintEventArgs e) { float o = UseScale(); try { PaintInner(e); } finally { T.Scale = o; } if (Record) SnapPainted(); }
        void PaintInner(PaintEventArgs e)
        {
            Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            if (RotN != 0)
            {
                int dw = base.Width, dh = base.Height; GraphicsState gs = g.Save(); g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                switch (RotN) { case 1: g.TranslateTransform(dw, 0); g.RotateTransform(90); break; case 2: g.TranslateTransform(dw, dh); g.RotateTransform(180); break; default: g.TranslateTransform(0, dh); g.RotateTransform(270); break; }
                Draw(g); g.Restore(gs);
            }
            else Draw(g);                        if (locked && !Edit && Lockable) using (GraphicsPath lp = T.Round(new RectangleF(0.5f, 0.5f, base.Width - 2, base.Height - 2), 5 * T.Scale))
            {
                using (Brush gb = new SolidBrush(Color.FromArgb(VeilAlpha, T.Veil))) g.FillPath(gb, lp);      // voile de couleur (rouge foncé par défaut) : élément désactivé
                using (Pen pen = new Pen(T.Lock, 2f)) g.DrawPath(pen, lp);
            }
            if (Edit)
            {
                using (Pen p = new Pen(Color.FromArgb(220, 255, 200, 40), 1.5f)) { p.DashStyle = DashStyle.Dash; g.DrawRectangle(p, 1, 1, base.Width - 3, base.Height - 3); }
                using (Brush b = new SolidBrush(Color.FromArgb(230, 255, 200, 40))) g.FillRectangle(b, base.Width - 10, base.Height - 10, 9, 9);
                if (Def.HasCat && Def.Dirty) using (Brush b = new SolidBrush(Color.FromArgb(230, 70, 224, 112))) g.FillEllipse(b, 3, 3, 8, 8);
                if (AlignSet != null && AlignSet.Contains(Def)) using (Pen p = new Pen(Color.FromArgb(240, 60, 220, 255), 2.5f)) g.DrawRectangle(p, 2, 2, base.Width - 5, base.Height - 5);
                if (Selected != null && Selected == Def) using (Pen p = new Pen(Color.FromArgb(255, 255, 255, 255), 2f)) g.DrawRectangle(p, 3, 3, base.Width - 7, base.Height - 7);      // élément sélectionné (touche Suppr pour le supprimer)
                // placement d'un nouvel élément : la section qui l'accueillera est entourée en cyan, l'élément en cours de pose en vert
                if (PlaceFrame != null && PlaceFrame == Def) using (Pen p = new Pen(Color.FromArgb(240, 60, 220, 255), 3f)) g.DrawRectangle(p, 2, 2, base.Width - 5, base.Height - 5);
                if (PlaceNew != null && PlaceNew == Def) using (Pen p = new Pen(Color.FromArgb(255, 70, 224, 112), 3f)) g.DrawRectangle(p, 1, 1, base.Width - 3, base.Height - 3);
            }
        }
        public static Ctl PlaceFrame, PlaceNew, Selected; public static HashSet<Ctl> AlignSet; public static Action SelectedChanged;      // vue config, pose d'un élément ajouté (voir MainForm.StartPlace)
        public static int SnapV(int v) { return Snap(v); }
        public Func<HW, Point, bool> RowDown; bool fdOn; public Action<HW> FrameStart; public Action<HW, int, int> FrameDelta;      // une zone déplacée emporte ce qu'elle contient (Alt = la zone seule)      // vue config : clic sur une rangée de cases (voir MainForm.RowTouched)
        public void StartDrag() { mode = 1; p0 = Control.MousePosition; r0 = new Rectangle(Def.X, Def.Y, Def.W, Def.H); Capture = true; BringToFront(); }
        protected sealed override void OnMouseDown(MouseEventArgs e) { float o = UseScale(); try { DownInner(Unrot(e)); } finally { T.Scale = o; } }
        void DownInner(MouseEventArgs e)
        {
            if (Touched != null) Touched(this);
            if (Edit)
            {
                if (e.Button != MouseButtons.None && Selected != Def) { Selected = Def; if (Parent != null) foreach (Control sib in Parent.Controls) sib.Invalidate(); if (SelectedChanged != null) SelectedChanged(); } if (e.Button == MouseButtons.Left && RowDown != null && this is HRow && EdgeAt(e.Location) == 0 && RowDown(this, e.Location)) return;      // une rangée de cases s'éclate d'elle-même : la case touchée devient un élément à part
            if (e.Button == MouseButtons.Left) { edge = EdgeAt(e.Location); mode = edge != 0 ? 3 : 1; p0 = Control.MousePosition; r0 = new Rectangle(Def.X, Def.Y, Def.W, Def.H); Capture = true; fdOn = mode == 1 && Def.K == Kind.Frame && FrameStart != null && (Control.ModifierKeys & Keys.Alt) == 0; if (fdOn) FrameStart(this); if (Def.K == Kind.Frame) SendToBack(); else BringToFront(); }
                return;
            }
            if (locked && Lockable) return; if (e.Button == MouseButtons.Left) held = true;
            Down(e); base.OnMouseDown(e);
        }
        bool held;      // bouton gauche appuyé sur cet élément et pas encore relâché
        // relâché hors de l'élément : un défilement ou un réglage en cours s'arrête, aucune commande n'est déclenchée
        void LetGo() { held = false; Up(new MouseEventArgs(MouseButtons.None, 0, -5000, -5000, 0)); }
        // souris prise par une autre fenêtre pendant l'appui (Alt + Tab, fenêtre qui s'ouvre) : le relâchement n'arrivera jamais ici
        protected sealed override void OnMouseCaptureChanged(EventArgs e) { base.OnMouseCaptureChanged(e); if (!held || Edit || Capture) return; float o = UseScale(); try { LetGo(); } finally { T.Scale = o; } }
        protected sealed override void OnMouseMove(MouseEventArgs e) { float o = UseScale(); try { MoveInner(Unrot(e)); } finally { T.Scale = o; } }
        void MoveInner(MouseEventArgs e)
        {
            if (Edit)
            {
                if (mode != 0)
                {
                    Point cur = Control.MousePosition; float s = T.Scale; int dx = (int)Math.Round((cur.X - p0.X) / s), dy = (int)Math.Round((cur.Y - p0.Y) / s);
                    if (mode == 1) { Def.X = Snap(Math.Max(0, Math.Min(1860 - Def.W, r0.X + dx))); Def.Y = Snap(Math.Max(HeaderH, Math.Min(980 - Def.H, r0.Y + dy))); }
                    else Resize(dx, dy);
                    if (mode == 1 && fdOn && FrameDelta != null) FrameDelta(this, Def.X - r0.X, Def.Y - r0.Y);
                    ApplyBounds();
                }
                else Cursor = EdgeCursor(EdgeAt(e.Location));
                return;
            }
            Moving(e); base.OnMouseMove(e);
        }
        // redimensionnement par un bord ou un coin ; un vu-mètre garde ses proportions (le côté opposé reste fixe)
        void Resize(int dx, int dy)
        {
            int x = r0.X, y = r0.Y, w = r0.Width, h = r0.Height;
            if ((edge & 1) != 0) { int nx = Snap(Math.Max(0, Math.Min(r0.Right - 24, r0.X + dx))); w = r0.Right - nx; x = nx; }
            if ((edge & 4) != 0) w = Math.Max(24, Snap(Math.Min(1860 - r0.X, r0.Width + dx)));
            if ((edge & 2) != 0) { int ny = Snap(Math.Max(HeaderH, Math.Min(r0.Bottom - 16, r0.Y + dy))); h = r0.Bottom - ny; y = ny; }
            if ((edge & 8) != 0) h = Math.Max(16, Snap(Math.Min(980 - r0.Y, r0.Height + dy)));
            if (KeepRatio && r0.Height > 0)
            {
                double ratio = r0.Width / (double)r0.Height; bool horiz = (edge & 5) != 0, vert = (edge & 10) != 0;
                if (horiz && (!vert || Math.Abs(w - r0.Width) / (double)r0.Width >= Math.Abs(h - r0.Height) / (double)r0.Height)) h = Math.Max(16, (int)Math.Round(w / ratio)); else w = Math.Max(24, (int)Math.Round(h * ratio));
                if (x + w > 1860) { w = 1860 - x; h = Math.Max(16, (int)Math.Round(w / ratio)); }
                if (y + h > 980) { h = 980 - y; w = Math.Max(24, (int)Math.Round(h * ratio)); }
                if ((edge & 1) != 0) x = r0.Right - w;      // le côté opposé reste en place
                if ((edge & 2) != 0) y = r0.Bottom - h;
                else if ((edge & 10) == 0) y = r0.Y + (r0.Height - h) / 2;      // seul un côté vertical est tiré : le vu-mètre reste centré en hauteur
                if ((edge & 5) == 0 && (edge & 10) != 0) x = r0.X + (r0.Width - w) / 2;
            }
            Def.X = x; Def.Y = Math.Max(HeaderH, y); Def.W = w; Def.H = h;
        }
        static int Snap(int v) { return (int)Math.Round(v / (double)Grid) * Grid; }
        protected sealed override void OnMouseUp(MouseEventArgs e) { float o = UseScale(); try { UpInner(Unrot(e)); } finally { T.Scale = o; } }
        void UpInner(MouseEventArgs e)
        {
            if (Edit)
            {
                if (mode != 0) { mode = 0; Capture = false; if (Changed != null) Changed(this); }
                else if (e.Button == MouseButtons.Right && RequestEdit != null) RequestEdit(this);
                return;
            }
            if (e.Button == MouseButtons.Right && held && (Control.MouseButtons & MouseButtons.Left) != 0) { LetGo(); return; }      // clic droit pendant que le bouton gauche est tenu : ni verrou ni menu, l'élément est seulement relâché (la fréquence défilait sans fin)
            bool was = held; if (e.Button == MouseButtons.Left) held = false;
            if (e.Button == MouseButtons.Right && !NoSave && !CtrlHeld && RightMenu(e.Location)) return;      // Ctrl + clic droit : verrou
            HRow hr = this as HRow; if (hr != null && e.Button == MouseButtons.Right && Rig != null) { hr.ToggleCell(e.Location); return; }      // rangée : le clic droit ne verrouille que la case touchée
            if (Lockable && e.Button == MouseButtons.Right && !(Def.K == Kind.Choice && !(this is HRow) && (StepLike ? !CtrlHeld : (DropOnRight ? !CtrlHeld : CtrlHeld))) && Rig != null) { Locked = !locked; Cfg.SetBool(LockKey, locked); if (!NoSave) Cfg.Save(); return; }
            if (locked && Lockable && !(DropOnRight && e.Button == MouseButtons.Right && !CtrlHeld)) { if (was) LetGo(); return; }
            Up(e); base.OnMouseUp(e);
        }
        // fenêtre ou menu du clic droit, ouvert aussi par la touche Menu du clavier (voix) ; faux : cet organe n'en a pas, le clic droit le verrouille
        bool RightMenu(Point p)
        {
            HBtn b = this as HBtn; if (b != null && b.BeaconBtn) { b.BeaconAsk(); return true; } if (b != null && b.MemBtn) { b.MemNoteAsk(); return true; }      // touches mémoire KY / VOIX : description courte (10 caractères) en petit sous le nom
            if (Rig == null || Rig.Def == null) return false; string id = Def.Id, fk = Rig.Def.Fk; bool f9 = fk == "ftdx5000-f9pk", on = Def.K == Kind.Toggle;
            if (id == "af") AfMenu(p);
            else if ((id == "meq" || (id == "proc" && fk == "ft2000")) && MicEqForm.Supports(Rig.Def.Key)) MicEqForm.Open(Rig, FindForm());      // fenêtre de l'égaliseur paramétrique
            else if ((id == "nb" || id == "dnr") && fk == "ftdx10") RxFxForm.Open(Rig, FindForm(), id);      // fenêtre de réglage détaillé
            else if (f9 && id == "os") RptMenu(p);      // valeur du décalage
            else if (f9 && id == "ctcss") CtcssMenu(p);      // tonalités CTCSS normalisées
            else if (f9 && id == "dim") DimMenu(p);      // luminosité 0 à 15 (menus 008 à 011)
            else if (f9 && (id == "classa" || id == "split")) F9ValueMenu(p, id == "classa");      // niveau BIAS de la classe A (menu 169), écart du Quick Split (menu 037)
            else if (id == "tcall") TCallMenu(p);      // PTT ou VOX, durée, niveau
            else if (on && (id == "ptt" || id == "mox")) PttMenu(p);      // délai de sécurité
            else if (b != null && on && id == "notch" && fk == "ftdx10") b.NotchAsync(true);      // largeur du notch large / étroit
            else if (on && id == "vox" && VoxEx(Rig.Def.Key) != null) VoxMenu(p);      // VOX micro / VOX data
            else return false; return true;
        }
        internal static string LockSaid(bool on) { return on ? "verrouillage, marche" : "verrouillage, arrêt"; }
        // touche Menu du clavier, posée au milieu : la même chose que le clic droit (it : case choisie d'une rangée) ; vide = une fenêtre ou un menu s'ouvre, null = rien de prévu
        internal string KeyRight(Item it)
        {
            float o = UseScale(); try
            {
                Rectangle a = ClientRectangle; if (RightMenu(new Point(a.Width / 2, a.Height / 2))) return ""; if (Rig == null) return null; HRow r = this as HRow; if (r != null) return it == null ? null : LockSaid(r.LockCell(it));
                HFreq f = this as HFreq; if (f != null && !locked) { if (!Rig.Connected) return "aucun poste connecté"; f.Keypad(); return ""; } if (!Lockable) return null;      // fréquence : la saisie directe, comme un clic droit sur les chiffres ; verrouillée, elle se libère
                Locked = !locked; Cfg.SetBool(LockKey, locked); if (!NoSave) Cfg.Save(); return LockSaid(locked);
            }
            finally { T.Scale = o; }
        }
        protected sealed override void OnMouseWheel(MouseEventArgs e) { float o = UseScale(); try { if (!Edit && !(locked && Lockable)) Wheel(Unrot(e)); base.OnMouseWheel(e); } finally { T.Scale = o; } }
        protected sealed override void OnMouseDoubleClick(MouseEventArgs e) { float o = UseScale(); try { if (Edit && e.Button == MouseButtons.Left && RequestEdit != null && mode == 0) { mode = 0; RequestEdit(this); return; } if (!Edit && !(locked && Lockable)) DblClick(Unrot(e)); base.OnMouseDoubleClick(e); } finally { T.Scale = o; } }
        protected sealed override void OnMouseLeave(EventArgs e) { float o = UseScale(); try { Leaving(); base.OnMouseLeave(e); } finally { T.Scale = o; } }
        protected Color Accent(Color def) { return T.Acc(Def.Accent, def); }
        protected float FS(float pt) { return pt * Math.Max(40, Math.Min(300, Def.FontPct)) / 100f; }      // taille du texte réglée par l'utilisateur (éléments ajoutés)
        protected string St(string id) { return Rig != null ? Rig.Get(id) : null; }
        public static string FmtVal(Ctl c, int v, Rig rig)
        {
            if (rig != null && MeterCal.IsShift(c) && MeterCal.ModeKind(rig.Def, c, rig) == "am") return "";   // AM / FM : SHIFT inactif, sa valeur n'est pas affichée
            string kt = rig != null ? MeterCal.KnobText(rig.Def, c, v, rig) : null; if (kt != null) return kt;   // Width en Hz, RF PWR en watts (étalonnage)
            switch (c.Fmt)
            {
                case "pct": return (c.Max > 0 ? (int)Math.Round(v * 100.0 / c.Max) : v) + "%";
                case "sgn": return (v > 0 ? "+" : "") + v;
                case "hz": return (v > 0 ? "+" : "") + v + " Hz";
                case "wpm": return v + " wpm";
                case "watt": return v + " W";
                case "ms": return v + " ms";
                case "pitch10": return (300 + 10 * v) + " Hz";
                case "pitch50": return (300 + 50 * v) + " Hz";
                case "x10hz": return (v * 10) + " Hz";
                case "apf": return ((v - 25) * 10 > 0 ? "+" : "") + ((v - 25) * 10) + " Hz";
                case "w": return rig != null && rig.Def != null && rig.Def.Fk == "ftdx101" ? Width101(v) : rig != null && rig.Def != null && rig.Def.Fk == "ftx1" ? WidthX1(v) : WidthText(v);
                case "wd": return Dsp.WidthText(rig != null ? rig.Get(c.Id.EndsWith("b") ? "md1" : "md0") : "", v);
                case "x100hz": return (v * 100) + " Hz";
                case "xgw": { string m = rig != null ? rig.Get("md0") : ""; int w = m == "02" || m == "05" ? (v + 1) * 200 : (v <= 9 ? (v + 1) * 50 : 600 + (v - 10) * 100); return w >= 1000 ? (w / 1000.0).ToString("0.#") + " kHz" : w + " Hz"; }   // largeur du filtre FI du X6200 (tableau 5 du manuel CI-V)
                default: return v.ToString();
            }
        }
        // largeur de filtre FTdx10 (tableau 3 du manuel CAT, colonne SSB)
        static readonly string[] SsbW = { "déf.", "déf.", "300", "400", "600", "850", "1100", "1200", "1500", "1650", "1800", "1950", "2100", "2250", "2400", "2450", "2500", "2600", "2700", "2800", "2900", "3000", "3200", "3500" };
        // largeur de filtre FTdx101 (tableau 3 du manuel CAT 2205-J, colonne SSB) : 0 et 1 = défaut, 15 (2400 Hz) = milieu du bouton
        static readonly string[] W101 = { "déf.", "déf.", "300", "400", "600", "850", "1100", "1200", "1500", "1650", "1800", "1950", "2100", "2200", "2300", "2400", "2500", "2600", "2700", "2800", "2900", "3000" };
        // largeur de filtre FTX-1 (tableau 5 du manuel CAT 2508-C, colonne SSB) : 0 = défaut, 1 = 300 Hz ... 23 = 4000 Hz
        static readonly string[] WX1 = { "déf.", "300", "400", "600", "850", "1100", "1200", "1500", "1650", "1800", "1950", "2100", "2250", "2400", "2450", "2500", "2600", "2700", "2800", "2900", "3000", "3200", "3500", "4000" };
        public static string WidthX1(int v) { return v >= 0 && v < WX1.Length ? (v < 1 ? WX1[v] : WX1[v] + " Hz") : "n°" + v; }
        public static string Width101(int v) { return v >= 0 && v < W101.Length ? (v < 2 ? W101[v] : W101[v] + " Hz") : "n°" + v; }
        public static string WidthText(int v) { return v >= 0 && v < SsbW.Length ? (v < 2 ? SsbW[v] : SsbW[v] + " Hz") : "n°" + v; }
    }

    // ------------------------------------------------------------------ bouton (bascule, action, choix par clic)
    public class HBtn : HW
    {
        // Touches mémoire (KY 1-5 = messages CW, VOIX 1-5 = messages voix, tous postes) : description de 10 caractères au plus, centrée en petit sous le nom (réglage "note.<poste>.<touche>", exporté avec le poste)
        public static bool IsMemId(string id) { return id != null && id.Length == 3 && (id.StartsWith("ky") || id.StartsWith("pb")) && id[2] >= '1' && id[2] <= '9'; }
        // FT-2000 : touche BEACON = menu 018 CW BEACON (000 arrêt, 001-690 s) ; allumer renvoie l'intervalle choisi (clic droit, 1 à 99 s, réglage "beacon.<poste>"), éteindre envoie 000
        public bool BeaconBtn { get { return Def.Id == "beacon" && Def.K == Kind.Toggle && Rig != null && Rig.Def != null && Rig.Def.Fk == "ft2000"; } }
        int BeaconSec() { return Math.Max(1, Math.Min(240, Cfg.GetInt("beacon." + Rig.Def.Key, 10))); }
        void BeaconApply()
        {
            string f = BeaconSec().ToString("000"); if (Def.OnVal.StartsWith(f + "|")) return;
            System.Text.StringBuilder sb = new System.Text.StringBuilder(f); for (int n = 1; n <= 240; n++) { string t = n.ToString("000"); if (t != f) sb.Append('|').Append(t); }
            Def.OnVal = sb.ToString();
        }
        public void BeaconAsk()
        {
            string r = Prompt.Ask("Intervalle de répétition (secondes, 1 à 240) :", "BEACON", BeaconSec().ToString(), FindForm()); if (r == null) return;
            int v; if (!int.TryParse(r.Trim(), out v) || v < 1 || v > 240) { MessageBox.Show(FindForm(), "Entrez un nombre de 1 à 240.", "BEACON"); return; }
            Cfg.SetInt("beacon." + Rig.Def.Key, v); Cfg.Save(); BeaconApply(); if (Ready && Rig.IsOn(Def)) Rig.Set(Def, Def.OnSend); Invalidate();
        }
        public bool MemBtn { get { return Def.K == Kind.Action && IsMemId(Def.Id) && Rig != null && Rig.Def != null; } }
        string MemNote { get { return MemBtn ? Cfg.Get("note." + Rig.Def.Key + "." + Def.Id, "") : ""; } }
        public void MemNoteAsk()
        {
            string key = "note." + Rig.Def.Key + "." + Def.Id, cur = Cfg.Get(key, "");
            string r = Prompt.Ask("Description de « " + Def.Label + " » (10 caractères au plus, vide = aucune) :", "Description de la touche", cur, FindForm()); if (r == null) return;
            r = r.Trim(); if (r.Length > 10) r = r.Substring(0, 10); Cfg.Set(key, r); Cfg.Save(); Invalidate();
        }
        bool hot, down; int flash = Environment.TickCount - 10000;
        // FT-2000 / FTdx10 : la touche VOX montre en dessous la source audio du VOX (MICRO ou DATA), relue sur le poste toutes les 5 s
        bool VoxBtn { get { return Def.Id == "vox" && Def.K == Kind.Toggle && Rig != null && Rig.Def != null && VoxEx(Rig.Def.Key) != null; } }
        DateTime voxRead = DateTime.MinValue; volatile bool voxBusy;
        void VoxAsync()
        {
            Rig rg = Rig; if (voxBusy || rg == null || rg.Loading) return; voxBusy = true; string ex = VoxEx(rg.Def.Key);
            new System.Threading.Thread(delegate()
            {
                try
                {
                    string a = null; for (int i = 0; i < 2 && a == null; i++) a = rg.AskPrefix(ex + ";", ex, 900); int v;
                    if (a != null && a.StartsWith(ex) && int.TryParse(a.Substring(ex.Length).TrimEnd(';'), out v)) { rg.VoxSrc = v.ToString(); try { BeginInvoke(new Action(Invalidate)); } catch { } }
                }
                catch { }
                finally { voxBusy = false; voxRead = DateTime.Now; }
            }) { IsBackground = true }.Start();
        }
        // redessin seulement si ce que la touche affiche a changé (signature des entrées du dessin) ; rafraîchissement de sécurité toutes les 1,5 s
        int sigLast = int.MinValue, sigAt;
        static int Hs(string s) { return s == null ? 0 : s.GetHashCode(); }
        int Sig()
        {
            int h = (Ready ? 1 : 0) * 2 + (Locked ? 1 : 0); if (!Ready) return h;
            h = h * 31 + Hs(Lbl()); h = h * 31 + Hs(St(Def.Id)); h = h * 31 + Hs(St(Def.Ref)); h = h * 31 + (Rig.IsOn(Def) ? 1 : 0);
            h = h * 31 + (TuneMic.ActiveFor(Rig) ? 1 : 0) + (TCall.ActiveFor(Rig) ? 2 : 0) + (ScopeBtn.Is(Def.Id) && ScopeBtn.On(Rig, Def.Id) ? 4 : 0);
            h = h * 31 + Hs(Rig.VoxSrc) + F20Eq(); if (MemBtn) h = h * 31 + Hs(MemNote); if (BeaconBtn) h = h * 31 + Hs(St("beacon")) + Cfg.GetInt("beacon." + Rig.Def.Key, 10);
            if (Rig.Def.Fk == "ftdx5000-f9pk" && (Def.Id == "ctcss" || Def.Id == "os")) h = h * 31 + Hs(St("cn")) + Hs(St("rpt081")) + Hs(St("rpt082")) + Hs(St("fa"));
            return h;
        }
        void SyncPaint() { int s = Sig(), t = Environment.TickCount; if (s != sigLast || unchecked(t - sigAt) > 1500) { sigLast = s; sigAt = t; Invalidate(); } }
        public override void Sync() { if (BeaconBtn) BeaconApply(); SyncPaint(); if (VoxBtn && Ready && (DateTime.Now - voxRead).TotalSeconds > 5) VoxAsync(); if (NotchBtn && Ready && (DateTime.Now - notchRead).TotalSeconds > 5) NotchAsync(false); }
        // FTdx10 : clic droit sur NOTCH = largeur du notch IF large / étroit (menu EX030204 : 0 étroit, 1 large) ; Ctrl + clic droit = verrou. La largeur courante est affichée sur la touche.
        string notchW; DateTime notchRead = DateTime.MinValue; volatile bool notchBusy;
        bool NotchBtn { get { return Def.Id == "notch" && Rig != null && Rig.Def != null && Rig.Def.Fk == "ftdx10"; } }
        int ReadNotchW(Rig rg) { string a = null; for (int i = 0; i < 3 && a == null; i++) a = rg.AskPrefix("EX030204;", "EX030204", 900); int v; return a != null && int.TryParse(a.Substring(a.IndexOf("EX030204") + 8).TrimEnd(';'), out v) ? v : -1; }
        public void NotchAsync(bool flip)
        {
            Rig rg = Rig; if (notchBusy || rg == null || rg.Loading) return; notchBusy = true;
            new System.Threading.Thread(delegate()
            {
                try
                {
                    int v = ReadNotchW(rg);
                    if (v >= 0 && flip) { int n = v == 1 ? 0 : 1; rg.Raw("EX030204" + n + ";"); CatLog.Event(rg.Def.Key, "largeur du notch : " + (n == 1 ? "large" : "étroit")); System.Threading.Thread.Sleep(600); int w = ReadNotchW(rg); if (w >= 0) v = w; }
                    if (v >= 0) { notchW = v.ToString(); notchRead = DateTime.Now; try { BeginInvoke(new Action(Invalidate)); } catch { } }
                    if (flip && Voice.On && !VoiceForms.ByMouse) Voice.Say(v < 0 ? "Le poste n'a pas répondu." : "Largeur du notch, " + (v == 1 ? "large." : "étroite."), Voice.Ask, null);
                }
                catch { }
                finally { notchBusy = false; notchRead = DateTime.Now; }
            }) { IsBackground = true }.Start();
        }
        Action tuneCb;
        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); tuneCb = delegate { Invalidate(); }; TuneMic.Changed += tuneCb; TCall.Changed += tuneCb; }
        protected override void OnHandleDestroyed(EventArgs e) { if (tuneCb != null) { TuneMic.Changed -= tuneCb; TCall.Changed -= tuneCb; } tuneCb = null; base.OnHandleDestroyed(e); }
        protected override void Leaving() { hot = false; down = false; Invalidate(); }
        protected override void OnMouseEnter(EventArgs e) { hot = true; Invalidate(); base.OnMouseEnter(e); }
        // liste longue (CTCSS, DCS…) : fenêtre avec ascenseur et molette, au lieu d'un menu qui ne défile pas bien
        void LongPick(Item[] it, int cu, Point at)
        {
            Form f = new Form(); f.FormBorderStyle = FormBorderStyle.None; f.StartPosition = FormStartPosition.Manual; f.ShowInTaskbar = false; f.BackColor = T.Edge; f.Padding = new Padding(1); f.AccessibleName = NavCtl.Said(Rig.Def, Def);
            ListBox lb = new ListBox(); lb.Dock = DockStyle.Fill; lb.BackColor = T.Panel2; lb.ForeColor = T.Text; lb.BorderStyle = BorderStyle.None; lb.IntegralHeight = false; lb.Font = new Font("Segoe UI", 10f);
            foreach (Item q in it) lb.Items.Add(q.Label); if (cu >= 0 && cu < it.Length) lb.SelectedIndex = cu;
            int rows = Math.Min(it.Length, 16); f.ClientSize = new Size(Math.Max(Width, 190), rows * lb.ItemHeight + 4); f.Controls.Add(lb);
            Point sp = PointToScreen(at); Rectangle wa = Screen.FromPoint(sp).WorkingArea; if (sp.Y + f.Height > wa.Bottom) sp.Y = Math.Max(wa.Top, wa.Bottom - f.Height); if (sp.X + f.Width > wa.Right) sp.X = wa.Right - f.Width; f.Location = sp;
            bool done = false; Action close = delegate { if (!done) { done = true; f.Close(); } };
            lb.MouseUp += delegate(object s, MouseEventArgs ev) { int i = lb.IndexFromPoint(ev.Location); if (i >= 0 && i < it.Length) { Rig.Set(Def, it[i].Code); close(); } };
            lb.KeyDown += delegate(object s, KeyEventArgs ev) { if (ev.KeyCode == Keys.Escape) close(); else if (ev.KeyCode == Keys.Enter && lb.SelectedIndex >= 0) { Rig.Set(Def, it[lb.SelectedIndex].Code); close(); } };
            NavList.Of(lb).Enter = delegate { if (lb.SelectedIndex >= 0) { Rig.Set(Def, it[lb.SelectedIndex].Code); close(); } }; f.Deactivate += delegate { close(); }; f.Shown += delegate { lb.Focus(); }; f.Show(FindForm());
        }
        int downAt;
        // FTdx5000 F9PK : appuis longs de la face avant (manuel d'utilisation) ; renvoie true quand l'appui est traité ici
        bool F9Long(int ms)
        {
            Ctl tun = Rig.Def.Find("tuner");
            switch (Def.Id)
            {
                case "tuner": if (ms >= 500) { Rig.Raw("AC002;"); CatLog.Event(Rig.Def.Key, "TUNE maintenu : accord du tuner lancé (AC002)"); return true; } return false;   // bref = tuner inséré / retiré ; 0,5 s et plus = accord
                case "m2v": case "v2m": return ms < 2000;   // court = vérification de la mémoire (rien n'est envoyé) ; 2 s = copie
                case "split":
                    if (ms < 2000) return false;   // 2 s = Quick Split : commande QS du poste (VFO-B = VFO-A + écart du menu 037, même mode, split activé)
                    Rig.Raw("QS;"); CatLog.Event(Rig.Def.Key, "Quick Split (QS)"); return true;
            }
            return false;
        }
        bool F9Hold { get { return Def.Id == "txw" && Rig != null && Rig.Def != null && Rig.Def.Fk == "ftdx5000-f9pk"; } }
        protected override void Down(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { down = true; downAt = Environment.TickCount; if (F9Hold && Ready) Rig.Set(Def, Def.OnSend); Invalidate(); } }   // TXW : actif tant que le bouton est maintenu (manuel)
        protected override void Up(MouseEventArgs e)
        {
            bool was = down; down = false; Invalidate(); if (!Ready) return;
            if (F9Hold) { if (was) Rig.Set(Def, Def.OffSend); return; }
            bool inside = ClientRectangle.Contains(e.Location);
            if (Def.K == Kind.Choice)
            {
                if (!inside || (e.Button != MouseButtons.Left && e.Button != MouseButtons.Right)) return;
                Item[] it = Def.ItemList; if (it.Length == 0) return; int cur = Cur(it);
                if (Def.Id == "scopem")   // scope FTdx10 : CENTER / CURSOR / FIX en gardant l'aspect (3DSS ou W/F L, N, S) ; clic gauche = suivant, clic droit = précédent
                {
                    int sv = 0; if (cur >= 0) try { sv = Convert.ToInt32(it[cur].Code, 16); } catch { sv = 0; } int dir = e.Button == MouseButtons.Right ? 2 : 1;
                    int nv = sv < 3 ? (sv + dir) % 3 : 3 + (((sv - 3) / 3 + dir) % 3) * 3 + (sv - 3) % 3; Rig.Set(Def, nv.ToString("X")); return;
                }
                if (StepLike && e.Button == MouseButtons.Right) { Rig.Set(Def, it[cur <= 0 ? it.Length - 1 : cur - 1].Code); return; }   // sens inverse
                if (e.Button == MouseButtons.Right || (e.Button == MouseButtons.Left && LeftDrop))
                {
                    if (it.Length > 20) { Item[] it2 = it; string[] lb = new string[it2.Length]; for (int q = 0; q < lb.Length; q++) lb[q] = it2[q].Label; if (!RemoteSrv.PreferPc() && RemoteSrv.Pick(lb, Cur(it), delegate(int k) { Rig.Set(Def, it2[k].Code); })) return; LongPick(it, Cur(it), e.Location); return; }
                    ContextMenuStrip m = new ContextMenuStrip(); m.BackColor = T.Panel2; m.ForeColor = T.Text; int cu = Cur(it);
                    for (int i = 0; i < it.Length; i++) { Item q = it[i]; ToolStripMenuItem mi = new ToolStripMenuItem(q.Label); mi.Checked = i == cu; mi.Click += delegate { Rig.Set(Def, q.Code); }; m.Items.Add(mi); }
                    if (RemoteSrv.Inline(m, this, new Point(e.X, e.Y))) return; RemoteSrv.Popup(m, this, new Point(e.X, e.Y)); return;
                }
                int n = e.Button == MouseButtons.Right ? (cur <= 0 ? it.Length - 1 : cur - 1) : (cur + 1) % it.Length;
                Rig.Set(Def, it[n].Code); return;
            }
            if (!was || !inside || e.Button != MouseButtons.Left) return;
            if (Rig.Def != null && Rig.Def.Fk == "ftdx5000-f9pk" && F9Long(Environment.TickCount - downAt)) { Invalidate(); return; }
            if (Def.Id == "p5357") { Rig.Go5357(); Invalidate(); return; }   // poste Portable sans bande 5 MHz : 5,357 MHz en USB
            if (Def.Id == "tunemic") { TuneMic.Toggle(Rig); Invalidate(); return; }
            if (Def.Id == "tcall") { TCall.Toggle(Rig); Invalidate(); return; }   // FTX-1 : T-CALL, salve de 1750 Hz par la carte son
            if (ScopeBtn.Is(Def.Id)) { ScopeBtn.Click(Rig, Def.Id); Invalidate(); return; }   // touches sous le waterfall des Xiegu (IcScopeUi.cs)
            if (Def.Id == "wfwin" && Rig != null && Rig.Def != null) { ScopeForm.Open(Rig); Invalidate(); return; }   // TS-890S : waterfall dans une fenêtre (la face n'a plus de place)
            if (Def.Id == "rosmeas") { RosSweep.Open(Rig, FindForm()); Invalidate(); return; }
            if (Def.Id == "memlist" && Rig != null) { MemListForm.Open(Rig, FindForm()); return; }   // FTX-1 : liste des mémoires du poste (MemList.cs)
            if (Def.Id == "icmenu" && Rig != null) { IcomMenuForm.Open(Rig, FindForm()); return; }   // menu CI-V des postes Icom (IcomMenu.cs)
            if (Def.Id == "menu" && Rig != null) { if (Rig.Def != null && Rig.Def.Fk == "ftdx10") Ftdx10MenuForm.Open(Rig, FindForm()); else if (Rig.Def != null && KwElMenu.Has(Rig.Def.Key)) KwElMenu.Open(Rig, FindForm()); else RigMenu.Open(Rig, FindForm()); return; }
            if (Def.K == Kind.Toggle && Def.Id == "proc" && Rig.Def != null && Rig.Def.Fk == "ft2000" && Rig.Def.Find("meq") != null) { Rig.Ft2000ProcCycle(); Invalidate(); return; }   // FT-2000 : PROC fait le cycle de la touche du poste (voir Rig.Ft2000ProcCycle)
            if (Def.K == Kind.Toggle) { bool turnOn = !Rig.IsOn(Def);
                if (turnOn && Def.Id == "classa" && Rig.Def != null && Rig.Def.Fk.StartsWith("ftdx5000") && MessageBox.Show(FindForm(), "ATTENTION : la classe A est dangereuse pour l'émetteur (manuel d'utilisation du FTdx5000, « Low-Distortion CLASS-A Operation »)." + Environment.NewLine + Environment.NewLine + "• Un courant de polarisation de 10 A circule en permanence, même sans modulation : l'étage final chauffe fortement." + Environment.NewLine + "• Par forte chaleur, la température du poste peut monter (elle doit rester sous 80 °C) ; réduire alors le niveau BIAS (menu 169 TGEN BIAS, 1 à 100)." + Environment.NewLine + "• La puissance de sortie est limitée à 75 W (200 W en classe AB)." + Environment.NewLine + Environment.NewLine + "Activer la classe A ?", "CLASS-A", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
                Rig.Set(Def, turnOn ? Def.OnSend : Def.OffSend); if (Def.Id == "ptt" || Def.Id == "mox") { if (turnOn) { Rig.PttButtonStart(); RemoteSrv.FaceKeyed(Rig); } else Rig.PttButtonStop(); } }
            else if (Def.K == Kind.Action)
            {
                if (Def.Id == "poff" && MessageBox.Show(FindForm(), "Éteindre le poste ?", "Poste", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                flash = Environment.TickCount; Rig.Set(Def, null); Invalidate();
                Timer t = new Timer(); t.Interval = 180; t.Tick += delegate { t.Stop(); t.Dispose(); Invalidate(); }; t.Start();
            }
        }
        // touche PTT : pendant une émission lancée par la touche avec un délai de sécurité, le compte à rebours remplace le nom
        // FT-2000 : état de la touche PROC = 0 rien, 1 MIC EQ seul, 2 MIC EQ + PROC (autres postes : 0)
        int F20Eq() { if (Rig == null || Rig.Def == null || Rig.Def.Fk != "ft2000") return 0; string v = Rig.Get("proc"); return v == "2" ? 1 : v == "1" ? 2 : 0; }
        string Lbl() { if (ScopeBtn.Is(Def.Id)) return ScopeBtn.Label(Rig, Def.Id, Def.Label); if (Def.Id == "tunemic" && TuneMic.ActiveFor(Rig)) return "● TUNE  " + TuneMic.Left; if (Def.Id == "tcall" && TCall.ActiveFor(Rig)) return "● T-CALL"; if ((Def.Id == "ptt" || Def.Id == "mox") && Def.K == Kind.Toggle && Ready && Rig.PttByButton && Rig.IsOn(Def)) { int l = Rig.PttLeft; if (l >= 0) return "\u25CF TX  " + (l / 60) + ":" + (l % 60).ToString("00"); } return Def.Label + (NotchBtn && notchW != null ? (notchW == "1" ? " LARGE" : " ÉTROIT") : ""); }
        int Cur(Item[] it) { return Item.At(it, St(Def.Id)); }
        protected override void Draw(Graphics g)
        {
            g.Clear(Parent != null ? Parent.BackColor : T.Panel);
            bool lk = Locked && !HW.Edit; bool on = Ready && Def.K == Kind.Toggle && Rig.IsOn(Def); bool flashing = Def.K == Kind.Action && unchecked(Environment.TickCount - flash) < 180;
            bool tmx = Def.Id == "tunemic"; if (tmx) on = TuneMic.ActiveFor(Rig); if (Def.Id == "tcall") on = TCall.ActiveFor(Rig); if (ScopeBtn.Is(Def.Id)) on = ScopeBtn.On(Rig, Def.Id);
            Color acc = Accent(T.Amber);
            RectangleF r = Def.TailOf != null ? new RectangleF(0.5f, 0.5f, Width - 1, Height - 1) : new RectangleF(0.5f, 0.5f, Width - 2, Height - 2);   // touche rangee dans une grille (FTX-1 : FT8/FT4, MODE SUB) : meme trace que les cases de la grille, a leur pixel pres
            Color top = on || flashing ? ControlPaint.Light(T.OnBg, 0.12f) : Color.FromArgb(46, 55, 70), bot = on || flashing ? T.OnBg : Color.FromArgb(28, 34, 45);
            if (Def.Id == "ptt" && Def.K == Kind.Toggle)      // touche ÉMISSION : toute la case VERTE au repos, ROUGE en émission
            {
                Color pc = on ? Color.FromArgb(T.Red.R * 80 / 100, T.Red.G * 55 / 100, T.Red.B * 55 / 100) : Color.FromArgb(T.Green.R * 40 / 100, T.Green.G * 60 / 100, T.Green.B * 45 / 100);
                top = ControlPaint.Light(pc, 0.12f); bot = ControlPaint.Dark(pc, 0.12f);
            }
            if ((Def.Id == "ft8w" || Def.Id == "ft8" || Def.Id == "tcall") && on) { Color pc = Color.FromArgb(T.Red.R * 80 / 100, T.Red.G * 55 / 100, T.Red.B * 55 / 100); top = ControlPaint.Light(pc, 0.12f); bot = ControlPaint.Dark(pc, 0.12f); }   // FT8 du FT-2000 : toute la case rouge quand il est validé
            if (tmx) { Color pc = on ? TuneMic.ColOn : TuneMic.ColOff; top = ControlPaint.Light(pc, 0.12f); bot = ControlPaint.Dark(pc, 0.12f); }
            if (Def.Id == "calltone") { top = Color.FromArgb(112, 66, 8); bot = Color.FromArgb(62, 34, 2); }
            bool lookb = Look.On(this) && Def.Id != "ptt" && !tmx && Def.Id != "calltone" && Def.Id != "ft8w" && Def.Id != "ft8";   // look acier : touches plates bleu ardoise, actives bleu nuit à contour orange
            if (lookb) { if (on || flashing) { acc = Color.FromArgb(232, 166, 40); top = Color.FromArgb(20, 46, 122); bot = Color.FromArgb(14, 36, 100); } else { top = Color.FromArgb(42, 50, 66); bot = Color.FromArgb(29, 36, 49); } }
            { Color? uo = T.Hex(Def.ColOn), uf = T.Hex(Def.ColOff); if ((on || flashing) && uo.HasValue) { top = ControlPaint.Light(uo.Value, 0.12f); bot = uo.Value; acc = ControlPaint.Light(uo.Value, 0.7f); } else if (!(on || flashing) && uf.HasValue) { top = ControlPaint.Light(uf.Value, 0.12f); bot = uf.Value; } }
            if (hot) { top = ControlPaint.Light(top, 0.15f); bot = ControlPaint.Light(bot, 0.1f); }
            if (down) { Color t = top; top = bot; bot = t; }
            using (GraphicsPath p = T.Round(r, (lookb ? 4 : 5) * T.Scale))
            {
                using (LinearGradientBrush b = new LinearGradientBrush(r, top, bot, 90f)) g.FillPath(b, p);
                using (Pen pen = new Pen(on || flashing ? acc : (lookb ? Color.FromArgb(12, 16, 24) : T.Edge), on ? 1.6f : 1f)) g.DrawPath(pen, p);
                if (lookb && !on && !flashing) using (Pen hp = new Pen(Color.FromArgb(34, 255, 255, 255), 1f)) g.DrawLine(hp, r.X + 4 * T.Scale, r.Y + 1.5f, r.Right - 4 * T.Scale, r.Y + 1.5f);
            }
            float k = T.Scale, tx = 0; bool nar = Def.K == Kind.Toggle && Def.Id == "narrow" && Rig != null && Rig.Def != null && Rig.Def.Fk == "ftdx10";   // NAR (à gauche de MODE VFO-B) : voyant en haut à gauche, texte sur la ligne du mode, même police et même taille
            if (Def.K == Kind.Toggle)
            {
                float d = 7 * k, lx = nar ? Width / 2f - 3.5f * k : 8 * k, ly = nar ? 2 * k + Height * 0.34f / 2 - d / 2 : Height / 2f - d / 2;
                if (lookb) using (Brush b = new SolidBrush(on ? Color.FromArgb(24, 44, 104) : Color.FromArgb(24, 29, 40))) g.FillEllipse(b, lx - 2.5f * k, ly - 2.5f * k, d + 5 * k, d + 5 * k);
                using (Brush b = new SolidBrush(lk ? Color.FromArgb(96, 102, 112) : (on ? acc : Color.FromArgb(60, 68, 80)))) g.FillEllipse(b, lx, ly, d, d);      // coche grisée si verrouillé
                if (on && !lk && !lookb) using (Brush b = new SolidBrush(Color.FromArgb(60, acc))) g.FillEllipse(b, lx - 3 * k, ly - 3 * k, d + 6 * k, d + 6 * k);
                tx = 8 * k;
            }
            using (StringFormat sf = T.Center())
            {
                if (Def.K == Kind.Choice)
                {
                    Item[] it = Def.ItemList; int c = Ready ? Cur(it) : -1; string val = c >= 0 ? it[c].Label : "—";
                    if (Ready && c >= 0 && it[c].Code != "0" && Rig.Def != null && Rig.Def.Fk == "ftdx5000-f9pk")
                    {   // DÉCALAGE FM (si décalage, pas simplex) : + valeur en kHz (menu 081 / 082 selon la bande) ; CTCSS (si pas à l'arrêt) : + tonalité en Hz
                        if (Def.Id == "ctcss") { int ci; string cs = Rig.Get("cn"); if (cs != null && int.TryParse(cs, out ci) && ci >= 0 && ci < HW.CtcssTones.Length) val += "  " + HW.CtcssTones[ci] + " Hz"; }
                        else if (Def.Id == "os") { long fh = 0; string fs = Rig.Get("fa"); bool b50 = fs != null && long.TryParse(fs.Trim(), out fh) && fh >= 40000000L; string rs = Rig.Get(b50 ? "rpt082" : "rpt081"); int rk; if (rs != null && int.TryParse(rs, out rk)) val += "  " + rk + " kHz"; }
                    }
                    float lh = string.IsNullOrEmpty(Def.Label) ? 0f : Height * 0.34f;   // sans titre : la valeur occupe toute la touche, centrée
                    using (Brush b = new SolidBrush(T.Dim)) g.DrawString(Def.Label, T.Fn("Segoe UI", 8f), b, new RectangleF(0, 2 * k, Width, lh), sf);
                    using (Brush b = new SolidBrush(c >= 0 ? T.Text : T.Dim)) g.DrawString(val, T.Fn("Segoe UI Semibold", FS(Height > 60 * k ? 14f : 10.5f)), b, new RectangleF(2, lh, Width - 4, Height - lh - (lh > 0 ? 2 * k : 0)), sf);
                }
                else if (BeaconBtn)
                {   // BEACON : nom en haut, intervalle en petit dessous (celui du poste s'il est allumé, sinon celui qui sera envoyé)
                    int bs = BeaconSec(), rv; string cv = Ready ? Rig.Get("beacon") : null; if (on && cv != null && int.TryParse(cv, out rv) && rv > 0) bs = rv;
                    using (Brush b = new SolidBrush(on ? T.Text : Color.FromArgb(196, 208, 222))) g.DrawString(Lbl(), T.Fn("Segoe UI Semibold", 9f), b, new RectangleF(tx, 1 * k, Width - tx - 2, Height * 0.62f), sf);
                    using (Brush b = new SolidBrush(T.Dim)) g.DrawString(bs + " s", T.Fn("Segoe UI", 7f), b, new RectangleF(tx, Height * 0.56f, Width - tx - 2, Height * 0.4f), sf);
                }
                else if (MemNote.Length > 0)
                {   // KY / VOIX : nom en haut, description centrée en petit dessous
                    using (Brush b = new SolidBrush(on ? T.Text : Color.FromArgb(196, 208, 222))) g.DrawString(Lbl(), T.Fn("Segoe UI Semibold", 9f), b, new RectangleF(tx, 1 * k, Width - tx - 2, Height * 0.62f), sf);
                    using (Brush b = new SolidBrush(T.Dim)) g.DrawString(MemNote, T.Fn("Segoe UI", 7f), b, new RectangleF(tx, Height * 0.56f, Width - tx - 2, Height * 0.4f), sf);
                }
                else if (nar) { float lh = Height * 0.34f; using (Brush b = new SolidBrush(on ? T.Text : Color.FromArgb(196, 208, 222))) g.DrawString(Lbl(), T.Fn("Segoe UI Semibold", Height > 60 * k ? 14f : 10.5f), b, new RectangleF(2, lh, Width - 4, Height - lh - 2 * k), sf); }   // même ligne, même police et même taille que le mode
                else if (VoxBtn && Rig.VoxSrc != null)
                {
                    using (Brush b = new SolidBrush(on ? T.Text : Color.FromArgb(196, 208, 222))) g.DrawString(Lbl(), T.Fn("Segoe UI Semibold", 9f), b, new RectangleF(tx, 1 * k, Width - tx - 2, Height * 0.62f), sf);
                    using (Brush b = new SolidBrush(T.Dim)) g.DrawString(Rig.VoxSrc == "1" ? "DATA" : "MICRO", T.Fn("Segoe UI", 7f), b, new RectangleF(tx, Height * 0.56f, Width - tx - 2, Height * 0.4f), sf);
                }
                else if (Def.Id == "rosmeas" && Rig != null && Rig.Def != null && Rig.Def.Fk == "ftdx5000-f9pk")
                {   // FTdx5000 F9PK : « ROS » en haut, « mesures » en petit dessous
                    using (Brush b = new SolidBrush(Color.FromArgb(196, 208, 222))) g.DrawString("ROS", T.Fn("Segoe UI Semibold", 10.5f), b, new RectangleF(0, 1 * k, Width, Height * 0.62f), sf);
                    using (Brush b = new SolidBrush(T.Dim)) g.DrawString("mesures", T.Fn("Segoe UI", 7f), b, new RectangleF(0, Height * 0.56f, Width, Height * 0.4f), sf);
                }
                else if (Def.Id == "proc" && F20Eq() != 0)
                {   // FT-2000 : PROC en haut, « MIC EQ » en petit dessous quand l'égaliseur est actif (PROC allumé ou non)
                    using (Brush b = new SolidBrush(on ? T.Text : Color.FromArgb(196, 208, 222))) g.DrawString(Lbl(), T.Fn("Segoe UI Semibold", 9f), b, new RectangleF(tx, 1 * k, Width - tx - 2, Height * 0.62f), sf);
                    using (Brush b = new SolidBrush(Color.FromArgb(244, 172, 52))) g.DrawString("MIC EQ", T.Fn("Segoe UI", 7f), b, new RectangleF(tx, Height * 0.56f, Width - tx - 2, Height * 0.4f), sf);
                }
                else using (Brush b = new SolidBrush(on ? (lookb ? Color.FromArgb(244, 172, 52) : T.Text) : Color.FromArgb(196, 208, 222))) g.DrawString(Lbl(), T.Fn("Segoe UI Semibold", FS(Def.Id == "rosmeas" ? 12.5f : 9f)), b, new RectangleF(tx, 0, Width - tx - 2, Height), sf);
            }
        }
    }

    // ------------------------------------------------------------------ rangée de boutons (bandes, modes...)
    public class HRow : HW
    {
        int hotI = -1; Rectangle[] cells = new Rectangle[0]; Rectangle tailR1, tailR2;
        string actLast; int actAt;
        public override void Sync() { string a = ActiveCode(); int t = Environment.TickCount; if (a != actLast || unchecked(t - actAt) > 1500) { actLast = a; actAt = t; Invalidate(); } }
        internal Rectangle[] TestCells() { float o = UseScale(); try { Lay(); } finally { T.Scale = o; } return cells; }
        internal Rectangle TestTail1 { get { return tailR1; } }
        internal Rectangle TestTail2 { get { return tailR2; } }
        protected override void AfterBounds() { if (Def.Tail != null) PlaceTails(); }
        // maitre d'une zone de touches (FTX-1 : modes MAIN / SUB) : toutes les cases ont exactement la meme taille et le meme ecart, la grille est centree dans la zone, rien ne depasse
        void LayGrid()
        {
            Item[] it = Def.ItemList; int n = it.Length, rows = Math.Max(1, Def.Rows), total = n + (Def.Tail != null ? 1 : 0), icols = Math.Max(1, (int)Math.Ceiling(total / (double)rows)), cols = icols + (Def.Tail2 != null ? 2 : 0);
            if (cells.Length != n) cells = new Rectangle[n]; int gap = Math.Max(2, (int)(4 * T.Scale));
            // chaque case se dessine sur sa taille + 1 pixel (le trait de contour) : on reserve ce pixel au bord pour que rien ne soit tronque
            int aw = Math.Max(8, Width - 1), ah = Math.Max(8, Height - 1);
            int cw = Math.Max(4, (aw - gap * (cols - 1)) / cols), ch = Math.Max(4, (ah - gap * (rows - 1)) / rows);
            int x0 = Math.Max(0, (aw - (cols * cw + gap * (cols - 1))) / 2), y0 = Math.Max(0, (ah - (rows * ch + gap * (rows - 1))) / 2);
            for (int i = 0; i < n; i++) cells[i] = new Rectangle(x0 + (i % icols) * (cw + gap), y0 + (i / icols) * (ch + gap), cw, ch);
            int t = n; tailR1 = Def.Tail != null ? new Rectangle(x0 + (t % icols) * (cw + gap), y0 + (t / icols) * (ch + gap), cw, ch) : Rectangle.Empty;
            tailR2 = Def.Tail2 != null ? new Rectangle(x0 + icols * (cw + gap), y0, 2 * cw + gap, rows * ch + (rows - 1) * gap) : Rectangle.Empty;
        }
        internal void PlaceTails()
        {
            if (Parent == null) return; float o = UseScale(); try { Lay(); } finally { T.Scale = o; }
            List<HW> sl = new List<HW>(); foreach (Control c in Parent.Controls) { HW w = c as HW; if (w != null && w != this && (w.Def.Id == Def.Tail || w.Def.Id == Def.Tail2)) sl.Add(w); }   // copie : BringToFront change l'ordre de la collection
            foreach (HW w in sl)
            {
                Rectangle t = w.Def.Id == Def.Tail ? tailR1 : tailR2; if (t.IsEmpty) continue;
                w.Bounds = new Rectangle(Left + t.X, Top + t.Y, t.Width + 1, t.Height + 1);   // meme trace que les cases de la grille : taille + 1 pixel de contour
                w.BringToFront();   // au-dessus du maitre, qui recouvre toute la zone
            }
        }
        void Lay()
        {
            if (Def.Tail != null) { LayGrid(); return; }
            Item[] it = Def.ItemList; int n = it.Length, rows = Math.Max(1, Def.Rows), cols = n == 0 ? 1 : (int)Math.Ceiling(n / (double)rows);
            if (cells.Length != n) cells = new Rectangle[n]; int gap = Math.Max(2, (int)(4 * T.Scale));
            if (Def.Spans != null && Def.Spans.Length == n && n > 0)
            {   // cases de largeurs inégales : rangées de 6 unités
                int nr = 1, u = 0; foreach (int sp in Def.Spans) { if (u + sp > 6) { nr++; u = 0; } u += sp; } float ch2 = (Height - gap * (nr - 1)) / (float)nr; int row = 0; u = 0;
                for (int i = 0; i < n; i++)
                {
                    int sp = Def.Spans[i]; if (u + sp > 6) { row++; u = 0; }
                    int x0 = (int)Math.Round(u * Width / 6.0), x1 = (int)Math.Round((u + sp) * Width / 6.0) - (u + sp < 6 ? gap : 0);
                    cells[i] = new Rectangle(x0, (int)(row * (ch2 + gap)), Math.Max(4, x1 - x0), (int)ch2); u += sp;
                }
                return;
            }
            int used = n == 0 ? 1 : (int)Math.Ceiling(n / (double)cols), lastRow = n == 0 ? 0 : (n - 1) / cols;   // la dernière rangée incomplète est étirée sur toute la largeur : pas de case vide
            float ch = (Height - gap * (used - 1)) / (float)used;
            for (int i = 0; i < n; i++)
            {
                int cx = i % cols, cy = i / cols, inRow = cy == lastRow && !Def.NoStretch ? n - lastRow * cols : cols; float cw = (Width - gap * (inRow - 1)) / (float)inRow;
                cells[i] = new Rectangle((int)(cx * (cw + gap)), (int)(cy * (ch + gap)), (int)cw, (int)ch);
            }
        }
        int Hit(Point p) { for (int i = 0; i < cells.Length; i++) if (cells[i].Contains(p)) return i; return -1; }
        protected override void Leaving() { hotI = -1; Invalidate(); }
        protected override void Moving(MouseEventArgs e) { int h = Hit(e.Location); if (h != hotI) { hotI = h; Invalidate(); } }
        // verrous par case : « LSB », « USB »… se verrouillent chacune séparément (clé lock.<poste>.<id>.<code>)
        readonly HashSet<string> lockedCells = new HashSet<string>();
        string CellKey(Item it) { return LockKey + "." + it.Code; }
        public override int LockCount { get { return lockedCells.Count; } }
        public override void LoadLock() { lockedCells.Clear(); foreach (Item it in Def.ItemList) if (Cfg.GetBool(CellKey(it), false)) lockedCells.Add(it.Code); Invalidate(); }
        public override void UnlockAll() { foreach (string c in lockedCells) Cfg.SetBool(LockKey + "." + c, false); lockedCells.Clear(); Invalidate(); }
        public bool CellLocked(int i) { Item[] it = Def.ItemList; return i >= 0 && i < it.Length && lockedCells.Contains(it[i].Code); }
        public Point CellCenter(int i) { Lay(); return new Point(cells[i].X + cells[i].Width / 2, cells[i].Y + cells[i].Height / 2); }
        public int CellCount { get { return Def.ItemList.Length; } } internal string Lit { get { return ActiveCode(); } }      // essais : code de la case allumée
        // case la plus proche du point (coordonnées de l'élément)
        public int CellIndexAt(Point p)
        {
            TestCells(); int best = -1; double bd = double.MaxValue;
            for (int i = 0; i < cells.Length; i++) { Rectangle c = cells[i]; double dx = Math.Max(Math.Max(c.Left - p.X, 0), p.X - c.Right), dy = Math.Max(Math.Max(c.Top - p.Y, 0), p.Y - c.Bottom), d = dx * dx + dy * dy; if (d < bd) { bd = d; best = i; } }
            return best;
        }
        public void ToggleCell(Point p) { Lay(); int h = Hit(p); Item[] it = Def.ItemList; if (h >= 0 && h < it.Length) LockCell(it[h]); }
        // verrouille ou libère une case ; vrai = verrouillée maintenant
        internal bool LockCell(Item it)
        {
            if (!lockedCells.Remove(it.Code)) lockedCells.Add(it.Code); bool on = lockedCells.Contains(it.Code); Cfg.SetBool(CellKey(it), on); if (!NoSave) Cfg.Save(); Invalidate(); return on;
        }
        protected override void Up(MouseEventArgs e)
        {
            if (!Ready || e.Button != MouseButtons.Left) return; Lay(); int h = Hit(e.Location); Item[] it = Def.ItemList; if (h < 0 || h >= it.Length) return;
            if (lockedCells.Contains(it[h].Code)) return;
            Rig.Set(Def, it[h].Code);
        }
        string ActiveCode()
        {
            if (!Ready) return null;
            string rid = Def.Share.Length > 0 ? Def.Share : Def.Id;      // case éclatée : lit l'état de la rangée d'origine
            if (rid == "band") { long f = Rig.TuneHz; Item[] bl = Def.ItemList; int bi = f > 0 ? Radios.BandAt(bl, f) : -1; return bi < 0 ? null : bl[bi].Code; }      // bande du VFO réglé : celui que la touche change
            string cm = St(rid); if (rid == "md0" && Rig.Def != null && Rig.Def.Fk == "g90" && Rig.G90Data) { if (cm == "01") return "D1"; if (cm == "00") return "D0"; }   // G90 : USB / LSB en mode données
            return cm;
        }
        protected override void Draw(Graphics g)
        {
            g.Clear(Parent != null ? Parent.BackColor : T.Panel); Lay(); Item[] it = Def.ItemList; string act = ActiveCode(); Color acc = Accent(T.Amber); float k = T.Scale;
            using (StringFormat sf = T.Center())
                for (int i = 0; i < it.Length; i++)
                {
                    Rectangle c = cells[i]; bool on = act != null && it[i].Match(act); bool hot = i == hotI;
                    RectangleF r = new RectangleF(c.X + 0.5f, c.Y + 0.5f, c.Width - 1, c.Height - 1);
                    Color top = on ? ControlPaint.Light(T.OnBg, 0.12f) : Color.FromArgb(46, 55, 70), bot = on ? T.OnBg : Color.FromArgb(28, 34, 45);
                    { Color? uo = T.Hex(Def.ColOn), uf = T.Hex(Def.ColOff); if (on && uo.HasValue) { top = ControlPaint.Light(uo.Value, 0.12f); bot = uo.Value; } else if (!on && uf.HasValue) { top = ControlPaint.Light(uf.Value, 0.12f); bot = uf.Value; } }
                    if (hot) { top = ControlPaint.Light(top, 0.15f); bot = ControlPaint.Light(bot, 0.1f); }
                    using (GraphicsPath p = T.Round(r, 4 * k))
                    {
                        using (LinearGradientBrush b = new LinearGradientBrush(r, top, bot, 90f)) g.FillPath(b, p);
                        using (Pen pen = new Pen(on ? acc : T.Edge, on ? 1.6f : 1f)) g.DrawPath(pen, p);
                    }
                    using (Brush b = new SolidBrush(on ? acc : Color.FromArgb(196, 208, 222))) g.DrawString(it[i].Label, T.Fn("Segoe UI Semibold", FS(9f)), b, r, sf);
                    if (lockedCells.Contains(it[i].Code)) using (GraphicsPath lp = T.Round(r, 4 * k)) { using (Brush vb = new SolidBrush(Color.FromArgb(VeilAlpha, T.Veil))) g.FillPath(vb, lp); using (Pen lpn = new Pen(T.Lock, 2f)) g.DrawPath(lpn, lp); }
                }
        }
    }

    // ------------------------------------------------------------------ potentiomètre
    public class HKnob : HW
    {
        int val, dragY, dragV; bool dragging;
        int calVer = -1;
        string mk = "";
        public override void Sync() { string mkNow = Ready && (MeterCal.IsWidth(Def) || MeterCal.IsShift(Def)) ? MeterCal.ModeKind(Rig.Def, Def, Rig) : ""; if (mkNow != mk) { mk = mkNow; Invalidate(); } if (calVer != MeterCal.Ver) { calVer = MeterCal.Ver; Invalidate(); } if (dragging || !Ready) return; if (Ftdx10Clar) { int cv = Def.Id == "clartxk" ? Rig.ClarTx : Rig.ClarRx; if (cv != val) { val = cv; Invalidate(); } return; } string s = St(Def.Id); if (s == null && Def.Id == "clarf") s = "0"; int v; if (s != null && int.TryParse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out v)) { v = ClarShown(v); if (Def.Mid != int.MinValue && v < 2) v = Def.Mid; if (v != val) { val = v; Invalidate(); } } }
        int Mx { get { return Rig != null && Rig.Def != null ? MeterCal.KnobMax(Rig.Def, Def) : Def.Max; } }   // pleine échelle du bouton (étalonnage RF PWR : valeur du poste correspondant à la puissance max)
        int Clamp(int v) { int mx = Mx; if (v < Def.Min) v = Def.Min; if (v > mx) v = mx; int st = Math.Max(1, Def.Step); if (st > 1) v = (int)Math.Round(v / (double)st) * st; if (v < Def.Min) v = Def.Min; if (v > mx) v = mx; return v; }
        // FTdx10 : un seul décalage de clarifier dans le poste, commun à RX et TX. CLAR RX et CLAR TX ne bougent pas ensemble : chaque bouton n'affiche le décalage que si son clarifier est actif,
        // et tourner l'un active son clarifier et coupe l'autre.
        bool Ftdx10Clar { get { return (Def.Id == "clar" || Def.Id == "clartxk") && Rig != null && Rig.Def != null && Rig.Def.Fk == "ftdx10"; } }
        bool FlagOn(string id) { Ctl c = Rig.Def.Find(id); return c != null && Rig.IsOn(c); }
        int ClarShown(int v) { if (!Ftdx10Clar) return v; bool rx = FlagOn("clarrx"), tx = FlagOn("clartx"); return Def.Id == "clartxk" ? (tx ? v : 0) : (tx && !rx ? 0 : v); }
        void ClarFlags()
        {
            Ctl rx = Rig.Def.Find("clarrx"), tx = Rig.Def.Find("clartx"); if (rx == null || tx == null) return; bool rxOn = Rig.IsOn(rx), txOn = Rig.IsOn(tx);
            if (Def.Id == "clartxk") { if (!txOn) Rig.Set(tx, tx.OnSend); if (rxOn) Rig.Set(rx, rx.OffSend); } else { if (!rxOn) Rig.Set(rx, rx.OnSend); if (txOn) Rig.Set(tx, tx.OffSend); }
        }
        void User(int v) { v = Clamp(v); if (v == val) return; AfMute.Forget(Rig, Def.Id); val = v; Invalidate(); if (Ready) { if (Ftdx10Clar) Rig.ClarMove(Def.Id == "clartxk", v); else Rig.Set(Def, v.ToString()); } }
        internal int Now { get { return val; } }
        internal static int NotchOf(Ctl c, int max) { int st = Math.Max(1, c.Step); return Math.Max(1, (int)Math.Round((max - c.Min) * WheelPct / 100.0 / st)) * st; }      // un cran de molette : un nombre entier de pas du poste, pour qu'un cran en arrière ramène à la valeur de départ
        internal void Notch(int dir) { User(val + dir * (Fine ? Math.Max(1, Def.Step) : NotchOf(Def, Mx))); }      // navigation vocale au clavier
        protected override void Down(MouseEventArgs e) { Focus(); if (e.Button == MouseButtons.Left) { dragging = true; dragY = e.Y; dragV = val; Capture = true; } }
        bool Fine { get { return (Def.Id == "clar" || Def.Id == "clartxk" || Def.Id == "clarf") && Def.Fmt == "hz" && Def.Step >= 1; } }   // CLAR : un cran de souris (3 pixels, 1 cran de molette) = un pas de 10 Hz
        protected override void Moving(MouseEventArgs e)
        {
            if (!dragging) return; if (Fine) { int nst = (int)((dragY - e.Y) / (((Control.ModifierKeys & Keys.Shift) != 0 ? 12.0 : 3.0) * T.Scale)); User(dragV + nst * Math.Max(1, Def.Step)); return; } double sens = (Control.ModifierKeys & Keys.Shift) != 0 ? 0.25 : 1.0;
            User(dragV + (int)((dragY - e.Y) * sens * (Mx - Def.Min) / (150.0 * T.Scale)));
        }
        protected override void Up(MouseEventArgs e) { bool click = dragging && e.Button == MouseButtons.Left && val == dragV && Math.Abs(e.Y - dragY) < 3 * T.Scale; dragging = false; Capture = false; if (click && Ready && AfMute.IsVolume(Def.Id)) AfMute.Toggle(Rig, Def.Id); }
        protected override void DblClick(MouseEventArgs e) { if (Def.Mid != int.MinValue) User(Def.Mid); else if (Def.Min < 0 && Def.Max > 0) User(0); }
        int lastWh, fastWh;   // molette rapide sur CLAR : le pas passe à 100 Hz, il revient à 10 Hz dès que la molette ralentit
        protected override void Wheel(MouseEventArgs e) { if (Fine) { int now = Environment.TickCount; fastWh = now - lastWh < 150 ? fastWh + 1 : 0; lastWh = now; int st = fastWh >= 2 ? Math.Max(100, Def.Step) : Math.Max(1, Def.Step); User(val + (e.Delta > 0 ? 1 : -1) * st); return; } int s = NotchOf(Def, Mx); if ((Control.ModifierKeys & Keys.Shift) != 0) s = Math.Max(Math.Max(1, Def.Step), s / 4); User(val + (e.Delta > 0 ? s : -s)); }
        protected override void Draw(Graphics g)
        {
            g.Clear(Parent != null ? Parent.BackColor : T.Panel); float k = T.Scale;
            float fp = Math.Max(40, Math.Min(300, Def.FontPct)) / 100f, lh = 14 * k * fp;      // texte agrandi : les deux lignes du bas prennent plus de place
            float d = Math.Max(10f, Math.Min(Width - 8 * k, Height - 4 * k - 2 * lh)); float cx = Width / 2f, cy = 6 * k + d / 2f;
            RectangleF r = new RectangleF(cx - d / 2, cy - d / 2, d, d); Color acc = Accent(T.Cyan);
            using (Brush b = new SolidBrush(Color.FromArgb(18, 22, 30))) g.FillEllipse(b, r.X + 3 * k, r.Y + 3 * k, d - 6 * k, d - 6 * k);
            RectangleF ar = new RectangleF(r.X + 1.5f * k, r.Y + 1.5f * k, d - 3 * k, d - 3 * k);
            using (Pen p = new Pen(Color.FromArgb(52, 62, 78), 4f * k)) { p.StartCap = LineCap.Round; p.EndCap = LineCap.Round; g.DrawArc(p, ar, 135, 270); }
            int mxd = Mx; bool hasMid = Def.Mid != int.MinValue && Def.Mid > Def.Min && Def.Mid < mxd; double t = hasMid ? (val <= Def.Mid ? 0.5 * Math.Max(0, val - Def.Min) / (double)(Def.Mid - Def.Min) : 0.5 + 0.5 * Math.Min(val - Def.Mid, mxd - Def.Mid) / (double)(mxd - Def.Mid)) : mxd > Def.Min ? Math.Max(0, Math.Min(1, (val - Def.Min) / (double)(mxd - Def.Min))) : 0; bool center = hasMid || (Def.Min < 0 && Def.Max > 0);
            using (Pen p = new Pen(acc, 4f * k))
            {
                p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                if (center) { float sw = (float)((t - 0.5) * 270); if (Math.Abs(sw) > 0.5) g.DrawArc(p, ar, 270, sw); }
                else if (t > 0.002) g.DrawArc(p, ar, 135, (float)(270 * t));
            }
            double ang = (135 + 270 * t) * Math.PI / 180.0; float rr = d / 2 - 6 * k;
            if (Look.On(this)) { Look.Knob(g, cx, cy, d, 135 + 270 * t, k); } else
            using (Pen p = new Pen(T.Text, 2f * k)) { p.EndCap = LineCap.Round; g.DrawLine(p, cx + (float)Math.Cos(ang) * (rr * 0.3f), cy + (float)Math.Sin(ang) * (rr * 0.3f), cx + (float)Math.Cos(ang) * rr, cy + (float)Math.Sin(ang) * rr); }
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center; bool have = Ready && (St(Def.Id) != null || Def.Id == "clarf");
                using (Brush b = new SolidBrush(have ? T.Text : T.Dim)) g.DrawString(have ? (AfMute.Is(Rig, Def.Id) ? "MUTE" : FmtVal(Def, val, Rig)) : "—", T.Fn("Segoe UI Semibold", FS(8.5f)), b, new RectangleF(0, Height - 2 * lh, Width, lh), sf);
                using (Brush b = new SolidBrush(T.Dim)) g.DrawString(Def.Label, T.Fn("Segoe UI", FS(7.5f)), b, new RectangleF(0, Height - lh, Width, lh), sf);
            }
        }
    }

    // ------------------------------------------------------------------ bargraphe
    public class HMeter : HW
    {
        double val, peak; int peakTick; int shown = -1; string txt = ""; Sc sc; int scVer = -1;
        // ROS : moyenne glissante (~0,7 s) des lectures valides (puissance présente) pour éviter les sauts ; une première diode reste allumée en émission quand le ROS est à 1
        double avg; bool avgOn, swrRead; int avgT; System.Windows.Forms.Timer smT;
        double F(double x) { return sc != null ? sc.Frac(x) : x / Math.Max(1, Def.Max); }
        public static int HoldMs { get { return Math.Max(500, Math.Min(20000, Cfg.GetInt("meter.hold", 10000))); } }
        static readonly string[] sT = { "1", "3", "5", "7", "9", "+20", "+40", "+60" }; static readonly double[] sP = { 0.07, 0.19, 0.31, 0.43, 0.5, 0.67, 0.83, 1.0 };
        public override void Sync()
        {
            if (!Ready) return; string s = St(Def.Id); int v = 0; if (s != null) int.TryParse(s, out v); if (Def.TxOnly && !Rig.Tx) v = 0; if ((Def.Id == "sm" || Def.Fn == "sm") && Def.Fmt == "s" && Rig.Tx && Rig.Def.Find("po") != null) v = 0;   // en émission le S-mètre principal ne reçoit plus : il retombe à zéro (comme le S sub)
            double nv = Math.Max(0, Math.Min(Def.Max, v)); int tick = Environment.TickCount;
            if (Def.Id == "swr")
            {
                if (smT == null) { smT = new System.Windows.Forms.Timer(); smT.Interval = 80; smT.Tick += delegate { if (!IsDisposed && Ready) Sync(); }; Disposed += delegate { smT.Stop(); smT.Dispose(); }; smT.Start(); }
                swrRead = s != null;
                if (!Rig.Tx) { avgOn = false; avg = 0; nv = 0; v = 0; }
                else
                {
                    double dt = avgOn ? Math.Min(1000, unchecked(tick - avgT)) : 1000; avgT = tick; avgOn = true;
                    string ps = St("po"); Ctl pc = Rig.Def.Find("po"); int pv; bool valid = ps == null || pc == null || (int.TryParse(ps, out pv) && pv > Math.Max(2, pc.Max * 0.03));   // pas de puissance (creux de la voix) : lecture sans valeur, la moyenne est conservée
                    if (valid) avg += (nv - avg) * (1 - Math.Exp(-dt / 700.0)); nv = avg; v = (int)Math.Round(avg);
                }
            }
            if (nv >= peak) { peak = nv; peakTick = tick; } else if (tick - peakTick > HoldMs) peak = Math.Max(nv, peak - Def.Max * 0.02);
            if (Math.Abs(nv - val) > 0.01 || peak != nv || v != shown || scVer != MeterCal.Ver) { scVer = MeterCal.Ver; sc = Rig != null ? MeterCal.Scale(Rig.Def, Def) : null; val = nv; shown = v; txt = Text2(peak > nv + 0.01 && Def.Id != "swr" ? (int)Math.Round(peak) : v); Invalidate(); }
        }
        string Text2(int v)
        {
            if (sc != null) return sc.Text(v);
            if (Def.Fmt == "s") { double f = v / (double)Def.Max; if (f <= 0.5) return "S" + (int)Math.Round(f / 0.5 * 9); return "S9+" + (int)Math.Round((f - 0.5) / 0.5 * 60); }
            return Def.Max > 0 ? (int)Math.Round(v * 100.0 / Def.Max) + "%" : v.ToString();
        }
        // ----- aiguille (clic droit : barres <-> aiguille, mémorisé par vumètre)
        public bool Analog; bool anInit;
        protected override void Up(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Right || Rig == null || Rig.Def == null) return;
            if (Rig.Def.Fk == "g90") return;   // G90 : pas de clic droit sur les vumètres
            if (BigMeterCfg.Applies(Rig.Def)) { BigMeterCfg.Toggle(Rig.Def); return; }   // les vumètres recouverts par le grand S-mètre sont remplacés par lui
            Analog = !Analog; if (Def.Look != 0) Def.Look = Analog ? 2 : 1; Cfg.SetBool("analog." + Rig.Def.Key + "." + Def.Id, Analog); Cfg.Save(); Invalidate();
        }
        void DrawAnalog(Graphics g, string[] tt, double[] tp)
        {
            float k = T.Scale; RectangleF box = new RectangleF(0.5f, 1.5f, Width - 2, Height - 3);
            using (GraphicsPath bp = T.Round(box, 4 * k)) { using (Brush b = new SolidBrush(Color.FromArgb(6, 8, 12))) g.FillPath(b, bp); using (Pen p = new Pen(T.Edge)) g.DrawPath(p, bp); g.SetClip(bp); }
            float lw = 46 * k, tw = 58 * k; float x0 = lw, wA = Width - lw - tw; if (wA < 20) { g.ResetClip(); return; }
            float apexY = Math.Min(Height * 0.42f, 16 * k) + 1.5f; float sag = Math.Max(2f, (Height - apexY - 4 * k) * 0.55f);
            double th = Math.Max(0.06, Math.Min(0.5, 2 * Math.Atan(2 * sag / wA))); float R = (wA / 2) / (float)Math.Sin(th); float cx = x0 + wA / 2, py = apexY + R;
            Func<float, double, PointF> P = delegate(float r, double a) { return new PointF(cx + r * (float)Math.Sin(a), py - r * (float)Math.Cos(a)); };
            double hotF = sc != null ? (sc.NoHot ? 2.0 : sc.Hot) : Def.Fmt == "s" ? 0.5 : 0.8; float a0 = (float)(-90 - th * 180 / Math.PI), sw = (float)(2 * th * 180 / Math.PI); RectangleF rc = new RectangleF(cx - R, py - R, 2 * R, 2 * R);
            using (Pen p = new Pen(sc != null && sc.BlueRed ? T.Blue : Color.FromArgb(235, 235, 235), Math.Max(1f, 1.6f * k))) g.DrawArc(p, rc, a0, (float)(sw * Math.Min(1.0, hotF)));
            using (Pen p = new Pen(T.Red, Math.Max(1.5f, 2.6f * k))) g.DrawArc(p, rc, a0 + (float)(sw * Math.Min(1.0, hotF)), (float)(sw * Math.Max(0.0, 1 - hotF)));
            double prev = 0;
            for (int i = 0; i <= tt.Length; i++)
            {
                double cu = i < tt.Length ? tp[i] : 1.0;
                for (int q = 1; q < 5; q++) { double f = prev + (cu - prev) * q / 5.0; double a = -th + 2 * th * f; using (Pen p = new Pen(f > hotF ? T.Red : Color.FromArgb(200, 200, 200), 1f)) g.DrawLine(p, P(R, a), P(R + 2.5f * k, a)); }
                prev = cu;
            }
            for (int i = 0; i < tt.Length; i++)
            {
                double a = -th + 2 * th * tp[i]; Color c = tp[i] > hotF ? T.Red : Color.FromArgb(235, 235, 235);
                using (Pen p = new Pen(c, Math.Max(1f, 1.4f * k))) g.DrawLine(p, P(R, a), P(R + 5 * k, a));
                PointF pt = P(R + 6 * k, a); SizeF sz = g.MeasureString(tt[i], T.Fn("Segoe UI", 6.5f)); using (Brush b = new SolidBrush(c)) g.DrawString(tt[i], T.Fn("Segoe UI", 6.5f), b, pt.X - sz.Width / 2 + 1, pt.Y - sz.Height + 1);
            }
            double fr = Math.Max(0, Math.Min(1, F(val))), ang = -th + 2 * th * fr;
            if (!(Def.TxOnly && !(Ready && Rig.Tx))) { double pf = Math.Max(0, Math.Min(1, F(peak))), pa = -th + 2 * th * pf; if (pf > fr + 0.02) using (Pen p = new Pen(T.Red, Math.Max(1f, 1.6f * k))) g.DrawLine(p, P(R - 6 * k, pa), P(R + 2 * k, pa)); }
            double ca = Math.Cos(ang); float r0 = (float)((py - (Height - 3 * k)) / Math.Max(0.2, ca));
            using (Pen p = new Pen(Color.White, Math.Max(1.5f, 2f * k))) { p.StartCap = LineCap.Round; p.EndCap = LineCap.Round; g.DrawLine(p, P(r0, ang), P(R + 3 * k, ang)); }
            g.ResetClip(); bool dim = Def.TxOnly && !(Ready && Rig.Tx);
            using (Brush b = new SolidBrush(T.Dim)) g.DrawString(Def.Label, T.Fn("Segoe UI Semibold", FS(8f)), b, 4 * k, 2 * k);
            using (StringFormat sf = new StringFormat()) { sf.Alignment = StringAlignment.Far; sf.LineAlignment = StringAlignment.Center; using (Brush b = new SolidBrush(dim ? T.Dim : T.Text)) g.DrawString(dim ? "—" : txt, T.Fn("Segoe UI Semibold", FS(8.5f)), b, new RectangleF(Width - tw - 2, 0, tw, Height), sf); }
        }
        protected override void Draw(Graphics g)
        {
            g.Clear(Parent != null ? Parent.BackColor : T.Panel);
            if (!anInit && Rig != null && Rig.Def != null) { anInit = true; Analog = Def.Look != 0 ? Def.Look == 2 : !BigMeterCfg.Applies(Rig.Def) && Cfg.GetBool("analog." + Rig.Def.Key + "." + Def.Id, Cfg.GetBool("analog.all", false)); }   // avec le grand S-mètre, les barres restent des barres (anciens réglages « aiguille » ignorés)
            if (Def.Look != 0) Analog = Def.Look == 2;
            if (sc == null && Rig != null && scVer != MeterCal.Ver) { scVer = MeterCal.Ver; sc = MeterCal.Scale(Rig.Def, Def); }
            if (Analog) { DrawAnalog(g, sc != null ? sc.Ticks : Def.Fmt == "s" ? sT : new string[] { "0", "25", "50", "75", "100" }, sc != null ? sc.Pos : Def.Fmt == "s" ? sP : new double[] { 0, 0.25, 0.5, 0.75, 1 }); return; }
            float k = T.Scale; int tw = (int)(60 * k), lw = (int)(70 * k);
            Rectangle bar = new Rectangle(lw, (int)(3 * k), Width - lw - tw - (int)(4 * k), (int)(Math.Min(14, Height * 0.42f) * k) + 4);
            bool tx = Ready && Rig.Tx; bool dim = Def.TxOnly && !tx;
            using (Brush b = new SolidBrush(T.Dim)) g.DrawString(Def.Label, T.Fn("Segoe UI Semibold", FS(8f)), b, 0, 2 * k);
            using (Brush b = new SolidBrush(Color.FromArgb(8, 10, 14))) g.FillRectangle(b, bar);
            int seg = Math.Max(3, (int)(4 * k)), gap = Math.Max(1, (int)k); int n = Math.Max(1, bar.Width / (seg + gap)); double frac = F(val); int lit = (int)Math.Round(frac * n); if (Def.Id == "swr" && tx && swrRead && lit < 1) lit = 1;   // ROS à 1 : la première diode s'allume, la mesure est bien faite
            Color cool = Def.Accent == "blue" ? T.Blue : T.Green;
            for (int i = 0; i < n; i++)
            {
                double p = (i + 0.5) / n; Color c = (Def.Fmt == "s" ? p > 0.5 : p > 0.8) ? (p > 0.9 ? T.Red : T.Amber) : cool; if (Def.Fmt == "s" && p > 0.5) c = p > 0.84 ? T.Red : T.Amber;
                if (sc != null) { c = sc.NoHot || p <= sc.Hot ? (sc.BlueRed ? T.Blue : cool) : (sc.BlueRed || p > 0.9 ? T.Red : T.Amber); }
                if (i >= lit) c = Color.FromArgb(34, c); using (Brush b = new SolidBrush(c)) g.FillRectangle(b, bar.X + i * (seg + gap), bar.Y + 1, seg, bar.Height - 2);
            }
            if (!dim) { int px = bar.X + (int)(Math.Max(0, Math.Min(1, F(peak))) * (bar.Width - 2)); using (Pen p = new Pen(Color.FromArgb(220, 255, 255, 255))) g.DrawLine(p, px, bar.Y, px, bar.Bottom); }
            string[] tt = sc != null ? sc.Ticks : Def.Fmt == "s" ? sT : new string[] { "0", "25", "50", "75", "100" }; double[] tp = sc != null ? sc.Pos : Def.Fmt == "s" ? sP : new double[] { 0, 0.25, 0.5, 0.75, 1 };
            for (int i = 0; i < tt.Length; i++)
            {
                int x = bar.X + (int)(tp[i] * (bar.Width - 1)); using (Pen p = new Pen(T.Edge)) g.DrawLine(p, x, bar.Bottom, x, bar.Bottom + 2);
                SizeF sz = g.MeasureString(tt[i], T.Fn("Segoe UI", 6.5f)); using (Brush b = new SolidBrush(T.Dim)) g.DrawString(tt[i], T.Fn("Segoe UI", 6.5f), b, x - sz.Width / 2 + 1, bar.Bottom + 1);
            }
            using (StringFormat sf = new StringFormat()) { sf.Alignment = StringAlignment.Far; using (Brush b = new SolidBrush(dim ? T.Dim : T.Text)) g.DrawString(dim ? "—" : txt, T.Fn("Segoe UI Semibold", FS(8.5f)), b, new RectangleF(Width - tw - 2, 1, tw, 16 * k), sf); }
        }
    }

    // ------------------------------------------------------------------ afficheur de fréquence
    public class HFreq : HW
    {
        string Fid { get { string id = Def.Share.Length > 0 ? Def.Share : Def.Id; if (id == "fa" && PortableB) return "fb"; return id; } }
        // poste Portable : un seul afficheur (VFO A) ; quand le VFO B est réglé (touche B, VS = 1, SUB d'un Icom) il montre la fréquence du VFO B
        static bool Single(Rig r) { if (r == null || r.Def == null || !Radios.IsPortable(r.Def.Key)) return false; Ctl b = r.Def.Find("fb"); return b != null && b.Removed; }
        bool PortableB { get { if (!Single(Rig)) return false; if (Rig.Def.Fk == "g90") return Rig.G90B; Ctl t = Rig.TuneFreq; return t != null && t.Id == "fb"; } }      // fenêtre VFO ajoutée : elle reprend un VFO existant (fa / fb)
        long freq; string mode = "", subS = ""; double subV; bool sel, tx; int hover = -1; Font fd;
        Rectangle[] cell = new Rectangle[9]; float drop, modeW, modeK;      // drop : de combien les chiffres descendent pour laisser sa place à l'indication du mode ; modeW : largeur de la plus longue indication de mode du poste
        int N { get { return Rig != null && Rig.Def != null && Rig.Def.MaxFreq >= 100000000 ? 9 : 8; } }          // 9 chiffres dès que le poste monte au-delà de 100 MHz (144 / 430 MHz)
        long PlaceAt(int i) { long p = 1; for (int q = 0; q < N - 1 - i; q++) p *= 10; return p; }
        public override void Sync()
        {
            if (!Ready) return; bool g90 = Rig.Def.Fk == "g90" && (Fid == "fa" || Fid == "fb"); int bi = Fid == "fa" ? 0 : 1, selI = Rig.G90B ? 1 : 0; string s = St(Rig.Vfo(Fid)); long f = 0; if (s != null) long.TryParse(s, out f);   // G90 : la case A montre toujours le VFO A, la case B le VFO B
            string m = ""; Ctl mc = Rig.Def.Find(Def.Ref); string mv = St(Def.Ref); if (mc != null && mv != null) foreach (Item it in mc.ItemList) if (it.Match(mv)) m = it.Label;
            if (Rig.Def.Fk == "g90" && (Fid == "fa" || Fid == "fb") && mc != null)
            {   // G90 : chaque VFO garde son propre mode ; le mode du VFO non sélectionné est celui mémorisé (le poste ne le donne pas) ; sauvegardé dans settings.ini
                for (int q = 0; q < 2; q++) if (string.IsNullOrEmpty(Rig.G90Modes[q])) { string sv0 = Cfg.Get(q == 0 ? "g90.modeA" : "g90.modeB", ""); if (sv0.Length > 0) Rig.G90Modes[q] = sv0; }
                bool settle = unchecked(Environment.TickCount - Rig.G90SwapTick) <= 2500; string code = mv;
                if (bi == selI) { if (!settle && mv != null && Rig.G90Modes[selI] != mv) { Rig.G90Modes[selI] = mv; Cfg.Set(selI == 0 ? "g90.modeA" : "g90.modeB", mv); Cfg.Save(); } else if (settle && !string.IsNullOrEmpty(Rig.G90Modes[selI])) code = Rig.G90Modes[selI]; }
                else code = Rig.G90Modes[bi];
                m = ""; if (!string.IsNullOrEmpty(code)) foreach (Item it in mc.ItemList) if (it.Match(code)) m = it.Label;
            }
            // cadre jaune : le VFO que règle la molette ; rouge en émission : le VFO qui émet quand le poste le dit (FT), sinon le VFO en service. Un clic dans une fenêtre déplace le jaune, jamais le rouge
            string id = Fid, tv = (id == "fa" || id == "fb") && !Single(Rig) ? Rig.TxVfo : null; Ctl tf = Rig.TuneFreq, af = Rig.ActiveFreq; bool sl = g90 ? bi == selI : tf != null && tf.Id == id, t = Rig.Tx && (g90 ? sl : tv != null ? (tv == "1") == (id == "fb") : af != null && af.Id == id);
            double sv = 0; { string sx = Fid == "fb" ? St("sm1") : null; int svi; Ctl sc1 = Rig.Def.Find("sm1"); if (sx != null && sc1 != null && int.TryParse(sx, out svi)) sv = Math.Max(0, Math.Min(1, svi / (double)(sc1.Max > 0 ? sc1.Max : 255))); } string ss = Fid == "fb" && BigMeterCfg.On(Rig.Def) && Rig.Def.Find("sm1") != null ? BigMeterCfg.SText(Rig, "sm1") : ""; if (f != freq || m != mode || sl != sel || t != tx || ss != subS || Math.Abs(sv - subV) > 0.004) { freq = f; mode = m; sel = sl; tx = t; subS = ss; subV = sv; Invalidate(); }
        }
        void Calc(Graphics g = null)
        {
            float k = T.Scale; if (g != null && modeK != k && Rig != null && Rig.Def != null)
            {   // mesurée une fois par échelle, sur tous les modes du poste : la place des chiffres ne dépend pas du mode affiché
                modeK = k; modeW = 0; Ctl mc = Rig.Def.Find(Def.Ref); if (mc != null) foreach (Item it in mc.ItemList) if (!string.IsNullOrEmpty(it.Label)) modeW = Math.Max(modeW, g.MeasureString(it.Label, T.Fn("Segoe UI Semibold", 11f), 10000, StringFormat.GenericTypographic).Width);
            }
            float fsz = Math.Max(14, Math.Min(Height * 0.60f, (Width - 24 * k) / (N == 9 ? 5.7f : 5.1f)));
            if (fd == null || Math.Abs(fd.Size - fsz) > 0.5f) { if (fd != null) fd.Dispose(); fd = new Font("Consolas", fsz, FontStyle.Bold, GraphicsUnit.Pixel); }
            float dw = fsz * 0.56f, dotw = fsz * 0.30f, total = dw * N + dotw * 2, x = Width - total - 12 * k; if (x < 6) x = 6; bool bare0 = Def.Fn == "bare"; float y = bare0 ? Height * 0.10f : Height * 0.24f, h = bare0 ? Height * 0.80f : Height * 0.70f;
            // afficheur étroit (faces Portable, second VFO de quelques faces) : les chiffres passent sous l'indication du mode ; ils descendent juste assez pour ne pas la toucher, sans sortir du cadre
            float mid = y + h / 2, top = mid - 0.37f * fsz; drop = 0; if (!bare0 && modeW > 0 && top < 48 * k && x < 13 * k + modeW) { drop = Math.Max(0, Math.Min(50 * k - top, Height - 6 * k - (mid + 0.26f * fsz))); y += 2 * drop; h = Math.Max(4, h - 2 * drop); }
            for (int i = 0; i < N; i++) { cell[i] = new Rectangle((int)x, (int)y, (int)dw, (int)h); x += dw; if (i < N - 1 && (N - 1 - i) % 3 == 0) x += dotw; }
        }
        protected override void Draw(Graphics g)
        {
            g.Clear(Parent != null ? Parent.BackColor : T.Panel); Calc(g); string lab = Def.Label; if (PortableB) { string lb = lab.Replace("VFO-A", "VFO-B").Replace("VFO A", "VFO B"); lab = lb != lab ? lb : Rig.Def.Find("fb").Label; } if (Rig != null && Rig.Def != null && Rig.Def.Fk == "g90" && (Fid == "fa" || Fid == "fb")) lab = Fid == "fa" ? "VFO A" : "VFO B"; Color acc = Accent(T.Amber); float k = T.Scale; if (sel && Rig != null && Rig.Def != null && (Fid == "fa" || Fid == "fb")) acc = T.Amber;   // le VFO sélectionné, A ou B, est toujours cerclé de jaune (tous les postes)
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 2, Height - 2); Color border = tx ? T.Red : (sel ? acc : T.Edge); bool oled = Def.Fmt == "oled"; if (oled) border = tx ? T.Red : Color.FromArgb(sel ? 200 : 120, 90, 30);
            using (GraphicsPath p = T.Round(r, 8 * k))
            {
                if (oled) { using (Brush b = new SolidBrush(Color.FromArgb(3, 3, 4))) g.FillPath(b, p); } else using (LinearGradientBrush b = new LinearGradientBrush(r, Color.FromArgb(10, 13, 18), Color.FromArgb(20, 26, 36), 90f)) g.FillPath(b, p);
                using (Pen pen = new Pen(border, sel || tx ? 2f : 1f)) g.DrawPath(pen, p);
            }
            bool bare = Def.Fn == "bare"; if (!bare) using (Brush b = new SolidBrush(sel ? acc : T.Dim)) g.DrawString(lab, T.Fn("Segoe UI Semibold", 10f), b, 10 * k, 6 * k);
            if (!bare && subS.Length > 0) { float lw0 = g.MeasureString(lab, T.Fn("Segoe UI Semibold", 10f)).Width; using (Brush yb = new SolidBrush(T.SVal)) g.DrawString(subS, T.Fn("Segoe UI Semibold", 10f), yb, 10 * k + lw0 + 6 * k, 6 * k); }
            if (!bare && subS.Length > 0)
            {
                Font sf0 = T.Fn("Segoe UI Semibold", 10f); float x1 = 10 * k + g.MeasureString(Def.Label, sf0).Width + 6 * k + g.MeasureString("S9+60dB", sf0).Width + 22 * k, x2 = Width - 26 * k - 40 * k; float bh = Math.Max(6f, sf0.Height - 6 * k);
                if (x2 - x1 > 20 * k)
                {
                    RectangleF br = new RectangleF(x1, 9 * k, x2 - x1, bh); int seg = Math.Max(3, (int)(4 * k)), gp = Math.Max(1, (int)k), nn = Math.Max(1, (int)(br.Width / (seg + gp))), lit = (int)Math.Round(subV * nn);
                    using (Brush bb = new SolidBrush(Color.FromArgb(8, 10, 14))) g.FillRectangle(bb, br);
                    for (int q = 0; q < nn; q++) { double pp = (q + 0.5) / nn; Color cc = pp > 0.5 ? (pp > 0.84 ? T.Red : T.Amber) : T.Blue; if (q >= lit) cc = Color.FromArgb(34, cc); using (Brush bb = new SolidBrush(cc)) g.FillRectangle(bb, br.X + q * (seg + gp), br.Y + 1, seg, br.Height - 2); }
                }
            }
            if (!bare) using (Brush b = new SolidBrush(tx ? T.Red : T.Cyan)) g.DrawString(mode, T.Fn("Segoe UI Semibold", 11f), b, 10 * k, 28 * k);
            bool have = Ready && St(Rig.Vfo(Fid)) != null; string s = have ? freq.ToString().PadLeft(N) : new string(' ', N); bool lead = true;
            Color on = tx ? Color.FromArgb(255, 110, 100) : (sel ? Color.FromArgb(255, 226, 150) : Color.FromArgb(190, 205, 220)); if (oled && !tx) on = sel ? Color.FromArgb(255, 200, 80) : Color.FromArgb(200, 150, 60); if (bare && !tx) on = Color.FromArgb(125, 225, 255);
            for (int i = 0; i < N; i++)
            {
                char c = s[i]; if (c != ' ' && c != '0') lead = false; else if (c == '0' && i >= N - 6 && lead) lead = false; bool dim = c == ' ' || (c == '0' && lead);
                if (i == hover) using (Brush hb = new SolidBrush(Color.FromArgb(40, 255, 255, 255))) g.FillRectangle(hb, cell[i]);
                if (!dim) using (Brush b = new SolidBrush(on)) using (StringFormat sf = T.Center()) g.DrawString(c == ' ' ? "8" : c.ToString(), fd, b, new RectangleF(cell[i].X - 4, cell[i].Y - drop, cell[i].Width + 8, cell[i].Height + 2 * drop), sf);
                if (i < N - 1 && (N - 1 - i) % 3 == 0) { int dx = cell[i].Right + (int)(fd.Size * 0.12f); using (Brush b = new SolidBrush(dim ? Color.FromArgb(50, 60, 74) : on)) g.FillRectangle(b, dx, cell[i].Bottom - (int)(fd.Size * 0.14f), Math.Max(3, (int)(fd.Size * 0.08f)), Math.Max(3, (int)(fd.Size * 0.08f))); }
            }
            if (!bare) using (Brush b = new SolidBrush(T.Dim)) g.DrawString("Hz", T.Fn("Segoe UI Semibold", 9f), b, Width - 26 * k, 6 * k);
        }
        int Hit(Point p) { for (int i = 0; i < N; i++) { Rectangle c = cell[i]; c.Inflate(2, 0); if (c.Contains(p)) return i; } return -1; }
        protected override void Moving(MouseEventArgs e) { int h = Hit(e.Location); if (h != hover) { hover = h; Invalidate(); } Cursor = h >= 0 ? Cursors.SizeNS : Cursors.Default; }
        protected override void Leaving() { hover = -1; Invalidate(); }
        protected override void Down(MouseEventArgs e)
        {
            if (e.Clicks <= 1) before = 0; if (!Ready) return; if (Rig.Def.Fk == "g90" && e.Button == MouseButtons.Left && (Fid == "fa" || Fid == "fb")) { int bi2 = Fid == "fa" ? 0 : 1; if (bi2 != (Rig.G90B ? 1 : 0)) { Rig.Raw(bi2 == 0 ? "0700;" : "0701;"); Rig.G90B = bi2 == 1; Rig.G90SwapTick = Environment.TickCount; Invalidate(); return; } }   // G90 : un clic dans la case du VFO l'active
            string id = Fid; Ctl vs = Rig.Def.Find("vs") ?? VoiceOrders.VfoCtl(Rig.Def), tf = Rig.TuneFreq;      // un clic qui change de VFO ne fait que changer de VFO (sinon le chiffre cliqué était aussi incrémenté : saut de fréquence)
            if (vs != null) { if (Rig.VsNow() != (id == "fa" ? "0" : "1")) { Rig.Set(vs, id == "fa" ? "0" : "1"); if (e.Button == MouseButtons.Left) return; } }
            else if (Rig.Def.Fk != "g90" && Rig.GetL(id) > 0 && (tf == null || tf.Id != id)) { Rig.Pick(id); if (e.Button == MouseButtons.Left) return; }      // poste sans commande pour changer de VFO : la molette règle ce VFO, le poste reste où il est
            int h = Hit(e.Location); if (h >= 0 && e.Button == MouseButtons.Left) { if (e.Clicks > 1) return; before = freq; Bump(h, e.Y < cell[h].Top + cell[h].Height / 2 ? 1 : -1); } else if (h >= 0 && e.Button == MouseButtons.Right) Keypad();      // clavier à l'écran : clic droit ou double clic SUR les chiffres seulement (un clic à côté ne fait plus rien)
        }
        protected override void Wheel(MouseEventArgs e) { int h = Hit(e.Location); if (h < 0) h = 4; Bump(h, e.Delta > 0 ? 1 : -1); }
        internal void TestClick() { Down(new MouseEventArgs(MouseButtons.Left, 1, cell[0].X + 2, cell[0].Y + 2, 0)); }
        internal void TestDigit(int power, MouseButtons b) { Calc(); Rectangle c = cell[N - 1 - power]; Down(new MouseEventArgs(b, 1, c.X + 2, c.Y + 2, 0)); } internal bool Chosen { get { return sel; } } internal bool OnAir { get { return tx; } }      // essais : clic en haut du chiffre 10^power ; cadre jaune, cadre rouge
        internal void TestDouble() { Calc(); MouseEventArgs a = new MouseEventArgs(MouseButtons.Left, 1, cell[2].X + 2, cell[2].Y + 2, 0), b = new MouseEventArgs(MouseButtons.Left, 2, a.X, a.Y, 0); Down(a); Down(b); DblClick(b); }      // essais : double-clic sur le chiffre des centaines de kHz ou des MHz
        internal string Side { get { return Fid; } }      // VFO montré par cette case : « fa » ou « fb »
        internal long Shown { get { return freq; } } internal void TestWheel(int power, int dir) { Calc(); Rectangle c = cell[N - 1 - power]; Wheel(new MouseEventArgs(MouseButtons.None, 0, c.X + 2, c.Y + 2, dir * 120)); }      // essais : fréquence montrée ; molette sur le chiffre 10^power
        void Bump(int i, int dir) { if (!Ready) return; long nf = freq + dir * PlaceAt(i); Setf(nf); }
        void Setf(long nf)
        {
            long max = Rig.Def != null ? Rig.Def.MaxFreq : 60000000; if (nf < 30000) nf = 30000; if (nf > max) nf = max;
            if (nf != freq) { freq = nf; Invalidate(); Rig.Set(Rig.Def.Find(Rig.Vfo(Fid)) ?? Def, nf.ToString()); }      // Fid : VFO montré par la case (un poste Portable n'en a qu'une, qui montre le VFO B quand il est actif)
        }
        long before;      // fréquence d'avant le premier clic : un double-clic ouvre la saisie au clavier, il ne doit rien régler
        protected override void DblClick(MouseEventArgs e) { if (Hit(e.Location) < 0) return; if (Ready && before > 0 && e.Button == MouseButtons.Left) Setf(before); before = 0; Keypad(); }
        internal void Keypad()
        {
            if (!Ready) return; double? k = FreqPad.Ask(FindForm(), Def.Label, freq / 1000.0, (Rig.Def != null ? Rig.Def.MaxFreq : 60000000) / 1000.0); if (!k.HasValue) return;
            Setf((long)Math.Round(k.Value * 1000));
        }
    }
    // ------------------------------------------------------------------ molette d'accord
    public class HDial : HW
    {
        double ang, lastA; bool drag; double acc2; int arrow; System.Windows.Forms.Timer rep; int repN;
        public override void Sync() { }
        // flèches dans les coins du bas : appui = un pas, maintenu = défile dans le même sens (gauche = descend, droite = monte)
        float CornerSize() { return 0.16f * Math.Min(Width, Height); }
        int ArrowAt(Point p) { float c = CornerSize(); if (p.Y < Height - c) return 0; if (p.X < c) return -1; if (p.X > Width - c) return 1; return 0; }
        public bool OnArrow(Point p) { return ArrowAt(p) != 0; } internal int Arrow { get { return arrow; } }
        void ArrowStop() { if (rep != null) rep.Stop(); arrow = 0; Invalidate(); }
        void ArrowGo(int dir)
        {
            arrow = dir; repN = 0; Bump(dir); Invalidate(); Capture = true;
            if (rep == null) { rep = new System.Windows.Forms.Timer(); rep.Tick += delegate { if (arrow == 0) { rep.Stop(); return; } repN++; if (repN == 1) rep.Interval = 90; Bump(arrow); }; }
            rep.Interval = 400; rep.Start();
        }
        protected override void Dispose(bool disposing) { if (disposing && rep != null) { rep.Stop(); rep.Dispose(); rep = null; } base.Dispose(disposing); }
        void DrawArrows(Graphics g, float k)
        {
            float c = CornerSize(); if (c < 8) return; float m = c * 0.18f;
            for (int i = -1; i <= 1; i += 2)
            {
                float x0 = i < 0 ? 0 : Width - c, y0 = Height - c; bool on = arrow == i; PointF[] t;
                if (i < 0) t = new PointF[] { new PointF(x0 + m, y0 + c / 2), new PointF(x0 + c - m, y0 + m), new PointF(x0 + c - m, y0 + c - m) };
                else t = new PointF[] { new PointF(x0 + c - m, y0 + c / 2), new PointF(x0 + m, y0 + m), new PointF(x0 + m, y0 + c - m) };
                RectangleF bb = new RectangleF(x0 + m, y0 + m, c - 2 * m, c - 2 * m); Color c1 = on ? Color.FromArgb(255, 205, 120) : Color.FromArgb(236, 240, 246), c2 = on ? Color.FromArgb(190, 110, 20) : Color.FromArgb(92, 100, 114);
                using (LinearGradientBrush b = new LinearGradientBrush(bb, c1, c2, 60f)) { ColorBlend cb = new ColorBlend(4); cb.Positions = new float[] { 0f, 0.42f, 0.5f, 1f }; cb.Colors = new Color[] { c1, Color.FromArgb(150, 158, 172), Color.FromArgb(120, 128, 142), c2 }; b.InterpolationColors = cb; g.FillPolygon(b, t); }
                using (Pen p = new Pen(Color.FromArgb(18, 22, 30), Math.Max(1f, 1.4f * k)) { LineJoin = LineJoin.Round }) g.DrawPolygon(p, t);
                using (Pen p = new Pen(Color.FromArgb(150, 255, 255, 255), 1f)) g.DrawLine(p, t[1].X, t[1].Y + 1.5f * k, t[0].X + (i < 0 ? 2f * k : -2f * k), t[0].Y);
            }
        }
        long StepHz() { long s; string v = St(Def.Items); return v != null && long.TryParse(v, out s) && s > 0 ? s : 100; }
        double AngleAt(Point p) { return Math.Atan2(p.Y - Height / 2.0, p.X - Width / 2.0) * 180 / Math.PI; }
        protected override void Down(MouseEventArgs e) { int ar = e.Button == MouseButtons.Left ? ArrowAt(e.Location) : 0; if (ar != 0) { ArrowGo(ar); return; } if (e.Button == MouseButtons.Left) { drag = true; lastA = AngleAt(e.Location); Capture = true; } }
        protected override void Up(MouseEventArgs e) { if (arrow != 0) ArrowStop(); drag = false; Capture = false; }
        protected override void Moving(MouseEventArgs e)
        {
            if (!drag) return; double a = AngleAt(e.Location), d = a - lastA; if (d > 180) d -= 360; if (d < -180) d += 360; lastA = a; ang += d; acc2 += d;
            int n = (int)(acc2 / 8.0); if (n != 0) { acc2 -= n * 8.0; Bump(n); } Invalidate();
        }
        protected override void Wheel(MouseEventArgs e) { Bump(e.Delta > 0 ? 1 : -1); ang += e.Delta > 0 ? 8 : -8; Invalidate(); }
        internal void TestBump(int n) { Bump(n); }
        bool OtherDial { get { foreach (Ctl c in Rig.Def.C) if (c.K == Kind.Dial && c != Def && !c.Removed && c.Ref == "fb") return true; return false; } }      // face à deux molettes (FTdx5000 F9PK) : chacune garde son VFO
        void Bump(int n)
        {
            if (!Ready) return; if (Def.Id == "dial2" && F9State.SubMode != 0) { string pre = F9State.SubMode == 1 ? (n > 0 ? "bu1" : "bd1") : (n > 0 ? "mchu" : "mchd"); for (int q = 0; q < Math.Abs(n); q++) F9U.Do(Rig, pre); return; }
            Ctl fc = Def.Ref == "fa" && !OtherDial ? Rig.TuneFreq : Rig.Def.Find(Def.Ref); if (fc == null) return; long f = Rig.GetL(fc.Id); if (f <= 0) return;      // la molette règle le VFO entouré de jaune
            long nf = f + n * StepHz(); if (nf < 30000) nf = 30000; if (nf > Rig.Def.MaxFreq) nf = Rig.Def.MaxFreq; Rig.Set(fc, nf.ToString());
        }
        protected override void Draw(Graphics g)
        {
            g.Clear(Parent != null ? Parent.BackColor : T.Panel); float k = T.Scale; float d = Math.Min(Width, Height) - 8 * k; float cx = Width / 2f, cy = Height / 2f; RectangleF r = new RectangleF(cx - d / 2, cy - d / 2, d, d);
            if (Look.On(this)) { Look.Dial(g, cx, cy, d, ang, k); DrawArrows(g, k); return; }
            using (Brush b = new SolidBrush(Color.FromArgb(10, 13, 18))) g.FillEllipse(b, r.X - 3, r.Y - 3, r.Width + 6, r.Height + 6);
            using (LinearGradientBrush b = new LinearGradientBrush(r, Color.FromArgb(70, 80, 98), Color.FromArgb(24, 29, 38), 70f)) g.FillEllipse(b, r);
            using (Pen p = new Pen(T.Edge, 2f * k)) g.DrawEllipse(p, r);
            using (Pen p = new Pen(Color.FromArgb(120, 140, 160), 1.5f * k)) for (int i = 0; i < 48; i++) { double a = (ang + i * 7.5) * Math.PI / 180; g.DrawLine(p, cx + (float)Math.Cos(a) * d / 2 * 0.90f, cy + (float)Math.Sin(a) * d / 2 * 0.90f, cx + (float)Math.Cos(a) * d / 2 * 0.97f, cy + (float)Math.Sin(a) * d / 2 * 0.97f); }
            float dd = d * 0.34f; double ka = (ang - 90) * Math.PI / 180; float kx = cx + (float)Math.Cos(ka) * d * 0.28f, ky = cy + (float)Math.Sin(ka) * d * 0.28f;
            using (Brush b = new SolidBrush(Color.FromArgb(14, 17, 23))) g.FillEllipse(b, kx - dd / 2, ky - dd / 2, dd, dd);
            using (Pen p = new Pen(T.Edge, 1.5f * k)) g.DrawEllipse(p, kx - dd / 2, ky - dd / 2, dd, dd);
            using (StringFormat sf = T.Center()) using (Brush b = new SolidBrush(T.Dim)) g.DrawString("pas " + StepHz() + " Hz — glisser en rond / molette", T.Fn("Segoe UI", 7.5f), b, new RectangleF(0, Height - 16 * k, Width, 14 * k), sf);
            DrawArrows(g, k);
        }
    }

    // ------------------------------------------------------------------ voyant
    public class HLed : HW
    {
        bool on; System.Windows.Forms.Timer tm;
        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); if (Def != null && (Def.Blink != 0 || Def.Cond.Length > 0)) { tm = new System.Windows.Forms.Timer(); tm.Interval = 120; tm.Tick += delegate { Sync(); if (on && Def.Blink != 0) Invalidate(); }; tm.Start(); } }
        protected override void OnHandleDestroyed(EventArgs e) { if (tm != null) { tm.Stop(); tm.Dispose(); tm = null; } base.OnHandleDestroyed(e); }
        public override void Sync()
        {
            if (Def.Cond.Length > 0) { bool oc = LedCond.Eval(Rig, Def); if (oc != on) { on = oc; Invalidate(); } return; }
            if (!Ready) return; string src = string.IsNullOrEmpty(Def.Ref) ? Def.Id : Def.Ref; string v = St(src); bool o = Def.IsOn(v);
            if (Def.Id == "l_rx") o = !Rig.Tx; else if (src == "ptt" || Def.Id == "l_tx") o = Rig.Tx; if (o != on) { on = o; Invalidate(); }
        }
        protected override void Draw(Graphics g)
        {
            g.Clear(Parent != null ? Parent.BackColor : T.Panel); Color acc = T.Hex(Def.ColOn) ?? Accent(T.Green); float k = T.Scale; float d = Math.Min(Height - 8 * k, 12 * k); bool lit = on && (Def.Blink == 0 || LedCond.Phase(Def.Blink)); Color offc = T.Hex(Def.ColOff) ?? Color.FromArgb(48, 56, 68);
            using (Brush b = new SolidBrush(lit ? acc : offc)) g.FillEllipse(b, 4 * k, Height / 2f - d / 2, d, d);
            if (lit) using (Brush b = new SolidBrush(Color.FromArgb(60, acc))) g.FillEllipse(b, 4 * k - 3, Height / 2f - d / 2 - 3, d + 6, d + 6);
            using (StringFormat sf = new StringFormat()) { sf.LineAlignment = StringAlignment.Center; using (Brush b = new SolidBrush(on ? T.Text : T.Dim)) g.DrawString(Def.Label, T.Fn("Segoe UI Semibold", FS(8.5f)), b, new RectangleF(d + 10 * k, 0, Width - d - 10 * k, Height), sf); }
        }
    }

    // ------------------------------------------------------------------ cadre titré et texte
    public class HFrame : HW
    {
        public override void Sync() { }
        protected override void Draw(Graphics g)
        {
            g.Clear(Parent != null ? Parent.BackColor : T.Bg); RectangleF r = new RectangleF(0.5f, 0.5f, Width - 2, Height - 2);
            using (GraphicsPath p = T.Round(r, 7 * T.Scale)) { using (Brush b = new SolidBrush(T.Panel)) g.FillPath(b, p); using (Pen pen = new Pen(T.Edge)) g.DrawPath(pen, p); }
            if (!(Def.K == Kind.Frame && Look.Df5(this))) using (Brush b = new SolidBrush(T.Amber)) g.DrawString((Def.Label ?? "").ToUpperInvariant(), T.Fn("Segoe UI Semibold", FS(8f)), b, 9 * T.Scale, 4 * T.Scale);
            if (Def.Id == "f_pwr" && Look.Df5(this)) Look.Logo(g, T.Scale);
        }
    }

    public static class Make
    {
        public static HW For(Ctl c)
        {
            HW w;
            switch (c.K)
            {
                case Kind.Toggle: case Kind.Action: w = new HBtn(); break;
                case Kind.Choice: w = c.Row ? (HW)new HRow() : new HBtn(); break;
                case Kind.Knob: w = c.Outer.Length > 0 ? (HW)new HKnob2() : new HKnob(); break;
                case Kind.Meter: w = new HMeter(); break;
                case Kind.Freq: w = new HFreq(); break;
                case Kind.Dial: w = new HDial(); break;
                case Kind.Led: w = new HLed(); break;
                case Kind.Gauge: if (c.Id == "bigmeter" || c.Id == "bigmeter2" || c.Fn == "big" || c.Fn == "sub") w = new HBigMeter(); else w = new HGauge(); break;
                case Kind.Chain: w = new HChain(); break;
                case Kind.Dsp: w = new HDsp(); break;
                case Kind.Scope: w = new HScope(); break;
                case Kind.Slide: w = new HSlide(); break;
                case Kind.F9: switch (c.Fn) { case "meter": w = new F9Meter(); break; case "vfd": w = new F9Vfd(); break; case "keys": w = new F9Keys(); break; case "modes": w = new F9Modes(); break; case "sel": w = new F9Sel(); break; case "rot": w = new F9Rot(); break; case "fn": w = new F9Fn(); break; case "clar": w = new F9Clar(); break; case "panel": w = new F9Panel(); break; default: w = new F9Power(); break; } break;
                default: w = new HFrame(); break;
            }
            w.Def = c; return w;
        }
    }

    // ------------------------------------------------------------------ boîtes de dialogue et listes sombres
    public static class Prompt
    {
        public static string Ask(string text, string title, string def, IWin32Window owner = null)
        {
            using (Form f = new Form())
            {
                f.Text = title; f.FormBorderStyle = FormBorderStyle.FixedDialog; f.StartPosition = FormStartPosition.CenterParent; f.MaximizeBox = false; f.MinimizeBox = false; f.ShowInTaskbar = false;
                f.BackColor = T.Panel; f.ForeColor = T.Text; f.ClientSize = new Size(380, 110); f.Font = new Font("Segoe UI", 9f);
                Label l = new Label(); l.Text = text; l.SetBounds(12, 10, 356, 20);
                TextBox tb = new TextBox(); tb.Text = def; tb.SetBounds(12, 34, 356, 24); tb.BackColor = T.Bg; tb.ForeColor = T.Text; tb.BorderStyle = BorderStyle.FixedSingle;
                Button ok = new Button(); ok.Text = "OK"; ok.DialogResult = DialogResult.OK; ok.SetBounds(200, 70, 80, 28); Button ca = new Button(); ca.Text = "Annuler"; ca.DialogResult = DialogResult.Cancel; ca.SetBounds(288, 70, 80, 28);
                foreach (Button b in new Button[] { ok, ca }) { b.FlatStyle = FlatStyle.Flat; b.BackColor = T.Panel2; b.ForeColor = T.Text; b.FlatAppearance.BorderColor = T.Edge; }
                f.Controls.AddRange(new Control[] { l, tb, ok, ca }); f.AcceptButton = ok; f.CancelButton = ca; tb.SelectAll();
                // non bloquante : la fenêtre principale reste utilisable et peut être fermée (la fermeture du programme ferme aussi cette fenêtre, réponse = annulée)
                if (owner == null) return f.ShowDialog() == DialogResult.OK ? tb.Text : null;
                string res = null; bool done = false; ok.Click += delegate { res = tb.Text; done = true; f.Close(); }; ca.Click += delegate { done = true; f.Close(); }; f.FormClosed += delegate { done = true; };
                f.Show(owner); while (!done && !f.IsDisposed) { Application.DoEvents(); System.Threading.Thread.Sleep(15); }
                if (!f.IsDisposed) f.Close(); return res;
            }
        }
    }

    // Case à cocher du thème sombre : la case standard restait blanche (coche invisible) ; ici case foncée, coche verte bien visible
    public class DarkCheck : CheckBox
    {
        public DarkCheck() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; g.Clear(Parent != null ? Parent.BackColor : T.Panel); g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            int s = Math.Max(12, Math.Min(Height - 6, 18)); Rectangle r = new Rectangle(1, (Height - s) / 2, s, s);
            using (SolidBrush b = new SolidBrush(T.Panel2)) g.FillRectangle(b, r);
            using (Pen p = new Pen(Checked ? T.Green : T.Dim, 1.6f)) g.DrawRectangle(p, r);
            if (Checked) using (Pen p = new Pen(T.Green, Math.Max(2f, s / 6f))) { p.StartCap = p.EndCap = System.Drawing.Drawing2D.LineCap.Round; g.DrawLines(p, new[] { new PointF(r.X + s * 0.2f, r.Y + s * 0.55f), new PointF(r.X + s * 0.42f, r.Y + s * 0.78f), new PointF(r.X + s * 0.82f, r.Y + s * 0.24f) }); }
            TextRenderer.DrawText(g, Text, Font, new Rectangle(s + 6, 0, Width - s - 6, Height), ForeColor, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
        }
    }

    public class DarkCombo : ComboBox
    {
        internal bool ByKey;      // liste conduite au clavier (Tab, flèches…) : elle garde alors le clavier après le choix
        protected override void OnKeyDown(KeyEventArgs e) { ByKey = true; base.OnKeyDown(e); }
        protected override void OnMouseDown(MouseEventArgs e) { ByKey = false; base.OnMouseDown(e); }
        public DarkCombo()
        {
            DrawMode = DrawMode.OwnerDrawFixed; DropDownStyle = ComboBoxStyle.DropDownList; FlatStyle = FlatStyle.Flat;
            BackColor = Color.FromArgb(30, 37, 49); ForeColor = T.Text; Font = new Font("Segoe UI", 8.5f); ItemHeight = 20;
        }
        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            bool sel = (e.State & DrawItemState.Selected) != 0 && (e.State & DrawItemState.ComboBoxEdit) == 0;
            using (Brush b = new SolidBrush(sel ? Color.FromArgb(58, 78, 110) : Color.FromArgb(30, 37, 49))) e.Graphics.FillRectangle(b, e.Bounds);
            if (e.Index >= 0) using (Brush b = new SolidBrush(T.Text)) e.Graphics.DrawString(GetItemText(Items[e.Index]), Font, b, e.Bounds.X + 3, e.Bounds.Y + 2);
        }
    }
    // Clic gauche sur un bouton de volume (AF, AF SUB, VOLUME TCI) : coupe CE bouton seulement (le volume du poste, ou celui de l'écoute sur le PC pour AF) ;
    // un nouveau clic rétablit la valeur d'avant. Valeur gardée dans settings.ini (afmute.<poste>.<bouton>) : le rétablissement marche aussi après un redémarrage.
    public static class AfMute
    {
        static readonly string[] Ids = { "af", "afb", "vol" };
        public static bool IsVolume(string id) { return Array.IndexOf(Ids, id) >= 0; }
        static string Key(Rig r, string id) { return "afmute." + r.Def.Key + "." + id; }
        public static bool Is(Rig r, string id) { return r != null && r.Def != null && IsVolume(id) && Cfg.Get(Key(r, id), "").Length > 0; }
        public static void Forget(Rig r, string id) { if (Is(r, id)) { Cfg.Set(Key(r, id), ""); Cfg.Save(); } }
        public static void Toggle(Rig r, string id)
        {
            if (r == null || r.Def == null || !r.Live || r.Loading || !IsVolume(id)) return; string key = Key(r, id), st = Cfg.Get(key, ""); Ctl c = r.Def.Find(id); if (c == null || c.K != Kind.Knob) return;
            if (st.Length > 0) { Cfg.Set(key, ""); Cfg.Save(); r.Set(c, st); CatLog.Event(r.Def.Key, "volume " + id + " rétabli (" + st + ")"); return; }
            string v = r.Get(id); if (v == null) return;
            Cfg.Set(key, v); Cfg.Save(); r.Set(c, c.Min.ToString()); CatLog.Event(r.Def.Key, "volume " + id + " coupé (" + v + ")");
        }
    }
}
