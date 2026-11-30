using System.Linq;
using Kaos.Match;
using Kaos.UI;
using NUnit.Framework;

namespace Kaos.Tests.EditMode
{
    /// <summary>Final kürsüsünün yerleşim hesabı (F09 Adım 7).</summary>
    public sealed class FinalPodiumTests
    {
        [Test]
        public void Arrange_FourPlayers_ShowsSecondFirstThird_AndSkipsFourth()
        {
            var standings = new[]
            {
                new MatchStanding(7, 1, 9), new MatchStanding(3, 2, 6), new MatchStanding(5, 3, 3), new MatchStanding(1, 4, 0),
            };

            var slots = FinalPodium.Arrange(standings);

            Assert.That(slots.Select(s => s.PlayerId), Is.EqualTo(new[] { 3, 7, 5 }), "2., 1., 3.");
            Assert.That(slots.Select(s => s.Place), Is.EqualTo(new[] { 2, 1, 3 }));
        }

        [Test]
        public void Arrange_TwoPlayers_ShowsSecondThenFirst()
        {
            var slots = FinalPodium.Arrange(new[] { new MatchStanding(2, 2, 1), new MatchStanding(1, 1, 5) });
            Assert.That(slots.Select(s => s.PlayerId), Is.EqualTo(new[] { 2, 1 }));
        }

        [Test]
        public void HeightOfPlace_FirstIsTallest()
        {
            Assert.That(FinalPodium.HeightOfPlace(1), Is.GreaterThan(FinalPodium.HeightOfPlace(2)));
            Assert.That(FinalPodium.HeightOfPlace(2), Is.GreaterThan(FinalPodium.HeightOfPlace(3)));
            Assert.That(FinalPodium.HeightOfPlace(4), Is.EqualTo(FinalPodium.HeightOfPlace(3)), "dördüncü ve sonrası en alçak");
        }
    }
}
