using System;
using System.Collections.Generic;
using System.Linq;

namespace Kaos.Match
{
    /// <summary>Takımlı sıralama: takım arkadaşları ve final düellosu gereken oyuncular.</summary>
    public interface ITeamRanking : IMatchRanking
    {
        /// <summary>Oyuncunun takımı (kendisi dahil).</summary>
        IReadOnlyList<int> TeamOf(int playerId);

        /// <summary>Birinci takımlar puanca berabereyse o takımların bütün oyuncuları; değilse boş.</summary>
        IReadOnlyList<int> TiedLeaderPlayers();
    }

    /// <summary>
    /// Takım modu (B2, karar 2026-12-02): 4 oyunculu maçta katılma sırasına göre 1-2. oyuncular Kırmızı (0), 3-4. oyuncular Mavi (1) takım.
    /// Takımın puanı iki üyenin puanlarının toplamıdır; takım arkadaşları genel sıralamada aynı sırayı paylaşır.
    /// </summary>
    public sealed class TeamRanking : ITeamRanking
    {
        public const int TeamSize = 2;
        public const int RequiredPlayers = 4;

        private readonly MatchScoreboard _scoreboard;
        private readonly List<List<int>> _teams;

        public TeamRanking(MatchScoreboard scoreboard)
        {
            _scoreboard = scoreboard ?? throw new ArgumentNullException(nameof(scoreboard));
            if (scoreboard.Players.Count != RequiredPlayers)
            {
                throw new ArgumentException($"Takım modu {RequiredPlayers} oyuncu ister ({scoreboard.Players.Count} verildi).");
            }

            _teams = new List<List<int>>
            {
                scoreboard.Players.Take(TeamSize).ToList(),
                scoreboard.Players.Skip(TeamSize).ToList(),
            };
        }

        /// <summary>Katılma sırasına göre takım numarası (0 Kırmızı, 1 Mavi).</summary>
        public static int TeamOfIndex(int playerIndex) => playerIndex < TeamSize ? 0 : 1;

        public IReadOnlyList<IReadOnlyList<int>> Teams => _teams;

        public int TeamIndexOf(int playerId) => _teams[0].Contains(playerId) ? 0 : _teams[1].Contains(playerId) ? 1 : -1;

        public int TeamPoints(int team) => _teams[team].Sum(_scoreboard.PointsOf);

        public IReadOnlyList<int> TeamOf(int playerId)
        {
            int team = TeamIndexOf(playerId);
            return team < 0 ? new[] { playerId } : _teams[team];
        }

        public IEnumerable<IEnumerable<int>> GroupsBestFirst()
        {
            // Aynı puandaki takımlar tek grupta (berabere); grup içinde katılma sırası korunur.
            return Enumerable.Range(0, _teams.Count)
                .GroupBy(TeamPoints)
                .OrderByDescending(g => g.Key)
                .Select(g => (IEnumerable<int>)g.SelectMany(t => _teams[t]).ToList());
        }

        public int ScoreOf(int playerId)
        {
            int team = TeamIndexOf(playerId);
            return team < 0 ? _scoreboard.PointsOf(playerId) : TeamPoints(team);
        }

        public IReadOnlyList<int> TiedLeaderPlayers()
        {
            return TeamPoints(0) == TeamPoints(1) ? _scoreboard.Players.ToList() : (IReadOnlyList<int>)Array.Empty<int>();
        }
    }
}
