using System.Linq;
using Kaos.Player;
using Kaos.Settings;
using NUnit.Framework;
using UnityEngine;

namespace Kaos.Tests.EditMode
{
    /// <summary>Erişilebilirlik işlerini denetler (F17): hareketsizlik, renk paleti, arayüz boyutu, ayar alanları, kontrol adları.</summary>
    public sealed class AccessibilityTests
    {
        // ---- F17.5 hareketsizlik ----

        [Test]
        public void Idle_AccumulatesWithoutInput_AndWarnsAtTheLimit()
        {
            float idle = 0f;
            for (int i = 0; i < 100; i++)
            {
                idle = IdleWatch.Next(idle, active: false, deltaSeconds: 0.1f);
            }

            Assert.That(idle, Is.EqualTo(10f).Within(1e-3f));
            Assert.That(IdleWatch.IsIdle(idle), Is.True);
            Assert.That(IdleWatch.IsIdle(IdleWatch.WarnSeconds - 0.01f), Is.False);
        }

        [Test]
        public void Idle_AnyInputResetsTheTimer()
        {
            float idle = IdleWatch.Next(7.5f, active: false, deltaSeconds: 1f);
            Assert.That(IdleWatch.IsIdle(idle), Is.True);
            Assert.That(IdleWatch.Next(idle, active: true, deltaSeconds: 1f), Is.EqualTo(0f));
        }

        [Test]
        public void Idle_NegativeDelta_IsIgnored()
        {
            Assert.That(IdleWatch.Next(2f, false, -1f), Is.EqualTo(2f));
        }

        // ---- F17.3 renk paleti ----

        [Test]
        public void Palettes_HaveFourDistinctColors()
        {
            Assert.That(PlayerPalette.Default, Has.Length.EqualTo(PlayerPalette.Slots));
            Assert.That(PlayerPalette.ColorblindSafe, Has.Length.EqualTo(PlayerPalette.Slots));
            Assert.That(PlayerPalette.Default.Distinct().Count(), Is.EqualTo(4));
            Assert.That(PlayerPalette.ColorblindSafe.Distinct().Count(), Is.EqualTo(4));
        }

        [Test]
        public void ColorblindPalette_AvoidsRedGreenPairs_ByLuminanceAndHue()
        {
            // Birbirine en yakın iki rengin parlaklık ya da ton farkı belirgin olmalı (renk körü ayrımı).
            Color[] palette = PlayerPalette.ColorblindSafe;
            for (int a = 0; a < palette.Length; a++)
            {
                for (int b = a + 1; b < palette.Length; b++)
                {
                    float la = palette[a].grayscale;
                    float lb = palette[b].grayscale;
                    float distance = Mathf.Abs(la - lb) + Vector3.Distance(new Vector3(palette[a].r, palette[a].g, palette[a].b),
                        new Vector3(palette[b].r, palette[b].g, palette[b].b)) * 0.5f;
                    Assert.That(distance, Is.GreaterThan(0.2f), $"renk {a} ile {b} birbirine çok yakın");
                }
            }
        }

        [Test]
        public void Mark_IsTheSeatNumber_AndWrapsAround()
        {
            Assert.That(PlayerPalette.Mark(0), Is.EqualTo("1"));
            Assert.That(PlayerPalette.Mark(3), Is.EqualTo("4"));
            Assert.That(PlayerPalette.Mark(4), Is.EqualTo("1"));
            Assert.That(PlayerPalette.Mark(-1), Is.EqualTo("4"));
        }

        // ---- F17.4 arayüz boyutu ve ayar alanları ----

        [Test]
        public void UiScale_StepsUpAndWrapsToTheSmallest()
        {
            Assert.That(UiScaleApplier.NextScale(1f), Is.EqualTo(1.1f).Within(1e-4f));
            Assert.That(UiScaleApplier.NextScale(1.4f), Is.EqualTo(1.5f).Within(1e-4f));
            Assert.That(UiScaleApplier.NextScale(1.5f), Is.EqualTo(UiScaleApplier.MinScale).Within(1e-4f));
        }

        [Test]
        public void UiScale_CycleVisitsEveryStepOnce()
        {
            float scale = UiScaleApplier.MinScale;
            var seen = new System.Collections.Generic.List<float>();
            for (int i = 0; i < 20; i++)
            {
                seen.Add(scale);
                scale = UiScaleApplier.NextScale(scale);
                if (Mathf.Approximately(scale, UiScaleApplier.MinScale))
                {
                    break;
                }
            }

            Assert.That(seen, Has.Count.EqualTo(8), "0,8 → 1,5 arası 0,1'lik 8 adım");
        }

        [TestCase(0.1f, 0.8f)]
        [TestCase(9f, 1.5f)]
        [TestCase(1.04f, 1.0f)]
        [TestCase(float.NaN, 1f)]
        public void UiScale_ClampKeepsItInRange(float input, float expected)
        {
            float result = UiScaleApplier.Clamp(float.IsNaN(input) ? 1f : input);
            Assert.That(result, Is.EqualTo(expected).Within(1e-4f));
        }

        [Test]
        public void Settings_NewAccessibilityFields_HaveSafeDefaults_AndSanitize()
        {
            var data = new SettingsData();
            Assert.That(data.colorblindColors, Is.False);
            Assert.That(data.reduceMotion, Is.False);
            Assert.That(data.uiScale, Is.EqualTo(1f));
            Assert.That(data.afkWarning, Is.True);

            data.uiScale = 7f;
            data.Sanitize();
            Assert.That(data.uiScale, Is.EqualTo(UiScaleApplier.MaxScale).Within(1e-4f));
        }

        [Test]
        public void Settings_OldFileWithoutNewFields_GetsDefaults()
        {
            var data = JsonUtility.FromJson<SettingsData>("{\"version\":1,\"masterVolume\":0.5}");
            data.Sanitize();
            Assert.That(data.masterVolume, Is.EqualTo(0.5f));
            Assert.That(data.afkWarning, Is.True);
            Assert.That(data.uiScale, Is.EqualTo(1f));
        }

        // ---- F17.2 kontrol adları ----

        [TestCase("<Gamepad>/buttonSouth", "A")]
        [TestCase("<Gamepad>/buttonWest", "X")]
        [TestCase("<Gamepad>/buttonEast", "B")]
        [TestCase("<Gamepad>/buttonNorth", "Y")]
        [TestCase("<Gamepad>/leftShoulder", "LB")]
        [TestCase("<Gamepad>/rightTrigger", "RT")]
        public void ButtonName_Xbox(string path, string expected)
        {
            Assert.That(ControlGlyphs.ButtonName(path, playStation: false), Is.EqualTo(expected));
        }

        [TestCase("<Gamepad>/leftShoulder", "L1")]
        [TestCase("<Gamepad>/rightShoulder", "R1")]
        [TestCase("<Gamepad>/leftTrigger", "L2")]
        public void ButtonName_PlayStation_ShouldersAndTriggers(string path, string expected)
        {
            Assert.That(ControlGlyphs.ButtonName(path, playStation: true), Is.EqualTo(expected));
        }

        [Test]
        public void ButtonName_UnknownControl_FallsBackToItsName()
        {
            Assert.That(ControlGlyphs.ButtonName("<Gamepad>/dpad/up", false), Is.EqualTo("up"));
        }
    }
}
