using System;
using System.Collections.Generic;
using System.Linq;
using Kaos.Match;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kaos.Tests.EditMode
{
    /// <summary>Maç akışı durum makinesini denetler (F04 Adım 5; varsayılan süreler 5 / 3 / 4 / 4 / 3 sn).</summary>
    public sealed class MatchFlowTests
    {
        private static readonly int[] FourPlayers = { 1, 2, 3, 4 };

        private MatchFlowSettings _settings;
        private MatchFlow _flow;
        private List<MatchState> _visited;

        [SetUp]
        public void Create()
        {
            _settings = ScriptableObject.CreateInstance<MatchFlowSettings>();
            _flow = new MatchFlow(_settings, minigameCount: 3, seed: 1);
            _visited = new List<MatchState>();
            _flow.StateChanged += (_, next) => _visited.Add(next);
        }

        [TearDown]
        public void Destroy()
        {
            Object.DestroyImmediate(_settings);
        }

        /// <summary>Oyun durumuna gelene kadar zamanı ilerletir.</summary>
        private void SkipToPlaying()
        {
            for (int guard = 0; guard < 20 && _flow.State != MatchState.Playing; guard++)
            {
                _flow.Update(1f);
            }

            Assert.That(_flow.State, Is.EqualTo(MatchState.Playing));
        }

        /// <summary>Oyunculara sırasıyla 1., 2., ... verir (her biri ayrı grup).</summary>
        private static IReadOnlyList<PlayerPlacement> InOrder(params int[] players)
        {
            return RankingCalculator.FromGroups(players.Select(p => new[] { p }));
        }

        private void PlayRound(IReadOnlyList<PlayerPlacement> result)
        {
            SkipToPlaying();
            _flow.ReportRoundResult(result);
        }

        [Test]
        public void DefaultAsset_HasPlannedDurations()
        {
            var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<MatchFlowSettings>(
                "Assets/_Project/ScriptableObjects/Match/DefaultMatchFlow.asset");
            Assert.That(asset, Is.Not.Null, "DefaultMatchFlow.asset bulunamadı");
            Assert.That(asset.IntroSeconds, Is.EqualTo(5f), "tanıtım 5 sn (vizyon)");
            Assert.That(asset.CountdownSeconds, Is.EqualTo(3f), "3-2-1");
        }

        [Test]
        public void StartsInLobby()
        {
            Assert.That(_flow.State, Is.EqualTo(MatchState.Lobby));
        }

        [Test]
        public void OneRound_GoesThroughScreensInOrder_WithPlannedDurations()
        {
            _flow.StartMatch(FourPlayers, 5);
            Assert.That(_flow.State, Is.EqualTo(MatchState.Intro));
            Assert.That(_flow.StateTimeRemaining, Is.EqualTo(5f), "tanıtım 5 sn");
            Assert.That(_flow.RoundIndex, Is.EqualTo(0));

            _flow.Update(4.9f);
            Assert.That(_flow.State, Is.EqualTo(MatchState.Intro));
            _flow.Update(0.1f);
            Assert.That(_flow.State, Is.EqualTo(MatchState.Countdown));
            Assert.That(_flow.StateTimeRemaining, Is.EqualTo(3f), "geri sayım 3 sn");

            _flow.Update(3f);
            Assert.That(_flow.State, Is.EqualTo(MatchState.Playing));
            _flow.Update(100f);
            Assert.That(_flow.State, Is.EqualTo(MatchState.Playing), "oyun süreyle değil, sonuç bildirimiyle biter");

            _flow.ReportRoundResult(InOrder(1, 2, 3, 4));
            Assert.That(_flow.State, Is.EqualTo(MatchState.RoundResult));
            _flow.Update(4f);
            Assert.That(_flow.State, Is.EqualTo(MatchState.Scoreboard));
            _flow.Update(4f);
            Assert.That(_flow.State, Is.EqualTo(MatchState.Intro));
            Assert.That(_flow.RoundIndex, Is.EqualTo(1));

            Assert.That(_visited, Is.EqualTo(new[]
            {
                MatchState.Intro, MatchState.Countdown, MatchState.Playing,
                MatchState.RoundResult, MatchState.Scoreboard, MatchState.Intro,
            }));
        }

        [Test]
        public void LongUpdate_CarriesOverTimeAcrossStates()
        {
            _flow.StartMatch(FourPlayers, 5);
            _flow.Update(6f); // 5 sn tanıtım + 1 sn geri sayım

            Assert.That(_flow.State, Is.EqualTo(MatchState.Countdown));
            Assert.That(_flow.StateTimeRemaining, Is.EqualTo(2f).Within(1e-4f));
        }

        [Test]
        public void FiveRounds_ClearWinner_EndsInFinalWithCorrectPoints()
        {
            _flow.StartMatch(FourPlayers, 5);
            for (int round = 0; round < 5; round++)
            {
                PlayRound(InOrder(1, 2, 3, 4));
                _flow.Update(4f); // tur sonucu
                _flow.Update(4f); // skor
            }

            Assert.That(_flow.State, Is.EqualTo(MatchState.Final));
            Assert.That(_visited, Has.No.Member(MatchState.Tiebreaker));
            Assert.That(_flow.Scoreboard.PointsOf(1), Is.EqualTo(15));
            Assert.That(_flow.Scoreboard.PointsOf(2), Is.EqualTo(10));
            Assert.That(_flow.Scoreboard.PointsOf(3), Is.EqualTo(5));
            Assert.That(_flow.Scoreboard.PointsOf(4), Is.EqualTo(0));

            var final = _flow.FinalStandings().ToDictionary(s => s.PlayerId);
            Assert.That(final[1].Place, Is.EqualTo(1));
            Assert.That(final[4].Place, Is.EqualTo(4));
        }

        [Test]
        public void TiedLeaders_PlayTiebreakerWithOnlyThem_PointsUnchanged()
        {
            _flow.StartMatch(FourPlayers, 5);
            // 1 ve 2 dört tur dönüşümlü kazanır (ikisi de 10 puan), son turda berabere 1. olurlar (ikisi de 13).
            for (int round = 0; round < 4; round++)
            {
                PlayRound(round % 2 == 0 ? InOrder(1, 2, 3, 4) : InOrder(2, 1, 3, 4));
                _flow.Update(8f);
            }

            PlayRound(RankingCalculator.FromGroups(new[] { new[] { 1, 2 }, new[] { 3 }, new[] { 4 } }));
            _flow.Update(8f); // tur sonucu + skor → düello duyurusu

            Assert.That(_flow.State, Is.EqualTo(MatchState.Tiebreaker));
            Assert.That(_flow.Scoreboard.PointsOf(1), Is.EqualTo(_flow.Scoreboard.PointsOf(2)));
            Assert.That(_flow.Participants, Is.EquivalentTo(new[] { 1, 2 }));

            int pointsBefore = _flow.Scoreboard.PointsOf(1);
            _flow.Update(3f); // duyuru
            Assert.That(_flow.State, Is.EqualTo(MatchState.Intro));
            Assert.That(_flow.IsTiebreakerRound, Is.True);
            Assert.That(_flow.RoundIndex, Is.EqualTo(4), "düello yeni tur sayılmaz");

            PlayRound(InOrder(2, 1));
            Assert.That(_flow.Scoreboard.PointsOf(1), Is.EqualTo(pointsBefore), "düello puanı genel puana eklenmez");
            _flow.Update(4f); // tur sonucu → doğrudan final (skor tablosu yok)

            Assert.That(_flow.State, Is.EqualTo(MatchState.Final));
            Assert.That(_flow.TiebreakerWinner, Is.EqualTo(2));

            var final = _flow.FinalStandings().ToDictionary(s => s.PlayerId);
            Assert.That(final[2].Place, Is.EqualTo(1));
            Assert.That(final[1].Place, Is.EqualTo(2));
            Assert.That(final[3].Place, Is.EqualTo(3));
        }

        [Test]
        public void TiebreakerTiesAgain_RepeatsWithStillTiedPlayers()
        {
            _flow.StartMatch(new[] { 1, 2, 3 }, 5);
            var allTied = RankingCalculator.FromGroups(new[] { new[] { 1, 2, 3 } });
            for (int round = 0; round < 5; round++)
            {
                PlayRound(allTied);
                _flow.Update(8f);
            }

            Assert.That(_flow.State, Is.EqualTo(MatchState.Tiebreaker));
            Assert.That(_flow.Participants, Is.EquivalentTo(new[] { 1, 2, 3 }));

            _flow.Update(3f);
            PlayRound(RankingCalculator.FromGroups(new[] { new[] { 1, 3 }, new[] { 2 } }));
            _flow.Update(4f);
            Assert.That(_flow.State, Is.EqualTo(MatchState.Tiebreaker), "1 ve 3 yine berabere");
            Assert.That(_flow.Participants, Is.EquivalentTo(new[] { 1, 3 }));

            _flow.Update(3f);
            PlayRound(InOrder(3, 1));
            _flow.Update(4f);
            Assert.That(_flow.State, Is.EqualTo(MatchState.Final));
            Assert.That(_flow.TiebreakerWinner, Is.EqualTo(3));
        }

        [Test]
        public void Final_ReturnToLobby_AllowsNewMatch()
        {
            _flow.StartMatch(new[] { 1, 2 }, 5);
            for (int round = 0; round < 5; round++)
            {
                PlayRound(InOrder(1, 2));
                _flow.Update(8f);
            }

            _flow.ReturnToLobby();
            Assert.That(_flow.State, Is.EqualTo(MatchState.Lobby));

            _flow.StartMatch(new[] { 1, 2 }, 10);
            Assert.That(_flow.RoundIndex, Is.EqualTo(0));
            Assert.That(_flow.Scoreboard.PointsOf(1), Is.EqualTo(0), "yeni maç sıfırdan başlar");
        }

        [Test]
        public void TenRounds_ThreeMinigames_NoSameMinigameTwiceInARow()
        {
            _flow.StartMatch(FourPlayers, 10);
            var played = new List<int>();
            for (int round = 0; round < 10; round++)
            {
                played.Add(_flow.CurrentMinigame);
                PlayRound(InOrder(1, 2, 3, 4));
                _flow.Update(8f);
            }

            for (int i = 1; i < played.Count; i++)
            {
                Assert.That(played[i], Is.Not.EqualTo(played[i - 1]), $"tur {i + 1}");
            }
        }

        [TestCase(4)]
        [TestCase(7)]
        [TestCase(20)]
        public void StartMatch_InvalidRoundCount_Throws(int rounds)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _flow.StartMatch(FourPlayers, rounds));
            Assert.That(_flow.State, Is.EqualTo(MatchState.Lobby));
        }

        [Test]
        public void StartMatch_WrongPlayerCount_Throws()
        {
            Assert.Throws<ArgumentException>(() => _flow.StartMatch(new[] { 1 }, 5));
            Assert.Throws<ArgumentException>(() => _flow.StartMatch(new[] { 1, 2, 3, 4, 5 }, 5));
            Assert.Throws<ArgumentException>(() => _flow.StartMatch(new[] { 1, 1 }, 5), "aynı oyuncu iki kez");
        }

        [Test]
        public void ReportResult_OutsidePlaying_Throws()
        {
            _flow.StartMatch(FourPlayers, 5);
            Assert.Throws<InvalidOperationException>(() => _flow.ReportRoundResult(InOrder(1, 2, 3, 4)));
        }

        [Test]
        public void ReportResult_MissingOrExtraPlayer_Throws_AndStaysPlaying()
        {
            _flow.StartMatch(FourPlayers, 5);
            SkipToPlaying();

            Assert.Throws<ArgumentException>(() => _flow.ReportRoundResult(InOrder(1, 2, 3)));
            Assert.Throws<ArgumentException>(() => _flow.ReportRoundResult(InOrder(1, 2, 3, 9)));
            Assert.That(_flow.State, Is.EqualTo(MatchState.Playing));
            Assert.That(_flow.Scoreboard.PointsOf(1), Is.EqualTo(0));
        }

        [Test]
        public void ReturnToLobby_BeforeFinal_Throws()
        {
            _flow.StartMatch(FourPlayers, 5);
            Assert.Throws<InvalidOperationException>(() => _flow.ReturnToLobby());
        }

        // ---- F15.1: mini oyun uygunluğu ----

        [Test]
        public void MinigameFilter_DisabledGameNeverChosen()
        {
            _flow.MinigameFilter = (index, _) => index != 1;
            _flow.StartMatch(FourPlayers, 15);
            var chosen = new List<int>();
            for (int round = 0; round < 15; round++)
            {
                chosen.Add(_flow.CurrentMinigame);
                PlayRound(InOrder(1, 2, 3, 4));
                _flow.Update(8f); // tur sonucu + skor tablosu
            }

            Assert.That(chosen, Has.No.Member(1));
        }

        [Test]
        public void MinigameFilter_GetsParticipantCount_IncludingTiebreaker()
        {
            var counts = new List<int>();
            _flow.MinigameFilter = (_, playerCount) =>
            {
                counts.Add(playerCount);
                return true;
            };

            _flow.StartMatch(FourPlayers, 5);
            Assert.That(counts, Is.Not.Empty.And.All.EqualTo(4));

            // 1 ve 2 her turda birlikte birinci: maç sonunda 2 kişilik düello.
            for (int round = 0; round < 5; round++)
            {
                PlayRound(RankingCalculator.FromGroups(new[] { new[] { 1, 2 }, new[] { 3 }, new[] { 4 } }));
                _flow.Update(8f); // tur sonucu + skor tablosu
            }

            Assert.That(_flow.State, Is.EqualTo(MatchState.Tiebreaker));
            _flow.Update(3f); // duyuru → düello tanıtımı
            Assert.That(_flow.IsTiebreakerRound, Is.True);
            Assert.That(counts.Last(), Is.EqualTo(2));
        }
    }
}
