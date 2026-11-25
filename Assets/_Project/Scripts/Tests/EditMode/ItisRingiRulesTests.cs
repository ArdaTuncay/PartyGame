using System;
using System.Linq;
using Kaos.Minigames.ItisRingi;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kaos.Tests.EditMode
{
    /// <summary>İtiş Ringi tur kurallarını denetler (F05 Adım 2; elenme yüksekliği -5, süre 90 sn).</summary>
    public sealed class ItisRingiRulesTests
    {
        private ItisRingiSettings _settings;

        [SetUp]
        public void Create()
        {
            _settings = ScriptableObject.CreateInstance<ItisRingiSettings>();
        }

        [TearDown]
        public void Destroy()
        {
            Object.DestroyImmediate(_settings);
        }

        private ItisRingiRules NewRound(params int[] players) => new ItisRingiRules(_settings, players, 90f);

        [Test]
        public void TwoPlayers_OneFalls_SurvivorFirst_Points32()
        {
            var round = NewRound(1, 2);
            round.Advance(10f);
            Assert.That(round.ReportHeight(2, -6f, 600), Is.True);

            Assert.That(round.IsFinished, Is.True);
            var r = round.BuildRanking().ToDictionary(p => p.PlayerId);
            Assert.That(r[1].Points, Is.EqualTo(3));
            Assert.That(r[2].Points, Is.EqualTo(2));
        }

        [Test]
        public void AboveEliminationHeight_NotEliminated()
        {
            var round = NewRound(1, 2);
            Assert.That(round.ReportHeight(2, -4.9f, 10), Is.False, "henüz düşüyor, elenme çizgisinin üstünde");
            Assert.That(round.ReportHeight(2, 0.5f, 11), Is.False);
            Assert.That(round.IsAlive(2), Is.True);
        }

        [Test]
        public void FourPlayers_FallOrderIsRanking()
        {
            var round = NewRound(1, 2, 3, 4);
            round.ReportHeight(4, -10f, 100);
            round.ReportHeight(2, -10f, 200);
            round.ReportHeight(3, -10f, 300);

            var r = round.BuildRanking().ToDictionary(p => p.PlayerId);
            Assert.That(new[] { r[1].Place, r[3].Place, r[2].Place, r[4].Place }, Is.EqualTo(new[] { 1, 2, 3, 4 }));
        }

        [Test]
        public void TimeUp_SuddenDeath_CenterFalls_LastToFallWins()
        {
            var round = NewRound(1, 2, 3);
            round.ReportHeight(3, -10f, 50);
            round.Advance(88f);
            Assert.That(round.IsCenterTrembling(round.Elapsed), Is.False);
            round.Advance(1f);
            Assert.That(round.IsCenterTrembling(round.Elapsed), Is.True, "düşmeden 1,5 sn önce titrer");
            Assert.That(round.SafeRadius(round.Elapsed), Is.EqualTo(0f));

            round.Advance(1.1f);
            Assert.That(round.IsTimeUp, Is.True);
            Assert.That(round.IsFinished, Is.False, "ani ölüm: süre dolması turu bitirmez");
            Assert.That(round.IsCenterFallen(round.Elapsed), Is.True);
            Assert.That(round.StandingRadius(round.Elapsed), Is.EqualTo(0f));

            round.ReportHeight(2, -10f, 5500);
            round.ReportHeight(1, -10f, 5520);
            Assert.That(round.IsFinished, Is.True);

            var r = round.BuildRanking().ToDictionary(p => p.PlayerId);
            Assert.That(r[1].Place, Is.EqualTo(1), "en son düşen kazanır");
            Assert.That(r[2].Place, Is.EqualTo(2));
            Assert.That(r[3].Place, Is.EqualTo(3));
        }

        [Test]
        public void SuddenDeath_FallingTogether_ShareFirst()
        {
            var round = NewRound(1, 2);
            round.Advance(91f);
            round.ReportHeight(1, -10f, 5600);
            round.ReportHeight(2, -10f, 5600);

            Assert.That(round.BuildRanking().All(p => p.Place == 1), Is.True);
        }

        [Test]
        public void SuddenDeath_HasFailsafe()
        {
            var round = NewRound(1, 2);
            round.Advance(90f + 30f);
            Assert.That(round.IsFinished, Is.True, "tur sonsuza uzamaz");
        }

        [Test]
        public void AfterFinish_NoMoreEliminations_TimeStops()
        {
            var round = NewRound(1, 2);
            round.ReportHeight(2, -10f, 10);
            round.Advance(5f);

            Assert.That(round.ReportHeight(1, -10f, 20), Is.False, "kazanan sonradan düşse de kazanır");
            Assert.That(round.Elapsed, Is.EqualTo(0f), "bitince süre durur");
        }

        [Test]
        public void RingsFollowElapsedTime()
        {
            var round = NewRound(1, 2);
            round.Advance(36f);
            Assert.That(round.Schedule.FallenCount(round.Elapsed), Is.EqualTo(2));
        }

        [Test]
        public void RankingBeforeFinish_Throws()
        {
            Assert.Throws<InvalidOperationException>(() => NewRound(1, 2).BuildRanking());
        }

        [Test]
        public void NoTimeLimit_EndsOnlyWithLastStanding()
        {
            var round = new ItisRingiRules(_settings, new[] { 1, 2 }, 0f);
            round.Advance(10000f);
            Assert.That(round.IsFinished, Is.False);
        }
    }
}
