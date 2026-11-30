using System;

namespace Kaos.Match
{
    /// <summary>Bir turun "Kaos Kuralı" (F15): tüm turu etkileyen küçük bir değişiklik. Tur tanıtımında duyurulur.</summary>
    public enum RoundModifier
    {
        None = 0,

        /// <summary>Herkes daha hızlı koşar.</summary>
        Fast = 1,

        /// <summary>Herkes daha yavaş koşar.</summary>
        Slow = 2,

        /// <summary>Bu turun puanları iki katı.</summary>
        DoublePoints = 3,
    }

    /// <summary>Kaos Kuralları'nın sayıları ve seçimi. Unity'ye ve ağa bağlı değildir.</summary>
    public static class RoundModifiers
    {
        public const float FastSpeedMultiplier = 1.25f;
        public const float SlowSpeedMultiplier = 0.8f;
        public const int DoublePointsMultiplier = 2;

        /// <summary>Kaos Kuralı olan seçenekler (None hariç).</summary>
        public static readonly RoundModifier[] Active = { RoundModifier.Fast, RoundModifier.Slow, RoundModifier.DoublePoints };

        /// <summary>Koşma hızı çarpanı (hızlı/yavaş dışında 1).</summary>
        public static float SpeedMultiplier(RoundModifier modifier)
        {
            switch (modifier)
            {
                case RoundModifier.Fast: return FastSpeedMultiplier;
                case RoundModifier.Slow: return SlowSpeedMultiplier;
                default: return 1f;
            }
        }

        /// <summary>Tur puanı çarpanı (çifte puan dışında 1).</summary>
        public static int PointsMultiplier(RoundModifier modifier) =>
            modifier == RoundModifier.DoublePoints ? DoublePointsMultiplier : 1;

        /// <summary>
        /// Sıradaki tur için kural seçer: <paramref name="chance"/> olasılıkla bir Kaos Kuralı, aksi halde None.
        /// Bir önceki tur da kuralsa art arda kural gelmez (bir tur dinlenme).
        /// </summary>
        public static RoundModifier Roll(Random random, float chance, RoundModifier previous)
        {
            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            double roll = random.NextDouble();
            RoundModifier pick = Active[random.Next(Active.Length)];
            if (previous != RoundModifier.None || roll >= chance)
            {
                return RoundModifier.None;
            }

            return pick;
        }
    }
}
