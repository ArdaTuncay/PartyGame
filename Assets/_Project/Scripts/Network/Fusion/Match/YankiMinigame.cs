using System.Collections.Generic;
using System.Linq;
using Fusion;
using Kaos.Bots;
using Kaos.Minigames.Yanki;
using Kaos.Network.Grab;
using Kaos.Network.Spike;
using Kaos.Player;
using UnityEngine;

namespace Kaos.Network.Match
{
    /// <summary>
    /// Yankı'nın ağ sürümü (F15). Sabit yuvarlak platform; herkesin yürüyüşü kaydedilir, her döngüde (8 sn) son döngünün
    /// yürüyüşleri hayalet olarak oynar ve değdiği oyuncuyu savurur; platformdan düşen elenir, son kalan kazanır.
    /// Kayıt, hayalet doğurma ve savurma yalnızca host'ta; hayaletler herkese NetworkTransform'la görünür.
    /// Elenme ve sıralama MinigameBase'in varsayılan akışındadır (düşme sırası, süre dolunca kalanlar ortak 1.).
    /// </summary>
    public sealed class YankiMinigame : MinigameBase
    {
        [SerializeField] private YankiSettings settings;

        [Tooltip("Hayalet prefab'ı (NetworkObject + NetworkTransform + YankiGhost).")]
        [SerializeField] private NetworkObject ghostPrefab;

        private YankiRules _rules;
        private readonly List<YankiGhost> _ghosts = new List<YankiGhost>();

        protected override void OnBegin(IReadOnlyList<int> participants)
        {
            if (settings == null || ghostPrefab == null)
            {
                Debug.LogError("YankiMinigame: Inspector'da bağlanmamış alan var.", this);
                return;
            }

            _rules = new YankiRules(settings, Runner.DeltaTime, Runner.Tick.Raw);

            // Karakteri olmayan oyuncu (ör. sahne yüklenirken koptu) baştan elenmiş sayılır; yoksa tur bitmez.
            var withBody = new HashSet<int>(Characters().Select(c => c.PlayerId));
            foreach (int id in participants.Where(id => !withBody.Contains(id)))
            {
                Eliminate(id);
            }
        }

        /// <summary>Süre dolunca ayakta kalanlar arasında hayalete en az çarpılan önde (duvar yıkılmadığı için beraberlik çok çıkıyordu).</summary>
        protected override IReadOnlyList<Kaos.Match.PlayerPlacement> BuildRanking(bool timeUp)
        {
            IReadOnlyList<Kaos.Match.PlayerPlacement> ranking = base.BuildRanking(timeUp);
            return timeUp && _rules != null ? Kaos.Minigames.Yanki.YankiRules.BreakSurvivorTies(ranking, _rules.HitsOf) : ranking;
        }

        protected override void OnTick()
        {
            if (_rules == null)
            {
                return;
            }

            int tick = Runner.Tick.Raw;
            List<PlayerCharacterKcc> bodies = Characters().Where(c => Tracker.IsAlive(c.PlayerId)).ToList();

            // Kayıt ve düşme. Bu adımda kaldırılan karakterin bilgisine bir daha dokunulmaz (kaldırılmış ağ nesnesi okunamaz).
            List<int> fallen = null;
            var standing = new List<PlayerCharacterKcc>(bodies.Count);
            foreach (PlayerCharacterKcc body in bodies)
            {
                int id = body.PlayerId;
                _rules.Record(id, tick, body.transform.position);
                if (body.transform.position.y < settings.EliminationHeight && Eliminate(id))
                {
                    (fallen ??= new List<int>()).Add(id);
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

            foreach (GhostPath path in _rules.TakeGhosts(tick, Tracker.Alive))
            {
                SpawnGhost(path);
            }

            ApplyGhostHits(standing, tick);
        }

        private void SpawnGhost(GhostPath path)
        {
            MatchManager match = MatchManager.Instance;
            int slot = match != null ? Mathf.Max(0, match.SlotOf(path.OwnerId)) : 0;
            NetworkObject obj = Runner.Spawn(ghostPrefab, path.Points[0], Quaternion.identity, PlayerRef.None,
                (runner, spawned) => spawned.GetComponent<YankiGhost>().InitHost(path, slot));
            if (obj != null)
            {
                _ghosts.Add(obj.GetComponent<YankiGhost>());
            }
        }

        private void ApplyGhostHits(List<PlayerCharacterKcc> list, int tick)
        {
            _ghosts.RemoveAll(g => g == null || g.Object == null || !g.Object.IsValid);
            foreach (YankiGhost ghost in _ghosts)
            {
                int ghostKey = unchecked((int)ghost.Object.Id.Raw);
                foreach (PlayerCharacterKcc body in list)
                {
                    Vector3 playerPosition = body.transform.position;
                    if (_rules.TryHit(ghostKey, body.PlayerId, ghost.Position, playerPosition, tick))
                    {
                        body.ApplyKnockback(_rules.HitVelocity(ghost.Velocity, ghost.Position, playerPosition));
                    }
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

        /// <summary>Botun gördüğü dünya: kendisi, ayaktaki rakipler, sabit platformun yarıçapı (hayaletleri görmez).</summary>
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
