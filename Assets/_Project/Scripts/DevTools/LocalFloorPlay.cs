using System.Collections.Generic;
using System.Linq;
using Kaos.Bots;
using Kaos.Minigames.CokenZemin;
using Kaos.Player;
using Kaos.Player.Grab;
using UnityEngine;

namespace Kaos.DevTools
{
    /// <summary>
    /// GEÇİCİ geliştirici aracı (ağsız yerel deneme): Çöken Zemin'i klavye/gamepad ile 3 bota karşı oynamak içindir.
    /// Hareket ve tut-fırlat, otomatik bot maçlarındaki (BotMatchSimulator) basit modelle aynıdır; kurallar gerçek
    /// CokenZeminRules'tur. Üstüne basılan karo titreyip çöker; alt kata düşen orada devam eder, en alttan düşen elenir.
    /// Gerçek karakter (Fusion, Faz 1-3) gelince bu araç silinir. Oyuncuya görünen metin yazmaz; bilgiler Console'a gider.
    /// </summary>
    public sealed class LocalFloorPlay : MonoBehaviour
    {
        [SerializeField] private TileFloor tileFloor;
        [SerializeField] private CokenZeminSettings settings;
        [SerializeField] private GrabThrowSettings grabSettings;
        [Tooltip("Bu oyuncunun girdisi (aynı nesnede PlayerInput olmalı).")]
        [SerializeField] private PlayerInputReader player;
        [Tooltip("0. malzeme senin karakterin, diğerleri botlar.")]
        [SerializeField] private Material[] materials;
        [Tooltip("Boşsa kamera sabit kalır; doluysa senin bulunduğun kata göre aşağı iner.")]
        [SerializeField] private Transform followCamera;

        [SerializeField] private BotLevel botLevel = BotLevel.Medium;
        [Range(1, 3)] [SerializeField] private int botCount = 3;
        [Tooltip("CokenZemin.asset'teki süre sınırıyla aynı tutulmalı.")]
        [Min(0f)] [SerializeField] private float timeLimitSeconds = 120f;
        [Tooltip("Tur bitince yeni turun kaç saniye sonra başlayacağı.")]
        [Min(0.5f)] [SerializeField] private float restartDelaySeconds = 4f;

        private const int PlayerId = 1;

        private CokenZeminRules _rules;
        private List<BotMatchSimulator.Body> _bodies;
        private readonly List<Transform> _views = new List<Transform>();
        private BotMatchSimulator.Result _stats;
        private BotDifficulty _difficulty;
        private Vector3 _cameraStart;
        private float _topHeight;
        private int _tick;
        private float _finishedFor;
        private int _round;

        /// <summary>Testler için.</summary>
        internal CokenZeminRules Rules => _rules;

        private void Start()
        {
            if (tileFloor == null || settings == null || grabSettings == null || player == null)
            {
                Debug.LogError("LocalFloorPlay: Inspector'da bağlanmamış alan var.", this);
                enabled = false;
                return;
            }

            // Basit model 0,02 sn'lik adımlarla çalışır (BotMatchSimulator.Tick).
            Time.fixedDeltaTime = BotMatchSimulator.Tick;
            _difficulty = BotDifficulty.Create(botLevel);
            _topHeight = settings.FloorHeight(settings.FloorCount - 1);
            if (followCamera != null)
            {
                _cameraStart = followCamera.position;
            }

            Debug.Log("[Yerel deneme] Hareket: WASD / sol çubuk · Zıpla: Boşluk / A · Tut: E ya da sol tık / X — " +
                      "basılı tutup bırakınca fırlatır, tutulunca hızlı basarak kurtul. Bastığın karo bir süre sonra çöker. " +
                      "Sen 1 numaralı (ilk renk, biraz büyük) kapsülsün.");
            BeginRound();
        }

        private void BeginRound()
        {
            foreach (Transform view in _views)
            {
                Destroy(view.gameObject);
            }

            _views.Clear();
            _round++;
            _tick = 0;
            _finishedFor = 0f;
            _stats = new BotMatchSimulator.Result();

            int count = botCount + 1;
            // Yeni kurallar = yeni, sağlam ızgara; TileFloor her tick bu ızgarayı gösterir.
            _rules = new CokenZeminRules(settings, Enumerable.Range(1, count), timeLimitSeconds, BotMatchSimulator.Tick);
            _bodies = BotMatchSimulator.Spawn(count, 3.75f, _topHeight, diagonal: true);
            for (int i = 0; i < _bodies.Count; i++)
            {
                BotMatchSimulator.Body self = _bodies[i];
                self.Brain = i == 0
                    ? (ICharacterInputSource)player
                    : new FloorBot(_round * 7919 + i, BotMatchSimulator.Tick, _rules.Grid, grabSettings, _difficulty,
                        () => new BotSnapshot(self.Position, self.State.Action, BotMatchSimulator.Rivals(_bodies, self),
                            0f, self.Height));
                _views.Add(CreateView(i));
            }

            tileFloor.Apply(_rules.Grid, 0);
            Debug.Log($"[Yerel deneme] {_round}. tur başladı: sen + {botCount} bot ({botLevel}), " +
                      $"{settings.FloorCount} kat, süre sınırı {timeLimitSeconds:F0} sn.");
        }

