using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Threading;

namespace HamRadioLink
{
    // Essais du son par le réseau (HRL_ONLY=iclan) : remise en ordre, réserve et cadence du waterfall en temps simulé ;
    // puis toute la chaîne, avec un faux IC-7760 sur 127.0.0.1 et de fausses cartes son. Aucun micro ni haut-parleur n'est ouvert.
    public static class LanSoundTest
    {
        const int Rate = 48000; static Action<bool, string> check; static Action<string> info;
        public static void Run(Action<bool, string> c, Action<string> i)
        {
            check = c; info = i; Bytes(); Order(); Reserve(); Lines();
            CatLog.Init(System.IO.Path.Combine(Cfg.Dir, "son")); try { Mic(); Chain(); Cable(); Kns(); } finally { RigMonitor.Fake = null; IcomLanAudio.IsTx = null; IcomLanAudio.RigInput = null; CatLog.Close(); CatLog.On = false; }
        }
        static short Tone(double hz, long n, double amp) { return (short)(amp * Math.Sin(2 * Math.PI * hz * n / Rate)); }

        // ---------------------------------------------------------------- ordre des octets
        static void Bytes()
        {
            Random r = new Random(1); Func<int, bool, byte[]> pack = delegate(int kind, bool little)
            {
                byte[] b = new byte[1364]; for (int i = 0; i < 682; i++) { int v = kind == 0 ? Tone(700, i, 8000) : kind == 1 ? r.Next(-12, 13) : kind == 2 ? r.Next(-32768, 32768) : 0; b[2 * i + (little ? 0 : 1)] = (byte)v; b[2 * i + (little ? 1 : 0)] = (byte)(v >> 8); } return b;
            };
            string[] names = { "son", "souffle très faible", "bruit à pleine échelle", "silence" };
            for (int k = 0; k < 4; k++) foreach (bool little in new bool[] { true, false })
            {
                SoundBytes s = new SoundBytes(); for (int n = 0; n < 20; n++) { byte[] b = pack(k, little); s.See(b, 0, b.Length); } bool want = k >= 2 || little;
                check(s.Little == want, "ordre des octets, " + names[k] + " envoyé octet de poids " + (little ? "faible" : "fort") + " en premier : reconnu " + (s.Little ? "faible" : "fort"));
            }
            SoundBytes one = new SoundBytes(); for (int n = 0; n < 4; n++) one.See(pack(0, false), 0, 1364); one.See(pack(0, true), 0, 1364); for (int n = 0; n < 4; n++) one.See(pack(0, false), 0, 1364); check(one.Little, "ordre des octets : quelques paquets bizarres ne suffisent pas");
        }

        // ---------------------------------------------------------------- remise en ordre
        static void Order()
        {
            List<int> got = new List<int>(); SoundOrder o = null; Action reset = delegate { got.Clear(); o = new SoundOrder(delegate(short[] s) { got.Add(s[0]); }); }; Action<int, long> put = delegate(int n, long t) { o.Put(n & 0xFFFF, new short[] { (short)(n & 0x7FFF), 1, 2, 3 }, t); };
            Func<string> list = delegate { return string.Join(" ", got.ConvertAll(delegate(int x) { return x.ToString(); }).ToArray()); };
            reset(); for (int n = 10; n < 16; n++) put(n, n * 10); check(list() == "10 11 12 13 14 15" && o.Lost == 0, "ordre : suite normale (" + list() + ")");
            reset(); foreach (int n in new int[] { 10, 12, 11, 13, 13, 11, 14 }) put(n, 100); check(list() == "10 11 12 13 14" && o.Lost == 0 && o.Found == 1, "ordre : deux paquets échangés, doublons ignorés (" + list() + ")");
            reset(); put(10, 0); put(12, 10); put(13, 20); put(14, 30); check(list() == "10", "ordre : un paquet manque, on l'attend (" + list() + ")"); put(11, 45); check(list() == "10 11 12 13 14" && o.Lost == 0 && o.Found == 1, "ordre : revenu à temps (" + list() + ")");
            reset(); put(10, 0); put(12, 10); put(13, 20); put(14, 75); check(got.Count == 5 && o.Lost == 1, "ordre : pas revenu après " + SoundOrder.Wait + " ms, sa place est comblée (" + got.Count + " paquets)"); put(11, 80); check(got.Count == 5, "ordre : arrivé trop tard, ignoré");
            reset(); foreach (int n in new int[] { 65534, 65535, 0, 1 }) put(n, 0); check(got.Count == 4 && o.Lost == 0, "ordre : retour à zéro du compteur (" + list() + ")");
            reset(); put(5000, 0); put(5001, 10); put(7, 20); put(8, 30); check(list() == "5000 5001 7 8", "ordre : le poste recommence sa numérotation (" + list() + ")");
            reset(); put(10, 0); o.Put(11, new short[0], 5); put(12, 10); check(list() == "10 12" && o.Lost == 0, "ordre : les paquets vides comptent sans rien jouer (" + list() + ")"); o.Put(900, new short[0], 12); put(13, 15); check(list() == "10 12 13", "ordre : un paquet vide au numéro étrange ne change rien (" + list() + ")");
            reset(); for (int n = 0; n < 400; n++) put(n * 2, n * 10); check(o.Odd, "ordre : des numéros qui vont de deux en deux sont reconnus"); reset(); Random r = new Random(4); for (int n = 0; n < 4000; n++) if (r.Next(10) > 0) put(n, n * 10); check(!o.Odd, "ordre : un paquet perdu sur dix n'est pas pris pour une numérotation étrange (" + o.Lost + " perdus)");
        }

        // ---------------------------------------------------------------- réseau simulé : retard (ms) selon l'heure d'envoi
        static Dictionary<string, Func<int, double>> Nets()
        {
            Random r = new Random(1); Dictionary<string, Func<int, double>> l = new Dictionary<string, Func<int, double>>();
            l["câble"] = delegate { return 2 + r.NextDouble() * 3; };
            l["arrêts de 40 et de 110 ms"] = delegate(int ms) { return ms >= 5000 && ms < 5040 ? 5042 - ms : ms >= 19000 && ms < 19110 ? 19112 - ms : 2 + r.NextDouble() * 3; };
            l["Wi-Fi, jusqu'à 80 ms de retard"] = delegate { return r.Next(100) < 8 ? 20 + r.NextDouble() * 60 : 3 + r.NextDouble() * 9; };
            l["arrêts de 400 ms"] = delegate(int ms) { return ms % 10000 >= 6000 && ms % 10000 < 6400 ? 6402 - ms % 10000 : 3; };
            return l;
        }

