using System.Collections.Generic;

namespace MrWashee.Combat
{
    /// <summary>Vuruşun yolundaki bir hedef adayı.</summary>
    public readonly struct HitCandidate
    {
        public HitCandidate(float distance, bool isPerson, bool isAimed)
        {
            Distance = distance;
            IsPerson = isPerson;
            IsAimed = isAimed;
        }

        /// <summary>Gözden uzaklık (m).</summary>
        public float Distance { get; }

        /// <summary>NPC ya da oyuncu mu? Değilse eşya.</summary>
        public bool IsPerson { get; }

        /// <summary>Nişangahın tam altında mı? Değilse yumruğun kalınlığıyla yakalandı.</summary>
        public bool IsAimed { get; }
    }

    /// <summary>
    /// Yumruğun hangi hedefe değeceği (düz C#). Adaylar arasında engel olmadığını çağıran doğrular;
    /// kenardaki duvara ya da tezgaha sürtünmek vuruşu yutmaz.
    /// </summary>
    public static class HitTargeting
    {
        public const int None = -1;

        /// <summary>
        /// Seçilen adayın sırası, yoksa <see cref="None"/>. Nişan alınan hedef önce gelir; ama eşyanın en çok
        /// <paramref name="personBehindProp"/> m arkasındaki kişi (sandalyede oturan) eşyanın yerine vurulur.
        /// </summary>
        public static int Pick(IReadOnlyList<HitCandidate> candidates, float personBehindProp)
        {
            var person = None;
            var prop = None;
            for (var i = 0; i < candidates.Count; i++)
            {
                if (candidates[i].IsPerson)
                {
                    person = Better(candidates, i, person);
                }
                else
                {
                    prop = Better(candidates, i, prop);
                }
            }

            if (person == None || prop == None)
            {
                return person == None ? prop : person;
            }

            var near = candidates[person].Distance <= candidates[prop].Distance + personBehindProp;
            return near ? person : prop;
        }

        private static int Better(IReadOnlyList<HitCandidate> candidates, int next, int best)
        {
            if (best == None)
            {
                return next;
            }

            var a = candidates[next];
            var b = candidates[best];
            if (a.IsAimed != b.IsAimed)
            {
                return a.IsAimed ? next : best;
            }

            return a.Distance < b.Distance ? next : best;
        }
    }
}
