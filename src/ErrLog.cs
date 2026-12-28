using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Erreurs rencontrées depuis le démarrage, même celles que le programme rattrape sans rien afficher (2.41) : chacune est notée une fois dans le journal, avec sa raison et l'endroit du programme,
    // puis seulement comptée. Le log de dépannage en donne la liste : de quoi comprendre une panne chez un utilisateur sans la reproduire.
    public static class ErrLog
    {
        class One { public string What, Where; public int N; public DateTime First, Last; }
        static readonly Dictionary<string, One> seen = new Dictionary<string, One>(); [ThreadStatic] static bool inside; static int lost; const int Most = 200;
        static bool started;
        public static void Start() { if (started) return; started = true; AppDomain.CurrentDomain.FirstChanceException += delegate(object s, FirstChanceExceptionEventArgs e) { Note(e.Exception); }; }

        // appelé à l'instant où l'erreur se produit, avant que le programme la traite : rapide, et sans jamais en provoquer une autre
        public static void Note(Exception ex)
        {
            if (inside || ex == null) return; System.Net.Sockets.SocketException sx = ex as System.Net.Sockets.SocketException ?? ex.InnerException as System.Net.Sockets.SocketException; if (sx != null && sx.SocketErrorCode == System.Net.Sockets.SocketError.Interrupted) return; inside = true;      // attente interrompue par le programme lui-même (il ferme sa prise réseau)
            try
            {
                string what = Say(ex), key = Shape(what); DateTime now = DateTime.Now; One o; lock (seen) { if (seen.TryGetValue(key, out o)) { o.N++; o.Last = now; return; } if (seen.Count >= Most) { lost++; return; } o = new One(); seen[key] = o; }
                o.What = what; o.N = 1; o.First = o.Last = now; o.Where = Where(new StackTrace(1, false)); ThreadPool.QueueUserWorkItem(delegate { CatLog.Event("erreur", o.What + "  [" + o.Where + "]"); });      // hors du fil où l'erreur se produit : il peut tenir un verrou
            }
            catch { }
            finally { inside = false; }
        }
        // « IOException : Le port n'existe pas (0x80070002) »
        public static string Say(Exception ex) { string m = (ex.Message ?? "").Replace("\r", " ").Replace("\n", " "); if (m.Length > 300) m = m.Substring(0, 300) + "…"; return ex.GetType().Name + " : " + m + " (0x" + ex.HResult.ToString("X8") + ")"; }
        // deux messages qui ne diffèrent que par un nombre sont la même erreur
        static string Shape(string s) { StringBuilder b = new StringBuilder(s.Length); foreach (char c in s) if (c < '0' || c > '9') b.Append(c); return b.ToString(); }
        // les fonctions du programme en cours, de la plus proche de l'erreur à la plus lointaine
        static string Where(StackTrace st)
        {
            List<string> l = new List<string>(); for (int i = 0; i < st.FrameCount && l.Count < 5; i++)
            {
                MethodBase m = st.GetFrame(i).GetMethod(); Type t = m != null ? m.DeclaringType : null; if (t == null || t == typeof(ErrLog) || (t.DeclaringType == typeof(ErrLog)) || !(t.Namespace ?? "").StartsWith("HamRadioLink", StringComparison.Ordinal)) continue;
                Type o = t; while (o.DeclaringType != null && o.Name.StartsWith("<", StringComparison.Ordinal)) o = o.DeclaringType; Match k = Regex.Match(m.Name, @"^<(\w+)>"); string n = o.Name + "." + (k.Success ? k.Groups[1].Value : m.Name); if (l.Count == 0 || l[l.Count - 1] != n) l.Add(n);
            }
            return l.Count > 0 ? string.Join(" < ", l.ToArray()) : "hors de HamRadioLink";
        }

        public static string Report()
        {
            List<One> l; lock (seen) l = new List<One>(seen.Values); if (l.Count == 0) return "(aucune)"; l.Sort(delegate(One a, One b) { return b.Last.CompareTo(a.Last); });
            StringBuilder s = new StringBuilder(); foreach (One o in l) s.AppendLine(o.Last.ToString("HH:mm:ss") + (o.N > 1 ? "  " + o.N + " fois depuis " + o.First.ToString("HH:mm:ss") : "") + "  " + o.What + "  [" + o.Where + "]");
            if (lost > 0) s.AppendLine("(et " + lost + " autre(s), non détaillée(s))"); return s.ToString().TrimEnd();
        }
        // arrêts inattendus notés par le programme : les dernières lignes du fichier, si elles ont moins d'une semaine
        public static string CrashFile { get { return Path.Combine(Cfg.Dir ?? ".", "crash.log"); } }
        public static string Crashes()
        {
            if (!File.Exists(CrashFile) || File.GetLastWriteTime(CrashFile) < DateTime.Now.AddDays(-7)) return "(aucun)"; string t = File.ReadAllText(CrashFile).Trim(); return t.Length > 8000 ? "…" + t.Substring(t.Length - 8000) : t.Length == 0 ? "(aucun)" : t;
        }
        // erreur que rien n'a rattrapée : gardée en entier dans crash.log, et dans le journal du jour
        public static void Crash(Exception ex)
        {
            try { File.AppendAllText(CrashFile, DateTime.Now + "  HamRadioLink " + MainForm.Version + "\r\n" + ex + "\r\n\r\n"); } catch { }
            try { CatLog.Event("programme", "ERREUR NON RATTRAPÉE : " + ex); CatLog.FlushNow(); } catch { }
        }
        public static void TestClear() { lock (seen) { seen.Clear(); lost = 0; } }
    }

    // Les messages affichés à l'opérateur, et sa réponse, sont écrits dans le journal du jour : on sait ainsi ce qu'il a vu avant d'écrire « ça ne marche pas ».
    // Porte le nom de la fonction de Windows : tous les appels du programme passent ici sans rien y changer.
    public static class MessageBox
    {
        public static Func<string, string, MessageBoxButtons, DialogResult> Fake;      // essais automatiques : répond à la place de l'opérateur, rien ne s'affiche
        public static DialogResult Show(string t) { return Do(null, t, "", MessageBoxButtons.OK, MessageBoxIcon.None, MessageBoxDefaultButton.Button1); }
        public static DialogResult Show(string t, string c) { return Do(null, t, c, MessageBoxButtons.OK, MessageBoxIcon.None, MessageBoxDefaultButton.Button1); }
        public static DialogResult Show(string t, string c, MessageBoxButtons b) { return Do(null, t, c, b, MessageBoxIcon.None, MessageBoxDefaultButton.Button1); }
        public static DialogResult Show(string t, string c, MessageBoxButtons b, MessageBoxIcon i) { return Do(null, t, c, b, i, MessageBoxDefaultButton.Button1); }
        public static DialogResult Show(string t, string c, MessageBoxButtons b, MessageBoxIcon i, MessageBoxDefaultButton d) { return Do(null, t, c, b, i, d); }
        public static DialogResult Show(IWin32Window o, string t) { return Do(o, t, "", MessageBoxButtons.OK, MessageBoxIcon.None, MessageBoxDefaultButton.Button1); }
        public static DialogResult Show(IWin32Window o, string t, string c) { return Do(o, t, c, MessageBoxButtons.OK, MessageBoxIcon.None, MessageBoxDefaultButton.Button1); }
        public static DialogResult Show(IWin32Window o, string t, string c, MessageBoxButtons b) { return Do(o, t, c, b, MessageBoxIcon.None, MessageBoxDefaultButton.Button1); }
        public static DialogResult Show(IWin32Window o, string t, string c, MessageBoxButtons b, MessageBoxIcon i) { return Do(o, t, c, b, i, MessageBoxDefaultButton.Button1); }
        public static DialogResult Show(IWin32Window o, string t, string c, MessageBoxButtons b, MessageBoxIcon i, MessageBoxDefaultButton d) { return Do(o, t, c, b, i, d); }
        static DialogResult Do(IWin32Window o, string t, string c, MessageBoxButtons b, MessageBoxIcon i, MessageBoxDefaultButton d)
        {
            t = t ?? ""; CatLog.Event("message", (string.IsNullOrEmpty(c) ? "" : c + " : ") + (t.Length > 700 ? t.Substring(0, 700) + "…" : t)); DialogResult r; VoiceBoxes.Ask(t, c, b, d); try { r = Fake != null ? Fake(t, c, b) : System.Windows.Forms.MessageBox.Show(o, t, c, b, i, d); } finally { VoiceBoxes.Answered(); }
            if (b != MessageBoxButtons.OK) CatLog.Event("message", "réponse : " + (r == DialogResult.Yes ? "Oui" : r == DialogResult.No ? "Non" : r == DialogResult.OK ? "OK" : r == DialogResult.Cancel ? "Annuler" : r.ToString())); return r;
        }
    }
}
