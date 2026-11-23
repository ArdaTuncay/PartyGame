using Kaos.Player;
using NUnit.Framework;
using UnityEngine;

namespace Kaos.Tests.EditMode
{
    /// <summary>
    /// Ham girdinin kameraya göre dünya yönüne doğru çevrildiğini ve tuş geçişlerinin doğru algılandığını denetler.
    /// </summary>
    public sealed class InputFrameBuilderTests
    {
        private const float Tolerance = 1e-4f;

        private static void AssertMove(InputFrame frame, float x, float y)
        {
            Assert.That(frame.Move.x, Is.EqualTo(x).Within(Tolerance), "Move.x");
            Assert.That(frame.Move.y, Is.EqualTo(y).Within(Tolerance), "Move.y");
        }

        [Test]
        public void CameraFacingWorldForward_KeepsDirections()
        {
            AssertMove(InputFrameBuilder.Build(Vector2.up, 0f, false, false), 0f, 1f);    // W -> dünya +Z
            AssertMove(InputFrameBuilder.Build(Vector2.right, 0f, false, false), 1f, 0f);  // D -> dünya +X
        }

        [Test]
        public void CameraTurned90Degrees_ScreenUpBecomesWorldRight()
        {
            // Kamera dünya +X yönüne bakıyorsa "ekranın yukarısı" dünya +X'tir.
            AssertMove(InputFrameBuilder.Build(Vector2.up, 90f, false, false), 1f, 0f);
            AssertMove(InputFrameBuilder.Build(Vector2.right, 90f, false, false), 0f, -1f);
        }

        [Test]
        public void CameraTurned180Degrees_ScreenUpBecomesWorldBack()
        {
            AssertMove(InputFrameBuilder.Build(Vector2.up, 180f, false, false), 0f, -1f);
        }

        [Test]
        public void MoveLongerThanOne_IsClampedToOne()
        {
            InputFrame frame = InputFrameBuilder.Build(new Vector2(1f, 1f), 0f, false, false);

            Assert.That(frame.Move.magnitude, Is.EqualTo(1f).Within(Tolerance));
        }

        [Test]
        public void HalfStick_KeepsHalfLength()
        {
            InputFrame frame = InputFrameBuilder.Build(new Vector2(0f, 0.5f), 45f, false, false);

            Assert.That(frame.Move.magnitude, Is.EqualTo(0.5f).Within(Tolerance));
        }

        [Test]
        public void NoInput_GivesZeroMove()
        {
            AssertMove(InputFrameBuilder.Build(Vector2.zero, 37f, false, false), 0f, 0f);
        }

        [Test]
        public void Buttons_ArePassedThrough()
        {
            InputFrame frame = InputFrameBuilder.Build(Vector2.zero, 0f, jumpHeld: true, grabHeld: false);

            Assert.That(frame.JumpHeld, Is.True);
            Assert.That(frame.GrabHeld, Is.False);
        }

        [Test]
        public void PressedAndReleased_AreDetectedAgainstPreviousFrame()
        {
            var released = new InputFrame();
            var held = new InputFrame { JumpHeld = true, GrabHeld = true };

            Assert.That(held.JumpPressed(released), Is.True, "yeni basış");
            Assert.That(held.JumpPressed(held), Is.False, "basılı tutmak yeni basış değildir");
            Assert.That(held.GrabPressed(released), Is.True);
            Assert.That(released.GrabReleased(held), Is.True, "bırakma");
            Assert.That(released.GrabReleased(released), Is.False);
        }
    }
}
