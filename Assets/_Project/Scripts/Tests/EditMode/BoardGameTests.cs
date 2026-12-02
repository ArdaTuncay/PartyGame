using System;
using System.Collections.Generic;
using System.Linq;
using Kaos.Board;
using Kaos.Bots;
using Kaos.Match;
using NUnit.Framework;
using UnityEngine;

namespace Kaos.Tests.EditMode
{
    /// <summary>Kaos Turnuvası masa kuralları (B1, karar 2026-12-02).</summary>
    public sealed class BoardGameTests
    {
        private static readonly int[] Players = { 1, 2, 3, 4 };

        // ---------------- Harita ----------------

        [Test]
        public void KaosIsland_IsValidAndHasTwoJunctions()
        {
            BoardMap map = KaosIslandLayout.Create();
            Assert.That(map.Count, Is.EqualTo(44));
            Assert.That(map[map.StartNode].Type, Is.EqualTo(BoardTileType.Start));
            Assert.That(map.Nodes.Count(n => n.IsJunction), Is.EqualTo(2));
            Assert.That(map.StarCandidates.Count(), Is.GreaterThanOrEqualTo(6));
            foreach (BoardNode node in map.Nodes)
            {
                Assert.That(map.Distance(node.Id, map.StartNode), Is.GreaterThan(-1), $"Kare {node.Id}'den başlangıca dönülemiyor");
            }
        }

        [Test]
        public void KaosIsland_ShortcutIsShorterThanMainPath()
        {
            BoardMap map = KaosIslandLayout.Create();
            BoardNode junction = map.Nodes.First(n => n.IsJunction && n.Z == 0f);
            int merge = map.Nodes.First(n => n.X == 5f && n.Z == 7f).Id;
            int viaMain = map.Distance(junction.Next[0], merge);
            int viaShortcut = map.Distance(junction.Next[1], merge);
            Assert.That(viaShortcut, Is.LessThan(viaMain));
        }

        [Test]
        public void Map_RejectsDeadEnd()
        {
            var b = new BoardMapBuilder();
            int a = b.Add(BoardTileType.Start, 0, 0);
            b.Add(BoardTileType.Coin, 1, 0, starCandidate: true);
            b.Link(a, 1);
            Assert.Throws<ArgumentException>(() => b.Build(a));
        }

        // ---------------- Kurulum ----------------

        [Test]
        public void NewGame_EveryoneAtStartWithStartCoins_StarFarFromStart()
        {
            var game = new BoardGame(KaosIslandLayout.Create(), Players, seed: 7);
            foreach (int id in Players)
            {
                Assert.That(game.NodeOf(id), Is.EqualTo(game.Map.StartNode));
                Assert.That(game.CoinsOf(id), Is.EqualTo(BoardRules.StartCoins));
                Assert.That(game.StarsOf(id), Is.Zero);
            }

            Assert.That(game.TurnOrder, Is.EquivalentTo(Players));
            Assert.That(game.Map.Distance(game.Map.StartNode, game.StarNode), Is.GreaterThanOrEqualTo(BoardRules.FirstStarMinDistance));
        }

        [Test]
        public void SameSeed_SameTurnOrderAndStar()
        {
            var a = new BoardGame(KaosIslandLayout.Create(), Players, 42);
            var b = new BoardGame(KaosIslandLayout.Create(), Players, 42);
            Assert.That(a.TurnOrder, Is.EqualTo(b.TurnOrder));
            Assert.That(a.StarNode, Is.EqualTo(b.StarNode));
        }

        // ---------------- Yürüyüş ----------------

        [Test]
        public void Roll_ThenAdvance_MovesOneTilePerCallAndLandsOnCoin()
        {
            var game = new BoardGame(StraightMap(), new[] { 1 }, 1);
            game.BeginPhase();
            Assert.That(game.Phase, Is.EqualTo(BoardPhase.WaitingRoll));
            game.Roll(2);
            Assert.That(game.Phase, Is.EqualTo(BoardPhase.Moving));

            game.Advance();
            Assert.That(game.NodeOf(1), Is.EqualTo(1));
            game.Advance();
            Assert.That(game.NodeOf(1), Is.EqualTo(2));
            Assert.That(game.Phase, Is.EqualTo(BoardPhase.Moving), "Son adımdan sonra kare olayı bir sonraki çağrıda");
            game.Advance();

            Assert.That(game.Phase, Is.EqualTo(BoardPhase.TurnResult));
            Assert.That(game.LastEvent.Kind, Is.EqualTo(BoardEventKind.CoinTile));
            Assert.That(game.CoinsOf(1), Is.EqualTo(BoardRules.StartCoins + BoardRules.CoinTileAmount));
        }

