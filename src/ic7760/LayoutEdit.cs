using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Text;
using System.Windows.Forms;
using System.Windows.Forms.Layout;

namespace HamRadioLink.IC7760
{
    // Moteur de disposition « vide » : une fois la vue figée, chaque élément garde les coordonnées qu'on lui donne
    public class NoEngine : LayoutEngine { public override bool Layout(object container, LayoutEventArgs args) { return false; } }
    public class FreeFlow : FlowLayoutPanel
    {
        public bool Frozen; static readonly NoEngine ne = new NoEngine();
        public override LayoutEngine LayoutEngine { get { return Frozen ? (LayoutEngine)ne : base.LayoutEngine; } }
    }
    public class FreeTable : TableLayoutPanel
    {
        public bool Frozen; static readonly NoEngine ne = new NoEngine();
        public override LayoutEngine LayoutEngine { get { return Frozen ? (LayoutEngine)ne : base.LayoutEngine; } }
    }

    // Cadres de sélection : fenêtre opaque dont la région ne couvre que les traits (rien d'autre n'est masqué)
    class FrameWin : Control
    {
        List<Rectangle> amber = new List<Rectangle>(), cyan = new List<Rectangle>();
        public FrameWin() { SetStyle(ControlStyles.Opaque | ControlStyles.UserPaint, true); BackColor = Color.FromArgb(255, 178, 20); TabStop = false; Enabled = false; }
        static void Frame(System.Drawing.Drawing2D.GraphicsPath gp, List<Rectangle> l, Rectangle r, int t)
        {
            Rectangle[] q = { new Rectangle(r.Left, r.Top, r.Width, t), new Rectangle(r.Left, r.Bottom - t, r.Width, t), new Rectangle(r.Left, r.Top, t, r.Height), new Rectangle(r.Right - t, r.Top, t, r.Height) };
            foreach (Rectangle x in q) { gp.AddRectangle(x); l.Add(x); }
        }
        public void Set(Rectangle area, List<Rectangle> frames, List<Rectangle> handles, Rectangle band)
        {
            Bounds = area; amber.Clear(); cyan.Clear();
            using (System.Drawing.Drawing2D.GraphicsPath gp = new System.Drawing.Drawing2D.GraphicsPath())
            {
                foreach (Rectangle r in frames) Frame(gp, amber, new Rectangle(r.X - area.X, r.Y - area.Y, Math.Max(3, r.Width), Math.Max(3, r.Height)), 2);
                foreach (Rectangle h in handles) { Rectangle q = new Rectangle(h.X - area.X, h.Y - area.Y, h.Width, h.Height); gp.AddRectangle(q); amber.Add(q); }
                if (!band.IsEmpty) Frame(gp, cyan, new Rectangle(band.X - area.X, band.Y - area.Y, Math.Max(3, band.Width), Math.Max(3, band.Height)), 1);
                if (gp.PointCount == 0) gp.AddRectangle(new Rectangle(-5, -5, 1, 1));
                Region = new Region(gp);
            }
            Invalidate();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            foreach (Rectangle r in amber) e.Graphics.FillRectangle(Brushes.Orange, r);
            using (Brush b = new SolidBrush(Color.FromArgb(40, 205, 235))) foreach (Rectangle r in cyan) e.Graphics.FillRectangle(b, r);
        }
    }
    // Souris de la vue config : interceptée avant d'arriver aux boutons et aux potentiomètres
    class EditFilter : IMessageFilter
    {
        readonly MainForm f; public EditFilter(MainForm f) { this.f = f; }
        public bool PreFilterMessage(ref Message m) { return f.FilterMouse(ref m); }
    }
    // Vue config de l'IC-7760 : tous les éléments se déplacent et se redimensionnent à la souris ; la disposition est mémorisée
    public partial class MainForm
    {
        class Orig { public Rectangle B; public Control P; }
        class Cap : Dictionary<Control, Rectangle> { public Dictionary<Control, Control> P = new Dictionary<Control, Control>(); }
        bool frozen, editing, dirty;
        float scX = 1, scY = 1;
        readonly Dictionary<Control, string> paths = new Dictionary<Control, string>();
        readonly Dictionary<string, Control> byPath = new Dictionary<string, Control>();
        readonly Dictionary<Control, Orig> origs = new Dictionary<Control, Orig>();
        readonly List<Control> sel = new List<Control>();
        readonly Stack<Dictionary<Control, Rectangle>> undoSt = new Stack<Dictionary<Control, Rectangle>>(), redoSt = new Stack<Dictionary<Control, Rectangle>>();
        Dictionary<Control, Rectangle> baseline;
        FrameWin frame; EditFilter filt; bool resizeHooked;
        enum DragMode { None, Move, Resize, Band }
        DragMode dmode; Point dpt; Dictionary<Control, Rectangle> dstart = new Dictionary<Control, Rectangle>(); int dhandle; Rectangle band; bool dpushed; int lastArrow;

