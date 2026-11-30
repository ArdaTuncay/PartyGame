using System.Collections.Generic;
using System.Linq;
using Fusion;
using Kaos.Bots;
using Kaos.Match;
using Kaos.Minigames.Smac;
using Kaos.Network.Grab;
using Kaos.Network.Spike;
using Kaos.Player;
using Kaos.Player.Grab;
using Kaos.UI;
using UnityEngine;

namespace Kaos.Network.Match
{
    /// <summary>
    /// Smaç!'ın ağ sürümü (F15). Duvarlı düz arenada bir pota bölgesi durur; fırlatılan bir oyuncu pota bölgesine girerse onu fırlatan
    /// (en son tutan) puan alır ve pota başka bir noktaya geçer. Süre dolunca en çok puanlı birinci. Kurallar SmacRules'tadır (host'ta).
    /// Pota ve puanlar ağ durumunda; potanın halkası her bilgisayarda yerelde çizilir (ağ nesnesi değil).
    /// </summary>
    public sealed class SmacMinigame : MinigameBase
    {
        private const int Slots = MatchManager.MaxSlots;
        private const int RingSegments = 20;

        [SerializeField] private SmacSettings settings;

        [Tooltip("Pota halkasının malzemesi (parlak sarı, ışıksız).")]
        [SerializeField] private Material hoopMaterial;

        [Networked] private int HoopIndex { get; set; }
        [Networked, Capacity(Slots)] private NetworkArray<int> SlotScore => default;

        private SmacRules _rules;
        private readonly Queue<(int HolderId, int VictimId)> _pending = new Queue<(int, int)>();
        private bool _subscribed;
        private Transform _hoop;

        protected override void OnBegin(IReadOnlyList<int> participants)
        {
            if (settings == null)
            {
                Debug.LogError("SmacMinigame: Inspector'da bağlanmamış alan var.", this);
                return;
            }

            _rules = new SmacRules(settings, participants, Random.Range(int.MinValue, int.MaxValue));
            PlayerGrab.CharacterGrabbed += OnCharacterGrabbed;
            _subscribed = true;
            Mirror();
        }

        private void OnCharacterGrabbed(PlayerGrab holder, PlayerGrab victim)
        {
            var holderBody = holder.GetComponent<PlayerCharacterKcc>();
            var victimBody = victim.GetComponent<PlayerCharacterKcc>();
            if (holderBody != null && victimBody != null)
            {
                _pending.Enqueue((holderBody.PlayerId, victimBody.PlayerId));
            }
        }

        protected override void OnTick()
        {
            if (_rules == null)
            {
                return;
            }

            while (_pending.Count > 0)
            {
                (int holderId, int victimId) = _pending.Dequeue();
                _rules.OnGrab(holderId, victimId, Elapsed);
            }

            foreach (PlayerCharacterKcc body in Characters())
            {
                var grab = body.GetComponent<PlayerGrab>();
                if (grab != null && grab.Action == CharacterAction.Thrown)
                {
                    _rules.OnThrownMoved(body.PlayerId, body.transform.position, Elapsed);
                }
            }

            Mirror();
        }

        protected override IReadOnlyList<PlayerPlacement> BuildRanking(bool timeUp)
        {
            return _rules.BuildRanking();
        }

        private void Mirror()
        {
            MatchManager match = MatchManager.Instance;
            if (match == null)
            {
                return;
            }

            HoopIndex = _rules.HoopIndex;
            foreach (int id in _rules.Players)
            {
                int slot = match.SlotOf(id);
                if (slot >= 0 && slot < Slots)
                {
                    SlotScore.Set(slot, _rules.ScoreOf(id));
                }
            }
        }

        // ---------------- Görsel ve ipucu ----------------

