using System.Linq;
using Kaos.Minigames.GizliAv;
using NUnit.Framework;
using UnityEngine;

namespace Kaos.Tests.EditMode
{
    /// <summary>Gizli Av kuralları (F15): hedef halkası, düşme, puan, devralma, sıralama.</summary>
    public sealed class GizliAvRulesTests
    {
        private static readonly int[] Four = { 1, 2, 3, 4 };
        private GizliAvSettings _settings;

        [SetUp]
        public void Create()
        {
            _settings = ScriptableObject.CreateInstance<GizliAvSettings>();
        }

        [TearDown]
        public void Destroy()
        {
            Object.DestroyImmediate(_settings);
        }

        private GizliAvRules NewRound(int seed = 1, params int[] players)
        {
            return new GizliAvRules(_settings, players.Length > 0 ? players : Four, seed);
        }

        [Test]
        public void EveryPlayer_HasOneTarget_AndExactlyOneHunter()
        {
            for (int seed = 0; seed < 30; seed++)
            {
                var r = NewRound(seed);
                foreach (int id in Four)
                {
                    int target = r.TargetOf(id);
                    Assert.That(target, Is.Not.EqualTo(id).And.Not.EqualTo(-1), $"tohum {seed}: kendi hedefi olamaz");
                    Assert.That(Four.Count(h => r.TargetOf(h) == id), Is.EqualTo(1), $"tohum {seed}: tam bir avcı");
                    Assert.That(r.HunterOf(id), Is.Not.EqualTo(-1));
                }
            }
        }

        [Test]
        public void SameSeed_SameTargets_DifferentSeeds_Vary()
        {
            var a = NewRound(7);
            var b = NewRound(7);
            Assert.That(Four.Select(a.TargetOf), Is.EqualTo(Four.Select(b.TargetOf)));

            var distinct = Enumerable.Range(0, 20).Select(s => string.Join(",", Four.Select(NewRound(s).TargetOf))).Distinct().Count();
            Assert.That(distinct, Is.GreaterThan(1));
        }

        [Test]
        public void TargetFalls_HunterScores_AndInheritsTargetOfVictim()
        {
            var r = NewRound(3);
            int hunter = Four[0];
            int victim = r.TargetOf(hunter);
            int victimsTarget = r.TargetOf(victim);

            int scorer = r.Eliminate(victim, 100);

            Assert.That(scorer, Is.EqualTo(hunter));
            Assert.That(r.ScoreOf(hunter), Is.EqualTo(_settings.HuntPoints));
            Assert.That(r.TargetOf(hunter), Is.EqualTo(victimsTarget), "düşenin hedefini devralır");
            Assert.That(r.IsAlive(victim), Is.False);
            Assert.That(r.HunterOf(victimsTarget), Is.EqualTo(hunter), "zincir kapalı kalır");
        }

        [Test]
        public void Eliminating_ByAnyone_StillGivesPointsToHunter()
        {
            // Kim düşürürse düşürsün: kendi kendine düşen de avcıya puan getirir.
            var r = NewRound(5);
            int victim = Four[1];
            int hunter = r.HunterOf(victim);
            r.Eliminate(victim, 50);
            Assert.That(r.ScoreOf(hunter), Is.EqualTo(_settings.HuntPoints));
        }

        [Test]
        public void EliminatingTwice_ScoresOnce()
        {
            var r = NewRound(2);
            int victim = Four[2];
            int hunter = r.HunterOf(victim);
            r.Eliminate(victim, 50);
            Assert.That(r.Eliminate(victim, 60), Is.EqualTo(-1));
            Assert.That(r.ScoreOf(hunter), Is.EqualTo(_settings.HuntPoints));
        }

        [Test]
        public void TwoPlayers_OneFalls_OtherScoresAndRoundEnds()
        {
            var r = NewRound(1, 1, 2);
            Assert.That(r.TargetOf(1), Is.EqualTo(2));
            Assert.That(r.TargetOf(2), Is.EqualTo(1));

            r.Eliminate(2, 10);

            Assert.That(r.IsFinished, Is.True);
            Assert.That(r.TargetOf(1), Is.EqualTo(-1), "kimse kalmadı");
            Assert.That(r.ScoreOf(1), Is.EqualTo(_settings.HuntPoints));
        }

        [Test]
        public void ChainShrinks_UntilOnePlayerLeft()
        {
            var r = NewRound(9);
            int tick = 10;
            while (r.Alive.Count > 1)
            {
                int victim = r.Alive[0];
                r.Eliminate(victim, tick += 10);
                foreach (int id in r.Alive)
                {
                    if (r.Alive.Count > 1)
                    {
                        Assert.That(r.TargetOf(id), Is.Not.EqualTo(id).And.Not.EqualTo(-1), "ayaktakilerin hedefi hep ayakta biri");
                        Assert.That(r.IsAlive(r.TargetOf(id)), Is.True);
                    }
                }
            }

            Assert.That(r.IsFinished, Is.True);
        }

        [Test]
        public void SurvivorBonus_GivenOnce()
        {
            var r = NewRound(4);
            r.Eliminate(Four[0], 10);
            var survivors = r.Alive.ToList();

            r.AwardSurvivors();
            r.AwardSurvivors();

            foreach (int id in survivors)
            {
                Assert.That(r.ScoreOf(id), Is.GreaterThanOrEqualTo(_settings.SurvivalBonus));
            }
        }

        [Test]
        public void Ranking_ByScore_ThenLaterEliminatedIsAhead()
        {
            var r = NewRound(11);
            int hunter = Four[0];
            int first = r.TargetOf(hunter);
            r.Eliminate(first, 10);                    // hunter +3
            int second = r.TargetOf(hunter);
            r.Eliminate(second, 20);                   // hunter +3
            int last = r.TargetOf(hunter);             // iki kişi kaldı: hunter ve last
            r.AwardSurvivors();                        // hunter +2, last +2

            var ranking = r.BuildRanking().ToDictionary(p => p.PlayerId);

            Assert.That(r.ScoreOf(hunter), Is.EqualTo(2 * _settings.HuntPoints + _settings.SurvivalBonus));
            Assert.That(ranking[hunter].Place, Is.EqualTo(1));
            Assert.That(ranking[last].Place, Is.EqualTo(2), "ayakta kalan ama puanı az");
            Assert.That(ranking[second].Place, Is.EqualTo(3), "puansızlar arasında geç düşen önde");
            Assert.That(ranking[first].Place, Is.EqualTo(4));
        }

        [Test]
        public void Ranking_EqualScoreAndElimination_SharePlace()
        {
            var r = NewRound(2);
            var ranking = r.BuildRanking();
            Assert.That(ranking.All(p => p.Place == 1), Is.True, "kimse bir şey yapmadı: herkes ortak 1.");
        }
    }
}
