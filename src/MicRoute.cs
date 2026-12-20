using System;
using System.Windows.Forms;

namespace HamRadioLink
{
    // textes : français seulement dans HamRadioLink
    static class Lang
    {
        public static string T(string fr, string en) { return fr; }
        public static string F(string fr, string en, params object[] a) { return string.Format(fr, a); }
    }

    // Micro du PC vers le poste : le micro choisi est envoyé en continu sur la carte son reliée au poste (WASAPI partagé,
    // rien n'est rejoué sur le PC). Réglage au clic droit sur PTT ; mémorisé dans settings.ini (micro.*).
    static class MicRoute
    {
        static RigMonitor mon;
        public static string MicId { get { return Cfg.Get("micro.id", ""); } }
        public static string MicName { get { return Cfg.Get("micro.nom", ""); } }
        // la carte son d'émission est propre à chaque poste (micro.carte.<poste>) ; à défaut, l'ancien réglage commun
        public static string Key = "";                 // poste actif
        public static Func<bool> TxActive;             // vrai quand le poste actif émet (PTT, ou VOX du poste actif)
        static System.Windows.Forms.Timer gate;
        public static string CardFor(string key) { return Cfg.Get("micro.carte." + key, Cfg.Get("micro.carte", "")); }
        public static string CardNameFor(string key) { return Cfg.Get("micro.cartenom." + key, Cfg.Get("micro.cartenom", "")); }
        public static string CardId { get { return CardFor(Key); } }
        public static string CardName { get { return CardNameFor(Key); } }
        public static bool On { get { return Cfg.GetBool("micro.on", false); } }

        // configuration actuelle, en clair (Paramètres > Micro vers le poste et Bouton TUNE)
        public static string Summary() { return Summary(true); }
        public static string Summary(bool state)
        {
            string rk = Key ?? ""; string mic = MicId.Length > 0 ? MicName : "(non choisi)", card = CardId.Length > 0 ? CardName : "(non choisie)";
            return (state ? "Micro du PC vers le poste : " + (On ? "ACTIVÉ" : "désactivé (réglage par défaut)") + "\n" : "") + "Micro : " + mic + "\nCarte son d'émission du poste " + rk + " : " + card;
        }
        public static string CardSummary() { return "Carte son d'émission du poste " + (Key ?? "") + " : " + (CardId.Length > 0 ? CardName : "(non choisie)"); }
        // seulement la liste des cartes son de sortie (page Bouton TUNE) : rien d'autre
        public static void AddCardsOnly(ContextMenuStrip m)
        {
            string k0 = Key; int n = 0;
            try
            {
                foreach (AudioEndpoints.Endpoint e in AudioEndpoints.All())
                {
                    if (e.Capture) continue; string id = e.Id, name = e.FullName ?? e.Name ?? id; ToolStripMenuItem it = new ToolStripMenuItem(name); it.Checked = id == CardId; n++;
                    it.Click += delegate { Cfg.Set("micro.carte." + k0, id); Cfg.Set("micro.cartenom." + k0, name); Cfg.Save(); CatLog.Event("micro", "carte son du poste " + k0 + " « " + name + " »"); Update(); };
                    m.Items.Add(it);
                }
            }
            catch (Exception ex) { CatLog.Event("micro", "lecture des cartes son impossible : " + ex.Message); }
            if (n == 0) m.Items.Add(new ToolStripMenuItem("Aucune sortie son trouvée dans Windows") { Enabled = false });
        }
        public static void AddItems(ContextMenuStrip m)
        {
            m.Items.Add(new ToolStripSeparator());
            string mic = MicId.Length > 0 ? MicName : "micro à choisir", card = CardId.Length > 0 ? CardName : "carte son à choisir";
            ToolStripMenuItem on = new ToolStripMenuItem("Micro du PC vers le poste : " + (On ? "activé" : "désactivé") + " (« " + mic + " » → « " + card + " »)"); on.Checked = On;
            on.Click += delegate { Set(!On); };
            m.Items.Add(on);
            ToolStripMenuItem mics = new ToolStripMenuItem("Micro du PC"), cards = new ToolStripMenuItem("Carte son d'émission de CE poste (" + Key + ") — sortie du PC reliée au poste");
            try
            {
                foreach (AudioEndpoints.Endpoint e in AudioEndpoints.All())
                {
                    string id = e.Id, name = e.FullName ?? e.Name ?? id; ToolStripMenuItem it = new ToolStripMenuItem(name);
                    if (e.Capture)
                    {
                        it.Checked = id == MicId;
                        it.Click += delegate { Cfg.Set("micro.id", id); Cfg.Set("micro.nom", name); Cfg.Save(); CatLog.Event("micro", "micro « " + name + " »"); Update(); };
                        mics.DropDownItems.Add(it);
                    }
                    else
                    {
                        it.Checked = id == CardId;
                        string k0 = Key; it.Click += delegate { Cfg.Set("micro.carte." + k0, id); Cfg.Set("micro.cartenom." + k0, name); Cfg.Save(); CatLog.Event("micro", "carte son du poste " + k0 + " « " + name + " »"); Update(); };
                        cards.DropDownItems.Add(it);
                    }
                }
            }
            catch (Exception ex) { CatLog.Event("micro", "lecture des cartes son impossible : " + ex.Message); }
            if (mics.DropDownItems.Count == 0) mics.DropDownItems.Add(new ToolStripMenuItem("Aucune entrée son trouvée dans Windows") { Enabled = false });
            if (cards.DropDownItems.Count == 0) cards.DropDownItems.Add(new ToolStripMenuItem("Aucune sortie son trouvée dans Windows") { Enabled = false });
            m.Items.Add(mics); m.Items.Add(cards);
            m.Items.Add(new ToolStripSeparator());
            ToolStripMenuItem eq = new ToolStripMenuItem("Égaliseur 10 bandes + compresseur / limiteur (émission)…"); eq.Checked = FxCfg.Active(true);
            eq.Click += delegate { AudioFxForm.Open(Application.OpenForms.Count > 0 ? Application.OpenForms[0] : null, true); }; m.Items.Add(eq);
            ToolStripMenuItem eqr = new ToolStripMenuItem("Égaliseur 10 bandes (réception)…"); eqr.Checked = FxCfg.Active(false);
            eqr.Click += delegate { AudioFxForm.Open(Application.OpenForms.Count > 0 ? Application.OpenForms[0] : null, false); }; m.Items.Add(eqr);
        }

