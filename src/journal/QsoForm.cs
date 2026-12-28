using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Text;
using System.Windows.Forms;

namespace HamRadioLink.Journal
{
    // Fenêtre « Add / View » d'un QSO, même disposition que celle de l'autre logiciel Logbook.
    public class QsoForm : Form, INavKeys, INavNote
    {
        public bool NavOwns(Keys k) { return k == Keys.F2 || k == Keys.F3 || k == Keys.F4 || k == Keys.F5 || k == Keys.F7; }      // touches de la fiche : la voix les lui laisse
        // voix : indicatif tapé, ce que la fiche vient de trouver
        public string NavNote(Control c)
        {
            if (!isNew || tCall.Text.Trim().Length < 3 || (c != tCall && c != tLoc)) return null; List<string> o = new List<string>(); int n = prevQsos.Count; if (c == tCall)
            {
                foreach (string s in new[] { VoiceNames.Person(tName.Text), VoiceNames.Place(tCountry.Text, tCall.Text) }) if (s.Length > 0) o.Add(s); DateTime d; if (n > 0 && DateTime.TryParse(prevQsos[0].S("COL_TIME_ON"), CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) o.Add((n == 1 ? "1 contact" : n >= 100 ? "plus de 100 contacts" : n + " contacts") + ", dernier le " + VoiceNames.Date(d)); else o.Add("premier contact");
            }
            if (tDist.Text.Length > 0) o.Add(tDist.Text + " kilomètres"); if (c == tLoc && tAz.Text.Length > 0) o.Add("azimut " + tAz.Text.TrimEnd('°') + " degrés"); return o.Count == 0 ? null : string.Join(", ", o.ToArray());
        }
        readonly Qso orig;
        readonly bool isNew;
        public Qso Result; PeerLog log = App.Log; LogRef logRef = App.CurrentLog; MySqlClient extraDb; ComboBox cLog; List<LogRef> logChoices = new List<LogRef>();   // le journal ouvert quand la fenetre a ete creee (un changement d onglet ne deroute pas l enregistrement)
        Qso loaded;   // contact existant : ce que la fenêtre affichait à l'ouverture ; seules les colonnes changées depuis sont écrites
        DateTimePicker dDate; DateTimePicker dStart, dEnd;
        TextBox tAz, tCall, tName, tComment, tIota, tLoc, tState, tQth, tWpx, tFreq, tCountry, tCont, tDxcc, tCq, tItu, tDist, tVia, tQslMsg, tContest, tSrx, tStx, tNotes, tSub;
        ComboBox cBand, cMode, cSub, tRstS, tRstR;   // RST envoyé / reçu : liste déroulante selon le mode (modifiable à la main)
        ComboBox cQslS, cQslR, cLotwS, cLotwR, cEqslS, cEqslR;
        CheckBox kBand, kMode, kSwl, kEndNow;
        DataGridView prev;
        Button bAdd;
        CheckBox kDeep; bool deepReset; public Action ContactsChanged;
        void DeepOff() { deepReset = true; try { if (kDeep != null) kDeep.Checked = false; } finally { deepReset = false; } }
        // Clic droit sur un ancien contact : ouvrir sa fiche (comme un double clic), supprimer, envoyer sur le cluster
        void PrevMenu(int row, Point p)
        {
            Qso q = PrevAt(row); if (q == null) return; prev.ClearSelection(); prev.Rows[row].Selected = true;
            ContextMenuStrip m = new ContextMenuStrip(); if (OpenQso != null) { m.Items.Add(Tr.T("Ouvrir ce contact"), null, delegate { OpenQso(q); }); m.Items.Add(new ToolStripSeparator()); }
            m.Items.Add(Tr.T("Supprimer le contact"), null, delegate
            {
                if (MessageBox.Show(this, Tr.T("Supprimer le contact ") + q.S("COL_CALL") + " du " + q.S("COL_TIME_ON") + " ?", "Supprimer", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
                try { Dictionary<int, Qso> bef = LogUndo.Snap(log, new[] { q.Id }); log.Delete(new[] { q.Id }); LogUndo.Record("Suppression", log, bef, new[] { q.Id }, logRef); } catch (Exception ex) { Ui.Err(this, ex); return; }
                LoadPrev(); Action a = ContactsChanged; if (a != null) a();
            });
            m.Items.Add(new ToolStripSeparator()); m.Items.Add(Tr.T("Envoyer sur le cluster..."), null, delegate { SpotForm.ForQso(this, q); });
            m.Show(prev, p);
        }
        public void RefreshPrev() { try { if (!IsDisposed) LoadPrev(); } catch { } }
        public Action<Qso> OpenQso;   // double-clic sur un ancien contact : ouvre sa fiche (modifiable, bouton Mise à jour)

        public QsoForm(Qso q, string freqHz, string mode)
        {
            isNew = q == null;
            orig = q ?? new Qso();
            Text = Title();
            Size = new Size(1070, 780); StartPosition = FormStartPosition.CenterParent; Ui.AutoScale(this); Ui.RememberWindow(this, "qso", true); Shown += (s, e) => { StartTrack(); };
            Font = Ui.Normal; KeyPreview = true; BackColor = Color.FromArgb(176, 196, 240);
            Build();
            if (isNew)
            {
                DateTime now = DateTime.UtcNow;
                dDate.Value = now.Date; dStart.Value = now; dEnd.Value = now;
                if (!string.IsNullOrEmpty(freqHz)) SetFreq(freqHz);
                if (!string.IsNullOrEmpty(mode)) cMode.Text = mode;
                SetDefaultRst();
            }
            else { Load(q); loaded = Collect(); Shown += delegate { loaded = Collect(); }; }   // relu une fois la fenêtre affichée : les zones de saisie ont alors leur texte définitif
            bool firstAdd = true; foreach (Form of in Application.OpenForms) if (of is QsoForm && of != this) firstAdd = false;
            if (firstAdd) { int sv; Theme.AddIndex = int.TryParse(App.Cfg.Get("theme.add", ""), out sv) && Theme.IdxOf(sv) >= 0 ? Theme.IdxOf(sv) : Theme.Index; Theme.AddChanged = false; }   // la fenêtre garde son thème : un changement du thème principal ne la touche plus
            FormClosed += (s, e) => { foreach (Form of in Application.OpenForms) if (of is QsoForm && of != this && !of.IsDisposed) return; Theme.AddIndex = -1; Theme.AddChanged = false; Theme.Fire(); };   // le thème de « Add » reste propre à cette fenêtre (mémorisé), la fenêtre principale ne change pas
            Shown += (s, e) => tCall.Focus();
            FormClosed += (s, e) => { callTimer.Dispose(); if (extraDb != null) { try { extraDb.Dispose(); } catch { } } };
        }
        int winNo; public void Number(int n) { winNo = n; Text = Title(); }      // plusieurs fenêtres « Add » ouvertes : elles sont numérotées
        string Title() { AccessibleName = isNew ? "nouveau contact" + (winNo > 1 ? " " + winNo : "") : "fiche du contact"; return (isNew ? Tr.T("Add: ") : Tr.T("View: ")) + (logRef != null ? logRef.Name : App.Cfg.Get("db.name", "")) + (winNo > 0 ? "  (" + winNo + ")" : ""); }

        // Journal de destination du nouveau QSO (si plusieurs journaux) : connexion propre, le journal affiche dans le Logbook ne change pas
        void ChooseLog()
        {
            LogRef r = cLog.SelectedIndex >= 0 && cLog.SelectedIndex < logChoices.Count ? logChoices[cLog.SelectedIndex] : null; if (r == null || r == logRef) return;
            MySqlClient db = null; PeerLog lg = null;
            try
            {
                Cursor = Cursors.WaitCursor;
                if (r == App.CurrentLog && App.Log != null) lg = App.Log;
                else
                {
                    string host, user, pass; int port; App.ServerOf(r, out host, out port, out user, out pass); Embedded.Wake(host, port);
                    db = new MySqlClient(host, port, user, pass, r.Schema) { Quick = true }; db.Open(); lg = new PeerLog(db, r.Schema);
                }
            }
            catch (Exception ex)
            {   // journal injoignable : la fenêtre garde celui qu'elle avait
                Cursor = Cursors.Default; if (db != null) db.Dispose(); Ui.Err(this, ex); int k = logChoices.IndexOf(logRef); if (k >= 0) cLog.SelectedIndex = k; return;
            }
            Cursor = Cursors.Default; if (extraDb != null) extraDb.Dispose(); extraDb = db; log = lg; logRef = r; prevDown = DateTime.MinValue; Text = Title(); LoadPrev();
        }

        void Build()
        {
            Panel top = new Panel { Left = 0, Top = 0, Width = 1060, Height = 350 };
            Controls.Add(top);
            Ui.Lbl(top, "Date:", 8, 12); dDate = new DateTimePicker { Left = 86, Top = 10, Width = 140, Format = DateTimePickerFormat.Short }; top.Controls.Add(dDate);
            Ui.Lbl(top, Tr.T("(F2) Start:"), 8, 40); dStart = TimePick(top, 86, 38);
            bool mdl2 = false; foreach (FontFamily ff in FontFamily.Families) if (ff.Name == "Segoe MDL2 Assets") { mdl2 = true; break; }
            Button bStartNow = new Button { Text = mdl2 ? "" : "↻", Left = 202, Top = 37, Width = 26, Height = 26, Font = new Font(mdl2 ? "Segoe MDL2 Assets" : "Segoe UI Symbol", 10f), FlatStyle = FlatStyle.System, TabStop = false, TextAlign = ContentAlignment.MiddleCenter };   // bouton Windows classique, icône « Actualiser » du système : met l'heure en cours (UTC) dans « Start »
            bStartNow.Click += (s, e) => StartNow(); top.Controls.Add(bStartNow); bStartNow.AccessibleName = "heure de début, maintenant"; new ToolTip().SetToolTip(bStartNow, Tr.T("Mise à jour : heure en cours (F2)"));
            Ui.Lbl(top, Tr.T("(F3) End:"), 8, 66); dEnd = TimePick(top, 86, 64);
            kEndNow = Ui.Chk(top, "now", 208, 66); kEndNow.Checked = isNew;   // nouveau contact : « now » cochée, l'heure de fin suit l'heure du PC (UTC) ; contact rouvert : décochée, l'opérateur peut la recocher
            Timer endTimer = new Timer { Interval = 500 }; endTimer.Tick += (s, e) => { if (kEndNow.Checked) dEnd.Value = DateTime.UtcNow; }; endTimer.Start(); FormClosed += (s, e) => { endTimer.Stop(); endTimer.Dispose(); };
            kEndNow.CheckedChanged += (s, e) => { if (kEndNow.Checked) dEnd.Value = DateTime.UtcNow; };
            dEnd.MouseDown += (s, e) => kEndNow.Checked = false; dEnd.KeyDown += (s, e) => { if (e.KeyCode != Keys.Tab) kEndNow.Checked = false; };   // modifier l'heure à la main décoche « now »
            Ui.Lbl(top, Tr.T("(F5) Call:"), 8, 100); tCall = Ui.Txt(top, 86, 98, 140); tCall.BackColor = Color.FromArgb(255, 255, 200); tCall.CharacterCasing = CharacterCasing.Upper;
            tCall.Leave += (s, e) => { callTimer.Stop(); OnCallLeft(); };
            // Dès qu'on modifie l'indicatif : on efface les infos de l'ancien ; les nouvelles s'affichent aussitôt.
            callTimer.Tick += delegate { callTimer.Stop(); typing = ActiveControl == tCall; try { OnCallLeft(); } finally { typing = false; } };
            tCall.TextChanged += (s, e) =>
            {
                if (!isNew) return;
                if (lastCall.Length > 0 && tCall.Text.Trim() != lastCall) { ClearCallInfo(); lastCall = ""; DeepOff(); }
                callTimer.Stop(); if (tCall.Text.Trim().Length > 0) callTimer.Start();
            };
            Ui.Btn(top, "qrz.com", 233, 96, 66, 26, (s, e) => OpenSite("https://www.qrz.com/db/"));
            Ui.Btn(top, "qrzcq", 311, 96, 60, 26, (s, e) => OpenSite("https://www.qrzcq.com/call/"));
            kDeep = Ui.Chk(top, Tr.T("Recherche approfondie"), 86, 122, 300); kDeep.CheckedChanged += (s, e) => { if (!deepReset && tCall.Text.Trim().Length > 0) LoadPrev(); };
            tLoc_TextChangedHook = true;
            Ui.Lbl(top, Tr.T("RST Sent:"), 8, 148); tRstS = Ui.Combo(top, 86, 146, 90, RstFor("", out rstDef), true);
            Ui.Lbl(top, Tr.T("RST Rcvd:"), 8, 174); tRstR = Ui.Combo(top, 86, 172, 90, RstFor("", out rstDef), true);
            Ui.Lbl(top, "Name:", 8, 202); tName = Ui.Txt(top, 86, 200, 322);
            Ui.Lbl(top, Tr.T("Comment:"), 8, 228); tComment = Ui.Txt(top, 86, 226, 322, 56);
            Ui.Lbl(top, Tr.T("Country:"), 8, 292); tCountry = Ui.Txt(top, 86, 290, 278);
            tCont = Ui.Txt(top, 372, 290, 36); tCont.AccessibleName = "continent";
            Ui.Lbl(top, "DXCC:", 8, 318); tDxcc = Ui.Txt(top, 86, 316, 74);
            Ui.Lbl(top, "CQ:", 168, 318); tCq = Ui.Txt(top, 196, 316, 74);
            Ui.Lbl(top, "ITU:", 278, 318); tItu = Ui.Txt(top, 308, 316, 100); tDxcc.TextAlign = tCq.TextAlign = tItu.TextAlign = HorizontalAlignment.Center;

            Ui.Lbl(top, Tr.T("Freq (MHz):"), 430, 12); tFreq = Ui.Txt(top, 510, 10, 110); tFreq.Font = Ui.Mono;
            tFreq.Leave += (s, e) => { long hz = ParseFreq(tFreq.Text, cBand.Text); if (hz > 0) { SetFreq(hz.ToString()); } };
            Ui.Lbl(top, "Band:", 430, 40); cBand = Ui.Combo(top, 510, 38, 90, Ui.Bands, true); kBand = Ui.Chk(top, "track", 610, 40); kBand.AccessibleName = "suivre la fréquence du poste";
            Ui.Lbl(top, "Mode:", 430, 66); cMode = Ui.Combo(top, 510, 64, 90, Ui.Modes, true); cMode.TextChanged += delegate { ApplyRst(); }; kMode = Ui.Chk(top, "track", 610, 66); kMode.AccessibleName = "suivre le mode du poste"; Ui.Lbl(top, Tr.T("Radio :"), 664, 12); cRadio = Ui.Combo(top, 722, 10, 173, null); FillRadios(); cRadio.DropDown += (s2, e2) => FillRadios();
            Ui.Lbl(top, Tr.T("Journal :"), 664, 40); cLog = new ComboBox { Left = 722, Top = 38, Width = 173, DropDownStyle = ComboBoxStyle.DropDownList, Font = Ui.Normal }; top.Controls.Add(cLog);
            if (isNew && App.Logs.Count > 1) { foreach (LogRef lr in App.Logs) { logChoices.Add(lr); cLog.Items.Add(lr.Name); } cLog.SelectedIndex = Math.Max(0, logChoices.IndexOf(App.CurrentLog)); cLog.SelectedIndexChanged += (s, e) => ChooseLog(); }
            else { cLog.Visible = false; top.Controls[top.Controls.Count - 2].Visible = false; }
            Ui.Lbl(top, Tr.T("Submode:"), 430, 92); cSub = Ui.Combo(top, 510, 90, 90, new[] { "", "USB", "LSB", "FT4", "PSK31", "PSK63", "JS8", "JT9" }, true);
            Ui.Lbl(top, "IOTA:", 430, 130); tIota = Ui.Txt(top, 510, 128, 90);
            Ui.Lbl(top, Tr.T("Locator:"), 430, 160); tLoc = Ui.Txt(top, 510, 158, 90); tLoc.CharacterCasing = CharacterCasing.Upper;
            Ui.Lbl(top, Tr.T("State:"), 430, 188); tState = Ui.Txt(top, 510, 186, 140);
            Ui.Lbl(top, "QTH:", 430, 216); tQth = Ui.Txt(top, 510, 214, 140);
            Ui.Lbl(top, "WPX:", 430, 244); tWpx = Ui.Txt(top, 510, 242, 60);
            Ui.Lbl(top, Tr.T("Distance:"), 430, 272); tDist = Ui.Txt(top, 510, 270, 70);
            Ui.Lbl(top, Tr.T("Azimut:"), 590, 272); tAz = Ui.Txt(top, 650, 270, 50); tAz.ReadOnly = true;
            Button bRotor = Ui.Btn(top, Tr.T("Rotor"), 706, 268, 64, 26, (s, e) => { double a; if (double.TryParse(tAz.Text.Replace("°", ""), out a)) Rotor.GoAsync(a, err => { if (err != null && !IsDisposed) BeginInvoke(new Action(() => new ToolTip { IsBalloon = true, ToolTipTitle = Tr.T("Rotor") }.Show(err, this, 710, 260, 6000))); }); }); tLoc.TextChanged += delegate { int n = tLoc.Text.Trim().Length; if (isNew && (n == 0 || n == 4 || n == 6 || n == 8)) UpdateDistance(Countries.Find(tCall.Text.Trim())); };   // locator à moitié tapé : rien ne bouge (ni l'azimut, ni le rotor)
            bRotor.Visible = Rotor.Present; Activated += delegate { bRotor.Visible = Rotor.Present; };   // le bouton n'apparaît que si un rotor est réglé et son port présent
            kSwl = Ui.Chk(top, Tr.T("SWL report"), 520, 300);

            TabControl tabs = new TabControl { Left = 8, Top = 350, Width = 1040, Height = 340, AccessibleName = "rubriques" };
            Controls.Add(tabs);
            TabPage tLog = new TabPage("Logbook"), tQsl = new TabPage("QSL"), tCon = new TabPage("Contest"), tNot = new TabPage(Tr.T("Notes")), tEq = new TabPage("eQSL.cc"), tLo = new TabPage("LOTW");
            tabs.TabPages.AddRange(new[] { tLog, tQsl, tCon, tEq, tLo, tNot });
            prev = new SmoothGrid { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, RowHeadersVisible = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect, BackgroundColor = Color.White, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells }; prev.CellClick += (s, e) => CopyFromPrevious(e.RowIndex); prev.CellMouseDown += (s, e) => { if (e.Button == MouseButtons.Right && e.RowIndex >= 0) PrevMenu(e.RowIndex, prev.PointToClient(Cursor.Position)); }; prev.CellDoubleClick +=(s, e) => { Qso o = PrevAt(e.RowIndex); if (o != null && OpenQso != null && !JustPicked) OpenQso(o); }; prev.Cursor = Cursors.Hand; new ToolTip().SetToolTip(prev, Tr.T("Clic : copie les infos de ce contact (nom, QTH, locator, pays...) dans le contact en cours"));

            foreach (string h in new[] { Tr.T("QSO date"), Tr.T("Time on"), "Call", "Mode", "Sent", "Rcvd", "Band", "Freq", "Name", "Country", "Comment" }) prev.Columns.Add(h, h);
            tLog.Controls.Add(prev); prev.AccessibleName = "contacts précédents"; NavList pg = NavList.Of(prev); pg.Enter = delegate { if (prev.CurrentCell == null) return; CopyFromPrevious(prev.CurrentCell.RowIndex); VoiceForms.Report("infos copiées"); }; pg.Menu = delegate { if (prev.CurrentCell != null) PrevMenu(prev.CurrentCell.RowIndex, new Point(40, prev.GetRowDisplayRectangle(prev.CurrentCell.RowIndex, true).Bottom)); };
            pg.Row = r => { Qso q = PrevAt(r); string c = r < prev.Rows.Count ? prev.Rows[r].Tag as string : null; return c != null ? "indicatif proposé, " + VoiceNames.Spell(c) : null; };      // pendant la frappe : un indicatif du journal qui commence ainsi
            prev.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter && prev.CurrentCell != null) { CopyFromPrevious(prev.CurrentCell.RowIndex); e.Handled = true; VoiceForms.Report("infos copiées"); } };      // Entrée fait ce que fait un clic
            string[] st = { "N", "Y", "R", "Q", "I" };
            Ui.Lbl(tQsl, Tr.T("QSL sent:"), 10, 14); cQslS = Ui.Combo(tQsl, 90, 12, 60, st); Ui.Lbl(tQsl, Tr.T("QSL rcvd:"), 170, 14); cQslR = Ui.Combo(tQsl, 250, 12, 60, st);
            Ui.Lbl(tQsl, "Via:", 10, 46); tVia = Ui.Txt(tQsl, 90, 44, 220);
            Ui.Lbl(tQsl, Tr.T("Message:"), 10, 78); tQslMsg = Ui.Txt(tQsl, 90, 76, 400);
            Ui.Lbl(tLo, Tr.T("LOTW sent:"), 10, 14); cLotwS = Ui.Combo(tLo, 90, 12, 60, st); Ui.Lbl(tLo, Tr.T("LOTW rcvd:"), 170, 14); cLotwR = Ui.Combo(tLo, 250, 12, 60, st);
            Ui.Lbl(tEq, Tr.T("eQSL sent:"), 10, 14); cEqslS = Ui.Combo(tEq, 90, 12, 60, st); Ui.Lbl(tEq, Tr.T("eQSL rcvd:"), 170, 14); cEqslR = Ui.Combo(tEq, 250, 12, 60, st);
            Ui.Lbl(tCon, Tr.T("Contest:"), 10, 14); tContest = Ui.Txt(tCon, 90, 12, 200);
            Ui.Lbl(tCon, Tr.T("Sent nr:"), 10, 46); tStx = Ui.Txt(tCon, 90, 44, 80); Ui.Lbl(tCon, Tr.T("Rcvd nr:"), 190, 46); tSrx = Ui.Txt(tCon, 260, 44, 80);
            tNotes = Ui.Txt(tNot, 10, 10, 800, 200); tNotes.Multiline = true; tNotes.AccessibleName = "notes";

            NavList.Of(this).Enter = Commit; bAdd = Ui.Btn(this, isNew ? Tr.T("Add (F7)") : Tr.T("Mise à jour (F7)"), 8, 700, isNew ? 90 : 130, 28, (s, e) => Commit());
            int bx = isNew ? 108 : 148;
            Ui.Btn(this, Tr.T("Cancel"), bx, 700, 90, 28, (s, e) => { DialogResult = DialogResult.Cancel; Close(); });
            Ui.Btn(this, Tr.T("Reset (F4)"), bx + 100, 700, 90, 28, (s, e) => { if (isNew) ResetFields(); });
            Button bTheme = null; bTheme = Ui.Btn(this, Tr.T("Thème"), bx + 200, 700, 90, 28, (s, e) => { ThemePicker tp = new ThemePicker(null, true); Point pp = bTheme.PointToScreen(new Point(0, 0)); tp.Location = new Point(pp.X, Math.Max(0, pp.Y - tp.Height)); tp.Show(this); });   // thème propre à cette fenêtre
            KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.F7) { Commit(); e.Handled = true; }
                else if (e.KeyCode == Keys.Enter && !e.Control && !e.Shift && !e.Alt)
                {   // Entrée valide le contact (sauf dans une zone de texte à plusieurs lignes, sur un bouton, ou liste déroulante ouverte)
                    Control ac = ActiveControl; TextBox tb = ac as TextBox; ComboBox cb = ac as ComboBox;
                    if (!(ac is ButtonBase) && !(tb != null && tb.Multiline) && !(cb != null && cb.DroppedDown) && !(ac is DataGridView)) { Commit(); e.Handled = true; e.SuppressKeyPress = true; }
                }
                else if (e.KeyCode == Keys.F4) { if (isNew) ResetFields(); e.Handled = true; }
                else if (e.KeyCode == Keys.F2) { StartNow(); e.Handled = true; }
                else if (e.KeyCode == Keys.F3) { dEnd.Value = DateTime.UtcNow; e.Handled = true; }
                else if (e.KeyCode == Keys.F5) { tCall.Focus(); e.Handled = true; }
                else if (e.KeyCode == Keys.Escape) { DialogResult = DialogResult.Cancel; Close(); }
            };
        }

