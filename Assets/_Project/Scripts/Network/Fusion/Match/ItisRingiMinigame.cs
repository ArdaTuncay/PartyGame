using System.Collections.Generic;
using System.Linq;
using Fusion;
using Kaos.Bots;
using Kaos.Minigames.ItisRingi;
using Kaos.Network.Grab;
using Kaos.Network.Spike;
using Kaos.Player;
using UnityEngine;

namespace Kaos.Network.Match
{
    /// <summary>
    /// İtiş Ringi'nin ağ sürümü (F05 Adım 2). Kurallar hazır saf sınıftan (ItisRingiRules) gelir: halkalar takvimle düşer,
    /// elenme yüksekliğinin altına inen elenir, süre dolunca ani ölüm (ortadaki daire de düşer).
    /// Host her tick karakterlerin yüksekliğini bildirir; geçen süre [Networked] olduğu için platform her bilgisayarda
    /// aynı anda titrer ve düşer. Elenen karakter kaldırılır.
    /// </summary>
    public sealed class ItisRingiMinigame : MinigameBase
    {
        [SerializeField] private ItisRingiSettings settings;
        [SerializeField] private RingPlatform platform;

        [Networked] private float RoundElapsed { get; set; }

        private ItisRingiRules _rules;

        protected override bool UsesDefaultEndCondition => false;

        /// <summary>Ani ölümde ortadaki dairenin düştüğü an (her bilgisayar aynı hesaplar).</summary>
        private float CenterFallTime =>
            settings != null && settings.SuddenDeath && Definition != null && Definition.HasTimeLimit
                ? Definition.TimeLimitSeconds
                : float.PositiveInfinity;

        protected override void OnBegin(IReadOnlyList<int> participants)
        {
            _rules = new ItisRingiRules(settings, participants, Definition != null ? Definition.TimeLimitSeconds : 0f);

            // Karakteri olmayan oyuncu (ör. sahne yüklenirken koptu) baştan elenmiş sayılır; yoksa tur bitmez.
            var withBody = new HashSet<int>(Characters().Select(c => c.PlayerId));
            foreach (int id in participants.Where(id => !withBody.Contains(id)))
            {
                _rules.EliminateDisconnected(id, Runner.Tick);
            }
        }

        protected override void OnTick()
        {
            _rules.Advance(Runner.DeltaTime);
            RoundElapsed = _rules.Elapsed;

            List<int> fallen = null;
            foreach (PlayerCharacterKcc character in Characters())
            {
                if (_rules.ReportHeight(character.PlayerId, character.transform.position.y, Runner.Tick))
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

            if (_rules.IsFinished)
            {
                Finish(_rules.BuildRanking());
            }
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
            return new RingBot(seed, Runner.DeltaTime, grab.Settings, difficulty, () => See(body, grab));
        }

        /// <summary>Botun gördüğü dünya: kendisi, ayaktaki rakipler, güvenli yarıçap (titreyen halkanın içi).</summary>
        private BotSnapshot See(PlayerCharacterKcc body, PlayerGrab grab)
        {
            List<Vector2> rivals = Characters()
                .Where(c => c != body && _rules.IsAlive(c.PlayerId))
                .Select(c => Flat(c.transform.position))
                .ToList();
            return new BotSnapshot(Flat(body.transform.position), grab.Action, rivals, _rules.SafeRadius(_rules.Elapsed));
        }

        public override void Render()
        {
            if (platform != null)
            {
                platform.Apply(RoundElapsed, CenterFallTime);
            }
        }

        private static IEnumerable<PlayerCharacterKcc> Characters()
        {
            return FindObjectsByType<PlayerCharacterKcc>(FindObjectsSortMode.None)
                .Where(c => c.Object != null && c.Object.IsValid && c.PlayerId != 0);
        }
    }
}
