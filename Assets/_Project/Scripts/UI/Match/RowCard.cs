using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Kaos.UI
{
    /// <summary>
    /// Aşama E4: sonuç/puan listesindeki bir satırın arkasına kart çizer: yuvarlak koyu kutu, solda sıra rengi şeridi
    /// (altın/gümüş/bronz), birinci için daha açık kart. Kart yazının görünürlüğünü, saydamlığını ve büyüme animasyonunu izler.
    /// Yerleşim grubunu bozmaz (ignoreLayout).
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class RowCard : MonoBehaviour
    {
        public static readonly Color Gold = new Color(1f, 0.8f, 0.25f);
        public static readonly Color Silver = new Color(0.82f, 0.86f, 0.95f);
        public static readonly Color Bronze = new Color(0.9f, 0.56f, 0.3f);
        private static readonly Color CardColor = new Color(0.2f, 0.14f, 0.4f, 0.95f);
        private static readonly Color FirstCardColor = new Color(0.36f, 0.24f, 0.66f, 0.98f);
        private static readonly Color PlainStrip = new Color(0.45f, 0.4f, 0.62f);

        private TMP_Text _text;
        private RectTransform _card;
        private Image _cardImage;
        private Image _strip;
        private int _place;

        /// <summary>Sıra rengi (testli): 1 altın, 2 gümüş, 3 bronz, diğerleri sade.</summary>
        public static Color StripColor(int place) =>
            place == 1 ? Gold : place == 2 ? Silver : place == 3 ? Bronze : PlainStrip;

        public void Setup(UITheme theme)
        {
            if (_card != null)
            {
                return;
            }

            _text = GetComponent<TMP_Text>();
            Vector4 margin = _text.margin;
            _text.margin = new Vector4(margin.x + 24f, margin.y, margin.z, margin.w); // Sol şerit için yer.
            var go = new GameObject(name + "Card", typeof(RectTransform), typeof(Image), typeof(Shadow), typeof(LayoutElement));
            go.GetComponent<LayoutElement>().ignoreLayout = true;
            _card = (RectTransform)go.transform;
            _card.SetParent(transform.parent, false);
            _card.SetSiblingIndex(transform.GetSiblingIndex()); // Yazının arkasında.
            _card.anchorMin = _card.anchorMax = new Vector2(0.5f, 0.5f);
            _cardImage = go.GetComponent<Image>();
            _cardImage.raycastTarget = false;
            Shadow shadow = go.GetComponent<Shadow>();
            shadow.effectColor = new Color(0.03f, 0.01f, 0.1f, 0.5f);
            shadow.effectDistance = new Vector2(0f, -4f);

            var stripRect = new GameObject("Strip", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            stripRect.SetParent(_card, false);
            stripRect.anchorMin = new Vector2(0f, 0.15f);
            stripRect.anchorMax = new Vector2(0f, 0.85f);
            stripRect.pivot = new Vector2(0f, 0.5f);
            stripRect.anchoredPosition = new Vector2(10f, 0f);
            stripRect.sizeDelta = new Vector2(10f, 0f);
            _strip = stripRect.GetComponent<Image>();
            _strip.raycastTarget = false;

            if (theme != null && theme.RoundedSprite != null)
            {
                foreach (Image image in new[] { _cardImage, _strip })
                {
                    image.sprite = theme.RoundedSprite;
                    image.type = Image.Type.Sliced;
                }

                _cardImage.pixelsPerUnitMultiplier = 1.4f;
                _strip.pixelsPerUnitMultiplier = 6f;
            }
        }

        public void SetPlace(int place) => _place = place;

        // Satır gizlenince (az oyunculu maç) LateUpdate durur; kart boş kalmasın diye burada kapatılır.
        private void OnDisable()
        {
            if (_card != null)
            {
                _card.gameObject.SetActive(false);
            }
        }

        private void LateUpdate()
        {
            if (_card == null)
            {
                return;
            }

            bool visible = _text.isActiveAndEnabled;
            if (_card.gameObject.activeSelf != visible)
            {
                _card.gameObject.SetActive(visible);
            }

            if (!visible)
            {
                return;
            }

            var rect = (RectTransform)transform;
            float scale = rect.localScale.x;
            _card.position = rect.TransformPoint(rect.rect.center);
            _card.sizeDelta = (rect.rect.size + new Vector2(40f, 6f)) * scale;

            float alpha = _text.alpha;
            Color card = _place == 1 ? FirstCardColor : CardColor;
            card.a *= alpha;
            _cardImage.color = card;
            Color strip = StripColor(_place);
            strip.a = alpha;
            _strip.color = strip;
        }
    }
}
