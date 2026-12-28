using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Spectre et waterfall des Icom, lus sur le port USB par la commande CI-V 27 00 (« Read the Scope waveform data »).
    // Manuels CI-V : IC-705 p. 28 (11 trames, 475 points, 0-160), IC-7300 / 9700 / 905 (mêmes), IC-7610 / 7760 / 7851 (15 trames, 689 points).
    // Trame : 27 00 <scope 00=MAIN> <n° de trame BCD> <nombre de trames BCD> ; la 1re trame ne porte que l'en-tête (mode 1 octet, deux fréquences de 5 octets
    // BCD poids faible d'abord, hors-plage 1 octet), les suivantes portent les points (un octet 0-160 par point).
    public sealed class ScopeData
    {
        static readonly Dictionary<string, ScopeData> hub = new Dictionary<string, ScopeData>();
        public static ScopeData For(string key) { lock (hub) { ScopeData d; if (!hub.TryGetValue(key ?? "", out d)) { d = new ScopeData(); hub[key ?? ""] = d; } return d; } }
        public readonly object Lk = new object();
        public double Lo, Hi; public bool Valid; public int Mode; public byte[] Line = new byte[0];
        public readonly List<byte[]> Rows = new List<byte[]>();   // la plus récente en premier
        public readonly List<DateTime> RowT = new List<DateTime>();   // heure UTC de chaque ligne (même ordre)
        public volatile bool Paused;   // HOLD : le balayage est figé
        public const int MaxRows = 400, Full = 160;
        static readonly HashSet<Rig> warned = new HashSet<Rig>();
        public volatile int Ver; public int LastTick = Environment.TickCount - 10000; int lastEnable = Environment.TickCount - 10000, lastSynth;      // 10 s avant : une valeur fixe tombait mal quand Windows tourne depuis 12 à 37 jours (spectre jamais demandé)
        double pLo, pHi; readonly List<byte> acc = new List<byte>(); int next; bool skip;

        static int Bcd(string h) { int v; return int.TryParse(h, NumberStyles.None, CultureInfo.InvariantCulture, out v) ? v : -1; }
        // 5 octets BCD, poids faible d'abord : « 00 40 07 14 00 » = 14 074 000 Hz
        public static double Freq5(string h10)
        {
            if (h10.Length != 10) return 0; System.Text.StringBuilder sb = new System.Text.StringBuilder(); for (int i = 4; i >= 0; i--) sb.Append(h10, i * 2, 2);
            string s = sb.ToString(); bool neg = s.IndexOf('F') >= 0 || s.IndexOf('f') >= 0; s = s.Replace('F', '0').Replace('f', '0'); double v; if (!double.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out v)) return 0; return neg ? -v : v;
        }
        public void Feed(string h)
        {
            try { lock (Lk) FeedLocked(h); } catch { }
        }
        void FeedLocked(string h)
        {
            if (h.Length < 10 || !h.StartsWith("2700", StringComparison.Ordinal) || h.Substring(4, 2) != "00") return;   // seul le scope MAIN est affiché
            int seq = Bcd(h.Substring(6, 2)), tot = Bcd(h.Substring(8, 2)); if (seq < 1 || tot < 1 || seq > tot) return;
            LastTick = Environment.TickCount; string body = h.Substring(10);
            if (seq == 1)
            {
                acc.Clear(); skip = false; next = 2;
                if (body.Length >= 24)
                {
                    Mode = Bcd(body.Substring(0, 2)); double a = Freq5(body.Substring(2, 10)), b = Freq5(body.Substring(12, 10));
                    if (Mode == 0 || Mode == 2) { pLo = a - b; pHi = a + b; } else { pLo = a; pHi = b; }   // CENTER / SCROLL-C : centre et étendue ; FIXED / SCROLL-F : bords bas et haut
                    skip = body.Substring(22, 2) == "01"; body = body.Substring(24);
                }
                else { skip = true; body = ""; }
            }
            else { if (seq != next) { skip = true; acc.Clear(); } next = seq + 1; }
            if (!skip) for (int i = 0; i + 1 < body.Length; i += 2) acc.Add((byte)Convert.ToInt32(body.Substring(i, 2), 16));
            if (seq == tot && !skip && acc.Count >= 16) Commit(acc.ToArray(), pLo, pHi);
        }
        void Commit(byte[] line, double lo, double hi)
        {
            if (hi <= lo || Paused) return; Lo = lo; Hi = hi; Line = line; Valid = true; Rows.Insert(0, line); RowT.Insert(0, DateTime.UtcNow); if (Rows.Count > MaxRows) { Rows.RemoveRange(MaxRows, Rows.Count - MaxRows); RowT.RemoveRange(MaxRows, RowT.Count - MaxRows); } Ver++;
        }
        // balayage fictif (poste virtuel) : bruit de fond et quelques porteuses autour de la fréquence du poste
        readonly Random rnd = new Random(7); double ph;
        public void Synth(double center)
        {
            int now = Environment.TickCount; if (unchecked(now - lastSynth) < 90) return; lastSynth = now; if (center < 1000) center = 14074000;
            int n = 475; byte[] l = new byte[n]; ph += 0.07;
            for (int i = 0; i < n; i++)
            {
                double v = 14 + rnd.NextDouble() * 9;
                foreach (double[] c in new double[][] { new double[] { 0.12, 90, 4 }, new double[] { 0.31, 60 + 25 * Math.Sin(ph), 3 }, new double[] { 0.5, 130, 5 }, new double[] { 0.58, 70, 3 }, new double[] { 0.77, 45 + 30 * Math.Sin(ph * 1.7), 6 }, new double[] { 0.9, 100, 4 } })
                { double d = (i / (double)n - c[0]) * n / c[2]; v += c[1] * Math.Exp(-d * d); }
                l[i] = (byte)Math.Max(0, Math.Min(Full, v));
            }
            lock (Lk) Commit(l, center - 12500, center + 12500);
        }
        // appelé à chaque tick : active le scope et sa sortie de données sur le poste (27 10 et 27 11), ou fabrique un balayage fictif
        public void Keep(Rig r)
        {
            if (r != null && (r.Link == null || !r.Connected)) warned.Remove(r);
            if (r == null || r.Link == null || !r.Connected) return;
            if (r.Def != null && IqSpectrum.Supports(r.Def.Key)) { IqSpectrum.Tick(r, this); if (IqSpectrum.CardId(r.Def.Key).Length == 0 && !(r.Link is CivLink)) Synth(r.GetL("fa")); return; }   // Xiegu : spectre I/Q lu sur une carte son
            if (r.Def != null && r.Def.Fk == Ts890Net.Key) { if (r.Link is VirtualLink) Synth(r.GetL("fa")); return; }   // TS-890S : les balayages arrivent par le LAN (Ts890Lan)
            if (!(r.Link is CivLink)) { Synth(r.GetL("fa")); return; }
            int now = Environment.TickCount; if (r.Loading || unchecked(now - LastTick) < 3000 || unchecked(now - lastEnable) < 3000) return;
            int bd = r.Link.Baud;
            if (bd != 0 && bd < 115200 && warned.Add(r))   // alerte unique par connexion : le spectre demande une liaison CI-V rapide
            {
                string nm = r.Def != null ? r.Def.Name : "le poste"; bool sl = bd < 57600;
                string msg = "Si le waterfall (" + nm + ") s'affiche mal (lent, saccadé, vide ou absent), la liaison CI-V n'est pas assez rapide : elle est à " + bd + " bauds." + "\n\nPlacez la liaison à 115200 bauds :\n• sur le poste (menu CI-V : « CI-V USB Baud Rate » = 115200) ;\n• dans HamRadioLink (débit de la liaison = 115200).\n\n" + (sl ? "À " + bd + " bauds le spectre n'est pas activé : le flux de données saturerait la liaison." : "À " + bd + " bauds le spectre est activé mais il sera lent et peut ralentir les commandes.") + "\n\nSur IC-7851 / IC-7850, réglez aussi « CI-V USB Port » sur « Unlink from [REMOTE] ».";
                try { MessageBox.Show(msg, "Waterfall : liaison à 115200 bauds", MessageBoxButtons.OK, MessageBoxIcon.Warning); } catch { }
            }
            if (bd != 0 && bd < 57600) return;   // le flux du scope sature une liaison lente
            lastEnable = now; r.Raw("271001;271101;");
        }
        // balayage fourni par une sortie I/Q (Xiegu) : mêmes données qu'un balayage CI-V, bornes = fréquence centrale ± fréquence d'échantillonnage / 2
        public void CommitIq(byte[] line, double lo, double hi) { lock (Lk) { Mode = 0; LastTick = Environment.TickCount; Commit(line, lo, hi); } }
        public void Clear() { lock (Lk) { Rows.Clear(); RowT.Clear(); Ver++; } }
        public bool SlowLink(Rig r) { return r != null && r.Link is CivLink && r.Link.Baud != 0 && r.Link.Baud < 57600; }
    }

    public static partial class Radios
    {
        // cadre « SPECTRE / WATERFALL » en pleine largeur sous la rangée de l'afficheur, sur les Icom dont le port USB sort le spectre (CI-V 27 00)
        static readonly string[] scopeRigs = { "ic7300", "ic7300mk2", "ic7610", "ic9700", "ic905", "ic705", "ic7850", "ic7851", "g90", "x6100", "x6200" };   // Icom : CI-V 27 00 ; Xiegu : sortie I/Q lue sur une carte son
        static void AddIcScope(RadioDef r)
        {
            if (Array.IndexOf(scopeRigs, r.Key) < 0 || r.Find("wf") != null) return;
            Ctl fa = r.Find("fa"); if (fa == null) return;
            Ctl scr = null; int cx = fa.X + fa.W / 2, cy = fa.Y + fa.H / 2;
            foreach (Ctl f in r.C) if (f.K == Kind.Frame && !f.Hidden && f.W > 40 && f.H > 40 && cx >= f.X && cx <= f.X + f.W && cy >= f.Y && cy <= f.Y + f.H && (scr == null || f.W * f.H < scr.W * scr.H)) scr = f;
            if (scr == null) return;
            const int H = 250; int yb = scr.Y + scr.H, x0 = int.MaxValue, x1 = int.MinValue;
            foreach (Ctl f in r.C) if (f.K == Kind.Frame && !f.Hidden && f.W > 40 && f.H > 40) { x0 = Math.Min(x0, f.X); x1 = Math.Max(x1, f.X + f.W); }
            foreach (Ctl c in r.C)
            {
                if (c.Y >= yb - 4) { c.Y += H; c.DY += H; }
                else if (c.K == Kind.Frame && c.Y + c.H > yb + 4) { c.H += H; c.DH += H; }
            }
            Ctl fr = new Ctl(); fr.K = Kind.Frame; fr.Id = "f_wf"; fr.Label = fr.DLabel = IqSpectrum.Supports(r.Key) ? "SPECTRE / WATERFALL (SORTIE I/Q)" : "SPECTRE / WATERFALL"; fr.Local = true; fr.X = fr.DX = x0; fr.Y = fr.DY = yb + 8; fr.W = fr.DW = x1 - x0; fr.H = fr.DH = H - 8;
            Ctl wf = new Ctl(); wf.K = Kind.Scope; wf.Id = "wf"; wf.Label = wf.DLabel = "Spectre"; wf.Local = true; wf.X = wf.DX = x0 + 10; wf.Y = wf.DY = yb + 8 + 26; wf.W = wf.DW = x1 - x0 - 20; wf.H = wf.DH = H - 8 - 36;
            wf.Tip = "Spectre et waterfall du poste (CI-V 27 00 par l'USB) : clic = accorde le poste sur cette fréquence, clic droit = fenêtre séparée.";
            r.C.Add(fr); r.C.Add(wf);
        }
    }
}
