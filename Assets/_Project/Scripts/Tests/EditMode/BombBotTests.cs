using System.Collections.Generic;
using System.Linq;
using Kaos.Bots;
using Kaos.Player;
using Kaos.Player.Grab;
using NUnit.Framework;
using UnityEngine;

namespace Kaos.Tests.EditMode
{
    /// <summary>Sıcak Bomba Kolay botunu denetler (F07 Adım 7; arena yarı genişliği 7 m, 60 Hz adım).</summary>
    public sealed class BombBotTests
    {
        private const float Step = 1f / 60f;

        private Vector2 _self;
        private List<Vector2> _rivals;
        private bool _hasBomb;
        private bool _canPass;
        private bool _active;
        private Vector2 _bombAt;
        private CharacterAction _action;
        private BotDifficulty _difficulty;

        [SetUp]
        public void Create()
        {
            _self = Vector2.zero;
            _rivals = new List<Vector2>();
            _hasBomb = false;
            _canPass = true;
            _active = true;
            _bombAt = Vector2.zero;
            _action = CharacterAction.Normal;
            _difficulty = BotDifficulty.Create(BotLevel.Easy);
        }

        [TearDown]
        public void Destroy()
        {
            Object.DestroyImmediate(_difficulty);
        }

        private BombBot NewBot(int seed = 1)
        {
            return new BombBot(seed, Step, _difficulty,
                () => new BotSnapshot(_self, _action, _rivals, 7f),
                () => new BombView(_active, _hasBomb, _hasBomb && _canPass, _hasBomb ? _self : _bombAt));
        }

        private static List<InputFrame> Run(BombBot bot, float seconds)
        {
            var frames = new List<InputFrame>();
            for (int i = 0; i < Mathf.RoundToInt(seconds / Step); i++)
            {
                frames.Add(bot.ReadFrame());
            }

            return frames;
        }

        private static int Throws(List<InputFrame> frames)
        {
            int releases = 0;
            for (int i = 1; i < frames.Count; i++)
            {
                if (frames[i].GrabReleased(frames[i - 1]))
                {
                    releases++;
                }
            }

            return releases;
        }

        [Test]
        public void WithBomb_RunsToNearestRival()
        {
            _hasBomb = true;
            // Fırlatma mesafesinin (6 m) dışındaki en yakın rakibe koşar; yakına gelince fırlatır (değmek vermez).
            _rivals.Add(new Vector2(0f, 6.5f));
            _rivals.Add(new Vector2(0f, -6.9f));
            var frames = Run(NewBot(), 2f);

            // Ara sıra hata yapıp dolaşabilir; çoğunlukla en yakın rakibe koşmalı.
            Assert.That(frames.Average(f => f.Move.y), Is.GreaterThan(0.5f), "en yakın rakibe (+z) koşmalı");
        }

        [Test]
        public void WithBomb_RivalAtMidRange_SometimesThrows()
        {
            _hasBomb = true;
            _rivals.Add(new Vector2(4f, 0f));
            Assert.That(Throws(Run(NewBot(), 5f)), Is.GreaterThan(0), "5 sn'de en az bir kez fırlatmalı");
        }

        [Test]
        public void WithBomb_OnCooldown_NeverThrows()
        {
            _hasBomb = true;
            _canPass = false;
            _rivals.Add(new Vector2(4f, 0f));
            foreach (InputFrame f in Run(NewBot(), 5f))
            {
                Assert.That(f.GrabHeld, Is.False);
            }
        }

        [Test]
        public void WithoutBomb_RunsAwayFromBomb()
        {
            _bombAt = new Vector2(2f, 0f);
            _rivals.Add(_bombAt);
            var frames = Run(NewBot(), 2f);

            Assert.That(frames.Average(f => f.Move.x), Is.LessThan(-0.3f), "çoğunlukla bombadan (−x) uzaklaşmalı");
            Assert.That(frames.Any(f => f.GrabHeld), Is.False);
        }

        [Test]
        public void Fleeing_AtWall_DoesNotPushIntoWall()
        {
            _self = new Vector2(-6.5f, 0f);
            _bombAt = new Vector2(-4f, 0f);
            var frames = Run(NewBot(), 2f);

            Assert.That(frames.All(f => f.Move.x >= -0.001f), Is.True, "duvara (−x) doğru hiç itmemeli");
            Assert.That(frames.Average(f => f.Move.magnitude), Is.GreaterThan(0.3f), "çoğunlukla hareket etmeli");
        }

        [Test]
        public void Carrier_CloseToRival_ThrowsInsteadOfTouching()
        {
            // Değmek bomba vermez: bombalı bot yakındaki rakibe de Tut tuşunu basıp bırakarak fırlatmalı.
            _hasBomb = true;
            _rivals.Add(new Vector2(1.2f, 0f));
            var frames = Run(NewBot(3), 12f);

            Assert.That(frames.Any(f => f.GrabHeld), Is.True, "yakındaki rakibe fırlatmayı denemeli");
        }

