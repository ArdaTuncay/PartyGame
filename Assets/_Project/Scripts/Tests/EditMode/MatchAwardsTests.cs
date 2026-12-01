using System.Linq;
using Kaos.Match;
using NUnit.Framework;

namespace Kaos.Tests.EditMode
{
    /// <summary>Maçın yıldızları ödül seçimini denetler.</summary>
    public sealed class MatchAwardsTests
    {
        [Test]
        public void Pick_GivesEachKindToTheMostActive_SkipsZero()
        {
            var awards = new MatchAwards();
            awards.Record(AwardKind.Thrower, 1, 3);
            awards.Record(AwardKind.Thrower, 2, 5);
            awards.Record(AwardKind.Grabber, 3);
            awards.Record(AwardKind.RoundWinner, 1, 2);

            var picked = awards.Pick(new[] { 1, 2, 3, 4 }, id => id);
            Assert.That(picked.Single(a => a.Kind == AwardKind.Thrower).PlayerId, Is.EqualTo(2));
            Assert.That(picked.Single(a => a.Kind == AwardKind.Thrower).Value, Is.EqualTo(5));
            Assert.That(picked.Single(a => a.Kind == AwardKind.Grabber).PlayerId, Is.EqualTo(3));
            Assert.That(picked.Any(a => a.Kind == AwardKind.Escaper), Is.False, "Kimse kurtulmadıysa ödül yok");
            Assert.That(picked.Single(a => a.Kind == AwardKind.RoundWinner).PlayerId, Is.EqualTo(1));
        }

        [Test]
        public void Pick_TieGoesToBetterMatchPlace_OnlyMatchPlayers()
        {
            var awards = new MatchAwards();
            awards.Record(AwardKind.Escaper, 7, 2);
            awards.Record(AwardKind.Escaper, 5, 2);
            awards.Record(AwardKind.Escaper, 99, 10); // Maçta olmayan (ör. NPC) aday olmaz.

            var picked = awards.Pick(new[] { 5, 7 }, id => id == 7 ? 1 : 2);
            Assert.That(picked.Single(a => a.Kind == AwardKind.Escaper).PlayerId, Is.EqualTo(7));

            awards.Clear();
            Assert.That(awards.Pick(new[] { 5, 7 }, null), Is.Empty);
            awards.Record(AwardKind.Grabber, 0);
            awards.Record(AwardKind.Grabber, 5, -3);
            Assert.That(awards.CountOf(AwardKind.Grabber, 5), Is.EqualTo(0));
        }
    }
}
