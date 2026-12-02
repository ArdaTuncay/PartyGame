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

        [Tooltip("Düğmenin renklerini kod belirliyorsa (seçili/seçili değil göstergesi) tema rengi uygulanmaz; yalnızca yazı ve şekil.")]
        [SerializeField] private bool keepColors;

        private bool _validating;

        /// <summary>Bu parçanın teması (ikon gibi eklentiler buradan yazı tipi alır).</summary>
        public UITheme Theme => theme;

        private void OnEnable() => Apply();

        private void OnValidate()
        {
            // Doğrulama sırasında yalnızca renk/boyut; malzeme kopyası ve bileşen ekleme yapılmaz (Unity buna izin vermez).
            _validating = true;
            Apply();
            _validating = false;
        }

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

            UITheme.Active = theme;
            switch (role)
            {
                case Role.Panel:
                    if (TryGetComponent(out Image panel))
                    {
                        panel.color = theme.PanelColor;
                        ApplyShape(panel, theme.PanelCornerScale);
                    }

                    if (Application.isPlaying && !_validating && GetComponent<UiPopIn>() == null)
                    {
                        gameObject.AddComponent<UiPopIn>(); // Açılış animasyonu (yalnızca oyunda).
                    }

                    if (panel != null && Application.isPlaying && !_validating && panel.GetComponent<Shadow>() == null)
                    {
                        // E2: panelin altına koyu gölge, arka plandan ayrılsın.
                        Shadow panelShadow = panel.gameObject.AddComponent<Shadow>();
                        panelShadow.effectColor = new Color(0.04f, 0.02f, 0.12f, 0.55f);
                        panelShadow.effectDistance = new Vector2(0f, -10f);
                    }

                    break;
                case Role.Button:
                    if (TryGetComponent(out Button button) && keepColors && button.targetGraphic is Image keptImage)
                    {
                        ApplyShape(keptImage, theme.ButtonCornerScale);
                    }
                    else if (button != null)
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

                    StyleText(GetComponentInChildren<TMP_Text>(true), theme.ButtonTextSize, heading: true);
                    if (button != null && Application.isPlaying && !_validating && GetComponent<ButtonJuice>() == null)
                    {
                        gameObject.AddComponent<ButtonJuice>().KeepTextColor = keepColors; // E2: derinlik + büyüme.
                    }

                    break;
                case Role.Title:
                    StyleText(GetComponent<TMP_Text>(), theme.TitleSize, heading: true);
                    if (!_validating)
                    {
                        TextStyle.ApplyTitle(GetComponent<TMP_Text>()); // Kontur + gölge (yalnızca oyunda).
                    }
                    break;
                case Role.Body:
                    StyleText(GetComponent<TMP_Text>(), theme.BodySize);
                    break;
            }
        }

        private void StyleText(TMP_Text text, float size, bool heading = false)
        {
            if (text == null)
            {
                return;
            }

            if (!keepColors)
            {
                text.color = theme.TextColor;
            }
            text.fontSize = heading ? size * theme.HeadingScale : size;
            TMP_FontAsset font = heading ? theme.HeadingFont : theme.Font;
            if (font != null)
            {
                text.font = font;
            }

            if (heading)
            {
                // Geniş harfli başlık fontu: tek satırda kalır, sığmazsa küçülür (alt satıra taşmaz).
                text.textWrappingMode = TextWrappingModes.NoWrap;
                text.fontSizeMax = text.fontSize;
                text.fontSizeMin = Mathf.Min(16f, text.fontSize);
                text.enableAutoSizing = true;
            }

            if (heading && Application.isPlaying && !_validating && text.GetComponent<TurkishCaps>() == null)
            {
                text.gameObject.AddComponent<TurkishCaps>(); // Büyük harf fontunda Türkçe "İ".
            }
        }
    }
}
