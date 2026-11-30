using System.Collections.Generic;
using UnityEngine;

namespace Kaos.Minigames.Tahterevalli
{
    /// <summary>
    /// Tahterevalli kuralları (F15): platform, ayakta kalanların ağırlık merkezine doğru eğilir ve herkesi o yöne kaydırır.
    /// Kalabalık tek tarafta toplanırsa hepsi kenara kayar; ağırlık dengeli dağılırsa platform düz kalır. Eğim ilerledikçe artar.
    /// Unity'ye ve ağa bağlı değildir; yalnızca konumlardan hesaplanır, ağda herkes aynı sonucu bulur.
    /// </summary>
    public static class TahterevalliRules
    {
        /// <summary>Oyuncuların ortalama konumu (ağırlık merkezi); kimse yoksa (0, 0).</summary>
        public static Vector2 CenterOfMass(IReadOnlyList<Vector2> positions)
        {
            if (positions == null || positions.Count == 0)
            {
                return Vector2.zero;
            }

            Vector2 sum = Vector2.zero;
            for (int i = 0; i < positions.Count; i++)
            {
                sum += positions[i];
            }

            return sum / positions.Count;
        }

        /// <summary>Eğim çarpanı: oyun başında GainStart, süre dolunca GainEnd (arası doğrusal). Süre sınırı yoksa başlangıçta kalır.</summary>
        public static float Gain(float elapsedSeconds, float durationSeconds, TahterevalliSettings settings)
        {
            if (durationSeconds <= 0f)
            {
                return settings.GainStart;
            }

            return Mathf.Lerp(settings.GainStart, settings.GainEnd, Mathf.Clamp01(elapsedSeconds / durationSeconds));
        }

        /// <summary>
        /// Eğim vektörü: ağırlık merkezi yönünde, büyüklüğü ağırlık merkezinin uzaklığına göre (FullTiltDistance'ta 1) ve çarpanla büyür.
        /// Büyüklük 0 ile Gain arasındadır (1'den büyük olabilir: sonraki turlarda daha sert eğim).
        /// </summary>
        public static Vector2 Tilt(IReadOnlyList<Vector2> positions, float gain, TahterevalliSettings settings)
        {
            Vector2 mass = CenterOfMass(positions);
            float amount = Mathf.Clamp01(mass.magnitude / settings.FullTiltDistance) * Mathf.Max(0f, gain);
            return mass.sqrMagnitude > 0.0001f ? mass.normalized * amount : Vector2.zero;
        }

        /// <summary>Kayma hızı (x, z): eğim yönünde, büyüklüğü eğimle orantılı.</summary>
        public static Vector2 SlideVelocity(Vector2 tilt, TahterevalliSettings settings) => tilt * settings.SlideSpeed;
    }
}
