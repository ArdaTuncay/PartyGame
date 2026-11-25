using System;
using Kaos.Match;
using NUnit.Framework;

namespace Kaos.Tests.EditMode
{
    /// <summary>Lobi kurallarını denetler (F04 Adım 7).</summary>
    public sealed class LobbyStateTests
    {
        private const int Host = 1;

        [Test]
        public void New_HasOnlyHost_FiveRounds_CannotStart()
        {
            var lobby = new LobbyState(Host);

            Assert.That(lobby.Players, Is.EqualTo(new[] { Host }));
            Assert.That(lobby.RoundCount, Is.EqualTo(5));
            Assert.That(lobby.CanStart, Is.False);
        }

        [Test]
        public void AllReady_WithTwoOrMore_CanStart()
        {
            var lobby = new LobbyState(Host);
            lobby.AddPlayer(2);
            lobby.SetReady(Host, true);
            Assert.That(lobby.CanStart, Is.False, "2 henüz hazır değil");

            lobby.SetReady(2, true);
            Assert.That(lobby.CanStart, Is.True);
        }

        [Test]
        public void AloneAndReady_CannotStart()
        {
            var lobby = new LobbyState(Host);
            lobby.SetReady(Host, true);

            Assert.That(lobby.CanStart, Is.False, "en az 2 oyuncu gerekir");
        }

        [Test]
        public void NewPlayerJoins_IsNotReady_BlocksStart()
        {
            var lobby = new LobbyState(Host);
            lobby.AddPlayer(2);
            lobby.SetReady(Host, true);
            lobby.SetReady(2, true);

            lobby.AddPlayer(3);

            Assert.That(lobby.IsReady(3), Is.False);
            Assert.That(lobby.CanStart, Is.False);
        }

        [Test]
        public void OnlyHost_CanChangeRounds_AndOnlyToAllowedValues()
        {
            var lobby = new LobbyState(Host);
            lobby.AddPlayer(2);

            Assert.That(lobby.TrySetRoundCount(2, 10), Is.False, "oda sahibi değil");
            Assert.That(lobby.TrySetRoundCount(Host, 7), Is.False, "5/10/15 değil");
            Assert.That(lobby.RoundCount, Is.EqualTo(5));

            Assert.That(lobby.TrySetRoundCount(Host, 15), Is.True);
            Assert.That(lobby.RoundCount, Is.EqualTo(15));
        }

        [Test]
        public void MaxFourPlayers_NoDuplicates()
        {
            var lobby = new LobbyState(Host);
            lobby.AddPlayer(2);
            lobby.AddPlayer(3);
            lobby.AddPlayer(4);

            Assert.That(lobby.IsFull, Is.True);
            Assert.Throws<InvalidOperationException>(() => lobby.AddPlayer(5));

            var other = new LobbyState(Host);
            Assert.Throws<ArgumentException>(() => other.AddPlayer(Host));
        }

        [Test]
        public void RemovePlayer_DropsReady_HostCannotBeRemoved()
        {
            var lobby = new LobbyState(Host);
            lobby.AddPlayer(2);
            lobby.AddPlayer(3);
            lobby.SetReady(Host, true);
            lobby.SetReady(2, true);

            lobby.RemovePlayer(3);
            Assert.That(lobby.CanStart, Is.True, "ayrılan hazır olmayan engel değil");

            Assert.Throws<InvalidOperationException>(() => lobby.RemovePlayer(Host));
        }

        [Test]
        public void SetReady_UnknownPlayer_ReturnsFalse()
        {
            Assert.That(new LobbyState(Host).SetReady(9, true), Is.False);
        }

        [Test]
        public void ResetReady_ClearsEveryone()
        {
            var lobby = new LobbyState(Host);
            lobby.AddPlayer(2);
            lobby.SetReady(Host, true);
            lobby.SetReady(2, true);

            lobby.ResetReady();

            Assert.That(lobby.IsReady(Host), Is.False);
            Assert.That(lobby.CanStart, Is.False);
        }

        [Test]
        public void Changed_FiresOnlyOnRealChanges()
        {
            var lobby = new LobbyState(Host);
            int count = 0;
            lobby.Changed += () => count++;

            lobby.AddPlayer(2);            // 1
            lobby.SetReady(2, true);       // 2
            lobby.SetReady(2, true);       // değişmedi
            lobby.TrySetRoundCount(Host, 5); // değişmedi
            lobby.TrySetRoundCount(Host, 10); // 3

            Assert.That(count, Is.EqualTo(3));
        }
    }
}
