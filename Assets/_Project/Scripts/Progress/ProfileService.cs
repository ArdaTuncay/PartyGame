using System;
using UnityEngine;

namespace Kaos.Progress
{
    /// <summary>
    /// Oyuncunun profiline erişim noktası (F16): ilk erişimde dosyadan okur, tur ve maç sonuçlarını kaydeder, dosyaya yazar.
    /// Ayarlardaki GameSettings gibi statiktir; ağdan bağımsızdır (profil yalnızca bu bilgisayarın sahibine aittir, host'tan gelmez).
    /// </summary>
    public static class ProfileService
    {
        private static ProfileData _current;

        /// <summary>Kayıt dosyasının yolu (testler değiştirir).</summary>
        public static string FilePath { get; set; } = ProfileStore.DefaultPath;

        public static ProfileData Current => _current ??= ProfileStore.Load(FilePath);

        /// <summary>Profil değişti (tur/maç kaydedildi).</summary>
        public static event Action Changed;

        /// <summary>Seviye atlandı (yeni seviye).</summary>
        public static event Action<int> LeveledUp;

        /// <summary>Görev tamamlandı ya da sezon parçası açıldı (B4; ödül bildirimi için).</summary>
        public static event Action<QuestReport> QuestsCompleted;

        /// <summary>Görevlerin tarihi (testler değiştirir); boşsa yerel saat.</summary>
        public static Func<DateTime> Clock { get; set; }

        public static DateTime Now => Clock != null ? Clock() : DateTime.Now;

        /// <summary>Görevleri bugüne göre yeniler (profil ekranı açılırken).</summary>
        public static void RefreshQuests()
        {
            int day = Current.questDay;
            int week = Current.questWeek;
            int season = Current.seasonKey;
            QuestBook.Refresh(Current, Now);
            if (day != Current.questDay || week != Current.questWeek || season != Current.seasonKey)
            {
                Save();
            }
        }

        /// <summary>Bir görev olayını sayar; tamamlanan görev varsa kaydeder ve haber verir.</summary>
        public static QuestReport RecordQuest(QuestEvent e, int amount = 1)
        {
            if (e == QuestEvent.StarBought)
            {
                Current.starsBought += amount; // "Yıldız Avcısı" rozeti.
            }

            QuestReport report = QuestBook.Record(Current, e, amount, Now, SeasonalItems());
            ProfileStore.Save(FilePath, Current);
            if (report.HasNews)
            {
                Changed?.Invoke();
                QuestsCompleted?.Invoke(report);
            }

            return report;
        }

        private static System.Collections.Generic.IEnumerable<Kaos.Cosmetics.CosmeticItem> SeasonalItems()
        {
            Kaos.Cosmetics.CosmeticCatalog catalog = Kaos.Cosmetics.CosmeticService.Catalog;
            return catalog != null ? catalog.Items : null;
        }

        /// <summary>Bir tur ya da maç kaydedildi (kazanılan XP, altın, seviye değişimi; ödül bildirimi için).</summary>
        public static event Action<ProgressResult> Recorded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap() => _current = null;

        /// <summary>Profili baştan okutur (testler için).</summary>
        public static void Reload() => _current = null;

        public static ProgressResult RecordRound(string minigameId, int place, int playerCount, bool otherHumans)
        {
            ProgressResult result = Current.ApplyRound(minigameId, place, playerCount, otherHumans);
            Commit(result);
            RecordQuest(QuestEvent.RoundPlayed);
            if (place == 1)
            {
                RecordQuest(QuestEvent.RoundWon);
            }

            if (place <= 2)
            {
                RecordQuest(QuestEvent.RoundTopTwo);
            }

            return result;
        }

        public static ProgressResult RecordMatch(int place, int playerCount, bool otherHumans, bool board = false, bool teams = false)
        {
            ProgressResult result = Current.ApplyMatch(place, playerCount, otherHumans);
            Commit(result);
            RecordQuest(QuestEvent.MatchPlayed);
            if (place == 1)
            {
                RecordQuest(QuestEvent.MatchWon);
            }

            if (place <= 3 && playerCount >= 3)
            {
                RecordQuest(QuestEvent.MatchPodium);
            }

            if (board)
            {
                RecordQuest(QuestEvent.BoardMatchPlayed);
            }

            if (teams)
            {
                RecordQuest(QuestEvent.TeamMatchPlayed);
            }

            return result;
        }

        /// <summary>Profili dosyaya yazar ve dinleyenlere haber verir (ör. antrenman tamamlandı işareti).</summary>
        public static void Save()
        {
            ProfileStore.Save(FilePath, Current);
            Changed?.Invoke();
        }

        private static void Commit(ProgressResult result)
        {
            ProfileStore.Save(FilePath, Current);
            Changed?.Invoke();
            Recorded?.Invoke(result);
            if (result.LeveledUp)
            {
                LeveledUp?.Invoke(result.LevelAfter);
            }
        }
    }
}
