using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace HamRadioLink.IC7760
{
    // Serveur de commande IP (port 7809, protocole compatible HRD) : traduction des mêmes commandes vers l'IC-7760,
    // dont la liaison CI-V est tenue par sa propre fenêtre (HamRadioLink.IC7760.Rig) et non par le moteur CAT commun.
    public static class CmdBridge
    {
        // nom HRD -> (mode CI-V, DATA) ; les logiciels voient les noms de CmdServer.Show (USB-D y devient DATA-U, qu'ils connaissent)
        static readonly string[] Names = { "LSB", "USB", "CW", "CW-R", "RTTY", "RTTY-R", "AM", "FM", "PSK", "PSK-R", "LSB-D", "USB-D", "AM-D", "FM-D" };
        static readonly int[] Modes = { 0, 1, 3, 7, 4, 8, 2, 5, 0x12, 0x13, 0, 1, 2, 5 };
        static readonly int[] Datas = { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1 };
        static string Clean(string s) { return s.Trim().Trim('{', '}').Replace('~', ' ').Trim(); }
        static bool IsModeName(string n) { return n.Equals("Mode", StringComparison.OrdinalIgnoreCase) || n.Equals("Main Mode", StringComparison.OrdinalIgnoreCase) || n.Equals("Mode A", StringComparison.OrdinalIgnoreCase); }
        public static string ModeName(int mode, int data)
        {
            for (int i = 0; i < Names.Length; i++) if (Modes[i] == mode && (Datas[i] != 0) == (data > 0)) return Names[i];
            for (int i = 0; i < Names.Length; i++) if (Modes[i] == mode) return Names[i];
            return "";
        }

        public static string Handle(Rig rig, string cmd, int port)
        {
            Match m = Regex.Match(cmd, @"^\[\d+\]\s*(.*)$"); if (m.Success) cmd = m.Groups[1].Value.Trim();
            string lc = cmd.ToLowerInvariant(); int rx = rig.Sel;
            // poste non joignable : toute commande de changement est refusée
            if (lc.StartsWith("set ") && !rig.Connected) { CatLog.Event("serveur " + port, "refusé, IC-7760 non connecté : " + cmd); return "ERROR"; }
            switch (lc)
            {
                case "get context": return "1";
                case "get id": return "HamRadioLink";
                case "get version": return HamRadioLink.MainForm.Version;
                case "get radios": return "1:IC-7760";
                case "get radio": return "IC-7760";
                case "get vfo-count": return "1";
                case "get buttons": return "TX,MOX,Split";
                case "get dropdowns": return "Mode";
                case "get sliders": return "";
                case "get ext-buttons": case "get ext-sliders": return "";
                case "get frequency": return rig.Rx[rx].Freq.ToString(CultureInfo.InvariantCulture);
                case "get frequencies": return rig.Rx[rx].Freq.ToString(CultureInfo.InvariantCulture) + "-" + rig.Rx[1 - rx].Freq.ToString(CultureInfo.InvariantCulture);
            }
            if ((m = Regex.Match(cmd, @"^get dropdown-list\s+(.+)$", RegexOptions.IgnoreCase)).Success) return IsModeName(Clean(m.Groups[1].Value)) ? string.Join(",", Array.ConvertAll<string, string>(Names, HamRadioLink.CmdServer.Show)) : "ERROR";
            if ((m = Regex.Match(cmd, @"^get dropdown-text\s+(.+)$", RegexOptions.IgnoreCase)).Success)
                return IsModeName(Clean(m.Groups[1].Value)) ? "Mode:" + HamRadioLink.CmdServer.Told(ModeName(rig.Rx[rx].Mode, rig.Rx[rx].Data)) : "ERROR";
            if ((m = Regex.Match(cmd, @"^get button-select\s+(\S+)$", RegexOptions.IgnoreCase)).Success)
            {
                string b = Clean(m.Groups[1].Value).ToUpperInvariant();
                if (b == "TX" || b == "MOX" || b == "PTT") return rig.Ptt ? "1" : "0";
                if (b == "SPLIT") return rig.Split ? "1" : "0";
                return "ERROR";
            }
            if ((m = Regex.Match(cmd, @"^set frequency-hz\s+(\d+)$", RegexOptions.IgnoreCase)).Success) return SetFreq(rig, rx, m.Groups[1].Value, port);
            if ((m = Regex.Match(cmd, @"^set frequencies-hz\s+(\d+)\s+(\d+)$", RegexOptions.IgnoreCase)).Success)
            {
                string r = SetFreq(rig, rx, m.Groups[1].Value, port); if (r == "OK") r = SetFreq(rig, 1 - rx, m.Groups[2].Value, port); return r;
            }
            if ((m = Regex.Match(cmd, @"^set dropdown\s+(\S+)\s+(\S+)(?:\s+(\d+))?$", RegexOptions.IgnoreCase)).Success)
            {
                if (!IsModeName(Clean(m.Groups[1].Value))) return "ERROR"; string want = Clean(m.Groups[2].Value);
                for (int i = 0; i < Names.Length; i++)
                    if (Names[i].Equals(want, StringComparison.OrdinalIgnoreCase) || HamRadioLink.CmdServer.Show(Names[i]).Equals(want, StringComparison.OrdinalIgnoreCase) || (want.Equals("CW-U", StringComparison.OrdinalIgnoreCase) && Names[i] == "CW") || (want.Equals("CW-L", StringComparison.OrdinalIgnoreCase) && Names[i] == "CW-R"))
                    { RxState s = rig.Rx[rx]; rig.SetMode(rx, Modes[i], Datas[i], s.Filter == 0 ? 1 : s.Filter); return "OK"; }
                return "ERROR";
            }
            if ((m = Regex.Match(cmd, @"^set button-select\s+(\S+)\s+([01])$", RegexOptions.IgnoreCase)).Success)
            {
                string b = Clean(m.Groups[1].Value).ToUpperInvariant(); bool on = m.Groups[2].Value == "1";
                if (b == "TX" || b == "MOX" || b == "PTT") { rig.SetPtt(on); Guard(rig, on, port); return "OK"; }
                if (b == "SPLIT") { rig.SetSplit(on); return "OK"; }
                return "ERROR";
            }
            return "ERROR";
        }
        // sécurité : une émission lancée par le serveur IP est coupée après le délai choisi (clic droit sur PTT), sinon après 3 minutes
        static System.Threading.Timer guard;
        static void Guard(Rig rig, bool on, int port)
        {
            lock (typeof(CmdBridge))
            {
                if (guard != null) { guard.Dispose(); guard = null; }
                if (!on) return; int lim = HamRadioLink.Cfg.GetInt("ptt.timeout.ic7760", 0); if (lim <= 0) lim = 180;
                guard = new System.Threading.Timer(delegate { try { if (rig.Ptt) { rig.SetPtt(false); CatLog.Event("serveur " + port, "émission coupée automatiquement (délai de sécurité " + lim + " s)"); } } catch { } }, null, lim * 1000, System.Threading.Timeout.Infinite);
            }
        }
        static string SetFreq(Rig rig, int rx, string hz, int port)
        {
            long f; if (!long.TryParse(hz, NumberStyles.Integer, CultureInfo.InvariantCulture, out f) || f < 30000 || f > 60000000) { CatLog.Event("serveur " + port, "fréquence refusée (" + hz + " Hz : hors limites de l'IC-7760)"); return "ERROR"; }
            rig.SetFreq(rx, f); return "OK";
        }
    }
}
