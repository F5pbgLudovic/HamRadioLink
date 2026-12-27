using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;

namespace HamRadioLink
{
    // Essai de la voix enregistrée mot à mot (HRL_ONLY=voixm) : découpage des phrases, choix des enregistrements, assemblage, vitesse, mot manquant. Les « enregistrements » sont des sons fabriqués, dans le dossier isolé de l'essai.
    // HRL_MOTS=<dossier d'une vraie voix> : dit en plus quelle part des phrases de tous les postes elle couvre, et les mots qui manquent le plus ; HRL_POSTES=ft2000,ftdx10 : liste les phrases non couvertes de ces postes.
    public static class VoiceWordsTest
    {
        static void Wave(string dir, string word, double hz, int ms, int rate = 48000, int channels = 1)
        {
            int n = rate * ms / 1000 * channels; byte[] b = new byte[44 + n * 2]; Encoding.ASCII.GetBytes("RIFF").CopyTo(b, 0); BitConverter.GetBytes(36 + n * 2).CopyTo(b, 4); Encoding.ASCII.GetBytes("WAVEfmt ").CopyTo(b, 8); BitConverter.GetBytes(16).CopyTo(b, 16); BitConverter.GetBytes((short)1).CopyTo(b, 20); BitConverter.GetBytes((short)channels).CopyTo(b, 22);
            BitConverter.GetBytes(rate).CopyTo(b, 24); BitConverter.GetBytes(rate * 2 * channels).CopyTo(b, 28); BitConverter.GetBytes((short)(2 * channels)).CopyTo(b, 32); BitConverter.GetBytes((short)16).CopyTo(b, 34); Encoding.ASCII.GetBytes("data").CopyTo(b, 36); BitConverter.GetBytes(n * 2).CopyTo(b, 40);
            for (int i = 0; i < n; i++) { double g = Math.Min(1, Math.Min(i, n - i) / 480.0); BitConverter.GetBytes((short)(8000 * g * Math.Sin(2 * Math.PI * hz * i / rate))).CopyTo(b, 44 + i * 2); } File.WriteAllBytes(Path.Combine(dir, VoiceWords.Key(word) + ".wav"), b);
        }
        static string Plan(string text, string bank) { List<string> l = VoiceWords.Plan(text, bank); if (l == null) return "manque " + VoiceWords.Missing; string[] a = l.ToArray(); for (int i = 0; i < a.Length; i++) if (a[i] == null) a[i] = ","; else if (a[i].Length == 0) a[i] = "."; return string.Join(" ", a); }

