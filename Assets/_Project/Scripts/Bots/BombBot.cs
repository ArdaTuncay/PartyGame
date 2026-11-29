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

        /// <summary>Herkesin gördüğü tehlike seviyesi 0-3 (yanıp sönme/tik-tak hızı).</summary>
        public readonly int DangerLevel;

        /// <summary>Bomba yere indi (kimsede değil, uçmuyor). Yalnızca son atan gidip alabilir.</summary>
        public readonly bool BombOnGround;

        /// <summary>Bombayı en son ben fırlattım (yerdeyse almaya gitmeliyim, yoksa bende patlar).</summary>
        public readonly bool SelfIsLastThrower;

        public BombView(bool bombActive, bool selfHasBomb, bool canPass, Vector2 bombPosition, int dangerLevel = 0,
            bool bombOnGround = false, bool selfIsLastThrower = false)
        {
            BombOnGround = bombOnGround;
            SelfIsLastThrower = selfIsLastThrower;
            BombActive = bombActive;
            SelfHasBomb = selfHasBomb;
            CanPass = canPass;
            BombPosition = bombPosition;
            DangerLevel = dangerLevel;
        }
    }

    /// <summary>
    /// Sıcak Bomba botu (F07 Adım 7, F08 Adım 4): bomba bendeyse rakibe koşar ve yakınken fırlatır (değmek bomba vermez); bomba yerdeyse ve son atan bensem gidip alırım;
    /// bomba bende değilse bombadan kaçar, duvara sıkışmaz. Zorluk tepki hızını, fırlatma sıklığını, nişanı ve hata payını
    /// belirler. Orta/Zor taktikleri: köşeye/duvara sıkışmış "kolay hedefi" seçer, tehlike arttıkça daha çok fırlatır,
    /// kaçarken köşelerden uzak durur. İnsanla aynı InputFrame'i üretir.
    /// </summary>
    public sealed class BombBot : ICharacterInputSource
    {
        private const float MinThrowDistance = 0.5f;     // Değmek bomba vermez: çok yakındaki rakibe de fırlatır.
        private const float MaxThrowDistance = 6f;
        private const float ChargeSeconds = 0.2f;
        private const float RelaxDistance = 8f;          // Bomba bu kadar uzaktaysa kaçmayı bırakıp dolaşır.
        private const float WallMargin = 2f;             // Duvara bu kadar yaklaşınca içeri yönelir.
        private const float CorneredBonus = 2f;          // Taktik: duvar dibindeki rakip bu kadar metre "daha yakın" sayılır.
        private const float CenterPull = 0.35f;          // Taktik: kaçarken merkeze doğru hafif çekim (köşeye sıkışmamak için).
        private const float RouteLookAhead = 3f;         // Yol bulmada gidilmek istenen nokta bu kadar ileride (m).

        private readonly Random _random;
        private readonly float _step;
        private readonly BotDifficulty _difficulty;
        private readonly Func<BotSnapshot> _see;
        private readonly Func<BombView> _bomb;
        private readonly Func<Vector2, Vector2, Vector2> _route;

        private float _thinkTimer;
        private Vector2 _direction;
        private bool _wantsThrow;
        private float _chargeTimer;
        private bool _charging;
        private bool _grabWasHeld;
        private float _escapeTimer;

        /// <param name="route">
        /// İsteğe bağlı yol bulucu (F08.1): (bulunulan yer, gidilmek istenen yer) → yoldaki bir sonraki köşe. Ağda host
        /// NavMesh ile hesaplar; böylece bot sütunların etrafından dolaşır. Yoksa bot dümdüz yürür.
        /// </param>
        public BombBot(int seed, float stepSeconds, BotDifficulty difficulty, Func<BotSnapshot> see, Func<BombView> bomb,
            Func<Vector2, Vector2, Vector2> route = null)
        {
            if (stepSeconds <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(stepSeconds));
            }

            _random = new Random(seed);
            _step = stepSeconds;
            _difficulty = difficulty != null ? difficulty : throw new ArgumentNullException(nameof(difficulty));
            _see = see ?? throw new ArgumentNullException(nameof(see));
            _bomb = bomb ?? throw new ArgumentNullException(nameof(bomb));
            _route = route;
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
                _thinkTimer = _difficulty.NextThinkDelay(_random);
                Think(world, bomb);
            }

            Vector2 move = Steer(world, _direction);
            if (!_charging && !_wantsThrow)
            {
                move = FollowRoute(world.SelfPosition, move); // Atış nişanı bozulmasın diye fırlatırken yol izlenmez.
            }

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
            if (!bomb.BombActive || _random.NextDouble() < _difficulty.MistakeChance)
            {
                Wander();
                return;
            }

            // Bomba yerde: son atan gidip alır (almazsa üstünde patlar); diğerleri bombayla ilgilenmez.
            if (bomb.BombOnGround)
            {
                if (bomb.SelfIsLastThrower)
                {
                    Vector2 toBomb = bomb.BombPosition - world.SelfPosition;
                    _direction = toBomb.sqrMagnitude > 0.0001f ? toBomb.normalized : Vector2.zero;
                }
                else
                {
                    Wander();
                }

                return;
            }

            if (bomb.SelfHasBomb)
            {
                int target = ChooseVictim(world, out float distance);
                if (target < 0)
                {
                    Wander();
                    return;
                }

                Vector2 toTarget = (world.Rivals[target] - world.SelfPosition).normalized;
                _direction = toTarget * 1f; // Bombalıyken hep tam hız: kovalamak gerekir.
                float throwChance = _difficulty.Aggression;
                if (_difficulty.UsesTactics)
                {
                    throwChance = Mathf.Min(1f, throwChance + 0.1f * bomb.DangerLevel); // Patlama yaklaştıkça daha çok fırlat.
                }

                if (bomb.CanPass && distance >= MinThrowDistance && distance <= MaxThrowDistance && _random.NextDouble() < throwChance)
                {
                    // Atış yönü = bakış yönü; seviyeye göre nişan hatası.
                    float error = Range(-_difficulty.AimErrorDegrees, _difficulty.AimErrorDegrees) * Mathf.Deg2Rad;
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

            Vector2 flee = away.sqrMagnitude > 0.0001f ? away.normalized : Rotate(Vector2.right, Range(0f, 6.28f));
            if (_difficulty.UsesTactics && world.SelfPosition.sqrMagnitude > 0.01f)
            {
                flee = (flee - world.SelfPosition.normalized * CenterPull).normalized; // Köşeye kaçma.
            }

            _direction = flee * _difficulty.MoveInput;
        }

        /// <summary>Hedef: en yakın rakip; Orta/Zor için duvar dibindeki (kaçamayan) rakip daha çekici.</summary>
        private int ChooseVictim(BotSnapshot world, out float distance)
        {
            int best = -1;
            float bestScore = float.MaxValue;
            distance = float.MaxValue;
            float half = world.SafeRadius;
            for (int i = 0; i < world.Rivals.Count; i++)
            {
                Vector2 rival = world.Rivals[i];
                float d = Vector2.Distance(world.SelfPosition, rival);
                float score = d;
                if (_difficulty.UsesTactics && half > 0f)
                {
                    bool cornered = Mathf.Abs(rival.x) > half - WallMargin || Mathf.Abs(rival.y) > half - WallMargin;
                    if (cornered)
                    {
                        score -= CorneredBonus;
                    }
                }

                if (score < bestScore)
                {
                    bestScore = score;
                    best = i;
                    distance = d;
                }
            }

            return best;
        }

        private void Wander()
        {
            _direction = _random.NextDouble() < 0.3
                ? Vector2.zero
                : Rotate(Vector2.right, Range(0f, 6.28f)) * (0.5f * _difficulty.MoveInput);
        }

        /// <summary>Duvara yaklaşınca dışarı doğru bileşeni kaldırıp içeri doğru iter (köşeye sıkışmasın).</summary>
        /// <summary>İstenen yönü, engelin etrafından dolaşan yolun bir sonraki köşesine çevirir (hız aynı kalır).</summary>
        private Vector2 FollowRoute(Vector2 self, Vector2 move)
        {
            if (_route == null || move.sqrMagnitude < 0.01f)
            {
                return move;
            }

            Vector2 next = _route(self, self + move.normalized * RouteLookAhead);
            Vector2 toNext = next - self;
            return toNext.sqrMagnitude > 0.0025f ? toNext.normalized * move.magnitude : move;
        }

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
                _escapeTimer = _difficulty.EscapePressInterval;
                return new InputFrame { GrabHeld = true };
            }

            return default;
        }

        private static Vector2 Rotate(Vector2 v, float radians)
        {
            float c = Mathf.Cos(radians), s = Mathf.Sin(radians);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        private float Range(float min, float max) => min + (float)_random.NextDouble() * (max - min);
    }
}
