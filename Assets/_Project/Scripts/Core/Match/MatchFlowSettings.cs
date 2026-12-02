using UnityEngine;

namespace Kaos.Match
{
    /// <summary>
    /// Maç akışındaki ekran süreleri (vizyon Bölüm 3). Oynayıp birlikte ayarlanacak sayılardır;
    /// ağda herkes aynı dosyayı kullanır, ama süreleri yalnızca host işletir.
    /// </summary>
    [CreateAssetMenu(fileName = "MatchFlowSettings", menuName = "KAOS/Match/Match Flow Settings")]
    public sealed class MatchFlowSettings : ScriptableObject
    {
        /// <summary>Lobide seçilebilen tur sayıları (vizyon Bölüm 3).</summary>
        public static readonly int[] AllowedRoundCounts = { 5, 10, 15 };

        /// <summary>Kaos Turnuvası seçilince lobinin varsayılan tur sayısı (karar 2026-12-02: 5 tur masada kısa kalıyor).</summary>
        public const int BoardDefaultRoundCount = 10;

        public const int MinPlayers = 2;
        public const int MaxPlayers = 4;

        [Tooltip("Tanıtım ekranı: mini oyunun adı, kuralı ve kontrolleri (sn).")]
        [Min(0f)] [SerializeField] private float introSeconds = 5f;

        [Tooltip("3-2-1 geri sayımı (sn).")]
        [Min(0f)] [SerializeField] private float countdownSeconds = 3f;

        [Tooltip("Tur sonucu ekranı: sıra ve kazanılan puan (sn).")]
        [Min(0f)] [SerializeField] private float roundResultSeconds = 4f;

        [Tooltip("Genel skor tablosu (sn).")]
        [Min(0f)] [SerializeField] private float scoreboardSeconds = 4f;

        [Tooltip("\"Final düellosu!\" duyurusu (sn); maç sonunda birinciler berabereyse.")]
        [Min(0f)] [SerializeField] private float tiebreakerAnnounceSeconds = 3f;

        [Tooltip("Kaos Kuralları açıkken bir turda kural çıkma olasılığı (0-1). Art arda iki tur kural çıkmaz.")]
        [Range(0f, 1f)] [SerializeField] private float chaosChance = 0.35f;

        public float ChaosChance => chaosChance;
        public float IntroSeconds => introSeconds;
        public float CountdownSeconds => countdownSeconds;
        public float RoundResultSeconds => roundResultSeconds;
        public float ScoreboardSeconds => scoreboardSeconds;
        public float TiebreakerAnnounceSeconds => tiebreakerAnnounceSeconds;

        public static bool IsAllowedRoundCount(int roundCount)
        {
            return System.Array.IndexOf(AllowedRoundCounts, roundCount) >= 0;
        }
    }
}
