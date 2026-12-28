using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace HamRadioLink.Journal
{
    // Fenêtre de progression NON bloquante d'un traitement long du journal (le reste du programme, télécommande comprise, reste utilisable).
    public class BgTaskForm : Form
    {
        readonly Label lbl; readonly ProgressBar bar; readonly Button btn; volatile bool cancel, running = true; readonly SynchronizationContext ui;
        public BgTaskForm(string title)
        {
            ui = SynchronizationContext.Current; Text = title; ClientSize = new Size(480, 150); StartPosition = FormStartPosition.CenterParent; FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; Font = Ui.Normal; Icon = Ui.AppIcon;
            lbl = Ui.Lbl(this, Tr.T("Traitement en cours…"), 12, 12, 456); lbl.Height = 72; bar = new ProgressBar { Left = 12, Top = 88, Width = 456, Height = 14, Style = ProgressBarStyle.Marquee }; Controls.Add(bar);
            btn = Ui.Btn(this, Tr.T("Annuler"), 12, 112, 120, 28, (s, e) => { if (running) { cancel = true; btn.Enabled = false; lbl.Text = Tr.T("Annulation demandée…"); } else Close(); });
            // croix de la fenêtre : elle attend la fin du paquet en cours ; fermeture du programme ou de Windows : elle ne retient rien, le traitement s'arrête
            FormClosing += (s, e) => { if (running) { if (e.CloseReason == CloseReason.UserClosing) e.Cancel = true; if (!cancel) { cancel = true; btn.Enabled = false; lbl.Text = Tr.T("Annulation demandée…"); } } };
        }
        public bool Cancelled { get { return cancel; } }
        void Post(Action a) { try { if (ui != null) ui.Post(delegate { try { if (!IsDisposed) a(); } catch { } }, null); } catch { } }
        public void Status(string text, int pct) { Post(delegate { lbl.Text = text; if (pct >= 0) { if (bar.Style != ProgressBarStyle.Continuous) bar.Style = ProgressBarStyle.Continuous; bar.Value = Math.Min(100, pct); } }); }
        public void Finish(string msg) { running = false; if (msg == null) { Post(Close); return; } Post(delegate { lbl.Text = msg; bar.Style = ProgressBarStyle.Continuous; bar.Value = 100; btn.Enabled = true; btn.Text = Tr.T("Fermer"); }); }
    }

    public static class Bg
    {
        // Lance « work » sur un autre fil avec SA PROPRE connexion à la base du journal courant (la connexion de l'interface n'est pas partagée).
        // work(log, db, say(texte, pourcentage ou -1), annulé?) -> message final (null : rien à dire, la fenêtre se ferme toute seule). done() est appelé dans le fil de l'interface à la fin.
        // target : journal à traiter quand ce n'est pas forcément celui affiché (l'opérateur a pu changer d'onglet entre-temps).
        public static void Run(Form owner, string title, Func<PeerLog, MySqlClient, Action<string, int>, Func<bool>, string> work, Action done, LogRef target = null)
        {
            LogRef r = target ?? App.CurrentLog; string host, user, pass, schema; int port;
            if (r != null) { App.ServerOf(r, out host, out port, out user, out pass); schema = r.Schema; }
            else { host = App.Cfg.Get("db.host", "127.0.0.1"); port = App.Cfg.GetInt("db.port", 3306); user = App.Cfg.Get("db.user", "root"); pass = App.Cfg.Get("db.pass", ""); schema = App.Cfg.Get("db.schema", "mysql"); }
            BgTaskForm f = new BgTaskForm(title); Ui.CenterOn(f, owner); f.Show(owner); SynchronizationContext ui = SynchronizationContext.Current;
            Thread th = new Thread(delegate()
            {
                string msg; MySqlClient db = null;
                try { Embedded.Wake(host, port); db = new MySqlClient(host, port, user, pass, schema); db.Open(); PeerLog lg = new PeerLog(db, schema); msg = work(lg, db, f.Status, delegate { return f.Cancelled; }); }
                catch (Exception ex) { msg = Tr.T("Erreur : ") + ex.Message; }
                finally { try { if (db != null) db.Dispose(); } catch { } }
                f.Finish(msg); if (ui != null) ui.Post(delegate { try { if (done != null) done(); } catch { } }, null);
            }) { IsBackground = true, Name = "journal-traitement", Priority = ThreadPriority.BelowNormal };
            th.Start();
        }
    }
}
