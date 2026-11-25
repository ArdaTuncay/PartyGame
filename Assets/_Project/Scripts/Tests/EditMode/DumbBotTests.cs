using System;
using System.Collections.Generic;
using System.Linq;
using Kaos.Bots;
using Kaos.Player;
using NUnit.Framework;
using UnityEngine;

namespace Kaos.Tests.EditMode
{
    /// <summary>Test botunun ürettiği girdiyi denetler (F04 Adım 8; 60 Hz adım).</summary>
    public sealed class DumbBotTests
    {
        private const float Step = 1f / 60f;

        private static List<InputFrame> Run(ICharacterInputSource source, float seconds)
        {
            int steps = Mathf.RoundToInt(seconds / Step);
            return Enumerable.Range(0, steps).Select(_ => source.ReadFrame()).ToList();
        }

        [Test]
        public void IsAnInputSource()
        {
            Assert.That(new DumbBot(1, Step), Is.InstanceOf<ICharacterInputSource>());
        }

        [Test]
        public void MoveIsNeverLongerThanOne_AndNeverGrabs()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                foreach (InputFrame frame in Run(new DumbBot(seed, Step), 30f))
                {
                    Assert.That(frame.Move.magnitude, Is.LessThanOrEqualTo(1.0001f));
                    Assert.That(frame.GrabHeld, Is.False);
                }
            }
        }

        [Test]
        public void ChangesDirectionOverTime()
        {
            var directions = Run(new DumbBot(5, Step), 30f)
                .Where(f => f.Move != Vector2.zero)
                .Select(f => f.Move)
                .Distinct()
                .Count();

            Assert.That(directions, Is.GreaterThanOrEqualTo(5), "30 sn'de birkaç kez yön değiştirmeli");
        }

        [Test]
        public void SometimesJumps_WithSingleStepPresses()
        {
            var frames = Run(new DumbBot(3, Step), 60f);
            int presses = 0;
            for (int i = 1; i < frames.Count; i++)
            {
                if (frames[i].JumpPressed(frames[i - 1]))
                {
                    presses++;
                    Assert.That(i + 1 < frames.Count && frames[i + 1].JumpHeld, Is.False, "zıplama tek adım basılı kalmalı");
                }
            }

            Assert.That(presses, Is.GreaterThan(0), "60 sn'de en az bir kez zıplamalı");
        }

        [Test]
        public void SameSeed_SameInputs()
        {
            var a = Run(new DumbBot(9, Step), 10f);
            var b = Run(new DumbBot(9, Step), 10f);

            Assert.That(a.Select(f => f.Move), Is.EqualTo(b.Select(f => f.Move)));
            Assert.That(a.Select(f => f.JumpHeld), Is.EqualTo(b.Select(f => f.JumpHeld)));
        }

        [Test]
        public void OutsideWanderRadius_HeadsBackToCenter()
        {
            var position = new Vector2(10f, 0f);
            var bot = new DumbBot(2, Step, () => position, wanderRadius: 6f);

            foreach (InputFrame frame in Run(bot, 5f))
            {
                Assert.That(frame.Move.x, Is.EqualTo(-1f).Within(1e-4f));
                Assert.That(frame.Move.y, Is.EqualTo(0f).Within(1e-4f));
            }
        }

        [Test]
        public void SimpleWalkSimulation_StaysNearCenter()
        {
            // Hızı 7 m/sn olan basit bir yürüyüş: bot 60 sn boyunca merkezden fazla uzaklaşmamalı.
            Vector2 position = Vector2.zero;
            var bot = new DumbBot(11, Step, () => position, wanderRadius: 6f);
            float farthest = 0f;

            for (int i = 0; i < 60 * 60; i++)
            {
                position += bot.ReadFrame().Move * (7f * Step);
                farthest = Mathf.Max(farthest, position.magnitude);
            }

            Assert.That(farthest, Is.LessThan(6.5f));
        }

        [Test]
        public void NonPositiveStep_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new DumbBot(1, 0f));
        }
    }
}
