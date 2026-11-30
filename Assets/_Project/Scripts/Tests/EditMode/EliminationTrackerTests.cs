using System;
using System.Linq;
using Kaos.Minigames;
using NUnit.Framework;

namespace Kaos.Tests.EditMode
{
    /// <summary>Ortak eleme kaydını denetler (Faz 5 Adım 1; İtiş Ringi, Çöken Zemin, Sıcak Bomba kullanır).</summary>
    public sealed class EliminationTrackerTests
    {
        private static readonly int[] Four = { 1, 2, 3, 4 };

        [Test]
        public void FallOrder_GivesRanking_LastStandingWins()
        {
            var t = new EliminationTracker(Four);
            t.Eliminate(4, 100);
            t.Eliminate(2, 200);
            Assert.That(t.IsFinished(timeUp: false), Is.False);

            t.Eliminate(3, 300);
            Assert.That(t.IsFinished(timeUp: false), Is.True, "1 kişi kaldı");

            var r = t.BuildRanking().ToDictionary(p => p.PlayerId);
            Assert.That(r[1].Place, Is.EqualTo(1));
            Assert.That(r[3].Place, Is.EqualTo(2));
            Assert.That(r[2].Place, Is.EqualTo(3));
            Assert.That(r[4].Place, Is.EqualTo(4));
        }

        [Test]
        public void TwoPlayers_OneFalls_Points32()
        {
            var t = new EliminationTracker(new[] { 1, 2 });
            t.Eliminate(2, 50);

            Assert.That(t.IsFinished(false), Is.True);
            var r = t.BuildRanking().ToDictionary(p => p.PlayerId);
            Assert.That(r[1].Points, Is.EqualTo(3));
            Assert.That(r[2].Points, Is.EqualTo(2));
        }

        [Test]
        public void SameTick_SharePlace()
        {
            var t = new EliminationTracker(Four);
            t.Eliminate(3, 100);
            t.Eliminate(4, 100);
            t.Eliminate(2, 150);

            var r = t.BuildRanking().ToDictionary(p => p.PlayerId);
            Assert.That(r[3].Place, Is.EqualTo(3));
            Assert.That(r[4].Place, Is.EqualTo(3));
        }

        [Test]
        public void LastTwoFallTogether_NoOneAlive_BothFirst()
        {
            var t = new EliminationTracker(new[] { 1, 2, 3 });
            t.Eliminate(3, 10);
            t.Eliminate(1, 20);
            t.Eliminate(2, 20);

            Assert.That(t.Alive, Is.Empty);
            Assert.That(t.IsFinished(false), Is.True);
            var r = t.BuildRanking().ToDictionary(p => p.PlayerId);
            Assert.That(r[1].Place, Is.EqualTo(1));
            Assert.That(r[2].Place, Is.EqualTo(1));
        }

        [Test]
        public void TimeUp_SurvivorsShareFirst()
        {
            var t = new EliminationTracker(Four);
            t.Eliminate(4, 10);

            Assert.That(t.IsFinished(timeUp: true), Is.True);
            var r = t.BuildRanking().ToDictionary(p => p.PlayerId);
            Assert.That(new[] { r[1].Place, r[2].Place, r[3].Place }, Is.All.EqualTo(1));
            Assert.That(r[4].Place, Is.EqualTo(4));
        }

        [Test]
        public void FinishedThisTick_StillAcceptsSameTickEliminations()
        {
            var t = new EliminationTracker(new[] { 1, 2, 3 });
            t.Eliminate(3, 10);
            t.Eliminate(1, 20);
            Assert.That(t.IsFinished(false), Is.True, "1 kişi kaldı");

            Assert.That(t.AcceptsElimination(20, false), Is.True, "aynı tick'te düşen de sayılmalı");
            Assert.That(t.AcceptsElimination(21, false), Is.False, "sonraki tick'te değil");
            Assert.That(t.AcceptsElimination(20, true), Is.False, "süre dolup bittiyse değil");
        }

        [Test]
        public void EliminatingTwice_CountsOnce()
        {
            var t = new EliminationTracker(Four);
            Assert.That(t.Eliminate(2, 10), Is.True);
            Assert.That(t.Eliminate(2, 20), Is.False);
            Assert.That(t.Eliminate(9, 20), Is.False, "oyunda olmayan oyuncu");
            Assert.That(t.Eliminations.Count, Is.EqualTo(1));
        }

        [Test]
        public void TickGoingBack_Throws()
        {
            var t = new EliminationTracker(Four);
            t.Eliminate(1, 100);
            Assert.Throws<ArgumentException>(() => t.Eliminate(2, 99));
        }

        [Test]
        public void SinglePlayer_OnlyEndsOnTimeUp()
        {
            var t = new EliminationTracker(new[] { 7 });
            Assert.That(t.IsFinished(false), Is.False);
            Assert.That(t.IsFinished(true), Is.True);
        }

        [Test]
        public void InvalidPlayerLists_Throw()
        {
            Assert.Throws<ArgumentException>(() => new EliminationTracker(new int[0]));
            Assert.Throws<ArgumentException>(() => new EliminationTracker(new[] { 1, 1 }));
        }
    }
}
