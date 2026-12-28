using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Ports;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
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
        public static bool Installed { get { return TestCode != 0 || SetupC() != null; } }

        // paires déclarées dans le registre (lecture seule, sans droits d'administrateur)
        public static List<Pair> Pairs()
        {
            List<Pair> l = new List<Pair>(); if (TestCode != 0) return l;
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
                if (!RunAdmin(exe, "/S", dir, 300000, out err)) return Failed("installation", err);
                for (int i = 0; i < 40 && !Installed; i++) System.Threading.Thread.Sleep(500);
                if (!Installed) { err = "l'installation n'a pas abouti (setupc.exe introuvable, code de fin " + lastCode + ")"; return Failed("installation", err); }
                return true;
            }
            catch (Exception ex) { err = ex.Message; return Failed("installation", ErrLog.Say(ex)); }
        }
        // échec d'une opération sur com0com : le journal du jour garde l'état complet de Windows et du pilote à cet instant, repris dans le log de dépannage
        public const string Where = "\n\nLes détails sont dans Paramètres (⚙) > Log de dépannage : enregistrez-le et joignez-le à votre message si vous demandez de l'aide.";
        public static bool Failed(string what, string err)
        {
            CatLog.Event("com0com", what + " : ÉCHEC, " + err); try { foreach (string s in SysReport.Com0com().Split(new string[] { "\r\n" }, StringSplitOptions.RemoveEmptyEntries)) CatLog.Event("com0com", "   " + s.Trim()); } catch (Exception ex) { CatLog.Event("com0com", ErrLog.Say(ex)); } CatLog.FlushNow(); return false;
        }
        // crée la paire a ↔ b (noms COMn)
        public static bool CreatePair(string a, string b, out string err)
        {
            err = null; string sc = SetupC(); if (sc == null) { err = "com0com n'est pas installé"; return false; }
            if (!IsComName(a) || !IsComName(b) || a.Equals(b, StringComparison.OrdinalIgnoreCase)) { err = "noms de ports invalides"; return false; }
            CatLog.Event("com0com", "création demandée de la paire " + a + " <-> " + b);
            string outp; if (!RunSetup(sc, "install PortName=" + a + ",EmuBR=yes PortName=" + b + ",EmuBR=yes", out outp, out err)) return Failed("création de la paire " + a + " / " + b, err);
            for (int i = 0; i < 50; i++)
            {
                if ((i == 5 || i == 15) && BlockedCode() != 0) break;   // pilote refusé par Windows : inutile d'attendre davantage
                foreach (Pair p in Pairs()) if (p.A.Equals(a, StringComparison.OrdinalIgnoreCase) && p.B.Equals(b, StringComparison.OrdinalIgnoreCase)) { for (int j = 0; j < 20; j++) { bool ok = false; foreach (string s in PortsNow()) if (s.Equals(a, StringComparison.OrdinalIgnoreCase)) ok = true; if (ok) return true; System.Threading.Thread.Sleep(300); } return true; }
                System.Threading.Thread.Sleep(500);
            }
            if (outp.IndexOf("already logged as", StringComparison.OrdinalIgnoreCase) >= 0)
            {   // Windows garde ce nom de port réservé : la moitié de paire créée est retirée pour ne rien laisser de bancal
                try { foreach (Pair p in Pairs()) if (p.A.Equals(a, StringComparison.OrdinalIgnoreCase) || p.B.Equals(b, StringComparison.OrdinalIgnoreCase)) { string e2; RemovePair(p, out e2); } } catch { }
                Match mm = Regex.Match(outp, @"port name (COM\d+) is already", RegexOptions.IgnoreCase); string nm = mm.Success ? mm.Groups[1].Value : "ce port";
                err = "Windows garde le nom " + nm + " réservé dans sa base des ports COM (ancien appareil ou ancienne paire effacée) : choisissez d'autres numéros de ports (la liste propose maintenant des numéros libres), ou libérez-le : Gestionnaire de périphériques > Affichage > Afficher les périphériques cachés, dérouler « Ports (COM et LPT) », clic droit sur le port grisé " + nm + " > Désinstaller le périphérique.";
                return Failed("création de la paire " + a + " / " + b, "nom de port réservé dans ComDB : " + nm);
            }
            string why = outp.Length > 0 ? " Réponse de com0com : " + (outp.Length > 300 ? outp.Substring(0, 300) : outp) : "";
            err = "la paire n'est pas apparue (autorisation refusée ou pilote non confirmé ?)." + why + " Vous pouvez aussi créer la paire avec « Setup Command Prompt » de com0com.";
            return Failed("création de la paire " + a + " / " + b, "la paire n'est pas apparue, code de fin de setupc : " + lastCode);
        }
        // setupc lancé en administrateur ; sa réponse passe par un fichier : elle dit pourquoi Windows refuse (pilote bloqué, intégrité de la mémoire, etc.)
        static bool RunSetup(string sc, string args, out string outp, out string err)
        {
            string dir = Path.GetDirectoryName(sc), log = Path.Combine(Path.GetTempPath(), "HamRadioLink-com0com-sortie.txt"); outp = ""; try { File.Delete(log); } catch { }
            bool ok = RunAdmin("cmd.exe", "/c \"cd /d \"" + dir + "\" && \"" + sc + "\" --silent " + args + " > \"" + log + "\" 2>&1\"", dir, 60000, out err);
            try { if (File.Exists(log)) using (FileStream f = new FileStream(log, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) using (StreamReader r = new StreamReader(f, Encoding.GetEncoding(System.Globalization.CultureInfo.CurrentCulture.TextInfo.OEMCodePage))) outp = r.ReadToEnd().Trim(); } catch { }      // écrit par une fenêtre de commandes : accents de sa page de code
            CatLog.Event("com0com", "réponse de setupc : " + (outp.Length > 0 ? Regex.Replace(outp, @"\s*[\r\n]+\s*", " | ") : "(rien)")); return ok;
        }
        // supprime la paire n (CNCAn / CNCBn) : seulement une paire que la fenêtre a listée
        public static bool RemovePair(Pair p, out string err)
        {
            err = null; string sc = SetupC(); if (sc == null) { err = "com0com n'est pas installé"; return false; }
            CatLog.Event("com0com", "suppression demandée de la paire " + p.A + " <-> " + p.B + " (n° " + p.N + ")");
            string outp; if (!RunSetup(sc, "remove " + p.N, out outp, out err)) return Failed("suppression de la paire n° " + p.N, err);
            for (int i = 0; i < 50; i++)
            {
                bool still = false; foreach (Pair q in Pairs()) if (q.N == p.N) still = true;
                if (!still) return true; System.Threading.Thread.Sleep(500);
            }
            err = "la paire est toujours présente (autorisation refusée, ou port encore utilisé par un logiciel ?)"; return Failed("suppression de la paire n° " + p.N, "la paire est toujours présente, code de fin de setupc : " + lastCode);
        }
        // Windows 11 (mise à jour d'avril 2026) bloque les anciens pilotes « à signature croisée », dont com0com 3.0.0.0 : le pilote reste arrêté (code 52) et la paire
        // n'apparaît pas. Renvoie le code d'erreur Windows (37, 38, 39 ou 52) quand aucun périphérique com0com ne marche, 0 sinon (lecture seule, sans droits d'administrateur).
        // HamRadioLink ne lève pas ce blocage lui-même : la procédure de Microsoft touche à la partition de démarrage (voir RefusedDlg).
        public static int TestCode;   // essais seulement : fait croire à un refus, sans lire ni ouvrir aucun port
        public static int BlockedCode()
        {
            if (TestCode != 0) return TestCode;
            int bad = 0; string ids = "";
            try
            {
                using (System.Management.ManagementObjectSearcher s = new System.Management.ManagementObjectSearcher("SELECT DeviceID, ConfigManagerErrorCode FROM Win32_PnPEntity WHERE DeviceID LIKE 'ROOT\\\\COM0COM\\\\%'"))
                    foreach (System.Management.ManagementBaseObject o in s.Get())
                    {
                        int c = Convert.ToInt32(o["ConfigManagerErrorCode"]); if (c == 0) return 0;
                        if (c == 37 || c == 38 || c == 39 || c == 52) { if (bad == 0) bad = c; ids += (ids.Length > 0 ? ", " : "") + o["DeviceID"]; }
                    }
            }
            catch (Exception ex) { CatLog.Event("com0com", "état du pilote illisible : " + ErrLog.Say(ex)); }
            if (bad != 0 && bad != told) { told = bad; System.Threading.ThreadPool.QueueUserWorkItem(delegate { Failed("pilote", "refusé par Windows, code d'erreur " + bad + " (" + ids + ")"); }); }      // l'état complet une seule fois et à part : la fenêtre Partage relit souvent ce code
            return bad;
        }
        static int told, lastCode;      // refus déjà noté ; code de fin de la dernière commande lancée en administrateur
        static bool RunAdmin(string exe, string args, string workDir, int timeoutMs, out string err)
        {
            err = null; lastCode = 0; Stopwatch sw = Stopwatch.StartNew(); CatLog.Event("com0com", "commande lancée en administrateur : " + SysReport.NoName(exe + " " + args));
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(exe, args); psi.Verb = "runas"; psi.UseShellExecute = true; psi.WorkingDirectory = workDir; psi.WindowStyle = ProcessWindowStyle.Hidden;
                using (Process p = Process.Start(psi)) { if (p == null) { err = "démarrage impossible"; return false; } if (!p.WaitForExit(timeoutMs)) { err = "délai de " + timeoutMs / 1000 + " s dépassé"; return false; } try { lastCode = p.ExitCode; } catch { lastCode = -1; } }
                CatLog.Event("com0com", "commande finie en " + (sw.ElapsedMilliseconds / 1000.0).ToString("0.0") + " s, code de fin " + lastCode + (lastCode == 0 ? "" : lastCode == -1 ? " (illisible)" : " (" + new Win32Exception(lastCode).Message + ")")); return true;
            }
            catch (Win32Exception ex) { err = ex.NativeErrorCode == 1223 ? "autorisation administrateur refusée" : ex.Message + " (code " + ex.NativeErrorCode + ")"; return false; }
            catch (Exception ex) { err = ex.Message; return false; }
        }
    }
}
