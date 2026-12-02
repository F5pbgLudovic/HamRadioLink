using System;
using System.Collections.Generic;
using System.Text;

namespace HamRadioLink
{
    public static partial class Radios
    {
        // ---------------------------------------------------------------------------------------------- éléments ajoutés (appelés par IcAdd, filtrés ensuite par le catalogue du poste)
        static void IaAdd(RadioDef r, string f, string k)
        {
            switch (f)
            {
                case "nbl": if (r.Find("nbl") == null) IcKnob(r, "nbl", "NB niv.", 0, 255, "1412{v:4};", "1412;", @"^1412(?<v>\d{4});$", "pct", "Niveau du NB 14 12 : 0000 à 0255 (manuel CI-V du poste)."); break;
                case "nrl": if (r.Find("nrl") == null) IcKnob(r, "nrl", "NR niv.", 0, 255, "1406{v:4};", "1406;", @"^1406(?<v>\d{4});$", "pct", "Niveau du NR 14 06 : 0000 à 0255 (manuel CI-V du poste)."); break;
                case "bal": IcKnob(r, "bal", "BAL", 0, 255, "1410{v:4};", "1410;", @"^1410(?<v>\d{4});$", "raw", "Balance MAIN / SUB 14 10 : 0000 = MAIN, 0128 = centre, 0255 = SUB (manuel CI-V)."); break;
                case "fwid2":
                    IcKnob(r, "fwid", "LARGEUR", 0, 40, "1A02{v:2};", "1A02;", @"^1A02(?<v>\d{2,4});$", "raw", "Largeur du filtre sélectionné 1A 02 (manuel IC-7200 p. 89) : SSB / CW / RTTY 00 = 50 Hz à 40 = 3600 Hz, AM 00 = 200 Hz à 39 = 8 kHz.");
                    break;
                case "mw":
                    IcAct(r, "mwr", "MÉM. ÉCRIRE", "09;", "Écrit la fréquence et le mode dans le canal de mémoire sélectionné (commande 09, manuel CI-V).").Tip = "Commande 09 : écrase le canal de mémoire sélectionné.";
                    IcAct(r, "m2v", "MÉM. > VFO", "0A;", "Copie le canal de mémoire dans le VFO (commande 0A, manuel CI-V).");
                    IcAct(r, "mclr", "MÉM. EFFACER", "0B;", "Efface le canal de mémoire sélectionné (commande 0B, manuel CI-V).").Tip = "Commande 0B : efface le canal de mémoire sélectionné.";
                    break;
                case "scan":
                    IcAct(r, "scs", "SCAN STOP", "0E00;", "Arrêt du balayage (0E 00, manuel CI-V).");
                    IcAct(r, "scp1", "SCAN PROG/MÉM", "0E01;", "Balayage programmé / mémoires (0E 01, manuel CI-V).");
                    IcAct(r, "scp2", "SCAN PROG", "0E02;", "Balayage programmé (0E 02, manuel CI-V).");
                    IcAct(r, "scm", "SCAN MÉM", "0E22;", "Balayage des mémoires (0E 22, manuel CI-V).");
                    break;
                case "tstep2":
                    {
                        string it = "10 Hz=00,100 Hz=01,1k=02,5k=03,9k=04,10k=05,12.5k=06,20k=07,25k=08";
                        if (k == "ic7200") it = "10 Hz=00,100 Hz=01,1k=02,5k=03,9k=04,10k=05";
                        else if (k == "ic7700" || k == "ic7800" || k == "ic7850" || k == "ic7851") it = "OFF=00,100 Hz=01,1k=02,5k=03,9k=04,10k=05,12.5k=06,20k=07,25k=08";
                        else if (k == "ic9100") it = "10=00,100=01,1k=02,5k=03,6.25k=04,9k=05,10k=06,12.5k=07,20k=08,25k=09,50k=10,100k=11,1M=12";
                        else if (k == "ic756") it = "10 Hz=00,1k=01,5k=02,9k=03,10k=04";
                        else if (k == "ic756pro" || k == "ic756proii" || k == "ic756proiii") it = "10 Hz=00,100 Hz=01,1k=02,5k=03,9k=04,10k=05,12.5k=06,20k=07,25k=08";
                        else if (k == "ic718") it = "10 Hz=00,100 Hz=01,1k=02,5k=03,9k=04,10k=05,100k=06";
                        else if (k == "ic706" || k == "ic706mkii" || k == "ic706mkiig" || k == "ic703") it = "10 Hz=00,100 Hz=01,1k=02,5k=03,9k=04,10k=05,12.5k=06,20k=07,25k=08,100k=09";
                        Ctl c = new Bld(r).Row("tstep2", "PAS DU POSTE", 0, 0, 580, 40, 1, it, "10{v};", "", ""); c.Hint = "Pas d'accord du poste, commande 10 (manuel CI-V : un code par pas, le poste ne le relit pas)."; IcTag(c, "cell2", 0);
                    }
                    break;
                case "moni2": IcCell(r, "mon", "MONI", "1645{v};", "1645;", @"^1645(?<v>0[01]);$", "01", "00", "Moniteur d'émission 16 45."); break;
            }
        }

