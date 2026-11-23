using System.Collections.Generic;
using Kaos.Player.Grab;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Kaos.Tests.EditMode
{
    /// <summary>Fırlatma gücü/hızı ve tutma hedefi seçimini denetler.</summary>
    public sealed class GrabMathTests
    {
        private const float Tolerance = 1e-4f;

        [TestCase(0f, 0f)]
        [TestCase(0.4f, 0.5f)]
        [TestCase(0.8f, 1f)]
        [TestCase(3f, 1f)]
        public void Charge01_GrowsWithHoldTime_UpToFull(float heldSeconds, float expected)
        {
            Assert.That(ThrowMath.Charge01(heldSeconds, 0.8f), Is.EqualTo(expected).Within(Tolerance));
        }

        [Test]
        public void Charge01_WithZeroChargeTime_IsFull()
        {
            Assert.That(ThrowMath.Charge01(0f, 0f), Is.EqualTo(1f));
        }

        [TestCase(0f, 8f)]
        [TestCase(1f, 18f)]
        [TestCase(0.5f, 13f)]
        public void ThrowSpeed_FollowsCharge(float charge, float expectedSpeed)
        {
            Vector3 v = ThrowMath.Velocity(Vector3.forward, charge, 8f, 18f, 35f);

            Assert.That(v.magnitude, Is.EqualTo(expectedSpeed).Within(Tolerance));
        }

        [Test]
        public void ThrowDirection_IsFacingWithUpAngle_IgnoringFacingTilt()
        {
            Vector3 v = ThrowMath.Velocity(new Vector3(1f, 5f, 0f), 1f, 8f, 18f, 35f); // bakış yukarı eğik olsa da

            Assert.That(v.y, Is.EqualTo(18f * Mathf.Sin(35f * Mathf.Deg2Rad)).Within(Tolerance));
            Assert.That(v.x, Is.EqualTo(18f * Mathf.Cos(35f * Mathf.Deg2Rad)).Within(Tolerance));
            Assert.That(v.z, Is.EqualTo(0f).Within(Tolerance));
        }

        [Test]
        public void ThrowDirection_WithoutFacing_UsesWorldForward()
        {
            Vector3 v = ThrowMath.Velocity(Vector3.zero, 0f, 8f, 18f, 0f);

            Assert.That(v.z, Is.EqualTo(8f).Within(Tolerance));
        }

        [Test]
        public void Targeting_PicksClosestInFront()
        {
            var candidates = new List<Vector3> { new Vector3(0f, 0f, 1.1f), new Vector3(0.3f, 0f, 0.6f) };

            int index = GrabTargeting.SelectTarget(Vector3.zero, Vector3.forward, candidates, 1.2f, 90f);

            Assert.That(index, Is.EqualTo(1));
        }

        [Test]
        public void Targeting_IgnoresBehindAndOutOfRange()
        {
            var candidates = new List<Vector3>
            {
                new Vector3(0f, 0f, -0.5f), // arkada
                new Vector3(0f, 0f, 1.5f),  // menzil dışı
                new Vector3(1.0f, 0f, 0f),  // tam yanda (90°): kabul
            };

            int index = GrabTargeting.SelectTarget(Vector3.zero, Vector3.forward, candidates, 1.2f, 90f);

            Assert.That(index, Is.EqualTo(2));
        }

        [Test]
        public void Targeting_NothingSuitable_ReturnsMinusOne()
        {
            var candidates = new List<Vector3> { new Vector3(0f, 0f, -1f), new Vector3(5f, 0f, 5f) };

            Assert.That(GrabTargeting.SelectTarget(Vector3.zero, Vector3.forward, candidates, 1.2f, 90f), Is.EqualTo(-1));
        }

        [Test]
        public void Targeting_HeightDifferenceCountsAsDistance()
        {
            var candidates = new List<Vector3> { new Vector3(0f, 1.5f, 0.2f) }; // önde ama 1,5 m yukarıda

            Assert.That(GrabTargeting.SelectTarget(Vector3.zero, Vector3.forward, candidates, 1.2f, 90f), Is.EqualTo(-1));
        }
    }

    /// <summary>Oyunun kullandığı tut-fırlat ayar dosyasının yerinde ve tutarlı olduğunu denetler.</summary>
    public sealed class DefaultGrabThrowAssetTests
    {
        private const string AssetPath = "Assets/_Project/ScriptableObjects/Player/DefaultGrabThrow.asset";

        [Test]
        public void DefaultGrabThrow_ExistsWithPlayableValues()
        {
            var s = AssetDatabase.LoadAssetAtPath<GrabThrowSettings>(AssetPath);

            Assert.That(s, Is.Not.Null, "Ayar dosyası bulunamadı: " + AssetPath);
            Assert.That(s.GrabRadius, Is.GreaterThan(0f));
            Assert.That(s.ChargeTime, Is.GreaterThanOrEqualTo(0f));
            Assert.That(s.MaxThrowSpeed, Is.GreaterThanOrEqualTo(s.MinThrowSpeed));
            Assert.That(s.StunDuration, Is.GreaterThan(0f));
            Assert.That(s.EscapePresses, Is.GreaterThanOrEqualTo(1));
        }
    }
}
