using System;
using System.Collections.Generic;
using System.Text;

namespace HamRadioLink
{
    public static partial class Radios
    {
        // Dispatcher des faces avant « ia3 » (2026-12-02) : appelé à la fin de Icom(IM m), après IcPack, avant le Fin().
        // Chaque poste a sa méthode dans IFace_ia3.cs : elle range les éléments de la colonne de droite par cadres (ids existants conservés).
        static void IFace3(RadioDef r, IM m)
        {
            if (m.Key != "ic7850" && m.Key != "ic7851") Ia4Add(r, m.Key);   // 3e vague (IFace_ia4.cs) : DATA, antenne 12, réglages propres aux anciens postes
            switch (m.Key)
            {
                case "ic7200": Ia7200(r); break;
                case "ic7600": Ia7600(r); break;
                case "ic7700": Ia7700(r); break;
                case "ic7800": Ia7800(r); break;
                case "ic9100": Ia9100(r); break;
                case "ic7400": Ia7400(r); break;
                case "ic746pro": Ia746pro(r); break;
                case "ic746": Ia746(r); break;
                case "ic756pro": case "ic756proii": case "ic756proiii": Ia756pro(r); break;
                case "ic756": Ia756(r); break;
                case "ic706": case "ic706mkii": case "ic706mkiig": Ia706(r); break;
                case "ic703": Ia703(r); break;
                case "ic718": Ia718(r); break;
            }
            // cadres vides (poste sans niveaux 14 xx par exemple) : retirés
            foreach (Ctl f in r.C.FindAll(delegate(Ctl q) { return q.K == Kind.Frame && (q.Id == "f_rx" || q.Id == "f_pwr"); }))
            {
                Ctl fr = f; bool any = false; foreach (Ctl c in r.C) if (c.K != Kind.Frame && !c.Hidden && c.X >= fr.X && c.X + c.W <= fr.X + fr.W && c.Y >= fr.Y && c.Y + c.H <= fr.Y + fr.H) any = true;
                if (!any) r.C.Remove(fr);
            }
        }
    }
}
