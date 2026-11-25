using System;
using System.Collections.Generic;
using Kaos.Match;

namespace Kaos.Minigames.ItisRingi
{
    /// <summary>
    /// Bir İtiş Ringi turunun kuralları (F05 Adım 2, vizyon 7.3): halkalar takvime göre düşer, platformdan düşüp
    /// elenme yüksekliğinin altına inen elenir, en fazla 1 kişi kalınca tur biter.
    /// Süre dolunca (karar 2026-11-25, ani ölüm): ortadaki daire de titreyip düşer, en son düşen kazanır; aynı anda düşenler
    /// aynı sırayı paylaşır. Ani ölüm kapalıysa süre dolunca kalanlar ortak 1. olur.
    /// Unity'ye ve ağa bağlı değildir: ağda host her tick'te karakterlerin yüksekliğini bildirir ve Advance'i çağırır.
    /// </summary>
    public sealed class ItisRingiRules
    {
        private readonly ItisRingiSettings _settings;
        private readonly EliminationTracker _tracker;
        private readonly float _timeLimit;

        /// <summary>Ani ölümde ortadaki daire düştükten sonra en fazla bu kadar beklenir (güvenlik sınırı, sn).</summary>
        private const float SuddenDeathFailsafe = 30f;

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

        private bool UsesSuddenDeath => _settings.SuddenDeath && _timeLimit > 0f;

        /// <summary>
        /// Tur bitti mi? Ani ölümde süre dolması turu bitirmez (ortadaki daire düşer, son kalan belirlenir);
        /// yalnızca çok uzarsa güvenlik sınırıyla biter.
        /// </summary>
        public bool IsFinished => _tracker.IsFinished(TimeUpForFinish);

        private bool TimeUpForFinish => UsesSuddenDeath ? Elapsed >= _timeLimit + SuddenDeathFailsafe : IsTimeUp;

        /// <summary>Ortadaki dairenin düştüğü an (sn); ani ölüm yoksa sonsuz.</summary>
        public float CenterFallTime => UsesSuddenDeath ? _timeLimit : float.PositiveInfinity;

        public bool IsCenterFallen(float elapsed) => elapsed >= CenterFallTime;

        public bool IsCenterTrembling(float elapsed) =>
            !IsCenterFallen(elapsed) && elapsed >= CenterFallTime - _settings.WarningSeconds;

        /// <summary>Üzerinde durulabilen yarıçap: ortadaki daire de düştüyse 0.</summary>
        public float StandingRadius(float elapsed) => IsCenterFallen(elapsed) ? 0f : Schedule.StandingRadius(elapsed);

        /// <summary>Botlar için güvenli yarıçap: ortadaki daire titrerken/düşmüşken 0 (kaçacak yer yok).</summary>
        public float SafeRadius(float elapsed) =>
            IsCenterFallen(elapsed) || IsCenterTrembling(elapsed) ? 0f : Schedule.SafeRadius(elapsed);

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
            if (height >= _settings.EliminationHeight || !_tracker.AcceptsElimination(tick, TimeUpForFinish))
            {
                return false;
            }

            return _tracker.Eliminate(playerId, tick);
        }

        /// <summary>Oyuncu oyundan koptu ve yerini bot almadıysa elenmiş sayılır (ağ katmanı karar verir).</summary>
        public bool EliminateDisconnected(int playerId, int tick)
        {
            return _tracker.AcceptsElimination(tick, TimeUpForFinish) && _tracker.Eliminate(playerId, tick);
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
