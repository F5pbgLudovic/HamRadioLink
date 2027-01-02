using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace HamRadioLink
{
    // Logiciel FT8 relié à HamRadioLink sur ce PC : arrêt de son émission (« Halt Tx ») et de ses appels automatiques, puis reprise de ces appels. Sert au bouton Contest.
    // Aucun réglage : le logiciel est celui qui est relié au serveur de commande (ou TCI) du poste, Windows donne ses ports UDP. Deux façons de lui parler, essayées dans l'ordre :
    //  - message « AutoMode » (type 18) sur son propre port UDP, pour un logiciel qui le connaît : action 255 = question, 0 = tout arrêter, 1 et 2 = reprendre les appels automatiques (appel ou CQ) ; il répond par l'état d'avant et l'état d'après ;
    //  - sinon le message standard « Halt Tx » (type 8), à l'adresse d'où viennent les contacts qu'il envoie au journal : l'émission s'arrête, rien n'est à remettre.
    public static class Ft8Soft
    {
        const uint Magic = 0xadbccbda; const string Me = "HamRadioLink"; const int Halt = 8, AutoMode = 18, Ask = 255;
        public static Func<Rig, List<int>> Ports;      // ports des serveurs qui commandent ce poste (fenêtre principale)
        public static bool TestSelf;                   // essais : le faux logiciel FT8 est dans ce programme

        // ------------------------------------------------------------ tables de connexions de Windows
        [DllImport("iphlpapi.dll")] static extern uint GetExtendedTcpTable(IntPtr t, ref int size, bool order, int family, int cls, uint r);
        [DllImport("iphlpapi.dll")] static extern uint GetExtendedUdpTable(IntPtr t, ref int size, bool order, int family, int cls, uint r);
        delegate uint Table(IntPtr t, ref int size);
        static int[][] Rows(Table f, int ints)
        {
            for (int tour = 0, size = 0; tour < 5; tour++)
            {
                f(IntPtr.Zero, ref size); size += 4096; IntPtr p = Marshal.AllocHGlobal(size);      // la table peut grandir entre les deux appels
                try { if (f(p, ref size) != 0) continue; int n = Marshal.ReadInt32(p); int[][] o = new int[n][]; for (int i = 0; i < n; i++) { o[i] = new int[ints]; Marshal.Copy(new IntPtr(p.ToInt64() + 4 + i * ints * 4), o[i], 0, ints); } return o; } finally { Marshal.FreeHGlobal(p); }
            }
            return new int[0][];
        }
        static int Port(int net) { return (net & 0xFF) << 8 | (net >> 8 & 0xFF); }
        // ports UDP des programmes de ce PC reliés aux serveurs de ce poste
        static List<int> Udp(Rig r)
        {
            List<int> o = new List<int>(), srv = Ports != null && r != null && r.Def != null ? Ports(r) : null; if (srv == null || srv.Count == 0) return o; HashSet<int> pid = new HashSet<int>(); int me = System.Diagnostics.Process.GetCurrentProcess().Id;
            try
            {
                foreach (int[] t in Rows(delegate(IntPtr p, ref int n) { return GetExtendedTcpTable(p, ref n, false, 2, 5, 0); }, 6)) if (t[0] == 5 && srv.Contains(Port(t[4])) && (t[5] != me || TestSelf)) pid.Add(t[5]);      // IPv4 : état, adresse, port, adresse distante, port distant, programme
                foreach (int[] t in Rows(delegate(IntPtr p, ref int n) { return GetExtendedTcpTable(p, ref n, false, 23, 5, 0); }, 14)) if (t[12] == 5 && srv.Contains(Port(t[11])) && (t[13] != me || TestSelf)) pid.Add(t[13]);      // IPv6
                if (pid.Count == 0) return o;
                foreach (int[] t in Rows(delegate(IntPtr p, ref int n) { return GetExtendedUdpTable(p, ref n, false, 2, 1, 0); }, 3)) if (pid.Contains(t[2]) && !o.Contains(Port(t[1]))) o.Add(Port(t[1]));
                foreach (int[] t in Rows(delegate(IntPtr p, ref int n) { return GetExtendedUdpTable(p, ref n, false, 23, 1, 0); }, 7)) if (pid.Contains(t[6]) && !o.Contains(Port(t[5]))) o.Add(Port(t[5]));
            }
            catch { }
            return o;
        }
        public static bool Linked(Rig r) { return Udp(r).Count > 0; }

        // ------------------------------------------------------------ messages (nombres grand-boutistes : en-tête, schéma, type, nom, contenu)
        static void Put(List<byte> b, uint v) { b.Add((byte)(v >> 24)); b.Add((byte)(v >> 16)); b.Add((byte)(v >> 8)); b.Add((byte)v); }
        static byte[] Msg(int type, string id, params byte[] data) { List<byte> b = new List<byte>(); byte[] n = Encoding.UTF8.GetBytes(id); Put(b, Magic); Put(b, 2); Put(b, (uint)type); Put(b, (uint)n.Length); b.AddRange(n); b.AddRange(data); return b.ToArray(); }
        static uint U32(byte[] d, int o) { return (uint)(d[o] << 24 | d[o + 1] << 16 | d[o + 2] << 8 | d[o + 3]); }
        static bool Head(byte[] d, out int type, out string id, out int at)
        {
            type = at = 0; id = ""; if (d == null || d.Length < 16 || U32(d, 0) != Magic) return false; uint n = U32(d, 12); if (n == 0xFFFFFFFF) n = 0; if (n > d.Length - 16) return false; type = (int)U32(d, 8); id = Encoding.UTF8.GetString(d, 16, (int)n); at = 16 + (int)n; return true;
        }

        // logiciels entendus sur les ports d'écoute du journal : port d'envoi, nom
        class Heard { public IPEndPoint Ep; public string Id; public int At; }
        static readonly Dictionary<int, Heard> heard = new Dictionary<int, Heard>();
        public static void Note(byte[] d, IPEndPoint ep)
        {
            int type, at; string id; if (ep == null || !IPAddress.IsLoopback(ep.Address) || !Head(d, out type, out id, out at) || id.Length == 0) return;
            lock (heard) { Heard h; if (!heard.TryGetValue(ep.Port, out h)) { if (heard.Count > 50) heard.Clear(); heard[ep.Port] = h = new Heard(); } h.Ep = new IPEndPoint(ep.Address, ep.Port); h.Id = id; h.At = Environment.TickCount; }
        }

        // ------------------------------------------------------------ échange : port qui a répondu -> état d'avant, état d'après
        static readonly HashSet<int> knows = new HashSet<int>();      // ports qui ont déjà répondu : on leur laisse plus de temps
        static Dictionary<int, byte[]> Talk(ICollection<int> to, byte action, int ms)
        {
            Dictionary<int, byte[]> o = new Dictionary<int, byte[]>(); if (to.Count == 0) return o;
            using (UdpClient u = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0)))
            {
                try { u.Client.IOControl(unchecked((int)0x9800000C), new byte[] { 0, 0, 0, 0 }, null); } catch { }      // un port fermé ne fait pas échouer la réception
                byte[] m = Msg(AutoMode, Me, action); foreach (int p in to) try { u.Send(m, m.Length, new IPEndPoint(IPAddress.Loopback, p)); } catch { }
                int t0 = Environment.TickCount, left;
                while (o.Count < to.Count && (left = ms - unchecked(Environment.TickCount - t0)) > 0)
                {
                    try
                    {
                        if (!u.Client.Poll(Math.Min(left, 100) * 1000, SelectMode.SelectRead)) continue; IPEndPoint ep = new IPEndPoint(IPAddress.Any, 0); byte[] d = u.Receive(ref ep); int type, at; string id; if (!Head(d, out type, out id, out at) || type != AutoMode || d.Length < at + 2 || o.ContainsKey(ep.Port)) continue;
                        o[ep.Port] = new byte[] { d[at], d[at + 1] }; lock (knows) knows.Add(ep.Port); if (ms - unchecked(Environment.TickCount - t0) > 200) ms = unchecked(Environment.TickCount - t0) + 200;      // le premier a répondu : 0,2 s de plus pour un second logiciel
                    }
                    catch (SocketException) { }
                }
            }
            return o;
        }
        // Émission et appels automatiques arrêtés. Rend ce qu'il faudra remettre (port -> 1 ou 2) ; refused : un logiciel connu n'a pas obéi.
        public static Dictionary<int, byte> Stop(Rig r, out bool refused, out bool any)
        {
            Dictionary<int, byte> back = new Dictionary<int, byte>(); refused = any = false; List<int> all = Udp(r); if (all.Count == 0) return back; bool old; lock (knows) old = all.Exists(delegate(int p) { return knows.Contains(p); });
            Dictionary<int, byte[]> now = Talk(all, Ask, old ? 4000 : 1000);
            if (now.Count > 0) { any = true; foreach (KeyValuePair<int, byte[]> p in now) if (p.Value[1] == 1 || p.Value[1] == 2) back[p.Key] = p.Value[1]; Dictionary<int, byte[]> end = Talk(now.Keys, 0, 4000); foreach (int p in now.Keys) { byte[] v; if (!end.TryGetValue(p, out v) || v[1] != 0) refused = true; } return back; }
            lock (heard) foreach (Heard h in heard.Values) if (all.Contains(h.Ep.Port) && unchecked(Environment.TickCount - h.At) < 60000) { any = true; byte[] m = Msg(Halt, h.Id, 0); try { using (UdpClient u = new UdpClient(AddressFamily.InterNetwork)) u.Send(m, m.Length, h.Ep); } catch { } }
            if (old) refused = any = true; return back;      // il répondait tout à l'heure, il ne dit plus rien
        }
        // Appels automatiques remis, sauf si l'opérateur les a déjà relancés lui-même. Faux : un logiciel n'a pas obéi.
        public static bool Resume(Dictionary<int, byte> back)
        {
            bool ok = true; foreach (KeyValuePair<int, byte> p in back)
            {
                int[] one = { p.Key }; Dictionary<int, byte[]> a = Talk(one, Ask, 4000); byte[] v; if (a.TryGetValue(p.Key, out v) && v[1] != 0) continue; a = Talk(one, p.Value, 4000); if (!a.TryGetValue(p.Key, out v) || v[1] != p.Value) ok = false;
            }
            return ok;
        }

        // ------------------------------------------------------------ essais : faux logiciel FT8, relié au serveur de commande du poste
        public class Fake : IDisposable
        {
            public volatile int Auto = 1, Halts, Foreign; public volatile bool Deaf, Old; public Action<int> Changed; public readonly int Port; readonly UdpClient u; readonly TcpClient c; volatile bool run = true;
            public Fake(int server)
            {
                c = new TcpClient("127.0.0.1", server); u = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0)); Port = ((IPEndPoint)u.Client.LocalEndPoint).Port; Thread t = new Thread(Loop); t.IsBackground = true; t.Start();
            }
            void Loop()
            {
                while (run) try
                {
                    IPEndPoint ep = new IPEndPoint(IPAddress.Any, 0); byte[] d = u.Receive(ref ep); int type, at; string id; if (Deaf || !Head(d, out type, out id, out at)) { Foreign++; continue; }
                    if (type == Halt) { if (id == "FT8 essai" && d.Length == at + 1 && d[at] == 0) Halts++; else Foreign++; continue; } if (type != AutoMode || Old) continue;
                    byte was = (byte)Auto, a = d[at]; if (a == 0) { Auto = 0; Halts++; } else if (a == 1 || a == 2) Auto = a; if (a != Ask && was != Auto && Changed != null) Changed(Auto); byte[] m = Msg(AutoMode, id, was, (byte)Auto); u.Send(m, m.Length, ep);
                }
                catch { if (!run) return; }
            }
            public void Speak() { Note(Msg(0, "FT8 essai", 0, 0, 0, 2), new IPEndPoint(IPAddress.Loopback, Port)); }      // comme un message reçu par le journal
            public void Dispose() { run = false; try { u.Close(); } catch { } try { c.Close(); } catch { } }
        }
    }
}
