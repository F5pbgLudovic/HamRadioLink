using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace HamRadioLink.IC7760
{
    // Touche MIC SET, zone Émission (2.54) : d'où vient la modulation hors mode DATA (menu du poste : SET > Connectors > MOD Input > DATA OFF MOD, commande 1A 05 01 29).
    public partial class MainForm
    {
        Btn bMicSet;
        static readonly long[] MicMain = { 0, 1, 2, 3, 9 };      // MIC, USB, LINE-IN, ACC, LAN ; de 4 à 8, les mélanges du poste : MIC avec une ou deux autres entrées
        static readonly Rectangle MicPlace = new Rectangle(252, 191, 154, 28);

        // à appeler en dernier pour la zone : les dispositions enregistrées désignent les éléments par leur rang
        void BuildMicSet(Group g)
        {
            bMicSet = Mini(g, "", MicPlace.X, MicPlace.Y, MicPlace.Width); bMicSet.NavLabel = "entrée micro"; bMicSet.NavSaid = delegate { return MicSaid(rig.MicSet); };
            bMicSet.NavStep = delegate(int d) { int v = rig.MicSet, i = v < 0 ? -1 : NavNear(MicMain, MicMain.Length, v, d); if (i >= 0) SetMic((int)MicMain[i]); };
            bMicSet.Click += delegate { HamRadioLink.RemoteSrv.Popup(MicMenu(), bMicSet, new Point(0, bMicSet.Height)); };
            links.Add(ShowMic); ShowMic();
        }
        void SetMic(int v) { rig.Write(0, Rig.ModKeys[0], v); ShowMic(); }
        // « MIC SET : LAN », « MIC SET : MIC+LINE+ACC » ; « ? » tant que le poste n'a pas répondu
        void ShowMic() { int v = rig.MicSet; bMicSet.Set(false, "MIC SET : " + (v < 0 ? "?" : v > 3 && v < 9 ? Rig.ModNames[v].Replace(" ", "").Replace("-IN", "") : Rig.ModNames[v])); }
        static string MicSaid(int v)
        {
            return v < 0 ? null : string.Join(", ", Array.ConvertAll(Rig.ModNames[v].Split(new string[] { " + " }, StringSplitOptions.None), delegate(string s) { return s == "MIC" ? "micro du poste" : s == "LINE-IN" ? "entrée ligne" : s == "USB" ? "U S B" : s == "ACC" ? "A C C" : "L A N"; }));
        }
        ContextMenuStrip MicMenu()
        {
            ContextMenuStrip m = new ContextMenuStrip(); m.BackColor = T.Panel2; m.ForeColor = T.Text; ToolStripMenuItem t = new ToolStripMenuItem("Source du micro (DATA OFF MOD du poste)"); t.Enabled = false; m.Items.Add(t); int cur = rig.MicSet;
            foreach (int i in new int[] { -1, 0, 1, 2, 3, 9, -1, 4, 5, 6, 7, 8 })
            {
                if (i < 0) { m.Items.Add(new ToolStripSeparator()); continue; }
                int v = i; ToolStripMenuItem it = new ToolStripMenuItem(Rig.ModNames[v]); it.Checked = v == cur; it.Click += delegate { SetMic(v); }; m.Items.Add(it);
            }
            return m;
        }

        // Disposition enregistrée avant la touche MIC SET (2.53 et avant). Zone Émission laissée d'origine : elle prend sa nouvelle disposition d'origine ; sinon rien n'y bouge et la touche va où il reste de la place.
        static Rectangle Before254(Rectangle b) { return b.Y == 98 ? new Rectangle(b.X, 100, b.Width, b.Height) : b.Y == 129 ? new Rectangle(b.X, 132, b.Width, b.Height) : b.Y == 160 ? new Rectangle(b.X, 168, b.Width, b.Height) : b.Y == 197 ? new Rectangle(8, 202, 300, 16) : b; }
        void FitMicSet(Dictionary<Control, Rectangle> nb, Dictionary<Control, string> np)
        {
            Control g = bMicSet.Parent; string at = PathOf(g); Rectangle b, old = nb.TryGetValue(g, out b) ? b : snaps[g].B; bool same = old.Size == snaps[g].B.Size && !np.ContainsValue(at);
            foreach (Control c in g.Controls) if (c != bMicSet && (np.ContainsKey(c) || !nb.TryGetValue(c, out b) || b != Before254(snaps[c].B))) same = false;
            if (same) { foreach (Control c in g.Controls) nb.Remove(c); return; }
            foreach (Control c in g.Controls) if (c is Label && nb.TryGetValue(c, out b) && b == Before254(snaps[c].B)) nb[c] = new Rectangle(b.X, b.Y, snaps[c].B.Width, b.Height);      // l'étiquette des préréglages occupait une largeur vide
            List<Rectangle> busy = new List<Rectangle>(); foreach (KeyValuePair<Control, Rectangle> kv in nb) { string p; if (np.TryGetValue(kv.Key, out p) ? p == at : kv.Key.Parent == g) busy.Add(kv.Value); }
            foreach (int w in new int[] { MicPlace.Width, 120 }) foreach (int h in new int[] { MicPlace.Height, 24, 22 })
                for (int y = old.Height - 3 - h; y >= 20; y--) for (int x = old.Width - 4 - w; x >= 4; x--) { Rectangle r = new Rectangle(x, y, w, h); if (!busy.Exists(delegate(Rectangle q) { return q.IntersectsWith(r); })) { nb[bMicSet] = r; return; } }
        }
    }
}
