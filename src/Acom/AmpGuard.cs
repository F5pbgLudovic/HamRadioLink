using System;
using System.Collections.Generic;
using System.IO;
using System.Media;
using System.Threading;

namespace HamRadioLink
{
    // Securite de puissance de l'ampli : la puissance directe mesuree par l'ampli est comparee a Pmax (Pmax FT8/FT4 si la touche FT8/FT4 est active).
    // Entre Pmax + marge 1 et Pmax + marge 2 : l'emetteur est baisse de 1 a la fois (alerte dans l'onglet /!\, sans son).
    // A Pmax + marge 2 : l'emetteur est ramene a la moitie de sa puissance et l'alarme sonore (tonalite 1 puis tonalite 2 en boucle) retentit au moins 15 s si elle est cochee.
    static class AmpGuard
    {
        // 0 = rien, 1 = baisse progressive, 2 = coupure a la moitie
        public static int Level(double fwd, int pmax, int soft, int hard) { double o = fwd - pmax; return o >= hard ? 2 : (o > soft ? 1 : 0); }
        // pas : 1 unite de reglage du poste (1 W quand le reglage est en watts ; l echelle des Icom n est pas proportionnelle aux watts)
        public static int StepUnits(string fmt, int min, int max, int pmaxW) { return 1; }
public static int Half(int cur, int min) { return Math.Max(min, cur / 2); }

        class St { public int fid, fT, fLast, tries, dir; public int over, lastAct, halfAt, orig = -1, cur = -1; public bool half, soft; public double peak; }
        static readonly Dictionary<Rig, St> st = new Dictionary<Rig, St>();
        static System.Windows.Forms.Timer tm; internal static Func<List<Rig>> rigs;
        static volatile int alarmUntil;           // instant (ms) de fin de l'alarme, 0 = arretee
        static Thread th;

        public static void Start(Func<List<Rig>> g) { rigs = g; if (tm != null) return; tm = new System.Windows.Forms.Timer(); Beat.Add(delegate { Tick(Environment.TickCount); }); }

