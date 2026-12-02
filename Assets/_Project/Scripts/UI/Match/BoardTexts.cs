using Kaos.Board;

namespace Kaos.UI
{
    /// <summary>
    /// Kaos Turnuvası masa ekranının çeviri anahtarları (UI tablosu). Olay metinlerinde {0} = oyuncu, {1} = miktar, {2} = diğer oyuncu.
    /// </summary>
    public static class BoardTexts
    {
        public const string RoundTitle = "board.round_title";         // Kaos Turnuvası — Tur {0} / {1}
        public const string TurnOf = "board.turn_of";                 // Sıra: {0}
        public const string YourTurn = "board.your_turn";             // Sıra sende, {0}!
        public const string RollHint = "board.roll_hint";             // {0}: Zar at
        public const string PathHint = "board.path_hint";             // Sağ/Sol: yol seç · {0}: onayla
        public const string ChoosingPath = "board.choosing_path";     // {0} yol seçiyor...
        public const string StarOffer = "board.star_offer";           // Yıldız alınsın mı? ({0} altın)
        public const string StarHint = "board.star_hint";             // {0}: Evet · {1}: Hayır
        public const string Thinking = "board.thinking";              // {0} düşünüyor...
        public const string Seconds = "board.seconds";                // {0} sn
        public const string Stars = "board.stars";                    // Yıldız: {0}
        public const string Coins = "board.coins";                    // Altın: {0}
        public const string NextMinigame = "board.next_minigame";     // Sıradaki: mini oyun!
        public const string StarPrice = "board.star_price";           // Yıldız: {0} altın

        public const string EvCoin = "board.ev.coin";
        public const string EvLoss = "board.ev.loss";
        public const string EvStarBought = "board.ev.star_bought";
        public const string EvStarExpensive = "board.ev.star_expensive";
        public const string EvStarDeclined = "board.ev.star_declined";
        public const string EvLuckyCoins = "board.ev.lucky_coins";
        public const string EvLuckySteal = "board.ev.lucky_steal";
        public const string EvLuckyExtra = "board.ev.lucky_extra";
        public const string EvTrapLose = "board.ev.trap_lose";
        public const string EvTrapPay = "board.ev.trap_pay";
        public const string EvChaosSwap = "board.ev.chaos_swap";
        public const string EvChaosStar = "board.ev.chaos_star";
        public const string EvChaosEveryone = "board.ev.chaos_everyone";
        public const string EvChaosShare = "board.ev.chaos_share";
        public const string EvStart = "board.ev.start";
        public const string EvShop = "board.ev.shop";
        public const string EvItemBought = "board.ev.item_bought";
        public const string EvItemUsed = "board.ev.item_used";
        public const string EvShield = "board.ev.shield";
        public const string EvTeleported = "board.ev.teleported";
        public const string EvThief = "board.ev.thief";
        public const string EvLuckyItem = "board.ev.lucky_item";

        public const string UseItemHint = "board.use_item_hint";     // {0}: {1} kullan (Sağ/Sol: değiştir)
        public const string ShopHint = "board.shop_hint";           // Dükkân: {0} · Sağ/Sol: seç · {1}: Al · {2}: Geç
        public const string ShopItem = "board.shop_item";           // {0} ({1} altın)
        public const string ShopSkip = "board.shop_skip";           // Hiçbir şey alma
        public const string Shopping = "board.shopping";            // {0} dükkânda...

        /// <summary>Eşyanın çeviri anahtarı.</summary>
        public static string ItemName(BoardItem item) => item switch
        {
            BoardItem.DoubleDice => "board.item.double_dice",
            BoardItem.Teleport => "board.item.teleport",
            BoardItem.CoinThief => "board.item.coin_thief",
            BoardItem.Shield => "board.item.shield",
            _ => "board.item.none",
        };

        /// <summary>Olayın miktarı aslında eşya numarası mı?</summary>
        public static bool IsItemEvent(BoardEventKind kind) =>
            kind == BoardEventKind.ItemBought || kind == BoardEventKind.ItemUsed || kind == BoardEventKind.LuckyItem ||
            kind == BoardEventKind.Teleported;

        /// <summary>Olayın metin anahtarı; ekranda duyurulmayan olaylar (zar) için null.</summary>
        public static string EventKey(BoardEventKind kind) => kind switch
        {
            BoardEventKind.CoinTile => EvCoin,
            BoardEventKind.LossTile => EvLoss,
            BoardEventKind.StarBought => EvStarBought,
            BoardEventKind.StarTooExpensive => EvStarExpensive,
            BoardEventKind.StarDeclined => EvStarDeclined,
            BoardEventKind.LuckyCoins => EvLuckyCoins,
            BoardEventKind.LuckySteal => EvLuckySteal,
            BoardEventKind.LuckyExtraRoll => EvLuckyExtra,
            BoardEventKind.TrapLoseCoins => EvTrapLose,
            BoardEventKind.TrapPayRival => EvTrapPay,
            BoardEventKind.ChaosSwap => EvChaosSwap,
            BoardEventKind.ChaosStarMoved => EvChaosStar,
            BoardEventKind.ChaosEveryoneCoins => EvChaosEveryone,
            BoardEventKind.ChaosShareCoins => EvChaosShare,
            BoardEventKind.StartTile => EvStart,
            BoardEventKind.ShopTile => EvShop,
            BoardEventKind.ItemBought => EvItemBought,
            BoardEventKind.ItemUsed => EvItemUsed,
            BoardEventKind.ShieldBlocked => EvShield,
            BoardEventKind.Teleported => EvTeleported,
            BoardEventKind.ThiefStole => EvThief,
            BoardEventKind.LuckyItem => EvLuckyItem,
            _ => null,
        };

        /// <summary>Olay iyi mi kötü mü (renk için): 1 iyi, -1 kötü, 0 nötr/kaos.</summary>
        public static int Mood(BoardEventKind kind) => kind switch
        {
            BoardEventKind.CoinTile or BoardEventKind.StarBought or BoardEventKind.LuckyCoins or BoardEventKind.LuckySteal
                or BoardEventKind.LuckyExtraRoll or BoardEventKind.LuckyItem or BoardEventKind.ItemBought or BoardEventKind.ShieldBlocked
                or BoardEventKind.ThiefStole => 1,
            BoardEventKind.LossTile or BoardEventKind.TrapLoseCoins or BoardEventKind.TrapPayRival
                or BoardEventKind.StarTooExpensive => -1,
            _ => 0,
        };

        /// <summary>Tüm anahtarlar (testler için).</summary>
        public static readonly string[] All =
        {
            RoundTitle, TurnOf, YourTurn, RollHint, PathHint, ChoosingPath, StarOffer, StarHint, Thinking, Seconds, Stars, Coins,
            NextMinigame, StarPrice,
            EvCoin, EvLoss, EvStarBought, EvStarExpensive, EvStarDeclined, EvLuckyCoins, EvLuckySteal, EvLuckyExtra,
            EvTrapLose, EvTrapPay, EvChaosSwap, EvChaosStar, EvChaosEveryone, EvChaosShare, EvStart,
            EvShop, EvItemBought, EvItemUsed, EvShield, EvTeleported, EvThief, EvLuckyItem, UseItemHint, ShopHint, ShopItem, ShopSkip, Shopping,
            "board.item.double_dice", "board.item.teleport", "board.item.coin_thief", "board.item.shield", "board.item.none",
        };
    }
}
