using System;
using System.Collections.Generic;

namespace HamRadioLink
{
    // Postes « Portable » (face smartphone, portrait) : un jumeau par poste, même modèle de commandes (celui du poste « FTX-1 Portable », Ftx1Portable_data.cs).
    // Pour les autres postes que le FTX-1, seules les commandes qui existent sur le poste de départ sont créées.
    public static partial class Radios
    {
        public const string Ftx1pKey = "ftx1p";
        // clés d'origine (2.08 à 2.11) conservées pour ne pas perdre les réglages ; les autres postes : <clé>-portable
        static readonly string[] PortLegacyKeys = { "ftx1p", "ft2000p", "ftdx10p", "ft991ap", "ftdx5000p", "ft950p" };
        static readonly string[] PortLegacyBases = { "ftx1", "ft2000", "ftdx10", "ft991a-df5dp", "ftdx5000", "ft950" };
        const string PortSfx = "-portable";
        static readonly string[] PortNo = { "tci", "ftdx5000-f9pk" };   // faces à part (TCI, F9PK) : pas de jumeau Portable
        // famille d'un poste : un poste « Portable » se comporte comme son poste de départ (menu, mémoires, VOX, égaliseur…)
        // une copie de poste (clé « u-… ») se comporte elle aussi comme le poste dont elle vient
        public static string Fam(string key) { return Classic(Origin(key)); }
        static string Classic(string key)
        {
            if (key == null) return key; int i = Array.IndexOf(PortLegacyKeys, key); if (i >= 0) return PortLegacyBases[i];
            return key.EndsWith(PortSfx, StringComparison.Ordinal) ? key.Substring(0, key.Length - PortSfx.Length) : key;
        }
        static string Origin(string key) { if (key == null || !key.StartsWith("u-", StringComparison.Ordinal)) return key; string[] p = UserRadios.Find(key); return p != null ? p[1] : key; }
        // un poste et sa face « Portable » sont le même appareil ; une copie peut être un second appareil du même modèle : elle ne prend jamais la liaison d'un autre
        public static bool Twins(string a, string b) { return Classic(a) == Classic(b); }
        static bool PortKeyed(string key) { return key != null && (Array.IndexOf(PortLegacyKeys, key) >= 0 || key.EndsWith(PortSfx, StringComparison.Ordinal)); }
        public static bool IsPortable(string key) { return PortKeyed(Origin(key)); }
        internal static string PortKey(string baseKey) { int i = Array.IndexOf(PortLegacyBases, baseKey); return i >= 0 ? PortLegacyKeys[i] : baseKey + PortSfx; }
        static bool CanPortable(string bk) { return bk != null && !bk.StartsWith("u-") && !IsPortable(bk) && Array.IndexOf(PortNo, bk) < 0; }

        static RadioDef BuildPortable(string pkey) { RadioDef r = ByKey0(Fam(pkey)); return r == null ? null : PortableFrom(r); }

