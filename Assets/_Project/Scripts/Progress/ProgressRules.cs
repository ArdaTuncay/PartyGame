using System;

namespace Kaos.Progress
{
    /// <summary>
    /// Deneyim (XP) ve seviye kuralları (F16.2). Maç oynadıkça XP kazanılır; seviye yalnızca görünüş (kostüm) açar, oynanışa avantaj vermez.
    /// Yalnızca botlarla oynanan turlar ve maçlar yarım XP verir (XP çiftliği cazip olmasın). Unity'ye bağlı değildir.
    /// </summary>
    public static class ProgressRules
    {
        public const int MaxLevel = 100;

        // Tur: taban + yenilen rakip başına bonus + birincilik bonusu.
        public const int RoundBaseXp = 10;
        public const int RoundBeatenBonusXp = 5;
        public const int RoundWinBonusXp = 10;

        // Maç: bitirme + sıraya göre bonus.
        public const int MatchBaseXp = 25;
        public const int MatchFirstBonusXp = 50;
        public const int MatchSecondBonusXp = 25;
        public const int MatchThirdBonusXp = 10;

        /// <summary>Yalnızca botlara karşı oynanan tur/maçın XP çarpanı.</summary>
        public const float BotsOnlyMultiplier = 0.5f;

        /// <summary>XP'nin üst sınırı: son seviyeye ulaşmak için gereken toplam XP.</summary>
        public static int MaxXp => XpToReach(MaxLevel);

        /// <summary>Bir turdan kazanılan XP. Sıra 1 = birinci; sıra, oyuncu sayısı kadar yenilmiş rakip sayısını belirler.</summary>
        public static int XpForRound(int place, int playerCount, bool otherHumans)
        {
            if (place < 1 || playerCount < 1)
            {
                return 0;
            }

            int beaten = Math.Max(0, playerCount - Math.Min(place, playerCount));
            int xp = RoundBaseXp + beaten * RoundBeatenBonusXp + (place == 1 ? RoundWinBonusXp : 0);
            return Scale(xp, otherHumans);
        }

        /// <summary>Bir maçın sonunda kazanılan XP (maçı bitirmek + ilk üç sıra bonusu; 2 kişilik maçta ikincilik bonusu yok).</summary>
        public static int XpForMatch(int place, int playerCount, bool otherHumans)
        {
            if (place < 1 || playerCount < 1)
            {
                return 0;
            }

            int bonus = 0;
            if (place == 1)
            {
                bonus = MatchFirstBonusXp;
            }
            else if (playerCount >= 3 && place == 2)
            {
                bonus = MatchSecondBonusXp;
            }
            else if (playerCount >= 4 && place == 3)
            {
                bonus = MatchThirdBonusXp;
            }

            return Scale(MatchBaseXp + bonus, otherHumans);
        }

        private static int Scale(int xp, bool otherHumans)
        {
            return otherHumans ? xp : Math.Max(1, (int)(xp * BotsOnlyMultiplier));
        }

        // Altın (karar 2026-12-01 #5): kostüm satın almak için; oynanışa etkisi yoktur.
        public const int RoundBaseGold = 5;
        public const int RoundBeatenBonusGold = 2;
        public const int RoundWinBonusGold = 5;
        public const int MatchBaseGold = 20;
        public const int MatchFirstBonusGold = 30;
        public const int MatchSecondBonusGold = 15;
        public const int MatchThirdBonusGold = 5;

        /// <summary>Altının üst sınırı (bozuk dosya ya da taşma olmasın).</summary>
        public const int MaxGold = 999999;

        /// <summary>Bir turdan kazanılan altın (XP gibi: yalnızca botlarla oynanırsa yarısı).</summary>
        public static int GoldForRound(int place, int playerCount, bool otherHumans)
        {
            if (place < 1 || playerCount < 1)
            {
                return 0;
            }

            int beaten = Math.Max(0, playerCount - Math.Min(place, playerCount));
            int gold = RoundBaseGold + beaten * RoundBeatenBonusGold + (place == 1 ? RoundWinBonusGold : 0);
            return Scale(gold, otherHumans);
        }

        /// <summary>Bir maçın sonunda kazanılan altın.</summary>
        public static int GoldForMatch(int place, int playerCount, bool otherHumans)
        {
            if (place < 1 || playerCount < 1)
            {
                return 0;
            }

            int bonus = 0;
            if (place == 1)
            {
                bonus = MatchFirstBonusGold;
            }
            else if (playerCount >= 3 && place == 2)
            {
                bonus = MatchSecondBonusGold;
            }
            else if (playerCount >= 4 && place == 3)
            {
                bonus = MatchThirdBonusGold;
            }

            return Scale(MatchBaseGold + bonus, otherHumans);
        }

        /// <summary>Altın ekler; üst sınırı aşmaz.</summary>
        public static int AddGold(int current, int gained)
        {
            long sum = (long)Math.Max(0, current) + Math.Max(0, gained);
            return (int)Math.Min(sum, MaxGold);
        }

        /// <summary>XP ekler; üst sınırı aşmaz.</summary>
        public static int AddXp(int current, int gained)
        {
            long sum = (long)Math.Max(0, current) + Math.Max(0, gained);
            return (int)Math.Min(sum, MaxXp);
        }

        /// <summary>Bu seviyeye ulaşmak için gereken toplam XP (seviye 1 = 0). Her seviye bir öncekinden 50 XP daha pahalıdır (100, 150, 200...).</summary>
        public static int XpToReach(int level)
        {
            int l = Math.Max(1, Math.Min(level, MaxLevel)) - 1;
            return 100 * l + 25 * l * (l - 1);
        }

        /// <summary>Toplam XP'ye göre seviye (1-100).</summary>
        public static int LevelFor(int totalXp)
        {
            int level = 1;
            while (level < MaxLevel && XpToReach(level + 1) <= totalXp)
            {
                level++;
            }

            return level;
        }

        /// <summary>Seviye içindeki ilerleme: bu seviyede kazanılan XP ve sonraki seviye için gereken XP (son seviyede ikisi de 0).</summary>
        public static (int Level, int XpInto, int XpNeeded) Progress(int totalXp)
        {
            int level = LevelFor(totalXp);
            if (level >= MaxLevel)
            {
                return (level, 0, 0);
            }

            int start = XpToReach(level);
            return (level, totalXp - start, XpToReach(level + 1) - start);
        }
    }
}
