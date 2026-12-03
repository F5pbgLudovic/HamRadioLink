using System;

namespace HamRadioLink
{
    // Kenwood TS-790 : XT retiré (le poste n'a pas de XIT) et libellé ALT, d'après le manuel de commandes du TS-790A/E.
    public static partial class Radios
    {
        static void Ts10Fix(RadioDef r)
        {
            string k = r.Key;
            if (k == "ts790")
            {
                KfDel(r, "xit");
                Ctl a = r.Find("alt"); if (a != null) { a.DLabel = a.Label = "ALT"; }
                r.Notes.Add("TS-790 : XT retiré (le poste n'a pas de XIT), ALT : d'après le manuel de commandes TS-790A/E.");
                return;
            }
        }
    }
}
