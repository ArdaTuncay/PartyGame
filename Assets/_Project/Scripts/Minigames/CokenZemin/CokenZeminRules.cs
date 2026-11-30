using System;
using System.Collections.Generic;
using Kaos.Match;
using UnityEngine;

namespace Kaos.Minigames.CokenZemin
{
    /// <summary>
    /// Bir Çöken Zemin turunun kuralları (F06 Adım 2-3, vizyon 7.2): yerdeki oyuncunun bastığı karo titrer ve çöker;
    /// üst kattan düşen alt kata iner (ayrıca bir şey yapılmaz, fizik indirir), en alttan düşüp elenme yüksekliğinin
    /// altına inen elenir. En fazla 1 kişi kalınca ya da süre dolunca biter; süre dolunca kalanlar ortak 1.
    /// Fırlatılan oyuncu bir karoya inince (yere değince) o karoya basmış sayılır (F06 Adım 4).
    /// Unity bileşenlerine ve ağa bağlı değildir: ağda host her tick'te oyuncuları bildirir ve Advance'i çağırır.
    /// </summary>
    public sealed class CokenZeminRules
    {
        private readonly CokenZeminSettings _settings;
        private readonly EliminationTracker _tracker;
        private readonly float _timeLimit;
        private readonly int _startTick;
        private int _lastTick;

        /// <param name="timeLimitSeconds">Mini oyun tanımındaki süre sınırı; 0 = sınırsız.</param>
        /// <param name="startTick">Oyunun başladığı tick.</param>
        public CokenZeminRules(CokenZeminSettings settings, IEnumerable<int> players, float timeLimitSeconds,
            float tickSeconds, int startTick = 0)
        {
            _settings = settings != null ? settings : throw new ArgumentNullException(nameof(settings));
            if (timeLimitSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(timeLimitSeconds));
            }

            _timeLimit = timeLimitSeconds;
            _startTick = startTick;
            _lastTick = startTick;
            _tracker = new EliminationTracker(players);
            Grid = new TileGrid(settings, tickSeconds);
        }

        public TileGrid Grid { get; }

        /// <summary>Oyunun başından geçen süre (sn).</summary>
        public float Elapsed => (_lastTick - _startTick) * Grid.TickSeconds;

        public bool IsTimeUp => _timeLimit > 0f && Elapsed >= _timeLimit;

        public bool IsFinished => _tracker.IsFinished(IsTimeUp);

        public IReadOnlyList<int> Alive => _tracker.Alive;

        public bool IsAlive(int playerId) => _tracker.IsAlive(playerId);

        /// <summary>Zamanı bu tick'e getirir: süresi dolan karolar çöker. Tur bitince zaman durur.</summary>
        public void Advance(int tick)
        {
            if (tick < _lastTick)
            {
                throw new ArgumentException("Tick geriye gidemez.", nameof(tick));
            }

            if (IsFinished)
            {
                return;
            }

            _lastTick = tick;
            Grid.Advance(tick);
        }

        /// <summary>
        /// Oyuncunun ayak konumunu bildirir. Yerdeyse ayağının altındaki karo titremeye başlar;
        /// elenme yüksekliğinin altındaysa elenir (elendiyse true). Tur bittikten sonra hiçbir şey değişmez.
        /// </summary>
        public bool ReportPlayer(int playerId, Vector3 feet, bool grounded, int tick)
        {
            if (!_tracker.IsAlive(playerId))
            {
                return false;
            }

            if (feet.y < _settings.EliminationHeight)
            {
                // Aynı tick'te düşen son oyuncular, tur o tick'te bitse de aynı sırayı paylaşır.
                return _tracker.AcceptsElimination(tick, IsTimeUp) && _tracker.Eliminate(playerId, tick);
            }

            if (IsFinished)
            {
                return false;
            }

            if (grounded)
            {
                int floor = Grid.FloorAt(feet.y);
                Grid.StepOn(Grid.TileAt(floor, new Vector2(feet.x, feet.z)), tick);
            }

            return false;
        }

        /// <summary>Oyuncu koptu ve yerini bot almadıysa elenmiş sayılır (ağ katmanı karar verir).</summary>
        public bool EliminateDisconnected(int playerId, int tick)
        {
            return _tracker.AcceptsElimination(tick, IsTimeUp) && _tracker.Eliminate(playerId, tick);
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
