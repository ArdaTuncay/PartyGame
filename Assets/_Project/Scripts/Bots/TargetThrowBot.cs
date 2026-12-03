using System;
using Kaos.Player;
using Kaos.Player.Grab;
using UnityEngine;
using Random = System.Random;

namespace Kaos.Bots
{
    /// <summary>
    /// Rakibi (ya da top/kutu gibi bir nesneyi) tutup bir hedef noktaya fırlatan bot (Smaç!, Kaos Futbolu, Paket Teslimatı, Tepe Kralı, Kaos Koşusu). En yakın rakibi kovalar, tutar, hedefe döner,
    /// uzaklığa göre gereken gücü doldurup bırakır; tutulunca kurtulmak için basar. Zorluk: Kolay rastgele güç ve geniş nişan hatası,
    /// Orta/Zor mesafeye göre güç hesaplar. İnsanla aynı InputFrame'i üretir; dünyayı verilen işlevlerden görür.
    /// </summary>
    public sealed class TargetThrowBot : ICharacterInputSource
    {
        private const float ChaseRange = 9f;
        private const float AimSeconds = 0.3f;

        private enum ThrowStep { None, Aim, Charge }

        private readonly Random _random;
        private readonly float _step;
        private readonly GrabThrowSettings _grab;
        private readonly BotDifficulty _difficulty;
        private readonly float _gravity;
        private readonly Func<BotSnapshot> _see;
        private readonly Func<Vector2> _target;
        private readonly Func<Vector3> _avoid;
        private readonly float _edgeRadius;
        private readonly Func<Vector2?> _home;

        private ThrowStep _throwStep;
        private float _throwTimer;
        private float _chargeTarget;
        private float _aimError;
        private float _escapeTimer;
        private float _thinkTimer;
        private Vector2 _wander;
        private bool _grabWasHeld;
        private int _targetIndex = -1;
        private bool _returning; // Kenardan merkeze dönüyor (geri dönüş eşiği daha içeride: sınırda gidip gelmesin).
        private bool _avoiding;

        /// <param name="gravity">Yerçekimi büyüklüğü (m/sn², pozitif); menzil hesabı için.</param>
        /// <param name="target">Fırlatılacak noktanın (x, z) konumu.</param>
        /// <param name="avoid">İsteğe bağlı kaçınılacak bölge (x, z = merkez, y = yarıçap; ör. kara delik). Yarıçap ≤ 0 ise bölge yok.</param>
        /// <param name="edgeRadius">İsteğe bağlı: platform yarıçapı. 0 ise kenar yok (duvarlı arena); doluysa kenara yaklaşınca merkeze döner.</param>
        public TargetThrowBot(int seed, float stepSeconds, GrabThrowSettings grabSettings, BotDifficulty difficulty, float gravity,
            Func<BotSnapshot> see, Func<Vector2> target, Func<Vector3> avoid = null, float edgeRadius = 0f, Func<Vector2?> home = null)
        {
            _avoid = avoid;
            _home = home;
            _edgeRadius = edgeRadius;
            if (stepSeconds <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(stepSeconds));
            }

            _random = new Random(seed);
            _step = stepSeconds;
            _grab = grabSettings ?? throw new ArgumentNullException(nameof(grabSettings));
            _difficulty = difficulty ?? throw new ArgumentNullException(nameof(difficulty));
            _gravity = Mathf.Max(1f, gravity);
            _see = see ?? throw new ArgumentNullException(nameof(see));
            _target = target ?? throw new ArgumentNullException(nameof(target));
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
                    _throwStep = ThrowStep.None;
                    _escapeTimer -= _step;
                    if (_escapeTimer <= 0f && !_grabWasHeld)
                    {
                        _escapeTimer = _difficulty.EscapePressInterval;
                        frame = new InputFrame { GrabHeld = true };
                    }
                    else
                    {
                        frame = default;
                    }

                    break;
                default:
                    _throwStep = ThrowStep.None;
                    frame = default;
                    break;
            }

