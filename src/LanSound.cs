using System;
using System.Collections.Generic;

namespace HamRadioLink
{
    // Son reçu par le réseau (IC-7760, TS-890S) : les paquets arrivent en retard, dans le désordre, ou se perdent. Deux étages, sans carte son ni minuterie
    // (l'heure est donnée par celui qui appelle, donc tout se vérifie par les essais) : SoundOrder remet les paquets dans l'ordre, SoundReserve garde du son d'avance.

    // Plus grande valeur récente (depuis une à deux fenêtres de span ms), et la plus grande depuis le début (Top). Écrite par un fil, lue par un autre.
    public sealed class Recent
    {
        readonly int span; int now, before, at = Environment.TickCount; public volatile int Top;
        public Recent(int span) { this.span = span; }
        void Turn() { int t = Environment.TickCount, d = t - at; if (d < span) return; before = d < 2 * span ? now : 0; now = 0; at = t; }
        public void Add(int v) { Turn(); if (v > now) now = v; if (v > Top) Top = v; }
        public int Max { get { Turn(); return Math.Max(now, before); } }
    }

    // Paquets numérotés, rendus dans l'ordre. Un paquet qui manque est attendu Wait ms (la liaison l'a redemandé au poste) ; ensuite sa place est comblée et la suite repart.
    public sealed class SoundOrder
    {
        public const int Wait = 60, Jump = 200;
        public int Lost, Found;                       // paquets comblés ; paquets revenus à temps
        public bool Odd { get { return Lost > 50 && Lost * 3 > given; } } int given;      // tant de manques ne viennent pas du réseau : les numéros ne se suivent pas comme prévu
        readonly Dictionary<int, short[]> ahead = new Dictionary<int, short[]>(); readonly Dictionary<int, long> came = new Dictionary<int, long>(); readonly Action<short[]> give; readonly int[] size = new int[2];
        short[] last = new short[0]; int next = -1, edge; long since; float fade = 1f; bool joined = true;
        public SoundOrder(Action<short[]> give) { this.give = give; }

        public void Put(int seq, short[] s, long now)
        {
            if (next < 0) { if (s.Length == 0) return; next = seq; } int d = (short)(seq - next);
            if (d <= -Jump || d >= Jump) { if (s.Length == 0) return; ahead.Clear(); came.Clear(); next = seq; d = 0; }      // le poste a recommencé sa numérotation
            if (d < 0) return;                                                       // trop tard : sa place est déjà comblée
            if (d > 0) { if (ahead.Count == 0) since = now; ahead[seq] = s; came[seq] = now; }
            else { if (ahead.Count > 0) Found++; Out(s); Follow(); }
            while (ahead.Count > 0 && now - since >= Wait) { while (!ahead.ContainsKey(next)) Fill(); Follow(); }
        }
        // la suite, tant qu'elle est là ; since : depuis quand attend-on le prochain qui manque (les attentes ne s'additionnent pas)
        void Follow() { short[] s; while (ahead.TryGetValue(next, out s)) { ahead.Remove(next); came.Remove(next); Out(s); } since = long.MaxValue; foreach (long t in came.Values) if (t < since) since = t; }
        void Out(short[] s)
        {
            size[next & 1] = s.Length; next = (next + 1) & 0xFFFF; if (s.Length == 0) return;
            if (!joined) { int n = Math.Min(96, s.Length); for (int i = 0; i < n; i++) { float u = (i + 1) / (float)n; s[i] = (short)(s[i] * u + edge * (1 - u)); } joined = true; }      // raccord de 2 ms après un trou comblé
            last = s; fade = 1f; given++; give(s);
        }
        // paquet perdu : le dernier son reçu est rejoué à l'envers, de plus en plus faible (sans saut au début ; silence après quelques paquets)
        void Fill()
        {
            Lost++; int n = size[next & 1] > 0 ? size[next & 1] : last.Length; next = (next + 1) & 0xFFFF; if (n == 0 || last.Length == 0) return;
            short[] f = new short[n]; float to = fade > 0.05f ? fade * 0.5f : 0f; for (int i = 0; i < n; i++) { int k = i % (2 * last.Length); f[i] = (short)(last[k < last.Length ? last.Length - 1 - k : k - last.Length] * (fade + (to - fade) * i / n)); }
            fade = to; edge = f[n - 1]; joined = false; give(f);
        }
    }

