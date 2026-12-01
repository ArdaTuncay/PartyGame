using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Kaos.UI
{
    /// <summary>
    /// Ortak arayüz parçasını (panel, düğme, başlık, metin) temaya göre boyar (F09.1). Prefab'lara konur;
    /// tema değişince Inspector'da hemen, oyunda açılışta uygulanır.
    /// </summary>
    [ExecuteAlways]
    public sealed class UIThemed : MonoBehaviour
    {
        public enum Role
        {
            Panel,
            Button,
            Title,
            Body,
        }

        [SerializeField] private UITheme theme;
        [SerializeField] private Role role = Role.Button;

        private void OnEnable() => Apply();

        private void OnValidate() => Apply();

        /// <summary>Yuvarlak köşe (F11.7): temada köşe dokusu varsa görüntü 9 parçalı (sliced) olarak onu kullanır.</summary>
        private void ApplyShape(Image image, float cornerScale)
        {
            if (theme.RoundedSprite == null || image == null)
            {
                return;
            }

            image.sprite = theme.RoundedSprite;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = cornerScale;
        }

        public void Apply()
        {
            if (theme == null)
            {
                return;
            }

            switch (role)
            {
                case Role.Panel:
                    if (TryGetComponent(out Image panel))
                    {
                        panel.color = theme.PanelColor;
                        ApplyShape(panel, theme.PanelCornerScale);
                    }

                    if (Application.isPlaying && GetComponent<UiPopIn>() == null)
                    {
                        gameObject.AddComponent<UiPopIn>(); // Açılış animasyonu (yalnızca oyunda).
                    }

                    break;
                case Role.Button:
                    if (TryGetComponent(out Button button))
                    {
                        ColorBlock colors = button.colors;
                        colors.normalColor = theme.ButtonNormal;
                        colors.highlightedColor = theme.ButtonHighlighted;
                        colors.selectedColor = theme.ButtonHighlighted; // Gamepad seçimi fareyle üstüne gelmekle aynı görünsün.
                        colors.pressedColor = theme.ButtonPressed;
                        colors.disabledColor = theme.ButtonDisabled;
                        button.colors = colors;
                        if (button.targetGraphic is Image buttonImage)
                        {
                            ApplyShape(buttonImage, theme.ButtonCornerScale);
                        }
                    }

                    StyleText(GetComponentInChildren<TMP_Text>(true), theme.ButtonTextSize);
                    break;
                case Role.Title:
                    StyleText(GetComponent<TMP_Text>(), theme.TitleSize);
                    TextStyle.ApplyTitle(GetComponent<TMP_Text>()); // Kontur + gölge (yalnızca oyunda).
                    break;
                case Role.Body:
                    StyleText(GetComponent<TMP_Text>(), theme.BodySize);
                    break;
            }
        }

        private void StyleText(TMP_Text text, float size)
        {
            if (text == null)
            {
                return;
            }

            text.color = theme.TextColor;
            text.fontSize = size;
            if (theme.Font != null)
            {
                text.font = theme.Font;
            }
        }
    }
}
