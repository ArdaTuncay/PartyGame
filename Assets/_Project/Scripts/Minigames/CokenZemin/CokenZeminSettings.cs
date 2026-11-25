using UnityEngine;

namespace Kaos.Minigames.CokenZemin
{
    /// <summary>
    /// Çöken Zemin ayarları (F06, vizyon 7.2). Zemin, üst üste katlardan oluşan kare karo ızgarasıdır; basılan karo
    /// titrer ve bir süre sonra çöker. Üst kattan düşen alt kata iner, en alttan düşen elenir.
    /// Süre sınırı bu dosyada değil, mini oyun tanımında (CokenZemin.asset) durur.
    /// </summary>
    [CreateAssetMenu(fileName = "CokenZeminSettings", menuName = "KAOS/Minigames/Coken Zemin Settings")]
    public sealed class CokenZeminSettings : ScriptableObject
    {
        [Header("Izgara")]
        [Tooltip("Bir kenardaki karo sayısı (12 → 12×12).")]
        [Range(4, 20)] [SerializeField] private int tilesPerSide = 12;

        [Tooltip("Bir karonun kenar uzunluğu (m).")]
        [Min(0.5f)] [SerializeField] private float tileSize = 1.5f;

        [Tooltip("Kat sayısı (1 ya da daha fazla).")]
        [Range(1, 3)] [SerializeField] private int floorCount = 2;

        [Tooltip("İki katın üst yüzleri arasındaki yükseklik farkı (m).")]
        [Min(2f)] [SerializeField] private float floorSpacing = 6f;

        [Header("Çökme")]
        [Tooltip("Basılan karo bu kadar süre titrer, sonra çöker (sn).")]
        [Min(0.05f)] [SerializeField] private float collapseDelay = 1f;

        [Header("Elenme")]
        [Tooltip("En alt katın bu kadar altına inen elenir (m).")]
        [Min(0.5f)] [SerializeField] private float eliminationDepth = 5f;

        public int TilesPerSide => tilesPerSide;
        public float TileSize => tileSize;
        public int FloorCount => floorCount;
        public float FloorSpacing => floorSpacing;
        public float CollapseDelay => collapseDelay;

        /// <summary>Elenme yüksekliği: en alt katın (y = 0) eliminationDepth altı.</summary>
        public float EliminationHeight => -eliminationDepth;

        /// <summary>Bir katın üst yüzünün yüksekliği. Kat 0 en alttadır (y = 0).</summary>
        public float FloorHeight(int floor) => floor * floorSpacing;

        /// <summary>Izgaranın kenar uzunluğu (m). Izgara merkezi (0, 0)'dadır.</summary>
        public float GridWidth => tilesPerSide * tileSize;
    }
}
