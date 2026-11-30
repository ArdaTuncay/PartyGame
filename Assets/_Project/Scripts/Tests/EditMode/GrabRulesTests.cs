using Kaos.Player.Grab;
using NUnit.Framework;
using UnityEngine;

namespace Kaos.Tests.EditMode
{
    /// <summary>
    /// Tut-fırlat-sersemleme durum geçişlerini denetler (varsayılan ayarlar: sersem 1,2 sn, 8 basış, 2,5 sn tutma).
    /// </summary>
    public sealed class GrabRulesTests
    {
        private GrabThrowSettings _settings;
        private GrabRules _rules;

        [SetUp]
        public void Create()
        {
            _settings = ScriptableObject.CreateInstance<GrabThrowSettings>();
            _rules = new GrabRules(_settings);
        }

        [TearDown]
        public void Destroy()
        {
            Object.DestroyImmediate(_settings);
        }

        private static CharacterActionState S(CharacterAction action) => CharacterActionState.Of(action);

        [Test]
        public void Grab_TwoNormalCharacters_HolderHoldsTargetIsHeld()
        {
            var holder = CharacterActionState.Normal;
            var target = CharacterActionState.Normal;

            Assert.That(_rules.TryGrab(ref holder, ref target, out bool dropped), Is.True);
            Assert.That(holder.Action, Is.EqualTo(CharacterAction.Holding));
            Assert.That(target.Action, Is.EqualTo(CharacterAction.Held));
            Assert.That(dropped, Is.False);
        }

        [TestCase(CharacterAction.Holding)]
        [TestCase(CharacterAction.Held)]
        [TestCase(CharacterAction.Thrown)]
        [TestCase(CharacterAction.Stunned)]
        [TestCase(CharacterAction.Eliminated)]
        public void Grab_HolderNotFree_Fails(CharacterAction holderAction)
        {
            var holder = S(holderAction);
            var target = CharacterActionState.Normal;

            Assert.That(_rules.TryGrab(ref holder, ref target, out _), Is.False);
            Assert.That(target.Action, Is.EqualTo(CharacterAction.Normal), "hedef değişmemeli");
        }

        [TestCase(CharacterAction.Held)]
        [TestCase(CharacterAction.Thrown)]
        [TestCase(CharacterAction.Eliminated)]
        public void Grab_TargetNotGrabbable_Fails(CharacterAction targetAction)
        {
            var holder = CharacterActionState.Normal;
            var target = S(targetAction);

            Assert.That(_rules.TryGrab(ref holder, ref target, out _), Is.False);
            Assert.That(holder.Action, Is.EqualTo(CharacterAction.Normal));
        }

        [Test]
        public void Grab_StunnedTarget_Succeeds()
        {
            var holder = CharacterActionState.Normal;
            var target = S(CharacterAction.Stunned);

            Assert.That(_rules.TryGrab(ref holder, ref target, out _), Is.True);
        }

        [Test]
        public void Grab_TargetWhoIsHoldingSomeone_DropsThem()
        {
            var holder = CharacterActionState.Normal;
            var target = S(CharacterAction.Holding);

            Assert.That(_rules.TryGrab(ref holder, ref target, out bool dropped), Is.True);
            Assert.That(dropped, Is.True, "çağıran üçüncü kişiyi serbest bırakmalı");
        }

        [Test]
        public void Throw_HolderBecomesNormal_HeldFlies_ThenLandsStunned_ThenRecovers()
        {
            var holder = S(CharacterAction.Holding);
            var held = S(CharacterAction.Held);

            Assert.That(_rules.Throw(ref holder, ref held), Is.True);
            Assert.That(holder.Action, Is.EqualTo(CharacterAction.Normal));
            Assert.That(held.Action, Is.EqualTo(CharacterAction.Thrown));

            _rules.Land(ref held);
            Assert.That(held.Action, Is.EqualTo(CharacterAction.Stunned));

            _rules.Step(ref held, 1.1f);
            Assert.That(held.Action, Is.EqualTo(CharacterAction.Stunned), "1,1 sn < 1,2 sn");
            _rules.Step(ref held, 0.2f);
            Assert.That(held.Action, Is.EqualTo(CharacterAction.Normal));
        }

        [Test]
        public void Throw_WithoutHolding_Fails()
        {
            var holder = CharacterActionState.Normal;
            var other = CharacterActionState.Normal;

            Assert.That(_rules.Throw(ref holder, ref other), Is.False);
        }

        [Test]
        public void Escape_EightPresses_FreesHeldPlayer()
        {
            var holder = S(CharacterAction.Holding);
            var held = S(CharacterAction.Held);

            for (int i = 1; i < 8; i++)
            {
                Assert.That(_rules.RegisterEscapePress(ref held), Is.False, $"{i}. basış");
            }
            Assert.That(_rules.RegisterEscapePress(ref held), Is.True, "8. basış");

            _rules.Release(ref holder, ref held);
            Assert.That(holder.Action, Is.EqualTo(CharacterAction.Normal));
            Assert.That(held.Action, Is.EqualTo(CharacterAction.Normal));
        }

