using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Fenêtre « Serveur de commande » : le premier serveur reste sur le premier poste ; un second serveur (autre port) peut piloter un second poste
    public class ServerDlg : Form
    {
        CheckBox chTci, chTciNet, chTciTune, chTciPtt, chTciPow, chTciVol, chTciRx, chTciTx; TextBox tbTci; Label lbTci; public static Func<string> TciState; List<Control>[] secs = new List<Control>[5]; Panel[] pns = new Panel[5]; Btn[] tabs = new Btn[5]; int[] cut = new int[6];
        CheckBox chExt, chOn, chNet, ch2, chDde, chRem, chTls, chTlsOnly, chNoip; TextBox tbNoHost, tbNoUser, tbNoPw; Label lbNoip; DarkCombo cbSvc; TextBox tbRemPort, tbRemPw, tbRemUser, tbTlsPort; TextBox tbPort, tb2; DarkCombo cb2; Label lbState;
        public static Func<string> State; public static List<string[]> Others = new List<string[]>(), AllRadios = new List<string[]>(); public static string First = ""; DarkCombo cb1; List<string[]> keys1 = new List<string[]>();
        // adresses IPv4 locales des cartes réseau actives (hors boucle locale) : celle à saisir dans le logiciel qui se connecte depuis un autre ordinateur
        static string LocalIps()
        {
            List<string> l = new List<string>();
            try
            {
                foreach (System.Net.NetworkInformation.NetworkInterface ni in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != System.Net.NetworkInformation.OperationalStatus.Up || ni.NetworkInterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Loopback || ni.NetworkInterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Tunnel) continue;
                    foreach (System.Net.NetworkInformation.UnicastIPAddressInformation ua in ni.GetIPProperties().UnicastAddresses)
                        if (ua.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork && !ua.Address.ToString().StartsWith("169.254.")) l.Add(ua.Address.ToString());
                }
            }
            catch { }
            return l.Count > 0 ? string.Join(" / ", l.ToArray()) : "(aucune)";
        }
        Label lbTest; public static Func<string> RemState;
        static List<string> LocalIpList()
        {
            List<string> l = new List<string>();
            try
            {
                foreach (System.Net.NetworkInformation.NetworkInterface ni in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != System.Net.NetworkInformation.OperationalStatus.Up || ni.NetworkInterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Loopback || ni.NetworkInterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Tunnel) continue;
                    foreach (System.Net.NetworkInformation.UnicastIPAddressInformation ua in ni.GetIPProperties().UnicastAddresses)
                        if (ua.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork && !ua.Address.ToString().StartsWith("169.254.") && !l.Contains(ua.Address.ToString())) l.Add(ua.Address.ToString());
                }
            }
            catch { }
            return l;
        }
        // connexion TCP d'essai (rien n'est envoyé : le serveur voit une connexion qui se ferme)
        static bool Probe(string ip, int port, int ms)
        {
            try
            {
                using (System.Net.Sockets.TcpClient c = new System.Net.Sockets.TcpClient())
                {
                    IAsyncResult ar = c.BeginConnect(ip, port, null, null);
                    if (!ar.AsyncWaitHandle.WaitOne(ms)) return false;
                    c.EndConnect(ar); return c.Connected;
                }
            }
            catch { return false; }
        }
        // cherche, pour chaque adresse de ce PC, quel port (saisi, enregistré ou habituel) répond : renvoie le texte des réglages à saisir
        static string RunTest(int portClear, int portTls, string ddns)
        {
            List<int> pc = new List<int>(), pt = new List<int>(); int[] a1 = { portClear, Cfg.GetInt("remote.port", 7820), 7820 }, a2 = { portTls, Cfg.GetInt("remote.tlsport", 7822), 7822 };
            foreach (int p in a1) if (p >= 1024 && p <= 65535 && !pc.Contains(p)) pc.Add(p);
            foreach (int p in a2) if (p >= 1024 && p <= 65535 && !pt.Contains(p) && !pc.Contains(p)) pt.Add(p);
            List<string> ips = LocalIpList(); ips.Insert(0, "127.0.0.1");
            Dictionary<string, bool> res = new Dictionary<string, bool>(); List<System.Threading.Thread> th = new List<System.Threading.Thread>(); object lk = new object();
            foreach (string ip in ips)
                foreach (int p in Concat(pc, pt))
                {
                    string kip = ip; int kp = p; System.Threading.Thread t = new System.Threading.Thread(delegate () { bool ok = Probe(kip, kp, 800); lock (lk) res[kip + ":" + kp] = ok; }); t.IsBackground = true; t.Start(); th.Add(t);
                }
            string pub = ""; System.Threading.Thread tp = new System.Threading.Thread(delegate () { try { System.Net.ServicePointManager.SecurityProtocol = (System.Net.SecurityProtocolType)(3072 | 768 | 192); using (System.Net.WebClient w = new System.Net.WebClient()) pub = w.DownloadString("https://api.ipify.org/").Trim(); } catch { } }); tp.IsBackground = true; tp.Start();
            foreach (System.Threading.Thread t in th) t.Join(); tp.Join(6000);
            System.Text.StringBuilder sb = new System.Text.StringBuilder(); string st = RemState != null ? RemState() : ""; if (st.Length > 0) sb.AppendLine(st);
            Func<int, string, bool> up = delegate (int p, string ip) { bool v; lock (lk) return res.TryGetValue(ip + ":" + p, out v) && v; };
            // ports qui répondent, par type : le port saisi d'abord
            int clearOk = 0, tlsOk = 0; foreach (int p in Concat(pc, pt)) if (up(p, "127.0.0.1")) { if (p == portClear) clearOk = p; else if (p == portTls) tlsOk = p; }
            if (clearOk == 0) foreach (int p in pc) if (up(p, "127.0.0.1")) { clearOk = p; break; }
            if (tlsOk == 0) foreach (int p in pt) if (up(p, "127.0.0.1")) { tlsOk = p; break; }
            if (clearOk == 0 && tlsOk == 0) { sb.AppendLine("Aucun port ne répond sur ce PC (essayés : " + string.Join(", ", ToStr(Concat(pc, pt))) + "). Cochez « Télécommande Android », choisissez un mot de passe, cliquez OK, rouvrez cette fenêtre et refaites le test."); return sb.ToString(); }
            string lanAddr = ""; foreach (string ip in ips) if (ip != "127.0.0.1") { lanAddr = ip; break; }
            if (clearOk > 0)
            {
                sb.AppendLine("PhoneHamRadioLink (téléphone, même Wi-Fi) : adresse " + JoinOk(ips, clearOk, up) + ", port " + clearOk + (clearOk != portClear ? "   ← le port saisi (" + portClear + ") ne répond pas" : "") + ", sans TLS, identifiant vide, mot de passe ci-dessus.");
                if (lanAddr.Length > 0 && !up(clearOk, lanAddr)) sb.AppendLine("   ⚠ Le port répond sur ce PC mais pas sur " + lanAddr + " : pare-feu Windows (autorisez HamRadioLink en réseau privé).");
            }
            else sb.AppendLine("PhoneHamRadioLink : liaison en clair absente (port " + portClear + " ne répond pas ; « TLS seulement » ou télécommande arrêtée).");
            if (tlsOk > 0)
            {
                sb.AppendLine("WebHamRadioLink (PC distant) : adresse " + JoinOk(ips, tlsOk, up) + (pub.Length > 0 ? " en réseau local, ou " + (ddns.Length > 0 ? ddns : pub) + " par Internet" : "") + ", port " + tlsOk + (tlsOk != portTls ? "   ← le port TLS saisi (" + portTls + ") ne répond pas" : "") + ", case TLS cochée.");
            }
            else sb.AppendLine("WebHamRadioLink : port TLS " + portTls + " ne répond pas (cochez « Accès par Internet chiffré (TLS) », OK, puis refaites le test).");
            if (pub.Length > 0)
            {
                sb.AppendLine("Adresse publique de la box : " + pub + (tlsOk > 0 ? " — redirigez sur la box le port TCP " + tlsOk + " vers " + (lanAddr.Length > 0 ? lanAddr : "ce PC") + "." : ""));
                if (tlsOk > 0) sb.AppendLine("   Depuis le réseau local, le test par l'adresse publique " + (Probe(pub, tlsOk, 1500) ? "répond : la redirection fonctionne." : "ne répond pas : normal sur beaucoup de box ; le vrai test se fait depuis la 4G."));
            }
            else sb.AppendLine("Adresse publique : introuvable (pas d'accès Internet ?).");
            if (ddns.Length > 0)
            {
                try
                {
                    System.Net.IPAddress[] da = System.Net.Dns.GetHostAddresses(ddns); string s = da.Length > 0 ? da[0].ToString() : "";
                    sb.AppendLine("Nom « " + ddns + " » : " + (s.Length == 0 ? "aucune adresse" : s + (pub.Length > 0 ? (s == pub ? " = adresse publique ✔" : " ≠ adresse publique " + pub + " ✘ (mettre à jour le DDNS)") : "")));
                }
                catch { sb.AppendLine("Nom « " + ddns + " » : introuvable (DNS)."); }
            }
            return sb.ToString();
        }
        static List<int> Concat(List<int> a, List<int> b) { List<int> l = new List<int>(a); foreach (int x in b) if (!l.Contains(x)) l.Add(x); return l; }
        static string[] ToStr(List<int> l) { string[] s = new string[l.Count]; for (int i = 0; i < s.Length; i++) s[i] = l[i].ToString(); return s; }
        static string JoinOk(List<string> ips, int port, Func<int, string, bool> up)
        {
            List<string> l = new List<string>(); foreach (string ip in ips) if (ip != "127.0.0.1" && up(port, ip)) l.Add(ip);
            if (l.Count == 0) foreach (string ip in ips) if (ip != "127.0.0.1") l.Add(ip);
            return l.Count > 0 ? string.Join(" ou ", l.ToArray()) : "127.0.0.1 (ce PC seulement)";
        }
        public ServerDlg()
        {
            Text = "Serveur de commande"; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; StartPosition = FormStartPosition.CenterParent; BackColor = T.Panel; ClientSize = new Size(620, 610); ShowInTaskbar = false; cut[0] = Controls.Count;
            Label l = new Label(); l.Text = "HamRadioLink ouvre un serveur de commande IP : WSJT-X, JTDX, JS8Call, SDRLink et les autres logiciels qui savent piloter un poste par un serveur IP pilotent alors le poste choisi dans HamRadioLink (fréquence, mode, émission, split, volume), quel que soit son modèle.\n\nDans le logiciel : choisissez le type de poste qui se connecte à un serveur IP (son nom exact dépend du logiciel), serveur = 127.0.0.1 (ou l'adresse de ce PC), port = celui ci-dessous (7809 par défaut). Si un autre programme occupe déjà ce port, fermez-le ou changez de port.";
            l.SetBounds(14, 10, 592, 120); l.ForeColor = T.Dim; l.BackColor = Color.Transparent; Controls.Add(l);
            chOn = new CheckBox(); chOn.Text = "Activer le serveur de commande"; chOn.SetBounds(14, 136, 230, 24); chOn.ForeColor = T.Text; chOn.BackColor = Color.Transparent; chOn.Checked = Cfg.GetBool("srv.on", false); Controls.Add(chOn);
            Label lip = new Label(); lip.Text = "Adresse IP de l'ordinateur : " + LocalIps(); lip.SetBounds(250, 138, 356, 22); lip.ForeColor = T.Cyan; lip.BackColor = Color.Transparent; Controls.Add(lip);   // toujours affichée, serveur activé ou non
            Label lp = new Label(); lp.Text = "Port TCP"; lp.SetBounds(34, 168, 70, 24); lp.ForeColor = T.Dim; lp.BackColor = Color.Transparent; Controls.Add(lp);
            tbPort = new TextBox(); tbPort.SetBounds(108, 166, 80, 24); tbPort.BackColor = T.Panel2; tbPort.ForeColor = T.Text; tbPort.BorderStyle = BorderStyle.FixedSingle; tbPort.Text = Cfg.GetInt("srv.port", 7809).ToString(); Controls.Add(tbPort);
            Label n1 = new Label(); n1.Text = "Poste"; n1.SetBounds(206, 168, 46, 24); n1.ForeColor = T.Dim; n1.BackColor = Color.Transparent; Controls.Add(n1);
            cb1 = new DarkCombo(); cb1.SetBounds(254, 166, 340, 26); Controls.Add(cb1); keys1 = AllRadios.Count > 0 ? AllRadios : AllRadiosFallback(); string sv1 = Cfg.Get("srv.radio", First); int sel1 = -1;
            for (int i = 0; i < keys1.Count; i++) { cb1.Items.Add(keys1[i][1]); if (keys1[i][0] == sv1) sel1 = i; } if (sel1 >= 0) cb1.SelectedIndex = sel1; else if (cb1.Items.Count > 0) cb1.SelectedIndex = 0;
            ch2 = new CheckBox(); ch2.Text = "Second serveur (autre port) pour un second poste"; ch2.SetBounds(14, 208, 580, 24); ch2.ForeColor = T.Text; ch2.BackColor = Color.Transparent; ch2.Checked = Cfg.GetBool("srv2.on", false); Controls.Add(ch2);
            Label lr = new Label(); lr.Text = "Poste"; lr.SetBounds(34, 242, 56, 24); lr.ForeColor = T.Dim; lr.BackColor = Color.Transparent; Controls.Add(lr);
            cb2 = new DarkCombo(); cb2.SetBounds(94, 240, 330, 26); Controls.Add(cb2); string saved = Cfg.Get("srv2.radio", ""); int sel = -1;
            List<string[]> list = Others.Count > 0 ? Others : AllRadiosList(); for (int i = 0; i < list.Count; i++) { cb2.Items.Add(list[i][1]); if (list[i][0] == saved) sel = i; } keys = list; if (sel >= 0) cb2.SelectedIndex = sel; else if (cb2.Items.Count > 0) cb2.SelectedIndex = 0;
            Label lp2 = new Label(); lp2.Text = "Port TCP"; lp2.SetBounds(440, 242, 70, 24); lp2.ForeColor = T.Dim; lp2.BackColor = Color.Transparent; Controls.Add(lp2);
            tb2 = new TextBox(); tb2.SetBounds(514, 240, 80, 24); tb2.BackColor = T.Panel2; tb2.ForeColor = T.Text; tb2.BorderStyle = BorderStyle.FixedSingle; tb2.Text = Cfg.GetInt("srv2.port", 7810).ToString(); Controls.Add(tb2);
            tbPort.AccessibleName = "Port TCP du premier serveur"; cb1.AccessibleName = "Poste du premier serveur"; cb2.AccessibleName = "Poste du second serveur"; tb2.AccessibleName = "Port TCP du second serveur";
            Label n2 = new Label(); n2.Text = Others.Count > 0 ? "Choisissez le second poste parmi les postes ouverts. Le logiciel connecté sur ce port pilote ce poste." : "Aucun second poste ouvert pour l'instant : choisissez-le ici, le serveur le pilotera dès qu'il sera connecté (liste Poste, puis CONNECTER).";
            n2.SetBounds(34, 274, 560, 40); n2.ForeColor = T.Dim; n2.BackColor = Color.Transparent; Controls.Add(n2);
            chNet = new CheckBox(); chNet.Text = "Accessible depuis le réseau local (sinon : cet ordinateur seulement)"; chNet.SetBounds(14, 326, 580, 24); chNet.ForeColor = T.Text; chNet.BackColor = Color.Transparent; chNet.Checked = Cfg.GetBool("srv.net", false); Controls.Add(chNet);
            chExt = new CheckBox(); chExt.Text = "Commandes étendues : touches et curseurs (sans émission, tuner, ampli, puissance)"; chExt.SetBounds(14, 352, 592, 24); chExt.ForeColor = T.Text; chExt.BackColor = Color.Transparent; chExt.Checked = Cfg.GetBool("srv.ext", false); Controls.Add(chExt);
            lbState = new Label(); lbState.SetBounds(14, 384, 592, 78); lbState.ForeColor = T.Cyan; lbState.BackColor = Color.Transparent; lbState.Text = State != null ? State() : ""; Controls.Add(lbState);
            Label lk = new Label(); lk.Text = "Les verrous (clic droit) et la touche Lock protègent seulement l'interface : le logiciel connecté garde la main."; lk.SetBounds(14, 466, 592, 22); lk.ForeColor = T.Dim; lk.BackColor = Color.Transparent; Controls.Add(lk);
            cut[1] = Controls.Count;
            chDde = new CheckBox(); chDde.Text = "Serveur HRD DDE (HDSDR : RF Front-End « controlled by HRD (DDE) ») - pilote le poste du premier serveur"; chDde.SetBounds(14, 488, 600, 24); chDde.ForeColor = T.Text; chDde.BackColor = Color.Transparent; chDde.Checked = Cfg.GetBool("dde.on", false); Controls.Add(chDde);
            Label ldd = new Label(); ldd.Text = "HDSDR : dans RF Front-End, choisissez « controlled by HRD (DDE) ». Le logiciel pilote alors le poste du premier serveur (onglet Commande IP)."; ldd.SetBounds(34, 516, 560, 44); ldd.ForeColor = T.Dim; ldd.BackColor = Color.Transparent; Controls.Add(ldd);
            cut[2] = Controls.Count;
            chRem = new CheckBox(); chRem.Text = "Télécommande Android (application PhoneHamRadioLink, Wi-Fi) : face avant + son + émission"; chRem.SetBounds(14, 520, 600, 24); chRem.ForeColor = T.Text; chRem.BackColor = Color.Transparent; chRem.Checked = Cfg.GetBool("remote.on", false); Controls.Add(chRem);
            Label lrp = new Label(); lrp.Text = "Port TCP"; lrp.SetBounds(34, 552, 70, 24); lrp.ForeColor = T.Dim; lrp.BackColor = Color.Transparent; Controls.Add(lrp);
            tbRemPort = new TextBox(); tbRemPort.SetBounds(108, 550, 80, 24); tbRemPort.BackColor = T.Panel2; tbRemPort.ForeColor = T.Text; tbRemPort.BorderStyle = BorderStyle.FixedSingle; tbRemPort.Text = Cfg.GetInt("remote.port", 7820).ToString(); tbRemPort.AccessibleName = "Port TCP de la télécommande"; Controls.Add(tbRemPort);
            Label lrw = new Label(); lrw.Text = "Mot de passe (6 caractères au moins)"; lrw.SetBounds(206, 552, 220, 24); lrw.ForeColor = T.Dim; lrw.BackColor = Color.Transparent; Controls.Add(lrw);
            tbRemPw = new TextBox(); tbRemPw.SetBounds(430, 550, 164, 24); tbRemPw.BackColor = T.Panel2; tbRemPw.ForeColor = T.Text; tbRemPw.BorderStyle = BorderStyle.FixedSingle; tbRemPw.Text = Cfg.Get("remote.pw", ""); tbRemPw.UseSystemPasswordChar = true; Controls.Add(tbRemPw);
            Label lru = new Label(); lru.Text = "Identifiant (facultatif)"; lru.SetBounds(34, 584, 150, 24); lru.ForeColor = T.Dim; lru.BackColor = Color.Transparent; Controls.Add(lru);
            tbRemUser = new TextBox(); tbRemUser.SetBounds(190, 582, 150, 24); tbRemUser.BackColor = T.Panel2; tbRemUser.ForeColor = T.Text; tbRemUser.BorderStyle = BorderStyle.FixedSingle; tbRemUser.Text = Cfg.Get("remote.user", ""); Controls.Add(tbRemUser);
            Label lruh = new Label(); lruh.Text = "(vide pour l'application Android)"; lruh.SetBounds(350, 584, 250, 24); lruh.ForeColor = T.Dim; lruh.BackColor = Color.Transparent; Controls.Add(lruh);
            chTls = new CheckBox(); chTls.Text = "Accès par Internet chiffré (TLS) pour WebHamRadioLink — port"; chTls.SetBounds(14, 614, 470, 24); chTls.ForeColor = T.Text; chTls.BackColor = Color.Transparent; chTls.Checked = Cfg.GetBool("remote.tls", false); Controls.Add(chTls);
            tbTlsPort = new TextBox(); tbTlsPort.SetBounds(490, 612, 80, 24); tbTlsPort.BackColor = T.Panel2; tbTlsPort.ForeColor = T.Text; tbTlsPort.BorderStyle = BorderStyle.FixedSingle; tbTlsPort.Text = Cfg.GetInt("remote.tlsport", 7822).ToString(); Controls.Add(tbTlsPort);
            chTlsOnly = new CheckBox(); chTlsOnly.Text = "TLS seulement (ne pas ouvrir la liaison en clair : l'application Android n'y accède plus)"; chTlsOnly.SetBounds(34, 642, 570, 24); chTlsOnly.ForeColor = T.Text; chTlsOnly.BackColor = Color.Transparent; chTlsOnly.Checked = Cfg.GetBool("remote.tlsonly", false); Controls.Add(chTlsOnly);
            // 2.23 : « TLS seulement » ferme le port en clair, même sur le réseau local : le symptôme (ping et scanner OK, connexion refusée) fait chercher du côté du pare-feu. Case en rouge tant qu'elle est cochée + avertissement au moment de la cocher.
            if (chTlsOnly.Checked) chTlsOnly.ForeColor = T.Red;
            chTlsOnly.CheckedChanged += delegate
            {
                chTlsOnly.ForeColor = chTlsOnly.Checked ? T.Red : T.Text; if (!chTlsOnly.Checked) return;
                string pc = tbRemPort.Text.Trim(), msg = !chTls.Checked
                    ? "« TLS seulement » n'a d'effet que si l'accès chiffré (TLS) ci-dessus est coché. Dans ce cas la liaison en clair est conservée.\n\nCocher quand même ?"
                    : "Attention : le port en clair (" + pc + ") sera FERMÉ, y compris sur le réseau local. Il ne répondra plus, alors que le PC restera visible (ping, scanner de ports).\n\nPhoneHamRadioLink ne pourra plus s'y connecter en clair : dans l'application, activez la liaison chiffrée et saisissez le port TLS (" + tbTlsPort.Text.Trim() + "). Sinon, décochez cette case.\n\nCocher « TLS seulement » ?";
                if (MessageBox.Show(this, msg, "Serveur de commande : TLS seulement", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) chTlsOnly.Checked = false;
            };
            Label lfp = new Label(); string fp = Cfg.Get("remote.fp", ""); lfp.Text = "Empreinte du certificat (SHA-256) à comparer lors de la 1re connexion de WebHamRadioLink :\n" + (fp.Length > 0 ? fp : "(créée au premier démarrage du serveur TLS)"); lfp.SetBounds(34, 670, 570, 40); lfp.ForeColor = T.Cyan; lfp.BackColor = Color.Transparent; lfp.Font = new Font("Consolas", 8f); Controls.Add(lfp);
            Label lrn = new Label(); lrn.Text = "Le téléphone voit le poste affiché dans HamRadioLink (fenêtre ouverte, non réduite). Le son passe par la carte son du poste (Paramètres > Cartes son). Le PTT est relâché si la liaison tombe."; lrn.SetBounds(34, 712, 560, 48); lrn.ForeColor = T.Dim; lrn.BackColor = Color.Transparent; Controls.Add(lrn);
            Btn btTest = new Btn(); btTest.Text = "Tester et trouver les réglages (PhoneHamRadioLink / WebHamRadioLink)"; btTest.SetBounds(34, 772, 460, 28); Controls.Add(btTest);
            lbTest = new Label(); lbTest.Text = "Teste les adresses IP de ce PC et les ports (celui saisi, puis les ports habituels 7820 / 7822) pour dire quoi saisir dans les applications. Le serveur doit être actif (case cochée, puis OK)."; lbTest.SetBounds(34, 806, 570, 190); lbTest.ForeColor = T.Cyan; lbTest.BackColor = Color.Transparent; Controls.Add(lbTest);
            btTest.Click += delegate
            {
                int p1, p2; if (!int.TryParse(tbRemPort.Text.Trim(), out p1)) p1 = 7820; if (!int.TryParse(tbTlsPort.Text.Trim(), out p2)) p2 = 7822; string ddns = tbNoHost.Text.Trim();
                lbTest.Text = "Test en cours…"; btTest.Enabled = false;
                System.Threading.ThreadPool.QueueUserWorkItem(delegate { string r; try { r = RunTest(p1, p2, ddns); } catch (Exception ex) { r = "Test impossible : " + ex.Message; } try { BeginInvoke((MethodInvoker)delegate { lbTest.Text = r; btTest.Enabled = true; }); } catch { } });
            };
            cut[3] = Controls.Count;
            chNoip =new CheckBox(); chNoip.Text = "Nom DDNS (service au choix) pour joindre le poste depuis la 4G : HamRadioLink tient le nom à jour"; chNoip.SetBounds(14, 766, 592, 24); chNoip.ForeColor = T.Text; chNoip.BackColor = Color.Transparent; chNoip.Checked = Cfg.GetBool("noip.on", false); Controls.Add(chNoip);
            Label lnh = new Label(); lnh.Text = "Nom d'hôte"; lnh.SetBounds(34, 798, 90, 24); lnh.ForeColor = T.Dim; lnh.BackColor = Color.Transparent; Controls.Add(lnh);
            tbNoHost = new TextBox(); tbNoHost.SetBounds(128, 796, 300, 24); tbNoHost.BackColor = T.Panel2; tbNoHost.ForeColor = T.Text; tbNoHost.BorderStyle = BorderStyle.FixedSingle; tbNoHost.Text = Cfg.Get("noip.host", ""); Controls.Add(tbNoHost);
            Label lsv = new Label(); lsv.Text = "Service"; lsv.SetBounds(440, 798, 56, 24); lsv.ForeColor = T.Dim; lsv.BackColor = Color.Transparent; Controls.Add(lsv);
            cbSvc = new DarkCombo(); cbSvc.SetBounds(498, 796, 112, 24); foreach (string sn in NoIp.Names) cbSvc.Items.Add(sn); cbSvc.SelectedIndex = NoIp.Svc; Controls.Add(cbSvc);
            Label lnu = new Label(); lnu.Text = "Compte"; lnu.SetBounds(34, 830, 90, 24); lnu.ForeColor = T.Dim; lnu.BackColor = Color.Transparent; Controls.Add(lnu);
            tbNoUser = new TextBox(); tbNoUser.SetBounds(128, 828, 200, 24); tbNoUser.BackColor = T.Panel2; tbNoUser.ForeColor = T.Text; tbNoUser.BorderStyle = BorderStyle.FixedSingle; tbNoUser.Text = Cfg.Get("noip.user", ""); Controls.Add(tbNoUser);
            Label lnp = new Label(); lnp.Text = "Mot de passe"; lnp.SetBounds(340, 830, 100, 24); lnp.ForeColor = T.Dim; lnp.BackColor = Color.Transparent; Controls.Add(lnp);
            tbNoPw = new TextBox(); tbNoPw.SetBounds(444, 828, 150, 24); tbNoPw.BackColor = T.Panel2; tbNoPw.ForeColor = T.Text; tbNoPw.BorderStyle = BorderStyle.FixedSingle; tbNoPw.UseSystemPasswordChar = true; tbNoPw.Text = Cfg.Get("noip.pw", ""); Controls.Add(tbNoPw);
            Btn nt = new Btn(); nt.Text = "Mettre à jour maintenant"; nt.SetBounds(34, 862, 200, 28); Controls.Add(nt);
            lbNoip = new Label(); lbNoip.Text = NoIp.Status; lbNoip.SetBounds(244, 862, 360, 44); lbNoip.ForeColor = T.Cyan; lbNoip.BackColor = Color.Transparent; Controls.Add(lbNoip);
            nt.Click += delegate
            {
                string h = tbNoHost.Text.Trim(), u = tbNoUser.Text.Trim(), p = tbNoPw.Text.Trim(); lbNoip.Text = "DDNS : essai…"; nt.Enabled = false; int sv = Math.Max(0, cbSvc.SelectedIndex);
                System.Threading.ThreadPool.QueueUserWorkItem(delegate { string r, code; try { r = NoIp.Update(sv, h, u, p, "", true, out code); } catch (Exception ex) { r = NoIp.Names[sv] + " : " + ex.Message; } try { BeginInvoke((MethodInvoker)delegate { lbNoip.Text = r; nt.Enabled = true; }); } catch { } });
            };
            Label lni = new Label(); lni.Text = "Créez un nom gratuit chez le service choisi (No-IP, Dynu, FreeDNS, DuckDNS : jeton dans « Mot de passe », ChangeIP, DynDNS), puis redirigez sur votre box le port TLS (7822) vers ce PC. Dans le téléphone : adresse = ce nom, port TLS, case TLS. Ne pas rediriger le port en clair."; lni.SetBounds(34, 896, 572, 54); lni.ForeColor = T.Dim; lni.BackColor = Color.Transparent; Controls.Add(lni);
            cut[4] = Controls.Count;
            Label lt = new Label(); lt.Text = "HamRadioLink se présente comme un serveur TCI (comme ExpertSDR ou Thetis) : un logiciel de journal, JTDX, MSHV… se branche en TCI et pilote le poste du premier serveur (onglet Commande IP) : fréquence des VFO A / B, mode, split, émission, S-mètre. Le son passe par les cartes son du poste (clic droit sur AF et sur PTT). Pas d'IQ.\n\nDans le logiciel : serveur TCI = 127.0.0.1 (ou l'adresse de ce PC), port ci-dessous. Désactivé par défaut."; lt.SetBounds(14, 10, 592, 110); lt.ForeColor = T.Dim; lt.BackColor = Color.Transparent; Controls.Add(lt);
            chTci = new CheckBox(); chTci.Text = "Activer le serveur TCI"; chTci.SetBounds(14, 128, 230, 24); chTci.ForeColor = T.Text; chTci.BackColor = Color.Transparent; chTci.Checked = Cfg.GetBool("tci.on", false); Controls.Add(chTci);
            Label ltp = new Label(); ltp.Text = "Port TCP"; ltp.SetBounds(34, 160, 70, 24); ltp.ForeColor = T.Dim; ltp.BackColor = Color.Transparent; Controls.Add(ltp);
            tbTci = new TextBox(); tbTci.SetBounds(108, 158, 80, 24); tbTci.BackColor = T.Panel2; tbTci.ForeColor = T.Text; tbTci.BorderStyle = BorderStyle.FixedSingle; tbTci.Text = Cfg.GetInt("tci.port", 41002).ToString(); Controls.Add(tbTci);
            chTciNet = new CheckBox(); chTciNet.Text = "Accessible depuis le réseau local (sinon : cet ordinateur seulement)"; chTciNet.SetBounds(14, 194, 580, 24); chTciNet.ForeColor = T.Text; chTciNet.BackColor = Color.Transparent; chTciNet.Checked = Cfg.GetBool("tci.net", false); Controls.Add(chTciNet);
            chTciTune = new CheckBox(); chTciTune.Text = "Autoriser le logiciel à changer la fréquence, le mode et le split"; chTciTune.SetBounds(14, 226, 580, 24); chTciTune.ForeColor = T.Text; chTciTune.BackColor = Color.Transparent; chTciTune.Checked = Cfg.GetBool("tci.tune", true); Controls.Add(chTciTune);
            chTciPtt = new CheckBox(); chTciPtt.Text = "Autoriser le logiciel à commander l'émission (PTT)"; chTciPtt.SetBounds(14, 258, 580, 24); chTciPtt.ForeColor = T.Text; chTciPtt.BackColor = Color.Transparent; chTciPtt.Checked = Cfg.GetBool("tci.ptt", true); Controls.Add(chTciPtt);
            chTciPow = new CheckBox(); chTciPow.Text = "Autoriser le logiciel à régler la puissance (drive = bouton PWR du poste)"; chTciPow.SetBounds(14, 290, 580, 24); chTciPow.ForeColor = T.Text; chTciPow.BackColor = Color.Transparent; chTciPow.Checked = Cfg.GetBool("tci.power", false); Controls.Add(chTciPow);
            chTciVol = new CheckBox(); chTciVol.Text = "Autoriser le logiciel à régler le volume (bouton AF du poste)"; chTciVol.SetBounds(14, 322, 580, 24); chTciVol.ForeColor = T.Text; chTciVol.BackColor = Color.Transparent; chTciVol.Checked = Cfg.GetBool("tci.volume", false); Controls.Add(chTciVol);
            chTciRx = new CheckBox(); chTciRx.Text = "Envoyer le son de réception (carte son du poste : Paramètres > Cartes son)"; chTciRx.SetBounds(14, 354, 580, 24); chTciRx.ForeColor = T.Text; chTciRx.BackColor = Color.Transparent; chTciRx.Checked = Cfg.GetBool("tci.rx", true); Controls.Add(chTciRx);
            chTciTx = new CheckBox(); chTciTx.Text = "Accepter le son d'émission du logiciel (carte son du poste : Paramètres > Cartes son)"; chTciTx.SetBounds(14, 386, 580, 24); chTciTx.ForeColor = T.Text; chTciTx.BackColor = Color.Transparent; chTciTx.Checked = Cfg.GetBool("tci.tx", false); Controls.Add(chTciTx);
            lbTci = new Label(); lbTci.SetBounds(14, 426, 592, 56); lbTci.ForeColor = T.Cyan; lbTci.BackColor = Color.Transparent; lbTci.Text = TciState != null ? TciState() : ""; Controls.Add(lbTci);
            cut[5] = Controls.Count;
            string[] tn = { "Commande IP", "HRD DDE", "Android / Web", "Nom DDNS", "TCI" }; int tx0 = 14;
            for (int si = 0; si < 5; si++) { secs[si] = new List<Control>(); for (int ci = cut[si]; ci < cut[si + 1]; ci++) secs[si].Add(Controls[ci]); }      // listes faites avant tout déplacement (les indices changent ensuite)
            for (int si = 0; si < 5; si++)
            {
                int top = 99999; foreach (Control cc in secs[si]) top = Math.Min(top, cc.Top); Panel pn = new Panel(); pn.SetBounds(0, 50, 620, 500); pn.BackColor = Color.Transparent; pns[si] = pn; Controls.Add(pn);
                foreach (Control cc in secs[si]) { cc.Top -= top - 8; pn.Controls.Add(cc); }
                int idx = si; Btn tb = new Btn(); tb.Text = tn[si]; tb.SetBounds(tx0, 10, 114, 32); tx0 += 118; tb.Click += delegate { ShowSec(idx); }; tabs[si] = tb; Controls.Add(tb);
            }
            ShowSec(0);
            Btn ok = new Btn(); ok.Text = "OK"; ok.Accent = T.Green; ok.SetBounds(400, 566, 100, 30); ok.Click += delegate { Save(); }; Controls.Add(ok);
            Btn ca = new Btn(); ca.Text = "Annuler"; ca.SetBounds(510, 566, 100, 30); ca.Click += delegate { DialogResult = DialogResult.Cancel; Close(); }; Controls.Add(ca);
        }
        // essais : capture des cinq onglets (--srvshot=préfixe)
        public static void Shot(string prefix)
        {
            using (ServerDlg d = new ServerDlg())
            {
                d.StartPosition = FormStartPosition.CenterScreen; d.Show();
                for (int i = 0; i < 5; i++) { d.ShowSec(i); Application.DoEvents(); using (Bitmap b = new Bitmap(d.Width, d.Height)) { d.DrawToBitmap(b, new Rectangle(0, 0, b.Width, b.Height)); b.Save(prefix + i + ".png", System.Drawing.Imaging.ImageFormat.Png); } }
            }
        }
        public void TestSec(int n) { ShowSec(n); Application.DoEvents(); }      // essais : capture d'un onglet
        void ShowSec(int n) { for (int i = 0; i < pns.Length; i++) { pns[i].Visible = i == n; tabs[i].Checked = i == n; tabs[i].Invalidate(); } }
        List<string[]> keys = new List<string[]>();
        static List<string[]> AllRadiosFallback() { return AllRadiosList(); }
        static List<string[]> AllRadiosList() { List<string[]> l = new List<string[]>(); foreach (RadioDef r in Radios.All()) l.Add(new string[] { r.Key, CmdServer.ModelName(r) }); return l; }
        void Save()
        {
            int port, port2; if (!int.TryParse(tbPort.Text.Trim(), out port) || port < 1024 || port > 65535) { MessageBox.Show(this, "Port TCP invalide (1024 à 65535).", "Serveur de commande"); return; }
            if (!int.TryParse(tb2.Text.Trim(), out port2) || port2 < 1024 || port2 > 65535) { MessageBox.Show(this, "Port TCP du second serveur invalide (1024 à 65535).", "Serveur de commande"); return; }
            if (ch2.Checked && port2 == port) { MessageBox.Show(this, "Les deux serveurs doivent avoir des ports différents.", "Serveur de commande"); return; }
            if (ch2.Checked && cb2.SelectedIndex < 0) { MessageBox.Show(this, "Choisissez le poste du second serveur.", "Serveur de commande"); return; }
            if (cb1.SelectedIndex >= 0 && cb1.SelectedIndex < keys1.Count) { string k1 = keys1[cb1.SelectedIndex][0]; if (ch2.Checked && cb2.SelectedIndex >= 0 && cb2.SelectedIndex < keys.Count && keys[cb2.SelectedIndex][0] == k1) { MessageBox.Show(this, "Les deux serveurs doivent piloter des postes différents.", "Serveur de commande"); return; } Cfg.Set("srv.radio", k1); }
            int rport; if (!int.TryParse(tbRemPort.Text.Trim(), out rport) || rport < 1024 || rport > 65535) { MessageBox.Show(this, "Port TCP de la télécommande invalide (1024 à 65535).", "Serveur de commande"); return; }
            if (chRem.Checked && tbRemPw.Text.Trim().Length < 6) { MessageBox.Show(this, "Télécommande Android : choisissez un mot de passe d'au moins 6 caractères.", "Serveur de commande"); return; }
            int tport; if (!int.TryParse(tbTlsPort.Text.Trim(), out tport) || tport < 1024 || tport > 65535 || tport == rport) { MessageBox.Show(this, "Port TLS invalide (1024 à 65535, différent du port en clair).", "Serveur de commande"); return; }
            int tciPort; if (!int.TryParse(tbTci.Text.Trim(), out tciPort) || tciPort < 1024 || tciPort > 65535) { ShowSec(4); MessageBox.Show(this, "Port TCP du serveur TCI invalide (1024 à 65535).", "Serveur de commande"); return; }
            if (chTci.Checked && (tciPort == port || tciPort == port2 || tciPort == rport || tciPort == tport)) { ShowSec(4); MessageBox.Show(this, "Le port du serveur TCI doit être différent des autres ports du serveur de commande.", "Serveur de commande"); return; }
            Cfg.SetBool("tci.on", chTci.Checked); Cfg.SetInt("tci.port", tciPort); Cfg.SetBool("tci.net", chTciNet.Checked); Cfg.SetBool("tci.tune", chTciTune.Checked); Cfg.SetBool("tci.ptt", chTciPtt.Checked); Cfg.SetBool("tci.power", chTciPow.Checked); Cfg.SetBool("tci.volume", chTciVol.Checked); Cfg.SetBool("tci.rx", chTciRx.Checked); Cfg.SetBool("tci.tx", chTciTx.Checked);
            Cfg.SetBool("remote.tls", chTls.Checked); Cfg.SetInt("remote.tlsport", tport); Cfg.SetBool("remote.tlsonly", chTlsOnly.Checked); Cfg.Set("remote.user", tbRemUser.Text.Trim());
            Cfg.SetBool("remote.on", chRem.Checked); Cfg.SetInt("remote.port", rport); Cfg.Set("remote.pw", tbRemPw.Text.Trim());
            if (tbNoHost.Text.Trim() != Cfg.Get("noip.host", "") || cbSvc.SelectedIndex != NoIp.Svc) Cfg.Remove("noip.ip");      // autre nom ou autre service : il ne connaît pas encore l'adresse de ce PC
            Cfg.SetInt("noip.svc", Math.Max(0, cbSvc.SelectedIndex)); Cfg.SetBool("noip.on", chNoip.Checked); Cfg.Set("noip.host", tbNoHost.Text.Trim()); Cfg.Set("noip.user", tbNoUser.Text.Trim()); Cfg.Set("noip.pw", tbNoPw.Text.Trim());
            Cfg.SetBool("srv.on", chOn.Checked); Cfg.SetBool("dde.on", chDde.Checked); Cfg.SetInt("srv.port", port); Cfg.SetBool("srv.net", chNet.Checked); Cfg.SetBool("srv.ext", chExt.Checked);
            Cfg.SetBool("srv2.on", ch2.Checked); Cfg.SetInt("srv2.port", port2); if (cb2.SelectedIndex >= 0 && cb2.SelectedIndex < keys.Count) Cfg.Set("srv2.radio", keys[cb2.SelectedIndex][0]); Cfg.Save(); DialogResult = DialogResult.OK; Close();
        }
    }
}
