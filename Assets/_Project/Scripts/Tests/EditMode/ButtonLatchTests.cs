using Kaos.Player;
using NUnit.Framework;

namespace Kaos.Tests.EditMode
{
    /// <summary>
    /// Kısa basışların iki okuma arasında kaybolmadığını denetler.
    /// </summary>
    public sealed class ButtonLatchTests
    {
        [Test]
        public void ShortTapBetweenReads_IsReportedOnce()
        {
            var latch = new ButtonLatch();
            latch.RegisterPress();                       // basıldı...

            Assert.That(latch.Consume(isHeldNow: false), Is.True, "okumadan önce bırakılsa da sayılır");
            Assert.That(latch.Consume(isHeldNow: false), Is.False, "bir kez sayılır");
        }

        [Test]
        public void HeldButton_IsReportedEveryRead()
        {
            var latch = new ButtonLatch();

            Assert.That(latch.Consume(isHeldNow: true), Is.True);
            Assert.That(latch.Consume(isHeldNow: true), Is.True);
        }

        [Test]
        public void NoPress_IsNeverReported()
        {
            var latch = new ButtonLatch();

            Assert.That(latch.Consume(isHeldNow: false), Is.False);
        }
    }
}
