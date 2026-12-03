using System.Collections.Generic;
using System.Linq;
using Fusion;
using Kaos.Bots;
using Kaos.Match;
using Kaos.Minigames.KaraDelik;
using Kaos.Network.Grab;
using Kaos.Network.Spike;
using Kaos.Player;
using Kaos.Player.Grab;
using UnityEngine;

namespace Kaos.Network.Match
{
    /// <summary>
    /// Kara Delik'in ağ sürümü (F15). Sabit yuvarlak platformda dolaşan ve büyüyen bir kara delik vardır; çekim alanındaki karakterler
    /// deliğe doğru çekilir, deliğin içine girenler yutulur (elenir). Son kalan kazanır (MinigameBase'in varsayılan akışı).
    /// Deliğin yeri ve büyüklüğü yalnızca oyun süresinden hesaplanır (KaraDelikRules): ağda ek durum gitmez, herkes aynısını görür.
    /// Çekim ve yutma yalnızca host'ta uygulanır.
    /// </summary>
    public sealed class KaraDelikMinigame : MinigameBase
    {
        private const int RingPieces = 28;

        [SerializeField] private KaraDelikSettings settings;

        [Tooltip("Delik görselinin malzemesi (ışıksız); disk siyaha, çekim halkası mora boyanır.")]
        [SerializeField] private Material holeMaterial;

        private readonly Dictionary<int, float> _lastPull = new Dictionary<int, float>();
        private Transform _hole;
        private Transform _disc;
        private Transform _ring;

        private float Duration => TimeLimit;

        private Vector2 HoleCenter => KaraDelikRules.HolePosition(PlayElapsed, settings);

        private float HoleRadius => KaraDelikRules.HoleRadius(PlayElapsed, Duration, settings);

        protected override void OnBegin(IReadOnlyList<int> participants)
        {
            if (settings == null)
            {
                Debug.LogError("KaraDelikMinigame: Inspector'da bağlanmamış alan var.", this);
                return;
            }

            // Karakteri olmayan oyuncu (ör. sahne yüklenirken koptu) baştan elenmiş sayılır; yoksa tur bitmez.
            var withBody = new HashSet<int>(Characters().Select(c => c.PlayerId));
            foreach (int id in participants.Where(id => !withBody.Contains(id)))
            {
                Eliminate(id);
            }
        }

        private const float OpeningSeconds = 3f;

        /// <summary>Delik açılırken (ilk saniyeler) ve biraz sonrasına kadar botlar kimseyi tutmaz.</summary>
        public override float BotGrabDelaySeconds => OpeningSeconds + 7f; // Geliştirme paketi: botlar tur 9 sn sürdüğü için daha geç tutar.

        protected override void OnTick()
        {
            if (settings == null)
            {
                return;
            }

            // Açılış süresi (denge, 2026-12-01): ilk saniyelerde delik kimseyi yutmaz ve çekmez; oyuncular yerleşsin,
            // doğar doğmaz deliğe atılıp tur 2 saniyede bitmesin.
            bool opening = Elapsed < OpeningSeconds;
            Vector2 center = HoleCenter;
            float radius = HoleRadius;
            List<int> fallen = null;
            foreach (PlayerCharacterKcc body in Characters().Where(c => Tracker.IsAlive(c.PlayerId)).ToList())
            {
                Vector2 position = Flat(body.transform.position);
                bool swallowed = !opening && KaraDelikRules.IsSwallowed(position, center, radius, settings);
                if ((swallowed || body.transform.position.y < settings.EliminationHeight) && Eliminate(body.PlayerId))
                {
                    (fallen ??= new List<int>()).Add(body.PlayerId);
                    Runner.Despawn(body.Object);
                    continue;
                }

                if (!opening)
                {
                    ApplyPull(body, position, center, radius);
                }
            }

            // Aynı adımda elenenler aynı sırayı paylaşır: ayakta kalanların hemen arkası.
            if (fallen != null)
            {
                int place = Tracker.Alive.Count + 1;
                foreach (int id in fallen)
                {
                    AnnounceElimination(id, place);
                }
            }
        }

