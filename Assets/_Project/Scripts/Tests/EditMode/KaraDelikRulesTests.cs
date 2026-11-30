using Kaos.Minigames.KaraDelik;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kaos.Tests.EditMode
{
    /// <summary>Kara Delik kurallarını denetler (F15): delik yolu, büyüme, yutma, çekim.</summary>
    public sealed class KaraDelikRulesTests
    {
        private KaraDelikSettings _settings;

        [SetUp]
        public void Create() => _settings = ScriptableObject.CreateInstance<KaraDelikSettings>();

        [TearDown]
        public void Destroy() => Object.DestroyImmediate(_settings);

        [Test]
        public void HolePosition_StartsAtCenter_AndStaysInsideOrbit()
        {
            Assert.That(KaraDelikRules.HolePosition(0f, _settings), Is.EqualTo(Vector2.zero));
            for (float t = 0f; t < 120f; t += 0.5f)
            {
                Assert.That(KaraDelikRules.HolePosition(t, _settings).magnitude, Is.LessThanOrEqualTo(_settings.OrbitRadius * 1.4143f));
            }
        }

        [Test]
        public void AtStart_NobodyOnTheSpawnRingIsPulled()
        {
            // Doğma noktaları merkezden 5 m: ilk anda çekim alanının dışında olmalı.
            Vector2 hole = KaraDelikRules.HolePosition(0f, _settings);
            float radius = KaraDelikRules.HoleRadius(0f, 80f, _settings);
            foreach (Vector2 spawn in new[] { new Vector2(5f, 0f), new Vector2(-5f, 0f), new Vector2(0f, 5f), new Vector2(0f, -5f) })
            {
                Assert.That(KaraDelikRules.PullVelocity(spawn, hole, radius, _settings), Is.EqualTo(Vector2.zero));
            }
        }

        [Test]
        public void HolePosition_IsDeterministic()
        {
            Assert.That(KaraDelikRules.HolePosition(17.3f, _settings), Is.EqualTo(KaraDelikRules.HolePosition(17.3f, _settings)));
        }

        [Test]
        public void HoleRadius_GrowsLinearlyFromStartToEnd()
        {
            Assert.That(KaraDelikRules.HoleRadius(0f, 80f, _settings), Is.EqualTo(_settings.StartRadius));
            Assert.That(KaraDelikRules.HoleRadius(80f, 80f, _settings), Is.EqualTo(_settings.EndRadius));
            Assert.That(KaraDelikRules.HoleRadius(200f, 80f, _settings), Is.EqualTo(_settings.EndRadius), "süre aşılınca sabit");
            float mid = KaraDelikRules.HoleRadius(40f, 80f, _settings);
            Assert.That(mid, Is.EqualTo((_settings.StartRadius + _settings.EndRadius) / 2f).Within(1e-4f));
        }

        [Test]
        public void HoleRadius_NoTimeLimit_StaysAtStart()
        {
            Assert.That(KaraDelikRules.HoleRadius(50f, 0f, _settings), Is.EqualTo(_settings.StartRadius));
        }

        [Test]
        public void IsSwallowed_OnlyInsideTheSwallowZone()
        {
            Vector2 center = new Vector2(2f, 1f);
            Assert.That(KaraDelikRules.IsSwallowed(center, center, 2f, _settings), Is.True);
            Assert.That(KaraDelikRules.IsSwallowed(center + new Vector2(1.5f, 0f), center, 2f, _settings), Is.True);
            Assert.That(KaraDelikRules.IsSwallowed(center + new Vector2(1.9f, 0f), center, 2f, _settings), Is.False, "kenar boşluğu: tam kenarda yutulmaz");
            Assert.That(KaraDelikRules.IsSwallowed(center + new Vector2(5f, 0f), center, 2f, _settings), Is.False);
        }

        [Test]
        public void Pull_PointsToHole_StrongestAtTheEdge_ZeroBeyondRange()
        {
            Vector2 center = Vector2.zero;
            float radius = 2f;
            Vector2 atEdge = KaraDelikRules.PullVelocity(new Vector2(radius, 0f), center, radius, _settings);
            Assert.That(atEdge.x, Is.LessThan(0f));
            Assert.That(atEdge.magnitude, Is.EqualTo(_settings.PullSpeed).Within(1e-4f));

            Vector2 half = KaraDelikRules.PullVelocity(new Vector2(radius + _settings.PullRange / 2f, 0f), center, radius, _settings);
            Assert.That(half.magnitude, Is.EqualTo(_settings.PullSpeed / 2f).Within(1e-4f));

            Assert.That(KaraDelikRules.PullVelocity(new Vector2(radius + _settings.PullRange + 0.1f, 0f), center, radius, _settings),
                Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void Pull_ExactlyOnTheCenter_IsZero()
        {
            Assert.That(KaraDelikRules.PullVelocity(Vector2.zero, Vector2.zero, 2f, _settings), Is.EqualTo(Vector2.zero));
        }
    }
}
