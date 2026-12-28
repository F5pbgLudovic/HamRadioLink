using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace HamRadioLink
{
    // Serveur TCI de HamRadioLink : le poste choisi (premier serveur) est présenté aux autres logiciels (journal, JTDX, MSHV…) comme un serveur TCI d'ExpertSDR / Thetis.
    // WebSocket, commandes texte « nom:args; ». Pris en charge : fréquence VFO A / B (vfo, dds), mode (modulation), émission (trx, tune), split (split_enable),
    // S-mètre (rx_smeter, rx_sensors). Les autres commandes du protocole sont retenues et renvoyées telles quelles (le logiciel les voit acceptées, le poste n'est pas touché).
    // Puissance (drive, bouton PWR du poste), volume (bouton AF), son de réception (carte son du poste = clic droit sur AF) et son d'émission (carte son d'émission = clic droit sur PTT) : chacun autorisé ou non dans la fenêtre.
    // Pas d'IQ (le poste n'est pas un récepteur SDR) : iq_start est refusé. Désactivé par défaut ; ce PC seulement sauf « réseau local ».
    // Distinct de TciServer (Tci.cs) qui n'est que le faux serveur des essais. Clés settings.ini : tci.on / tci.port / tci.net / tci.tune / tci.ptt / tci.power / tci.volume / tci.rx / tci.tx.
    public class TciHost : IDisposable
    {
        public readonly int Port; readonly bool lan; readonly Func<Rig> getRig;
        readonly List<TcpListener> listeners = new List<TcpListener>(); volatile bool running; readonly object gate = new object(); readonly List<Client> clients = new List<Client>();
        public volatile bool AllowTuning = true, AllowPtt = true, AllowPower, AllowVolume, AllowRxAudio = true, AllowTxAudio;       // fréquence / mode / split ; émission ; puissance ; volume ; son de réception ; son d'émission
        public int Commands; public event Action<int> ClientsChanged;
        // état annoncé aux clients
        long freqA, freqB; string mode = "usb"; bool tx, split; int smeterDbm = -127; int lastSent = -999;
        readonly Dictionary<string, string> store = new Dictionary<string, string>();
        Thread poll; int audioRate = 48000, drivePct = -1, volDb = -999;
        RigMonitor rxMon, txMon; string rxCard = ""; Client txFrom; readonly Rs rxRs = new Rs(), txRs = new Rs();
        volatile int chronoId, txSince, txHeard; public static int MuteMs = 10000;      // émission avec le son du logiciel : coupée quand plus aucun son n'arrive depuis 10 s
        // rééchantillonneur linéaire (état conservé d'un bloc au suivant)
        class Rs
        {
            double pos; float prev;
            public void Run(float[] b, int n, int rate, int outRate, List<float> o) { double step = rate / (double)outRate; while (pos + 1 < n) { int i = (int)Math.Floor(pos); double f = pos - i; float a = i < 0 ? prev : b[i], c = b[i + 1]; o.Add((float)(a + (c - a) * f)); pos += step; } pos -= n; if (n > 0) prev = b[n - 1]; }
        }

        public TciHost(Func<Rig> getRig, int port, bool lan)
        {
            this.getRig = getRig; Port = port; this.lan = lan;
            store["rit_enable:0"] = "0,false"; store["xit_enable:0"] = "0,false"; store["rx_mute:0"] = "0,false"; store["lock:0"] = "0,false"; store["sql_enable:0"] = "0,false";
            store["rit_offset:0"] = "0,0"; store["xit_offset:0"] = "0,0"; store["rx_enable:0"] = "0,true"; store["iq_samplerate"] = "48000";
        }
        Rig R { get { return getRig(); } }
        public int ClientCount { get { lock (gate) return clients.Count; } }

        public void Start()
        {
            if (lan)
            {
                TcpListener l = new TcpListener(IPAddress.IPv6Any, Port);
                try { l.Server.DualMode = true; NetUtil.StartNoInherit(l); } catch { l = new TcpListener(IPAddress.Any, Port); NetUtil.StartNoInherit(l); }
                listeners.Add(l);
            }
            else
            {
                TcpListener l = new TcpListener(IPAddress.Loopback, Port); NetUtil.StartNoInherit(l); listeners.Add(l);
                try { TcpListener l6 = new TcpListener(IPAddress.IPv6Loopback, Port); NetUtil.StartNoInherit(l6); listeners.Add(l6); } catch { }      // « localhost » donne parfois ::1 d'abord
            }
            running = true;
            foreach (TcpListener l in listeners) { TcpListener ll = l; Thread t = new Thread(delegate() { AcceptLoop(ll); }); t.IsBackground = true; t.Name = "Serveur TCI"; t.Start(); }
            poll = new Thread(PollLoop); poll.IsBackground = true; poll.Name = "TCI état du poste"; poll.Start();
            CatLog.Event("TCI", "serveur TCI : port " + Port + (lan ? " (réseau local)" : " (ce PC seulement)"));
        }
        public void Dispose()
        {
            running = false;
            foreach (TcpListener l in listeners) { try { l.Stop(); } catch { } }
            listeners.Clear(); StopRx(); ReleaseTx(); List<Client> all; lock (gate) all = new List<Client>(clients); foreach (Client c in all) c.Close();
            CatLog.Event("TCI", "serveur TCI arrêté");
        }
        void AcceptLoop(TcpListener l)
        {
            while (running)
            {
                TcpClient tc; try { tc = l.AcceptTcpClient(); } catch { if (!running) return; Thread.Sleep(200); continue; }
                Client c = new Client(this, tc); Thread t = new Thread(c.Run); t.IsBackground = true; t.Name = "Client TCI"; t.Start();
            }
        }

        // ------------------------------------------------------------ modes : TCI <-> libellés du poste
        static string ToTci(string label)
        {
            string u = (label ?? "").ToUpperInvariant(); bool dig = u.Contains("DATA") || u.Contains("PKT") || u.Contains("RTTY") || u.Contains("FSK") || u.Contains("DIG") || u.Contains("PSK");
            if (u.Contains("CW")) return "cw"; if (u.StartsWith("FM") || u.Contains("-FM") || u == "NFM" || u == "WFM") return u == "WFM" ? "wfm" : "nfm"; if (u.StartsWith("AM") || u == "SAM" || u == "DSB") return u == "SAM" ? "sam" : (u == "DSB" ? "dsb" : "am");
            if (u.Contains("LSB") || u.EndsWith("-L") || u.EndsWith("L") && dig) return dig ? "digl" : "lsb"; if (u.Contains("USB") || u.EndsWith("-U") || u.EndsWith("U") && dig) return dig ? "digu" : "usb";
            return dig ? "digu" : null;
        }
        // libellé du poste correspondant à un mode TCI (premier mode de la liste dont la traduction est la même)
        static Item ItemFor(Ctl md, string tci)
        {
            if (md == null) return null; foreach (Item it in md.ItemList) if (ToTci(it.Label) == tci) return it;
            if (tci == "sam" || tci == "dsb") return ItemFor(md, "am"); if (tci == "wfm") return ItemFor(md, "nfm"); if (tci == "nfm") return null; return null;
        }
        string ModeOf(Rig r)
        {
            Ctl md = r.Def.Find("md0"); if (md == null || md.K != Kind.Choice) return mode; string v = r.Get("md0") ?? "\u0001";
            foreach (Item it in md.ItemList) if (it.Match(v)) { string m = ToTci(it.Label); if (m != null) return m; }
            return mode;
        }

        // ------------------------------------------------------------ suivi du poste : annonce aux clients seulement ce qui change
        void PollLoop()
        {
            while (running)
            {
                try
                {
                    Rig r = R; if (r != null && r.Def != null && r.Connected && !r.Loading)
                    {
                        List<string> msgs = new List<string>(); long a = r.GetL("fa"), b = r.Def.Find("fb") != null ? r.GetL("fb") : a; string m = ModeOf(r); bool t = r.Tx, sp = false; Ctl spc = r.Def.Find("split"); if (spc != null) sp = r.IsOn(spc);
                        int sm = r.Def.Find("sm") != null ? Tci.Dbm((int)Math.Max(0, Math.Min(241, r.GetL("sm")))) : -127;
                        lock (gate)
                        {
                            if (a > 0 && a != freqA) { freqA = a; msgs.Add("dds:0," + a + ";"); msgs.Add("vfo:0,0," + a + ";"); }
                            if (b > 0 && b != freqB) { freqB = b; msgs.Add("vfo:0,1," + b + ";"); }
                            if (m != mode) { mode = m; msgs.Add("modulation:0," + m + ";"); }
                            if (t != tx) { tx = t; msgs.Add("trx:0," + (t ? "true" : "false") + ";"); }
                            if (sp != split) { split = sp; msgs.Add("split_enable:0," + (sp ? "true" : "false") + ";"); }
                            if (Math.Abs(sm - smeterDbm) >= 2) { smeterDbm = sm; }
                        }
                        Ctl pw = r.Def.Find("pwr"); if (pw != null && pw.K == Kind.Knob && pw.Max > pw.Min) { int pc = (int)Math.Max(0, Math.Min(100, (r.GetL("pwr") - pw.Min) * 100 / (pw.Max - pw.Min))); if (pc != drivePct) { drivePct = pc; msgs.Add("drive:0," + pc + ";"); msgs.Add("tune_drive:0," + pc + ";"); } }
                        Ctl af = r.Def.Find("af"); if (af != null && af.K == Kind.Knob && af.Max > af.Min) { int db = (int)Math.Round(-60 + 60.0 * Math.Max(0, Math.Min(af.Max - af.Min, r.GetL("af") - af.Min)) / (af.Max - af.Min)); if (db != volDb) { volDb = db; msgs.Add("volume:" + db + ";"); } }
                        if (!t && txFrom != null && unchecked(Environment.TickCount - txSince) > 2000) ReleaseTx();      // émission coupée ailleurs : le son du client s'arrête (pas dans les 2 premières secondes : l'état lu peut dater d'avant l'ordre)
                        Broadcast(msgs);
                        if (Math.Abs(smeterDbm - lastSent) >= 2) { lastSent = smeterDbm; List<Client> all; lock (gate) all = new List<Client>(clients); foreach (Client c in all) if (c.Sensors) c.SendText("rx_sensors:0," + smeterDbm + ";"); }
                    }
                }
                catch { }
                Thread.Sleep(200);
            }
        }
        void Broadcast(List<string> msgs) { if (msgs.Count == 0) return; List<Client> all; lock (gate) all = new List<Client>(clients); foreach (Client c in all) foreach (string s in msgs) c.SendText(s); }
        void Broadcast(string s) { Broadcast(new List<string> { s }); }
        static string B(bool x) { return x ? "true" : "false"; }
        static bool ParseBool(string s) { s = (s ?? "").Trim().ToLowerInvariant(); return s == "true" || s == "1"; }
        static bool TryLong(string s, out long v) { double d; v = 0; if (!double.TryParse((s ?? "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out d)) return false; v = (long)Math.Round(d); return true; }

        List<string> Welcome()
        {
            List<string> l = new List<string>(); Rig r = R; long max = r != null && r.Def != null ? r.Def.MaxFreq : 500000000; string modes = "AM,SAM,DSB,LSB,USB,CW,NFM,WFM,DIGL,DIGU";
            lock (gate)
            {
                l.Add("protocol:ExpertSDR3,1.9;"); l.Add("device:HamRadioLink;"); l.Add("receive_only:false;"); l.Add("trx_count:1;"); l.Add("channels_count:2;");
                l.Add("vfo_limits:10000," + max + ";"); l.Add("if_limits:-48000,48000;"); l.Add("modulations_list:" + modes + ";");
                foreach (KeyValuePair<string, string> kv in store) { int i = kv.Key.IndexOf(':'); l.Add((i < 0 ? kv.Key : kv.Key.Substring(0, i)) + ":" + kv.Value + ";"); }
                if (freqA > 0) { l.Add("dds:0," + freqA + ";"); l.Add("vfo:0,0," + freqA + ";"); l.Add("vfo:0,1," + (freqB > 0 ? freqB : freqA) + ";"); }
                if (drivePct >= 0) { l.Add("drive:0," + drivePct + ";"); l.Add("tune_drive:0," + drivePct + ";"); } if (volDb > -999) l.Add("volume:" + volDb + ";"); l.Add("audio_samplerate:" + audioRate + ";"); l.Add("modulation:0," + mode + ";"); l.Add("trx:0," + B(tx) + ";"); l.Add("split_enable:0," + B(split) + ";"); l.Add("start;"); l.Add("ready;");
            }
            return l;
        }
        // nombre d'arguments d'index (récepteur, voie) de chaque commande : en dessous, c'est une question
        static int IndexArgs(string cmd)
        {
            switch (cmd)
            {
                case "vfo": case "if": case "rx_channel_enable": case "rx_volume": case "rx_balance": case "rx_smeter": case "vfo_lock": case "rx_channel_sensors": return 2;
                case "volume": case "mon_volume": case "mon_enable": case "mute": case "iq_samplerate": case "audio_samplerate": case "cw_macros_speed": case "cw_macros_delay": case "cw_keyer_speed":
                case "audio_stream_sample_type": case "audio_stream_channels": case "audio_stream_samples": case "tx_stream_audio_buffering": case "digl_offset": case "digu_offset": case "app_focus":
                case "spot_clear": case "cw_macros_stop": case "keyer": case "cw_msg": case "cw_macros": case "spot": case "spot_delete": case "rx_sensors_enable": case "tx_sensors_enable": return 0;
            }
            return 1;
        }
        bool Usable(Rig r) { return r != null && r.Def != null && r.Connected && !r.Reiniting && !r.Loading; }

        // ------------------------------------------------------------ commandes d'un client
        void Handle(Client c, string text)
        {
            text = text.Trim(); if (text.Length == 0) return; Commands++;
            int colon = text.IndexOf(':'); string cmd = (colon < 0 ? text : text.Substring(0, colon)).Trim().ToLowerInvariant();
            string[] a = colon < 0 ? new string[0] : text.Substring(colon + 1).Split(','); for (int i = 0; i < a.Length; i++) a[i] = a[i].Trim();
            CatLog.Server("TCI " + Port, text, "");
            long v; Rig r = R;
            switch (cmd)
            {
                case "start": c.SendText("start;"); return;
                case "stop": c.SendText("stop;"); return;
                case "vfo": case "dds":
                    {
                        int need = cmd == "vfo" ? 3 : 2; int ch = cmd == "vfo" && a.Length > 1 && a[1] == "1" ? 1 : 0;
                        if (a.Length >= need && TryLong(a[need - 1], out v))
                        {
                            string id = ch == 1 ? "fb" : "fa";
                            if (AllowTuning && Usable(r) && r.Def.Find(id) != null && v >= 1000 && v <= r.Def.MaxFreq) { r.Set(r.Def.Find(id), v.ToString(CultureInfo.InvariantCulture)); lock (gate) { if (ch == 1) freqB = v; else freqA = v; } Broadcast(cmd == "vfo" ? "vfo:0," + ch + "," + v + ";" : "dds:0," + v + ";"); if (ch == 0) Broadcast("vfo:0,0," + v + ";"); return; }
                            long f0; lock (gate) f0 = ch == 1 ? freqB : freqA; c.SendText(cmd == "vfo" ? "vfo:0," + ch + "," + f0 + ";" : "dds:0," + f0 + ";"); return;
                        }
                        long f; lock (gate) f = ch == 1 ? (freqB > 0 ? freqB : freqA) : freqA; c.SendText(cmd == "vfo" ? "vfo:" + (a.Length > 0 ? a[0] : "0") + "," + ch + "," + f + ";" : "dds:" + (a.Length > 0 ? a[0] : "0") + "," + f + ";"); return;
                    }
                case "modulation":
                    if (a.Length >= 2)
                    {
                        Ctl md = Usable(r) ? r.Def.Find("md0") : null; Item it = AllowTuning ? ItemFor(md, a[1].ToLowerInvariant()) : null;
                        if (it == null) { c.SendText("modulation:0," + mode + ";"); return; }
                        r.Set(md, it.Code); lock (gate) mode = ToTci(it.Label) ?? mode; Broadcast("modulation:0," + mode + ";"); return;
                    }
                    c.SendText("modulation:" + (a.Length > 0 ? a[0] : "0") + "," + mode + ";"); return;
                case "trx":
                    if (a.Length >= 2)
                    {
                        bool on = ParseBool(a[1]); Rig kr = c.Keyed; if (!on && kr != null) r = kr;      // l'arrêt va au poste qui émet, même si un autre poste a été choisi entre-temps
                        Ctl p = (on ? Usable(r) : r != null && r.Def != null) ? r.Def.Find("ptt") : null;      // l'arrêt est toujours accepté : il part dès que le poste est joignable
                        if (p == null || (!AllowPtt && (on || kr == null))) { c.SendText("trx:0," + B(tx) + ";"); return; }
                        bool fromTci = on && a.Length >= 3 && a[2].ToLowerInvariant() == "tci" && AllowTxAudio; if (on) c.Keyed = r; else lock (gate) foreach (Client x in clients) x.Keyed = null;
                        if (fromTci) StartTxAudio(c, r); if (!on) ReleaseTx(); if (on) r.Set(p, p.OnSend); else r.StopTx(null); lock (gate) tx = on; Broadcast("trx:0," + B(on) + ";"); return;
                    }
                    c.SendText("trx:" + (a.Length > 0 ? a[0] : "0") + "," + B(tx) + ";"); return;
                case "tune":
                    if (a.Length >= 2) { c.SendText("tune:0,false;"); return; }      // pas de commande d'accord (TUNE) commune à tous les postes
                    c.SendText("tune:" + (a.Length > 0 ? a[0] : "0") + ",false;"); return;
                case "split_enable":
                    if (a.Length >= 2)
                    {
                        Ctl sp = Usable(r) ? r.Def.Find("split") : null; bool on = ParseBool(a[1]);
                        if (!AllowTuning || sp == null) { c.SendText("split_enable:0," + B(split) + ";"); return; }
                        r.Set(sp, on ? sp.OnSend : sp.OffSend); lock (gate) split = on; Broadcast("split_enable:0," + B(on) + ";"); return;
                    }
                    c.SendText("split_enable:0," + B(split) + ";"); return;
                case "rx_smeter":
                    if (a.Length >= 2) c.SendText("rx_smeter:" + a[0] + "," + a[1] + "," + smeterDbm + ";"); return;
                case "rx_sensors_enable": c.Sensors = a.Length > 0 && ParseBool(a[0]); c.SendText("rx_sensors_enable:" + B(c.Sensors) + ";"); return;
                case "tx_sensors_enable": c.SendText("tx_sensors_enable:" + (a.Length > 0 && ParseBool(a[0]) ? "true" : "false") + ";"); return;
                case "drive": case "tune_drive":
                    {
                        string val = a.Length >= 2 ? a[1] : a.Length == 1 && a[0] != "0" && a[0] != "1" ? a[0] : null; Ctl pw = Usable(r) ? r.Def.Find("pwr") : null;
                        if (val != null && TryLong(val, out v))
                        {
                            if (!AllowPower || pw == null || pw.Max <= pw.Min) { if (drivePct >= 0) c.SendText(cmd + ":0," + drivePct + ";"); return; }
                            int p = (int)Math.Max(0, Math.Min(100, v)); r.Set(pw, (pw.Min + (long)Math.Round(p * (pw.Max - pw.Min) / 100.0)).ToString(CultureInfo.InvariantCulture)); drivePct = p; Broadcast(new List<string> { "drive:0," + p + ";", "tune_drive:0," + p + ";" }); return;
                        }
                        if (drivePct >= 0) c.SendText(a.Length == 0 ? cmd + ":" + drivePct + ";" : cmd + ":0," + drivePct + ";"); return;
                    }
                case "volume": case "rx_volume":
                    {
                        int need = cmd == "volume" ? 1 : 3; Ctl af = Usable(r) ? r.Def.Find("af") : null;
                        if (a.Length >= need && TryLong(a[need - 1], out v))
                        {
                            if (!AllowVolume || af == null || af.Max <= af.Min) { if (volDb > -999) c.SendText("volume:" + volDb + ";"); return; }
                            long db = Math.Max(-60, Math.Min(0, v)); r.Set(af, (af.Min + (long)Math.Round((db + 60) * (af.Max - af.Min) / 60.0)).ToString(CultureInfo.InvariantCulture)); volDb = (int)db; Broadcast("volume:" + db + ";"); return;
                        }
                        if (volDb > -999) c.SendText("volume:" + volDb + ";"); return;
                    }
                case "audio_start":
                    if (!AllowRxAudio || RxCardNow().Length == 0) { c.SendText("audio_stop:0;"); Report(RxCardNow().Length == 0 ? "Serveur TCI : son demandé, mais aucune carte son du poste n'est choisie (clic droit sur le bouton de volume AF)" : "Serveur TCI : son de réception non autorisé"); return; }
                    c.Audio = true; c.SendText("audio_start:0;"); UpdateRx(); return;
                case "audio_stop": c.Audio = false; c.SendText("audio_stop:0;"); UpdateRx(); return;
                case "audio_samplerate":
                    if (a.Length >= 1 && TryLong(a[0], out v))
                    {
                        if (v != 8000 && v != 12000 && v != 24000 && v != 48000) { c.SendText("audio_samplerate:" + audioRate + ";"); return; }
                        bool ch2 = audioRate != (int)v; audioRate = (int)v; Broadcast("audio_samplerate:" + v + ";"); if (ch2) { StopRx(); UpdateRx(); } return;
                    }
                    c.SendText("audio_samplerate:" + audioRate + ";"); return;
                case "audio_stream_sample_type": if (a.Length >= 1) { int t = SampleType(a[0]); if (t >= 0) c.Format = t; } c.SendText("audio_stream_sample_type:" + SampleTypeName(c.Format) + ";"); return;
                case "audio_stream_channels": if (a.Length >= 1 && TryLong(a[0], out v) && (v == 1 || v == 2)) c.Channels = (int)v; c.SendText("audio_stream_channels:" + c.Channels + ";"); return;
                case "audio_stream_samples": if (a.Length >= 1 && TryLong(a[0], out v)) c.Samples = (int)Math.Max(64, Math.Min(16384, v)); c.SendText("audio_stream_samples:" + c.Samples + ";"); return;
                case "iq_start": case "iq_stop": c.SendText("iq_stop:" + (a.Length > 0 ? a[0] : "0") + ";"); return;
                case "tx_power": case "tx_swr": case "tx_sensors": return;
            }
            Generic(c, cmd, a);
        }
        // toute autre commande : un réglage est retenu et renvoyé à tous ; une question reçoit la dernière valeur connue
        void Generic(Client c, string cmd, string[] a)
        {
            int idx = IndexArgs(cmd);
            if (a.Length > idx) { string key = idx == 0 ? cmd : cmd + ":" + string.Join(",", a, 0, idx); string val = string.Join(",", a); lock (gate) if (store.Count < 1000 || store.ContainsKey(key)) store[key] = val; Broadcast(cmd + ":" + val + ";"); return; }
            string k = a.Length == 0 ? cmd : cmd + ":" + string.Join(",", a); string s; bool known; lock (gate) known = store.TryGetValue(k, out s); if (known) c.SendText(cmd + ":" + s + ";");
        }
        void Report(string msg) { if (msg == null) return; CatLog.Event("TCI", msg); try { Rig r = R; AlertLog.Add(r != null && r.Def != null ? r.Def.Key : "TCI", msg); } catch { } }
        string RxCardNow() { Rig r = R; return r != null && r.Def != null ? RxAudio.CardId(r.Def.Key) : ""; }
        // ---- son de réception : carte son du poste (clic droit sur AF) partagée entre les clients qui ont demandé audio_start
        void UpdateRx()
        {
            bool want; lock (gate) want = running && AllowRxAudio && clients.Exists(delegate(Client x) { return x.Audio; }); string card = RxCardNow();
            if (!want || card.Length == 0) { StopRx(); return; }
            lock (gate) { if (rxMon != null && rxCard == card) return; }
            StopRx(); RigMonitor m = new RigMonitor(card, null, false, false, "Serveur TCI : réception du poste"); m.Gain = 0f; m.Problem += delegate(string msg) { if (msg != null) Report("Serveur TCI : carte son du poste indisponible (" + msg + ")"); };
            m.Tap = OnRxAudio; lock (gate) { rxMon = m; rxCard = card; }
        }
        void StopRx() { RigMonitor m; lock (gate) { m = rxMon; rxMon = null; rxCard = ""; } if (m != null) { m.Tap = null; try { m.Stop(); } catch { } } }
        void OnRxAudio(float[] b, int n, int rate)
        {
            List<float> o = new List<float>(); lock (rxRs) rxRs.Run(b, n, rate, audioRate, o); if (o.Count == 0) return; float[] mono = o.ToArray();
            List<Client> l; lock (gate) l = clients.FindAll(delegate(Client x) { return x.Audio; }); foreach (Client c in l) c.QueueRx(mono, audioRate);
        }
        // ---- son d'émission : le serveur cadence le client (type 3), qui répond par des paquets de son (type 2) joués sur la carte son d'émission du poste (MicRoute)
        bool StartTxAudio(Client c, Rig r)
        {
            string card = MicRoute.CardFor(r.Def.Key);
            if (card.Length == 0) { Report("Serveur TCI : émission avec le son du client demandée, mais aucune carte son d'émission n'est choisie (clic droit sur PTT > Carte son d'émission de ce poste)"); return false; }
            lock (gate) { if (txMon != null && txCard != card) { try { txMon.Stop(); } catch { } txMon = null; } if (txMon == null) { RigMonitor m = new RigMonitor(null, card, true, true, "Serveur TCI : son d'émission"); m.Problem += delegate(string msg) { if (msg != null) Report("Serveur TCI : carte son d'émission indisponible (" + msg + ")"); }; txMon = m; txCard = card; } txMon.Muted = false; txFrom = c; txSince = txHeard = Environment.TickCount; }
            int id = ++chronoId;      // un seul cadenceur : un second ordre d'émission remplace le premier
            Thread t = new Thread(delegate()
            {
                Stopwatch sw = Stopwatch.StartNew(); long sent = 0;
                while (running)
                {
                    int rate; lock (gate) { if (txFrom != c || id != chronoId) break; rate = audioRate; } int n = c.Samples;
                    if (unchecked(Environment.TickCount - txHeard) > MuteMs) { Rig kr = c.Keyed; c.Keyed = null; ReleaseTx(); if (kr != null) kr.StopTx("le logiciel TCI n'envoie plus de son"); Report("Émission coupée : le logiciel relié en TCI n'envoie plus de son depuis " + MuteMs / 1000 + " s"); break; }
                    while (sent < (long)(sw.Elapsed.TotalSeconds * rate) + 2L * n) { c.SendBinary(Packet(0, rate, 3, n * 2, 3, 2, new byte[n * 2 * 4])); sent += n; }
                    Thread.Sleep(10);
                }
            });
            t.IsBackground = true; t.Name = "TCI émission"; t.Start(); CatLog.Event("TCI", "émission avec le son du client"); return true;
        }
        string txCard = "";
        void ReleaseTx() { RigMonitor m; lock (gate) { m = txMon; txFrom = null; txMon = null; txCard = ""; } if (m != null) { try { m.Muted = true; m.Stop(); } catch { } } }
        void OnTxAudio(Client c, int rate, float[] mono, int n)
        {
            RigMonitor m; lock (gate) { if (txFrom != c) return; txHeard = Environment.TickCount; if (!tx) return; m = txMon; } if (m == null) return;
            List<float> o = new List<float>(); lock (txRs) txRs.Run(mono, n, rate, 16000, o); if (o.Count == 0) return; short[] pcm = new short[o.Count]; for (int i = 0; i < pcm.Length; i++) pcm[i] = (short)Math.Round(Math.Max(-1f, Math.Min(1f, o[i])) * 32767); m.Feed(pcm);
        }
        // flux binaires : 16 entiers de 32 bits (récepteur, fréquence, format 0 int16 / 1 int24 / 2 int32 / 3 float32, codec, crc, longueur, type 1 son reçu / 2 son émis / 3 cadence, voies), puis les échantillons
        static byte[] Packet(int rx, int rate, int format, int length, int type, int channels, byte[] data)
        {
            byte[] p = new byte[64 + data.Length]; int[] h = { rx, rate, format, 0, 0, length, type, channels }; for (int i = 0; i < h.Length; i++) BitConverter.GetBytes(h[i]).CopyTo(p, i * 4); Buffer.BlockCopy(data, 0, p, 64, data.Length); return p;
        }
        static int SampleType(string s) { switch ((s ?? "").ToLowerInvariant()) { case "int16": return 0; case "int24": return 1; case "int32": return 2; case "float32": return 3; } return -1; }
        static string SampleTypeName(int t) { return t == 0 ? "int16" : t == 1 ? "int24" : t == 2 ? "int32" : "float32"; }
        static int BytesOf(int format) { return format == 0 ? 2 : format == 1 ? 3 : 4; }
        static void PutSample(byte[] b, int o, int format, float v)
        {
            if (format == 3) { BitConverter.GetBytes(v).CopyTo(b, o); return; } double d = Math.Max(-1.0, Math.Min(1.0, v));
            if (format == 0) { int x = (int)Math.Round(d * 32767); b[o] = (byte)x; b[o + 1] = (byte)(x >> 8); }
            else if (format == 1) { int x = (int)Math.Round(d * 8388607); b[o] = (byte)x; b[o + 1] = (byte)(x >> 8); b[o + 2] = (byte)(x >> 16); }
            else { int x = (int)Math.Round(d * 2147483647.0); BitConverter.GetBytes(x).CopyTo(b, o); }
        }
        static float GetSample(byte[] b, int o, int format)
        {
            if (format == 3) return BitConverter.ToSingle(b, o); if (format == 0) return BitConverter.ToInt16(b, o) / 32768f;
            if (format == 1) return ((b[o] << 8 | b[o + 1] << 16 | b[o + 2] << 24) >> 8) / 8388608f; return (float)(BitConverter.ToInt32(b, o) / 2147483648.0);
        }
        void RaiseClients() { Action<int> h = ClientsChanged; if (h != null) h(ClientCount); }

        // ------------------------------------------------------------ un client WebSocket
        class Client
        {
            readonly TciHost srv; readonly TcpClient tcp; NetworkStream ns; readonly object sendLock = new object(); volatile bool closed; readonly string who;
            public volatile bool Sensors, Audio; public volatile Rig Keyed; public volatile int Format = 3, Channels = 2, Samples = 2048; readonly List<float> rxPend = new List<float>();      // Keyed : poste mis en émission par ce client (relâché à son départ)
            public Client(TciHost srv, TcpClient tcp) { this.srv = srv; this.tcp = tcp; try { NetUtil.Client(tcp, 2000); who = tcp.Client.RemoteEndPoint.ToString(); } catch { who = "?"; } }
            public void Run()
            {
                try
                {
                    ns = tcp.GetStream(); if (!Handshake()) { Close(); return; }
                    lock (srv.gate) srv.clients.Add(this); CatLog.Event("TCI", "client " + who + " connecté"); srv.RaiseClients();
                    foreach (string m in srv.Welcome()) SendText(m);
                    List<byte> msg = new List<byte>(); int msgOp = 0;
                    while (!closed && srv.running)
                    {
                        byte[] head = ReadExact(2); bool fin = (head[0] & 0x80) != 0; int op = head[0] & 0x0F; bool masked = (head[1] & 0x80) != 0; long len = head[1] & 0x7F;
                        if (len == 126) { byte[] e = ReadExact(2); len = e[0] << 8 | e[1]; } else if (len == 127) { byte[] e = ReadExact(8); len = 0; for (int i = 0; i < 8; i++) len = len << 8 | e[i]; }
                        if (len > 4 * 1024 * 1024) break;
                        byte[] mask = masked ? ReadExact(4) : null; byte[] data = ReadExact((int)len); if (mask != null) for (int i = 0; i < data.Length; i++) data[i] ^= mask[i & 3];
                        if (op == 8) { SendFrame(0x88, new byte[0]); break; } if (op == 9) { SendFrame(0x8A, data); continue; } if (op == 10) continue;
                        if (op != 0) { msg.Clear(); msgOp = op; } msg.AddRange(data); if (msg.Count > 8 * 1024 * 1024) break; if (!fin) continue;
                        byte[] whole = msg.ToArray(); msg.Clear();
                        if (msgOp == 2) OnBinary(whole);
                        if (msgOp == 1) foreach (string part in Encoding.UTF8.GetString(whole).Split(';')) if (part.Trim().Length > 0) { try { srv.Handle(this, part); } catch (Exception ex) { CatLog.Event("TCI", part + " : " + ex.Message); } }
                    }
                }
                catch { }
                Close();
            }
            bool Handshake()
            {
                List<byte> req = new List<byte>();
                while (req.Count < 16384)
                {
                    int b = ns.ReadByte(); if (b < 0) return false; req.Add((byte)b); int n = req.Count;
                    if (n >= 4 && req[n - 4] == 13 && req[n - 3] == 10 && req[n - 2] == 13 && req[n - 1] == 10) break;
                }
                string key = null, origin = null, host = null;
                foreach (string line in Encoding.ASCII.GetString(req.ToArray()).Split(new[] { "\r\n" }, StringSplitOptions.None))
                {
                    int i = line.IndexOf(':'); if (i <= 0) continue; string nm = line.Substring(0, i).Trim().ToLowerInvariant(), val = line.Substring(i + 1).Trim();
                    if (nm == "sec-websocket-key") key = val; else if (nm == "origin") origin = val; else if (nm == "host") host = val;
                }
                if (key == null) return false; if (NetUtil.Foreign(origin, host)) { srv.Report("Serveur TCI : page web refusée (" + origin + ") : elle voulait commander le poste depuis le navigateur"); return false; }
                string accept; using (SHA1 sha = SHA1.Create()) accept = Convert.ToBase64String(sha.ComputeHash(Encoding.ASCII.GetBytes(key + "258EAFA5-E914-47DA-95CA-C5AB0DC85B11")));
                byte[] resp = Encoding.ASCII.GetBytes("HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Accept: " + accept + "\r\n\r\n");
                lock (sendLock) ns.Write(resp, 0, resp.Length); return true;
            }
            byte[] ReadExact(int n) { byte[] b = new byte[n]; int o = 0; while (o < n) { int r = ns.Read(b, o, n - o); if (r <= 0) throw new System.IO.EndOfStreamException(); o += r; } return b; }
            public void SendBinary(byte[] b) { SendFrame(0x82, b); }
            // son reçu (mono à la fréquence du serveur) : paquets de Samples trames, au format et au nombre de voies demandés
            public void QueueRx(float[] mono, int rate)
            {
                lock (rxPend)
                {
                    rxPend.AddRange(mono); if (rxPend.Count > rate) rxPend.RemoveRange(0, rxPend.Count - rate);      // client qui ne suit pas : une seconde au plus
                    int n = Samples, ch = Channels, fmt = Format, bs = BytesOf(fmt);
                    while (rxPend.Count >= n)
                    {
                        byte[] d = new byte[n * ch * bs]; for (int i = 0; i < n; i++) for (int k = 0; k < ch; k++) PutSample(d, (i * ch + k) * bs, fmt, rxPend[i]);
                        rxPend.RemoveRange(0, n); SendBinary(Packet(0, rate, fmt, n * ch, 1, ch, d));
                    }
                }
            }
            void OnBinary(byte[] b)
            {
                if (b.Length < 64) return; int rate = BitConverter.ToInt32(b, 4), fmt = BitConverter.ToInt32(b, 8), type = BitConverter.ToInt32(b, 24), ch = BitConverter.ToInt32(b, 28);
                if (type != 2) return; if (fmt < 0 || fmt > 3) fmt = 3; if (ch != 1 && ch != 2) ch = 2; if (rate < 8000 || rate > 192000) rate = 48000;
                int bs = BytesOf(fmt), frames = (b.Length - 64) / bs / ch; if (frames <= 0) return; float[] mono = new float[frames];
                for (int i = 0; i < frames; i++) { int o = 64 + i * ch * bs; mono[i] = ch == 1 ? GetSample(b, o, fmt) : (GetSample(b, o, fmt) + GetSample(b, o + bs, fmt)) * 0.5f; }
                srv.OnTxAudio(this, rate, mono, frames);
            }
            public void SendText(string s) { SendFrame(0x81, Encoding.UTF8.GetBytes(s)); }
            void SendFrame(byte first, byte[] data)
            {
                if (closed) return; byte[] head;
                if (data.Length < 126) head = new byte[] { first, (byte)data.Length };
                else if (data.Length < 65536) head = new byte[] { first, 126, (byte)(data.Length >> 8), (byte)data.Length };
                else { head = new byte[10]; head[0] = first; head[1] = 127; long l = data.Length; for (int i = 0; i < 8; i++) head[9 - i] = (byte)(l >> (8 * i)); }
                try { lock (sendLock) { ns.Write(head, 0, head.Length); ns.Write(data, 0, data.Length); } } catch { Close(); }
            }
            public void Close()
            {
                if (closed) return; closed = true; try { tcp.Close(); } catch { }
                bool removed; lock (srv.gate) removed = srv.clients.Remove(this); if (!removed) return;
                CatLog.Event("TCI", "client " + who + " déconnecté");
                if (Audio) { Audio = false; ThreadPool.QueueUserWorkItem(delegate { srv.UpdateRx(); }); }
                Rig kr = Keyed; Keyed = null;
                if (kr != null) { srv.ReleaseTx(); try { if (kr.Link != null && kr.Tx) { kr.StopTx("le logiciel TCI qui l'avait lancée est parti"); if (srv.running) srv.Report("Émission coupée : le logiciel relié en TCI qui l'avait lancée s'est déconnecté"); } } catch { } }      // client parti en émission : retour en réception
                srv.RaiseClients();
            }
        }
    }
}
