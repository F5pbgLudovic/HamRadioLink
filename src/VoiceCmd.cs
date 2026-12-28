using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Timer = System.Windows.Forms.Timer;

namespace HamRadioLink
{
    // Ordres parlés (2.39) : l'opérateur tient une touche, dit un ordre et lâche la touche. HamRadioLink règle le poste, le relit et annonce ce que le poste a vraiment pris.
    // Désactivés par défaut (Paramètres > Ordres parlés). Le micro et la reconnaissance sont dans un programme à part (VoiceEar), qui dort tant que la touche n'est pas tenue ; ici, rien n'attend jamais dans le fil de l'affichage.
    // Règles : ni émission, ni accord d'antenne, ni VOX, ni ampli à la voix. Une hausse de puissance, un changement d'antenne, une forte hausse du volume ou une phrase mal entendue attendent un « oui ».
    public static class VoiceCmd
    {
        public const string KeyId = "v-ecoute"; public const Keys Proposed = Keys.RControlKey;      // Ctrl de droite : se trouve au toucher et ne fait rien toute seule
        public static bool On { get { return Cfg.GetBool("voix.ordres", false); } }
        const double High = 0.50, Low = 0.30;      // note du moteur : au-dessus de High, l'ordre est exécuté ; entre les deux, HamRadioLink demande « oui » ; en dessous, la phrase n'est pas comprise (318 phrases et 49 enregistrements d'essai)
        const int Brief = 400, AskFor = 20000, Wait = 4000;      // ms : touche lâchée trop tôt ; durée d'une question ; réponse du poste

        // ------------------------------------------------------------ mise en route
        static Control win; static Func<Rig> active; static Action<string> note; static readonly Timer tm = new Timer(); static DateTime stamp;
        static string Exe { get { return Application.ExecutablePath; } }
        // w : fenêtre principale ; notice : montre un texte dans sa ligne d'état
        public static void Start(Control w, Func<Rig> act, Action<string> notice) { if (win != null) return; win = w; active = act; note = notice; stamp = File.GetLastWriteTimeUtc(Exe); if (tm.Interval != 25) { tm.Interval = 25; tm.Tick += delegate { Tick(Environment.TickCount); }; Beat.Add(Watch); } if (On) After(4000, Open); }
        static void Ui(Action a) { try { win.BeginInvoke(a); } catch { } }      // fenêtre déjà fermée : plus rien à dire
        static void After(int ms, Action a) { Timer t = new Timer(); t.Interval = ms; t.Tick += delegate { t.Dispose(); a(); }; t.Start(); }
        public static void TurnOn()
        {
            VoiceLang.Keep(); Cfg.SetBool("voix.ordres", true); if (!Cfg.GetBool("voix.ordres.touche", false)) { if (Shortcuts.Get(null, KeyId) == Keys.None) Shortcuts.Set(null, KeyId, Proposed); Cfg.SetBool("voix.ordres.touche", true); } Cfg.Save(); falls = 0; Open();      // touche proposée une seule fois : effacée par l'opérateur, elle le reste
        }
        public static void TurnOff() { Cfg.SetBool("voix.ordres", false); Cfg.Save(); Stop(); }
        public static void Stop() { Rest(); question = null; EarLink e = ear; ear = null; ready = false; trouble = null; if (e != null) e.Close(false); }

        // ------------------------------------------------------------ programme d'écoute
        // langue des ordres : celle choisie, sinon celle de la voix, sinon l'anglais (Windows n'écoute pas toutes les langues qu'il parle)
        public static string Lang { get { string c = Cfg.Get("voix.ordres.langue", ""); if (!VoiceOrders.Speaks(c)) c = VoiceLang.Code; return VoiceOrders.Speaks(c) ? c : "en"; } }
        // la langue des ordres ou celle de la voix vient de changer dans les Paramètres : le programme d'écoute repart avec la nouvelle
        public static void LangChanged() { if (code == Lang) return; bool open = ear != null || trouble != null; Stop(); falls = 0; if (open) Open(); }
        static EarLink ear; static bool ready; static string code, lang, trouble; static int falls, born;      // code : « fr » ; lang : langue exacte du moteur, « fr-CA »
        public static bool Ready { get { return ready; } }
        public static string Trouble { get { return trouble; } }      // ce qui empêche d'écouter, montré dans les Paramètres ; null = rien
        static void Open()
        {
            if (!On || ear != null) return; ready = false; sent = trouble = null; if (File.GetLastWriteTimeUtc(Exe) != stamp) { trouble = "HamRadioLink vient d'être mis à jour, fermez-le et relancez-le"; return; }      // le fichier sur le disque n'est plus le programme qui tourne
            code = Lang; try { EarLink me = null; me = new EarLink(Exe, code, delegate(string[] p) { Ui(delegate { if (me == ear) Heard(p); }); }, delegate { Ui(delegate { if (me == ear) Fell(); }); }); ear = me; born = Environment.TickCount; } catch (Exception ex) { trouble = "programme d'écoute : " + ex.Message; CatLog.Event("ordres", trouble); }
        }
        // le programme d'écoute s'est arrêté
        static void Fell()
        {
            bool busy = st != St.Idle; ear = null; ready = false; Rest(); if (trouble != null || !On) return; CatLog.Event("ordres", "le programme d'écoute s'est arrêté"); if (busy) Tell("L'écoute s'est arrêtée. Recommencez dans un instant.");
            if (++falls <= 3) After(1500, Open); else trouble = "le programme d'écoute s'arrête tout seul, voir le journal des commandes";
        }
        static void Stuck(string why) { CatLog.Event("ordres", why + " : programme d'écoute relancé"); ear.Close(true); Fell(); }

