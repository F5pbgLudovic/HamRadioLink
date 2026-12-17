using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Threading;

namespace HamRadioLink
{
    // 2.11 : mise à l'heure de l'ordinateur d'après l'horloge du FTX-1 (réglée par le module GPS FGPS-5 quand « GPS TIME SET » = AUTO), sans internet.
    // Lecture CAT : DT0; = date (yyyymmdd), DT1; = heure locale du poste (hhmmss). Précision : environ une seconde.
    public static class GpsTime
    {
        public static Func<Rig> Finder;                 // poste FTX-1 connecté (donné par la fenêtre principale)
        public static string Last = "Pas encore de synchronisation.";
        static long next; static int busy;              // prochaine échéance (Environment.TickCount64 n'existe pas partout : Stopwatch)
        static readonly Stopwatch clk = Stopwatch.StartNew();

        public static bool On { get { return Cfg.GetBool("gpstime.on", false); } set { Cfg.SetBool("gpstime.on", value); next = 0; } }
        public static int Minutes { get { return Math.Max(5, Math.Min(120, Cfg.GetInt("gpstime.min", 30))); } set { Cfg.SetInt("gpstime.min", Math.Max(5, Math.Min(120, value))); } }
        // décalage du poste par rapport à l'UTC, en dixièmes d'heure ; vide = même fuseau que l'ordinateur
        public static string Zone { get { return Cfg.Get("gpstime.zone", ""); } set { Cfg.Set("gpstime.zone", value ?? ""); } }

        // appelé toutes les 30 s par la fenêtre principale
        public static void Tick()
        {
            if (!On) return; long now = clk.ElapsedMilliseconds; if (now < next) return;
            Rig r = Finder != null ? Finder() : null; if (r == null) return;           // pas de FTX-1 connecté : on réessaie au prochain passage
            next = now + Minutes * 60000L; Start();
        }
        public static void Start() { if (Interlocked.Exchange(ref busy, 1) == 1) return; ThreadPool.QueueUserWorkItem(delegate { try { Last = Sync(); } catch (Exception e) { Last = "Erreur : " + e.Message; } finally { busy = 0; } }); }

        public static string Sync() { return Sync(true); }
        // test : lit l'horloge du poste et la compare à celle de l'ordinateur, sans rien modifier
        public static string Test() { return Sync(false); }
        static string Sync(bool apply)
        {
            Rig r = Finder != null ? Finder() : null;
            if (r == null) return Stamp("aucun FTX-1 connecté.");
            string d = r.AskPrefix("DT0;", "DT0", 1500), t = d == null ? null : r.AskPrefix("DT1;", "DT1", 1500); long t1 = clk.ElapsedMilliseconds;
            if (d == null || t == null) return Stamp("le poste ne répond pas à la lecture de la date et de l'heure.");
            DateTime day, hour;
            if (!DateTime.TryParseExact(Digits(d, 3), "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out day) || !DateTime.TryParseExact(Digits(t, 3), "HHmmss", CultureInfo.InvariantCulture, DateTimeStyles.None, out hour)) return Stamp("réponse du poste illisible (" + d.Trim() + " " + t.Trim() + ").");
            DateTime radio = day.Date + hour.TimeOfDay + TimeSpan.FromMilliseconds(500);     // l'horloge du poste affiche les secondes entières
            DateTime utc; string z = Zone;
            if (z.Length == 0) utc = DateTime.SpecifyKind(radio, DateTimeKind.Local).ToUniversalTime();
            else { int tenths; if (!int.TryParse(z, out tenths)) tenths = 0; utc = DateTime.SpecifyKind(radio - TimeSpan.FromMinutes(tenths * 6), DateTimeKind.Utc); }
            utc += TimeSpan.FromMilliseconds(clk.ElapsedMilliseconds - t1);
            double diff = (utc - DateTime.UtcNow).TotalSeconds;
            string head = "Poste : " + radio.AddMilliseconds(-500).ToString("yyyy-MM-dd HH:mm:ss") + (z.Length == 0 ? " (heure locale)" : "") + " ; ordinateur (UTC) : " + DateTime.UtcNow.ToString("HH:mm:ss") + " ; écart " + diff.ToString("+0.0;-0.0;0.0", CultureInfo.InvariantCulture) + " s. ";
            if (!apply) return Stamp("TEST RÉUSSI. " + head + (CanSet() ? "Windows autorise le changement d'heure." : "ATTENTION : Windows refusera de changer l'heure, lancez HamRadioLink en administrateur."));
            if (Math.Abs(diff) < 0.6) return Stamp("horloge déjà à l'heure (écart " + diff.ToString("0.0", CultureInfo.InvariantCulture) + " s).");
            string err = SetUtc(utc);
            return Stamp(err == null ? "horloge corrigée de " + diff.ToString("+0.0;-0.0", CultureInfo.InvariantCulture) + " s." : err);
        }
        static string Stamp(string s) { return DateTime.Now.ToString("HH:mm:ss") + " — " + s; }
        static string Digits(string s, int from) { System.Text.StringBuilder b = new System.Text.StringBuilder(); for (int i = from; i < s.Length; i++) if (s[i] >= '0' && s[i] <= '9') b.Append(s[i]); else if (s[i] == ';') break; return b.ToString(); }

        [StructLayout(LayoutKind.Sequential)] struct ST { public ushort Y, Mo, Dw, D, H, Mi, S, Ms; }
        [StructLayout(LayoutKind.Sequential)] struct LUID { public uint Lo; public int Hi; }
        [StructLayout(LayoutKind.Sequential)] struct TP { public uint Count; public LUID Luid; public uint Attr; }
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool SetSystemTime(ref ST t);
        [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
        [DllImport("advapi32.dll", SetLastError = true)] static extern bool OpenProcessToken(IntPtr p, uint acc, out IntPtr tok);
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool LookupPrivilegeValue(string sys, string name, out LUID l);
        [DllImport("advapi32.dll", SetLastError = true)] static extern bool AdjustTokenPrivileges(IntPtr tok, bool all, ref TP n, int len, IntPtr prev, IntPtr plen);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);

        static bool CanSet() { return EnablePriv(); }
        static bool EnablePriv()
        {
            IntPtr tok; bool ok = false; if (OpenProcessToken(GetCurrentProcess(), 0x20 | 0x8, out tok))
            {
                try { TP tp = new TP(); tp.Count = 1; tp.Attr = 2; if (LookupPrivilegeValue(null, "SeSystemtimePrivilege", out tp.Luid)) { AdjustTokenPrivileges(tok, false, ref tp, 0, IntPtr.Zero, IntPtr.Zero); ok = Marshal.GetLastWin32Error() == 0; } }
                finally { CloseHandle(tok); }
            }
            return ok;
        }
        static string SetUtc(DateTime u)
        {
            EnablePriv();
            ST t = new ST(); t.Y = (ushort)u.Year; t.Mo = (ushort)u.Month; t.D = (ushort)u.Day; t.H = (ushort)u.Hour; t.Mi = (ushort)u.Minute; t.S = (ushort)u.Second; t.Ms = (ushort)u.Millisecond;
            if (SetSystemTime(ref t)) return null;
            return Marshal.GetLastWin32Error() == 1314 ? "Windows refuse de changer l'heure : lancez HamRadioLink « en tant qu'administrateur »." : "Windows refuse de changer l'heure (erreur " + Marshal.GetLastWin32Error() + ").";
        }
    }
}
