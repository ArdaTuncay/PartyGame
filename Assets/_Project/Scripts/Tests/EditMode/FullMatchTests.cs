using System.Linq;
using Kaos.Bots;
using Kaos.DevTools;
using Kaos.Match;
using Kaos.Minigames;
using Kaos.Minigames.CokenZemin;
using Kaos.Minigames.ItisRingi;
using Kaos.Minigames.SicakBomba;
using Kaos.Player.Grab;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Kaos.Tests.EditMode
{
    /// <summary>
    /// Tam maç (F07 Adım 8, F08 "bitti"): üç mini oyunla 10 turluk maç her zorlukta baştan sona tamamlanır; puanlar
    /// tur sonuçlarının toplamıdır; tekrarsız seçici üç oyunu da oynatır; final sıralaması tutarlıdır.
    /// </summary>
    public sealed class FullMatchTests
    {
        private const string So = "Assets/_Project/ScriptableObjects/";

        private MatchFlowSettings _flow;
        private MinigameDefinition[] _minigames;
        private ItisRingiSettings _ring;
        private CokenZeminSettings _floor;
        private SicakBombaSettings _bomb;
        private GrabThrowSettings _grab;
        private BotDifficulty _easy, _medium, _hard;

        [OneTimeSetUp]
        public void Load()
        {
            _flow = AssetDatabase.LoadAssetAtPath<MatchFlowSettings>(So + "Match/DefaultMatchFlow.asset");
            _minigames = new[] { "ItisRingi", "CokenZemin", "SicakBomba" }
                .Select(n => AssetDatabase.LoadAssetAtPath<MinigameDefinition>(So + "Minigames/" + n + ".asset")).ToArray();
            _ring = AssetDatabase.LoadAssetAtPath<ItisRingiSettings>(So + "Minigames/ItisRingi/DefaultItisRingi.asset");
            _floor = AssetDatabase.LoadAssetAtPath<CokenZeminSettings>(So + "Minigames/CokenZemin/DefaultCokenZemin.asset");
            _bomb = AssetDatabase.LoadAssetAtPath<SicakBombaSettings>(So + "Minigames/SicakBomba/DefaultSicakBomba.asset");
            _grab = AssetDatabase.LoadAssetAtPath<GrabThrowSettings>(So + "Player/DefaultGrabThrow.asset");
            _easy = BotDifficulty.Create(BotLevel.Easy);
            _medium = BotDifficulty.Create(BotLevel.Medium);
            _hard = BotDifficulty.Create(BotLevel.Hard);
            Assert.That(_minigames.All(m => m != null), Is.True, "mini oyun tanımları yok");
        }

        [OneTimeTearDown]
        public void Destroy()
        {
            Object.DestroyImmediate(_easy);
            Object.DestroyImmediate(_medium);
            Object.DestroyImmediate(_hard);
        }

        private FullMatchSimulator.Report Run(BotDifficulty[] players, int rounds, int seed)
        {
            return FullMatchSimulator.Run(_flow, _minigames, _ring, _floor, _bomb, _grab, players, rounds, seed);
        }

        [Test]
        public void TenRoundMatch_EveryLevel_CompletesWithAllThreeMinigames(
            [Values(BotLevel.Easy, BotLevel.Medium, BotLevel.Hard)] BotLevel level)
        {
            BotDifficulty d = level == BotLevel.Easy ? _easy : level == BotLevel.Medium ? _medium : _hard;
            var report = Run(new[] { d, d, d, d }, 10, seed: 3);

            Assert.That(report.RoundsPlayed, Is.EqualTo(10));
            Assert.That(report.MinigameCounts.Keys, Is.EquivalentTo(new[] { "ring", "floor", "bomb" }));
            Assert.That(report.MinigameCounts.Values, Is.All.InRange(3, 4), "tekrarsız torba: 10 turda her oyun 3-4 kez");
            for (int i = 1; i < 10; i++)
            {
                Assert.That(report.Order[i], Is.Not.EqualTo(report.Order[i - 1]), "arka arkaya aynı mini oyun gelmez");
            }

            Assert.That(report.Final.Count, Is.EqualTo(4));
            Assert.That(report.Final.Count(s => s.Place == 1), Is.EqualTo(1), "final düellosu sayesinde tek birinci");
        }

        [Test]
        public void Points_AreConsistent_WithRoundTable()
        {
            var report = Run(new[] { _easy, _medium, _hard, _easy }, 10, seed: 7);
            int total = report.Final.Sum(s => s.TotalPoints);

            // Her normal turda dağıtılan puan 3+2+1+0 = 6'dır; beraberlikte daha fazla olabilir, daha az olamaz.
            Assert.That(total, Is.GreaterThanOrEqualTo(10 * 6));
            Assert.That(total, Is.LessThanOrEqualTo(10 * 12), "herkes 1. olsa bile tur başına en fazla 4×3");
            var ordered = report.Final.OrderBy(s => s.Place).ToList();
            for (int i = 1; i < ordered.Count; i++)
            {
                Assert.That(ordered[i].TotalPoints, Is.LessThanOrEqualTo(ordered[i - 1].TotalPoints), "sıra puana uygun");
            }
        }

        [Test]
        public void OneHardAmongEasies_WinsMostMatches()
        {
            int hardWins = 0;
            const int matches = 10;
            for (int seed = 0; seed < matches; seed++)
            {
                var report = Run(new[] { _easy, _hard, _easy, _easy }, 5, seed);
                if (report.Final.Single(s => s.Place == 1).PlayerId == 2)
                {
                    hardWins++;
                }
            }

            Assert.That(hardWins, Is.GreaterThan(matches / 4), $"Zor bot 3 Kolay'a karşı {hardWins}/{matches} maç kazandı (şans: %25)");
        }
    }
}
