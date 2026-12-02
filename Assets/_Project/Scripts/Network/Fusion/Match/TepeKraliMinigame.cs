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
    /// Tepe Kralı (geliştirme paketi 2026-12-02): bölgede tek başına duran saniye toplar; iki kişi varsa bölge çekişmeli, kimse almaz.
    /// Bölge 15 saniyede bir yer değiştirir. Kurallar <see cref="KingHillRules"/>'ta (host); bölge ve puanlar ağ durumunda.
    /// </summary>
    public sealed class TepeKraliMinigame : MinigameBase
    {
        private const int Slots = MatchManager.MaxSlots;

        /// <summary>Elemesiz oyun: duvarın üstünden uçan geri döner.</summary>
        public override bool RespawnsFallen => true;

        [SerializeField] private Vector2[] zoneSpots =
        {
            new Vector2(0f, 0f), new Vector2(6f, 6f), new Vector2(-6f, 6f), new Vector2(6f, -6f), new Vector2(-6f, -6f),
        };

        [SerializeField] private float zoneRadius = 2.6f;
        [SerializeField] private float moveEverySeconds = 15f;
        [SerializeField] private float arenaHalfSize = 11.5f;
        [SerializeField] private float botGravity = 30f;
        [SerializeField] private Material markerMaterial;

        [Networked] private int ZoneIndex { get; set; }
        [Networked] private int Holder { get; set; }
        [Networked] private NetworkBool Contested { get; set; }
        [Networked, Capacity(Slots)] private NetworkArray<float> SlotScore => default;

        private KingHillRules _rules;
        private Transform _zone;
        private int _shownZone = -1;

        protected override void OnBegin(IReadOnlyList<int> participants)
        {
            _rules = new KingHillRules(participants, zoneSpots, zoneRadius, moveEverySeconds, Random.Range(int.MinValue, int.MaxValue));
            Mirror();
        }

        protected override void OnTick()
        {
            if (_rules == null)
            {
                return;
            }

            var inZone = new List<int>();
            foreach (PlayerCharacterKcc body in ArenaMarkers.Characters())
            {
                var grab = body.GetComponent<PlayerGrab>();
                bool standing = grab == null || grab.Action == CharacterAction.Normal || grab.Action == CharacterAction.Holding;
                if (standing && _rules.InZone(ArenaMarkers.Flat(body.transform.position)))
                {
                    inZone.Add(body.PlayerId);
                }
            }

            _rules.Tick(Elapsed, Runner.DeltaTime, inZone);
            Mirror();
        }

        protected override IReadOnlyList<PlayerPlacement> BuildRanking(bool timeUp) => _rules.BuildRanking();

        private void Mirror()
        {
            MatchManager match = MatchManager.Instance;
            ZoneIndex = _rules.ZoneIndex;
            Holder = _rules.Holder;
            Contested = _rules.Contested;
            foreach (int id in _rules.Players)
            {
                int slot = match != null ? match.SlotOf(id) : -1;
                if (slot >= 0 && slot < Slots)
                {
                    SlotScore.Set(slot, _rules.ScoreOf(id));
                }
            }
        }

        private int _heardSeconds = -1;

        public override void Render()
        {
            MatchManager match = MatchManager.Instance;
            if (match == null || Runner == null || match.State == MatchState.Lobby)
            {
                return;
            }

            if (_zone == null || _shownZone != ZoneIndex)
            {
                if (_zone != null)
                {
                    Destroy(_zone.gameObject);
                }

                _shownZone = ZoneIndex;
                Vector2 spot = zoneSpots[Mathf.Clamp(ZoneIndex, 0, zoneSpots.Length - 1)];
                _zone = ArenaMarkers.Disc("KingZone", zoneRadius, new Color(1f, 0.83f, 0.35f), markerMaterial);
                _zone.position = new Vector3(spot.x, 0f, spot.y);
            }

            // Bölge rengi: tutan oyuncunun rengi, çekişmeliyse kırmızı yanıp söner.
            Color tint = Contested ? Color.Lerp(Color.white, new Color(1f, 0.35f, 0.35f), Mathf.PingPong(Time.time * 4f, 1f))
                : Holder != 0 ? ArenaMarkers.ColorOf(Holder) : new Color(1f, 0.83f, 0.35f);
            foreach (Renderer r in _zone.GetComponentsInChildren<Renderer>())
            {
                r.sharedMaterial.color = tint;
                if (r.sharedMaterial.HasProperty("_BaseColor"))
                {
                    r.sharedMaterial.SetColor("_BaseColor", tint);
                }
            }

            if (match.State == MatchState.Playing)
            {
                int slot = match.SlotOf(MatchManager.LocalId);
                if (slot >= 0 && slot < Slots)
                {
                    int seconds = Mathf.FloorToInt(SlotScore[slot]);
                    MinigameHint.Set(MinigameTexts.KingSeconds, seconds);
                    if (seconds > _heardSeconds && _heardSeconds >= 0)
                    {
                        Kaos.Audio.AudioService.Play(Kaos.Audio.SoundId.CountdownTick, 0.35f); // Kral olduğun her saniye hafif tık.
                    }

                    _heardSeconds = seconds;
                }
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            base.Despawned(runner, hasState);
            MinigameHint.Clear();
            if (_zone != null)
            {
                Destroy(_zone.gameObject);
            }
        }

        // ---------------- Bot: bölgeye git, bölgedekini tutup dışarı fırlat ----------------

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
                () => ArenaMarkers.See(body, grab.Action, Rivals(body), arenaHalfSize),
                () => AwayFromZone(body),
                home: () => _rules != null ? _rules.Zone : (Vector2?)null);
        }

        /// <summary>Bot yalnızca bölgedeki ya da bölgeye yakın rakipleri kovalar.</summary>
        private IEnumerable<Vector2> Rivals(PlayerCharacterKcc self)
        {
            if (_rules == null)
            {
                yield break;
            }

            foreach (PlayerCharacterKcc c in ArenaMarkers.Characters())
            {
                Vector2 p = ArenaMarkers.Flat(c.transform.position);
                if (c != self && (p - _rules.Zone).magnitude <= _rules.Radius + 1.5f)
                {
                    yield return p;
                }
            }
        }

        /// <summary>Fırlatma hedefi: bölgenin karşı tarafında, duvara doğru.</summary>
        private Vector2 AwayFromZone(PlayerCharacterKcc body)
        {
            Vector2 zone = _rules != null ? _rules.Zone : Vector2.zero;
            Vector2 dir = zone.sqrMagnitude > 0.1f ? -zone.normalized : ArenaMarkers.Flat(body.transform.forward);
            return zone + dir.normalized * 8f;
        }
    }
}
