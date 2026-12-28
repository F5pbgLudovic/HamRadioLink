using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Navigation vocale (VoiceNav) : ce que la touche Tab parcourt dans la fenêtre principale. D'abord la face du poste, puis le bandeau, « Connecter » en dernier.
    public partial class MainForm : INavFace
    {
        Control INavFace.NavStage { get { return stage; } }
        Rig INavFace.NavRig { get { return rig; } }
        static Control Focused(ContainerControl c) { Control a = c.ActiveControl; ContainerControl d = a as ContainerControl; return d != null ? Focused(d) ?? a : a; }
        bool INavFace.NavTyping(bool tab) { Control a = Focused(this); ComboBox b = a as ComboBox; return a is KeyBox || (b != null && (b.DroppedDown || (!tab && b.DropDownStyle != ComboBoxStyle.DropDownList))) || (!tab && a is TextBox); }
        bool INavFace.NavTaken(Keys k) { return cur != null && Shortcuts.Find(k, cur) != null; }
        void INavFace.NavFocus() { if (IcShown) { ActiveControl = ic; ic.ActiveControl = null; } else ActiveControl = null; }      // l'IC-7760 garde le clavier : ses touches F1 à F4 et ses flèches passent par sa propre fenêtre
        List<NavStop> INavFace.NavStops() { List<NavStop> l = new List<NavStop>(); if (IcShown) ic.NavStops(l, rig); else NavCtl.Add(l, rig, widgets); HeadStops(l); return l; }

        // « aller sur… » dit devant une autre fenêtre : celle-ci passe devant, même fermée ou réduite ; la réponse dit déjà où l'on arrive
        string INavFace.NavShow()
        {
            if (!Visible) BringBack(); if (!Desk.Enabled(Handle)) return "fermez d'abord la fenêtre ouverte"; return Desk.Fore() == Handle || Desk.Front(Handle) ? null : "HamRadioLink n'a pas pu passer devant l'autre fenêtre";
        }
        List<NavStop> INavFace.NavMore()
        {
            List<NavStop> l = new List<NavStop>(); l.Add(new NavItem("w:main", null, "HamRadioLink", null, delegate { return null; })); if (VoiceCmd.Lang != "fr" || VoiceLang.Code != "fr") return l;      // pages des Paramètres : leurs titres n'existent qu'en français
            for (int i = 0; i < OptionsDlg.Spoken.Length; i++) { int p = i; NavItem n = new NavItem("o:" + i, null, "paramètres " + OptionsDlg.Spoken[i], null, delegate { BeginInvoke(new Action(delegate { ShowOptions(); optDlg.GoPage(p); })); return "fenêtre ouverte"; }); n.Opens = true; l.Add(n); } return l;
        }

        // liste déroulante : + et − passent d'un choix à l'autre, sans bouclage
        NavItem NavList(string key, ComboBox c, string name, Func<string> now)
        {
            NavItem n = new NavItem("h:" + key, c, name, now ?? delegate { return c.SelectedIndex < 0 ? "aucun" : VoiceText.Speak(c.Text); }, delegate(int d) { int i = c.SelectedIndex + d; if (i >= 0 && i < c.Items.Count) c.SelectedIndex = i; return null; }); n.Rep = c.Items.Count > 20; return n;
        }
        NavItem NavCheck(string key, CheckBox c, string name) { return new NavItem("h:" + key, c, name, delegate { return c.Checked ? "marche" : "arrêt"; }, delegate(int d) { if (c.Checked != d > 0) InvokeOnClick(c, EventArgs.Empty); return null; }); }
        // touche qui ouvre une fenêtre : ouverte à part, pour que la voix le dise même si la fenêtre attend une réponse
        NavItem NavOpen(string key, Btn b, string name) { NavItem n = new NavItem("h:" + key, b, name, null, delegate(int d) { if (d < 0) return "appuyez sur plus pour l'utiliser"; BeginInvoke(new Action(delegate { b.LastButton = MouseButtons.Left; InvokeOnClick(b, EventArgs.Empty); })); return "fenêtre ouverte"; }); n.Opens = key != "amp"; return n; }      // l'ampli ne se commande pas à la voix : « aller sur l'ampli » choisit la touche, + ouvre sa fenêtre
        static readonly string[] IfaceSaid = { "port com", "cat sur T C P", "poste virtuel", "T C I", "réseau Kenwood", "réseau Icom" };      // mêmes numéros que IfaceAll

        int navRadio = -1; System.Windows.Forms.Timer navOpen;      // poste choisi dans la liste, ouvert une seconde après le dernier appui : on traverse la liste sans ouvrir chaque poste
        string NavPick(int d)
        {
            int i = Math.Max(0, Math.Min(radios.Count - 1, (navRadio >= 0 ? navRadio : cbRadio.SelectedIndex) + d)); navRadio = i;
            if (navOpen == null) { navOpen = new System.Windows.Forms.Timer(); navOpen.Interval = 1300; navOpen.Tick += delegate { navOpen.Stop(); int j = navRadio; navRadio = -1; if (j >= 0 && j != cbRadio.SelectedIndex) cbRadio.SelectedIndex = j; }; } navOpen.Stop(); navOpen.Start(); return null;
        }
        void HeadStops(List<NavStop> l)
        {
            List<NavStop> h = new List<NavStop>(); NavItem p = new NavItem("h:radio", cbRadio, "poste", delegate { int i = navRadio >= 0 ? navRadio : cbRadio.SelectedIndex; return i >= 0 && i < radios.Count ? VoiceText.RadioName(radios[i]) : null; }, NavPick); p.Rep = true; h.Add(p);
            foreach (Btn b in ticks)
            {
                RadioDef d = b.Tag as RadioDef; if (d == null) continue; Func<Sess> of = delegate { return sess.Find(delegate(Sess q) { return q.Def == d; }); };
                h.Add(new NavItem("h:tick:" + d.Key, b, VoiceText.RadioName(d), delegate { Sess s = of(); return s != null && s == act ? "affiché" : s != null && SessConn(s) ? "connecté" : "déconnecté"; }, delegate(int q) { if (q > 0) OpenRadio(d); return null; }));
            }
            h.Add(NavOpen("monitor", btnMon, "moniteur cat")); h.Add(NavOpen("help", btnHelp, "aide")); h.Add(NavOpen("alerts", btnAlert, "alertes")); h.Add(NavOpen("options", btnOpt, "paramètres")); h.Add(NavOpen("export", btnExp, "import et export des réglages"));
            h.Add(NavList("iface", cbIface, "liaison", delegate { int i = IfaceIdx; return i >= 0 && i < IfaceSaid.Length ? IfaceSaid[i] : null; })); h.Add(NavList("port", cbPort, "port", null)); h.Add(NavList("baud", cbBaud, "vitesse du port", null)); h.Add(NavList("stop", cbStop, "bits d'arrêt", null));
            h.Add(NavCheck("rts", chkRts, "R T S")); h.Add(NavCheck("dtr", chkDtr, "D T R")); h.Add(NavOpen("kns", btnKns, "réglages du réseau")); h.Add(NavOpen("server", btnSrv, "serveur")); NavItem lg = NavOpen("log", btnLog, "journal de trafic"); lg.Always = true; h.Add(lg);
            h.Add(NavOpen("share", btnShare, "partage du poste")); h.Add(NavOpen("amp", btnAmp, "ampli"));
            NavItem lk = new NavItem("h:lock", btnLock, "verrouillage du programme", delegate { return AppLocked ? "marche" : "arrêt"; }, delegate(int d) { if (AppLocked != d > 0) ToggleAppLock(); return null; }); lk.Always = true; h.Add(lk);
            h.Add(new NavItem("h:connect", btnConnect, "connexion", delegate { return !SessConn(act) ? "déconnecté" : (IcShown ? ic.LinkOk : rig.Connected) ? "connecté" : "le poste n'a pas répondu"; }, delegate(int d)
            {
                if (SessConn(act) == d > 0) return null; BeginInvoke(new Action(ToggleConnect)); return d > 0 ? "connexion en cours" : "déconnecté";
            }));
            foreach (NavStop s in h) if (s.Box != null && Desk.Shown(s.Box)) l.Add(s);
        }
    }
}
