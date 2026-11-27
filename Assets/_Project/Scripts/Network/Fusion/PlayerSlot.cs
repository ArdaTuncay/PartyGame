using Fusion;

namespace Kaos.Network
{
    /// <summary>
    /// Fusion oyuncu numarasını (Player:1, Player:2...) 0'dan başlayan sıraya çevirir:
    /// renk ve doğma noktası listeleri bu sırayla seçilir (1. oyuncu = 0. eleman).
    /// </summary>
    public static class PlayerSlot
    {
        public static int Of(PlayerRef player, int count)
        {
            if (count <= 0 || !player.IsRealPlayer)
            {
                return 0;
            }

            int slot = player.PlayerId - 1;
            if (slot < 0)
            {
                slot = 0;
            }

            return slot % count;
        }
    }
}
