using System;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;

namespace HamRadioLink
{
    /// <summary>
    /// Client de mise à jour No-IP (DynDNS) : garde un nom d'hôte du type monposte.ddns.net pointé sur l'adresse publique de ce PC,
    /// pour joindre la télécommande depuis la 4G. Contrôle toutes les 5 minutes ; mise à jour seulement si l'adresse a changé
    /// (ou tous les 7 jours, No-IP supprimant les noms restés 30 jours sans mise à jour). Réglages : noip.on, noip.host, noip.user, noip.pw.
    /// </summary>
    public static class NoIp
    {
        static Timer timer; static readonly object gate = new object(); static bool busy;
        public static volatile string Status = "No-IP : inactif";

        public static void Start()
        {
            Stop();
            if (!Cfg.GetBool("noip.on", false)) return;
            Status = Names[Svc] + " : démarrage…";
            timer = new Timer(delegate { Run(); }, null, First, Every);
        }
        internal static int First = 3000, Every = 5 * 60 * 1000; internal static Func<string, string> Fake;      // Fake : essais automatiques, réponse sans Internet
        public static void Stop() { lock (gate) { if (timer != null) { timer.Dispose(); timer = null; } } Status = "DDNS : inactif"; }

        static void Run()
        {
            lock (gate) { if (busy) return; busy = true; }
            try
            {
                string host = Cfg.Get("noip.host", ""), user = Cfg.Get("noip.user", ""), pw = Cfg.Get("noip.pw", "");
                long last; long.TryParse(Cfg.Get("noip.last", "0"), out last);
                bool refresh = DateTime.UtcNow.Ticks - last > TimeSpan.FromDays(7).Ticks;
                string code; Status = Update(Svc, host, user, pw, Cfg.Get("noip.ip", ""), refresh, out code);
                if (code.Length == 0 || code == "good" || code == "nochg") return;
                // refus : inutile d'insister, ces services bloquent les comptes qui répètent la même demande ; panne de leur côté ou réponse inconnue : pas de nouvel essai avant 30 minutes (leur règle)
                if (Array.IndexOf(Final, code) >= 0) { Stop2(); Status += " ; plus aucun essai avant un changement de réglage"; }
                else lock (gate) { if (timer != null) timer.Change(30 * 60 * 1000, Every); }
            }
            catch (Exception ex) { Status = Names[Svc] + " : " + ex.Message; }
            finally { lock (gate) { busy = false; } }
        }
        static void Stop2() { lock (gate) { if (timer != null) { timer.Dispose(); timer = null; } } }

        // services proposés : nom, URL de mise à jour (protocole « dyndns2 » : identifiant + mot de passe en Basic) ; DuckDNS : jeton seul (champ mot de passe), nom = sous-domaine
        public static readonly string[] Names = { "No-IP", "Dynu", "FreeDNS (afraid.org)", "DuckDNS", "ChangeIP", "DynDNS (Dyn)" };
        static readonly string[] Urls = { "https://dynupdate.no-ip.com/nic/update", "https://api.dynu.com/nic/update", "https://freedns.afraid.org/nic/update", "https://www.duckdns.org/update", "https://nic.changeip.com/nic/update", "https://members.dyndns.org/nic/update" };
        public static readonly string[] Sites = { "noip.com", "dynu.com", "freedns.afraid.org", "duckdns.org", "changeip.com", "dyn.com" };
        public static int Svc { get { int v = Cfg.GetInt("noip.svc", 0); return v >= 0 && v < Names.Length ? v : 0; } }
        static readonly string[] Final = { "badauth", "nohost", "notfqdn", "numhost", "badagent", "!donator", "abuse" };

