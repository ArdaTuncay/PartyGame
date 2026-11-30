using UnityEngine;

namespace Kaos.Minigames.Yanki
{
    /// <summary>
    /// Yankı mini oyununun ayarları (F15, docs/plan/F15_YENI_MINI_OYUNLAR.md). Sayılar oynayınca birlikte ayarlanır.
    /// Süre sınırı mini oyun tanımında (Yanki.asset) durur.
    /// </summary>
    [CreateAssetMenu(fileName = "YankiSettings", menuName = "KAOS/Minigames/Yanki Settings")]
    public sealed class YankiSettings : ScriptableObject
    {
        [Header("Arena")]
        [Tooltip("Sabit yuvarlak platformun yarıçapı (m).")]
        [Min(3f)] [SerializeField] private float platformRadius = 9f;

        [Tooltip("Karakter bu yüksekliğin altına inince elenir (m).")]
        [SerializeField] private float eliminationHeight = -5f;

        [Header("Hayalet")]
        [Tooltip("Hayalet döngüsü (sn): her bu sürede bir, son bu kadar saniyelik yürüyüşler hayalet olarak oynar.")]
        [Min(2f)] [SerializeField] private float cycleSeconds = 8f;

        [Tooltip("Konum kaydı aralığı (sn). Küçük = daha akıcı hayalet, daha çok bellek.")]
        [Min(0.02f)] [SerializeField] private float sampleSeconds = 0.0625f;

        [Tooltip("Hayalet yolunu kaç kez oynar (sonra kaybolur).")]
        [Range(1, 4)] [SerializeField] private int ghostLoops = 2;

        [Header("Savurma")]
        [Tooltip("Hayalete bu kadar yakın (yatayda, m) olan oyuncu savrulur.")]
        [Min(0.3f)] [SerializeField] private float hitRadius = 0.9f;

        [Tooltip("Savrulma hızı (m/sn), hayaletin gittiği yöne.")]
        [Min(1f)] [SerializeField] private float hitSpeed = 9f;

        [Tooltip("Savrulurken yukarı hız (m/sn).")]
        [Min(0f)] [SerializeField] private float hitLift = 3f;

        [Tooltip("Aynı hayalet aynı oyuncuyu bu süre içinde tekrar savuramaz (sn).")]
        [Min(0.1f)] [SerializeField] private float hitCooldown = 0.8f;

        [Tooltip("Hayalet bundan yavaşsa (m/sn) yön olarak 'hayaletten uzağa' kullanılır.")]
        [Min(0f)] [SerializeField] private float minDirectionSpeed = 0.5f;

        public float PlatformRadius => platformRadius;
        public float EliminationHeight => eliminationHeight;
        public float CycleSeconds => cycleSeconds;
        public float SampleSeconds => sampleSeconds;
        public int GhostLoops => ghostLoops;
        public float HitRadius => hitRadius;
        public float HitSpeed => hitSpeed;
        public float HitLift => hitLift;
        public float HitCooldown => hitCooldown;
        public float MinDirectionSpeed => minDirectionSpeed;
    }
}
