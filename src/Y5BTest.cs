using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;

namespace HamRadioLink
{
    // Essais des ajouts « faces avant Yaesu à trames de 5 octets » (groupe yaesu-b) : trames brutes, voyants E7, VFO satellite du FT-847, lectures F7 des anciens postes, catalogues
    public static class Y5BTest
    {
        public static void Run(Action<bool, string> check, Action<string> info)
        {
            char rd; int ln; string f; int n0 = 0;
            f = Y5.Encode("X088508850B", out rd, out ln); check(f == "\u0008\u0085\u0008\u0085\u000B" && rd == ' ', "Y5B : trame brute CTCSS 88,5 Hz TX/RX = 08 85 08 85 0B"); n0++;
            check(Y5.Encode("X00000000BC", out rd, out ln) == null && Y5.Encode("X00000000BB", out rd, out ln) == null && Y5.Encode("X000000000F", out rd, out ln) == null, "Y5B : trame brute refusée pour BC / BB / 0F (EEPROM, allumage)");
            f = Y5.Encode("F1145800000", out rd, out ln); check(f == "\u0014X\0\0\u0011", "Y5B : FT-847 VFO RX satellite 145,800 MHz = 14 58 00 00 11");
            f = Y5.Encode("F2435200000", out rd, out ln); check(f.Length == 5 && f[4] == 0x21, "Y5B : FT-847 VFO TX satellite = opcode 21");
            f = Y5.Encode("M201", out rd, out ln); check(f == "\u0001\0\0\0'", "Y5B : FT-847 mode VFO TX = 01 00 00 00 27");
            f = Y5.Encode("F1", out rd, out ln); check(rd == 'g' && ln == 5 && f[4] == 0x13, "Y5B : lecture VFO RX satellite = 13, 5 octets");
            f = Y5.Encode("PN", out rd, out ln); check(f.Length == 10 && f[9] == 0x0F && f[4] == 0, "Y5B : allumage FT-817 = 5 octets factices puis 0F");
            check(Y5.Decode('c', "@") == "CU1;" && Y5.Decode('c', " ") == "CU0;" && Y5.Decode('d', " ") == "DO1;" && Y5.Decode('d', "@") == "DO0;", "Y5B : bits 6 et 5 de l'octet E7");
            check(Y5.Decode('g', "\u0014X\0\0\u0001") == "F1145800000;" && Y5.Decode('j', "\u0014X\0\0\u0004") == "M204;", "Y5B : réponses 13 / 23 du FT-847");

            // session FT-847 contre le poste simulé sur le fil : VFO satellite, trame brute de tonalité
            foreach (string key in new string[] { "ft847", "ft857", "ft817" })
            {
                RadioDef d = Radios.ByKey(key); VirtualLink vl = new VirtualLink(d); YaesuSim sim = vl.Sim; Y5WireLink wl = new Y5WireLink(sim); Y5Link yl = new Y5Link(wl); StringBuilder got = new StringBuilder(); yl.Data += delegate(string s) { lock (got) got.Append(s); };
                string err; yl.Open(out err);
                if (key == "ft847")
                {
                    yl.Send("F1146000000;M104;"); Thread.Sleep(50); yl.Send("F1;M1;"); Thread.Sleep(200);
                    string g = got.ToString(); check(g.Contains("F1146000000;") && g.Contains("M104;"), key + " : VFO RX satellite écrit puis relu (" + g + ")");
                    yl.Send("X0D0000000B;X4A0000001A;X075400000C;"); Thread.Sleep(100);
                    check(sim.Bad.Count == 0, key + " : trames brutes de tonalité / mode CTCSS / DCS acceptées (" + string.Join(" ", sim.Bad.ToArray()) + ")");
                }
                else
                {
                    yl.Send("X088508850B;X002303710C;X0006000" + "0F9;"); Thread.Sleep(100);
                    check(sim.Bad.Count == 0, key + " : trames brutes CTCSS / DCS / décalage relais acceptées (" + string.Join(" ", sim.Bad.ToArray()) + ")");
                    lock (sim) { }
                    yl.Send("CU;DO;"); Thread.Sleep(250); string g = got.ToString(); check(g.Contains("CU0;") && g.Contains("DO0;"), key + " : voyants E7 CTCSS non reconnu / discriminateur lus (" + g + ")");
                    if (key == "ft817") { sim.Bad.Clear(); yl.Send("PN;"); Thread.Sleep(100); check(sim.Bad.Count == 0, key + " : allumage accepté"); }
                }
                yl.Close();
            }

            // anciens postes à bloc d'état : mesures F7, trames brutes, VFO-B, voyants de drapeaux
            foreach (string key in new string[] { "ft1000mpv", "ft920", "ft100", "ft990" })
            {
                RadioDef d = Radios.ByKey(key); LM m = d.Leg; LegWireLink wl = new LegWireLink(m); YLegLink yl = new YLegLink(wl, m); StringBuilder got = new StringBuilder(); yl.Data += delegate(string s) { lock (got) got.Append(s); };
                string err; yl.Open(out err); string sg;
                if (key == "ft1000mpv")
                {
                    yl.Send("X0000000181;"); check(wl.Tuner && wl.Bad.Count == 0, key + " : tuner 81 envoyé en trame brute (" + string.Join(" ", wl.Bad.ToArray()) + ")");
                    yl.Send("X00020" + "11B70;X0000003075;X0000010008;X0000000085;X0000000082;"); check(wl.Bad.Count == 0 && wl.RawSeen.Count >= 3, key + " : keyer, EDSP, saut, A = B, accord : trames brutes acceptées (" + string.Join(" ", wl.Bad.ToArray()) + ")");
                    int before = wl.Cmds; yl.Send("X0000000003;X0000000002;"); check(wl.Cmds == before + 1, key + " : opcode 03 (écriture de mémoire) non envoyé");
                    yl.Send("PO;AL;SR;"); sg = got.ToString(); check(sg.Contains("PO33;") && sg.Contains("AL21;") && sg.Contains("SR15;"), key + " : mesures PO / ALC / SWR par F7 (" + sg + ")");
                    yl.Send("FB007074000;"); Thread.Sleep(50); check(wl.HzB == 7074000, key + " : VFO-B écrit par 8A (" + wl.HzB + ")");
                    wl.HzB = 3573000; yl.Send("FB;"); Thread.Sleep(100); check(got.ToString().Contains("FB003573000;"), key + " : VFO-B relu par 10h U = 03 (" + got + ")");
                }
                else if (key == "ft920")
                {
                    yl.Send("X0000010190;X0002011B70;"); check(wl.Bad.Count == 0, key + " : tonalité 90 et keyer 70 en trame brute (" + string.Join(" ", wl.Bad.ToArray()) + ")");
                    yl.Send("SM;AL;VC;IC;"); sg = got.ToString(); check(sg.Contains("SM77;") && sg.Contains("AL33;") && sg.Contains("VC66;") && sg.Contains("IC21;"), key + " : mesures F7 P1 = 00 (S/PO, ALC, tension, courant) (" + sg + ")");
                    yl.Send("RP1;"); check(wl.Rpt == 1, key + " : shift relais 84");
                }
                else if (key == "ft100")
                {
                    yl.Send("X000000018C;X0000000C90;X0000002591;X0000000392;"); check(wl.Bad.Count == 0, key + " : filtre, CTCSS, DCS, mode en trame brute (" + string.Join(" ", wl.Bad.ToArray()) + ")");
                    yl.Send("BZ;HS;NB;"); sg = got.ToString(); check(sg.Contains("BZ1;") && sg.Contains("HS1;") && sg.Contains("NB1;"), key + " : voyants lus dans les drapeaux FA 01 (" + sg + ")");
                }
                else
                {
                    yl.Send("X0000000085;X000000028C;X0000010007;X000000" + "08F8;"); check(wl.Bad.Count == 0, key + " : A = B, filtre, saut, luminosité en trame brute (" + string.Join(" ", wl.Bad.ToArray()) + ")");
                }
                yl.Close();
            }

            // catalogues : chaque poste a le sien, chaque ligne a 4 champs, chaque modèle d'envoi est un gabarit valide
            int nCat = 0;
            foreach (RadioDef d in Radios.All())
            {
                if (!(d.Bin || d.Leg != null)) continue; string k = CatalogsY5.Key(d); string txt;
                check(k != null && Catalogs.D.TryGetValue(k, out txt) && txt.Length > 50, d.Key + " : catalogue " + k); if (k == null) continue;
                foreach (string line in Catalogs.D[k].Split('\n')) { string l = line.TrimEnd('\r'); if (l.Length == 0) continue; string[] p = l.Split('|'); check(p.Length == 4 && p[0].Length == 2, d.Key + " : ligne de catalogue mal formée « " + l + " »"); }
                List<AddDialog.Entry> es = AddDialog.Entries(d); int fromCat = 0;
                foreach (AddDialog.Entry e in es) { if (e.FromCtl) continue; fromCat++; check(e.Set.Length == 0 || Tpl.Check(e.Set) == null, d.Key + " : gabarit d'envoi invalide « " + e.Set + " » (" + e.Name + ")"); }
                check(fromCat >= 3, d.Key + " : au moins 3 commandes du catalogue proposées par la fenêtre Ajouter (" + fromCat + ")"); nCat += fromCat;
            }
            info("Y5B : trames brutes, voyants E7, FT-847 satellite, anciens postes (F7, 8A, drapeaux) et catalogues (" + nCat + " commandes proposées) vérifiés");
        }
    }
}
