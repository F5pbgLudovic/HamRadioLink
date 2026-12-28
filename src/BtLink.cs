using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO.Ports;
using System.Management;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Gestion de l'interface Bluetooth (reprise des réglages de PartageCOM) : quand le poste est relié par un port COM Bluetooth, la liaison peut être réinitialisée
    // à la main (bouton) ou automatiquement toutes les N heures = réouverture du port ; le périphérique Bluetooth (dongle USB) peut aussi être redémarré. Pendant ce temps
    // le partage vers les autres logiciels (WSJT-X…) reste ouvert : ils ne voient aucune déconnexion.
    // Désactivé par défaut ; ne s'active que si le port COM du poste est reconnu comme relié à une interface Bluetooth.
    public static class BtLink
    {
        public static Func<Rig> ActiveRig; public static Func<List<Rig>> AllRigs;
        public static bool On { get { return Cfg.GetBool("bt.on", false); } }
        public static string Id { get { return Cfg.Get("bt.id", ""); } }
        public static bool Auto { get { return Cfg.GetBool("bt.auto", false); } }
        public static bool Loss { get { return Cfg.GetBool("bt.loss", false); } }   // perte subite de liaison : réouverture automatique du port COM
        public static int LossSec { get { return Math.Max(3, Math.Min(600, Cfg.GetInt("bt.losssec", 10))); } }
        public static bool Beep { get { return Cfg.GetBool("bt.beep", false); } }   // alerte sonore tant que la liaison est perdue
        public static int BeepHz { get { return Math.Max(37, Math.Min(8000, Cfg.GetInt("bt.beephz", 1000))); } }
        public static int BeepMs { get { return Math.Max(20, Math.Min(2000, Cfg.GetInt("bt.beepms", 200))); } }
        public static int BeepGap { get { return Math.Max(0, Math.Min(1000, Cfg.GetInt("bt.beepgap", 300))); } }   // espacement entre deux bips, 0 à 1000 ms par pas de 100
        static volatile bool beeping;
        // une réinitialisation ne dure jamais plus de 2 minutes ; si elle se bloque : abandon, pause de 3 minutes (les essais automatiques attendent), puis nouvel essai de 2 minutes au maximum, et ainsi de suite
        public const int TryMs = 120000, PauseMin = 3; static DateTime pauseUntil = DateTime.MinValue;
        static void Bounded(Rig r, Action work)
        {
            Thread t = new Thread(delegate() { try { work(); } catch (ThreadAbortException) { } catch (Exception ex) { Log("erreur : " + ex.Message); } }) { IsBackground = true, Name = "BtWork" };
            t.Start();
            if (!t.Join(TryMs)) { Log("réinitialisation bloquée au bout de 2 min : abandon, pause de " + PauseMin + " min avant le prochain essai automatique"); try { t.Abort(); } catch { } if (r != null) r.Reiniting = false; pauseUntil = DateTime.Now.AddMinutes(PauseMin); }
        }
        static bool AnyLost() { try { if (AllRigs == null) return false; foreach (Rig r in AllRigs()) if (r.Link != null && !r.Connected && r.Status != null && r.Status.StartsWith("Plus de réponse")) return true; } catch { } return false; }
        public static void TestBeep() { int f = BeepHz, m = BeepMs, g = BeepGap; new Thread(delegate() { try { for (int i = 0; i < 3; i++) { Console.Beep(f, m); Thread.Sleep(g); } } catch { } }) { IsBackground = true }.Start(); }
        // bouton au premier plan pour couper l'alerte sonore ; l'alerte repart seulement après un retour de la liaison puis une nouvelle perte
        static volatile bool muted; static Form stopForm;
        static void StopButton(bool show)
        {
            if (!show) { if (stopForm != null) { try { stopForm.Close(); stopForm.Dispose(); } catch { } stopForm = null; } return; }
            if (stopForm != null && !stopForm.IsDisposed) return;
            Form f = new Form(); f.FormBorderStyle = FormBorderStyle.None; f.TopMost = true; f.ShowInTaskbar = false; f.StartPosition = FormStartPosition.Manual; f.BackColor = Color.FromArgb(150, 156, 164); f.Padding = new Padding(3);
            Rectangle wa = Screen.PrimaryScreen.WorkingArea; f.Size = new Size(330, 70); f.Location = new Point(wa.Right - f.Width - 20, wa.Top + 20);
            Button bt = new Button(); bt.Dock = DockStyle.Fill; bt.Text = "ARRÊTER L'ALERTE SONORE\n(liaison avec le poste perdue)"; bt.AccessibleName = "arrêter l'alerte"; f.AccessibleName = "liaison perdue"; bt.BackColor = Color.FromArgb(170, 30, 30); bt.ForeColor = Color.White; bt.FlatStyle = FlatStyle.Flat; bt.FlatAppearance.BorderSize = 0; bt.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            bt.Click += delegate { muted = true; StopButton(false); };
            f.Controls.Add(bt); stopForm = f; f.Show();
        }
        static void StartBeeper()
        {
            if (beeping) return; beeping = true;
            new Thread(delegate() { try { while (Beep && !muted && AnyLost()) { Console.Beep(BeepHz, BeepMs); Thread.Sleep(BeepGap); } } catch { } finally { beeping = false; } }) { IsBackground = true, Name = "BtBeep" }.Start();
        }
        public static int Hours { get { return Math.Max(1, Math.Min(12, Cfg.GetInt("bt.hours", 6))); } }
        public static volatile string LastMsg = ""; static volatile bool busy; static System.Windows.Forms.Timer timer;
        static void Log(string s) { LastMsg = DateTime.Now.ToString("HH:mm:ss") + "  " + s; CatLog.Event("bluetooth", s); }

        // port COM de la liaison d'un poste (CAT direct, partagé ou non) ; "" si ce n'est pas un port COM
        public static string PortOf(Rig r)
        {
            if (r == null || r.Link == null) return ""; SerialLink s = Links.Bottom(r.Link) as SerialLink; return s != null ? s.Port : "";
        }
        // le port COM est-il porté par une interface Bluetooth (BTHENUM = port série RFCOMM) ?
        public static bool IsBluetoothPort(string port)
        {
            if (string.IsNullOrEmpty(port)) return false;
            try
            {
                using (ManagementObjectSearcher s = new ManagementObjectSearcher("SELECT Name, PNPDeviceID FROM Win32_PnPEntity WHERE Name LIKE '%(" + port.Replace("'", "") + ")%'"))
                    foreach (ManagementBaseObject o in s.Get())
                    {
                        string id = Convert.ToString(o["PNPDeviceID"]) ?? "", nm = Convert.ToString(o["Name"]) ?? "";
                        if (id.StartsWith("BTHENUM", StringComparison.OrdinalIgnoreCase) || id.StartsWith("BTH\\", StringComparison.OrdinalIgnoreCase) || nm.IndexOf("Bluetooth", StringComparison.OrdinalIgnoreCase) >= 0) return true;
                    }
            }
            catch { }
            return false;
        }
        public static bool Admin { get { try { return new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator); } catch { return false; } } }

        // ---------------------------------------------------------------- minuterie automatique
        public static void Start()
        {
            if (timer != null) return; timer = new System.Windows.Forms.Timer(); timer.Tick += delegate { if (On && Auto) { if (AnyTx()) { due = true; Log("réinitialisation automatique repoussée : un poste est en émission"); } else ReinitAll(false); } }; Configure();
            watch = new System.Windows.Forms.Timer { Interval = 1000 }; watch.Tick += delegate { try { WatchLoss(); } catch { } }; watch.Start();
        }
        static System.Windows.Forms.Timer watch; static readonly Dictionary<Rig, DateTime> lostSince = new Dictionary<Rig, DateTime>();
        // la réinitialisation automatique ne coupe jamais une émission : elle attend que tous les postes soient en réception depuis 2 s
        static bool due; static DateTime rxSince = DateTime.MaxValue;
        static bool AnyTx() { try { if (AllRigs != null) foreach (Rig r in AllRigs()) if (r.Link != null && r.Connected && r.Tx) return true; } catch { } return false; }
        static void Postponed() { if (!due) return; if (!On || !Auto) { due = false; return; } if (AnyTx()) { rxSince = DateTime.MaxValue; return; } if (rxSince == DateTime.MaxValue) { rxSince = DateTime.Now; return; } if ((DateTime.Now - rxSince).TotalSeconds < 2) return; due = false; rxSince = DateTime.MaxValue; ReinitAll(false); }
        // perte subite de liaison (« Plus de réponse du poste ») : au bout de LossSec secondes, le port COM du poste est rouvert ; nouvel essai toutes les LossSec secondes tant que le poste ne répond pas
        static void WatchLoss()
        {
            Postponed(); bool lostNow = Beep && AnyLost();
            if (!lostNow) muted = false; else if (!beeping && !muted) StartBeeper();
            StopButton(lostNow && beeping && !muted);
            if (!Loss || AllRigs == null) { lostSince.Clear(); return; }
            foreach (Rig r in AllRigs())
            {
                bool lost = r.Link != null && !r.Connected && r.Status != null && r.Status.StartsWith("Plus de réponse") && PortOf(r).Length > 0;
                if (!lost) { lostSince.Remove(r); continue; }
                DateTime t; if (!lostSince.TryGetValue(r, out t)) { lostSince[r] = DateTime.Now; Log("perte de liaison : réouverture du port " + PortOf(r) + " dans " + LossSec + " s si le poste ne répond pas"); continue; }
                if ((DateTime.Now - t).TotalSeconds < LossSec || busy || DateTime.Now < pauseUntil) continue;
                lostSince[r] = DateTime.Now; busy = true; Rig rr = r;
                new Thread(delegate() { try { Bounded(rr, delegate { Log("perte de liaison : réouverture du port " + PortOf(rr)); string e; if (Reopen(rr, null, out e)) Log("port rouvert, attente du poste"); else Log("réouverture impossible (" + e + ")"); }); } catch (Exception ex) { Log("erreur : " + ex.Message); } finally { busy = false; } }) { IsBackground = true, Name = "BtLoss" }.Start();
            }
        }
        public static void Stop() { if (timer != null) { timer.Stop(); timer.Dispose(); timer = null; } }
        public static void Configure()
        {
            if (timer == null) return; timer.Stop();
            if (On && Auto) { timer.Interval = Hours * 3600 * 1000; timer.Start(); Log("réinitialisation automatique : toutes les " + Hours + " h"); }
        }

        // ---------------------------------------------------------------- réinitialisation
        // bouton manuel et minuterie : strictement la même action (réouverture du port de chaque poste relié en Bluetooth), sans que les logiciels partagés voient une déconnexion
        public static void ReinitAll(bool manual)
        {
            if (busy) return; if (!manual && DateTime.Now < pauseUntil) return; List<Rig> rl = AllRigs != null ? AllRigs() : new List<Rig>(); List<Rig> bt = new List<Rig>();
            foreach (Rig r in rl) { string p = PortOf(r); if (p.Length > 0 && IsBluetoothPort(p)) bt.Add(r); }
            if (bt.Count == 0)
            {
                if (!manual) { Log("aucun poste relié à une interface Bluetooth : rien à réinitialiser"); return; }
                if (Id.Length == 0) { Log("aucun port COM Bluetooth en service et aucun périphérique indiqué (bouton Détecter) : rien à réinitialiser"); return; }
                busy = true; new Thread(delegate() { try { Bounded(null, delegate { CycleAndReopen(null); }); } catch (Exception ex) { Log("erreur : " + ex.Message); } finally { busy = false; } }) { IsBackground = true, Name = "BtCycle" }.Start(); return;
            }
            busy = true;
            new Thread(delegate()
            {
                try { Bounded(bt[0], delegate { foreach (Rig r in bt) { Log((manual ? "réinitialisation manuelle" : "réinitialisation automatique") + " : réouverture du port " + PortOf(r)); string e; if (!Reopen(r, null, out e)) { Log("réouverture impossible (" + e + ")"); if (Id.Length > 0 && Admin) CycleAndReopen(r); } else Log("liaison rétablie"); } }); }
                catch (Exception ex) { Log("erreur : " + ex.Message); }
                finally { busy = false; }
            }) { IsBackground = true, Name = "BtReinit" }.Start();
        }
        // redémarre le périphérique Bluetooth (dongle) puis rouvre le port : désactivation, 30 s, réactivation, attente du port (60 s max), réouverture
        public static void CycleNow()
        {
            if (busy) return; Rig r = ActiveRig != null ? ActiveRig() : null; if (r != null && PortOf(r).Length == 0) r = null;   // sans port COM : on redémarre quand même l'interface
            busy = true; new Thread(delegate() { try { Bounded(r, delegate { CycleAndReopen(r); }); } catch (Exception ex) { Log("erreur : " + ex.Message); } finally { busy = false; } }) { IsBackground = true, Name = "BtCycle" }.Start();
        }
        static void CycleAndReopen(Rig r)
        {
            string id = Id; if (id.Length == 0) { Log("aucun périphérique Bluetooth indiqué (bouton Détecter)"); return; }
            string port = r != null ? PortOf(r) : "", e; Log("redémarrage de l'interface Bluetooth");
            if (r == null) { Dev(id, false); Log("interface désactivée, attente de 30 s…"); Thread.Sleep(30000); Dev(id, true); Log("interface réactivée : reconnectez le poste."); return; }
            Reopen(r, delegate
            {
                Dev(id, false); Log("interface désactivée, attente de 30 s…"); Thread.Sleep(30000); Dev(id, true); Log("interface réactivée, attente du port " + port + " (60 s max)…");
                for (int i = 0; i < 60; i++) { if (new List<string>(SerialPort.GetPortNames()).Contains(port)) break; Thread.Sleep(1000); }
                Thread.Sleep(2000);
            }, out e);
            Log(e == null ? "liaison rétablie" : "réouverture impossible (" + e + ")");
        }
        // un port Bluetooth n'est pas toujours prêt tout de suite : 5 essais espacés de 3 s avant d'abandonner
        static bool Reopen(Rig r, Action between, out string err)
        {
            for (int n = 1; ; n++)
            {
                if (r.ReopenLink(n == 1 ? between : null, out err)) return true; if (n >= 5 || r.Link == null) return false;
                Log("réouverture impossible (" + err + ") : nouvel essai dans 3 s (" + n + "/5)"); Thread.Sleep(3000);
            }
        }

        // active / désactive un périphérique : USBDeview s'il est présent (C:\USBDeview.exe), sinon les commandes PnP de Windows (droits administrateur requis)
        static void Dev(string id, bool enable)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(); psi.CreateNoWindow = true; psi.UseShellExecute = false; psi.WindowStyle = ProcessWindowStyle.Hidden;
                if (System.IO.File.Exists(@"C:\USBDeview.exe")) { psi.FileName = @"C:\USBDeview.exe"; psi.Arguments = "/RunAsAdmin " + (enable ? "/enable" : "/disable") + " \"" + id + "\""; }
                else
                {
                    psi.FileName = "powershell.exe"; string safe = id.Replace("'", "");
                    psi.Arguments = "-NoProfile -NonInteractive -Command \"Get-PnpDevice | Where-Object { $_.InstanceId -like '*" + safe + "*' } | ForEach-Object { " + (enable ? "Enable-PnpDevice" : "Disable-PnpDevice") + " -InstanceId $_.InstanceId -Confirm:$false -ErrorAction SilentlyContinue }\"";
                }
                using (Process p = Process.Start(psi)) { p.WaitForExit(60000); }
            }
            catch (Exception ex) { Log("commande du périphérique impossible : " + ex.Message); }
        }

        // ---------------------------------------------------------------- détection du périphérique à redémarrer : le dongle USB parent du port, puis le port lui-même
        public static List<string[]> Candidates(string port)
        {
            List<string[]> l = new List<string[]>(); bool noPort = string.IsNullOrEmpty(port);   // sans port COM : on liste les interfaces Bluetooth USB présentes
            string ps = noPort ? "Get-PnpDevice -Class Bluetooth -ErrorAction SilentlyContinue | Where-Object { $_.InstanceId -like 'USB\\*' } | ForEach-Object { 'USB|' + $_.FriendlyName + '|' + $_.InstanceId }" : "$p='\\(" + port.Replace("'", "") + "\\)'; $c = Get-PnpDevice | Where-Object { $_.FriendlyName -match $p } | Select-Object -First 1; if ($c) { $cur = $c.InstanceId; for ($i=0; $i -lt 12; $i++) { if ($cur -like 'USB\\*') { $d = Get-PnpDevice -InstanceId $cur -ErrorAction SilentlyContinue; 'USB|' + $(if ($d) { $d.FriendlyName } else { 'Interface USB Bluetooth' }) + '|' + $cur; break }; $par = (Get-PnpDeviceProperty -InstanceId $cur -KeyName 'DEVPKEY_Device_Parent' -ErrorAction SilentlyContinue).Data; if (-not $par) { break }; $cur = $par }; 'COM|' + $c.FriendlyName + '|' + $c.InstanceId }";
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("powershell.exe", "-NoProfile -NonInteractive -Command \"" + ps.Replace("\"", "\\\"") + "\""); psi.CreateNoWindow = true; psi.UseShellExecute = false; psi.RedirectStandardOutput = true; psi.StandardOutputEncoding = Encoding.UTF8;
                using (Process p = Process.Start(psi))
                {
                    string o = p.StandardOutput.ReadToEnd(); p.WaitForExit(30000);
                    foreach (string line in o.Split('\n')) { string[] f = line.Trim().Split('|'); if (f.Length >= 3) l.Add(new string[] { (f[0] == "USB" ? f[1] + "  (recommandé)" : f[1]), f[2] }); }
                }
            }
            catch (Exception ex) { Log("détection impossible : " + ex.Message); }
            return l;
        }
    }
}
