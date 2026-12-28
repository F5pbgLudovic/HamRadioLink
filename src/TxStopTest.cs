using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace HamRadioLink
{
    // Essai automatique « un poste n'est jamais laissé en émission » : liaison fermée ou rouverte pendant l'émission, ordre d'arrêt perdu, logiciel qui disparaît ou se fige.
    public static class TxStopTest
    {
        // liaison espionnée : retient si le port a été fermé pendant l'émission, et peut perdre des ordres
        class Spy : ILink, IWrap
        {
            readonly ILink l; public ILink Inner { get { return l; } } public Func<bool> Tx; public bool TxAtClose; public int Closes, Drop, Lost; public string DropIs = "\0"; public event Action<string> Data;
            public volatile bool Mute; public volatile string Deaf;      // Mute : câble débranché, plus rien ne passe ; Deaf : cette lecture-là reste sans réponse
            public Spy(ILink l, Func<bool> tx) { this.l = l; Tx = tx; l.Data += delegate(string s) { if (Data != null && !Mute) Data(s); }; }
            public string Name { get { return l.Name; } } public int Baud { get { return l.Baud; } }
            public bool Open(out string err) { return l.Open(out err); }
            public void Close() { Closes++; if (Tx()) TxAtClose = true; l.Close(); }
            public void Send(string s) { if (Mute || (Deaf != null && s == Deaf)) return; if (Drop > 0 && s.IndexOf(DropIs, StringComparison.Ordinal) >= 0) { Drop--; Lost++; return; } l.Send(s); }
        }
        static Action<bool, string> Check;
        static void Wait(Func<bool> f, int ms) { int t = Environment.TickCount; while (unchecked(Environment.TickCount - t) < ms) { try { if (f()) return; } catch { } Thread.Sleep(10); } }
        static bool Alert(string part) { return AlertLog.All().Exists(delegate(AlertLog.Item i) { return i.Text.IndexOf(part, StringComparison.Ordinal) >= 0; }); }

        // poste simulé de chaque famille de liaison : la liaison, et l'état « en émission » vu du poste
        static Spy Make(RadioDef d)
        {
            List<string> bad = new List<string>(), seen = new List<string>(); Dictionary<string, string> S = new Dictionary<string, string>();
            if (d.Civ >= 0) { CivSim sim = new CivSim(d, bad, seen, S); return new Spy(new CivLink(new CivWireLink(sim, d.Civ, false), d.Civ), delegate { return sim.Tx; }); }
            if (d.Leg != null) { LegWireLink w = new LegWireLink(d.Leg); return new Spy(new YLegLink(w, d.Leg), delegate { return w.Tx; }); }
            if (d.Bin) { YaesuSim ys = new YaesuSim(d); return new Spy(new Y5Link(new Y5WireLink(ys)), delegate { return ys.S["tx"] == "1"; }); }
            VirtualLink vl = new VirtualLink(d); return new Spy(vl, delegate { return vl.Sim.S["tx"] == "1"; });
        }
        static Rig Open(RadioDef d, Spy l)
        {
            string err; Rig r = new Rig(); Check(r.Connect(d, l, out err), d.Key + " : connexion du poste simulé (" + err + ")"); Wait(delegate { return r.Connected && !r.Loading && (d.Find("fa") == null || r.Get("fa") != null); }, 9000); return r;
        }

        public static void Run(Action<bool, string> check, Action<string> info)
        {
            Check = check; int every0 = Rig.OffEvery, forget0 = Rig.OffForget; Rig.OffEvery = 300; Rig.OffForget = 1500; int n = 0; string only = Environment.GetEnvironmentVariable("HRL_RADIO"); string[] pt = (Environment.GetEnvironmentVariable("HRL_PART") ?? "1/1").Split('/'); int pi = int.Parse(pt[0]) - 1, pn = int.Parse(pt[1]), ix = 0;      // HRL_PART=2/3 : deuxième tiers des postes ; les serveurs sont essayés avec la dernière part
            try
            {
                foreach (RadioDef d in Radios.All())
                {
                    if (d.Tci || d.Fk == "ic7760" || Radios.IsPortable(d.Key)) continue; Ctl p = d.Find("ptt"); if (p == null || p.K != Kind.Toggle || string.IsNullOrEmpty(p.Set)) continue;
                    if (only != null ? ("," + only + ",").IndexOf("," + d.Key + ",") < 0 : Array.IndexOf(Few, d.Key) < 0) continue; if (ix++ % pn != pi) continue;
                    Radio(d, p); n++;
                }
                if (pi == pn - 1) { Icom7760(); Servers(); TciHostTest(); }
            }
            finally { Rig.OffEvery = every0; Rig.OffForget = forget0; }
            info("Arrêt de l'émission : " + n + " postes (fermeture et réouverture de la liaison en émission, ordre perdu), IC-7760, serveur de commande et serveur TCI");
        }
        static readonly string[] Long = { "ft2000", "ts2000", "k3", "ic7300", "ft817", "ft990" };      // un poste par famille de commandes : essais longs (6 s de silence)
        static readonly string[] Few = { "ft2000", "ftdx10", "ftdx5000", "ftdx101", "ts890", "ts2000", "k3", "ic7300", "ic7610", "ic718", "g90", "ft817", "ft857", "ft847", "ft1000mp", "ft990", "ft920", "ft736r" };

        static void Radio(RadioDef d, Ctl p)
        {
            // DÉCONNECTER (ou fermeture de la fenêtre, passage sur un autre poste) pendant l'émission
            Spy l = Make(d); Rig r = Open(d, l); r.Set(p, p.OnSend); Wait(delegate { return l.Tx(); }, 4000); Check(l.Tx(), d.Key + " : le poste simulé passe en émission");
            r.Disconnect(); Check(!l.TxAtClose && !l.Tx(), d.Key + " : déconnecté pendant l'émission, le poste est resté en émission");
            // ordre donné juste avant la fermeture : l'arrêt passe quand même
            l = Make(d); r = Open(d, l); r.Set(p, p.OnSend); r.Disconnect(); Check(!l.TxAtClose && !l.Tx(), d.Key + " : déconnecté juste après l'appui sur PTT, le poste est resté en émission");
            // MOX (postes qui l'ont) : même chose
            Ctl mx = d.Find("mox"); if (mx != null) { l = Make(d); r = Open(d, l); r.Set(mx, mx.OnSend); Wait(delegate { return l.Tx(); }, 4000); r.Disconnect(); Check(!l.TxAtClose && !l.Tx(), d.Key + " : déconnecté avec MOX allumé, le poste est resté en émission"); }
            // port fermé puis rouvert (Bluetooth qui ne répond plus) pendant l'émission
            string err; l = Make(d); r = Open(d, l); r.Set(p, p.OnSend); Wait(delegate { return l.Tx(); }, 4000); bool txShut = false; Check(r.ReopenLink(delegate { txShut = l.Tx(); }, out err), d.Key + " : port rouvert (" + err + ")");
            Check(!txShut && !l.TxAtClose, d.Key + " : port rouvert pendant l'émission, le poste est resté en émission");
            // l'arrêt demandé pendant que le port est fermé part à la réouverture
            r.Set(p, p.OnSend); Wait(delegate { return l.Tx() && r.Tx; }, 4000); int closes = l.Closes; l.Drop = 1000; l.DropIs = Tpl.Fill(p.Set, p.OffSend).TrimEnd(';'); r.ReopenLink(delegate { r.Set(p, p.OffSend); Thread.Sleep(80); l.Drop = 0; }, out err); Wait(delegate { return !l.Tx(); }, 3000);
            Check(l.Closes == closes + 1 && !l.Tx(), d.Key + " : arrêt demandé port fermé, jamais arrivé au poste");
            // ordre d'arrêt perdu en route : renvoyé (postes dont l'état d'émission se lit)
            if (!string.IsNullOrEmpty(p.Read))
            {
                r.Set(p, p.OnSend); Wait(delegate { return l.Tx() && r.Tx; }, 4000); l.Lost = 0; l.Drop = 1; r.Set(p, p.OffSend); Wait(delegate { return l.Lost > 0 && !l.Tx(); }, 15000);      // environ 2 s, beaucoup plus sur un PC saturé
                Check(l.Lost == 1 && !l.Tx(), d.Key + " : ordre d'arrêt perdu, jamais renvoyé (perdus " + l.Lost + ")");
            }
            if (Array.IndexOf(Long, d.Key) >= 0)
            {
                // ordre perdu et lecture de l'émission sans réponse pendant longtemps (poste occupé, PC saturé) : l'arrêt reste attendu
                if (!string.IsNullOrEmpty(p.Read))
                {
                    r.Set(p, p.OnSend); Wait(delegate { return l.Tx() && r.Tx; }, 8000); l.Deaf = p.Read; Thread.Sleep(200); l.Lost = 0; l.Drop = 1; r.Set(p, p.OffSend); Wait(delegate { return l.Lost > 0; }, 8000); Thread.Sleep(Rig.OffForget + 1500); bool on = l.Tx(); l.Deaf = null;
                    Wait(delegate { return !l.Tx(); }, 15000); Check(on && !l.Tx(), d.Key + " : ordre d'arrêt perdu et émission relue tard, jamais renvoyé (en émission avant la lecture : " + on + ")");
                }
                // câble débranché pendant l'émission, arrêt demandé entre-temps, câble rebranché : l'arrêt part dès que le poste répond
                r.Set(p, p.OnSend); Wait(delegate { return l.Tx() && r.Tx; }, 8000); l.Mute = true; Thread.Sleep(200); r.Set(p, p.OffSend); Wait(delegate { return !r.Connected; }, 20000); bool cut = !r.Connected, still = l.Tx(); Thread.Sleep(Math.Max(0, Rig.OffForget - 5000)); l.Mute = false;
                Wait(delegate { return !l.Tx(); }, 15000); Check(cut && still && !l.Tx(), d.Key + " : arrêt demandé câble débranché, jamais envoyé au retour du poste (liaison perdue " + cut + ", en émission " + still + ")"); Wait(delegate { return r.Connected && !r.Tx; }, 8000); Check(!r.Tx, d.Key + " : au retour du poste, l'émission est encore affichée");
            }
            r.Disconnect();
        }

        static void Icom7760()
        {
            string err; IC7760.Rig r = new IC7760.Rig(); r.SetPtt(true); r.Tune(); Check(!r.Ptt, "IC-7760 : PTT touché hors liaison, affiché en émission"); r.Raw((byte)0x1C, (byte)0x00, (byte)1);
            IC7760.VirtualLink l = new IC7760.VirtualLink(0xB2); int on = 0, off = 0; bool tx = false; l.Frame += delegate(byte[] f) { if (f.Length >= 8 && f[4] == 0x1C && f[5] == 0x00) tx = f[6] == 1; };
            r.Log += delegate(string s, bool sent) { if (!sent) return; string h = s.Replace(" ", ""); if (h.IndexOf("1C0001", StringComparison.Ordinal) > 0) on++; if (h.IndexOf("1C0000", StringComparison.Ordinal) > 0) off++; };
            Check(r.Connect(l, 0xB2, out err), "IC-7760 : connexion du poste virtuel"); Wait(delegate { return r.Connected; }, 5000); Thread.Sleep(400); Check(on == 0, "IC-7760 : l'ordre d'émission donné hors liaison est parti à la connexion");
            r.SetPtt(true); Wait(delegate { return tx; }, 4000); Check(tx, "IC-7760 : le poste virtuel passe en émission"); int closed = 0; bool txClose = true;
            // l'état du poste virtuel est redemandé directement, sans passer par le moteur
            r.Disconnect(); string e2; l.Open(out e2); tx = true; l.Send(IC7760.Civ.Build(0xB2, IC7760.Civ.Controller, new byte[] { 0x1C, 0x00 })); Wait(delegate { closed++; txClose = tx; return !tx; }, 2000); l.Close();
            Check(!txClose, "IC-7760 : déconnecté pendant l'émission, le poste est resté en émission"); Check(!r.Ptt, "IC-7760 : affiché en émission après la déconnexion");
        }

        static TcpClient Cl(int port, out NetworkStream ns) { TcpClient c = new TcpClient("127.0.0.1", port); ns = c.GetStream(); return c; }
        static string Ask(NetworkStream ns, string cmd) { return SelfTest.CmdAsk(ns, cmd, true); }
        static void Servers()
        {
            RadioDef d = Radios.ByKey("ftdx10"); Spy l = Make(d); Rig r = Open(d, l); int lost0 = CmdServer.LostMs, silent0 = CmdServer.SilentMs; CmdServer.LostMs = 700; CmdServer.SilentMs = 1500; AlertLog.Clear();
            try
            {
                CmdServer s = new CmdServer(r, 0, false); NetworkStream n, n2; TcpClient c = Cl(s.Port, out n), c2;
                Check(Ask(n, "set button-select TX 1") == "OK", "Serveur : TX 1"); Wait(delegate { return l.Tx() && r.Tx; }, 4000); Check(l.Tx(), "Serveur : le poste émet"); c.Close();
                Wait(delegate { return !l.Tx(); }, 5000); Check(!l.Tx(), "Serveur : logiciel disparu pendant l'émission, le poste émet toujours"); Check(Alert("s'est déconnecté"), "Serveur : logiciel disparu, aucune alerte gardée");
                // un logiciel qui ouvre une connexion par ordre : l'émission n'est pas coupée entre deux
                c = Cl(s.Port, out n); Ask(n, "set button-select TX 1"); Wait(delegate { return l.Tx() && r.Tx; }, 4000); c.Close(); Thread.Sleep(120); bool cut = false;
                for (int i = 0; i < 5; i++) { c2 = Cl(s.Port, out n2); Ask(n2, "get frequency"); Thread.Sleep(320); c2.Close(); if (!l.Tx()) cut = true; Thread.Sleep(60); }
                Check(!cut, "Serveur : logiciel revenu tout de suite, émission coupée à tort"); c = Cl(s.Port, out n); Check(Ask(n, "set button-select TX 0") == "OK", "Serveur : TX 0"); Wait(delegate { return !l.Tx(); }, 4000); Check(!l.Tx(), "Serveur : fin d'émission");
                // un autre client qui s'en va ne coupe rien ; celui qui émet parle toujours
                Ask(n, "set button-select TX 1"); Wait(delegate { return l.Tx() && r.Tx; }, 4000); c2 = Cl(s.Port, out n2); Ask(n2, "get radio"); c2.Close(); cut = false; for (int i = 0; i < 12; i++) { Ask(n, "get button-select TX"); Thread.Sleep(180); if (!l.Tx()) cut = true; }
                Check(!cut, "Serveur : émission coupée alors que le logiciel est toujours là");
                // le logiciel qui émet se fige : il reste relié mais ne dit plus rien
                Wait(delegate { return !l.Tx(); }, 5000); Check(!l.Tx(), "Serveur : logiciel figé pendant l'émission, le poste émet toujours"); Check(Alert("ne dit plus rien"), "Serveur : logiciel figé, aucune alerte gardée");
                // poste en cours de réinitialisation : tout est refusé, sauf l'arrêt
                Ask(n, "set button-select TX 1"); Wait(delegate { return l.Tx() && r.Tx; }, 4000); r.Reiniting = true; Check(Ask(n, "set frequency-hz 7074000") == "ERROR" && Ask(n, "set button-select TX 1") == "ERROR", "Serveur : ordre accepté alors que le poste n'est pas joignable");
                Check(Ask(n, "set button-select TX 0") == "OK", "Serveur : arrêt refusé parce que le poste n'est pas joignable"); r.Reiniting = false; Wait(delegate { return !l.Tx(); }, 4000); Check(!l.Tx(), "Serveur : l'arrêt donné poste non joignable n'est jamais parti");
                // page web qui vise le port de commande
                c2 = Cl(s.Port, out n2); byte[] web = Encoding.UTF8.GetBytes("POST / HTTP/1.1\r\nHost: 127.0.0.1\r\n\r\nset button-select TX 1\r"); n2.Write(web, 0, web.Length); n2.ReadTimeout = 3000; int got = -1; try { got = n2.Read(new byte[16], 0, 16); } catch { } Thread.Sleep(200); c2.Close();
                Check(got <= 0 && !l.Tx(), "Serveur : requête d'un navigateur acceptée (" + got + ")");
                // serveur arrêté pendant l'émission (case décochée, programme fermé)
                Ask(n, "set button-select TX 1"); Wait(delegate { return l.Tx() && r.Tx; }, 4000); s.Dispose(); Wait(delegate { return !l.Tx(); }, 3000); Check(!l.Tx(), "Serveur arrêté pendant l'émission : le poste émet toujours"); c.Close();
                // autre poste choisi pendant l'émission : l'arrêt va à celui qui émet
                RadioDef d2 = Radios.ByKey("ft891"); Spy l2 = Make(d2); Rig r2 = Open(d2, l2), cur = r; s = new CmdServer(delegate { return cur; }, 0, false); c = Cl(s.Port, out n); Ask(n, "set button-select TX 1"); Wait(delegate { return l.Tx() && r.Tx; }, 4000);
                cur = r2; Ask(n, "set button-select TX 0"); Wait(delegate { return !l.Tx(); }, 4000); Check(!l.Tx() && !l2.Tx(), "Serveur : autre poste choisi pendant l'émission, le premier émet toujours"); c.Close(); s.Dispose(); r2.Disconnect();
            }
            finally { CmdServer.LostMs = lost0; CmdServer.SilentMs = silent0; r.Disconnect(); }
        }

        static int FreePort() { TcpListener t = new TcpListener(IPAddress.Loopback, 0); t.Start(); int p = ((IPEndPoint)t.LocalEndpoint).Port; t.Stop(); return p; }
        static void TciHostTest()
        {
            string err; RadioDef d = Radios.ByKey("ftdx10"), d2 = Radios.ByKey("ft891"); Spy l = Make(d), l2 = Make(d2); Rig r = Open(d, l), r2 = Open(d2, l2), cur = r;
            TciHost h = new TciHost(delegate { return cur; }, FreePort(), false); h.Start();
            try
            {
                TciLink c = new TciLink("127.0.0.1", h.Port); Check(c.Open(out err), "TCI : client relié (" + err + ")"); c.Send("trx:0,true;"); Wait(delegate { return l.Tx() && r.Tx; }, 5000); Check(l.Tx(), "TCI : le poste émet"); c.Close();
                Wait(delegate { return !l.Tx(); }, 5000); Check(!l.Tx(), "TCI : logiciel disparu pendant l'émission, le poste émet toujours");
                c = new TciLink("127.0.0.1", h.Port); c.Open(out err); c.Send("trx:0,true;"); Wait(delegate { return l.Tx() && r.Tx; }, 5000); r.Reiniting = true; c.Send("trx:0,false;"); Thread.Sleep(300); r.Reiniting = false; Wait(delegate { return !l.Tx(); }, 4000);
                Check(!l.Tx(), "TCI : arrêt refusé parce que le poste n'était pas joignable");
                c.Send("trx:0,true;"); Wait(delegate { return l.Tx() && r.Tx; }, 5000); cur = r2; c.Send("trx:0,false;"); Wait(delegate { return !l.Tx(); }, 4000); Check(!l.Tx() && !l2.Tx(), "TCI : autre poste choisi pendant l'émission, le premier émet toujours");
                cur = r; h.AllowPtt = false; c.Send("trx:0,true;"); Thread.Sleep(500); Check(!l.Tx(), "TCI : émission non autorisée, le poste émet"); h.AllowPtt = true;
                c.Send("trx:0,true;"); Wait(delegate { return l.Tx() && r.Tx; }, 5000); h.AllowPtt = false; c.Send("trx:0,false;"); Wait(delegate { return !l.Tx(); }, 4000); Check(!l.Tx(), "TCI : autorisation retirée pendant l'émission, arrêt refusé"); c.Close();
                string here = "127.0.0.1:" + h.Port;
                Check(NetUtil.Foreign("https://exemple.org", here) && NetUtil.Foreign("http://www.exemple.org:8080", here), "TCI : page web étrangère acceptée");
                Check(!NetUtil.Foreign(null, here) && !NetUtil.Foreign("null", here) && !NetUtil.Foreign("file://", here) && !NetUtil.Foreign("http://localhost:3000", here) && !NetUtil.Foreign("http://127.0.0.1", here) && !NetUtil.Foreign("http://10.0.0.5:8073", here) && !NetUtil.Foreign("http://shack-pc", here) && !NetUtil.Foreign("http://" + here, here), "TCI : logiciel ou page du réseau local refusé");
            }
            finally { h.Dispose(); r.Disconnect(); r2.Disconnect(); }
        }
    }
}
