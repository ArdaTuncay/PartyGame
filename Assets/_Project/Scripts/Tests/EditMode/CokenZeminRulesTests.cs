using System.Linq;
using Kaos.Minigames.CokenZemin;
using NUnit.Framework;
using UnityEngine;

namespace Kaos.Tests.EditMode
{
    /// <summary>
    /// Çöken Zemin ızgarası ve tur kurallarını denetler (F06). Varsayılanlar: 2 kat, 12×12 karo, karo 1,5 m
    /// (ızgara 18 m, merkez 0), katlar y = 0 ve y = 6, çökme 1 sn, elenme y &lt; -5. Tick 1/60 sn.
    /// </summary>
    public sealed class CokenZeminRulesTests
    {
        private const float Tick = 1f / 60f;

        private CokenZeminSettings _settings;

        [SetUp]
        public void Create()
        {
            _settings = ScriptableObject.CreateInstance<CokenZeminSettings>();
        }

        [TearDown]
        public void Destroy()
        {
            Object.DestroyImmediate(_settings);
        }

        private TileGrid NewGrid() => new TileGrid(_settings, Tick);

        private CokenZeminRules NewRound(params int[] players) => new CokenZeminRules(_settings, players, 120f, Tick);

        [Test]
        public void Grid_HasTwoFloorsOf144()
        {
            var grid = NewGrid();
            Assert.That(grid.TilesPerFloor, Is.EqualTo(144));
            Assert.That(grid.TileCount, Is.EqualTo(288));
            Assert.That(grid.CollapseTicks, Is.EqualTo(60), "1 sn = 60 tick");
        }

        [Test]
        public void TileAt_MapsPositionsToTiles()
        {
            var grid = NewGrid();
            Assert.That(grid.TileAt(0, new Vector2(-8.9f, -8.9f)), Is.EqualTo(0), "sol alt köşe");
            Assert.That(grid.TileAt(0, new Vector2(8.9f, -8.9f)), Is.EqualTo(11));
            Assert.That(grid.TileAt(0, new Vector2(-8.9f, -7.4f)), Is.EqualTo(12), "bir üst satır");
            Assert.That(grid.TileAt(1, new Vector2(-8.9f, -8.9f)), Is.EqualTo(144), "üst kat");
            Assert.That(grid.TileAt(0, new Vector2(9.1f, 0f)), Is.EqualTo(-1), "ızgara dışı");
            Assert.That(grid.TileAt(2, Vector2.zero), Is.EqualTo(-1), "olmayan kat");
        }

        [Test]
        public void TileCenter_RoundTrips()
        {
            var grid = NewGrid();
            for (int tile = 0; tile < grid.TileCount; tile += 17)
            {
                Vector2 center = grid.TileCenter(tile, out int floor);
                Assert.That(grid.TileAt(floor, center), Is.EqualTo(tile));
            }
        }

        [TestCase(0f, 0)]
        [TestCase(-0.2f, 0)]
        [TestCase(3f, 0)]
        [TestCase(5.8f, 1)]
        [TestCase(6f, 1)]
        [TestCase(-1f, -1)]
        public void FloorAt_UsesFeetHeight(float feet, int expected)
        {
            Assert.That(NewGrid().FloorAt(feet), Is.EqualTo(expected));
        }

        [Test]
        public void SteppedTile_TremblesOneSecond_ThenCollapses_NeverReturns()
        {
            var grid = NewGrid();
            int tile = grid.TileAt(0, Vector2.zero);
            Assert.That(grid.StepOn(tile, 100), Is.True);
            Assert.That(grid.GetState(tile), Is.EqualTo(TileState.Trembling));
            Assert.That(grid.IsStandable(tile), Is.True, "titrerken üstünde durulabilir");

            grid.Advance(159);
            Assert.That(grid.GetState(tile), Is.EqualTo(TileState.Trembling));
            Assert.That(grid.Advance(160), Is.EqualTo(1));
            Assert.That(grid.GetState(tile), Is.EqualTo(TileState.Collapsed));
            Assert.That(grid.CollapseTick(tile), Is.EqualTo(160));

            Assert.That(grid.StepOn(tile, 200), Is.False, "çöken karo geri gelmez");
            grid.Advance(1000);
            Assert.That(grid.GetState(tile), Is.EqualTo(TileState.Collapsed));
        }

        [Test]
        public void SecondsUntilCollapse_CountsDown()
        {
            var grid = NewGrid();
            Assert.That(grid.SecondsUntilCollapse(3), Is.EqualTo(float.PositiveInfinity), "sağlam karo çökmez");

            grid.StepOn(3, 100);
            grid.Advance(130);
            Assert.That(grid.SecondsUntilCollapse(3), Is.EqualTo(0.5f).Within(1e-3f), "60 tick'in 30'u geçti");

            grid.Advance(160);
            Assert.That(grid.SecondsUntilCollapse(3), Is.EqualTo(0f));
        }

