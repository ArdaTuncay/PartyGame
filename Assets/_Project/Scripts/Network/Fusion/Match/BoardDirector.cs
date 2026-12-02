using System.Collections.Generic;
using System.Linq;
using Fusion;
using Kaos.Board;
using Kaos.Bots;
using Kaos.Match;
using UnityEngine;

namespace Kaos.Network.Match
{
    /// <summary>
    /// Kaos Turnuvası masasının ağ yöneticisi (B1, karar 2026-12-02). MatchManager ile aynı kalıcı nesnede durur.
    /// Host'ta maç Masa durumundayken <see cref="BoardGame"/>'i adım adım işletir (zar, kare kare yürüyüş, yol seçimi,
    /// yıldız teklifi, kare olayı) ve sonucunu [Networked] alanlara yazar; istemcilerdeki masa görünümü yalnızca bunları okur.
    /// İnsan oyuncu kararlarını RPC ile gönderir; botlar ve süresi dolan insanlar için karar <see cref="BoardBot"/>'tan gelir.
    /// </summary>
    public sealed class BoardDirector : NetworkBehaviour
    {
        public const int MaxSlots = MatchManager.MaxSlots;

        [Header("Zamanlama (sn)")]
        [Tooltip("Masa sahnesi açıldıktan sonra ilk zara kadar (tur duyurusu).")]
        [SerializeField] private float introSeconds = 2.5f;
        [Tooltip("Botun zar atmadan / karar vermeden önce beklediği süre.")]
        [SerializeField] private float botThinkSeconds = 0.9f;
        [Tooltip("Zar sonucu görünür kaldıktan sonra yürüyüş başlar.")]
        [SerializeField] private float diceShowSeconds = 1.1f;
        [Tooltip("Bir kare ilerleme süresi.")]
        [SerializeField] private float stepSeconds = 0.34f;
        [Tooltip("Kare olayı duyurusunun ekranda kalma süresi.")]
        [SerializeField] private float turnResultSeconds = 2.2f;
        [Tooltip("Herkes oynadıktan sonra mini oyuna geçmeden önce.")]
        [SerializeField] private float outroSeconds = 1.5f;
        [Tooltip("İnsan oyuncu zar atmazsa otomatik atılır.")]
        [SerializeField] private float humanRollTimeout = 12f;
        [Tooltip("İnsan oyuncu yol/yıldız kararı vermezse bot kararı uygulanır.")]
        [SerializeField] private float humanChoiceTimeout = 10f;

        private readonly System.Random _botRandom = new System.Random();
        private float _wait;
        private bool _introStarted;
        private bool _introDone;

        public static BoardDirector Instance { get; private set; }

        // ---------------- Ağ alanları (herkes okur) ----------------

        [Networked] public NetworkBool Active { get; private set; }
        [Networked] public BoardPhase Phase { get; private set; }
        [Networked] public int CurrentPlayer { get; private set; }
        [Networked] public int Dice { get; private set; }
        [Networked] public int StepsLeft { get; private set; }
        [Networked] public int StarNode { get; private set; }
        [Networked] public int PathOptionA { get; private set; }
        [Networked] public int PathOptionB { get; private set; }

        /// <summary>İnsan oyuncunun kararı için kalan süre (zar, yol, yıldız); bot sırasında 0.</summary>
        [Networked] public float DecisionTimeLeft { get; private set; }

        [Networked] public BoardEventKind EventKind { get; private set; }
        [Networked] public int EventPlayer { get; private set; }
        [Networked] public int EventOther { get; private set; }
        [Networked] public int EventAmount { get; private set; }
        [Networked] public int EventSerial { get; private set; }

        /// <summary>Koltuk sırasıyla (MatchManager.PlayerInSlot) oyuncu bilgileri.</summary>
        [Networked, Capacity(MaxSlots)] private NetworkArray<int> SlotNode => default;
        [Networked, Capacity(MaxSlots)] private NetworkArray<int> SlotCoins => default;
        [Networked, Capacity(MaxSlots)] private NetworkArray<int> SlotStars => default;
        [Networked, Capacity(MaxSlots)] private NetworkArray<int> SlotMinigameCoins => default;

