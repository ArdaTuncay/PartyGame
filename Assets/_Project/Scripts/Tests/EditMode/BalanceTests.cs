using System.Linq;
using Kaos.Board;
using Kaos.Bots;
using Kaos.Match;
using Kaos.Minigames.Yanki;
using NUnit.Framework;

namespace Kaos.Tests.EditMode
{
    /// <summary>Geliştirme paketi 3. grup: Yankı eşitlik bozucu, zor masa botunun riskli yol değerlendirmesi.</summary>
    public sealed class BalanceTests
    {
        [Test]
        public void Yanki_SurvivorsRankedByFewestHits_EliminatedKeepOrder()
        {
            var ranking = new[] { new PlayerPlacement(1, 1), new PlayerPlacement(2, 1), new PlayerPlacement(3, 1), new PlayerPlacement(4, 4) };
            var hits = new System.Collections.Generic.Dictionary<int, int> { { 1, 3 }, { 2, 0 }, { 3, 3 }, { 4, 0 } };
            var result = YankiRules.BreakSurvivorTies(ranking, id => hits[id]).ToDictionary(p => p.PlayerId, p => p.Place);
            Assert.That(result[2], Is.EqualTo(1));
            Assert.That(result[1], Is.EqualTo(2));
            Assert.That(result[3], Is.EqualTo(2));
            Assert.That(result[4], Is.EqualTo(4));
        }

        [Test]
        public void HardBoardBot_AvoidsTrapPathWhenDistancesAreClose()
        {
            // Başlangıç → ayrım → [tuzaklı kısa yol (2 kare), güvenli yol (3 kare)] → yıldız.
            var b = new BoardMapBuilder();
            int start = b.Add(BoardTileType.Start, 0, 0);
            int junction = b.Add(BoardTileType.Coin, 1, 0);
            int t1 = b.Add(BoardTileType.Trap, 2, 1);
            int t2 = b.Add(BoardTileType.Trap, 3, 1);
            int s1 = b.Add(BoardTileType.Coin, 2, -1);
            int s2 = b.Add(BoardTileType.Lucky, 3, -1);
            int s3 = b.Add(BoardTileType.Coin, 4, -1);
            int star = b.Add(BoardTileType.Coin, 5, 0, starCandidate: true);
            b.Link(start, junction);
            b.Link(junction, t1);
            b.Link(junction, s1);
            b.Chain(new[] { t1, t2, star });
            b.Chain(new[] { s1, s2, s3, star });
            b.Link(star, start);
            var game = new BoardGame(b.Build(start), new[] { 1 }, 1);
            game.BeginPhase();
            game.Roll(3);
            game.Advance();
            game.Advance();
            Assert.That(game.Phase, Is.EqualTo(BoardPhase.ChoosingPath));
            Assert.That(BoardBot.ChoosePath(game, BotLevel.Medium, null), Is.EqualTo(0), "Orta bot kısa yolu seçer");
            Assert.That(BoardBot.ChoosePath(game, BotLevel.Hard, null), Is.EqualTo(1), "Zor bot tuzaklı yoldan kaçınır");
        }
    }
}
