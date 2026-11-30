using UnityEngine;

namespace Kaos.Minigames.KaraDelik
{
    /// <summary>
    /// Kara Delik kuralları (F15): platformda dolaşan ve büyüyen bir kara delik vardır; çekim alanındaki karakter deliğe doğru çekilir,
    /// deliğin içine girenler yutulur (elenir). Konum ve yarıçap yalnızca oyun süresinin işlevidir; ağda herkes aynı sonucu hesaplar.
    /// Unity'ye ve ağa bağlı değildir.
    /// </summary>
    public static class KaraDelikRules
    {
        /// <summary>
        /// Deliğin merkezi (x, z) bu anda: oyun başında platformun tam ortasında doğar (doğma noktaları kenarda, kimse ilk anda çekilmez),
        /// sonra merkez etrafında yavaşça kıvrılan bir yolda dolaşır.
        /// </summary>
        public static Vector2 HolePosition(float elapsedSeconds, KaraDelikSettings settings)
        {
            float t = Mathf.Max(0f, elapsedSeconds);
            return new Vector2(
                Mathf.Sin(t * settings.OrbitSpeed.x) * settings.OrbitRadius,
                Mathf.Sin(t * settings.OrbitSpeed.y) * settings.OrbitRadius);
        }

        /// <summary>Delik yarıçapı: oyun başında başlangıç, süre dolunca bitiş değeri (arası doğrusal). Süre sınırı yoksa başlangıçta kalır.</summary>
        public static float HoleRadius(float elapsedSeconds, float durationSeconds, KaraDelikSettings settings)
        {
            if (durationSeconds <= 0f)
            {
                return settings.StartRadius;
            }

            return Mathf.Lerp(settings.StartRadius, settings.EndRadius, Mathf.Clamp01(elapsedSeconds / durationSeconds));
        }

        /// <summary>Konum deliğin yutma bölgesinde mi?</summary>
        public static bool IsSwallowed(Vector2 position, Vector2 holeCenter, float holeRadius, KaraDelikSettings settings)
        {
            return Vector2.Distance(position, holeCenter) <= holeRadius * settings.SwallowFraction;
        }

        /// <summary>
        /// Çekim hızı (x, z): deliğe doğru; delik kenarında en güçlü (PullSpeed), menzilin ucunda sıfır, daha uzakta ve deliğin içinde sıfır
        /// (içindekiler zaten yutulur).
        /// </summary>
        public static Vector2 PullVelocity(Vector2 position, Vector2 holeCenter, float holeRadius, KaraDelikSettings settings)
        {
            Vector2 toHole = holeCenter - position;
            float distance = toHole.magnitude;
            float outside = distance - holeRadius;
            if (distance < 0.0001f || outside > settings.PullRange || settings.PullRange <= 0f)
            {
                return Vector2.zero;
            }

            float strength = Mathf.Clamp01(1f - Mathf.Max(0f, outside) / settings.PullRange);
            return toHole / distance * (settings.PullSpeed * strength);
        }
    }
}
