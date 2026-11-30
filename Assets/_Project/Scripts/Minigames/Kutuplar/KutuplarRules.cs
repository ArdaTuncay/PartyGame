using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Kaos.Minigames.Kutuplar
{
    /// <summary>
    /// Kutuplar kuralları (F15): her oyuncunun bir kutbu vardır (+1 artı, -1 eksi). Zıt kutuplar birbirini çeker, aynı kutuplar iter;
    /// kutuplar her fazda (varsayılan 10 sn) yeniden karışır. Kutuplar tohum + faz + oyuncu listesinden hesaplanır: ağda yalnızca tohum
    /// paylaşılır, herkes aynı sonucu bulur. Unity'ye ve ağa bağlı değildir.
    /// </summary>
    public static class KutuplarRules
    {
        public const int Plus = 1;
        public const int Minus = -1;

        public static int PhaseAt(float elapsedSeconds, float phaseSeconds)
        {
            if (phaseSeconds <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(phaseSeconds));
            }

            return Mathf.Max(0, Mathf.FloorToInt(elapsedSeconds / phaseSeconds));
        }

        /// <summary>
        /// Bu fazda her oyuncunun kutbu. Oyuncular yarı yarıya bölünür (tek sayıda ise artı bir fazla olabilir ya da eksi; tohum seçer),
        /// kim hangisinde olacağı tohum ve fazla karışır. Oyuncu sırası önemli değildir (kimliğe göre sıralanır).
        /// </summary>
        public static Dictionary<int, int> Polarities(int seed, int phase, IEnumerable<int> players)
        {
            List<int> ids = players.Distinct().OrderBy(id => id).ToList();
            var random = new System.Random(unchecked(seed * 7919 + phase * 104729 + 31));
            for (int i = ids.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (ids[i], ids[j]) = (ids[j], ids[i]);
            }

            int plusCount = ids.Count / 2 + (ids.Count % 2 == 1 && random.Next(2) == 0 ? 1 : 0);
            var result = new Dictionary<int, int>();
            for (int i = 0; i < ids.Count; i++)
            {
                result[ids[i]] = i < plusCount ? Plus : Minus;
            }

            return result;
        }

        /// <summary>
        /// "from" oyuncusuna "other" oyuncusunun uyguladığı hız (x, z): zıt kutuplarda other'a doğru (çekim), aynı kutuplarda ondan uzağa (itiş).
        /// Yakınken güçlü (ForceSpeed), menzilin ucunda sıfır; menzil dışında sıfır.
        /// </summary>
        public static Vector2 PairVelocity(Vector2 from, int fromPolarity, Vector2 other, int otherPolarity, KutuplarSettings settings)
        {
            Vector2 toOther = other - from;
            float distance = toOther.magnitude;
            if (distance < 0.0001f || distance >= settings.Range)
            {
                return Vector2.zero;
            }

            float strength = settings.ForceSpeed * (1f - distance / settings.Range);
            Vector2 direction = toOther / distance;
            return fromPolarity == otherPolarity ? -direction * strength : direction * strength;
        }
    }
}
