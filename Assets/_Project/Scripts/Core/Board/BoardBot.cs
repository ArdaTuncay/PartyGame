using System;
using System.Collections.Generic;
using Kaos.Bots;

namespace Kaos.Board
{
    /// <summary>
    /// Masa kararları (bot ve süresi dolan insan için): yol ayrımında yıldıza en yakın yolu seçer, altını yetiyorsa yıldız alır.
    /// Kolay bot bazen rastgele yol seçer. Unity'ye bağlı değildir.
    /// </summary>
    public static class BoardBot
    {
        /// <summary>Kolay botun yolu rastgele seçme olasılığı.</summary>
        public const double EasyRandomPathChance = 0.4;

        public static int ChoosePath(BoardGame game, BotLevel level, Random random)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            int count = game.PathOptions.Count;
            if (count == 0)
            {
                return 0;
            }

            if (level == BotLevel.Easy && random != null && random.NextDouble() < EasyRandomPathChance)
            {
                return random.Next(count);
            }

            int best = 0;
            int bestDistance = int.MaxValue;
            for (int i = 0; i < count; i++)
            {
                int distance = game.Map.Distance(game.PathOptions[i], game.StarNode);
                if (distance >= 0 && distance < bestDistance)
                {
                    best = i;
                    bestDistance = distance;
                }
            }

            return best;
        }

        /// <summary>Yıldız teklifine yanıt: yıldız kazanmanın tek yolu olduğu için her zaman evet.</summary>
        public static bool WantsStar(BoardGame game) => game != null;

        /// <summary>
        /// Dükkân kararı: yıldıza yakınken yıldız parasını korur; uzaksa Işınlanma/Çift Zar, zengin rakip varsa Hırsız, parası boldsa Kalkan alır.
        /// Kolay bot yarı yarıya rastgele davranır. Alınmayacaksa None.
        /// </summary>
        public static BoardItem ChooseShopItem(BoardGame game, BotLevel level, Random random)
        {
            int me = game.CurrentPlayer;
            int coins = game.CoinsOf(me);
            int distance = game.Map.Distance(game.NodeOf(me), game.StarNode);
            bool Affordable(BoardItem item) => coins >= BoardItems.Price(item);

            if (level == BotLevel.Easy && random != null && random.NextDouble() < 0.5)
            {
                BoardItem pick = BoardItems.ShopStock[random.Next(BoardItems.ShopStock.Length)];
                return Affordable(pick) && random.NextDouble() < 0.6 ? pick : BoardItem.None;
            }

            // Yıldız yakınsa ve alışveriş yıldız parasını bozacaksa geç.
            bool savingForStar = distance >= 0 && distance <= 8 && coins < BoardRules.StarPrice + BoardItems.CheapestPrice;
            if (savingForStar)
            {
                return BoardItem.None;
            }

            if (distance > 10 && Affordable(BoardItem.Teleport))
            {
                return BoardItem.Teleport;
            }

            if (distance > 6 && Affordable(BoardItem.DoubleDice))
            {
                return BoardItem.DoubleDice;
            }

            if (RichestRivalCoins(game, me) >= 15 && Affordable(BoardItem.CoinThief))
            {
                return BoardItem.CoinThief;
            }

            if (!Has(game, me, BoardItem.Shield) && coins >= BoardRules.StarPrice + BoardItems.Price(BoardItem.Shield))
            {
                return BoardItem.Shield;
            }

            return BoardItem.None;
        }

        /// <summary>Zardan önce kullanılacak eşyanın yuvası; kullanmayacaksa -1.</summary>
        public static int ChooseItemToUse(BoardGame game)
        {
            int me = game.CurrentPlayer;
            IReadOnlyList<BoardItem> items = game.ItemsOf(me);
            int distance = game.Map.Distance(game.NodeOf(me), game.StarNode);
            for (int i = 0; i < items.Count; i++)
            {
                switch (items[i])
                {
                    case BoardItem.Teleport when distance > 8:
                        return i;
                    case BoardItem.DoubleDice when distance > 5 && !game.HasDoubleDice(me):
                        return i;
                    case BoardItem.CoinThief when RichestRivalCoins(game, me) >= 8:
                        return i;
                }
            }

            return -1;
        }

        private static bool Has(BoardGame game, int player, BoardItem item)
        {
            foreach (BoardItem held in game.ItemsOf(player))
            {
                if (held == item)
                {
                    return true;
                }
            }

            return false;
        }

        private static int RichestRivalCoins(BoardGame game, int player)
        {
            int best = 0;
            foreach (int id in game.Players)
            {
                if (id != player)
                {
                    best = Math.Max(best, game.CoinsOf(id));
                }
            }

            return best;
        }
    }
}
