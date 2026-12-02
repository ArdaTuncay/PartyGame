using System.Collections.Generic;
using System.Linq;
using Fusion;
using Kaos.Bots;
using Kaos.Match;
using Kaos.Minigames.NewWave;
using Kaos.Network.Grab;
using Kaos.Network.Spike;
using Kaos.Player;
using Kaos.UI;
using UnityEngine;

namespace Kaos.Network.Match
{
    /// <summary>
    /// Kaos Koşusu (geliştirme paketi 2026-12-02): engelli koridorda bitiş çizgisine koşu. Rakibi tutup geriye fırlatabilirsin.
    /// Herkes varınca ya da süre dolunca biter; sıralama varış sırası, sonra en ileri gidenler (<see cref="RaceRules"/>, host).
    /// Koridorun ekseni +z; engeller sahnededir. Botlar ara noktaları (waypoint) izler, yalnızca yanlarındaki rakibi tutar.
    /// </summary>
    public sealed class KaosKosusuMinigame : MinigameBase
    {
        private const int Slots = MatchManager.MaxSlots;

        /// <summary>Elemesiz oyun: duvarın üstünden uçan geri döner.</summary>
        public override bool RespawnsFallen => true;

        [SerializeField] private float startZ = -6f;
        [SerializeField] private float finishZ = 60f;
        [SerializeField] private float trackHalfWidth = 6f;
        [Tooltip("Botların izlediği ara noktalar (x, z), başlangıçtan bitişe sırayla.")]
        [SerializeField] private Vector2[] waypoints =
        {
            new Vector2(-3f, 8f), new Vector2(3f, 16f), new Vector2(-3f, 24f), new Vector2(0f, 31f), new Vector2(3f, 40f),
            new Vector2(-3f, 48f), new Vector2(0f, 55f), new Vector2(0f, 64f),
        };

        [SerializeField] private float botGravity = 30f;
        [SerializeField] private Material markerMaterial;

        [Networked, Capacity(Slots)] private NetworkArray<float> SlotProgress => default;
        [Networked, Capacity(Slots)] private NetworkArray<int> SlotFinishPlace => default;

        private RaceRules _rules;
        private Transform _finishLine;

        protected override bool UsesDefaultEndCondition => false;

        protected override void OnBegin(IReadOnlyList<int> participants)
        {
            _rules = new RaceRules(participants, startZ, finishZ);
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
                _finishLine = ArenaMarkers.Rect("FinishLine", new Vector3(0f, 0f, finishZ + 0.75f), new Vector2(trackHalfWidth * 2f, 1.5f),
                    new Color(1f, 0.83f, 0.35f), markerMaterial);
            }

            if (match.State == MatchState.Playing)
            {
                int slot = match.SlotOf(Runner.LocalPlayer.PlayerId);
                if (slot >= 0 && slot < Slots)
                {
                    MinigameHint.Set(MinigameTexts.RaceProgress, SlotFinishPlace[slot], Mathf.RoundToInt(SlotProgress[slot] * 100f));
                }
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
        }

        // ---------------- Bot: ara noktaları izle, yanındaki rakibi tut ve geriye at ----------------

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
            var racer = new TargetThrowBot(seed, Runner.DeltaTime, grab.Settings, difficulty, botGravity,
                () => ArenaMarkers.See(body, grab.Action, NearbyRivals(body), trackHalfWidth),
                () => ArenaMarkers.Flat(body.transform.position) + new Vector2(0f, -4f),
                home: () => NextWaypoint(body));
            return new FinishedIdle(racer, () => _rules != null && _rules.HasFinished(botId),
                () => body.transform.position.z, finishZ + 6f);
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

        private Vector2 NextWaypoint(PlayerCharacterKcc self)
        {
            float z = self.transform.position.z;
            foreach (Vector2 w in waypoints)
            {
                if (w.y > z + 1f)
                {
                    return w;
                }
            }

            return new Vector2(0f, finishZ + 4f);
        }
    }
}
