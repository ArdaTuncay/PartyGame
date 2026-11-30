using UnityEngine;

namespace Kaos.Minigames.Tahterevalli
{
    /// <summary>Tahterevalli ayarları (F15, docs/plan/F15_YENI_MINI_OYUNLAR.md). Süre sınırı mini oyun tanımında (Tahterevalli.asset) durur.</summary>
    [CreateAssetMenu(fileName = "TahterevalliSettings", menuName = "KAOS/Minigames/Tahterevalli Settings")]
    public sealed class TahterevalliSettings : ScriptableObject
    {
        [Header("Arena")]
        [Tooltip("Sabit yuvarlak platformun yarıçapı (m).")]
        [Min(3f)] [SerializeField] private float platformRadius = 8f;

        [Tooltip("Karakter bu yüksekliğin altına inince elenir (m).")]
        [SerializeField] private float eliminationHeight = -5f;

        [Header("Eğim")]
        [Tooltip("Ağırlık merkezi bu kadar (m) uzaktaysa platform tam eğimdedir. Küçük = daha hassas.")]
        [Min(0.5f)] [SerializeField] private float fullTiltDistance = 3.5f;

        [Tooltip("Tam eğimde herkesin kaydığı hız (m/sn).")]
        [Min(0f)] [SerializeField] private float slideSpeed = 3.2f;

        [Tooltip("İki kayma itişi arası süre (sn).")]
        [Min(0.2f)] [SerializeField] private float slideInterval = 0.7f;

        [Tooltip("Oyun başındaki eğim çarpanı.")]
        [Min(0f)] [SerializeField] private float gainStart = 1f;

        [Tooltip("Süre dolarken ulaşılan eğim çarpanı (arası doğrusal): tur ilerledikçe platform daha çok eğilir.")]
        [Min(0f)] [SerializeField] private float gainEnd = 2f;

        public float PlatformRadius => platformRadius;
        public float EliminationHeight => eliminationHeight;
        public float FullTiltDistance => fullTiltDistance;
        public float SlideSpeed => slideSpeed;
        public float SlideInterval => slideInterval;
        public float GainStart => gainStart;
        public float GainEnd => gainEnd;
    }
}
