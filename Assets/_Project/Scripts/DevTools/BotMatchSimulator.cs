using System;
using System.Collections.Generic;
using System.Linq;
using Kaos.Bots;
using Kaos.Match;
using Kaos.Minigames.CokenZemin;
using Kaos.Minigames.ItisRingi;
using Kaos.Minigames.SicakBomba;
using Kaos.Player;
using Kaos.Player.Grab;
using UnityEngine;

namespace Kaos.DevTools
{
    /// <summary>
    /// Otomatik bot maçları (F08 Adım 8), GEÇİCİ geliştirici aracı: üç mini oyunu gerçek kurallar, gerçek botlar ve
    /// gerçek tut-fırlat kurallarıyla (GrabRules, GrabTargeting, ThrowMath) ama basit kinematik gövdelerle, ekransız ve
    /// çok hızlı oynatır. Amaç: takılma/sonsuz döngü var mı, tur süreleri makul mü, zor bot kolaydan iyi mi.
    /// Gerçek karakter fiziği (Fusion) gelince sonuçlar yeniden doğrulanır. Oyun kodu değildir.
    /// </summary>
    public static class BotMatchSimulator
    {
        public const float Tick = 0.02f;
        // DefaultMovement.asset ile aynı: hız 7 m/sn, yerçekimi 30, zıplama 1,6 m → kalkış hızı √(2·30·1,6) ≈ 9,8 m/sn.
        private const float MoveSpeed = 7f;
        private const float HoldingSpeedFactor = 0.7f;
        private const float Gravity = 30f;
        private const float JumpSpeed = 9.8f;
        private const float HoldDistance = 0.8f;

        /// <summary>Bir turun sonucu ve sayaçları.</summary>
        public sealed class Result
        {
            public IReadOnlyList<PlayerPlacement> Ranking;
            public bool Finished;
            public float Seconds;
            public int Grabs;
            public int Throws;
            public int Escapes;

            public int PointsOf(int playerId) => Ranking?.FirstOrDefault(p => p.PlayerId == playerId).Points ?? 0;
        }

        internal sealed class Body
        {
            public int Id;
            public Vector2 Position;
            public float Height;
            public float VerticalSpeed;
            public Vector2 FlightVelocity;
            public Vector2 Facing = Vector2.up;
            public CharacterActionState State;
            public int Partner = -1;          // Tuttuğu ya da onu tutan (sıra numarası).
            public float GrabHeldSeconds;
            public float JumpBuffer;          // Zıplama tamponu (CharacterMotor gibi 0,1 sn).
            public InputFrame Last;
            public ICharacterInputSource Brain;
            public bool Out;                  // Elendi.
        }

        // ---------------- İtiş Ringi ----------------

        public static Result RunRing(ItisRingiSettings settings, GrabThrowSettings grab, IReadOnlyList<BotDifficulty> bots,
            int seed, float timeLimit = 90f)
        {
            var rules = new ItisRingiRules(settings, Enumerable.Range(1, bots.Count), timeLimit);
            var bodies = Spawn(bots.Count, 5f, 0f);
            for (int i = 0; i < bodies.Count; i++)
            {
                Body self = bodies[i];
                self.Brain = new RingBot(seed * 31 + i, Tick, grab, bots[i],
                    () => new BotSnapshot(self.Position, self.State.Action, Rivals(bodies, self),
                        rules.SafeRadius(rules.Elapsed)));
            }

            var result = new Result();
            int tick = 0;
            while (!rules.IsFinished && tick < 20000)
            {
                tick++;
                rules.Advance(Tick);
                float standing = rules.StandingRadius(rules.Elapsed);
                StepBodies(bodies, grab, result, (p, y) => p.magnitude <= standing ? 0f : float.NegativeInfinity);
                foreach (Body b in bodies.Where(b => !b.Out))
                {
                    if (rules.ReportHeight(b.Id, b.Height, tick))
                    {
                        Eliminate(bodies, b);
                    }
                }
            }

            return Finish(result, rules.IsFinished, tick, rules.IsFinished ? rules.BuildRanking() : null);
        }

        // ---------------- Çöken Zemin ----------------

