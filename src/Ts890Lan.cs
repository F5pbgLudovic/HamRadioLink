using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace HamRadioLink
{
    // Liaison réseau du Kenwood TS-890S (« KNS ») : TCP, port 60000 par défaut.
    // Source : manuel « TS-890S PC Control Command Reference » (LAN COMMUNICATION PROCEDURES, ##CN, ##ID, ##DD2, DD0, BS3 / BS4 / BSM, ##VP).
    //   1. ##CN;            -> ##CN1; (connexion acceptée) ou ##CN0; (une autre liaison LAN est déjà ouverte)
    //   2. ##ID<type><lg compte 2 chiffres><lg mot de passe 2 chiffres><compte><mot de passe>;  -> ##ID1; (accepté) / ##ID0;   (type 0 = administrateur, 1 = utilisateur)
    //   3. DD01; : le poste envoie le bandscope par le LAN (##DD2 : 640 points sur 2 chiffres hexadécimaux, 00 = 0 dB en haut, 8C = -100 dB)
    //   4. sans échange pendant 10 s le poste coupe : un « PS; » part au bout de 3 s.
    // La classe sert de deux façons :
    //   - liaison CAT complète (carry = true) : tout le CAT passe par le LAN, les messages ## sont retirés du flux donné au poste ;
    //   - compagnon (carry = false) : le CAT reste sur le port COM, le LAN ne porte que le bandscope (et le son) ; rien de ce qu'il reçoit n'est transmis.
    public sealed class Ts890Lan : ILink
    {
        public static readonly double[] SpanKHz = { 5, 10, 25, 50, 100, 200, 500 };   // BS4 P1 = 0 à 6
        public readonly string Host; public readonly int Port; readonly string user, pass; readonly bool admin, carry;
        public event Action<string> Data;
        public Func<double> Center;                      // fréquence du récepteur affiché (Hz) : milieu du bandscope en mode CENTER
        public Action<byte[], double, double> Scope;     // ligne 0-160 (comme les Icom), fréquence basse et haute (Hz)
        public string PostLogin = "DD01;";               // envoyé après chaque (re)connexion réussie
        public volatile string Status = "LAN : non connecté";
        public volatile bool LoggedIn; public int Frames;
        public int Bs3, Bs4 = 4; public double FixLo, FixHi;
        public string Name { get { return "LAN KNS " + Host + ":" + Port; } }
        public int Baud { get { return 115200; } }
        public bool Carry { get { return carry; } }

        TcpClient cl; NetworkStream ns; volatile bool run; int gen; readonly object wl = new object();
        volatile int cnRes = -1, idRes = -1; int lastSend, lastTry = Environment.TickCount - 100000, lastQ;
        Thread sup;

        public Ts890Lan(string host, int port, string user, string pass, bool admin, bool carry)
        { Host = host; Port = port; this.user = user ?? ""; this.pass = pass ?? ""; this.admin = admin; this.carry = carry; }

        // ##ID<type><lg compte><lg mot de passe><compte><mot de passe>; — exemple du manuel : « ##ID00705kenwoodadmin; »
        public static string IdCmd(string account, string password, bool admin)
        { return "##ID" + (admin ? "0" : "1") + account.Length.ToString("00") + password.Length.ToString("00") + account + password + ";"; }

        // Liaison complète : la première connexion est faite ici (le poste voit tout de suite l'échec), puis la reconnexion est automatique.
        public bool Open(out string err)
        {
            run = true; lastSend = Environment.TickCount;
            if (!Connect(out err)) { run = false; Status = "LAN : " + err; return false; }
            StartSup(); return true;
        }
        // Compagnon : la connexion et les reprises se font en tâche de fond, sans bloquer la liaison COM.
        public void StartAsync() { run = true; lastSend = Environment.TickCount; StartSup(); }
        void StartSup() { sup = new Thread(Supervise); sup.IsBackground = true; sup.Name = "KNS"; sup.Start(); }

        public void Close()
        {
            run = false; int g = Interlocked.Increment(ref gen); LoggedIn = false; Drop(); Status = "LAN : non connecté";
        }
        void Drop() { try { lock (wl) { if (ns != null) ns.Close(); if (cl != null) cl.Close(); ns = null; cl = null; } } catch { } }

        public void Send(string s) { Raw(s); }
        void Raw(string s)
        {
            if (string.IsNullOrEmpty(s)) return;
            try { lock (wl) { if (ns == null) return; byte[] b = Civ.L1.GetBytes(s); ns.Write(b, 0, b.Length); lastSend = Environment.TickCount; } }
            catch { LoggedIn = false; }
        }

        bool Wait(string what, Func<int> get, out int res)
        {
            for (int i = 0; i < 150 && run; i++) { res = get(); if (res >= 0) return true; Thread.Sleep(20); }
            res = get(); return res >= 0;
        }
        bool Connect(out string err)
        {
            err = null; Drop(); LoggedIn = false;
            try
            {
                TcpClient c = new TcpClient(); c.NoDelay = true; IAsyncResult ar = c.BeginConnect(Host, Port, null, null);
                if (!ar.AsyncWaitHandle.WaitOne(3000)) { c.Close(); err = "pas de réponse de " + Host + ":" + Port + " (adresse IP, menu LAN du poste)"; return false; }
                c.EndConnect(ar); int g = Interlocked.Increment(ref gen); NetworkStream s = c.GetStream();
                lock (wl) { cl = c; ns = s; }
                cnRes = idRes = -1;
                Thread t = new Thread(delegate() { ReadLoop(s, g); }); t.IsBackground = true; t.Name = "KNS-lecture"; t.Start();
                Raw("##CN;"); int r;
                if (!Wait("CN", delegate { return cnRes; }, out r)) { err = "le poste ne répond pas à ##CN (KNS activé dans le menu LAN du poste ?)"; Drop(); return false; }
                if (r != 1) { err = "connexion refusée par le poste (une autre liaison KNS est déjà ouverte ?)"; Drop(); return false; }
                Raw(IdCmd(user, pass, admin));
                if (!Wait("ID", delegate { return idRes; }, out r)) { err = "pas de réponse à ##ID"; Drop(); return false; }
                if (r != 1) { err = "compte ou mot de passe refusé par le poste"; Drop(); return false; }
                LoggedIn = true; Status = "LAN : connecté"; lastQ = Environment.TickCount - 5000;
                Raw(PostLogin); return true;
            }
            catch (Exception ex) { err = ex.Message; Drop(); return false; }
        }

        void ReadLoop(NetworkStream s, int g)
        {
            byte[] b = new byte[4096]; StringBuilder sb = new StringBuilder();
            try
            {
                while (true)
                {
                    int n = s.Read(b, 0, b.Length); if (n <= 0) break; if (g != gen) return;
                    sb.Append(Civ.L1.GetString(b, 0, n));
                    int k; while ((k = sb.ToString().IndexOf(';')) >= 0) { string m = sb.ToString(0, k); sb.Remove(0, k + 1); try { Feed(m); } catch { } }
                    if (sb.Length > 20000) sb.Length = 0;
                }
            }
            catch { }
            if (g == gen) { LoggedIn = false; Status = "LAN : liaison perdue, reconnexion…"; }
        }

        // un message du poste, sans le « ; » final (public pour les essais)
        public void Feed(string m)
        {
            if (m.Length == 0) return;
            if (m[0] == '#')
            {
                if (m.StartsWith("##DD2", StringComparison.Ordinal)) { Frames++; Bandscope(m.Substring(5)); return; }
                if (m.StartsWith("##CN", StringComparison.Ordinal) && m.Length >= 5) { cnRes = m[4] == '1' ? 1 : 0; return; }
                if (m.StartsWith("##ID", StringComparison.Ordinal) && m.Length >= 5) { idRes = m[4] == '1' ? 1 : 0; return; }
                return;   // ##DD3 (scope du filtre), ##UE, ##TI, ##KN… : pas transmis
            }
            int v;
            if (m.Length == 4 && m.StartsWith("BS3", StringComparison.Ordinal) && int.TryParse(m.Substring(3), NumberStyles.None, CultureInfo.InvariantCulture, out v)) Bs3 = v;
            else if (m.Length == 4 && m.StartsWith("BS4", StringComparison.Ordinal) && int.TryParse(m.Substring(3), NumberStyles.None, CultureInfo.InvariantCulture, out v)) Bs4 = v;
            else if (m.Length == 20 && m.StartsWith("BSM0", StringComparison.Ordinal))
            {
                double a, b; if (double.TryParse(m.Substring(4, 8), NumberStyles.None, CultureInfo.InvariantCulture, out a) && double.TryParse(m.Substring(12, 8), NumberStyles.None, CultureInfo.InvariantCulture, out b)) { FixLo = a; FixHi = b; }
            }
            if (carry) { Action<string> d = Data; if (d != null) d(m + ";"); }
        }

        // ##DD2 : 640 points × 2 chiffres hexadécimaux (00 = 0 dB, 8C = -100 dB) -> 0-160 comme les Icom
        public void Bandscope(string hex)
        {
            if (hex.Length < 1280) return; Action<byte[], double, double> sc = Scope; if (sc == null) return;
            double lo, hi; if (!Range(out lo, out hi)) return;
            byte[] l = new byte[640];
            for (int i = 0; i < 640; i++)
            {
                int h = Hex(hex[i * 2]) * 16 + Hex(hex[i * 2 + 1]); if (h < 0) h = 0; if (h > 0x8C) h = 0x8C;
                l[i] = (byte)((0x8C - h) * ScopeData.Full / 0x8C);
            }
            sc(l, lo, hi);
        }
        static int Hex(char c) { return c >= '0' && c <= '9' ? c - '0' : (c >= 'A' && c <= 'F' ? c - 'A' + 10 : (c >= 'a' && c <= 'f' ? c - 'a' + 10 : 0)); }
        // CENTER (BS3 = 0) : fréquence du poste ± demi-étendue ; FIXED / AUTO SCROLL : bornes lues par BSM0
        public bool Range(out double lo, out double hi)
        {
            lo = hi = 0;
            if (Bs3 == 0)
            {
                Func<double> cf = Center; double c = cf != null ? cf() : 0; if (c < 1000 || Bs4 < 0 || Bs4 >= SpanKHz.Length) return false;
                double w = SpanKHz[Bs4] * 1000; lo = c - w / 2; hi = c + w / 2; return true;
            }
            lo = FixLo; hi = FixHi; return hi > lo;
        }

        void Supervise()
        {
            while (run)
            {
                Thread.Sleep(250); int now = Environment.TickCount;
                if (!LoggedIn)
                {
                    if (unchecked(now - lastTry) >= 5000) { lastTry = now; string e; if (!Connect(out e)) Status = "LAN : " + e + " (nouvel essai dans 5 s)"; else CatLog.Event(Ts890Net.Key, "LAN KNS : connecté à " + Host + ":" + Port); }
                    continue;
                }
                if (unchecked(now - lastSend) > 3000) Raw("PS;");      // le poste coupe après 10 s de silence
                if (unchecked(now - lastQ) > 2000) { lastQ = now; Raw("BS3;BS4;BSM0;"); }
            }
        }
    }

    // Son par le LAN (VoIP intégrée du poste) : RTP sur UDP, port 60001. Réception : PCM 16 bits mono 16 kHz joué sur la sortie par défaut ;
    // émission : micro du PC (celui de « Micro vers le poste ») envoyé du port 60002 au port 60001 du poste, seulement pendant l'émission.
    public sealed class Ts890Audio
    {
        public const int Rate = 16000, Frame = 320;
        public static bool Swap { get { return Cfg.GetBool("ts890.swap", false); } }
        UdpClient rx, tx; Thread th; RigMonitor mon, mic; volatile bool run; readonly string host; readonly Func<bool> isTx;
        ushort seq; readonly List<short> q = new List<short>(); double pos; float last; public int RxPackets, TxPackets; public string Status = "";

        public Ts890Audio(string host, Func<bool> isTx) { this.host = host; this.isTx = isTx; }

        // charge utile d'un paquet RTP -> échantillons ; fréquence 16 kHz ; octets dans l'ordre « petit boutiste » sauf si swap
        public static short[] ParseRtp(byte[] p, int len, bool swap)
        {
            if (len < 12 || (p[0] >> 6) != 2) return null;
            int off = 12 + 4 * (p[0] & 0x0F);
            if ((p[0] & 0x10) != 0) { if (len < off + 4) return null; off += 4 + 4 * ((p[off + 2] << 8) | p[off + 3]); }
            int n = (len - off) / 2; if (n <= 0) return null; short[] s = new short[n];
            for (int i = 0; i < n; i++) { int a = p[off + i * 2], b = p[off + i * 2 + 1]; s[i] = (short)(swap ? (a << 8) | b : (b << 8) | a); }
            return s;
        }
        // 320 échantillons -> paquet RTP (type 96, entête de 12 octets) ; fmt 0 = binaire décalé gros-boutiste, 1 = signé gros-boutiste, 2 = signé petit-boutiste
        public static byte[] MakeRtp(short[] s, int off, ushort seq, int fmt)
        {
            byte[] p = new byte[12 + Frame * 2]; p[0] = 0x80; p[1] = 96; p[2] = (byte)(seq >> 8); p[3] = (byte)seq; p[8] = 0x38; p[9] = 0x39; p[10] = 0x30; p[11] = 0;
            for (int i = 0; i < Frame; i++)
            {
                int v = s[off + i]; int o = 12 + i * 2;
                if (fmt == 0) { v += 32768; p[o] = (byte)(v >> 8); p[o + 1] = (byte)v; }
                else if (fmt == 1) { p[o] = (byte)(v >> 8); p[o + 1] = (byte)v; }
                else { p[o] = (byte)v; p[o + 1] = (byte)(v >> 8); }
            }
            return p;
        }

        public bool Start(bool rxOn, bool txOn)
        {
            run = true;
            try
            {
                if (rxOn)
                {
                    rx = new UdpClient(new IPEndPoint(IPAddress.Any, 60001)); mon = new RigMonitor("LAN KNS : son du poste");
                    th = new Thread(RxLoop); th.IsBackground = true; th.Name = "KNS-son"; th.Start();
                }
                if (txOn)
                {
                    string micId = MicRoute.MicId;
                    if (micId.Length == 0) Status = "émission : micro non choisi (clic droit sur PTT)";
                    else { tx = new UdpClient(new IPEndPoint(IPAddress.Any, 60002)); mic = new RigMonitor(micId, null, true, true, "LAN KNS : micro"); mic.Tap = OnMic; }
                }
                return true;
            }
            catch (Exception ex) { Status = "son : " + ex.Message; return false; }
        }
        public void Stop()
        {
            run = false;
            try { if (rx != null) rx.Close(); } catch { } try { if (tx != null) tx.Close(); } catch { }
            try { if (mic != null) { mic.Tap = null; mic.Stop(); } } catch { } try { if (mon != null) mon.Stop(); } catch { }
            rx = tx = null; mic = mon = null;
        }
        void RxLoop()
        {
            IPEndPoint ep = new IPEndPoint(IPAddress.Any, 0);
            while (run)
            {
                try { UdpClient u = rx; if (u == null) break; byte[] p = u.Receive(ref ep); short[] s = ParseRtp(p, p.Length, Swap); if (s != null) { RxPackets++; RigMonitor m = mon; if (m != null) m.Feed(s); } }
                catch { if (!run) break; Thread.Sleep(50); }
            }
        }
        // micro du PC -> 16 kHz -> paquets de 320 échantillons, seulement pendant l'émission
        void OnMic(float[] s, int n, int rate)
        {
            if (n < 2 || !run) return; double step = rate / (double)Rate; float gain = (float)(Cfg.GetInt("ts890.txgain", 25) / 100.0);
            bool on = isTx != null && isTx();
            while (pos < n - 1)
            {
                int i0 = (int)Math.Floor(pos); float a = i0 < 0 ? last : s[i0], b = s[i0 + 1]; float v = (a + (b - a) * (float)(pos - i0)) * gain;
                if (on) { if (v > 1f) v = 1f; if (v < -1f) v = -1f; q.Add((short)(v * 32767)); }
                pos += step;
            }
            pos -= n; last = s[n - 1];
            if (!on) { q.Clear(); return; }
            while (q.Count >= Frame)
            {
                short[] f = q.GetRange(0, Frame).ToArray(); q.RemoveRange(0, Frame);
                byte[] p = MakeRtp(f, 0, seq++, Cfg.GetInt("ts890.txfmt", 0)); UdpClient u = tx;
                try { if (u != null) { u.Send(p, p.Length, host, 60001); TxPackets++; } } catch { }
            }
        }
    }

    // Lien entre un poste « TS-890S » et la liaison LAN : liaison complète choisie dans Liaison, ou compagnon du COM
    public static class Ts890Net
    {
        public const string Key = "ts890";   // le poste « Kenwood TS-890S » remplace l'ancien TS-890S (même clé)
        sealed class Sess { public Ts890Lan Lan; public Ts890Audio Audio; public bool Own; }
        static readonly Dictionary<Rig, Sess> sess = new Dictionary<Rig, Sess>();
        public static Ts890Lan Pending;   // créée par MainForm juste avant Rig.Connect (liaison complète)

        public static string Pass(string stored)
        {
            if (string.IsNullOrEmpty(stored)) return "";
            try { return Encoding.UTF8.GetString(System.Security.Cryptography.ProtectedData.Unprotect(Convert.FromBase64String(stored), null, System.Security.Cryptography.DataProtectionScope.CurrentUser)); } catch { return ""; }
        }
        public static string Protect(string pass)
        {
            if (string.IsNullOrEmpty(pass)) return "";
            try { return Convert.ToBase64String(System.Security.Cryptography.ProtectedData.Protect(Encoding.UTF8.GetBytes(pass), null, System.Security.Cryptography.DataProtectionScope.CurrentUser)); } catch { return ""; }
        }
        public static bool CatCom { get { return Cfg.GetBool("ts890.catcom", false); } }   // le CAT passe par le port COM de la zone Liaison, le LAN ne sert qu'au waterfall et au son
        public static string Com { get { return Cfg.Get("ts890.com", ""); } }
        public static int Baud { get { int v = Cfg.GetInt("ts890.baud", 115200); return v < 300 ? 115200 : v; } }
        public static bool Rts { get { return Cfg.GetBool("ts890.rts", true); } }
        public static bool Dtr { get { return Cfg.GetBool("ts890.dtr", false); } }
        // ce qui manque pour connecter (null = tout est réglé)
        public static string Missing()
        {
            string h = Host.Trim(); if (h.Length == 0 || h == "127.0.0.1") return "Indiquez l'adresse IP du poste (menu LAN du poste).";
            if (User.Length == 0) return "Indiquez le compte KNS du poste."; if (Pass(Cfg.Get("ts890.pass", "")).Length == 0) return "Indiquez le mot de passe du compte KNS.";
            if (CatCom && Com.Length == 0) return "« CAT sur le port COM » est coché : choisissez le port COM.";
            return null;
        }
        public static string User { get { return Cfg.Get("ts890.user", ""); } }
        public static string Host { get { return Cfg.Get("ts890.host", ""); } }
        public static int Port { get { int p = Cfg.GetInt("ts890.port", 60000); return p < 1 || p > 65535 ? 60000 : p; } }
        public static Ts890Lan Make(string host, int port, bool carry) { return new Ts890Lan(host, port, User, Pass(Cfg.Get("ts890.pass", "")), Cfg.GetBool("ts890.admin", true), carry); }

        // appelé par Rig.Connect après l'ouverture de la liaison
        public static void Attach(Rig r)
        {
            if (r == null || r.Def == null || r.Def.Key != Key || r.Link is VirtualLink) { Pending = null; return; }
            Detach(r);
            Ts890Lan lan = Pending; Pending = null; if (lan == null) return;
            bool own = !lan.Carry;   // compagnon du COM : démarré et arrêté ici ; liaison complète : ouverte et fermée par le poste
            Rig rr = r; ScopeData sd = ScopeData.For(r.Def.Key);
            lan.Center = delegate { return rr.GetL("fa"); };
            lan.Scope = delegate(byte[] l, double lo, double hi) { sd.CommitIq(l, lo, hi); };
            bool rxA = Cfg.GetBool("ts890.audio", false), txA = Cfg.GetBool("ts890.txaudio", false);
            if (rxA || txA) { lan.PostLogin = "DD01;##VP1;"; if (lan.LoggedIn) lan.Send("##VP1;"); }
            Sess s = new Sess(); s.Lan = lan; s.Own = own; lock (sess) sess[r] = s;
            if (own) lan.StartAsync();
            if (rxA || txA) { Ts890Audio a = new Ts890Audio(lan.Host, delegate { return rr.Tx; }); a.Start(rxA, txA); s.Audio = a; }
        }
        public static void Detach(Rig r)
        {
            Sess s; lock (sess) { if (!sess.TryGetValue(r, out s)) return; sess.Remove(r); }
            try { if (s.Audio != null) { s.Audio.Stop(); } } catch { }
            try { if (s.Own && s.Lan != null) s.Lan.Close(); } catch { }
        }
        public static string Status(Rig r)
        {
            Sess s; lock (sess) { if (r == null || !sess.TryGetValue(r, out s)) return null; }
            string t = s.Lan.Status; if (s.Audio != null) t += " · son RX " + s.Audio.RxPackets + " / TX " + s.Audio.TxPackets + (s.Audio.Status.Length > 0 ? " (" + s.Audio.Status + ")" : "");
            return t + " · " + s.Lan.Frames + " balayages";
        }
        public static bool Active(Rig r) { lock (sess) return r != null && sess.ContainsKey(r); }
    }
}
