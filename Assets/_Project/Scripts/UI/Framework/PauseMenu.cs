using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Kaos.UI
{
    /// <summary>
    /// Oyun içi duraklatma menüsü (F09 Adım 10): Esc / B ile açılır; "Devam" ve "Odadan Çık" (onaylı) sunar.
    /// Çevrimiçi oyun durmaz, zaman ölçeğine dokunulmaz. Panel, ortak arayüz prefab'larından ilk açılışta koddan kurulur
    /// ve ayrı bir tam ekran karartma katmanı olarak durur. Odadan çıkışı bu sınıf yapmaz: onay gelince
    /// <see cref="LeaveConfirmed"/> olayını verir (ağ kodu dinler).
    /// </summary>
    public sealed class PauseMenu : MonoBehaviour
    {
        [SerializeField] private GameObject panelPrefab;
        [SerializeField] private GameObject titlePrefab;
        [SerializeField] private GameObject bodyPrefab;
        [SerializeField] private GameObject buttonPrefab;

        private readonly PauseMenuFlow _flow = new PauseMenuFlow();
        private RectTransform _dim;
        private RectTransform _panel;
        private InputAction _cancel;
        private SettingsMenu _settings;
        private CosmeticMenu _cosmetics;

        /// <summary>Oda sahibi mi? Onay sorusundaki uyarı metni buna göre seçilir (ağ kodu bağlar).</summary>
        public Func<bool> IsHost { get; set; }

        /// <summary>Kullanıcı "Evet, çık" dedi.</summary>
        public event Action LeaveConfirmed;

        public PauseState State => _flow.State;

        private void Awake()
        {
            if (panelPrefab == null || titlePrefab == null || bodyPrefab == null || buttonPrefab == null)
            {
                Debug.LogError("PauseMenu: Inspector'da bağlanmamış prefab var.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            _settings = GetComponent<SettingsMenu>();
            if (_settings != null)
            {
                _settings.Closed += OnSettingsClosed;
            }

            _cosmetics = GetComponent<CosmeticMenu>();
            if (_cosmetics != null)
            {
                _cosmetics.Closed += OnSettingsClosed;
            }

            _flow.Changed += Redraw;
            var module = FindFirstObjectByType<InputSystemUIInputModule>();
            _cancel = module != null && module.cancel != null ? module.cancel.action : null;
            if (_cancel != null)
            {
                _cancel.performed += OnCancel;
            }
        }

        private void OnDisable()
        {
            if (_settings != null)
            {
                _settings.Closed -= OnSettingsClosed;
            }

            if (_cosmetics != null)
            {
                _cosmetics.Closed -= OnSettingsClosed;
            }

            _flow.Changed -= Redraw;
            if (_cancel != null)
            {
                _cancel.performed -= OnCancel;
            }
        }

        /// <summary>Esc / B ile aynı: menüyü açar ya da bir adım geri gider.</summary>
        public void Back() => _flow.Back();

        /// <summary>"Ayrıl" düğmesi: menüyü atlayıp doğrudan "çıkılsın mı?" sorusunu açar.</summary>
        public void AskLeave() => _flow.AskLeave();

        private void OnCancel(InputAction.CallbackContext _)
        {
            // Ayar ekranı açıkken ya da aynı Geri tuşuyla az önce kapandıysa duraklatma menüsü tepki vermez.
            if (_settings != null && (_settings.IsOpen || _settings.LastCloseFrame == Time.frameCount))
            {
                return;
            }

            if (_cosmetics != null && (_cosmetics.IsOpen || _cosmetics.LastCloseFrame == Time.frameCount))
            {
                return;
            }

            _flow.Back();
        }

        private void OnSettingsClosed()
        {
            if (_flow.IsOpen)
            {
                Redraw(); // Odak duraklatma menüsüne dönsün.
            }
        }

        private void Redraw()
        {
            if (!_flow.IsOpen)
            {
                if (_dim != null)
                {
                    _dim.gameObject.SetActive(false);
                }

                return;
            }

            EnsureDim();
            _dim.gameObject.SetActive(true);
            for (int i = _panel.childCount - 1; i >= 0; i--)
            {
                Destroy(_panel.GetChild(i).gameObject);
            }

            GameObject first;
            if (_flow.State == PauseState.Pause)
            {
                AddText(titlePrefab, UiText.Get(PauseTexts.Title));
                AddText(bodyPrefab, UiText.Get(PauseTexts.OnlineNote));
                first = ButtonIcon.Attach(AddButton(UiText.Get(PauseTexts.Resume), _flow.Resume), UiIcons.Play);
                if (_settings != null)
                {
                    ButtonIcon.Attach(AddButton(UiText.Get(SettingsTexts.Open), _settings.Open), UiIcons.Settings);
                }

                if (_cosmetics != null && Kaos.Cosmetics.CosmeticService.Catalog != null)
                {
                    ButtonIcon.Attach(AddButton(UiText.Get(Kaos.Cosmetics.CosmeticTexts.Open), _cosmetics.Open), UiIcons.Wardrobe);
                }

                ButtonIcon.Attach(AddButton(UiText.Get(PauseTexts.Leave), _flow.AskLeave), UiIcons.Logout);
            }
            else
            {
                bool host = IsHost != null && IsHost();
                AddText(titlePrefab, UiText.Get(PauseTexts.ConfirmTitle));
                AddText(bodyPrefab, UiText.Get(host ? PauseTexts.ConfirmHost : PauseTexts.ConfirmGuest));
                first = ButtonIcon.Attach(AddButton(UiText.Get(PauseTexts.ConfirmNo), _flow.DeclineLeave), UiIcons.Close); // Yanlışlıkla çıkmamak için ilk seçili: vazgeç.
                ButtonIcon.Attach(AddButton(UiText.Get(PauseTexts.ConfirmYes), OnConfirmed), UiIcons.Check);
            }

            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(first);
            }
        }

        private void OnConfirmed()
        {
            _flow.ConfirmLeave();
            LeaveConfirmed?.Invoke();
        }

        private void EnsureDim()
        {
            if (_dim != null)
            {
                return;
            }

            var go = new GameObject("PauseDim", typeof(RectTransform), typeof(Image));
            _dim = (RectTransform)go.transform;
            _dim.SetParent(transform, false);
            _dim.anchorMin = Vector2.zero;
            _dim.anchorMax = Vector2.one;
            _dim.offsetMin = _dim.offsetMax = Vector2.zero;
            go.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.88f); // Arkadaki düğmelere tıklanmasın (ışın alır).

            GameObject panel = Instantiate(panelPrefab, _dim);
            _panel = (RectTransform)panel.transform;
            _panel.anchorMin = _panel.anchorMax = new Vector2(0.5f, 0.5f);
            _panel.pivot = new Vector2(0.5f, 0.5f);
            _panel.anchoredPosition = Vector2.zero;
        }

        private void AddText(GameObject prefab, string text)
        {
            GameObject go = Instantiate(prefab, _panel);
            go.GetComponentInChildren<TMP_Text>(true).text = text;
        }

        private GameObject AddButton(string label, Action onClick)
        {
            GameObject go = Instantiate(buttonPrefab, _panel);
            go.GetComponentInChildren<TMP_Text>(true).text = label;
            go.GetComponent<Button>().onClick.AddListener(() => onClick());
            return go;
        }
    }
}
