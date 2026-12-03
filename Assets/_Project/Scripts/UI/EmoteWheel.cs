using Kaos.Match;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Kaos.UI
{
    /// <summary>
    /// Emote çarkı (geliştirme paketi 2026-12-02; 2026-12-04'te 10 dilim): oyun sırasında T basılı tutulunca (gamepad: sağ çubuk
    /// tıklaması) ekranın ortasında yatay elips biçiminde çark açılır; fare ya da sağ çubukla seçilir, bırakınca oynatılır. Klavyede
    /// 1-9 ve 0 (= 10.) tuşları da doğrudan çalışır (1 ve 2 eskiden beri ayrı tuşlardır). İstek, girdi okuyucunun bir sonraki adımına bir kez verilir (<see cref="ConsumeRequest"/>).
    /// Yalnızca bu bilgisayarın ana oyuncusu içindir.
    /// </summary>
    public sealed class EmoteWheel : MonoBehaviour
    {
        private const int Count = Kaos.Player.CharacterAnimationRules.EmoteCount;
        private const float RadiusX = 380f; // Elips: 10 kutu yan yana sığsın diye yatayda geniş.
        private const float RadiusY = 250f;

        private static EmoteWheel _instance;
        private static int _pending;

        private GameObject _canvas;
        private Image[] _slots;
        private int _selected = -1;
        private bool _open;

        /// <summary>Emote adlarının çeviri anahtarları (1-10 sırasıyla).</summary>
        public static readonly string[] NameKeys =
        {
            "emote.wave", "emote.cheer", "emote.pushups", "emote.sit", "emote.lie", "emote.situps",
            "emote.taunt", "emote.spin", "emote.kick", "emote.playdead",
        };

        /// <summary>Bekleyen emote isteği (0 = yok); okununca sıfırlanır.</summary>
        public static int ConsumeRequest()
        {
            int value = _pending;
            _pending = 0;
            return value;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            foreach (EmoteWheel old in Resources.FindObjectsOfTypeAll<EmoteWheel>())
            {
                DestroyImmediate(old.gameObject);
            }

            _pending = 0;
            var go = new GameObject("EmoteWheel") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<EmoteWheel>();
        }

        private void Update()
        {
            if (!MatchStateProbe.InSession)
            {
                SetOpen(false);
                return;
            }

            Keyboard keyboard = Keyboard.current;
            Gamepad pad = Gamepad.current;

            // Doğrudan tuşlar: 3-9 ve 0 (1 ve 2 girdi eylemlerindedir).
            if (keyboard != null)
            {
                Key[] keys = { Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9, Key.Digit0 };
                for (int i = 0; i < keys.Length; i++)
                {
                    if (keyboard[keys[i]].wasPressedThisFrame)
                    {
                        _pending = 3 + i;
                    }
                }
            }

            bool held = (keyboard != null && keyboard.tKey.isPressed) || (pad != null && pad.rightStickButton.isPressed);
            if (held)
            {
                SetOpen(true);
                Vector2 direction = Vector2.zero;
                if (pad != null && pad.rightStick.ReadValue().sqrMagnitude > 0.2f)
                {
                    direction = pad.rightStick.ReadValue();
                }
                else if (Mouse.current != null)
                {
                    direction = Mouse.current.position.ReadValue() - new Vector2(Screen.width, Screen.height) * 0.5f;
                    // Kutular elips üstünde: fare yönü elipse göre düzeltilir ki imleç hangi kutudaysa o seçilsin.
                    direction = direction.magnitude < 30f ? Vector2.zero : new Vector2(direction.x / RadiusX, direction.y / RadiusY);
                }

                _selected = direction == Vector2.zero ? -1 : SlotOf(direction);
                Highlight();
            }
            else if (_open)
            {
                if (_selected >= 0)
                {
                    _pending = _selected + 1;
                }

                SetOpen(false);
            }
        }

        /// <summary>Yöne göre dilim: üstten başlayıp saat yönünde <see cref="Count"/> dilim.</summary>
        public static int SlotOf(Vector2 direction)
        {
            float angle = Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg; // 0 = yukarı, saat yönü pozitif.
            if (angle < 0f)
            {
                angle += 360f;
            }

            return Mathf.FloorToInt((angle + 360f / Count * 0.5f) / (360f / Count)) % Count;
        }

        private void SetOpen(bool open)
        {
            if (open == _open)
            {
                return;
            }

            _open = open;
            if (open && _canvas == null)
            {
                Build();
            }

            if (_canvas != null)
            {
                _canvas.SetActive(open);
            }

            _selected = -1;
        }

        private void Highlight()
        {
            for (int i = 0; i < Count; i++)
            {
                _slots[i].color = i == _selected ? new Color(1f, 0.83f, 0.35f, 0.95f) : new Color(0.08f, 0.09f, 0.13f, 0.96f);
                _slots[i].transform.localScale = Vector3.one * (i == _selected ? 1.12f : 1f);
            }
        }

        private void Build()
        {
            _canvas = new GameObject("EmoteWheelCanvas", typeof(Canvas), typeof(CanvasScaler));
            _canvas.transform.SetParent(transform, false);
            var canvas = _canvas.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 75;
            var scaler = _canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // Arka plan hafif kararır: çark lobi paneli ya da oyun görüntüsü üstünde de okunsun.
            var dim = new GameObject("Dim", typeof(RectTransform), typeof(Image));
            var dimRect = (RectTransform)dim.transform;
            dimRect.SetParent(_canvas.transform, false);
            dimRect.anchorMin = Vector2.zero;
            dimRect.anchorMax = Vector2.one;
            dimRect.offsetMin = dimRect.offsetMax = Vector2.zero;
            var dimImage = dim.GetComponent<Image>();
            dimImage.color = new Color(0.05f, 0.03f, 0.12f, 0.6f);
            dimImage.raycastTarget = false;

            _slots = new Image[Count];
            for (int i = 0; i < Count; i++)
            {
                float a = i * Mathf.PI * 2f / Count;
                var slot = new GameObject("Emote" + (i + 1), typeof(RectTransform), typeof(Image));
                var rect = (RectTransform)slot.transform;
                rect.SetParent(_canvas.transform, false);
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = new Vector2(Mathf.Sin(a) * RadiusX, Mathf.Cos(a) * RadiusY);
                rect.sizeDelta = new Vector2(212f, 60f);
                _slots[i] = slot.GetComponent<Image>();
                _slots[i].raycastTarget = false;

                var label = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
                var labelRect = (RectTransform)label.transform;
                labelRect.SetParent(rect, false);
                labelRect.anchorMin = Vector2.zero;
                labelRect.anchorMax = Vector2.one;
                labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
                var text = label.GetComponent<TextMeshProUGUI>();
                text.text = ((i + 1) % 10) + "  " + UiText.Get(NameKeys[i]); // 10. emote 0 tuşundadır.
                text.enableAutoSizing = true; // Uzun çeviriler ("Hacerse el muerto") kutuya sığsın.
                text.fontSizeMin = 16f;
                text.fontSizeMax = 26f;
                text.margin = new Vector4(8f, 0f, 8f, 0f);
                text.alignment = TextAlignmentOptions.Center;
                text.color = Color.white;
                text.raycastTarget = false;
            }

            Highlight();
        }
    }
}