        // ---- identification stable des éléments (chemin d'indices depuis la scène)
        void BuildPaths(Control p, string pre)
        {
            for (int i = 0; i < p.Controls.Count; i++)
            {
                Control c = p.Controls[i]; string k = pre.Length > 0 ? pre + "." + i : i.ToString(); paths[c] = k; byPath[k] = c;
                if (c != scopeHost && !(c is ScopeView)) BuildPaths(c, k);
            }
        }
        void ApplyOne(Control c) { Snap n; if (!snaps.TryGetValue(c, out n)) return; c.Bounds = new Rectangle(R(n.B.X, scX), R(n.B.Y, scY), R(n.B.Width, scX), R(n.B.Height, scY)); }
        void ApplyAllBounds() { foreach (Control c in paths.Keys) ApplyOne(c); }

        // ---- figer : plus de Dock, de flux ni de tableau : chaque élément a sa position
        void FreezeAll()
        {
            if (frozen) return;
            stage.SuspendLayout();
            foreach (Control c in paths.Keys)
            {
                Snap n = snaps[c]; origs[c] = new Orig { B = n.B, P = c.Parent };
                FreeFlow ff = c as FreeFlow; if (ff != null) { ff.AutoSize = false; ff.Frozen = true; }
                FreeTable ft = c as FreeTable; if (ft != null) { ft.Frozen = true; }
            }
            foreach (Control c in paths.Keys) { c.Dock = DockStyle.None; snaps[c].Dock = DockStyle.None; }
            frozen = true; ApplyAllBounds(); stage.ResumeLayout(true);
        }

        string SerializeLayout()
        {
            StringBuilder sb = new StringBuilder(); sb.Append("n=").Append(paths.Count);
            foreach (KeyValuePair<string, Control> kv in byPath) { Rectangle b = snaps[kv.Value].B; sb.Append(';').Append(kv.Key).Append('=').Append(b.X).Append(',').Append(b.Y).Append(',').Append(b.Width).Append(',').Append(b.Height); if (kv.Value.Parent != origs[kv.Value].P) sb.Append('@').Append(PathOf(kv.Value.Parent)); }
            return sb.ToString();
        }
        // au démarrage : dispositions mémorisées (ignorées si la structure de la fenêtre a changé ; celles d'avant la touche MIC SET sont reprises)
        void LoadSavedLayout()
        {
            try
            {
                string s = Cfg.Get("layout", ""); if (s.Length < 5) return;
                string[] it = s.Split(';'); bool before = it[0] == "n=" + (paths.Count - 1); if (!before && it[0] != "n=" + paths.Count) return;
                Dictionary<Control, Rectangle> nb = new Dictionary<Control, Rectangle>(); Dictionary<Control, string> np = new Dictionary<Control, string>();
                for (int i = 1; i < it.Length; i++)
                {
                    int eq = it[i].IndexOf('='); if (eq < 0) continue; Control c; if (!byPath.TryGetValue(it[i].Substring(0, eq), out c)) continue;
                    string val = it[i].Substring(eq + 1); int at = val.IndexOf('@'); if (at >= 0) { np[c] = val.Substring(at + 1); val = val.Substring(0, at); } string[] v = val.Split(','); if (v.Length != 4) continue;
                    nb[c] = new Rectangle(int.Parse(v[0], CultureInfo.InvariantCulture), int.Parse(v[1], CultureInfo.InvariantCulture), Math.Max(4, int.Parse(v[2], CultureInfo.InvariantCulture)), Math.Max(4, int.Parse(v[3], CultureInfo.InvariantCulture)));
                }
                if (before) FitMicSet(nb, np); FreezeAll(); foreach (KeyValuePair<Control, string> kv in np) { Control t = ByPathOf(kv.Value); if (t != null && t != kv.Key && !IsUnder(t, kv.Key)) { kv.Key.Parent = t; kv.Key.BringToFront(); } } foreach (KeyValuePair<Control, Rectangle> kv in nb) snaps[kv.Key].B = kv.Value; ApplyAllBounds();
            }
            catch { }
        }

