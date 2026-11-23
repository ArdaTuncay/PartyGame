using Kaos.Player;
using NUnit.Framework;
using UnityEngine;

namespace Kaos.Tests.EditMode
{
    /// <summary>
    /// Zıplama hesabını denetler: yükseklik, coyote time, jump buffer, çift zıplamanın engellenmesi ve yerçekimi.
    /// Sayılar kolay hesaplansın diye özel ayarlar: yükseklik 2 m, yerçekimi -20, süreler 0,1 sn, adım 0,02 sn.
    /// </summary>
    public sealed class CharacterJumpTests
    {
        private const float Dt = 0.02f;
        private const float Height = 2f;
        private const float Gravity = -20f;
        private const float Tolerance = 1e-4f;

        private CharacterMovementSettings _settings;
        private CharacterMotor _motor;
        private JumpState _state;

        [SetUp]
        public void CreateMotor()
        {
            _settings = ScriptableObject.CreateInstance<CharacterMovementSettings>();
            _settings.ConfigureJump(jumpHeight: Height, gravity: Gravity, coyoteTime: 0.1f,
                jumpBufferTime: 0.1f, groundIgnoreAfterJump: 0.1f);
            _motor = new CharacterMotor(_settings);
            _state = JumpState.Initial;
        }

        [TearDown]
        public void DestroySettings()
        {
            Object.DestroyImmediate(_settings);
        }

        /// <summary>Bir adım ilerletir; zıplandıysa true döner.</summary>
        private bool Step(ref float vy, bool grounded, bool pressed, float dt = Dt)
        {
            vy = _motor.StepVertical(vy, grounded, pressed, ref _state, dt, out bool jumped);
            return jumped;
        }

        [Test]
        public void JumpVelocity_MatchesConfiguredHeight()
        {
            float v = _motor.JumpVelocity;

            Assert.That(v * v / (2f * Mathf.Abs(Gravity)), Is.EqualTo(Height).Within(Tolerance)); // h = v² / 2g
        }

        [Test]
        public void Jump_SimulatedApex_IsConfiguredHeight()
        {
            float vy = 0f;
            Step(ref vy, grounded: true, pressed: false, dt: 0.001f);
            Assert.That(Step(ref vy, grounded: true, pressed: true, dt: 0.001f), Is.True);

            float y = 0f, apex = 0f;
            while (vy > 0f)
            {
                Step(ref vy, grounded: false, pressed: false, dt: 0.001f);
                y += vy * 0.001f;
                apex = Mathf.Max(apex, y);
            }

            Assert.That(apex, Is.EqualTo(Height).Within(0.02f));
        }

        [Test]
        public void Grounded_PressingJump_Jumps()
        {
            float vy = 0f;
            Step(ref vy, grounded: true, pressed: false);

            Assert.That(Step(ref vy, grounded: true, pressed: true), Is.True);
            Assert.That(vy, Is.EqualTo(_motor.JumpVelocity).Within(Tolerance));
        }

        [Test]
        public void CoyoteTime_JustAfterLeavingEdge_StillJumps()
        {
            float vy = 0f;
            Step(ref vy, grounded: true, pressed: false);
            Step(ref vy, grounded: false, pressed: false); // kenardan düştü: 0,02 sn
            Step(ref vy, grounded: false, pressed: false); // 0,04 sn

            Assert.That(Step(ref vy, grounded: false, pressed: true), Is.True, "0,06 sn < 0,1 sn coyote");
        }

        [Test]
        public void CoyoteTime_LongAfterLeavingEdge_DoesNotJump()
        {
            float vy = 0f;
            Step(ref vy, grounded: true, pressed: false);
            for (int i = 0; i < 10; i++) Step(ref vy, grounded: false, pressed: false); // 0,2 sn havada

            Assert.That(Step(ref vy, grounded: false, pressed: true), Is.False);
        }

        [Test]
        public void JumpBuffer_PressJustBeforeLanding_JumpsOnLanding()
        {
            float vy = -5f;
            Assert.That(Step(ref vy, grounded: false, pressed: true), Is.False, "havada basıldı");
            Step(ref vy, grounded: false, pressed: false);

            Assert.That(Step(ref vy, grounded: true, pressed: false), Is.True, "0,04 sn sonra yere değince zıplar");
        }

        [Test]
        public void JumpBuffer_PressTooEarly_IsForgotten()
        {
            float vy = -5f;
            Step(ref vy, grounded: false, pressed: true);
            for (int i = 0; i < 10; i++) Step(ref vy, grounded: false, pressed: false); // 0,2 sn sonra

            Assert.That(Step(ref vy, grounded: true, pressed: false), Is.False);
        }

        [Test]
        public void NoDoubleJump_WhileGroundSensorStillTouchesRightAfterJump()
        {
            float vy = 0f;
            Step(ref vy, grounded: true, pressed: false);
            Assert.That(Step(ref vy, grounded: true, pressed: true), Is.True);

            // Zıplamadan hemen sonra algılayıcı hâlâ "yerde" diyor ve oyuncu tekrar basıyor.
            Assert.That(Step(ref vy, grounded: true, pressed: true), Is.False);
            Assert.That(Step(ref vy, grounded: true, pressed: false), Is.False, "buffer'daki basış da tüketilmemeli");
        }

        [Test]
        public void NoDoubleJump_InMidAir()
        {
            float vy = 0f;
            Step(ref vy, grounded: true, pressed: false);
            Step(ref vy, grounded: true, pressed: true);
            for (int i = 0; i < 10; i++) Step(ref vy, grounded: false, pressed: false);

            Assert.That(Step(ref vy, grounded: false, pressed: true), Is.False);
        }

        [Test]
        public void Airborne_GravityIsApplied()
        {
            float vy = 0f;
            Step(ref vy, grounded: false, pressed: false);

            Assert.That(vy, Is.EqualTo(Gravity * Dt).Within(Tolerance)); // -20 × 0,02
        }

        [Test]
        public void Landing_StopsFalling()
        {
            float vy = -8f;
            Step(ref vy, grounded: true, pressed: false);

            Assert.That(vy, Is.EqualTo(0f));
        }
    }
}
