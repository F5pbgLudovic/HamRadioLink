using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace HamRadioLink.Journal
{
    // Un service en ligne à alimenter (envoi par lots)
    public class SendSvc
    {
        public string Key, Name; public Func<List<Qso>, string> Fn; public int Batch, PauseMs; public Func<Qso, bool> Skip; public string Mark;   // Mark : "eqsl" / "lotw" / "clublog" = état « envoyé » à mettre à jour
        public Action<SendSvc, string, List<Qso>> OnFail;   // OnFail(service, message d'erreur, QSO restant à envoyer) : appelé dans le fil de l'interface
        public List<Qso> Done = new List<Qso>(); public bool Failed; public int Bad; public ProgressBar Bar; public Label Lbl;
        public List<Qso> Queue = new List<Qso>(); public HashSet<int> Pending = new HashSet<int>(); public int Total, Since; public bool Active; public DateTime LastEnd;   // 2.23 : file des QSO à envoyer (on peut en ajouter pendant l'envoi), Since = QSO envoyés depuis la dernière pause de session
    }

    // « Envoyer à tous les logs en ligne » : fenêtre NON bloquante qui montre la progression de chaque service ; l'envoi tourne sur un autre fil.
    public class SendAllForm : Form
    {
        readonly List<SendSvc> svcs; readonly List<Qso> qsos; volatile bool cancel, running; readonly TextBox log; readonly Button bCancel; readonly Label head;
        readonly SynchronizationContext ui; public Action<List<SendSvc>> Finished; public Action<SendSvc, List<Qso>, HashSet<int>> BatchDone;   // appelé dans le fil de l'interface, même si la fenêtre est fermée

        public SendAllForm(List<SendSvc> s, List<Qso> q)
        {
            svcs = s; initial = new List<SendSvc>(s); qsos = q; ui = SynchronizationContext.Current;
            Text = Tr.T("Envoi aux logs en ligne"); ClientSize = new Size(560, 150 + 34 * s.Count + 170); StartPosition = FormStartPosition.CenterParent; Font = Ui.Normal; Icon = Ui.AppIcon; FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; ShowInTaskbar = true;
            head = Ui.Lbl(this, qsos.Count + Tr.T(" QSO à envoyer. Vous pouvez continuer à utiliser le journal pendant l'envoi."), 12, 12, 536); head.Height = 36;
            rowY = 56; foreach (SendSvc v in svcs) AddRow(v); int y = rowY;
            log = new TextBox { Left = 12, Top = y + 4, Width = 536, Height = 150, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Font = Ui.Mono }; Controls.Add(log);
            bCancel = Ui.Btn(this, Tr.T("Annuler l'envoi"), 12, y + 164, 150, 28, (a, b) => { if (running) { if (MessageBox.Show(this, Tr.T("Des envois sont encore en cours. Interrompre les transferts non terminés ?"), Tr.T("Envoi"), MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return; cancel = true; bCancel.Enabled = false; Say(Tr.T("Annulation demandée : le lot en cours se termine…")); } else Close(); });
            ClientSize = new Size(560, y + 204);
            FormClosing += (a, b) => { if (running) { if (MessageBox.Show(this, Tr.T("Des envois sont encore en cours. Interrompre les transferts non terminés ?"), Tr.T("Envoi"), MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) { b.Cancel = true; return; } cancel = true; } };
        }

        int rowY;
        void AddRow(SendSvc v)
        {
            v.Lbl = Ui.Lbl(this, v.Name + " : en attente", 12, rowY, 536); { SendSvc vv = v; v.Lbl.Click += (a, b) => { if (vv.Failed || vv.Bad > 0) GoToError(vv); }; }
            v.Bar = new ProgressBar { Left = 12, Top = rowY + 20, Width = 536, Height = 12, Minimum = 0, Maximum = Math.Max(1, qsos.Count) }; Controls.Add(v.Bar); rowY += 42;
        }

        public void Start() { running = true; Current = this; Thread th = new Thread(Run) { IsBackground = true, Name = "envoi-en-ligne", Priority = ThreadPriority.BelowNormal }; th.Start(); }

        void Post(Action a) { try { if (ui != null) ui.Post(delegate { try { a(); } catch { } }, null); } catch { } }
        void Say(string t) { Post(delegate { if (!IsDisposed) Append(DateTime.Now.ToString("HH:mm:ss") + "  " + t + "\r\n"); }); }

        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, IntPtr l);
        const int WM_SETREDRAW = 0x0B, EM_GETFIRSTVISIBLELINE = 0xCE, EM_LINESCROLL = 0xB6, EM_GETLINECOUNT = 0xBA;
        // Ajoute une ligne au rapport : l'ascenseur ne bouge pas tant que l'utilisateur ne l'a pas replacé tout en bas (alors le rapport suit).
        void Append(string t)
        {
            int first = (int)SendMessage(log.Handle, EM_GETFIRSTVISIBLELINE, IntPtr.Zero, IntPtr.Zero), total = (int)SendMessage(log.Handle, EM_GETLINECOUNT, IntPtr.Zero, IntPtr.Zero);
            int visible = Math.Max(1, log.ClientSize.Height / Math.Max(1, log.Font.Height));
            bool atBottom = first + visible >= total - 1;
            if (atBottom) { log.AppendText(t); return; }
            int ss = log.SelectionStart, sl = log.SelectionLength;
            SendMessage(log.Handle, WM_SETREDRAW, IntPtr.Zero, IntPtr.Zero);
            log.Select(log.TextLength, 0); log.SelectedText = t; log.Select(ss, sl);
            int now = (int)SendMessage(log.Handle, EM_GETFIRSTVISIBLELINE, IntPtr.Zero, IntPtr.Zero);
            SendMessage(log.Handle, EM_LINESCROLL, IntPtr.Zero, (IntPtr)(first - now));
            SendMessage(log.Handle, WM_SETREDRAW, (IntPtr)1, IntPtr.Zero); log.Invalidate();
        }

        // Clic sur le nombre d'erreurs / refus d'un service : le rapport se place sur la ligne d'erreur suivante de ce service (et revient au début après la dernière).
        readonly Dictionary<SendSvc, int> errPos = new Dictionary<SendSvc, int>();
        void GoToError(SendSvc sv)
        {
            string[] keys = { "ERREUR", "refus", "rejet", "échec", "echec", "erreur" };
            int start; if (!errPos.TryGetValue(sv, out start)) start = 0;
            string txt = log.Text; int best = -1;
            for (int pass = 0; pass < 2 && best < 0; pass++)
            {
                int from = pass == 0 ? start : 0, p = from;
                while (p < txt.Length)
                {
                    int e = txt.IndexOf('\n', p); if (e < 0) e = txt.Length; string line = txt.Substring(p, e - p);
                    bool mine = line.Contains(sv.Name); bool err = false; foreach (string k in keys) if (line.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0) { err = true; break; }
                    if (err && (mine || !line.Contains(" : "))) { best = p; errPos[sv] = e + 1; break; }
                    p = e + 1;
                }
            }
            if (best < 0) { for (int i = 0; i < 2 && best < 0; i++) { int p2 = txt.IndexOf("ERREUR", StringComparison.OrdinalIgnoreCase); if (p2 >= 0) best = txt.LastIndexOf('\n', p2) + 1; } }
            if (best < 0) return;
            int ee = txt.IndexOf('\r', best); if (ee < 0) ee = txt.Length;
            log.Focus(); log.Select(best, ee - best); log.ScrollToCaret();
        }

        static readonly object gate = new object(); static bool gateBusy;
        public static bool TryAcquire() { lock (gate) { if (gateBusy) return false; gateBusy = true; return true; } }
        public static void Release() { lock (gate) gateBusy = false; }
        public static bool InUse { get { lock (gate) return gateBusy; } }
        // 2.23 : les services sont servis EN MÊME TEMPS (un fil par service) ; un seul lot à la fois par service (WireFor), car l'envoi automatique des contacts qui arrivent et l'envoi manuel
        // partagent le même service. L'envoi automatique reste prioritaire : l'envoi manuel (ex. 5000 QSO) attend entre deux lots tant que AutoWaiting > 0, puis reprend.
        static readonly Dictionary<string, object> wires = new Dictionary<string, object>();
        public static object WireFor(string key) { lock (wires) { string k = key ?? ""; object o; if (!wires.TryGetValue(k, out o)) { o = new object(); wires[k] = o; } return o; } }
        public static int AutoWaiting;
        public const int SessionSize = 100, SessionPauseMs = 3000;   // envoi par sessions de 100 QSO, 3 s de pause entre deux sessions

        // 2.23 : un nouvel envoi demandé pendant qu'un autre tourne est AJOUTÉ à la fenêtre ouverte : service déjà terminé = il repart avec les nouveaux QSO, service en cours = les QSO s'ajoutent à sa file,
        // service absent = une nouvelle ligne apparaît. Retourne faux si aucun envoi n'est en cours (l'appelant ouvre alors sa propre fenêtre).
        public static SendAllForm Current;
        public static bool TryJoin(List<SendSvc> news, List<Qso> list) { SendAllForm c = Current; return c != null && !c.IsDisposed && c.Join(news, list); }

        readonly List<SendSvc> initial; readonly object life = new object(); int active; bool started, acquired;
        public bool Join(List<SendSvc> news, List<Qso> list)
        {
            lock (life)
            {
                if (!running || cancel || IsDisposed) return false;
                int tot = 0;
                foreach (SendSvc n in news)
                {
                    SendSvc s = n.Key == null ? null : svcs.Find(x => x.Key == n.Key);
                    if (s == null) { s = n; svcs.Add(s); AddRow(s); log.Top += 42; bCancel.Top += 42; ClientSize = new Size(ClientSize.Width, ClientSize.Height + 42); }
                    else s.Skip = n.Skip;
                    s.Failed = false;
                    int add = Enqueue(s, list); tot += add; Say(s.Name + " : " + add + Tr.T(" QSO ajoutés à l'envoi en cours")); UpdateBar(s); StartWorker(s);
                }
                head.Text = Tr.T("Envoi en cours : des QSO ont été ajoutés (") + tot + "). " + Tr.T("Vous pouvez continuer à utiliser le journal pendant l'envoi.");
                BringToFront();
                return true;
            }
        }

        // Met en file les QSO d'un service (hors ceux déjà marqués envoyés et ceux déjà en attente) ; retourne le nombre ajouté.
        int Enqueue(SendSvc s, List<Qso> list)
        {
            List<Qso> mine = s.Skip == null ? list : list.FindAll(x => !s.Skip(x));
            if (mine.Count < list.Count) { Qso ex0 = list.Find(x => s.Skip != null && s.Skip(x)); Say(s.Name + " : " + (list.Count - mine.Count) + " QSO ignorés car déjà marqués envoyés sur " + list.Count + (ex0 != null ? " (ex. n° " + ex0.Id + ", date " + ex0.S("COL_TIME_ON") + ", indicatif " + ex0.S("COL_CALL") + ")" : "")); }
            int add = 0; lock (life) { foreach (Qso q in mine) if (s.Pending.Add(q.Id)) { s.Queue.Add(q); add++; } s.Total += add; }
            return add;
        }

        void UpdateBar(SendSvc sv) { int total = Math.Max(1, sv.Total), n = sv.Done.Count, bad = sv.Bad; Post(delegate { if (!IsDisposed) { sv.Bar.Maximum = total; sv.Bar.Value = Math.Min(total, n); sv.Lbl.Text = sv.Name + " : " + (n - bad) + " / " + sv.Total + (bad > 0 ? " (" + bad + " refusés)" : ""); } }); }

        // Service sans rien à envoyer (file vide, aucun travailleur) : la barre est pleine, comme un transfert terminé.
        void MarkEmpty(SendSvc s)
        {
            if (s.Active || s.Queue.Count > 0 || s.Total != 0) return;
            Post(delegate { if (!IsDisposed) { s.Lbl.Text = s.Name + " : " + Tr.T("rien à envoyer, tous déjà marqués envoyés") + " (0 / 0)"; s.Bar.Maximum = 1; s.Bar.Value = 1; } });
        }

        void StartWorker(SendSvc s)   // appelé sous « life »
        {
            if (!started || cancel || s.Active) return;
            if (s.Queue.Count == 0) { MarkEmpty(s); return; }
            s.Active = true; active++;
            new Thread(delegate() { try { RunSvc(s); } catch (Exception ex) { s.Failed = true; Say(s.Name + " : ERREUR : " + ex.Message); EndSvc(s, true); } }) { IsBackground = true, Name = "envoi-" + s.Key, Priority = ThreadPriority.BelowNormal }.Start();
        }

        void Run()
        {
            bool told = false;   // un seul envoi à la fois (manuel ou automatique) : les autres attendent leur tour, sans conflit
            while (!cancel) { if (TryAcquire()) { acquired = true; break; } if (!told) { told = true; Say(Tr.T("Un autre envoi (automatique ou manuel) est en cours : celui-ci démarrera ensuite.")); Post(delegate { if (!IsDisposed) head.Text = Tr.T("En attente de la fin d'un autre envoi…"); }); } Thread.Sleep(1000); }
            if (acquired && told) Post(delegate { if (!IsDisposed) head.Text = qsos.Count + Tr.T(" QSO à envoyer. Vous pouvez continuer à utiliser le journal pendant l'envoi."); });
            foreach (SendSvc s in initial) { if (cancel) break; Enqueue(s, qsos); UpdateBar(s); }   // services de départ ; ceux ajoutés par Join ont reçu leurs propres QSO
            bool end = false;
            lock (life) { started = true; foreach (SendSvc s in svcs) StartWorker(s); if (active == 0) { running = false; end = true; } }
            if (end) Finish();
        }

        // Dernier service terminé : on libère le droit d'envoyer et on annonce la fin.
        void Finish()
        {
            if (acquired) { acquired = false; Release(); }
            Post(delegate { if (!IsDisposed) { bCancel.Enabled = true; bCancel.Text = Tr.T("Fermer"); head.Text = cancel ? Tr.T("Envoi interrompu.") : Tr.T("Envoi terminé."); } Action<List<SendSvc>> f = Finished; if (f != null) f(svcs); });
        }

        // Fin du fil d'un service (sous « life » sauf appel direct) : il s'arrête seulement si sa file est vide, sinon il continue (QSO ajoutés entre-temps).
        void EndSvc(SendSvc s, bool force)
        {
            bool end = false;
            lock (life) { s.Active = false; if (force) { s.Queue.Clear(); s.Pending.Clear(); } active--; if (active == 0) { running = false; end = true; } }
            if (end) Finish();
        }

        // Envoi d'un service (dans son propre fil) : lots successifs, pauses imposées par le service, reprise sur l'envoi automatique.
        void RunSvc(SendSvc s)
        {
            SendSvc sv = s; Post(delegate { if (!IsDisposed) sv.Lbl.Text = sv.Name + " : envoi en cours…"; }); Say(s.Name + " : début");
            int bsz = Math.Max(1, Math.Min(s.Batch, SessionSize));   // un lot ne dépasse jamais une session
            if (s.Total == 0) UpdateBar(s);
            while (true)
            {
                lock (life)
                {
                    if (cancel || s.Failed || s.Queue.Count == 0)   // fin : l'état est posté ICI, avant de libérer le service, pour qu'un ajout immédiat ne soit pas écrasé
                    {
                        int dn0 = s.Done.Count - s.Bad, tot0 = s.Total; string state = tot0 == 0 ? Tr.T("rien à envoyer, tous déjà marqués envoyés") : s.Failed ? Tr.T("arrêté sur erreur") : (cancel ? "interrompu" : "terminé");
                        Post(delegate { if (!IsDisposed) { sv.Lbl.Text = sv.Name + " : " + state + " (" + dn0 + " / " + tot0 + (sv.Bad > 0 ? ", " + sv.Bad + " refusés" : "") + ")"; sv.Bar.Maximum = Math.Max(1, tot0); if (!sv.Failed && !cancel) sv.Bar.Value = sv.Bar.Maximum; sv.Lbl.Cursor = (sv.Failed || sv.Bad > 0) ? Cursors.Hand : Cursors.Default; } }); Say(s.Name + " : " + state + " (" + dn0 + " / " + tot0 + ")");
                        EndSvc(s, cancel || s.Failed); return;
                    }
                }
                int pause = 0;
                if (s.LastEnd != DateTime.MinValue)
                {
                    pause = s.PauseMs; if (s.Since >= SessionSize) { pause = Math.Max(pause, SessionPauseMs); s.Since = 0; }   // nouvelle session de 100 : pause pour respecter les limites des services en ligne (PauseMs : délai imposé par le service entre deux lots)
                    pause -= (int)(DateTime.UtcNow - s.LastEnd).TotalMilliseconds;
                }
                if (pause > 0)
                {
                    if (pause >= 1000) Say(s.Name + " : lot terminé, pause de " + (pause / 1000) + " s avant le suivant");
                    for (int w = 0; w < pause && !cancel; w += 250) Thread.Sleep(250);
                }
                bool waited = false; while (Thread.VolatileRead(ref AutoWaiting) > 0 && !cancel) { if (!waited) { waited = true; Say(s.Name + " : pause, envoi automatique d'un contact qui vient d'arriver"); } Thread.Sleep(200); }
                if (cancel) continue;
                List<Qso> part; lock (life) { int take = Math.Min(bsz, s.Queue.Count); part = s.Queue.GetRange(0, take); s.Queue.RemoveRange(0, take); foreach (Qso q in part) s.Pending.Remove(q.Id); }
                try
                {
                    string m; int badNow = 0; HashSet<int> refused;   // « refusés » : liste propre au fil de ce service, recopiée tout de suite
                    lock (WireFor(s.Key ?? s.Name)) { m = s.Fn(part); refused = new HashSet<int>(Online.Refused); if (s.Key == "wrl") foreach (Qso rq in part) if (refused.Contains(rq.Id)) badNow++; }
                    s.Done.AddRange(part); s.Bad += badNow; s.Since += part.Count; s.LastEnd = DateTime.UtcNow; Say(m); List<Qso> pp = part; HashSet<int> rr = refused; Post(delegate { Action<SendSvc, List<Qso>, HashSet<int>> bd = BatchDone; if (bd != null) bd(sv, pp, rr); });
                }
                catch (Exception ex)
                {
                    s.Failed = true; Say(s.Name + " : ERREUR : " + ex.Message); string em = ex.Message; List<Qso> rest = new List<Qso>(part); lock (life) rest.AddRange(s.Queue);
                    Post(delegate { Action<SendSvc, string, List<Qso>> h = sv.OnFail; if (h != null) h(sv, em, rest); }); continue;   // la boucle s'arrête au tour suivant (Failed)
                }
                UpdateBar(s);
            }
        }
    }

    // État « envoyé » pour les services sans champ dans la table du journal (Club Log, QRZ.com) : la table est partagée avec d'autres logiciels, on ne la modifie pas ;
    // la liste des QSO envoyés est gardée dans data\journal\<service>-<base>.txt (un numéro de QSO par ligne).
    public static class SentState
    {
        static readonly Dictionary<string, HashSet<int>> sets = new Dictionary<string, HashSet<int>>();
        static string Path_(string svc) { string sch = App.Log != null ? App.Log.Schema : "journal"; foreach (char c in System.IO.Path.GetInvalidFileNameChars()) sch = sch.Replace(c, '_'); return System.IO.Path.Combine(App.DataDir ?? ".", svc + "-" + sch + ".txt"); }
        static HashSet<int> Cur(string svc)
        {
            string p = Path_(svc); HashSet<int> h;
            if (!sets.TryGetValue(p, out h)) { h = new HashSet<int>(); try { if (System.IO.File.Exists(p)) foreach (string l in System.IO.File.ReadAllLines(p)) { int n; if (int.TryParse(l.Trim(), out n)) h.Add(n); } } catch { } sets[p] = h; }
            return h;
        }
        public static bool IsSent(string svc, int id) { lock (sets) return Cur(svc).Contains(id); }
        public static void Unmark(string svc, IEnumerable<int> ids)
        {
            lock (sets)
            {
                HashSet<int> h = Cur(svc); bool ch = false; foreach (int i in ids) if (h.Remove(i)) ch = true;
                if (ch) try { List<string> l = new List<string>(); foreach (int i in h) l.Add(i.ToString()); System.IO.File.WriteAllLines(Path_(svc), l.ToArray()); } catch { }
            }
        }
        public static void Mark(string svc, IEnumerable<int> ids)
        {
            lock (sets)
            {
                HashSet<int> h = Cur(svc); List<string> add = new List<string>(); foreach (int i in ids) if (h.Add(i)) add.Add(i.ToString());
                if (add.Count > 0) try { System.IO.File.AppendAllLines(Path_(svc), add.ToArray()); } catch { }
            }
        }
    }
    public static class ClubLogState { public static bool IsSent(int id) { return SentState.IsSent("clublog", id); } public static void Mark(IEnumerable<int> ids) { SentState.Mark("clublog", ids); } }
    public static class QrzState { public static bool IsSent(int id) { return SentState.IsSent("qrz", id); } public static void Mark(IEnumerable<int> ids) { SentState.Mark("qrz", ids); } }
}