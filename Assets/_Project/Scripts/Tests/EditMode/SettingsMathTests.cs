using Kaos.Settings;
using NUnit.Framework;

namespace Kaos.Tests.EditMode
{
    /// <summary>Ayar düğmelerinin "sıradaki değer" hesapları (F10.4).</summary>
    public sealed class SettingsMathTests
    {
        [TestCase(0f, 0.1f)]
        [TestCase(0.5f, 0.6f)]
        [TestCase(0.95f, 1f)]
        [TestCase(1f, 0f)]
        public void NextVolume_StepsByTenPercent_AndWrapsToZero(float from, float expected)
        {
            Assert.That(SettingsMath.NextVolume(from), Is.EqualTo(expected).Within(0.0001f));
        }

        [Test]
        public void NextVolume_TenClicksFromZero_ReachFullThenZero()
        {
            float v = 0f;
            for (int i = 0; i < 10; i++)
            {
                v = SettingsMath.NextVolume(v);
            }

            Assert.That(v, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(SettingsMath.NextVolume(v), Is.EqualTo(0f));
        }

        [TestCase(0.7f, 70)]
        [TestCase(1f, 100)]
        [TestCase(-1f, 0)]
        public void ToPercent_RoundsAndClamps(float volume, int expected)
        {
            Assert.That(SettingsMath.ToPercent(volume), Is.EqualTo(expected));
        }

        [TestCase(0, 3, 1)]
        [TestCase(2, 3, 0)]
        [TestCase(0, 0, 0)]
        public void NextIndex_WrapsAround(int current, int count, int expected)
        {
            Assert.That(SettingsMath.NextIndex(current, count), Is.EqualTo(expected));
        }

        [Test]
        public void DistinctResolutions_RemovesDuplicates_AndSorts()
        {
            var list = SettingsMath.DistinctResolutions(new[] { (1920, 1080), (1280, 720), (1920, 1080), (1280, 1024) });
            Assert.That(list, Is.EqualTo(new[] { (1280, 720), (1280, 1024), (1920, 1080) }));
        }

        [Test]
        public void IndexOfResolution_FindsMatch_OrFallsBackToLargest()
        {
            var list = SettingsMath.DistinctResolutions(new[] { (1280, 720), (1920, 1080) });
            Assert.That(SettingsMath.IndexOfResolution(list, 1280, 720), Is.EqualTo(0));
            Assert.That(SettingsMath.IndexOfResolution(list, 800, 600), Is.EqualTo(1));
        }
    }
}
