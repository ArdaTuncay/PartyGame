using System;
using Kaos.Network;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

namespace Kaos.UI
{
    /// <summary>
    /// Ana menü (F09.3; geliştirici menüsünün yerine): Oda Kur, Odaya Katıl (kod ekranı), Botlarla Oyna, Çıkış.
    /// Ekranlar UIScreenManager ile açılır; Geri = Esc / B. Ağ işini kendisi yapmaz: istekleri olay olarak yayınlar,
    /// MainMenuConnector bağlantıyı kurar ve sonucu Show... yöntemleriyle bildirir.
    /// </summary>
    public sealed class MainMenu : MonoBehaviour
    {
        [SerializeField] private UIScreenManager screens;
        [SerializeField] private UIScreen joinScreen;

        [Header("Ana ekran")]
        [SerializeField] private Button hostButton;
        [SerializeField] private Button openJoinButton;
        [SerializeField] private Button soloButton;
        [SerializeField] private Button quitButton;

        [Tooltip("Antrenman düğmesi (isteğe bağlı, F17.1): tek başına, maçsız deneme sahnesi.")]
        [SerializeField] private Button trainingButton;

        [Tooltip("Hızlı Oyun düğmesi (isteğe bağlı, F19.1): açık bir odaya katılır ya da yeni açık oda kurar.")]
        [SerializeField] private Button quickButton;

        [Tooltip("Yerel Oyun düğmesi (isteğe bağlı, F18): aynı bilgisayarda gamepadlerle 2-4 oyuncu.")]
        [SerializeField] private Button localButton;

        [Tooltip("Ayarlar düğmesi ve ekranı (isteğe bağlı; ikisi de bağlıysa çalışır).")]
        [SerializeField] private Button settingsButton;
        [SerializeField] private SettingsMenu settingsMenu;

        [Tooltip("Kostüm dolabı düğmesi ve ekranı (F12.6; isteğe bağlı).")]
        [SerializeField] private Button cosmeticsButton;
        [SerializeField] private CosmeticMenu cosmeticMenu;

        [Header("Katıl ekranı")]
        [SerializeField] private TMP_InputField codeInput;
        [SerializeField] private Button joinButton;
        [SerializeField] private Button backButton;

        [Tooltip("Hata penceresi (isteğe bağlı): hata olunca durum satırına ek olarak \"Tamam\" düğmeli pencere açılır.")]
        [SerializeField] private MessageDialog errorDialog;

        [Tooltip("Durum metni (her ekranda altta). Tablo: UI; gösterilen anahtarı bu betik değiştirir.")]
        [SerializeField] private LocalizeStringEvent status;

        /// <summary>Oda kurma isteği. Dinleyen yoksa ağ henüz kurulmamış demektir.</summary>
        public event Action HostRequested;

        /// <summary>Kodla katılma isteği. Gelen kod denetlenmiştir (6 rakam).</summary>
        public event Action<string> JoinRequested;

        /// <summary>Tek başına, botlarla oynama isteği.</summary>
        public event Action SoloRequested;

        /// <summary>Hızlı oyun isteği (F19.1).</summary>
        public event Action QuickRequested;

        /// <summary>"Maça Geri Dön" (F19.2): bağlantısı kopan oyuncu son oturuma döner.</summary>
        public event Action RejoinRequested;

        private Button _rejoinButton;

        /// <summary>Yerel oyun isteği (F18).</summary>
        public event Action LocalRequested;

        /// <summary>Antrenman isteği (F17.1).</summary>
        public event Action TrainingRequested;

        /// <summary>Şu an gösterilen durum metninin çeviri anahtarı.</summary>
        public string StatusKey { get; private set; }

        private Button[] AllButtons
        {
            get
            {
                var list = new System.Collections.Generic.List<Button> { hostButton, openJoinButton, soloButton, quitButton, joinButton, backButton };
                if (settingsButton != null)
                {
                    list.Add(settingsButton);
                }

                if (trainingButton != null)
                {
                    list.Add(trainingButton);
                }

                if (localButton != null)
                {
                    list.Add(localButton);
                }

                if (quickButton != null)
                {
                    list.Add(quickButton);
                }

                return list.ToArray();
            }
        }

