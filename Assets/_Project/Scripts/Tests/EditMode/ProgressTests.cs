using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kaos.Progress;
using NUnit.Framework;
using UnityEngine;

namespace Kaos.Tests.EditMode
{
    /// <summary>İlerleme ve kayıt işlerini denetler (F16): XP/seviye kuralları, profil verisi, dosya kaydı, kilit sağlayıcıları.</summary>
    public sealed class ProgressTests
    {
        private string _dir;

        [SetUp]
        public void CreateTempDirectory()
        {
            _dir = Path.Combine(Path.GetTempPath(), "kaos_profile_test_" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_dir);
        }

        [TearDown]
        public void DeleteTempDirectory()
        {
            if (Directory.Exists(_dir))
            {
                Directory.Delete(_dir, recursive: true);
            }
        }

        // ---- Seviye eğrisi ----

        [TestCase(1, 0)]
        [TestCase(2, 100)]
        [TestCase(3, 250)]
        [TestCase(4, 450)]
        [TestCase(5, 700)]
        public void XpToReach_FollowsTheCurve(int level, int expected)
        {
            Assert.That(ProgressRules.XpToReach(level), Is.EqualTo(expected));
        }

        [Test]
        public void LevelFor_MatchesXpToReach_AtEveryBoundary()
        {
            for (int level = 1; level <= ProgressRules.MaxLevel; level++)
            {
                int needed = ProgressRules.XpToReach(level);
                Assert.That(ProgressRules.LevelFor(needed), Is.EqualTo(level), $"seviye {level} sınırı");
                if (level > 1)
                {
                    Assert.That(ProgressRules.LevelFor(needed - 1), Is.EqualTo(level - 1), $"seviye {level} bir önce");
                }
            }
        }

        [Test]
        public void LevelFor_IsCappedAtMax()
        {
            Assert.That(ProgressRules.LevelFor(int.MaxValue), Is.EqualTo(ProgressRules.MaxLevel));
            Assert.That(ProgressRules.AddXp(ProgressRules.MaxXp - 5, 1000), Is.EqualTo(ProgressRules.MaxXp));
        }

        [Test]
        public void Progress_ShowsXpIntoTheCurrentLevel()
        {
            (int level, int into, int needed) = ProgressRules.Progress(130);
            Assert.That(level, Is.EqualTo(2));
            Assert.That(into, Is.EqualTo(30));
            Assert.That(needed, Is.EqualTo(150));
            Assert.That(ProgressRules.Progress(ProgressRules.MaxXp), Is.EqualTo((ProgressRules.MaxLevel, 0, 0)));
        }

        // ---- XP kuralları ----

        [Test]
        public void RoundXp_WinnerGetsTheMost_AndNeverBelowBase()
        {
            int first = ProgressRules.XpForRound(1, 4, true);
            int second = ProgressRules.XpForRound(2, 4, true);
            int last = ProgressRules.XpForRound(4, 4, true);
            Assert.That(first, Is.GreaterThan(second));
            Assert.That(second, Is.GreaterThan(last));
            Assert.That(last, Is.EqualTo(ProgressRules.RoundBaseXp));
        }

        [Test]
        public void MatchXp_ByPlace()
        {
            Assert.That(ProgressRules.XpForMatch(1, 4, true), Is.EqualTo(ProgressRules.MatchBaseXp + ProgressRules.MatchFirstBonusXp));
            Assert.That(ProgressRules.XpForMatch(2, 4, true), Is.EqualTo(ProgressRules.MatchBaseXp + ProgressRules.MatchSecondBonusXp));
            Assert.That(ProgressRules.XpForMatch(3, 4, true), Is.EqualTo(ProgressRules.MatchBaseXp + ProgressRules.MatchThirdBonusXp));
            Assert.That(ProgressRules.XpForMatch(4, 4, true), Is.EqualTo(ProgressRules.MatchBaseXp));
            Assert.That(ProgressRules.XpForMatch(2, 2, true), Is.EqualTo(ProgressRules.MatchBaseXp), "2 kişilik maçta ikincilik bonusu yok");
        }

        [Test]
        public void BotsOnly_GivesHalfXp_ButAtLeastOne()
        {
            Assert.That(ProgressRules.XpForRound(1, 4, false), Is.EqualTo(ProgressRules.XpForRound(1, 4, true) / 2));
            Assert.That(ProgressRules.XpForRound(4, 4, false), Is.GreaterThanOrEqualTo(1));
        }

