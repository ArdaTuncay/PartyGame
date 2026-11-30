using System.Collections.Generic;
using Kaos.Bots;
using Kaos.Minigames.CokenZemin;
using Kaos.Player;
using Kaos.Player.Grab;
using NUnit.Framework;
using UnityEngine;

namespace Kaos.Tests.EditMode
{
    /// <summary>
    /// Çöken Zemin Kolay botunu denetler (F06 Adım 5). Varsayılan ızgara: 12×12, karo 1,5 m, çökme 1 sn; 60 Hz adım.
    /// Basit simülasyon: bot 5 m/sn × girdi hızla kayar, bastığı karo titrer ve çöker.
    /// </summary>
    public sealed class FloorBotTests
    {
        private const float Step = 1f / 60f;
        private const float Speed = 5f;

        private CokenZeminSettings _settings;
        private GrabThrowSettings _grab;
        private BotDifficulty _difficulty;
        private TileGrid _grid;
        private Vector2 _self;
        private float _height;
        private CharacterAction _action;

        [SetUp]
        public void Create()
        {
            _settings = ScriptableObject.CreateInstance<CokenZeminSettings>();
            _grab = ScriptableObject.CreateInstance<GrabThrowSettings>();
            _difficulty = BotDifficulty.Create(BotLevel.Easy);
            _grid = new TileGrid(_settings, Step);
            _self = new Vector2(0.75f, 0.75f);
            _height = 0f;
            _action = CharacterAction.Normal;
        }

        [TearDown]
        public void Destroy()
        {
            Object.DestroyImmediate(_settings);
            Object.DestroyImmediate(_grab);
            Object.DestroyImmediate(_difficulty);
        }

        private FloorBot NewBot(int seed = 1)
        {
            return new FloorBot(seed, Step, _grid, _grab, _difficulty,
                () => new BotSnapshot(_self, _action, new List<Vector2>(), 0f, _height));
        }

        /// <summary>Botu çalıştırır; bastığı karolar titrer/çöker. Çökmüş karoya basarsa düştüğü saniyeyi döndürür (-1: düşmedi).</summary>
        private float Simulate(FloorBot bot, float seconds)
        {
            const int airTicks = 36;   // Zıplama: yaklaşık 0,6 sn havada (bu sürede karoya basılmaz).
            const int bufferTicks = 6; // Zıplama tamponu 0,1 sn (CharacterMotor: yere değmeden az önce basılan zıplama sayılır).
            int airLeft = 0;
            int buffered = 0;
            InputFrame previous = default;
            for (int tick = 1; tick <= Mathf.RoundToInt(seconds / Step); tick++)
            {
                InputFrame frame = bot.ReadFrame();
                _self += frame.Move * (Speed * Step);
                if (frame.JumpPressed(previous))
                {
                    buffered = bufferTicks;
                }

                if (airLeft == 0 && buffered > 0)
                {
                    airLeft = airTicks;
                    buffered = 0;
                }

                buffered = Mathf.Max(0, buffered - 1);

                previous = frame;
                if (airLeft > 0)
                {
                    airLeft--;
                    _grid.Advance(tick);
                    continue;
                }

                int tile = _grid.TileAt(0, _self);
                if (!_grid.IsStandable(tile))
                {
                    return tick * Step;
                }

                _grid.StepOn(tile, tick);
                _grid.Advance(tick);
            }

            return -1f;
        }

        [Test]
        public void Trapped_JumpsOverHoleToSolidTile()
        {
            // Bot 1 karoluk bir adada; çevresindeki halka çökmüş, iki karo ötesi sağlam.
            int here = _grid.TileAt(0, _self);
            Vector2 center = _grid.TileCenter(here, out _);
            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dz = -1; dz <= 1; dz++)
                {
                    int tile = _grid.TileAt(0, center + new Vector2(dx, dz) * _settings.TileSize);
                    if (tile != here)
                    {
                        _grid.StepOn(tile, 0);
                    }
                }
            }

            _grid.Advance(60);
            _self = center;
            var bot = NewBot();
            bool jumped = false;
            InputFrame previous = default;
            for (int i = 0; i < 60 && !jumped; i++)
            {
                InputFrame frame = bot.ReadFrame();
                jumped = frame.JumpPressed(previous);
                previous = frame;
                _self += frame.Move * (Speed * Step);
            }

