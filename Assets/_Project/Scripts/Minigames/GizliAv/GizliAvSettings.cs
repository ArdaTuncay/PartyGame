using UnityEngine;

namespace Kaos.Minigames.GizliAv
{
    /// <summary>Gizli Av ayarları (F15, docs/plan/F15_YENI_MINI_OYUNLAR.md). Süre sınırı mini oyun tanımında (GizliAv.asset) durur.</summary>
    [CreateAssetMenu(fileName = "GizliAvSettings", menuName = "KAOS/Minigames/Gizli Av Settings")]
    public sealed class GizliAvSettings : ScriptableObject
    {
        [Tooltip("Sabit yuvarlak platformun yarıçapı (m).")]
        [Min(3f)] [SerializeField] private float platformRadius = 8f;

        [Tooltip("Karakter bu yüksekliğin altına inince elenir (m).")]
        [SerializeField] private float eliminationHeight = -5f;

        [Tooltip("Hedefin düşünce avcının kazandığı puan.")]
        [Min(1)] [SerializeField] private int huntPoints = 3;

        [Tooltip("Tur sonunda ayakta kalan her oyuncunun kazandığı bonus puan.")]
        [Min(0)] [SerializeField] private int survivalBonus = 2;

        public float PlatformRadius => platformRadius;
        public float EliminationHeight => eliminationHeight;
        public int HuntPoints => huntPoints;
        public int SurvivalBonus => survivalBonus;
    }
}