        [Test]
        public void BombOnGround_LastThrower_WalksToIt()
        {
            _self = new Vector2(-3f, 0f);
            _bombAt = new Vector2(3f, 0f);
            var bot = new BombBot(1, Step, _difficulty,
                () => new BotSnapshot(_self, _action, _rivals, 7f),
                () => new BombView(true, false, false, _bombAt, 0, bombOnGround: true, selfIsLastThrower: true));
            var frames = Run(bot, 3f);

            Assert.That(frames.Average(f => f.Move.x), Is.GreaterThan(0.5f), "yerdeki bombaya (+x) yürümeli");
            Assert.That(frames.Any(f => f.GrabHeld), Is.False);
        }

        /// <summary>Hareketi basitçe uygular (5 m/sn, duvarlar içinde) ve botu çalıştırır.</summary>
        private void Simulate(BombBot bot, float seconds, float half = 7f)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds / Step); i++)
            {
                InputFrame f = bot.ReadFrame();
                _self += Vector2.ClampMagnitude(f.Move, 1f) * 5f * Step;
                float wall = half + 0.4f; // Karakter duvara bu kadar yaklaşabilir (Sıcak Bomba: bomba ≤ yarı genişlik, duvar biraz dışarıda).
                _self = new Vector2(Mathf.Clamp(_self.x, -wall, wall), Mathf.Clamp(_self.y, -wall, wall));
            }
        }

        [TestCase(BotLevel.Easy)]
        [TestCase(BotLevel.Hard)]
        public void BombOnGround_InCorner_LastThrowerReachesIt(BotLevel level)
        {
            // 2026-12-04 hata: köşeye düşen kendi bombasına duvar kaçınması yüzünden ulaşamıyor, bombayla patlıyordu.
            Object.DestroyImmediate(_difficulty);
            _difficulty = BotDifficulty.Create(level);
            _self = new Vector2(1f, 2f);
            var corner = new Vector2(7f, 7f);
            var bot = new BombBot(4, Step, _difficulty,
                () => new BotSnapshot(_self, _action, _rivals, 7f),
                () => new BombView(true, false, false, corner, 2, bombOnGround: true, selfIsLastThrower: true));

            Simulate(bot, 3f);

            Assert.That(Vector2.Distance(_self, corner), Is.LessThan(1.1f), "dokunma mesafesine (1,1 m) girmeli");
        }

        [Test]
        public void Fleeing_IntoWall_SlidesAlongInsteadOfStopping()
        {
            // Bomba merkez tarafında: kaçış yönü duvara doğru. Bot yerinde titremek yerine duvar boyunca kaymalı.
            _self = new Vector2(-6.3f, 1f);
            _bombAt = new Vector2(-3.5f, 1f);
            Vector2 start = _self;
            Simulate(NewBot(2), 1.5f);

            Assert.That(Vector2.Distance(start, _self), Is.GreaterThan(1.5f), "duvar dibinde takılı kalmamalı");
        }

        [Test]
        public void BombOnGround_OtherPlayer_IgnoresIt()
        {
            _self = new Vector2(-3f, 0f);
            _bombAt = new Vector2(-2f, 0f);
            var bot = new BombBot(1, Step, _difficulty,
                () => new BotSnapshot(_self, _action, _rivals, 7f),
                () => new BombView(true, false, false, _bombAt, 0, bombOnGround: true, selfIsLastThrower: false));
            var frames = Run(bot, 3f);

            // Kaçmaya da yaklaşmaya da gerek yok: bomba yerde ve benim sorumluluğumda değil.
            Assert.That(frames.Any(f => f.GrabHeld), Is.False);
            Assert.That(frames.Average(f => f.Move.x), Is.InRange(-0.7f, 0.7f));
        }

        [Test]
        public void MoveNeverLongerThanOne_AndDeterministic()
        {
            _hasBomb = true;
            _rivals.Add(new Vector2(3f, 3f));
            var a = Run(NewBot(5), 5f);
            var b = Run(NewBot(5), 5f);
            for (int i = 0; i < a.Count; i++)
            {
                Assert.That(a[i].Move.magnitude, Is.LessThanOrEqualTo(1.0001f));
                Assert.That(a[i].Move, Is.EqualTo(b[i].Move));
            }
        }

        [Test]
        public void WithRoute_WalksTowardNextCorner_InsteadOfStraight()
        {
            // Bomba bende, rakip tam doğuda; yol bulucu kuzeydeki bir köşeden dolaştırıyor (araya sütun girmiş gibi).
            _hasBomb = true;
            _canPass = false; // Fırlatmasın, yürüsün.
            _rivals.Add(new Vector2(5f, 0f));
            Vector2 corner = new Vector2(1f, 2f);
            var bot = new BombBot(3, Step, _difficulty,
                () => new BotSnapshot(_self, _action, _rivals, 7f),
                () => new BombView(_active, _hasBomb, false, _self),
                (from, to) => corner);

            List<InputFrame> frames = Run(bot, 2f);
            Vector2 move = frames.Last().Move;
            Assert.That(move.magnitude, Is.GreaterThan(0.5f));
            Assert.That(Vector2.Angle(move, corner), Is.LessThan(1f), "Bot köşeye yönelmeli");
        }

        private static Vector2 Clamp(Vector2 p) => new Vector2(Mathf.Clamp(p.x, -7f, 7f), Mathf.Clamp(p.y, -7f, 7f));
    }
}
