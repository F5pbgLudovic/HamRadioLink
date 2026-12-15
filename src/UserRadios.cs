using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace HamRadioLink
{
    // Postes créés par l'utilisateur en COPIANT un poste existant (2.04) : data\userradios.ini, une ligne par poste : clé <TAB> poste d'origine <TAB> nom.
    // Le nouveau poste reprend tout de l'original : face avant (celle du code), commandes CAT, disposition, commandes ajoutées, et tous les réglages annexes
    // (tout réglage de settings.ini dont un segment du nom est la clé du poste : étalonnages, verrous, ampli, cartes son, port, etc.).
    // Les clés des copies commencent par « u- » : elles ne peuvent pas entrer en conflit avec un poste officiel.
    public static class UserRadios
    {
        static readonly string[] kinds = { "layout", "cat", "custom" };
        static List<string[]> cache;
        static string F { get { return Path.Combine(Cfg.Dir ?? ".", "userradios.ini"); } }

        public static List<string[]> List()
        {
            if (cache != null) return cache;
            List<string[]> l = new List<string[]>();
            try { if (File.Exists(F)) foreach (string s in File.ReadAllLines(F, Encoding.UTF8)) { string[] p = s.Split('\t'); if (p.Length >= 3 && p[0].StartsWith("u-") && p[1].Length > 0) l.Add(p); } } catch { }
            cache = l; return l;
        }
        public static bool Any { get { return List().Count > 0; } }
        static void Save()
        {
            try
            {
                List<string> o = new List<string>(); foreach (string[] p in List()) o.Add(p[0] + "\t" + p[1] + "\t" + p[2]);
                if (o.Count == 0) { if (File.Exists(F)) File.Delete(F); } else File.WriteAllLines(F, o.ToArray(), Encoding.UTF8);
            }
            catch { }
        }
        public static string[] Find(string key) { foreach (string[] p in List()) if (p[0] == key) return p; return null; }
        public static string CleanName(string n) { n = (n ?? "").Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ').Trim(); return n.Length > 60 ? n.Substring(0, 60).Trim() : n; }

        // Clé unique dérivée du nom : « u- » + lettres et chiffres (24 au plus), suivie d'un numéro si elle existe déjà
        public static string NewKey(string name)
        {
            StringBuilder sb = new StringBuilder(); foreach (char c in name.ToLowerInvariant()) if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9')) sb.Append(c);
            string b = "u-" + (sb.Length > 0 ? sb.ToString(0, Math.Min(24, sb.Length)) : "poste"), k = b; int i = 2;
            while (Find(k) != null) k = b + (i++);
            return k;
        }
        public static void Add(string key, string baseKey, string name)
        {
            List<string[]> l = List(); l.RemoveAll(delegate(string[] p) { return p[0] == key; }); l.Add(new string[] { key, baseKey, CleanName(name) }); Save();
        }
        // Supprime la copie : entrée, fichiers du poste et tous ses réglages
        public static void Remove(string key)
        {
            List().RemoveAll(delegate(string[] p) { return p[0] == key; }); Save();
            try { if (Cfg.Dir != null) foreach (string f in Directory.GetFiles(Cfg.Dir, key + ".*.ini")) File.Delete(f); } catch { }
            foreach (KeyValuePair<string, string> kv in CfgOf(key)) Cfg.Remove(kv.Key);
            Cfg.Save();
        }

        // Poste copié : une instance neuve de l'original (déjà complétée par Harmonize avec la clé d'origine), puis renommée
        public static RadioDef Make(string key)
        {
            string[] p = Find(key); if (p == null) return null;
            RadioDef b = Radios.ByKey(p[1]); if (b == null) return null;
            b.Key = key; b.Name = p[2]; b.BaseKey = p[1]; return b;
        }
        public static List<RadioDef> Build()
        {
            List<RadioDef> l = new List<RadioDef>(); foreach (string[] p in List().ToArray()) { RadioDef r = Make(p[0]); if (r != null) l.Add(r); } return l;
        }

        // Réglages dont un segment du nom (séparé par des points) est la clé : « cal.ft2000.xx », « ft2000.vol »…
        public static string Rename(string name, string from, string to)
        {
            string[] s = name.Split('.'); bool hit = false; for (int i = 0; i < s.Length; i++) if (s[i] == from) { s[i] = to; hit = true; }
            return hit ? string.Join(".", s) : null;
        }
        public static List<KeyValuePair<string, string>> CfgOf(string key)
        {
            List<KeyValuePair<string, string>> l = new List<KeyValuePair<string, string>>();
            foreach (string line in Cfg.Dump().Replace("\r\n", "\n").Split('\n')) { int i = line.IndexOf('='); if (i <= 0) continue; string k = line.Substring(0, i).Trim(); if (Rename(k, key, key) != null) l.Add(new KeyValuePair<string, string>(k, line.Substring(i + 1))); }
            return l;
        }
        // Copie complète d'un poste vers un autre (fichiers + réglages) ; l'état courant du poste d'origine doit avoir été enregistré avant
        public static void CopyAll(string from, string to)
        {
            foreach (string kind in kinds)
            {
                string a = Path.Combine(Cfg.Dir, from + "." + kind + ".ini"), b = Path.Combine(Cfg.Dir, to + "." + kind + ".ini");
                try { if (File.Exists(a)) File.Copy(a, b, true); else if (File.Exists(b)) File.Delete(b); } catch { }
            }
            foreach (KeyValuePair<string, string> kv in CfgOf(from)) Cfg.Set(Rename(kv.Key, from, to), kv.Value);
            Cfg.Save();
        }
    }
}