        // ---------------------------------------------------------------- réserve
        static void Reserve()
        {
            foreach (KeyValuePair<string, Func<int, double>> net in Nets()) foreach (int ppm in new int[] { 0, 150, -150 }) foreach (int loss in new int[] { 0, 200 })
            {
                if (loss > 0 && ppm != 0) continue; const int total = 40000; Random r = new Random(2); List<double[]> ev = new List<double[]>(); double last = 0; int seq = 0;      // heure d'arrivée, numéro, heure d'envoi, moitié
                for (int ms = 0; ms < total; ms += 20) { double at = Math.Max(last, ms + net.Value(ms)); last = at; for (int h = 0; h < 2; h++) { int s = seq++; if (loss > 0 && r.Next(loss) == 0) continue; ev.Add(new double[] { at, s, ms, h }); } }
                SoundReserve res = new SoundReserve(Rate, Rate, 150); SoundOrder o = new SoundOrder(delegate(short[] s) { foreach (short v in s) res.Put(v / 32768.0, v / 32768.0); }); Queue<float> card = new Queue<float>(); List<float> play = new List<float>(); float[] lr = new float[Rate]; double played = 0; int e = 0;
                for (double t = 0; t < total; t += (int)(t / 5) % 3 == 0 ? 15 : 5)
                {
                    while (e < ev.Count && ev[e][0] <= t) { double[] p = ev[e++]; bool a = p[3] == 0; short[] s = new short[a ? 682 : 278]; long off = (long)p[2] * 48 + (a ? 0 : 682); for (int i = 0; i < s.Length; i++) s[i] = Tone(700, off + i, 8000); o.Put((int)p[1] & 0xFFFF, s, (long)t); }
                    for (int go = (int)(t * 48 * (1 + ppm / 1e6) - played); go > 0; go--) { played++; play.Add(card.Count > 0 ? card.Dequeue() : 0); }
                    int room = 5760 - card.Count, n = room <= 0 ? 0 : res.Give(lr, room, card.Count, (long)t); for (int i = 0; i < n; i++) card.Enqueue(lr[i * 2]);
                }
                int holes, jumps; Look(play, out holes, out jumps); bool big = net.Key.StartsWith("arrêts de 400"); string what = net.Key + (ppm != 0 ? ", horloge " + ppm + " ppm" : "") + (loss > 0 ? ", 1 paquet perdu sur " + loss : "");
                check(big ? holes <= 3 && res.Goal > 340 : holes <= (loss > 0 && net.Key.StartsWith("Wi-Fi") ? 1 : 0) && res.Cuts == holes, "réserve, " + what + " : " + holes + " silences, " + res.Cuts + " coupures, avance voulue " + res.Goal + " ms"); check(jumps == 0, "réserve, " + what + " : " + jumps + " sauts brusques"); check(big || Math.Abs(res.Level - 150) < 40, "réserve, " + what + " : avance moyenne " + res.Level + " ms");
            }
            SoundReserve q = new SoundReserve(Rate, Rate, 150); float[] b = new float[Rate]; for (int i = 0; i < 48 * 190; i++) q.Put(0.5, 0.5); check(q.Give(b, 5000, 0, 0) == 0 && !q.Playing, "réserve : rien n'est joué avant d'avoir l'avance demandée"); for (int i = 0; i < 48 * 20; i++) q.Put(0.5, 0.5); check(q.Give(b, 5000, 0, 5) > 0 && q.Playing, "réserve : lecture lancée avec l'avance demandée"); q.Clear(); check(!q.Playing && q.Give(b, 5000, 0, 10) == 0, "réserve : vidée");

            // « N ms d'avance » veut dire : un arrêt du réseau de N ms ne s'entend jamais, quels que soient la phase des paquets et les réveils du fil ; un arrêt plus long s'entend, et la durée notée est celle du silence
            Random z = new Random(5); foreach (int want in new int[] { 50, 100, 150, 250 }) foreach (int more in new int[] { 0, 100 })
            {
                int cuts = 0, wrong = 0; for (int i = 0; i < 40; i++) { int mute; SoundReserve s = Stall(want, want + more, z, out mute); if (s.Cuts > 0) cuts++; if (Math.Abs(s.Silence - mute) > 20) wrong = Math.Max(wrong, Math.Abs(s.Silence - mute)); }
                check(more == 0 ? cuts == 0 : cuts == 40, "réserve de " + want + " ms, arrêt du réseau de " + (want + more) + " ms : entendu " + cuts + " fois sur 40"); check(wrong == 0, "réserve de " + want + " ms, arrêt de " + (want + more) + " ms : durée du silence notée à " + wrong + " ms près");
            }
        }
        // un arrêt du réseau d'une durée donnée ; mute : silence vraiment joué par la carte (ms)
        static SoundReserve Stall(int want, int stop, Random r, out int mute)
        {
            SoundReserve res = new SoundReserve(Rate, Rate, want); float[] lr = new float[Rate]; double card = 0, dry = 0, last = 0, prev = 0, due = -1, off = r.NextDouble() * 20, from = 900 + r.NextDouble() * 20; int ms = 0, half = 0; bool first = false;
            for (double t = 0; t < from + stop + 900; t += 10 + (r.Next(20) == 0 ? 5 + r.NextDouble() * 13 : r.NextDouble() * 3 - 1.5))
            {
                while (true)
                {
                    if (due < 0) { double sent = off + ms; due = prev = Math.Max(prev, sent >= from && sent < from + stop ? from + stop : sent + r.NextDouble() * 5); }
                    if (due > t) break; for (int i = half == 0 ? 682 : 278; i > 0; i--) res.Put(0.3, 0.3); if (half == 0) half = 1; else { half = 0; ms += 20; due = -1; }
                }
                card -= (t - last) * 48; last = t; if (card < 0) { if (first) dry -= card / 48; card = 0; } int room = 5760 - (int)card, n = room > 0 ? res.Give(lr, room, (int)card, (long)t) : 0; card += n; if (n > 0) first = true;
            }
            mute = (int)Math.Round(dry); return res;
        }
        // silences de plus d'une milliseconde et sauts brusques, une fois le son commencé
        static void Look(List<float> o, out int holes, out int jumps)
        {
            holes = jumps = 0; int a = 0; while (a < o.Count && Math.Abs(o[a]) < 0.01f) a++; int run = 0; for (int i = a + 480; i < o.Count; i++) { if (Math.Abs(o[i]) < 1e-6f) { if (++run == 48) holes++; } else run = 0; if (Math.Abs(o[i] - o[i - 1]) > 0.03) jumps++; }
        }

        // où sont les silences (ms depuis l'ouverture de la carte), pour comprendre un échec
        static string Where(List<float> o)
        {
            string s = ""; int a = 0; while (a < o.Count && Math.Abs(o[a]) < 0.01f) a++; s = "son à partir de " + a / 48 + " ms"; int run = 0; for (int i = a; i <= o.Count; i++) if (i < o.Count && Math.Abs(o[i]) < 1e-6f) run++; else { if (run >= 48) s += ", silence de " + run / 48 + " ms à " + (i - run) / 48; run = 0; } return s;
        }

        // ---------------------------------------------------------------- cadence du waterfall
        static void Lines()
        {
            foreach (KeyValuePair<string, Func<int, double>> net in Nets()) foreach (double per in new double[] { 16.7, 33.3, 66.7 }) foreach (int delay in new int[] { 0, 120 })
            {
                List<double> ev = new List<double>(); double last = 0; for (double ms = 0; ms < 40000; ms += per) { double at = Math.Max(last, ms + net.Value((int)ms)); last = at; ev.Add(at); }
                LinePacer<int> p = new LinePacer<int>(); p.Delay = delay; Random r = new Random(3); int e = 0, shown = 0, most = 0, prev = -1, v; double seen = -1, gap = 0; bool order = true;
                for (double t = 0; t < 40600; t += r.Next(4) == 0 ? 31.2 : 15.6)
                {
                    while (e < ev.Count && ev[e] <= t) { p.Put(e, (long)ev[e]); e++; } int n = 0; while (p.Take((long)t, out v)) { n++; if (v != prev + 1) order = false; prev = v; }
                    if (n > 0) { if (seen > 1000) { gap = Math.Max(gap, t - seen); most = Math.Max(most, n); } seen = t; shown += n; }
                }
                string what = "waterfall, " + net.Key + ", une ligne toutes les " + per + " ms, retard " + delay + " : "; check(order && shown == ev.Count, what + shown + " lignes sur " + ev.Count + (order ? "" : ", dans le désordre"));
                if (delay > 0 && !net.Key.StartsWith("arrêts de 400")) check(gap <= 2 * per + 47 && most <= (int)(31.2 / per) + 2, what + "plus long arrêt " + (int)gap + " ms, " + most + " lignes d'un coup au plus");
            }
        }

