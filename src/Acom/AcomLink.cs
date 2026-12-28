using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Threading;

namespace HamRadioLink
{
    // Port de liaison avec l'amplificateur : port serie reel, ou ampli simule (essais sans materiel).
    public interface IAcomPort
    {
        bool IsOpen { get; }
        bool Open(string name, out string error);
        void Close();
        void Write(byte[] data);
        event Action<byte[]> Received;
    }

    public class AcomSerialPort : IAcomPort
    {
        SerialPort sp; public event Action<byte[]> Received;
        public bool IsOpen { get { return sp != null && sp.IsOpen; } }
        public bool Open(string name, out string error)
        {
            error = null;
            try
            {
                sp = new SerialPort(name, 9600, Parity.None, 8, StopBits.One); sp.Handshake = Handshake.None; sp.DtrEnable = false; sp.RtsEnable = false; sp.ReadTimeout = 500; sp.WriteTimeout = 1000;
                sp.DataReceived += delegate { try { int n = sp.BytesToRead; if (n <= 0) return; byte[] b = new byte[n]; int r = sp.Read(b, 0, n); if (r < n) Array.Resize(ref b, r); Action<byte[]> h = Received; if (h != null && r > 0) h(b); } catch { } };
                sp.Open(); return true;
            }
            catch (Exception ex) { error = ex.Message; try { if (sp != null) sp.Dispose(); } catch { } sp = null; return false; }
        }
        public void Close() { try { if (sp != null) { if (sp.IsOpen) sp.Close(); sp.Dispose(); } } catch { } sp = null; }
        public void Write(byte[] data) { if (IsOpen) sp.Write(data, 0, data.Length); }
    }

    // Ampli ACOM simulé : repond comme un 500S (identification, telemetrie, mode, bande, arret). Sert aux essais et a la demonstration.
    public class AcomSimPort : IAcomPort
    {
        public event Action<byte[]> Received;
        public bool IsOpen { get; private set; }
        public int Mode = 5, Band = 9; public bool AutoTx = true, ForceTx; public int Model = AcomProto.Model500S; public int FaultCode = 255;      // défaut simulé, 255 = aucun
        long clock = 11 * 86400L + 17 * 3600L + 10 * 60L + 50;
        Timer tmr; bool telemetry; int tick, off; readonly object lk = new object(); readonly AcomProto.Parser parser = new AcomProto.Parser();      // off : l'extinction demandée prend deux secondes
        public static readonly int[][] Bands = new int[][] { new[] { 1800, 2000 }, new[] { 3500, 4000 }, new[] { 7000, 7300 }, new[] { 10100, 10150 }, new[] { 14000, 14350 }, new[] { 18068, 18168 }, new[] { 21000, 21450 }, new[] { 24890, 24990 }, new[] { 28000, 29700 } };

        public bool Open(string name, out string error) { error = null; IsOpen = true; return true; }
        public void Close() { IsOpen = false; if (tmr != null) { tmr.Dispose(); tmr = null; } telemetry = false; }
        public void Write(byte[] data)
        {
            if (!IsOpen) return;
            List<byte[]> fr; lock (lk) fr = parser.Feed(data, data.Length);
            foreach (byte[] f in fr) Handle(f);
        }
        void Send(byte[] f) { Action<byte[]> h = Received; if (h != null) h(f); }

        void Handle(byte[] f)
        {
            byte type = f[1];
            if (type == 0x81 && f.Length >= 7)
            {
                byte a = f[3], arg = f[5];
                if (a == 1) { Reply(arg); }
                else if (a == 2) { if (arg == 5 || arg == 6) { if (Mode != 10) Mode = arg; } else if (arg == 10) { off = tick + 5; Mode = 10; } }
                else if (a == 9)
                {
                    if (arg == 128) Band = Band >= Bands.Length ? 1 : Band + 1; else if (arg == 64) Band = Band <= 1 ? Bands.Length : Band - 1; else if (arg >= 1 && arg <= Bands.Length) Band = arg;
                    Reply(AcomProto.MsgBand);
                }
            }
            else if (type == 0x92) { telemetry = true; if (tmr == null) tmr = new Timer(delegate { OnTick(); }, null, 100, 400); }
            else if (type == 0x91) telemetry = false;
        }
        void Reply(byte msg)
        {
            if (msg == AcomProto.MsgHw) Send(HwFrame());
            else if (msg == AcomProto.MsgBand) Send(BandFrame());
            else if (msg == AcomProto.MsgState) Send(StateFrame());
        }
        void OnTick()
        {
            if (!IsOpen || !telemetry) return;
            tick++; clock++;
            if (Mode == 10 && tick >= off) { Mode = 5; telemetry = false; return; }
            Send(StateFrame()); if (tick % 3 == 0) Send(BandFrame());
        }

