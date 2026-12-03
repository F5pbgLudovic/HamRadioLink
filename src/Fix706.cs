using System;

namespace HamRadioLink
{
    // IC-706 et IC-706MKII : le tableau CI-V du manuel (p. 39 et 41) se limite à 05, 06, 07, 08, 09, 0A, 0B, 0E 00 / 01, 0F 00 / 01 et 10 xx ; Hamlib confirme (ni fonctions, ni niveaux, ni DCD) :
    // les commandes 11, 15, 16 (vox, comp, bk-in, att, préampli, nb, tone, tsql), 0F 10 / 11 / 12 (duplex) et la lecture S-mètre / squelch n'existent que sur l'IC-706MKIIG (manuel p. 46).
    public static partial class Radios
    {
        static void Ic706Fix(RadioDef r)
        {
            if (r.Key != "ic706" && r.Key != "ic706mkii") return;
            string[] gone = { "vox", "comp", "bk", "att", "pre", "nb", "rptr", "tsql", "tone", "dup", "sm", "l_busy" };
            r.C.RemoveAll(c => Array.IndexOf(gone, c.Id) >= 0 || (c.Id.StartsWith("t_") && Array.IndexOf(gone, c.Id.Substring(2)) >= 0));
            for (int i = r.C.Count - 1; i >= 0; i--)
            {
                Ctl f = r.C[i]; if (f.K != Kind.Frame) continue;
                bool used = false;
                foreach (Ctl o in r.C)
                {
                    if (o == f || o.K == Kind.Frame) continue;
                    int cx = o.X + o.W / 2, cy = o.Y + o.H / 2;
                    if (cx >= f.X && cx < f.X + f.W && cy >= f.Y && cy < f.Y + f.H) { used = true; break; }
                }
                if (!used) r.C.RemoveAt(i);
            }
            r.Notes.Add(r.Name + " : commandes 11, 15, 16 et duplex 0F 10-12 retirées (absentes du tableau CI-V du manuel p. 39 / 41 ; présentes seulement sur l'IC-706MKIIG).");
        }
    }
}
