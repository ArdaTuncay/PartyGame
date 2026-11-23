using UnityEngine;

namespace Kaos.Player
{
    /// <summary>Görsel nesneye uygulanacak poz: ölçek, öne eğilme açısı ve dikey kayma.</summary>
    public struct VisualPose
    {
        public Vector3 Scale;
        public float LeanPitch;
        public float BobOffset;
    }

    /// <summary>
    /// Esneme/basılma, öne eğilme, adım sıçraması ve nefes alma hesabı. Unity bileşenlerine bağlı değildir;
    /// kare kare ilerletilip testle denenebilir. Yalnızca görünüşü hesaplar, ağda paylaşılmaz.
    /// </summary>
    public sealed class CharacterVisualSimulator
    {
        private float _time;
        private float _stepPhase;
        private float _lean;
        private float _squashTimer;
        private float _squashIntensity;
        private float _lastVerticalVelocity;
        private bool _wasGrounded = true;

        /// <summary>Bir kare ilerler ve yeni pozu döndürür.</summary>
        public VisualPose Step(float deltaTime, Vector3 velocity, bool isGrounded, float maxSpeed, in CharacterVisualTuning tuning)
        {
            _time += deltaTime;
            float horizontalSpeed = new Vector2(velocity.x, velocity.z).magnitude;
            float speed01 = maxSpeed > 0f ? Mathf.Clamp01(horizontalSpeed / maxSpeed) : 0f;

            // Havadan yere geçiş = iniş. Ne kadar hızlı düşüldüyse o kadar basılır.
            if (isGrounded && !_wasGrounded)
            {
                _squashIntensity = Mathf.Clamp01(-_lastVerticalVelocity / Mathf.Max(tuning.hardLandingSpeed, 0.01f));
                _squashTimer = tuning.landSquashDuration;
            }
            _wasGrounded = isGrounded;
            _lastVerticalVelocity = velocity.y;

            float stretchY = VerticalStretch(deltaTime, velocity.y, isGrounded, tuning);
            float sideScale = 1f / Mathf.Sqrt(stretchY); // hacim korunur: x · y · z = 1

            float targetLean = tuning.maxLean * speed01;
            _lean = Mathf.Lerp(_lean, targetLean, 1f - Mathf.Exp(-tuning.leanDamping * deltaTime));

            _stepPhase += deltaTime * tuning.stepFrequency * speed01;
            float gait = isGrounded ? Mathf.Abs(Mathf.Sin(_stepPhase * Mathf.PI)) * tuning.bobAmplitude * speed01 : 0f;
            float breathe = Mathf.Sin(_time * 2f * Mathf.PI / Mathf.Max(tuning.breathePeriod, 0.01f))
                            * tuning.breatheAmplitude * (1f - speed01);

            return new VisualPose
            {
                Scale = new Vector3(sideScale, stretchY, sideScale),
                LeanPitch = _lean,
                BobOffset = gait + breathe,
            };
        }

        private float VerticalStretch(float deltaTime, float verticalVelocity, bool isGrounded, in CharacterVisualTuning tuning)
        {
            if (!isGrounded)
            {
                float amount = Mathf.Clamp01(Mathf.Abs(verticalVelocity) / Mathf.Max(tuning.stretchSpeed, 0.01f));
                return 1f + (tuning.airStretch - 1f) * amount;
            }

            if (_squashTimer <= 0f)
            {
                return 1f;
            }

            // İnişte en basık, sonra hızlıca (ease-out) normale döner.
            float progress = 1f - _squashTimer / Mathf.Max(tuning.landSquashDuration, 0.0001f);
            float eased = 1f - (1f - progress) * (1f - progress);
            float squashed = 1f - (1f - tuning.landSquash) * _squashIntensity;
            _squashTimer -= deltaTime;
            return Mathf.Lerp(squashed, 1f, eased);
        }
    }
}
