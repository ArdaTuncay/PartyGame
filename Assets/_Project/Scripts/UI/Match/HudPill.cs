using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Kaos.UI
{
    /// <summary>
    /// Aşama E4: maç göstergesi yazısının (süre, durum, puan) arkasına yuvarlak koyu "hap" kutu koyar; isterse solda ikon.
    /// Kutu yazının gerçek boyutunu izler, yazı boşken gizlenir. Böylece yazı arenanın renklerinden bağımsız okunur.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class HudPill : MonoBehaviour
    {
        public static readonly Color PillColor = new Color(0.1f, 0.06f, 0.24f, 0.88f);

        [SerializeField] private UITheme theme;

        [Tooltip("Boşsa ikon yok. Material Icons kod noktası, onaltılık (ör. e425 = süre).")]
        [SerializeField] private string iconHex = "";

        [Tooltip("Yazı başlık fontuna (Bungee) geçsin mi (sayılar için iri ve konturlu).")]
        [SerializeField] private bool headingFont;

        [SerializeField] private Vector2 padding = new Vector2(36f, 14f);

        private TMP_Text _text;
        private RectTransform _pill;
        private TMP_Text _icon;
        private string _lastText;
        private float _iconSpace;

        /// <summary>Koddan oluşturulan yazılar için (Start'tan önce çağrılır).</summary>
        public void Setup(UITheme uiTheme, string icon, bool useHeadingFont)
        {
            theme = uiTheme;
            iconHex = icon;
            headingFont = useHeadingFont;
        }

        private void Start()
        {
            _text = GetComponent<TMP_Text>();
            if (headingFont && theme != null && theme.HeadingFont != null)
            {
                _text.font = theme.HeadingFont;
                TextStyle.ApplyTitle(_text);
            }

            var go = new GameObject(name + "Pill", typeof(RectTransform), typeof(Image), typeof(Shadow));
            _pill = go.GetComponent<RectTransform>();
            _pill.SetParent(transform.parent, false);
            _pill.SetSiblingIndex(transform.GetSiblingIndex()); // Yazının hemen arkasında.
            _pill.anchorMin = _pill.anchorMax = new Vector2(0.5f, 0.5f);
            var image = go.GetComponent<Image>();
            image.color = PillColor;
            image.raycastTarget = false;
            if (theme != null && theme.RoundedSprite != null)
            {
                image.sprite = theme.RoundedSprite;
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = 1.2f;
            }

            var shadow = go.GetComponent<Shadow>();
            shadow.effectColor = new Color(0.03f, 0.01f, 0.1f, 0.5f);
            shadow.effectDistance = new Vector2(0f, -4f);

            if (theme != null && theme.IconFont != null && !string.IsNullOrEmpty(iconHex) &&
                int.TryParse(iconHex, System.Globalization.NumberStyles.HexNumber, null, out int cp))
            {
                var iconRect = new GameObject("Icon", typeof(RectTransform)).GetComponent<RectTransform>();
                iconRect.SetParent(_pill, false);
                iconRect.anchorMin = new Vector2(0f, 0f);
                iconRect.anchorMax = new Vector2(0f, 1f);
                iconRect.pivot = new Vector2(0f, 0.5f);
                iconRect.anchoredPosition = new Vector2(padding.x * 0.45f, 0f);
                _icon = iconRect.gameObject.AddComponent<TextMeshProUGUI>();
                _icon.font = theme.IconFont;
                _icon.text = UiIcons.Glyph(cp);
                _icon.alignment = TextAlignmentOptions.Center;
                _icon.raycastTarget = false;
                _icon.color = new Color(1f, 0.83f, 0.35f);
            }
        }

        // Yazı gizlenince bu bileşenin LateUpdate'i de durur; kutu boş kalmasın diye burada kapatılır.
        private void OnDisable()
        {
            if (_pill != null)
            {
                _pill.gameObject.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (_pill != null)
            {
                Destroy(_pill.gameObject);
            }
        }

        private void LateUpdate()
        {
            if (_pill == null)
            {
                return;
            }

            bool visible = _text.isActiveAndEnabled && !string.IsNullOrWhiteSpace(_text.text) && _text.alpha > 0.05f;
            if (_pill.gameObject.activeSelf != visible)
            {
                _pill.gameObject.SetActive(visible);
            }

            if (!visible || (_text.text == _lastText && !_text.havePropertiesChanged))
            {
                return;
            }

            _lastText = _text.text;
            _text.ForceMeshUpdate();
            Bounds bounds = _text.textBounds;
            float height = bounds.size.y + padding.y * 2f;
            _iconSpace = _icon != null ? height * 0.8f : 0f;
            if (_icon != null)
            {
                ((RectTransform)_icon.transform).sizeDelta = new Vector2(_iconSpace, 0f);
                _icon.fontSize = height * 0.62f;
            }

            _pill.sizeDelta = new Vector2(bounds.size.x + padding.x * 2f + _iconSpace, height);
            _pill.position = transform.TransformPoint(bounds.center);
            _pill.anchoredPosition -= new Vector2(_iconSpace * 0.5f, 0f); // İkon yazının solunda yer açar.
        }
    }
}
