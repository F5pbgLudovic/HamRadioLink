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
    // Menu du poste Elecraft : K3 / K3S (MN = choix de l'entrée, MP = paramètre 8 bits) et K4 (ME = paramètre, MEDF = définition) avec export / import TXT.
    // Sources : K3 / KX3 / KX2 Programmer's Reference rev. G5 (Manuels-CAT\k3g5.pdf : MN, tableau 5, MP) et K4 Programmer's Reference (Manuels-CAT\k4.pdf : « Menu Access Commands »).
    // K3 : seules les entrées marquées « lisibles par MP » répondent ; les autres renvoient « ?; » (affichées « non accessible par CAT »). Pas de liste de valeurs : la valeur est le nombre 0-255 de MP
    // (à déterminer en réglant l'entrée sur le poste puis en lisant MP;). K4 : la définition (nom, format) vient du poste lui-même (MEDFiiii;), les numéros 0001 à 0120 sont interrogés.
    public static class KwElMenu
    {
        public static bool Has(string key) { key = Radios.Fam(key); return key == "k3" || key == "kx3" || key == "kx2" || key == "k4"; }
        static Form open;
        public static void Open(Rig rig, IWin32Window owner)
        {
            if (open != null && !open.IsDisposed) { open.Activate(); return; }
            open = new KwElMenuForm(rig); open.Show(owner);
        }
        // K3 : tableau 5 « K3 MN values » (nnn = numéro d'entrée)
        public static readonly string[] K3Names = {
            "ALARM", "IAMBIC", "LCD ADJ", "LCD BRT", "LED BRT", "MSG RPT", "PADDLE", "RPT OFS", "RX EQ", "TX EQ",
            "VOX GN", "ANTIVOX", "WEIGHT", "2 TONE", "AFV TIM", "MIC+LIN", "TX DLY", "AGC SLP", "FM MODE", "DIGOUT1",
            "AGC HLD", "FM DEV", "EXT ALC", "KAT3", "BAT MIN", "TX INH", "SER NUM", "TXG VCE", "FW REVS", "DATE",
            "DATE MD", "DDS FRQ", "LIN OUT", "KIO3", "ADC REF", "RFI DET", "KDVR3", "AGC-S", "FLx BW", "FLx FRQ",
            "FLx GN", "FLx ON", "FLTX md", "FP TEMP", "FSK POL", "AUTOINF", "KBPF3", "AF LIM", "KNB3", "KRC2 AC",
            "KRX3", "KXV3", "LCD TST", "MIC SEL", "NB SAVE", "KPA3", "PA TEMP", "RS232", "TUN PWR", "SYNC DT",
            "SMTR MD", "AGC-F", "REF CAL", "SQ MAIN", "SQ SUB", "SMTR OF", "SMTR SC", "SMTR PK", "SPLT SV", "SPKRS",
            "SW TEST", "SW TONE", "TECH MD", "TIME", "AGC THR", "PTT RLS", "BND MAP", "TTY LTR", "TX ALC", "TXGN pwr",
            "SUB AF", "PWR SET", "MIC BTN", "VCO MD", "VFO CTS", "VFO FST", "VFO IND", "VFO OFS", "WMTR pwr", "XVx ON",
            "XVx RF", "XVx IF", "XVx PWR", "XVx OFS", "XVx ADR", "AF GAIN", "TX ESSB", "SPKR+PH", "VFO B->A", "AGC PLS",
            "RIT CLR", "TX GATE", "MEM 0-9", "PTT KEY", "VFO CRS", "AFX MD", "SIG RMV", "AFSK TX", "AGC DCY", "PB CTRL",
            "MACRO x", "L-MIX-R", "CW QRQ", "TX DVR", "TX MON", "DUAL PB", "VFO LNK", "ATTEN", "PREAMP2" };
        static readonly Regex K3Critical = new Regex(@"^(RS232|TX INH|SER NUM|FW REVS|REF CAL|KRX3|KXV3|KPA3|KAT3|KBPF3|KDVR3|KIO3|KRC2 AC|KNB3|TECH MD|WMTR pwr|PWR SET|TXGN pwr|TUN PWR|DDS FRQ|ADC REF|WATTMTR|TX BIAS|TX GAIN|TXCRNUL|TXSBNUL|RXSBNUL|BAT CHG|ATU DATA|PA MODE|XVx)");
        static readonly Regex K4Critical = new Regex(@"(?i)Serial|Baud|TX Inhibit|Gain Cal|Wattmeter|Reference|Radio Type|Serial Number|IP Address|Option|Per-Band Power|TX ALC");
        public static bool Critical(string key, string name) { return key != "k4" ? K3Critical.IsMatch(name ?? "") : K4Critical.IsMatch(name ?? ""); }

        // ---- échanges avec le poste
        // K3 : MNnnn; puis MP; (réponse MPnnn;) ; null = entrée non accessible par CAT. MN255; referme le menu.
        public static string ReadK3(Rig rig, int n)
        {
            rig.Raw("MN" + n.ToString("000") + ";"); Thread.Sleep(120);
            string a = rig.AskPrefix("MP;", "MP", 700); if (a == null) a = rig.AskPrefix("MP;", "MP", 700);
            if (a == null) return null; a = a.Trim(); if (a.Length < 3 || !a.StartsWith("MP")) return null; return a.Substring(2).TrimEnd(';');
        }
        public static string WriteK3(Rig rig, int n, string val)
        {
            int v; if (!int.TryParse(val.Trim(), out v) || v < 0 || v > 255) return null;
            rig.Raw("MN" + n.ToString("000") + ";"); Thread.Sleep(120); rig.Raw("MP" + v.ToString("000") + ";"); Thread.Sleep(250);
            return ReadK3(rig, n);
        }
        public static void CloseK3(Rig rig) { rig.Raw("MN255;"); }
        // K4 : MEDFiiii; (définition) et MEiiii; (réponse MEiiii.valeur;)
        public static string DefK4(Rig rig, int id)
        {
            string p = "MEDF" + id.ToString("0000"); string a = rig.AskPrefix(p + ";", p, 600); if (a == null) return null; a = a.Trim().TrimEnd(';'); return a.Length > p.Length ? a.Substring(p.Length).Trim() : "";
        }
        public static string ReadK4(Rig rig, int id)
        {
            string p = "ME" + id.ToString("0000"); string a = rig.AskPrefix(p + ";", p, 600); if (a == null) a = rig.AskPrefix(p + ";", p, 600);
            if (a == null) return null; a = a.Trim().TrimEnd(';'); string r = a.Substring(p.Length); if (r.StartsWith(".")) r = r.Substring(1); return r;
        }
        public static string WriteK4(Rig rig, int id, string val)
        {
            rig.Raw("ME" + id.ToString("0000") + "." + val.Trim() + ";"); Thread.Sleep(250); return ReadK4(rig, id);
        }
    }

    public class KwElMenuForm : Form
    {
        readonly Rig rig; readonly string key; readonly bool k3; readonly DataGridView grid; readonly Label status; readonly Button btnRead, btnStop, btnExp, btnImp, btnSet; readonly TextBox tbVal;
        volatile bool stop, busy; readonly List<string[]> rows = new List<string[]>();   // id, nom / définition, valeur

        public KwElMenuForm(Rig r)
        {
            rig = r; key = Radios.Fam(r.Def.Key); k3 = key != "k4"; Text = "Menu du poste " + r.Def.Name + (k3 ? " (MN / MP : entrées marquées ‡ du manuel)" : " (ME / MEDF)"); Size = new Size(900, 700); StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.FromArgb(20, 24, 34); ForeColor = Color.Gainsboro;
            Panel top = new Panel(); top.Dock = DockStyle.Top; top.Height = 44;
            btnRead = Mk("Lire tout", 6); btnStop = Mk("Arrêter", 100); btnExp = Mk("Exporter TXT", 194); btnImp = Mk("Importer TXT", 300);
            Label l = new Label(); l.Text = "Valeur :"; l.Left = 420; l.Top = 14; l.AutoSize = true; tbVal = new TextBox(); tbVal.Left = 480; tbVal.Top = 10; tbVal.Width = 120; btnSet = Mk("Écrire", 610);
            top.Controls.AddRange(new Control[] { btnRead, btnStop, btnExp, btnImp, l, tbVal, btnSet });
            grid = new Journal.SmoothGrid(); grid.Dock = DockStyle.Fill; grid.AllowUserToAddRows = false; grid.ReadOnly = true; grid.RowHeadersVisible = false; grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.BackgroundColor = Color.FromArgb(24, 28, 40); grid.DefaultCellStyle.BackColor = Color.FromArgb(24, 28, 40); grid.DefaultCellStyle.ForeColor = Color.Gainsboro; grid.EnableHeadersVisualStyles = false; grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(40, 46, 64); grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            grid.Columns.Add("n", "N°"); grid.Columns.Add("nom", k3 ? "Entrée" : "Définition (MEDF)"); grid.Columns.Add("val", k3 ? "Valeur MP (0-255)" : "Valeur ME"); grid.Columns[0].Width = 60; grid.Columns[1].Width = 520; grid.Columns[2].Width = 200;
            status = new Label(); status.Dock = DockStyle.Bottom; status.Height = 40; status.Padding = new Padding(6, 4, 6, 4);
            status.Text = k3 ? "K3 : MN nnn choisit l'entrée, MP lit / écrit sa valeur (nombre 0-255, voir K3 Programmer's Reference, MN / MP). Les entrées sans le repère MP répondent « ?; »." : "K4 : le poste donne lui-même le nom et le format de chaque entrée (MEDFiiii;) ; valeurs lues / écrites par MEiiii;.";
            Controls.Add(grid); Controls.Add(top); Controls.Add(status);
            if (k3) foreach (string e in KwElMenuData.For(key)) { string[] q = e.Split('|'); rows.Add(new string[] { q[0], q[1], "", q[2] }); }   // numéro MN, nom, valeur, 1 = lisible par MP
            Fill();
            btnRead.Click += delegate { Start(false); }; btnStop.Click += delegate { stop = true; }; btnExp.Click += delegate { Export(); }; btnImp.Click += delegate { Import(); }; btnSet.Click += delegate { SetSel(); }; NavList.Of(tbVal).Enter = SetSel;
            FormClosed += delegate { stop = true; };
            grid.AccessibleName = "menus du poste"; NavList nav = NavList.Of(grid); nav.Row = delegate(int i) { int no; string v = i < rows.Count ? rows[i][2] : ""; return i >= rows.Count ? null : "menu " + (int.TryParse(rows[i][0], out no) ? no.ToString() : rows[i][0]) + ", " + VoiceNames.Raw(VoiceNames.Clean(rows[i][1])) + ", " + (v.Length > 0 ? VoiceNames.Say(v, "") : "valeur pas encore lue"); };
            nav.Enter = delegate { if (grid.CurrentRow != null) tbVal.Text = Convert.ToString(grid.CurrentRow.Cells[2].Value); tbVal.SelectAll(); tbVal.Focus(); };      // Entrée sur une ligne : sa valeur à modifier, puis « Écrire »
        }
        Button Mk(string t, int x) { Button b = new Button(); b.Text = t; b.Left = x; b.Top = 8; b.Width = 88; b.Height = 28; b.FlatStyle = FlatStyle.Flat; b.BackColor = Color.FromArgb(44, 50, 70); b.ForeColor = Color.White; return b; }
        void Fill() { grid.Rows.Clear(); foreach (string[] r in rows) grid.Rows.Add(r[0], r[1], r[2]); }
        void Ui(Action a) { if (IsDisposed) return; try { BeginInvoke(a); } catch { } }
        void Start(bool unused)
        {
            if (busy) return; busy = true; stop = false;
            Thread t = new Thread(delegate()
            {
                try
                {
                    if (k3) { for (int i = 0; i < rows.Count && !stop; i++) { int idx = i; string v = rows[i][3] == "1" ? KwElMenu.ReadK3(rig, int.Parse(rows[i][0])) : null; rows[idx][2] = v ?? "non accessible par CAT"; Ui(delegate { if (idx < grid.Rows.Count) grid.Rows[idx].Cells[2].Value = rows[idx][2]; status.Text = "Lecture " + idx + " / " + rows.Count; }); } KwElMenu.CloseK3(rig); }
                    else
                    {
                        if (rows.Count == 0) { for (int id = 1; id <= 120 && !stop; id++) { string d = KwElMenu.DefK4(rig, id); if (d != null) { string v0 = KwElMenu.ReadK4(rig, id); rows.Add(new string[] { id.ToString("0000"), d, v0 ?? "" }); int c = id; Ui(delegate { status.Text = "Lecture du menu " + c + " / 120"; }); } } Ui(Fill); }
                        else for (int i = 0; i < rows.Count && !stop; i++) { int idx = i; string v = KwElMenu.ReadK4(rig, int.Parse(rows[i][0])); if (v != null) rows[idx][2] = v; Ui(delegate { if (idx < grid.Rows.Count) grid.Rows[idx].Cells[2].Value = rows[idx][2]; }); }
                    }
                    Ui(delegate { status.Text = "Lecture terminée (" + rows.Count + " entrées)."; });
                }
                finally { busy = false; }
            });
            t.IsBackground = true; t.Start();
        }
        bool Confirm(string name) { return !KwElMenu.Critical(key, name) || MessageBox.Show(this, "« " + name + " » est un réglage sensible (liaison CAT, étalonnage, options, inhibition d'émission). Écrire quand même ?", "Menu du poste", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes; }
        string Send(int idx, string val)
        {
            if (k3) { if (rows[idx][3] != "1") return null; string r = KwElMenu.WriteK3(rig, int.Parse(rows[idx][0]), val); KwElMenu.CloseK3(rig); return r; }
            return KwElMenu.WriteK4(rig, int.Parse(rows[idx][0]), val);
        }
        void SetSel()
        {
            if (busy || grid.CurrentRow == null) return; int idx = grid.CurrentRow.Index; if (idx < 0 || idx >= rows.Count) return;
            if (!Confirm(rows[idx][1])) return; busy = true;
            Thread t = new Thread(delegate() { try { string r = Send(idx, tbVal.Text); Ui(delegate { rows[idx][2] = r ?? "pas de réponse (refusé)"; grid.Rows[idx].Cells[2].Value = rows[idx][2]; }); } finally { busy = false; } });
            t.IsBackground = true; t.Start();
        }
        void Export()
        {
            using (SaveFileDialog d = new SaveFileDialog())
            {
                d.Filter = "Texte (*.txt)|*.txt"; d.FileName = "menu-" + key + ".txt"; if (d.ShowDialog(this) != DialogResult.OK) return;
                StringBuilder sb = new StringBuilder("# Menu du poste " + rig.Def.Name + " : numéro<TAB>nom<TAB>valeur (importable)\r\n");
                foreach (string[] r in rows) sb.Append(r[0]).Append('\t').Append(r[1]).Append('\t').Append(r[2]).Append("\r\n");
                File.WriteAllText(d.FileName, sb.ToString(), new UTF8Encoding(true)); status.Text = "Exporté : " + d.FileName;
            }
        }
        void Import()
        {
            if (busy) return; string text;
            using (OpenFileDialog d = new OpenFileDialog()) { d.Filter = "Texte (*.txt)|*.txt"; if (d.ShowDialog(this) != DialogResult.OK) return; text = File.ReadAllText(d.FileName, Encoding.UTF8); }
            List<string[]> todo = new List<string[]>();
            foreach (string line in text.Split('\n')) { string s = line.TrimEnd('\r'); if (s.Length == 0 || s[0] == '#') continue; string[] p = s.Split('\t'); if (p.Length >= 3 && Regex.IsMatch(p[2].Trim(), @"^-?\d+(\.\d+)?$|^[A-Za-z0-9 +\-/\.,:]+$") && p[2] != "non accessible par CAT") todo.Add(p); }
            if (todo.Count == 0) { status.Text = "Rien à importer."; return; }
            if (MessageBox.Show(this, todo.Count + " entrées vont être écrites dans le poste (les réglages sensibles sont ignorés). Continuer ?", "Import du menu", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            busy = true;
            Thread t = new Thread(delegate()
            {
                int n = 0;
                try
                {
                    foreach (string[] p in todo)
                    {
                        if (KwElMenu.Critical(key, p[1])) continue; int idx = rows.FindIndex(delegate(string[] r) { return r[0] == p[0]; }); if (idx < 0) continue; if (rows[idx][2] == p[2].Trim()) continue;
                        string r2 = Send(idx, p[2]); if (r2 != null) { rows[idx][2] = r2; int ii = idx; Ui(delegate { grid.Rows[ii].Cells[2].Value = rows[ii][2]; }); n++; }
                    }
                    int cnt = n; Ui(delegate { status.Text = "Import terminé : " + cnt + " entrées écrites."; });
                }
                finally { busy = false; }
            });
            t.IsBackground = true; t.Start();
        }
    }
}
