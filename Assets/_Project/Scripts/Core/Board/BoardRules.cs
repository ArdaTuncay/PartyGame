namespace Kaos.Board
{
    /// <summary>
    /// Kaos Turnuvası sayıları (karar 2026-12-02; oynayınca ayarlanır). Ağda yalnızca host kullanır,
    /// ama ekranlar da aynı sayıları gösterdiği için tek yerde tutulur.
    /// </summary>
    public static class BoardRules
    {
        public const int StartCoins = 10;
        public const int StarPrice = 20;
        public const int CoinTileAmount = 3;
        public const int LossTileAmount = 3;
        public const int MinDice = 1;
        public const int MaxDice = 6;

        public const int LuckyCoinsMin = 6;
        public const int LuckyCoinsMax = 10;
        public const int LuckyStealAmount = 5;
        public const int TrapLoseMin = 5;
        public const int TrapLoseMax = 8;
        public const int TrapPayAmount = 5;
        public const int ChaosEveryoneAmount = 5;

        /// <summary>Yıldız, başlangıçta başlangıç karesinden en az bu kadar uzağa konur (ilk turda kapılmasın).</summary>
        public const int FirstStarMinDistance = 8;

        /// <summary>Bir turda kazanılan mini oyun altını (sıra numarasına göre; beraberlikte aynı sıra aynı altını alır).</summary>
        public static int MinigameCoins(int place)
        {
            switch (place)
            {
                case 1: return 10;
                case 2: return 6;
                case 3: return 3;
                case 4: return 1;
                default: return 0;
            }
        }
    }
}
