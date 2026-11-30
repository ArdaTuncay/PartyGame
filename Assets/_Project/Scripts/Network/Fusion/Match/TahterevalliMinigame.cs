using System.Collections.Generic;
using System.Linq;
using Fusion;
using Kaos.Bots;
using Kaos.Match;
using Kaos.Minigames.Tahterevalli;
using Kaos.Network.Grab;
using Kaos.Network.Spike;
using Kaos.Player;
using Kaos.Player.Grab;
using UnityEngine;

namespace Kaos.Network.Match
{
    /// <summary>
    /// Tahterevalli'nin ağ sürümü (F15). Sabit yuvarlak platform, ayakta kalanların ağırlık merkezine doğru eğilir ve herkesi o yöne
    /// kaydırır: kalabalık tek tarafta toplanırsa hepsi kenara kayar. Eğim ilerledikçe artar. Platformdan düşen elenir, son kalan kazanır
    /// (MinigameBase'in varsayılan akışı). Eğim konumlardan hesaplanır (TahterevalliRules); kayma yalnızca host'ta uygulanır.
    /// Platformun çarpışması düz kalır (KCC dönen zeminde sorun çıkarır); eğim ortada bir okla gösterilir.
    /// </summary>
    public sealed class TahterevalliMinigame : MinigameBase
    {
        [SerializeField] private TahterevalliSettings settings;

        [Tooltip("Eğim okunun malzemesi (ışıksız); rengi eğimin şiddetine göre beyazdan kırmızıya gider.")]
        [SerializeField] private Material arrowMaterial;

        private readonly Dictionary<int, float> _lastSlide = new Dictionary<int, float>();
        private Transform _arrow;
        private Transform _shaft;
        private Transform _head;
        private Material _arrowInstance;

        private float Duration => Definition != null ? Definition.TimeLimitSeconds : 0f;

        protected override void OnBegin(IReadOnlyList<int> participants)
        {
            if (settings == null)
            {
                Debug.LogError("TahterevalliMinigame: Inspector'da bağlanmamış alan var.", this);
                return;
            }

            // Karakteri olmayan oyuncu (ör. sahne yüklenirken koptu) baştan elenmiş sayılır; yoksa tur bitmez.
            var withBody = new HashSet<int>(Characters().Select(c => c.PlayerId));
            foreach (int id in participants.Where(id => !withBody.Contains(id)))
            {
                Eliminate(id);
            }
        }

        private Vector2 CurrentTilt(IEnumerable<PlayerCharacterKcc> bodies)
        {
            List<Vector2> positions = bodies.Select(c => Flat(c.transform.position)).ToList();
            return TahterevalliRules.Tilt(positions, TahterevalliRules.Gain(PlayElapsed, Duration, settings), settings);
        }

        protected override void OnTick()
        {
            if (settings == null)
            {
                return;
            }

            List<PlayerCharacterKcc> alive = Characters().Where(c => Tracker.IsAlive(c.PlayerId)).ToList();
            Vector2 tilt = CurrentTilt(alive);
            Vector2 slide = TahterevalliRules.SlideVelocity(tilt, settings);

            List<int> fallen = null;
            foreach (PlayerCharacterKcc body in alive)
            {
                if (body.transform.position.y < settings.EliminationHeight && Eliminate(body.PlayerId))
                {
                    (fallen ??= new List<int>()).Add(body.PlayerId);
                    Runner.Despawn(body.Object);
                    continue;
                }

                ApplySlide(body, slide);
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
        }

        /// <summary>Yerdeki, tutulmayan/uçmayan karakteri aralıklı itişlerle eğim yönüne kaydırır.</summary>
        private void ApplySlide(PlayerCharacterKcc body, Vector2 slide)
        {
            if (slide.sqrMagnitude < 0.01f)
            {
                return;
            }

            var grab = body.GetComponent<PlayerGrab>();
            bool free = grab == null || grab.Action == CharacterAction.Normal || grab.Action == CharacterAction.Stunned;
            if (!free || !body.IsGrounded)
            {
                return;
            }

            if (_lastSlide.TryGetValue(body.PlayerId, out float last) && Elapsed - last < settings.SlideInterval)
            {
                return;
            }

            _lastSlide[body.PlayerId] = Elapsed;
            Vector3 velocity = body.Velocity;
            // Oyuncunun kendi hızının bir kısmı korunur: eğime karşı koşabilir.
            body.ApplyKnockback(new Vector3(velocity.x * 0.5f + slide.x, 0f, velocity.z * 0.5f + slide.y));
        }

        // ---------------- Görsel (herkes) ----------------

        public override void Render()
        {
            MatchManager match = MatchManager.Instance;
            if (settings == null || arrowMaterial == null || match == null || Runner == null || match.State != MatchState.Playing)
            {
                if (_arrow != null)
                {
                    _arrow.gameObject.SetActive(false);
                }

                return;
            }

            Vector2 tilt = CurrentTilt(Characters());
            if (tilt.magnitude < 0.05f)
            {
                if (_arrow != null)
                {
                    _arrow.gameObject.SetActive(false);
                }

                return;
            }

            EnsureArrow();
            _arrow.gameObject.SetActive(true);
            float amount = Mathf.Clamp01(tilt.magnitude / 2f);
            float length = Mathf.Lerp(1.2f, settings.PlatformRadius * 0.7f, amount);
            _arrow.rotation = Quaternion.LookRotation(new Vector3(tilt.x, 0f, tilt.y), Vector3.up);
            _shaft.localScale = new Vector3(0.4f, 0.04f, length);
            _shaft.localPosition = new Vector3(0f, 0f, length / 2f);
            _head.localPosition = new Vector3(0f, 0f, length);
            _arrowInstance.color = Color.Lerp(Color.white, new Color(1f, 0.2f, 0.15f), amount);
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            base.Despawned(runner, hasState);
            if (_arrow != null)
            {
                Destroy(_arrow.gameObject);
            }
        }

        /// <summary>Platformun ortasında eğim yönünü gösteren ok (yalnızca yerel görünür; ağ nesnesi değil).</summary>
        private void EnsureArrow()
        {
            if (_arrow != null)
            {
                return;
            }

            _arrowInstance = new Material(arrowMaterial);
            _arrow = new GameObject("TiltArrow").transform;
            _arrow.position = new Vector3(0f, 0.06f, 0f);

            _shaft = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
            _shaft.name = "Shaft";
            _head = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
            _head.name = "Head";
            _head.localScale = new Vector3(0.9f, 0.04f, 0.9f);
            foreach (Transform part in new[] { _shaft, _head })
            {
                Destroy(part.GetComponent<Collider>());
                part.SetParent(_arrow, false);
                part.GetComponent<Renderer>().sharedMaterial = _arrowInstance;
            }

            _head.localRotation = Quaternion.Euler(0f, 45f, 0f); // Baş: dönmüş kare, ucu eğim yönünde.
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

            // İtiş Ringi botu merkeze yakın durur: ağırlık merkezini dengeler, kayma riskini azaltır.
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
