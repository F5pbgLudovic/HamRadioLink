using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Ports;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Microsoft.Win32;

namespace HamRadioLink
{
    // com0com (paires de ports COM virtuels reliés entre eux, licence GPL, https://sourceforge.net/projects/com0com/) :
    // détection, liste des paires libres, création d'une paire, et installation silencieuse à partir de l'installateur signé
    // embarqué dans HamRadioLink (vendor\com0com). Windows demande seulement l'autorisation d'administrateur.
    public static class Com0Com
    {
        public class Pair
        {
            public int N; public string A, B; public int Status; public string Owner;      // Status : 0 libre, 1 tenue par CE poste, 2 occupée par un autre programme, 3 tenue par un AUTRE poste de HamRadioLink
            public override string ToString() { return A + "  \u2194  " + B + (Status == 1 ? "    — tenue par ce poste (partage en cours)" : (Status == 3 ? "    — utilisée par un autre poste (" + Owner + ")" : (Status == 2 ? "    — occupée par un autre programme" : ""))); }
        }
        // toutes les paires COMn / COMm présentes, avec leur état (aucune n'est cachée) ; radioPorts = ports COM des postes (jamais proposés)
        public static List<Pair> AllComPairs(string[] radioPorts, IDictionary<string, string> held, string me)
        {
            List<Pair> l = new List<Pair>(); HashSet<string> present = new HashSet<string>(PortsNow(), StringComparer.OrdinalIgnoreCase);
            foreach (Pair p in Pairs())
            {
                if (!IsComName(p.A) || !IsComName(p.B) || !present.Contains(p.A) || !present.Contains(p.B)) continue;
                bool radio = false; if (radioPorts != null) foreach (string r in radioPorts) if (r != null && (r.Equals(p.A, StringComparison.OrdinalIgnoreCase) || r.Equals(p.B, StringComparison.OrdinalIgnoreCase))) radio = true; if (radio) continue;
                string o; lock (held) { if (!held.TryGetValue(p.A, out o) && !held.TryGetValue(p.B, out o)) o = null; }
                if (o != null) { p.Status = o == me ? 1 : 3; p.Owner = o; } else if (!CanOpen(p.A)) p.Status = 2;
                l.Add(p);
            }
            return l;
        }
        const string Hash64 = "26486b28604b49a9008c54feb11b9ece0008a8287ee5caf0bcf2a62f4317128f", Hash86 = "de917425e022839f6374b509e3d34f3f9e9773915a44996194442337eadf4a5a";

        public static string SetupC()
        {
            foreach (string pf in new string[] { Environment.GetEnvironmentVariable("ProgramFiles(x86)"), Environment.GetEnvironmentVariable("ProgramFiles"), Environment.GetEnvironmentVariable("ProgramW6432") })
            { if (string.IsNullOrEmpty(pf)) continue; string p = Path.Combine(pf, "com0com\\setupc.exe"); if (File.Exists(p)) return p; }
            return null;
        }
        public static bool Installed { get { return SetupC() != null; } }

        // paires déclarées dans le registre (lecture seule, sans droits d'administrateur)
        public static List<Pair> Pairs()
        {
            List<Pair> l = new List<Pair>();
            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\COM0COM\PORT"))
                {
                    if (k == null) return l;
                    foreach (string n in k.GetSubKeyNames())
                    {
                        Match m = Regex.Match(n, @"^CNCA(\d+)$", RegexOptions.IgnoreCase); if (!m.Success) continue;
                        string a = PortName(k, n), b = PortName(k, "CNCB" + m.Groups[1].Value);
                        if (a != null && b != null) { Pair p = new Pair(); p.N = int.Parse(m.Groups[1].Value); p.A = a; p.B = b; l.Add(p); }
                    }
                }
            }
            catch { }
            l.Sort(delegate(Pair x, Pair y) { return x.N.CompareTo(y.N); }); return l;
        }
        static string PortName(RegistryKey k, string sub)
        {
            try { using (RegistryKey d = k.OpenSubKey(sub + @"\Device Parameters")) { return d == null ? null : d.GetValue("PortName") as string; } } catch { return null; }
        }
        public static bool IsComName(string s) { return s != null && Regex.IsMatch(s, @"^COM\d+$", RegexOptions.IgnoreCase); }

