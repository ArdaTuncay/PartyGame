using System.Collections.Generic;
using System.Linq;
using Fusion;
using Kaos.Bots;
using Kaos.Match;
using Kaos.Minigames.KaosZemini;
using Kaos.Network.Grab;
using Kaos.Network.Spike;
using Kaos.Player;
using Kaos.Player.Grab;
using Kaos.UI;
using UnityEngine;

namespace Kaos.Network.Match
{
    /// <summary>
    /// Kaos Zemini'nin ağ sürümü (F15). Sabit yuvarlak platform dört bölgeye ayrılır; her bölgenin bir etkisi vardır (hızlı, çamur,
    /// zıplatan, kayan bant) ve etkiler her fazda karışır. Platformdan düşen elenir, son kalan kazanır (MinigameBase'in varsayılan akışı).
    /// Etkiler tohum + faz numarasından hesaplanır (KaosZeminiRules): ağda yalnızca tohum gider, herkes aynı bölgeleri görür.
    /// Hız çarpanı herkeste aynı hesaplanır; zıplatma ve itme yalnızca host'ta uygulanır.
    /// </summary>
    public sealed class KaosZeminiMinigame : MinigameBase
    {
        private const int ArcSegments = 12;

        [SerializeField] private KaosZeminiSettings settings;

        [Tooltip("Bölge kaplamalarının malzemesi (ışıksız); her bölge bunun kopyasını kendi renginde kullanır.")]
        [SerializeField] private Material zoneMaterial;

        [Networked] private int Seed { get; set; }

        private readonly Dictionary<int, float> _lastEffectTime = new Dictionary<int, float>();
        private readonly List<PlayerCharacterKcc> _characterCache = new List<PlayerCharacterKcc>();
        private int _cacheFrame = -1;
        private Material[] _zoneMaterials;
        private Transform _zonesRoot;

        public static Color ColorOf(FloorEffect effect)
        {
            switch (effect)
            {
                case FloorEffect.Fast: return new Color(0.3f, 0.85f, 0.4f);
                case FloorEffect.Mud: return new Color(0.55f, 0.38f, 0.2f);
                case FloorEffect.Bounce: return new Color(0.95f, 0.4f, 0.8f);
                default: return new Color(1f, 0.6f, 0.15f);
            }
        }

        public static string TextKeyOf(FloorEffect effect)
        {
            switch (effect)
            {
                case FloorEffect.Fast: return MinigameTexts.FloorFast;
                case FloorEffect.Mud: return MinigameTexts.FloorMud;
                case FloorEffect.Bounce: return MinigameTexts.FloorBounce;
                default: return MinigameTexts.FloorConveyor;
            }
        }

