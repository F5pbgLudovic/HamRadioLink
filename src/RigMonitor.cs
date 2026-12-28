using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace HamRadioLink
{
    // Écoute du poste sur le PC (clic droit sur Mute TX) : le son de l'entrée de la carte son du poste (celle choisie au
    // clic droit sur REC) est rejoué sur la sortie par défaut de Windows (haut-parleurs), en WASAPI partagé, avec peu de
    // retard (50 à 120 ms). Muted : la carte reste ouverte mais rien n'est joué (Mute TX actif, émission), pour repartir
    // tout de suite.
    public class RigMonitor
    {
        const int AUDCLNT_SHAREMODE_SHARED = 0, AUDCLNT_BUFFERFLAGS_SILENT = 2;
        const long BufferHns = 1000000;   // 100 ms de tampon de chaque côté
        static readonly Guid FloatFormat = new Guid("00000003-0000-0010-8000-00aa00389b71");

        public readonly string CaptureId;
        // Micro du PC vers le poste (1.51) : sortie choisie (carte son d'émission du poste) au lieu de la sortie par défaut,
        // son brut (ni notch ni DNR) et retard plus court.
        public readonly string OutputId;
        readonly bool raw;
        readonly string label;
        public volatile bool Muted;
        // « Volume TX sur PC » (1.45) : seulement le son rejoué dans les haut-parleurs. REC, la diversité et les décodeurs
        // ouvrent leur propre capture de la carte : ce volume, même à 0, ne leur enlève rien.
        public volatile float Gain = 1f;
        public volatile bool TxMute; float txg = 1f;   // coupure de l'écoute pendant l'émission (rampe de ~10 ms)
        public volatile float Boost = 1f;   // ampli BF (0 à +100 dB, réglage au clic droit sur le volume) ; limiteur doux au-delà de 0,8
        public readonly Recent Squash = new Recent(4000); int loud, heard;      // part du son écrasée par ce limiteur, mesurée chaque seconde (%)
        // Problème d'ouverture ou de lecture (appelé depuis le fil audio, une fois par message différent) ; null = tout va bien.
        public event Action<string> Problem;
        public string CardName { get; private set; }
        public string OutputName { get; private set; }
        // Télécommande Android : « Tap » reçoit le son capturé (mono, fréquence d'entrée ; rien tant que Muted est vrai) ; mode « source poussée » (captureId null) :
        // le son vient de Feed (réseau, PCM 16 bits mono, 16 kHz ou feedRate) au lieu d'une carte son.
        public Action<float[], int, int> Tap;
        readonly bool feed, ear; readonly int feedRate = 16000;
        readonly System.Collections.Concurrent.ConcurrentQueue<short[]> feedQ = new System.Collections.Concurrent.ConcurrentQueue<short[]>();
        float[] tapBuf = new float[0], lr = new float[0];
        public void Feed(short[] pcm) { if (!feed || Muted || pcm == null || feedQ.Count > 100) return; feedQ.Enqueue(pcm); }
        // Son reçu par le réseau (2.49) : réserve de « ahead » ms contre ses retards, sur la sortie choisie (null = celle de Windows), avec l'égaliseur de la réception.
        volatile SoundReserve reserve; volatile int ahead; public SoundReserve Reserve { get { return reserve; } }
        public int Ahead { set { ahead = value; SoundReserve r = reserve; if (r != null) r.Want = value; } }
        public event Action<int> Cut;                  // coupure du son reçu (durée du silence, ms), appelé depuis le fil audio
        public readonly Recent Late = new Recent(2000);      // retards de ce fil (ms) : c'est alors le PC qui était occupé, pas le réseau
        public readonly Recent Level = new Recent(500);      // niveau du son (0 à 100), après l'égaliseur et avant le volume
        public string Fault { get { return lastProblem; } }      // "" = la carte son marche
        readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
        public static RigMonitor Net(string outputId, int rate, int ahead, string label) { return new RigMonitor(null, outputId, false, false, label, true, rate, ahead, null); }
        // Micro écouté par le programme seul (2.49) : chaque bloc va à « tap » ; aucune sortie n'est ouverte, rien n'est rejoué.
        public static RigMonitor Ear(string captureId, string label, Action<float[], int, int> tap) { return new RigMonitor(captureId, null, false, true, label, false, 0, 0, tap); }

        readonly Thread thread;
        volatile bool stopping;
        volatile string lastProblem = "";

        AudioRecorder.IAudioClient inClient, outClient;
        AudioRecorder.IAudioCaptureClient capture;
        IAudioRenderClient render;
        Fmt inFmt, outFmt;
        int outBuffer;

        // Son en attente, stéréo à la fréquence de la sortie.
        float[] ring = new float[0];
        int head, count;          // en trames (2 valeurs)
        bool waiting = true;      // après un manque de son : on attend un petit matelas avant de rejouer
        double step, t, lastL, lastR;
        bool haveLast;
        byte[] inBytes = new byte[0], outBytes = new byte[0];
        // DNR du poste (1.48) : même type et même niveau que celui du WebSDR, si la case du menu DNR le demande.
        readonly NoiseReducer nr = new NoiseReducer();
        readonly RigNotch nf = new RigNotch();   // notch du poste (1.50), avant le DNR comme sur la page
        float[] mono = new float[0];
        FxChain fx;

        struct Fmt { public int Rate, Channels, Bits; public bool Float; public int Align { get { return Bits / 8 * Channels; } } }

        public RigMonitor(string captureId, bool muted) : this(captureId, null, muted, false, "Écoute du poste") { }

        public RigMonitor(string captureId, string outputId, bool muted, bool raw, string label) : this(captureId, outputId, muted, raw, label, false, 0, 0, null) { }
        RigMonitor(string captureId, string outputId, bool muted, bool raw, string label, bool net, int rate, int ahead, Action<float[], int, int> tap)
        {
            CaptureId = captureId; feed = captureId == null && (outputId != null || net);
            OutputId = outputId;
            this.raw = raw;
            this.label = label;
            Muted = muted;
            if (net) { feedRate = rate; this.ahead = ahead; }
            if (tap != null) { Tap = tap; ear = true; }
            thread = new Thread(Run);
            thread.IsBackground = true;
            thread.Name = label;
            thread.Priority = ThreadPriority.AboveNormal;      // peu de travail, mais à l'heure : l'affichage ne doit pas le retarder
            thread.Start();
        }

        public void Stop()
        {
            stopping = true;
            thread.Join(3000);
        }

        void Run()
        {
            long last = clock.ElapsedMilliseconds;
            while (!stopping)
            {
                if (feed ? outClient == null : inClient == null)
                {
                    try { Open(); Report(null); }
                    catch (Exception ex) { Report(ex.Message); Close(); Sleep(1000); continue; }
                    last = clock.ElapsedMilliseconds;
                }
                try { Pump(); }
                catch (Exception ex) { Report(ex.Message); Close(); Sleep(500); continue; }
                Thread.Sleep(5);
                long now = clock.ElapsedMilliseconds; Late.Add((int)(now - last)); last = now;
            }
            Close();
        }

        void Sleep(int ms) { for (int i = 0; i < ms / 50 && !stopping; i++) Thread.Sleep(50); }

        void Report(string message)
        {
            if ((message ?? "") == lastProblem) return;
            lastProblem = message ?? "";
            Action<string> h = Problem;
            if (h != null) h(message);
        }

        internal static Func<string, bool, AudioRecorder.IAudioClient> Fake;      // essais : cartes son simulées (identifiant, entrée ou sortie)
        static AudioRecorder.IAudioClient Activate(string id, bool input, out string name)
        {
            if (Fake != null) { name = id ?? "essai"; return Fake(id, input); }
            IntPtr p = id == null ? AudioEndpoints.ActivateDefaultOutput(typeof(AudioRecorder.IAudioClient).GUID, out name)
                : AudioEndpoints.ActivateDevice(id, typeof(AudioRecorder.IAudioClient).GUID, out name);
            try { return (AudioRecorder.IAudioClient)Marshal.GetObjectForIUnknown(p); }
            finally { Marshal.Release(p); }
        }

        static Fmt Init(AudioRecorder.IAudioClient c, long hns)
        {
            IntPtr wf;
            Marshal.ThrowExceptionForHR(c.GetMixFormat(out wf));
            try
            {
                Fmt f = new Fmt();
                int tag = Marshal.ReadInt16(wf, 0) & 0xFFFF;
                f.Channels = Marshal.ReadInt16(wf, 2);
                f.Rate = Marshal.ReadInt32(wf, 4);
                f.Bits = Marshal.ReadInt16(wf, 14);
                f.Float = tag == 3;
                if (tag == 0xFFFE)
                {
                    byte[] g = new byte[16];
                    Marshal.Copy(new IntPtr(wf.ToInt64() + 24), g, 0, 16);
                    f.Float = new Guid(g) == FloatFormat;
                }
                if (f.Channels < 1 || f.Rate < 8000 || (f.Float ? f.Bits != 32 : f.Bits != 16 && f.Bits != 24 && f.Bits != 32))
                    throw new IOException(Lang.F("format audio non pris en charge ({0} bits, {1} Hz)", "unsupported audio format ({0} bits, {1} Hz)", f.Bits, f.Rate));
                Marshal.ThrowExceptionForHR(c.Initialize(AUDCLNT_SHAREMODE_SHARED, 0, hns, 0, wf, IntPtr.Zero));
                return f;
            }
            finally { Marshal.FreeCoTaskMem(wf); }
        }

        static T Service<T>(AudioRecorder.IAudioClient c)
        {
            Guid iid = typeof(T).GUID;
            IntPtr p;
            Marshal.ThrowExceptionForHR(c.GetService(ref iid, out p));
            try { return (T)Marshal.GetObjectForIUnknown(p); }
            finally { Marshal.Release(p); }
        }

        void Open()
        {
            string name;
            if (feed) { CardName = "réseau"; inFmt = new Fmt { Rate = feedRate, Channels = 1, Bits = 16 }; }
            else
            {
                inClient = Activate(CaptureId, true, out name);
                CardName = name ?? "?";
                inFmt = Init(inClient, BufferHns);
                capture = Service<AudioRecorder.IAudioCaptureClient>(inClient);
            }
            if (ear)
            {
                Marshal.ThrowExceptionForHR(inClient.Start());
                CatLog.Event("micro", label + " : « " + CardName + " » (" + inFmt.Rate + " Hz)");
                return;
            }
            outClient = Activate(OutputId, false, out name);
            OutputName = name ?? "?";
            outFmt = Init(outClient, ahead > 0 ? 2 * BufferHns : BufferHns);
            render = Service<IAudioRenderClient>(outClient);
            Marshal.ThrowExceptionForHR(outClient.GetBufferSize(out outBuffer));
            if (ahead > 0) reserve = new SoundReserve(inFmt.Rate, outFmt.Rate, ahead, reserve);
            ring = new float[outFmt.Rate * 2];   // 1 s au plus
            head = count = 0;
            waiting = true;
            step = (double)inFmt.Rate / outFmt.Rate;
            t = 0;
            haveLast = false;
            if (inClient != null) Marshal.ThrowExceptionForHR(inClient.Start());
            Marshal.ThrowExceptionForHR(outClient.Start());
            CatLog.Event("micro", label + " : « " + CardName + " » (" + inFmt.Rate + " Hz) rejouée sur « " + OutputName + " » (" + outFmt.Rate + " Hz, " + outFmt.Channels + " voies)");
        }

        void Close()
        {
            if (inClient != null) { try { inClient.Stop(); } catch { } }
            if (outClient != null) { try { outClient.Stop(); } catch { } }
            Free(capture); Free(render); Free(inClient); Free(outClient); capture = null; render = null; inClient = outClient = null;
        }
        static void Free(object o) { if (o != null && Marshal.IsComObject(o)) Marshal.ReleaseComObject(o); }

        void Pump()
        {
            if (feed)
            {
                short[] s;
                while (feedQ.TryDequeue(out s))
                {
                    if (Muted) continue;
                    int size = s.Length * 2; if (inBytes.Length < size) inBytes = new byte[size];
                    Buffer.BlockCopy(s, 0, inBytes, 0, size); Mix(s.Length, false);
                }
            }
            // Entrée : tout ce que la carte a donné, rééchantillonné à la fréquence de la sortie.
            else while (true)
            {
                int n;
                Marshal.ThrowExceptionForHR(capture.GetNextPacketSize(out n));
                if (n == 0) break;
                IntPtr data;
                int frames, flags;
                long pos, qpc;
                Marshal.ThrowExceptionForHR(capture.GetBuffer(out data, out frames, out flags, out pos, out qpc));
                try { if (!Muted) Take(data, frames, (flags & AUDCLNT_BUFFERFLAGS_SILENT) != 0); }
                finally { capture.ReleaseBuffer(frames); }
            }
            if (ear) return;
            if (Muted) { count = 0; waiting = true; if (reserve != null) reserve.Clear(); return; }
            Play();
        }

        // Sortie : le son en attente est donné aux haut-parleurs, autant qu'ils en acceptent.
        void Play()
        {
            int rate = outFmt.Rate, padding;
            Marshal.ThrowExceptionForHR(outClient.GetCurrentPadding(out padding));
            SoundReserve sr = reserve;
            if (sr != null)
            {   // son du réseau : la réserve décide ; la carte n'en tient jamais plus de 120 ms, pour que le bouton de volume réponde vite
                int room = Math.Min(outBuffer, rate * 12 / 100) - padding, cuts = sr.Cuts; if (room <= 0) return; if (lr.Length < room * 2) lr = new float[room * 2];
                int n = sr.Give(lr, room, padding, clock.ElapsedMilliseconds); if (n > 0) Push(n);
                if (sr.Cuts != cuts) { Action<int> h = Cut; if (h != null) h(sr.Silence); }
                return;
            }
            // Retard limité : au-delà de 120 ms en attente, on saute pour revenir à 50 ms (micro : 60 ms, retour à 25 ms).
            if (raw) { if (count > rate * 6 / 100) Drop(count - rate * 25 / 1000); }
            else if (count > rate * 12 / 100) Drop(count - rate * 5 / 100);

            if (waiting)
            {
                if (count < rate * (raw ? 15 : 30) / 1000) return;   // matelas de 30 ms (micro : 15 ms) avant de (re)commencer
                waiting = false;
            }
            int free = outBuffer - padding, todo = Math.Min(free, count);
            if (count == 0 && padding == 0) { waiting = true; return; }
            if (todo <= 0) return;
            if (lr.Length < todo * 2) lr = new float[todo * 2];
            for (int i = 0; i < todo; i++) { int k = (head + i) % (ring.Length / 2) * 2; lr[i * 2] = ring[k]; lr[i * 2 + 1] = ring[k + 1]; }
            Push(todo);
            Drop(todo);
        }

        // Les todo premières trames de lr : volume, coupure pendant l'émission, ampli BF, puis la carte son dans son format.
        void Push(int todo)
        {
            IntPtr buf;
            Marshal.ThrowExceptionForHR(render.GetBuffer(todo, out buf));
            int size = todo * outFmt.Align;
            if (outBytes.Length < size) outBytes = new byte[size];
            int o = 0, bytes = outFmt.Bits / 8;
            float g = Gain, bst = Boost; bool lim = bst > 1.001f; g *= bst;
            for (int i = 0; i < todo; i++)
            {
                float tt = TxMute ? 0f : 1f; if (txg != tt) txg += Math.Max(-0.002f, Math.Min(0.002f, tt - txg));
                float l = lr[i * 2] * g * txg, r = lr[i * 2 + 1] * g * txg;
                if (lim) { if (Math.Max(Math.Abs(l), Math.Abs(r)) > 0.8f) loud++; l = SoftLimit(l); r = SoftLimit(r); }
                for (int c = 0; c < outFmt.Channels; c++)
                {
                    float v = outFmt.Channels == 1 ? (l + r) * 0.5f : c % 2 == 0 ? l : r;
                    Put(v, o, bytes);
                    o += bytes;
                }
            }
            if (lim && (heard += todo) >= outFmt.Rate) { Squash.Add((int)(100L * loud / heard)); loud = heard = 0; }
            Marshal.Copy(outBytes, 0, buf, size);
            Marshal.ThrowExceptionForHR(render.ReleaseBuffer(todo, 0));
        }

        // limiteur doux : linéaire jusqu'à 0,8 puis courbe qui tend vers 1 (pas d'écrêtage dur après l'ampli)
        static float SoftLimit(float v)
        {
            float a = Math.Abs(v); if (a <= 0.8f) return v;
            float o = 0.8f + 0.2f * (float)Math.Tanh((a - 0.8f) / 0.2f); return v < 0 ? -o : o;
        }

        void Drop(int frames)
        {
            frames = Math.Min(frames, count);
            head = (head + frames) % (ring.Length / 2);
            count -= frames;
        }

        void Put(float v, int o, int bytes)
        {
            if (outFmt.Float) { byte[] b = BitConverter.GetBytes(v); Buffer.BlockCopy(b, 0, outBytes, o, 4); return; }
            double d = Math.Max(-1.0, Math.Min(1.0, v));
            if (bytes == 2) { int s = (int)Math.Round(d * 32767); outBytes[o] = (byte)s; outBytes[o + 1] = (byte)(s >> 8); }
            else if (bytes == 3) { int s = (int)Math.Round(d * 8388607); outBytes[o] = (byte)s; outBytes[o + 1] = (byte)(s >> 8); outBytes[o + 2] = (byte)(s >> 16); }
            else { int s = (int)Math.Round(d * 2147483647.0); outBytes[o] = (byte)s; outBytes[o + 1] = (byte)(s >> 8); outBytes[o + 2] = (byte)(s >> 16); outBytes[o + 3] = (byte)(s >> 24); }
        }

        void Take(IntPtr data, int frames, bool silent)
        {
            int size = frames * inFmt.Align;
            if (!silent)
            {
                if (inBytes.Length < size) inBytes = new byte[size];
                Marshal.Copy(data, inBytes, 0, size);
            }
            Mix(frames, silent);
        }

        // Son de inBytes (au format de l'entrée) : traitements, puis Tap et la sortie.
        void Mix(int frames, bool silent)
        {
            int bytes = inFmt.Bits / 8, align = inFmt.Align; SoundReserve sr = reserve; double top = 0;
            // Notch (1.50) et DNR : le son du poste (mono, moyenne des voies) passe par le notch puis le réducteur de bruit, puis va
            // dans les deux voies.
            bool notchOn = !raw && RigNotch.Active, dnr = !raw && NoiseReducer.Active || notchOn;
            if (dnr)
            {
                if (mono.Length < frames) mono = new float[frames];
                for (int i = 0; i < frames; i++)
                    mono[i] = silent ? 0f : (float)(inFmt.Channels > 1 ? (Sample(i * align, bytes) + Sample(i * align + bytes, bytes)) * 0.5 : Sample(i * align, bytes));
                nf.Process(inFmt.Rate, mono, frames);
                nr.Process(inFmt.Rate, mono, frames);
            }
            int cap = ring.Length / 2; bool fxOn = FxCfg.Active(raw);   // égaliseur 10 bandes (+ compresseur à l'émission) : micro = émission, écoute du poste = réception
            if (fx == null) fx = new FxChain(raw);
            Action<float[], int, int> tap = Tap; if (tap != null && tapBuf.Length < frames) tapBuf = new float[frames];
            for (int i = 0; i < frames; i++)
            {
                double l = 0, r = 0;
                if (!silent)
                {
                    l = Sample(i * align, bytes);
                    r = inFmt.Channels > 1 ? Sample(i * align + bytes, bytes) : l;
                }
                if (dnr) { l = mono[i]; r = l; }
                if (fxOn) fx.Process(inFmt.Rate, ref l, ref r);
                double lv = Math.Max(Math.Abs(l), Math.Abs(r)); if (lv > top) top = lv;
                if (tap != null) tapBuf[i] = (float)((l + r) * 0.5);
                if (ear) continue;
                if (sr != null) { sr.Put(l, r); continue; }
                if (!haveLast) { lastL = l; lastR = r; haveLast = true; }
                while (t < 1.0)
                {
                    if (count == cap) Drop(1);
                    int k = (head + count) % cap * 2;
                    ring[k] = (float)(lastL + (l - lastL) * t);
                    ring[k + 1] = (float)(lastR + (r - lastR) * t);
                    count++;
                    t += step;
                }
                t -= 1.0;
                lastL = l;
                lastR = r;
            }
            Level.Add((int)(Math.Min(1, top) * 100 + 0.5)); if (tap != null) { try { tap(tapBuf, frames, inFmt.Rate); } catch { } }
        }

        double Sample(int o, int bytes)
        {
            if (inFmt.Float) return BitConverter.ToSingle(inBytes, o);
            if (bytes == 2) return BitConverter.ToInt16(inBytes, o) / 32768.0;
            if (bytes == 3) return ((inBytes[o] << 8 | inBytes[o + 1] << 16 | inBytes[o + 2] << 24) >> 8) / 8388608.0;
            return BitConverter.ToInt32(inBytes, o) / 2147483648.0;
        }

        [ComImport, Guid("F294ACFC-3146-4483-A7BF-ADDCA7C260E2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        internal interface IAudioRenderClient
        {
            [PreserveSig] int GetBuffer(int frames, out IntPtr data);
            [PreserveSig] int ReleaseBuffer(int frames, int flags);
        }
    }
}
