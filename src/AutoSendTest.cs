using System;
using System.Drawing;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Essai de l'encart « Transfert du log en cours » à la fermeture (HRL_ONLY=autosend) : progression qui avance, clic sur « Annuler », arrêt propre ; capture dans autosend.png
    public static class AutoSendTest
    {
        static FieldInfo F(string n) { return typeof(Journal.AutoSend).GetField(n, BindingFlags.NonPublic | BindingFlags.Static); }
        public static void Run(Action<bool, string> check, string pngDir)
        {
            F("busy").SetValue(null, true); F("cancel").SetValue(null, false); F("pTotal").SetValue(null, 40); F("pDone").SetValue(null, 0); F("pSvc").SetValue(null, "Service d'essai");
            bool sawCancel = false; int worked = 0;
            Thread w = new Thread(delegate()
            {   // faux envoi : 4 contacts toutes les 150 ms, s'arrête proprement dès que l'annulation est demandée
                while (worked < 40 && !(bool)F("cancel").GetValue(null)) { Thread.Sleep(400); worked += 4; F("pDone").SetValue(null, worked); }
                sawCancel = (bool)F("cancel").GetValue(null); Thread.Sleep(200); F("busy").SetValue(null, false);
            });
            System.Windows.Forms.Timer t = new System.Windows.Forms.Timer(); t.Interval = 700; int tick = 0; string txt = "";
            t.Tick += delegate
            {
                tick++; Form f = null; foreach (Form x in Application.OpenForms) if (x.Text == "HamRadioLink" && x.Controls.Count == 4) f = x; if (f == null) return;
                if (tick == 1) { foreach (Control c in f.Controls) if (c is Label && c.Text.Contains("/")) txt = c.Text; try { using (Bitmap b = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(b, new Rectangle(0, 0, b.Width, b.Height)); b.Save(System.IO.Path.Combine(pngDir, "autosend.png"), System.Drawing.Imaging.ImageFormat.Png); } } catch { } }
                if (tick == 2) { foreach (Control c in f.Controls) { Button bt = c as Button; if (bt != null) bt.PerformClick(); } t.Stop(); }
            };
            w.Start(); t.Start(); DateTime t0 = DateTime.Now;
            MethodInfo m = typeof(Journal.AutoSend).GetMethod("WaitQuit", BindingFlags.NonPublic | BindingFlags.Static); m.Invoke(null, null);
            double sec = (DateTime.Now - t0).TotalSeconds; w.Join(); t.Dispose();
            check(txt.Contains("Service d'essai") && txt.Contains(" / 40"), "Encart de fermeture : progression affichée (« " + txt + " »)");
            check(sawCancel, "Encart de fermeture : le bouton Annuler demande l'arrêt");
            check(worked < 40 && sec < 5, "Encart de fermeture : arrêt propre avant la fin (" + worked + "/40 envoyés, " + sec.ToString("0.0") + " s)");
        }
    }
}
