using System.Collections.Generic;
using System.Linq;
using Fusion;
using Kaos.Bots;
using Kaos.Match;
using Kaos.Minigames.GizliAv;
using Kaos.Network.Grab;
using Kaos.Network.Spike;
using Kaos.Player;
using Kaos.UI;
using UnityEngine;

namespace Kaos.Network.Match
{
    /// <summary>
    /// Gizli Av'ın ağ sürümü (F15). Sabit yuvarlak platform; her oyuncunun gizli bir hedefi vardır, hedef düşerse (kim düşürürse
    /// düşürsün) avcı puan alır. Kurallar GizliAvRules'tadır (host'ta). Her koltuğun hedefi ve puanı ağ dizisinde durur;
    /// her bilgisayar yalnızca kendi oyuncusunun hedefini okur ve üstünde bir işaret gösterir.
    /// Not: hedef bilgisi ağ dizisinde herkese gider (değiştirilmiş istemci okuyabilir). Arkadaş oyunu için kabul edildi;
    /// ileride yalnızca sahibine özel mesaja çevrilebilir.
    /// </summary>
    public sealed class GizliAvMinigame : MinigameBase
    {
        private const int Slots = MatchManager.MaxSlots;

        [SerializeField] private GizliAvSettings settings;

        [Tooltip("Hedef işaretinin malzemesi (parlak sarı, ışıksız).")]
        [SerializeField] private Material markerMaterial;

        [Networked, Capacity(Slots)] private NetworkArray<int> SlotTarget => default;
        [Networked, Capacity(Slots)] private NetworkArray<int> SlotScore => default;

        private GizliAvRules _rules;
        private Transform _marker;

        protected override void OnBegin(IReadOnlyList<int> participants)
        {
            if (settings == null)
            {
                Debug.LogError("GizliAvMinigame: Inspector'da bağlanmamış alan var.", this);
                return;
            }

            _rules = new GizliAvRules(settings, participants, Random.Range(int.MinValue, int.MaxValue));

            // Karakteri olmayan oyuncu (ör. sahne yüklenirken koptu) baştan elenmiş sayılır; yoksa tur bitmez.
            var withBody = new HashSet<int>(Characters().Select(c => c.PlayerId));
            foreach (int id in participants.Where(id => !withBody.Contains(id)))
            {
                Eliminate(id);
                _rules.Eliminate(id, Runner.Tick.Raw);
            }

            Mirror();
        }

        protected override void OnTick()
        {
            if (_rules == null)
            {
                return;
            }

            int tick = Runner.Tick.Raw;
            List<int> fallen = null;
            foreach (PlayerCharacterKcc body in Characters().ToList())
            {
                int id = body.PlayerId;
                if (!Tracker.IsAlive(id) || body.transform.position.y >= settings.EliminationHeight)
                {
                    continue;
                }

                if (Eliminate(id))
                {
                    _rules.Eliminate(id, tick);
                    (fallen ??= new List<int>()).Add(id);
                    Runner.Despawn(body.Object);
                }
            }

            // Aynı adımda düşenler aynı sırayı paylaşır: ayakta kalanların hemen arkası.
            if (fallen != null)
            {
                int place = Tracker.Alive.Count + 1;
                foreach (int id in fallen)
                {
                    AnnounceElimination(id, place);
                }
            }

            Mirror();
        }

        /// <summary>Süre dolunca ya da tek kişi kalınca: ayakta kalanlara bonus ver, puana göre sırala.</summary>
        protected override IReadOnlyList<PlayerPlacement> BuildRanking(bool timeUp)
        {
            _rules.AwardSurvivors();
            Mirror();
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
                    SlotTarget.Set(slot, Mathf.Max(0, _rules.TargetOf(id)));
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

            int slot = match.SlotOf(Runner.LocalPlayer.PlayerId);
            if (slot < 0 || slot >= Slots)
            {
                SetMarker(false, Vector3.zero);
                return;
            }

            int target = SlotTarget[slot];
            int score = SlotScore[slot];
            if (target <= 0)
            {
                MinigameHint.Set(MinigameTexts.SecretHuntNoTarget, score);
                SetMarker(false, Vector3.zero);
                return;
            }

            MinigameHint.Set(MinigameTexts.SecretHuntTarget, UiText.PlayerName(target), score);
            PlayerCharacterKcc body = Characters().FirstOrDefault(c => c.PlayerId == target);
            SetMarker(body != null, body != null ? body.transform.position : Vector3.zero);
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            base.Despawned(runner, hasState);
            MinigameHint.Clear();
            if (_marker != null)
            {
                Destroy(_marker.gameObject);
            }
        }

        private void SetMarker(bool visible, Vector3 targetPosition)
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
                _marker = CreateMarker();
            }

            _marker.gameObject.SetActive(true);
            float bob = Mathf.Sin(Time.time * 4f) * 0.15f;
            _marker.position = targetPosition + Vector3.up * (2.9f + bob);
            _marker.Rotate(0f, 120f * Time.deltaTime, 0f, Space.World);
        }

        /// <summary>Hedefin başının üstünde dönen küçük sarı elmas (yalnızca yerel görünür; ağ nesnesi değil).</summary>
        private Transform CreateMarker()
        {
            GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            marker.name = "HuntMarker";
            Destroy(marker.GetComponent<Collider>());
            marker.transform.localScale = new Vector3(0.35f, 0.35f, 0.35f);
            marker.transform.rotation = Quaternion.Euler(45f, 0f, 45f);
            if (markerMaterial != null)
            {
                marker.GetComponent<Renderer>().sharedMaterial = markerMaterial;
            }

            return marker.transform;
        }

        // ---------------- Bot ----------------

        public override ICharacterInputSource CreateBotBrain(int botId, PlayerCharacterKcc body)
        {
            MatchManager match = MatchManager.Instance;
            var grab = body.GetComponent<PlayerGrab>();
            BotDifficulty difficulty = match != null ? match.CurrentBotDifficulty : null;
            if (settings == null || _rules == null || grab == null || grab.Settings == null || difficulty == null)
            {
                return null;
            }

            int seed = unchecked(botId * 7919 + Runner.Tick.Raw);
            return new RingBot(seed, Runner.DeltaTime, grab.Settings, difficulty, () => See(body, grab));
        }

        /// <summary>
        /// Botun gördüğü dünya: yalnızca kendi hedefi "rakip" sayılır, bot onu kenara itmeye çalışır.
        /// Hedefi kalmadıysa ayaktaki herkes rakiptir.
        /// </summary>
        private BotSnapshot See(PlayerCharacterKcc body, PlayerGrab grab)
        {
            int target = _rules.TargetOf(body.PlayerId);
            List<Vector2> rivals = Characters()
                .Where(c => c != body && _rules.IsAlive(c.PlayerId) && (target < 0 || c.PlayerId == target))
                .Select(c => Flat(c.transform.position))
                .ToList();
            return new BotSnapshot(Flat(body.transform.position), grab.Action, rivals, settings.PlatformRadius);
        }

        private static IEnumerable<PlayerCharacterKcc> Characters()
        {
            return FindObjectsByType<PlayerCharacterKcc>(FindObjectsSortMode.None)
                .Where(c => c.Object != null && c.Object.IsValid && c.PlayerId != 0);
        }
    }
}
