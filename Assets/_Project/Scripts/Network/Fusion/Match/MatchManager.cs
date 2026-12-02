using System.Collections.Generic;
using System.Linq;
using Fusion;
using Kaos.Board;
using Kaos.Bots;
using Kaos.Match;
using Kaos.Minigames;
using UnityEngine;

namespace Kaos.Network.Match
{
    /// <summary>
    /// Maçın ağdaki yöneticisi (F04 Adım 5). Kuralları host'ta MatchFlow (durum makinesi) ve LobbyState işletir;
    /// bu sınıf sonuçlarını [Networked] alanlara yazar, istemciler ekranlarını bunlara göre değiştirir.
    /// Puanı ve sıralamayı yalnızca host hesaplar (F04 sık hatalar). Sahneler arasında kalıcıdır.
    /// Tanıtım başlarken mini oyun sahnesini, maç bitip lobiye dönülünce merkez sahneyi host yükler; herkes takip eder.
    /// Karakterler her sahnede yeniden doğar (PlayerSpawner). Karar: docs/kararlar/2026-11-28_mac_akisi_ag.md
    /// </summary>
    public sealed class MatchManager : NetworkBehaviour, IPlayerJoined, IPlayerLeft
    {
        public const int MaxSlots = MatchFlowSettings.MaxPlayers;

        [SerializeField] private MatchFlowSettings settings;

        [Tooltip("Maçta oynanabilen mini oyunlar. Sıra numarası ağda gönderilir; listeyi herkes aynı tutar.")]
        [SerializeField] private MinigameDefinition[] minigames;

        [Tooltip("Lobi/merkez sahnesi (Build listesinde olmalı). Maç bitip lobiye dönülünce yüklenir.")]
        [SerializeField] private string hubSceneName = "Sandbox";

        [Tooltip("Kaos Turnuvası masa sahnesi (Build listesinde olmalı). Masa modunda her turun başında yüklenir.")]
        [SerializeField] private string boardSceneName = "KaosTurnuvasi";

        [Tooltip("Boş koltuklar botla doldurulsun mu (lobi varsayılanı). Botların karakteri F08'de gelecek.")]
        [SerializeField] private bool fillWithBots = true;

        [Tooltip("Bot zorlukları: Kolay, Orta, Zor sırasıyla (BotLevel ile aynı sıra).")]
        [SerializeField] private BotDifficulty[] botDifficulties;

        private static MinigameBase _activeMinigame;

        // Yalnızca host'ta: maç sırasında çıkan insanlar. Karar (a): yerlerine bot oynar, puanları korunur;
        // lobiye dönünce koltukları boşalır ve bot doldurur.
        private readonly HashSet<int> _departed = new HashSet<int>();

        // Yalnızca host'ta.
        private MatchFlow _flow;
        private LobbyState _lobby;
        private BoardGame _board;
        private readonly RejoinRegistry _rejoin = new RejoinRegistry();

        /// <summary>Geri dönen oyuncunun yeni bağlantı numarası → maçtaki eski kimliği (F19.2). Herkes okur.</summary>
        [Networked, Capacity(8)] private NetworkDictionary<int, int> Aliases => default;

        /// <summary>Bağlantı numarasını maç kimliğine çevirir (geri dönen oyuncu eski kimliğiyle sayılır).</summary>
        public int MatchIdOf(int connectionPlayerId) =>
            Object != null && Object.IsValid && Aliases.TryGet(connectionPlayerId, out int id) ? id : connectionPlayerId;

        /// <summary>Bu bilgisayarın oyuncusunun maç kimliği.</summary>
        public int LocalMatchId => Runner != null ? MatchIdOf(Runner.LocalPlayer.PlayerId) : 0;

        /// <summary>Ekranlar için kısayol: bu bilgisayarın oyuncusunun maç kimliği (maç yöneticisi yoksa 0).</summary>
        public static int LocalId => Instance != null ? Instance.LocalMatchId : 0;
        private bool _skipHubLoad;

        public static MatchManager Instance { get; private set; }

        [Networked] public MatchState State { get; private set; }
        [Networked] public float StateTimeRemaining { get; private set; }
        [Networked] public int RoundIndex { get; private set; }
        [Networked] public int RoundCount { get; private set; }
        [Networked] public int CurrentMinigame { get; private set; }
        [Networked] public NetworkBool IsTiebreakerRound { get; private set; }

        /// <summary>Koltuktaki oyuncu kimliği (0 = boş). İnsanlar Fusion oyuncu numarası, botlar 1001+.</summary>
        [Networked, Capacity(MaxSlots)] private NetworkArray<int> SlotPlayer => default;
        [Networked, Capacity(MaxSlots)] private NetworkArray<int> SlotTotalPoints => default;
        [Networked, Capacity(MaxSlots)] private NetworkArray<int> SlotStandingPlace => default;

        /// <summary>Son turdaki sıra (0 = son turda oynamadı).</summary>
        [Networked, Capacity(MaxSlots)] private NetworkArray<int> SlotRoundPlace => default;

        [Networked, Capacity(MaxSlots)] private NetworkArray<NetworkBool> SlotInRound => default;

        // ---- Lobi aynası (F04 Adım 7): host'un LobbyState'i, herkes okur (NetworkLobbyView). ----
        [Networked] public int LobbyHostId { get; private set; }
        [Networked] public int LobbyRoundCount { get; private set; }
        [Networked] public BotLevel LobbyBotLevel { get; private set; }

        /// <summary>Lobide kapatılan mini oyunlar (bit i = i. oyun kapalı; F15.1).</summary>
        [Networked] public int LobbyDisabledMinigames { get; private set; }

        /// <summary>Lobide Kaos Kuralları açık mı?</summary>
        [Networked] public NetworkBool LobbyChaosRules { get; private set; }

