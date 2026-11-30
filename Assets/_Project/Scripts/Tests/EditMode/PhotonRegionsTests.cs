using System.Linq;
using Kaos.Settings;
using NUnit.Framework;

namespace Kaos.Tests.EditMode
{
    /// <summary>Hızlı oyun bölgesi seçimini denetler (F19.1).</summary>
    public sealed class PhotonRegionsTests
    {
        [Test]
        public void Codes_StartWithAuto_AreUnique_AndLowercase()
        {
            Assert.That(PhotonRegions.Codes[0], Is.EqualTo(PhotonRegions.Auto));
            Assert.That(PhotonRegions.Codes.Distinct().Count(), Is.EqualTo(PhotonRegions.Codes.Length));
            Assert.That(PhotonRegions.Codes.Skip(1), Is.All.Matches<string>(c => c == c.ToLowerInvariant() && c.Length >= 2));
        }

        [Test]
        public void Next_CyclesThroughEveryRegion_AndWraps()
        {
            string code = PhotonRegions.Auto;
            var seen = new System.Collections.Generic.List<string>();
            for (int i = 0; i < PhotonRegions.Codes.Length; i++)
            {
                seen.Add(code);
                code = PhotonRegions.Next(code);
            }

            Assert.That(code, Is.EqualTo(PhotonRegions.Auto), "tam tur sonunda başa döner");
            Assert.That(seen, Is.EquivalentTo(PhotonRegions.Codes));
        }

        [Test]
        public void Next_UnknownOrNull_GoesToTheSecondEntry_NotACrash()
        {
            // Bilinmeyen kod "otomatik" gibi davranır; sıradaki ilk gerçek bölge gelir.
            Assert.That(PhotonRegions.Next("xx"), Is.EqualTo(PhotonRegions.Codes[0]));
            Assert.That(PhotonRegions.Next(null), Is.EqualTo(PhotonRegions.Codes[1]));
        }

        [Test]
        public void Sanitize_KeepsKnownCodes_AndFallsBackToAuto()
        {
            Assert.That(PhotonRegions.Sanitize("tr"), Is.EqualTo("tr"));
            Assert.That(PhotonRegions.Sanitize("atlantis"), Is.EqualTo(PhotonRegions.Auto));
            Assert.That(PhotonRegions.Sanitize(null), Is.EqualTo(PhotonRegions.Auto));
        }

        [Test]
        public void NameKey_PerRegion()
        {
            Assert.That(PhotonRegions.NameKey(""), Is.EqualTo("settings.region_auto"));
            Assert.That(PhotonRegions.NameKey("eu"), Is.EqualTo("settings.region_eu"));
        }

        [Test]
        public void SettingsData_BrokenRegion_IsCorrectedOnSanitize()
        {
            var data = new SettingsData { quickPlayRegion = "mars" };
            data.Sanitize();
            Assert.That(data.quickPlayRegion, Is.EqualTo(PhotonRegions.Auto));
        }
    }
}
