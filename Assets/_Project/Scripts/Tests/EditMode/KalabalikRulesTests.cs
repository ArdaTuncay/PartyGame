using System.Linq;
using Kaos.Minigames.Kalabalik;
using NUnit.Framework;
using UnityEngine;

namespace Kaos.Tests.EditMode
{
    /// <summary>Kalabalık kuralları (F15): puan, ceza, sıralama.</summary>
    public sealed class KalabalikRulesTests
    {
        private KalabalikSettings _settings;

        [SetUp]
        public void Create()
        {
            _settings = ScriptableObject.CreateInstance<KalabalikSettings>();
        }

        [TearDown]
        public void Destroy()
        {
            Object.DestroyImmediate(_settings);
        }

        private KalabalikRules NewRound() => new KalabalikRules(_settings, new[] { 1, 2, 3, 4 });

        [Test]
        public void GrabbingARealPlayer_Scores()
        {
            var r = NewRound();
            Assert.That(r.OnGrab(1, 2, victimIsRealPlayer: true), Is.EqualTo(_settings.RealGrabPoints));
            Assert.That(r.ScoreOf(1), Is.EqualTo(_settings.RealGrabPoints));
            Assert.That(r.ScoreOf(2), Is.EqualTo(0), "tutulan puan kaybetmez");
        }

        [Test]
        public void GrabbingTheCrowd_CostsPoints_ButNeverBelowZero()
        {
            var r = NewRound();
            Assert.That(r.OnGrab(1, 2001, victimIsRealPlayer: false), Is.EqualTo(0), "puanı zaten 0");
            Assert.That(r.ScoreOf(1), Is.EqualTo(0));

            r.OnGrab(1, 2, true);
            r.OnGrab(1, 3, true);
            int before = r.ScoreOf(1);
            Assert.That(r.OnGrab(1, 2001, false), Is.EqualTo(-_settings.CrowdGrabPenalty));
            Assert.That(r.ScoreOf(1), Is.EqualTo(before - _settings.CrowdGrabPenalty));
        }

        [Test]
        public void NonPlayerHolder_OrSelfGrab_DoesNothing()
        {
            var r = NewRound();
            Assert.That(r.OnGrab(2001, 1, true), Is.EqualTo(0), "NPC puan almaz");
            Assert.That(r.OnGrab(1, 1, true), Is.EqualTo(0));
            Assert.That(r.Players.All(p => r.ScoreOf(p) == 0), Is.True);
        }

        [Test]
        public void Ranking_ByScore_EqualScoresSharePlace()
        {
            var r = NewRound();
            r.OnGrab(3, 1, true);
            r.OnGrab(3, 2, true); // 3 → 4 puan
            r.OnGrab(1, 2, true); // 1 → 2 puan
            r.OnGrab(2, 4, true); // 2 → 2 puan

            var ranking = r.BuildRanking().ToDictionary(p => p.PlayerId);

            Assert.That(ranking[3].Place, Is.EqualTo(1));
            Assert.That(ranking[1].Place, Is.EqualTo(2));
            Assert.That(ranking[2].Place, Is.EqualTo(2), "eşit puan sırayı paylaşır");
            Assert.That(ranking[4].Place, Is.EqualTo(4), "paylaşılan sıradan sonra atlanır");
        }

        [Test]
        public void NeedsTwoDistinctPlayers()
        {
            Assert.Throws<System.ArgumentException>(() => new KalabalikRules(_settings, new[] { 1 }));
            Assert.Throws<System.ArgumentException>(() => new KalabalikRules(_settings, new[] { 1, 1 }));
        }
    }
}