        [TestCase(0, 4)]
        [TestCase(1, 0)]
        [TestCase(5, 4)]
        public void InvalidPlaceOrCount_GivesNoXp(int place, int players)
        {
            if (place == 5)
            {
                Assert.That(ProgressRules.XpForRound(place, players, true), Is.GreaterThan(0), "sıra oyuncu sayısını aşarsa yine tabanı verir");
                return;
            }

            Assert.That(ProgressRules.XpForRound(place, players, true), Is.EqualTo(0));
            Assert.That(ProgressRules.XpForMatch(place, players, true), Is.EqualTo(0));
        }

        // ---- Profil verisi ----

        [Test]
        public void ApplyRound_CountsPlayedWonAndPerMinigame()
        {
            var data = new ProfileData();
            ProgressResult win = data.ApplyRound("ring", 1, 4, true);
            data.ApplyRound("ring", 3, 4, true);
            data.ApplyRound("bomb", 1, 4, true);

            Assert.That(data.roundsPlayed, Is.EqualTo(3));
            Assert.That(data.roundsWon, Is.EqualTo(2));
            Assert.That(data.StatOf("ring").played, Is.EqualTo(2));
            Assert.That(data.StatOf("ring").won, Is.EqualTo(1));
            Assert.That(data.StatOf("bomb").won, Is.EqualTo(1));
            Assert.That(win.XpGained, Is.EqualTo(ProgressRules.XpForRound(1, 4, true)));
            Assert.That(data.totalXp, Is.GreaterThan(win.XpGained));
        }

        [Test]
        public void ApplyMatch_TracksWinStreakAndPodium()
        {
            var data = new ProfileData();
            data.ApplyMatch(1, 4, true);
            data.ApplyMatch(1, 4, true);
            data.ApplyMatch(3, 4, true);
            data.ApplyMatch(1, 4, true);

            Assert.That(data.matchesPlayed, Is.EqualTo(4));
            Assert.That(data.matchesWon, Is.EqualTo(3));
            Assert.That(data.bestMatchWinStreak, Is.EqualTo(2));
            Assert.That(data.matchWinStreak, Is.EqualTo(1));
            Assert.That(data.matchesPodium, Is.EqualTo(4));
        }

        [Test]
        public void ApplyMatch_TwoPlayerMatch_NoPodiumCount()
        {
            var data = new ProfileData();
            data.ApplyMatch(1, 2, true);
            Assert.That(data.matchesPodium, Is.EqualTo(0));
        }

        [Test]
        public void ApplyRound_ReportsLevelUp()
        {
            var data = new ProfileData { totalXp = ProgressRules.XpToReach(2) - 1 };
            ProgressResult result = data.ApplyRound("ring", 4, 4, true);
            Assert.That(result.LeveledUp, Is.True);
            Assert.That(result.LevelBefore, Is.EqualTo(1));
            Assert.That(result.LevelAfter, Is.EqualTo(2));
        }

        [Test]
        public void Sanitize_FixesBrokenValues()
        {
            var data = new ProfileData
            {
                totalXp = -50,
                matchesPlayed = 2,
                matchesWon = 9,
                roundsPlayed = -3,
                minigames = new List<MinigameStat> { null, new MinigameStat { id = "" }, new MinigameStat { id = "ring", played = 2, won = 8 } },
            };
            data.Sanitize();

            Assert.That(data.totalXp, Is.EqualTo(0));
            Assert.That(data.matchesWon, Is.EqualTo(2));
            Assert.That(data.roundsPlayed, Is.EqualTo(0));
            Assert.That(data.minigames, Has.Count.EqualTo(1));
            Assert.That(data.minigames[0].won, Is.EqualTo(2));
        }

        // ---- Dosya kaydı ----

        [Test]
        public void Store_RoundTrip_KeepsEverything()
        {
            string path = Path.Combine(_dir, "profile.json");
            var data = new ProfileData();
            data.ApplyRound("ring", 1, 4, true);
            data.ApplyMatch(1, 4, true);
            Assert.That(ProfileStore.Save(path, data), Is.True);

            ProfileData loaded = ProfileStore.Load(path);
            Assert.That(loaded.totalXp, Is.EqualTo(data.totalXp));
            Assert.That(loaded.matchesWon, Is.EqualTo(1));
            Assert.That(loaded.StatOf("ring").won, Is.EqualTo(1));
            Assert.That(File.Exists(path + ".tmp"), Is.False);
        }