        // ---------------------------------------------------------------------------------------------- rangement par cadres de la colonne de droite
        // spec : « TITRE:id,id,id;TITRE2:... » ; « * » = tous les éléments restants. Les anciens cadres f_vfo et f_ext sont réutilisés (ids gardés).
        static void IaLay(RadioDef r, string spec)
        {
            int fx = 1240, fw = 610, top = 124, limit = 975, gap = 4;
            List<Ctl> all = new List<Ctl>(); Ctl oldA = r.Find("f_vfo"), oldB = r.Find("f_ext");
            foreach (Ctl c in r.C) if (c.K != Kind.Frame && !c.Hidden && c.Id != "tune") all.Add(c);
            List<string[]> secs = new List<string[]>(); foreach (string s in spec.Split(';')) { int i = s.IndexOf(':'); if (i > 0) secs.Add(new string[] { s.Substring(0, i), s.Substring(i + 1) }); }
            List<KeyValuePair<string, List<Ctl>>> groups = new List<KeyValuePair<string, List<Ctl>>>(); List<Ctl> taken = new List<Ctl>();
            foreach (string[] s in secs)
            {
                List<Ctl> g = new List<Ctl>();
                if (s[1] == "*") { foreach (Ctl c in all) if (!taken.Contains(c) && c.X >= 1200 && c.Y >= top && c.Y < limit) g.Add(c); }
                else foreach (string id in s[1].Split(',')) { Ctl c = all.Find(delegate(Ctl q) { return q.Id == id; }); if (c != null && !taken.Contains(c)) g.Add(c); }
                taken.AddRange(g);
                if (g.Count > 0) groups.Add(new KeyValuePair<string, List<Ctl>>(s[0] == "*" ? "AUTRES" : s[0], g));
            }
            foreach (Ctl o in new Ctl[] { oldA, oldB }) if (o != null) r.C.Remove(o);
            List<Ctl> newTexts = new List<Ctl>();
            int y = top, n = 0; List<Ctl> frames = new List<Ctl>();
            foreach (KeyValuePair<string, List<Ctl>> g0 in groups)
            {
                KeyValuePair<string, List<Ctl>> g = g0; bool opt = g.Key.StartsWith("?"); if (opt) g = new KeyValuePair<string, List<Ctl>>(g.Key.Substring(1), g.Value);
                int[] save = new int[g.Value.Count * 2]; for (int q = 0; q < g.Value.Count; q++) { save[q * 2] = g.Value[q].X; save[q * 2 + 1] = g.Value[q].Y; } int nT = newTexts.Count, yy = y;
                Ctl f = n == 0 && oldA != null ? oldA : (n == 1 && oldB != null ? oldB : new Ctl()); f.K = Kind.Frame; f.Local = true; f.Id = n == 0 && oldA != null ? "f_vfo" : (n == 1 && oldB != null ? "f_ext" : "f_ia" + n); f.Label = g.Key;
                List<Ctl> items = new List<Ctl>(); foreach (Ctl c in g.Value) if (c.K == Kind.Knob) { c.W = 74; c.H = 84; items.Add(c); } foreach (Ctl c in g.Value) if (c.K != Kind.Knob) { if (c.K != Kind.Meter && c.H == 40) c.H = 36; items.Add(c); }
                int ix = fx + 12, iw = fw - 24, x = ix, ry = y + 24, rh = 0;
                foreach (Ctl c in items)
                {
                    bool lab = c.Row && c.K == Kind.Choice && !string.IsNullOrEmpty(c.Label); int h = c.H + (lab ? 18 : 0);
                    if (x > ix && x + c.W > ix + iw) { x = ix; ry += rh + gap; rh = 0; }
                    if (lab) { Ctl t = new Ctl(); t.K = Kind.Text; t.Local = true; t.Id = "t_" + c.Id; t.Label = c.Label; t.X = x; t.Y = ry; t.W = c.W; t.H = 17; newTexts.Add(t); c.X = x; c.Y = ry + 18; }
                    else { c.X = x; c.Y = ry; }
                    x += c.W + gap; rh = Math.Max(rh, h);
                }
                int bottom = ry + rh + 8;
                if (opt && bottom > 900) { newTexts.RemoveRange(nT, newTexts.Count - nT); IaToRx(r, g.Value, taken); continue; }
                f.X = fx; f.Y = y; f.W = fw; f.H = bottom - y; frames.Add(f); y = bottom + 4; n++;
            }
            if (y - 4 > limit + 5) r.Notes.Add("colonne de droite : " + (y - 4) + " px au lieu de " + limit + " : rangement trop haut");
            r.C.AddRange(newTexts);
            for (int i = frames.Count - 1; i >= 0; i--) r.C.Insert(0, frames[i]);
        }

