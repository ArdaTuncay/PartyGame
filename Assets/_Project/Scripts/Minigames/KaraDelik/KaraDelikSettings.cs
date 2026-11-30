using UnityEngine;

namespace Kaos.Minigames.KaraDelik
{
    /// <summary>Kara Delik ayarları (F15, docs/plan/F15_YENI_MINI_OYUNLAR.md). Süre sınırı mini oyun tanımında (KaraDelik.asset) durur.</summary>
    [CreateAssetMenu(fileName = "KaraDelikSettings", menuName = "KAOS/Minigames/Kara Delik Settings")]
    public sealed class KaraDelikSettings : ScriptableObject
    {
        [Header("Arena")]
        [Tooltip("Sabit yuvarlak platformun yarıçapı (m).")]
        [Min(3f)] [SerializeField] private float platformRadius = 8f;

        [Tooltip("Karakter bu yüksekliğin altına inince elenir (m).")]
        [SerializeField] private float eliminationHeight = -5f;

        [Header("Kara delik")]
        [Tooltip("Oyun başındaki delik yarıçapı (m).")]
        [Min(0.5f)] [SerializeField] private float startRadius = 1.2f;

        [Tooltip("Süre dolarken ulaşılan delik yarıçapı (m): delik süre boyunca doğrusal büyür.")]
        [Min(0.5f)] [SerializeField] private float endRadius = 3.2f;

        [Tooltip("Deliğin platform merkezi etrafında dolaştığı alanın yarıçapı (m).")]
        [Min(0f)] [SerializeField] private float orbitRadius = 3.5f;

        [Tooltip("Deliğin yatay ve dikey dolaşma hızları (rad/sn). Farklı olunca yol eğrilir, delik kolay tahmin edilmez.")]
        [SerializeField] private Vector2 orbitSpeed = new Vector2(0.38f, 0.55f);

        [Tooltip("Delik yarıçapının bu oranının içine giren karakter yutulur (elenir).")]
        [Range(0.3f, 1f)] [SerializeField] private float swallowFraction = 0.85f;

        [Header("Çekim")]
        [Tooltip("Delik kenarından bu kadar (m) uzağa kadar çekim vardır.")]
        [Min(0f)] [SerializeField] private float pullRange = 3.5f;

        [Tooltip("Delik kenarındaki en güçlü çekim hızı (m/sn); menzilin ucunda sıfıra iner.")]
        [Min(0f)] [SerializeField] private float pullSpeed = 2.6f;

        [Tooltip("İki çekim itişi arası süre (sn).")]
        [Min(0.1f)] [SerializeField] private float pullInterval = 0.9f;

        public float PlatformRadius => platformRadius;
        public float EliminationHeight => eliminationHeight;
        public float StartRadius => startRadius;
        public float EndRadius => Mathf.Max(startRadius, endRadius);
        public float OrbitRadius => orbitRadius;
        public Vector2 OrbitSpeed => orbitSpeed;
        public float SwallowFraction => swallowFraction;
        public float PullRange => pullRange;
        public float PullSpeed => pullSpeed;
        public float PullInterval => pullInterval;
    }
}