        private void Awake()
        {
            if (screens == null || joinScreen == null || hostButton == null || openJoinButton == null || soloButton == null ||
                quitButton == null || codeInput == null || joinButton == null || backButton == null || status == null)
            {
                Debug.LogError("MainMenu: Inspector'da bağlanmamış alan var.", this);
                enabled = false;
                return;
            }

            codeInput.characterLimit = RoomCode.Length;
            CreateVersionLabel();
        }

        /// <summary>Sağ altta sürüm (ve demoysa "Demo") yazısı (Aşama D).</summary>
        private void CreateVersionLabel()
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null)
            {
                return;
            }

            var go = new GameObject("VersionLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
            var rect = (RectTransform)go.transform;
            rect.SetParent(canvas.transform, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0f);
            rect.anchoredPosition = new Vector2(-20f, 14f);
            rect.sizeDelta = new Vector2(500f, 36f);
            var label = go.GetComponent<TextMeshProUGUI>();
            label.text = UiText.Get(MenuTexts.Version, Application.version) +
                         (Kaos.GameEdition.IsDemo ? "  ·  " + UiText.Get(MenuTexts.Demo) : string.Empty);
            label.fontSize = 22f;
            label.alignment = TextAlignmentOptions.BottomRight;
            label.color = new Color(1f, 1f, 1f, 0.6f);
            label.raycastTarget = false;
        }

        private void OnEnable()
        {
            hostButton.onClick.AddListener(OnHostClicked);
            openJoinButton.onClick.AddListener(OnOpenJoinClicked);
            soloButton.onClick.AddListener(OnSoloClicked);
            if (trainingButton != null)
            {
                trainingButton.onClick.AddListener(OnTrainingClicked);
            }

            if (localButton != null)
            {
                localButton.onClick.AddListener(OnLocalClicked);
            }

            if (quickButton != null)
            {
                quickButton.onClick.AddListener(OnQuickClicked);
            }

            quitButton.onClick.AddListener(OnQuitClicked);
            joinButton.onClick.AddListener(OnJoinClicked);
            backButton.onClick.AddListener(screens.Back);
            codeInput.onSubmit.AddListener(OnCodeSubmitted);
            if (errorDialog != null)
            {
                errorDialog.Closed += OnErrorDialogClosed;
            }

            if (settingsButton != null && settingsMenu != null)
            {
                settingsButton.onClick.AddListener(settingsMenu.Open);
                settingsMenu.Closed += OnSettingsClosed;
            }

            if (cosmeticsButton != null && cosmeticMenu != null)
            {
                cosmeticsButton.onClick.AddListener(cosmeticMenu.Open);
                cosmeticMenu.Closed += OnCosmeticsClosed;
            }
        }

        private void OnCosmeticsClosed()
        {
            if (UnityEngine.EventSystems.EventSystem.current != null && cosmeticsButton != null)
            {
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(cosmeticsButton.gameObject);
            }
        }

        private void OnDisable()
        {
            hostButton.onClick.RemoveListener(OnHostClicked);
            openJoinButton.onClick.RemoveListener(OnOpenJoinClicked);
            soloButton.onClick.RemoveListener(OnSoloClicked);
            if (trainingButton != null)
            {
                trainingButton.onClick.RemoveListener(OnTrainingClicked);
            }

            if (localButton != null)
            {
                localButton.onClick.RemoveListener(OnLocalClicked);
            }

            if (quickButton != null)
            {
                quickButton.onClick.RemoveListener(OnQuickClicked);
            }

            quitButton.onClick.RemoveListener(OnQuitClicked);
            joinButton.onClick.RemoveListener(OnJoinClicked);
            backButton.onClick.RemoveListener(screens.Back);
            codeInput.onSubmit.RemoveListener(OnCodeSubmitted);
            if (errorDialog != null)
            {
                errorDialog.Closed -= OnErrorDialogClosed;
            }

            if (settingsButton != null && settingsMenu != null)
            {
                settingsButton.onClick.RemoveListener(settingsMenu.Open);
                settingsMenu.Closed -= OnSettingsClosed;
            }

            if (cosmeticsButton != null && cosmeticMenu != null)
            {
                cosmeticsButton.onClick.RemoveListener(cosmeticMenu.Open);
                cosmeticMenu.Closed -= OnCosmeticsClosed;
            }
        }

