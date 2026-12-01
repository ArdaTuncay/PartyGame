using System.Collections.Generic;
using System.Linq;
using Fusion;
using Kaos.Bots;
using Kaos.Minigames.SicakBomba;
using Kaos.Network.Grab;
using Kaos.Network.Spike;
using Kaos.Player;
using UnityEngine;

namespace Kaos.Network.Match
{
    /// <summary>
    /// Sıcak Bomba'nın ağ sürümü (F07 Adım 4). Kurallar hazır saf sınıftan (SicakBombaRules) gelir: rastgele birinde bomba
    /// belirir, gizli süre sonra patlar ve tutan elenir; fırlatarak başkasına verilir (değmek vermez); yerdeki bomba ışınlanmaz, son atan alır; son kalan kazanır.
    /// Patlama anı yalnızca host'taki kural sınıfında durur (hile yapılamasın); ağa yalnızca bombayı kimin tuttuğu,
    /// serbest bombanın konumu ve 0-3 tehlike seviyesi gider. Bomba ayrı bir ağ nesnesi değildir: bu nesnenin ağ durumudur,
    /// sahnedeki bomba görseli her bilgisayarda bu durumdan çizilir.
    /// Bombayı taşıyanın Tut tuşu bombayı fırlatır (bas, bırak); taşımayanlar normal tut-fırlat yapar.
    /// </summary>
    public sealed class SicakBombaMinigame : MinigameBase
    {
        private const float HeldHeight = 2.3f;        // Taşıyanın başının üstü (m).
        private const float GroundHeight = 0.4f;      // Yerdeki bombanın yüksekliği (m).
        private const float ReleaseHeight = 1.2f;     // Fırlatılan bombanın çıkış yüksekliği (m).
        private const float ArcHeight = 1f;           // Fırlatma yayının tepe yüksekliği (m).
        private const float MaxTouchHeight = 1.5f;    // Bu kadar yükseklik farkında da değmiş sayılır (m).

        [SerializeField] private SicakBombaSettings settings;
        [Tooltip("Sahnedeki bomba görseli (çarpışması kapatılır).")]
        [SerializeField] private Renderer bombVisual;
        [Min(0.1f)] [SerializeField] private float throwSpeed = 12f;
        [Min(0.05f)] [SerializeField] private float throwFlightSeconds = 0.5f;
        [SerializeField] private Color calmColor = new Color(0.15f, 0.15f, 0.15f);
        [SerializeField] private Color dangerColor = Color.red;

        [Networked] private BombState NetState { get; set; }
        [Networked] private int NetHolder { get; set; }          // Tutan (Held) ya da son fırlatan; yoksa 0.
        [Networked] private Vector3 NetBombPosition { get; set; } // Serbest bombanın konumu.
        [Networked] private int NetDanger { get; set; }           // 0-3: yanıp sönme hızı.

        // Yalnızca host'ta.
        private SicakBombaRules _rules;
        private readonly Dictionary<int, bool> _grabWasHeld = new Dictionary<int, bool>();
        private Vector3 _flightStart;
        private Vector3 _flightVelocity;
        private float _flightTime = float.PositiveInfinity;

        private MaterialPropertyBlock _block;

        protected override bool UsesDefaultEndCondition => false;

        protected override void OnSetup()
        {
            if (settings == null || bombVisual == null)
            {
                Debug.LogError("SicakBombaMinigame: Inspector'da bağlanmamış alan var.", this);
                return;
            }

            // Bomba görseli karakterleri itmesin.
            foreach (Collider c in bombVisual.GetComponentsInChildren<Collider>())
            {
                c.enabled = false;
            }

            _block = new MaterialPropertyBlock();
            bombVisual.gameObject.SetActive(false);
        }

