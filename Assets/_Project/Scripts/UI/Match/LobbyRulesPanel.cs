using System;
using System.Collections.Generic;
using Kaos.Match;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Kaos.UI
{
    /// <summary>
    /// Lobideki "Kurallar" penceresi (B2 + B3): Kaos Kuralları, Takımlar (2v2), Yerçekimi, Hız, Süre. Oda sahibi değiştirir,
    /// diğerleri yalnızca görür. Kodla kurulur (tema dosyasından renk, yazı tipi ve köşe); gamepad ile gezilebilir,
    /// Geri (Esc / B) kapatır. Kararları vermez: düğmeler olay yayar, ağ tarafı (NetworkLobbyPresenter) RPC gönderir.
    /// </summary>
    public sealed class LobbyRulesPanel : MonoBehaviour
    {
        [SerializeField] private UITheme theme;

        public event Action ChaosToggled;
        public event Action TeamsToggled;
        public event Action<RuleKind> RuleCycled;

        /// <summary>Masa haritası satırına basıldı.</summary>
        public event Action BoardMapCycled;

        /// <summary>Pencere kapandı (seçimi geri vermek için).</summary>
        public event Action Closed;

        private RectTransform _root;
        private readonly List<(Button Button, TMP_Text Label)> _rows = new List<(Button, TMP_Text)>();
        private TMP_Text _hint;
        private Button _close;

        public bool IsOpen => _root != null && _root.gameObject.activeSelf;

        public void Open(ILobbyView lobby, bool isHost)
        {
            if (_root == null)
            {
                Build();
            }

            _root.gameObject.SetActive(true);
            _root.SetAsLastSibling();
            Redraw(lobby, isHost);
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(isHost ? _rows[0].Button.gameObject : _close.gameObject);
            }
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            _root.gameObject.SetActive(false);
            Closed?.Invoke();
        }

        public void Redraw(ILobbyView lobby, bool isHost)
        {
            if (!IsOpen || lobby == null)
            {
                return;
            }

            _rows[0].Label.text = UiText.Get(lobby.ChaosRules ? LobbyTexts.ChaosOn : LobbyTexts.ChaosOff);
            _rows[1].Label.text = UiText.Get(lobby.Teams ? LobbyTexts.TeamsOn : LobbyTexts.TeamsOff);
            _rows[2].Label.text = UiText.Get(LobbyTexts.Gravity, UiText.Get(LobbyTexts.LevelKey(RuleKind.Gravity, lobby.RuleOf(RuleKind.Gravity))));
            _rows[3].Label.text = UiText.Get(LobbyTexts.Speed, UiText.Get(LobbyTexts.LevelKey(RuleKind.Speed, lobby.RuleOf(RuleKind.Speed))));
            _rows[4].Label.text = UiText.Get(LobbyTexts.Time, UiText.Get(LobbyTexts.LevelKey(RuleKind.Time, lobby.RuleOf(RuleKind.Time))));
            _rows[5].Label.text = UiText.Get(LobbyTexts.BoardMap,
                UiText.Get(lobby.BoardMap >= Kaos.Board.BoardMaps.Count ? LobbyTexts.BoardMapRandom : Kaos.Board.BoardMaps.NameKey(lobby.BoardMap)));
            foreach ((Button button, TMP_Text _) in _rows)
            {
                button.interactable = isHost;
            }

            _hint.text = UiText.Get(LobbyTexts.TeamsHint);
        }

        private void Update()
        {
            if (!IsOpen)
            {
                return;
            }

            bool back = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) ||
                        (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);
            if (back)
            {
                Close();
            }
        }

        // ---------------- Kurulum ----------------

        private void Build()
        {
            var canvasRect = (RectTransform)GetComponentInParent<Canvas>().transform;

            // Tam ekran karartma: arkadaki lobiye tıklanmasın.
            _root = NewRect("RulesOverlay", canvasRect);
            _root.anchorMin = Vector2.zero;
            _root.anchorMax = Vector2.one;
            _root.offsetMin = _root.offsetMax = Vector2.zero;
            var dim = _root.gameObject.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.55f);

            RectTransform panel = NewRect("RulesPanel", _root);
            panel.sizeDelta = new Vector2(640f, 800f);
            var panelImage = panel.gameObject.AddComponent<Image>();
            Style(panelImage, theme != null ? theme.PanelColor : new Color(0.08f, 0.09f, 0.13f, 0.95f), theme != null ? theme.PanelCornerScale : 1f);

            TMP_Text title = NewLabel(panel, UiText.Get(LobbyTexts.RulesTitle), theme != null ? theme.TitleSize * theme.HeadingScale : 48f, true);
            ((RectTransform)title.transform).anchoredPosition = new Vector2(0f, 340f);

            float y = 250f;
            Action[] actions =
            {
                () => ChaosToggled?.Invoke(),
                () => TeamsToggled?.Invoke(),
                () => RuleCycled?.Invoke(RuleKind.Gravity),
                () => RuleCycled?.Invoke(RuleKind.Speed),
                () => RuleCycled?.Invoke(RuleKind.Time),
                () => BoardMapCycled?.Invoke(),
            };

            foreach (Action action in actions)
            {
                _rows.Add(NewButton(panel, new Vector2(0f, y), action));
                y -= 78f;
            }

            _hint = NewLabel(panel, string.Empty, 22f, false);
            var hintRect = (RectTransform)_hint.transform;
            hintRect.sizeDelta = new Vector2(580f, 70f);
            hintRect.anchoredPosition = new Vector2(0f, -235f);
            _hint.textWrappingMode = TextWrappingModes.Normal;
            _hint.color = new Color(1f, 1f, 1f, 0.75f);

            (Button close, TMP_Text closeLabel) = NewButton(panel, new Vector2(0f, -340f), Close);
            closeLabel.text = UiText.Get(LobbyTexts.Close);
            _close = close;
        }

        private (Button, TMP_Text) NewButton(RectTransform parent, Vector2 position, Action onClick)
        {
            RectTransform rect = NewRect("RuleButton", parent);
            rect.sizeDelta = new Vector2(520f, 64f);
            rect.anchoredPosition = position;
            var image = rect.gameObject.AddComponent<Image>();
            Style(image, Color.white, theme != null ? theme.ButtonCornerScale : 1f);
            var button = rect.gameObject.AddComponent<Button>();
            ColorBlock colors = button.colors;
            if (theme != null)
            {
                colors.normalColor = theme.ButtonNormal;
                colors.highlightedColor = theme.ButtonHighlighted;
                colors.selectedColor = theme.ButtonHighlighted;
                colors.pressedColor = theme.ButtonPressed;
                colors.disabledColor = theme.ButtonDisabled;
            }

            button.colors = colors;
            button.onClick.AddListener(() =>
            {
                Kaos.Audio.AudioService.Play(Kaos.Audio.SoundId.UiClick);
                onClick();
            });
            TMP_Text label = NewLabel(rect, string.Empty, theme != null ? theme.ButtonTextSize * 0.85f : 30f, true);
            ((RectTransform)label.transform).sizeDelta = new Vector2(500f, 60f);
            return (button, label);
        }

        private void Style(Image image, Color color, float cornerScale)
        {
            image.color = color;
            if (theme != null && theme.RoundedSprite != null)
            {
                image.sprite = theme.RoundedSprite;
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = cornerScale;
            }
        }

        private static RectTransform NewRect(string name, RectTransform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            return rect;
        }

        private TMP_Text NewLabel(RectTransform parent, string text, float size, bool heading)
        {
            RectTransform rect = NewRect("Label", parent);
            rect.sizeDelta = new Vector2(560f, 60f);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (theme != null)
            {
                label.font = heading ? theme.HeadingFont : theme.Font;
                label.color = theme.TextColor;
            }

            label.text = text;
            label.fontSize = size;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            label.enableAutoSizing = true;
            label.fontSizeMin = 14f;
            label.fontSizeMax = size;
            return label;
        }
    }
}
