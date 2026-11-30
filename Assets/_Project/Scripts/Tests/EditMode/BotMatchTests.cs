using System.Collections.Generic;
using System.Linq;
using Kaos.Bots;
using Kaos.DevTools;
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
    /// Otomatik bot maçları (F08 Adım 8): üç mini oyun her zorlukta takılmadan bitiyor; karışık maçlarda zor bot kolaydan,
    /// orta bot kolaydan çok puan topluyor. Gerçek varsayılan ayar dosyaları ve gerçek tut-fırlat kuralları kullanılır.
    /// </summary>
    public sealed class BotMatchTests
    {
        private const string Minigames = "Assets/_Project/ScriptableObjects/Minigames/";

        private ItisRingiSettings _ring;
        private CokenZeminSettings _floor;
        private SicakBombaSettings _bomb;
        private GrabThrowSettings _grab;
        private BotDifficulty _easy, _medium, _hard;

        [OneTimeSetUp]
        public void Load()
        {
            _ring = AssetDatabase.LoadAssetAtPath<ItisRingiSettings>(Minigames + "ItisRingi/DefaultItisRingi.asset");
            _floor = AssetDatabase.LoadAssetAtPath<CokenZeminSettings>(Minigames + "CokenZemin/DefaultCokenZemin.asset");
            _bomb = AssetDatabase.LoadAssetAtPath<SicakBombaSettings>(Minigames + "SicakBomba/DefaultSicakBomba.asset");
            _grab = AssetDatabase.LoadAssetAtPath<GrabThrowSettings>("Assets/_Project/ScriptableObjects/Player/DefaultGrabThrow.asset");
            _easy = BotDifficulty.Create(BotLevel.Easy);
            _medium = BotDifficulty.Create(BotLevel.Medium);
            _hard = BotDifficulty.Create(BotLevel.Hard);
            Assert.That(_ring != null && _floor != null && _bomb != null && _grab != null, Is.True, "varsayılan ayar dosyaları yok");
        }

        [OneTimeTearDown]
        public void Destroy()
        {
            Object.DestroyImmediate(_easy);
            Object.DestroyImmediate(_medium);
            Object.DestroyImmediate(_hard);
        }

        private BotDifficulty Level(BotLevel level) => level == BotLevel.Easy ? _easy : level == BotLevel.Medium ? _medium : _hard;

        private BotMatchSimulator.Result Run(string game, BotDifficulty[] bots, int seed)
        {
            switch (game)
            {
                case "ring": return BotMatchSimulator.RunRing(_ring, _grab, bots, seed);
                case "floor": return BotMatchSimulator.RunFloor(_floor, _grab, bots, seed);
                default: return BotMatchSimulator.RunBomb(_bomb, bots, seed + 1);
            }
        }

        [Test]
        public void EveryGame_EveryLevel_RoundsFinishWithValidRanking(
            [Values("ring", "floor", "bomb")] string game,
            [Values(BotLevel.Easy, BotLevel.Medium, BotLevel.Hard)] BotLevel level)
        {
            BotDifficulty d = Level(level);
            for (int seed = 0; seed < 5; seed++)
            {
                var result = Run(game, new[] { d, d, d, d }, seed);
                Assert.That(result.Finished, Is.True, $"{game}/{level}/{seed}: tur bitmedi (takılma?)");
                Assert.That(result.Ranking.Count, Is.EqualTo(4));
                Assert.That(result.Ranking.Count(p => p.Place == 1), Is.GreaterThanOrEqualTo(1));
                Assert.That(result.Seconds, Is.LessThan(150f), "tur makul sürede bitmeli");
            }
        }

        /// <summary>Karışık maç: 1. ve 3. oyuncu zayıf seviye, 2. ve 4. güçlü seviye; toplam puanları döndürür.</summary>
        private (int weak, int strong) Mixed(string game, BotDifficulty weak, BotDifficulty strong, int rounds)
        {
            int weakPoints = 0, strongPoints = 0;
            for (int seed = 0; seed < rounds; seed++)
            {
                var result = Run(game, new[] { weak, strong, weak, strong }, seed);
                weakPoints += result.PointsOf(1) + result.PointsOf(3);
                strongPoints += result.PointsOf(2) + result.PointsOf(4);
            }

            return (weakPoints, strongPoints);
        }

        [Test]
        public void Mixed_HardBeatsEasy([Values("ring", "floor", "bomb")] string game)
        {
            var (weak, strong) = Mixed(game, _easy, _hard, 30);
            Assert.That(strong, Is.GreaterThan(weak * 1.3f), $"{game}: Zor {strong} - Kolay {weak}");
        }

        [Test]
        public void Mixed_MediumBeatsEasy([Values("ring", "floor", "bomb")] string game)
        {
            var (weak, strong) = Mixed(game, _easy, _medium, 30);
            Assert.That(strong, Is.GreaterThan(weak * 1.2f), $"{game}: Orta {strong} - Kolay {weak}");
        }

        [Test]
        public void Mixed_HardAtLeastAsGoodAsMedium_AcrossAllGames()
        {
            int medium = 0, hard = 0;
            foreach (string game in new[] { "ring", "floor", "bomb" })
            {
                var (weak, strong) = Mixed(game, _medium, _hard, 30);
                medium += weak;
                hard += strong;
            }

            Assert.That(hard, Is.GreaterThan(medium), $"üç oyun toplamı: Zor {hard} - Orta {medium}");
        }
    }
}
