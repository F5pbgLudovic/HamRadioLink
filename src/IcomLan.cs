using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace HamRadioLink
{
    // Liaison réseau des postes Icom à commande par LAN (IC-7760 : câble réseau seul, sans le câble USB).
    // Le poste n'attend pas du CAT brut en TCP mais le protocole UDP d'Icom : un flux de contrôle (port 50001 : connexion, compte et mot de passe du poste, jeton),
    // puis un flux série (port 50002) qui transporte les trames CI-V, et un flux audio (port 50003 : PCM 16 bits mono 48 kHz, reçu et émis par IcomLanAudio).
    // Ce lien se présente comme les autres : Send(trames CI-V en Latin-1) et l'événement Data (trames CI-V reçues).
    // Écrit d'après la description publique du protocole. Commande et réception du son confirmées par un utilisateur sur un vrai IC-7760 (décembre 2026) ; le micro pas encore.
    public class IcomLanLink : ILink
    {
        readonly string host, user, pass; readonly int port;
        public event Action<string> Data;
        public string Name { get { return "LAN Icom " + host + ":" + port; } }
        public int Baud { get { return 115200; } }
        public string Status = "";
        public IcomLanLink(string host, int port, string user, string pass) { this.host = host; this.port = port; this.user = user ?? ""; this.pass = pass ?? ""; }

        Stream ctrl, ser, aud; volatile bool run, serData; readonly byte[] auth = new byte[6]; readonly byte[] tokreq = new byte[2]; int inner = 0x30, civSeq;
        byte[] guid = new byte[16], rname = new byte[32]; volatile byte[] conn, loginResp, status; volatile bool loginOk, connAnswer; string busyBy; volatile bool busy;
        readonly object txl = new object(); Thread keep;

        // ------------------------------------------------------------------------------------------ un flux UDP (contrôle, série ou audio)
        sealed class Stream
        {
            public Socket S; public IPEndPoint Remote; public byte[] LocalId = new byte[4], RemoteId = new byte[4]; public Action<byte[]> OnData; public bool All, Mute;      // All : les paquets vides aussi (ils ont leur numéro dans la suite) ; Mute : ne plus redemander ceux qui manquent
            public volatile bool Here, Ready, Closed; ushort tracked = 1, expect; int pingSeq; bool expectSet; readonly Stopwatch clock = Stopwatch.StartNew(); long lastSend; volatile bool run;
            readonly Dictionary<ushort, byte[]> sent = new Dictionary<ushort, byte[]>(); readonly Queue<ushort> order = new Queue<ushort>();
            readonly HashSet<ushort> seen = new HashSet<ushort>(); readonly Queue<ushort> seenQ = new Queue<ushort>(); readonly object lk = new object();
            Thread rx, tick;
            public int LocalPort { get { return ((IPEndPoint)S.LocalEndPoint).Port; } }

            public Stream(IPAddress ip, int remotePort)
            {
                S = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp); try { S.ReceiveBufferSize = 1 << 20; } catch { }      // 1 Mo : rien n'est perdu si le PC est occupé un moment
                S.Bind(new IPEndPoint(IPAddress.IsLoopback(ip) ? IPAddress.Loopback : IPAddress.Any, 0)); Remote = new IPEndPoint(ip, remotePort);
                new Random(Guid.NewGuid().GetHashCode()).NextBytes(LocalId); if (LocalId[3] == 0) LocalId[3] = 1;
            }
            public void Start()
            {
                run = true;
                rx = new Thread(RxLoop); rx.IsBackground = true; rx.Name = "LAN Icom"; rx.Priority = ThreadPriority.AboveNormal; rx.Start();
            }
            // are-you-there -> i-am-here -> are-you-ready -> i-am-ready
            public bool Handshake(int ms)
            {
                Stopwatch w = Stopwatch.StartNew(); long next = 0;
                while (w.ElapsedMilliseconds < ms && !Here) { if (w.ElapsedMilliseconds >= next) { Send(Pkt(0x10, 3, 0)); next += 500; } Thread.Sleep(15); }
                if (!Here) return false;
                next = w.ElapsedMilliseconds;
                while (w.ElapsedMilliseconds < ms && !Ready) { if (w.ElapsedMilliseconds >= next) { Send(Pkt(0x10, 6, 1)); next += 500; } Thread.Sleep(15); }
                if (!Ready) return false;
                tick = new Thread(TickLoop); tick.IsBackground = true; tick.Start(); return true;
            }
            public byte[] Pkt(int len, ushort type, ushort seq)
            {
                byte[] p = new byte[len]; p[0] = (byte)len; p[1] = (byte)(len >> 8); p[4] = (byte)type; p[5] = (byte)(type >> 8); p[6] = (byte)seq; p[7] = (byte)(seq >> 8);
                Array.Copy(LocalId, 0, p, 8, 4); Array.Copy(RemoteId, 0, p, 12, 4); return p;
            }
            public void Send(byte[] p) { try { S.SendTo(p, Remote); } catch { } }
            // paquet « suivi » : son numéro est mémorisé pour pouvoir le renvoyer si le poste le redemande
            public void SendTracked(byte[] p)
            {
                lock (lk)
                {
                    ushort q = tracked++; p[6] = (byte)q; p[7] = (byte)(q >> 8); sent[q] = p; order.Enqueue(q); while (order.Count > 500) sent.Remove(order.Dequeue());
                    lastSend = clock.ElapsedMilliseconds;
                }
                Send(p);
            }
            void RxLoop()
            {
                byte[] buf = new byte[4096]; EndPoint ep = new IPEndPoint(IPAddress.Any, 0);
                while (run)
                {
                    try { int n = S.ReceiveFrom(buf, ref ep); if (n < 16) continue; byte[] p = new byte[n]; Array.Copy(buf, p, n); Handle(p); }
                    catch (SocketException) { if (!run) break; Thread.Sleep(5); }
                    catch (ObjectDisposedException) { break; }
                    catch { if (!run) break; }
                }
            }
            void Handle(byte[] p)
            {
                int n = p.Length, type = p[4] | (p[5] << 8); ushort seq = (ushort)(p[6] | (p[7] << 8));
                switch (type)
                {
                    case 4: Array.Copy(p, 8, RemoteId, 0, 4); Here = true; return;
                    case 6: Ready = true; return;
                    case 5: Closed = true; return;
                    case 7:
                        if (n == 0x15 && p[0x10] == 0) { byte[] r = new byte[0x15]; Array.Copy(p, r, 0x15); Array.Copy(LocalId, 0, r, 8, 4); Array.Copy(RemoteId, 0, r, 12, 4); r[0x10] = 1; Send(r); }
                        return;
                    case 1: Resend(p); return;
                    case 0:
                        if (!Track(seq)) return;
                        if ((n > 0x10 || All) && OnData != null) OnData(p);
                        return;
                }
            }
            // le poste redemande des paquets : 16 octets = un seul, plus long = suite de paires (début, fin)
            void Resend(byte[] p)
            {
                List<ushort> want = new List<ushort>();
                if (p.Length == 0x10) want.Add((ushort)(p[6] | (p[7] << 8)));
                else for (int o = 16; o + 3 < p.Length && want.Count < 256; o += 4)
                {
                    ushort a = (ushort)(p[o] | (p[o + 1] << 8)), b = (ushort)(p[o + 2] | (p[o + 3] << 8)); int cnt = ((b - a + 0x10000) & 0xffff) + 1; for (int k = 0; k < cnt && want.Count < 256; k++) want.Add((ushort)(a + k));
                }
                foreach (ushort q in want)
                {
                    byte[] old; lock (lk) { sent.TryGetValue(q, out old); }
                    if (old != null) Send(old); else Send(Pkt(0x10, 0, q));   // plus en mémoire : idle portant ce numéro
                }
            }
            // numéro reçu : faux si déjà vu (doublon d'une retransmission) ; un trou de quelques paquets est redemandé
            bool Track(ushort seq)
            {
                List<ushort> miss = null;
                lock (lk)
                {
                    if (seen.Contains(seq)) return false;
                    if (expectSet && !Mute) { int gap = (ushort)(seq - expect); if (gap > 0 && gap <= 20) { miss = new List<ushort>(); for (int k = 0; k < gap; k++) miss.Add((ushort)(expect + k)); } }
                    if (!expectSet || (ushort)(seq - expect) < 0x8000) { expect = (ushort)(seq + 1); expectSet = true; }
                    seen.Add(seq); seenQ.Enqueue(seq); while (seenQ.Count > 256) seen.Remove(seenQ.Dequeue());
                }
                if (miss != null) foreach (ushort m in miss) Send(Pkt(0x10, 1, m));
                return true;
            }
            // idle tous les 100 ms s'il n'y a rien eu à envoyer, ping toutes les 500 ms
            void TickLoop()
            {
                long nextPing = 0;
                while (run)
                {
                    Thread.Sleep(50); long now = clock.ElapsedMilliseconds;
                    bool idle; lock (lk) { idle = now - lastSend >= 200; }
                    if (idle) SendTracked(Pkt(0x10, 0, 0));
                    if (now >= nextPing)
                    {
                        nextPing = now + 500; byte[] g = Pkt(0x15, 7, (ushort)pingSeq++); uint t = (uint)(DateTime.Now.TimeOfDay.TotalMilliseconds); g[0x11] = (byte)t; g[0x12] = (byte)(t >> 8); g[0x13] = (byte)(t >> 16); g[0x14] = (byte)(t >> 24); Send(g);
                    }
                }
            }
            public void Disconnect() { Send(Pkt(0x10, 5, 0)); }
            public void Stop() { run = false; try { S.Close(); } catch { } }
        }

        // ------------------------------------------------------------------------------------------ nom et mot de passe : codage du protocole (16 octets)
        static readonly byte[] Tbl = {
            0x47, 0x5d, 0x4c, 0x42, 0x66, 0x20, 0x23, 0x46, 0x4e, 0x57, 0x45, 0x3d, 0x67, 0x76, 0x60, 0x41, 0x62, 0x39, 0x59, 0x2d, 0x68, 0x7e, 0x7c, 0x65, 0x7d, 0x49, 0x29, 0x72, 0x73, 0x78, 0x21, 0x6e,
            0x5a, 0x5e, 0x4a, 0x3e, 0x71, 0x2c, 0x2a, 0x54, 0x3c, 0x3a, 0x63, 0x4f, 0x43, 0x75, 0x27, 0x79, 0x5b, 0x35, 0x70, 0x48, 0x6b, 0x56, 0x6f, 0x34, 0x32, 0x6c, 0x30, 0x61, 0x6d, 0x7b, 0x2f, 0x4b,
            0x64, 0x38, 0x2b, 0x2e, 0x50, 0x40, 0x3f, 0x55, 0x33, 0x37, 0x25, 0x77, 0x24, 0x26, 0x74, 0x6a, 0x28, 0x53, 0x4d, 0x69, 0x22, 0x5c, 0x44, 0x31, 0x36, 0x58, 0x3b, 0x7a, 0x51, 0x5f, 0x52 };
        public static byte[] Encode(string s)
        {
            byte[] o = new byte[16]; byte[] b = Encoding.UTF8.GetBytes(s ?? "");
            for (int i = 0; i < b.Length && i < 16; i++) { int p = b[i] + i; if (p > 126) p = 32 + p % 127; o[i] = p >= 32 && p <= 126 ? Tbl[p - 32] : (byte)0; }
            return o;
        }

        static void PutBe32(byte[] p, int o, uint v) { p[o] = (byte)(v >> 24); p[o + 1] = (byte)(v >> 16); p[o + 2] = (byte)(v >> 8); p[o + 3] = (byte)v; }
        void Log(string m) { Status = m; try { CatLog.Event("ic7760", "LAN Icom : " + m); } catch { } }

        // ------------------------------------------------------------------------------------------ ouverture
        public bool Open(out string err)
        {
            err = null;
            try
            {
                IPAddress ip = null; foreach (IPAddress a in Dns.GetHostAddresses(host)) if (a.AddressFamily == AddressFamily.InterNetwork) { ip = a; break; }
                if (ip == null) { err = "adresse « " + host + " » introuvable"; return false; }
                run = true; new Random(Guid.NewGuid().GetHashCode()).NextBytes(tokreq);
                ctrl = new Stream(ip, port); ctrl.OnData = CtrlRx; ctrl.Start();
                Log("contrôle " + host + ":" + port);
                if (!ctrl.Handshake(4000)) { err = "le poste ne répond pas sur " + host + ":" + port + " (vérifiez l'adresse IP, le port de contrôle du poste, 50001 par défaut, et que la commande à distance par le réseau est activée dans le poste)"; Cleanup(); return false; }
                // connexion : compte et mot de passe du poste
                byte[] lg = ctrl.Pkt(0x80, 0, 0); PutBe32(lg, 0x10, 0x70); lg[0x14] = 1; lg[0x15] = 0; NextInner(lg); lg[0x1A] = tokreq[0]; lg[0x1B] = tokreq[1];
                Array.Copy(Encode(user), 0, lg, 0x40, 16); Array.Copy(Encode(pass), 0, lg, 0x50, 16); byte[] cn = Encoding.ASCII.GetBytes("HamRadioLink"); Array.Copy(cn, 0, lg, 0x60, Math.Min(15, cn.Length));
                ctrl.SendTracked(lg);
                if (!WaitFor(delegate { return loginResp != null; }, 4000)) { err = "pas de réponse à la connexion (compte et mot de passe du poste ?)"; Cleanup(); return false; }
                byte[] lr = loginResp;
                if (lr[0x30] == 0xff && lr[0x31] == 0xff && lr[0x32] == 0xff && lr[0x33] == 0xfe) { err = "compte ou mot de passe refusé par le poste"; Cleanup(); return false; }
                if (lr[0x30] != 0 || lr[0x31] != 0 || lr[0x32] != 0 || lr[0x33] != 0) { err = "connexion refusée par le poste (code " + BitConverter.ToString(lr, 0x30, 4) + ")"; Cleanup(); return false; }
                Array.Copy(lr, 0x1A, auth, 0, 6); Log("connecté au poste, jeton reçu");
                SendToken(0x02);
                // le poste décrit sa fiche (identifiant, nom) puis on lui demande les flux
                if (!WaitFor(delegate { return conn != null; }, 5000)) { err = "le poste n'a pas décrit ses flux (délai dépassé)"; Cleanup(); return false; }
                if (busy) { err = "le poste est déjà utilisé par « " + busyBy + " » : déconnectez-le d'abord"; Cleanup(); return false; }
                ser = new Stream(ip, 50002); aud = new Stream(ip, 50003); ser.OnData = SerRx; aud.OnData = AudRx; aud.All = true; order = new SoundOrder(Give);
                byte[] rq = ctrl.Pkt(0x90, 0, 0); PutBe32(rq, 0x10, 0x80); rq[0x14] = 1; rq[0x15] = 3; NextInner(rq); Array.Copy(auth, 0, rq, 0x1A, 6);
                Array.Copy(guid, 0, rq, 0x20, 16); Array.Copy(rname, 0, rq, 0x40, 32); Array.Copy(Encode(user), 0, rq, 0x60, 16);
                rq[0x70] = 1; rq[0x71] = 1; rq[0x72] = 4; rq[0x73] = 4; PutBe32(rq, 0x74, 48000); PutBe32(rq, 0x78, 48000); PutBe32(rq, 0x7C, (uint)ser.LocalPort); PutBe32(rq, 0x80, (uint)aud.LocalPort); PutBe32(rq, 0x84, (uint)TxWait); rq[0x88] = 1;
                connAnswer = false; ctrl.SendTracked(rq);
                if (!WaitFor(delegate { return connAnswer; }, 5000)) { err = "le poste n'a pas ouvert la liaison série (délai dépassé)"; Cleanup(); return false; }
                int cp = 50002, ap = 50003; byte[] st = status; if (st != null) { int a = (st[0x42] << 8) | st[0x43], b = (st[0x46] << 8) | st[0x47]; if (a > 0) cp = a; if (b > 0) ap = b; }
                ser.Remote = new IPEndPoint(ip, cp); aud.Remote = new IPEndPoint(ip, ap);
                ser.Start(); aud.Start();
                if (!ser.Handshake(4000)) { err = "le flux série du poste (port " + cp + ") ne répond pas"; Cleanup(); return false; }
                aud.Handshake(2500);   // le flux audio : un échec n'empêche pas la commande (pas de son seulement)
                SendOpen(4); Log("liaison série ouverte");
                keep = new Thread(KeepLoop); keep.IsBackground = true; keep.Start();
                return true;
            }
            catch (Exception ex) { err = ex.Message; Cleanup(); return false; }
        }

        delegate bool Cond();
        static bool WaitFor(Cond c, int ms) { Stopwatch w = Stopwatch.StartNew(); while (w.ElapsedMilliseconds < ms) { if (c()) return true; Thread.Sleep(20); } return c(); }
        void NextInner(byte[] p) { int v; lock (txl) { v = inner++; } p[0x16] = (byte)(v >> 8); p[0x17] = (byte)v; }
        void SendToken(byte kind)
        {
            byte[] t = ctrl.Pkt(0x40, 0, 0); PutBe32(t, 0x10, 0x30); t[0x14] = 1; t[0x15] = kind; NextInner(t); Array.Copy(auth, 0, t, 0x1A, 6); ctrl.SendTracked(t);
        }
        void SendOpen(byte magic)
        {
            if (ser == null) return; byte[] o = ser.Pkt(0x16, 0, 0); o[0x10] = 0xc0; o[0x11] = 1; o[0x12] = 0; int q; lock (txl) { q = civSeq++; } o[0x13] = (byte)(q >> 8); o[0x14] = (byte)q; o[0x15] = magic; ser.SendTracked(o);
        }
        // paquets du flux de contrôle reconnus par leur taille
        void CtrlRx(byte[] p)
        {
            switch (p.Length)
            {
                case 0x60: loginResp = p; break;
                case 0x50: status = p; if (p[0x30] == 0xff && p[0x31] == 0xff && p[0x32] == 0xff && p[0x33] == 0xff) Log("le poste signale un échec de connexion"); break;
                case 0x40: if (p[0x30] == 0xff && p[0x31] == 0xff && p[0x32] == 0xff && p[0x33] == 0xff) Log("renouvellement du jeton refusé"); break;
                case 0x90:
                    if (p[0x60] == 0 && conn == null) { Array.Copy(p, 0x20, guid, 0, 16); Array.Copy(p, 0x40, rname, 0, 32); conn = p; }
                    else if (p[0x60] != 0 && conn == null) { Array.Copy(p, 0x20, guid, 0, 16); Array.Copy(p, 0x40, rname, 0, 32); int e = 0x64; while (e < 0x74 && p[e] != 0) e++; busyBy = Encoding.ASCII.GetString(p, 0x64, e - 0x64); busy = true; conn = p; }
                    else if (p[0x60] != 0 && conn != null) { Array.Copy(p, 0x1A, auth, 0, 6); connAnswer = true; }
                    break;
                default:
                    if (p.Length >= 0xA8 && conn == null) { Array.Copy(p, 0x42, guid, 0, 16); Array.Copy(p, 0x52, rname, 0, 32); }
                    break;
            }
        }
        void SerRx(byte[] p)
        {
            if (p.Length > 0x15 && p[0x10] == 0xc1) { int m = p[0x11] | (p[0x12] << 8); if (m == p.Length - 0x15) { serData = true; Action<string> d = Data; if (d != null) d(Civ.L1.GetString(p, 0x15, m)); } }
        }
        // jeton renouvelé toutes les 60 s ; l'ouverture série est répétée tant que le poste n'a rien dit
        void KeepLoop()
        {
            Stopwatch w = Stopwatch.StartNew(); long nextTok = 60000, nextOpen = 500; int tries = 0;
            while (run)
            {
                Thread.Sleep(100); long t = w.ElapsedMilliseconds;
                if (t >= nextTok) { nextTok += 60000; if (ctrl != null) SendToken(0x05); }
                if (!serData && tries < 10 && t >= nextOpen) { nextOpen += 500; SendOpen((byte)(tries < 6 ? 4 : 5)); tries++; }
            }
        }

        // ------------------------------------------------------------------------------------------ audio (flux 3 : PCM 16 bits mono 48 kHz, 20 ms de son en deux paquets de 682 et 278 échantillons)
        public event Action<short[]> AudioRx;           // son reçu, dans l'ordre et sans trou (voir SoundOrder)
        public int AudioPacketsRx, AudioPacketsTx, TxWait = 150;      // TxWait : son du micro gardé d'avance par le poste (ms)
        public readonly Recent AudioGap = new Recent(2000);      // temps sans rien recevoir (ms)
        public volatile bool AudioDirect;               // numéros de paquets qui ne se suivent pas : le son est joué comme il arrive
        public int AudioLost { get { SoundOrder o = order; return o == null ? 0 : o.Lost; } }
        public int AudioFound { get { SoundOrder o = order; return o == null ? 0 : o.Found; } }
        public readonly SoundBytes Bytes = new SoundBytes();
        readonly Stopwatch audClock = Stopwatch.StartNew(); long audLast = -1; SoundOrder order; static readonly short[] None = new short[0];
        // charge utile d'un paquet audio du poste (entête de 0x18 octets, longueur gros-boutiste en 0x16) -> échantillons ; le = octet de poids faible en premier (l'IC-7760)
        public static short[] DecodeAudio(byte[] p, int len, bool le)
        {
            if (len <= 0x18) return null; int n = len - 0x18; int dl = (p[0x16] << 8) | p[0x17]; if (dl > 0 && dl < n) n = dl; n &= ~1; if (n <= 0) return null;
            short[] s = new short[n / 2]; for (int i = 0; i < s.Length; i++) { int a = p[0x18 + i * 2], b = p[0x19 + i * 2]; s[i] = (short)(le ? (b << 8) | a : (a << 8) | b); }
            return s;
        }
        // échantillons -> charge utile d'un paquet audio émis (entête 0x18 : identifiant 80 00, numéro d'envoi, longueur), identifiants de flux ajoutés à l'envoi
        public static byte[] EncodeAudio(short[] s, int off, int cnt, ushort seq, bool le)
        {
            byte[] p = new byte[0x18 + cnt * 2]; p[0x10] = 0x80; p[0x12] = (byte)(seq >> 8); p[0x13] = (byte)seq; p[0x16] = (byte)((cnt * 2) >> 8); p[0x17] = (byte)(cnt * 2);
            for (int i = 0; i < cnt; i++) { int v = s[off + i]; int o = 0x18 + i * 2; if (le) { p[o] = (byte)v; p[o + 1] = (byte)(v >> 8); } else { p[o] = (byte)(v >> 8); p[o + 1] = (byte)v; } }
            return p;
        }
        void Give(short[] s) { Action<short[]> h = AudioRx; if (h != null) h(s); }
        void AudRx(byte[] p)
        {
            long now = audClock.ElapsedMilliseconds; short[] s = null; if (p.Length > 0x18) { Bytes.See(p, 0x18, p.Length - 0x18); s = DecodeAudio(p, p.Length, Bytes.Little); }
            if (s != null) { AudioPacketsRx++; if (audLast >= 0) AudioGap.Add((int)(now - audLast)); audLast = now; }
            if (!AudioDirect && order.Odd) { AudioDirect = true; Stream st = aud; if (st != null) st.Mute = true; Log("son : les numéros des paquets ne se suivent pas, joués comme ils arrivent"); }
            if (!AudioDirect) order.Put(p[6] | (p[7] << 8), s ?? None, now); else if (s != null) Give(s);
        }
        ushort audSeq;
        public bool AudioReady { get { return aud != null && aud.Ready && run; } }
        public void SendAudio(short[] s, int off, int cnt)
        {
            Stream st = aud; if (st == null || !st.Ready || !run) return;
            byte[] p = EncodeAudio(s, off, cnt, audSeq++, Bytes.Little); Array.Copy(st.LocalId, 0, p, 8, 4); Array.Copy(st.RemoteId, 0, p, 12, 4); p[0] = (byte)p.Length; p[1] = (byte)(p.Length >> 8);
            st.SendTracked(p); AudioPacketsTx++;
        }

        // ------------------------------------------------------------------------------------------ échanges
        // une trame CI-V (FE FE ... FD) par datagramme
        public void Send(string s)
        {
            Stream st = ser; if (st == null || !run || string.IsNullOrEmpty(s)) return;
            byte[] b = Civ.L1.GetBytes(s); int i = 0;
            while (i < b.Length)
            {
                int j = i; while (j < b.Length && b[j] != 0xFD) j++; int n = Math.Min(b.Length - i, j - i + 1); if (n <= 0) break;
                byte[] p = st.Pkt(0x15 + n, 0, 0); p[0x10] = 0xc1; p[0x11] = (byte)n; p[0x12] = (byte)(n >> 8); int q; lock (txl) { q = civSeq++; } p[0x13] = (byte)(q >> 8); p[0x14] = (byte)q; Array.Copy(b, i, p, 0x15, n); st.SendTracked(p); i += n;
            }
        }
        void Cleanup()
        {
            run = false;
            Stream a = ctrl, b = ser, c = aud; ctrl = ser = aud = null;
            if (a != null) { a.Disconnect(); a.Stop(); } if (b != null) b.Stop(); if (c != null) c.Stop();
        }
        public void Close()
        {
            Stream a = ctrl, b = ser, c = aud; if (!run && a == null) return;
            try
            {
                if (b != null) { byte[] o = b.Pkt(0x16, 0, 0); o[0x10] = 0xc0; o[0x11] = 1; int q; lock (txl) { q = civSeq++; } o[0x13] = (byte)(q >> 8); o[0x14] = (byte)q; o[0x15] = 0; b.SendTracked(o); }
                if (a != null) SendToken(0x01);
                Thread.Sleep(300);
                if (b != null) b.Disconnect(); if (c != null) c.Disconnect(); if (a != null) a.Disconnect();
            }
            catch { }
            Cleanup();
        }
    }
}
