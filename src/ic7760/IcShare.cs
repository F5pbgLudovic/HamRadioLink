using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Net;
using System.Net.Sockets;
using System.Threading;

namespace HamRadioLink.IC7760
{
    // Partage de la liaison CI-V de l'IC-7760 (bouton « Partage » du bandeau) : HamRadioLink garde la liaison complète avec le poste
    // et ouvre à côté un port COM virtuel (une extrémité d'une paire com0com) et / ou un serveur TCP.
    // Les trames CI-V venant du poste sont copiées vers le logiciel partagé ; les trames de ce logiciel partent telles quelles vers le poste.
    public class IcShareLink : ILink
    {
        readonly ILink inner; readonly HamRadioLink.ShareOpts o; SerialPort sp; TcpListener ls; volatile bool run;
        readonly List<NetworkStream> conns = new List<NetworkStream>(); readonly object lk = new object(), sendLk = new object();
        readonly FrameParser comParser = new FrameParser();
        public event Action<byte[]> Frame;
        public int Clients { get { lock (conns) return conns.Count; } }
        public int ExtFrames;
        public IcShareLink(ILink inner, HamRadioLink.ShareOpts o) { this.inner = inner; this.o = o; comParser.Frame += FromExt; }
        public bool InnerIsVirtual { get { return inner is VirtualLink; } }
        public ILink Inner { get { return inner; } }
        public int TcpActual { get { return ls != null ? ((IPEndPoint)ls.LocalEndpoint).Port : 0; } }
        public string Name { get { return inner.Name + " · partagé" + (o.Com.Length > 0 ? " " + o.Com : "") + (o.TcpPort != 0 ? " TCP " + TcpActual : ""); } }
        public bool IsOpen { get { return inner.IsOpen; } }

        public bool Open(out string err)
        {
            inner.Frame += OnInner;
            if (!inner.Open(out err)) { inner.Frame -= OnInner; return false; }
            try
            {
                run = true;
                if (o.Com.Length > 0)
                {
                    sp = new SerialPort(o.Com, o.Baud, Parity.None, 8, o.Stop == 2 ? StopBits.Two : StopBits.One); sp.Handshake = Handshake.None; sp.WriteTimeout = 500;
                    sp.DataReceived += OnCom; sp.Open(); sp.RtsEnable = true; sp.DtrEnable = true;
                    lock (HamRadioLink.ShareLink.Held) HamRadioLink.ShareLink.Held[o.Com] = "IC-7760";
                }
                if (o.TcpPort != 0)
                {
                    ls = new TcpListener(o.Net ? IPAddress.Any : IPAddress.Loopback, Math.Max(0, o.TcpPort)); HamRadioLink.NetUtil.StartNoInherit(ls);
                    lock (HamRadioLink.ShareLink.HeldTcp) HamRadioLink.ShareLink.HeldTcp.Add(TcpActual);
                    Thread t = new Thread(Accept); t.IsBackground = true; t.Start();
                }
                return true;
            }
            catch (Exception ex) { err = "partage : " + ex.Message; Close(); return false; }
        }
        public void Close()
        {
            run = false; inner.Frame -= OnInner; lock (outQ) { outQ.Clear(); outTh = null; Monitor.PulseAll(outQ); } try { inner.Close(); } catch { }
            try { if (sp != null) { sp.DataReceived -= OnCom; if (sp.IsOpen) sp.Close(); sp.Dispose(); } } catch { } sp = null;
            if (o.Com != null && o.Com.Length > 0) lock (HamRadioLink.ShareLink.Held) HamRadioLink.ShareLink.Held.Remove(o.Com);
            try { if (ls != null) { lock (HamRadioLink.ShareLink.HeldTcp) HamRadioLink.ShareLink.HeldTcp.Remove(TcpActual); ls.Stop(); } } catch { } ls = null;
            lock (conns) { foreach (NetworkStream n in conns) try { n.Close(); } catch { } conns.Clear(); }
        }
        public void Send(byte[] frame) { lock (sendLk) inner.Send(frame); }

        // trame du poste : à HamRadioLink (comme avant) puis copiée au logiciel partagé par un fil à part
        // (un logiciel partagé qui ne lit pas ne doit jamais ralentir la liaison avec le poste)
        readonly Queue<byte[]> outQ = new Queue<byte[]>(); Thread outTh;
        void OnInner(byte[] f)
        {
            Action<byte[]> h = Frame; if (h != null) h(f);
            if (!run) return;
            lock (outQ)
            {
                if (outQ.Count < 4000) outQ.Enqueue(f);
                if (outTh == null) { outTh = new Thread(OutLoop); outTh.IsBackground = true; outTh.Name = "IcShareOut"; outTh.Start(); }
                Monitor.Pulse(outQ);
            }
        }
        void OutLoop()
        {
            while (run)
            {
                byte[] f;
                lock (outQ) { while (outQ.Count == 0 && run) Monitor.Wait(outQ, 500); f = outQ.Count > 0 ? outQ.Dequeue() : null; }
                if (f == null) continue;
                try { SerialPort p = sp; if (p != null && p.IsOpen) p.Write(f, 0, f.Length); } catch (TimeoutException) { } catch { }
                lock (conns) { for (int i = conns.Count - 1; i >= 0; i--) { try { conns[i].Write(f, 0, f.Length); } catch { try { conns[i].Close(); } catch { } conns.RemoveAt(i); } } }
            }
        }
        public Action<bool> Keyed;      // le logiciel partagé vient de passer le poste en émission ou en réception
        void FromExt(byte[] f) { if (f.Length == 8 && f[4] == 0x1C && f[5] == 0 && Keyed != null) Keyed(f[6] == 1); if (++ExtFrames <= 20) HamRadioLink.CatLog.Event("ic7760", "partage : trame reçue du logiciel partagé : " + Civ.Hex(f, f.Length)); Send(f); }
        void OnCom(object s, SerialDataReceivedEventArgs e)
        {
            try { SerialPort p = sp; if (p == null) return; int n = p.BytesToRead; if (n <= 0) return; byte[] b = new byte[n]; n = p.Read(b, 0, n); lock (lk) comParser.Feed(b, n); } catch { }
        }
        void Accept()
        {
            while (run)
            {
                TcpClient c; TcpListener l = ls; if (l == null) break; try { c = l.AcceptTcpClient(); } catch { if (!run) break; Thread.Sleep(200); continue; }
                NetworkStream ns; try { HamRadioLink.NetUtil.Client(c, 300); ns = c.GetStream(); } catch { try { c.Close(); } catch { } continue; }
                lock (conns) conns.Add(ns);
                Thread t = new Thread(delegate()
                {
                    FrameParser p = new FrameParser(); p.Frame += FromExt; byte[] rb = new byte[1024];
                    try { while (run) { int n = ns.Read(rb, 0, rb.Length); if (n <= 0) break; p.Feed(rb, n); } } catch { }
                    lock (conns) conns.Remove(ns); try { c.Close(); } catch { }
                });
                t.IsBackground = true; t.Start();
            }
        }
    }
}