        // ---------------------------------------------------------------- micro : toutes les fréquences de carte son, changées en marche
        static bool Until(Func<bool> f, int ms) { Stopwatch w = Stopwatch.StartNew(); while (w.ElapsedMilliseconds < ms) { if (f()) return true; Thread.Sleep(10); } return f(); }
        static double Pitch(List<short> s, int rate) { int n = 0, a = -1, b = -1; for (int i = 1; i < s.Count; i++) if (s[i - 1] < 0 && s[i] >= 0) { if (a < 0) a = i; else n++; b = i; } return n == 0 ? 0 : (double)n * rate / (b - a); }
        static int Top(List<short> s) { int m = 0; foreach (short v in s) m = Math.Max(m, Math.Abs((int)v)); return m; }
        static void Mic()
        {
            RigMonitor.Fake = delegate(string id, bool input) { return new FakeCard(id, input); }; foreach (int to in new int[] { 48000, 16000 })
            {
                List<short> got = new List<short>(); bool tx = false; Cfg.Set("micro.id", ""); Cfg.SetInt("essai.txgain", 100); NetSound n = new NetSound("essai", "Essai", "essai", to, to / 50, delegate(short[] s) { lock (got) got.AddRange(s); }); n.Default = true; n.IsTx = delegate { return tx; };
                n.Apply(); check(!n.Talks && n.Hears && n.Describe().Contains("AUCUN CHOISI"), "micro : non choisi, c'est écrit (" + n.Describe().Replace("\n", " / ") + ")"); tx = true;
                foreach (int from in new int[] { 8000, 16000, 44100, 48000, 96000 })
                {
                    Cfg.Set("micro.id", "micro " + from); Cfg.Set("micro.nom", "Micro à " + from); n.Apply(); lock (got) got.Clear(); check(Until(delegate { lock (got) return got.Count >= to / 2; }, 4000), "micro à " + from + " Hz vers " + to + " : rien n'est envoyé");
                    List<short> part; lock (got) part = got.GetRange(to / 10, got.Count - to / 10); double hz = Pitch(part, to); int top = Top(part); check(Math.Abs(hz - 1000) < 5, "micro à " + from + " Hz vers " + to + " : 1000 Hz devenus " + hz.ToString("0.0")); check(top > 15300 && top < 16700, "micro à " + from + " Hz vers " + to + " : niveau " + top + " au lieu de 16384");
                }
                tx = false; Thread.Sleep(900); lock (got) { int z = 0; for (int i = got.Count - 1; i >= 0 && got[i] == 0; i--) z++; check(z >= to * 4 / 10 && z <= to * 6 / 10, "micro : une demi-seconde de silence ferme l'émission (" + z * 1000 / to + " ms)"); got.Clear(); } Thread.Sleep(200); lock (got) check(got.Count == 0, "micro : rien ne part hors émission"); n.Stop(); check(NetSound.Of("essai") == null, "micro : fermé");
            }
        }