        protected override void OnBegin(IReadOnlyList<int> participants)
        {
            int seed = Random.Range(int.MinValue, int.MaxValue);
            _rules = new SicakBombaRules(settings, participants, seed, Runner.DeltaTime, Runner.Tick.Raw);
            _rules.Exploded += OnExploded;

            // Karakteri olmayan oyuncu (ör. sahne yüklenirken koptu) baştan elenmiş sayılır; yoksa tur bitmez.
            var withBody = new HashSet<int>(Characters().Select(c => c.PlayerId));
            foreach (int id in participants.Where(id => !withBody.Contains(id)))
            {
                _rules.EliminateDisconnected(id, Runner.Tick.Raw);
            }

            Mirror();
        }

        protected override void OnTick()
        {
            int tick = Runner.Tick.Raw;
            Dictionary<int, PlayerCharacterKcc> bodies = Characters().ToDictionary(c => c.PlayerId);

            FlyLooseBomb();
            CheckContacts(bodies, tick);
            _rules.Advance(tick);
            Mirror();

            if (_rules.IsFinished)
            {
                Finish(_rules.BuildRanking());
            }
        }

        // ---------------- Tut tuşu ve hız (host + istemci aynı ağ durumundan) ----------------

        private bool Carries(int playerId) =>
            Object != null && Object.IsValid && NetState == BombState.Held && NetHolder == playerId;

        public override bool CapturesGrab(int playerId)
        {
            if (_rules != null)
            {
                // Host: kural sınıfı en günceli (aynı adımda bomba geçtiyse hemen geçerli olsun).
                return _rules.State == BombState.Held && _rules.Holder == playerId;
            }

            return Carries(playerId);
        }

        public override float SpeedMultiplier(int playerId) =>
            (_rules != null ? _rules.State == BombState.Held && _rules.Holder == playerId : Carries(playerId))
                ? settings.CarrierSpeedMultiplier
                : 1f;

        /// <summary>Taşıyan Tut'u bırakınca bomba fırlar (bekleme süresi bittiyse).</summary>
        public override void OnCapturedGrab(PlayerCharacterKcc body, bool grabHeld)
        {
            if (_rules == null || !IsPlaying)
            {
                return;
            }

            int id = body.PlayerId;
            bool wasHeld = _grabWasHeld.TryGetValue(id, out bool w) && w;
            _grabWasHeld[id] = grabHeld;
            if (!wasHeld || grabHeld || !_rules.Throw(id, Runner.Tick.Raw))
            {
                return;
            }

            Vector3 facing = body.transform.forward;
            facing.y = 0f;
            facing = facing.sqrMagnitude > 0.01f ? facing.normalized : Vector3.forward;
            _flightStart = body.transform.position + facing * 0.8f + Vector3.up * ReleaseHeight;
            _flightVelocity = facing * throwSpeed;
            _flightTime = 0f;
            NetBombPosition = _flightStart;
        }

        // ---------------- Host: bomba ve çarpışma ----------------

        private void FlyLooseBomb()
        {
            if (_rules.State != BombState.Loose || _flightTime >= throwFlightSeconds)
            {
                return;
            }

            _flightTime = Mathf.Min(_flightTime + Runner.DeltaTime, throwFlightSeconds);
            float t = _flightTime / throwFlightSeconds;
            Vector3 p = _flightStart + _flightVelocity * _flightTime;
            float half = settings.ArenaHalfSize;
            p.x = Mathf.Clamp(p.x, -half, half);
            p.z = Mathf.Clamp(p.z, -half, half);
            p.y = Mathf.Lerp(ReleaseHeight, GroundHeight, t) + ArcHeight * Mathf.Sin(t * Mathf.PI);
            NetBombPosition = p;
        }

