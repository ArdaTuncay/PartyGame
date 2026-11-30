using System.Linq;
using Kaos.Minigames.KaosZemini;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kaos.Tests.EditMode
{
    /// <summary>Kaos Zemini kurallarını denetler (F15): bölgeler, faz, etki dağılımı, hız ve itme.</summary>
    public sealed class KaosZeminiRulesTests
    {
        private KaosZeminiSettings _settings;

        [SetUp]
        public void Create() => _settings = ScriptableObject.CreateInstance<KaosZeminiSettings>();

        [TearDown]
        public void Destroy() => Object.DestroyImmediate(_settings);

        [TestCase(1f, 1f, 3)]
        [TestCase(-1f, 1f, 2)]
        [TestCase(1f, -1f, 1)]
        [TestCase(-1f, -1f, 0)]
        [TestCase(0f, 0f, 3)]
        public void QuadrantOf_BySigns(float x, float z, int expected)
        {
            Assert.That(KaosZeminiRules.QuadrantOf(new Vector2(x, z)), Is.EqualTo(expected));
        }

        [TestCase(0f, 0)]
        [TestCase(7.9f, 0)]
        [TestCase(8f, 1)]
        [TestCase(25f, 3)]
        [TestCase(-1f, 0)]
        public void PhaseAt_EightSecondPhases(float elapsed, int expected)
        {
            Assert.That(KaosZeminiRules.PhaseAt(elapsed, 8f), Is.EqualTo(expected));
        }

        [Test]
        public void Effects_EachEffectOnceInEveryPhase()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                for (int phase = 0; phase < 12; phase++)
                {
                    FloorEffect[] effects = KaosZeminiRules.EffectsFor(seed, phase);
                    Assert.That(effects, Has.Length.EqualTo(KaosZeminiRules.Quadrants));
                    Assert.That(effects.Distinct().Count(), Is.EqualTo(4), $"tohum {seed}, faz {phase}");
                }
            }
        }

        [Test]
        public void Effects_Deterministic_AndNeverSameAsPreviousPhase()
        {
            for (int seed = -20; seed < 80; seed++)
            {
                for (int phase = 1; phase < 15; phase++)
                {
                    FloorEffect[] a = KaosZeminiRules.EffectsFor(seed, phase);
                    Assert.That(KaosZeminiRules.EffectsFor(seed, phase), Is.EqualTo(a));
                    Assert.That(a, Is.Not.EqualTo(KaosZeminiRules.EffectsFor(seed, phase - 1)), $"tohum {seed}, faz {phase}");
                }
            }
        }

        [Test]
        public void SpeedMultiplier_ByEffect()
        {
            Assert.That(KaosZeminiRules.SpeedMultiplier(FloorEffect.Fast, _settings), Is.EqualTo(_settings.FastMultiplier));
            Assert.That(KaosZeminiRules.SpeedMultiplier(FloorEffect.Mud, _settings), Is.EqualTo(_settings.MudMultiplier));
            Assert.That(KaosZeminiRules.SpeedMultiplier(FloorEffect.Bounce, _settings), Is.EqualTo(1f));
            Assert.That(KaosZeminiRules.SpeedMultiplier(FloorEffect.Conveyor, _settings), Is.EqualTo(1f));
        }

        [Test]
        public void ConveyorPush_PointsOutward_AndIsZeroAtCenter()
        {
            Vector2 push = KaosZeminiRules.ConveyorPush(new Vector2(3f, 4f), _settings);
            Assert.That(push.magnitude, Is.EqualTo(_settings.ConveyorSpeed).Within(1e-4f));
            Assert.That(Vector2.Dot(push.normalized, new Vector2(3f, 4f).normalized), Is.EqualTo(1f).Within(1e-4f));
            Assert.That(KaosZeminiRules.ConveyorPush(Vector2.zero, _settings), Is.EqualTo(Vector2.zero));
            Assert.That(KaosZeminiRules.ConveyorPush(new Vector2(1f, 1f), _settings), Is.EqualTo(Vector2.zero), "merkez güvenli");
        }

        [Test]
        public void EffectAt_UsesTheQuadrantsEffect()
        {
            FloorEffect[] effects = KaosZeminiRules.EffectsFor(3, 2);
            Assert.That(KaosZeminiRules.EffectAt(effects, new Vector2(-2f, -2f)), Is.EqualTo(effects[0]));
            Assert.That(KaosZeminiRules.EffectAt(effects, new Vector2(2f, 2f)), Is.EqualTo(effects[3]));
        }
    }
}
