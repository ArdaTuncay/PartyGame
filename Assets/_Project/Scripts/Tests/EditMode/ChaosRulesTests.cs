using System.Collections.Generic;
using System.Linq;
using Kaos.Match;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kaos.Tests.EditMode
{
    /// <summary>Kaos Kuralları'nı denetler (F15): kural seçimi, çarpanlar, maç akışına bağlanması, lobi ayarı.</summary>
    public sealed class ChaosRulesTests
    {
        private static readonly int[] FourPlayers = { 1, 2, 3, 4 };

        private MatchFlowSettings _settings;

        [SetUp]
        public void Create() => _settings = ScriptableObject.CreateInstance<MatchFlowSettings>();

        [TearDown]
        public void Destroy() => Object.DestroyImmediate(_settings);

        private static IReadOnlyList<PlayerPlacement> InOrder(params int[] players) =>
            RankingCalculator.FromGroups(players.Select(p => new[] { p }));

        private static void SkipToPlaying(MatchFlow flow)
        {
            for (int guard = 0; guard < 20 && flow.State != MatchState.Playing; guard++)
            {
                flow.Update(1f);
            }

            Assert.That(flow.State, Is.EqualTo(MatchState.Playing));
        }

        [Test]
        public void Multipliers_ByModifier()
        {
            Assert.That(RoundModifiers.SpeedMultiplier(RoundModifier.Fast), Is.GreaterThan(1f));
            Assert.That(RoundModifiers.SpeedMultiplier(RoundModifier.Slow), Is.LessThan(1f));
            Assert.That(RoundModifiers.SpeedMultiplier(RoundModifier.None), Is.EqualTo(1f));
            Assert.That(RoundModifiers.SpeedMultiplier(RoundModifier.DoublePoints), Is.EqualTo(1f));
            Assert.That(RoundModifiers.PointsMultiplier(RoundModifier.DoublePoints), Is.EqualTo(2));
            Assert.That(RoundModifiers.PointsMultiplier(RoundModifier.Fast), Is.EqualTo(1));
        }

        [Test]
        public void Roll_ChanceZero_NeverPicks_ChanceOne_PicksWhenPreviousWasNone()
        {
            var random = new System.Random(3);
            for (int i = 0; i < 200; i++)
            {
                Assert.That(RoundModifiers.Roll(random, 0f, RoundModifier.None), Is.EqualTo(RoundModifier.None));
                Assert.That(RoundModifiers.Roll(random, 1f, RoundModifier.None), Is.Not.EqualTo(RoundModifier.None));
            }
        }

        [Test]
        public void Roll_NeverTwoInARow()
        {
            var random = new System.Random(9);
            for (int i = 0; i < 200; i++)
            {
                Assert.That(RoundModifiers.Roll(random, 1f, RoundModifier.Fast), Is.EqualTo(RoundModifier.None));
            }
        }

        [Test]
        public void Roll_AllThreeModifiersAppear()
        {
            var random = new System.Random(5);
            var seen = new HashSet<RoundModifier>();
            for (int i = 0; i < 300; i++)
            {
                seen.Add(RoundModifiers.Roll(random, 1f, RoundModifier.None));
            }

            Assert.That(seen, Is.EquivalentTo(RoundModifiers.Active));
        }

        [Test]
        public void Placement_PointsMultiplier()
        {
            Assert.That(new PlayerPlacement(1, 1).Points, Is.EqualTo(PointsTable.PointsFor(1)));
            Assert.That(new PlayerPlacement(1, 1, 2).Points, Is.EqualTo(PointsTable.PointsFor(1) * 2));
        }

        [Test]
        public void Flow_ChaosDisabled_NoModifierEver()
        {
            var flow = new MatchFlow(_settings, 3, seed: 4) { ChaosRulesEnabled = false };
            flow.StartMatch(FourPlayers, 15);
            for (int round = 0; round < 15; round++)
            {
                Assert.That(flow.CurrentModifier, Is.EqualTo(RoundModifier.None));
                SkipToPlaying(flow);
                flow.ReportRoundResult(InOrder(1, 2, 3, 4));
                flow.Update(8f);
            }
        }

        [Test]
        public void Flow_ChaosEnabled_SometimesRolls_NeverBackToBack()
        {
            var flow = new MatchFlow(_settings, 3, seed: 11) { ChaosRulesEnabled = true };
            flow.StartMatch(FourPlayers, 15);
            var modifiers = new List<RoundModifier>();
            for (int round = 0; round < 15; round++)
            {
                modifiers.Add(flow.CurrentModifier);
                SkipToPlaying(flow);
                flow.ReportRoundResult(InOrder(1, 2, 3, 4));
                flow.Update(8f);
            }

            Assert.That(modifiers.Any(m => m != RoundModifier.None), Is.True, "15 turda en az bir kural çıkmalı (olasılık 0,35)");
            for (int i = 1; i < modifiers.Count; i++)
            {
                Assert.That(modifiers[i] != RoundModifier.None && modifiers[i - 1] != RoundModifier.None, Is.False, $"tur {i}");
            }
        }

        [Test]
        public void Flow_DoublePoints_DoublesRoundAndTotal()
        {
            // Çifte puan gelene kadar tohum dene; sonra aynı sonucu gerçek puanla karşılaştır.
            for (int seed = 0; seed < 200; seed++)
            {
                var flow = new MatchFlow(_settings, 3, seed) { ChaosRulesEnabled = true };
                flow.StartMatch(FourPlayers, 5);
                if (flow.CurrentModifier != RoundModifier.DoublePoints)
                {
                    continue;
                }

                SkipToPlaying(flow);
                flow.ReportRoundResult(InOrder(1, 2, 3, 4));
                Assert.That(flow.LastRoundResult.First(p => p.PlayerId == 1).Points, Is.EqualTo(PointsTable.PointsFor(1) * 2));
                Assert.That(flow.Scoreboard.PointsOf(1), Is.EqualTo(PointsTable.PointsFor(1) * 2));
                Assert.That(flow.Scoreboard.PointsOf(4), Is.EqualTo(PointsTable.PointsFor(4) * 2));
                return;
            }

            Assert.Fail("200 tohumda ilk turda çifte puan çıkmadı");
        }

        [Test]
        public void Flow_TiebreakerRound_HasNoModifier()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                var flow = new MatchFlow(_settings, 3, seed) { ChaosRulesEnabled = true };
                flow.StartMatch(FourPlayers, 5);
                for (int round = 0; round < 5; round++)
                {
                    SkipToPlaying(flow);
                    flow.ReportRoundResult(RankingCalculator.FromGroups(new[] { new[] { 1, 2 }, new[] { 3 }, new[] { 4 } }));
                    flow.Update(8f);
                }

                Assert.That(flow.State, Is.EqualTo(MatchState.Tiebreaker));
                flow.Update(3f);
                Assert.That(flow.IsTiebreakerRound, Is.True);
                Assert.That(flow.CurrentModifier, Is.EqualTo(RoundModifier.None), $"tohum {seed}");
            }
        }

        [Test]
        public void Lobby_ChaosRules_DefaultOn_OnlyHostToggles()
        {
            var lobby = new LobbyState(1);
            lobby.AddPlayer(2);
            Assert.That(lobby.ChaosRules, Is.True);
            Assert.That(lobby.TrySetChaosRules(2, false), Is.False);
            Assert.That(lobby.ChaosRules, Is.True);

            int changes = 0;
            lobby.Changed += () => changes++;
            Assert.That(lobby.TrySetChaosRules(1, false), Is.True);
            Assert.That(lobby.ChaosRules, Is.False);
            Assert.That(lobby.TrySetChaosRules(1, false), Is.True);
            Assert.That(changes, Is.EqualTo(1), "aynı değer yeniden değişim sayılmaz");
        }
    }
}
