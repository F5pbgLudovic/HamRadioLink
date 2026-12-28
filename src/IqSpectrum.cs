using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Threading;

namespace HamRadioLink
{
    // Spectre et waterfall des Xiegu à sortie I/Q (prise jack 3,5 mm stéréo « I/Q OUT ») : le signal I (voie gauche) et Q (voie droite) est lu sur une carte son
    // (entrée ligne), passe par une FFT, et alimente le même waterfall que les Icom (ScopeData). Le spectre est centré sur la fréquence affichée par le poste
    // (la fréquence lue par CAT) ; sa largeur est la fréquence d'échantillonnage de la carte (48 kHz : ±24 kHz, 96 kHz : ±48 kHz...), réglée dans le panneau de son de Windows.
    public static class IqSpectrum
    {
        // postes dont la documentation Xiegu décrit une sortie I/Q
        static readonly string[] rigs = { "g90", "x6100", "x6200" };   // G90 : « I/Q port » (Cheat Sheet V1.79) ; X6100 : « I/Q OUT » (manuel, menu RADIO SETTING 2 « IQ OUT EN »). X6200 : pas de sortie I/Q (revue QST 07/2025). X5105 : FI 70 MHz seulement ; X108G : aucune
        // largeur de bande de la sortie I/Q du poste : G90 48 kHz (±24 kHz), X6100 96 kHz (±48 kHz) ; une carte son réglée plus haut est coupée à cette largeur
        public static int SpanHz(string key) { string f = Radios.Fam(key); if (f == "x6200") { int s = Cfg.GetInt("iq." + key + ".span", 96000); return s == 48000 || s == 96000 || s == 192000 || s == 384000 ? s : 96000; } return f == "x6100" ? 96000 : 48000; }
        public static void SetSpan(string key, int hz) { Cfg.SetInt("iq." + key + ".span", hz); Cfg.Save(); }   // X6200 : 48 / 96 / 192 / 384 kHz (manuel Rev. 05 p. 29, réglage RF FFT SPAN) ; sortie I/Q non documentée, essai
        public static bool Supports(string key) { return key != null && Array.IndexOf(rigs, Radios.Fam(key)) >= 0; }

        static string K(string key, string n) { return "iq." + key + "." + n; }
        public static string CardId(string key) { return Cfg.Get(K(key, "carte"), ""); }
        public static string CardName(string key) { return Cfg.Get(K(key, "cartenom"), ""); }
        public static void SetCard(string key, string id, string name) { Cfg.Set(K(key, "carte"), id ?? ""); Cfg.Set(K(key, "cartenom"), name ?? ""); Cfg.Save(); }
        public static bool Mirror(string key) { return Cfg.GetBool(K(key, "miroir"), false); }
        public static void SetMirror(string key, bool v) { Cfg.SetBool(K(key, "miroir"), v); Cfg.Save(); }
        public static int GainDb(string key) { return Math.Max(-60, Math.Min(60, Cfg.GetInt(K(key, "gain"), 0))); }
        public static void SetGainDb(string key, int v) { Cfg.SetInt(K(key, "gain"), Math.Max(-60, Math.Min(60, v))); Cfg.Save(); }

        public static List<AudioEndpoints.Endpoint> Cards() { List<AudioEndpoints.Endpoint> l = new List<AudioEndpoints.Endpoint>(); try { foreach (AudioEndpoints.Endpoint e in AudioEndpoints.All()) if (e.Capture) l.Add(e); } catch { } return l; }

        static readonly Dictionary<string, Cap> caps = new Dictionary<string, Cap>();
        public static string Status(string key) { lock (caps) { Cap c; if (caps.TryGetValue(key, out c)) return c.Error; } return null; }
        public static int Rate(string key) { lock (caps) { Cap c; if (caps.TryGetValue(key, out c)) return c.Rate; } return 0; }
        public static string Describe(string key)
        {
            int r = Rate(key); string n = CardName(key); if (r <= 0) return ""; int sp = Math.Min(r, SpanHz(key));
            return "IQ « " + n + " » carte à " + (r / 1000.0).ToString("0.#", CultureInfo.InvariantCulture) + " kHz, spectre ±" + (sp / 2000.0).ToString("0.#", CultureInfo.InvariantCulture) + " kHz" + (r < SpanHz(key) ? " (réglez la carte à " + (SpanHz(key) / 1000) + " kHz dans Windows)" : "");
        }