        [Test]
        public void Junction_WaitsForChoice_ThenFollowsChosenPath()
        {
            BoardMap map = BranchMap(out int junction, out int left, out int right);
            var game = new BoardGame(map, new[] { 1 }, 1);
            game.BeginPhase();
            game.Roll(3);
            game.Advance(); // başlangıç → ayrım
            Assert.That(game.NodeOf(1), Is.EqualTo(junction));
            game.Advance();
            Assert.That(game.Phase, Is.EqualTo(BoardPhase.ChoosingPath));
            Assert.That(game.PathOptions, Is.EqualTo(new[] { left, right }));

            game.ChoosePath(1);
            Assert.That(game.NodeOf(1), Is.EqualTo(right));
            Assert.That(game.Phase, Is.EqualTo(BoardPhase.Moving));
        }

        [Test]
        public void Bot_ChoosesPathTowardStar()
        {
            BoardMap map = BranchMap(out _, out _, out int right);
            var game = new BoardGame(map, new[] { 1 }, 1);
            ForceStar(game, right);
            game.BeginPhase();
            game.Roll(3);
            game.Advance();
            game.Advance();
            Assert.That(BoardBot.ChoosePath(game, BotLevel.Hard, new System.Random(1)), Is.EqualTo(1));
        }

        [Test]
        public void PassingStar_WithEnoughCoins_OffersAndBuys()
        {
            var game = new BoardGame(StraightMap(), new[] { 1 }, 1);
            ForceStar(game, 1);
            GiveCoins(game, 1, 25);
            game.BeginPhase();
            game.Roll(3);
            game.Advance();
            Assert.That(game.Phase, Is.EqualTo(BoardPhase.StarOffer));

            game.AnswerStarOffer(true);
            Assert.That(game.StarsOf(1), Is.EqualTo(1));
            Assert.That(game.CoinsOf(1), Is.EqualTo(25 - BoardRules.StarPrice));
            Assert.That(game.StarNode, Is.Not.EqualTo(1), "Yıldız başka yere taşınmalı");
            Assert.That(game.Phase, Is.EqualTo(BoardPhase.Moving), "Adım kaldıysa yürüyüş sürer");
        }

        [Test]
        public void PassingStar_WithoutCoins_NoOffer()
        {
            var game = new BoardGame(StraightMap(), new[] { 1 }, 1);
            ForceStar(game, 1);
            game.BeginPhase();
            game.Roll(3);
            game.Advance();
            Assert.That(game.Phase, Is.EqualTo(BoardPhase.Moving));
            Assert.That(game.LastEvent.Kind, Is.EqualTo(BoardEventKind.StarTooExpensive));
        }

        [Test]
        public void StarOnLastStep_OfferThenLand()
        {
            var game = new BoardGame(StraightMap(), new[] { 1 }, 1);
            ForceStar(game, 2);
            GiveCoins(game, 1, 20);
            game.BeginPhase();
            game.Roll(2);
            game.Advance();
            game.Advance();
            Assert.That(game.Phase, Is.EqualTo(BoardPhase.StarOffer));
            game.AnswerStarOffer(false);
            Assert.That(game.Phase, Is.EqualTo(BoardPhase.TurnResult));
            Assert.That(game.StarsOf(1), Is.Zero);
        }

        [Test]
        public void Turns_RunInOrder_ThenFinished()
        {
            var game = new BoardGame(StraightMap(), new[] { 1, 2 }, 3);
            game.BeginPhase();
            var seen = new List<int>();
            while (game.Phase != BoardPhase.Finished)
            {
                seen.Add(game.CurrentPlayer);
                PlayTurn(game, 1);
            }

            Assert.That(seen.Distinct(), Is.EqualTo(game.TurnOrder));
            Assert.That(game.CurrentPlayer, Is.Zero);
        }

        [Test]
        public void LossTile_NeverBelowZero()
        {
            BoardMap map = Line(BoardTileType.Loss);
            var game = new BoardGame(map, new[] { 1 }, 1);
            GiveCoins(game, 1, 1);
            game.BeginPhase();
            PlayTurn(game, 1);
            Assert.That(game.CoinsOf(1), Is.Zero);
            Assert.That(game.LastEvent.Amount, Is.EqualTo(1));
        }

