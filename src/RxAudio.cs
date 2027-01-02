using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Réception du poste sur le PC : le son de l'entrée de la carte son du poste (carte USB du transceiver) est rejoué sur la sortie d'écoute du PC (Paramètres > Cartes son).
    // Réglage POSTE PAR POSTE au clic droit sur le bouton de volume (AF) : activer / désactiver, choisir la carte son du poste, et « couper le haut-parleur du poste »
    // (le volume AF du transceiver est mis à 0 par CAT, puis rétabli ; le son reste sur le PC). Clés settings.ini : rx.<poste>.on / .carte / .cartenom / .coupe / .afsave.
    static class RxAudio
    {
        static readonly Dictionary<string, RigMonitor> mons = new Dictionary<string, RigMonitor>();
        static DateTime lastSet = DateTime.MinValue;
        static string K(string key, string s) { return "rx." + key + "." + s; }
        public static bool On(string key) { return Cfg.GetBool(K(key, "on"), false); }
        public static string CardId(string key) { return Cfg.Get(K(key, "carte"), ""); }
        public static string CardName(string key) { return Cfg.Get(K(key, "cartenom"), ""); }
        public static bool Mute(string key) { return Cfg.GetBool(K(key, "coupe"), false); }

        // Mode « volume sur le PC » : haut-parleur du poste coupé + écoute active -> le bouton AF règle le volume de l'écoute sur le PC (le poste reste à 0).
        public static bool Active(Rig rig) { if (rig == null || rig.Def == null) return false; string k = rig.Def.Key; return On(k) && (Mute(k) || PcOnly(k)) && CardId(k).Length > 0 && rig.Def.Find("af") != null; }
        // poste sans réglage de volume par CAT (Rocket) : le bouton AF règle toujours le volume de l'écoute sur le PC, rien n'est envoyé au poste
        public static bool PcOnly(string key) { return Radios.Fam(key) == "rocket"; }
        // volume du poste mémorisé pendant que son haut-parleur est coupé ; tant qu'il ne l'est pas (juste après la connexion), le volume lu sur le poste est encore le vrai
        public static bool Held(string key) { return Cfg.Get(K(key, "afsave"), "").Length > 0; }
        static DateTime dirtyAt = DateTime.MinValue; static bool dirty;
        static float GainOf(string key, Ctl af)
        {
            int v; if (af == null || !int.TryParse(Cfg.Get(K(key, "vol"), ""), out v)) return 1f; int span = Math.Max(1, af.Max - af.Min);
            return Math.Max(0f, Math.Min(1f, (v - af.Min) / (float)span));
        }
        static void ApplyGain(string key, Ctl af) { RigMonitor m; lock (mons) { if (mons.TryGetValue(key, out m) && m != null) m.Gain = Active4(key) ? GainOf(key, af) : 1f; } }
        // ampli BF : 0 à +100 dB par pas de 5 (rx.<poste>.amp)
        public static int AmpDb(string key) { int v; if (!int.TryParse(Cfg.Get(K(key, "amp"), "0"), out v)) v = 0; return Math.Max(0, Math.Min(100, v / 5 * 5)); }
        public static float AmpOf(string key) { return (float)Math.Pow(10, AmpDb(key) / 20.0); }
        public static RigMonitor Of(string key) { RigMonitor m; lock (mons) return mons.TryGetValue(key, out m) ? m : null; }
        static bool Active4(string key) { return On(key) && (Mute(key) || PcOnly(key)) && CardId(key).Length > 0; }
        // Appelée par Rig.Set pour le bouton AF : en mode « volume sur le PC », la valeur règle le volume de l'écoute et n'est PAS envoyée au poste.
        // IC-7760 par le LAN : bouton AF = volume du son LAN sur le PC (réglage iclan.afpc), le poste n'est pas touché
        public static bool LanPc(Rig rig) { return rig != null && rig.Def != null && rig.Def.Key == "ic7760" && IcomLanAudio.OwnsRx && IcomLanAudio.AfPc; }
        static float LanGain(Ctl af, string v) { int n; if (af == null || !int.TryParse(v, out n)) return 1f; return Math.Max(0f, Math.Min(1f, (n - af.Min) / (float)Math.Max(1, af.Max - af.Min))); }
        // face propre de l'IC-7760 (liaison directe) : même réglage, valeur 0..255
        public static bool LanPcOn { get { return IcomLanAudio.OwnsRx && IcomLanAudio.AfPc; } }
        public static void LanSet(int v) { v = Math.Max(0, Math.Min(255, v)); Cfg.Set("iclan.vol", v.ToString()); dirty = true; dirtyAt = DateTime.Now; IcomLanAudio.SetVolume(v / 255f); }
        public static int LanGet() { int n; return int.TryParse(Cfg.Get("iclan.vol", "255"), out n) ? Math.Max(0, Math.Min(255, n)) : 255; }
        public static bool Local(Rig rig, Ctl c, string v)
        {
            if (c != null && c.Id == "af" && LanPc(rig)) { Cfg.Set("iclan.vol", v); dirty = true; dirtyAt = DateTime.Now; IcomLanAudio.SetVolume(LanGain(c, v)); return true; }
            if (c == null || c.Id != "af" || !(Active(rig) || (rig != null && rig.Def != null && PcOnly(rig.Def.Key)))) return false;
            string key = rig.Def.Key; Cfg.Set(K(key, "vol"), v); dirty = true; dirtyAt = DateTime.Now; ApplyGain(key, c); return true;
        }
        public static bool TxCut(string key) { return Cfg.GetBool(K(key, "txmute"), false); }
        // appelée à chaque tick pour chaque poste : coupe l'écoute sur le PC pendant l'émission si la case est cochée, ou si le poste s'entendait lui-même par son micro
        public static void TxState(string key, bool tx) { RigMonitor m = Of(key); if (m == null) return; bool w = tx && (TxCut(key) || OneCable(key)); if (m.TxMute != w) m.TxMute = w; }
        // l'écoute et le micro du poste actif passent par le même câble virtuel
        public static bool OneCable(string key) { RigMonitor m = key == MicRoute.Key && MicRoute.On ? Of(key) : null; return m != null && SoundCards.SameCable(MicRoute.MicName, m.OutputName ?? SoundCards.OutName); }
        // carte son du poste et sortie d'écoute aux deux bouts du même câble virtuel : l'écoute n'est pas ouverte, le son tournerait en rond
        static readonly HashSet<string> rings = new HashSet<string>(); public static bool Ring(string key) { lock (mons) return rings.Contains(key); }
        public static void AddItems(ContextMenuStrip m, Rig rig)
        {
            string key = rig.Def.Key; NetSound net = NetSound.Of(key); string card = net != null ? "réseau" : CardId(key).Length > 0 ? CardName(key) : "carte son à choisir";      // liaison par le réseau : la carte son du poste ne sert pas, elle n'est pas proposée
            if (key == "ic7760") { ToolStripMenuItem ap = new ToolStripMenuItem("Bouton AF = volume du son LAN sur le PC (le poste n'est pas touché)"); ap.Checked = IcomLanAudio.AfPc; ap.Click += delegate { Cfg.SetBool("iclan.afpc", !IcomLanAudio.AfPc); SoundCards.Changed(); }; m.Items.Add(ap); m.Items.Add(new ToolStripSeparator()); }
            ToolStripMenuItem hd = new ToolStripMenuItem("Réception du poste sur le PC (" + rig.Def.Name + ")"); hd.Enabled = false; m.Items.Add(hd); m.Items.Add(new ToolStripSeparator());
            ToolStripMenuItem on = new ToolStripMenuItem("Écouter la réception du poste sur le PC (« " + card + " » → « " + SoundCards.OutName + " »)"); on.Checked = SoundCards.Hears(key);
            on.Click += delegate { if (net != null) net.RxOn = !net.RxOn; else Set(key, !On(key)); }; m.Items.Add(on);
            if (net == null) m.Items.Add(SoundCards.Menu("Carte son du poste (entrée du PC reliée au poste)", true, K(key, "carte"), K(key, "cartenom"), CardId(key), null));
            m.Items.Add(SoundCards.Menu("Sortie du PC pour l'écoute", false, "ecoute.id", "ecoute.nom", SoundCards.OutId ?? "", "Sortie par défaut de Windows")); SoundCards.AddPage(m);
            ToolStripMenuItem mu = new ToolStripMenuItem("Couper le haut-parleur du poste (le son reste sur le PC)"); mu.Checked = Mute(key); mu.Enabled = rig.Def.Find("af") != null && !PcOnly(key);
            mu.ToolTipText = "Met le volume AF du transceiver à 0 tant que l'écoute sur le PC est active ; le volume d'origine est rétabli à la désactivation.";
            mu.Click += delegate { Cfg.SetBool(K(key, "coupe"), !Mute(key)); Cfg.Save(); CatLog.Event(key, Mute(key) ? "réception : haut-parleur du poste coupé" : "réception : haut-parleur du poste rétabli"); Tick(rig); }; if (net == null) m.Items.Add(mu);
            ToolStripMenuItem txm = new ToolStripMenuItem("Couper l'écoute sur le PC pendant l'émission"); txm.Checked = TxCut(key);
            txm.Click += delegate { Cfg.SetBool(K(key, "txmute"), !TxCut(key)); Cfg.Save(); CatLog.Event(key, TxCut(key) ? "réception : écoute coupée pendant l'émission" : "réception : écoute maintenue pendant l'émission"); }; m.Items.Add(txm);
            ToolStripMenuItem amp = new ToolStripMenuItem("Ampli BF de l'écoute sur le PC : " + (AmpDb(key) == 0 ? "0 dB" : "+" + AmpDb(key) + " dB"));
            for (int d = 0; d <= 100; d += 5)
            {
                int db = d; ToolStripMenuItem it = new ToolStripMenuItem(db == 0 ? "0 dB (aucun gain)" : "+" + db + " dB"); it.Checked = AmpDb(key) == db;
                it.Click += delegate { Cfg.Set(K(key, "amp"), db.ToString()); CatLog.Event(key, "réception : ampli BF " + db + " dB"); SoundCards.Changed(); };
                amp.DropDownItems.Add(it);
            }
            m.Items.Add(amp);
            m.Items.Add(new ToolStripSeparator());
            ToolStripMenuItem eqr = new ToolStripMenuItem("Égaliseur 10 bandes (réception)…"); eqr.Checked = FxCfg.Active(false);
            eqr.Click += delegate { AudioFxForm.Open(Application.OpenForms.Count > 0 ? Application.OpenForms[0] : null, false); }; m.Items.Add(eqr);
        }

        public static void Set(string key, bool on)
        {
            if (on && CardId(key).Length == 0) { MessageBox.Show("Choisissez d'abord la carte son du poste (Paramètres > Cartes son).", "Réception du poste"); return; }
            Put(key, on);
        }
        public static void Put(string key, bool on) { Cfg.SetBool(K(key, "on"), on); Cfg.Save(); CatLog.Event(key, on ? "réception sur le PC activée" : "réception sur le PC désactivée"); Update(key); }

        // démarre, arrête ou rouvre l'écoute d'un poste selon son réglage
        public static void Update(string key)
        {
            lock (mons)
            {
                RigMonitor cur; mons.TryGetValue(key, out cur); bool want = On(key) && CardId(key).Length > 0 && !(key == "ic7760" && IcomLanAudio.Auto && IcomLanAudio.OwnsRx);
                if (want && SoundCards.IsCable(CardName(key)) && SoundCards.SameCable(CardName(key), SoundCards.OutReal())) { want = false; if (rings.Add(key)) CatLog.Event(key, "réception : pas ouverte, la carte son du poste (« " + CardName(key) + " ») et la sortie d'écoute sont les deux bouts du même câble virtuel, le son tournerait en rond"); } else rings.Remove(key);
                if (cur != null && (!want || cur.CaptureId != CardId(key) || cur.OutputId != SoundCards.OutId)) { mons.Remove(key); try { cur.Stop(); } catch { } cur = null; }
                if (cur != null) cur.Boost = AmpOf(key);
                if (want && cur == null)
                {
                    RigMonitor r = new RigMonitor(CardId(key), SoundCards.OutId, false, false, "Écoute du poste"); r.Boost = AmpOf(key); string k = key; { RadioDef rd = Radios.Peek().Find(x => x.Key == key); if (rd != null && Active4(key)) r.Gain = GainOf(key, rd.Find("af")); }
                    r.Problem += delegate(string msg) { if (msg != null) { CatLog.Event(k, "réception : carte son indisponible : " + msg); AlertLog.Add(k, "Carte son du poste indisponible (réception sur le PC) : " + msg); } };
                    mons[key] = r;
                }
            }
        }
        public static void StartAll() { foreach (RadioDef d in Radios.Peek()) if (On(d.Key)) { try { Update(d.Key); } catch { } } }

        // Volume AF du poste : mis à 0 si « couper le haut-parleur » + écoute active (le bouton AF règle alors le volume de l'écoute sur le PC) ;
        // l'ancien volume du poste est mémorisé (settings.ini) et rétabli ensuite.
        public static void Tick(Rig rig)
        {
            try
            {
                if (dirty && (DateTime.Now - dirtyAt).TotalSeconds > 2) { dirty = false; Cfg.Save(); }
                if (rig == null || rig.Def == null || !rig.Connected) return;
                string key = rig.Def.Key; Ctl af = rig.Def.Find("af"); if (af == null) return;
                if (PcOnly(key)) { if (Cfg.Get(K(key, "vol"), "").Length == 0) Cfg.Set(K(key, "vol"), af.Max.ToString()); string pv = Cfg.Get(K(key, "vol"), ""); if (rig.Get("af") != pv) rig.ShowLocal("af", pv); return; }      // Rocket : volume = écoute sur le PC seulement
                if (LanPc(rig)) { string lv = Cfg.Get("iclan.vol", ""); if (lv.Length == 0) { lv = af.Max.ToString(); Cfg.Set("iclan.vol", lv); } IcomLanAudio.SetVolume(LanGain(af, lv)); if (rig.Get("af") != lv) rig.ShowLocal("af", lv); return; }
                if (rig.Loading) return;      // rien ne part vers le poste avant la fin de sa lecture : le volume d'origine n'est ni relevé ni effacé
                bool want = Active(rig); string sk = K(key, "afsave"), saved = Cfg.Get(sk, ""), v = rig.Get("af");
                if (want)
                {
                    if (saved.Length == 0)
                    {   // entrée dans le mode : on retient le volume réel du poste (lu avant que le bouton ne passe en volume PC)
                        if (v == null) return;
                        Cfg.Set(sk, v); if (Cfg.Get(K(key, "vol"), "").Length == 0) Cfg.Set(K(key, "vol"), v); Cfg.Save(); ApplyGain(key, af);
                        rig.SetRadio(af, "0"); lastSet = DateTime.Now;
                    }
                    else if ((DateTime.Now - lastSet).TotalSeconds > 2) { lastSet = DateTime.Now; rig.SetRadio(af, "0"); }   // le poste reste à 0 (une commande toutes les 2 s au plus)
                    string pc = Cfg.Get(K(key, "vol"), ""); if (pc.Length > 0 && rig.Get("af") != pc) rig.ShowLocal("af", pc);   // le bouton montre le volume de l'écoute sur le PC
                }
                else if (saved.Length > 0) { rig.SetRadio(af, saved); rig.ShowLocal("af", saved); Cfg.Set(sk, ""); Cfg.Save(); ApplyGain(key, af); }
            }
            catch { }
        }

        // la liaison de ce poste va être fermée : son volume d'origine lui est rendu avant (l'ordre a le temps de partir)
        public static void Leave(Rig r)
        {
            try
            {
                if (r == null || r.Def == null || !r.Connected || r.Loading) return;
                string sk = K(r.Def.Key, "afsave"), saved = Cfg.Get(sk, ""); Ctl af = r.Def.Find("af");
                if (saved.Length > 0 && af != null) { r.SetRadio(af, saved); r.ShowLocal("af", saved); Cfg.Set(sk, ""); Cfg.Save(); }
            }
            catch { }
        }
        // bouton Contest : volume MAIN d'avant à rendre alors que le « volume sur le PC » a été mis ou enlevé entre-temps. Il va là où il a été lu ; faux = rien n'a changé, l'ordre habituel suffit
        public static bool GiveBack(Rig rig, string v, bool wasPc)
        {
            if (Active(rig) == wasPc) return false; string key = rig.Def.Key; if (wasPc) { Cfg.Set(K(key, "vol"), v); ApplyGain(key, rig.Def.Find("af")); } else if (Held(key)) Cfg.Set(K(key, "afsave"), v); Cfg.Save(); return true;
        }
        // arrêt du programme : le volume du poste est rétabli, les écoutes sont arrêtées
        public static void Shutdown(IEnumerable<Rig> rigs)
        {
            foreach (Rig r in rigs) Leave(r);
            lock (mons) { foreach (RigMonitor m in mons.Values) { try { m.Stop(); } catch { } } mons.Clear(); }
        }
    }
}
