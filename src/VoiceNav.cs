using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Voix, au clavier (2.41) : dans la fenêtre principale, Tab passe d'une touche visible à la suivante et dit son nom et son état ; + et − la règlent, la nouvelle valeur est dite.
    // Chaque appui agit tout de suite, même pendant que la voix parle : la phrase en cours s'arrête et seule la dernière valeur est dite.
    // Un arrêt = une touche, un potentiomètre ou une rangée de touches (bandes, modes) ; un cadre jaune le montre à l'écran.
    public abstract class NavStop
    {
        public string Key = ""; public Control Box;
        public abstract string Name { get; }                                  // français, comme tout ce que dit la voix (VoiceLang traduit au moment de parler)
        public virtual string State { get { return null; } }                  // valeur actuelle en mots ; null = rien à dire
        public virtual bool Locked { get { return false; } }
        public virtual bool Held { get { return false; } }                    // + ou − tenu : un pas à chaque répétition du clavier
        public virtual bool OnRig { get { return false; } }                   // réglage du poste : sans effet tant qu'il n'est pas connecté
        public virtual bool Tells { get { return true; } }                    // sa valeur est dite ici ; faux = simple action, dont le suivi du poste annonce l'effet (nouvelle fréquence, nouveau mode…)
        public virtual bool Free { get { return false; } }                    // répond aussi quand le programme est verrouillé
        public virtual bool Window { get { return false; } }                  // ouvre une fenêtre : « aller sur… » l'ouvre tout de suite au lieu de seulement choisir la touche
        public virtual string Care(int dir) { return null; }                  // émission, extinction : ce qui est dit au premier appui ; seul un second appui agit
        public abstract string Turn(int dir);                                 // fait un pas (+1 ou −1) ; phrase à dire à la place de la valeur, ou null
        public virtual Func<string> Check() { return null; }                  // après le dernier appui, hors du fil de l'affichage : phrase à dire si le poste n'a pas suivi
    }

    // arrêt décrit sur place : touches du bandeau, touches de l'IC-7760
    public class NavItem : NavStop
    {
        readonly string name; readonly Func<string> now; readonly Func<int, string> act; public Func<int, string> Warn; public Func<bool> Lock; public bool Rep, Radio, Always, Opens;
        public NavItem(string key, Control box, string name, Func<string> now, Func<int, string> act) { Key = key; Box = box; this.name = name; this.now = now; this.act = act; }
        public override string Name { get { return name; } }
        public override string State { get { return now != null ? now() : null; } }
        public override bool Locked { get { return Lock != null && Lock(); } }
        public override bool Held { get { return Rep; } }
        public override bool OnRig { get { return Radio; } }
        public override bool Tells { get { return now != null; } }
        public override bool Free { get { return Always; } }
        public override bool Window { get { return Opens; } }
        public override string Care(int dir) { return Warn != null ? Warn(dir) : null; }
        public override string Turn(int dir) { return act(dir); }
    }

    // réglage du poste affiché sur sa face : w = élément montré, c = commande qu'il règle (la sienne, ou celle qu'il double)
    public class NavCtl : NavStop
    {
        readonly HW w; readonly Rig r; readonly Ctl c; readonly HW own;      // own : élément d'origine de la commande, qui porte son verrou
        readonly Item one; HW less;                                         // one : rangée de messages ou de sauts, un arrêt par choix ; less : touche ▼ de la même paire, faite par −
        NavCtl(HW w, Rig r, Ctl c, HW own, Item one = null) { this.w = w; this.r = r; this.c = c; this.own = own; this.one = one; Key = "r:" + r.Def.Key + ":" + c.Id + (one != null ? ":" + one.Code : ""); Box = w; }
        internal Ctl C { get { return c; } } internal Item One { get { return one; } }
        // rangées dont chaque choix fait quelque chose tout de suite (lire un message, sauter de 100 kHz) : passer de l'un à l'autre avec + les lancerait tous
        static bool Each(Ctl c) { return c.K == Kind.Choice && c.Share.Length == 0 && (c.Id == "vmem" || c.Id == "dvr" || c.Id == "keyer" || c.Id.StartsWith("jump")); }
        // touches ▲ et ▼ : un seul arrêt, + pour l'une et − pour l'autre
        static readonly string[] Pairs = "bu,bd,bu1,bd1,bandup,banddn,chu,chd,mchu,mchd,mup,mdn,up,dn,up10,dn10,up500,dn500,rup,rdn,scanu,scand,wf_zin,wf_zout,k_bandp,k_bandm,k_modep,k_modem".Split(',');

        // ------------------------------------------------------------ quels éléments
        static void Add(Rig r, List<Ctl> l, string id) { Ctl c = string.IsNullOrEmpty(id) ? null : r.Def.Find(id); if (c != null && !l.Contains(c)) l.Add(c); }
        static List<Ctl> Of(Rig r, HW w)
        {
            Ctl d = w.Def; List<Ctl> l = new List<Ctl>(); string s = d.Ref == "b" ? "b" : "";
            switch (d.K)
            {
                case Kind.Toggle: case Kind.Choice: case Kind.Action: case Kind.Freq: l.Add(d); break;
                case Kind.Knob: Add(r, l, d.Share); if (l.Count == 0) l.Add(d); Add(r, l, d.Outer); break;      // double bouton : la commande du centre (rangée sous son vrai nom), puis celle de l'anneau
                case Kind.Slide: Add(r, l, d.Share); break;
                case Kind.F9:      // face F9PK : un seul élément dessiné, plusieurs réglages
                    switch (d.Fn)
                    {
                        case "sel": Add(r, l, F9U.B(r) && d.Outer.Length > 0 ? d.Outer : d.Share); break;
                        case "rot": Add(r, l, d.Share); break;
                        case "keys": Add(r, l, "band"); break;
                        case "modes": Add(r, l, F9U.B(r) && r.Def.Find("md1") != null ? "md1" : "md0"); break;
                        case "vfd": Add(r, l, "fa"); Add(r, l, "fb"); break;
                        case "panel": Add(r, l, "vs"); Add(r, l, "split"); break;
                        case "clar": Add(r, l, "clarrx"); Add(r, l, "clartx"); break;
                        case "fn": foreach (string id in new string[] { "shift" + s, "width" + s, "cont" + s, "contf" + s, "notch" + s, "notchf" + s, s == "b" ? "vrfs" : "vrf", "vrfpos" + s, "dnr" + s, "dnf" + s }) Add(r, l, id); break;
                    }
                    break;
            }
            l.RemoveAll(delegate(Ctl c) { return c.Removed || c.Id == "calltone" || !(c.K == Kind.Toggle || c.K == Kind.Choice || c.K == Kind.Action || c.K == Kind.Freq || c.K == Kind.Knob) || (c.K == Kind.Choice && c.ItemList.Length == 0); }); return l;
        }
        // les éléments visibles, dans l'ordre où l'œil les lit : cadre par cadre, puis de gauche à droite et de haut en bas
        public static void Add(List<NavStop> o, Rig r, List<HW> ws)
        {
            List<HW> frames = new List<HW>(), items = new List<HW>(); float k = 1; Dictionary<string, HW> own = new Dictionary<string, HW>();
            foreach (HW w in ws) { if (w.Def == null || w.Def.Removed || !Desk.Shown(w)) continue; k = w.Scale; if (w.Def.Id != null) own[w.Def.Id] = w; if (w.Def.K == Kind.Frame) frames.Add(w); else if (Of(r, w).Count > 0) items.Add(w); }
            HashSet<string> seen = new HashSet<string>();
            foreach (HW w in NavOrder.Sort(items, frames, k))
                foreach (Ctl c in Of(r, w))
                {
                    HW h, q; if (!own.TryGetValue(c.Id, out h)) h = w; int i = c.K == Kind.Action ? Array.IndexOf(Pairs, c.Id) : -1; if (i % 2 == 1 && own.ContainsKey(Pairs[i - 1])) continue;
                    if (Each(c)) { foreach (Item it in c.ItemList) { NavCtl e = new NavCtl(w, r, c, h, it); if (seen.Add(e.Key)) o.Add(e); } continue; }
                    NavCtl n = new NavCtl(w, r, c, h); if (i >= 0 && i % 2 == 0 && own.TryGetValue(Pairs[i + 1], out q)) n.less = q; if (seen.Add(n.Key)) o.Add(n);
                }
        }

        // ------------------------------------------------------------ nom et valeur
        bool Cell { get { return c.K == Kind.Choice && c.Share.Length > 0; } }      // case sortie de sa rangée : une seule valeur, choisie ou non
        bool Band { get { return (c.Share.Length > 0 ? c.Share : c.Id) == "band"; } }
        bool Proc { get { return c.Id == "proc" && r.Def.Fk == "ft2000" && r.Def.Find("meq") != null; } }
        bool ByClick { get { return c.Id == "ptt" || c.Id == "mox" || c.Id == "tunemic" || c.Id == "tcall" || c.Id == "p5357" || ScopeBtn.Is(c.Id); } }      // touches qui font plus qu'envoyer un ordre : le même chemin qu'un clic
        bool OnOff { get { return c.Id == "tunemic" || c.Id == "tcall" || c.Id == "wf_hold" || c.Id == "wf_peaks" || c.Id == "wf_plan"; } }      // touches d'action qui restent enclenchées
        bool Steps { get { return c.Id == "wf_avg" || c.Id == "wf_speed" || c.Id == "wf_pal"; } }      // touches du bandscope à plusieurs valeurs, écrites sur la touche
        bool On { get { return c.Id == "tunemic" ? TuneMic.ActiveFor(r) : c.Id == "tcall" ? TCall.ActiveFor(r) : ScopeBtn.Is(c.Id) ? ScopeBtn.On(r, c.Id) : r.IsOn(c); } }
        static readonly string[] Windows = { "menu", "icmenu", "memlist", "rosmeas", "wfwin" };
        bool Opens { get { return Array.IndexOf(Windows, c.Id) >= 0; } }
        Ctl Vfo { get { HFreq f = w as HFreq; return r.Def.Find(r.Vfo(f != null ? f.Side : c.Id)) ?? c; } }      // VFO que montre cette case
        // ce que fait la touche, en mots : beaucoup de libellés de face sont des sigles ou des flèches, et plusieurs touches portent le même (« TUNE », « OFF », « HOLD »)
        static Dictionary<string, string> Map(string s) { Dictionary<string, string> d = new Dictionary<string, string>(); foreach (string p in s.Split(';')) { int i = p.LastIndexOf('='); foreach (string id in p.Substring(0, i).Split(',')) d[id] = p.Substring(i + 1); } return d; }
        static readonly Dictionary<string, string> Does = Map("ptt=émission;b2a=V F O B vers A;m2v,mtov=mémoire vers V F O;v2m=V F O vers mémoire;vm,mv,vfomr=V F O ou mémoire;vab,vs=V F O actif;vfom=mode V F O;memm,memo=mode mémoire;fn=fonction;mfab=jeu de menus;rx2tx=fréquence de réception vers émission;fr=V F O de réception;ft=V F O d'émission;"
            + "aclr=effacer split et clarifier;ritclr=R I T à zéro;clar0,clrclar=clarifier à zéro;rup,rdn=touches du décalage R I T;nrw=réducteur de bruit;bu,bd,bandup,banddn=changement de bande;bu1,bd1=changement de bande B;chu,chd,mchu,mchd=canal mémoire;mup,mdn,up,dn=touches du micro;up10,dn10=saut 10 hertz;up500,dn500=saut 500 kilohertz;"
            + "scanu,scand=balayage;scans,scanx,scs=arrêt du balayage;scm=balayage des mémoires;scp1=balayage programmé ou mémoires;scp2=balayage programmé;scanres=reprise du scan;call=canal d'appel;tcall=tonalité d'appel;zin,zi991=calage C W;txtest=essai sans émission;"
            + "scp,scopem=bandscope;scopemk=repère du bandscope;scopepk,wf_peaks=crêtes du bandscope;scopesp,scpsp=étendue du bandscope;scopel=niveau du bandscope;scpa=atténuateur du bandscope;scpc=centre du bandscope;scpdual=double bandscope;scps,scopesd=vitesse du bandscope;scph=bandscope figé;scpm=affichage du bandscope;scpr=résolution du bandscope;scpv=lissage du bandscope;scpsel=bandscope secondaire;scpt=bandscope en émission;"
            + "wf_avg=moyenne du bandscope;wf_clear=effacer la cascade;wf_hold=cascade figée;wf_pal=couleurs de la cascade;wf_plan=plan de bande;wf_speed=vitesse de la cascade;wf_zin,wf_zout=zoom;wfwin=fenêtre de la cascade;poff,pwroff=éteindre le poste;onoff,pwron=allumer le poste;pb0=arrêt du message vocal;cwstop=arrêt du message C W;tunemic=porteuse d'accord;txtune=porteuse d'accord du poste;tunego=lancer l'accord;"
            + "speech,voice=annonce du poste;spk1=annonce fréquence et mode;spk2=annonce fréquence;spk3=annonce mode;mw,mwr=écrire la mémoire;mclr=effacer la mémoire;memlist=liste des mémoires;qmb,qmr=rappel mémoire rapide;qmbs,qmin=écrire mémoire rapide;rosmeas=mesure du R O S;rec=enregistrer;recstop=arrêt de l'enregistrement;play=écouter l'enregistrement;vctf=fréquence du présélecteur;vctf2=fréquence du présélecteur secondaire;rxmute=sourdine réception;meter=mesure affichée;stepon=pas du poste;digl=fréquence D I G L;digu=fréquence D I G U;tonel=tonalité 1;toneh=tonalité 2;vrfs=V R F secondaire;dk_afb=volume secondaire;nlb,dk_nbb=niveau anti parasites secondaire;rlb=niveau du réducteur de bruit secondaire;dtmf12=touche étoile;dtmf14=touche dièse");
        // Elecraft : touches de la face avant, au libellé anglais ; celles qui ne sont pas ici gardent leur propre nom
        internal static readonly Dictionary<string, string> Keys = Map("A/B=échange V F O A et B;A>B,A=B=V F O A vers B;B>A=V F O B vers A;M>V=mémoire vers V F O;V>M=V F O vers mémoire;BAND,BAND+=bande;STORE=écrire la mémoire;RCL=rappel mémoire;TUNE,TUNE LP=porteuse d'accord;ATU TUNE=lancer l'accord;XMIT=émission;REC,AF REC=enregistrer;AF PLAY=écouter l'enregistrement;NTCH=notch;MANUAL=notch manuel;CMP=compresseur;"
            + "CLR=R I T à zéro;LEVEL=niveau;FREQ ENT=fréquence;FREQ/LOCK=verrouillage;ATTN=atténuateur;DIVRSTY,DIV=diversity;TEST=essai sans émission;METER=mesure affichée;FILTER=filtre;CWT=calage C W;RATE=pas rapide;FINE RIT=R I T;M1=message 1;M2=message 2;M3=message 3;M4=message 4;M1 RPT=message 1 en boucle;M2 RPT=message 2 en boucle;M3 RPT=message 3 en boucle;M4 RPT=message 4 en boucle");
        public override string Name
        {
            get
            {
                string id = c.Id ?? "", l = (c.Label ?? "").ToUpperInvariant(), n; bool sub = l.Contains("MAIN") || l.Contains("SUB") || l == "M/S" || l == "M>S";
                if (c.K == Kind.Freq) { id = Vfo.Id; return id == "fa" || id == "fb" ? "fréquence V F O " + (id == "fa" ? "A" : "B") : VoiceText.Name(r.Def, c); }
                if (one != null) { n = VoiceText.Speak(one.Label).Replace("V F O principal", "V F O A").Replace("V F O sous", "V F O B"); if (id.StartsWith("jump")) return "saut " + (id == "jumpup" && !n.Contains("plus") ? "plus " : id == "jumpdn" && !n.Contains("moins") ? "moins " : "") + n; if (one.Label == "STOP") return "arrêt du message vocal"; if (one.Label.StartsWith("N°")) return VoiceText.Speak(one.Label.Replace("N°", "NUMÉRO")); Match m = Regex.Match(one.Label, @"\d$"); return m.Success && !one.Label.StartsWith("N") ? (id == "keyer" ? "message C W " : "message vocal ") + m.Value : n; }
                if (Cell) { Ctl p = r.Def.Find(c.Share) ?? c; Item it = c.ItemList[0]; return Band && it.Label == "GEN" ? "couverture générale" : VoiceText.Join(Does.TryGetValue(p.Id, out n) ? n : VoiceText.Name(r.Def, p), Band ? BandName(p.ItemList, it) : VoiceText.Choice(p, it)); }
                if (id == "a2b" || id == "a2bx") return sub ? "principal vers secondaire" : l.EndsWith("M") ? "V F O vers mémoire" : "V F O A vers B"; if (id == "swap") return sub ? "échange principal secondaire" : "échange V F O A et B"; if (id == "b2a" && sub) return "secondaire vers principal";
                if (id == "clr") return l.Contains("RIT") ? "R I T à zéro" : "clarifier à zéro"; if (id == "tune") return c.K == Kind.Toggle ? "porteuse d'accord du poste" : "lancer l'accord"; if (id == "dim") return c.K == Kind.Toggle ? "affichage atténué" : "luminosité"; if (id == "p5357") return VoiceText.Freq(5357000); if (id == "drive" && r.Def.Find("pwr") != null) return "niveau d'attaque";
                if (HBtn.IsMemId(id)) return (id[0] == 'k' ? "message C W " : "message vocal ") + id[2]; if (Does.TryGetValue(id, out n)) return n; n = VoiceText.Name(r.Def, c);
                if (id.StartsWith("k_") || id.StartsWith("dtmf")) { string z; return "touche " + (Keys.TryGetValue(l, out z) ? z : less != null ? Regex.Replace(n, " plus$", "") : n); }
                if (id.StartsWith("sb_") && !n.EndsWith("secondaire")) n += " secondaire"; return n;
            }
        }
        static string BandName(Item[] l, Item it) { bool one; long hz = Radios.BandHz(l, it, out one); string b = hz <= 0 ? "" : one ? VoiceText.Band(hz) : VoiceText.Freq(hz); return b.Length > 0 ? b : it.Label == "GEN" ? "couverture générale" : VoiceText.Speak(it.Label); }
        static string askedKey, askedCode; static int askedAt;      // bande demandée : le poste met un moment à changer de fréquence, et l'opérateur a peut-être déjà appuyé de nouveau
        string Active
        {
            get
            {
                if (Band) { if (askedKey == Key && unchecked(Environment.TickCount - askedAt) < 3000) return askedCode; Ctl f = VoiceText.FreqCtl(r); int i = f != null ? Radios.BandAt(c.ItemList, r.GetL(f.Id)) : -1; return i < 0 ? null : c.ItemList[i].Code; }
                return r.Get(c.Share.Length > 0 ? c.Share : c.Id);
            }
        }
        public override string State
        {
            get
            {
                if (one != null) return null; if (c.K == Kind.Action) return OnOff ? (On ? "marche" : "arrêt") : Steps ? VoiceText.Speak(Regex.Match(ScopeBtn.Label(r, c.Id, ""), @"\d+([.,]\d+)?").Value.Replace('.', ',')) : null; if (AfMute.Is(r, c.Id)) return "muet";
                if (c.K == Kind.Toggle) return ByClick ? (On ? "marche" : "arrêt") : VoiceText.Value(r, c);
                if (c.K == Kind.Freq) return VoiceText.Freq(r.GetL(Vfo.Id));
                if (c.K == Kind.Choice) { string v = Active; if (Cell) return v != null && c.ItemList[0].Match(v) ? "marche" : "arrêt"; Item[] l = c.ItemList; int i = v == null ? -1 : Item.At(l, v); return i < 0 ? null : Band ? BandName(l, l[i]) : VoiceText.Choice(c, l[i]); }
                HKnob k = w as HKnob; if (k != null) k.Sync(); return VoiceText.Value(r, c, k != null && r.Get(c.Id) != null ? k.Now.ToString(CultureInfo.InvariantCulture) : r.Get(c.Id));
            }
        }
        public override bool Locked { get { return own.Locked || w.Locked || (w is HSlide && r.Get("lockpots") == "1"); } }
        public override bool Held { get { return c.K == Kind.Knob || c.K == Kind.Freq || (one == null && c.K == Kind.Choice && c.ItemList.Length > 20); } }
        public override bool OnRig { get { return true; } }
        public override bool Window { get { return Opens; } }
        public override bool Tells { get { return one == null && (c.K != Kind.Action || OnOff || Steps); } }

        // ------------------------------------------------------------ + et −
        // touches qui font émettre le poste : d'après l'ordre envoyé (y compris les touches ajoutées par l'opérateur), leur identifiant ou leur nom ; l'essai « nav » en donne la liste pour tous les postes
        static readonly Regex TxCmd = new Regex(@"(^|;)(TX(?!W)|KY|PB0?[1-9]|AC\d*2;|AC111|1C0001|1C0102|17(?!FF)|2800(?!00)|SW[TH]16;)", RegexOptions.CultureInvariant);
        static readonly HashSet<string> Send = new HashSet<string>("ptt,mox,tunemic,tcall,tune,tunego,txtune,beacon".Split(','));
        internal static bool Sends(Ctl c)
        {
            string id = c.Id ?? "", l = (c.Label ?? "").ToUpperInvariant(); if (Send.Contains(id) || HBtn.IsMemId(id) || Regex.IsMatch(id, "^k_m[1-4]h?$")) return true; if ((c.K != Kind.Action && c.K != Kind.Toggle) || l.Contains("STOP") || l.Contains("ARRÊT") || l.Contains("BANK")) return false;
            return TxCmd.IsMatch(c.K == Kind.Toggle ? Tpl.Fill(c.Set, c.OnSend) : c.Set ?? "") || (c.K == Kind.Action && (l.Contains("TUNE") || l.StartsWith("ACCORD") || l.StartsWith("CQ") || l.StartsWith("MSG"))) || l.Contains("MOX");
        }
        static bool Sends(Item it) { string l = (it.Label ?? "").ToUpperInvariant(); return l.StartsWith("TUNE") || l == "ACCORD" || l == "START" || l == "TX"; }      // boîte d'accord : arrêt, marche, puis accord
        bool SendsOne { get { string l = one.Label; return c.Id == "keyer" ? l.StartsWith("MESSAGE") || l == "NUMÉRO DE CONTEST" : (c.Id == "vmem" || c.Id == "dvr") && l != "STOP"; } }
        const string Again = "appuyez encore sur plus pour émettre";
        public override string Care(int dir)
        {
            if (one != null) return dir > 0 && SendsOne ? Again : null;
            if (c.K == Kind.Choice && !Cell) { Item[] l = c.ItemList; int n = Next(l, dir); return n >= 0 && c.Id != "md0" && c.Id != "md1" && Sends(l[n]) ? Again.Replace("plus", dir > 0 ? "plus" : "moins") : null; }
            if (dir < 0) return null; if (c.Id == "poff" || c.Id == "pwroff") return "appuyez encore sur plus pour éteindre le poste"; if (c.Id == "mclr") return "appuyez encore sur plus pour effacer la mémoire"; if (c.K == Kind.Action) return Sends(c) && !r.Tx ? Again : null; if (c.K != Kind.Toggle || On) return null;
            if (c.Id == "classa") return "attention, la classe A chauffe l'émetteur, appuyez encore sur plus pour la mettre en marche";
            if (c.Id == "vox" && !Voice.Headset) return "au haut-parleur la voix se tait quand le vox écoute le micro, appuyez encore sur plus";
            return Sends(c) ? Again : null;
        }
        int Next(Item[] l, int dir)
        {
            string v = Active; int i = v == null ? -1 : Item.At(l, v), n = i >= 0 ? i + dir : Band ? Radios.BandNext(l, r.ActiveHz, dir) : dir > 0 ? 0 : l.Length - 1; HRow row = w as HRow; if (row != null && row.Def != c) row = null; while (n >= 0 && n < l.Length && row != null && row.CellLocked(n)) n += dir; return n >= 0 && n < l.Length ? n : -1;      // pas de bouclage : au bout de la liste, la dernière valeur est redite
        }
        public override string Turn(int dir)
        {
            switch (c.K)
            {
                case Kind.Action:
                    if (OnOff) { if (On == dir > 0) return null; w.SimClick(MouseButtons.Left); return dir > 0 ? "marche" : "arrêt"; } if (Steps) { ScopeBtn.Step(r, c.Id, dir); return null; } if (dir < 0 && less != null) { less.SimClick(MouseButtons.Left); return "envoyé"; }
                    if (dir < 0) { if (!r.Tx || !Sends(c)) return "appuyez sur plus pour l'utiliser"; Ctl end = r.Def.Find(c.Id.StartsWith("ky") ? "cwstop" : "pb0"); if (end != null) r.Set(end, null); r.StopTx("navigation vocale"); return "réception"; } if (Opens) { w.BeginInvoke(new Action(delegate { w.SimClick(MouseButtons.Left); })); return "fenêtre ouverte"; }
                    if (c.Id == "poff" || w.Def != c) r.Set(c, null); else w.SimClick(MouseButtons.Left); return ScopeBtn.Is(c.Id) ? Name : "envoyé";
                case Kind.Toggle:
                    if (Proc) { string v = r.Get("proc"); if (dir > 0 ? v != "1" : v != "0") r.Ft2000ProcCycle(dir > 0 ? (v == "2" ? "1" : "2") : (v == "1" ? "2" : "0")); return null; }      // touche à trois états : rien, égaliseur du micro, égaliseur et compresseur
                    if (On == dir > 0) return dir < 0 && c.Id == "ptt" ? "réception" : null; if (ByClick) w.SimClick(MouseButtons.Left); else r.Set(c, dir > 0 ? c.OnSend : c.OffSend);
                    return c.Id == "ptt" || c.Id == "mox" ? (dir > 0 ? "émission" : "réception") : ByClick ? (dir > 0 ? "marche" : "arrêt") : null;
                case Kind.Freq:
                    {
                        long hz = r.GetL(Vfo.Id), st, n; if (hz <= 0) return "fréquence du poste inconnue"; if (!long.TryParse(r.Get("step") ?? "", out st) || st < 1) st = 100; n = hz + dir * st;
                        if (n < 30000 || n > r.Def.MaxFreq) return "fréquence hors des limites du poste"; r.Set(Vfo, n.ToString(CultureInfo.InvariantCulture)); return VoiceText.Freq(n);
                    }
                case Kind.Choice:
                    {
                        if (one != null) { if (dir < 0) return "appuyez sur plus pour l'utiliser"; r.Set(c, one.Code); return "envoyé"; }
                        Item[] l = c.ItemList; int n = Cell ? (dir > 0 ? 0 : -1) : Next(l, dir); if (n < 0) return null; if (r.NoLsb(c, l[n].Code)) return "pas de L S B tant que la touche F T 8 est enclenchée";
                        r.Set(c, l[n].Code); if (Band) { askedKey = Key; askedCode = l[n].Code; askedAt = Environment.TickCount; } return null;
                    }
            }
            if (AfMute.Is(r, c.Id)) { if (dir > 0) AfMute.Toggle(r, c.Id); return null; }      // volume coupé d'un clic : + le rétablit tel qu'il était
            HKnob k = w as HKnob; int now; if (!int.TryParse(r.Get(c.Id) ?? "", NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out now)) return "valeur actuelle inconnue"; if (k != null) { k.Sync(); k.Notch(dir); return null; }      // Sync : le bouton dessiné suit le poste avec un petit retard
            int mx = MeterCal.KnobMax(r.Def, c), unit = Math.Max(1, c.Step), s = HKnob.NotchOf(c, mx); now = Math.Max(c.Min, Math.Min(mx, (int)Math.Round((now + dir * s) / (double)unit) * unit)); AfMute.Forget(r, c.Id); r.Set(c, now.ToString(CultureInfo.InvariantCulture)); return null;
        }

        // ------------------------------------------------------------ le poste a-t-il suivi ?
        public const string Silent = "le poste n'a pas répondu", Stayed = "le poste est resté sur ";
        public override Func<string> Check()
        {
            if (c.K == Kind.Action || one != null || c.Local || ByClick) return null; const int ms = 2500; Rig rg = r; Ctl k = c;
            if (Band && askedKey == Key)
            {
                string want = askedCode; Item[] bl = c.ItemList; Ctl f = VoiceText.FreqCtl(r); if (f == null) return null;
                return delegate { int t0 = Environment.TickCount; while (unchecked(Environment.TickCount - t0) < ms) { rg.ReadBack(f, null, 1000); int bi = Radios.BandAt(bl, rg.GetL(f.Id)); if (bi >= 0 && bl[bi].Code == want) return VoiceText.Freq(rg.GetL(f.Id)); } askedKey = null; long hz = rg.GetL(f.Id); return hz > 0 ? Stayed + VoiceText.Freq(hz) : Silent; };
            }
            if (c.K == Kind.Freq) { k = Vfo; string want = r.Get(k.Id); return delegate { string v = rg.ReadBack(k, want, ms); return v == null ? Silent : Rig.Same(k, v, want) ? null : Stayed + VoiceText.Freq(rg.GetL(k.Id)); }; }
            if (c == VoiceOrders.VfoCtl(r.Def)) return delegate { Ctl f = VoiceText.FreqCtl(rg); return f != null && rg.ReadBack(f, null, ms) != null ? VoiceText.Freq(rg.GetL(f.Id)) : Silent; };      // autre VFO : sa fréquence
            if (Cell) k = r.Def.Find(c.Share) ?? c; string asked = r.Get(k.Id); if (asked == null) return null;
            return delegate
            {
                string v = rg.ReadBack(k, asked, ms); if (v == null) return Silent; if (Rig.Same(k, v, asked)) return null; int a, b; if (k.K == Kind.Knob && int.TryParse(v, out a) && int.TryParse(asked, out b) && Math.Abs(a - b) <= 1) return null;
                string said = VoiceText.Value(rg, k, v); return said == null || said == VoiceText.Value(rg, k, asked) ? null : Stayed + said;
            };
        }
    }

    // ordre de lecture : zones de haut en bas puis de gauche à droite ; dans une zone, ligne par ligne
    public static class NavOrder
    {
        public static List<T> Sort<T>(List<T> items, List<T> frames, float scale) where T : Control
        {
            Dictionary<Control, List<T>> zones = new Dictionary<Control, List<T>>(); List<Control> heads = new List<Control>();
            foreach (T w in items)
            {
                Point m = new Point(w.Left + w.Width / 2, w.Top + w.Height / 2); Control z = w; long best = long.MaxValue; foreach (T f in frames) { long a = (long)f.Width * f.Height; if (f.Bounds.Contains(m) && a < best) { best = a; z = f; } }      // le plus petit cadre autour de l'élément ; sans cadre, l'élément est sa propre zone
                List<T> l; if (!zones.TryGetValue(z, out l)) { l = new List<T>(); zones[z] = l; heads.Add(z); } l.Add(w);
            }
            List<T> o = new List<T>(); foreach (Control z in Rows(heads, delegate(Control c) { return c.Bounds; }, 20 * scale)) o.AddRange(Rows(zones[z], delegate(T c) { return c.Bounds; }, 20 * scale)); return o;
        }
        // regroupe ce qui commence à peu près à la même hauteur, puis lit chaque ligne de gauche à droite ; l'écart admis ne dépasse jamais 0,7 fois la plus petite hauteur
        public static List<T> Rows<T>(List<T> l, Converter<T, Rectangle> box, float tol)
        {
            foreach (T x in l) tol = Math.Min(tol, Math.Max(3, 0.7f * box(x).Height)); List<T> s = new List<T>(l), o = new List<T>(); s.Sort(delegate(T a, T b) { Rectangle p = box(a), q = box(b); return p.Top != q.Top ? p.Top.CompareTo(q.Top) : p.Left.CompareTo(q.Left); });
            for (int i = 0; i < s.Count; ) { int top = box(s[i]).Top, j = i; while (j < s.Count && box(s[j]).Top - top <= tol) j++; List<T> row = s.GetRange(i, j - i); row.Sort(delegate(T a, T b) { return box(a).Left.CompareTo(box(b).Left); }); o.AddRange(row); i = j; } return o;
        }
    }

    // fenêtre dont on parcourt les touches (MainForm ; essais automatiques)
    public interface INavFace
    {
        Control NavStage { get; }                  // parent du cadre jaune
        Rig NavRig { get; }
        bool NavTyping(bool tab);                  // saisie en cours, liste ouverte : le clavier garde son rôle habituel
        bool NavTaken(Keys k);                     // combinaison que l'opérateur a donnée à autre chose
        void NavFocus();                           // le clavier quitte la zone de saisie
        List<NavStop> NavStops();
        List<NavStop> NavMore();                   // autres endroits où « aller sur… » mène, que Tab ne parcourt pas
        string NavShow();                          // la fenêtre passe devant ; null = c'est fait, sinon pourquoi elle ne peut pas
    }

    public static class VoiceNav
    {
        static INavFace face; static NavStop cur; static int index, turn, lastAt, pressAt, armedAt, armedFor, busyAt, checking; static string armed, word; static bool named, busy, began;
        static System.Windows.Forms.Timer say, check; static readonly Panel[] edge = new Panel[4];
        const int Shown = 30000, Quiet = 6000;      // le cadre jaune s'efface après 30 s sans appui (la touche reste choisie) ; les annonces spontanées reprennent au plus tard 6 s après le dernier réglage

        // ------------------------------------------------------------ clavier
        [DllImport("user32.dll")] static extern short VkKeyScan(char c);
        static bool Types(Keys k, char c) { short v = VkKeyScan(c); return v != -1 && (int)(k & Keys.KeyCode) == (v & 0xFF) && ((k & Keys.Shift) != 0) == ((v & 0x100) != 0) && (v & 0x600) == 0; }
        // + et − du pavé numérique, et ceux du clavier quel que soit le pays (en français, « − » est sur la touche 6 et « + » demande Maj : la touche seule suffit)
        static int Sign(Keys k)
        {
            if ((k & (Keys.Control | Keys.Alt)) != 0) return 0; Keys c = k & Keys.KeyCode; if (c == Keys.Add || c == Keys.Oemplus) return 1; if (c == Keys.Subtract || c == Keys.OemMinus) return -1; return Types(k, '+') ? 1 : Types(k, '-') ? -1 : 0;
        }
        // la touche juste au-dessus de Tab (« ² » en français) revient en arrière, comme Maj + Tab (2.43) : reconnue à sa place sur le clavier, quel que soit le pays
        [DllImport("user32.dll")] static extern int MapVirtualKey(int code, int what); const int AboveTab = 0x29;
        static bool Above(Keys k) { return (k & Keys.Modifiers) == 0 && k != Keys.None && MapVirtualKey((int)k, 0) == AboveTab; }
        internal static Keys AboveKey { get { return (Keys)MapVirtualKey(AboveTab, 1); } }
        // touche tapée dans la fenêtre principale : vrai si la navigation l'a prise
        public static bool Key(INavFace f, Keys k, bool repeat)
        {
            bool above = Above(k); int move = k == Keys.Tab ? 1 : k == (Keys.Tab | Keys.Shift) || above ? -1 : 0, set = move != 0 ? 0 : Sign(k);
            if (move == 0 && set == 0) { if (k == Keys.Escape && cur != null) Leave(); return false; }      // Échap garde son rôle (couper l'émission) ; il retire aussi le cadre
            if (!Voice.On || HW.Edit || f.NavTyping(move != 0 && !above) || f.NavTaken(k)) return false;      // « ² » s'écrit dans une zone de saisie
            face = f; Begin(); lastAt = Environment.TickCount; if (move != 0) { f.NavFocus(); Move(move); } else Press(set, repeat); return true;
        }
        static void Begin()
        {
            if (began) return; began = true; say = new System.Windows.Forms.Timer(); say.Tick += delegate { Speak(); }; check = new System.Windows.Forms.Timer(); check.Interval = 550; check.Tick += delegate { Verify(); };
            Beat.Add(delegate { Mark(); });
        }
        static bool Ready(Rig r) { return r != null && r.Def != null && r.Live && r.Connected; }
        static int Find(List<NavStop> l) { return cur == null ? -1 : l.FindIndex(delegate(NavStop s) { return s.Key == cur.Key; }); }

        static void Move(int dir)
        {
            List<NavStop> l = face.NavStops(); if (l.Count == 0) return; int i = Find(l);
            if (cur == null) i = dir > 0 && Ready(face.NavRig) ? 0 : l.Count - 1;      // le dernier est « Connecter » : c'est par lui que l'on commence tant qu'aucun poste ne répond
            else i = i >= 0 ? (i + dir + l.Count) % l.Count : Math.Max(0, Math.Min(l.Count - 1, dir > 0 ? index : index - 1));      // la touche choisie n'est plus affichée : sa voisine
            index = i; cur = l[i]; armed = null; pressAt = lastAt; Next(); Mark(); Plan(null, true, 60);
        }
        static void Press(int dir, bool repeat)
        {
            if (cur == null) { if (!repeat) { Voice.Hush(); Plan("aucune touche choisie, tabulation pour avancer", false, 1); } return; }
            List<NavStop> l = face.NavStops(); int i = Find(l); if (i < 0) { if (!repeat) { Voice.Hush(); Plan(Gone, false, 1); } return; }
            cur = l[i]; index = i; if (repeat && !cur.Held) return; int now = Environment.TickCount; bool late = unchecked(now - pressAt) > 10000; pressAt = now; Next(); Mark(); Rig r = face.NavRig;
            string no = Refusal(cur, r); if (no != null) { armed = null; Plan(no, false, 60); return; }
            string care = cur.Care(dir); if (care != null && !(armed == cur.Key + dir && unchecked(now - armedAt) < armedFor)) { armed = cur.Key + dir; armedAt = now; armedFor = 3000 + 80 * care.Length; Plan(care, false, 30); return; }      // le temps d'entendre la phrase et de décider
            armed = null; if (cur.OnRig && cur.Tells) { busy = true; busyAt = now; } string t; try { t = cur.Turn(dir); } catch (Exception ex) { CatLog.Event("voix", cur.Key + " : " + ErrLog.Say(ex)); t = "ordre impossible"; }
            Plan(t, late, repeat ? 120 : 90); check.Start();
        }
        const string Gone = "cette touche n'est plus affichée";
        // pourquoi cette touche ne peut pas agir maintenant ; null = elle le peut
        static string Refusal(NavStop s, Rig r) { return MainForm.AppLocked && !s.Free ? "programme verrouillé" : s.OnRig && !Ready(r) ? "aucun poste connecté" : s.OnRig && r.Loading ? "lecture du poste en cours" : s.Locked ? "réglage verrouillé sur l'écran" : null; }

        // ------------------------------------------------------------ « aller sur… », ordre parlé (2.43)
        // où l'on peut aller : clé et nom de chaque touche que Tab parcourt, et des autres endroits ; « fréquence » et « mode » tout court : ceux du VFO actif (en tête : ils l'emportent)
        public static List<KeyValuePair<string, string>> Places(INavFace f)
        {
            List<KeyValuePair<string, string>> l = new List<KeyValuePair<string, string>>(); List<NavStop> all = f.NavStops(); all.AddRange(f.NavMore()); foreach (NavStop s in all) l.Add(new KeyValuePair<string, string>(s.Key, s.Name));
            Rig r = f.NavRig; if (r == null || r.Def == null) return l; Action<Ctl, string> lone = delegate(Ctl c, string name) { int i = c == null ? -1 : l.FindIndex(delegate(KeyValuePair<string, string> p) { return p.Key == "r:" + r.Def.Key + ":" + c.Id; }); if (i >= 0 && l[i].Value != name) l.Insert(0, new KeyValuePair<string, string>(l[i].Key, name)); };
            lone(VoiceText.ModeCtl(r), "mode"); lone(VoiceText.FreqCtl(r), "fréquence"); return l;
        }
        // s'y rendre, sans passer par Tab : la touche est choisie, + et − la règlent ensuite ; celle qui ouvre une fenêtre l'ouvre. Rien n'est envoyé au poste. Rend ce qu'il faut dire.
        public static string GoTo(INavFace f, string key)
        {
            List<NavStop> l = f.NavStops(); int i = l.FindIndex(delegate(NavStop x) { return x.Key == key; }); NavStop s = i >= 0 ? l[i] : f.NavMore().Find(delegate(NavStop x) { return x.Key == key; }); if (s == null) return Gone;
            string no = s.Window ? Refusal(s, f.NavRig) : i >= 0 && !Voice.On ? "voix coupée. Contrôle majuscule V, voix marche ou arrêt" : null; if (no == null) no = f.NavShow(); if (no != null) return no;
            face = f; Begin(); lastAt = pressAt = Environment.TickCount; armed = null; Next(); if (i >= 0) { cur = s; index = i; f.NavFocus(); Mark(); } return Phrase(s, s.Window ? s.Turn(1) : null, true);
        }
        // un appui de plus : ce qui était en train d'être dit ou vérifié ne compte plus
        static void Next() { turn++; check.Stop(); say.Stop(); Voice.Hush(); }
        public static void Leave() { cur = null; armed = null; Mark(); }

        // ------------------------------------------------------------ parole : quelques centièmes après le dernier appui, la valeur du moment
        static void Plan(string text, bool name, int ms) { word = text; named = name; say.Stop(); say.Interval = ms; say.Start(); }
        static void Speak()
        {
            say.Stop(); string v = cur != null ? Phrase(cur, word, named) : word; if (!string.IsNullOrEmpty(v)) Voice.Say(VoiceOrders.Cap(v) + ".", Voice.Ask, null);
        }
        // nom et valeur d'une touche ; text : à dire à la place de la valeur
        static string Phrase(NavStop s, string text, bool name)
        {
            string v = text, n = ""; if (v == null && !(s.OnRig && !Ready(face.NavRig))) v = s.State; if (name || v == null) n = s.Name; if (name && text == null && s.Locked) v = (string.IsNullOrEmpty(v) ? "" : v + ", ") + "verrouillé";
            return string.IsNullOrEmpty(v) ? n : n.Length > 0 && v != n && !v.StartsWith(n + " ", StringComparison.Ordinal) ? n + ", " + v : v;
        }

        // ------------------------------------------------------------ relecture du poste, une demi-seconde après le dernier appui : la voix dit ce qu'il a vraiment, s'il n'a pas suivi
        static void Verify()
        {
            check.Stop(); Func<string> f = null; try { if (cur != null) f = cur.Check(); } catch { } if (f == null) { Done(); return; } if (Interlocked.CompareExchange(ref checking, 1, 0) != 0) { check.Start(); return; }
            int mine = turn; Control st = face.NavStage; ThreadPool.QueueUserWorkItem(delegate
            {
                string t = null; try { t = f(); } catch (Exception ex) { CatLog.Event("voix", "relecture : " + ErrLog.Say(ex)); } finally { Interlocked.Exchange(ref checking, 0); }
                try { st.BeginInvoke(new Action(delegate { if (turn != mine) return; if (t != null) Plan(t, false, 1); Done(); })); } catch { }
            });
        }
        static void Done() { if (busy) { busy = false; VoiceWatch.Rebase(); } }
        // l'opérateur règle au clavier : la navigation dit la valeur, le suivi du poste ne la répète pas
        public static bool Busy { get { if (busy && unchecked(Environment.TickCount - busyAt) > Quiet) Done(); return busy; } }

        // ------------------------------------------------------------ cadre jaune autour de la touche choisie
        static void Mark()
        {
            bool on = cur != null && face != null && Voice.On && !HW.Edit && unchecked(Environment.TickCount - lastAt) < Shown && cur.Box != null && !cur.Box.IsDisposed && cur.Box.Visible && face.NavStage.IsHandleCreated;
            if (!on) { if (edge[0] != null) foreach (Panel p in edge) if (p.Visible) p.Visible = false; return; }
            Control st = face.NavStage; if (edge[0] == null || edge[0].IsDisposed || edge[0].Parent != st) for (int i = 0; i < 4; i++) { edge[i] = new Panel(); edge[i].BackColor = Color.FromArgb(255, 235, 59); edge[i].Visible = false; st.Controls.Add(edge[i]); }
            Rectangle r = st.RectangleToClient(cur.Box.RectangleToScreen(cur.Box.ClientRectangle)); int t = Math.Max(3, (int)Math.Round(4 * T.Scale)); r.Inflate(t, t); r.Intersect(st.ClientRectangle); if (r.Width < 3 * t || r.Height < 2 * t) { foreach (Panel p in edge) p.Visible = false; return; }
            Rectangle[] b = { new Rectangle(r.X, r.Y, r.Width, t), new Rectangle(r.X, r.Bottom - t, r.Width, t), new Rectangle(r.X, r.Y, t, r.Height), new Rectangle(r.Right - t, r.Y, t, r.Height) };
            for (int i = 0; i < 4; i++) { if (edge[i].Bounds != b[i]) edge[i].Bounds = b[i]; if (!edge[i].Visible) edge[i].Visible = true; if (st.Controls.GetChildIndex(edge[i]) > 3) edge[i].BringToFront(); }
        }
        public static void TestReset() { cur = null; armed = null; busy = false; pressAt = 0; turn++; if (say != null) { say.Stop(); check.Stop(); } }      // essais automatiques
        internal static NavStop Current { get { return cur; } }
    }
}
