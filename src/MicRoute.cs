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

    // Micro du PC vers le poste : le micro choisi est envoyé pendant l'émission sur la carte son reliée au poste (WASAPI partagé,
    // rien n'est rejoué sur le PC). Réglage dans Paramètres > Cartes son, ou au clic droit sur PTT ; mémorisé dans settings.ini (micro.*).
    static class MicRoute
    {
        static RigMonitor mon;
        public static string MicId { get { return Cfg.Get("micro.id", ""); } }
        public static string MicName { get { return Cfg.Get("micro.nom", ""); } }
        // la carte son d'émission est propre à chaque poste (micro.carte.<poste>) ; à défaut, l'ancien réglage commun
        public static string Key = "";                 // poste actif
        public static Func<bool> TxActive;             // vrai quand le poste actif émet (PTT, ou VOX du poste actif)
        static System.Windows.Forms.Timer gate; static int since;      // since : début de l'émission
        public static bool Ring;                       // micro et carte son du poste aux deux bouts du même câble virtuel : rien n'est ouvert, le son tournerait en rond
        public static string CardFor(string key) { return Cfg.Get("micro.carte." + key, Cfg.Get("micro.carte", "")); }
        public static string CardNameFor(string key) { return Cfg.Get("micro.cartenom." + key, Cfg.Get("micro.cartenom", "")); }
        public static string CardId { get { return CardFor(Key); } }
        public static string CardName { get { return CardNameFor(Key); } }
        public static bool On { get { return Cfg.GetBool("micro.on", false); } }
        public static string Fault { get { RigMonitor m = mon; return m == null ? "" : m.Fault; } }      // "" = la carte son marche
        public static bool Sending { get { RigMonitor m = mon; return m != null && !m.Muted; } }
        public static void AddItems(ContextMenuStrip m)
        {
            m.Items.Add(new ToolStripSeparator());
            NetSound net = NetSound.Of(Key); bool now = SoundCards.Talks(Key); string mic = MicId.Length > 0 ? MicName : "micro à choisir", card = net != null ? "réseau" : CardId.Length > 0 ? CardName : "carte son à choisir";      // liaison par le réseau : la carte son du poste ne sert pas, elle n'est pas proposée
            ToolStripMenuItem on = new ToolStripMenuItem("Micro du PC vers le poste : " + (now ? "activé" : "désactivé") + " (« " + mic + " » → « " + card + " »)"); on.Checked = now;
            on.Click += delegate { if (net != null) net.TxOn = !net.TxOn; else Set(!On); };
            m.Items.Add(on); m.Items.Add(SoundCards.Menu("Micro du PC", true, "micro.id", "micro.nom", MicId, null));
            if (net == null) m.Items.Add(SoundCards.Menu("Carte son d'émission de CE poste (" + Key + ") — sortie du PC reliée au poste", false, "micro.carte." + Key, "micro.cartenom." + Key, CardId, null));
            SoundCards.AddPage(m); m.Items.Add(new ToolStripSeparator());
            ToolStripMenuItem eq = new ToolStripMenuItem("Égaliseur 10 bandes + compresseur / limiteur (émission)…"); eq.Checked = FxCfg.Active(true);
            eq.Click += delegate { AudioFxForm.Open(Application.OpenForms.Count > 0 ? Application.OpenForms[0] : null, true); }; m.Items.Add(eq);
            ToolStripMenuItem eqr = new ToolStripMenuItem("Égaliseur 10 bandes (réception)…"); eqr.Checked = FxCfg.Active(false);
            eqr.Click += delegate { AudioFxForm.Open(Application.OpenForms.Count > 0 ? Application.OpenForms[0] : null, false); }; m.Items.Add(eqr);
        }

        public static void Set(bool on)
        {
            if (on && (MicId.Length == 0 || CardId.Length == 0)) { MessageBox.Show("Choisissez d'abord le micro et la carte son d'émission du poste (Paramètres > Cartes son).", "Micro vers le poste"); return; }
            Put(on);
        }
        public static void Put(bool on) { Cfg.SetBool("micro.on", on); Cfg.Save(); CatLog.Event("micro", on ? "activé" : "désactivé"); Update(); }

        // démarre, arrête ou rouvre l'aiguillage selon le réglage (aussi appelée au lancement)
        public static void Update()
        {
            bool want = On && MicId.Length > 0 && CardId.Length > 0 && !(Key == "ic7760" && IcomLanAudio.Auto && IcomLanAudio.OwnsTx), ring = want && SoundCards.SameCable(MicName, CardName);
            if (ring) { want = false; if (!Ring) CatLog.Event("micro", "pas ouvert : le micro « " + MicName + " » et la carte son du poste sont les deux bouts du même câble virtuel, le son tournerait en rond"); } Ring = ring;
            if (mon != null && (!want || mon.CaptureId != MicId || mon.OutputId != CardId)) Stop();
            if (want && mon == null)
            {
                RigMonitor r = new RigMonitor(MicId, CardId, true, true, "Micro vers le poste");   // muet au départ : le son ne part que pendant l'émission
                r.Problem += delegate(string msg) { if (msg != null) { CatLog.Event("micro", "carte son indisponible : " + msg); AlertLog.Add("", "Carte son indisponible (micro vers le poste) : " + msg); } };
                mon = r;
                if (gate == null) { gate = new System.Windows.Forms.Timer(); gate.Interval = 60; gate.Tick += delegate { RigMonitor m = mon; if (m == null) return; bool tx = true; try { if (TxActive != null) tx = TxActive(); } catch { }
                    if (!tx) since = 0; else { if (since == 0) since = Environment.TickCount | 1; RxAudio.TxState(Key, true); } m.Muted = !tx || (RxAudio.OneCable(Key) && unchecked(Environment.TickCount - since) < 250); }; }      // un seul câble pour les deux sens : ce qui restait de l'écoute ne part pas
                gate.Start();
            }
        }
        public static void Stop() { if (gate != null) gate.Stop(); if (mon == null) return; RigMonitor r = mon; mon = null; r.Stop(); CatLog.Event("micro", "arrêté"); }
    }
}
