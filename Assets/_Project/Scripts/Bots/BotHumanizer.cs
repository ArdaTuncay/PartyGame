using System;
using Kaos.Player;
using Kaos.Player.Grab;
using UnityEngine;

namespace Kaos.Bots
{
    /// <summary>
    /// Bot insanlaştırıcı (2026-12-04, proje sahibi: "botlar insanın tepki veremeyeceği kadar iyi, sağ-sol takılıyor").
    /// Herhangi bir bot beyninin ürettiği girdiyi, bir insanın elinin yapabileceğine çevirir; bütün mini oyunlarda ortak çalışır:
    /// <list type="bullet">
    /// <item>Yön: analog çubuk bir anda ters yöne dönmez; dönüş hızı sınırlı, ani geri dönüşte yavaşlar (titreme yerine yumuşak yay).</item>
    /// <item>Tutma: rakip menzile girince hemen değil, tepki süresi kadar sonra basar; iki tutma denemesi arasında bekler.</item>
    /// <item>Fırlatma: tuttuktan sonra en az birkaç onda bir saniye taşır (tutulan oyuncunun kurtulmaya fırsatı olur).</item>
    /// <item>Kurtulma: tuşa insanın basabileceğinden hızlı basmaz.</item>
    /// </list>
    /// Beyin hiçbir şey bilmez; yalnızca çıkışı süzülür. Unity'ye bağlı değildir (testli).
    /// </summary>
    public sealed class BotHumanizer : ICharacterInputSource
    {
        private const float AccelerationPerSecond = 5f; // Çubuk itme miktarının değişim hızı (0 → 1 ≈ 0,2 sn).
        private const float StopPerSecond = 7f;         // Bırakınca çubuğun ortaya dönme hızı.
        private const float ReverseAngle = 120f;        // Bundan keskin dönüşte önce yavaşlar (insan ani geri dönüşte durur).
        private const float ReverseSlowdown = 0.35f;
        private const float MinEscapePressGap = 0.12f;  // İnsan en hızlı ~8 basış/sn.
        private const float CommitAfterPressSeconds = 0.1f; // Basıştan sonra da bir an aynı yöne bakar (tutma o adımda tamamlanır).

        private readonly ICharacterInputSource _brain;
        private readonly Func<CharacterAction> _action;
        private readonly float _step;
        private readonly float _turnDegreesPerSecond;
        private readonly float _reactionSeconds;
        private readonly float _cooldownSeconds;
        private readonly float _minHoldSeconds;

        private Vector2 _move;
        private bool _pressed;
        private bool _tapOnly;     // Gecikmeli basış beyin artık basmıyorken geldi: tek adımlık dokunuş.
        private bool _rawWas;
        private bool _scheduled;   // Karar verildi, basış tepki süresi sonra yapılacak.
        private float _fireIn;
        private float _chargeFrom = -1f;   // Doldurma basışının taşıma süresinde başlayacağı an (-1: bekleyen doldurma yok).
        private float _chargeLength = -1f; // Beynin doldurduğu süre (-1: beyin hâlâ basıyor).
        private float _brainChargedAt;
        private Vector2 _brainMove;
        private Vector2 _committedMove;  // Tutma kararı anındaki yön.
        private float _commitLeft;
        private float _cooldownLeft;
        private float _holdingSeconds;
        private float _sincePress = float.MaxValue;
        private CharacterAction _lastAction;

        /// <param name="brain">Asıl bot beyni.</param>
        /// <param name="action">Karakterin şu anki durumu (serbest, tutuyor, tutuluyor...).</param>
        /// <param name="difficulty">Tepki ve beceri sayıları; null ise Orta değerleri.</param>
        public BotHumanizer(ICharacterInputSource brain, Func<CharacterAction> action, float stepSeconds, BotDifficulty difficulty)
        {
            if (stepSeconds <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(stepSeconds));
            }

            _brain = brain ?? throw new ArgumentNullException(nameof(brain));
            _action = action ?? throw new ArgumentNullException(nameof(action));
            _step = stepSeconds;
            BotLevel level = difficulty != null ? difficulty.Level : BotLevel.Medium;
            _turnDegreesPerSecond = BotDifficulty.TurnSpeedFor(level);
            _reactionSeconds = BotDifficulty.GrabReactionFor(level);
            _cooldownSeconds = BotDifficulty.GrabCooldownFor(level);
            _minHoldSeconds = BotDifficulty.MinHoldBeforeThrowFor(level);
        }

        public InputFrame ReadFrame()
        {
            InputFrame frame = _brain.ReadFrame();
            CharacterAction action = _action();
            _brainMove = frame.Move;
            frame.GrabHeld = GateGrab(frame.GrabHeld, action);
            // Tutmaya karar verildiyse basış gelene kadar o anki yöne bağlı kal (insan hamleye karar verince döner gitmez);
            // yoksa "bas ve yoluna devam" eden beyinlerin gecikmeli basışı arkasını döndüğü rakibe gider, hep ıskalar.
            bool committed = _commitLeft > 0f && action == CharacterAction.Normal;
            _commitLeft = Mathf.Max(0f, _commitLeft - _step);
            frame.Move = SmoothMove(committed ? _committedMove : frame.Move);
            _lastAction = action;
            return frame;
        }

