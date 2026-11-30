using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace HamRadioLink
{
    // Habillage « métal brossé » propre au poste FT-991A DF5DP (essai 1.30) : boutons et vernier à disque d'acier brossé, logo, touches DTMF.
    // Tout est dessiné par le code (aucune image dans l'exe) ; les autres postes ne passent jamais ici.
    public static class Look
    {
        // Option par poste (Paramètres > Look des boutons) : activée d'office pour le FT-991A DF5DP seulement, jamais pour les autres postes sauf choix de l'utilisateur
        public static bool Enabled(string key) { return key != null && Cfg.GetBool("look.metal." + key, key == "ft991a-df5dp"); }
        public static bool On(HW w) { return w != null && w.Rig != null && w.Rig.Def != null && Enabled(w.Rig.Def.Key); }
        // logo et cadres sans titre : propres à la disposition du FT-991A DF5DP
        public static bool Df5(HW w) { return On(w) && w.Rig.Def.Key == "ft991a-df5dp"; }

        static readonly Dictionary<int, Bitmap> cache = new Dictionary<int, Bitmap>();
        static int Hash(int n) { unchecked { uint h = (uint)n * 2654435761u; h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; return (int)(h & 0xFFFF); } }

        static double Shade(double r, double th, bool dial)
        {
            double v;
            if (dial)
            {
                if (r > 0.985) v = 30; else if (r > 0.93) v = 135 + 100 * Math.Cos(th + 2.36); else if (r > 0.915) v = 28;
                else
                {
                    double lob = Math.Abs(Math.Cos(th + 0.9)) * 0.7 + Math.Cos(2 * th + 0.3) * 0.3; lob = Math.Pow(Math.Max(0, (lob + 0.3) / 1.3), 1.3);
                    double st = (Hash((int)((th + Math.PI) * 300)) / 65535.0 - 0.5) * 8; v = 24 + 165 * lob + st * 0.7 + 10 * Math.Cos(9 * th); if (r < 0.03) v = 120;
                }
            }
            else if (r > 0.955) v = 60 + 60 * Math.Cos(th - 0.8);
            else if (r > 0.905) v = 200 + 40 * Math.Cos(th + 0.6);
            else if (r > 0.885) v = 34;
            else
            {
                double lob = Math.Cos(6 * th + 0.5) * 0.6 + Math.Cos(2 * th + 1.0) * 0.25 + Math.Cos(th + 2.2) * 0.15;
                double streak = (Hash((int)((th + Math.PI) * 300)) / 65535.0 - 0.5) * 20 * Math.Min(1.0, 0.35 + r);
                v = 118 + 92 * lob + streak * 0.6; if (r < 0.05) v = 120;
            }
            return v;
        }

        // Disque d'acier brossé : rayons clairs et sombres en éventail, liseré chromé, aucun fond
        public static Bitmap Disc(int d) { return Disc(d, false); }
        public static Bitmap Disc(int d, bool dial)
        {
            if (d < 8) d = 8; int ck = dial ? -d : d; Bitmap bm; if (cache.TryGetValue(ck, out bm)) return bm;
            bm = new Bitmap(d, d, PixelFormat.Format32bppPArgb); int[] px = new int[d * d]; double R = d / 2.0;
            for (int y = 0; y < d; y++) for (int x = 0; x < d; x++)
            {
                double sv = 0; int cov = 0;   // 3 x 3 sous-pixels : bords et liseré sans crénelage
                for (int sy = 0; sy < 3; sy++) for (int sx = 0; sx < 3; sx++)
                {
                    double dx = x + (sx + 0.5) / 3 - R, dy = y + (sy + 0.5) / 3 - R, r = Math.Sqrt(dx * dx + dy * dy) / R; if (r > 1.0) continue;
                    sv += Shade(r, Math.Atan2(dy, dx), dial); cov++;
                }
                if (cov == 0) continue; int g = (int)(sv / cov); if (g < 0) g = 0; if (g > 255) g = 255; int bl = Math.Min(255, g + 3);
                int a = cov * 255 / 9;
                px[y * d + x] = (a << 24) | ((g * a / 255) << 16) | ((g * a / 255) << 8) | (bl * a / 255);
            }
            BitmapData bd = bm.LockBits(new Rectangle(0, 0, d, d), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb); Marshal.Copy(px, 0, bd.Scan0, px.Length); bm.UnlockBits(bd);
            cache[ck] = bm; return bm;
        }

        // Bouton rotatif : disque d'acier + repère à l'angle de la valeur (ang en degrés, 135 = minimum) + petits crans en bas
        public static void Knob(Graphics g, float cx, float cy, float d, double ang, float k)
        {
            float dd = Math.Max(8f, d - 9 * k);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(Disc((int)Math.Round(dd)), cx - dd / 2, cy - dd / 2, dd, dd);
            double a = ang * Math.PI / 180.0; float r1 = dd / 2 * 0.80f, r2 = dd / 2 * 0.93f;
            using (Pen p = new Pen(Color.FromArgb(225, 228, 232), 1.2f * k)) { p.StartCap = LineCap.Flat; p.EndCap = LineCap.Flat; g.DrawLine(p, cx + (float)Math.Cos(a) * r1, cy + (float)Math.Sin(a) * r1, cx + (float)Math.Cos(a) * r2, cy + (float)Math.Sin(a) * r2); }
            float rt = d / 2 - 3.2f * k; using (Brush b = new SolidBrush(Color.FromArgb(78, 78, 84)))
                for (int i = 0; i < 19; i++) { double ta = (45 + i * 5.0) * Math.PI / 180.0; float sz = 2.2f * k; g.FillRectangle(b, cx + (float)Math.Cos(ta) * rt - sz / 2, cy + (float)Math.Sin(ta) * rt - sz / 2, sz, sz); }
        }

        // Vernier : couronne crantée noire qui tourne avec le geste, disque d'acier brossé, alvéole pour le doigt
        public static void Dial(Graphics g, float cx, float cy, float D, double ang, float k)
        {
            float R = D / 2; SmoothingMode sm = g.SmoothingMode; g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Brush b = new SolidBrush(Color.FromArgb(0, 0, 0))) g.FillEllipse(b, cx - R, cy - R, D, D);
            float r0 = R * 0.80f, rg = R * 0.835f; int n = 48; double pitch = 360.0 / n, tilt = 3.4 * Math.PI / 180, gw = 2.3 * Math.PI / 180;
            // couronne : bande unie gris anthracite, puis facettes inclinées séparées par de fines rainures à bord éclairé
            using (Brush b = new SolidBrush(Color.FromArgb(62, 64, 66))) g.FillEllipse(b, cx - R + 0.6f, cy - R + 0.6f, D - 1.2f, D - 1.2f);
            for (int i = 0; i < n; i++)
            {
                double a0 = (ang + i * pitch) * Math.PI / 180, a1 = a0 + gw, am = a0 + (pitch * Math.PI / 180) * 0.5; double lit = Math.Cos(am + 0.8 + tilt);
                int gv = (int)(64 + 16 * lit);
                PointF[] f = new PointF[] { P(cx, cy, rg, a1), P(cx, cy, R - 0.6f, a1 + tilt), P(cx, cy, R - 0.6f, a0 + pitch * Math.PI / 180 + tilt), P(cx, cy, rg, a0 + pitch * Math.PI / 180) };
                using (LinearGradientBrush lb = new LinearGradientBrush(P(cx, cy, rg, am), P(cx, cy, R, am + tilt), Color.FromArgb(gv + 8, gv + 9, gv + 11), Color.FromArgb(gv - 14, gv - 13, gv - 11))) g.FillPolygon(lb, f);
                PointF[] q = new PointF[] { P(cx, cy, rg, a0), P(cx, cy, R + 1f, a0 + tilt), P(cx, cy, R + 1f, a1 + tilt), P(cx, cy, rg, a1) };
                using (LinearGradientBrush gb = new LinearGradientBrush(P(cx, cy, rg, a0), P(cx, cy, R, a0 + tilt), Color.FromArgb(48, 50, 52), Color.FromArgb(6, 6, 7))) g.FillPolygon(gb, q);
                using (Pen hp = new Pen(Color.FromArgb(Math.Min(255, gv + 44), Math.Min(255, gv + 45), Math.Min(255, gv + 47)), 1f)) g.DrawLine(hp, P(cx, cy, rg, a1), P(cx, cy, R - 0.8f, a1 + tilt));
                using (Pen hp = new Pen(Color.FromArgb(gv + 28, gv + 29, gv + 31), 1f)) g.DrawLine(hp, P(cx, cy, R - 1.4f, a1 + tilt + 0.02), P(cx, cy, R - 1.4f, a0 + pitch * Math.PI / 180 + tilt - 0.02));
            }
            using (Pen p = new Pen(Color.FromArgb(40, 41, 43), 1f * k)) g.DrawEllipse(p, cx - rg, cy - rg, 2 * rg, 2 * rg);
            float dd = r0 * 2 * 0.99f; g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(Disc((int)Math.Round(dd), true), cx - dd / 2, cy - dd / 2, dd, dd);
            double da = (ang - 79) * Math.PI / 180; float dr = R * 0.13f, dx = cx + (float)Math.Cos(da) * R * 0.60f, dy = cy + (float)Math.Sin(da) * R * 0.60f;
            RectangleF rc = new RectangleF(dx - dr, dy - dr, 2 * dr, 2 * dr);
            using (LinearGradientBrush b = new LinearGradientBrush(rc, Color.FromArgb(70, 70, 74), Color.FromArgb(175, 175, 178), 55f)) g.FillEllipse(b, rc);
            using (Pen p = new Pen(Color.FromArgb(24, 24, 26), 1.5f * k)) g.DrawEllipse(p, rc);
            using (Pen p = new Pen(Color.FromArgb(150, 215, 215, 218), 1f * k)) g.DrawArc(p, rc.X + 1.5f * k, rc.Y + 1.5f * k, rc.Width - 3 * k, rc.Height - 3 * k, 200, 110);
            g.SmoothingMode = sm;
        }
        static PointF P(float cx, float cy, float r, double a) { return new PointF(cx + (float)(Math.Cos(a) * r), cy + (float)(Math.Sin(a) * r)); }

        // Logo « YAESU / FT-991A » (plaque grise) ; coordonnées relatives au cadre ALIMENTATION / ÉMISSION
        public static void Logo(Graphics g, float k)
        {
            SmoothingMode sm = g.SmoothingMode; g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            using (Brush b = new SolidBrush(Color.Black)) g.FillRectangle(b, 40 * k, 2 * k, 152 * k, 71 * k);
            using (Brush b = new SolidBrush(Color.FromArgb(143, 145, 144))) g.FillRectangle(b, 43 * k, 7 * k, 147 * k, 64 * k);
            Fit(g, "YAESU", "Times New Roman", FontStyle.Bold | FontStyle.Italic, new RectangleF(44 * k, 10 * k, 82 * k, 16 * k), Color.FromArgb(38, 38, 40));
            using (Pen p = new Pen(Color.FromArgb(205, 60, 60), 1.4f * k)) g.DrawLine(p, 44 * k, 27 * k, 126 * k, 27 * k);
            Fit(g, "FT-991A", "Arial", FontStyle.Bold, new RectangleF(44 * k, 36 * k, 139 * k, 27 * k), Color.FromArgb(8, 36, 108));
            g.SmoothingMode = sm;
        }
        // texte étiré exactement dans le rectangle (hauteur des capitales = hauteur du rectangle)
        static void Fit(Graphics g, string s, string face, FontStyle st, RectangleF box, Color c)
        {
            using (GraphicsPath gp = new GraphicsPath())
            {
                gp.AddString(s, new FontFamily(face), (int)st, 100f, new PointF(0, 0), StringFormat.GenericTypographic); RectangleF b = gp.GetBounds(); if (b.Width < 1 || b.Height < 1) return;
                using (Matrix m = new Matrix()) { m.Translate(box.X, box.Y); m.Scale(box.Width / b.Width, box.Height / b.Height); m.Translate(-b.X, -b.Y); gp.Transform(m); }
                using (Brush br = new SolidBrush(c)) g.FillPath(br, gp);
            }
        }
    }
}