        /// <summary>Zar sırası (oyuncu kimlikleri).</summary>
        [Networked, Capacity(MaxSlots)] private NetworkArray<int> TurnOrder => default;

        private const int ItemCapacity = MaxSlots * BoardItems.MaxHeld;

        /// <summary>Koltuk başına eşyalar (koltuk × <see cref="BoardItems.MaxHeld"/>; 0 = boş).</summary>
        [Networked, Capacity(ItemCapacity)] private NetworkArray<int> SlotItems => default;

        /// <summary>Koltuk başına "sonraki zar çift" işareti.</summary>
        [Networked, Capacity(MaxSlots)] private NetworkArray<NetworkBool> SlotDoubleDice => default;

        /// <summary>Oynanan masa haritası (BoardMaps sırası); istemciler aynı haritayı kurar.</summary>
        [Networked] public int MapIndex { get; private set; }

        public BoardItem ItemInSlot(int slot, int index) =>
            InRange(slot) && index >= 0 && index < BoardItems.MaxHeld ? (BoardItem)SlotItems[slot * BoardItems.MaxHeld + index] : BoardItem.None;

        public bool DoubleDiceInSlot(int slot) => InRange(slot) && SlotDoubleDice[slot];

        public int NodeInSlot(int slot) => InRange(slot) ? SlotNode[slot] : 0;
        public int CoinsInSlot(int slot) => InRange(slot) ? SlotCoins[slot] : 0;
        public int StarsInSlot(int slot) => InRange(slot) ? SlotStars[slot] : 0;
        public int MinigameCoinsInSlot(int slot) => InRange(slot) ? SlotMinigameCoins[slot] : 0;
        public int TurnOrderAt(int index) => InRange(index) ? TurnOrder[index] : 0;

        /// <summary>Yol ayrımı seçenek sayısı (0, 2).</summary>
        public int PathOptionCount => Phase == BoardPhase.ChoosingPath ? (PathOptionB >= 0 ? 2 : 1) : 0;

        public int PathOption(int index) => index == 0 ? PathOptionA : PathOptionB;

        private static bool InRange(int i) => i >= 0 && i < MaxSlots;

        public override void Spawned()
        {
            Instance = this;
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        // ---------------- Host döngüsü ----------------

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority)
            {
                return;
            }

            MatchManager match = MatchManager.Instance;
            BoardGame game = match != null ? match.Board : null;
            bool onBoard = game != null && match.State == MatchState.Board;
            if (!onBoard)
            {
                if (game != null && game.Phase != BoardPhase.Idle)
                {
                    game.EndPhase();
                }

                _introStarted = false;
                _introDone = false;
                Active = false;
                Mirror(match, game);
                return;
            }

            // Sahne yüklenirken saat durur (MatchManager ile aynı kural).
            if (Runner.IsSceneManagerBusy)
            {
                return;
            }

            Active = true;
            float dt = Runner.DeltaTime;
            if (!_introDone)
            {
                if (!_introStarted)
                {
                    _introStarted = true;
                    _wait = introSeconds;
                }

                _wait -= dt;
                if (_wait > 0f)
                {
                    Mirror(match, game);
                    return;
                }

                _introDone = true;
                game.BeginPhase();
                OnPhaseStarted(game, match);
            }

            Step(game, match, dt);
            Mirror(match, game);
        }