        public static Result RunFloor(CokenZeminSettings settings, GrabThrowSettings grab, IReadOnlyList<BotDifficulty> bots,
            int seed, float timeLimit = 120f)
        {
            var rules = new CokenZeminRules(settings, Enumerable.Range(1, bots.Count), timeLimit, Tick);
            float top = settings.FloorHeight(settings.FloorCount - 1);
            var bodies = Spawn(bots.Count, 3.75f, top, diagonal: true);
            for (int i = 0; i < bodies.Count; i++)
            {
                Body self = bodies[i];
                self.Brain = new FloorBot(seed * 31 + i, Tick, rules.Grid, grab, bots[i],
                    () => new BotSnapshot(self.Position, self.State.Action, Rivals(bodies, self), 0f, self.Height));
            }

            var result = new Result();
            int tick = 0;
            while (!rules.IsFinished && tick < 20000)
            {
                tick++;
                StepBodies(bodies, grab, result, (p, y) => FloorGround(rules.Grid, settings, p, y));
                foreach (Body b in bodies.Where(b => !b.Out))
                {
                    if (rules.ReportPlayer(b.Id, new Vector3(b.Position.x, b.Height, b.Position.y),
                            IsOnFloor(rules.Grid, settings, b), tick))
                    {
                        Eliminate(bodies, b);
                    }
                }

                rules.Advance(tick);
            }

            return Finish(result, rules.IsFinished, tick, rules.IsFinished ? rules.BuildRanking() : null);
        }

        /// <summary>Gövde şu an bir katın sağlam karosunun üstünde duruyor mu (Çöken Zemin).</summary>
        internal static bool IsOnFloor(TileGrid grid, CokenZeminSettings settings, Body b)
        {
            float ground = FloorGround(grid, settings, b.Position, b.Height);
            return b.VerticalSpeed == 0f && !float.IsNegativeInfinity(ground) && Mathf.Abs(b.Height - ground) < 0.01f;
        }

        /// <summary>Bu noktada, bu yükseklikte ya da altında basılabilecek en yüksek kat yüzeyi; yoksa -∞.</summary>
        internal static float FloorGround(TileGrid grid, CokenZeminSettings settings, Vector2 p, float y)
        {
            for (int floor = settings.FloorCount - 1; floor >= 0; floor--)
            {
                float surface = settings.FloorHeight(floor);
                if (y >= surface - 0.01f && grid.IsStandable(grid.TileAt(floor, p)))
                {
                    return surface;
                }
            }

            return float.NegativeInfinity;
        }

        // ---------------- Sıcak Bomba ----------------

        public static Result RunBomb(SicakBombaSettings settings, IReadOnlyList<BotDifficulty> bots, int seed)
        {
            var rules = new SicakBombaRules(settings, Enumerable.Range(1, bots.Count), seed, Tick);
            float half = settings.ArenaHalfSize;
            var bodies = Spawn(bots.Count, 5.5f, 0f, diagonal: true);
            Vector2 bombPosition = Vector2.zero, bombVelocity = Vector2.zero;
            float flight = 0f;
            int tick = 0;
            Vector2 BombAt() => rules.State == BombState.Held ? bodies[rules.Holder - 1].Position : bombPosition;

            for (int i = 0; i < bodies.Count; i++)
            {
                Body self = bodies[i];
                self.Brain = new BombBot(seed * 31 + i, Tick, bots[i],
                    () => new BotSnapshot(self.Position, self.Out ? CharacterAction.Eliminated : CharacterAction.Normal,
                        Rivals(bodies, self), half),
                    () =>
                    {
                        bool mine = rules.State == BombState.Held && rules.Holder == self.Id;
                        return new BombView(rules.State != BombState.Waiting, mine, mine && rules.CanPass(tick), BombAt(),
                            rules.DangerLevel(tick));
                    });
            }

            var result = new Result();
            while (!rules.IsFinished && tick < 30000)
            {
                tick++;
                foreach (Body b in bodies.Where(b => !b.Out))
                {
                    InputFrame input = b.Brain.ReadFrame();
                    bool carrying = rules.State == BombState.Held && rules.Holder == b.Id;
                    if (input.Move.sqrMagnitude > 0.01f)
                    {
                        b.Facing = input.Move.normalized;
                    }

                    b.Position += input.Move * (MoveSpeed * (carrying ? settings.CarrierSpeedMultiplier : 1f) * Tick);
                    b.Position = new Vector2(Mathf.Clamp(b.Position.x, -half, half), Mathf.Clamp(b.Position.y, -half, half));
                    if (input.GrabReleased(b.Last) && rules.Throw(b.Id, tick))
                    {
                        result.Throws++;
                        bombPosition = b.Position + b.Facing * 0.6f;
                        bombVelocity = b.Facing * 12f;
                        flight = 0.5f;
                    }

                    b.Last = input;
                }

                if (rules.State == BombState.Loose)
                {
                    if (flight > 0f)
                    {
                        bombPosition += bombVelocity * Tick;
                        bombPosition = new Vector2(Mathf.Clamp(bombPosition.x, -half, half), Mathf.Clamp(bombPosition.y, -half, half));
                        flight -= Tick;
                    }

                    foreach (Body b in bodies.Where(b => !b.Out))
                    {
                        if (Vector2.Distance(b.Position, bombPosition) < settings.TouchDistance && rules.LooseBombTouched(b.Id, tick))
                        {
                            result.Grabs++;
                            break;
                        }
                    }
                }
                else if (rules.State == BombState.Held)
                {
                    Body holder = bodies[rules.Holder - 1];
                    foreach (Body b in bodies.Where(b => b != holder && !b.Out))
                    {
                        if (Vector2.Distance(b.Position, holder.Position) < settings.TouchDistance && rules.Touch(holder.Id, b.Id, tick))
                        {
                            break;
                        }
                    }
                }

                rules.Advance(tick, () => bodies.Where(b => !b.Out).OrderBy(b => Vector2.Distance(b.Position, bombPosition))
                    .Select(b => b.Id).DefaultIfEmpty(-1).First());
                foreach (Body b in bodies)
                {
                    b.Out = !rules.IsAlive(b.Id);
                }
            }

            return Finish(result, rules.IsFinished, tick, rules.IsFinished ? rules.BuildRanking() : null);
        }

