using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Fenêtre MENU des postes Icom / CI-V : les réglages « 1A 05 xxxx » (SET, SCOPE, DECODE...) documentés dans le manuel CI-V du poste (catalogue CivCatalogs / CivCatalogs2).
    // Chaque réglage est lu avec « 1A 05 xxxx » et écrit avec « 1A 05 xxxx <valeur> » ; la forme de la valeur (marche / arrêt, plage numérique, liste « 00=OFF, 01=ON ») est déduite de la ligne
    // du catalogue. Les réglages dont la donnée n'est pas décrite (« See p. 21 ») sont lus et modifiés en hexadécimal. Export / import TXT : « xxxx=VV ; nom ».
    public class IcomMenuItem
    {
        public string Id, Name, Group, Data, Pre = "05"; public char Kind = 'H'; public int Bytes = 1, Min, Max; public List<KeyValuePair<string, string>> Ch = new List<KeyValuePair<string, string>>();
        public bool Critical { get { return Regex.IsMatch(Group + " " + Name, @"CI-V|Network|IP address|Address|Baud|USB|LAN|Remote|Password|User ID|NTP|Wi-?Fi|Bluetooth|MAC|Subnet|Gateway|DNS|Port|SD Card|Format|Reset"); } }
        public string Cmd { get { return "1A" + Pre + Id; } }
    }

    public static class IcomMenuData
    {
        // éléments « 1A 05 » du catalogue du poste (liste vide si le catalogue n'en a pas)
        public static List<IcomMenuItem> Items(string key)
        {
            List<IcomMenuItem> r = new List<IcomMenuItem>(); string t; if (key == null || !CivCatalogs.D.TryGetValue(key, out t)) return r; HashSet<string> seen = new HashSet<string>();
            foreach (string line in t.Split('\n'))
            {
                string[] p = line.TrimEnd('\r').Split('|'); if (p.Length < 4 || p[0] != "1A") continue; string sub = p[1].Replace(" ", "").ToUpperInvariant();
                bool m01 = key == "ic718" && Regex.IsMatch(sub, "^01[0-9A-F]{2}$"); bool m03 = (key == "ic7200" || key == "ic703") && Regex.IsMatch(sub, "^03[0-9A-F]{2}$"); if (!(m03 || m01 || Regex.IsMatch(sub, "^05([0-9A-F]{4}|[0-9A-F]{2})$")) || !seen.Add(sub)) continue;   // 1A 05 xxxx (xx pour IC-746PRO / 7400 / 756PRO), IC-7200 : 1A 03 xx
                IcomMenuItem it = new IcomMenuItem(); it.Id = sub.Substring(2); if (m03) it.Pre = "03"; if (m01) it.Pre = "01"; it.Data = p[2].Trim(); string nm = p[3].Trim(); it.Group = "";
                Match g = Regex.Match(nm, @"^\[([^\]]*)\]\s*(.*)$"); if (g.Success) { it.Group = g.Groups[1].Value.Trim(); nm = g.Groups[2].Value.Trim(); }
                it.Name = nm; Classify(it); r.Add(it);
            }
            r.Sort(delegate(IcomMenuItem a, IcomMenuItem b) { return string.CompareOrdinal(a.Id, b.Id); });
            // sans chemin dans le catalogue : paquets de 100 numéros
            foreach (IcomMenuItem it in r) if (it.Group.Length == 0) { int n = int.Parse(it.Id); it.Group = "Menus " + (n / 100 * 100).ToString("0000") + " à " + (n / 100 * 100 + 99).ToString("0000"); }
            return r;
        }
        static void Classify(IcomMenuItem it)
        {
            string d = it.Data; Match m;
            // liste « 00=OFF, 01=ON » dans le nom
            foreach (Match c in Regex.Matches(it.Name, @"(?<![0-9])(\d{1,2})\s*=\s*([^,;()]+?)(?=\s*(?:,|;|\)|$|\d{2}\s*=))")) it.Ch.Add(new KeyValuePair<string, string>(c.Groups[1].Value.PadLeft(2, '0'), c.Groups[2].Value.Trim()));
            if ((m = Regex.Match(d, @"(\d{2}) (\d{2})\s*(?:~|to)\s*(\d{2}) (\d{2})")).Success) { it.Kind = 'N'; it.Bytes = 2; it.Min = int.Parse(m.Groups[1].Value + m.Groups[2].Value); it.Max = int.Parse(m.Groups[3].Value + m.Groups[4].Value); }
            else if ((m = Regex.Match(d, @"(?<![0-9])(\d{4})\s*(?:~|to)\s*(\d{4})")).Success) { it.Kind = 'N'; it.Bytes = 2; it.Min = int.Parse(m.Groups[1].Value); it.Max = int.Parse(m.Groups[2].Value); }
            else if ((m = Regex.Match(d, @"(?<![0-9])(\d{2})\s*(?:/|or)\s*(\d{2})(?![0-9])")).Success) { it.Kind = 'T'; it.Min = int.Parse(m.Groups[1].Value); it.Max = int.Parse(m.Groups[2].Value); }
            else if ((m = Regex.Match(d, @"(?<![0-9])(\d{2})\s*(?:~|to)\s*(\d{2})(?![0-9])")).Success) { it.Kind = 'N'; it.Min = int.Parse(m.Groups[1].Value); it.Max = int.Parse(m.Groups[2].Value); }
            if (it.Kind != 'H' && it.Ch.Count >= 2) { List<KeyValuePair<string, string>> ok = new List<KeyValuePair<string, string>>(); foreach (KeyValuePair<string, string> c in it.Ch) { int v; if (it.Bytes == 1 && int.TryParse(c.Key, out v) && v >= it.Min && v <= it.Max) ok.Add(c); } it.Ch = ok; if (it.Ch.Count >= 2) it.Kind = 'C'; } else it.Ch.Clear();
            if (it.Kind == 'T' && it.Ch.Count < 2) { it.Kind = 'C'; it.Ch.Clear(); it.Ch.Add(new KeyValuePair<string, string>("00", "OFF")); it.Ch.Add(new KeyValuePair<string, string>("01", "ON")); }
        }
        public static List<string> Groups(List<IcomMenuItem> l) { List<string> g = new List<string>(); foreach (IcomMenuItem it in l) if (!g.Contains(it.Group)) g.Add(it.Group); return g; }

        // texte exporté
        public static string Export(string model, List<IcomMenuItem> items, Dictionary<string, string> vals)
        {
            StringBuilder sb = new StringBuilder(); sb.AppendLine("# HamRadioLink : menu " + model + " (CI-V 1A 05 xxxx) ; une ligne = numéro à 4 chiffres = valeur hexadécimale ; nom");
            foreach (IcomMenuItem it in items) { string v; if (vals.TryGetValue(it.Id, out v) && v.Length > 0) sb.AppendLine(it.Id + "=" + v + " ; " + (it.Group.Length > 0 ? it.Group + " > " : "") + it.Name); }
            return sb.ToString();
        }
        public static Dictionary<string, string> ParseImport(string text)
        {
            Dictionary<string, string> d = new Dictionary<string, string>();
            foreach (string raw in text.Replace("\r\n", "\n").Split('\n')) { Match m = Regex.Match(raw.Trim(), @"^([0-9A-Fa-f]{2,4})\s*=\s*([0-9A-Fa-f]{2,16})\b"); if (m.Success && m.Groups[2].Value.Length % 2 == 0) d[m.Groups[1].Value.ToUpperInvariant()] = m.Groups[2].Value.ToUpperInvariant(); }
            return d;
        }
        // valeur d'un élément -> octets en texte hexadécimal (BCD pour les plages de plusieurs octets)
        public static string Encode(IcomMenuItem it, int v) { return v.ToString().PadLeft(it.Bytes * 2, '0'); }
    }

    public class IcomMenuForm : Form
    {
        static IcomMenuForm inst;
        public static void Open(Rig rig, Form owner)
        {
            if (inst != null && !inst.IsDisposed) { inst.WindowState = FormWindowState.Normal; inst.BringToFront(); inst.Activate(); return; }
            inst = new IcomMenuForm(rig); inst.Show(owner);
        }
        static readonly Color Back = Color.FromArgb(34, 36, 40), Pan = Color.FromArgb(52, 54, 60), Txt = Color.FromArgb(228, 228, 228);
        readonly Rig rig; readonly List<IcomMenuItem> items; readonly List<string> groups; readonly ListBox lb; readonly Panel rows; readonly Label status;
        readonly Dictionary<string, string> vals = new Dictionary<string, string>(); readonly Dictionary<string, Control> ed = new Dictionary<string, Control>();
        readonly Dictionary<string, string> pending = new Dictionary<string, string>(); readonly System.Windows.Forms.Timer deb; bool loading; volatile bool stop; int gen;

        IcomMenuForm(Rig rig)
        {
            this.rig = rig; items = IcomMenuData.Items(rig.Def.CivCat); groups = IcomMenuData.Groups(items); AutoScaleMode = AutoScaleMode.None; Text = "MENU — " + rig.Def.Name + " (CI-V 1A 05)";
            MinimumSize = new Size(820, 520); BackColor = Back; ForeColor = Txt; Font = new Font("Segoe UI", 9.5f); Icon = Application.OpenForms.Count > 0 ? Application.OpenForms[0].Icon : null;
            Rectangle wa = (Application.OpenForms.Count > 0 ? Screen.FromControl(Application.OpenForms[0]) : Screen.PrimaryScreen).WorkingArea; ClientSize = new Size(Math.Min(1060, wa.Width - 24), Math.Max(480, wa.Height - 60));
            StartPosition = FormStartPosition.Manual; Location = new Point(wa.Left + Math.Max(0, (wa.Width - Width) / 2), wa.Top);
            lb = new ListBox { Left = 10, Top = 10, Width = 270, Height = ClientSize.Height - 66, Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left, BackColor = Pan, ForeColor = Txt, BorderStyle = BorderStyle.None, IntegralHeight = false };
            foreach (string g in groups) lb.Items.Add(g + "  (" + items.FindAll(delegate(IcomMenuItem i) { return i.Group == g; }).Count + ")");
            lb.AccessibleName = "chapitres du menu"; lb.SelectedIndexChanged += delegate { if (lb.SelectedIndex >= 0) ShowGroup(lb.SelectedIndex); }; Controls.Add(lb);
            rows = new Panel { Left = 290, Top = 10, Width = ClientSize.Width - 300, Height = ClientSize.Height - 66, Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right, AutoScroll = true, BackColor = Back }; Controls.Add(rows);
            status = new Label { Left = 10, Top = ClientSize.Height - 50, Width = ClientSize.Width - 420, Height = 40, Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right, ForeColor = Color.FromArgb(170, 170, 170) }; Controls.Add(status);
            Button b1 = Btn("Tout lire", ClientSize.Width - 400, delegate { ReadAll(null); }), b2 = Btn("Exporter (TXT)…", ClientSize.Width - 270, delegate { Export(); }), b3 = Btn("Importer (TXT)…", ClientSize.Width - 140, delegate { Import(); });
            deb = new System.Windows.Forms.Timer { Interval = 600 }; deb.Tick += delegate { deb.Stop(); Flush(); };
            FormClosed += delegate { stop = true; deb.Stop(); deb.Dispose(); inst = null; };
            Shown += delegate { if (items.Count == 0) Say("Pas de réglages 1A 05 dans le catalogue de ce poste."); else lb.SelectedIndex = 0; };
        }
        Button Btn(string t, int x, EventHandler h)
        {
            Button b = new Button { Text = t, Left = x, Top = ClientSize.Height - 48, Width = 126, Height = 32, FlatStyle = FlatStyle.Flat, BackColor = Pan, ForeColor = Txt, Anchor = AnchorStyles.Bottom | AnchorStyles.Right }; b.Click += h; Controls.Add(b); return b;
        }
        void Say(string s) { try { if (IsHandleCreated) BeginInvoke(new Action(delegate { status.Text = s; })); } catch { } }

        List<IcomMenuItem> Of(string g) { return items.FindAll(delegate(IcomMenuItem i) { return i.Group == g; }); }
        void ShowGroup(int gi)
        {
            gen++; stop = false; rows.SuspendLayout(); rows.Controls.Clear(); ed.Clear(); int y = 6; loading = true; List<IcomMenuItem> l = Of(groups[gi]);
            foreach (IcomMenuItem it in l)
            {
                Label n = new Label { Left = 4, Top = y + 4, Width = rows.ClientSize.Width - 330, Height = 34, Text = it.Id + "  " + it.Name + (it.Critical ? "  (sensible)" : ""), ForeColor = it.Critical ? Color.FromArgb(255, 190, 90) : Txt, AutoEllipsis = true };
                new ToolTip().SetToolTip(n, "1A " + it.Pre + " " + it.Id + " — données : " + it.Data + "\n" + it.Name); rows.Controls.Add(n); Control c = MakeEditor(it, y); c.Tag = it; c.AccessibleName = it.Id + ", " + it.Name + (it.Critical ? ", réglage sensible" : ""); rows.Controls.Add(c); ed[it.Id] = c; y += 42;
                string v; if (vals.TryGetValue(it.Id, out v)) Show(it, v);
            }
            rows.ResumeLayout(); loading = false; ReadAll(l);
        }
        Control MakeEditor(IcomMenuItem it, int y)
        {
            int x = rows.ClientSize.Width - 320; EventHandler h = delegate(object s, EventArgs e) { if (!loading) Queue(it, (Control)s); };
            if (it.Kind == 'C') { ComboBox c = new ComboBox { Left = x, Top = y + 3, Width = 300, DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Pan, ForeColor = Txt, FlatStyle = FlatStyle.Flat }; foreach (KeyValuePair<string, string> k in it.Ch) c.Items.Add(k.Key + " = " + k.Value); c.SelectedIndexChanged += h; return c; }
            if (it.Kind == 'N') { NumericUpDown c = new NumericUpDown { Left = x, Top = y + 3, Width = 120, Minimum = it.Min, Maximum = it.Max, BackColor = Pan, ForeColor = Txt }; c.ValueChanged += h; return c; }
            TextBox t = new TextBox { Left = x, Top = y + 3, Width = 300, BackColor = Pan, ForeColor = Txt, BorderStyle = BorderStyle.FixedSingle }; t.TextChanged += h; return t;
        }
        // valeur lue (hex) -> contrôle
        void Show(IcomMenuItem it, string hex)
        {
            Control c; if (!ed.TryGetValue(it.Id, out c)) return; bool ol = loading; loading = true;
            try
            {
                if (it.Kind == 'C') { ComboBox cb = (ComboBox)c; int i = it.Ch.FindIndex(delegate(KeyValuePair<string, string> k) { return k.Key == hex.PadLeft(2, '0'); }); cb.SelectedIndex = i; if (i < 0) cb.Text = hex; }
                else if (it.Kind == 'N') { int v; if (int.TryParse(hex, out v)) ((NumericUpDown)c).Value = Math.Max(it.Min, Math.Min(it.Max, v)); }
                else c.Text = hex;
            }
            catch { }
            loading = ol;
        }
        void Queue(IcomMenuItem it, Control c)
        {
            string hex = null;
            if (it.Kind == 'C') { int i = ((ComboBox)c).SelectedIndex; if (i >= 0) hex = it.Ch[i].Key; }
            else if (it.Kind == 'N') hex = IcomMenuData.Encode(it, (int)((NumericUpDown)c).Value);
            else { string t = c.Text.Trim().ToUpperInvariant(); if (Regex.IsMatch(t, "^([0-9A-F]{2})+$")) hex = t; }
            if (hex == null) return; pending[it.Id] = hex; deb.Stop(); deb.Start();
        }
        void Flush()
        {
            if (pending.Count == 0) return; List<KeyValuePair<string, string>> l = new List<KeyValuePair<string, string>>(pending); pending.Clear();
            foreach (KeyValuePair<string, string> kv in l) { rig.Raw((items.Find(delegate(IcomMenuItem q) { return q.Id == kv.Key; }) ?? new IcomMenuItem()).Cmd.Substring(0, 4) + kv.Key + kv.Value + ";"); vals[kv.Key] = kv.Value; }
            Say(l.Count + " réglage(s) envoyé(s) au poste : " + l[l.Count - 1].Key + " = " + l[l.Count - 1].Value);
        }
        string Read(IcomMenuItem it)
        {
            string a = rig.AskPrefix(it.Cmd + ";", it.Cmd, 1500); if (a == null) return null; string v = a.Substring(it.Cmd.Length).TrimEnd(';').Trim(); return v.Length > 0 ? v : null;
        }
        // lecture en tâche de fond (le groupe affiché, ou tout si l == null)
        void ReadAll(List<IcomMenuItem> l)
        {
            int g = gen; bool all = l == null; List<IcomMenuItem> todo = all ? new List<IcomMenuItem>(items) : l;
            ThreadPool.QueueUserWorkItem(delegate
            {
                int n = 0, bad = 0;
                foreach (IcomMenuItem it in todo)
                {
                    if (stop || IsDisposed || (!all && g != gen)) return; string v = Read(it); n++;
                    if (v == null) bad++; else { lock (vals) vals[it.Id] = v; try { BeginInvoke(new Action(delegate { if (g == gen || all) Show(it, v); })); } catch { return; } }
                    if (all && n % 10 == 0) Say("Lecture du poste : " + n + " / " + todo.Count);
                }
                Say((all ? "Lecture terminée : " : "Groupe lu : ") + (n - bad) + " valeur(s)" + (bad > 0 ? ", " + bad + " sans réponse" : "") + ".");
            });
        }
        void Export()
        {
            using (SaveFileDialog sf = new SaveFileDialog { Filter = "Texte (*.txt)|*.txt", FileName = "menu-" + rig.Def.Key + ".txt" })
            {
                if (sf.ShowDialog(this) != DialogResult.OK) return; string f = sf.FileName;
                if (vals.Count < items.Count && MessageBox.Show(this, "Seules " + vals.Count + " valeurs sur " + items.Count + " ont été lues. Lire d'abord tout le menu dans le poste ? (quelques minutes)", "Exporter", MessageBoxButtons.YesNo) == DialogResult.Yes)
                {
                    ThreadPool.QueueUserWorkItem(delegate { int n = 0; foreach (IcomMenuItem it in items) { if (stop) return; string v = Read(it); if (v != null) lock (vals) vals[it.Id] = v; if (++n % 10 == 0) Say("Lecture du poste : " + n + " / " + items.Count); } Save(f); });
                    return;
                }
                Save(f);
            }
        }
        void Save(string f) { try { File.WriteAllText(f, IcomMenuData.Export(rig.Def.Name, items, vals), new UTF8Encoding(true)); Say("Exporté : " + f + " (" + vals.Count + " réglages)."); } catch (Exception e) { Say("Export impossible : " + e.Message); } }
        void Import()
        {
            using (OpenFileDialog of = new OpenFileDialog { Filter = "Texte (*.txt)|*.txt" })
            {
                if (of.ShowDialog(this) != DialogResult.OK) return; Dictionary<string, string> d; try { d = IcomMenuData.ParseImport(File.ReadAllText(of.FileName, Encoding.UTF8)); } catch (Exception e) { Say("Lecture impossible : " + e.Message); return; }
                List<IcomMenuItem> send = new List<IcomMenuItem>(); int skipped = 0, unknown = 0;
                foreach (KeyValuePair<string, string> kv in d) { IcomMenuItem it = items.Find(delegate(IcomMenuItem i) { return i.Id == kv.Key; }); if (it == null) unknown++; else if (it.Critical) skipped++; else send.Add(it); }
                if (send.Count == 0) { Say("Rien à envoyer (" + d.Count + " lignes lues, " + unknown + " inconnues, " + skipped + " sensibles ignorées)."); return; }
                if (MessageBox.Show(this, "Envoyer " + send.Count + " réglages au poste " + rig.Def.Name + " ?\n(" + skipped + " réglages sensibles — réseau, CI-V, USB, carte SD — ne sont jamais écrits par l'import, " + unknown + " numéros inconnus ignorés.)", "Importer", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
                ThreadPool.QueueUserWorkItem(delegate { int n = 0; foreach (IcomMenuItem it in send) { if (stop) return; rig.Raw(it.Cmd + d[it.Id] + ";"); lock (vals) vals[it.Id] = d[it.Id]; Thread.Sleep(120); n++; } Say(n + " réglages envoyés au poste."); });
            }
        }
    }
}
