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
        static readonly Regex secret = new Regex("pass|pwd|\\.pw$|token|secret|apikey|api_key|\\.key$|\\.code$|\\.user$|mail|cookie|credential|hash|mdp|hamqso\\.port$|cl\\.list$|osv\\.\\d+\\.(url|hdr|tpl)$", RegexOptions.IgnoreCase);      // les six derniers : la clé d'envoi y est rangée sous un autre nom
        static string Safe(Func<string> f) { try { return f(); } catch (Exception ex) { return "(indisponible : " + ex.Message + ")"; } }
        public static string Build()
        {
            StringBuilder b = new StringBuilder(); DateTime now = DateTime.Now;
            b.AppendLine("=== Rapport de dépannage HamRadioLink ===");
            b.AppendLine("Version : " + MainForm.Version + "   Date : " + now.ToString("yyyy-MM-dd HH:mm:ss"));
            b.AppendLine("Windows : " + SysReport.Windows() + (Environment.Is64BitOperatingSystem ? ", 64 bits" : ", 32 bits") + "   .NET : " + Environment.Version + "   Langue : " + CultureInfo.CurrentUICulture.Name);
            b.AppendLine("Programme : " + SysReport.Program());
            b.AppendLine("Lancé depuis : " + Safe(delegate { return Path.GetDirectoryName(Application.ExecutablePath); }) + "   Ouvert depuis : " + Safe(delegate { return (now - System.Diagnostics.Process.GetCurrentProcess().StartTime).ToString(@"d\.hh\:mm\:ss"); }));
            b.AppendLine("Écrans : " + Safe(delegate { StringBuilder s = new StringBuilder(); foreach (Screen sc in Screen.AllScreens) s.Append(sc.Bounds.Width + "x" + sc.Bounds.Height + (sc.Primary ? "*" : "") + " "); return s.ToString().Trim(); }));
            b.AppendLine("Ports série : " + Safe(delegate { return string.Join(" ", System.IO.Ports.SerialPort.GetPortNames()); }));
            b.AppendLine("Journal des commandes : " + (CatLog.On ? "actif" : "DÉSACTIVÉ (aucun événement enregistré)") + (CatLog.Detail ? ", détaillé" : ""));
            b.AppendLine();
            b.AppendLine("--- Postes ouverts ---");
            b.AppendLine(Safe(Radios));
            b.AppendLine();
            b.AppendLine("--- Erreurs depuis le démarrage, même sans message affiché (dernière fois, nombre, raison, [endroit du programme]) ---");
            b.AppendLine(Safe(ErrLog.Report));
            b.AppendLine();
            b.AppendLine("--- Arrêts inattendus de la dernière semaine ---");
            b.AppendLine(Safe(ErrLog.Crashes));
            b.AppendLine();
            b.AppendLine("--- Alertes de la dernière semaine ---");
            b.AppendLine(Safe(delegate { StringBuilder s = new StringBuilder(); List<AlertLog.Item> l = new List<AlertLog.Item>(AlertLog.All()); int from = Math.Max(0, l.Count - 40); for (int i = from; i < l.Count; i++) s.AppendLine(l[i].T.ToString("yyyy-MM-dd HH:mm:ss") + "  " + l[i].Radio + "  " + l[i].Text); return s.Length > 0 ? s.ToString().TrimEnd() : "(aucune)"; }));
            b.AppendLine();
            b.AppendLine("--- Partage par port COM virtuel (com0com) ---");
            b.AppendLine(Safe(SysReport.Com0com));
            b.AppendLine();
            b.AppendLine("--- Cartes son ---");
            b.AppendLine(Safe(delegate { StringBuilder s = new StringBuilder(); foreach (AudioEndpoints.Endpoint e in AudioEndpoints.All()) s.AppendLine((e.Capture ? "entrée  " : "sortie  ") + e.Name); return s.ToString().TrimEnd(); }));
            b.AppendLine();
            b.AppendLine("--- État de l'ampli IC-PW2 ---");
            b.AppendLine(Safe(delegate { return Pw2Hub.Report(); }));
            b.AppendLine("--- État du son par le LAN Icom ---");
            b.AppendLine(Safe(delegate { return IcomLanAudio.Report(); }));
            b.AppendLine("--- Son du poste actif ---");
            b.AppendLine(Safe(delegate { return SoundCards.Report(MicRoute.Key); }));
            b.AppendLine();
            b.AppendLine("--- Réglages (settings.ini ; mots de passe, jetons et clés masqués) ---");
            b.AppendLine(Safe(delegate
            {
                // les valeurs en service, et non le fichier : on voit ainsi un réglage que Windows aurait refusé d'enregistrer
                Cfg.Flush(); FileInfo f = new FileInfo(Path.Combine(Cfg.Dir ?? ".", "settings.ini")); List<string> o = new List<string>(); o.Add("# " + f.FullName + (f.Exists ? " : " + f.Length + " octets, écrit le " + f.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss") : " : ABSENT"));
                foreach (string l in Cfg.Dump().Split(new string[] { "\r\n" }, StringSplitOptions.RemoveEmptyEntries))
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
            return SysReport.NoName(b.ToString());
        }
        // chaque poste ouvert : sa liaison, son état, ce que le poste a répondu
        static string Radios()
        {
            StringBuilder s = new StringBuilder(); if (BtLink.AllRigs != null) foreach (Rig r in BtLink.AllRigs())
            {
                if (r == null || r.Def == null) continue; string k = r.Def.Key, lk = "link." + k + "."; ILink l = r.Link;
                s.AppendLine(k + " (" + r.Def.Name + ") : " + (l != null ? "liaison " + l.Name + (l.Baud > 0 ? ", " + l.Baud + " bauds" : "") : "pas de liaison") + ", " + (r.Connected ? "le poste répond" : "le poste ne répond pas") + (r.Loading ? ", première lecture en cours" : "") + (r.SeenId.Length > 0 ? ", identifiant reçu " + r.SeenId : "") + ", " + r.Errors + " refus « ?; »"
                    + (ShareOpts.IsOn(k) ? ", partage : " + (Cfg.GetBool(ShareOpts.K(k, "comOn"), false) ? "port COM " + Cfg.Get(ShareOpts.K(k, "com"), "") : "") + (Cfg.GetBool(ShareOpts.K(k, "tcpOn"), false) ? " TCP " + Cfg.Get(ShareOpts.K(k, "tcpPort"), "") : "") : "") + ". État affiché : " + r.Status);
            }
            return s.Length > 0 ? s.ToString().TrimEnd() : "(aucun)";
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
