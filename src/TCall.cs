using System;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Bouton T-CALL (FTX-1) : salve de 1750 Hz (ouverture de certains relais) jouée sur la carte son d'émission du poste (la même que « Micro vers le poste »).
    // Le poste n'a aucune commande CAT pour son T-CALL : la tonalité passe donc par la carte son, avec PTT par CAT ou VOX du poste (clic droit sur la touche).
    // Même principe que TuneMic (TUNE 1500 Hz), mais courte : de 0,5 à 3 s.
    static class TCall
    {
        public const int Freq = 1750;
        public static event Action Changed;
        static TuneTone tone; static Rig rig; static Ctl ptt; static bool owned; static DateTime until; static Timer tm;
        public static bool Vox { get { return Cfg.GetBool("tcall.vox", false); } }
        public static int Ms { get { return Math.Max(300, Math.Min(5000, Cfg.GetInt("tcall.ms", 1500))); } }
        public static int Level { get { return Math.Max(1, Math.Min(100, Cfg.GetInt("tcall.niveau", 15))); } }
        public static bool ActiveFor(Rig r) { return tone != null && rig == r; }
        static void Fire() { Action a = Changed; if (a != null) a(); }
        public static void SetVox(bool v) { Cfg.SetBool("tcall.vox", v); Cfg.Save(); Fire(); }
        public static void SetMs(int ms) { Cfg.SetInt("tcall.ms", ms); Cfg.Save(); }
        public static void SetLevel(int n) { Cfg.SetInt("tcall.niveau", n); Cfg.Save(); TuneTone t = tone; if (t != null) t.Level = Level / 100f; }

        public static void Toggle(Rig r)
        {
            if (tone != null) { bool same = rig == r; Stop("T-CALL arrêté"); if (same) return; }
            Start(r);
        }

        static void Start(Rig r)
        {
            if (r == null || r.Def == null) return;
            if (MicRoute.CardFor(r.Def.Key).Length == 0) { MessageBox.Show("T-CALL : choisissez d'abord la carte son d'émission du poste (Paramètres > Micro vers le poste, ou clic droit sur la touche PTT).", "T-CALL"); return; }
            Ctl p = r.Def.Find("ptt"); bool pttOk = p != null && p.K == Kind.Toggle;
            if (!Vox)
            {
                if (r.Link == null) { MessageBox.Show("T-CALL : connectez d'abord le poste (ou choisissez « VOX du poste » par un clic droit sur la touche).", "T-CALL"); return; }
                if (!pttOk) { MessageBox.Show("Ce poste n'a pas de touche PTT : choisissez « VOX du poste » par un clic droit sur la touche.", "T-CALL"); return; }
            }
            rig = r; ptt = pttOk ? p : null; owned = false;
            if (!Vox) { owned = !r.Tx; if (owned) { r.Set(ptt, ptt.OnSend); r.PttButtonStart(); } }
            tone = new TuneTone(MicRoute.CardFor(r.Def.Key), Freq, Level / 100f); tone.Start();
            until = DateTime.UtcNow.AddMilliseconds(Ms);
            if (tm == null) { tm = new Timer(); tm.Interval = 50; tm.Tick += delegate { Tick(); }; }
            tm.Start(); CatLog.Event("tcall", "T-CALL : " + Freq + " Hz pendant " + Ms + " ms, niveau " + Level + " %, " + (Vox ? "VOX du poste" : "PTT par CAT")); Fire();
        }

        static void Tick()
        {
            TuneTone t = tone; if (t == null) { tm.Stop(); return; }
            if (t.Error != null) { Stop("T-CALL : carte son d'émission indisponible (" + t.Error + ")"); return; }
            if (!Vox && rig.Link == null) { Stop("T-CALL arrêté (poste déconnecté)"); return; }
            if (DateTime.UtcNow >= until) Stop("T-CALL terminé");
        }

        public static void Leave(Rig r) { if (ActiveFor(r)) Stop("T-CALL arrêté (liaison fermée)"); }
        public static void Stop(string why)
        {
            TuneTone t = tone; if (t == null) return;
            tone = null; if (tm != null) tm.Stop();
            try { t.Stop(); } catch { }
            try { if (owned && ptt != null && rig != null && rig.Link != null) { rig.Set(ptt, ptt.OffSend); rig.PttButtonStop(); } } catch { }
            owned = false; if (why != null) CatLog.Event("tcall", why); Fire();
        }
    }
}
