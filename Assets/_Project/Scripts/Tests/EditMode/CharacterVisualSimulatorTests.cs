using Kaos.Player;
using NUnit.Framework;
using UnityEngine;

namespace Kaos.Tests.EditMode
{
    /// <summary>
    /// Görsel esneme, basılma, eğilme, adım sıçraması ve nefes alma hesabını denetler (varsayılan ayarlarla).
    /// </summary>
    public sealed class CharacterVisualSimulatorTests
    {
        private const float Dt = 0.02f;
        private const float MaxSpeed = 7f;

        private CharacterVisualSimulator _sim;
        private CharacterVisualTuning _tuning;

        [SetUp]
        public void Create()
        {
            _sim = new CharacterVisualSimulator();
            _tuning = CharacterVisualTuning.Default;
        }

        private VisualPose Run(float seconds, Vector3 velocity, bool grounded)
        {
            VisualPose pose = default;
            int steps = Mathf.Max(1, Mathf.RoundToInt(seconds / Dt));
            for (int i = 0; i < steps; i++)
            {
                pose = _sim.Step(Dt, velocity, grounded, MaxSpeed, _tuning);
            }
            return pose;
        }

        private static float Volume(Vector3 s) => s.x * s.y * s.z;

        [Test]
        public void RisingFast_StretchesUp_AndKeepsVolume()
        {
            VisualPose pose = Run(Dt, new Vector3(0f, 10f, 0f), grounded: false);

            Assert.That(pose.Scale.y, Is.EqualTo(_tuning.airStretch).Within(1e-4f));
            Assert.That(pose.Scale.x, Is.LessThan(1f), "uzarken incelmeli");
            Assert.That(Volume(pose.Scale), Is.EqualTo(1f).Within(1e-4f));
        }

        [Test]
        public void StandingStill_HasNoStretch()
        {
            VisualPose pose = Run(0.5f, Vector3.zero, grounded: true);

            Assert.That(pose.Scale.x, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(pose.Scale.y, Is.EqualTo(1f).Within(1e-4f));
        }

        [Test]
        public void HardLanding_SquashesFully_ThenRecovers()
        {
            Run(0.2f, new Vector3(0f, -12f, 0f), grounded: false);

            VisualPose landed = _sim.Step(Dt, Vector3.zero, true, MaxSpeed, _tuning);
            Assert.That(landed.Scale.y, Is.EqualTo(_tuning.landSquash).Within(1e-3f), "iniş anında en basık");
            Assert.That(landed.Scale.x, Is.GreaterThan(1f), "basılırken genişlemeli");
            Assert.That(Volume(landed.Scale), Is.EqualTo(1f).Within(1e-4f));

            VisualPose later = Run(0.3f, Vector3.zero, grounded: true);
            Assert.That(later.Scale.y, Is.EqualTo(1f).Within(1e-4f), "kısa sürede normale dönmeli");
        }

        [Test]
        public void SoftLanding_SquashesLess()
        {
            Run(0.2f, new Vector3(0f, -3f, 0f), grounded: false);

            VisualPose landed = _sim.Step(Dt, Vector3.zero, true, MaxSpeed, _tuning);

            float expected = 1f - (1f - _tuning.landSquash) * (3f / _tuning.hardLandingSpeed);
            Assert.That(landed.Scale.y, Is.EqualTo(expected).Within(1e-3f));
        }

        [Test]
        public void Running_LeansForward_AndStoppingStandsUpright()
        {
            VisualPose running = Run(1f, new Vector3(0f, 0f, MaxSpeed), grounded: true);
            Assert.That(running.LeanPitch, Is.EqualTo(_tuning.maxLean).Within(0.1f));

            VisualPose stopped = Run(1f, Vector3.zero, grounded: true);
            Assert.That(stopped.LeanPitch, Is.EqualTo(0f).Within(0.1f));
        }

        [Test]
        public void Running_BobsWithSteps()
        {
            float highest = 0f;
            for (int i = 0; i < 50; i++)
            {
                highest = Mathf.Max(highest, _sim.Step(Dt, new Vector3(MaxSpeed, 0f, 0f), true, MaxSpeed, _tuning).BobOffset);
            }

            Assert.That(highest, Is.GreaterThan(_tuning.bobAmplitude * 0.8f));
        }

        [Test]
        public void StandingStill_NeverFreezes()
        {
            // "Settle, never freeze": dururken de nefes alır gibi hafifçe hareket eder.
            float first = Run(0.5f, Vector3.zero, grounded: true).BobOffset;  // nefesin tepesi
            float second = Run(0.5f, Vector3.zero, grounded: true).BobOffset; // nefesin ortası

            Assert.That(Mathf.Abs(first - second), Is.GreaterThan(_tuning.breatheAmplitude * 0.5f));
        }
    }
}