        // liste des phrases du poste affiché, avec ses réglages du moment. Fabriquée hors du fil de l'affichage, donnée au programme d'écoute seulement si elle a changé (autre poste, autre mode, touche renommée…).
        static VoiceOrders orders; static string sent; static bool loaded, bare; static int prep;      // bare : le moteur a refusé les noms d'une fenêtre, ils ne lui sont plus donnés
        static void Prepare()
        {
            loaded = false; Rig r = active(); EarLink e = ear; string old = sent, l = lang, c = code; int n = ++prep; FormFace w = bare ? null : Ahead; List<KeyValuePair<string, string>> pl = Places, own = w != null ? VoiceNav.Places(w) : null;
            ThreadPool.QueueUserWorkItem(delegate
            {
                VoiceOrders v = null; string t = null, file = null;
                for (int i = 0; i < 3 && file == null; i++) try { v = new VoiceOrders(r, c, pl, own); v.Ahead = w; t = v.Srgs(l); if (t == old) break; file = TempFile(t); } catch (Exception ex) { v = null; if (i == 2) CatLog.Event("ordres", "liste des phrases : " + ex.Message); Thread.Sleep(20); }      // la face du poste est peut-être en train d'être modifiée
                Ui(delegate { if (n != prep || e != ear) return; loaded = true; if (v == null) return; orders = v; if (file != null) { sent = t; e.Send("ordres", file); } });
            });
        }
        // endroits de la fenêtre où « aller sur… » mène, relevés dans le fil de l'affichage (moins d'une milliseconde)
        static INavFace face; static INavFace Face { get { return face ?? win as INavFace; } }
        // le journal, ou toute autre fenêtre du programme, quand elle est devant (2.47) : ses propres touches d'abord, et leur nom seul suffit
        static FormFace Ahead { get { Form f = Control.FromHandle(Desk.Fore()) as Form; return f == null || f == win || f is MainForm || !f.Visible ? null : FormFace.Of(f); } }
        public static List<KeyValuePair<string, string>> Places { get { return Face != null ? VoiceNav.Places(Face) : null; } }
        static string TempFile(string text) { string f = Path.Combine(Path.GetTempPath(), "hrl-ordres-" + Guid.NewGuid().ToString("N") + ".grxml"); File.WriteAllText(f, text, new UTF8Encoding(false)); return f; }      // effacé par le programme d'écoute

        // ------------------------------------------------------------ touche tenue
        enum St { Idle, Opening, Listening, Thinking } static St st; static int turn, at, pressed, released; static bool down, far; static Func<bool> held; static Action<string> trial;      // far : touche tenue devant une autre fenêtre
        public static int Level;      // niveau du micro, 0 à 100
        const string Hint = "Tenez la touche pendant que vous parlez.";
        // Touche tapée dans la fenêtre principale ; vrai = prise. right : touche de droite du clavier (Windows donne le même code aux deux touches Ctrl).
        public static bool Key(Keys k, bool right, bool repeat)
        {
            if (!On) return false; if (right && k == (Keys.Control | Keys.ControlKey)) k = Keys.RControlKey; Keys want = Shortcuts.Get(null, KeyId);
            if (want != Keys.None && k == want) { if (!repeat && st == St.Idle) { Look(k & Keys.KeyCode); Press(delegate { return Desk.Down(vk); }, null); } return true; }
            if (!repeat) Cancel("autre touche"); return false;      // autre touche pendant l'écoute : c'était une combinaison (Ctrl + …), pas un ordre
        }

