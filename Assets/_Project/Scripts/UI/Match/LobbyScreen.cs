using System;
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

        private ILobbyView _lobby;
        private int _localPlayerId;
        private UnityEngine.Events.UnityAction[] _roundHandlers;
        private string _roomCode;
        private float _copiedUntil;

        /// <summary>Karakter renkleriyle aynı (Placeholder_P1..P4); kartın karesi lobideki sıraya göre seçilir.</summary>
        public static readonly Color[] PlayerColors =
        {
            new Color32(0xE8, 0x57, 0x4A, 0xFF), new Color32(0x4A, 0x90, 0xE8, 0xFF),
            new Color32(0x5B, 0xC4, 0x6A, 0xFF), new Color32(0xF2, 0xC9, 0x4C, 0xFF),
        };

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

            _roundHandlers = new UnityEngine.Events.UnityAction[roundButtons.Length];
            for (int i = 0; i < roundButtons.Length; i++)
            {
                int rounds = MatchFlowSettings.AllowedRoundCounts[i];
                _roundHandlers[i] = () => RoundCountChosen?.Invoke(rounds);
                roundButtons[i].GetComponentInChildren<TMP_Text>().text = rounds.ToString();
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
                roundButtons[i].interactable = isHost;
                roundButtons[i].image.color = selected ? selectedRoundColor : Color.white;
            }

            for (int i = 0; i < playerRows.Length; i++)
            {
                bool used = i < _lobby.Players.Count;
                GameObject card = playerCards != null && i < playerCards.Length ? playerCards[i] : null;
                (card != null ? card : playerRows[i].gameObject).SetActive(used);
                if (!used)
                {
                    continue;
                }

                int playerId = _lobby.Players[i];
                playerRows[i].text = PlayerRow(playerId);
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

            CopyToClipboard(_roomCode);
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

        private void OnLocaleChanged(Locale _) => Redraw();
    }
}