        // ---------------- Ortak gövde adımı (tut-fırlat ile) ----------------

        internal static void StepBodies(List<Body> bodies, GrabThrowSettings grab, Result result, Func<Vector2, float, float> groundBelow)
        {
            var grabRules = new GrabRules(grab);
            foreach (Body b in bodies.Where(b => !b.Out))
            {
                InputFrame input = b.Brain.ReadFrame();
                float ground = groundBelow(b.Position, b.Height);
                bool grounded = !float.IsNegativeInfinity(ground) && b.Height <= ground + 0.01f && b.VerticalSpeed <= 0f;

                switch (b.State.Action)
                {
                    case CharacterAction.Normal:
                    case CharacterAction.Holding:
                        if (input.Move.sqrMagnitude > 0.01f)
                        {
                            b.Facing = input.Move.normalized;
                        }

                        float speed = MoveSpeed * (b.State.Action == CharacterAction.Holding ? HoldingSpeedFactor : 1f);
                        b.Position += input.Move * (speed * Tick);
                        if (input.JumpPressed(b.Last))
                        {
                            b.JumpBuffer = 0.1f;
                        }

                        if (grounded && b.JumpBuffer > 0f && b.State.Action == CharacterAction.Normal)
                        {
                            b.VerticalSpeed = JumpSpeed;
                            b.JumpBuffer = 0f;
                            grounded = false;
                        }

                        b.JumpBuffer = Mathf.Max(0f, b.JumpBuffer - Tick);

                        if (b.State.Action == CharacterAction.Normal && input.GrabPressed(b.Last))
                        {
                            TryGrab(bodies, b, grabRules, grab, result);
                        }
                        else if (b.State.Action == CharacterAction.Holding)
                        {
                            if (input.GrabHeld)
                            {
                                b.GrabHeldSeconds += Tick;
                            }
                            else if (b.Last.GrabHeld && b.GrabHeldSeconds > 0f)
                            {
                                Throw(bodies, b, grabRules, grab, result);
                            }
                        }

                        break;
                    case CharacterAction.Held:
                        if (input.GrabPressed(b.Last) && grabRules.RegisterEscapePress(ref b.State))
                        {
                            Body holder = bodies[b.Partner];
                            grabRules.Release(ref holder.State, ref b.State);
                            holder.Partner = -1;
                            b.Partner = -1;
                            result.Escapes++;
                        }

                        break;
                    case CharacterAction.Thrown:
                        b.Position += b.FlightVelocity * Tick;
                        break;
                }

                b.Last = input;
            }

            foreach (Body b in bodies.Where(b => !b.Out))
            {
                // Tutulan, tutanın önünde taşınır.
                if (b.State.Action == CharacterAction.Held && b.Partner >= 0)
                {
                    Body holder = bodies[b.Partner];
                    b.Position = holder.Position + holder.Facing * HoldDistance;
                    b.Height = holder.Height + 0.5f;
                    b.VerticalSpeed = 0f;
                    continue;
                }

                float ground = groundBelow(b.Position, b.Height);
                if (float.IsNegativeInfinity(ground) || b.Height > ground + 0.01f || b.VerticalSpeed > 0f)
                {
                    float before = b.Height;
                    b.VerticalSpeed -= Gravity * Tick;
                    b.Height += b.VerticalSpeed * Tick;
                    float landing = groundBelow(b.Position, before);
                    if (!float.IsNegativeInfinity(landing) && before >= landing && b.Height <= landing)
                    {
                        b.Height = landing;
                        b.VerticalSpeed = 0f;
                        grabRules.Land(ref b.State);
                        b.FlightVelocity = Vector2.zero;
                    }
                }

                if (grabRules.Step(ref b.State, Tick) && b.Partner >= 0)
                {
                    // Tutma süresi doldu: bırak.
                    Body held = bodies[b.Partner];
                    grabRules.Release(ref b.State, ref held.State);
                    held.Partner = -1;
                    b.Partner = -1;
                }
            }
        }

