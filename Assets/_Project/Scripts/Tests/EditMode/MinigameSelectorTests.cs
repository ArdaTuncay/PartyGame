using System;
using System.Linq;
using Kaos.Match;
using NUnit.Framework;

namespace Kaos.Tests.EditMode
{
    /// <summary>Tekrarsız mini oyun seçiciyi ("torba") denetler (F04 Adım 3).</summary>
    public sealed class MinigameSelectorTests
    {
        private static int[] Draw(MinigameSelector selector, int rounds)
        {
            return Enumerable.Range(0, rounds).Select(_ => selector.Next()).ToArray();
        }

        [Test]
        public void ThreeGamesTenRounds_EachBagHasEveryGameOnce()
        {
            for (int seed = 0; seed < 200; seed++)
            {
                int[] rounds = Draw(new MinigameSelector(3, seed), 10);

                // Turlar 1-3, 4-6, 7-9: her biri 3 oyunun hepsini bir kez içermeli.
                for (int start = 0; start + 3 <= rounds.Length; start += 3)
                {
                    int[] bag = rounds.Skip(start).Take(3).OrderBy(x => x).ToArray();
                    Assert.That(bag, Is.EqualTo(new[] { 0, 1, 2 }), $"tohum {seed}, tur {start + 1}-{start + 3}");
                }
            }
        }

        [TestCase(2)]
        [TestCase(3)]
        [TestCase(5)]
        public void NeverSameGameTwiceInARow(int count)
        {
            for (int seed = 0; seed < 200; seed++)
            {
                int[] rounds = Draw(new MinigameSelector(count, seed), 30);
                for (int i = 1; i < rounds.Length; i++)
                {
                    Assert.That(rounds[i], Is.Not.EqualTo(rounds[i - 1]), $"tohum {seed}, tur {i + 1}");
                }
            }
        }

        [Test]
        public void SingleGame_AlwaysReturnsIt()
        {
            Assert.That(Draw(new MinigameSelector(1, 42), 5), Is.All.EqualTo(0));
        }

        [Test]
        public void SameSeed_SameSequence()
        {
            Assert.That(Draw(new MinigameSelector(4, 7), 20), Is.EqualTo(Draw(new MinigameSelector(4, 7), 20)));
        }

        [Test]
        public void ResultsAreInRange()
        {
            Assert.That(Draw(new MinigameSelector(4, 3), 40), Is.All.InRange(0, 3));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void NoGames_Throws(int count)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new MinigameSelector(count, 1));
        }

        // ---- F15.1: uygunluk filtresi ----

        [Test]
        public void Filter_NeverPicksDisallowedGame()
        {
            for (int seed = 0; seed < 100; seed++)
            {
                var selector = new MinigameSelector(5, seed);
                int[] rounds = Enumerable.Range(0, 30).Select(_ => selector.Next(i => i != 2)).ToArray();
                Assert.That(rounds, Has.No.Member(2), $"tohum {seed}");
            }
        }

        [Test]
        public void Filter_SkippedGameStillComesLater()
        {
            // 2. turda 0. oyun yasak; yasak kalkınca torbada kalan oyunlar arasında gelir.
            for (int seed = 0; seed < 100; seed++)
            {
                var selector = new MinigameSelector(4, seed);
                int first = selector.Next();
                int second = selector.Next(i => i == first || i == (first + 1) % 4);
                Assert.That(second, Is.EqualTo((first + 1) % 4), $"tohum {seed}");

                int[] rest = { selector.Next(), selector.Next() };
                Assert.That(rest.Concat(new[] { first, second }).OrderBy(x => x), Is.EqualTo(new[] { 0, 1, 2, 3 }), $"tohum {seed}");
            }
        }

        [Test]
        public void Filter_TwoAllowed_NeverRepeatsBackToBack()
        {
            for (int seed = 0; seed < 100; seed++)
            {
                var selector = new MinigameSelector(6, seed);
                int[] rounds = Enumerable.Range(0, 30).Select(_ => selector.Next(i => i == 1 || i == 4)).ToArray();
                Assert.That(rounds, Is.All.Matches<int>(r => r == 1 || r == 4), $"tohum {seed}");
                for (int i = 1; i < rounds.Length; i++)
                {
                    Assert.That(rounds[i], Is.Not.EqualTo(rounds[i - 1]), $"tohum {seed}, tur {i + 1}");
                }
            }
        }

        [Test]
        public void Filter_OnlyOneAllowed_RepeatsIt()
        {
            var selector = new MinigameSelector(4, 7);
            Assert.That(Enumerable.Range(0, 6).Select(_ => selector.Next(i => i == 3)), Is.All.EqualTo(3));
        }

        [Test]
        public void Filter_NothingAllowed_IgnoresFilter()
        {
            var selector = new MinigameSelector(3, 1);
            Assert.That(Enumerable.Range(0, 6).Select(_ => selector.Next(_ => false)), Is.All.InRange(0, 2));
        }
    }
}
