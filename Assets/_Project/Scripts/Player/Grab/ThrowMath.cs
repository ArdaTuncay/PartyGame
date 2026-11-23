using UnityEngine;

namespace Kaos.Player.Grab
{
    /// <summary>
    /// Fırlatma hesabı: basılı tutma süresinden güç, güçten hız. Unity bileşenlerine bağlı değildir.
    /// </summary>
    public static class ThrowMath
    {
        /// <summary>Basılı tutma süresinden fırlatma gücü (0 = hiç doldurmadan, 1 = tam güç).</summary>
        public static float Charge01(float heldSeconds, float chargeTime)
        {
            return chargeTime <= 0f ? 1f : Mathf.Clamp01(heldSeconds / chargeTime);
        }

        /// <summary>
        /// Fırlatma hızı: karakterin baktığı yatay yöne, ayarlı açıyla yukarı doğru.
        /// Büyüklük güce göre en düşük ile en yüksek hız arasındadır.
        /// </summary>
        public static Vector3 Velocity(Vector3 facing, float charge01, float minSpeed, float maxSpeed, float upAngleDegrees)
        {
            var flat = new Vector3(facing.x, 0f, facing.z);
            flat = flat.sqrMagnitude > 1e-6f ? flat.normalized : Vector3.forward;

            float speed = Mathf.Lerp(minSpeed, maxSpeed, Mathf.Clamp01(charge01));
            float angle = upAngleDegrees * Mathf.Deg2Rad;
            return flat * (Mathf.Cos(angle) * speed) + Vector3.up * (Mathf.Sin(angle) * speed);
        }

        /// <summary>Ayar dosyasındaki değerlerle fırlatma hızı.</summary>
        public static Vector3 Velocity(Vector3 facing, float charge01, GrabThrowSettings settings)
        {
            return Velocity(facing, charge01, settings.MinThrowSpeed, settings.MaxThrowSpeed, settings.ThrowUpAngle);
        }
    }
}
