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
    /// Lobi paneli (bekleme meydanında, karakter serbestçe dolaşırken) için girdi ve yerleşim kuralları (proje sahibi isteği 2026-12-03):
    /// <list type="bullet">
    /// <item>Hareket (WASD / sol analog / zıplama) paneli etkilemez: panel açıkken arayüz gezinmesi yalnızca gamepad'in sağ
    /// analoğuyla, onay sağ analog basma (R3) ya da RB ile yapılır; klavyede panel yalnızca fareyle kullanılır.
    /// Panel kapanınca arayüzün eski girdileri geri konur.</item>
    /// <item>Panelin sağ kenarındaki ok düğmesi, Tab / sol-sağ ok tuşları ya da gamepad View düğmesi paneli sola kaydırıp gizler/açar.</item>
    /// <item>Panel ekranı kaplamasın diye en fazla <see cref="MaxPanelScale"/> boyutunda çizilir.</item>
    /// </list>
    /// Yalnızca arayüz girdisidir; oyuncu hareket girdisi (oyuncu başına) değişmez.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class LobbyPanelDock : MonoBehaviour
    {
        public const float MaxPanelScale = 0.85f;
        private const float OpenX = 32f;
        private const float SlideSpeed = 9f;

        private RectTransform _rect;
        private RectTransform _tab;
        private RectTransform _tabIcon;
        private bool _collapsed;

        private InputSystemUIInputModule _module;
        private InputActionReference _savedMove;
        private InputActionReference _savedSubmit;
        private InputActionAsset _asset; // Arayüze bağlanan eylemler bir eylem dosyasına ait olmalı (Input System kuralı).
        private InputAction _navigate;
        private InputAction _submit;

        /// <summary>Panel gizli mi (testler ve diğer ekranlar için).</summary>
        public bool Collapsed => _collapsed;

        /// <summary>Kapalı paneli açar/açığı kapatır.</summary>
        public void Toggle() => _collapsed = !_collapsed;

        private void Awake()
        {
            _rect = (RectTransform)transform;
            if (TryGetComponent(out UiPopIn popIn))
            {
                popIn.MaxScale = MaxPanelScale;
            }

            BuildTab();
        }

        private void OnEnable()
        {
            _collapsed = false;
            OverrideUiInput();
        }

        private void OnDisable() => RestoreUiInput();

        private void OnDestroy() => RestoreUiInput();

        // ---------------- Arayüz girdisi ----------------

        private void OverrideUiInput()
        {
            if (!Application.isPlaying || _module != null)
            {
                return;
            }

            _module = EventSystem.current != null ? EventSystem.current.currentInputModule as InputSystemUIInputModule : null;
            if (_module == null)
            {
                _module = FindFirstObjectByType<InputSystemUIInputModule>();
            }

            if (_module == null)
            {
                return;
            }

            _savedMove = _module.move;
            _savedSubmit = _module.submit;

            _asset = ScriptableObject.CreateInstance<InputActionAsset>();
            _asset.name = "LobbyUiInput";
            InputActionMap map = _asset.AddActionMap("LobbyUI");
            _navigate = map.AddAction("LobbyNavigate", InputActionType.Value, "<Gamepad>/rightStick", expectedControlLayout: "Vector2");
            _submit = map.AddAction("LobbySubmit", InputActionType.Button, "<Gamepad>/rightStickPress");
            _submit.AddBinding("<Gamepad>/rightShoulder");
            map.Enable();
            _module.move = InputActionReference.Create(_navigate);
            _module.submit = InputActionReference.Create(_submit);
        }

        private void RestoreUiInput()
        {
            if (_module != null)
            {
                _module.move = _savedMove;
                _module.submit = _savedSubmit;
            }

            _module = null;
            if (_asset != null)
            {
                _asset.Disable();
                Destroy(_asset);
            }

            _asset = null;
            _navigate = null;
            _submit = null;
        }

        // ---------------- Aç / kapa ----------------

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.tabKey.wasPressedThisFrame)
                {
                    Toggle();
                }
                else if (keyboard.leftArrowKey.wasPressedThisFrame)
                {
                    _collapsed = true;
                }
                else if (keyboard.rightArrowKey.wasPressedThisFrame)
                {
                    _collapsed = false;
                }
            }

            Gamepad pad = Gamepad.current;
            if (pad != null && pad.selectButton.wasPressedThisFrame)
            {
                Toggle();
            }

            // Kapalıyken panel ekranın soluna kayar; yalnızca ok düğmesi görünür kalır.
            float width = _rect.rect.width * _rect.localScale.x;
            float target = _collapsed ? -width : OpenX;
            Vector2 pos = _rect.anchoredPosition;
            float step = GameSettings.Current.reduceMotion ? 1f : 1f - Mathf.Exp(-SlideSpeed * Time.unscaledDeltaTime);
            pos.x = Mathf.Lerp(pos.x, target, step);
            _rect.anchoredPosition = pos;

            if (_tabIcon != null)
            {
                _tabIcon.localRotation = Quaternion.Euler(0f, 0f, _collapsed ? 180f : 0f);
            }

            // Kapalıyken panel düğmeleri seçili kalmasın (gamepad ile görünmeyen düğmeye basılmasın).
            if (_collapsed && EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null &&
                EventSystem.current.currentSelectedGameObject.transform.IsChildOf(transform) &&
                EventSystem.current.currentSelectedGameObject != _tab.gameObject)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
        }

        private void BuildTab()
        {
            var go = new GameObject("DockTab", typeof(RectTransform), typeof(Image), typeof(Button), typeof(Shadow), typeof(LayoutElement));
            go.GetComponent<LayoutElement>().ignoreLayout = true; // Panelin satır dizilişine girmesin, kenarda dursun.
            _tab = (RectTransform)go.transform;
            _tab.SetParent(transform, false);
            _tab.anchorMin = _tab.anchorMax = new Vector2(1f, 0.5f);
            _tab.pivot = new Vector2(0f, 0.5f);
            _tab.anchoredPosition = new Vector2(6f, 0f);
            _tab.sizeDelta = new Vector2(58f, 130f);

            UITheme theme = UITheme.Active;
            var image = go.GetComponent<Image>();
            image.color = theme != null ? theme.ButtonNormal : new Color(0.35f, 0.24f, 0.72f);
            if (theme != null && theme.RoundedSprite != null)
            {
                image.sprite = theme.RoundedSprite;
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = theme.ButtonCornerScale;
            }

            Shadow shadow = go.GetComponent<Shadow>();
            shadow.effectColor = new Color(0.06f, 0.03f, 0.16f, 0.75f);
            shadow.effectDistance = new Vector2(0f, -5f);

            var button = go.GetComponent<Button>();
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(1f, 0.9f, 0.6f);
            colors.selectedColor = colors.normalColor;
            button.colors = colors;
            Navigation nav = button.navigation;
            nav.mode = Navigation.Mode.None; // Ok düğmesi gezinmeye girmez; fare, Tab ya da View ile kullanılır.
            button.navigation = nav;
            button.onClick.AddListener(Toggle);

            var iconGo = new GameObject("Arrow", typeof(RectTransform));
            _tabIcon = (RectTransform)iconGo.transform;
            _tabIcon.SetParent(_tab, false);
            _tabIcon.anchorMin = Vector2.zero;
            _tabIcon.anchorMax = Vector2.one;
            _tabIcon.offsetMin = _tabIcon.offsetMax = Vector2.zero;
            var text = iconGo.AddComponent<TextMeshProUGUI>();
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            text.fontSize = 40f;
            text.color = Color.white;
            if (theme != null && theme.IconFont != null)
            {
                text.font = theme.IconFont;
                text.text = UiIcons.Glyph(UiIcons.Back); // Sola ok: paneli kapat; kapalıyken sağa döner.
            }
            else
            {
                text.text = "<";
            }
        }
    }
}