        private Transform CreateView(int index)
        {
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = index == 0 ? "LocalPlayer" : "LocalBot" + index;
            Destroy(body.GetComponent<Collider>());

            // Önündeki küçük kutu baktığı yönü gösterir (tutma, baktığın yöndeki rakibi alır).
            GameObject nose = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(nose.GetComponent<Collider>());
            nose.transform.SetParent(body.transform, false);
            nose.transform.localPosition = new Vector3(0f, 0.4f, 0.5f);
            nose.transform.localScale = new Vector3(0.3f, 0.2f, 0.3f);

            if (materials != null && materials.Length > 0)
            {
                Material material = materials[index % materials.Length];
                body.GetComponent<Renderer>().sharedMaterial = material;
                nose.GetComponent<Renderer>().sharedMaterial = material;
            }

            if (index == 0)
            {
                body.transform.localScale = new Vector3(1.15f, 1f, 1.15f);
            }

            return body.transform;
        }

        private void FixedUpdate()
        {
            if (_rules == null)
            {
                return;
            }

            if (_rules.IsFinished)
            {
                _finishedFor += Time.fixedDeltaTime;
                if (_finishedFor >= restartDelaySeconds)
                {
                    BeginRound();
                }

                return;
            }

            _tick++;
            TileGrid grid = _rules.Grid;
            BotMatchSimulator.StepBodies(_bodies, grabSettings, _stats,
                (p, y) => BotMatchSimulator.FloorGround(grid, settings, p, y));

            foreach (BotMatchSimulator.Body b in _bodies.Where(b => !b.Out))
            {
                if (_rules.ReportPlayer(b.Id, new Vector3(b.Position.x, b.Height, b.Position.y),
                        BotMatchSimulator.IsOnFloor(grid, settings, b), _tick))
                {
                    BotMatchSimulator.Eliminate(_bodies, b);
                    string who = b.Id == PlayerId ? "Sen elendin" : NameOf(b.Id) + " elendi";
                    Debug.Log($"[Yerel deneme] {who} ({_rules.Elapsed:F1}. sn).");
                }
            }

            _rules.Advance(_tick);
            tileFloor.Apply(grid, _tick);

            if (_rules.IsFinished)
            {
                string ranking = string.Join(", ", _rules.BuildRanking().OrderBy(p => p.Place)
                    .Select(p => $"{p.Place}. {NameOf(p.PlayerId)} (+{p.Points})"));
                Debug.Log($"[Yerel deneme] Tur bitti ({_rules.Elapsed:F1}. sn): {ranking}. " +
                          $"Tutma {_stats.Grabs}, fırlatma {_stats.Throws}, kurtulma {_stats.Escapes}. " +
                          $"{restartDelaySeconds:F0} sn sonra yeni tur.");
            }
        }

        private void Update()
        {
            if (_bodies == null)
            {
                return;
            }

            for (int i = 0; i < _bodies.Count; i++)
            {
                BotMatchSimulator.Body b = _bodies[i];
                Transform view = _views[i];
                view.gameObject.SetActive(!b.Out);
                view.position = new Vector3(b.Position.x, b.Height + 1f, b.Position.y);
                view.rotation = Quaternion.LookRotation(new Vector3(b.Facing.x, 0f, b.Facing.y));
                // Tutulan/fırlatılan yatık görünür.
                bool helpless = b.State.Action == CharacterAction.Held || b.State.Action == CharacterAction.Thrown;
                if (helpless)
                {
                    view.rotation *= Quaternion.Euler(70f, 0f, 0f);
                }
            }

            FollowPlayerFloor();
        }

        // Alt kata düşünce kamera da yumuşakça iner; elenince yerinde kalır.
        private void FollowPlayerFloor()
        {
            BotMatchSimulator.Body me = _bodies[0];
            if (followCamera == null || me.Out)
            {
                return;
            }

            float drop = Mathf.Clamp(_topHeight - me.Height, 0f, _topHeight - settings.FloorHeight(0));
            Vector3 target = _cameraStart + Vector3.down * drop;
            followCamera.position = Vector3.Lerp(followCamera.position, target, 1f - Mathf.Exp(-3f * Time.deltaTime));
        }

        private static string NameOf(int id) => id == PlayerId ? "Sen" : "Bot " + (id - 1);
    }
}
