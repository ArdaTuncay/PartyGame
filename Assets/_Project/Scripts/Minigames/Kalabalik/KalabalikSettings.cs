using UnityEngine;

namespace Kaos.Minigames.Kalabalik
{
    /// <summary>Kalabalık ayarları (F15, docs/plan/F15_YENI_MINI_OYUNLAR.md). Süre sınırı mini oyun tanımında (Kalabalik.asset) durur.</summary>
    [CreateAssetMenu(fileName = "KalabalikSettings", menuName = "KAOS/Minigames/Kalabalik Settings")]
    public sealed class KalabalikSettings : ScriptableObject
    {
        [Header("Arena")]
        [Tooltip("Kare arenanın yarı genişliği (m).")]
        [Min(3f)] [SerializeField] private float arenaHalfSize = 7f;

        [Tooltip("Kalabalıktaki NPC sayısı.")]
        [Range(0, 30)] [SerializeField] private int crowdSize = 12;

        [Header("Puan")]
        [Tooltip("Gerçek bir oyuncuyu tutanın kazandığı puan.")]
        [Min(0)] [SerializeField] private int realGrabPoints = 2;

        [Tooltip("Kalabalıktan birini (NPC) tutanın kaybettiği puan (puan 0'ın altına inmez) ve sersemler.")]
        [Min(0)] [SerializeField] private int crowdGrabPenalty = 1;

        [Header("NPC davranışı")]
        [Tooltip("NPC ara sıra bu süre kadar (en az, en çok sn) durur.")]
        [SerializeField] private Vector2 pauseSeconds = new Vector2(0.3f, 1.6f);

        [Tooltip("NPC'nin saniyede zıplama olasılığı (oyuncu gibi görünsün).")]
        [Range(0f, 0.5f)] [SerializeField] private float jumpChancePerSecond = 0.08f;

        public float ArenaHalfSize => arenaHalfSize;
        public int CrowdSize => crowdSize;
        public int RealGrabPoints => realGrabPoints;
        public int CrowdGrabPenalty => crowdGrabPenalty;
        public Vector2 PauseSeconds => pauseSeconds;
        public float JumpChancePerSecond => jumpChancePerSecond;
    }
}
