using System;
using System.Collections.Generic;
using System.IO;
using System.Media;
using System.Threading;

namespace HamRadioLink
{
    // Puissance max de l'émetteur : si la puissance lue (Po) dépasse la puissance max réglée, RF Power est abaissé tant que le dépassement dure,
    // et/ou une alerte sonore (10 bips 700 Hz espacés de 20 ms, 1 s de silence, en boucle) retentit tant que la puissance reste trop forte.
    // Réglages par poste : Paramètres > Réglage S-mètre puissance et Pmax.
    static class PmaxGuard
    {
        public static bool Limit(string key) { return Cfg.GetBool("cal." + key + ".pmaxlim", false); }
        public static bool Alert(string key) { return Cfg.GetBool("cal." + key + ".pmaxalert", false); }
        public static string Notice;
        public static bool Ft8Opt(string key) { return Cfg.GetBool("cal." + key + ".pmaxft8", false); }
        // puissance max en FT8/FT4 (touche active) ; à défaut, la puissance max générale
        public static int Ft8Max(string key) { int g = MeterCal.PMax(key), v = Cfg.GetInt("cal." + key + ".pmaxft8w", g); return Math.Max(5, Math.Min(g, v)); }
        static readonly Dictionary<string, bool> ft8Now = new Dictionary<string, bool>();
        public static bool Ft8Now(string key) { bool v; return ft8Now.TryGetValue(key, out v) && v; }
        static void SetFt8Now(string key, bool v) { if (Ft8Now(key) != v) { ft8Now[key] = v; MeterCal.Ver++; } }
        public static int PmFor(string key, bool ft8) { return ft8 ? Ft8Max(key) : MeterCal.PMax(key); }
        public const int AdjustMs = 120000;      // après l'activation de FT8/FT4 : pendant 2 minutes, la puissance est ajustée pour approcher la puissance max sans la dépasser
        static bool Ft8Key(Rig r) { return r.Live && Ft8On(r); }
        public static bool Ft8On(Rig r) { Ctl c = r.Def.Find("ft8") ?? r.Def.Find("ft8w"); return c != null && c.K == Kind.Toggle && r.IsOn(c); }
        // montée vers la puissance max : visée à 98 % de Pmax, au plus +15 % par pas
        // jamais au-dessus de la position de RF Power relevée à l'activation de FT8/FT4 (cap)
        public static int RaiseTo(int cur, int max, double watts, int pmax)
        {
            if (watts < 1) return cur; double f = Math.Min(1.15, pmax * 0.98 / watts); int n = (int)Math.Floor(cur * f); return Math.Min(max, Math.Max(cur + 1, n));
        }

        // watts sans plafond à la puissance max (sinon un dépassement serait invisible) ; au-delà du dernier point étalonné : proportionnel
        public static double WattsOver(List<double[]> pts, double raw)
        {
            if (raw <= 0) return 0; double r0 = 0, w0 = 0;
            foreach (double[] p in pts)
            {
                if (raw <= p[0]) return p[0] <= r0 ? p[1] : w0 + (p[1] - w0) * (raw - r0) / (p[0] - r0);
                r0 = p[0]; w0 = p[1];
            }
            return r0 > 0 ? w0 * raw / r0 : w0;
        }
        public static bool Exceeds(double watts, int pmax) { return watts > pmax + 5; }   // marge de 5 W : ni sécurité ni alarme à la puissance de consigne
        // puissance actuelle en W (-1 si pas de lecture)
        public static double Watts(Rig r)
        {
            if (r == null || r.Def == null) return -1; Ctl pc = r.Def.Find("po"); if (pc == null || !pc.HasCat) return -1;
            string s = r.Get("po"); int v; if (s == null || !int.TryParse(s, out v)) return -1;
            double raw = v * 255.0 / (pc.Max > 0 ? pc.Max : 255); List<double[]> pts = MeterCal.Points(r.Def.Key);
            return pts.Count == 0 ? raw / 255.0 * MeterCal.PMax(r.Def.Key) : WattsOver(pts, raw);
        }
        // nouvelle valeur de RF Power : diminue d'autant que le dépassement (au moins 1)
        public static int NextPower(int cur, int min, double watts, int pmax)
        {
            int d = Math.Max(1, (int)Math.Ceiling(cur * (1.0 - pmax / Math.Max(watts, 1.0)))); return Math.Max(min, cur - d);
        }

