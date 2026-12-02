using System;
using System.Collections.Generic;
using System.Linq;
using Kaos.Cosmetics;

namespace Kaos.Progress
{
    /// <summary>Görevlerin saydığı olaylar (B4). Sayılar kayıt dosyasında değil; yalnızca kod içinde kullanılır.</summary>
    public enum QuestEvent
    {
        RoundPlayed,
        RoundWon,
        RoundTopTwo,
        MatchPlayed,
        MatchWon,
        MatchPodium,
        BoardMatchPlayed,
        TeamMatchPlayed,
        StarBought,
    }

    /// <summary>Bir görev tanımı: kimlik, saydığı olay, hedef, altın ödülü, haftalık mı.</summary>
    public sealed class QuestDefinition
    {
        public QuestDefinition(string id, QuestEvent counts, int target, int gold, bool weekly)
        {
            Id = id;
            Counts = counts;
            Target = target;
            Gold = gold;
            Weekly = weekly;
        }

        public string Id { get; }
        public QuestEvent Counts { get; }
        public int Target { get; }
        public int Gold { get; }
        public bool Weekly { get; }

        /// <summary>Çeviri anahtarı ("quest.d_rounds5"); metinde {0} = hedef.</summary>
        public string TextKey => "quest." + Id;

        /// <summary>Tamamlayınca kazanılan sezon puanı.</summary>
        public int SeasonPoints => Weekly ? QuestBook.WeeklySeasonPoints : QuestBook.DailySeasonPoints;
    }

    /// <summary>Profilde tutulan görev ilerlemesi.</summary>
    [Serializable]
    public sealed class QuestSlot
    {
        public string id = string.Empty;
        public int progress;
        public bool rewarded;
    }

    /// <summary>Bir görev olayının sonucu: tamamlanan görevler, kazanılan altın, açılan sezon parçaları.</summary>
    public sealed class QuestReport
    {
        public readonly List<QuestDefinition> Completed = new List<QuestDefinition>();
        public readonly List<string> UnlockedCosmetics = new List<string>();
        public int GoldGained;

        public bool HasNews => Completed.Count > 0 || UnlockedCosmetics.Count > 0;
    }

    /// <summary>
    /// Günlük ve haftalık görevler ile sezonlar (B4, karar 2026-12-02). Unity'ye bağlı değildir; saat dışarıdan verilir (testli).
    /// Her gün (yerel gece yarısı) 3 günlük, her hafta (pazartesi) 2 haftalık görev tarihten tohumlanarak seçilir: aynı gün herkes aynı
    /// görevleri görür. Tamamlanan görevin altını hemen verilir ve sezon puanı kazandırır; sezon puanı o sezonun parçalarını açar.
    /// Sezonlar: Kış (Ara-Şub), Bahar (Mar-May), Yaz (Haz-Ağu), Sonbahar (Eyl-Kas). Sezon değişince puan sıfırlanır, açılan parça kalır.
    /// </summary>
    public static class QuestBook
    {
        public const int DailyCount = 3;
        public const int WeeklyCount = 2;
        public const int DailySeasonPoints = 1;
        public const int WeeklySeasonPoints = 3;

        public static readonly QuestDefinition[] Daily =
        {
            new QuestDefinition("d_rounds5", QuestEvent.RoundPlayed, 5, 60, false),
            new QuestDefinition("d_win2", QuestEvent.RoundWon, 2, 80, false),
            new QuestDefinition("d_top2_3", QuestEvent.RoundTopTwo, 3, 70, false),
            new QuestDefinition("d_match1", QuestEvent.MatchPlayed, 1, 50, false),
            new QuestDefinition("d_podium1", QuestEvent.MatchPodium, 1, 70, false),
            new QuestDefinition("d_board1", QuestEvent.BoardMatchPlayed, 1, 90, false),
            new QuestDefinition("d_star1", QuestEvent.StarBought, 1, 80, false),
            new QuestDefinition("d_team1", QuestEvent.TeamMatchPlayed, 1, 70, false),
        };

        public static readonly QuestDefinition[] Weekly =
        {
            new QuestDefinition("w_matches7", QuestEvent.MatchPlayed, 7, 300, true),
            new QuestDefinition("w_wins2", QuestEvent.MatchWon, 2, 400, true),
            new QuestDefinition("w_rounds40", QuestEvent.RoundPlayed, 40, 300, true),
            new QuestDefinition("w_roundwins15", QuestEvent.RoundWon, 15, 350, true),
            new QuestDefinition("w_board3", QuestEvent.BoardMatchPlayed, 3, 350, true),
            new QuestDefinition("w_stars5", QuestEvent.StarBought, 5, 350, true),
        };

        public static IEnumerable<QuestDefinition> All => Daily.Concat(Weekly);

