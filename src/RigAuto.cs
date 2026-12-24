using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading;

namespace HamRadioLink
{
    // Paramètres auto USB/LSB (Paramètres > Paramètres auto USB/LSB) : réglages que HamRadioLink applique UNE FOIS quand le poste passe en USB ou en LSB,
    // change de bande, ou quand on reclique sur USB / LSB (même si le mode est déjà celui-là). Aucune surveillance permanente : la vérification est
    // faite à l'instant de l'événement (un seul envoi groupé, relu et renvoyé si le poste ne l'a pas pris, comme la touche FT8/FT4).
    public static class AutoSsb
    {
        // ordre d'affichage des fonctions (identifiants de réglage) ; « bpf » = bande passante d'émission (TX BPF)
        public static readonly string[] Ids = { "comp", "dnr", "cont", "dnf", "bpf" };
        static readonly string[] BpfCanon = { "400-2600", "300-2700", "200-2800", "100-2900", "50-3000" };
        static readonly Regex BpfRx = new Regex(@"^\s*(\d+)\s*-\s*(\d+)\s*$");
        public static string Key(RadioDef d, string id) { return "autossb." + d.Key + "." + id; }
        public static bool On(RadioDef d, string id) { return d != null && Cfg.GetBool(Key(d, id), false); }
        static Ctl Tg(RadioDef d, string id) { Ctl c = d.Find(id); return c != null && c.K == Kind.Toggle && !c.Removed && !string.IsNullOrEmpty(c.Set) ? c : null; }
        // le poste possède-t-il cette fonction ? (seuls les réglages possédés sont proposés)
        public static bool Has(RadioDef d, string id)
        {
            if (d == null) return false;
            switch (id)
            {
                case "comp": return Tg(d, "proc") != null || Tg(d, "comp") != null || Tg(d, "meq") != null;
                case "dnr": case "cont": case "dnf": return Tg(d, id) != null;
                case "bpf": return BpfItems(d).Count > 0;
            }
            return false;
        }
        public static bool Any(RadioDef d) { if (d == null) return false; foreach (string id in Ids) if (On(d, id) && Has(d, id)) return true; return false; }
        // choix de bande passante d'émission du poste parmi 400-2600, 300-2700, 200-2800, 100-2900, 50-3000 (le FTdx10 donne 50-3050 pour la plus large)
        public static List<Item> BpfItems(RadioDef d)
        {
            List<Item> l = new List<Item>(); Ctl bp = d != null ? d.Find("txbpf") : null; if (bp == null || bp.K != Kind.Choice || bp.Removed || string.IsNullOrEmpty(bp.Set)) return l;
            foreach (string cn in BpfCanon)
                foreach (Item it in bp.ItemList)
                {
                    Match m = BpfRx.Match(it.Label ?? ""); if (!m.Success) continue; string lab = m.Groups[1].Value + "-" + m.Groups[2].Value;
                    if (lab == cn || (cn == "50-3000" && lab == "50-3050")) { l.Add(it); break; }
                }
            return l;
        }
        // à appliquer : liste (touche, valeur) dans l'ordre d'envoi ; rig sert à lire le TX BPF déjà en place (réglage de menu, inutile de le réécrire)
        public static List<KeyValuePair<Ctl, string>> Plan(Rig rig)
        {
            List<KeyValuePair<Ctl, string>> q = new List<KeyValuePair<Ctl, string>>(); RadioDef d = rig.Def; if (d == null) return q;
            if (On(d, "comp"))
            {
                Ctl pr = Tg(d, "proc"), cm = Tg(d, "comp"), eq = Tg(d, "meq");
                if (d.Fk == "ft2000" && pr != null && eq != null) q.Add(new KeyValuePair<Ctl, string>(pr, "1"));            // FT-2000 : PR1 = PROC + MIC EQ ensemble (relevé sur le vrai poste)
                else
                {
                    Ctl main = pr ?? cm; if (main != null) q.Add(new KeyValuePair<Ctl, string>(main, main.OnSend));
                    if (eq != null && !d.Fk.StartsWith("ftdx5000")) q.Add(new KeyValuePair<Ctl, string>(eq, eq.OnSend));   // FTdx5000 : PROC et MIC EQ partagent la commande PR, un seul à la fois
                    else if (eq != null && main == null) q.Add(new KeyValuePair<Ctl, string>(eq, eq.OnSend));
                }
            }
            foreach (string id in new[] { "dnr", "cont", "dnf" }) { Ctl x = Tg(d, id); if (x != null && On(d, id)) q.Add(new KeyValuePair<Ctl, string>(x, x.OnSend)); }
            if (On(d, "bpf"))
            {
                Ctl bp = d.Find("txbpf"); string code = Cfg.Get(Key(d, "bpfv"), ""); bool known = false; foreach (Item it in BpfItems(d)) if (it.Code == code) known = true;
                if (bp != null && known && rig.Get("txbpf") != code) q.Add(new KeyValuePair<Ctl, string>(bp, code));
            }
            return q;
        }
    }

