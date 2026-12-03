using System.Collections.Generic;
using Fusion;
using Kaos.Match;
using Kaos.Minigames;
using Kaos.Network.Spike;
using Kaos.Player;
using UnityEngine;

namespace Kaos.Network.Match
{
    /// <summary>
    /// Her mini oyunun ortak tabanı (F04 Bölüm 5): Hazırlık → Başlangıç → Eleme → Bitiş koşulu → Sıralama raporu.
    /// Mini oyun sahnesinde bir sahne ağ nesnesi olarak durur. Mantığı yalnızca host işletir; sonucu MatchManager alır.
    /// Yeni mini oyun = yeni sahne + yeni MinigameDefinition + bu sınıftan türeyen bir sınıf.
    /// Varsayılan bitiş "son kalan kazanır" (EliminationTracker) ve tanımdaki süre sınırıdır; türeyen sınıf değiştirebilir.
    /// </summary>
    public abstract class MinigameBase : NetworkBehaviour
    {
        [SerializeField] private MinigameDefinition definition;

        private const int MaxSlots = 4;

        /// <summary>Koltuk başına elenme sırası (0 = elenmedi). Herkes okur; elenen "Elendin — X. sıra" görür.</summary>
        [Networked, Capacity(MaxSlots)] private NetworkArray<int> SlotEliminatedPlace => default;

        private bool _begun;
        private IReadOnlyList<PlayerPlacement> _result;

        public MinigameDefinition Definition => definition;

        /// <summary>Oyun başladığından beri geçen süre (herkeste aynı; arayüzdeki kalan süre için).</summary>
        [Networked] public float PlayElapsed { get; private set; }

        /// <summary>Kalan süre (sn); mini oyunun süre sınırı yoksa -1. Her bilgisayarda okunabilir.</summary>
        public float RemainingSeconds =>
            definition != null && definition.HasTimeLimit
                ? Mathf.Max(0f, TimeLimit - PlayElapsed)
                : -1f;

        /// <summary>
        /// Bu turun süre sınırı (sn): tanımdaki süre × özel kural "Süre" çarpanı (B3); sınır yoksa 0.
        /// Herkes aynı ağ alanından okuduğu için her bilgisayarda aynıdır.
        /// </summary>
        public float TimeLimit =>
            definition != null && definition.HasTimeLimit
                ? definition.TimeLimitSeconds * (MatchManager.Instance != null ? MatchManager.Instance.RuleTimeScale : 1f)
                : 0f;

        /// <summary>Oyun başladığından beri geçen süre (sn, yalnızca host'ta).</summary>
        protected float Elapsed { get; private set; }

        /// <summary>Bu turun oyuncuları ve elemeleri (yalnızca host'ta, oyun başlayınca kurulur).</summary>
        protected EliminationTracker Tracker { get; private set; }

        protected bool IsRunning => _begun && _result == null;

        /// <summary>Oyun başladı ve henüz bitmedi mi (botlar yalnızca bu sırada oynar)?</summary>
        public bool IsPlaying => IsRunning;

        /// <summary>
        /// Bu mini oyunun bot beyni (F04 Adım 8 / F08). Host'ta bot karakteri her ağ adımında bundan girdi okur;
        /// insanla aynı InputFrame'i üretir, aynı kurallarla oynar. Bot yoksa null (karakter hareketsiz durur).
        /// </summary>
        public virtual ICharacterInputSource CreateBotBrain(int botId, PlayerCharacterKcc body) => null;

        /// <summary>Bu kimlik, oyuncu olmayan ve host'ta yönetilen bir NPC mi (ör. Kalabalık'ın kalabalığı)? Yalnızca host sorar.</summary>
        public virtual bool IsNpc(int playerId) => false;

        /// <summary>NPC karakterinin beyni (host).</summary>
        public virtual ICharacterInputSource CreateNpcBrain(int npcId, PlayerCharacterKcc body) => null;

        /// <summary>Doluysa bu mini oyunda tüm karakterler (oyuncu, bot, NPC) bu malzemeyle görünür (ör. Kalabalık). Her bilgisayarda aynı.</summary>
        public virtual Material UniformLook => null;

        /// <summary>Düşen (boşluğa uçan) karakter doğduğu yere geri konur mu (elemesiz oyunlar, ör. Kaos Koşusu)?</summary>
        public virtual bool RespawnsFallen => false;

        /// <summary>
        /// Düşen karakterin geri konacağı yer; null ise doğduğu yer. Host'ta ve tahmin yapan istemcide aynı sonucu vermeli
        /// (yalnızca ağdaki durumdan hesaplanır; ör. Kaos Koşusu'nda ulaşılan son kontrol noktası).
        /// </summary>
        public virtual Vector3? RespawnPosition(PlayerCharacterKcc body) => null;

        /// <summary>Bu mini oyunda karakterlerin başındaki isim etiketleri gizlenir mi?</summary>
        public virtual bool HidesNameTags => false;

