using System;
using Kaos.Minigames.CokenZemin;
using Kaos.Player;
using Kaos.Player.Grab;
using UnityEngine;
using Random = System.Random;

namespace Kaos.Bots
{
    /// <summary>
    /// Çöken Zemin botu (F06 Adım 5, F08 Adım 5): durmak tehlikeli olduğu için sürekli hareket eder.
    /// Yakındaki sağlam bir karoyu hedef seçer (açık alanları tercih eder, kenarda beklemez), yolu çökmemiş ve titremeyen
    /// karolardan geçiyorsa oraya yürür; titreyen karodan ancak süresi yetiyorsa geçer; sıkışınca çukurun üstünden zıplar.
    /// Zorluk (BotDifficulty) tepki hızını, koşma hızını, hata payını ve kurtulma hızını belirler. Orta/Zor ayrıca ana taktiği
    /// kullanır (vizyon 7.2): yakındaki rakibi tutup en yakın çukura/titreyen karoya doğru fırlatır.
    /// İnsanla aynı InputFrame'i üretir; dünyayı BotSnapshot ve karo ızgarasından (herkesin gördüğü durum) okur.
    /// </summary>
    public sealed class FloorBot : ICharacterInputSource
    {
        private const int MinTargetTiles = 1;           // Hedef uzaklığı (karo).
        private const int MaxTargetTiles = 5;
        private const float ArriveDistance = 0.35f;     // Hedefe bu kadar yaklaşınca yeni hedef (m).
        private const float PathSampleStep = 0.3f;      // Yol kontrolünde örnek aralığı (m).
        private const float ExpectedSpeed = 3.5f;       // Yol süresini tahmin etmek için varsayılan yürüme hızı (m/sn).
        private const float SafetyMargin = 0.15f;       // Titreyen karodan geçerken bırakılan pay (sn).
        private const float JumpReachTiles = 2.5f;      // Sıkışınca zıplayarak ulaşmayı denediği en uzak karo.
        private const float JumpLookAhead = 0.45f;      // Önündeki boşluğu bu kadar ileriden görünce zıplar (m).
        private const float AttackRange = 2.5f;         // Taktik: bu mesafedeki rakibe saldırmayı düşünür (m).
        private const float HoleSearchRange = 5f;       // Taktik: fırlatma yönü için çukur arama uzaklığı (m).
        private const float AimSeconds = 0.25f;         // Tuttuktan sonra çukura dönme süresi (Kolay; hızlı seviyede kısalır).
        private const float ThriftyMoveInput = 0.55f;   // Taktik: tutumlu yürüme (daha az karo çöktürür, karodan yine 1 sn'den önce çıkar).

        private enum ThrowStep
        {
            None,
            Aim,
            Charge,
        }

        private readonly Random _random;
        private readonly float _step;
        private readonly TileGrid _grid;
        private readonly GrabThrowSettings _grab;
        private readonly BotDifficulty _difficulty;
        private readonly Func<BotSnapshot> _see;

        private int _targetTile = -1;
        private float _thinkTimer;
        private float _escapeTimer;
        private bool _grabWasHeld;
        private bool _jumpWasHeld;
        private bool _lastResort;
        private bool _jumping;
        private bool _attacking;
        private ThrowStep _throwStep;
        private float _throwTimer;
        private float _chargeTarget;
        private Vector2 _throwDirection;
        private float _holeDistance;
        private System.Collections.Generic.IReadOnlyList<Vector2> _rivalsForChoice;

        public FloorBot(int seed, float stepSeconds, TileGrid grid, GrabThrowSettings grabSettings, BotDifficulty difficulty,
            Func<BotSnapshot> see)
        {
            if (stepSeconds <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(stepSeconds));
            }

            _random = new Random(seed);
            _step = stepSeconds;
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            _grab = grabSettings != null ? grabSettings : throw new ArgumentNullException(nameof(grabSettings));
            _difficulty = difficulty != null ? difficulty : throw new ArgumentNullException(nameof(difficulty));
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
                    _throwStep = ThrowStep.None;
                    frame = TryAttack(world, out InputFrame attack)
                        ? attack
                        : new InputFrame { Move = Walk(world, out bool jump), JumpHeld = jump };
                    break;
                case CharacterAction.Holding:
                    frame = ThrowTowardHole(world);
                    break;
                case CharacterAction.Held:
                    frame = Escape();
                    break;
                default:
                    frame = default;
                    break;
            }

