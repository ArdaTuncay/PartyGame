using TMPro;
using UnityEngine;

namespace Kaos.UI
{
    /// <summary>Material Icons Round kod noktaları (yalnızca ikon atlasına eklenmiş olanlar).</summary>
    public static class UiIcons
    {
        public const int Add = 0xe145, Back = 0xe5c4, Bolt = 0xea0b, Celebration = 0xea65, Check = 0xe5ca, Wardrobe = 0xf19e;
        public const int Close = 0xe5cd, Copy = 0xf08a, Edit = 0xe3c9, Trophy = 0xea23, Exit = 0xe879, Group = 0xe7ef, Groups = 0xf233;
        public const int Home = 0xe88a, Info = 0xe88e, Language = 0xe894, Leaderboard = 0xf20c, Lock = 0xe897, Login = 0xea77;
        public const int Logout = 0xe9ba, Door = 0xeb4f, Medal = 0xea3f, Person = 0xe7fd, Play = 0xe037, School = 0xe80c;
        public const int Settings = 0xe8b8, Shield = 0xe9e0, Bot = 0xf06c, Gamepad = 0xea28, Star = 0xe838, Timer = 0xe425;
        public const int Tune = 0xe429, Tv = 0xe333, Controller = 0xe338, Volume = 0xe050, Wifi = 0xe63e;

        public static string Glyph(int codepoint) => char.ConvertFromUtf32(codepoint);
    }

    /// <summary>
    /// Aşama E3: düğmenin sol iç kenarına ikon koyar. İkon rengi düğme yazısını izler (sarı vurguda koyulaşır).
    /// Sahnede düğmeye eklenir; ikon yazı tipi temadan gelir.
    /// </summary>
    public sealed class ButtonIcon : MonoBehaviour
    {
        [SerializeField] private UITheme theme;

        [Tooltip("Material Icons kod noktası, onaltılık (ör. e8b8 = ayarlar). UiIcons sınıfındaki listeye bakın.")]
        [SerializeField] private string codepointHex = "e037";

        private TMP_Text _label;
        private TMP_Text _icon;

        /// <summary>Koddan oluşturulan temalı düğmeye ikon ekler (tema düğmenin UIThemed'inden alınır). Düğmeyi geri verir.</summary>
        public static GameObject Attach(GameObject button, int codepoint)
        {
            if (button == null || !button.TryGetComponent(out UIThemed themed) || themed.Theme == null)
            {
                return button;
            }

            ButtonIcon icon = button.GetComponent<ButtonIcon>();
            if (icon == null)
            {
                icon = button.AddComponent<ButtonIcon>();
            }

            icon.Setup(themed.Theme, codepoint);
            return button;
        }

        public void Setup(UITheme uiTheme, int codepoint)
        {
            theme = uiTheme;
            codepointHex = codepoint.ToString("x4");
        }

        private void Start()
        {
            if (theme == null || theme.IconFont == null || !int.TryParse(codepointHex, System.Globalization.NumberStyles.HexNumber, null, out int cp))
            {
                return;
            }

            _label = GetComponentInChildren<TMP_Text>(true);
            if (_label != null)
            {
                // İki yandan eşit pay: yazı ortada kalır, ikonun üstüne binmez (uzun dillerde küçülür).
                Vector4 m = _label.margin;
                _label.margin = new Vector4(Mathf.Max(m.x, 58f), m.y, Mathf.Max(m.z, 58f), m.w);
            }

            var rect = new GameObject("Icon", typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(transform, false);
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.sizeDelta = new Vector2(48f, 0f);
            rect.anchoredPosition = new Vector2(14f, 0f);

            _icon = rect.gameObject.AddComponent<TextMeshProUGUI>();
            _icon.font = theme.IconFont;
            _icon.text = UiIcons.Glyph(cp);
            _icon.alignment = TextAlignmentOptions.Center;
            _icon.raycastTarget = false;
            _icon.enableAutoSizing = true;
            _icon.fontSizeMin = 12f;
            _icon.fontSizeMax = 40f;
        }

        private void LateUpdate()
        {
            if (_icon != null && _label != null)
            {
                _icon.color = _label.color;
            }
        }
    }
}