        // r : poste de départ tout neuf (pas encore complété)
        static RadioDef PortableFrom(RadioDef r)
        {
            string bk = r.Key; Harmonize(r);
            r.Key = PortKey(bk); r.Name = r.Name + " Portable"; r.Portrait = true;
            bool exact = bk == "ftx1";
            Dictionary<string, bool> inLay = new Dictionary<string, bool>();
            foreach (string line in Ftx1pLayout) { string[] p = line.Split('\t'); inLay[p[0]] = true; }
            if (exact) { r.SetCustomLines(Ftx1pCustom); foreach (Ctl c in r.C) if (c.Custom) c.Custom = false; }   // éléments du poste (pas des ajouts de la personne) : ils restent quand ses fichiers de réglages sont lus
            else foreach (Ctl c in r.C) if (!inLay.ContainsKey(c.Id)) c.Removed = c.DRemoved = true;
            foreach (string line in Ftx1pCat)
            {
                string[] p = line.Split('\t'); if (p.Length < 3) continue; Ctl c = r.Find(p[0]); if (c == null) continue;
                switch (p[1])
                {
                    case "Removed": c.Removed = c.DRemoved = p[2] == "1"; break;
                    case "FontPct": { int v; if (int.TryParse(p[2], out v)) c.FontPct = c.DFontPct = Math.Max(40, Math.Min(300, v)); break; }
                    case "Label": c.Label = c.DLabel = p[2]; break;
                }
            }
            foreach (string line in Ftx1pLayout)
            {
                string[] p = line.Split('\t'); if (p.Length < 5) continue; Ctl c = r.Find(p[0]); if (c == null) continue;
                int x, y, w, h; if (!(int.TryParse(p[1], out x) && int.TryParse(p[2], out y) && int.TryParse(p[3], out w) && int.TryParse(p[4], out h))) continue;
                c.X = c.DX = x; c.Y = c.DY = y; c.W = c.DW = Math.Max(20, w); c.H = c.DH = Math.Max(14, h);
            }
            if (!exact) foreach (Ctl c in r.C) if (c.K == Kind.Choice && c.Row && !c.Removed && inLay.ContainsKey(c.Id)) { c.Row = false; c.Rows = 1; c.Spans = null; }   // rangée de petites cases (AG / NT / N…) : une seule touche qui change de valeur à chaque appui, comme sur le FTX-1 Portable
            { Ctl on = r.Find("onoff"), off = r.Find("poff"); if (on != null && off != null && !on.Removed && !off.Removed && off.X < on.X + on.W + 4 && on.X < off.X + off.W) { int e = off.X + off.W; off.X = off.DX = on.X + on.W + 4; off.W = off.DW = Math.Max(30, e - off.X); } }   // ON / OFF côte à côte, sans se toucher
            if (!exact) { AddPortableCustoms(r, bk); FillHoles(r); }
            Tidy(r); SnapSizes(r); SnapPos(r);
            return r;
        }

        // touches et boutons ajoutés du modèle, repris seulement s'ils existent sur le poste (rôle = rangée d'origine : md0 modes, band bandes, vs VFO A / B)
        static void AddPortableCustoms(RadioDef r, string bk)
        {
            RadioDef t = new RadioDef(); t.SetCustomLines(Ftx1pCustom);
            Ctl bandC = r.Find("band"), modeC = r.Find("md0"); List<Ctl> modeKeys = new List<Ctl>(), bandKeys = new List<Ctl>();
            bool hf = false; if (bandC != null) foreach (Item q in bandC.AllItems) if (q.Label == "3.5") hf = true;
            string usb = null; if (modeC != null) foreach (Item q in modeC.AllItems) if (q.Label == "USB") usb = q.Code;
            foreach (Ctl c in t.C)
            {
                if (c.K == Kind.Choice)
                {
                    Item[] ci = c.AllItems; if (ci.Length != 1 || c.Share.Length == 0) continue;
                    Ctl m = r.Find(c.Share); if (m == null || m.K != Kind.Choice || m.Custom) continue;
                    Item hit = null; bool byLabel = false;
                    foreach (Item q in m.AllItems) if (q.Label == ci[0].Label) { hit = q; byLabel = true; }
                    if (hit == null && c.Share == "vs") foreach (Item q in m.AllItems) if (q.Code == ci[0].Code) hit = q;   // A / B : mêmes codes 0 / 1 sous un autre nom
                    if (hit == null && c.Share == "band" && ci[0].Label == "70") foreach (Item q in m.AllItems) if (q.Label == "GEN") hit = q;   // 70 -> GEN
                    if ((hit == null || bk == "ft2000") && c.Share == "band" && ci[0].Label == "5")
                    {   // poste sans la bande 5 MHz : la touche 5 va sur 5,357 MHz en USB (les postes qui l'ont changent simplement de bande)
                        if (hf && usb != null && r.Find("fa") != null && r.Find("p5357") == null)
                        {
                            c.K = Kind.Action; c.Id = "p5357"; c.Share = ""; c.Local = true; c.Label = c.DLabel = "5"; c.Set = c.DSet = ""; c.Read = c.DRead = ""; c.Parse = c.DParse = ""; c.Items = c.DItems = "";
                            c.Hint = "5,357 MHz en USB (ce poste n'a pas la bande 5 MHz)"; c.Custom = false; r.AddCtl(c); bandKeys.Add(c);
                        }
                        continue;
                    }
                    if (hit == null) continue;
                    if (bk == "ftdx10" && m.Id == "band" && hit.Code == "13") continue;   // touche 70 : traitée à part par le programme (pas de code BS)
                    string lab = byLabel ? c.Label : hit.Label;
                    c.Label = c.DLabel = lab; c.Set = c.DSet = m.Set; c.Read = c.DRead = m.Read; c.Parse = c.DParse = m.Parse; c.Items = c.DItems = lab + "=" + hit.Code + (hit.Alias.Length > 0 ? "|" + string.Join("|", hit.Alias) : ""); c.Hint = "";
                    c.Custom = false; if (r.Find(c.Id) != null) c.Id = r.NewId();
                    r.AddCtl(c); if (c.Share == "md0") modeKeys.Add(c); else if (c.Share == "band") bandKeys.Add(c);
                }
                else
                {
                    Ctl m = null; foreach (Ctl x in r.C) if (!x.Custom && x.K == c.K && x.Read.Length > 0 && x.Read == c.Read) { m = x; break; }
                    if (m == null) m = r.Find(c.Label == "CONT" ? "contf" : c.Label == "NOTCH" ? "notchf" : "-");
                    if (m == null || m.K != c.K) continue;
                    m.Removed = m.DRemoved = false; m.X = m.DX = c.X; m.Y = m.DY = c.Y; m.W = m.DW = c.W; m.H = m.DH = c.H;
                    if (c.Label.Length > 0) m.Label = m.DLabel = c.Label; m.FontPct = m.DFontPct = c.FontPct;
                }
            }
            RepackRow(modeKeys, 692, 1008, 288, 1); RepackRow(bandKeys, 692, 1156, 328, 2);
        }

