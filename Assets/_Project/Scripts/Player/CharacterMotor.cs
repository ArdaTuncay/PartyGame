using System;
using UnityEngine;

namespace Kaos.Player
{
    /// <summary>
    /// Karakterin hareket hesabı: şimdiki hız + girdi + adım süresi → yeni hız, yeni yön ve zıplama.
    /// Unity fiziğine dokunmaz; tek durumu çağıranın tuttuğu JumpState'tir. Aynı girdiye her seferinde aynı sonucu
    /// verir, bu sayede Fusion'ın tahmin ve yeniden hesaplama (resimulation) döngüsünde aynen kullanılabilir.
    /// Hızı uygulayan Unity bileşeni (karakter gövdesi) Fusion ile birlikte yazılacak.
    /// </summary>
    public sealed class CharacterMotor
    {
        // Bunun altındaki girdi "yok" sayılır (analog çubuğun çok küçük titremeleri için).
        private const float InputDeadZoneSqr = 0.0001f;

        private readonly CharacterMovementSettings _settings;

        public CharacterMotor(CharacterMovementSettings settings)
        {
            _settings = settings != null ? settings : throw new ArgumentNullException(nameof(settings));
        }

        /// <summary>
        /// Yeni yatay hızı hesaplar. Dikey hız olduğu gibi korunur; onu StepVertical hesaplar.
        /// </summary>
        /// <param name="velocity">Şimdiki hız (dünya koordinatı).</param>
        /// <param name="move">InputFrame.Move: dünya düzleminde istenen yön (uzunluğu en fazla 1).</param>
        /// <param name="isGrounded">Karakter yerde mi? Havadaysa hızlanma ve yavaşlama azalır.</param>
        /// <param name="deltaTime">Adım süresi (saniye). Fusion'da sabit ağ adımı.</param>
        /// <param name="speedScale">En yüksek hız çarpanı (ör. Sıcak Bomba'da bombayı taşıyan 1,1).</param>
        public Vector3 StepVelocity(Vector3 velocity, Vector2 move, bool isGrounded, float deltaTime, float speedScale = 1f)
        {
            Vector2 input = Vector2.ClampMagnitude(move, 1f);
            var horizontal = new Vector3(velocity.x, 0f, velocity.z);
            Vector3 target = new Vector3(input.x, 0f, input.y) * (_settings.MaxSpeed * speedScale);

            bool hasInput = input.sqrMagnitude > InputDeadZoneSqr;
            float rate = hasInput ? _settings.Acceleration : _settings.Deceleration;
            if (!isGrounded)
            {
                rate *= _settings.AirControl;
            }

            Vector3 next = Vector3.MoveTowards(horizontal, target, rate * deltaTime);
            return new Vector3(next.x, velocity.y, next.z);
        }

        /// <summary>
        /// Karakterin baktığı yönü (Y açısı, derece) hareket yönüne doğru, dönüş hızı sınırıyla ve
        /// en kısa yoldan çevirir. Girdi yoksa yön değişmez.
        /// </summary>
        public float StepYaw(float yawDegrees, Vector2 move, float deltaTime)
        {
            if (move.sqrMagnitude <= InputDeadZoneSqr)
            {
                return yawDegrees;
            }

            float targetYaw = Mathf.Atan2(move.x, move.y) * Mathf.Rad2Deg;
            return Mathf.MoveTowardsAngle(yawDegrees, targetYaw, _settings.TurnSpeed * deltaTime);
        }

        /// <summary>Ayarlanan yüksekliğe çıkmak için gereken kalkış hızı: v = √(2·|g|·h).</summary>
        public float JumpVelocity => Mathf.Sqrt(2f * Mathf.Abs(_settings.Gravity) * _settings.JumpHeight);

        /// <summary>
        /// Yeni dikey hızı hesaplar: zıplama (coyote time ve jump buffer ile), yerçekimi ve yerde durma.
        /// </summary>
        /// <param name="verticalVelocity">Şimdiki dikey hız.</param>
        /// <param name="groundDetected">Yer algılayıcısı (ör. SphereCast) zemin buldu mu?</param>
        /// <param name="jumpPressed">Zıpla bu adımda YENİ mi basıldı (InputFrame.JumpPressed)? Basılı tutmak tekrar zıplatmaz.</param>
        /// <param name="state">Zıplama zamanlayıcıları; bu yöntem günceller.</param>
        /// <param name="deltaTime">Adım süresi (saniye).</param>
        /// <param name="jumped">Bu adımda zıplandıysa true (ses/efekt için).</param>
        public float StepVertical(float verticalVelocity, bool groundDetected, bool jumpPressed,
            ref JumpState state, float deltaTime, out bool jumped)
        {
            jumped = false;
            state.SinceJumped = Advance(state.SinceJumped, deltaTime);

            // Zıpladıktan hemen sonra yer algılayıcısı hâlâ "yerde" diyebilir; bu kısa sürede yerde sayılmaz.
            bool grounded = groundDetected && state.SinceJumped > _settings.GroundIgnoreAfterJump;
            state.SinceGrounded = grounded ? 0f : Advance(state.SinceGrounded, deltaTime);
            state.SincePressed = jumpPressed ? 0f : Advance(state.SincePressed, deltaTime);

            bool canJump = state.SinceGrounded <= _settings.CoyoteTime;      // yerde ya da kenardan yeni düştü
            bool wantsJump = state.SincePressed <= _settings.JumpBufferTime; // yeni basıldı ya da az önce basılmıştı
            if (canJump && wantsJump)
            {
                jumped = true;
                state.SinceJumped = 0f;
                state.SinceGrounded = JumpState.Never; // havadayken coyote ile ikinci kez zıplanmasın
                state.SincePressed = JumpState.Never;  // aynı basış bir kez kullanılır
                return JumpVelocity;
            }

            if (grounded && verticalVelocity <= 0f)
            {
                return 0f;
            }

            return verticalVelocity + _settings.Gravity * deltaTime;
        }

        private static float Advance(float seconds, float deltaTime)
        {
            return Mathf.Min(seconds + deltaTime, JumpState.Never);
        }
    }
}
