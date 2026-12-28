using System;
using System.Collections.Generic;
using System.Text;

namespace HamRadioLink.Journal
{
    // Ajout de contacts ADIF (fichier .adi, ou contact reçu en direct) dans un journal : les doublons (même indicatif, même heure, même bande) sont ignorés.
    // Un contact que la base refuse n'arrête pas les autres ; une base arrêtée arrête tout (l'erreur remonte) : on recommence plus tard, ce qui est déjà là est reconnu.
    public class AdifImport
    {
        public int Added, Dup, Bad, Read, Total; public readonly List<string> Why = new List<string>();      // Bad : contacts non enregistrés, Why : les premiers, avec la raison
        public Func<bool> Cancelled; public Action<AdifImport> Progress;

        // live : contact reçu en direct (FT8…) ; sans commentaire, il reprend le dernier commentaire écrit pour cet indicatif. Un fichier importé reste tel quel.
        public void Add(PeerLog log, List<Dictionary<string, string>> recs, bool live)
        {
            Total = recs.Count;
            foreach (Dictionary<string, string> r in recs)
            {
                if (Cancelled != null && Cancelled()) return;
                Read++; string call = "";
                try
                {
                    Qso q = Adif.ToQso(r, log); call = q.S("COL_CALL").Trim(); q["COL_CALL"] = call;
                    if (call.Length == 0) Refuse("?", Tr.T("indicatif absent"));
                    else if (!q.ContainsKey("COL_TIME_ON")) Refuse(call, Tr.T("date ou heure absente ou impossible"));
                    else if (log.Count("COL_CALL=" + MySqlClient.Quote(call) + " AND COL_TIME_ON=" + MySqlClient.Quote(q.S("COL_TIME_ON")) + (q.ContainsKey("COL_BAND") ? " AND COL_BAND=" + MySqlClient.Quote(q.S("COL_BAND")) : "")) > 0) Dup++;
                    else { Complete(log, q, live); log.Insert(q); Added++; }
                }
                catch (Exception ex) { if (!MySqlException.IsData(ex) && !(ex is FormatException || ex is ArgumentException || ex is OverflowException)) throw; Refuse(call, ex.Message); }
                if (Progress != null) Progress(this);
            }
        }
        void Refuse(string call, string why) { Bad++; if (Why.Count < 8) Why.Add(call + " : " + why); }
        // Ce que le fichier ne dit pas : indicatif de la station, pays, distance
        static void Complete(PeerLog log, Qso q, bool live)
        {
            string me = App.Cfg.Get("me.call", ""); if (!q.ContainsKey("COL_STATION_CALLSIGN") && me.Length > 0) q["COL_STATION_CALLSIGN"] = me;
            Country c = Countries.Find(q.S("COL_CALL")); if (c != null) { if (!q.ContainsKey("COL_COUNTRY")) q["COL_COUNTRY"] = c.Name; if (!q.ContainsKey("COL_DXCC")) q["COL_DXCC"] = c.Dxcc.ToString(); if (!q.ContainsKey("COL_CONT")) q["COL_CONT"] = c.Cont; }
            if (live && q.S("COL_COMMENT").Trim().Length == 0) { string lc = log.LastComment(q.S("COL_CALL")); if (lc.Length > 0) q["COL_COMMENT"] = lc; }
            Geo.FillDistance(q);
        }
        // Bilan en une phrase, suivi des premiers contacts refusés
        public string Report()
        {
            StringBuilder s = new StringBuilder(Added + Tr.T(" QSO importés, ") + Dup + Tr.T(" doublons ignorés"));
            if (Bad > 0) { s.Append(", " + Bad + Tr.T(" non enregistrés :")); foreach (string w in Why) s.Append("\r\n  " + w); if (Bad > Why.Count) s.Append("\r\n  …"); } else s.Append(".");
            return s.ToString();
        }

        public static void Run(PeerLog log, string file, Action<string> say, out int added, out int dup)
        {
            AdifImport a = File(log, file, say); added = a.Added; dup = a.Dup;
        }
        public static AdifImport File(PeerLog log, string file, Action<string> say)
        {
            string nm = System.IO.Path.GetFileName(file); AdifImport a = new AdifImport(); if (say != null) a.Progress = x => { if (x.Read % 500 == 0) say("  " + nm + " : " + x.Read + " / " + x.Total + " QSO"); };
            a.Add(log, Adif.Parse(Adif.ReadFile(file)), false); return a;
        }
        public static void Live(PeerLog log, string text, out int added, out int dup) { AdifImport a = new AdifImport(); a.Add(log, Adif.Parse(text), true); added = a.Added; dup = a.Dup; }
    }
}
