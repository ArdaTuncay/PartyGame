using System.Collections.Generic;

namespace Kaos.Match
{
    /// <summary>Maç sonu ödülleri (F11.7 ek: "Maçın Yıldızları"). Sıra ağda gönderilir; değiştirilmez, yalnızca sona eklenir.</summary>
    public enum AwardKind
    {
        /// <summary>En çok rakip fırlatan.</summary>
        Thrower = 0,

        /// <summary>En çok rakip tutan.</summary>
        Grabber = 1,

        /// <summary>Tutulunca en çok kurtulan.</summary>
        Escaper = 2,

        /// <summary>En çok turu birinci bitiren.</summary>
        RoundWinner = 3,
    }

    /// <summary>Bir ödül: kim, kaç kez.</summary>
    public readonly struct Award
    {
        public readonly AwardKind Kind;
        public readonly int PlayerId;
        public readonly int Value;

        public Award(AwardKind kind, int playerId, int value)
        {
            Kind = kind;
            PlayerId = playerId;
            Value = value;
        }
    }

    /// <summary>
    /// Maç boyunca oyuncu başına sayaçlar (yalnızca host'ta) ve maç sonunda ödül seçimi. Unity'ye bağlı değildir (testli).
    /// Eşitlikte maç sıralamasında önde olan (yoksa küçük kimlik) alır; hiç yapılmamış iş (0) ödül vermez.
    /// </summary>
    public sealed class MatchAwards
    {
        public const int KindCount = 4;

        private readonly Dictionary<int, int[]> _counts = new Dictionary<int, int[]>();

        public void Clear() => _counts.Clear();

        public void Record(AwardKind kind, int playerId, int amount = 1)
        {
            if (playerId == 0 || amount <= 0)
            {
                return;
            }

            if (!_counts.TryGetValue(playerId, out int[] values))
            {
                values = new int[KindCount];
                _counts.Add(playerId, values);
            }

            values[(int)kind] += amount;
        }

        public int CountOf(AwardKind kind, int playerId) =>
            _counts.TryGetValue(playerId, out int[] values) ? values[(int)kind] : 0;

        /// <summary>
        /// Ödülleri seçer. <paramref name="placeOf"/> eşitlik bozmak için maç sırası (1 = birinci; bilinmeyen = çok büyük).
        /// Yalnızca <paramref name="players"/> içindekiler (maçın oyuncuları) aday olur.
        /// </summary>
        public List<Award> Pick(IEnumerable<int> players, System.Func<int, int> placeOf)
        {
            var awards = new List<Award>();
            var candidates = new List<int>(players);
            for (int k = 0; k < KindCount; k++)
            {
                var kind = (AwardKind)k;
                int best = 0;
                int bestValue = 0;
                int bestPlace = int.MaxValue;
                foreach (int id in candidates)
                {
                    int value = CountOf(kind, id);
                    int place = placeOf != null ? placeOf(id) : int.MaxValue;
                    bool better = value > bestValue ||
                                  (value == bestValue && value > 0 && (place < bestPlace || (place == bestPlace && id < best)));
                    if (better)
                    {
                        best = id;
                        bestValue = value;
                        bestPlace = place;
                    }
                }

                if (bestValue > 0)
                {
                    awards.Add(new Award(kind, best, bestValue));
                }
            }

            return awards;
        }
    }
}