        /// <summary>Lobide seçili maç modu (Klasik / Kaos Turnuvası).</summary>
        [Networked] public MatchMode LobbyMode { get; private set; }

        /// <summary>Sürmekte olan (ya da son) maçın modu; ekranlar puan mı yıldız mı yazacağını buradan bilir.</summary>
        [Networked] public MatchMode ActiveMode { get; private set; }

        /// <summary>Demo sürümünde kilitli mini oyunlar ve en uzun maç (Aşama D).</summary>
        [Networked] public int LobbyLockedMinigames { get; private set; }
        [Networked] public int LobbyMaxRounds { get; private set; }

        /// <summary>Lobide seçili masa haritası (son değer rastgele) ve sürmekte olan maçın haritası.</summary>
        [Networked] public int LobbyBoardMap { get; private set; }
        [Networked] public int ActiveBoardMap { get; private set; }

        /// <summary>Lobide takım modu (B2) seçili mi?</summary>
        [Networked] public NetworkBool LobbyTeams { get; private set; }

        /// <summary>Bu maç takımlı mı oynanıyor (klasik, 4 oyuncu)? Lobide false.</summary>
        [Networked] public NetworkBool ActiveTeams { get; private set; }

        /// <summary>Lobideki özel kurallar (B3) ve maçta geçerli olanlar (lobide hepsi Normal).</summary>
        [Networked, Capacity(CustomRules.KindCount)] private NetworkArray<RuleLevel> LobbyRules => default;
        [Networked, Capacity(CustomRules.KindCount)] private NetworkArray<RuleLevel> ActiveRules => default;

        private readonly RuleLevel[] _matchRules = { RuleLevel.Normal, RuleLevel.Normal, RuleLevel.Normal };

        public RuleLevel LobbyRule(RuleKind kind) => (int)kind >= 0 && (int)kind < CustomRules.KindCount ? LobbyRules[(int)kind] : RuleLevel.Normal;

        public RuleLevel ActiveRule(RuleKind kind) => (int)kind >= 0 && (int)kind < CustomRules.KindCount ? ActiveRules[(int)kind] : RuleLevel.Normal;

        /// <summary>Özel kural: yerçekimi çarpanı (maç sırasında; lobide 1).</summary>
        public float RuleGravityScale => Object != null && Object.IsValid ? CustomRules.GravityScale(ActiveRule(RuleKind.Gravity)) : 1f;

        /// <summary>Özel kural: mini oyun süre sınırı çarpanı.</summary>
        public float RuleTimeScale => Object != null && Object.IsValid ? CustomRules.TimeScale(ActiveRule(RuleKind.Time)) : 1f;

        /// <summary>Takım modunda oyuncunun takımı (0 Kırmızı, 1 Mavi); takımsızsa -1. Takım, maçtaki koltuk sırasından gelir.</summary>
        public int TeamOf(int playerId)
        {
            if (Object == null || !Object.IsValid || !ActiveTeams)
            {
                return -1;
            }

            int slot = SlotOf(playerId);
            return slot < 0 ? -1 : TeamRanking.TeamOfIndex(slot);
        }

        /// <summary>Oyuncunun renk koltuğu: takım modunda takım rengi (Kırmızı = 0, Mavi = 1 koltuğunun rengi), değilse kendi koltuğu.</summary>
        public int ColorSlotOf(int playerId, int fallbackSlot)
        {
            int team = TeamOf(playerId);
            return team >= 0 ? team : fallbackSlot;
        }

        /// <summary>Şu anki turun Kaos Kuralı (herkes okur; hız ve puan çarpanı buna göre).</summary>
        [Networked] public RoundModifier CurrentModifier { get; private set; }

        /// <summary>Şu an oyun sürüyorsa koşma hızına uygulanacak Kaos Kuralı çarpanı (herkeste aynı).</summary>
        public float ModifierSpeedMultiplier => State == MatchState.Playing
            ? RoundModifiers.SpeedMultiplier(CurrentModifier) * CustomRules.SpeedScale(ActiveRule(RuleKind.Speed))
            : 1f;
        [Networked, Capacity(MaxSlots)] private NetworkArray<NetworkBool> SlotReady => default;

        // Kostümler (F12.5): oyuncu kimliği → kostüm paketi (CharacterLoadout.Pack). Her oyuncu kendi kostümünü gönderir;
        // host yalnızca parça sıralarını katalogla sınırlar (profil o oyuncunundur, host'tan gelmez). Botlara host rastgele kostüm verir.
        private const int LookCapacity = 16;
        [Networked, Capacity(LookCapacity)] private NetworkDictionary<int, int> PlayerLooks => default;
        private readonly System.Random _lookRandom = new System.Random();

        // Maçın yıldızları (ödüller): host sayar, final ekranı için ağa yazar (tür sırasıyla; 0 = ödül yok).
        [Networked, Capacity(MatchAwards.KindCount)] private NetworkArray<int> AwardPlayer => default;
        [Networked, Capacity(MatchAwards.KindCount)] private NetworkArray<int> AwardValue => default;
        private readonly MatchAwards _awards = new MatchAwards();

        /// <summary>Koltuktaki oyuncu (0 = boş). Lobide lobi sırası, maçta puan tablosu sırası.</summary>
        public int PlayerInSlot(int slot) => slot >= 0 && slot < MaxSlots ? SlotPlayer[slot] : 0;

        /// <summary>Koltuktaki oyuncu lobide hazır mı?</summary>
        public bool IsSlotReady(int slot) => slot >= 0 && slot < MaxSlots && SlotReady[slot];

        public IReadOnlyList<MinigameDefinition> Minigames => minigames;