        // ---- la même touche quand une autre fenêtre est devant (2.42)
        // Dix fois par seconde, HamRadioLink demande à Windows si cette touche-là est enfoncée. Pas de crochet clavier : ce qui est tapé dans les autres programmes n'est ni reçu ni gardé.
        // Elle doit rester enfoncée seule un court instant : Ctrl + C, Ctrl + clic… restent à l'autre programme, sans ouvrir le micro.
        public static bool Everywhere { get { return Cfg.GetBool("voix.ordres.partout", true); } }
        public static bool Harmless(Keys k) { return k == Keys.RControlKey || (k >= Keys.F13 && k <= Keys.F24); }      // touches qui, seules, ne font rien dans les autres programmes
        static Keys Wide { get { Keys k = On ? Shortcuts.Get(null, KeyId) : Keys.None; return Harmless(k) && (Everywhere || Ahead != null) ? k : Keys.None; } }      // None : la touche n'agit que dans la fenêtre principale ; dans les autres fenêtres de HamRadioLink, elle agit toujours
        const int Alone = 200;      // ms
        static int vk; static bool spent, arming; static readonly bool[] before = new bool[255];      // before : ce qui était déjà enfoncé en même temps que la touche
        static readonly int[] Mods = { 1, 2, 4, 5, 6, 0x10, 0x11, 0x12, 0x5B, 0x5C, 0xA2 };      // souris, Maj, Ctrl, Alt, Windows, Ctrl de gauche
        static bool Other(int i) { return i != vk && (i != 0x11 || vk != 0xA3) && Desk.Down(i); }      // 0x11 : l'une ou l'autre des touches Ctrl ; 0xA3 : celle de droite
        static void Look(Keys k) { vk = (int)k; for (int i = 1; i < before.Length; i++) before[i] = Other(i); }
        // autre touche ou bouton de la souris enfoncé depuis : combinaison destinée à l'autre programme
        static bool Mixed() { bool yes = false; for (int i = 1; i < before.Length; i++) { bool d = Other(i); yes |= d && !before[i]; before[i] &= d; } return yes; }
        static void Watch()
        {
            Keys k = Wide; if (k == Keys.None || !Desk.Down((int)k)) { spent = false; return; } if (spent) return; spent = true;      // un appui = un seul ordre
            if (st != St.Idle || Desk.Fore() == win.Handle || Desk.Focus() is KeyBox || !First()) return;      // fenêtre principale : Key s'en charge ; KeyBox : l'opérateur est en train de choisir la touche
            Look(k); foreach (int i in Mods) if (before[i]) return; arming = true; at = Environment.TickCount; tm.Start();
        }
        // deux HamRadioLink ouverts (--data=…) : un seul répond quand aucun des deux n'est devant
        static Mutex only; static bool First() { if (only != null) return true; Mutex m = new Mutex(false, "HamRadioLink-ordres"); bool mine; try { mine = m.WaitOne(0); } catch (AbandonedMutexException) { mine = true; } if (mine) only = m; else m.Close(); return mine; }
        // la fenêtre principale n'est plus devant : l'ordre en cours continue si la touche agit partout
        public static void Left() { if (Wide == Keys.None) Cancel("la fenêtre de HamRadioLink n'est plus active"); }

