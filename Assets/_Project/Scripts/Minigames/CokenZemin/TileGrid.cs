using System;
using UnityEngine;

namespace Kaos.Minigames.CokenZemin
{
    /// <summary>Bir karonun durumu. Ağda bir bayt olarak saklanır (F06 tasarım: tek NetworkArray&lt;byte&gt;).</summary>
    public enum TileState : byte
    {
        Solid = 0,
        Trembling = 1,
        Collapsed = 2,
    }

    /// <summary>
    /// Çöken Zemin karo ızgarası (F06 Adım 2'nin mantığı): her karonun durumu ve titremeye başladığı tick.
    /// Basılan sağlam karo titremeye başlar, collapseDelay sonra çöker, çöken geri gelmez.
    /// Hangi karoya basıldığı ızgara matematiğiyle bulunur (raycast gerekmez). Zaman tick'le ölçülür:
    /// ağda herkes aynı karoyu aynı tick'te çökmüş görür. Unity bileşenlerine bağlı değildir.
    /// Karo numarası: kat * (n*n) + satır * n + sütun; sütun x yönünde, satır z yönünde, ızgara merkezi (0, 0).
    /// </summary>
    public sealed class TileGrid
    {
        private readonly CokenZeminSettings _settings;
        private readonly TileState[] _states;
        private readonly int[] _trembleStartTicks;
        private readonly int _collapseTicks;

        /// <param name="tickSeconds">Bir simülasyon adımının süresi (ağda tick süresi).</param>
        public TileGrid(CokenZeminSettings settings, float tickSeconds)
        {
            _settings = settings != null ? settings : throw new ArgumentNullException(nameof(settings));
            if (tickSeconds <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(tickSeconds));
            }

            TilesPerFloor = settings.TilesPerSide * settings.TilesPerSide;
            TileCount = TilesPerFloor * settings.FloorCount;
            _states = new TileState[TileCount];
            _trembleStartTicks = new int[TileCount];
            _collapseTicks = Mathf.Max(1, Mathf.RoundToInt(settings.CollapseDelay / tickSeconds));
            TickSeconds = tickSeconds;
        }

        public CokenZeminSettings Settings => _settings;
        public int TileCount { get; }
        public int TilesPerFloor { get; }
        public float TickSeconds { get; }

        /// <summary>Titremeden çökmeye kadar geçen tick sayısı.</summary>
        public int CollapseTicks => _collapseTicks;

        /// <summary>Izgaranın en son ilerletildiği tick (Advance).</summary>
        public int CurrentTick { get; private set; }

        /// <summary>Titreyen karonun çökmesine kalan süre (sn); sağlamsa sonsuz, çökmüşse 0.</summary>
        public float SecondsUntilCollapse(int tile)
        {
            switch (_states[tile])
            {
                case TileState.Solid:
                    return float.PositiveInfinity;
                case TileState.Trembling:
                    return (_trembleStartTicks[tile] + _collapseTicks - CurrentTick) * TickSeconds;
                default:
                    return 0f;
            }
        }

        public TileState GetState(int tile) => _states[tile];

        public int TrembleStartTick(int tile) => _trembleStartTicks[tile];

        /// <summary>Karonun çöktüğü tick (titremedi ise -1).</summary>
        public int CollapseTick(int tile) => _states[tile] == TileState.Solid ? -1 : _trembleStartTicks[tile] + _collapseTicks;

        /// <summary>Üstünde durulabilir mi? Titreyen karo henüz çökmediği için durulabilir.</summary>
        public bool IsStandable(int tile) => tile >= 0 && _states[tile] != TileState.Collapsed;

        /// <summary>Kattaki bir noktanın (x, z) üstünde olduğu karo; ızgara dışındaysa -1.</summary>
        public int TileAt(int floor, Vector2 position)
        {
            if (floor < 0 || floor >= _settings.FloorCount)
            {
                return -1;
            }

            float half = _settings.GridWidth * 0.5f;
            int column = Mathf.FloorToInt((position.x + half) / _settings.TileSize);
            int row = Mathf.FloorToInt((position.y + half) / _settings.TileSize);
            int n = _settings.TilesPerSide;
            if (column < 0 || column >= n || row < 0 || row >= n)
            {
                return -1;
            }

            return floor * TilesPerFloor + row * n + column;
        }

        /// <summary>Karonun merkezi (x, z) ve katı.</summary>
        public Vector2 TileCenter(int tile, out int floor)
        {
            floor = tile / TilesPerFloor;
            int inFloor = tile % TilesPerFloor;
            int n = _settings.TilesPerSide;
            float half = _settings.GridWidth * 0.5f;
            float x = -half + (inFloor % n + 0.5f) * _settings.TileSize;
            float z = -half + (inFloor / n + 0.5f) * _settings.TileSize;
            return new Vector2(x, z);
        }

        /// <summary>
        /// Ayak yüksekliğinden bulunulan kat: üst yüzü ayağın biraz altında ya da hizasında olan en yüksek kat.
        /// Hiçbir katın üstünde değilse (en alt katın altına düştüyse) -1.
        /// </summary>
        public int FloorAt(float feetHeight)
        {
            const float tolerance = 0.25f;
            for (int floor = _settings.FloorCount - 1; floor >= 0; floor--)
            {
                if (feetHeight >= _settings.FloorHeight(floor) - tolerance)
                {
                    return floor;
                }
            }

            return -1;
        }

        /// <summary>
        /// Bir oyuncu karoya bastı (host her tick, yerdeki her oyuncu için çağırır). Sağlam karo titremeye başlar.
        /// Yeni titremeye başladıysa true.
        /// </summary>
        public bool StepOn(int tile, int tick)
        {
            if (tile < 0 || _states[tile] != TileState.Solid)
            {
                return false;
            }

            _states[tile] = TileState.Trembling;
            _trembleStartTicks[tile] = tick;
            return true;
        }

        /// <summary>Zamanı ilerletir: süresi dolan titreyen karolar çöker. Bu tick'te çöken karo sayısını döndürür.</summary>
        public int Advance(int tick)
        {
            CurrentTick = Math.Max(CurrentTick, tick);
            int collapsed = 0;
            for (int i = 0; i < _states.Length; i++)
            {
                if (_states[i] == TileState.Trembling && tick - _trembleStartTicks[i] >= _collapseTicks)
                {
                    _states[i] = TileState.Collapsed;
                    collapsed++;
                }
            }

            return collapsed;
        }

        /// <summary>Bir kattaki çökmemiş karo sayısı.</summary>
        public int StandableCount(int floor)
        {
            int count = 0;
            for (int i = floor * TilesPerFloor; i < (floor + 1) * TilesPerFloor; i++)
            {
                if (_states[i] != TileState.Collapsed)
                {
                    count++;
                }
            }

            return count;
        }
    }
}
