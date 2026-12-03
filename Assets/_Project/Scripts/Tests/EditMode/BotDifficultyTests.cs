using System.Collections.Generic;
using Kaos.Bots;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Kaos.Tests.EditMode
{
    /// <summary>Bot zorluk ayarlarını denetler (F08 Adım 2): seviyeler doğru sırada, varlıklar plandaki değerlerde.</summary>
    public sealed class BotDifficultyTests
    {
        private const string Folder = "Assets/_Project/ScriptableObjects/Bots/";

        private readonly List<BotDifficulty> _created = new List<BotDifficulty>();

        private BotDifficulty Make(BotLevel level)
        {
            var d = BotDifficulty.Create(level);
            _created.Add(d);
            return d;
        }

        [TearDown]
        public void Destroy()
        {
            foreach (var d in _created)
            {
                Object.DestroyImmediate(d);
            }

            _created.Clear();
        }

        [Test]
        public void Presets_MatchPlan()
        {
            Assert.That(Make(BotLevel.Easy).ReactionSeconds, Is.EqualTo(0.7f));
            Assert.That(Make(BotLevel.Medium).ReactionSeconds, Is.EqualTo(0.3f));
            Assert.That(Make(BotLevel.Hard).ReactionSeconds, Is.EqualTo(0.22f)); // 2026-12-04: insan sınırı
            Assert.That(Make(BotLevel.Easy).AimErrorDegrees, Is.EqualTo(34f));
            Assert.That(Make(BotLevel.Medium).AimErrorDegrees, Is.EqualTo(12f));
            Assert.That(Make(BotLevel.Hard).AimErrorDegrees, Is.EqualTo(8f));
        }

        [Test]
        public void HarderLevels_AreBetterAtEverything()
        {
            BotDifficulty easy = Make(BotLevel.Easy), medium = Make(BotLevel.Medium), hard = Make(BotLevel.Hard);

            Assert.That(new[] { easy.ReactionSeconds, medium.ReactionSeconds, hard.ReactionSeconds }, Is.Ordered.Descending);
            Assert.That(new[] { easy.AimErrorDegrees, medium.AimErrorDegrees, hard.AimErrorDegrees }, Is.Ordered.Descending);
            Assert.That(new[] { easy.MistakeChance, medium.MistakeChance, hard.MistakeChance }, Is.Ordered.Descending);
            Assert.That(new[] { easy.EscapePressInterval, medium.EscapePressInterval, hard.EscapePressInterval }, Is.Ordered.Descending);
            Assert.That(new[] { easy.Aggression, medium.Aggression, hard.Aggression }, Is.Ordered.Ascending);
            Assert.That(new[] { easy.MoveInput, medium.MoveInput, hard.MoveInput }, Is.Ordered.Ascending);
            Assert.That(easy.UsesTactics, Is.False);
            Assert.That(medium.UsesTactics && hard.UsesTactics, Is.True);
        }

        [Test]
        public void EvenHard_KeepsSomeDelayAndError()
        {
            // F08 sık hatalar: "Zor bot hile gibi" olmasın.
            BotDifficulty hard = Make(BotLevel.Hard);
            Assert.That(hard.ReactionSeconds, Is.GreaterThanOrEqualTo(0.2f), "insanın görsel tepkisinden hızlı olmamalı");
            Assert.That(hard.EscapePressInterval, Is.GreaterThanOrEqualTo(0.12f), "saniyede ~8 basıştan hızlı olmamalı");
            Assert.That(hard.AimErrorDegrees, Is.GreaterThan(0f));
            Assert.That(hard.MistakeChance, Is.GreaterThan(0f));
        }

        [Test]
        public void ThinkDelay_StaysAroundReaction()
        {
            BotDifficulty medium = Make(BotLevel.Medium);
            var random = new System.Random(3);
            for (int i = 0; i < 200; i++)
            {
                Assert.That(medium.NextThinkDelay(random), Is.InRange(0.3f * 0.5f - 1e-4f, 0.3f * 1.5f + 1e-4f));
            }
        }

        [TestCase("BotEasy", BotLevel.Easy)]
        [TestCase("BotMedium", BotLevel.Medium)]
        [TestCase("BotHard", BotLevel.Hard)]
        public void Assets_ExistWithPresetValues(string assetName, BotLevel level)
        {
            var asset = AssetDatabase.LoadAssetAtPath<BotDifficulty>(Folder + assetName + ".asset");
            Assert.That(asset, Is.Not.Null, assetName + " yok");
            BotDifficulty preset = Make(level);
            Assert.That(asset.Level, Is.EqualTo(level));
            Assert.That(asset.ReactionSeconds, Is.EqualTo(preset.ReactionSeconds));
            Assert.That(asset.AimErrorDegrees, Is.EqualTo(preset.AimErrorDegrees));
        }
    }
}
