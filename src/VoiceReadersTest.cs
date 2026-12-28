using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace HamRadioLink
{
    // Essai du silence de NVDA et de JAWS, et de l'événement « HamRadioLink-parle » (HRL_ONLY=voixn). Aucun vrai lecteur d'écran n'est appelé : un faux NVDA écoute sur une porte qui porte le numéro de l'essai, avec le même contrat (interface, ordre des fonctions, réponse de 4 octets), et JAWS est un objet compteur.
    internal static class VoiceReadersTest
    {
        public class Jaws { public static int Stops; public bool StopSpeech() { Interlocked.Increment(ref Stops); return true; } }
        delegate void Served(IntPtr msg);
        [DllImport("rpcrt4.dll", CharSet = CharSet.Unicode)] static extern int RpcServerUseProtseqEpW(string prot, int max, string door, IntPtr sd); [DllImport("rpcrt4.dll")] static extern int RpcServerRegisterIf2(IntPtr face, IntPtr type, IntPtr epv, int flags, int max, int size, IntPtr check); [DllImport("rpcrt4.dll")] static extern int RpcServerUnregisterIf(IntPtr face, IntPtr type, int wait); [DllImport("rpcrt4.dll")] static extern int I_RpcGetBuffer(IntPtr msg);
        static readonly int[] calls = new int[4]; static int answer; static Served[] keep;
        static void Serve(IntPtr p)
        {
            VoiceReaders.Msg m = (VoiceReaders.Msg)Marshal.PtrToStructure(p, typeof(VoiceReaders.Msg)); Interlocked.Increment(ref calls[m.Proc & 3]); m.Length = 4; Marshal.StructureToPtr(m, p, false); if (I_RpcGetBuffer(p) != 0) return; m = (VoiceReaders.Msg)Marshal.PtrToStructure(p, typeof(VoiceReaders.Msg)); Marshal.WriteInt32(m.Buffer, answer);
        }
        static IntPtr Open(string door)
        {
            Served s = Serve; keep = new Served[] { s }; IntPtr fn = Marshal.GetFunctionPointerForDelegate(s), list = Marshal.AllocHGlobal(4 * IntPtr.Size), table = Marshal.AllocHGlobal(3 * IntPtr.Size); for (int i = 0; i < 4; i++) Marshal.WriteIntPtr(list, i * IntPtr.Size, fn); Marshal.WriteIntPtr(table, 0, IntPtr.Zero); Marshal.WriteInt32(table, 0, 4); Marshal.WriteIntPtr(table, IntPtr.Size, list); Marshal.WriteIntPtr(table, 2 * IntPtr.Size, IntPtr.Zero);
            VoiceReaders.Face f = VoiceReaders.Speaker(); f.Dispatch = table; IntPtr p = Marshal.AllocHGlobal(Marshal.SizeOf(f)); Marshal.StructureToPtr(f, p, false); int a = RpcServerUseProtseqEpW("ncalrpc", 10, door, IntPtr.Zero), b = a != 0 ? a : RpcServerRegisterIf2(p, IntPtr.Zero, IntPtr.Zero, 0x11, 1234, -1, IntPtr.Zero); return b == 0 ? p : IntPtr.Zero;
        }
        static bool Until(Func<bool> ok, int ms) { int t0 = Environment.TickCount; while (!ok()) { if (unchecked(Environment.TickCount - t0) > ms) return false; Thread.Sleep(5); } return true; }

        public static void Run(Action<bool, string> check, Action<string> info)
        {
            int id = Process.GetCurrentProcess().Id; string door = "HamRadioLink-essai-" + id; Voice.PlayFn real = Voice.PlayWith; int length = 700; string playing = null; List<string> ends = new List<string>(); Voice.Sign = "HamRadioLink-parle-essai-" + id;
            Voice.PlayWith = delegate(string dev, short[] pcm, int rate, float gain, Func<bool> stop) { string t = Voice.Last; Volatile.Write(ref playing, t); for (int i = 0; i < length / 10; i++) { if (stop()) break; Thread.Sleep(10); } lock (ends) ends.Add(t); Volatile.Write(ref playing, null); return null; };
            Func<string, bool> starts = delegate(string t) { return Until(delegate { return Volatile.Read(ref playing) == t; }, 15000); }; Func<bool> done = delegate { return Until(delegate { return !Voice.Busy; }, 15000); };
            Cfg.SetBool("voix.on", true); Cfg.SetBool("voix.casque", false); Cfg.SetBool(VoiceReaders.Key, true); Voice.OnAir = false; VoiceReaders.Door = door; bool on = true; VoiceReaders.Found = delegate(string c, string t) { return on && (c == "JFWUI2" ? t == null : c == "wxWindowClassNR" && t == "NVDA"); }; VoiceReaders.Api = delegate { return new Jaws(); }; VoiceReaders.Fresh = true;
            try
            {
                check(System.Text.RegularExpressions.Regex.IsMatch(VoiceReaders.Here(), @"^NvdaCtlr\.\d+\.\w+"), "lecteurs d'écran : porte de NVDA mal formée : " + VoiceReaders.Here());
                Stopwatch q = Stopwatch.StartNew(); int none = VoiceReaders.Nvda(2); check(none != 0 && q.ElapsedMilliseconds < 1500, "lecteurs d'écran : sans NVDA, l'appel rend " + none + " en " + q.ElapsedMilliseconds + " ms");
                IntPtr face = Open(door); check(face != IntPtr.Zero, "lecteurs d'écran : le faux NVDA n'a pas pu s'ouvrir"); if (face == IntPtr.Zero) return; int got = VoiceReaders.Nvda(0); check(got == 0 && calls[0] == 1, "lecteurs d'écran : « est-il là ? » rend " + got + ", " + calls[0] + " appel(s)");
                answer = 5; got = VoiceReaders.Nvda(2); check(got == 5 && calls[2] == 1, "lecteurs d'écran : la réponse de NVDA n'est pas lue (" + got + ")"); answer = 0; q = Stopwatch.StartNew(); for (int i = 0; i < 300; i++) VoiceReaders.Nvda(2); double cost = q.Elapsed.TotalMilliseconds / 300; check(calls[2] == 301 && cost < 5, "lecteurs d'écran : " + calls[2] + " appels reçus, " + cost.ToString("0.000") + " ms chacun");
                // une phrase dure 0,7 s : les deux sont arrêtés dès le début et jusqu'à la fin, puis plus du tout
                Interlocked.Exchange(ref calls[2], 0); Jaws.Stops = 0; Voice.Say("phrase", Voice.Ask, null); check(starts("phrase"), "lecteurs d'écran : la phrase n'est pas partie"); EventWaitHandle sign = null; try { sign = EventWaitHandle.OpenExisting(Voice.Sign); } catch (Exception ex) { check(false, "événement « HamRadioLink-parle » : " + ex.Message); } int early = calls[2]; check(sign != null && sign.WaitOne(0), "événement « HamRadioLink-parle » : pas mis pendant la phrase"); done(); Thread.Sleep(150); int n = calls[2], j = Jaws.Stops; check(early >= 1 && n >= 6 && j >= 6, "lecteurs d'écran : pendant une phrase, NVDA arrêté " + n + " fois (dont " + early + " avant le premier son), JAWS " + j + " fois"); check(sign != null && !sign.WaitOne(0), "événement « HamRadioLink-parle » : encore mis après la phrase"); Thread.Sleep(400); check(calls[2] == n && Jaws.Stops == j, "lecteurs d'écran : encore arrêtés alors que HamRadioLink ne dit rien"); info("  (info) lecteurs d'écran : appel de NVDA " + cost.ToString("0.000") + " ms, " + n + " arrêts pour une phrase de 0,7 s, dont " + early + " avant le premier son");
                // émission : l'alerte attend, HamRadioLink ne parle pas ; elle part quand l'émission finit
                Voice.OnAir = true; Voice.Say("alerte", Voice.Alert, "a"); Thread.Sleep(400); check(sign != null && !sign.WaitOne(0) && calls[2] == n, "événement « HamRadioLink-parle » : mis pendant l'émission alors que l'alerte attend"); Voice.OnAir = false; starts("alerte"); check(sign != null && sign.WaitOne(0), "événement « HamRadioLink-parle » : pas mis pendant l'alerte"); Voice.Stop(); done(); check(Until(delegate { return sign == null || !sign.WaitOne(0); }, 1000), "événement « HamRadioLink-parle » : encore mis après « silence »");
                // case décochée, puis NVDA fermé pendant que HamRadioLink parle : la voix continue sans attendre
                Cfg.SetBool(VoiceReaders.Key, false); Thread.Sleep(150); n = calls[2]; j = Jaws.Stops; Voice.Say("sans", Voice.Ask, null); starts("sans"); done(); check(calls[2] == n && Jaws.Stops == j, "lecteurs d'écran : arrêtés alors que la case est décochée"); Cfg.SetBool(VoiceReaders.Key, true);
                RpcServerUnregisterIf(face, IntPtr.Zero, 1); VoiceReaders.Fresh = true; length = 300; lock (ends) ends.Clear(); q = Stopwatch.StartNew(); Voice.Say("seule", Voice.Ask, null); starts("seule"); done(); lock (ends) check(ends.Count == 1 && q.ElapsedMilliseconds < 5000, "lecteurs d'écran : NVDA fermé, la phrase est dite en " + q.ElapsedMilliseconds + " ms"); if (sign != null) sign.Close();
            }
            finally { on = false; VoiceReaders.Fresh = true; Voice.Stop(); Voice.PlayWith = real; Voice.OnAir = false; Cfg.SetBool("voix.on", false); }
        }
    }
}
