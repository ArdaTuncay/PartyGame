using Kaos.Match;
using NUnit.Framework;

namespace Kaos.Tests.EditMode
{
    /// <summary>Aşama D: demo sürümü kısıtları.</summary>
    public sealed class GameEditionTests
    {
        private static readonly string[] Ids = { "ring", "floor", "bomb", "yanki", "gizli_av", "kalabalik", "smac", "kaos_zemini" };

        [TearDown]
        public void TearDown() => GameEdition.Override = null;

        [Test]
        public void FullVersion_LocksNothing()
        {
            GameEdition.Override = false;
            Assert.That(GameEdition.LockedMinigameMask(Ids), Is.Zero);
            Assert.That(GameEdition.MaxRoundCount, Is.EqualTo(15));
        }

        [Test]
        public void Demo_LocksAllButFourMinigames()
        {
            GameEdition.Override = true;
            int mask = GameEdition.LockedMinigameMask(Ids);
            for (int i = 0; i < Ids.Length; i++)
            {
                bool demo = System.Array.IndexOf(GameEdition.DemoMinigames, Ids[i]) >= 0;
                Assert.That((mask & (1 << i)) == 0, Is.EqualTo(demo), Ids[i]);
            }
        }

        [Test]
        public void Lobby_DemoRestrictions_LockedGamesStayOff_RoundsCapped()
        {
            var lobby = new LobbyState(1, Ids.Length);
            GameEdition.Override = true;
            lobby.ApplyEdition(GameEdition.LockedMinigameMask(Ids), GameEdition.MaxRoundCount);
            Assert.That(lobby.IsMinigameEnabled(3), Is.False, "yanki demoda kapalı");
            Assert.That(lobby.TrySetMinigameEnabled(1, 3, true), Is.False);
            Assert.That(lobby.IsMinigameLocked(3), Is.True);
            lobby.TryEnableAllMinigames(1);
            Assert.That(lobby.IsMinigameEnabled(3), Is.False, "\"Hepsini aç\" kilitliyi açmaz");
            Assert.That(lobby.IsMinigameEnabled(0), Is.True);

            Assert.That(lobby.TrySetRoundCount(1, 10), Is.False);
            lobby.TrySetMode(1, MatchMode.Board);
            Assert.That(lobby.RoundCount, Is.EqualTo(5), "Masa modu demoda da 5 tur");
        }
    }
}
