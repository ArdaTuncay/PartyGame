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
    /// Kaos Koşusu (geliştirme paketi 2026-12-02; pist 2026-12-04'te uzatıldı): engelli koridorda bitiş çizgisine koşu.
    /// Rakibi tutup geriye fırlatabilirsin. Pist <see cref="RaceCourse"/>'tadır: zikzak bloklar, dönen süpürgeler (zıpla),
    /// köprülü uçurumlar, enine iticiler, dar kapı + son süpürge. Uçuruma düşen ulaştığı son kontrol noktasından devam eder.
    /// Hareketli engeller ağdaki ortak oyun süresinden hesaplanır (ağ nesnesi yok); çarpmayı host uygular.
    /// Herkes varınca ya da süre dolunca biter; sıralama varış sırası, sonra en ileri gidenler (<see cref="RaceRules"/>, host).
    /// </summary>
    public sealed class KaosKosusuMinigame : MinigameBase
    {
        private const int Slots = MatchManager.MaxSlots;

        /// <summary>Elemesiz oyun: düşen son kontrol noktasına döner.</summary>
        public override bool RespawnsFallen => true;

        [SerializeField] private float botGravity = 30f;
        [SerializeField] private Material markerMaterial;

        [Networked, Capacity(Slots)] private NetworkArray<float> SlotProgress => default;
        [Networked, Capacity(Slots)] private NetworkArray<int> SlotFinishPlace => default;

        private readonly Dictionary<int, float> _lastHazardHit = new Dictionary<int, float>();
        private RaceRules _rules;
        private Transform _finishLine;
        private Transform _hazardRoot;
        private Transform[] _sweeperViews;
        private Transform[] _pusherViews;
        private float _visualTime;

        protected override bool UsesDefaultEndCondition => false;

        protected override void OnBegin(IReadOnlyList<int> participants)
        {
            _rules = new RaceRules(participants, RaceCourse.StartZ, RaceCourse.FinishZ);
            Mirror();
        }

        protected override void OnTick()
        {
            if (_rules == null)
            {
                return;
            }

            var positions = new Dictionary<int, float>();
            foreach (PlayerCharacterKcc body in ArenaMarkers.Characters())
            {
                positions[body.PlayerId] = body.transform.position.z;
                ApplyHazards(body);
            }

            int before = _rules.FinishedCount;
            _rules.Tick(positions);
            if (_rules.FinishedCount > before)
            {
                Kaos.Audio.AudioService.Play(Kaos.Audio.SoundId.RoundWin);
            }

            Mirror();
            bool timeUp = Definition != null && Definition.HasTimeLimit && Elapsed >= TimeLimit;
            if (_rules.AllFinished || timeUp)
            {
                Finish(_rules.BuildRanking());
            }
        }

        /// <summary>Süpürge ya da itici çarptıysa savurur (host). Tutulan karakter taşıyanla birlikte gider; ona ayrıca çarpılmaz.</summary>
        private void ApplyHazards(PlayerCharacterKcc body)
        {
            var grab = body.GetComponent<PlayerGrab>();
            if (grab != null && grab.Action == CharacterAction.Held)
            {
                return;
            }

            if (_lastHazardHit.TryGetValue(body.PlayerId, out float last) && Elapsed - last < RaceCourse.HazardCooldownSeconds)
            {
                return;
            }

            Vector3 position = body.transform.position;
            if (RaceCourse.HazardHit(ArenaMarkers.Flat(position), position.y, Elapsed, out Vector3 knockback))
            {
                _lastHazardHit[body.PlayerId] = Elapsed;
                body.ApplyKnockback(knockback);
                Kaos.Audio.AudioService.Play(Kaos.Audio.SoundId.Impact);
            }
        }

        /// <summary>Uçuruma düşen, ulaştığı en ileri kontrol noktasından devam eder (ağdaki ilerlemeden: herkeste aynı).</summary>
        public override Vector3? RespawnPosition(PlayerCharacterKcc body)
        {
            MatchManager match = MatchManager.Instance;
            int slot = match != null ? match.SlotOf(body.PlayerId) : -1;
            if (slot < 0 || slot >= Slots)
            {
                return null;
            }

            float bestZ = Mathf.Lerp(RaceCourse.StartZ, RaceCourse.FinishZ, SlotProgress[slot]);
            return new Vector3(-2.25f + 1.5f * slot, 0.1f, RaceCourse.CheckpointFor(bestZ));
        }

        private void Mirror()
        {
            MatchManager match = MatchManager.Instance;
            IReadOnlyList<PlayerPlacement> live = _rules.BuildRanking();
            foreach (int id in _rules.Players)
            {
                int slot = match != null ? match.SlotOf(id) : -1;
                if (slot < 0 || slot >= Slots)
                {
                    continue;
                }

                SlotProgress.Set(slot, _rules.Progress01(id));
                SlotFinishPlace.Set(slot, live.FirstOrDefault(p => p.PlayerId == id).Place);
            }
        }

        public override void Render()
        {
            MatchManager match = MatchManager.Instance;
            if (match == null || Runner == null || match.State == MatchState.Lobby)
            {
                return;
            }

            if (_finishLine == null)
            {
                _finishLine = ArenaMarkers.Rect("FinishLine", new Vector3(0f, 0f, RaceCourse.FinishZ + 0.75f),
                    new Vector2(RaceCourse.HalfWidth * 2f, 1.5f), new Color(1f, 0.83f, 0.35f), markerMaterial);
            }

            EnsureHazardViews();
            UpdateHazardViews();

            if (match.State == MatchState.Playing)
            {
                int slot = match.SlotOf(MatchManager.LocalId);
                if (slot >= 0 && slot < Slots)
                {
                    MinigameHint.Set(MinigameTexts.RaceProgress, SlotFinishPlace[slot], Mathf.RoundToInt(SlotProgress[slot] * 100f));
                }
            }
        }

        // ---------------- Hareketli engellerin görüntüsü (herkes, yerel) ----------------

        private static readonly Color SweeperColor = new Color(1f, 0.62f, 0.18f);
        private static readonly Color PusherColor = new Color(0.62f, 0.42f, 1f);
        private static readonly Color CheckpointColor = new Color(0.45f, 0.85f, 1f);

        private void EnsureHazardViews()
        {
            if (_hazardRoot != null)
            {
                return;
            }

            _hazardRoot = new GameObject("RaceHazards").transform;
            _sweeperViews = new Transform[RaceCourse.Sweepers.Length];
            for (int i = 0; i < _sweeperViews.Length; i++)
            {
                RaceSweeper sweeper = RaceCourse.Sweepers[i];
                var pivot = new GameObject("Sweeper" + i).transform;
                pivot.SetParent(_hazardRoot, false);
                pivot.position = new Vector3(sweeper.Pivot.x, 0f, sweeper.Pivot.y);
                // Çubuk yerel x ekseninde; uçlarında açık renkli başlık (dönüş yönü fark edilsin).
                ArenaMarkers.Piece(PrimitiveType.Cube, pivot, new Vector3(0f, 0.42f, 0f), new Vector3(sweeper.Radius * 2f, 0.42f, 0.42f),
                    SweeperColor, markerMaterial);
                foreach (float end in new[] { -sweeper.Radius, sweeper.Radius })
                {
                    ArenaMarkers.Piece(PrimitiveType.Cube, pivot, new Vector3(end, 0.42f, 0f), new Vector3(0.5f, 0.6f, 0.6f),
                        Color.Lerp(SweeperColor, Color.white, 0.5f), markerMaterial);
                }

                _sweeperViews[i] = pivot;
            }

            _pusherViews = new Transform[RaceCourse.Pushers.Length];
            for (int i = 0; i < _pusherViews.Length; i++)
            {
                RacePusher pusher = RaceCourse.Pushers[i];
                var block = new GameObject("Pusher" + i).transform;
                block.SetParent(_hazardRoot, false);
                block.position = new Vector3(0f, 0f, pusher.Z);
                ArenaMarkers.Piece(PrimitiveType.Cube, block, new Vector3(0f, pusher.Height * 0.5f, 0f),
                    new Vector3(pusher.HalfWidth * 2f, pusher.Height, pusher.HalfDepth * 2f), PusherColor, markerMaterial);
                ArenaMarkers.Piece(PrimitiveType.Cube, block, new Vector3(0f, pusher.Height + 0.03f, 0f),
                    new Vector3(pusher.HalfWidth * 2f - 0.3f, 0.06f, pusher.HalfDepth * 2f - 0.3f), Color.Lerp(PusherColor, Color.white, 0.45f),
                    markerMaterial);
                _pusherViews[i] = block;
            }

            // Kontrol noktaları: yerde açık mavi şerit (düşersen buradan devam).
            for (int i = 1; i < RaceCourse.Checkpoints.Length; i++)
            {
                Transform stripe = ArenaMarkers.Rect("Checkpoint" + i, new Vector3(0f, 0f, RaceCourse.Checkpoints[i]),
                    new Vector2(RaceCourse.HalfWidth * 2f, 0.6f), CheckpointColor, markerMaterial);
                stripe.SetParent(_hazardRoot, true);
            }
        }

        private void UpdateHazardViews()
        {
            // Ağ süresi adım adım gelir; görüntü yerel saatle akar, ağ süresine yumuşakça yaklaşır (çok saparsa atlar).
            float target = PlayElapsed;
            _visualTime += Time.deltaTime;
            _visualTime = Mathf.Abs(_visualTime - target) > 0.25f ? target : Mathf.Lerp(_visualTime, target, 0.1f);
            for (int i = 0; i < _sweeperViews.Length; i++)
            {
                _sweeperViews[i].localRotation = Quaternion.Euler(0f, -RaceCourse.Sweepers[i].AngleDegrees(_visualTime), 0f);
            }

            for (int i = 0; i < _pusherViews.Length; i++)
            {
                RacePusher pusher = RaceCourse.Pushers[i];
                _pusherViews[i].position = new Vector3(pusher.CenterX(_visualTime), 0f, pusher.Z);
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            base.Despawned(runner, hasState);
            MinigameHint.Clear();
            if (_finishLine != null)
            {
                Destroy(_finishLine.gameObject);
            }

            if (_hazardRoot != null)
            {
                Destroy(_hazardRoot.gameObject);
            }
        }

        // ---------------- Bot: rotayı izle, engellere dikkat et, yanındaki rakibi tut ve geriye at ----------------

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
            int waypoint = 0;
            var racer = new TargetThrowBot(seed, Runner.DeltaTime, grab.Settings, difficulty, botGravity,
                () => ArenaMarkers.See(body, grab.Action, NearbyRivals(body), RaceCourse.HalfWidth),
                () => ArenaMarkers.Flat(body.transform.position) + new Vector2(0f, -4f),
                home: () => RaceCourse.NextWaypoint(ref waypoint, ArenaMarkers.Flat(body.transform.position)));
            var careful = new RaceHazardBot(racer, seed + 1, Runner.DeltaTime, difficulty, () => ArenaMarkers.Flat(body.transform.position),
                () => PlayElapsed, () => grab.Action);
            return new FinishedIdle(careful, () => _rules != null && _rules.HasFinished(botId),
                () => body.transform.position.z, RaceCourse.FinishZ + 6f);
        }

        /// <summary>
        /// Bitişe varan bot çizginin ilerisine yürüyüp orada durur: çizgide bekleyip yolu tıkamasın, gelenleri geri atmasın, koşu bitebilsin.
        /// </summary>
        private sealed class FinishedIdle : ICharacterInputSource
        {
            private readonly ICharacterInputSource _inner;
            private readonly System.Func<bool> _finished;
            private readonly System.Func<float> _z;
            private readonly float _parkZ;

            public FinishedIdle(ICharacterInputSource inner, System.Func<bool> finished, System.Func<float> z, float parkZ)
            {
                _inner = inner;
                _finished = finished;
                _z = z;
                _parkZ = parkZ;
            }

            public InputFrame ReadFrame()
            {
                if (!_finished())
                {
                    return _inner.ReadFrame();
                }

                return _z() < _parkZ ? new InputFrame { Move = Vector2.up } : default;
            }
        }

        /// <summary>Yalnızca hemen yanındaki rakipler (yarışı bırakıp kovalamasın).</summary>
        private IEnumerable<Vector2> NearbyRivals(PlayerCharacterKcc self)
        {
            Vector2 me = ArenaMarkers.Flat(self.transform.position);
            foreach (PlayerCharacterKcc c in ArenaMarkers.Characters())
            {
                Vector2 p = ArenaMarkers.Flat(c.transform.position);
                // Yalnızca hemen öndeki rakip: onu tutup geri atmak işe yarar; arkadakiyle uğraşmak vakit kaybı (sonsuz kapışma olmasın).
                bool ahead = p.y > me.y + 0.6f;
                if (c != self && ahead && (p - me).magnitude < 2.2f && (_rules == null || !_rules.HasFinished(c.PlayerId)))
                {
                    yield return p;
                }
            }
        }
    }
}
