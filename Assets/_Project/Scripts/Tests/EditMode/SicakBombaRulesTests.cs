using System.Collections.Generic;
using System.Linq;
using Kaos.Minigames.SicakBomba;
using NUnit.Framework;
using UnityEngine;

namespace Kaos.Tests.EditMode
{
    /// <summary>
    /// Sıcak Bomba kurallarını denetler (F07). Varsayılanlar: gizli süre 10-20 sn, yeni bomba 2 sn sonra,
    /// geri verme koruması 0,5 sn, yerde 3 sn kalan bomba en yakına geçer. Tick 1/60 sn.
    /// </summary>
    public sealed class SicakBombaRulesTests
    {
        private const float Tick = 1f / 60f;
        private static readonly int[] Four = { 1, 2, 3, 4 };

        private SicakBombaSettings _settings;

        [SetUp]
        public void Create()
        {
            _settings = ScriptableObject.CreateInstance<SicakBombaSettings>();
        }

        [TearDown]
        public void Destroy()
        {
            Object.DestroyImmediate(_settings);
        }

        private SicakBombaRules NewRound(int seed = 1, params int[] players)
        {
            return new SicakBombaRules(_settings, players.Length > 0 ? players : Four, seed, Tick);
        }

        private static int Other(SicakBombaRules r) => r.Alive.First(p => p != r.Holder);

        [Test]
        public void Start_BombInRandomPlayersHands()
        {
            var holders = new HashSet<int>();
            for (int seed = 0; seed < 40; seed++)
            {
                var r = NewRound(seed);
                Assert.That(r.State, Is.EqualTo(BombState.Held));
                Assert.That(Four, Does.Contain(r.Holder));
                holders.Add(r.Holder);
            }

            Assert.That(holders.Count, Is.EqualTo(4), "her oyuncu bazen bombayla başlamalı");
        }

