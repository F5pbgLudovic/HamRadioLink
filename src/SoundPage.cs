using System;
using System.Drawing;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Paramètres > Cartes son : le seul endroit où elles se choisissent toutes, avec l'état du son au-dessus (voir SoundCards et NetSound)
    public partial class OptionsDlg
    {
        internal const int SoundId = 8;
        void SoundPage()
        {
            Wipe(); string key = rig != null && rig.Def != null ? rig.Def.Key : ""; bool net = NetSound.Of(key) != null;
            Head("Cartes son", "Toutes les cartes son se choisissent ici. Les menus du clic droit (touche PTT, bouton de volume AF) montrent et changent ces mêmes choix. Un changement est pris tout de suite.");
            Label now = SoundState(96, key);

            Part("Ordinateur", 208);
            Pick("Micro", true, "micro.id", "micro.nom", "(aucun)", 236); Pick("Sortie pour l'écoute", false, "ecoute.id", "ecoute.nom", "Sortie par défaut de Windows", 266);
            CheckBox hear = Box("Écouter le poste sur le PC", 298, SoundCards.Hears(key)), talk = Box("Envoyer le micro du PC au poste, seulement pendant l'émission", 324, SoundCards.Talks(key));
            hear.CheckedChanged += delegate { SoundCards.Hear(key, hear.Checked); }; talk.CheckedChanged += delegate { SoundCards.Talk(key, talk.Checked); };

            string ck = "micro.carte." + key; if (Cfg.Get(ck, "").Length == 0 && MicRoute.CardFor(key).Length > 0) { Cfg.Set("micro.cartenom." + key, MicRoute.CardNameFor(key)); Cfg.Set(ck, MicRoute.CardFor(key)); }      // ancien réglage commun à tous les postes
            Part("Carte son du poste" + (rig != null && rig.Def != null ? " (" + rig.Def.Name + ")" : ""), 360);
            Pick("Son qui vient du poste", true, "rx." + key + ".carte", "rx." + key + ".cartenom", "(aucune)", 388); Pick("Son envoyé au poste", false, ck, "micro.cartenom." + key, "(aucune)", 418);
            Label d = Lbl(net ? "En ce moment, elle ne sert pas : le son passe par le réseau." : "Elle sert aussi à TUNE, T-CALL, la mesure du ROS, au téléphone et au serveur TCI.", 6, 446, 600); d.ForeColor = T.Dim;

            Part("Liaison par le réseau (IC-7760, TS-890S)", 480);
            Lbl("Son gardé d'avance (ms)", 6, 511, 200); NumericUpDown a = Num(50, 500, 10, 0, SoundCards.Ahead, 210, 508, 70); a.ValueChanged += delegate { Cfg.SetInt("lan.reserve", (int)a.Value); SoundCards.Changed(); };
            Label e = Lbl("Plus il y en a, moins le son se coupe, mais plus il est en retard. 150 convient dans la plupart des cas ; montez-le en Wi-Fi.", 6, 536, 600); e.ForeColor = T.Dim; e.Height = 38;
        }
        // état du son, relu deux fois par seconde
        Label SoundState(int y, string key)
        {
            Part("En service maintenant", y); Label l = Lbl("", 6, y + 26, 600); l.Height = 84; l.AccessibleName = "état du son";
            EventHandler show = delegate { string s = SoundCards.Now(key); if (l.Text == s) return; l.Text = s; l.ForeColor = SoundCards.Wrong(s) ? T.Red : T.Cyan; }; show(null, null);
            Timer t = new Timer(); t.Interval = 500; t.Tick += delegate { if (l.IsDisposed || l.Parent == null) { t.Stop(); t.Dispose(); return; } show(null, null); }; t.Start(); return l;
        }
        void Part(string title, int y) { Label l = Lbl(title, 6, y, 600); l.Font = new Font("Segoe UI Semibold", 11f); l.ForeColor = T.Amber; }
        void Pick(string label, bool input, string id, string name, string none, int y) { LanCombo(label, input, id, name, none, y).SelectedIndexChanged += delegate { SoundCards.Changed(); }; }
        CheckBox Box(string text, int y, bool on) { CheckBox c = new CheckBox(); c.Text = text; c.SetBounds(6, y, 600, 24); c.ForeColor = T.Text; c.Checked = on; page.Controls.Add(c); return c; }
    }
}
