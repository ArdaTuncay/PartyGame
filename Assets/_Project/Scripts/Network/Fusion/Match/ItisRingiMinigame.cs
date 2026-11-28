using System.Collections.Generic;
using System.Linq;
using Fusion;
using Kaos.Minigames.ItisRingi;
using Kaos.Network.Spike;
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

            foreach (PlayerCharacterKcc character in Characters())
            {
                if (_rules.ReportHeight(character.PlayerId, character.transform.position.y, Runner.Tick))
                {
                    Runner.Despawn(character.Object);
                }
            }

            if (_rules.IsFinished)
            {
                Finish(_rules.BuildRanking());
            }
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
