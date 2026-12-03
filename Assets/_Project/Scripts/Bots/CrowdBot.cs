using System;
using Kaos.Player;
using Kaos.Player.Grab;
using UnityEngine;
using Random = System.Random;

namespace Kaos.Bots
{
    /// <summary>
    /// Kalabalık mini oyununun yürüyüş beyni (F15). İki işi vardır:
    /// 1) <b>NPC</b> (avlamaz): rastgele noktalara yürür, ara sıra durur ve zıplar; oyuncu gibi görünmeye çalışır.
    /// 2) <b>Av botu</b> (<paramref name="hunts"/>): aynı şekilde dolaşır, ara sıra yakındaki rastgele birine (gerçek ya da NPC) yaklaşıp tutar
    /// ve bırakmadan önce kısa süre tutar. Hangisinin gerçek olduğunu bilmez; zorluk yalnızca saldırı sıklığını belirler.
    /// Tutulursa kurtulmak için tuşa basar. İnsanla aynı InputFrame'i üretir.
    /// </summary>
    public sealed class CrowdBot : ICharacterInputSource
    {
        private const float ArriveDistance = 0.6f;
        private const float GrabDistance = 1.2f;
        private const float HuntRange = 3.5f;
        private const float StuckSeconds = 1.2f;
        private const float HoldSeconds = 0.5f;
        private static readonly Vector2 HuntSeconds = new Vector2(1.5f, 3f);          // Bir hedefin en fazla kovalanma süresi.
        private static readonly Vector2 RestAfterHuntSeconds = new Vector2(1f, 2.5f);

        private readonly Random _random;
        private readonly float _step;
        private readonly float _half;
        private readonly bool _hunts;
        private readonly BotDifficulty _difficulty;
        private readonly Vector2 _pause;
        private readonly float _jumpChance;
        private readonly Func<BotSnapshot> _see;

        private Vector2 _waypoint;
        private bool _hasWaypoint;
        private float _pauseTimer;
        private float _thinkTimer;
        private int _huntIndex = -1;
        private float _huntTimer;
        private Vector2 _lastPosition;
        private float _stuckTimer;
        private float _holdTimer;
        private float _escapeTimer;
        private bool _grabWasHeld;

        public CrowdBot(int seed, float stepSeconds, float arenaHalfSize, bool hunts, BotDifficulty difficulty,
            Vector2 pauseSeconds, float jumpChancePerSecond, Func<BotSnapshot> see)
        {
            if (stepSeconds <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(stepSeconds));
            }

            _random = new Random(seed);
            _step = stepSeconds;
            _half = arenaHalfSize;
            _hunts = hunts && difficulty != null;
            _difficulty = difficulty;
            _pause = pauseSeconds;
            _jumpChance = jumpChancePerSecond;
            _see = see ?? throw new ArgumentNullException(nameof(see));
        }

