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
    }
}
