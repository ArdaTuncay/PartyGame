using System;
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
    }
}
