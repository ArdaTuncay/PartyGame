using System.Linq;
using Kaos.UI;
using NUnit.Framework;
using UnityEditor.Localization;

namespace Kaos.Tests.EditMode
{
    /// <summary>Maç akışı ekranlarının çeviri anahtarlarını ve geri sayım sayısını denetler (F04 Adım 6).</summary>
    public sealed class MatchTextsTests
    {
        [Test]
        public void AllKeys_ExistInUITable()
        {
            var collection = LocalizationEditorSettings.GetStringTableCollection(MatchTexts.Table);
            Assert.That(collection, Is.Not.Null, "UI tablosu yok");

            var missing = MatchTexts.All.Concat(LobbyTexts.All).Concat(MenuTexts.All).Concat(PauseTexts.All).Concat(DialogTexts.All).Concat(SettingsTexts.All).Concat(ProfileTexts.All).Concat(TrainingTexts.All).Concat(Kaos.Network.LocalTexts.All).Concat(MinigameTexts.All).Concat(Kaos.Player.GlyphTexts.All).Concat(Kaos.Cosmetics.CosmeticTexts.All).Concat(RewardTexts.All).Concat(BoardTexts.All).Concat(QuestTexts.All).Concat(StreamTexts.All).Concat(BadgeTexts.All)
                .Where(key => collection.SharedData.GetEntry(key) == null).ToList();

            Assert.That(missing, Is.Empty, "Tabloda olmayan anahtarlar: " + string.Join(", ", missing));
        }

        [Test]
        public void KeysWithNumbers_HavePlaceholderInEveryLanguage()
        {
            var collection = LocalizationEditorSettings.GetStringTableCollection(MatchTexts.Table);
            string[] withNumber =
            {
                MatchTexts.PlayerName, MatchTexts.PointsGained, MatchTexts.PointsTotal, MatchTexts.RoundLabel, MatchTexts.Eliminated, MatchTexts.SpectatingPlayer,
                LobbyTexts.PlayerReady, LobbyTexts.PlayerWaiting, LobbyTexts.HostName,
            };

            foreach (var table in collection.StringTables)
            {
                foreach (string key in withNumber)
                {
                    string value = table.GetEntry(key)?.Value;
                    Assert.That(value, Does.Contain("{0}"), $"{table.LocaleIdentifier.Code} / {key}");
                }

                Assert.That(table.GetEntry(MatchTexts.RoundLabel).Value, Does.Contain("{1}"), "tur sayısı yeri");
            }
        }

        [TestCase(3f, 3)]
        [TestCase(2.5f, 3)]
        [TestCase(2f, 2)]
        [TestCase(1.01f, 2)]
        [TestCase(0.4f, 1)]
        [TestCase(0f, 1)]
        public void CountdownNumber_RoundsUp(float secondsLeft, int expected)
        {
            Assert.That(MatchFlowPresenter.CountdownNumber(secondsLeft), Is.EqualTo(expected));
        }
    }
}
