using System;
using UnityEngine;

namespace Kaos.Player
{
    /// <summary>
    /// Karakterin yatay hareket hesabı: şimdiki hız + girdi + adım süresi → yeni hız ve yeni yön.
    /// Unity fiziğine dokunmaz ve durum tutmaz; aynı girdiye her seferinde aynı sonucu verir.
    /// Bu sayede Fusion'ın tahmin ve yeniden hesaplama (resimulation) döngüsünde aynen kullanılabilir.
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
        /// Yeni hızı hesaplar. Dikey hız (zıplama ve yerçekimi) olduğu gibi korunur; o hesap Faz 2'de eklenecek.
        /// </summary>
        /// <param name="velocity">Şimdiki hız (dünya koordinatı).</param>
        /// <param name="move">InputFrame.Move: dünya düzleminde istenen yön (uzunluğu en fazla 1).</param>
        /// <param name="isGrounded">Karakter yerde mi? Havadaysa hızlanma ve yavaşlama azalır.</param>
        /// <param name="deltaTime">Adım süresi (saniye). Fusion'da sabit ağ adımı.</param>
        public Vector3 StepVelocity(Vector3 velocity, Vector2 move, bool isGrounded, float deltaTime)
        {
            Vector2 input = Vector2.ClampMagnitude(move, 1f);
            var horizontal = new Vector3(velocity.x, 0f, velocity.z);
            Vector3 target = new Vector3(input.x, 0f, input.y) * _settings.MaxSpeed;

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
    }
}
