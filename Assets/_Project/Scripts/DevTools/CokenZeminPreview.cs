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
    /// GEÇİCİ geliştirici aracı (ağsız önizleme): Çöken Zemin kurallarını, karo çöküşünü, kat geçişini ve Kolay botları
    /// gerçek karakter olmadan izlemek içindir. Kapsüller basit kinematikle kayar; tut/fırlat yok. Ayağının altındaki karo
    /// çökmüşse aşağı düşer, alt kata inerse orada devam eder, en alttan düşen elenir.
    /// Gerçek karakter (Fusion) gelince silinir. Oyun kodu değildir; yalnızca Console'a yazar.
    /// </summary>
    public sealed class CokenZeminPreview : MonoBehaviour
    {
        [SerializeField] private TileFloor tileFloor;
        [SerializeField] private CokenZeminSettings settings;
        [SerializeField] private GrabThrowSettings grabSettings;

        [Tooltip("Botların zorluğu (Kolay/Orta/Zor). Tut/fırlat önizlemede yok; Orta/Zor'un saldırı taktiği gerçek karakterle görülür.")]
        [SerializeField] private BotLevel botLevel = BotLevel.Easy;

        private BotDifficulty _difficulty;
        private GrabThrowSettings _grab;
        [SerializeField] private Transform[] spawnPoints;
        [SerializeField] private Material[] botMaterials;

        [Tooltip("Mini oyun süre sınırı (sn); CokenZemin.asset ile aynı tutulmalı.")]
        [Min(0f)] [SerializeField] private float timeLimitSeconds = 120f;

        [Min(0.1f)] [SerializeField] private float moveSpeed = 5f;
        [Min(0.1f)] [SerializeField] private float gravity = 25f;
        [Tooltip("Zıplama başlangıç hızı (m/sn); 7,5 ve yerçekimi 25 → yaklaşık 0,6 sn havada.")]
        [Min(0f)] [SerializeField] private float jumpSpeed = 7.5f;

        private CokenZeminRules _rules;
        private readonly List<PreviewBot> _bots = new List<PreviewBot>();
        private int _tick;

        /// <summary>Testler için.</summary>
        internal CokenZeminRules Rules => _rules;

        private sealed class PreviewBot
        {
            public int Id;
            public Transform Body;
            public FloorBot Brain;
            public float VerticalSpeed;
            public bool Grounded;
            public InputFrame LastInput;
        }

        private void Start()
        {
            if (tileFloor == null || settings == null || spawnPoints == null || spawnPoints.Length < 2)
            {
                Debug.LogError("CokenZeminPreview: Inspector'da bağlanmamış alan var (en az 2 doğma noktası).", this);
                enabled = false;
                return;
            }

            _difficulty = BotDifficulty.Create(botLevel);
            _grab = grabSettings != null ? grabSettings : ScriptableObject.CreateInstance<GrabThrowSettings>();
            _rules = new CokenZeminRules(settings, Enumerable.Range(1, spawnPoints.Length), timeLimitSeconds, Time.fixedDeltaTime);
            for (int i = 0; i < spawnPoints.Length; i++)
            {
                _bots.Add(CreateBot(i + 1, spawnPoints[i]));
            }

            Debug.Log($"[Çöken Zemin önizleme] {_bots.Count} bot ({botLevel}) üst katta başladı; süre sınırı {timeLimitSeconds} sn.");
        }

        private PreviewBot CreateBot(int id, Transform spawn)
        {
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "PreviewBot" + id;
            Destroy(body.GetComponent<Collider>());
            body.transform.position = spawn.position + Vector3.up; // Kapsülün merkezi ayaktan 1 m yukarıda.
            if (botMaterials != null && botMaterials.Length > 0)
            {
                body.GetComponent<Renderer>().sharedMaterial = botMaterials[(id - 1) % botMaterials.Length];
            }

            var bot = new PreviewBot { Id = id, Body = body.transform, Grounded = true };
            bot.Brain = new FloorBot(id * 7919, Time.fixedDeltaTime, _rules.Grid, _grab, _difficulty, () => See(bot));
            return bot;
        }

        private BotSnapshot See(PreviewBot self)
        {
            var rivals = _bots.Where(b => b != self && _rules.IsAlive(b.Id)).Select(b => Flat(b.Body.position)).ToList();
            CharacterAction action = _rules.IsAlive(self.Id) ? CharacterAction.Normal : CharacterAction.Eliminated;
            float feet = self.Body.position.y - 1f;
            return new BotSnapshot(Flat(self.Body.position), action, rivals, 0f, feet);
        }

        private void FixedUpdate()
        {
            if (_rules == null || _rules.IsFinished)
            {
                return;
            }

            float dt = Time.fixedDeltaTime;
            _tick++;

            foreach (PreviewBot bot in _bots)
            {
                if (!_rules.IsAlive(bot.Id))
                {
                    continue;
                }

                InputFrame input = bot.Brain.ReadFrame();
                Vector3 feet = bot.Body.position - Vector3.up;
                // Yerde de havada da girdi yönünde ilerler (havada yön verme).
                feet += new Vector3(input.Move.x, 0f, input.Move.y) * (moveSpeed * dt);
                if (bot.Grounded && input.JumpPressed(bot.LastInput))
                {
                    bot.Grounded = false;
                    bot.VerticalSpeed = jumpSpeed;
                }

                bot.LastInput = input;
                if (bot.Grounded)
                {
                    int floor = _rules.Grid.FloorAt(feet.y);
                    bot.Grounded = _rules.Grid.IsStandable(_rules.Grid.TileAt(floor, Flat(feet)));
                }
                else
                {
                    float before = feet.y;
                    bot.VerticalSpeed -= gravity * dt;
                    feet.y += bot.VerticalSpeed * dt;
                    // Bir katın yüzeyini geçtiyse ve oradaki karo sağlamsa o kata iner.
                    for (int floor = settings.FloorCount - 1; floor >= 0; floor--)
                    {
                        float surface = settings.FloorHeight(floor);
                        if (before >= surface && feet.y <= surface && _rules.Grid.IsStandable(_rules.Grid.TileAt(floor, Flat(feet))))
                        {
                            feet.y = surface;
                            bot.VerticalSpeed = 0f;
                            bot.Grounded = true;
                            Debug.Log($"[Çöken Zemin önizleme] Bot {bot.Id} {floor}. kata indi ({_rules.Elapsed:F1}. sn).");
                            break;
                        }
                    }
                }

                bot.Body.position = feet + Vector3.up;
                if (_rules.ReportPlayer(bot.Id, feet, bot.Grounded, _tick))
                {
                    Debug.Log($"[Çöken Zemin önizleme] Bot {bot.Id} elendi ({_rules.Elapsed:F1}. sn).");
                }
            }

            _rules.Advance(_tick);
            tileFloor.Apply(_rules.Grid, _tick);

            if (_rules.IsFinished)
            {
                string ranking = string.Join(", ", _rules.BuildRanking().OrderBy(p => p.Place)
                    .Select(p => $"{p.Place}. Bot {p.PlayerId} (+{p.Points})"));
                Debug.Log($"[Çöken Zemin önizleme] Tur bitti ({_rules.Elapsed:F1}. sn): {ranking}");
            }
        }

        private static Vector2 Flat(Vector3 position) => new Vector2(position.x, position.z);
    }
}
