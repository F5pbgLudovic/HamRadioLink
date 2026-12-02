using System;
using System.Collections.Generic;

namespace HamRadioLink
{
    public static partial class Radios
    {
        // Face avant propre à un poste Yaesu récent (famille YaesuFam) : appelée APRÈS Extras et AVANT Fin() ; la méthode du poste repositionne tous les
        // éléments comme sur le vrai poste, ajoute cadres et touches manquantes (commandes valides du catalogue cs du poste). Une méthode par poste, dans un
        // fichier YFace_<groupe>.cs : static void YFace_ft891(RadioDef r, CatalogSim cs) { ... } puis une ligne « case » ci-dessous.
        static void YFaceOwn(RadioDef r, string key, CatalogSim cs)
        {
            switch (key)
            {
                case "ft891": YFace_ft891(r, cs); break;
                case "ft991a": YFace_ft991a(r, cs); break;
                case "ft710": YFace_ft710(r, cs); break;
                case "ft950": YFace_ft950(r, cs); break;
                case "ft450": YFace_ft450(r, cs); break;
                case "ftdx101": YFace_ftdx101(r, cs, false); break;
                case "ftx1": YFace_ftdx101(r, cs, true); break;
                case "ftdx3000": YFace_ftdx3000(r, cs, false, false); break;
                case "ftdx9000": YFace_ftdx3000(r, cs, false, true); break;
                case "ftdx1200": YFace_ftdx3000(r, cs, true, false); break;
            }
        }
    }
}