            _grabWasHeld = frame.GrabHeld;
            _jumpWasHeld = frame.JumpHeld;
            return frame;
        }

        private Vector2 Walk(BotSnapshot world, out bool jump)
        {
            jump = false;
            _rivalsForChoice = world.Rivals;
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

            if (_jumping && !targetBroken && !arrived)
            {
                // Sıkışınca seçilen atlama hedefine yürü; çukurun kenarına gelince zıpla.
                return JumpToward(floor, world.SelfPosition, toTarget, out jump);
            }

            _jumping = false;
            // Düşünme anı: saldırı niyeti yenilenir. Geçerli hedef yalnızca bozulunca/varınca/yol kapanınca değişir;
            // aksi hâlde hızlı düşünen bot hedefini sürekli değiştirip zikzak çizer (F08 sık hatalar: "olduğu yerde titriyor").
            bool rethink = _thinkTimer <= 0f;
            if (rethink)
            {
                _thinkTimer = _difficulty.NextThinkDelay(_random);
                // Taktik (Orta/Zor): saldırmaya niyetlenebilir. Saniyedeki niyet karar sıklığından bağımsız olsun.
                _attacking = _difficulty.UsesTactics &&
                             _random.NextDouble() < _difficulty.Aggression * 0.5 * (_difficulty.ReactionSeconds / 0.6f);
            }

            if (targetBroken || arrived || (rethink && _lastResort) || (targetTrembling && !_lastResort) ||
                !PathIsClear(floor, world.SelfPosition, _targetTile, allowTrembling: _lastResort))
            {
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
                    // Yürüyerek çıkış yok (etraf çökmüş): en yakın sağlam karoya zıplayarak geç.
                    _targetTile = NearestSolid(floor, world.SelfPosition, JumpReachTiles);
                    if (_targetTile < 0)
                    {
                        // Zıplanacak yer de yok: zamanlama yetmese bile en uzun dayanacak titreyen karoya yürü.
                        _targetTile = ChooseTarget(floor, world.SelfPosition, 2, allowTrembling: true, strictTiming: false);
                        _lastResort = _targetTile >= 0;
                        if (_targetTile < 0)
                        {
                            return Vector2.zero;
                        }

                        toTarget = _grid.TileCenter(_targetTile, out _) - world.SelfPosition;
                        return toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized * _difficulty.MoveInput : Vector2.zero;
                    }

                    _jumping = true;
                    toTarget = _grid.TileCenter(_targetTile, out _) - world.SelfPosition;
                    return JumpToward(floor, world.SelfPosition, toTarget, out jump);
                }

                toTarget = _grid.TileCenter(_targetTile, out _) - world.SelfPosition;
            }

            return toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized * WalkInput() : Vector2.zero;
        }

        /// <summary>Normal yürüyüş hızı: Orta/Zor zemini tutumlu kullanır (son çarede tam hız).</summary>
        private float WalkInput()
        {
            return _difficulty.UsesTactics && !_lastResort ? Mathf.Min(_difficulty.MoveInput, ThriftyMoveInput) : _difficulty.MoveInput;
        }

        /// <summary>Taktik: niyetliyse ve yakında rakip varsa ona yürü; menzile girince tut. Yol güvenli değilse vazgeç.</summary>
        private bool TryAttack(BotSnapshot world, out InputFrame frame)
        {
            frame = default;
            if (!_attacking)
            {
                return false;
            }

            int floor = _grid.FloorAt(world.SelfHeight);
            int target = Nearest(world, out float distance);
            if (floor < 0 || target < 0 || distance > AttackRange)
            {
                return false;
            }

            if (!HasHoleNear(floor, world.Rivals[target]))
            {
                return false; // Yakında çukur yoksa fırlatmak işe yaramaz; yoluna devam.
            }

            Vector2 toRival = (world.Rivals[target] - world.SelfPosition).normalized;
            int ahead = _grid.TileAt(floor, world.SelfPosition + toRival * 0.6f);
            if (_grid.GetState(Math.Max(0, ahead)) == TileState.Collapsed || ahead < 0)
            {
                _attacking = false; // Önü çukur: saldırı iptal.
                return false;
            }

            _thinkTimer -= _step;
            if (distance <= _grab.GrabRadius * 0.9f)
            {
                frame = new InputFrame { Move = toRival * 0.3f, GrabHeld = !_grabWasHeld };
                if (frame.GrabHeld)
                {
                    _attacking = false; // Bir kez dener; tutamadıysa yoluna devam eder.
                }

                return true;
            }

            frame = new InputFrame { Move = toRival * _difficulty.MoveInput };
            return true;
        }

        /// <summary>Elinde biri varken: en yakın çukura/titreyen karoya dönüp (yoksa merkezden dışarı) fırlat.</summary>
        private InputFrame ThrowTowardHole(BotSnapshot world)
        {
            switch (_throwStep)
            {
                case ThrowStep.None:
                    _throwStep = ThrowStep.Aim;
                    // Tutulan hızlı basarsa ~0,6 sn'de kurtulur: nişan süresi tepki hızıyla kısalır.
                    _throwTimer = AimSeconds * (_difficulty.ReactionSeconds / 0.6f);
                    _throwDirection = HoleDirection(world, out _holeDistance);
                    float error = ((float)_random.NextDouble() * 2f - 1f) * _difficulty.AimErrorDegrees * Mathf.Deg2Rad;
                    _throwDirection = Rotate(_throwDirection, error);
                    return new InputFrame { Move = _throwDirection * 0.3f };
                case ThrowStep.Aim:
                    _throwTimer -= _step;
                    if (_throwTimer <= 0f)
                    {
                        _throwStep = ThrowStep.Charge;
                        float charge = _difficulty.MinCharge + (float)_random.NextDouble() * (_difficulty.MaxCharge - _difficulty.MinCharge);
                        if (_difficulty.UsesTactics)
                        {
                            // Çukura yetecek kadar: uzun doldurmak rakibe kurtulma süresi verir.
                            charge = Mathf.Clamp(_holeDistance / HoleSearchRange, 0.15f, _difficulty.MaxCharge);
                        }

                        _chargeTarget = _grab.ChargeTime * charge;
                        _throwTimer = 0f;
                    }

                    return new InputFrame { Move = _throwDirection * 0.3f };
                default:
                    _throwTimer += _step;
                    if (_throwTimer >= _chargeTarget)
                    {
                        _throwStep = ThrowStep.None;
                        return new InputFrame { Move = _throwDirection * 0.3f }; // Bırak → fırlat.
                    }

                    return new InputFrame { Move = _throwDirection * 0.3f, GrabHeld = true };
            }
        }

        private Vector2 HoleDirection(BotSnapshot world, out float holeDistance)
        {
            int floor = _grid.FloorAt(world.SelfHeight);
            Vector2 best = world.SelfPosition.sqrMagnitude > 0.01f ? world.SelfPosition.normalized : Vector2.right;
            holeDistance = HoleSearchRange;
            if (floor < 0)
            {
                return best;
            }

            float bestDistance = HoleSearchRange;
            int here = _grid.TileAt(floor, world.SelfPosition);
            for (int tile = floor * _grid.TilesPerFloor; tile < (floor + 1) * _grid.TilesPerFloor; tile++)
            {
                if (tile == here || _grid.GetState(tile) == TileState.Solid)
                {
                    continue;
                }

                Vector2 offset = _grid.TileCenter(tile, out _) - world.SelfPosition;
                float distance = offset.magnitude;
                if (distance > 0.5f && distance < bestDistance)
                {
                    bestDistance = distance;
                    best = offset / distance;
                }
            }

            holeDistance = bestDistance;
            return best;
        }

        /// <summary>Bir noktanın yakınında (3 m) çökmüş ya da titreyen karo var mı?</summary>
        private bool HasHoleNear(int floor, Vector2 point)
        {
            for (int tile = floor * _grid.TilesPerFloor; tile < (floor + 1) * _grid.TilesPerFloor; tile++)
            {
                if (_grid.GetState(tile) != TileState.Solid && Vector2.Distance(_grid.TileCenter(tile, out _), point) < 3f)
                {
                    return true;
                }
            }

            return false;
        }

        private static int Nearest(BotSnapshot world, out float distance)
        {
            int best = -1;
            distance = float.MaxValue;
            for (int i = 0; i < world.Rivals.Count; i++)
            {
                float d = Vector2.Distance(world.SelfPosition, world.Rivals[i]);
                if (d < distance)
                {
                    distance = d;
                    best = i;
                }
            }

            return best;
        }

        private static Vector2 Rotate(Vector2 v, float radians)
        {
            float c = Mathf.Cos(radians), s = Mathf.Sin(radians);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        private Vector2 JumpToward(int floor, Vector2 position, Vector2 toTarget, out bool jump)
        {
            Vector2 direction = toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized : Vector2.zero;
            int ahead = _grid.TileAt(floor, position + direction * JumpLookAhead);
            int here = _grid.TileAt(floor, position);
            jump = ahead != here && !_grid.IsStandable(ahead) && !_jumpWasHeld;
            return direction; // Zıplarken tam hız (uzağa ulaşmak için).
        }

        private int NearestSolid(int floor, Vector2 position, float maxTiles)
        {
            int best = -1;
            float bestDistance = maxTiles * _grid.Settings.TileSize;
            int here = _grid.TileAt(floor, position);
            for (int tile = floor * _grid.TilesPerFloor; tile < (floor + 1) * _grid.TilesPerFloor; tile++)
            {
                if (tile == here || _grid.GetState(tile) != TileState.Solid)
                {
                    continue;
                }

                float distance = Vector2.Distance(_grid.TileCenter(tile, out _), position);
                if (distance <= bestDistance)
                {
                    bestDistance = distance;
                    best = tile;
                }
            }

            return best;
        }

        private int ChooseTarget(int floor, Vector2 position, int maxTiles, bool allowTrembling, bool strictTiming = true)
        {
            System.Collections.Generic.IReadOnlyList<Vector2> rivals = _rivalsForChoice;
            int best = -1;
            float bestScore = float.MinValue;
            int here = _grid.TileAt(floor, position);
            int n = _grid.Settings.TilesPerSide;
            float tileSize = _grid.Settings.TileSize;
            // Hata payı: bazen en iyi hedef yerine rastgele (ama güvenli) bir hedef seçer.
            bool sloppy = _random.NextDouble() < _difficulty.MistakeChance;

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

                if (!PathIsClear(floor, position, tile, allowTrembling, strictTiming))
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
                    // Son çare: varınca çökmesine en çok süre kalacak karo açık ara önce gelir.
                    score += (_grid.SecondsUntilCollapse(tile) - distanceInTiles * tileSize / ExpectedSpeed) * 100f;
                }

                if (sloppy)
                {
                    score += (float)_random.NextDouble() * 30f;
                }

                if (_difficulty.Level == BotLevel.Hard && rivals != null)
                {
                    // Zor: rakiplerin yakınındaki karolar yakında çöker (orayı onlar tüketiyor) → oradan uzak dur.
                    foreach (Vector2 rival in rivals)
                    {
                        float d = Vector2.Distance(rival, center);
                        if (d < 3f)
                        {
                            score -= (3f - d) * 2f;
                        }
                    }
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
        private bool PathIsClear(int floor, Vector2 from, int targetTile, bool allowTrembling = false, bool strictTiming = true)
        {
            if (targetTile < 0)
            {
                return false;
            }

            int here = _grid.TileAt(floor, from);
            Vector2 to = _grid.TileCenter(targetTile, out _);
            float length = Vector2.Distance(from, to);
            int samples = Mathf.Max(1, Mathf.CeilToInt(length / PathSampleStep));
            float tileSize = _grid.Settings.TileSize;
            for (int i = 1; i <= samples; i++)
            {
                int tile = _grid.TileAt(floor, Vector2.Lerp(from, to, i / (float)samples));
                if (tile == here)
                {
                    continue;
                }

                if (tile < 0)
                {
                    return false;
                }

                TileState state = _grid.GetState(tile);
                if (state == TileState.Solid)
                {
                    continue;
                }

                if (state == TileState.Collapsed || !allowTrembling)
                {
                    return false;
                }

                // Titreyen karodan ancak, üstünden geçene kadar dayanacaksa geçilir.
                float passedAt = (length * i / samples + tileSize) / ExpectedSpeed;
                if (strictTiming && _grid.SecondsUntilCollapse(tile) < passedAt + SafetyMargin)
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
                _escapeTimer = _difficulty.EscapePressInterval;
                return new InputFrame { GrabHeld = true };
            }

            return default;
        }
    }
}
