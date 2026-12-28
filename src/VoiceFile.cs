using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;

namespace HamRadioLink
{
    // Voix enregistrée fournie avec le programme (2.44) : tous les mots d'une voix dans un seul fichier compact, « doc\voix\<nom>.voix », rangé dans l'exe à la compilation. Huit fois moins lourd que les fichiers WAV.
    // Le son est gardé à 24 kHz (la voix n'a presque rien au-dessus de 12 kHz) et rendu à 48 kHz. Chaque échantillon est deviné à partir des 16 précédents ; seul l'écart est écrit, arrondi à un pas
    // qui suit la force du son toutes les 5 ms : le bruit d'arrondi reste caché sous la voix. Décodage en nombres entiers : même résultat sur tous les PC.
    public class VoiceFile
    {
        public const int Rate = 48000; const int P = 16, Frame = 480, Part = 120; const string Magic = "HRLVOIX1", Prefix = "mots-";      // trame de 20 ms, quatre pas de 5 ms
        class Word { public long At; public int Bytes, Count; }
        readonly Stream st; readonly Dictionary<string, Word> words = new Dictionary<string, Word>();
        public ICollection<string> Keys { get { return words.Keys; } }

        public VoiceFile(Stream s)
        {
            st = s; BinaryReader r = new BinaryReader(s, Encoding.UTF8); if (Encoding.ASCII.GetString(r.ReadBytes(8)) != Magic) throw new IOException("voix fournie illisible"); List<Word> l = new List<Word>(); int n = r.ReadInt32();
            for (int i = 0; i < n; i++) { Word w = new Word(); words[r.ReadString()] = w; w.Count = r.ReadInt32(); w.Bytes = r.ReadInt32(); l.Add(w); } long p = s.Position; foreach (Word w in l) { w.At = p; p += w.Bytes; }
        }

        // ------------------------------------------------------------ voix rangées dans l'exe
        static List<string> names; static readonly Dictionary<string, VoiceFile> own = new Dictionary<string, VoiceFile>(StringComparer.OrdinalIgnoreCase);
        public static List<string> Names { get { lock (own) { if (names == null) { names = new List<string>(); foreach (string r in Assembly.GetExecutingAssembly().GetManifestResourceNames()) if (r.StartsWith(Prefix, StringComparison.Ordinal)) names.Add(r.Substring(Prefix.Length)); } return names; } } }
        // null : pas de voix de ce nom dans l'exe
        public static VoiceFile Own(string name)
        {
            string n = Names.Find(delegate(string x) { return string.Equals(x, name, StringComparison.OrdinalIgnoreCase); }); if (n == null) return null;
            lock (own) { VoiceFile f; if (!own.TryGetValue(n, out f)) own[n] = f = new VoiceFile(Assembly.GetExecutingAssembly().GetManifestResourceStream(Prefix + n)); return f; }
        }

        // ------------------------------------------------------------ lecture d'un mot : son 16 bits mono, 48 kHz
        public short[] Sound(string key)
        {
            Word w = words[key]; byte[] d = new byte[w.Bytes]; lock (st) { st.Position = w.At; for (int p = 0; p < d.Length; ) { int k = st.Read(d, p, d.Length - p); if (k <= 0) throw new IOException("voix fournie tronquée"); p += k; } } return Double(Unpack(d, (w.Count + 1) / 2), w.Count);
        }
        class Bits
        {
            readonly byte[] d; int p; public Bits(byte[] b) { d = b; }
            int Bit() { int v = p >> 3 < d.Length ? d[p >> 3] >> (7 - (p & 7)) & 1 : 1; p++; return v; }
            public int Get(int n) { int v = 0; while (n-- > 0) v = v << 1 | Bit(); return v; }
            // petit nombre signé : zéros comptés puis k bits ; très grand : 18 bits tels quels
            public int Rice(int k) { int q = 0; while (q < 20 && Bit() == 0) q++; int u = q < 20 ? q << k | Get(k) : Get(18); return (u >> 1) ^ -(u & 1); }
        }
        static readonly int[] Quarter = { 16, 19, 23, 27 }; static int Step(int s) { return s == 0 ? 0 : Quarter[s & 3] << (s >> 2) >> 4; }      // pas d'arrondi : un quart d'octave par cran ; 0 = silence
        // longueur des petits nombres : suit la moyenne des derniers (m = 16 fois cette moyenne)
        static int Wide(int m) { int k = 0; while (k < 14 && (24 << k) < m) k++; return k; } static int Follow(int m, int q) { return m + (q < 0 ? -2 * q - 1 : 2 * q) - (m >> 4); }

