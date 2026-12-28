using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Essai de la voix (HRL_ONLY=voix, ou une partie : voixt, voixf, voixp, voixm = VoiceWordsTest ; ordres parlés, VoiceCmdTest : voixo, voixc, voixe, voixw1, voixw2, voixd) : textes, tous les postes, annonces sur le poste virtuel, touches, file d'attente, fabrication du son. Aucun son audible : lecteur factice, puis lecture à volume nul.
    public static class VoiceTest
    {
        static readonly List<string> heard = new List<string>();
        static string All() { lock (heard) return string.Join(" | ", heard.ToArray()); }
        static void Clear() { lock (heard) heard.Clear(); }
        static bool Heard(string s) { lock (heard) return heard.Exists(delegate(string x) { return x == s; }); }
        // langues de la voix : dans chacune, tout ce qui est dit doit avoir sa traduction
        static readonly string dump = Environment.GetEnvironmentVariable("HRL_PHRASES");      // fichier où noter tout ce que les essais font dire
        public static void Dump(string text) { if (dump != null) lock (dump) File.AppendAllText(dump, text + "\r\n"); }
        public static void Cover(string text) { Dump(text); foreach (string c in VoiceLang.Codes) { int n = VoiceLang.Unknown.Count; VoiceLang.To(c, text); if (VoiceLang.Unknown.Count > n && lost.Count < 60) lost.Add(c + " : " + text); } } static readonly List<string> lost = new List<string>();
        public static void Covered(Action<bool, string> check, string what) { check(VoiceLang.Unknown.Count == 0, "langues, " + what + " : mots sans traduction : " + string.Join(", ", new List<string>(VoiceLang.Unknown).ToArray()) + "  dans  " + string.Join(" ; ", lost.ToArray())); VoiceLang.Unknown.Clear(); lost.Clear(); }

        public static void Run(Action<bool, string> check, Action<string> info, string part)
        {
            Cfg.Set("voix.langue", "fr"); if (part == "voixk") { VoiceLangTest.Lacks(info); return; } bool every = part == "voix"; if (every || part == "voixl") VoiceLangTest.Run(check, info); if (every || part == "voixt") { Texts(check); Radios254(check, info); } if (every || part == "voixf") { Queue(check); Sound(check, info); } if (every || part == "voixm") VoiceWordsTest.Run(check, info); if (every || part == "voixn") VoiceReadersTest.Run(check, info); if (every || part == "voixp") Live(check, info); if (every || part == "voixo" || part == "voixc" || part == "voixe" || part == "voixa" || part == "voixd" || part.StartsWith("voixw")) VoiceCmdTest.Run(check, info, part);      // voixt : textes ; voixf : file et son ; voixn : NVDA et JAWS ; voixp : poste virtuel
            Voice.Sink = null; Voice.OnAir = false; Cfg.SetBool("voix.on", false);
        }

        static void Texts(Action<bool, string> check)
        {
            string[,] f = { { "14230500", "14 mégahertz 230 virgule 5" }, { "7090000", "7 mégahertz zéro 90" }, { "14005000", "14 mégahertz zéro zéro 5" }, { "14000000", "14 mégahertz zéro zéro zéro" }, { "3500000", "3 mégahertz 500" }, { "14074250", "14 mégahertz zéro 74 virgule 25" },
                { "14230050", "14 mégahertz 230 virgule zéro 5" }, { "14230005", "14 mégahertz 230 virgule zéro zéro 5" }, { "137500", "137 virgule 5 kilohertz" }, { "472000", "472 kilohertz" }, { "145500000", "145 mégahertz 500" }, { "0", "fréquence inconnue" } };
            for (int i = 0; i < f.GetLength(0); i++) check(VoiceText.Freq(long.Parse(f[i, 0])) == f[i, 1], "voix, fréquence " + f[i, 0] + " : « " + VoiceText.Freq(long.Parse(f[i, 0])) + " » au lieu de « " + f[i, 1] + " »");
            check(VoiceText.Band(14200000) == "20 mètres" && VoiceText.Band(433000000) == "70 centimètres" && VoiceText.Band(12000000) == "", "voix, bandes : " + VoiceText.Band(14200000) + " / " + VoiceText.Band(433000000) + " / " + VoiceText.Band(12000000));
            string[,] s = { { "USB", "U S B" }, { "CW-R", "C W R" }, { "FM-N", "F M étroite" }, { "RTTY", "R T T Y" }, { "AMP 2", "préampli 2" }, { "AMP2", "préampli 2" }, { "ANT1", "antenne 1" }, { "12 dB", "12 décibels" }, { "-5", "moins 5" }, { "300-2700", "300 à 2700" }, { "2.4k", "2 virgule 4 kilohertz" },
                { "2400 Hz", "2400 hertz" }, { "OFF", "arrêt" }, { "SLOW", "lent" }, { "50 %", "50 pour cent" }, { "+10", "plus 10" }, { "C4FM", "C 4 F M" }, { "DATA1", "data 1" }, { "100 W", "100 watts" }, { "2.0 kHz", "2 kilohertz" }, { "067.0 Hz", "67 hertz" }, { "DCS 023", "D C S zéro 23" }, { "ARRÊT", "arrêt" }, { "SOUS-RX", "sous R X" }, { "DUP-", "duplex moins" }, { "CWN", "C W étroite" }, { "AGC", "A G C" }, { "BANDE", "bande" } };
            for (int i = 0; i < s.GetLength(0); i++) check(VoiceText.Speak(s[i, 0]) == s[i, 1], "voix, libellé " + s[i, 0] + " : « " + VoiceText.Speak(s[i, 0]) + " » au lieu de « " + s[i, 1] + " »");
            check(VoiceText.Swr(1.5) == "1 virgule 5" && VoiceText.Swr(2) == "2" && VoiceText.Swr(12) == "supérieur à 10", "voix, ROS : " + VoiceText.Swr(1.5) + " / " + VoiceText.Swr(2) + " / " + VoiceText.Swr(12));
            string[,] w = { { "ic7300", "01", "33", "2900 hertz" }, { "ic7300", "01", "9", "500 hertz" }, { "ic7300", "01", "40", "3600 hertz" }, { "ic7300", "02", "29", "6000 hertz" }, { "ic7300", "05", "20", "" }, { "k4", "2", "240", "2400 hertz" }, { "ft2000", "2", "16", "2400 hertz" } };
            for (int i = 0; i < w.GetLength(0); i++) { RadioDef d = Radios.ByKey(w[i, 0]); d.LoadUser(); Rig r = new Rig(); r.Def = d; Ctl c = d.Find("fwid") ?? d.Find("bw") ?? d.Find("width"); r.V["fa"] = "14200000"; r.V["md0"] = w[i, 1]; r.V[c.Id] = w[i, 2]; string t = VoiceText.Value(r, c) ?? ""; check(t == w[i, 3], "voix, largeur du filtre " + w[i, 0] + " mode " + w[i, 1] + " n° " + w[i, 2] + " : « " + t + " » au lieu de « " + w[i, 3] + " »"); }
            string[,] m = { { "ALERTE ROS déclenchée : ROS 3.2 détecté (seuil 3.0), puissance réduite de 100 à 10", "Alerte R O S déclenchée : R O S 3 virgule 2 détecté, puissance réduite de 100 à 10" },
                { "Puissance max dépassée : 120 W (max 100 W)", "Puissance max dépassée : 120 watts" }, { "Perte de liaison : plus de réponse du poste depuis 6 s (câble, port COM ou poste éteint ?)", "Perte de liaison : plus de réponse du poste depuis 6 secondes" } };
            for (int i = 0; i < m.GetLength(0); i++) check(VoiceText.Message(m[i, 0]) == m[i, 1], "voix, message : « " + VoiceText.Message(m[i, 0]) + " » au lieu de « " + m[i, 1] + " »");
        }

        // tous les postes : un nom, un nom par réglage suivi, une valeur par choix, et rien que la voix ne sache pas dire (symboles, texte vide)
        static void Radios254(Action<bool, string> check, Action<string> info)
        {
            Regex clean = new Regex(@"^[a-zA-Zà-ÿ0-9 ']+$"); SortedDictionary<string, string> dump = new SortedDictionary<string, string>(StringComparer.Ordinal); int n = 0; List<string> bad = new List<string>();
            foreach (RadioDef d in Radios.All())
            {
                n++; string nm = VoiceText.RadioName(d); if (!clean.IsMatch(nm)) bad.Add(d.Key + " : « " + nm + " »"); dump["poste  " + CmdServer.ModelName(d)] = nm;
                foreach (Ctl c in d.C)
                {
                    if (!VoiceWatch.Followed(c) && c.Id != "md0" && c.Id != "band") continue; string k = VoiceText.Name(d, c); if (k.Length > 0 && !clean.IsMatch(k)) bad.Add(d.Key + "." + c.Id + " : « " + k + " »"); string lb = (c.Label ?? "").Replace("\n", " ").Replace("\r", ""); dump["réglage  " + c.Id + "  " + lb + "  " + c.K] = k;
                    if (c.K == Kind.Choice) foreach (Item it in c.AllItems) { string t = VoiceText.Join(k, VoiceText.Choice(c, it)); if (!string.IsNullOrEmpty(it.Label) && !clean.IsMatch(t.Replace(",", ""))) bad.Add(d.Key + "." + c.Id + "." + it.Label + " : « " + t + " »"); dump["valeur  " + c.Id + "  " + lb + "  " + it.Label] = t; }
                }
            }
            check(bad.Count == 0, "voix, textes imprononçables : " + bad.Count + " (" + string.Join(" ; ", bad.GetRange(0, Math.Min(12, bad.Count)).ToArray()) + ")"); info("  (info) voix : " + n + " postes, " + dump.Count + " textes différents");
            foreach (string t in new HashSet<string>(dump.Values)) Cover(t); Covered(check, "254 postes");
            string file = Environment.GetEnvironmentVariable("HRL_VOIXDUMP"); if (file != null) { StringBuilder o = new StringBuilder(); foreach (KeyValuePair<string, string> kv in dump) o.Append(kv.Key + "  =>  " + kv.Value + "\r\n"); File.WriteAllText(file, o.ToString(), Encoding.UTF8); foreach (string c in VoiceLang.Codes) { o.Length = 0; foreach (string t in new SortedSet<string>(dump.Values, StringComparer.Ordinal)) if (t.Length > 0) o.Append(t + "  =>  " + VoiceLang.To(c, t) + "\r\n"); File.WriteAllText(file + "." + c, o.ToString(), Encoding.UTF8); } }
        }

        // ------------------------------------------------------------ poste virtuel : mêmes appels que dans le programme (dix par seconde)
        static Rig rig;
        static void Pump(int ms) { int t0 = Environment.TickCount; while (unchecked(Environment.TickCount - t0) < ms) { VoiceWatch.TestAir(); VoiceWatch.Tick(rig, Environment.TickCount); Thread.Sleep(50); } }
        static bool Until(Func<bool> f, int ms) { int t0 = Environment.TickCount; while (unchecked(Environment.TickCount - t0) < ms) { if (f()) return true; Pump(100); } return f(); }
        static string Code(string ctl, string label) { foreach (Item it in rig.Def.Find(ctl).AllItems) if (it.Label == label) return it.Code; return null; }

        static void Live(Action<bool, string> check, Action<string> info)
        {
            string err; bool gate = Rig.NoGate; Rig.NoGate = false; RadioDef d = Radios.ByKey("ft2000"); d.LoadUser(); rig = new Rig(); VoiceWatch.TestReset(delegate { return rig; }, delegate { return new List<Rig> { rig }; }); Voice.Sink = delegate(string t, int p) { lock (heard) heard.Add(t); Cover(t); };
            // voix coupée : rien, et ses touches ne sont pas prises
            Cfg.SetBool("voix.on", false); Clear(); check(!VoiceWatch.Key(Keys.F5, false) && All() == "", "voix coupée : F5 n'est pas prise");
            check(VoiceWatch.Key(VoiceWatch.ToggleKey, false) && Voice.On && All().StartsWith("Voix activée. majuscule F 5, liste des touches.") && All().EndsWith("Aucun poste connecté."), "voix, Ctrl+Maj+V : mise en marche annoncée (" + All() + ")");
            check(Shortcuts.Get(null, "v-freq") == Keys.F5 && Shortcuts.Get(null, "v-stop") == Keys.F12 && Shortcuts.Get(null, "v-repete") == (Keys.Shift | Keys.F11), "voix : touches proposées posées à la première mise en marche");
            Clear(); check(VoiceWatch.Key(Keys.F5, false) && All() == "Aucun poste connecté.", "voix, F5 sans poste : " + All());
            // connexion
            Clear(); int t0 = Environment.TickCount; check(rig.Connect(d, new VirtualLink(d), out err), "voix : connexion virtuelle"); Until(delegate { return All() != ""; }, 5000); int t1 = Environment.TickCount; check(All() == "F T 2000 connecté.", "voix, connexion : " + All());
            Until(delegate { return !rig.Loading; }, 16000); int t2 = Environment.TickCount; Pump(2600); info("  (info) voix : « connecté » après " + unchecked(t1 - t0) + " ms, poste lu après " + unchecked(t2 - t0) + " ms"); check(Regex.IsMatch(All(), "^F T 2000 connecté\\. \\| \\d+ mégahertz [^|]+, [A-Z ]+\\.$"), "voix, connexion : le nom, puis la fréquence et le mode, rien d'autre (" + All() + ")");
            Ctl fa = d.Find("fa"), fb = d.Find("fb"), md = d.Find("md0"), pw = d.Find("pwr"), nb = d.Find("nb"), vox = d.Find("vox"), ptt = d.Find("ptt");
            // le cadran tourne : une seule phrase, à l'arrêt
            rig.Set(fa, "14200000"); Until(delegate { return rig.GetL("fa") == 14200000; }, 4000); Pump(1500); Clear();
            for (int i = 1; i <= 12; i++) { rig.Set(fa, (14200000 + i * 500).ToString()); Pump(150); } string during = All(); Pump(1200); check(during == "" && All() == "14 mégahertz 206", "voix, cadran : rien pendant le mouvement (" + during + "), puis « " + All() + " » au lieu de « 14 mégahertz 206 »");
            // changement de bande, puis de mode
            Pump(2600); Clear(); rig.Set(fa, "7090000"); Pump(1800); check(All() == "40 mètres, 7 mégahertz zéro 90", "voix, changement de bande : " + All());
            Pump(2600); Clear(); string lsb = Code("md0", "LSB"), usb = Code("md0", "USB"); rig.Set(md, usb); Pump(1500); Clear(); rig.Set(md, lsb); Pump(1500); check(All() == "L S B", "voix, mode : " + All());
            // un bouton tourné : la valeur finale ; une bascule
            Pump(2600); Clear(); foreach (string v in new string[] { "100", "115", "128" }) { rig.Set(pw, v); Pump(150); } Pump(1500); check(All() == "puissance 50 watts", "voix, puissance : " + All());
            Clear(); rig.Set(nb, rig.IsOn(nb) ? nb.OffSend : nb.OnSend); Pump(1500); check(Regex.IsMatch(All(), "^anti parasites (marche|arrêt|large)$"), "voix, bascule : " + All());
            // beaucoup de réglages d'un coup (rappel automatique) : silence
            Clear(); foreach (string id in new string[] { "nb", "dnr", "dnf", "cont" }) { Ctl c = d.Find(id); rig.Set(c, rig.IsOn(c) ? c.OffSend : c.OnSend); } Pump(1800); check(All() == "", "voix, quatre réglages d'un coup : rien (" + All() + ")");
            // case décochée
            Cfg.SetBool("voix.dire.freq", false); Clear(); rig.Set(fa, "7095000"); Pump(1500); check(All() == "", "voix, case « Fréquence » décochée : " + All()); Cfg.SetBool("voix.dire.freq", true);
            // VFO B
            Ctl vs = d.Find("vs"); if (vs != null && fb != null) { rig.Set(fb, "14100000"); Pump(1500); Clear(); rig.Set(vs, "1"); Pump(1500); check(All() == "V F O B, 14 mégahertz 100", "voix, VFO B : " + All()); rig.Set(vs, "0"); Pump(3000); }
            // émission : silence au haut-parleur, parole au casque ; lecture du ROS après coup
            Clear(); rig.Set(ptt, ptt.OnSend); Until(delegate { return rig.Tx; }, 3000); Pump(300); check(rig.Tx && Voice.OnAir && Voice.Muted, "voix : l'émission la rend muette"); VoiceWatch.Read("v-freq"); Pump(900); check(All() == "", "voix, haut-parleur en émission : rien (" + All() + ")");
            Voice.Say("Attention. Émission coupée automatiquement après 3 minutes.", Voice.Alert, null); check(Heard("Attention. Émission coupée automatiquement après 3 minutes."), "voix : une alerte est retenue même en émission"); rig.Set(ptt, ptt.OffSend); Until(delegate { return !rig.Tx; }, 3000); Clear(); Pump(1200); check(All() == "réception", "voix, fin d'émission : " + All());
            Clear(); VoiceWatch.Read("v-ros"); check(Regex.IsMatch(All(), "^R O S .+ à la dernière émission\\.$"), "voix, ROS après l'émission : " + All());
            Pump(2600); Clear(); check(VoiceWatch.Key(Keys.Shift | Keys.F7, false) && Voice.Headset && All().StartsWith("Écoute au casque"), "voix, Maj+F7 : " + All()); Clear(); rig.Set(ptt, ptt.OnSend); Pump(900); check(All() == "émission", "voix, casque en émission : " + All()); VoiceWatch.Read("v-freq"); check(Heard("V F O A, 7 mégahertz zéro 95."), "voix, casque : lecture en émission (" + All() + ")");
            rig.Set(ptt, ptt.OffSend); Pump(1300); VoiceWatch.Key(Keys.Shift | Keys.F7, false); check(!Voice.Headset, "voix, Maj+F7 : retour au haut-parleur");
            // VOX : muette tant qu'il écoute le micro
            Pump(2600); rig.Set(vox, vox.OnSend); Until(delegate { return rig.IsOn(vox); }, 3000); Pump(200); check(Voice.Muted, "voix : VOX au micro = muette (source " + (rig.VoxSrc ?? rig.Get("voxsrc") ?? "?") + ")"); rig.Set(vox, vox.OffSend); Until(delegate { return !rig.IsOn(vox); }, 3000); Pump(2600); check(!Voice.Muted, "voix : VOX coupé = elle parle de nouveau");
            // toutes les touches
            StringBuilder o = new StringBuilder(); for (int i = 0; i < VoiceWatch.Reads.GetLength(0); i++) { string id = VoiceWatch.Reads[i, 0]; if (id == "v-stop" || id == "v-casque") continue; Clear(); VoiceWatch.Read(id); string t = All(); o.Append("\r\n      " + id + " : " + t); check(t.Length > 0 && t.IndexOf("Valeur illisible") < 0 && t.IndexOf("ne donne pas") < 0, "voix, touche " + id + " : " + t); } info("  (info) voix, réponses aux touches :" + o);
            Clear(); VoiceWatch.Read("v-freq"); check(All() == "V F O A, 7 mégahertz zéro 95.", "voix, F5 : " + All()); Clear(); VoiceWatch.Read("v-pwr"); check(All() == "Puissance 50 watts.", "voix, F7 : " + All()); Clear(); VoiceWatch.Read("v-repete"); check(All() == "Puissance 50 watts.", "voix, répéter : " + All());
            // alertes : le poste affiché n'est pas nommé, un autre l'est, pas de doublon avec le suivi de la liaison
            Clear(); AlertProbe(d.Name, "Puissance max dépassée : 120 W (max 100 W)"); check(All() == "Attention. Puissance max dépassée : 120 watts.", "voix, alerte : " + All()); Clear(); AlertProbe(d.Name, "Perte de liaison : plus de réponse du poste depuis 6 s"); check(All() == "", "voix, perte de liaison : dite une seule fois (" + All() + ")");
            Clear(); VoiceWatch.Tell("Émission coupée automatiquement après 3 min"); check(All() == "Attention. Émission coupée automatiquement après 3 minutes.", "voix, délai d'émission : " + All()); Clear(); for (int i = 0; i < 3; i++) VoiceWatch.Warn("Attention : le poste répond ID0570 (FTdx10) mais « Yaesu FT-2000 » est choisi. Choisissez le bon poste."); check(All() == "Attention : le poste répond ID0570 mais « Yaesu FT-2000 » est choisi. Choisissez le bon poste.", "voix, mauvais poste : dit une fois (" + All() + ")");
            // touche déjà prise par l'opérateur : jamais remplacée
            Shortcuts.Set(null, "v-freq", Keys.None); Shortcuts.Set(null, "log", Keys.F5); check(VoiceWatch.ProposeKeys() == 0 && Shortcuts.Get(null, "v-freq") == Keys.None && Shortcuts.Get(null, "log") == Keys.F5, "voix : une touche déjà attribuée n'est jamais prise"); Shortcuts.Set(null, "log", Keys.None); check(VoiceWatch.ProposeKeys() == 1 && Shortcuts.Get(null, "v-freq") == Keys.F5, "voix : touche libre de nouveau proposée");
            check(Shortcuts.UsedBy(d, VoiceWatch.ToggleKey, "log") != null, "voix : Ctrl+Maj+V refusée aux autres commandes");
            // déconnexion voulue, puis voix coupée
            Pump(500); Clear(); rig.Disconnect(); Pump(400); check(All() == "F T 2000 déconnecté.", "voix, déconnexion : " + All()); Clear(); VoiceWatch.Key(VoiceWatch.ToggleKey, false); check(!Voice.On && All() == "Voix coupée.", "voix, Ctrl+Maj+V : arrêt annoncé (" + All() + ")"); Clear(); Voice.Say("rien", Voice.Info, null); check(All() == "", "voix coupée : plus aucune annonce");
            Voice.Sink = null; Rig.NoGate = gate; Covered(check, "annonces du poste virtuel");
        }
        static void AlertProbe(string radio, string text) { VoiceWatch.TestAlarm(radio, text); }

        // ------------------------------------------------------------ file d'attente, avec un lecteur factice : une phrase « dure » 300 ms
        static void Queue(Action<bool, string> check)
        {
            Voice.PlayFn real = Voice.PlayWith; List<string> ends = new List<string>(); string playing = null; Cfg.SetBool("voix.on", true); Cfg.SetBool("voix.casque", false); Voice.OnAir = false;
            Voice.PlayWith = delegate(string dev, short[] pcm, int rate, float gain, Func<bool> stop) { string t = Voice.Last, e = t; Volatile.Write(ref playing, t); for (int i = 0; i < 30; i++) { if (stop()) { e = t + " (coupée)"; break; } Thread.Sleep(10); } lock (ends) ends.Add(e); Volatile.Write(ref playing, null); return null; };
            // attentes sur ce qui se passe et non sur une durée : le résultat ne dépend pas de la charge du PC
            Func<Func<bool>, bool> until = delegate(Func<bool> ok) { int t0 = Environment.TickCount; while (!ok()) { if (unchecked(Environment.TickCount - t0) > 15000) return false; Thread.Sleep(5); } return true; }; Action<string> starts = delegate(string t) { until(delegate { return Volatile.Read(ref playing) == t; }); };
            Func<string> done = delegate { until(delegate { return !Voice.Busy; }); lock (ends) { string r = string.Join(" | ", ends.ToArray()); ends.Clear(); r += (Voice.Error != null ? " [" + Voice.Error + "]" : "") + (Voice.Dropped != null ? " [" + Voice.Dropped + "]" : ""); Voice.Dropped = null; return r; } }; string s;
            try
            {
                Voice.Say("un", Voice.Info, null); Voice.Say("deux", Voice.Info, null); s = done(); check(s == "un | deux", "voix, file : deux annonces dans l'ordre (" + s + ")");
                Voice.Say("un", Voice.Info, null); starts("un"); Voice.Say("100", Voice.Info, "freq"); Voice.Say("101", Voice.Info, "freq"); Voice.Say("102", Voice.Info, "freq"); s = done(); check(s == "un | 102", "voix, file : seule la dernière fréquence (" + s + ")");
                Voice.Say("longue", Voice.Info, null); Voice.Say("autre", Voice.Info, null); starts("longue"); Voice.Say("réponse", Voice.Ask, null); s = done(); check(s == "longue (coupée) | réponse", "voix, file : une réponse coupe et remplace les annonces (" + s + ")");
                Voice.Say("alerte", Voice.Alert, null); starts("alerte"); Voice.Say("réponse", Voice.Ask, null); s = done(); check(s == "alerte | réponse", "voix, file : une alerte n'est pas coupée (" + s + ")");
                Voice.OnAir = true; Voice.Say("info", Voice.Info, null); Voice.Say("alerte 1", Voice.Alert, "a"); Voice.Say("alerte 2", Voice.Alert, "a"); Thread.Sleep(500); lock (ends) check(ends.Count == 0, "voix, file : rien ne sort pendant l'émission"); Voice.OnAir = false; s = done(); check(s == "alerte 2", "voix, file : la dernière alerte est dite après l'émission (" + s + ")");
                Voice.Say("alerte", Voice.Alert, null); starts("alerte"); Voice.OnAir = true; until(delegate { lock (ends) return ends.Count > 0; }); Thread.Sleep(150); lock (ends) check(ends.Count == 1, "voix, file : l'alerte coupée attend la fin de l'émission"); Voice.OnAir = false; s = done(); check(s == "alerte (coupée) | alerte", "voix, file : une alerte coupée par l'émission est redite en entier (" + s + ")");
                Voice.Say("longue", Voice.Info, null); Voice.Say("autre", Voice.Info, null); starts("longue"); Voice.Stop(); s = done(); check(s == "longue (coupée)", "voix, file : silence immédiat à la demande (" + s + ")");
                // arrivée sur la fenêtre : « HamRadioLink » coupe une annonce, attend la fin d'une réponse ou d'une alerte, et « Répéter » redira toujours la phrase d'avant (le lecteur factice note Voice.Last, d'où le même nom deux fois)
                Voice.Say("longue", Voice.Info, null); Voice.Say("autre", Voice.Info, null); starts("longue"); VoiceWatch.Arrived(); s = done(); check(s == "longue (coupée) | longue", "voix, file : l'arrivée sur la fenêtre remplace les annonces (" + s + ")");
                foreach (int p in new int[] { Voice.Ask, Voice.Alert }) { VoiceWatch.Told(null); Voice.Say("phrase", p, null); starts("phrase"); VoiceWatch.Arrived(); s = done(); check(s == "phrase | phrase" && Voice.Last == "phrase", "voix, file : l'arrivée sur la fenêtre attend la fin d'une réponse ou d'une alerte (" + s + ")"); }
                VoiceWatch.Arrived(); s = done(); check(s == "", "voix, file : l'arrivée sur la fenêtre dite deux fois en deux secondes (" + s + ")");
            }
            finally { Voice.PlayWith = real; }
        }

        // ------------------------------------------------------------ fabrication du son, et lecture à volume nul sur la sortie par défaut
        static void Sound(Action<bool, string> check, Action<string> info)
        {
            List<Voice.Installed> vs = new List<Voice.Installed>(); long tv = 0; string fault = null; short[] pcm = null; int rate = 0; StringBuilder o = new StringBuilder();
            Thread th = new Thread((ThreadStart)delegate
            {
                try
                {
                    System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew(); vs = Voice.Voices(); tv = sw.ElapsedMilliseconds;
                    foreach (Voice.Installed v in vs) { sw.Restart(); short[] p = Voice.Make("14 mégahertz 230, U S B, puissance 50 watts.", v.Id, 1, out rate); long ms = sw.ElapsedMilliseconds; int top = 0; foreach (short x in p) top = Math.Max(top, Math.Abs((int)x)); double sec = p.Length / (double)rate; o.Append("\r\n      " + v.Name + " : " + ms + " ms, " + sec.ToString("0.0") + " s, crête " + top); if (sec < 1.5 || sec > 12 || top < 2000) fault = v.Name + " : " + sec.ToString("0.0") + " s, crête " + top; pcm = p; }
                }
                catch (Exception ex) { fault = ex.Message; }
            }); th.SetApartmentState(ApartmentState.STA); th.Start(); check(th.Join(30000), "voix : fabrication terminée");
            info("  (info) voix françaises de ce PC : " + vs.Count + ", liste en " + tv + " ms" + o); if (vs.Count == 0) { info("  (info) voix : aucune voix française ici, essai du son sauté"); return; } check(fault == null, "voix, fabrication : " + fault);
            string dev = null; try { dev = AudioEndpoints.DefaultOutputId(); } catch { } if (string.IsNullOrEmpty(dev) || pcm == null) { info("  (info) voix : pas de sortie son ici, lecture sautée"); return; }
            string e = null, times = ""; int len = (int)(pcm.Length * 1000L / rate), gaps = 0; bool right = true; for (int i = 0; i < 3 && e == null; i++) { e = Voice.TestPlay("", pcm, rate, 0f); int p = Voice.PlayedMs - Voice.OpenMs; if (p < len - 100 || p > len + 700) right = false; gaps += Voice.Gaps; times += (i > 0 ? " ; " : "") + "ouverte " + Voice.OpenMs + ", finie " + Voice.PlayedMs + ", refermée " + Voice.CloseMs + " ms, trous " + Voice.Gaps; }
            info("  (info) voix, lecture à volume nul de " + len + " ms : " + times); check(e == null, "voix, lecture à volume nul : " + e); check(right && gaps == 0, "voix, phrase continue : " + times + " pour " + len + " ms de son");
            // coupure : la sortie s'arrête tout de suite, la réserve n'est pas jouée jusqu'au bout
            System.Diagnostics.Stopwatch cw = new System.Diagnostics.Stopwatch(); int calls = 0; e = Voice.TestPlay("", pcm, rate, 0f, delegate { if (++calls < 40) return false; if (!cw.IsRunning) cw.Start(); return true; }); check(e == null && cw.ElapsedMilliseconds < 400, "voix, coupure : sortie arrêtée " + cw.ElapsedMilliseconds + " ms après la demande (" + e + ")"); info("  (info) voix, coupure : sortie refermée " + cw.ElapsedMilliseconds + " ms après la demande");
            Cfg.Set("micro.carte", dev); e = Voice.TestPlay("", pcm, rate, 0f); check(e != null && e.Contains("carte son d'émission"), "voix : sortie par défaut = carte d'émission, refus (" + e + ")"); e = Voice.TestPlay(dev, pcm, rate, 0f); check(e != null && e.Contains("carte son d'émission"), "voix : carte d'émission choisie, refus (" + e + ")"); Cfg.Remove("micro.carte");
        }
    }
}
