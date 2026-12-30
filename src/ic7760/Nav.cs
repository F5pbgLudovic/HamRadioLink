using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using NavItem = HamRadioLink.NavItem;
using NavStop = HamRadioLink.NavStop;
using VoiceText = HamRadioLink.VoiceText;

namespace HamRadioLink.IC7760
{
    // Navigation vocale (Tab, + et −) dans la fenêtre de l'IC-7760 : ses touches et ses potentiomètres, dans l'ordre où l'œil les lit. Une rangée (bandes, modes, filtres…) compte pour un seul arrêt.
    public partial class MainForm
    {
        // libellés propres à cette fenêtre ; les autres (NB, NR, AF, SQL…) sont ceux des faces de tous les postes
        static readonly Dictionary<string, string> navName = NavNames("M⇄S=échange principal secondaire,M=S=principal vers secondaire,RIT=R I T,XIT=X I T,RIT 0=R I T à zéro,TUNER=boîte d'accord,TUNE=lancer l'accord,ON=allumer le poste,OFF=éteindre le poste,SCOPE MAIN=bandscope,HOLD=bandscope figé,"
            + "AUTO=niveau automatique de la cascade,PICS=crêtes du bandscope,PLAN=plan de bande,RÉF −=référence moins,RÉF +=référence plus,−=zoom moins,+=zoom plus,VITESSE=vitesse C W,Bas=niveau bas de la cascade,Haut=niveau haut de la cascade,◀=canal mémoire moins,▶=canal mémoire plus,MÉM=rappel mémoire,ÉCRIRE=écrire la mémoire,"
            + "M→V=mémoire vers V F O,VFO=V F O,SCAN=balayage,IP+=I P plus,TPF=T P F,DIGI-SEL=digi sel,ANT RX I/O=antenne de réception,VERROU=verrou du cadran,SUIVI M/S=suivi principal secondaire,MONITEUR=monitoring,XFC=X F C,LARGEUR=largeur du filtre,PBT 1=P B T intérieur,PBT 2=P B T extérieur,PUISS.=puissance,"
            + "MICRO=gain micro,DRIVE=niveau d'attaque,VOX=gain du vox,DÉLAI BK=délai du break in,P.MAX=puissance maximale,ENVOYER=envoyer le texte C W,STOP CW=arrêt du message C W,ÉMISSION (PTT)=émission");
        static Dictionary<string, string> NavNames(string s) { Dictionary<string, string> d = new Dictionary<string, string>(); foreach (string p in s.Split(',')) { int i = p.IndexOf('=', 1); if (p.StartsWith("M=S=")) i = 3; d[p.Substring(0, i)] = p.Substring(i + 1); } return d; }
        static string NavName(string label, bool turn) { string n; if (!turn && label == "VOX") return "vox"; return navName.TryGetValue(label, out n) ? n : VoiceText.NameOf(label, turn); }
        static readonly Dictionary<string, string> navKnob = NavNames("RIT=décalage R I T,NB=niveau anti parasites,COMP=niveau du compresseur");      // potentiomètres qui portent le même libellé que leur touche
        static readonly Dictionary<string, string> navCycle = NavNames("16 02=préampli,11=atténuateur,16 12=A G C,16 32=filtre A P F,16 56=forme du filtre,16 57=largeur du notch,16 47=break in,16 58=largeur d'émission");
        // « ATT 12 » → « 12 », « SEMI BK-IN » → « semi » : le nom du réglage vient d'être dit
        static string NavValue(string label) { if (label.IndexOf('?') >= 0) return null; string s = Regex.Replace(label, @"^(PRE|ATT|AGC|APF|FIL|N|SSB|BK-IN|BAL\.|MOY|VITESSE|ANT)[ -]| BK-IN$", ""); return VoiceText.Speak(s.Replace("×", "").Replace("k", " kHz")); }

