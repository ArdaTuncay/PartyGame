using Kaos.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Kaos.Tests.EditMode
{
    /// <summary>Arayüz cilası (F11.7): sahne geçişi kararması, krediler dosyası.</summary>
    public sealed class UiPolishTests
    {
        [Test]
        public void SceneFade_StartsDark_EndsClear()
        {
            Assert.That(SceneFader.AlphaAt(0f), Is.EqualTo(1f));
            Assert.That(SceneFader.AlphaAt(0.2f), Is.EqualTo(1f), "logo kısa bir an tam görünür");
            Assert.That(SceneFader.AlphaAt(0.55f), Is.InRange(0.01f, 0.99f));
            Assert.That(SceneFader.AlphaAt(5f), Is.EqualTo(0f));
            Assert.That(SceneFader.AlphaAt(0.45f), Is.GreaterThan(SceneFader.AlphaAt(0.65f)));
        }

        [Test]
        public void PopIn_GrowsAndFades_ReduceMotionOnlyFades()
        {
            Assert.That(UiPopIn.At(0f, false).Scale, Is.LessThan(1f));
            Assert.That(UiPopIn.At(0f, false).Alpha, Is.EqualTo(0f));
            Assert.That(UiPopIn.At(1f, false).Scale, Is.EqualTo(1f));
            Assert.That(UiPopIn.At(1f, false).Alpha, Is.EqualTo(1f));
            Assert.That(UiPopIn.At(0.05f, true).Scale, Is.EqualTo(1f));

            Assert.That(RowCard.StripColor(1), Is.EqualTo(RowCard.Gold));
            Assert.That(RowCard.StripColor(3), Is.EqualTo(RowCard.Bronze));
            Assert.That(RowCard.StripColor(4), Is.Not.EqualTo(RowCard.Gold));

            // Sığdırma: büyük panel küçülür, küçük panel 1'de kalır.
            Assert.That(UiPopIn.FitScale(new Vector2(960f, 1232f), new Vector2(2013f, 1030f), 24f), Is.EqualTo((1030f - 48f) / 1232f).Within(0.001f));
            Assert.That(UiPopIn.FitScale(new Vector2(400f, 300f), new Vector2(1920f, 1080f), 24f), Is.EqualTo(1f));
        }

        [Test]
        public void EliminationFlight_RisesShrinks_CalmOnlyShrinks()
        {
            Assert.That(Kaos.Effects.EliminationFlight.At(0.4f, false).Rise, Is.GreaterThan(0.5f));
            Assert.That(Kaos.Effects.EliminationFlight.At(0.8f, false).Scale, Is.EqualTo(0f));
            Assert.That(Kaos.Effects.EliminationFlight.At(0.4f, true).Rise, Is.EqualTo(0f));
        }

        [Test]
        public void TurkishCaps_OnlyInTurkish_DotsLowercaseI()
        {
            Assert.That(TurkishCaps.Fix("İtiş Ringi", true), Is.EqualTo("İtİş Rİngİ"));
            Assert.That(TurkishCaps.Fix("Hızlı Oyun", true), Is.EqualTo("Hızlı Oyun"));
            Assert.That(TurkishCaps.Fix("Quick Play is fun", false), Is.EqualTo("Quick Play is fun"));
            Assert.That(TurkishCaps.Fix(null, true), Is.Null);
        }

        [Test]
        public void Credits_ListEveryThirdPartySource()
        {
            var credits = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Resources/Credits.txt");
            Assert.That(credits, Is.Not.Null);
            foreach (string name in new[] { "Kay Lousberg", "Kenney", "Cleyton Kauffman", "MintoDog", "TAD", "Zane Little", "TinyWorlds", "Nunito", "Material Icons" })
            {
                Assert.That(credits.text, Does.Contain(name), name);
            }
        }
    }
}