        // ---------------------------------------------------------------- toute la chaîne, avec un faux IC-7760
        static void Chain()
        {
            RigMonitor.Fake = delegate(string id, bool input) { return new FakeCard(id, input); }; FakeCard.Made.Clear(); Cfg.Set("micro.id", "micro 48000"); Cfg.Set("micro.nom", "Micro d'essai"); Cfg.Set("ecoute.id", ""); Cfg.Remove("iclan.audio"); Cfg.Remove("iclan.txaudio"); Cfg.Remove("iclan.txgain"); bool tx = false; IcomLanAudio.IsTx = delegate { return tx; };
            Random r = new Random(5); FakeIcom rig = new FakeIcom(); rig.Net = delegate(int ms) { return ms >= 1500 && ms < 1540 ? 1540 - ms : ms >= 2600 && ms < 2710 ? 2710 - ms : r.NextDouble() * 5; }; rig.Lose = delegate(int q) { return q > 40 && q % 97 == 0; };
            Beat(); string err; IcomLanLink bad = new IcomLanLink("127.0.0.1", rig.Port, "essai", "faux"); check(!bad.Open(out err) && err != null && err.Contains("mot de passe"), "liaison : mauvais mot de passe refusé (" + err + ")"); bad.Close();
            IcomLanLink lan = new IcomLanLink("127.0.0.1", rig.Port, "essai", "secret"); string civ = ""; lan.Data += delegate(string s) { lock (rig) civ += s; }; IcomLanAudio a = new IcomLanAudio(lan); bool ok = lan.Open(out err); check(ok, "liaison : ouverte (" + err + ")"); if (!ok) { rig.Dispose(); return; }
            IC7760.Rig z = new IC7760.Rig(); check(z.ModInput() == "", "modulation : rien n'est dit tant que le poste n'a pas répondu"); string[] want = { "sur MIC, pas", "sur USB, pas", "sur LINE-IN, pas", "sur ACC, pas", "MIC + USB", "MIC + LINE-IN", "MIC + ACC", "MIC + USB + ACC", "MIC + LINE-IN + ACC", "(DATA OFF MOD = LAN)" };
            for (int i = 0; i < 10; i++) { z.Rx[0].V["1A 05 01 29"] = i; string w = z.ModInput(); check(w.Contains(want[i]) && w.StartsWith("ATTENTION") == (i < 9), "modulation, entrée " + i + " : " + w); } z.Rx[0].V["1A 05 01 28"] = 128; check(z.ModInput().EndsWith("niveau 50 %."), "modulation : " + z.ModInput()); z.Rx[0].V["1A 05 01 28"] = 0; check(z.ModInput().StartsWith("ATTENTION") && z.ModInput().Contains("LAN MOD Level"), "modulation, niveau nul : " + z.ModInput());
            z.Rx[0].Data = 1; check(z.ModInput() == "", "modulation : DATA1 pas encore lu"); z.Rx[0].V["1A 05 01 30"] = 6; check(z.ModInput().Contains("MIC + ACC") && z.ModInput().Contains("DATA1 MOD"), "modulation en DATA1 : " + z.ModInput()); z.Split = true; check(z.ModInput().Contains("LAN MOD Level"), "modulation en split : le mode de l'autre récepteur compte"); foreach (string k in IC7760.Rig.ModKeys) check(IC7760.Catalog.Find(k) != null && IC7760.Catalog.Find(k).Name.Length + IC7760.Catalog.Find(k).Notes.Length > 0, "modulation : commande " + k + " connue (" + (IC7760.Catalog.Find(k) == null ? "" : IC7760.Catalog.Find(k).Name) + ")");
            check(!IcomLanAudio.OwnsRx && !IcomLanAudio.OwnsTx, "liaison : son pas encore ouvert"); IcomLanAudio.RigInput = z.ModInput; a.Start(); check(IcomLanAudio.OwnsRx && IcomLanAudio.OwnsTx, "liaison : écoute et micro ouverts d'office"); check(rig.TxWait == 150, "liaison : avance du micro demandée au poste (" + rig.TxWait + " ms)");
            lan.Send("\u00FE\u00FE\u00B2\u00E0\u0003\u00FD"); check(Until(delegate { lock (rig) return civ.Contains("\u00FE\u00FE\u00E0\u00B2\u0003"); }, 1500), "liaison : le poste répond à la lecture de la fréquence");
            NetSound n = NetSound.Of("ic7760"); FakeCard o = FakeCard.Last(false); check(o != null && o.Id == null, "écoute : sortie par défaut de Windows"); Thread.Sleep(3600); int holes, jumps; List<float> play = o.Played(); Look(play, out holes, out jumps);
            check(holes == 0 && jumps == 0 || Busy, "écoute : " + holes + " silences et " + jumps + " sauts malgré deux arrêts du réseau et " + rig.Lost + " paquets perdus ; " + Where(play) + " ; " + n.Report().Replace("\r\n", " / ")); check(rig.Asked > 0 && lan.AudioFound > 0 && lan.AudioLost == 0, "écoute : paquets perdus redemandés (" + rig.Asked + ") et revenus à temps (" + lan.AudioFound + "), comblés " + lan.AudioLost);
            List<short> ps = play.ConvertAll(delegate(float v) { return (short)(v * 32767); }); double hz = Pitch(ps.GetRange(ps.Count - Rate, Rate), Rate); check(Math.Abs(hz - 700) < 4 && Math.Abs(Top(ps) - 8000) < 300 || Busy, "écoute : 700 Hz entendus à " + hz.ToString("0.0") + ", niveau " + Top(ps)); check(rig.MicPackets == 0, "micro : rien n'est envoyé hors émission (" + rig.MicPackets + ")");
            string d = n.Describe(); check((d.Contains("aucune coupure") || Busy) && d.Contains("prêt") && d.Contains("niveau 24 %"), "état : " + d.Replace("\n", " / ")); d = SoundCards.Now("ic7760"); check(d.StartsWith("Le son passe par le réseau"), "état de la page : " + d.Replace("\n", " / "));

            Step("écoute"); tx = true; Thread.Sleep(1100); d = n.Describe(); check(d.Contains("ENVOYÉ"), "état en émission : " + d.Replace("\n", " / ")); tx = false; Thread.Sleep(800); List<short> mic; List<int> sizes; lock (rig.Mic) { mic = new List<short>(rig.Mic); sizes = new List<int>(rig.MicSizes); }
            bool pairs = sizes.Count > 60 && sizes.Count % 2 == 0; for (int i = 0; i < sizes.Count; i++) if (sizes[i] != (i % 2 == 0 ? 1364 : 556)) pairs = false; check(pairs && rig.MicOdd == 0, "micro : paquets de 1364 et 556 octets, numérotés dans l'ordre (" + sizes.Count + " paquets, " + rig.MicOdd + " défauts)");
            List<short> talk = mic.GetRange(0, Math.Min(mic.Count, Rate)); hz = Pitch(talk, Rate); check(talk.Count == Rate && Math.Abs(hz - 1000) < 4 && Math.Abs(Top(talk) - 8192) < 250 || Busy, "micro : " + talk.Count + " échantillons reçus par le poste, " + hz.ToString("0.0") + " Hz, niveau " + Top(talk)); int quiet = rig.MicPackets; Thread.Sleep(250); check(rig.MicPackets == quiet, "micro : plus rien après l'émission");

            Step("émission"); Cfg.SetBool("rx.ic7760.txmute", true); tx = true; Thread.Sleep(400); play = o.Played(); check(Quiet(play, Rate / 10), "écoute coupée pendant l'émission"); tx = false; Thread.Sleep(400); play = o.Played(); check(!Quiet(play, Rate / 10), "écoute revenue après l'émission"); Cfg.SetBool("rx.ic7760.txmute", false);
            Step("coupure en émission"); IcomLanAudio.SetVolume(0.25f); Thread.Sleep(400); play = o.Played(); int lv = Top(play.GetRange(play.Count - 4800, 4800).ConvertAll(delegate(float v) { return (short)(v * 32767); })); check(Math.Abs(lv - 2000) < 120, "volume du PC à 25 % (" + lv + ")"); SoundCards.Changed(); Thread.Sleep(300); play = o.Played(); lv = Top(play.GetRange(play.Count - 4800, 4800).ConvertAll(delegate(float v) { return (short)(v * 32767); })); check(Math.Abs(lv - 8000) < 300, "volume entier quand le bouton AF règle le poste (" + lv + ")");
            Step("volume"); SoundCards.Pick("casque", "Casque d'essai", "ecoute.id", "ecoute.nom"); Thread.Sleep(600); FakeCard c = FakeCard.Last(false); Step("sortie changée"); check(c != o && c.Id == "casque" && !Quiet(c.Played(), Rate / 10) && o.Stopped, "sortie changée en marche : le son passe sur l'autre sans se reconnecter (" + (c == o) + " " + c.Id + " " + o.Stopped + ", " + Where(c.Played()) + ")"); check(Cfg.Get("ecoute.nom", "") == "Casque d'essai", "sortie changée : mémorisée");
            n.RxOn = false; check(!IcomLanAudio.OwnsRx && c.Stopped && IcomLanAudio.OwnsTx, "écoute arrêtée par sa case, le micro reste"); n.RxOn = true; Thread.Sleep(500); check(IcomLanAudio.OwnsRx && !Quiet(FakeCard.Last(false).Played(), Rate / 20), "écoute reprise par sa case"); n.TxOn = false; check(!IcomLanAudio.OwnsTx && IcomLanAudio.OwnsRx, "micro arrêté par sa case"); n.TxOn = true; check(IcomLanAudio.OwnsTx, "micro repris par sa case");
            Step("cases"); rig.Net = delegate(int ms) { return 0; }; rig.Hold = 420; int cuts = n.Cuts; check(Until(delegate { return n.Cuts > cuts; }, 2500), "arrêt de 420 ms : coupure comptée"); Thread.Sleep(300); check(n.Describe().Contains("coupure") && !n.Describe().Contains("aucune"), "arrêt de 420 ms : dit dans l'état (" + n.Describe().Replace("\n", " / ") + ")"); string note = Noted("coupure"); check(note.Contains("coupure de") && (note.Contains("rien reçu du réseau") || note.Contains("l'ordinateur était occupé")), "arrêt de 420 ms : noté dans le journal avec sa cause (" + note + ")");
            Step("arrêt de 420 ms"); beat = false; string rep = IcomLanAudio.Report(); check(rep.Contains("poids faible") && !rep.Contains("INATTENDUS"), "log de dépannage : " + rep.Replace("\r\n", " / ")); check(SoundCards.Report("ic7760").Contains("Casque d'essai"), "log de dépannage : cartes son choisies");
            a.Stop(); check(!IcomLanAudio.OwnsRx && FakeCard.Last(false).Stopped && FakeCard.Last(true).Stopped, "fin : cartes son fermées"); lan.Close(); check(Until(delegate { return rig.Left; }, 1000), "fin : le poste a été prévenu"); rig.Dispose();

            // un poste dont les octets sont dans l'autre ordre, et dont les numéros de paquets vont de deux en deux : le son passe quand même
            Beat(); rig = new FakeIcom(); rig.Big = true; rig.Step = 2; lan = new IcomLanLink("127.0.0.1", rig.Port, "essai", "secret"); a = new IcomLanAudio(lan); check(lan.Open(out err), "autre poste : liaison ouverte (" + err + ")"); a.Start(); Thread.Sleep(3500); play = FakeCard.Last(false).Played(); Look(play.GetRange(play.Count - Rate, Rate), out holes, out jumps);
            check(!lan.Bytes.Little && lan.AudioDirect && (holes == 0 && jumps == 0 || Busy), "autre poste : octets et numéros reconnus, son sans trou (" + holes + " silences, " + jumps + " sauts, " + IcomLanAudio.Report().Replace("\r\n", " / ") + ")"); tx = true; Thread.Sleep(500); tx = false; lock (rig.Mic) { hz = Pitch(rig.Mic, Rate); check(Math.Abs(hz - 1000) < 8, "autre poste : le micro part dans le même ordre d'octets (" + hz.ToString("0.0") + " Hz)"); } a.Stop(); lan.Close(); rig.Dispose(); beat = false;
        }
        // ---------------------------------------------------------------- un seul câble virtuel dans les deux sens, avec un autre logiciel au bout (réglages relevés chez un utilisateur), puis TUNE par le réseau
        static double Level(List<short> s, int at, int n, double hz, int rate) { if (at < 0 || n <= 0 || at + n > s.Count) return -1; double a = 0, b = 0; for (int i = 0; i < n; i++) { double w = 2 * Math.PI * hz * i / rate; a += s[at + i] * Math.Cos(w); b += s[at + i] * Math.Sin(w); } return 2 * Math.Sqrt(a * a + b * b) / n; }
        static List<short> Take(FakeIcom rig) { lock (rig.Mic) { List<short> l = new List<short>(rig.Mic); rig.Mic.Clear(); return l; } }
        static void Pump(Rig m, IC7760.Rig z, int ms) { Stopwatch w = Stopwatch.StartNew(); do { System.Windows.Forms.Application.DoEvents(); m.IcSync(z); Thread.Sleep(15); } while (w.ElapsedMilliseconds < ms); }
        static void Cable()
        {
            const string To = "CABLE Input (VB-Audio Virtual Cable)", From = "CABLE Output (VB-Audio Virtual Cable)"; string err, d;
            check(SoundCards.SameCable(From, To) && SoundCards.SameCable("CABLE In 16 Ch (VB-Audio Virtual Cable)", From) && SoundCards.SameCable("Line 1 (Virtual Audio Cable)", "Line 1 (Virtual Audio Cable)"), "câble : les deux bouts sont reconnus");
            check(!SoundCards.SameCable("Line 1 (Virtual Audio Cable)", "Line 2 (Virtual Audio Cable)") && !SoundCards.SameCable("CABLE-A Input (VB-Audio Cable A)", "CABLE-B Output (VB-Audio Cable B)") && !SoundCards.SameCable("Haut-parleurs (USB Audio CODEC)", "Microphone (USB Audio CODEC)") && !SoundCards.SameCable(null, null) && !SoundCards.SameCable("", From), "câble : deux câbles différents, ou une vraie carte, ne sont pas confondus");
            RigMonitor.Fake = delegate(string id, bool input) { return new FakeCard(id, input); }; FakeCard.Made.Clear(); string[] v = { "micro.id", From, "micro.nom", From, "ecoute.id", To, "ecoute.nom", To, "micro.carte.ic7760", To, "micro.cartenom.ic7760", To, "rx.ic7760.carte", From, "rx.ic7760.cartenom", From, "rx.ic7760.amp", "15", "iclan.vol", "138" };
            for (int i = 0; i < v.Length; i += 2) Cfg.Set(v[i], v[i + 1]); foreach (string s in new string[] { "rx.ic7760.on", "micro.on", "iclan.afpc" }) Cfg.SetBool(s, true); foreach (string s in new string[] { "iclan.audio", "iclan.txaudio", "iclan.txgain" }) Cfg.Remove(s); IcomLanAudio.RigInput = delegate { return "Poste : modulation prise sur le réseau (DATA1 MOD = LAN), niveau 50 %."; };
            MicRoute.Key = "ic7760"; SoundCards.Changed(); Thread.Sleep(300); d = SoundCards.Now("ic7760"); check(FakeCard.Made.Count == 0 && RxAudio.Ring("ic7760") && MicRoute.Ring, "câble, avant la liaison : aucune carte n'est ouverte, le son tournerait en rond (" + FakeCard.Made.Count + ")"); check(d.Contains("ATTENTION, arrêtée") && d.Contains("ATTENTION, arrêté :") && SoundCards.Wrong(d), "câble, avant la liaison : c'est écrit (" + d.Replace("\n", " / ") + ")"); check(Noted("pas ouvert").Contains("les deux bouts du même câble"), "câble, avant la liaison : noté dans le journal");

            Beat(); FakeIcom rig = new FakeIcom(); IC7760.Rig z = new IC7760.Rig(); IcomLanAudio.IsTx = delegate { return z.Ptt; }; bool ok = z.Connect(new IC7760.LanLink(new IcomLanLink("127.0.0.1", rig.Port, "essai", "secret")), 0xB2, out err); check(ok, "câble : poste relié par le réseau (" + err + ")"); if (!ok) { rig.Dispose(); return; }
            Rig m = new Rig(); m.Def = Radios.ByKey("ic7760"); m.Ic = z; Until(delegate { m.IcSync(z); return m.Connected && z.Rx[0].Get("14 0A") > 0; }, 5000); CmdServer srv = new CmdServer(delegate { return m; }); srv.IcRig = delegate { return z; }; Pump(m, z, 1500);
            FakeCard o = FakeCard.Last(false); Func<List<short>> heard = delegate { List<float> p = o.Played(); return p.GetRange(Math.Max(0, p.Count - Rate / 2), Math.Min(p.Count, Rate / 2)).ConvertAll(delegate(float x) { return (short)(x * 32767); }); }; List<short> l = heard(); double hz = Pitch(l, Rate); check(o.Id == To && (Math.Abs(hz - 700) < 4 && Math.Abs(Top(l) - 24330) < 700 || Busy), "câble : l'autre logiciel entend le poste (" + hz.ToString("0.0") + " Hz, niveau " + Top(l) + ")");
            d = SoundCards.Now("ic7760"); check(d.Contains("Un seul câble virtuel") && !SoundCards.Wrong(d), "câble : état calme (" + d.Replace("\n", " / ") + ")"); check(rig.MicPackets == 0, "câble : rien n'est envoyé hors émission");

            // émission de l'autre logiciel : PTT par le serveur de commande, son 250 ms plus tard ; l'écoute, elle, sort du même câble
            srv.Exec("[1] set button-select TX 1"); Thread.Sleep(250); FakeCard.Soft = delegate(double t) { return 0.3 * Math.Sin(2 * Math.PI * 1500 * t); }; Thread.Sleep(1100); bool mute = Quiet(o.Played(), Rate / 10); FakeCard.Soft = null; Thread.Sleep(60); srv.Exec("[1] set button-select TX 0"); Thread.Sleep(900); l = Take(rig);
            check(mute, "câble : l'écoute est coupée pendant l'émission"); check(l.Count > Rate && Top(l.GetRange(0, Rate * 18 / 100)) == 0, "câble : les 200 premières ms sont muettes"); double own = Level(l, 0, Math.Min(l.Count, Rate * 3 / 2), 700, Rate), his = Level(l, Rate * 6 / 10, Rate / 2, 1500, Rate); check(own >= 0 && own < 5 && (Math.Abs(his - 4915) < 200 || Busy), "câble : le poste reçoit le signal de l'autre logiciel (niveau " + (int)his + ") et rien de sa propre réception (niveau " + own.ToString("0.0") + ")"); check(!Quiet(o.Played(), Rate / 10), "câble : l'écoute revient après l'émission");
            RxAudio.LanSet(255); Thread.Sleep(2300); d = SoundCards.Now("ic7760"); check(d.Contains("L'ampli BF de l'écoute (+15 dB) est trop fort") && SoundCards.Wrong(d), "ampli BF : le son écrasé est signalé (" + d.Replace("\n", " / ") + ")");
            IcomLanAudio.RigInput = delegate { return "ATTENTION : le poste prend sa modulation sur MIC + LINE-IN + ACC, pas sur le réseau. Réglez dans le poste : SET > Connectors > MOD Input > DATA OFF MOD = LAN."; }; d = SoundCards.Now("ic7760"); using (System.Drawing.Font f = new System.Drawing.Font("Segoe UI", 9f)) { int h = System.Windows.Forms.TextRenderer.MeasureText(d.Substring(d.IndexOf('\n') + 1), f, new System.Drawing.Size(592, 0), System.Windows.Forms.TextFormatFlags.WordBreak).Height; check(h <= OptionsDlg.StateHeight, "état du son : le texte le plus long tient dans la page (" + h + " sur " + OptionsDlg.StateHeight + ")"); }
            check(TuneTone.Net("ic7760") != null, "TUNE : par le réseau, un câble virtuel n'est pas la carte d'un poste"); Cfg.Set("micro.cartenom.ic7760", "Haut-parleurs (USB Audio CODEC)"); check(TuneTone.Net("ic7760") == null, "TUNE : par la carte son choisie quand le poste ne prend pas sa modulation sur le réseau"); IcomLanAudio.RigInput = null; check(TuneTone.Net("ic7760") != null, "TUNE : par le réseau quand le poste y prend sa modulation");
            Cfg.Set("rx.ic7760.amp", "0"); SoundCards.Changed(); check(!SoundCards.Now("ic7760").Contains("trop fort"), "ampli BF : remis à 0 dB, l'avertissement disparaît");

            // TUNE : VOX du poste choisi, aucune carte son ; le micro est en service et porte un autre son, puis aucun micro
            string box = ""; MessageBox.Fake = delegate(string t, string c, System.Windows.Forms.MessageBoxButtons b) { box += t + " "; return System.Windows.Forms.DialogResult.OK; }; Cfg.Remove("micro.carte.ic7760"); Cfg.Remove("micro.cartenom.ic7760"); Cfg.SetBool("tune.vox", true); FakeCard.Soft = delegate(double t) { return 0.4 * Math.Sin(2 * Math.PI * 1000 * t); };
            for (int turn = 0; turn < 2; turn++)
            {
                if (turn == 1) { SoundCards.Pick("", "", "micro.id", "micro.nom"); Thread.Sleep(100); } string what = turn == 0 ? "TUNE par le réseau, micro en service" : "TUNE par le réseau, sans micro"; Take(rig); TuneMic.StartTest(m); check(TuneMic.ActiveFor(m) && z.Ptt && box.Length == 0, what + " : émission lancée " + box); Pump(m, z, 1100); d = SoundCards.Now("ic7760"); check(d.Contains("tonalité du TUNE"), what + " : c'est écrit (" + d.Replace("\n", " / ") + ")");
                Stopwatch w = Stopwatch.StartNew(); TuneMic.Stop("TUNE d'essai arrêté"); long took = w.ElapsedMilliseconds; check(!z.Ptt && !TuneMic.ActiveFor(m) && took < 200, what + " : arrêté en " + took + " ms"); Pump(m, z, 900); l = Take(rig); int n = l.FindLastIndex(delegate(short x) { return x != 0; }) + 1; double t15 = Level(l, Rate / 5, Rate / 2, 1500, Rate), t10 = Level(l, 0, l.Count, 1000, Rate);
                check(Math.Abs(t15 - 4915) < 60 || Busy, what + " : 1500 Hz à 15 % reçus par le poste (niveau " + (int)t15 + ")"); check(t10 >= 0 && t10 < 5, what + " : rien d'autre ne part (niveau " + t10.ToString("0.0") + ")"); check(l.Count - n > Rate * 4 / 10 && l.Count - n < Rate * 7 / 10, what + " : une demi-seconde de silence ferme l'émission (" + (l.Count - n) * 1000 / Rate + " ms)"); int q = rig.MicPackets; Thread.Sleep(200); check(rig.MicPackets == q, what + " : plus rien ensuite");
            }
            FakeCard.Soft = null; Cfg.SetBool("tune.pwron", true); Cfg.SetInt("tune.pwr", 10); m.IcSync(z); string was = m.Get("pwr"); TuneMic.StartTest(m); Pump(m, z, 1200); check(TuneMic.ActiveFor(m) && z.Rx[0].Get("14 0A") == 10, "TUNE : puissance réduite pendant la tonalité (" + z.Rx[0].Get("14 0A") + " au lieu de " + was + ")"); TuneMic.Stop(null); Pump(m, z, 700); check(m.Get("pwr") == was && Cfg.Get("tune.pwrsave.ic7760", "") == "", "TUNE : puissance remise (" + m.Get("pwr") + ")"); Cfg.Remove("tune.pwron"); Cfg.Remove("tune.pwr");

            // mesure du ROS : même tonalité, même liaison
            const System.Reflection.BindingFlags Any = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public; Type rf = typeof(RosSweep).GetNestedType("RosForm", Any); long f0 = z.Rx[z.Sel].Freq; object form = Activator.CreateInstance(rf, Any, null, new object[] { m, 14000000L, 14005000L, f0 }, null); Thread run = new Thread(delegate() { rf.GetMethod("Run", Any).Invoke(form, null); }); run.IsBackground = true; run.Start(); Stopwatch lim = Stopwatch.StartNew(); while (run.IsAlive && lim.ElapsedMilliseconds < 12000) Pump(m, z, 50);
            List<double[]> pts = (List<double[]>)rf.GetField("pts", Any).GetValue(form); check(!run.IsAlive && pts.Count == 2 && pts[0][1] >= 1 && pts[0][1] < 3, "mesure du ROS par le réseau : " + pts.Count + " points sur 2" + (pts.Count > 0 ? ", ROS " + pts[0][1].ToString("0.00") : "")); check(!z.Ptt && Until(delegate { return z.Rx[z.Sel].Freq == f0; }, 1500), "mesure du ROS : émission coupée, fréquence remise"); ((System.Windows.Forms.Form)form).Dispose();

            // la liaison tombe pendant la tonalité
            TuneTone tone = TuneTone.For("ic7760", 1500, 0.15f); tone.Start(); Thread.Sleep(200); check(tone.Running && tone.Error == null && tone.DeviceName == "réseau", "TUNE : tonalité en cours"); z.Disconnect(); check(Until(delegate { return !tone.Running; }, 1000) && tone.Error != null, "TUNE : la liaison fermée arrête la tonalité (" + tone.Error + ")"); beat = false; rig.Dispose();
            MessageBox.Fake = null; foreach (string s in new string[] { "rx.ic7760.on", "rx.ic7760.carte", "rx.ic7760.cartenom", "rx.ic7760.amp", "micro.on", "micro.id", "micro.nom", "ecoute.id", "ecoute.nom", "iclan.afpc", "iclan.vol", "tune.vox" }) Cfg.Remove(s); MicRoute.Key = ""; SoundCards.Changed();
        }
        // fil témoin : ne fait rien d'autre que se réveiller ; ses retards sont ceux de l'ordinateur (ou du ramasse-miettes), pas ceux du son
        static volatile bool beat; static readonly Recent late = new Recent(300); static readonly Stopwatch t0 = new Stopwatch(); static readonly List<string> slow = new List<string>();
        static void Beat() { beat = true; t0.Restart(); Thread t = new Thread(delegate() { long last = t0.ElapsedMilliseconds; int[] g = { 0, 0, 0 }; while (beat) { Thread.Sleep(5); long n = t0.ElapsedMilliseconds; if (n - last > 30) lock (slow) slow.Add((n - last) + " ms à " + last + " (mémoire " + (GC.CollectionCount(0) - g[0]) + "." + (GC.CollectionCount(1) - g[1]) + "." + (GC.CollectionCount(2) - g[2]) + ")"); for (int k = 0; k < 3; k++) g[k] = GC.CollectionCount(k); last = n; } }); t.IsBackground = true; t.Priority = ThreadPriority.AboveNormal; t.Start(); }
        static bool Busy { get { lock (slow) return slow.Count > 0; } }      // l'ordinateur a retardé tout le programme : un silence n'est alors pas une faute
        static void Step(string s) { NetSound n = NetSound.Of("ic7760"); lock (slow) { info("[" + t0.ElapsedMilliseconds + "] " + s + " : témoin en retard : " + (slow.Count == 0 ? "non" : string.Join(", ", slow.ToArray())) + (n == null ? "" : " ; fil du son " + n.Lag + " ms")); slow.Clear(); } }
        static bool Quiet(List<float> p, int n) { for (int i = Math.Max(0, p.Count - n); i < p.Count; i++) if (Math.Abs(p[i]) > 0.002f) return false; return true; }
        static string Noted(string word) { CatLog.FlushNow(); string[] l; using (System.IO.StreamReader r = new System.IO.StreamReader(new System.IO.FileStream(CatLog.TodayFile, System.IO.FileMode.Open, System.IO.FileAccess.Read, System.IO.FileShare.ReadWrite))) l = r.ReadToEnd().Split((char)10); for (int i = l.Length - 1; i >= 0; i--) if (l[i].Contains(word)) return l[i].Trim(); return "(rien)"; }