        [Test]
        public void Fuse_IsBetween10And20Seconds()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                float fuse = NewRound(seed).ExplodeTickForTests * Tick;
                Assert.That(fuse, Is.InRange(10f - Tick, 20f + Tick), $"tohum {seed}");
            }
        }

        [Test]
        public void SameSeed_SameHolderAndFuse()
        {
            var a = NewRound(7);
            var b = NewRound(7);
            Assert.That(a.Holder, Is.EqualTo(b.Holder));
            Assert.That(a.ExplodeTickForTests, Is.EqualTo(b.ExplodeTickForTests));
        }

        [Test]
        public void Touch_PassesBomb_AfterCooldown()
        {
            var r = NewRound();
            int first = r.Holder, other = Other(r);

            Assert.That(r.Touch(first, other, 10), Is.False, "başlangıçta 0,5 sn veremez");
            Assert.That(r.Touch(first, other, 30), Is.True);
            Assert.That(r.Holder, Is.EqualTo(other));
        }

        [Test]
        public void NewHolder_CannotPassBackImmediately()
        {
            var r = NewRound();
            int first = r.Holder, other = Other(r);
            r.Touch(first, other, 30);

            Assert.That(r.Touch(other, first, 40), Is.False, "ping-pong engeli");
            Assert.That(r.Holder, Is.EqualTo(other));
            Assert.That(r.Touch(other, first, 61), Is.True, "0,5 sn sonra verebilir");
        }

        [Test]
        public void Touch_BetweenTwoNonHolders_DoesNothing()
        {
            var r = NewRound();
            var free = r.Alive.Where(p => p != r.Holder).ToList();
            int holder = r.Holder;

            Assert.That(r.Touch(free[0], free[1], 100), Is.False);
            Assert.That(r.Holder, Is.EqualTo(holder));
        }

        [Test]
        public void Throw_ThenHitsAnother_TheyHoldIt()
        {
            var r = NewRound();
            int thrower = r.Holder, target = Other(r);
            Assert.That(r.Throw(thrower, 40), Is.True);
            Assert.That(r.State, Is.EqualTo(BombState.Loose));

            Assert.That(r.LooseBombTouched(thrower, 45), Is.False, "fırlatan hemen geri kapamaz");
            Assert.That(r.LooseBombTouched(target, 50), Is.True);
            Assert.That(r.Holder, Is.EqualTo(target));
            Assert.That(r.State, Is.EqualTo(BombState.Held));
        }

        [Test]
        public void LooseTooLong_GoesToNearestPlayer()
        {
            var r = NewRound();
            int thrower = r.Holder, nearest = Other(r);
            r.Throw(thrower, 40);

            r.Advance(40 + 179, () => nearest);
            Assert.That(r.State, Is.EqualTo(BombState.Loose), "3 sn dolmadı");
            r.Advance(40 + 180, () => nearest);
            Assert.That(r.Holder, Is.EqualTo(nearest));
        }

        [Test]
        public void Explodes_HolderEliminated_NewBombAfterDelay()
        {
            var r = NewRound();
            int victim = r.Holder;
            int explodeTick = r.ExplodeTickForTests;
            int eliminated = -1;
            r.Exploded += (p, _) => eliminated = p;

            r.Advance(explodeTick - 1);
            Assert.That(r.IsAlive(victim), Is.True);
            r.Advance(explodeTick);

            Assert.That(eliminated, Is.EqualTo(victim));
            Assert.That(r.IsAlive(victim), Is.False);
            Assert.That(r.State, Is.EqualTo(BombState.Waiting));

            r.Advance(explodeTick + 119);
            Assert.That(r.State, Is.EqualTo(BombState.Waiting), "2 sn ara");
            r.Advance(explodeTick + 120);
            Assert.That(r.State, Is.EqualTo(BombState.Held));
            Assert.That(r.IsAlive(r.Holder), Is.True, "yeni bomba hayatta olan birine");
        }

        [Test]
        public void ExplodesWhileLoose_LastThrowerEliminated()
        {
            var r = NewRound();
            int thrower = r.Holder;
            int explodeTick = r.ExplodeTickForTests;
            // Patlamaya 1 sn kala fırlatır, kimse almaz.
            r.Throw(thrower, explodeTick - 60);
            r.Advance(explodeTick, () => -1);

            Assert.That(r.IsAlive(thrower), Is.False);
        }

        [Test]
        public void FourPlayers_ThreeExplosions_LastStandingFirst_RankingByElimination()
        {
            var r = NewRound(3);
            var order = new List<int>();
            r.Exploded += (p, _) => order.Add(p);
            for (int tick = 1; tick < 60 * 120 && !r.IsFinished; tick++)
            {
                r.Advance(tick);
            }

            Assert.That(r.IsFinished, Is.True);
            Assert.That(r.ExplosionCount, Is.EqualTo(3));
            var ranking = r.BuildRanking().ToDictionary(p => p.PlayerId);
            int winner = r.Alive.Single();
            Assert.That(ranking[winner].Place, Is.EqualTo(1));
            Assert.That(ranking[order[0]].Place, Is.EqualTo(4), "ilk elenen sonuncu");
            Assert.That(ranking[order[1]].Place, Is.EqualTo(3));
            Assert.That(ranking[order[2]].Place, Is.EqualTo(2));
        }

        [Test]
        public void DangerLevel_RisesTowardExplosion()
        {
            var r = NewRound();
            int end = r.ExplodeTickForTests;
            Assert.That(r.DangerLevel(0), Is.EqualTo(0));
            Assert.That(r.DangerLevel((int)(end * 0.6f)), Is.EqualTo(1));
            Assert.That(r.DangerLevel((int)(end * 0.8f)), Is.EqualTo(2));
            Assert.That(r.DangerLevel(end - 1), Is.EqualTo(3));
        }

        [Test]
        public void HolderDisconnects_BombRespawns()
        {
            var r = NewRound();
            int holder = r.Holder;
            r.EliminateDisconnected(holder, 100);

            Assert.That(r.State, Is.EqualTo(BombState.Waiting));
            r.Advance(100 + 120);
            Assert.That(r.State, Is.EqualTo(BombState.Held));
            Assert.That(r.Holder, Is.Not.EqualTo(holder));
        }

        [Test]
        public void AfterFinish_NothingChanges()
        {
            var r = NewRound(1, 1, 2);
            int loser = r.Holder;
            r.Advance(r.ExplodeTickForTests);
            Assert.That(r.IsFinished, Is.True);
            Assert.That(r.IsAlive(loser), Is.False);
            Assert.That(r.State, Is.EqualTo(BombState.Waiting));

            r.Advance(r.ExplodeTickForTests + 1000);
            Assert.That(r.State, Is.EqualTo(BombState.Waiting), "bitince yeni bomba gelmez");
        }
    }
}