    // Ordre des deux octets d'un échantillon, reconnu tout seul : lu à l'envers, le son n'est qu'un souffle, et deux échantillons voisins n'ont plus rien de proche.
    // L'IC-7760 met l'octet de poids faible en premier ; l'autre ordre est pris après cinq paquets qui le montrent nettement (un silence ne montre rien).
    public sealed class SoundBytes
    {
        public volatile bool Little = true; int votes;
        public void See(byte[] p, int at, int bytes)
        {
            long lo = 0, hi = 0; int a = 0, b = 0;
            for (int i = at; i + 1 < at + bytes; i += 2) { int x = (short)(p[i] | (p[i + 1] << 8)), y = (short)((p[i] << 8) | p[i + 1]); if (i > at) { lo += Math.Abs(x - a); hi += Math.Abs(y - b); } a = x; b = y; }
            if (Little ? hi * 2 >= lo : lo * 2 >= hi) votes = 0; else if (++votes >= 5) { Little = !Little; votes = 0; }
        }
    }

    // Réserve entre le réseau et la carte son. La lecture ne commence qu'avec Goal ms d'avance : un arrêt du réseau de Goal ms ne s'entend pas.
    // Keep : ce qu'il faut garder en plus pour que ce soit vrai (sans lui, 150 ms d'avance n'absorbaient que 100 ms) : la fin du son se décide quand la carte n'a plus que 25 ms à jouer, plus 5 ms de fondu, et les paquets font 20 ms.
    // Le poste et la carte son n'ont pas la même horloge : la vitesse est corrigée de 0,3 % au plus (inaudible) pour garder la même avance, sans jamais couper ni sauter.
    // Réserve vide = coupure : fin et reprise en fondu, et l'avance suivante est plus grande (Grow : la durée du silence, 100 ms au plus à la fois) ; elle diminue de 20 ms par minute sans coupure.
    public sealed class SoundReserve
    {
        public const int Keep = 50; const int More = 100, Most = 300, Pause = 1000;      // ms ; au-delà d'une seconde sans son, ce n'est pas un retard : le poste n'envoyait plus rien
        public volatile int Want;                            // ms d'avance demandées (réglage)
        public int Grow, Cuts, Stops, Skips, Silence;        // ms ajoutées après des coupures ; coupures courtes ; arrêts de plus d'une seconde ; sauts (trop d'avance) ; durée de la dernière coupure (ms)
        public int Goal { get { return Want + Grow; } }
        public bool Playing { get { return !waiting; } }
        public int Level { get { return Math.Max(0, (int)(level * 1000 / rate) - Keep); } }      // avance moyenne (ms), celle de la carte son comprise, dans le même compte que Goal
        readonly int rate, cap; readonly double step; readonly float[] ring; int head, count, ramp; double t, lastL, lastR, level, speed; bool have, back, waiting = true; long quiet, lastNow, cutAt = -1, endAt;

        public SoundReserve(int inRate, int outRate, int want) { rate = outRate; cap = outRate * 2; ring = new float[cap * 2]; step = (double)inRate / outRate; Want = want; }
        public SoundReserve(int inRate, int outRate, int want, SoundReserve old) : this(inRate, outRate, want) { if (old != null) { Grow = old.Grow; Cuts = old.Cuts; Stops = old.Stops; Skips = old.Skips; } }      // carte son rouverte : les comptes continuent

        // un échantillon reçu, mis à la fréquence de la carte son
        public void Put(double l, double r)
        {
            if (!have) { lastL = l; lastR = r; have = true; } double st = step * (1 + speed);
            while (t < 1.0)
            {
                if (count == cap) Drop(1); int k = (head + count) % cap * 2; ring[k] = (float)(lastL + (l - lastL) * t); ring[k + 1] = (float)(lastR + (r - lastR) * t); count++; t += st;
            }
            t -= 1.0; lastL = l; lastR = r;
        }