        /// <summary>Bu turun oyuncuları (normal turda herkes, düelloda berabere kalan birinciler).</summary>
        public IReadOnlyList<int> Participants
        {
            get
            {
                var list = new List<int>();
                for (int i = 0; i < MaxSlots; i++)
                {
                    if (SlotPlayer[i] != 0 && SlotInRound[i])
                    {
                        list.Add(SlotPlayer[i]);
                    }
                }

                return list;
            }
        }

        /// <summary>Oyuncunun koltuk sırası (0-3); maçta değilse -1. Renk ve doğma noktası buna göre.</summary>
        public int SlotOf(int playerId)
        {
            for (int i = 0; i < MaxSlots; i++)
            {
                if (SlotPlayer[i] == playerId)
                {
                    return i;
                }
            }

            return -1;
        }

        public MinigameDefinition CurrentDefinition =>
            CurrentMinigame >= 0 && CurrentMinigame < minigames.Length ? minigames[CurrentMinigame] : null;

        /// <summary>Şu an yüklü sahnenin mini oyunu (yoksa null).</summary>
        public static MinigameBase ActiveMinigame => _activeMinigame;

        /// <summary>
        /// Bu kimliği bot mu oynatıyor (yalnızca host'ta anlamlı)? Gerçek botlar (1001+) ve maç sırasında çıkan oyuncular.
        /// </summary>
        public bool IsBotControlled(int playerId) =>
            playerId >= LobbyState.FirstBotId || _departed.Contains(playerId) ||
            (DebugAutoPlayHost && Runner != null && playerId == Runner.LocalPlayer.PlayerId);

        /// <summary>Lobide seçilen bot zorluğu (yalnızca host'ta anlamlı).</summary>
        public BotDifficulty CurrentBotDifficulty
        {
            get
            {
                int level = _lobby != null ? (int)_lobby.BotLevel : (int)BotLevel.Medium;
                return botDifficulties != null && level < botDifficulties.Length ? botDifficulties[level] : null;
            }
        }

        /// <summary>Kaos Turnuvası masa kuralları (yalnızca host'ta; masa modunda maç başlayınca kurulur, yoksa null).</summary>
        public BoardGame Board => _board;

        /// <summary>Lobideki bot zorluğu (yalnızca host'ta anlamlı).</summary>
        public BotLevel LobbyBotLevelOnHost => _lobby != null ? _lobby.BotLevel : BotLevel.Medium;

        internal static void RegisterMinigame(MinigameBase minigame) => _activeMinigame = minigame;

        internal static void UnregisterMinigame(MinigameBase minigame)
        {
            if (_activeMinigame == minigame)
            {
                _activeMinigame = null;
            }
        }

        public override void Spawned()
        {
            Instance = this;
            Runner.MakeDontDestroyOnLoad(gameObject);
            Kaos.Cosmetics.CosmeticService.LoadoutChanged += OnLocalLoadoutChanged;
            Kaos.Progress.ProfileService.Changed += OnProfileChanged;

            if (!HasStateAuthority)
            {
                SendLocalLoadout();
                return;
            }

            Grab.PlayerGrab.CharacterGrabbed += OnCharacterGrabbed;
            Grab.PlayerGrab.CharacterThrown += OnCharacterThrown;
            Grab.PlayerGrab.CharacterEscaped += OnCharacterEscaped;

            _flow = new MatchFlow(settings, minigames.Length, Random.Range(int.MinValue, int.MaxValue));
            _flow.StateChanged += OnFlowStateChanged;
            _lobby = new LobbyState(Runner.LocalPlayer.PlayerId, Mathf.Min(minigames.Length, LobbyState.MaxMinigames));
            // F15.1: lobide kapatılan oyunlar ve oyuncu sayısına uymayanlar (ör. 2 kişilik düelloda Gizli Av) seçilmez.
            _flow.MinigameFilter = (index, playerCount) =>
                _lobby.IsMinigameEnabled(index) && minigames[index] != null && minigames[index].SupportsPlayerCount(playerCount);
            foreach (PlayerRef player in Runner.ActivePlayers)
            {
                AddToLobby(player);
            }

            // Aşama D: demo derlemesinde 4 mini oyun ve en fazla 5 tur.
            _lobby.ApplyEdition(GameEdition.LockedMinigameMask(minigames.Select(m => m != null ? m.Id : string.Empty).ToList()),
                GameEdition.MaxRoundCount);

            RefillBots();
            SendLocalLoadout();
            Mirror();
        }

        private void OnLocalLoadoutChanged(Kaos.Cosmetics.CharacterLoadout loadout) => SendLocalLoadout();

        /// <summary>Profil değişti (unvan/zafer pozu seçildi ya da rozet açıldı): ek bilgi yeniden gönderilir.</summary>
        private void OnProfileChanged() => SendLocalLoadout();

        public override void Render()
        {
            // Ağdan bağımsız sistemler (Twitch oylaması) maçın durumunu buradan okur.
            MatchStateProbe.InSession = true;
            MatchStateProbe.Current = State;
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            MatchStateProbe.InSession = false;
            MatchStateProbe.Current = MatchState.Lobby;
            Kaos.Cosmetics.CosmeticService.LoadoutChanged -= OnLocalLoadoutChanged;
            Kaos.Progress.ProfileService.Changed -= OnProfileChanged;
            Grab.PlayerGrab.CharacterGrabbed -= OnCharacterGrabbed;
            Grab.PlayerGrab.CharacterThrown -= OnCharacterThrown;
            Grab.PlayerGrab.CharacterEscaped -= OnCharacterEscaped;
            if (Instance == this)
            {
                Instance = null;
            }
        }

        // ---------------- Host komutları ----------------

