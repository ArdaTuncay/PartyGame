using System;
using System.Collections.Generic;
using System.Linq;
using Kaos.Match;
using NUnit.Framework;

namespace Kaos.Tests.EditMode
{
    /// <summary>Sıralama ve puan hesabını denetler (vizyon Bölüm 4, F04 Adım 2).</summary>
    public sealed class RankingCalculatorTests
    {
        private static int[] G(params int[] players) => players;

        private static Dictionary<int, PlayerPlacement> ById(IEnumerable<PlayerPlacement> placements)
        {
            return placements.ToDictionary(p => p.PlayerId);
        }

        private static void AssertPlacement(Dictionary<int, PlayerPlacement> result, int playerId, int place, int points)
        {
            Assert.That(result[playerId].Place, Is.EqualTo(place), $"P{playerId} sırası");
            Assert.That(result[playerId].Points, Is.EqualTo(points), $"P{playerId} puanı");
        }

        [TestCase(1, 3)]
        [TestCase(2, 2)]
        [TestCase(3, 1)]
        [TestCase(4, 0)]
        [TestCase(5, 0)]
        public void PointsTable_GivesVisionPoints(int place, int points)
        {
            Assert.That(PointsTable.PointsFor(place), Is.EqualTo(points));
        }

        [Test]
        public void PointsTable_PlaceBelowOne_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => PointsTable.PointsFor(0));
        }

        [Test]
        public void FourPlayers_InOrder_Get3210()
        {
            var r = ById(RankingCalculator.FromGroups(new[] { G(1), G(2), G(3), G(4) }));

            AssertPlacement(r, 1, 1, 3);
            AssertPlacement(r, 2, 2, 2);
            AssertPlacement(r, 3, 3, 1);
            AssertPlacement(r, 4, 4, 0);
        }

        [Test]
        public void TwoPlayers_Get32()
        {
            var r = ById(RankingCalculator.FromGroups(new[] { G(7), G(3) }));

            AssertPlacement(r, 7, 1, 3);
            AssertPlacement(r, 3, 2, 2);
        }

        [Test]
        public void ThreePlayers_Get321()
        {
            var r = ById(RankingCalculator.FromGroups(new[] { G(1), G(2), G(3) }));

            AssertPlacement(r, 1, 1, 3);
            AssertPlacement(r, 2, 2, 2);
            AssertPlacement(r, 3, 3, 1);
        }

        [Test]
        public void TwoPlayersTiedForThird_BothThirdWithOnePoint()
        {
            var r = ById(RankingCalculator.FromGroups(new[] { G(1), G(2), G(3, 4) }));

            AssertPlacement(r, 3, 3, 1);
            AssertPlacement(r, 4, 3, 1);
            Assert.That(r.Values.Any(p => p.Place == 4), Is.False, "4. olmamalı");
        }

        [Test]
        public void TieForSecond_NextPlayerIsFourth()
        {
            var r = ById(RankingCalculator.FromGroups(new[] { G(1), G(2, 3), G(4) }));

            AssertPlacement(r, 2, 2, 2);
            AssertPlacement(r, 3, 2, 2);
            AssertPlacement(r, 4, 4, 0);
        }

        [Test]
        public void EveryoneTied_AllFirstWithThreePoints()
        {
            var r = ById(RankingCalculator.FromGroups(new[] { G(1, 2, 3, 4) }));

            foreach (int id in new[] { 1, 2, 3, 4 })
            {
                AssertPlacement(r, id, 1, 3);
            }
        }

        [Test]
        public void DuplicatePlayer_Throws()
        {
            Assert.Throws<ArgumentException>(() => RankingCalculator.FromGroups(new[] { G(1), G(1) }));
        }

        [Test]
        public void EmptyGroup_Throws()
        {
            Assert.Throws<ArgumentException>(() => RankingCalculator.FromGroups(new[] { G(1), G() }));
        }

        [Test]
        public void Eliminations_FirstOutIsLast_SurvivorIsFirst()
        {
            var eliminations = new[]
            {
                new EliminationRecord(4, 100),
                new EliminationRecord(2, 250),
                new EliminationRecord(3, 400),
            };

            var r = ById(RankingCalculator.FromEliminations(new[] { 1 }, eliminations));

            AssertPlacement(r, 1, 1, 3);
            AssertPlacement(r, 3, 2, 2);
            AssertPlacement(r, 2, 3, 1);
            AssertPlacement(r, 4, 4, 0);
        }

        [Test]
        public void Eliminations_SameTick_SharePlace()
        {
            var eliminations = new[]
            {
                new EliminationRecord(3, 300),
                new EliminationRecord(4, 300),
                new EliminationRecord(2, 500),
            };

            var r = ById(RankingCalculator.FromEliminations(new[] { 1 }, eliminations));

            AssertPlacement(r, 2, 2, 2);
            AssertPlacement(r, 3, 3, 1);
            AssertPlacement(r, 4, 3, 1);
        }

        [Test]
        public void Eliminations_LastTwoFallTogether_BothFirst()
        {
            // Kimse ayakta kalmadı: son ikisi aynı anda düştü → ikisi de 1.
            var eliminations = new[]
            {
                new EliminationRecord(3, 100),
                new EliminationRecord(1, 900),
                new EliminationRecord(2, 900),
            };

            var r = ById(RankingCalculator.FromEliminations(Array.Empty<int>(), eliminations));

            AssertPlacement(r, 1, 1, 3);
            AssertPlacement(r, 2, 1, 3);
            AssertPlacement(r, 3, 3, 1);
        }

        [Test]
        public void Eliminations_SeveralSurvivorsAtTimeout_AllFirst()
        {
            var r = ById(RankingCalculator.FromEliminations(new[] { 1, 2 }, new[] { new EliminationRecord(3, 50) }));

            AssertPlacement(r, 1, 1, 3);
            AssertPlacement(r, 2, 1, 3);
            AssertPlacement(r, 3, 3, 1);
        }
    }
}
