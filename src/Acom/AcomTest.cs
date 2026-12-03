using System;
using System.Collections.Generic;
using System.Threading;

namespace HamRadioLink
{
    // Essais de l'amplificateur ACOM (HRL_ONLY=acom) : trames, somme de controle, decodage, commandes, defauts, aller-retour complet avec l'ampli simule.
    public static class AcomTest
    {
        static bool Wait(Func<bool> c, int ms) { DateTime t = DateTime.UtcNow.AddMilliseconds(ms); while (DateTime.UtcNow < t) { if (c()) return true; Thread.Sleep(40); } return c(); }
        static bool Same(byte[] a, params int[] b) { if (a.Length != b.Length) return false; for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false; return true; }

        public static void Run(Action<bool, string> check)
        {
            check(AmpGuard.Level(509, 500, 10, 50) == 0 && AmpGuard.Level(511, 500, 10, 50) == 1 && AmpGuard.Level(549, 500, 10, 50) == 1 && AmpGuard.Level(550, 500, 10, 50) == 2 && AmpGuard.Level(100, 500, 10, 50) == 0, "ampli : securite, seuils Pmax+10 et Pmax+50");
            check(AmpGuard.StepUnits("watt", 5, 100, 100) == 1 && AmpGuard.StepUnits("pct", 0, 255, 100) == 1 && AmpGuard.StepUnits("pct", 0, 255, 5000) == 1, "ampli : securite, pas de 1 unite");
            check(AcomModel.All.Length == 6 && AcomModel.ByKey("ACOM500S").PMax == 500 && AcomModel.ByKey("ACOM500S").PMaxFt8 == 100 && AcomModel.ById(2).Key == "ACOM1200S" && AcomModel.ById(6).FwdMax == 1400 && AcomModel.ById(5).RflRed == 228, "ampli : tableau des 6 modeles");
            AcomCfg.Scope("zz1", "Poste 1", delegate { AcomCfg.Type = "ACOM1200S"; AcomCfg.Com = "COM77"; AcomCfg.GuardOn = true; AcomCfg.PMax = 900; });
            check(AcomCfg.Scope("zz1", "Poste 1", delegate { return AcomCfg.Type == "ACOM1200S" && AcomCfg.Com == "COM77" && AcomCfg.GuardOn && AcomCfg.PMax == 900; })
               && AcomCfg.Scope("zz2", "Poste 2", delegate { return AcomCfg.Type == "none" && AcomCfg.Com == "" && !AcomCfg.GuardOn && !AcomCfg.Enabled; })
               && AcomCfg.Prof == "", "ampli : un ampli par poste, reglages independants");
            check(AcomCfg.Scope("zz1", "Poste 1", delegate { return AcomCfg.Type == "ACOM1200S" ? AcomModel.ByKey(AcomCfg.Type).PMax : 0; }) == 1000 && AcomHub.LinkOf("zz1") == null && AcomHub.LinkOf("zz2") == null, "ampli : modele et liaison par poste");
            AcomCfg.Scope("zz1", "Poste 1", delegate { AcomCfg.Type = ""; AcomCfg.Com = ""; AcomCfg.GuardOn = false; AcomCfg.PMax = 500; });
            AcomHub.Rigs = new List<string[]> { new string[] { "zz1", "Poste 1" }, new string[] { "zz2", "Poste 2" } };
            AcomCfg.Scope("zz1", "Poste 1", delegate { AcomCfg.Type = "ACOM500S"; AcomCfg.Com = "COM88"; });
            AcomCfg.Scope("zz2", "Poste 2", delegate { AcomCfg.Type = "ACOM500S"; AcomCfg.Com = "COM88"; });
            check(AcomHub.ConfiguredElsewhere("zz2", "COM88") == "Poste 1" && AcomHub.ConfiguredElsewhere("zz1", "COM88") == "Poste 2" && AcomHub.ConfiguredElsewhere("zz2", "COM89") == null && AcomHub.ConfiguredElsewhere("zz2", AcomLink.SimName) == null, "ampli : meme ampli et meme port sur deux postes signale");
            check(AcomHub.UsedElsewhere("zz2", "COM88") == null && AcomHub.UsedElsewhere("zz2", AcomLink.SimName) == null, "ampli : port libre, pas de conflit");
            AcomHub.Rigs = new List<string[]> { new string[] { "zz1", "Poste 1" }, new string[] { "zz2", "Poste 2" } };
            AcomCfg.Scope("zz1", "Poste 1", delegate { AcomCfg.Type = "ACOM500S"; AcomCfg.Com = "COM88"; }); AcomCfg.Scope("zz2", "Poste 2", delegate { AcomCfg.Type = "ACOM500S"; AcomCfg.Com = "COM88"; });
            List<string> tk = AcomHub.TakeOver("zz2", "COM88");
            check(tk.Count == 1 && tk[0] == "Poste 1" && AcomCfg.Scope("zz1", "Poste 1", delegate { return AcomCfg.Type == "none"; }) && AcomCfg.Scope("zz2", "Poste 2", delegate { return AcomCfg.Type == "ACOM500S"; }) && AcomHub.TakeOver("zz2", "COM88").Count == 0, "ampli : le meme ampli choisi sur un autre poste le desactive sur le precedent");
            AcomCfg.Scope("zz1", "Poste 1", delegate { AcomCfg.Type = ""; AcomCfg.Com = ""; }); AcomCfg.Scope("zz2", "Poste 2", delegate { AcomCfg.Type = ""; AcomCfg.Com = ""; }); AcomHub.Rigs = new List<string[]>();
            AcomCfg.Scope("zz1", "Poste 1", delegate { AcomCfg.Type = ""; AcomCfg.Com = ""; }); AcomCfg.Scope("zz2", "Poste 2", delegate { AcomCfg.Type = ""; AcomCfg.Com = ""; }); AcomHub.Rigs = new List<string[]>();
            check(AmpGuard.BandId(14074000) == 5 && AmpGuard.BandId(7100000) == 3 && AmpGuard.BandId(5357000) == 3 && AmpGuard.BandId(1840000) == 1 && AmpGuard.BandId(28500000) == 9 && AmpGuard.BandId(50313000) == 10 && AmpGuard.BandId(12000000) == 0 && AmpGuard.BandId(29699000) == 9, "ampli : numero de bande d'apres la frequence du poste");
            check(AmpGuard.Half(80, 5) == 40 && AmpGuard.Half(6, 5) == 5, "ampli : securite, moitie de la puissance");
            // --- trames et somme de controle
            byte[] r = AcomProto.CmdRequestMessage(AcomProto.MsgHw);
            check(Same(r, 0x55, 0x81, 0x08, 1, 0, 0x11, 0, 0x10), "ampli ACOM : trame de demande d'identification 55 81 08 01 00 11 00 10");
            check(AcomProto.ChecksumOk(r), "ampli ACOM : somme de controle exacte");
            r[3] ^= 1; check(!AcomProto.ChecksumOk(r), "ampli ACOM : somme de controle fausse refusee");
            check(Same(AcomProto.CmdTelemetryOn(), 0x55, 0x92, 0x04, 0x15), "ampli ACOM : telemetrie automatique 55 92 04 15");
            check(Same(AcomProto.CmdPowerOff(), 0x55, 0x81, 0x08, 2, 0, 10, 0, 256 - ((0x55 + 0x81 + 8 + 2 + 10) & 255)), "ampli ACOM : extinction (mode 10)");
            check(Same(AcomProto.CmdOperate(), 0x55, 0x81, 0x08, 2, 0, 6, 0, 256 - ((0x55 + 0x81 + 8 + 2 + 6) & 255)), "ampli ACOM : passage en marche (mode 6)");
            check(Same(AcomProto.CmdStandby(), 0x55, 0x81, 0x08, 2, 0, 5, 0, 256 - ((0x55 + 0x81 + 8 + 2 + 5) & 255)), "ampli ACOM : passage en veille (mode 5)");
            check(AcomProto.CmdNextBand()[5] == 128 && AcomProto.CmdNextBand()[3] == 9 && AcomProto.CmdPrevBand()[5] == 64, "ampli ACOM : bande suivante 128, precedente 64");
            check(AcomProto.CmdAck(0x2F).Length == 5 && AcomProto.CmdAck(0x2F)[1] == 0x86 && AcomProto.ChecksumOk(AcomProto.CmdAck(0x2F)), "ampli ACOM : acquittement d'un message");
            byte[] sb = AcomProto.CmdSetBand(7); check(sb[3] == 9 && sb[5] == 7 && AcomProto.ChecksumOk(sb), "ampli ACOM : choix de la bande");

            // --- decoupage du flux
            AcomProto.Parser pa = new AcomProto.Parser(); byte[] f1 = AcomProto.CmdAck(1), f2 = AcomProto.CmdAck(2);
            List<byte[]> got = pa.Feed(new byte[] { 0x00, 0x13, 0x55 }, 3); check(got.Count == 0, "ampli ACOM : octets parasites et debut de trame gardes");
            got = pa.Feed(new byte[] { f1[1], f1[2], f1[3], f1[4] }, 4); check(got.Count == 1 && got[0][3] == 1, "ampli ACOM : trame coupee en deux reconstituee");
            byte[] two = new byte[f1.Length + f2.Length]; f1.CopyTo(two, 0); f2.CopyTo(two, f1.Length); got = pa.Feed(two, two.Length); check(got.Count == 2 && got[1][3] == 2, "ampli ACOM : deux trames dans un meme paquet");
            byte[] bad = (byte[])f1.Clone(); bad[bad.Length - 1] ^= 0x55; byte[] mix = new byte[bad.Length + f2.Length]; bad.CopyTo(mix, 0); f2.CopyTo(mix, bad.Length); got = pa.Feed(mix, mix.Length); check(got.Count == 1 && got[0][3] == 2, "ampli ACOM : trame a somme fausse ignoree, la suivante est lue");

            // --- decodage de la telemetrie (trame de l'ampli simule)
            AcomSimPort sim0 = new AcomSimPort(); sim0.Mode = 6; sim0.ForceTx = true; sim0.AutoTx = false; byte[] stf = null; sim0.Received += delegate(byte[] d) { if (d[1] == AcomProto.MsgState) stf = d; };
            string er; sim0.Open("X", out er); sim0.Write(AcomProto.CmdTelemetryOn()); Wait(delegate { return stf != null; }, 2000); sim0.Close();
            AcomState st = AcomProto.DecodeState(stf);
            check(st != null && st.Mode == 7 && st.Tx && Math.Abs(st.ForwardPowerW - 462) < 0.5 && Math.Abs(st.ReflectedPowerW - 9) < 0.5 && Math.Abs(st.Swr - 1.18) < 0.001, "ampli ACOM : puissances et ROS decodes (462 W, 9 W, 1,18)");
            check(st != null && Math.Abs(st.Pam1TempC - 40.85) < 0.01 && Math.Abs(st.Vcc26V - 27.0) < 0.001 && Math.Abs(st.Vcc5V - 5.3) < 0.001 && st.CarrierKhz == 28500 && Math.Abs(st.Id1A - 15.6) < 0.001, "ampli ACOM : temperature, tensions, courant et frequence decodes");
            check(st != null && st.Fault == null && st.FaultCode == 255 && st.ClockSeconds > 900000, "ampli ACOM : pas de defaut (255), horloge de fonctionnement");
            check(AcomProto.DecodeState(new byte[10]) == null && AcomProto.DecodeBand(new byte[5]) == null && AcomProto.DecodeHw(new byte[5]) == null, "ampli ACOM : trames trop courtes refusees");

            // --- defauts
            check(AcomProto.FaultCount == 144, "ampli ACOM : 144 codes de defaut");
            check(AcomProto.Fault(7).Text == "EXCESSIVE DRIVE POWER" && AcomProto.Fault(7).Severity == 2 && AcomProto.Fault(34).Text.Contains("SHOULD BE ZERO"), "ampli ACOM : textes et gravites des defauts");
            check(AcomProto.Fault(250).Text.StartsWith("DEFAUT"), "ampli ACOM : code de defaut inconnu");

            // --- aller-retour complet : connexion, identification, telemetrie, commandes, extinction
            AcomSimPort sp = new AcomSimPort(); sp.AutoTx = false; AcomLink l = new AcomLink(sp); l.PortName = AcomLink.SimName;
            check(l.Connect(), "ampli ACOM : ouverture du port simule");
            check(Wait(delegate { return l.Connected; }, 3000), "ampli ACOM : identification de l'ampli (connecte)");
            check(l.Hw != null && l.Hw.Model == AcomProto.Model500S && l.Hw.Serial == "SIM000500S01" && l.Hw.Firmware == "1.7", "ampli ACOM : modele 500S, numero de serie, micrologiciel");
            check(Wait(delegate { return l.State != null; }, 3000), "ampli ACOM : telemetrie recue");
            check(l.State != null && l.State.Standby && !l.State.Operate, "ampli ACOM : demarre en veille");
            check(Wait(delegate { return l.Band != null; }, 3000) && l.Band.Low1 == 28000 && l.Band.High1 == 29700, "ampli ACOM : bande 28000 - 29700 kHz");
            l.Operate(); check(Wait(delegate { return l.State != null && l.State.Mode == 6; }, 3000), "ampli ACOM : OPR (mode 6)");
            sp.ForceTx = true; check(Wait(delegate { return l.State != null && l.State.Tx && l.State.ForwardPowerW > 400; }, 3000), "ampli ACOM : emission, puissance directe mesuree");
            sp.ForceTx = false;
            int b0 = l.Band != null ? l.Band.BandNumber : 0; l.BandDown(); check(Wait(delegate { return l.Band != null && l.Band.BandNumber == b0 - 1; }, 3000), "ampli ACOM : bande precedente");
            l.BandUp(); check(Wait(delegate { return l.Band != null && l.Band.BandNumber == b0; }, 3000), "ampli ACOM : bande suivante");
            l.Standby(); check(Wait(delegate { return l.State != null && l.State.Mode == 5; }, 3000), "ampli ACOM : retour en veille");
            l.PowerOff(); check(Wait(delegate { return l.ShuttingDown || !l.Connected; }, 3000), "ampli ACOM : arret en cours");
            check(Wait(delegate { return !l.Connected; }, 15000), "ampli ACOM : ampli eteint, liaison fermee");
            l.Disconnect();
            // port absent : echec propre
            AcomLink bad2 = AcomLink.Create("COM_INEXISTANT_99"); bad2.Connect();
            check(Wait(delegate { return !bad2.Connecting; }, 8000) && !bad2.Connected && bad2.Status.Contains("COM_INEXISTANT_99"), "ampli ACOM : port absent refuse avec un message");
            // le port serie ne bloque jamais l'appelant (ouverture, ecriture et fermeture lentes)
            SlowPort slow = new SlowPort(); slow.OpenMs = 1500; slow.CloseMs = 1500; slow.WriteMs = 1500; AcomLink ls = new AcomLink(slow); ls.PortName = "LENT";
            DateTime t0 = DateTime.UtcNow; bool started = ls.Connect(); double d1 = (DateTime.UtcNow - t0).TotalMilliseconds;
            check(started && d1 < 300 && ls.Connecting, "ampli ACOM : connexion lancee sans attendre l'ouverture du port (" + (int)d1 + " ms)");
            t0 = DateTime.UtcNow; ls.Disconnect(); double d2 = (DateTime.UtcNow - t0).TotalMilliseconds;
            check(d2 < 300 && !ls.Connecting && !ls.Connected, "ampli ACOM : deconnexion sans attendre la fermeture du port (" + (int)d2 + " ms)");
            Thread.Sleep(4200); check(!slow.IsOpen, "ampli ACOM : port ferme en arriere-plan apres une deconnexion pendant l'ouverture");
            SlowPort sw = new SlowPort(); sw.WriteMs = 1500; AcomLink lw = new AcomLink(sw); lw.PortName = "LENT2"; lw.Connect(); Thread.Sleep(200);
            t0 = DateTime.UtcNow; for (int i = 0; i < 5; i++) lw.Operate(); lw.BandUp(); lw.PowerOff(); double d3 = (DateTime.UtcNow - t0).TotalMilliseconds;
            check(d3 < 300, "ampli ACOM : commandes sans attendre l'ecriture sur le port (" + (int)d3 + " ms)"); lw.Disconnect();
            // pas de reponse : delai de 5 s
            AcomLink mute = new AcomLink(new MutePort()); mute.PortName = "MUET"; check(mute.Connect(), "ampli ACOM : port muet ouvert");
            check(Wait(delegate { return !mute.Connecting; }, 16000) && !mute.Connected && mute.Status.Contains("Pas de r"), "ampli ACOM : delai de reponse depasse");
        }

        // ports volontairement lents : l'interface ne doit jamais attendre apres le port serie
        class SlowPort : IAcomPort
        {
            public event Action<byte[]> Received; bool open; public int OpenMs, CloseMs, WriteMs; public bool IsOpen { get { return open; } }
            public bool Open(string n, out string e) { Thread.Sleep(OpenMs); e = null; open = true; return true; }
            public void Close() { Thread.Sleep(CloseMs); open = false; }
            public void Write(byte[] d) { Thread.Sleep(WriteMs); }
        }

        class MutePort : IAcomPort
        {
            public event Action<byte[]> Received; bool open; public bool IsOpen { get { return open; } }
            public bool Open(string n, out string e) { e = null; open = true; return true; }
            public void Close() { open = false; }
            public void Write(byte[] d) { }
        }
    }
}
