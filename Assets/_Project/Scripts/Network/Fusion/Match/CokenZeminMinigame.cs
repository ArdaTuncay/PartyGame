using System.Collections.Generic;
using System.Linq;
using Fusion;
using Kaos.Bots;
using Kaos.Minigames.CokenZemin;
using Kaos.Network.Grab;
using Kaos.Network.Spike;
using Kaos.Player;
using UnityEngine;

namespace Kaos.Network.Match
{
    /// <summary>
    /// Çöken Zemin'in ağ sürümü (F06 Adım 2-3). Kurallar hazır saf sınıftan (CokenZeminRules) gelir: yerdeki oyuncunun
    /// bastığı karo titrer ve çöker, üst kattan düşen alt kata iner, en alttan düşen elenir.
    /// Karolar ayrı ağ nesnesi değildir (F06 tasarım): host her karonun titremeye başladığı tick'i tek bir
    /// [Networked] diziye yazar; her bilgisayar bu diziden kendi ızgarasını kurar ve karoları aynı tick'te titretip düşürür.
    /// </summary>
    public sealed class CokenZeminMinigame : MinigameBase
    {
        /// <summary>En büyük ızgara: 20 × 20 karo × 3 kat (CokenZeminSettings sınırları).</summary>
        private const int MaxTiles = 1200;

        [SerializeField] private CokenZeminSettings settings;
        [SerializeField] private TileFloor floor;

        /// <summary>Karo başına titremeye başladığı tick (0 = sağlam). Çökme zamanı buradan hesaplanır.</summary>
        [Networked, Capacity(MaxTiles)] private NetworkArray<int> TileTrembleTick => default;

        private CokenZeminRules _rules;   // Yalnızca host'ta.
        private TileGrid _view;           // İstemcide ağ dizisinden kurulan ızgara (görünüm için).

        protected override bool UsesDefaultEndCondition => false;

        protected override void OnSetup()
        {
            if (settings == null || floor == null)
            {
                Debug.LogError("CokenZeminMinigame: Inspector'da bağlanmamış alan var.", this);
                return;
            }

            if (new TileGrid(settings, 1f).TileCount > MaxTiles)
            {
                Debug.LogError($"CokenZeminMinigame: ızgara {MaxTiles} karodan büyük olamaz.", this);
            }

            _view = new TileGrid(settings, Runner.DeltaTime);
        }

        protected override void OnBegin(IReadOnlyList<int> participants)
        {
            _rules = new CokenZeminRules(settings, participants, Definition != null ? Definition.TimeLimitSeconds : 0f,
                Runner.DeltaTime, Runner.Tick.Raw);

            // Karakteri olmayan oyuncu (ör. sahne yüklenirken koptu) baştan elenmiş sayılır; yoksa tur bitmez.
            var withBody = new HashSet<int>(Characters().Select(c => c.PlayerId));
            foreach (int id in participants.Where(id => !withBody.Contains(id)))
            {
                _rules.EliminateDisconnected(id, Runner.Tick.Raw);
            }
        }

        protected override void OnTick()
        {
            int tick = Runner.Tick.Raw;
            _rules.Advance(tick);

            List<int> fallen = null;
            foreach (PlayerCharacterKcc character in Characters())
            {
                if (_rules.ReportPlayer(character.PlayerId, character.transform.position, character.IsGrounded, tick))
                {
                    (fallen ??= new List<int>()).Add(character.PlayerId);
                    Runner.Despawn(character.Object);
                }
            }

            // Aynı adımda düşenler aynı sırayı paylaşır: ayakta kalanların hemen arkası.
            if (fallen != null)
            {
                int place = _rules.Alive.Count + 1;
                foreach (int id in fallen)
                {
                    AnnounceElimination(id, place);
                }
            }

            PublishTiles();
            // Çarpışmalar simülasyon adımında da güncel olsun (çöken karo hemen geçirgen).
            floor.Apply(_rules.Grid, tick);

            if (_rules.IsFinished)
            {
                Finish(_rules.BuildRanking());
            }
        }

        /// <summary>Host: yeni titremeye başlayan karoları ağ dizisine yazar.</summary>
        private void PublishTiles()
        {
            TileGrid grid = _rules.Grid;
            for (int tile = 0; tile < grid.TileCount && tile < MaxTiles; tile++)
            {
                if (grid.GetState(tile) != TileState.Solid && TileTrembleTick[tile] == 0)
                {
                    TileTrembleTick.Set(tile, grid.TrembleStartTick(tile));
                }
            }
        }

        /// <summary>Bu bilgisayarın oyuncusunun karakterinin yüksekliği (elendiyse ya da yoksa null: tüm katlar görünür).</summary>
        private static float? LocalViewerHeight()
        {
            foreach (PlayerCharacterKcc body in Characters())
            {
                if (body.HasInputAuthority)
                {
                    return body.transform.position.y;
                }
            }

            return null;
        }

        public override void Render()
        {
            if (floor == null)
            {
                return;
            }

            int tick = Runner.Tick.Raw;
            floor.SetViewer(LocalViewerHeight()); // Alt kata düşünce üstteki katlar saydamlaşır (yalnızca bu ekranda).
            if (_rules != null)
            {
                floor.Apply(_rules.Grid, tick);
                return;
            }

            if (_view == null)
            {
                return;
            }

            // İstemci: ağ dizisindeki titremeleri kendi ızgarasına işler, sonra zamanı ilerletir.
            for (int tile = 0; tile < _view.TileCount && tile < MaxTiles; tile++)
            {
                int start = TileTrembleTick[tile];
                if (start != 0 && _view.GetState(tile) == TileState.Solid)
                {
                    _view.StepOn(tile, start);
                }
            }

            _view.Advance(tick);
            floor.Apply(_view, tick);
        }

        public override ICharacterInputSource CreateBotBrain(int botId, PlayerCharacterKcc body)
        {
            MatchManager match = MatchManager.Instance;
            var grab = body.GetComponent<PlayerGrab>();
            BotDifficulty difficulty = match != null ? match.CurrentBotDifficulty : null;
            if (_rules == null || grab == null || grab.Settings == null || difficulty == null)
            {
                return null;
            }

            int seed = unchecked(botId * 7919 + Runner.Tick.Raw);
            return new FloorBot(seed, Runner.DeltaTime, _rules.Grid, grab.Settings, difficulty, () => See(body, grab));
        }

        /// <summary>Botun gördüğü dünya: kendisi, ayaktaki rakipler, ayak yüksekliği (hangi katta olduğu).</summary>
        private BotSnapshot See(PlayerCharacterKcc body, PlayerGrab grab)
        {
            List<Vector2> rivals = Characters()
                .Where(c => c != body && _rules.IsAlive(c.PlayerId))
                .Select(c => Flat(c.transform.position))
                .ToList();
            Vector3 position = body.transform.position;
            return new BotSnapshot(Flat(position), grab.Action, rivals, 0f, position.y);
        }

        private static IEnumerable<PlayerCharacterKcc> Characters()
        {
            return FindObjectsByType<PlayerCharacterKcc>(FindObjectsSortMode.None)
                .Where(c => c.Object != null && c.Object.IsValid && c.PlayerId != 0);
        }
    }
}
