using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace HamRadioLink.Journal
{
    // Service en ligne ajouté par l'utilisateur (Outils > Services en ligne > Ajouter) : envoi des QSO en ADIF par HTTP(S), réglé entièrement par modèles.
    // Balises utilisables dans l'adresse, les en-têtes et le modèle du corps : {CALL} {USER} {PASS} {KEY} {ADIF} {COUNT} {VERSION}.
    public class CustomSvc
    {
        public int Id; public string Name = "", Url = "", Method = "POST", Body = "form", Tpl = "", Hdr = "", Auth = "none", AuthHdr = "X-API-Key", Call = "", User = "", Pass = "", Key = "", Ok = "", Ko = "";
        public int Batch = 50, Pause = 0; public bool ShowCol;   // coche « Afficher la colonne … sent » dans le journal (décochée au départ)
        public string SentKey { get { return "osv" + Id; } }
        public string ColTitle { get { return Name + " sent"; } }
        public string ColSql { get { return "COL_OSV" + Id + "_LOCAL"; } }
    }

    public static class CustomSvcs
    {
        public static readonly string[] Bodies = { "form", "json", "multipart", "raw" }, Auths = { "none", "basic", "bearer", "header" };
        static string P(int id, string f) { return "osv." + id + "." + f; }
        static string Esc(string s) { return (s ?? "").Replace("\\", "\\\\").Replace("\r", "").Replace("\n", "\\n"); }
        static string Unesc(string s) { StringBuilder b = new StringBuilder(); for (int i = 0; i < (s ?? "").Length; i++) { char c = s[i]; if (c == '\\' && i + 1 < s.Length) { char n = s[++i]; b.Append(n == 'n' ? '\n' : n); } else b.Append(c); } return b.ToString(); }
        static int ToInt(string s, int d) { int n; return int.TryParse(s, out n) ? n : d; }

        public static List<CustomSvc> All()
        {
            List<CustomSvc> l = new List<CustomSvc>();
            foreach (string x in App.Cfg.Get("osv.ids", "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)) { int id; if (int.TryParse(x, out id)) { CustomSvc s = Load(id); if (s != null) l.Add(s); } }
            return l;
        }
        public static CustomSvc Load(int id)
        {
            string n = App.Cfg.Get(P(id, "name"), ""); if (n.Length == 0) return null;
            return new CustomSvc
            {
                Id = id, Name = n, Url = App.Cfg.Get(P(id, "url"), ""), Method = App.Cfg.Get(P(id, "method"), "POST"), Body = App.Cfg.Get(P(id, "body"), "form"), Tpl = Unesc(App.Cfg.Get(P(id, "tpl"), "")), Hdr = Unesc(App.Cfg.Get(P(id, "hdr"), "")),
                Auth = App.Cfg.Get(P(id, "auth"), "none"), AuthHdr = App.Cfg.Get(P(id, "authhdr"), "X-API-Key"), Call = App.Cfg.Get(P(id, "call"), ""), User = App.Cfg.Get(P(id, "user"), ""), Pass = App.Cfg.Get(P(id, "pass"), ""), Key = App.Cfg.Get(P(id, "key"), ""),
                Ok = Unesc(App.Cfg.Get(P(id, "ok"), "")), Ko = Unesc(App.Cfg.Get(P(id, "ko"), "")), Batch = ToInt(App.Cfg.Get(P(id, "batch"), "50"), 50), Pause = ToInt(App.Cfg.Get(P(id, "pause"), "0"), 0), ShowCol = App.Cfg.Get(P(id, "showcol"), "") == "1"
            };
        }
        // Enregistre (Id = 0 : nouveau service, un numéro lui est donné ; les numéros ne sont jamais réutilisés)
        public static void Save(CustomSvc s)
        {
            if (s.Id == 0)
            {
                int next = ToInt(App.Cfg.Get("osv.next", "1"), 1); s.Id = next; App.Cfg.Set("osv.next", (next + 1).ToString());
                string ids = App.Cfg.Get("osv.ids", ""); App.Cfg.Set("osv.ids", ids.Length == 0 ? s.Id.ToString() : ids + "," + s.Id);
            }
            int i = s.Id; App.Cfg.Set(P(i, "name"), s.Name); App.Cfg.Set(P(i, "url"), s.Url); App.Cfg.Set(P(i, "method"), s.Method); App.Cfg.Set(P(i, "body"), s.Body); App.Cfg.Set(P(i, "tpl"), Esc(s.Tpl)); App.Cfg.Set(P(i, "hdr"), Esc(s.Hdr));
            App.Cfg.Set(P(i, "auth"), s.Auth); App.Cfg.Set(P(i, "authhdr"), s.AuthHdr); App.Cfg.Set(P(i, "call"), s.Call); App.Cfg.Set(P(i, "user"), s.User); App.Cfg.Set(P(i, "pass"), s.Pass); App.Cfg.Set(P(i, "key"), s.Key);
            App.Cfg.Set(P(i, "ok"), Esc(s.Ok)); App.Cfg.Set(P(i, "ko"), Esc(s.Ko)); App.Cfg.Set(P(i, "batch"), s.Batch.ToString()); App.Cfg.Set(P(i, "pause"), s.Pause.ToString()); App.Cfg.Set(P(i, "showcol"), s.ShowCol ? "1" : "");
            App.Cfg.Save();
        }
        public static void Remove(int id)
        {
            List<string> keep = new List<string>(); foreach (string x in App.Cfg.Get("osv.ids", "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)) if (x != id.ToString()) keep.Add(x);
            App.Cfg.Set("osv.ids", string.Join(",", keep.ToArray()));
            foreach (string f in new[] { "name", "url", "method", "body", "tpl", "hdr", "auth", "authhdr", "call", "user", "pass", "key", "ok", "ko", "batch", "pause", "shown", "showcol" }) App.Cfg.Set(P(id, f), "");
            App.Cfg.Save();
        }
        public static bool Exists(string name, int exceptId) { foreach (CustomSvc s in All()) if (s.Id != exceptId && string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase)) return true; return false; }
        public static CustomSvc BySentKey(string k) { foreach (CustomSvc s in All()) if (s.SentKey == k) return s; return null; }

        // ---------- envoi ----------
        static string Subst(string t, CustomSvc s, string adif, int n, Func<string, string> enc)
        {
            return (t ?? "").Replace("{CALL}", enc(s.Call)).Replace("{USER}", enc(s.User)).Replace("{PASS}", enc(s.Pass)).Replace("{KEY}", enc(s.Key)).Replace("{COUNT}", n.ToString()).Replace("{VERSION}", enc(App.Version)).Replace("{ADIF}", enc(adif));
        }
        static string Raw(string x) { return x; }
        public static string Upload(CustomSvc s, List<Qso> qsos)
        {
            if (s.Url.Trim().Length == 0) throw new Exception(s.Name + Tr.T(" : adresse (URL) à renseigner (Outils > Services en ligne)."));
            string adif = Online.ExportOnline(qsos); int n = qsos.Count;
            string url = Subst(s.Url.Trim(), s, adif, n, Online.Enc);
            HttpWebRequest r = (HttpWebRequest)WebRequest.Create(url);
            r.UserAgent = "HamRadioLink/" + App.Version; r.Timeout = 60000; r.Method = s.Method == "PUT" ? "PUT" : "POST";
            string ctype; byte[] body;
            switch (s.Body)
            {
                case "json": ctype = "application/json"; body = Encoding.UTF8.GetBytes(Subst(s.Tpl.Length == 0 ? "{\"adif\":\"{ADIF}\"}" : s.Tpl, s, adif, n, Online.JEsc)); break;
                case "raw": ctype = "text/plain; charset=utf-8"; body = Encoding.UTF8.GetBytes(Subst(s.Tpl.Length == 0 ? "{ADIF}" : s.Tpl, s, adif, n, Raw)); break;
                case "multipart":
                    {
                        string bd = "----HamRadioLink" + Guid.NewGuid().ToString("N"); ctype = "multipart/form-data; boundary=" + bd; MemoryStream ms = new MemoryStream();
                        foreach (string line in (s.Tpl.Length == 0 ? "file=@ADIF" : s.Tpl).Split('\n'))
                        {
                            int eq = line.IndexOf('='); if (eq <= 0) continue; string k = line.Substring(0, eq).Trim(), v = line.Substring(eq + 1).Trim(); string head;
                            if (v == "@ADIF") { head = "--" + bd + "\r\nContent-Disposition: form-data; name=\"" + k + "\"; filename=\"hamradiolink.adi\"\r\nContent-Type: application/octet-stream\r\n\r\n"; v = adif; }
                            else { head = "--" + bd + "\r\nContent-Disposition: form-data; name=\"" + k + "\"\r\n\r\n"; v = Subst(v, s, adif, n, Raw); }
                            byte[] a = Encoding.UTF8.GetBytes(head + v + "\r\n"); ms.Write(a, 0, a.Length);
                        }
                        byte[] e2 = Encoding.UTF8.GetBytes("--" + bd + "--\r\n"); ms.Write(e2, 0, e2.Length); body = ms.ToArray(); break;
                    }
                default:
                    {
                        ctype = "application/x-www-form-urlencoded"; List<string> parts = new List<string>();
                        foreach (string line in (s.Tpl.Length == 0 ? "adif={ADIF}" : s.Tpl).Split('\n')) { int eq = line.IndexOf('='); if (eq <= 0) continue; parts.Add(Online.Enc(line.Substring(0, eq).Trim()) + "=" + Online.Enc(Subst(line.Substring(eq + 1).Trim(), s, adif, n, Raw))); }
                        body = Encoding.UTF8.GetBytes(string.Join("&", parts.ToArray())); break;
                    }
            }
            // authentification
            if (s.Auth == "basic") r.Headers["Authorization"] = "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes(s.User + ":" + s.Pass));
            else if (s.Auth == "bearer") r.Headers["Authorization"] = "Bearer " + s.Key;
            else if (s.Auth == "header" && s.AuthHdr.Trim().Length > 0) r.Headers[s.AuthHdr.Trim()] = s.Key;
            // en-têtes supplémentaires (« Nom: valeur », une par ligne)
            foreach (string h in (s.Hdr ?? "").Split('\n'))
            {
                int c = h.IndexOf(':'); if (c <= 0) continue; string hn = h.Substring(0, c).Trim(), hv = Subst(h.Substring(c + 1).Trim(), s, adif, n, Raw);
                if (hn.Equals("Content-Type", StringComparison.OrdinalIgnoreCase)) ctype = hv; else if (hn.Equals("User-Agent", StringComparison.OrdinalIgnoreCase)) r.UserAgent = hv; else if (hn.Equals("Accept", StringComparison.OrdinalIgnoreCase)) r.Accept = hv;
                else if (!hn.Equals("Host", StringComparison.OrdinalIgnoreCase) && !hn.Equals("Content-Length", StringComparison.OrdinalIgnoreCase)) r.Headers[hn] = hv;
            }
            r.ContentType = ctype; r.ContentLength = body.Length; using (Stream st = r.GetRequestStream()) st.Write(body, 0, body.Length);
            int code; string resp;
            try { using (HttpWebResponse w = (HttpWebResponse)r.GetResponse()) using (StreamReader sr = new StreamReader(w.GetResponseStream(), Encoding.UTF8)) { code = (int)w.StatusCode; resp = sr.ReadToEnd(); } }
            catch (WebException ex) { HttpWebResponse er = ex.Response as HttpWebResponse; if (er == null) throw new Exception(s.Name + " : " + ex.Message); code = (int)er.StatusCode; using (StreamReader sr = new StreamReader(er.GetResponseStream(), Encoding.UTF8)) resp = sr.ReadToEnd(); }
            bool ok = code >= 200 && code < 300 && (s.Ok.Trim().Length == 0 || Match(resp, s.Ok)) && (s.Ko.Trim().Length == 0 || !Match(resp, s.Ko));
            if (!ok)
            {
                string why = code + " " + Regex.Replace(resp ?? "", "\\s+", " ").Trim(); if (why.Length > 300) why = why.Substring(0, 300);
                if (n == 1) Online.Reject(s.Name, qsos[0], why);
                throw new Exception(s.Name + " : " + why);
            }
            return s.Name + " : " + n + Tr.T(" QSO transmis.");
        }
        static bool Match(string text, string pattern) { try { return Regex.IsMatch(text ?? "", pattern.Trim(), RegexOptions.IgnoreCase | RegexOptions.Singleline); } catch (ArgumentException) { return (text ?? "").IndexOf(pattern.Trim(), StringComparison.OrdinalIgnoreCase) >= 0; } }
    }

    // Fenêtre « Ajouter / Modifier un service en ligne » : nom, adresse, format d'envoi, authentification (aucune, Basic, jeton Bearer, clé en en-tête), identifiants et réponse attendue.
    public class CustomSvcForm : Form
    {
        readonly CustomSvc svc; TextBox tName, tUrl, tTpl, tHdr, tAuthHdr, tCall, tUser, tPass, tKey, tOk, tKo; ComboBox cMethod, cBody, cAuth; NumericUpDown nBatch, nPause; CheckBox cCol; public CustomSvc Result;
        static readonly string[] BodyNames = { "Formulaire (nom=valeur, une ligne par champ)", "JSON (modèle libre)", "Fichier ADIF joint (multipart : nom=valeur, nom=@ADIF)", "Texte brut (modèle libre)" };
        static readonly string[] AuthNames = { "Aucune (balises {USER} {PASS} {KEY} dans l'adresse, le corps ou les en-têtes)", "Basic : identifiant + mot de passe", "Jeton Bearer : clé API / jeton", "Clé API dans un en-tête (nom ci-dessous)" };
        public CustomSvcForm(CustomSvc s)
        {
            svc = s ?? new CustomSvc { Tpl = "call={CALL}\nkey={KEY}\nadif={ADIF}" };
            AutoScaleMode = AutoScaleMode.None; Text = s == null ? Tr.T("Ajouter un service en ligne") : Tr.T("Modifier le service en ligne : ") + s.Name; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; StartPosition = FormStartPosition.CenterParent; Font = Ui.Normal; Icon = Ui.AppIcon;
            Panel body = new Panel { Dock = DockStyle.Fill, AutoScroll = true }, foot = new Panel { Dock = DockStyle.Bottom, Height = 46 }; Controls.Add(body); Controls.Add(foot);
            int y = 10, x = 190, w = 400;
            Ui.Lbl(body, Tr.T("Nom du service :"), 12, y); tName = Ui.Txt(body, x, y, w); tName.Text = svc.Name; y += 28;
            Ui.Lbl(body, Tr.T("Adresse d'envoi (URL) :"), 12, y); tUrl = Ui.Txt(body, x, y, w); tUrl.Text = svc.Url; y += 28;
            Ui.Lbl(body, Tr.T("Méthode HTTP :"), 12, y); cMethod = Ui.Combo(body, x, y, 100, new[] { "POST", "PUT" }); cMethod.Text = svc.Method; y += 28;
            Ui.Lbl(body, Tr.T("Format du corps :"), 12, y); cBody = Ui.Combo(body, x, y, w, TrAll(BodyNames)); cBody.SelectedIndex = Math.Max(0, Array.IndexOf(CustomSvcs.Bodies, svc.Body)); y += 28;
            Ui.Lbl(body, Tr.T("Modèle du corps :"), 12, y); tTpl = Ui.Txt(body, x, y, w, 84); tTpl.Text = svc.Tpl.Replace("\n", "\r\n"); y += 90;
            Ui.Lbl(body, Tr.T("En-têtes (Nom: valeur) :"), 12, y); tHdr = Ui.Txt(body, x, y, w, 52); tHdr.Text = svc.Hdr.Replace("\n", "\r\n"); y += 58;
            Ui.Lbl(body, Tr.T("Authentification :"), 12, y); cAuth = Ui.Combo(body, x, y, w, TrAll(AuthNames)); cAuth.SelectedIndex = Math.Max(0, Array.IndexOf(CustomSvcs.Auths, svc.Auth)); y += 28;
            Ui.Lbl(body, Tr.T("Nom de l'en-tête de la clé :"), 12, y); tAuthHdr = Ui.Txt(body, x, y, w); tAuthHdr.Text = svc.AuthHdr; y += 28;
            Ui.Lbl(body, Tr.T("Indicatif {CALL} :"), 12, y); tCall = Ui.Txt(body, x, y, w); tCall.Text = svc.Call; y += 28;
            Ui.Lbl(body, Tr.T("Identifiant {USER} :"), 12, y); tUser = Ui.Txt(body, x, y, w); tUser.Text = svc.User; y += 28;
            Ui.Lbl(body, Tr.T("Mot de passe {PASS} :"), 12, y); tPass = Ui.Txt(body, x, y, w); tPass.Text = svc.Pass; tPass.UseSystemPasswordChar = true; y += 28;
            Ui.Lbl(body, Tr.T("Clé API / jeton {KEY} :"), 12, y); tKey = Ui.Txt(body, x, y, w); tKey.Text = svc.Key; tKey.UseSystemPasswordChar = true; y += 28;
            Ui.Lbl(body, Tr.T("Réponse attendue (succès) :"), 12, y); tOk = Ui.Txt(body, x, y, w); tOk.Text = svc.Ok; y += 28;
            Ui.Lbl(body, Tr.T("Réponse d'échec (si présente) :"), 12, y); tKo = Ui.Txt(body, x, y, w); tKo.Text = svc.Ko; y += 28;
            Ui.Lbl(body, Tr.T("QSO par envoi :"), 12, y); nBatch = new NumericUpDown { Left = x, Top = y, Width = 70, Minimum = 1, Maximum = 100, Value = Math.Max(1, Math.Min(100, svc.Batch)), Font = Ui.Normal }; body.Controls.Add(nBatch);
            Ui.Lbl(body, Tr.T("Pause entre deux envois (s) :"), x + 90, y); nPause = new NumericUpDown { Left = x + 290, Top = y, Width = 70, Minimum = 0, Maximum = 600, Value = Math.Max(0, Math.Min(600, svc.Pause)), Font = Ui.Normal }; body.Controls.Add(nPause); y += 32;
            cCol = Ui.Chk(body, Tr.T("Afficher dans le journal la colonne « nom sent » (envoyé / non envoyé à ce service)"), 12, y, 590); cCol.Checked = svc.ShowCol; y += 30;
            Label h = Ui.Lbl(body, Tr.T("Balises : {CALL} {USER} {PASS} {KEY} (vos identifiants ci-dessus), {ADIF} (les QSO au format ADIF), {COUNT} (nombre de QSO), {VERSION}. Elles sont utilisables dans l'adresse, le modèle du corps et les en-têtes. Succès = réponse HTTP 2xx, et, si une « réponse attendue » est indiquée, elle doit apparaître dans la réponse du service (texte ou expression régulière). Les identifiants sont enregistrés tels quels dans les réglages de ce poste."), 12, y, 580); h.AutoSize = false; h.Height = 84; y += 92;
            body.AutoScrollMinSize = new Size(0, y);
            Button ok = Ui.Btn(foot, "OK", 420, 8, 80, 28, (a, b) => Save()); Ui.Btn(foot, Tr.T("Annuler"), 510, 8, 80, 28, (a, b) => { DialogResult = DialogResult.Cancel; Close(); }); AcceptButton = null;
            ClientSize = new Size(610, Math.Min(y + 46, Screen.PrimaryScreen.WorkingArea.Height - 80));
        }
        static string[] TrAll(string[] a) { string[] r = new string[a.Length]; for (int i = 0; i < a.Length; i++) r[i] = Tr.T(a[i]); return r; }
        void Save()
        {
            string n = tName.Text.Trim();
            if (n.Length == 0 || n.IndexOfAny(new[] { ',', ';', '=', '|' }) >= 0) { MessageBox.Show(this, Tr.T("Donnez un nom au service (sans virgule, point-virgule, = ni |)."), Text); return; }
            if (CustomSvcs.Exists(n, svc.Id)) { MessageBox.Show(this, Tr.T("Ce nom est déjà utilisé par un autre service ajouté."), Text); return; }
            if (!Regex.IsMatch(tUrl.Text.Trim(), "^https?://", RegexOptions.IgnoreCase)) { MessageBox.Show(this, Tr.T("L'adresse doit commencer par http:// ou https://"), Text); return; }
            svc.Name = n; svc.Url = tUrl.Text.Trim(); svc.Method = cMethod.Text; svc.Body = CustomSvcs.Bodies[Math.Max(0, cBody.SelectedIndex)]; svc.Tpl = tTpl.Text.Replace("\r", "").TrimEnd('\n'); svc.Hdr = tHdr.Text.Replace("\r", "").TrimEnd('\n');
            svc.Auth = CustomSvcs.Auths[Math.Max(0, cAuth.SelectedIndex)]; svc.AuthHdr = tAuthHdr.Text.Trim(); svc.Call = tCall.Text.Trim(); svc.User = tUser.Text.Trim(); svc.Pass = tPass.Text; svc.Key = tKey.Text.Trim();
            svc.Ok = tOk.Text.Trim(); svc.Ko = tKo.Text.Trim(); svc.Batch = (int)nBatch.Value; svc.Pause = (int)nPause.Value; svc.ShowCol = cCol.Checked;
            CustomSvcs.Save(svc); Result = svc; DialogResult = DialogResult.OK; Close();
        }
    }
}