        // ---- rapports RST proposés selon le mode : phonie 51 à 59 puis 59+10 à 59+60 ; CW, RTTY et modes à clavier 519 à 599 ; modes WSJT en dB ; SSTV / fax en RSV
        static readonly string[] RstPhone = { "51", "52", "53", "54", "55", "56", "57", "58", "59", "59+5", "59+10", "59+15", "59+20", "59+25", "59+30", "59+35", "59+40", "59+45", "59+50", "59+55", "59+60" };
        static readonly string[] RstCw = { "519", "529", "539", "549", "559", "569", "579", "589", "599" };
        static readonly string[] RstSstv = { "515", "525", "535", "545", "555", "565", "575", "585", "595" };
        static string[] RstDbList() { List<string> l = new List<string>(); for (int v = -30; v <= 30; v++) l.Add(v < 0 ? "-" + (-v).ToString("00") : "+" + v.ToString("00")); return l.ToArray(); }
        static readonly string[] RstDb = RstDbList();
        string rstDef = "59"; string[] rstCur = RstPhone;
        static string[] RstFor(string mode, out string def)
        {
            string m = (mode ?? "").Trim().ToUpperInvariant();
            if (Array.IndexOf(new[] { "FT8", "FT4", "FT2", "JT65", "JT9", "JT4", "JT6M", "JS8", "WSPR", "MSK144", "FST4", "FST4W", "Q65", "QRA64", "ISCAT", "FSK441", "JTMS", "FREEDATA" }, m) >= 0) { def = "-10"; return RstDb; }
            if (m == "SSTV" || m == "FAX" || m == "WEFAX") { def = "595"; return RstSstv; }
            if (m == "CW" || m == "RTTY" || m == "PKT" || m.StartsWith("PSK") || m.StartsWith("OLIVIA") || m.StartsWith("CONTESTIA") || m.StartsWith("MFSK") || m.StartsWith("THOR") || m.StartsWith("HELL") || m.StartsWith("DOMINO") || m.StartsWith("MT63") || m.StartsWith("THRB") || m.StartsWith("FELDHELL") || m.StartsWith("BPSK") || m.StartsWith("QPSK") || m.StartsWith("FSK") || m.StartsWith("ASCI") || m.StartsWith("AMTOR") || m.StartsWith("PACKET") || m.StartsWith("ARDOP") || m.StartsWith("VARA")) { def = "599"; return RstCw; }
            def = "59"; return RstPhone;   // AM, FM, SSB, LSB, USB, voix numérique et mode inconnu
        }
        // le mode change : la liste change ; une valeur laissée telle que proposée (ou vide) passe à la valeur par défaut du nouveau mode, une valeur tapée à la main est conservée
        void ApplyRst()
        {
            if (tRstS == null || tRstR == null || cMode == null) return;
            string def; string[] nl = RstFor(cMode.Text, out def); if (ReferenceEquals(nl, rstCur) && def == rstDef) return;
            string[] old = rstCur; string odef = rstDef; rstCur = nl; rstDef = def;
            foreach (ComboBox c in new[] { tRstS, tRstR })
            {
                string t = c.Text; c.Items.Clear(); c.Items.AddRange(nl);
                bool untouched = t.Length == 0 || t == odef || Array.IndexOf(old, t) >= 0;
                c.Text = isNew && untouched ? def : t;
            }
        }
        void SetDefaultRst() { string def; string[] l = RstFor(cMode != null ? cMode.Text : "", out def); foreach (ComboBox c in new[] { tRstS, tRstR }) { if (l != rstCur || c.Items.Count != l.Length) { c.Items.Clear(); c.Items.AddRange(l); } if (c.Text != def) c.Text = def; } rstCur = l; rstDef = def; }