        private void CheckContacts(Dictionary<int, PlayerCharacterKcc> bodies, int tick)
        {
            // Oyuncular birbirine değince bomba geçmez; yalnızca fırlatılan/yerdeki bomba bir karaktere değince kural işler.
            if (_rules.State != BombState.Loose)
            {
                return;
            }

            float touch = settings.TouchDistance;
            Vector3 bomb = NetBombPosition;
            bool landed = _flightTime >= throwFlightSeconds; // Havada: değen yakalar. Yerde: yalnızca son atan alır.
            foreach (PlayerCharacterKcc body in bodies.Values)
            {
                // Gövde ortası (ayaktan 1 m yukarı) ile bomba arası.
                if (Touching(body.transform.position + Vector3.up, bomb, touch) && _rules.LooseBombTouched(body.PlayerId, tick, landed))
                {
                    _flightTime = float.PositiveInfinity;
                    return;
                }
            }
        }

        private static bool Touching(Vector3 a, Vector3 b, float distance) =>
            Vector2.Distance(Flat(a), Flat(b)) < distance && Mathf.Abs(a.y - b.y) < MaxTouchHeight;

        private void OnExploded(int victim, int tick)
        {
            PlayerCharacterKcc body = Characters().FirstOrDefault(c => c.PlayerId == victim);
            if (body != null)
            {
                Runner.Despawn(body.Object);
            }

            AnnounceElimination(victim, _rules.Alive.Count + 1);
            _flightTime = float.PositiveInfinity;
            Debug.Log($"[Sıcak Bomba] Bomba patladı: oyuncu {victim} elendi.");
        }

        /// <summary>Host: herkesin göreceği bomba durumunu ağ alanlarına yazar (patlama anı yazılmaz).</summary>
        private void Mirror()
        {
            NetState = _rules.State;
            NetHolder = _rules.Holder > 0 ? _rules.Holder : 0;
            NetDanger = _rules.DangerLevel(Runner.Tick.Raw);
        }

        // ---------------- Görsel (herkes) ----------------

        public override void Render()
        {
            if (bombVisual == null || _block == null)
            {
                return;
            }

            MatchManager match = MatchManager.Instance;
            bool playing = match != null && match.State == Kaos.Match.MatchState.Playing;
            bool visible = NetState != BombState.Waiting && playing;
            if (_bombWasVisible && !visible && playing)
            {
                // Bomba oyun sürerken kayboldu: patladı (yeni bomba birazdan gelir).
                Kaos.Audio.AudioService.PlayAt(Kaos.Audio.SoundId.BombExplode, bombVisual.transform.position);
                Kaos.Effects.VfxService.Play(Kaos.Effects.VfxId.Explosion, bombVisual.transform.position);
                Kaos.Network.ScreenShake.Add(Kaos.Network.ScreenShake.Nearby * 2f);
            }

            _bombWasVisible = visible;
            bombVisual.gameObject.SetActive(visible);
            if (!visible)
            {
                return;
            }

            Vector3 position = NetBombPosition;
            if (NetState == BombState.Held)
            {
                PlayerCharacterKcc holder = Characters().FirstOrDefault(c => c.PlayerId == NetHolder);
                if (holder != null)
                {
                    position = holder.transform.position + Vector3.up * HeldHeight;
                }
            }

            bombVisual.transform.position = position;

            // Tehlike arttıkça daha hızlı kırmızı yanıp söner (tik-tak sesinin görsel karşılığı; ses F11'de).
            int level = NetDanger;
            float rate = 1.5f + level * 2.5f;
            bool red = level > 0 && Mathf.Repeat(Runner.LocalRenderTime * rate, 1f) < 0.5f;
            if (red && !_bombWasRed)
            {
                Kaos.Audio.AudioService.PlayAt(Kaos.Audio.SoundId.BombTick, position, 0.5f + 0.15f * level); // Tik-tak hızlanır.
            }

            _bombWasRed = red;
            bombVisual.GetPropertyBlock(_block);
            _block.SetColor(BaseColor, red ? dangerColor : calmColor);
            _block.SetColor(LegacyColor, red ? dangerColor : calmColor);
            bombVisual.SetPropertyBlock(_block);
        }

        private bool _bombWasVisible;
        private bool _bombWasRed;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int LegacyColor = Shader.PropertyToID("_Color");

        // ---------------- Bot ----------------