        // ---------------------------------------------------------------- TS-890S : le même son, en paquets RTP de 20 ms à 16 kHz
        static void Kns()
        {
            RigMonitor.Fake = delegate(string id, bool input) { return new FakeCard(id, input); }; Cfg.Set("micro.id", "micro 48000"); Cfg.Set("ecoute.id", ""); Cfg.SetBool("ts890.audio", true); Cfg.SetBool("ts890.txaudio", true); bool tx = false; List<short> mic = new List<short>(); bool run = true; int count = 0;
            using (UdpClient u = new UdpClient(new IPEndPoint(IPAddress.Parse("127.0.0.2"), 60001)))
            {
                Thread.Sleep(50); lock (slow) slow.Clear(); Beat();
                Thread rx = new Thread(delegate() { IPEndPoint ep = new IPEndPoint(IPAddress.Any, 0); while (run) { try { byte[] p = u.Receive(ref ep); if (p.Length != 652) continue; lock (mic) { count++; for (int i = 0; i < 320; i++) mic.Add((short)(((p[12 + i * 2] << 8) | p[13 + i * 2]) - 32768)); } } catch { } } }); rx.IsBackground = true; rx.Start();
                Ts890Audio a = new Ts890Audio("127.0.0.2", delegate { return tx; }); bool ok = a.Start(); check(ok, "TS-890S : son ouvert (" + a.Status + ")"); if (!ok) return;
                Thread snd = new Thread(delegate() { Stopwatch w = Stopwatch.StartNew(); int k = 0; IPEndPoint to = new IPEndPoint(IPAddress.Loopback, 60001); while (run) { while (k * 20 <= w.ElapsedMilliseconds) { byte[] p = new byte[652]; p[0] = 0x80; p[1] = 96; p[2] = (byte)(k >> 8); p[3] = (byte)k; for (int i = 0; i < 320; i++) { short v = Tone(700, (k * 320L + i) * 3, 8000); p[12 + i * 2] = (byte)v; p[13 + i * 2] = (byte)(v >> 8); } try { u.Send(p, p.Length, to); } catch { } k++; } Thread.Sleep(5); } }); snd.IsBackground = true; snd.Start();
                Thread.Sleep(1800); int holes, jumps; List<float> play = FakeCard.Last(false).Played(); Look(play, out holes, out jumps); beat = false; List<short> ps = play.ConvertAll(delegate(float v) { return (short)(v * 32767); }); double hz = Pitch(ps.GetRange(ps.Count - Rate, Rate), Rate); check(holes == 0 && jumps == 0 && Math.Abs(hz - 700) < 4 || Busy, "TS-890S : écoute " + hz.ToString("0.0") + " Hz, " + holes + " silences, " + jumps + " sauts ; " + Where(play) + " ; " + NetSound.Of("ts890").Report().Replace("\r\n", " / ")); lock (mic) check(count == 0, "TS-890S : rien n'est envoyé hors émission");
                tx = true; Thread.Sleep(700); tx = false; lock (mic) { hz = Pitch(mic, 16000); check(count > 25 && Math.Abs(hz - 1000) < 8 && Math.Abs(Top(mic) - 4096) < 200, "TS-890S : micro reçu par le poste (" + count + " paquets, " + hz.ToString("0.0") + " Hz, niveau " + Top(mic) + ")"); }
                Cfg.SetBool("ts890.txaudio", false); Cfg.Set("micro.carte.ts890", "carte"); Cfg.Set("micro.cartenom.ts890", "Haut-parleurs (USB Audio CODEC)"); check(TuneTone.Net("ts890") == null, "TS-890S : TUNE par la carte son quand le micro n'est pas envoyé par le réseau"); Cfg.Remove("micro.carte.ts890"); Cfg.Remove("micro.cartenom.ts890"); Thread.Sleep(700); lock (mic) mic.Clear();
                TuneTone tone = TuneTone.For("ts890", 1500, 0.15f); tx = true; tone.Start(); Thread.Sleep(800); tone.Stop(); tx = false; Thread.Sleep(700); lock (mic) { double lv = Level(mic, 3200, 6400, 1500, 16000); check(Math.Abs(lv - 4915) < 60 || Busy, "TS-890S : TUNE par le réseau, sans micro ni carte son (niveau " + (int)lv + ")"); int z = 0; for (int i = mic.Count - 1; i >= 0 && mic[i] == 0; i--) z++; check(z > 6400 && z < 11200 && !tone.Running, "TS-890S : une demi-seconde de silence après la tonalité (" + z / 16 + " ms)"); } a.Stop(); run = false; check(NetSound.Of("ts890") == null, "TS-890S : son fermé");
            }
        }
    }

