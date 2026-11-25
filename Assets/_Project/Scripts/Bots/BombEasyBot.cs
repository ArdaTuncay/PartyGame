using System;
using Kaos.Player;
using Kaos.Player.Grab;
using UnityEngine;
using Random = System.Random;

namespace Kaos.Bots
{
    /// <summary>Botun bomba hakkında gördükleri: herkesin ekranında görünen bilgiler (gizli patlama anı yok).</summary>
    public readonly struct BombView
    {
        public readonly bool BombActive;
        public readonly bool SelfHasBomb;

        /// <summary>Bomba bende ve verme/fırlatma bekleme süresi bitti mi? (Bomba parlayarak gösterir.)</summary>
        public readonly bool CanPass;

        /// <summary>Bombanın konumu (taşıyanın ya da yerdeki/havadaki bombanın).</summary>
        public readonly Vector2 BombPosition;

        public BombView(bool bombActive, bool selfHasBomb, bool canPass, Vector2 bombPosition)
        {
            BombActive = bombActive;
            SelfHasBomb = selfHasBomb;
            CanPass = canPass;
            BombPosition = bombPosition;
        }
    }

    /// <summary>
    /// Sıcak Bomba "Kolay" botu (F07 Adım 7, Öneri C): bomba bendeyse en yakın rakibe koşar (çarparak verir), ara sıra
    /// fırlatır; bomba bende değilse bombadan kaçar, duvara sıkışmamaya çalışır. Kolay olduğu için yavaş karar verir,
    /// fırlatırken nişanı biraz kaçar ve her fırsatta fırlatmaz. İnsanla aynı InputFrame'i üretir.
    /// </summary>
    public sealed class BombEasyBot : ICharacterInputSource
    {
        private const float MinThinkSeconds = 0.3f;
        private const float MaxThinkSeconds = 0.6f;
        private const float MinThrowDistance = 2.5f;     // Daha yakındaysa çarparak vermek daha kolay.
        private const float MaxThrowDistance = 6f;
        private const double ThrowChance = 0.35;         // Her kararda, uygun mesafedeyse fırlatma olasılığı.
        private const float AimErrorDegrees = 15f;       // Kolay botun nişan hatası.
        private const float ChargeSeconds = 0.2f;
        private const float RelaxDistance = 8f;          // Bomba bu kadar uzaktaysa kaçmayı bırakıp dolaşır.
        private const float WallMargin = 2f;             // Duvara bu kadar yaklaşınca içeri yönelir.
        private const float EscapePressSeconds = 0.18f;

        private readonly Random _random;
        private readonly float _step;
        private readonly Func<BotSnapshot> _see;
        private readonly Func<BombView> _bomb;

        private float _thinkTimer;
        private Vector2 _direction;
        private bool _wantsThrow;
        private float _chargeTimer;
        private bool _charging;
        private bool _grabWasHeld;
        private float _escapeTimer;

        public BombEasyBot(int seed, float stepSeconds, Func<BotSnapshot> see, Func<BombView> bomb)
        {
            if (stepSeconds <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(stepSeconds));
            }

            _random = new Random(seed);
            _step = stepSeconds;
            _see = see ?? throw new ArgumentNullException(nameof(see));
            _bomb = bomb ?? throw new ArgumentNullException(nameof(bomb));
        }

        public InputFrame ReadFrame()
        {
            BotSnapshot world = _see();
            InputFrame frame;
            switch (world.SelfAction)
            {
                case CharacterAction.Normal:
                case CharacterAction.Holding:
                    frame = Act(world, _bomb());
                    break;
                case CharacterAction.Held:
                    frame = Escape();
                    break;
                default:
                    _charging = false;
                    frame = default;
                    break;
            }

            _grabWasHeld = frame.GrabHeld;
            return frame;
        }

        private InputFrame Act(BotSnapshot world, BombView bomb)
        {
            _thinkTimer -= _step;
            if (_thinkTimer <= 0f)
            {
                _thinkTimer = Range(MinThinkSeconds, MaxThinkSeconds);
                Think(world, bomb);
            }

            Vector2 move = Steer(world, _direction);

            if (!bomb.SelfHasBomb || !bomb.CanPass)
            {
                _charging = false;
                _wantsThrow = false;
                return new InputFrame { Move = move };
            }

            // Fırlatma: tuşu kısa süre basılı tut, sonra bırak (bırakınca fırlar).
            if (_charging)
            {
                _chargeTimer -= _step;
                if (_chargeTimer <= 0f)
                {
                    _charging = false;
                    _wantsThrow = false;
                    return new InputFrame { Move = move, GrabHeld = false };
                }

                return new InputFrame { Move = move, GrabHeld = true };
            }

            if (_wantsThrow && !_grabWasHeld)
            {
                _charging = true;
                _chargeTimer = ChargeSeconds;
                return new InputFrame { Move = move, GrabHeld = true };
            }

            return new InputFrame { Move = move };
        }

        private void Think(BotSnapshot world, BombView bomb)
        {
            _wantsThrow = false;
            if (!bomb.BombActive)
            {
                Wander();
                return;
            }

            if (bomb.SelfHasBomb)
            {
                int target = Nearest(world, out float distance);
                if (target < 0)
                {
                    Wander();
                    return;
                }

                Vector2 toTarget = (world.Rivals[target] - world.SelfPosition).normalized;
                _direction = toTarget;
                if (bomb.CanPass && distance >= MinThrowDistance && distance <= MaxThrowDistance &&
                    _random.NextDouble() < ThrowChance)
                {
                    // Kolay bot biraz kaçık nişan alır: atış yönü = yürüme (bakış) yönü.
                    float error = Range(-AimErrorDegrees, AimErrorDegrees) * Mathf.Deg2Rad;
                    _direction = Rotate(toTarget, error);
                    _wantsThrow = true;
                }

                return;
            }

            Vector2 away = world.SelfPosition - bomb.BombPosition;
            if (away.magnitude > RelaxDistance)
            {
                Wander();
                return;
            }

            _direction = away.sqrMagnitude > 0.0001f ? away.normalized : Rotate(Vector2.right, Range(0f, 6.28f));
        }

        private void Wander()
        {
            _direction = _random.NextDouble() < 0.3 ? Vector2.zero : Rotate(Vector2.right, Range(0f, 6.28f)) * 0.5f;
        }

        /// <summary>Duvara yaklaşınca dışarı doğru bileşeni kaldırıp içeri doğru iter (köşeye sıkışmasın).</summary>
        private static Vector2 Steer(BotSnapshot world, Vector2 desired)
        {
            float half = world.SafeRadius;
            if (half <= 0f)
            {
                return Vector2.ClampMagnitude(desired, 1f);
            }

            Vector2 p = world.SelfPosition;
            Vector2 result = desired;
            if (p.x > half - WallMargin && result.x > 0f) result.x = -0.5f;
            if (p.x < -half + WallMargin && result.x < 0f) result.x = 0.5f;
            if (p.y > half - WallMargin && result.y > 0f) result.y = -0.5f;
            if (p.y < -half + WallMargin && result.y < 0f) result.y = 0.5f;
            if (result != desired && result.sqrMagnitude > 0.0001f)
            {
                result = result.normalized * Mathf.Max(desired.magnitude, 0.5f);
            }

            return Vector2.ClampMagnitude(result, 1f);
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

        private float Range(float min, float max) => min + (float)_random.NextDouble() * (max - min);
    }
}