        // stillHeld : la touche est-elle encore tenue ? tryOut : essai des Paramètres, reçoit ce qui a été entendu, rien n'est envoyé au poste
        public static void Press(Func<bool> stillHeld, Action<string> tryOut)
        {
            if (st != St.Idle) return; arming = far = false; trial = tryOut; string no = Refusal(); if (no != null) { Tell(no); return; }
            Voice.Hold = true; held = stillHeld; down = true; pressed = released = at = Environment.TickCount; st = St.Opening; turn++; if (question != null && Since(question.At) > AskFor) question = null;
            List<string> no2 = new List<string>(); foreach (KeyValuePair<string, string> kv in Cfg.WithPrefix("rx.")) if (kv.Key.EndsWith(".carte") && kv.Value.Length > 0) no2.Add(kv.Value);      // son reçu d'un poste : jamais pris pour le micro
            ear.Send("ouvre", turn, question != null ? 1 : 0, Cfg.Get("voix.micro", ""), string.Join("|", no2.ToArray())); Prepare(); tm.Start();
        }
        static string Refusal()
        {
            if (!On) return "Cochez d'abord « Activer les ordres parlés »."; if (trouble != null) return "Écoute impossible : " + trouble + "."; if (!ready) { Open(); return "L'écoute se prépare, un instant."; } Rig r = active();
            return !Voice.OnAir ? null : r != null && VoiceWatch.OnAir(r) && !r.Tx && !r.PttByButton ? "Le VOX écoute le micro : l'ordre partirait sur l'air. Coupez le VOX." : "Poste en émission : pas d'ordre parlé.";
        }
        static int Since(int t) { return unchecked(Environment.TickCount - t); }
        static void Rest() { st = St.Idle; down = arming = false; Voice.Hold = false; Level = 0; }
        // écoute abandonnée sans rien dire ; la raison va dans le journal des commandes
        public static void Cancel(string why) { if (st != St.Opening && st != St.Listening) return; CatLog.Event("ordres", "abandonné : " + why); ear.Send("annule"); Rest(); note(""); }
        // quarante fois par seconde, seulement pendant qu'une touche est tenue ou qu'une réponse est attendue
        static void Tick(int now)
        {
            if (arming) { if (!Desk.Down(vk) || Mixed()) arming = false; else if (unchecked(now - at) < Alone) return; else { CatLog.Event("ordres", "touche tenue devant une autre fenêtre"); Press(delegate { return Desk.Down(vk); }, null); far = true; } }
            if (down && !held()) { down = false; released = now; } if (down && trial == null && (Desk.Fore() == win.Handle ? Desk.Click : Mixed())) Cancel("autre touche ou clic");      // Ctrl + clic sur la face, Ctrl + C ailleurs : ce n'était pas un ordre
            switch (st)
            {
                case St.Idle: tm.Stop(); return;
                case St.Opening: if (!down) { bool brief = released - pressed < Brief; Cancel("touche lâchée avant le bip"); if (!brief || !far) Tell(brief ? Hint : "Le micro n'était pas encore ouvert : parlez après le bip."); } else if (now - at > 5000) Stuck("le micro ne s'ouvre pas"); return;      // ailleurs, un appui bref ne s'adressait sans doute pas à HamRadioLink : silence
                case St.Listening: if (!down && (loaded || now - released > 3000)) { ear.Send("ferme"); st = St.Thinking; at = now; note(VoiceLang.Say("un instant…")); } else if (now - at > VoiceEar.MaxMs + 9000) Stuck("l'écoute ne se termine pas"); return;
                case St.Thinking: if (now - at > 9000) Stuck("la reconnaissance ne répond pas"); return;
            }
        }

        // ------------------------------------------------------------ réponses du programme d'écoute
        static void Heard(string[] p)
        {
            switch (p[0])
            {
                case "pret": lang = p[1]; ready = true; ear.Send("reponses", TempFile(VoiceOrders.SrgsReply(code, lang))); Prepare(); CatLog.Event("ordres", "écoute prête en " + Since(born) + " ms (" + lang + ", programme " + ear.Pid + ")"); return;
                case "absent": trouble = p[1]; CatLog.Event("ordres", trouble); return;
                case "erreur": CatLog.Event("ordres", "erreur de la reconnaissance vocale : " + p[1]); if (orders != null && orders.Ahead != null) { bare = true; sent = null; } if (st != St.Idle) { Rest(); Tell("La reconnaissance vocale de Windows a échoué. Recommencez."); } return;
                case "charge": return;
            }
            if (st == St.Idle || p[1] != turn.ToString()) return;      // écoute abandonnée entre-temps
            switch (p[0])
            {
                case "ecoute": st = St.Listening; at = Environment.TickCount; if (Cfg.GetBool("voix.bip", true)) Voice.Beep(); note(VoiceLang.Say("parlez…")); return;
                case "niveau": Level = int.Parse(p[2]); return;
                case "refus": Rest(); CatLog.Event("ordres", "micro : " + p[2]); Tell("Écoute impossible : " + p[2] + "."); return;
                case "rien": { bool brief = !down && released - pressed < Brief; Rest(); if (brief && far) { note(""); return; } Tell(brief || p[2] == "court" ? Hint : p[2] == "muet" ? "Le micro ne donne aucun son : vérifiez qu'il n'est pas coupé." : "Je n'ai rien entendu."); return; }
                case "dit": Rest(); Understand(p); return;
            }
        }
        class Phrase { public string Text; public double Note; public VoiceOrder O; }
        // p : dit, numéro, durée de la reconnaissance, durée du son, crête, puis les phrases (« ? » devant : rejetée par le moteur ; « | » devant : autre lecture possible)
        static void Understand(string[] p)
        {
            falls = 0; CatLog.Event("ordres", "entendu (" + p[3] + " ms de son, crête " + p[4] + ", compris en " + p[2] + " ms) : " + string.Join(" ; ", p, 5, p.Length - 5)); List<Phrase> l = new List<Phrase>(); string best = "";
            for (int i = 5; i < p.Length; i++)
            {
                if (p[i][0] == '|') continue; bool no = p[i][0] == '?'; string s = no ? p[i].Substring(1) : p[i]; int k = s.IndexOf(' '); if (k < 0) continue; Phrase x = new Phrase(); x.Note = double.Parse(s.Substring(0, k), CultureInfo.InvariantCulture); x.Text = s.Substring(k + 1);
                if (best.Length == 0) best = x.Text; if (!no && x.Note >= Low && orders != null && (x.O = orders.Parse(x.Text)) != null) l.Add(x);
            }
            if (trial != null) { string t = ""; foreach (Phrase x in l) t += (t.Length > 0 ? ", puis " : "") + x.Text; Tell(l.Count > 0 ? "Compris : " + t + "." : "Pas compris." + (best.Length > 0 ? " J'ai cru entendre : " + best + "." : "")); return; }
            Plan q = question; string say = l.Count == 1 && l[0].O.Do == VoiceOrder.Act.Talk ? l[0].O.What : "";
            if (q != null && (l.Count == 0 || (say == "oui" && l[0].Note < High))) { string no = VoiceOrders.YesNo(Lang, false); Tell((l.Count == 0 ? "Pas compris. " : "") + "Dites " + Yes + ", ou " + no + "."); return; } question = null;
            if (l.Count == 0) { Tell("Pas compris."); return; } if (say == "non") { Tell("Rien n'a été changé."); return; } if (say == "oui") { if (q != null) Do(null, true, q); return; }
            Rig r = active(); foreach (Phrase x in l) Do(new Order { R = r, V = orders, O = x.O }, x.Note >= High, null);
        }
        static string Yes { get { return VoiceOrders.YesNo(Lang, true); } }      // le mot que l'écoute attend, dans la langue des ordres
        // réponse : dite, et montrée dans la ligne d'état dans la langue de la voix
        static void Tell(string text) { if (text.Length == 0) { if (trial == null) note(""); return; } if (trial != null) trial(VoiceLang.Say(text)); else note(VoiceLang.Say(text)); Voice.Say(text, Voice.Ask, null); }

