using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;

namespace HamRadioLink
{
    // Voix (2.39) : HamRadioLink dit à voix haute la fréquence, le mode, les réglages, les alertes… pour être utilisable sans regarder l'écran.
    // Désactivée par défaut ; tout se règle dans Paramètres > Voix. La phrase est fabriquée en mémoire par une voix déjà installée dans Windows, dans l'une des 20 langues de VoiceLang, ou, en français, à partir
    // des mots enregistrés par F5PBG, fournis avec le programme (2.44, voir VoiceWords), puis jouée par HamRadioLink sur la sortie choisie. Jamais sur la carte son d'émission d'un poste : la voix partirait sur l'air.
    public static class Voice
    {
        public const int Info = 0, Ask = 1, Alert = 2;      // annonce spontanée, réponse à une touche, alerte
        public static bool On { get { return Cfg.GetBool("voix.on", false); } }
        // une voix choisie par langue ; une voix enregistrée mot à mot n'existe qu'en français
        public static string IdKey { get { string c = VoiceLang.Code; return c == "fr" ? "voix.id" : "voix.id." + c; } }
        public static string VoiceId { get { string id = Cfg.Get(IdKey, ""); return VoiceLang.Code != "fr" ? id : VoiceWords.Is(id) || !Lacking ? VoiceWords.Real(id) : VoiceWords.First; } }
        // Windows n'a aucune voix française : la voix fournie avec le programme parle à sa place
        static volatile int french = -1; static bool Lacking { get { if (french < 0) try { french = Tokens("fr").Count; } catch { french = 0; } return french == 0; } }      // -1 : pas encore cherché
        public static bool NoWindows { set { noWindows = value; french = -1; spId = null; } } static bool noWindows;      // essais : un Windows sans aucune voix
        public static int Speed { get { return Math.Max(-8, Math.Min(8, Cfg.GetInt("voix.vitesse", 1))); } }
        public static int Volume { get { return Math.Max(5, Math.Min(100, Cfg.GetInt("voix.volume", 80))); } }
        public static string OutId { get { return Cfg.Get("voix.sortie", ""); } }
        // écoute au casque : le micro ne peut pas reprendre la voix, elle parle donc aussi pendant l'émission et avec le VOX
        public static bool Headset { get { return Cfg.GetBool("voix.casque", false); } }

        // Le poste émet (ou son VOX écoute le micro) : tenu à jour dix fois par seconde par VoiceWatch. La voix se tait, sauf au casque.
        public static volatile bool OnAir;
        public static bool Muted { get { return Hold || (OnAir && !Headset); } }
        public static volatile bool Hold;                             // l'opérateur donne un ordre parlé (VoiceCmd) : silence complet tant que le micro écoute
        // bip court : « le micro écoute, parlez ». Hors file d'attente ; jamais pendant une émission
        public static void Beep()
        {
            if (OnAir && !Headset) return; if (Sink != null) { Sink("(bip)", Ask); return; } string dev = OutId; float g = Volume / 100f; ThreadPool.QueueUserWorkItem(delegate { try { PlayWith(dev, bip, 22050, g, delegate { return OnAir && !Headset; }); } catch { } });
        }
        static readonly short[] bip = MakeBip(); static short[] MakeBip() { int n = 22050 * 70 / 1000; short[] s = new short[n]; for (int i = 0; i < n; i++) s[i] = (short)(5000 * Math.Sin(2 * Math.PI * 880 * i / 22050.0) * Math.Min(1, Math.Min(i, n - i) / 200.0)); return s; }

