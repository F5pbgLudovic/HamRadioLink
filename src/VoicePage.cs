using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Paramètres > Voix (2.39). Chaque case et chaque liste porte un nom accessible : la page se lit aussi avec un lecteur d'écran.
    public partial class OptionsDlg
    {
        CheckBox VoiceCheck(string text, string key, bool def, int x, int y, int w)
        {
            CheckBox c = new CheckBox(); c.Text = text; c.SetBounds(x, y, w, 24); c.ForeColor = T.Text; c.Checked = Cfg.GetBool(key, def); page.Controls.Add(c); c.CheckedChanged += delegate { Cfg.SetBool(key, c.Checked); Cfg.Save(); }; return c;
        }
        TrackBar VoiceBar(string name, string key, int min, int max, int val, int x, int y, int w)
        {
            TrackBar t = new TrackBar(); t.AutoSize = false; t.TickStyle = TickStyle.None; t.Minimum = min; t.Maximum = max; t.SmallChange = Math.Max(1, (max - min) / 20); t.LargeChange = Math.Max(1, (max - min) / 5); t.Value = Math.Max(min, Math.Min(max, val)); t.AccessibleName = name; t.SetBounds(x, y, w, 28);
            page.Controls.Add(t); t.ValueChanged += delegate { Cfg.SetInt(key, t.Value); Cfg.Save(); }; return t;
        }
        void VoicePage()
        {
            page.Controls.Clear(); Head("Voix", "HamRadioLink dit à voix haute la fréquence, le mode, les réglages et les alertes, avec une voix française de Windows. Pour l'utiliser sans regarder l'écran. Ctrl + Maj + V : voix marche / arrêt.");
            CheckBox on = new CheckBox(); on.Text = "Activer la voix"; on.Font = new Font("Segoe UI Semibold", 10f); on.SetBounds(6, 94, 200, 26); on.ForeColor = T.Text; on.Checked = Voice.On; page.Controls.Add(on);
            Button test = Mk("Écouter un essai", 210, 92, 150), hush = Mk("Faire taire", 368, 92, 110); hush.Click += delegate { Voice.Stop(); };
            // ---- voix et sortie
            List<Voice.Installed> vs = Voice.Voices(); Lbl("Voix", 6, 131, 90); ComboBox cv = new ComboBox(); cv.DropDownStyle = ComboBoxStyle.DropDownList; cv.AccessibleName = "Voix"; cv.SetBounds(100, 128, 230, 24); page.Controls.Add(cv);
            foreach (Voice.Installed v in vs) cv.Items.Add(v.Name.Replace("Microsoft ", "")); int vi = vs.FindIndex(delegate(Voice.Installed v) { return v.Id == Voice.VoiceId; }); if (vs.Count == 0) { cv.Items.Add("aucune voix française"); cv.Enabled = false; } cv.SelectedIndex = Math.Max(0, vi);
            cv.SelectedIndexChanged += delegate { if (cv.SelectedIndex >= 0 && cv.SelectedIndex < vs.Count) { Cfg.Set("voix.id", vs[cv.SelectedIndex].Id); Cfg.Save(); } };
            Lbl("Vitesse", 346, 131, 56); VoiceBar("Vitesse de la voix", "voix.vitesse", -8, 8, Voice.Speed, 402, 128, 200);
            LanCombo("Sortie", false, "voix.sortie", "voix.sortienom", "Sortie par défaut de Windows", 160, 100, 230).AccessibleName = "Sortie son de la voix"; Lbl("Volume", 346, 163, 56); VoiceBar("Volume de la voix", "voix.volume", 5, 100, Voice.Volume, 402, 160, 200);
            VoiceCheck("J'écoute au casque : la voix parle aussi pendant l'émission et avec le VOX", "voix.casque", false, 6, 192, 590);
            Label why = Lbl("Sans casque, elle se tait tant que le poste émet ou que son VOX écoute le micro : elle partirait sur l'air.", 24, 216, 590); why.ForeColor = T.Dim;
            // ---- annonces
            Label a = Lbl("Annoncer", 6, 246, 200); a.Font = new Font("Segoe UI Semibold", 11f); a.ForeColor = T.Amber;
            for (int i = 0; i < VoiceWatch.Kinds.GetLength(0); i++) VoiceCheck(VoiceWatch.Kinds[i, 1], "voix.dire." + VoiceWatch.Kinds[i, 0], true, 6 + i % 2 * 300, 272 + i / 2 * 26, 294);
            // ---- touches
            Label kh = Lbl("Touches (fenêtre principale active)", 6, 408, 400); kh.Font = new Font("Segoe UI Semibold", 11f); kh.ForeColor = T.Amber; string[] col = new string[2]; Label[] kl = { Lbl("", 6, 434, 290), Lbl("", 306, 434, 300) };
            Action keys = delegate { col[0] = col[1] = ""; foreach (string l in VoiceWatch.KeyList().Split('\n')) { string[] p = l.Split('\t'); col[0] += p[0] + "\n"; col[1] += (p.Length > 1 ? p[1] : "") + "\n"; } for (int i = 0; i < 2; i++) { kl[i].Height = 100; kl[i].Text = col[i]; } }; keys();
            Button pk = Mk("Mettre les touches proposées", 6, 536, 210); Lbl("À changer dans « Raccourcis », rubrique « Voix ».", 226, 542, 380).ForeColor = T.Dim;
            pk.Click += delegate { int n = VoiceWatch.ProposeKeys(); keys(); if (n == 0) MessageBox.Show(this, "Rien à changer : chaque commande de la voix a déjà sa touche, ou la touche proposée sert à autre chose.", "Voix"); };
            // ---- état, rafraîchi pendant que la page est ouverte
            Label st = Lbl("", 486, 92, 140); st.Height = 34; st.ForeColor = T.Dim; ToolTip tt = new ToolTip(); Timer tm = new Timer(); tm.Interval = 400;
            Action show = delegate { string e = vs.Count == 0 ? Voice.NoVoice : Voice.Error; st.ForeColor = e != null ? T.Red : T.Dim; st.Text = e != null ? "Problème : voir ci-dessous" : Voice.On && Voice.Muted ? "En ce moment muette : émission ou VOX" : ""; why.Text = e != null ? "Voix impossible : " + e : "Sans casque, elle se tait tant que le poste émet ou que son VOX écoute le micro : elle partirait sur l'air."; why.ForeColor = e != null ? T.Red : T.Dim; why.Height = e != null ? 30 : 24; tt.SetToolTip(why, e ?? ""); if (on.Checked != Voice.On) on.Checked = Voice.On; };
            tm.Tick += delegate { if (st.IsDisposed || st.Parent == null) { tm.Stop(); tm.Dispose(); return; } show(); }; tm.Start(); show();
            on.CheckedChanged += delegate { if (on.Checked == Voice.On) return; if (on.Checked) { VoiceWatch.TurnOn(); keys(); Voice.Say("Voix activée.", Voice.Ask, null); } else VoiceWatch.TurnOff(); };
            test.Click += delegate { Voice.Say((VoiceWords.Is(Voice.VoiceId) ? "Voix activée" : "Essai de la voix") + ". 14 mégahertz 230, U S B, puissance 50 watts.", Voice.Ask, null); };
        }
    }
}
