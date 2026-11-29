using System.Linq;
using Kaos.Match;
using Kaos.UI;
using NUnit.Framework;

namespace Kaos.Tests.EditMode
{
    /// <summary>Tur sonucu ve skor tablosu animasyonlarının saf hesapları (F09 Adım 6).</summary>
    public sealed class ListAnimationTests
    {
        [Test]
        public void RevealProgress_FirstRowStartsAtZero_LaterRowsWait()
        {
            Assert.That(ListAnimation.RevealProgress(0f, 0), Is.EqualTo(0f));
            Assert.That(ListAnimation.RevealProgress(ListAnimation.PopSeconds, 0), Is.EqualTo(1f));
            Assert.That(ListAnimation.RevealProgress(ListAnimation.RevealStagger * 0.5f, 1), Is.EqualTo(0f), "ikinci satır bekler");
        }

        [Test]
        public void CountUp_GoesFromZeroToTarget()
        {
            Assert.That(ListAnimation.CountUp(3, 0f), Is.EqualTo(0));
            Assert.That(ListAnimation.CountUp(3, 1f), Is.EqualTo(3));
            Assert.That(ListAnimation.CountUp(3, 0.5f), Is.InRange(0, 3));
        }

        [Test]
        public void RoundResultDuration_GrowsWithRows()
        {
            Assert.That(ListAnimation.RoundResultDuration(4), Is.GreaterThan(ListAnimation.RoundResultDuration(2)));
            Assert.That(ListAnimation.RoundResultDuration(0), Is.EqualTo(ListAnimation.PopSeconds));
        }

        [Test]
        public void BuildScoreboard_ReconstructsOrderBeforeTheRound()
        {
            // Tur öncesi: 1 → 2 puan, diğerleri 0. Turda 2 birinci (+3), 3 ikinci (+2), 4 üçüncü (+1), 1 sonuncu (+0).
            // Tur sonrası: 2 → 3, 1 → 2, 3 → 2, 4 → 1.
            var standings = new[]
            {
                new MatchStanding(2, 1, 3),
                new MatchStanding(1, 2, 2),
                new MatchStanding(3, 2, 2),
                new MatchStanding(4, 4, 1),
            };
            var round = new[]
            {
                new PlayerPlacement(2, 1), new PlayerPlacement(3, 2), new PlayerPlacement(4, 3), new PlayerPlacement(1, 4),
            };

            var entries = ListAnimation.BuildScoreboard(standings, round);

            Assert.That(entries.Select(e => e.PlayerId), Is.EqualTo(new[] { 2, 1, 3, 4 }), "yeni sıraya göre dizili");
            var one = entries.Single(e => e.PlayerId == 1);
            Assert.That(one.OldTotal, Is.EqualTo(2));
            Assert.That(one.OldPlace, Is.EqualTo(1), "oyuncu 1 tur öncesi öndeydi");
            Assert.That(one.NewPlace, Is.EqualTo(2));
            Assert.That(one.PlaceChanged, Is.True);

            var two = entries.Single(e => e.PlayerId == 2);
            Assert.That(two.OldTotal, Is.EqualTo(0));
            Assert.That(two.OldPlace, Is.EqualTo(2), "sıfır puanlılar 2. sırayı paylaşıyordu");
            Assert.That(two.PlaceChanged, Is.True, "2 numara birinci oldu");
        }

        [TestCase(0f, "0:00")]
        [TestCase(0.2f, "0:01")]
        [TestCase(59f, "0:59")]
        [TestCase(75.5f, "1:16")]
        [TestCase(-3f, "0:00")]
        public void FormatTime_RoundsUp_AsMinutesAndSeconds(float seconds, string expected)
        {
            Assert.That(MatchFlowScreens.FormatTime(seconds), Is.EqualTo(expected));
        }

        [Test]
        public void BuildScoreboard_WithoutRound_NothingChanges()
        {
            var standings = new[] { new MatchStanding(1, 1, 3), new MatchStanding(2, 2, 1) };
            var entries = ListAnimation.BuildScoreboard(standings, null);
            Assert.That(entries.All(e => !e.PlaceChanged && e.OldTotal == e.NewTotal), Is.True);
        }
    }
}
