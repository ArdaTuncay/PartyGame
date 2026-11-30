using System;
using Kaos.Minigames.ItisRingi;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kaos.Tests.EditMode
{
    /// <summary>
    /// İtiş Ringi küçülme takvimini denetler (F05 Adım 2). Varsayılanlar: yarıçap 8 → 2,5, 3 halka,
    /// ilk düşüş 20. sn, sonra 15 sn arayla (20, 35, 50), 1,5 sn uyarı.
    /// </summary>
    public sealed class RingShrinkScheduleTests
    {
        private ItisRingiSettings _settings;
        private RingShrinkSchedule _schedule;

        [SetUp]
        public void Create()
        {
            _settings = ScriptableObject.CreateInstance<ItisRingiSettings>();
            _schedule = new RingShrinkSchedule(_settings);
        }

        [TearDown]
        public void Destroy()
        {
            Object.DestroyImmediate(_settings);
        }

        [Test]
        public void Rings_SplitPlatformEvenly_OutsideIn()
        {
            Assert.That(_schedule.OuterRadius(0), Is.EqualTo(8f).Within(1e-4f));
            Assert.That(_schedule.InnerRadius(0), Is.EqualTo(_schedule.OuterRadius(1)).Within(1e-4f), "halkalar arasında boşluk yok");
            Assert.That(_schedule.InnerRadius(2), Is.EqualTo(2.5f).Within(1e-4f), "son halkanın içi ortadaki daire");
        }

        [TestCase(0f, 0)]
        [TestCase(19.9f, 0)]
        [TestCase(20f, 1)]
        [TestCase(34.9f, 1)]
        [TestCase(35f, 2)]
        [TestCase(50f, 3)]
        [TestCase(500f, 3)]
        public void FallenCount_FollowsTimeline(float elapsed, int expected)
        {
            Assert.That(_schedule.FallenCount(elapsed), Is.EqualTo(expected));
        }

        [Test]
        public void StandingRadius_ShrinksToMinimum_NeverBelow()
        {
            Assert.That(_schedule.StandingRadius(0f), Is.EqualTo(8f).Within(1e-4f));
            Assert.That(_schedule.StandingRadius(21f), Is.EqualTo(_schedule.InnerRadius(0)).Within(1e-4f));
            Assert.That(_schedule.StandingRadius(999f), Is.EqualTo(2.5f).Within(1e-4f), "en küçük çap 5 m");
        }

        [TestCase(18.4f, -1)]
        [TestCase(18.5f, 0)]
        [TestCase(19.99f, 0)]
        [TestCase(20f, -1)]
        [TestCase(33.6f, 1)]
        [TestCase(49f, 2)]
        [TestCase(60f, -1)]
        public void WarningRing_StartsOneAndHalfSecondsBeforeFall(float elapsed, int expected)
        {
            Assert.That(_schedule.WarningRing(elapsed), Is.EqualTo(expected));
        }

        [Test]
        public void SafeRadius_ExcludesTremblingRing()
        {
            Assert.That(_schedule.SafeRadius(10f), Is.EqualTo(8f).Within(1e-4f), "uyarı yokken tüm platform");
            Assert.That(_schedule.SafeRadius(19f), Is.EqualTo(_schedule.InnerRadius(0)).Within(1e-4f), "dış halka titriyor");
        }

        [Test]
        public void RingOutOfRange_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _schedule.FallTime(3));
            Assert.Throws<ArgumentOutOfRangeException>(() => _schedule.OuterRadius(-1));
        }

        [Test]
        public void AllRingsFall_BeforeDefaultTimeLimit()
        {
            Assert.That(_schedule.FallTime(_schedule.RingCount - 1), Is.LessThan(90f), "90 sn süre sınırından önce en küçük hale gelmeli");
        }
    }
}