    // Fausse carte son : une sortie qui garde tout ce qu'elle a joué (silence compris), ou un micro qui donne 1000 Hz à la moitié de l'échelle, à la fréquence écrite dans son nom.
    sealed class FakeCard : AudioRecorder.IAudioClient, AudioRecorder.IAudioCaptureClient, RigMonitor.IAudioRenderClient
    {
        public static readonly List<FakeCard> Made = new List<FakeCard>(); public static FakeCard Last(bool input) { lock (Made) return Made.FindLast(delegate(FakeCard c) { return c.input == input; }); }
        // câble virtuel : ce qui sort par « CABLE Input », d'ici ou d'un autre logiciel (Soft, selon l'heure), revient 20 ms plus tard par « CABLE Output »
        static readonly Stopwatch clock = Stopwatch.StartNew(); double born; public static volatile Func<double, double> Soft;
        float[] Wire(int n)
        {
            float[] s = new float[n * 2]; double at = born + (double)done / rate - 0.02; Func<double, double> soft = Soft; List<FakeCard> ends; lock (Made) ends = Made.FindAll(delegate(FakeCard c) { return !c.input && !c.Stopped && c.Id != null && c.Id.StartsWith("CABLE Input"); });
            foreach (FakeCard c in ends) lock (c.o) { c.Dry(); long k = (long)Math.Round((at - c.born) * rate); for (int i = 0; i < n; i++) if (k + i >= 0 && k + i < c.o.Count) s[i * 2] += c.o[(int)(k + i)]; }
            for (int i = 0; i < n; i++) { if (soft != null) s[i * 2] += (float)soft(at + (double)i / rate); s[i * 2 + 1] = s[i * 2]; } return s;
        }
        public readonly string Id; public volatile bool Stopped; readonly bool input; readonly int rate = 48000; readonly Stopwatch w = new Stopwatch(); readonly IntPtr mem = Marshal.AllocHGlobal(96000 * 8); readonly List<float> o = new List<float>(); long done; int size;
        public FakeCard(string id, bool input) { Id = id; this.input = input; int r; if (input && int.TryParse(id.Substring(id.LastIndexOf(' ') + 1), out r)) rate = r; lock (Made) Made.Add(this); }
        long Now { get { return (long)(w.Elapsed.TotalSeconds * rate); } }
        // ce que la carte a joué jusqu'à maintenant ; quand elle n'a plus rien, elle joue du silence
        public List<float> Played() { lock (o) { Dry(); return o.GetRange(0, (int)Math.Min(o.Count, Now)); } }
        void Dry() { long n = Now; while (o.Count < n) o.Add(0); }
        public int Initialize(int m, int f, long d, long p, IntPtr w0, IntPtr g) { size = (int)(d * rate / 10000000); return 0; }
        public int GetBufferSize(out int n) { n = size; return 0; }
        public int GetStreamLatency(out long l) { l = 0; return 0; }
        public int GetCurrentPadding(out int n) { lock (o) { Dry(); n = (int)(o.Count - Now); if (n < 0) n = 0; } return 0; }
        public int IsFormatSupported(int m, IntPtr f, out IntPtr c) { c = IntPtr.Zero; return 0; }
        public int GetMixFormat(out IntPtr f) { f = Marshal.AllocCoTaskMem(18); short[] s = { 3, 2 }; Marshal.Copy(s, 0, f, 2); Marshal.WriteInt32(f, 4, rate); Marshal.WriteInt32(f, 8, rate * 8); Marshal.WriteInt16(f, 12, 8); Marshal.WriteInt16(f, 14, 32); Marshal.WriteInt16(f, 16, 0); return 0; }
        public int GetDevicePeriod(out long a, out long b) { a = b = 100000; return 0; }
        public int Start() { w.Start(); born = clock.Elapsed.TotalSeconds; return 0; }
        public int Stop() { Stopped = true; return 0; }
        public int Reset() { return 0; }
        public int SetEventHandle(IntPtr h) { return 0; }
        public int GetService(ref Guid iid, out IntPtr s) { s = Marshal.GetIUnknownForObject(this); return 0; }
        // comme une vraie carte : ce que le programme n'a pas lu à temps est perdu (le tampon ne garde que ce qui a été demandé)
        int AudioRecorder.IAudioCaptureClient.GetNextPacketSize(out int n) { long late = Now - done - size; if (late > 0) done += (late / (rate / 100) + 1) * (rate / 100); n = Now - done >= rate / 100 ? rate / 100 : 0; return 0; }
        int AudioRecorder.IAudioCaptureClient.GetBuffer(out IntPtr d, out int n, out int f, out long a, out long b) { n = rate / 100; bool cable = Id.StartsWith("CABLE Output"); float[] s = cable ? Wire(n) : new float[n * 2]; for (int i = 0; i < n && !cable; i++) s[i * 2] = s[i * 2 + 1] = (float)(0.5 * Math.Sin(2 * Math.PI * 1000 * (done + i) / rate)); Marshal.Copy(s, 0, mem, s.Length); d = mem; f = 0; a = b = 0; return 0; }
        int AudioRecorder.IAudioCaptureClient.ReleaseBuffer(int n) { done += n; return 0; }
        int RigMonitor.IAudioRenderClient.GetBuffer(int n, out IntPtr d) { d = mem; return 0; }
        int RigMonitor.IAudioRenderClient.ReleaseBuffer(int n, int f) { float[] s = new float[n * 2]; Marshal.Copy(mem, s, 0, s.Length); lock (o) { Dry(); for (int i = 0; i < n; i++) o.Add(s[i * 2]); } return 0; }
    }