        // bande de l'ampli (numero 1 a 10 : 160, 80, 40/60, 30, 20, 17, 15, 12, 10, 6) pour une frequence en Hz ; 0 = hors bandes
        static readonly int[][] bandKhz = { new[] { 1800, 2000, 1 }, new[] { 3500, 4000, 2 }, new[] { 5250, 5450, 3 }, new[] { 7000, 7300, 3 }, new[] { 10100, 10150, 4 }, new[] { 14000, 14350, 5 }, new[] { 18068, 18168, 6 }, new[] { 21000, 21450, 7 }, new[] { 24890, 24990, 8 }, new[] { 28000, 29700, 9 }, new[] { 50000, 54000, 10 } };
        public static int BandId(long hz) { long k = hz / 1000; foreach (int[] b in bandKhz) if (k >= b[0] && k < b[1] + 1) return b[2]; return 0; }
        // suit la bande du poste : commande de bande envoyee a l'ampli quand la frequence change de bande, jamais en emission (poste ou ampli), apres 0,8 s de stabilite, au plus une fois toutes les 3 s
        static void Follow(Rig r, AcomLink l, St s, int now)
        {
            if (!AcomCfg.FollowBand || !AcomCfg.Enabled || !r.Live || l == null || !l.Ready || r.Tx) { s.fid = 0; return; }
            AcomState a = l.State; if (a == null || a.Tx || a.Mode == 7) { s.fid = 0; return; }
            long hz = r.ActiveHz; int id = BandId(hz), k = (int)(hz / 1000); if (id == 0) { s.fid = 0; return; }
            AcomBand b = l.Band; if (b == null) return;
            if (k >= b.Low1 && k <= b.High1) { s.fid = 0; s.tries = 0; s.dir = 0; return; }      // la plage de l'ampli contient deja la frequence du poste
            if (s.fid != id) { s.fid = id; s.tries = 0; s.dir = 0; s.fT = now == 0 ? 1 : now; return; }
            if (unchecked(now - s.fT) < 800 || unchecked(now - s.fLast) < 1500 || s.tries >= 14) return;
            s.fLast = now;
            // 1er essai : numero d'apres la table a 12 bandes du 500S (160 80 60 40 30 20 17 15 12 10 6 4) ; ensuite correction pas a pas d'apres la plage renvoyee par l'ampli (numerotation propre a chaque modele)
            if (s.tries == 0) l.SetBand((byte)GuessNum(k)); else { int dr = k > b.High1 ? 1 : -1; if (s.dir != 0 && dr != s.dir) { s.tries = 99; CatLog.Event("ampli", "bande de l'ampli (" + r.Def.Name + ") : " + k + " kHz n'est dans aucune bande de cet ampli, correction arrêtée"); return; } s.dir = dr; if (dr > 0) l.BandUp(); else l.BandDown(); }
            s.tries++; CatLog.Event("ampli", "bande de l'ampli (" + r.Def.Name + ") : " + (s.tries == 1 ? "numéro " + GuessNum(k) : (k > b.High1 ? "bande suivante" : "bande précédente")) + " envoyé(e) pour " + k + " kHz (l'ampli était sur " + b.Low1 + "-" + b.High1 + " kHz)");
        }
        static readonly int[] numKhz = { 1800, 3500, 5250, 7000, 10100, 14000, 18068, 21000, 24890, 28000, 50000, 70000 };
        static int GuessNum(int k) { int n = 1; for (int i = 0; i < numKhz.Length; i++) if (k >= numKhz[i]) n = i + 1; return n; }
        // Un ampli par poste : chaque poste en emission est compare a SON ampli (reglages et liaison propres a ce poste).
        public static void Tick(int now)
        {
            if (rigs == null) return;
            foreach (Rig r in rigs())
            {
                if (r == null || r.Def == null) continue; Rig rr = r; int nw = now;
                AcomCfg.Scope(r.Def.Key, r.Def.Name, delegate { TickRig(rr, nw); });
            }
        }
        static void TickRig(Rig r, int now)
        {
            AcomLink l = AcomHub.LinkOf(AcomCfg.Prof); AcomState s0 = l != null ? l.State : null;
            St s; if (!st.TryGetValue(r, out s)) { s = new St(); s.lastAct = s.fLast = unchecked(now - 10000); st[r] = s; }      // 10 s avant : compteur de Windows négatif après 25 jours sans redémarrage
            Follow(r, l, s, now);
            if (!AcomCfg.GuardOn || !AcomCfg.Enabled || !r.Live || !r.Tx || l == null || s0 == null || !l.Connected) { End(r, s); return; }
            bool ft = PmaxGuard.Ft8On(r); int pm = ft ? AcomCfg.PMaxFt8 : AcomCfg.PMax; double w = s0.ForwardPowerW;
            int lv = Level(w, pm, AcomCfg.Soft, AcomCfg.Hard);
            if (lv == 0) { s.over = 0; return; }
            if (s.over < 3) s.over++; if (s.over < 2) return;      // deux mesures de suite : une pointe isolee ne declenche rien
            Ctl pc = RosGuard.PowerCtl(r); int cv; if (pc == null || !int.TryParse(r.Get(pc.Id) ?? "", out cv)) return;
            s.peak = Math.Max(s.peak, w);
            bool again = s.half && unchecked(now - s.halfAt) >= 1000 && cv > pc.Min;      // une seconde après la première baisse, la puissance dépasse encore : on continue à baisser
            if (lv == 2 && (!s.half || again))
            {
                s.half = true; s.halfAt = now; if (s.orig < 0) s.orig = cv; int nv = Half(cv, pc.Min); s.cur = nv; try { r.Set(pc, nv.ToString()); } catch { }
                string m = "AMPLI (" + r.Def.Name + ") : puissance " + w.ToString("0") + " W (max " + pm + " W" + (ft ? ", FT8/FT4" : "") + ") : émetteur ramené de " + cv + " à " + nv + " (moitié)" + (AcomCfg.GuardAlarm ? ", alarme sonore" : "") + ".";
                CatLog.Event("ampli", m); AlertLog.Add(r.Def.Name, m); RosGuard.Notice = m; if (AcomCfg.GuardAlarm && !RosGuard.Silent) Alarm(AcomCfg.AlarmSec, AcomCfg.Tone1, AcomCfg.Tone2);
            }
            else if (lv == 1 && (!s.half || again) && unchecked(now - s.lastAct) >= 600 && cv > pc.Min)
            {
                if (s.orig < 0) s.orig = cv; int stp = StepUnits(pc.Fmt, pc.Min, pc.Max, MeterCal.PMax(r.Def.Key)), nv1 = Math.Max(pc.Min, cv - stp); s.cur = nv1; s.lastAct = now; try { r.Set(pc, nv1.ToString()); } catch { }
                if (!s.soft) { s.soft = true; string m = "AMPLI (" + r.Def.Name + ") : puissance " + w.ToString("0") + " W au-dessus du max " + pm + " W" + (ft ? " (FT8/FT4)" : "") + " : RF power de l'émetteur baissé progressivement (1 unité par pas, 1 W si le poste règle en watts)."; CatLog.Event("ampli", m); AlertLog.Add(r.Def.Name, m); }
            }
        }
        static void End(Rig r, St s)
        {
            if (s.orig >= 0 && (s.soft || s.half) && r.Def != null)
            {
                string m = "AMPLI : sécurité terminée (pointe " + s.peak.ToString("0") + " W) : émetteur passé de " + s.orig + " à " + s.cur + ", laissé réduit : à vous de le remonter.";
                CatLog.Event("ampli", m); AlertLog.Add(r.Def.Name, m);
            }
            s.over = 0; s.orig = -1; s.cur = -1; s.half = false; s.soft = false; s.peak = 0;
        }

        // Alarme : tonalite 1 puis tonalite 2 en boucle pendant au moins `sec` secondes (15 au minimum) ; sec = 0 : arret
        public static bool Sounding { get { return alarmUntil != 0 && unchecked(Environment.TickCount - alarmUntil) < 0; } }
        public static void Stop() { alarmUntil = 0; }
        public static void Alarm(int sec, int f1, int f2)
        {
            alarmUntil = unchecked(Environment.TickCount + sec * 1000); if (alarmUntil == 0) alarmUntil = 1;
            if (th != null && th.IsAlive) return;
            th = new Thread(delegate()
            {
                while (Sounding)
                {
                    foreach (int hz in new int[] { f1, f2 })
                    {
                        if (!Sounding) break;
                        using (SoundPlayer p = new SoundPlayer(new MemoryStream(RosGuard.Wav(hz, 100, 250)))) { try { p.PlaySync(); } catch { } }
                    }
                }
            });
            th.IsBackground = true; th.Start();
        }
        public static void Test(int f1, int f2) { Alarm(3, f1, f2); }
    }
}