        // ------------------------------------------------------------ exécution, l'un après l'autre, dans un fil à part : chaque réglage attend la réponse du poste
        class Order { public Rig R; public VoiceOrders V; public VoiceOrder O; }
        class Job { public Order O; public bool Sure; public Plan P; }
        class Step { public Ctl C; public string V; public Step(Ctl c, string v) { C = c; V = v; } }
        // ce qu'un ordre va faire : les réglages et leur valeur, la phrase qui l'annonce ; Risky : attend un « oui »
        class Plan { public Rig R; public List<Step> L = new List<Step>(); public string Text = "", Band; public Item Key; public Ctl BandCtl; public bool Risky; public Plan Undo; public int At; }
        static Plan question;      // attend « oui » ou « non »
        static readonly Queue<Job> jobs = new Queue<Job>(); static bool working;
        static void Do(Order o, bool sure, Plan p) { VoiceWatch.Quiet = true; lock (jobs) { jobs.Enqueue(new Job { O = o, Sure = sure, P = p }); if (working) return; working = true; } ThreadPool.QueueUserWorkItem(delegate { Work(); }); }
        static void Work()
        {
            string all = ""; Plan ask = null;
            while (true)
            {
                Job j; lock (jobs) { if (ask != null) jobs.Clear(); if (jobs.Count == 0) { working = false; break; } j = jobs.Dequeue(); } string t;
                try { t = j.P != null ? Carry(j.P) : Run(j.O, j.Sure, out ask); } catch (Exception ex) { t = "Ordre impossible."; CatLog.Event("ordres", (j.O != null ? j.O.O.ToString() : j.P.Text) + " : " + ex.Message); }
                if (ask != null) t = VoiceOrders.Cap(ask.Text) + " ? Dites " + Yes + "."; CatLog.Event("ordres", (j.O != null ? j.O.O.ToString() : j.P.Text) + " -> " + t); if (t.Length > 0) all += (all.Length > 0 ? " " : "") + t;
            }
            Ui(delegate { lock (jobs) if (!working) VoiceWatch.Resume(); if (ask != null) { ask.At = Environment.TickCount; question = ask; } Tell(all); });
        }
        static string OnUi(Func<string> f) { string r = null; ManualResetEvent e = new ManualResetEvent(false); Ui(delegate { try { r = f(); } finally { e.Set(); } }); e.WaitOne(3000); return r ?? "Valeur illisible."; }

