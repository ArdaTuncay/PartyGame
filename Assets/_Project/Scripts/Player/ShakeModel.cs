using UnityEngine;

namespace Kaos.Player
{
    /// <summary>
    /// Ekran sarsıntısı hesabı (F11.3, "travma" yöntemi): olaylar 0-1 arası travma ekler, travma zamanla söner;
    /// kaymanın büyüklüğü travmanın karesiyle orantılıdır (küçük olaylar hafif, büyükler belirgin). Yön, yumuşak gürültüden gelir
    /// (titreşim değil, sallanma). Yalnızca görüntüdür; oynanışı ve ağı etkilemez. Unity bileşenlerine bağlı değildir (testli).
    /// </summary>
    public sealed class ShakeModel
    {
        public const float MaxOffset = 0.45f;      // m
        public const float MaxRollDegrees = 2.5f;
        public const float DecayPerSecond = 1.8f;
        public const float NoiseFrequency = 22f;

        private float _time;

        public float Trauma { get; private set; }

        /// <summary>Travma ekler (toplam 1'i geçmez). Negatif değer yok sayılır.</summary>
        public void Add(float amount)
        {
            if (amount > 0f)
            {
                Trauma = Mathf.Min(1f, Trauma + amount);
            }
        }

        public void Clear() => Trauma = 0f;

        /// <summary>Zamanı ilerletir, travmayı söndürür.</summary>
        public void Step(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            _time += deltaTime;
            Trauma = Mathf.Max(0f, Trauma - DecayPerSecond * deltaTime);
        }

        /// <summary>Şu anki sarsıntının büyüklüğü (0-1): travmanın karesi.</summary>
        public float Intensity => Trauma * Trauma;

        /// <summary>Kamera kayması (m) ve yuvarlanma açısı (derece).</summary>
        public Vector3 Offset(out float rollDegrees)
        {
            float k = Intensity;
            if (k <= 0f)
            {
                rollDegrees = 0f;
                return Vector3.zero;
            }

            float t = _time * NoiseFrequency;
            rollDegrees = (Mathf.PerlinNoise(t, 7.3f) * 2f - 1f) * MaxRollDegrees * k;
            return new Vector3(
                (Mathf.PerlinNoise(t, 0.1f) * 2f - 1f) * MaxOffset * k,
                (Mathf.PerlinNoise(t, 3.7f) * 2f - 1f) * MaxOffset * k,
                0f);
        }
    }
}
