using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace HamRadioLink
{
    // Voix (2.39) : ce qui est dit. Tout part des valeurs lues sur le poste (Rig.V) et des libellés de sa face (RadioDef) : les mêmes phrases valent pour tous les postes.
    // Règle : des mots entiers et des nombres séparés, pour qu'une voix enregistrée mot à mot puisse les dire aussi.
    public static class VoiceText
    {
        // ------------------------------------------------------------ fréquence : « 14 mégahertz 230 virgule 5 » ; les zéros se disent (7,090 = « 7 mégahertz zéro 90 »)
        static string Three(long n) { return n >= 100 ? n.ToString(CultureInfo.InvariantCulture) : n >= 10 ? "zéro " + n : n > 0 ? "zéro zéro " + n : "zéro zéro zéro"; }
        static string Hz(long h) { return h > 0 ? " virgule " + Digits(h.ToString("000", CultureInfo.InvariantCulture).TrimEnd('0')) : ""; }      // les hertz après la virgule, sans zéros inutiles : 500 = « 5 », 50 = « zéro 5 », 250 = « 25 »
        public static string Freq(long hz) { if (hz <= 0) return "fréquence inconnue"; long m = hz / 1000000; return m > 0 ? m + " mégahertz " + Three(hz / 1000 % 1000) + Hz(hz % 1000) : hz / 1000 + Hz(hz % 1000) + " kilohertz"; }
        // « 20 mètres », « 70 centimètres », "" hors bande amateur
        public static string Band(long hz)
        {
            string b = Journal.Ui.BandOf(hz); if (b.Length == 0) return ""; bool cm = b.EndsWith("cm"); string n = b.Substring(0, b.Length - (cm ? 2 : 1));
            return n.Replace(".", " virgule ") + (cm ? " centimètres" : " mètres");
        }

        // ------------------------------------------------------------ libellés du poste -> mots que la voix prononce bien
        static Dictionary<string, string> Map(string s) { Dictionary<string, string> d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); foreach (string p in s.Split(',')) { int i = p.IndexOf('='); d[p.Substring(0, i)] = p.Substring(i + 1); } return d; }
        static readonly Dictionary<string, string> Word = Map(
            "OFF=arrêt,STOP=arrêt,ON=marche,FAST=rapide,MID=moyen,MEDIUM=moyen,SLOW=lent,AUTO=automatique,NORM=normal,WIDE=large,NAR=étroit,NARROW=étroit,FULL=complet,SOFT=doux,SHARP=raide,FLAT=plat,THRU=direct,SYNC=synchro,BAL=balance,"
            + "DB=décibels,HZ=hertz,KHZ=kilohertz,MHZ=mégahertz,W=watts,WPM=mots par minute,MS=millisecondes,ANT=antenne,FIL=filtre,MAN=manuel,NIV=niveau,LEV=niveau,LARG=largeur,FRÉQ=fréquence,DLY=délai,DELAY=délai,POS=position,"
            + "PRE=préampli,AMP=préampli,PRÉAMP=préampli,MAIN=principal,SUB=secondaire,DUAL=double,MIC=micro,SIMPLEX=simplexe,DIG=numérique,DIGL=dig L,DIGU=dig U,MEM=mémoire,MÉM=mémoire,EXT=externe,INT=interne,IN=entrée,DÉF=par défaut,"
            + "CENTER=centré,FIXED=fixe,FIX=fixe,SCROLL=défilement,CURSOR=curseur,MOY=moyen,ÉTR=étroit,ABS=absolu,COMP=compresseur,SWR=R O S,PKT=paquet,NFM=F M étroite,WFM=F M large,ENC=encodeur,DEC=décodeur,TONE=tonalité,TUNE=accord,MUTE=muet,MSG=message,NCH=notch,CAR=porteuse,OPT=optique,MONI=monitoring,MON=monitoring,PRÉSÉLECT=présélecteur,PROG=programme,DUP=duplex");
        // un mot en capitales sans voyelle, ou de deux lettres, est épelé ; ces sigles-là aussi, malgré leur voyelle ; ces petits mots jamais
        static readonly HashSet<string> Letters = new HashSet<string>("USB,AGC,ALC,ATU,AFC,AIP,AMC,ANC,ANF,APF,AQS,RIT,XIT,VFO,IPO,EDSP,ESSB,AFSK,TCI,IAB,ACC,ARS,BEF,SAM,DSE,UTC,QSO".Split(',')), Small = new HashSet<string>("DU,DE,EN,ET,OU,LE,LA,AU,UN".Split(','));
        static readonly Regex Tok = new Regex(@"[A-Za-zÀ-ÿ]+|\d+(?:[.,]\d+)?|[%+\-]", RegexOptions.CultureInvariant), Vowel = new Regex("[AEIOUÀ-Ý]", RegexOptions.CultureInvariant);
        static readonly Regex Falls = new Regex(@"W/F(?:-([LNS])\b)?", RegexOptions.CultureInvariant), Units = new Regex(@"(?<=\d)\s?([kM])\b", RegexOptions.CultureInvariant), Narrow = new Regex(@"(?<=[A-Z])-N\b|(?<=\bCW)N\b", RegexOptions.CultureInvariant);
        static string One(string w)
        {
            string k; if (Word.TryGetValue(w, out k)) return k; if (w != w.ToUpperInvariant() || Small.Contains(w) || (w.Length > 2 && !Letters.Contains(w) && Vowel.IsMatch(w))) return w.ToLowerInvariant();
            return string.Join(" ", Array.ConvertAll(w.ToCharArray(), delegate(char c) { return c.ToString(); }));
        }
        static string Digits(string s) { string z = ""; while (s.Length > 1 && s[0] == '0') { z += "zéro "; s = s.Substring(1); } return z + s; }
        // 2.0 -> « 2 », 067.0 -> « 67 », 2.4 -> « 2 virgule 4 », 023 (code) -> « zéro 23 »
        static string Number(string w)
        {
            int p = w.IndexOfAny(new char[] { '.', ',' }); if (p < 0) return Digits(w); string a = w.Substring(0, p).TrimStart('0'), b = w.Substring(p + 1).TrimEnd('0');
            return (a.Length > 0 ? a : "0") + (b.Length > 0 ? " virgule " + Digits(b) : "");
        }
        // « AMP 2 » -> « préampli 2 », « CW-R » -> « C W R », « 12 dB » -> « 12 décibels », « -5 » -> « moins 5 », « 300-2700 » -> « 300 à 2700 »
        public static string Speak(string label)
        {
            if (string.IsNullOrEmpty(label)) return ""; if (label.Contains("W/F")) label = Falls.Replace(label, delegate(Match f) { return "cascade " + (f.Groups[1].Value == "L" ? "grande" : f.Groups[1].Value == "N" ? "normale" : f.Groups[1].Value == "S" ? "petite" : ""); });      // bandscope du FTdx10 : « CENTER W/F-L »
            label = Units.Replace(Narrow.Replace(label.Replace("SCROLL-C", "SCROLL CENTER").Replace("SCROLL-F", "SCROLL FIXED"), " étroite"), " $1Hz"); List<string> o = new List<string>(); string prev = null; int end = -1;
            foreach (Match m in Tok.Matches(label))
            {
                string w = m.Value; bool glued = m.Index == end; end = m.Index + m.Length;
                if (w == "%") o.Add("pour cent"); else if (w == "+") o.Add("plus");
                else if (w == "-")
                {   // un simple trait d'union (« SOUS-RX ») ne se dit pas
                    bool range = glued && char.IsDigit(prev[0]) && end < label.Length && char.IsDigit(label[end]); if (range) o.Add("à"); else if (!glued || end == label.Length) o.Add("moins");
                }
                else o.Add(char.IsDigit(w[0]) ? Number(w) : One(w));
                prev = w;
            }
            return string.Join(" ", o.ToArray());
        }

        // ------------------------------------------------------------ noms des réglages, d'après le libellé de la face ; « ! » devant : seulement pour un bouton tournant ou un curseur
        internal static bool Known(string label, out string name) { name = null; return label.Length > 1 && label == label.ToUpperInvariant() && Names.TryGetValue(label, out name); }      // libellé de la face d'un poste, écrit dans une autre fenêtre : « RF PWR » -> « puissance »
        static readonly Dictionary<string, string> Names = Map(
            "AF=volume,VOLUME=volume,RF=gain H F,RF GAIN=gain H F,SQL=squelch,SQL NIVEAU=niveau du squelch,POWER=puissance,PWR=puissance,RF PWR=puissance,DRIVE=puissance,MIC=gain micro,"
            + "NB=anti parasites,NB/T=anti parasites,NB1=anti parasites 1,NB 1=anti parasites 1,NB 2=anti parasites 2,NB LEV=niveau anti parasites,NB NIV.=niveau anti parasites,NB1 NIV.=niveau anti parasites,NB NIVEAU=niveau anti parasites,"
            + "NR=réducteur de bruit,DNR=réducteur de bruit,!NR=niveau du réducteur de bruit,NR LEV=niveau du réducteur de bruit,NR NIV.=niveau du réducteur de bruit,NR1 NIV.=niveau du réducteur de bruit,NR NIVEAU=niveau du réducteur de bruit,DNR NIV.=niveau du réducteur de bruit,"
            + "DNF=notch automatique,NOTCH AUTO=notch automatique,AUTO NOTCH=notch automatique,ANF=notch automatique,NOTCH=notch,NOTCH / BEF=notch,NCH=notch,NOTCH MAN.=notch manuel,!NOTCH=fréquence du notch,NOTCH FRÉQ.=fréquence du notch,DNF FRÉQ.=fréquence du notch,"
            + "NOTCH LARG.=largeur du notch,NOTCH LARGEUR=largeur du notch,LARGEUR NCH=largeur du notch,NOTCH NIV.=niveau du notch,BC=suppresseur de battements,BEAT CANC.=suppresseur de battements,BEAT CANCEL=suppresseur de battements,"
            + "ATT=atténuateur,ATT (ATTN)=atténuateur,IPO=préampli,IPO / AMP=préampli,PRÉAMPLI=préampli,P.AMP=préampli,AGC=A G C,AGC CSTE=constante A G C,ANT=antenne,ANTENNE TX=antenne d'émission,ANT RX=antenne de réception,ANT-RX=antenne de réception,"
            + "LOCK=verrouillage,F.LOCK=verrouillage,VOX=vox,!VOX=gain du vox,VOX GAIN=gain du vox,VOX DLY=délai du vox,VOX DÉLAI=délai du vox,DELAY (VOX)=délai du vox,ANTI VOX=anti vox,ANTI-VOX=anti vox,VOX SOURCE=source du vox,DATA VOX=vox data,"
            + "AT=boîte d'accord,TUNER=boîte d'accord,TUNE=boîte d'accord,TUNE (AT)=boîte d'accord,RIT / ΔTX=décalage R I T,RIT / XIT=décalage R I T,RIT HZ=décalage R I T,XIT HZ=décalage X I T,CLAR=clarifier,CLAR RX=clarifier réception,CLAR TX=clarifier émission,"
            + "!CLAR=décalage du clarifier,!CLAR RX=décalage du clarifier,CLAR HZ=décalage du clarifier,!CLAR TX=décalage du clarifier émission,COMP=compresseur,PROC=compresseur,!PROC=niveau du compresseur,COMP NIV.=niveau du compresseur,PROC NIV.=niveau du compresseur,"
            + "MONI=monitoring,!MONI=niveau du monitoring,MONI NIV.=niveau du monitoring,MONI NIVEAU=niveau du monitoring,TX MONI=niveau du monitoring,BK-IN=break in,BK DÉLAI=délai du break in,BK DLY=délai du break in,BK-IN DÉLAI=délai du break in,DELAY (BK-IN)=délai du break in,"
            + "QSK DÉLAI=délai du break in,KEYER=manipulateur,KEY=vitesse C W,SPEED=vitesse C W,VITESSE=vitesse C W,CW WPM=vitesse C W,PITCH=tonalité C W,PITCH CW=tonalité C W,CW PITCH=tonalité C W,TONE CW=tonalité C W,!TONALITÉ=tonalité C W,FIL=filtre,FILTRE FI=filtre,IF FIL=filtre,"
            + "FILTRE FI A / B=filtre,FIL / NAR=filtre,FILTRE DSP=forme du filtre,LARGEUR=largeur du filtre,LARGEUR FI=largeur du filtre,WIDTH=largeur du filtre,SHIFT=décalage du filtre,IF SHIFT=décalage du filtre,PBT INT.=P B T intérieur,PBT EXT.=P B T extérieur,NAR=filtre étroit,"
            + "CONT=contour,CONT/APF=contour,!CONT=fréquence du contour,APF=filtre A P F,APF (CW)=filtre A P F,!APF=réglage A P F,R.FIL=filtre de tête,R.FLT=filtre de tête,ROOFING=filtre de tête,MIC EQ=égaliseur du micro,EQ TX=égaliseur d'émission,EQ RX=égaliseur de réception,"
            + "PAS D'ACCORD DU POSTE=pas du poste,TONE N°=numéro de tonalité,CTCSS N°=numéro C T C S S,TSQL=squelch C T C S S,CANAL=canal mémoire,M.CH=canal mémoire,DUALWATCH=double écoute,SUB RX=récepteur secondaire,SOUS-RX=récepteur secondaire,DUAL RX=récepteur secondaire,"
            + "TX BPF=largeur d'émission,TX SSB=largeur d'émission,DATA=mode data,FT8/FT4...=mode F T 8,FT8/FT4 ...=mode F T 8,RELAIS (OS)=relais,DÉCALAGE FM=relais,SHIFT FM=relais,SHIFT RELAIS=relais,SHIFT RPT=relais,EXT-GND PA=commande d'ampli,FAST=pas rapide,FINE=réglage fin,"
            + "PORTEUSE (CAR)=porteuse,FIL BAS (SL)=coupure basse,LO/WIDTH=coupure basse,FIL HAUT (SH)=coupure haute,HI/SHIFT=coupure haute,SPOT=spot C W,C.S SPOT=spot C W,CW T.=calage C W,CW.T=calage C W,CW TUNE=calage C W,CW ZERO-BEAT=calage C W,TXW=écoute de la fréquence d'émission,"
            + "AUTO MODE=mode automatique,MUTE=sourdine,AF MUTE=sourdine,MUTE RX=sourdine,DNL NIV.=niveau D N L,DIGI-SEL NIV.=niveau digi sel,CTCSS FRÉQ.=fréquence C T C S S,TONE FRÉQ.=fréquence de tonalité,APF POS.=position A P F,VC-TUNE=présélecteur,TUNE DRIVE=puissance d'accord,CLASS-A=classe A,"
            + "CTCSS / DCS=squelch codé,MODE CTCSS / DCS=squelch codé,CTCSS / DCS RX=squelch codé réception,CTCSS / DCS TX=squelch codé émission,FILTRE 2E FI=filtre de deuxième F I,FILTRE 3E FI=filtre de troisième F I,CTRL / TX=bande de commande,MAX-PO=puissance maximale,"
            + "LOCK POTENTIOMÈTRES VERTICAUX=verrouillage des potentiomètres,BIN=binaural,SPEED MACROS=vitesse des macros,HAM / GEN=couverture,MODE B=mode secondaire,MODE SUB=mode secondaire,MODE VFO-B=mode secondaire,MODE SOUS-RX=mode secondaire,BEACON=balise,SCAN=balayage,VFO A / B=,VFO / MÉMOIRE=,MÉMOIRE / VFO=,FONCTION=,MENU A / B=");
        static string Table(string l, bool turn) { string n; return (turn && Names.TryGetValue("!" + l, out n)) || Names.TryGetValue(l, out n) ? n : null; }
        public static string NameOf(string label, bool turn) { return Table(label.ToUpperInvariant(), turn) ?? Speak(label); }      // touche connue par son seul libellé (IC-7760)
        // nom d'un réglage ; « secondaire » pour le second récepteur : libellé « … SUB » ou « … B », ou élément jumeau de même libellé (af et af2, nb et nbb)
        public static string Name(RadioDef d, Ctl c)
        {
            string l = !string.IsNullOrEmpty(c.DLabel) ? c.DLabel : !string.IsNullOrEmpty(c.Label) ? c.Label : c.Id; l = l.Replace("\r", "").Replace("\n", " ").Trim().ToUpperInvariant(); bool turn = c.K == Kind.Knob || c.K == Kind.Slide;
            string n = Table(l, turn); if (n == null) { Match m = Regex.Match(l, @"^([^/]+?) \(?(MAIN|SUB|A|B)\)?$"); if (m.Success && (n = Table(m.Groups[1].Value, turn)) != null) { string side = m.Groups[2].Value; return side == "SUB" || side == "B" ? n + " secondaire" : n; } }
            if (n == null) { l = Regex.Replace(l, @"\s*\([^()]*\)", ""); n = Table(l, turn) ?? Speak(l); } string b = Regex.Replace(c.Id ?? "", "(2|b|_s)$", ""); Ctl twin = b.Length > 0 && b != c.Id ? d.Find(b) : null;
            return twin != null && twin.K == c.K && (twin.DLabel ?? "") == (c.DLabel ?? "") ? n + " secondaire" : n;
        }

        // ------------------------------------------------------------ valeurs
        // le libellé d'un choix répète souvent le nom du réglage : « NB OFF » -> « arrêt », « ANT 1 » -> « 1 », « NB » seul -> « marche »
        static readonly Dictionary<string, string> Own = Map("agc=AGC,agc2=AGC,agcb=AGC,nb=NB,nbb=NB,nr=NR,apf=APF,notch=NT,nw=NCH,nwid=NOTCH,bc=BC,fil=FIL,xfil=FIL,nar=FIL,ant=ANT,antb=ANT,pre=PRÉAMP|PRE,ipo=AMP,ipo2=AMP,ipob=AMP,txbw=TX,dvox=DV,scanres=REPRISE,bi=BK-IN,att=ATT,data=DATA,memsel=MÉMOIRE,edsprx=EDSP RX,edsptx=EDSP TX,cont=CONT,contb=CONT,scpa=ATT,scpr=RBW,scpv=VBW,scpc=CENTRE");
        public static string Choice(Ctl c, Item it)
        {
            string own, s = it.Label; if (s == "IPO") return "coupé, I P O"; if (s == "GEN" && (c.Id ?? "").StartsWith("band")) return "hors bande amateur"; if (!Own.TryGetValue(c.Id ?? "", out own)) return Speak(s); s = Regex.Replace(s, "^(" + own + @")(?=$|[ \d-])[ -]*", "");
            if (s.Length == 0) return "marche"; if (s == it.Label || s.Length > 1) return Speak(s);
            switch (s) { case "F": return "rapide"; case "S": return "lent"; case "W": return "large"; case "M": return "moyen"; case "N": return "étroit"; } return Speak(s);      // AGC-F, NCH W : une seule lettre après le nom
        }
        // valeur d'un réglage telle qu'elle est affichée sur la face, en mots ; null = rien à dire
        public static string Value(Rig r, Ctl c) { return Value(r, c, r.Get(c.Id)); }
        public static string Value(Rig r, Ctl c, string v)
        {
            if (v == null) return null; int n;
            if (c.K == Kind.Toggle) return c.IsOn(v) ? "marche" : c.Id == "proc" && v == "2" && r.Def.Fk == "ft2000" ? "égaliseur du micro" : "arrêt";      // FT-2000 : la touche PROC a trois états
            if (c.K == Kind.Choice) { Item[] l = c.AllItems; int i = Item.At(l, v); return i < 0 ? null : Choice(c, l[i]); }
            if ((c.K != Kind.Knob && c.K != Kind.Slide) || !int.TryParse(v, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out n)) return null;
            string t = Shown(r, c, n); if (string.IsNullOrEmpty(t)) return null; return Speak(t.StartsWith("+") ? t.Substring(1) : t);
        }
        // ce que la face montre pour la valeur n d'un potentiomètre (« 50 W », « 2400 Hz »)
        public static string Shown(Rig r, Ctl c, int n) { return Width(r, c, n) ?? HW.FmtVal(c, n, r); }
        // Largeur du filtre que le poste donne par un numéro : dite en hertz. Icom, commande 1A 03 des manuels CI-V : 0 à 9 = 50 à 500 Hz, 10 à 40 = 600 à 3600 Hz ; en AM, 0 à 49 = 200 Hz à 10 kHz ; fixe en FM et en numérique ("" = rien à dire).
        // Elecraft (BW) : en dizaines de hertz. null = réglage que HamRadioLink affiche déjà en clair.
        static string Width(Rig r, Ctl c, int n)
        {
            if (c.Id == "bw") return n * 10 + " Hz"; if (c.Id != "fwid") return null; Ctl m = ModeCtl(r); string v = m != null ? r.Get(m.Id) : null, l = ""; if (v != null) foreach (Item it in m.AllItems) if (it.Match(v)) { l = it.Label ?? ""; break; }
            return l.Contains("FM") || l == "DV" || l == "DD" ? "" : (l.Contains("AM") ? (n + 1) * 200 : n < 10 ? (n + 1) * 50 : n * 100 - 400) + " Hz";
        }
        // un nom et une valeur, sans répéter le nom : « préampli plus externe » et non « préampli préampli plus externe »
        public static string Join(string n, string v) { return n.Length == 0 || v == n || v.StartsWith(n + " ") ? v : n + " " + v; }
        public static string Setting(Rig r, Ctl c) { string v = Value(r, c); return v == null ? null : Join(Name(r.Def, c), v); }

        // ------------------------------------------------------------ VFO et mode actifs
        public static Ctl FreqCtl(Rig r) { return r.ActiveFreq; }
        public static Ctl ModeCtl(Rig r) { Ctl f = FreqCtl(r); Ctl m = f != null && !string.IsNullOrEmpty(f.Ref) ? r.Def.Find(f.Ref) : null; if (m == null || r.Get(m.Id) == null) m = r.Def.Find("md0"); return m != null && m.K == Kind.Choice ? m : null; }
        static Ctl modeCtl; static string modeRaw, modeText;      // demandé dix fois par seconde : refait seulement quand le poste change de mode
        public static string Mode(Rig r) { Ctl m = ModeCtl(r); if (m == null) return null; string v = r.Get(m.Id); if (m != modeCtl || v != modeRaw || v == null) { modeCtl = m; modeRaw = v; modeText = Value(r, m); } return modeText; }
        // « FT-2000 / FT-2000D » -> « F T 2000 », « TS-590S/SG » -> « T S 590 », « IC-706MKIIG » -> « I C 706 mark 2 G »
        public static string RadioName(RadioDef d)
        {
            string s = Regex.Replace(CmdServer.ModelName(d), @"\s*\([^()]*\)", ""), port = ""; if (s.EndsWith(" Portable")) { port = " portable"; s = s.Substring(0, s.Length - 9); } int i = s.IndexOf('/'); if (i > 0) s = Regex.Replace(s.Substring(0, i).Trim(), @"(?<=\d)[A-Z]+$", "");
            s = s.Replace("FTdx", "FTDX").Replace("Mark-V", " MARK 5").Replace("MKII", " MARK 2 ").Replace("MK2", " MARK 2").Replace("PROIII", " PRO 3").Replace("PROII", " PRO 2").Replace("GXII", "GX 2"); return Speak(s.Trim()) + port;
        }
        public static string Swr(double q) { return q >= 10 ? "supérieur à 10" : Number(q.ToString("0.0", CultureInfo.InvariantCulture)); }
        // texte d'une alerte ou d'un message d'état : sigles épelés, unités et nombres en mots, tirets en pauses ; les précisions entre parenthèses restent à l'écran
        public static string Message(string t)
        {
            t = Regex.Replace(Regex.Replace(t ?? "", @"\s*\([^()]*\)", ""), @"\s*[—–]\s*", ", "); t = Regex.Replace(t, @"(\d+)\s*s\b", "$1 secondes"); t = Regex.Replace(t, @"(\d+)\s*min\b", "$1 minutes"); t = Regex.Replace(t, @"(\d+)\s*W\b", "$1 watts"); t = Regex.Replace(t, @"\d+[.,]\d+", delegate(Match m) { return Number(m.Value); }); t = Regex.Replace(t, @"(\d+)\s*%", "$1 pour cent");
            t = Regex.Replace(t, @"\bALERTE\b", "Alerte"); t = Regex.Replace(t, @"\bAMPLI\b", "Ampli"); t = Regex.Replace(t, @"\bROS\b", "R O S"); t = Regex.Replace(t, @"\bCOM(\d+)", "com $1"); t = Regex.Replace(t, @"\bCAT\b", "cat"); return Regex.Replace(Regex.Replace(t, @"(\s*,)+\s*(?=[.,:;]|$)", ""), @"\s+", " ").Trim(' ', ',', '.');
        }
    }
}
