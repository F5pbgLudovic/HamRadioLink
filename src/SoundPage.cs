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
            SoundState(94, key);

            Part("Ordinateur", 244);
            Pick("Micro", true, "micro.id", "micro.nom", "(aucun)", 270); Pick("Sortie pour l'écoute", false, "ecoute.id", "ecoute.nom", "Sortie par défaut de Windows", 300);
            CheckBox hear = Box("Écouter le poste sur le PC", 330, SoundCards.Hears(key)), talk = Box("Envoyer le micro du PC au poste, seulement pendant l'émission", 354, SoundCards.Talks(key));
            hear.CheckedChanged += delegate { SoundCards.Hear(key, hear.Checked); }; talk.CheckedChanged += delegate { SoundCards.Talk(key, talk.Checked); };

            string ck = "micro.carte." + key; if (Cfg.Get(ck, "").Length == 0 && MicRoute.CardFor(key).Length > 0) { Cfg.Set("micro.cartenom." + key, MicRoute.CardNameFor(key)); Cfg.Set(ck, MicRoute.CardFor(key)); }      // ancien réglage commun à tous les postes
            Part("Carte son du poste" + (rig != null && rig.Def != null ? " (" + rig.Def.Name + ")" : ""), 384);
            Pick("Son qui vient du poste", true, "rx." + key + ".carte", "rx." + key + ".cartenom", "(aucune)", 410); Pick("Son envoyé au poste", false, ck, "micro.cartenom." + key, "(aucune)", 440);
            Label d = Lbl(!net ? "Elle sert aussi à TUNE, T-CALL, la mesure du ROS, au téléphone et au serveur TCI." : TuneTone.Net(key) != null ? "En ce moment, elle ne sert pas : le son passe par le réseau, la tonalité du TUNE aussi." : "En ce moment, elle sert seulement à la tonalité du TUNE : le reste du son passe par le réseau.", 6, 468, 600); d.ForeColor = T.Dim;

            Part("Liaison par le réseau (IC-7760, TS-890S)", 498);
            Lbl("Son gardé d'avance (ms)", 6, 531, 200); NumericUpDown a = Num(50, 500, 10, 0, SoundCards.Ahead, 210, 528, 70); a.ValueChanged += delegate { Cfg.SetInt("lan.reserve", (int)a.Value); SoundCards.Changed(); };
            Label e = Lbl("Plus il y en a, moins le son se coupe, mais plus il est en retard. 150 convient ; montez-le en Wi-Fi.", 292, 523, 318); e.ForeColor = T.Dim; e.Height = 38;
        }
        // état du son, relu deux fois par seconde : le titre dit par où il passe, le texte dit le reste
        internal const int StateHeight = 122;
        void SoundState(int y, string key)
        {
            Label h = Part("", y), l = Lbl("", 6, y + 25, 600); l.Height = StateHeight; string old = null;
            EventHandler show = delegate { string s = SoundCards.Now(key); if (s == old) return; old = s; int i = s.IndexOf('\n'); h.Text = i < 0 ? "État du son" : s.Substring(0, i).TrimEnd('.'); l.Text = s.Substring(i + 1); l.AccessibleName = h.Text; l.ForeColor = SoundCards.Wrong(s) ? T.Red : T.Cyan; }; show(null, null);
            Timer t = new Timer(); t.Interval = 500; t.Tick += delegate { if (l.IsDisposed || l.Parent == null) { t.Stop(); t.Dispose(); return; } show(null, null); }; t.Start();
        }
        Label Part(string title, int y) { Label l = Lbl(title, 6, y, 600); l.Font = new Font("Segoe UI Semibold", 11f); l.ForeColor = T.Amber; return l; }
        void Pick(string label, bool input, string id, string name, string none, int y) { LanCombo(label, input, id, name, none, y).SelectedIndexChanged += delegate { SoundCards.Changed(); }; }
        CheckBox Box(string text, int y, bool on) { CheckBox c = new CheckBox(); c.Text = text; c.SetBounds(6, y, 600, 24); c.ForeColor = T.Text; c.Checked = on; page.Controls.Add(c); return c; }
    }
}
