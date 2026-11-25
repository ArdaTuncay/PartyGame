using System;
using System.Collections.Generic;
using System.Linq;
using Kaos.Match;

namespace Kaos.Minigames
{
    /// <summary>
    /// "Son kalan kazanır" türü mini oyunların ortak eleme kaydı (İtiş Ringi, Çöken Zemin, Sıcak Bomba).
    /// Kim hangi tick'te elendi, tutar; aynı tick'te elenenler aynı sırayı paylaşır (vizyon Bölüm 4).
    /// Bitiş: en fazla 1 kişi ayakta kaldıysa ya da süre dolduysa. Sıralama RankingCalculator ile çıkar.
    /// Unity'ye ve ağa bağlı değildir; ağda yalnızca host işletir.
    /// </summary>
    public sealed class EliminationTracker
    {
        private readonly List<int> _alive;
        private readonly List<EliminationRecord> _eliminations = new List<EliminationRecord>();

        public EliminationTracker(IEnumerable<int> players)
        {
            _alive = (players ?? throw new ArgumentNullException(nameof(players))).ToList();
            if (_alive.Count == 0)
            {
                throw new ArgumentException("En az bir oyuncu gerekir.", nameof(players));
            }

            if (_alive.Distinct().Count() != _alive.Count)
            {
                throw new ArgumentException("Aynı oyuncu iki kez verildi.", nameof(players));
            }
        }

        /// <summary>Oyuna başlayan oyuncu sayısı. Tek kişiyle başlayan kayıt (deneme) "1 kişi kaldı" diye hemen bitmez; yalnızca süre dolunca biter.</summary>
        public int StartingPlayerCount => _alive.Count + _eliminations.Count;

        public IReadOnlyList<int> Alive => _alive;

        public IReadOnlyList<EliminationRecord> Eliminations => _eliminations;

        public bool IsAlive(int playerId) => _alive.Contains(playerId);

        /// <summary>Oyuncuyu eler. Zaten elenmiş ya da bu oyunda olmayan oyuncu için false döner (iki kez düşme sayılmaz).</summary>
        public bool Eliminate(int playerId, int tick)
        {
            if (_eliminations.Count > 0 && tick < _eliminations[_eliminations.Count - 1].Tick)
            {
                throw new ArgumentException("Elemeler zaman sırasıyla bildirilmeli (tick geriye gidemez).", nameof(tick));
            }

            if (!_alive.Remove(playerId))
            {
                return false;
            }

            _eliminations.Add(new EliminationRecord(playerId, tick));
            return true;
        }

        /// <summary>Oyun bitti mi? Çok oyunculu başladıysa en fazla 1 kişi kalınca; her durumda süre dolunca.</summary>
        public bool IsFinished(bool timeUp)
        {
            return timeUp || (StartingPlayerCount > 1 && _alive.Count <= 1);
        }

        /// <summary>
        /// Bu tick'te eleme kabul edilir mi? Oyun bitmediyse evet. "En fazla 1 kişi kaldı" diye bu tick'te bittiyse de evet:
        /// aynı anda düşen son oyuncular sırayla bildirilir ve hepsi aynı sırayı paylaşmalıdır (vizyon Bölüm 4).
        /// </summary>
        public bool AcceptsElimination(int tick, bool timeUp)
        {
            if (!IsFinished(timeUp))
            {
                return true;
            }

            return !timeUp && _eliminations.Count > 0 && _eliminations[_eliminations.Count - 1].Tick == tick;
        }

        /// <summary>Sıralama: ayakta kalanlar ortak 1., sonra en geç düşenden en erken düşene.</summary>
        public IReadOnlyList<PlayerPlacement> BuildRanking()
        {
            return RankingCalculator.FromEliminations(_alive, _eliminations);
        }
    }
}
