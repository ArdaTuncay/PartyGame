using System.Collections.Generic;
using System.Linq;
using Fusion;
using Kaos.Bots;
using Kaos.Match;
using Kaos.Minigames.NewWave;
using Kaos.Network.Grab;
using Kaos.Network.Spike;
using Kaos.Player;
using Kaos.Player.Grab;
using Kaos.UI;
using UnityEngine;

namespace Kaos.Network.Match
{
    /// <summary>
    /// Kaos Futbolu (geliştirme paketi 2026-12-02): topu ya da tutulup fırlatılan bir rakibi başkasının kalesine sokan (en son tutan) gol atar.
    /// Takım modunda iki kale (Kırmızı güney, Mavi kuzey), değilse her oyuncunun kendi kenarında bir kale. Top ağdaki tutulabilir bir nesnedir
    /// (host doğurur), gol olunca ortaya döner. Kurallar <see cref="SoccerRules"/>'ta (host).
    /// </summary>
    public sealed class KaosFutbolMinigame : MinigameBase
    {
        private const int Slots = MatchManager.MaxSlots;

        /// <summary>Elemesiz oyun: duvarın üstünden uçan geri döner.</summary>
        public override bool RespawnsFallen => true;

        [Tooltip("Top (tutulabilir ağ nesnesi).")]
        [SerializeField] private NetworkPrefabRef ballPrefab;
        [SerializeField] private float arenaHalf = 12f;
        [SerializeField] private float goalWidth = 7f;
        [SerializeField] private float goalDepth = 1.8f;
        [SerializeField] private float victimCooldownSeconds = 2f;
        [SerializeField] private float botGravity = 30f;
        [SerializeField] private Material markerMaterial;

        [Networked, Capacity(Slots)] private NetworkArray<int> SlotGoals => default;
        [Networked, Capacity(Slots)] private NetworkArray<int> GoalOwner => default; // kale (güney, doğu, kuzey, batı) → sahibi

        private SoccerRules _rules;
        private NetworkObject _ball;
        private readonly Dictionary<int, int> _lastHolderOf = new Dictionary<int, int>();
        private readonly Dictionary<int, float> _victimCooldown = new Dictionary<int, float>();
        private bool _subscribed;
        private readonly List<Transform> _markers = new List<Transform>();

        /// <summary>Kale merkezi ve boyutu (0 güney, 1 doğu, 2 kuzey, 3 batı; doğma noktalarıyla aynı sıra).</summary>
        private (Vector2 Center, Vector2 Size) Goal(int index)
        {
            float edge = arenaHalf - goalDepth * 0.5f;
            switch (index)
            {
                case 0: return (new Vector2(0f, -edge), new Vector2(goalWidth, goalDepth));
                case 1: return (new Vector2(edge, 0f), new Vector2(goalDepth, goalWidth));
                case 2: return (new Vector2(0f, edge), new Vector2(goalWidth, goalDepth));
                default: return (new Vector2(-edge, 0f), new Vector2(goalDepth, goalWidth));
            }
        }

        private bool InGoal(int index, Vector2 p)
        {
            (Vector2 c, Vector2 s) = Goal(index);
            return Mathf.Abs(p.x - c.x) <= s.x * 0.5f && Mathf.Abs(p.y - c.y) <= s.y * 0.5f;
        }

        protected override void OnBegin(IReadOnlyList<int> participants)
        {
            MatchManager match = MatchManager.Instance;
            bool teams = match != null && match.ActiveTeams;
            var owners = new int[Slots];
            foreach (int id in participants)
            {
                int slot = match != null ? match.SlotOf(id) : -1;
                if (slot < 0 || slot >= Slots)
                {
                    continue;
                }

                // Takımlı: Kırmızı (koltuk 0-1) güney kalesi, Mavi (2-3) kuzey kalesi. Takımsız: herkes kendi kenarında.
                int goal = teams ? (TeamRanking.TeamOfIndex(slot) == 0 ? 0 : 2) : slot;
                if (owners[goal] == 0)
                {
                    owners[goal] = id;
                }
            }

            for (int i = 0; i < Slots; i++)
            {
                GoalOwner.Set(i, owners[i]);
            }

            _rules = new SoccerRules(participants, owners,
                (a, b) => a == b || (teams && match.TeamOf(a) >= 0 && match.TeamOf(a) == match.TeamOf(b)));
            if (ballPrefab.IsValid)
            {
                _ball = Runner.Spawn(ballPrefab, new Vector3(0f, 1.2f, 0f), Quaternion.identity);
            }

            PlayerGrab.CharacterGrabbed += OnCharacterGrabbed;
            _subscribed = true;
            Mirror();
        }

        private void OnCharacterGrabbed(PlayerGrab holder, PlayerGrab victim)
        {
            var h = holder.GetComponent<PlayerCharacterKcc>();
            var v = victim.GetComponent<PlayerCharacterKcc>();
            if (h != null && v != null)
            {
                _lastHolderOf[v.PlayerId] = h.PlayerId;
            }
        }

