using System;
using System.Collections.Generic;

namespace HamRadioLink.Journal
{
    // Annuler / Refaire (comme Ctrl+Z / Ctrl+Y) pour les contacts : ajout, modification, suppression, changement de bande, modification en bloc.
    // Chaque opération garde l'état complet des lignes concernées avant et après (null = la ligne n'existe pas).
    public static class LogUndo
    {
        class Entry { public string Name; public LogRef Ref; public PeerLog Log; public Dictionary<int, Qso> Before, After; }      // Ref : journal concerné ; l'annulation se fait là, même si un autre journal est affiché
        static readonly List<Entry> undo = new List<Entry>(), redo = new List<Entry>();
        public static event Action Changed;

        public static Dictionary<int, Qso> Snap(PeerLog log, IEnumerable<int> ids)
        {
            log.Db.Retry(); Dictionary<int, Qso> d = new Dictionary<int, Qso>(); List<int> all = new List<int>(ids); foreach (int i in all) d[i] = null;
            for (int i = 0; i < all.Count; i += 500)
            {
                List<string> l = new List<string>(); for (int j = i; j < Math.Min(i + 500, all.Count); j++) l.Add(all[j].ToString());
                foreach (Qso q in log.Fetch("COL_PRIMARY_KEY IN (" + string.Join(",", l.ToArray()) + ")", "COL_PRIMARY_KEY", 0, 500)) d[q.Id] = q;
            }
            return d;
        }
        // à appeler une fois l'opération faite : before = état pris avant, ids = lignes touchées ; where = journal concerné (rien : celui qui est affiché)
        public static void Record(string name, PeerLog log, Dictionary<int, Qso> before, IEnumerable<int> ids, LogRef where = null)
        {
            try { Record(name, log, before, Snap(log, ids), where); } catch { }
        }
        public static void Record(string name, PeerLog log, Dictionary<int, Qso> before, Dictionary<int, Qso> after, LogRef where)
        {
            undo.Add(new Entry { Name = name, Ref = where ?? App.CurrentLog, Log = log, Before = before, After = after }); if (undo.Count > 50) undo.RemoveAt(0); redo.Clear(); Fire();
        }
        // Journal supprimé, retiré ou restauré : ses opérations ne peuvent plus être annulées
        public static void Forget(LogRef r) { int n = undo.RemoveAll(e => e.Ref == r) + redo.RemoveAll(e => e.Ref == r); if (n > 0) Fire(); }
        // Journal de la prochaine opération à défaire / refaire
        public static LogRef NextLog(bool back) { List<Entry> l = back ? undo : redo; return l.Count > 0 ? l[l.Count - 1].Ref : null; }
        public static bool CanUndo { get { return undo.Count > 0; } }
        public static bool CanRedo { get { return redo.Count > 0; } }
        public static string UndoName { get { return undo.Count > 0 ? undo[undo.Count - 1].Name : null; } }
        public static string RedoName { get { return redo.Count > 0 ? redo[redo.Count - 1].Name : null; } }

        // renvoie le nom de l'opération défaite / refaite (null s'il n'y en a pas)
        public static string Undo() { return Step(undo, redo, true); }
        public static string Redo() { return Step(redo, undo, false); }
        static string Step(List<Entry> from, List<Entry> to, bool back)
        {
            if (from.Count == 0) return null; Entry e = from[from.Count - 1];
            PeerLog lg = e.Ref != null && e.Ref == App.CurrentLog && App.Log != null ? App.Log : e.Log;
            Apply(lg, back ? e.After : e.Before, back ? e.Before : e.After); from.RemoveAt(from.Count - 1); to.Add(e); Fire(); return e.Name;
        }
        // now = état laissé par l'opération, state = état à remettre. Seules les colonnes changées par l'opération sont réécrites :
        // un contact marqué « envoyé » entre-temps reste marqué.
        static void Apply(PeerLog log, Dictionary<int, Qso> now, Dictionary<int, Qso> state)
        {
            List<int> del = new List<int>();
            foreach (KeyValuePair<int, Qso> kv in state)
            {
                if (kv.Value == null) { del.Add(kv.Key); continue; }
                if (log.Get(kv.Key) == null) { log.Restore(kv.Value); continue; }
                Qso was; if (!now.TryGetValue(kv.Key, out was) || was == null) { log.Update(kv.Key, kv.Value); continue; }
                Qso ch = new Qso(); foreach (KeyValuePair<string, string> c in kv.Value) if (was.Get(c.Key) != c.Value) ch[c.Key] = c.Value;
                log.Update(kv.Key, ch);
            }
            if (del.Count > 0) log.Delete(del);
        }
        static void Fire() { Action a = Changed; if (a != null) a(); }
    }
}
