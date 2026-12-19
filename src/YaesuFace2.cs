using System;
using System.Collections.Generic;

namespace HamRadioLink
{
    // Compléments de face avant des postes Yaesu « famille FTdx10 » (groupe yaesu-a) : réécriture au format propre à chaque poste des éléments que le contrôle
    // de catalogue retirait (FixY2), et ajout des commandes de la face avant qui avaient une commande CAT mais pas d'élément (Extras).
    // Sources : manuels CAT (Manuels-CAT\*.pdf), manuel d'utilisation FT-710 (face avant p. 10 : LOCK, TUNE, VOX/MOX, M>V, V/M, A/B, BAND, QMB, DNR, NAR, FINE/FAST...).
    public static partial class Radios
    {
        static string FamOf(string cat) { return cat == "ftdx1200" || cat == "ftdx9000" ? "ftdx3000" : cat == "ftx1" ? "ft710" : cat; }

        // élément retiré par le contrôle de catalogue : le réécrire au format du poste (vrai = à garder)
        static bool FixY2(RadioDef r, CatalogSim cs, Ctl c, string fam, string key)
        {
            switch (c.Id)
            {
                case "zin":   // ZI; sans paramètre (FT-891, FT-991A, FTdx1200)
                    if (!cs.Valid("ZI;")) return false; c.Set = "ZI;"; c.Hint = "ZI; : CW AUTO ZERO IN (manuel CAT du poste). Demande l'option FFT-1 sur FTdx1200."; return true;
                case "fine":  // pas de FN : la touche FAST du poste est FS (0 = arrêt, 1 = marche, VFO-A)
                    if (!cs.Valid("FS1;")) return false; c.Label = "FAST"; c.DLabel = "FAST"; c.Set = "FS{v};"; c.Read = "FS;"; c.Parse = @"^FS(?<v>[01]);$"; c.OnVal = "1"; c.OffVal = "0";
                    c.Hint = "FS P1 = 1 : touche FAST (pas rapide) du VFO-A, 0 = arrêt (manuel CAT du poste ; pas de commande FN sur ce poste)."; return true;
                case "clr":   // FT-710 / FTX-1 : pas de RC, le décalage se remet à zéro par CF
                    if (fam != "ft710" || !cs.Valid("CF001+0000;")) return false; c.Set = "CF001+0000;"; c.Hint = "CF P1=0 P2=0 P3=1 : décalage du CLAR remis à +0000 Hz (manuel CAT FT-710, commande CF)."; return true;
                case "ky1": case "ky2": case "ky3": case "ky4": case "ky5":
                    if (fam != "ft710") return false; { string n = c.Id.Substring(2); string f = "KY0" + n + ";"; if (!cs.Valid(f)) return false; c.Set = f; c.Hint = "KY P1 = 0 (CW TEXT), P2 = " + n + " : lecture de la mémoire " + n + " (manuel CAT FT-710). P1 = 1 pour la mémoire CW MESSAGE : clic droit pour changer."; return true; }
                case "clarrx":   // FT-891 : le CLAR s'allume par CF P2
                    if (fam == "ft891" && cs.Valid("CF010;")) { c.Set = "CF0{v}0;"; c.Read = "CF0;"; c.Parse = @"^CF0(?<v>[01])0;$"; c.Hint = "CF P2 = 1 : CLAR marche, 0 arrêt (manuel CAT FT-891 ; pas de RT)."; return true; }
                    return false;
            }
            return false;
        }

        static bool Has(RadioDef r, string id) { return r.Find(id) != null; }

