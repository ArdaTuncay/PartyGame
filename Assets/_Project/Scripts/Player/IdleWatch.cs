namespace Kaos.Player
{
    /// <summary>
    /// Hareketsizlik denetimi (F17.5): bir oyuncu oyun sürerken belli bir süre hiçbir şey yapmazsa (hareket, zıplama, tutma yok)
    /// "hareketsiz" sayılır ve kendisine uyarı gösterilir. Unity'ye ve ağa bağlı değildir; host her ağ adımında çağırır.
    /// </summary>
    public static class IdleWatch
    {
        /// <summary>Bu süre (sn) boyunca hiçbir girdi yoksa oyuncu hareketsiz sayılır.</summary>
        public const float WarnSeconds = 8f;

        /// <summary>Hareketsiz geçen süre: girdi varsa sıfırlanır, yoksa <paramref name="deltaSeconds"/> eklenir.</summary>
        public static float Next(float idleSeconds, bool active, float deltaSeconds)
        {
            return active ? 0f : idleSeconds + (deltaSeconds > 0f ? deltaSeconds : 0f);
        }

        public static bool IsIdle(float idleSeconds) => idleSeconds >= WarnSeconds;
    }
}
