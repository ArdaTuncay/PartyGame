using System;
using Kaos.Player;
using NUnit.Framework;
using UnityEngine;

namespace Kaos.Tests.EditMode
{
    /// <summary>
    /// CharacterMotor'un hızlanma, yavaşlama, havada kontrol ve dönüş hesaplarını denetler.
    /// Sayılar kolay hesaplansın diye özel ayarlar kullanılır (gerçek oyun ayarları DefaultMovement'tadır).
    /// </summary>
    public sealed class CharacterMotorTests
    {
        private const float Tolerance = 1e-4f;
        private const float MaxSpeed = 10f;

        private CharacterMovementSettings _settings;
        private CharacterMotor _motor;

        [SetUp]
        public void CreateMotor()
        {
            _settings = ScriptableObject.CreateInstance<CharacterMovementSettings>();
            _settings.Configure(maxSpeed: MaxSpeed, acceleration: 20f, deceleration: 10f, airControl: 0.5f, turnSpeed: 90f);
            _motor = new CharacterMotor(_settings);
        }

        [TearDown]
        public void DestroySettings()
        {
            UnityEngine.Object.DestroyImmediate(_settings);
        }

        [Test]
        public void FullInputFromRest_OneStep_GainsAccelerationTimesDeltaTime()
        {
            Vector3 v = _motor.StepVelocity(Vector3.zero, Vector2.up, isGrounded: true, deltaTime: 0.1f);

            Assert.That(v.z, Is.EqualTo(2f).Within(Tolerance)); // 20 m/sn² × 0,1 sn
            Assert.That(v.x, Is.EqualTo(0f).Within(Tolerance));
        }

        [Test]
        public void FullInput_ManySteps_ReachesButNeverExceedsMaxSpeed()
        {
            Vector3 v = Vector3.zero;
            for (int i = 0; i < 200; i++)
            {
                v = _motor.StepVelocity(v, Vector2.right, true, 0.02f);
                Assert.That(v.magnitude, Is.LessThanOrEqualTo(MaxSpeed + Tolerance), $"adım {i}");
            }

            Assert.That(v.x, Is.EqualTo(MaxSpeed).Within(Tolerance));
        }

        [Test]
        public void HalfStick_SettlesAtHalfSpeed()
        {
            Vector3 v = Vector3.zero;
            for (int i = 0; i < 200; i++)
            {
                v = _motor.StepVelocity(v, new Vector2(0f, 0.5f), true, 0.02f);
            }

            Assert.That(v.z, Is.EqualTo(MaxSpeed * 0.5f).Within(Tolerance));
        }

        [Test]
        public void NoInput_SlowsDownWithDeceleration_AndStopsWithoutReversing()
        {
            Vector3 v = _motor.StepVelocity(new Vector3(0f, 0f, 8f), Vector2.zero, true, 0.1f);
            Assert.That(v.z, Is.EqualTo(7f).Within(Tolerance)); // 10 m/sn² × 0,1 sn

            for (int i = 0; i < 100; i++)
            {
                v = _motor.StepVelocity(v, Vector2.zero, true, 0.1f);
                Assert.That(v.z, Is.GreaterThanOrEqualTo(0f), "geri geri gitmemeli");
            }

            Assert.That(v.z, Is.EqualTo(0f).Within(Tolerance));
        }

        [Test]
        public void Airborne_AccelerationIsScaledByAirControl()
        {
            Vector3 v = _motor.StepVelocity(Vector3.zero, Vector2.up, isGrounded: false, deltaTime: 0.1f);

            Assert.That(v.z, Is.EqualTo(1f).Within(Tolerance)); // 20 × 0,5 × 0,1
        }

        [Test]
        public void VerticalVelocity_IsKept()
        {
            Vector3 v = _motor.StepVelocity(new Vector3(0f, -3f, 0f), Vector2.up, true, 0.1f);

            Assert.That(v.y, Is.EqualTo(-3f).Within(Tolerance));
        }

        [Test]
        public void ReversingDirection_UsesAccelerationTowardsNewTarget()
        {
            Vector3 v = _motor.StepVelocity(new Vector3(0f, 0f, 5f), Vector2.down, true, 0.1f);

            Assert.That(v.z, Is.EqualTo(3f).Within(Tolerance)); // hedef -10'a doğru 2 birim
        }

        [Test]
        public void Yaw_TurnsTowardsMoveDirection_LimitedByTurnSpeed()
        {
            float halfway = _motor.StepYaw(0f, Vector2.right, 0.5f); // hedef 90°, 90°/sn × 0,5 sn
            float arrived = _motor.StepYaw(0f, Vector2.right, 2f);

            Assert.That(halfway, Is.EqualTo(45f).Within(Tolerance));
            Assert.That(arrived, Is.EqualTo(90f).Within(Tolerance), "hedefi aşmamalı");
        }

        [Test]
        public void Yaw_TakesShortestWayAcrossZero()
        {
            // 350°'den 10°'ye: 20°'lik kısa yol (0° üzerinden), 340°'lik uzun yol değil.
            var towards10Degrees = new Vector2(Mathf.Sin(10f * Mathf.Deg2Rad), Mathf.Cos(10f * Mathf.Deg2Rad));

            float yaw = _motor.StepYaw(350f, towards10Degrees, 0.1f); // en fazla 9° döner

            Assert.That(Mathf.DeltaAngle(350f, yaw), Is.EqualTo(9f).Within(Tolerance));
        }

        [Test]
        public void Yaw_WithoutInput_StaysTheSame()
        {
            Assert.That(_motor.StepYaw(123f, Vector2.zero, 1f), Is.EqualTo(123f));
        }

        [Test]
        public void Constructor_WithoutSettings_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new CharacterMotor(null));
        }
    }
}
