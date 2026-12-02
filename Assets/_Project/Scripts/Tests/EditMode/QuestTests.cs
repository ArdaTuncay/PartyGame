using System;
using System.Linq;
using Kaos.Cosmetics;
using Kaos.Progress;
using NUnit.Framework;

namespace Kaos.Tests.EditMode
{
    /// <summary>B4 günlük/haftalık görevler ve sezonlar.</summary>
    public sealed class QuestTests
    {
        private static readonly DateTime Wednesday = new DateTime(2026, 12, 2, 15, 0, 0);

        [Test]
        public void SeasonFraction_PointsOverHighestThreshold()
        {
            Assert.That(QuestBook.SeasonFraction(3, new[] { 4, 12 }), Is.EqualTo(0.25f).Within(0.001f));
            Assert.That(QuestBook.SeasonFraction(30, new[] { 4, 12 }), Is.EqualTo(1f));
            Assert.That(QuestBook.SeasonFraction(5, new int[0]), Is.EqualTo(0f));
        }

        [Test]
        public void Refresh_GivesThreeDailyAndTwoWeekly_DistinctAndStableForTheDay()
        {
            var p = new ProfileData();
            QuestBook.Refresh(p, Wednesday);
            Assert.That(p.dailyQuests.Count, Is.EqualTo(QuestBook.DailyCount));
            Assert.That(p.weeklyQuests.Count, Is.EqualTo(QuestBook.WeeklyCount));
            Assert.That(p.dailyQuests.Select(q => q.id).Distinct().Count(), Is.EqualTo(QuestBook.DailyCount));

            var again = new ProfileData();
            QuestBook.Refresh(again, Wednesday.AddHours(5));
            Assert.That(again.dailyQuests.Select(q => q.id), Is.EqualTo(p.dailyQuests.Select(q => q.id)), "Aynı gün aynı görevler");
        }

        [Test]
        public void NewDay_ResetsDaily_KeepsWeeklyProgressInSameWeek()
        {
            var p = new ProfileData();
            QuestBook.Refresh(p, Wednesday);
            p.dailyQuests[0].progress = 1;
            p.weeklyQuests[0].progress = 2;
            QuestBook.Refresh(p, Wednesday.AddDays(1));
            Assert.That(p.dailyQuests.All(q => q.progress == 0), Is.True);
            Assert.That(p.weeklyQuests[0].progress, Is.EqualTo(2));

            QuestBook.Refresh(p, Wednesday.AddDays(5)); // Sonraki pazartesi.
            Assert.That(p.weeklyQuests.All(q => q.progress == 0), Is.True);
        }

        [Test]
        public void CompletingQuest_GivesGoldOnceAndSeasonPoints()
        {
            var p = new ProfileData();
            QuestBook.Refresh(p, Wednesday);
            QuestDefinition q = QuestBook.Find(p.dailyQuests[0].id);
            int gold = p.gold;
            QuestReport report = null;
            for (int i = 0; i < q.Target; i++)
            {
                report = QuestBook.Record(p, q.Counts, 1, Wednesday);
            }

            Assert.That(report.Completed.Select(c => c.Id), Does.Contain(q.Id));
            Assert.That(p.gold, Is.GreaterThanOrEqualTo(gold + q.Gold));
            Assert.That(p.seasonPoints, Is.GreaterThanOrEqualTo(QuestBook.DailySeasonPoints));

            int after = p.gold;
            QuestBook.Record(p, q.Counts, 5, Wednesday);
            Assert.That(p.dailyQuests[0].rewarded, Is.True);
            Assert.That(p.gold - after, Is.LessThanOrEqualTo(QuestBook.All.Where(x => x.Counts == q.Counts).Sum(x => x.Gold)),
                "Tamamlanmış görev ikinci kez ödül vermez");
        }

        [Test]
        public void SeasonPoints_UnlockSeasonItemOfCurrentSeasonOnly()
        {
            var p = new ProfileData();
            QuestBook.Refresh(p, Wednesday);
            p.seasonPoints = 4;
            var winter = new CosmeticItem { id = "w", unlock = CosmeticUnlock.Season, season = 0, value = 5 };
            var summer = new CosmeticItem { id = "s", unlock = CosmeticUnlock.Season, season = 2, value = 1 };
            QuestDefinition q = QuestBook.Find(p.dailyQuests[0].id);
            QuestReport report = QuestBook.Record(p, q.Counts, q.Target, Wednesday, new[] { winter, summer });
            Assert.That(report.UnlockedCosmetics, Does.Contain("w"));
            Assert.That(p.OwnsCosmetic("s"), Is.False, "Başka sezonun parçası açılmaz");
        }

        [Test]
        public void Seasons_DecemberIsNextYearsWinter_PointsResetOnNewSeason()
        {
            Assert.That(QuestBook.SeasonIndex(new DateTime(2026, 12, 1)), Is.EqualTo(0));
            Assert.That(QuestBook.SeasonKey(new DateTime(2026, 12, 1)), Is.EqualTo(QuestBook.SeasonKey(new DateTime(2027, 2, 28))));
            Assert.That(QuestBook.SeasonIndex(new DateTime(2027, 3, 1)), Is.EqualTo(1));
            var p = new ProfileData();
            QuestBook.Refresh(p, Wednesday);
            p.seasonPoints = 9;
            QuestBook.Refresh(p, new DateTime(2027, 3, 2));
            Assert.That(p.seasonPoints, Is.Zero);
        }

        [Test]
        public void SeasonItem_StateIsLockedBySeasonUntilOwned()
        {
            var catalog = UnityEngine.ScriptableObject.CreateInstance<CosmeticCatalog>();
            try
            {
                CosmeticCatalog real = CosmeticCatalog.Load();
                CosmeticItem seasonal = real.Items.FirstOrDefault(i => i.unlock == CosmeticUnlock.Season);
                Assert.That(seasonal, Is.Not.Null, "Katalogda sezon parçası olmalı");
                Assert.That(real.Items.Count(i => i.unlock == CosmeticUnlock.Season), Is.EqualTo(8), "Her sezon iki parça");
                var profile = new ProfileData();
                var rules = new CosmeticRules(real, profile);
                Assert.That(rules.StateOf(seasonal.id), Is.EqualTo(CosmeticState.LockedBySeason));
                profile.AddOwnedCosmetic(seasonal.id);
                Assert.That(rules.StateOf(seasonal.id), Is.EqualTo(CosmeticState.Owned));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(catalog);
            }
        }
    }
}
