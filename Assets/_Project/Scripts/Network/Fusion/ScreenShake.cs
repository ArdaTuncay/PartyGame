using Kaos.Player;
using Kaos.Settings;
using UnityEngine;

namespace Kaos.Network
{
    /// <summary>
    /// Ekran sarsıntısı (F11.3). Oyun olayları <see cref="Add"/> ile sarsıntı ister; kamera eklentisi (<see cref="ScreenShakeExtension"/>)
    /// her karede uygular. "Hareketi azalt" ayarı açıksa hiç sarsmaz (ışığa/harekete duyarlılık, F17.4). Yalnızca bu bilgisayarın görüntüsü.
    /// </summary>
    public static class ScreenShake
    {
        // Olay şiddetleri (0-1): yerel oyuncunun başına gelenler belirgin, uzaktakiler hafif.
        public const float LocalThrown = 0.45f;
        public const float LocalLanded = 0.35f;
        public const float LocalGrabbed = 0.25f;
        public const float LocalThrow = 0.18f;
        public const float LocalEliminated = 0.6f;
        public const float Nearby = 0.12f;

        public static readonly ShakeModel Model = new ShakeModel();

        public static void Add(float amount)
        {
            if (GameSettings.Current.reduceMotion)
            {
                return;
            }

            Model.Add(amount);
        }
    }
}
