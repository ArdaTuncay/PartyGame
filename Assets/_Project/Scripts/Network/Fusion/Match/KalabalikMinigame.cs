using System.Collections.Generic;
using System.Linq;
using Fusion;
using Kaos.Bots;
using Kaos.Match;
using Kaos.Minigames.Kalabalik;
using Kaos.Network.Grab;
using Kaos.Network.Spike;
using Kaos.Player;
using Kaos.UI;
using UnityEngine;

namespace Kaos.Network.Match
{
    /// <summary>
    /// Kalabalık'ın ağ sürümü (F15). Arenada oyuncularla aynı görünen NPC'ler dolaşır; herkes aynı gri malzemede, isim etiketleri kapalı.
    /// Gerçek bir oyuncuyu tutan puan alır, NPC tutan puan kaybeder ve sersemler. NPC'ler oyuncu karakteriyle aynı prefab'dır;
    /// host'ta CrowdBot beyniyle yürür (kimlik 2001+, oyuncu değildir). Süre dolunca en çok puanlı birinci.
    /// Kendi karakterini bulmak için yerel bir işaret çıkar.
    /// </summary>
    public sealed class KalabalikMinigame : MinigameBase
    {
        private const int Slots = MatchManager.MaxSlots;
        private const int FirstNpcId = 2001;

        [SerializeField] private KalabalikSettings settings;

        [Tooltip("NPC prefab'ı: oyuncu karakteriyle aynı (PlayerCharacterKcc).")]
        [SerializeField] private NetworkObject npcPrefab;

        [Tooltip("Tüm karakterlerin ortak gri görünümü.")]
        [SerializeField] private Material uniformMaterial;

        [Tooltip("Kendi karakterinin üstündeki işaretin malzemesi.")]
        [SerializeField] private Material markerMaterial;

        [Networked, Capacity(Slots)] private NetworkArray<int> SlotScore => default;

        private KalabalikRules _rules;
        private readonly HashSet<int> _npcIds = new HashSet<int>();
        private readonly Queue<(PlayerGrab Holder, int HolderId, int VictimId)> _pending = new Queue<(PlayerGrab, int, int)>();
        private Transform _marker;
        private bool _subscribed;

        public override Material UniformLook => uniformMaterial;

        public override bool HidesNameTags => true;

        public override bool IsNpc(int playerId) => _npcIds.Contains(playerId);

        protected override void OnSetup()
        {
            // NPC'ler sahne yüklenince doğar (tanıtım sırasında da kalabalık görünsün); yalnızca host doğurur.
            if (!Object.HasStateAuthority || settings == null || npcPrefab == null)
            {
                return;
            }

            var taken = new List<Vector2>();
            foreach (SpawnPoints points in FindObjectsByType<SpawnPoints>(FindObjectsSortMode.None))
            {
                for (int i = 0; i < points.Count; i++)
                {
                    Vector3 p = points.Get(i).position;
                    taken.Add(new Vector2(p.x, p.z));
                }
            }

            var random = new System.Random(Runner.Tick.Raw);
            float limit = settings.ArenaHalfSize - 1.5f;
            for (int i = 0; i < settings.CrowdSize; i++)
            {
                Vector2 pos = PickFreePosition(random, limit, taken);
                taken.Add(pos);
                int id = FirstNpcId + i;
                _npcIds.Add(id);
                Runner.Spawn(npcPrefab, new Vector3(pos.x, 0.1f, pos.y), Quaternion.Euler(0f, random.Next(360), 0f), PlayerRef.None,
                    (r, spawned) => spawned.GetComponent<PlayerCharacterKcc>().InitIdentity(id, 0));
            }
        }

        private static Vector2 PickFreePosition(System.Random random, float limit, List<Vector2> taken)
        {
            Vector2 best = Vector2.zero;
            float bestDistance = -1f;
            for (int attempt = 0; attempt < 12; attempt++)
            {
                var candidate = new Vector2((float)(random.NextDouble() * 2 - 1) * limit, (float)(random.NextDouble() * 2 - 1) * limit);
                float nearest = taken.Count == 0 ? float.MaxValue : taken.Min(t => Vector2.Distance(t, candidate));
                if (nearest > bestDistance)
                {
                    best = candidate;
                    bestDistance = nearest;
                }
            }

            return best; // En boş görünen nokta.
        }