        public static QuestDefinition Find(string id) => All.FirstOrDefault(q => q.Id == id);

        // ---------------- Takvim ----------------

        private static readonly DateTime Epoch = new DateTime(2024, 1, 1); // Pazartesi.

        /// <summary>Gün numarası (yerel tarih).</summary>
        public static int DayNumber(DateTime now) => (int)(now.Date - Epoch).TotalDays;

        /// <summary>Hafta numarası: pazartesi başlar.</summary>
        public static int WeekNumber(DateTime now) => (int)Math.Floor(DayNumber(now) / 7.0);

        /// <summary>Sezon sırası: 0 Kış, 1 Bahar, 2 Yaz, 3 Sonbahar.</summary>
        public static int SeasonIndex(DateTime now)
        {
            int m = now.Month;
            return m == 12 || m <= 2 ? 0 : m <= 5 ? 1 : m <= 8 ? 2 : 3;
        }

        /// <summary>Sezonun benzersiz anahtarı (yıl × 4 + sıra); Aralık bir sonraki yılın kışıdır.</summary>
        public static int SeasonKey(DateTime now)
        {
            int year = now.Month == 12 ? now.Year + 1 : now.Year;
            return year * 4 + SeasonIndex(now);
        }

        /// <summary>Sezon çubuğunun doluluğu (0-1): puan / sezonun en yüksek parça eşiği. Eşik yoksa 0.</summary>
        public static float SeasonFraction(int points, IEnumerable<int> thresholds)
        {
            int max = thresholds == null ? 0 : thresholds.DefaultIfEmpty(0).Max();
            return max <= 0 ? 0f : Math.Max(0f, Math.Min(1f, points / (float)max));
        }

        // ---------------- İlerleme ----------------

        /// <summary>Gün/hafta/sezon değiştiyse görevleri yeniler. Olay kaydetmeden önce ve ekranda göstermeden önce çağrılır.</summary>
        public static void Refresh(ProfileData profile, DateTime now)
        {
            if (profile == null)
            {
                throw new ArgumentNullException(nameof(profile));
            }

            int day = DayNumber(now);
            if (profile.questDay != day || profile.dailyQuests == null || profile.dailyQuests.Count != DailyCount)
            {
                profile.questDay = day;
                profile.dailyQuests = Pick(Daily, DailyCount, day * 7919 + 17);
            }

            int week = WeekNumber(now);
            if (profile.questWeek != week || profile.weeklyQuests == null || profile.weeklyQuests.Count != WeeklyCount)
            {
                profile.questWeek = week;
                profile.weeklyQuests = Pick(Weekly, WeeklyCount, week * 104729 + 3);
            }

            int season = SeasonKey(now);
            if (profile.seasonKey != season)
            {
                profile.seasonKey = season;
                profile.seasonPoints = 0;
            }
        }

        /// <summary>Bir olayı sayar; tamamlanan görevlerin altınını ve sezon puanını verir, eşiği geçen sezon parçalarını açar.</summary>
        /// <param name="seasonal">Sezon parçaları (katalogdan); null ise parça açılmaz.</param>
        public static QuestReport Record(ProfileData profile, QuestEvent e, int amount, DateTime now, IEnumerable<CosmeticItem> seasonal = null)
        {
            Refresh(profile, now);
            var report = new QuestReport();
            if (amount <= 0)
            {
                return report;
            }

            foreach (QuestSlot slot in profile.dailyQuests.Concat(profile.weeklyQuests))
            {
                QuestDefinition q = Find(slot.id);
                if (q == null || q.Counts != e || slot.rewarded)
                {
                    continue;
                }

                slot.progress = Math.Min(q.Target, slot.progress + amount);
                if (slot.progress >= q.Target)
                {
                    slot.rewarded = true;
                    profile.gold = ProgressRules.AddGold(profile.gold, q.Gold);
                    profile.seasonPoints += q.SeasonPoints;
                    profile.questsCompleted++;
                    report.GoldGained += q.Gold;
                    report.Completed.Add(q);
                }
            }

            if (report.Completed.Count > 0 && seasonal != null)
            {
                int index = SeasonIndex(now);
                foreach (CosmeticItem item in seasonal)
                {
                    if (item != null && item.unlock == CosmeticUnlock.Season && item.season == index &&
                        profile.seasonPoints >= item.value && !profile.OwnsCosmetic(item.id))
                    {
                        profile.AddOwnedCosmetic(item.id);
                        report.UnlockedCosmetics.Add(item.id);
                    }
                }
            }

            return report;
        }

        private static List<QuestSlot> Pick(QuestDefinition[] pool, int count, int seed)
        {
            var random = new Random(seed);
            return pool.OrderBy(_ => random.Next()).Take(count).Select(q => new QuestSlot { id = q.Id }).ToList();
        }
    }
}