        protected override void OnTick()
        {
            if (_rules == null)
            {
                return;
            }

            // Top kaleye girdi mi?
            if (_ball != null && _ball.TryGetComponent(out GrabbableProp ball) && !ball.IsHeld)
            {
                Vector2 p = ArenaMarkers.Flat(_ball.transform.position);
                for (int g = 0; g < Slots; g++)
                {
                    if (GoalOwner[g] != 0 && InGoal(g, p))
                    {
                        _rules.OnEnteredGoal(g, ball.LastHolderId);
                        ball.ResetTo(new Vector3(0f, 1.2f, 0f));
                        break;
                    }
                }
            }

            // Fırlatılan oyuncu kaleye girdi mi?
            foreach (PlayerCharacterKcc body in ArenaMarkers.Characters())
            {
                var grab = body.GetComponent<PlayerGrab>();
                if (grab == null || grab.Action != CharacterAction.Thrown ||
                    (_victimCooldown.TryGetValue(body.PlayerId, out float until) && Elapsed < until))
                {
                    continue;
                }

                Vector2 p = ArenaMarkers.Flat(body.transform.position);
                for (int g = 0; g < Slots; g++)
                {
                    if (GoalOwner[g] != 0 && InGoal(g, p) && _lastHolderOf.TryGetValue(body.PlayerId, out int thrower) &&
                        _rules.OnEnteredGoal(g, thrower))
                    {
                        _victimCooldown[body.PlayerId] = Elapsed + victimCooldownSeconds;
                        break;
                    }
                }
            }

            Mirror();
        }

        protected override IReadOnlyList<PlayerPlacement> BuildRanking(bool timeUp) => _rules.BuildRanking();

        private void Mirror()
        {
            MatchManager match = MatchManager.Instance;
            foreach (int id in _rules.Players)
            {
                int slot = match != null ? match.SlotOf(id) : -1;
                if (slot >= 0 && slot < Slots)
                {
                    SlotGoals.Set(slot, _rules.GoalsOf(id));
                }
            }
        }

        private int _heardGoals = -1;

        public override void Render()
        {
            MatchManager match = MatchManager.Instance;
            if (match == null || Runner == null || match.State == MatchState.Lobby)
            {
                return;
            }

            if (_markers.Count == 0)
            {
                for (int g = 0; g < Slots; g++)
                {
                    if (GoalOwner[g] == 0)
                    {
                        continue;
                    }

                    (Vector2 c, Vector2 s) = Goal(g);
                    _markers.Add(ArenaMarkers.Rect("Goal" + g, new Vector3(c.x, 0f, c.y), s, ArenaMarkers.ColorOf(GoalOwner[g]), markerMaterial));
                }
            }

            if (match.State == MatchState.Playing)
            {
                int slot = match.SlotOf(MatchManager.LocalId);
                if (slot >= 0 && slot < Slots)
                {
                    MinigameHint.Set(MinigameTexts.SoccerGoals, SlotGoals[slot]);
                    if (SlotGoals[slot] > _heardGoals && _heardGoals >= 0)
                    {
                        Kaos.Audio.AudioService.Play(Kaos.Audio.SoundId.Goal);
                    }

                    _heardGoals = SlotGoals[slot];
                }
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            base.Despawned(runner, hasState);
            if (_subscribed)
            {
                PlayerGrab.CharacterGrabbed -= OnCharacterGrabbed;
                _subscribed = false;
            }

            if (_ball != null && runner != null && runner.IsServer)
            {
                runner.Despawn(_ball);
            }

            MinigameHint.Clear();
            foreach (Transform m in _markers)
            {
                if (m != null)
                {
                    Destroy(m.gameObject);
                }
            }
        }

        // ---------------- Bot: topa koş, kap, rakip kaleye at ----------------

        public override ICharacterInputSource CreateBotBrain(int botId, PlayerCharacterKcc body)
        {
            MatchManager match = MatchManager.Instance;
            var grab = body.GetComponent<PlayerGrab>();
            BotDifficulty difficulty = match != null ? match.CurrentBotDifficulty : null;
            if (grab == null || grab.Settings == null || difficulty == null)
            {
                return null;
            }

            int seed = unchecked(botId * 7919 + Runner.Tick.Raw);
            return new TargetThrowBot(seed, Runner.DeltaTime, grab.Settings, difficulty, botGravity,
                () => ArenaMarkers.See(body, grab.Action, BallTargets(body), arenaHalf),
                () => EnemyGoal(body),
                home: () => Vector2.zero);
        }

        private IEnumerable<Vector2> BallTargets(PlayerCharacterKcc self)
        {
            GrabbableProp ball = _ball != null ? _ball.GetComponent<GrabbableProp>() : null;
            if (ball == null)
            {
                yield break;
            }

            if (!ball.IsHeld)
            {
                yield return ArenaMarkers.Flat(ball.transform.position);
            }
            else if (ball.HolderId != self.PlayerId)
            {
                // Rakip topu taşıyor: onu tut (top düşer).
                yield return ArenaMarkers.Flat(ball.transform.position);
            }
        }

        private Vector2 EnemyGoal(PlayerCharacterKcc self)
        {
            Vector2 me = ArenaMarkers.Flat(self.transform.position);
            Vector2 best = Vector2.zero;
            float bestDistance = float.MaxValue;
            for (int g = 0; g < Slots; g++)
            {
                int owner = GoalOwner[g];
                if (owner == 0 || owner == self.PlayerId || IsTeammate(self.PlayerId, owner))
                {
                    continue;
                }

                Vector2 c = Goal(g).Center;
                float d = (c - me).sqrMagnitude;
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = c;
                }
            }

            return best;
        }

        private static bool IsTeammate(int a, int b)
        {
            MatchManager match = MatchManager.Instance;
            return match != null && match.ActiveTeams && match.TeamOf(a) >= 0 && match.TeamOf(a) == match.TeamOf(b);
        }
    }
}
