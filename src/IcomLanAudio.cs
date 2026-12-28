using System;

namespace HamRadioLink
{
    // Son de la liaison réseau Icom (IC-7760) : 48 kHz, PCM 16 bits mono, dans les deux sens. Écoute, micro et cartes son : voir NetSound et SoundCards.
    // Réglages : iclan.audio (écoute, oui par défaut), iclan.txaudio (micro, oui par défaut), iclan.txgain (niveau du micro en %, 50), iclan.afpc et iclan.vol (bouton AF = volume du PC).
    // Réception confirmée sur un vrai poste ; micro pas encore.
    public sealed class IcomLanAudio
    {
        public static Func<bool> IsTx;                   // vrai quand le poste émet (fourni par la fenêtre IC-7760)
        public static Func<string> RigInput;             // d'où le poste prend sa modulation (fourni par la fenêtre IC-7760)
        static IcomLanAudio cur; static NetSound Snd { get { return NetSound.Of("ic7760"); } }
        readonly IcomLanLink lan; NetSound snd;
        public IcomLanAudio(IcomLanLink lan) { this.lan = lan; lan.TxWait = Math.Max(100, SoundCards.Ahead); }

        public static bool AfPc { get { return Cfg.GetBool("iclan.afpc", false); } }
        public static bool Auto { get { return Cfg.GetBool("iclan.auto", true); } }
        // le son passe par le réseau : l'écoute et le micro par la carte son USB du poste sont alors suspendus (détection automatique)
        public static bool OwnsRx { get { NetSound n = Snd; return n != null && n.Hears; } }
        public static bool OwnsTx { get { NetSound n = Snd; return n != null && n.Talks; } }
        public static void Handover() { try { RxAudio.Update("ic7760"); } catch { } try { MicRoute.Update(); } catch { } }
        public static void SetVolume(float g) { NetSound n = Snd; if (n != null) n.SetVolume(g); }      // volume du son du réseau sur le PC : 0 à 1

        public void Start()
        {
            cur = this; if (!lan.AudioReady) { CatLog.Event("ic7760", "LAN Icom : le poste n'a pas ouvert son flux audio, pas de son par le réseau"); return; }
            snd = new NetSound("ic7760", "LAN Icom", "iclan", 48000, 960, delegate(short[] s) { lan.SendAudio(s, 0, 682); lan.SendAudio(s, 682, 278); });      // 20 ms en deux paquets, comme le poste
            snd.Default = true; snd.IsTx = delegate { return IsTx != null && IsTx(); }; snd.Volume = delegate { return AfPc ? RxAudio.LanGet() / 255f : 1f; }; snd.Gap = delegate { return lan.AudioGap.Max; };
            snd.Input = delegate { return RigInput == null ? "" : RigInput(); }; snd.Apply(); lan.AudioRx += snd.Heard; Handover();
        }
        public void Stop() { if (cur == this) cur = null; if (snd == null) return; lan.AudioRx -= snd.Heard; snd.Stop(); snd = null; Handover(); }

        public static bool NoSound { get { IcomLanAudio c = cur; return c != null && c.snd == null; } }      // liaison ouverte, mais le poste n'a pas ouvert son flux audio
        public static string Report()
        {
            IcomLanAudio c = cur; if (c == null) return "(pas de liaison par le LAN Icom)"; NetSound n = c.snd; IcomLanLink l = c.lan; if (n == null) return "liaison par le LAN Icom, mais le poste n'a pas ouvert son flux audio";
            return n.Report() + "\r\npaquets du poste : " + l.AudioPacketsRx + ", perdus " + l.AudioLost + ", redemandés et revenus à temps " + l.AudioFound + ", octet de poids " + (l.Bytes.Little ? "faible" : "fort") + " en premier" + (l.AudioDirect ? ", NUMÉROS INATTENDUS : joués comme ils arrivent" : "") + ", envoyés " + l.AudioPacketsTx + ", plus long silence " + l.AudioGap.Top + " ms";
        }
    }
}
