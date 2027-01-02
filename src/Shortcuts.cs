using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Raccourcis clavier réglés par l'opérateur (Paramètres > Raccourcis) : AUCUNE combinaison n'est fournie d'office, sauf Ctrl + Maj + V (voix marche / arrêt) et les touches que la voix propose quand on l'active (VoiceWatch).
    // Stockage dans settings.ini : « sc.<commande> = <Keys en nombre> » (commandes du programme) ou « sc.<poste>.<commande> = … » (touches du poste).
    public static class Shortcuts
    {
        public class Cmd { public string Id, Cat, Label, Said; public Cmd(string id, string cat, string label) { Id = id; Cat = cat; Label = Said = label; } }      // Said : son nom dans la voix (« éteindre le poste » pour « OFF »)

        public static List<Cmd> Fixed()
        {
            List<Cmd> l = new List<Cmd>();
            string t = "Émission";
            l.Add(new Cmd("ptt-toggle", t, "PTT : un appui émet, l'appui suivant coupe"));
            l.Add(new Cmd("ptt-hold", t, "PTT maintenu : émet tant que la touche est enfoncée"));
            l.Add(new Cmd("ptt-off", t, "Couper l'émission tout de suite"));
            string f = "Fréquence";
            l.Add(new Cmd("f-up", f, "Fréquence + un pas"));
            l.Add(new Cmd("f-down", f, "Fréquence − un pas"));
            l.Add(new Cmd("f-up1k", f, "Fréquence + 1 kHz"));
            l.Add(new Cmd("f-down1k", f, "Fréquence − 1 kHz"));
            string p = "Programme";
            l.Add(new Cmd("connect", p, "Connecter / Déconnecter"));
            l.Add(new Cmd("applock", p, "Verrouiller le programme (Lock)"));
            l.Add(new Cmd("log", p, "Ouvrir le Log"));
            l.Add(new Cmd("contest", p, "Bouton Contest : Prio Phone"));
            l.Add(new Cmd("server", p, "Ouvrir le Serveur"));
            l.Add(new Cmd("share", p, "Ouvrir le Partage"));
            l.Add(new Cmd("amp", p, "Ouvrir l'Ampli"));
            l.Add(new Cmd("monitor", p, "Ouvrir le Moniteur CAT"));
            l.Add(new Cmd("alerts", p, "Ouvrir les Alertes"));
            l.Add(new Cmd("options", p, "Ouvrir les Paramètres"));
            for (int i = 0; i < VoiceWatch.Reads.GetLength(0); i++) l.Add(new Cmd(VoiceWatch.Reads[i, 0], "Voix (si elle est activée)", VoiceWatch.Reads[i, 1])); l.Add(new Cmd(VoiceCmd.KeyId, "Ordres parlés (s'ils sont activés)", "Donner un ordre : tenir la touche en parlant"));
            return l;
        }

        // touches de la face du poste : bascules (t:), actions (a:), choix suivant / précédent (n: p:)
        public static List<Cmd> ForRig(RadioDef d)
        {
            List<Cmd> l = new List<Cmd>(); if (d == null) return l; HashSet<string> seen = new HashSet<string>();
            foreach (Ctl c in d.C)
            {
                if (c.Hidden || c.Removed || c.Ghost || !c.HasCat || c.Id == "ptt" || string.IsNullOrEmpty(c.Id)) continue;
                string lab = !string.IsNullOrEmpty(c.Label) ? c.Label : (!string.IsNullOrEmpty(c.DLabel) ? c.DLabel : c.Id); lab = lab.Replace("\r", " ").Replace("\n", " ").Trim();
                if (c.K == Kind.Toggle && seen.Add("t:" + c.Id)) l.Add(new Cmd("t:" + c.Id, "Touches du poste (bascules)", lab));
                else if (c.K == Kind.Action && seen.Add("a:" + c.Id)) l.Add(new Cmd("a:" + c.Id, "Touches du poste (actions)", lab));
                else if (c.K == Kind.Choice && c.ItemList.Length > 1 && seen.Add("n:" + c.Id)) { l.Add(new Cmd("n:" + c.Id, "Choix du poste (valeur suivante / précédente)", lab + " : valeur suivante")); l.Add(new Cmd("p:" + c.Id, "Choix du poste (valeur suivante / précédente)", lab + " : valeur précédente")); }
            }
            foreach (Cmd x in l) { Ctl c = d.Find(x.Id.Substring(2)); if (c != null) x.Said = NavCtl.Said(d, c) + (x.Id[0] == 'n' ? ", valeur suivante" : x.Id[0] == 'p' ? ", valeur précédente" : ""); } return l;
        }

        static bool IsRig(string id) { return id.IndexOf(':') >= 0; }
        public static string CfgKey(RadioDef d, string id) { return IsRig(id) ? "sc." + (d != null ? d.Key : "") + "." + id : "sc." + id; }
        public static Keys Get(RadioDef d, string id) { int v; return int.TryParse(Cfg.Get(CfgKey(d, id), ""), out v) ? (Keys)v : Keys.None; }
        public static void Set(RadioDef d, string id, Keys k) { if (k == Keys.None) Cfg.Remove(CfgKey(d, id)); else Cfg.Set(CfgKey(d, id), ((int)k).ToString()); Cfg.Save(); }
        public static string Name(Keys k) { if (k == Keys.None) return ""; if (k == Keys.RControlKey) return "Ctrl droite"; try { return new KeysConverter().ConvertToString(k).Replace("Oemcomma", ",").Replace("OemPeriod", "."); } catch { return k.ToString(); } }

        // touches réservées : les flèches et Échap gardent leur rôle fixe (fréquence, coupure de l'émission)
        public static bool Reserved(Keys k) { Keys c = k & Keys.KeyCode; bool plain = (k & (Keys.Control | Keys.Alt | Keys.Shift)) == 0; return plain && (c == Keys.Left || c == Keys.Right || c == Keys.Up || c == Keys.Down || c == Keys.Escape || c == Keys.Tab || c == Keys.Return || c == Keys.Space); }

        // commande déjà associée à cette combinaison (pour le poste d, commandes du programme comprises), sinon null
        public static string UsedBy(RadioDef d, Keys k, string exceptId)
        {
            if (k == Keys.None) return null; if (k == VoiceWatch.ToggleKey) return "Voix marche / arrêt";
            List<Cmd> all = Fixed(); all.AddRange(ForRig(d));
            foreach (Cmd c in all) if (c.Id != exceptId && Get(d, c.Id) == k) return c.Label;
            return null;
        }

        // commande à lancer pour la touche pressée (null = aucune)
        public static string Find(Keys kd, RadioDef d)
        {
            string v = ((int)kd).ToString(), rp = d != null ? "sc." + d.Key + "." : "\u0001";
            foreach (KeyValuePair<string, string> kv in Cfg.WithPrefix("sc."))
            {
                if (kv.Value != v) continue;
                if (kv.Key.StartsWith(rp, StringComparison.Ordinal)) return kv.Key.Substring(rp.Length);
                string id = kv.Key.Substring(3); if (!IsRig(id) && id.IndexOf('.') < 0) return id;
            }
            return null;
        }
    }

    // case qui se remplit toute seule : on appuie sur la combinaison voulue (Retour arrière ou Suppr = vider)
    public class KeyBox : TextBox
    {
        public Func<Keys, string> Accept;   // renvoie null si la combinaison est acceptée, sinon le motif du refus
        public Action<Keys> Changed; public Action<string> Refused; public Keys Value; public bool RightCtrl;      // RightCtrl : la touche Ctrl de droite est acceptée seule (touche à tenir des ordres parlés)
        public KeyBox() { ReadOnly = true; ShortcutsEnabled = false; TextAlign = HorizontalAlignment.Center; Cursor = Cursors.Hand; }
        public void Show(Keys k) { Value = k; Text = Shortcuts.Name(k); }
        protected override bool IsInputKey(Keys keyData) { return true; }
        protected override bool ProcessCmdKey(ref Message m, Keys keyData) { if (RightCtrl && keyData == (Keys.Control | Keys.ControlKey) && (m.LParam.ToInt64() & 0x1000000L) != 0) keyData = Keys.RControlKey; Capture(keyData); return true; }
        protected override void OnKeyPress(KeyPressEventArgs e) { e.Handled = true; }
        void Capture(Keys kd)
        {
            Keys c = kd & Keys.KeyCode; if (c == Keys.ControlKey || c == Keys.ShiftKey || c == Keys.Menu || c == Keys.LWin || c == Keys.RWin) return;   // la modification seule ne suffit pas
            if (kd == Keys.Back || kd == Keys.Delete) { Show(Keys.None); if (Changed != null) Changed(Keys.None); return; }
            string no = Accept != null ? Accept(kd) : null; if (no != null) { if (Refused != null) Refused(no); return; }
            Show(kd); if (Changed != null) Changed(kd);
        }
    }
}
