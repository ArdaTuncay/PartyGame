using System.Collections.Generic;
using System.Linq;
using Kaos.Minigames;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;

namespace Kaos.Tests.EditMode
{
    /// <summary>
    /// Projedeki tüm mini oyun tanımlarını denetler: alanlar dolu, kimlikler tekil, çeviri anahtarları tabloda var.
    /// Yeni bir mini oyun tanımı eklenince bu testler onu da kendiliğinden kapsar.
    /// </summary>
    public sealed class MinigameDefinitionTests
    {
        private const string Folder = "Assets/_Project/ScriptableObjects/Minigames";

        private static List<MinigameDefinition> LoadAll()
        {
            return AssetDatabase.FindAssets("t:MinigameDefinition", new[] { Folder })
                .Select(guid => AssetDatabase.LoadAssetAtPath<MinigameDefinition>(AssetDatabase.GUIDToAssetPath(guid)))
                .ToList();
        }

        [Test]
        public void EmptyArena_Exists()
        {
            var arena = LoadAll().SingleOrDefault(d => d.Id == "empty_arena");
            Assert.That(arena, Is.Not.Null, "Boş Arena tanımı bulunamadı");
            Assert.That(arena.TimeLimitSeconds, Is.EqualTo(5f), "Boş Arena 5 sn sürmeli (F04 planı)");
        }

        [Test]
        public void EveryDefinition_IsValid()
        {
            foreach (var definition in LoadAll())
            {
                Assert.That(definition.Validate(), Is.Empty, definition.name);
            }
        }

        [Test]
        public void Ids_AreUnique()
        {
            var ids = LoadAll().Select(d => d.Id).ToList();
            Assert.That(ids, Is.Unique);
        }

        [Test]
        public void TextKeys_ExistInTable()
        {
            var shared = LocalizationEditorSettings.GetStringTableCollection(MinigameDefinition.TextTable).SharedData;
            foreach (var definition in LoadAll())
            {
                foreach (string key in new[] { definition.NameKey, definition.DescriptionKey, definition.ControlsKey })
                {
                    Assert.That(shared.Contains(key), Is.True, $"{definition.name}: '{key}' tabloda yok");
                }
            }
        }

        [Test]
        public void Validate_ReportsMissingFields()
        {
            var empty = ScriptableObject.CreateInstance<MinigameDefinition>();
            try
            {
                Assert.That(empty.Validate(), Has.Count.EqualTo(5), "id, 3 anahtar ve sahne boş");
            }
            finally
            {
                Object.DestroyImmediate(empty);
            }
        }

        [TestCase(1, false)]
        [TestCase(2, true)]
        [TestCase(4, true)]
        [TestCase(5, false)]
        public void SupportsPlayerCount_DefaultRange(int count, bool expected)
        {
            var definition = ScriptableObject.CreateInstance<MinigameDefinition>();
            try
            {
                Assert.That(definition.SupportsPlayerCount(count), Is.EqualTo(expected));
            }
            finally
            {
                Object.DestroyImmediate(definition);
            }
        }
    }
}
