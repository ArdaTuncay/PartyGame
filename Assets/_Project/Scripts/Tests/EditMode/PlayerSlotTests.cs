using Fusion;
using Kaos.Network;
using NUnit.Framework;

namespace Kaos.Tests.EditMode
{
    /// <summary>
    /// Fusion oyuncu numarasının renk ve doğma noktası sırasına doğru çevrildiğini sınar (1. oyuncu = 0. eleman).
    /// </summary>
    public sealed class PlayerSlotTests
    {
        [TestCase(1, 0)]
        [TestCase(2, 1)]
        [TestCase(3, 2)]
        [TestCase(4, 3)]
        [TestCase(5, 0)] // listeden fazla oyuncu olursa başa sarar
        public void PlayerNumber_MapsToZeroBasedSlot(int playerId, int expected)
        {
            Assert.AreEqual(expected, PlayerSlot.Of(PlayerRef.FromIndex(playerId), 4));
        }

        [Test]
        public void NoPlayer_UsesFirstSlot()
        {
            Assert.AreEqual(0, PlayerSlot.Of(PlayerRef.None, 4));
        }

        [Test]
        public void EmptyList_ReturnsZero()
        {
            Assert.AreEqual(0, PlayerSlot.Of(PlayerRef.FromIndex(3), 0));
        }
    }
}
