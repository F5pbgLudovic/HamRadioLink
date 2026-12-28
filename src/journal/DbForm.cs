using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace HamRadioLink.Journal
{
    // « Ouvrir une base » : choix du serveur MariaDB / MySQL et de la base du journal, avec tous les essais utiles
    // (un MariaDB est-il installé ? le moteur intégré est-il là et démarré ? le port répond-il ? la base et la table du journal existent-elles ?).
    public class DbForm : Form
    {
        TextBox host, port, user, pass, schema, name, call, grid, report; Button btnTest, btnGo; volatile bool busy;

        public DbForm()
        {
            Text = Tr.T("Ouvrir une base de journal"); ClientSize = new Size(560, 600); StartPosition = FormStartPosition.CenterParent; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; Font = Ui.Normal; Icon = Ui.AppIcon;
            int y = 14;
            Ui.Lbl(this, Tr.T("Serveur MariaDB / MySQL :"), 12, y); host = Ui.Txt(this, 190, y - 2, 200); host.Text = App.Cfg.Get("db.host", "127.0.0.1");
            Ui.Lbl(this, Tr.T("Port :"), 400, y); port = Ui.Txt(this, 440, y - 2, 60); port.Text = App.Cfg.Get("db.port", "3306"); y += 32;
            Ui.Lbl(this, Tr.T("Utilisateur :"), 12, y); user = Ui.Txt(this, 190, y - 2, 310); user.Text = App.Cfg.Get("db.user", "root"); y += 32;
            Ui.Lbl(this, Tr.T("Mot de passe :"), 12, y); pass = Ui.Txt(this, 190, y - 2, 310); pass.UseSystemPasswordChar = true; pass.Text = App.Cfg.Get("db.pass", ""); y += 32;
            Ui.Lbl(this, Tr.T("Base (schéma) :"), 12, y); schema = Ui.Txt(this, 190, y - 2, 310); schema.Text = App.Cfg.Get("db.schema", "hamradiolink"); y += 32;
            Ui.Lbl(this, Tr.T("Nom du journal :"), 12, y); name = Ui.Txt(this, 190, y - 2, 310); name.Text = App.Cfg.Get("db.name", App.Cfg.Get("me.call", "Journal")); y += 36;
            Ui.Lbl(this, Tr.T("Mon indicatif :"), 12, y); call = Ui.Txt(this, 190, y - 2, 110); call.Text = App.Cfg.Get("me.call", "");
            Ui.Lbl(this, Tr.T("Mon locator :"), 320, y); grid = Ui.Txt(this, 410, y - 2, 90); grid.Text = App.Cfg.Get("me.grid", ""); y += 38;
            btnTest = Ui.Btn(this, Tr.T("Tester"), 12, y, 100, 28, (s, e) => Test());
            Ui.Btn(this, Tr.T("Moteur intégré…"), 120, y, 130, 28, (s, e) => { using (EngineForm f = new EngineForm()) f.ShowDialog(this); });
            y += 36;
            report = new TextBox { Left = 12, Top = y, Width = 536, Height = 600 - y - 50, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Font = Ui.Mono }; Controls.Add(report);
            btnGo = Ui.Btn(this, Tr.T("Se connecter"), 340, 600 - 40, 110, 28, (s, e) => Go());
            Ui.Btn(this, Tr.T("Annuler"), 458, 600 - 40, 90, 28, (s, e) => { DialogResult = DialogResult.Cancel; Close(); });
            AcceptButton = btnGo;
            Shown += (s, e) => Test();
        }

        void Say(string t) { try { BeginInvoke(new Action(() => report.AppendText(t + "\r\n"))); } catch { } }

        // Les essais : un à un, chacun dit ce qu'il a trouvé. Rien n'est modifié (lecture seule).
        void Test()
        {
            if (busy) return; busy = true; btnTest.Enabled = false; report.Text = "";
            string h = host.Text.Trim(), u = user.Text.Trim(), p = pass.Text, sc = schema.Text.Trim(); int pt; if (!int.TryParse(port.Text.Trim(), out pt)) pt = 3306;
            new Thread(() =>
            {
                try
                {
                    string sys = Embedded.SystemServer();
                    Say(Tr.T("1. MariaDB / MySQL installé sur cet ordinateur : ") + (sys ?? Tr.T("non (HamRadioLink peut utiliser son propre MariaDB intégré)")));
                    bool eng = Embedded.EnginePresent;
                    Say(Tr.T("2. Moteur MariaDB intégré à HamRadioLink : ") + (eng ? Tr.T("présent") + (Embedded.DataReady ? Tr.T(", journal intégré créé") : Tr.T(", données pas encore créées")) : Tr.T("absent")) + (App.Cfg.Get("db.mode", "") == "embedded" ? Tr.T("  (c'est le mode actuellement utilisé)") : ""));
                    bool open = Embedded.PortOpen(pt) && (h == "127.0.0.1" || h.ToLowerInvariant() == "localhost");
                    Say(Tr.T("3. Port ") + pt + Tr.T(" sur ") + h + " : " + (h == "127.0.0.1" || h.ToLowerInvariant() == "localhost" ? (open ? Tr.T("un serveur répond") : Tr.T("personne n'écoute (serveur arrêté ou autre port ?)")) : Tr.T("serveur distant, essai de connexion directement")));
                    if (!open && (h == "127.0.0.1" || h.ToLowerInvariant() == "localhost")) { Say(Tr.T("→ Pas de serveur sur ce port : démarrez MariaDB, changez le port, ou utilisez l'assistant (bouton « Importer / partager… » du journal) pour installer le MariaDB intégré.")); return; }
                    using (MySqlClient c = new MySqlClient(h, pt, u, p, ""))
                    {
                        try { c.Open(); } catch (Exception ex) { Say(Tr.T("4. Connexion : ÉCHEC — ") + ex.Message + Tr.T("\r\n→ Vérifiez l'utilisateur et le mot de passe.")); return; }
                        string ver = ""; try { ver = c.Scalar("SELECT VERSION()"); } catch { }
                        Say(Tr.T("4. Connexion : réussie — serveur ") + ver);
                        if (sc.Length == 0) { Say(Tr.T("5. Indiquez le nom de la base (schéma).")); return; }
                        string ex2 = c.Scalar("SELECT COUNT(*) FROM information_schema.schemata WHERE schema_name=" + MySqlClient.Quote(sc));
                        if (ex2 != "1") { Say(Tr.T("5. Base « ") + sc + Tr.T(" » : n'existe pas encore — elle sera créée à la connexion (avec la table du journal).")); return; }
                        Say(Tr.T("5. Base « ") + sc + Tr.T(" » : existe."));
                        string tb = c.Scalar("SELECT COUNT(*) FROM information_schema.tables WHERE table_schema=" + MySqlClient.Quote(sc) + " AND table_name=" + MySqlClient.Quote(PeerLog.Table));
                        if (tb != "1") { Say(Tr.T("6. Table du journal : absente — elle sera créée à la connexion (structure compatible, 122 colonnes).")); return; }
                        string n = c.Scalar("SELECT COUNT(*) FROM " + MySqlClient.Ident(sc) + "." + MySqlClient.Ident(PeerLog.Table));
                        string cols = c.Scalar("SELECT COUNT(*) FROM information_schema.columns WHERE table_schema=" + MySqlClient.Quote(sc) + " AND table_name=" + MySqlClient.Quote(PeerLog.Table));
                        string pk = c.Scalar("SELECT COUNT(*) FROM information_schema.columns WHERE table_schema=" + MySqlClient.Quote(sc) + " AND table_name=" + MySqlClient.Quote(PeerLog.Table) + " AND column_name='COL_PRIMARY_KEY'");
                        Say(Tr.T("6. Table du journal : présente — ") + n + " QSO, " + cols + Tr.T(" colonnes") + (pk == "1" ? Tr.T(" (structure reconnue).") : Tr.T(" : STRUCTURE NON RECONNUE (colonne COL_PRIMARY_KEY absente).")));
                        Say(Tr.T("\r\nTout est prêt : cliquez sur « Se connecter »."));
                    }
                }
                catch (Exception ex) { Say(Tr.T("Erreur : ") + ex.Message); }
                finally { busy = false; try { BeginInvoke(new Action(() => btnTest.Enabled = true)); } catch { } }
            }) { IsBackground = true }.Start();
        }

        void Go()
        {
            string h = host.Text.Trim(), u = user.Text.Trim(), p = pass.Text, sc = schema.Text.Trim(), nm = name.Text.Trim(); int pt;
            if (h.Length == 0 || sc.Length == 0 || !int.TryParse(port.Text.Trim(), out pt) || pt < 1 || pt > 65535) { MessageBox.Show(this, Tr.T("Indiquez le serveur, le port et la base."), "HamRadioLink"); return; }
            if (nm.Length == 0) nm = sc;
            try
            {
                Cursor = Cursors.WaitCursor;
                // d'abord la connexion : tant qu'elle n'a pas réussi, aucun réglage ne change
                using (MySqlClient c = new MySqlClient(h, pt, u, p, "")) { c.Open(); LogSetup.EnsureTable(c, sc, delegate(string s) { Say(s); }); }
                if (App.Logs.Count == 0) App.LoadLogs();
                LogRef to = new LogRef { Name = nm, Host = h, Port = pt, User = u, Pass = p, Schema = sc }, same = App.Logs.Find(x => App.SameBase(x, to)), r = App.Logs.Find(x => string.Equals(x.Name, nm, StringComparison.OrdinalIgnoreCase));
                if (r != null && r != same && same != null) r = same;      // cette base a déjà son onglet, sous un autre nom : c'est lui
                else if (r != null && r != same)
                {
                    string oh, ou, op; int opt; App.ServerOf(r, out oh, out opt, out ou, out op); DialogResult a = MessageBox.Show(this, Tr.T("Le journal « ") + r.Name + Tr.T(" » utilise déjà une autre base : ") + r.Schema + " (" + oh + ":" + opt + ").\r\n\r\n" + Tr.T("Oui : cet onglet passe à la base que vous venez d'indiquer.\r\nNon : un nouvel onglet est ajouté."), "HamRadioLink", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
                    if (a == DialogResult.Cancel) { Cursor = Cursors.Default; return; } if (a == DialogResult.No) { r = null; string n0 = nm; for (int k = 2; App.Logs.Exists(x => string.Equals(x.Name, nm, StringComparison.OrdinalIgnoreCase)); k++) nm = n0 + " " + k; to.Name = nm; }
                }
                if (r == null) r = same;
                // serveur principal (celui des journaux sans serveur propre) : celui-ci s'il n'y en a pas encore, ou si c'est le même avec un nouveau mot de passe ; sinon le journal garde son propre serveur
                string mh = App.Cfg.Get("db.host", ""); bool main = mh.Length == 0 || App.SameServer(mh, App.Cfg.GetInt("db.port", 3306), h, pt);
                App.ConnectTo(to);      // tout est bon : les réglages suivent
                if (main) { App.SetMain(h, pt, u, p); if (App.Cfg.Get("db.mode", "") == "") App.Cfg.Set("db.mode", "external"); to.Host = to.User = to.Pass = ""; to.Port = 0; }
                if (r != null) { if (r != same) LogUndo.Forget(r); r.Host = to.Host; r.Port = to.Port; r.User = to.User; r.Pass = to.Pass; r.Schema = to.Schema; App.CurrentLog = r; App.Cfg.Set("log.current", r.Name); App.Cfg.Set("db.name", r.Name); } else App.Logs.Add(to);
                foreach (LogRef l in App.Logs) if (l.Host.Length > 0 && l.User == u && App.SameServer(l.Host, l.Port, h, pt)) l.Pass = p;      // même serveur, même compte : même mot de passe
                LogRef.SaveAll(App.Logs); App.Cfg.Set("me.call", call.Text.Trim().ToUpperInvariant()); App.Cfg.Set("me.grid", grid.Text.Trim().ToUpperInvariant());
                Cursor = Cursors.Default; App.Cfg.Set("setup.done", true); App.Cfg.Save(); DialogResult = DialogResult.OK; Close();
            }
            catch (Exception ex) { Cursor = Cursors.Default; Ui.Err(this, ex); }
        }
    }
}
