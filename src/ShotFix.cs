using System;
using System.Drawing;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Outil de mise au point (captures --shot) : Control.DrawToBitmap peint les éléments dans l'ordre inverse de l'empilement et les cadres recouvrent les boutons.
    // Ici on repeint la scène du fond vers le dessus, comme le fait l'affichage à distance (RemoteSrv).
    public static class ShotFix
    {
        public static void Paint(Form f, Control stage, Bitmap bmp)
        {
            Point o = stage.PointToScreen(Point.Empty); o = new Point(o.X - f.Left, o.Y - f.Top);
            using (Graphics g = Graphics.FromImage(bmp)) Rec(stage, g, bmp, o);
        }
        static void Rec(Control p, Graphics g, Bitmap bmp, Point origin)
        {
            for (int i = p.Controls.Count - 1; i >= 0; i--)
            {
                Control c = p.Controls[i]; if (!c.Visible || c.Width < 1 || c.Height < 1) continue;
                Point pos = new Point(origin.X + c.Left, origin.Y + c.Top);
                if (c is Panel && c.Controls.Count > 3) { Rec(c, g, bmp, pos); continue; }
                using (Bitmap tmp = new Bitmap(c.Width, c.Height))
                {
                    using (Graphics tg = Graphics.FromImage(tmp)) tg.DrawImage(bmp, new Rectangle(0, 0, c.Width, c.Height), new Rectangle(pos.X, pos.Y, c.Width, c.Height), GraphicsUnit.Pixel);
                    c.DrawToBitmap(tmp, new Rectangle(0, 0, c.Width, c.Height)); g.DrawImage(tmp, pos);
                }
            }
        }
    }
}
