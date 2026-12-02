using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kaos.Progress
{
    /// <summary>Bir mini oyunun kişisel istatistiği.</summary>
    [Serializable]
    public sealed class MinigameStat
    {
        public string id = string.Empty;
        public int played;
        public int won;
    }

    /// <summary>Bir turun ya da maçın sonunda kazanılan deneyim.</summary>
    public readonly struct ProgressResult
    {
        public readonly int XpGained;
        public readonly int LevelBefore;
        public readonly int LevelAfter;
        public readonly int GoldGained;

        public ProgressResult(int xpGained, int levelBefore, int levelAfter, int goldGained = 0)
        {
            XpGained = xpGained;
            LevelBefore = levelBefore;
            LevelAfter = levelAfter;
            GoldGained = goldGained;
        }

        public bool LeveledUp => LevelAfter > LevelBefore;
    }

    /// <summary>
    /// Oyuncunun kalıcı ilerlemesi (F16.1): deneyim (XP), maç ve tur istatistikleri, mini oyun başına galibiyetler.
    /// JSON olarak kaydedilir (ProfileStore). Sürüm numarası vardır: ileride alan eklenirse eski dosyada varsayılanı gelir,
    /// biçim değişirse <see cref="Sanitize"/> eski kaydı yeni biçime taşır. Yalnızca görünüş açar; oynanışa avantaj vermez.
    /// </summary>
    [Serializable]
    public sealed class ProfileData
    {
        public const int CurrentVersion = 2; // 2: altın ve kostümler (F12, 2026-12-01)

        public int version = CurrentVersion;

        public int totalXp;

        /// <summary>Antrenmanın (F17.1) tüm görevleri en az bir kez tamamlandı mı?</summary>
        public bool tutorialDone;

        public int matchesPlayed;
        public int matchesWon;

        /// <summary>İlk üçe girilen maç sayısı (3+ oyunculu maçlarda).</summary>
        public int matchesPodium;

        public int roundsPlayed;
        public int roundsWon;

        /// <summary>Üst üste kazanılan maç sayısı (şu an) ve en uzun seri.</summary>
        public int matchWinStreak;
        public int bestMatchWinStreak;

        public List<MinigameStat> minigames = new List<MinigameStat>();

        /// <summary>Oyun içi altın (kostüm satın almak için; F12.7).</summary>
        public int gold;

        /// <summary>Satın alınan (ya da ileride mağazadan gelen) kostüm parçaları. Ücretsiz ve seviyeyle açılanlar burada tutulmaz.</summary>
        public List<string> ownedCosmetics = new List<string>();

        /// <summary>Kuşanılan parçalar (yuva sırasıyla: karakter, sağ el, sol el). Boş = yuvanın ilk açık parçası.</summary>
        public List<string> equippedCosmetics = new List<string>();

        // Görevler ve sezon (B4, 2026-12-02). Eski kayıtlarda bu alanlar yoktur; QuestBook.Refresh ilk açılışta doldurur.
        public int questDay = -1;
        public List<QuestSlot> dailyQuests = new List<QuestSlot>();
        public int questWeek = -1;
        public List<QuestSlot> weeklyQuests = new List<QuestSlot>();
        public int seasonKey = -1;
        public int seasonPoints;

        // Rozetler, unvan ve zafer pozu (geliştirme paketi 2026-12-02).
        public int questsCompleted;
        public int starsBought;

        /// <summary>Seçili unvan (rozet kimliği; boş = unvansız).</summary>
        public string title = string.Empty;

        /// <summary>Zafer pozu: Badges.VictoryPoseEmotes sırası (0 = sevinç dansı).</summary>
        public int victoryPose;

        public int Level => ProgressRules.LevelFor(totalXp);

        public bool OwnsCosmetic(string id) => !string.IsNullOrEmpty(id) && ownedCosmetics != null && ownedCosmetics.Contains(id);

        public void AddOwnedCosmetic(string id)
        {
            ownedCosmetics ??= new List<string>();
            if (!string.IsNullOrEmpty(id) && !ownedCosmetics.Contains(id))
            {
                ownedCosmetics.Add(id);
            }
        }

        /// <summary>Yuvada kuşanılı parçanın kimliği (yoksa boş).</summary>
        public string EquippedIn(Kaos.Cosmetics.CosmeticSlot slot)
        {
            int i = (int)slot;
            return equippedCosmetics != null && i < equippedCosmetics.Count ? equippedCosmetics[i] ?? string.Empty : string.Empty;
        }

        public void SetEquipped(Kaos.Cosmetics.CosmeticSlot slot, string id)
        {
            equippedCosmetics ??= new List<string>();
            int i = (int)slot;
            while (equippedCosmetics.Count <= i)
            {
                equippedCosmetics.Add(string.Empty);
            }

            equippedCosmetics[i] = id ?? string.Empty;
        }

        /// <summary>Mini oyunun istatistiği (yoksa oluşturulur).</summary>
        public MinigameStat StatOf(string minigameId)
        {
            foreach (MinigameStat stat in minigames)
            {
                if (stat.id == minigameId)
                {
                    return stat;
                }
            }

            var created = new MinigameStat { id = minigameId };
            minigames.Add(created);
            return created;
        }

        /// <summary>Bir tur bitti: istatistikleri ve XP'yi günceller. <paramref name="place"/> 1 = birinci.</summary>
        public ProgressResult ApplyRound(string minigameId, int place, int playerCount, bool otherHumans)
        {
            int before = Level;
            roundsPlayed++;
            MinigameStat stat = StatOf(minigameId ?? string.Empty);
            stat.played++;
            if (place == 1)
            {
                roundsWon++;
                stat.won++;
            }

            int xp = ProgressRules.XpForRound(place, playerCount, otherHumans);
            totalXp = ProgressRules.AddXp(totalXp, xp);
            int goldGained = ProgressRules.GoldForRound(place, playerCount, otherHumans);
            gold = ProgressRules.AddGold(gold, goldGained);
            return new ProgressResult(xp, before, Level, goldGained);
        }

        /// <summary>Bir maç bitti (final): istatistikleri, galibiyet serisini ve XP'yi günceller.</summary>
        public ProgressResult ApplyMatch(int place, int playerCount, bool otherHumans)
        {
            int before = Level;
            matchesPlayed++;
            if (place == 1)
            {
                matchesWon++;
                matchWinStreak++;
                bestMatchWinStreak = Math.Max(bestMatchWinStreak, matchWinStreak);
            }
            else
            {
                matchWinStreak = 0;
            }

            if (playerCount >= 3 && place >= 1 && place <= 3)
            {
                matchesPodium++;
            }

            int xp = ProgressRules.XpForMatch(place, playerCount, otherHumans);
            totalXp = ProgressRules.AddXp(totalXp, xp);
            int goldGained = ProgressRules.GoldForMatch(place, playerCount, otherHumans);
            gold = ProgressRules.AddGold(gold, goldGained);
            return new ProgressResult(xp, before, Level, goldGained);
        }

        /// <summary>Bozuk ya da elle düzenlenmiş değerleri düzeltir; eski sürümü günceller.</summary>
        public void Sanitize()
        {
            minigames = minigames ?? new List<MinigameStat>();
            minigames.RemoveAll(m => m == null || string.IsNullOrEmpty(m.id));
            foreach (MinigameStat stat in minigames)
            {
                stat.played = Mathf.Max(0, stat.played);
                stat.won = Mathf.Clamp(stat.won, 0, stat.played);
            }

            totalXp = Mathf.Clamp(totalXp, 0, ProgressRules.MaxXp);
            matchesPlayed = Mathf.Max(0, matchesPlayed);
            matchesWon = Mathf.Clamp(matchesWon, 0, matchesPlayed);
            matchesPodium = Mathf.Clamp(matchesPodium, 0, matchesPlayed);
            roundsPlayed = Mathf.Max(0, roundsPlayed);
            roundsWon = Mathf.Clamp(roundsWon, 0, roundsPlayed);
            matchWinStreak = Mathf.Max(0, matchWinStreak);
            bestMatchWinStreak = Mathf.Max(bestMatchWinStreak, matchWinStreak);
            gold = Mathf.Clamp(gold, 0, ProgressRules.MaxGold);
            ownedCosmetics ??= new List<string>();
            ownedCosmetics.RemoveAll(string.IsNullOrEmpty);
            equippedCosmetics ??= new List<string>();
            version = CurrentVersion; // 1 → 2: yeni alanlar varsayılanla (0 altın, boş listeler) gelir.
        }
    }
}