        // Paires utilisables : deux vrais noms COMn (les paires COMn / HUBn de hub4com ou CNCxn ne le sont pas), présentes dans Windows,
        // sans rapport avec le port du poste, et dont l'extrémité prise par HamRadioLink n'est pas déjà ouverte par un autre programme.
        public static List<Pair> Usable(string radioPort, bool testOpen)
        {
            List<Pair> l = new List<Pair>(); HashSet<string> present = new HashSet<string>(PortsNow(), StringComparer.OrdinalIgnoreCase);
            foreach (Pair p in Pairs())
            {
                if (!IsComName(p.A) || !IsComName(p.B) || !present.Contains(p.A) || !present.Contains(p.B)) continue;
                if (radioPort != null && (radioPort.Equals(p.A, StringComparison.OrdinalIgnoreCase) || radioPort.Equals(p.B, StringComparison.OrdinalIgnoreCase))) continue;
                if (testOpen && !CanOpen(p.A)) continue;
                l.Add(p);
            }
            return l;
        }
        public static string[] PortsNow() { try { return SerialPort.GetPortNames(); } catch { return new string[0]; } }
        // essai d'ouverture d'une extrémité d'une paire virtuelle (jamais le port du poste)
        static bool CanOpen(string port) { try { using (SerialPort s = new SerialPort(port)) { s.Open(); s.Close(); } return true; } catch { return false; } }

