using Kaos.Minigames.Tahterevalli;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kaos.Tests.EditMode
{
    /// <summary>Tahterevalli kurallarını denetler (F15): ağırlık merkezi, eğim, çarpan, kayma.</summary>
    public sealed class TahterevalliRulesTests
    {
        private TahterevalliSettings _settings;

        [SetUp]
        public void Create() => _settings = ScriptableObject.CreateInstance<TahterevalliSettings>();

        [TearDown]
        public void Destroy() => Object.DestroyImmediate(_settings);

        [Test]
        public void CenterOfMass_IsTheAverage_AndZeroWhenNobody()
        {
            Assert.That(TahterevalliRules.CenterOfMass(new[] { new Vector2(2f, 0f), new Vector2(4f, 2f) }), Is.EqualTo(new Vector2(3f, 1f)));
            Assert.That(TahterevalliRules.CenterOfMass(new Vector2[0]), Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void Balanced_Players_GiveNoTilt()
        {
            var spread = new[] { new Vector2(5f, 0f), new Vector2(-5f, 0f), new Vector2(0f, 5f), new Vector2(0f, -5f) };
            Assert.That(TahterevalliRules.Tilt(spread, 1f, _settings), Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void Crowd_OnOneSide_TiltsTowardIt()
        {
            var crowd = new[] { new Vector2(2f, 0f), new Vector2(3f, 1f), new Vector2(2.5f, -1f) };
            Vector2 tilt = TahterevalliRules.Tilt(crowd, 1f, _settings);
            Assert.That(tilt.x, Is.GreaterThan(0f));
            Assert.That(tilt.magnitude, Is.GreaterThan(0f).And.LessThanOrEqualTo(1f));
        }

        [Test]
        public void Tilt_IsFullAtFullTiltDistance_AndScalesWithGain()
        {
            var far = new[] { new Vector2(_settings.FullTiltDistance, 0f) };
            Assert.That(TahterevalliRules.Tilt(far, 1f, _settings).magnitude, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(TahterevalliRules.Tilt(far, 2f, _settings).magnitude, Is.EqualTo(2f).Within(1e-4f));
            var farther = new[] { new Vector2(_settings.FullTiltDistance * 3f, 0f) };
            Assert.That(TahterevalliRules.Tilt(farther, 1f, _settings).magnitude, Is.EqualTo(1f).Within(1e-4f), "uzaklık 1'de kesilir");
        }

        [Test]
        public void Gain_GrowsLinearly_AndStaysAtStartWithoutTimeLimit()
        {
            Assert.That(TahterevalliRules.Gain(0f, 90f, _settings), Is.EqualTo(_settings.GainStart));
            Assert.That(TahterevalliRules.Gain(90f, 90f, _settings), Is.EqualTo(_settings.GainEnd));
            Assert.That(TahterevalliRules.Gain(500f, 90f, _settings), Is.EqualTo(_settings.GainEnd));
            Assert.That(TahterevalliRules.Gain(45f, 90f, _settings), Is.EqualTo((_settings.GainStart + _settings.GainEnd) / 2f).Within(1e-4f));
            Assert.That(TahterevalliRules.Gain(30f, 0f, _settings), Is.EqualTo(_settings.GainStart));
        }

        [Test]
        public void Slide_FollowsTheTilt()
        {
            Vector2 slide = TahterevalliRules.SlideVelocity(new Vector2(0.5f, -0.5f), _settings);
            Assert.That(slide, Is.EqualTo(new Vector2(0.5f, -0.5f) * _settings.SlideSpeed));
        }
    }
}
