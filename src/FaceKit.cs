using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace HamRadioLink
{
    // Tables communes aux anciens Yaesu (tonalités CTCSS, codes DCS) et rangement automatique des commandes en cadres logiques
    public static class Y5T
    {
        // 39 tonalités CTCSS dans l'ordre des manuels FT-100 (p.100, P1 = 00 à 26 hex), FT-920 (note 11, 01 à 27 hex) et FT-847 (p.93)
        public static readonly string[] Tones = { "67.0", "69.3", "71.9", "74.4", "77.0", "79.7", "82.5", "85.4", "88.5", "91.5", "94.8", "97.4", "100.0", "103.5", "107.2", "110.9", "114.8", "118.8", "123.0", "127.3", "131.8", "136.5", "141.3", "146.2", "151.4", "156.7", "162.2", "167.9", "173.8", "179.9", "186.2", "192.8", "203.5", "210.7", "218.1", "225.7", "233.6", "241.8", "250.3" };
        // FT-847 (manuel p.93) : octet D1 de chaque tonalité, dans le même ordre
        public static readonly string[] Tone847 = { "3F", "39", "1F", "3E", "0F", "3D", "1E", "3C", "0E", "3B", "1D", "3A", "0D", "1C", "0C", "1B", "0B", "1A", "0A", "19", "09", "18", "08", "17", "07", "16", "06", "15", "05", "14", "04", "13", "03", "12", "02", "11", "01", "10", "00" };
        // 33 tonalités du FT-1000MP (Mark-V p.96, E = 00 à 20 hex)
        public static readonly string[] ToneMp = { "67.0", "71.9", "77.0", "82.5", "88.5", "94.8", "100.0", "103.5", "107.2", "110.9", "114.8", "118.8", "123.0", "127.3", "131.8", "136.5", "141.3", "146.2", "151.4", "156.7", "162.2", "167.9", "173.8", "179.9", "186.2", "192.8", "203.5", "210.7", "218.1", "225.7", "233.6", "241.8", "250.3" };
        // 104 codes DCS dans l'ordre des manuels (FT-100 p.100 : P1 = 00 à 67 hex)
        public static readonly string[] Dcs = ("023 025 026 031 032 036 043 047 051 053 054 065 071 072 073 074 114 115 116 122 125 131 132 134 143 145 152 155 156 162 165 172 174 205 212 223 225 226 243 244 245 246 251 252 255 261 263 265 266 271 274 306 311 315 325 331 332 343 346 351 356 364 365 371 411 412 413 423 431 432 445 446 452 454 455 462 464 465 466 503 506 516 523 526 532 546 565 606 612 624 627 631 632 654 662 664 703 712 723 731 732 734 743 754").Split(' ');

        // « 67.0 Hz=0670,69.3 Hz=0693,... » : tonalité × 10 en BCD (FT-817 / 857 / 897, commande 0B)
        public static string ItemsBcdTone() { StringBuilder sb = new StringBuilder(); foreach (string t in Tones) { if (sb.Length > 0) sb.Append(','); sb.Append(t + " Hz=" + t.Replace(".", "").PadLeft(4, '0')); } return sb.ToString(); }
        // « 023=0023,... » : code DCS en BCD sur 4 chiffres (commande 0C)
        public static string ItemsBcdDcs() { StringBuilder sb = new StringBuilder(); foreach (string t in Dcs) { if (sb.Length > 0) sb.Append(','); sb.Append("DCS " + t + "=" + t.PadLeft(4, '0')); } return sb.ToString(); }
        // « 67.0 Hz=3F,... » (FT-847)
        public static string ItemsTone847() { StringBuilder sb = new StringBuilder(); for (int i = 0; i < Tones.Length; i++) { if (sb.Length > 0) sb.Append(','); sb.Append(Tones[i] + " Hz=" + Tone847[i]); } return sb.ToString(); }
        // « 67.0 Hz=00,... » : index de la tonalité, de first (hex) en montant (FT-100 : 00, FT-920 : 01, FT-1000MP : 00)
        public static string ItemsIndex(string[] list, int first) { StringBuilder sb = new StringBuilder(); for (int i = 0; i < list.Length; i++) { if (sb.Length > 0) sb.Append(','); sb.Append(list[i] + " Hz=" + (first + i).ToString("X2")); } return sb.ToString(); }
        // « DCS 023=00,... » : index du code (FT-100, P1 = 00 à 67 hex)
        public static string ItemsDcsIndex() { StringBuilder sb = new StringBuilder(); for (int i = 0; i < Dcs.Length; i++) { if (sb.Length > 0) sb.Append(','); sb.Append("DCS " + Dcs[i] + "=" + i.ToString("X2")); } return sb.ToString(); }
    }

    // Groupe de commandes : un cadre titré qui reçoit ses éléments rangés en lignes
    public class FGrp
    {
        public string Id, Title; public List<Ctl> L = new List<Ctl>();
        public FGrp(string id, string title) { Id = id; Title = title; }
        public FGrp Add(Ctl c) { L.Add(c); return this; }
    }

    static class FaceKit
    {
        public class Col { public int X, W, Y, Bottom; public Col(int x, int w, int y, int bottom) { X = x; W = w; Y = y; Bottom = bottom; } }
        // range les groupes dans les colonnes libres (dans l'ordre) : un groupe est mis dans la première colonne où il tient entier
        public static void Pack(Bld b, List<FGrp> gs, params Col[] cols)
        {
            foreach (FGrp g in gs)
            {
                if (g.L.Count == 0) continue; bool placed = false;
                for (int ci = 0; ci < cols.Length && !placed; ci++)
                {
                    Col col = cols[ci]; int h; if (!Layout(g, col, false, out h)) continue;
                    if (col.Y + h > col.Bottom && ci < cols.Length - 1) continue;
                    Layout(g, col, true, out h); b.Frame(g.Id, g.Title, col.X, col.Y, col.W, h); col.Y += h + 10; placed = true;
                }
            }
        }
        // calcule (et si apply : applique) la position des éléments d'un groupe dans une colonne ; la hauteur d'une ligne est celle de son plus grand élément
        static bool Layout(FGrp g, Col col, bool apply, out int height)
        {
            int x = col.X + 14, y = col.Y + 30, rowH = 0, rows = 0; int right = col.X + col.W - 12;
            foreach (Ctl c in g.L)
            {
                if (c.K == Kind.Choice && !c.Row && c.W >= 262) c.W = col.W < 700 ? 282 : 262;
                if (x + c.W > right && x > col.X + 14) { x = col.X + 14; y += rowH + 8; rowH = 0; rows++; }
                if (apply) { c.X = x; c.Y = y; }
                x += c.W + 8; rowH = Math.Max(rowH, c.H);
            }
            height = y + rowH + 12 - col.Y; return true;
        }
        // range l'élément dans le groupe
        public static Ctl Rd(this Ctl c, FGrp g) { g.L.Add(c); return c; }
        // éléments de taille normale
        public static Ctl Cho(Bld b, string id, string label, string items, string set, string hint) { Ctl c = b.Cho(id, label, 0, 0, 282, 56, items, set, "", ""); c.Hint = hint; return c; }
        public static Ctl Act(Bld b, string id, string label, string set, string hint) { Ctl c = b.Act(id, label, 0, 0, 138, 44, set); c.Hint = hint; return c; }
        public static Ctl Tog(Bld b, string id, string label, string set, string on, string off, string hint) { Ctl c = b.Tog(id, label, 0, 0, 138, 44, set, "", "", on, off); c.Hint = hint; return c; }
        public static Ctl Led(Bld b, string id, string label, string read, string parse, string accent, string hint) { Ctl c = b.LedRd(id, label, 0, 0, 138, 30, read, parse, accent); c.Hint = hint; return c; }
    }
}
