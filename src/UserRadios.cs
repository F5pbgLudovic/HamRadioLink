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
        static List<string[]> cache; static bool unread;      // unread : la liste est là mais n'a pas pu être lue ; elle n'est alors ni gardée en mémoire, ni réécrite
        static string F { get { return Path.Combine(Cfg.Dir ?? ".", "userradios.ini"); } }

        public static List<string[]> List()
        {
            if (cache != null) return cache;
            List<string[]> l = new List<string[]>();
            string[] a = File.Exists(F) ? SafeFile.Lines(F) : new string[0]; unread = a == null; if (unread) return l;
            foreach (string s in a) { string[] p = s.Split('\t'); if (p.Length >= 3 && p[0].StartsWith("u-") && p[1].Length > 0) l.Add(p); }
            cache = l; return l;
        }
        public static bool Any { get { return List().Count > 0; } }
        static void Save()
        {
            try
            {
                List<string> o = new List<string>(); foreach (string[] p in List()) o.Add(p[0] + "\t" + p[1] + "\t" + p[2] + (p.Length > 3 && p[3] == "P" ? "\tP" : "")); if (unread) { CatLog.Event("programme", "liste des postes créés illisible : elle n'est pas réécrite"); return; }
                if (o.Count == 0) { if (File.Exists(F)) File.Delete(F); } else SafeFile.Write(F, string.Join("\r\n", o.ToArray()) + "\r\n", Encoding.UTF8, false);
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
        // 2.05 : poste en vue smartphone (portrait) : le téléphone reçoit seulement l'écran étroit, dans la longueur
        public static void SetPortrait(string key, bool on)
        {
            string[] p = Find(key); if (p == null) return; int i = List().IndexOf(p);
            List()[i] = new string[] { p[0], p[1], p[2], on ? "P" : "" }; Save(); cache = null;
        }
        // Supprime la copie : entrée, fichiers du poste et tous ses réglages
        public static void Remove(string key)
        {
            List().RemoveAll(delegate(string[] p) { return p[0] == key; }); Save();
            try { if (Cfg.Dir != null) { foreach (string f in Directory.GetFiles(Cfg.Dir, key + ".*.ini")) File.Delete(f); foreach (string f in RigMenu.Files(key)) File.Delete(f); } } catch { }
            foreach (KeyValuePair<string, string> kv in CfgOf(key)) Cfg.Remove(kv.Key);
            foreach (string k in new string[] { "srv.radio", "srv2.radio" }) if (Cfg.Get(k, "") == key) Cfg.Set(k, "");      // serveurs de commande liés à ce poste
            List<string> pin = new List<string>(Cfg.Get("pins", "").Split(',')); if (pin.Remove(key)) Cfg.Set("pins", string.Join(",", pin.ToArray()));
            Cfg.Save();
        }
        // ce qu'un nouveau poste ne reprend pas de l'original : connexion au lancement (les deux se disputeraient le port), écoute sur le PC, volume et puissance en attente d'être rendus au poste
        public static void Apart(string key)
        {
            foreach (KeyValuePair<string, string> kv in CfgOf(key)) if (Cfg.IsLive(kv.Key)) Cfg.Remove(kv.Key);
            if (Cfg.GetBool("auto." + key, false)) Cfg.SetBool("auto." + key, false); if (Cfg.GetBool("rx." + key + ".on", false)) Cfg.SetBool("rx." + key + ".on", false);
        }

        // Poste copié : une instance neuve de l'original (déjà complétée par Harmonize avec la clé d'origine), puis renommée
        public static RadioDef Make(string key)
        {
            string[] p = Find(key); if (p == null) return null;
            RadioDef b = Radios.ByKey(p[1]); if (b == null) return null;
            b.BaseName = b.Name; b.Key = key; b.Name = p[2]; b.BaseKey = p[1]; if (p.Length > 3 && p[3] == "P") b.Portrait = true; return b;
        }
        public static List<RadioDef> Build()
        {
            List<RadioDef> l = new List<RadioDef>(); foreach (string[] p in List().ToArray()) { RadioDef r = Make(p[0]); if (r != null) l.Add(r); } return l;
        }

        // Réglages dont un segment du nom (séparé par des points) est la clé : « cal.ft2000.xx », « ft2000.vol »…
        // Vue « smartphone » (portrait) à partir d'une face paysage : un écran étroit (9 x 16) centré dans la fenêtre ; les éléments gardent leurs proportions et leur texte horizontal, la taille est réduite au strict nécessaire et les éléments sont rangés en rangées successives (ordre de lecture d'origine). La personne réorganise ensuite à la main.
        public const int PhoneW = 480;
        public static void Portrait(RadioDef d)
        {
            int ah = 980 - HW.HeaderH - 16, left = (1860 - PhoneW) / 2, gap = 3;
            List<Ctl> l = new List<Ctl>();
            List<Ctl> fr = new List<Ctl>(); foreach (Ctl c in d.C) { if (c.Removed || c.TailOf != null || c.Hidden) continue; if (c.K == Kind.Frame) { fr.Add(c); continue; } l.Add(c); }
            foreach (Ctl c in fr) { if (c.Custom) d.RemoveCtl(c); else c.Removed = true; }   // les cadres de zone du paysage n'ont plus de sens dans l'écran étroit
            if (l.Count == 0) return;
            l.Sort(delegate(Ctl p, Ctl q) { int a1 = (p.Y + p.H / 2) / 30, a2 = (q.Y + q.H / 2) / 30; return a1 != a2 ? a1.CompareTo(a2) : p.X.CompareTo(q.X); });
            double lo = 0.05, hi = 1.0; int[][] best = null;
            for (int it = 0; it < 14; it++)
            {
                double s = (lo + hi) / 2; int[][] pos = Pack(l, s, PhoneW, ah, gap);
                if (pos != null) { best = pos; lo = s; } else hi = s;
            }
            if (best == null) best = Pack(l, lo, PhoneW, int.MaxValue, gap);   // très dense : au minimum, tout est posé (la suite se règle à la main)
            for (int i = 0; i < l.Count; i++) { Ctl c = l[i]; c.X = left + best[i][0]; c.Y = HW.HeaderH + 8 + best[i][1]; c.W = best[i][2]; c.H = best[i][3]; c.Rot = 0; }
        }
        // rangées successives dans une largeur donnée ; null si la hauteur dépasse
        static int[][] Pack(List<Ctl> l, double s, int tw, int th, int gap)
        {
            int[][] r = new int[l.Count][]; int x = 0, y = 0, rh = 0;
            for (int i = 0; i < l.Count; i++)
            {
                Ctl c = l[i]; double k = s; if (c.W * k > tw) k = tw / (double)c.W;
                int w = Math.Max(20, (int)Math.Round(c.W * k)), h = Math.Max(14, (int)Math.Round(c.H * k)); if (w > tw) w = tw;
                if (x > 0 && x + w > tw) { y += rh + gap; x = 0; rh = 0; }
                r[i] = new int[] { x, y, w, h }; x += w + gap; rh = Math.Max(rh, h);
            }
            return y + rh <= th ? r : null;
        }        public static string Rename(string name, string from, string to)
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
            string[] ma = RigMenu.Files(from), mb = RigMenu.Files(to); for (int i = 0; i < ma.Length; i++) try { if (File.Exists(ma[i])) File.Copy(ma[i], mb[i], true); else if (File.Exists(mb[i])) File.Delete(mb[i]); } catch { }   // valeurs relevées du menu du poste
            foreach (KeyValuePair<string, string> kv in CfgOf(from)) Cfg.Set(Rename(kv.Key, from, to), kv.Value);
            Apart(to); Cfg.Save();
        }
    }
}
