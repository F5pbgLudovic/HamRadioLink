using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace HamRadioLink
{
    // TCI (Expert Electronics : ExpertSDR3 / SunSDR ; Thetis pour les ANAN et Apache) : commandes texte « nom:arguments; » dans une connexion WebSocket.
    // Le moteur parle le même texte ; TciLink n'est qu'un transport WebSocket, avec deux traductions :
    //   • S-mètre : le serveur donne des dBm (rx_smeter:0,0,-73;) → échelle du programme 0-241 (S9 = 120) ;
    //   • TCI 2.1 déclare RX_SMETER, TX_POWER et TX_SWR « réservés » (le serveur ne les accepte pas) : la liaison s'abonne à rx_sensors_enable / tx_sensors_enable ;
    //     rx_sensors:0,-73.5; est converti en rx_smeter:0,0,<échelle>; ; tant qu'aucun rx_sensors n'est arrivé, la lecture rx_smeter:0,0; est transmise telle quelle (repli pour certains logiciels), ensuite elle est avalée ;
    //     tx_sensors:0,micdBm,Pw,Ppeak,swr; (notification, jamais lue par requête : la lecture tx_sensors:0; est avalée) est converti en entiers : tx_sensors:0,mic,Pw,Ppeak,swr x10; ;
    //   • puissance : « drive:P; » devient « drive:0,P; » si le serveur annonce cette forme (ExpertSDR3), sinon reste « drive:P; ».
    public static class Tci
    {
        public static int Scale(int dbm) { int s = dbm <= -73 ? (int)Math.Round((dbm + 127) * 120.0 / 54) : (int)Math.Round(120 + (dbm + 73) * 121.0 / 60); return Math.Max(0, Math.Min(241, s)); }
        public static int Dbm(int scale) { return scale <= 120 ? (int)Math.Round(scale * 54.0 / 120 - 127) : (int)Math.Round((scale - 120) * 60.0 / 121 - 73); }
        public const string Modes = "AM=am,SAM=sam,DSB=dsb,LSB=lsb,USB=usb,CW=cw,NFM=nfm,WFM=wfm,DIGL=digl,DIGU=digu";
    }

    public class TciLink : ILink
    {
        readonly string host; readonly int port; ClientWebSocket ws; volatile bool run; volatile int driveArgs = 1; volatile bool sensors; readonly object sendLock = new object();
        public event Action<string> Data;
        public string Name { get { return "TCI " + host + ":" + port; } }
        public int Baud { get { return 115200; } }
        public TciLink(string host, int port) { this.host = host; this.port = port; }
        public bool Open(out string err)
        {
            err = null;
            try
            {
                ws = new ClientWebSocket(); ws.Options.Proxy = null; Uri uri = new Uri("ws://" + host + ":" + port + "/"); ClientWebSocket w = ws;
                if (!System.Threading.Tasks.Task.Run(delegate { return w.ConnectAsync(uri, CancellationToken.None); }).Wait(4000) || ws.State != WebSocketState.Open)
                { err = "pas de serveur TCI sur " + host + ":" + port + " (ExpertSDR3 : activez le serveur TCI ; Thetis : TCI Server) "; try { ws.Dispose(); } catch { } ws = null; return false; }
                run = true; Thread t = new Thread(Receive); t.IsBackground = true; t.Start(); Send("rx_sensors_enable:true,200;tx_sensors_enable:true,200;"); return true;
            }
            catch (Exception ex) { err = ex.InnerException != null ? ex.InnerException.Message : ex.Message; return false; }
        }
        public void Close() { run = false; try { ClientWebSocket w = ws; if (w != null) w.Abort(); } catch { } }
        public void Send(string s)
        {
            ClientWebSocket w = ws; if (w == null || w.State != WebSocketState.Open) return;
            foreach (string t in s.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string c = t.Trim(); if (c.Length == 0) continue;
                if (driveArgs == 2 && Regex.IsMatch(c, @"^drive:\d+$")) c = "drive:0," + c.Substring(6);
                if (c == "tx_sensors:0" || (sensors && c == "rx_smeter:0,0")) continue;      // notifications seulement : rien à demander au serveur
                byte[] b = Encoding.UTF8.GetBytes(c + ";");
                try { lock (sendLock) System.Threading.Tasks.Task.Run(delegate { return w.SendAsync(new ArraySegment<byte>(b), WebSocketMessageType.Text, true, CancellationToken.None); }).Wait(2000); } catch { }
            }
        }
        void Receive()
        {
            byte[] buf = new byte[65536]; StringBuilder msg = new StringBuilder(); ClientWebSocket w = ws;
            try
            {
                while (run && w.State == WebSocketState.Open)
                {
                    WebSocketReceiveResult r = w.ReceiveAsync(new ArraySegment<byte>(buf), CancellationToken.None).Result;
                    if (r.MessageType == WebSocketMessageType.Close) break; if (r.MessageType != WebSocketMessageType.Text) continue;
                    msg.Append(Encoding.UTF8.GetString(buf, 0, r.Count));
                    if (r.EndOfMessage) { string o = Translate(msg.ToString()); msg.Length = 0; if (o.Length > 0 && Data != null) Data(o); }
                }
            }
            catch { }
            run = false;
        }
        string Translate(string s)
        {
            StringBuilder o = new StringBuilder();
            foreach (string t in s.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string c = t.Trim(); Match m;
                if ((m = Regex.Match(c, @"^rx_smeter:(\d+),(\d+),(-?\d+)(?:\.\d+)?$")).Success) c = "rx_smeter:" + m.Groups[1].Value + "," + m.Groups[2].Value + "," + Tci.Scale(int.Parse(m.Groups[3].Value));
                else if ((m = Regex.Match(c, @"^rx_sensors:(\d+),(-?\d+(?:\.\d+)?)$")).Success) { sensors = true; c = "rx_smeter:" + m.Groups[1].Value + ",0," + Tci.Scale((int)Math.Round(double.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture))); }
                else if ((m = Regex.Match(c, @"^tx_sensors:(\d+),(-?\d+(?:\.\d+)?),(-?\d+(?:\.\d+)?),(-?\d+(?:\.\d+)?),(-?\d+(?:\.\d+)?)$")).Success)
                {
                    double[] v = new double[4]; for (int i = 0; i < 4; i++) v[i] = double.Parse(m.Groups[i + 2].Value, CultureInfo.InvariantCulture);
                    c = "tx_sensors:" + m.Groups[1].Value + "," + (int)Math.Round(v[0]) + "," + Math.Max(0, (int)Math.Round(v[1])) + "," + Math.Max(0, (int)Math.Round(v[2])) + "," + Math.Max(0, (int)Math.Round(v[3] * 10));
                }
                else if (Regex.IsMatch(c, @"^drive:\d+,\d+$")) driveArgs = 2; else if (Regex.IsMatch(c, @"^drive:\d+$")) driveArgs = 1;
                o.Append(c).Append(';');
            }
            return o.ToString();
        }
    }

    // Serveur TCI simulé strict : état d'un poste TCI, formes de commandes de l'ExpertSDR3 (wire = true : dBm, drive:0,P) ou du moteur (wire = false)
    public class TciSim
    {
        public readonly Dictionary<string, string> S = new Dictionary<string, string>(); public readonly List<string> Bad = new List<string>(), Seen; readonly bool wire; public int DriveArgs = 2; public bool Echo; public int Count;
        public TciSim(bool wire, List<string> bad, List<string> seen, Dictionary<string, string> s)
        {
            this.wire = wire; Bad = bad ?? Bad; Seen = seen ?? new List<string>(); if (s != null) S = s;
            S["fa"] = "14074000"; S["fb"] = "7100000"; S["md"] = "usb"; S["tx"] = "0"; S["tune"] = "false"; S["drive"] = "50"; S["vol"] = "-20"; S["mute"] = "false"; S["split"] = "false"; S["rit"] = "false"; S["ritoff"] = "0"; S["sm"] = "-73";
        }
        public string Init() { return "protocol:ExpertSDR3,1.5;device:SunSDR2DX;trx_count:2;" + (DriveArgs == 2 ? "drive:0,50;" : "drive:50;") + "volume:-20;ready;"; }
        static bool B(string s) { return s == "true" || s == "false"; }
        string Fail(string c) { Bad.Add(c + ";"); return ""; }
        string Note(string n) { return Echo ? n : ""; }
        public string Input(string text)
        {
            StringBuilder o = new StringBuilder();
            lock (S)
                foreach (string raw in text.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries)) { string c = raw.Trim(); if (c.Length == 0) continue; Count++; if (Seen.Count < 4000) Seen.Add(c + ";"); o.Append(One(c)); }
            return o.ToString();
        }
        string One(string c)
        {
            Match m;
            if ((m = Regex.Match(c, @"^vfo:0,([01])$")).Success) return "vfo:0," + m.Groups[1].Value + "," + S[m.Groups[1].Value == "0" ? "fa" : "fb"] + ";";
            if ((m = Regex.Match(c, @"^vfo:0,([01]),(\d{1,9})$")).Success) { long f = long.Parse(m.Groups[2].Value); if (f < 1000 || f > 999999999) return Fail(c); S[m.Groups[1].Value == "0" ? "fa" : "fb"] = f.ToString(CultureInfo.InvariantCulture); return Note(c + ";"); }
            if (c == "modulation:0") return "modulation:0," + S["md"] + ";";
            if ((m = Regex.Match(c, @"^modulation:0,([a-z]+)$")).Success) { if (!Regex.IsMatch(m.Groups[1].Value, "^(am|sam|dsb|lsb|usb|cw|nfm|wfm|digl|digu)$")) return Fail(c); S["md"] = m.Groups[1].Value; return Note(c + ";"); }
            if (c == "trx:0") return "trx:0," + (S["tx"] == "1" ? "true" : "false") + ";";
            if ((m = Regex.Match(c, @"^trx:0,(true|false)$")).Success) { S["tx"] = m.Groups[1].Value == "true" ? "1" : "0"; return Note(c + ";"); }
            if (c == "tune:0") return "tune:0," + S["tune"] + ";";
            if ((m = Regex.Match(c, @"^tune:0,(true|false)$")).Success) { S["tune"] = m.Groups[1].Value; return Note(c + ";"); }
            if (c == "drive") return (DriveArgs == 2 && wire ? "drive:0," : "drive:") + S["drive"] + ";";
            if ((m = Regex.Match(c, wire && DriveArgs == 2 ? @"^drive:0,(\d{1,3})$" : @"^drive:(\d{1,3})$")).Success) { int v = int.Parse(m.Groups[1].Value); if (v > 100) return Fail(c); S["drive"] = v.ToString(); return Note(c + ";"); }
            if (c == "volume") return "volume:" + S["vol"] + ";";
            if ((m = Regex.Match(c, @"^volume:(-?\d{1,2})$")).Success) { int v = int.Parse(m.Groups[1].Value); if (v < -60 || v > 0) return Fail(c); S["vol"] = v.ToString(); return Note(c + ";"); }
            if (c == "mute") return "mute:" + S["mute"] + ";";
            if ((m = Regex.Match(c, @"^mute:(true|false)$")).Success) { S["mute"] = m.Groups[1].Value; return Note(c + ";"); }
            if (c == "split_enable:0") return "split_enable:0," + S["split"] + ";";
            if ((m = Regex.Match(c, @"^split_enable:0,(true|false)$")).Success) { S["split"] = m.Groups[1].Value; return Note(c + ";"); }
            if (c == "rit_enable:0") return "rit_enable:0," + S["rit"] + ";";
            if ((m = Regex.Match(c, @"^rit_enable:0,(true|false)$")).Success) { S["rit"] = m.Groups[1].Value; return Note(c + ";"); }
            if (c == "rit_offset:0") return "rit_offset:0," + S["ritoff"] + ";";
            if ((m = Regex.Match(c, @"^rit_offset:0,(-?\d{1,4})$")).Success) { int v = int.Parse(m.Groups[1].Value); if (v < -9999 || v > 9999) return Fail(c); S["ritoff"] = v.ToString(); return Note(c + ";"); }
            if (c == "rx_smeter:0,0") { int dbm = int.Parse(S["sm"]); return "rx_smeter:0,0," + (wire ? dbm : Tci.Scale(dbm)) + ";"; }
            if (c == "tx_sensors:0") return "tx_sensors:0,-30,12,15,15;";      // la liaison réelle n'envoie jamais cette lecture (notification seulement) ; réponse déjà convertie en entiers, pour les essais du simulateur texte
            if (Regex.IsMatch(c, @"^(rx|tx|hw)_sensors_enable:(true|false)(,\d{2,4})?$")) return "";      // abonnement aux capteurs : aucune notification périodique dans ce simulateur (les essais les poussent à la main)
            return Extra(c);
        }
        // commandes ajoutées (TCI 2.1 : par récepteur « nom:0,valeur », ou globales « nom:valeur ») ; la lecture renvoie la valeur mémorisée
        static readonly string[] BoolRx = { "xit_enable", "rx_nb_enable", "rx_nr_enable", "rx_anc_enable", "rx_anf_enable", "rx_apf_enable", "rx_nf_enable", "rx_bin_enable", "rx_dse_enable", "lock", "sql_enable", "rx_mute" };
        static readonly string[] NumRx = { "tune_drive:0:100", "xit_offset:-9999:9999", "agc_gain:-20:120", "sql_level:-140:0" };
        static readonly string[] NumGlobal = { "mon_volume:-60:0", "cw_keyer_speed:1:60", "cw_macros_speed:1:60", "cw_macros_delay:10:1000", "digl_offset:0:4000", "digu_offset:0:4000" };
        string Extra(string c)
        {
            Match m; string key;
            if ((m = Regex.Match(c, @"^([a-z_]+):0(?:,(true|false))?$")).Success && Array.IndexOf(BoolRx, key = m.Groups[1].Value) >= 0)
            {
                if (!m.Groups[2].Success) return key + ":0," + (S.ContainsKey(key) ? S[key] : "false") + ";"; S[key] = m.Groups[2].Value; return Note(c + ";");
            }
            if ((m = Regex.Match(c, @"^([a-z_]+):0(?:,(-?\d{1,4}))?$")).Success)
                foreach (string d in NumRx) { string[] q = d.Split(':'); if (q[0] != m.Groups[1].Value) continue; if (!m.Groups[2].Success) return q[0] + ":0," + (S.ContainsKey(q[0]) ? S[q[0]] : "0") + ";"; int v = int.Parse(m.Groups[2].Value); if (v < int.Parse(q[1]) || v > int.Parse(q[2])) return Fail(c); S[q[0]] = v.ToString(); return Note(c + ";"); }
            if (c == "cw_macros_stop") return Note(c + ";");      // arrêt des messages CW en cours (TCI 2.1 p.8-9)
            if ((m = Regex.Match(c, @"^(rx_volume|rx_balance):0,([01])(?:,(-?\d{1,3}))?$")).Success)      // niveau et balance des voies 0 et 1 du récepteur 0 (TCI 2.1 p.24-25) : -60 à 0 dB, -40 à +40 dB
            {
                key = m.Groups[1].Value; int lo = key == "rx_volume" ? -60 : -40, hi = key == "rx_volume" ? 0 : 40; string ch = m.Groups[2].Value; if (ch == "1") key += "1";
                if (!m.Groups[3].Success) return m.Groups[1].Value + ":0," + ch + "," + (S.ContainsKey(key) ? S[key] : "0") + ";"; int v = int.Parse(m.Groups[3].Value); if (v < lo || v > hi) return Fail(c); S[key] = v.ToString(); return Note(c + ";");
            }
            if ((m = Regex.Match(c, @"^agc_mode:0(?:,(normal|fast|off))?$")).Success) { if (!m.Groups[1].Success) return "agc_mode:0," + (S.ContainsKey("agc_mode") ? S["agc_mode"] : "normal") + ";"; S["agc_mode"] = m.Groups[1].Value; return Note(c + ";"); }
            if ((m = Regex.Match(c, @"^rx_channel_enable:0,1(?:,(true|false))?$")).Success) { if (!m.Groups[1].Success) return "rx_channel_enable:0,1," + (S.ContainsKey("rx_channel_enable") ? S["rx_channel_enable"] : "false") + ";"; S["rx_channel_enable"] = m.Groups[1].Value; return Note(c + ";"); }
            if ((m = Regex.Match(c, @"^mon_enable(?::(true|false))?$")).Success) { if (!m.Groups[1].Success) return "mon_enable:" + (S.ContainsKey("mon_enable") ? S["mon_enable"] : "false") + ";"; S["mon_enable"] = m.Groups[1].Value; return Note(c + ";"); }
            if ((m = Regex.Match(c, @"^([a-z_]+)(?::(-?\d{1,4}))?$")).Success)
                foreach (string d in NumGlobal) { string[] q = d.Split(':'); if (q[0] != m.Groups[1].Value) continue; if (!m.Groups[2].Success) return q[0] + ":" + (S.ContainsKey(q[0]) ? S[q[0]] : q[1]) + ";"; int v = int.Parse(m.Groups[2].Value); if (v < int.Parse(q[1]) || v > int.Parse(q[2])) return Fail(c); S[q[0]] = v.ToString(); return Note(c + ";"); }
            return Fail(c);
        }
    }

    // Serveur TCI minimal (WebSocket écrit à la main) autour d'un TciSim : poste TCI virtuel du programme et essais
    public class TciServer : IDisposable
    {
        public readonly TciSim Sim; readonly TcpListener ls; volatile bool run = true; readonly List<NetworkStream> cl = new List<NetworkStream>(); public int Port, Clients;
        public TciServer(int driveArgs)
        {
            Sim = new TciSim(true, null, null, null); Sim.DriveArgs = driveArgs; Sim.Echo = true; ls = new TcpListener(IPAddress.Loopback, 0); ls.Start(); Port = ((IPEndPoint)ls.LocalEndpoint).Port;
            Thread t = new Thread(Accept); t.IsBackground = true; t.Start();
        }
        void Accept() { while (run) { TcpClient c; try { c = ls.AcceptTcpClient(); } catch { break; } Thread t = new Thread(delegate() { Serve(c); }); t.IsBackground = true; t.Start(); } }
        static byte[] Frame(string s, int op)
        {
            byte[] p = Encoding.UTF8.GetBytes(s); List<byte> f = new List<byte>(); f.Add((byte)(0x80 | op));
            if (p.Length < 126) f.Add((byte)p.Length); else { f.Add(126); f.Add((byte)(p.Length >> 8)); f.Add((byte)(p.Length & 255)); }
            f.AddRange(p); return f.ToArray();
        }
        static bool Exact(Stream s, byte[] b, int n) { int g = 0; while (g < n) { int r = s.Read(b, g, n - g); if (r <= 0) return false; g += r; } return true; }
        public void Push(string text) { byte[] f = Frame(text, 1); List<NetworkStream> l; lock (cl) l = new List<NetworkStream>(cl); foreach (NetworkStream n in l) { try { lock (n) n.Write(f, 0, f.Length); } catch { } } }
        void Serve(TcpClient c)
        {
            NetworkStream ns = c.GetStream();
            try
            {
                StringBuilder h = new StringBuilder(); byte[] one = new byte[1]; while (!h.ToString().EndsWith("\r\n\r\n")) { if (ns.Read(one, 0, 1) <= 0) return; h.Append((char)one[0]); if (h.Length > 8000) return; }
                Match m = Regex.Match(h.ToString(), @"Sec-WebSocket-Key:\s*(\S+)", RegexOptions.IgnoreCase); if (!m.Success) return;
                string acc; using (SHA1 sha = SHA1.Create()) acc = Convert.ToBase64String(sha.ComputeHash(Encoding.ASCII.GetBytes(m.Groups[1].Value + "258EAFA5-E914-47DA-95CA-C5AB0DC85B11")));
                byte[] resp = Encoding.ASCII.GetBytes("HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Accept: " + acc + "\r\n\r\n"); ns.Write(resp, 0, resp.Length);
                lock (cl) cl.Add(ns); Clients++; Push2(ns, Sim.Init());
                byte[] hd = new byte[8];
                while (run)
                {
                    if (!Exact(ns, hd, 2)) break; int op = hd[0] & 15; bool mask = (hd[1] & 0x80) != 0; long len = hd[1] & 0x7F;
                    if (len == 126) { if (!Exact(ns, hd, 2)) break; len = (hd[0] << 8) | hd[1]; } else if (len == 127) { if (!Exact(ns, hd, 8)) break; len = 0; for (int i = 0; i < 8; i++) len = (len << 8) | hd[i]; }
                    byte[] mk = new byte[4]; if (mask && !Exact(ns, mk, 4)) break; byte[] pl = new byte[len]; if (len > 0 && !Exact(ns, pl, (int)len)) break; if (mask) for (int i = 0; i < pl.Length; i++) pl[i] ^= mk[i & 3];
                    if (op == 8) break; if (op == 9) { byte[] pong = Frame(Encoding.UTF8.GetString(pl), 10); lock (ns) ns.Write(pong, 0, pong.Length); continue; } if (op != 1) continue;
                    string r = Sim.Input(Encoding.UTF8.GetString(pl)); if (r.Length > 0) Push(r);
                }
            }
            catch { }
            finally { lock (cl) cl.Remove(ns); Clients--; try { c.Close(); } catch { } }
        }
        void Push2(NetworkStream n, string s) { byte[] f = Frame(s, 1); lock (n) n.Write(f, 0, f.Length); }
        public void Dispose() { run = false; try { ls.Stop(); } catch { } lock (cl) foreach (NetworkStream n in cl) try { n.Close(); } catch { } }
    }

    // Poste TCI virtuel : serveur TCI simulé du programme + liaison TCI réelle (WebSocket) sur la boucle locale
    public class TciVirtualLink : ILink
    {
        TciServer srv; TciLink lk; public event Action<string> Data;
        public string Name { get { return "Poste TCI virtuel (simulateur)"; } }
        public int Baud { get { return 115200; } }
        public bool Open(out string err)
        {
            srv = new TciServer(2); lk = new TciLink("127.0.0.1", srv.Port); lk.Data += delegate(string s) { if (Data != null) Data(s); };
            if (!lk.Open(out err)) { srv.Dispose(); return false; } return true;
        }
        public void Close() { if (lk != null) lk.Close(); if (srv != null) srv.Dispose(); }
        public void Send(string s) { if (lk != null) lk.Send(s); }
    }

    public static partial class Radios
    {
        // bascule du poste TCI : commande « nom:0,{v}; », lecture « nom:0; » ; NoPoll : le serveur envoie l'état à la connexion puis chaque changement (TCI 2.1 §4.7), aucune lecture périodique
        static Ctl TciTog(Bld b, string id, string label, int x, int y, int w, int h, string name, string hint)
        {
            Ctl c = b.Tog(id, label, x, y, w, h, name + ":0,{v};", name + ":0;", @"^" + name + @":0,(?<v>true|false);$", "true", "false"); c.NoPoll = true; c.Hint = hint; return c;
        }
        static Ctl TciKnob(Bld b, string id, string label, int x, int y, int min, int max, int step, string set, string read, string parse, string fmt, string hint)
        {
            Ctl c = b.Knob(id, label, x, y, 120, 130, min, max, set, read, parse, fmt); c.Step = step; c.NoPoll = true; c.Hint = hint; return c;
        }
        static RadioDef TciDef()
        {
            RadioDef r = new RadioDef(); r.Key = "tci"; r.Name = "Poste commandé en TCI (ExpertSDR3, Thetis…)"; r.Tci = true; r.DefBaud = 115200; r.FreqDigits = 9; r.MaxFreq = 60000000; r.IdCmd = "vfo:0,0;"; r.IdAnswer = ""; r.Init = "";
            r.Notes.Add("commandé en TCI (WebSocket, port 40001 par défaut) : ExpertSDR3 / SunSDR, Thetis (ANAN, Apache) et autres logiciels SDR compatibles ; récepteur 0, VFO A et B ; essayé seulement contre un serveur TCI simulé (aucun vrai serveur) ; Flex : utiliser SmartCAT (Kenwood TS-2000) par un port COM virtuel ; mesures par rx_sensors / tx_sensors (TCI 2.1 : rx_smeter, tx_power et tx_swr sont réservés), avec repli sur rx_smeter pour Thetis ; les réglages ajoutés (NB, NR, ANC, ANF, APF, NF, BIN, DSE, AGC, SQL, XIT, LOCK, MONI, VFO B, TUNE drive, vitesse CW, décalages DIGL / DIGU) sont ceux de la spécification TCI 2.1 : Thetis (TCI 1.x) peut en ignorer certains ; NON ajoutés : NB seuil + durée et filtre RX (deux valeurs par commande), messages CW (texte libre), capteurs matériels (tension / courant / température) ; tout se corrige par clic droit");
            Bld b = new Bld(r); Ctl c; const string tf = @"(?<v>true|false)";
            b.Frame("f_pwr", "ÉMISSION", 10, 124, 210, 330);
            c = b.Tog("ptt", "ÉMISSION (PTT)", 24, 152, 182, 60, "trx:0,{v};", "trx:0;", @"^trx:0," + tf + @"(?:,\w+)?;$", "true", "false"); c.Accent = "red"; c.Period = 250;
            b.Tog("tune", "TUNE", 24, 226, 182, 50, "tune:0,{v};", "tune:0;", @"^tune:0," + tf + ";$", "true", "false");
            b.Tog("mute", "MUTE", 24, 290, 182, 50, "mute:{v};", "mute;", @"^mute:" + tf + ";$", "true", "false");
            b.Tog("split", "SPLIT", 24, 354, 182, 50, "split_enable:0,{v};", "split_enable:0;", @"^split_enable:0," + tf + ";$", "true", "false");
            b.Frame("f_scr", "ÉCRAN", 230, 124, 1010, 330);
            b.Freq("fa", "VFO A", 244, 146, 986, 90, "vfo:0,0,{v};", "vfo:0,0;", @"^vfo:0,0,(?<v>\d+);$", "md0", "amber").Hint = "Fréquence du récepteur 0, VFO A (Hz).";
            b.Freq("fb", "VFO B", 244, 242, 986, 56, "vfo:0,1,{v};", "vfo:0,1;", @"^vfo:0,1,(?<v>\d+);$", "md0", "cyan").Hint = "Fréquence du récepteur 0, VFO B (Hz).";
            b.Meter("sm", "S", 244, 302, 470, 30, 241, "rx_smeter:0,0;", @"^rx_smeter:0,0,(?<v>\d+);$", "s", false).Hint = "Niveau du récepteur en dBm (rx_sensors du TCI 2.1, ou rx_smeter chez certains logiciels) converti par la liaison : 0 = S0, 120 = S9, 241 = S9+60 dB.";
            c = b.Meter("po", "PO", 244, 338, 470, 30, 100, "tx_sensors:0;", @"^tx_sensors:0,-?\d+,(?<v>\d+),-?\d+,\d+;$", "watt", true); c.Hint = "Puissance de sortie en watts (3e valeur de tx_sensors, notification : la liaison s'abonne avec tx_sensors_enable) ; l'échelle 0-100 W est un choix d'affichage.";
            c = b.Meter("swr", "SWR x10", 244, 374, 470, 30, 30, "tx_sensors:0;", @"^tx_sensors:0,-?\d+,\d+,-?\d+,(?<v>\d+);$", "raw", true); c.Hint = "ROS multiplié par 10 (15 = 1,5) : 5e valeur de tx_sensors ; l'échelle va jusqu'à 3,0.";
            b.Led("l_tx", "TX", 740, 302, 110, 30, "ptt", "1", "red");
            b.Frame("f_lvl", "NIVEAUX", 1250, 124, 600, 330); const int rx = 1264;
            c = b.Knob("drive", "DRIVE", rx, 150, 120, 130, 0, 100, "drive:{v};", "drive;", @"^drive:(?:\d+,)?(?<v>\d+);$", "pct"); c.Accent = "red"; c.Hint = "Puissance d'émission en % ; la liaison envoie drive:0,P; ou drive:P; selon l'annonce du serveur.";
            c = b.Knob("vol", "VOLUME", rx + 140, 150, 120, 130, -60, 0, "volume:{v};", "volume;", @"^volume:(?<v>-?\d+);$", "sgn"); c.Accent = "green"; c.Hint = "Volume principal en dB (-60 à 0).";
            c = b.Knob("ritoff", "RIT Hz", rx + 280, 150, 120, 130, -9999, 9999, "rit_offset:0,{v};", "rit_offset:0;", @"^rit_offset:0,(?<v>-?\d+);$", "sgn"); c.Step = 10;
            TciKnob(b, "xitoff", "XIT Hz", rx + 420, 150, -9999, 9999, 10, "xit_offset:0,{v};", "xit_offset:0;", @"^xit_offset:0,(?<v>-?\d+);$", "sgn", "Décalage XIT en Hz (xit_offset, TCI 2.1 p.21) ; la spécification ne donne pas de bornes : ±9999 comme le RIT.");
            b.Tog("rit", "RIT", rx, 292, 120, 44, "rit_enable:0,{v};", "rit_enable:0;", @"^rit_enable:0," + tf + ";$", "true", "false");
            TciTog(b, "xit", "XIT", rx + 140, 292, 120, 44, "xit_enable", "XIT marche / arrêt (xit_enable, TCI 2.1 p.20).");
            TciTog(b, "lock", "LOCK", rx + 280, 292, 120, 44, "lock", "Verrouille la fréquence (lock, TCI 2.1 p.30).");
            TciTog(b, "sql", "SQL", rx + 420, 292, 120, 44, "sql_enable", "Squelch marche / arrêt (sql_enable) : AM, LSB, USB et NFM seulement (p.30-31).");
            b.Frame("f_rx", "RÉCEPTION", 10, 664, 830, 206);
            string[][] tg = { new string[] { "nb", "NB", "rx_nb_enable", "Réducteur de bruit impulsif (rx_nb_enable, p.26-27). Seuil et durée (rx_nb_param, deux valeurs) non gérés." },
                new string[] { "nr", "NR", "rx_nr_enable", "Réduction de bruit (rx_nr_enable, p.28) : AM, LSB, USB, CW et NFM seulement ; ailleurs le serveur répond l'état courant." },
                new string[] { "anc", "ANC", "rx_anc_enable", "Suppresseur de bruit ANC (rx_anc_enable, p.28) : AM, LSB, USB et NFM." },
                new string[] { "anf", "ANF", "rx_anf_enable", "Notch automatique (rx_anf_enable, p.28-29) : AM, LSB, USB et NFM." },
                new string[] { "apf", "APF", "rx_apf_enable", "Filtre audio de crête (rx_apf_enable, p.29) : AM, LSB, USB, CW et NFM." },
                new string[] { "nf", "NOTCH", "rx_nf_enable", "Notch manuel (rx_nf_enable, p.30)." },
                new string[] { "bin", "BIN", "rx_bin_enable", "Pseudo-stéréo binaural (rx_bin_enable, p.27) : AM, LSB, USB, CW et NFM." },
                new string[] { "dse", "DSE", "rx_dse_enable", "DSE de la CW (rx_dse_enable, p.29-30) : CW seulement." },
                new string[] { "rxmute", "MUTE RX", "rx_mute", "Coupe le son du récepteur 0 (rx_mute, p.24)." } };
            int n = 0; foreach (string[] t in tg) { TciTog(b, t[0], t[1], 24 + 116 * (n % 7), 692 + 52 * (n / 7), 108, 44, t[2], t[3]); n++; }
            c = b.Tog("dual", "ÉCOUTE VFO B", 24 + 116 * (n % 7), 692 + 52 * (n / 7), 108, 44, "rx_channel_enable:0,1,{v};", "rx_channel_enable:0,1;", @"^rx_channel_enable:0,1," + tf + ";$", "true", "false"); c.NoPoll = true; c.Hint = "Active la 2e voie du récepteur 0 : le VFO B s'écoute en plus (rx_channel_enable, p.22)."; n++;
            c = b.Tog("moni", "MONI", 24 + 116 * (n % 7), 692 + 52 * (n / 7), 108, 44, "mon_enable:{v};", "mon_enable;", @"^mon_enable:" + tf + ";$", "true", "false"); c.NoPoll = true; c.Hint = "Écoute de l'émission (mon_enable, p.25-26) ; volume dans le cadre RÉGLAGES."; n++;
            c = b.Row("agc", "AGC", 24, 796, 360, 52, 1, "NORMAL=normal,FAST=fast,OFF=off", "agc_mode:0,{v};", "agc_mode:0;", @"^agc_mode:0,(?<v>normal|fast|off);$"); c.NoPoll = true; c.Hint = "Mode de l'AGC (agc_mode, p.26) ; le gain est dans le cadre RÉGLAGES.";
            b.Frame("f_mode", "BANDE / MODE", 10, 464, 830, 190);
            c = b.Row("band", "BANDE", 24, 490, 802, 52, 1, BandsFor(60000000, 0), "vfo:0,0,{v};", "", ""); c.Hint = "Chaque touche envoie la fréquence type de la bande au VFO entouré de jaune ; elle s'allume d'après sa fréquence.";
            b.Row("md0", "MODE", 24, 550, 802, 90, 2, Tci.Modes, "modulation:0,{v};", "modulation:0;", @"^modulation:0,(?<v>[a-z]+);$").Period = 1500;
            b.Frame("f_dial", "VFO", 850, 464, 340, 406); b.Dial("dial", "VFO", 870, 492, 300, 300, "fa", "step");
            c = b.Cho("step", "PAS", 870, 800, 300, 56, "10 Hz=10,100 Hz=100,500 Hz=500,1 kHz=1000,5 kHz=5000,10 kHz=10000,100 kHz=100000", "", "", ""); c.Local = true;
            b.Frame("f_set", "RÉGLAGES", 1200, 464, 650, 506); const int sx = 1214, sp = 156;
            TciKnob(b, "tunedrv", "TUNE DRIVE", sx, 492, 0, 100, 1, "tune_drive:0,{v};", "tune_drive:0;", @"^tune_drive:0,(?<v>\d+);$", "pct", "Puissance de la porteuse de TUNE en % (tune_drive, p.19).");
            TciKnob(b, "agcg", "AGC GAIN", sx + sp, 492, -20, 120, 1, "agc_gain:0,{v};", "agc_gain:0;", @"^agc_gain:0,(?<v>-?\d+);$", "sgn", "Gain de l'AGC en dB (agc_gain, p.26) : -20 à 120.");
            TciKnob(b, "sqll", "SQL niveau", sx + 2 * sp, 492, -140, 0, 1, "sql_level:0,{v};", "sql_level:0;", @"^sql_level:0,(?<v>-?\d+);$", "sgn", "Seuil du squelch en dB (sql_level, p.31) : -140 à 0.");
            TciKnob(b, "monv", "MONI niveau", sx + 3 * sp, 492, -60, 0, 1, "mon_volume:{v};", "mon_volume;", @"^mon_volume:(?<v>-?\d+);$", "sgn", "Volume de l'écoute de l'émission en dB (mon_volume, p.25-26) : -60 à 0.");
            TciKnob(b, "ks", "SPEED", sx, 632, 1, 60, 1, "cw_keyer_speed:{v};", "cw_keyer_speed;", @"^cw_keyer_speed:(?<v>\d+);$", "wpm", "Vitesse du manipulateur en mots par minute (cw_keyer_speed, p.23) : 1 à 60.");
            TciKnob(b, "ksm", "SPEED MACROS", sx + sp, 632, 1, 60, 1, "cw_macros_speed:{v};", "cw_macros_speed;", @"^cw_macros_speed:(?<v>\d+);$", "wpm", "Vitesse des messages CW en mots par minute (cw_macros_speed, p.22) : 1 à 60.");
            TciKnob(b, "bkd", "DÉLAI MACROS", sx + 2 * sp, 632, 10, 1000, 10, "cw_macros_delay:{v};", "cw_macros_delay;", @"^cw_macros_delay:(?<v>\d+);$", "ms", "Délai avant l'émission d'un message CW en ms (cw_macros_delay, p.22-23) : 10 à 1000.");
            TciKnob(b, "digl", "DIGL Hz", sx + 3 * sp, 632, 0, 4000, 10, "digl_offset:{v};", "digl_offset;", @"^digl_offset:(?<v>\d+);$", "raw", "Décalage du mode DIGL en Hz (digl_offset, p.31-32) : 0 à 4000.");
            TciKnob(b, "digu", "DIGU Hz", sx, 772, 0, 4000, 10, "digu_offset:{v};", "digu_offset;", @"^digu_offset:(?<v>\d+);$", "raw", "Décalage du mode DIGU en Hz (digu_offset, p.31-32) : 0 à 4000.");
            TciKnob(b, "rxvol", "VOLUME VOIE 0", sx + sp, 772, -60, 0, 1, "rx_volume:0,0,{v};", "rx_volume:0,0;", @"^rx_volume:0,0,(?<v>-?\d+);$", "sgn", "Niveau de la voie 0 du récepteur 0 en dB (rx_volume, TCI 2.1 p.24) : -60 à 0 ; distinct du volume principal.");
            TciKnob(b, "rxbal", "BALANCE VOIE 0", sx + 2 * sp, 772, -40, 40, 1, "rx_balance:0,0,{v};", "rx_balance:0,0;", @"^rx_balance:0,0,(?<v>-?\d+);$", "sgn", "Balance gauche / droite de la voie 0 en dB (rx_balance, TCI 2.1 p.25) : -40 à +40.");
            c = b.Act("cwstop", "ARRÊT MESSAGES CW", sx + 3 * sp, 800, 130, 60, "cw_macros_stop;"); c.Hint = "Arrête les messages CW en cours d'émission (cw_macros_stop, TCI 2.1 p.9).";
            b.Fin(); c = TciKnob(b, "afsub", "VOLUME VOIE 1", sx + sp, 772, -60, 0, 1, "rx_volume:0,1,{v};", "rx_volume:0,1;", @"^rx_volume:0,1,(?<v>-?\d+);$", "sgn", "Niveau de la voie 1 (VFO B) du récepteur 0 en dB (rx_volume, TCI 2.1 p.24) : -60 à 0. Sert au bouton Contest."); c.Keep(); c.Removed = c.DRemoved = true;      // pas sur la face d'origine
            return r;
        }
    }
}