        public static void Run(Action<bool, string> check, Action<string> info)
        {
            string dir = Path.Combine(Cfg.Dir, "voix", "Essai"); Directory.CreateDirectory(dir); List<string> words = new List<string>("U,S,B,A,G,C,W,virgule,mégahertz,kilohertz,hertz,mètres,watts,puissance,largeur du filtre,filtre,boîte d'accord,anti-parasites,arrêt,marche,moins,supérieur à dix,à la dernière émission,cent,mille,deux mille,trois mille,heures,rapide,voix activée".Split(','));
            for (int i = 2; i < 10; i++) words.AddRange(VoiceWords.Number(i * 100)); for (int i = 0; i < 100; i++) words.AddRange(VoiceWords.Number(i)); int hz = 200; foreach (string w in words) Wave(dir, w, hz, 300); Wave(dir, "six-", hz, 200); Wave(dir, "dix-", hz, 200);
            string[,] p = { { "14 mégahertz 230 virgule 5", "quatorze megahertz deux_cent trente virgule cinq" }, { "7 mégahertz zéro 90", "sept megahertz zero quatre_vingt_dix" }, { "14 mégahertz zéro zéro 5", "quatorze megahertz zero zero cinq" }, { "137 virgule 5 kilohertz", "cent trente_sept virgule cinq kilohertz" },
                { "10 mètres", "dix_ metres" }, { "6 mégahertz 10", "six_ megahertz dix" }, { "10 hertz", "dix hertz" }, { "6 heures", "six heures" }, { "1 heure 12", "un heures douze" }, { "1 watt", "un watts" }, { "filtres", "filtre" }, { "6 virgule 5", "six virgule cinq" }, { "10489 mégahertz 750", "dix_ mille quatre_cent quatre_vingt_neuf megahertz sept_cent cinquante" }, { "1000 watts", "mille watts" }, { "4500 hertz", "quatre mille cinq_cent hertz" },
                { "largeur du filtre 2400 hertz", "largeur_du_filtre deux_mille quatre_cent hertz" }, { "filtre 2", "filtre deux" }, { "boîte d'accord marche", "boite_d_accord marche" }, { "anti parasites arrêt", "anti_parasites arret" }, { "U S B, puissance 50 watts.", "u s b , puissance cinquante watts" }, { "A G C rapide", "a g c rapide" },
                { "supérieur à 10, à la dernière émission", "superieur_a_dix , a_la_derniere_emission" }, { "60 12", "soixante douze" }, { "72", "soixante_douze" }, { "71 81 91 80", "soixante_et_onze quatre_vingt_un quatre_vingt_onze quatre_vingts" }, { "moins 21", "moins vingt_et_un" }, { "Voix activée. 14", "voix_activee . quatorze" }, { "fréquence inconnue", "manque frequence" }, { "l'antenne", "manque l_antenne" }, { "", "" } };
            for (int i = 0; i < p.GetLength(0); i++) { string r = Plan(p[i, 0], "Essai"); check(r == p[i, 1], "voix enregistrée, « " + p[i, 0] + " » : " + r + " au lieu de " + p[i, 1]); }
            string bad = null; for (int n = 0; n < 20000 && bad == null; n++) if (VoiceWords.Plan(n.ToString(), "Essai") == null) bad = n + " (" + VoiceWords.Missing + ")"; check(bad == null, "voix enregistrée : tous les nombres jusqu'à 19 999 ; manque " + bad);

            List<Voice.Installed> l = VoiceWords.List(); check(l.Count == 1 && l[0].Id == "mots:Essai" && l[0].Name == "Essai", "voix enregistrée : proposée dans la liste (" + l.Count + ")"); check(Voice.Voices().Exists(delegate(Voice.Installed v) { return v.Id == "mots:Essai"; }), "voix enregistrée : dans la liste de Paramètres > Voix");
            check(VoiceWords.Real("mots:Essai") == "mots:Essai" && VoiceWords.Real("mots:Ancien nom") == "mots:Essai" && VoiceWords.Real("Hortense") == "Hortense" && VoiceWords.Real("") == "", "voix enregistrée : dossier renommé, la voix choisie suit");
            string few = Path.Combine(Cfg.Dir, "voix", "Incomplète"); Directory.CreateDirectory(few); Wave(few, "un", 200, 100); check(VoiceWords.List().Count == 1, "voix enregistrée : un dossier presque vide n'est pas proposé"); Directory.Delete(few, true);

            int rate; short[] s = VoiceWords.Make("14 mégahertz 230", "mots:Essai", 0, out rate); check(s != null && rate == 48000 && Math.Abs(s.Length / 48000.0 - (4 * 0.3 + 0.035 + 0.055 + 0.02)) < 0.002, "voix enregistrée : durée de la phrase, " + (s == null ? "rien (" + VoiceWords.Missing + ")" : (s.Length / 48000.0).ToString("0.000") + " s à " + rate + " Hz"));
            int jump = 0; if (s != null) for (int i = 1; i < s.Length; i++) jump = Math.Max(jump, Math.Abs(s[i] - s[i - 1])); check(jump < 400, "voix enregistrée : aucun claquement entre les mots (saut de " + jump + ")");
            foreach (int sp in new int[] { -8, -3, 1, 4, 8 })
            {   // vitesse : la durée change, pas la hauteur
                short[] q = VoiceWords.Make("mégahertz", "mots:Essai", sp, out rate); double f = Math.Pow(1.08, sp), want = 0.3 / f; int c = 0, a = q.Length / 4, z = q.Length * 3 / 4, first = -1, last = 0; for (int i = a; i < z; i++) if (q[i - 1] < 0 && q[i] >= 0) { if (first < 0) first = i; else c++; last = i; } double got = c * 48000.0 / Math.Max(1, last - first); int step = 0; for (int i = 1; i < q.Length; i++) step = Math.Max(step, Math.Abs(q[i] - q[i - 1]));
                check(Math.Abs(q.Length / 48000.0 - want) < 0.004 && Math.Abs(got - hz) < 3 && step < 500, "voix enregistrée, vitesse " + sp + " : " + (q.Length / 48.0).ToString("0") + " ms (attendu " + (want * 1000).ToString("0") + "), hauteur " + got.ToString("0.0") + " Hz (attendu " + hz + "), saut " + step);
            }
            System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew(); VoiceWords.Make("14 mégahertz 230 virgule 5, U S B, puissance 50 watts, largeur du filtre 2400 hertz", "mots:Essai", 1, out rate); long ms = sw.ElapsedMilliseconds; info("  (info) voix enregistrée : phrase de 15 mots prête en " + ms + " ms"); check(ms < 400, "voix enregistrée : phrase prête en " + ms + " ms");

            // un mot manque, ou un fichier est illisible : phrase entière par une voix de Windows
            short[] w1 = null, w2 = null; int r1 = 0, r2 = 0; string m1 = null, m2 = null, err = null; bool windows = Voice.Voices().Count > 1; Wave(dir, "rapide", 200, 200, 48000, 2); Directory.SetLastWriteTimeUtc(dir, DateTime.UtcNow.AddSeconds(5));
            Thread th = new Thread((ThreadStart)delegate { try { w1 = Voice.Make("fréquence inconnue", "mots:Essai", 1, out r1); m1 = VoiceWords.Missing; w2 = Voice.Make("A G C rapide", "mots:Essai", 1, out r2); m2 = VoiceWords.Missing; } catch (Exception ex) { err = ex.Message; } }); th.SetApartmentState(ApartmentState.STA); th.Start(); check(th.Join(30000), "voix enregistrée : repli terminé");
            if (windows) { check(w1 != null && r1 == 22050 && m1 == "frequence", "voix enregistrée, mot absent : voix de Windows (" + r1 + " Hz, " + m1 + ", " + err + ")"); check(w2 != null && r2 == 22050 && m2 != null && m2.StartsWith("son illisible"), "voix enregistrée, fichier illisible : voix de Windows (" + r2 + " Hz, " + m2 + ", " + err + ")"); } else info("  (info) voix enregistrée : pas de voix de Windows ici, repli non essayé");
            Directory.Delete(Path.Combine(Cfg.Dir, "voix"), true); check(VoiceWords.List().Count == 0 && VoiceWords.Make("14", "mots:Essai", 0, out rate) == null, "voix enregistrée : dossier retiré, plus de voix");
            string real = Environment.GetEnvironmentVariable("HRL_MOTS"); if (real != null) Cover(real, info);
        }

