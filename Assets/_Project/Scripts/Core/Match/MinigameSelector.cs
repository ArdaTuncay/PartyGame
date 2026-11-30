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
        public int Next()
        {
            if (_position >= _bag.Length)
            {
                Refill();
            }

            _last = _bag[_position++];
            return _last;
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
