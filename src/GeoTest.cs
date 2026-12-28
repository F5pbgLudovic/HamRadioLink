using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;

namespace HamRadioLink
{
    // Relevé complet de tous les postes et de tous leurs éléments (HRL_ONLY=geo, HRL_GEO=fichier) : deux relevés identiques prouvent qu'une modification du code n'a déplacé ni changé aucun élément.
    public static class GeoTest
    {
        static string Val(object v)
        {
            if (v == null) return "-"; string s = v as string; if (s != null) return s.Replace("\r", "\\r").Replace("\n", "\\n"); if (v is Delegate) return "(fonction)";
            IEnumerable l = v as IEnumerable; if (l == null) return Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture); StringBuilder b = new StringBuilder("["); foreach (object o in l) b.Append(o is Ctl ? ((Ctl)o).Id : Val(o)).Append('¦'); return b.Append(']').ToString();
        }
        static void Fields(StringBuilder b, object o, string skip) { foreach (FieldInfo f in o.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public)) if (f.Name != skip) b.Append(' ').Append(f.Name).Append('=').Append(Val(f.GetValue(o))); b.Append('\n'); }
        public static void Run(Action<string> info)
        {
            System.Diagnostics.Stopwatch w = System.Diagnostics.Stopwatch.StartNew(); List<RadioDef> l = Radios.All(); long ms = w.ElapsedMilliseconds; StringBuilder b = new StringBuilder(); int n = 0;
            foreach (RadioDef r in l) { b.Append("==== "); Fields(b, r, "C"); foreach (Ctl c in r.C) { b.Append(r.Key).Append(' '); Fields(b, c, ""); n++; } }
            string f = Environment.GetEnvironmentVariable("HRL_GEO"); if (!string.IsNullOrEmpty(f)) File.WriteAllText(f, b.ToString(), Encoding.UTF8); info(l.Count + " postes, " + n + " éléments, liste construite en " + ms + " ms");
        }
    }
}