        // ------------------------------------------------------------ file d'attente
        class Msg { public string Text, Key; public int Prio, At; public bool Odd; }
        static readonly List<Msg> queue = new List<Msg>(); static readonly AutoResetEvent wake = new AutoResetEvent(false);
        static Thread th; static volatile bool cut; static volatile int nowPrio = -1; static string nowKey;
        public static volatile string Last = "";                      // dernière phrase dite, en français (touche « Répéter »), sauf celle de clé Place, qui dit seulement où l'on est
        public const string Place = "fenetre";
        public static volatile string Error;                          // dernier problème, montré dans Paramètres > Voix (null = tout va bien)
        public static volatile string Dropped;                        // dernière phrase abandonnée parce qu'elle avait trop attendu (journal, essais)
        public static Action<string, int> Sink;                       // essais automatiques : reçoit les phrases à la place du haut-parleur
        public delegate string PlayFn(string deviceId, short[] pcm, int rate, float gain, Func<bool> stop);
        static readonly string ToFile = Environment.GetEnvironmentVariable("HRL_VOIX");      // essais sur une copie : les phrases vont dans ce fichier, rien ne sort des haut-parleurs
        public static PlayFn PlayWith = ToFile != null ? delegate { return null; } : new PlayFn(Player.Play);
        public static int OpenMs, PlayedMs, CloseMs, Gaps;            // dernière lecture : sortie ouverte, phrase finie, sortie refermée, trous dans le son (journal, essais)
        static readonly int[] MaxAge = { 8000, 30000, 600000 };        // une annonce qui a trop attendu n'est plus dite ; une réponse demandée attend la fin d'une alerte ; une alerte attend la fin de l'émission

        // text : phrase française, traduite au moment où elle est dite. key : une annonce plus récente de même clé remplace celle qui attend (seule la dernière fréquence compte)
        static readonly Regex Ends = new Regex(@"([?!.])(\s*\.)+", RegexOptions.CultureInvariant);      // « Que faire ?. », « Titre. . » : les morceaux d'une phrase finissent chacun par un point
        // odd : cette fenêtre a trop de mots que la voix enregistrée n'a pas (Lacks) : la voix de Windows
        public static void Say(string text, int prio, string key, bool odd = false)
        {
            if (string.IsNullOrEmpty(text) || (!On && prio != Ask) || (prio != Alert && Muted)) return; Interlocked.Increment(ref Count); text = Ends.Replace(text, "$1"); Action<string, int> k = Sink; if (k != null) { if (key != Place) Last = text; k(VoiceLang.Say(text), prio); return; }
            lock (queue)
            {
                if (prio == Ask) queue.RemoveAll(delegate(Msg m) { return m.Prio != Alert; }); else if (key != null) queue.RemoveAll(delegate(Msg m) { return m.Key == key; });
                Msg n = new Msg(); n.Text = text; n.Key = key; n.Odd = odd; n.Prio = prio; n.At = Environment.TickCount; int i = 0; while (i < queue.Count && queue[i].Prio >= prio) i++; queue.Insert(i, n);
                if (queue.Count > 12) queue.RemoveRange(12, queue.Count - 12);
                if (nowPrio >= 0 && nowPrio < Alert && prio > Info) cut = true; if (!Muted) Talk(true);      // une réponse ou une alerte coupe la phrase en cours (jamais une alerte)
                if (th == null) { th = new Thread(Loop); th.IsBackground = true; th.Name = "Voix"; th.Priority = ThreadPriority.AboveNormal; th.SetApartmentState(ApartmentState.STA); th.Start(); }
            }
            wake.Set();
        }
        // vrai si la voix enregistrée ne sait pas dire au moins sept de ces phrases sur dix : la voix de Windows dit alors toute la fenêtre, plutôt que de changer de voix d'une phrase à l'autre
        public static bool Lacks(ICollection<string> phrases) { string id = VoiceId; if (!VoiceWords.Is(id)) return false; int ok = 0; foreach (string p in phrases) if (VoiceWords.Has(p, id)) ok++; return ok * 10 < phrases.Count * 7; }      // une voix enregistrée ne parle que français : rien à traduire, et elle a besoin des marques de VoiceNames.Own
        public static void Stop() { lock (queue) queue.Clear(); cut = true; }
        public static int Count;      // phrases demandées depuis le départ : a-t-on dit quelque chose entre-temps ?
        // l'opérateur vient d'appuyer sur une touche : ce qui se dit ne l'intéresse plus ; les alertes restent (most = Info : les réponses aussi)
        public static void Hush(int most = Ask) { lock (queue) { queue.RemoveAll(delegate(Msg m) { return m.Prio <= most; }); if (nowPrio >= 0 && nowPrio <= most) cut = true; } }
        // l'annonce de cette clé n'est plus vraie : elle s'arrête, ou n'est pas dite
        public static void Drop(string key) { lock (queue) { queue.RemoveAll(delegate(Msg m) { return m.Key == key; }); if (nowPrio >= 0 && nowKey == key) cut = true; } }
        public static bool Busy { get { lock (queue) return nowPrio >= 0 || queue.Count > 0; } }