            _grabWasHeld = frame.GrabHeld;
            return frame;
        }

        private InputFrame ActFree(BotSnapshot world)
        {
            // Güvenlik önce gelir: kaçınılacak bölgeden uzaklaş, platform kenarından geri dön.
            if (_avoid != null)
            {
                Vector3 zone = _avoid();
                if (zone.z > 0f)
                {
                    Vector2 away = world.SelfPosition - new Vector2(zone.x, zone.y);
                    // Eşik gecikmeli: bölgeye girince biraz daha uzaklaşana kadar kaçar (sınırda ileri-geri titremesin).
                    _avoiding = away.magnitude < zone.z || (_avoiding && away.magnitude < zone.z * 1.3f);
                    if (_avoiding)
                    {
                        return new InputFrame { Move = (away.sqrMagnitude > 0.0001f ? away.normalized : Vector2.right) * _difficulty.MoveInput };
                    }
                }
            }

            if (_edgeRadius > 0f)
            {
                float r = world.SelfPosition.magnitude;
                _returning = r > _edgeRadius * 0.8f || (_returning && r > _edgeRadius * 0.6f);
                if (_returning)
                {
                    return new InputFrame { Move = -world.SelfPosition.normalized * _difficulty.MoveInput };
                }
            }

            _thinkTimer -= _step;
            int nearest = BotTargeting.Sticky(world, ref _targetIndex, ChaseRange, out float distance);
            if (_thinkTimer <= 0f)
            {
                _thinkTimer = _difficulty.NextThinkDelay(_random);
                // Dolaşma yönü ara sıra ve yumuşak değişir (saniyede ~0,6 kez, en çok 80°). Eskiden her düşünmede (Zor: 0,2 sn)
                // rastgele yeni yön seçip olduğu yerde yalpalıyordu (2026-12-04).
                if (_wander.sqrMagnitude < 0.0001f)
                {
                    float angle = (float)(_random.NextDouble() * Math.PI * 2.0);
                    _wander = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                }
                else if (_random.NextDouble() < 0.6f * _difficulty.ReactionSeconds)
                {
                    _wander = Rotate(_wander.normalized, Range(-80f, 80f) * Mathf.Deg2Rad);
                }

                // Duvara/kenara doğru dolaşıyorsa yön içeri döner (yön kalıcı olduğu için duvarı itip durmasın).
                if (world.SafeRadius > 0f && world.SelfPosition.magnitude > world.SafeRadius * 0.7f &&
                    Vector2.Dot(_wander, world.SelfPosition) > 0f)
                {
                    _wander = Rotate(-world.SelfPosition.normalized, Range(-0.6f, 0.6f));
                }

                _wander = _wander.normalized * (0.6f * _difficulty.MoveInput);
            }

            bool chase = nearest >= 0 && distance <= ChaseRange;
            if (!chase)
            {
                // Kovalanacak bir şey yoksa ev noktasına git (ör. Tepe Kralı bölgesi, yarışta sıradaki nokta); yoksa dolaş.
                Vector2? home = _home?.Invoke();
                if (home.HasValue)
                {
                    Vector2 toHome = home.Value - world.SelfPosition;
                    return toHome.magnitude > 0.5f ? new InputFrame { Move = toHome.normalized * _difficulty.MoveInput } : default;
                }

                return new InputFrame { Move = _wander };
            }

            Vector2 toRival = world.Rivals[nearest] - world.SelfPosition;
            if (distance <= _grab.GrabRadius * 0.9f)
            {
                // Menzilde: yüzü rakibe dönük, bir adım tuşa bas.
                return new InputFrame { Move = toRival.normalized * 0.3f, GrabHeld = !_grabWasHeld };
            }

            return new InputFrame { Move = toRival.normalized * _difficulty.MoveInput };
        }

        private InputFrame ActHolding(BotSnapshot world)
        {
            Vector2 toTarget = _target() - world.SelfPosition;
            Vector2 direction = toTarget.sqrMagnitude > 0.01f ? toTarget.normalized : Vector2.right;
            switch (_throwStep)
            {
                case ThrowStep.None:
                    _throwStep = ThrowStep.Aim;
                    _throwTimer = AimSeconds * (_difficulty.ReactionSeconds / 0.6f);
                    _aimError = Range(-_difficulty.AimErrorDegrees, _difficulty.AimErrorDegrees) * Mathf.Deg2Rad;
                    return new InputFrame { Move = Rotate(direction, _aimError) * 0.3f }; // Tuş bırakılı: tutma basışı bitsin.
                case ThrowStep.Aim:
                    _throwTimer -= _step;
                    if (_throwTimer <= 0f)
                    {
                        _throwStep = ThrowStep.Charge;
                        _chargeTarget = _grab.ChargeTime * ChooseCharge(toTarget.magnitude);
                        _throwTimer = 0f;
                    }

                    return new InputFrame { Move = Rotate(direction, _aimError) * 0.3f };
                default:
                    _throwTimer += _step;
                    Vector2 aim = Rotate(direction, _aimError) * 0.3f;
                    if (_throwTimer >= _chargeTarget)
                    {
                        _throwStep = ThrowStep.None;
                        return new InputFrame { Move = aim, GrabHeld = false }; // Bırak → fırlat.
                    }

                    return new InputFrame { Move = aim, GrabHeld = true };
            }
        }

        /// <summary>Hedefe düşecek güç (0-1). Kolay: rastgele; Orta/Zor: menzil formülü (v² · sin 2θ / g = mesafe).</summary>
        private float ChooseCharge(float distance)
        {
            if (!_difficulty.UsesTactics)
            {
                return Range(_difficulty.MinCharge, _difficulty.MaxCharge);
            }

            float angle = _grab.ThrowUpAngle * Mathf.Deg2Rad;
            float sin2 = Mathf.Max(0.2f, Mathf.Sin(2f * angle));
            float speed = Mathf.Sqrt(distance * _gravity / sin2);
            float charge = Mathf.InverseLerp(_grab.MinThrowSpeed, _grab.MaxThrowSpeed, speed);
            return Mathf.Clamp(charge, 0.05f, 1f);
        }

        private static Vector2 Rotate(Vector2 v, float radians)
        {
            float c = Mathf.Cos(radians), s = Mathf.Sin(radians);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        private float Range(float min, float max) => min + (float)_random.NextDouble() * (max - min);
    }
}
