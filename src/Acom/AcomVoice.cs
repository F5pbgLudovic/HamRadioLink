using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace HamRadioLink
{
    // Voix (2.48) : l'ampli de chaque poste se raconte dans tout le programme, et plus seulement dans sa fenêtre : connexion, marche et attente, extinction, défaut, protection, liaison perdue.
    // Comme pour le poste (VoiceWatch), la voix ne fait que lire ce que la liaison a déjà reçu : rien n'est envoyé à l'ampli.
    public static class AmpVoice
    {
        public const string Kind = "ampli";
        // ce qu'un ampli montre à cet instant, quelle que soit sa marque ; Full : son état est arrivé ; Down : extinction en cours ; Ms : puissance, puissance réfléchie et ROS en émission
        struct View { public bool Conn, Trying, Full, On, Oper, Tx, Down, Tune, Prot; public AcomFault Fault; public string Status; public double Watts, Back, Swr; }
        static View Read(object link)
        {
            View v = new View(); AcomLink a = link as AcomLink; if (a != null)
            {
                AcomState s = a.State; v.Conn = a.Connected; v.Trying = a.Connecting; v.Status = a.Status ?? ""; if (s == null) return v;
                v.Full = v.On = true; v.Oper = s.Operate; v.Down = s.ShuttingDown; v.Fault = s.Fault; v.Tx = s.Tx; v.Watts = s.ForwardPowerW; v.Back = s.ReflectedPowerW; v.Swr = s.Swr; return v;
            }
            Pw2Link p = (Pw2Link)link; Pw2State q = p.State; v.Conn = p.Connected; v.Trying = p.Connecting; v.Status = p.Status ?? ""; if (q == null || q.Power == null) return v;
            v.Full = true; v.On = q.Power == "on"; if (v.On) { v.Oper = q.Operate; v.Tune = q.Tuning; v.Prot = q.Protection; v.Tx = q.Tx; v.Watts = q.OutW; v.Swr = q.Swr; } return v;
        }

        // ce que l'opérateur sait déjà d'un ampli
        sealed class Amp
        {
            public bool Conn, Told, On, Oper, Raw, Tune, Prot, Tx, Grave; public int At, RawAt, Want, WantAt, Code = 255, CodeAt, WhyAt; public string Status = "Déconnecté", Why;      // Told : « connecté » déjà dit ; Raw : dernier état lu, pas encore stable ; Want : marche (1) ou attente (−1) demandée ; Grave : un défaut a été annoncé, sa fin le sera aussi
            public double Watts, Back, Swr; public readonly Dictionary<int, int> Saids = new Dictionary<int, int>();      // maximums de la dernière émission ; quand chaque défaut a été dit
            public void Take(View v) { Told = true; On = v.On; Oper = Raw = v.Oper; Tune = v.Tune; Prot = v.Prot; Code = v.Fault != null ? v.Fault.Code : 255; }
        }
        static readonly Dictionary<object, Amp> known = new Dictionary<object, Amp>(); static readonly List<object> all = new List<object>(); static bool begun;
        public static void Forget() { if (known.Count > 0) known.Clear(); begun = false; }
        static bool Since(int t, int now, int ms) { return unchecked(now - t) >= ms; }

        // dix fois par seconde, dans le fil de l'affichage
        public static void Tick(Rig active, int now)
        {
            if (AcomHub.Links.Count + Pw2Hub.Links.Count + known.Count == 0) { begun = true; return; }
            all.Clear(); foreach (AcomLink l in AcomHub.Links) all.Add(l); foreach (Pw2Link l in Pw2Hub.Links) all.Add(l); foreach (object l in known.Keys) if (!all.Contains(l)) all.Add(l);      // ampli retiré de son poste : sa déconnexion se dit aussi
            foreach (object l in all)
            {
                View v = Read(l); Amp a; if (!known.TryGetValue(l, out a)) { a = new Amp(); a.At = now; known[l] = a; if (!begun) { a.Conn = v.Conn; a.Status = v.Status; if (v.Conn && v.Full) a.Take(v); } }      // la voix vient d'être mise en marche : ce qui est déjà là n'est pas une nouveauté
                Follow(l, a, v, active, now); if (!v.Conn && !v.Trying && !Held(l)) known.Remove(l);
            }
            begun = true;
        }
        static bool Held(object l) { foreach (AcomLink a in AcomHub.Links) if (a == l) return true; foreach (Pw2Link p in Pw2Hub.Links) if (p == l) return true; return false; }

        static string Prof(object l) { AcomLink a = l as AcomLink; return a != null ? a.Profile : ((Pw2Link)l).Profile; }
        static Form Panel(object l) { return l is AcomLink ? (Form)AcomHub.PanelOf(Prof(l)) : Pw2Hub.PanelOf(Prof(l)); }
        static bool Here(object l) { Form f = Panel(l); return f != null && f.IsHandleCreated && Desk.Fore() == f.Handle; }
        // nom du poste, quand cet ampli n'est pas celui du poste affiché
        static string Who(object l, Rig active) { string p = Prof(l); if (string.IsNullOrEmpty(p) || (active != null && active.Def != null && active.Def.Key == p)) return ""; RadioDef d = Radios.ByKey(p); return d != null ? VoiceText.RadioName(d) + ". " : ""; }

        static void Say(object l, Rig active, string text) { if (VoiceWatch.Wants(Kind) || (Here(l) && VoiceWatch.Wants(VoiceForms.Kind))) Voice.Say(Who(l, active) + VoiceOrders.Cap(text) + ".", Voice.Info, "amp"); }
        static void Alert(object l, Rig active, string text) { if (VoiceWatch.Wants("alerte") || (Here(l) && VoiceWatch.Wants(VoiceForms.Kind))) Voice.Say("Attention. " + Who(l, active) + VoiceOrders.Cap(text) + ".", Voice.Alert, "amp:" + text); }

        static void Follow(object l, Amp a, View v, Rig active, int now)
        {
            if (v.Conn != a.Conn)
            {
                a.Conn = v.Conn; a.At = now; bool told = a.Told; a.Told = false; a.Want = 0; if (!v.Conn)
                {
                    a.Status = v.Status; a.Code = 255; a.Grave = false; if (!told) return; if (v.Status == "Ampli éteint") Say(l, active, "ampli éteint"); else if (v.Status.StartsWith("Déconnecté")) Say(l, active, "ampli déconnecté");
                    else if (v.Status.StartsWith("Une autre application")) Alert(l, active, "une autre application a pris la main sur l'ampli"); else Alert(l, active, "ampli, liaison perdue"); return;
                }
            }
            if (!v.Conn)
            {   // connexion qui n'aboutit pas, port déjà pris, adresse à saisir : la raison affichée. L'IC-PW2 recommence tout seul : pas redite avant deux minutes, sauf si l'opérateur vient de la demander
                if (v.Status == a.Status) return; a.Status = v.Status; if (v.Trying || v.Status.StartsWith("Déconnecté") || v.Status.Length == 0) return; string why = v.Status.StartsWith("Pas de réponse de l'ampli") ? "pas de réponse de l'ampli" : VoiceText.Message(v.Status);
                if (why == a.Why && !Since(a.WhyAt, now, 120000) && !(Here(l) && unchecked(VoiceForms.KeyAt - a.WhyAt) > 0)) return; a.Why = why; a.WhyAt = now; Say(l, active, why); return;
            }
            if (!a.Told)
            {   // l'état arrive juste après la connexion
                if (!v.Full && !Since(a.At, now, 3000)) return; a.Take(v); a.Code = 255; a.Why = null; a.Saids.Clear(); Say(l, active, "ampli connecté" + (!v.Full ? "" : ", " + How(v)));
            }
            if (!v.Full) return; if (v.Tx) { if (!a.Tx) a.Watts = a.Back = a.Swr = 0; a.Watts = Math.Max(a.Watts, v.Watts); a.Back = Math.Max(a.Back, v.Back); a.Swr = Math.Max(a.Swr, v.Swr); } a.Tx = v.Tx;
            if (v.On != a.On) { a.On = v.On; a.Oper = a.Raw = v.Oper; Say(l, active, v.On ? "ampli allumé" : "ampli éteint"); }      // IC-PW2 : la liaison reste établie quand il est éteint
            if (v.Oper != a.Raw && !v.Down) { a.Raw = v.Oper; a.RawAt = now; } if (a.Raw != a.Oper && Since(a.RawAt, now, 300)) { a.Oper = a.Raw; Pw2Form f = Panel(l) as Pw2Form; if (f == null || !f.OnMode || !VoiceForms.Asked(now)) Say(l, active, a.Oper ? "ampli en marche" : "ampli en attente"); }      // touche de mode de l'IC-PW2 choisie : elle dit déjà son nouvel état
            if (a.Want != 0 && Since(a.WantAt, now, 3500)) { bool on = a.Want > 0; a.Want = 0; if (a.Oper != on) Voice.Say(on ? "L'ampli est resté en attente." : "L'ampli est resté en marche.", Voice.Ask, null); }
            if (a.Tune && !v.Tune && v.On) Say(l, active, "accord de l'ampli terminé"); a.Tune = v.Tune;
            if (v.Prot != a.Prot) { a.Prot = v.Prot; if (v.Prot) Alert(l, active, "ampli, protection déclenchée"); else if (v.On) Say(l, active, "ampli, fin de la protection"); }
            int code = v.Fault != null ? v.Fault.Code : 255, t; if (code == a.Code) { if (code == 255 && a.Grave && Since(a.CodeAt, now, 2000)) { a.Grave = false; Say(l, active, "ampli, plus de défaut"); } return; }
            a.Code = code; a.CodeAt = now; if (code == 255) return; bool mild = v.Fault.Severity < 2; if (a.Saids.TryGetValue(code, out t) && !Since(t, now, mild ? 20000 : 3000)) return; a.Saids[code] = now; if (!mild) a.Grave = true; Alert(l, active, "ampli, " + Fault(v.Fault));      // un avertissement va et vient au rythme de la parole
        }
        public static string Count(double v, string unit) { int n = (int)Math.Round(v); return n + " " + unit + (Math.Abs(n) < 2 ? "" : "s"); }      // « 462 watts », « 0 watt »
        static string How(View v) { return !v.On ? "éteint" : v.Down ? "extinction en cours" : v.Oper ? "en marche" : "en attente"; }

        // l'opérateur demande la marche ou l'attente dans la fenêtre de l'ampli : si rien ne change, il le sait
        public static void Want(object l, bool oper) { Amp a; if (known.TryGetValue(l, out a)) { a.Want = oper ? 1 : -1; a.WantAt = Environment.TickCount; } }
        // état de l'ampli de ce poste en deux mots, pour la touche « Ampli » et l'état complet ; null = ce poste n'a pas d'ampli, ou (linked) il n'est pas connecté
        public static string Brief(string prof, bool linked = false)
        {
            object l = (object)AcomHub.LinkOf(prof) ?? Pw2Hub.LinkOf(prof); if (l == null) return !linked && AcomCfg.Scope(prof, "", () => AcomCfg.Enabled) ? "déconnecté" : null; View v = Read(l); if (linked && !v.Conn) return null; return v.Trying ? "connexion en cours" : !v.Conn ? "déconnecté" : !v.Full ? "connecté" : How(v) + (v.Prot ? ", protection" : "") + (v.Fault != null ? ", " + Fault(v.Fault) : "");
        }
        // maximums de la dernière émission : pendant qu'il parle au micro, l'opérateur ne peut pas les écouter
        public static string LastTx(object l)
        {
            Amp a; if (!known.TryGetValue(l, out a) || a.Watts <= 0) return ""; return (a.Tx ? "" : ", à la dernière émission") + ", puissance " + Count(a.Watts, "watt") + (a.Back > 0 ? ", puissance réfléchie " + Count(a.Back, "watt") : "") + (a.Swr > 0 ? ", R O S " + VoiceText.Swr(a.Swr) : "");
        }

        // ------------------------------------------------------------ défauts de l'ampli ACOM, en français : l'ampli les donne en anglais et en abrégé, comme sur son afficheur
        static readonly Dictionary<string, string> words = Map("HOT SWITCHING ATTEMPT=commutation en pleine émission;OUTPUT RELAY CLOSED IT SHOULD BE OPEN=relais de sortie resté fermé;OUTPUT RELAY OPEN IT SHOULD BE CLOSED=relais de sortie resté ouvert;DRIVE POWER DETECTED AT WRONG TIME=puissance d'entrée au mauvais moment;"
            + "REFLECTED POWER WARNING=puissance réfléchie élevée;EXCESSIVE REFLECTED POWER=puissance réfléchie excessive;DRIVE POWER TOO HIGH=puissance d'entrée trop forte;EXCESSIVE DRIVE POWER=puissance d'entrée excessive;DRIVE FREQUENCY OUT OF RANGE=fréquence hors des bandes de l'ampli;FREQUENCY VIOLATION=fréquence non autorisée;"
            + "OUTPUT DISBALANCE=déséquilibre en sortie;DETECTED RF POWER AT WRONG TIME=puissance H F au mauvais moment;PA LOAD SWR TOO HIGH=R O S trop élevé en sortie;STOP TRANSMISSION FIRST=arrêtez d'abord l'émission;REMOVE DRIVE POWER IMMEDIATELY=arrêtez l'émission tout de suite;"
            + "5V TOO LOW=tension 5 volts trop basse;5V TOO HIGH=tension 5 volts trop haute;26V TOO LOW=tension 26 volts trop basse;26V TOO HIGH=tension 26 volts trop haute;FAN SPEED TOO LOW=ventilateur trop lent;DISSIPATION POWER TOO HIGH=puissance dissipée trop forte;DISSIPATION POWER WARNING=puissance dissipée élevée;"
            + "TEMPERATURE TOO HIGH=température trop haute;EXCESSIVE TEMPERATURE=température excessive;EXCESSIVE TEMPERTURE=température excessive;HV TOO LOW=haute tension trop basse;HV TOO HIGH=haute tension trop élevée;CURRENT ~ SHOULD BE ZERO=courant anormal au repos;IDLE CURRENT TOO LOW=courant de repos trop faible;CURRENT WARNING=courant élevé;"
            + "EXCESSIVE CURRENT=courant excessif;EXCESSIVE CURRENT.CHECK SWR OR REDUCE DRIVE POWER=courant excessif, vérifiez le R O S ou réduisez la puissance d'entrée;GAIN TOO LOW=gain trop faible;GAIN TOO HIGH=gain trop fort;HV ~ SHOULD BE ZERO=haute tension présente au mauvais moment;/ CONTROL MALFUNCTION=panne;"
            + "DISPLAY UNIT COMMUNICATION ERROR=erreur de communication avec l'afficheur;ATU MODEM EXCESSIVE TEMPERATURE=modem de la boîte d'accord, température excessive;ATU POWER SWITCH ALARM=alarme d'alimentation de la boîte d'accord;ATU POWER SWITCH ALARM AT POWER ON=alarme d'alimentation de la boîte d'accord;"
            + "ETHERNET CONTROLLER NOT RESPONDING=la carte réseau ne répond pas;AUDIO MEMORY NOT RESPONDING=la mémoire audio ne répond pas;LOSS OF AUDIO DATA=données audio perdues;LOSS OF ETHERNET SETTINGS=réglages du réseau perdus;LOSS OF EEPROM DATA=réglages mémorisés perdus;CAT ERROR=erreur de liaison cat avec le poste;"
            + "ATU NOT RESPONDING=la boîte d'accord ne répond pas;ATU - AMP COMMUNICATION ERROR=erreur de communication avec la boîte d'accord;AMP - ATU COMMUNICATION ERROR=erreur de communication avec la boîte d'accord;ASEL NOT RESPONDING=le sélecteur d'antennes ne répond pas;ASEL - AMP COMMUNICATION ERROR=erreur de communication avec le sélecteur d'antennes;"
            + "AMP - ASEL COMMUNICATION ERROR=erreur de communication avec le sélecteur d'antennes;NO TUNUNG SETTINGS PREPARED=aucun réglage d'accord enregistré;NO ANTENNA SETTINGS PREPARED=aucun réglage d'antenne enregistré;ATU CAN NOT BE RE-TUNED UNTIL RF POWER IS PRESENT=pas d'accord possible pendant l'émission;"
            + "ANTENNA CAN NOT BE CHANGED UNTIL RF POWER IS PRESENT=pas de changement d'antenne pendant l'émission;ATU TUNING CYCLE UNSUCCESSFUL=accord d'antenne non réussi;ATU MEMORY FAIL=mémoire de la boîte d'accord en panne;"
            + "ATU / ASEL DC - INPUT VOLTAGE TOO HIGH=boîte d'accord, tension d'alimentation trop haute;ATU / ASEL DC - INPUT VOLTAGE TOO LOW=boîte d'accord, tension d'alimentation trop basse;ATU / ASEL INTERNAL + 5V TOO LOW=boîte d'accord, tension 5 volts trop basse;ATU / ASEL INTERNAL + 5V TOO HIGH=boîte d'accord, tension 5 volts trop haute;"
            + "ANTENNA VOLTAGE TOO HIGH=tension d'antenne trop haute;ANTENNA CURRENT TOO HIGH=courant d'antenne trop fort;ANTENNA REFLECTED POWER TOO HIGH=puissance réfléchie trop forte;ATU / ASEL RF - INPUT POWER TOO HIGH=puissance d'entrée trop forte;ANTENNA SWR TOO HIGH=R O S d'antenne trop élevé;"
            + "ATU / ASEL TEMPERATURE TOO HIGH=température trop haute;ATU / ASEL TEMPERATURE TOO LOW=température trop basse;REDUCE POWER=réduisez la puissance;ATU / ASEL IS OFF DUE TO DAMAGE RISK=boîte d'accord coupée par sécurité;TURNED OFF DUE TO DAMAGE RISK=boîte d'accord coupée par sécurité;"
            + "ATU / ASEL DAMAGE RISK=risque pour la boîte d'accord;DAMAGE RISK=risque pour la boîte d'accord");
        static Dictionary<string, string> Map(string s) { Dictionary<string, string> d = new Dictionary<string, string>(); foreach (string p in s.Split(';')) { int i = p.IndexOf('='); d[p.Substring(0, i)] = p.Substring(i + 1); } return d; }
        static readonly Regex Part = new Regex(@"^(PAM|PSU|LPF)(\d?)\s+", RegexOptions.CultureInvariant), Figure = new Regex(@"= ?\[d\]m?[AV]", RegexOptions.CultureInvariant);
        // texte français d'un défaut ; null = pas de traduction (essai automatique)
        internal static string Meaning(string en)
        {
            if (en.StartsWith("BIAS_")) return "module " + en[5] + ", tension de polarisation incorrecte"; Match m = Part.Match(en); string where = !m.Success ? "" : m.Groups[1].Value == "PAM" ? "module " + m.Groups[2].Value + ", " : m.Groups[1].Value == "PSU" ? "alimentation " + m.Groups[2].Value + ", " : "filtres de sortie, ", o = "", w;
            string s = Figure.Replace(m.Success ? en.Substring(m.Length) : en, "~"); if (words.TryGetValue(s, out w)) return where + w; foreach (string p in s.Split(new string[] { ": " }, StringSplitOptions.None)) { if (!words.TryGetValue(p, out w)) return null; o += (o.Length > 0 ? ", " : "") + w; } return where + o;
        }
        public static string Fault(AcomFault f) { string t = Meaning(f.Text); return (f.Severity > 1 ? "défaut signalé, " : "") + (t ?? "numéro " + f.Code.ToString(CultureInfo.InvariantCulture)); }
    }
}