        [Test]
        public void SpecialTiles_ProduceTheirEventsAndKeepCoinsValid(
            [Values(BoardTileType.Lucky, BoardTileType.Trap, BoardTileType.Chaos)] BoardTileType type)
        {
            for (int seed = 0; seed < 40; seed++)
            {
                var game = new BoardGame(Line(type), new[] { 1, 2, 3 }, seed);
                game.BeginPhase();
                int total = new[] { 1, 2, 3 }.Sum(game.CoinsOf);
                int mover = game.CurrentPlayer;
                PlayTurn(game, 1);
                int kind = (int)game.LastEvent.Kind;
                int expectedBase = type == BoardTileType.Lucky ? 10 : type == BoardTileType.Trap ? 20 : 30;
                Assert.That(kind, Is.InRange(expectedBase, expectedBase + 9), $"seed {seed}");
                Assert.That(game.LastEvent.PlayerId, Is.EqualTo(mover));
                foreach (int id in new[] { 1, 2, 3 })
                {
                    Assert.That(game.CoinsOf(id), Is.GreaterThanOrEqualTo(0));
                }

                if (game.LastEvent.Kind == BoardEventKind.ChaosShareCoins || game.LastEvent.Kind == BoardEventKind.LuckySteal ||
                    game.LastEvent.Kind == BoardEventKind.TrapPayRival || game.LastEvent.Kind == BoardEventKind.ChaosSwap)
                {
                    Assert.That(new[] { 1, 2, 3 }.Sum(game.CoinsOf), Is.EqualTo(total), "Aktarma olaylarında toplam altın korunur");
                }
            }
        }

        [Test]
        public void LuckyExtraRoll_SamePlayerRollsAgain()
        {
            for (int seed = 0; seed < 200; seed++)
            {
                var game = new BoardGame(Line(BoardTileType.Lucky), new[] { 1, 2 }, seed);
                game.BeginPhase();
                int mover = game.CurrentPlayer;
                PlayTurn(game, 1, endTurn: false);
                if (game.LastEvent.Kind != BoardEventKind.LuckyExtraRoll)
                {
                    continue;
                }

                game.EndTurn();
                Assert.That(game.Phase, Is.EqualTo(BoardPhase.WaitingRoll));
                Assert.That(game.CurrentPlayer, Is.EqualTo(mover));
                return;
            }

            Assert.Fail("200 tohumda bir kez bile 'bir daha at' çıkmadı");
        }

        // ---------------- Mini oyun altını ve sıralama ----------------

        [Test]
        public void AwardMinigame_GivesCoinsByPlace_TiesShare()
        {
            var game = new BoardGame(StraightMap(), Players, 1);
            game.AwardMinigame(new[]
            {
                new PlayerPlacement(1, 1), new PlayerPlacement(2, 2), new PlayerPlacement(3, 2), new PlayerPlacement(4, 4),
            });
            Assert.That(game.CoinsOf(1), Is.EqualTo(BoardRules.StartCoins + 10));
            Assert.That(game.CoinsOf(2), Is.EqualTo(BoardRules.StartCoins + 6));
            Assert.That(game.CoinsOf(3), Is.EqualTo(BoardRules.StartCoins + 6));
            Assert.That(game.CoinsOf(4), Is.EqualTo(BoardRules.StartCoins + 1));
            Assert.That(game.LastMinigameCoins[2], Is.EqualTo(6));
        }

        [Test]
        public void AwardMinigame_DoublePointsDoublesCoins()
        {
            var game = new BoardGame(StraightMap(), new[] { 1, 2 }, 1);
            game.AwardMinigame(new[] { new PlayerPlacement(1, 1), new PlayerPlacement(2, 2) }, multiplier: 2);
            Assert.That(game.CoinsOf(1), Is.EqualTo(BoardRules.StartCoins + 20));
        }

        [Test]
        public void Ranking_StarsFirstThenCoins()
        {
            var game = new BoardGame(StraightMap(), new[] { 1, 2, 3 }, 1);
            GiveStars(game, 2, 1);
            GiveCoins(game, 3, 50);
            List<List<int>> groups = game.GroupsBestFirst().Select(g => g.ToList()).ToList();
            Assert.That(groups[0], Is.EqualTo(new[] { 2 }));
            Assert.That(groups[1], Is.EqualTo(new[] { 3 }));
            Assert.That(groups[2], Is.EqualTo(new[] { 1 }));
            Assert.That(game.ScoreOf(2), Is.EqualTo(1));
        }