        protected override void OnBegin(IReadOnlyList<int> participants)
        {
            if (settings == null)
            {
                Debug.LogError("KalabalikMinigame: Inspector'da bağlanmamış alan var.", this);
                return;
            }

            _rules = new KalabalikRules(settings, participants);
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
                // Tutma henüz tamamlanmadan puanlanıp sersemletilmesin: bir sonraki adımda işlenir.
                _pending.Enqueue((holder, holderBody.PlayerId, victimBody.PlayerId));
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
                (PlayerGrab holder, int holderId, int victimId) = _pending.Dequeue();
                bool victimIsNpc = _npcIds.Contains(victimId);
                if (_npcIds.Contains(holderId))
                {
                    continue; // NPC tutmaz (beyni tutmaz); yine de puanlanmaz.
                }

                _rules.OnGrab(holderId, victimId, victimIsRealPlayer: !victimIsNpc);
                if (victimIsNpc && holder != null && holder.Object != null && holder.Object.IsValid)
                {
                    holder.ForceStun();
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

            foreach (int id in _rules.Players)
            {
                int slot = match.SlotOf(id);
                if (slot >= 0 && slot < Slots)
                {
                    SlotScore.Set(slot, _rules.ScoreOf(id));
                }
            }
        }

        // ---------------- Görsel ve ipucu (herkes, yalnızca kendi bilgisi) ----------------

        public override void Render()
        {
            MatchManager match = MatchManager.Instance;
            if (match == null || Runner == null || match.State != Kaos.Match.MatchState.Playing)
            {
                SetMarker(false, Vector3.zero);
                return;
            }

            int localId = Runner.LocalPlayer.PlayerId;
            int slot = match.SlotOf(localId);
            if (slot >= 0 && slot < Slots)
            {
                MinigameHint.Set(MinigameTexts.CrowdScore, SlotScore[slot]);
            }

            PlayerCharacterKcc mine = Characters().FirstOrDefault(c => c.PlayerId == localId);
            SetMarker(mine != null, mine != null ? mine.transform.position : Vector3.zero);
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
            if (_marker != null)
            {
                Destroy(_marker.gameObject);
            }
        }

        private void SetMarker(bool visible, Vector3 position)
        {
            if (!visible)
            {
                if (_marker != null)
                {
                    _marker.gameObject.SetActive(false);
                }

                return;
            }

            if (_marker == null)
            {
                GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
                marker.name = "OwnMarker";
                Destroy(marker.GetComponent<Collider>());
                marker.transform.localScale = new Vector3(0.35f, 0.35f, 0.35f);
                marker.transform.rotation = Quaternion.Euler(45f, 0f, 45f);
                if (markerMaterial != null)
                {
                    marker.GetComponent<Renderer>().sharedMaterial = markerMaterial;
                }

                _marker = marker.transform;
            }

            _marker.gameObject.SetActive(true);
            float bob = Mathf.Sin(Time.time * 4f) * 0.15f;
            _marker.position = position + Vector3.up * (2.9f + bob);
            _marker.Rotate(0f, 120f * Time.deltaTime, 0f, Space.World);
        }

        // ---------------- Beyinler ----------------

        public override ICharacterInputSource CreateNpcBrain(int npcId, PlayerCharacterKcc body)
        {
            if (settings == null)
            {
                return null;
            }

            int seed = unchecked(npcId * 7919 + Runner.Tick.Raw);
            return new CrowdBot(seed, Runner.DeltaTime, settings.ArenaHalfSize, hunts: false, difficulty: null,
                settings.PauseSeconds, settings.JumpChancePerSecond, () => See(body));
        }

        public override ICharacterInputSource CreateBotBrain(int botId, PlayerCharacterKcc body)
        {
            MatchManager match = MatchManager.Instance;
            BotDifficulty difficulty = match != null ? match.CurrentBotDifficulty : null;
            if (settings == null || difficulty == null)
            {
                return null;
            }

            int seed = unchecked(botId * 7919 + Runner.Tick.Raw);
            return new CrowdBot(seed, Runner.DeltaTime, settings.ArenaHalfSize, hunts: true, difficulty,
                settings.PauseSeconds, settings.JumpChancePerSecond, () => See(body));
        }

        /// <summary>Beyinlerin gördüğü dünya: kendisi ve herkes (gerçek/NPC ayrımı yok, tıpkı insan gibi).</summary>
        private BotSnapshot See(PlayerCharacterKcc body)
        {
            var grab = body.GetComponent<PlayerGrab>();
            List<Vector2> others = Characters()
                .Where(c => c != body)
                .Select(c => Flat(c.transform.position))
                .ToList();
            return new BotSnapshot(Flat(body.transform.position), grab != null ? grab.Action : Kaos.Player.Grab.CharacterAction.Normal,
                others, settings.ArenaHalfSize);
        }

        private static IEnumerable<PlayerCharacterKcc> Characters()
        {
            return FindObjectsByType<PlayerCharacterKcc>(FindObjectsSortMode.None)
                .Where(c => c.Object != null && c.Object.IsValid && c.PlayerId != 0);
        }
    }
}
