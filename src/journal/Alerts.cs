using System;
using System.Collections.Generic;

namespace HamRadioLink.Journal
{
    // Ce qui ne va pas et que l'opérateur doit savoir : contact reçu mais pas encore enregistré, sauvegarde en échec, envoi automatique arrêté.
    // En rouge dans la barre du bas du journal (détail au clic), et une ligne dans le log de dépannage.
    public static class Alerts
    {
        static readonly object gate = new object(); static readonly List<string[]> list = new List<string[]>();
        public static event Action Changed;      // peut venir de n'importe quel fil
        public static void Set(string key, string text)
        {
            lock (gate)
            {
                string[] a = list.Find(x => x[0] == key); if (a != null && a[1] == text) return;
                if (a != null) a[1] = text; else list.Add(new[] { key, text });
            }
            HamRadioLink.CatLog.Event("journal", text); Fire();
        }
        public static void Clear(string key) { int n; lock (gate) n = list.RemoveAll(x => x[0] == key); if (n > 0) Fire(); }
        // Le texte court à afficher ("" : tout va bien) et le détail
        public static string First { get { lock (gate) return list.Count == 0 ? "" : list[0][1]; } }
        public static string All { get { lock (gate) { List<string> l = new List<string>(); foreach (string[] a in list) l.Add("• " + a[1]); return string.Join("\r\n\r\n", l.ToArray()); } } }
        static void Fire() { Action a = Changed; if (a != null) try { a(); } catch { } }
    }
}
