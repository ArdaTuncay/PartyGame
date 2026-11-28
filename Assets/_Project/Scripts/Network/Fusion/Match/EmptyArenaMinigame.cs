using System.Collections.Generic;
using System.Linq;
using Kaos.Match;

namespace Kaos.Network.Match
{
    /// <summary>
    /// Test mini oyunu "Boş Arena" (F04 Bölüm 2): süre (tanımda 5 sn) dolunca rastgele bir sıralama verir.
    /// Maç akışını ağda baştan sona denemek içindir; gerçek oyun kuralı yoktur. Yalnızca host'ta çalışır.
    /// </summary>
    public sealed class EmptyArenaMinigame : MinigameBase
    {
        protected override IReadOnlyList<PlayerPlacement> BuildRanking(bool timeUp)
        {
            // UnityEngine.Random: art arda turlarda birbirine yakın tohumlarla benzer sıra çıkmasın.
            List<int> order = Tracker.Alive.OrderBy(_ => UnityEngine.Random.value).ToList();
            return RankingCalculator.FromGroups(order.Select(id => new[] { id }));
        }
    }
}
