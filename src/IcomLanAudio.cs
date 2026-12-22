using System;
using System.Collections.Generic;

namespace HamRadioLink
{
    // Son de la liaison réseau Icom (IC-7760) : réception du poste jouée sur la sortie par défaut, micro du PC (celui de « Micro vers le poste »)
    // envoyé au poste seulement pendant l'émission. Flux de 48 kHz, PCM 16 bits mono ; la réception est ramenée à 16 kHz pour l'écoute.
    // Réglages : iclan.audio (réception, oui par défaut), iclan.txaudio (émission, oui par défaut), iclan.txgain (% du micro, 50), iclan.le (octets inversés, non).
    // Non essayé sur un vrai poste.
    public sealed class IcomLanAudio
    {
        public const int Rate = 48000, Frame = 480;   // 10 ms
        public static Func<bool> IsTx;                // vrai quand le poste émet (fourni par la fenêtre IC-7760)
        readonly IcomLanLink lan; RigMonitor mon, mic; volatile bool run;
        readonly List<short> q = new List<short>(); double pos; float last; int dec; int acc;
        public string Status = "";
        public static IcomLanAudio Cur; public static volatile int RxPeak;   // dernier niveau reçu (0-100), pour la page Paramètres
        public static string OutId { get { return Cfg.Get("iclan.outid", ""); } }
        public static string MicIdUsed { get { string m = Cfg.Get("iclan.micid", ""); return m.Length > 0 ? m : MicRoute.MicId; } }
        public static bool AfPc { get { return Cfg.GetBool("iclan.afpc", false); } }
        // volume du son LAN sur le PC (bouton AF en mode « volume du PC ») : 0..1
        public static void SetVolume(float g) { IcomLanAudio c = Cur; RigMonitor m = c == null ? null : c.mon; if (m != null) m.Gain = Math.Max(0f, Math.Min(1f, g)); }

        public IcomLanAudio(IcomLanLink lan) { this.lan = lan; }

        public static string Report() { return Describe(true) + "  (réception=" + OwnsRx + ", émission=" + OwnsTx + ")"; }
        public static volatile bool OwnsRx, OwnsTx;   // le son passe par le LAN : l'écoute et le micro par la carte son USB du poste sont alors suspendus (détection automatique)
        public static bool Auto { get { return Cfg.GetBool("iclan.auto", true); } }
        // texte de la page Paramètres : liaison reconnue et chemin du son
        public static string Describe(bool icActive)
        {
            if (OwnsRx || OwnsTx) { IcomLanAudio c = Cur; string st = c == null || c.lan == null ? "" : "\n" + (OwnsRx ? "Réception : " + c.lan.AudioPacketsRx + " paquets, niveau " + RxPeak + " %" : "") + (OwnsTx ? (OwnsRx ? " ; " : "") + "micro : " + c.lan.AudioPacketsTx + " paquets envoyés" : "") + (c.Status.Length > 0 ? " (" + c.Status + ")" : "");
            return "Liaison actuelle : LAN Icom. Le son passe par le réseau" + (Auto ? " ; l'écoute et le micro par la carte son USB du poste sont suspendus." : ".") + st; }
            if (!icActive) return "Le poste actif n'est pas l'IC-7760.";
            return "Liaison actuelle : USB (CI-V) ou non connecté. Le son passe par la carte son du poste (écoute PC et micro vers le poste). Les réglages ci-dessus servent à la prochaine connexion LAN.";
        }
        public static void Refresh() { Handover(); }
        static void Handover() { try { RxAudio.Update("ic7760"); } catch { } try { MicRoute.Update(); } catch { } }
        public static bool RxWanted { get { return Cfg.GetBool("iclan.audio", true); } }
        public static bool TxWanted { get { return Cfg.GetBool("iclan.txaudio", true); } }

        public void Start()
        {
            run = true;
            if (!lan.AudioReady) { Status = "flux audio du poste non ouvert : le son reste sur la liaison USB"; return; }
            try
            {
                if (RxWanted) { mon = OutId.Length > 0 ? new RigMonitor(null, OutId, false, true, "LAN Icom : son du poste") : new RigMonitor("LAN Icom : son du poste"); lan.AudioRx += OnRx; Cur = this; }
                if (TxWanted)
                {
                    string micId = MicIdUsed;
                    if (micId.Length == 0) Status = "émission : micro non choisi (Paramètres > Réglages complémentaires IC7760, ou clic droit sur PTT)";
                    else { mic = new RigMonitor(micId, null, true, true, "LAN Icom : micro"); mic.Tap = OnMic; }
                }
            }
            catch (Exception ex) { Status = "son : " + ex.Message; }
            OwnsRx = mon != null; OwnsTx = mic != null; Handover();
        }
        public void Stop()
        {
            run = false; lan.AudioRx -= OnRx;
            try { if (mic != null) { mic.Tap = null; mic.Stop(); } } catch { } try { if (mon != null) mon.Stop(); } catch { }
            mic = mon = null; if (Cur == this) Cur = null; OwnsRx = OwnsTx = false; Handover();
        }
        // 48 kHz -> 16 kHz : moyenne de 3 échantillons
        public static short[] Down3(short[] s, ref int acc, ref int dec)
        {
            List<short> o = new List<short>(s.Length / 3 + 1);
            for (int i = 0; i < s.Length; i++) { acc += s[i]; if (++dec == 3) { o.Add((short)(acc / 3)); acc = 0; dec = 0; } }
            return o.ToArray();
        }
        void OnRx(short[] s)
        {
            RigMonitor m = mon; if (m == null || !run) return; int pk = 0; for (int i = 0; i < s.Length; i++) { int a = Math.Abs((int)s[i]); if (a > pk) pk = a; } RxPeak = pk * 100 / 32768;
            short[] o; lock (q) o = Down3(s, ref acc, ref dec); if (o.Length > 0) m.Feed(o);
        }
        // micro du PC -> 48 kHz -> paquets de 480 échantillons, seulement pendant l'émission
        void OnMic(float[] s, int n, int rate)
        {
            if (n < 2 || !run) return; double step = rate / (double)Rate; float gain = (float)(Cfg.GetInt("iclan.txgain", 50) / 100.0);
            bool on = IsTx != null && IsTx();
            while (pos < n - 1)
            {
                int i0 = (int)Math.Floor(pos); float a = i0 < 0 ? last : s[i0], b = s[i0 + 1]; float v = (a + (b - a) * (float)(pos - i0)) * gain;
                if (on) { if (v > 1f) v = 1f; if (v < -1f) v = -1f; q.Add((short)(v * 32767)); }
                pos += step;
            }
            pos -= n; last = s[n - 1];
            if (!on) { q.Clear(); return; }
            while (q.Count >= Frame) { short[] f = q.GetRange(0, Frame).ToArray(); q.RemoveRange(0, Frame); lan.SendAudio(f, 0, Frame); }
        }
    }
}