        static void P(byte[] f, int i, int v) { f[i] = (byte)(v & 255); f[i + 1] = (byte)((v >> 8) & 255); }
        bool Tx { get { if (Mode != 6 && Mode != 7) return false; if (ForceTx) return true; return AutoTx && (tick / 8) % 3 == 1; } }
        byte[] StateFrame()
        {
            byte[] f = new byte[68]; f[0] = AcomProto.Start; f[1] = AcomProto.MsgState; f[2] = 68;
            int mode = Mode; if (mode == 6 && Tx) mode = 7;
            f[3] = (byte)(mode << 4); f[4] = 0x10;
            bool tx = mode == 7; int fw = tx ? 462 : 0, rf = tx ? 9 : 0, pin = tx ? 560 : 0;
            P(f, 8, tx ? 7850 : (mode == 6 ? 380 : 0)); P(f, 10, 0);
            P(f, 12, (int)(clock >> 16)); P(f, 14, (int)(clock & 0xFFFF));
            P(f, 16, 273 + (tx ? 41 : 33)); P(f, 18, 273 + 33);
            P(f, 20, pin); P(f, 22, fw); P(f, 24, rf); P(f, 26, tx ? 118 : 0);
            P(f, 28, tx ? 1180 : 0); P(f, 30, 0); P(f, 32, 0); P(f, 34, 0);
            P(f, 36, 5300); P(f, 38, 270); P(f, 40, tx ? 505 : (mode >= 5 ? 520 : 0)); P(f, 42, 0);
            P(f, 44, tx ? 15600 : (mode == 6 ? 700 : 0)); P(f, 46, 0);
            P(f, 48, tx ? 28500 : 0);
            for (int i = 0; i < 8; i++) P(f, 50 + 2 * i, mode >= 6 && i < 2 ? 2650 : 0);
            f[66] = (byte)FaultCode; f[67] = AcomProto.Checksum(f); return f;
        }
        byte[] BandFrame()
        {
            byte[] f = new byte[17]; f[0] = AcomProto.Start; f[1] = AcomProto.MsgBand; f[2] = 17;
            f[3] = 1; f[4] = 1; f[5] = (byte)Band; f[6] = 1; f[7] = 1;
            int[] b = Bands[Band - 1]; P(f, 8, b[0]); P(f, 10, b[1]); P(f, 12, b[0]); P(f, 14, b[1]); f[16] = AcomProto.Checksum(f); return f;
        }
        byte[] HwFrame()
        {
            byte[] f = new byte[30]; f[0] = AcomProto.Start; f[1] = AcomProto.MsgHw; f[2] = 30;
            f[3] = (byte)Model; f[4] = 7; f[5] = 1; f[6] = 3; f[7] = 2; f[8] = 0; f[9] = 1; f[10] = 0; f[11] = 1; f[12] = 0; f[13] = 1; f[14] = 2; f[15] = 1;
            string sn = "SIM000500S01"; for (int i = 0; i < 12; i++) f[16 + i] = (byte)sn[i];
            f[28] = 1; f[29] = AcomProto.Checksum(f); return f;
        }
    }

    // Liaison avec l'amplificateur : connexion, acquittement des messages, telemetrie, commandes. Les valeurs sont lues par la fenetre (Version change a chaque message).
    public class AcomLink
    {
        public const string SimName = "SIMULATEUR";
        IAcomPort port; readonly AcomProto.Parser parser = new AcomProto.Parser(); readonly object lk = new object(); Timer watch;
        public AcomState State; public AcomBand Band; public AcomHw Hw; public int Version; public string Status = "Déconnecté"; public bool Connected, Connecting, ShuttingDown;
        public string TypeKey, Profile; DateTime tConnect, tState, tAnyMsg, tPoll; public string PortName; public string LastError;
        public event Action Changed;