        protected override void OnBegin(IReadOnlyList<int> participants)
        {
            if (settings == null)
            {
                Debug.LogError("KaosZeminiMinigame: Inspector'da bağlanmamış alan var.", this);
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

        /// <summary>Şu anki fazın bölge etkileri (herkeste aynı: tohum + oyun süresi ağda ortaktır).</summary>
        private FloorEffect[] CurrentEffects()
        {
            return KaosZeminiRules.EffectsFor(Seed, KaosZeminiRules.PhaseAt(PlayElapsed, settings.PhaseSeconds));
        }

        private bool EffectsActive
        {
            get
            {
                MatchManager match = MatchManager.Instance;
                return settings != null && Seed != 0 && match != null && match.State == MatchState.Playing;
            }
        }

        public override float SpeedMultiplier(int playerId)
        {
            if (!EffectsActive)
            {
                return 1f;
            }

            PlayerCharacterKcc body = CachedCharacters().FirstOrDefault(c => c.PlayerId == playerId);
            return body == null
                ? 1f
                : KaosZeminiRules.SpeedMultiplier(KaosZeminiRules.EffectAt(CurrentEffects(), Flat(body.transform.position)), settings);
        }

        protected override void OnTick()
        {
            if (settings == null || Seed == 0)
            {
                return;
            }

            FloorEffect[] effects = CurrentEffects();
            List<PlayerCharacterKcc> bodies = Characters().Where(c => Tracker.IsAlive(c.PlayerId)).ToList();

            // Düşme. Bu adımda kaldırılan karakterin bilgisine bir daha dokunulmaz (kaldırılmış ağ nesnesi okunamaz).
            List<int> fallen = null;
            foreach (PlayerCharacterKcc body in bodies)
            {
                if (body.transform.position.y < settings.EliminationHeight && Eliminate(body.PlayerId))
                {
                    (fallen ??= new List<int>()).Add(body.PlayerId);
                    Runner.Despawn(body.Object);
                    continue;
                }

                ApplyEffect(body, KaosZeminiRules.EffectAt(effects, Flat(body.transform.position)));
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

        /// <summary>Zıplatan ve kayan bant bölgelerinde, yerdeki (tutulmayan, uçmayan) karakteri fırlatır ya da iter.</summary>
        private void ApplyEffect(PlayerCharacterKcc body, FloorEffect effect)
        {
            if (effect != FloorEffect.Bounce && effect != FloorEffect.Conveyor)
            {
                return;
            }

            var grab = body.GetComponent<PlayerGrab>();
            bool free = grab == null || grab.Action == CharacterAction.Normal || grab.Action == CharacterAction.Stunned;
            if (!free || !body.IsGrounded)
            {
                return;
            }

            float interval = effect == FloorEffect.Bounce ? settings.BounceCooldown : settings.ConveyorInterval;
            if (_lastEffectTime.TryGetValue(body.PlayerId, out float last) && Elapsed - last < interval)
            {
                return;
            }

            _lastEffectTime[body.PlayerId] = Elapsed;
            Vector3 velocity = body.Velocity;
            if (effect == FloorEffect.Bounce)
            {
                body.ApplyKnockback(new Vector3(velocity.x, settings.BounceSpeed, velocity.z));
            }
            else
            {
                Vector2 push = KaosZeminiRules.ConveyorPush(Flat(body.transform.position), settings);
                body.ApplyKnockback(new Vector3(push.x, 0f, push.y));
            }
        }

        // ---------------- Görsel ve ipucu (herkes) ----------------

        public override void Render()
        {
            MatchManager match = MatchManager.Instance;
            if (settings == null || zoneMaterial == null || match == null || Runner == null || match.State == MatchState.Lobby)
            {
                SetZonesVisible(false);
                return;
            }

            // Tohum gelene kadar (tanıtım, geri sayım) bölgeler gizli; oyun başlayınca etkiler görünür.
            if (Seed == 0)
            {
                SetZonesVisible(false);
                return;
            }

            EnsureZones();
            _zonesRoot.gameObject.SetActive(true);
            FloorEffect[] effects = CurrentEffects();
            for (int q = 0; q < KaosZeminiRules.Quadrants; q++)
            {
                _zoneMaterials[q].color = ColorOf(effects[q]);
            }

            if (match.State == MatchState.Playing)
            {
                PlayerCharacterKcc mine = Characters().FirstOrDefault(c => c.PlayerId == Runner.LocalPlayer.PlayerId);
                if (mine != null)
                {
                    FloorEffect here = KaosZeminiRules.EffectAt(effects, Flat(mine.transform.position));
                    MinigameHint.Set(MinigameTexts.FloorHint, UiText.Get(TextKeyOf(here)));
                }
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            base.Despawned(runner, hasState);
            MinigameHint.Clear();
            if (_zonesRoot != null)
            {
                Destroy(_zonesRoot.gameObject);
            }
        }

        private void SetZonesVisible(bool visible)
        {
            if (_zonesRoot != null)
            {
                _zonesRoot.gameObject.SetActive(visible);
            }
        }

        /// <summary>Dört bölge için düz yay dilimi kaplaması (yalnızca yerel görünür; ağ nesnesi değil).</summary>
        private void EnsureZones()
        {
            if (_zonesRoot != null)
            {
                return;
            }

            _zonesRoot = new GameObject("FloorZones").transform;
            _zoneMaterials = new Material[KaosZeminiRules.Quadrants];

            // Bölge numarası → başlangıç açısı (x = cos, z = sin): 0: x<0,z<0 · 1: x>=0,z<0 · 2: x<0,z>=0 · 3: x>=0,z>=0.
            float[] startDegrees = { 180f, 270f, 90f, 0f };
            for (int q = 0; q < KaosZeminiRules.Quadrants; q++)
            {
                var go = new GameObject("Zone" + q);
                go.transform.SetParent(_zonesRoot, false);
                go.transform.localPosition = new Vector3(0f, 0.03f, 0f);
                go.AddComponent<MeshFilter>().sharedMesh = BuildSlice(settings.PlatformRadius * 0.98f, startDegrees[q]);
                _zoneMaterials[q] = new Material(zoneMaterial);
                go.AddComponent<MeshRenderer>().sharedMaterial = _zoneMaterials[q];
            }
        }

        private static Mesh BuildSlice(float radius, float startDegrees)
        {
            var vertices = new List<Vector3> { Vector3.zero };
            for (int i = 0; i <= ArcSegments; i++)
            {
                float angle = (startDegrees + 90f * i / ArcSegments) * Mathf.Deg2Rad;
                vertices.Add(new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius));
            }

            var triangles = new List<int>();
            for (int i = 1; i <= ArcSegments; i++)
            {
                // Yukarı bakan yüz için saat yönü (üstten bakınca).
                triangles.Add(0);
                triangles.Add(i + 1);
                triangles.Add(i);
            }

            var mesh = new Mesh { name = "FloorSlice" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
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

        private IEnumerable<PlayerCharacterKcc> CachedCharacters()
        {
            if (_cacheFrame != Time.frameCount)
            {
                _cacheFrame = Time.frameCount;
                _characterCache.Clear();
                _characterCache.AddRange(Characters());
            }

            return _characterCache;
        }

        private static IEnumerable<PlayerCharacterKcc> Characters()
        {
            return FindObjectsByType<PlayerCharacterKcc>(FindObjectsSortMode.None)
                .Where(c => c.Object != null && c.Object.IsValid && c.PlayerId != 0);
        }
    }
}
