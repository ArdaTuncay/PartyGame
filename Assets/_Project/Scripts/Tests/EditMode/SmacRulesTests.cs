using System.Linq;
using Kaos.Minigames.Smac;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kaos.Tests.EditMode
{
    /// <summary>Smaç! kurallarını denetler (F15): pota, puan, pota yer değiştirme, kredi süresi, sıralama.</summary>
    public sealed class SmacRulesTests
    {
        private SmacSettings _settings;

        [SetUp]
        public void Create()
        {
            _settings = ScriptableObject.CreateInstance<SmacSettings>(); // Varsayılan: pota (0,0), yarıçap 1,8, 3 puan.
        }

        [TearDown]
        public void Destroy()
        {
            Object.DestroyImmediate(_settings);
        }

        private SmacRules Rules(params int[] players) => new SmacRules(_settings, players.Length == 0 ? new[] { 1, 2, 3 } : players, seed: 5);

        [Test]
        public void ThrownVictimInHoop_ScoresForHolder_AndHoopMoves()
        {
            SmacRules rules = Rules();
            rules.OnGrab(holder: 1, victim: 2, time: 10f);

            int scorer = rules.OnThrownMoved(2, new Vector3(0.5f, 1.5f, 0.5f), 11f);

            Assert.That(scorer, Is.EqualTo(1));
            Assert.That(rules.ScoreOf(1), Is.EqualTo(3));
            Assert.That(rules.HoopIndex, Is.Not.EqualTo(0));
        }

        [Test]
        public void OutsideHoop_NoScore()
        {
            SmacRules rules = Rules();
            rules.OnGrab(1, 2, 0f);
            Assert.That(rules.OnThrownMoved(2, new Vector3(4f, 1.5f, 0f), 1f), Is.EqualTo(-1));
            Assert.That(rules.ScoreOf(1), Is.EqualTo(0));
            Assert.That(rules.HoopIndex, Is.EqualTo(0));
        }

        [Test]
        public void OnTheGround_NoScore()
        {
            SmacRules rules = Rules();
            rules.OnGrab(1, 2, 0f);
            Assert.That(rules.OnThrownMoved(2, new Vector3(0f, 0.1f, 0f), 1f), Is.EqualTo(-1));
        }

        [Test]
        public void NeverGrabbed_NoScore()
        {
            SmacRules rules = Rules();
            Assert.That(rules.OnThrownMoved(2, new Vector3(0f, 2f, 0f), 1f), Is.EqualTo(-1));
        }

        [Test]
        public void CreditExpires()
        {
            SmacRules rules = Rules();
            rules.OnGrab(1, 2, 0f);
            Assert.That(rules.OnThrownMoved(2, new Vector3(0f, 2f, 0f), _settings.CreditSeconds + 1f), Is.EqualTo(-1));
        }

        [Test]
        public void SameFlight_CountsOnlyOnce()
        {
            SmacRules rules = Rules();
            rules.OnGrab(1, 2, 0f);
            Assert.That(rules.OnThrownMoved(2, new Vector3(0f, 2f, 0f), 1f), Is.EqualTo(1));

            // Pota başka noktaya geçti; yeni bir tutma olmadan aynı kişi tekrar puan getirmez.
            Vector2 spot = rules.HoopPosition;
            Assert.That(rules.OnThrownMoved(2, new Vector3(spot.x, 2f, spot.y), 1.2f), Is.EqualTo(-1));
            Assert.That(rules.ScoreOf(1), Is.EqualTo(3));
        }

        [Test]
        public void LastHolderGetsTheCredit()
        {
            SmacRules rules = Rules();
            rules.OnGrab(1, 3, 0f);
            rules.OnGrab(2, 3, 1f); // Kurtuldu, bu sefer 2 tuttu.
            Assert.That(rules.OnThrownMoved(3, new Vector3(0f, 2f, 0f), 2f), Is.EqualTo(2));
            Assert.That(rules.ScoreOf(1), Is.EqualTo(0));
        }

        [Test]
        public void HoopAlwaysMovesToADifferentSpot()
        {
            SmacRules rules = Rules();
            for (int i = 0; i < 40; i++)
            {
                int before = rules.HoopIndex;
                Vector2 spot = rules.HoopPosition;
                rules.OnGrab(1, 2, i * 10f);
                Assert.That(rules.OnThrownMoved(2, new Vector3(spot.x, 2f, spot.y), i * 10f + 1f), Is.EqualTo(1));
                Assert.That(rules.HoopIndex, Is.Not.EqualTo(before));
            }
        }

        [Test]
        public void Ranking_ByScore_TiesShare()
        {
            SmacRules rules = Rules(1, 2, 3);
            rules.OnGrab(1, 2, 0f);
            rules.OnThrownMoved(2, new Vector3(0f, 2f, 0f), 1f);

            var ranking = rules.BuildRanking().ToDictionary(p => p.PlayerId, p => p.Place);
            Assert.That(ranking[1], Is.EqualTo(1));
            Assert.That(ranking[2], Is.EqualTo(2));
            Assert.That(ranking[3], Is.EqualTo(2));
        }

        [Test]
        public void NeedsTwoDistinctPlayers()
        {
            Assert.Throws<System.ArgumentException>(() => new SmacRules(_settings, new[] { 1 }, 1));
            Assert.Throws<System.ArgumentException>(() => new SmacRules(_settings, new[] { 1, 1 }, 1));
        }
    }
}
