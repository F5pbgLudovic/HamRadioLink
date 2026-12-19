using System;
using System.Collections.Generic;
using System.Text;

namespace HamRadioLink
{
    // Corrections et ajouts des faces Kenwood / Elecraft d'après les manuels CAT (rapport _hors-github\recherche-kenwood-elecraft.md).
    // Chaque commande vient d'un manuel (TS-480, TS-590, TS-2000, TS-890, TS-990, TS-870S, K2, K3/KX3/KX2, K4) ; rien n'a été essayé sur un vrai poste.
    // Les éléments ajoutés sont rangés par « région » puis placés par KwPack : aucun chevauchement, chaque élément dans son cadre.
    public static partial class Radios
    {
        static readonly Dictionary<Ctl, string> kwTag = new Dictionary<Ctl, string>();   // région des éléments ajoutés : pwr, vfo, rx, scr, ext

        static void KDel(RadioDef r, params string[] ids) { foreach (string id in ids) { Ctl c = r.Find(id); if (c != null) r.C.Remove(c); } }
        static Ctl KAdd(string reg, Ctl c) { kwTag[c] = reg; return c; }
        static Ctl KTog(RadioDef r, string id, string label, string set, string read, string parse, string on, string off) { return KAdd("vfo", new Bld(r).Tog(id, label, 0, 0, 108, 40, set, read, parse, on, off)); }
        static Ctl KAct(RadioDef r, string id, string label, string set) { return KAdd("vfo", new Bld(r).Act(id, label, 0, 0, 108, 40, set)); }
        static Ctl KRow(RadioDef r, string id, string label, int w, string items, string set, string read, string parse) { return KAdd("vfo", new Bld(r).Row(id, label, 0, 0, w, 40, 1, items, set, read, parse)); }
        static Ctl KKnob(RadioDef r, string reg, string id, string label, int min, int max, int step, string set, string read, string parse, string fmt, string hint)
        {
            Ctl c = new Bld(r).Knob(id, label, 0, 0, 90, 110, min, max, set, read, parse, fmt); c.Step = step; c.Hint = hint ?? ""; return KAdd(reg, c);
        }
        static Ctl KMeter(RadioDef r, string id, string label, int x, int y, int w, int max, string read, string parse, string hint)
        {
            Ctl c = new Bld(r).Meter(id, label, x, y, w, 34, max, read, parse, "pct", true); c.Hint = hint ?? ""; return c;
        }

        // ---------------------------------------------------------------------------------------------------- rangement
        static void KwPack(RadioDef r)
        {
            // 1. colonne ALIMENTATION / ÉMISSION : lignes dans l'ordre, sans trou si un élément manque
            Ctl fp = r.Find("f_pwr");
            if (fp != null)
            {
                List<List<Ctl>> rows = new List<List<Ctl>>();
                foreach (string[] row in new string[][] { new string[] { "onoff", "poff" }, new string[] { "tuner" }, new string[] { "vox", "lock" }, new string[] { "ptt" }, new string[] { "fine", "ts" } })
                {
                    List<Ctl> l = new List<Ctl>(); foreach (string id in row) { Ctl c = r.Find(id); if (c != null) l.Add(c); } if (l.Count > 0) rows.Add(l);
                }
                List<Ctl> nw = new List<Ctl>(); foreach (Ctl c in r.C) { string t; if (kwTag.TryGetValue(c, out t) && t == "pwr") nw.Add(c); }
                for (int i = 0; i < nw.Count; )
                {
                    List<Ctl> l = new List<Ctl>(); l.Add(nw[i]); i++; if (l[0].W <= 100 && i < nw.Count && nw[i].W <= 100) { l.Add(nw[i]); i++; } rows.Add(l);
                }
                int y = fp.Y + 28;
                foreach (List<Ctl> l in rows) { int x = fp.X + 14, h = 0; foreach (Ctl c in l) { c.X = x; c.Y = y; x += c.W + 10; h = Math.Max(h, c.H); } y += h + 8; }
            }
            // 2. cadre VFO / RIT / XIT : cases de 108 x 40 (5 par rangée) ; le réglage de vitesse CW passe dans le cadre des réglages
            Ctl ks = r.Find("ks"); if (ks != null) { kwTag[ks] = "ext"; ks.W = 90; ks.H = 110; }
            Ctl fv = r.Find("f_vfo");
            if (fv != null)
            {
                List<Ctl> cells = new List<Ctl>();
                foreach (string id in new string[] { "rit", "xit", "clr", "rup", "rdn", "bu", "bd", "a2b", "ca" }) { Ctl c = r.Find(id); if (c != null) cells.Add(c); }
                foreach (Ctl c in r.C) { string t; if (kwTag.TryGetValue(c, out t) && t == "vfo") cells.Add(c); }
                int top = (r.Find("fr") != null || r.Find("ft") != null) ? 200 : 152; int col = 0, row = 0;
                foreach (Ctl c in cells)
                {
                    int span = (c.W + 8 + 115) / 116; if (col + span > 5) { col = 0; row++; }
                    c.X = fv.X + 14 + col * 116; c.Y = top + row * 48; col += span;
                }
            }
            // 3. rangée de potentiomètres RÉCEPTION / ÉMISSION : plus de trou ; ce qui ne tient plus passe dans le cadre des réglages
            Ctl fr = r.Find("f_rx");
            if (fr != null)
            {
                SortedDictionary<int, List<Ctl>> slots = new SortedDictionary<int, List<Ctl>>();
                foreach (Ctl c in r.C)
                {
                    if (c.K == Kind.Frame || c.Hidden || !(c.X >= fr.X && c.Y >= fr.Y && c.X + c.W <= fr.X + fr.W && c.Y + c.H <= fr.Y + fr.H)) continue;
                    if (c.K != Kind.Knob && c.K != Kind.Toggle) continue; List<Ctl> l; if (!slots.TryGetValue(c.X, out l)) { l = new List<Ctl>(); slots[c.X] = l; } l.Add(c);
                }
                int far = 100000; foreach (Ctl c in r.C) { string t; if (kwTag.TryGetValue(c, out t) && t == "rx") { List<Ctl> l = new List<Ctl>(); l.Add(c); slots[far++] = l; } }
                int x = fr.X + 14;
                foreach (KeyValuePair<int, List<Ctl>> kv in slots)
                {
                    int w = 0; foreach (Ctl c in kv.Value) w = Math.Max(w, c.W);
                    if (x + w > fr.X + fr.W - 6) { foreach (Ctl c in kv.Value) kwTag[c] = "ext"; continue; }
                    foreach (Ctl c in kv.Value) { c.X = x; if (kwTag.ContainsKey(c) && kwTag[c] == "rx") c.Y = fr.Y + 28; else if (kv.Value.Count == 1 && c.K == Kind.Toggle) c.Y = fr.Y + 28 + (110 - c.H) / 2; }
                    x += w + 8;
                }
            }
            // 4. rangée de choix de l'écran (ATT, PRÉAMPLI, AGC...)
            Ctl fs = r.Find("f_scr");
            if (fs != null)
            {
                List<Ctl> l = new List<Ctl>(); foreach (Ctl c in r.C) if (c.K != Kind.Frame && !c.Hidden && c.Y == 470 && c.H == 76 && !kwTag.ContainsKey(c)) l.Add(c);
                l.Sort(delegate(Ctl a, Ctl b) { return a.X.CompareTo(b.X); });
                foreach (Ctl c in r.C) { string t; if (kwTag.TryGetValue(c, out t) && t == "scr") l.Add(c); }
                int x = fs.X + 14; foreach (Ctl c in l) { c.X = x; c.Y = 470; x += c.W + 6; }
            }
            // 5. cadre des réglages (potentiomètres 90 x 110, 6 par rangée)
            List<Ctl> ext = new List<Ctl>(); if (ks != null) ext.Add(ks);
            foreach (Ctl c in r.C) { string t; if (kwTag.TryGetValue(c, out t) && t == "ext" && c != ks) ext.Add(c); }
            if (ext.Count > 0 && r.Find("f_ext") == null)
            {
                Ctl f = new Ctl(); f.K = Kind.Frame; f.Id = "f_ext"; f.Label = "RÉGLAGES"; f.Local = true; f.X = 1200; f.Y = 564; f.W = 650; f.H = 406; r.C.Insert(0, f);
            }
            for (int i = 0; i < ext.Count; i++) { Ctl c = ext[i]; c.W = 90; c.H = 110; c.X = 1214 + (i % 6) * 106; c.Y = 592 + (i / 6) * 118; }
            kwTag.Clear();
        }