    // Faux IC-7760 sur 127.0.0.1 : flux de contrôle, de commande (le poste virtuel du programme) et de son, avec les retards et les pertes demandés. Compte et mot de passe : essai / secret.
    sealed class FakeIcom : IDisposable
    {
        sealed class Way
        {
            public readonly Socket S = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp); public volatile EndPoint To; public Action<byte[]> Data; public Action Bye; public int Asked, Step = 1; readonly byte[] peer = new byte[4]; readonly Dictionary<int, byte[]> kept = new Dictionary<int, byte[]>(); int seq = 100;
            public int Port { get { return ((IPEndPoint)S.LocalEndPoint).Port; } }
            public Way() { S.ReceiveBufferSize = 1 << 20; S.Bind(new IPEndPoint(IPAddress.Loopback, 0)); Thread t = new Thread(Loop); t.IsBackground = true; t.Start(); }
            public byte[] New(int len) { byte[] p = new byte[len]; p[0] = (byte)len; p[1] = (byte)(len >> 8); p[8] = 7; p[9] = 7; p[10] = 6; p[11] = 1; Array.Copy(peer, 0, p, 12, 4); return p; }
            public byte[] Number(byte[] p) { lock (kept) { p[6] = (byte)seq; p[7] = (byte)(seq >> 8); kept[seq] = p; kept.Remove((seq - 400 * Step) & 0xFFFF); seq = (seq + Step) & 0xFFFF; } return p; }
            public void Raw(byte[] p) { EndPoint t = To; if (t != null) try { S.SendTo(p, t); } catch { } }
            public void Send(byte[] p) { Raw(Number(p)); }
            void Answer(byte[] p, int type) { byte[] r = New(p.Length); r[4] = (byte)type; r[6] = p[6]; r[7] = p[7]; Raw(r); }
            void Loop()
            {
                byte[] b = new byte[4096]; while (true)
                {
                    EndPoint from = new IPEndPoint(IPAddress.Any, 0); int n; try { n = S.ReceiveFrom(b, ref from); } catch (ObjectDisposedException) { return; } catch (SocketException) { Thread.Sleep(5); if (gone) return; continue; }
                    if (n < 16) continue; byte[] p = new byte[n]; Array.Copy(b, p, n);
                    switch (p[4])
                    {
                        case 3: To = from; Array.Copy(p, 8, peer, 0, 4); Answer(p, 4); break;
                        case 6: Answer(p, 6); Up = true; break;
                        case 7: if (n == 21 && p[16] == 0) { byte[] r = New(21); r[4] = 7; r[6] = p[6]; r[7] = p[7]; r[16] = 1; Array.Copy(p, 17, r, 17, 4); Raw(r); } break;
                        case 1: Asked++; byte[] k; lock (kept) kept.TryGetValue(p[6] | (p[7] << 8), out k); if (k != null) Raw(k); break;
                        case 5: if (Bye != null) Bye(); break;
                        case 0: if (n > 16 && Data != null) Data(p); break;
                    }
                }
            }
            public volatile bool Up; bool gone; public void Close() { gone = true; S.Close(); }
        }
        readonly Way ctrl = new Way(), ser = new Way(), aud = new Way(); readonly IC7760.VirtualRadio radio = new IC7760.VirtualRadio(0xB2); volatile bool run = true; int civ, sound;
        public Func<int, double> Net = delegate { return 0; }; public Func<int, bool> Lose; public bool Big; public int Step { set { aud.Step = value; } }      // retard selon l'heure ; paquet perdu ? ; octet de poids fort en premier ; pas des numéros
        public volatile int Hold;                        // arrêt du réseau (ms), une fois
        public int Lost, TxWait, MicPackets, MicOdd; public volatile bool Left; public readonly List<short> Mic = new List<short>(); public readonly List<int> MicSizes = new List<int>(); int micSeq = -1;
        public int Port { get { return ctrl.Port; } } public int Asked { get { return aud.Asked; } }

