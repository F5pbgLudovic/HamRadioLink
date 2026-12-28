using System;
using System.Net.Sockets;
using System.Runtime.InteropServices;

namespace HamRadioLink
{
    // Les sockets .NET Framework sont héritables : un processus fils (script de mise à jour, moteur du journal…) garde alors le port ouvert
    // même après la fermeture du programme (« Une seule utilisation de chaque adresse de socket »). On les rend non héritables.
    public static class NetUtil
    {
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool SetHandleInformation(IntPtr h, uint mask, uint flags);
        public static void NoInherit(Socket s) { try { if (s != null) SetHandleInformation(s.Handle, 1, 0); } catch { } }
        public static TcpListener StartNoInherit(TcpListener l) { l.Start(); NoInherit(l.Server); return l; }
        // Réglages d'une connexion acceptée : pas de regroupement des petits messages, écriture limitée dans le temps (un logiciel qui ne lit plus ne bloque personne),
        // et une vérification de présence toutes les secondes après 5 s de silence : un PC ou un téléphone qui disparaît (réseau coupé, plantage) est vu en une quinzaine de secondes au lieu de deux heures.
        public static void Client(TcpClient c, int sendTimeoutMs) { c.NoDelay = true; c.SendTimeout = sendTimeoutMs; NoInherit(c.Client); KeepAlive(c.Client, 5000, 1000); }
        public static void KeepAlive(Socket s, int idleMs, int everyMs)
        {
            try { byte[] v = new byte[12]; BitConverter.GetBytes((uint)1).CopyTo(v, 0); BitConverter.GetBytes((uint)idleMs).CopyTo(v, 4); BitConverter.GetBytes((uint)everyMs).CopyTo(v, 8); s.IOControl(IOControlCode.KeepAliveValues, v, null); } catch { }
        }
        // Première donnée reçue = requête d'un navigateur : une page web ne doit pas pouvoir commander le poste par un port ouvert sur ce PC
        static readonly System.Text.RegularExpressions.Regex http = new System.Text.RegularExpressions.Regex(@"^(GET|POST|PUT|HEAD|OPTIONS|DELETE|PATCH|CONNECT|TRACE) \S* ?");
        public static bool LooksHttp(string s) { return s != null && http.IsMatch(s); }
        // Origine annoncée par un navigateur (WebSocket) : une page web ouverte sur ce PC ne doit pas pouvoir commander le poste. Un logiciel n'envoie pas cet en-tête, ou y met l'adresse du serveur ; une page de ce PC ou du réseau local est acceptée.
        public static bool Foreign(string origin, string host)
        {
            Uri u; if (string.IsNullOrEmpty(origin) || !Uri.TryCreate(origin, UriKind.Absolute, out u) || (u.Scheme != "http" && u.Scheme != "https")) return false;
            if (u.IsLoopback || (host != null && host.Equals(u.Authority, StringComparison.OrdinalIgnoreCase))) return false;
            System.Net.IPAddress ip; if (System.Net.IPAddress.TryParse(u.DnsSafeHost, out ip)) { byte[] b = ip.GetAddressBytes(); return b.Length != 4 || !(b[0] == 10 || (b[0] == 192 && b[1] == 168) || (b[0] == 172 && b[1] >= 16 && b[1] < 32) || (b[0] == 169 && b[1] == 254)); }
            return u.Host.IndexOf('.') >= 0;
        }
    }
}