        private static void TryGrab(List<Body> bodies, Body holder, GrabRules rules, GrabThrowSettings grab, Result result)
        {
            var candidates = new List<Vector3>();
            var indices = new List<int>();
            for (int i = 0; i < bodies.Count; i++)
            {
                Body other = bodies[i];
                if (other == holder || other.Out || !GrabRules.CanBeGrabbed(other.State.Action))
                {
                    continue;
                }

                candidates.Add(new Vector3(other.Position.x, other.Height, other.Position.y));
                indices.Add(i);
            }

            Vector3 self = new Vector3(holder.Position.x, holder.Height, holder.Position.y);
            int pick = GrabTargeting.SelectTarget(self, new Vector3(holder.Facing.x, 0f, holder.Facing.y), candidates,
                grab.GrabRadius, grab.GrabMaxAngle);
            if (pick < 0)
            {
                return;
            }

            Body target = bodies[indices[pick]];
            int targetsPrevious = target.Partner;
            if (rules.TryGrab(ref holder.State, ref target.State, out bool dropped))
            {
                if (dropped && targetsPrevious >= 0)
                {
                    Body third = bodies[targetsPrevious];
                    rules.Release(ref target.State, ref third.State);
                    target.State = CharacterActionState.Of(CharacterAction.Held);
                    third.Partner = -1;
                }

                holder.Partner = indices[pick];
                target.Partner = bodies.IndexOf(holder);
                holder.GrabHeldSeconds = 0f;
                result.Grabs++;
            }
        }

        private static void Throw(List<Body> bodies, Body holder, GrabRules rules, GrabThrowSettings grab, Result result)
        {
            Body held = bodies[holder.Partner];
            if (!rules.Throw(ref holder.State, ref held.State))
            {
                return;
            }

            float charge = ThrowMath.Charge01(holder.GrabHeldSeconds, grab.ChargeTime);
            Vector3 velocity = ThrowMath.Velocity(new Vector3(holder.Facing.x, 0f, holder.Facing.y), charge, grab);
            held.FlightVelocity = new Vector2(velocity.x, velocity.z);
            held.VerticalSpeed = velocity.y;
            held.Partner = -1;
            holder.Partner = -1;
            holder.GrabHeldSeconds = 0f;
            result.Throws++;
        }

        internal static void Eliminate(List<Body> bodies, Body body)
        {
            if (body.Partner >= 0)
            {
                Body partner = bodies[body.Partner];
                if (partner.State.Action == CharacterAction.Held || partner.State.Action == CharacterAction.Holding)
                {
                    partner.State = CharacterActionState.Normal;
                }

                partner.Partner = -1;
            }

            GrabRules.Eliminate(ref body.State);
            body.Partner = -1;
            body.Out = true;
        }

        internal static List<Body> Spawn(int count, float distance, float height, bool diagonal = false)
        {
            var bodies = new List<Body>();
            for (int i = 0; i < count; i++)
            {
                float angle = (diagonal ? 45f : 0f) + i * 360f / count;
                var direction = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
                bodies.Add(new Body { Id = i + 1, Position = direction * distance, Height = height, Facing = -direction });
            }

            return bodies;
        }

        internal static List<Vector2> Rivals(List<Body> bodies, Body self)
        {
            return bodies.Where(b => b != self && !b.Out).Select(b => b.Position).ToList();
        }

        private static Result Finish(Result result, bool finished, int ticks, IReadOnlyList<PlayerPlacement> ranking)
        {
            result.Finished = finished;
            result.Seconds = ticks * Tick;
            result.Ranking = ranking;
            return result;
        }
    }
}