        /// <summary>Çubuk yönünü dönüş hızı sınırıyla hedefe çevirir; itme miktarı da yumuşak değişir.</summary>
        private Vector2 SmoothMove(Vector2 raw)
        {
            Vector2 target = Vector2.ClampMagnitude(raw, 1f);
            float targetMagnitude = target.magnitude;
            float currentMagnitude = _move.magnitude;
            if (targetMagnitude < 0.01f)
            {
                _move = Vector2.MoveTowards(_move, Vector2.zero, StopPerSecond * _step);
                return _move;
            }

            Vector2 targetDirection = target / targetMagnitude;
            Vector2 currentDirection = currentMagnitude > 0.05f ? _move / currentMagnitude : targetDirection;
            float angle = Vector2.SignedAngle(currentDirection, targetDirection);
            float maxTurn = _turnDegreesPerSecond * _step;
            Vector2 direction = Rotate(currentDirection, Mathf.Clamp(angle, -maxTurn, maxTurn) * Mathf.Deg2Rad);

            float wanted = Mathf.Abs(angle) > ReverseAngle ? targetMagnitude * ReverseSlowdown : targetMagnitude;
            float magnitude = Mathf.MoveTowards(currentMagnitude, wanted, AccelerationPerSecond * _step);
            if (currentMagnitude <= 0.05f)
            {
                magnitude = Mathf.Min(wanted, AccelerationPerSecond * _step); // Duruştan kalkış.
            }

            _move = direction * magnitude;
            return _move;
        }

        /// <summary>Tut/Fırlat tuşunu insan sınırlarından geçirir.</summary>
        private bool GateGrab(bool raw, CharacterAction action)
        {
            _cooldownLeft = Mathf.Max(0f, _cooldownLeft - _step);
            _sincePress = Mathf.Min(_sincePress + _step, 1000f);
            _holdingSeconds = action == CharacterAction.Holding ? _holdingSeconds + _step : 0f;
            bool rising = raw && !_rawWas;
            _rawWas = raw;
            if (action != _lastAction)
            {
                _pressed = _pressed && raw;
                _scheduled = false;
                _tapOnly = false;
                _chargeFrom = -1f;
                _commitLeft = 0f;
            }

            switch (action)
            {
                case CharacterAction.Normal:
                    return GateFreePress(raw, rising);
                case CharacterAction.Holding:
                    return GateCharge(raw, rising);
                case CharacterAction.Held:
                    if (!raw)
                    {
                        _pressed = false;
                        return false;
                    }

                    if (_pressed)
                    {
                        return true;
                    }

                    if (_sincePress >= MinEscapePressGap)
                    {
                        _pressed = true;
                        _sincePress = 0f;
                        return true;
                    }

                    return false;
                default:
                    _pressed = raw;
                    return raw;
            }
        }

        /// <summary>
        /// Serbestken basış (rakibi/topu tutma ya da Sıcak Bomba'da bombayı atma): beyin basmaya karar verdiği an (yeni basış) akılda
        /// tutulur ve tepki süresi sonra basılır; beyin o arada vazgeçse bile (insan da karar verdiyse basar, ıskalayabilir).
        /// Bekleme süresindeki yeni kararlar yok sayılır. Beyin hâlâ basılı tutuyorsa basış onunla birlikte sürer (doldurma).
        /// </summary>
        private bool GateFreePress(bool raw, bool rising)
        {
            if (_pressed)
            {
                if (_tapOnly)
                {
                    _pressed = false;
                    _tapOnly = false;
                    return false;
                }

                _pressed = raw; // Başlamış basış: bırakış aynen geçer.
                return raw;
            }

            if (rising && !_scheduled && _cooldownLeft <= 0f)
            {
                _scheduled = true;
                _fireIn = _reactionSeconds;
                _committedMove = _brainMove;
                _commitLeft = _reactionSeconds + CommitAfterPressSeconds;
            }

            if (!_scheduled)
            {
                return false;
            }

            _fireIn -= _step;
            if (_fireIn > 0f)
            {
                return false;
            }

            _scheduled = false;
            _pressed = true;
            _tapOnly = !raw;
            _cooldownLeft = _cooldownSeconds;
            _sincePress = 0f;
            return true;
        }

        /// <summary>
        /// Tutarken doldurma (fırlatma) basışı: en az taşıma süresinden önce başlamaz. Beyin daha erken doldurmaya başladıysa
        /// basış o kadar ertelenir ama süresi korunur (fırlatma gücü beynin hesapladığı gibi kalır; yalnızca zamanı insanileşir).
        /// </summary>
        private bool GateCharge(bool raw, bool rising)
        {
            if (_chargeFrom < 0f)
            {
                if (_pressed)
                {
                    _pressed = raw; // Tutma basışı sürüyor: bırakış aynen geçer.
                    return raw;
                }

                if (!rising)
                {
                    return false;
                }

                _brainChargedAt = _holdingSeconds;
                _chargeFrom = Mathf.Max(_holdingSeconds, _minHoldSeconds);
                _chargeLength = -1f;
            }

            if (_chargeLength < 0f && !raw)
            {
                _chargeLength = _holdingSeconds - _brainChargedAt;
            }

            if (_holdingSeconds < _chargeFrom - 0.0001f)
            {
                return false;
            }

            bool on = _chargeLength < 0f || _holdingSeconds < _chargeFrom + _chargeLength - 0.0001f;
            if (on && !_pressed)
            {
                _sincePress = 0f;
            }

            _pressed = on;
            if (!on)
            {
                _chargeFrom = -1f; // Bırakıldı (fırlatma); sonraki doldurma yeni bir basışla başlar.
            }

            return on;
        }

        private static Vector2 Rotate(Vector2 v, float radians)
        {
            float c = Mathf.Cos(radians), s = Mathf.Sin(radians);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }
    }
}