        public FakeIcom()
        {
            ctrl.Data = Control; ctrl.Bye = delegate { Left = true; }; aud.Data = Heard;
            ser.Data = delegate(byte[] p) { if (p[16] != 0xC1) return; int n = p[17] | (p[18] << 8); byte[] f = new byte[n]; Array.Copy(p, 21, f, 0, n); radio.Receive(f); };
            radio.Output += delegate(byte[] f) { if (!ser.Up) return; byte[] p = ser.New(21 + f.Length); p[16] = 0xC1; p[17] = (byte)f.Length; p[18] = (byte)(f.Length >> 8); lock (line) { civ++; p[19] = (byte)(civ >> 8); p[20] = (byte)civ; Array.Copy(f, 0, p, 21, f.Length); line.Enqueue(ser.Number(p)); } };
            radio.Start(); Thread t = new Thread(Play); t.IsBackground = true; t.Priority = ThreadPriority.AboveNormal; t.Start();
        }
        static bool Same(byte[] a, int at, byte[] b) { for (int i = 0; i < b.Length; i++) if (a[at + i] != b[i]) return false; return true; }
        void Control(byte[] p)
        {
            if (p.Length == 0x80) { byte[] r = ctrl.New(0x60); Array.Copy(p, 0x1A, r, 0x1A, 2); r[0x1C] = 9; r[0x1F] = 5; if (!Same(p, 0x40, IcomLanLink.Encode("essai")) || !Same(p, 0x50, IcomLanLink.Encode("secret"))) { r[0x30] = r[0x31] = r[0x32] = 0xFF; r[0x33] = 0xFE; } ctrl.Send(r); }
            else if (p.Length == 0x40) { ctrl.Send(ctrl.New(0x40)); if (p[0x15] == 2) { byte[] r = ctrl.New(0x90); r[0x20] = 3; r[0x40] = (byte)'I'; ctrl.Send(r); } }
            else if (p.Length == 0x90)
            {
                TxWait = (p[0x86] << 8) | p[0x87]; byte[] r = ctrl.New(0x50); r[0x42] = (byte)(ser.Port >> 8); r[0x43] = (byte)ser.Port; r[0x46] = (byte)(aud.Port >> 8); r[0x47] = (byte)aud.Port; ctrl.Send(r);
                r = ctrl.New(0x90); r[0x60] = 1; r[0x1A] = p[0x1A]; ctrl.Send(r);
            }
        }
        // ce qui part du poste, retardé comme le veut l'essai (Net) : la série CI-V, et le son (700 Hz, 20 ms en deux paquets, comme le vrai) dès que sa liaison est ouverte
        readonly Queue<byte[]> line = new Queue<byte[]>();
        void Play()
        {
            Stopwatch w = Stopwatch.StartNew(); long k = 0; double last = 0, pause = 0, from = -1, late = 0; Queue<KeyValuePair<double, byte[]>> q = new Queue<KeyValuePair<double, byte[]>>(), c = new Queue<KeyValuePair<double, byte[]>>(); int n = 0;
            while (run)
            {
                double now = w.Elapsed.TotalMilliseconds; if (from < 0 && aud.Up) from = now; if (Hold > 0) { pause = now + Hold; Hold = 0; }
                lock (line) while (line.Count > 0) { late = Math.Max(late, now + (from < 0 ? 0 : Net((int)(now - from)))); c.Enqueue(new KeyValuePair<double, byte[]>(late, line.Dequeue())); } while (now >= pause && c.Count > 0 && c.Peek().Key <= now) ser.Raw(c.Dequeue().Value);
                if (from >= 0) for (; k * 20 <= now - from; k++) { last = Math.Max(last, from + k * 20 + Net((int)(k * 20))); for (int h = 0; h < 2; h++) q.Enqueue(new KeyValuePair<double, byte[]>(last, Sound(k * 960 + h * 682, h == 0 ? 682 : 278))); }
                while (now >= pause && q.Count > 0 && q.Peek().Key <= now) { byte[] p = q.Dequeue().Value; if (Lose != null && Lose(++n)) Lost++; else aud.Raw(p); } Thread.Sleep(2);
            }
        }
        byte[] Sound(long at, int n)
        {
            short[] s = new short[n]; for (int i = 0; i < n; i++) s[i] = (short)(8000 * Math.Sin(2 * Math.PI * 700 * (at + i) / 48000)); byte[] p = IcomLanLink.EncodeAudio(s, 0, n, (ushort)sound++, !Big), h = aud.New(p.Length); Array.Copy(h, 0, p, 0, 16); return aud.Number(p);
        }
        // son du micro
        void Heard(byte[] p)
        {
            short[] s = IcomLanLink.DecodeAudio(p, p.Length, !Big); int q = (p[0x12] << 8) | p[0x13]; lock (Mic) { MicPackets++; if (p[0x10] != 0x80 || p[0x11] != 0 || (micSeq >= 0 && q != ((micSeq + 1) & 0xFFFF)) || s == null) MicOdd++; micSeq = q; if (s != null) { Mic.AddRange(s); MicSizes.Add(s.Length * 2); } }
        }
        public void Dispose() { run = false; radio.Stop(); ctrl.Close(); ser.Close(); aud.Close(); }
    }
}
