using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace HamRadioLink
{
    // Liaison avec un IC-PW2 : connexion, lecture de l'etat, commandes (une a la fois, jamais rejouees). Adresse « SIMULATEUR » = ampli simule, sans reseau.
    public class Pw2Link
    {
        public const string SimName = "SIMULATEUR";
        public string Host = "", User = "", Pass = "", Profile = "", ProfName = ""; public int Port = Pw2Proto.Port, MainsV;
        public bool Connected, Connecting; public string Status = "Déconnecté", LastResult = ""; public int Version;
        public event Action Changed;
        public Pw2Sim Sim;
        readonly object lk = new object(); Pw2State state; DateTime tStatus = DateTime.MinValue, tuneSeen = DateTime.MinValue; long rev; int gen, seq;
        TcpClient tcp; NetworkStream ns; readonly object wlk = new object();
        byte[] keyAck; int powerAck;   // 0 = rien, 1 = accepte, 2 = refuse
        readonly Queue<string[]> cmds = new Queue<string[]>(); Thread worker; readonly AutoResetEvent cmdEv = new AutoResetEvent(false); volatile bool workRun;
        public bool IsSim { get { return string.Equals(Host, SimName, StringComparison.OrdinalIgnoreCase); } }

        public Pw2State State { get { lock (lk) return state; } }
        public double AgeSec { get { lock (lk) return tStatus == DateTime.MinValue ? 1e9 : (DateTime.UtcNow - tStatus).TotalSeconds; } }
        void Bump(string status) { if (status != null && status != Status) { try { CatLog.Event("ampli", "IC-PW2 état : " + status); } catch { } } lock (lk) { if (status != null) Status = status; Version++; Monitor.PulseAll(lk); } Action h = Changed; if (h != null) { try { h(); } catch { } } }
        public int Results; void Say(string r) { lock (lk) { LastResult = r; Results++; } Bump(null); try { CatLog.Event("ampli", "IC-PW2 : " + r); } catch { } }      // Results : le même refus deux fois de suite est aussi une nouvelle (voix)

        // ---- connexion
        public bool Connect()
        {
            string e = Pw2Proto.CheckCredential("Identifiant", User) ?? Pw2Proto.CheckCredential("Mot de passe", Pass);
            if (Host.Trim().Length == 0) { Bump("Adresse de l'ampli à saisir (clic droit sur Ampli)."); return false; }
            if (!IsSim && e != null) { Bump(e); return false; }
            int g;
            lock (lk) { if (Connected || Connecting) return true; Connecting = true; state = null; tStatus = DateTime.MinValue; tuneSeen = DateTime.MinValue; g = ++gen; seq = 0; LastResult = ""; }
            Bump("Connexion en cours...");
            StartWorker();
            Thread t = new Thread(delegate() { Run(g); }); t.IsBackground = true; t.Name = "Pw2Link"; t.Start();
            return true;
        }
        public void Disconnect() { Stop("Déconnecté"); }
        void Stop(string status)
        {
            TcpClient c; lock (lk) { Connected = false; Connecting = false; gen++; c = tcp; tcp = null; ns = null; state = null; tStatus = DateTime.MinValue; Monitor.PulseAll(lk); }
            workRun = false; cmdEv.Set(); lock (cmds) cmds.Clear();
            if (c != null) { try { c.Close(); } catch { } }
            Sim = null; Bump(status);
        }
        void Fail(int g, string why) { lock (lk) { if (g != gen) return; } Stop(why); }

        void Run(int g)
        {
            try
            {
                if (IsSim) { Sim = new Pw2Sim(this); lock (lk) { if (g != gen) return; } while (true) { lock (lk) { if (g != gen) return; } Sim.Tick(); Thread.Sleep(120); } }
                TcpClient c = new TcpClient(); IAsyncResult ar = c.BeginConnect(Host.Trim(), Port, null, null);
                if (!ar.AsyncWaitHandle.WaitOne(5000)) { try { c.Close(); } catch { } Fail(g, "Pas de réponse de l'ampli à " + Host + ":" + Port); return; }
                c.EndConnect(ar); try { c.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.KeepAlive, true); } catch { } c.NoDelay = true;
                NetworkStream s = c.GetStream(); s.ReadTimeout = 1000; s.WriteTimeout = 5000;
                lock (lk) { if (g != gen) { c.Close(); return; } tcp = c; ns = s; }
                DateTime t0 = DateTime.UtcNow;
                Send(0, Pw2Proto.LoginHello());
                int ch; byte[] body = ReadFrame(s, out ch, delegate { return g != gen || (DateTime.UtcNow - t0).TotalSeconds > 5; });
                if (ch != 0) throw new InvalidDataException("Question de connexion attendue");
                Send(0, Pw2Proto.LoginBody(User, Pass, body));
                t0 = DateTime.UtcNow; body = ReadFrame(s, out ch, delegate { return g != gen || (DateTime.UtcNow - t0).TotalSeconds > 5; });
                if (ch != 0 || body.Length < 5 || body[0] != 3 || body[1] != 0 || body[2] != 0 || body[3] != 0) throw new InvalidDataException("Réponse de connexion inattendue");
                if (body[4] != 0) { Fail(g, "L'ampli refuse l'identifiant ou le mot de passe."); return; }
                Bump("Connecté, attente de l'état...");
                while (true)
                {
                    body = ReadFrame(s, out ch, delegate
                    {
                        if (g != gen) return true; Pw2State st = State;
                        return (st == null || st.Power != "off") && AgeSec > 5 && (DateTime.UtcNow - t0).TotalSeconds > 5;   // un ampli eteint peut rester muet
                    });
                    OnFrame(ch, body);
                }
            }
            catch (OperationCanceledException) { Fail(g, lastWhy ?? "Plus de nouvelles de l'ampli"); }
            catch (Exception ex) { lock (lk) { if (g != gen) return; } Fail(g, "Liaison coupée : " + ex.Message); }
        }
        string lastWhy;

        static byte[] ReadExact(NetworkStream s, int n, Func<bool> abort)
        {
            byte[] b = new byte[n]; int got = 0;
            while (got < n)
            {
                try { int r = s.Read(b, got, n - got); if (r <= 0) throw new EndOfStreamException("l'ampli a fermé la connexion"); got += r; }
                catch (IOException ex) { if (!(ex.InnerException is SocketException) || ((SocketException)ex.InnerException).SocketErrorCode != SocketError.TimedOut) throw; if (abort()) throw new OperationCanceledException(); }
            }
            return b;
        }
        static byte[] ReadFrame(NetworkStream s, out int channel, Func<bool> abort)
        {
            byte[] h = ReadExact(s, 16, abort); int n = Pw2Proto.ParseHeader(h, out channel);
            if (n < 0) throw new InvalidDataException("trame invalide");
            return n == 0 ? new byte[0] : ReadExact(s, n, abort);
        }
        public void Send(int channel, byte[] body)
        {
            if (Sim != null) { Sim.Handle(channel, body); return; }
            lock (wlk) { NetworkStream s = ns; if (s == null) throw new IOException("pas de liaison"); byte[] f = Pw2Proto.Frame(channel, body, seq); seq = (seq + 1) & 0xFFFF; s.Write(f, 0, f.Length); }
        }

        // ---- trames recues (ou emises par l'ampli simule)
        public void OnFrame(int ch, byte[] body)
        {
            if (ch == 1)
            {
                Pw2State st = Pw2Proto.Decode(body); if (st == null) return; DateTime now = DateTime.UtcNow;
                lock (lk)
                {
                    if (st.Power != "on") tuneSeen = DateTime.MinValue; else if (st.Tuning) tuneSeen = now;
                    if (tuneSeen != DateTime.MinValue) { if ((now - tuneSeen).TotalSeconds < 0.6 || !(st.TxKnown && !st.Tx)) { st.Tuning = true; st.TunerOn = true; } else tuneSeen = DateTime.MinValue; }
                    state = st; tStatus = now; rev++; bool first = Connecting; if (first) { Connecting = false; Connected = true; }
                    Monitor.PulseAll(lk); if (first) Status = "Connecté" + (IsSim ? " (ampli simulé)" : " à " + Host);
                    Version++;
                }
                Action h = Changed; if (h != null) { try { h(); } catch { } }
            }
            else if (ch == 3 && body.Length >= 8 && body[0] == 1) { lock (lk) { keyAck = body; Monitor.PulseAll(lk); } }
            else if (ch == 4)
            {
                if (body.Length == 1 && body[0] == 3) { lastWhy = "Une autre application a pris la main sur l'ampli."; Stop(lastWhy); return; }
                if (body.Length >= 2 && body[0] == 1) lock (lk) { powerAck = body[1] == 0 ? 1 : 2; Monitor.PulseAll(lk); }
            }
        }

        // ---- commandes : file d'attente servie par un seul fil, une commande a la fois
        void StartWorker()
        {
            if (workRun) return; workRun = true; Thread t = new Thread(WorkLoop); t.IsBackground = true; t.Name = "Pw2Cmd"; worker = t; t.Start();
        }
        public void Command(string name, string arg, int n)
        {
            if (!Connected) { Say("Connectez-vous d'abord à l'ampli."); return; }
            lock (cmds) { if (cmds.Count >= 4) return; cmds.Enqueue(new string[] { name, arg ?? "", n.ToString() }); } cmdEv.Set();
        }
        void WorkLoop()
        {
            while (workRun)
            {
                string[] c = null; lock (cmds) { if (cmds.Count > 0) c = cmds.Dequeue(); }
                if (c == null) { cmdEv.WaitOne(400); continue; }
                try { Execute(c[0], c[1], int.Parse(c[2])); }
                catch (BlockedException b) { Say(b.Message); }
                catch (Exception ex) { Say("Résultat non confirmé (" + ex.Message + ") : liaison coupée, reconnectez-vous pour voir l'état réel."); Stop("Liaison coupée par sécurité"); }
            }
        }
        class BlockedException : Exception { public BlockedException(string m) : base(m) { } }

        bool WaitFor(Func<bool> pred, int ms)
        {
            DateTime end = DateTime.UtcNow.AddMilliseconds(ms);
            lock (lk) { while (!pred()) { double left = (end - DateTime.UtcNow).TotalMilliseconds; if (left <= 0 || !Connected) return pred(); Monitor.Wait(lk, (int)Math.Min(left, 200)); } return true; }
        }
        bool Fresh() { return tStatus != DateTime.MinValue && (DateTime.UtcNow - tStatus).TotalSeconds <= 0.3; }
        void Guard(string name, string arg)
        {
            string r; lock (lk) r = Pw2Proto.BlockReason(state, Connected, tStatus == DateTime.MinValue ? 1e9 : (DateTime.UtcNow - tStatus).TotalSeconds, name, arg, MainsV);
            if (r != null) throw new BlockedException(r);
        }
        void Execute(string name, string arg, int n)
        {
            if (name == "power")
            {
                lock (lk) powerAck = 0; Send(4, new byte[] { 0, (byte)(arg == "on" ? 1 : 0) });
                if (!WaitFor(delegate { return powerAck != 0; }, 5000)) throw new TimeoutException("pas d'accusé de réception");
                if (powerAck == 2) throw new BlockedException("L'ampli a refusé la commande."); Say(arg == "on" ? "Mise sous tension demandée." : "Arrêt demandé."); return;
            }
            if (!WaitFor(Fresh, 3000)) throw new BlockedException("Pas d'état récent de l'ampli : commande non envoyée.");
            Guard(name, arg);
            long r0; Pw2State s; lock (lk) { r0 = rev; s = state; }
            if (name == "tune") { Press(new byte[] { 0, 1 }, true); if (!WaitFor(delegate { return rev > r0 && state != null && state.Tuning; }, 5000)) throw new TimeoutException("l'accord n'a pas démarré"); Say("Accord lancé."); return; }
            string field = null; int desiredN = n; bool desiredOp = arg == "oper"; string desiredS = arg;
            int selected = s.Input; byte[] target;
            switch (name)
            {
                case "operate": if (s.Operate == desiredOp) { Say("Déjà dans cet état."); return; } target = new byte[] { 0, 2 }; field = "operate"; break;
                case "tuner": { string cur = s.Atu; if (cur != "on" && cur != "off") throw new BlockedException("État de l'accordeur inconnu."); if (cur == arg) { Say("Déjà dans cet état."); return; } target = new byte[] { 0, 1 }; field = "tuner"; break; }
                case "input": if (n < 1 || n > 2) return; if (s.Input == n) { Say("Déjà sur cette entrée."); return; } if (s.Input == 0) throw new BlockedException("Entrée active inconnue : commande refusée."); target = new byte[] { 0, (byte)(3 + n) }; field = "input"; break;
                case "antenna": if (n < 1 || n > 6) return; if (selected != 1 && selected != 2) throw new BlockedException("Entrée active inconnue : commande refusée."); if (s.Ant[selected - 1] == n) { Say("Déjà sur cette antenne."); return; } target = new byte[] { 0, (byte)((selected == 1 ? 10 : 16) + n - 1) }; field = "antenna"; break;
                case "level": if (s.Level.Length == 0) throw new BlockedException("Niveau inconnu : commande refusée."); if (s.Level == arg) { Say("Déjà à ce niveau."); return; } target = new byte[] { 1, 0, 246, 0, 159 }; field = "level"; break;
                default: return;
            }
            Press(target, false);
            Func<bool> ok = delegate
            {
                Pw2State c = state; if (rev <= r0 || c == null) return false;
                switch (field)
                {
                    case "operate": return c.Operate == desiredOp;
                    case "tuner": return c.Atu == desiredS;
                    case "input": return c.Input == desiredN;
                    case "antenna": return c.Input == selected && c.Ant[selected - 1] == desiredN;
                    default: return c.Level == desiredS;
                }
            };
            if (!WaitFor(ok, 5000)) throw new BlockedException("Aucun changement constaté : cette entrée ou cette antenne n'est peut-être pas active sur l'ampli. La liaison est conservée.");
            Say("Commande exécutée : " + Describe(name, arg, n));
        }
        static string Describe(string name, string arg, int n)
        {
            switch (name) { case "operate": return arg == "oper" ? "OPERATE" : "STANDBY"; case "tuner": return arg == "on" ? "accordeur actif" : "accordeur en bypass"; case "input": return "entrée " + n; case "antenna": return "antenne " + n; case "level": return arg == "1k" ? "1 kW" : "500 W"; }
            return name;
        }

        // appui sur une touche de l'ampli : evenement 1, accuse, puis evenement 2 (ou 3 pour un appui long de TUNE)
        void Press(byte[] target, bool hold)
        {
            lock (lk) keyAck = null; DateTime start = DateTime.UtcNow;
            byte[] ev = new byte[1 + target.Length]; ev[0] = 1; Array.Copy(target, 0, ev, 1, target.Length); Send(2, ev);
            if (!WaitFor(delegate { return keyAck != null; }, 5000)) throw new TimeoutException("pas d'accusé de touche");
            byte[] ack; lock (lk) ack = keyAck;
            if (ack[1] != 1) throw new BlockedException("L'ampli a refusé cette touche (fonction inactive ?). La liaison est conservée.");
            if (ack[2] == 0 && !hold) return;
            if (ack[2] != 1 || ack[3] != 1 || ack[4] > 1) throw new InvalidDataException("accusé de touche non pris en charge");
            double thr = ((ack[6] << 8) | ack[7]) / 1000.0;
            if (hold)
            {
                if (target.Length != 2 || target[1] != 1 || ack[4] != 1 || Math.Abs(thr - 0.5) > 0.001) throw new InvalidDataException("accusé d'appui long non pris en charge");
                double w = thr - (DateTime.UtcNow - start).TotalSeconds; if (w > 0) Thread.Sleep((int)(w * 1000));
                if (!WaitFor(Fresh, 3000)) { Send(2, Cat(0, target)); throw new TimeoutException("état non rafraîchi pendant l'appui"); }
                try { Guard("tune", ""); } catch (BlockedException b) { Send(2, Cat(0, target)); throw new InvalidOperationException("TUNE annulé : " + b.Message); }
                Send(2, Cat(3, target));
            }
            else
            {
                bool hasHold = ack[4] == 1; double el = (DateTime.UtcNow - start).TotalSeconds;
                if (hasHold && (thr <= 0 || el >= thr - 0.02)) { Send(2, Cat(0, target)); throw new TimeoutException("délai d'appui court dépassé"); }
                double w = (hasHold ? Math.Min(0.08, thr / 2) : 0.08) - el; if (w > 0) Thread.Sleep((int)(w * 1000));
                if (hasHold && (DateTime.UtcNow - start).TotalSeconds >= thr - 0.01) { Send(2, Cat(0, target)); throw new TimeoutException("délai d'appui court dépassé"); }
                Send(2, Cat(2, target));
            }
        }
        static byte[] Cat(byte e, byte[] t) { byte[] r = new byte[1 + t.Length]; r[0] = e; Array.Copy(t, 0, r, 1, t.Length); return r; }
    }

    // Ampli IC-PW2 simule : produit de vraies trames d'affichage et repond aux touches comme le vrai (accuses, suites), pour les essais sans materiel.
    public class Pw2Sim
    {
        public bool On = true, Oper, Prot, TunerOn, Tuning, AutoTx = true, ForceTx, Tx1k; public int Input = 1; public int[] Ant = { 1, 3 }; public double[] Freq = { 14.074, 7.100 };
        readonly Pw2Link link; int pend = -1; bool pendTouch; DateTime t0 = DateTime.UtcNow, tuneEnd = DateTime.MinValue; readonly object lk = new object(); int tick;
        public Pw2Sim(Pw2Link l) { link = l; }
        bool Tx { get { if (!On || !Oper || Tuning) return false; if (ForceTx) return true; return AutoTx && (tick / 25) % 3 == 1; } }
        public void Tick()
        {
            tick++; lock (lk) { if (Tuning && DateTime.UtcNow >= tuneEnd) { Tuning = false; TunerOn = true; } }
            byte[] b; lock (lk) b = Body(); link.OnFrame(1, b);
        }
        public byte[] Body()
        {
            byte[] b = new byte[132]; b[0] = (byte)(On ? 1 : 2); if (!On) return b;
            if (Oper) b[2] |= 1 << 4; if (Prot) b[2] |= 1 << 5; if (TunerOn || Tuning) b[2] |= 1 << 6; if (Tuning) b[2] |= 1 << 7;
            if (Input == 1) b[3] |= 1 << 1; else b[3] |= 1 << 2;
            for (int k = 0; k < 2; k++) { int a = Ant[k]; if (k == 0) { if (a <= 5) b[3] |= (byte)(1 << (2 + a)); else b[4] |= 1; } else b[4] |= (byte)(1 << a); }
            b[5] = 0; b[8] = 112;
            bool tx = Tx; b[30] = (byte)((tx ? 2 : 1) << 4); b[40] = (byte)((tx ? 2 : 1) << 4);
            Put(b, 33, Freq[0].ToString("0.000", System.Globalization.CultureInfo.InvariantCulture).PadLeft(6)); Put(b, 43, Freq[1].ToString("0.000", System.Globalization.CultureInfo.InvariantCulture).PadLeft(6));
            b[50] = (byte)((Tx1k ? 2 : 1) << 4);
            DateTime n = DateTime.Now; b[52] = 1; Put(b, 53, n.ToString("HHmmss"));
            b[66] = (byte)(1 | (28 << 3)); b[67] = 0; b[68] = (byte)(1 | (40 << 1));
            int d = 12; b[d + 2] = 2; b[d + 4] = 63;
            int w = (tick % 6) - 3;
            b[d + 5] = (byte)(tx ? (Tx1k ? 68 : 55) + w / 2 : 0); b[d + 7] = (byte)(tx ? 30 + w : 0); b[d + 9] = (byte)(tx ? 10 + (w > 1 ? 1 : 0) : 0); b[d + 11] = (byte)(tx ? (Tx1k ? 43 : 31) : 0); b[d + 13] = (byte)(Oper ? 25 : 0); b[d + 14] = (byte)(tx ? 12 : 8);
            return b;
        }
        static void Put(byte[] b, int pos, string s) { for (int i = 0; i < s.Length && i < 6; i++) b[pos + i] = (byte)s[i]; }

        // ce que l'application envoie a l'ampli
        public void Handle(int ch, byte[] body)
        {
            if (ch == 4 && body.Length >= 2) { bool on = body[1] == 1; link.OnFrame(4, new byte[] { 1, 0 }); ThreadPool.QueueUserWorkItem(delegate { Thread.Sleep(600); lock (lk) { On = on; if (!on) { Oper = false; Tuning = false; } } }); return; }
            if (ch != 2 || body.Length < 3) return;
            int ev = body[0], kind = body[1]; byte[] imm = { 1, 1, 0, 0, 0, 0, 0, 0 }, fol = { 1, 1, 1, 1, 1, 0, 1, 0xF4 }, lvl = { 1, 1, 1, 1, 0, 0, 0, 0 };
            lock (lk)
            {
                if (ev == 1 && kind == 0)
                {
                    int key = body[2];
                    if (key >= 10 && key <= 21) { if (key <= 15) Ant[0] = key - 9; else Ant[1] = key - 15; link.OnFrame(3, imm); }
                    else if (key == 2) { Oper = !Oper; link.OnFrame(3, imm); }
                    else if (key == 1 || key == 4 || key == 5) { pend = key; pendTouch = false; link.OnFrame(3, fol); }
                    else link.OnFrame(3, imm);
                }
                else if (ev == 1 && kind == 1) { pendTouch = true; pend = -2; link.OnFrame(3, lvl); }
                else if (ev == 2) { if (pend == 1) TunerOn = !TunerOn; else if (pend == 4) Input = 1; else if (pend == 5) Input = 2; else if (pend == -2) Tx1k = !Tx1k; pend = -1; }
                else if (ev == 3 && kind == 0 && body[2] == 1) { pend = -1; Tuning = true; TunerOn = true; tuneEnd = DateTime.UtcNow.AddSeconds(2.5); }
                else if (ev == 0) pend = -1;
            }
        }
    }
}