        // appelé à chaque tick par l'élément d'affichage : (re)lance la capture si la carte a changé, met à jour la fréquence centrale
        public static void Tick(Rig r, ScopeData d)
        {
            if (r == null || r.Def == null) return; string key = r.Def.Key, id = CardId(key);
            lock (caps)
            {
                Cap c; caps.TryGetValue(key, out c);
                if (id.Length == 0) { if (c != null) { c.Stop(); caps.Remove(key); } return; }
                if (c != null && c.Id != id) { c.Stop(); caps.Remove(key); c = null; }
                if (c == null) { c = new Cap(key, id, d); caps[key] = c; c.Start(); }
                long fa = r.Connected ? r.GetL("fa") : 0; if (fa > 0) c.Center = fa;
                c.Mirror = Mirror(key); c.GainDb = GainDb(key);
            }
        }
        // essai : un signal I/Q synthétique (porteuse à +5 kHz) doit donner un pic à la bonne fréquence ; retourne "" si tout va bien
        public static string SelfTest(string key, int rate)
        {
            ScopeData d = new ScopeData(); Cap c = new Cap(key, "essai", d); c.SetRate(rate); c.Center = 7100000;
            for (int n = 0; n < 4096 * 3; n++) { double ph = 2 * Math.PI * 5000.0 * n / rate; c.Push((float)(0.5 * Math.Cos(ph)), (float)(0.5 * Math.Sin(ph))); }
            lock (d.Lk)
            {
                if (!d.Valid) return "aucun balayage"; int best = 0; for (int i = 0; i < d.Line.Length; i++) if (d.Line[i] > d.Line[best]) best = i;
                double f = d.Lo + (d.Hi - d.Lo) * (best + 0.5) / d.Line.Length, span = SpanHz(key);
                if (Math.Abs(f - 7105000) > 150) return "pic à " + f.ToString("0") + " Hz au lieu de 7105000";
                if (Math.Abs((d.Hi - d.Lo) - Math.Min(rate, span)) > 1) return "largeur " + (d.Hi - d.Lo);
            }
            return "";
        }
        public static void StopAll() { lock (caps) { foreach (Cap c in caps.Values) c.Stop(); caps.Clear(); } }