        // touches d'une même rangée du modèle : celles qui manquent sur ce poste ne laissent pas de trou, les autres se répartissent à largeur égale (jusqu'à rows lignes)
        static void RepackRow(List<Ctl> keys, int x0, int x1, int y0, int maxRows)
        {
            int n = keys.Count; if (n == 0) return;
            keys.Sort(delegate(Ctl a, Ctl b) { return a.Y != b.Y ? a.Y.CompareTo(b.Y) : a.X.CompareTo(b.X); });
            int rows = n <= 7 ? 1 : Math.Min(maxRows, (n + 8) / 9 + 1); if (rows < 1) rows = 1; int per = (n + rows - 1) / rows, i = 0;
            if (maxRows == 2 && n <= 12)
            {   // bandes : lignes de 6 touches de 77 points (la grille des autres commandes)
                for (i = 0; i < n; i++) { Ctl c = keys[i]; c.X = c.DX = x0 + (i % 6) * 78; c.Y = c.DY = y0 + (i / 6) * 40; c.W = c.DW = 77; c.H = c.DH = 39; }
                return;
            }
            for (int r = 0; r < rows && i < n; r++)
            {
                int cnt = Math.Min(per, n - i), w = (x1 - x0 - 1 * (cnt - 1)) / cnt;
                for (int k = 0; k < cnt; k++, i++) { Ctl c = keys[i]; c.X = c.DX = x0 + k * (w + 1); c.Y = c.DY = y0 + r * 40; c.W = c.DW = w; c.H = c.DH = 39; }
            }
        }

