using Kaos.Match;
using NUnit.Framework;
using UnityEngine;

namespace Kaos.Tests.EditMode
{
    /// <summary>C1 "Maçın anı" kayıt tamponu.</summary>
    public sealed class ReplayBufferTests
    {
        private static ReplayPose[] Pose(int id, float x) => new[] { new ReplayPose { PlayerId = id, Position = new Vector3(x, 0f, 0f), Rotation = Quaternion.identity } };

        [Test]
        public void Sample_InterpolatesBetweenFrames()
        {
            var buffer = new ReplayBuffer(5f);
            buffer.Add(0f, Pose(1, 0f));
            buffer.Add(1f, Pose(1, 10f));
            Assert.That(buffer.TrySample(0.5f, 1, out ReplayPose p), Is.True);
            Assert.That(p.Position.x, Is.EqualTo(5f).Within(0.001f));
            Assert.That(buffer.TrySample(0.5f, 2, out _), Is.False);
        }

        [Test]
        public void OldFramesAreDropped()
        {
            var buffer = new ReplayBuffer(2f);
            for (int i = 0; i <= 10; i++)
            {
                buffer.Add(i, Pose(1, i));
            }

            Assert.That(buffer.StartTime, Is.GreaterThanOrEqualTo(8f));
            Assert.That(buffer.EndTime, Is.EqualTo(10f));
        }

        [Test]
        public void Window_AroundMoment_ClampedToRecording()
        {
            var buffer = new ReplayBuffer(10f);
            for (int i = 0; i <= 10; i++)
            {
                buffer.Add(i, Pose(1, i));
            }

            (float start, float end) = buffer.Window(5f, 2f, 1f);
            Assert.That(start, Is.EqualTo(3f));
            Assert.That(end, Is.EqualTo(6f));
            (start, end) = buffer.Window(null, 2f, 1f);
            Assert.That(end, Is.EqualTo(10f), "An yoksa kaydın sonu");
            (start, _) = buffer.Window(0.5f, 2f, 1f);
            Assert.That(start, Is.EqualTo(0f));
        }

        [Test]
        public void PlayerMissingInOneFrame_UsesTheOther()
        {
            var buffer = new ReplayBuffer(5f);
            buffer.Add(0f, Pose(1, 0f));
            buffer.Add(1f, new ReplayPose[0]);
            Assert.That(buffer.TrySample(0.5f, 1, out ReplayPose p), Is.True);
            Assert.That(p.Position.x, Is.EqualTo(0f));
            Assert.That(buffer.TrySample(1.5f, 1, out _), Is.False, "Kayıttan çıkan (elenen) oyuncu sonda görünmez");
        }
    }
}
