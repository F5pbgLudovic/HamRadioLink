using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;

namespace HamRadioLink
{
    // Fichiers de réglages à l'abri d'une coupure de courant, d'un programme arrêté au mauvais moment ou d'un fichier occupé (antivirus, sauvegarde, synchronisation) :
    // le nouveau contenu est écrit en entier à côté (.tmp), puis il prend d'un seul coup la place de l'ancien, gardé en copie de secours (.bak).
    public static class SafeFile
    {
        // toutes les lignes du fichier ; null = il est là, mais illisible après une seconde d'essais
        public static string[] Lines(string path)
        {
            for (int n = 0; ; n++)
            {
                try
                {
                    List<string> l = new List<string>(); string s;
                    using (FileStream f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) using (StreamReader r = new StreamReader(f, Encoding.UTF8)) while ((s = r.ReadLine()) != null) l.Add(s);
                    return l.ToArray();
                }
                catch (Exception) { if (n >= 9) return null; Thread.Sleep(100); }
            }
        }
        // une coupure de courant laisse un fichier vide, ou rempli d'octets nuls
        static bool Good(string[] l, char mark)
        {
            bool ok = false; if (l != null) foreach (string s in l) { if (s.IndexOf('\0') >= 0) return false; if (s.IndexOf(mark) > 0 || s.StartsWith("#")) ok = true; }
            return ok;
        }
        // Lit un fichier dont chaque ligne utile contient « mark » (ou commence par #). Vide, abîmé ou illisible : la copie de secours est reprise et « said » le dit.
        // lost = vrai : il existe mais n'a pas pu être lu, et il n'y a pas de copie : rien ne doit être écrit par-dessus.
        public static string[] Read(string path, char mark, out string said, out bool lost)
        {
            said = null; lost = false; string name = Path.GetFileName(path), tmp = path + ".tmp", bak = path + ".bak"; string[] l, b;
            if (!File.Exists(path))
            {   // absent : premier démarrage, ou effacé exprès pour repartir de zéro ; un .tmp complet = remplacement coupé en route
                b = File.Exists(tmp) ? Lines(tmp) : null; return Good(b, mark) ? b : new string[0];
            }
            l = Lines(path); if (Good(l, mark)) return l; b = File.Exists(bak) ? Lines(bak) : null; bool busy = l == null, spare = Good(b, mark);
            if (!busy && !spare && Array.TrueForAll(l, delegate(string s) { return s.Trim().Length == 0; })) return new string[0];
            string when = ""; try { when = " du " + File.GetLastWriteTime(bak).ToString("dd/MM/yyyy à HH:mm"); } catch (Exception) { }
            if (!busy) try { File.Copy(path, path + ".abime", true); } catch (Exception) { }
            if (spare) { said = name + (busy ? " était occupé par un autre programme" : " était abîmé") + " : la copie de secours" + when + " a été reprise."; return b; }
            if (busy) { lost = true; said = name + " est occupé par un autre programme et illisible : réglages d'origine pour cette fois, et rien ne sera enregistré. Fermez HamRadioLink, puis relancez-le."; return new string[0]; }
            said = name + " était abîmé et il n'y a pas de copie de secours : ce qui restait lisible a été repris. Le fichier abîmé est gardé sous le nom " + name + ".abime."; return Array.FindAll(l, delegate(string s) { return s.IndexOf('\0') < 0 && s.IndexOf(mark) > 0; });
        }
        // vrai = le contenu est sur le disque ; bak = garder la version d'avant
        public static bool Write(string path, string text, Encoding enc, bool bak)
        {
            string tmp = path + ".tmp", old = path + ".bak", why = "";
            for (int n = 0; n < 5; n++)
            {
                if (n > 0) Thread.Sleep(60 * n);
                try
                {
                    byte[] head = enc.GetPreamble(), b = enc.GetBytes(text);
                    using (FileStream f = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None)) { f.Write(head, 0, head.Length); f.Write(b, 0, b.Length); f.Flush(true); }      // Flush(true) : sur le disque, pas seulement dans la mémoire de Windows
                    if (!File.Exists(path)) File.Move(tmp, path);
                    else if (n < 3) File.Replace(tmp, path, bak ? old : null, true);
                    else { if (bak) File.Copy(path, old, true); File.Delete(path); File.Move(tmp, path); }      // disque qui ne connaît pas le remplacement (clé USB, réseau) ; coupé au milieu, le .tmp complet est repris par Read
                    return true;
                }
                catch (Exception ex) { why = ex.Message; }
            }
            try { File.WriteAllText(path, text, enc); return true; } catch (Exception ex) { why = ex.Message; }
            CatLog.Event("programme", Path.GetFileName(path) + " non enregistré : " + why); return false;
        }
        public static bool CanWrite(string dir)
        {
            for (int n = 0; n < 4; n++)
            {
                if (n > 0) Thread.Sleep(100);
                try { Directory.CreateDirectory(dir); string t = Path.Combine(dir, "w" + System.Diagnostics.Process.GetCurrentProcess().Id + ".tmp"); File.WriteAllText(t, "x"); try { File.Delete(t); } catch (Exception) { } return true; } catch (Exception) { }
            }
            return false;
        }
    }

    // Enregistrement regroupé : une rafale de Save() (réglage en glissant, plusieurs options à la suite) donne UNE écriture, 0,4 s après la dernière ; un échec est retenté 3 s plus tard.
    // Flush() écrit tout de suite (fermeture, sauvegarde des données, lecture du fichier) et attend une écriture déjà commencée.
    public class Saver
    {
        readonly Func<string> path, text; int dirty; string last; Timer tm; bool hook; readonly object lk = new object(), wr = new object();
        public volatile bool Off;      // plus aucune écriture : fichier illisible au démarrage, ou remplacé par un import
        public Saver(Func<string> path, Func<string> text) { this.path = path; this.text = text; }
        void Arm(int ms) { if (tm == null) tm = new Timer(delegate { Flush(); }, null, ms, Timeout.Infinite); else tm.Change(ms, Timeout.Infinite); }
        public void Save()
        {
            Interlocked.Exchange(ref dirty, 1);
            lock (lk) { if (!hook) { hook = true; AppDomain.CurrentDomain.ProcessExit += delegate { Flush(); }; } Arm(400); }
        }
        public void Flush()
        {
            lock (wr)
            {
                string p = path(); if (Interlocked.Exchange(ref dirty, 0) == 0 || Off || p == null) return;
                string t = text(); if (t == last && File.Exists(p)) return;      // rien de changé : la copie de secours reste la version d'avant
                if (SafeFile.Write(p, t, Encoding.UTF8, true)) { last = t; return; }
                Interlocked.Exchange(ref dirty, 1); lock (lk) Arm(3000);
            }
        }
        public void Moved() { lock (wr) last = null; }      // autre dossier de données
    }
}