        class NavRow { public string Name; public Btn[] B; public Func<int> Cur; public Func<int, string> Said; public Func<int, int> Next; }      // Next : touche suivante quand la valeur actuelle n'est sur aucune touche (la plus proche au-dessus ou en dessous)
        static int NavNear(long[] v, int n, long now, int d) { int best = -1; for (int i = 0; i < n; i++) if (d > 0 ? v[i] > now && (best < 0 || v[i] < v[best]) : v[i] < now && (best < 0 || v[i] > v[best])) best = i; return best; }
        List<NavRow> NavRows()
        {
            List<NavRow> l = new List<NavRow>(); Func<Btn[], int> on = delegate(Btn[] b) { return Array.FindIndex(b, delegate(Btn x) { return x.Checked; }); };
            Action<string, Btn[], Func<int>, Func<int, string>> add = delegate(string n, Btn[] b, Func<int> cur, Func<int, string> said) { NavRow r = new NavRow(); r.Name = n; r.B = b; r.Cur = cur ?? delegate { return on(b); }; r.Said = said ?? delegate(int i) { return NavValue(b[i].Text); }; l.Add(r); };
            List<Btn> md = new List<Btn>(modeBtn.Values), sp = new List<Btn>(); foreach (long s in ScopeView.Spans) sp.Add(sBtn["s" + s]);
            add("mode", md.ToArray(), null, delegate(int i) { return VoiceText.Speak(md[i].Text); }); add("filtre", new Btn[] { filBtn[1], filBtn[2], filBtn[3] }, null, delegate(int i) { return (i + 1).ToString(); });
            add("bande", bandBtn, BandLit, delegate(int i) { string b = VoiceText.Band(BandFreq[i]); return b.Length > 0 ? b : "W W V"; }); l[l.Count - 1].Next = delegate(int d) { return NavNear(BandFreq, BandFreq.Length - 1, rig.Rx[Rx].Freq, d); };
            add("préréglage de largeur", wiBtn, delegate { return Array.IndexOf(WidthSet, (long)rig.Rx[Rx].Width); }, delegate(int i) { return VoiceText.Speak(WidthSet[i] < 1000 ? WidthSet[i] + " Hz" : (WidthSet[i] / 1000.0).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " kHz"); });
            l[l.Count - 1].Next = delegate(int d) { return NavNear(WidthSet, WidthSet.Length, rig.Rx[Rx].Width, d); }; Func<long> watts = delegate { return kPow.Value * 200 / 255; };
            add("préréglage de puissance", pwBtn, delegate { return Array.IndexOf(PowerSet, watts()); }, delegate(int i) { return VoiceText.Speak(PowerSet[i] + " W"); }); l[l.Count - 1].Next = delegate(int d) { return NavNear(PowerSet, PowerSet.Length, watts(), d); };
            add("bandscope", new Btn[] { bScMain, bScSub, bScDualV, bScDualH }, delegate { return layoutMode; }, delegate(int i) { return new string[] { "principal", "secondaire", "double, l'un sous l'autre", "double, côte à côte" }[i]; });
            add("affichage du bandscope", new Btn[] { sBtn["m0"], sBtn["m1"], sBtn["m2"], sBtn["m3"] }, null, delegate(int i) { return new string[] { "centré", "fixe", "défilement centré", "défilement fixe" }[i]; });
            add("étendue du bandscope", sp.ToArray(), null, delegate(int i) { return VoiceText.Speak((ScopeView.Spans[i] / 1000.0).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " kHz"); }); return l;
        }
        void NavWalk(Control c, List<Control> o) { foreach (Control x in c.Controls) if (Desk.Shown(x)) { if (x is Btn || x is Knob || x is FreqDisplay || x is ScopeView || (x != null && (x == tbCw || x == tbCall))) o.Add(x); else NavWalk(x, o); } }
        public Control NavMeter { get { return analog != null && analog.Visible ? (Control)analog : mS0; } }      // le vumètre sur lequel la voix montre les mesures