    public partial class Rig
    {
        string autoMode, autoBand; int autoBusy;
        public static int AutoDelay = 700;   // attente (ms) après l'événement : le poste applique d'abord ses propres réglages du mode / de la bande
        public int AutoRuns;                 // nombre d'applications faites (essais)

        // libellé du mode (USB, LSB, CW...) d'une valeur de la touche de mode principal
        string ModeLabelOf(Ctl md, string v)
        {
            if (md == null || v == null) return null;
            foreach (Item it in md.AllItems) if (it.Match(v)) return it.Label;
            return null;
        }
        static bool IsSsb(string lab) { return lab == "USB" || lab == "LSB"; }
        // appelée par Set : un ordre de mode vient d'être donné (même si c'est déjà le mode en cours)
        bool AutoNoteMode(Ctl md, string v)
        {
            string lab = ModeLabelOf(md, v); if (lab == null) return false;
            autoMode = lab; if (autoBand == null) autoBand = CurBand(); return IsSsb(lab) && AutoSsb.Any(Def);
        }
        // appelée par Handle quand une valeur lue a changé : compare une fois le mode et la bande à ceux de la dernière lecture (aucun minuteur)
        void AutoWatch()
        {
            if (Def == null || Ic != null || Loading) return;
            string ml = ModeLabelOf(Def.Find("md0"), Get("md0")); if (ml == null) return;
            string band = CurBand();
            string om = autoMode, ob = autoBand; autoMode = ml; if (band != null) autoBand = band;
            if (om == null) return;   // première lecture : simple point de départ
            if (IsSsb(ml) && (om != ml || (band != null && ob != null && ob != band))) AutoSoon();
        }
        // bande de la fréquence du VFO actif (null si inconnue)
        string CurBand() { long hz; string fr = Get(VsNow() == "1" && Def.Find("fb") != null ? "fb" : "fa"); return fr != null && long.TryParse(fr, out hz) ? Radios.BandCode(hz) : null; }
        void AutoReset() { autoMode = null; autoBand = null; }
        // lance une application unique, un peu plus tard ; les événements rapprochés (mode puis bande) n'en font qu'une
        void AutoSoon()
        {
            if (Def == null || Ic != null || !Connected || Loading || !AutoSsb.Any(Def)) return;
            if (Interlocked.Exchange(ref autoBusy, 1) == 1) return;
            ThreadPool.QueueUserWorkItem(delegate { try { Thread.Sleep(AutoDelay); AutoRun(); } catch { } finally { autoBusy = 0; } });
        }
        void AutoRun()
        {
            if (Def == null || Link == null || !Connected || Loading) return;
            string ml = ModeLabelOf(Def.Find("md0"), Get("md0")); if (!IsSsb(ml)) return;   // le mode a encore changé entre-temps : plus en USB / LSB
            if (Ft8Active()) return;                                                       // FT8/FT4 enclenché : ses propres réglages priment
            List<KeyValuePair<Ctl, string>> q = AutoSsb.Plan(this); if (q.Count == 0) return;
            List<string> names = new List<string>(); foreach (KeyValuePair<Ctl, string> p in q) names.Add(p.Key.Label);
            AutoRuns++; CatLog.Event(Def.Key, "Paramètres auto " + ml + " : " + string.Join(", ", names.ToArray())); Seq(q);
        }
    }
}
