using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Rapport de dépannage : version, ordinateur, ports, cartes son, réglages (mots de passe masqués), état de l'ampli et du son LAN, puis les événements des dernières 24 h.
    public static class DiagLog
    {
        static readonly Regex secret = new Regex("pass|pwd|\\.pw$|token|secret|apikey|api_key|\\.key$|\\.code$|\\.user$|mail|cookie|credential|hash|mdp", RegexOptions.IgnoreCase);
        static string Safe(Func<string> f) { try { return f(); } catch (Exception ex) { return "(indisponible : " + ex.Message + ")"; } }
        public static string Build()
        {
            StringBuilder b = new StringBuilder(); DateTime now = DateTime.Now;
            b.AppendLine("=== Rapport de dépannage HamRadioLink ===");
            b.AppendLine("Version : " + MainForm.Version + "   Date : " + now.ToString("yyyy-MM-dd HH:mm:ss"));
            b.AppendLine("Windows : " + Environment.OSVersion + (Environment.Is64BitOperatingSystem ? " (64 bits)" : " (32 bits)") + "   .NET : " + Environment.Version + "   Langue : " + CultureInfo.CurrentUICulture.Name);
            b.AppendLine("Lancé depuis : " + Safe(delegate { return Path.GetDirectoryName(Application.ExecutablePath); }) + "   Ouvert depuis : " + Safe(delegate { return (now - System.Diagnostics.Process.GetCurrentProcess().StartTime).ToString(@"d\.hh\:mm\:ss"); }));
            b.AppendLine("Écrans : " + Safe(delegate { StringBuilder s = new StringBuilder(); foreach (Screen sc in Screen.AllScreens) s.Append(sc.Bounds.Width + "x" + sc.Bounds.Height + (sc.Primary ? "*" : "") + " "); return s.ToString().Trim(); }));
            b.AppendLine("Ports série : " + Safe(delegate { return string.Join(" ", System.IO.Ports.SerialPort.GetPortNames()); }));
            b.AppendLine("Journal des commandes : " + (CatLog.On ? "actif" : "DÉSACTIVÉ (aucun événement enregistré)") + (CatLog.Detail ? ", détaillé" : ""));
            b.AppendLine();
            b.AppendLine("--- Cartes son ---");
            b.AppendLine(Safe(delegate { StringBuilder s = new StringBuilder(); foreach (AudioEndpoints.Endpoint e in AudioEndpoints.All()) s.AppendLine((e.Capture ? "entrée  " : "sortie  ") + e.Name); return s.ToString().TrimEnd(); }));
            b.AppendLine();
            b.AppendLine("--- État de l'ampli IC-PW2 ---");
            b.AppendLine(Safe(delegate { return Pw2Hub.Report(); }));
            b.AppendLine("--- État du son par le LAN Icom ---");
            b.AppendLine(Safe(delegate { return IcomLanAudio.Report(); }));
            b.AppendLine();
            b.AppendLine("--- Réglages (settings.ini ; mots de passe, jetons et clés masqués) ---");
            b.AppendLine(Safe(delegate
            {
                Cfg.Flush(); string p = Path.Combine(Cfg.Dir ?? ".", "settings.ini"); if (!File.Exists(p)) return "(fichier absent)";
                List<string> o = new List<string>();
                using (StreamReader r = new StreamReader(new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.ReadWrite), Encoding.UTF8))
                    for (string l; (l = r.ReadLine()) != null; )
                    {
                        int i = l.IndexOf('='); if (i <= 0) { o.Add(l); continue; }
                        string k = l.Substring(0, i), v = l.Substring(i + 1);
                        if (secret.IsMatch(k) && v.Length > 0) v = "***"; else if (v.Length > 240) v = v.Substring(0, 240) + "…";
                        o.Add(k + "=" + v);
                    }
                return string.Join("\r\n", o.ToArray());
            }));
            b.AppendLine();
            b.AppendLine("--- Événements des dernières 24 h ---");
            b.AppendLine(Safe(delegate { return Events(now); }));
            return b.ToString();
        }
        // lignes du journal des commandes des dernières 24 h (le fichier du jour entier, celui de la veille à partir de l'heure actuelle)
        static string Events(DateTime now)
        {
            CatLog.FlushNow(); List<string> o = new List<string>();
            for (int d = 1; d >= 0; d--)
            {
                string f = Path.Combine(CatLog.Dir, "hamradiolink-" + now.AddDays(-d).ToString("yyyy-MM-dd") + ".log"); if (!File.Exists(f)) continue;
                string from = d == 1 ? now.ToString("HH:mm:ss") : "";
                if (d == 1) o.Add("# " + now.AddDays(-1).ToString("yyyy-MM-dd") + " (veille)");
                if (d == 0) o.Add("# " + now.ToString("yyyy-MM-dd") + " (aujourd'hui)");
                using (StreamReader r = new StreamReader(new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite), Encoding.UTF8))
                    for (string l; (l = r.ReadLine()) != null; ) if (from.Length == 0 || l.Length < 8 || l[2] != ':' || string.CompareOrdinal(l.Substring(0, 8), from) >= 0) o.Add(l);
            }
            if (o.Count > 6000) o.RemoveRange(0, o.Count - 6000);
            return o.Count == 0 ? "(aucun événement)" : string.Join("\r\n", o.ToArray());
        }
    }
}
