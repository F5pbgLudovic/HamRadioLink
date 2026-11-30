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
        public static int Hours { get { return Math.Max(1, Math.Min(12, Cfg.GetInt("bt.hours", 6))); } }
        public static volatile string LastMsg = ""; static volatile bool busy; static System.Windows.Forms.Timer timer;
        static void Log(string s) { LastMsg = DateTime.Now.ToString("HH:mm:ss") + "  " + s; CatLog.Event("bluetooth", s); }

        // port COM de la liaison d'un poste (CAT direct, partagé ou non) ; "" si ce n'est pas un port COM
        public static string PortOf(Rig r)
        {
            if (r == null || r.Link == null) return ""; ILink l = r.Link; ShareLink sl = l as ShareLink; if (sl != null) l = sl.Inner; SerialLink s = l as SerialLink; return s != null ? s.Port : "";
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
        public static void Start() { if (timer != null) return; timer = new System.Windows.Forms.Timer(); timer.Tick += delegate { if (On && Auto) ReinitAll(false); }; Configure(); }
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
            if (busy) return; List<Rig> rl = AllRigs != null ? AllRigs() : new List<Rig>(); List<Rig> bt = new List<Rig>();
            foreach (Rig r in rl) { string p = PortOf(r); if (p.Length > 0 && IsBluetoothPort(p)) bt.Add(r); }
            if (bt.Count == 0) { Log("aucun poste relié à une interface Bluetooth : rien à réinitialiser"); return; }
            busy = true;
            new Thread(delegate()
            {
                try { foreach (Rig r in bt) { Log((manual ? "réinitialisation manuelle" : "réinitialisation automatique") + " : réouverture du port " + PortOf(r)); string e; if (!Reopen(r, null, out e)) { Log("réouverture impossible (" + e + ")"); if (Id.Length > 0 && Admin) CycleAndReopen(r); } else Log("liaison rétablie"); } }
                catch (Exception ex) { Log("erreur : " + ex.Message); }
                finally { busy = false; }
            }) { IsBackground = true, Name = "BtReinit" }.Start();
        }
        // redémarre le périphérique Bluetooth (dongle) puis rouvre le port : désactivation, 30 s, réactivation, attente du port (60 s max), réouverture
        public static void CycleNow()
        {
            if (busy) return; Rig r = ActiveRig != null ? ActiveRig() : null; if (r == null || PortOf(r).Length == 0) { Log("aucun poste relié par un port COM"); return; }
            busy = true; new Thread(delegate() { try { CycleAndReopen(r); } catch (Exception ex) { Log("erreur : " + ex.Message); } finally { busy = false; } }) { IsBackground = true, Name = "BtCycle" }.Start();
        }
        static void CycleAndReopen(Rig r)
        {
            string id = Id; if (id.Length == 0) { Log("aucun périphérique Bluetooth indiqué (bouton Détecter)"); return; }
            string port = PortOf(r), e; Log("redémarrage de l'interface Bluetooth");
            Reopen(r, delegate
            {
                Dev(id, false); Log("interface désactivée, attente de 30 s…"); Thread.Sleep(30000); Dev(id, true); Log("interface réactivée, attente du port " + port + " (60 s max)…");
                for (int i = 0; i < 60; i++) { if (new List<string>(SerialPort.GetPortNames()).Contains(port)) break; Thread.Sleep(1000); }
                Thread.Sleep(2000);
            }, out e);
            Log(e == null ? "liaison rétablie" : "réouverture impossible (" + e + ")");
        }
        static bool Reopen(Rig r, Action between, out string err) { return r.ReopenLink(between, out err); }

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
            List<string[]> l = new List<string[]>(); if (string.IsNullOrEmpty(port)) return l;
            string ps = "$p='\\(" + port.Replace("'", "") + "\\)'; $c = Get-PnpDevice | Where-Object { $_.FriendlyName -match $p } | Select-Object -First 1; if ($c) { $cur = $c.InstanceId; for ($i=0; $i -lt 12; $i++) { if ($cur -like 'USB\\*') { $d = Get-PnpDevice -InstanceId $cur -ErrorAction SilentlyContinue; 'USB|' + $(if ($d) { $d.FriendlyName } else { 'Interface USB Bluetooth' }) + '|' + $cur; break }; $par = (Get-PnpDeviceProperty -InstanceId $cur -KeyName 'DEVPKEY_Device_Parent' -ErrorAction SilentlyContinue).Data; if (-not $par) { break }; $cur = $par }; 'COM|' + $c.FriendlyName + '|' + $c.InstanceId }";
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