        [Test]
        public void Holding_TooLong_AsksForAutoRelease()
        {
            var holder = S(CharacterAction.Holding);

            Assert.That(_rules.Step(ref holder, 2.4f), Is.False);
            Assert.That(_rules.Step(ref holder, 0.1f), Is.True, "2,5 sn doldu");
        }

        [TestCase(CharacterAction.Normal, true)]
        [TestCase(CharacterAction.Holding, true)]
        [TestCase(CharacterAction.Held, false)]
        [TestCase(CharacterAction.Thrown, false)]
        [TestCase(CharacterAction.Stunned, false)]
        [TestCase(CharacterAction.Eliminated, false)]
        public void CanMove_OnlyWhenFree(CharacterAction action, bool expected)
        {
            Assert.That(GrabRules.CanMove(action), Is.EqualTo(expected));
        }

        [Test]
        public void Eliminated_CannotBeGrabbed()
        {
            var state = CharacterActionState.Normal;
            GrabRules.Eliminate(ref state);

            Assert.That(state.Action, Is.EqualTo(CharacterAction.Eliminated));
            Assert.That(GrabRules.CanBeGrabbed(state.Action), Is.False);
        }

        // ---------------- Uç durumlar (F03.3) ----------------

        [Test]
        public void MutualGrab_SameStep_FirstWins_SecondFails()
        {
            // Host oyuncuları sırayla işler: A önce B'yi tutar; aynı adımda B, A'yı tutmayı dener.
            CharacterActionState a = S(CharacterAction.Normal), b = S(CharacterAction.Normal);
            Assert.That(_rules.TryGrab(ref a, ref b, out _), Is.True);
            Assert.That(_rules.TryGrab(ref b, ref a, out _), Is.False, "Tutulan biri tutmaya başlayamaz");
            Assert.That(a.Action, Is.EqualTo(CharacterAction.Holding));
            Assert.That(b.Action, Is.EqualTo(CharacterAction.Held));
        }

        [Test]
        public void HolderEliminated_HeldIsFreed()
        {
            CharacterActionState holder = S(CharacterAction.Normal), held = S(CharacterAction.Normal);
            _rules.TryGrab(ref holder, ref held, out _);

            GrabRules.Eliminate(ref holder);
            _rules.Release(ref holder, ref held);

            Assert.That(holder.Action, Is.EqualTo(CharacterAction.Eliminated), "Elenen elenmiş kalır");
            Assert.That(held.Action, Is.EqualTo(CharacterAction.Normal), "Tutulan serbest kalır");
        }

        [Test]
        public void HeldEliminated_HolderHandsFree()
        {
            CharacterActionState holder = S(CharacterAction.Normal), held = S(CharacterAction.Normal);
            _rules.TryGrab(ref holder, ref held, out _);

            GrabRules.Eliminate(ref held);
            _rules.Release(ref holder, ref held);

            Assert.That(holder.Action, Is.EqualTo(CharacterAction.Normal));
            Assert.That(held.Action, Is.EqualTo(CharacterAction.Eliminated));
        }

        [Test]
        public void HeldPlayer_CannotBeStolen_ByThirdPlayer()
        {
            CharacterActionState a = S(CharacterAction.Normal), b = S(CharacterAction.Normal), c = S(CharacterAction.Normal);
            _rules.TryGrab(ref a, ref b, out _);
            Assert.That(_rules.TryGrab(ref c, ref b, out _), Is.False);
        }

        [Test]
        public void WallHit_RemovesVelocityIntoWall_KeepsSliding()
        {
            // Doğuya ve kuzeye uçuyor; doğudaki duvar x hızını tamamen kesti.
            var requested = new Vector3(10f, 0f, 4f);
            var actual = new Vector3(0f, 0f, 4f);
            Vector3 result = ThrowMath.RemoveBlocked(requested, requested, actual);
            Assert.That(result.x, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(result.z, Is.EqualTo(4f).Within(1e-4f));
        }

        [Test]
        public void NoObstacle_VelocityUnchanged()
        {
            var v = new Vector3(6f, 0f, -3f);
            Assert.That(ThrowMath.RemoveBlocked(v, v, v + new Vector3(0.1f, 0f, 0f)), Is.EqualTo(v));
        }

        [Test]
        public void WallHit_MovingAwayFromWall_Unchanged()
        {
            // Duvar doğuda; şimdiki hız zaten batıya (geri sekme gibi): dokunulmaz.
            var requested = new Vector3(8f, 0f, 0f);
            var actual = Vector3.zero;
            var current = new Vector3(-3f, 0f, 1f);
            Assert.That(ThrowMath.RemoveBlocked(current, requested, actual), Is.EqualTo(current));
        }
    }
}