        class St { public int over, lastAct, ftT, aOrig = -1, aCur = -1, cap = -1, last = -1, mine = -1; public bool active, ftDone, plain; public int orig = -1, cur = -1; public double peak; }
        static readonly Dictionary<Rig, St> st = new Dictionary<Rig, St>();
        static System.Windows.Forms.Timer tm; internal static Func<List<Rig>> rigs;
        static volatile bool beeping; static Thread th;
        public static void Start(Func<List<Rig>> g)
        {
            rigs = g; if (tm != null) return; tm = new System.Windows.Forms.Timer(); Beat.Add(delegate { Tick(Environment.TickCount); });
        }
        // RF Power a changé et ce n'est pas nous : baissé par l'opérateur, l'alerte ROS, le TUNE ou la sécurité de l'ampli = jamais remonté au-dessus de cette nouvelle valeur ; remonté = le plafond suit
        static void Follow(Rig r, St s)
        {
            Ctl c = RosGuard.PowerCtl(r); int v; if (c == null || !int.TryParse(r.Get(c.Id) ?? "", out v)) return; int tol = Math.Max(1, (c.Max - c.Min) / 50);
            if (v > s.cap) s.cap = v;
            if (v > s.last) { if (s.mine >= 0 && v > s.mine + tol) s.mine = -1; s.last = v; }
            else if (v < s.last - tol) { if (s.mine < 0 || v < s.mine - tol) { s.cap = v; s.mine = -1; } s.last = v; }
        }
        public static void Tick(int now)
        {
            if (rigs == null) return; bool any = false;
            foreach (Rig r in rigs())
            {
                if (r == null || r.Def == null) continue; string key = r.Def.Key; bool ft = r.Live && Ft8Opt(key) && Ft8On(r); bool lim = Limit(key) || ft, al = lim && Alert(key);   // l alerte ne retentit que si une sécurité est active
                SetFt8Now(key, Ft8Key(r)); St s; if (!st.TryGetValue(r, out s)) { s = new St(); s.lastAct = unchecked(now - 10000); st[r] = s; }      // 10 s avant : compteur de Windows négatif après 25 jours sans redémarrage
                if (ft) { if (s.ftT == 0) { s.ftT = now == 0 ? 1 : now; s.ftDone = false; s.aOrig = s.aCur = -1; s.cap = s.last = s.mine = -1; } } else if (!s.plain) { if (s.ftT != 0) { EndAdj(r, s); s.ftT = 0; } }
                if (ft || s.plain) Follow(r, s);
                if (!r.Live || !r.Tx || (!lim && !al)) { End(r, s); continue; }
                double w = Watts(r); int pm = PmFor(key, Ft8Key(r));
                if (w < 0) continue;
                if (Exceeds(w, pm)) { if (s.over < 3) s.over++; } else { s.over = 0; }
                if (s.over >= 2)
                {
                    if (!s.active) { s.active = true; s.peak = w; CatLog.Event("pmax", "puissance " + w.ToString("0") + " W > max " + pm + " W"); AlertLog.Add(r.Def.Name, "Puissance max dépassée : " + w.ToString("0") + " W (max " + pm + " W)"); }
                    s.peak = Math.Max(s.peak, w); if (al) any = true;
                    if (lim && unchecked(now - s.lastAct) >= 500)
                    {
                        Ctl pc = RosGuard.PowerCtl(r); int cv;
                        if (pc != null && int.TryParse(r.Get(pc.Id) ?? "", out cv))
                        {
                            if (s.orig < 0) s.orig = cv; int nv = NextPower(cv, pc.Min, w, pm);
                            if (nv < cv) { s.cur = nv; s.lastAct = now; if (ft || Limit(key)) { s.ftT = now == 0 ? 1 : now; s.ftDone = false; if (!ft) { if (!s.plain) s.last = cv; s.plain = true; s.cap = Math.Max(s.cap, cv); } } s.mine = nv; try { r.Set(pc, nv.ToString()); } catch { } }
                        }
                    }
                }
                else if (s.active && s.over == 0) End(r, s);
                if ((ft || s.plain) && !s.ftDone && unchecked(now - s.ftT) >= AdjustMs) { s.ftDone = true; EndAdj(r, s); if (s.plain) { s.plain = false; s.ftT = 0; s.cap = s.last = s.mine = -1; } }
                if ((ft || s.plain) && !s.ftDone && !RosGuard.Alarming && !TuneMic.ActiveFor(r) && s.over == 0 && !s.active && s.cap > 0 && w > 0 && w < pm * 0.95 && unchecked(now - s.lastAct) >= 350)
                {
                    Ctl pc = RosGuard.PowerCtl(r); int cv;
                    if (pc != null && int.TryParse(r.Get(pc.Id) ?? "", out cv))
                    {
                        int nv = RaiseTo(cv, Math.Min(pc.Max, s.cap), w, pm);
                        if (nv > cv && cv < s.cap) { if (s.aOrig < 0) s.aOrig = cv; s.aCur = s.mine = nv; s.lastAct = now; try { r.Set(pc, nv.ToString()); } catch { } }
                    }
                }
            }
            SetBeep(any);
        }
        static void EndAdj(Rig r, St s)
        {
            if (s.aOrig < 0 || s.aCur < 0) return;
            string m = "FT8/FT4 : RF Power ajusté automatiquement de " + s.aOrig + " à " + s.aCur + " pour approcher la puissance max (" + PmFor(r.Def.Key, true) + " W) sans la dépasser.";
            CatLog.Event("pmax", m); AlertLog.Add(r.Def.Name, m); Notice = m; s.aOrig = -1; s.aCur = -1;
        }
        static void End(Rig r, St s)
        {
            if (!s.active) { s.over = 0; return; }
            string m = "Puissance max dépassée (pointe " + s.peak.ToString("0") + " W, max " + PmFor(r.Def.Key, Ft8Key(r)) + " W)" + (s.orig >= 0 && s.cur >= 0 && s.cur != s.orig ? " : RF Power abaissé automatiquement de " + s.orig + " à " + s.cur + "." : (Limit(r.Def.Key) ? " : RF Power inchangé." : "."));
            CatLog.Event("pmax", m); AlertLog.Add(r.Def.Name, m); Notice = m; s.active = false; s.over = 0; s.orig = -1; s.cur = -1;
        }
        static void SetBeep(bool on)
        {
            if (on == beeping) return; beeping = on; if (!on) return;
            th = new Thread(delegate()
            {
                byte[] wav = RosGuard.Wav(700, 100, 60);
                using (SoundPlayer p = new SoundPlayer(new MemoryStream(wav)))
                    while (beeping)
                    {
                        for (int i = 0; i < 10 && beeping; i++) { try { p.PlaySync(); } catch { } Thread.Sleep(20); }
                        for (int t = 0; t < 10 && beeping; t++) Thread.Sleep(100);
                    }
            });
            th.IsBackground = true; th.Start();
        }
    }
}
