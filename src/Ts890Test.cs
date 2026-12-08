using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace HamRadioLink
{
    // Essais de la liaison LAN du TS-890S contre un faux poste (aucun matériel) : connexion ##CN / ##ID, bandscope ##DD2, filtrage des messages ##, entête RTP.
    public static class Ts890Test
    {
        sealed class Fake
        {
            public readonly TcpListener L; public readonly List<string> Got = new List<string>(); volatile bool stop; public int Frames; public bool SendScope;
            public Fake() { L = new TcpListener(IPAddress.Loopback, 0); L.Start(); Thread t = new Thread(Run); t.IsBackground = true; t.Start(); }
            public int Port { get { return ((IPEndPoint)L.LocalEndpoint).Port; } }
            public void Stop() { stop = true; try { L.Stop(); } catch { } }
            static void W(NetworkStream s, string t) { byte[] b = Encoding.ASCII.GetBytes(t); s.Write(b, 0, b.Length); }
            void Run()
            {
                while (!stop)
                {
                    TcpClient c; try { c = L.AcceptTcpClient(); } catch { return; }
                    Thread t = new Thread(delegate() { Serve(c); }); t.IsBackground = true; t.Start();
                }
            }
            void Serve(TcpClient c)
            {
                NetworkStream s = c.GetStream(); StringBuilder sb = new StringBuilder(); byte[] b = new byte[1024]; DateTime t0 = DateTime.Now;
                s.ReadTimeout = 100;
                while (!stop && c.Connected)
                {
                    try
                    {
                        int n; try { n = s.Read(b, 0, b.Length); } catch (System.IO.IOException) { n = -1; }
                        if (n == 0) break; if (n > 0) sb.Append(Encoding.ASCII.GetString(b, 0, n));
                        int k; while ((k = sb.ToString().IndexOf(';')) >= 0)
                        {
                            string m = sb.ToString(0, k); sb.Remove(0, k + 1); lock (Got) Got.Add(m);
                            if (m == "##CN") W(s, "##CN1;");
                            else if (m.StartsWith("##ID")) W(s, m == "##ID10506f5pbgsecret" ? "##ID1;" : "##ID0;");
                            else if (m == "BS3") W(s, "BS30;"); else if (m == "BS4") W(s, "BS44;");
                            else if (m == "FA") W(s, "FA00014074000;");
                            else if (m == "DD01") SendScope = true;
                        }
                        if (SendScope && (DateTime.Now - t0).TotalMilliseconds > 150)
                        {
                            t0 = DateTime.Now; StringBuilder f = new StringBuilder("##DD2"); for (int i = 0; i < 640; i++) f.Append(i < 320 ? "00" : (i == 639 ? "8C" : "46")); f.Append(';');
                            W(s, "##UE1;"); W(s, f.ToString()); W(s, "FA00014074000;"); Frames++;
                        }
                    }
                    catch { break; }
                }
                try { c.Close(); } catch { }
            }
        }

        public static void Run(Action<bool, string> Check)
        {
            Check(Ts890Lan.IdCmd("kenwood", "admin", true) == "##ID00705kenwoodadmin;", "TS-890 LAN : ##ID conforme à l'exemple du manuel");
            Check(Ts890Lan.IdCmd("f5pbg", "secret", false) == "##ID10506f5pbgsecret;", "TS-890 LAN : ##ID compte utilisateur");

            // entête RTP : 12 octets, charge en 16 bits
            byte[] rt = new byte[12 + 8]; rt[0] = 0x80; rt[1] = 96; rt[12] = 0x34; rt[13] = 0x12; rt[14] = 0xFF; rt[15] = 0xFF;
            short[] sr = Ts890Audio.ParseRtp(rt, rt.Length, false);
            Check(sr != null && sr.Length == 4 && sr[0] == 0x1234 && sr[1] == -1, "TS-890 LAN : paquet RTP lu (petit-boutiste)");
            short[] sw = Ts890Audio.ParseRtp(rt, rt.Length, true); Check(sw != null && sw[0] == 0x3412, "TS-890 LAN : octets inversés au choix");
            Check(Ts890Audio.ParseRtp(new byte[5], 5, false) == null && Ts890Audio.ParseRtp(new byte[20], 20, false) == null, "TS-890 LAN : paquet trop court ou version RTP fausse ignorés");
            short[] pcm = new short[320]; pcm[0] = 1000; pcm[1] = -1000; byte[] mk = Ts890Audio.MakeRtp(pcm, 0, 258, 0);
            Check(mk.Length == 652 && mk[0] == 0x80 && mk[1] == 96 && mk[2] == 1 && mk[3] == 2 && mk[8] == 0x38 && mk[11] == 0 && ((mk[12] << 8) | mk[13]) == 33768 && ((mk[14] << 8) | mk[15]) == 31768, "TS-890 LAN : paquet RTP d'émission (320 échantillons, binaire décalé)");
            byte[] m2 = Ts890Audio.MakeRtp(pcm, 0, 1, 1); Check((short)((m2[12] << 8) | m2[13]) == 1000 && (short)((m2[14] << 8) | m2[15]) == -1000, "TS-890 LAN : émission signée gros-boutiste");

            Fake fk = new Fake();
            try
            {
                // liaison complète : le CAT passe, les messages ## sont retirés
                Ts890Lan bad = new Ts890Lan("127.0.0.1", fk.Port, "f5pbg", "mauvais", false, true); string e1; bool ob = bad.Open(out e1);
                Check(!ob && e1 != null && e1.IndexOf("mot de passe") >= 0, "TS-890 LAN : mauvais mot de passe refusé avec un message (" + e1 + ")");
                Ts890Lan lan = new Ts890Lan("127.0.0.1", fk.Port, "f5pbg", "secret", false, true); StringBuilder data = new StringBuilder(); lan.Data += delegate(string t) { lock (data) data.Append(t); };
                List<double[]> sc = new List<double[]>(); List<byte[]> lines = new List<byte[]>(); lan.Center = delegate { return 14074000; };
                lan.Scope = delegate(byte[] l, double lo, double hi) { lock (sc) { sc.Add(new double[] { lo, hi }); lines.Add(l); } };
                string e2; bool ok = lan.Open(out e2); Check(ok && lan.LoggedIn, "TS-890 LAN : connexion ##CN / ##ID acceptée (" + e2 + ")");
                for (int i = 0; i < 60 && lines.Count < 2; i++) Thread.Sleep(100);
                lock (Got(fk)) { }
                bool dd = false; lock (fk.Got) dd = fk.Got.Contains("DD01"); Check(dd, "TS-890 LAN : DD01 (bandscope vers le LAN) envoyé à la connexion");
                int nl; lock (sc) nl = lines.Count; Check(nl >= 2, "TS-890 LAN : balayages ##DD2 reçus (" + nl + ")");
                if (nl >= 1)
                {
                    byte[] l0; double[] r0; lock (sc) { l0 = lines[0]; r0 = sc[0]; }
                    Check(l0.Length == 640 && l0[0] == ScopeData.Full && l0[319] == ScopeData.Full && l0[639] == 0 && l0[400] > 0 && l0[400] < ScopeData.Full, "TS-890 LAN : points 00 = haut (160), 8C = bas (0), milieu proportionnel (" + l0[400] + ")");
                    Check(Math.Abs(r0[0] - 14024000) < 1 && Math.Abs(r0[1] - 14124000) < 1, "TS-890 LAN : mode CENTER, étendue 100 kHz autour de 14,074 MHz (" + r0[0] + " - " + r0[1] + ")");
                }
                string dt; lock (data) dt = data.ToString(); Check(dt.IndexOf("FA00014074000;") >= 0 && dt.IndexOf("##") < 0 && dt.IndexOf("DD2") < 0, "TS-890 LAN : le CAT du poste est transmis, les messages ## et le bandscope non");
                bool bs = false; for (int i = 0; i < 40 && !bs; i++) { lock (fk.Got) bs = fk.Got.Contains("BS4") && fk.Got.Contains("BSM0"); if (!bs) Thread.Sleep(100); }
                Check(bs, "TS-890 LAN : étendue du bandscope demandée (BS3, BS4, BSM0)");
                lan.Send("FA;"); Thread.Sleep(300); bool fa; lock (fk.Got) fa = fk.Got.Contains("FA"); Check(fa, "TS-890 LAN : commande CAT envoyée par le LAN");
                lan.Close(); Check(!lan.LoggedIn, "TS-890 LAN : fermeture");

                // compagnon : rien de ce qui arrive n'est transmis (le CAT est sur le COM)
                Ts890Lan sd = new Ts890Lan("127.0.0.1", fk.Port, "f5pbg", "secret", false, false); StringBuilder d2 = new StringBuilder(); sd.Data += delegate(string t) { d2.Append(t); }; int n2 = 0; sd.Center = delegate { return 7100000; };
                sd.Scope = delegate(byte[] l, double lo, double hi) { n2++; }; sd.StartAsync();
                for (int i = 0; i < 80 && n2 < 2; i++) Thread.Sleep(100);
                Check(n2 >= 2 && d2.Length == 0, "TS-890 LAN : compagnon du COM : bandscope reçu (" + n2 + "), rien transmis au CAT");
                sd.Close();
            }
            finally { fk.Stop(); }

            // pas de plage connue : pas de balayage inventé
            Ts890Lan nf = new Ts890Lan("127.0.0.1", 1, "a", "b", false, false); int cnt = 0; nf.Scope = delegate(byte[] l, double lo, double hi) { cnt++; }; nf.Bs3 = 1; nf.Bandscope(new string('0', 1280)); Check(cnt == 0, "TS-890 LAN : mode FIXED sans bornes BSM0 : balayage ignoré");
            nf.FixLo = 14000000; nf.FixHi = 14350000; nf.Bandscope(new string('0', 1280)); Check(cnt == 1, "TS-890 LAN : mode FIXED avec bornes : balayage accepté");
            nf.Bandscope("00"); Check(cnt == 1, "TS-890 LAN : trame trop courte ignorée");
        }
        static object Got(Fake f) { return f.Got; }
    }
}
