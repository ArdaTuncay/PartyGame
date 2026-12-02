using System.Collections.Generic;
using System.Linq;
using Kaos.Match;

namespace Kaos.Minigames
{
    /// <summary>Puan tablosundan tur sıralaması: çok puanlı önce, eşit puanlar aynı sırayı paylaşır (puanlı mini oyunlar için ortak).</summary>
    public static class ScoreRanking
    {
        public static IReadOnlyList<PlayerPlacement> From(IEnumerable<int> players, System.Func<int, float> scoreOf, int decimals = 0)
        {
            return RankingCalculator.FromGroups(players
                .GroupBy(id => System.Math.Round(scoreOf(id), decimals))
                .OrderByDescending(g => g.Key)
                .Select(g => (IEnumerable<int>)g.ToList()));
        }
    }
}