        // numéros de ports que Windows garde « réservés » dans sa base des noms COM (ComDB, ports fantômes d'anciens appareils ou d'anciennes paires) : com0com refuse de les prendre
        // (« The port name COMn is already logged as "in use" in the COM port database »), même s'ils n'apparaissent plus dans la liste des ports
        public static HashSet<int> ReservedNumbers()
        {
            HashSet<int> r = new HashSet<int>();
            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\COM Name Arbiter"))
                {
                    byte[] b = k == null ? null : k.GetValue("ComDB") as byte[]; if (b == null) return r;
                    for (int n = 1; n <= b.Length * 8; n++) if ((b[(n - 1) / 8] & (1 << ((n - 1) % 8))) != 0) r.Add(n);
                }
            }
            catch { }
            return r;
        }
        // numéros COM libres (ni dans Windows, ni dans une paire com0com), de 1 à 60 ; OmniRig ne se connecte que jusqu'à COM20
        public static List<int> FreeList()
        {
            HashSet<int> used = new HashSet<int>(); foreach (string s in PortsNow()) { Match m = Regex.Match(s, @"^COM(\d+)$", RegexOptions.IgnoreCase); if (m.Success) used.Add(int.Parse(m.Groups[1].Value)); }
            foreach (Pair p in Pairs()) foreach (string s in new string[] { p.A, p.B }) { Match m = Regex.Match(s, @"(\d+)$"); if (m.Success) used.Add(int.Parse(m.Groups[1].Value)); }
            used.UnionWith(ReservedNumbers()); List<int> l = new List<int>(); for (int n = 1; n <= 60; n++) if (!used.Contains(n)) l.Add(n); return l;
        }
        // deux numéros de port consécutifs libres (ni dans Windows, ni dans une paire com0com)
        public static int[] FreeNumbers()
        {
            HashSet<int> used = new HashSet<int>(); foreach (string s in PortsNow()) { Match m = Regex.Match(s, @"^COM(\d+)$", RegexOptions.IgnoreCase); if (m.Success) used.Add(int.Parse(m.Groups[1].Value)); }
            foreach (Pair p in Pairs()) foreach (string s in new string[] { p.A, p.B }) { Match m = Regex.Match(s, @"(\d+)$"); if (m.Success) used.Add(int.Parse(m.Groups[1].Value)); }
            used.UnionWith(ReservedNumbers());
            for (int n = 19; n >= 1; n--) if (!used.Contains(n) && !used.Contains(n + 1)) return new int[] { n, n + 1 };
            for (int n = 21; n < 250; n++) if (!used.Contains(n) && !used.Contains(n + 1)) return new int[] { n, n + 1 };
            return new int[] { 100, 101 };
        }

        // Installation silencieuse (installateur signé embarqué). Windows demande l'autorisation d'administrateur.
        public static bool Install(out string err)
        {
            err = null;
            try
            {
                bool x64 = Environment.Is64BitOperatingSystem; string res = x64 ? "com0com-x64.exe" : "com0com-x86.exe", want = x64 ? Hash64 : Hash86;
                string dir = Path.Combine(Path.GetTempPath(), "HamRadioLink-com0com"); Directory.CreateDirectory(dir); string exe = Path.Combine(dir, res);
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(res))
                {
                    if (s == null) { err = "installateur com0com absent de cette version"; return false; }
                    using (FileStream f = File.Create(exe)) s.CopyTo(f);
                }
                string h; using (SHA256 sha = SHA256.Create()) using (FileStream f = File.OpenRead(exe)) h = BitConverter.ToString(sha.ComputeHash(f)).Replace("-", "").ToLowerInvariant();
                if (h != want) { err = "installateur com0com altéré (empreinte différente)"; try { File.Delete(exe); } catch { } return false; }
                CatLog.Event("com0com", "installation de com0com demandée");
                if (!RunAdmin(exe, "/S", dir, 300000, out err)) { CatLog.Event("com0com", "installation refusée : " + err); return false; }
                for (int i = 0; i < 40 && !Installed; i++) System.Threading.Thread.Sleep(500);
                if (!Installed) { err = "l'installation n'a pas abouti (setupc.exe introuvable)"; return false; }
                return true;
            }
            catch (Exception ex) { err = ex.Message; return false; }
        }
        // crée la paire a ↔ b (noms COMn)
        public static bool CreatePair(string a, string b, out string err)
        {
            err = null; string sc = SetupC(); if (sc == null) { err = "com0com n'est pas installé"; return false; }
            if (!IsComName(a) || !IsComName(b) || a.Equals(b, StringComparison.OrdinalIgnoreCase)) { err = "noms de ports invalides"; return false; }
            CatLog.Event("com0com", "création demandée de la paire " + a + " <-> " + b);
            // la sortie de setupc est écrite dans un fichier pour savoir pourquoi Windows refuse (pilote bloqué, intégrité de la mémoire, etc.)
            string log = Path.Combine(Path.GetTempPath(), "HamRadioLink-com0com-sortie.txt"); try { File.Delete(log); } catch { }
            string cmd = "/c \"cd /d \"" + Path.GetDirectoryName(sc) + "\" && \"" + sc + "\" --silent install PortName=" + a + ",EmuBR=yes PortName=" + b + ",EmuBR=yes > \"" + log + "\" 2>&1\"";
            if (!RunAdmin("cmd.exe", cmd, Path.GetDirectoryName(sc), 60000, out err)) { CatLog.Event("com0com", "création refusée : " + err); return false; }
            string outp = ""; try { if (File.Exists(log)) outp = File.ReadAllText(log).Trim(); } catch { }
            if (outp.Length > 0) CatLog.Event("com0com", "sortie de setupc : " + outp.Replace("\r", " ").Replace("\n", " | "));
            for (int i = 0; i < 50; i++)
            {
                foreach (Pair p in Pairs()) if (p.A.Equals(a, StringComparison.OrdinalIgnoreCase) && p.B.Equals(b, StringComparison.OrdinalIgnoreCase)) { for (int j = 0; j < 20; j++) { bool ok = false; foreach (string s in PortsNow()) if (s.Equals(a, StringComparison.OrdinalIgnoreCase)) ok = true; if (ok) return true; System.Threading.Thread.Sleep(300); } return true; }
                System.Threading.Thread.Sleep(500);
            }
            if (outp.IndexOf("already logged as", StringComparison.OrdinalIgnoreCase) >= 0)
            {   // Windows garde ce nom de port réservé : la moitié de paire créée est retirée pour ne rien laisser de bancal
                try { foreach (Pair p in Pairs()) if (p.A.Equals(a, StringComparison.OrdinalIgnoreCase) || p.B.Equals(b, StringComparison.OrdinalIgnoreCase)) { string e2; RemovePair(p, out e2); } } catch { }
                Match mm = Regex.Match(outp, @"port name (COM\d+) is already", RegexOptions.IgnoreCase); string nm = mm.Success ? mm.Groups[1].Value : "ce port";
                err = "Windows garde le nom " + nm + " réservé dans sa base des ports COM (ancien appareil ou ancienne paire effacée) : choisissez d'autres numéros de ports (la liste propose maintenant des numéros libres), ou libérez-le : Gestionnaire de périphériques > Affichage > Afficher les périphériques cachés, dérouler « Ports (COM et LPT) », clic droit sur le port grisé " + nm + " > Désinstaller le périphérique.";
                CatLog.Event("com0com", "nom de port réservé dans ComDB : " + nm); return false;
            }
            string why = outp.Length > 0 ? " Réponse de com0com : " + (outp.Length > 300 ? outp.Substring(0, 300) : outp) : "";
            err = "la paire n'est pas apparue (autorisation refusée ou pilote non confirmé ?)." + why + " Si le Gestionnaire de périphériques montre « com0com - bus for serial port pair emulator » avec un triangle jaune et « Code 52 » (signature du pilote non vérifiable), c'est Windows 11 qui bloque ce pilote ancien (mise à jour d'avril 2026) : HamRadioLink propose alors de l'autoriser (une seule question, Secure Boot et intégrité de la mémoire restent actifs). Sinon, créez la paire avec « Setup Command Prompt » de com0com.";
            return false;
        }
        // supprime la paire n (CNCAn / CNCBn) : seulement une paire que la fenêtre a listée
        public static bool RemovePair(Pair p, out string err)
        {
            err = null; string sc = SetupC(); if (sc == null) { err = "com0com n'est pas installé"; return false; }
            CatLog.Event("com0com", "suppression demandée de la paire " + p.A + " <-> " + p.B + " (n° " + p.N + ")");
            if (!RunAdmin("cmd.exe", "/c \"cd /d \"" + Path.GetDirectoryName(sc) + "\" && \"" + sc + "\" --silent remove " + p.N + "\"", Path.GetDirectoryName(sc), 60000, out err)) { CatLog.Event("com0com", "suppression refusée : " + err); return false; }
            for (int i = 0; i < 50; i++)
            {
                bool still = false; foreach (Pair q in Pairs()) if (q.N == p.N) still = true;
                if (!still) return true; System.Threading.Thread.Sleep(500);
            }
            err = "la paire est toujours présente (autorisation refusée, ou port encore utilisé par un logiciel ?)"; return false;
        }
        // Windows 11 (mise à jour d'avril 2026) ne fait plus confiance aux anciens pilotes « à signature croisée », dont com0com 3.0.0.0 : le pilote reste arrêté (code 52),
        // la paire n'apparaît pas. Renvoie le code d'erreur Windows (37, 38, 39 ou 52) d'un périphérique com0com refusé, 0 si aucun (lecture seule, sans droits d'administrateur).
        public static int BlockedCode()
        {
            try
            {
                using (System.Management.ManagementObjectSearcher s = new System.Management.ManagementObjectSearcher("SELECT DeviceID, ConfigManagerErrorCode FROM Win32_PnPEntity WHERE DeviceID LIKE 'ROOT\\\\COM0COM\\\\%'"))
                    foreach (System.Management.ManagementBaseObject o in s.Get())
                    {
                        int c = Convert.ToInt32(o["ConfigManagerErrorCode"]);
                        if (c == 37 || c == 38 || c == 39 || c == 52) { CatLog.Event("com0com", "périphérique " + o["DeviceID"] + " refusé par Windows : code d'erreur " + c); return c; }
                    }
            }
            catch { }
            return 0;
        }
        const string PolicyGuid = "{8F9CB695-5D48-48D6-A329-7202B44607E3}";
        static string CiTool()
        {
            string sys = Environment.GetFolderPath(Environment.SpecialFolder.Windows), d = (!Environment.Is64BitProcess && Environment.Is64BitOperatingSystem) ? "Sysnative" : "System32";
            string p = Path.Combine(sys, d, "CiTool.exe"); return File.Exists(p) ? p : null;
        }
        // Une seule question : autoriser com0com en retirant UNIQUEMENT la politique Windows des pilotes à signature croisée (Secure Boot et intégrité de la mémoire restent actifs),
        // puis redémarrage. Renvoie true si la politique a été retirée (redémarrage nécessaire). Jamais sans réponse Oui de l'utilisateur.
        public static bool AuthorizeDriver(IWin32Window owner, int code)
        {
            string ci = CiTool();
            if (ci == null)
            {
                MessageBox.Show(owner, "Windows refuse de charger le pilote com0com (code d'erreur " + code + ") : depuis la mise à jour d'avril 2026, Windows 11 n'accorde plus sa confiance à ce pilote ancien, et la paire ne peut pas être créée.\n\n" +
                    "L'outil CiTool.exe, qui permet de l'autoriser en gardant les protections, est absent : il vient avec la mise à jour de juillet 2026 de Windows. Installez les mises à jour de Windows puis réessayez, ou retirez la politique à la main (page Microsoft « The Windows Driver Policy »).", "Partage du poste — com0com", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                CatLog.Event("com0com", "CiTool.exe absent : autorisation automatique impossible"); return false;
            }
            string q = "Windows 11 refuse le pilote com0com (code d'erreur " + code + ") : depuis la mise à jour d'avril 2026, il ne fait plus confiance à ce pilote ancien, nécessaire au partage par port COM virtuel.\n\n" +
                "HamRadioLink peut l'autoriser en retirant UNIQUEMENT la règle Windows qui bloque ces anciens pilotes. Secure Boot et l'intégrité de la mémoire restent actifs. Windows demandera l'autorisation d'administrateur, puis un redémarrage de l'ordinateur sera nécessaire.\n\nAutoriser maintenant ?";
            if (MessageBox.Show(owner, q, "Partage du poste — com0com", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) { CatLog.Event("com0com", "autorisation du pilote refusée par l'utilisateur"); return false; }
            string log = Path.Combine(Path.GetTempPath(), "HamRadioLink-citool-sortie.txt"); try { File.Delete(log); } catch { }
            CatLog.Event("com0com", "retrait de la politique Windows " + PolicyGuid + " (CiTool)");
            int rc; string err;
            if (!RunAdminCode("cmd.exe", "/c \"\"" + ci + "\" --remove-policy " + PolicyGuid + " > \"" + log + "\" 2>&1\"", Path.GetTempPath(), 60000, out rc, out err)) { CatLog.Event("com0com", "CiTool non lancé : " + err); MessageBox.Show(owner, "Autorisation impossible : " + err, "Partage du poste — com0com", MessageBoxButtons.OK, MessageBoxIcon.Warning); return false; }
            string outp = ""; try { if (File.Exists(log)) outp = File.ReadAllText(log).Trim(); } catch { }
            CatLog.Event("com0com", "CiTool : code de sortie " + rc + (outp.Length > 0 ? " — " + outp.Replace("\r", " ").Replace("\n", " | ") : ""));
            if (rc != 0) { MessageBox.Show(owner, "Windows n'a pas retiré la règle (code " + rc + ")." + (outp.Length > 0 ? "\n\n" + (outp.Length > 300 ? outp.Substring(0, 300) : outp) : ""), "Partage du poste — com0com", MessageBoxButtons.OK, MessageBoxIcon.Warning); return false; }
            if (MessageBox.Show(owner, "Autorisation faite.\n\nRedémarrer l'ordinateur maintenant ? (Enregistrez d'abord votre travail dans les autres logiciels.)\n\nAprès le redémarrage, relancez HamRadioLink et recréez la paire.", "Partage du poste — com0com", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                CatLog.Event("com0com", "redémarrage de l'ordinateur demandé");
                try { Process.Start(new ProcessStartInfo("shutdown.exe", "/r /t 15 /c \"HamRadioLink : redémarrage pour autoriser le pilote com0com\"") { UseShellExecute = false, CreateNoWindow = true }); } catch { }
            }
            return true;
        }
        static bool RunAdminCode(string exe, string args, string workDir, int timeoutMs, out int code, out string err)
        {
            err = null; code = -1;
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(exe, args); psi.Verb = "runas"; psi.UseShellExecute = true; psi.WorkingDirectory = workDir; psi.WindowStyle = ProcessWindowStyle.Hidden;
                using (Process p = Process.Start(psi)) { if (p == null) { err = "démarrage impossible"; return false; } if (!p.WaitForExit(timeoutMs)) { err = "délai dépassé"; return false; } code = p.ExitCode; }
                return true;
            }
            catch (Win32Exception ex) { err = ex.NativeErrorCode == 1223 ? "autorisation administrateur refusée" : ex.Message; return false; }
            catch (Exception ex) { err = ex.Message; return false; }
        }        static bool RunAdmin(string exe, string args, string workDir, int timeoutMs, out string err)
        {
            err = null;
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(exe, args); psi.Verb = "runas"; psi.UseShellExecute = true; psi.WorkingDirectory = workDir; psi.WindowStyle = ProcessWindowStyle.Hidden;
                using (Process p = Process.Start(psi)) { if (p == null) { err = "démarrage impossible"; return false; } if (!p.WaitForExit(timeoutMs)) { err = "délai dépassé"; return false; } }
                return true;
            }
            catch (Win32Exception ex) { err = ex.NativeErrorCode == 1223 ? "autorisation administrateur refusée" : ex.Message; return false; }
            catch (Exception ex) { err = ex.Message; return false; }
        }
    }
}
