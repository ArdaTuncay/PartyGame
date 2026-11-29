using System.Linq;
using Kaos.Minigames.Yanki;
using NUnit.Framework;
using UnityEngine;

namespace Kaos.Tests.EditMode
{
    /// <summary>Yankı kuralları (F15): kayıt, hayalet yolu, döngü, savurma. Tick 1/60 sn.</summary>
    public sealed class YankiRulesTests
    {
        private const float Tick = 1f / 60f;
        private YankiSettings _settings;

        [SetUp]
        public void Create()
        {
            _settings = ScriptableObject.CreateInstance<YankiSettings>();
        }

        [TearDown]
        public void Destroy()
        {
            Object.DestroyImmediate(_settings);
        }

        private YankiRules NewRules() => new YankiRules(_settings, Tick);

        [Test]
        public void GhostPath_NeedsTwoPoints()
        {
            Assert.Throws<System.ArgumentException>(() => new GhostPath(1, new[] { Vector3.zero }, 0.1f, 1));
        }

        [Test]
        public void GhostPath_InterpolatesAndVelocity()
        {
            var path = new GhostPath(1, new[] { Vector3.zero, new Vector3(1f, 0f, 0f), new Vector3(1f, 0f, 2f) }, 1f, 1);

            Assert.That(path.LoopSeconds, Is.EqualTo(2f));
            Assert.That(path.PositionAt(0.5f).x, Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(path.PositionAt(1.5f).z, Is.EqualTo(1f).Within(0.001f));
            Assert.That(path.VelocityAt(0.5f), Is.EqualTo(new Vector3(1f, 0f, 0f)));
            Assert.That(path.VelocityAt(1.5f), Is.EqualTo(new Vector3(0f, 0f, 2f)));
        }

        [Test]
        public void GhostPath_LoopsThenFinishes()
        {
            var path = new GhostPath(1, new[] { Vector3.zero, new Vector3(2f, 0f, 0f) }, 1f, 2);

            Assert.That(path.TotalSeconds, Is.EqualTo(2f));
            Assert.That(path.PositionAt(1.5f).x, Is.EqualTo(1f).Within(0.001f), "ikinci tur başa sardı");
            Assert.That(path.IsFinished(1.99f), Is.False);
            Assert.That(path.IsFinished(2f), Is.True);
        }

        [Test]
        public void Record_SamplesAtInterval_AndKeepsOnlyTheWindow()
        {
            var rules = NewRules();
            for (int tick = 0; tick < 60 * 30; tick++)
            {
                rules.Record(1, tick, new Vector3(tick, 0f, 0f));
            }

            Assert.That(rules.HasRecording(1), Is.True);
            var ghosts = rules.TakeGhosts(60 * 30, new[] { 1 });
            Assert.That(ghosts.Count, Is.EqualTo(1));
            // Pencere: yaklaşık 8 sn; 30 sn'lik yürüyüşün yalnızca SON 8 saniyesi kalır.
            Assert.That(ghosts[0].LoopSeconds, Is.InRange(7.5f, 9f));
            Assert.That(ghosts[0].Points.Last().x, Is.GreaterThan(60 * 29f));
            Assert.That(ghosts[0].Points.First().x, Is.GreaterThan(60 * 21f));
        }

        [Test]
        public void TakeGhosts_OnlyAtCycleEnd_AndOnlyForAlivePlayersWithRecordings()
        {
            var rules = NewRules();
            for (int tick = 0; tick < 60 * 9; tick++)
            {
                rules.Record(1, tick, new Vector3(tick * 0.01f, 0f, 0f));
                rules.Record(2, tick, Vector3.zero);
            }

            Assert.That(rules.TakeGhosts(60 * 8 - 1, new[] { 1, 2 }).Count, Is.EqualTo(0), "döngü dolmadı");
            var ghosts = rules.TakeGhosts(60 * 8, new[] { 1, 3 }); // 3'ün kaydı yok, 2 ayakta değil.
            Assert.That(ghosts.Select(g => g.OwnerId), Is.EqualTo(new[] { 1 }));
            Assert.That(rules.TakeGhosts(60 * 8 + 1, new[] { 1 }).Count, Is.EqualTo(0), "yeni döngü başladı");
            Assert.That(rules.TakeGhosts(60 * 16, new[] { 1 }).Count, Is.EqualTo(1), "8 sn sonra yine");
        }

        [Test]
        public void TryHit_RequiresContact_AndHasCooldownPerPair()
        {
            var rules = NewRules();
            Vector3 ghost = Vector3.zero;

            Assert.That(rules.TryHit(1, 2, ghost, new Vector3(3f, 0f, 0f), 100), Is.False, "uzak");
            Assert.That(rules.TryHit(1, 2, ghost, new Vector3(0.5f, 0f, 0f), 100), Is.True);
            Assert.That(rules.TryHit(1, 2, ghost, new Vector3(0.5f, 0f, 0f), 110), Is.False, "bekleme süresi");
            Assert.That(rules.TryHit(1, 3, ghost, new Vector3(0.5f, 0f, 0f), 110), Is.True, "başka oyuncu etkilenir");
            Assert.That(rules.TryHit(9, 2, ghost, new Vector3(0.5f, 0f, 0f), 110), Is.True, "başka hayalet etkiler");
            Assert.That(rules.TryHit(1, 2, ghost, new Vector3(0.5f, 0f, 0f), 100 + 49), Is.True, "0,8 sn sonra");
        }

        [Test]
        public void TryHit_FarAboveOrBelow_DoesNotHit()
        {
            var rules = NewRules();
            Assert.That(rules.TryHit(1, 2, Vector3.zero, new Vector3(0.3f, 3f, 0f), 100), Is.False);
        }

        [Test]
        public void HitVelocity_FollowsGhostDirection_WithLift()
        {
            var rules = NewRules();
            Vector3 v = rules.HitVelocity(new Vector3(0f, 0f, 3f), Vector3.zero, new Vector3(1f, 0f, 0f));

            Assert.That(v.z, Is.EqualTo(_settings.HitSpeed).Within(0.001f), "hayaletin gittiği yön (+z)");
            Assert.That(v.x, Is.EqualTo(0f).Within(0.001f));
            Assert.That(v.y, Is.EqualTo(_settings.HitLift).Within(0.001f));
        }

        [Test]
        public void HitVelocity_SlowGhost_PushesAwayFromGhost()
        {
            var rules = NewRules();
            Vector3 v = rules.HitVelocity(Vector3.zero, Vector3.zero, new Vector3(-1f, 0f, 0f));

            Assert.That(v.x, Is.EqualTo(-_settings.HitSpeed).Within(0.001f));
        }
    }
}
