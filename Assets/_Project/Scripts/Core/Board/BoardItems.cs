namespace Kaos.Board
{
    /// <summary>Kaos Turnuvası eşyası (geliştirme paketi 2026-12-02). Ağda sayı olarak gider; sıra sabit kalmalı.</summary>
    public enum BoardItem
    {
        None = 0,

        /// <summary>Bir sonraki zar iki zar (2-12).</summary>
        DoubleDice = 1,

        /// <summary>Yıldızın 3-6 kare önündeki bir kareye ışınlar (sonra zar atılır).</summary>
        Teleport = 2,

        /// <summary>En zengin rakipten 10 altın çalar.</summary>
        CoinThief = 3,

        /// <summary>Bir sonraki kötü olayı (kayıp karesi, tuzak, çalınma) engeller; kendiliğinden çalışır, kullanılmaz.</summary>
        Shield = 4,
    }

    /// <summary>Eşya fiyatları ve kuralları.</summary>
    public static class BoardItems
    {
        /// <summary>Bir oyuncunun aynı anda taşıyabileceği en fazla eşya.</summary>
        public const int MaxHeld = 2;

        public const int ThiefAmount = 10;
        public const int TeleportMinDistance = 3;
        public const int TeleportMaxDistance = 6;

        /// <summary>Dükkânda satılanlar (sırayla).</summary>
        public static readonly BoardItem[] ShopStock = { BoardItem.DoubleDice, BoardItem.Teleport, BoardItem.CoinThief, BoardItem.Shield };

        public static int Price(BoardItem item) => item switch
        {
            BoardItem.DoubleDice => 8,
            BoardItem.Teleport => 12,
            BoardItem.CoinThief => 10,
            BoardItem.Shield => 6,
            _ => 0,
        };

        /// <summary>Kullanılan (etkin) eşya mı? Kalkan kendiliğinden çalışır.</summary>
        public static bool IsUsable(BoardItem item) => item == BoardItem.DoubleDice || item == BoardItem.Teleport || item == BoardItem.CoinThief;

        public static int CheapestPrice
        {
            get
            {
                int min = int.MaxValue;
                foreach (BoardItem item in ShopStock)
                {
                    min = System.Math.Min(min, Price(item));
                }

                return min;
            }
        }
    }
}
