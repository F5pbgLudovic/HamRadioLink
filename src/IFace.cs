using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace HamRadioLink
{
    // Faces avant des Icom récents rangées comme les vrais postes (cadres : alimentation / émission, écran, accord, VFO / RIT, bande / mode, émission / micro, réception, filtres / DSP, scope, mémoires).
    // Appelé à la fin de Icom(IM m) (IcomFam.cs), avant Fin() : les ids existants sont gardés, seuls les cadres et les positions changent ; les touches ajoutées citent leur commande CI-V dans leur Hint
    // (manuel CI-V du poste, catalogue CivCatalogs) et sont retirées si le catalogue du poste ne les connaît pas. Un méthode par poste dans IFace_ia2.cs.
    public static partial class Radios
    {
        static bool IFHandles(string k) { return k == "ic7610" || k == "ic9700" || k == "ic705" || k == "ic7300" || k == "ic7300mk2" || k == "ic905" || k == "ic7100" || k == "ic7000" || k == "ic7410" || k == "ic7850" || k == "ic7851"; }
        static void IFace(RadioDef r, IM m)
        {
            switch (m.Key)
            {
                case "ic7610": IFace_ic7610(r, m); break;
                case "ic9700": IFace_ic9700(r, m); break;
                case "ic705": IFace_ic705(r, m); break;
                case "ic7300": IFace_ic7300(r, m); break;
                case "ic7300mk2": IFace_ic7300mk2(r, m); break;
                case "ic905": IFace_ic905(r, m); break;
                case "ic7100": IFace_ic7100(r, m); break;
                case "ic7000": IFace_ic7000(r, m); break;
                case "ic7410": IFace_ic7410(r, m); break;
                case "ic7850": case "ic7851": IFace_ic7851(r, m); break;
                case "ic7760": IFace_ic7760(r, m); break;
            }
        }

        // ---------------------------------------------------------------------------------------------------- outils
        static CivSim IFSim(RadioDef r)
        {
            RadioDef probe = new RadioDef(); probe.Key = r.Key; probe.Civ = r.Civ; probe.CivCat = r.CivCat; probe.FreqDigits = r.FreqDigits; probe.IdAnswer = r.IdAnswer;
            return new CivSim(probe, new List<string>(), new List<string>(), new Dictionary<string, string>());
        }
        // ajoute un élément seulement si le catalogue CI-V du poste connaît sa commande (poste sans catalogue propre : sur la foi du manuel cité dans le Hint)
        static Ctl IFKeep(RadioDef r, IM m, Ctl c, bool trust)
        {
            if (!trust && c.HasCat && !CivConforms(IFSim(r), c)) { r.C.Remove(c); r.Notes.Add("IF : " + c.Id + " absent du catalogue CI-V du poste, non ajouté"); return null; }
            return c;
        }
        static Ctl IFTog(RadioDef r, IM m, string id, string label, string set, string read, string parse, string on, string off, string hint, int period)
        {
            if (r.Find(id) != null) return null; Ctl c = new Bld(r).Tog(id, label, 0, 0, 104, 40, set, read, parse, on, off); c.Hint = hint; c.Period = period; return IFKeep(r, m, c, false);
        }
        static Ctl IFAct(RadioDef r, IM m, string id, string label, string send, string hint)
        {
            if (r.Find(id) != null) return null; Ctl c = new Bld(r).Act(id, label, 0, 0, 104, 40, send); c.Hint = hint; return IFKeep(r, m, c, false);
        }
        static Ctl IFRow(RadioDef r, IM m, string id, string label, int w, string items, string set, string read, string parse, string hint, int period)
        {
            if (r.Find(id) != null) return null; Ctl c = new Bld(r).Row(id, label, 0, 0, w, 40, 1, items, set, read, parse); c.Hint = hint; c.Period = period; return IFKeep(r, m, c, false);
        }
        static Ctl IFKnob(RadioDef r, IM m, string id, string label, int min, int max, string set, string read, string parse, string fmt, string hint)
        {
            if (r.Find(id) != null) return null; Ctl c = new Bld(r).Knob(id, label, 0, 0, 80, 90, min, max, set, read, parse, fmt); c.Hint = hint; c.Period = 4000; return IFKeep(r, m, c, false);
        }
        // ajouts communs aux Icom récents (chacun filtré par le catalogue du poste)
        static void IFExtras(RadioDef r, IM m, bool own)
        {
            bool dual = r.Find("vsel") != null; bool fmBand = m.Bands.IndexOf('V') >= 0 || m.Bands.IndexOf('U') >= 0;
            IFRow(r, m, "fil", "FILTRE FI", 300, "FIL1=01,FIL2=02,FIL3=03", "06@{v};", "04;", "^0[14][0-9A-F]{2}(?<v>0[1-3]);$", "Touche FILTER : choix de FIL1 / FIL2 / FIL3 du mode courant. Lecture 04 (mode + filtre), écriture 06 mm ff avec le mode relu (manuel CI-V : 06 = mode + filtre).", 2500);
            IFKnob(r, m, "fwid", "LARGEUR FI", 0, 49, "1A03{v:2};", "1A03;", @"^1A03(?<v>\d{2,4});$", "raw", "Largeur du filtre sélectionné 1A 03 (00 à 49 ; SSB / CW : 50 à 500 Hz par 50 Hz puis 600 à 3600 Hz par 100 Hz ; AM : 200 Hz à 10 kHz) : touche FILTER + bouton MULTI.");
            IFKnob(r, m, "agct", "AGC CSTE", 0, 13, "1A04{v:2};", "1A04;", @"^1A04(?<v>\d{2,4});$", "raw", "Constante de temps de l'AGC du mode courant 1A 04 : 00 = OFF, 01 à 13 = 0,1 s à 6,0 s.");
            bool noSc = m.Key == "ic705" || m.Key == "ic905";   // catalogue IC-705 / 905 : 0E / 09 / 0A pas assez détaillés pour le simulateur strict
            if (!noSc) IFRow(r, m, "scan", "SCAN", 460, "STOP=00,PROG=02,F=03,MÉM=22", "0E{v};", "", "", "Balayage 0E (manuel CI-V) : 00 arrêt, 02 programmé, 03 F (Δ), 22 mémoires.", 0);
            if (!noSc) IFAct(r, m, "v2m", "VFO>MÉM", "09;", "Écrit le VFO dans le canal mémoire courant (commande 09, manuel CI-V ; touche M-IN).");
            if (!noSc) IFAct(r, m, "m2v", "MÉM>VFO", "0A;", "Copie le canal mémoire dans le VFO (commande 0A, manuel CI-V ; touche MW / M>V).");
            if (!dual) IFRow(r, m, "vab", "VFO A / B", 224, "VFO A=00,VFO B=01", "07{v};", "", "", "Choix du VFO A ou B (commande 07 00 / 07 01, manuel CI-V ; touche A/B).", 0);
            if (own && m.Key != "ic7300mk2") IFRow(r, m, "ant", "ANTENNE", 224, m.Key == "ic7610" ? "ANT1=0000,ANT2=0100" : "ANT1=00,ANT2=01", "12{v};", "", "", "Sélection de l'antenne 12 00 (ANT1) / 12 01 (ANT2) (manuel CI-V ; touche ANT) ; le poste n'est pas relu.", 0);
            if (own && r.Find("tstep") == null) { Ctl c = new Bld(r).Cho("tstep", "PAS DU POSTE", 0, 0, 136, 56, IcTstep(m.Key, "OFF=00,100 Hz=01,500 Hz=02,1 kHz=03,5 kHz=04,6.25 kHz=05,8.33 kHz=06,9 kHz=07,10 kHz=08,12.5 kHz=09,20 kHz=10,25 kHz=11,50 kHz=12,100 kHz=13"), "10{v};", "10;", @"^10(?<v>\d{2});$"); c.Hint = "Pas d'accord du poste 10 (manuel CI-V : 00 = OFF, 01 = 100 Hz ... 13 = 100 kHz)."; c.Period = 4000; IFKeep(r, m, c, false); }
            if (!own) { IFAct(r, m, "speech", "ANNONCE", "1300;", "Annonce vocale de la fréquence, du mode et du S-mètre (commande 13 00, manuel d'utilisation IC-7850 / 7851, tableau des commandes p. 18-3)."); if (dual) IFTog(r, m, "trk", "TRACKING", "165E{v};", "165E;", @"^165E(?<v>0[01]);$", "01", "00", "Suivi MAIN / SUB (16 5E, tableau des commandes du manuel IC-7850 / 7851 p. 18-4).", 4000); return; }
            if (fmBand) IFTog(r, m, "rptr", "TONE", "1642{v};", "1642;", @"^1642(?<v>0[01]);$", "01", "00", "Tonalité du répéteur 16 42.", 4000);
            if (fmBand) IFTog(r, m, "tsql", "TSQL", "1643{v};", "1643;", @"^1643(?<v>0[01]);$", "01", "00", "Squelch à tonalité 16 43.", 4000);
            if (fmBand) IFTog(r, m, "dtcs", "DTCS", "164B{v};", "164B;", @"^164B(?<v>0[01]);$", "01", "00", "DTCS 16 4B.", 4000);
            if (fmBand) IFRow(r, m, "dup", "DUPLEX", 224, "SIMPLEX=10,DUP-=11,DUP+=12", "0F{v};", "", "", "Décalage de répéteur 0F 10 / 11 / 12 (manuel CI-V).", 0);
            if (m.Key == "ic9700") IFTog(r, m, "dws", "DUALWATCH", "1659{v};", "1659;", @"^1659(?<v>0[01]);$", "01", "00", "Dualwatch 16 59 (IC-9700).", 4000);
            if (m.Key == "ic9700") IFTog(r, m, "sat", "SATELLITE", "165A{v};", "165A;", @"^165A(?<v>0[01]);$", "01", "00", "Mode satellite 16 5A (IC-9700).", 4000);
            IFAct(r, m, "speech", "ANNONCE", "1300;", "Annonce vocale de la fréquence, du mode et du S-mètre (commande 13 00, touche SPEECH/LOCK).");
            if (dual) IFTog(r, m, "trk", "TRACKING", "165E{v};", "165E;", @"^165E(?<v>0[01]);$", "01", "00", "Suivi MAIN / SUB (16 5E).", 4000);
            IFTog(r, m, "scpt", "SCOPE TX", "271B{v};", "271B;", @"^271B(?<v>0[01]);$", "01", "00", "Scope pendant l'émission 27 1B (mode CENTER).", 4000);
            IFRow(r, m, "scpr", "RBW", 340, "LARGE=00,MOYEN=01,ÉTROIT=02", "271F00{v};", "271F00;", @"^271F00(?<v>0[0-2]);$", "Résolution du scope 27 1F : 00 large, 01 moyen, 02 étroit.", 4000);
            if (dual) IFTog(r, m, "scpsel", "SCOPE SUB", "2712{v};", "2712;", @"^2712(?<v>0[01]);$", "01", "00", "Scope du récepteur SUB 27 12 (00 MAIN, 01 SUB).", 4000);
            if (dual) IFTog(r, m, "scpdual", "SCOPE x2", "2713{v};", "2713;", @"^2713(?<v>0[01]);$", "01", "00", "Scope double 27 13 (00 simple, 01 double).", 4000);
        }

        // type de case : taille naturelle d'un élément dans un cadre
        static void IFSize(Ctl c, ref int w, ref int h)
        {
            switch (c.K)
            {
                case Kind.Toggle: case Kind.Action: w = 104; h = 36; break;
                case Kind.Knob: w = 80; h = 88; break;
                case Kind.Choice: if (c.Row) { w = Math.Max(c.W, 120); h = Math.Max(c.H, 36); } else { w = 136; h = 56; } break;
                case Kind.Led: w = 110; h = 26; break;
                default: w = c.W; h = c.H; break;
            }
        }
        // pose les éléments « id », « id:largeur:hauteur » de gauche à droite (retour à la ligne : « / » ou débordement) ; renvoie le bas
        static int IFFlow(RadioDef r, int x0, int y0, int wMax, string spec)
        {
            int x = x0, y = y0, rowH = 0, bottom = y0; const int gap = 5;
            foreach (string seg in spec.Split('/'))
            {
                if (x > x0) { y += rowH + gap; x = x0; rowH = 0; }
                foreach (string s in seg.Split(','))
                {
                    if (s.Length == 0) continue; string[] p = s.Split(':'); Ctl c = r.Find(p[0]); if (c == null || c.Hidden) continue;
                    int w = 0, h = 0; IFSize(c, ref w, ref h); if (p.Length > 1) w = int.Parse(p[1]); if (p.Length > 2) h = int.Parse(p[2]); if (w > wMax) w = wMax;
                    if (x > x0 && x + w > x0 + wMax) { y += rowH + gap; x = x0; rowH = 0; }
                    c.X = x; c.Y = y; c.W = w; c.H = h; x += w + gap; rowH = Math.Max(rowH, h); bottom = Math.Max(bottom, y + h);
                }
            }
            return bottom;
        }
        // cadre + éléments ; hMin = hauteur minimale (0 = juste ce qu'il faut) ; renvoie le bas du cadre (y du cadre si rien ne s'y trouve)
        static int IFBox(RadioDef r, List<Ctl> frames, string id, string title, int x, int y, int w, int hMin, string spec)
        {
            int bottom = IFFlow(r, x + 14, y + 26, w - 28, spec); bool any = bottom > y + 26; if (!any && hMin == 0) return y;
            int h = Math.Max(hMin, bottom + 10 - y); Ctl f = new Ctl(); f.K = Kind.Frame; f.Id = id; f.Label = title; f.Local = true; f.X = x; f.Y = y; f.W = w; f.H = h; frames.Add(f); return y + h;
        }
        static void IFPrefix(RadioDef r, string id, string prefix)
        {
            Ctl c = r.Find(id); if (c == null || c.Items == null || c.Items.Length == 0) return; string[] it = c.Items.Split(','); for (int i = 0; i < it.Length; i++) it[i] = prefix + it[i]; c.Items = string.Join(",", it);
        }
        static void IFItems(RadioDef r, string id, string items) { Ctl c = r.Find(id); if (c != null && c.Items.Length > 0) c.Items = items; }
        static string IFSpec(Dictionary<string, string> o, string k, string d) { string v; return o != null && o.TryGetValue(k, out v) ? v : d; }

        // Disposition commune. Rangée du haut (alimentation / émission, écran, accord, VFO / RIT) puis trois colonnes (bande / mode + émission, réception + filtres, scope + mémoires / outils).
        // over : spécifications propres au poste (clés pwr, vfo, mode, tx, rx, flt, scope, mem, et t_<clé> pour le titre).
        static void IFLayout(RadioDef r, IM m, Dictionary<string, string> over)
        {
            r.C.RemoveAll(delegate(Ctl c) { return c.K == Kind.Frame; });
            foreach (Ctl c in r.C) { c.Hidden = false; c.X = -1000; }
            List<Ctl> fr = new List<Ctl>(); bool dual = r.Find("vsel") != null; const int top = 124, topH = 340;
            string rowSub = dual ? "MAIN" : "VFO";
            // ---- écran : fréquences, S-mètre, vumètres Po / SWR / ALC / COMP / Vd / Id, voyants
            Ctl fa = r.Find("fa"), fb = r.Find("fb");
            if (fa != null) { fa.X = 240; fa.Y = 150; fa.H = 150; fa.W = fb != null ? 520 : 806; }
            if (fb != null) { fb.X = 770; fb.Y = 150; fb.H = 150; fb.W = 282; }
            { int ky = 310; foreach (string id in new[] { "sm", "po", "swr", "alc" }) { Ctl c = r.Find(id); if (c == null) continue; c.X = 240; c.Y = ky; c.W = 480; c.H = 34; ky += 38; } }   // sous le grand S-mètre (comme avant : le grand S-mètre recouvre S, Po, SWR, ALC)
            { int ky = 310; foreach (string id in new[] { "compm", "vdd", "idd" }) { Ctl c = r.Find(id); if (c == null) continue; c.X = 736; c.Y = ky; c.W = 316; c.H = 34; ky += 38; } }
            IFPos(r, "l_busy", 736, 426, 100, 26); IFPos(r, "l_tx", 844, 426, 100, 26); IFPos(r, "l_ovf", 952, 426, 100, 26);
            Ctl big = r.Find("bigmeter"); if (big != null) { big.X = 240; big.Y = 310; }
            IFPos(r, "dial", 1096, 152, 250, 250); IFPos(r, "step", 1096, 410, 250, 40);
            Ctl f1 = new Ctl(); f1.K = Kind.Frame; f1.Id = "f_scr"; f1.Label = dual ? "ÉCRAN (MAIN / SUB)" : "ÉCRAN"; f1.Local = true; f1.X = 226; f1.Y = top; f1.W = 840; f1.H = topH; fr.Add(f1);
            Ctl f2 = new Ctl(); f2.K = Kind.Frame; f2.Id = "f_dial"; f2.Label = "VFO"; f2.Local = true; f2.X = 1076; f2.Y = top; f2.W = 290; f2.H = topH; fr.Add(f2);
            // ---- haut gauche et haut droite
            IFBox(r, fr, "f_pwr", IFSpec(over, "t_pwr", "ALIMENTATION / ÉMISSION"), 10, top, 206, topH, IFSpec(over, "pwr", "onoff:86:36,poff:86:36/ptt:178:60/tuner:86:36,tune:86:36/vox:86:36,lock:86:36/comp:86:36,mon:86:36/bk:178:52"));
            IFBox(r, fr, "f_vfo", IFSpec(over, "t_vfo", "VFO / RIT / XIT / SPLIT"), 1376, top, 474, topH, IFSpec(over, "vfo", "split,swap,a2b,dw/rit,xit,ritclr,xfc/vsel:224:36,data:108:36/vab:224:36,vfom,memm/ritv"));
            // ---- colonne 1 : bande / mode, émission
            int y1 = top + topH + 8;
            y1 = IFBox(r, fr, "f_mode", "BANDE / MODE / FILTRE", 10, y1, 630, 0, IFSpec(over, "mode", "band:602:52/md0:602:90/fil:300:36")) + 8;
            y1 = IFBox(r, fr, "f_tx", "ÉMISSION / MICRO / CW", 10, y1, 630, 0, IFSpec(over, "tx", "mic,pwr,compl,voxl,monl,drive,ovox/ks,kp,bkd,dim,txbw:230:36")) + 8;
            // ---- colonne 2 : réception, filtres / DSP
            int y2 = top + topH + 8;
            y2 = IFBox(r, fr, "f_rx", "RÉCEPTION (AF / RF / SQL, ATT, PRÉAMPLI, AGC, NB / NR / NOTCH)", 650, y2, 600, 0, IFSpec(over, "rx", "af,rf,sql,nbl,nrl,notchf/att,pre,agc,nb/nr,notch,mnotch,ippl,afm/dsel,antrx,trk")) + 8;
            y2 = IFBox(r, fr, "f_flt", "FILTRES / DSP (PBT, largeur, AGC)", 650, y2, 600, 0, IFSpec(over, "flt", "pbt1,pbt2,fwid,agct,apfl,dsell/apf:300:36,tpf/ftype:224:36,nwid:300:36")) + 8;
            // ---- colonne 3 : scope, mémoires / outils
            int y3 = top + topH + 8;
            y3 = IFBox(r, fr, "f_scope", "SCOPE / SPECTRE", 1260, y3, 590, 0, IFSpec(over, "scope", "scp,scpt,scph,scpsel,scpdual/scpm:460:36/scps:165:36,scpv:165:36,scpr:220:36/scpsp:560:36")) + 8;
            string memSpec = IFSpec(over, "mem", "vmem:560:36/scan:460:36/v2m,m2v,tstep,ant:224:36/icmenu,speech,rptr,tsql,dtcs/dup:224:36,dws,sat");
            { HashSet<string> inMem = new HashSet<string>(); foreach (string t in memSpec.Replace('/', ',').Split(',')) inMem.Add(t.Split(':')[0]);
              string left = ""; foreach (Ctl c in r.C) if (c.K != Kind.Frame && c.X == -1000 && !inMem.Contains(c.Id) && !c.Id.StartsWith("l_")) left += (left.Length > 0 ? "," : "") + c.Id;
              if (left.Length > 0) memSpec += "/" + left; }
            y3 = IFBox(r, fr, "f_mem", "MÉMOIRES / SCAN / OUTILS", 1260, y3, 590, 0, memSpec) + 8;
            // tout élément resté sans place (id non listé) : rangé dans OUTILS plus bas
            r.C.InsertRange(0, fr);
            // zone libre en bas à droite (TUNE, MENU...) : cadre OUTILS jusqu'au bas de la face
            Ctl fo = null; foreach (Ctl f in fr) if (f.Id == "f_mem") fo = f; int lastBottom = Math.Max(y3, 0);
            if (fo != null) fo.H = Math.Max(fo.H, 975 - fo.Y);
        }
        static void IFPos(RadioDef r, string id, int x, int y, int w, int h) { Ctl c = r.Find(id); if (c == null) return; c.X = x; c.Y = y; c.W = w; c.H = h; }
        // éléments qui n'ont pas trouvé de place (hors face) : signalés dans les notes du poste
        static void IFCheck(RadioDef r)
        {
            List<Ctl> dead = new List<Ctl>();
            foreach (Ctl c in r.C)
                if (c.K != Kind.Frame && !c.Hidden && (c.X < 0 || c.X + c.W > 1860 || c.Y + c.H > 982)) { r.Notes.Add(c.Id + " (" + c.Label + ") : sans place sur la face, retiré"); dead.Add(c); }
            foreach (Ctl c in dead) r.C.Remove(c);
        }
    }
}