        /// <summary>Lobiden maçı başlatır (yalnızca host). Tur sayısı lobideki seçimdir.</summary>
        public bool TryStartMatch()
        {
            if (!HasStateAuthority || _flow.State != MatchState.Lobby || _lobby.Players.Count < MatchFlowSettings.MinPlayers)
            {
                return false;
            }

            _flow.ChaosRulesEnabled = _lobby.ChaosRules;
            _flow.ModifierOverride = Kaos.Streaming.TwitchVoting.TakeWinner; // C2: izleyiciler oyladıysa onların seçimi
            _awards.Clear();
            for (int i = 0; i < MatchAwards.KindCount; i++)
            {
                AwardPlayer.Set(i, 0);
                AwardValue.Set(i, 0);
            }

            if (_lobby.Mode == MatchMode.Board)
            {
                int map = _lobby.BoardMap >= BoardMaps.Count ? Random.Range(0, BoardMaps.Count) : _lobby.BoardMap;
                ActiveBoardMap = map;
                _board = new BoardGame(BoardMaps.Create(map), _lobby.Players, Random.Range(int.MinValue, int.MaxValue));
                // Masada takım modu: takımın sırası iki üyenin yıldız + altın toplamına göre.
                IMatchRanking ranking = _lobby.Teams && _lobby.Players.Count == TeamRanking.RequiredPlayers
                    ? new TeamBoardRanking(_board)
                    : (IMatchRanking)_board;
                _flow.StartMatch(_lobby.Players, _lobby.RoundCount, MatchMode.Board, ranking);
            }
            else
            {
                _board = null;
                _flow.StartMatch(_lobby.Players, _lobby.RoundCount, MatchMode.Classic, null, _lobby.Teams);
            }

            for (int k = 0; k < CustomRules.KindCount; k++)
            {
                _matchRules[k] = _lobby.RuleOf((RuleKind)k);
            }

            Mirror();
            return true;
        }

        /// <summary>Masada herkes oynadı: mini oyuna geçilir (yalnızca host, BoardDirector çağırır).</summary>
        public bool TryFinishBoardPhase()
        {
            if (!HasStateAuthority || _flow.State != MatchState.Board)
            {
                return false;
            }

            _flow.FinishBoardPhase();
            Mirror();
            return true;
        }

        /// <summary>Final ekranından lobiye döner (yalnızca host).</summary>
        public bool TryReturnToLobby()
        {
            if (!HasStateAuthority || _flow.State != MatchState.Final)
            {
                return false;
            }

            _flow.ReturnToLobby();
            Mirror();
            return true;
        }

        /// <summary>Final ekranından aynı oyuncularla yeni maç (yalnızca host). Lobi sahnesine uğramaz.</summary>
        public bool TryPlayAgain()
        {
            if (!HasStateAuthority || _flow.State != MatchState.Final)
            {
                return false;
            }

            _skipHubLoad = true;
            _flow.ReturnToLobby();
            _skipHubLoad = false;
            _lobby.ResetReady();
            ReadyLocalPlayers();
            return TryStartMatch();
        }