        public override ICharacterInputSource CreateBotBrain(int botId, PlayerCharacterKcc body)
        {
            MatchManager match = MatchManager.Instance;
            var grab = body.GetComponent<PlayerGrab>();
            BotDifficulty difficulty = match != null ? match.CurrentBotDifficulty : null;
            if (_rules == null || grab == null || difficulty == null)
            {
                return null;
            }

            int seed = unchecked(botId * 7919 + Runner.Tick.Raw);
            return new BombBot(seed, Runner.DeltaTime, difficulty, () => See(body, grab), () => SeeBomb(body), Route);
        }

        private UnityEngine.AI.NavMeshPath _path; // İlk kullanımda kurulur (Unity alan tanımında izin vermez).

        /// <summary>
        /// Host: NavMesh üzerinde (sahnedeki NavMeshSurface, F08.1) bir sonraki yol köşesi. Bot hareketi yine karakter
        /// fiziğinden geçer; NavMesh yalnızca yönü söyler. Yol bulunamazsa hedefin kendisi.
        /// </summary>
        private Vector2 Route(Vector2 from, Vector2 to)
        {
            _path ??= new UnityEngine.AI.NavMeshPath();
            var start = new Vector3(from.x, 0f, from.y);
            var goal = new Vector3(to.x, 0f, to.y);
            if (UnityEngine.AI.NavMesh.SamplePosition(goal, out UnityEngine.AI.NavMeshHit hit, 2f, UnityEngine.AI.NavMesh.AllAreas))
            {
                goal = hit.position;
            }

            if (!UnityEngine.AI.NavMesh.SamplePosition(start, out hit, 1f, UnityEngine.AI.NavMesh.AllAreas) ||
                !UnityEngine.AI.NavMesh.CalculatePath(hit.position, goal, UnityEngine.AI.NavMesh.AllAreas, _path) ||
                _path.corners.Length < 2)
            {
                return to;
            }

            return Flat(_path.corners[1]);
        }

        /// <summary>Botun gördüğü dünya: kendisi, ayaktaki rakipler, arena yarı genişliği.</summary>
        private BotSnapshot See(PlayerCharacterKcc body, PlayerGrab grab)
        {
            List<Vector2> rivals = Characters()
                .Where(c => c != body && _rules.IsAlive(c.PlayerId))
                .Select(c => Flat(c.transform.position))
                .ToList();
            return new BotSnapshot(Flat(body.transform.position), grab.Action, rivals, settings.ArenaHalfSize);
        }

        /// <summary>Botun bomba hakkında bildiği: herkesin gördüğü kadarı (gizli süre yok, yalnızca tehlike seviyesi).</summary>
        private BombView SeeBomb(PlayerCharacterKcc body)
        {
            int tick = Runner.Tick.Raw;
            bool active = _rules.State != BombState.Waiting;
            bool mine = _rules.State == BombState.Held && _rules.Holder == body.PlayerId;
            Vector3 bomb = NetBombPosition;
            if (_rules.State == BombState.Held)
            {
                PlayerCharacterKcc holder = Characters().FirstOrDefault(c => c.PlayerId == _rules.Holder);
                if (holder != null)
                {
                    bomb = holder.transform.position;
                }
            }

            // Bomba yere indiyse (kimsede değil, uçmuyor): son atan gidip almalı, diğerleri ilgilenmez.
            bool onGround = _rules.State == BombState.Loose && _flightTime >= throwFlightSeconds;
            bool lastThrower = _rules.State == BombState.Loose && _rules.Holder == body.PlayerId;
            return new BombView(active, mine, mine && _rules.CanPass(tick), Flat(bomb), _rules.DangerLevel(tick), onGround, lastThrower);
        }

        private static IEnumerable<PlayerCharacterKcc> Characters()
        {
            return FindObjectsByType<PlayerCharacterKcc>(FindObjectsSortMode.None)
                .Where(c => c.Object != null && c.Object.IsValid && c.PlayerId != 0);
        }
    }
}
