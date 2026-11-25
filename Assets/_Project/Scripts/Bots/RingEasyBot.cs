using System;
using Kaos.Player;
using Kaos.Player.Grab;
using UnityEngine;
using Random = System.Random;

namespace Kaos.Bots
{
    /// <summary>
    /// İtiş Ringi "Kolay" botu (F05 Adım 4, Öneri C): merkeze yakın kalır, yakındaki rakibe yürür, tutar ve
    /// kenara doğru fırlatır; tutulursa kurtulmak için tuşa basar. Kolay olduğu için yavaş karar verir
    /// (tepki gecikmesi), her zaman saldırmaz ve kurtulmak için tuşa yavaş basar.
    /// İnsanla aynı InputFrame'i üretir; dünyayı yalnızca BotSnapshot'tan görür. Orta/Zor seviyeler Faz 8'de.
    /// </summary>
    public sealed class RingEasyBot : ICharacterInputSource
    {
        // Kolay seviyenin davranış sayıları (Faz 8'de seviye ayar dosyasına taşınacak).
        private const float ComfortFraction = 0.55f;   // Güvenli yarıçapın bu kadarının içinde rahat dolaşır.
        private const float DangerFraction = 0.8f;     // Bunun dışına çıkınca her şeyi bırakıp merkeze döner.
        private const float ChaseRange = 4f;           // Bu mesafedeki rakibi kovalar (m).
        private const double AggressionChance = 0.5;   // Her kararda saldırmayı seçme olasılığı.
        private const float MinThinkSeconds = 0.4f;    // Karar aralığı (tepki gecikmesi).
        private const float MaxThinkSeconds = 0.9f;
        private const float AimSeconds = 0.35f;        // Tuttuktan sonra kenara dönme süresi.
        private const float MinChargeFraction = 0.3f;  // Fırlatma gücü (doldurma süresinin oranı).
        private const float MaxChargeFraction = 0.8f;
        private const float EscapePressSeconds = 0.18f; // Tutulunca tuşa basma aralığı (yavaş).

        private enum Plan
        {
            Wander,
            Chase,
            ReturnToCenter,
        }

        private enum ThrowStep
        {
            None,
            Aim,
            Charge,
        }

        private readonly Random _random;
        private readonly float _step;
        private readonly GrabThrowSettings _grab;
        private readonly Func<BotSnapshot> _see;

        private Plan _plan = Plan.Wander;
        private Vector2 _wanderDirection;
        private float _thinkTimer;
        private ThrowStep _throwStep;
        private float _throwTimer;
        private float _chargeTarget;
        private float _escapeTimer;
        private bool _grabWasHeld;

        /// <param name="see">Her adımda botun gördüğü dünyayı verir.</param>
        public RingEasyBot(int seed, float stepSeconds, GrabThrowSettings grabSettings, Func<BotSnapshot> see)
        {
            if (stepSeconds <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(stepSeconds));
            }

            _random = new Random(seed);
            _step = stepSeconds;
            _grab = grabSettings != null ? grabSettings : throw new ArgumentNullException(nameof(grabSettings));
            _see = see ?? throw new ArgumentNullException(nameof(see));
        }

        public InputFrame ReadFrame()
        {
            BotSnapshot world = _see();
            InputFrame frame;

            switch (world.SelfAction)
            {
                case CharacterAction.Normal:
                    _throwStep = ThrowStep.None;
                    frame = ActFree(world);
                    break;
                case CharacterAction.Holding:
                    frame = ActHolding(world);
                    break;
                case CharacterAction.Held:
                    frame = ActHeld();
                    break;
                default:
                    // Uçarken, sersemken ya da elenmişken girdi işe yaramaz.
                    _throwStep = ThrowStep.None;
                    frame = default;
                    break;
            }

            _grabWasHeld = frame.GrabHeld;
            return frame;
        }