        [Test]
        public void Store_MissingFile_GivesFreshProfile()
        {
            ProfileData loaded = ProfileStore.Load(Path.Combine(_dir, "yok.json"));
            Assert.That(loaded.totalXp, Is.EqualTo(0));
            Assert.That(loaded.version, Is.EqualTo(ProfileData.CurrentVersion));
        }

        [Test]
        public void Store_SecondSave_KeepsABackup_AndBrokenMainFileFallsBackToIt()
        {
            string path = Path.Combine(_dir, "profile.json");
            var data = new ProfileData();
            data.ApplyMatch(1, 4, true);
            ProfileStore.Save(path, data);
            data.ApplyMatch(1, 4, true);
            ProfileStore.Save(path, data);
            Assert.That(File.Exists(path + ".bak"), Is.True);

            File.WriteAllText(path, "{ bozuk json");
            ProfileData loaded = ProfileStore.Load(path);
            Assert.That(loaded.matchesWon, Is.EqualTo(1), "yedekteki (bir önceki) kayıt okunmalı");
            Assert.That(File.Exists(path + ".bozuk"), Is.True, "bozuk dosya silinmez, kenara alınır");
        }

        [Test]
        public void Store_OldFileWithoutNewFields_GetsDefaults()
        {
            string path = Path.Combine(_dir, "profile.json");
            File.WriteAllText(path, "{\"version\":1,\"totalXp\":120}");
            ProfileData loaded = ProfileStore.Load(path);
            Assert.That(loaded.totalXp, Is.EqualTo(120));
            Assert.That(loaded.Level, Is.EqualTo(2));
            Assert.That(loaded.minigames, Is.Not.Null);
        }

        // ---- Servis ----

        [Test]
        public void Service_RecordsAndPersists_AndRaisesEvents()
        {
            string path = Path.Combine(_dir, "profile.json");
            string oldPath = ProfileService.FilePath;
            ProfileService.FilePath = path;
            ProfileService.Reload();
            try
            {
                int changed = 0;
                int newLevel = 0;
                void OnChanged() => changed++;
                void OnLevel(int l) => newLevel = l;
                ProfileService.Changed += OnChanged;
                ProfileService.LeveledUp += OnLevel;
                try
                {
                    ProfileService.Current.totalXp = ProgressRules.XpToReach(2) - 1;
                    ProfileService.RecordRound("ring", 4, 4, true);
                    Assert.That(changed, Is.EqualTo(1));
                    Assert.That(newLevel, Is.EqualTo(2));
                }
                finally
                {
                    ProfileService.Changed -= OnChanged;
                    ProfileService.LeveledUp -= OnLevel;
                }

                ProfileService.Reload();
                Assert.That(ProfileService.Current.roundsPlayed, Is.EqualTo(1), "dosyadan geri okunmalı");
            }
            finally
            {
                ProfileService.FilePath = oldPath;
                ProfileService.Reload();
            }
        }

        // ---- Kilit sağlayıcıları ----

        [Test]
        public void LevelUnlock_UnlocksAtTheRequiredLevel_UnknownItemsStayLocked()
        {
            int level = 1;
            var provider = new LevelUnlockProvider(() => level, new Dictionary<string, int> { { "hat_crown", 5 }, { "color_gold", 10 } });

            Assert.That(provider.IsUnlocked("hat_crown"), Is.False);
            level = 5;
            Assert.That(provider.IsUnlocked("hat_crown"), Is.True);
            Assert.That(provider.IsUnlocked("color_gold"), Is.False);
            Assert.That(provider.IsUnlocked("bilinmeyen"), Is.False);
            Assert.That(provider.IsUnlocked(null), Is.False);
            Assert.That(provider.RequiredLevel("color_gold"), Is.EqualTo(10));
            Assert.That(provider.RequiredLevel("bilinmeyen"), Is.EqualTo(-1));
        }

        [Test]
        public void AllUnlocked_UnlocksEverythingNamed()
        {
            IUnlockProvider provider = new AllUnlockedProvider();
            Assert.That(provider.IsUnlocked("herhangi"), Is.True);
            Assert.That(provider.IsUnlocked(""), Is.False);
        }
    }
}
