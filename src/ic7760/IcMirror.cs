using System;
using System.Globalization;

namespace HamRadioLink
{
    // IC-7760 : sa liaison CI-V est tenue par sa propre fenêtre (HamRadioLink.IC7760.Rig). Le poste du moteur commun (cette classe) en devient le MIROIR :
    //   • IcSync : recopie l'état (fréquences, mode, émission, split, S-mètre, puissance…) à chaque passage de la boucle d'affichage ;
    //   • Set → IcSet : les ordres donnés au moteur commun (téléphone, serveur IP, protections ROS / puissance, ampli…) sont transmis à la liaison de l'IC-7760.
    // Tout ce qui lit ou commande « le poste » (télécommande, TCI, DDE, ampli, protections) voit ainsi l'IC-7760 comme les autres.
    public partial class Rig
    {
        public IC7760.Rig Ic;
        public bool Live { get { return Link != null || (Ic != null && Connected); } }      // liaison réelle, ou miroir d une IC-7760 connectée
        static string Dg(int v) { return Math.Max(0, Math.Min(9999, v)).ToString("0000", CultureInfo.InvariantCulture); }
        public void IcSync(IC7760.Rig r)
        {
            if (r == null) return; bool ch = false;
            Action<string, string> sv = delegate(string id, string v) { string o; if (!V.TryGetValue(id, out o) || o != v) { V[id] = v; ch = true; } };
            bool conn = r.Link != null && r.Connected;
            if (Connected != conn) { Connected = conn; ch = true; }
            string st = conn ? "Connecté — " + r.Link.Name : (r.Link != null ? "Connexion à " + r.Link.Name + "…" : "Déconnecté"); if (Status != st) { Status = st; ch = true; }
            int sel = r.Sel; IC7760.RxState a = r.Rx[sel], b = r.Rx[1 - sel];
            sv("fa", a.Freq.ToString(CultureInfo.InvariantCulture)); sv("fb", b.Freq.ToString(CultureInfo.InvariantCulture));
            sv("md0", a.Mode.ToString("X2")); sv("md1", b.Mode.ToString("X2"));
            sv("ptt", r.Ptt ? "01" : "00"); sv("split", r.Split ? "01" : "00");
            sv("sm", Dg(a.Get("15 02"))); sv("po", Dg(a.Get("15 11"))); sv("swr", Dg(a.Get("15 12"))); sv("alc", Dg(a.Get("15 13")));
            sv("pwr", Dg(a.Get("14 0A"))); if (!RxAudio.LanPcOn) sv("af", Dg(a.Get("14 01")));
            if (ch) Version++;
        }
        // ordre du moteur commun -> liaison de l'IC-7760 ; ce qui n'est pas listé est ignoré (la face propre de l'IC-7760 le gère)
        void IcSet(Ctl c, string v)
        {
            IC7760.Rig r = Ic; if (c == null || r == null || v == null) return;
            bool on = c.IsOn(v); long n;
            if (c.Id == "ptt") { if (on && !r.Connected) return; r.SetPtt(on); V["ptt"] = on ? "01" : "00"; Version++; return; }
            if (!r.Connected) return;
            switch (c.Id)
            {
                case "fa": if (long.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) r.SetFreq(r.Sel, n); break;
                case "fb": if (long.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) r.SetFreq(1 - r.Sel, n); break;
                case "md0": try { int m = Convert.ToInt32(v, 16); IC7760.RxState s = r.Rx[r.Sel]; r.SetMode(r.Sel, m, s.Data, s.Filter == 0 ? 1 : s.Filter); } catch { } break;
                case "split": r.SetSplit(on); break;
                case "pwr": if (long.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) r.Write(0, "14 0A", (int)Math.Max(0, Math.Min(255, n))); break;
                case "af": if (RxAudio.LanPcOn) { if (long.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) RxAudio.LanSet((int)n); break; } if (long.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) r.Write(0, "14 01", (int)Math.Max(0, Math.Min(255, n))); break;
            }
        }
    }
}
