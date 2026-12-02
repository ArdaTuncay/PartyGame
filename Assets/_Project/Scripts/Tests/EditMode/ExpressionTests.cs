using Kaos.Player;
using Kaos.Player.Grab;
using Kaos.Progress;
using Kaos.UI;
using NUnit.Framework;
using UnityEngine;

namespace Kaos.Tests.EditMode
{
    /// <summary>Geliştirme paketi 4. grup: emote'lar, emote çarkı, rozet/unvan ve zafer pozu.</summary>
    public sealed class ExpressionTests
    {
        [Test]
        public void Emotes_MapToAnimationStates_OnlyWhenFreeAndGrounded()
        {
            Assert.That(CharacterAnimationRules.StateFor(CharacterAction.Normal, true, false, 3), Is.EqualTo(CharacterAnimState.PushUps));
            Assert.That(CharacterAnimationRules.StateFor(CharacterAction.Normal, true, false, 4), Is.EqualTo(CharacterAnimState.SitFloor));
            Assert.That(CharacterAnimationRules.StateFor(CharacterAction.Normal, true, false, 5), Is.EqualTo(CharacterAnimState.LieDown));
            Assert.That(CharacterAnimationRules.StateFor(CharacterAction.Normal, true, false, 6), Is.EqualTo(CharacterAnimState.SitUps));
            Assert.That(CharacterAnimationRules.StateFor(CharacterAction.Held, true, false, 3), Is.Not.EqualTo(CharacterAnimState.PushUps));
            Assert.That(CharacterAnimationRules.StateFor(CharacterAction.Normal, false, false, 3), Is.EqualTo(CharacterAnimState.Airborne));
        }

        [Test]
        public void EmoteWheel_DirectionPicksSlotClockwiseFromTop()
        {
            Assert.That(EmoteWheel.SlotOf(Vector2.up), Is.EqualTo(0));
            Assert.That(EmoteWheel.SlotOf(new Vector2(1f, 0.6f)), Is.EqualTo(1));
            Assert.That(EmoteWheel.SlotOf(Vector2.down), Is.EqualTo(3));
            Assert.That(EmoteWheel.SlotOf(new Vector2(-1f, 0.6f)), Is.EqualTo(5));
        }

        [Test]
        public void Badges_UnlockFromStats_TitleCyclesUnlockedOnly()
        {
            var p = new ProfileData();
            Assert.That(Badges.TitleIndex(p), Is.Zero);
            p.matchesWon = 1;
            Badges.CycleTitle(p);
            Assert.That(p.title, Is.EqualTo("first_win"));
            Assert.That(Badges.TitleIndex(p), Is.EqualTo(1));
            Badges.CycleTitle(p);
            Assert.That(p.title, Is.Empty, "Son seçenek unvansız");

            p.title = "legend"; // Açılmamış unvan seçilemez sayılır.
            Assert.That(Badges.TitleIndex(p), Is.Zero);
        }

        [Test]
        public void Extras_PackRoundTrip()
        {
            int packed = Badges.PackExtras(3, 7);
            (int pose, int title) = Badges.UnpackExtras(packed);
            Assert.That(pose, Is.EqualTo(3));
            Assert.That(title, Is.EqualTo(7));
        }
    }
}
