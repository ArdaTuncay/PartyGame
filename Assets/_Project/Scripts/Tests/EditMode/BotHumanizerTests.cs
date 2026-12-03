using System;
using System.Collections.Generic;
using Kaos.Bots;
using Kaos.Player;
using Kaos.Player.Grab;
using NUnit.Framework;
using UnityEngine;

namespace Kaos.Tests.EditMode
{
    /// <summary>Bot insanlaştırıcı (2026-12-04): tepki süresi, tutma beklemesi, taşıma süresi, basış hızı, yumuşak dönüş.</summary>
    public sealed class BotHumanizerTests
    {
        private const float Step = 1f / 64f;

        private sealed class ScriptedBrain : ICharacterInputSource
        {
            private readonly Func<int, InputFrame> _script;
            private int _tick;

            public ScriptedBrain(Func<int, InputFrame> script) => _script = script;

            public InputFrame ReadFrame() => _script(_tick++);
        }

        private CharacterAction _action;
        private BotDifficulty _difficulty;

        [SetUp]
        public void Create()
        {
            _action = CharacterAction.Normal;
            _difficulty = BotDifficulty.Create(BotLevel.Hard);
        }

        [TearDown]
        public void Destroy() => UnityEngine.Object.DestroyImmediate(_difficulty);

        private BotHumanizer Wrap(Func<int, InputFrame> script) =>
            new BotHumanizer(new ScriptedBrain(script), () => _action, Step, _difficulty);

        /// <summary>Beyin menzildeki rakibe her fırsatta basar (bas-bırak-bas...). Çıkışta basışların zamanları.</summary>
        private static List<float> PressTimes(BotHumanizer bot, float seconds)
        {
            var times = new List<float>();
            bool was = false;
            for (int i = 0; i < Mathf.RoundToInt(seconds / Step); i++)
            {
                bool held = bot.ReadFrame().GrabHeld;
                if (held && !was)
                {
                    times.Add(i * Step);
                }

                was = held;
            }

            return times;
        }

        [Test]
        public void FreeGrab_WaitsForReaction_ThenCooldown()
        {
            BotHumanizer bot = Wrap(t => new InputFrame { GrabHeld = t % 2 == 0 });
            List<float> presses = PressTimes(bot, 3f);

            Assert.That(presses.Count, Is.GreaterThanOrEqualTo(2));
            Assert.That(presses[0], Is.GreaterThanOrEqualTo(BotDifficulty.GrabReactionFor(BotLevel.Hard) - Step), "menzile girer girmez tutmamalı");
            for (int i = 1; i < presses.Count; i++)
            {
                Assert.That(presses[i] - presses[i - 1], Is.GreaterThanOrEqualTo(BotDifficulty.GrabCooldownFor(BotLevel.Hard) - Step),
                    "iki tutma denemesi arasında beklemeli");
            }
        }

        [Test]
        public void SingleTapDecision_IsStillPressed_AfterReaction()
        {
            // Çöken Zemin / Kalabalık botları menzile girince bir kez basıp vazgeçer: o karar kaybolmamalı, gecikmeli basılmalı.
            BotHumanizer bot = Wrap(t => new InputFrame { GrabHeld = t == 0 });
            List<float> presses = PressTimes(bot, 1f);

            Assert.That(presses.Count, Is.EqualTo(1));
            Assert.That(presses[0], Is.InRange(BotDifficulty.GrabReactionFor(BotLevel.Hard) - Step, BotDifficulty.GrabReactionFor(BotLevel.Hard) + 2 * Step));
        }

        [Test]
        public void Holding_DoesNotChargeBeforeMinimumCarry()
        {
            _action = CharacterAction.Holding;
            BotHumanizer bot = Wrap(t => new InputFrame { GrabHeld = true }); // Beyin tutar tutmaz doldurmak istiyor.
            List<float> presses = PressTimes(bot, 1.5f);

            Assert.That(presses.Count, Is.EqualTo(1));
            Assert.That(presses[0], Is.GreaterThanOrEqualTo(BotDifficulty.MinHoldBeforeThrowFor(BotLevel.Hard) - Step));
        }

