using System;
using System.Drawing;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Bouton TUNE : tonalité de 1500 Hz envoyée sur la carte son d'émission du poste (Paramètres > Cartes son), ou par le réseau si le son du poste y passe,
    // PTT par CAT (ou VOX du poste), pendant 5 s à 1 min. Réglages dans Paramètres ⚙ > TUNE ; couleurs repos / émission aussi.
    static class TuneMic
    {
        public static event Action Changed;
        static TuneTone tone; static Rig rig; static Ctl ptt; static bool owned; static DateTime until; static Timer tm;
        public static int Level { get { return Math.Max(1, Math.Min(100, Cfg.GetInt("tune.niveau", 15))); } }
        public static int Seconds { get { return Math.Max(5, Math.Min(60, Cfg.GetInt("tune.duree", 10))); } }
        static bool? forceVox; static bool safe; static Ctl pwr; static string pwrOrig; static Ctl gnd;
        // EXT-GND PA (FT-2000 menu 146) : sortie PTT vers l ampli coupée pendant le TUNE, remise ensuite
        static void GndOff(Rig r) { gnd = null; try { Ctl g = r.Def.Find("extgnd"); string o = g != null && r.Link != null ? r.Get(g.Id) : null; if (g != null && o == g.OnSend) { gnd = g; r.SetNow(g, g.OffSend); pending = true; CatLog.Event("tune", "TUNE : EXT-GND PA coupé"); } } catch { gnd = null; } }
        static void GndBack() { try { if (gnd != null && rig != null && rig.Link != null) { rig.SetNow(gnd, gnd.OnSend); CatLog.Event("tune", "TUNE : EXT-GND PA rétabli"); } } catch { } gnd = null; }
        public static bool Vox { get { return forceVox.HasValue ? forceVox.Value : Cfg.GetBool("tune.vox", true); } }
        static bool vox; public static bool ByVox(string key) { return Vox && TuneTone.Net(key) == null; }      // par le réseau, le son part seulement pendant l'émission : c'est toujours le PTT par CAT
        // Test de la puissance de sécurité (Paramètres > Alerte ROS) : TUNE 1500 Hz avec la puissance réduite au % réglé, en PTT ou en VOX ; la puissance d'origine est remise à la fin
        public static void StartSafe(Rig r, bool vox) { if (tone != null) { Stop("TUNE arrêté"); return; } safe = true; forceVox = vox; Start(r); if (tone == null) { safe = false; forceVox = null; } }
        // 0 = couleur par défaut (comme la touche PTT : vert au repos, rouge en émission)
        public static Color ColOff { get { int v = Cfg.GetInt("tune.coff", 0); return v != 0 ? Color.FromArgb(v) : Color.FromArgb(T.Green.R * 40 / 100, T.Green.G * 60 / 100, T.Green.B * 45 / 100); } }
        public static Color ColOn { get { int v = Cfg.GetInt("tune.con", 0); return v != 0 ? Color.FromArgb(v) : Color.FromArgb(T.Red.R * 80 / 100, T.Red.G * 55 / 100, T.Red.B * 55 / 100); } }
        // niveau de la tonalité modifié dans Paramètres pendant un TUNE ou un test : appliqué tout de suite
        public static void ApplyLevel() { TuneTone t = tone; if (t != null) t.Level = Level / 100f; }
        // bouton « Test » de Paramètres > TUNE : même fonction que TUNE, mais l'émission dure 1 minute au plus ; un second clic l'arrête
        static bool testing; public const int TestSeconds = 60;
        public static bool TestingFor(Rig r) { return tone != null && rig == r && testing; }
        public static void StartTest(Rig r) { if (tone != null || pending) { bool mine = tone != null && rig == r && testing; Stop("TUNE arrêté"); if (pending) CancelPending(); if (mine) return; if (tone != null) return; } testing = true; Start(r); if (tone == null && !pending) testing = false; }
        public static bool ActiveFor(Rig r) { return tone != null && rig == r; }
        public static bool SafeActiveFor(Rig r) { return tone != null && rig == r && pwr != null && safe; }
        // le % de sécurité vient de changer pendant le test : appliqué tout de suite au poste
        public static void Reapply() { int ov; try { if (tone != null && safe && pwr != null && rig != null && rig.Live && int.TryParse(pwrOrig, out ov)) rig.Set(pwr, RosGuard.Reduced(pwr, ov).ToString()); } catch { } }
        public static int Left { get { return Math.Max(0, (int)Math.Ceiling((until - DateTime.UtcNow).TotalSeconds)); } }
        public static void Refresh() { Fire(); }
        static void Fire() { Action a = Changed; if (a != null) a(); }

        public static void Toggle(Rig r)
        {
            if (pending) { CancelPending(); return; }
            if (tone != null) { bool same = rig == r; Stop("TUNE arrêté"); if (same) return; }
            Start(r);
        }

        static void Start(Rig r)
        {
            if (r == null || r.Def == null) return;
            if (TuneTone.Net(r.Def.Key) == null && MicRoute.CardFor(r.Def.Key).Length == 0) { MessageBox.Show("TUNE : choisissez d'abord la carte son d'émission du poste (Paramètres > Cartes son).", "TUNE"); return; }
            Ctl p = r.Def.Find("ptt"); bool pttOk = p != null && p.K == Kind.Toggle; vox = ByVox(r.Def.Key);
            if (!vox)
            {
                if (!r.Live) { MessageBox.Show("TUNE : connectez d'abord le poste (ou choisissez « VOX du poste » dans Paramètres > TUNE).", "TUNE"); return; }
                if (!pttOk) { MessageBox.Show("Ce poste n'a pas de touche PTT : choisissez « VOX du poste » dans Paramètres > TUNE.", "TUNE"); return; }
            }
            rig = r; ptt = pttOk ? p : null; owned = false; pwr = null; restoring++;
            if (safe)
            {
                Ctl pc = RosGuard.PowerCtl(r); string o = pc != null && r.Live ? r.Get(pc.Id) : null; int ov;
                if (pc == null || o == null || !int.TryParse(o, out ov)) { MessageBox.Show("Test impossible : la puissance du poste n'est pas lue (poste connecté ? réglage de puissance présent ?).", "TUNE"); return; }
                o = Stuck(r, o, RosGuard.Reduced(pc, SvInt(r))); pwr = pc; pwrOrig = o; Remember(r, o); r.Set(pc, RosGuard.Reduced(pc, int.Parse(o)).ToString()); CatLog.Event("tune", "Test sécurité : puissance " + o + " -> " + RosGuard.Reduced(pc, ov));
            }
            else if (Cfg.GetBool("tune.pwron", false))
            {
                Ctl pc = RosGuard.PowerCtl(r); string o = pc != null && r.Live ? r.Get(pc.Id) : null; int ov;
                if (pc != null && o != null && int.TryParse(o, out ov)) { int w = Math.Max(pc.Min, Math.Min(pc.Max, Cfg.GetInt("tune.pwr", 10))); o = Stuck(r, o, w); pwr = pc; pwrOrig = o; Remember(r, o); r.SetNow(pc, w.ToString()); CatLog.Event("tune", "TUNE : puissance " + o + " -> " + w + " (remise après)"); pending = true; }
            }
            GndOff(r);
            if (pending) { Timer d = new Timer(); d.Interval = 700; d.Tick += delegate { d.Stop(); d.Dispose(); if (pending && rig == r) { pending = false; Go(r); } }; d.Start(); Fire(); return; }
            Go(r);
        }
        static bool pending;
        // --- puissance d'origine : mémorisée dans settings.ini jusqu'à ce que le retour soit CONFIRMÉ par le poste (relecture, 4 renvois au plus)
        static string SK(Rig r) { return "tune.pwrsave." + r.Def.Key; }
        static void Remember(Rig r, string o) { Cfg.Set(SK(r), o); Cfg.Save(); }
        static int SvInt(Rig r) { int v; return int.TryParse(Cfg.Get(SK(r), ""), out v) ? v : 0; }
        // la puissance lue est celle du TUNE alors qu'une valeur d'origine attend toujours son retour : le dernier retour n'a pas eu lieu, on reprend l'origine mémorisée
        static string Stuck(Rig r, string read, int tunePw)
        {
            string sv = Cfg.Get(SK(r), ""); int v; if (sv.Length == 0 || !int.TryParse(sv, out v)) return read;
            if (read == tunePw.ToString() && sv != read) { CatLog.Event("tune", "TUNE : le retour précédent de la puissance n'avait pas eu lieu, origine reprise : " + sv + " W"); return sv; }
            return read;
        }
        static volatile int restoring;      // change à chaque TUNE : une relecture en cours s'arrête alors
        internal static void RestorePower(Rig r, Ctl c, string orig)
        {
            if (c == null || r == null || !r.Live || orig == null) return; int id = ++restoring; r.SetNow(c, orig);
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                string cur = null;
                for (int n = 0; n < 5; n++)
                {
                    try { cur = r.ReadBack(c, orig, 2500); } catch { cur = null; }      // valeur redemandée au poste : la valeur affichée est celle que l'on vient d'envoyer, elle ne prouve rien
                    if (id != restoring) return;
                    if (cur != null && Rig.Same(c, cur, orig)) { Cfg.Set(SK(r), ""); Cfg.Save(); CatLog.Event("tune", "TUNE : puissance rétablie à " + orig + " (relue sur le poste)"); return; }
                    if (!r.Live) { CatLog.Event("tune", "TUNE : liaison fermée avant la relecture de la puissance (" + orig + " envoyé) - origine gardée pour le prochain TUNE"); return; }
                    try { r.SetNow(c, orig); } catch { }
                }
                CatLog.Event("tune", "TUNE : puissance NON rétablie (" + orig + " attendu, lu : " + (cur ?? "?") + ") - origine gardée pour le prochain TUNE"); try { AlertLog.Add(r.Def.Name, "Puissance non rétablie après le TUNE : remettez RF Power à " + orig + "."); } catch { }
            });
        }
        // la liaison de ce poste va être fermée : TUNE arrêté, puissance et EXT-GND remis avant (les ordres déjà donnés ont le temps de partir)
        public static void Leave(Rig r) { if (r == null || rig != r) return; if (pending) CancelPending(); Stop("TUNE arrêté (liaison fermée)"); }
        static void CancelPending() { pending = false; try { RestorePower(rig, pwr, pwrOrig); } catch { } pwr = null; GndBack(); Fire(); }
        static void Go(Rig r)
        {
            Ctl p = r.Def.Find("ptt"); bool pttOk = p != null && p.K == Kind.Toggle; ptt = pttOk ? p : null;
            if (!vox) { owned = !r.Tx; if (owned) { r.Set(ptt, ptt.OnSend); r.PttButtonStart(); } }
            tone = TuneTone.For(r.Def.Key, 1500, Level / 100f); tone.Start();
            until = DateTime.UtcNow.AddSeconds(testing ? TestSeconds : Seconds);
            if (tm == null) { tm = new Timer(); tm.Interval = 200; tm.Tick += delegate { Tick(); }; }
            tm.Start(); CatLog.Event("tune", (testing ? "TEST TUNE : émission " + TestSeconds : "TUNE : émission " + Seconds) + " s, niveau " + Level + " %, " + (vox ? "VOX du poste" : "PTT par CAT")); Fire();
        }

        static void Tick()
        {
            TuneTone t = tone; if (t == null) { tm.Stop(); return; }
            if (t.Error != null) { Stop("TUNE : tonalité impossible (" + t.Error + ")"); return; }
            if (!vox && !rig.Live) { Stop("TUNE arrêté (poste déconnecté)"); return; }
            if (DateTime.UtcNow >= until) { Stop("TUNE terminé"); return; }
            Fire();
        }

        public static void Stop(string why)
        {
            TuneTone t = tone; if (t == null) return;
            tone = null; if (tm != null) tm.Stop();
            try { t.Stop(); } catch { }
            try { if (owned && ptt != null && rig != null && rig.Live) { rig.Set(ptt, ptt.OffSend); rig.PttButtonStop(); } } catch { }
            try { RestorePower(rig, pwr, pwrOrig); } catch { }
            pwr = null; GndBack(); safe = false; testing = false; forceVox = null; owned = false; if (why != null) CatLog.Event("tune", why); Fire();
        }
    }
}
