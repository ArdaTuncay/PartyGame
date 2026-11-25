using System;
using Kaos.Minigames.CokenZemin;
using Kaos.Player;
using Kaos.Player.Grab;
using UnityEngine;
using Random = System.Random;

namespace Kaos.Bots
{
    /// <summary>
    /// Çöken Zemin "Kolay" botu (F06 Adım 5, Öneri C): durmak tehlikeli olduğu için sürekli hareket eder.
    /// Yakındaki sağlam bir karoyu hedef seçer (komşuları sağlam olan, kenarda olmayan karoları tercih eder), yolu
    /// çökmemiş ve titremeyen karolardan geçiyorsa oraya yürür; varınca ya da hedef bozulunca yenisini seçer.
    /// Kolay olduğu için yavaş düşünür, tam hızla koşmaz, kimseyi tutmaz; tutulursa kurtulmak için yavaşça basar.
    /// İnsanla aynı InputFrame'i üretir; dünyayı BotSnapshot ve karo ızgarasından (herkesin gördüğü durum) okur.
    /// </summary>
    public sealed class FloorEasyBot : ICharacterInputSource
    {
        private const float MoveInput = 0.75f;          // Tam hız değil (Kolay).
        private const int MinTargetTiles = 1;           // Hedef uzaklığı (karo).
        private const int MaxTargetTiles = 5;
        private const float ArriveDistance = 0.35f;     // Hedefe bu kadar yaklaşınca yeni hedef (m).
        private const float MinThinkSeconds = 0.5f;     // Hedefi yeniden değerlendirme aralığı.
        private const float MaxThinkSeconds = 1.0f;
        private const float PathSampleStep = 0.3f;      // Yol kontrolünde örnek aralığı (m).
        private const float EscapePressSeconds = 0.18f;

        private readonly Random _random;
        private readonly float _step;
        private readonly TileGrid _grid;
        private readonly Func<BotSnapshot> _see;

        private int _targetTile = -1;
        private float _thinkTimer;
        private float _escapeTimer;
        private bool _grabWasHeld;
        private bool _lastResort;

        public FloorEasyBot(int seed, float stepSeconds, TileGrid grid, Func<BotSnapshot> see)
        {
            if (stepSeconds <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(stepSeconds));
            }

            _random = new Random(seed);
            _step = stepSeconds;
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            _see = see ?? throw new ArgumentNullException(nameof(see));
        }

        /// <summary>Şu anki hedef karo (-1: yok). Testler için.</summary>
        internal int TargetTile => _targetTile;

        public InputFrame ReadFrame()
        {
            BotSnapshot world = _see();
            InputFrame frame;
            switch (world.SelfAction)
            {
                case CharacterAction.Normal:
                    frame = new InputFrame { Move = Walk(world) };
                    break;
                case CharacterAction.Holding:
                    // Kolay bot kimseyi bilerek tutmaz; elinde biri varsa hemen bırakıp yoluna devam eder.
                    frame = new InputFrame { Move = Walk(world), GrabHeld = !_grabWasHeld };
                    break;
                case CharacterAction.Held:
                    frame = Escape();
                    break;
                default:
                    frame = default;
                    break;
            }

            _grabWasHeld = frame.GrabHeld;
            return frame;
        }

        private Vector2 Walk(BotSnapshot world)
        {
            int floor = _grid.FloorAt(world.SelfHeight);
            if (floor < 0)
            {
                return Vector2.zero; // Düşüyor.
            }

            _thinkTimer -= _step;
            // Titreyen hedef yalnızca son çare olarak seçilir; her düşünme anında daha iyisi aranır.
            bool targetBroken = _targetTile < 0 || _targetTile / _grid.TilesPerFloor != floor ||
                                _grid.GetState(_targetTile) == TileState.Collapsed;
            bool targetTrembling = !targetBroken && _grid.GetState(_targetTile) == TileState.Trembling;
            Vector2 toTarget = targetBroken ? Vector2.zero : _grid.TileCenter(_targetTile, out _) - world.SelfPosition;
            // Hedef karoya adım atınca (karo bizim yüzümüzden titremeye başlar) hemen sonraki hedefe geçilir: durmak yok.
            bool arrived = !targetBroken &&
                           (toTarget.magnitude < ArriveDistance || _grid.TileAt(floor, world.SelfPosition) == _targetTile);

            if (targetBroken || arrived || _thinkTimer <= 0f || (targetTrembling && !_lastResort) ||
                !PathIsClear(floor, world.SelfPosition, _targetTile, allowTrembling: _lastResort))
            {
                _thinkTimer = MinThinkSeconds + (float)_random.NextDouble() * (MaxThinkSeconds - MinThinkSeconds);
                // Önce yakında, yoksa bütün katta sağlam hedef ara; o da yoksa titreyen bir karoya geç (durmak = düşmek).
                _targetTile = ChooseTarget(floor, world.SelfPosition, MaxTargetTiles, allowTrembling: false);
                if (_targetTile < 0)
                {
                    _targetTile = ChooseTarget(floor, world.SelfPosition, _grid.Settings.TilesPerSide * 2, allowTrembling: false);
                }

                _lastResort = false;
                if (_targetTile < 0)
                {
                    _targetTile = ChooseTarget(floor, world.SelfPosition, 2, allowTrembling: true);
                    _lastResort = _targetTile >= 0;
                }

                if (_targetTile < 0)
                {
                    return Vector2.zero;
                }

                toTarget = _grid.TileCenter(_targetTile, out _) - world.SelfPosition;
            }

            return toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized * MoveInput : Vector2.zero;
        }

