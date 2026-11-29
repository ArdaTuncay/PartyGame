using System;
using System.Collections.Generic;
using System.Linq;
using Kaos.Player;
using Kaos.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Kaos.UI
{
    /// <summary>
    /// Ayar ekranı (F10.2, F10.4, F10.5): dil, ses, grafik ve tuş atama. Panel ortak arayüz prefab'larından açılışta
    /// koddan kurulur (menü ve oyun içi duraklatma aynı bileşeni kullanır). Her satır tek bir düğmedir: tıklayınca
    /// sıradaki değere geçer (gamepad ile de kullanılır). Değişiklik hemen kaydedilir ve uygulanır (GameSettings).
    /// Tuş atama, KaosControls'un bir kopyası üzerinde yapılır; sonuç ayar dosyasına yazılır, oyuncunun girdisi
    /// ayarlar değişince kendini günceller (PlayerInputReader).
    /// </summary>
    public sealed class SettingsMenu : MonoBehaviour
    {
        private enum Page
        {
            Closed,
            Main,
            Controls,
        }

        private const float RowHeight = 54f;
        private const float RowSpacing = 8f;

        [SerializeField] private GameObject panelPrefab;
        [SerializeField] private GameObject titlePrefab;
        [SerializeField] private GameObject bodyPrefab;
        [SerializeField] private GameObject buttonPrefab;

        [Tooltip("Tuş atama için varsayılan girdi dosyası (KaosControls).")]
        [SerializeField] private InputActionAsset controls;

        private RectTransform _dim;
        private RectTransform _panel;
        private InputAction _cancel;
        private Page _page = Page.Closed;
        private InputActionAsset _work;
        private InputActionRebindingExtensions.RebindingOperation _rebind;
        private int _selectedRow;
        private readonly List<GameObject> _rows = new List<GameObject>();

        /// <summary>Ayar ekranı kapandı.</summary>
        public event Action Closed;

        public bool IsOpen => _page != Page.Closed;

        /// <summary>Son kapanış karesi: aynı Geri tuşuna tepki veren diğer ekranlar (duraklatma) bunu görüp yok sayar.</summary>
        public int LastCloseFrame { get; private set; } = -1;

        private void Awake()
        {
            if (panelPrefab == null || titlePrefab == null || bodyPrefab == null || buttonPrefab == null)
            {
                Debug.LogError("SettingsMenu: Inspector'da bağlanmamış prefab var.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            var module = FindFirstObjectByType<InputSystemUIInputModule>();
            _cancel = module != null && module.cancel != null ? module.cancel.action : null;
            if (_cancel != null)
            {
                _cancel.performed += OnCancel;
            }
        }

        private void OnDisable()
        {
            if (_cancel != null)
            {
                _cancel.performed -= OnCancel;
            }

            _rebind?.Dispose();
            _rebind = null;
        }

        /// <summary>Ayar ekranını ana sayfasıyla açar.</summary>
        public void Open()
        {
            if (!enabled || IsOpen)
            {
                return;
            }

            _selectedRow = 0;
            ShowPage(Page.Main);
        }

        /// <summary>Esc / B: tuş dinliyorsa vazgeçer, tuş sayfasındaysa ana sayfaya, ana sayfadaysa kapatır.</summary>
        public void Back()
        {
            if (_rebind != null)
            {
                _rebind.Cancel();
                return;
            }

            switch (_page)
            {
                case Page.Controls:
                    _selectedRow = 0;
                    ShowPage(Page.Main);
                    break;
                case Page.Main:
                    Close();
                    break;
            }
        }

        private void OnCancel(InputAction.CallbackContext _)
        {
            if (IsOpen)
            {
                Back();
            }
        }

        private void Close()
        {
            _page = Page.Closed;
            LastCloseFrame = Time.frameCount;
            if (_dim != null)
            {
                _dim.gameObject.SetActive(false);
            }

            Closed?.Invoke();
        }

        private void ShowPage(Page page)
        {
            _page = page;
            EnsureBuilt();
            _dim.gameObject.SetActive(true);
            _dim.SetAsLastSibling();

            for (int i = _panel.childCount - 1; i >= 0; i--)
            {
                Destroy(_panel.GetChild(i).gameObject);
            }

            _rows.Clear();
            if (page == Page.Main)
            {
                BuildMain();
            }
            else
            {
                BuildControls();
            }

            if (EventSystem.current != null && _rows.Count > 0)
            {
                EventSystem.current.SetSelectedGameObject(_rows[Mathf.Clamp(_selectedRow, 0, _rows.Count - 1)]);
            }
        }

        // ---------------- Ana sayfa ----------------

        private void BuildMain()
        {
            SettingsData s = GameSettings.Current;
            AddTitle(UiText.Get(SettingsTexts.Title));

            AddRow(UiText.Get(SettingsTexts.Language, LanguageName(GameSettings.CurrentLanguage())), () =>
            {
                IReadOnlyList<string> langs = GameSettings.AvailableLanguages();
                s.language = LanguageSelector.Next(GameSettings.CurrentLanguage(), langs);
                Apply();
            });
            AddRow(UiText.Get(SettingsTexts.Master, SettingsMath.ToPercent(s.masterVolume)), () => { s.masterVolume = SettingsMath.NextVolume(s.masterVolume); Apply(); });
            AddRow(UiText.Get(SettingsTexts.Music, SettingsMath.ToPercent(s.musicVolume)), () => { s.musicVolume = SettingsMath.NextVolume(s.musicVolume); Apply(); });
            AddRow(UiText.Get(SettingsTexts.Sfx, SettingsMath.ToPercent(s.sfxVolume)), () => { s.sfxVolume = SettingsMath.NextVolume(s.sfxVolume); Apply(); });
            AddRow(UiText.Get(s.fullscreen ? SettingsTexts.FullscreenOn : SettingsTexts.FullscreenOff), () => { s.fullscreen = !s.fullscreen; Apply(); });
            AddRow(UiText.Get(s.vSync ? SettingsTexts.VSyncOn : SettingsTexts.VSyncOff), () => { s.vSync = !s.vSync; Apply(); });

            string[] qualityNames = QualitySettings.names;
            int quality = s.quality >= 0 ? s.quality : QualitySettings.GetQualityLevel();
            AddRow(UiText.Get(SettingsTexts.Quality, qualityNames.Length > 0 ? qualityNames[Mathf.Clamp(quality, 0, qualityNames.Length - 1)] : "-"),
                () => { s.quality = SettingsMath.NextIndex(quality, qualityNames.Length); Apply(); });

            List<(int Width, int Height)> resolutions = SettingsMath.DistinctResolutions(
                Screen.resolutions.Select(r => (r.width, r.height)));
            int current = SettingsMath.IndexOfResolution(resolutions, s.resolutionWidth > 0 ? s.resolutionWidth : Screen.width,
                s.resolutionWidth > 0 ? s.resolutionHeight : Screen.height);
            string resolutionLabel = resolutions.Count > 0 ? $"{resolutions[current].Width}x{resolutions[current].Height}" : $"{Screen.width}x{Screen.height}";
            AddRow(UiText.Get(SettingsTexts.Resolution, resolutionLabel), () =>
            {
                if (resolutions.Count == 0)
                {
                    return;
                }

                (int w, int h) = resolutions[SettingsMath.NextIndex(current, resolutions.Count)];
                s.resolutionWidth = w;
                s.resolutionHeight = h;
                Apply();
            });

            AddRow(UiText.Get(SettingsTexts.Controls), () => { _selectedRow = 0; ShowPage(Page.Controls); });
            AddRow(UiText.Get(SettingsTexts.Back), Close);
        }

        private void Apply()
        {
            GameSettings.Save();
            ShowPage(_page); // Yazıları yenile; seçili satır korunur.
        }

        private static string LanguageName(string code)
        {
            return string.IsNullOrEmpty(code) ? "-" : UiText.Get(SettingsTexts.LanguageNamePrefix + code);
        }

        // ---------------- Tuş atama ----------------

        private void BuildControls()
        {
            EnsureWorkCopy();
            AddTitle(UiText.Get(SettingsTexts.Controls));
            AddText(UiText.Get(SettingsTexts.Keyboard));
            AddBindingRow(SettingsTexts.MoveUp, InputActionNames.Move, "Keyboard", "up");
            AddBindingRow(SettingsTexts.MoveDown, InputActionNames.Move, "Keyboard", "down");
            AddBindingRow(SettingsTexts.MoveLeft, InputActionNames.Move, "Keyboard", "left");
            AddBindingRow(SettingsTexts.MoveRight, InputActionNames.Move, "Keyboard", "right");
            AddBindingRow(SettingsTexts.Jump, InputActionNames.Jump, "Keyboard", null);
            AddBindingRow(SettingsTexts.Grab, InputActionNames.Grab, "Keyboard", null);
            AddText(UiText.Get(SettingsTexts.Gamepad));
            AddBindingRow(SettingsTexts.Jump, InputActionNames.Jump, "Gamepad", null);
            AddBindingRow(SettingsTexts.Grab, InputActionNames.Grab, "Gamepad", null);
            AddRow(UiText.Get(SettingsTexts.Reset), ResetBindings);
            AddRow(UiText.Get(SettingsTexts.Back), () => { _selectedRow = 0; ShowPage(Page.Main); });
        }

        private void EnsureWorkCopy()
        {
            if (_work == null && controls != null)
            {
                _work = Instantiate(controls);
            }

            if (_work == null)
            {
                return;
            }

            string json = GameSettings.Current.bindingOverrides;
            _work.RemoveAllBindingOverrides();
            if (!string.IsNullOrEmpty(json))
            {
                _work.LoadBindingOverridesFromJson(json);
            }
        }

        private void AddBindingRow(string labelKey, string actionName, string group, string compositePart)
        {
            InputAction action = _work != null ? _work.FindAction($"{InputActionNames.GameplayMap}/{actionName}") : null;
            int index = action != null ? FindBinding(action, group, compositePart) : -1;
            if (index < 0)
            {
                return;
            }

            string key = action.GetBindingDisplayString(index);
            AddRow(UiText.Get(SettingsTexts.BindingRow, UiText.Get(labelKey), key), () => StartRebind(action, index));
        }

        private static int FindBinding(InputAction action, string group, string compositePart)
        {
            for (int i = 0; i < action.bindings.Count; i++)
            {
                InputBinding b = action.bindings[i];
                bool inGroup = b.groups != null && b.groups.Contains(group);
                if (compositePart != null ? b.isPartOfComposite && b.name == compositePart && inGroup
                                          : !b.isComposite && !b.isPartOfComposite && inGroup && b.effectivePath.Length > 0)
                {
                    // Tuş atama yalnızca düğme/tuş ister: analog çubuk (sol çubuk) atlanır.
                    if (compositePart == null && b.effectivePath.EndsWith("Stick", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    return i;
                }
            }

            return -1;
        }

        private void StartRebind(InputAction action, int index)
        {
            if (_rebind != null)
            {
                return;
            }

            // Dinleme sırasında satır yazısı "Bir tuşa bas..." olur.
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null)
            {
                TMP_Text label = EventSystem.current.currentSelectedGameObject.GetComponentInChildren<TMP_Text>(true);
                if (label != null)
                {
                    label.text = UiText.Get(SettingsTexts.PressKey);
                }
            }

            action.Disable();
            _rebind = action.PerformInteractiveRebinding(index)
                .WithControlsExcluding("<Mouse>/position")
                .WithControlsExcluding("<Mouse>/delta")
                .WithCancelingThrough("<Keyboard>/escape")
                .OnMatchWaitForAnother(0.1f)
                .OnComplete(op =>
                {
                    FinishRebind();
                    GameSettings.Current.bindingOverrides = _work.SaveBindingOverridesAsJson();
                    GameSettings.Save();
                    ShowPage(Page.Controls);
                })
                .OnCancel(op =>
                {
                    FinishRebind();
                    ShowPage(Page.Controls);
                });
            _rebind.Start();
        }

        private void FinishRebind()
        {
            _rebind?.Dispose();
            _rebind = null;
        }

        private void ResetBindings()
        {
            GameSettings.Current.bindingOverrides = string.Empty;
            GameSettings.Save();
            ShowPage(Page.Controls);
        }

        // ---------------- Yardımcılar ----------------

        private void AddTitle(string text) => Instantiate(titlePrefab, _panel).GetComponentInChildren<TMP_Text>(true).text = text;

        private void AddText(string text) => Instantiate(bodyPrefab, _panel).GetComponentInChildren<TMP_Text>(true).text = text;

        private void AddRow(string label, Action onClick)
        {
            GameObject go = Instantiate(buttonPrefab, _panel);
            go.GetComponentInChildren<TMP_Text>(true).text = label;
            if (!go.TryGetComponent(out LayoutElement size))
            {
                size = go.AddComponent<LayoutElement>();
            }

            size.minHeight = size.preferredHeight = RowHeight; // Çok satırlı sayfalar 1080p'ye sığsın.
            int row = _rows.Count;
            go.GetComponent<Button>().onClick.AddListener(() =>
            {
                _selectedRow = row;
                onClick();
            });
            _rows.Add(go);
        }

        private void EnsureBuilt()
        {
            if (_dim != null)
            {
                return;
            }

            var go = new GameObject("SettingsDim", typeof(RectTransform), typeof(Image));
            _dim = (RectTransform)go.transform;
            _dim.SetParent(transform, false);
            _dim.anchorMin = Vector2.zero;
            _dim.anchorMax = Vector2.one;
            _dim.offsetMin = _dim.offsetMax = Vector2.zero;
            go.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.92f);

            GameObject panel = Instantiate(panelPrefab, _dim);
            _panel = (RectTransform)panel.transform;
            _panel.anchorMin = _panel.anchorMax = new Vector2(0.5f, 0.5f);
            _panel.pivot = new Vector2(0.5f, 0.5f);
            _panel.anchoredPosition = Vector2.zero;
            if (panel.TryGetComponent(out VerticalLayoutGroup layout))
            {
                layout.spacing = RowSpacing;
            }
        }
    }
}