        private void Step(BoardGame game, MatchManager match, float dt)
        {
            _wait -= dt;
            int player = game.CurrentPlayer;
            bool bot = player != 0 && match.IsBotControlled(player);
            DecisionTimeLeft = !bot && IsDecision(game.Phase) ? Mathf.Max(0f, _wait) : 0f;
            if (_wait > 0f)
            {
                return;
            }

            BoardPhase before = game.Phase;
            switch (game.Phase)
            {
                case BoardPhase.WaitingRoll:
                    // Bot zardan önce işine yarayacak eşyayı kullanır (bir kez düşünüp sonra atar).
                    if (bot)
                    {
                        int itemSlot = BoardBot.ChooseItemToUse(game);
                        if (itemSlot >= 0 && game.UseItem(itemSlot))
                        {
                            _wait = botThinkSeconds;
                            return;
                        }
                    }

                    game.Roll(); // Bot düşündü ya da insanın süresi doldu.
                    break;
                case BoardPhase.ShopOffer:
                {
                    BoardItem pick = bot ? BoardBot.ChooseShopItem(game, match.LobbyBotLevelOnHost, _botRandom) : BoardItem.None;
                    if (!game.AnswerShop(pick))
                    {
                        game.AnswerShop(BoardItem.None);
                    }

                    break;
                }
                case BoardPhase.Moving:
                    game.Advance();
                    break;
                case BoardPhase.ChoosingPath:
                    game.ChoosePath(BoardBot.ChoosePath(game, match.LobbyBotLevelOnHost, _botRandom));
                    break;
                case BoardPhase.StarOffer:
                    game.AnswerStarOffer(BoardBot.WantsStar(game));
                    break;
                case BoardPhase.TurnResult:
                    game.EndTurn();
                    break;
                case BoardPhase.Finished:
                    game.EndPhase();
                    _introStarted = false;
                    _introDone = false;
                    match.TryFinishBoardPhase();
                    return;
            }

            OnPhaseStarted(game, match, before);
        }

        /// <summary>Yeni adımın bekleme süresini kurar.</summary>
        private void OnPhaseStarted(BoardGame game, MatchManager match, BoardPhase previous = BoardPhase.Idle)
        {
            bool bot = game.CurrentPlayer != 0 && match.IsBotControlled(game.CurrentPlayer);
            switch (game.Phase)
            {
                case BoardPhase.WaitingRoll:
                    _wait = bot ? botThinkSeconds : humanRollTimeout;
                    break;
                case BoardPhase.Moving:
                    // Zar yeni atıldıysa sonuç bir süre görünsün; sonra kare kare.
                    _wait = previous == BoardPhase.WaitingRoll ? diceShowSeconds : stepSeconds;
                    break;
                case BoardPhase.ChoosingPath:
                case BoardPhase.StarOffer:
                case BoardPhase.ShopOffer:
                    _wait = bot ? botThinkSeconds : humanChoiceTimeout;
                    break;
                case BoardPhase.TurnResult:
                    _wait = turnResultSeconds;
                    break;
                case BoardPhase.Finished:
                    _wait = outroSeconds;
                    break;
            }
        }

        private static bool IsDecision(BoardPhase phase) =>
            phase == BoardPhase.WaitingRoll || phase == BoardPhase.ChoosingPath || phase == BoardPhase.StarOffer ||
            phase == BoardPhase.ShopOffer;

        // ---------------- İnsan kararları ----------------

        /// <summary>Sırası gelen oyuncu zar atar.</summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_Roll(int playerId, RpcInfo info = default)
        {
            if (TryHumanTurn(playerId, info, BoardPhase.WaitingRoll, out BoardGame game, out MatchManager match))
            {
                game.Roll();
                OnPhaseStarted(game, match, BoardPhase.WaitingRoll);
                Mirror(match, game);
            }
        }

        /// <summary>Zardan önce eşya kullanır (eşya yuvası 0 ya da 1).</summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_UseItem(int playerId, int itemSlot, RpcInfo info = default)
        {
            if (TryHumanTurn(playerId, info, BoardPhase.WaitingRoll, out BoardGame game, out MatchManager match) && game.UseItem(itemSlot))
            {
                Mirror(match, game);
            }
        }

        /// <summary>Dükkândan eşya alır (BoardItem sayısı; 0 = geç).</summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_BuyItem(int playerId, int item, RpcInfo info = default)
        {
            if (TryHumanTurn(playerId, info, BoardPhase.ShopOffer, out BoardGame game, out MatchManager match) && game.AnswerShop((BoardItem)item))
            {
                OnPhaseStarted(game, match, BoardPhase.ShopOffer);
                Mirror(match, game);
            }
        }

