using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Un seul minuteur de surveillance (100 ms) pour les gardes (ROS, puissance, ampli) : au lieu de trois minuteurs distincts qui réveillent le processus chacun de son côté.
    public static class Beat
    {
        static Timer tm; static readonly List<Action> list = new List<Action>();
        public static void Add(Action a)
        {
            list.Add(a);
            if (tm == null) { tm = new Timer(); tm.Interval = 100; tm.Tick += delegate { for (int i = 0; i < list.Count; i++) { try { list[i](); } catch { } } }; tm.Start(); }
        }
    }
}
