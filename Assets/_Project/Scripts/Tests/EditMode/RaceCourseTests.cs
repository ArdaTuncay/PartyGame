using System.Collections.Generic;
using System.Linq;
using Kaos.Bots;
using Kaos.Minigames.NewWave;
using Kaos.Player;
using Kaos.Player.Grab;
using NUnit.Framework;
using UnityEngine;

namespace Kaos.Tests.EditMode
{
    /// <summary>Kaos Koşusu pisti (2026-12-04): veri tutarlılığı, hareketli engeller, bot rotası ve engel becerisi.</summary>
    public sealed class RaceCourseTests
    {
        private const float Step = 1f / 64f;

        [Test]
        public void FloorSegments_CoverTrack_ExceptGaps()
        {
            List<Vector2> segments = RaceCourse.FloorSegments().ToList();
            Assert.That(segments.Count, Is.EqualTo(RaceCourse.Gaps.Length + 1));
            Assert.That(segments[0].x, Is.EqualTo(RaceCourse.BackWallZ));
            Assert.That(segments[segments.Count - 1].y, Is.EqualTo(RaceCourse.FrontWallZ));
            for (int i = 0; i < RaceCourse.Gaps.Length; i++)
            {
                Assert.That(segments[i].y, Is.EqualTo(RaceCourse.Gaps[i].FromZ));
                Assert.That(segments[i + 1].x, Is.EqualTo(RaceCourse.Gaps[i].ToZ));
            }

            Assert.That(RaceCourse.FinishZ - RaceCourse.StartZ, Is.GreaterThan(120f), "pist uzatıldı (eskiden 66 m)");
        }

        [Test]
        public void Checkpoint_IsTheLastOneReached_AndOnSolidFloor()
        {
            Assert.That(RaceCourse.CheckpointFor(RaceCourse.StartZ), Is.EqualTo(RaceCourse.Checkpoints[0]));
            Assert.That(RaceCourse.CheckpointFor(64f), Is.EqualTo(59f));
            Assert.That(RaceCourse.CheckpointFor(500f), Is.EqualTo(RaceCourse.Checkpoints.Last()));
            foreach (float z in RaceCourse.Checkpoints)
            {
                Assert.That(RaceCourse.Gaps.Any(g => z > g.FromZ - 1f && z < g.ToZ + 1f), Is.False, "uçurum başında doğma: " + z);
                Assert.That(RaceCourse.Sweepers.Any(s => Mathf.Abs(z - s.Pivot.y) < s.Radius + 0.5f), Is.False, "süpürge altında doğma: " + z);
                Assert.That(RaceCourse.Pushers.Any(p => Mathf.Abs(z - p.Z) < p.HalfDepth + 1f), Is.False, "itici önünde doğma: " + z);
            }
        }

