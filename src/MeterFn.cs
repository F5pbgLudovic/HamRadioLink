using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace HamRadioLink
{
    // Fonction d'un vu-mètre ajouté : donne à un vu-mètre à barres la même échelle, la même graduation (S, watts, ROS…) et le même comportement
    // (clic droit : barres / aiguille, alerte, étalonnage) que les vu-mètres d'origine du FT-2000.
    public static class MeterFn
    {
        public static readonly string[] Ids = { "", "sm", "po", "swr", "alc", "comp", "idd", "vdd" };
        public static readonly string[] Names = { "Aucune (échelle en %)", "S-mètre", "Puissance (PO)", "ROS / SWR", "ALC", "COMP (compression)", "Courant (ID)", "Tension (VDD)" };
        public static string Detect(string name)
        {
            string n = name ?? "";
            if (Regex.IsMatch(n, @"(?i)\bs[-\s]?m[eè]tre?\b|\bs[-\s]?meter|\bsmeter|\bs[-\s]?level|niveau s\b|^s\b")) return "sm";
            if (Regex.IsMatch(n, @"(?i)swr|\bros\b|r[eé]flect|stationnaire")) return "swr";
            if (Regex.IsMatch(n, @"(?i)\balc\b")) return "alc";
            if (Regex.IsMatch(n, @"(?i)comp")) return "comp";
            if (Regex.IsMatch(n, @"(?i)\bpo\b|power|puissance|\bwatt")) return "po";
            if (Regex.IsMatch(n, @"(?i)\bvdd\b|\bvd\b|tension|voltage")) return "vdd";
            if (Regex.IsMatch(n, @"(?i)\bid\b|\bidd\b|courant|current")) return "idd";
            return "";
        }
        // fonctions du grand S-mètre à aiguille (clic gauche = suivante) : toutes ou seulement certaines
        public static readonly string[] BigIds = { "po", "swr", "alc", "comp", "idd", "vdd" };
        public static readonly string[] BigNames = { "Puissance (PO)", "ROS (SWR)", "ALC", "COMP", "Courant (ID)", "Tension (VDD)" };
        public static string BigPack(bool[] on) { int n = 0; List<string> l = new List<string>(); for (int i = 0; i < BigIds.Length; i++) if (on[i]) { n++; l.Add(BigIds[i]); } return n == 0 || n == BigIds.Length ? "" : string.Join(",", l.ToArray()); }
        public static int Index(string fn) { int i = Array.IndexOf(Ids, fn ?? ""); return i < 0 ? 0 : i; }
        // S-mètre : échelle S ; mesures d'émission : en %, actives seulement en émission
        public static void Apply(Ctl c, string fn)
        {
            c.Fn = fn ?? ""; if (c.K != Kind.Meter) return;
            if (c.Fn == "sm") { c.Fmt = "s"; c.TxOnly = false; }
            else if (c.Fn.Length > 0) { c.Fmt = "pct"; c.TxOnly = true; }
        }
    }
}