        Dictionary<Control, Rectangle> Capture() { Cap d = new Cap(); foreach (Control c in paths.Keys) { d[c] = snaps[c].B; d.P[c] = c.Parent; } return d; }
        void Restore(Dictionary<Control, Rectangle> d) { Cap cp = d as Cap; if (cp != null) foreach (KeyValuePair<Control, Control> kv in cp.P) if (kv.Key.Parent != kv.Value && kv.Value != null) { kv.Key.Parent = kv.Value; kv.Key.BringToFront(); } foreach (KeyValuePair<Control, Rectangle> kv in d) { snaps[kv.Key].B = kv.Value; ApplyOne(kv.Key); } RepaintAll(); }
        void PushUndo() { undoSt.Push(Capture()); redoSt.Clear(); dirty = true; Notify(); }
        void DoUndo() { if (undoSt.Count == 0) return; redoSt.Push(Capture()); Restore(undoSt.Pop()); dirty = true; Notify(); }
        void DoRedo() { if (redoSt.Count == 0) return; undoSt.Push(Capture()); Restore(redoSt.Pop()); dirty = true; Notify(); }
        void SaveLayout() { Cfg.Set("layout", SerializeLayout()); Cfg.Save(); dirty = false; baseline = Capture(); Notify(); }
        void ResetLayout()
        {
            if (MessageBox.Show(this, "Remettre tous les éléments à leur place d'origine ?\n(Retour arrière permet d'annuler tant que vous n'avez pas quitté.)", "Vue config", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            PushUndo(); foreach (KeyValuePair<Control, Orig> kv in origs) { if (kv.Key.Parent != kv.Value.P) { kv.Key.Parent = kv.Value.P; kv.Key.BringToFront(); } snaps[kv.Key].B = kv.Value.B; ApplyOne(kv.Key); }
            Cfg.Set("layout", ""); Cfg.Save(); dirty = false; baseline = Capture(); RepaintAll(); Notify();
        }

        // ---- entrée / sortie
        public event Action EditEnded;
        public bool Editing { get { return editing; } }
        public void BeginEdit() { EnterEdit(); }
        public bool EndEdit() { return LeaveEdit(); }
        // commandes du bandeau commun (mêmes boutons que les autres postes)
        public event Action EditChanged;
        void Notify() { if (EditChanged != null) EditChanged(); }
        public int UndoCount { get { return undoSt.Count; } }
        public int RedoCount { get { return redoSt.Count; } }
        public bool Dirty { get { return dirty; } }
        public void EditValidate() { if (editing) SaveLayout(); }
        public void EditUndo() { if (editing) DoUndo(); }
        public void EditRedo() { if (editing) DoRedo(); }
        public void EditReset() { if (editing) ResetLayout(); }
        public void EditAlign(Control btn) { if (editing) ShowAlignMenu(btn, new Point(0, btn.Height)); }
        public void EditHelp() { HelpForm.Ask(this, new HelpForm("config7760", "Aide — vue config IC-7760", "Clic = sélectionner (Ctrl ou Maj = en ajouter)\ntirer = déplacer\nbords et coins = redimensionner\ntirer dans le vide = sélectionner une zone\nclic droit = aligner\nflèches = 1 point (Maj = 10)\nCtrl+Z / Ctrl+Y = retour arrière / avant\nCtrl+A = tout sélectionner\n\nValider enregistre la disposition, Réinit remet les éléments à leur place d'origine.", 36, true, null, null)); }
        void EnterEdit()
        {
            if (editing) return;
            FreezeAll(); editing = true; dirty = false; baseline = Capture(); undoSt.Clear(); redoSt.Clear(); sel.Clear();
            frame = new FrameWin(); Controls.Add(frame); frame.BringToFront(); filt = new EditFilter(this); Application.AddMessageFilter(filt);
            if (!resizeHooked) { resizeHooked = true; Resize += delegate { if (editing) UpdateFrame(); }; }
            UpdateFrame();
            Notify();
        }
        // faux = l'utilisateur reste en vue config
        bool LeaveEdit()
        {
            if (!editing) return true;
            if (dirty)
            {
                DialogResult r = MessageBox.Show(this, "Enregistrer la nouvelle disposition ?\n\nOui = enregistrer, Non = abandonner les modifications, Annuler = rester en vue config.", "Vue config", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
                if (r == DialogResult.Cancel) return false;
                if (r == DialogResult.Yes) SaveLayout(); else Restore(baseline);
            }
            editing = false; sel.Clear();
            if (filt != null) { Application.RemoveMessageFilter(filt); filt = null; }
            if (frame != null) { Controls.Remove(frame); frame.Dispose(); frame = null; }
            Invalidate(true); Notify(); if (EditEnded != null) EditEnded(); return true;
        }

        // ---- un élément déplacé hors de son cadre passe dans le cadre qui est dessous (sinon son cadre le couperait : il disparaîtrait)
        string PathOf(Control p) { return p == stage ? "s" : paths[p]; }
        Control ByPathOf(string k) { Control c; if (k == "s") return stage; return byPath.TryGetValue(k, out c) ? c : null; }
        static bool IsUnder(Control c, Control anc) { for (Control p = c; p != null; p = p.Parent) if (p == anc) return true; return false; }
        Point AbsOrigin(Control c) { Point o = Point.Empty; for (Control p = c; p != null && p != stage; p = p.Parent) { Rectangle b = snaps[p].B; o.X += b.X; o.Y += b.Y; } return o; }
        Control Container(Point pt, Control moving)
        {
            Control cur = stage;
            while (true)
            {
                Point lp = cur.PointToClient(PointToScreen(pt)); Control hit = null;
                for (int i = 0; i < cur.Controls.Count; i++) { Control ch = cur.Controls[i]; if (ch != moving && ch.Visible && ch.Bounds.Contains(lp)) { hit = ch; break; } }
                if (hit == null || !(hit is Panel) || hit == scopeHost || hit is ScopeView || hit.Controls.Count == 0) return cur;
                cur = hit;
            }
        }
        void Rehome(Control c)
        {
            if (!IsLeaf(c)) return;
            Rectangle r = RectOf(c); Control t = Container(new Point(r.Left + r.Width / 2, r.Top + r.Height / 2), c);
            if (t == c.Parent || t == c) return;
            Point off = new Point(AbsOrigin(c.Parent).X - AbsOrigin(t).X, AbsOrigin(c.Parent).Y - AbsOrigin(t).Y);
            c.Parent = t; c.BringToFront();
            Rectangle b = snaps[c].B; snaps[c].B = new Rectangle(b.X + off.X, b.Y + off.Y, b.Width, b.Height);
            Rectangle d; if (dstart.TryGetValue(c, out d)) dstart[c] = new Rectangle(d.X + off.X, d.Y + off.Y, d.Width, d.Height);
            ApplyOne(c);
        }
        // ---- choix de l'élément sous la souris (le plus profond ; les panneaux ne sont descendus que s'ils contiennent quelque chose sous le curseur)
        Control Pick(Point pt)
        {
            Control cur = stage;
            while (true)
            {
                Point lp = cur.PointToClient(PointToScreen(pt)); Control hit = null;
                for (int i = 0; i < cur.Controls.Count; i++) { Control ch = cur.Controls[i]; if (ch.Visible && ch.Bounds.Contains(lp)) { hit = ch; break; } }
                if (hit == null) return cur == stage ? null : cur;
                if (!(hit is Panel) || hit == scopeHost || hit is ScopeView || hit.Controls.Count == 0) return hit;
                cur = hit;
            }
        }
        Rectangle RectOf(Control c) { return RectangleToClient(c.RectangleToScreen(c.ClientRectangle)); }
        static bool IsLeaf(Control c) { return !(c is Panel) || c.Controls.Count == 0; }
        // sélection sans les éléments dont un parent est aussi sélectionné
        List<Control> TopSel()
        {
            List<Control> r = new List<Control>();
            foreach (Control c in sel) { bool under = false; for (Control p = c.Parent; p != null && p != stage; p = p.Parent) if (sel.Contains(p)) { under = true; break; } if (!under) r.Add(c); }
            return r;
        }
        void RepaintAll() { UpdateFrame(); }
        void UpdateFrame()
        {
            if (frame == null) return;
            List<Rectangle> fr = new List<Rectangle>(), hd = new List<Rectangle>();
            foreach (Control c in sel) fr.Add(RectOf(c));
            if (sel.Count == 1) foreach (Point h in HandlePts(RectOf(sel[0]))) hd.Add(new Rectangle(h.X - 3, h.Y - 3, 7, 7));
            frame.Set(ClientRectangle, fr, hd, dmode == DragMode.Band ? band : Rectangle.Empty); frame.BringToFront();
        }
        // souris : traduite en coordonnées de la fenêtre IC-7760, jamais transmise aux boutons
        public bool FilterMouse(ref Message m)
        {
            if (!editing || m.Msg < 0x200 || m.Msg > 0x20A) return false;
            Control c = Control.FromHandle(m.HWnd); bool inside = false;
            for (Control p = c; p != null; p = p.Parent) if (p == this) { inside = true; break; }
            if (!inside) return false;
            Point pt = PointToClient(Cursor.Position);
            switch (m.Msg)
            {
                case 0x201: LDown(new MouseEventArgs(MouseButtons.Left, 1, pt.X, pt.Y, 0)); break;
                case 0x202: LUp(new MouseEventArgs(MouseButtons.Left, 1, pt.X, pt.Y, 0)); break;
                case 0x204: LDown(new MouseEventArgs(MouseButtons.Right, 1, pt.X, pt.Y, 0)); break;
                case 0x200:
                    if (dmode != DragMode.None && (Control.MouseButtons & MouseButtons.Left) == 0) LUp(new MouseEventArgs(MouseButtons.Left, 0, pt.X, pt.Y, 0));
                    else LMove(new MouseEventArgs(MouseButtons.None, 0, pt.X, pt.Y, 0));
                    break;
            }
            return true;
        }

        // 8 poignées : 0 haut-gauche, 1 haut, 2 haut-droite, 3 droite, 4 bas-droite, 5 bas, 6 bas-gauche, 7 gauche
        Point[] HandlePts(Rectangle r)
        {
            int cx = r.Left + r.Width / 2, cy = r.Top + r.Height / 2;
            return new Point[] { new Point(r.Left, r.Top), new Point(cx, r.Top), new Point(r.Right, r.Top), new Point(r.Right, cy), new Point(r.Right, r.Bottom), new Point(cx, r.Bottom), new Point(r.Left, r.Bottom), new Point(r.Left, cy) };
        }
        int HitHandle(Control c, Point pt)
        {
            Point[] h = HandlePts(RectOf(c));
            for (int i = 0; i < h.Length; i++) if (Math.Abs(pt.X - h[i].X) <= 5 && Math.Abs(pt.Y - h[i].Y) <= 5) return i;
            return -1;
        }
        static Cursor HandleCursor(int h) { switch (h) { case 0: case 4: return Cursors.SizeNWSE; case 2: case 6: return Cursors.SizeNESW; case 1: case 5: return Cursors.SizeNS; default: return Cursors.SizeWE; } }

        void StartDrag() { dstart.Clear(); foreach (Control c in TopSel()) dstart[c] = snaps[c].B; dpushed = false; }

        void LDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right) { Control c = Pick(e.Location); if (c != null && !sel.Contains(c)) { sel.Clear(); sel.Add(c); RepaintAll(); } ShowAlignMenu(this, e.Location); return; }
            if (e.Button != MouseButtons.Left) return;
            dpt = e.Location; bool multi = (ModifierKeys & (Keys.Control | Keys.Shift)) != 0;
            if (sel.Count == 1) { int h = HitHandle(sel[0], e.Location); if (h >= 0) { dmode = DragMode.Resize; dhandle = h; StartDrag(); return; } }
            Control p = Pick(e.Location);
            if (p == null) { if (!multi) sel.Clear(); dmode = DragMode.Band; band = new Rectangle(e.Location, Size.Empty); RepaintAll(); return; }
            if (multi) { if (sel.Contains(p)) sel.Remove(p); else sel.Add(p); }
            else if (!sel.Contains(p)) { sel.Clear(); sel.Add(p); }
            dmode = DragMode.Move; StartDrag(); RepaintAll();
        }
        void LMove(MouseEventArgs e)
        {
            if (dmode == DragMode.None)
            {
                int h = sel.Count == 1 ? HitHandle(sel[0], e.Location) : -1;
                Cursor.Current = h >= 0 ? HandleCursor(h) : (Pick(e.Location) != null ? Cursors.SizeAll : Cursors.Default); return;
            }
            int dx = (int)Math.Round((e.X - dpt.X) / scX), dy = (int)Math.Round((e.Y - dpt.Y) / scY);
            if (dmode == DragMode.Band) { band = Rectangle.FromLTRB(Math.Min(dpt.X, e.X), Math.Min(dpt.Y, e.Y), Math.Max(dpt.X, e.X), Math.Max(dpt.Y, e.Y)); RepaintAll(); return; }
            if (dx == 0 && dy == 0 && !dpushed) return;
            if (!dpushed) { PushUndo(); dpushed = true; }
            foreach (KeyValuePair<Control, Rectangle> kv in new List<KeyValuePair<Control, Rectangle>>(dstart))
            {
                Rectangle s = kv.Value, b = s;
                if (dmode == DragMode.Move) b = new Rectangle(s.X + dx, s.Y + dy, s.Width, s.Height);
                else
                {
                    int l = s.Left, t = s.Top, r = s.Right, bt = s.Bottom;
                    if (dhandle == 0 || dhandle == 6 || dhandle == 7) l = Math.Min(s.Left + dx, s.Right - 4);
                    if (dhandle == 2 || dhandle == 3 || dhandle == 4) r = Math.Max(s.Right + dx, s.Left + 4);
                    if (dhandle == 0 || dhandle == 1 || dhandle == 2) t = Math.Min(s.Top + dy, s.Bottom - 4);
                    if (dhandle == 4 || dhandle == 5 || dhandle == 6) bt = Math.Max(s.Bottom + dy, s.Top + 4);
                    b = Rectangle.FromLTRB(l, t, r, bt);
                }
                snaps[kv.Key].B = b; ApplyOne(kv.Key); if (dmode == DragMode.Move) Rehome(kv.Key);
            }
            RepaintAll();
        }
        void LUp(MouseEventArgs e)
        {
            if (dmode == DragMode.Band)
            {
                foreach (Control c in paths.Keys) if (c.Visible && IsLeaf(c) && RectOf(c).IntersectsWith(band) && !sel.Contains(c)) sel.Add(c);
            }
            dmode = DragMode.None; RepaintAll();
        }
        // ---- clavier : flèches, annuler / rétablir, tout sélectionner
        bool EditKey(Keys key)
        {
            Keys k = key & Keys.KeyCode; bool ctrl = (key & Keys.Control) != 0, shift = (key & Keys.Shift) != 0;
            if (ctrl && k == Keys.Z) { DoUndo(); return true; }
            if (ctrl && k == Keys.Y) { DoRedo(); return true; }
            if (ctrl && k == Keys.A) { sel.Clear(); foreach (Control c in paths.Keys) if (c.Visible && IsLeaf(c)) sel.Add(c); RepaintAll(); return true; }
            if (k == Keys.Escape) { sel.Clear(); RepaintAll(); return true; }
            int dx = 0, dy = 0, st = shift ? 10 : 1;
            if (k == Keys.Left) dx = -st; else if (k == Keys.Right) dx = st; else if (k == Keys.Up) dy = -st; else if (k == Keys.Down) dy = st; else return false;
            if (sel.Count == 0) return true;
            if (Environment.TickCount - lastArrow > 700) PushUndo(); lastArrow = Environment.TickCount; dirty = true;
            foreach (Control c in TopSel()) { Rectangle b = snaps[c].B; snaps[c].B = new Rectangle(b.X + dx, b.Y + dy, b.Width, b.Height); ApplyOne(c); Rehome(c); }
            RepaintAll(); return true;
        }

        // ---- aligner (le premier élément sélectionné sert de référence)
        void ShowAlignMenu(Control where, Point pt)
        {
            List<Control> l = TopSel(); ContextMenuStrip m = new ContextMenuStrip();
            bool ok = l.Count >= 2; for (int i = 1; i < l.Count; i++) if (l[i].Parent != l[0].Parent) ok = false;
            Action<string, Func<Rectangle, Rectangle, Rectangle>> add = delegate(string text, Func<Rectangle, Rectangle, Rectangle> f)
            {
                ToolStripMenuItem it = new ToolStripMenuItem(text); it.Enabled = ok;
                it.Click += delegate { PushUndo(); Rectangle r0 = snaps[l[0]].B; for (int i = 1; i < l.Count; i++) { snaps[l[i]].B = f(r0, snaps[l[i]].B); ApplyOne(l[i]); } RepaintAll(); };
                m.Items.Add(it);
            };
            add("Aligner à gauche", delegate(Rectangle r, Rectangle b) { return new Rectangle(r.Left, b.Y, b.Width, b.Height); });
            add("Aligner à droite", delegate(Rectangle r, Rectangle b) { return new Rectangle(r.Right - b.Width, b.Y, b.Width, b.Height); });
            add("Aligner en haut", delegate(Rectangle r, Rectangle b) { return new Rectangle(b.X, r.Top, b.Width, b.Height); });
            add("Aligner en bas", delegate(Rectangle r, Rectangle b) { return new Rectangle(b.X, r.Bottom - b.Height, b.Width, b.Height); });
            add("Centrer horizontalement", delegate(Rectangle r, Rectangle b) { return new Rectangle(r.Left + (r.Width - b.Width) / 2, b.Y, b.Width, b.Height); });
            add("Centrer verticalement", delegate(Rectangle r, Rectangle b) { return new Rectangle(b.X, r.Top + (r.Height - b.Height) / 2, b.Width, b.Height); });
            m.Items.Add(new ToolStripSeparator());
            add("Même largeur", delegate(Rectangle r, Rectangle b) { return new Rectangle(b.X, b.Y, r.Width, b.Height); });
            add("Même hauteur", delegate(Rectangle r, Rectangle b) { return new Rectangle(b.X, b.Y, b.Width, r.Height); });
            add("Même taille", delegate(Rectangle r, Rectangle b) { return new Rectangle(b.X, b.Y, r.Width, r.Height); });
            if (!ok) { ToolStripMenuItem h = new ToolStripMenuItem("(sélectionnez au moins 2 éléments du même cadre)"); h.Enabled = false; m.Items.Add(h); }
            m.Show(where, pt);
        }
    }
}
namespace HamRadioLink.IC7760
{
    public partial class MainForm
    {
        // essai automatique de la vue config (action de test « lay7760 ») : déplacement, annulation, rétablissement, enregistrement, relecture
        public string TestLayout()
        {
            StringBuilder o = new StringBuilder();
            try
            {
                Rectangle b0 = snaps[bPmax].B; EnterEdit(); o.AppendLine("edition=" + editing + " figee=" + frozen + " controles=" + paths.Count + " calque=" + (frame != null));
                sel.Clear(); sel.Add(bPmax); PushUndo(); snaps[bPmax].B = new Rectangle(b0.X + 30, b0.Y - 10, b0.Width + 20, b0.Height); ApplyOne(bPmax);
                o.AppendLine("apres deplacement : " + snaps[bPmax].B + " ecran=" + bPmax.Bounds + " sale=" + dirty);
                DoUndo(); o.AppendLine("apres annuler : " + snaps[bPmax].B + " (origine " + b0 + ") " + (snaps[bPmax].B == b0 ? "OK" : "ECHEC"));
                DoRedo(); o.AppendLine("apres retablir : " + snaps[bPmax].B);
                // souris simulée : tirer le bouton P.MAX de 40 / 20 points écran, puis une poignée
                DoUndo(); DoRedo(); sel.Clear(); Rectangle rr = RectOf(bPmax); Point ctr = new Point(rr.Left + rr.Width / 2, rr.Top + rr.Height / 2);
                Control pk = Pick(ctr); o.AppendLine("Pick sur P.MAX : " + (pk == bPmax ? "OK" : "ECHEC " + (pk == null ? "null" : pk.GetType().Name)));
                Rectangle before = snaps[bPmax].B;
                LDown(new MouseEventArgs(MouseButtons.Left, 1, ctr.X, ctr.Y, 0)); LMove(new MouseEventArgs(MouseButtons.Left, 0, ctr.X + 40, ctr.Y + 20, 0)); LUp(new MouseEventArgs(MouseButtons.Left, 1, ctr.X + 40, ctr.Y + 20, 0));
                Rectangle after = snaps[bPmax].B; o.AppendLine("glisser 40,20 ecran : " + before + " -> " + after + " (echelle " + scX + "," + scY + ")");
                Rectangle rr2 = RectOf(bPmax); int hh = HitHandle(bPmax, new Point(rr2.Right, rr2.Bottom)); o.AppendLine("poignee bas-droite = " + hh + " (attendu 4)");
                LDown(new MouseEventArgs(MouseButtons.Left, 1, rr2.Right, rr2.Bottom, 0)); LMove(new MouseEventArgs(MouseButtons.Left, 0, rr2.Right + 30, rr2.Bottom + 10, 0)); LUp(new MouseEventArgs(MouseButtons.Left, 1, rr2.Right + 30, rr2.Bottom + 10, 0));
                o.AppendLine("redimensionne : " + after + " -> " + snaps[bPmax].B);
                Control grp = bPmax.Parent; Rectangle gb = snaps[grp].B; Rectangle rg = RectOf(grp); Point gp = new Point(rg.Left + 3, rg.Top + 3);
                Control pg = Pick(gp); o.AppendLine("Pick sur le bord du groupe : " + (pg == grp ? "OK groupe" : (pg == null ? "null" : pg.GetType().Name)));
                LDown(new MouseEventArgs(MouseButtons.Left, 1, gp.X, gp.Y, 0)); LMove(new MouseEventArgs(MouseButtons.Left, 0, gp.X + 25, gp.Y, 0)); LUp(new MouseEventArgs(MouseButtons.Left, 1, gp.X + 25, gp.Y, 0));
                o.AppendLine("groupe deplace : " + gb + " -> " + snaps[grp].B + " ; P.MAX dans le groupe inchange : " + snaps[bPmax].B);
                dpushed = false; sel.Clear(); sel.Add(bPmax); EditKey(Keys.Right | Keys.Shift); o.AppendLine("fleche Maj+droite : " + snaps[bPmax].B);
                // aligner : le bouton P.MAX
                SaveLayout(); string s = Cfg.Get("layout", ""); o.AppendLine("enregistre : " + s.Length + " caracteres, debut " + s.Substring(0, Math.Min(40, s.Length)));
                Rectangle moved = snaps[bPmax].B; snaps[bPmax].B = b0; ApplyOne(bPmax);
                string saved = s; Cfg.Set("layout", saved); LoadSavedLayoutForTest(); o.AppendLine("relecture : " + snaps[bPmax].B + (snaps[bPmax].B == moved ? " OK" : " ECHEC"));
                o.AppendLine("DockStyle table des vumetres : " + meterTable.Dock + " ; barre S MAIN : " + mS0.Bounds + " ; scopeHost : " + scopeHost.Bounds + " dock " + scopeHost.Dock);
                dirty = false; LeaveEdit(); o.AppendLine("sortie : edition=" + editing + " calque=" + (frame != null));
                ResetForTest(b0);
            }
            catch (Exception ex) { o.AppendLine("EXCEPTION " + ex); }
            return o.ToString();
        }
        void LoadSavedLayoutForTest() { string s = Cfg.Get("layout", ""); string[] it = s.Split(';'); for (int i = 1; i < it.Length; i++) { int eq = it[i].IndexOf('='); Control c; if (eq < 0 || !byPath.TryGetValue(it[i].Substring(0, eq), out c)) continue; string[] v = it[i].Substring(eq + 1).Split('@')[0].Split(','); snaps[c].B = new Rectangle(int.Parse(v[0]), int.Parse(v[1]), int.Parse(v[2]), int.Parse(v[3])); ApplyOne(c); } }
        void ResetForTest(Rectangle b0) { foreach (KeyValuePair<Control, Orig> kv in origs) { snaps[kv.Key].B = kv.Value.B; ApplyOne(kv.Key); } Cfg.Set("layout", ""); Cfg.Save(); }
    }
}
namespace HamRadioLink.IC7760
{
    public partial class MainForm
    {
        public string TestLayoutSave() { EnterEdit(); PushUndo(); Rectangle b = snaps[bPmax].B; snaps[bPmax].B = new Rectangle(b.X + 60, b.Y - 40, b.Width, b.Height); ApplyOne(bPmax); SaveLayout(); LeaveEdit(); return "enregistre " + snaps[bPmax].B; }
        public string TestLayoutCheck() { return "frozen=" + frozen + " P.MAX B=" + snaps[bPmax].B + " ecran=" + bPmax.Bounds + " dock top=" + (stage.Controls.Count > 0 ? stage.Controls[0].Dock.ToString() : "?"); }
    }
}
namespace HamRadioLink.IC7760
{
    public partial class MainForm
    {
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool PrintWindow(IntPtr h, IntPtr hdc, uint flags);
        public string TestLayoutShot(string path)
        {
            bool noEdit = path.StartsWith("noedit"); if (!noEdit) EnterEdit(); sel.Clear(); sel.Add(bPmax); sel.Add(kPow); Rectangle rp = noEdit ? new Rectangle(100, 100, 50, 50) : RectOf(kWidth); dmode = DragMode.Band; band = new Rectangle(rp.Left - 20, rp.Top - 20, 160, 120); RepaintAll();
            for (int i = 0; i < 6; i++) { Application.DoEvents(); System.Threading.Thread.Sleep(80); }
            Control f = this; using (Bitmap bm = new Bitmap(f.Width, f.Height)) { using (Graphics g = Graphics.FromImage(bm)) { IntPtr hdc = g.GetHdc(); PrintWindow(f.Handle, hdc, 2); g.ReleaseHdc(hdc); } bm.Save(path, System.Drawing.Imaging.ImageFormat.Png); }
            dmode = DragMode.None; dirty = false; if (!noEdit) LeaveEdit(); return "ok";
        }
    }
}
namespace HamRadioLink.IC7760
{
    public partial class MainForm
    {
        // essai : un cran de molette sur le potentiomètre de puissance, avec le réglage commun à 2 puis 10 %
        public string TestWheel()
        {
            System.Text.StringBuilder o = new System.Text.StringBuilder(); kPow.Locked = false; kPow.SetValue(100);
            System.Reflection.MethodInfo mi = typeof(Knob).GetMethod("OnMouseWheel", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            foreach (int pct in new int[] { 2, 10 })
            {
                Knob.WheelPct = pct; kPow.SetValue(100); int v0 = kPow.Value; mi.Invoke(kPow, new object[] { new MouseEventArgs(MouseButtons.None, 0, 5, 5, 120) }); o.AppendLine("pct=" + pct + " min=" + kPow.Min + " max=" + kPow.Max + " avant=" + v0 + " apres=" + kPow.Value);
            }
            o.AppendLine("WheelPct au demarrage lu de la config commune = " + HamRadioLink.Cfg.GetInt("wheelpct", 1)); return o.ToString();
        }
        // essai : clic sur T1 puis STOP, trames CI-V réellement envoyées
        public string TestVoice()
        {
            System.Text.StringBuilder o = new System.Text.StringBuilder(); System.Collections.Generic.List<string> got = new System.Collections.Generic.List<string>();
            Action<string, bool> h = delegate(string s, bool tx) { if (tx) lock (got) got.Add(s); }; rig.Log += h;
            Btn t1 = null, st = null; Action<Control> f = null; f = delegate(Control c) { foreach (Control k in c.Controls) { Btn b = k as Btn; if (b != null && b.Text == "T1") t1 = b; if (b != null && b.Text == "STOP" && b.Width == 70) st = b; f(k); } }; f(this);
            o.AppendLine("T1=" + (t1 != null) + (t1 != null ? " visible=" + t1.Visible + " enabled=" + t1.Enabled + " locked=" + t1.IsLocked : "") + " connecte=" + rig.Connected);
            if (t1 != null) { typeof(Control).GetMethod("OnClick", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(t1, new object[] { EventArgs.Empty }); }
            System.Threading.Thread.Sleep(700); rig.Log -= h; lock (got) foreach (string s in got) if (s.Contains(" 28 ")) o.AppendLine("trame : " + s);
            o.AppendLine("trames TX vues : " + got.Count); return o.ToString();
        }
        // essai : déplace de vrais boutons par la souris simulée et dit où ils se retrouvent
        public string TestLayoutMove(string png)
        {
            System.Text.StringBuilder o = new System.Text.StringBuilder(); try { EnterEdit();
            List<Control> leaves = new List<Control>(); foreach (Control c in paths.Keys) if (c.Visible && IsLeaf(c) && c is Btn && c.Width > 20) leaves.Add(c);
            o.AppendLine("boutons=" + leaves.Count + " scX=" + scX + " scY=" + scY + " toplevel=" + TopLevel);
            int[][] mv = { new[] { 30, 20 }, new[] { 200, 0 }, new[] { 0, 300 }, new[] { -150, -100 } };
            for (int k = 0; k < mv.Length && k < leaves.Count; k++)
            {
                Control c = leaves[k * 7 % leaves.Count]; Rectangle r0 = RectOf(c); Point a = new Point(r0.Left + r0.Width / 2, r0.Top + r0.Height / 2);
                sel.Clear(); LDown(new MouseEventArgs(MouseButtons.Left, 1, a.X, a.Y, 0));
                Point b = new Point(a.X + (int)(mv[k][0] * scX), a.Y + (int)(mv[k][1] * scY)); LMove(new MouseEventArgs(MouseButtons.None, 0, b.X, b.Y, 0)); LUp(new MouseEventArgs(MouseButtons.Left, 1, b.X, b.Y, 0));
                Control p = c.Parent; o.AppendLine("#" + k + " " + paths[c] + " '" + c.Text + "' dep=" + mv[k][0] + "," + mv[k][1] + " avant=" + r0 + " apres=" + RectOf(c) + " bounds=" + c.Bounds + " parent=" + p.GetType().Name + " " + PathOf(p) + " pb=" + p.Bounds + " visible=" + c.Visible + " dansParent=" + p.ClientRectangle.IntersectsWith(c.Bounds) + " tout=" + p.ClientRectangle.Contains(c.Bounds));
            }
            SaveLayout(); string ser = SerializeLayout(); o.AppendLine("sauve=" + ser.Substring(0, Math.Min(400, ser.Length)));
            Dictionary<Control, string> before = new Dictionary<Control, string>(); foreach (Control c in paths.Keys) before[c] = PathOf(c.Parent) + " " + snaps[c].B;
            foreach (KeyValuePair<Control, Orig> kv in origs) { if (kv.Key.Parent != kv.Value.P) kv.Key.Parent = kv.Value.P; snaps[kv.Key].B = kv.Value.B; ApplyOne(kv.Key); }
            LoadSavedLayout(); int diff = 0; foreach (Control c in paths.Keys) if (before[c] != PathOf(c.Parent) + " " + snaps[c].B) { diff++; o.AppendLine("DIFF " + paths[c] + " avant=" + before[c] + " relu=" + PathOf(c.Parent) + " " + snaps[c].B); }
            o.AppendLine("relecture : " + diff + " difference(s)");
            Application.DoEvents(); using (Bitmap bm = new Bitmap(Width, Height)) { using (Graphics g = Graphics.FromImage(bm)) { IntPtr hdc = g.GetHdc(); PrintWindow(Handle, hdc, 2); g.ReleaseHdc(hdc); } bm.Save(png, System.Drawing.Imaging.ImageFormat.Png); }
            } catch (Exception ex) { o.AppendLine("EXC " + ex); } dirty = false; try { LeaveEdit(); } catch { } return o.ToString();
        }
        public string TestLayoutHold() { string dbg = ""; EnterEdit(); sel.Clear(); sel.Add(bPmax); sel.Add(kPow); Rectangle rp = RectOf(kWidth); dmode = DragMode.Band; band = new Rectangle(rp.Left - 20, rp.Top - 20, 160, 120); RepaintAll(); return "frame=" + (frame != null) + " bounds=" + frame.Bounds + " vis=" + frame.Visible + " handle=" + frame.IsHandleCreated + " parent=" + frame.Parent.GetType().Name + " idx=" + Controls.GetChildIndex(frame) + " sel=" + sel.Count + " rectKW=" + rp + " region=" + (frame.Region != null) + " editing=" + editing; }
    }
}
