using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor.Localization;

namespace Kaos.Tests.EditMode
{
    /// <summary>
    /// Çeviri tablolarının eksiksiz olduğunu denetler: her anahtarın Türkçe ve İngilizce karşılığı dolu olmalı
    /// (vizyon Bölüm 2: TR + EN en baştan). Bir metnin karşılığı unutulursa bu test kırmızıya döner.
    /// Kontrol, localize-unity-project skill'indeki "table completeness check" yöntemidir.
    /// </summary>
    public sealed class LocalizationTablesTests
    {
        private static readonly string[] RequiredLocales = { "tr", "en", "de", "es", "pt-BR", "fr" }; // Geliştirme paketi 5. grup: 4 yeni dil.

        [Test]
        public void UICollection_HasTurkishAndEnglishTables()
        {
            var collection = LocalizationEditorSettings.GetStringTableCollection("UI");
            Assert.That(collection, Is.Not.Null, "UI tablo koleksiyonu yok");

            var codes = collection.StringTables.Select(t => t.LocaleIdentifier.Code).ToList();
            Assert.That(codes, Is.SupersetOf(RequiredLocales));
        }

        [Test]
        public void EveryKey_HasValueInEveryLocale()
        {
            var gaps = new List<string>();
            int checkedCount = 0;

            foreach (var collection in LocalizationEditorSettings.GetStringTableCollections())
            {
                foreach (var key in collection.SharedData.Entries)
                {
                    foreach (var table in collection.StringTables)
                    {
                        checkedCount++;
                        var entry = table.GetEntry(key.Id);
                        if (entry == null || string.IsNullOrWhiteSpace(entry.Value))
                        {
                            gaps.Add($"{collection.TableCollectionName} / {table.LocaleIdentifier.Code} / {key.Key}");
                        }
                    }
                }
            }

            Assert.That(checkedCount, Is.GreaterThan(0), "Hiç tablo girdisi bulunamadı; kontrol hiçbir şeye bakmadı");
            Assert.That(gaps, Is.Empty, "Karşılığı eksik metinler:\n" + string.Join("\n", gaps));
        }
    }
}
