using System.Linq;
using Kaos.Minigames.Kutuplar;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kaos.Tests.EditMode
{
    /// <summary>Kutuplar kurallarını denetler (F15): kutup dağılımı, faz, çekme/itme.</summary>
    public sealed class KutuplarRulesTests
    {
        private KutuplarSettings _settings;

        [SetUp]
        public void Create() => _settings = ScriptableObject.CreateInstance<KutuplarSettings>();

        [TearDown]
        public void Destroy() => Object.DestroyImmediate(_settings);

        [TestCase(0f, 0)]
        [TestCase(9.9f, 0)]
        [TestCase(10f, 1)]
        [TestCase(35f, 3)]
        [TestCase(-3f, 0)]
        public void PhaseAt_TenSecondPhases(float elapsed, int expected)
        {
            Assert.That(KutuplarRules.PhaseAt(elapsed, 10f), Is.EqualTo(expected));
        }

        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        public void Polarities_SplitAlmostEvenly_BothPolesPresent(int count)
        {
            int[] players = Enumerable.Range(1, count).ToArray();
            for (int seed = 0; seed < 100; seed++)
            {
                for (int phase = 0; phase < 6; phase++)
                {
                    var map = KutuplarRules.Polarities(seed, phase, players);
                    int plus = map.Values.Count(v => v == KutuplarRules.Plus);
                    int minus = map.Values.Count(v => v == KutuplarRules.Minus);
                    Assert.That(plus + minus, Is.EqualTo(count));
                    Assert.That(plus, Is.GreaterThan(0), $"tohum {seed}, faz {phase}");
                    Assert.That(minus, Is.GreaterThan(0), $"tohum {seed}, faz {phase}");
                    Assert.That(System.Math.Abs(plus - minus), Is.LessThanOrEqualTo(1));
                }
            }
        }

        [Test]
        public void Polarities_Deterministic_AndIndependentOfListOrder()
        {
            var a = KutuplarRules.Polarities(7, 3, new[] { 4, 1, 3, 2 });
            var b = KutuplarRules.Polarities(7, 3, new[] { 1, 2, 3, 4 });
            Assert.That(a.OrderBy(p => p.Key), Is.EqualTo(b.OrderBy(p => p.Key)));
        }

        [Test]
        public void Polarities_ChangeBetweenPhases_ForSomeSeeds()
        {
            int changed = 0;
            for (int seed = 0; seed < 50; seed++)
            {
                var p0 = KutuplarRules.Polarities(seed, 0, new[] { 1, 2, 3, 4 });
                var p1 = KutuplarRules.Polarities(seed, 1, new[] { 1, 2, 3, 4 });
                if (!p0.OrderBy(p => p.Key).SequenceEqual(p1.OrderBy(p => p.Key)))
                {
                    changed++;
                }
            }

            Assert.That(changed, Is.GreaterThan(20), "kutuplar fazlar arasında karışmalı");
        }

        [Test]
        public void OppositePoles_Attract_SamePoles_Repel()
        {
            Vector2 a = Vector2.zero;
            Vector2 b = new Vector2(2f, 0f);
            Vector2 attract = KutuplarRules.PairVelocity(a, KutuplarRules.Plus, b, KutuplarRules.Minus, _settings);
            Vector2 repel = KutuplarRules.PairVelocity(a, KutuplarRules.Plus, b, KutuplarRules.Plus, _settings);
            Assert.That(attract.x, Is.GreaterThan(0f));
            Assert.That(repel.x, Is.LessThan(0f));
            Assert.That(attract.magnitude, Is.EqualTo(repel.magnitude).Within(1e-4f));
        }

        [Test]
        public void Force_FadesWithDistance_AndIsZeroBeyondRange()
        {
            Vector2 near = KutuplarRules.PairVelocity(Vector2.zero, 1, new Vector2(1f, 0f), -1, _settings);
            Vector2 far = KutuplarRules.PairVelocity(Vector2.zero, 1, new Vector2(3f, 0f), -1, _settings);
            Assert.That(near.magnitude, Is.GreaterThan(far.magnitude));
            Assert.That(KutuplarRules.PairVelocity(Vector2.zero, 1, new Vector2(_settings.Range, 0f), -1, _settings), Is.EqualTo(Vector2.zero));
            Assert.That(KutuplarRules.PairVelocity(Vector2.zero, 1, Vector2.zero, -1, _settings), Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void Force_IsSymmetric_ForTwoPlayers()
        {
            Vector2 a = new Vector2(1f, 1f);
            Vector2 b = new Vector2(2f, 3f);
            Vector2 onA = KutuplarRules.PairVelocity(a, 1, b, -1, _settings);
            Vector2 onB = KutuplarRules.PairVelocity(b, -1, a, 1, _settings);
            Assert.That((onA + onB).magnitude, Is.LessThan(1e-4f), "etki-tepki: ikisi eşit ve zıt");
        }
    }
}
