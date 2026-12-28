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
        // vue config : ses boutons et le reste du bandeau ; les éléments du poste s'y déplacent à la souris
        List<NavStop> INavFace.NavStops() { List<NavStop> l = new List<NavStop>(); if (!HW.Edit) { if (IcShown) ic.NavStops(l, rig); else NavCtl.Add(l, rig, widgets); Readings(l); } HeadStops(l); return l; }
        // ce qui se lit sans se régler (2.48) : l'image du bandscope et les mesures, montrées sur le premier vumètre
        void Readings(List<NavStop> l)
        {
            Control box = IcShown ? ic.NavMeter : null; if (!IcShown) foreach (HW w in widgets) { if (!Desk.Shown(w)) continue; HScope s = w as HScope; if (s != null) l.Add(s.Nav()); else if (box == null && (w is HMeter || w is HBigMeter)) box = w; } if (box == null || !Desk.Shown(box)) return;
            NavItem m = new NavItem("r:" + cur.Key + ":mesures", box, "mesures", VoiceWatch.Measures, delegate { return null; }); m.Radio = true; l.Add(m);
        }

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
        NavItem NavOpen(string key, Btn b, string name, Func<string> now = null) { NavItem n = new NavItem("h:" + key, b, name, now, delegate(int d) { if (d < 0) return "appuyez sur plus pour l'utiliser"; BeginInvoke(new Action(delegate { b.LastButton = MouseButtons.Left; InvokeOnClick(b, EventArgs.Empty); })); return "fenêtre ouverte"; }); n.Opens = key != "amp"; n.Late = !n.Opens; return n; }      // l'ampli ne se commande pas à la voix : « aller sur l'ampli » choisit la touche, + ouvre sa fenêtre
        static readonly string[] IfaceSaid = { "port com", "cat sur T C P", "poste virtuel", "T C I", "réseau Kenwood", "réseau Icom" };      // mêmes numéros que IfaceAll
        // zone de saisie du bandeau : elle prend le clavier quand on y arrive ; + et − font un pas sur un nombre
        NavItem NavEntry(string key, TextBox t, string name, string writes, Func<string, string> say, Func<int, string> step) { NavItem n = new NavItem("h:" + key, t, name, delegate { string s = t.Text.Trim(); return s.Length == 0 ? "vide" : say(s); }, delegate(int d) { string no = step(d); if (no == null) t.SelectAll(); return no; }); n.Writes = writes; n.Sort = "saisie"; return n; }
        static string NavStep(TextBox t, int d, int lo, int hi, bool hex)
        {
            int v; if (!int.TryParse(t.Text.Trim(), hex ? System.Globalization.NumberStyles.HexNumber : System.Globalization.NumberStyles.Integer, null, out v)) return "tapez la valeur au clavier"; v += d; if (v >= lo && v <= hi) t.Text = v.ToString(hex ? "X2" : "0"); return null;
        }
        // bouton de la vue config
        NavItem NavPush(string key, Btn b, string name) { NavItem n = new NavItem("h:" + key, b, name, delegate { return b.Enabled ? null : "indisponible"; }, delegate(int d) { if (d < 0) return FormStop.Use; if (!b.Enabled) return "indisponible"; BeginInvoke(new Action(b.NavPress)); return "fait"; }); n.Late = true; n.Sort = "bouton"; return n; }
        NavItem NavSplit(string key, Btn b, int mode, string name) { return new NavItem("h:" + key, b, name, delegate { return split == mode ? "marche" : "arrêt"; }, delegate(int d) { if (split == mode != d > 0) SetSplit(d > 0 ? mode : 0); return null; }); }
        // case d'un poste, touche Menu : la retirer du bandeau, au second appui
        RadioDef unpin; int unpinAt;
        string NavUnpin(RadioDef d)
        {
            int now = Environment.TickCount; if (unpin != d || unchecked(now - unpinAt) > 7000) { unpin = d; unpinAt = now; return "appuyez encore sur la touche menu pour retirer cette case"; }
            unpin = null; UnpinTick(d); return ticks.Exists(delegate(Btn b) { return b.Tag == d; }) ? "cette case reste tant que le poste est ouvert" : "case retirée";
        }

        int navRadio = -1; System.Windows.Forms.Timer navOpen;      // poste choisi dans la liste, ouvert une seconde après le dernier appui : on traverse la liste sans ouvrir chaque poste
        string NavPick(int d)
        {
            int i = Math.Max(0, Math.Min(radios.Count - 1, (navRadio >= 0 ? navRadio : cbRadio.SelectedIndex) + d)); navRadio = i;
            if (navOpen == null) { navOpen = new System.Windows.Forms.Timer(); navOpen.Interval = 1300; navOpen.Tick += delegate { navOpen.Stop(); int j = navRadio; navRadio = -1; if (j >= 0 && j != cbRadio.SelectedIndex) cbRadio.SelectedIndex = j; }; } navOpen.Stop(); navOpen.Start(); return null;
        }
        void HeadStops(List<NavStop> l)
        {
            List<NavStop> h = new List<NavStop>(); NavItem p = new NavItem("h:radio", cbRadio, "poste", delegate { int i = navRadio >= 0 ? navRadio : cbRadio.SelectedIndex; return i >= 0 && i < radios.Count ? VoiceText.RadioName(radios[i]) : null; }, NavPick); p.Rep = true; h.Add(p);
            // vue : le passage en vue config pose une question, le retour aussi si des modifications ne sont pas enregistrées
            NavItem vw = new NavItem("h:view", cbView, "vue", delegate { return cbView.SelectedIndex == 1 ? "configuration" : "normale"; }, delegate(int d) { int i = cbView.SelectedIndex + d; if (i < 0 || i > 1) return null; BeginInvoke(new Action(delegate { cbView.SelectedIndex = i; })); return d > 0 ? "" : "normale"; }); vw.Late = true; h.Add(vw);
            h.Add(NavPush("add", btnAdd, "ajouter un élément")); h.Add(NavPush("ok", btnOk, "valider")); h.Add(NavPush("undo", btnUndo, "retour arrière")); h.Add(NavPush("redo", btnRedo, "retour avant")); h.Add(NavPush("reset", btnReset, "réinitialiser")); h.Add(NavPush("align", btnAlign, "aligner")); h.Add(NavPush("smeter", btnSMeter, "S mètre à aiguille")); h.Add(NavPush("rot", btnRot, "pivoter")); h.Add(NavPush("edithelp", btnEditHelp, "aide de la vue config"));
            h.Add(NavSplit("side", btnSplitV, 1, "postes côte à côte")); h.Add(NavSplit("stack", btnSplitH, 2, "postes l'un sous l'autre"));
            foreach (Btn b in ticks)
            {
                RadioDef d = b.Tag as RadioDef; if (d == null) continue; Func<Sess> of = delegate { return sess.Find(delegate(Sess q) { return q.Def == d; }); };
                NavItem tk = new NavItem("h:tick:" + d.Key, b, VoiceText.RadioName(d), delegate { Sess s = of(); return s != null && s == act ? "affiché" : s != null && SessConn(s) ? "connecté" : "déconnecté"; }, delegate(int q) { if (q > 0) OpenRadio(d); return null; }); tk.Side = delegate { return NavUnpin(d); }; h.Add(tk);
            }
            h.Add(NavOpen("monitor", btnMon, "moniteur cat")); h.Add(NavOpen("help", btnHelp, "aide")); h.Add(NavOpen("alerts", btnAlert, "alertes")); h.Add(NavOpen("options", btnOpt, "paramètres")); h.Add(NavOpen("export", btnExp, "import et export des réglages"));
            NavItem ck = new NavItem("h:clock", lbClock, "heure", delegate { return VoiceWatch.Answer("v-heure").TrimEnd('.'); }, delegate { return null; }); ck.Always = true; h.Add(ck); if (lbStatus.Text.Trim().Length > 0) { NavItem st = new NavItem("h:status", lbStatus, "état", delegate { return VoiceNames.Loc(System.Text.RegularExpressions.Regex.Replace(lbStatus.Text, @"\s+\d+ trames/s", "")); }, delegate { return null; }); st.Always = true; st.Side = delegate { StatusMenu(lbStatus.PointToScreen(new System.Drawing.Point(8, lbStatus.Height))); return ""; }; h.Add(st); }
            NavItem li = NavList("iface", cbIface, "liaison", delegate { int i = IfaceIdx; return i >= 0 && i < IfaceSaid.Length ? IfaceSaid[i] : null; }); li.Side = delegate { return IfaceRight() ? "" : null; }; h.Add(li); h.Add(NavList("port", cbPort, "port", null)); h.Add(NavEntry("host", tbHost, "adresse", "-", delegate(string s) { return VoiceNames.Say(s, "adresse"); }, delegate { return "tapez la valeur au clavier"; })); NavItem tp = NavEntry("tcpport", tbPort, "port réseau", "", delegate(string s) { return VoiceNames.Say(s, "port"); }, delegate(int d) { return NavStep(tbPort, d, 1, 65535, false); }); tp.Rep = true; h.Add(tp);
            h.Add(NavList("baud", cbBaud, "vitesse du port", null)); h.Add(NavList("stop", cbStop, "bits d'arrêt", null)); h.Add(NavCheck("rts", chkRts, "R T S")); h.Add(NavCheck("dtr", chkDtr, "D T R")); h.Add(NavEntry("civ", tbCiv, "adresse C I V", "", VoiceNames.Spell, delegate(int d) { return NavStep(tbCiv, d, 1, 0xDF, true); })); h.Add(NavOpen("kns", btnKns, "réglages du réseau")); h.Add(NavOpen("server", btnSrv, "serveur")); NavItem lg = NavOpen("log", btnLog, "journal de trafic"); lg.Always = true; h.Add(lg);
            h.Add(NavOpen("share", btnShare, "partage du poste")); NavItem am = NavOpen("amp", btnAmp, "ampli", delegate { return AmpVoice.Brief(cur != null ? cur.Key : ""); }); am.Side = delegate { ManageAmp(); return ""; }; h.Add(am);
            NavItem lk = new NavItem("h:lock", btnLock, "verrouillage du programme", delegate { return AppLocked ? "marche" : "arrêt"; }, delegate(int d) { if (AppLocked != d > 0) ToggleAppLock(); return null; }); lk.Always = true; h.Add(lk);
            NavItem co; h.Add(co = new NavItem("h:connect", btnConnect, "connexion", delegate { return !SessConn(act) ? "déconnecté" : (IcShown ? ic.LinkOk : rig.Connected) ? "connecté" : "le poste n'a pas répondu"; }, delegate(int d)
            {
                if (SessConn(act) == d > 0) return null; BeginInvoke(new Action(ToggleConnect)); return d > 0 ? "connexion en cours" : "déconnecté";
            })); co.Side = delegate { return cur == null ? null : FlipAuto() ? "automatique, marche" : "automatique, arrêt"; };
            foreach (NavStop s in h) if (s.Box != null && Desk.Shown(s.Box)) l.Add(s);
        }
    }
}
