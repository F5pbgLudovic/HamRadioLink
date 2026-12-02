using System;
using System.Collections.Generic;

namespace HamRadioLink
{
    // Retouches de la face avant des Kenwood / Elecraft après contrôle VISUEL (2e vague, groupe kw5) : les rangées de touches qui n'ont pas de titre sont étiquetées
    // (RX / TX du VFO, BK-IN, DATA VOX, MODE B), un élément resté minuscule (MODE B du TS-890S) est masqué.
    public static partial class Radios
    {
        // préfixe ajouté à chaque étiquette d'un choix présenté en rangée de touches (« A=0,B=1 » -> « RX A=0,RX B=1 ») ; sans effet si déjà fait
        static void K5Prefix(RadioDef r, string id, string prefix) { K5Prefix(r, id, prefix, false); }
        static void K5Prefix(RadioDef r, string id, string prefix, bool firstOnly)
        {
            Ctl c = r.Find(id); if (c == null || c.Items == null || c.Items.Length == 0) return;
            string[] p = c.Items.Split(','); for (int i = 0; i < (firstOnly ? 1 : p.Length); i++) { if (p[i].StartsWith(prefix)) continue; p[i] = prefix + p[i]; }
            c.Items = string.Join(",", p); c.Row = true;
        }
        static void KwFace5Fix(RadioDef r, string key)
        {
            switch (key)
            {
                case "ts2000": case "tsb2000": case "ts870": case "ts570":
                    K5Prefix(r, "fr", "RX "); K5Prefix(r, "ft", "TX "); break;
                case "ts990":
                    K5Prefix(r, "bi", "BK-IN "); K5Prefix(r, "dvox", "DV ", true); break;
                case "ts890":
                    { Ctl m = r.Find("md1"); if (m != null) { m.Hidden = true; m.Hint = (m.Hint ?? "") + " [masqué sur la face : mode du VFO B, à réafficher en vue config si besoin]"; } break; }
                case "k3": case "kx3": case "kx2": case "k4":
                    K5Prefix(r, "md1", "B "); break;
            }
        }
    }
}