        public bool IsNewQso { get { return isNew; } }
        public void PrefillCall(string call) { tCall.Text = call; OnCallLeft(); }

        DateTimePicker TimePick(Control p, int x, int y)
        {
            DateTimePicker d = new DateTimePicker { Left = x, Top = y, Width = 110, Format = DateTimePickerFormat.Custom, CustomFormat = "HH:mm:ss", ShowUpDown = true };
            p.Controls.Add(d); return d;
        }

        // Heure de début = maintenant, date comprise : une fenêtre restée ouverte après minuit (UTC) n'enregistre pas le contact à la date de la veille
        void StartNow() { DateTime now = DateTime.UtcNow; dDate.Value = now.Date; dStart.Value = now; }

        // Fréquence écrite comme on veut : « 7.074.200 », « 7 074 200 », « 7,0742 », « 7074 » (kHz), « 1296.2 »… -> Hz ; 0 = vide, -1 = illisible.
        // Un nombre seul peut être en MHz, en kHz ou en Hz : la lecture retenue est celle qui tombe dans la bande choisie, sinon dans une bande amateur.
        public static long ParseFreq(string t, string band)
        {
            StringBuilder b = new StringBuilder(); foreach (char c in t ?? "") if (!char.IsWhiteSpace(c)) b.Append(c == ',' ? '.' : c);
            string s = b.ToString().ToUpperInvariant(); double k = 0;
            if (s.EndsWith("GHZ")) k = 1e9; else if (s.EndsWith("MHZ")) k = 1e6; else if (s.EndsWith("KHZ")) k = 1e3; if (k > 0) s = s.Substring(0, s.Length - 3); else if (s.EndsWith("HZ")) { k = 1; s = s.Substring(0, s.Length - 2); }
            if (s.Length == 0) return k > 0 ? -1 : 0;
            string[] p = s.Split('.'); double v;
            if (p.Length > 2)      // groupes de trois chiffres : le dernier peut être incomplet (« 14.074.5 » = 14 074 500 Hz)
            {
                if (p.Length > 4 || p[0].Length == 0 || p[0].Length > 5) return -1; string n = p[0];
                for (int i = 1; i < p.Length; i++) { if (i < p.Length - 1 ? p[i].Length != 3 : p[i].Length > 3) return -1; n += p[i].PadRight(3, '0'); }
                foreach (char c in n) if (c < '0' || c > '9') return -1; return long.Parse(n, CultureInfo.InvariantCulture);
            }
            if (!double.TryParse(s, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out v) || v > 1e12) return -1; if (v == 0) return 0;
            if (k > 0) return (long)Math.Round(v * k);
            double[] unit = v < 1000 ? new[] { 1e6, 1e3, 1 } : new[] { 1e3, 1e6, 1 };
            foreach (double u in unit) if (v * u < 3e11 && band != null && band.Length > 0 && string.Equals(Ui.BandOf((long)Math.Round(v * u)), band.Trim(), StringComparison.OrdinalIgnoreCase)) return (long)Math.Round(v * u);
            foreach (double u in unit) if (v * u < 3e11 && Ui.BandOf((long)Math.Round(v * u)).Length > 0) return (long)Math.Round(v * u);
            return (long)Math.Round(v < 1000 ? v * 1e6 : v < 1e6 ? v * 1e3 : v);      // hors des bandes amateurs
        }