        // un ordre : la phrase à dire ; ask : la question à poser avant de le faire
        static string Run(Order j, bool sure, out Plan ask)
        {
            ask = null; VoiceOrder o = j.O; Rig r = j.R; string no;
            if (o.Do == VoiceOrder.Act.Talk) switch (o.What) { case "silence": Voice.Stop(); return ""; case "répète": return OnUi(delegate { return VoiceWatch.Answer("v-repete"); }); case "aide": return Help; case "annule": break; default: return ""; }
            if (o.Do == VoiceOrder.Act.Read && o.W == null) return OnUi(delegate { return VoiceWatch.Answer(o.What); }); if (o.Do == VoiceOrder.Act.Go) return OnUi(delegate { string g = VoiceNav.GoTo(o.Near ? j.V.Ahead : Face, o.What); return g.Length == 0 ? g : VoiceOrders.Cap(g) + "."; });      // rien n'est envoyé au poste : pas de « oui » à attendre
            if ((no = NotReady(r)) != null) return no;
            if (o.Do == VoiceOrder.Act.Read) { r.ReadBack(o.W.C, null, 1500); return VoiceOrders.Cap(Named(r, o.W.C, r.Get(o.W.C.Id))) + "."; }
            Plan p = o.Do == VoiceOrder.Act.Talk ? Back(r, out no) : Make(r, j.V, o, out no); if (p == null) return no; if ((no = Locked(p)) != null) return no; if (p.Risky || !sure) { ask = p; return ""; } return Carry(p);
        }
        // aide dite dans la langue des ordres quand la voix la parle aussi ; sinon, seulement où trouver la liste
        static string Help { get { string o = Lang; return o != VoiceLang.Code ? "La liste complète est dans les Paramètres, Ordres parlés." : o == "fr" ? HelpFr : VoiceLang.Mark + VoiceOrders.HelpText(o) + VoiceLang.Mark; } }
        const string HelpFr = "Dites le nom d'un réglage pour l'entendre : fréquence, puissance, signal. Dites sa valeur pour le changer : 14 230, bande des 20 mètres, mode U S B, puissance 50 watts, augmente le volume. Aller sur, et le nom d'une touche, pour s'y rendre. Annule, pour revenir en arrière. La liste complète est dans les Paramètres, Ordres parlés.";
        static string NotReady(Rig r) { return r == null || r.Def == null || !r.Live || !r.Connected ? "Aucun poste connecté." : r.Loading ? "Lecture du poste en cours." : null; }
        // verrous de l'opérateur : programme entier, élément de la face, case d'une rangée (même éclatée en plusieurs touches)
        static string Locked(Plan p)
        {
            if (MainForm.AppLocked) return "Programme verrouillé."; if (p.R.Tx || p.R.PttByButton) return "Poste en émission : rien n'a été changé."; List<Step> l = p.L; if (p.Key != null) { l = new List<Step>(); l.Add(new Step(p.BandCtl, p.Key.Code)); }
            foreach (Step s in l) foreach (Ctl x in p.R.Def.C)
            {
                if (x != s.C && x.Share != s.C.Id) continue; string k = "lock." + p.R.Def.Key + "." + p.R.FreqCase(x.Id); bool whole = Cfg.GetBool(k, false), own = x.K == Kind.Choice && Array.Exists(x.AllItems, delegate(Item it) { return it.Code == s.V; });
                if ((x == s.C && whole) || (own && (whole || Cfg.GetBool(k + "." + s.V, false)))) return "Réglage verrouillé sur l'écran.";
            }
            return null;
        }

