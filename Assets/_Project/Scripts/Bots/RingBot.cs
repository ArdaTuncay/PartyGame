using System;
using Kaos.Player;
using Kaos.Player.Grab;
using UnityEngine;
using Random = System.Random;

namespace Kaos.Bots
{
    /// <summary>
    /// İtiş Ringi botu (F05 Adım 4, F08 Adım 3): merkeze yakın kalır, titreyen halkadan kaçar, yakındaki rakibi tutup
    /// kenara doğru fırlatır, tutulunca kurtulmak için basar. Zorluk (BotDifficulty) tepki hızını, saldırganlığı,
    /// nişanı, fırlatma gücünü ve kurtulma hızını belirler. Orta/Zor: rakibe merkez tarafından yaklaşır (onu kenarla kendi
    /// arasına alır), böylece fırlattığında rakip dışarı uçar. İnsanla aynı InputFrame'i üretir; dünyayı BotSnapshot'tan görür.
    /// </summary>
    public sealed class RingBot : ICharacterInputSource
    {
        // Seviyeden bağımsız geometri (m ve oranlar).
        private const float ComfortFraction = 0.55f;   // Güvenli yarıçapın bu kadarının içinde rahat dolaşır.
        private const float DangerFraction = 0.8f;     // Bunun dışına çıkınca her şeyi bırakıp merkeze döner.
        private const float ChaseRange = 4f;           // Bu mesafedeki rakibi kovalar.
        private const float FlankOffset = 0.7f;        // Taktik: rakibin merkez tarafındaki yaklaşma noktası uzaklığı.
        private const float AimSeconds = 0.35f;        // Tuttuktan sonra kenara dönme süresi.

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
        private readonly BotDifficulty _difficulty;
        private readonly Func<BotSnapshot> _see;

        private Plan _plan = Plan.Wander;
        private Vector2 _wanderDirection;
        private float _thinkTimer;
        private ThrowStep _throwStep;
        private float _throwTimer;
        private float _chargeTarget;
        private float _aimError;
        private float _escapeTimer;
        private bool _grabWasHeld;
        private int _targetIndex = -1;

        /// <param name="see">Her adımda botun gördüğü dünyayı verir.</param>
        public RingBot(int seed, float stepSeconds, GrabThrowSettings grabSettings, BotDifficulty difficulty, Func<BotSnapshot> see)
        {
            if (stepSeconds <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(stepSeconds));
            }

            _random = new Random(seed);
            _step = stepSeconds;
            _grab = grabSettings != null ? grabSettings : throw new ArgumentNullException(nameof(grabSettings));
            _difficulty = difficulty != null ? difficulty : throw new ArgumentNullException(nameof(difficulty));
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
                _plan = Plan.ReturnToCenter; // Kenardan düşmemek önce gelir; her seviyede hemen fark edilir.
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
                    int target = BotTargeting.Sticky(world, ref _targetIndex, ChaseRange, out float targetDistance);
                    if (target < 0 || targetDistance > ChaseRange)
                    {
                        _plan = Plan.Wander;
                        move = Vector2.zero;
                        break;
                    }

                    Vector2 rival = world.Rivals[target];
                    Vector2 goal = rival;
                    if (_difficulty.UsesTactics && rival.sqrMagnitude > 1f && targetDistance > _grab.GrabRadius * 0.9f)
                    {
                        // Rakibin merkez tarafına geç: tutunca onu kenara doğru atabilmek için.
                        goal = rival - rival.normalized * FlankOffset;
                    }

                    Vector2 toGoal = goal - world.SelfPosition;
                    move = toGoal.sqrMagnitude > 0.0001f ? toGoal.normalized * _difficulty.MoveInput : Vector2.zero;
                    // Menzildeyse tuşa bas (bir adım; basılı kalırsa yeni basış sayılmaz). Yüzü rakibe dönük olsun.
                    if (targetDistance <= _grab.GrabRadius * 0.9f)
                    {
                        move = (rival - world.SelfPosition).normalized * 0.3f;
                        grab = !_grabWasHeld;
                    }

