using System.IO;
using Kaos.Settings;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Kaos.Tests.EditMode
{
    /// <summary>Ayar dosyası ve dil seçimi (F10.2, F10.3).</summary>
    public sealed class SettingsTests
    {
        private string _dir;
        private string _path;

        [SetUp]
        public void SetUp()
        {
            _dir = Path.Combine(Path.GetTempPath(), "kaos-settings-test-" + System.Guid.NewGuid().ToString("N"));
            _path = Path.Combine(_dir, "settings.json");
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_dir))
            {
                Directory.Delete(_dir, recursive: true);
            }
        }

        [Test]
        public void Load_WithoutFile_GivesDefaults()
        {
            SettingsData data = SettingsStore.Load(_path);
            Assert.That(data.language, Is.Empty);
            Assert.That(data.masterVolume, Is.EqualTo(1f));
            Assert.That(data.fullscreen, Is.True);
            Assert.That(data.quality, Is.EqualTo(-1));
        }

        [Test]
        public void SaveThenLoad_KeepsEveryValue()
        {
            var data = new SettingsData
            {
                language = "en", masterVolume = 0.4f, musicVolume = 0.2f, sfxVolume = 0.9f,
                resolutionWidth = 1280, resolutionHeight = 720, fullscreen = false, vSync = false, quality = 2,
                bindingOverrides = "{\"bindings\":[]}",
            };

            Assert.That(SettingsStore.Save(_path, data), Is.True);
            SettingsData loaded = SettingsStore.Load(_path);

            Assert.That(loaded.language, Is.EqualTo("en"));
            Assert.That(loaded.masterVolume, Is.EqualTo(0.4f).Within(0.0001f));
            Assert.That(loaded.musicVolume, Is.EqualTo(0.2f).Within(0.0001f));
            Assert.That(loaded.sfxVolume, Is.EqualTo(0.9f).Within(0.0001f));
            Assert.That(loaded.resolutionWidth, Is.EqualTo(1280));
            Assert.That(loaded.resolutionHeight, Is.EqualTo(720));
            Assert.That(loaded.fullscreen, Is.False);
            Assert.That(loaded.vSync, Is.False);
            Assert.That(loaded.quality, Is.EqualTo(2));
            Assert.That(loaded.bindingOverrides, Is.EqualTo("{\"bindings\":[]}"));
            Assert.That(File.Exists(_path + ".tmp"), Is.False, "geçici dosya kalmamalı");
        }

        [Test]
        public void Save_TwiceOverwritesCleanly()
        {
            SettingsStore.Save(_path, new SettingsData { language = "tr" });
            SettingsStore.Save(_path, new SettingsData { language = "en" });
            Assert.That(SettingsStore.Load(_path).language, Is.EqualTo("en"));
        }

        [Test]
        public void Load_CorruptFile_GivesDefaults()
        {
            Directory.CreateDirectory(_dir);
            File.WriteAllText(_path, "{ bu json değil");
            LogAssert.ignoreFailingMessages = true;
            try
            {
                SettingsData data = SettingsStore.Load(_path);
                Assert.That(data.masterVolume, Is.EqualTo(1f));
            }
            finally
            {
                LogAssert.ignoreFailingMessages = false;
            }
        }

        [Test]
        public void Sanitize_ClampsOutOfRangeValues()
        {
            var data = new SettingsData
            {
                masterVolume = 5f, musicVolume = -2f, sfxVolume = 0.5f,
                resolutionWidth = 1920, resolutionHeight = 0, quality = -9, language = null, bindingOverrides = null,
            };

            data.Sanitize();

            Assert.That(data.masterVolume, Is.EqualTo(1f));
            Assert.That(data.musicVolume, Is.EqualTo(0f));
            Assert.That(data.resolutionWidth, Is.EqualTo(0), "yarım çözünürlük sıfırlanır");
            Assert.That(data.resolutionHeight, Is.EqualTo(0));
            Assert.That(data.quality, Is.EqualTo(-1));
            Assert.That(data.language, Is.Empty);
            Assert.That(data.bindingOverrides, Is.Empty);
        }

        [TestCase(SystemLanguage.Turkish, "tr")]
        [TestCase(SystemLanguage.English, "en")]
        [TestCase(SystemLanguage.German, "de")]
        [TestCase(SystemLanguage.Spanish, "es")]
        [TestCase(SystemLanguage.Portuguese, "pt-BR")]
        [TestCase(SystemLanguage.French, "fr")]
        [TestCase(SystemLanguage.Japanese, "en")]
        public void FromSystem_TurkishOrElseEnglish(SystemLanguage system, string expected)
        {
            Assert.That(LanguageSelector.FromSystem(system), Is.EqualTo(expected));
        }

        [Test]
        public void Resolve_SavedChoiceWinsOverSystem()
        {
            Assert.That(LanguageSelector.Resolve("en", SystemLanguage.Turkish, new[] { "tr", "en" }), Is.EqualTo("en"));
        }

        [Test]
        public void Resolve_UnknownSaved_FallsBackToSystem()
        {
            Assert.That(LanguageSelector.Resolve("de", SystemLanguage.Turkish, new[] { "tr", "en" }), Is.EqualTo("tr"));
            Assert.That(LanguageSelector.Resolve("", SystemLanguage.French, new[] { "tr", "en" }), Is.EqualTo("en"));
        }

        [Test]
        public void Resolve_SystemNotAvailable_UsesFirstAvailable()
        {
            Assert.That(LanguageSelector.Resolve("", SystemLanguage.Turkish, new[] { "en", "de" }), Is.EqualTo("en"));
        }

        [Test]
        public void Next_CyclesThroughLanguages()
        {
            var langs = new[] { "tr", "en" };
            Assert.That(LanguageSelector.Next("tr", langs), Is.EqualTo("en"));
            Assert.That(LanguageSelector.Next("en", langs), Is.EqualTo("tr"));
        }
    }
}
