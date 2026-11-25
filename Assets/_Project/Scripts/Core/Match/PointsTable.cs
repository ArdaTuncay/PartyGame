using System;

namespace Kaos.Match
{
    /// <summary>
    /// Sıraya göre puan tablosu (vizyon Bölüm 4): 1. → 3, 2. → 2, 3. → 1, 4. ve sonrası → 0.
    /// 2 ve 3 oyunculu maçlarda da aynı tablo kullanılır.
    /// </summary>
    public static class PointsTable
    {
        private static readonly int[] PointsByPlace = { 3, 2, 1, 0 };

        /// <summary>Verilen sıranın puanı. Sıra 1'den başlar.</summary>
        public static int PointsFor(int place)
        {
            if (place < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(place), place, "Sıra 1'den küçük olamaz.");
            }

            return place <= PointsByPlace.Length ? PointsByPlace[place - 1] : 0;
        }
    }
}