        // HamRadioLink parle, ou va parler tout de suite : NVDA et JAWS se taisent (VoiceReaders), et tout autre programme peut le savoir par l'événement de Windows « HamRadioLink-parle », mis tant que c'est vrai (2.48 ; à ouvrir à chaque fois : il disparaît avec HamRadioLink). Toujours appelé file verrouillée
        internal static string Sign = "HamRadioLink-parle" + (ToFile != null ? "-essai" : ""); static bool talking; static EventWaitHandle sign;
        static void Talk(bool on) { if (on == talking) return; talking = on; VoiceReaders.Speaking(on); try { if (sign == null) sign = new EventWaitHandle(false, EventResetMode.ManualReset, Sign); if (on) sign.Set(); else sign.Reset(); } catch (Exception ex) { CatLog.Event("voix", Sign + " : " + ex.Message); } }

        static void Loop()
        {
            while (true)
            {
                int wait; lock (queue) wait = queue.Count > 0 ? 100 : Timeout.Infinite; wake.WaitOne(wait);      // une alerte attend la fin de l'émission ; sinon le fil dort
                while (true)
                {
                    Msg m = null; int now = Environment.TickCount; string late = null;
                    lock (queue)
                    {
                        queue.RemoveAll(delegate(Msg x) { int age = unchecked(now - x.At); if (age <= MaxAge[x.Prio]) return false; late += "non dite, a attendu " + age / 1000 + " s : " + x.Text + " "; return true; });
                        if (queue.Count > 0 && !Muted) { m = queue[0]; queue.RemoveAt(0); nowPrio = m.Prio; nowKey = m.Key; cut = false; } Talk(m != null);
                    }
                    if (late != null) { Dropped = late.TrimEnd(); CatLog.Event("voix", Dropped); } if (m == null) break;
                    try
                    {
                        Stopwatch sw = Stopwatch.StartNew(); int rate; string said = VoiceLang.Say(m.Text); bool odd = m.Odd && VoiceWords.Is(VoiceId) && !Lacking; short[] pcm = Make(VoiceLang.Code == "fr" ? m.Text : said, odd ? "" : VoiceId, Speed, out rate); if (m.Key != Place) Last = m.Text; if (pcm == null) continue;
                        long made = sw.ElapsedMilliseconds; OpenMs = Gaps = 0; if (ToFile != null) File.AppendAllText(ToFile, DateTime.Now.ToString("HH:mm:ss.fff") + "  " + said + "\r\n");
                        SetError(PlayWith(OutId, pcm, rate, Volume / 100f, delegate { return cut || Muted; })); CatLog.Event("voix", said + "  (prête en " + made + " ms, sortie ouverte en " + OpenMs + " ms, " + (pcm.Length / (double)rate).ToString("0.0") + " s" + (Gaps > 0 ? ", " + Gaps + " trous" : "") + (cut || Muted ? ", coupée" : "") + (odd ? ", voix de Windows : trop de mots de cette fenêtre ne sont pas enregistrés" : VoiceWords.Is(VoiceId) && VoiceWords.Missing != null ? ", " + (Lacking ? "non dit" : "voix de Windows") + " : « " + VoiceWords.Missing + " » n'est pas enregistré" : "") + ")");
                        if (m.Prio == Alert && Muted && !cut) lock (queue) queue.Insert(0, m);      // alerte coupée par l'émission : redite en entier après
                    }
                    catch (Exception ex) { SetError(Plain(ex)); }
                    finally { nowPrio = -1; }
                }
            }
        }
        static void SetError(string e) { if (e != Error) { Error = e; if (e != null) CatLog.Event("voix", e); } }

