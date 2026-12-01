using Kaos.Player;
using Kaos.Player.Grab;
using NUnit.Framework;
using UnityEngine;

namespace Kaos.Tests.EditMode
{
    /// <summary>Karakter animasyon durumu seçimini denetler (F11.5).</summary>
    public sealed class CharacterAnimationRulesTests
    {
        [TestCase(CharacterAction.Normal, true, CharacterAnimState.Locomotion)]
        [TestCase(CharacterAction.Normal, false, CharacterAnimState.Airborne)]
        [TestCase(CharacterAction.Holding, true, CharacterAnimState.Locomotion)]
        [TestCase(CharacterAction.Holding, false, CharacterAnimState.Airborne)]
        [TestCase(CharacterAction.Held, true, CharacterAnimState.Held)]
        [TestCase(CharacterAction.Held, false, CharacterAnimState.Held)]
        [TestCase(CharacterAction.Thrown, false, CharacterAnimState.Thrown)]
        [TestCase(CharacterAction.Thrown, true, CharacterAnimState.Thrown)]
        [TestCase(CharacterAction.Stunned, true, CharacterAnimState.Stunned)]
        public void StateFor_ActionBeatsMovement(CharacterAction action, bool grounded, CharacterAnimState expected)
        {
            Assert.That(CharacterAnimationRules.StateFor(action, grounded), Is.EqualTo(expected));
        }

        [Test]
        public void SpeedParam_UsesOnlyHorizontalSpeed_Clamped()
        {
            Assert.That(CharacterAnimationRules.SpeedParam(new Vector3(3f, 20f, 4f), 10f), Is.EqualTo(0.5f).Within(1e-4f));
            Assert.That(CharacterAnimationRules.SpeedParam(new Vector3(30f, 0f, 0f), 10f), Is.EqualTo(1f));
            Assert.That(CharacterAnimationRules.SpeedParam(Vector3.zero, 10f), Is.EqualTo(0f));
            Assert.That(CharacterAnimationRules.SpeedParam(new Vector3(5f, 0f, 0f), 0f), Is.EqualTo(0f), "hız sınırı 0 ise bölme hatası olmaz");
        }

        [Test]
        public void ThrowRelease_OnlyFromHoldingToNormal()
        {
            Assert.That(CharacterAnimationRules.IsThrowRelease(CharacterAction.Holding, CharacterAction.Normal), Is.True);
            Assert.That(CharacterAnimationRules.IsThrowRelease(CharacterAction.Holding, CharacterAction.Held), Is.False, "tutulunca elindekini bırakır, fırlatmaz");
            Assert.That(CharacterAnimationRules.IsThrowRelease(CharacterAction.Normal, CharacterAction.Normal), Is.False);
            Assert.That(CharacterAnimationRules.IsThrowRelease(CharacterAction.Stunned, CharacterAction.Normal), Is.False);
        }

        [Test]
        public void Celebrate_OnlyWhenGroundedAndFree_ArmsOnlyWhileHolding()
        {
            Assert.That(CharacterAnimationRules.StateFor(CharacterAction.Normal, true, true), Is.EqualTo(CharacterAnimState.Celebrate));
            Assert.That(CharacterAnimationRules.StateFor(CharacterAction.Normal, false, true), Is.EqualTo(CharacterAnimState.Airborne));
            Assert.That(CharacterAnimationRules.StateFor(CharacterAction.Held, true, true), Is.EqualTo(CharacterAnimState.Held));
            Assert.That(CharacterAnimationRules.StateFor(CharacterAction.Holding, true, true), Is.EqualTo(CharacterAnimState.Locomotion));
            Assert.That(CharacterAnimationRules.ArmsWeight(CharacterAction.Holding), Is.EqualTo(1f));
            Assert.That(CharacterAnimationRules.ArmsWeight(CharacterAction.Normal), Is.EqualTo(0f));
            Assert.That(CharacterAnimationRules.StateFor(CharacterAction.Normal, true, false, 1), Is.EqualTo(CharacterAnimState.Wave));
            Assert.That(CharacterAnimationRules.StateFor(CharacterAction.Normal, true, false, 2), Is.EqualTo(CharacterAnimState.Celebrate));
            Assert.That(CharacterAnimationRules.StateFor(CharacterAction.Held, true, false, 1), Is.EqualTo(CharacterAnimState.Held));
            Assert.That(CharacterAnimationRules.StateFor(CharacterAction.Normal, false, false, 1), Is.EqualTo(CharacterAnimState.Airborne));
        }
    }
}