        private int ChooseTarget(int floor, Vector2 position, int maxTiles, bool allowTrembling)
        {
            int best = -1;
            float bestScore = float.MinValue;
            int here = _grid.TileAt(floor, position);
            int n = _grid.Settings.TilesPerSide;
            float tileSize = _grid.Settings.TileSize;

            for (int tile = floor * _grid.TilesPerFloor; tile < (floor + 1) * _grid.TilesPerFloor; tile++)
            {
                TileState state = _grid.GetState(tile);
                if (tile == here || state == TileState.Collapsed || (state == TileState.Trembling && !allowTrembling))
                {
                    continue;
                }

                Vector2 center = _grid.TileCenter(tile, out _);
                float distanceInTiles = Vector2.Distance(center, position) / tileSize;
                if (distanceInTiles < MinTargetTiles - 0.01f || distanceInTiles > maxTiles + 0.01f)
                {
                    continue;
                }

                if (!PathIsClear(floor, position, tile, allowTrembling))
                {
                    continue;
                }

                int inFloor = tile % _grid.TilesPerFloor;
                int column = inFloor % n;
                int row = inFloor / n;
                bool onEdge = column == 0 || row == 0 || column == n - 1 || row == n - 1;
                // Açıklık: hedefin çevresindeki (5×5) sağlam karo sayısı → bot çıkmaz köşelere değil açık alanlara yönelir.
                float score = SolidAround(floor, center, tileSize, 2) + (float)_random.NextDouble() * 3f - (onEdge ? 6f : 0f)
                              - (distanceInTiles > MaxTargetTiles ? distanceInTiles * 0.5f : 0f);
                if (state == TileState.Trembling)
                {
                    // Son çare: en geç titremeye başlayan (çökmesine en çok süre kalan) karo açık ara önce gelir.
                    score += _grid.TrembleStartTick(tile) * 100f;
                }
                if (score > bestScore)
                {
                    bestScore = score;
                    best = tile;
                }
            }

            return best;
        }

        private int SolidAround(int floor, Vector2 center, float tileSize, int reach)
        {
            int count = 0;
            for (int dx = -reach; dx <= reach; dx++)
            {
                for (int dz = -reach; dz <= reach; dz++)
                {
                    if (dx == 0 && dz == 0)
                    {
                        continue;
                    }

                    int neighbour = _grid.TileAt(floor, center + new Vector2(dx, dz) * tileSize);
                    if (neighbour >= 0 && _grid.GetState(neighbour) == TileState.Solid)
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        /// <summary>Düz yol, bulunulan karodan sonra yalnızca sağlam karolardan mı geçiyor?</summary>
        private bool PathIsClear(int floor, Vector2 from, int targetTile, bool allowTrembling = false)
        {
            if (targetTile < 0)
            {
                return false;
            }

            int here = _grid.TileAt(floor, from);
            Vector2 to = _grid.TileCenter(targetTile, out _);
            float length = Vector2.Distance(from, to);
            int samples = Mathf.Max(1, Mathf.CeilToInt(length / PathSampleStep));
            for (int i = 1; i <= samples; i++)
            {
                int tile = _grid.TileAt(floor, Vector2.Lerp(from, to, i / (float)samples));
                if (tile == here)
                {
                    continue;
                }

                if (tile < 0 || _grid.GetState(tile) == TileState.Collapsed ||
                    (!allowTrembling && _grid.GetState(tile) != TileState.Solid))
                {
                    return false;
                }
            }

            return true;
        }

        private InputFrame Escape()
        {
            _escapeTimer -= _step;
            if (_escapeTimer <= 0f && !_grabWasHeld)
            {
                _escapeTimer = EscapePressSeconds;
                return new InputFrame { GrabHeld = true };
            }

            return default;
        }
    }
}
