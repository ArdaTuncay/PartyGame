using System.Collections.Generic;
using Kaos.Bots;
using Kaos.Player;
using Kaos.Player.Grab;
using NUnit.Framework;
using UnityEngine;

namespace Kaos.Tests.EditMode
{
    /// <summary>İtiş Ringi botunu (Kolay seviye) denetler (F05 Adım 4; 60 Hz adım, güvenli yarıçap 8 m).</summary>
    public sealed class RingBotTests
    {
        private const float Step = 1f / 60f;
        private const float Radius = 8f;

        private GrabThrowSettings _grab;
        private BotDifficulty _difficulty;
        private Vector2 _self;
        private CharacterAction _action;
        private List<Vector2> _rivals;
        private float _safeRadius;

        [SetUp]
        public void Create()
        {
            _grab = ScriptableObject.CreateInstance<GrabThrowSettings>();
            _difficulty = BotDifficulty.Create(BotLevel.Easy);
            _self = Vector2.zero;
            _action = CharacterAction.Normal;
            _rivals = new List<Vector2>();
            _safeRadius = Radius;
        }

        [TearDown]
        public void Destroy()
        {
            Object.DestroyImmediate(_grab);
            Object.DestroyImmediate(_difficulty);
        }

        private RingBot NewBot(int seed = 1)
        {
            return new RingBot(seed, Step, _grab, _difficulty, () => new BotSnapshot(_self, _action, _rivals, _safeRadius));
        }

        private static List<InputFrame> Run(RingBot bot, float seconds)
        {
            var frames = new List<InputFrame>();
            for (int i = 0; i < Mathf.RoundToInt(seconds / Step); i++)
            {
                frames.Add(bot.ReadFrame());
            }

            return frames;
        }

        private static int CountPresses(List<InputFrame> frames)
        {
            int presses = 0;
            for (int i = 1; i < frames.Count; i++)
            {
                if (frames[i].GrabPressed(frames[i - 1]))
                {
                    presses++;
                }
            }

            return presses + (frames.Count > 0 && frames[0].GrabHeld ? 1 : 0);
        }

        [Test]
        public void NearEdge_HeadsToCenter_Immediately()
        {
            _self = new Vector2(7f, 0f);
            InputFrame frame = NewBot().ReadFrame();

            Assert.That(frame.Move.x, Is.LessThan(-0.9f), "merkeze (−x) yürümeli");
        }

        [Test]
        public void TremblingRing_ShrinksSafeArea_BotRetreats()
        {
            _self = new Vector2(0f, 5f);
            _safeRadius = 5.5f; // dış halka titriyor
            InputFrame frame = NewBot().ReadFrame();

            Assert.That(frame.Move.y, Is.LessThan(-0.9f));
        }

        [Test]
        public void RivalInReach_GetsGrabbedSoon()
        {
            _rivals.Add(new Vector2(0.8f, 0f));
            int presses = CountPresses(Run(NewBot(), 8f));

            // Kolay bot her kararda saldırmaz (saldırganlık %35, hata payı %15) ama birkaç saniyede mutlaka dener.
            Assert.That(presses, Is.GreaterThan(0), "8 sn içinde yakındaki rakibi tutmaya çalışmalı");
        }

        [Test]
        public void RivalNearby_BotWalksToward()
        {
            _rivals.Add(new Vector2(3f, 0f));
            var frames = Run(NewBot(4), 4f);

            Assert.That(frames.Exists(f => f.Move.x > 0.6f), Is.True, "rakibe doğru yürümeli (Kolay: 0,75 hız)");
        }

        [Test]
        public void Holding_ChargesThenReleases_AimingOutward()
        {
            _self = new Vector2(2f, 0f);
            _action = CharacterAction.Holding;
            var frames = Run(NewBot(), 1.5f);

            int chargeStart = frames.FindIndex(f => f.GrabHeld);
            Assert.That(chargeStart, Is.GreaterThan(0), "önce tuş bırakılı bir an olmalı (tutma basışı bitsin)");
            int release = frames.FindIndex(chargeStart, f => !f.GrabHeld);
            Assert.That(release, Is.GreaterThan(chargeStart), "doldurup bırakmalı (fırlatma)");
            Assert.That(frames[chargeStart].Move.x, Is.GreaterThan(0f), "merkezden dışarı bakmalı");

            float charged = (release - chargeStart) * Step;
            Assert.That(charged, Is.LessThanOrEqualTo(_grab.ChargeTime), "Kolay bot tam güç kullanmaz");
        }

        [Test]
        public void Held_MashesToEscape()
        {
            _action = CharacterAction.Held;
            int presses = CountPresses(Run(NewBot(), 3f));

            Assert.That(presses, Is.GreaterThanOrEqualTo(_grab.EscapePresses), "3 sn'de kurtulacak kadar basmalı");
            Assert.That(presses, Is.LessThan(30), "Kolay bot çok hızlı basmaz");
        }

        [TestCase(CharacterAction.Stunned)]
        [TestCase(CharacterAction.Thrown)]
        [TestCase(CharacterAction.Eliminated)]
        public void CannotAct_SendsNoInput(CharacterAction action)
        {
            _action = action;
            _rivals.Add(new Vector2(0.5f, 0f));
            foreach (InputFrame f in Run(NewBot(), 1f))
            {
                Assert.That(f.Move, Is.EqualTo(Vector2.zero));
                Assert.That(f.GrabHeld || f.JumpHeld, Is.False);
            }
        }

        [Test]
        public void MoveNeverLongerThanOne()
        {
            _rivals.Add(new Vector2(2f, 2f));
            for (int seed = 0; seed < 10; seed++)
            {
                foreach (InputFrame f in Run(NewBot(seed), 10f))
                {
                    Assert.That(f.Move.magnitude, Is.LessThanOrEqualTo(1.0001f));
                }
            }
        }

        [Test]
        public void SameSeed_SameInputs()
        {
            _rivals.Add(new Vector2(3f, -1f));
            var a = Run(NewBot(9), 5f);
            var b = Run(NewBot(9), 5f);

            for (int i = 0; i < a.Count; i++)
            {
                Assert.That(a[i].Move, Is.EqualTo(b[i].Move));
                Assert.That(a[i].GrabHeld, Is.EqualTo(b[i].GrabHeld));
            }
        }

        [Test]
        public void SimpleWalkSimulation_NeverWalksOffShrinkingPlatform()
        {
            // 7 m/sn yürüyüş; platform 20, 35, 50. sn'de küçülür. Bot kendi isteğiyle hiç düşmemeli.
            var bot = NewBot(3);
            _rivals.Add(new Vector2(-2f, 1f));
            float t = 0f;
            for (int i = 0; i < 60 * 60; i++, t += Step)
            {
                _safeRadius = t < 18.5f ? 8f : t < 33.5f ? 6.17f : t < 48.5f ? 4.33f : 2.5f;
                float standing = t < 20f ? 8f : t < 35f ? 6.17f : t < 50f ? 4.33f : 2.5f;
                _self += bot.ReadFrame().Move * (7f * Step);
                Assert.That(_self.magnitude, Is.LessThan(standing), $"{t:F1}. sn'de platformdan çıktı");
            }
        }
    }
}