        // ---------------- Lobi istekleri (herkes gönderir, host karar verir) ----------------

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_SetRoundCount(int roundCount, RpcInfo info = default)
        {
            if (InLobby)
            {
                _lobby.TrySetRoundCount(SenderId(info), roundCount);
            }
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_SetReady(NetworkBool ready, RpcInfo info = default)
        {
            if (InLobby)
            {
                _lobby.SetReady(SenderId(info), ready);
            }
        }

        /// <summary>Oda sahibi: botlar varsa çıkarır, yoksa boş koltukları botla doldurur.</summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_ToggleBots(RpcInfo info = default)
        {
            if (!InLobby)
            {
                return;
            }

            int id = SenderId(info);
            if (_lobby.BotCount > 0)
            {
                _lobby.TryRemoveBots(id);
            }
            else
            {
                _lobby.TryFillWithBots(id);
            }
        }

        /// <summary>Oda sahibi: bot zorluğunu Kolay → Orta → Zor sırasıyla değiştirir.</summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_CycleBotLevel(RpcInfo info = default)
        {
            if (InLobby)
            {
                _lobby.TrySetBotLevel(SenderId(info), (BotLevel)(((int)_lobby.BotLevel + 1) % 3));
            }
        }

        /// <summary>Oda sahibi: bir mini oyunu maç listesinde açar/kapatır (son açık oyun kapatılamaz).</summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_ToggleMinigame(int index, RpcInfo info = default)
        {
            if (InLobby)
            {
                _lobby.TrySetMinigameEnabled(SenderId(info), index, !_lobby.IsMinigameEnabled(index));
            }
        }

        /// <summary>Oda sahibi: Kaos Kuralları açar/kapatır.</summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_ToggleChaosRules(RpcInfo info = default)
        {
            if (InLobby)
            {
                _lobby.TrySetChaosRules(SenderId(info), !_lobby.ChaosRules);
            }
        }

        /// <summary>Oda sahibi: takım modunu açar/kapatır (B2).</summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_ToggleTeams(RpcInfo info = default)
        {
            if (InLobby)
            {
                _lobby.TrySetTeams(SenderId(info), !_lobby.Teams);
            }
        }

        /// <summary>Oda sahibi: özel kuralın seviyesini bir sonrakine geçirir (B3).</summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_CycleRule(int kind, RpcInfo info = default)
        {
            if (InLobby && kind >= 0 && kind < CustomRules.KindCount)
            {
                var rule = (RuleKind)kind;
                _lobby.TrySetRule(SenderId(info), rule, CustomRules.Next(_lobby.RuleOf(rule)));
            }
        }

        /// <summary>Oda sahibi: masa haritasını değiştirir (Kaos Adası → Kaos Gemisi → Rastgele).</summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_CycleBoardMap(RpcInfo info = default)
        {
            if (InLobby)
            {
                _lobby.TryCycleBoardMap(SenderId(info));
            }
        }

        /// <summary>Oda sahibi: maç modunu değiştirir (Klasik ↔ Kaos Turnuvası).</summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_ToggleMode(RpcInfo info = default)
        {
            if (InLobby)
            {
                _lobby.TrySetMode(SenderId(info), _lobby.Mode == MatchMode.Board ? MatchMode.Classic : MatchMode.Board);
            }
        }

        /// <summary>
        /// Oda sahibi: lobideki bir insan oyuncuyu odadan çıkarır (F19.1). Yalnızca oda sahibinin isteği kabul edilir; kendini, botları ve
        /// aynı bilgisayardaki yerel oyuncuları çıkaramaz. Çıkarılan oyuncuya önce haber gider (menüde "çıkarıldın" yazsın), sonra bağlantısı kesilir.
        /// </summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_KickPlayer(int playerId, RpcInfo info = default)
        {
            if (!InLobby || SenderId(info) != _lobby.HostId || playerId == _lobby.HostId || playerId >= LobbyState.FirstBotId ||
                LocalPlayers.IsExtra(playerId))
            {
                return;
            }

            foreach (PlayerRef player in Runner.ActivePlayers)
            {
                if (player.PlayerId == playerId)
                {
                    RPC_NotifyKicked(playerId);
                    StartCoroutine(DisconnectLater(player));
                    return;
                }
            }
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_NotifyKicked(int playerId)
        {
            if (Runner != null && LocalMatchId == playerId && ConnectionManager.Instance != null)
            {
                ConnectionManager.Instance.MarkKicked();
            }
        }

        private System.Collections.IEnumerator DisconnectLater(PlayerRef player)
        {
            yield return new WaitForSeconds(0.4f); // Haber (RPC) çıkarılan oyuncuya ulaşsın.
            if (Runner != null && Runner.IsRunning)
            {
                Runner.Disconnect(player);
            }
        }

        private bool InLobby => HasStateAuthority && _lobby != null && _flow.State == MatchState.Lobby;

        /// <summary>İsteği gönderen oyuncu (host kendi isteğini yerelde çalıştırınca kaynak boş gelebilir).</summary>
        private int SenderId(RpcInfo info) =>
            MatchIdOf(info.Source.IsRealPlayer ? info.Source.PlayerId : Runner.LocalPlayer.PlayerId);

        void IPlayerJoined.PlayerJoined(PlayerRef player)
        {
            if (!HasStateAuthority || _lobby == null)
            {
                return;
            }

            if (_flow.State == MatchState.Lobby)
            {
                AddToLobby(player);
                return;
            }

            // F19.2: maç sürerken yalnızca bu maçtan kopmuş cihaz girebilir (bağlantı isteğinde süzülür); eski yerine döner.
            if (_rejoin.TryGetReturning(TokenOf(player), out int matchId))
            {
                Return(player, matchId);
            }
        }

        /// <summary>Host: bu bağlantı isteği kabul edilsin mi (ConnectionManager.OnConnectRequest sorar)?</summary>
        public bool AcceptsConnection(byte[] token)
        {
            return !HasStateAuthority || _flow == null || _rejoin.Accepts(DeviceIdentity.ToText(token), _flow.State != MatchState.Lobby);
        }

        private string TokenOf(PlayerRef player)
        {
            try
            {
                return DeviceIdentity.ToText(Runner.GetPlayerConnectionToken(player));
            }
            catch (System.Exception)
            {
                return string.Empty;
            }
        }

        /// <summary>Kopan oyuncu geri döndü: eski kimliğine, puanına ve (varsa) botun oynattığı karakterine kavuşur.</summary>
        private void Return(PlayerRef player, int matchId)
        {
            Aliases.Set(player.PlayerId, matchId);
            _departed.Remove(matchId);
            _rejoin.MarkBack(matchId);
            foreach (Spike.PlayerCharacterKcc body in FindObjectsByType<Spike.PlayerCharacterKcc>(FindObjectsSortMode.None))
            {
                if (body.PlayerId == matchId && body.Object != null && body.Object.IsValid)
                {
                    body.Object.AssignInputAuthority(player);
                    Runner.SetPlayerObject(player, body.Object);
                }
            }

            UpdateRoomOpen();
            Debug.Log($"[Maç] Oyuncu {matchId} geri döndü (bağlantı {player.PlayerId}).");
        }

        /// <summary>Oda lobide açık; maç sürerken yalnızca dönmesi beklenen biri varsa açık (yabancılar bağlantıda reddedilir).</summary>
        private void UpdateRoomOpen()
        {
            if (_flow != null)
            {
                SetRoomOpen(_flow.State == MatchState.Lobby || _rejoin.Away.Count > 0);
            }
        }

        // ---------------- Kostümler (F12.5) ----------------

        /// <summary>Oyuncunun kostümü (yoksa false: karakter koltuğuna göre varsayılan görünür).</summary>
        public bool TryGetLoadout(int playerId, out Kaos.Cosmetics.CharacterLoadout loadout)
        {
            loadout = default;
            return Object != null && Object.IsValid && PlayerLooks.TryGet(playerId, out int packed) &&
                   Kaos.Cosmetics.CharacterLoadout.TryUnpack(packed, out loadout);
        }

        /// <summary>Bu bilgisayarın oyuncusunun kostümünü odaya gönderir (girince ve dolapta değişince).</summary>
        public void SendLocalLoadout()
        {
            if (Object != null && Object.IsValid && Kaos.Cosmetics.CosmeticService.TryGetCurrent(out Kaos.Cosmetics.CharacterLoadout loadout))
            {
                RPC_SetLoadout(loadout.Pack());
            }

            if (Object != null && Object.IsValid)
            {
                Kaos.Progress.ProfileData profile = Kaos.Progress.ProfileService.Current;
                RPC_SetExtras(Kaos.Progress.Badges.PackExtras(profile.victoryPose, Kaos.Progress.Badges.TitleIndex(profile)));
            }
        }

        /// <summary>Oyuncu başına zafer pozu ve unvan (Badges.PackExtras).</summary>
        [Networked, Capacity(LookCapacity)] private NetworkDictionary<int, int> PlayerExtras => default;

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_SetExtras(int packed, RpcInfo info = default)
        {
            int id = SenderId(info);
            (int pose, int title) = Kaos.Progress.Badges.UnpackExtras(packed);
            pose = Mathf.Clamp(pose, 0, Kaos.Progress.Badges.VictoryPoseEmotes.Length - 1);
            title = Kaos.Progress.Badges.ByTitleIndex(title) != null ? title : 0;
            if (id != 0 && (PlayerExtras.ContainsKey(id) || PlayerExtras.Count < LookCapacity))
            {
                PlayerExtras.Set(id, Kaos.Progress.Badges.PackExtras(pose, title));
            }
        }

        /// <summary>Oyuncunun zafer pozu (emote numarası) ve unvanının çeviri anahtarı (yoksa null).</summary>
        public (int PoseEmote, string TitleKey) ExtrasOf(int playerId)
        {
            int packed = Object != null && Object.IsValid && PlayerExtras.TryGet(playerId, out int v) ? v : 0;
            (int pose, int title) = Kaos.Progress.Badges.UnpackExtras(packed);
            Kaos.Progress.BadgeDefinition badge = Kaos.Progress.Badges.ByTitleIndex(title);
            return (Kaos.Progress.Badges.VictoryPoseEmotes[Mathf.Clamp(pose, 0, Kaos.Progress.Badges.VictoryPoseEmotes.Length - 1)],
                badge != null ? badge.NameKey : null);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_SetLoadout(int packed, RpcInfo info = default)
        {
            StoreLoadout(SenderId(info), packed);
        }

        private void StoreLoadout(int playerId, int packed)
        {
            if (playerId == 0 || !Kaos.Cosmetics.CharacterLoadout.TryUnpack(packed, out Kaos.Cosmetics.CharacterLoadout loadout))
            {
                return;
            }

            loadout = Kaos.Cosmetics.CosmeticService.Clamp(Kaos.Cosmetics.CosmeticService.Catalog, loadout);
            if (!PlayerLooks.ContainsKey(playerId) && PlayerLooks.Count >= LookCapacity)
            {
                PruneLooks();
            }

            if (PlayerLooks.ContainsKey(playerId) || PlayerLooks.Count < LookCapacity)
            {
                PlayerLooks.Set(playerId, loadout.Pack());
            }
        }

        /// <summary>Host: botlara ve yerel ek oyunculara kostüm verir; odada olmayanların kostümünü siler.</summary>
        private void UpdateLooks(IReadOnlyList<int> players)
        {
            var catalog = Kaos.Cosmetics.CosmeticService.Catalog;
            if (catalog == null)
            {
                return;
            }

            foreach (int id in players)
            {
                bool generated = id >= LobbyState.FirstBotId || LocalPlayers.IsExtra(id);
                if (generated && !PlayerLooks.ContainsKey(id))
                {
                    StoreLoadout(id, Kaos.Cosmetics.CosmeticService.RandomFor(catalog, _lookRandom).Pack());
                }
            }

            if (PlayerLooks.Count >= LookCapacity - MaxSlots)
            {
                PruneLooks();
            }
        }

        private void PruneLooks()
        {
            var keep = new HashSet<int>();
            for (int i = 0; i < MaxSlots; i++)
            {
                keep.Add(SlotPlayer[i]);
            }

            foreach (PlayerRef player in Runner.ActivePlayers)
            {
                keep.Add(player.PlayerId);
            }

            var remove = new List<int>();
            foreach (var pair in PlayerLooks)
            {
                if (!keep.Contains(pair.Key))
                {
                    remove.Add(pair.Key);
                }
            }

            foreach (int id in remove)
            {
                PlayerLooks.Remove(id);
            }
        }

        void IPlayerLeft.PlayerLeft(PlayerRef player)
        {
            int id = MatchIdOf(player.PlayerId);
            if (!HasStateAuthority || _lobby == null || id == _lobby.HostId || !_lobby.Players.Contains(id))
            {
                return;
            }

            if (_flow.State == MatchState.Lobby)
            {
                // Lobide çıkanın koltuğu boşalır, bot doldurur.
                _lobby.RemovePlayer(id);
                _rejoin.Remove(id);
                Aliases.Remove(player.PlayerId);
                RefillBots();
                return;
            }

            // Maç sırasında çıkan (F04 Adım 9, karar a): puanı korunur, karakterini ve sonraki turlarını bot oynar.
            _departed.Add(id);
            _rejoin.MarkAway(id); // F19.2: aynı cihazdan geri dönebilir.
            UpdateRoomOpen();
            Debug.Log($"[Maç] Oyuncu {id} çıktı; yerine bot oynayacak.");
        }

        /// <summary>Lobiye dönünce maç sırasında çıkanların koltuğu boşalır, botla dolar.</summary>
        private void DropDepartedPlayers()
        {
            foreach (int id in _departed)
            {
                _lobby.RemovePlayer(id);
            }

            _departed.Clear();
            _rejoin.DropAway();
            RefillBots();
            _lobby.ResetReady(); // Lobiye dönünce herkes yeniden "Hazırım" der (botlar hazır kalır).
            ReadyLocalPlayers();
        }

        /// <summary>
        /// Yerel oyun (F18): aynı bilgisayardaki ek oyuncu (kimlik 2-4) lobiye katılır; karakteri girdi sahibi olmadan doğar, girdisini host
        /// cihazından okur. Ek oyuncular otomatik hazırdır. Yalnızca host ve yalnızca lobide; yer yoksa (4 insan) false. Botlar yer açar.
        /// </summary>
        public bool RegisterLocalPlayer(int playerId)
        {
            if (!HasStateAuthority || _lobby == null || _flow.State != MatchState.Lobby || playerId < 2 || playerId >= LobbyState.FirstBotId)
            {
                return false;
            }

            if (!_lobby.Players.Contains(playerId))
            {
                if (!_lobby.HasRoomForHuman)
                {
                    return false;
                }

                _lobby.AddPlayer(playerId);
            }

            _lobby.SetReady(playerId, true);
            return true;
        }

        /// <summary>Yerel ek oyuncuları yeniden hazır yapar (lobiye dönünce hazırlar sıfırlanır; onlar otomatik hazırdır).</summary>
        private void ReadyLocalPlayers()
        {
            foreach (int id in LocalPlayers.PlayerIds)
            {
                if (id >= 2 && _lobby.Players.Contains(id))
                {
                    _lobby.SetReady(id, true);
                }
            }
        }

        private void AddToLobby(PlayerRef player)
        {
            int id = MatchIdOf(player.PlayerId);
            if (!_lobby.Players.Contains(id) && _lobby.HasRoomForHuman)
            {
                _lobby.AddPlayer(id);
            }

            _rejoin.Register(TokenOf(player), id);
        }

        private void RefillBots()
        {
            if (fillWithBots)
            {
                _lobby.TryFillWithBots(_lobby.HostId);
            }
        }

        // ---------------- Ağ adımı ----------------

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority)
            {
                return;
            }

            if (_flow.State == MatchState.Playing && _activeMinigame != null &&
                _activeMinigame.TryTakeResult(out IReadOnlyList<PlayerPlacement> result))
            {
                LogBalance(result);
                foreach (PlayerPlacement p in result)
                {
                    if (p.Place == 1)
                    {
                        _awards.Record(AwardKind.RoundWinner, p.PlayerId);
                    }
                }

                // Kaos Turnuvası: mini oyun sırasına göre altın (düello turu altın vermez).
                if (_board != null && _flow.Mode == MatchMode.Board && !_flow.IsTiebreakerRound)
                {
                    _board.AwardMinigame(result, RoundModifiers.PointsMultiplier(_flow.CurrentModifier));
                }

                _flow.ReportRoundResult(result);
            }

            // Lobide herkes hazırsa maç kendiliğinden başlar (F04 Adım 7).
            if (_flow.State == MatchState.Lobby && _lobby.CanStart && !Runner.IsSceneManagerBusy)
            {
                TryStartMatch();
            }

            // Sahne yüklenirken saat durur: tanıtım ekranının süresi yüklemeye harcanmasın.
            if (!Runner.IsSceneManagerBusy)
            {
                _flow.Update(Runner.DeltaTime);
            }

            Mirror();
        }

        /// <summary>
        /// Geliştirici aracı (denge ölçümü): açıksa host'un kendi karakterini de bot oynatır; tüm maç botlarla, ekran başında kimse
        /// olmadan oynanabilir. Oyunda hiçbir menüden açılmaz (yalnızca editörden/MCP ile).
        /// </summary>
        public static bool DebugAutoPlayHost { get; set; }

        /// <summary>Denge günlüğü: her tur sonunda oyun, süre, süre sınırına takıldı mı ve sıralama (editör konsolunda "[Denge]").</summary>
        private void LogBalance(IReadOnlyList<PlayerPlacement> result)
        {
            MinigameDefinition definition = CurrentDefinition;
            float seconds = _activeMinigame.PlayElapsed;
            bool timeUp = definition != null && definition.HasTimeLimit && seconds >= _activeMinigame.TimeLimit - 0.05f;
            string ranking = string.Join(" ", result.OrderBy(p => p.Place).Select(p => $"{p.PlayerId}:{p.Place}"));
            Debug.Log($"[Denge] oyun={(definition != null ? definition.Id : "?")} süre={seconds:0.0} sınır={timeUp} " +
                      $"zorluk={(_lobby != null ? _lobby.BotLevel.ToString() : "?")} sıralama={ranking}");
        }

        private void OnFlowStateChanged(MatchState previous, MatchState next)
        {
            Debug.Log($"[Maç] {previous} → {next} (tur {_flow.RoundIndex + 1}/{_flow.RoundCount})");
            UpdateRoomOpen();
            switch (next)
            {
                case MatchState.Intro:
                    LoadScene(minigames[_flow.CurrentMinigame].SceneName);
                    break;
                case MatchState.Board:
                    LoadScene(boardSceneName);
                    break;
                case MatchState.Final:
                    PublishAwards();
                    break;
                case MatchState.Lobby:
                    DropDepartedPlayers();
                    if (!_skipHubLoad)
                    {
                        LoadScene(hubSceneName);
                    }

                    break;
            }
        }

        // ---------------- Maçın yıldızları ----------------

        private bool CountsForAwards(int playerId) =>
            playerId != 0 && _flow != null && _flow.State == MatchState.Playing && SlotOf(playerId) >= 0;

        private void OnCharacterGrabbed(Grab.PlayerGrab holder, Grab.PlayerGrab victim)
        {
            int id = holder.OwnerId;
            if (CountsForAwards(id) && CountsForAwards(victim.OwnerId))
            {
                _awards.Record(AwardKind.Grabber, id);
            }
        }

        private void OnCharacterThrown(Grab.PlayerGrab thrower, Grab.PlayerGrab victim)
        {
            int id = thrower.OwnerId;
            if (CountsForAwards(id) && CountsForAwards(victim.OwnerId))
            {
                _awards.Record(AwardKind.Thrower, id);
            }
        }

        private void OnCharacterEscaped(Grab.PlayerGrab escapee)
        {
            int id = escapee.OwnerId;
            if (CountsForAwards(id))
            {
                _awards.Record(AwardKind.Escaper, id);
            }
        }

        private void PublishAwards()
        {
            Dictionary<int, int> places = _flow.FinalStandings().ToDictionary(s => s.PlayerId, s => s.Place);
            List<Award> awards = _awards.Pick(places.Keys, id => places.TryGetValue(id, out int place) ? place : int.MaxValue);
            for (int i = 0; i < MatchAwards.KindCount; i++)
            {
                AwardPlayer.Set(i, 0);
                AwardValue.Set(i, 0);
            }

            foreach (Award award in awards)
            {
                AwardPlayer.Set((int)award.Kind, award.PlayerId);
                AwardValue.Set((int)award.Kind, award.Value);
            }
        }

        /// <summary>Maçın yıldızları (final ekranı için; herkes okur). Ödül verilmeyen türler listede yoktur.</summary>
        public IReadOnlyList<Award> Awards()
        {
            var list = new List<Award>();
            for (int i = 0; i < MatchAwards.KindCount; i++)
            {
                if (AwardPlayer[i] != 0 && AwardValue[i] > 0)
                {
                    list.Add(new Award((AwardKind)i, AwardPlayer[i], AwardValue[i]));
                }
            }

            return list;
        }

        /// <summary>Maç sürerken odaya yeni oyuncu katılamaz (F04.3); lobiye dönünce yeniden açılır.</summary>
        private void SetRoomOpen(bool open)
        {
            if (Runner.GameMode != GameMode.Single && Runner.SessionInfo.IsValid && Runner.SessionInfo.IsOpen != open)
            {
                Runner.SessionInfo.IsOpen = open;
            }
        }

        private void LoadScene(string sceneName)
        {
            SceneRef scene = Runner.GetSceneRef(sceneName);
            if (!scene.IsValid)
            {
                Debug.LogError($"MatchManager: '{sceneName}' sahnesi Build listesinde yok.", this);
                return;
            }

            _activeMinigame = null;
            Runner.LoadScene(scene);
        }

        /// <summary>Host'taki akışın durumunu ağ alanlarına yazar.</summary>
        private void Mirror()
        {
            State = _flow.State;
            StateTimeRemaining = _flow.StateTimeRemaining;
            RoundIndex = _flow.RoundIndex;
            RoundCount = _flow.RoundCount;
            CurrentMinigame = _flow.CurrentMinigame;
            IsTiebreakerRound = _flow.IsTiebreakerRound;

            IReadOnlyList<int> players = _flow.State != MatchState.Lobby && _flow.Scoreboard != null
                ? _flow.Scoreboard.Players
                : _lobby.Players;
            LobbyHostId = _lobby.HostId;
            LobbyRoundCount = _lobby.RoundCount;
            LobbyBotLevel = _lobby.BotLevel;
            LobbyDisabledMinigames = _lobby.DisabledMinigameMask;
            LobbyChaosRules = _lobby.ChaosRules;
            LobbyMode = _lobby.Mode;
            ActiveMode = _flow.Mode;
            LobbyTeams = _lobby.Teams;
            LobbyBoardMap = _lobby.BoardMap;
            LobbyLockedMinigames = _lobby.LockedMinigameMask;
            LobbyMaxRounds = _lobby.MaxRoundCount;
            bool inMatch = _flow.State != MatchState.Lobby;
            ActiveTeams = inMatch && _flow.Teams;
            for (int k = 0; k < CustomRules.KindCount; k++)
            {
                LobbyRules.Set(k, _lobby.RuleOf((RuleKind)k));
                ActiveRules.Set(k, inMatch ? _matchRules[k] : RuleLevel.Normal);
            }
            CurrentModifier = _flow.CurrentModifier;
            Dictionary<int, MatchStanding> standings = _flow.FinalStandings().ToDictionary(s => s.PlayerId);
            Dictionary<int, PlayerPlacement> round = _flow.LastRoundResult.ToDictionary(p => p.PlayerId);
            var inRound = new HashSet<int>(_flow.Participants);

            for (int i = 0; i < MaxSlots; i++)
            {
                int id = i < players.Count ? players[i] : 0;
                SlotPlayer.Set(i, id);
                SlotTotalPoints.Set(i, standings.TryGetValue(id, out MatchStanding s) ? s.TotalPoints : 0);
                SlotStandingPlace.Set(i, standings.TryGetValue(id, out s) ? s.Place : 0);
                SlotRoundPlace.Set(i, round.TryGetValue(id, out PlayerPlacement p) ? p.Place : 0);
                SlotInRound.Set(i, id != 0 && inRound.Contains(id));
                SlotReady.Set(i, id != 0 && _lobby.IsReady(id));
            }

            UpdateLooks(players);
        }

        // ---------------- Ekranlar için okuma (herkes) ----------------

        /// <summary>Son turun sıralaması (ekranda gösterilecek).</summary>
        public IReadOnlyList<PlayerPlacement> LastRoundResult()
        {
            var list = new List<PlayerPlacement>();
            for (int i = 0; i < MaxSlots; i++)
            {
                if (SlotPlayer[i] != 0 && SlotRoundPlace[i] > 0)
                {
                    list.Add(new PlayerPlacement(SlotPlayer[i], SlotRoundPlace[i], RoundModifiers.PointsMultiplier(CurrentModifier)));
                }
            }

            return list;
        }

        /// <summary>Genel sıralama (düello yapıldıysa kazanan tek başına 1.).</summary>
        public IReadOnlyList<MatchStanding> Standings()
        {
            var list = new List<MatchStanding>();
            for (int i = 0; i < MaxSlots; i++)
            {
                if (SlotPlayer[i] != 0 && SlotStandingPlace[i] > 0)
                {
                    list.Add(new MatchStanding(SlotPlayer[i], SlotStandingPlace[i], SlotTotalPoints[i]));
                }
            }

            return list;
        }
    }
}
