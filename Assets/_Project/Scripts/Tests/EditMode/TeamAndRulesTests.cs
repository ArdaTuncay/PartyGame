using System;
using System.Linq;
using Kaos.Match;
using NUnit.Framework;
using UnityEngine;

namespace Kaos.Tests.EditMode
{
    /// <summary>B2 takım modu ve B3 özel kurallar.</summary>
    public sealed class TeamAndRulesTests
    {
        private static readonly int[] Four = { 1, 2, 3, 4 };

        private MatchFlowSettings _settings;

        [SetUp]
        public void SetUp() => _settings = ScriptableObject.CreateInstance<MatchFlowSettings>();

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(_settings);

        [Test]
        public void TeamRanking_SumsMemberPoints_TeammatesSharePlace()
        {
            var board = new MatchScoreboard(Four);
            var teams = new TeamRanking(board);
            // 1. oyuncu 1 (+5), 3. oyuncu 2 (+1) → Kırmızı 6; 2. oyuncu 3 (+3), 4. oyuncu 4 (+0) → Mavi 3.
            board.AddRound(new[] { new PlayerPlacement(1, 1), new PlayerPlacement(3, 2), new PlayerPlacement(2, 3), new PlayerPlacement(4, 4) });
            Assert.That(teams.TeamPoints(0), Is.EqualTo(PointsTable.PointsFor(1) + PointsTable.PointsFor(3)));
            Assert.That(teams.TeamPoints(1), Is.EqualTo(PointsTable.PointsFor(2) + PointsTable.PointsFor(4)));
            var groups = teams.GroupsBestFirst().Select(g => g.ToList()).ToList();
            Assert.That(groups[0], Is.EquivalentTo(new[] { 1, 2 }));
            Assert.That(teams.ScoreOf(2), Is.EqualTo(teams.TeamPoints(0)));
            Assert.That(teams.TiedLeaderPlayers(), Is.Empty);
        }

        [Test]
        public void TeamRanking_RequiresFourPlayers()
        {
            Assert.Throws<ArgumentException>(() => new TeamRanking(new MatchScoreboard(new[] { 1, 2, 3 })));
        }

        [Test]
        public void MatchFlow_Teams_FinalPutsBothTeammatesFirst()
        {
            var flow = new MatchFlow(_settings, 3, 1);
            flow.StartMatch(Four, 5, MatchMode.Classic, null, teams: true);
            Assert.That(flow.Teams, Is.True);
            for (int i = 0; i < 5; i++)
            {
                flow.Update(100f);
                flow.ReportRoundResult(new[] { new PlayerPlacement(1, 1), new PlayerPlacement(2, 2), new PlayerPlacement(3, 3), new PlayerPlacement(4, 4) });
                flow.Update(100f);
                flow.Update(100f);
            }

            Assert.That(flow.State, Is.EqualTo(MatchState.Final));
            var first = flow.FinalStandings().Where(s => s.Place == 1).Select(s => s.PlayerId).ToList();
            Assert.That(first, Is.EquivalentTo(new[] { 1, 2 }));
        }

        [Test]
        public void MatchFlow_TeamsTied_DuelWinnersTeamWins()
        {
            var flow = new MatchFlow(_settings, 3, 1);
            flow.StartMatch(Four, 5, MatchMode.Classic, null, teams: true);
            for (int i = 0; i < 5; i++)
            {
                flow.Update(100f);
                // Kırmızı 1. ve 4.; Mavi 2. ve 3. → 5+0 = 3+1? Puan tablosuna göre eşitlik garantisi için simetrik sonuç: herkes aynı sırada.
                flow.ReportRoundResult(Four.Select(id => new PlayerPlacement(id, 1)));
                flow.Update(100f);
                flow.Update(100f);
            }

            // Uzun Update adımı duyuru, tanıtım ve 3-2-1'i de geçer: düello turu oynanıyor olmalı.
            Assert.That(flow.IsTiebreakerRound, Is.True);
            Assert.That(flow.State, Is.EqualTo(MatchState.Playing));
            Assert.That(flow.Participants, Is.EquivalentTo(Four), "Takımlar berabere: dört oyuncu da düelloya girer");
            flow.ReportRoundResult(new[] { new PlayerPlacement(4, 1), new PlayerPlacement(1, 2), new PlayerPlacement(2, 3), new PlayerPlacement(3, 4) });
            flow.Update(100f);
            Assert.That(flow.State, Is.EqualTo(MatchState.Final));
            var first = flow.FinalStandings().Where(s => s.Place == 1).Select(s => s.PlayerId).ToList();
            Assert.That(first, Is.EquivalentTo(new[] { 3, 4 }), "Düelloyu kazanan Mavi takım birlikte birinci");
        }

        [Test]
        public void MatchFlow_TeamsIgnoredWithThreePlayersOrBoardMode()
        {
            var flow = new MatchFlow(_settings, 3, 1);
            flow.StartMatch(new[] { 1, 2, 3 }, 5, MatchMode.Classic, null, teams: true);
            Assert.That(flow.Teams, Is.False);
        }

        [Test]
        public void Lobby_TeamsNeedFourPlayersToStart()
        {
            var lobby = new LobbyState(1);
            lobby.AddPlayer(2);
            lobby.SetReady(1, true);
            lobby.SetReady(2, true);
            Assert.That(lobby.CanStart, Is.True);
            Assert.That(lobby.TrySetTeams(2, true), Is.False, "Yalnızca oda sahibi");
            lobby.TrySetTeams(1, true);
            Assert.That(lobby.CanStart, Is.False);
            lobby.TryFillWithBots(1);
            Assert.That(lobby.CanStart, Is.True);
        }

        [Test]
        public void Lobby_RulesCycleAndOnlyHost()
        {
            var lobby = new LobbyState(1);
            lobby.AddPlayer(2);
            Assert.That(lobby.RuleOf(RuleKind.Gravity), Is.EqualTo(RuleLevel.Normal));
            Assert.That(lobby.TrySetRule(2, RuleKind.Gravity, RuleLevel.Low), Is.False);
            Assert.That(lobby.TrySetRule(1, RuleKind.Gravity, RuleLevel.Low), Is.True);
            Assert.That(lobby.RuleOf(RuleKind.Gravity), Is.EqualTo(RuleLevel.Low));
            Assert.That(CustomRules.Next(RuleLevel.Normal), Is.EqualTo(RuleLevel.High));
            Assert.That(CustomRules.Next(RuleLevel.High), Is.EqualTo(RuleLevel.Low));
            Assert.That(CustomRules.Next(RuleLevel.Low), Is.EqualTo(RuleLevel.Normal));
        }

        [Test]
        public void CustomRules_NormalIsOne_LowAndHighDiffer()
        {
            Assert.That(CustomRules.GravityScale(RuleLevel.Normal), Is.EqualTo(1f));
            Assert.That(CustomRules.SpeedScale(RuleLevel.Normal), Is.EqualTo(1f));
            Assert.That(CustomRules.TimeScale(RuleLevel.Normal), Is.EqualTo(1f));
            Assert.That(CustomRules.GravityScale(RuleLevel.Low), Is.LessThan(1f));
            Assert.That(CustomRules.SpeedScale(RuleLevel.High), Is.GreaterThan(1f));
            Assert.That(CustomRules.TimeScale(RuleLevel.Low), Is.LessThan(1f));
        }
    }
}