        // ------------------------------------------------------------ de l'ordre aux réglages
        static Plan Make(Rig r, VoiceOrders v, VoiceOrder o, out string no)
        {
            no = null; RadioDef d = r.Def; Plan p = new Plan(); p.R = r; Ctl c = o.W != null ? o.W.C : null; string val = null; Ctl fc = VoiceText.FreqCtl(r); long f = fc != null ? r.GetL(fc.Id) : 0; if (v.Def != d) { no = "Le poste a changé. Recommencez."; return null; }
            switch (o.Do)
            {
                case VoiceOrder.Act.Freq: case VoiceOrder.Act.Shift:
                    { long hz = o.Do == VoiceOrder.Act.Freq ? o.Hz : f + o.Hz; if (fc == null || (o.Do == VoiceOrder.Act.Shift && f <= 0)) { no = "Fréquence du poste inconnue."; return null; } if (hz < 30000 || hz > d.MaxFreq) { no = "Fréquence hors des limites du poste."; return null; } c = fc; val = hz.ToString(CultureInfo.InvariantCulture); p.Risky = o.Doubt; break; }
                case VoiceOrder.Act.Band:
                    { long hz; v.BandTarget(o.What, out p.Key, out hz); if (fc == null) { no = "Fréquence du poste inconnue."; return null; } p.Band = p.Text = o.What; p.BandCtl = v.BandCtl; p.L.Add(new Step(fc, hz.ToString(CultureInfo.InvariantCulture))); return p; }
                case VoiceOrder.Act.Vfo: c = VoiceOrders.VfoCtl(d); val = o.What == "B" ? "1" : "0"; break;
                case VoiceOrder.Act.Mode:
                    {
                        string m = o.What == "blu" ? (f < 10000000 && f / 1000000 != 5 ? "lsb" : "usb") : o.What; Item it = v.ModeItem(m); c = v.ModeC; if (it != null) { val = it.Code; break; }      // B L U : LSB sous 10 MHz, sauf sur 60 mètres
                        VoiceOrders.Word w = v.Words.Find(delegate(VoiceOrders.Word x) { return x.Name == "mode data"; }); if (m != "data" || w == null) { no = "Ce poste n'a pas ce mode."; return null; } c = w.C; val = c.K == Kind.Toggle ? c.OnSend : w.On.Code; break;
                    }
                case VoiceOrder.Act.Switch: val = o.Value > 0 ? c.OnSend : c.OffSend; break;
                case VoiceOrder.Act.Choose: val = o.It.Code; break;
                case VoiceOrder.Act.Set: case VoiceOrder.Act.Vary:
                    {
                        int cur, raw; bool known = int.TryParse(r.Get(c.Id), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out cur); if (o.Do == VoiceOrder.Act.Set) { if (!v.Raw(o.W, o.Value, o.Unit, out raw, out no)) return null; }
                        else if (!known) { no = "Valeur actuelle inconnue."; return null; } else if (o.Bare) raw = v.Notch(o.W, cur, o.Value > 0 ? 1 : -1); else if (!v.Vary(o.W, cur, o.Value, o.Unit, out raw, out no)) return null; val = raw.ToString(CultureInfo.InvariantCulture); break;
                    }
            }
            Add(p, c, val); return p;
        }
        static void Add(Plan p, Ctl c, string v) { p.L.Add(new Step(c, v)); p.Text += (p.Text.Length > 0 ? ", " : "") + Named(p.R, c, v); p.Risky |= Risk(p.R, c, v); }
        // puissance en hausse, autre antenne d'émission, volume qui monte de plus de 30 % de sa course
        static bool Risk(Rig r, Ctl c, string v)
        {
            string was = r.Get(c.Id); if (was != null && Rig.Same(c, was, v)) return false; int a, b; bool num = int.TryParse(v, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out b), known = int.TryParse(was, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out a); string n = VoiceText.Name(r.Def, c);
            return n == "antenne" || (c == RosGuard.PowerCtl(r) || n == "puissance" ? !known || !num || b > a : n == "volume" && known && num && b - a > (MeterCal.KnobMax(r.Def, c) - c.Min) * 0.3);
        }
        // un réglage et une valeur, en mots
        static string Named(Rig r, Ctl c, string v)
        {
            long hz; if (c.K == Kind.Freq) return VoiceText.Freq(long.TryParse(v, out hz) ? hz : 0); if (c == VoiceOrders.VfoCtl(r.Def)) return "V F O " + (v == "1" ? "B" : "A"); string t = VoiceText.Value(r, c, v); bool md = c.Id == "md0" || c.Id == "md1";
            return string.IsNullOrEmpty(t) ? (md ? "mode" : VoiceText.Name(r.Def, c)) + ", valeur inconnue" : md ? "mode " + t : VoiceText.Join(VoiceText.Name(r.Def, c), t);
        }