        static void Extras(RadioDef r, CatalogSim cs, string fam, string key)
        {
            Bld b = new Bld(r); Ctl c; const int rx = 1264;
            // --- CLAR RX / TX d'un seul commutateur (FT-710, FTX-1 : RT absent, CF000 donne RX et TX ensemble)
            if (fam == "ft710" && !Has(r, "clarrx") && cs.Valid("CF00011000;"))
            {
                Ctl tx = r.Find("clartx"); if (tx != null) r.C.Remove(tx);
                c = b.Cho("clarrx", "CLAR", 1214, 764, 226, 44, "ARRÊT=00,RX=10,TX=01,RX+TX=11", "CF000{v}000;", "CF000;", @"^CF000(?<v>[01]{2})000;$"); c.Period = 6000;
                c.Hint = "CF P1=0 P2=0 P3=0 : P4 = CLAR RX, P5 = TX CLAR (manuel CAT FT-710). Remplace les deux touches CLAR RX / CLAR TX (RT absent du manuel)."; r.Notes.Add("clarrx : choix ARRÊT / RX / TX / RX+TX par CF000 (RT n'existe pas) ; clartx (XT) retiré, remplacé par ce choix");
            }
            // --- AMC et ANTI-VOX (FT-710) dans la place libérée par R.FIL
            if (fam == "ft710" && !Has(r, "rfil"))
            {
                if (cs.Valid("AO050;")) { c = b.Knob("amc", "AMC", 547, 470, 72, 76, 1, 100, "AO{v:3};", "AO;", @"^AO(?<v>\d{3});$", "raw"); c.Hint = "AO P1 = 001 à 100 : niveau de sortie AMC (manuel CAT FT-710)."; }
                if (key != "ftx1" && cs.Valid("AV050;")) { c = b.Knob("avox", "ANTI VOX", 625, 470, 72, 76, 1, 100, "AV{v:3};", "AV;", @"^AV(?<v>\d{3});$", "raw"); c.Hint = "AV P1 = 001 à 100 : niveau ANTI VOX (manuel CAT FT-710)."; }
            }
            // --- mémoires et balayage : bande de 34 px sous les touches CW / VOIX du cadre VFO / MÉMOIRES
            if (Has(r, "mchu") || Has(r, "vm"))
            {
                int x = rx; const int y = 514, w = 108, h = 34;
                if (!Has(r, "m2v") && cs.Valid("MA;")) { c = b.Act("m2v", "MÉM ▶ VFO", x, y, w, h, "MA;"); c.Hint = "MA; : canal mémoire vers le VFO-A (manuel CAT du poste)."; }
                if (!Has(r, "v2m") && cs.Valid("AM;")) { c = b.Act("v2m", "VFO ▶ MÉM", x + 116, y, w, h, "AM;"); c.Hint = "AM; : VFO-A vers le canal mémoire (manuel CAT du poste) : écrase le canal courant."; }
                string sc = key == "ftx1" ? "SC0" : "SC";   // FTX-1 : SC P1 (0 MAIN) P2 ; autres postes : SC P1
                if (!Has(r, "scanu") && cs.Valid(sc + "1;")) { c = b.Act("scanu", "SCAN ▲", x + 232, y, w, h, sc + "1;"); c.Hint = "SC P1 = 1 : balayage vers le haut (manuel CAT du poste)."; }
                if (!Has(r, "scand") && cs.Valid(sc + "2;")) { c = b.Act("scand", "SCAN ▼", x + 348, y, w, h, sc + "2;"); c.Hint = "SC P1 = 2 : balayage vers le bas (manuel CAT du poste)."; }
                if (!Has(r, "scans") && cs.Valid(sc + "0;")) { c = b.Act("scans", "SCAN ■", x + 464, y, w, h, sc + "0;"); c.Hint = "SC P1 = 0 : arrêt du balayage (manuel CAT du poste)."; }
            }
            // --- décalage de relais (FM)
            if (!Has(r, "os") && cs.Valid("OS00;"))
            {
                c = b.Cho("os", "RELAIS (OS)", 1644, 344, 192, 40, "SIMPLEX=0,PLUS=1,MOINS=2", "OS0{v};", "OS0;", @"^OS0(?<v>[0-2]);$"); c.Period = 6000;
                c.Hint = "OS P2 : 0 simplex, 1 décalage + , 2 décalage - du relais, modes FM (manuel CAT du poste). Les tons CT / CN sont proposés dans « Ajouter ».";
            }
        }
    }
}