        public override void Render()
        {
            MatchManager match = MatchManager.Instance;
            if (settings == null || match == null || Runner == null || match.State == MatchState.Lobby)
            {
                SetHoopVisible(false);
                return;
            }

            // Pota tanıtım ve geri sayım sırasında da görünsün; oyuncu nereye atacağını bilsin.
            Vector2[] spots = settings.HoopSpots;
            Vector2 spot = spots[Mathf.Clamp(HoopIndex, 0, spots.Length - 1)];
            EnsureHoop();
            _hoop.gameObject.SetActive(true);
            _hoop.position = new Vector3(spot.x, 0f, spot.y);
            _hoop.Rotate(0f, 40f * Time.deltaTime, 0f, Space.World);

            if (match.State == MatchState.Playing)
            {
                int slot = match.SlotOf(Runner.LocalPlayer.PlayerId);
                if (slot >= 0 && slot < Slots)
                {
                    MinigameHint.Set(MinigameTexts.CrowdScore, SlotScore[slot]);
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

            MinigameHint.Clear();
            if (_hoop != null)
            {
                Destroy(_hoop.gameObject);
            }
        }

        private void SetHoopVisible(bool visible)
        {
            if (_hoop != null)
            {
                _hoop.gameObject.SetActive(visible);
            }
        }

        /// <summary>Pota: yerde parlak bir disk ve havada dönen halka (yalnızca yerel görünür; ağ nesnesi değil).</summary>
        private void EnsureHoop()
        {
            if (_hoop != null)
            {
                return;
            }

            var root = new GameObject("Hoop").transform;
            float radius = settings.HoopRadius;

            GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.name = "Disc";
            Destroy(disc.GetComponent<Collider>());
            disc.transform.SetParent(root, false);
            disc.transform.localScale = new Vector3(radius * 2f, 0.01f, radius * 2f);
            disc.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            Apply(disc);

            for (int i = 0; i < RingSegments; i++)
            {
                float angle = i * Mathf.PI * 2f / RingSegments;
                GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
                piece.name = "Ring";
                Destroy(piece.GetComponent<Collider>());
                piece.transform.SetParent(root, false);
                piece.transform.localPosition = new Vector3(Mathf.Cos(angle) * radius, 3.2f, Mathf.Sin(angle) * radius);
                piece.transform.localRotation = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg, 0f);
                piece.transform.localScale = new Vector3(0.25f, 0.25f, 2f * Mathf.PI * radius / RingSegments * 1.1f);
                Apply(piece);
            }

            _hoop = root;
        }

        private void Apply(GameObject piece)
        {
            if (hoopMaterial != null)
            {
                piece.GetComponent<Renderer>().sharedMaterial = hoopMaterial;
            }
        }

        // ---------------- Bot ----------------

        public override ICharacterInputSource CreateBotBrain(int botId, PlayerCharacterKcc body)
        {
            MatchManager match = MatchManager.Instance;
            var grab = body.GetComponent<PlayerGrab>();
            BotDifficulty difficulty = match != null ? match.CurrentBotDifficulty : null;
            if (settings == null || grab == null || grab.Settings == null || difficulty == null)
            {
                return null;
            }

            int seed = unchecked(botId * 7919 + Runner.Tick.Raw);
            return new TargetThrowBot(seed, Runner.DeltaTime, grab.Settings, difficulty, settings.BotGravity,
                () => See(body, grab), () => _rules != null ? _rules.HoopPosition : Vector2.zero);
        }

        private BotSnapshot See(PlayerCharacterKcc body, PlayerGrab grab)
        {
            List<Vector2> rivals = Characters()
                .Where(c => c != body)
                .Select(c => Flat(c.transform.position))
                .ToList();
            return new BotSnapshot(Flat(body.transform.position), grab.Action, rivals, settings.ArenaHalfSize);
        }

        private static IEnumerable<PlayerCharacterKcc> Characters()
        {
            return FindObjectsByType<PlayerCharacterKcc>(FindObjectsSortMode.None)
                .Where(c => c.Object != null && c.Object.IsValid && c.PlayerId != 0);
        }
    }
}
