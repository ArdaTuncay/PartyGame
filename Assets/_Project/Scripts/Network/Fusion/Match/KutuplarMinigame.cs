using System.Collections.Generic;
using System.Linq;
using Fusion;
using Kaos.Bots;
using Kaos.Match;
using Kaos.Minigames.Kutuplar;
using Kaos.Network.Grab;
using Kaos.Network.Spike;
using Kaos.Player;
using Kaos.Player.Grab;
using Kaos.UI;
using UnityEngine;

namespace Kaos.Network.Match
{
    /// <summary>
    /// Kutuplar'ın ağ sürümü (F15). Her oyuncunun bir kutbu vardır (artı / eksi); zıt kutuplar birbirini çeker, aynı kutuplar iter ve
    /// kutuplar her fazda karışır. Platformdan düşen elenir, son kalan kazanır (MinigameBase'in varsayılan akışı).
    /// Kutuplar tohum + faz + tur oyuncularından hesaplanır (KutuplarRules): ağda yalnızca tohum gider. Çekme/itme yalnızca host'ta uygulanır.
    /// Kutup, her karakterin başında renkli bir işaretle (artı: turuncu, eksi: camgöbeği) gösterilir; faz değişmeden önce işaret yanıp söner.
    /// </summary>
    public sealed class KutuplarMinigame : MinigameBase
    {
        private static readonly Color PlusColor = new Color(1f, 0.55f, 0.1f);
        private static readonly Color MinusColor = new Color(0.1f, 0.85f, 0.95f);

        [SerializeField] private KutuplarSettings settings;

        [Tooltip("Kutup işaretlerinin malzemesi (ışıksız); her işaret bunun kopyasını kendi renginde kullanır.")]
        [SerializeField] private Material markerMaterial;

        [Networked] private int Seed { get; set; }

        private readonly Dictionary<int, float> _lastForce = new Dictionary<int, float>();
        private readonly Dictionary<int, Transform> _markers = new Dictionary<int, Transform>();
        private Material _plusMaterial;
        private Material _minusMaterial;

        public override void Spawned()
        {
            base.Spawned();
            if (markerMaterial != null)
            {
                _plusMaterial = new Material(markerMaterial) { color = PlusColor };
                _minusMaterial = new Material(markerMaterial) { color = MinusColor };
            }
        }

        protected override void OnBegin(IReadOnlyList<int> participants)
        {
            if (settings == null)
            {
                Debug.LogError("KutuplarMinigame: Inspector'da bağlanmamış alan var.", this);
                return;
            }

            Seed = Random.Range(1, int.MaxValue);

            // Karakteri olmayan oyuncu (ör. sahne yüklenirken koptu) baştan elenmiş sayılır; yoksa tur bitmez.
            var withBody = new HashSet<int>(Characters().Select(c => c.PlayerId));
            foreach (int id in participants.Where(id => !withBody.Contains(id)))
            {
                Eliminate(id);
            }
        }

        /// <summary>Şu anki fazın kutupları (herkeste aynı: tohum, oyun süresi ve tur oyuncuları ağda ortaktır).</summary>
        private Dictionary<int, int> CurrentPolarities()
        {
            MatchManager match = MatchManager.Instance;
            IEnumerable<int> players = match != null ? match.Participants : Enumerable.Empty<int>();
            return KutuplarRules.Polarities(Seed, KutuplarRules.PhaseAt(PlayElapsed, settings.PhaseSeconds), players);
        }

        private bool Active
        {
            get
            {
                MatchManager match = MatchManager.Instance;
                return settings != null && Seed != 0 && match != null && match.State == MatchState.Playing;
            }
        }

