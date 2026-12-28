using System;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace HamRadioLink
{
    // NVDA et JAWS (2.48) : ces lecteurs d'écran lisent eux aussi les fenêtres de HamRadioLink, et l'on entendrait deux messages à la fois. Ils se taisent tant que HamRadioLink parle ; le reste du temps, ils parlent comme d'habitude.
    // NVDA offre pour cela un appel local (« NVDA Controller », RPC), JAWS un objet COM : rien à installer, rien ne sort de l'ordinateur. À part, sur un fil qui dort quand HamRadioLink se tait : un lecteur d'écran bloqué ne retient pas la voix.
    public static class VoiceReaders
    {
        public const string Key = "voix.lecteurs"; public static bool On { get { return Cfg.GetBool(Key, true); } }
        const int Every = 60, Seek = 2000;      // un lecteur d'écran commence à lire un peu après la touche : il est donc arrêté plusieurs fois par phrase
        static readonly ManualResetEvent go = new ManualResetEvent(false); static Thread th; static string seen = "";
        internal static volatile bool Fresh = true;      // chercher tout de suite quels lecteurs d'écran sont en marche, sans attendre deux secondes
        internal static Func<string, string, bool> Found = delegate(string c, string t) { return FindWindow(c, t) != IntPtr.Zero; }; internal static Func<object> Api = delegate { Type t = Type.GetTypeFromProgID("FreedomSci.JawsApi"); return t != null ? Activator.CreateInstance(t) : null; }; internal static string Door;      // essais

        // HamRadioLink commence à parler, ou vient de se taire (Voice.Talk)
        internal static void Speaking(bool on)
        {
            if (!on) { go.Reset(); return; } if (!On) return; if (th == null) { th = new Thread(Loop); th.IsBackground = true; th.Name = "Lecteurs d'écran"; th.SetApartmentState(ApartmentState.STA); th.Start(); } go.Set();
        }
        static void Loop()
        {
            int at = 0; bool nvda = false, jaws = false; object api = null; while (true)
            {
                go.WaitOne(); try
                {
                    int now = Environment.TickCount; if (Fresh || unchecked(now - at) > Seek)
                    {
                        Fresh = false; at = now; nvda = Found("wxWindowClassNR", "NVDA"); jaws = Found("JFWUI2", null); if (!jaws) api = null; string s = (nvda ? "NVDA" : "") + (nvda && jaws ? " et " : "") + (jaws ? "JAWS" : ""); if (s != seen) { seen = s; Note(s.Length > 0 ? s + " en marche : silence demandé pendant que HamRadioLink parle" : "plus de lecteur d'écran"); }
                    }
                    if (nvda) { int e = Nvda(2); if (e != 0) { nvda = false; Note("NVDA ne se tait pas, erreur " + e); } }
                    if (jaws) try { if (api == null) api = Api(); if (api != null) api.GetType().InvokeMember("StopSpeech", BindingFlags.InvokeMethod, null, api, null); else jaws = false; } catch (Exception ex) { api = null; jaws = false; Note("JAWS ne se tait pas : " + (ex.InnerException ?? ex).Message); }
                }
                catch (Exception ex) { nvda = jaws = false; Note(ex.Message); }
                Thread.Sleep(Every);
            }
        }
        static string noted; static void Note(string s) { if (s == noted) return; noted = s; CatLog.Event("voix", "lecteur d'écran : " + s); }

        // ------------------------------------------------------------ appel de NVDA : 0 = est-il là ?, 2 = se taire ; sans texte à lui passer. Rend 0 si NVDA l'a fait
        [StructLayout(LayoutKind.Sequential)] internal struct Syntax { public Guid Id; public ushort Major, Minor; public Syntax(string id, ushort v) { Id = new Guid(id); Major = v; Minor = 0; } }
        [StructLayout(LayoutKind.Sequential)] internal struct Face { public int Length; public Syntax Id, Transfer; public IntPtr Dispatch; public int Doors; public IntPtr Door, Extra, Inner; public int Flags; }
        [StructLayout(LayoutKind.Sequential)] internal struct Msg { public IntPtr Handle; public int Data; public IntPtr Buffer; public int Length, Proc; public IntPtr Transfer, Face, Own, Epv, Import; public int Flags; }
        internal static Face Speaker() { Face f = new Face(); f.Length = Marshal.SizeOf(typeof(Face)); f.Id = new Syntax("DFF50B99-F7FD-4ca7-A82C-DAEB3E025295", 1); f.Transfer = new Syntax("8A885D04-1CEB-11C9-9FE8-08002B104860", 2); return f; }
        static IntPtr face, bind;
        internal static int Nvda(int what)
        {
            if (face == IntPtr.Zero) { IntPtr p = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(Face))); Marshal.StructureToPtr(Speaker(), p, false); face = p; }
            if (bind == IntPtr.Zero) { IntPtr s; int c = RpcStringBindingComposeW(null, "ncalrpc", null, Door ?? Here(), null, out s); if (c != 0) return c; c = RpcBindingFromStringBindingW(s, out bind); RpcStringFreeW(ref s); if (c != 0) { bind = IntPtr.Zero; return c; } }
            Msg m = new Msg(); m.Handle = bind; m.Data = 0x10; m.Proc = what; m.Face = face; int e = I_RpcGetBuffer(ref m); if (e == 0) { e = I_RpcSendReceive(ref m); if (e == 0) { e = m.Length >= 4 ? Marshal.ReadInt32(m.Buffer) : -2; I_RpcFreeBuffer(ref m); return e; } }
            RpcBindingFree(ref bind); bind = IntPtr.Zero; return e;      // NVDA vient d'être fermé ou relancé : une nouvelle liaison au prochain essai
        }
        // porte de NVDA : une par session de Windows et par bureau
        internal static string Here() { int s, n; ProcessIdToSessionId(System.Diagnostics.Process.GetCurrentProcess().Id, out s); StringBuilder b = new StringBuilder(260); GetUserObjectInformationW(GetThreadDesktop(GetCurrentThreadId()), 2, b, 520, out n); return "NvdaCtlr." + s + "." + b; }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindow(string cls, string title); [DllImport("user32.dll")] static extern IntPtr GetThreadDesktop(int id); [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool GetUserObjectInformationW(IntPtr h, int what, StringBuilder s, int size, out int need);
        [DllImport("kernel32.dll")] static extern int GetCurrentThreadId(); [DllImport("kernel32.dll")] static extern bool ProcessIdToSessionId(int pid, out int session);
        [DllImport("rpcrt4.dll", CharSet = CharSet.Unicode)] static extern int RpcStringBindingComposeW(string obj, string prot, string net, string door, string opt, out IntPtr s); [DllImport("rpcrt4.dll")] static extern int RpcBindingFromStringBindingW(IntPtr s, out IntPtr h); [DllImport("rpcrt4.dll")] static extern int RpcStringFreeW(ref IntPtr s); [DllImport("rpcrt4.dll")] static extern int RpcBindingFree(ref IntPtr h);
        [DllImport("rpcrt4.dll")] static extern int I_RpcGetBuffer(ref Msg m); [DllImport("rpcrt4.dll")] static extern int I_RpcSendReceive(ref Msg m); [DllImport("rpcrt4.dll")] static extern int I_RpcFreeBuffer(ref Msg m);
    }
}