        void SetFreq(string hz)
        {
            tFreq.Text = Ui.FreqText(hz); tFreq.Tag = hz;
            long f; if (long.TryParse(hz, out f)) { string b = Ui.BandOf(f); if (b.Length > 0) cBand.Text = b; }
        }

        void ResetFields()
        {
            foreach (TextBox t in new[] { tCall, tName, tComment, tCountry, tCont, tDxcc, tCq, tItu, tIota, tLoc, tState, tQth, tWpx, tDist, tAz, tVia, tQslMsg, tContest, tSrx, tStx, tNotes }) t.Text = "";
            SetDefaultRst(); prev.Rows.Clear(); DeepOff(); lastCall = ""; tCall.Focus();
        }

        bool tLoc_TextChangedHook;
        string lastCall = ""; readonly System.Windows.Forms.Timer callTimer = new System.Windows.Forms.Timer { Interval = 15 };
        void ClearCallInfo()
        {
            foreach (TextBox t in new[] { tName, tComment, tCountry, tCont, tDxcc, tCq, tItu, tIota, tLoc, tState, tQth, tWpx, tDist, tAz, tVia, tQslMsg }) t.Text = "";
            SetDefaultRst(); prevQsos = new List<Qso>(); if (tCall.Text.Trim().Length == 0) prev.Rows.Clear();   // pendant la frappe, la liste reste jusqu'à la suivante : pas de clignotement
        }
        void OnCallLeft()
        {
            string c = tCall.Text.Trim(); if (c.Length == 0 || c == lastCall) return;
            lastCall = c; LoadPrev(); FillFromPrevious(); FillFromCountry();
        }