        [Test]
        public void GrabDecision_KeepsFacingTheTarget_UntilThePress()
        {
            // Beyin sağdaki rakibe bir kez basıp hemen sola dönüyor: gecikmeli basış gelene kadar bot sağa bakmaya devam etmeli.
            BotHumanizer bot = Wrap(t => t == 0
                ? new InputFrame { Move = Vector2.right * 0.3f, GrabHeld = true }
                : new InputFrame { Move = Vector2.left });
            bool pressed = false;
            for (int i = 0; i < 64 && !pressed; i++)
            {
                InputFrame frame = bot.ReadFrame();
                pressed = frame.GrabHeld;
                Assert.That(frame.Move.x, Is.GreaterThanOrEqualTo(0f), "basıştan önce rakipten dönmemeli (adım " + i + ")");
            }

            Assert.That(pressed, Is.True);
        }

        [Test]
        public void Holding_EarlyCharge_IsDelayed_ButKeepsItsLength()
        {
            // Beyin 0,1 sn'de 20 adımlık doldurmaya başlıyor (fırlatma gücünü mesafeye göre hesaplamış): basış ertelenmeli, süresi aynı kalmalı.
            _action = CharacterAction.Holding;
            BotHumanizer bot = Wrap(t => new InputFrame { GrabHeld = t >= 6 && t < 26 });
            int first = -1, length = 0;
            for (int i = 0; i < 96; i++)
            {
                if (bot.ReadFrame().GrabHeld)
                {
                    first = first < 0 ? i : first;
                    length++;
                }
            }

            Assert.That(first * Step, Is.GreaterThanOrEqualTo(BotDifficulty.MinHoldBeforeThrowFor(BotLevel.Hard) - 2 * Step));
            Assert.That(length, Is.InRange(19, 21), "doldurma süresi (fırlatma gücü) korunmalı");
        }

        [Test]
        public void Held_EscapePresses_NotFasterThanHuman()
        {
            _action = CharacterAction.Held;
            BotHumanizer bot = Wrap(t => new InputFrame { GrabHeld = t % 2 == 0 }); // Saniyede 32 basış ister.
            List<float> presses = PressTimes(bot, 2f);

            Assert.That(presses.Count, Is.InRange(10, 17), "saniyede ~8 basıştan fazla olmamalı");
        }

        [Test]
        public void FlippingMove_IsSmoothed_NoTickToTickReversal()
        {
            // Beyin her adımda sağ-sol arasında gidip geliyor (eski titreme): çıkış her adımda yön değiştirmemeli.
            BotHumanizer bot = Wrap(t => new InputFrame { Move = t % 2 == 0 ? Vector2.right : Vector2.left });
            int reversals = 0;
            Vector2 previous = Vector2.zero;
            for (int i = 0; i < 128; i++)
            {
                Vector2 move = bot.ReadFrame().Move;
                Assert.That(move.magnitude, Is.LessThanOrEqualTo(1.0001f));
                if (previous.sqrMagnitude > 0.0001f && move.sqrMagnitude > 0.0001f && Vector2.Dot(previous, move) < 0f)
                {
                    reversals++;
                }

                previous = move;
            }

            Assert.That(reversals, Is.LessThan(3));
        }

        [Test]
        public void Reversal_TakesTime_ButArrives()
        {
            BotHumanizer bot = Wrap(t => new InputFrame { Move = t < 64 ? Vector2.right : Vector2.left });
            Vector2 move = Vector2.zero;
            for (int i = 0; i < 64; i++)
            {
                move = bot.ReadFrame().Move;
            }

            Assert.That(move.x, Is.GreaterThan(0.9f), "1 sn sonra tam hız sağa");
            move = bot.ReadFrame().Move;
            Assert.That(move.x, Is.GreaterThan(0.5f), "bir adımda tersine dönmemeli");
            for (int i = 0; i < 64; i++)
            {
                move = bot.ReadFrame().Move;
            }

            Assert.That(move.x, Is.LessThan(-0.9f), "1 sn içinde yeni yöne tam hızla dönmeli");
        }
    }
}