        // ------------------------------------------------------------ envoi au poste, puis relecture
        static readonly List<Plan> past = new List<Plan>();      // de quoi annuler les dix derniers ordres
        static string Carry(Plan p)
        {
            int t0 = Environment.TickCount; while (p.R.Ft8Busy && Since(t0) < 10000) Thread.Sleep(50); string no = NotReady(p.R) ?? Locked(p); if (no != null) return no; Rig r = p.R; Plan old = new Plan(); old.R = r; Ctl f = VoiceText.FreqCtl(r), m = VoiceText.ModeCtl(r); string say = "";
            foreach (Step s in p.L) { string was = r.Get(s.C.Id); if (was != null) old.L.Add(new Step(s.C, was)); } if (p.Band != null && m != null && r.Get(m.Id) != null) old.L.Add(new Step(m, r.Get(m.Id)));
            if (p.Band != null) say = GoBand(p, f); else foreach (Step s in p.L) say += (say.Length > 0 ? ", " : "") + Put(r, s);
            if (p.Undo != null) past.Remove(p.Undo); else if (old.L.Exists(delegate(Step s) { return !Rig.Same(s.C, s.V, r.Get(s.C.Id)); })) { past.Add(old); if (past.Count > 10) past.RemoveAt(0); } return VoiceOrders.Cap((p.Undo != null ? "annulé : " : "") + say) + ".";
        }
        // rend ce que le poste a vraiment pris. Un ordre qui ne change rien n'est pas envoyé : la valeur est seulement relue.
        static string Put(Rig r, Step s)
        {
            Ctl c = s.C; if (r.NoLsb(c, s.V)) return "pas de L S B tant que la touche F T 8 est enclenchée"; string was = r.Get(c.Id), got = was != null && Rig.Same(c, was, s.V) ? r.ReadBack(c, null, Wait) : null;
            if (got == null || !Rig.Same(c, got, s.V))
            {
                AfMute.Forget(r, c.Id); got = r.SetRead(c, s.V, Wait); if (got == null) return "le poste n'a pas répondu";
                if (!Rig.Same(c, got, s.V) && Cw(c, s.V) && Cw(c, got)) got = r.SetRead(c, s.V, Wait) ?? got;      // FT-2000 : le même ordre fait passer d'un côté à l'autre (CW, CW-R)
                if (was != null && Rig.Same(c, got, was) && !Rig.Same(c, got, s.V) && !(c.Id == "md0" && r.G90Data)) return "le poste est resté sur " + Named(r, c, got);
            }
            string t = Named(r, c, c.Id == "md0" && r.G90Data ? s.V : r.Get(c.Id)); if (c != VoiceOrders.VfoCtl(r.Def)) return t; Ctl f = VoiceText.FreqCtl(r); r.ReadBack(f, null, Wait); return t + ", " + VoiceText.Freq(r.GetL(f.Id));
        }
        static bool Cw(Ctl c, string v) { foreach (Item it in c.AllItems) if (it.Match(v)) return (it.Label ?? "").IndexOf("CW", StringComparison.OrdinalIgnoreCase) >= 0; return false; }
        // touche de bande du poste : il retrouve sa dernière fréquence et son dernier mode de cette bande ; sans touche, ou si elle est sans effet, une fréquence de la bande
        static string GoBand(Plan p, Ctl f)
        {
            Rig r = p.R; Func<bool> there = delegate { return VoiceText.Band(r.GetL(f.Id)) == p.Band; };
            if (!there())
            {
                int t0 = Environment.TickCount; bool m5 = p.Band == "60 mètres" && r.Def.Find("p5357") != null; if (m5) r.Go5357(); else if (p.Key != null) r.Set(p.BandCtl, p.Key.Code); else t0 -= 3000;
                while (Since(t0) < 3000) { r.ReadBack(f, null, 1000); if (there()) break; } if (!there() && r.SetRead(f, p.L[0].V, Wait) == null) return "le poste n'a pas répondu"; if (!there()) return "le poste est resté sur " + VoiceText.Freq(r.GetL(f.Id));
            }
            Ctl m = VoiceText.ModeCtl(r); if (m != null) r.ReadBack(m, null, 1500); return p.Band + ", " + VoiceText.Freq(r.GetL(f.Id)) + (m != null && r.Get(m.Id) != null ? ", " + VoiceText.Value(r, m) : "");
        }
        // « annule » : ce que le poste avait avant le dernier ordre
        static Plan Back(Rig r, out string no)
        {
            no = "Rien à annuler."; past.RemoveAll(delegate(Plan x) { return x.R != r || x.L.Exists(delegate(Step s) { return !r.Def.C.Contains(s.C); }); }); if (past.Count == 0) return null; Plan old = past[past.Count - 1], p = new Plan(); p.R = r; p.Undo = old; foreach (Step s in old.L) Add(p, s.C, s.V); return p;
        }

        // ------------------------------------------------------------ essais automatiques : phrases données comme si elles avaient été entendues
        public static void TestStart(Control w, Func<Rig> act, Action<string> notice) { win = null; Start(w, act, notice); question = null; past.Clear(); trial = null; only = new Mutex(); IntPtr h = w.Handle; Desk.Fore = delegate { return h; }; Desk.Down = delegate { return false; }; }
        public static void TestFace(INavFace f) { face = f; }
        public static void TestHear(string text, double score) { FormFace w = Ahead; orders = new VoiceOrders(active(), Lang, Places, w != null ? VoiceNav.Places(w) : null); orders.Ahead = w; Understand(new string[] { "dit", "0", "0", "0", "0", score.ToString("0.000", CultureInfo.InvariantCulture) + " " + text }); }
        public static bool TestBusy { get { lock (jobs) return working; } }
        public static EarLink TestEar { get { return ear; } } public static void TestTrouble(string s) { trouble = s; }
    }
}
