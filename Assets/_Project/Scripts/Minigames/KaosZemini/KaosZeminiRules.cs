using System;
using UnityEngine;

namespace Kaos.Minigames.KaosZemini
{
    /// <summary>Kaos Zemini'nin bölge etkileri.</summary>
    public enum FloorEffect
    {
        Fast = 0,
        Mud = 1,
        Bounce = 2,
        Conveyor = 3,
    }

    /// <summary>
    /// Kaos Zemini kuralları (F15): platform dört bölgeye ayrılır; her bölgede bir etki vardır (hızlı, çamur, zıplatan, kayan bant) ve
    /// etkiler her fazda (varsayılan 8 sn) bölgeler arasında karışır. Etkiler tohum + faz numarasından hesaplanır; böylece ağda
    /// yalnızca tohum paylaşılır, herkes aynı sonucu bulur. Unity'ye ve ağa bağlı değildir.
    /// </summary>
    public static class KaosZeminiRules
    {
        public const int Quadrants = 4;

        /// <summary>Konumun bölgesi (0-3): x ≥ 0 sağ, z ≥ 0 üst.</summary>
        public static int QuadrantOf(Vector2 position) => (position.x >= 0f ? 1 : 0) + (position.y >= 0f ? 2 : 0);

        /// <summary>Oyunun başından geçen süreye göre faz numarası (0'dan başlar).</summary>
        public static int PhaseAt(float elapsedSeconds, float phaseSeconds)
        {
            if (phaseSeconds <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(phaseSeconds));
            }

            return Mathf.Max(0, Mathf.FloorToInt(elapsedSeconds / phaseSeconds));
        }

        /// <summary>
        /// Bu fazda her bölgenin etkisi: dört etki bölgelere karıştırılarak dağıtılır (her etki bir bölgede).
        /// Bir önceki fazla aynı dağılım gelmez.
        /// </summary>
        public static FloorEffect[] EffectsFor(int seed, int phase)
        {
            FloorEffect[] current = Shuffle(seed, phase);
            if (phase > 0 && Same(current, Shuffle(seed, phase - 1)))
            {
                // Her bölgenin etkisini bir sonrakine kaydır: kesin farklı.
                var rotated = new FloorEffect[Quadrants];
                for (int i = 0; i < Quadrants; i++)
                {
                    rotated[i] = current[(i + 1) % Quadrants];
                }

                return rotated;
            }

            return current;
        }

        public static FloorEffect EffectAt(FloorEffect[] effects, Vector2 position) => effects[QuadrantOf(position)];

        /// <summary>Koşma hızı çarpanı (hızlı/çamur dışında 1).</summary>
        public static float SpeedMultiplier(FloorEffect effect, KaosZeminiSettings settings)
        {
            switch (effect)
            {
                case FloorEffect.Fast: return settings.FastMultiplier;
                case FloorEffect.Mud: return settings.MudMultiplier;
                default: return 1f;
            }
        }

        /// <summary>Kayan bantın itme hızı: bulunduğu noktadan merkezden dışarı doğru; merkezin iç yarıçapında sıfır (merkez güvenli).</summary>
        public static Vector2 ConveyorPush(Vector2 position, KaosZeminiSettings settings)
        {
            return position.magnitude > settings.ConveyorInnerRadius ? position.normalized * settings.ConveyorSpeed : Vector2.zero;
        }

        private static FloorEffect[] Shuffle(int seed, int phase)
        {
            var random = new System.Random(unchecked(seed * 7919 + phase * 104729 + 17));
            var effects = new[] { FloorEffect.Fast, FloorEffect.Mud, FloorEffect.Bounce, FloorEffect.Conveyor };
            for (int i = effects.Length - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (effects[i], effects[j]) = (effects[j], effects[i]);
            }

            return effects;
        }

        private static bool Same(FloorEffect[] a, FloorEffect[] b)
        {
            for (int i = 0; i < a.Length; i++)
            {
                if (a[i] != b[i])
                {
                    return false;
                }
            }

            return true;
        }
    }
}
