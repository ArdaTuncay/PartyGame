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
    /// Paket Teslimatı (geliştirme paketi 2026-12-02): ortada beliren paketleri kapıp kendi üssüne (kendi kenarındaki daire) getir. Paket
    /// hangi üsse girerse o üssün sahibi puan alır; taşıyanı tutarsan paket düşer, kapıp kaçabilirsin. Teslim edilen paket ortada yeniden belirir.
    /// Kurallar <see cref="DeliveryRules"/>'ta (host).
    /// </summary>
    public sealed class PaketTeslimatMinigame : MinigameBase
    {
        private const int Slots = MatchManager.MaxSlots;

        /// <summary>Elemesiz oyun: duvarın üstünden uçan geri döner.</summary>
        public override bool RespawnsFallen => true;

        [Tooltip("Paket (tutulabilir ağ nesnesi).")]
        [SerializeField] private NetworkPrefabRef packagePrefab;
        [SerializeField] private int packageCount = 3;
        [SerializeField] private float baseRadius = 2.4f;
        [SerializeField] private float baseDistance = 9.5f;
        [SerializeField] private float arenaHalfSize = 11.5f;
        [SerializeField] private float botGravity = 30f;
        [SerializeField] private Material markerMaterial;

        [Networked, Capacity(Slots)] private NetworkArray<int> SlotDelivered => default;
        [Networked, Capacity(Slots)] private NetworkArray<int> BaseOwner => default;

        private DeliveryRules _rules;
        private readonly List<NetworkObject> _packages = new List<NetworkObject>();
        private readonly List<Transform> _markers = new List<Transform>();

        /// <summary>Üs merkezleri, doğma noktalarıyla aynı sıra (güney, doğu, kuzey, batı).</summary>
        private Vector2 BaseCenter(int index)
        {
            switch (index)
            {
                case 0: return new Vector2(0f, -baseDistance);
                case 1: return new Vector2(baseDistance, 0f);
                case 2: return new Vector2(0f, baseDistance);
                default: return new Vector2(-baseDistance, 0f);
            }
        }

        private Vector3 RandomCenterSpot() => new Vector3(Random.Range(-2.5f, 2.5f), 1.2f, Random.Range(-2.5f, 2.5f));

        protected override void OnBegin(IReadOnlyList<int> participants)
        {
            MatchManager match = MatchManager.Instance;
            foreach (int id in participants)
            {
                int slot = match != null ? match.SlotOf(id) : -1;
                if (slot >= 0 && slot < Slots)
                {
                    BaseOwner.Set(slot, id);
                }
            }

            _rules = new DeliveryRules(participants);
            if (packagePrefab.IsValid)
            {
                for (int i = 0; i < packageCount; i++)
                {
                    _packages.Add(Runner.Spawn(packagePrefab, RandomCenterSpot(), Quaternion.identity));
                }
            }

            Mirror();
        }

        protected override void OnTick()
        {
            if (_rules == null)
            {
                return;
            }

            foreach (NetworkObject package in _packages)
            {
                if (package == null || !package.TryGetComponent(out GrabbableProp prop) || prop.IsHeld)
                {
                    continue;
                }

                Vector2 p = ArenaMarkers.Flat(package.transform.position);
                for (int b = 0; b < Slots; b++)
                {
                    if (BaseOwner[b] != 0 && (p - BaseCenter(b)).magnitude <= baseRadius)
                    {
                        _rules.OnDelivered(BaseOwner[b]);
                        prop.ResetTo(RandomCenterSpot());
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
                    SlotDelivered.Set(slot, _rules.DeliveredBy(id));
                }
            }
        }

        private int _heardDelivered = -1;

        public override void Render()
        {
            MatchManager match = MatchManager.Instance;
            if (match == null || Runner == null || match.State == MatchState.Lobby)
            {
                return;
            }

            if (_markers.Count == 0)
            {
                for (int b = 0; b < Slots; b++)
                {
                    if (BaseOwner[b] == 0)
                    {
                        continue;
                    }

                    Transform marker = ArenaMarkers.Disc("Base" + b, baseRadius, ArenaMarkers.ColorOf(BaseOwner[b]), markerMaterial);
                    Vector2 c = BaseCenter(b);
                    marker.position = new Vector3(c.x, 0f, c.y);
                    _markers.Add(marker);
                }
            }

            if (match.State == MatchState.Playing)
            {
                int slot = match.SlotOf(MatchManager.LocalId);
                if (slot >= 0 && slot < Slots)
                {
                    MinigameHint.Set(MinigameTexts.DeliveryCount, SlotDelivered[slot]);
                    if (SlotDelivered[slot] > _heardDelivered && _heardDelivered >= 0)
                    {
                        Kaos.Audio.AudioService.Play(Kaos.Audio.SoundId.Delivery);
                    }

                    _heardDelivered = SlotDelivered[slot];
                }
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            base.Despawned(runner, hasState);
            if (runner != null && runner.IsServer)
            {
                foreach (NetworkObject package in _packages)
                {
                    if (package != null)
                    {
                        runner.Despawn(package);
                    }
                }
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

        // ---------------- Bot: en yakın serbest paketi (ya da paket taşıyan rakibi) kap, kendi üssüne at ----------------

        public override ICharacterInputSource CreateBotBrain(int botId, PlayerCharacterKcc body)
        {
            MatchManager match = MatchManager.Instance;
            var grab = body.GetComponent<PlayerGrab>();
            BotDifficulty difficulty = match != null ? match.CurrentBotDifficulty : null;
            if (grab == null || grab.Settings == null || difficulty == null)
            {
                return null;
            }

            int slot = match.SlotOf(botId);
            int seed = unchecked(botId * 7919 + Runner.Tick.Raw);
            return new TargetThrowBot(seed, Runner.DeltaTime, grab.Settings, difficulty, botGravity,
                () => ArenaMarkers.See(body, grab.Action, Targets(body), arenaHalfSize),
                () => BaseCenter(Mathf.Clamp(slot, 0, Slots - 1)),
                home: () => Vector2.zero);
        }

        private IEnumerable<Vector2> Targets(PlayerCharacterKcc self)
        {
            foreach (NetworkObject package in _packages)
            {
                if (package == null || !package.TryGetComponent(out GrabbableProp prop))
                {
                    continue;
                }

                if (!prop.IsHeld || prop.HolderId != self.PlayerId)
                {
                    yield return ArenaMarkers.Flat(package.transform.position);
                }
            }
        }
    }
}