        public AcomLink(IAcomPort p) { port = p; port.Received += OnData; }
        public static AcomLink Create(string name) { IAcomPort p = (name == SimName) ? (IAcomPort)new AcomSimPort { Model = AcomModel.ByKey(AcomCfg.Type).Id } : new AcomSerialPort(); AcomLink l = new AcomLink(p); l.PortName = name; return l; }
        public IAcomPort Port { get { return port; } }

        void Bump(string status) { lock (lk) { if (status != null) Status = status; Version++; } Action h = Changed; if (h != null) { try { h(); } catch { } } }

        // Rien de ce qui touche au port serie ne s'execute dans le fil de l'interface : ouverture, fermeture et ecritures passent par des fils d'arriere-plan.
        readonly Queue<byte[]> txq = new Queue<byte[]>(); readonly AutoResetEvent txEv = new AutoResetEvent(false); readonly object portLk = new object(); Thread txThread; volatile bool txRun; int gen;

        public static Func<AcomLink, string> Busy;   // renvoie un message si le meme ampli (meme port) est deja actif sur un autre poste
        public string ProfName;
        public bool Connect()
        {
            int g; { string busy = Busy != null ? Busy(this) : null; if (busy != null) { LastError = busy; Bump(busy); return false; } }
            lock (lk) { if (Connected || Connecting) return true; Connecting = true; ShuttingDown = false; State = null; Band = null; Hw = null; tConnect = tAnyMsg = tState = tPoll = DateTime.UtcNow; g = ++gen; }
            parser.Clear(); Bump("Connexion en cours..."); StartWriter();
            ThreadPool.QueueUserWorkItem(delegate
            {
                string err; bool ok;
                lock (portLk) ok = port.Open(PortName, out err);
                if (!ok) { LastError = err; if (g == gen) Stop("Port " + PortName + " : " + err); return; }
                if (g != gen) { lock (portLk) { try { port.Close(); } catch { } } return; }   // deconnecte pendant l'ouverture
                Send(AcomProto.CmdRequestMessage(AcomProto.MsgHw));
                lock (lk) { if (g == gen && (Connecting || Connected)) watch = new Timer(delegate { Watch(); }, null, 700, 700); }
            });
            return true;
        }

        public void Disconnect() { Stop("Déconnecté"); }
        void Stop(string status)
        {
            bool was; Timer w;
            lock (lk) { was = Connected; Connected = false; Connecting = false; ShuttingDown = false; gen++; w = watch; watch = null; }
            if (w != null) w.Dispose();
            txRun = false; txEv.Set(); lock (txq) txq.Clear();
            Bump(status);
            ThreadPool.QueueUserWorkItem(delegate
            {
                lock (portLk) { try { if (was && port.IsOpen) port.Write(AcomProto.CmdTelemetryOff()); } catch { } try { port.Close(); } catch { } }
            });
        }

        void StartWriter()
        {
            if (txThread != null && txThread.IsAlive && txRun) return;
            txRun = true; Thread t = new Thread(WriteLoop); t.IsBackground = true; t.Name = "AcomTx"; txThread = t; t.Start();
        }
        void WriteLoop()
        {
            while (txRun)
            {
                byte[] f = null; lock (txq) { if (txq.Count > 0) f = txq.Dequeue(); }
                if (f == null) { txEv.WaitOne(400); continue; }
                try { lock (portLk) { if (port.IsOpen) port.Write(f); } } catch (Exception ex) { LastError = ex.Message; }
            }
        }

        void Watch()
        {
            DateTime now = DateTime.UtcNow; bool conn, ing, sd;
            lock (lk) { conn = Connected; ing = Connecting; sd = ShuttingDown; }
            if (ing && (now - tConnect).TotalSeconds > 5) { Stop("Pas de réponse de l'ampli sur " + PortName); return; }
            if (conn && sd && (now - tAnyMsg).TotalSeconds > 2) { Stop("Ampli éteint"); return; }
            if (conn && !sd && (now - tState).TotalSeconds > 3 && (now - tPoll).TotalSeconds > 2)
            {   // la telemetrie automatique n'arrive pas : on interroge l'ampli
                tPoll = now; Send(AcomProto.CmdTelemetryOn()); Send(AcomProto.CmdRequestMessage(AcomProto.MsgState)); Send(AcomProto.CmdRequestMessage(AcomProto.MsgBand));
                if ((now - tState).TotalSeconds > 12) { Stop("Plus de nouvelles de l'ampli"); }
            }
        }