        private void Start()
        {
            ShowIdle();
            CreateRejoinButton();
        }

        /// <summary>Son 20 dakikada kopulan bir maç varsa menünün başına "Maça Geri Dön" düğmesi eklenir (F19.2).</summary>
        private void CreateRejoinButton()
        {
            if (quickButton == null || !DeviceIdentity.TryGetRejoin(out _, out _))
            {
                return;
            }

            _rejoinButton = Instantiate(quickButton, quickButton.transform.parent);
            _rejoinButton.name = "RejoinButton";
            _rejoinButton.transform.SetSiblingIndex(quickButton.transform.GetSiblingIndex());
            _rejoinButton.onClick = new Button.ButtonClickedEvent();
            foreach (Component c in _rejoinButton.GetComponentsInChildren<Component>(true))
            {
                if (c != null && c.GetType().Name.Contains("LocalizeString"))
                {
                    Destroy(c); // Yazıyı kod verir.
                }
            }

            TMP_Text label = _rejoinButton.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                label.text = UiText.Get(MenuTexts.Rejoin);
            }

            _rejoinButton.onClick.AddListener(() =>
            {
                ShowConnecting();
                _rejoinButton.gameObject.SetActive(false);
                RejoinRequested?.Invoke();
            });
        }

        /// <summary>Başlangıç durumu: düğmeler açık.</summary>
        public void ShowIdle()
        {
            SetControlsInteractable(true);
            SetStatus(DevLobbyTexts.StatusIdle);
        }

        /// <summary>Bağlanılıyor: düğmeler kapalı.</summary>
        public void ShowConnecting()
        {
            SetControlsInteractable(false);
            SetStatus(DevLobbyTexts.StatusConnecting);
        }

        /// <summary>Hata ya da bilgi mesajı gösterir ve düğmeleri yeniden açar. Anahtar: DevLobbyTexts.</summary>
        public void ShowError(string messageKey)
        {
            SetControlsInteractable(true);
            SetStatus(messageKey);
            if (errorDialog != null && enabled)
            {
                errorDialog.Show(messageKey);
            }
        }

        private void OnSettingsClosed()
        {
            if (UnityEngine.EventSystems.EventSystem.current != null)
            {
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(settingsButton.gameObject);
            }
        }

        private void OnErrorDialogClosed()
        {
            // Odak ana ekrana dönsün (gamepad ile devam edilebilsin).
            if (UnityEngine.EventSystems.EventSystem.current != null)
            {
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(screens.Top != null &&
                    screens.Top == joinScreen ? codeInput.gameObject : hostButton.gameObject);
            }
        }

        private void OnHostClicked() => Request(HostRequested);

        private void OnSoloClicked() => Request(SoloRequested);

        private void OnTrainingClicked() => Request(TrainingRequested);

        private void OnLocalClicked() => Request(LocalRequested);

        private void OnQuickClicked() => Request(QuickRequested);

        private void Request(Action request)
        {
            if (request == null)
            {
                ShowError(DevLobbyTexts.StatusNetworkMissing);
                return;
            }

            ShowConnecting();
            request.Invoke();
        }

        private void OnOpenJoinClicked()
        {
            screens.Open(joinScreen);
            codeInput.text = string.Empty;
        }

        private void OnJoinClicked()
        {
            if (!RoomCode.TryExtract(codeInput.text, out string code))
            {
                ShowError(DevLobbyTexts.ErrorInvalidCode);
                return;
            }

            if (JoinRequested == null)
            {
                ShowError(DevLobbyTexts.StatusNetworkMissing);
                return;
            }

            ShowConnecting();
            JoinRequested.Invoke(code);
        }

        private void OnCodeSubmitted(string _) => OnJoinClicked();

        private static void OnQuitClicked()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void SetStatus(string key)
        {
            StatusKey = key;
            status.SetEntry(key);
            // Boştaki ipucu ("Bir oda kur ya da kodla katıl") gösterilmez; yalnızca bağlanma ve hata mesajları görünür.
            status.gameObject.SetActive(key != DevLobbyTexts.StatusIdle);
        }

        private void SetControlsInteractable(bool value)
        {
            foreach (Button button in AllButtons)
            {
                button.interactable = value;
            }

            codeInput.interactable = value;
        }
    }
}
