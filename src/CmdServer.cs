using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Serveur de commande IP (port 7809 par défaut) : les logiciels qui savent piloter un poste par un serveur IP (WSJT-X, JTDX, JS8Call,
    // SDRLink…) se branchent sur HamRadioLink. Deux formes de messages sont acceptées, reconnues à chaque message :
    //   • v5 / v6 : en-tête de 16 octets (taille, 0x1234ABCD, 0xABCD1234, somme) + texte UTF-16 terminé par un zéro ;
    //   • v4 : texte simple terminé par un retour chariot.
    // Les commandes (« get frequency », « set dropdown Mode USB 3 »…) sont traduites vers le poste actuellement choisi dans HamRadioLink,
    // quel que soit son modèle : fréquence A / B, mode, émission, split, volume. Un organe verrouillé (clic droit) refuse les ordres à distance.
    public class CmdServer : IDisposable
    {
        const uint Magic1 = 0x1234ABCD, Magic2 = 0xABCD1234;
        readonly Func<Rig> getRig; Rig rig { get { return getRig(); } } readonly TcpListener ls; volatile bool run = true; readonly List<TcpClient> cl = new List<TcpClient>();
        public Func<IC7760.Rig> IcRig;      // IC-7760 : sa liaison CI-V est tenue par sa propre fenêtre ; non nul = les commandes lui sont traduites
        public readonly int Port; public int Clients, Commands; public readonly List<string> Bad = new List<string>();

        public CmdServer(Rig rig, int port, bool net) : this(delegate { return rig; }, port, net) { }
        public CmdServer(Func<Rig> getRig) { this.getRig = getRig; }      // sans écoute IP : sert de traducteur de commandes (serveur DDE)
        public string Exec(string cmd) { return Handle0(cmd); }
        public CmdServer(Func<Rig> getRig, int port, bool net)
        {
            this.getRig = getRig; ls = new TcpListener(net ? IPAddress.Any : IPAddress.Loopback, Math.Max(0, port)); NetUtil.StartNoInherit(ls); Port = ((IPEndPoint)ls.LocalEndpoint).Port;
            Thread t = new Thread(Accept); t.IsBackground = true; t.Priority = ThreadPriority.AboveNormal; t.Start(); watch = new System.Threading.Timer(Check, null, 500, 500);
        }
        public void Dispose()
        {
            run = false; try { if (ls != null) ls.Stop(); } catch { } try { if (watch != null) watch.Dispose(); } catch { }
            Keyed k; lock (kl) { k = keyed; keyed = null; } if (k != null) { bool on = false; try { on = k.Tx(); } catch { } if (on) Cut(k, "le serveur de commande a été arrêté"); }
            lock (cl) { foreach (TcpClient c in cl) try { c.Close(); } catch { } cl.Clear(); }
        }

        // ---- émission lancée par un logiciel relié au serveur : s'il disparaît (fermé, planté, réseau coupé) ou se fige pendant l'émission, le poste repasse en réception
        class Keyed { public Func<bool> Tx; public Action Off; public string Radio, Ip; public TcpClient C; public int At, Last, LostAt; public bool Lost; }
        Keyed keyed; readonly object kl = new object(); readonly System.Threading.Timer watch;
        public static int LostMs = 5000, SilentMs = 180000;      // déconnecté : 5 s (un logiciel qui ouvre une connexion par ordre a le temps de revenir) ; relié mais muet : 3 min (un logiciel de trafic interroge le poste sans arrêt, même pendant une très longue émission)
        static readonly Regex txOrder = new Regex(@"^(?:\[\d+\]\s*)?set\s+button-select\s+\{?(?:TX|MOX|PTT)\}?\s+([01])$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        static bool IsTxOff(string cmd) { Match m = txOrder.Match(cmd); return m.Success && m.Groups[1].Value == "0"; }
        // après chaque ordre d'un client ; born = instant de sa connexion
        void Follow(TcpClient c, string ip, int born, string msg, string reply)
        {
            int now = Environment.TickCount; Match m = txOrder.Match(msg); Keyed old = null;
            lock (kl)
            {
                if (keyed != null && keyed.Lost && keyed.Ip == ip && unchecked(born - keyed.LostAt) >= 0) { keyed.C = c; keyed.Lost = false; }      // le logiciel est revenu : même adresse, connexion plus récente que la coupure
                if (keyed != null && keyed.C == c) keyed.Last = now;
                if (!m.Success || reply != "OK") return;
                if (m.Groups[1].Value == "0") { old = keyed; keyed = null; }
                else
                {
                    IC7760.Rig ir = IcRig != null ? IcRig() : null; Rig r = ir == null ? rig : null; Keyed k = new Keyed(); k.C = c; k.Ip = ip; k.At = k.Last = now;
                    if (ir != null) { k.Radio = "IC-7760"; k.Tx = delegate { return ir.Link != null && ir.Ptt; }; k.Off = delegate { ir.SetPtt(false); }; }
                    else { if (r == null || r.Def == null) return; k.Radio = r.Def.Name; k.Tx = delegate { return r.Link != null && r.Tx; }; k.Off = delegate { r.StopTx(null); }; }
                    keyed = k;
                }
            }
            if (old != null && old.Tx()) old.Off();      // le poste du serveur a changé pendant l'émission : l'arrêt va aussi à celui qui émettait
        }
        void Gone(TcpClient c) { lock (kl) if (keyed != null && keyed.C == c) { keyed.Lost = true; keyed.LostAt = Environment.TickCount; } }
        void Check(object o)
        {
            try
            {
                Keyed k; string why; int now = Environment.TickCount;
                lock (kl)
                {
                    k = keyed; if (k == null) return;
                    if (!k.Tx()) { if (unchecked(now - k.At) > 3000) keyed = null; return; }      // émission terminée autrement (touche, poste, autre logiciel)
                    if (k.Lost && unchecked(now - k.LostAt) >= LostMs) why = "le logiciel qui l'avait lancée s'est déconnecté";
                    else if (!k.Lost && unchecked(now - k.Last) >= SilentMs) why = "le logiciel qui l'avait lancée ne dit plus rien depuis " + SilentMs / 1000 + " s";
                    else return; keyed = null;
                }
                Cut(k, why);
            }
            catch { }
        }
        void Cut(Keyed k, string why) { try { k.Off(); } catch { } string m = "Émission coupée : " + why + "."; CatLog.Event("serveur " + Port, m); try { AlertLog.Add(k.Radio, m); } catch { } }

        void Accept()
        {
            while (run)
            {
                TcpClient c; try { c = ls.AcceptTcpClient(); } catch { if (!run) break; Thread.Sleep(200); continue; }
                try { NetUtil.Client(c, 2000); } catch { try { c.Close(); } catch { } continue; }
                lock (cl) cl.Add(c); Thread t = new Thread(delegate() { Serve(c); }); t.IsBackground = true; t.Priority = ThreadPriority.AboveNormal; t.Start();
            }
        }
        void BadAdd(string s) { lock (Bad) if (Bad.Count < 200) Bad.Add(s); }

        // Un logiciel s'est relié, mais il n'est pas réglé sur « Ham Radio Deluxe » : le journal et les alertes disent quoi choisir (une alerte toutes les 10 minutes au plus).
        static readonly Regex other = new Regex(@"^[+;|,]?(\\\w+|[A-Za-z_](\s|$))", RegexOptions.CultureInvariant);      // ordres d'une lettre, ou précédés d'une barre oblique : un autre langage de commande de postes
        int warnedAt; bool warned;
        void Stranger(string ip, bool tci, string msg)
        {
            CatLog.Event("serveur " + Port, tci ? "connexion refusée : ce logiciel est réglé sur TCI" : "langage inconnu (« " + msg + " ») : ce logiciel n'est pas réglé sur « Ham Radio Deluxe »");
            lock (kl) { if (warned && unchecked(Environment.TickCount - warnedAt) < 600000) return; warned = true; warnedAt = Environment.TickCount; }
            string to = "choisissez le poste « Ham Radio Deluxe », adresse " + (ip.StartsWith("127.") || ip == "?" ? "127.0.0.1" : "de cet ordinateur suivie de ") + ":" + Port;
            AlertLog.Add("Serveur", tci ? "Un logiciel réglé sur TCI s'est relié au port " + Port + ", qui est celui du serveur de commande. Dans ce logiciel, " + to + (Cfg.GetBool("tci.on", false) ? " ; ou gardez TCI avec le port " + Cfg.GetInt("tci.port", 41002) : "") + "."
                : "Un logiciel relié au port " + Port + " n'est pas réglé sur « Ham Radio Deluxe » : il ne peut pas commander le poste. Dans ce logiciel, " + to + ".");
        }

        void Serve(TcpClient c)
        {
            Interlocked.Increment(ref Clients); int nCmd = 0, born = Environment.TickCount; string who = "?"; try { who = c.Client.RemoteEndPoint.ToString(); } catch { } CatLog.Event("serveur " + Port, "client connecté " + who);
            string ip = who.LastIndexOf(':') > 0 ? who.Substring(0, who.LastIndexOf(':')) : who; bool web = false, odd = false;
            try
            {
                NetworkStream ns = c.GetStream(); byte[] rb = new byte[4096]; List<byte> buf = new List<byte>();
                while (run && !web)
                {
                    int n = ns.Read(rb, 0, rb.Length); if (n <= 0) break; for (int i = 0; i < n; i++) buf.Add(rb[i]);
                    while (true)
                    {
                        string msg = null; bool v5 = false;
                        if (buf.Count >= 16 && BitConverter.ToUInt32(buf.ToArray(), 4) == Magic1)
                        {
                            uint size = BitConverter.ToUInt32(buf.ToArray(), 0); if (size < 16 || size > 1 << 20) { buf.Clear(); break; }
                            if (buf.Count < size) break;
                            msg = Encoding.Unicode.GetString(buf.GetRange(16, (int)size - 16).ToArray()).TrimEnd('\0'); buf.RemoveRange(0, (int)size); v5 = true;
                        }
                        else
                        {
                            int e = buf.FindIndex(delegate(byte b) { return b == 13 || b == 10; }); if (e < 0) { if (buf.Count > 4000) buf.Clear(); break; }
                            msg = Encoding.UTF8.GetString(buf.GetRange(0, e).ToArray()); buf.RemoveRange(0, e + 1); if (msg.Trim().Length == 0) continue;
                        }
                        if (nCmd == 0 && !v5 && NetUtil.LooksHttp(msg))
                        {
                            web = true; if (Encoding.UTF8.GetString(buf.ToArray()).IndexOf("websocket", StringComparison.OrdinalIgnoreCase) >= 0) Stranger(ip, true, msg); else CatLog.Event("serveur " + Port, "connexion refusée : c'est un navigateur, pas un logiciel de radio"); break;
                        }
                        if (!v5 && other.IsMatch(msg)) { nCmd++; if (!odd) { odd = true; Stranger(ip, false, msg.Trim()); } byte[] no = Encoding.ASCII.GetBytes("RPRT -11\n"); ns.Write(no, 0, no.Length); continue; }      // « non disponible » dans ce langage : il n'attend pas 20 s à chaque ordre
                        nCmd++; string reply; try { reply = Handle(msg.Trim()); } catch (Exception ex) { reply = "ERROR"; BadAdd(msg + " : " + ex.Message); }
                        Follow(c, ip, born, msg.Trim(), reply);
                        byte[] outb;
                        if (v5)
                        {
                            byte[] pl = Encoding.Unicode.GetBytes(reply + "\0"); outb = new byte[16 + pl.Length];
                            BitConverter.GetBytes((uint)outb.Length).CopyTo(outb, 0); BitConverter.GetBytes(Magic1).CopyTo(outb, 4); BitConverter.GetBytes(Magic2).CopyTo(outb, 8); Array.Copy(pl, 0, outb, 16, pl.Length);
                        }
                        else outb = Encoding.UTF8.GetBytes(reply + "\r");
                        ns.Write(outb, 0, outb.Length);
                    }
                }
            }
            catch { }
            finally { Gone(c); CatLog.Event("serveur " + Port, "client déconnecté " + who + " (" + nCmd + " commande(s))"); Interlocked.Decrement(ref Clients); lock (cl) cl.Remove(c); try { c.Close(); } catch { } }
        }

        // ------------------------------------------------------------ traduction des commandes vers le poste choisi
        // Noms des modes : ceux que les logiciels de trafic connaissent. Un seul nom inconnu d'eux leur fait couper la liaison (un poste passé en USB-D, par exemple).
        static readonly Dictionary<string, string> alias = Names("CW-U=CW-USB;CW-L=CW-LSB;RTTY-L=RTTY-LSB;RTTY-U=RTTY-USB;LSB-D=DATA-L;USB-D=DATA-U;FM-D=PKT-FM;LSB-D1=DATA-L;USB-D1=DATA-U;FM-D1=PKT-FM;DATA-FM=PKT-FM;PKT FM=PKT-FM;PKT-LSB=PKT-L;NFM=FM");
        // variantes d'un mode : gardées telles quelles dans la liste, lues sous le nom du mode
        static readonly Dictionary<string, string> alike = Names("LSB-D2=DATA-L;USB-D2=DATA-U;FM-D2=PKT-FM;LSB-D3=DATA-L;USB-D3=DATA-U;FM-D3=PKT-FM;DATA-FM-N=PKT-FM;AM-D=AM;AM-D1=AM;AM-D2=AM;AM-D3=AM;AM-N=AM;CWN=CW;CW-N=CW;CWR-N=CW-R");
        static readonly Regex width = new Regex(@"^(LSB|USB|CW|AM|FM) ", RegexOptions.CultureInvariant);      // « CW ÉTROIT », « USB 2.0 kHz »
        static Dictionary<string, string> Names(string s) { Dictionary<string, string> d = new Dictionary<string, string>(); foreach (string p in s.Split(';')) { int i = p.IndexOf('='); d[p.Substring(0, i)] = p.Substring(i + 1); } return d; }
        // nom d'un mode dans la liste donnée aux logiciels ; Told : nom du mode en service
        public static string Show(string label) { string s; label = Bare(label); return alias.TryGetValue(label, out s) ? s : label.Replace(',', ' ').Replace(':', ' ').Trim(); }
        static string Bare(string label) { return label.StartsWith("B ") ? label.Substring(2) : label; }      // « B USB » : VFO B du K3
        public static string Told(string label) { string s; label = Bare(label); if (alike.TryGetValue(label, out s)) return s; Match m = width.Match(label); return m.Success ? m.Groups[1].Value : Show(label); }
        public static string ModelName(RadioDef d)
        {
            string n = d.Name; foreach (string b in new string[] { "Yaesu ", "Icom ", "Kenwood ", "Elecraft ", "Xiegu " }) if (n.StartsWith(b)) { n = n.Substring(b.Length); break; }
            return n.Replace(',', ' ').Replace(':', ' ').Trim();
        }
        RadioDef D { get { return rig.Def; } }
        Ctl Mode { get { Ctl c = D.Find("md0"); return c != null && c.K == Kind.Choice && c.ItemList.Length > 0 ? c : null; } }
        Ctl Mode2 { get { Ctl c = D.Find("md1"); return c != null && c.K == Kind.Choice && c.ItemList.Length > 0 ? c : null; } }     // mode du VFO B / sous-récepteur (postes qui l'ont)
        Ctl Af { get { Ctl c = D.Find("af"); return c != null && c.K == Kind.Knob ? c : null; } }
        Ctl Ptt { get { return D.Find("ptt"); } }
        Ctl Ft8 { get { Ctl c = D.Find("ft8") ?? D.Find("ft8w"); return c != null && c.K == Kind.Toggle && !c.Hidden ? c : null; } }      // touche FT8/FT4 (locale) : activable par commande IP
        static bool IsFt8Name(string b) { return b == "FT8" || b == "FT4" || b == "FT8/FT4" || b == "FT8/FT4..."; }
        Ctl Moni { get { Ctl c = D.Find("moni"); return c != null && c.K == Kind.Toggle ? c : null; } }   // touche MONI (monitoring) : demandée par SDRLink pour la couper pendant l'écoute du poste sur le PC
        Ctl Split { get { Ctl c = D.Find("split"); return c != null && c.K == Kind.Toggle ? c : null; } }
        // ---- commandes étendues (option « srv.ext », désactivée par défaut) : toutes les touches et curseurs ordinaires de la face, par leur identifiant (get ext-buttons / ext-sliders).
        // Exclus : émission, tuner, ampli, puissance, menus du poste, marche/arrêt du poste, touches cachées ou locales, verrous, et tous les postes CI-V (Icom).
        static readonly string[] ExtBan = { "TX", "MX", "PC", "AC", "EX", "PS", "RS", "SV", "MC", "RM" };
        bool ExtOk(Ctl c)
        {
            if (!Cfg.GetBool("srv.ext", false) || c == null || c.Hidden || c.Local || c.TxOnly || string.IsNullOrEmpty(c.Set) || Locked(c) || D.Civ >= 0) return false;
            if (c.K != Kind.Toggle && c.K != Kind.Knob) return false;
            string id = c.Id.ToLowerInvariant(); if (id == "ptt" || id.IndexOf("tune") >= 0 || id.StartsWith("amp") || id.StartsWith("acom") || id.IndexOf("pwr") >= 0 || id.IndexOf("power") >= 0 || id.IndexOf("lock") >= 0) return false;
            string s = c.Set.TrimStart().ToUpperInvariant(); foreach (string b in ExtBan) if (s.StartsWith(b)) return false;
            return true;
        }
        Ctl Ext(string name, Kind k) { string n = Clean(name); foreach (Ctl c in D.C) if (c.K == k && c.Id.Equals(n, StringComparison.OrdinalIgnoreCase) && ExtOk(c)) return c; return null; }
        string ExtList(Kind k) { List<string> l = new List<string>(); foreach (Ctl c in D.C) if (c.K == k && ExtOk(c)) l.Add(c.Id.ToUpperInvariant()); return string.Join(",", l.ToArray()); }
        bool Locked(Ctl c) { return c != null && Cfg.GetBool("lock." + D.Key + "." + c.Id, false); }
        static bool IsModeName(string n) { return n.Equals("Mode", StringComparison.OrdinalIgnoreCase) || n.Equals("Main Mode", StringComparison.OrdinalIgnoreCase) || n.Equals("Mode A", StringComparison.OrdinalIgnoreCase); }      // noms de la liste des modes selon le poste / le logiciel client
        static bool IsMode2Name(string n) { return n.Equals("Mode2", StringComparison.OrdinalIgnoreCase) || n.Equals("Mode B", StringComparison.OrdinalIgnoreCase) || n.Equals("Sub Mode", StringComparison.OrdinalIgnoreCase); }
        static string Clean(string s) { return s.Trim().Trim('{', '}').Replace('~', ' ').Trim(); }

        string Handle(string cmd)
        {
            string r0; try { r0 = Handle0(cmd); } catch (Exception ex) { CatLog.Event("serveur " + Port, cmd + " -> EXCEPTION " + ex.Message); throw; }
            CatLog.Server("serveur " + Port, cmd, r0); return r0;
        }
        string Handle0(string cmd)
        {
            if (IcRig != null) { IC7760.Rig ir = IcRig(); if (ir != null) { Commands++; return IC7760.CmdBridge.Handle(ir, cmd, Port); } }
            Commands++; if (rig == null || D == null) return "ERROR"; Match m = Regex.Match(cmd, @"^\[\d+\]\s*(.*)$"); if (m.Success) cmd = m.Groups[1].Value.Trim();
            string lc = cmd.ToLowerInvariant();
            // poste non joignable : toute commande de changement (fréquence, mode, PTT…) est refusée, l'affichage garde la dernière valeur réelle ; seul l'arrêt de l'émission est toujours accepté (il part dès que le poste est joignable)
            if (lc.StartsWith("set ") && (!rig.Connected || rig.Reiniting) && !(Ptt != null && IsTxOff(cmd))) { CatLog.Event("serveur " + Port, "refusé, poste non connecté : " + cmd); BadAdd(cmd); return "ERROR"; }
            switch (lc)
            {
                case "get context": return "1";
                case "get id": return "HamRadioLink";
                case "get version": return MainForm.Version;
                case "get radios": return "1:" + ModelName(D);
                case "get radio": return ModelName(D);
                case "get vfo-count": return "1";
                case "get buttons": { List<string> b = new List<string>(); if (Ptt != null) { b.Add("TX"); b.Add("MOX"); } if (Split != null) b.Add("Split"); if (Moni != null) b.Add("MONI"); if (Ft8 != null) b.Add("FT8"); return string.Join(",", b.ToArray()); }
                case "get dropdowns": return Mode != null ? "Mode" : "";      // Mode2 (VFO B) reste accessible par « get dropdown-text / dropdown-list / set dropdown Mode2 » sans changer cette liste
                case "get ext-buttons": return ExtList(Kind.Toggle);
                case "get ext-sliders": return ExtList(Kind.Knob);
                case "get sliders": return Af != null ? "AF gain" : "";
                case "get ft8": return Ft8 == null ? "ERROR" : (rig.IsOn(Ft8) ? "1" : "0");     // état de la touche FT8/FT4 (aussi « get button-select FT8 »)
                case "get frequency": return Freq("fa");
                case "get frequencies": { Ctl fb = D.Find("fb"); return Freq("fa") + "-" + (fb != null ? Freq("fb") : Freq("fa")); }
            }
            if ((m = Regex.Match(cmd, @"^get dropdown-list\s+(.+)$", RegexOptions.IgnoreCase)).Success && IsMode2Name(Clean(m.Groups[1].Value)))
            {
                if (Mode2 == null) return "ERROR"; List<string> l2 = new List<string>(); foreach (Item it in Mode2.ItemList) l2.Add(Show(it.Label)); return string.Join(",", l2.ToArray());
            }
            if ((m = Regex.Match(cmd, @"^get dropdown-text\s+(.+)$", RegexOptions.IgnoreCase)).Success && IsMode2Name(Clean(m.Groups[1].Value)))
            {
                if (Mode2 == null) return "ERROR"; string v2 = rig.Get("md1") ?? "\u0001"; foreach (Item it in Mode2.ItemList) if (it.Match(v2)) return "Mode2:" + Told(it.Label); return "Mode2:";
            }
            if ((m = Regex.Match(cmd, @"^set dropdown\s+(\S+)\s+(\S+)(?:\s+(\d+))?$", RegexOptions.IgnoreCase)).Success && IsMode2Name(Clean(m.Groups[1].Value)))
            {
                if (Mode2 == null) return "ERROR"; string want2 = Clean(m.Groups[2].Value);
                foreach (Item it in Mode2.ItemList) if (it.Label == want2 || Show(it.Label) == want2) { rig.Set(Mode2, it.Code); VerifyCw(Mode2, it); return "OK"; }
                return "ERROR";
            }
            if ((m = Regex.Match(cmd, @"^get dropdown-list\s+(.+)$", RegexOptions.IgnoreCase)).Success)
            {
                if (!IsModeName(Clean(m.Groups[1].Value)) || Mode == null) return "ERROR"; List<string> l = new List<string>(); foreach (Item it in Mode.ItemList) l.Add(Show(it.Label)); return string.Join(",", l.ToArray());
            }
            if ((m = Regex.Match(cmd, @"^get dropdown-text\s+(.+)$", RegexOptions.IgnoreCase)).Success)
            {
                if (!IsModeName(Clean(m.Groups[1].Value)) || Mode == null) return "ERROR"; string v = rig.Get("md0") ?? "\u0001"; foreach (Item it in Mode.ItemList) if (it.Match(v)) return "Mode:" + Told(it.Label); return "Mode:";
            }
            if ((m = Regex.Match(cmd, @"^get slider-range\s+(.+?)\s+(\S+)$", RegexOptions.IgnoreCase)).Success) { Ctl a = Af; return a == null ? "ERROR" : a.Min + "," + a.Max; }
            if ((m = Regex.Match(cmd, @"^get slider-pos\s+(.+?)\s+(\S+)$", RegexOptions.IgnoreCase)).Success) { Ctl a = Af; if (a == null) return "ERROR"; long v = rig.GetL("af"); return v.ToString(CultureInfo.InvariantCulture); }
            if ((m = Regex.Match(cmd, @"^get button-select\s+(\S+)$", RegexOptions.IgnoreCase)).Success)
            {
                string b = Clean(m.Groups[1].Value).ToUpperInvariant();
                if ((b == "TX" || b == "MOX" || b == "PTT") && Ptt != null) return rig.Connected && rig.Tx ? "1" : "0";     // poste non joignable = pas d'émission (jamais la dernière valeur lue)
                if (b == "SPLIT" && Split != null) return rig.IsOn(Split) ? "1" : "0";
                if ((b == "MONI" || b == "MONITOR") && Moni != null) return rig.IsOn(Moni) ? "1" : "0";
                if (IsFt8Name(b) && Ft8 != null) return rig.IsOn(Ft8) ? "1" : "0";
                { Ctl x = Ext(b, Kind.Toggle); if (x != null) return rig.IsOn(x) ? "1" : "0"; }
                return "ERROR";
            }
            if ((m = Regex.Match(cmd, @"^set ft8\s+([01])$", RegexOptions.IgnoreCase)).Success)
            {
                if (Ft8 == null || rig.Loading) return "ERROR"; bool on8 = m.Groups[1].Value == "1"; if (rig.IsOn(Ft8) != on8) rig.Set(Ft8, on8 ? Ft8.OnSend : Ft8.OffSend); return "OK";
            }
            if ((m = Regex.Match(cmd, @"^set frequency-hz\s+(\d+)$", RegexOptions.IgnoreCase)).Success) return SetFreq("fa", m.Groups[1].Value);
            if ((m = Regex.Match(cmd, @"^set frequencies-hz\s+(\d+)\s+(\d+)$", RegexOptions.IgnoreCase)).Success)
            {
                string r = SetFreq("fa", m.Groups[1].Value); if (r == "OK" && D.Find("fb") != null) r = SetFreq("fb", m.Groups[2].Value); return r;
            }
            if ((m = Regex.Match(cmd, @"^set dropdown\s+(\S+)\s+(\S+)(?:\s+(\d+))?$", RegexOptions.IgnoreCase)).Success)
            {
                if (!IsModeName(Clean(m.Groups[1].Value)) || Mode == null) return "ERROR"; string want = Clean(m.Groups[2].Value);
                foreach (Item it in Mode.ItemList) if (it.Label == want || Show(it.Label) == want) { rig.Set(Mode, it.Code); VerifyCw(Mode, it); return "OK"; }
                return "ERROR";
            }
            if ((m = Regex.Match(cmd, @"^set button-select\s+(\S+)\s+([01])$", RegexOptions.IgnoreCase)).Success)
            {
                string b = Clean(m.Groups[1].Value).ToUpperInvariant(); bool on = m.Groups[2].Value == "1";
                if ((b == "TX" || b == "MOX" || b == "PTT") && Ptt != null) { rig.Set(Ptt, on ? Ptt.OnSend : Ptt.OffSend); return "OK"; }
                if (b == "SPLIT" && Split != null) { rig.Set(Split, on ? Split.OnSend : Split.OffSend); return "OK"; }
                if ((b == "MONI" || b == "MONITOR") && Moni != null) { if (rig.Loading) return "ERROR"; if (rig.IsOn(Moni) != on) rig.Set(Moni, on ? Moni.OnSend : Moni.OffSend); return "OK"; }
                if (IsFt8Name(b) && Ft8 != null) { if (rig.Loading) return "ERROR"; if (rig.IsOn(Ft8) != on) rig.Set(Ft8, on ? Ft8.OnSend : Ft8.OffSend); return "OK"; }     // FT8/FT4 : mêmes réglages que la touche (Paramètres > Touche FT8/FT4), état d'avant rétabli à la coupure
                { Ctl x = Ext(b, Kind.Toggle); if (x != null) { if (rig.Loading) return "ERROR"; if (rig.IsOn(x) != on) rig.Set(x, on ? x.OnSend : x.OffSend); return "OK"; } }
                return "ERROR";
            }
            if ((m = Regex.Match(cmd, @"^set slider-pos\s+(.+?)\s+(\S+)\s+(-?\d+)$", RegexOptions.IgnoreCase)).Success)
            {
                Ctl a = Af; if (a == null) return "ERROR"; int v = int.Parse(m.Groups[3].Value); rig.Set(a, Math.Max(a.Min, Math.Min(a.Max, v)).ToString(CultureInfo.InvariantCulture)); return "OK";
            }
            if ((m = Regex.Match(cmd, @"^get ext-slider(-range)?\s+(\S+)$", RegexOptions.IgnoreCase)).Success)
            {
                Ctl x = Ext(m.Groups[2].Value, Kind.Knob); if (x == null) return "ERROR"; return m.Groups[1].Success ? x.Min + "," + x.Max : rig.GetL(x.Id).ToString(CultureInfo.InvariantCulture);
            }
            if ((m = Regex.Match(cmd, @"^set ext-slider\s+(\S+)\s+(-?\d+)$", RegexOptions.IgnoreCase)).Success)
            {
                Ctl x = Ext(m.Groups[1].Value, Kind.Knob); if (x == null || rig.Loading) return "ERROR"; int v = int.Parse(m.Groups[2].Value); rig.Set(x, Math.Max(x.Min, Math.Min(x.Max, v)).ToString(CultureInfo.InvariantCulture)); return "OK";
            }
            BadAdd(cmd); return "ERROR";
        }
        // FT-2000 : « MD03; » / « MD07; » se comportent comme la touche CW du poste (déjà en CW ou CW-R, il bascule de l'un à l'autre quel que soit l'ordre ;
        // depuis un autre mode il prend la variante mémorisée). On relit donc le mode réel et on renvoie l'ordre une fois si le poste est de l'autre côté.
        void VerifyCw(Ctl c, Item want)
        {
            if (c == null || want == null || string.IsNullOrEmpty(c.Read) || want.Label.IndexOf("CW", StringComparison.OrdinalIgnoreCase) < 0) return;
            ThreadPool.QueueUserWorkItem(delegate(object o)
            {
                try
                {
                    Thread.Sleep(450); string pre = c.Read.TrimEnd(';'); string r = rig.AskPrefix(c.Read, pre, 900);
                    if (r == null || r.Length <= pre.Length) return;
                    string v = r.Substring(pre.Length).TrimEnd(';'); if (want.Match(v)) return;
                    foreach (Item it in c.ItemList) if (it.Match(v))
                    {
                        if (it.Label.IndexOf("CW", StringComparison.OrdinalIgnoreCase) >= 0) { rig.Set(c, want.Code); CatLog.Event("serveur " + Port, "mode CW : le poste a basculé de l'autre côté, ordre renvoyé (" + want.Label + ")"); }
                        break;
                    }
                }
                catch { }
            });
        }
        string Freq(string id) { long f = rig.GetL(id); return f.ToString(CultureInfo.InvariantCulture); }
        string SetFreq(string id, string hz)
        {
            Ctl c = D.Find(id); long f; if (c == null || !long.TryParse(hz, NumberStyles.Integer, CultureInfo.InvariantCulture, out f) || f < 1000 || f > D.MaxFreq) { CatLog.Event("serveur " + Port, "fréquence refusée (" + hz + " Hz : hors limites ou poste sans " + id + ")"); return "ERROR"; }
            rig.Set(c, f.ToString(CultureInfo.InvariantCulture)); return "OK";
        }
    }
}