                    break;
                default:
                    if (distance > world.SafeRadius * ComfortFraction && Vector2.Dot(_wanderDirection, world.SelfPosition) > 0f)
                    {
                        // Rahat alanın dışına doğru yürüme: yeni yön merkeze doğru (biraz sapmalı). Yön kalıcı değişir; eskiden
                        // sınırda her adımda "dışarı / merkeze" arasında gidip geliyordu (2026-12-04).
                        float spread = Range(-0.6f, 0.6f);
                        _wanderDirection = Rotate(TowardCenter(world.SelfPosition), spread) * Mathf.Max(0.4f, _wanderDirection.magnitude);
                    }

                    move = _wanderDirection;

                    break;
            }

            return new InputFrame { Move = move, GrabHeld = grab };
        }

        private void Think(BotSnapshot world)
        {
            _thinkTimer = _difficulty.NextThinkDelay(_random);
            int nearest = Nearest(world, out float nearestDistance);
            bool mistake = _random.NextDouble() < _difficulty.MistakeChance;
            if (!mistake && nearest >= 0 && nearestDistance <= ChaseRange && _random.NextDouble() < _difficulty.Aggression)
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
                _wanderDirection = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (0.6f * _difficulty.MoveInput);
            }
        }

        private InputFrame ActHolding(BotSnapshot world)
        {
            // Fırlatma yönü: merkezden dışarı (rakip kenardan düşsün), seviyeye göre nişan hatasıyla.
            Vector2 outward = world.SelfPosition.sqrMagnitude > 0.01f ? world.SelfPosition.normalized : Vector2.right;
            Vector2 aim = Rotate(outward, _aimError) * 0.3f;

            switch (_throwStep)
            {
                case ThrowStep.None:
                    _throwStep = ThrowStep.Aim;
                    // Nişan süresi tepki hızıyla ölçeklenir: tutulan hızlı basarsa ~0,6 sn'de kurtulur, Zor bot çabuk atar.
                    _throwTimer = AimSeconds * (_difficulty.ReactionSeconds / 0.6f);
                    _aimError = Range(-_difficulty.AimErrorDegrees, _difficulty.AimErrorDegrees) * Mathf.Deg2Rad;
                    return new InputFrame { Move = Rotate(outward, _aimError) * 0.3f }; // Tuş bırakılı: tutma basışı bitsin.
                case ThrowStep.Aim:
                    _throwTimer -= _step;
                    if (_throwTimer <= 0f)
                    {
                        _throwStep = ThrowStep.Charge;
                        _chargeTarget = _grab.ChargeTime * ChooseCharge(world);
                        _throwTimer = 0f;
                    }

                    return new InputFrame { Move = aim };
                default:
                    _throwTimer += _step;
                    if (_throwTimer >= _chargeTarget)
                    {
                        _throwStep = ThrowStep.None;
                        return new InputFrame { Move = aim, GrabHeld = false }; // Bırak → fırlat.
                    }

                    return new InputFrame { Move = aim, GrabHeld = true };
            }
        }

        /// <summary>
        /// Fırlatma gücü (0-1). Kolay: rastgele. Orta/Zor: kenara uzaklığa göre "yetecek kadar" (uzun doldurmak = rakibe
        /// kurtulma süresi vermek), seviyenin üst sınırını geçmeden.
        /// </summary>
        private float ChooseCharge(BotSnapshot world)
        {
            float random = Range(_difficulty.MinCharge, _difficulty.MaxCharge);
            if (!_difficulty.UsesTactics || world.SafeRadius <= 0f)
            {
                return random;
            }

            float toEdge = Mathf.Max(0f, world.SafeRadius - world.SelfPosition.magnitude);
            float needed = Mathf.Clamp01((toEdge + 1f) / world.SafeRadius);
            return Mathf.Clamp(needed, 0.15f, _difficulty.MaxCharge);
        }

        private InputFrame ActHeld()
        {
            // Kurtulmak için tuşa basıp bırakır; hızı seviyeye bağlı.
            _throwStep = ThrowStep.None;
            _escapeTimer -= _step;
            if (_escapeTimer <= 0f && !_grabWasHeld)
            {
                _escapeTimer = _difficulty.EscapePressInterval;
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

        private static Vector2 Rotate(Vector2 v, float radians)
        {
            float c = Mathf.Cos(radians), s = Mathf.Sin(radians);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        private float Range(float min, float max) => min + (float)_random.NextDouble() * (max - min);
    }
}
