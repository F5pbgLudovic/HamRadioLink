using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace HamRadioLink.Journal
{
    public class Country
    {
        public int Dxcc; public string Prefix, Name, Cont; public double Lat, Lon; public int Cq, Itu; public bool Deleted; public List<string> Prefixes = new List<string>();
    }

    // Table des pays DXCC : fichier Countries.txt (dans data\journal, copié de l'autre logiciel de journal s'il est installé) ; préfixe le plus long gagne.
    public static class Countries
    {
        public static List<Country> All = new List<Country>();
        static Dictionary<string, Country> byPrefix = new Dictionary<string, Country>();
        static Dictionary<string, Country> byExact = new Dictionary<string, Country>();
        static int maxLen;

        // Seule source des pays : liste libre « Big CTY » de country-files.com (cty.csv : préfixe, pays, DXCC, continent, CQ, ITU, latitude, longitude (ouest +), fuseau, préfixes ; fin de ligne « ; »).
        // Elle est téléchargée au lancement si elle manque ou date de plus de 7 jours ; l'ancienne table Countries.txt (Ham Radio Deluxe) n'est plus lue.
        public const int RefreshDays = 7; public static string LastError = ""; public static bool LastChanged, LastOk;
        static string CtyFile { get { return Path.Combine(App.DataDir, "cty.csv"); } }
        public static void Load()
        {
            List<Country> all = new List<Country>(); Dictionary<string, Country> bp = new Dictionary<string, Country>(); int ml = 0; string f = CtyFile;
            if (File.Exists(f))
                foreach (string raw in File.ReadAllLines(f, Encoding.UTF8))
                {
                    string[] p = raw.Trim().TrimEnd(';').Split(new[] { ',' }, 10); if (p.Length < 10) continue;
                    Country c = new Country { Prefix = p[0], Name = p[1], Cont = p[3] };
                    int.TryParse(p[2], out c.Dxcc); int.TryParse(p[4], out c.Cq); int.TryParse(p[5], out c.Itu);
                    double la, lo; double.TryParse(p[6], NumberStyles.Float, CultureInfo.InvariantCulture, out la); double.TryParse(p[7], NumberStyles.Float, CultureInfo.InvariantCulture, out lo); c.Lat = la; c.Lon = -lo;
                    foreach (string pr in p[9].Split(' '))
                    {
                        string x = pr.Trim(); if (x.Length == 0) continue; if (x[0] == '=') x = x.Substring(1);
                        int k = x.IndexOfAny(new[] { '(', '[', '<', '{', '~' }); if (k >= 0) x = x.Substring(0, k); if (x.Length > 0) c.Prefixes.Add(x);
                    }
                    all.Add(c);
                    foreach (string x in c.Prefixes) { bp[x] = c; if (x.Length > ml) ml = x.Length; }
                }
            lock (All) { All = all; byPrefix = bp; maxLen = ml; }   // échange d'un bloc : aucune lecture ne voit une table à moitié remplie
        }
        // Télécharge cty.csv si absent ou plus vieux que RefreshDays (force = tout de suite) ; true si un nouveau fichier a été écrit. Un échec garde l'ancien fichier.
        public static bool Fetch(bool force)
        {
            string f = CtyFile; bool have = File.Exists(f);
            if (have && !force && (DateTime.Now - File.GetLastWriteTime(f)).TotalDays < RefreshDays) return false;
            string st = DateTime.Now.ToString("yyyyMMddHH"); if (!force && HamRadioLink.Cfg.Get("countries.try", "") == st) return false;   // au plus un essai par heure
            HamRadioLink.Cfg.Set("countries.try", st); HamRadioLink.Cfg.Save();
            LastOk = false; try
            {
                System.Net.ServicePointManager.SecurityProtocol |= (System.Net.SecurityProtocolType)3072;
                System.Net.HttpWebRequest rq = (System.Net.HttpWebRequest)System.Net.WebRequest.Create("https://www.country-files.com/cty/cty.csv"); rq.Timeout = 10000; rq.UserAgent = "HamRadioLink";
                string t; using (System.Net.WebResponse rs = rq.GetResponse()) using (StreamReader sr = new StreamReader(rs.GetResponseStream(), Encoding.UTF8)) t = sr.ReadToEnd();
                if (t.Length < 20000 || t.IndexOf(",France,") < 0) { LastError = Tr.T("fichier reçu inattendu (") + t.Length + " octets)"; return false; }
                if (have && File.ReadAllText(f, Encoding.UTF8) == t) { LastChanged = false; LastOk = true; File.SetLastWriteTime(f, DateTime.Now); return false; }   // déjà à jour : le délai de 7 jours repart
                Directory.CreateDirectory(App.DataDir); string tmp = f + ".tmp"; File.WriteAllText(tmp, t, new UTF8Encoding(false)); if (have) File.Delete(f); File.Move(tmp, f); LastChanged = true; LastOk = true; return true;
            }
            catch (Exception ex) { LastError = ex.GetType().Name + " : " + ex.Message; return false; }
        }
        public static bool Loaded { get { return All.Count > 0; } }

        // « 49.54N » / « 97.06W » (degrés.minutes) -> degrés décimaux, ouest négatif
        static double Coord(string s)
        {
            if (s.Length < 2) return 0;
            char h = s[s.Length - 1]; string n = s.Substring(0, s.Length - 1); double v;
            if (!double.TryParse(n, NumberStyles.Float, CultureInfo.InvariantCulture, out v)) return 0;
            double deg = Math.Floor(v), min = (v - deg) * 100; v = deg + min / 60;
            return (h == 'S' || h == 'W') ? -v : v;
        }

        public static Country Find(string call)
        {
            if (string.IsNullOrEmpty(call)) return null;
            call = call.ToUpperInvariant().Trim();
            // portable : A/B -> on prend la partie qui ressemble au préfixe (la plus courte, ou celle avant /)
            string main = call; int sl = call.IndexOf('/');
            if (sl > 0)
            {
                string a = call.Substring(0, sl), b = call.Substring(sl + 1);
                if (b == "P" || b == "M" || b == "MM" || b == "AM" || b == "QRP" || b == "A" || (b.Length == 1 && char.IsDigit(b[0]))) main = a;
                else main = a.Length <= b.Length ? a : b;
            }
            for (int l = Math.Min(maxLen, main.Length); l >= 1; l--)
            {
                Country c; if (byPrefix.TryGetValue(main.Substring(0, l), out c)) return c;
            }
            return null;
        }

        // Préfixe WPX : lettres + chiffres jusqu'au dernier chiffre de la première partie (SP3VZY -> SP3, F5PBG -> F5)
        public static string Wpx(string call)
        {
            if (string.IsNullOrEmpty(call)) return "";
            call = call.ToUpperInvariant(); int sl = call.IndexOf('/');
            if (sl > 0) { string a = call.Substring(0, sl), b = call.Substring(sl + 1); if (b.Length == 1 && char.IsDigit(b[0])) return a.TrimEnd("0123456789".ToCharArray()) + b; if (b == "P" || b == "M" || b == "MM" || b == "AM" || b == "QRP" || b == "A") call = a; else call = a.Length <= b.Length ? a : b; }
            int last = -1; for (int i = 0; i < call.Length; i++) if (char.IsDigit(call[i])) last = i;
            return last >= 0 ? call.Substring(0, last + 1) : call.Substring(0, Math.Min(2, call.Length)) + "0";
        }
    }

    // Localisateur Maidenhead, distance et azimut
    public static class Geo
    {
        public static bool GridToLatLon(string g, out double lat, out double lon)
        {
            lat = lon = 0; if (g == null) return false; g = g.Trim().ToUpperInvariant();
            if (g.Length < 4 || g.Length % 2 != 0) return false;
            if (g[0] < 'A' || g[0] > 'R' || g[1] < 'A' || g[1] > 'R' || !char.IsDigit(g[2]) || !char.IsDigit(g[3])) return false;
            lon = (g[0] - 'A') * 20 - 180 + (g[2] - '0') * 2; lat = (g[1] - 'A') * 10 - 90 + (g[3] - '0');
            if (g.Length >= 6 && (g[4] < 'A' || g[4] > 'X' || g[5] < 'A' || g[5] > 'X')) return false;
            if (g.Length >= 6) { lon += (g[4] - 'A') / 12.0; lat += (g[5] - 'A') / 24.0; lon += 1 / 24.0; lat += 1 / 48.0; }
            else { lon += 1; lat += 0.5; }
            return true;
        }

        public static string LatLonToGrid(double lat, double lon)
        {
            lon = Math.Min(Math.Max(lon + 180, 0), 359.9999); lat = Math.Min(Math.Max(lat + 90, 0), 179.9999);      // 180° Est et pôle Nord : dernier carré, pas une lettre qui n'existe pas
            StringBuilder s = new StringBuilder();
            s.Append((char)('A' + (int)(lon / 20))).Append((char)('A' + (int)(lat / 10)));
            s.Append((int)((lon % 20) / 2)).Append((int)(lat % 10));
            s.Append((char)('a' + (int)((lon % 2) * 12))).Append((char)('a' + (int)((lat % 1) * 24)));
            return s.ToString().ToUpperInvariant();
        }

        public static double Distance(double lat1, double lon1, double lat2, double lon2)
        {
            double r = 6371, p1 = lat1 * Math.PI / 180, p2 = lat2 * Math.PI / 180, dp = p2 - p1, dl = (lon2 - lon1) * Math.PI / 180;
            double a = Math.Sin(dp / 2) * Math.Sin(dp / 2) + Math.Cos(p1) * Math.Cos(p2) * Math.Sin(dl / 2) * Math.Sin(dl / 2);
            return r * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        }

        public static double Bearing(double lat1, double lon1, double lat2, double lon2)
        {
            double p1 = lat1 * Math.PI / 180, p2 = lat2 * Math.PI / 180, dl = (lon2 - lon1) * Math.PI / 180;
            double y = Math.Sin(dl) * Math.Cos(p2), x = Math.Cos(p1) * Math.Sin(p2) - Math.Sin(p1) * Math.Cos(p2) * Math.Cos(dl);
            return (Math.Atan2(y, x) * 180 / Math.PI + 360) % 360;
        }

        public static bool Valid(string g) { double a, b; return GridToLatLon(g, out a, out b); }

        // Renseigne COL_DISTANCE (km) si absente et si mon locator et celui du contact sont connus. Vrai si calculée.
        public static bool FillDistance(Qso q)
        {
            double d; if (double.TryParse(q.S("COL_DISTANCE"), NumberStyles.Float, CultureInfo.InvariantCulture, out d) && d > 0) return false;
            double la1, lo1, la2, lo2;
            if (!MyPos(out la1, out lo1) || !GridToLatLon(q.S("COL_GRIDSQUARE"), out la2, out lo2)) return false;
            q["COL_DISTANCE"] = Math.Round(Distance(la1, lo1, la2, lo2)).ToString(CultureInfo.InvariantCulture); return true;
        }

        public static bool MyPos(out double lat, out double lon)
        {
            if (GridToLatLon(App.Cfg.Get("me.grid", ""), out lat, out lon)) return true;
            return false;
        }
    }
}