        [Test]
        public void SteppingAgain_DoesNotRestartTimer()
        {
            var grid = NewGrid();
            int tile = 5;
            grid.StepOn(tile, 100);
            Assert.That(grid.StepOn(tile, 150), Is.False);
            Assert.That(grid.TrembleStartTick(tile), Is.EqualTo(100), "üstünde durmak süreyi uzatmaz");
        }

        [Test]
        public void GroundedPlayer_TriggersTileUnderFeet_AirborneDoesNot()
        {
            var round = NewRound(1, 2);
            round.ReportPlayer(1, new Vector3(0.1f, 0f, 0.1f), grounded: false, tick: 1);
            int tile = round.Grid.TileAt(0, new Vector2(0.1f, 0.1f));
            Assert.That(round.Grid.GetState(tile), Is.EqualTo(TileState.Solid), "havadayken basılmaz");

            round.ReportPlayer(1, new Vector3(0.1f, 0f, 0.1f), grounded: true, tick: 2);
            Assert.That(round.Grid.GetState(tile), Is.EqualTo(TileState.Trembling));
        }

        [Test]
        public void UpperFloorPlayer_TriggersUpperTile()
        {
            var round = NewRound(1, 2);
            round.ReportPlayer(1, new Vector3(0.1f, 6f, 0.1f), true, 1);

            Assert.That(round.Grid.GetState(round.Grid.TileAt(1, new Vector2(0.1f, 0.1f))), Is.EqualTo(TileState.Trembling));
            Assert.That(round.Grid.GetState(round.Grid.TileAt(0, new Vector2(0.1f, 0.1f))), Is.EqualTo(TileState.Solid));
        }

        [Test]
        public void FallingBelowBottom_Eliminates_InFallOrder()
        {
            var round = NewRound(1, 2, 3);
            Assert.That(round.ReportPlayer(3, new Vector3(0f, -6f, 0f), false, 100), Is.True);
            Assert.That(round.ReportPlayer(2, new Vector3(0f, -4f, 0f), false, 120), Is.False, "henüz elenme çizgisinin üstünde");
            Assert.That(round.ReportPlayer(2, new Vector3(0f, -6f, 0f), false, 140), Is.True);

            Assert.That(round.IsFinished, Is.True);
            var r = round.BuildRanking().ToDictionary(p => p.PlayerId);
            Assert.That(r[1].Place, Is.EqualTo(1));
            Assert.That(r[2].Place, Is.EqualTo(2));
            Assert.That(r[3].Place, Is.EqualTo(3));
        }

        [Test]
        public void LastTwoFallSameTick_ShareFirst()
        {
            var round = NewRound(1, 2);
            round.ReportPlayer(1, new Vector3(0f, -6f, 0f), false, 300);
            round.ReportPlayer(2, new Vector3(0f, -6f, 0f), false, 300);

            Assert.That(round.BuildRanking().All(p => p.Place == 1), Is.True, "aynı anda düşenler ikisi de 1.");
        }

        [Test]
        public void TimeUp_SurvivorsShareFirst()
        {
            var round = NewRound(1, 2);
            round.Advance(120 * 60 - 1);
            Assert.That(round.IsFinished, Is.False);
            round.Advance(120 * 60);
            Assert.That(round.IsFinished, Is.True);
            Assert.That(round.BuildRanking().All(p => p.Place == 1), Is.True);
        }

        [Test]
        public void AfterFinish_NothingChanges()
        {
            var round = NewRound(1, 2);
            round.ReportPlayer(2, new Vector3(0f, -9f, 0f), false, 10);
            round.ReportPlayer(1, new Vector3(0f, 0f, 0f), true, 11);

            Assert.That(round.Grid.GetState(round.Grid.TileAt(0, Vector2.zero)), Is.EqualTo(TileState.Solid),
                "tur bitince karo tetiklenmez");
        }

        [Test]
        public void StandableCount_DropsAsTilesCollapse()
        {
            var grid = NewGrid();
            grid.StepOn(0, 0);
            grid.StepOn(1, 0);
            grid.Advance(60);

            Assert.That(grid.StandableCount(0), Is.EqualTo(142));
            Assert.That(grid.StandableCount(1), Is.EqualTo(144));
        }

        [Test]
        public void UpperFloor_FadesOnlyWhenViewerBelowIt()
        {
            Assert.That(TileFloor.IsAboveViewer(6f, 0.5f), Is.True, "Alt kattaki oyuncu: üst kat saydam");
            Assert.That(TileFloor.IsAboveViewer(6f, 6.1f), Is.False, "Üst katta duran: kendi katı saydamlaşmaz");
            Assert.That(TileFloor.IsAboveViewer(6f, 7.5f), Is.False, "Zıplarken katı saydamlaşmaz");
            Assert.That(TileFloor.IsAboveViewer(0f, 0.2f), Is.False, "En alt kat hiç saydamlaşmaz");
        }
    }
}
