using Fusion;
using Kaos.Network;
using Kaos.UI;
using NUnit.Framework;

namespace Kaos.Tests.EditMode
{
    /// <summary>
    /// Bağlantı hatalarının oyuncuya doğru çeviri anahtarıyla gösterildiğini sınar.
    /// </summary>
    public sealed class ConnectionMessagesTests
    {
        [TestCase(ShutdownReason.GameNotFound, DevLobbyTexts.ErrorRoomNotFound)]
        [TestCase(ShutdownReason.GameClosed, DevLobbyTexts.ErrorMatchInProgress)]
        [TestCase(ShutdownReason.GameIsFull, DevLobbyTexts.ErrorRoomFull)]
        [TestCase(ShutdownReason.ConnectionRefused, DevLobbyTexts.ErrorMatchInProgress)] // F19.2: maç sürerken yabancı reddedilir
        [TestCase(ShutdownReason.InvalidAuthentication, DevLobbyTexts.ErrorNoConnection)]
        public void StartFailure_MapsToExpectedKey(ShutdownReason reason, string expected)
        {
            Assert.AreEqual(expected, ConnectionMessages.ForStartFailure(reason));
        }

        [Test]
        public void Disconnect_ByOwnChoice_HasNoMessage()
        {
            Assert.IsNull(ConnectionMessages.ForDisconnect(ShutdownReason.Ok));
        }

        [TestCase(ShutdownReason.DisconnectedByPluginLogic)]
        [TestCase(ShutdownReason.GameClosed)]
        [TestCase(ShutdownReason.ConnectionTimeout)]
        public void Disconnect_WhenHostGone_SaysHostLeft(ShutdownReason reason)
        {
            Assert.AreEqual(DevLobbyTexts.StatusHostLeft, ConnectionMessages.ForDisconnect(reason));
        }

        [TestCase(ShutdownReason.ConnectionRefused)]
        [TestCase(ShutdownReason.OperationTimeout)]
        public void Disconnect_OtherReasons_SaysConnectionLost(ShutdownReason reason)
        {
            Assert.AreEqual(DevLobbyTexts.StatusConnectionLost, ConnectionMessages.ForDisconnect(reason));
        }

        [Test]
        public void AllKeys_ExistInDevLobbyTextList()
        {
            foreach (ShutdownReason reason in System.Enum.GetValues(typeof(ShutdownReason)))
            {
                string start = ConnectionMessages.ForStartFailure(reason);
                CollectionAssert.Contains(DevLobbyTexts.All, start, $"{reason} için başlatma anahtarı listede yok");

                string disconnect = ConnectionMessages.ForDisconnect(reason);
                if (disconnect != null)
                {
                    CollectionAssert.Contains(DevLobbyTexts.All, disconnect, $"{reason} için kopma anahtarı listede yok");
                }
            }
        }
    }
}
