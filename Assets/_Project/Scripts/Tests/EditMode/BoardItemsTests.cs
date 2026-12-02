using System.Collections.Generic;
using System.Linq;
using Kaos.Board;
using Kaos.Bots;
using Kaos.Match;
using NUnit.Framework;

namespace Kaos.Tests.EditMode
{
    /// <summary>Geliştirme paketi: masa eşyaları, dükkân, Kaos Gemisi haritası ve masada takım sıralaması.</summary>
    public sealed class BoardItemsTests
    {
        /// <summary>0 başlangıç, 1 dükkân, 2-5 altın; halka.</summary>
        private static BoardMap ShopLine()
        {
            var b = new BoardMapBuilder();
            var ids = new List<int> { b.Add(BoardTileType.Start, 0, 0), b.Add(BoardTileType.Shop, 1, 0) };
            for (int i = 2; i <= 9; i++)
            {
                ids.Add(b.Add(BoardTileType.Coin, i, 0, starCandidate: true));
            }

            b.Chain(ids);
            b.Link(ids[ids.Count - 1], ids[0]);
            return b.Build(ids[0]);
        }

        private static void Give(BoardGame game, int player, BoardItem item) =>
            ((List<BoardItem>)game.ItemsOf(player)).Add(item);

        private static void SetCoins(BoardGame game, int player, int coins) =>
            ((Dictionary<int, int>)typeof(BoardGame).GetField("_coins", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .GetValue(game))[player] = coins;

        [Test]
        public void PassingShop_OffersAndBuys()
        {
            var game = new BoardGame(ShopLine(), new[] { 1 }, 1);
            game.BeginPhase();
            game.Roll(3);
            game.Advance();
            Assert.That(game.Phase, Is.EqualTo(BoardPhase.ShopOffer));
            Assert.That(game.AnswerShop(BoardItem.Shield), Is.True);
            Assert.That(game.ItemsOf(1), Is.EqualTo(new[] { BoardItem.Shield }));
            Assert.That(game.CoinsOf(1), Is.EqualTo(BoardRules.StartCoins - BoardItems.Price(BoardItem.Shield)));
            Assert.That(game.Phase, Is.EqualTo(BoardPhase.Moving));
        }

        [Test]
        public void Shop_RejectsTooExpensive_AndSkipsWhenPoor()
        {
            var game = new BoardGame(ShopLine(), new[] { 1 }, 1);
            game.BeginPhase();
            game.Roll(3);
            game.Advance();
            Assert.That(game.AnswerShop(BoardItem.Teleport), Is.False, "10 altınla 12'lik kart alınamaz");
            Assert.That(game.Phase, Is.EqualTo(BoardPhase.ShopOffer));
            Assert.That(game.AnswerShop(BoardItem.None), Is.True);

            var poor = new BoardGame(ShopLine(), new[] { 1 }, 1);
            SetCoins(poor, 1, 2);
            poor.BeginPhase();
            poor.Roll(3);
            poor.Advance();
            Assert.That(poor.Phase, Is.EqualTo(BoardPhase.Moving), "Parası yetmeyene dükkân sorulmaz");
        }

        [Test]
        public void DoubleDice_AllowsUpToTwelve()
        {
            var game = new BoardGame(ShopLine(), new[] { 1 }, 1);
            Give(game, 1, BoardItem.DoubleDice);
            game.BeginPhase();
            Assert.That(game.UseItem(0), Is.True);
            Assert.That(game.HasDoubleDice(1), Is.True);
            Assert.That(game.ItemsOf(1), Is.Empty);
            game.Roll(11);
            Assert.That(game.StepsLeft, Is.EqualTo(11));
            Assert.That(game.HasDoubleDice(1), Is.False, "Bir kez geçerli");
        }

        [Test]
        public void Teleport_LandsThreeToSixBeforeStar()
        {
            var game = new BoardGame(ShopLine(), new[] { 1 }, 5);
            Give(game, 1, BoardItem.Teleport);
            game.BeginPhase();
            Assert.That(game.UseItem(0), Is.True);
            int d = game.Map.Distance(game.NodeOf(1), game.StarNode);
            Assert.That(d, Is.InRange(BoardItems.TeleportMinDistance, BoardItems.TeleportMaxDistance));
            Assert.That(game.LastEvent.Kind, Is.EqualTo(BoardEventKind.Teleported));
            Assert.That(game.Phase, Is.EqualTo(BoardPhase.WaitingRoll), "Işınlandıktan sonra zar atılır");
        }

        [Test]
        public void CoinThief_StealsFromRichest_ShieldBlocks()
        {
            var game = new BoardGame(ShopLine(), new[] { 1, 2, 3 }, 1);
            game.BeginPhase();
            int me = game.CurrentPlayer;
            int[] others = game.Players.Where(p => p != me).ToArray();
            SetCoins(game, others[0], 30);
            Give(game, me, BoardItem.CoinThief);
            Assert.That(game.UseItem(0), Is.True);
            Assert.That(game.LastEvent.Kind, Is.EqualTo(BoardEventKind.ThiefStole));
            Assert.That(game.CoinsOf(others[0]), Is.EqualTo(20));

            Give(game, me, BoardItem.CoinThief);
            Give(game, others[0], BoardItem.Shield);
            Assert.That(game.UseItem(0), Is.True);
            Assert.That(game.LastEvent.Kind, Is.EqualTo(BoardEventKind.ShieldBlocked));
            Assert.That(game.CoinsOf(others[0]), Is.EqualTo(20), "Kalkan çalmayı engeller");
            Assert.That(game.ItemsOf(others[0]), Is.Empty, "Kalkan harcandı");
        }

        [Test]
        public void Shield_IsNotUsable_AndBlocksLossTile()
        {
            var b = new BoardMapBuilder();
            int s = b.Add(BoardTileType.Start, 0, 0);
            int loss = b.Add(BoardTileType.Loss, 1, 0, starCandidate: true);
            b.Link(s, loss);
            b.Link(loss, s);
            var game = new BoardGame(b.Build(s), new[] { 1 }, 1);
            Give(game, 1, BoardItem.Shield);
            game.BeginPhase();
            Assert.That(game.UseItem(0), Is.False);
            game.Roll(1);
            game.Advance();
            game.Advance();
            Assert.That(game.LastEvent.Kind, Is.EqualTo(BoardEventKind.ShieldBlocked));
            Assert.That(game.CoinsOf(1), Is.EqualTo(BoardRules.StartCoins));
        }

        [Test]
        public void KaosShip_IsValidFigureEight()
        {
            BoardMap ship = KaosShipLayout.Create();
            Assert.That(ship.Count, Is.EqualTo(24));
            Assert.That(ship.Nodes.Count(n => n.IsJunction), Is.EqualTo(3));
            Assert.That(ship.Nodes.Count(n => n.Type == BoardTileType.Shop), Is.EqualTo(2));
            Assert.That(BoardMaps.Create(1).Count, Is.EqualTo(24));
            Assert.That(BoardMaps.Create(0).Nodes.Count(n => n.Type == BoardTileType.Shop), Is.EqualTo(2));
        }

        [Test]
        public void FullBotPhases_WithItemsAndShops_AlwaysFinish([Values(0, 1)] int map)
        {
            var players = new[] { 1, 2, 3, 4 };
            for (int seed = 0; seed < 20; seed++)
            {
                var game = new BoardGame(BoardMaps.Create(map), players, seed);
                var random = new System.Random(seed);
                int itemsUsed = 0;
                for (int round = 0; round < 10; round++)
                {
                    game.BeginPhase();
                    int guard = 0;
                    while (game.Phase != BoardPhase.Finished)
                    {
                        Assert.That(++guard, Is.LessThan(800), $"map {map} seed {seed} takıldı ({game.Phase})");
                        switch (game.Phase)
                        {
                            case BoardPhase.WaitingRoll:
                                int slot = BoardBot.ChooseItemToUse(game);
                                if (slot >= 0 && game.UseItem(slot))
                                {
                                    itemsUsed++;
                                    break;
                                }

                                game.Roll();
                                break;
                            case BoardPhase.Moving: game.Advance(); break;
                            case BoardPhase.ChoosingPath: game.ChoosePath(BoardBot.ChoosePath(game, BotLevel.Hard, random)); break;
                            case BoardPhase.StarOffer: game.AnswerStarOffer(true); break;
                            case BoardPhase.ShopOffer:
                                if (!game.AnswerShop(BoardBot.ChooseShopItem(game, BotLevel.Hard, random)))
                                {
                                    game.AnswerShop(BoardItem.None);
                                }

                                break;
                            case BoardPhase.TurnResult: game.EndTurn(); break;
                        }
                    }

                    game.EndPhase();
                    game.AwardMinigame(players.Select((id, i) => new PlayerPlacement(id, i + 1)));
                }

                foreach (int id in players)
                {
                    Assert.That(game.CoinsOf(id), Is.GreaterThanOrEqualTo(0));
                    Assert.That(game.ItemsOf(id).Count, Is.LessThanOrEqualTo(BoardItems.MaxHeld));
                }
            }
        }

        [Test]
        public void TeamBoardRanking_TeamStarsDecide()
        {
            var game = new BoardGame(ShopLine(), new[] { 1, 2, 3, 4 }, 1);
            var stars = (Dictionary<int, int>)typeof(BoardGame)
                .GetField("_stars", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(game);
            stars[1] = 1;
            stars[2] = 1;
            stars[3] = 1;
            var ranking = new TeamBoardRanking(game);
            var groups = ranking.GroupsBestFirst().Select(g => g.ToList()).ToList();
            Assert.That(groups[0], Is.EquivalentTo(new[] { 1, 2 }), "Kırmızı 2 yıldız, Mavi 1");
            Assert.That(ranking.ScoreOf(2), Is.EqualTo(2));
            Assert.That(ranking.TiedLeaderPlayers(), Is.Empty);
        }
    }
}
