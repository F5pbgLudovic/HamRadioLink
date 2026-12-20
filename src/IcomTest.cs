using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace HamRadioLink
{
    // Essais de la passe « faces Icom » : fenêtre MENU (1A 05), cadres SCOPE / FONCTIONS, catalogues IC-705 / IC-905. Appelé par SelfTest (HRL_ONLY=civ).
    public static class IcomTest
    {
        public static void Run(Action<bool, string> Check)
        {
            {   // audio de la liaison réseau Icom : codage gros-boutiste / petit-boutiste, entête, ramené à 16 kHz
                short[] sa = new short[480]; sa[0] = 1000; sa[1] = -1000; sa[479] = 12345;
                byte[] e1 = IcomLanLink.EncodeAudio(sa, 0, 480, 258, false);
                Check(e1.Length == 0x18 + 960 && e1[0x10] == 0x80 && e1[0x12] == 1 && e1[0x13] == 2 && ((e1[0x16] << 8) | e1[0x17]) == 960 && e1[0x18] == 0x03 && e1[0x19] == 0xE8, "LAN Icom audio : paquet émis (entête, numéro, longueur, gros-boutiste)");
                short[] d1 = IcomLanLink.DecodeAudio(e1, e1.Length, false); Check(d1 != null && d1.Length == 480 && d1[0] == 1000 && d1[1] == -1000 && d1[479] == 12345, "LAN Icom audio : aller-retour sans perte");
                byte[] e2 = IcomLanLink.EncodeAudio(sa, 0, 480, 0, true); short[] d2 = IcomLanLink.DecodeAudio(e2, e2.Length, true); Check(e2[0x18] == 0xE8 && d2[1] == -1000, "LAN Icom audio : octets inversés au choix");
                short[] d3 = IcomLanLink.DecodeAudio(e1, e1.Length, true); Check(d3[0] != 1000, "LAN Icom audio : mauvais ordre d'octets reconnu comme différent");
                Check(IcomLanLink.DecodeAudio(new byte[0x18], 0x18, false) == null && IcomLanLink.DecodeAudio(new byte[10], 10, false) == null, "LAN Icom audio : paquet vide ou trop court ignoré");
                int ac = 0, dc = 0; short[] dn = IcomLanAudio.Down3(new short[] { 3, 6, 9, 30, 30, 30, 5 }, ref ac, ref dc); Check(dn.Length == 2 && dn[0] == 6 && dn[1] == 30 && dc == 1, "LAN Icom audio : 48 kHz ramené à 16 kHz");
            }
            foreach (string[] iqt in new string[][] { new[] { "g90", "48000" }, new[] { "g90", "96000" }, new[] { "x6100", "96000" }, new[] { "x6100", "192000" } })
            { string er = IqSpectrum.SelfTest(iqt[0], int.Parse(iqt[1])); Check(er.Length == 0, "Spectre I/Q " + iqt[0] + " carte à " + iqt[1] + " Hz : pic de la porteuse synthétique à la bonne fréquence" + (er.Length > 0 ? " (" + er + ")" : "")); }
            int menus = 0;
            {   // spectre CI-V 27 00 : 3 trames (en-tête, puis 16 points chacune), mode CENTER, centre 14 074 000 Hz, étendue 25 kHz
                ScopeData sd = new ScopeData(); string d16 = "00102030405060708090A0A0908070605040", hd = "2700000103" + "00" + "0040071400" + "0050020000" + "00";
                sd.Feed(hd); sd.Feed("2700000203" + d16.Substring(0, 32)); sd.Feed("2700000303" + d16.Substring(0, 32));
                Check(ScopeData.Freq5("0040071400") == 14074000, "Spectre 27 00 : fréquence BCD 5 octets");
                Check(sd.Valid && sd.Line.Length == 32 && sd.Lo == 14049000 && sd.Hi == 14099000, "Spectre 27 00 : trames assemblées (" + sd.Line.Length + " points, " + sd.Lo + " à " + sd.Hi + ")");
                ScopeData s2 = new ScopeData(); s2.Feed(hd); s2.Feed("2700000303" + d16.Substring(0, 32)); Check(!s2.Valid, "Spectre 27 00 : trame manquante, balayage ignoré");
                ScopeData s3 = new ScopeData(); s3.Feed("2700010103" + "0000"); Check(!s3.Valid, "Spectre 27 00 : scope SUB ignoré");
            }
            foreach (RadioDef d in Radios.All())
            {
                if (d.Civ < 0) continue; List<IcomMenuItem> it = IcomMenuData.Items(d.CivCat); Ctl mb = d.Find("icmenu");
                Check((it.Count >= 20) == (mb != null), d.Key + " : bouton MENU CI-V présent seulement avec un catalogue 1A 05 (" + it.Count + " réglages)");
                if (it.Count == 0) continue; menus++;
                bool idsOk = true, kindsOk = true; foreach (IcomMenuItem i in it) { if (!Regex.IsMatch(i.Id, "^[0-9]{2,4}$")) idsOk = false; if ((i.Kind == 'C' && i.Ch.Count < 2) || (i.Kind == 'N' && i.Max < i.Min)) kindsOk = false; }
                Check(idsOk && kindsOk, d.Key + " : réglages 1A 05 bien formés");
                // export puis import
                Dictionary<string, string> v = new Dictionary<string, string>(); foreach (IcomMenuItem i in it) v[i.Id] = i.Bytes == 2 ? "0123" : "01";
                string txt = IcomMenuData.Export(d.Name, it, v); Dictionary<string, string> back = IcomMenuData.ParseImport(txt);
                Check(back.Count == it.Count && back[it[0].Id] == v[it[0].Id], d.Key + " : export / import TXT du menu (" + back.Count + " / " + it.Count + ")");
                // simulateur : lecture et écriture d'un réglage
                List<string> bad = new List<string>(), seen = new List<string>(); CivSim sim = new CivSim(d, bad, seen, new Dictionary<string, string>());
                string a = sim.Input(it[0].Cmd + ";"), w = sim.Input(it[0].Cmd + (it[0].Bytes == 2 ? "0001" : "01") + ";");
                Check(a.StartsWith(it[0].Cmd) && w == "FB;" && bad.Count == 0, d.Key + " : lecture / écriture de 1A 05 " + it[0].Id + " par le simulateur (" + a + " / " + w + ")");
            }
            Check(menus >= 10, "fenêtre MENU CI-V : au moins 10 postes à réglages 1A 05 (" + menus + ")");
            foreach (string k in new string[] { "ic7300", "ic7300mk2", "ic7610", "ic7760", "ic9700", "ic705" })
            {
                RadioDef d = Radios.ByKey(k); Ctl sp = d.Find("scpsp"), sc = d.Find("scp");
                Check(sc != null && d.Find("scpm") != null && sp != null, k + " : cadre SCOPE (marche, mode, étendue)");
                if (sp != null) { bool ok = true; foreach (Item i in sp.ItemList) if (!Regex.IsMatch(i.Code, "^0000[0-9]{2}[0-9]{2}0000$")) ok = false; Check(ok && sp.ItemList.Length == 8, k + " : codes de l'étendue du scope (12 chiffres hexadécimaux)"); }
            }
            foreach (string k in new string[] { "ic705", "ic905" }) { string t = Civ.CatText(k); Check(t.Contains("1A|05 00 01|") && t.Contains("\n27|10|") && Regex.Matches(t, @"\n1A\|05 ").Count > 300, k + " : catalogue propre (1A 05 du manuel, scope du IC-9700)"); }
            Check(Radios.ByKey("ic9700").Find("dup") != null && Radios.ByKey("ic705").Find("tstep") != null && Radios.ByKey("ic7610").Find("dsel") != null, "faces : DUPLEX (9700), pas du poste (705), DIGI-SEL (7610)");
        }
    }
}