        /// <summary>Lit l'adresse publique et met à jour le service choisi si nécessaire (force = même sans changement). Renvoie un texte d'état ; code = premier mot de la réponse du service, vide si rien ne lui a été demandé.</summary>
        public static string Update(int svc, string host, string user, string pw, string knownIp, bool force, out string code)
        {
            code = ""; string n = Names[svc]; bool duck = svc == 3;
            if (host.Length == 0 || pw.Length == 0 || (!duck && user.Length == 0)) return n + " : nom d'hôte, compte ou mot de passe manquant";
            try { ServicePointManager.SecurityProtocol = (SecurityProtocolType)(3072 | 768 | 192); } catch { }
            string ip = Get(svc == 0 ? "https://ip1.dynupdate.no-ip.com/" : "https://api.ipify.org/", null, null).Trim();
            System.Net.IPAddress ipa; if (!System.Net.IPAddress.TryParse(ip, out ipa)) return n + " : adresse publique illisible";
            if (!force && ip == knownIp) return n + " : " + host + " = " + ip + " (inchangé)";
            string res, w, txt;
            if (duck)
            {
                string sub = host.EndsWith(".duckdns.org", StringComparison.OrdinalIgnoreCase) ? host.Substring(0, host.Length - 12) : host;
                res = Get(Urls[3] + "?domains=" + Uri.EscapeDataString(sub) + "&token=" + Uri.EscapeDataString(pw) + "&ip=" + ip, null, null).Trim(); w = res.StartsWith("OK") ? "good" : "badauth";
                txt = w == "good" ? n + " : " + host + " mis à jour → " + ip : n + " : refusé (sous-domaine ou jeton incorrect)";
            }
            else
            {
                res = Get(Urls[svc] + "?hostname=" + Uri.EscapeDataString(host) + "&myip=" + ip, user, pw).Trim(); w = res.Split(' ')[0];
                switch (w)
                {
                    case "good": txt = n + " : " + host + " mis à jour → " + ip; break;
                    case "nochg": txt = n + " : " + host + " = " + ip + " (déjà à jour)"; break;
                    case "nohost": txt = n + " : nom d'hôte inconnu sur ce compte"; break;
                    case "notfqdn": txt = n + " : nom d'hôte incomplet (il faut le nom entier, par exemple monposte.ddns.net)"; break;
                    case "badauth": txt = n + " : identifiants refusés (utiliser les identifiants DDNS du nom d'hôte si l'authentification à deux facteurs est active)"; break;
                    case "badagent": txt = n + " : client refusé"; break;
                    case "abuse": txt = n + " : compte bloqué pour abus (trop de mises à jour)"; break;
                    case "911": txt = n + " : panne côté serveur, nouvel essai plus tard"; break;
                    default: txt = n + " : réponse inattendue « " + res + " »"; break;
                }
            }
            if (w == "good" || w == "nochg") { Cfg.Set("noip.ip", ip); Cfg.Set("noip.last", DateTime.UtcNow.Ticks.ToString()); Cfg.Save(); }
            code = w; CatLog.Event("noip", txt);
            return txt;
        }

        static string Get(string url, string user, string pw)
        {
            if (Fake != null) return Fake(url);
            HttpWebRequest rq = (HttpWebRequest)WebRequest.Create(url);
            rq.UserAgent = "HamRadioLink/" + MainForm.Version; rq.Timeout = 15000;
            if (user != null) rq.Headers["Authorization"] = "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes(user + ":" + pw));
            try { using (HttpWebResponse rs = (HttpWebResponse)rq.GetResponse()) using (StreamReader sr = new StreamReader(rs.GetResponseStream(), Encoding.UTF8)) return sr.ReadToEnd(); }
            catch (WebException we)
            {
                HttpWebResponse r = we.Response as HttpWebResponse;
                if (r != null) { using (StreamReader sr = new StreamReader(r.GetResponseStream(), Encoding.UTF8)) { string t = sr.ReadToEnd(); if (t.Trim().Length > 0 && (int)r.StatusCode < 500) return t; } }
                throw new Exception("réseau : " + we.Message);
            }
        }
    }
}
