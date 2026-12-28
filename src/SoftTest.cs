using System;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace HamRadioLink
{
    // Essai du serveur de commande avec un logiciel de trafic numérique (HRL_ONLY=srv) : il ne connaît que certains noms de mode, et coupe la liaison au premier autre.
    public static class SoftTest
    {
        static Action<bool, string> check;
        // les noms qu'il connaît, par mode
        static readonly string[] Kinds = { "CW|CW(N)|CW-LSB|CWL", "CW-R|CW-R(N)|CW|CW-USB|CWU", "LSB(N)|LSB", "USB(N)|USB", "DIG|DIGU|DATA-U|PKT-U|DATA|AFSK|USER-U|USB", "DIG|DIGL|DATA-L|PKT-L|DATA-R|USER-L|LSB", "DIG|FSK|RTTY|RTTY-LSB", "DIG|FSK-R|RTTY-R|RTTY|RTTY-USB", "AM|DSB|SAM|DRM", "FM|FM(N)|FM-N|WFM", "PKT-FM|PKT|DATA(FM)|FM" };
        static readonly string[] Uses = { "CW", "CW inversée", "BLI", "BLS", "données BLS", "données BLI", "RTTY", "RTTY inversé", "AM", "FM", "données FM" };
        const string Other = @"^(PSK|PSK-R|DV|DD|DR|C4FM\S*|DIGITAL\S*|D-STAR|SPEC|FREEDV\S*|FAX|PACKET|SSB|WBFM\S*)$";      // modes qu'il ne sait pas employer, sous leur nom habituel
        static bool Knows(string name) { foreach (string k in Kinds) if (Array.IndexOf(k.Split('|'), name) >= 0) return true; return false; }
        static string Choice(string[] list, int use) { string[] k = Kinds[use].Split('|'); return Array.FindLast(list, delegate(string s) { return Array.IndexOf(k, s) >= 0; }); }      // il cherche depuis la fin de la liste
        static bool Until(Func<bool> f, int ms) { int t = Environment.TickCount; while (Environment.TickCount - t < ms) { if (f()) return true; Thread.Sleep(20); } return f(); }

        public static void Run(Action<bool, string> c, Action<string> info) { check = c; Names(info); Session(); Strangers(); }

        // tous les postes : ce que le serveur dit du mode en service est toujours dans la liste qu'il a donnée, et connu du logiciel
        static void Names(Action<string> info)
        {
            string twice = "", lost = "", odd = ""; int n = 0; foreach (RadioDef d in Radios.All()) foreach (string id in new string[] { "md0", "md1" })
            {
                Ctl c = d.Find(id); if (c == null || c.K != Kind.Choice || c.ItemList.Length == 0) continue; n++; List<string> list = new List<string>();
                foreach (Item it in c.ItemList) { string s = CmdServer.Show(it.Label); if (list.Contains(s)) twice += " " + d.Key + "." + id + ":" + s; list.Add(s); }
                foreach (Item it in c.ItemList) { string s = CmdServer.Told(it.Label); if (!list.Contains(s)) lost += " " + d.Key + "." + id + ":" + it.Label + "=" + s; if (!Knows(s) && !Regex.IsMatch(s, Other)) odd += " " + d.Key + "." + id + ":" + it.Label + "=" + s; }
            }
            check(n > 200, "Modes : " + n + " listes lues"); check(twice.Length == 0, "Modes : aucun nom en double dans une liste (" + Cut(twice) + ")"); check(lost.Length == 0, "Modes : le mode en service est toujours dans la liste donnée (" + Cut(lost) + ")"); check(odd.Length == 0, "Modes : noms connus des logiciels (" + Cut(odd) + ")");
        }
        static string Cut(string s) { return s.Length > 1500 ? s.Substring(0, 1500) + "…" : s; }

        // la séance d'un logiciel FT8 avec l'IC-7760, laissé en USB-D par l'opérateur
        static void Session()
        {
            string err; IC7760.Rig z = new IC7760.Rig(); check(z.Connect(new IC7760.VirtualLink(0xB2), 0xB2, out err), "Logiciel FT8 : IC-7760 simulé relié (" + err + ")"); Until(delegate { return z.Connected && z.Rx[z.Sel].Freq > 0; }, 6000);
            z.SetMode(z.Sel, 1, 1, 1); Until(delegate { return z.Rx[z.Sel].Data == 1; }, 3000); Thread.Sleep(600); Rig none = null; CmdServer srv = new CmdServer(delegate { return none; }, 0, false); srv.IcRig = delegate { return z; };
            using (TcpClient tc = new TcpClient("127.0.0.1", srv.Port))
            {
                NetworkStream ns = tc.GetStream(); Func<string, string> ask = delegate(string q) { return SelfTest.CmdAsk(ns, q, true); }; string bad = "";
                foreach (string q in new string[] { "get context", "get id", "get version", "get radios", "get radio", "[1] get vfo-count", "[1] get buttons", "[1] get dropdowns" }) { string a = ask(q); if (string.IsNullOrEmpty(a) || a == "ERROR") bad += " " + q + "=" + a; } check(bad.Length == 0, "Logiciel FT8 : présentation du poste" + bad);
                string[] list = ask("[1] get dropdown-list {Mode}").Split(','); Func<string> mode = delegate { string a = ask("[1] get dropdown-text {Mode}"); return a.StartsWith("Mode:") ? a.Substring(5) : "?" + a; }; string now = mode();
                check(now == "DATA-U" && Array.IndexOf(list, now) >= 0 && Knows(now), "Logiciel FT8 : le poste laissé en USB-D est reconnu (" + now + ", liste " + string.Join(",", list) + ")");
                long f = long.Parse(ask("[1] get frequency")); ask("[1] set frequency-hz " + (f + 55)); check(Until(delegate { return ask("[1] get frequency") == (f + 55).ToString(); }, 3000), "Logiciel FT8 : fréquence changée et relue"); ask("[1] set frequency-hz " + f); check(Until(delegate { return ask("[1] get frequency") == f.ToString(); }, 3000), "Logiciel FT8 : fréquence remise");
                check(ask("[1] get button-select Split") == "0" && ask("[1] set button-select Split 0") == "OK", "Logiciel FT8 : split lu et coupé"); int[] civ = { 3, 7, 0, 1, 1, 0, 4, 8, 2, 5, 5 }, data = { 0, 0, 0, 0, 1, 1, 0, 0, 0, 0, 1 };
                for (int u = 0; u < Uses.Length; u++)
                {
                    int k = u; string want = Choice(list, k); check(want != null && ask("[1] set dropdown Mode " + want + " " + Array.IndexOf(list, want)) == "OK", "Logiciel FT8 : " + Uses[k] + " demandé (" + want + ")"); check(Until(delegate { IC7760.RxState s = z.Rx[z.Sel]; return s.Mode == civ[k] && (s.Data > 0) == (data[k] > 0); }, 3000), "Logiciel FT8 : le poste passe en " + Uses[k] + " (" + z.Rx[z.Sel].Mode + ", données " + z.Rx[z.Sel].Data + ")");
                    now = mode(); check(now == want && Knows(now), "Logiciel FT8 : " + Uses[k] + " relu (" + now + ")");
                }
                foreach (int d in new int[] { 2, 3 }) { z.SetMode(z.Sel, 1, d, 1); Until(delegate { return z.Rx[z.Sel].Data == d; }, 3000); now = mode(); check(now == "DATA-U", "Logiciel FT8 : USB-D" + d + " reconnu (" + now + ")"); }
                ask("[1] set button-select TX 1"); check(Until(delegate { return z.Ptt && ask("[1] get button-select TX") == "1"; }, 2000), "Logiciel FT8 : émission"); ask("[1] set button-select TX 0"); check(Until(delegate { return !z.Ptt && ask("[1] get button-select TX") == "0"; }, 2000), "Logiciel FT8 : retour en réception");
                foreach (string old in new string[] { "USB-D", "LSB-D", "FM-D", "CW-U", "CW-L" }) check(ask("set dropdown Mode " + old + " 1") == "OK", "Ancien nom toujours accepté : " + old);
            }
            srv.Dispose(); z.Disconnect();
        }

        // un logiciel réglé sur autre chose que « Ham Radio Deluxe » : réponse immédiate, et l'opérateur est prévenu de ce qu'il faut choisir
        static void Strangers()
        {
            AlertLog.Clear(); Rig none = null; CmdServer a = new CmdServer(delegate { return none; }, 0, false), b = new CmdServer(delegate { return none; }, 0, false); IC7760.Rig z = new IC7760.Rig(); a.IcRig = delegate { return z; };
            using (TcpClient c = new TcpClient("127.0.0.1", a.Port))
            {
                NetworkStream ns = c.GetStream(); ns.ReadTimeout = 2000; foreach (string q in new string[] { "\\chk_vfo", "\\dump_state", "f", "F 14074000", "+\\get_mode" }) { string r = Line(ns, q + "\n"); check(r == "RPRT -11", "Autre langage : « " + q + " » refusé tout de suite (" + r + ")"); }
                string g = Line(ns, "get context\r"); check(g == "1", "Autre langage : nos propres ordres en texte marchent toujours (" + g + ")");
            }
            check(Told("n'est pas réglé sur « Ham Radio Deluxe »", "127.0.0.1:" + a.Port) == 1, "Autre langage : une seule alerte, avec l'adresse à mettre (" + All() + ")");
            using (TcpClient c = new TcpClient("127.0.0.1", b.Port))
            {
                NetworkStream ns = c.GetStream(); ns.ReadTimeout = 3000; byte[] q = Encoding.ASCII.GetBytes("GET / HTTP/1.1\r\nHost: 127.0.0.1\r\nUpgrade: websocket\r\nConnection: Upgrade\r\n\r\n"); int t = Environment.TickCount, n = -1; ns.Write(q, 0, q.Length); try { n = ns.Read(new byte[100], 0, 100); } catch { n = 0; } check(n == 0 && Environment.TickCount - t < 1500, "TCI sur le port du serveur : fermé tout de suite (" + (Environment.TickCount - t) + " ms)");
            }
            check(Until(delegate { return Told("réglé sur TCI", "127.0.0.1:" + b.Port) == 1; }, 1500), "TCI sur le port du serveur : une alerte dit quoi choisir (" + All() + ")"); a.Dispose(); b.Dispose(); AlertLog.Clear();
        }
        static string Line(NetworkStream ns, string q) { byte[] b = Encoding.ASCII.GetBytes(q); ns.Write(b, 0, b.Length); string s = ""; try { while (true) { int c = ns.ReadByte(); if (c < 0 || c == 10 || c == 13) return s; s += (char)c; } } catch { return s + "…"; } }
        static int Told(string word, string address) { return AlertLog.All().FindAll(delegate(AlertLog.Item i) { return i.Text.Contains(word) && i.Text.Contains(address); }).Count; }
        static string All() { return string.Join(" / ", AlertLog.All().ConvertAll(delegate(AlertLog.Item i) { return i.Text; }).ToArray()); }
    }
}