        sealed class Cap
        {
            static readonly Guid FloatFormat = new Guid("00000003-0000-0010-8000-00aa00389b71");
            public readonly string Key, Id; readonly ScopeData data; Thread th; volatile bool stop;
            public volatile string Error; public volatile int Rate; int SpanHz { get { return IqSpectrum.SpanHz(Key); } } public long Center = 14074000; public volatile bool Mirror; public volatile int GainDb;
            AudioRecorder.IAudioClient client; AudioRecorder.IAudioCaptureClient capture; int channels, bits; bool isFloat;
            const int N = 4096, Out = 1024;
            readonly float[] ri = new float[N], rq = new float[N], re = new float[N], im = new float[N], win = new float[N], cosT = new float[N / 2], sinT = new float[N / 2]; int fill; readonly float[] acc = new float[Out]; double sumW;
            public Cap(string key, string id, ScopeData d)
            {
                Key = key; Id = id; data = d;
                for (int i = 0; i < N; i++) { win[i] = (float)(0.5 - 0.5 * Math.Cos(2 * Math.PI * i / (N - 1))); sumW += win[i]; }
                for (int i = 0; i < N / 2; i++) { cosT[i] = (float)Math.Cos(-2 * Math.PI * i / N); sinT[i] = (float)Math.Sin(-2 * Math.PI * i / N); }
            }
            public void Start() { th = new Thread(Run) { IsBackground = true, Name = "IqCapture" }; th.Start(); }
            public void Stop() { stop = true; }
            void Run()
            {
                while (!stop)
                {
                    try { Open(); Error = null; while (!stop) { Pump(); Thread.Sleep(8); } }
                    catch (Exception ex) { Error = ex.Message; }
                    Close(); Rate = 0; for (int i = 0; i < 20 && !stop; i++) Thread.Sleep(100);
                }
                Close();
            }
            void Open()
            {
                string name; IntPtr p = AudioEndpoints.ActivateDevice(Id, typeof(AudioRecorder.IAudioClient).GUID, out name);
                try { client = (AudioRecorder.IAudioClient)Marshal.GetObjectForIUnknown(p); } finally { Marshal.Release(p); }
                IntPtr wf; Marshal.ThrowExceptionForHR(client.GetMixFormat(out wf));
                try
                {
                    int tag = Marshal.ReadInt16(wf, 0) & 0xFFFF; channels = Marshal.ReadInt16(wf, 2); int rate = Marshal.ReadInt32(wf, 4); bits = Marshal.ReadInt16(wf, 14); isFloat = tag == 3;
                    if (tag == 0xFFFE) { byte[] g = new byte[16]; Marshal.Copy(new IntPtr(wf.ToInt64() + 24), g, 0, 16); isFloat = new Guid(g) == FloatFormat; }
                    if (channels < 2) throw new System.IO.IOException("la carte son n'a qu'une voie : il faut une entrée stéréo (I sur la voie gauche, Q sur la voie droite)");
                    if (isFloat ? bits != 32 : (bits != 16 && bits != 24 && bits != 32)) throw new System.IO.IOException("format audio non pris en charge (" + bits + " bits)");
                    Marshal.ThrowExceptionForHR(client.Initialize(0, 0, 1000000, 0, wf, IntPtr.Zero)); Rate = rate;
                }
                finally { Marshal.FreeCoTaskMem(wf); }
                Guid iid = typeof(AudioRecorder.IAudioCaptureClient).GUID; IntPtr cp; Marshal.ThrowExceptionForHR(client.GetService(ref iid, out cp));
                try { capture = (AudioRecorder.IAudioCaptureClient)Marshal.GetObjectForIUnknown(cp); } finally { Marshal.Release(cp); }
                Marshal.ThrowExceptionForHR(client.Start()); fill = 0;
            }
            void Close()
            {
                try { if (client != null) client.Stop(); } catch { }
                if (capture != null) { try { Marshal.ReleaseComObject(capture); } catch { } capture = null; }
                if (client != null) { try { Marshal.ReleaseComObject(client); } catch { } client = null; }
            }
            byte[] buf = new byte[0];
            void Pump()
            {
                while (true)
                {
                    int n; Marshal.ThrowExceptionForHR(capture.GetNextPacketSize(out n)); if (n == 0) break;
                    IntPtr dat; int frames, flags; long pos, qpc; Marshal.ThrowExceptionForHR(capture.GetBuffer(out dat, out frames, out flags, out pos, out qpc));
                    try
                    {
                        int bps = bits / 8, align = bps * channels, size = frames * align; if (buf.Length < size) buf = new byte[size];
                        bool silent = (flags & 2) != 0; if (!silent) Marshal.Copy(dat, buf, 0, size);
                        for (int f = 0; f < frames; f++)
                        {
                            float a = silent ? 0 : Sample(f * align), b = silent ? 0 : Sample(f * align + bps);
                            Push(a, b);
                        }
                    }
                    finally { capture.ReleaseBuffer(frames); }
                }
            }
            public void Push(float a, float b)
            {
                ri[fill] = a; rq[fill] = b; fill++;
                if (fill == N) { Spectrum(); Array.Copy(ri, N / 2, ri, 0, N / 2); Array.Copy(rq, N / 2, rq, 0, N / 2); fill = N / 2; }   // recouvrement de 50 %
            }
            public void SetRate(int r) { Rate = r; }
            float Sample(int o)
            {
                if (isFloat) return BitConverter.ToSingle(buf, o);
                if (bits == 16) return BitConverter.ToInt16(buf, o) / 32768f;
                if (bits == 24) { int v = buf[o] | (buf[o + 1] << 8) | (buf[o + 2] << 16); if ((v & 0x800000) != 0) v |= unchecked((int)0xFF000000); return v / 8388608f; }
                return BitConverter.ToInt32(buf, o) / 2147483648f;
            }
            void Fft()
            {
                int j = 0;
                for (int i = 0; i < N - 1; i++)
                {
                    if (i < j) { float t = re[i]; re[i] = re[j]; re[j] = t; t = im[i]; im[i] = im[j]; im[j] = t; }
                    int m = N >> 1; while (m >= 1 && j >= m) { j -= m; m >>= 1; } j += m;
                }
                for (int len = 2; len <= N; len <<= 1)
                {
                    int half = len >> 1, step = N / len;
                    for (int i = 0; i < N; i += len)
                        for (int k = 0; k < half; k++)
                        {
                            float wr = cosT[k * step], wi = sinT[k * step]; int a = i + k, b = a + half;
                            float tr = re[b] * wr - im[b] * wi, ti = re[b] * wi + im[b] * wr; re[b] = re[a] - tr; im[b] = im[a] - ti; re[a] += tr; im[a] += ti;
                        }
                }
            }
            void Spectrum()
            {
                for (int i = 0; i < N; i++) { re[i] = ri[i] * win[i]; im[i] = rq[i] * win[i]; }
                Fft(); int rate0 = Rate; if (rate0 <= 0) return; double use = Math.Min(rate0, SpanHz);   // largeur affichée : celle de la sortie I/Q du poste
                byte[] line = new byte[Out]; double norm = sumW * sumW; int gain = GainDb; bool mir = Mirror; double binHz = rate0 / (double)N; int per = Math.Max(1, (int)Math.Round(use / binHz / Out));
                for (int o = 0; o < Out; o++)
                {
                    double fq = ((o + 0.5) / Out - 0.5) * use; int c0 = (int)Math.Round(fq / binHz); double best = 0;
                    for (int q = -per / 2; q <= per / 2; q++)
                    {
                        int bin = ((c0 + q) % N + N) % N; if (mir) bin = (N - bin) % N;
                        double p = (re[bin] * re[bin] + im[bin] * im[bin]) / norm; if (p > best) best = p;
                    }
                    double db = 10 * Math.Log10(best + 1e-18) + gain;   // dBFS
                    double v = (db + 110) / 85.0; line[o] = (byte)Math.Max(0, Math.Min(ScopeData.Full, v * ScopeData.Full));
                }
                long c = Center; data.CommitIq(line, c - use / 2.0, c + use / 2.0);
            }
        }
    }
}