        // Indicatif sans extension (/P /M /MM /QRP, préfixe de pays…) : la partie la plus longue qui contient un chiffre.
        public static string BaseCall(string call)
        {
            string best = (call ?? "").Trim().ToUpperInvariant(); string r = ""; foreach (string p in best.Split('/')) { bool dig = false; foreach (char ch in p) if (char.IsDigit(ch)) dig = true; if (dig && p.Length > r.Length) r = p; }
            return r.Length > 0 ? r : best;
        }

        void OpenSite(string url)
        {
            string c = BaseCall(tCall.Text); if (c.Length == 0) { MessageBox.Show(this, Tr.T("Entrez d'abord un indicatif.")); return; }
            try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url + Uri.EscapeDataString(c)) { UseShellExecute = true }); } catch (Exception ex) { Ui.Err(this, ex); }
        }

        // Pays, continent, DXCC, zones, préfixe WPX et distance d'après le préfixe (table des pays) et le locator
        void FillFromCountry()
        {
            if (!isNew) return;
            string call = tCall.Text.Trim(); Country c = Countries.Find(call);
            if (c != null)
            {
                if (tCountry.Text.Length == 0) tCountry.Text = c.Name;
                if (tCont.Text.Length == 0) tCont.Text = c.Cont;
                if (tDxcc.Text.Length == 0 || tDxcc.Text == "0") tDxcc.Text = c.Dxcc.ToString();
                if (tCq.Text.Length == 0 || tCq.Text == "0") tCq.Text = c.Cq.ToString();
                if (tItu.Text.Length == 0 || tItu.Text == "0") tItu.Text = c.Itu.ToString();
            }
            tWpx.Text = Countries.Wpx(call);
            UpdateDistance(c);
        }

        void UpdateDistance(Country c)
        {
            double la1, lo1, la2, lo2;
            if (!Geo.MyPos(out la1, out lo1)) return; bool ok = Geo.GridToLatLon(tLoc.Text, out la2, out lo2);
            if (!ok && c != null && (c.Lat != 0 || c.Lon != 0)) { la2 = c.Lat; lo2 = c.Lon; ok = true; }      // pas de locator : le centre du pays
            if (ok)
            { tDist.Text = ((int)Geo.Distance(la1, lo1, la2, lo2)).ToString(); int az = (int)Math.Round(Geo.Bearing(la1, lo1, la2, lo2)) % 360; tAz.Text = az + "°"; if (isNew) Rotor.AutoFollow(az); }
        }

        void DoLookup()
        {
            string call = tCall.Text.Trim(); if (call.Length == 0) return;
            try
            {
                Cursor = Cursors.WaitCursor; LookupResult r = Online.Lookup(call); Cursor = Cursors.Default;
                if (r == null) { MessageBox.Show(this, Tr.T("Indicatif introuvable."), "Lookup"); return; }
                if (r.Name.Length > 0) tName.Text = r.Name; if (r.Qth.Length > 0) tQth.Text = r.Qth; if (r.Grid.Length > 0) tLoc.Text = r.Grid.ToUpperInvariant();
                if (r.Country.Length > 0) tCountry.Text = r.Country; if (r.State.Length > 0) tState.Text = r.State; if (r.Iota.Length > 0) tIota.Text = r.Iota;
                if (r.Cq > 0) tCq.Text = r.Cq.ToString(); if (r.Itu > 0) tItu.Text = r.Itu.ToString(); if (r.Dxcc > 0) tDxcc.Text = r.Dxcc.ToString();
                if (r.QslVia.Length > 0) tVia.Text = r.QslVia;
                lookupExtra = r; UpdateDistance(Countries.Find(call));
            }
            catch (Exception ex) { Cursor = Cursors.Default; Ui.Err(this, ex); }
        }
        LookupResult lookupExtra;

        List<Qso> prevQsos = new List<Qso>(); DateTime prevDown = DateTime.MinValue;   // base injoignable : dit une seule fois, puis la frappe n'est plus gênée (nouvel essai toutes les 30 s)
        void LoadPrev()
        {
            prev.Rows.Clear();
            if (tCall.Text.Trim().Length == 0 || (typing && prevDown != DateTime.MinValue && (DateTime.UtcNow - prevDown).TotalSeconds < 30)) return;
            if (log == null) { log = App.Log; logRef = App.CurrentLog; if (log == null) return; }      // fenêtre ouverte avant que la base réponde
            try
            {
                string b = BaseCall(tCall.Text);   // l'indicatif seul + ses variantes /P /M /MM /QRP, préfixes de pays…
                prevQsos = log.Fetch("COL_CALL=" + MySqlClient.Quote(b) + " OR COL_CALL LIKE " + MySqlClient.Quote(b + "/%") + (kDeep != null && kDeep.Checked ? " OR COL_CALL LIKE " + MySqlClient.Quote("%/" + b) + " OR COL_CALL LIKE " + MySqlClient.Quote("%/" + b + "/%") : ""), "COL_TIME_ON DESC", 0, 100);
                AddPrevRows(prevQsos, false); if (typing) AddCandidates(); prevDown = DateTime.MinValue;
            }
            catch (Exception ex) { prevQsos = new List<Qso>(); bool first = prevDown == DateTime.MinValue; prevDown = DateTime.UtcNow; if (first) Ui.Err(this, ex); }
        }

        void AddPrevRows(List<Qso> list, bool cand)
        {
            if (list.Count == 0) return; DataGridViewRow[] rows = new DataGridViewRow[list.Count];
            for (int i = 0; i < rows.Length; i++)
            {
                Qso q = list[i]; DateTime d; DateTime.TryParse(q.S("COL_TIME_ON"), CultureInfo.InvariantCulture, DateTimeStyles.None, out d);
                rows[i] = new DataGridViewRow(); rows[i].CreateCells(prev, d.ToString("dd/MM/yyyy"), d.ToString("HH:mm:ss"), q.S("COL_CALL"), q.S("COL_MODE"), q.S("COL_RST_SENT"), q.S("COL_RST_RCVD"), q.S("COL_BAND"), Ui.FreqText(q.S("COL_FREQ")), q.S("COL_NAME"), q.S("COL_COUNTRY"), q.S("COL_COMMENT"));
                rows[i].Tag = cand ? (object)q.S("COL_CALL") : q;   // Qso = ancien contact avec cet indicatif ; texte = indicatif proposé pendant la frappe
            }
            prev.Rows.AddRange(rows);
        }
        Qso PrevAt(int row) { return row >= 0 && row < prev.Rows.Count ? prev.Rows[row].Tag as Qso : null; }

        // Pendant la frappe, dès 3 caractères : les indicatifs du journal qui commencent ainsi (une ligne par indicatif, son dernier contact).
        // L'affichage ne doit pas se voir : deux recherches de suite au-delà de 0,1 s (base distante ou lente) arrêtent les propositions jusqu'au prochain lancement.
        bool typing; DateTime picked = DateTime.MinValue; static int slowCand; public static double CandMs;
        void AddCandidates()
        {
            string t = tCall.Text.Trim(); if (!isNew || t.Length < 3 || slowCand >= 2) return;
            System.Diagnostics.Stopwatch w = System.Diagnostics.Stopwatch.StartNew();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase); foreach (Qso q in prevQsos) seen.Add(q.S("COL_CALL"));
            AddPrevRows(log.CallsLike(t, 100).FindAll(q => seen.Add(q.S("COL_CALL"))), true);
            CandMs = w.Elapsed.TotalMilliseconds; slowCand = CandMs > 100 ? slowCand + 1 : 0;
        }
        bool JustPicked { get { return (DateTime.UtcNow - picked).TotalMilliseconds < 2 * SystemInformation.DoubleClickTime; } }   // second clic d'un double-clic sur une proposition : ignoré, la liste vient de changer
        // Clic sur un indicatif proposé : il devient celui du contact en cours (ses anciens contacts et ses infos s'affichent)
        bool PickCandidate(int row)
        {
            string c = row >= 0 && row < prev.Rows.Count ? prev.Rows[row].Tag as string : null; if (c == null) return false;
            picked = DateTime.UtcNow; BeginInvoke(new Action(() => { if (IsDisposed) return; tCall.Text = c; callTimer.Stop(); OnCallLeft(); tCall.Focus(); tCall.SelectionStart = c.Length; })); return true;
        }

        // "track" : la 1re case suit la frequence et la bande de la radio, la 2e suit le mode, en temps reel (nouveau contact seulement).
        // Les cases ne sont jamais memorisees : elles repartent decochees a chaque fenetre et s'arretent avec elle.
        Timer trackTimer;
        static readonly string[] DigitalModes = { "FT8", "FT4", "PSK", "RTTY", "JT65", "JT9", "MFSK", "JS8", "OLIVIA", "SSTV", "WSPR", "PKT", "HELL", "THOR", "CONTESTIA", "DIGITALVOICE", "FAX" };
        // Choix de l'emetteur-recepteur suivi par CETTE fenetre Add (chaque fenetre est independante).
        ComboBox cRadio; readonly List<int> radioN = new List<int>(); public bool TrackOn = true;   // suivi active par defaut (pas pour un contact ouvert depuis un spot)
        void FillRadios()
        {
            int sel = cRadio.SelectedIndex >= 0 && cRadio.SelectedIndex < radioN.Count ? radioN[cRadio.SelectedIndex] : App.Instance;
            radioN.Clear(); cRadio.Items.Clear();
            foreach (InstInfo i in App.Instances()) { radioN.Add(i.N); cRadio.Items.Add((i.Name.Length > 0 ? i.Name : Tr.T("Rig ") + i.N) + (i.Online ? "" : " (hors ligne)")); }
            if (radioN.Count == 0) { radioN.Add(App.Instance); cRadio.Items.Add("Rig"); }
            int k = radioN.IndexOf(sel); cRadio.SelectedIndex = k >= 0 ? k : 0;
        }
        DateTime srcStamp = DateTime.MinValue; long srcHz; string srcMode = "";
        void ReadSource()
        {
            int n = cRadio.SelectedIndex >= 0 && cRadio.SelectedIndex < radioN.Count ? radioN[cRadio.SelectedIndex] : App.Instance;
            if (n == App.Instance) { srcHz = RigState.Hz; srcMode = RigState.Mode ?? ""; return; }
            if ((DateTime.UtcNow - srcStamp).TotalMilliseconds < 250) return; srcStamp = DateTime.UtcNow;
            foreach (InstInfo i in App.Instances()) if (i.N == n) { srcHz = i.Hz; srcMode = i.Mode ?? ""; return; }
            srcHz = 0;
        }

        void StartTrack()
        {
            if (!isNew) return;
            kBand.Checked = TrackOn; kMode.Checked = TrackOn;
            trackTimer = new Timer { Interval = 300 }; trackTimer.Tick += (s, e) => TrackTick(); trackTimer.Start(); TrackTick();
            FormClosed += (s, e) => { trackTimer.Stop(); trackTimer.Dispose(); };
        }
        void TrackTick()
        {
            if (!kBand.Checked && !kMode.Checked) return; ReadSource();
            if (kBand.Checked && srcHz > 0)
            {
                string f = srcHz.ToString(); if (Ui.FreqText(f) != tFreq.Text) SetFreq(f);
                string b = Ui.BandOf(srcHz); if (b.Length > 0 && cBand.Text != b) cBand.Text = b;
            }
            if (kMode.Checked && srcMode.Length > 0)
            {
                string m = srcMode.ToUpperInvariant(), t = null;
                if (m == "LSB" || m == "USB" || m == "CW" || m == "AM" || m == "FM") t = m; else if (m == "CWR") t = "CW"; else if (m.StartsWith("RTTY")) t = "RTTY";
                if (t != null && cMode.Text != t) cMode.Text = t;   // mode numerique (DATA...) : on garde celui choisi (FT8, PSK...)
            }
        }
        // Un clic sur un ancien contact (liste du bas) : copie ses infos (nom, QTH, locator, pays, zones, etat, IOTA, commentaire) dans le contact en cours.
        void CopyFromPrevious(int row)
        {
            if (PickCandidate(row) || JustPicked) return; Qso q = PrevAt(row); if (q == null) return;
            Action<TextBox, string> put = (t, v) => { if (!string.IsNullOrEmpty(v) && v != "0") t.Text = v; };
            put(tName, q.S("COL_NAME")); put(tQth, q.S("COL_QTH")); put(tLoc, q.S("COL_GRIDSQUARE")); put(tCountry, q.S("COL_COUNTRY")); put(tCont, q.S("COL_CONT"));
            put(tDxcc, q.S("COL_DXCC")); put(tCq, q.S("COL_CQZ")); put(tItu, q.S("COL_ITUZ")); put(tState, q.S("COL_STATE")); put(tIota, q.S("COL_IOTA")); put(tComment, q.S("COL_COMMENT"));
            Text = Text.Split(new[] { "   <" }, StringSplitOptions.None)[0] + Tr.T("   < infos copiées du contact du ") + q.S("COL_TIME_ON").Split(' ')[0] + " >";
        }

        // Reprend nom, QTH, locator, pays du dernier QSO avec cet indicatif (comme l'autre logiciel)
        void FillFromPrevious()
        {
            if (!isNew || prevQsos.Count == 0) return;
            Qso q = prevQsos[0];
            if (tName.Text.Length == 0) tName.Text = q.S("COL_NAME");
            if (tQth.Text.Length == 0) tQth.Text = q.S("COL_QTH");
            if (tLoc.Text.Length == 0) tLoc.Text = q.S("COL_GRIDSQUARE");
            if (tCountry.Text.Length == 0) tCountry.Text = q.S("COL_COUNTRY");
            if (tCont.Text.Length == 0) tCont.Text = q.S("COL_CONT");
            if (tDxcc.Text.Length == 0) tDxcc.Text = q.S("COL_DXCC");
            if (tCq.Text.Length == 0 || tCq.Text == "0") tCq.Text = q.S("COL_CQZ");
            if (tItu.Text.Length == 0 || tItu.Text == "0") tItu.Text = q.S("COL_ITUZ");
            if (tState.Text.Length == 0) tState.Text = q.S("COL_STATE");
            // commentaire : celui du dernier contact (le plus récent) qui en contient un
            if (tComment.Text.Length == 0)
            {
                string best = "", bt = "";
                foreach (Qso p in prevQsos) { string c = p.S("COL_COMMENT").Trim(), t = p.S("COL_TIME_ON"); if (c.Length > 0 && string.CompareOrdinal(t, bt) >= 0) { best = c; bt = t; } }
                if (best.Length > 0) tComment.Text = best;
            }
        }

        void Load(Qso q)
        {
            DateTime on, off;
            if (DateTime.TryParse(q.S("COL_TIME_ON"), CultureInfo.InvariantCulture, DateTimeStyles.None, out on) && on >= dDate.MinDate) { dDate.Value = on.Date; dStart.Value = on; dEnd.Value = on; }      // fin absente : l'heure de début, pas l'heure actuelle
            if (DateTime.TryParse(q.S("COL_TIME_OFF"), CultureInfo.InvariantCulture, DateTimeStyles.None, out off) && off >= dEnd.MinDate) dEnd.Value = off; kEndNow.Checked = false;
            tCall.Text = q.S("COL_CALL"); tRstS.Text = q.S("COL_RST_SENT"); tRstR.Text = q.S("COL_RST_RCVD");
            tName.Text = q.S("COL_NAME"); tComment.Text = q.S("COL_COMMENT"); tCountry.Text = q.S("COL_COUNTRY"); tCont.Text = q.S("COL_CONT");
            tDxcc.Text = q.S("COL_DXCC"); tCq.Text = q.S("COL_CQZ"); tItu.Text = q.S("COL_ITUZ");
            SetFreq(q.S("COL_FREQ")); cBand.Text = q.S("COL_BAND"); cMode.Text = q.S("COL_MODE"); cSub.Text = q.S("COL_SUBMODE");
            tIota.Text = q.S("COL_IOTA"); tLoc.Text = q.S("COL_GRIDSQUARE"); tState.Text = q.S("COL_STATE"); tQth.Text = q.S("COL_QTH"); tWpx.Text = q.S("COL_PFX"); tDist.Text = q.S("COL_DISTANCE");
            kSwl.Checked = q.S("COL_SWL") == "1";
            tVia.Text = q.S("COL_QSL_VIA"); tQslMsg.Text = q.S("COL_QSLMSG"); tContest.Text = q.S("COL_CONTEST_ID"); tNotes.Text = q.S("COL_NOTES");
            tStx.Text = q.S("COL_STX_STRING"); tSrx.Text = q.S("COL_SRX_STRING");
            Pick(cQslS, q.S("COL_QSL_SENT")); Pick(cQslR, q.S("COL_QSL_RCVD")); Pick(cLotwS, q.S("COL_LOTW_QSL_SENT")); Pick(cLotwR, q.S("COL_LOTW_QSL_RCVD")); Pick(cEqslS, q.S("COL_EQSL_QSL_SENT")); Pick(cEqslR, q.S("COL_EQSL_QSL_RCVD"));
            LoadPrev();
        }
        // Liste fermée : une valeur qui n'y est pas (« V » pour une carte vérifiée…) y est ajoutée, au lieu de s'afficher vide
        static void Pick(ComboBox c, string v) { if (v.Length > 0 && c.FindStringExact(v) < 0) c.Items.Add(v); c.Text = v; }

        static string Nz(string s) { return string.IsNullOrEmpty(s) ? null : s; }

        void Commit()
        {
            if (tCall.Text.Trim().Length == 0) { MessageBox.Show(this, Tr.T("Indicatif obligatoire."), "HamRadioLink"); tCall.Focus(); return; }
            if (isNew) { callTimer.Stop(); OnCallLeft(); }      // validé aussitôt l'indicatif tapé : pays, zones et distance sont remplis avant l'enregistrement
            long hz = ParseFreq(tFreq.Text, cBand.Text);
            if (hz < 0) { MessageBox.Show(this, Tr.T("Fréquence illisible : ") + tFreq.Text.Trim() + "\r\n" + Tr.T("Exemples : 7.074 ou 14.074.000"), "HamRadioLink"); tFreq.Focus(); tFreq.SelectAll(); return; }
            if (hz > 0 && ActiveControl == tFreq) SetFreq(hz.ToString());      // validé depuis la zone « Fréquence » : la bande suit, comme en quittant la zone
            if (log == null) { log = App.Log; logRef = App.CurrentLog; }
            if (log == null) { MessageBox.Show(this, Tr.T("La base du journal ne répond pas : le contact n'est pas enregistré. Gardez cette fenêtre ouverte et validez de nouveau quand la base sera revenue."), "HamRadioLink", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            Qso q = Collect(); log.Db.Retry();
            if (isNew)
            {   // ma station (profil) : comme l'autre logiciel qui recopie l'identité de la station
                q["COL_STATION_CALLSIGN"] = Nz(App.Cfg.Get("me.call", "")); q["COL_OPERATOR"] = Nz(App.Cfg.Get("me.call", "")); q["COL_OWNER_CALLSIGN"] = Nz(App.Cfg.Get("me.call", ""));
                q["COL_MY_GRIDSQUARE"] = Nz(App.Cfg.Get("me.grid", "")); q["COL_MY_CITY"] = Nz(App.Cfg.Get("me.city", "")); q["COL_MY_NAME"] = Nz(App.Cfg.Get("me.name", ""));
                q["COL_MY_RIG"] = Nz(App.Cfg.Get("me.rig", "")); q["COL_MY_POSTAL_CODE"] = Nz(App.Cfg.Get("me.zip", "")); q["COL_MY_COUNTRY"] = Nz(App.Cfg.Get("me.country", ""));
            }
            try
            {
                if (isNew) { int nid = log.Insert(q); q["COL_PRIMARY_KEY"] = nid.ToString(); LogUndo.Record("Ajout", log, new Dictionary<int, Qso> { { nid, null } }, new[] { nid }, logRef); }
                else
                {   // contact existant : seulement ce qui a été changé dans la fenêtre (une carte reçue ou un envoi noté entre-temps n'est pas écrasé)
                    Qso ch = new Qso(); foreach (KeyValuePair<string, string> kv in q) if (!loaded.ContainsKey(kv.Key) || loaded[kv.Key] != kv.Value) ch[kv.Key] = kv.Value;
                    if (ch.Count > 0) { Dictionary<int, Qso> bef = LogUndo.Snap(log, new[] { orig.Id }); log.Update(orig.Id, ch); LogUndo.Record("Modification", log, bef, new[] { orig.Id }, logRef); }
                    q["COL_PRIMARY_KEY"] = orig.Id.ToString();
                }
                VoiceForms.Report((isNew ? "contact enregistré, " : "contact modifié, ") + VoiceNames.Spell(q["COL_CALL"])); Result = q; DialogResult = DialogResult.OK; Close();
            }
            catch (Exception ex)
            {
                MySqlException m = ex as MySqlException; bool down = ex is System.Net.Sockets.SocketException || (m != null && m.Code == 0 && !m.InDoubt); if (!down) { Ui.Err(this, ex); return; }
                MessageBox.Show(this, Tr.T("La base du journal ne répond pas : le contact n'est pas enregistré. Gardez cette fenêtre ouverte et validez de nouveau quand la base sera revenue.") + "\r\n\r\n" + ex.Message, "HamRadioLink", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // Ce que montre la fenêtre, colonne par colonne
        Qso Collect()
        {
            Qso q = new Qso(); const string iso = "yyyy-MM-dd HH:mm:ss";
            DateTime on = dDate.Value.Date + dStart.Value.TimeOfDay, off = dDate.Value.Date + (kEndNow.Checked ? DateTime.UtcNow.TimeOfDay : dEnd.Value.TimeOfDay);
            if (off < on) off = off.AddDays(1);
            q["COL_TIME_ON"] = on.ToString(iso, CultureInfo.InvariantCulture);
            q["COL_TIME_OFF"] = off.ToString(iso, CultureInfo.InvariantCulture);
            q["COL_CALL"] = tCall.Text.Trim().ToUpperInvariant();
            q["COL_RST_SENT"] = tRstS.Text; q["COL_RST_RCVD"] = tRstR.Text;
            q["COL_NAME"] = Nz(tName.Text); q["COL_COMMENT"] = Nz(tComment.Text); q["COL_COUNTRY"] = Nz(tCountry.Text); q["COL_CONT"] = Nz(tCont.Text);
            q["COL_DXCC"] = Nz(tDxcc.Text); q["COL_CQZ"] = tCq.Text.Length == 0 ? "0" : tCq.Text; q["COL_ITUZ"] = tItu.Text.Length == 0 ? "0" : tItu.Text;
            long hz = Math.Max(0, ParseFreq(tFreq.Text, cBand.Text)); q["COL_BAND"] = Nz(cBand.Text) ?? Ui.BandOf(hz); q["COL_MODE"] = Nz(cMode.Text); q["COL_SUBMODE"] = Nz(cSub.Text);
            if (hz > int.MaxValue)      // la colonne est un entier 32 bits (2,147 GHz au plus) : au-delà, la fréquence passe dans le commentaire, comme à l'import
            { string n = "[FREQ " + (hz / 1e6).ToString("0.######", CultureInfo.InvariantCulture) + " MHz]"; if (tComment.Text.IndexOf(n, StringComparison.Ordinal) < 0) q["COL_COMMENT"] = (tComment.Text.TrimEnd() + " " + n).Trim(); hz = 0; }
            q["COL_FREQ"] = hz.ToString();
            q["COL_IOTA"] = Nz(tIota.Text); q["COL_GRIDSQUARE"] = Nz(tLoc.Text.Trim().ToUpperInvariant()); q["COL_STATE"] = Nz(tState.Text); q["COL_QTH"] = Nz(tQth.Text); q["COL_PFX"] = Nz(tWpx.Text);
            double dist; if (double.TryParse(tDist.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out dist)) q["COL_DISTANCE"] = dist.ToString(CultureInfo.InvariantCulture); else if (tDist.Text.Trim().Length == 0) q["COL_DISTANCE"] = "0";
            q["COL_SWL"] = kSwl.Checked ? "1" : "0";
            q["COL_QSL_VIA"] = Nz(tVia.Text); q["COL_QSLMSG"] = Nz(tQslMsg.Text); q["COL_CONTEST_ID"] = Nz(tContest.Text); q["COL_NOTES"] = Nz(tNotes.Text);
            if (lookupExtra != null) { q["COL_EMAIL"] = Nz(lookupExtra.Email); q["COL_WEB"] = Nz(lookupExtra.Web); q["COL_ADDRESS"] = Nz((lookupExtra.Address + " " + lookupExtra.Zip + " " + lookupExtra.Qth).Trim()); if (lookupExtra.HasLatLon) { q["COL_LAT"] = lookupExtra.Lat.ToString(CultureInfo.InvariantCulture); q["COL_LON"] = lookupExtra.Lon.ToString(CultureInfo.InvariantCulture); } }
            q["COL_STX_STRING"] = Nz(tStx.Text); q["COL_SRX_STRING"] = Nz(tSrx.Text);
            q["COL_QSL_SENT"] = Nz(cQslS.Text) ?? "N"; q["COL_QSL_RCVD"] = Nz(cQslR.Text) ?? "N";
            q["COL_LOTW_QSL_SENT"] = Nz(cLotwS.Text) ?? "N"; q["COL_LOTW_QSL_RCVD"] = Nz(cLotwR.Text) ?? "N";
            q["COL_EQSL_QSL_SENT"] = Nz(cEqslS.Text) ?? "N"; q["COL_EQSL_QSL_RCVD"] = Nz(cEqslR.Text) ?? "N";
            return q;
        }
    }
}



