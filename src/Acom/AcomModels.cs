using System;

namespace HamRadioLink
{
    // Amplificateurs ACOM de la serie S : meme protocole, echelles des vumetres propres a chaque modele (relevees dans le logiciel du constructeur).
    public class AcomModel
    {
        public string Key, Name; public int Id;                 // Id = octet de modele annonce par l'ampli (AcomProto.Model...)
        public int FwdMax, FwdRed, RflMax, RflRed, PMax;        // puissance directe, reflechie (W), zone rouge ; PMax = valeur par defaut de la securite
        public int[] FwdTicks, RflTicks; public bool Rcu; public string[] Bands;   // Rcu = ecran tactile a 10 touches de bande (1400S, 2020S)
        public int PMaxFt8 { get { return (int)(Math.Round(PMax * 0.2 / 10.0) * 10); } }   // 500 W -> 100 W
        public AcomModel(string key, string name, int id, int fm, int fr, int rm, int rr, int pm, int[] ft, int[] rt) { Key = key; Name = name; Id = id; FwdMax = fm; FwdRed = fr; RflMax = rm; RflRed = rr; PMax = pm; FwdTicks = ft; RflTicks = rt; }

        public static readonly AcomModel[] All = {
            new AcomModel("ACOM500S", "ACOM 500S", 3, 600, 500, 100, 76, 500, new[] { 0, 300, 500, 600 }, new[] { 0, 50, 75, 100 }),
            new AcomModel("ACOM600S", "ACOM 600S", 1, 700, 600, 150, 114, 600, new[] { 0, 350, 600, 700 }, new[] { 0, 75, 114, 150 }),
            new AcomModel("ACOM700S", "ACOM 700S", 4, 800, 680, 170, 130, 680, new[] { 0, 400, 700, 800 }, new[] { 0, 85, 130, 170 }),
            new AcomModel("ACOM1200S", "ACOM 1200S", 2, 1200, 1000, 250, 190, 1000, new[] { 0, 600, 1000, 1200 }, new[] { 0, 125, 190, 250 }),
            new AcomModel("ACOM1400S", "ACOM 1400S", 6, 1400, 1200, 250, 190, 1200, new[] { 0, 700, 1200, 1400 }, new[] { 0, 125, 190, 250 }),
            new AcomModel("ACOM2020S", "ACOM 2020S", 5, 2000, 1800, 300, 228, 1800, new[] { 0, 1000, 1800, 2000 }, new[] { 0, 150, 228, 300 }) };
        public static readonly string[] Bands2020 = { "160", "80", "40", "30", "20", "17", "15", "12", "10", "6" }, Bands1400 = { "160", "80", "60", "40", "20", "17", "15", "12", "10", "6" };
        static AcomModel() { foreach (AcomModel m in All) if (m.Id == 5 || m.Id == 6) { m.Rcu = true; m.Bands = m.Id == 5 ? Bands2020 : Bands1400; } }
        public static AcomModel ByKey(string k) { foreach (AcomModel m in All) if (m.Key == k) return m; return All[0]; }
        public static AcomModel ById(int id) { foreach (AcomModel m in All) if (m.Id == id) return m; return null; }
        // modele effectif d un ampli : celui choisi pour son poste (le modele annonce par l ampli n est que releve au journal)
        public static AcomModel For(AcomLink l, string typeKey) { return ByKey(typeKey); }   // le modèle choisi dans la gestion des amplis fait foi (nom, échelles, puissance) ; le modèle annoncé par l'ampli n'est que relevé dans le journal CAT et l'état
    }
}
