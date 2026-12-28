using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace HamRadioLink.Journal
{
    public class LookupResult
    {
        public string Call, Name, Qth, Country, Grid, Email, Web, Iota, State, County, Address, Zip, QslVia, Source;
        public int Dxcc, Cq, Itu; public double Lat, Lon; public bool HasLatLon;
    }

    // Accès aux services en ligne : recherche d'indicatif (HamQTH, QRZ.com), envoi des QSO (QRZ Logbook, Club Log, eQSL, LoTW via TQSL).
    public static class Online
    {
        static Online() { ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls; }

        public delegate string FakeHttp(string method, string url, string body, out int code);
        public static FakeHttp Fake;      // essais automatiques : réponses simulées, rien ne part sur Internet

        // Une requête ; code = réponse HTTP. Pas de réponse du tout (réseau coupé, délai dépassé, nom introuvable) : NetDown, ce n'est pas un refus du contact.
        internal static string Send(HttpWebRequest r, byte[] body, out int code)
        {
            if (Fake != null) return Fake(r.Method, r.RequestUri.ToString(), body == null ? "" : Encoding.UTF8.GetString(body), out code);
            try
            {
                if (body != null) { r.ContentLength = body.Length; using (Stream s = r.GetRequestStream()) s.Write(body, 0, body.Length); }
                using (HttpWebResponse resp = (HttpWebResponse)r.GetResponse()) using (StreamReader sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8)) { code = (int)resp.StatusCode; return sr.ReadToEnd(); }
            }
            catch (WebException ex)
            {
                HttpWebResponse er = ex.Response as HttpWebResponse; if (er == null) throw new NetDown(r.RequestUri.Host + " : " + ex.Message);
                using (er) using (StreamReader sr = new StreamReader(er.GetResponseStream(), Encoding.UTF8)) { code = (int)er.StatusCode; return sr.ReadToEnd(); }
            }
            catch (IOException ex) { throw new NetDown(r.RequestUri.Host + " : " + ex.Message); }
        }
        // Service en panne ou débordé : on réessaiera plus tard
        internal static void Check(string who, int code, string r) { if (code >= 500 || code == 408 || code == 429) throw new NetDown(who + " : " + code + " " + Short(r)); }

        public static string Http(string url, string postData = null, int timeout = 15000)
        {
            HttpWebRequest r = (HttpWebRequest)WebRequest.Create(url);
            r.UserAgent = "HamRadioLink/" + App.Version; r.Timeout = timeout; byte[] b = null;
            if (postData != null) { b = Encoding.UTF8.GetBytes(postData); r.Method = "POST"; r.ContentType = "application/x-www-form-urlencoded"; }
            int code; string t = Send(r, b, out code); Check(r.RequestUri.Host, code, t); return t;
        }

        // Réponse d'un service en une ligne courte, sans balises, sans clé ni mot de passe (certains services répètent la clé reçue)
        static readonly string[] Secrets = { "qrzlog.key", "clublog.token", "hrdlog.code", "qrzcq.key", "hamqth.pass", "lookup.pass", "wrl.key", "eqsl.pass", "hamqso.port" };
        public static string Short(string r)
        {
            string t = Regex.Replace(Regex.Replace(r ?? "", "(?is)<(script|style|title)\\b.*?</\\1>", " "), "<[^>]+>", " "); t = Regex.Replace(WebUtility.HtmlDecode(t), "\\s+", " ").Trim();
            foreach (string k in Secrets) t = Hide(t, App.Cfg.Get(k, "")); foreach (CustomSvc c in CustomSvcs.All()) t = Hide(Hide(t, c.Pass), c.Key);
            return t.Length > 200 ? t.Substring(0, 200) + "…" : t;
        }
        static string Hide(string t, string v) { v = (v ?? "").Trim(); return v.Length < 4 ? t : t.Replace(v, "•••").Replace(Uri.EscapeDataString(v), "•••"); }

        internal static string Enc(string s)
        {
            s = s ?? ""; if (s.Length <= 20000) return Uri.EscapeDataString(s);
            StringBuilder sb = new StringBuilder(); int i = 0;   // Uri.EscapeDataString refuse plus de ~65 000 caractères : on découpe (sans couper une paire de substitution)
            while (i < s.Length) { int n = Math.Min(20000, s.Length - i); if (n < s.Length - i && char.IsHighSurrogate(s[i + n - 1])) n--; sb.Append(Uri.EscapeDataString(s.Substring(i, n))); i += n; }
            return sb.ToString();
        }
        static string Tag(string xml, string tag) { Match m = Regex.Match(xml, "<" + tag + "(?:\\s[^>]*)?>(.*?)</" + tag + ">", RegexOptions.Singleline | RegexOptions.IgnoreCase); return m.Success ? System.Net.WebUtility.HtmlDecode(m.Groups[1].Value.Trim()) : ""; }
        static int ToInt(string s) { int i; return int.TryParse(s, out i) ? i : 0; }

        // ---------- recherche d'indicatif ----------
        public static LookupResult Lookup(string call)
        {
            string svc = App.Cfg.Get("lookup.service", "HamQTH");
            if (svc == "QRZ.com" || svc == "QRZ") return LookupQrz(call);
            if (svc == "HamQTH") return LookupHamQth(call);
            return null;
        }

        static string hamQthSession; static DateTime hamQthTime; static string qrzKey; static DateTime qrzTime;

        static LookupResult LookupHamQth(string call)
        {
            string u = App.Cfg.Get("lookup.user", ""), p = App.Cfg.Get("lookup.pass", ""); if (u.Length == 0) throw new Exception(Tr.T("Renseignez votre compte HamQTH (Tools > Online services)."));
            for (int attempt = 0; attempt < 2; attempt++)
            {
                if (hamQthSession == null || (DateTime.Now - hamQthTime).TotalMinutes > 50)
                {
                    string x = Http(Tr.T("https://www.hamqth.com/xml.php?u=") + Enc(u) + "&p=" + Enc(p));
                    hamQthSession = Tag(x, "session_id"); hamQthTime = DateTime.Now;
                    if (hamQthSession.Length == 0) throw new Exception(Tr.T("HamQTH : ") + Tag(x, "error"));
                }
                string r = Http(Tr.T("https://www.hamqth.com/xml.php?id=") + hamQthSession + "&callsign=" + Enc(call) + "&prg=HamRadioLink");
                string err = Tag(r, "error");
                if (err.Length > 0) { if (err.IndexOf("expired", StringComparison.OrdinalIgnoreCase) >= 0 || err.IndexOf("Session", StringComparison.OrdinalIgnoreCase) >= 0) { hamQthSession = null; continue; } return null; }
                LookupResult l = new LookupResult { Source = "HamQTH", Call = Tag(r, "callsign").ToUpperInvariant(), Name = Tag(r, "adr_name"), Qth = Tag(r, "qth"), Country = Tag(r, "country"), Grid = Tag(r, "grid"), Email = Tag(r, "email"), Web = Tag(r, "web"),
                    Iota = Tag(r, "iota"), State = Tag(r, "us_state"), County = Tag(r, "us_county"), Address = Tag(r, "adr_street1"), Zip = Tag(r, "adr_zip"), QslVia = Tag(r, "qsl_via"), Cq = ToInt(Tag(r, "cq")), Itu = ToInt(Tag(r, "itu")), Dxcc = ToInt(Tag(r, "adif")) };
                if (l.Name.Length == 0) l.Name = Tag(r, "nick");
                double la, lo; if (double.TryParse(Tag(r, "latitude"), NumberStyles.Float, CultureInfo.InvariantCulture, out la) && double.TryParse(Tag(r, "longitude"), NumberStyles.Float, CultureInfo.InvariantCulture, out lo)) { l.Lat = la; l.Lon = lo; l.HasLatLon = true; }
                return l;
            }
            return null;
        }

        static LookupResult LookupQrz(string call)
        {
            string u = App.Cfg.Get("lookup.user", ""), p = App.Cfg.Get("lookup.pass", ""); if (u.Length == 0) throw new Exception(Tr.T("Renseignez votre compte QRZ.com (Tools > Online services)."));
            for (int attempt = 0; attempt < 2; attempt++)
            {
                if (qrzKey == null || (DateTime.Now - qrzTime).TotalMinutes > 50)
                {
                    string x = Http(Tr.T("https://xmldata.qrz.com/xml/current/?username=") + Enc(u) + Tr.T(";password=") + Enc(p) + Tr.T(";agent=HamRadioLink") + App.Version);
                    qrzKey = Tag(x, "Key"); qrzTime = DateTime.Now; if (qrzKey.Length == 0) throw new Exception(Tr.T("QRZ.com : ") + Tag(x, "Error"));
                }
                string r = Http(Tr.T("https://xmldata.qrz.com/xml/current/?s=") + qrzKey + Tr.T(";callsign=") + Enc(call));
                string err = Tag(r, "Error");
                if (err.Length > 0) { if (err.IndexOf("Session", StringComparison.OrdinalIgnoreCase) >= 0 || err.IndexOf("Invalid", StringComparison.OrdinalIgnoreCase) >= 0) { qrzKey = null; continue; } return null; }
                string fn = Tag(r, "fname"), nm = Tag(r, "name");
                LookupResult l = new LookupResult { Source = "QRZ.com", Call = Tag(r, "call").ToUpperInvariant(), Name = (fn + " " + nm).Trim(), Qth = Tag(r, "addr2"), Country = Tag(r, "country"), Grid = Tag(r, "grid"), Email = Tag(r, "email"), Web = Tag(r, "url"),
                    Iota = Tag(r, "iota"), State = Tag(r, "state"), County = Tag(r, "county"), Address = Tag(r, "addr1"), Zip = Tag(r, "zip"), QslVia = Tag(r, "mqsl") == "1" ? "" : Tag(r, "qslmgr"), Cq = ToInt(Tag(r, "cqzone")), Itu = ToInt(Tag(r, "ituzone")), Dxcc = ToInt(Tag(r, "dxcc")) };
                double la, lo; if (double.TryParse(Tag(r, "lat"), NumberStyles.Float, CultureInfo.InvariantCulture, out la) && double.TryParse(Tag(r, "lon"), NumberStyles.Float, CultureInfo.InvariantCulture, out lo)) { l.Lat = la; l.Lon = lo; l.HasLatLon = true; }
                return l;
            }
            return null;
        }

        // ---------- envoi des QSO ----------
        // ADIF des envois en ligne : sans le commentaire si la case « Ne pas transmettre les commentaires » est cochée (Services en ligne)
        public static string ExportOnline(IEnumerable<Qso> qsos)
        {
            if (!App.Cfg.GetBool("online.nocomment", false)) return Adif.Export(qsos);
            List<Qso> c = new List<Qso>(); foreach (Qso q in qsos) { Qso n = new Qso(); foreach (KeyValuePair<string, string> kv in q) if (kv.Key != "COL_COMMENT") n[kv.Key] = kv.Value; c.Add(n); }
            return Adif.Export(c);
        }
        // Résultat du dernier envoi, propre à chaque fil (envois simultanés) : contacts refusés par le service (marqués No) et contacts acceptés (utile quand l'envoi s'arrête au milieu d'un lot).
        [ThreadStatic] static HashSet<int> refusedTs, acceptedTs;
        public static HashSet<int> Refused { get { return refusedTs ?? (refusedTs = new HashSet<int>()); } }
        public static HashSet<int> Accepted { get { return acceptedTs ?? (acceptedTs = new HashSet<int>()); } }
        public static void Begin() { Refused.Clear(); Accepted.Clear(); }
        static void No(string service, Qso q, string why) { Refused.Add(q.Id); Reject(service, q, why); }
        static string Total(string who, int ok, int dup, string why) { int bad = Refused.Count; return who + ok + Tr.T(" envoyés, ") + dup + Tr.T(" déjà présents.") + (bad > 0 ? " " + bad + Tr.T(" refusé(s).") + (string.IsNullOrEmpty(why) ? "" : " (" + why + ")") : ""); }
        // Comptes rendus des indicatifs rejetés : quand l'erreur d'un service dit que l'indicatif du contact est refusé (invalide, inconnu, interdit…),
        // l'indicatif est ajouté à data\\rejets\\indicatifs-rejetes-<service>-<date>.txt (indicatifs séparés par des virgules, sans doublon),
        // pour informer le gestionnaire du service de log à distance.
        static readonly object rejLock = new object();
        public static bool IsCallReject(string reason)
        {
            if (string.IsNullOrEmpty(reason)) return false;
            if (Regex.IsMatch(reason, "(?i)station.?call|your call|my.?call|operator|logbook|api.?key|password|duplicate|no such user|not authori")) return false;
            return Regex.IsMatch(reason, "(?i)call\\s*sign|\\bcall\\b|indicatif");
        }
        public static void Reject(string service, Qso q, string reason)
        {
            try
            {
                string call = (q == null ? "" : q.S("COL_CALL") ?? "").Trim().ToUpperInvariant(); if (call.Length == 0 || !IsCallReject(reason)) return;
                string dir = Path.Combine(App.DataDir, "rejets"); string svc = Regex.Replace(service, "[^A-Za-z0-9]+", "-").Trim('-');
                string f = Path.Combine(dir, "indicatifs-rejetes-" + svc + "-" + DateTime.Now.ToString("yyyy-MM-dd") + ".txt");
                lock (rejLock)
                {
                    Directory.CreateDirectory(dir); List<string> l = new List<string>();
                    if (File.Exists(f)) foreach (string c in File.ReadAllText(f).Split(new[] { ',', '\r', '\n', ' ' }, StringSplitOptions.RemoveEmptyEntries)) l.Add(c);
                    if (!l.Contains(call)) { l.Add(call); File.WriteAllText(f, string.Join(",", l.ToArray()), new UTF8Encoding(false)); }
                }
            }
            catch { }
        }
        static string OneAdif(List<Qso> q) { return ExportOnline(q); }

        // Chaque envoi : contact accepté ou déjà présent = Accepted ; contact refusé = Refused, et on continue avec les suivants ;
        // compte ou clé refusés = exception (inutile d'insister) ; panne du réseau ou du service = NetDown (rien n'est marqué, l'envoi reprendra).
        public static string UploadQrz(List<Qso> qsos)
        {
            string key = App.Cfg.Get("qrzlog.key", ""); if (key.Length == 0) throw new Exception(Tr.T("QRZ Logbook : clé API à renseigner (Tools > Online services)."));
            Begin(); int ok = 0, dup = 0; string msg = "";
            foreach (Qso q in qsos)
            {
                string r = Http("https://logbook.qrz.com/api", "KEY=" + Enc(key) + "&ACTION=INSERT&ADIF=" + Enc(AdifBody(q)), 30000);
                if (r.Contains("RESULT=OK") || r.Contains("RESULT=REPLACE")) { ok++; Accepted.Add(q.Id); continue; }
                if (r.IndexOf("duplicate", StringComparison.OrdinalIgnoreCase) >= 0) { dup++; Accepted.Add(q.Id); continue; }
                Match m = Regex.Match(r, "REASON=([^&]*)"); string why = Short(m.Success ? WebUtility.UrlDecode(m.Groups[1].Value) : r); if (why.Length == 0) throw new NetDown(Tr.T("QRZ Logbook : ") + Tr.T("réponse vide"));
                if (r.Contains("=AUTH") || Regex.IsMatch(why, "(?i)api ?key|subscription|not authori|access denied")) throw new Exception(Tr.T("QRZ Logbook : ") + why);
                msg = why; No("QRZ.com", q, why);
            }
            return Total(Tr.T("QRZ Logbook : "), ok, dup, msg);
        }

        public static string UploadClubLog(List<Qso> qsos)
        {
            // Club Log (API REST) : un jeton personnel « cl_… » créé dans Club Log (Settings > API) ; plus d'e-mail, de mot de passe ni de clé de logiciel.
            string call = App.Cfg.Get("clublog.call", App.Cfg.Get("me.call", "")), tok = App.Cfg.Get("clublog.token", "").Trim();
            if (tok.Length == 0) throw new Exception(Tr.T("Club Log : jeton à renseigner (Outils > Online services ; à créer sur clublog.org > Settings > API)."));
            if (call.Length == 0) throw new Exception(Tr.T("Club Log : indicatif à renseigner (Outils > Online services)."));
            Begin(); int ok = 0, dup = 0; string why = "";
            for (int i = 0; i < qsos.Count; i += 100)   // une requête par lot de 100 (maximum de l API)
            {
                List<Qso> lot = qsos.GetRange(i, Math.Min(100, qsos.Count - i)); StringBuilder sb = new StringBuilder("{\"qsos\":[");
                for (int j = 0; j < lot.Count; j++) sb.Append(j > 0 ? "," : "").Append("{\"call\":\"" + JEsc(call) + "\",\"adif\":\"" + JEsc(AdifBody(lot[j])) + "\"}");
                sb.Append("]}");
                int code; string r = HttpBearer("https://clublog.org/api/v1/qso/batch", sb.ToString(), tok, out code);
                if (code == 401) throw new Exception(Tr.T("Club Log : jeton refusé ou révoqué (arrêt). Créez un nouveau jeton sur clublog.org > Settings > API."));
                if (code == 403) throw new Exception(Tr.T("Club Log : cet indicatif n'appartient pas au compte du jeton (arrêt)."));
                if (code == 429) throw new NetDown(Tr.T("Club Log : trop de requêtes, réessayez dans 5 minutes."));
                Check("Club Log", code, r); if (code != 200) throw new Exception(Tr.T("Club Log : ") + code + " " + Short(r));
                // un état par contact, dans l'ordre d'envoi
                int br = r.IndexOf('['); string arr = br >= 0 ? r.Substring(br) : r; MatchCollection st = Regex.Matches(arr, "\"status\"\\s*:\\s*\"(\\w+)\""), obj = Regex.Matches(arr, @"\{[^{}]*\}"); int good = 0;
                foreach (Match m in st) if (Regex.IsMatch(m.Groups[1].Value, "^(created|updated|duplicate)$", RegexOptions.IgnoreCase)) good++;
                if (st.Count != lot.Count)
                {
                    if (good == 0) throw new Exception(Tr.T("Club Log : aucun QSO accepté (") + Short(r) + ")");
                    foreach (Qso q in lot) Accepted.Add(q.Id); ok += good; continue;   // réponse d'une forme inattendue : impossible de dire lequel est refusé
                }
                for (int j = 0; j < lot.Count; j++)
                {
                    string s = st[j].Groups[1].Value.ToLowerInvariant();
                    if (s == "created" || s == "updated") { ok++; Accepted.Add(lot[j].Id); } else if (s == "duplicate") { dup++; Accepted.Add(lot[j].Id); }
                    else
                    {
                        Match e = Regex.Match(obj.Count == lot.Count ? obj[j].Value : "", "\"(?:error|message|reason|detail)\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");
                        why = Short(e.Success ? e.Groups[1].Value.Replace("\\\"", "\"").Replace("\\/", "/") : s); No("Club Log", lot[j], why);
                    }
                }
            }
            return Total(Tr.T("Club Log : "), ok, dup, why);
        }

        internal static string JEsc(string s)
        {
            StringBuilder b = new StringBuilder(); foreach (char c in s ?? "") switch (c) { case '\\': b.Append("\\\\"); break; case '"': b.Append("\\\""); break; case '\r': b.Append("\\r"); break; case '\n': b.Append("\\n"); break; case '\t': b.Append("\\t"); break; default: if (c < ' ') b.Append("\\u" + ((int)c).ToString("x4")); else b.Append(c); break; }
            return b.ToString();
        }

        static string HttpBearer(string url, string json, string token, out int code) { return HttpReq("POST", url, json, "application/json", token, out code); }

        static string AdifBody(Qso q) { string adif = OneAdif(new List<Qso> { q }); return adif.Substring(adif.IndexOf("<EOH>") + 5).Trim(); }

        // HRDLog.net : « code d'envoi » reçu par e-mail (pas le mot de passe). Réponse : <insert>1</insert> = ajouté, <insert>0</insert> = déjà présent, <error>…</error> = refusé.
        public static string UploadHrdlog(List<Qso> qsos)
        {
            string call = App.Cfg.Get("hrdlog.call", App.Cfg.Get("me.call", "")), code = App.Cfg.Get("hrdlog.code", "").Trim();
            if (code.Length == 0 || call.Length == 0) throw new Exception(Tr.T("HRDLog.net : indicatif et code d'envoi à renseigner (Outils > Online services)."));
            Begin(); int ok = 0, dup = 0; string msg = "";
            foreach (Qso q in qsos)
            {
                string r = Http("https://robot.hrdlog.net/NewEntry.aspx", "Callsign=" + Enc(call) + "&Code=" + Enc(code) + "&App=" + Enc("HamRadioLink") + "&ADIFData=" + Enc(AdifBody(q)), 30000), why = Short(r);
                if (r.Trim().Length == 0) throw new NetDown("HRDLog.net : " + Tr.T("réponse vide"));
                bool err = r.IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0;
                if (Regex.IsMatch(r, "(?i)<insert>\\s*[1-9]")) { ok++; Accepted.Add(q.Id); }
                else if (Regex.IsMatch(r, "(?i)<insert>\\s*0") && !err || Regex.IsMatch(why, "(?i)\\bdup")) { dup++; Accepted.Add(q.Id); }
                else if (!err) { ok++; Accepted.Add(q.Id); }
                else if (Regex.IsMatch(why, "(?i)unknown user|invalid (token|code|user)|not authori")) throw new Exception(Tr.T("HRDLog.net : ") + why);
                else { msg = why; No("HRDLog.net", q, why); }
            }
            return Total(Tr.T("HRDLog.net : "), ok, dup, msg);
        }

        static DateTime lastQrzcq = DateTime.MinValue;
        // QRZCQ.com : API JSON (indicatif + clé API), « pas plus d'un envoi par minute » : on attend avant chaque requête si besoin.
        public static string UploadQrzcq(List<Qso> qsos)
        {
            string call = App.Cfg.Get("qrzcq.call", App.Cfg.Get("me.call", "")), key = App.Cfg.Get("qrzcq.key", "").Trim(); Begin();
            if (key.Length == 0 || call.Length == 0) throw new Exception(Tr.T("QRZCQ.com : indicatif et clé API à renseigner (Outils > Online services)."));
            double wait = 61 - (DateTime.UtcNow - lastQrzcq).TotalSeconds; if (wait > 0 && Fake == null) System.Threading.Thread.Sleep((int)(wait * 1000));
            string adif = ExportOnline(qsos); adif = adif.Substring(adif.IndexOf("<EOH>") + 5).Trim();
            int code; string r; try { r = HttpBearer("https://ssl.qrzcq.com/api/logupload", "{\"auth\":{\"call\":\"" + JEsc(call) + "\",\"key\":\"" + JEsc(key) + "\"},\"data\":{\"adif\":\"" + JEsc(adif) + "\"}}", null, out code); } finally { lastQrzcq = DateTime.UtcNow; }
            Check("QRZCQ.com", code, r);
            if (code != 200 || !Regex.IsMatch(r, "\"status\"\\s*:\\s*\"OK\"", RegexOptions.IgnoreCase))
            {
                string why = Short(r); bool account = code == 401 || code == 403 || Regex.IsMatch(why, "(?i)\\bkey\\b|auth|user|account|login|permission|subscri");
                if (qsos.Count > 1 || account) throw new Exception(Tr.T("QRZCQ.com : ") + code + " " + why);
                No("QRZCQ.com", qsos[0], why); return Total(Tr.T("QRZCQ.com : "), 0, 0, why);
            }
            foreach (Qso q in qsos) Accepted.Add(q.Id); return Tr.T("QRZCQ.com : ") + qsos.Count + Tr.T(" QSO transmis (en file d'attente chez QRZCQ).");
        }

        // Compte HamQTH : celui de l'envoi, sinon celui de la recherche d'indicatif, à condition que cette recherche se fasse bien sur HamQTH
        public static bool HamqthAccount(out string u, out string p)
        {
            u = App.Cfg.Get("hamqth.user", "").Trim(); p = App.Cfg.Get("hamqth.pass", "");
            if (u.Length == 0 && App.Cfg.Get("lookup.service", "HamQTH") == "HamQTH") { u = App.Cfg.Get("lookup.user", "").Trim(); p = App.Cfg.Get("lookup.pass", ""); }
            return u.Length > 0 && p.Length > 0;
        }
        // HamQTH : envoi en temps réel, un QSO par requête (le service déconseille l'envoi de milliers de QSO ainsi) ; identifiant et mot de passe de HamQTH.
        public static string UploadHamqth(List<Qso> qsos)
        {
            string u, p; if (!HamqthAccount(out u, out p)) throw new Exception(Tr.T("HamQTH : identifiant et mot de passe à renseigner (Outils > Online services)."));
            Begin(); int ok = 0; string msg = "";
            foreach (Qso q in qsos)
            {
                string r = Http("https://www.hamqth.com/qso_realtime.php", "u=" + Enc(u) + "&p=" + Enc(p) + "&prg=HamRadioLink&cmd=insert&adif=" + Enc(AdifBody(q)), 30000), why = Short(r);
                if (Regex.IsMatch(r, "(?i)QSO OK|inserted|updated")) { ok++; Accepted.Add(q.Id); }   // HamQTH répond « QSO inserted » (la doc annonçait « QSO OK »)
                else if (why.Length == 0 || r.IndexOf("Internal error", StringComparison.OrdinalIgnoreCase) >= 0) throw new NetDown(Tr.T("HamQTH : ") + (why.Length == 0 ? Tr.T("réponse vide") : why));
                else if (Regex.IsMatch(r, "(?i)Forbidden|Access denied|password|user")) throw new Exception(Tr.T("HamQTH : ") + why);
                else { msg = why; No("HamQTH", q, why); }   // doublon, bande inconnue ou champ manquant : on continue ; seules les erreurs d'accès arrêtent
            }
            int rej = Refused.Count; return Tr.T("HamQTH : ") + ok + Tr.T(" envoyés") + (rej > 0 ? ", " + rej + Tr.T(" refusés par HamQTH (doublons ou fiches incomplètes).") + " (" + msg + ")" : ".");
        }

        static string HttpReq(string method, string url, string body, string contentType, string bearer, out int code)
        {
            HttpWebRequest r = (HttpWebRequest)WebRequest.Create(url);
            r.UserAgent = "HamRadioLink/" + App.Version + " (F5PBG)"; r.Timeout = 60000; r.Method = method;
            if (bearer != null) r.Headers["Authorization"] = "Bearer " + bearer;
            if (body != null) r.ContentType = contentType; return Send(r, body == null ? null : Encoding.UTF8.GetBytes(body), out code);
        }

        // World Radio League : liste des journaux du compte (id, nom) et identifiant du journal par défaut (null si aucun choisi).
        public static List<string[]> WrlLogbooks(string key, out string defId)
        {
            defId = null; List<string[]> l = new List<string[]>(); int code;
            string me = HttpReq("GET", "https://api.worldradioleague.com/v1/me", null, null, key, out code);
            if (code == 401 || code == 403) throw new Exception(Tr.T("World Radio League : clé API refusée ou révoquée."));
            Check("World Radio League", code, me);
            Match md = Regex.Match(me, "\"defaultLogbook\"\\s*:\\s*\\{[^{}]*?\"logbookId\"\\s*:\\s*\"([^\"]+)\""); if (md.Success) defId = md.Groups[1].Value;
            string r = HttpReq("GET", "https://api.worldradioleague.com/v1/logbooks?limit=100", null, null, key, out code);
            Check("World Radio League", code, r); if (code != 200) throw new Exception(Tr.T("World Radio League : ") + code + " " + Short(r));
            foreach (Match m in Regex.Matches(r, "\"id\"\\s*:\\s*\"([0-9a-fA-F\\-]{36})\"[^{}]*?\"name\"\\s*:\\s*\"([^\"]*)\"")) l.Add(new string[] { m.Groups[1].Value, m.Groups[2].Value });
            return l;
        }

        // Journal de destination : celui réglé (wrl.logbook), sinon le journal par défaut du compte, sinon l'unique journal ; plusieurs sans défaut = erreur explicite.
        static string WrlLogbook(string key)
        {
            string lb = App.Cfg.Get("wrl.logbook", "").Trim(); if (lb.Length > 0) return lb;
            string def; List<string[]> l = WrlLogbooks(key, out def);
            if (def != null) return def;
            if (l.Count == 1) return l[0][0];
            if (l.Count == 0) throw new Exception(Tr.T("World Radio League : aucun journal (logbook) trouvé sur votre compte."));
            throw new Exception(Tr.T("World Radio League : plusieurs journaux et aucun par défaut. Choisissez-en un dans Online services (bouton « Mes journaux »)."));
        }
        // World Radio League : clé API (Integrations > Developer API), envoi d'un fichier ADIF en 3 étapes (démarrer l'import, déposer le fichier, suivre le traitement).
        static string WJ(string s) { return "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", " ").Replace("\n", " ").Replace("\t", " ") + "\""; }
        // 1.18 : envoi QSO par QSO (POST /v1/contacts, 60 écritures/min et 5000/jour) ; l'import ADIF n'est limité qu'à 20 par jour.
        public static string UploadWrl(List<Qso> qsos)
        {
            string key = App.Cfg.Get("wrl.key", "").Trim();
            if (key.Length == 0) throw new Exception(Tr.T("World Radio League : clé API à renseigner (Outils > Online services)."));
            Begin(); string lb = WrlLogbook(key); bool nocom = App.Cfg.GetBool("online.nocomment", false); int ok = 0, dup = 0, bad = 0; string lastErr = "";
            foreach (Qso q in qsos)
            {
                List<Dictionary<string, string>> recs = Adif.Parse(Adif.Export(new List<Qso> { q })); Dictionary<string, string> f = recs.Count > 0 ? recs[0] : new Dictionary<string, string>();
                foreach (string k in new List<string>(f.Keys)) f[k] = f[k].Trim();
                string d, t, fr, bd, md; f.TryGetValue("QSO_DATE", out d); f.TryGetValue("TIME_ON", out t); f.TryGetValue("FREQ", out fr); f.TryGetValue("BAND", out bd); f.TryGetValue("MODE", out md);
                string sub; if (f.TryGetValue("SUBMODE", out sub) && sub.Length > 0) md = sub;
                double mhz; string call; f.TryGetValue("CALL", out call);
                if (string.IsNullOrEmpty(call) || string.IsNullOrEmpty(d) || string.IsNullOrEmpty(t) || string.IsNullOrEmpty(md) || !double.TryParse(fr ?? "", System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out mhz) || string.IsNullOrEmpty(bd))
                { bad++; Refused.Add(q.Id); lastErr = Tr.T("champ obligatoire manquant (indicatif, date, heure, fréquence, bande ou mode)"); continue; }
                StringBuilder sb = new StringBuilder("{\"programId\":\"HamRadioLink\"" + (lb.Length > 0 ? ",\"logbookId\":" + WJ(lb) : "") + ",\"call\":" + WJ(call) +
                    ",\"timestamp\":{\"qsoDate\":" + WJ(d) + ",\"timeOn\":" + WJ(t.Length >= 6 ? t.Substring(0, 6) : t.Substring(0, Math.Min(4, t.Length))) + "}" +
                    ",\"freq\":" + mhz.ToString("0.######", System.Globalization.CultureInfo.InvariantCulture) + ",\"band\":" + WJ(bd.ToLowerInvariant()) + ",\"mode\":" + WJ(md));
                string v;
                if (f.TryGetValue("RST_SENT", out v) && v.Length > 0 && v.Length <= 10) sb.Append(",\"rstSent\":" + WJ(v));
                if (f.TryGetValue("RST_RCVD", out v) && v.Length > 0 && v.Length <= 10) sb.Append(",\"rstRcvd\":" + WJ(v));
                if (f.TryGetValue("TX_PWR", out v) && v.Length > 0 && v.Length <= 20) sb.Append(",\"txPwr\":" + WJ(v));
                if (!nocom && f.TryGetValue("COMMENT", out v) && v.Length > 0) sb.Append(",\"notes\":" + WJ(v.Length > 2000 ? v.Substring(0, 2000) : v));
                if (f.TryGetValue("NAME", out v) && v.Length > 0) sb.Append(",\"name\":" + WJ(v.Length > 255 ? v.Substring(0, 255) : v));
                if (f.TryGetValue("QTH", out v) && v.Length > 0) sb.Append(",\"qth\":" + WJ(v.Length > 100 ? v.Substring(0, 100) : v));
                if (f.TryGetValue("STATE", out v) && v.Length > 0) sb.Append(",\"state\":" + WJ(v.Length > 50 ? v.Substring(0, 50) : v));
                string grid = @"^[A-Ra-r]{2}(?:[0-9]{2}(?:[A-Xa-x]{2}(?:[0-9]{2})?)?)?$";
                if (f.TryGetValue("GRIDSQUARE", out v) && Regex.IsMatch(v, grid)) sb.Append(",\"gridsquare\":" + WJ(v));
                if (f.TryGetValue("MY_GRIDSQUARE", out v) && Regex.IsMatch(v, grid)) sb.Append(",\"myGridsquare\":" + WJ(v));
                if (f.TryGetValue("STATION_CALLSIGN", out v) && v.Length > 0) sb.Append(",\"stationCallsign\":" + WJ(v));
                if (f.TryGetValue("OPERATOR", out v) && v.Length > 0 && v.Length <= 100) sb.Append(",\"operator\":" + WJ(v));
                sb.Append("}"); string body = sb.ToString();
                for (int tr = 0; ; tr++)
                {
                    int code; string r = HttpReq("POST", "https://api.worldradioleague.com/v1/contacts", body, "application/json", key, out code);
                    if (code == 200 || code == 201) { ok++; Accepted.Add(q.Id); break; }
                    if (code == 409 && r.Contains("DUPLICATE_CONTACT")) { dup++; Accepted.Add(q.Id); break; }
                    if (code == 401 || code == 403) throw new Exception(Tr.T("World Radio League : clé API refusée ou révoquée (arrêt)."));
                    if (code == 429)
                    {
                        if (r.IndexOf("daily", StringComparison.OrdinalIgnoreCase) >= 0 || tr >= 2) throw new Exception(Tr.T("World Radio League : quota atteint (") + ok + Tr.T(" envoyés), réessayez plus tard."));
                        System.Threading.Thread.Sleep(62000); continue;
                    }
                    if (code == 409 && tr < 3) { System.Threading.Thread.Sleep(5000); continue; }   // journal verrouillé un instant
                    if (code >= 500 && tr < 2) { System.Threading.Thread.Sleep(5000); continue; }
                    Check("World Radio League", code, r);
                    if (code == 404 || code == 422 && r.Contains("LOGBOOK_REQUIRED")) throw new Exception(Tr.T("World Radio League : ") + code + " " + Short(r));
                    bad++; lastErr = code + " " + Short(r); No("World Radio League", q, lastErr); break;
                }
                if (Fake == null) System.Threading.Thread.Sleep(1100);   // 60 écritures par minute au plus
            }
            return Tr.T("World Radio League : ") + ok + Tr.T(" QSO transmis") + (dup > 0 ? ", " + dup + Tr.T(" déjà présents") : "") + (bad > 0 ? ", " + bad + Tr.T(" refusés (") + lastErr + ")" : "") + ".";
        }
        // ancien envoi par import ADIF (limité à 20 imports par jour) : conservé, plus utilisé
        public static string UploadWrlImport(List<Qso> qsos)
        {
            string key = App.Cfg.Get("wrl.key", "").Trim();
            if (key.Length == 0) throw new Exception(Tr.T("World Radio League : clé API à renseigner (Outils > Online services)."));
            string adif = ExportOnline(qsos); int code; string r = ""; string lb = WrlLogbook(key);
            for (int t = 0; t < 12; t++)   // un seul import à la fois par compte : on attend si un autre est en cours
            {
                r = HttpReq("POST", "https://api.worldradioleague.com/v1/imports", "{\"programId\":\"HamRadioLink\"" + (lb.Length > 0 ? ",\"logbookId\":\"" + lb + "\"" : "") + "}", "application/json", key, out code);
                if (code == 200 || code == 201) break;
                if (code == 409 && t < 11) { System.Threading.Thread.Sleep(10000); continue; }
                if (code == 401 || code == 403) throw new Exception(Tr.T("World Radio League : clé API refusée ou révoquée (arrêt)."));
                if (code == 429) throw new Exception(Tr.T("World Radio League : trop de requêtes ou quota d'import du jour atteint, réessayez plus tard."));
                throw new Exception(Tr.T("World Radio League : ") + code + " " + Regex.Replace(r, "\\s+", " ").Trim());
            }
            Match mid = Regex.Match(r, "\"id\"\\s*:\\s*\"([^\"]+)\""), mu = Regex.Match(r, "\"url\"\\s*:\\s*\"([^\"]+)\"");
            if (!mid.Success || !mu.Success) throw new Exception(Tr.T("World Radio League : réponse inattendue ") + Regex.Replace(r, "\\s+", " ").Trim());
            string up = mu.Groups[1].Value.Replace("\\u0026", "&").Replace("\\/", "/");
            HttpReq("PUT", up, adif, "text/plain", null, out code);   // dépôt du fichier : sans clé API
            if (code < 200 || code >= 300) throw new Exception(Tr.T("World Radio League : dépôt du fichier refusé (") + code + ").");
            for (int i = 0; i < 60; i++)   // suivi : toutes les 3 s, 3 minutes au plus
            {
                System.Threading.Thread.Sleep(3000);
                r = HttpReq("GET", "https://api.worldradioleague.com/v1/imports/" + mid.Groups[1].Value, null, null, key, out code);
                Match ms = Regex.Match(r, "\"status\"\\s*:\\s*\"(\\w+)\""); string st = ms.Success ? ms.Groups[1].Value : "";
                if (st == "complete" || st == "complete_with_errors") return Tr.T("World Radio League : ") + qsos.Count + Tr.T(" QSO transmis (les doublons sont ignorés par le service).");
                if (st == "failed" || st == "rejected" || st == "expired" || st == "cancelled")
                {
                    Match me = Regex.Match(r, "\"errorCode\"\\s*:\\s*\"(\\w+)\""); throw new Exception(Tr.T("World Radio League : import ") + st + (me.Success ? " (" + me.Groups[1].Value + ")" : ""));
                }
            }
            throw new Exception(Tr.T("World Radio League : le traitement de l'import dépasse 3 minutes ; vérifiez sur le site."));
        }

        // HamQSO : envoi UDP à sens unique (un datagramme ADIF par QSO) vers udp.hamqso.app, sur le port personnel affiché dans l'appli HamQSO. Le serveur ne répond jamais : pas de confirmation d'arrivée. 30 QSO par minute au plus.
        public static string UploadHamqso(List<Qso> qsos)
        {
            string host = App.Cfg.Get("hamqso.host", "").Trim(); if (host.Length == 0) host = "udp.hamqso.app"; int port;
            if (!int.TryParse(App.Cfg.Get("hamqso.port", "").Trim(), out port) || port < 1 || port > 65535) throw new Exception(Tr.T("HamQSO : port à renseigner (Outils > Online services ; il est affiché dans l'appli HamQSO)."));
            Begin(); int ok = 0;
            try
            {
                using (System.Net.Sockets.UdpClient u = new System.Net.Sockets.UdpClient())
                {
                    u.Connect(host, port);
                    foreach (Qso q in qsos)
                    {
                        byte[] b = Encoding.UTF8.GetBytes(AdifBody(q)); u.Send(b, b.Length); ok++; Accepted.Add(q.Id);
                        System.Threading.Thread.Sleep(2100);   // 30 QSO par minute et par port au plus
                    }
                }
            }
            catch (System.Net.Sockets.SocketException ex) { throw new NetDown("HamQSO : " + ex.Message); }
            return Tr.T("HamQSO : ") + ok + Tr.T(" envoyés (UDP : pas de confirmation d'arrivée ; l'état est dans l'appli HamQSO).");
        }

        public static string UploadEqsl(List<Qso> qsos)
        {
            string u = App.Cfg.Get("eqsl.user", ""), p = App.Cfg.Get("eqsl.pass", ""); if (u.Length == 0) throw new Exception(Tr.T("eQSL : identifiant et mot de passe à renseigner."));
            Begin(); int ok = 0, dup = 0; string msg = "";
            foreach (Qso q in qsos)   // une fiche par requête, au fur et à mesure
            {
                string adif = OneAdif(new List<Qso> { q }); int eoh = adif.IndexOf("<EOH>");
                string body = "<EQSL_USER:" + u.Length + ">" + u + "<EQSL_PSWD:" + p.Length + ">" + p + "<PROGRAMID:12>HamRadioLink<EOH>" + adif.Substring(eoh + 5);
                string r = Http("https://www.eqsl.cc/qslcard/ImportADIF.cfm", "ADIFData=" + Enc(body), 60000), why = Short(r); if (why.Length == 0) throw new NetDown("eQSL : " + Tr.T("réponse vide"));
                Match m = Regex.Match(r, "Result:\\s*(\\d+)\\s*out of", RegexOptions.IgnoreCase);
                if (m.Success && ToInt(m.Groups[1].Value) > 0) { ok++; Accepted.Add(q.Id); }
                else if (Regex.IsMatch(why, "(?i)duplicate")) { dup++; Accepted.Add(q.Id); }   // déjà sur eQSL
                else if (Regex.IsMatch(why, "(?i)no match on|eqsl_?(user|pswd)|password")) throw new Exception(Tr.T("eQSL : ") + why);
                else { Match e = Regex.Match(why, "(?i)(warning|error)\\b.*"); msg = e.Success ? e.Value : why; No("eQSL", q, msg); }
            }
            return Total(Tr.T("eQSL : "), ok, dup, msg);
        }

        // Lance TQSL en lisant sa sortie AU FIL DE L'EAU (sinon, sur un gros fichier, le tuyau se remplit et TQSL reste bloqué) ; code = -1 si délai dépassé
        public static string RunTqsl(string exe, string args, int timeoutMs, out int code)
        {
            ProcessStartInfo psi = new ProcessStartInfo(exe, args) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true, RedirectStandardOutput = true };
            StringBuilder sb = new StringBuilder(); object lk = new object();
            using (Process p = Process.Start(psi))
            {
                p.OutputDataReceived += (s, e) => { if (e.Data != null) lock (lk) sb.AppendLine(e.Data); }; p.ErrorDataReceived += (s, e) => { if (e.Data != null) lock (lk) sb.AppendLine(e.Data); };
                p.BeginOutputReadLine(); p.BeginErrorReadLine();
                if (!p.WaitForExit(timeoutMs)) { try { p.Kill(); } catch { } code = -1; } else { p.WaitForExit(); code = p.ExitCode; }
            }
            lock (lk) return sb.ToString();
        }

        // Contacts réellement signés dans un fichier .tq8 (du texte compressé : une fiche tCONTACT par contact, avec l'indicatif, la date et l'heure) ; null = contenu non reconnu
        public static HashSet<int> SignedIn(string tq8, List<Qso> l)
        {
            try
            {
                string t; using (FileStream fs = File.OpenRead(tq8)) using (System.IO.Compression.GZipStream z = new System.IO.Compression.GZipStream(fs, System.IO.Compression.CompressionMode.Decompress)) using (StreamReader sr = new StreamReader(z, Encoding.UTF8)) t = sr.ReadToEnd();
                Dictionary<string, List<int>> want = new Dictionary<string, List<int>>();
                foreach (Qso q in l) { DateTime d; if (!DateTime.TryParse(q.S("COL_TIME_ON"), CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) continue; string k = q.S("COL_CALL").Trim().ToUpperInvariant() + d.ToString("|yyyy-MM-dd HH:mm"); List<int> x; if (!want.TryGetValue(k, out x)) want[k] = x = new List<int>(); x.Add(q.Id); }
                HashSet<int> got = new HashSet<int>();
                foreach (Dictionary<string, string> r in Adif.Parse(t))
                {
                    string ty, c, d, h; if (!r.TryGetValue("REC_TYPE", out ty) || ty != "tCONTACT") continue; r.TryGetValue("CALL", out c); r.TryGetValue("QSO_DATE", out d); r.TryGetValue("QSO_TIME", out h); if (c == null || d == null || h == null || h.Length < 5) return null;
                    List<int> x; if (!want.TryGetValue(c.Trim().ToUpperInvariant() + "|" + d.Trim() + " " + h.Substring(0, 5), out x)) return null; foreach (int i in x) got.Add(i);
                }
                return got.Count > 0 ? got : null;
            }
            catch { return null; }
        }
        // Contacts que TQSL laisse de côté (hors des dates du certificat ou de la « Station Location ») : signature sans envoi, lue dans le fichier produit, sinon retrouvés en coupant le lot en deux
        static void Unsigned(string tqsl, string loc, List<Qso> l, HashSet<int> bad)
        {
            if (l.Count == 0) return; string f = Path.Combine(Path.GetTempPath(), "hrl-lotw-" + Guid.NewGuid().ToString("N") + ".adi"), o = Path.ChangeExtension(f, ".tq8"); int code; HashSet<int> got = null;
            try { File.WriteAllText(f, ExportOnline(l), new UTF8Encoding(false)); RunTqsl(tqsl, "-d -q -a all -l \"" + loc + "\" -o \"" + o + "\" \"" + f + "\"", 180000, out code); if (code == 9) got = SignedIn(o, l); }
            finally { try { File.Delete(f); } catch { } try { File.Delete(o); } catch { } }
            if (code == 0) return; if (code == 8) { foreach (Qso q in l) bad.Add(q.Id); return; }
            if (code != 9) throw new Exception("TQSL code " + code);
            if (got != null) { foreach (Qso q in l) if (!got.Contains(q.Id)) bad.Add(q.Id); return; }
            if (l.Count == 1) { bad.Add(l[0].Id); return; }
            int h = l.Count / 2; Unsigned(tqsl, loc, l.GetRange(0, h), bad); Unsigned(tqsl, loc, l.GetRange(h, l.Count - h), bad);
        }

        // LoTW : TQSL signe et envoie (tqsl.exe doit être installé et la « Station Location » créée)
        public static string UploadLotw(List<Qso> qsos)
        {
            string tqsl = App.Cfg.Get("lotw.tqsl", "C:\\Program Files (x86)\\TrustedQSL\\tqsl.exe"), loc = App.Cfg.Get("lotw.location", ""); Begin();
            if (!File.Exists(tqsl)) throw new Exception(Tr.T("TQSL introuvable : ") + tqsl + Tr.T(" (Tools > Online services)."));
            if (loc.Length == 0) throw new Exception(Tr.T("LoTW : nom de la « Station Location » de TQSL à renseigner."));
            string f = Path.Combine(Path.GetTempPath(), "hrl-lotw-" + Guid.NewGuid().ToString("N") + ".adi"); int code; string o;
            try { File.WriteAllText(f, ExportOnline(qsos), new UTF8Encoding(false)); o = RunTqsl(tqsl, "-d -q -a all -u -l \"" + loc + "\" \"" + f + "\"", 600000, out code); }
            finally { try { File.Delete(f); } catch { } }
            if (code == -1) throw new Exception(Tr.T("TQSL : délai dépassé (il attend peut-être le mot de passe de votre certificat)."));
            if (code == 11) throw new NetDown(Tr.T("LoTW : ") + Tr.T("TQSL n'a pas pu joindre le serveur"));
            if (code != 0 && code != 8 && code != 9) throw new Exception(Tr.T("TQSL code ") + code + " : " + Short(o));
            HashSet<int> bad = new HashSet<int>();      // 8 = aucun contact signé, 9 = certains laissés de côté : ils ne sont pas sur LoTW, donc pas marqués « envoyés »
            if (code == 8) foreach (Qso q in qsos) bad.Add(q.Id); else if (code == 9) try { Unsigned(tqsl, loc, qsos, bad); } catch (Exception ex) { bad.Clear(); HamRadioLink.CatLog.Event("envoi en ligne", "LoTW : contacts laissés de côté par TQSL non retrouvés : " + ex.Message); }
            foreach (Qso q in qsos) if (bad.Contains(q.Id)) Refused.Add(q.Id); else Accepted.Add(q.Id);
            return Tr.T("LoTW : ") + (qsos.Count - bad.Count) + Tr.T(" QSO signés et envoyés par TQSL") + (bad.Count > 0 ? ", " + bad.Count + Tr.T(" refusé(s) : date hors de la période de votre certificat ou de la « Station Location »") : "") + ".";
        }
    }

    // Panne du réseau ou du service (pas de réponse, erreur 5xx, trop de demandes) : ce n'est pas un refus du contact, l'envoi reprendra plus tard.
    public class NetDown : Exception { public NetDown(string m) : base(m) { } }

    // Réglages des services en ligne
    public class OnlineForm : Form
    {
        readonly Dictionary<string, TextBox> t = new Dictionary<string, TextBox>();
        ComboBox cLook; CheckBox kNoCom;
        readonly Panel body = new Panel { Dock = DockStyle.Fill, AutoScroll = true }, foot = new Panel { Dock = DockStyle.Bottom, Height = 46 };
        readonly Dictionary<string, string> pend = new Dictionary<string, string>(); string pendLook; bool pendNoCom; bool hasPend;
        public OnlineForm()
        {
            AutoScaleMode = AutoScaleMode.None; Text = Tr.T("Online services"); Size = new Size(560, 560); StartPosition = FormStartPosition.CenterParent; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; Font = Ui.Normal;
            Controls.Add(body); Controls.Add(foot);   // le bas de la fenêtre (services ajoutés, OK, Annuler) reste toujours visible ; seul le haut défile
            Ui.Lbl(foot, Tr.T("Service en ligne :"), 12, 9); Button bAdd = null; bAdd = Ui.Btn(foot, Tr.T("Ajouter"), 138, 8, 80, 28, (s, e) => AddSvc()); Ui.Btn(foot, Tr.T("Supprimer"), bAdd.Right + 6, 8, 90, 28, (s, e) => DelSvc());
            Button ok = Ui.Btn(foot, "OK", 360, 8, 80, 28, (s, e) => Save()); Ui.Btn(foot, Tr.T("Annuler"), 450, 8, 80, 28, (s, e) => { DialogResult = DialogResult.Cancel; Close(); }); AcceptButton = ok;
            int h = Build(); ClientSize = new Size(560, Math.Min(h + 46, Screen.PrimaryScreen.WorkingArea.Height - 80));
        }
        // Remplit la zone qui défile ; renvoie sa hauteur. Les saisies non validées sont conservées d'une reconstruction à l'autre.
        int Build()
        {
            if (t.Count > 0) { hasPend = true; pend.Clear(); foreach (KeyValuePair<string, TextBox> kv in t) pend[kv.Key] = kv.Value.Text; pendLook = cLook.Text; pendNoCom = kNoCom.Checked; }
            body.Controls.Clear(); t.Clear(); int y = 12;
            Ui.Lbl(body, Tr.T("Recherche d'indicatif :"), 12, y); cLook = Ui.Combo(body, 160, y - 2, 120, new[] { "HamQTH", "QRZ.com", Tr.T("(aucune)") }); cLook.Text = pendLook ?? (App.Cfg.Get("lookup.service", "HamQTH") == "QRZ" ? "QRZ.com" : App.Cfg.Get("lookup.service", "HamQTH")); y += 30;
            Row(Tr.T("Identifiant :"), "lookup.user", ref y, false); Row(Tr.T("Mot de passe :"), "lookup.pass", ref y, true); y += 6;
            Ui.Lbl(body, Tr.T("QRZ.com Logbook"), 12, y); y += 22; Row(Tr.T("Clé API :"), "qrzlog.key", ref y, true); y += 6;
            Ui.Lbl(body, Tr.T("Club Log"), 12, y); y += 22; Row(Tr.T("Indicatif :"), "clublog.call", ref y, false); Row(Tr.T("Jeton (cl_…) :"), "clublog.token", ref y, true);
            Ui.Btn(body, Tr.T("Demander un jeton"), 160, y - 2, 200, 26, (s, e) => { try { System.Diagnostics.Process.Start("https://clublog.org/edituser.php?tab=api"); } catch (Exception ex) { MessageBox.Show(ex.Message); } });
            Ui.Btn(body, Tr.T("Aide"), 370, y - 2, 80, 26, (s, e) => ShowHelp(Tr.T("Pour envoyer vos QSO vers Club Log, il faut un jeton personnel :\n\n1. Cliquez sur « Demander un jeton » : la page de Club Log s'ouvre dans votre navigateur (connectez-vous à votre compte si besoin).\n2. Dans « Label », tapez un nom pour reconnaître ce jeton, par exemple HamRadioLink (le nom est libre).\n3. Cliquez sur « Create token ».\n4. Le jeton (il commence par cl_) s'affiche UNE SEULE FOIS : copiez-le tout de suite avec le bouton de copie, sans espace en trop.\n5. Collez-le ici dans le champ « Jeton », vérifiez votre indicatif, puis cliquez sur OK.\n\nLe jeton se traite comme un mot de passe : ne le montrez à personne. Un jeton inutilisé pendant 6 mois est supprimé par Club Log ; il suffit alors d'en créer un nouveau."))); y += 32;
            Ui.Lbl(body, Tr.T("HRDLog.net (code d'envoi reçu par e-mail)"), 12, y); y += 22; Row(Tr.T("Indicatif :"), "hrdlog.call", ref y, false); Row(Tr.T("Code d'envoi :"), "hrdlog.code", ref y, true); y += 6;
            Ui.Lbl(body, "QRZCQ.com", 12, y); y += 22; Row(Tr.T("Indicatif :"), "qrzcq.call", ref y, false); Row(Tr.T("Clé API :"), "qrzcq.key", ref y, true);
            Ui.Btn(body, Tr.T("Aide"), 160, y - 2, 80, 26, (s, e) => ShowHelp(Tr.T("Pour envoyer vos QSO vers QRZCQ.com, il faut votre clé API :\n\n1. Connectez-vous à votre compte sur qrzcq.com dans votre navigateur.\n2. Cliquez sur l'onglet \"Manage\" en haut à droite de la page.\n3. Repérez la clé API (API Key) et copiez-la, sans espace en trop.\n4. Collez-la ici dans le champ \"Clé API\", vérifiez votre indicatif, puis cliquez sur OK.\n\nLa clé se traite comme un mot de passe : ne la montrez à personne. QRZCQ n'accepte pas plus d'un envoi par minute : le programme attend tout seul entre deux envois."))); y += 32;
            Ui.Lbl(body, "HamQTH", 12, y); y += 22; Row(Tr.T("Identifiant :"), "hamqth.user", ref y, false); Row(Tr.T("Mot de passe :"), "hamqth.pass", ref y, true); y += 6;
            Ui.Lbl(body, "World Radio League", 12, y); y += 22; Row(Tr.T("Clé API :"), "wrl.key", ref y, true);
            Row(Tr.T("Journal (facultatif) :"), "wrl.logbook", ref y, false);
            Ui.Btn(body, Tr.T("Mes journaux"), 160, y - 2, 160, 26, (s, e) => PickWrl());
            Ui.Btn(body, Tr.T("Demander une clé"), 326, y - 2, 164, 26, (s, e) => { try { System.Diagnostics.Process.Start("https://app.worldradioleague.com/integration/"); } catch (Exception ex) { MessageBox.Show(ex.Message); } });
            Ui.Btn(body, Tr.T("Aide"), 496, y - 2, 56, 26, (s, e) => ShowHelp(Tr.T("Pour envoyer vos QSO vers World Radio League, il faut une clé API :\n\n1. Cliquez sur « Demander une clé » : la page de WRL s'ouvre dans votre navigateur (connectez-vous à votre compte).\n2. Ouvrez « Integrations », rubrique « Developer API », puis cliquez sur « Generate API key ».\n3. La clé (elle commence par wrl_live_) n'est affichée QU'UNE SEULE FOIS : copiez-la tout de suite, sans espace en trop.\n4. Collez-la ici dans le champ « Clé API », puis cliquez sur OK.\n\nLa clé se traite comme un mot de passe : ne la montrez à personne. Les QSO sont envoyés sous forme de fichier ADIF ; les doublons sont ignorés par le service."))); y += 32;
            Ui.Lbl(body, "eQSL.cc", 12, y); y += 22; Row(Tr.T("Identifiant :"), "eqsl.user", ref y, false); Row(Tr.T("Mot de passe :"), "eqsl.pass", ref y, true); y += 6;
            Ui.Lbl(body, "HamQSO", 12, y); y += 22; Row(Tr.T("Port personnel :"), "hamqso.port", ref y, true); Row(Tr.T("Adresse (facultatif) :"), "hamqso.host", ref y, false);
            Ui.Btn(body, Tr.T("Aide"), 160, y - 2, 80, 26, (s, e) => ShowHelp(Tr.T("Pour envoyer vos QSO vers HamQSO :\n\n1. Dans l'appli HamQSO : Profil, « Station et log », « Recevoir d'autres logiciels », puis activez « Recevoir les QSO d'autres logiciels ».\n2. L'appli affiche votre adresse (udp.hamqso.app) et votre PORT personnel : recopiez le port ici.\n3. Laissez « Adresse » vide, sauf si l'appli indique autre chose.\n\nLe port se traite comme un mot de passe : celui qui le connaît peut envoyer des QSO sous votre indicatif. Si vous changez de port dans l'appli (« Changer de port »), recopiez le nouveau port ici : l'ancien est refusé. L'indicatif de la station (STATION_CALLSIGN) de chaque QSO doit être le vôtre (les /P et préfixes sont acceptés), sinon HamQSO le refuse. L'envoi est en UDP : le serveur ne répond jamais, donc aucune confirmation ; les refus (doublon, indicatif…) s'affichent dans l'appli HamQSO. Maximum 30 QSO par minute : le programme espace les envois."))); y += 32;
            Ui.Lbl(body, Tr.T("LoTW (TQSL)"), 12, y); y += 22; Row(Tr.T("tqsl.exe :"), "lotw.tqsl", ref y, false); Row(Tr.T("Station Location :"), "lotw.location", ref y, false);
            foreach (CustomSvc cs in CustomSvcs.All())
            {
                CustomSvc c = cs; Ui.Lbl(body, c.Name, 12, y); Ui.Lbl(body, Tr.T("(service ajouté)"), 12 + TextRenderer.MeasureText(c.Name, Ui.Normal).Width + 14, y); y += 22;
                Ui.Lbl(body, Tr.T("Adresse :"), 24, y); Ui.Lbl(body, c.Url, 160, y, 380); Ui.Btn(body, Tr.T("Modifier"), 160, y + 22, 100, 26, (s, e) => EditSvc(c)); y += 58;
            }
            y += 6; kNoCom = Ui.Chk(body, Tr.T("Ne pas transmettre les commentaires"), 12, y, 520); kNoCom.Checked = hasPend ? pendNoCom : App.Cfg.GetBool("online.nocomment", false); y += 30;   // valable pour tous les envois en ligne
            body.AutoScrollMinSize = new Size(0, y); return y;
        }
        void Rebuild() { Build(); }
        void AddSvc() { using (CustomSvcForm f = new CustomSvcForm(null)) { if (f.ShowDialog(this) == DialogResult.OK) Rebuild(); } }
        void EditSvc(CustomSvc c) { using (CustomSvcForm f = new CustomSvcForm(c)) { if (f.ShowDialog(this) == DialogResult.OK) Rebuild(); } }
        // Seuls les services ajoutés par l'utilisateur se suppriment ; ceux fournis avec le programme restent.
        void DelSvc()
        {
            List<CustomSvc> l = CustomSvcs.All();
            if (l.Count == 0) { MessageBox.Show(this, Tr.T("Aucun service ajouté par vous : les services fournis avec le programme ne peuvent pas être supprimés."), Text); return; }
            using (Form f = new Form { Text = Tr.T("Supprimer un service en ligne"), ClientSize = new Size(400, 130), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, Font = Ui.Normal })
            {
                Ui.Lbl(f, Tr.T("Service à supprimer :"), 12, 14); List<string> nm = new List<string>(); foreach (CustomSvc c in l) nm.Add(c.Name); ComboBox cb = Ui.Combo(f, 160, 12, 228, nm); cb.SelectedIndex = 0;
                Ui.Lbl(f, Tr.T("Ses réglages et sa colonne dans le journal disparaissent (les QSO ne sont pas touchés)."), 12, 44, 376).Height = 36;
                Button ok = Ui.Btn(f, Tr.T("Supprimer"), 210, 88, 90, 28, (s, e) => f.DialogResult = DialogResult.OK); Ui.Btn(f, Tr.T("Annuler"), 308, 88, 80, 28, (s, e) => f.DialogResult = DialogResult.Cancel); f.CancelButton = null;
                if (f.ShowDialog(this) != DialogResult.OK) return;
                CustomSvc d = l[cb.SelectedIndex]; if (!Ui.Ask(this, Tr.T("Supprimer le service « ") + d.Name + Tr.T(" » ?"))) return;
                CustomSvcs.Remove(d.Id); Rebuild();
            }
        }
        // Liste les journaux (logbooks) du compte World Radio League et remplit le champ « Journal » avec celui choisi.
        void PickWrl()
        {
            string key = t["wrl.key"].Text.Trim(); if (key.Length == 0) { MessageBox.Show(this, Tr.T("Saisissez d'abord la clé API."), "World Radio League"); return; }
            try
            {
                Cursor = Cursors.WaitCursor; string def; List<string[]> l = Online.WrlLogbooks(key, out def); Cursor = Cursors.Default;
                if (l.Count == 0) { MessageBox.Show(this, Tr.T("Aucun journal trouvé sur ce compte."), "World Radio League"); return; }
                Form f = new Form(); f.Text = Tr.T("Mes journaux World Radio League"); f.StartPosition = FormStartPosition.CenterParent; f.FormBorderStyle = FormBorderStyle.FixedDialog; f.MaximizeBox = false; f.MinimizeBox = false; f.Font = Ui.Normal; f.ClientSize = new Size(460, 250);
                ListBox lb = new ListBox { Left = 12, Top = 12, Width = 436, Height = 190 }; foreach (string[] x in l) lb.Items.Add(x[1] + (x[0] == def ? Tr.T("  (par défaut)") : "")); lb.SelectedIndex = 0; f.Controls.Add(lb);
                Button ok = new Button { Text = "OK", Left = 270, Top = 212, Width = 85 }; ok.DialogResult = DialogResult.OK; Button no = new Button { Text = Tr.T("Annuler"), Left = 363, Top = 212, Width = 85 }; no.DialogResult = DialogResult.Cancel; f.Controls.Add(ok); f.Controls.Add(no); f.AcceptButton = ok; f.CancelButton = no;
                if (f.ShowDialog(this) == DialogResult.OK && lb.SelectedIndex >= 0) t["wrl.logbook"].Text = l[lb.SelectedIndex][0];
            }
            catch (Exception ex) { Cursor = Cursors.Default; MessageBox.Show(this, ex.Message, "World Radio League"); }
        }

        Form helpFrm;
        // Aide non bloquante : fenêtre à part (Show, pas ShowDialog), les autres fenêtres restent utilisables.
        void ShowHelp(string txt)
        {
            if (helpFrm != null && !helpFrm.IsDisposed) { helpFrm.Activate(); return; }
            Form h = new Form(); helpFrm = h; h.Text = Tr.T("Club Log"); h.FormBorderStyle = FormBorderStyle.FixedToolWindow; h.StartPosition = FormStartPosition.CenterParent; h.Font = Ui.Normal; h.ShowInTaskbar = false;
            Label l = new Label(); l.Text = txt; l.AutoSize = false; l.SetBounds(12, 12, 480, 270); h.Controls.Add(l);
            Button b = new Button(); b.Text = "OK"; b.SetBounds(412, 290, 80, 28); b.Click += (s, e) => h.Close(); h.Controls.Add(b);
            h.ClientSize = new Size(504, 330); Ui.CenterOn(h, this); h.Show(this);
        }
        void Row(string label, string key, ref int y, bool pw)
        {
            Ui.Lbl(body, label, 24, y); TextBox b = Ui.Txt(body, 160, y - 2, 360); b.Text = hasPend && pend.ContainsKey(key) ? pend[key] : App.Cfg.Get(key, key == "lotw.tqsl" ? Tr.T("C:\\Program Files (x86)\\TrustedQSL\\tqsl.exe") : ""); b.UseSystemPasswordChar = pw; t[key] = b; y += 28;
        }
        void Save() { App.Cfg.Set("online.nocomment", kNoCom.Checked ? "1" : "0"); App.Cfg.Set("lookup.service", cLook.Text); foreach (KeyValuePair<string, TextBox> kv in t) App.Cfg.Set(kv.Key, kv.Value.Text.Trim()); App.Cfg.Save(); AutoSend.Changed(); DialogResult = DialogResult.OK; Close(); }
    }
}

