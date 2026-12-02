using Fusion;
using Kaos.UI;

namespace Kaos.Network
{
    /// <summary>
    /// Fusion'ın kapanma/başarısızlık nedenlerini oyuncuya gösterilecek çeviri anahtarlarına çevirir.
    /// Oyuncu metni burada yazılmaz; yalnızca DevLobbyTexts anahtarı seçilir.
    /// </summary>
    public static class ConnectionMessages
    {
        /// <summary>Oda kurma/katılma denemesi başarısız olduğunda gösterilecek anahtar.</summary>
        public static string ForStartFailure(ShutdownReason reason)
        {
            switch (reason)
            {
                case ShutdownReason.GameNotFound:
                    return DevLobbyTexts.ErrorRoomNotFound; // Farklı oyun sürümü de buraya düşer (Photon ayrı tutar).
                case ShutdownReason.GameClosed:
                case ShutdownReason.ConnectionRefused:
                    return DevLobbyTexts.ErrorMatchInProgress; // Host maç sürerken odayı kapatır ya da yabancıyı reddeder (F19.2).
                case ShutdownReason.GameIsFull:
                    return DevLobbyTexts.ErrorRoomFull;
                default:
                    return DevLobbyTexts.ErrorNoConnection;
            }
        }

        /// <summary>
        /// Oyun sürerken bağlantı kapandığında gösterilecek anahtar.
        /// Kendi isteğimizle ayrıldıysak (Ok) null döner: menü sadece başa döner.
        /// </summary>
        public static string ForDisconnect(ShutdownReason reason)
        {
            switch (reason)
            {
                case ShutdownReason.Ok:
                    return null;
                case ShutdownReason.DisconnectedByPluginLogic:
                case ShutdownReason.GameClosed:
                case ShutdownReason.ConnectionTimeout:
                case ShutdownReason.PhotonCloudTimeout:
                    return DevLobbyTexts.StatusHostLeft;
                default:
                    return DevLobbyTexts.StatusConnectionLost; // Oyun sürerken bağlantı koptu.
            }
        }
    }
}