        // ------------------------------------------------------------ voix de Windows (SAPI) : les voix classiques et les plus récentes, dans la langue choisie seulement
        // Appels par réflexion et non par « dynamic » : première phrase prête en 0,35 s au lieu de 1 à 2 s, les suivantes en 10 ms (mesuré le 2026-12-26).
        public class Installed { public string Id, Name; }
        static readonly string[] Cats = { @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Speech_OneCore\Voices", @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Speech\Voices" };
        static object New(string progId) { Type t = Type.GetTypeFromProgID(progId); if (t == null) throw new IOException("la synthèse vocale de Windows est absente"); return Activator.CreateInstance(t); }
        static object Call(object o, string name, params object[] a) { return o.GetType().InvokeMember(name, BindingFlags.InvokeMethod, null, o, a); }
        static object Get(object o, string name) { return o.GetType().InvokeMember(name, BindingFlags.GetProperty, null, o, null); }
        static void Put(object o, string name, object v) { o.GetType().InvokeMember(name, v is ValueType ? BindingFlags.PutDispProperty : BindingFlags.PutRefDispProperty, null, o, new object[] { v }); }
        static string Attr(object token, string name) { try { return Call(token, "GetAttribute", name) as string; } catch { return null; } }
        static bool Speaks(string lang, int id)
        {   // « 40C », « 40C;C »… : langue principale 0x0C = français (France, Canada, Belgique, Suisse)
            foreach (string p in (lang ?? "").Split(';')) { int v; if (int.TryParse(p.Trim(), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out v) && (v & 0x3FF) == id) return true; }
            return false;
        }
        static List<object> Tokens(string code)
        {
            List<object> r = new List<object>(); int id = VoiceLang.Id(code); if (noWindows) return r;
            foreach (string cat in Cats)
            {
                object c = New("SAPI.SpObjectTokenCategory"), l; int n; try { Call(c, "SetId", cat, false); l = Call(c, "EnumerateTokens", "", ""); n = (int)Get(l, "Count"); } catch { continue; }      // catégorie absente de ce Windows
                for (int i = 0; i < n; i++) { object t = Call(l, "Item", i); if (Speaks(Attr(t, "Language"), id)) r.Add(t); }
            }
            return r;
        }
        // voix que l'on peut choisir dans la langue de la voix
        public static List<Installed> Voices()
        {
            List<Installed> r = new List<Installed>(); string code = VoiceLang.Code;
            try { foreach (object t in Tokens(code)) { Installed v = new Installed(); v.Id = (string)Get(t, "Id"); v.Name = Attr(t, "Name"); if (string.IsNullOrEmpty(v.Name)) v.Name = Call(t, "GetDescription", 0) as string ?? v.Id; r.Add(v); } }
            catch (Exception ex) { SetError(Plain(ex)); }
            if (code == "fr") { french = r.Count; r.AddRange(VoiceWords.List()); } return r;
        }
        public static string NoVoice { get { string c = VoiceLang.Code; return "aucune voix " + VoiceLang.Adj(c) + " dans Windows : Paramètres Windows > Heure et langue > Voix > Ajouter des voix (" + VoiceLang.Noun(c) + ")"; } }
        static string Plain(Exception ex) { return (ex is TargetInvocationException && ex.InnerException != null ? ex.InnerException : ex).Message; }

