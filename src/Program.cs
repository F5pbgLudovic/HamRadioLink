using System;
using System.IO;
using System.Windows.Forms;

namespace HamRadioLink
{
    static class Program
    {
        public static bool DemoSim;      // poste virtuel de démonstration : mesures qui bougent (pas pendant les essais)
        public static bool Again;        // relancer le programme dès qu'il est fermé (réglages importés)
        [STAThread]
        static void Main(string[] args)
        {
            if (args.Length > 1 && args[0] == VoiceEar.Arg) { VoiceEar.Run(args[1], args.Length > 2 ? args[2] : "fr"); return; }      // programme d'écoute des ordres parlés : ni fenêtre, ni réglages, ni poste
            DemoSim = !Array.Exists(args, delegate(string x) { return x.StartsWith("--selftest"); });
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false); System.Text.RegularExpressions.Regex.CacheSize = 400;      // 15 d'origine : les mêmes motifs étaient analysés sans cesse
            // Une seule instance (lancement ordinaire, sans option) : un second lancement rappelle simplement la télécommande de la première, même si seul le journal restait ouvert. Avant de lire les réglages :
            // si la première est justement en train de se fermer, on attend qu'elle ait fini de les écrire.
            System.Threading.EventWaitHandle wake = null; System.Threading.Mutex single = null;
            if (!Array.Exists(args, delegate(string x) { return x.StartsWith("--"); }))
            {
                bool first; single = new System.Threading.Mutex(true, "HamRadioLink-single-instance", out first); wake = new System.Threading.EventWaitHandle(false, System.Threading.EventResetMode.AutoReset, "HamRadioLink-show-main");
                if (!first) { try { wake.Set(); } catch { } try { if (!single.WaitOne(3000)) return; } catch (System.Threading.AbandonedMutexException) { } wake.Reset(); }
            }
            string data = null; foreach (string a in args) if (a.StartsWith("--data=")) data = a.Substring(7);      // dossier de données choisi au lancement : tout y est lu et écrit, settings.ini compris
            Cfg.Load(data); Updater.CleanOld(); MigrateFt991(); Theme.Load(); HW.WheelPct = Math.Max(1, Math.Min(10, Cfg.GetInt("wheelpct", 1)));
            Application.ThreadException += delegate(object s, System.Threading.ThreadExceptionEventArgs e) { ErrLog.Crash(e.Exception); };
            AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e) { ErrLog.Crash(e.ExceptionObject as Exception); };
            foreach (string a in args) if (a.StartsWith("--dump=") || a.StartsWith("--selftest=")) Journal.WsjtListener.Disabled = true;
            foreach (string a in args) if (a.StartsWith("--dump=") || a.StartsWith("--selftest=") || a.StartsWith("--shot=")) Updater.Disabled = true;
            foreach (string a in args) if (a.StartsWith("--dump=")) { SelfTest.Dump(a.Substring(7)); return; }
            foreach (string a in args) if (a.StartsWith("--keys=")) { System.Text.StringBuilder kb = new System.Text.StringBuilder(); foreach (RadioDef d in Radios.All()) kb.AppendLine(d.Key); System.IO.File.WriteAllText(a.Substring(7), kb.ToString()); return; }
            foreach (string a in args) if (a.StartsWith("--selftest=")) { Environment.Exit(SelfTest.Run(a.Substring(11))); return; }
            foreach (string a in args) if (a.StartsWith("--srvshot=")) { ServerDlg.Shot(a.Substring(10)); return; }
            foreach (string a in args) if (a.StartsWith("--rxfxshot=")) { RxFxForm.Shot(a.Substring(11)); return; }
            foreach (string a in args) if (a.StartsWith("--consist=")) { Journal.WsjtListener.Disabled = true; Updater.Disabled = true; Environment.Exit(SelfTest.ConsistOnly(a.Substring(10))); return; }
            foreach (string a in args) if (a.StartsWith("--menushot=")) { Ftdx10MenuForm.Shot(a.Substring(11)); return; }
            foreach (string a in args) if (a.StartsWith("--metershot=")) { HBigMeter.Shot(a.Substring(12)); return; }
            foreach (string a in args) if (a.StartsWith("--memtest=")) { System.IO.File.WriteAllText(a.Substring(10), MemIcom.SelfTest() + MemKenwood.SelfTest(), System.Text.Encoding.UTF8); return; }
            foreach (string a in args) if (a.StartsWith("--memshot=")) { MemListForm.Shot(a.Substring(10)); return; }
            foreach (string a in args) if (a.StartsWith("--miceqshot=")) { MicEqForm.Shot(a.Substring(12)); return; }
            foreach (string a in args) if (a == "--ddeprobe") { Application.EnableVisualStyles(); Application.Run(new DdeProbeForm()); return; }
            foreach (string a in args) if (a.StartsWith("--voix=")) { string[] p = a.Substring(7).Split('|'); VoiceFile.Write(p[0], p[1]); return; } foreach (string a in args) if (a.StartsWith("--fxtest=")) { AudioFxTest.Run(a.Substring(9)); return; }
            foreach (string a in args) if (a.StartsWith("--clartest=")) { Journal.WsjtListener.Disabled = true; Updater.Disabled = true; Environment.Exit(RadioTest.Clar(a.Substring(11))); return; }
            foreach (string a in args) if (a.StartsWith("--menuscan=")) { Journal.WsjtListener.Disabled = true; Updater.Disabled = true; Environment.Exit(RadioTest.MenuScan(a.Substring(11))); return; }
            foreach (string a in args) if (a.StartsWith("--menuprobe=")) { Journal.WsjtListener.Disabled = true; Updater.Disabled = true; Environment.Exit(RadioTest.MenuProbe(a.Substring(12))); return; }
            foreach (string a in args) if (a.StartsWith("--miceqtest=")) { Journal.WsjtListener.Disabled = true; Updater.Disabled = true; Environment.Exit(RadioTest.MicEq(a.Substring(12))); return; }
            foreach (string a in args) if (a.StartsWith("--radiotest=")) { Journal.WsjtListener.Disabled = true; Updater.Disabled = true; Environment.Exit(RadioTest.Run(a.Substring(12))); return; }
            string radio = null; bool virt = false; string shot = null;
            foreach (string a in args)
            {
                if (a == "--virtual") virt = true;
                else if (a.StartsWith("--radio=")) radio = a.Substring(8);
                else if (a.StartsWith("--shot=")) { shot = a.Substring(7); if (!Array.Exists(args, delegate(string x) { return x == "--nosim"; })) virt = true; }
            }
            HW.VeilPct = Math.Max(10, Math.Min(100, Cfg.GetInt("veil.pct", 67))); CatLog.Init(Path.Combine(Cfg.Dir ?? ".", "logs")); ErrLog.Start(); if (Cfg.Trouble != null) CatLog.Event("programme", Cfg.Trouble);
            System.Threading.Thread links = new System.Threading.Thread(Updater.FixShortcuts); links.SetApartmentState(System.Threading.ApartmentState.STA); links.IsBackground = true; links.Start();      // une demi-seconde, sans rapport avec la fenêtre : à côté
            MainForm f = new MainForm();
            if (wake != null) { System.Threading.Thread th = new System.Threading.Thread(delegate() { while (true) { wake.WaitOne(); try { f.BeginInvoke((Action)delegate { f.BringBack(); }); } catch { } } }) { IsBackground = true }; th.Start(); }
            if (virt || radio != null) f.Shown += delegate { f.AutoStart(virt ? "virtual" : null, radio); };
            if (shot != null)
            {
                string[] p = shot.Split(','); string path = p[0]; int ms = p.Length > 1 ? int.Parse(p[1]) : 6000; string act = p.Length > 2 ? p[2] : "";
                f.Shown += delegate { f.ShotAndExit(path, ms, act); };
            }
            Application.Run(f); WinPlace.Remove(); Cfg.Flush();
            if (single != null) { try { single.ReleaseMutex(); } catch { } single.Close(); } GC.KeepAlive(wake);   // le verrou « une seule instance » vit jusqu'ici ; rendu avant une relance, sinon le nouveau programme croirait l'ancien encore là
            if (Again) try { System.Diagnostics.ProcessStartInfo si = new System.Diagnostics.ProcessStartInfo(Application.ExecutablePath, string.Join(" ", Array.ConvertAll(args, delegate(string a) { return a.IndexOf(' ') >= 0 ? "\"" + a + "\"" : a; }))); si.UseShellExecute = true; System.Diagnostics.Process.Start(si); } catch (Exception ex) { CatLog.Event("programme", "relance impossible : " + ex.Message); }
        }
        // 1.6 : les dispositions des deux FT-991A sont intÃ©grÃ©es Ã  l'exe ; les anciens fichiers data\ft991a*.layout.ini / .cat.ini (parfois inversÃ©s) sont rangÃ©s dans data\ancien-ft991a, une seule fois
        static void MigrateFt991()
        {
            try
            {
                if (Cfg.Get("mig.ft991", "") == "1") return;
                string bak = System.IO.Path.Combine(Cfg.Dir, "ancien-ft991a");
                foreach (string k in new[] { "ft991a", "ft991a-df5dp" }) foreach (string s in new[] { "layout", "cat" })
                {
                    string src = System.IO.Path.Combine(Cfg.Dir, k + "." + s + ".ini"); if (!System.IO.File.Exists(src)) continue;
                    System.IO.Directory.CreateDirectory(bak); string dst = System.IO.Path.Combine(bak, k + "." + s + ".ini"); if (System.IO.File.Exists(dst)) System.IO.File.Delete(dst); System.IO.File.Move(src, dst);
                }
                Cfg.Set("mig.ft991", "1"); Cfg.Save();
            }
            catch { }
        }

    }
}