        // trames à donner à la carte son maintenant, copiées dans o (deux voies) : room = ce qu'elle accepte, padding = ce qu'elle a encore à jouer
        public int Give(float[] o, int room, int padding, long now)
        {
            int goal = rate / 1000 * (Goal + Keep), edge = rate / 200;      // fondus de 5 ms
            if (waiting)
            {   // le son revient : l'avance grandit de ce qui a manqué ; la coupure est comptée quand on l'entend finir
                if (cutAt >= 0 && count > 0 && !back) { long gone = now - cutAt; if (gone < Pause) { back = true; Grow = Math.Min(Most, Grow + (int)Math.Min(More, gone + 20)); goal = rate / 1000 * (Goal + Keep); } else { Stops++; cutAt = -1; } }
                if (count < goal) return 0;
                if (back) { Cuts++; Silence = (int)Math.Max(1, now - endAt); back = false; cutAt = -1; }
                Drop(count - goal); waiting = false; ramp = 0; level = goal; speed = 0; lastNow = quiet = now;      // après un long trou, on reprend au direct
            }
            int held = count + padding; double dt = Math.Max(0, Math.Min(1000, now - lastNow)); lastNow = now; level += (held - level) * (1 - Math.Exp(-dt / 3000.0));
            speed = Math.Max(-0.003, Math.Min(0.003, (level - goal) / goal * 0.01));
            if (held > goal + rate / 4 && count > held - goal + edge) { Skip(held - goal, edge); level = goal; }
            if (Grow > 0 && now - quiet > 60000) { quiet = now; Grow = Math.Max(0, Grow - 20); }
            if (count <= edge && padding < rate / 40)
            {   // plus rien ne vient : la fin est jouée en fondu
                int m = Math.Min(count, room); for (int i = 0; i < m; i++) { float u = 1 - (i + 1) / (float)m; Copy(o, i, u); } head = count = 0; waiting = true; cutAt = now; endAt = now + (padding + m) * 1000L / rate; back = have = false; t = 0; return m;
            }
            int n = Math.Min(room, count - edge); if (n <= 0) return 0;
            for (int i = 0; i < n; i++) { float u = 1f; if (ramp < edge) u = ++ramp / (float)edge; Copy(o, i, u); }
            Drop(n); return n;
        }
        void Copy(float[] o, int i, float u) { int k = (head + i) % cap * 2; o[i * 2] = ring[k] * u; o[i * 2 + 1] = ring[k + 1] * u; }
        void Drop(int n) { if (n <= 0) return; n = Math.Min(n, count); head = (head + n) % cap; count -= n; }
        // trop d'avance (réglage diminué, poste plus rapide que la carte) : on saute n trames, avec un fondu entre l'avant et l'après
        void Skip(int n, int edge)
        {
            for (int i = 0; i < edge; i++) { float u = (i + 1) / (float)edge; int a = (head + i) % cap * 2, b = (head + n + i) % cap * 2; ring[b] = ring[a] * (1 - u) + ring[b] * u; ring[b + 1] = ring[a + 1] * (1 - u) + ring[b + 1] * u; }
            Drop(n); Skips++;
        }
        public void Clear() { head = count = 0; waiting = true; back = have = false; t = 0; cutAt = -1; }
    }

    // Lignes du waterfall reçues par le réseau : montrées à leur cadence, avec un peu de retard, pour que les à-coups du réseau ne se voient pas. Delay = 0 : montrées dès qu'elles arrivent.
    public sealed class LinePacer<L>
    {
        public int Delay;                             // ms
        readonly Queue<L> q = new Queue<L>(); readonly Queue<long> seen = new Queue<long>(); double due; bool running; long first = -1, prev = -1;
        public int Waiting { get { return q.Count; } }
        // cadence moyenne (ms entre deux lignes), mesurée sur les 40 dernières
        public double Period { get { if (seen.Count < 2) return 33; double p = (prev - seen.Peek()) / (double)(seen.Count - 1); return Math.Max(4, Math.Min(500, p)); } }
        public void Put(L line, long now)
        {
            if (prev >= 0 && now - prev > 1500) { seen.Clear(); running = false; first = -1; }      // le poste n'envoyait plus rien : on repart de zéro
            seen.Enqueue(now); while (seen.Count > 40) seen.Dequeue(); prev = now; if (q.Count == 0 && !running) first = now; q.Enqueue(line);
        }
        // une ligne à montrer maintenant ? À appeler jusqu'à ce que la réponse soit non.
        public bool Take(long now, out L line)
        {
            line = default(L); if (q.Count == 0) { if (running && now - due > Delay + 200) running = false; return false; }
            if (Delay <= 0) { line = q.Dequeue(); return true; }
            double p = Period, held = q.Count * p;
            if (!running) { if (now - first < Delay) return false; running = true; due = now; }
            if (held > Delay * 3 + 200) { line = q.Dequeue(); due = now; return true; }      // trop de lignes en attente (long arrêt du réseau) : montrées tout de suite
            if (now < due) return false;
            double k = held > Delay * 1.3 ? 0.9 : held < Delay * 0.6 ? 1.1 : 1; due = Math.Max(due + p * k, now - 2 * p); line = q.Dequeue(); return true;
        }
    }
}
