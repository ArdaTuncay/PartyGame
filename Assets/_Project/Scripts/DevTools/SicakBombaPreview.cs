using System.Collections.Generic;
using System.Linq;
using Kaos.Bots;
using Kaos.Minigames.SicakBomba;
using Kaos.Player;
using Kaos.Player.Grab;
using UnityEngine;

namespace Kaos.DevTools
{
    /// <summary>
    /// GEÇİCİ geliştirici aracı (ağsız önizleme): Sıcak Bomba kurallarını ve Kolay botları gerçek karakter olmadan izlemek
    /// içindir. Kapsüller basit kinematikle kayar, sütunlardan itilir; çarpışma = mesafe. Bomba taşıyanın başının üstünde
    /// durur, fırlatılınca düz uçar; tehlike seviyesi arttıkça daha hızlı kırmızı yanıp söner (yer tutucu).
    /// Gerçek karakter (Fusion) gelince silinir. Oyun kodu değildir; olayları Console'a yazar.
    /// </summary>
    public sealed class SicakBombaPreview : MonoBehaviour
    {
        [SerializeField] private SicakBombaSettings settings;
        [SerializeField] private Transform[] spawnPoints;
        [SerializeField] private Transform[] pillars;
        [SerializeField] private Material[] botMaterials;
        [SerializeField] private Transform bomb;

        [Min(0.1f)] [SerializeField] private float moveSpeed = 5f;
        [Min(0.1f)] [SerializeField] private float throwSpeed = 12f;
        [Min(0.05f)] [SerializeField] private float throwFlightSeconds = 0.5f;
        [Min(0.1f)] [SerializeField] private float pillarRadius = 1f;

        [Tooltip("Botların zorluğu (Kolay/Orta/Zor).")]
        [SerializeField] private BotLevel botLevel = BotLevel.Easy;

        private BotDifficulty _difficulty;

        private SicakBombaRules _rules;
        private readonly List<PreviewBot> _bots = new List<PreviewBot>();
        private Renderer _bombRenderer;
        private Vector2 _bombPosition;
        private Vector2 _bombVelocity;
        private float _flightLeft;
        private int _tick;

        /// <summary>Testler için.</summary>
        internal SicakBombaRules Rules => _rules;

        private sealed class PreviewBot
        {
            public int Id;
            public Transform Body;
            public BombBot Brain;
            public Vector2 Position;
            public Vector2 Facing = Vector2.up;
            public bool GrabWasHeld;
        }

        private void Start()
        {
            if (settings == null || spawnPoints == null || spawnPoints.Length < 2 || bomb == null)
            {
                Debug.LogError("SicakBombaPreview: Inspector'da bağlanmamış alan var (en az 2 doğma noktası, bomba).", this);
                enabled = false;
                return;
            }

            _difficulty = BotDifficulty.Create(botLevel);
            _bombRenderer = bomb.GetComponent<Renderer>();
            _rules = new SicakBombaRules(settings, Enumerable.Range(1, spawnPoints.Length), System.Environment.TickCount,
                Time.fixedDeltaTime);
            _rules.Exploded += (player, _) => Debug.Log($"[Sıcak Bomba önizleme] BOOM! Bot {player} elendi ({_tick * Time.fixedDeltaTime:F1}. sn).");
            for (int i = 0; i < spawnPoints.Length; i++)
            {
                _bots.Add(CreateBot(i + 1, spawnPoints[i]));
            }

            Debug.Log($"[Sıcak Bomba önizleme] {_bots.Count} bot ({botLevel}) başladı; bomba Bot {_rules.Holder}'de.");
        }

        private PreviewBot CreateBot(int id, Transform spawn)
        {
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "PreviewBot" + id;
            Destroy(body.GetComponent<Collider>());
            if (botMaterials != null && botMaterials.Length > 0)
            {
                body.GetComponent<Renderer>().sharedMaterial = botMaterials[(id - 1) % botMaterials.Length];
            }

            var bot = new PreviewBot { Id = id, Body = body.transform, Position = Flat(spawn.position) };
            bot.Brain = new BombBot(id * 7919, Time.fixedDeltaTime, _difficulty, () => See(bot), () => SeeBomb(bot));
            return bot;
        }

        private BotSnapshot See(PreviewBot self)
        {
            var rivals = _bots.Where(b => b != self && _rules.IsAlive(b.Id)).Select(b => b.Position).ToList();
            CharacterAction action = _rules.IsAlive(self.Id) ? CharacterAction.Normal : CharacterAction.Eliminated;
            return new BotSnapshot(self.Position, action, rivals, settings.ArenaHalfSize);
        }

        private BombView SeeBomb(PreviewBot self)
        {
            bool active = _rules.State != BombState.Waiting;
            bool mine = _rules.State == BombState.Held && _rules.Holder == self.Id;
            return new BombView(active, mine, mine && _rules.CanPass(_tick), CurrentBombPosition(), _rules.DangerLevel(_tick));
        }

        private Vector2 CurrentBombPosition()
        {
            return _rules.State == BombState.Held ? _bots[_rules.Holder - 1].Position : _bombPosition;
        }

