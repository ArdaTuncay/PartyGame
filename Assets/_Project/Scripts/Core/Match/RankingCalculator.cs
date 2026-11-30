using System;
using System.Collections.Generic;
using System.Linq;

namespace Kaos.Match
{
    /// <summary>
    /// Tur sıralamasını "standart yarışma sıralaması" ile hesaplar (vizyon Bölüm 4):
    /// iki kişi aynı anda 3. olursa ikisi de 3. olur ve 1'er puan alır; arkalarından gelen 5. olur (4. yoktur).
    /// Unity'ye bağlı değildir; ağda yalnızca host çağırır.
    /// </summary>
    public static class RankingCalculator
    {
        /// <summary>
        /// Gruplardan sıralama: ilk grup en iyisidir; bir gruptaki oyuncular berabere sayılır.
        /// Örnek: [[A], [B, C], [D]] → A 1., B ve C 2., D 4.
        /// </summary>
        public static IReadOnlyList<PlayerPlacement> FromGroups(IEnumerable<IEnumerable<int>> groupsBestFirst)
        {
            if (groupsBestFirst == null)
            {
                throw new ArgumentNullException(nameof(groupsBestFirst));
            }

            var result = new List<PlayerPlacement>();
            var seen = new HashSet<int>();
            int nextPlace = 1;

            foreach (IEnumerable<int> group in groupsBestFirst)
            {
                int[] players = group?.ToArray() ?? throw new ArgumentException("Grup boş (null) olamaz.");
                if (players.Length == 0)
                {
                    throw new ArgumentException("Sıralamada boş grup olamaz.");
                }

                foreach (int playerId in players)
                {
                    if (!seen.Add(playerId))
                    {
                        throw new ArgumentException($"Oyuncu {playerId} sıralamada birden fazla kez geçiyor.");
                    }

                    result.Add(new PlayerPlacement(playerId, nextPlace));
                }

                // Berabere olanlar kadar sıra atlanır: 2 kişi 2. ise sonraki 4. olur.
                nextPlace += players.Length;
            }

            return result;
        }

        /// <summary>
        /// Eleme kaydından sıralama: ayakta kalanlar en iyi (birden fazlaysa berabere 1.),
        /// sonra en geç elenenden en erken elenene. Aynı tick'te elenenler aynı sırayı paylaşır.
        /// </summary>
        public static IReadOnlyList<PlayerPlacement> FromEliminations(
            IEnumerable<int> survivors, IEnumerable<EliminationRecord> eliminations)
        {
            if (survivors == null)
            {
                throw new ArgumentNullException(nameof(survivors));
            }

            if (eliminations == null)
            {
                throw new ArgumentNullException(nameof(eliminations));
            }

            var groups = new List<IEnumerable<int>>();
            int[] alive = survivors.ToArray();
            if (alive.Length > 0)
            {
                groups.Add(alive);
            }

            IEnumerable<IEnumerable<int>> eliminatedGroups = eliminations
                .GroupBy(record => record.Tick)
                .OrderByDescending(byTick => byTick.Key)
                .Select(byTick => byTick.Select(record => record.PlayerId));
            groups.AddRange(eliminatedGroups);

            return FromGroups(groups);
        }
    }
}