        [ThreadStatic] static object sp; [ThreadStatic] static string spId;      // voix en mémoire : langue et identifiant
        // phrase -> son 16 bits, mono, en mémoire : 22 kHz pour une voix de Windows, fréquence des enregistrements pour une voix enregistrée (null = texte vide)
        public static short[] Make(string text, string voiceId, int speed, out int rate)
        {
            rate = 22050; if (string.IsNullOrEmpty(text)) return null; if (VoiceWords.Is(voiceId)) { short[] w = VoiceWords.Make(text, voiceId, speed, out rate, Lacking); if (w != null) return w; rate = 22050; voiceId = ""; }      // un mot n'est pas enregistré : phrase entière par une voix de Windows ; s'il n'en a pas en français, la phrase sans ce mot
            if (text.IndexOf(VoiceLang.Mark) >= 0) text = VoiceLang.To("fr", text); if (sp == null) { sp = New("SAPI.SpVoice"); spId = null; } string code = VoiceLang.Code, id = code + voiceId;
            if (spId == null || spId != id)
            {
                List<object> l = Tokens(code); if (l.Count == 0) throw new IOException(NoVoice); object want = l[0]; string here = CultureInfo.CurrentUICulture.LCID.ToString("X");
                if (code != "fr") foreach (object t in l) if (Attr(t, "Language") == here) { want = t; break; }      // plusieurs pays pour une langue (anglais, portugais…) : d'abord celui de Windows
                foreach (object t in l) if ((string)Get(t, "Id") == voiceId) { want = t; break; } Put(sp, "Voice", want); spId = id;
            }
            object fm = New("SAPI.SpAudioFormat"), ms = New("SAPI.SpMemoryStream"); Put(fm, "Type", 22); Put(ms, "Format", fm); Put(sp, "AudioOutputStream", ms);      // 22 = 22 kHz 16 bits mono
            Put(sp, "Rate", speed); Put(sp, "Volume", 100); Call(sp, "Speak", text, 16);      // 16 : le texte n'est pas du XML
            byte[] b = (byte[])Call(ms, "GetData"); Marshal.ReleaseComObject(ms); Marshal.ReleaseComObject(fm);
            short[] s = new short[b.Length / 2]; Buffer.BlockCopy(b, 0, s, 0, s.Length * 2); return Trim(s, rate);
        }
        // silences retirés au début et à la fin (la réponse vient plus vite) ; 20 ms gardées au début, 60 ms à la fin
        static short[] Trim(short[] s, int rate)
        {
            int a = 0, z = s.Length - 1; while (a < s.Length && Math.Abs((int)s[a]) < 200) a++; while (z > a && Math.Abs((int)s[z]) < 200) z--; if (a >= s.Length) return s;
            a = Math.Max(0, a - rate / 50); z = Math.Min(s.Length - 1, z + rate * 6 / 100); short[] r = new short[z - a + 1]; Array.Copy(s, a, r, 0, r.Length); return r;
        }

        // ------------------------------------------------------------ sortie son : jamais une carte d'émission
        // cartes son d'émission connues (Paramètres > Cartes son, une par poste)
        public static bool IsTxCard(string id) { if (string.IsNullOrEmpty(id)) return false; foreach (KeyValuePair<string, string> kv in Cfg.WithPrefix("micro.carte")) if (kv.Value == id && !kv.Key.StartsWith("micro.cartenom")) return true; return false; }