        // ---------------- Maç akışı (masa modu) ----------------

        [Test]
        public void MatchFlow_BoardMode_BoardThenMinigameEachRound_NoScoreboard()
        {
            MatchFlowSettings settings = ScriptableObject.CreateInstance<MatchFlowSettings>();
            try
            {
                var flow = new MatchFlow(settings, minigameCount: 3, seed: 1);
                var game = new BoardGame(StraightMap(), new[] { 1, 2 }, 1);
                flow.StartMatch(new[] { 1, 2 }, 5, MatchMode.Board, game);
                Assert.That(flow.State, Is.EqualTo(MatchState.Board));
                Assert.That(flow.CurrentMinigame, Is.EqualTo(-1));

                flow.FinishBoardPhase();
                Assert.That(flow.State, Is.EqualTo(MatchState.Intro));
                flow.Update(100f); // Tanıtım + 3-2-1
                Assert.That(flow.State, Is.EqualTo(MatchState.Playing));
                flow.ReportRoundResult(new[] { new PlayerPlacement(1, 1), new PlayerPlacement(2, 2) });
                flow.Update(100f);
                Assert.That(flow.State, Is.EqualTo(MatchState.Board), "Skor ekranı atlanır, sonraki turun masası gelir");
                Assert.That(flow.RoundIndex, Is.EqualTo(1));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(settings);
            }
        }

        [Test]
        public void MatchFlow_BoardMode_FinalRankedByStars()
        {
            MatchFlowSettings settings = ScriptableObject.CreateInstance<MatchFlowSettings>();
            try
            {
                var flow = new MatchFlow(settings, 3, 1);
                var game = new BoardGame(StraightMap(), new[] { 1, 2 }, 1);
                GiveStars(game, 2, 1);
                flow.StartMatch(new[] { 1, 2 }, 5, MatchMode.Board, game);
                for (int round = 0; round < 5; round++)
                {
                    flow.FinishBoardPhase();
                    flow.Update(100f);
                    // Oyuncu 1 her mini oyunu kazanır ama yıldızı yok: maçı yine 2 kazanır.
                    flow.ReportRoundResult(new[] { new PlayerPlacement(1, 1), new PlayerPlacement(2, 2) });
                    flow.Update(100f);
                }

                Assert.That(flow.State, Is.EqualTo(MatchState.Final));
                MatchStanding winner = flow.FinalStandings().First(s => s.Place == 1);
                Assert.That(winner.PlayerId, Is.EqualTo(2));
                Assert.That(winner.TotalPoints, Is.EqualTo(1), "Masada skor = yıldız");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(settings);
            }
        }

        [Test]
        public void MatchFlow_BoardModeWithoutRanking_Throws()
        {
            MatchFlowSettings settings = ScriptableObject.CreateInstance<MatchFlowSettings>();
            try
            {
                var flow = new MatchFlow(settings, 3, 1);
                Assert.Throws<ArgumentNullException>(() => flow.StartMatch(new[] { 1, 2 }, 5, MatchMode.Board, null));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(settings);
            }
        }

        [Test]
        public void Lobby_OnlyHostChangesMode()
        {
            var lobby = new LobbyState(hostId: 1);
            lobby.AddPlayer(2);
            Assert.That(lobby.Mode, Is.EqualTo(MatchMode.Classic));
            Assert.That(lobby.TrySetMode(2, MatchMode.Board), Is.False);
            Assert.That(lobby.TrySetMode(1, MatchMode.Board), Is.True);
            Assert.That(lobby.Mode, Is.EqualTo(MatchMode.Board));
            Assert.That(lobby.RoundCount, Is.EqualTo(MatchFlowSettings.BoardDefaultRoundCount));
            lobby.TrySetMode(1, MatchMode.Classic);
            Assert.That(lobby.RoundCount, Is.EqualTo(MatchFlowSettings.AllowedRoundCounts[0]));
        }

