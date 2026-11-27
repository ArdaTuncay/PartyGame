using System;
using Kaos.Network;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Components;

namespace Kaos.UI
{
    /// <summary>
    /// Geliştirici menüsü (Faz 1): "Oda Kur" ve "Kodla Katıl".
    /// Ağ işini kendisi yapmaz; istekleri olay olarak yayınlar. Fusion gelince bağlantı yöneticisi bu olayları
    /// dinleyip sonucu Show... yöntemleriyle bildirecek. Faz 9'da gerçek ana menü ve lobiyle değiştirilecek.
    /// </summary>
    public sealed class DevLobbyMenu : MonoBehaviour
    {
        [SerializeField] private UnityEngine.UI.Button hostButton;
        [SerializeField] private UnityEngine.UI.Button joinButton;
        [SerializeField] private TMP_InputField codeInput;
        [SerializeField] private GameObject roomCodeGroup;
        [SerializeField] private TMP_Text roomCodeValue;

        [Tooltip("Durum metni. Tablo: UI; gösterilen anahtarı bu betik değiştirir.")]
        [SerializeField] private LocalizeStringEvent status;

        /// <summary>Oda kurma isteği. Dinleyen yoksa ağ henüz kurulmamış demektir.</summary>
        public event Action HostRequested;

        /// <summary>Kodla katılma isteği. Gelen kod denetlenmiştir (6 rakam).</summary>
        public event Action<string> JoinRequested;

        /// <summary>Şu an gösterilen durum metninin çeviri anahtarı.</summary>
        public string StatusKey { get; private set; }

        private void Awake()
        {
            if (hostButton == null || joinButton == null || codeInput == null ||
                roomCodeGroup == null || roomCodeValue == null || status == null)
            {
                Debug.LogError("DevLobbyMenu: Inspector'da bağlanmamış alan var.", this);
                enabled = false;
                return;
            }

            codeInput.characterLimit = RoomCode.Length;
        }

        private void OnEnable()
        {
            hostButton.onClick.AddListener(OnHostClicked);
            joinButton.onClick.AddListener(OnJoinClicked);
            codeInput.onSubmit.AddListener(OnCodeSubmitted);
        }

        private void OnDisable()
        {
            hostButton.onClick.RemoveListener(OnHostClicked);
            joinButton.onClick.RemoveListener(OnJoinClicked);
            codeInput.onSubmit.RemoveListener(OnCodeSubmitted);
        }

        private void Start()
        {
            ShowIdle();
        }

        /// <summary>Başlangıç durumu: düğmeler açık, oda kodu gizli.</summary>
        public void ShowIdle()
        {
            roomCodeGroup.SetActive(false);
            SetControlsInteractable(true);
            SetStatus(DevLobbyTexts.StatusIdle);
        }

        /// <summary>Bağlanılıyor: düğmeler kapalı.</summary>
        public void ShowConnecting()
        {
            SetControlsInteractable(false);
            SetStatus(DevLobbyTexts.StatusConnecting);
        }

        /// <summary>Oda kuruldu: kodu büyük yazar (diğer oyuncular bu kodla katılır).</summary>
        public void ShowRoomCode(string code)
        {
            roomCodeValue.text = code;
            roomCodeGroup.SetActive(true);
            SetControlsInteractable(false);
            SetStatus(DevLobbyTexts.StatusInRoom);
        }

        /// <summary>Hata ya da bilgi mesajı gösterir ve düğmeleri yeniden açar. Anahtar: DevLobbyTexts.</summary>
        public void ShowError(string messageKey)
        {
            SetControlsInteractable(true);
            SetStatus(messageKey);
        }

        private void OnHostClicked()
        {
            if (HostRequested == null)
            {
                ShowError(DevLobbyTexts.StatusNetworkMissing);
                return;
            }

            ShowConnecting();
            HostRequested.Invoke();
        }

        private void OnJoinClicked()
        {
            if (!RoomCode.TryNormalize(codeInput.text, out string code))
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

        private void OnCodeSubmitted(string _)
        {
            OnJoinClicked();
        }

        private void SetStatus(string key)
        {
            StatusKey = key;
            status.SetEntry(key);
        }

        private void SetControlsInteractable(bool value)
        {
            hostButton.interactable = value;
            joinButton.interactable = value;
            codeInput.interactable = value;
        }
    }
}