        public InputFrame ReadFrame()
        {
            BotSnapshot world = _see();
            InputFrame frame;
            switch (world.SelfAction)
            {
                case CharacterAction.Normal:
                    frame = Act(world);
                    break;
                case CharacterAction.Holding:
                    frame = HoldAndRelease();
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

        private InputFrame Act(BotSnapshot world)
        {
            _holdTimer = HoldSeconds;
            if (_hunts)
            {
                if (_huntIndex >= 0)
                {
                    // Seçilen hedefe bağlı kal (eskiden her düşünmede yeni rastgele hedef/dolaşma seçip sağ-sol titriyordu, 2026-12-04).
                    _huntTimer -= _step;
                    bool lost = _huntIndex >= world.Rivals.Count ||
                                Vector2.Distance(world.SelfPosition, world.Rivals[_huntIndex]) > HuntRange * 1.5f;
                    if (_huntTimer <= 0f || lost)
                    {
                        EndHunt();
                    }
                }
                else
                {
                    _thinkTimer -= _step;
                    if (_thinkTimer <= 0f)
                    {
                        _thinkTimer = _difficulty.NextThinkDelay(_random);
                        ThinkHunt(world);
                    }
                }

                if (_huntIndex >= 0)
                {
                    return Chase(world);
                }
            }

            return Wander(world);
        }

        /// <summary>Yakında biri varsa ve cesaret gelirse onu hedef seç.</summary>
        private void ThinkHunt(BotSnapshot world)
        {
            _huntIndex = -1;
            // Saniyedeki av niyeti karar sıklığından bağımsız olsun (hızlı düşünen Zor bot durmadan avlanmasın).
            if (_random.NextDouble() > _difficulty.Aggression * 0.5 * (_difficulty.ReactionSeconds / 0.6f))
            {
                return;
            }

            int near = 0;
            for (int i = 0; i < world.Rivals.Count; i++)
            {
                if (Vector2.Distance(world.SelfPosition, world.Rivals[i]) < HuntRange)
                {
                    near++;
                }
            }

            if (near == 0)
            {
                return;
            }

            int pick = _random.Next(near);
            for (int i = 0; i < world.Rivals.Count; i++)
            {
                if (Vector2.Distance(world.SelfPosition, world.Rivals[i]) < HuntRange && pick-- == 0)
                {
                    _huntIndex = i;
                    _huntTimer = Range(HuntSeconds.x, HuntSeconds.y);
                    return;
                }
            }
        }

        /// <summary>Av bitti (denedi ya da vazgeçti): bir süre normal dolaşır, hemen yeni av aramaz.</summary>
        private void EndHunt()
        {
            _huntIndex = -1;
            _thinkTimer = Range(RestAfterHuntSeconds.x, RestAfterHuntSeconds.y);
        }

        private InputFrame Chase(BotSnapshot world)
        {
            Vector2 toTarget = world.Rivals[_huntIndex] - world.SelfPosition;
            if (toTarget.magnitude < GrabDistance)
            {
                // Yeterince yakın: tuşa kısa süre bas (tutma bu basışla başlar).
                EndHunt();
                return new InputFrame { Move = toTarget.normalized * 0.2f, GrabHeld = !_grabWasHeld };
            }

            return new InputFrame { Move = toTarget.normalized };
        }

        /// <summary>Tuttuktan sonra kısa süre taşır, sonra bırakır (tuşu bırakmak fırlatır/indirir).</summary>
        private InputFrame HoldAndRelease()
        {
            _holdTimer -= _step;
            return new InputFrame { GrabHeld = _holdTimer > 0f };
        }

        private InputFrame Wander(BotSnapshot world)
        {
            if (_pauseTimer > 0f)
            {
                _pauseTimer -= _step;
                return new InputFrame { JumpHeld = RollJump() };
            }

            if (!_hasWaypoint || Vector2.Distance(world.SelfPosition, _waypoint) < ArriveDistance || IsStuck(world.SelfPosition))
            {
                ChooseWaypoint(world.SelfPosition);
            }

            Vector2 direction = _waypoint - world.SelfPosition;
            if (direction.magnitude < ArriveDistance)
            {
                _pauseTimer = Range(_pause.x, _pause.y);
                _hasWaypoint = false;
                return default;
            }

            return new InputFrame { Move = direction.normalized, JumpHeld = RollJump() };
        }

        private void ChooseWaypoint(Vector2 from)
        {
            float limit = Mathf.Max(1f, _half - 1.5f);
            _waypoint = new Vector2(Range(-limit, limit), Range(-limit, limit));
            _hasWaypoint = true;
            _stuckTimer = 0f;
            _lastPosition = from;
            if (_random.NextDouble() < 0.35)
            {
                _pauseTimer = Range(_pause.x, _pause.y); // Bazen varınca değil, yola çıkmadan önce durur.
            }
        }

        /// <summary>Bir şeye takıldı mı (uzun süre neredeyse hiç ilerlemedi)?</summary>
        private bool IsStuck(Vector2 position)
        {
            _stuckTimer += _step;
            if (_stuckTimer < StuckSeconds)
            {
                return false;
            }

            bool stuck = Vector2.Distance(position, _lastPosition) < 0.25f;
            _stuckTimer = 0f;
            _lastPosition = position;
            return stuck;
        }

        private bool RollJump() => _random.NextDouble() < _jumpChance * _step;

        private InputFrame Escape()
        {
            _escapeTimer -= _step;
            float interval = _difficulty != null ? _difficulty.EscapePressInterval : 0.25f;
            if (_escapeTimer <= 0f && !_grabWasHeld)
            {
                _escapeTimer = interval;
                return new InputFrame { GrabHeld = true };
            }

            return default;
        }

        private float Range(float min, float max) => min + (float)_random.NextDouble() * (max - min);
    }
}