        private InputFrame ActFree(BotSnapshot world)
        {
            _thinkTimer -= _step;
            float distance = world.SelfPosition.magnitude;
            bool inDanger = distance > world.SafeRadius * DangerFraction;

            if (inDanger)
            {
                _plan = Plan.ReturnToCenter; // Tehlike beklemeden fark edilir: kenardan düşmemek önce gelir.
            }
            else if (_thinkTimer <= 0f)
            {
                Think(world);
            }

            Vector2 move;
            bool grab = false;
            switch (_plan)
            {
                case Plan.ReturnToCenter:
                    move = TowardCenter(world.SelfPosition);
                    if (!inDanger && distance < world.SafeRadius * ComfortFraction)
                    {
                        _plan = Plan.Wander;
                    }

                    break;
                case Plan.Chase:
                    int target = Nearest(world, out float targetDistance);
                    if (target < 0 || targetDistance > ChaseRange)
                    {
                        _plan = Plan.Wander;
                        move = Vector2.zero;
                        break;
                    }

                    Vector2 toTarget = world.Rivals[target] - world.SelfPosition;
                    move = toTarget.normalized;
                    // Menzildeyse tuşa bas (yalnızca bir adım; basılı kalırsa yeni basış sayılmaz).
                    grab = targetDistance <= _grab.GrabRadius * 0.9f && !_grabWasHeld;
                    break;
                default:
                    move = _wanderDirection;
                    if (distance > world.SafeRadius * ComfortFraction && Vector2.Dot(move, world.SelfPosition) > 0f)
                    {
                        move = TowardCenter(world.SelfPosition); // Rahat alanın dışına doğru yürüme.
                    }

                    break;
            }

            return new InputFrame { Move = move, GrabHeld = grab };
        }

        private void Think(BotSnapshot world)
        {
            _thinkTimer = Range(MinThinkSeconds, MaxThinkSeconds);
            int nearest = Nearest(world, out float nearestDistance);
            if (nearest >= 0 && nearestDistance <= ChaseRange && _random.NextDouble() < AggressionChance)
            {
                _plan = Plan.Chase;
                return;
            }

            _plan = Plan.Wander;
            if (_random.NextDouble() < 0.3)
            {
                _wanderDirection = Vector2.zero; // Biraz dur.
            }
            else
            {
                float angle = (float)(_random.NextDouble() * Math.PI * 2.0);
                _wanderDirection = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 0.6f;
            }
        }

        private InputFrame ActHolding(BotSnapshot world)
        {
            // Fırlatma yönü: merkezden dışarı (rakip kenardan düşsün). Bot merkezdeyse herhangi bir yön.
            Vector2 outward = world.SelfPosition.sqrMagnitude > 0.01f ? world.SelfPosition.normalized : Vector2.right;

            switch (_throwStep)
            {
                case ThrowStep.None:
                    _throwStep = ThrowStep.Aim;
                    _throwTimer = AimSeconds;
                    return new InputFrame { Move = outward * 0.3f }; // Tuş bırakılı: tutma basışı bitsin.
                case ThrowStep.Aim:
                    _throwTimer -= _step;
                    if (_throwTimer <= 0f)
                    {
                        _throwStep = ThrowStep.Charge;
                        _chargeTarget = _grab.ChargeTime * Range(MinChargeFraction, MaxChargeFraction);
                        _throwTimer = 0f;
                    }

                    return new InputFrame { Move = outward * 0.3f };
                default:
                    _throwTimer += _step;
                    if (_throwTimer >= _chargeTarget)
                    {
                        _throwStep = ThrowStep.None;
                        return new InputFrame { Move = outward * 0.3f, GrabHeld = false }; // Bırak → fırlat.
                    }

                    return new InputFrame { Move = outward * 0.3f, GrabHeld = true };
            }
        }

        private InputFrame ActHeld()
        {
            // Kurtulmak için tuşa basıp bırakır; Kolay bot yavaş basar.
            _throwStep = ThrowStep.None;
            _escapeTimer -= _step;
            if (_escapeTimer <= 0f && !_grabWasHeld)
            {
                _escapeTimer = EscapePressSeconds;
                return new InputFrame { GrabHeld = true };
            }

            return default;
        }

        private static Vector2 TowardCenter(Vector2 position)
        {
            return position.sqrMagnitude > 0.0001f ? -position.normalized : Vector2.zero;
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

        private float Range(float min, float max) => min + (float)_random.NextDouble() * (max - min);
    }
}