        // le prédicteur d'une trame : 16 coefficients de réflexion, plus fins au début ; toujours stable, calculé en entiers
        static readonly int[] KBits = { 7, 7, 6, 6, 6, 6, 5, 5, 5, 5, 5, 5, 4, 4, 4, 4 }; static readonly int[][] KVal = MakeK();
        static int[][] MakeK() { int[][] t = new int[8][]; for (int b = 4; b < 8; b++) { int h = 1 << (b - 1); t[b] = new int[2 * h]; for (int i = 0; i < 2 * h; i++) t[b][i] = (int)Math.Round(32768 * Math.Sin(Math.PI / 2 * (i - h + 0.5) / h)); } return t; }
        static int[] Coefs(int[] code)
        {
            long[] a = new long[P], t = new long[P]; for (int m = 0; m < P; m++) { long k = KVal[KBits[m]][code[m]]; for (int i = 0; i < m; i++) t[i] = a[i] - (k * a[m - 1 - i] >> 15); for (int i = 0; i < m; i++) a[i] = t[i]; a[m] = k << 5; }
            int[] c = new int[P]; for (int i = 0; i < P; i++) c[i] = (int)(a[i] + 32 >> 6); return c;      // 14 bits après la virgule
        }
        static int Guess(int[] c, int[] y, int i) { long s = 8192; for (int t = 0; t < P; t++) s += (long)c[t] * y[i - 1 - t]; return (int)(s >> 14); }
        static int Clip(int v) { return v > 32767 ? 32767 : v < -32768 ? -32768 : v; }

        // y : P zéros, puis le son à 24 kHz
        static int[] Unpack(byte[] d, int n)
        {
            Bits b = new Bits(d); int[] y = new int[P + n], s = new int[Frame / Part], code = new int[P]; int m = 32;
            for (int f = 0; f < n; f += Frame)
            {
                int any = 0; for (int i = 0; i < s.Length; i++) any |= s[i] = b.Get(6); if (any == 0) continue; for (int i = 0; i < P; i++) code[i] = b.Get(KBits[i]); int[] c = Coefs(code);
                for (int i = f; i < Math.Min(n, f + Frame); i++) { int st = Step(s[(i - f) / Part]), q = 0; if (st > 0) { q = b.Rice(Wide(m)); m = Follow(m, q); } y[P + i] = st == 0 ? 0 : Clip(Guess(c, y, P + i) + q * st); }
            }
            return y;
        }
        // 24 -> 48 kHz : un échantillon sur deux est déjà là, l'autre est calculé à partir des 48 voisins
        const int Side = 24; static readonly double[] Half = MakeHalf();
        static double[] MakeHalf() { double[] h = new double[Side]; double t = 0; for (int i = 0; i < Side; i++) { double u = i + 0.5; h[i] = Math.Sin(Math.PI * u) / (Math.PI * u) * Kaiser(u / Side, 7); t += 2 * h[i]; } for (int i = 0; i < Side; i++) h[i] /= t; return h; }
        static double Kaiser(double u, double beta) { return u >= 1 ? 0 : Bessel(beta * Math.Sqrt(1 - u * u)) / Bessel(beta); } static double Bessel(double x) { double s = 1, t = 1; for (int k = 1; k < 30; k++) { t *= x / 2 / k * (x / 2 / k); s += t; } return s; }
        static short[] Double(int[] y, int count)
        {
            int n = y.Length - P; short[] r = new short[count]; for (int i = 0; i < count; i++)
            {
                int j = i >> 1; if ((i & 1) == 0) { r[i] = (short)y[P + j]; continue; } double v = 0; for (int k = 0; k < Side; k++) { int a = j - k, z = j + 1 + k; if (a >= 0) v += Half[k] * y[P + a]; if (z < n) v += Half[k] * y[P + z]; } r[i] = (short)Clip((int)Math.Round(v));
            }
            return r;
        }

