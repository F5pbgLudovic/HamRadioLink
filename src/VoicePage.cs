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
            Wipe(); Head("Voix", "HamRadioLink dit à voix haute la fréquence, le mode, les réglages et les alertes, pour s'en servir sans regarder l'écran. Voix de Windows en 20 langues ou, en français, celle de F5PBG. Ctrl + Maj + V : marche / arrêt.");
            CheckBox on = new CheckBox(); on.Text = "Activer la voix"; on.Font = new Font("Segoe UI Semibold", 10f); on.SetBounds(6, 94, 200, 26); on.ForeColor = T.Text; on.Checked = Voice.On; page.Controls.Add(on);
            Button test = Mk("Écouter un essai", 210, 92, 150), hush = Mk("Faire taire", 368, 92, 110); hush.Click += delegate { Voice.Stop(); };
            // ---- langue, voix et sortie. La liste des voix suit la langue choisie.
            List<Voice.Installed> vs = null; bool fill = false; Lbl("Langue et voix", 6, 131, 92); ComboBox lg = new ComboBox(), cv = new ComboBox(); lg.DropDownStyle = cv.DropDownStyle = ComboBoxStyle.DropDownList; lg.AccessibleName = "Langue de la voix"; cv.AccessibleName = "Voix"; lg.SetBounds(100, 128, 104, 24); cv.SetBounds(210, 128, 180, 24); cv.DropDownWidth = 240; page.Controls.Add(lg); page.Controls.Add(cv);
            Action voices = delegate
            {
                fill = true; vs = Voice.Voices(); cv.Items.Clear(); foreach (Voice.Installed v in vs) cv.Items.Add(v.Name.Replace("Microsoft ", "")); int vi = vs.FindIndex(delegate(Voice.Installed v) { return v.Id == Voice.VoiceId; }); cv.Enabled = vs.Count > 0; if (vs.Count == 0) cv.Items.Add("aucune voix " + VoiceLang.Adj(VoiceLang.Code)); cv.SelectedIndex = Math.Max(0, vi); fill = false;
            };
            foreach (string c in VoiceLang.Codes) lg.Items.Add(VoiceLang.Name(c)); lg.SelectedIndex = Array.IndexOf(VoiceLang.Codes, VoiceLang.Code); voices();
            lg.SelectedIndexChanged += delegate { Cfg.Set("voix.langue", VoiceLang.Codes[lg.SelectedIndex]); Cfg.Save(); voices(); VoiceCmd.LangChanged(); };
            cv.SelectedIndexChanged += delegate { if (!fill && cv.SelectedIndex >= 0 && cv.SelectedIndex < vs.Count) { Cfg.Set(Voice.IdKey, vs[cv.SelectedIndex].Id); Cfg.Save(); } };
            Lbl("Vitesse", 400, 131, 50); VoiceBar("Vitesse de la voix", "voix.vitesse", -8, 8, Voice.Speed, 450, 128, 158);
            LanCombo("Sortie", false, "voix.sortie", "voix.sortienom", "Sortie par défaut de Windows", 160, 100, 290).AccessibleName = "Sortie son de la voix"; Lbl("Volume", 400, 163, 50); VoiceBar("Volume de la voix", "voix.volume", 5, 100, Voice.Volume, 450, 160, 158);
            VoiceCheck("J'écoute au casque : la voix parle aussi pendant l'émission et avec le VOX", "voix.casque", false, 6, 192, 590);
            Label why = Lbl("Sans casque, elle se tait tant que le poste émet ou que son VOX écoute le micro : elle partirait sur l'air.", 24, 216, 590); why.ForeColor = T.Dim;
            VoiceCheck("Lecteur d'écran NVDA ou JAWS : il se tait pendant que HamRadioLink parle", VoiceReaders.Key, true, 6, 240, 590).Height = 22;
            // ---- annonces
            Label a = Lbl("Annoncer", 6, 266, 200); a.Font = new Font("Segoe UI Semibold", 11f); a.ForeColor = T.Amber;
            for (int i = 0; i < VoiceWatch.Kinds.GetLength(0); i++) VoiceCheck(VoiceWatch.Kinds[i, 1], "voix.dire." + VoiceWatch.Kinds[i, 0], true, 6 + i % 2 * 300, 289 + i / 2 * 22, 294).Height = 22;
            // ---- touches
            Label kh = Lbl("Touches, dans toutes les fenêtres du programme", 6, 424, 385); kh.Font = new Font("Segoe UI Semibold", 11f); kh.ForeColor = T.Amber; string[] col = new string[2]; Label[] kl = { Lbl("", 6, 450, 290), Lbl("", 306, 450, 300) };
            Action keys = delegate { col[0] = "Tab, Maj+Tab : touche suivante, précédente\n"; col[1] = "+ ou − : changer la touche choisie\n"; col[0] += "+ + rapide : valider la fenêtre ouverte\n"; col[1] += "Échap : fermer la fenêtre ouverte\n"; foreach (string l in VoiceWatch.KeyList().Split('\n')) { string[] p = l.Split('\t'); col[0] += p[0] + "\n"; col[1] += (p.Length > 1 ? p[1] : "") + "\n"; } for (int i = 0; i < 2; i++) { kl[i].Height = 122; kl[i].Text = col[i]; } }; keys();
            Button pk = Mk("Mettre les touches proposées", 396, 420, 210); pk.Height = 26; new ToolTip().SetToolTip(pk, "Touches F à changer dans « Raccourcis », rubrique « Voix ».");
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
