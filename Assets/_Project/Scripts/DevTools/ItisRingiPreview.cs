using System.Collections.Generic;
using System.Linq;
using Kaos.Bots;
using Kaos.Minigames.ItisRingi;
using Kaos.Player;
using Kaos.Player.Grab;
using UnityEngine;

namespace Kaos.DevTools
{
    /// <summary>
    /// GEÇİCİ geliştirici aracı (ağsız önizleme): İtiş Ringi kurallarını, halka düşüşünü ve Kolay botları
    /// gerçek karakter olmadan izlemek içindir. Kapsüller basit kinematikle kayar; tut/fırlat burada çalışmaz,
    /// platformun dışına çıkan aşağı düşer ve elenir. Gerçek karakter (Fusion) gelince bu araç silinir.
    /// Oyun kodu değildir; oyuncuya görünmez (yalnızca Console'a yazar).
    /// </summary>
    public sealed class ItisRingiPreview : MonoBehaviour
    {
        [SerializeField] private RingPlatform platform;
        [SerializeField] private ItisRingiSettings settings;
        [SerializeField] private GrabThrowSettings grabSettings;
        [SerializeField] private Transform[] spawnPoints;
        [SerializeField] private Material[] botMaterials;

        [Tooltip("Mini oyun süre sınırı (sn); ItisRingi.asset ile aynı tutulmalı.")]
        [Min(0f)] [SerializeField] private float timeLimitSeconds = 90f;

        [Min(0.1f)] [SerializeField] private float moveSpeed = 7f;
        [Min(0.1f)] [SerializeField] private float gravity = 25f;
        [Tooltip("Önizlemeyi hızlandırır (1 = gerçek zaman).")]
        [Range(0.25f, 4f)] [SerializeField] private float timeScale = 1f;

        [Tooltip("Botların zorluğu (Kolay/Orta/Zor).")]
        [SerializeField] private BotLevel botLevel = BotLevel.Easy;

        private BotDifficulty _difficulty;

        private ItisRingiRules _rules;
        private readonly List<PreviewBot> _bots = new List<PreviewBot>();
        private int _tick;

        /// <summary>Testler için.</summary>
        internal ItisRingiRules Rules => _rules;

        private sealed class PreviewBot
        {
            public int Id;
            public Transform Body;
            public RingBot Brain;
            public float VerticalSpeed;
        }

        private void Start()
        {
            if (platform == null || settings == null || grabSettings == null || spawnPoints == null || spawnPoints.Length < 2)
            {
                Debug.LogError("ItisRingiPreview: Inspector'da bağlanmamış alan var (en az 2 doğma noktası).", this);
                enabled = false;
                return;
            }

            _difficulty = BotDifficulty.Create(botLevel);
            var ids = Enumerable.Range(1, spawnPoints.Length).ToList();
            _rules = new ItisRingiRules(settings, ids, timeLimitSeconds);
            for (int i = 0; i < spawnPoints.Length; i++)
            {
                _bots.Add(CreateBot(i + 1, spawnPoints[i]));
            }

            Debug.Log($"[İtiş Ringi önizleme] {_bots.Count} bot ({botLevel}) başladı. Halkalar {settings.FirstFallTime} sn'den itibaren " +
                      $"{settings.FallInterval} sn arayla düşecek; süre sınırı {timeLimitSeconds} sn.");
        }

        private PreviewBot CreateBot(int id, Transform spawn)
        {
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "PreviewBot" + id;
            Destroy(body.GetComponent<Collider>());
            body.transform.position = spawn.position + Vector3.up;
            if (botMaterials != null && botMaterials.Length > 0)
            {
                body.GetComponent<Renderer>().sharedMaterial = botMaterials[(id - 1) % botMaterials.Length];
            }

            var bot = new PreviewBot { Id = id, Body = body.transform };
            bot.Brain = new RingBot(id * 7919, Time.fixedDeltaTime, grabSettings, _difficulty, () => See(bot));
            return bot;
        }

        private BotSnapshot See(PreviewBot self)
        {
            var rivals = _bots.Where(b => b != self && _rules.IsAlive(b.Id)).Select(b => Flat(b.Body.position)).ToList();
            CharacterAction action = _rules.IsAlive(self.Id) ? CharacterAction.Normal : CharacterAction.Eliminated;
            return new BotSnapshot(Flat(self.Body.position), action, rivals, _rules.SafeRadius(_rules.Elapsed));
        }

        private void FixedUpdate()
        {
            if (_rules == null || _rules.IsFinished)
            {
                return;
            }

            float dt = Time.fixedDeltaTime * timeScale;
            _tick++;
            _rules.Advance(dt);
            platform.Apply(_rules.Elapsed, _rules.CenterFallTime);
            float standing = _rules.StandingRadius(_rules.Elapsed);

            foreach (PreviewBot bot in _bots)
            {
                if (!_rules.IsAlive(bot.Id))
                {
                    continue;
                }

                InputFrame input = bot.Brain.ReadFrame();
                Vector3 position = bot.Body.position;
                bool supported = Flat(position).magnitude <= standing && position.y >= 0.9f;
                if (supported)
                {
                    position += new Vector3(input.Move.x, 0f, input.Move.y) * (moveSpeed * dt);
                    bot.VerticalSpeed = 0f;
                    position.y = 1f;
                }
                else
                {
                    bot.VerticalSpeed -= gravity * dt;
                    position.y += bot.VerticalSpeed * dt;
                }

                bot.Body.position = position;
                if (_rules.ReportHeight(bot.Id, position.y, _tick))
                {
                    Debug.Log($"[İtiş Ringi önizleme] Bot {bot.Id} düştü ({_rules.Elapsed:F1}. sn).");
                }
            }

            if (_rules.IsFinished)
            {
                string ranking = string.Join(", ", _rules.BuildRanking().OrderBy(p => p.Place)
                    .Select(p => $"{p.Place}. Bot {p.PlayerId} (+{p.Points})"));
                Debug.Log($"[İtiş Ringi önizleme] Tur bitti ({_rules.Elapsed:F1}. sn): {ranking}");
            }
        }

        private static Vector2 Flat(Vector3 position) => new Vector2(position.x, position.z);
    }
}
