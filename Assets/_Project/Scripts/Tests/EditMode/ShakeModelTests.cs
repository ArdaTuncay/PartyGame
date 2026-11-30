using Kaos.Player;
using NUnit.Framework;
using UnityEngine;

namespace Kaos.Tests.EditMode
{
    /// <summary>Ekran sarsıntısı hesabını denetler (F11.3).</summary>
    public sealed class ShakeModelTests
    {
        [Test]
        public void StartsStill()
        {
            var shake = new ShakeModel();
            Assert.That(shake.Trauma, Is.EqualTo(0f));
            Assert.That(shake.Offset(out float roll), Is.EqualTo(Vector3.zero));
            Assert.That(roll, Is.EqualTo(0f));
        }

        [Test]
        public void Add_StacksButCapsAtOne_IgnoresNegative()
        {
            var shake = new ShakeModel();
            shake.Add(0.4f);
            shake.Add(0.4f);
            Assert.That(shake.Trauma, Is.EqualTo(0.8f).Within(1e-4f));
            shake.Add(5f);
            Assert.That(shake.Trauma, Is.EqualTo(1f));
            shake.Add(-1f);
            Assert.That(shake.Trauma, Is.EqualTo(1f));
        }

        [Test]
        public void Trauma_DecaysToZero()
        {
            var shake = new ShakeModel();
            shake.Add(1f);
            for (int i = 0; i < 120; i++)
            {
                shake.Step(1f / 60f);
            }

            Assert.That(shake.Trauma, Is.EqualTo(0f));
            Assert.That(shake.Offset(out _), Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void Intensity_IsTraumaSquared_SoSmallEventsAreGentle()
        {
            var shake = new ShakeModel();
            shake.Add(0.5f);
            Assert.That(shake.Intensity, Is.EqualTo(0.25f).Within(1e-4f));
        }

        [Test]
        public void Offset_StaysWithinLimits()
        {
            var shake = new ShakeModel();
            shake.Add(1f);
            for (int i = 0; i < 200; i++)
            {
                shake.Step(0.004f);
                shake.Add(1f);
                Vector3 offset = shake.Offset(out float roll);
                Assert.That(Mathf.Abs(offset.x), Is.LessThanOrEqualTo(ShakeModel.MaxOffset + 1e-4f));
                Assert.That(Mathf.Abs(offset.y), Is.LessThanOrEqualTo(ShakeModel.MaxOffset + 1e-4f));
                Assert.That(Mathf.Abs(roll), Is.LessThanOrEqualTo(ShakeModel.MaxRollDegrees + 1e-4f));
            }
        }

        [Test]
        public void Step_IgnoresZeroOrNegativeTime()
        {
            var shake = new ShakeModel();
            shake.Add(0.5f);
            shake.Step(0f);
            shake.Step(-1f);
            Assert.That(shake.Trauma, Is.EqualTo(0.5f));
        }
    }
}