        [Test]
        public void FullBotBoardPhase_AlwaysFinishes()
        {
            for (int seed = 0; seed < 30; seed++)
            {
                var game = new BoardGame(KaosIslandLayout.Create(), Players, seed);
                var random = new System.Random(seed);
                for (int round = 0; round < 15; round++)
                {
                    game.BeginPhase();
                    int guard = 0;
                    while (game.Phase != BoardPhase.Finished)
                    {
                        Assert.That(++guard, Is.LessThan(500), $"seed {seed} tur {round} takıldı ({game.Phase})");
                        switch (game.Phase)
                        {
                            case BoardPhase.WaitingRoll: game.Roll(); break;
                            case BoardPhase.Moving: game.Advance(); break;
                            case BoardPhase.ChoosingPath: game.ChoosePath(BoardBot.ChoosePath(game, BotLevel.Medium, random)); break;
                            case BoardPhase.StarOffer: game.AnswerStarOffer(BoardBot.WantsStar(game)); break;
                            case BoardPhase.ShopOffer: game.AnswerShop(BoardItem.None); break;
                            case BoardPhase.TurnResult: game.EndTurn(); break;
                        }
                    }

                    game.EndPhase();
                    game.AwardMinigame(Players.Select((id, i) => new PlayerPlacement(id, i + 1)));
                }

                Assert.That(Players.Sum(game.StarsOf), Is.GreaterThan(0), $"seed {seed}: 15 turda hiç yıldız alınmadı");
            }
        }

        // ---------------- Yardımcılar ----------------

        /// <summary>0 başlangıç, 1-5 altın karesi, 5 → 0 halka. Yıldız adayı 1-5.</summary>
        private static BoardMap StraightMap() => Line(BoardTileType.Coin);

        private static BoardMap Line(BoardTileType type)
        {
            var b = new BoardMapBuilder();
            var ids = new List<int> { b.Add(BoardTileType.Start, 0, 0) };
            for (int i = 1; i <= 5; i++)
            {
                ids.Add(b.Add(type, i, 0, starCandidate: true));
            }

            b.Chain(ids);
            b.Link(ids[5], ids[0]);
            return b.Build(ids[0]);
        }

        /// <summary>Başlangıç → ayrım → [sol (uzun: 3 kare), sağ (kısa: 1 kare)] → birleşme → başlangıç.</summary>
        private static BoardMap BranchMap(out int junction, out int left, out int right)
        {
            var b = new BoardMapBuilder();
            int start = b.Add(BoardTileType.Start, 0, 0);
            junction = b.Add(BoardTileType.Coin, 1, 0);
            left = b.Add(BoardTileType.Coin, 2, 1);
            int left2 = b.Add(BoardTileType.Coin, 3, 1);
            int left3 = b.Add(BoardTileType.Coin, 4, 1);
            right = b.Add(BoardTileType.Coin, 2, -1, starCandidate: true);
            int merge = b.Add(BoardTileType.Coin, 5, 0, starCandidate: true);
            b.Link(start, junction);
            b.Link(junction, left);
            b.Link(junction, right);
            b.Chain(new[] { left, left2, left3, merge });
            b.Link(right, merge);
            b.Link(merge, start);
            return b.Build(start);
        }

        private static void PlayTurn(BoardGame game, int dice, bool endTurn = true)
        {
            game.Roll(dice);
            while (game.Phase == BoardPhase.Moving || game.Phase == BoardPhase.StarOffer || game.Phase == BoardPhase.ChoosingPath ||
                   game.Phase == BoardPhase.ShopOffer)
            {
                if (game.Phase == BoardPhase.ShopOffer) game.AnswerShop(BoardItem.None);
                else if (game.Phase == BoardPhase.Moving) game.Advance();
                else if (game.Phase == BoardPhase.StarOffer) game.AnswerStarOffer(false);
                else game.ChoosePath(0);
            }

            if (endTurn)
            {
                game.EndTurn();
            }
        }

        // Testler için iç durumu düzenleme (yalnızca yansıma ile; oyun kodunda böyle bir kapı yok).
        private static void ForceStar(BoardGame game, int node) =>
            typeof(BoardGame).GetProperty(nameof(BoardGame.StarNode)).SetValue(game, node);

        private static void GiveCoins(BoardGame game, int player, int coins) => Dict(game, "_coins")[player] = coins;

        private static void GiveStars(BoardGame game, int player, int stars) => Dict(game, "_stars")[player] = stars;

        private static Dictionary<int, int> Dict(BoardGame game, string field) =>
            (Dictionary<int, int>)typeof(BoardGame)
                .GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .GetValue(game);
    }
}
