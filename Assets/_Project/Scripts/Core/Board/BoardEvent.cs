namespace Kaos.Board
{
    /// <summary>Masada olan bir şey (ekranda duyurulur). Ağda tek tek alanlar olarak gider; sayılar sabit kalmalı.</summary>
    public enum BoardEventKind
    {
        None = 0,
        Rolled = 1,
        CoinTile = 2,
        LossTile = 3,
        StarBought = 4,
        StarTooExpensive = 5,
        StarDeclined = 6,
        LuckyCoins = 10,
        LuckySteal = 11,
        LuckyExtraRoll = 12,
        LuckyItem = 13,
        TrapLoseCoins = 20,
        TrapPayRival = 21,
        ChaosSwap = 30,
        ChaosStarMoved = 31,
        ChaosEveryoneCoins = 32,
        ChaosShareCoins = 33,
        StartTile = 40,
        ShopTile = 41,
        ItemBought = 50,
        ItemUsed = 51,
        ShieldBlocked = 52,
        Teleported = 53,
        ThiefStole = 54,
    }

    /// <summary>Bir masa olayı: kim, (varsa) kiminle, kaç altın/adım.</summary>
    public readonly struct BoardEvent
    {
        public readonly BoardEventKind Kind;
        public readonly int PlayerId;
        public readonly int OtherPlayerId;
        public readonly int Amount;

        public BoardEvent(BoardEventKind kind, int playerId, int otherPlayerId = 0, int amount = 0)
        {
            Kind = kind;
            PlayerId = playerId;
            OtherPlayerId = otherPlayerId;
            Amount = amount;
        }

        public override string ToString() => $"{Kind} P{PlayerId} other={OtherPlayerId} amount={Amount}";
    }
}
