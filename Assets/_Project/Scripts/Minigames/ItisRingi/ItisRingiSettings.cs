using UnityEngine;

namespace Kaos.Minigames.ItisRingi
{
    /// <summary>
    /// İtiş Ringi ayarları (F05, vizyon 7.3). Yuvarlak platform eşmerkezli halkalardan oluşur; halkalar dıştan içe
    /// sırayla düşer, ortadaki daire hiç düşmez. Oynayıp birlikte ayarlanacak sayılardır.
    /// Süre sınırı bu dosyada değil, mini oyun tanımında (ItisRingi.asset) durur.
    /// </summary>
    [CreateAssetMenu(fileName = "ItisRingiSettings", menuName = "KAOS/Minigames/Itis Ringi Settings")]
    public sealed class ItisRingiSettings : ScriptableObject
    {
        [Header("Platform")]
        [Tooltip("Başlangıçtaki platform yarıçapı (m). Çap 16 m → 8.")]
        [Min(1f)] [SerializeField] private float platformRadius = 8f;

        [Tooltip("Hiç düşmeyen ortadaki dairenin yarıçapı (m). Çap 5 m → 2,5.")]
        [Min(0.5f)] [SerializeField] private float minRadius = 2.5f;

        [Tooltip("Düşen halka sayısı (ortadaki daire hariç).")]
        [Range(1, 8)] [SerializeField] private int fallingRingCount = 3;

        [Header("Zamanlama (sn, oyunun başından itibaren)")]
        [Tooltip("İlk halkanın düştüğü an.")]
        [Min(0f)] [SerializeField] private float firstFallTime = 20f;

        [Tooltip("İki halka düşüşü arasındaki süre.")]
        [Min(0.1f)] [SerializeField] private float fallInterval = 15f;

        [Tooltip("Halka düşmeden önce bu kadar süre titrer (uyarı).")]
        [Min(0f)] [SerializeField] private float warningSeconds = 1.5f;

        [Header("Süre dolunca (karar 2026-11-25)")]
        [Tooltip("Açık: süre dolunca ortadaki daire de titreyip düşer, en son düşen kazanır (ani ölüm). Kapalı: kalanlar ortak 1.")]
        [SerializeField] private bool suddenDeath = true;

        [Header("Elenme")]
        [Tooltip("Karakter bu yüksekliğin altına inince elenir (m).")]
        [SerializeField] private float eliminationHeight = -5f;

        public float PlatformRadius => platformRadius;
        public float MinRadius => minRadius;
        public int FallingRingCount => fallingRingCount;
        public float FirstFallTime => firstFallTime;
        public float FallInterval => fallInterval;
        public float WarningSeconds => warningSeconds;
        public float EliminationHeight => eliminationHeight;
        public bool SuddenDeath => suddenDeath;

        private void OnValidate()
        {
            if (minRadius >= platformRadius)
            {
                minRadius = platformRadius * 0.5f;
            }

            if (warningSeconds > fallInterval)
            {
                warningSeconds = fallInterval;
            }
        }
    }
}