            Assert.That(jumped, Is.True, "sıkışınca zıplamalı");
            Assert.That(_grid.GetState(bot.TargetTile), Is.EqualTo(TileState.Solid), "zıplama hedefi sağlam karo");
            Assert.That(Vector2.Distance(_grid.TileCenter(bot.TargetTile, out _), center), Is.GreaterThan(_settings.TileSize * 1.5f),
                "çukurun ötesine");
        }

        [Test]
        public void KeepsMoving_PicksSolidTargetNearby()
        {
            var bot = NewBot();
            InputFrame frame = bot.ReadFrame();

            Assert.That(frame.Move.magnitude, Is.GreaterThan(0.5f), "durmamalı");
            Assert.That(bot.TargetTile, Is.GreaterThanOrEqualTo(0));
            Assert.That(_grid.GetState(bot.TargetTile), Is.EqualTo(TileState.Solid));
            Assert.That(frame.GrabHeld, Is.False, "Kolay bot kimseyi tutmaz");
        }

        [Test]
        public void NeverTargetsAcrossHoles()
        {
            // Botun çevresindeki bütün karolar (kendi karosu hariç) çökmüş: gidecek yer yok → yürümez, çukura atlamaz.
            int here = _grid.TileAt(0, _self);
            for (int tile = 0; tile < _grid.TilesPerFloor; tile++)
            {
                if (tile != here)
                {
                    _grid.StepOn(tile, 0);
                }
            }

            _grid.Advance(60);
            InputFrame frame = NewBot().ReadFrame();

            Assert.That(frame.Move, Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void SolidTileFarAway_PreferredOverTremblingNearby()
        {
            // Yakındaki her karo titriyor; yalnızca en uzak köşe sağlam (yolu da titreyen karolardan geçiyor).
            int corner = _grid.TilesPerFloor - 1;
            for (int tile = 0; tile < _grid.TilesPerFloor; tile++)
            {
                if (tile != corner)
                {
                    _grid.StepOn(tile, 0);
                }
            }

            var bot = NewBot();
            InputFrame frame = bot.ReadFrame();
            Assert.That(frame.Move.magnitude, Is.GreaterThan(0.5f), "durmak = düşmek; hareket etmeli");
            Assert.That(bot.TargetTile, Is.Not.EqualTo(-1));
        }

        [Test]
        public void SolidTargetAvailable_NeverPicksTrembling()
        {
            // Bir sıra karo titriyor, gerisi sağlam: hedef hep sağlam olmalı.
            for (int tile = 0; tile < 12; tile++)
            {
                _grid.StepOn(tile, 0);
            }

            var bot = NewBot(5);
            for (int i = 0; i < 120; i++)
            {
                bot.ReadFrame();
                Assert.That(_grid.GetState(bot.TargetTile), Is.EqualTo(TileState.Solid));
            }
        }

        [Test]
        public void SurvivesAlone_ForLongTime()
        {
            for (int seed = 0; seed < 10; seed++)
            {
                Destroy();
                Create();
                float fellAt = Simulate(NewBot(seed), 40f);
                Assert.That(fellAt < 0f || fellAt > 20f, Is.True,
                    $"tohum {seed}: {fellAt:F1}. sn'de çukura yürüdü (zeminin çoğu sağlamken düşmemeli)");
            }
        }

        [Test]
        public void AvoidsEdges_WhenInteriorIsAvailable()
        {
            var bot = NewBot(3);
            int edgeTargets = 0, total = 0;
            int n = _settings.TilesPerSide;
            for (int tick = 1; tick <= 600; tick++)
            {
                _self += bot.ReadFrame().Move * (Speed * Step);
                if (bot.TargetTile >= 0)
                {
                    total++;
                    int inFloor = bot.TargetTile % _grid.TilesPerFloor;
                    int column = inFloor % n, row = inFloor / n;
                    if (column == 0 || row == 0 || column == n - 1 || row == n - 1)
                    {
                        edgeTargets++;
                    }
                }
            }

            Assert.That(edgeTargets, Is.LessThan(total / 10), "sağlam iç karolar varken kenarı seçmemeli");
        }

        [Test]
        public void Held_MashesToEscape()
        {
            _action = CharacterAction.Held;
            var bot = NewBot();
            InputFrame previous = default;
            int presses = 0;
            for (int i = 0; i < 180; i++)
            {
                InputFrame frame = bot.ReadFrame();
                if (frame.GrabPressed(previous))
                {
                    presses++;
                }

                previous = frame;
            }

            Assert.That(presses, Is.GreaterThanOrEqualTo(8));
        }

        [Test]
        public void Falling_SendsNoMove()
        {
            _height = -2f;
            Assert.That(NewBot().ReadFrame().Move, Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void UpperFloor_TargetsUpperFloorTiles()
        {
            _height = 6f;
            var bot = NewBot();
            bot.ReadFrame();
            Assert.That(bot.TargetTile / _grid.TilesPerFloor, Is.EqualTo(1));
        }
    }
}
