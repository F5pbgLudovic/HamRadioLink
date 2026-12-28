using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace HamRadioLink.Journal
{
    // Assistant de première utilisation : station, base de données (MariaDB intégré si aucun MariaDB n'est installé),
    // récupération des réglages de l'autre logiciel, importation de son journal après sauvegarde ADI.
    public class SetupForm : Form
    {
        class Choice { public string Text, Kind; }

        readonly PeerProfile peer; readonly string sysServer; readonly int peerPort;
        readonly Panel[] pages = new Panel[5]; int page;
        readonly Button bBack, bNext, bCancel; readonly Label lblTitle;
        // page 1
        TextBox tCall, tName, tCity, tGrid, tCountry, tZip; Label lblPeerNote;
        // page 2
        readonly List<Choice> choices = new List<Choice>(); readonly List<RadioButton> radios = new List<RadioButton>(); Label lblWhere; TextBox tHost, tPort, tUser, tPass; Panel pChoices, pServer;
        // page 3
        CheckBox kBackup; Label lblBackup; Button bBackup; volatile bool backupBusy;
        // page 4
        TextBox log; ProgressBar bar; volatile bool working, done;
        public bool Completed;

        public SetupForm(bool rerun = false)
        {
            Text = Tr.T("HamRadioLink — Première utilisation"); Font = Ui.Normal; Icon = Ui.AppIcon; ClientSize = new Size(640, 566); StartPosition = FormStartPosition.CenterScreen; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false;
            peer = PeerProfile.Read(); sysServer = Embedded.SystemServer(); peerPort = App.Cfg.GetInt("test.peerport", 0);
            if (peerPort > 0) foreach (PeerDb d in peer.Dbs) if (d.IsMySql) { d.Port = peerPort; d.Database = App.Cfg.Get("test.peerdb", d.Database); }   // essais sur une copie
            if (peer.Found) peer.Probe(0);

            lblTitle = new Label { Left = 20, Top = 12, Width = 600, Height = 28, Font = new Font(Tr.T("Segoe UI"), 13f, FontStyle.Bold) }; Controls.Add(lblTitle);
            for (int i = 0; i < pages.Length; i++) { pages[i] = new Panel { Left = 20, Top = 50, Width = 600, Height = 456, Visible = false }; Controls.Add(pages[i]); }
            bBack = Ui.Btn(this, Tr.T("< Précédent"), 330, 524, 90, 28, (s, e) => Go(-1)); bNext = Ui.Btn(this, Tr.T("Suivant >"), 426, 524, 90, 28, (s, e) => Go(1)); bCancel = Ui.Btn(this, Tr.T("Annuler"), 530, 524, 90, 28, (s, e) => { if (!working) Close(); });
            NavList.Of(this).Ok = bNext; BuildWelcome(); BuildStation(); BuildJournal(); BuildBackup(); BuildInstall();
            Show(0);
            FormClosing += (s, e) => { if ((working || backupBusy) && e.CloseReason == CloseReason.UserClosing) e.Cancel = true; };
        }
        void Post(Action a) { try { if (IsHandleCreated && !IsDisposed) BeginInvoke(a); } catch { } }      // la fenêtre a pu disparaître entre-temps (arrêt du programme)

        // Essai automatique (--setup-test=shared|copy|empty) : parcourt les pages, les photographie dans data\smoke et lance l'installation.
        public bool AutoRun(string kind)
        {
            string dir = Path.Combine(App.DataDir, "smoke"); Directory.CreateDirectory(dir); Show(); 
            Action<string> snap = n => { using (Bitmap b = new Bitmap(Width, Height)) { DrawToBitmap(b, new Rectangle(0, 0, Width, Height)); b.Save(Path.Combine(dir, "assistant-" + n + ".png")); } };
            Action pump = () => { for (int i = 0; i < 6; i++) { Application.DoEvents(); Thread.Sleep(40); } };
            Show(0); pump(); snap("1-bienvenue"); Show(1); pump(); if (tCall.Text.Length == 0) { tCall.Text = "14AB1234"; tGrid.Text = "JN18"; } snap("2-station");
            Show(2); pump(); for (int i = 0; i < radios.Count; i++) radios[i].Checked = choices[i].Kind == (kind == "copy" ? "import" : kind); pump(); snap("3-journal");
            if (NeedsBackup()) { Show(3); pump(); kBackup.Checked = true; snap("4-sauvegarde"); }
            string ta = App.Cfg.Get("test.adif", ""); if (ta.Length > 0) adifJobs.Add(new AdifJob { File = ta, Name = Tr.T("Import test") }); string tb = App.Cfg.Get("test.adif2", ""); if (tb.Length > 0) adifJobs.Add(new AdifJob { File = tb, Name = Tr.T("Second ADI") });
            Show(4); DateTime end = DateTime.UtcNow.AddMinutes(8); while ((working || !log.Text.Contains("Installation terminée")) && !log.Text.Contains("ERREUR") && DateTime.UtcNow < end) { Application.DoEvents(); Thread.Sleep(100); }
            pump(); snap("5-installation"); File.WriteAllText(Path.Combine(dir, "assistant-journal.txt"), log.Text); return log.Text.Contains("Installation terminée");
        }

        // ---------------- pages ----------------
        void BuildWelcome()
        {
            Panel p = pages[0]; StringBuilder sb = new StringBuilder();
            sb.AppendLine(Tr.T("Bienvenue dans HamRadioLink."));
            sb.AppendLine(); sb.AppendLine(Tr.T("Cet assistant prépare le journal de trafic (base de données), vos informations de station et, si l'autre logiciel est présent, reprend ses réglages."));
            sb.AppendLine(); sb.AppendLine(Tr.T("Ce qui a été détecté sur cet ordinateur :"));
            sb.AppendLine(Tr.T("  •  Autre logiciel de journal (réglages et base MariaDB trouvés) : ") + (peer.Found ? Tr.T("oui") + (!peer.Settings.ContainsKey("me.call") || string.IsNullOrEmpty(peer.Settings["me.call"]) ? "" : Tr.T(" (indicatif ") + peer.Settings["me.call"] + ")") : Tr.T("non")));
            sb.AppendLine(Tr.T("  •  MariaDB / MySQL déjà installé : ") + (sysServer ?? Tr.T("non")));
            sb.AppendLine(Tr.T("  •  Base MariaDB intégrée à HamRadioLink : ") + (Embedded.EnginePresent ? Tr.T("présente") + (Embedded.DataReady ? Tr.T(" (journal déjà créé)") : "") : Tr.T("absente")));
            sb.AppendLine();
            if (sysServer != null) sb.AppendLine(Tr.T("MariaDB étant déjà installé, HamRadioLink l'utilisera : rien de plus n'est installé."));
            else sb.AppendLine(Tr.T("Aucun MariaDB n'est installé : HamRadioLink utilisera son propre MariaDB intégré, installé automatiquement dans son dossier (aucun service Windows, aucune action de votre part)."));
            Label l = new Label { Left = 0, Top = 0, Width = 600, Height = 340, Text = sb.ToString() }; p.Controls.Add(l);
        }

        void BuildStation()
        {
            Panel p = pages[1]; int y = 6;
            lblPeerNote = new Label { Left = 0, Top = y, Width = 600, Height = 34, ForeColor = Color.DarkGreen, Text = peer.Found && peer.Settings.ContainsKey("me.call") ? Tr.T("Ces informations ont été reprises de l'autre logiciel : vérifiez-les.") : Tr.T("Renseignez votre station. Elle sert à tous les QSO enregistrés (indicatif, locator).") }; p.Controls.Add(lblPeerNote); y += 44;
            Func<string, string> g = k => { string v; return peer.Settings.TryGetValue(k, out v) ? v : App.Cfg.Get(k, ""); };
            Ui.Lbl(p, Tr.T("Indicatif *"), 0, y); tCall = Ui.Txt(p, 150, y - 2, 200); tCall.Text = g("me.call"); Ui.Lbl(p, Tr.T("radioamateur (F5PBG, DL/F5PBG/P) ou autre (14AB1234)"), 360, y); y += 34;
            Ui.Lbl(p, Tr.T("Locator (QRA) *"), 0, y); tGrid = Ui.Txt(p, 150, y - 2, 120); tGrid.Text = g("me.grid"); Ui.Lbl(p, "ex. IN78TI", 280, y); y += 34;
            Ui.Lbl(p, Tr.T("Nom / opérateur"), 0, y); tName = Ui.Txt(p, 150, y - 2, 300); tName.Text = g("me.name"); y += 34;
            Ui.Lbl(p, Tr.T("Ville (QTH)"), 0, y); tCity = Ui.Txt(p, 150, y - 2, 300); tCity.Text = g("me.city"); y += 34;
            Ui.Lbl(p, Tr.T("Pays"), 0, y); tCountry = Ui.Txt(p, 150, y - 2, 300); tCountry.Text = g("me.country"); y += 34;
            Ui.Lbl(p, Tr.T("Code postal"), 0, y); tZip = Ui.Txt(p, 150, y - 2, 120); tZip.Text = g("me.zip");
        }

        void BuildJournal()
        {
            Panel p = pages[2];
            lblWhere = new Label { Left = 0, Top = 0, Width = 600, Height = 50 }; p.Controls.Add(lblWhere);
            pChoices = new Panel { Left = 0, Top = 56, Width = 600, Height = 200, AutoScroll = true }; p.Controls.Add(pChoices);
            pServer = new Panel { Left = 0, Top = 262, Width = 600, Height = 96 }; p.Controls.Add(pServer);
            // Import manuel de fichiers ADIF (.adi) : chacun devient un NOUVEAU journal (onglet) dont on choisit le nom
            pAdif = new Panel { Left = 0, Top = 352, Width = 600, Height = 96 }; p.Controls.Add(pAdif);
            Ui.Btn(pAdif, Tr.T("Ajouter un fichier ADIF (.adi)..."), 0, 0, 230, 28, (s, e) => PickAdif()); Ui.Btn(pAdif, Tr.T("Retirer le fichier s\u00e9lectionn\u00e9"), 240, 0, 220, 28, (s, e) => RemoveAdif());
            lbAdif = new ListBox { Left = 0, Top = 32, Width = 600, Height = 60, Font = Ui.Normal }; pAdif.Controls.Add(lbAdif);
            lblAdif = new Label { Left = 470, Top = 4, Width = 130, Height = 24, ForeColor = Color.DarkGreen, Text = Tr.T("(facultatif)") }; pAdif.Controls.Add(lblAdif);
            Ui.Lbl(pServer, Tr.T("Serveur MariaDB existant (pour un nouveau journal) :"), 0, 0, 500);
            Ui.Lbl(pServer, Tr.T("Serveur"), 0, 28); tHost = Ui.Txt(pServer, 70, 26, 140); Ui.Lbl(pServer, Tr.T("Port"), 225, 28); tPort = Ui.Txt(pServer, 260, 26, 60);
            Ui.Lbl(pServer, Tr.T("Utilisateur"), 0, 60); tUser = Ui.Txt(pServer, 70, 58, 140); Ui.Lbl(pServer, Tr.T("Mot de passe"), 225, 60); tPass = Ui.Txt(pServer, 310, 58, 160); tPass.UseSystemPasswordChar = true;
        }

        void BuildBackup()
        {
            Panel p = pages[3];
            p.Controls.Add(new Label { Left = 0, Top = 0, Width = 600, Height = 120, Text = Tr.T("Avant de reprendre le journal de l'autre logiciel, faites une SAUVEGARDE ADI par sécurité.\r\n\r\nLe journal de l'autre logiciel n'est que lu (jamais modifié) pendant l'importation, mais une sauvegarde reste indispensable : c'est un fichier .adi que n'importe quel logiciel de trafic peut relire.") });
            bBackup = Ui.Btn(p, Tr.T("Faire la sauvegarde ADI maintenant..."), 0, 130, 280, 30, (s, e) => DoBackup());
            lblBackup = new Label { Left = 0, Top = 168, Width = 600, Height = 50, ForeColor = Color.DarkGreen }; p.Controls.Add(lblBackup);
            kBackup = Ui.Chk(p, Tr.T("J'ai fait une sauvegarde ADI de mon journal (obligatoire pour continuer)"), 0, 232); kBackup.CheckedChanged += (s, e) => bNext.Enabled = kBackup.Checked;
        }

        void BuildInstall()
        {
            Panel p = pages[4]; bar = new ProgressBar { Left = 0, Top = 0, Width = 600, Height = 18, Style = ProgressBarStyle.Marquee, Visible = false }; p.Controls.Add(bar);
            log = new TextBox { Left = 0, Top = 26, Width = 600, Height = 320, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Font = Ui.Mono }; p.Controls.Add(log);
        }

        // ---------------- navigation ----------------
        string[] titles = { "Bienvenue", Tr.T("Votre station"), Tr.T("Votre journal de trafic"), Tr.T("Sauvegarde de votre journal"), "Installation" };
        bool NeedsBackup() { Choice c = Selected(); return c != null && (c.Kind == "import" || c.Kind == "shared"); }
        Choice Selected() { for (int i = 0; i < radios.Count; i++) if (radios[i].Checked) return choices[i]; return null; }

        void Show(int n)
        {
            page = n; for (int i = 0; i < pages.Length; i++) pages[i].Visible = i == n; lblTitle.Text = titles[n];
            bBack.Enabled = n > 0 && n < 4; bNext.Text = n == 3 ? Tr.T("Installer >") : n == 2 && !NeedsBackup() ? Tr.T("Installer >") : Tr.T("Suivant >"); bNext.Enabled = true; bCancel.Text = Tr.T("Annuler");
            if (n == 2) FillJournal();
            if (n == 3) { bNext.Enabled = kBackup.Checked; }
            if (n == 4) { bBack.Enabled = false; bNext.Text = Tr.T("Terminer"); bNext.Enabled = false; bCancel.Enabled = false; Install(); }
        }

        void Go(int d)
        {
            if (d > 0)
            {
                if (page == 1)
                {
                    if (!Input.Callsign(tCall.Text)) { MessageBox.Show(this, Tr.T("Indicatif non valide. Exemples : F5PBG, DL/F5PBG/P, 14AB1234 (lettres, chiffres, au moins un chiffre)."), "HamRadioLink"); return; }
                    if (!Input.Locator(tGrid.Text)) { MessageBox.Show(this, Tr.T("Locator non valide. Format : 2 lettres, 2 chiffres, puis 2 lettres (ex. IN78 ou IN78TI)."), "HamRadioLink"); return; }
                }
                if (page == 2)
                {
                    Choice c = Selected(); if (c == null) return;
                    if (c.Kind == "empty" && sysServer != null) { int pt; if (tHost.Text.Trim().Length == 0 || !int.TryParse(tPort.Text, out pt)) { MessageBox.Show(this, Tr.T("Indiquez le serveur et le port de MariaDB."), "HamRadioLink"); return; } }
                    Show(NeedsBackup() ? 3 : 4); return;
                }
                if (page == 3) { Show(4); return; }
                if (page == 4) { Completed = true; DialogResult = DialogResult.OK; Close(); return; }
                Show(page + 1);
            }
            else Show(page == 3 ? 2 : page - 1);
        }

        // Journaux de l'autre logiciel trouves (MariaDB) : on peut les reprendre tous, chacun devient un onglet du Logbook.
        CheckedListBox clb; readonly List<PeerDb> found = new List<PeerDb>();

        void FillJournal()
        {
            choices.Clear(); radios.Clear(); pChoices.Controls.Clear(); found.Clear(); int y = 0;
            clb = new CheckedListBox { Left = 24, Top = 84, Width = 560, Height = 84, CheckOnClick = true, Font = Ui.Normal }; clb.ItemCheck += (s, e) => BeginInvoke(new Action(Show2));
            foreach (PeerDb d in peer.Dbs) if (d.Count >= 0 && d.IsMySql) { found.Add(d); clb.Items.Add(d.ToString(), true); }
            Action<Choice, bool> add = (c, chk) => { RadioButton r = new RadioButton { Left = 0, Top = y, Width = 580, Height = 28, Text = c.Text, Checked = chk, Font = Ui.Normal }; r.CheckedChanged += (s, e) => Show2(); pChoices.Controls.Add(r); choices.Add(c); radios.Add(r); y += 28; };
            bool any = found.Count > 0;
            if (any)
            {
                add(new Choice { Kind = "import", Text = Tr.T("IMPORTER une copie de chaque journal coché (un onglet par journal ; l'original reste intact)") }, true);
                add(new Choice { Kind = "shared", Text = Tr.T("Utiliser DIRECTEMENT le journal MariaDB existant (partagé avec l'autre logiciel)") }, false);
                pChoices.Controls.Add(new Label { Left = 24, Top = 60, Width = 560, Height = 20, Text = Tr.T("Cochez les journaux à reprendre (décochez ceux que vous ne voulez pas importer) :") }); pChoices.Controls.Add(clb); y = 172;
            }
            add(new Choice { Kind = "empty", Text = Tr.T("Créer un NOUVEAU journal vide.") }, !any);
            string unreadable = ""; foreach (PeerDb d in peer.Dbs) if (d.Count < 0 && d.IsMySql && d.Error.Length > 0) unreadable += "  • " + d.Title + " : " + d.Error + "\r\n";
            lblWhere.Text = (sysServer != null ? Tr.T("MariaDB est déjà installé sur cet ordinateur (") + sysServer + Tr.T(") : HamRadioLink l'utilise.") : Tr.T("Aucun MariaDB installé : HamRadioLink installera et utilisera son MariaDB intégré (automatique)."))
                + (peer.Dbs.Count > 0 ? Tr.T("\r\nJournaux trouvés dans l'autre logiciel : ") + peer.Dbs.Count + (found.Count < peer.Dbs.Count ? Tr.T(" (non lisibles : ") + (peer.Dbs.Count - found.Count) + ")" : "") + "." : "");
            if (unreadable.Length > 0) lblWhere.Text += "\r\n" + unreadable.TrimEnd();
            if (peer.Dbs.Count > 0 && tHost.Text.Length == 0) { PeerDb d0 = peer.Dbs.Find(x => x.IsMySql); if (d0 != null) { tHost.Text = d0.Host; tPort.Text = d0.Port.ToString(); tUser.Text = d0.User; tPass.Text = d0.Password; } }
            if (tHost.Text.Length == 0) { tHost.Text = "127.0.0.1"; tPort.Text = "3306"; tUser.Text = "root"; }
            Show2();
        }
        List<PeerDb> Chosen() { List<PeerDb> l = new List<PeerDb>(); if (clb != null) for (int i = 0; i < clb.Items.Count; i++) if (clb.GetItemChecked(i)) l.Add(found[i]); return l; }
        void Show2()
        {
            Choice c = Selected(); bool importing = c != null && c.Kind != "empty";
            if (clb != null) clb.Enabled = importing; pServer.Visible = sysServer != null && (c == null || c.Kind == "empty");
            bNext.Text = NeedsBackup() ? Tr.T("Suivant >") : Tr.T("Installer >");
        }

        // ---------------- import ADIF manuel : un onglet par fichier ----------------
        class AdifJob { public string File, Name; }
        Panel pAdif; Label lblAdif; ListBox lbAdif; readonly List<AdifJob> adifJobs = new List<AdifJob>();
        void FillAdifList() { lbAdif.Items.Clear(); foreach (AdifJob j in adifJobs) lbAdif.Items.Add(Tr.T("Onglet \u00ab ") + j.Name + " \u00bb  \u2190  " + Path.GetFileName(j.File)); lblAdif.Text = adifJobs.Count == 0 ? Tr.T("(facultatif)") : adifJobs.Count + Tr.T(" fichier(s)"); }
        void PickAdif()
        {
            using (OpenFileDialog d = new OpenFileDialog { Filter = Tr.T("ADIF (*.adi;*.adif)|*.adi;*.adif|Tous|*.*"), Multiselect = true, Title = Tr.T("Fichiers ADIF \u00e0 importer") })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                foreach (string f in d.FileNames)
                {
                    if (adifJobs.Exists(x => x.File == f)) continue;
                    string def = Path.GetFileNameWithoutExtension(f), name = Ui.Prompt(this, Tr.T("Nom du nouvel onglet de journal pour \u00ab ") + Path.GetFileName(f) + " \u00bb :", def);
                    if (name == null || name.Trim().Length == 0) continue;   // annule : ce fichier n'est pas retenu
                    string nm0 = name.Trim(); if (nm0.Length > 22) nm0 = nm0.Substring(0, 22).TrimEnd();   // nom d onglet trop long : raccourci
                    string n = nm0; int k = 2; while (adifJobs.Exists(x => string.Equals(x.Name, n, StringComparison.OrdinalIgnoreCase))) n = nm0 + " " + (k++);
                    adifJobs.Add(new AdifJob { File = f, Name = n });
                }
                FillAdifList();
            }
        }
        void RemoveAdif() { int i = lbAdif.SelectedIndex; if (i < 0 || i >= adifJobs.Count) return; adifJobs.RemoveAt(i); FillAdifList(); }
        // ---------------- sauvegarde ADI ----------------
        void DoBackup()
        {
            List<PeerDb> logs = Chosen(); if (logs.Count == 0 || backupBusy) return;
            using (FolderBrowserDialog d = new FolderBrowserDialog { Description = Tr.T("Dossier où enregistrer les sauvegardes ADI (un fichier par journal)") })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                string dir = d.SelectedPath; backupBusy = true; bBackup.Enabled = false; lblBackup.ForeColor = Color.Black; lblBackup.Text = Tr.T("Sauvegarde en cours...");
                new Thread(() =>
                {
                    string msg, tmp = null; bool ok = false;
                    try
                    {
                        List<string> files = new List<string>(); HashSet<string> used = new HashSet<string>(StringComparer.OrdinalIgnoreCase); long total = 0; int bad = 0;
                        foreach (PeerDb db in logs)
                        {
                            string nm = "sauvegarde-journal-" + System.Text.RegularExpressions.Regex.Replace(db.Title, "[^A-Za-z0-9_-]+", "_"), nu = nm; for (int k = 2; !used.Add(nu); k++) nu = nm + "_" + k;      // deux journaux au même nom simplifié : deux fichiers
                            string file = Path.Combine(dir, nu + "-" + DateTime.Now.ToString("yyyy-MM-dd") + ".adi"), t = db.Title; int n = 0, b; tmp = file + ".tmp";
                            using (StreamWriter w = new StreamWriter(tmp, false, new UTF8Encoding(false)))
                            using (MySqlClient cn = new MySqlClient(db.Host, peerPort > 0 ? peerPort : db.Port, db.User, db.Password, db.Database))
                            {
                                cn.Open(); w.Write(Adif.Head());
                                foreach (List<Qso> p in new PeerLog(cn, db.Database).Pages("", "COL_PRIMARY_KEY ASC", 500, null)) { w.Write(Adif.Records(p, out b)); bad += b; n += p.Count; int m = n; Post(() => lblBackup.Text = Tr.T("Sauvegarde de « ") + t + " » : " + m + " QSO..."); }
                            }
                            if (File.Exists(file)) File.Delete(file); File.Move(tmp, file);      // le fichier ne porte son nom que lorsqu'il est complet
                            files.Add(Path.GetFileName(file) + " (" + n + " QSO)"); total += n;
                        }
                        msg = Tr.T("Sauvegarde terminée : ") + total + Tr.T(" QSO dans ") + files.Count + Tr.T(" fichier(s) de ") + dir + " :  " + string.Join(" ; ", files.ToArray()) + (bad > 0 ? " ; " + bad + Tr.T(" contact(s) défectueux ignoré(s).") : ""); ok = true;
                    }
                    catch (Exception ex) { msg = Tr.T("Échec de la sauvegarde : ") + ex.Message; try { if (tmp != null) File.Delete(tmp); } catch { } }
                    backupBusy = false; Post(() => { bBackup.Enabled = true; lblBackup.ForeColor = ok ? Color.DarkGreen : Color.Firebrick; lblBackup.Text = msg; if (ok) kBackup.Checked = true; });
                }) { IsBackground = true }.Start();
            }
        }

        // ---------------- installation ----------------
        void Log(string s) { Post(() => log.AppendText(s + "\r\n")); }
        static string Slug(string name, string def) { string s = System.Text.RegularExpressions.Regex.Replace(name.ToLowerInvariant(), "[^a-z0-9]+", "_").Trim('_'); return s.Length == 0 ? def : s; }
        // Nombre de contacts de la table du journal dans cette base ; -1 : pas de table
        static long Rows(MySqlClient c, string schema)
        {
            if (c.Scalar("SELECT COUNT(*) FROM information_schema.tables WHERE table_schema=" + MySqlClient.Quote(schema) + " AND table_name=" + MySqlClient.Quote(PeerLog.Table)) != "1") return -1;
            long n; return long.TryParse(c.Scalar("SELECT COUNT(*) FROM " + MySqlClient.Ident(schema) + "." + MySqlClient.Ident(PeerLog.Table)), out n) ? n : 0;
        }
        // Remplit une table vide ; en cas d'échec elle est vidée, pour que l'assistant relancé reparte de zéro au lieu de prendre une copie partielle pour un journal complet
        static void Fill(MySqlClient dst, string schema, Action work)
        {
            try { work(); } catch { try { dst.Exec("TRUNCATE TABLE " + MySqlClient.Ident(schema) + "." + MySqlClient.Ident(PeerLog.Table)); } catch { } throw; }
        }

        void Install()
        {
            working = true; bar.Visible = true; Choice c = Selected(); List<PeerDb> chosen = Chosen(); string call = tCall.Text.Trim().ToUpperInvariant(), grid = tGrid.Text.Trim().ToUpperInvariant();
            string name = tName.Text.Trim(), city = tCity.Text.Trim(), country = tCountry.Text.Trim(), zip = tZip.Text.Trim();
            string host = tHost.Text.Trim(), user = tUser.Text.Trim(), pass = tPass.Text; int port; int.TryParse(tPort.Text, out port); List<AdifJob> adif = new List<AdifJob>(adifJobs);
            List<LogRef> had = new List<LogRef>(App.Logs);      // assistant relancé : les journaux déjà là restent, avec leur nom et leur serveur
            new Thread(() =>
            {
                bool ok = false;
                try
                {
                    Ini cfg = App.Cfg; if (c.Kind == "empty") chosen = new List<PeerDb>();
                    PeerDb firstSql = chosen.Find(x => x.IsMySql);
                    // 1) quel serveur ?
                    string dbHost, dbUser, dbPass, mode; int dbPort;
                    if (sysServer != null || firstSql != null)
                    {
                        mode = "external";
                        if (firstSql != null) { dbHost = firstSql.Host; dbPort = peerPort > 0 ? peerPort : firstSql.Port; dbUser = firstSql.User; dbPass = firstSql.Password; }
                        else { dbHost = host; dbPort = port > 0 ? port : 3306; dbUser = user; dbPass = pass; }
                        Log(Tr.T("MariaDB déjà installé : utilisation du serveur ") + dbHost + ":" + dbPort + ".");
                    }
                    else
                    {
                        mode = "embedded"; dbHost = "127.0.0.1"; dbUser = "root";
                        if (!Embedded.EnginePresent)
                        {
                            Log(Tr.T("Moteur MariaDB absent du dossier : téléchargement de la version officielle..."));
                            Embedded.Release r = Embedded.LatestInBranch("12.3.0"); if (r == null) throw new Exception(Tr.T("Moteur MariaDB introuvable (pas de connexion Internet ?)."));
                            InstallEngineFrom(r);
                        }
                        dbPass = cfg.Get("emb.pass", ""); if (dbPass.Length == 0) dbPass = Embedded.RandomPassword();
                        dbPort = cfg.GetInt("emb.port", 0); if (dbPort == 0) dbPort = Embedded.FreePort(3307);
                        if (!Embedded.DataReady) { Log(Tr.T("Création des données MariaDB intégrées...")); Embedded.InitData(dbPass); }
                        cfg.Set("emb.pass", dbPass); cfg.Set("emb.port", dbPort);
                        Log(Tr.T("Démarrage de MariaDB intégré (port ") + dbPort + ")...");
                        Embedded.Start(dbPort, dbPass);
                    }
                    // 2) journaux : un onglet par journal
                    List<LogRef> logs = new List<LogRef>();      // ceux de cette installation, dans l'ordre ; chacun porte son serveur jusqu'à la fin
                    Func<string, string, LogRef> make = (nm, sch) => new LogRef { Name = nm, Host = dbHost, Port = dbPort, User = dbUser, Pass = dbPass, Schema = sch };
                    Func<LogRef, LogRef> known = r => had.Find(x => App.SameBase(x, r)) ?? logs.Find(x => App.SameBase(x, r));
                    Func<string, string> free = nm => { string u = nm; for (int k = 2; had.Exists(x => string.Equals(x.Name, u, StringComparison.OrdinalIgnoreCase)) || logs.Exists(x => string.Equals(x.Name, u, StringComparison.OrdinalIgnoreCase)); k++) u = nm + " " + k; return u; };
                    using (MySqlClient dst = new MySqlClient(dbHost, dbPort, dbUser, dbPass, ""))
                    {
                        dst.Open();
                        if (chosen.Count == 0 && adif.Count == 0) { LogRef r = make(free(call.Length > 0 ? call : "Journal"), "hamradiolink"); for (int k = 2; known(r) != null; k++) r.Schema = "hamradiolink_" + k; LogSetup.EnsureTable(dst, r.Schema, Log); logs.Add(r); }
                        foreach (PeerDb d in chosen)
                        {
                            if (c.Kind == "shared" && d == firstSql) { LogRef s = make(d.Title, d.Database), s0 = known(s); if (s0 == null) s.Name = free(d.Title); logs.Insert(0, s0 ?? s); Log(Tr.T("Journal existant « ") + d.Title + Tr.T(" » : utilisé directement (structure inchangée).")); continue; }
                            string slug = "hl_" + Slug(d.Title, "log"); LogRef r = make(d.Title, slug); for (int k = 2; logs.Exists(x => App.SameBase(x, r)); k++) r.Schema = slug + "_" + k;      // deux journaux au même nom simplifié
                            LogRef r0 = known(r); if (r0 == null) r.Name = free(d.Title); else r = r0;
                            LogSetup.EnsureTable(dst, r.Schema, Log); long there = Rows(dst, r.Schema);
                            if (there > 0) { Log("« " + d.Title + Tr.T(" » : le journal contient déjà des QSO, importation ignorée pour ne rien dupliquer.") + " (" + there + " / " + d.Count + ")"); logs.Add(r); continue; }
                            Log(Tr.T("Importation de « ") + d.Title + Tr.T(" » (lecture seule de la source)..."));
                            long n = 0; string t = d.Title;
                            using (MySqlClient src = new MySqlClient(d.Host, peerPort > 0 ? peerPort : d.Port, d.User, d.Password, d.Database))
                                Fill(dst, r.Schema, () => { src.Open(); n = LogSetup.Copy(src, d.Database, dst, r.Schema, (x, tot) => { if (x % 5000 < 250) Log("  " + t + " : " + x + " / " + tot + Tr.T(" QSO copiés")); }); });
                            Log("« " + d.Title + " » : " + n + Tr.T(" QSO importés.")); logs.Add(r);
                        }
                        // 2b) fichiers ADIF : chacun dans son propre nouveau journal (onglet), jamais dans un journal existant
                        foreach (AdifJob j in adif)
                        {
                            string slug = "hl_" + Slug(j.Name, "adi"); LogRef r = make(free(j.Name), slug); for (int k = 2; known(r) != null || Rows(dst, r.Schema) > 0; k++) r.Schema = slug + "_" + k;
                            LogSetup.EnsureTable(dst, r.Schema, Log); PeerLog tl = new PeerLog(dst, r.Schema);
                            Log(Tr.T("Import ADIF \u00ab ") + Path.GetFileName(j.File) + Tr.T(" \u00bb dans le nouvel onglet \u00ab ") + r.Name + " \u00bb...");
                            Fill(dst, r.Schema, () => Log("  " + AdifImport.File(tl, j.File, Log).Report())); logs.Add(r);
                        }
                    }
                    // 3) réglages et mise en service, dans le fil de l'interface : la fenêtre du journal est peut-être ouverte
                    Exception end = null; LogRef first = logs[0];
                    Invoke((Action)(() =>
                    {
                        try
                        {
                            App.SetMain(dbHost, dbPort, dbUser, dbPass); cfg.Set("db.mode", mode);
                            foreach (LogRef r in logs) if (!App.Logs.Contains(r)) { r.Host = r.User = r.Pass = ""; r.Port = 0; App.Logs.Add(r); }
                            LogRef.SaveAll(App.Logs); if (first.Hidden) first.Hidden = false;
                            if (peer.Found) { peer.Apply(cfg, false); Log(Tr.T("Réglages repris de l'autre logiciel : ") + peer.Settings.Count + " (station, recherche d'indicatifs, cluster)."); foreach (string n in peer.Notes) Log("  " + n); }
                            cfg.Set("me.call", call); cfg.Set("me.grid", grid); cfg.Set("me.name", name); cfg.Set("me.city", city); cfg.Set("me.country", country); cfg.Set("me.zip", zip);
                            cfg.Set("setup.done", true); App.ConnectTo(first); cfg.Save(); Hub.LogChanged();
                            Log(Tr.T("Connexion au journal « ") + first.Name + " » : " + App.Log.Count("") + " QSO." + (App.Logs.Count > 1 ? Tr.T(" Les ") + (App.Logs.Count - 1) + Tr.T(" autre(s) journal(aux) sont des onglets en haut du Logbook.") : ""));
                        }
                        catch (Exception ex) { end = ex; }
                    }));
                    if (end != null) throw end;
                    Log(""); Log(Tr.T("Installation terminée. Cliquez sur Terminer."));
                    ok = true;
                }
                catch (Exception ex) { Log(""); Log(Tr.T("ERREUR : ") + ex.Message); Log(Tr.T("Vous pouvez fermer cette fenêtre et relancer l'assistant (Help > Setup assistant).")); }
                working = false; Post(() => { bar.Visible = false; bCancel.Enabled = true; bCancel.Text = Tr.T("Fermer"); bNext.Enabled = ok; });
            }) { IsBackground = true }.Start();
        }

        void InstallEngineFrom(Embedded.Release r)
        {
            // Premier téléchargement du moteur : même procédure que la mise à jour, sans serveur à arrêter.
            string tmp = Path.Combine(Path.GetTempPath(), "hrl-mariadb-" + r.Version); Directory.CreateDirectory(tmp); string zip = Path.Combine(tmp, r.FileName);
            Embedded.DownloadVerified(r, zip, Log);
            using (System.IO.Compression.ZipArchive za = System.IO.Compression.ZipFile.OpenRead(zip))
                foreach (System.IO.Compression.ZipArchiveEntry e in za.Entries)
                {
                    int i = e.FullName.IndexOf('/'); if (i < 0 || e.Length == 0) continue; string rel = e.FullName.Substring(i + 1);
                    bool keep = rel.StartsWith("share/") || rel == "COPYING" || (rel.StartsWith("bin/") && Array.IndexOf(Embedded.EngineFiles, rel.Substring(4)) >= 0);
                    if (!keep) continue; string dst = Path.Combine(Embedded.EngineDir, rel.Replace('/', '\\')); Directory.CreateDirectory(Path.GetDirectoryName(dst)); System.IO.Compression.ZipFileExtensions.ExtractToFile(e, dst, true);
                }
            if (!File.Exists(Embedded.Bin("mysqld.exe"))) File.Copy(Embedded.Bin("mariadbd.exe"), Embedded.Bin("mysqld.exe"));
            Log(Tr.T("Moteur MariaDB ") + r.Version + Tr.T(" installé."));
        }
    }
}
