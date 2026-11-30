using System.Linq;
using System;
using Kaos.Match;
using Kaos.Bots;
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

        [Test]
        public void FillWithBots_FillsEmptySeats_BotsAlwaysReady()
        {
            var lobby = new LobbyState(Host);
            lobby.AddPlayer(2);

            Assert.That(lobby.TryFillWithBots(Host), Is.True);
            Assert.That(lobby.IsFull, Is.True);
            Assert.That(lobby.BotCount, Is.EqualTo(2));
            Assert.That(lobby.Players.Where(lobby.IsBot).All(lobby.IsReady), Is.True);
            Assert.That(lobby.CanStart, Is.False, "insanlar hâlâ hazır değil");

            lobby.SetReady(Host, true);
            lobby.SetReady(2, true);
            Assert.That(lobby.CanStart, Is.True);
        }

        [Test]
        public void HostAloneWithBot_CanStart()
        {
            var lobby = new LobbyState(Host);
            Assert.That(lobby.TryAddBot(Host), Is.True);
            lobby.SetReady(Host, true);

            Assert.That(lobby.CanStart, Is.True, "tek kişi + bot oynayabilir");
        }

        [Test]
        public void OnlyHost_ManagesBots_AndLevel()
        {
            var lobby = new LobbyState(Host);
            lobby.AddPlayer(2);

            Assert.That(lobby.TryAddBot(2), Is.False);
            Assert.That(lobby.TryFillWithBots(2), Is.False);
            Assert.That(lobby.TryRemoveBots(2), Is.False);
            Assert.That(lobby.TrySetBotLevel(2, BotLevel.Hard), Is.False);
            Assert.That(lobby.BotCount, Is.Zero);
            Assert.That(lobby.BotLevel, Is.EqualTo(BotLevel.Medium), "varsayılan Orta");

            Assert.That(lobby.TrySetBotLevel(Host, BotLevel.Hard), Is.True);
            Assert.That(lobby.BotLevel, Is.EqualTo(BotLevel.Hard));
            Assert.That(lobby.TrySetBotLevel(Host, (BotLevel)99), Is.False);
        }

        [Test]
        public void HumanJoinsFullBotLobby_LastBotGivesSeat()
        {
            var lobby = new LobbyState(Host);
            lobby.TryFillWithBots(Host);
            int lastBot = lobby.Players.Last();

            Assert.That(lobby.HasRoomForHuman, Is.True);
            lobby.AddPlayer(2);

            Assert.That(lobby.Players.Count, Is.EqualTo(4));
            Assert.That(lobby.Players, Has.Member(2));
            Assert.That(lobby.Players, Has.No.Member(lastBot));
            Assert.That(lobby.BotCount, Is.EqualTo(2));
        }

        [Test]
        public void FullOfHumans_NoRoom_AddBotFails()
        {
            var lobby = new LobbyState(Host);
            lobby.AddPlayer(2);
            lobby.AddPlayer(3);
            lobby.AddPlayer(4);

            Assert.That(lobby.HasRoomForHuman, Is.False);
            Assert.That(lobby.TryAddBot(Host), Is.False);
            Assert.Throws<System.InvalidOperationException>(() => lobby.AddPlayer(5));
        }

        [Test]
        public void BotReady_CannotBeChanged_AndSurvivesResetReady()
        {
            var lobby = new LobbyState(Host);
            lobby.TryAddBot(Host);
            int bot = lobby.Players.Last();

            Assert.That(lobby.SetReady(bot, false), Is.False);
            lobby.SetReady(Host, true);
            lobby.ResetReady();

            Assert.That(lobby.IsReady(Host), Is.False);
            Assert.That(lobby.IsReady(bot), Is.True);
        }

        [Test]
        public void RemoveBots_LeavesHumans_IdsReused()
        {
            var lobby = new LobbyState(Host);
            lobby.AddPlayer(2);
            lobby.TryFillWithBots(Host);

            Assert.That(lobby.TryRemoveBots(Host), Is.True);
            Assert.That(lobby.Players, Is.EqualTo(new[] { Host, 2 }));

            lobby.TryAddBot(Host);
            Assert.That(lobby.Players.Last(), Is.EqualTo(LobbyState.FirstBotId));
        }

        [Test]
        public void HumanIdInBotRange_Rejected()
        {
            var lobby = new LobbyState(Host);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => lobby.AddPlayer(LobbyState.FirstBotId));
        }

        // ---- F15.1: mini oyun listesi ----

        [Test]
        public void Minigames_AllEnabledByDefault()
        {
            var lobby = new LobbyState(Host, minigameCount: 4);
            Assert.That(lobby.MinigameCount, Is.EqualTo(4));
            Assert.That(lobby.EnabledMinigameCount, Is.EqualTo(4));
            Assert.That(Enumerable.Range(0, 4).All(lobby.IsMinigameEnabled), Is.True);
            Assert.That(lobby.IsMinigameEnabled(4), Is.False);
            Assert.That(lobby.IsMinigameEnabled(-1), Is.False);
        }

        [Test]
        public void Minigames_HostTogglesOff_AndBackOn()
        {
            var lobby = new LobbyState(Host, minigameCount: 3);
            int changes = 0;
            lobby.Changed += () => changes++;

            Assert.That(lobby.TrySetMinigameEnabled(Host, 1, false), Is.True);
            Assert.That(lobby.IsMinigameEnabled(1), Is.False);
            Assert.That(lobby.EnabledMinigameCount, Is.EqualTo(2));
            Assert.That(lobby.DisabledMinigameMask, Is.EqualTo(1 << 1));

            Assert.That(lobby.TrySetMinigameEnabled(Host, 1, true), Is.True);
            Assert.That(lobby.IsMinigameEnabled(1), Is.True);
            Assert.That(changes, Is.EqualTo(2));
        }

        [Test]
        public void Minigames_OnlyHostCanToggle()
        {
            var lobby = new LobbyState(Host, minigameCount: 3);
            lobby.AddPlayer(2);
            Assert.That(lobby.TrySetMinigameEnabled(2, 0, false), Is.False);
            Assert.That(lobby.IsMinigameEnabled(0), Is.True);
        }

        [Test]
        public void Minigames_LastEnabledCannotBeDisabled()
        {
            var lobby = new LobbyState(Host, minigameCount: 2);
            Assert.That(lobby.TrySetMinigameEnabled(Host, 0, false), Is.True);
            Assert.That(lobby.TrySetMinigameEnabled(Host, 1, false), Is.False);
            Assert.That(lobby.IsMinigameEnabled(1), Is.True);
        }

        [Test]
        public void Minigames_EnableAll_ResetsMask()
        {
            var lobby = new LobbyState(Host, minigameCount: 3);
            lobby.TrySetMinigameEnabled(Host, 0, false);
            lobby.TrySetMinigameEnabled(Host, 2, false);
            Assert.That(lobby.TryEnableAllMinigames(Host), Is.True);
            Assert.That(lobby.EnabledMinigameCount, Is.EqualTo(3));
        }

        [Test]
        public void Minigames_InvalidIndexOrNoList_Rejected()
        {
            Assert.That(new LobbyState(Host).TrySetMinigameEnabled(Host, 0, false), Is.False);
            Assert.That(new LobbyState(Host, 2).TrySetMinigameEnabled(Host, 5, false), Is.False);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new LobbyState(Host, LobbyState.MaxMinigames + 1));
        }
    }
}
