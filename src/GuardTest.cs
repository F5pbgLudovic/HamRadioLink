using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Essai automatique (HRL_ONLY=gardes) : protections de puissance et de ROS, étalonnages, retour de la puissance après un TUNE, volume du poste, souris sur la face. Poste simulé, temps fictif, aucun son.
    public static class GuardTest
    {
        // liaison vers le poste simulé : la puissance (RM5) et le ROS (RM6) lus sont ceux de l'essai ; elle peut perdre des ordres
        class Meters : ILink, IWrap
        {
            readonly VirtualLink l; public ILink Inner { get { return l; } } public YaesuSim Sim { get { return l.Sim; } } public volatile int Po, Swr, Drop; public string DropIs = "\0"; public event Action<string> Data;
            public Meters(RadioDef d) { l = new VirtualLink(d); l.Data += delegate(string s) { Action<string> h = Data; if (h != null) h(Regex.Replace(Regex.Replace(s, @"RM5\d{3}", "RM5" + Po.ToString("000")), @"RM6\d{3}", "RM6" + Swr.ToString("000"))); }; }
            public string Name { get { return l.Name; } } public int Baud { get { return l.Baud; } }
            public bool Open(out string err) { return l.Open(out err); }
            public void Close() { l.Close(); }
            public void Send(string s) { if (Drop > 0 && s.IndexOf(DropIs, StringComparison.Ordinal) >= 0) { Drop--; return; } l.Send(s); }
        }
        static Action<bool, string> Check; static Rig r; static Meters l; static Ctl pc; static int now;
        static bool Wait(Func<bool> f, int ms) { int t = Environment.TickCount; while (unchecked(Environment.TickCount - t) < ms) { try { if (f()) return true; } catch { } Thread.Sleep(10); } return f(); }
        static int V(string id) { int v; return int.TryParse(r.Get(id) ?? "", out v) ? v : int.MinValue; }
        static int Pwr { get { return V(pc.Id); } }
        static void Open(string key)
        {
            RadioDef d = Radios.ByKey(key); string err; l = new Meters(d); r = new Rig(); Check(r.Connect(d, l, out err), "gardes : connexion du poste simulé (" + err + ")"); Wait(delegate { return r.Connected && !r.Loading && r.Get("pwr") != null && r.Get("fa") != null; }, 9000); pc = RosGuard.PowerCtl(r);
            List<Rig> one = new List<Rig>(new Rig[] { r }); PmaxGuard.rigs = AmpGuard.rigs = RosGuard.rigs = delegate { return one; };
        }
        static void Key(bool on) { Ctl p = r.Def.Find("ptt"); r.Set(p, on ? p.OnSend : p.OffSend); Wait(delegate { return r.Tx == on; }, 4000); }
        // l'opérateur tourne RF Power
        static void Turn(int w) { r.Set(pc, w.ToString()); Wait(delegate { return l.Sim.Input("PC;") == "PC" + w.ToString("000") + ";"; }, 3000); }
        // un passage de la sécurité ; gain : watts émis par unité de RF Power (étalonnage de l'essai : lecture 2 = 1 W)
        static void Step(double gain, int ms) { l.Po = Math.Min(255, (int)Math.Round(gain * Pwr * 2)); Wait(delegate { return V("po") == l.Po; }, 3000); now = unchecked(now + ms); PmaxGuard.Tick(now); }
        static void Steps(int n, double gain, int ms) { for (int i = 0; i < n; i++) Step(gain, ms); }

        public static void Run(Action<bool, string> check, Action<string> info)
        {
            Check = check; bool silent0 = RosGuard.Silent, save0 = HW.NoSave; RosGuard.Silent = true; HW.NoSave = true;
            try { Pure(); Open("ftdx10"); Ft8(); Ros(); Tune(); Volume(); Mouse(); r.Disconnect(); OldClock(); Amp(); }
            finally { PmaxGuard.rigs = AmpGuard.rigs = RosGuard.rigs = null; RosGuard.Silent = silent0; HW.NoSave = save0; FreqPad.Fake = null; if (r != null) r.Disconnect(); }
            info("Gardes : puissance max, ROS, ampli, étalonnage du ROS, retour après TUNE, volume du poste, double-clic et souris perdue");
        }

        // ---- calculs sans poste
        static List<double[]> P(params double[] v) { List<double[]> q = new List<double[]>(); for (int i = 0; i < v.Length; i += 2) q.Add(new double[] { v[i], v[i + 1] }); return q; }
        static double Khz(string s, double max) { double k; return FreqPad.Read(s, max, out k) ? k : -1; }
        static void Pure()
        {
            Check(MeterCal.SwrPtsOk(P(77, 1.7)) && MeterCal.SwrPtsOk(P(48, 1.5, 80, 2, 120, 3)) && MeterCal.SwrPtsOk(P(10, 1.0, 120, 3)), "étalonnage du ROS : mesures correctes refusées");
            Check(!MeterCal.SwrPtsOk(P(30, 1.0)) && !MeterCal.SwrPtsOk(P(40, 3, 120, 1.5)) && !MeterCal.SwrPtsOk(P()), "étalonnage du ROS : mesures inutilisables acceptées");
            MeterCal.SavePoints("ftdx10", "swr", P(30, 1.0)); Check(MeterCal.SwrRatio("ftdx10", 255) >= 3 && MeterCal.SwrRatio("ftdx10", 120) >= 2.9, "ROS : un seul point à 1.0 enregistré, antenne débranchée lue " + MeterCal.SwrRatio("ftdx10", 255).ToString("0.0"));
            MeterCal.SavePoints("ftdx10", "swr", P(100, 2)); Check(Math.Abs(MeterCal.SwrRatio("ftdx10", 100) - 2) < 0.01 && MeterCal.SwrRatio("ftdx10", 200) > 3, "ROS : un point à 2.0, étalonnage non suivi"); MeterCal.SavePoints("ftdx10", "swr", P());
            Check(Khz("145.500", 470000) == 145500 && Khz("430.0", 470000) == 430000 && Khz("1296.2", 1300000) == 1296200, "saisie de fréquence : 145.500 n'est pas lu en MHz sur un poste VHF");
            Check(Khz("14.074", 60000) == 14074 && Khz("7074", 60000) == 7074 && Khz("7074.5", 60000) == 7074.5 && Khz("145.500", 60000) == 145.5 && Khz("475.5", 470000) == 475.5 && Khz("7074.5", 470000) == 7074.5, "saisie de fréquence : kHz et MHz confondus");
            Check(ScopeCtl.RefCmd(-125) == "27190012" + "50" + "01;" && ScopeCtl.RefCmd(100) == "27190010" + "00" + "00;" && ScopeCtl.RefCmd(-5) == "27190000" + "50" + "01;" && ScopeCtl.RefCmd(200) == "27190020" + "00" + "00;", "Icom : niveau de référence du spectre mal codé (" + ScopeCtl.RefCmd(-125) + ")");
            Rig off = new Rig(); off.Def = Radios.ByKey("ftdx10"); off.V["af"] = "80"; AfMute.Toggle(off, "af"); Check(!AfMute.Is(off, "af"), "volume : coupé alors que le poste n'est pas relié");
        }

        // ---- ajustement en FT8 / FT4 : ne remonte jamais au-dessus de ce que l'opérateur ou l'alerte ROS a choisi
        static void Ft8()
        {
            string k = "cal.ftdx10."; MeterCal.SavePoints("ftdx10", P(100, 50, 200, 100)); Cfg.SetBool(k + "pmaxft8", true); Cfg.SetInt(k + "pmaxft8w", 40); now = 1000000;
            Turn(50); r.ShowLocal("ft8", "1"); Key(true); Check(r.Tx && PmaxGuard.Ft8On(r), "FT8 : le poste simulé émet"); Steps(4, 1.3, 600); Check(Pwr <= 34, "FT8 : 65 W pour un maximum de 40, puissance laissée à " + Pwr);
            Steps(8, 1.0, 400); Check(Pwr >= 37 && Pwr <= 41, "FT8 : la puissance n'est pas remontée vers le maximum (" + Pwr + ")");
            Turn(20); Steps(8, 1.0, 400); Check(Pwr == 20, "FT8 : RF Power baissé à 20 par l'opérateur, remonté à " + Pwr);
            Turn(28); Steps(8, 1.0, 400); Check(Pwr == 28, "FT8 : RF Power mis à 28 par l'opérateur, changé en " + Pwr);
            Cfg.SetBool("ros.chute", true); Cfg.SetInt("ros.pct", 50); RosGuard.Test(r); int low = Pwr; Check(RosGuard.Alarming && low < 20, "FT8 : alerte ROS, puissance réduite (" + low + ")"); Steps(6, 1.0, 400); Check(Pwr == low, "FT8 : puissance remontée de " + low + " à " + Pwr + " pendant l'alerte ROS");
            l.Swr = 0; Wait(delegate { return V("swr") == 0; }, 3000); RosGuard.Tick(1000); RosGuard.Tick(1000 + RosGuard.ClearMs + 5); Check(!RosGuard.Alarming && Pwr == 28, "alerte ROS terminée : puissance rétablie (" + Pwr + ")"); Steps(4, 1.0, 400); Check(Pwr == 28, "FT8 : puissance changée après l'alerte ROS (" + Pwr + ")");
            Key(false); r.ShowLocal("ft8", "0"); Step(1.0, 400); Cfg.SetBool(k + "pmaxft8", false);
        }

        // ---- fin d'une alerte ROS : la puissance d'avant ne revient que si personne ne l'a changée entre-temps
        static void Ros()
        {
            Key(true); Turn(80); RosGuard.Notice = null; RosGuard.Test(r); int low = Pwr; Check(low < 50, "ROS : puissance réduite (" + low + ")"); Turn(10); RosGuard.Tick(1000); RosGuard.Tick(1000 + RosGuard.ClearMs + 5);
            Check(!RosGuard.Alarming && Pwr == 10, "ROS : puissance baissée à 10 par l'opérateur pendant l'alerte, remise à " + Pwr); Check((RosGuard.Notice ?? "").Contains("laissée"), "ROS : message de fin (" + RosGuard.Notice + ")"); Key(false); Cfg.SetBool("ros.chute", false); RosGuard.Notice = null;
        }

        // ---- puissance d'avant le TUNE : relue sur le poste, renvoyée si l'ordre s'est perdu
        static void Tune()
        {
            Turn(10); Cfg.Set("tune.pwrsave.ftdx10", "80"); l.DropIs = "PC080"; l.Drop = 1; TuneMic.RestorePower(r, pc, "80"); Check(Wait(delegate { return l.Drop == 0 && l.Sim.Input("PC;") == "PC080;"; }, 9000), "TUNE : ordre de retour de la puissance perdu, jamais renvoyé (" + l.Sim.Input("PC;") + ")");
            Check(Wait(delegate { return Cfg.Get("tune.pwrsave.ftdx10", "x") == ""; }, 9000), "TUNE : puissance revenue, origine toujours en attente");
            // liaison coupée aussitôt après : l'origine reste mémorisée tant que le poste ne l'a pas confirmée
            Cfg.Set("tune.pwrsave.ftdx10", "70"); l.DropIs = "PC070"; l.Drop = 1000; TuneMic.RestorePower(r, pc, "70"); Thread.Sleep(900); Check(Cfg.Get("tune.pwrsave.ftdx10", "") == "70", "TUNE : retour annoncé sans réponse du poste"); l.Drop = 0; Wait(delegate { return Cfg.Get("tune.pwrsave.ftdx10", "") == ""; }, 9000);
        }

        // ---- haut-parleur du poste coupé pendant l'écoute sur le PC : son volume revient avant la déconnexion, et n'est jamais relevé à zéro
        static void Volume()
        {
            Ctl af = r.Def.Find("af"); r.Set(af, "77"); Wait(delegate { return l.Sim.Input("AG0;") == "AG0077;"; }, 3000);
            Cfg.SetBool("rx.ftdx10.on", true); Cfg.SetBool("rx.ftdx10.coupe", true); Cfg.Set("rx.ftdx10.carte", "essai"); Cfg.Set("rx.ftdx10.afsave", ""); l.Sim.Input("AG0066;"); Check(Wait(delegate { return V("af") == 66; }, 9000), "écoute : volume du poste non relu avant sa coupure (" + V("af") + ")");
            Cfg.Set("rx.ftdx10.afsave", "66"); l.Sim.Input("AG0000;"); RxAudio.Leave(r); Check(Wait(delegate { return l.Sim.Input("AG0;") == "AG0066;"; }, 3000) && Cfg.Get("rx.ftdx10.afsave", "x") == "", "écoute : volume du poste non rétabli avant la déconnexion (" + l.Sim.Input("AG0;") + ")");
            Cfg.SetBool("rx.ftdx10.on", false); Cfg.SetBool("rx.ftdx10.coupe", false); Cfg.Set("rx.ftdx10.carte", "");
        }

        // ---- souris sur la face
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, IntPtr l);
        static long Fa { get { return long.Parse(Regex.Match(l.Sim.Input("FA;"), @"\d+").Value); } }
        static void Mouse()
        {
            Ctl fa = r.Def.Find("fa"), vs = r.Def.Find("vs"); if (vs != null) { r.Set(vs, "0"); Wait(delegate { return r.VsNow() == "0"; }, 3000); } r.Set(fa, "14074000"); Wait(delegate { return Fa == 14074000; }, 3000); Thread.Sleep(950);
            HFreq w = (HFreq)Make.For(fa); w.Rig = r; w.Size = new Size(460, 120); w.Sync(); double asked = 0; FreqPad.Fake = delegate(double k, double max) { asked = k; return null; };
            w.TestDouble(); Thread.Sleep(300); Check(w.Shown == 14074000 && Fa == 14074000 && asked == 14074, "double-clic sur la fréquence : réglée sur " + Fa + ", saisie ouverte sur " + asked);
            FreqPad.Fake = delegate(double k, double max) { return 7100.0; }; w.TestDouble(); Check(Wait(delegate { return Fa == 7100000; }, 3000), "double-clic puis saisie de 7100 : fréquence " + Fa);
            if (vs != null)
            {   // un clic d'hier sur un chiffre, puis un double-clic qui choisit d'abord ce VFO : la fréquence d'hier ne revient pas
                FreqPad.Fake = delegate(double k, double max) { return null; }; w.TestClick(); r.Set(fa, "3650000"); Wait(delegate { return Fa == 3650000; }, 3000); r.Set(vs, "1"); Wait(delegate { return r.VsNow() == "1"; }, 3000); Thread.Sleep(950); w.Sync(); w.TestDouble(); Thread.Sleep(300); Check(Fa == 3650000, "double-clic sur l'autre VFO : une ancienne fréquence est revenue (" + Fa + ")"); r.Set(vs, "0");
            }
            HDial dw = (HDial)Make.For(r.Def.Find("dial")); dw.Rig = r; dw.Size = new Size(200, 200); dw.Sync(); IntPtr h = dw.Handle; SendMessage(h, 0x0201, (IntPtr)1, (IntPtr)((195 << 16) | 5)); Check(dw.Arrow == -1, "molette : flèche de gauche appuyée");
            dw.Capture = false; Check(dw.Arrow == 0, "molette : souris prise par une autre fenêtre, la fréquence défile toujours"); dw.Dispose(); w.Dispose();
        }

        // ---- Windows allumé depuis plus de 25 jours : son compteur est négatif
        static void OldClock()
        {
            Open("ftdx10"); now = int.MinValue + 50000; Cfg.SetBool("cal.ftdx10.pmaxlim", true); MeterCal.SetPMax("ftdx10", 60); Key(true); Turn(80); Steps(3, 1.0, 100); Check(Pwr < 80, "compteur de Windows négatif : 80 W pour un maximum de 60, sécurité sans effet");
            Cfg.SetBool("cal.ftdx10.pmaxlim", false); MeterCal.SetPMax("ftdx10", 100); Key(false); Step(1.0, 100);
        }

        // ---- ampli : la puissance dépasse encore après la première baisse de moitié (ampli simulé : 462 W, quoi que fasse le poste)
        static void Amp()
        {
            AcomCfg.Scope("ftdx10", "FTdx10", delegate
            {
                string err; AcomCfg.Type = "ACOM500S"; AcomCfg.Com = AcomLink.SimName; AcomCfg.GuardOn = true; AcomCfg.PMax = 400; AcomLink a = AcomHub.EnsureLink(out err); Check(a != null, "ampli simulé (" + err + ")"); if (a == null) return;
                AcomSimPort sp = (AcomSimPort)a.Port; sp.AutoTx = false; sp.Mode = 6; sp.ForceTx = true; a.Connect(); Check(Wait(delegate { return a.Connected && a.State != null && a.State.ForwardPowerW > 400; }, 5000), "ampli simulé : 462 W annoncés");
                Key(true); Turn(80); int t = int.MinValue + 90000; AmpGuard.Tick(t); AmpGuard.Tick(t += 200); Check(Pwr == 40, "ampli : puissance ramenée à la moitié (" + Pwr + ")"); AmpGuard.Tick(t += 300); Check(Pwr == 40, "ampli : deuxième baisse trop tôt (" + Pwr + ")"); AmpGuard.Tick(t += 900); Check(Pwr == 20, "ampli : la puissance dépasse encore après la première baisse, laissée à " + Pwr);
                AcomCfg.PMax = 440; AmpGuard.Tick(t += 1100); AmpGuard.Tick(t += 700); Check(Pwr == 18, "ampli : léger dépassement après la baisse de moitié, puissance laissée à " + Pwr);
                Key(false); AmpGuard.Tick(t += 100); AcomCfg.GuardOn = false; AcomCfg.Type = "none"; a.Disconnect(); AcomHub.Link = null;
            });
        }
    }
}
