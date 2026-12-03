using System;
using System.Collections.Generic;
using Kaos.Match;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace Kaos.UI
{
    /// <summary>
    /// Lobi ekranı (F04 Adım 7, F09.4): oda kodu + kopyala düğmesi, renkli oyuncu kartları (hazır olan yeşile döner),
    /// tur sayısı ve bot ayarları (yalnızca oda sahibi) ve "Hazırım" düğmesi. Kararları kendisi vermez: istekleri olay olarak yayınlar
    /// (ağda bu istekler host'a gider), gösterdiğini ILobbyView'dan okur (ağsızda LobbyState, ağda host'un lobisinin aynası).
    /// </summary>
    public sealed class LobbyScreen : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text roundCountLabel;

        [Tooltip("Sırasıyla 5, 10, 15 tur düğmeleri (MatchFlowSettings.AllowedRoundCounts).")]
        [SerializeField] private UnityEngine.UI.Button[] roundButtons;

        [Tooltip("En fazla 4 oyuncu satırı.")]
        [SerializeField] private TMP_Text[] playerRows;

        [SerializeField] private UnityEngine.UI.Button readyButton;
        [SerializeField] private TMP_Text readyLabel;
        [SerializeField] private TMP_Text hint;

        [Tooltip("Oda sahibi: boş koltukları botla doldurur / botları çıkarır (F08 Adım 6).")]
        [SerializeField] private UnityEngine.UI.Button botsButton;
        [SerializeField] private TMP_Text botsLabel;
        [Tooltip("Oda sahibi: bot zorluğunu sırayla değiştirir (Kolay → Orta → Zor).")]
        [SerializeField] private UnityEngine.UI.Button botLevelButton;
        [SerializeField] private TMP_Text botLevelLabel;

        [Header("Oyuncu çıkarma (isteğe bağlı, F19.1): oda sahibi bir insan oyuncuyu odadan çıkarır")]
        [Tooltip("Oyuncu kartı başına bir düğme (kart sırasıyla). Yalnızca oda sahibine, başka bir insan oyuncunun kartında görünür.")]
        [SerializeField] private UnityEngine.UI.Button[] kickButtons;

        [Header("Kaos Kuralları (isteğe bağlı): oda sahibi tur başına rastgele hız/puan kuralını açar ya da kapatır")]
        [SerializeField] private UnityEngine.UI.Button chaosButton;
        [SerializeField] private TMP_Text chaosLabel;

        [Header("Maç modu (isteğe bağlı, B1): oda sahibi Klasik / Kaos Turnuvası arasında geçer")]
        [SerializeField] private UnityEngine.UI.Button modeButton;
        [SerializeField] private TMP_Text modeLabel;

        [Header("Kurallar penceresi (isteğe bağlı, B2-B3): takımlar, yerçekimi, hız, süre, Kaos Kuralları")]
        [SerializeField] private UnityEngine.UI.Button rulesButton;
        [SerializeField] private TMP_Text rulesLabel;
        [SerializeField] private LobbyRulesPanel rulesPanel;

        [Tooltip("Seçili tur sayısı düğmesinin rengi.")]
        [SerializeField] private Color selectedRoundColor = new Color(1f, 0.83f, 0.35f);

        [Header("Oyuncu kartları (isteğe bağlı; yoksa yalnızca satır metni görünür)")]
        [Tooltip("Satırların kartı: oyuncu yoksa kart gizlenir.")]
        [SerializeField] private GameObject[] playerCards;
        [Tooltip("Kartın arka planı: hazırsa hazır rengi, değilse bekleme rengi.")]
        [SerializeField] private Image[] playerCardBackgrounds;
        [Tooltip("Oyuncunun karakter rengini gösteren kare (lobideki sıraya göre PlayerColors).")]
        [SerializeField] private Image[] playerSwatches;
        [SerializeField] private Color readyCardColor = new Color(0.25f, 0.6f, 0.32f, 0.9f);
        [SerializeField] private Color waitingCardColor = new Color(0.2f, 0.22f, 0.3f, 0.9f);

        [Header("Oda kodu (isteğe bağlı)")]
        [SerializeField] private GameObject roomCodeGroup;
        [SerializeField] private TMP_Text roomCodeLabel;
        [SerializeField] private Button copyButton;
        [SerializeField] private TMP_Text copyLabel;
        [SerializeField] private float copiedSeconds = 2f;

        [Header("Mini oyun listesi (isteğe bağlı, F15.1): oda sahibi hangi oyunların çıkacağını seçer")]
        [Tooltip("Düğmelerin konacağı yer (ör. Horizontal/Grid Layout Group). Boşsa liste gösterilmez, bütün oyunlar oynanır.")]
        [SerializeField] private Transform minigameListParent;
        [Tooltip("Kopyalanacak düğme (içinde TMP_Text). Kendisi gizli kalır.")]
        [SerializeField] private Button minigameButtonTemplate;
        [Tooltip("Liste başlığı: Oyunlar (açık/toplam).")]
        [SerializeField] private TMP_Text minigameListLabel;
        [SerializeField] private Color minigameOffColor = new Color(0.55f, 0.55f, 0.6f);

        private ILobbyView _lobby;
        private int _localPlayerId;
        private UnityEngine.Events.UnityAction[] _roundHandlers;
        private string _roomCode;
        private float _copiedUntil;
        private readonly List<Button> _minigameButtons = new List<Button>();
        private string[] _minigameNameKeys = Array.Empty<string>();

        /// <summary>Karakter renkleriyle aynı (Placeholder_P1..P4); kartın karesi lobideki sıraya göre seçilir.</summary>
        public static Color[] PlayerColors => Kaos.Settings.PlayerPalette.Current;

        /// <summary>Kopyala'ya basılınca kod bu yöntemle panoya yazılır (testlerde değiştirilebilir).</summary>
        public static Action<string> CopyToClipboard = text => GUIUtility.systemCopyBuffer = text;

        /// <summary>"042917" → "042 917" (okunaklı gösterim). Kısa ya da boş girdi olduğu gibi döner.</summary>
        public static string FormatCode(string code)
        {
            return string.IsNullOrEmpty(code) || code.Length < 4 ? code : code.Insert(code.Length / 2, " ");
        }

        /// <summary>Oda sahibi bir tur sayısı seçti (5/10/15).</summary>
        public event Action<int> RoundCountChosen;

        /// <summary>Yerel oyuncu "Hazırım"/"Vazgeç"e bastı; değer: istenen yeni hazır durumu.</summary>
        public event Action<bool> ReadyToggled;

        /// <summary>Oda sahibi bot düğmesine bastı (lobide bot yoksa doldur, varsa çıkar).</summary>
        public event Action BotsToggled;

        /// <summary>Oda sahibi bot zorluğu düğmesine bastı (sıradaki seviyeye geç).</summary>
        public event Action BotLevelCycled;

        /// <summary>Oda sahibi bir oyuncunun "Çıkar" düğmesine bastı; değer: oyuncu kimliği.</summary>
        public event Action<int> KickRequested;

        /// <summary>Oda sahibi Kaos Kuralları düğmesine bastı (açıksa kapat, kapalıysa aç).</summary>
        public event Action ChaosToggled;

        /// <summary>Oda sahibi mod düğmesine bastı (Klasik ↔ Kaos Turnuvası).</summary>
        public event Action ModeToggled;

        /// <summary>Oda sahibi takım modunu açtı/kapattı (Kurallar penceresi).</summary>
        public event Action TeamsToggled;

        /// <summary>Oda sahibi bir özel kuralın seviyesini değiştirdi (Kurallar penceresi).</summary>
        public event Action<RuleKind> RuleCycled;

        /// <summary>Oda sahibi masa haritasını değiştirdi (Kurallar penceresi).</summary>
        public event Action BoardMapCycled;

        /// <summary>Oda sahibi bir mini oyunun düğmesine bastı (açıksa kapat, kapalıysa aç); değer: oyunun sıra numarası.</summary>
        public event Action<int> MinigameToggled;

        /// <summary>Mini oyun listesi kurulu mu (Inspector'da yer ve şablon bağlıysa)?</summary>
        public bool HasMinigameList => minigameListParent != null && minigameButtonTemplate != null;

        /// <summary>Listede gösterilen mini oyun düğmeleri (testler için).</summary>
        public IReadOnlyList<Button> MinigameButtons => _minigameButtons;

        public bool IsVisible => panel != null && panel.activeSelf;

        private void Awake()
        {
            if (panel == null || title == null || roundCountLabel == null || roundButtons == null ||
                roundButtons.Length != MatchFlowSettings.AllowedRoundCounts.Length || playerRows == null ||
                playerRows.Length < MatchFlowSettings.MaxPlayers || readyButton == null || readyLabel == null || hint == null ||
                botsButton == null || botsLabel == null || botLevelButton == null || botLevelLabel == null)
            {
                Debug.LogError("LobbyScreen: Inspector'da bağlanmamış alan var.", this);
                enabled = false;
                return;
            }

            if (minigameButtonTemplate != null)
            {
                minigameButtonTemplate.gameObject.SetActive(false);
            }

            _roundHandlers = new UnityEngine.Events.UnityAction[roundButtons.Length];
            for (int i = 0; i < roundButtons.Length; i++)
            {
                int rounds = MatchFlowSettings.AllowedRoundCounts[i];
                _roundHandlers[i] = () => RoundCountChosen?.Invoke(rounds);
                roundButtons[i].GetComponentInChildren<TMP_Text>().text = rounds.ToString();
            }

            // Bekleme meydanında hareket paneli etkilemesin, panel ok ile gizlenebilsin (yalnızca oyunda).
            if (Application.isPlaying && panel.GetComponent<LobbyPanelDock>() == null)
            {
                panel.AddComponent<LobbyPanelDock>();
            }

            panel.SetActive(false);
        }

        private void OnEnable()
        {
            for (int i = 0; i < roundButtons.Length; i++)
            {
                roundButtons[i].onClick.AddListener(_roundHandlers[i]);
            }

            readyButton.onClick.AddListener(OnReadyClicked);
            if (copyButton != null)
            {
                copyButton.onClick.AddListener(OnCopyClicked);
            }

            botsButton.onClick.AddListener(OnBotsClicked);
            botLevelButton.onClick.AddListener(OnBotLevelClicked);
            if (chaosButton != null)
            {
                chaosButton.onClick.AddListener(OnChaosClicked);
            }

            if (modeButton != null)
            {
                modeButton.onClick.AddListener(OnModeClicked);
            }

            if (rulesButton != null)
            {
                rulesButton.onClick.AddListener(OnRulesClicked);
            }

            if (rulesPanel != null)
            {
                rulesPanel.ChaosToggled += OnChaosClicked;
                rulesPanel.TeamsToggled += OnTeamsClicked;
                rulesPanel.RuleCycled += OnRuleCycled;
                rulesPanel.BoardMapCycled += OnBoardMapCycled;
                rulesPanel.Closed += OnRulesClosed;
            }

            for (int i = 0; kickButtons != null && i < kickButtons.Length; i++)
            {
                int card = i;
                kickButtons[i].onClick.AddListener(() => OnKickClicked(card));
            }

            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        }

        private void OnDisable()
        {
            for (int i = 0; i < roundButtons.Length; i++)
            {
                roundButtons[i].onClick.RemoveListener(_roundHandlers[i]);
            }

            readyButton.onClick.RemoveListener(OnReadyClicked);
            if (copyButton != null)
            {
                copyButton.onClick.RemoveListener(OnCopyClicked);
            }

            botsButton.onClick.RemoveListener(OnBotsClicked);
            botLevelButton.onClick.RemoveListener(OnBotLevelClicked);
            if (chaosButton != null)
            {
                chaosButton.onClick.RemoveListener(OnChaosClicked);
            }

            if (modeButton != null)
            {
                modeButton.onClick.RemoveListener(OnModeClicked);
            }

            if (rulesButton != null)
            {
                rulesButton.onClick.RemoveListener(OnRulesClicked);
            }

            if (rulesPanel != null)
            {
                rulesPanel.ChaosToggled -= OnChaosClicked;
                rulesPanel.TeamsToggled -= OnTeamsClicked;
                rulesPanel.RuleCycled -= OnRuleCycled;
                rulesPanel.BoardMapCycled -= OnBoardMapCycled;
                rulesPanel.Closed -= OnRulesClosed;
                rulesPanel.Close();
            }

            for (int i = 0; kickButtons != null && i < kickButtons.Length; i++)
            {
                kickButtons[i].onClick.RemoveAllListeners();
            }

            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
        }

        private void OnDestroy()
        {
            Unbind();
        }

        /// <summary>Oda kodunu gösterir (null/boş: ağsız oyun, kod grubu gizlenir). Aynı kod tekrar verilebilir.</summary>
        public void SetRoomCode(string code)
        {
            string value = string.IsNullOrEmpty(code) ? null : code;
            if (value == _roomCode)
            {
                return;
            }

            _roomCode = value;
            _copiedUntil = 0f;
            RedrawRoomCode();
        }

        private void Update()
        {
            // "Kopyalandı!" yazısı kısa süre sonra "Kopyala"ya döner.
            if (_copiedUntil > 0f && Time.unscaledTime >= _copiedUntil)
            {
                _copiedUntil = 0f;
                RedrawRoomCode();
            }
        }

        /// <summary>
        /// Mini oyunların ad anahtarlarını verir (maç listesinin sırasıyla). Liste kurulu değilse yalnızca saklanır.
        /// Aynı liste tekrar verilebilir; düğmeler yalnızca liste değişince yeniden kurulur.
        /// </summary>
        public void SetMinigames(IReadOnlyList<string> nameKeys)
        {
            string[] keys = nameKeys != null ? new string[nameKeys.Count] : Array.Empty<string>();
            for (int i = 0; i < keys.Length; i++)
            {
                keys[i] = nameKeys[i];
            }

            if (SameKeys(keys, _minigameNameKeys))
            {
                return;
            }

            _minigameNameKeys = keys;
            RebuildMinigameButtons();
            Redraw();
        }

        private static bool SameKeys(string[] a, string[] b)
        {
            if (a.Length != b.Length)
            {
                return false;
            }

            for (int i = 0; i < a.Length; i++)
            {
                if (a[i] != b[i])
                {
                    return false;
                }
            }

            return true;
        }

        private void RebuildMinigameButtons()
        {
            foreach (Button button in _minigameButtons)
            {
                if (button != null)
                {
                    Destroy(button.gameObject);
                }
            }

            _minigameButtons.Clear();
            if (!HasMinigameList)
            {
                return;
            }

            for (int i = 0; i < _minigameNameKeys.Length; i++)
            {
                int index = i;
                Button button = Instantiate(minigameButtonTemplate, minigameListParent);
                button.name = $"Minigame_{i}";
                button.gameObject.SetActive(true);
                button.onClick.AddListener(() => MinigameToggled?.Invoke(index));
                _minigameButtons.Add(button);
            }
        }

        /// <summary>Lobiyi gösterir ve değiştikçe günceller.</summary>
        public void Show(ILobbyView lobby, int localPlayerId)
        {
            Unbind();
            _lobby = lobby ?? throw new ArgumentNullException(nameof(lobby));
            _localPlayerId = localPlayerId;
            _lobby.Changed += Redraw;
            panel.SetActive(true);
            Redraw();

            // Gamepad ile de kullanılabilsin: "Hazırım" seçili gelir.
            if (UnityEngine.EventSystems.EventSystem.current != null)
            {
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(readyButton.gameObject);
            }
        }

        public void Hide()
        {
            Unbind();
            panel.SetActive(false);
        }

        private void Unbind()
        {
            if (_lobby != null)
            {
                _lobby.Changed -= Redraw;
                _lobby = null;
            }
        }

        private void Redraw()
        {
            if (_lobby == null)
            {
                return;
            }

            title.text = UiText.Get(LobbyTexts.Title);
            roundCountLabel.text = UiText.Get(LobbyTexts.RoundCount);
            hint.text = UiText.Get(LobbyTexts.Hint);

            bool isHost = _localPlayerId == _lobby.HostId;
            for (int i = 0; i < roundButtons.Length; i++)
            {
                bool selected = MatchFlowSettings.AllowedRoundCounts[i] == _lobby.RoundCount;
                roundButtons[i].interactable = isHost && MatchFlowSettings.AllowedRoundCounts[i] <= _lobby.MaxRoundCount;
                roundButtons[i].image.color = selected ? selectedRoundColor : Color.white;
            }

            for (int i = 0; i < playerRows.Length; i++)
            {
                bool used = i < _lobby.Players.Count;
                if (!used)
                {
                    RedrawKick(i, false);
                }

                GameObject card = playerCards != null && i < playerCards.Length ? playerCards[i] : null;
                (card != null ? card : playerRows[i].gameObject).SetActive(used);
                if (!used)
                {
                    continue;
                }

                int playerId = _lobby.Players[i];
                playerRows[i].text = PlayerRow(playerId);
                RedrawKick(i, isHost && playerId != _lobby.HostId && playerId < LobbyState.FirstBotId);
                if (playerCardBackgrounds != null && i < playerCardBackgrounds.Length && playerCardBackgrounds[i] != null)
                {
                    playerCardBackgrounds[i].color = _lobby.IsReady(playerId) ? readyCardColor : waitingCardColor;
                }

                if (playerSwatches != null && i < playerSwatches.Length && playerSwatches[i] != null)
                {
                    playerSwatches[i].color = PlayerColors[i % PlayerColors.Length];
                }
            }

            RedrawRoomCode();

            readyLabel.text = UiText.Get(_lobby.IsReady(_localPlayerId) ? LobbyTexts.CancelReady : LobbyTexts.ReadyButton);

            botsButton.interactable = isHost;
            botLevelButton.interactable = isHost;
            botsLabel.text = UiText.Get(_lobby.BotCount > 0 ? LobbyTexts.RemoveBots : LobbyTexts.FillBots);
            botLevelLabel.text = UiText.Get(LobbyTexts.BotLevel, UiText.Get(LobbyTexts.LevelName(_lobby.BotLevel)));
            RedrawMinigames(isHost);
            if (chaosButton != null)
            {
                chaosButton.interactable = isHost;
                if (chaosLabel != null)
                {
                    chaosLabel.text = UiText.Get(_lobby.ChaosRules ? LobbyTexts.ChaosOn : LobbyTexts.ChaosOff);
                }
            }

            if (modeButton != null)
            {
                modeButton.interactable = isHost;
                if (modeLabel != null)
                {
                    modeLabel.text = UiText.Get(_lobby.Mode == MatchMode.Board ? LobbyTexts.ModeBoard : LobbyTexts.ModeClassic);
                }
            }

            if (rulesLabel != null)
            {
                rulesLabel.text = UiText.Get(LobbyTexts.Rules);
            }

            if (rulesPanel != null)
            {
                rulesPanel.Redraw(_lobby, isHost);
            }

            // Takım modunda koltuk renkleri takım rengini gösterir (1-2. Kırmızı, 3-4. Mavi).
            bool teams = _lobby.Teams;
            for (int i = 0; teams && playerSwatches != null && i < playerSwatches.Length; i++)
            {
                if (playerSwatches[i] != null)
                {
                    playerSwatches[i].color = PlayerColors[TeamRanking.TeamOfIndex(i) % PlayerColors.Length];
                }
            }

            if (teams && _lobby.Players.Count != TeamRanking.RequiredPlayers)
            {
                hint.text = UiText.Get(LobbyTexts.TeamsNeedFour);
            }
        }

        private void RedrawMinigames(bool isHost)
        {
            bool show = HasMinigameList && _minigameButtons.Count > 0 && _lobby.MinigameCount > 0;
            if (minigameListParent != null)
            {
                minigameListParent.gameObject.SetActive(show);
            }

            if (minigameListLabel != null)
            {
                minigameListLabel.gameObject.SetActive(show);
            }

            if (!show)
            {
                return;
            }

            int enabledCount = 0;
            for (int i = 0; i < _minigameButtons.Count; i++)
            {
                bool enabled = _lobby.IsMinigameEnabled(i);
                if (enabled)
                {
                    enabledCount++;
                }

                Button button = _minigameButtons[i];
                bool locked = _lobby.IsMinigameLocked(i);
                button.interactable = isHost && i < _lobby.MinigameCount && !locked;
                button.image.color = enabled ? selectedRoundColor : minigameOffColor;
                TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
                if (label != null)
                {
                    string name = string.IsNullOrEmpty(_minigameNameKeys[i]) ? string.Empty : UiText.Get(_minigameNameKeys[i]);
                    // Demo: kilitli oyun "tam sürüm" işaretiyle görünür (ne kaçırdığını görsün).
                    label.text = locked ? "<alpha=#88>" + name + " · " + UiText.Get(LobbyTexts.FullVersion) : name;
                }
            }

            if (minigameListLabel != null)
            {
                minigameListLabel.text = UiText.Get(LobbyTexts.Minigames, enabledCount, _minigameButtons.Count);
            }
        }

        private void RedrawRoomCode()
        {
            if (roomCodeGroup == null)
            {
                return;
            }

            roomCodeGroup.SetActive(_roomCode != null);
            if (_roomCode == null)
            {
                return;
            }

            if (roomCodeLabel != null)
            {
                roomCodeLabel.text = UiText.Get(LobbyTexts.RoomCode, FormatCode(_roomCode));
                // Kod tek satırda kalsın ("471 254" ikiye bölünmesin); sığmazsa yazı küçülür.
                if (roomCodeLabel.textWrappingMode != TextWrappingModes.NoWrap)
                {
                    roomCodeLabel.textWrappingMode = TextWrappingModes.NoWrap;
                    roomCodeLabel.fontSizeMax = roomCodeLabel.fontSize;
                    roomCodeLabel.fontSizeMin = Mathf.Min(18f, roomCodeLabel.fontSize);
                    roomCodeLabel.enableAutoSizing = true;
                }
            }

            if (copyLabel != null)
            {
                copyLabel.text = UiText.Get(_copiedUntil > 0f ? LobbyTexts.Copied : LobbyTexts.Copy);
            }
        }

        private void OnCopyClicked()
        {
            if (_roomCode == null)
            {
                return;
            }

            // C3: kod tek başına değil, arkadaşa gönderilecek davet metniyle kopyalanır (katılma ekranı metinden kodu çıkarır).
            CopyToClipboard(UiText.Get(LobbyTexts.Invite, _roomCode));
            _copiedUntil = Time.unscaledTime + copiedSeconds;
            RedrawRoomCode();
        }

        private string PlayerRow(int playerId)
        {
            string name = UiText.PlayerName(playerId);
            if (playerId == _lobby.HostId)
            {
                name = UiText.Get(LobbyTexts.HostName, name);
            }

            return UiText.Get(_lobby.IsReady(playerId) ? LobbyTexts.PlayerReady : LobbyTexts.PlayerWaiting, name);
        }

        private void OnReadyClicked()
        {
            if (_lobby != null)
            {
                ReadyToggled?.Invoke(!_lobby.IsReady(_localPlayerId));
            }
        }

        private void OnBotsClicked() => BotsToggled?.Invoke();

        private void OnBotLevelClicked() => BotLevelCycled?.Invoke();

        private void OnChaosClicked() => ChaosToggled?.Invoke();

        private void OnModeClicked() => ModeToggled?.Invoke();

        private void OnTeamsClicked() => TeamsToggled?.Invoke();

        private void OnRuleCycled(RuleKind kind) => RuleCycled?.Invoke(kind);

        private void OnBoardMapCycled() => BoardMapCycled?.Invoke();

        private void OnRulesClicked()
        {
            if (rulesPanel != null && _lobby != null)
            {
                rulesPanel.Open(_lobby, _localPlayerId == _lobby.HostId);
            }
        }

        private void OnRulesClosed()
        {
            if (rulesButton != null && UnityEngine.EventSystems.EventSystem.current != null)
            {
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(rulesButton.gameObject);
            }
        }

        private void OnKickClicked(int card)
        {
            if (_lobby != null && card < _lobby.Players.Count)
            {
                KickRequested?.Invoke(_lobby.Players[card]);
            }
        }

        private void RedrawKick(int card, bool visible)
        {
            if (kickButtons == null || card >= kickButtons.Length || kickButtons[card] == null)
            {
                return;
            }

            kickButtons[card].gameObject.SetActive(visible);
            TMP_Text label = kickButtons[card].GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                label.text = UiText.Get(LobbyTexts.Kick);
            }
        }

        private void OnLocaleChanged(Locale _) => Redraw();
    }
}
