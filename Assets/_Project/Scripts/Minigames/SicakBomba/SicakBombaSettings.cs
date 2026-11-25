using UnityEngine;

namespace Kaos.Minigames.SicakBomba
{
    /// <summary>
    /// Sıcak Bomba ayarları (F07, vizyon 7.1). Plandaki tasarım sorularının önerileri varsayılan olarak burada;
    /// proje sahibinin kararıyla değiştirilebilir (F07 Bölüm 5).
    /// </summary>
    [CreateAssetMenu(fileName = "SicakBombaSettings", menuName = "KAOS/Minigames/Sicak Bomba Settings")]
    public sealed class SicakBombaSettings : ScriptableObject
    {
        [Header("Bomba süresi (gizli)")]
        [Tooltip("Bomba en erken bu kadar sonra patlar (sn). Vizyon: 10-20 sn.")]
        [Min(1f)] [SerializeField] private float minFuseSeconds = 10f;

        [Tooltip("Bomba en geç bu kadar sonra patlar (sn).")]
        [Min(1f)] [SerializeField] private float maxFuseSeconds = 20f;

        [Tooltip("Patlamadan sonra yeni bombanın gelmesine kadar geçen süre (sn).")]
        [Min(0f)] [SerializeField] private float newBombDelay = 2f;

        [Header("Aktarma (F07 tasarım soruları, öneriler)")]
        [Tooltip("Bombayı yeni alan bu süre boyunca başkasına veremez/fırlatamaz (sn). Ping-pong'u önler.")]
        [Min(0f)] [SerializeField] private float passCooldown = 0.5f;

        [Tooltip("Fırlatılan bomba bu süre kimseye değmezse en yakın oyuncuya geçer (sn).")]
        [Min(0.1f)] [SerializeField] private float looseTimeout = 3f;

        [Tooltip("Bomba taşıyanın koşma hızı çarpanı (kovalamayı kolaylaştırır). Karakter gövdesi kullanır.")]
        [Range(1f, 1.5f)] [SerializeField] private float carrierSpeedMultiplier = 1.1f;

        [Tooltip("İki karakter bu mesafeden yakınsa birbirine değmiş sayılır (m); önizleme ve botlar kullanır, oyunda çarpışma algılar.")]
        [Min(0.1f)] [SerializeField] private float touchDistance = 1.1f;

        [Header("Arena")]
        [Tooltip("Kare arenanın yarı genişliği (m); duvarlar bunun dışında.")]
        [Min(3f)] [SerializeField] private float arenaHalfSize = 7f;

        public float MinFuseSeconds => minFuseSeconds;
        public float MaxFuseSeconds => maxFuseSeconds;
        public float NewBombDelay => newBombDelay;
        public float PassCooldown => passCooldown;
        public float LooseTimeout => looseTimeout;
        public float CarrierSpeedMultiplier => carrierSpeedMultiplier;
        public float TouchDistance => touchDistance;
        public float ArenaHalfSize => arenaHalfSize;

        private void OnValidate()
        {
            if (maxFuseSeconds < minFuseSeconds)
            {
                maxFuseSeconds = minFuseSeconds;
            }
        }
    }
}
