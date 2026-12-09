using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Programmes lancés en même temps que HamRadioLink (Paramètres > Programmes au démarrage)
    public static class StartupProgs
    {
        public class Item { public string Path; public bool On = true; }
        static bool launched;

        public static List<Item> Load()
        {
            List<Item> l = new List<Item>(); int n = Cfg.GetInt("startup.n", 0);
            for (int i = 0; i < n; i++) { string p = Cfg.Get("startup." + i + ".path", ""); if (p.Length > 0) { Item it = new Item(); it.Path = p; it.On = Cfg.GetBool("startup." + i + ".on", true); l.Add(it); } }
            return l;
        }
        public static void Save(List<Item> l)
        {
            Cfg.RemovePrefix("startup."); Cfg.SetInt("startup.n", l.Count);
            for (int i = 0; i < l.Count; i++) { Cfg.Set("startup." + i + ".path", l[i].Path); Cfg.SetBool("startup." + i + ".on", l[i].On); }
            Cfg.Save();
        }
        public static int Delay { get { return Math.Max(0, Math.Min(120, Cfg.GetInt("startup.delay", 2))); } set { Cfg.SetInt("startup.delay", Math.Max(0, Math.Min(120, value))); Cfg.Save(); } }

        // cible d'un raccourci .lnk (chemin vide si illisible)
        public static string Target(string path)
        {
            if (!path.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase)) return path;
            try
            {
                Type t = Type.GetTypeFromProgID("WScript.Shell"); object sh = Activator.CreateInstance(t);
                object lk = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, sh, new object[] { path });
                return (string)lk.GetType().InvokeMember("TargetPath", BindingFlags.GetProperty, null, lk, null) ?? "";
            }
            catch { return ""; }
        }
        public static string Name(string path) { return System.IO.Path.GetFileNameWithoutExtension(path); }

        static bool Running(string path)
        {
            try { string t = Target(path); if (t.Length == 0 || !t.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) return false; return Process.GetProcessesByName(System.IO.Path.GetFileNameWithoutExtension(t)).Length > 0; }
            catch { return false; }
        }

        // appelé une fois au démarrage ; jamais sur la copie de test (--virtual)
        public static void RunAtStart()
        {
            if (launched) return; launched = true;
            if (Environment.GetCommandLineArgs().Any(a => a == "--virtual") || Environment.GetEnvironmentVariable("HRL_ONLY") != null) return;
            List<Item> l = Load().Where(i => i.On).ToList(); if (l.Count == 0) return;
            Thread th = new Thread(delegate() { foreach (Item it in l) { LaunchOne(it.Path, true); Thread.Sleep(Delay * 1000); } }); th.IsBackground = true; th.Start();
        }
        public static void LaunchNow(List<Item> l) { Thread th = new Thread(delegate() { foreach (Item it in l) { LaunchOne(it.Path, false); Thread.Sleep(Delay * 1000); } }); th.IsBackground = true; th.Start(); }

        static void LaunchOne(string path, bool skipRunning)
        {
            try
            {
                if (!File.Exists(path) && !Directory.Exists(path)) { CatLog.Event("démarrage", "introuvable : " + path); return; }
                if (skipRunning && Running(path)) { CatLog.Event("démarrage", Name(path) + " : déjà lancé"); return; }
                ProcessStartInfo psi = new ProcessStartInfo(path); psi.UseShellExecute = true;
                string t = Target(path); string dir = t.Length > 0 ? System.IO.Path.GetDirectoryName(t) : System.IO.Path.GetDirectoryName(path); if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir)) psi.WorkingDirectory = dir;
                Process.Start(psi); CatLog.Event("démarrage", "lancé : " + Name(path));
            }
            catch (Exception ex) { CatLog.Event("démarrage", Name(path) + " : " + ex.Message); }
        }

        // raccourcis proposés : bureau (utilisateur + commun) et menu Démarrer
        public static List<string> Shortcuts()
        {
            List<string> r = new List<string>();
            string[] roots = { Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory), Environment.GetFolderPath(Environment.SpecialFolder.Programs), Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms) };
            foreach (string root in roots.Distinct()) { if (string.IsNullOrEmpty(root) || !Directory.Exists(root)) continue; try { foreach (string f in Directory.GetFiles(root, "*.lnk", SearchOption.AllDirectories)) r.Add(f); } catch { } }
            return r.Where(f => { string n = System.IO.Path.GetFileNameWithoutExtension(f).ToLowerInvariant(); return !(n.Contains("uninstall") || n.Contains("désinstall") || n.Contains("desinstall")); })
                    .GroupBy(f => System.IO.Path.GetFileNameWithoutExtension(f).ToLowerInvariant()).Select(g => g.First()).OrderBy(f => System.IO.Path.GetFileNameWithoutExtension(f), StringComparer.CurrentCultureIgnoreCase).ToList();
        }
    }

    // choix de raccourcis proposés (filtre + sélection multiple)
    public class ShortcutPicker : Form
    {
        readonly List<string> all; readonly ListBox lb = new ListBox(); readonly TextBox flt = new TextBox();
        public List<string> Picked = new List<string>();
        public ShortcutPicker(List<string> shortcuts)
        {
            all = shortcuts; Text = "Raccourcis proposés"; BackColor = T.Bg; ForeColor = T.Text; Font = new Font("Segoe UI", 9f); ClientSize = new Size(520, 440); StartPosition = FormStartPosition.CenterParent; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; ShowInTaskbar = false;
            Label l = new Label(); l.Text = "Filtre :"; l.SetBounds(10, 12, 50, 22); Controls.Add(l);
            flt.SetBounds(62, 9, 440, 24); flt.BackColor = T.Panel2; flt.ForeColor = T.Text; Controls.Add(flt);
            lb.SetBounds(10, 42, 500, 350); lb.SelectionMode = SelectionMode.MultiExtended; lb.BackColor = T.Panel2; lb.ForeColor = T.Text; lb.BorderStyle = BorderStyle.FixedSingle; Controls.Add(lb);
            Button ok = new Button(); ok.Text = "Ajouter"; ok.SetBounds(310, 400, 95, 28); ok.DialogResult = DialogResult.OK; Button ca = new Button(); ca.Text = "Annuler"; ca.SetBounds(415, 400, 95, 28); ca.DialogResult = DialogResult.Cancel;
            foreach (Button b in new Button[] { ok, ca }) { b.FlatStyle = FlatStyle.Flat; b.BackColor = T.Panel2; b.ForeColor = T.Text; b.FlatAppearance.BorderColor = T.Edge; Controls.Add(b); }
            AcceptButton = ok; CancelButton = ca; Fill(); flt.TextChanged += delegate { Fill(); };
            FormClosing += delegate { if (DialogResult == DialogResult.OK) foreach (object o in lb.SelectedItems) Picked.Add(((Entry)o).Path); };
        }
        class Entry { public string Path; public override string ToString() { return StartupProgs.Name(Path); } }
        void Fill() { string f = flt.Text.Trim().ToLowerInvariant(); lb.BeginUpdate(); lb.Items.Clear(); foreach (string p in all) if (f.Length == 0 || StartupProgs.Name(p).ToLowerInvariant().Contains(f)) lb.Items.Add(new Entry { Path = p }); lb.EndUpdate(); }
    }
}