        protected override void OnTick()
        {
            if (settings == null || Seed == 0)
            {
                return;
            }

            Dictionary<int, int> poles = CurrentPolarities();
            List<PlayerCharacterKcc> alive = Characters().Where(c => Tracker.IsAlive(c.PlayerId)).ToList();

            List<int> fallen = null;
            var standing = new List<PlayerCharacterKcc>(alive.Count);
            foreach (PlayerCharacterKcc body in alive)
            {
                if (body.transform.position.y < settings.EliminationHeight && Eliminate(body.PlayerId))
                {
                    (fallen ??= new List<int>()).Add(body.PlayerId);
                    Runner.Despawn(body.Object);
                }
                else
                {
                    standing.Add(body);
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

            foreach (PlayerCharacterKcc body in standing)
            {
                ApplyForces(body, standing, poles);
            }
        }

        /// <summary>Yerdeki, tutulmayan/uçmayan karakterin diğerlerinden gelen çekme/itme toplamını aralıklı itişle uygular.</summary>
        private void ApplyForces(PlayerCharacterKcc body, List<PlayerCharacterKcc> all, Dictionary<int, int> poles)
        {
            var grab = body.GetComponent<PlayerGrab>();
            bool free = grab == null || grab.Action == CharacterAction.Normal || grab.Action == CharacterAction.Stunned;
            if (!free || !body.IsGrounded || !poles.TryGetValue(body.PlayerId, out int mine))
            {
                return;
            }

            if (_lastForce.TryGetValue(body.PlayerId, out float last) && Elapsed - last < settings.ForceInterval)
            {
                return;
            }

            Vector2 from = Flat(body.transform.position);
            Vector2 total = Vector2.zero;
            foreach (PlayerCharacterKcc other in all)
            {
                if (other != body && poles.TryGetValue(other.PlayerId, out int theirs))
                {
                    total += KutuplarRules.PairVelocity(from, mine, Flat(other.transform.position), theirs, settings);
                }
            }

            if (total.sqrMagnitude < 0.01f)
            {
                return;
            }

            _lastForce[body.PlayerId] = Elapsed;
            Vector3 velocity = body.Velocity;
            body.ApplyKnockback(new Vector3(velocity.x * 0.5f + total.x, 0f, velocity.z * 0.5f + total.y));
        }

        // ---------------- Görsel ve ipucu (herkes) ----------------

        public override void Render()
        {
            if (!Active || _plusMaterial == null)
            {
                HideMarkers();
                return;
            }

            Dictionary<int, int> poles = CurrentPolarities();
            float phaseTime = PlayElapsed % settings.PhaseSeconds;
            // Hareketi azalt açıksa işaret yanıp sönmez (ışığa duyarlılık, F17.4).
            bool blinkOff = !Kaos.Settings.GameSettings.Current.reduceMotion && phaseTime > settings.PhaseSeconds - 1.2f
                            && Mathf.FloorToInt(Time.time * 8f) % 2 == 0;

            var seen = new HashSet<int>();
            foreach (PlayerCharacterKcc body in Characters())
            {
                if (!poles.TryGetValue(body.PlayerId, out int pole))
                {
                    continue;
                }

                seen.Add(body.PlayerId);
                Transform marker = MarkerFor(body.PlayerId);
                marker.gameObject.SetActive(!blinkOff);
                marker.GetComponent<Renderer>().sharedMaterial = pole == KutuplarRules.Plus ? _plusMaterial : _minusMaterial;
                float bob = Mathf.Sin(Time.time * 4f) * 0.1f;
                marker.position = body.transform.position + Vector3.up * (2.9f + bob);
                // Artı: dönmüş kare (elmas); eksi: yassı çubuk. Şekil renk körlüğü için ek ipucudur.
                marker.rotation = Quaternion.Euler(0f, Time.time * 90f, 0f) * (pole == KutuplarRules.Plus ? Quaternion.Euler(45f, 0f, 45f) : Quaternion.identity);
                marker.localScale = pole == KutuplarRules.Plus ? new Vector3(0.38f, 0.38f, 0.38f) : new Vector3(0.6f, 0.15f, 0.2f);
            }

            foreach (int id in _markers.Keys.Where(id => !seen.Contains(id)).ToList())
            {
                Destroy(_markers[id].gameObject);
                _markers.Remove(id);
            }

            if (Runner != null && poles.TryGetValue(Runner.LocalPlayer.PlayerId, out int mine))
            {
                MinigameHint.Set(MinigameTexts.PoleHint, UiText.Get(mine == KutuplarRules.Plus ? MinigameTexts.PolePlus : MinigameTexts.PoleMinus));
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            base.Despawned(runner, hasState);
            MinigameHint.Clear();
            foreach (Transform marker in _markers.Values)
            {
                if (marker != null)
                {
                    Destroy(marker.gameObject);
                }
            }

            _markers.Clear();
        }

        private Transform MarkerFor(int playerId)
        {
            if (_markers.TryGetValue(playerId, out Transform existing) && existing != null)
            {
                return existing;
            }

            GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            marker.name = "PoleMarker";
            Destroy(marker.GetComponent<Collider>());
            _markers[playerId] = marker.transform;
            return marker.transform;
        }

        private void HideMarkers()
        {
            foreach (Transform marker in _markers.Values)
            {
                if (marker != null)
                {
                    marker.gameObject.SetActive(false);
                }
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
            return new RingBot(seed, Runner.DeltaTime, grab.Settings, difficulty, () => See(body, grab));
        }

        private BotSnapshot See(PlayerCharacterKcc body, PlayerGrab grab)
        {
            List<Vector2> rivals = Characters()
                .Where(c => c != body && Tracker != null && Tracker.IsAlive(c.PlayerId))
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
