using UnityEngine;

namespace Kaos.Minigames.KaosZemini
{
    /// <summary>Kaos Zemini ayarları (F15, docs/plan/F15_YENI_MINI_OYUNLAR.md). Süre sınırı mini oyun tanımında (KaosZemini.asset) durur.</summary>
    [CreateAssetMenu(fileName = "KaosZeminiSettings", menuName = "KAOS/Minigames/Kaos Zemini Settings")]
    public sealed class KaosZeminiSettings : ScriptableObject
    {
        [Header("Arena")]
        [Tooltip("Sabit yuvarlak platformun yarıçapı (m).")]
        [Min(3f)] [SerializeField] private float platformRadius = 8f;

        [Tooltip("Karakter bu yüksekliğin altına inince elenir (m).")]
        [SerializeField] private float eliminationHeight = -5f;

        [Header("Zemin etkileri")]
        [Tooltip("Etkiler her bu sürede (sn) bölgeler arasında karışır.")]
        [Min(2f)] [SerializeField] private float phaseSeconds = 8f;

        [Tooltip("Hızlı zeminde koşma hızı çarpanı.")]
        [Range(1f, 2f)] [SerializeField] private float fastMultiplier = 1.5f;

        [Tooltip("Çamur zeminde koşma hızı çarpanı.")]
        [Range(0.2f, 1f)] [SerializeField] private float mudMultiplier = 0.5f;

        [Tooltip("Zıplatan zeminin yukarı fırlatma hızı (m/sn).")]
        [Min(4f)] [SerializeField] private float bounceSpeed = 11f;

        [Tooltip("Zıplatan zeminde iki fırlatma arası en az süre (sn).")]
        [Min(0.3f)] [SerializeField] private float bounceCooldown = 1f;

        [Tooltip("Kayan bantta merkezden dışarı itme hızı (m/sn).")]
        [Min(1f)] [SerializeField] private float conveyorSpeed = 2f;

        [Tooltip("Kayan bantta iki itme arası süre (sn).")]
        [Min(0.2f)] [SerializeField] private float conveyorInterval = 1.2f;

        [Tooltip("Kayan bant merkeze bu kadar (m) yakın yerde itmez: merkez her zaman güvenli.")]
        [Min(0f)] [SerializeField] private float conveyorInnerRadius = 2.5f;

        public float PlatformRadius => platformRadius;
        public float EliminationHeight => eliminationHeight;
        public float PhaseSeconds => phaseSeconds;
        public float FastMultiplier => fastMultiplier;
        public float MudMultiplier => mudMultiplier;
        public float BounceSpeed => bounceSpeed;
        public float BounceCooldown => bounceCooldown;
        public float ConveyorSpeed => conveyorSpeed;
        public float ConveyorInterval => conveyorInterval;
        public float ConveyorInnerRadius => conveyorInnerRadius;
    }
}
