using System;
using System.Collections.Generic;
using System.Threading;

namespace HamRadioLink
{
    // Essai des « Paramètres auto USB/LSB » sur le poste virtuel (HRL_ONLY=autossb) : passage en USB, nouveau clic sur USB, changement de bande, même bande, mode CW, cases décochées
    public static class AutoSsbTest
    {
        static bool Wait(Func<bool> f, int ms) { int t = 0; while (t < ms) { if (f()) return true; Thread.Sleep(50); t += 50; } return f(); }
        static string Code(Rig r, string label) { foreach (Item it in r.Def.Find("md0").AllItems) if (it.Label == label) return it.Code; return null; }
        public static void Run(Action<bool, string> check)
        {
            string err; RadioDef d = Radios.ByKey("ft2000"); d.LoadUser(); Rig.NoGate = true; Rig.AutoDelay = 150;
            foreach (string id in AutoSsb.Ids) check(AutoSsb.Has(d, id), "Auto USB/LSB : le FT-2000 possède « " + id + " »");
            foreach (string id in AutoSsb.Ids) Cfg.SetBool(AutoSsb.Key(d, id), true);
            List<Item> bp = AutoSsb.BpfItems(d); check(bp.Count == 5, "Auto USB/LSB : 5 bandes passantes proposées (" + bp.Count + ")");
            Cfg.Set(AutoSsb.Key(d, "bpfv"), "3");   // 300-2700
            VirtualLink vl = new VirtualLink(d); Rig rig = new Rig(); check(rig.Connect(d, vl, out err), "Auto USB/LSB : connexion virtuelle");
            Wait(delegate { return rig.Get("fa") != null && rig.Get("md0") != null && rig.Get("dnr") != null; }, 9000);
            Ctl md = d.Find("md0"), dnr = d.Find("dnr"), cont = d.Find("cont"), dnf = d.Find("dnf"), fa = d.Find("fa");
            string cw = Code(rig, "CW"), usb = Code(rig, "USB"), lsb = Code(rig, "LSB");
            rig.Set(md, cw); Wait(delegate { return rig.Get("md0") == cw; }, 4000); Thread.Sleep(900);
            check(rig.AutoRuns == 0 && !rig.IsOn(dnr), "Auto USB/LSB : en CW rien n'est appliqué");
            // 1) passage en USB
            rig.Set(md, usb); check(Wait(delegate { return rig.AutoRuns == 1; }, 4000), "Auto USB/LSB : passage en USB = une application");
            check(Wait(delegate { return rig.IsOn(dnr) && rig.IsOn(cont) && rig.IsOn(dnf) && rig.Get("proc") == "1" && rig.Get("txbpf") == "3"; }, 9000),
                "Auto USB/LSB : DNR, CONT, DNF, COMP + MIC EQ (PR1) et TX BPF 300-2700 en place (dnr=" + rig.Get("dnr") + " cont=" + rig.Get("cont") + " dnf=" + rig.Get("dnf") + " proc=" + rig.Get("proc") + " bpf=" + rig.Get("txbpf") + ")");
            Thread.Sleep(2500);
            // 2) nouveau clic sur USB alors que le poste y est déjà
            rig.Set(dnr, dnr.OffSend); Wait(delegate { return !rig.IsOn(dnr); }, 3000); Thread.Sleep(2800);
            rig.Set(md, usb); check(Wait(delegate { return rig.AutoRuns == 2; }, 4000), "Auto USB/LSB : nouveau clic sur USB (déjà en USB) = une application");
            check(Wait(delegate { return rig.IsOn(dnr); }, 9000), "Auto USB/LSB : DNR remis après le nouveau clic");
            Thread.Sleep(2500);
            // 3) changement de bande (20 m -> 40 m) en USB
            rig.Set(dnr, dnr.OffSend); Wait(delegate { return !rig.IsOn(dnr); }, 3000); Thread.Sleep(2800);
            long f0 = rig.GetL("fa"); rig.Set(fa, "7074000");
            check(Wait(delegate { return rig.AutoRuns == 3; }, 6000), "Auto USB/LSB : changement de bande = une application (fa " + f0 + " -> " + rig.Get("fa") + ")");
            check(Wait(delegate { return rig.IsOn(dnr); }, 9000), "Auto USB/LSB : DNR remis après le changement de bande");
            Thread.Sleep(2500);
            // 4) même bande : rien
            rig.Set(fa, "7100000"); Thread.Sleep(2500); check(rig.AutoRuns == 3, "Auto USB/LSB : dans la même bande rien n'est refait (" + rig.AutoRuns + ")");
            // 5) CW puis LSB
            rig.Set(md, cw); Wait(delegate { return rig.Get("md0") == cw; }, 4000); Thread.Sleep(1500); check(rig.AutoRuns == 3, "Auto USB/LSB : passage en CW = rien");
            rig.Set(md, lsb); check(Wait(delegate { return rig.AutoRuns == 4; }, 4000), "Auto USB/LSB : passage en LSB = une application");
            Thread.Sleep(3000);
            // 6) FT8/FT4 enclenché : rien (ses réglages priment)
            // 7) cases décochées : plus rien
            foreach (string id in AutoSsb.Ids) Cfg.SetBool(AutoSsb.Key(d, id), false);
            rig.Set(md, usb); Thread.Sleep(2000); check(rig.AutoRuns == 4, "Auto USB/LSB : cases décochées = aucune application (" + rig.AutoRuns + ")");
            rig.Disconnect(); Rig.AutoDelay = 700;
        }
    }
}
