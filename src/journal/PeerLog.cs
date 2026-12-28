using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace HamRadioLink.Journal
{
    // Un QSO = une ligne de la table du journal (colonnes COL_*). Valeur null = NULL en base.
    public class Qso : Dictionary<string, string>
    {
        public Qso() { }
        public Qso(int n) : base(n) { }      // n colonnes prévues : une fiche entière tient alors dans un tiers de mémoire en moins
        public string Get(string col) { string v; return TryGetValue(col, out v) ? v : null; }
        public string S(string col) { return Get(col) ?? ""; }
        public int Id { get { int i; return int.TryParse(S("COL_PRIMARY_KEY"), out i) ? i : 0; } }
    }

    public class ColInfo { public string Name, Type, Collation; public bool Numeric; public bool DateTime; }

    // Accès au journal de l'autre logiciel (MariaDB), table table_hrd_contacts_v01, SANS modifier sa structure.
    public class PeerLog
    {
        public const string Table = "table_hrd_contacts_v01";
        public readonly MySqlClient Db;
        public readonly List<ColInfo> Cols = new List<ColInfo>();
        readonly HashSet<string> names = new HashSet<string>();
        public readonly string Schema;

        public PeerLog(MySqlClient db, string schema)
        {
            Db = db; Schema = schema;
            MySqlResult r = db.Query("SHOW FULL COLUMNS FROM " + TableRef());
            foreach (string[] row in r.Rows)
            {
                string t = row[1].ToLowerInvariant();
                Cols.Add(new ColInfo { Name = row[0], Type = t, Collation = (row[2] ?? "").ToLowerInvariant(),
                    Numeric = t.StartsWith("int") || t.StartsWith("double") || t.StartsWith("float") || t.StartsWith("bigint") || t.StartsWith("decimal") || t.StartsWith("smallint") || t.StartsWith("tinyint"),
                    DateTime = t.StartsWith("datetime") || t.StartsWith("timestamp") || t == "date" });
                names.Add(row[0]);
            }
            if (!names.Contains("COL_PRIMARY_KEY")) throw new Exception(Tr.T("Cette table n'est pas un journal reconnu (COL_PRIMARY_KEY absent)."));
        }

        public string TableRef() { return MySqlClient.Ident(Schema) + "." + MySqlClient.Ident(Table); }
        public bool Has(string col) { return names.Contains(col); }
        public ColInfo Col(string name) { foreach (ColInfo c in Cols) if (c.Name == name) return c; return null; }

        public long Count(string where)
        {
            string s = Db.Scalar("SELECT COUNT(*) FROM " + TableRef() + (string.IsNullOrEmpty(where) ? "" : " WHERE " + where));
            long n; return long.TryParse(s, out n) ? n : 0;
        }

        // Même journal (serveur, port et base) que « o » ?
        public bool Same(PeerLog o) { return o != null && (ReferenceEquals(this, o) || (Schema == o.Schema && Db.Host == o.Db.Host && Db.Port == o.Db.Port)); }

        // Lecture par pages : à date égale, le numéro du contact départage toujours (sinon un contact peut sortir deux fois et un autre manquer).
        static string Order(string o)
        {
            if (string.IsNullOrEmpty(o)) return "COL_TIME_ON DESC, COL_PRIMARY_KEY DESC";
            return o.IndexOf("COL_PRIMARY_KEY", StringComparison.Ordinal) >= 0 ? o : o + ", COL_PRIMARY_KEY" + (o.TrimEnd().EndsWith("DESC", StringComparison.Ordinal) ? " DESC" : " ASC");
        }

        // Tous les contacts d'un filtre, par paquets, dans l'ordre demandé : les numéros d'abord, puis les fiches (rapide même sur un très gros journal, rien n'est lu deux fois)
        public IEnumerable<List<Qso>> Pages(string where, string orderBy, int size, Action<int> count)
        {
            List<string[]> ids = Db.Query("SELECT COL_PRIMARY_KEY FROM " + TableRef() + (string.IsNullOrEmpty(where) ? "" : " WHERE " + where) + " ORDER BY " + Order(orderBy)).Rows; if (count != null) count(ids.Count);
            for (int i = 0; i < ids.Count; i += size)
            {
                List<string> l = new List<string>(); for (int j = i; j < Math.Min(i + size, ids.Count); j++) l.Add(ids[j][0]);
                Dictionary<int, Qso> got = new Dictionary<int, Qso>(); foreach (Qso q in Fetch("COL_PRIMARY_KEY IN (" + string.Join(",", l.ToArray()) + ")", "COL_PRIMARY_KEY", 0, size)) got[q.Id] = q;
                List<Qso> page = new List<Qso>(); foreach (string s in l) { Qso q; if (got.TryGetValue(int.Parse(s), out q)) page.Add(q); }
                yield return page;
            }
        }

        public List<Qso> Fetch(string where, string orderBy, int offset, int limit)
        {
            string sql = "SELECT * FROM " + TableRef() + (string.IsNullOrEmpty(where) ? "" : " WHERE " + where)
                + " ORDER BY " + Order(orderBy)
                + " LIMIT " + limit + " OFFSET " + offset;
            MySqlResult r = Db.Query(sql);
            List<Qso> list = new List<Qso>(r.Rows.Count);
            foreach (string[] row in r.Rows)
            {
                Qso q = new Qso(r.Columns.Length);
                for (int i = 0; i < r.Columns.Length; i++) q[r.Columns[i]] = row[i];
                list.Add(q);
            }
            return list;
        }

        public Qso Get(int id)
        {
            List<Qso> l = Fetch("COL_PRIMARY_KEY=" + id, null, 0, 1);
            return l.Count > 0 ? l[0] : null;
        }

        // Valeurs par défaut comme l'autre logiciel : champs numériques à 0, QSL à N, QSO complet à Y.
        public void ApplyDefaults(Qso q)
        {
            foreach (ColInfo c in Cols)
                if (c.Numeric && c.Name != "COL_PRIMARY_KEY" && !q.ContainsKey(c.Name)) q[c.Name] = "0";
            string[] n = { "COL_QSL_RCVD", "COL_QSL_SENT", "COL_LOTW_QSL_RCVD", "COL_LOTW_QSL_SENT", "COL_EQSL_QSL_RCVD", "COL_EQSL_QSL_SENT" };
            foreach (string k in n) if (Has(k) && !q.ContainsKey(k)) q[k] = "N";
            if (Has("COL_QSO_COMPLETE") && !q.ContainsKey("COL_QSO_COMPLETE")) q["COL_QSO_COMPLETE"] = "Y";
            // l'autre logiciel écrit toujours un numéro DXCC (0 si inconnu) ; les autres textes restent NULL
            if (Has("COL_DXCC") && string.IsNullOrEmpty(q.Get("COL_DXCC"))) q["COL_DXCC"] = "0";
        }

        // Position écrite à la façon ADIF (« N047 15.000 ») -> degrés (47.25 ; Sud et Ouest négatifs)
        static bool LatLon(string v, out double d)
        {
            d = 0; System.Text.RegularExpressions.Match m = System.Text.RegularExpressions.Regex.Match(v.Trim().ToUpperInvariant().Replace(',', '.'), @"^([NSEW])\s*(\d{1,3})(?:\s+(\d{1,2}(?:\.\d+)?))?$"); if (!m.Success) return false;
            d = int.Parse(m.Groups[2].Value) + (m.Groups[3].Success ? double.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture) / 60 : 0); if (m.Groups[1].Value == "S" || m.Groups[1].Value == "W") d = -d; return true;
        }

        // Caractères que la colonne ne sait pas garder (émoticône dans une colonne « utf8 », japonais dans une colonne « latin1 ») : « ? » à leur place, plutôt qu'un contact refusé
        static readonly Encoding Latin = Encoding.GetEncoding(1252, new EncoderReplacementFallback("?"), new DecoderReplacementFallback("?"));
        static string Fit(ColInfo c, string v)
        {
            if (c == null || c.Collation.Length == 0 || c.Collation.StartsWith("utf8mb4", StringComparison.Ordinal)) return v;
            if (c.Collation.StartsWith("latin1", StringComparison.Ordinal)) return Latin.GetString(Latin.GetBytes(v));
            return c.Collation.StartsWith("utf8", StringComparison.Ordinal) ? System.Text.RegularExpressions.Regex.Replace(v, "[\uD800-\uDBFF][\uDC00-\uDFFF]?|[\uDC00-\uDFFF]", "?") : v;
        }

        string ValueSql(string col, string v)
        {
            ColInfo c = Col(col);
            if (v == null) return "NULL";
            if (c != null && c.Numeric)
            {
                double d;
                if (v.Length == 0) return c.Name == "COL_PRIMARY_KEY" ? "NULL" : "0";
                if (double.TryParse(v.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out d) && !double.IsNaN(d) && !double.IsInfinity(d))
                    return d.ToString("R", CultureInfo.InvariantCulture);
                if ((c.Name.EndsWith("_LAT", StringComparison.Ordinal) || c.Name.EndsWith("_LON", StringComparison.Ordinal)) && LatLon(v, out d)) return d.ToString("R", CultureInfo.InvariantCulture);
                return "0";
            }
            if (c != null && c.DateTime && v.Length == 0) return "NULL"; v = Fit(c, v);
            // texte trop long pour la colonne varchar(n)/char(n) (ex. credit_granted de 87 caracteres) : on coupe au lieu de refuser le QSO
            if (c != null && c.Type.EndsWith(")") && (c.Type.StartsWith("varchar(") || c.Type.StartsWith("char(")))
            {
                int a = c.Type.IndexOf('('), n;
                if (int.TryParse(c.Type.Substring(a + 1, c.Type.Length - a - 2), out n) && v.Length > n) v = v.Substring(0, n);
            }
            return MySqlClient.Quote(v);
        }

        public int Insert(Qso q)
        {
            ApplyDefaults(q);
            List<string> cols = new List<string>(), vals = new List<string>();
            foreach (KeyValuePair<string, string> kv in q)
            {
                if (kv.Key == "COL_PRIMARY_KEY" || !Has(kv.Key)) continue;
                cols.Add(MySqlClient.Ident(kv.Key)); vals.Add(ValueSql(kv.Key, kv.Value));
            }
            MySqlResult r = Db.Query("INSERT INTO " + TableRef() + " (" + string.Join(",", cols) + Tr.T(") VALUES (") + string.Join(",", vals) + ")");
            return (int)r.InsertId;
        }

        // Remet une ligne supprimée avec son numéro d'origine (annuler une suppression)
        public void Restore(Qso q)
        {
            List<string> cols = new List<string>(), vals = new List<string>();
            foreach (KeyValuePair<string, string> kv in q) { if (!Has(kv.Key)) continue; cols.Add(MySqlClient.Ident(kv.Key)); vals.Add(kv.Key == "COL_PRIMARY_KEY" ? kv.Value : ValueSql(kv.Key, kv.Value)); }
            Db.Query("INSERT INTO " + TableRef() + " (" + string.Join(",", cols) + Tr.T(") VALUES (") + string.Join(",", vals) + ")");
        }

        public void Update(int id, Qso changes)
        {
            List<string> sets = new List<string>();
            foreach (KeyValuePair<string, string> kv in changes)
            {
                if (kv.Key == "COL_PRIMARY_KEY" || !Has(kv.Key)) continue;
                sets.Add(MySqlClient.Ident(kv.Key) + "=" + ValueSql(kv.Key, kv.Value));
            }
            if (sets.Count == 0) return;
            Db.Exec("UPDATE " + TableRef() + " SET " + string.Join(",", sets) + " WHERE COL_PRIMARY_KEY=" + id);
        }

        public void Delete(IEnumerable<int> ids)
        {
            List<string> l = new List<string>(); foreach (int i in ids) l.Add(i.ToString());
            if (l.Count > 0) Db.Exec("DELETE FROM " + TableRef() + " WHERE COL_PRIMARY_KEY IN (" + string.Join(",", l) + ")");
        }

        // Indicatifs commençant par ce texte : le dernier contact de chacun, du plus récent au plus ancien (l'index sur COL_CALL suffit : quelques millisecondes)
        public List<Qso> CallsLike(string start, int limit)
        {
            string[] cols = { "COL_PRIMARY_KEY", "COL_CALL", "COL_TIME_ON", "COL_MODE", "COL_RST_SENT", "COL_RST_RCVD", "COL_BAND", "COL_FREQ", "COL_NAME", "COL_COUNTRY", "COL_COMMENT" };
            string like = MySqlClient.Quote(start.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%");
            // deux lectures simples plutôt qu'une jointure : MariaDB prend toujours l'index COL_CALL (jointure mesurée à 0,7 s sur une base sans statistiques)
            Dictionary<string, string> last = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); List<string> l = new List<string>();
            foreach (string[] row in Db.Query("SELECT COL_CALL, MAX(COL_TIME_ON) t FROM " + TableRef() + " WHERE COL_CALL LIKE " + like + " GROUP BY COL_CALL ORDER BY t DESC LIMIT " + limit).Rows) { last[row[0]] = row[1]; l.Add(MySqlClient.Quote(row[0])); }
            List<Qso> list = new List<Qso>(); if (l.Count == 0) return list;
            MySqlResult r = Db.Query("SELECT " + string.Join(",", cols) + " FROM " + TableRef() + " WHERE COL_CALL IN (" + string.Join(",", l.ToArray()) + ")");
            foreach (string[] row in r.Rows) { string t; if (!last.TryGetValue(row[1], out t) || t != row[2]) continue; last.Remove(row[1]); Qso q = new Qso(); for (int i = 0; i < cols.Length; i++) q[cols[i]] = row[i]; list.Add(q); }
            list.Sort((a, b) => string.CompareOrdinal(b.S("COL_TIME_ON"), a.S("COL_TIME_ON"))); return list;
        }

        // Dernier commentaire écrit pour cet indicatif (et ses variantes /P, /M...) : on remonte dans le temps jusqu'au premier contact qui en contient un ; "" si aucun
        public string LastComment(string call)
        {
            string b = QsoForm.BaseCall(call);
            return Db.Scalar("SELECT COL_COMMENT FROM " + TableRef() + " WHERE (COL_CALL=" + MySqlClient.Quote(b) + " OR COL_CALL LIKE " + MySqlClient.Quote(b + "/%") + ") AND TRIM(COL_COMMENT)<>'' ORDER BY COL_TIME_ON DESC, COL_PRIMARY_KEY DESC LIMIT 1") ?? "";
        }

        // Recherche rapide : indicatif, nom, QTH, pays, commentaire
        public static string QuickWhere(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return "";
            string t = text.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
            string like = MySqlClient.Quote("%" + t + "%");
            string pre = MySqlClient.Quote(t + "%");
            return Tr.T("(COL_CALL LIKE ") + pre + " OR COL_NAME LIKE " + like + " OR COL_QTH LIKE " + like + " OR COL_COUNTRY LIKE " + like + " OR COL_COMMENT LIKE " + like + " OR COL_GRIDSQUARE LIKE " + pre + ")";
        }

        public List<string> Distinct(string col)
        {
            List<string> l = new List<string>();
            foreach (string[] r in Db.Query("SELECT DISTINCT " + MySqlClient.Ident(col) + " FROM " + TableRef() + " WHERE " + MySqlClient.Ident(col) + " IS NOT NULL AND " + MySqlClient.Ident(col) + "<>'' ORDER BY 1").Rows) l.Add(r[0]);
            return l;
        }
    }
}