        // commandes de la version normale que le modèle n'a pas reprises : placées dans les trous de la face, là où il y a de la place (sinon rien n'est ajouté)
        static readonly string SkipHole = " band md0 md1 vs fa fb dial dial2 bigmeter ptt sm sm1 po swr alc comp idd vdd meter menu rosmeas tunemic ";
        static void FillHoles(RadioDef r)
        {
            const int X0 = 722, X1 = 1202, Y0 = 276, Y1 = 1086;
            List<Ctl> todo = new List<Ctl>(), knobs = new List<Ctl>();
            foreach (Ctl c in r.C)
            {
                if (!c.Removed || c.Custom || c.Id == null || SkipHole.IndexOf(" " + c.Id + " ") >= 0) continue;
                if (c.K == Kind.Toggle || c.K == Kind.Choice || c.K == Kind.Action) todo.Add(c); else if (c.K == Kind.Knob) knobs.Add(c);
            }
            todo.AddRange(knobs);
            // les places sont celles d'un quadrillage régulier (colonnes et lignes du modèle) : tout reste aligné
            int[] cols = { 692, 770, 848, 926, 1004, 1082 };
            List<Ctl> act = new List<Ctl>(); foreach (Ctl o in r.C) if (o.K != Kind.Frame && !o.Hidden && !o.Removed) act.Add(o);
            foreach (Ctl c in todo)
            {
                bool knob = c.K == Kind.Knob; int w = knob ? 77 : 77, h = knob ? 92 : 39, fx = -1, fy = -1;
                for (int y = 288; y + h <= Y1 && fx < 0; y += 40)
                    foreach (int x in cols)
                    {
                        bool free = true;
                        foreach (Ctl o in act) if (x < o.X + o.W + 1 && x + w + 1 > o.X && y < o.Y + o.H + 1 && y + h + 1 > o.Y) { free = false; break; }
                        if (free) { fx = x; fy = y; break; }
                    }
                if (fx < 0) continue;
                c.Removed = c.DRemoved = false; c.X = c.DX = fx; c.Y = c.DY = fy; c.W = c.DW = w; c.H = c.DH = h;
                if (c.K == Kind.Choice) { c.Row = false; c.Rows = 1; c.Spans = null; }
                act.Add(c);
            }
        }
        // ---- mise en forme finale : touches de même forme = mêmes dimensions, écarts égaux (grille de 6 colonnes de 76 points, 2 points d'écart, lignes de 40 de pas, touches de 38 points)
        static bool TidyBtn(Ctl c)
        {
            if (c.Removed || c.Hidden || c.Ghost || c.Id == null) return false;
            if (c.K != Kind.Toggle && c.K != Kind.Choice && c.K != Kind.Action) return false;
            if (c.K == Kind.Choice && c.Row && c.AllItems.Length > 1) return false;
            if (c.Id == "step" || c.Id == "ptt" || c.Id == "tunemic" || c.Id == "rosmeas" || c.Id == "bigmeter") return false;
            return c.H >= 34 && c.H <= 52 && c.W >= 40 && c.W <= 260;
        }
        static bool TidyHit(List<Ctl> all, Ctl a, int x, int y, int w, int h)
        {
            foreach (Ctl o in all)
            {
                if (o == a || TidyBtn(o) || o.K == Kind.Frame || o.Ghost || o.Hidden || o.Removed || o.Id == "bigmeter" || o.Id == "bigmeter2" || o.Id == "tunemic" || o.Id == "rosmeas" || o.Id == "step") continue;
                if (x < o.X + o.W && o.X < x + w && y < o.Y + o.H && o.Y < y + h) return true;
            }
            return false;
        }
        static bool TidyBtnHit(List<Ctl> l, int x, int y, int w, int h) { foreach (Ctl o in l) if (x < o.X + o.W && o.X < x + w && y < o.Y + o.H && o.Y < y + h) return true; return false; }
        static void Tidy(RadioDef r)
        {
            List<Ctl> b = r.C.FindAll(TidyBtn); if (b.Count == 0) return;
            b.Sort(delegate(Ctl p, Ctl q) { return p.Y != q.Y ? p.Y.CompareTo(q.Y) : p.X.CompareTo(q.X); });
            // rangées : boutons dont le haut est à moins de 10 points l'un de l'autre
            List<List<Ctl>> rows = new List<List<Ctl>>();
            foreach (Ctl c in b) { if (rows.Count > 0 && c.Y - rows[rows.Count - 1][0].Y <= 10) rows[rows.Count - 1].Add(c); else { List<Ctl> n = new List<Ctl>(); n.Add(c); rows.Add(n); } }
            List<Ctl> done = new List<Ctl>();
            foreach (List<Ctl> row in rows)
            {
                row.Sort(delegate(Ctl p, Ctl q) { return p.X.CompareTo(q.X); });
                int y0 = row[0].Y; foreach (Ctl c in row) y0 = Math.Min(y0, c.Y);
                // même ligne et même hauteur (39) pour toute la rangée, sur les lignes d'un pas de 40 (4 points entre deux rangées)
                int y = 288 + 40 * (int)Math.Round((y0 - 288) / 40.0); bool ok = true;
                foreach (Ctl c in row) if (TidyHit(r.C, c, c.X, y, c.W, 39) || TidyBtnHit(done, c.X, y, c.W, 39)) { ok = false; break; }
                if (ok) foreach (Ctl c in row) { c.Y = c.DY = y; c.H = c.DH = 39; }
                else
                {
                    ok = true; foreach (Ctl c in row) if (TidyHit(r.C, c, c.X, y0, c.W, 39) || TidyBtnHit(done, c.X, y0, c.W, 39)) { ok = false; break; }
                    if (ok) foreach (Ctl c in row) { c.Y = c.DY = y0; c.H = c.DH = 39; }
                }
                done.AddRange(row);
                // grille de 6 colonnes (rangées de 6 touches au plus, dans la zone des commandes)
                bool inX = true; foreach (Ctl c in row) if (c.X < 680 || c.X + c.W > 1170) inX = false;
                if (inX && row.Count >= 7 && row.Count <= 9)
                {   // rangée de 7 à 9 touches : largeurs égales sur toute la zone
                    int n = row.Count, w = (464 - 1 * (n - 1)) / n; bool free = true;
                    for (int i = 0; i < n; i++) if (TidyHit(r.C, row[i], 692 + i * (w + 1), row[i].Y, w, row[i].H)) { free = false; break; }
                    if (free) for (int i = 0; i < n; i++) { row[i].X = row[i].DX = 692 + i * (w + 1); row[i].W = row[i].DW = w; }
                    continue;
                }
                bool inZone = inX && row.Count <= 6;
                if (!inZone) continue;
                int[] nx = new int[row.Count], nw = new int[row.Count]; int next = 0; bool fit = true;
                for (int i = 0; i < row.Count; i++)
                {
                    Ctl c = row[i]; int col = (int)Math.Round((c.X - 692) / 78.0), span = Math.Max(1, (int)Math.Round((c.W + 1) / 78.0));
                    col = Math.Max(col, next); if (col > 5) { fit = false; break; } if (col + span > 6) span = 6 - col;
                    nx[i] = 692 + col * 78; nw[i] = span * 78 - 1; next = col + span;
                }
                if (fit) for (int i = 0; i < row.Count; i++) if (TidyHit(r.C, row[i], nx[i], row[i].Y, nw[i], row[i].H)) { fit = false; break; }   // tout ou rien : une rangée à moitié recalée se chevaucherait
                if (fit) for (int i = 0; i < row.Count; i++) { Ctl c = row[i]; c.X = c.DX = nx[i]; c.W = c.DW = nw[i]; }
            }
        }
        // les postes « Portable » : chacun à sa place dans l'ordre alphabétique de la liste
        static List<RadioDef> WithPortables(List<RadioDef> l)
        {
            List<RadioDef> fresh = Base(); foreach (IM m in IcomModels()) fresh.Add(Icom(m)); fresh.AddRange(Y5All()); fresh.AddRange(LegAll());   // exemplaires neufs (le complément de face ne se fait qu'une fois par poste)
            foreach (RadioDef f in fresh) if (CanPortable(f.Key)) { RadioDef p = PortableFrom(f); if (p != null) l.Add(p); }
            l.Sort(delegate(RadioDef a, RadioDef b) { return NatCmp(a.Name, b.Name); });
            return l;
        }
    }
}
