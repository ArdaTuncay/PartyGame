using UnityEngine;

namespace Kaos.Minigames
{
    /// <summary>Arena biçimi.</summary>
    public enum ArenaShape
    {
        Circle,
        Square,
    }

    /// <summary>
    /// Arena sınırı kuralları (düşüp elenmeyi zorlaştırma, 2026-12-02): korkuluk parçalarının yıkılma zamanı. Unity bileşenlerine bağlı değildir; host ve istemci aynı sonucu hesaplar (testli).
    /// </summary>
    public static class ArenaRules
    {
        /// <summary>
        /// Korkuluk parçasının yıkıldığı an (oyun başından sn). Parçalar karışık sırayla, [start, end] aralığına yayılır;
        /// aynı tohum herkeste aynı sırayı verir. Yıkılmayan korkulukta (start &lt; 0) sonsuz.
        /// </summary>
        public static float BreakTime(int segment, int segmentCount, float start, float end, int seed)
        {
            if (start < 0f || segmentCount <= 0)
            {
                return float.PositiveInfinity;
            }

            // Sıra: tohumlu karışık permütasyon (Fisher-Yates) içinde parçanın yeri.
            var order = new int[segmentCount];
            for (int i = 0; i < segmentCount; i++)
            {
                order[i] = i;
            }

            var random = new System.Random(seed);
            for (int i = segmentCount - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }

            int rank = System.Array.IndexOf(order, Mathf.Clamp(segment, 0, segmentCount - 1));
            float t = segmentCount == 1 ? 0f : rank / (float)(segmentCount - 1);
            return Mathf.Lerp(start, Mathf.Max(start, end), t);
        }
    }
}
