using System;
using System.Collections.Generic;

namespace HamRadioLink
{
    public static partial class Radios
    {
        // Face avant propre à un poste Kenwood / Elecraft : appelée APRÈS KwPack (rangement automatique) ; la méthode du poste repositionne
        // tous les éléments comme sur le vrai poste, ajoute cadres et touches manquantes. Une méthode par poste, dans un fichier KwFace_<groupe>.cs
        static void KwFaceOwn(RadioDef r, string key)
        {
            switch (key)
            {
                case "ts590": KwFace_ts590(r); break;
                case "ts480": KwFace_ts480(r); break;
                case "ts890": KwFace_ts890(r); break;
                case "ts990": KwFace_ts990(r); break;
                case "ts2000": case "tsb2000": KwFace_ts2000(r); break;
                case "ts870": KwFace_ts870(r); break;
                case "ts570": KwFace_ts570(r); break;
                case "ts850": KwFace_ts850(r); break;
                case "ts450": KwFace_ts450(r); break;
                case "ts690": KwFace_ts690(r); break;
                case "ts50": KwFace_ts50(r); break;
                case "ts60": KwFace_ts60(r); break;
                case "ts790": KwFace_ts790(r); break;
                case "ts711": KwFace_ts711(r); break;
                case "ts811": KwFace_ts811(r); break;
                case "ts930": KwFace_ts930(r); break;
                case "ts940": KwFace_ts940(r); break;
                case "ts950": KwFace_ts950(r); break;
                case "ts950sdx": KwFace_ts950sdx(r); break;
                case "ts440": KwFace_ts440(r); break;
                case "ts140": KwFace_ts140(r); break;
                case "ts680": KwFace_ts680(r); break;
                case "k2": KwFace_k2(r); break;
                case "k4": KwFace_k4(r); break;
                case "k3": case "kx3": case "kx2": KwFace_k3(r, key); break;
            }
            KwFace5Fix(r, key);   // contrôle visuel 2e vague (étiquettes des rangées de touches, éléments orphelins) : KwFace_kw5.cs
        }
    }
}
