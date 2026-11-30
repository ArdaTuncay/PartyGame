using UnityEngine;

namespace Kaos.Minigames.Kutuplar
{
    /// <summary>Kutuplar ayarları (F15, docs/plan/F15_YENI_MINI_OYUNLAR.md). Süre sınırı mini oyun tanımında (Kutuplar.asset) durur.</summary>
    [CreateAssetMenu(fileName = "KutuplarSettings", menuName = "KAOS/Minigames/Kutuplar Settings")]
    public sealed class KutuplarSettings : ScriptableObject
    {
        [Header("Arena")]
        [Tooltip("Sabit yuvarlak platformun yarıçapı (m).")]
        [Min(3f)] [SerializeField] private float platformRadius = 8f;

        [Tooltip("Karakter bu yüksekliğin altına inince elenir (m).")]
        [SerializeField] private float eliminationHeight = -5f;

        [Header("Kutuplar")]
        [Tooltip("Kutuplar her bu sürede (sn) yeniden karışır.")]
        [Min(3f)] [SerializeField] private float phaseSeconds = 10f;

        [Tooltip("İki oyuncu bu mesafeden (m) yakınsa birbirini etkiler.")]
        [Min(1f)] [SerializeField] private float range = 4f;

        [Tooltip("Birbirine çok yakınken en güçlü çekme/itme hızı (m/sn); menzilin ucunda sıfıra iner.")]
        [Min(0f)] [SerializeField] private float forceSpeed = 3.4f;

        [Tooltip("İki çekme/itme itişi arası süre (sn).")]
        [Min(0.2f)] [SerializeField] private float forceInterval = 0.8f;

        public float PlatformRadius => platformRadius;
        public float EliminationHeight => eliminationHeight;
        public float PhaseSeconds => phaseSeconds;
        public float Range => range;
        public float ForceSpeed => forceSpeed;
        public float ForceInterval => forceInterval;
    }
}
