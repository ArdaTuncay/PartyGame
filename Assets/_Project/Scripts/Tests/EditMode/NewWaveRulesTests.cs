using System.Collections.Generic;
using System.Linq;
using Kaos.Minigames.NewWave;
using NUnit.Framework;
using UnityEngine;

namespace Kaos.Tests.EditMode
{
    /// <summary>Geliştirme paketi: Tepe Kralı, Kaos Futbolu, Paket Teslimatı, Kaos Koşusu kuralları.</summary>
    public sealed class NewWaveRulesTests
    {
        [Test]
        public void KingHill_OnlySoleHolderScores_ZoneMoves()
        {
            var rules = new KingHillRules(new[] { 1, 2 }, new[] { Vector2.zero, new Vector2(5f, 5f) }, 2f, 10f, 1);
            rules.Tick(1f, 1f, new[] { 1 });
            rules.Tick(2f, 1f, new[] { 1, 2 });
            Assert.That(rules.ScoreOf(1), Is.EqualTo(1f));
            Assert.That(rules.Contested, Is.True);
            Assert.That(rules.Holder, Is.Zero);
            int before = rules.ZoneIndex;
            rules.Tick(10.5f, 0.1f, new int[0]);
            Assert.That(rules.ZoneIndex, Is.Not.EqualTo(before));
            Assert.That(rules.BuildRanking().First(p => p.Place == 1).PlayerId, Is.EqualTo(1));
        }

        [Test]
        public void Soccer_GoalCountsForScorer_NotOwnGoalOrTeammate()
        {
            // Kale 0 → 1'in, kale 1 → 2'nin. 1 ve 3 takım arkadaşı.
            var rules = new SoccerRules(new[] { 1, 2, 3 }, new[] { 1, 2 }, (a, b) => a == b || (a % 2 == 1 && b % 2 == 1));
            Assert.That(rules.OnEnteredGoal(1, 1), Is.True);
            Assert.That(rules.OnEnteredGoal(0, 1), Is.False, "Kendi kalesi");
            Assert.That(rules.OnEnteredGoal(0, 3), Is.False, "Takım arkadaşının kalesi");
            Assert.That(rules.OnEnteredGoal(1, 0), Is.False, "Atan belli değil");
            Assert.That(rules.GoalsOf(1), Is.EqualTo(1));
            Assert.That(rules.BuildRanking().First(p => p.Place == 1).PlayerId, Is.EqualTo(1));
        }

        [Test]
        public void Delivery_BaseOwnerScores()
        {
            var rules = new DeliveryRules(new[] { 1, 2 });
            Assert.That(rules.OnDelivered(2), Is.True);
            Assert.That(rules.OnDelivered(9), Is.False);
            Assert.That(rules.DeliveredBy(2), Is.EqualTo(1));
            var ranking = rules.BuildRanking();
            Assert.That(ranking.First(p => p.PlayerId == 2).Place, Is.EqualTo(1));
            Assert.That(ranking.First(p => p.PlayerId == 1).Place, Is.EqualTo(2));
        }

        [Test]
        public void Race_FinishOrderThenProgress_SameStepShares()
        {
            var rules = new RaceRules(new[] { 1, 2, 3, 4 }, 0f, 50f);
            rules.Tick(new Dictionary<int, float> { { 1, 51f }, { 2, 30f }, { 3, 40f }, { 4, 10f } });
            rules.Tick(new Dictionary<int, float> { { 2, 52f }, { 3, 55f }, { 4, 12f } });
            Assert.That(rules.FinishedCount, Is.EqualTo(3));
            Assert.That(rules.AllFinished, Is.False);
            var ranking = rules.BuildRanking().ToDictionary(p => p.PlayerId, p => p.Place);
            Assert.That(ranking[1], Is.EqualTo(1));
            Assert.That(ranking[2], Is.EqualTo(2));
            Assert.That(ranking[3], Is.EqualTo(2), "Aynı adımda varanlar aynı sıra");
            Assert.That(ranking[4], Is.EqualTo(4));
            Assert.That(rules.Progress01(4), Is.EqualTo(12f / 50f).Within(0.001f));
        }
    }
}
