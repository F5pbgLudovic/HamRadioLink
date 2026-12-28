using System;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace HamRadioLink
{
    // Essais de l'ampli IC-PW2 (HRL_ONLY=pw2) : trames, connexion chiffree (verifiee avec une vraie cle RSA locale), decodage, autorisations, aller-retour complet avec l'ampli simule.
    public static class Pw2Test
    {
        static bool Wait(Func<bool> c, int ms) { DateTime t = DateTime.UtcNow.AddMilliseconds(ms); while (DateTime.UtcNow < t) { if (c()) return true; Thread.Sleep(40); } return c(); }
        public static void Run(Action<bool, string> check)
        {
            byte[] f = Pw2Proto.Frame(2, new byte[] { 1, 0, 11 }, 258); int ch;
            check(f.Length == 19 && f[0] == 0x44 && f[3] == 0x99 && f[5] == 2 && f[9] == 3 && f[10] == 1 && f[11] == 2 && Pw2Proto.ParseHeader(f, out ch) == 3 && ch == 2, "pw2 : trame (en-tete 16 octets, voie, longueur, sequence)");
            byte[] bad = (byte[])f.Clone(); bad[0] = 0; check(Pw2Proto.ParseHeader(bad, out ch) < 0, "pw2 : en-tete invalide refuse");
            // connexion : on fabrique la question de l'ampli avec une cle RSA locale, puis on dechiffre la reponse
            using (RSACryptoServiceProvider rsa = new RSACryptoServiceProvider(1024))
            {
                RSAParameters pub = rsa.ExportParameters(false); byte[] q = new byte[250]; q[0] = 1; for (int i = 0; i < 108; i++) q[4 + i] = (byte)(i * 7 + 3);
                Array.Copy(pub.Modulus, 0, q, 112, 128); byte[] e = new byte[3]; Array.Copy(pub.Exponent, 0, e, 3 - pub.Exponent.Length, pub.Exponent.Length); Array.Copy(e, 0, q, 240, 3);
                byte[] body = Pw2Proto.LoginBody("F5PBG", "secret", q);
                byte[] dig = rsa.Decrypt(sub(body, 20, 128), false);
                byte[] all = new byte[128]; Array.Copy(q, 4, all, 0, 108); all[108] = 0x34; all[109] = 0x31; all[110] = 0x30; all[111] = 0x39; byte[] pf = Encoding.ASCII.GetBytes("secret".PadRight(16)); Array.Copy(pf, 0, all, 112, 16);
                byte[] want; using (SHA256 sha = SHA256.Create()) want = sha.ComputeHash(all);
                check(body.Length == 148 && body[0] == 2 && Encoding.ASCII.GetString(body, 4, 16) == "F5PBG           " && Convert.ToBase64String(dig) == Convert.ToBase64String(want), "pw2 : reponse de connexion (SHA-256 du jeton + 4109 + mot de passe, chiffre RSA)");
            }
            check(Pw2Proto.CheckCredential("x", "") != null && Pw2Proto.CheckCredential("x", "01234567890123456") != null && Pw2Proto.CheckCredential("x", "abc") == null && Pw2Proto.CheckCredential("x", "é") != null, "pw2 : identifiant / mot de passe 1 a 16 caracteres ASCII");
            // decodage d'un corps produit par le simulateur, valeurs connues
            Pw2Sim sim = new Pw2Sim(new Pw2Link()); sim.Oper = true; sim.ForceTx = true; sim.Input = 2; sim.Ant[1] = 4; sim.Tx1k = true; sim.TunerOn = true;
            Pw2State s = Pw2Proto.Decode(sim.Body());
            check(s != null && s.Power == "on" && s.Operate && s.Tx && s.Input == 2 && s.Ant[1] == 4 && s.Ant[0] == 1 && s.TunerOn && !s.Tuning && s.Level == "1k" && Math.Abs(s.FreqMHz[1] - 7.1) < 1e-9 && s.Band == "40 m", "pw2 : decodage etat (entree, antenne, accordeur, niveau, bande)");
            check(s.Bars && s.OutW >= 900 && s.OutW <= 1100 && s.PaA >= 26 && s.PaA <= 29 && s.PaV >= 50 && s.PaV <= 52 && s.Swr >= 1.4 && s.Swr <= 1.7 && s.Temp == 28 && s.Humidity == 40 && s.Clock.Length == 8, "pw2 : vumetres, 1 kW ~ 960-1000 W, air entrant 28 C / 40 %");
            sim.ForceTx = false; sim.AutoTx = false; sim.Tx1k = false; s = Pw2Proto.Decode(sim.Body());
            check(!s.Tx && s.TxKnown && s.OutW == 0 && s.Swr < 0 && s.Level == "500", "pw2 : en reception, rien de converti en watts ni en ROS");
            sim.On = false; s = Pw2Proto.Decode(sim.Body()); check(s.Power == "off" && s.Input == 0, "pw2 : ampli eteint");
            check(Pw2Proto.Decode(new byte[10]) == null, "pw2 : trame tronquee refusee");
            // autorisations
            Pw2State rx = new Pw2State(); rx.Power = "on"; rx.TxKnown = true; rx.Tx = false; rx.Input = 1;
            check(Pw2Proto.BlockReason(rx, true, 0.1, "input", "", 0) == null && Pw2Proto.BlockReason(rx, false, 0.1, "input", "", 0) != null && Pw2Proto.BlockReason(rx, true, 1.0, "input", "", 0) != null, "pw2 : commande refusee sans liaison ou sans etat recent");
            rx.Tx = true; check(Pw2Proto.BlockReason(rx, true, 0.1, "antenna", "", 0) != null && Pw2Proto.BlockReason(rx, true, 0.1, "operate", "stby", 0) == null, "pw2 : rien en emission, sauf repasser en veille");
            rx.Tx = false; rx.Protection = true; check(Pw2Proto.BlockReason(rx, true, 0.1, "input", "", 0) != null, "pw2 : rien si la protection est active");
            rx.Protection = false; check(Pw2Proto.BlockReason(rx, true, 0.1, "level", "1k", 0) != null && Pw2Proto.BlockReason(rx, true, 0.1, "level", "1k", 230) == null && Pw2Proto.BlockReason(rx, true, 0.1, "level", "500", 0) == null, "pw2 : 1 kW seulement avec une alimentation 180-264 V declaree");

            // aller-retour complet avec l'ampli simule
            Pw2Link l = new Pw2Link(); l.Host = Pw2Link.SimName; l.MainsV = 0; l.Connect();
            check(Wait(delegate { return l.Connected && l.State != null && l.State.Power == "on"; }, 4000), "pw2 : connexion a l'ampli simule");
            if (!l.Connected) return;
            l.Sim.AutoTx = false;
            l.Command("operate", "oper", 0); check(Wait(delegate { return l.State.Operate; }, 4000), "pw2 : OPERATE (touche 2, accuse immediat)");
            l.Command("tuner", "off", 0); check(Wait(delegate { return !l.State.TunerOn; }, 4000), "pw2 : accordeur en bypass (touche 1, accuse puis evenement 2)");
            l.Command("input", "", 2); check(Wait(delegate { return l.State.Input == 2; }, 4000), "pw2 : entree 2 (touche 5)");
            l.Command("antenna", "", 5); check(Wait(delegate { return l.State.Ant[1] == 5 && l.State.Input == 2; }, 4000), "pw2 : antenne 5 de l'entree 2 (touche 20)");
            l.Command("level", "1k", 0); Thread.Sleep(900); check(l.State.Level == "500" && l.LastResult.Contains("1 kW"), "pw2 : 1 kW refuse sans alimentation declaree");
            l.MainsV = 230; l.Command("level", "1k", 0); check(Wait(delegate { return l.State.Level == "1k"; }, 4000), "pw2 : niveau 1 kW (toucher a l'ecran) avec alimentation declaree");
            l.Command("tune", "", 0); check(Wait(delegate { return l.State.Tuning; }, 5000) && Wait(delegate { return !l.State.Tuning && l.State.TunerOn; }, 8000), "pw2 : TUNE (appui long) puis accordeur actif");
            l.Sim.ForceTx = true; Thread.Sleep(500); check(l.State.Tx, "pw2 : emission vue");
            l.Command("antenna", "", 2); Thread.Sleep(900); check(l.State.Ant[1] == 5 && l.LastResult.Contains("réception"), "pw2 : commande refusee en emission");
            l.Sim.ForceTx = false; Thread.Sleep(400);
            l.Command("power", "off", 0); check(Wait(delegate { return l.State != null && l.State.Power == "off"; }, 4000), "pw2 : arret de l'ampli");
            l.Command("power", "on", 0); check(Wait(delegate { return l.State != null && l.State.Power == "on"; }, 4000), "pw2 : mise sous tension");
            check(!Pw2Hub.GiveUp(l.Status), "pw2 : liaison perdue ou pas encore prete, on insiste (" + l.Status + ")"); l.Disconnect(); check(!l.Connected, "pw2 : deconnexion");
            check(Pw2Hub.GiveUp(l.Status) && Pw2Hub.GiveUp("Une autre application a pris la main sur l'ampli.") && Pw2Hub.GiveUp("L'ampli refuse l'identifiant ou le mot de passe."), "pw2 : deconnecte par l'operateur, pris par un autre programme ou compte refuse, on n'insiste pas"); check(!Pw2Hub.GiveUp("Pas de réponse de l'ampli à 192.0.2.1:50010") && !Pw2Hub.GiveUp("Liaison coupée : essai"), "pw2 : ampli muet ou liaison coupee, on insiste");
        }
        static byte[] sub(byte[] b, int o, int n) { byte[] r = new byte[n]; Array.Copy(b, o, r, 0, n); return r; }
    }
}
