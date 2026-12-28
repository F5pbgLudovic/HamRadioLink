using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace HamRadioLink.IC7760
{
    // Réglages propres à la fenêtre de l'IC-7760 (ic7760.ini), dans le même dossier de données que ceux de HamRadioLink
    public static class Cfg
    {
        static readonly Dictionary<string, string> d = new Dictionary<string, string>();
        static string path; static readonly HamRadioLink.Saver file = new HamRadioLink.Saver(delegate { return path; }, delegate { return All(true); });
        public static string Dir; static bool loaded;

        public static void Load()
        {
            if (loaded) return; loaded = true; Dir = HamRadioLink.Cfg.Dir; path = Path.Combine(Dir, "ic7760.ini");
            string said; bool lost; string[] l = HamRadioLink.SafeFile.Read(path, '=', out said, out lost); file.Off = lost; if (said != null) { HamRadioLink.CatLog.Event("ic7760", said); HamRadioLink.Cfg.Trouble = said; }
            lock (d) foreach (string line in l) { int i = line.IndexOf('='); if (i > 0) d[line.Substring(0, i).Trim()] = line.Substring(i + 1); }
        }
        public static void Save() { file.Save(); }      // regroupé, écrit hors du fil de l'affichage
        public static void Flush() { file.Flush(); }
        public static void Hold() { file.Off = true; }      // fichier remplacé par un import : les réglages en mémoire ne le recouvrent plus
        static string All(bool every) { StringBuilder sb = new StringBuilder(); lock (d) { List<string> k = new List<string>(d.Keys); k.Sort(); foreach (string s in k) if (every || Kind(s) == 0) sb.AppendLine(s + "=" + d[s]); } return sb.ToString(); }
        // nature d'une clé : 0 = application, 1 = réglages affichés du poste (radio.), 2 = menu interne du poste (menu.), 3 = mémoires de fréquences du poste (memch.)
        public static int Kind(string k) { return k.StartsWith("radio.") ? 1 : k.StartsWith("menu.") ? 2 : k.StartsWith("memch.") ? 3 : 0; }
        // texte de configuration du logiciel (les réglages du poste sont relevés à part, en direct)
        public static string Dump() { return All(false); }
        // import partiel : sel[0] = application, [1] = réglages affichés du poste, [2] = menu interne, [3] = mémoires de fréquences
        public static int ImportParts(string text, bool[] sel)
        {
            Dictionary<string, string> n = Parse(text); int c = 0; bool[] has = new bool[4];
            lock (d)
            {
                foreach (string s in new List<string>(d.Keys)) if (sel[Kind(s)]) d.Remove(s);
                foreach (KeyValuePair<string, string> kv in n) { int k = Kind(kv.Key); if (!sel[k]) continue; d[kv.Key] = kv.Value; c++; has[k] = true; }
                if (has[1]) d["radio.pending"] = "1"; if (has[2]) d["menu.pending"] = "1"; if (has[3]) d["memch.pending"] = "1";
            }
            Save(); return c;
        }
        public static Dictionary<string, string> Parse(string text)
        {
            Dictionary<string, string> n = new Dictionary<string, string>();
            foreach (string raw in text.Replace("\r", "").Split('\n')) { string line = raw.Trim(); if (line.Length == 0 || line.StartsWith("#") || line.StartsWith(";")) continue; int i = line.IndexOf('='); if (i > 0) n[line.Substring(0, i).Trim()] = line.Substring(i + 1); }
            return n;
        }
        public static Dictionary<string, string> WithPrefix(string p) { Dictionary<string, string> r = new Dictionary<string, string>(); lock (d) foreach (KeyValuePair<string, string> kv in d) if (kv.Key.StartsWith(p)) r[kv.Key] = kv.Value; return r; }
        public static void RemovePrefix(string p) { lock (d) foreach (string s in new List<string>(d.Keys)) if (s.StartsWith(p)) d.Remove(s); Save(); }
        // remplace toute la configuration par le texte donné ; si des réglages du poste y figurent, ils seront renvoyés au poste à la connexion
        public static int Import(string text)
        {
            Dictionary<string, string> n = Parse(text);
            if (n.Count == 0) return 0;
            lock (d) { d.Clear(); bool radio = false; foreach (KeyValuePair<string, string> kv in n) { d[kv.Key] = kv.Value; if (kv.Key.StartsWith("radio.")) radio = true; } if (radio) d["radio.pending"] = "1"; }
            Save(); return n.Count;
        }
        public static string Get(string k, string def) { string v; lock (d) return d.TryGetValue(k, out v) ? v : def; }
        public static void Set(string k, string v) { lock (d) d[k] = v; }
        public static int GetInt(string k, int def) { int v; return int.TryParse(Get(k, ""), out v) ? v : def; }
        public static void SetInt(string k, int v) { Set(k, v.ToString()); }
        public static double GetDbl(string k, double def) { double v; return double.TryParse(Get(k, ""), NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : def; }
        public static void SetDbl(string k, double v) { Set(k, v.ToString(CultureInfo.InvariantCulture)); }
        public static bool GetBool(string k, bool def) { return GetInt(k, def ? 1 : 0) != 0; }
        public static void SetBool(string k, bool v) { SetInt(k, v ? 1 : 0); }
    }
}