        static class Player
        {
            // joue le son en entier ou jusqu'à ce que stop réponde vrai ; rend null, ou la raison d'un refus ou d'un échec
            public static string Play(string deviceId, short[] pcm, int rate, float gain, Func<bool> stop)
            {
                string id = deviceId.Length > 0 ? deviceId : AudioEndpoints.DefaultOutputId();
                if (IsTxCard(id)) return "la sortie choisie est la carte son d'émission d'un poste : la voix partirait sur l'air. Choisissez une autre sortie.";
                AudioRecorder.IAudioClient client = null; RigMonitor.IAudioRenderClient render = null; Stopwatch sw = Stopwatch.StartNew();
                try
                {
                    string name; IntPtr p = deviceId.Length > 0 ? AudioEndpoints.ActivateDevice(deviceId, typeof(AudioRecorder.IAudioClient).GUID, out name) : AudioEndpoints.ActivateDefaultOutput(typeof(AudioRecorder.IAudioClient).GUID, out name);
                    try { client = (AudioRecorder.IAudioClient)Marshal.GetObjectForIUnknown(p); } finally { Marshal.Release(p); }
                    IntPtr wf; Marshal.ThrowExceptionForHR(client.GetMixFormat(out wf)); int ch, sr, bits; bool flt;
                    try
                    {
                        int tag = Marshal.ReadInt16(wf, 0) & 0xFFFF; ch = Marshal.ReadInt16(wf, 2); sr = Marshal.ReadInt32(wf, 4); bits = Marshal.ReadInt16(wf, 14); flt = tag == 3;
                        if (tag == 0xFFFE) { byte[] g = new byte[16]; Marshal.Copy(new IntPtr(wf.ToInt64() + 24), g, 0, 16); flt = new Guid(g) == new Guid("00000003-0000-0010-8000-00aa00389b71"); }
                        if (ch < 1 || sr < 8000 || (flt ? bits != 32 : bits != 16 && bits != 24 && bits != 32)) return "format audio non pris en charge (" + bits + " bits, " + sr + " Hz)";
                        // partagé, une seconde de son d'avance : la phrase reste continue quand le PC est très chargé (diffusion vidéo, décodage FT8…) ; une coupure arrête la sortie d'un coup, sans attendre la fin de cette réserve
                        Marshal.ThrowExceptionForHR(client.Initialize(0, 0, 10000000, 0, wf, IntPtr.Zero));
                    }
                    finally { Marshal.FreeCoTaskMem(wf); }
                    Guid iid = typeof(RigMonitor.IAudioRenderClient).GUID; IntPtr r; Marshal.ThrowExceptionForHR(client.GetService(ref iid, out r));
                    try { render = (RigMonitor.IAudioRenderClient)Marshal.GetObjectForIUnknown(r); } finally { Marshal.Release(r); }
                    int size; Marshal.ThrowExceptionForHR(client.GetBufferSize(out size)); int bpp = bits / 8; float[] of = flt ? new float[size * ch] : null; byte[] ob = flt ? null : new byte[size * bpp * ch];
                    long total = (long)pcm.Length * sr / rate, done = -(sr / 25), limit = sw.ElapsedMilliseconds + pcm.Length * 1000L / rate + 10000; double step = rate / (double)sr; bool started = false;      // 40 ms de silence d'abord : la première syllabe n'est pas mangée par l'ouverture de la sortie
                    while (!stop())
                    {
                        int pad; Marshal.ThrowExceptionForHR(client.GetCurrentPadding(out pad)); if (pad == 0 && started) { if (done >= total) break; Gaps++; }
                        if (sw.ElapsedMilliseconds > limit) return "la sortie son ne répond plus";
                        int todo = (int)Math.Min(size - pad, total - done);
                        if (todo > 0)
                        {
                            IntPtr buf; Marshal.ThrowExceptionForHR(render.GetBuffer(todo, out buf)); int k = 0;
                            for (int i = 0; i < todo; i++, done++)
                            {
                                double v = 0; if (done >= 0) { double t = done * step; int j = (int)t; double f = t - j; if (j < pcm.Length) v = (pcm[j] * (1 - f) + (j + 1 < pcm.Length ? pcm[j + 1] : 0) * f) / 32768.0 * gain; }
                                if (flt) for (int c = 0; c < ch; c++) of[k++] = (float)v;
                                else { int s = (int)Math.Round(v * (bpp == 2 ? 32767 : bpp == 3 ? 8388607 : 2147483647.0)); for (int c = 0; c < ch; c++) for (int q = 0; q < bpp; q++) ob[k++] = (byte)(s >> (8 * q)); }
                            }
                            if (flt) Marshal.Copy(of, 0, buf, k); else Marshal.Copy(ob, 0, buf, k); Marshal.ThrowExceptionForHR(render.ReleaseBuffer(todo, 0)); if (!started) { Marshal.ThrowExceptionForHR(client.Start()); started = true; OpenMs = (int)sw.ElapsedMilliseconds; }
                        }
                        Thread.Sleep(10);
                    }
                    PlayedMs = (int)sw.ElapsedMilliseconds;
                    return null;
                }
                catch (Exception ex) { return "sortie son impossible : " + ex.Message; }
                finally { if (client != null) { try { client.Stop(); } catch { } } if (render != null) Marshal.ReleaseComObject(render); if (client != null) Marshal.ReleaseComObject(client); CloseMs = (int)sw.ElapsedMilliseconds; }
            }
        }
        // essais automatiques : joue un son donné sur une sortie (silence, volume nul)
        public static string TestPlay(string deviceId, short[] pcm, int rate, float gain, Func<bool> stop = null) { return Player.Play(deviceId, pcm, rate, gain, stop ?? delegate { return false; }); }
    }
}
