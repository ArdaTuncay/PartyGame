using System;
using System.Collections.Generic;
using System.Linq;
using Kaos.Match;

namespace Kaos.Board
{
    /// <summary>
    /// Kaos Turnuvası'nda takım modu (geliştirme paketi 2026-12-02): oyuncular kendi yıldız ve altınını toplar, takımın sırası
    /// iki üyenin yıldız toplamına, eşitlikte altın toplamına göredir. Takımlar klasik moddaki gibi: katılma sırasına göre 1-2. Kırmızı, 3-4. Mavi.
    /// </summary>
    public sealed class TeamBoardRanking : ITeamRanking
    {
        private readonly BoardGame _game;
        private readonly List<List<int>> _teams;

        public TeamBoardRanking(BoardGame game)
        {
            _game = game ?? throw new ArgumentNullException(nameof(game));
            if (game.Players.Count != TeamRanking.RequiredPlayers)
            {
                throw new ArgumentException($"Takım modu {TeamRanking.RequiredPlayers} oyuncu ister.");
            }

            _teams = new List<List<int>>
            {
                game.Players.Take(TeamRanking.TeamSize).ToList(),
                game.Players.Skip(TeamRanking.TeamSize).ToList(),
            };
        }

        public BoardGame Game => _game;

        public int TeamStars(int team) => _teams[team].Sum(_game.StarsOf);

        public int TeamCoins(int team) => _teams[team].Sum(_game.CoinsOf);

        public int TeamIndexOf(int playerId) => _teams[0].Contains(playerId) ? 0 : _teams[1].Contains(playerId) ? 1 : -1;

        public IReadOnlyList<int> TeamOf(int playerId)
        {
            int team = TeamIndexOf(playerId);
            return team < 0 ? new[] { playerId } : _teams[team];
        }

        public IEnumerable<IEnumerable<int>> GroupsBestFirst()
        {
            return Enumerable.Range(0, _teams.Count)
                .GroupBy(t => (TeamStars(t), TeamCoins(t)))
                .OrderByDescending(g => g.Key.Item1)
                .ThenByDescending(g => g.Key.Item2)
                .Select(g => (IEnumerable<int>)g.SelectMany(t => _teams[t]).ToList());
        }

        public int ScoreOf(int playerId)
        {
            int team = TeamIndexOf(playerId);
            return team < 0 ? _game.StarsOf(playerId) : TeamStars(team);
        }

        public IReadOnlyList<int> TiedLeaderPlayers()
        {
            bool tied = TeamStars(0) == TeamStars(1) && TeamCoins(0) == TeamCoins(1);
            return tied ? _game.Players.ToList() : (IReadOnlyList<int>)Array.Empty<int>();
        }
    }
}