        // ---------------------------------------------------------------------------------------------------- catalogue du poste simulé
        static int KwFmtCount(string f) { int n = 0; if (f.EndsWith(";")) f = f.Substring(0, f.Length - 1); for (int i = 0; i < f.Length; i++) { if (f[i] == 'P' && i + 1 < f.Length && char.IsDigit(f[i + 1])) { while (i + 1 < f.Length && char.IsDigit(f[i + 1])) i++; } n++; } return n; }
        static string KwFmt(string tpl)
        {
            if (string.IsNullOrEmpty(tpl) || tpl.IndexOf("{p:") >= 0 || tpl.IndexOf("{n:") >= 0) return null; StringBuilder sb = new StringBuilder(); int i = 0; bool seen = false;
            while (i < tpl.Length)
            {
                if (tpl[i] == '{')
                {
                    seen = true; int j = tpl.IndexOf('}', i); if (j < 0) return null; string t = tpl.Substring(i + 1, j - i - 1); i = j + 1;
                    if (t.StartsWith("wait")) continue;
                    if (t == "v") { sb.Append("P1"); continue; }
                    int w; bool sign = t.StartsWith("v:+"); if (!int.TryParse(t.Substring(sign ? 3 : 2), out w)) return null; if (sign) sb.Append("-/+"); for (int k = 0; k < w; k++) sb.Append("P1"); continue;
                }
                char ch = tpl[i]; i++;
                if (seen && char.IsDigit(ch)) sb.Append("P9"); else sb.Append(ch);   // « P1 » + « 0 » serait lu « P10 » par le poste simulé
            }
            return sb.ToString();
        }
        // Lignes de catalogue (commande|nom|envoi|lecture) pour les commandes des faces qui diffèrent du catalogue de base (TS-480 ou TS-890) : le poste simulé les accepte
        static string KwAutoCat(RadioDef r)
        {
            Dictionary<string, string[]> basis = new Dictionary<string, string[]>(); string txt; if (r.Catalog != null && Catalogs.D.TryGetValue(r.Catalog, out txt)) foreach (string line in txt.Split('\n')) { string[] p = line.TrimEnd('\r').Split('|'); if (p.Length >= 4 && p[0].Length >= 2) basis[p[0]] = p; }
            Dictionary<string, string[]> mine = new Dictionary<string, string[]>(); StringBuilder sb = new StringBuilder();
            foreach (Ctl c in r.C)
            {
                if (!c.HasCat) continue;
                string setf = null, readf = null, key = null;
                string cset = c.Set;
                // choix à « {v} » : la largeur du paramètre est celle des codes (BANDE = FA + 11 chiffres), sinon le format serait faux et écraserait celui du catalogue
                if (c.K == Kind.Choice && !string.IsNullOrEmpty(cset) && cset.IndexOf("{v}") >= 0)
                {
                    int mn = 999, mx = 0; foreach (Item it in c.ItemList) { mn = Math.Min(mn, it.Code.Length); mx = Math.Max(mx, it.Code.Length); }
                    if (mx == 0 || mn != mx) continue; if (mx > 1) cset = cset.Replace("{v}", "{v:" + mx + "}");
                }
                if (!string.IsNullOrEmpty(cset)) { string[] cs = cset.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries); if (cs.Length == 1 || c.K == Kind.Knob) { setf = KwFmt(cs[0] + ";"); } }
                if (!string.IsNullOrEmpty(c.Read)) { string[] cs = c.Read.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries); if (cs.Length == 1) readf = cs[0] + ";"; }
                string sp = setf != null ? KwKey(cset) : null, rp = readf != null ? KwKey(c.Read) : null;
                if (sp != null && rp != null) key = sp.StartsWith(rp) ? rp : (rp.StartsWith(sp) ? sp : sp); else key = sp ?? rp;
                if (key == null || key.Length < 2) continue; if (key.Length > 5) key = key.Substring(0, 5);
                if (key == "ID" || key == "IF" || key == "RM" || key == "AI" || key == "PS" || key.StartsWith("EX")) continue;
                string[] b; if (basis.TryGetValue(key, out b))
                {
                    bool sameSet = setf == null || (b[2].Length > 0 && KwFmtCount(b[2].Split(new string[] { " or " }, StringSplitOptions.None)[0]) == KwFmtCount(setf));
                    bool sameRead = readf == null || (b[3].Length > 0 && KwFmtCount(b[3]) == KwFmtCount(readf));
                    if (sameSet && sameRead) continue;
                }
                string[] m; if (mine.TryGetValue(key, out m)) { if (setf != null && m[2].Length == 0) m[2] = setf; if (readf != null && m[3].Length == 0) m[3] = readf; continue; }
                mine[key] = new string[] { key, c.Label, setf ?? "", readf ?? "" };
            }
            foreach (KeyValuePair<string, string[]> kv in mine) sb.Append(kv.Value[0]).Append('|').Append(kv.Value[1].Replace('|', '/')).Append('|').Append(kv.Value[2]).Append('|').Append(kv.Value[3]).Append('\n');
            return sb.ToString();
        }
        // clé de commande d'un gabarit : les caractères avant le premier « { » ou « ; » (au plus 5)
        static string KwKey(string tpl) { StringBuilder sb = new StringBuilder(); foreach (char ch in tpl) { if (ch == '{' || ch == ';') break; sb.Append(ch); } string s = sb.ToString(); return s.Length > 5 ? s.Substring(0, 5) : s; }
        static string KwLit(string f) { int i = f.IndexOf('P'); StringBuilder sb = new StringBuilder(); foreach (char ch in f) { if (ch == ';') break; sb.Append(ch); } string s = sb.ToString(); int k = s.IndexOf("P1"); if (k >= 0) s = s.Substring(0, k); k = s.IndexOf("-/+"); if (k >= 0) s = s.Substring(0, k); return s; }

        // ---------------------------------------------------------------------------------------------------- appel commun
        static void KwFix(RadioDef r, string key, bool mini) { lock (kwTag) { KwFix0(r, key, mini); } }   // kwTag est partagé : Radios.All() peut être appelé depuis plusieurs fils
        static void KwFix0(RadioDef r, string key, bool mini)
        {
            kwTag.Clear();
            switch (key)
            {
                case "k3": case "kx3": case "kx2": KwK3(r, key); break;
                case "k4": KwK4(r); break;
                case "k2": KwK2(r); break;
                case "ts990": Kw990(r); break;
                case "ts870": case "ts570": KwOld(r, key, false); break;
                case "ts480": case "ts590": case "ts2000": case "tsb2000": KwRm480(r, key); KwFam480(r, key); break;
                case "ts890": KwTs890(r); break;
                default: if (mini) KwOld(r, key, true); break;
            }
            KwMore(r, key);
            KwPack(r); KwFaceOwn(r, key);
            if (mini || key == "ts870" || key == "ts570" || key.StartsWith("k")) r.CatExtra = (r.CatExtra ?? "") + "\nTX|TRANSMIT|TX;|\nRX|RECEIVE|RX;|" + (key.StartsWith("k") ? "\nTQ|TRANSMIT QUERY||TQ;" : "");
            if (mini || key == "ts590" || key == "ts2000" || key == "tsb2000" || key == "ts480" || key == "ts890" || key == "ts990" || key == "ts870" || key == "ts570" || key.StartsWith("k")) r.CatExtra = (r.CatExtra ?? "") + "\n" + KwAutoCat(r);
        }


        // ---------------------------------------------------------------------------------------------------- ajouts de la passe « faces avant » (2026-12-02) : touches de la face réelle qui ont une commande au manuel CAT
        static void KwMore(RadioDef r, string key)
        {
            if (key == "ts590")
            {
                KTog(r, "tone", "TONE", "TO{v};", "TO;", @"^TO(?<v>[01]);$", "1", "0").Hint = "FM : tonalité d'émission (TO) (manuel TS-590S/SG : TO P1 0/1).";
                KTog(r, "ctcss", "CTCSS", "CT{v};", "CT;", @"^CT(?<v>[012]);$", "1|2", "0").Hint = "FM : CT P1 0 coupé, 1 CTCSS, 2 Cross Tone (manuel TS-590S/SG).";
                KRow(r, "fil", "FILTRE FI A / B", 224, "FIL A=1,FIL B=2", "FL{v};", "FL;", @"^FL(?<v>[12]);$").Hint = "FL P1 : 1 = filtre FI A, 2 = filtre FI B (manuel TS-590S/SG).";
                KRow(r, "mfab", "MENU A / B", 224, "MENU A=0,MENU B=1", "MF{v};", "MF;", @"^MF(?<v>[01]);$").Hint = "MF P1 : 0 = menu A, 1 = menu B (manuel TS-590S/SG).";
            }
            if (key == "ts2000" || key == "tsb2000")
            {
                KTog(r, "dcs", "DCS", "DQ{v};", "DQ;", @"^DQ(?<v>[01]);$", "1", "0").Hint = "DQ P1 0/1 : fonction DCS (manuel TS-2000, annexe).";
                KTog(r, "amode", "AUTO MODE", "AM{v};", "AM;", @"^AM(?<v>[01]);$", "1", "0").Hint = "AM P1 0/1 : Auto Mode (manuel TS-2000, annexe).";
                KTog(r, "alt", "ALT", "LT{v};", "LT;", @"^LT(?<v>[01]);$", "1", "0").Hint = "LT P1 0/1 : fonction ALT (manuel TS-2000, annexe).";
            }
            if (key == "ts990")
            {
                KTog(r, "mute", "MUTE", "MU0{v};", "MU0;", @"^MU0(?<v>[01]);$", "1", "0").Hint = "MU P1 P2 : P1 = 0 bande principale, P2 = 1 muet (manuel TS-990S).";
                KTog(r, "presel", "PRÉSÉLECT.", "SE0{v};", "SE0;", @"^SE0(?<v>[01]);$", "1", "0").Hint = "SE0 P1 0/1 : présélecteur (manuel TS-990S).";
                KRow(r, "bi", "BK-IN", 340, "OFF=0,SEMI=1,FULL=2", "BI{v};", "BI;", @"^BI(?<v>[0-2]);$").Hint = "BI P1 : 0 coupé, 1 semi, 2 full ; réglable en CW seulement (manuel TS-990S).";
                KRow(r, "dvox", "DATA VOX", 340, "OFF=0,ACC2=1,USB=2,OPT=3", "DV{v};", "DV;", @"^DV(?<v>[0-3]);$").Hint = "DV P1 : 0 OFF, 1 ACC2, 2 USB audio, 3 optique (manuel TS-990S).";
            }
            if (key == "ts870")
            {
                KTog(r, "moni", "MONI", "MN{v};", "MN;", @"^MN(?<v>[01]);$", "1", "0").Hint = "MN P1 0/1 : moniteur d'émission (annexe du manuel TS-870S).";
                KTog(r, "eq", "EQ TX", "EQ{v};", "EQ;", @"^EQ(?<v>[01]);$", "1", "0").Hint = "EQ P1 0/1 : égaliseur d'émission (annexe du manuel TS-870S).";
                KTog(r, "nt", "NOTCH", "NT{v};", "NT;", @"^NT(?<v>[01]);$", "1", "0").Hint = "NT P1 0/1 : notch (annexe du manuel TS-870S).";
                KKnob(r, "ext", "monil", "MONI NIV.", 0, 255, 1, "ML{v:3};", "ML;", @"^ML(?<v>\d{3});$", "raw", "ML : 000 à 255 (annexe du manuel TS-870S).");
                KKnob(r, "ext", "cg", "PORTEUSE", 0, 255, 1, "CG{v:3};", "CG;", @"^CG(?<v>\d{3});$", "raw", "CG : 000 à 255 (annexe du manuel TS-870S).");
                KKnob(r, "ext", "nbl", "NB NIV.", 0, 255, 1, "NL{v:3};", "NL;", @"^NL(?<v>\d{3});$", "raw", "NL : 000 à 255 (annexe du manuel TS-870S).");
                KKnob(r, "ext", "vd", "VOX DÉLAI", 150, 2700, 150, "VD{v:4};", "VD;", @"^VD(?<v>\d{4});$", "raw", "VD : 0150 à 2700 ms par pas de 150 (annexe du manuel TS-870S).");
            }
            // ---- égaliseurs (MIC EQ / RX EQ) : préréglages choisis par le menu EX (TS-590, TS-480) ou marche / arrêt EQT0 / EQR0 (TS-890, TS-990)
            if (key == "ts590")
            {
                KAdd("ext", new Bld(r).Cho("txeq", "EQ TX", 0, 0, 90, 110, "OFF=0,HB1=1,HB2=2,FP=3,BB1=4,BB2=5,C=6,U=7", "EX0300000{v};", "EX0300000;", @"^EX0300000(?<v>\d);$")).Hint = "Menu 030 « Transmit equalizer » du TS-590S/SG par EX (manuel PC Command, table des menus) : OFF, HB1, HB2, FP, BB1, BB2, C, U. Le réglage fin 18 bandes (UR / UT) est dans le catalogue « Ajouter ».";
                KAdd("ext", new Bld(r).Cho("rxeq", "EQ RX", 0, 0, 90, 110, "OFF=0,HB1=1,HB2=2,FP=3,BB1=4,BB2=5,FLAT=6,U=7", "EX0310000{v};", "EX0310000;", @"^EX0310000(?<v>\d);$")).Hint = "Menu 031 « Receive equalizer » du TS-590S/SG par EX : OFF, HB1, HB2, FP, BB1, BB2, FLAT, U.";
            }
            if (key == "ts480")
            {
                KAdd("ext", new Bld(r).Cho("txeq", "EQ TX", 0, 0, 90, 110, "OFF=0,HB1=1,HB2=2,FP=3,BB1=4,BB2=5,C=6,U=7", "EX0190000{v};", "EX0190000;", @"^EX0190000(?<v>\d);$")).Hint = "Menu 019 « DSP TX equalizer » du TS-480 par EX (manuel PC Command) : OFF, Hb1, Hb2, FP, bb1, bb2, c, U.";
                KAdd("ext", new Bld(r).Cho("rxeq", "EQ RX", 0, 0, 90, 110, "OFF=0,HB1=1,HB2=2,FP=3,BB1=4,BB2=5,C=6,U=7", "EX0180000{v};", "EX0180000;", @"^EX0180000(?<v>\d);$")).Hint = "Menu 018 « DSP RX equalizer » du TS-480 par EX : OFF, Hb1, Hb2, FP, bb1, bb2, c, U.";
            }
            if (key == "ts890")
            {
                KTog(r, "txeq", "EQ TX", "EQT0{v};", "EQT0;", @"^EQT0(?<v>[01]);$", "1", "0").Hint = "EQT0 P1 0/1 : égaliseur d'émission (manuel TS-890S) ; refusé en CW / FSK / PSK.";
                KTog(r, "rxeq", "EQ RX", "EQR0{v};", "EQR0;", @"^EQR0(?<v>[01]);$", "1", "0").Hint = "EQR0 P1 0/1 : égaliseur de réception (manuel TS-890S).";
            }
            if (key == "ts990")
            {
                KTog(r, "txeq", "EQ TX", "EQT0{v};", "EQT0;", @"^EQT0(?<v>[01]);$", "1", "0").Hint = "EQT0 P1 0/1 : égaliseur d'émission (manuel TS-990S).";
                KTog(r, "rxeq", "EQ RX", "EQR00{v};", "EQR00;", @"^EQR00(?<v>[01]);$", "1", "0").Hint = "EQR0 P1 P2 : P1 = 0 bande principale, P2 0/1 = égaliseur de réception (manuel TS-990S).";
            }
            // ---- SCAN et MULTI/CH (touches [SCAN] et molette MULTI/CH de la face réelle)
            if (key == "ts590" || key == "ts2000" || key == "tsb2000" || key == "ts870" || key == "ts570" || key == "ts480")
                KTog(r, "scan", "SCAN", "SC{v};", "SC;", key == "ts590" ? @"^SC(?<v>[01])\d?;$" : @"^SC(?<v>[01]);$", "1", "0").Hint = "SC P1 0 / 1 : balayage (manuel CAT du poste, commande SC) ; touche [SCAN] de la face avant.";
            if (key == "ts990") KTog(r, "scan", "SCAN", "SC0{v};", "SC0;", @"^SC0(?<v>[01]);$", "1", "0").Hint = "SC0 P1 0 / 1 : balayage (manuel TS-990S).";
            if (key == "ts590" || key == "ts480")
            {
                KAct(r, "chu", "MULTI/CH ▲", "CH0;").Hint = "CH P1 = 0 : un cran vers le haut de la molette MULTI/CH (manuel PC Command, commande CH).";
                KAct(r, "chd", "MULTI/CH ▼", "CH1;").Hint = "CH P1 = 1 : un cran vers le bas de la molette MULTI/CH (manuel PC Command, commande CH).";
            }
            if (key == "ts590") KAct(r, "qmin", "Q-M.IN", "QI;").Hint = "QI; : enregistre le réglage dans la mémoire rapide (touche [Q-M.IN]) (manuel TS-590S, commande QI).";
            if (key == "ts570")
                KTog(r, "ctcss", "CTCSS", "CT{v};", "CT;", @"^CT(?<v>[01]);$", "1", "0").Hint = "CT P1 0/1 : CTCSS (annexe du manuel TS-570 p. 76).";
            if (key == "k3" || key == "kx3" || key == "kx2")
                KTog(r, "apf", "APF (CW)", "AP{v};", "AP;", @"^AP(?<v>[01]);$", "1", "0").Hint = "AP n : 0 coupé, 1 actif ; CW seulement, si CONFIG:DUAL PB = APF (K3 Programmer's Reference, AP).";
            if (key == "k3")
            {
                KTog(r, "lnk", "LIEN VFO", "LN{v};", "LN;", @"^LN(?<v>[01]);$", "1", "0").Hint = "LN n : 1 = VFO A et B liés (K3 seulement, K3 Programmer's Reference, LN).";
                KTog(r, "rxant", "ANT RX", "AR{v};", "AR;", @"^AR(?<v>[01]);$", "1", "0").Hint = "AR n : antenne de réception ON/OFF (K3 / K3S seulement).";
            }
            if (key == "k4")
                KTog(r, "na", "AUTO NOTCH", "NA{v};", "NA;", @"^NA(?<v>[01]);$", "1", "0").Hint = "NA n : 0 / 1, modes SSB seulement (K4 Programmer's Reference, NA).";
        }

        // ---------------------------------------------------------------------------------------------------- vumètres RM : « RM n; » choisit le vumètre, « RM; » le lit (TS-480, TS-570, TS-590, TS-870, TS-2000)
        static void KwRm480(RadioDef r, string key)
        {
            int max = key == "ts480" ? 10 : (key == "ts570" ? 8 : 30);
            string[] ids = { "swr", "comp", "alc" };
            for (int i = 0; i < 3; i++)
            {
                Ctl m = r.Find(ids[i]); if (m == null) continue; int n = i + 1;
                m.Read = "RM" + n + ";RM;"; m.Parse = @"^RM" + n + @"(?<v>\d{4});$"; m.Max = max;
                m.Hint = "RM" + n + "; choisit le vumètre (1 SWR, 2 COMP, 3 ALC) puis RM; le lit : le poste répond seulement pour le vumètre choisi (manuel CAT, 0 à " + max + " points).";
            }
        }

        // ---------------------------------------------------------------------------------------------------- TS-480 / TS-590 / TS-2000 : ajouts sûrs
        static void KwFam480(RadioDef r, string key)
        {
            bool t480 = key == "ts480", t590 = key == "ts590", t2k = key == "ts2000" || key == "tsb2000";
            Ctl pw = r.Find("pwr"); if (t480 && pw != null) pw.Hint = "PC : 5 à 100 W (TS-480SAT) ou 5 à 200 W (TS-480HX : clic droit, Max = 200) ; AM 25 / 50 W max.";
            // antenne
            if (t590) KRow(r, "ant", "ANTENNE", 224, "ANT 1=0,ANT 2=1", "AN{v}99;", "AN;", @"^AN(?<v>[01])\d\d;$").Hint = "TS-590 : AN P1 0 = ANT1, 1 = ANT2 (9 = sans changement).";
            else KRow(r, "ant", "ANTENNE", 224, "ANT 1=1,ANT 2=2", "AN{v};", "AN;", @"^AN(?<v>[12]);$");
            if (t480 || t590) KAct(r, "txtune", "TX TUNE", "TX2;").Hint = "TX2; : émission d'une porteuse d'accord (TX P1 = 2). Revenir en réception avec la touche ÉMISSION.";
            if (t480 || t590) { KAct(r, "mup", "MICRO ▲", "UP;").Hint = "Émule la touche UP du micro (canal mémoire suivant en mode mémoire)."; KAct(r, "mdn", "MICRO ▼", "DN;").Hint = "Émule la touche DWN du micro."; }
            if (t480 || t590) { KAct(r, "pb1", "MSG 1", "PB1;"); KAct(r, "pb2", "MSG 2", "PB2;"); KAct(r, "pb3", "MSG 3", "PB3;"); KAct(r, "pb0", "MSG STOP", "PB0;"); }
            if (t480 || t2k) { KTog(r, "tone", "TONE", "TO{v};", "TO;", @"^TO(?<v>[01]);$", "1", "0").Hint = "FM : tonalité d'émission (TO)."; KTog(r, "ctcss", "CTCSS", "CT{v};", "CT;", @"^CT(?<v>[01]);$", "1", "0").Hint = "FM : CTCSS (CT)."; }
            if (t2k) KTog(r, "sub", "SOUS-RX", "SB{v};", "SB;", @"^SB(?<v>[01]);$", "1", "0");
            // potentiomètres
            KKnob(r, "ext", "monil", "MONI", 0, 9, 1, "ML{v:3};", "ML;", @"^ML(?<v>\d{3});$", "raw", "Niveau du moniteur d'émission : 000 = coupé, 001 à 009.");
            KKnob(r, "ext", "voxg", "VOX GAIN", 0, 9, 1, "VG{v:3};", "VG;", @"^VG(?<v>\d{3});$", "raw", "000 à 009.");
            KKnob(r, "ext", "vd", "VOX DÉLAI", 0, 3000, 150, "VD{v:4};", "VD;", @"^VD(?<v>\d{4});$", "raw", "0000 à 3000 ms par pas de 150.");
            if (!t2k) KKnob(r, "ext", "sd", "BK-IN DÉLAI", 0, 1000, 50, "SD{v:4};", "SD;", @"^SD(?<v>\d{4});$", "raw", "0000 (FBK) à 1000 ms par pas de 50.");
            KKnob(r, "ext", "nbl", "NB NIV.", 1, 10, 1, "NL{v:3};", "NL;", @"^NL(?<v>\d{3});$", "raw", "001 à 010 (niveau du NB ; refusé si NB est coupé).");
            KKnob(r, "ext", "nrl", "NR NIV.", 0, t590 ? 10 : 9, 1, "RL{v:2};", "RL;", @"^RL(?<v>\d\d);$", "raw", t590 ? "NR1 : 01 à 10 ; NR2 : 00 à 09 (refusé si NR est coupé)." : "NR1 : 00 = AUTO, 01 à 09 ; NR2 : 00 à 09 (refusé si NR est coupé).");
            if (t590 || t2k) KKnob(r, "ext", "carrier", "PORTEUSE", 0, 100, 1, "CG{v:3};", "CG;", @"^CG(?<v>\d{3});$", "raw", "Niveau de la porteuse CW/FSK/AM : 000 à 100.");
            if (t2k)
            {
                KTog(r, "nt", "AUTO NOTCH", "NT{v};", "NT;", @"^NT(?<v>[01]);$", "1", "0");
                KKnob(r, "ext", "ntl", "NOTCH NIV.", 0, 4, 1, "AL{v:3};", "AL;", @"^AL(?<v>\d{3});$", "raw", "Niveau de l'auto notch : 000 à 004.");
                Ctl lk = r.Find("lock"); if (lk != null) { lk.Parse = @"^LK(?<v>[012])[01];$"; lk.OnVal = "1|2"; lk.OffVal = "0"; lk.Hint = "LK P1 : 0 coupé, 1 verrouillé, 2 verrouillage automatique (A.LOCK)."; }
                Ctl ag = r.Find("agc"); if (ag != null) { r.C.Remove(ag); KKnob(r, "rx", "agc", "AGC", 0, 20, 1, "GT{v:3};", "GT;", @"^GT(?<v>\d{3});$", "raw", "Constante de temps AGC : 000 = coupé, 001 à 020."); }
            }
            if (t590)
            {
                Ctl nb = r.Find("nb"); if (nb != null) { r.C.Remove(nb); KAdd("scr", new Bld(r).Cho("nb", "NB", 0, 0, 150, 76, "OFF=0,NB 1=1,NB 2=2", "NB{v};", "NB;", @"^NB(?<v>[0-2]);$")); }
                KRow(r, "notch", "NOTCH", 340, "OFF=0,AUTO=1,MANUEL=2", "NT{v}0;", "NT;", @"^NT(?<v>[0-2])\d;$");
                KKnob(r, "ext", "notchf", "NOTCH FRÉQ.", 0, 127, 1, "BP{v:3};", "BP;", @"^BP(?<v>\d{3});$", "raw", "Fréquence du notch manuel : 000 à 127.");
                KTog(r, "dataa", "DATA", "DA{v};", "DA;", @"^DA(?<v>[01]);$", "1", "0").Hint = "Mode DATA (LSB / USB / FM seulement : refusé en CW, FSK, AM).";
                Ctl ca = r.Find("ca"); if (ca != null) { ca.Label = "CW TUNE"; ca.Hint = "CA1; : accord automatique sur la note CW (manuel TS-590 : CW TUNE)."; }
            }
        }

        // ---------------------------------------------------------------------------------------------------- TS-890S
        static void KwRm890(RadioDef r, bool is990)
        {
            Ctl sm = r.Find("sm");
            int[] ys = { 348, 386, 424 }; string[][] left = { new string[] { "swr", "SWR", "2" }, new string[] { "idd", "Id", "4" }, new string[] { "vdd", "Vdd", "5" } };
            for (int i = 0; i < 3; i++) { Ctl m = KMeter(r, left[i][0], left[i][1], 244, ys[i], 480, 70, "RM;", @"^RM" + left[i][2] + @"(?<v>\d{4});$", "RM P1 P3 : lu après activation par RM" + left[i][2] + "1; (envoyé à la connexion), 0000 à 0070 points."); if (i > 0) m.NoPoll = true; }
            Ctl a = KMeter(r, "alc", "ALC", 736, 310, 494, 70, "RM;", @"^RM1(?<v>\d{4});$", "RM1 : ALC, 0000 à 0070 points."); a.NoPoll = true;
            Ctl c = KMeter(r, "comp", "COMP", 736, 348, 494, 70, "RM;", @"^RM3(?<v>\d{4});$", "RM3 : COMP, 0000 à 0070 points."); c.NoPoll = true;
            r.Init = r.Init + "RM11;RM21;RM31;RM41;RM51;";
        }
        static void KwTs890(RadioDef r)
        {
            KwRm890(r, false);
            KRow(r, "ant", "ANTENNE", 224, "ANT 1=1,ANT 2=2", "AN{v}999;", "AN;", @"^AN(?<v>[12])\d\d\d;$").Hint = "AN P1 1 = ANT1, 2 = ANT2 ; 9 = sans changement (écriture).";
            KTog(r, "split", "SPLIT", "TB{v};", "TB;", @"^TB(?<v>[01]);$", "1", "0");
            KAct(r, "a2b", "A=B", "VV;"); KAct(r, "swap", "A/B", "EC;");
            KTog(r, "moni", "MONI", "MO0{v};", "MO0;", @"^MO0(?<v>[01]);$", "1", "0");
            KTog(r, "proc", "PROC", "PR0{v};", "PR0;", @"^PR0(?<v>[01]);$", "1", "0");
            KTog(r, "bi", "BK-IN", "BI{v};", "BI;", @"^BI(?<v>[01]);$", "1", "0").Hint = "Réglable en mode CW seulement (lit 0 dans les autres modes).";
            KTog(r, "apf", "APF", "AP0{v};", "AP0;", @"^AP0(?<v>[12]);$", "2", "1").Hint = "AP0 P1 : 1 = APF coupé, 2 = APF actif.";
            KTog(r, "mute", "MUTE", "MU{v};", "MU;", @"^MU(?<v>[01]);$", "1", "0");
            KAct(r, "txtune", "TX TUNE", "TX2;").Hint = "TX2; : émission d'une porteuse d'accord. Revenir en réception avec la touche ÉMISSION.";
            KKnob(r, "ext", "monil", "MONI", 0, 20, 1, "ML{v:3};", "ML;", @"^ML(?<v>\d{3});$", "raw", "Niveau du moniteur d'émission : 000 à 020.");
            KKnob(r, "ext", "voxg", "VOX GAIN", 0, 20, 1, "VG00{v:3};", "VG00;", @"^VG00(?<v>\d{3});$", "raw", "Gain VOX de l'entrée micro : 000 à 020.");
            KKnob(r, "ext", "vd", "VOX DÉLAI", 0, 20, 1, "VD0{v:3};", "VD0;", @"^VD0(?<v>\d{3});$", "raw", "Délai VOX de l'entrée micro : 000 à 020 (x 150 ms).");
            KKnob(r, "ext", "sd", "BK-IN DÉLAI", 0, 1000, 50, "SD{v:4};", "SD;", @"^SD(?<v>\d{4});$", "raw", "0000 à 1000 ms par pas de 50.");
            KKnob(r, "ext", "pitch", "PITCH CW", 0, 160, 1, "PT{v:3};", "PT;", @"^PT(?<v>\d{3});$", "raw", "000 à 160 = 300 à 1100 Hz par pas de 5 Hz.");
            KKnob(r, "ext", "nrl", "NR1 NIV.", 1, 10, 1, "RL1{v:2};", "RL1;", @"^RL1(?<v>\d\d);$", "raw", "Niveau de NR1 : 01 à 10.");
        }

        // ---------------------------------------------------------------------------------------------------- TS-990S (deux récepteurs : presque toutes les commandes portent P1 = 0 principal / 1 sous-récepteur)
        static void Kw990(RadioDef r)
        {
            Action<string, string, string, string> cat = delegate(string id, string set, string read, string parse) { Ctl c = r.Find(id); if (c != null) { c.Set = set; c.Read = read; c.Parse = parse; } };
            cat("af", "AG0{v:3};", "AG0;", @"^AG0(?<v>\d{3});$"); cat("rf", "RG0{v:3};", "RG0;", @"^RG0(?<v>\d{3});$"); cat("sql", "SQ0{v:3};", "SQ0;", @"^SQ0(?<v>\d{3});$");
            foreach (string mid in new[] { "md0", "md1" }) { Ctl mo = r.Find(mid); if (mo != null) { mo.Items = mo.DItems = "LSB=1,USB=2,CW=3,FM=4,AM=5,FSK=6,CW-R=7,FSK-R=9,PSK=A,PSK-R=B,LSB-D1=C,USB-D1=D,FM-D1=E,AM-D1=F,LSB-D2=G,USB-D2=H,FM-D2=I,AM-D2=J,LSB-D3=K,USB-D3=L,FM-D3=M,AM-D3=N"; mo.Parse = mo.Parse.Replace("[1-9A-F]", "[1-9A-N]"); if (mid == "md1") { mo.Set = mo.DSet = ""; mo.Hint = "TS-990S : OM P1 est ignoré en écriture (il règle le mode de la bande de travail) : MODE B n'est donc que lu (manuel PC Command, OM)."; } } }   // TS-990S : OM va jusqu'à N (manuel PC Command, OM)
            Ctl mic = r.Find("mic"); if (mic != null) { mic.Max = 255; mic.Hint = "MG : 000 à 255 (manuel TS-990S)."; }
            Ctl pw = r.Find("pwr"); if (pw != null) { pw.Min = 5; pw.Max = 200; pw.Hint = "PC : 5 à 200 W (AM 5 à 50 W) (manuel TS-990S)."; }
            Ctl sm = r.Find("sm"); if (sm != null) { sm.Read = "SM0;"; sm.Parse = @"^SM0(?<v>\d{4});$"; sm.Hint = "SM0 : bande principale, 0000 à 0070 (S en réception, puissance en émission)."; }
            cat("lock", "LK{v}0;", "LK;", @"^LK(?<v>[01])[01];$"); cat("fine", "FS0{v};", "FS0;", @"^FS0(?<v>[01]);$"); cat("l_busy", "", "BY;", @"^BY(?<v>[01])[01];$");
            cat("att", "RA0{v};", "RA0;", @"^RA0(?<v>[0-3]);$");
            Ctl pre = r.Find("pre"); if (pre != null) { pre.Items = "OFF=0,ON=1"; pre.Set = "PA0{v};"; pre.Read = "PA;"; pre.Parse = @"^PA0(?<v>[01]);$"; pre.Hint = "TS-990S : préampli ON / OFF seulement ; PA; répond pour la bande en cours."; }
            Ctl agc = r.Find("agc"); if (agc != null) { agc.Set = "GC0{v};"; agc.Read = "GC0;"; agc.Parse = @"^GC0(?<v>[0-3]);$"; }
            cat("nr", "NR0{v};", "NR0;", @"^NR0(?<v>[0-2]);$");
            Ctl nb = r.Find("nb"); if (nb != null) { nb.Set = "NB10{v};"; nb.Read = "NB10;"; nb.Parse = @"^NB10(?<v>[01]);$"; }
            Ctl nl = r.Find("nbl"); if (nl != null) { nl.Set = "NL10{v:3};"; nl.Read = "NL10;"; nl.Parse = @"^NL10(?<v>\d{3});$"; nl.Max = 32; nl.Hint = "NL1 : niveau du NB1 principal, 001 à 032."; }
            Ctl nt = r.Find("notch"); if (nt != null) { nt.K = Kind.Choice; nt.Items = "OFF=0,AUTO=1,MANUEL=2,BEF=3"; nt.Set = "NT0{v};"; nt.Read = "NT0;"; nt.Parse = @"^NT0(?<v>[0-3]);$"; nt.W = 150; nt.Label = "NOTCH / BEF"; }
            KDel(r, "fr", "ft", "sh", "sl");
            KTog(r, "split", "SPLIT", "TB{v};", "TB;", @"^TB(?<v>[01]);$", "1", "0").Hint = "TB : 0 = bande principale (split coupé), 1 = sous-bande (split actif). Le TS-990S n'a pas FR / FT.";
            KTog(r, "sub", "SOUS-RX", "SB{v};", "SB;", @"^SB(?<v>[01]);$", "1", "0");
            KAct(r, "a2b", "M>S", "VV;"); KAct(r, "swap", "M/S", "EC;");
            KTog(r, "moni", "MONI", "MO0{v};", "MO0;", @"^MO0(?<v>[01]);$", "1", "0");
            KTog(r, "proc", "PROC", "PR0{v};", "PR0;", @"^PR0(?<v>[01]);$", "1", "0");
            KAct(r, "txtune", "TX TUNE", "TX2;").Hint = "TX2; : émission d'une porteuse d'accord. Revenir en réception avec la touche ÉMISSION.";
            KKnob(r, "ext", "monil", "MONI", 0, 255, 1, "ML{v:3};", "ML;", @"^ML(?<v>\d{3});$", "raw", "Niveau du moniteur d'émission : 000 à 255.");
            KKnob(r, "ext", "voxg", "VOX GAIN", 0, 255, 1, "VG00{v:3};", "VG00;", @"^VG00(?<v>\d{3});$", "raw", "Gain VOX de l'entrée micro : 000 à 255.");
            KwRm890(r, true);
            r.Notes.Add("TS-990S : face reprise du TS-890 puis corrigée d'après le manuel PC Command du TS-990S (P1 = 0 principal, split par TB, PC 5-200, MG 0-255, vumètres RM 1 à 5)");
        }

        // ---------------------------------------------------------------------------------------------------- Kenwood d'avant le TS-480 : TS-870S, TS-570 et anciens « mini »
        static void KwOld(RadioDef r, string key, bool mini)
        {
            Ctl p = r.Find("ptt"); if (p != null) { p.OnVal = "TX|1"; p.OffVal = "RX|0"; p.Hint = "Ces postes utilisent TX; et RX; (sans paramètre). L'état est lu dans la réponse à IF; (caractère P8)."; Ctl lt = r.Find("l_tx"); if (lt != null) lt.OnVal = "1|TX"; }
            Ctl ru = r.Find("rup"), rd = r.Find("rdn"); if (ru != null) { ru.Set = "RU;"; ru.Label = "RIT ▲"; } if (rd != null) { rd.Set = "RD;"; rd.Label = "RIT ▼"; }
            Ctl sm = r.Find("sm"); if (sm != null) { sm.Read = "SM;"; sm.Parse = @"^SM(?<v>\d{4});$"; sm.Max = key == "ts870" ? 30 : 15; sm.Hint = "SM; (sans paramètre) : 0000 à " + sm.Max + (key == "ts870" ? " (manuel TS-870S)." : (key == "ts570" ? " (manuel TS-570)." : " : échelle non vérifiée pour ce poste.")); }
            if (mini)
            {
                KDel(r, "swr"); if (key != "ts50" && key != "ts60") KDel(r, "af", "rf", "sql", "mic");
                r.Notes.Add("ancien poste : TX; / RX; sans paramètre, SM; sans paramètre ; vumètre RM et réglages AF / RF / SQL / MIC retirés (absents de la liste des commandes de ce type de poste ; syntaxe non vérifiée)");
                return;
            }
            // TS-870S et TS-570 : AG, RG, SQ... sans le chiffre de récepteur
            Ctl af = r.Find("af"); if (af != null) { af.Set = "AG{v:3};"; af.Read = "AG;"; af.Parse = @"^AG(?<v>\d{3});$"; }
            Ctl sq = r.Find("sql"); if (sq != null) { sq.Set = "SQ{v:3};"; sq.Read = "SQ;"; sq.Parse = @"^SQ(?<v>\d{3});$"; }
            Ctl lb = r.Find("l_busy"); if (lb != null) lb.Parse = @"^BY(?<v>[01]);$";
            Ctl at = r.Find("att"); if (at != null) { at.Items = key == "ts870" ? "OFF=00,6 dB=01,12 dB=02,18 dB=03" : "OFF=00,ATT=01"; at.Set = "RA{v};"; at.Read = "RA;"; at.Parse = @"^RA(?<v>\d\d);$"; }
            Ctl nr = r.Find("nr"); if (nr != null) { nr.Items = "OFF=0,NR=1"; nr.Parse = @"^NR(?<v>[01]);$"; }
            Ctl bc = r.Find("bc"); if (bc != null) { bc.Items = "OFF=0,ON=1"; bc.Parse = @"^BC(?<v>[01]);$"; }
            KDel(r, "tuner", "ts", "dnl", "sh", "sl", "a2b", "bu", "bd");
            if (key == "ts870")
            {
                Ctl pw = r.Find("pwr"); if (pw != null) { pw.Min = 10; pw.Max = 100; pw.Hint = "PC : 010 à 100 (manuel TS-870S)."; }
                KDel(r, "pre", "ca");
                Ctl ag = r.Find("agc"); if (ag != null) { r.C.Remove(ag); KKnob(r, "rx", "agc", "AGC", 0, 255, 1, "GT{v:3};", "GT;", @"^GT(?<v>\d{3});$", "raw", "Constante AGC : 000 à 255 (000 à 005 = coupé) (manuel TS-870S)."); }
                KwRm480(r, key);
            }
            else
            {
                KDel(r, "agc", "vox", "lock"); Ctl pr = r.Find("pre"); if (pr != null) { pr.Set = "PA{v};"; pr.Parse = @"^PA(?<v>[01])\d?;$"; }
                Ctl ca = r.Find("ca"); if (ca != null) ca.Hint = "CA : zero-beat CW (manuel TS-570).";
                KwRm480(r, key);
                r.Notes.Add("TS-570 : seules les commandes lues dans l'annexe du manuel sont conservées (bornes de PC, MG, KS non vérifiées)");
            }
        }

        // ---------------------------------------------------------------------------------------------------- Elecraft K3 / K3S, KX3, KX2
        static void KwEcCommon(RadioDef r, string key)
        {
            Ctl p = r.Find("ptt"); if (p != null) { p.Set = "{v};"; p.Read = "TQ;"; p.Parse = @"^TQ(?<v>[01]);$"; p.OnVal = "TX|1"; p.OffVal = "RX|0"; p.Hint = "Elecraft : TX; émet, RX; revient en réception ; l'état est lu par TQ; (TQ0 / TQ1). TX; est ignoré en modes FSK-D / PSK-D."; Ctl lt = r.Find("l_tx"); if (lt != null) lt.OnVal = "1|TX"; }
            Ctl off = r.Find("poff"); if (off != null) { off.W = 118; off.Label = "OFF"; off.Tip = "PS0; éteint le poste. Elecraft : PS1; ne peut pas l'allumer (touche ON retirée)."; }
            Ctl md = r.Find("md0"); if (md != null) md.Items = "LSB=1,USB=2,CW=3,FM=4,AM=5,DATA=6,CW-R=7,DATA-R=9";
            Ctl af = r.Find("af"); if (af != null) { af.Set = "AG{v:3};"; af.Read = "AG;"; af.Parse = @"^AG(?<v>\d{3});$"; af.Max = 255; }
            Ctl sq = r.Find("sql"); if (sq != null) { sq.Set = "SQ{v:3};"; sq.Read = "SQ;"; sq.Parse = @"^SQ(?<v>\d{3});$"; }
            Ctl lk = r.Find("lock"); if (lk != null) { lk.Set = "LK{v};"; lk.Parse = @"^LK(?<v>[01]);$"; }
            Ctl ru = r.Find("rup"), rd = r.Find("rdn"); if (ru != null) { ru.Set = "RU;"; ru.Label = "RIT ▲"; } if (rd != null) { rd.Set = "RD;"; rd.Label = "RIT ▼"; }
            KDel(r, "onoff", "tuner", "fine", "ts", "l_busy", "bc", "nr", "bu", "bd", "a2b", "ca", "dnl", "proc", "sh", "sl", "fr", "ft", "comp", "alc");
            Ctl sm = r.Find("sm"); if (sm != null) { sm.Read = "SM;"; sm.Parse = @"^SM(?<v>\d{4});$"; sm.Max = 15; sm.Hint = "SM; : 0000 à 0015 (0000 à 0021 en mode K31) ; 0000 en émission."; }
            KTog(r, "split", "SPLIT", "FT{v};", "FT;", @"^FT(?<v>[01]);$", "1", "0").Hint = "FT1; = émission sur le VFO B (split) ; FT0; = émission sur le VFO A. FR0; annule le split.";
            KRow(r, "dt", "SOUS-MODE DATA", 340, "DATA A=0,AFSK A=1,FSK D=2,PSK D=3", "DT{v};", "DT;", @"^DT(?<v>[0-3]);$").Hint = "DT : sous-mode utilisé quand le mode est DATA.";
            KKnob(r, "ext", "cp", "PROC NIV.", 0, 40, 1, "CP{v:3};", "CP;", @"^CP(?<v>\d{3});$", "raw", "Compression de la parole : 000 (coupée) à 040.");
            KKnob(r, "ext", "monil", "MONI", 0, 60, 1, "ML{v:3};", "ML;", @"^ML(?<v>\d{3});$", "raw", "Niveau du moniteur : 000 à 060.");
            KKnob(r, "ext", "bw", "LARGEUR", 0, 500, 1, "BW{v:4};", "BW;", @"^BW(?<v>\d{4});$", "raw", "Largeur de filtre en unités de 10 Hz (quantifiée par le poste).");
        }
        static void KwK3(RadioDef r, string key)
        {
            bool k3 = key == "k3", kx2 = key == "kx2";
            KwEcCommon(r, key);
            Ctl rf = r.Find("rf"); if (rf != null) { rf.Max = 250; rf.Hint = "RG : 000 à 250 (KX3 / KX2 : 250 = gain maximum)."; }
            Ctl sq = r.Find("sql"); if (sq != null) sq.Max = 29;
            Ctl mic = r.Find("mic"); if (mic != null) { mic.Max = 60; mic.Hint = "MG : 000 à 060."; }
            Ctl pw = r.Find("pwr"); if (pw != null) { pw.Min = 0; pw.Parse = @"^PC(?<v>\d{3})\d?;$"; pw.Max = k3 ? 110 : 15; pw.Hint = k3 ? "PC : 000 à 012 W, ou 000 à 110 W avec l'ampli KPA3." : "PC : 000 à 015 W, ou 000 à 110 W avec l'ampli KXPA100 (clic droit, Max = 110)."; }
            Ctl ks = r.Find("ks"); if (ks != null) { ks.Min = 8; ks.Max = 50; }
            if (kx2) { Ctl md = r.Find("md0"); if (md != null) md.Items = "LSB=1,USB=2,CW=3,AM=5,DATA=6,CW-R=7,DATA-R=9"; }
            Ctl at = r.Find("att"); if (at != null) { at.Items = "OFF=00,ATT 10 dB=01|10"; at.Set = "RA{v};"; at.Read = "RA;"; at.Parse = @"^RA(?<v>\d\d);$"; at.Hint = "RA : 00 / 01 (-10 dB). K3S : 00 / 05 / 10 / 15 (réglage fin par le menu du poste)."; }
            Ctl pre = r.Find("pre"); if (pre != null) { pre.Items = k3 ? "OFF=0,PRE 1=1,PRE 2=2" : "OFF=0,ON=1"; pre.Set = "PA{v};"; pre.Read = "PA;"; pre.Parse = @"^PA(?<v>[0-2]);$"; if (k3) pre.Hint = "PRE 2 : seulement avec le module KXV3B (standard sur K3S), bandes 12 / 10 / 6 m."; }
            Ctl agc = r.Find("agc"); if (agc != null) { agc.Items = "FAST=002,SLOW=004"; agc.Set = "GT{v:3};"; agc.Read = "GT;"; agc.Parse = @"^GT(?<v>\d{3});$"; agc.Hint = "GT : 002 = FAST, 004 = SLOW."; }
            if (!k3) KDel(r, "vox");
            // vumètres : SWR (SW) ; Po pour KX3 / KX2 (PO)
            Ctl sw = r.Find("swr"); if (sw == null) sw = KMeter(r, "swr", "SWR", 244, 348, 480, 40, "SW;", @"^SW(?<v>\d{3});$", null);
            sw.Read = "SW;"; sw.Parse = @"^SW(?<v>\d{3});$"; sw.Max = 40; sw.Hint = "SW : ROS x 10 (010 à 999) ; mis à jour pendant l'émission.";
            if (!k3) { sw.Y = 386; KMeter(r, "po", "Po", 244, 348, 480, 150, "PO;", @"^PO(?<v>\d{3});$", "PO : puissance en dixièmes de watt (mode QRP) ou en watts (QRO) ; échelle 0 à 150 (clic droit pour changer)."); }
            // ajouts
            KRow(r, "ant", "ANTENNE", 224, "ANT 1=1,ANT 2=2", "AN{v};", "AN;", @"^AN(?<v>[12]);$");
            if (k3)
            {
                KAct(r, "bu", "BAND ▲", "SWT10;").Hint = "K3 : touche BAND+ (SWT10)."; KAct(r, "bd", "BAND ▼", "SWT09;").Hint = "K3 : touche BAND- (SWT09).";
                KAct(r, "a2b", "A=B", "SWT13;").Hint = "K3 : touche A>B (SWT13)."; KAct(r, "swap", "A/B", "SWT11;").Hint = "K3 : touche A/B (SWT11)."; KAct(r, "spot", "SPOT", "SWT42;").Hint = "K3 : touche SPOT (SWT42).";
            }
            if (k3 || kx2) KAct(r, "txtune", "TX TUNE", "SWH16;").Hint = "Maintien de la touche XMIT / TUNE (SWH16) : émet une porteuse d'accord. Revenir en réception avec la touche ÉMISSION.";
            r.Notes.Add("Elecraft " + key.ToUpperInvariant() + " : face refaite d'après le manuel de programmation (rev. G5) : TX; / RX; / TQ;, SM; sans paramètre, MG 0-60, KS 8-50 ; pas de ON (PS1 impossible), ni NR / notch / PROC on-off / BU-BD / VV par CAT" + (k3 ? " ; vumètres Po / ALC (BG) non repris" : "") + ". Lecture des icônes ATT / NR / NOTCH par DS non faite (octets 0x80-0xFF).");
        }

        // ---------------------------------------------------------------------------------------------------- Elecraft K4
        static void KwK4(RadioDef r)
        {
            KwEcCommon(r, "k4");
            KDel(r, "vox", "nb", "att", "pre", "agc", "rf", "rup", "rdn", "swr", "monil");
            Ctl sq = r.Find("sql"); if (sq != null) sq.Max = 40;
            Ctl af = r.Find("af"); if (af != null) af.Max = 60;
            Ctl mic = r.Find("mic"); if (mic != null) { mic.Max = 80; mic.Hint = "MG : 000 à 080."; }
            Ctl pw = r.Find("pwr"); if (pw != null) { pw.Min = 1; pw.Max = 110; pw.Set = "PC{v:3}H;"; pw.Read = "PC;"; pw.Parse = @"^PC(?<v>\d{3})[LH];$"; pw.Hint = "PCnnnH : 1 à 110 W (gamme H). Gammes L (0,1 à 10 W) et X (mW) non reprises."; }
            Ctl ks = r.Find("ks"); if (ks != null) { ks.Min = 8; ks.Max = 100; }
            Ctl sm = r.Find("sm"); if (sm != null) { sm.Parse = @"^SM(?<v>\d{2}|\d{4});$"; sm.Hint = "SM; : 0000 à 0015 (mode K40) ou 00 à 42 (mode K41)."; }
            Ctl cp = r.Find("cp"); if (cp != null) { cp.Max = 30; cp.Hint = "CP : 000 à 030 (SSB seulement)."; }
            Ctl poff = r.Find("poff"); if (poff != null) poff.Tip = "PS0; éteint le poste (PS8; le redémarre). PS1; ne peut pas l'allumer.";
            KAct(r, "bu", "BAND ▲", "BN+;"); KAct(r, "bd", "BAND ▼", "BN-;");
            KRow(r, "ant", "ANTENNE TX", 340, "ANT 1=1,ANT 2=2,ANT 3=3", "AN{v};", "AN;", @"^AN(?<v>[1-3]);$");
            KRow(r, "tu", "TUNE", 340, "OFF=0,TUNE=1,TUNE LP=2,ATU=3", "TU{v};", "TU;", @"^TU(?<v>[0-3]);$").Hint = "TU : 1 = TUNE (porteuse), 2 = TUNE à puissance réduite, 3 = accord de l'ATU. Revenir à OFF pour arrêter.";
            KRow(r, "at", "ATU", 224, "BYPASS=1,AUTO=2", "AT{v};", "AT;", @"^AT(?<v>[12]);$");
            KTog(r, "txtest", "TX TEST", "TS{v};", "TS;", @"^TS(?<v>[01]);$", "1", "0").Hint = "TS : émission d'essai sans puissance.";
            Ctl po = KMeter(r, "po", "Po", 244, 348, 480, 150, "TM1;", @"^TM\d{3}\d{3}(?<v>\d{3})\d{3};$", "TM : flux des mesures d'émission (ALC, CMP, Po, ROS) envoyé automatiquement après TM1; (envoyé à la connexion).");
            po.Period = 1000;
            KMeter(r, "swr", "SWR", 244, 386, 480, 40, "TM1;", @"^TM\d{3}\d{3}\d{3}(?<v>\d{3});$", "ROS x 10 (champ ddd du flux TM).").NoPoll = true;
            KMeter(r, "alc", "ALC", 736, 310, 494, 10, "TM1;", @"^TM(?<v>\d{3})\d{3}\d{3}\d{3};$", "ALC en barres (champ aaa du flux TM).").NoPoll = true;
            KMeter(r, "comp", "COMP", 736, 348, 494, 30, "TM1;", @"^TM\d{3}(?<v>\d{3})\d{3}\d{3};$", "Compression en dB (champ bbb du flux TM).").NoPoll = true;
            r.Init = "AI0;TM1;";
            r.Notes.Add("Elecraft K4 : face refaite d'après le manuel de programmation (rev. D5) ; non reprises (formats à plusieurs champs ou signe) : RF (RG-nn), ATT / PRE / NB / NR / AGC (RA$ PA$ NB$ NR$ GT$), VOX (VXmv), RIT +/- par RU$n.");
        }

        // ---------------------------------------------------------------------------------------------------- Elecraft K2
        static void KwK2(RadioDef r)
        {
            Ctl p = r.Find("ptt"); if (p != null) { p.Set = "{v};"; p.Read = "TQ;"; p.Parse = @"^TQ(?<v>[01]);$"; p.OnVal = "TX|1"; p.OffVal = "RX|0"; p.Hint = "K2 : TX; émet, RX; revient en réception ; état par TQ;."; Ctl lt = r.Find("l_tx"); if (lt != null) lt.OnVal = "1|TX"; }
            KDel(r, "af", "rf", "mic", "swr", "fr", "ft");
            Ctl md = r.Find("md0"); if (md != null) md.Items = "LSB=1,USB=2,CW=3,RTTY=6,CW-R=7,RTTY-R=9";
            Ctl sq = r.Find("sql"); if (sq != null) { sq.Set = "SQ{v:3};"; sq.Read = "SQ;"; sq.Parse = @"^SQ(?<v>\d{3});$"; sq.Max = 250; sq.Hint = "SQ : 000 à 250 (unités différentes du K3)."; }
            Ctl ru = r.Find("rup"), rd = r.Find("rdn"); if (ru != null) { ru.Set = "RU;"; ru.Label = "RIT ▲"; } if (rd != null) { rd.Set = "RD;"; rd.Label = "RIT ▼"; }
            Ctl sm = r.Find("sm"); if (sm != null) { sm.Read = "SM;"; sm.Parse = @"^SM(?<v>\d{4});$"; sm.Max = 15; sm.Hint = "SM; : 0000 à 0015 ; 0000 en émission."; }
            KKnob(r, "rx", "pwr", "PUISSANCE", 0, 15, 1, "PC{v:3};", "PC;", @"^PC(?<v>\d{3});$", "watt", "PC : 000 à 015 W (gamme basse) ou 000 à 150 (haute) : clic droit, Max = 150.");
            KKnob(r, "ext", "ks", "SPEED", 9, 50, 1, "KS{v:3};", "KS;", @"^KS(?<v>\d{3});$", "wpm", "KS : 009 à 050.");
            KTog(r, "lock", "LOCK", "LK{v};", "LK;", @"^LK(?<v>[01]);$", "1", "0");
            KTog(r, "split", "SPLIT", "FT{v};", "FT;", @"^FT(?<v>[01]);$", "1", "0").Hint = "FT1; = émission sur le VFO B (split) ; FT0; = VFO A.";
            KRow(r, "ant", "ANTENNE", 224, "ANT 1=1,ANT 2=2", "AN{v};", "AN;", @"^AN(?<v>[12]);$");
            r.Notes.Add("Elecraft K2 : face d'après le manuel KIO2 (rev. E) ; PS ne peut ni allumer ni éteindre ; pas de AG / RG / MG ; non repris : NB, filtre FW.");
        }
    }
}
