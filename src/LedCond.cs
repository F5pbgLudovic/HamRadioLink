using System;
using System.Collections.Generic;
using System.Globalization;

namespace HamRadioLink
{
    // Voyants intelligents (vue config, « Ajouter » > Voyant) : un voyant qui s'allume (fixe ou clignotant, couleur au choix) quand une condition sur l'état du poste est vraie :
    // émission, ROS ou puissance au-dessus d'un seuil, signal reçu fort, split, FT8/FT4, fréquence hors bande amateur, émission trop longue…
    public class LedCond
    {
        public string Id, Name, Short, Unit, Color; public bool HasThr; public double ThrDef; public int Blink;      // Blink : 0 fixe, 1 clignote lentement, 2 clignote vite
        static LedCond N(string id, string name, string shrt, bool hasThr, double thr, string unit, string color, int blink) { LedCond c = new LedCond(); c.Id = id; c.Name = name; c.Short = shrt; c.HasThr = hasThr; c.ThrDef = thr; c.Unit = unit; c.Color = color; c.Blink = blink; return c; }
        // couleurs d'origine du programme (RRGGBB)
        public const string Red = "FF423A", Green = "46E070", Amber = "FFB214", Cyan = "28CDEB", Blue = "4696FF";
        public static readonly LedCond[] All = {
            N("tx", "Émission en cours (PTT)", "ÉMISSION", false, 0, "", Red, 0),
            N("rx", "Réception (poste connecté, pas d'émission)", "RÉCEPTION", false, 0, "", Green, 0),
            N("conn", "Poste connecté", "CONNECTÉ", false, 0, "", Green, 0),
            N("noconn", "Poste non connecté (clignote)", "NON CONNECTÉ", false, 0, "", Red, 1),
            N("ros", "ROS supérieur à une valeur (en émission)", "ROS ÉLEVÉ", true, 2.0, "ROS", Red, 2),
            N("po", "Puissance émise supérieure à une valeur", "PUISSANCE", true, 50, "W (ou % si non étalonné)", Amber, 0),
            N("alc", "ALC supérieur à une valeur (en émission)", "ALC", true, 50, "%", Amber, 1),
            N("s", "Signal reçu supérieur à S…", "SIGNAL", true, 5, "S (1 à 9)", Green, 0),
            N("sdb", "Signal reçu supérieur à S9 + … dB", "SIGNAL FORT", true, 20, "dB au-dessus de S9", Cyan, 0),
            N("split", "Split actif", "SPLIT", false, 0, "", Amber, 0),
            N("ft8", "Mode FT8 / FT4 actif", "FT8", false, 0, "", Cyan, 0),
            N("outband", "Fréquence hors des bandes amateur (clignote)", "HORS BANDE", false, 0, "", Red, 1),
            N("txlong", "Émission continue depuis plus de … minutes", "ÉMISSION LONGUE", true, 3, "minutes", Red, 2),
            N("always", "Toujours allumé (décor, ou témoin clignotant)", "TÉMOIN", false, 0, "", Blue, 0),
        };
        public static LedCond Find(string id) { foreach (LedCond c in All) if (c.Id == id) return c; return null; }
        public static string[] Names() { string[] n = new string[All.Length + 1]; n[0] = "Selon une commande CAT lue sur le poste"; for (int i = 0; i < All.Length; i++) n[i + 1] = All[i].Name; return n; }
        public static int Index(string id) { for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return i + 1; return 0; }
        public static readonly string[] BlinkNames = { "Fixe", "Clignote lentement", "Clignote vite" };
        public static bool Phase(int blink) { if (blink == 1) return (Environment.TickCount / 500) % 2 == 0; if (blink >= 2) return (Environment.TickCount / 160) % 2 == 0; return true; }
        public static double Thr(Ctl c) { double v; LedCond d = Find(c.Cond); if (double.TryParse(c.Thr ?? "", NumberStyles.Float, CultureInfo.InvariantCulture, out v)) return v; return d != null ? d.ThrDef : 0; }

        static readonly Dictionary<Rig, long> txStart = new Dictionary<Rig, long>();
        static double Val(Rig r, string id, out Ctl m) { m = r.Def != null ? r.Def.Find(id) : null; if (m == null) return -1; double v; return double.TryParse(r.Get(id) ?? "", NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : -1; }
        // vrai quand la condition du voyant est remplie
        public static bool Eval(Rig r, Ctl c)
        {
            if (c.Cond == "always") return true; if (r == null || r.Def == null) return false;
            bool tx = r.Tx; double t = Thr(c); Ctl m; double v;
            lock (txStart) { if (tx) { if (!txStart.ContainsKey(r)) txStart[r] = Environment.TickCount; } else txStart.Remove(r); }
            switch (c.Cond)
            {
                case "tx": return tx;
                case "rx": return r.Connected && !tx;
                case "conn": return r.Connected;
                case "noconn": return !r.Connected;
                case "ros": v = Val(r, "swr", out m); return tx && m != null && v >= 0 && RosGuard.RatioOf(v, m.Max) > t;
                case "po":
                    {
                        v = Val(r, "po", out m); if (!tx || m == null || v < 0) return false; Sc sc = MeterCal.Scale(r.Def, m);
                        if (sc != null) { double w; string s = sc.Text(v).Split(' ')[0]; if (double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out w)) return w > t; }
                        return v * 100.0 / Math.Max(1, m.Max) > t;
                    }
                case "alc": v = Val(r, "alc", out m); return tx && m != null && v >= 0 && v * 100.0 / Math.Max(1, m.Max) > t;
                case "s": case "sdb":
                    {
                        v = Val(r, "sm", out m); if (m == null || v < 0 || tx) return false; double f = Math.Min(1, v / Math.Max(1, m.Max));
                        double sUnits = f <= 0.5 ? f / 0.5 * 9 : 9, db = f <= 0.5 ? 0 : (f - 0.5) / 0.5 * 60;
                        return c.Cond == "s" ? (sUnits >= t && (t < 9 || db >= 0)) : db > t;
                    }
                case "split": { Ctl s = r.Def.Find("split"); return s != null && r.IsOn(s); }
                case "ft8": return PmaxGuard.Ft8On(r);
                case "outband": { long hz = r.GetL(r.G90B ? "fb" : "fa"); return hz > 0 && AmpGuard.BandId(hz) == 0; }
                case "txlong": { long s0; lock (txStart) { if (!txStart.TryGetValue(r, out s0)) return false; } return unchecked(Environment.TickCount - (int)s0) > t * 60000; }
            }
            return false;
        }
    }
}