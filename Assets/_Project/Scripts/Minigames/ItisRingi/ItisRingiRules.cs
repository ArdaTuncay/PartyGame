using System;
using System.Collections.Generic;
using Kaos.Match;

namespace Kaos.Minigames.ItisRingi
{
    /// <summary>
    /// Bir İtiş Ringi turunun kuralları (F05 Adım 2, vizyon 7.3): halkalar takvime göre düşer, platformdan düşüp
    /// elenme yüksekliğinin altına inen elenir, en fazla 1 kişi kalınca ya da süre dolunca tur biter.
    /// Süre dolunca ayakta kalanlar ortak 1. olur. Unity'ye ve ağa bağlı değildir: ağda host her tick'te
    /// karakterlerin yüksekliğini bildirir ve Advance'i çağırır; halka durumu da buradan okunur.
    /// </summary>
    public sealed class ItisRingiRules
    {
        private readonly ItisRingiSettings _settings;
        private readonly EliminationTracker _tracker;
        private readonly float _timeLimit;

        /// <param name="timeLimitSeconds">Mini oyun tanımındaki süre sınırı; 0 = sınırsız (yalnızca son kalan kazanır).</param>
        public ItisRingiRules(ItisRingiSettings settings, IEnumerable<int> players, float timeLimitSeconds)
        {
            _settings = settings != null ? settings : throw new ArgumentNullException(nameof(settings));
            if (timeLimitSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(timeLimitSeconds));
            }

            _timeLimit = timeLimitSeconds;
            _tracker = new EliminationTracker(players);
            Schedule = new RingShrinkSchedule(settings);
        }

        public RingShrinkSchedule Schedule { get; }

        /// <summary>Oyunun başından geçen süre (sn).</summary>
        public float Elapsed { get; private set; }

        public bool IsTimeUp => _timeLimit > 0f && Elapsed >= _timeLimit;

        public bool IsFinished => _tracker.IsFinished(IsTimeUp);

        public IReadOnlyList<int> Alive => _tracker.Alive;

        public bool IsAlive(int playerId) => _tracker.IsAlive(playerId);

        /// <summary>Süreyi ilerletir (ağda: tick süresi kadar). Tur bittikten sonra süre artmaz.</summary>
        public void Advance(float deltaSeconds)
        {
            if (deltaSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds));
            }

            if (!IsFinished)
            {
                Elapsed += deltaSeconds;
            }
        }

        /// <summary>
        /// Karakterin yüksekliğini bildirir; elenme yüksekliğinin altındaysa elenir. Elendiyse true.
        /// Tur bittikten sonra kimse elenmez (sonuç değişmesin).
        /// </summary>
        public bool ReportHeight(int playerId, float height, int tick)
        {
            if (IsFinished || height >= _settings.EliminationHeight)
            {
                return false;
            }

            return _tracker.Eliminate(playerId, tick);
        }

        /// <summary>Oyuncu oyundan koptu ve yerini bot almadıysa elenmiş sayılır (ağ katmanı karar verir).</summary>
        public bool EliminateDisconnected(int playerId, int tick)
        {
            return !IsFinished && _tracker.Eliminate(playerId, tick);
        }

        /// <summary>Tur sonucu: MatchFlow.ReportRoundResult'a verilir.</summary>
        public IReadOnlyList<PlayerPlacement> BuildRanking()
        {
            if (!IsFinished)
            {
                throw new InvalidOperationException("Tur bitmeden sıralama istenemez.");
            }

            return _tracker.BuildRanking();
        }
    }
}
