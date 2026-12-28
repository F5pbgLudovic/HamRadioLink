using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Eventing.Reader;
using System.IO;
using System.IO.Ports;
using System.Management;
using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace HamRadioLink
{
    // État de l'ordinateur pour le log de dépannage (2.41) : version et protections de Windows, pilote com0com, refus notés par Windows lui-même. Lecture seule, sans droits d'administrateur ;
    // ce qui ne peut pas être lu est dit « illisible », avec la raison, et n'empêche pas le reste.
    public static class SysReport
    {
        static string Try(Func<string> f) { try { return f(); } catch (Exception ex) { return "(illisible : " + ex.Message.Trim() + ")"; } }
        static RegistryKey Machine() { return RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, Environment.Is64BitOperatingSystem ? RegistryView.Registry64 : RegistryView.Default); }
        static object Reg(string path, string name) { using (RegistryKey h = Machine()) using (RegistryKey k = h.OpenSubKey(path)) return k != null ? k.GetValue(name) : null; }
        static string OnOff(object v, string none) { return v == null ? none : Convert.ToInt64(v) != 0 ? "active" : "coupée"; }
        [DllImport("user32.dll")] static extern uint GetGuiResources(IntPtr p, uint kind);

        // « Windows 11 Home 25H2 (26200.7462), Secure Boot actif, intégrité de la mémoire coupée, mode test coupé »
        public static string Windows()
        {
            return Try(delegate
            {
                const string nt = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion"; int build; string name = Reg(nt, "ProductName") as string ?? "Windows"; if (int.TryParse(Reg(nt, "CurrentBuild") as string, out build) && build >= 22000) name = name.Replace("Windows 10", "Windows 11");      // Windows 11 garde « Windows 10 » dans ce nom
                string r = name + " " + Reg(nt, "DisplayVersion") + " (" + build + "." + Reg(nt, "UBR") + ")"; object sb = Reg(@"SYSTEM\CurrentControlSet\Control\SecureBoot\State", "UEFISecureBootEnabled");
                r += ", Secure Boot " + (sb == null ? "absent" : Convert.ToInt32(sb) != 0 ? "actif" : "coupé") + ", intégrité de la mémoire " + OnOff(Reg(@"SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity", "Enabled"), "coupée");
                r += ", mode test " + ((Reg(@"SYSTEM\CurrentControlSet\Control", "SystemStartOptions") as string ?? "").IndexOf("TESTSIGNING", StringComparison.OrdinalIgnoreCase) >= 0 ? "ACTIF" : "coupé");
                using (RegistryKey h = Machine()) using (RegistryKey k = h.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\CI\WhqlOnlyEvaluation")) if (k != null) foreach (string n in k.GetValueNames()) { object v = k.GetValue(n); if (v is int || v is long) r += ", " + n + " = " + v; }
                return r;
            });
        }
        // le programme lui-même : droits, mémoire, fenêtres
        public static string Program()
        {
            return Try(delegate
            {
                using (Process p = Process.GetCurrentProcess()) using (WindowsIdentity id = WindowsIdentity.GetCurrent())
                    return (new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator) ? "lancé en administrateur" : "lancé sans droits d'administrateur") + ", " + (Environment.Is64BitProcess ? "64" : "32") + " bits, " + Environment.ProcessorCount + " cœurs, mémoire " + p.PrivateMemorySize64 / 1048576 + " Mo, "
                        + p.Threads.Count + " fils, " + p.HandleCount + " poignées, " + GetGuiResources(p.Handle, 0) + " objets graphiques, " + GetGuiResources(p.Handle, 1) + " objets de fenêtre";
            });
        }

        // ------------------------------------------------------------ pilote com0com : tout ce qui explique un refus
        // Stratégie des pilotes de Windows 11 (mise à jour d'avril 2026) : son fichier, quand elle est en service
        const string Policy = "{8F9CB695-5D48-48D6-A329-7202B44607E3}";
        public static string Com0com()
        {
            StringBuilder s = new StringBuilder(); string sc = Com0Com.SetupC(), sys = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), @"drivers\com0com.sys");
            s.AppendLine("Windows : " + Windows());
            s.AppendLine("Stratégie des pilotes de Windows : " + Try(delegate { string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), @"CodeIntegrity\CiPolicies\Active"); if (!Directory.Exists(d)) return "aucune en service"; string l = ""; bool on = false; foreach (string f in Directory.GetFiles(d, "*.cip")) { string n = Path.GetFileNameWithoutExtension(f); on |= n.Equals(Policy, StringComparison.OrdinalIgnoreCase); l += " " + n; } return (on ? "EN SERVICE (elle refuse les pilotes à signature ancienne)" : "pas en service") + (l.Length > 0 ? " ; stratégies présentes :" + l : ""); }));
            s.AppendLine("com0com : " + (sc == null ? "pas installé (setupc.exe introuvable)" : sc + ", version " + Try(delegate { return FileVersionInfo.GetVersionInfo(sc).FileVersion ?? "inconnue"; })));
            s.AppendLine("Fichier du pilote : " + Try(delegate { FileInfo f = new FileInfo(sys); if (!f.Exists) return "absent"; X509Certificate c = null; try { c = X509Certificate.CreateFromSignedFile(sys); } catch { } return f.Length + " octets, version " + FileVersionInfo.GetVersionInfo(sys).FileVersion + ", " + (c == null ? "sans signature lisible" : "signé par « " + c.Subject + " », certificat de « " + c.Issuer + " », valable jusqu'au " + c.GetExpirationDateString()); }));
            s.AppendLine("Service du pilote : " + Try(delegate { string l = ""; using (ManagementObjectSearcher q = new ManagementObjectSearcher("SELECT State, Status, StartMode, ExitCode FROM Win32_SystemDriver WHERE Name='com0com'")) foreach (ManagementBaseObject o in q.Get()) l += "état " + o["State"] + ", " + o["Status"] + ", démarrage " + o["StartMode"] + ", code de sortie " + o["ExitCode"] + (Convert.ToString(o["ExitCode"]) == "577" ? " (signature refusée)" : ""); return l.Length > 0 ? l : "absent"; }));
            s.AppendLine("Périphériques com0com : " + Try(delegate { string l = ""; int n = 0; using (ManagementObjectSearcher q = new ManagementObjectSearcher("SELECT DeviceID, Name, ConfigManagerErrorCode FROM Win32_PnPEntity WHERE DeviceID LIKE '%COM0COM%'")) foreach (ManagementBaseObject o in q.Get()) if (n++ < 40) l += "\r\n   " + o["DeviceID"] + " « " + o["Name"] + " » : " + Code(Convert.ToInt32(o["ConfigManagerErrorCode"])); return l.Length > 0 ? l : "aucun"; }));
            s.AppendLine("Paires déclarées : " + Try(delegate { string l = ""; foreach (Com0Com.Pair p in Com0Com.Pairs()) l += (l.Length > 0 ? ", " : "") + "n° " + p.N + " = " + p.A + " / " + p.B; return l.Length > 0 ? l : "aucune"; }));
            s.AppendLine("Ports COM présents : " + Try(delegate { string[] l = SerialPort.GetPortNames(); return l.Length > 0 ? string.Join(" ", l) : "aucun"; }));
            s.AppendLine("Numéros COM réservés par Windows : " + Try(delegate { string l = ""; foreach (int n in Com0Com.ReservedNumbers()) l += (l.Length > 0 ? " " : "") + n; return l.Length > 0 ? l : "aucun"; }));
            s.AppendLine("Refus notés par Windows (journal CodeIntegrity) : " + Try(Refusals));
            s.Append("Installation du pilote vue par Windows (setupapi.dev.log) : " + Try(delegate { return Install(Tail(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), @"INF\setupapi.dev.log"), 3000000)); })); return s.ToString();
        }
        // codes du Gestionnaire de périphériques les plus courants pour un pilote refusé ou absent
        static string Code(int c)
        {
            switch (c)
            {
                case 0: return "fonctionne"; case 10: return "code 10 (ne peut pas démarrer)"; case 22: return "code 22 (désactivé)"; case 24: return "code 24 (absent ou mal installé)"; case 28: return "code 28 (aucun pilote installé)"; case 31: return "code 31 (pilote non chargé)"; case 32: return "code 32 (service du pilote désactivé)";
                case 37: return "code 37 (échec du démarrage du pilote)"; case 38: return "code 38 (ancienne copie du pilote encore en mémoire)"; case 39: return "code 39 (pilote absent, abîmé ou refusé)"; case 48: return "code 48 (pilote bloqué par Windows)"; case 52: return "code 52 (signature du pilote refusée par Windows)";
            }
            return "code " + c;
        }
        // les refus de com0com écrits par Windows : date, numéro d'événement, texte
        static string Refusals()
        {
            string l = ""; int seen = 0, kept = 0; EventLogQuery q = new EventLogQuery("Microsoft-Windows-CodeIntegrity/Operational", PathType.LogName, "*[System[(EventID<3089 or EventID>3089)]]"); q.ReverseDirection = true;      // 3089 = détails de signature, sans intérêt seuls
            using (EventLogReader r = new EventLogReader(q)) for (EventRecord e; kept < 5 && seen < 3000 && (e = r.ReadEvent()) != null; seen++) using (e)
            {
                bool mine = false; foreach (EventProperty p in e.Properties) if (p.Value is string && ((string)p.Value).IndexOf("com0com", StringComparison.OrdinalIgnoreCase) >= 0) { mine = true; break; } if (!mine) continue;
                string t = null; try { t = e.FormatDescription(); } catch { } if (string.IsNullOrEmpty(t)) foreach (EventProperty p in e.Properties) t += p.Value + " "; kept++; l += "\r\n   " + (e.TimeCreated.HasValue ? e.TimeCreated.Value.ToString("yyyy-MM-dd HH:mm:ss") : "?") + ", événement " + e.Id + " : " + Regex.Replace(t ?? "", @"\s+", " ").Trim();
            }
            return l.Length > 0 ? l : "aucun pour com0com (" + seen + " événements lus)";
        }
        public static string Tail(string file, int bytes)
        {
            using (FileStream f = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) { if (f.Length > bytes) f.Seek(-bytes, SeekOrigin.End); using (StreamReader r = new StreamReader(f, Encoding.Default, true)) return r.ReadToEnd(); }
        }
        // dans le journal d'installation de Windows, les rubriques qui parlent de com0com : titre, date, lignes d'erreur (« ! » avertissement, « !!! » échec) et résultat
        public static string Install(string log)
        {
            List<string> all = new List<string>(), sec = null; bool mine = false; string head = "";
            foreach (string raw in log.Replace("\r\n", "\n").Split('\n'))
            {
                string x = raw.TrimEnd(); if (x.StartsWith(">>>  [", StringComparison.Ordinal)) { sec = new List<string>(); head = x.Substring(5); mine = false; }
                if (sec == null) continue; if (x.IndexOf("com0com", StringComparison.OrdinalIgnoreCase) >= 0) mine = true; if (x.StartsWith(">>>  Section start", StringComparison.Ordinal)) head += " " + x.Substring(18).Trim(); if (x.StartsWith("!", StringComparison.Ordinal)) sec.Add(Regex.Replace(x, @"\s+", " "));
                if (!x.StartsWith("<<<  [", StringComparison.Ordinal)) continue; if (mine) { if (sec.Count > 12) sec.RemoveRange(0, sec.Count - 12); all.Add(head + " " + x.Substring(5) + (sec.Count > 0 ? "\r\n      " + string.Join("\r\n      ", sec.ToArray()) : "")); } sec = null;
            }
            if (all.Count > 8) all.RemoveRange(0, all.Count - 8); return all.Count > 0 ? "\r\n   " + string.Join("\r\n   ", all.ToArray()) : "rien sur com0com";
        }
        // nom du compte Windows retiré des chemins : le rapport est fait pour être envoyé
        public static string NoName(string t) { return Regex.Replace(t ?? "", @"(?i)([\\/](?:Users|Utilisateurs|Documents and Settings)[\\/])(?!Public[\\/])[^\\/\r\n""<>|]+", "$1…"); }
    }
}
