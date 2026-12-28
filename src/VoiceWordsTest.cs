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
        // mot fabriqué : un souffle faible, une voyelle (son pur), un autre souffle ; niveaux 0 = rien
        static void Hissing(string dir, string word, int before, int after)
        {
            const int part = 4800; short[] s = new short[part * 4]; Random r = new Random(5); for (int i = 0; i < s.Length; i++) { double g = Math.Min(1, Math.Min(i, s.Length - i) / 240.0), v = i < part ? before * (r.NextDouble() * 2 - 1) : i < part * 3 ? 8000 * Math.Sin(2 * Math.PI * 200 * i / 48000) : after * (r.NextDouble() * 2 - 1); s[i] = (short)(g * v); }
            Wave(dir, word, 200, 400); string f = Path.Combine(dir, VoiceWords.Key(word) + ".wav"); byte[] b = File.ReadAllBytes(f); Buffer.BlockCopy(s, 0, b, 44, s.Length * 2); File.WriteAllBytes(f, b);
        }
        static double Level(short[] s, int from, int to) { double t = 0; for (int i = from; i < to; i++) t += (double)s[i] * s[i]; return 10 * Math.Log10(t / (to - from) + 1e-9); }
        static string Plan(string text, string bank) { List<string> l = VoiceWords.Plan(text, bank); if (l == null) return "manque " + VoiceWords.Missing; string[] a = l.ToArray(); for (int i = 0; i < a.Length; i++) if (a[i] == null) a[i] = ","; else if (a[i].Length == 0) a[i] = "."; return string.Join(" ", a); }

        public static void Run(Action<bool, string> check, Action<string> info)
        {
            string dir = Path.Combine(Cfg.Dir, "voix", "Essai"); Directory.CreateDirectory(dir); List<string> words = new List<string>("U,S,B,A,G,C,W,virgule,mégahertz,kilohertz,hertz,mètres,watts,puissance,largeur du filtre,filtre,boîte d'accord,anti-parasites,arrêt,marche,moins,supérieur à dix,à la dernière émission,cent,mille,deux mille,trois mille,heures,rapide,voix activée".Split(','));
            for (int i = 2; i < 10; i++) words.AddRange(VoiceWords.Number(i * 100)); for (int i = 0; i < 100; i++) words.AddRange(VoiceWords.Number(i)); int hz = 200; foreach (string w in words) Wave(dir, w, hz, 300); Wave(dir, "six-", hz, 200); Wave(dir, "dix-", hz, 200); Wave(dir, "soixante-dix-", hz, 200);
            string[,] p = { { "14 mégahertz 230 virgule 5", "quatorze megahertz deux_cent trente virgule cinq" }, { "7 mégahertz zéro 90", "sept megahertz zero quatre_vingt_dix" }, { "14 mégahertz zéro zéro 5", "quatorze megahertz zero zero cinq" }, { "137 virgule 5 kilohertz", "cent trente_sept virgule cinq kilohertz" },
                { "10 mètres", "dix metres" }, { "6 mégahertz 10", "six megahertz dix" }, { "70 mètres", "soixante_dix_ metres" }, { "70 virgule 5", "soixante_dix virgule cinq" }, { "10 mille", "dix_ mille" }, { "10 hertz", "dix hertz" }, { "6 heures", "six heures" }, { "1 heure 12", "un heures douze" }, { "1 watt", "un watts" }, { "filtres", "filtre" }, { "6 virgule 5", "six virgule cinq" }, { "10489 mégahertz 750", "dix_ mille quatre_cent quatre_vingt_neuf megahertz sept_cent cinquante" }, { "1000 watts", "mille watts" }, { "4500 hertz", "quatre mille cinq_cent hertz" },
                { "largeur du filtre 2400 hertz", "largeur_du_filtre deux_mille quatre_cent hertz" }, { "filtre 2", "filtre deux" }, { "boîte d'accord marche", "boite_d_accord marche" }, { "anti parasites arrêt", "anti_parasites arret" }, { "U S B, puissance 50 watts.", "u s b , puissance cinquante watts" }, { "A G C rapide", "a g c rapide" },
                { "supérieur à 10, à la dernière émission", "superieur_a_dix , a_la_derniere_emission" }, { "60 12", "soixante douze" }, { "72", "soixante_douze" }, { "71 81 91 80", "soixante_et_onze quatre_vingt_un quatre_vingt_onze quatre_vingts" }, { "moins 21", "moins vingt_et_un" }, { "Voix activée. 14", "voix_activee . quatorze" }, { "fréquence inconnue", "manque frequence" }, { "l'antenne", "manque l_antenne" }, { "", "" } };
            for (int i = 0; i < p.GetLength(0); i++) { string r = Plan(p[i, 0], "Essai"); check(r == p[i, 1], "voix enregistrée, « " + p[i, 0] + " » : " + r + " au lieu de " + p[i, 1]); }
            string bad = null; for (int n = 0; n < 20000 && bad == null; n++) if (VoiceWords.Plan(n.ToString(), "Essai") == null) bad = n + " (" + VoiceWords.Missing + ")"; check(bad == null, "voix enregistrée : tous les nombres jusqu'à 19 999 ; manque " + bad);

            int own = VoiceFile.Names.Count; List<Voice.Installed> l = VoiceWords.List(); check(l.Count == own + 1 && l[own].Id == "mots:Essai" && l[own].Name == "Essai", "voix enregistrée : proposée dans la liste (" + l.Count + ")"); check(Voice.Voices().Exists(delegate(Voice.Installed v) { return v.Id == "mots:Essai"; }), "voix enregistrée : dans la liste de Paramètres > Voix");
            check(VoiceWords.Real("mots:Essai") == "mots:Essai" && VoiceWords.Real("mots:Ancien nom") == "mots:Essai" && VoiceWords.Real("Hortense") == "Hortense" && VoiceWords.Real("") == "", "voix enregistrée : dossier renommé, la voix choisie suit");
            string few = Path.Combine(Cfg.Dir, "voix", "Incomplète"); Directory.CreateDirectory(few); Wave(few, "un", 200, 100); check(VoiceWords.List().Count == own + 1, "voix enregistrée : un dossier presque vide n'est pas proposé"); Directory.Delete(few, true);

            int rate; short[] s = VoiceWords.Make("14 mégahertz 230", "mots:Essai", 0, out rate); double link = 0.05 / 0.97 + 0.25 / 1.42; check(s != null && rate == 48000 && Math.Abs(s.Length / 48000.0 - (3 * link + 0.3 + 0.06 + 0.012 + 0.034)) < 0.006, "voix enregistrée : durée de la phrase, " + (s == null ? "rien (" + VoiceWords.Missing + ")" : (s.Length / 48000.0).ToString("0.000") + " s à " + rate + " Hz"));
            int jump = 0; if (s != null) for (int i = 1; i < s.Length; i++) jump = Math.Max(jump, Math.Abs(s[i] - s[i - 1])); check(jump < 400, "voix enregistrée : aucun claquement entre les mots (saut de " + jump + ")");
            // petit espace entre un nombre et son unité, sauf après « un », « cinq », « sept », « huit »
            foreach (string t in new string[] { "3", "10", "20", "36", "1", "5", "7", "18", "21" }) { bool close = t == "1" || t == "5" || t == "7" || t == "18" || t == "21"; int r0; double d = VoiceWords.Make(t + " watts", "mots:Essai", 0, out r0).Length / 48000.0 - (link + 0.3); check(Math.Abs(d - (close ? -0.022 : 0.06)) < 0.004, "voix enregistrée, « " + t + " watts » : " + (d * 1000).ToString("0") + " ms entre les deux mots, attendu " + (close ? "-22" : "60")); }
            {   // consonnes faibles relevées, voyelle intacte, fin du mot intacte ; deux souffles de suite séparés
                Hissing(dir, "signal", 260, 260); Hissing(dir, "split", 1200, 1200); Hissing(dir, "contour", 0, 1200); Directory.SetLastWriteTimeUtc(dir, DateTime.UtcNow.AddSeconds(2)); int r0; short[] q = VoiceWords.Make("signal", "mots:Essai", 0, out r0), raw = new short[q.Length]; byte[] b = File.ReadAllBytes(Path.Combine(dir, "signal.wav")); Buffer.BlockCopy(b, 44, raw, 0, raw.Length * 2);
                double up = Level(q, 960, 3840) - Level(raw, 960, 3840), mid = Level(q, 6000, 13000) - Level(raw, 6000, 13000), end = Level(q, 15400, 18200) - Level(raw, 15400, 18200); check(up > 5 && up < 8.5 && Math.Abs(mid) < 0.01 && Math.Abs(end) < 0.01, "voix enregistrée, consonne faible : relevée de " + up.ToString("0.0") + " dB, voyelle " + mid.ToString("0.00") + ", fin " + end.ToString("0.00"));
                int near = VoiceWords.Make("contour split", "mots:Essai", 0, out r0).Length, far = VoiceWords.Make("contour signal", "mots:Essai", 0, out r0).Length; Hissing(dir, "moyen", 0, 0); Directory.SetLastWriteTimeUtc(dir, DateTime.UtcNow.AddSeconds(3)); int plain = VoiceWords.Make("contour moyen", "mots:Essai", 0, out r0).Length; check(near - far == 0 && near > plain, "voix enregistrée, deux souffles de suite : séparés (" + near + ", " + far + ", " + plain + ")");
            }
            foreach (int sp in new int[] { -8, -3, 1, 4, 8 })
            {   // vitesse : la durée change, pas la hauteur
                short[] q = VoiceWords.Make("mégahertz", "mots:Essai", sp, out rate); double f = Math.Pow(1.08, sp), want = 0.3 / f; int c = 0, a = q.Length / 4, z = q.Length * 3 / 4, first = -1, last = 0; for (int i = a; i < z; i++) if (q[i - 1] < 0 && q[i] >= 0) { if (first < 0) first = i; else c++; last = i; } double got = c * 48000.0 / Math.Max(1, last - first); int step = 0; for (int i = 1; i < q.Length; i++) step = Math.Max(step, Math.Abs(q[i] - q[i - 1]));
                check(Math.Abs(q.Length / 48000.0 - want) < 0.004 && Math.Abs(got - hz) < 3 && step < 500, "voix enregistrée, vitesse " + sp + " : " + (q.Length / 48.0).ToString("0") + " ms (attendu " + (want * 1000).ToString("0") + "), hauteur " + got.ToString("0.0") + " Hz (attendu " + hz + "), saut " + step);
            }
            System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew(); VoiceWords.Make("14 mégahertz 230 virgule 5, U S B, puissance 50 watts, largeur du filtre 2400 hertz", "mots:Essai", 1, out rate); long ms = sw.ElapsedMilliseconds; info("  (info) voix enregistrée : phrase de 15 mots prête en " + ms + " ms"); check(ms < 400, "voix enregistrée : phrase prête en " + ms + " ms");

            // un mot manque, ou un fichier est illisible : phrase entière par une voix de Windows
            short[] w1 = null, w2 = null; int r1 = 0, r2 = 0; string m1 = null, m2 = null, err = null; bool windows = Voice.Voices().Exists(delegate(Voice.Installed v) { return !VoiceWords.Is(v.Id); }); Wave(dir, "rapide", 200, 200, 48000, 2); Directory.SetLastWriteTimeUtc(dir, DateTime.UtcNow.AddSeconds(5));
            Thread th = new Thread((ThreadStart)delegate { try { w1 = Voice.Make("fréquence inconnue", "mots:Essai", 1, out r1); m1 = VoiceWords.Missing; w2 = Voice.Make("A G C rapide", "mots:Essai", 1, out r2); m2 = VoiceWords.Missing; } catch (Exception ex) { err = ex.Message; } }); th.SetApartmentState(ApartmentState.STA); th.Start(); check(th.Join(30000), "voix enregistrée : repli terminé");
            if (windows) { check(w1 != null && r1 == 22050 && m1 == "frequence", "voix enregistrée, mot absent : voix de Windows (" + r1 + " Hz, " + m1 + ", " + err + ")"); check(w2 != null && r2 == 22050 && m2 != null && m2.StartsWith("son illisible"), "voix enregistrée, fichier illisible : voix de Windows (" + r2 + " Hz, " + m2 + ", " + err + ")"); } else info("  (info) voix enregistrée : pas de voix de Windows ici, repli non essayé");
            Directory.Delete(Path.Combine(Cfg.Dir, "voix"), true); check(VoiceWords.List().Count == own && VoiceWords.Make("14", "mots:Essai", 0, out rate) == null, "voix enregistrée : dossier retiré, plus de voix"); Supplied(check, info);
            string real = Environment.GetEnvironmentVariable("HRL_MOTS"); if (real != null) Cover(real, info);
        }

        // la voix fournie dans l'exe (VoiceFile) : chaque mot se lit, les phrases courantes sont complètes, un dossier du même nom la complète, elle remplace la voix absente de Windows
        static void Supplied(Action<bool, string> check, Action<string> info)
        {
            if (VoiceFile.Names.Count == 0) { info("  (info) voix fournie : aucune dans cet exe (doc\\voix vide à la compilation)"); return; } string name = VoiceFile.Names[0], id = VoiceWords.Prefix + name; VoiceFile f = VoiceFile.Own(name); int rate; string bad = ""; double sec = 0; System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
            foreach (string k in f.Keys)
            {
                short[] s = f.Sound(k); int top = 0; foreach (short x in s) top = Math.Max(top, Math.Abs((int)x)); sec += s.Length / 48000.0; if (s.Length < 4800 || s.Length > 48000 * 4 || top < 3000 || Math.Abs((int)s[0]) > 400 || Math.Abs((int)s[s.Length - 1]) > 400 || VoiceWords.Key(k) != k) bad += k + " (" + s.Length / 48 + " ms, crête " + top + ") ";
            }
            check(f.Keys.Count > 700 && bad.Length == 0, "voix fournie " + name + " : " + f.Keys.Count + " mots, " + sec.ToString("0") + " s ; défauts : " + bad); info("  (info) voix fournie " + name + " : " + f.Keys.Count + " mots, " + sec.ToString("0") + " s de son, lus en " + sw.ElapsedMilliseconds + " ms");
            bad = null; for (int n = 0; n < 20000 && bad == null; n++) if (VoiceWords.Plan(n.ToString(), name) == null) bad = n + " (" + VoiceWords.Missing + ")"; check(bad == null, "voix fournie : tous les nombres jusqu'à 19 999 ; manque " + bad);
            foreach (string t in new string[] { "14 mégahertz 230 virgule 5, U S B", "10 mégahertz 136", "puissance 50 watts", "largeur du filtre 2400 hertz", "HamRadioLink.", "Liaison impossible : aucune réponse du poste depuis la connexion", "niveau du compresseur, 45 pour cent", "appuyez encore sur plus pour émettre", "volume principal, 30", "Voix activée." }) { short[] s = VoiceWords.Make(t, id, 1, out rate); check(s != null && s.Length > 14400 && rate == 48000, "voix fournie, « " + t + " » : manque " + VoiceWords.Missing); }
            // dossier du même nom : ses mots passent devant ou s'ajoutent, la voix n'est proposée qu'une fois
            int before = VoiceWords.List().Count; string dir = Path.Combine(Cfg.Dir, "voix", name); Directory.CreateDirectory(dir); Wave(dir, "zébu", 200, 300); Wave(dir, "watts", 200, 700); short[] z = VoiceWords.Make("zébu", id, 0, out rate), w = VoiceWords.Make("watts", id, 0, out rate), a = VoiceWords.Make("A", id, 0, out rate);
            check(z != null && w != null && a != null && Math.Abs(w.Length / 48.0 - 700) < 5 && VoiceWords.List().Count == before, "voix fournie : complétée par un dossier du même nom (" + (w == null ? "rien" : (w.Length / 48).ToString()) + " ms, " + VoiceWords.List().Count + " voix)"); Directory.Delete(Path.Combine(Cfg.Dir, "voix"), true); w = VoiceWords.Make("watts", id, 0, out rate); check(w != null && Math.Abs(w.Length / 48.0 - 700) > 50 && VoiceWords.Make("zébu", id, 0, out rate) == null, "voix fournie : dossier retiré, ses mots d'origine reviennent");
            // voix à utiliser : celle qui est réglée ; un Windows sans voix française : la voix fournie, en français seulement
            string lang = Cfg.Get("voix.langue", ""), kept = Cfg.Get("voix.id", ""); Cfg.Set("voix.langue", "fr"); bool windows = Voice.Voices().Exists(delegate(Voice.Installed v) { return !VoiceWords.Is(v.Id); }); Cfg.Set("voix.id", ""); string r0 = Voice.VoiceId; Cfg.Set("voix.id", "mots:Ancien nom"); string r1 = Voice.VoiceId; Cfg.Set("voix.id", "");
            Voice.NoWindows = true; string r2 = Voice.VoiceId; Cfg.Set("voix.id", "HKEY_LOCAL_MACHINE\\voix retirée"); string r3 = Voice.VoiceId; int left = Voice.Voices().Count; Cfg.Set("voix.id", ""); Cfg.Set("voix.langue", "en"); string r4 = Voice.VoiceId; Voice.NoWindows = false; Cfg.Set("voix.langue", lang); Cfg.Set("voix.id", kept);
            check(r0 == (windows ? "" : id) && r1 == id && r2 == id && r3 == id && r4 == "" && left == VoiceFile.Names.Count, "voix fournie : choisie quand il le faut (« " + r0 + " », « " + r1 + " », « " + r2 + " », « " + r3 + " », « " + r4 + " », " + left + ")");
            // le format lui-même : un son fabriqué fait l'aller et retour
            short[] m = new short[24001]; Random rn = new Random(3); for (int i = 0; i < m.Length; i++) { double g = Math.Min(1, Math.Min(i, m.Length - i) / 960.0), v = 0; for (int h = 1; h < 20; h++) v += Math.Sin(2 * Math.PI * 120 * h * i / 48000.0) * 3500 / h; m[i] = (short)(g * (v + rn.Next(-150, 151))); } int by; short[] q = VoiceFile.Test(m, out by); double es = 0, en = 1; for (int i = 0; i < m.Length; i++) { es += (double)m[i] * m[i]; en += ((double)m[i] - q[i]) * (m[i] - q[i]); } double db = 10 * Math.Log10(es / en);
            check(q.Length == m.Length && db > 20 && by < m.Length * 2 / 5, "voix fournie, format compact : bruit " + db.ToString("0") + " dB sous le son, " + by + " octets pour " + m.Length * 2);
        }

        // part des phrases couverte par une vraie voix : fréquences, bandes, puis tous les réglages de tous les postes
        static void Cover(string from, Action<string> info)
        {
            string dir = Path.Combine(Cfg.Dir, "voix", "Vraie"); Directory.CreateDirectory(dir); foreach (string f in Directory.GetFiles(from, "*.wav")) File.Copy(f, Path.Combine(dir, Path.GetFileName(f)), true); Dictionary<string, int> miss = new Dictionary<string, int>(); int all = 0, ok = 0, fall = 0, fok = 0; Random rn = new Random(1);
            Action<string, bool> one = delegate(string t, bool freq) { if (string.IsNullOrEmpty(t)) return; bool y = VoiceWords.Plan(t, "Vraie") != null; if (freq) { fall++; if (y) fok++; } else { all++; if (y) ok++; } if (!y) { int c; miss.TryGetValue(VoiceWords.Missing, out c); miss[VoiceWords.Missing] = c + 1; } };
            foreach (RadioBand b in Bands()) for (int i = 0; i < 400; i++) { long f = b.Lo + (long)(rn.NextDouble() * (b.Hi - b.Lo)); f -= f % (i % 3 == 0 ? 1000 : i % 3 == 1 ? 100 : 10); one(VoiceText.Freq(f), true); one(VoiceText.Band(f), true); }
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
