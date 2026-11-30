using System.Collections.Generic;
using Kaos.Training;
using NUnit.Framework;

namespace Kaos.Tests.EditMode
{
    /// <summary>Antrenman görevlerini denetler (F17.1).</summary>
    public sealed class TrainingProgressTests
    {
        [Test]
        public void StartsEmpty()
        {
            var progress = new TrainingProgress();
            Assert.That(progress.DoneCount, Is.EqualTo(0));
            Assert.That(progress.IsComplete, Is.False);
            for (int i = 0; i < TrainingProgress.TaskCount; i++)
            {
                Assert.That(progress.IsDone((TrainingTask)i), Is.False);
            }
        }

        private static void Walk(TrainingProgress progress, float meters)
        {
            // Gerçek karelerdeki gibi küçük adımlarla yürür (tek adım ışınlanma sınırını aşmaz).
            for (float walked = 0f; walked < meters; walked += 0.5f)
            {
                progress.ObserveMove(0.5f);
            }
        }

        [Test]
        public void Move_NeedsEnoughDistance_AndIgnoresTeleports()
        {
            var progress = new TrainingProgress();
            Walk(progress, TrainingProgress.MoveDistance - 0.5f);
            Assert.That(progress.IsDone(TrainingTask.Move), Is.False);

            progress.ObserveMove(TrainingProgress.TeleportLimit + 5f); // Işınlanma: sayılmaz.
            Assert.That(progress.IsDone(TrainingTask.Move), Is.False);
            progress.ObserveMove(-1f);
            Assert.That(progress.MovedMeters, Is.EqualTo(TrainingProgress.MoveDistance - 0.5f).Within(1e-4f));

            progress.ObserveMove(0.6f);
            Assert.That(progress.IsDone(TrainingTask.Move), Is.True);
        }

        [Test]
        public void EachTask_CompletesIndependently()
        {
            var progress = new TrainingProgress();
            progress.ObserveJump();
            Assert.That(progress.IsDone(TrainingTask.Jump), Is.True);
            Assert.That(progress.IsDone(TrainingTask.Grab), Is.False);

            progress.ObserveHolding();
            progress.ObserveThrow();
            progress.ObserveTargetHit();
            Assert.That(progress.DoneCount, Is.EqualTo(4));
            Assert.That(progress.IsComplete, Is.False);

            Walk(progress, TrainingProgress.MoveDistance);
            Assert.That(progress.IsComplete, Is.True);
        }

        [Test]
        public void TaskCompleted_FiresOncePerTask()
        {
            var progress = new TrainingProgress();
            var fired = new List<TrainingTask>();
            progress.TaskCompleted += fired.Add;

            progress.ObserveJump();
            progress.ObserveJump();
            progress.ObserveHolding();
            progress.ObserveHolding();

            Assert.That(fired, Is.EqualTo(new[] { TrainingTask.Jump, TrainingTask.Grab }));
        }

        [Test]
        public void AnyOrder_Works()
        {
            var progress = new TrainingProgress();
            progress.ObserveTargetHit();
            progress.ObserveThrow();
            progress.ObserveHolding();
            progress.ObserveJump();
            progress.ObserveMove(100f); // Tek karede 100 m: ışınlanma sayılır, hareket görevi bitmez.
            Assert.That(progress.IsComplete, Is.False);
            for (int i = 0; i < 3; i++)
            {
                progress.ObserveMove(2f);
            }

            Assert.That(progress.IsComplete, Is.True);
        }
    }
}