        // part des phrases couverte par une vraie voix : fréquences, bandes, puis tous les réglages de tous les postes
        static void Cover(string from, Action<string> info)
        {
            string dir = Path.Combine(Cfg.Dir, "voix", "Vraie"); Directory.CreateDirectory(dir); foreach (string f in Directory.GetFiles(from, "*.wav")) File.Copy(f, Path.Combine(dir, Path.GetFileName(f)), true); Dictionary<string, int> miss = new Dictionary<string, int>(); int all = 0, ok = 0, fall = 0, fok = 0; Random rn = new Random(1);
            Action<string, bool> one = delegate(string t, bool freq) { if (string.IsNullOrEmpty(t)) return; bool y = VoiceWords.Plan(t, "Vraie") != null; if (freq) { fall++; if (y) fok++; } else { all++; if (y) ok++; } if (!y) { int c; miss.TryGetValue(VoiceWords.Missing, out c); miss[VoiceWords.Missing] = c + 1; } };
            foreach (RadioBand b in Bands()) for (int i = 0; i < 400; i++) { long f = b.Lo + (long)(rn.NextDouble() * (b.Hi - b.Lo)); f -= f % (i % 3 == 0 ? 1000 : i % 3 == 1 ? 100 : 10); one(VoiceText.Freq(f), true); one(VoiceText.FreqShort(f), true); one(VoiceText.Band(f), true); }
            Action<RadioDef, Action<string>> each = delegate(RadioDef d, Action<string> say) { foreach (Ctl c in d.C) { if (!VoiceWatch.Followed(c) && c.Id != "md0" && c.Id != "band") continue; string k = VoiceText.Name(d, c); if (c.K == Kind.Choice) foreach (Item it in c.AllItems) say(VoiceText.Join(c.Id == "md0" ? "" : k, VoiceText.Choice(c, it))); else if (c.K == Kind.Toggle) { say(k + " marche"); say(k + " arrêt"); } else if (c.K == Kind.Knob || c.K == Kind.Slide) say(k + " 50"); } };
            foreach (RadioDef d in Radios.All()) each(d, delegate(string t) { one(t, false); });
            List<KeyValuePair<string, int>> l = new List<KeyValuePair<string, int>>(miss); l.Sort(delegate(KeyValuePair<string, int> x, KeyValuePair<string, int> y) { return y.Value.CompareTo(x.Value); }); string top = ""; for (int i = 0; i < Math.Min(40, l.Count); i++) top += (i > 0 ? ", " : "") + l[i].Key + " " + l[i].Value;
            foreach (string key in (Environment.GetEnvironmentVariable("HRL_POSTES") ?? "").Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries)) { List<string> no = new List<string>(); int n = 0; each(Radios.ByKey(key), delegate(string t) { n++; if (t.Length > 0 && VoiceWords.Plan(t, "Vraie") == null && !no.Contains(t + " [" + VoiceWords.Missing + "]")) no.Add(t + " [" + VoiceWords.Missing + "]"); }); info("  (info) " + key + " : " + (n - no.Count) + " / " + n + " ; non couvertes : " + string.Join(" ; ", no.ToArray())); }
            info("  (info) vraie voix : fréquences et bandes " + fok + " / " + fall + " ; réglages de tous les postes " + ok + " / " + all + " ; mots manquants : " + l.Count + " : " + top); Directory.Delete(Path.Combine(Cfg.Dir, "voix"), true);
        }
        struct RadioBand { public long Lo, Hi; }
        static List<RadioBand> Bands() { List<RadioBand> r = new List<RadioBand>(); long[] a = { 135700, 137800, 472000, 479000, 1810000, 2000000, 3500000, 3800000, 5351500, 5366500, 7000000, 7200000, 10100000, 10150000, 14000000, 14350000, 18068000, 18168000, 21000000, 21450000, 24890000, 24990000, 28000000, 29700000, 50000000, 52000000, 144000000, 146000000, 430000000, 440000000 }; for (int i = 0; i < a.Length; i += 2) r.Add(new RadioBand { Lo = a[i], Hi = a[i + 1] }); return r; }
    }
}