        public void NavStops(List<NavStop> o, HamRadioLink.Rig mirror)
        {
            Dictionary<Btn, NavRow> rows = new Dictionary<Btn, NavRow>(); foreach (NavRow r in NavRows()) foreach (Btn b in r.B) rows[b] = r;
            List<Control> all = new List<Control>(); NavWalk(stage, all); foreach (Control c in new Control[] { cbStep, cbPal }) if (Desk.Shown(c)) all.Add(c);
            // zone = le panneau qui contient la touche ; de haut en bas puis de gauche à droite, comme dans une zone
            Dictionary<Control, List<Control>> zones = new Dictionary<Control, List<Control>>(); List<Control> heads = new List<Control>(); foreach (Control c in all) { List<Control> l; if (!zones.TryGetValue(c.Parent, out l)) { l = new List<Control>(); zones[c.Parent] = l; heads.Add(c.Parent); } l.Add(c); }
            Converter<Control, Rectangle> box = delegate(Control c) { return stage.RectangleToClient(c.RectangleToScreen(c.ClientRectangle)); }; HashSet<object> seen = new HashSet<object>(); HashSet<string> keys = new HashSet<string>(); float tol = 20 * T.Scale;
            foreach (Control z in HamRadioLink.NavOrder.Rows(heads, box, tol)) foreach (Control c in HamRadioLink.NavOrder.Rows(zones[z], box, tol))
            {
                Btn b = c as Btn; NavRow r; NavItem n = b != null && rows.TryGetValue(b, out r) ? (seen.Add(r) ? NavOf(r) : null) : b != null ? NavOf(b) : c is Knob ? NavOf((Knob)c) : c is FreqDisplay ? NavOf((FreqDisplay)c) : c is ScopeView ? NavOf((ScopeView)c) : c is TextBox ? NavOf((TextBox)c) : NavOf((ComboBox)c);
                if (n == null) continue; string k = n.Key; for (int i = 2; !keys.Add(k); i++) k = n.Key + "#" + i; n.Key = k; n.Radio = !(c is ComboBox || c is TextBox) || c == cbStep; o.Add(n);
            }
        }
        static void NavClick(Btn b) { b.PerformNav(); }
        NavItem NavOf(NavRow r)
        {
            int at = Math.Max(0, Math.Min(r.B.Length - 1, r.Cur())); NavItem n = new NavItem("7760:" + r.Name, r.B[at], r.Name, delegate { int i = r.Cur(); return i >= 0 && i < r.B.Length ? r.Said(i) : null; }, delegate(int d)
            {
                int i = r.Cur(), j = i >= 0 ? i + d : r.Next != null ? r.Next(d) : d > 0 ? 0 : r.B.Length - 1; while (j >= 0 && j < r.B.Length && (r.B[j].IsLocked || !r.B[j].Enabled)) j += d; if (j < 0 || j >= r.B.Length) return null; NavClick(r.B[j]); return r.Said(j);
            }); n.Side = delegate { int i = r.Cur(); if (i < 0 || i >= r.B.Length || !r.B[i].LockOnRight) return null; r.B[i].Locked = !r.B[i].Locked; return r.Said(i) + ", " + HamRadioLink.HW.LockSaid(r.B[i].Locked); }; return n;
        }
        const string NavAgain = "appuyez encore sur plus pour émettre";
        NavItem NavOf(Btn b)
        {
            string label = b.NavLabel ?? b.Text, said = b.NavLabel != null && !navName.ContainsKey(label) ? label : NavName(label, false); bool ptt = b == btnPtt; NavItem n;
            if (b.NavStep != null) { string name; if (!navCycle.TryGetValue(label, out name)) name = label; n = new NavItem("7760:" + label, b, name, delegate { return b.NavSaid != null ? b.NavSaid() : NavValue(b.Text); }, delegate(int d) { b.NavStep(d); return null; }); }      // plusieurs états : le libellé donne la valeur
            else if (b.Led && !ptt) n = new NavItem("7760:" + label, b, said, delegate { return b.Checked ? "marche" : "arrêt"; }, delegate(int d) { if (b.Checked != d > 0) { NavClick(b); return d > 0 ? "marche" : "arrêt"; } return null; });
            else if (ptt) n = new NavItem("7760:ptt", b, "émission", delegate { return rig.Ptt ? "marche" : "arrêt"; }, delegate(int d) { if (rig.Ptt != d > 0) NavClick(b); return d > 0 ? "émission" : "réception"; });
            else n = new NavItem("7760:" + label, b, said, null, delegate(int d) { if (d < 0) return "appuyez sur plus pour l'utiliser"; if (label == "OFF") { rig.PowerOff(); return "envoyé"; } if (b.NavOpens) { BeginInvoke(new Action(delegate { NavClick(b); })); return "fenêtre ouverte"; } NavClick(b); return "envoyé"; });
            n.Lock = delegate { return b.IsLocked || !b.Enabled; }; if (label == "OFF") n.Warn = delegate(int d) { return d > 0 ? "appuyez encore sur plus pour éteindre le poste" : null; }; else if (ptt || b.NavSends) n.Warn = delegate(int d) { return d > 0 && !(ptt && rig.Ptt) ? NavAgain : null; };
            else if (label == "VOX") n.Warn = delegate(int d) { return d > 0 && !b.Checked && !HamRadioLink.Voice.Headset ? "au haut-parleur la voix se tait quand le vox écoute le micro, appuyez encore sur plus" : null; };
            n.Side = delegate { if (b.RightMenu != null && !(b.ShiftLock && b.IsLocked)) { b.RightMenu(new Point(b.Width / 2, b.Height / 2)); return ""; } if (!b.LockOnRight) return null; b.Locked = !b.Locked; return HamRadioLink.HW.LockSaid(b.Locked); };
            return n;
        }
        NavItem NavOf(Knob k)
        {
            string name; if (!navKnob.TryGetValue(k.Label, out name)) name = NavName(k.Label, true);
            NavItem n = new NavItem("7760:k:" + k.Label, k, name, delegate { string s = k.Fmt != null ? k.Fmt(k.Value) : k.Value.ToString(); return VoiceText.Speak(Regex.Replace(s.StartsWith("+") ? s.Substring(1) : s, @"(?<=\d)k$", " kHz").Replace(" d", " points")); }, delegate(int d) { k.Notch(d); return null; });
            n.Rep = true; n.Lock = delegate { return k.Locked; }; n.Side = delegate { if (k.RightMenu != null) { k.RightMenu(new Point(k.Width / 2, k.Height / 2)); return ""; } k.Locked = !k.Locked; return HamRadioLink.HW.LockSaid(k.Locked); }; return n;
        }
        NavItem NavOf(FreqDisplay f)
        {
            int rx = f == fdMain ? 0 : 1; NavItem n = new NavItem("7760:f" + rx, f, rx == 0 ? "fréquence" : "fréquence secondaire", delegate { return VoiceText.Freq(rig.Rx[rx].Freq); }, delegate(int d)
            {
                long a = rig.Rx[rx].Freq, b = a + d * views[rx].StepHz(); if (a <= 0) return "fréquence du poste inconnue"; if (b < 30000 || b > 60000000) return "fréquence hors des limites du poste"; rig.SetFreq(rx, b); return VoiceText.Freq(b);
            }); n.Rep = true; n.Side = delegate { f.AskFreq(); return ""; }; return n;
        }
        NavItem NavOf(ScopeView v)
        {
            return new NavItem("7760:image", v, v.IsSub ? "image du bandscope secondaire" : "image du bandscope", delegate { long a, b; return v.Range(out a, out b) ? VoiceText.Freq(a) + " à " + VoiceText.Freq(b) : "pas d'image"; }, delegate(int d) { v.Zoom(d); return null; });
        }
        // texte C W (Entrée l'envoie, au second appui) et indicatif mis dans les messages F1 à F4
        NavItem NavOf(TextBox t)
        {
            bool cw = t == tbCw; NavItem n = new NavItem(cw ? "7760:texte" : "7760:indicatif", t, cw ? "texte C W" : "votre indicatif", delegate { string s = t.Text.Trim(); return s.Length == 0 ? "vide" : cw ? HamRadioLink.VoiceNames.Say(s, "") : HamRadioLink.VoiceNames.Spell(s); }, delegate { return "tapez la valeur au clavier"; }); n.Writes = cw ? "+-" : ""; n.Sort = "saisie"; return n;
        }
        NavItem NavOf(ComboBox c)
        {
            bool step = c == cbStep; return new NavItem(step ? "7760:pas" : "7760:palette", c, step ? "pas" : "couleurs de la cascade", delegate { return step ? VoiceText.Speak(c.Text) : (c.SelectedIndex + 1).ToString(); }, delegate(int d) { int i = c.SelectedIndex + d; if (i < 0 || i >= c.Items.Count) return null; c.SelectedIndex = i; if (step) rig.Write(0, "10", i); return null; });
        }
    }
}