        void OnData(byte[] data)
        {
            List<byte[]> fr; lock (lk) fr = parser.Feed(data, data.Length);
            foreach (byte[] f in fr)
            {
                tAnyMsg = DateTime.UtcNow; byte num = f[1];
                Send(AcomProto.CmdAck(num));
                if (num == AcomProto.MsgHw)
                {
                    AcomHw h = AcomProto.DecodeHw(f); if (h == null) continue; bool first; { int pm = Hw != null ? Hw.Model : -1; if (pm != h.Model) { try { CatLog.Event("ampli", "modèle annoncé par l'ampli : octet " + h.Model + " (" + AcomProto.ModelName(h.Model) + (pm >= 0 ? ", avant : " + pm : "") + "), modèle choisi : " + AcomModel.ByKey(AcomCfg.Type).Name + (h.Model != AcomModel.ByKey(AcomCfg.Type).Id ? " (différent : le choix fait foi)" : "")); } catch { } } }
                    lock (lk) { Hw = h; first = Connecting; if (first) { Connecting = false; Connected = true; tState = DateTime.UtcNow; } }
                    if (first) { Send(AcomProto.CmdTelemetryOn()); Bump("Connecté : " + AcomProto.ModelName(h.Model) + " (micrologiciel " + h.Firmware + ")"); } else Bump(null);
                }
                else if (num == AcomProto.MsgState)
                {
                    AcomState s = AcomProto.DecodeState(f); if (s == null) continue; bool sd = s.ShuttingDown;
                    lock (lk) { State = s; tState = DateTime.UtcNow; if (sd) ShuttingDown = true; }
                    Bump(sd ? "Arrêt de l'ampli en cours..." : null);
                }
                else if (num == AcomProto.MsgBand) { AcomBand b = AcomProto.DecodeBand(f); if (b != null) { lock (lk) Band = b; Bump(null); } }
            }
        }

        void Send(byte[] f) { lock (txq) { if (txq.Count > 64) txq.Dequeue(); txq.Enqueue(f); } txEv.Set(); }
        public bool Ready { get { lock (lk) return Connected && !ShuttingDown; } }
        public void Operate() { if (Ready) Send(AcomProto.CmdOperate()); }
        public void Standby() { if (Ready) Send(AcomProto.CmdStandby()); }
        public void ToggleMode() { AcomState s = State; if (s == null || !Ready) return; if (s.Operate) Standby(); else Operate(); }
        public void SetBand(byte id) { if (Ready) Send(AcomProto.CmdSetBand(id)); }
        public void BandUp() { if (Ready) Send(AcomProto.CmdNextBand()); }
        public void BandDown() { if (Ready) Send(AcomProto.CmdPrevBand()); }
        public void SetBand(int id) { if (Ready) Send(AcomProto.CmdSetBand((byte)id)); }
        public void PowerOff() { if (Ready) Send(AcomProto.CmdPowerOff()); }

        // Mise sous tension a distance : DTR et RTS a l'etat haut pendant 3 s sur le port de l'ampli puis rien.
        public static void PowerOn(string portName, Action<string> done)
        {
            if (portName == SimName || string.IsNullOrEmpty(portName)) { if (done != null) done(portName == SimName ? "Ampli simulé : mise sous tension simulée" : "Aucun port choisi"); return; }
            ThreadPool.QueueUserWorkItem(delegate
            {
                string msg = "Mise sous tension envoyée sur " + portName;
                try
                {
                    SerialPort p = new SerialPort(portName, 9600, Parity.None, 8, StopBits.One); p.Handshake = Handshake.None; p.DtrEnable = false; p.RtsEnable = false;
                    p.Open(); p.DtrEnable = true; p.RtsEnable = true; Thread.Sleep(3000); p.DtrEnable = false; p.RtsEnable = false; p.Close();
                }
                catch (Exception ex) { msg = "Mise sous tension impossible : " + ex.Message; }
                if (done != null) done(msg);
            });
        }
    }
}