        private void FixedUpdate()
        {
            if (_rules == null || _rules.IsFinished)
            {
                return;
            }

            float dt = Time.fixedDeltaTime;
            _tick++;
            float half = settings.ArenaHalfSize;

            foreach (PreviewBot bot in _bots.Where(b => _rules.IsAlive(b.Id)))
            {
                InputFrame input = bot.Brain.ReadFrame();
                bool carrying = _rules.State == BombState.Held && _rules.Holder == bot.Id;
                float speed = moveSpeed * (carrying ? settings.CarrierSpeedMultiplier : 1f);
                if (input.Move.sqrMagnitude > 0.01f)
                {
                    bot.Facing = input.Move.normalized;
                }

                bot.Position = PushOutOfPillars(bot.Position + input.Move * (speed * dt));
                bot.Position = new Vector2(Mathf.Clamp(bot.Position.x, -half, half), Mathf.Clamp(bot.Position.y, -half, half));

                // Tuşu bırakınca fırlatır (bekleme süresi bittiyse).
                if (!input.GrabHeld && bot.GrabWasHeld && _rules.Throw(bot.Id, _tick))
                {
                    _bombPosition = bot.Position + bot.Facing * 0.6f;
                    _bombVelocity = bot.Facing * throwSpeed;
                    _flightLeft = throwFlightSeconds;
                    Debug.Log($"[Sıcak Bomba önizleme] Bot {bot.Id} bombayı fırlattı.");
                }

                bot.GrabWasHeld = input.GrabHeld;
                bot.Body.position = new Vector3(bot.Position.x, 1f, bot.Position.y);
            }

            UpdateBombAndContacts(dt, half);
            _rules.Advance(_tick, NearestToBomb);
            DrawBomb();

            if (_rules.IsFinished)
            {
                string ranking = string.Join(", ", _rules.BuildRanking().OrderBy(p => p.Place)
                    .Select(p => $"{p.Place}. Bot {p.PlayerId} (+{p.Points})"));
                Debug.Log($"[Sıcak Bomba önizleme] Tur bitti ({_tick * dt:F1}. sn): {ranking}");
            }
        }

        private void UpdateBombAndContacts(float dt, float half)
        {
            float touch = settings.TouchDistance;
            if (_rules.State == BombState.Loose)
            {
                if (_flightLeft > 0f)
                {
                    _bombPosition += _bombVelocity * dt;
                    _bombPosition = new Vector2(Mathf.Clamp(_bombPosition.x, -half, half), Mathf.Clamp(_bombPosition.y, -half, half));
                    _flightLeft -= dt;
                }

                foreach (PreviewBot bot in _bots.Where(b => _rules.IsAlive(b.Id)))
                {
                    if (Vector2.Distance(bot.Position, _bombPosition) < touch && _rules.LooseBombTouched(bot.Id, _tick))
                    {
                        Debug.Log($"[Sıcak Bomba önizleme] Bot {bot.Id} bombayı kaptı.");
                        break;
                    }
                }
            }
            else if (_rules.State == BombState.Held)
            {
                PreviewBot holder = _bots[_rules.Holder - 1];
                foreach (PreviewBot bot in _bots.Where(b => b != holder && _rules.IsAlive(b.Id)))
                {
                    if (Vector2.Distance(bot.Position, holder.Position) < touch && _rules.Touch(holder.Id, bot.Id, _tick))
                    {
                        break;
                    }
                }
            }
        }

        private int NearestToBomb()
        {
            return _bots.Where(b => _rules.IsAlive(b.Id))
                .OrderBy(b => Vector2.Distance(b.Position, _bombPosition)).Select(b => b.Id).DefaultIfEmpty(-1).First();
        }

        private void DrawBomb()
        {
            bool visible = _rules.State != BombState.Waiting;
            bomb.gameObject.SetActive(visible);
            if (!visible)
            {
                return;
            }

            Vector2 p = CurrentBombPosition();
            bomb.position = _rules.State == BombState.Held ? new Vector3(p.x, 2.5f, p.y) : new Vector3(p.x, 0.4f, p.y);
            // Tehlike seviyesi arttıkça daha hızlı kırmızı yanıp söner (tik-tak sesinin görsel karşılığı).
            int level = _rules.DangerLevel(_tick);
            float rate = 1.5f + level * 2.5f;
            bool red = Mathf.Repeat(_tick * Time.fixedDeltaTime * rate, 1f) < 0.5f;
            _bombRenderer.material.color = red && level > 0 ? Color.red : new Color(0.15f, 0.15f, 0.15f);
        }

        private Vector2 PushOutOfPillars(Vector2 position)
        {
            if (pillars == null)
            {
                return position;
            }

            foreach (Transform pillar in pillars)
            {
                Vector2 center = Flat(pillar.position);
                Vector2 offset = position - center;
                if (offset.magnitude < pillarRadius)
                {
                    position = center + (offset.sqrMagnitude > 0.0001f ? offset.normalized : Vector2.right) * pillarRadius;
                }
            }

            return position;
        }

        private static Vector2 Flat(Vector3 position) => new Vector2(position.x, position.z);
    }
}
