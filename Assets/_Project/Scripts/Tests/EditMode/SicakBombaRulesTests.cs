using System.Collections.Generic;
using System.Linq;
using Kaos.Minigames.SicakBomba;
using NUnit.Framework;
using UnityEngine;

namespace Kaos.Tests.EditMode
{
    /// <summary>
    /// Sıcak Bomba kurallarını denetler (F07). Varsayılanlar: gizli süre 10-20 sn, yeni bomba 2 sn sonra,
    /// geri verme koruması 0,5 sn. Bomba yalnızca fırlatılarak geçer (değmek vermez); yerdeki bombayı son atan alır. Tick 1/60 sn.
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
        public void Throw_NeedsCooldownToPass_ThenBombIsLoose()
        {
            var r = NewRound();
            int holder = r.Holder;

            Assert.That(r.Throw(holder, 10), Is.False, "başlangıçta 0,5 sn fırlatamaz");
            Assert.That(r.Throw(holder, 30), Is.True);
            Assert.That(r.State, Is.EqualTo(BombState.Loose));
        }

        [Test]
        public void Throw_ByNonHolder_DoesNothing()
        {
            var r = NewRound();
            int other = Other(r);
            Assert.That(r.Throw(other, 100), Is.False);
            Assert.That(r.State, Is.EqualTo(BombState.Held));
        }

        [Test]
        public void Throw_ThenHitsAnotherInTheAir_TheyHoldIt()
        {
            var r = NewRound();
            int thrower = r.Holder, target = Other(r);
            Assert.That(r.Throw(thrower, 40), Is.True);

            Assert.That(r.LooseBombTouched(thrower, 45), Is.False, "fırlatan hemen geri kapamaz");
            Assert.That(r.LooseBombTouched(target, 50), Is.True);
            Assert.That(r.Holder, Is.EqualTo(target));
            Assert.That(r.State, Is.EqualTo(BombState.Held));
        }

        [Test]
        public void NewHolder_CannotThrowImmediately()
        {
            var r = NewRound();
            int thrower = r.Holder, target = Other(r);
            r.Throw(thrower, 40);
            r.LooseBombTouched(target, 50);

            Assert.That(r.Throw(target, 55), Is.False, "ping-pong engeli");
            Assert.That(r.Throw(target, 81), Is.True, "0,5 sn sonra fırlatabilir");
        }

        [Test]
        public void LandedBomb_OnlyLastThrowerCanPickItUp()
        {
            var r = NewRound();
            int thrower = r.Holder;
            var others = r.Alive.Where(p => p != thrower).ToList();
            r.Throw(thrower, 40);

            foreach (int other in others)
            {
                Assert.That(r.LooseBombTouched(other, 100, landed: true), Is.False, "yerdeki bombayı başkası almaz");
            }

            Assert.That(r.State, Is.EqualTo(BombState.Loose));
            Assert.That(r.LooseBombTouched(thrower, 50, landed: true), Is.False, "bekleme süresi bitmeden almaz");
            Assert.That(r.LooseBombTouched(thrower, 100, landed: true), Is.True);
            Assert.That(r.Holder, Is.EqualTo(thrower));
            Assert.That(r.State, Is.EqualTo(BombState.Held));
        }

        [Test]
        public void LooseBomb_StaysOnTheGround_NeverTeleports()
        {
            var r = NewRound();
            int thrower = r.Holder;
            r.Throw(thrower, 40);

            // Gizli süre dolmadan uzun süre geçer: bomba kimseye geçmez, hâlâ son atanın sorumluluğunda.
            r.Advance(System.Math.Min(40 + 500, r.ExplodeTickForTests - 1));

            Assert.That(r.State, Is.EqualTo(BombState.Loose));
            Assert.That(r.Holder, Is.EqualTo(thrower));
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
            r.Advance(explodeTick);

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