        /// <summary>
        /// Bu oyuncunun Tut tuşunu mini oyun mu kullanıyor (ör. Sıcak Bomba'da bombayı taşıyan fırlatır)?
        /// Host ve istemcide aynı sonucu vermeli (ağ durumundan okunur); true ise tut-fırlat bu tuşu görmez.
        /// </summary>
        public virtual bool CapturesGrab(int playerId) => false;

        /// <summary>Host: mini oyunun kullandığı Tut tuşunun bu adımdaki durumu (basılı mı).</summary>
        public virtual void OnCapturedGrab(PlayerCharacterKcc body, bool grabHeld) { }

        /// <summary>Tur başında botların Tut tuşunu kullanmadığı süre (sn). Denge için mini oyun değiştirebilir.</summary>
        public virtual float BotGrabDelaySeconds => 1f;

        /// <summary>Koşma hızı çarpanı (ör. bombayı taşıyan biraz hızlı). Host ve istemcide aynı olmalı.</summary>
        public virtual float SpeedMultiplier(int playerId) => 1f;

        /// <summary>Dünya konumunu bot düzlemine (x, z) çevirir.</summary>
        protected static Vector2 Flat(Vector3 position) => new Vector2(position.x, position.z);

        /// <summary>
        /// Varsayılan bitiş (son kalan / tanımdaki süre) kullanılsın mı? Kendi kural sınıfı olan mini oyun (ör. ani ölümlü
        /// İtiş Ringi) false verip Finish'i kendisi çağırır.
        /// </summary>
        protected virtual bool UsesDefaultEndCondition => true;

        public override void Spawned()
        {
            MatchManager.RegisterMinigame(this);
            OnSetup();
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            MatchManager.UnregisterMinigame(this);
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority || _result != null)
            {
                return;
            }

            MatchManager match = MatchManager.Instance;
            if (match == null || match.State != MatchState.Playing)
            {
                return;
            }

            if (!_begun)
            {
                _begun = true;
                Elapsed = 0f;
                Tracker = new EliminationTracker(match.Participants);
                OnBegin(match.Participants);
            }

            Elapsed += Runner.DeltaTime;
            PlayElapsed = Elapsed;
            OnTick();
            if (_result != null)
            {
                return; // OnTick içinde Finish çağrıldı.
            }

            if (!UsesDefaultEndCondition)
            {
                return;
            }

            bool timeUp = definition != null && definition.HasTimeLimit && Elapsed >= TimeLimit;
            if (Tracker.IsFinished(timeUp))
            {
                Finish(BuildRanking(timeUp));
            }
        }

        /// <summary>Sonuç hazırsa verir (MatchManager host'ta her tick sorar).</summary>
        public bool TryTakeResult(out IReadOnlyList<PlayerPlacement> result)
        {
            result = _result;
            return result != null;
        }

        /// <summary>Hazırlık: sahne yüklenince (harita, yerleşim). Host ve istemcide çalışır.</summary>
        protected virtual void OnSetup() { }

        /// <summary>Başlangıç: geri sayım bitince, yalnızca host'ta.</summary>
        protected virtual void OnBegin(IReadOnlyList<int> participants) { }

        /// <summary>Oyun sürerken her ağ adımında, yalnızca host'ta.</summary>
        protected virtual void OnTick() { }

        /// <summary>Sıralama raporu. Varsayılan: ayakta kalanlar ortak 1., sonra en geç elenenden en erkene.</summary>
        protected virtual IReadOnlyList<PlayerPlacement> BuildRanking(bool timeUp) => Tracker.BuildRanking();

        /// <summary>Oyuncu eleme (aynı tick'te elenenler aynı sırayı paylaşır).</summary>
        protected bool Eliminate(int playerId)
        {
            return Tracker.AcceptsElimination(Runner.Tick, false) && Tracker.Eliminate(playerId, Runner.Tick);
        }

        /// <summary>Elenen oyuncunun sırasını herkese duyurur (yalnızca host).</summary>
        protected void AnnounceElimination(int playerId, int place)
        {
            MatchManager match = MatchManager.Instance;
            int slot = match != null ? match.SlotOf(playerId) : -1;
            if (slot >= 0 && slot < MaxSlots)
            {
                SlotEliminatedPlace.Set(slot, place);
            }
        }

        /// <summary>Bu oyuncu bu turda elendiyse sırası, elenmediyse 0 (herkes okuyabilir).</summary>
        public int EliminationPlaceOf(int playerId)
        {
            MatchManager match = MatchManager.Instance;
            int slot = match != null ? match.SlotOf(playerId) : -1;
            return Object != null && Object.IsValid && slot >= 0 && slot < MaxSlots ? SlotEliminatedPlace[slot] : 0;
        }

        /// <summary>Oyunu kendi sıralamasıyla bitirir (bitiş koşulunu kendisi yöneten mini oyunlar için).</summary>
        protected void Finish(IReadOnlyList<PlayerPlacement> ranking)
        {
            _result = ranking;
        }
    }
}