        public static void Set(bool on)
        {
            if (on && (MicId.Length == 0 || CardId.Length == 0)) { MessageBox.Show("Choisissez d'abord le micro et la carte son d'émission du poste (clic droit sur PTT).", "Micro vers le poste"); return; }
            Cfg.SetBool("micro.on", on); Cfg.Save(); CatLog.Event("micro", on ? "activé" : "désactivé"); Update();
        }

        // démarre, arrête ou rouvre l'aiguillage selon le réglage (aussi appelée au lancement)
        public static void Update()
        {
            bool want = On && MicId.Length > 0 && CardId.Length > 0 && !(Key == "ic7760" && IcomLanAudio.Auto && IcomLanAudio.OwnsTx);
            if (mon != null && (!want || mon.CaptureId != MicId || mon.OutputId != CardId)) Stop();
            if (want && mon == null)
            {
                RigMonitor r = new RigMonitor(MicId, CardId, true, true, "Micro vers le poste");   // muet au départ : le son ne part que pendant l'émission
                r.Problem += delegate(string msg) { if (msg != null) { CatLog.Event("micro", "carte son indisponible : " + msg); AlertLog.Add("", "Carte son indisponible (micro vers le poste) : " + msg); } };
                mon = r;
                if (gate == null) { gate = new System.Windows.Forms.Timer(); gate.Interval = 60; gate.Tick += delegate { RigMonitor m = mon; if (m == null) return; bool tx = true; try { if (TxActive != null) tx = TxActive(); } catch { } m.Muted = !tx; }; }
                gate.Start();
            }
        }
        public static void Stop() { if (gate != null) gate.Stop(); if (mon == null) return; RigMonitor r = mon; mon = null; r.Stop(); CatLog.Event("micro", "arrêté"); }
    }
}
