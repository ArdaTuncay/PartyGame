namespace Kaos.Cosmetics
{
    /// <summary>Kostüm/dükkân ekranının çeviri anahtarları (UI tablosu; F12.6).</summary>
    public static class CosmeticTexts
    {
        public const string Open = "cosmetic.open";                     // Kostüm
        public const string Title = "cosmetic.title";                   // Kostüm Dolabı
        public const string Gold = "cosmetic.gold";                     // Altın: {0}
        public const string SlotBody = "cosmetic.slot_body";            // Karakter
        public const string SlotRightHand = "cosmetic.slot_right";      // Sağ el
        public const string SlotLeftHand = "cosmetic.slot_left";        // Sol el
        public const string SlotHead = "cosmetic.slot_head";            // Başlık
        public const string SlotBack = "cosmetic.slot_back";            // Sırt
        public const string Equipped = "cosmetic.equipped";             // Kuşanıldı
        public const string Equip = "cosmetic.equip";                   // Kuşan
        public const string LockedLevel = "cosmetic.locked_level";      // Seviye {0} gerekli
        public const string Buy = "cosmetic.buy";                       // Satın al: {0} altın
        public const string NotEnoughGold = "cosmetic.not_enough_gold"; // Altın yetmiyor ({0})
        public const string SeasonReward = "cosmetic.season_reward";   // {0} sezonu ödülü · {1} görev puanı
        public const string ComingSoon = "cosmetic.coming_soon";        // Yakında (mağaza)
        public const string Bought = "cosmetic.bought";                 // Satın alındı!
        public const string Back = "cosmetic.back";                     // Geri
        public const string Previous = "cosmetic.previous";             // <
        public const string Next = "cosmetic.next";                     // >
        public const string Unlocked = "cosmetic.unlocked";             // Yeni kostüm açıldı: {0}
        public const string GoldGained = "cosmetic.gold_gained";        // +{0} altın

        /// <summary>Parça adları: cosmetic.item_ + parça kimliği.</summary>
        public const string ItemPrefix = "cosmetic.item_";

        public static readonly string[] All =
        {
            Open, Title, Gold, SlotBody, SlotRightHand, SlotLeftHand, SlotHead, SlotBack, Equipped, Equip, LockedLevel, Buy, NotEnoughGold,
            ComingSoon, Bought, Back, Previous, Next, Unlocked, GoldGained, SeasonReward,
        };

        public static string SlotName(CosmeticSlot slot)
        {
            switch (slot)
            {
                case CosmeticSlot.RightHand: return SlotRightHand;
                case CosmeticSlot.LeftHand: return SlotLeftHand;
                case CosmeticSlot.Head: return SlotHead;
                case CosmeticSlot.Back: return SlotBack;
                default: return SlotBody;
            }
        }
    }
}
