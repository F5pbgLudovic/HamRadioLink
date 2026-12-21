using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace HamRadioLink
{
    // Ampli Icom IC-PW2 par son reseau local (TCP 50200) : trames, connexion, decodage de l'affichage de l'ampli.
    // Le protocole n'est pas documente par le constructeur : il est reconstitue d'apres les observations d'un projet libre (licence MIT, sans code d'Icom).
    public class Pw2State
    {
        public string Power;                       // "on", "off" ou null (inconnu)
        public bool Operate, Protection, Tx, TxKnown, TunerOn, Tuning;
        public int Input;                          // 1 ou 2, 0 = inconnu
        public int[] Ant = new int[2];             // antenne allumee par entree (1 a 6, 0 = inconnue)
        public double[] FreqMHz = new double[] { -1, -1 };
        public string Band = "", Level = "", Clock = "";       // Level : "500" ou "1k"
        public double Temp = double.NaN, Humidity = double.NaN;   // air entrant (degres C, %)
        public bool Bars;                          // l'ampli affiche ses vumetres en barres (les seuls lus)
        public int[] Raw = new int[] { -1, -1, -1, -1, -1, -1 };  // segments allumes : Po, ALC, SWR, Id, Vd, Temp (-1 = non affiche)
        public double OutW = -1, PaA = -1, PaV = -1, Swr = -1;    // estimations d'apres l'echelle de l'afficheur (-1 = inconnu)
        public string Atu { get { return Tuning ? "tune" : (TunerOn ? "on" : "off"); } }
        public int TxAnt { get { return Input >= 1 && Input <= 2 ? Ant[Input - 1] : 0; } }
    }

    public static class Pw2Proto
    {
        public const int Port = 50200, MaxBody = 2 * 1024 * 1024;
        public static readonly byte[] Magic = { 0x44, 0x11, 0x00, 0x99 };
        public static readonly int[] Segments = { 83, 84, 83, 83, 35, 35 };            // Po, ALC, SWR, Id, Vd, Temp
        public static readonly string[] MeterNames = { "Po", "ALC", "SWR", "Id", "Vd", "Temp" };
        static readonly double[][] PoScale = { new double[] { 0, 0 }, new double[] { 21, 100 }, new double[] { 41, 250 }, new double[] { 55, 500 }, new double[] { 69, 1000 }, new double[] { 83, 1500 } };
        static readonly double[][] IdScale = { new double[] { 0, 0 }, new double[] { 16, 10 }, new double[] { 32, 20 }, new double[] { 48, 30 }, new double[] { 64, 40 }, new double[] { 80, 50 } };
        static readonly double[][] SwrScale = { new double[] { 1, 1.1 }, new double[] { 10, 1.5 }, new double[] { 20.5, 2.0 }, new double[] { 40.5, 3.0 } };
        static readonly int[][] Bands = { new[] { 1800, 2000 }, new[] { 3500, 4000 }, new[] { 7000, 7300 }, new[] { 10100, 10150 }, new[] { 14000, 14350 }, new[] { 18068, 18168 }, new[] { 21000, 21450 }, new[] { 24890, 24990 }, new[] { 28000, 29700 }, new[] { 50000, 54000 } };
        static readonly string[] BandNames = { "160 m", "80 m", "40 m", "30 m", "20 m", "17 m", "15 m", "12 m", "10 m", "6 m" };

        // ---- trames : en-tete 16 octets (44 11 00 99, voie, longueur, sequence, 0) puis le corps
        public static byte[] Frame(int channel, byte[] body, int seq)
        {
            byte[] f = new byte[16 + body.Length];
            Array.Copy(Magic, f, 4); f[4] = (byte)(channel >> 8); f[5] = (byte)channel;
            f[6] = (byte)(body.Length >> 24); f[7] = (byte)(body.Length >> 16); f[8] = (byte)(body.Length >> 8); f[9] = (byte)body.Length;
            f[10] = (byte)(seq >> 8); f[11] = (byte)seq; Array.Copy(body, 0, f, 16, body.Length); return f;
        }
        // en-tete valide ? renvoie la longueur du corps (ou -1) et la voie
        public static int ParseHeader(byte[] h, out int channel)
        {
            channel = (h[4] << 8) | h[5];
            for (int i = 0; i < 4; i++) if (h[i] != Magic[i]) return -1;
            long n = ((long)h[6] << 24) | ((long)h[7] << 16) | ((long)h[8] << 8) | h[9];
            if (n > MaxBody || h[12] != 0 || h[13] != 0 || h[14] != 0 || h[15] != 0) return -1;
            return (int)n;
        }

        // ---- connexion : identifiant et mot de passe, 1 a 16 caracteres ASCII imprimables
        public static string CheckCredential(string what, string v)
        {
            if (string.IsNullOrEmpty(v) || v.Length > 16) return what + " : 1 à 16 caractères.";
            foreach (char c in v) if (c < 32 || c > 126) return what + " : caractères ASCII imprimables seulement.";
            return null;
        }
        static byte[] Field16(string s) { byte[] r = new byte[16]; for (int i = 0; i < 16; i++) r[i] = i < s.Length ? (byte)s[i] : (byte)' '; return r; }
        public static byte[] LoginHello() { return new byte[] { 0, 0, 0, 0, 0x34, 0x31, 0x30, 0x39 }; }   // 00 00 00 00 + « 4109 »
        // reponse a la question de l'ampli (corps type 1, au moins 244 octets) : empreinte SHA-256 du jeton + « 4109 » + mot de passe, chiffree par la cle RSA-1024 recue
        public static byte[] LoginBody(string user, string pass, byte[] ch)
        {
            if (ch == null || ch.Length < 244 || ch[0] != 1 || ch[1] != 0 || ch[2] != 0 || ch[3] != 0) throw new InvalidOperationException("Question de connexion inattendue");
            byte[] token = new byte[108]; Array.Copy(ch, 4, token, 0, 108);
            byte[] mod = new byte[128]; Array.Copy(ch, 112, mod, 0, 128);
            byte[] exp = new byte[3]; Array.Copy(ch, 240, exp, 0, 3);
            byte[] pf = Field16(pass), all = new byte[108 + 4 + 16];
            Array.Copy(token, all, 108); all[108] = 0x34; all[109] = 0x31; all[110] = 0x30; all[111] = 0x39; Array.Copy(pf, 0, all, 112, 16);
            byte[] digest; using (SHA256 sha = SHA256.Create()) digest = sha.ComputeHash(all);
            byte[] enc;
            using (RSACryptoServiceProvider rsa = new RSACryptoServiceProvider())
            {
                RSAParameters p = new RSAParameters(); p.Modulus = mod; p.Exponent = exp; rsa.ImportParameters(p);
                enc = rsa.Encrypt(digest, false);   // bourrage PKCS#1 v1.5
            }
            byte[] body = new byte[4 + 16 + enc.Length]; body[0] = 2; Array.Copy(Field16(user), 0, body, 4, 16); Array.Copy(enc, 0, body, 20, enc.Length); return body;
        }

        // ---- decodage de la trame d'affichage (voie 1)
        static bool Bit(byte[] b, int pos, int n) { return (b[pos] & (1 << n)) != 0; }
        static double Interp(double raw, double[][] pts)
        {
            for (int i = 0; i + 1 < pts.Length; i++) if (raw >= pts[i][0] && raw <= pts[i + 1][0]) return pts[i][1] + (raw - pts[i][0]) * (pts[i + 1][1] - pts[i][1]) / (pts[i + 1][0] - pts[i][0]);
            return -1;
        }
        static double ParseFreq(byte[] b, int pos)
        {
            string s = Encoding.ASCII.GetString(b, pos, 6).Trim(); double v; if (s.Length == 0 || s.IndexOf('.') < 0) return -1;
            foreach (char c in s) if (!(c >= '0' && c <= '9') && c != '.') return -1;
            return double.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v) ? v : -1;
        }
        // null si la trame est tronquee
        public static Pw2State Decode(byte[] b)
        {
            if (b == null || b.Length < 20) return null;
            int size = b[8] | (b[9] << 8) | (b[10] << 16) | (b[11] << 24); if (size < 0 || size > b.Length - 12) return null;
            Pw2State s = new Pw2State(); s.Power = b[0] == 1 ? "on" : (b[0] == 2 ? "off" : null);
            if (s.Power != "on") return s;
            int left = Bit(b, 3, 1) ? 1 : (Bit(b, 2, 2) ? 2 : 0), right = Bit(b, 3, 2) ? 1 : (Bit(b, 2, 3) ? 2 : 0);
            s.Input = (left == 1 && right == 0) ? 1 : ((left == 0 && right == 1) ? 2 : 0);   // les autres combinaisons sont inconnues : aucune commande
            for (int k = 0; k < 2; k++)
            {
                int n = 0, found = 0;
                for (int i = 0; i < 6; i++) { bool on = k == 0 ? (i < 5 ? Bit(b, 3, 3 + i) : Bit(b, 4, 0)) : Bit(b, 4, 1 + i); if (on) { n = i + 1; found++; } }
                s.Ant[k] = found == 1 ? n : 0;
            }
            s.Operate = Bit(b, 2, 4); s.Protection = Bit(b, 2, 5); s.TunerOn = Bit(b, 2, 6); s.Tuning = Bit(b, 2, 7); if (s.Tuning) s.TunerOn = true;
            if (size != 112 || b[5] != 0 || b.Length < 124) return s;
            s.FreqMHz[0] = ParseFreq(b, 33); s.FreqMHz[1] = ParseFreq(b, 43);
            double hz = s.Input >= 1 ? s.FreqMHz[s.Input - 1] : -1; s.Band = "";
            if (hz > 0) for (int i = 0; i < Bands.Length; i++) if (hz * 1000 >= Bands[i][0] && hz * 1000 <= Bands[i][1]) s.Band = BandNames[i];
            int c0 = (b[30] & 0x70) >> 4, c1 = (b[40] & 0x70) >> 4;
            if ((c0 >= 2 && c0 <= 4) || (c1 >= 2 && c1 <= 4)) { s.Tx = true; s.TxKnown = true; } else if (c0 <= 1 && c1 <= 1) { s.Tx = false; s.TxKnown = true; }
            if (b.Length > 68)
            {
                if ((b[66] & 1) != 0) { int t = (b[66] >> 3) | ((b[67] & 31) << 5); if ((b[66] & 4) != 0) t = -t; double tv = t; if ((b[66] & 2) != 0) tv = Math.Round((t - 32) * 5.0 / 9.0, 1); s.Temp = tv; }
                if ((b[68] & 1) != 0 && (b[68] >> 1) <= 100) s.Humidity = b[68] >> 1;
                int lv = (b[50] >> 4) & 3; s.Level = lv == 1 ? "500" : (lv == 2 ? "1k" : "");
                if ((b[52] & 1) != 0) { string cl = Encoding.ASCII.GetString(b, 53, 6); bool ok = cl.Length == 6; foreach (char c in cl) if (c < '0' || c > '9') ok = false; if (ok && int.Parse(cl.Substring(0, 2)) < 24 && cl[2] <= '5' && cl[4] <= '5') s.Clock = cl.Substring(0, 2) + ":" + cl.Substring(2, 2) + ":" + cl.Substring(4, 2); }
            }
            int d = 12;   // charge utile de l'afficheur
            if (b[d + 2] == 2)
            {
                s.Bars = true; int[] pos = { 5, 7, 9, 11, 13, 14 };
                for (int i = 0; i < 6; i++) if ((b[d + 4] & (1 << i)) != 0) s.Raw[i] = b[d + pos[i]];
                // une barre non nulle en reception peut etre une decroissance d'affichage : elle n'est convertie en watts / ampères qu'en emission
                if (s.Raw[0] >= 0 && (s.Tx || s.Raw[0] == 0)) { double v = Interp(s.Raw[0], PoScale); if (v >= 0) s.OutW = 10 * Math.Round(v / 10); }
                if (s.Raw[3] >= 0 && (s.Tx || s.Raw[3] == 0)) { double v = Interp(s.Raw[3], IdScale); if (v >= 0) s.PaA = Math.Round(v); }
                if (s.Operate && s.Raw[4] > 0 && s.Raw[4] <= 35) s.PaV = Math.Round(30 + 30.0 * (3 * s.Raw[4] - 1) / (3 * 35 - 1));
                if (s.Tx && s.Raw[2] >= 0) { double v = Interp(s.Raw[2], SwrScale); if (v < 0 && s.Raw[2] == 41) v = 3.0; if (v >= 0) s.Swr = Math.Round(v, 1); }
            }
            return s;
        }
        // part de l'echelle (0 a 1) d'un vumetre en barres
        public static double Fill(Pw2State s, int meter)
        {
            if (s == null || meter < 0 || meter > 5 || s.Raw[meter] < 0) return 0; int lim = Segments[meter];
            return Math.Max(0, Math.Min(3.0 * s.Raw[meter] - 1, 3.0 * lim - 1)) / (3.0 * lim - 1);
        }

        // ---- autorisation d'une commande (meme regles que le projet libre) ; texte du refus, ou null si permis
        public static string BlockReason(Pw2State s, bool connected, double ageSec, string name, string arg, int mainsV)
        {
            if (!connected) return "Connectez-vous d'abord à l'ampli.";
            if (name == "power") return null;
            if (s == null || ageSec > 0.3) return "En attente d'un état récent de l'ampli.";
            if (s.Power != "on") return "Mettez d'abord l'ampli sous tension.";
            if (name == "operate" && arg == "stby") return null;   // repasser en veille est toujours permis
            if (s.Protection) return "Protection de l'ampli active.";
            if (!s.TxKnown || s.Tx) return "Attendez la réception pour commander l'ampli.";
            if (s.Tuning) return "L'accordeur est occupé.";
            if (name == "level" && arg == "1k" && !(mainsV >= 180 && mainsV <= 264)) return "1 kW demande une alimentation 180–264 V réglée dans la gestion de l'ampli.";
            return null;
        }
    }
}