        // ------------------------------------------------------------ fabrication, une seule fois : HamRadioLink.exe "--voix=<dossier de fichiers WAV 16 bits mono 48 kHz>|<nom>.voix", puis ranger le fichier dans doc\voix et compiler
        public static int Write(string dir, string file)
        {
            string[] l = Directory.GetFiles(dir, "*.wav"); Array.Sort(l, StringComparer.OrdinalIgnoreCase); List<byte[]> data = new List<byte[]>(); MemoryStream head = new MemoryStream(); BinaryWriter h = new BinaryWriter(head, Encoding.UTF8); h.Write(Encoding.ASCII.GetBytes(Magic)); h.Write(l.Length);
            foreach (string f in l) { int rate; short[] s = VoiceWords.ReadWave(f, out rate); if (s == null || rate != Rate) throw new IOException("WAV 16 bits mono 48 kHz attendu : " + f); byte[] d = Pack(s); h.Write(Path.GetFileNameWithoutExtension(f).ToLowerInvariant()); h.Write(s.Length); h.Write(d.Length); data.Add(d); }
            h.Flush(); using (FileStream o = File.Create(file)) { head.WriteTo(o); foreach (byte[] d in data) o.Write(d, 0, d.Length); } return l.Length;
        }
        class Pen
        {
            readonly List<byte> d = new List<byte>(); int p; void Bit(int v) { if ((p & 7) == 0) d.Add(0); if (v != 0) d[p >> 3] |= (byte)(128 >> (p & 7)); p++; } public void Put(int v, int n) { while (n-- > 0) Bit(v >> n & 1); }
            public void Rice(int q, int k) { int u = q < 0 ? -2 * q - 1 : 2 * q, z = u >> k; for (int i = 0; i < Math.Min(z, 20); i++) Bit(0); if (z < 20) { Bit(1); Put(u, k); } else Put(u, 18); } public byte[] ToArray() { return d.ToArray(); }
        }
        // Under : le bruit d'arrondi reste à ce nombre de décibels sous ce que l'oreille peut entendre à côté de la voix (plus grand = plus fidèle et plus lourd)
        public static double Under = 4; const int Least = 6, Bands = 23, Fft = 1024;
        public static byte[] Pack(short[] s)
        {
            double[] x = Halve(s), e = new double[P + x.Length], w = new double[2 * Frame]; int n = x.Length, m = 32; int[] y = new int[P + n], code = new int[P], st = new int[Frame / Part]; Pen o = new Pen(); for (int i = 0; i < w.Length; i++) w[i] = 0.5 - 0.5 * Math.Cos(2 * Math.PI * (i + 0.5) / w.Length);
            for (int f = 0; f < n; f += Frame)
            {
                // meilleur prédicteur de la trame et de ses abords (Levinson) ; les coefficients de réflexion sont arrondis, le calcul continue avec leur valeur exacte
                double[] v = new double[2 * Frame], r = new double[P + 1], a = new double[P], t = new double[P]; for (int i = 0; i < v.Length; i++) { int j = f - Frame / 2 + i; v[i] = j >= 0 && j < n ? x[j] * w[i] : 0; } for (int k = 0; k <= P; k++) { for (int i = k; i < v.Length; i++) r[k] += v[i] * v[i - k]; r[k] *= Math.Exp(-0.5 * Math.Pow(2 * Math.PI * 40 * k / 24000, 2)); } r[0] = r[0] * 1.00001 + 1; double g = r[0];
                for (int k = 0; k < P; k++) { double q = r[k + 1]; for (int i = 0; i < k; i++) q -= a[i] * r[k - i]; q /= g; int h = 1 << (KBits[k] - 1); code[k] = Math.Max(0, Math.Min(2 * h - 1, (int)Math.Floor(Math.Asin(Math.Max(-1, Math.Min(1, q))) / (Math.PI / 2) * h + h))); for (int i = 0; i < k; i++) t[i] = a[i] - q * a[k - 1 - i]; for (int i = 0; i < k; i++) a[i] = t[i]; a[k] = q; g *= 1 - q * q; }
                int[] c = Coefs(code); int any = 0; double shape, most = Hidden(x, f, c, out shape), all = 1; double[] u = new double[st.Length], z = new double[st.Length];
                for (int b = 0; b < st.Length; b++) { int i0 = f + b * Part, i1 = Math.Min(n, i0 + Part); for (int i = i0; i < i1; i++) { double d = x[i]; z[b] += d * d; for (int k = 0; k < P && k < i; k++) d -= c[k] / 16384.0 * x[i - 1 - k]; u[b] += d * d; } if (i1 > i0) { u[b] = Math.Sqrt(u[b] / (i1 - i0)); z[b] = Math.Sqrt(z[b] / (i1 - i0)); } all = Math.Max(all, u[b]); }
                // écart moyen de chaque tranche de 5 ms -> pas d'arrondi : plus fin dans le calme qui précède un « p » ou un « t » ; jamais plus grossier que l'écart lui-même, ni plus fin que son seizième
                for (int b = 0; b < st.Length; b++) { double want = Math.Max(Least, Math.Max(u[b] / 16, Math.Min(u[b] * 1.2, most * Math.Min(1, 2 * u[b] / all)))); int q = 1; while (q < 63 && Step(q + 1) <= want) q++; st[b] = z[b] < Least * 0.5 ? 0 : q; any |= st[b]; }
                foreach (int q in st) o.Put(q, 6); if (any == 0) { for (int i = f; i < Math.Min(n, f + Frame); i++) e[P + i] = -x[i]; continue; } for (int k = 0; k < P; k++) o.Put(code[k], KBits[k]); double[] hide = new double[P]; for (int k = 0; k < P; k++) hide[k] = c[k] / 16384.0 * Math.Pow(shape, k + 1);
                for (int i = f; i < Math.Min(n, f + Frame); i++)
                {
                    int d = Step(st[(i - f) / Part]); if (d == 0) { e[P + i] = -x[i]; continue; } int p = Guess(c, y, P + i); double g1 = x[i] - p; for (int k = 0; k < P; k++) g1 += hide[k] * e[P + i - 1 - k];
                    int q = Math.Max(-120000, Math.Min(120000, (int)Math.Round(g1 / d))); o.Rice(q, Wide(m)); m = Follow(m, q); y[P + i] = Clip(p + q * d); e[P + i] = y[P + i] - x[i];
                }
            }
            return o.ToArray();
        }
        // le plus grand pas d'arrondi que l'oreille n'entend pas dans cette trame : la voix cache le bruit dans chacune des 23 bandes de l'oreille et un peu dans ses voisines. shape : relief donné au bruit, celui qui permet le plus grand pas
        static double Hidden(double[] x, int f, int[] c, out double shape)
        {
            double[] re = new double[Fft], im = new double[Fft], s = new double[Bands], mask = new double[Bands]; for (int i = 0; i < Fft; i++) { int j = f + Frame / 2 - Fft / 2 + i; re[i] = j >= 0 && j < x.Length ? x[j] * (0.5 - 0.5 * Math.Cos(2 * Math.PI * (i + 0.5) / Fft)) : 0; } Spread(re, im); for (int i = 1; i < Fft / 2; i++) s[Band(i)] += (re[i] * re[i] + im[i] * im[i]) / (0.1875 * Fft * Fft);
            for (int b = 0; b < Bands; b++) { for (int j = 0; j < Bands; j++) mask[b] += s[j] * Math.Pow(10, -(j > b ? 25.0 * (j - b) : 12.0 * (b - j)) / 10); mask[b] = Math.Max(mask[b] * Math.Pow(10, b < 12 ? -1.4 : -1.0), Quiet[b]); }
            double best = 0; shape = 0; foreach (double h in new double[] { 0.3, 0.5, 0.65, 0.8, 0.9, 0.96 })
            {
                Array.Clear(re, 0, Fft); Array.Clear(im, 0, Fft); re[0] = 1; for (int k = 0; k < P; k++) re[k + 1] = -c[k] / 16384.0 * Math.Pow(h, k + 1); Spread(re, im); double[] g = new double[Bands]; for (int i = 1; i < Fft / 2; i++) g[Band(i)] += 1 / (re[i] * re[i] + im[i] * im[i]) / (Fft / 2);
                double r = 0; for (int b = 0; b < Bands; b++) r = Math.Max(r, g[b] / mask[b]); if (1 / r > best) { best = 1 / r; shape = h; }
            }
            return Math.Sqrt(12 * best * Math.Pow(10, -Under / 10));
        }
        static double Bark(double hz) { return 13 * Math.Atan(0.00076 * hz) + 3.5 * Math.Atan(Math.Pow(hz / 7500, 2)); } static int Band(int bin) { return Math.Min(Bands - 1, (int)Bark(bin * 24000.0 / Fft)); }
        // seuil de l'oreille dans le silence, pour une écoute forte (85 dB en crête)
        static readonly double[] Quiet = MakeQuiet(); static double[] MakeQuiet() { double[] q = new double[Bands]; for (int b = 0; b < Bands; b++) { double f = 60; while (Bark(f) < b + 0.5) f += 20; f /= 1000; q[b] = Math.Pow(10, (Math.Min(60, 3.64 * Math.Pow(f, -0.8) - 6.5 * Math.Exp(-0.6 * Math.Pow(f - 3.3, 2)) + 0.001 * Math.Pow(f, 4)) + 5.3) / 10); } return q; }
        static void Spread(double[] re, double[] im)
        {
            int n = re.Length; for (int i = 1, j = 0; i < n; i++) { int b = n >> 1; for (; (j & b) != 0; b >>= 1) j ^= b; j ^= b; if (i < j) { double t = re[i]; re[i] = re[j]; re[j] = t; t = im[i]; im[i] = im[j]; im[j] = t; } }
            for (int l = 2; l <= n; l <<= 1) for (int k = 0; k < l / 2; k++) { double c = Math.Cos(2 * Math.PI * k / l), s = -Math.Sin(2 * Math.PI * k / l); for (int p = k; p < n; p += l) { int q = p + l / 2; double x = re[q] * c - im[q] * s, y = re[q] * s + im[q] * c; re[q] = re[p] - x; im[q] = im[p] - y; re[p] += x; im[p] += y; } }
        }
        // 48 -> 24 kHz : ce qui dépasse 11,4 kHz est retiré, sinon il reviendrait dans les aigus
        static double[] Halve(short[] s)
        {
            const int N = 120; double[] h = new double[2 * N + 1]; double t = 0; for (int i = -N; i <= N; i++) { double u = 2 * 11400.0 / 48000; h[i + N] = (i == 0 ? u : Math.Sin(Math.PI * u * i) / (Math.PI * i)) * Kaiser(Math.Abs(i) / (N + 1.0), 8); t += h[i + N]; }
            double[] r = new double[(s.Length + 1) / 2]; for (int j = 0; j < r.Length; j++) { double v = 0; for (int i = -N; i <= N; i++) { int p = 2 * j + i; if (p >= 0 && p < s.Length) v += h[i + N] * s[p]; } r[j] = v / t; } return r;
        }
        public static short[] Test(short[] s, out int bytes) { byte[] d = Pack(s); bytes = d.Length; return Double(Unpack(d, (s.Length + 1) / 2), s.Length); }      // essais : aller et retour
    }
}
