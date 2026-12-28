using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Essai automatique de la télécommande : un faux téléphone parle le vrai protocole, en boucle locale, devant la face d'un FT-2000 simulé. Aucun son, aucune découverte sur le réseau.
    public static class RemoteTest
    {
        class Host : Form { protected override bool ShowWithoutActivation { get { return true; } } }
        class Phone
        {
            readonly TcpClient t = new TcpClient(); readonly NetworkStream s; readonly List<KeyValuePair<char, byte[]>> got = new List<KeyValuePair<char, byte[]>>(); public volatile bool Closed;
            public Phone(int port) { t.Connect(IPAddress.Loopback, port); t.NoDelay = true; s = t.GetStream(); Thread r = new Thread(Read); r.IsBackground = true; r.Start(); }
            void Read()
            {
                try { byte[] h = new byte[5]; while (true) { Full(h, 5); byte[] d = new byte[(h[1] << 24) | (h[2] << 16) | (h[3] << 8) | h[4]]; Full(d, d.Length); lock (got) got.Add(new KeyValuePair<char, byte[]>((char)h[0], d)); } } catch { }
                Closed = true;
            }
            void Full(byte[] b, int n) { int o = 0; while (o < n) { int k = s.Read(b, o, n - o); if (k <= 0) throw new IOException(); o += k; } }
            public void Send(char type, params byte[] d) { byte[] m = new byte[5 + d.Length]; m[0] = (byte)type; m[1] = (byte)(d.Length >> 24); m[2] = (byte)(d.Length >> 16); m[3] = (byte)(d.Length >> 8); m[4] = (byte)d.Length; d.CopyTo(m, 5); try { s.Write(m, 0, m.Length); } catch { } }
            public byte[] Last(char type) { lock (got) { for (int i = got.Count - 1; i >= 0; i--) if (got[i].Key == type) return got[i].Value; return null; } }
            public string Text(char type) { byte[] d = Last(type); return d == null ? "" : Encoding.UTF8.GetString(d); }
            public int Count(char type) { int n = 0; lock (got) foreach (KeyValuePair<char, byte[]> k in got) if (k.Key == type) n++; return n; }
            public void Hello(string pw) { byte[] m; using (HMACSHA256 h = new HMACSHA256(Encoding.UTF8.GetBytes(pw))) m = h.ComputeHash(Last('C')); byte[] n = Encoding.UTF8.GetBytes("Faux téléphone"), d = new byte[m.Length + n.Length]; m.CopyTo(d, 0); n.CopyTo(d, m.Length); Send('H', d); }
            public void Touch(int act, PointF p) { byte[] d = new byte[11]; d[0] = (byte)act; BitConverter.GetBytes(p.X).CopyTo(d, 1); BitConverter.GetBytes(p.Y).CopyTo(d, 5); Send('T', d); }
            public void Vanish() { try { t.Client.LingerState = new LingerOption(true, 0); t.Close(); } catch { } }      // comme un téléphone qui perd le Wi-Fi
        }

        const string Pw = "essai-123456";
        static Phone on;      // téléphone qui tient le PTT : l'appui est renouvelé trois fois par seconde, comme dans l'application
        static void Pump(int ms) { int t0 = Environment.TickCount, k = -1; do { if (on != null && (Environment.TickCount - t0) / 300 != k) { k = (Environment.TickCount - t0) / 300; on.Send('P', 1); } Application.DoEvents(); Thread.Sleep(10); } while (unchecked(Environment.TickCount - t0) < ms); }
        static bool Until(Func<bool> f, int ms) { int t0 = Environment.TickCount; while (unchecked(Environment.TickCount - t0) < ms) { if (f()) return true; Pump(30); } return f(); }

        public static void Run(Action<bool, string> check, Action<string> info)
        {
            bool gate = Rig.NoGate; int auth = RemoteSrv.AuthMs; Rig.NoGate = false; RemoteSrv.Local = true; RemoteSrv.AuthMs = 1500; Host f = null; RemoteSrv srv = null; Rig rig = new Rig();
            try
            {
                RadioDef d = Radios.ByKey("ft2000"); d.LoadUser(); VirtualLink link = new VirtualLink(d); string err; check(rig.Connect(d, link, out err), "télécommande : poste simulé (" + err + ")"); VoiceNavTest.Face face = new VoiceNavTest.Face(rig);
                f = new Host(); f.FormBorderStyle = FormBorderStyle.None; f.ShowInTaskbar = false; f.StartPosition = FormStartPosition.Manual; f.Location = new Point(SystemInformation.VirtualScreen.Right + 100, 0); f.ClientSize = face.Stage.Size; f.Controls.Add(face.Stage); Stack(face); f.Show(); Until(delegate { return rig.Connected && !rig.Loading; }, 16000);
                srv = new RemoteSrv(f, 0, Pw); srv.GetPane = delegate { return face.Stage; }; srv.GetRig = delegate { return rig; }; srv.GetKey = delegate { return "ft2000"; }; Func<bool> air = delegate { return link.Sim.S["tx"] == "1"; };
                Func<string, PointF> at = delegate(string id) { HW w = face.W.Find(delegate(HW x) { return x.Def.Id == id && x.Visible; }); Rectangle c = srv.FaceCrop(face.Stage); return new PointF((w.Left + w.Width / 2f - c.X) / c.Width, (w.Top + w.Height / 2f - c.Y) / c.Height); };

                // identification : mauvais mot de passe refusé ; trois connexions muettes ne prennent la place de personne et sont fermées
                Phone bad = new Phone(srv.Port); Until(delegate { return bad.Last('C') != null; }, 3000); bad.Hello("autre-mot"); check(Until(delegate { return bad.Closed; }, 4000) && bad.Text('X').Length > 0 && bad.Last('O') == null && srv.Clients == 0, "télécommande : mauvais mot de passe refusé, « " + bad.Text('X') + " »");
                List<Phone> mute = new List<Phone>(); for (int i = 0; i < 3; i++) mute.Add(new Phone(srv.Port)); Pump(200); Phone p = Enter(srv, check, "télécommande : téléphone connecté alors que trois connexions restent muettes");
                check(p.Text('I').Contains("key=ft2000") && p.Text('I').Contains("connected=1") && p.Text('I').Contains("ptt=1"), "télécommande : état du poste reçu"); check(Until(delegate { return p.Last('F') != null; }, 12000) && p.Last('F').Length > 5000 && p.Last('F')[0] == 0xFF && p.Last('F')[1] == 0xD8, "télécommande : image de la face reçue");
                { int sum = 0, max = 0, paint = 0; for (int i = 0; i < 20; i++) { Pump(150); sum += srv.DrawMs; paint += srv.PaintMs; max = Math.Max(max, srv.DrawMs); } info("  (info) télécommande : image de la face (" + face.Stage.Width + " x " + face.Stage.Height + ", " + face.W.Count + " éléments) dessinée en " + sum / 20 + " ms (dont dessin " + paint / 20 + "), " + max + " au plus ; " + p.Count('F') + " images reçues"); }
                check(Until(delegate { return mute.TrueForAll(delegate(Phone x) { return x.Closed; }); }, 5000), "télécommande : connexions muettes fermées"); Pump(1800); check(!p.Closed, "télécommande : un téléphone identifié reste connecté sans rien envoyer");

                // clavier du téléphone : fréquence demandée, réglée, limites
                p.Send('Y', 1); Pump(100); p.Touch(0, at("fa")); p.Touch(2, at("fa")); check(Until(delegate { return p.Text('K').StartsWith("fa\n"); }, 2000), "télécommande : appui sur la fréquence, clavier demandé (« " + p.Text('K').Replace("\n", " ") + " »)");
                p.Send('Z', Encoding.UTF8.GetBytes("fa\n14250000")); check(Until(delegate { return rig.GetL("fa") == 14250000 && link.Sim.S["fa"].TrimStart('0') == "14250000"; }, 3000), "télécommande : fréquence tapée sur le téléphone (" + rig.GetL("fa") + ")"); int e0 = p.Count('E'); p.Send('Z', Encoding.UTF8.GetBytes("fa\n900000000")); check(Until(delegate { return p.Count('E') > e0; }, 2000) && rig.GetL("fa") == 14250000, "télécommande : fréquence hors limites refusée");
                p.Touch(0, at("poff")); p.Touch(2, at("poff")); Pump(400); check(rig.Connected && link.Sim.S.ContainsKey("tx"), "télécommande : la touche d'extinction est sans effet depuis un téléphone");

                // PTT tenu, puis lâché ; appui qui n'est plus renouvelé ; téléphone qui disparaît
                on = p; check(Until(air, 2000) && RemoteSrv.Keyed, "télécommande : PTT tenu, le poste émet"); Pump(1500); check(air(), "télécommande : l'émission dure tant que l'appui est renouvelé"); on = null; p.Send('P', 0); check(Until(delegate { return !air(); }, 1500) && !RemoteSrv.Keyed, "télécommande : PTT lâché, réception");
                on = p; Until(air, 2000); Pump(400); on = null; int t = Environment.TickCount; bool off = Until(delegate { return !air(); }, 4000); check(off, "télécommande : appui plus renouvelé, réception"); info("  (info) télécommande : coupé " + unchecked(Environment.TickCount - t) + " ms après le dernier appui reçu");
                on = p; Until(air, 2000); Pump(400); on = null; t = Environment.TickCount; p.Vanish(); off = Until(delegate { return !air(); }, 4000); check(off && !RemoteSrv.Keyed, "télécommande : téléphone disparu PTT tenu, réception"); info("  (info) télécommande : coupé " + unchecked(Environment.TickCount - t) + " ms après la disparition du téléphone");

                // émission coupée sur le PC pendant l'appui : elle ne repart pas toute seule, seulement à l'appui suivant
                p = Enter(srv, check, "télécommande : téléphone revenu"); on = p; Until(air, 2000); rig.StopTx("Échap"); check(Until(delegate { return !air(); }, 10000), "télécommande : coupée sur le PC, le poste émet encore"); int again = 0; t = Environment.TickCount; while (unchecked(Environment.TickCount - t) < 6500) { Pump(50); if (air()) again++; }
                check(again == 0, "télécommande : coupée sur le PC, l'émission est repartie toute seule (" + again + ")"); check(!RemoteSrv.Keyed, "télécommande : le PTT n'est plus tenu"); on = null; Pump(1800); on = p; check(Until(air, 2500), "télécommande : l'appui suivant fait émettre"); on = null; p.Send('P', 0); Until(delegate { return !air(); }, 2000);

                // touche PTT de la face touchée par le téléphone, puis téléphone disparu
                p.Touch(0, at("ptt")); p.Touch(2, at("ptt")); check(Until(air, 2500), "télécommande : touche PTT de la face"); Pump(1200); check(air(), "télécommande : la touche PTT de la face reste enclenchée"); p.Vanish(); check(Until(delegate { return !air(); }, 3000), "télécommande : téléphone disparu, l'émission lancée sur la face est coupée"); check(AlertLog.All().Exists(delegate(AlertLog.Item i) { return i.Text.IndexOf("téléphone", StringComparison.Ordinal) >= 0; }), "télécommande : la coupure est dite dans les alertes");

                // flèche de la molette tenue par le téléphone, qui disparaît : la fréquence s'arrête
                p = Enter(srv, check, "télécommande : téléphone revenu une seconde fois"); HDial dial = (HDial)face.W.Find(delegate(HW x) { return x is HDial && x.Visible; }); PointF arrow = PointF.Empty; Rectangle fc = srv.FaceCrop(face.Stage); if (dial != null) for (int y = 2; y < dial.Height && arrow.IsEmpty; y += 3) for (int x = dial.Width / 2; x < dial.Width; x += 3) if (dial.OnArrow(new Point(x, y)) && face.Stage.GetChildAtPoint(new Point(dial.Left + x, dial.Top + y), GetChildAtPointSkip.Invisible) == dial) { arrow = new PointF((dial.Left + x + 0.5f - fc.X) / fc.Width, (dial.Top + y + 0.5f - fc.Y) / fc.Height); break; }
                if (arrow.IsEmpty) check(false, "télécommande : flèche de la molette introuvable");
                else { long f0 = rig.GetL("fa"); p.Touch(5, arrow); Pump(2500); long f1 = rig.GetL("fa"); check(f1 != f0, "télécommande : flèche tenue, la fréquence défile"); p.Vanish(); Pump(900); long f2 = rig.GetL("fa"); Pump(1500); check(rig.GetL("fa") == f2, "télécommande : téléphone disparu, la fréquence défile encore (" + f2 + " puis " + rig.GetL("fa") + ")"); info("  (info) télécommande, flèche tenue : " + f0 + " -> " + f1 + ", arrêtée à " + f2); }
                check(Until(delegate { return srv.Clients == 0; }, 3000), "télécommande : plus aucun téléphone compté"); check(!air(), "télécommande : fin en réception");
            }
            finally { on = null; if (srv != null) srv.Dispose(); rig.Disconnect(); if (f != null) f.Dispose(); RemoteSrv.Local = false; RemoteSrv.AuthMs = auth; Rig.NoGate = gate; }
        }
        // empilement de la fenêtre principale : les cadres au fond
        static void Stack(VoiceNavTest.Face face) { foreach (HW w in face.W) if (w.Def.K == Kind.Frame) w.SendToBack(); foreach (HW w in face.W) if (w.Def.Id == "ft8") w.BringToFront(); }

        // Image envoyée au téléphone (HRL_ONLY=telimg, HRL_PART ou HRL_RADIO) : dessinée d'un bloc, elle doit être la même que les éléments dessinés un par un. Un point qui change tout seul entre deux dessins (horloge, clignotement) n'est pas compté.
        public static void Images(Action<bool, string> check, Action<string> info, List<RadioDef> all)
        {
            bool gate = Rig.NoGate; Rig.NoGate = false; long tOld = 0, tNew = 0; int n = 0;
            try
            {
                foreach (RadioDef d in all)
                {
                    string key = d.Key, err; d.LoadUser(); Rig rig = new Rig(); Host f = new Host();
                    try
                    {
                        if (!rig.Connect(d, new VirtualLink(d), out err)) { check(false, key + " : image du téléphone, " + err); continue; }
                        VoiceNavTest.Face face = new VoiceNavTest.Face(rig); f.FormBorderStyle = FormBorderStyle.None; f.ShowInTaskbar = false; f.StartPosition = FormStartPosition.Manual; f.Location = new Point(SystemInformation.VirtualScreen.Right + 100, 0); f.ClientSize = face.Stage.Size; f.Controls.Add(face.Stage); Stack(face); f.Show();
                        Until(delegate { return rig.Connected && !rig.Loading; }, 1200); Pump(100); Size z = face.Stage.Size;
                        using (Bitmap a = new Bitmap(z.Width, z.Height, System.Drawing.Imaging.PixelFormat.Format24bppRgb)) using (Bitmap b = new Bitmap(z.Width, z.Height, System.Drawing.Imaging.PixelFormat.Format32bppRgb)) using (Bitmap c = new Bitmap(z.Width, z.Height, a.PixelFormat))
                        {
                            System.Diagnostics.Stopwatch w = System.Diagnostics.Stopwatch.StartNew(); OneByOne(face.Stage, a); tOld += w.ElapsedMilliseconds; w.Restart(); RemoteSrv.PaintFace(face.Stage, b); tNew += w.ElapsedMilliseconds; OneByOne(face.Stage, c); n++;
                            Rectangle r; int diff = Differ(a, b, c, out r); HW at = diff == 0 ? null : face.W.Find(delegate(HW x) { return x.Visible && x.Def.K != Kind.Frame && x.Bounds.IntersectsWith(r); }); check(diff == 0, key + " : image du téléphone, " + diff + " points différents, zone " + r + (at == null ? "" : ", vers « " + at.Def.Id + " »"));
                            string dir = Environment.GetEnvironmentVariable("HRL_PHOTO"); if (dir != null && diff > 0) { a.Save(Path.Combine(dir, key + "-a.png")); b.Save(Path.Combine(dir, key + "-b.png")); }
                        }
                    }
                    finally { rig.Disconnect(); f.Dispose(); }
                }
            }
            finally { Rig.NoGate = gate; }
            if (n > 0) info("  (info) image du téléphone, " + n + " faces : " + tNew / n + " ms par image, " + tOld / n + " ms élément par élément");
        }
        static void OneByOne(Control pane, Bitmap bmp)
        {
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(T.Bg);
                for (int i = pane.Controls.Count - 1; i >= 0; i--) { Control c = pane.Controls[i]; if (!c.Visible || c.Width < 1 || c.Height < 1) continue; using (Bitmap t = new Bitmap(c.Width, c.Height, bmp.PixelFormat)) { c.DrawToBitmap(t, new Rectangle(0, 0, c.Width, c.Height)); g.DrawImage(t, c.Left, c.Top); } }
            }
        }
        static bool Gap(byte[] a, byte[] b, int o) { return Math.Abs(a[o] - b[o]) > 48 || Math.Abs(a[o + 1] - b[o + 1]) > 48 || Math.Abs(a[o + 2] - b[o + 2]) > 48; }
        // points où b se distingue à l'œil à la fois de a et de c (un dégradé est arrondi autrement selon son origine : un ou deux niveaux, invisible)
        static int Differ(Bitmap a, Bitmap b, Bitmap c, out Rectangle zone)
        {
            int n = 0, x0 = int.MaxValue, y0 = int.MaxValue, x1 = -1, y1 = -1; byte[] pa = Raw(a), pb = Raw(b), pc = Raw(c); int stride = pa.Length / a.Height;
            for (int y = 0; y < a.Height; y++) for (int x = 0; x < a.Width; x++) { int o = y * stride + x * 3; if (Gap(pa, pb, o) && Gap(pc, pb, o)) { n++; x0 = Math.Min(x0, x); y0 = Math.Min(y0, y); x1 = Math.Max(x1, x); y1 = Math.Max(y1, y); } }
            zone = n == 0 ? Rectangle.Empty : Rectangle.FromLTRB(x0, y0, x1 + 1, y1 + 1); return n;
        }
        static byte[] Raw(Bitmap b) { System.Drawing.Imaging.BitmapData d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), System.Drawing.Imaging.ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format24bppRgb); try { byte[] r = new byte[d.Stride * b.Height]; System.Runtime.InteropServices.Marshal.Copy(d.Scan0, r, 0, r.Length); return r; } finally { b.UnlockBits(d); } }

        static Phone Enter(RemoteSrv srv, Action<bool, string> check, string what)
        {
            Phone p = new Phone(srv.Port); Until(delegate { return p.Last('C') != null; }, 3000); p.Hello(Pw); check(Until(delegate { return p.Last('O') != null && p.Last('I') != null; }, 4000), what); return p;
        }
    }
}