        // groupe facultatif qui ne tient pas dans la colonne de droite : cases rangées en bas du cadre RÉCEPTION / ÉMISSION (8 par rangée)
        static void IaToRx(RadioDef r, List<Ctl> items, List<Ctl> taken)
        {
            Ctl fr = r.Find("f_rx"); if (fr == null) return; int low = fr.Y + 28;
            foreach (Ctl k in r.C) if (k.K == Kind.Knob && !k.Hidden && k.X >= fr.X && k.X + k.W <= fr.X + fr.W && k.Y >= fr.Y && k.H > 88) k.H = 88;   // 3e vague : potentiomètres moins hauts (comme ceux de la colonne de droite) pour laisser deux rangées de touches MÉMOIRES / SCAN
            foreach (Ctl c in r.C) if (c.K != Kind.Frame && !c.Hidden && !items.Contains(c) && !taken.Contains(c) && c.X >= fr.X && c.X + c.W <= fr.X + fr.W && c.Y >= fr.Y) low = Math.Max(low, c.Y + c.H);
            int col = 0, y = low + 6, h = 34, maxY = fr.Y + fr.H - 6;
            foreach (Ctl c in new List<Ctl>(items))
            {
                int span = Math.Max(1, (c.W + 12) / 116); if (c.Row && c.W > 200) span = Math.Max(1, (c.W + 6) / 102);
                if (col + span > 8) { col = 0; y += h + 4; }
                if (y + h > maxY) { r.C.Remove(c); r.Notes.Add(c.Id + " (" + c.Label + ") : plus de place sur la face, élément non affiché (reste dans Ajouter)"); continue; }
                c.X = fr.X + 14 + col * 102; c.Y = y; c.H = h; c.W = span * 102 - 6; col += span;
            }
        }

        const string IaStd2 = "FILTRES / DSP:pbt1,pbt2,notchf,apf,apfl,tpf,ftype,nwid,roof,fwid,agct,nbl,nrl,bal,fwid2;ÉMISSION / CW:drive,ovox,bkd,ks,kp,txbw,xfc,rptr,tsql,dtcs,dim;" + IaStd3;
        const string IaStd3 = "?MÉMOIRES / SCAN:icmenu,tstep2,mwr,m2v,mclr,scs,scp1,scm,speech,scp2,vmem;SCOPE:scp,scpt,scph,scpm,scps,scpv,scpr,scpsp;*:*";
        const string IaStd = "VFO / MODE:split,swap,a2b,vsel,dw,vfom,memm,data,rit,xit,ritclr,ritv,dup,tstep;FILTRES / DSP:pbt1,pbt2,notchf,apf,apfl,tpf,ftype,nwid,roof,fwid,agct,nbl,nrl,bal,fwid2;ÉMISSION / CW:drive,ovox,bkd,ks,kp,txbw,xfc,rptr,tsql,dtcs,dim;?MÉMOIRES / SCAN:icmenu,tstep2,mwr,m2v,mclr,scs,scp1,scm,speech,scp2,vmem;SCOPE:scp,scpt,scph,scpm,scps,scpv,scpr,scpsp;*:*";
        // 3e vague : antenne (12) dans VFO / MODE ; RTTY / VSC dans FILTRES ; VOX / MONI niveaux (1A 05 xx) dans ÉMISSION pour les postes où ils sont nouveaux
        const string IaStdA = "VFO / MODE:split,swap,a2b,vsel,dw,vfom,memm,data,rit,xit,ritclr,ritv,dup,tstep,ant;" + IaStd2;
        const string IaStdB = "VFO / MODE:split,swap,a2b,vsel,dw,vfom,memm,data,rit,xit,ritclr,ritv,dup,tstep,ant;FILTRES / DSP:pbt1,pbt2,notchf,apf,apfl,tpf,ftype,nwid,roof,fwid,agct,nbl,nrl,bal,fwid2,rttyf,vsc;ÉMISSION / CW:drive,ovox,voxl,monl,bkd,ks,kp,txbw,xfc,rptr,tsql,dtcs,dim;" + IaStd3;
        static void Ia7200(RadioDef r) { IaLay(r, IaStd); }
        static void Ia7600(RadioDef r) { IaLay(r, IaStdA); }
        static void Ia7700(RadioDef r) { IaLay(r, IaStdA); }
        static void Ia7800(RadioDef r) { IaLay(r, IaStdA); }
        static void Ia785x(RadioDef r) { IcDel(r, "scps", "scpv"); IaLay(r, IaStd); }   // 27 1A (balayage) et 27 1D (VBW) restent dans Ajouter : la colonne de droite est pleine
        static void Ia9100(RadioDef r) { IaLay(r, IaStdA); }
        static void Ia7400(RadioDef r) { IaLay(r, IaStdB); }
        static void Ia746pro(RadioDef r) { IaLay(r, IaStdB); }
        static void Ia746(RadioDef r) { IaLay(r, IaStdA); }
        static void Ia756pro(RadioDef r) { IaLay(r, IaStdB); }
        static void Ia756(RadioDef r) { IaLay(r, IaStdA); }
        static void Ia706(RadioDef r) { IaLay(r, IaStd); }
        static void Ia703(RadioDef r) { IaLay(r, IaStdA); }
        static void Ia718(RadioDef r) { IaLay(r, IaStdB); }
    }
}
