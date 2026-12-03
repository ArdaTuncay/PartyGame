using System;
using Kaos.Minigames.NewWave;
using Kaos.Player;
using Kaos.Player.Grab;
using UnityEngine;
using Random = System.Random;

namespace Kaos.Bots
{
    /// <summary>
    /// Kaos Koşusu bot katmanı (2026-12-04): iç beynin (rota + öndeki rakibi tutma) üstüne pist engellerini ekler.
    /// Süpürge yaklaşınca zıplar; iticinin önünde, blok geçeceği yeri kapatmayacak ana kadar bekler.
    /// İnsan gibi ıskalar: her geçişte bir kez karar verir (Kolay sık unutur/geç kalır, Zor seyrek). Unity sahnesine bağlı değildir.
    /// </summary>
    public sealed class RaceHazardBot : ICharacterInputSource
    {
        private const float JumpLeadSeconds = 0.2f;   // Çubuk gelmeden bu kadar önce zıpla (ayaklar ~0,1 sn'de çubuk üstüne çıkar).
        private const float PusherApproachFar = 2.8f; // İticinin bu kadar önünde bekleme bölgesi başlar...
        private const float PusherApproachNear = 1.3f; // ...ve burada biter (artık geçiyor). Çarpma bölgesinin (1,1 m) dışında bekler.
        private const float PusherCrossSeconds = 0.55f;
        private const float MaxWaitSeconds = 3f;

        private readonly ICharacterInputSource _inner;
        private readonly Random _random;
        private readonly float _step;
        private readonly Func<Vector2> _position;
        private readonly Func<float> _time;
        private readonly Func<CharacterAction> _action;
        private readonly float _jumpSkill;
        private readonly float _timingNoise;
        private readonly float _waitSkill;

        private readonly bool[] _armed;
        private readonly bool[] _willJump;
        private readonly bool[] _jumped;
        private readonly float[] _lead;
        private readonly float[] _previousSeconds;
        private Vector2 _lastPosition;
        private Vector2 _velocity;
        private bool _hasLastPosition;
        private int _pusher = -1;
        private bool _pusherWaits;
        private float _waited;

        public RaceHazardBot(ICharacterInputSource inner, int seed, float stepSeconds, BotDifficulty difficulty, Func<Vector2> position,
            Func<float> time, Func<CharacterAction> action)
        {
            _inner = inner ?? throw new ArgumentNullException(nameof(inner));
            _random = new Random(seed);
            _step = stepSeconds;
            _position = position ?? throw new ArgumentNullException(nameof(position));
            _time = time ?? throw new ArgumentNullException(nameof(time));
            _action = action ?? throw new ArgumentNullException(nameof(action));
            BotLevel level = difficulty != null ? difficulty.Level : BotLevel.Medium;
            _jumpSkill = level == BotLevel.Easy ? 0.4f : level == BotLevel.Medium ? 0.7f : 0.88f;
            _timingNoise = level == BotLevel.Easy ? 0.12f : level == BotLevel.Medium ? 0.07f : 0.04f;
            _waitSkill = level == BotLevel.Easy ? 0.35f : level == BotLevel.Medium ? 0.7f : 0.9f;

            int sweepers = RaceCourse.Sweepers.Length;
            _armed = new bool[sweepers];
            _willJump = new bool[sweepers];
            _jumped = new bool[sweepers];
            _lead = new float[sweepers];
            _previousSeconds = new float[sweepers];
            for (int i = 0; i < sweepers; i++)
            {
                _previousSeconds[i] = float.PositiveInfinity;
            }
        }

        public InputFrame ReadFrame()
        {
            InputFrame frame = _inner.ReadFrame();
            if (_action() != CharacterAction.Normal)
            {
                return frame;
            }

            Vector2 position = _position();
            float time = _time();
            TrackVelocity(position);
            if (JumpOverSweeper(position, time))
            {
                frame.JumpHeld = true;
            }

            if (WaitForPusher(position, time))
            {
                frame.Move = Vector2.zero;
                frame.GrabHeld = false;
            }

            return frame;
        }

        /// <summary>Konum farkından yatay hız (ışınlanma/yeniden doğmada sıfırlanır).</summary>
        private void TrackVelocity(Vector2 position)
        {
            if (_hasLastPosition)
            {
                Vector2 raw = (position - _lastPosition) / _step;
                _velocity = raw.magnitude > 20f ? Vector2.zero : Vector2.Lerp(_velocity, raw, 0.5f);
            }

            _lastPosition = position;
            _hasLastPosition = true;
        }

        /// <summary>Çubuk bu geçişte yaklaşıyorsa ve bot "fark ettiyse" doğru anda bir kez zıplar.</summary>
        private bool JumpOverSweeper(Vector2 position, float time)
        {
            bool jump = false;
            for (int i = 0; i < RaceCourse.Sweepers.Length; i++)
            {
                float seconds = RaceCourse.Sweepers[i].SecondsUntilHit(position, _velocity, time);
                bool passed = seconds > _previousSeconds[i] + 0.15f; // Çubuk geçti, sıradaki kol geliyor.
                _previousSeconds[i] = seconds;
                if (float.IsInfinity(seconds) || seconds > 0.6f || passed)
                {
                    _armed[i] = false; // Çubuk uzakta: sonraki geçiş için yeniden karar verilecek.
                    continue;
                }

                if (!_armed[i])
                {
                    _armed[i] = true;
                    _jumped[i] = false;
                    _willJump[i] = _random.NextDouble() < _jumpSkill;
                    _lead[i] = JumpLeadSeconds + ((float)_random.NextDouble() * 2f - 1f) * _timingNoise;
                }

                if (_willJump[i] && !_jumped[i] && seconds <= _lead[i])
                {
                    _jumped[i] = true;
                    jump = true;
                }
            }

            return jump;
        }

        /// <summary>İticinin önündeyse ve blok geçiş anında yolu kapatacaksa bekler (en çok birkaç saniye).</summary>
        private bool WaitForPusher(Vector2 position, float time)
        {
            for (int i = 0; i < RaceCourse.Pushers.Length; i++)
            {
                RacePusher pusher = RaceCourse.Pushers[i];
                float ahead = pusher.Z - position.y;
                if (ahead < PusherApproachNear || ahead > PusherApproachFar)
                {
                    continue;
                }

                if (_pusher != i)
                {
                    _pusher = i;
                    _pusherWaits = _random.NextDouble() < _waitSkill;
                    _waited = 0f;
                }

                if (!_pusherWaits || _waited > MaxWaitSeconds)
                {
                    return false;
                }

                bool blocked = pusher.CoversWithin(position.x, time, PusherCrossSeconds, 0.3f);
                if (blocked)
                {
                    _waited += _step;
                }

                return blocked;
            }

            return false;
        }
    }
}