        /// <summary>Yol ayrımında seçim (0 ya da 1).</summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_ChoosePath(int playerId, int option, RpcInfo info = default)
        {
            if (TryHumanTurn(playerId, info, BoardPhase.ChoosingPath, out BoardGame game, out MatchManager match) &&
                option >= 0 && option < game.PathOptions.Count)
            {
                game.ChoosePath(option);
                OnPhaseStarted(game, match, BoardPhase.ChoosingPath);
                Mirror(match, game);
            }
        }

        /// <summary>Yıldız teklifine yanıt.</summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_AnswerStar(int playerId, NetworkBool buy, RpcInfo info = default)
        {
            if (TryHumanTurn(playerId, info, BoardPhase.StarOffer, out BoardGame game, out MatchManager match))
            {
                game.AnswerStarOffer(buy);
                OnPhaseStarted(game, match, BoardPhase.StarOffer);
                Mirror(match, game);
            }
        }

        /// <summary>
        /// İstek geçerli mi: masa sürüyor, adım doğru, sıra bu oyuncuda, oyuncu bot değil ve isteği gönderen bu oyuncunun sahibi
        /// (kendi kimliği ya da host'un aynı bilgisayardaki ek yerel oyuncusu).
        /// </summary>
        private bool TryHumanTurn(int playerId, RpcInfo info, BoardPhase phase, out BoardGame game, out MatchManager match)
        {
            match = MatchManager.Instance;
            game = match != null ? match.Board : null;
            if (game == null || match.State != MatchState.Board || !_introDone || game.Phase != phase ||
                game.CurrentPlayer != playerId || match.IsBotControlled(playerId))
            {
                return false;
            }

            int sender = match.MatchIdOf(info.Source.IsRealPlayer ? info.Source.PlayerId : Runner.LocalPlayer.PlayerId);
            bool senderIsHost = sender == match.LocalMatchId;
            return sender == playerId || (senderIsHost && LocalPlayers.IsExtra(playerId));
        }

        // ---------------- Ayna ----------------

        private void Mirror(MatchManager match, BoardGame game)
        {
            if (game == null || match == null)
            {
                Phase = BoardPhase.Idle;
                CurrentPlayer = 0;
                return;
            }

            Phase = game.Phase;
            CurrentPlayer = game.CurrentPlayer;
            MapIndex = match.ActiveBoardMap;
            Dice = game.Dice;
            StepsLeft = game.StepsLeft;
            StarNode = game.StarNode;
            PathOptionA = game.PathOptions.Count > 0 ? game.PathOptions[0] : -1;
            PathOptionB = game.PathOptions.Count > 1 ? game.PathOptions[1] : -1;
            if (EventSerial != game.EventSerial)
            {
                BoardEvent e = game.LastEvent;
                EventKind = e.Kind;
                EventPlayer = e.PlayerId;
                EventOther = e.OtherPlayerId;
                EventAmount = e.Amount;
                EventSerial = game.EventSerial;
            }

            for (int i = 0; i < MaxSlots; i++)
            {
                int id = match.PlayerInSlot(i);
                bool known = id != 0 && game.Players.Contains(id);
                SlotNode.Set(i, known ? game.NodeOf(id) : 0);
                SlotCoins.Set(i, known ? game.CoinsOf(id) : 0);
                SlotStars.Set(i, known ? game.StarsOf(id) : 0);
                SlotMinigameCoins.Set(i, known && game.LastMinigameCoins.TryGetValue(id, out int c) ? c : 0);
                TurnOrder.Set(i, i < game.TurnOrder.Count ? game.TurnOrder[i] : 0);
                SlotDoubleDice.Set(i, known && game.HasDoubleDice(id));
                for (int k = 0; k < BoardItems.MaxHeld; k++)
                {
                    IReadOnlyList<BoardItem> items = known ? game.ItemsOf(id) : null;
                    SlotItems.Set(i * BoardItems.MaxHeld + k, items != null && k < items.Count ? (int)items[k] : 0);
                }
            }
        }
    }
}
