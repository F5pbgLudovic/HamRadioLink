using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace HamRadioLink.Journal
{
    // Essais de la voix dans toutes les fenêtres (HRL_ONLY=jbase, HRL_PART=v) : chaque fenêtre du programme est ouverte, page par page ; ce que Tab y atteint et ce que la voix en dit est relevé dans le fichier HRL_FEN.
    // Refusé : un élément sans nom, ou un élément sur lequel la souris agit et que le clavier n'atteint pas.
    static class VoiceFormsTest
    {
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, New = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        static Action<bool, string> check; static Action<string> info; static Action<int> pump; static StringBuilder o; static int stops, bad;
        static Form Make(Type t, params object[] a) { return (Form)Activator.CreateInstance(t, New, null, a, null); }
        static Type In(string name) { return typeof(MainForm).Assembly.GetType("HamRadioLink." + name, true); }

        public static void Walk(Dictionary<string, Func<Form>> l, Rig rig, RadioDef d, Qso one, Action<bool, string> c, Action<string> i, Action<int> p)
        {
            check = c; info = i; pump = p; o = new StringBuilder(); More(l, rig, d, one); string pick = Environment.GetEnvironmentVariable("HRL_FENETRE"), file = Environment.GetEnvironmentVariable("HRL_FEN");
            Cfg.Set("micro.carte", "aucune"); VoiceLangTest.Tongue(); Cfg.SetBool("voix.on", true); Voice.Sink = delegate { }; VoiceForms.Start(); try      // carte son qui n'existe pas : la mesure du ROS ne joue sa tonalité nulle part
            {
                string[] lot = (Environment.GetEnvironmentVariable("HRL_LOT") ?? "1/1").Split('/'); int at = 0, mine = int.Parse(lot[0]) - 1, parts = int.Parse(lot[1]);      // HRL_LOT=1/2 : une fenêtre sur deux, deux essais à la fois
                foreach (KeyValuePair<string, Func<Form>> kv in l)
                {
                    if ((pick != null && kv.Key != pick) || at++ % parts != mine) continue; Form f = null; int b0 = bad; try
                    {
                        f = kv.Value(); if (!f.Visible) { f.StartPosition = FormStartPosition.Manual; f.Location = new Point(0, 0); if (f.Owner == null) f.Show(BaseTest.Owner); else f.Show(); } pump(150); Head(kv.Key, f); Pages(f); Leave(f);
                    }
                    catch (Exception ex) { Broken(kv.Key, ex); }
                    finally { if (f != null && f != BaseTest.Owner) { try { f.Dispose(); } catch { } } } if (bad > b0) check(false, "voix, " + kv.Key + " : " + (bad - b0) + " élément(s) sans nom ou hors d'atteinte du clavier");
                }
                Dictionary<string, Action> few = new Dictionary<string, Action>(), end = new Dictionary<string, Action>(); Few(few, end, rig, d); foreach (KeyValuePair<string, Action> kv in few)
                {
                    if ((pick != null && kv.Key != pick) || at++ % parts != mine) continue; int b0 = bad; Action z; end.TryGetValue(kv.Key, out z); small++; try { Caught(kv.Key, kv.Value, z); } catch (Exception ex) { Broken(kv.Key, ex); } if (bad > b0) check(false, "voix, " + kv.Key + " : " + (bad - b0) + " élément(s) sans nom ou hors d'atteinte du clavier");
                }
                if ((pick == null || pick == "menus du journal") && at++ % parts == mine) try { Menus(BaseTest.Owner); } catch (Exception ex) { Broken("menus du journal", ex); }
            }
            finally { Voice.Sink = null; Cfg.SetBool("voix.on", false); VoiceLangTest.Lacking(); if (file != null) File.WriteAllText(file, o.ToString(), new UTF8Encoding(true)); } Engines(); check(bad == 0, "voix, fenêtres : " + l.Count + " fenêtres et " + small + " petites, " + stops + " éléments, " + bad + " à revoir");
        }
        static int small;
        // HRL_ECRAN=1280x672 : comme sur un petit écran ; chaque fenêtre doit y tenir, et tout son contenu s'y atteindre
        static void Small(Form f)
        {
            string z = Environment.GetEnvironmentVariable("HRL_ECRAN"); if (z == null) return; string[] q = z.Split('x'); Rectangle s = new Rectangle(0, 0, int.Parse(q[0]), int.Parse(q[1])); Size full = f.Size; WinPlace.Area = delegate { return s; }; WinPlace.Fit(f); pump(60);
            Rectangle all = f.AutoScroll ? new Rectangle(Point.Empty, f.DisplayRectangle.Size) : f.ClientRectangle; string off = ""; if (f.Size != full) foreach (Control c in f.Controls) { if (!c.Visible) continue; Rectangle b = c.Bounds; b.Offset(-f.AutoScrollPosition.X, -f.AutoScrollPosition.Y); if (b.Right > all.Right + 8 || b.Bottom > all.Bottom + 8) off += " " + c.GetType().Name + " « " + c.Text + " » " + b; }
            bool fits = f.FormBorderStyle == FormBorderStyle.None || (f.Width <= s.Width && f.Height <= s.Height); if (f.Size != full || off.Length > 0 || !fits) o.Append("   (petit écran : " + full.Width + " x " + full.Height + " -> " + f.Width + " x " + f.Height + (f.AutoScroll ? ", défile sur " + all.Height : "") + ")" + (off.Length > 0 ? " [!] hors de vue :" + off : "") + (fits ? "" : " [!] plus grande que l'écran") + "\r\n"); if (off.Length > 0 || !fits) bad++;
        }
        static void Head(string name, Form f) { string t = VoiceNames.TitleOf(f); o.Append("\r\n=== " + name + "  [" + f.GetType().Name + "]  « " + f.Text + " »  ->  " + t + "\r\n   (taille " + f.Width + " x " + f.Height + (f.FormBorderStyle == FormBorderStyle.Sizable || f.FormBorderStyle == FormBorderStyle.SizableToolWindow ? ", redimensionnable" : "") + (f.AutoScroll ? ", défile" : "") + (f.ControlBox && f.FormBorderStyle != FormBorderStyle.None ? "" : ", sans croix") + ")\r\n"); Small(f); if (t.Length == 0 && f.Text != "HamRadioLink") { bad++; o.Append("   [!] fenêtre sans titre\r\n"); } }      // intitulée du nom du programme, qui n'est dit que par Alt + Tab : la question elle-même la présente
        static void Broken(string name, Exception ex) { while (ex.InnerException != null) ex = ex.InnerException; check(false, "voix, " + name + " : " + ex.GetType().Name + " " + ex.Message + " " + (ex.StackTrace ?? "").Split('\n')[0].Trim()); }

        // tous les choix des menus du journal (barre, clic droit d'un contact, onglets, réglette du cluster), puis les titres de ses colonnes, tels que la voix les dit
        static void Menus(Form log)
        {
            o.Append("\r\n=== menus du journal  [LogbookForm]  « menus »  ->  menus\r\n"); Items(((MenuStrip)BaseTest.Fld(typeof(LogbookForm), "menuStrip").GetValue(log)).Items, 0); DataGridView g = (DataGridView)BaseTest.Fld(typeof(LogbookForm), "grid").GetValue(log);
            foreach (DataGridViewColumn q in g.Columns) if (q.Visible && g.RowCount > 0) { g.CurrentCell = g[q.Index, 0]; break; } Popup("clic droit sur un contact", NavList.Find(g).Menu); Stack<Control> all = new Stack<Control>(); all.Push(log); while (all.Count > 0) { Control c = all.Pop(); INavMenu m = c as INavMenu; TabButton b = c as TabButton; if (m != null && c.Visible && (b == null || b.RightClicked != null)) Popup("clic droit, " + c.GetType().Name + " " + c.Text, m.NavMenu); foreach (Control x in c.Controls) all.Push(x); }
            o.Append("  --- titres des colonnes\r\n"); foreach (DataGridViewColumn q in g.Columns) o.Append("   " + VoiceNames.Label(q.HeaderText) + "\r\n");
        }
        static void Popup(string title, Action open) { open(); pump(150); ToolStripDropDown t = VoiceBoxes.Open as ToolStripDropDown; o.Append("  --- " + title + "\r\n"); if (t == null) { bad++; o.Append("   [!] ce menu ne s'ouvre pas\r\n"); return; } Items(t.Items, 0); t.Close(); pump(60); }
        static void Items(ToolStripItemCollection l, int deep)
        {
            foreach (ToolStripItem i in l) { if (!i.Available || i is ToolStripSeparator) continue; string s = VoiceBoxes.Said(i); o.Append(' ', 3 + deep).Append(s + "\r\n"); if (s.StartsWith("choix")) { bad++; o.Append("   [!] choix sans nom : « " + i.Text + " »\r\n"); } ToolStripDropDownItem d = i as ToolStripDropDownItem; if (d != null && d.HasDropDownItems) Items(d.DropDownItems, deep); }
        }

        // ------------------------------------------------------------ petites fenêtres, faites sur place par la fonction qui pose la question : elle est appelée pour de vrai, et attend ; un minuteur relève la fenêtre puis la referme par Échap
        static void Caught(string name, Action open, Action end)
        {
            HashSet<Form> before = new HashSet<Form>(); foreach (Form x in Application.OpenForms) before.Add(x); bool busy = false, seen = false; System.Windows.Forms.Timer t = new System.Windows.Forms.Timer(); t.Interval = 100; t.Tick += delegate
            {
                if (busy || seen) return; Form f = null; foreach (Form x in Application.OpenForms) if (!before.Contains(x) && x.Visible) f = x; if (f == null) return; busy = true;
                try { pump(80); Head(name, f); Pages(f); Leave(f); } catch (Exception ex) { Broken(name, ex); } finally { seen = true; if (end != null) end(); if (!f.IsDisposed && f.Visible && f.DialogResult == DialogResult.None) f.Close(); }
            };
            t.Start(); try { open(); int t0 = Environment.TickCount; while (!seen && unchecked(Environment.TickCount - t0) < 4000) pump(30); } finally { t.Stop(); t.Dispose(); } if (!seen) { bad++; o.Append("\r\n=== " + name + "\r\n   [!] la fenêtre ne s'est pas ouverte\r\n"); }
        }
        static void Set(Type t, string field, object v) { BaseTest.Fld(t, field).SetValue(null, v); }
        // rapport d'un seul doublon : le contact gardé et celui qui serait supprimé
        internal static void Doubles(Form log, int keep, int drop)
        {
            Type t = typeof(LogbookForm).GetNestedType("DupAct", Any); object act = Activator.CreateInstance(t, true); t.GetField("Win").SetValue(act, keep); t.GetField("Lo").SetValue(act, drop); System.Collections.IList plan = (System.Collections.IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(t)); plan.Add(act);
            BaseTest.Fld(typeof(LogbookForm), "dupPlan").SetValue(log, plan); BaseTest.Fld(typeof(LogbookForm), "dupReport").SetValue(log, "Rapport d'essai\r\n1 doublon(s) trouvé(s)\r\n\r\n1  F5VVV  2026-01-01 10:10:00  20m  | gardé id " + keep + " (8 champs) | supprimé id " + drop + " (5)\r\n"); BaseTest.Fld(typeof(LogbookForm), "dupLog").SetValue(log, App.CurrentLog); BaseTest.Do(log, "ConfirmDuplicates");
        }
        static void Few(Dictionary<string, Action> l, Dictionary<string, Action> end, Rig rig, RadioDef d)
        {
            Form log = BaseTest.Owner; object no = null;
            l["renommer le journal"] = delegate { BaseTest.Do(log, "RenameLog", App.CurrentLog); }; l["supprimer un journal"] = delegate { BaseTest.Do(log, "DeleteLog", App.Logs[1]); }; l["colonnes"] = delegate { BaseTest.Do(log, "ChooseColumns"); }; l["modification en bloc"] = delegate { BaseTest.Do(log, "EditSelections"); }; l["filtre"] = delegate { BaseTest.Do(log, "AdvancedFilter"); }; l["import ADIF"] = delegate { BaseTest.Do(log, "PickImportLog"); };
            l["envoi manuel"] = delegate { BaseTest.Do(log, "QrzWait", "refus d'essai", "C:\\essai.adi", new List<int> { 1, 2 }, App.Log); }; l["question du journal"] = delegate { Ui.Prompt(log, "Nom du filtre à enregistrer :", "essai"); };
            l["doublons"] = delegate { Doubles(log, 1, 2); };
            ManualResetEvent go = new ManualResetEvent(false); l["travail long"] = delegate { Busy.Run(log, "Création du journal", delegate(Action<string> say) { say("Création des tables…"); go.WaitOne(20000); }); }; end["travail long"] = delegate { go.Set(); };
            l["envoi avant l'arrêt"] = delegate { Set(typeof(AutoSend), "busy", true); Set(typeof(AutoSend), "pTotal", 12); Set(typeof(AutoSend), "pDone", 5); Set(typeof(AutoSend), "pSvc", "QRZ.com"); BaseTest.Did(typeof(AutoSend), "WaitQuit"); }; end["envoi avant l'arrêt"] = delegate { Set(typeof(AutoSend), "busy", false); };
            l["sauvegarde avant l'arrêt"] = delegate { Set(typeof(DbBackup), "running", 1); BaseTest.Did(typeof(DbBackup), "WaitRunning"); }; end["sauvegarde avant l'arrêt"] = delegate { Set(typeof(DbBackup), "running", 0); };
            l["quel cluster"] = delegate { using (ClusterForm c = new ClusterForm()) BaseTest.Do(c, "Ask", "Déconnecter", "HB9ON", "F5LEN"); }; l["ajout d'un cluster"] = delegate { using (ClusterForm c = new ClusterForm()) BaseTest.Do(c, "Edit", no); };
            l["supprimer un service"] = delegate { App.Cfg.Set("osv.ids", "1"); App.Cfg.Set("osv.1.name", "MonService"); App.Cfg.Set("osv.1.url", "http://127.0.0.1:9/"); using (OnlineForm c = new OnlineForm()) BaseTest.Do(c, "DelSvc"); }; end["supprimer un service"] = delegate { App.Cfg.Set("osv.ids", ""); };
            l["journaux WRL"] = delegate
            {
                Online.FakeHttp was = Online.Fake; Online.Fake = delegate(string m, string u, string body, out int code) { code = 200; return "{\"data\":[{\"id\":\"01234567-89ab-cdef-0123-456789abcdef\",\"name\":\"Maison\"},{\"id\":\"11234567-89ab-cdef-0123-456789abcdef\",\"name\":\"Portable\"}]}"; };
                try { using (OnlineForm c = new OnlineForm()) { ((Dictionary<string, TextBox>)BaseTest.Fld(typeof(OnlineForm), "t").GetValue(c))["wrl.key"].Text = "essai"; BaseTest.Do(c, "PickWrl"); } } finally { Online.Fake = was; }
            };
            OnlineForm help = null; l["aide d'un service"] = delegate { help = new OnlineForm(); BaseTest.Do(help, "ShowHelp", "Club Log", "La clé se demande sur le site.\r\nCollez-la ici."); }; end["aide d'un service"] = delegate { help.Dispose(); };
            l["nom d'une configuration de mémoires"] = delegate { using (MemListForm m = new MemListForm(rig)) BaseTest.Do(m, "Ask", "Enregistrer la configuration", "Nom de la configuration mémoire (5 mémoire(s)) :", "Mémoires 28-12-2026"); }; l["nouvelle mémoire"] = delegate { using (MemListForm m = new MemListForm(rig)) BaseTest.Do(m, "NewMem"); }; l["restaurer des mémoires"] = delegate { using (MemListForm m = new MemListForm(rig)) { string k = "memsnap." + rig.Def.Key + "."; Cfg.Set(k + "0.nom", "Relais"); Cfg.Set(k + "1.nom", "Portable"); Cfg.SetInt(k + "n", 2); BaseTest.Do(m, "RestoreConfig"); } };
            l["autre valeur du menu"] = delegate { using (MenuDlg m = new MenuDlg(rig)) BaseTest.Do(m, "Ask", "Menu 012", "Valeur à envoyer (hors liste ; actuelle : 5)", "5"); }; l["nom d'un préréglage"] = delegate { string k = "meq." + rig.Def.Key + "."; Cfg.Set(k + "0.nom", "Preset 1"); Cfg.SetInt(k + "n", 1); using (MicEqForm m = new MicEqForm(rig)) { ((ListBox)BaseTest.Fld(typeof(MicEqForm), "lstPre").GetValue(m)).SelectedIndex = 0; BaseTest.Do(m, "RenamePreset"); } };
            l["périphérique Bluetooth"] = delegate { using (OptionsDlg q = new OptionsDlg(rig, delegate { return 0; })) BaseTest.Do(q, "PickBt", new List<string[]> { new string[] { "Adaptateur A", "BTHENUM\\1" }, new string[] { "Adaptateur B", "BTHENUM\\2" } }); };
            l["alerte ROS"] = delegate { Set(typeof(RosGuard), "alarm", true); BaseTest.Did(typeof(RosGuard), "ShowForm", rig, 3.4); }; end["alerte ROS"] = delegate { RosGuard.Stop(false); }; l["alerte de liaison"] = delegate { BaseTest.Did(typeof(BtLink), "StopButton", true); }; end["alerte de liaison"] = delegate { BaseTest.Did(typeof(BtLink), "StopButton", false); };
            l["plage de la mesure"] = delegate { BaseTest.Did(typeof(RosSweep), "AskRange", log, 3000000L, 0L, 0L, 0L); }; Form ros = null; l["mesure en échec"] = delegate { ros = Make(In("RosSweep").GetNestedType("RosForm", Any), rig, 14000000L, 14350000L, 14000000L); BaseTest.Do(ros, "Ask", 14070000L); }; end["mesure en échec"] = delegate { ros.Dispose(); };
            Form host = null; l["liste longue"] = delegate { Ctl c = null; foreach (RadioDef r in Radios.Peek()) foreach (Ctl x in r.C) if (c == null && x.K == Kind.Choice && x.ItemList.Length > 20) c = x; HW w = HamRadioLink.Make.For(c); w.Rig = rig; host = new Form(); host.Text = "support"; host.Controls.Add(w); IntPtr h = host.Handle; BaseTest.Do(w, "LongPick", c.ItemList, 3, new Point(0, 0)); }; end["liste longue"] = delegate { host.Dispose(); };
            l["question du poste"] = delegate { Prompt.Ask("Nom du nouveau poste :", "Copier ce poste", "FTdx10 bis", log); }; l["aide de la vue config"] = delegate { using (Form f = (Form)BaseTest.Did(typeof(MainForm), "EditHelp")) f.ShowDialog(log); };
            l["7760, que restaurer"] = delegate { using (Form f = Make(In("IC7760.ConfigForm"), "IC-7760", false, null, null)) BaseTest.Do(f, "AskParts", true, true, true, 12, true, 40, null); }; l["7760, question"] = delegate { IC7760.Prompt.Ask("Nom de la mémoire :", "Mémoire", "DX"); };
        }
        // les autres fenêtres du programme, que les essais du journal n'ouvrent pas
        static void More(Dictionary<string, Func<Form>> l, Rig rig, RadioDef d, Qso one)
        {
            l["journal"] = delegate { return BaseTest.Owner; };
            foreach (string s in new string[] { "AudioFxForm", "DdeProbeForm", "ServerDlg", "AcomManagerForm" }) { string t = s; l[t] = delegate { return Make(In(t)); }; }
            l["ampli déconnecté"] = delegate { return new AcomForm(new AcomLink(new AcomSimPort())); }; l["ampli"] = delegate { AcomLink a = new AcomLink(new AcomSimPort()); a.PortName = AcomLink.SimName; a.Connect(); pump(1500); return new AcomForm(a); };
            foreach (int size in new int[] { 1, 2 }) { int z = size; l[z == 1 ? "ampli, présentation intermédiaire" : "ampli, présentation compacte"] = delegate { AcomLink a = new AcomLink(new AcomSimPort()); a.PortName = AcomLink.SimName; a.Connect(); pump(1500); AcomCfg.Panel = z; try { return new AcomForm(a); } finally { AcomCfg.Panel = 0; } }; }
            l["bouton Contest"] = delegate { return new ContestForm(rig); }; l["IC-PW2 déconnecté"] = delegate { return new Pw2Form(new Pw2Link(), "essai"); }; l["IC-PW2"] = delegate { Pw2Link a = new Pw2Link(); a.Host = Pw2Link.SimName; a.Connect(); pump(1500); return new Pw2Form(a, "essai"); };
            l["information ampli"] = delegate { return Make(In("AcomInfoForm"), new Func<string>(delegate { return "ligne 1\r\nligne 2"; }), "Informations"); };
            foreach (string k in new string[] { "ftdx10", "ic7300", "ts890", "ts590" }) { string key = k; Func<Rig> on = delegate { Rig r = new Rig(); string err; RadioDef q = Radios.ByKey(key); if (q != null) { r.Connect(q, new VirtualLink(q), out err); pump(900); } return r; }; if (k == "ftdx10") l["menu FTDX10"] = delegate { return Make(In("Ftdx10MenuForm"), on()); }; else if (k == "ic7300") l["menu Icom"] = delegate { return Make(In("IcomMenuForm"), on()); }; else l["menu " + k] = delegate { return Make(In("KwElMenuForm"), on()); }; }
            l["filtre de réception"] = delegate { return Make(In("RxFxForm"), rig, "nb"); }; l["essai d'une mesure"] = delegate { return Make(In("MeterTestDlg"), rig, "sm"); }; l["choix de parties"] = delegate { return Make(In("PartsDlg"), "Essai", "Que faut-il reprendre ?", new string[] { "Couleurs", "Raccourcis" }, new bool[] { true, false }, new bool[] { true, true }); };
            l["partage"] = delegate { return Make(In("ShareDlg"), d.Key, "FTDX10", new string[0]); }; l["refus com0com"] = delegate { return Make(In("RefusedDlg"), 52, "5002"); }; l["paire de ports"] = delegate { return Make(In("PairDlg"), "COM20", "COM21"); }; l["raccourcis Windows"] = delegate { return Make(In("ShortcutPicker"), new List<string> { "Essai" }); };
            l["réseau Icom"] = delegate { return Make(In("IcomLanDlg"), "essai"); }; l["réseau Kenwood"] = delegate { return Make(In("Ts890Dlg"), true); }; l["mise à jour"] = delegate { Updater.Info u = new Updater.Info(); u.Version = "9.99"; u.Notes = "- Nouveauté A\r\n- Nouveauté B"; return Make(In("UpdateDlg"), u, true); }; l["téléchargement"] = delegate { return Make(In("ProgressForm"), "Téléchargement de la version 9.99…"); };
            l["mesure du ROS"] = delegate { return Make(In("RosSweep").GetNestedType("RosForm", Any), rig, 14000000L, 14350000L, 14000000L); };
            l["7760, configuration"] = delegate { return Make(In("IC7760.ConfigForm"), "IC-7760", false, null, null); }; l["7760, moniteur"] = delegate { return Make(In("IC7760.MonitorForm")); }; l["7760, menus"] = delegate { return Make(In("IC7760.SetForm"), new IC7760.Rig()); }; l["7760, couleur"] = delegate { return Make(In("IC7760.ColorPickForm"), Color.Red, "Couleur"); }; l["7760, options"] = delegate { return Make(In("IC7760.OptionsForm"), null, null); };
            l["envois en cours"] = delegate { return new SendAllForm(new List<SendSvc> { new SendSvc { Name = "eQSL" }, new SendSvc { Name = "ClubLog" } }, new List<Qso> { one }); }; l["cascade"] = delegate { return Make(In("ScopeForm"), rig); };
            l["envoi groupé"] = delegate { return Make(In("Journal.SendAllDlg"), new List<SendSvc>(), new List<string> { "eQSL" }, 3); }; l["travail en cours"] = delegate { return Make(In("Journal.BgTaskForm"), "Import en cours"); }; l["recherche de clusters"] = delegate { return Make(In("Journal.ClusterSearchForm"), new Action<List<ClusterDef>>(delegate { })); }; l["essai des clusters"] = delegate { return Make(In("Journal.ClusterTestForm"), new List<ClusterDef>(), new Action(delegate { })); };
            l["recherche d'une rubrique"] = delegate { MenuStrip m = null; foreach (Control x in BaseTest.Owner.Controls) if (x is MenuStrip) m = (MenuStrip)x; return Make(In("Journal.HelpSearchForm"), m); };
        }
        // Échap referme chaque fenêtre, sans souris. Elles sont ouvertes ici sans bloquer le programme : un bouton « Annuler » qui ne compte que sur DialogResult n'y suffit pas (les étalonnages, jusqu'à la 2.45)
        [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, int m, IntPtr w, IntPtr l); [DllImport("user32.dll")] static extern IntPtr SetActiveWindow(IntPtr h); [DllImport("user32.dll")] static extern IntPtr GetActiveWindow(); [DllImport("user32.dll")] static extern IntPtr GetFocus(); [DllImport("kernel32.dll")] static extern int GetCurrentThreadId();
        delegate bool EnumProc(IntPtr h, IntPtr p); [DllImport("user32.dll")] static extern bool EnumThreadWindows(int id, EnumProc f, IntPtr p); [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n); [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        static readonly string[] Free = { "CalDlg", "MeterTestDlg", "SwrCalDlg", "KnobCalDlg" };      // jamais bloquantes dans le programme
        static void Leave(Form f)
        {
            if (f == BaseTest.Owner || f.IsDisposed) return; int ui = GetCurrentThreadId(), boxes = 0, n = 0; bool stop = false; Func<IntPtr> fore = Desk.Fore; Desk.Fore = GetActiveWindow;
            Thread w = new Thread(delegate() { while (!stop) { EnumThreadWindows(ui, delegate(IntPtr h, IntPtr p) { StringBuilder s = new StringBuilder(32); GetClassName(h, s, 32); if (s.ToString() == "#32770" && IsWindowVisible(h)) { boxes++; foreach (int id in new int[] { 7, 2, 1 }) PostMessage(h, 0x111, (IntPtr)id, IntPtr.Zero); } return true; }, IntPtr.Zero); Thread.Sleep(150); } }); w.IsBackground = true; w.Start();      // une question posée en fermant : non
            try { SetActiveWindow(f.Handle); pump(60); for (; n < 3 && !f.IsDisposed && f.Visible; n++) { IntPtr h = GetFocus(); if (h == IntPtr.Zero) h = f.Handle; PostMessage(h, 0x100, (IntPtr)27, (IntPtr)1); PostMessage(h, 0x101, (IntPtr)27, unchecked((IntPtr)(int)0xC0000001)); pump(300); } } finally { stop = true; w.Join(1000); Desk.Fore = fore; }
            bool gone = f.IsDisposed || !f.Visible, block = !gone && f.DialogResult != DialogResult.None && Array.IndexOf(Free, f.GetType().Name) < 0, work = f is BgTaskForm || f is ProgressForm, wait = !gone && !block && !work && !f.ControlBox && FormFace.Of(f).NavStops().Count == 0; if (!gone && !block && !work && !wait) bad++;      // travail en cours : elle se ferme quand il est vraiment arrêté
            o.Append("   (Échap : " + (gone ? "fermée" + (n > 1 ? " au " + n + "e appui" : "") : block ? "fermée seulement quand elle bloque le programme" : work ? "arrêt du travail demandé" : wait ? "sans effet, elle se ferme seule à la fin du travail" : "[!] reste ouverte") + (boxes > 0 ? ", " + boxes + " question(s)" : "") + ")\r\n");
        }
        // une fenêtre à onglets, ou les Paramètres : page par page
        static void Pages(Form f)
        {
            OptionsDlg q = f as OptionsDlg; if (q != null) { for (int i = 0; i < OptionsDlg.Spoken.Length; i++) { q.GoPage(i); pump(60); o.Append("  --- page " + OptionsDlg.Spoken[i] + "\r\n"); Dump(f); } return; }
            List<TabControl> t = new List<TabControl>(); Action<Control> find = null; find = delegate(Control p) { foreach (Control c in p.Controls) { if (c is TabControl && c.Visible) t.Add((TabControl)c); find(c); } }; find(f); if (t.Count == 0) { Dump(f); return; }
            for (int i = 0; i < t[0].TabCount; i++) { t[0].SelectedIndex = i; pump(60); o.Append("  --- onglet " + t[0].TabPages[i].Text + "\r\n"); Dump(f); }
        }
        // ------------------------------------------------------------ ordres parlés dans chaque fenêtre (2.47) : ce que « aller sur… » y connaît, et ce que valident deux appuis rapides sur +
        static readonly Dictionary<string, string> lists = new Dictionary<string, string>(); static double worst, first; static string slowest = ""; static int said;
        static string Twice(FormFace w) { NavList n = NavList.Find(w.F); Control b = w.Ok; string no; Action a = VoiceTwice.Of(w, null, out no); return a == null ? no ?? "rien" : n != null && n.Enter != null && (n.Ok == null || b != n.Ok) ? "action de la fenêtre" : "bouton « " + VoiceNames.Of(b, null) + " »"; }
        static void Orders(FormFace w)
        {
            System.Diagnostics.Stopwatch q = System.Diagnostics.Stopwatch.StartNew(); List<KeyValuePair<string, string>> l = VoiceNav.Places(w); double once = q.Elapsed.TotalMilliseconds; if (once > first) first = once; q.Restart(); l = VoiceNav.Places(w); double ms = q.Elapsed.TotalMilliseconds; if (ms > worst) { worst = ms; slowest = w.F.GetType().Name + ", " + l.Count + " noms"; } VoiceOrders v = new VoiceOrders(null, "fr", null, l); List<string> yes = v.SpotList; said += yes.Count; lists["fr|" + v.Srgs("fr-FR")] = w.F.Text; if (VoiceLang.Code == "fr") lists["en|" + new VoiceOrders(null, "en", null, l).Srgs("en-US")] = w.F.Text;
            HashSet<string> had = new HashSet<string>(yes); List<string> no = new List<string>(); foreach (KeyValuePair<string, string> p in l) if (new VoiceOrders(null, "fr", null, new List<KeyValuePair<string, string>> { p }).SpotList.Count == 0 && !no.Contains(p.Value)) no.Add(p.Value); o.Append("   (++ : " + Twice(w) + " ; aller sur : " + yes.Count + " noms" + (no.Count > 0 ? ", sauf " + string.Join(" / ", no.ToArray()) : "") + ")\r\n");
        }
        // les listes de phrases de toutes les fenêtres, données au vrai moteur de Windows, sans micro : aucune ne doit être refusée
        static void Engines()
        {
            foreach (string code in new string[] { "fr", "en" })
            {
                string lang, why, tok = VoiceEngine.Find(code, out lang, out why); if (tok == null) { info("  (info) voix, ordres dans les fenêtres : " + why); continue; } List<string> no = new List<string>(); int n = 0; Exception bad = null; System.Diagnostics.Stopwatch q = System.Diagnostics.Stopwatch.StartNew(); long most = 0; Thread t = new Thread((ThreadStart)delegate
                {
                    try { VoiceEngine g = new VoiceEngine(tok); string f = Path.Combine(Cfg.Dir, "essai-fenetre.grxml"); foreach (KeyValuePair<string, string> k in lists) { if (!k.Key.StartsWith(code + "|")) continue; n++; File.WriteAllText(f, k.Key.Substring(3).Replace(code == "fr" ? "fr-FR" : "en-US", lang), new UTF8Encoding(false)); long a = q.ElapsedMilliseconds; try { g.Load(1, f); } catch (Exception ex) { no.Add(k.Value + " (" + ex.Message + ")"); } most = Math.Max(most, q.ElapsedMilliseconds - a); } File.Delete(f); g.Close(); } catch (Exception ex) { bad = ex; }
                }); t.SetApartmentState(ApartmentState.MTA); t.Start(); check(t.Join(90000) && bad == null, "voix, ordres dans les fenêtres : " + bad); check(no.Count == 0, "voix, ordres dans les fenêtres, " + code + " : listes refusées par le moteur : " + string.Join(" ; ", no.ToArray())); info("  (info) voix, ordres dans les fenêtres, " + code + " : " + n + " listes chargées, la plus longue en " + most + " ms");
            }
            info("  (info) voix, « aller sur » : " + said + " noms, relevé le plus long " + worst.ToString("0.0") + " ms (" + slowest + "), " + first.ToString("0.0") + " ms la première fois"); check(worst < 120, "voix, « aller sur » : relevé en " + worst.ToString("0.0") + " ms (" + slowest + ")");
        }
        static readonly HashSet<object> told = new HashSet<object>(); static readonly HashSet<string> keys = new HashSet<string>();
        // HRL_TOUT=1 : tout ce que la fenêtre peut montrer est rendu visible et actif (boutons grisés, parties cachées), pour voir si le clavier l'atteindrait
        static void Force(Control p) { foreach (Control c in p.Controls) { try { if (!c.Visible && !(c is TabPage)) c.Visible = true; if (!c.Enabled) c.Enabled = true; ToolStrip b = c as ToolStrip; if (b != null) foreach (ToolStripItem i in b.Items) { i.Available = true; i.Enabled = true; } } catch { } if (!(c is ToolStrip) && !(c is UpDownBase) && !(c is DataGridView)) Force(c); } }
        static void Dump(Form f)
        {
            if (Environment.GetEnvironmentVariable("HRL_TOUT") != null) { Force(f); pump(60); } FormFace w = FormFace.Of(f); List<NavStop> l = w.NavStops(); HashSet<Control> on = new HashSet<Control>(); keys.Clear(); foreach (NavStop s in l) keys.Add(s.Key); HashSet<string> names = new HashSet<string>(); foreach (NavStop s in l)
            {
                stops++; if (s.Box != null) on.Add(s.Box); FormStop q = s as FormStop; if (q != null && q.Group != null) foreach (Control r in q.Group) on.Add(r); string n = s.Name, t = VoiceLang.Say(VoiceNav.Phrase(s, null, true, true)); bool no = VoiceNames.Unnamed(n) && !(n == "liste" || n == "onglets" || n == s.Role || (n == "date" && s.Box is DateTimePicker)), two = !names.Add(n + s.Role); if (no) bad++;
                o.Append("   " + (no ? "[!] " : two ? "[=] " : "") + t + (no || two ? "      <" + (s.Box != null ? s.Box.GetType().Name + " « " + s.Box.Text.Replace("\n", " ").Replace("\r", "") + " » " + s.Box.Left + "," + s.Box.Top : "") + ">" : "") + "\r\n");
            }
            string all = VoiceLang.Say(w.All()); o.Append("   … " + all.Length + " caractères : " + (all.Length > 600 ? all.Substring(0, 600) + "…" : all) + "\r\n"); Orders(w); Lost(f, on);
        }
        static readonly FieldInfo ItemClick = typeof(ToolStripItem).GetField("EventClick", Any);
        static bool Clicked(ToolStripItem i) { return i is ToolStripButton || i is ToolStripDropDownItem || ((EventHandlerList)Events.GetValue(i, null))[ItemClick.GetValue(null)] != null; }
        // éléments sur lesquels la souris agit, champs et listes, que Tab n'atteint pas
        static readonly FieldInfo[] Clicks = { typeof(Control).GetField("EventClick", Any), typeof(Control).GetField("EventMouseDown", Any), typeof(Control).GetField("EventMouseClick", Any), typeof(Control).GetField("EventMouseUp", Any) }; static readonly PropertyInfo Events = typeof(Component).GetProperty("Events", Any);
        // la classe traite elle-même la souris (élément dessiné)
        static bool Mouse(Control c) { foreach (string s in new string[] { "OnMouseDown", "OnMouseUp", "OnMouseClick", "OnClick", "OnMouseDoubleClick" }) foreach (MethodInfo m in c.GetType().GetMethods(BindingFlags.Instance | BindingFlags.NonPublic)) if (m.Name == s && m.DeclaringType.Assembly == typeof(MainForm).Assembly) return true; return false; }
        // exceptées : les étiquettes du menu du FTdx10 (un clic efface un bandeau) et des envois (un clic montre un échec dans le rapport, qui se lit juste après)
        static void Lost(Control p, HashSet<Control> on)
        {
            HashSet<Control> names = new HashSet<Control>(); foreach (Control c in p.Controls) if (on.Contains(c)) foreach (int side in new int[] { -1, 0, 2 }) { Label l = VoiceNames.Near(c, side); if (l != null) names.Add(l); }      // étiquette d'un élément atteint : un clic dessus fait la même chose
            foreach (Control c in p.Controls)
            {
                if (!c.Visible || !c.Enabled) continue; ToolStrip b = c as ToolStrip; if (b != null) foreach (ToolStripItem i in b.Items) if (i.Available && i.Enabled && Clicked(i) && !(i is ToolStripStatusLabel && i.Text.Trim().Length == 0) && !keys.Contains("b:" + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(i)) && told.Add(i)) { bad++; o.Append("   [hors d'atteinte] " + i.GetType().Name + " « " + i.Text + " » de la barre\r\n"); }
                if (on.Contains(c)) { if (c is TabControl || b != null) Lost(c, on); continue; } bool click = (c.Cursor == Cursors.Hand || Mouse(c) || FormStop.Is(c)) && !names.Contains(c); EventHandlerList e = (EventHandlerList)Events.GetValue(c, null); foreach (FieldInfo k in Clicks) if (e[k.GetValue(null)] != null && !names.Contains(c)) click = true;
                if (click && !(c is MetalTitleBar) && !(c is Label && (c.FindForm() is Ftdx10MenuForm || c.FindForm() is SendAllForm)) && told.Add(c)) { bad++; o.Append("   [hors d'atteinte] " + c.GetType().Name + " « " + c.Text.Replace("\n", " ").Replace("\r", "") + " » " + c.Left + "," + c.Top + "\r\n"); } Lost(c, on);
            }
        }
    }
}
