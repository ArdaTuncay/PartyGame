using System.Collections.Generic;

namespace Kaos
{
    /// <summary>
    /// Oyunun sürümü: tam sürüm ya da ücretsiz demo (Aşama D, karar 2026-12-02: kodla yapılabilen satış hazırlıkları).
    /// Demo derlemesi "KAOS_DEMO" derleme simgesiyle alınır (Editör menüsü: KAOS > Derleme > Windows Demo).
    /// Demoda 4 mini oyun açık, maç en fazla 5 tur; maç sonunda tam sürüm ve istek listesi çağrısı gösterilir.
    /// </summary>
    public static class GameEdition
    {
#if KAOS_DEMO
        private const bool DemoBuild = true;
#else
        private const bool DemoBuild = false;
#endif

        /// <summary>Testler ve editörde deneme için zorla demo/tam (null = derleme simgesi).</summary>
        public static bool? Override { get; set; }

        public static bool IsDemo => Override ?? DemoBuild;

        /// <summary>Demoda oynanabilen mini oyunlar (en anlaşılır ve en komik dört oyun).</summary>
        public static readonly string[] DemoMinigames = { "ring", "floor", "bomb", "smac" };

        public const int DemoMaxRounds = 5;

        /// <summary>
        /// Steam mağaza sayfası (istek listesi) adresi. Sayfa açılınca buraya yazılır; boşken "İstek listene ekle" düğmesi görünmez.
        /// </summary>
        public const string StoreUrl = "";

        /// <summary>Demoda kilitli mini oyunların bit maskesi (lobi listesi sırasıyla); tam sürümde 0.</summary>
        public static int LockedMinigameMask(IReadOnlyList<string> minigameIds)
        {
            if (!IsDemo || minigameIds == null)
            {
                return 0;
            }

            int mask = 0;
            for (int i = 0; i < minigameIds.Count && i < 32; i++)
            {
                if (System.Array.IndexOf(DemoMinigames, minigameIds[i]) < 0)
                {
                    mask |= 1 << i;
                }
            }

            return mask;
        }

        /// <summary>Demoda izin verilen en uzun maç; tam sürümde sınır yok (15).</summary>
        public static int MaxRoundCount => IsDemo ? DemoMaxRounds : 15;
    }
}
