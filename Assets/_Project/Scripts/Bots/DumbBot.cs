using System;
using Kaos.Player;
using UnityEngine;
using Random = System.Random;

namespace Kaos.Bots
{
    /// <summary>
    /// Test için "aptal bot" (Öneri C, F04 Adım 8): rastgele bir yöne bir süre yürür, ara sıra durur ve zıplar.
    /// Hiç tutmaz/fırlatmaz. Alanın dışına çok uzaklaşırsa merkeze döner (konumu verilirse).
    /// İnsanla aynı InputFrame'i üretir; ağda host her tick'te ReadFrame çağırır. Tohumlu olduğu için
    /// aynı tohum aynı davranışı verir (testler ve hata ayıklama için).
    /// Gerçek zorluk seviyeleri (Kolay/Orta/Zor) Faz 5-8'de gelir.
    /// </summary>
    public sealed class DumbBot : ICharacterInputSource
    {
        // Davranış süreleri (sn) ve olasılıklar: test botu için yeterli, ayar dosyasına gerek yok.
        private const float MinWalkSeconds = 1f;
        private const float MaxWalkSeconds = 3f;
        private const float MinIdleSeconds = 0.3f;
        private const float MaxIdleSeconds = 1f;
        private const double IdleChance = 0.25;
        private const double JumpChance = 0.3;

        private readonly Random _random;
        private readonly float _stepSeconds;
        private readonly Func<Vector2> _position;
        private readonly float _wanderRadius;

        private Vector2 _direction;
        private float _timeLeft;
        private bool _jumpQueued;

        /// <param name="seed">Rastgelelik tohumu.</param>
        /// <param name="stepSeconds">Bir simülasyon adımının süresi (ağda tick süresi).</param>
        /// <param name="position">Botun dünya düzlemindeki konumu (x, z). Verilmezse sınırsız dolaşır.</param>
        /// <param name="wanderRadius">Merkezden bu kadar uzaklaşınca merkeze döner (m).</param>
        public DumbBot(int seed, float stepSeconds, Func<Vector2> position = null, float wanderRadius = 6f)
        {
            if (stepSeconds <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(stepSeconds), stepSeconds, "Adım süresi pozitif olmalı.");
            }

            _random = new Random(seed);
            _stepSeconds = stepSeconds;
            _position = position;
            _wanderRadius = wanderRadius;
        }

        public InputFrame ReadFrame()
        {
            _timeLeft -= _stepSeconds;
            if (_timeLeft <= 0f)
            {
                ChooseNextAction();
            }

            Vector2 move = _direction;
            if (_position != null)
            {
                Vector2 here = _position();
                if (here.magnitude > _wanderRadius)
                {
                    move = -here.normalized; // Merkeze dön.
                }
            }

            // Zıplama tek adımlık basış: bir adım basılı, sonra bırakılmış.
            bool jump = _jumpQueued;
            _jumpQueued = false;

            return new InputFrame { Move = move, JumpHeld = jump, GrabHeld = false };
        }

        private void ChooseNextAction()
        {
            if (_random.NextDouble() < IdleChance)
            {
                _direction = Vector2.zero;
                _timeLeft = Range(MinIdleSeconds, MaxIdleSeconds);
                return;
            }

            float angle = (float)(_random.NextDouble() * Math.PI * 2.0);
            _direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            _timeLeft = Range(MinWalkSeconds, MaxWalkSeconds);
            _jumpQueued = _random.NextDouble() < JumpChance;
        }

        private float Range(float min, float max)
        {
            return min + (float)_random.NextDouble() * (max - min);
        }
    }
}
