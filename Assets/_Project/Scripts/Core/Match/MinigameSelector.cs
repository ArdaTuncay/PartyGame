using System;

namespace Kaos.Match
{
    /// <summary>
    /// Tekrarsız rastgele mini oyun seçici ("torba", vizyon Bölüm 3 madde 8): tüm mini oyunlar bir kez
    /// oynanmadan aynısı tekrar gelmez. Torba bitince karıştırılıp yeniden doldurulur; yeni torbanın ilki
    /// bir önceki turun oyunuyla aynıysa yeri değiştirilir, böylece arka arkaya aynı oyun gelmez.
    /// Mini oyunları sıra numarasıyla (0..count-1) seçer; ağda yalnızca host kullanır (tohumlu rastgele).
    /// </summary>
    public sealed class MinigameSelector
    {
        private readonly Random _random;
        private readonly int[] _bag;
        private int _position;
        private int _last = -1;

        public MinigameSelector(int minigameCount, int seed)
        {
            if (minigameCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(minigameCount), minigameCount, "En az bir mini oyun gerekir.");
            }

            _random = new Random(seed);
            _bag = new int[minigameCount];
            for (int i = 0; i < minigameCount; i++)
            {
                _bag[i] = i;
            }

            _position = minigameCount; // İlk çağrıda torba doldurulsun.
        }

        public int MinigameCount => _bag.Length;

        /// <summary>Sıradaki mini oyunun numarası.</summary>
        public int Next() => Next(null);

        /// <summary>
        /// Sıradaki mini oyunun numarası; yalnızca <paramref name="allowed"/>'ın kabul ettikleri arasından (F15.1:
        /// oyuncu sayısına uymayan ya da lobide kapatılan oyunlar atlanır). Atlananlar torbada kalır, sonraki turlarda gelebilir.
        /// Torbada uygun oyun kalmadıysa torba yenilenir. Hiçbir oyun uygun değilse filtre yok sayılır (maç durmasın).
        /// </summary>
        public int Next(Func<int, bool> allowed)
        {
            if (allowed != null && !HasAny(allowed))
            {
                allowed = null;
            }

            if (_position >= _bag.Length || !TryMoveAllowedToFront(allowed))
            {
                Refill();
                TryMoveAllowedToFront(allowed);
            }

            _last = _bag[_position++];
            return _last;
        }

        private bool HasAny(Func<int, bool> allowed)
        {
            for (int i = 0; i < _bag.Length; i++)
            {
                if (allowed(i))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Torbanın kalanındaki ilk uygun oyunu sıranın başına alır; önce bir önceki turun oyunu dışındakilere bakar
        /// (arka arkaya aynı oyun gelmesin), yalnızca o uygunsa onu alır. Uygun yoksa false.
        /// </summary>
        private bool TryMoveAllowedToFront(Func<int, bool> allowed)
        {
            return TryMoveToFront(i => i != _last && (allowed == null || allowed(i)))
                   || TryMoveToFront(i => allowed == null || allowed(i));
        }

        private bool TryMoveToFront(Func<int, bool> match)
        {
            for (int i = _position; i < _bag.Length; i++)
            {
                if (match(_bag[i]))
                {
                    // Atlananların sırası korunur: seçilen öne alınır, aradakiler bir kayar.
                    int chosen = _bag[i];
                    Array.Copy(_bag, _position, _bag, _position + 1, i - _position);
                    _bag[_position] = chosen;
                    return true;
                }
            }

            return false;
        }

        private void Refill()
        {
            // Fisher-Yates karıştırma: her sıralama eşit olasılıklı.
            for (int i = _bag.Length - 1; i > 0; i--)
            {
                int j = _random.Next(i + 1);
                (_bag[i], _bag[j]) = (_bag[j], _bag[i]);
            }

            if (_bag.Length > 1 && _bag[0] == _last)
            {
                int swapWith = 1 + _random.Next(_bag.Length - 1);
                (_bag[0], _bag[swapWith]) = (_bag[swapWith], _bag[0]);
            }

            _position = 0;
        }
    }
}
