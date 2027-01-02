using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Net.Security;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Télécommande Android (application PhoneHamRadioLink) : le smartphone se connecte en Wi-Fi à ce serveur (port 7820 par défaut).
    //   • image : la face avant du poste affiché (JPEG, ~8 images/s, seulement si elle change) ; les touchers du téléphone sont rejoués sur les
    //     vrais organes de la face avant (clic, glisser, molette, clic droit = appui long) ; les menus qui s'ouvriraient sur le PC sont
    //     envoyés au téléphone sous forme de liste ;
    //   • son de réception : carte son du poste (réglage RxAudio du poste), PCM 16 bits mono 16 kHz ;
    //   • émission : bouton PTT du téléphone (maintenu) + micro du téléphone envoyé sur la carte son d'émission du poste (réglage MicRoute) ;
    //     le PTT est relâché tout de suite si le téléphone ne renouvelle plus l'appui (1,2 s), si la liaison tombe ou si le serveur s'arrête.
    // Protocole : TCP, messages [type 1 octet][longueur 4 octets, grand-boutiste][données]. Le serveur envoie 'C' + 16 octets (défi) ; le
    // téléphone répond 'H' + HMAC-SHA256(mot de passe, défi) + nom. Le mot de passe ne circule jamais.
    public class RemoteSrv : IDisposable
    {
        public static volatile bool Keyed;        // PTT tenu par la télécommande
        public static volatile bool Injecting;    // un toucher du téléphone est en cours de rejeu
        public static RemoteSrv Instance; bool hadClients; public static bool Local;      // Local : essai automatique, en boucle locale seulement, sans découverte ni carte son
        public static bool Viewing { get { RemoteSrv s = Instance; if (s == null) return false; lock (s.clients) foreach (Client c in s.clients) if (c.Auth && !c.Dead && (c.Video || c.Wins)) return true; return false; } }      // un téléphone regarde l'image : les éléments doivent rester à jour même fenêtre réduite
        public class Entry { public string Label; public bool Checked, Enabled = true; public Action Run; }

        public Control Ui; public Func<Control> GetPane; public Func<Rig> GetRig; public Func<List<string[]>> GetRadios; public Func<string> GetKey; public Func<bool> GetPortrait; public Action<string> Switch;
        public readonly int Port; public int Commands;
        readonly string pw, user; TcpListener ls, lsTls; X509Certificate2 cert; public readonly int TlsPort; volatile bool run = true;
        public static string Fingerprint = "";        // empreinte SHA-256 du certificat TLS (à comparer à la première connexion du client Windows)
        readonly Dictionary<string, int[]> fails = new Dictionary<string, int[]>();      // IP -> { échecs, fin de blocage (TickCount) }
        readonly List<Client> clients = new List<Client>();

        class Client
        {
            public TcpClient Tcp; public Stream Ns; public volatile bool Auth, Video = true, Audio, Dead, FreqPrompt; public byte[] Nonce; public string Name = "?", Who = "?";
            public readonly Queue<byte[]> Q = new Queue<byte[]>(); public byte[] Frame; public readonly Dictionary<string, byte[]> WF = new Dictionary<string, byte[]>(); public readonly Dictionary<string, int> Sig = new Dictionary<string, int>();
            public NetworkStream Raw; public volatile bool Cut;      // Cut : émission coupée sur le PC alors que l'appui tient encore ; elle ne repart qu'à l'appui suivant
            public volatile bool Wins, Res, ResetSig; public volatile int MaxW = 1500, Qual, Level = 1, Slow, Fast, UpNeed = 10, Ok; public readonly object Lk = new object(); public DateTime LastPtt = DateTime.MinValue; public string InfoSent = "";
        }

        System.Windows.Forms.Timer tWd = new System.Windows.Forms.Timer(), tRender = new System.Windows.Forms.Timer();
        RigMonitor rxMon, txMon; string rxKey = "", rxCard = "", txCard = ""; Rig keyRig; Ctl keyCtl; DateTime keyedAt; Client curClient; List<Entry> pending;
        Control cap; byte[] lastJpg, lastMsg; string lastInfo = "";
        static ImageCodecInfo jpgCodec; static EncoderParameters jpgParams;

        public RemoteSrv(Control ui, int port, string password) : this(ui, port, password, "", 0, false) { }
        // port : liaison en clair (réseau local, application Android) ; tlsPort > 0 : liaison chiffrée TLS en plus (accès par Internet) ; tlsOnly : pas de liaison en clair
        public RemoteSrv(Control ui, int port, string password, string userName, int tlsPort, bool tlsOnly)
        {
            Ui = ui; pw = password; user = userName ?? "";
            if (!(tlsPort > 0 && tlsOnly)) { ls = new TcpListener(Local ? IPAddress.Loopback : IPAddress.Any, Math.Max(0, port)); NetUtil.StartNoInherit(ls); Port = ((IPEndPoint)ls.LocalEndpoint).Port; }
            if (tlsPort > 0) { cert = LoadOrCreateCert(); lsTls = new TcpListener(IPAddress.Any, tlsPort); NetUtil.StartNoInherit(lsTls); TlsPort = ((IPEndPoint)lsTls.LocalEndpoint).Port; }
            foreach (ImageCodecInfo c in ImageCodecInfo.GetImageEncoders()) if (c.MimeType == "image/jpeg") jpgCodec = c;
            jpgParams = new EncoderParameters(1); jpgParams.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 68L);
            Instance = this;
            tWd.Interval = 250; tWd.Tick += delegate { try { Watch(); } catch (Exception ex) { CatLog.Event("télécommande", "surveillance : " + ex.Message); } }; tWd.Start();
            tRender.Interval = 120; tRender.Tick += delegate
            {
                int t0 = Environment.TickCount; try { Render(); } catch (Exception ex) { CatLog.Event("télécommande", "image : " + ex.Message); }
                DrawMs = unchecked(Environment.TickCount - t0); int iv = Math.Max(120, Math.Min(600, DrawMs * 3 / 2)); if (Math.Abs(iv - tRender.Interval) > 30) tRender.Interval = iv;      // PC lent ou grande face : les images s'espacent, la fenêtre du PC garde la main
            };
            tRender.Start();
            if (ls != null) { Thread t = new Thread(delegate() { AcceptLoop(ls, false); }); t.IsBackground = true; t.Start(); }
            if (lsTls != null) { Thread t2 = new Thread(delegate() { AcceptLoop(lsTls, true); }); t2.IsBackground = true; t2.Start(); }
            if (!Local) StartDisco();
            CatLog.Event("télécommande", "serveur en écoute : " + (ls != null ? "port " + Port + " (en clair)" : "") + (lsTls != null ? " port " + TlsPort + " (TLS, empreinte " + Fingerprint + ")" : ""));
        }

        // ---------------------------------------------------------------- découverte sur le réseau local (UDP)
        // Un client (PhoneHamRadioLink, WebHamRadioLink) qui n'est pas connecté envoie « HRL? » en diffusion UDP au port DiscoPort ; chaque HamRadioLink répond en direct « HRL1<TAB>port clair<TAB>port TLS<TAB>nom du PC ».
        // Aucun secret n'est donné (ni mot de passe, ni identifiant) ; le client ne trouve que ce qui répond, il lui reste à s'identifier comme d'habitude.
        public const int DiscoPort = 7823; System.Net.Sockets.UdpClient udp;
        void StartDisco()
        {
            try
            {
                udp = new System.Net.Sockets.UdpClient(AddressFamily.InterNetwork); NetUtil.NoInherit(udp.Client); udp.ExclusiveAddressUse = false; udp.Client.SetSocketOption(System.Net.Sockets.SocketOptionLevel.Socket, System.Net.Sockets.SocketOptionName.ReuseAddress, true);
                udp.Client.Bind(new IPEndPoint(IPAddress.Any, DiscoPort));
                Thread t = new Thread(delegate()
                {
                    while (run)
                    {
                        try
                        {
                            IPEndPoint from = new IPEndPoint(IPAddress.Any, 0); byte[] q = udp.Receive(ref from);
                            if (Encoding.ASCII.GetString(q, 0, Math.Min(q.Length, 8)).StartsWith("HRL?"))
                            {
                                byte[] a = Encoding.UTF8.GetBytes("HRL1	" + Port + "	" + TlsPort + "	" + Environment.MachineName); udp.Send(a, a.Length, from);
                            }
                        }
                        catch { if (!run) return; Thread.Sleep(50); }
                    }
                });
                t.IsBackground = true; t.Start();
            }
            catch (Exception ex) { udp = null; CatLog.Event("télécommande", "découverte UDP impossible : " + ex.Message); }
        }

        public int Clients { get { lock (clients) { int n = 0; foreach (Client c in clients) if (c.Auth) n++; return n; } } }

        public void Dispose()
        {
            run = false; if (Instance == this) Instance = null; try { tWd.Stop(); tRender.Stop(); } catch { }
            try { if (ls != null) ls.Stop(); } catch { } try { if (lsTls != null) lsTls.Stop(); } catch { } try { if (udp != null) udp.Close(); } catch { }
            ReleasePtt("serveur arrêté");
            lock (clients) { foreach (Client c in clients) Kill0(c); clients.Clear(); }
            StopRx(); StopTx();
        }

        // ---------------------------------------------------------------- réseau
        // certificat TLS auto-signé, créé une fois (data\remote.pfx) ; le client Windows le mémorise par son empreinte
        static X509Certificate2 LoadOrCreateCert()
        {
            string path = Path.Combine(Cfg.Dir ?? ".", "remote.pfx"); const string pwd = "hrl-remote";
            X509Certificate2 c = null;
            try { if (File.Exists(path)) c = new X509Certificate2(path, pwd, X509KeyStorageFlags.UserKeySet | X509KeyStorageFlags.PersistKeySet | X509KeyStorageFlags.Exportable); } catch { c = null; }
            if (c == null)
            {
                using (RSA rsa = RSA.Create())
                {
                    rsa.KeySize = 2048;
                    CertificateRequest req = new CertificateRequest("CN=HamRadioLink " + Environment.MachineName, rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
                    req.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment, false));
                    req.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(new OidCollection { new Oid("1.3.6.1.5.5.7.3.1") }, false));
                    using (X509Certificate2 tmp = req.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(10)))
                    {
                        byte[] pfx = tmp.Export(X509ContentType.Pfx, pwd); File.WriteAllBytes(path, pfx);
                        c = new X509Certificate2(pfx, pwd, X509KeyStorageFlags.UserKeySet | X509KeyStorageFlags.PersistKeySet | X509KeyStorageFlags.Exportable);
                    }
                }
            }
            using (SHA256 sh = SHA256.Create()) Fingerprint = BitConverter.ToString(sh.ComputeHash(c.RawData)).Replace("-", ""); Cfg.Set("remote.fp", Fingerprint); Cfg.Save();
            return c;
        }
        // essais de mot de passe : 5 échecs d'une même adresse = blocage 10 minutes
        static string IpOf(string who) { int i = who.LastIndexOf(':'); return i > 0 ? who.Substring(0, i) : who; }
        bool IpBlocked(string ip) { lock (fails) { int[] f; return fails.TryGetValue(ip, out f) && f[0] >= 5 && unchecked(Environment.TickCount - f[1]) < 0; } }
        void Fail(string ip) { lock (fails) { int[] f; if (!fails.TryGetValue(ip, out f)) { f = new int[2]; fails[ip] = f; } f[0]++; if (f[0] >= 5) f[1] = unchecked(Environment.TickCount + 600000); } }
        void Pass(string ip) { lock (fails) fails.Remove(ip); }

        void AcceptLoop(TcpListener l, bool tls)
        {
            while (run)
            {
                TcpClient t; try { t = l.AcceptTcpClient(); } catch { if (!run) break; Thread.Sleep(200); continue; }
                string who = "?"; try { who = t.Client.RemoteEndPoint.ToString(); } catch { }
                if (IpBlocked(IpOf(who))) { CatLog.Event("télécommande", "adresse bloquée (trop d'échecs) : " + who); try { t.Close(); } catch { } continue; }
                int n = 0, all; lock (clients) { all = clients.Count; foreach (Client k in clients) if (k.Auth) n++; } if (n >= 3 || all >= 8) { try { t.Close(); } catch { } continue; }      // trois téléphones au plus ; une connexion qui ne s'identifie pas est fermée au bout de 15 s et ne prend la place de personne
                TcpClient tc = t; bool useTls = tls;
                Thread setup = new Thread(delegate() { Setup(tc, useTls, who); }); setup.IsBackground = true; setup.Start();
            }
        }

        void Setup(TcpClient t, bool tls, string who)
        {
            Stream ns;
            try
            {
                NetUtil.Client(t, 3000); NetworkStream raw = t.GetStream(); ns = raw;
                if (tls)
                {
                    raw.ReadTimeout = 8000; SslStream ss = new SslStream(raw, false); ss.AuthenticateAsServer(cert, false, SslProtocols.Tls12, false); ns = ss;
                }
                raw.ReadTimeout = AuthMs;      // le temps de s'identifier ; sans limite ensuite
            }
            catch (Exception ex) { CatLog.Event("télécommande", "liaison refusée (" + who + ") : " + ex.Message); try { t.Close(); } catch { } return; }
            Client c = new Client(); c.Tcp = t; c.Ns = ns; c.Raw = t.GetStream(); c.Who = who;
            c.Nonce = new byte[16]; using (RNGCryptoServiceProvider r = new RNGCryptoServiceProvider()) r.GetBytes(c.Nonce);
            lock (clients) clients.Add(c);
            Thread w = new Thread(delegate() { WriterLoop(c); }); w.IsBackground = true; w.Start();
            Thread rd = new Thread(delegate() { ReaderLoop(c); }); rd.IsBackground = true; rd.Start();
            Enq(c, Msg('C', c.Nonce)); CatLog.Event("télécommande", "connexion de " + c.Who + (tls ? " (TLS)" : ""));
        }

        public static int AuthMs = 15000;
        static byte[] Msg(char type, byte[] data)
        {
            int n = data == null ? 0 : data.Length; byte[] m = new byte[5 + n]; m[0] = (byte)type; m[1] = (byte)(n >> 24); m[2] = (byte)(n >> 16); m[3] = (byte)(n >> 8); m[4] = (byte)n;
            if (n > 0) Buffer.BlockCopy(data, 0, m, 5, n); return m;
        }
        static byte[] Msg(char type, string s) { return Msg(type, Encoding.UTF8.GetBytes(s)); }

        void Enq(Client c, byte[] m) { lock (c.Lk) { while (c.Q.Count > 80) c.Q.Dequeue(); c.Q.Enqueue(m); Monitor.Pulse(c.Lk); } }
        void EnqFrame(Client c, byte[] m) { lock (c.Lk) { c.Frame = m; Monitor.Pulse(c.Lk); } }
        void Broadcast(char type, string s) { byte[] m = Msg(type, s); lock (clients) foreach (Client c in clients) if (c.Auth) Enq(c, m); }

        void WriterLoop(Client c)
        {
            try
            {
                while (!c.Dead && run)
                {
                    byte[] m = null;
                    lock (c.Lk)
                    {
                        while (!c.Dead && c.Q.Count == 0 && c.Frame == null && c.WF.Count == 0) Monitor.Wait(c.Lk, 500);
                        if (c.Q.Count > 0) m = c.Q.Dequeue(); else if (c.Frame != null) { m = c.Frame; c.Frame = null; }
                        else if (c.WF.Count > 0) { string k = null; foreach (string kk in c.WF.Keys) { k = kk; break; } m = c.WF[k]; c.WF.Remove(k); }
                    }
                    if (m != null)
                    {
                        long t0 = Environment.TickCount; c.Ns.Write(m, 0, m.Length);
                        if (m[0] == (byte)'F' || m[0] == (byte)'G') Adapt(c, unchecked(Environment.TickCount - t0));
                    }
                }
            }
            catch { }
            Kill(c);
        }

        // débit adaptatif : le temps d'écriture de la dernière image décide du palier (descente rapide, montée lente avec hystérésis)
        static readonly int[] LvPct = { 50, 50, 75, 100, 100 }, LvQ = { 50, 68, 68, 68, 85 };
        void Adapt(Client c, long ms)
        {
            if (!c.Res || c.Qual != 0) return;
            if (ms > 220) { c.Fast = 0; c.Ok = 0; if (++c.Slow >= 2) { c.Slow = 0; if (c.Level > 0) c.Level--; c.UpNeed = Math.Min(80, c.UpNeed * 2); } }
            else if (ms < 40) { c.Slow = 0; if (++c.Fast >= c.UpNeed) { c.Fast = 0; if (c.Level < LvPct.Length - 1) c.Level++; } if (++c.Ok >= 100) { c.Ok = 0; c.UpNeed = 10; } }
            else { c.Slow = 0; c.Fast = 0; }
        }

        static bool ReadExact(Stream s, byte[] b, int n) { int o = 0; while (o < n) { int k = s.Read(b, o, n - o); if (k <= 0) return false; o += k; } return true; }

        void ReaderLoop(Client c)
        {
            try
            {
                byte[] hd = new byte[5];
                while (!c.Dead && run)
                {
                    if (!ReadExact(c.Ns, hd, 5)) break;
                    int n = (hd[1] << 24) | (hd[2] << 16) | (hd[3] << 8) | hd[4]; if (n < 0 || n > 1 << 20) break;
                    byte[] d = new byte[n]; if (n > 0 && !ReadExact(c.Ns, d, n)) break;
                    char type = (char)hd[0];
                    if (!c.Auth)
                    {
                        if (type != 'H') continue;
                        bool ok = false;
                        if (n >= 32 && pw.Length > 0)
                        {
                            byte[] want; using (HMACSHA256 h = new HMACSHA256(Encoding.UTF8.GetBytes(user.Length > 0 ? user + "\n" + pw : pw))) want = h.ComputeHash(c.Nonce); ok = true; for (int i = 0; i < 32; i++) if (want[i] != d[i]) ok = false;
                            if (n > 32) c.Name = Encoding.UTF8.GetString(d, 32, n - 32);
                        }
                        if (!ok) { Fail(IpOf(c.Who)); Enq(c, Msg('X', "Identifiant ou mot de passe refusé")); CatLog.Event("télécommande", "mot de passe refusé pour " + c.Who); Thread.Sleep(1500); break; }
                        Pass(IpOf(c.Who)); c.Raw.ReadTimeout = Timeout.Infinite;
                        c.Auth = true; CatLog.Event("télécommande", c.Name + " connecté (" + c.Who + ")"); Enq(c, Msg('O', "HamRadioLink " + MainForm.Version));
                        try { Ui.BeginInvoke(new Action(delegate { SendInfo(c); byte[] lm = lastMsg; if (lm != null) EnqFrame(c, lm); })); } catch { }
                        continue;
                    }
                    Commands++;
                    switch (type)
                    {
                        case 'K': break;
                        case 'T': if (n >= 11) { int act = d[0]; float nx = BitConverter.ToSingle(d, 1), ny = BitConverter.ToSingle(d, 5); int delta = (short)(d[9] << 8 | d[10]); try { Ui.BeginInvoke(new Action(delegate { Touch(c, act, nx, ny, delta); })); } catch { } } break;
                        case 'P': if (n >= 1) { bool on = d[0] != 0; if (on) { DateTime pv = c.LastPtt; c.LastPtt = DateTime.Now; if ((c.LastPtt - pv).TotalMilliseconds > 1500) c.Cut = false; } try { Ui.BeginInvoke(new Action(delegate { Ptt(c, on); })); } catch { } } break;      // appui renouvelé trois fois par seconde ; plus de 1,5 s sans rien = nouvel appui
                        case 'M': if (Keyed && txMon != null && n >= 2) { short[] s = new short[n / 2]; Buffer.BlockCopy(d, 0, s, 0, s.Length * 2); txMon.Feed(s); } break;
                        case 'R': { string k = Encoding.UTF8.GetString(d); try { Ui.BeginInvoke(new Action(delegate { if (Switch != null) Switch(k); })); } catch { } } break;
                        case 'Q': if (n >= 4) { int idx = (d[0] << 24) | (d[1] << 16) | (d[2] << 8) | d[3]; try { Ui.BeginInvoke(new Action(delegate { PickBack(idx); })); } catch { } } break;
                        case 'A': c.Audio = n >= 1 && d[0] != 0; try { Ui.BeginInvoke(new Action(delegate { EnsureRx(c); })); } catch { } break;
                        case 'Y': if (n >= 1) c.FreqPrompt = (d[0] & 1) != 0; break;       // capacités du client : bit 1 = saisie de fréquence au clavier du téléphone
                        case 'Z': { string zs = Encoding.UTF8.GetString(d); try { Ui.BeginInvoke(new Action(delegate { SetFreqFromClient(c, zs); })); } catch { } } break;
                        case 'W': c.Wins = n >= 1 && d[0] != 0; c.ResetSig = true; try { Ui.BeginInvoke(new Action(delegate { SendWinList(c); })); } catch { } break;
                        case 'J': if (n >= 3) { int mw = (d[0] << 8) | d[1]; if (mw > 0 && mw < 200) mw = 200; c.MaxW = mw; c.Qual = Math.Min(100, (int)d[2]); c.Level = 1; c.Slow = 0; c.Fast = 0; c.UpNeed = 10; c.Res = true; c.ResetSig = true; } break;
                        case 'N': if (c.Wins && n >= 1 + d[0] + 11) { string wid = Encoding.UTF8.GetString(d, 1, d[0]); int o = 1 + d[0]; int wact = d[o]; float wx = BitConverter.ToSingle(d, o + 1), wy = BitConverter.ToSingle(d, o + 5); int wdl = (short)(d[o + 9] << 8 | d[o + 10]); try { Ui.BeginInvoke(new Action(delegate { TouchWin(c, wid, wact, wx, wy, wdl); })); } catch { } } break;
                        case 'X': if (c.Wins && n >= 2 + d[0]) { string wid = Encoding.UTF8.GetString(d, 1, d[0]); int sp = d[1 + d[0]]; int o = 2 + d[0]; string tx = Encoding.UTF8.GetString(d, o, n - o); try { Ui.BeginInvoke(new Action(delegate { KeysWin(c, wid, sp, tx); })); } catch { } } break;
                        case 'B': if (c.Wins && n >= 2 + d[0]) { string wid = Encoding.UTF8.GetString(d, 1, d[0]); bool open = d[1 + d[0]] != 0; try { Ui.BeginInvoke(new Action(delegate { OpenCloseWin(wid, open); })); } catch { } } break;
                        case 'V': c.Video = n >= 1 && d[0] != 0; if (c.Video) { try { Ui.BeginInvoke(new Action(delegate { SendInfo(c); byte[] lm = lastMsg; if (lm != null) EnqFrame(c, lm); })); } catch { } } break;
                    }
                }
            }
            catch { }
            Kill(c);
        }

        void Kill0(Client c) { c.Dead = true; try { c.Tcp.Close(); } catch { } lock (c.Lk) Monitor.PulseAll(c.Lk); }
        void Kill(Client c)
        {
            if (c.Dead && !clients.Contains(c)) return; Kill0(c); bool was; lock (clients) was = clients.Remove(c);
            if (was && c.Auth) CatLog.Event("télécommande", c.Name + " déconnecté");
            try { Ui.BeginInvoke(new Action(delegate { Watch(); EnsureRx(null); })); } catch { }
        }

        // ---------------------------------------------------------------- infos (poste actif, postes ouverts)
        string InfoText()
        {
            Rig r = GetRig != null ? GetRig() : null; string key = GetKey != null ? GetKey() : ""; StringBuilder sb = new StringBuilder();
            sb.Append("key=").Append(key).Append('\n'); sb.Append("name=").Append(r != null && r.Def != null ? CmdServer.ModelName(r.Def) : "").Append('\n');
            sb.Append("connected=").Append(r != null && r.Connected ? 1 : 0).Append('\n');
            sb.Append("rxcard=").Append(RxAudio.CardId(key).Length > 0 ? 1 : 0).Append('\n'); sb.Append("txcard=").Append(MicRoute.CardFor(key).Length > 0 ? 1 : 0).Append('\n');
            sb.Append("ptt=").Append(r != null && r.Def != null && r.Def.Find("ptt") != null ? 1 : 0).Append('\n'); sb.Append("keyed=").Append(Keyed ? 1 : 0).Append('\n'); sb.Append("touch5=1\nwins=1\nres=1\n");      // capacité : ordre tactile 5 (appui long) compris
            sb.Append("radios="); if (GetRadios != null) { bool first = true; foreach (string[] a in GetRadios()) { if (!first) sb.Append('|'); first = false; sb.Append(a[0]).Append(':').Append(a[1]); } }
            return sb.ToString();
        }
        void SendInfo(Client c) { string t = InfoText(); lastInfo = t; Enq(c, Msg('I', t)); }

        // ---------------------------------------------------------------- surveillance (fil de l'interface)
        void Watch()
        {
            if (Keyed)
            {
                bool alive = false; DateTime now = DateTime.Now; lock (clients) foreach (Client c in clients) if (c.Auth && !c.Dead && (now - c.LastPtt).TotalMilliseconds < 1200) alive = true;
                if (!alive) ReleasePtt("appui non renouvelé par le téléphone");
                else if (keyRig != null && !keyRig.Tx && (now - keyedAt).TotalSeconds > 4 && !keyRig.PttByButton) { lock (clients) foreach (Client c in clients) if ((now - c.LastPtt).TotalMilliseconds < 1500) c.Cut = true; ReleasePtt("le poste n'émet plus"); }
            }
            Orphans();
            bool anyCl = false; lock (clients) foreach (Client c in clients) if (c.Auth && !c.Dead) { anyCl = true; break; }
            if (tRender.Enabled != anyCl) tRender.Enabled = anyCl;      // aucun téléphone connecté : ni image ni texte d'état construits
            if (!anyCl) { if (hadClients) { hadClients = false; lastInfo = null; EnsureRx(null); } return; }
            hadClients = true; string info = InfoText(); if (info != lastInfo) { lastInfo = info; byte[] m = Msg('I', info); lock (clients) foreach (Client c in clients) if (c.Auth) Enq(c, m); EnsureRx(null); }
        }

        // Un téléphone a disparu (réseau coupé, application fermée) : ce qu'il tenait est lâché. Une émission lancée en touchant la face (PTT ou MOX) s'arrête ; un élément resté appuyé
        // (flèche de la molette qui défile, curseur) est relâché en dehors de lui-même, donc sans déclencher sa commande.
        Rig faceRig; Client faceBy, capBy, capWinBy; Point capPt; Control capPane;
        public static void FaceKeyed(Rig r) { RemoteSrv s = Instance; if (Injecting && s != null && s.curClient != null && r != null) { s.faceRig = r; s.faceBy = s.curClient; } }
        void Orphans()
        {
            if (faceRig != null)
            {
                Rig fr = faceRig; if (!fr.Tx && !fr.PttByButton) { faceRig = null; faceBy = null; }
                else if (faceBy == null || faceBy.Dead) { faceRig = null; faceBy = null; fr.StopTx("le téléphone qui l'avait lancée a disparu"); if (fr.Def != null) AlertLog.Add(fr.Def.Name, "Émission coupée : le téléphone qui l'avait lancée s'est déconnecté."); }
            }
            if ((cap != null || freqHold != null) && capBy != null && capBy.Dead)
            {
                Control k = cap; cap = null; freqHold = null; capBy = null;
                if (k != null && !k.IsDisposed && k.IsHandleCreated) { Injecting = true; try { SendMessage(k.Handle, WM_LBUTTONUP, IntPtr.Zero, Pack(-5000, -5000)); } finally { Injecting = false; } CatLog.Event("télécommande", "téléphone perdu pendant un appui : élément relâché"); }
            }
            if (capWin != IntPtr.Zero && capWinBy != null && capWinBy.Dead)
            {
                IntPtr h = capWin; capWin = IntPtr.Zero; capWinBy = null; bool list = listDrag; listDrag = false;
                if (!list) { Injecting = true; try { SendMessage(h, WM_LBUTTONUP, IntPtr.Zero, Pack(-5000, -5000)); } finally { Injecting = false; } }
            }
        }

        // ---------------------------------------------------------------- image
        class Enc { public byte[] Jpg; public int Sig; }
        static byte[] Jpeg(Bitmap src, int maxW, int q)
        {
            Bitmap use = src, small = null;
            if (maxW > 0 && src.Width > maxW) { int w = maxW, h = Math.Max(1, (int)Math.Round(src.Height * (double)maxW / src.Width)); small = new Bitmap(w, h, PixelFormat.Format32bppRgb); using (Graphics g = Graphics.FromImage(small)) { g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic; g.DrawImage(src, 0, 0, w, h); } use = small; }
            try
            {
                using (EncoderParameters ep = new EncoderParameters(1))
                {
                    ep.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, (long)q);
                    using (MemoryStream ms = new MemoryStream()) { use.Save(ms, jpgCodec, ep); return ms.ToArray(); }
                }
            }
            finally { if (small != null) small.Dispose(); }
        }
        static int SigOf(byte[] b) { unchecked { int h = b.Length; for (int i = 0; i < b.Length; i += 3) h = h * 16777619 ^ b[i]; return h; } }

        // réglage d'image d'un client : (largeur max, qualité) ; sans « J » = comportement d'origine (1500 px, qualité 68)
        static void Setting(Client c, int realW, out int w, out int q)
        {
            if (!c.Res) { w = 1500; q = 68; return; }
            int cap = c.MaxW > 0 ? Math.Min(realW, c.MaxW) : realW;
            if (c.Qual > 0) { w = c.MaxW > 0 ? c.MaxW : 0; q = c.Qual; return; }
            int lv = Math.Max(0, Math.Min(LvPct.Length - 1, c.Level)); w = Math.Max(200, cap * LvPct[lv] / 100); q = LvQ[lv];
        }

        // envoie une image (face ou fenêtre) à chaque client concerné, encodée une seule fois par réglage distinct
        void Distribute(Bitmap bmp, string id, List<Client> targets)
        {
            Dictionary<long, Enc> cache = new Dictionary<long, Enc>();
            foreach (Client c in targets)
            {
                if (c.Dead) continue; int w, q; Setting(c, bmp.Width, out w, out q); long key = (long)w * 1000 + q; Enc e;
                if (!cache.TryGetValue(key, out e)) { e = new Enc(); e.Jpg = Jpeg(bmp, w, q); e.Sig = SigOf(e.Jpg); cache[key] = e; if (id == "" && !c.Res) { lastJpg = e.Jpg; lastMsg = Msg('F', e.Jpg); } }
                string sk = id == "" ? "F" : "W:" + id; int old;
                if (c.Sig.TryGetValue(sk, out old) && old == e.Sig) continue;
                c.Sig[sk] = e.Sig;
                if (id == "") EnqFrame(c, Msg('F', e.Jpg));
                else { byte[] ib = Encoding.UTF8.GetBytes(id), d = new byte[1 + ib.Length + e.Jpg.Length]; d[0] = (byte)ib.Length; Buffer.BlockCopy(ib, 0, d, 1, ib.Length); Buffer.BlockCopy(e.Jpg, 0, d, 1 + ib.Length, e.Jpg.Length); byte[] m = Msg('G', d); lock (c.Lk) { c.WF[id] = m; Monitor.Pulse(c.Lk); } }
            }
        }

        void Render()
        {
            List<Client> vids = new List<Client>(), wins = new List<Client>();
            lock (clients) foreach (Client c in clients) if (c.Auth && !c.Dead) { if (c.ResetSig) { c.ResetSig = false; c.Sig.Clear(); } if (c.Video) vids.Add(c); if (c.Wins) wins.Add(c); }
            if (vids.Count > 0) RenderFace(vids);
            if (wins.Count > 0) RenderWins(wins);
        }

        // Control.DrawToBitmap peint les éléments dans l'ordre inverse de l'empilement (les cadres recouvrent les boutons) : on les dessine un par un, du fond vers le dessus,
        // chacun directement à sa place dans l'image (une image intermédiaire par élément prenait trois fois plus de temps, pendant lequel la fenêtre du PC ne répond pas)
        internal static void PaintFace(Control pane, Bitmap bmp)
        {
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(T.Bg); IntPtr dc = g.GetHdc();
                try
                {
                    for (int i = pane.Controls.Count - 1; i >= 0; i--)
                    {
                        Control c = pane.Controls[i]; if (!c.Visible || c.Width < 1 || c.Height < 1) continue;
                        int st = SaveDC(dc);
                        try { SetViewportOrgEx(dc, c.Left, c.Top, IntPtr.Zero); IntersectClipRect(dc, 0, 0, c.Width, c.Height); SendMessage(c.Handle, WM_PRINT, dc, new IntPtr(PRF_NONCLIENT | PRF_CLIENT | PRF_ERASEBKGND | PRF_CHILDREN)); }
                        finally { RestoreDC(dc, st); }
                    }
                }
                finally { g.ReleaseHdc(dc); }
            }
        }
        const int WM_PRINT = 0x317, PRF_NONCLIENT = 2, PRF_CLIENT = 4, PRF_ERASEBKGND = 8, PRF_CHILDREN = 16;
        [DllImport("gdi32.dll")] static extern int SaveDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern bool RestoreDC(IntPtr dc, int n);
        [DllImport("gdi32.dll")] static extern bool SetViewportOrgEx(IntPtr dc, int x, int y, IntPtr old);
        [DllImport("gdi32.dll")] static extern int IntersectClipRect(IntPtr dc, int l, int t, int r, int b);

        void RenderFace(List<Client> vids)
        {
            Control pane = GetPane != null ? GetPane() : null; if (pane == null || pane.IsDisposed || !pane.IsHandleCreated || pane.Width < 100 || pane.Height < 50) return;
            using (Bitmap bmp = new Bitmap(pane.Width, pane.Height, PixelFormat.Format32bppRgb))      // 32 bits : dessin et mise à l'échelle plus rapides qu'en 24, même image
            {
                System.Diagnostics.Stopwatch dw = System.Diagnostics.Stopwatch.StartNew(); PaintFace(pane, bmp); InlineDraw(pane, bmp); PaintMs = (int)dw.ElapsedMilliseconds;
                Rectangle cr = FaceCrop(pane);
                if (cr.Width == pane.Width && cr.Height == pane.Height) Distribute(bmp, "", vids);
                else using (Bitmap cb = bmp.Clone(cr, bmp.PixelFormat)) Distribute(cb, "", vids);
            }
        }
        // menus déroulants (liste de choix d'un organe) : le menu reste dans l'image de la face, à sa place comme sur le PC, au lieu d'une grande boîte de choix sur le téléphone
        ContextMenuStrip inlineMenu; ToolStripItem inlineDown; bool inlineArmed, inlineSwallow;
        public static bool PreferPc() { RemoteSrv s = Instance; return Injecting && s != null && s.curClient != null; }
        public static bool Inline(ContextMenuStrip m, Control c, Point p)
        {
            RemoteSrv s = Instance; if (!Injecting || s == null || s.curClient == null) return false;
            m.Show(c, p); s.inlineMenu = m; s.inlineDown = null; s.inlineArmed = false; s.inlineSwallow = false; m.Closed += delegate { if (s.inlineMenu == m) s.inlineMenu = null; }; return true;
        }
        void InlineDraw(Control pane, Bitmap bmp)
        {
            ContextMenuStrip m = inlineMenu; if (m == null || m.IsDisposed || !m.Visible || m.Width < 2 || m.Height < 2) return;
            try { using (Bitmap tmp = new Bitmap(m.Width, m.Height, PixelFormat.Format24bppRgb)) { m.DrawToBitmap(tmp, new Rectangle(0, 0, m.Width, m.Height)); Point o = pane.PointToClient(m.Bounds.Location); using (Graphics g = Graphics.FromImage(bmp)) g.DrawImage(tmp, o); } } catch { }
        }
        // touché pendant qu'un menu est ouvert : vrai si le menu l'a traité ; un appui hors du menu le ferme
        bool InlineTouch(Control pane, Point pt, int act)
        {
            ContextMenuStrip m = inlineMenu; if (m == null || m.IsDisposed || !m.Visible) { inlineMenu = null; return false; }
            if (act == 1 || act == 3 || act == 4 || act == 5) return true;
            Point sp = pane.PointToScreen(pt); bool inside = m.Bounds.Contains(sp);
            if (act == 0) { inlineArmed = true; inlineDown = inside ? m.GetItemAt(m.PointToClient(sp)) : null; if (!inside) { inlineSwallow = true; m.Close(); inlineMenu = null; } return true; }
            if (!inlineArmed) return true;      // le relâchement qui a ouvert le menu
            inlineArmed = false; if (inlineSwallow) { inlineSwallow = false; return true; }
            ToolStripItem it = inside ? m.GetItemAt(m.PointToClient(sp)) : null; ToolStripItem dn = inlineDown; inlineDown = null;
            if (it != null && it == dn && it.Enabled) { m.Close(); inlineMenu = null; it.PerformClick(); }
            return true;
        }
        // 2.05 : poste en vue smartphone = seul l'écran étroit (rectangle englobant des éléments) part vers le téléphone, qui l'affiche dans la longueur
        internal int DrawMs, PaintMs;      // durée de la dernière image (dessin et envoi), et du dessin seul, en ms
        internal Rectangle FaceCrop(Control pane)
        {
            Rectangle full = new Rectangle(0, 0, pane.Width, pane.Height);
            Rectangle u = Rectangle.Empty; foreach (Control c in pane.Controls) { if (!c.Visible || c.Width < 1 || c.Height < 1) continue; u = u.IsEmpty ? c.Bounds : Rectangle.Union(u, c.Bounds); }
            if (u.IsEmpty) return full;
            bool tall = u.Height > u.Width * 1.25; if (!tall && !(GetPortrait != null && GetPortrait())) return full;   // poste marqué smartphone, ou face plus haute que large (créée à la main)
            u.Inflate(6, 6); u.Intersect(full); return u.Width < 40 || u.Height < 40 ? full : u;
        }

        // ---------------------------------------------------------------- fenêtres annexes (liste blanche) pour les clients qui ont activé « W »
        // toutes les fenêtres visibles de HamRadioLink (fenêtres WinForms et fenêtres natives : Ouvrir / Enregistrer sous, boîtes de message...) sont diffusées aux clients qui ont activé « W »
        [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr h, IntPtr hdc, uint flags);
        delegate bool EnumProc(IntPtr h, IntPtr l);
        [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc cb, IntPtr l);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
        [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h, out RECT r);
        [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h, ref Point p);
        [DllImport("user32.dll")] static extern bool ScreenToClient(IntPtr h, ref Point p);
        [DllImport("user32.dll")] static extern IntPtr ChildWindowFromPointEx(IntPtr h, Point p, uint flags);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder sb, int n);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder sb, int n);
        [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] static extern bool IsDialogMessage(IntPtr h, ref Message m);
        [DllImport("user32.dll")] static extern bool GetGUIThreadInfo(uint tid, ref GUITHREADINFO gi);
        [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
        [StructLayout(LayoutKind.Sequential)] struct GUITHREADINFO { public int cbSize, flags; public IntPtr hwndActive, hwndFocus, hwndCapture, hwndMenuOwner, hwndMoveSize, hwndCaret; public RECT rcCaret; }
        class Win { public IntPtr H; public Form F; public string Title = ""; }

        // identifiant stable : noms connus, « j:<Type> » (journal), « f:<Type> » (autres fenêtres), « n:<classe>:<titre> » (fenêtres natives)
        static string KnownId(Form f)
        {
            string ns = f.GetType().Namespace ?? "", n = f.GetType().Name; bool root = ns == typeof(RemoteSrv).Namespace;
            if (n == "MainForm" || n == "ContestButton") return null;      // la face avant a déjà son image ; le bouton volant est toujours là, ce n'est pas une fenêtre qui s'ouvre
            if (n == "AcomForm") return "ampli";
            if (n == "AcomManagerForm") return "ampligest";
            if (root && n == "MonitorForm") return "cat";
            if (root && (n == "MenuDlg" || n == "Ftdx10MenuForm" || n == "IcomMenuForm" || n == "KwElMenuForm")) return "menu";
            if (root && n == "MicEqForm") return "meq";
            if (ns.EndsWith("Journal")) return n == "LogbookForm" ? "journal" : n == "QsoForm" ? "qso" : "j:" + n;
            return "f:" + n;
        }
        static string Txt(IntPtr h) { StringBuilder sb = new StringBuilder(256); GetWindowText(h, sb, 256); return sb.ToString(); }
        static string Cls(IntPtr h) { StringBuilder sb = new StringBuilder(128); GetClassName(h, sb, 128); return sb.ToString(); }
        static readonly string[] SkipClass = { "ComboLBox", "tooltips_class32", "IME", "MSCTFIME UI", "SysShadow", "CiceroUIWndFrame" };
        Dictionary<string, Win> OpenWins()
        {
            Dictionary<string, Win> d = new Dictionary<string, Win>(); uint me = (uint)Process.GetCurrentProcess().Id; IntPtr mainH = Ui != null && Ui.IsHandleCreated ? Ui.FindForm().Handle : IntPtr.Zero;
            EnumWindows(delegate(IntPtr h, IntPtr l)
            {
                uint pid; GetWindowThreadProcessId(h, out pid); if (pid != me || h == mainH || (inlineMenu != null && !inlineMenu.IsDisposed && inlineMenu.IsHandleCreated && h == inlineMenu.Handle) || !IsWindowVisible(h) || IsIconic(h)) return true;
                RECT r; if (!GetWindowRect(h, out r) || r.R - r.L < 30 || r.B - r.T < 20) return true;
                Form f = Control.FromHandle(h) as Form; string id, title = Txt(h);
                if (f != null) { id = KnownId(f); if (id == null) return true; }
                else { string cn = Cls(h); foreach (string sk in SkipClass) if (cn.StartsWith(sk, StringComparison.Ordinal)) return true; id = "n:" + cn + ":" + (title.Length > 40 ? title.Substring(0, 40) : title); }
                string baseId = id; int k = 2; while (d.ContainsKey(id)) id = baseId + "#" + (k++);
                Win w = new Win(); w.H = h; w.F = f; w.Title = f != null ? f.Text : title; d[id] = w; return true;
            }, IntPtr.Zero);
            return d;
        }
        string winList = ""; List<string> winIds = new List<string>();
        string WinListText(Dictionary<string, Win> d) { StringBuilder sb = new StringBuilder(); foreach (KeyValuePair<string, Win> k in d) { if (sb.Length > 0) sb.Append('\n'); sb.Append(k.Key).Append('\t').Append(k.Value.Title.Replace('\t', ' ').Replace('\n', ' ')); } return sb.ToString(); }
        void SendWinList(Client c) { Enq(c, Msg('L', WinListText(OpenWins()))); }

        static Bitmap Shot(Win w)
        {
            RECT wr, cr; if (!GetWindowRect(w.H, out wr) || !GetClientRect(w.H, out cr)) return null; int ww = wr.R - wr.L, wh = wr.B - wr.T, cw = cr.R - cr.L, ch = cr.B - cr.T;
            Point co = Point.Empty; ClientToScreen(w.H, ref co); if (cw < 20 || ch < 20 || ww < 20 || wh < 20) return null;
            using (Bitmap full = new Bitmap(ww, wh, PixelFormat.Format24bppRgb))
            {
                using (Graphics g = Graphics.FromImage(full)) { IntPtr hdc = g.GetHdc(); try { PrintWindow(w.H, hdc, 2); } finally { g.ReleaseHdc(hdc); } }
                Rectangle r = Rectangle.Intersect(new Rectangle(co.X - wr.L, co.Y - wr.T, cw, ch), new Rectangle(0, 0, full.Width, full.Height)); if (r.Width < 10 || r.Height < 10) return null;
                return full.Clone(r, PixelFormat.Format24bppRgb);
            }
        }

        // listes déroulantes (ComboLBox) : fenêtres à part sur le PC ; elles sont dessinées dans l'image de la fenêtre qui les porte, à leur place, et reçoivent les touchers
        List<IntPtr> ComboPopups()
        {
            List<IntPtr> l = new List<IntPtr>(); uint me = (uint)Process.GetCurrentProcess().Id;
            EnumWindows(delegate(IntPtr h, IntPtr p) { uint pid; GetWindowThreadProcessId(h, out pid); if (pid == me && IsWindowVisible(h) && Cls(h) == "ComboLBox") l.Add(h); return true; }, IntPtr.Zero);
            return l;
        }
        void Overlay(Win w, Bitmap b)
        {
            Point co = Point.Empty; ClientToScreen(w.H, ref co);
            foreach (IntPtr ph in ComboPopups())
            {
                RECT r; if (!GetWindowRect(ph, out r) || r.R - r.L < 4 || r.B - r.T < 4) continue;
                try { using (Bitmap pb = new Bitmap(r.R - r.L, r.B - r.T, PixelFormat.Format24bppRgb)) { using (Graphics pg = Graphics.FromImage(pb)) { IntPtr hdc = pg.GetHdc(); try { PrintWindow(ph, hdc, 2); } finally { pg.ReleaseHdc(hdc); } } using (Graphics g = Graphics.FromImage(b)) g.DrawImage(pb, r.L - co.X, r.T - co.Y); } } catch { }
            }
        }
        IntPtr ComboAt(Point sp)
        {
            foreach (IntPtr ph in ComboPopups()) { RECT r; if (GetWindowRect(ph, out r) && sp.X >= r.L && sp.X < r.R && sp.Y >= r.T && sp.Y < r.B) return ph; }
            return IntPtr.Zero;
        }
        void RenderWins(List<Client> wins)
        {
            Dictionary<string, Win> d = OpenWins();
            foreach (string gone in winIds.ToList()) if (!d.ContainsKey(gone))
            {
                byte[] m = Msg('D', gone); foreach (Client c in wins) { Enq(c, m); c.Sig.Remove("W:" + gone); lock (c.Lk) c.WF.Remove(gone); }
            }
            string lt = WinListText(d); bool changed = lt != winList; winList = lt; winIds = d.Keys.ToList(); if (changed) { byte[] m = Msg('L', lt); foreach (Client c in wins) Enq(c, m); }
            foreach (KeyValuePair<string, Win> k in d)
            {
                Bitmap b = null; try { b = Shot(k.Value); if (b != null) { Overlay(k.Value, b); Distribute(b, k.Key, wins); } } catch (Exception ex) { CatLog.Event("télécommande", "fenêtre " + k.Key + " : " + ex.Message); } finally { if (b != null) b.Dispose(); }
            }
        }

        // ouverture demandée par un client : seulement ampli, moniteur CAT et journal (jamais un sélecteur de fichier) ; fermeture : toutes sauf le journal
        public Func<string, bool> OpenWin;      // fourni par la fenêtre principale
        void OpenCloseWin(string id, bool open)
        {
            try
            {
                if (open) { if (OpenWin != null && OpenWin(id)) CatLog.Event("télécommande", "fenêtre ouverte à distance : " + id); return; }
                if (id == "journal") return; Win w; if (!OpenWins().TryGetValue(id, out w)) return;
                if (w.F != null) w.F.Close(); else PostMessage(w.H, 0x10, IntPtr.Zero, IntPtr.Zero);
                CatLog.Event("télécommande", "fenêtre fermée à distance : " + id);
            }
            catch (Exception ex) { CatLog.Event("télécommande", "fenêtre " + id + " : " + ex.Message); }
        }

        // clavier : « X » [idLen][id][touche spéciale][texte UTF-8] ; jamais pour le moniteur CAT (saisie de trames)
        const int WM_KEYDOWN = 0x100, WM_KEYUP = 0x101, WM_CHAR = 0x102;
        // 1 Entrée, 2 Tab, 3 Retour arrière, 4 Suppr, 5 gauche, 6 droite, 7 haut, 8 bas, 9 début, 10 fin, 11 page haut, 12 page bas, 13 Maj+Tab, 14 Échap
        static readonly int[] SpecVk = { 0, 0x0D, 0x09, 0x08, 0x2E, 0x25, 0x27, 0x26, 0x28, 0x24, 0x23, 0x21, 0x22, 0x09, 0x1B };
        void KeysWin(Client c, string id, int special, string text)
        {
            if (id == "cat") return; Win w; if (!OpenWins().TryGetValue(id, out w)) return; curClient = c;
            try
            {
                Injecting = true; IntPtr t = w.H;
                if (w.F != null) { Control tc = w.F; while (tc is ContainerControl) { Control a = ((ContainerControl)tc).ActiveControl; if (a == null || a == tc) break; tc = a; } if (tc.IsHandleCreated) t = tc.Handle; }
                else { uint pid; uint tid = GetWindowThreadProcessId(w.H, out pid); GUITHREADINFO gi = new GUITHREADINFO(); gi.cbSize = Marshal.SizeOf(typeof(GUITHREADINFO)); if (GetGUIThreadInfo(tid, ref gi) && gi.hwndFocus != IntPtr.Zero) t = gi.hwndFocus; }
                foreach (char ch in text) if (ch >= 32 && ch != 127) SendMessage(t, WM_CHAR, new IntPtr(ch), new IntPtr(1));
                if (special > 0 && special < SpecVk.Length)
                {
                    int vk = SpecVk[special]; bool shift = special == 13; if (shift) keybd_event(0x10, 0, 0, UIntPtr.Zero);
                    try
                    {
                        Message m = Message.Create(t, WM_KEYDOWN, new IntPtr(vk), new IntPtr(1)); bool done;
                        if (w.F != null) { Control tcc = Control.FromHandle(t); done = tcc != null && tcc.PreProcessMessage(ref m); }
                        else done = IsDialogMessage(w.H, ref m);
                        if (!done) { SendMessage(t, WM_KEYDOWN, new IntPtr(vk), new IntPtr(1)); SendMessage(t, WM_KEYUP, new IntPtr(vk), new IntPtr(unchecked((int)0xC0000001))); }
                    }
                    finally { if (shift) keybd_event(0x10, 0, 2, UIntPtr.Zero); }
                }
            }
            catch (Exception ex) { CatLog.Event("télécommande", "clavier fenêtre : " + ex.Message); }
            finally { Injecting = false; curClient = null; }
        }
        [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, int flags, UIntPtr extra);

        IntPtr capWin;
        // listes (préréglages de l'égaliseur, mémoires…) : un glisser vertical d'un doigt les fait défiler comme sur un téléphone ; un appui bref sans glisser sélectionne la ligne
        bool listDrag, listMoved; int listY, listAcc; Point listLp, listSp;
        static int ListStep(Control c) { ListBox lb = c as ListBox; if (lb != null) return Math.Max(12, lb.ItemHeight); ListView lv = c as ListView; if (lv != null) return Math.Max(12, lv.Items.Count > 0 ? lv.Items[0].Bounds.Height : 18); return 0; }
        // fenêtre fille la plus profonde sous un point (coordonnées du client de h)
        static IntPtr DeepestH(IntPtr h, ref Point p)
        {
            for (int i = 0; i < 12; i++)
            {
                IntPtr ch = ChildWindowFromPointEx(h, p, 1 | 2); if (ch == IntPtr.Zero || ch == h) break;
                Point sp = p; ClientToScreen(h, ref sp); ScreenToClient(ch, ref sp); p = sp; h = ch;
            }
            return h;
        }
        void TouchWin(Client c, string id, int act, float nx, float ny, int delta)
        {
            Win w; if (!OpenWins().TryGetValue(id, out w)) return; curClient = c;
            try
            {
                RECT cr; if (!GetClientRect(w.H, out cr)) return;
                Point pt = new Point((int)Math.Round(nx * (cr.R - cr.L)), (int)Math.Round(ny * (cr.B - cr.T)));
                IntPtr h; Point lp = pt;
                if (capWin != IntPtr.Zero && (act == 1 || act == 2)) { h = capWin; Point sp0 = pt; ClientToScreen(w.H, ref sp0); lp = sp0; ScreenToClient(h, ref lp); }
                else { Point s0 = pt; ClientToScreen(w.H, ref s0); IntPtr pp = ComboAt(s0); if (pp != IntPtr.Zero) { h = pp; lp = s0; ScreenToClient(h, ref lp); } else h = DeepestH(w.H, ref lp); }
                // moniteur CAT : défilement et cases seulement, jamais de saisie ni d'envoi de trame au poste
                if (id == "cat") { Control hc = Control.FromHandle(h); if (hc is TextBox || (hc is Button && ((Button)hc).Text == "Envoyer")) return; }
                Point sp = pt; ClientToScreen(w.H, ref sp);
                switch (act)
                {
                    case 0:
                        capWin = h; capWinBy = c; { Control lc = Control.FromHandle(h); listDrag = ListStep(lc) > 0; }
                        if (listDrag) { listMoved = false; listY = pt.Y; listAcc = 0; listLp = lp; listSp = sp; }
                        else WPost(h, WM_LBUTTONDOWN, MK_LBUTTON, lp, sp);
                        break;
                    case 1:
                        if (listDrag)
                        {
                            int step = ListStep(Control.FromHandle(h)); listAcc += listY - pt.Y; listY = pt.Y; if (Math.Abs(listAcc) > 8) listMoved = true;
                            while (listMoved && step > 0 && Math.Abs(listAcc) >= step) { int dir = listAcc > 0 ? -1 : 1; listAcc += dir * step; WPost(h, WM_MOUSEWHEEL, (dir * 40 & 0xFFFF) << 16, lp, sp); }      // doigt vers le haut = liste vers le bas (une ligne par hauteur de ligne)
                        }
                        else WPost(h, WM_MOUSEMOVE, MK_LBUTTON, lp, sp);
                        break;
                    case 2:
                        if (listDrag) { listDrag = false; if (!listMoved) { WPost(h, WM_LBUTTONDOWN, MK_LBUTTON, listLp, listSp); WPost(h, WM_LBUTTONUP, 0, listLp, listSp); } }
                        else WPost(h, WM_LBUTTONUP, 0, lp, sp);
                        capWin = IntPtr.Zero; break;
                    case 3: case 5: WPost(h, WM_RBUTTONDOWN, MK_RBUTTON, lp, sp); WPost(h, WM_RBUTTONUP, 0, lp, sp); break;
                    case 4: WPost(h, WM_MOUSEWHEEL, (delta & 0xFFFF) << 16, lp, sp); break;
                }
            }
            catch (Exception ex) { CatLog.Event("télécommande", "toucher fenêtre : " + ex.Message); }
            curClient = null;
        }
        void WPost(IntPtr h, int msg, int wp, Point lp, Point sp)
        {
            IntPtr l = msg == WM_MOUSEWHEEL ? Pack(sp.X, sp.Y) : Pack(lp.X, lp.Y);
            Injecting = true; try { SendMessage(h, msg, new IntPtr(wp), l); } finally { Injecting = false; }
        }

        // ---------------------------------------------------------------- touchers rejoués sur la face avant
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
        const int WM_MOUSEMOVE = 0x200, WM_LBUTTONDOWN = 0x201, WM_LBUTTONUP = 0x202, WM_RBUTTONDOWN = 0x204, WM_RBUTTONUP = 0x205, WM_MOUSEWHEEL = 0x20A, MK_LBUTTON = 1, MK_RBUTTON = 2;
        static readonly string[] WinOk = { "menu", "meqwin", "icmenu" };      // permises à un client qui a activé « W » (la fenêtre s'ouvre sur le PC et lui est renvoyée)
        static readonly string[] Blocked = { "poff", "menu", "rosmeas", "meqwin", "icmenu" };   // ouvrent une fenêtre ou une question sur le PC : refusés à distance

        Control freqHold; Point freqPt; bool freqForwarded;
        static bool IsFreq(Control ch) { HW w = ch as HW; return w != null && w.Def != null && w.Def.K == Kind.Freq; }
        // saisie d'une fréquence au clavier du téléphone : « K » = demande (id, libellé, fréquence en Hz), « Z » = réponse (id, Hz)
        void OfferFreq(Client c, Control ch)
        {
            Rig rig = GetRig != null ? GetRig() : null; HW w = ch as HW; if (rig == null || w == null) return;
            HFreq h = w as HFreq; string id = h != null ? h.Side : w.Def.Id, label = id == "fa" ? "VFO A" : id == "fb" ? "VFO B" : id;
            Enq(c, Msg('K', id + "\n" + label + "\n" + rig.GetL(rig.Vfo(id))));
        }
        void SetFreqFromClient(Client c, string s)
        {
            Rig rig = GetRig != null ? GetRig() : null; string[] p = s.Split('\n'); long f;
            if (rig == null || rig.Def == null || p.Length < 2 || !long.TryParse(p[1].Trim(), out f)) return;
            Ctl ct = rig.Def.Find(p[0]); if (ct == null || ct.K != Kind.Freq) return;
            if (Cfg.GetBool("lock." + rig.Def.Key + "." + rig.FreqCase(rig.Vfo(ct.Id)), false)) { Enq(c, Msg('E', "Cet afficheur de fréquence est verrouillé dans HamRadioLink")); return; }
            if (!rig.Connected) { Enq(c, Msg('E', "Poste non connecté")); return; }
            if (f < 1000 || f > rig.Def.MaxFreq) { Enq(c, Msg('E', "Fréquence hors des limites du poste")); return; }
            rig.Set(rig.Def.Find(rig.Vfo(ct.Id)) ?? ct, f.ToString()); CatLog.Event(rig.Def.Key, "télécommande : fréquence " + ct.Id + " = " + f + " Hz (clavier du téléphone)");
        }

        Control Hit(Control pane, Point pt, Client cl = null)
        {
            if (pane.Parent is IC7760.MainForm)
            {   // face de l'IC-7760 : éléments propres à sa fenêtre (pas des HW) ; le téléphone a son propre bouton d'émission, la touche PTT de la face n'est pas commandée
                Control cur = pane; Point lp = pt;
                while (true) { Control k = cur.GetChildAtPoint(lp, GetChildAtPointSkip.Invisible); if (k == null) break; lp = new Point(lp.X - k.Left, lp.Y - k.Top); cur = k; }
                if (cur == pane || !cur.IsHandleCreated) return null; IC7760.Btn pb = cur as IC7760.Btn; if (pb != null && pb.PttLook) return null; return cur;
            }
            Control ch = pane.GetChildAtPoint(pt, GetChildAtPointSkip.Invisible); HW w = ch as HW; if (w == null || w.Def == null || !ch.IsHandleCreated) return null;
            foreach (string b in Blocked) if (w.Def.Id == b && !(cl != null && cl.Wins && Array.IndexOf(WinOk, b) >= 0)) return null;
            return ch;
        }
        static IntPtr Pack(int x, int y) { return new IntPtr(((y & 0xFFFF) << 16) | (x & 0xFFFF)); }
        void Post(Control c, int msg, int wp, Point panePt, Control pane)
        {
            Point sp = pane.PointToScreen(panePt), lp = c.PointToClient(sp); IntPtr l = msg == WM_MOUSEWHEEL ? Pack(sp.X, sp.Y) : Pack(lp.X, lp.Y);
            Injecting = true; try { SendMessage(c.Handle, msg, new IntPtr(wp), l); } finally { Injecting = false; }
        }
        void Touch(Client c, int act, float nx, float ny, int delta)
        {
            Control pane = GetPane != null ? GetPane() : null; if (pane == null || pane.Width < 10) return; curClient = c;
            Rectangle fc = FaceCrop(pane); Point pt = new Point(fc.X + (int)Math.Round(nx * fc.Width), fc.Y + (int)Math.Round(ny * fc.Height));
            try
            {
                if (inlineMenu != null && InlineTouch(pane, pt, act)) { curClient = null; return; }
                switch (act)
                {
                    case 0:
                        cap = Hit(pane, pt, c); capBy = c; freqHold = null;
                        if (cap != null && c.FreqPrompt && IsFreq(cap)) { freqHold = cap; freqPt = pt; freqForwarded = false; cap = null; }      // afficheur de fréquence : on attend de savoir si c'est un appui bref
                        else if (cap != null) Post(cap, WM_LBUTTONDOWN, MK_LBUTTON, pt, pane);
                        break;
                    case 1:
                        if (freqHold != null && !freqForwarded) { cap = freqHold; freqForwarded = true; Post(cap, WM_LBUTTONDOWN, MK_LBUTTON, freqPt, pane); }      // glissé : comportement habituel de l'afficheur
                        if (cap != null && !cap.IsDisposed) Post(cap, WM_MOUSEMOVE, MK_LBUTTON, pt, pane);
                        break;
                    case 2:
                        if (freqHold != null && !freqForwarded) { Control fh = freqHold; freqHold = null; OfferFreq(c, fh); break; }      // appui bref : le téléphone ouvre son clavier
                        freqHold = null;
                        if (cap != null && !cap.IsDisposed) Post(cap, WM_LBUTTONUP, 0, pt, pane); cap = null; break;
                    case 3: { Control h = Hit(pane, pt, c); if (h != null) { Post(h, WM_RBUTTONDOWN, MK_RBUTTON, pt, pane); Post(h, WM_RBUTTONUP, 0, pt, pane); } } break;
                    case 5:      // appui long du téléphone : flèche d'accord (coin d'une molette) = appui continu ; ailleurs = clic droit
                        {
                            Control h = Hit(pane, pt, c); if (h == null) break;
                            HDial dl = h as HDial; Point lp = h.PointToClient(pane.PointToScreen(pt));
                            if (dl != null && dl.OnArrow(lp)) { cap = h; capBy = c; Post(cap, WM_LBUTTONDOWN, MK_LBUTTON, pt, pane); }
                            else { Post(h, WM_RBUTTONDOWN, MK_RBUTTON, pt, pane); Post(h, WM_RBUTTONUP, 0, pt, pane); }
                        }
                        break;
                    case 4: { Control h = Hit(pane, pt, c); if (h != null) Post(h, WM_MOUSEWHEEL, (delta & 0xFFFF) << 16, pt, pane); } break;
                }
            }
            catch (Exception ex) { CatLog.Event("télécommande", "toucher : " + ex.Message); }
            curClient = null;
        }

        // ---------------------------------------------------------------- menus : ceux qui s'ouvriraient sur le PC partent vers le téléphone
        public static void Popup(ContextMenuStrip m, Control c, Point p)
        {
            RemoteSrv s = Instance; if (Injecting && s != null && s.curClient != null) { List<Entry> l = new List<Entry>(); Flatten(m.Items, "", l); s.Offer(l); return; }
            m.Show(c, p);
        }
        public static bool Pick(string[] labels, int cur, Action<int> chosen)
        {
            RemoteSrv s = Instance; if (!Injecting || s == null || s.curClient == null) return false;
            List<Entry> l = new List<Entry>(); for (int i = 0; i < labels.Length; i++) { int k = i; l.Add(new Entry { Label = labels[i], Checked = i == cur, Run = delegate { chosen(k); } }); }
            s.Offer(l); return true;
        }
        static void Flatten(ToolStripItemCollection items, string pre, List<Entry> l)
        {
            foreach (ToolStripItem it in items)
            {
                ToolStripMenuItem mi = it as ToolStripMenuItem; if (mi == null) continue; string t = (mi.Text ?? "").Replace('\t', ' ').Replace('\n', ' ');
                if (mi.DropDownItems.Count > 0) { l.Add(new Entry { Label = pre + t, Enabled = false }); Flatten(mi.DropDownItems, pre + "   ", l); }
                else { ToolStripMenuItem q = mi; l.Add(new Entry { Label = pre + t, Checked = mi.Checked, Enabled = mi.Enabled, Run = delegate { q.PerformClick(); } }); }
            }
        }
        void Offer(List<Entry> l)
        {
            pending = l; StringBuilder sb = new StringBuilder();
            for (int i = 0; i < l.Count; i++) sb.Append(l[i].Checked ? '1' : '0').Append(l[i].Enabled && l[i].Run != null ? '1' : '0').Append(l[i].Label).Append('\n');
            Client c = curClient; if (c != null) Enq(c, Msg('U', sb.ToString()));
        }
        void PickBack(int idx)
        {
            List<Entry> l = pending; pending = null; if (l == null || idx < 0 || idx >= l.Count || !l[idx].Enabled || l[idx].Run == null) return;
            try { l[idx].Run(); } catch (Exception ex) { CatLog.Event("télécommande", "menu : " + ex.Message); }
        }

        // ---------------------------------------------------------------- émission
        void Ptt(Client c, bool on)
        {
            Rig rig = GetRig != null ? GetRig() : null; if (rig == null || rig.Def == null) return;
            if (!on) { c.Cut = false; ReleasePtt("relâché"); return; }
            if (Keyed || c.Dead || c.Cut) return;
            Ctl p = rig.Def.Find("ptt"); if (p == null || !rig.Connected) { Enq(c, Msg('E', "Poste non connecté ou sans commande PTT")); return; }
            bool vox = Cfg.GetBool("remote.vox", false);
            string card = Local ? "essai" : MicRoute.CardFor(rig.Def.Key);
            if (card.Length == 0) { Enq(c, Msg('E', "Carte son d'émission du poste non choisie : dans HamRadioLink, Paramètres > Cartes son")); return; }
            if (!Local && (txMon == null || txCard != card)) { StopTx(); txCard = card; txMon = new RigMonitor(null, card, true, true, "Télécommande : micro du téléphone"); txMon.Problem += delegate(string m) { if (m != null) { CatLog.Event("télécommande", "carte son d'émission : " + m); Broadcast('E', "Carte son d'émission indisponible : " + m); } }; }
            if (rig.Tx) return;
            keyRig = rig; keyCtl = p; keyedAt = DateTime.Now; Keyed = true; if (txMon != null) txMon.Muted = false;
            rig.Set(p, p.OnSend); rig.PttButtonStart(); CatLog.Event(rig.Def.Key, "télécommande : émission (PTT du téléphone)"); Broadcast('T', "1");
        }
        void ReleasePtt(string why)
        {
            if (!Keyed) return; Keyed = false; Rig r = keyRig; Ctl p = keyCtl; keyRig = null; keyCtl = null; if (txMon != null) txMon.Muted = true;
            try { if (r != null && p != null) { r.StopTx(null); CatLog.Event(r.Def.Key, "télécommande : réception (" + why + ")"); } } catch (Exception ex) { CatLog.Event("télécommande", "relâchement : " + ex.Message); }
            try { Broadcast('T', "0"); } catch { }
        }
        void StopTx() { RigMonitor m = txMon; txMon = null; txCard = ""; if (m != null) { try { m.Stop(); } catch { } } }

        // ---------------------------------------------------------------- réception : carte son du poste -> téléphone
        void EnsureRx(Client asker)
        {
            bool want = false; lock (clients) foreach (Client c in clients) if (c.Auth && c.Audio && !c.Dead) want = true;
            string key = GetKey != null ? GetKey() : ""; string card = key.Length > 0 ? RxAudio.CardId(key) : "";
            if (!want) { StopRx(); return; }
            if (card.Length == 0) { StopRx(); if (asker != null) Enq(asker, Msg('E', "Carte son de réception du poste non choisie : clic droit sur le bouton de volume (AF) dans HamRadioLink > Carte son du poste")); return; }
            if (rxMon != null && rxKey == key && rxCard == card) return;
            StopRx(); rxKey = key; rxCard = card; rxPos = 0; rxAcc = 0; rxCnt = 0;
            RigMonitor m = new RigMonitor(card, null, false, false, "Télécommande : réception du poste"); m.Gain = 0f; m.Tap = OnRx; rxMon = m;
        }
        void StopRx() { RigMonitor m = rxMon; rxMon = null; rxKey = ""; rxCard = ""; if (m != null) { m.Tap = null; try { m.Stop(); } catch { } } }
        double rxPos, rxAcc; int rxCnt; readonly List<short> rxOut = new List<short>();
        void OnRx(float[] b, int n, int rate)
        {
            double step = rate / 16000.0;
            for (int i = 0; i < n; i++)
            {
                rxAcc += b[i]; rxCnt++; rxPos += 1;
                if (rxPos >= step)
                {
                    rxPos -= step; double v = rxAcc / Math.Max(1, rxCnt) * 1.6; rxAcc = 0; rxCnt = 0; if (v > 1) v = 1; if (v < -1) v = -1; rxOut.Add((short)Math.Round(v * 32767));
                    if (rxOut.Count >= 320)
                    {
                        byte[] d = new byte[rxOut.Count * 2]; Buffer.BlockCopy(rxOut.ToArray(), 0, d, 0, d.Length); rxOut.Clear(); byte[] m = Msg('S', d);
                        lock (clients) foreach (Client c in clients) if (c.Auth && c.Audio && !c.Dead) Enq(c, m);
                    }
                }
            }
        }
    }
}
