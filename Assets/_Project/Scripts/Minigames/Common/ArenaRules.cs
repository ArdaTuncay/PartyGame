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
    /// Arena sınırı kuralları (düşüp elenmeyi zorlaştırma, 2026-12-02): korkuluk parçalarının yıkılma zamanı, kurtarma zıplamasının
    /// izinli olduğu yer. Unity bileşenlerine bağlı değildir; host ve istemci aynı sonucu hesaplar (testli).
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

        /// <summary>Noktanın arena merkezine göre "kenar uzaklığı": içeride negatif, dışarıda pozitif (m).</summary>
        public static float EdgeDistance(Vector2 point, Vector2 center, ArenaShape shape, float size)
        {
            Vector2 d = point - center;
            return shape == ArenaShape.Circle
                ? d.magnitude - size
                : Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.y)) - size;
        }

        /// <summary>Arenanın içine doğru yön (kenara dik, birim).</summary>
        public static Vector2 InwardDirection(Vector2 point, Vector2 center, ArenaShape shape)
        {
            Vector2 d = center - point;
            if (shape == ArenaShape.Square)
            {
                d = Mathf.Abs(d.x) > Mathf.Abs(d.y) ? new Vector2(Mathf.Sign(d.x), 0f) : new Vector2(0f, Mathf.Sign(d.y));
            }

            return d.sqrMagnitude > 1e-6f ? d.normalized : Vector2.zero;
        }

        /// <summary>
        /// Kurtarma zıplaması izinli mi? Karakter arenanın kenarından en çok <paramref name="reach"/> m dışarıda (ya da az içeride)
        /// ve zeminin en çok <paramref name="depth"/> m altındayken, düşmekteyken.
        /// </summary>
        public static bool CanRecover(Vector3 position, float verticalSpeed, Vector2 center, ArenaShape shape, float size, float topY,
            float reach = 2.5f, float depth = 3f)
        {
            float edge = EdgeDistance(new Vector2(position.x, position.z), center, shape, size);
            float below = topY - position.y;
            return verticalSpeed <= 1f && edge > -1f && edge < reach && below > 0.2f && below < depth;
        }
    }
}