        /// <summary>Çekim alanındaki, tutulmayan/uçmayan karakteri aralıklı itişlerle deliğe doğru çeker.</summary>
        private void ApplyPull(PlayerCharacterKcc body, Vector2 position, Vector2 center, float radius)
        {
            Vector2 pull = KaraDelikRules.PullVelocity(position, center, radius, settings);
            if (pull == Vector2.zero)
            {
                return;
            }

            var grab = body.GetComponent<PlayerGrab>();
            bool free = grab == null || grab.Action == CharacterAction.Normal || grab.Action == CharacterAction.Stunned;
            if (!free || !body.IsGrounded)
            {
                return;
            }

            if (_lastPull.TryGetValue(body.PlayerId, out float last) && Elapsed - last < settings.PullInterval)
            {
                return;
            }

            _lastPull[body.PlayerId] = Elapsed;
            Vector3 velocity = body.Velocity;
            // Oyuncunun kendi hızına çekim eklenir: tam kilitlenmez, deliğe karşı koşabilir.
            body.ApplyKnockback(new Vector3(velocity.x * 0.5f + pull.x, 0f, velocity.z * 0.5f + pull.y));
        }

        // ---------------- Görsel (herkes) ----------------

        public override void Render()
        {
            MatchManager match = MatchManager.Instance;
            if (settings == null || holeMaterial == null || match == null || Runner == null || match.State == MatchState.Lobby)
            {
                if (_hole != null)
                {
                    _hole.gameObject.SetActive(false);
                }

                return;
            }

            EnsureHole();
            _hole.gameObject.SetActive(true);
            Vector2 center = HoleCenter;
            float radius = HoleRadius;
            _hole.position = new Vector3(center.x, 0f, center.y);
            _disc.localScale = new Vector3(radius * 2f, 0.01f, radius * 2f);

            // Çekim halkası: sınırı gösterir, hafifçe nabız atar ve döner.
            float pulse = 1f + 0.04f * Mathf.Sin(Time.time * 5f);
            _ring.localScale = new Vector3(pulse, 1f, pulse);
            _ring.localRotation = Quaternion.Euler(0f, Time.time * 30f, 0f);
            float ringRadius = radius + settings.PullRange;
            for (int i = 0; i < _ring.childCount; i++)
            {
                float angle = i * Mathf.PI * 2f / RingPieces;
                _ring.GetChild(i).localPosition = new Vector3(Mathf.Cos(angle) * ringRadius, 0.05f, Mathf.Sin(angle) * ringRadius);
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            base.Despawned(runner, hasState);
            if (_hole != null)
            {
                Destroy(_hole.gameObject);
            }
        }

        /// <summary>Kara disk ve çekim halkası (yalnızca yerel görünür; ağ nesnesi değil).</summary>
        private void EnsureHole()
        {
            if (_hole != null)
            {
                return;
            }

            _hole = new GameObject("BlackHole").transform;

            GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.name = "Disc";
            Destroy(disc.GetComponent<Collider>());
            disc.transform.SetParent(_hole, false);
            disc.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            disc.GetComponent<Renderer>().sharedMaterial = Tinted(new Color(0.02f, 0.0f, 0.05f));
            _disc = disc.transform;

            _ring = new GameObject("PullRing").transform;
            _ring.SetParent(_hole, false);
            Material purple = Tinted(new Color(0.55f, 0.2f, 0.9f));
            for (int i = 0; i < RingPieces; i++)
            {
                GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
                piece.name = "Mark";
                Destroy(piece.GetComponent<Collider>());
                piece.transform.SetParent(_ring, false);
                piece.transform.localScale = new Vector3(0.18f, 0.04f, 0.5f);
                piece.transform.localRotation = Quaternion.Euler(0f, -i * 360f / RingPieces, 0f);
                piece.GetComponent<Renderer>().sharedMaterial = purple;
            }
        }

        private Material Tinted(Color color) => new Material(holeMaterial) { color = color };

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
            // Rakibi tutup deliğe fırlatır; delik ve çekim alanından kaçar; platform kenarından döner.
            return new TargetThrowBot(seed, Runner.DeltaTime, grab.Settings, difficulty, 30f, () => See(body, grab), () => HoleCenter,
                () =>
                {
                    Vector2 c = HoleCenter;
                    return new Vector3(c.x, c.y, HoleRadius + settings.PullRange * 0.6f);
                },
                settings.PlatformRadius);
        }

        private BotSnapshot See(PlayerCharacterKcc body, PlayerGrab grab)
        {
            // Botlar henüz tutamıyorken rakibi görmesin: yoksa yanına gidip tutma izni gelene kadar yüz yüze dikiliyorlardı (2026-12-04);
            // bu sürede delikten uzak durup dolaşırlar.
            bool mayGrab = PlayElapsed >= BotGrabDelaySeconds;
            List<Vector2> rivals = Characters()
                .Where(c => mayGrab && c != body && Tracker != null && Tracker.IsAlive(c.PlayerId))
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