        [Test]
        public void Sweeper_PredictedHitTime_MatchesActualHit()
        {
            RaceSweeper sweeper = RaceCourse.Sweepers[1]; // Diğer yönde dönen (ikisi zıt yönlü).
            foreach (float radius in new[] { 2f, 4f, 6f })
            {
                foreach (float angle in new[] { 20f, 100f, 250f })
                {
                    Vector2 point = sweeper.Pivot + new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad)) * radius;
                    const float start = 0.3f;
                    float predicted = sweeper.SecondsUntilHit(point, Vector2.zero, start, 3f);
                    float actual = float.NaN;
                    for (float t = start; t < start + 3f; t += 0.002f)
                    {
                        if (sweeper.Hits(point, 0f, t, out _))
                        {
                            actual = t - start;
                            break;
                        }
                    }

                    Assert.That(actual, Is.EqualTo(predicted).Within(0.02f), "r=" + radius + " açı=" + angle);
                }
            }
        }

        [Test]
        public void Sweeper_PushesAlongItsRotation_AndMissesJumpers()
        {
            RaceSweeper sweeper = RaceCourse.Sweepers[0]; // t=0'da çubuk +x boyunca.
            Vector2 point = sweeper.Pivot + new Vector2(3f, 0.3f * Mathf.Sign(sweeper.DegreesPerSecond));
            Assert.That(sweeper.Hits(point, 0f, 0f, out Vector2 push), Is.True);
            Assert.That(push.y * Mathf.Sign(sweeper.DegreesPerSecond), Is.GreaterThan(0.9f), "dönüş yönünde savurur");
            Assert.That(sweeper.Hits(point, RaceSweeper.BarTop + 0.1f, 0f, out _), Is.False, "zıplayanın altından geçer");
            Assert.That(sweeper.Hits(sweeper.Pivot + new Vector2(0.3f, 0f), 0f, 0f, out _), Is.False, "direğin yanı (direk zaten engel)");
        }

        [Test]
        public void Pusher_PushesInItsDirection_AndABitBack()
        {
            RacePusher pusher = RaceCourse.Pushers[0];
            float time = -pusher.Phase * pusher.PeriodSeconds / (2f * Mathf.PI); // Merkezde, +x yönünde en hızlı.
            Assert.That(pusher.VelocityX(time), Is.GreaterThan(1f));
            Assert.That(pusher.Hits(new Vector2(pusher.CenterX(time) + 1f, pusher.Z), 0f, time, out Vector2 push), Is.True);
            Assert.That(push.x, Is.GreaterThan(0.5f));
            Assert.That(push.y, Is.LessThan(0f));
            Assert.That(pusher.Hits(new Vector2(pusher.CenterX(time), pusher.Z + 3f), 0f, time, out _), Is.False);
        }

        [Test]
        public void BotRoute_CrossesGapsOnBridges_AndAvoidsBlocks()
        {
            Vector2 from = new Vector2(0f, -8f);
            foreach (RaceWaypoint waypoint in RaceCourse.Waypoints)
            {
                for (float f = 0f; f <= 1f; f += 0.01f)
                {
                    Vector2 p = Vector2.Lerp(from, waypoint.Point, f);
                    foreach (RaceGap gap in RaceCourse.Gaps)
                    {
                        if (p.y > gap.FromZ - 0.2f && p.y < gap.ToZ + 0.2f)
                        {
                            Assert.That(Mathf.Abs(p.x - gap.BridgeX), Is.LessThan(gap.BridgeHalfWidth - 0.2f), "uçuruma yürüyor: " + p);
                        }
                    }

                    foreach (RaceBox box in RaceCourse.Blocks)
                    {
                        bool inside = Mathf.Abs(p.x - box.Center.x) < box.Size.x * 0.5f + 0.4f && Mathf.Abs(p.y - box.Center.z) < box.Size.z * 0.5f + 0.4f;
                        Assert.That(inside, Is.False, "bloğa yürüyor: " + p);
                    }

                    foreach (RaceSweeper sweeper in RaceCourse.Sweepers)
                    {
                        Assert.That((p - sweeper.Pivot).magnitude, Is.GreaterThan(RaceSweeper.PostRadius + 0.4f), "direğe yürüyor: " + p);
                    }
                }

                from = waypoint.Point;
            }
        }

        [Test]
        public void NextWaypoint_BridgeEntry_IsNotSkippedDiagonally()
        {
            int entry = System.Array.FindIndex(RaceCourse.Waypoints, w => w.Precise);
            int index = entry;
            Vector2 target = RaceCourse.NextWaypoint(ref index, new Vector2(1f, RaceCourse.Waypoints[entry].Point.y + 0.5f));
            Assert.That(index, Is.EqualTo(entry), "köprü ağzına varmadan sonraki noktaya geçmemeli");
            Assert.That(target, Is.EqualTo(RaceCourse.Waypoints[entry].Point));

            RaceCourse.NextWaypoint(ref index, RaceCourse.Waypoints[entry].Point + new Vector2(0.2f, 0f));
            Assert.That(index, Is.EqualTo(entry + 1));
        }

        [Test]
        public void HardBot_JumpsOverSweeper_FarMoreOftenThanNot()
        {
            int hitsWithBot = RunSweeper(BotLevel.Hard, useBot: true);
            int hitsWithout = RunSweeper(BotLevel.Hard, useBot: false);
            Assert.That(hitsWithout, Is.GreaterThan(20), "zıplamayan koşucu çoğunlukla çarpılmalı (engel gerçek)");
            Assert.That(hitsWithBot, Is.LessThan(hitsWithout / 2), "Zor bot süpürgenin çoğunu atlamalı");
        }

        [Test]
        public void HardBot_WaitsForPusherGap()
        {
            int hitsWithBot = RunPushers(useBot: true);
            int hitsWithout = RunPushers(useBot: false);
            Assert.That(hitsWithout, Is.GreaterThan(10));
            Assert.That(hitsWithBot, Is.LessThan(hitsWithout / 2), "Zor bot iticinin boşluğunu beklemeli");
        }

        private sealed class Forward : ICharacterInputSource
        {
            public InputFrame ReadFrame() => new InputFrame { Move = Vector2.up };
        }

        /// <summary>Süpürge 1'in halkasını x = 2,8'de düz koşarak geçen 40 deneme; çarpılan sayısı.</summary>
        private static int RunSweeper(BotLevel level, bool useBot)
        {
            BotDifficulty difficulty = BotDifficulty.Create(level);
            int hits = 0;
            try
            {
                for (int run = 0; run < 40; run++)
                {
                    Vector2 p = new Vector2(2.8f, 27f);
                    float t = run * 0.137f, height = 0f, vertical = 0f;
                    ICharacterInputSource brain = new Forward();
                    if (useBot)
                    {
                        brain = new RaceHazardBot(brain, run, Step, difficulty, () => p, () => t, () => CharacterAction.Normal);
                    }

                    while (p.y < 44f)
                    {
                        InputFrame frame = brain.ReadFrame();
                        if (frame.JumpHeld && height <= 0f)
                        {
                            vertical = 9.8f;
                        }

                        vertical -= 30f * Step;
                        height = Mathf.Max(0f, height + vertical * Step);
                        p += frame.Move * 7f * Step;
                        t += Step;
                        if (RaceCourse.Sweepers[0].Hits(p, height, t, out _))
                        {
                            hits++;
                            break;
                        }
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(difficulty);
            }

            return hits;
        }

        /// <summary>İtici şeridini x = 4,5'te geçen 30 deneme; çarpılan sayısı.</summary>
        private static int RunPushers(bool useBot)
        {
            BotDifficulty difficulty = BotDifficulty.Create(BotLevel.Hard);
            int hits = 0;
            try
            {
                for (int run = 0; run < 30; run++)
                {
                    Vector2 p = new Vector2(4.5f, 86f);
                    float t = run * 0.173f;
                    ICharacterInputSource brain = new Forward();
                    if (useBot)
                    {
                        brain = new RaceHazardBot(brain, run, Step, difficulty, () => p, () => t, () => CharacterAction.Normal);
                    }

                    for (int i = 0; i < 64 * 15 && p.y < 110f; i++)
                    {
                        InputFrame frame = brain.ReadFrame();
                        p += frame.Move * 7f * Step;
                        t += Step;
                        if (RaceCourse.Pushers.Any(pusher => pusher.Hits(p, 0f, t, out _)))
                        {
                            hits++;
                            break;
                        }
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(difficulty);
            }

            return hits;
        }
    }
}
