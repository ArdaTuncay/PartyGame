using Kaos.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Kaos.UI
{
    /// <summary>
    /// Aşama E2 düğme hissi: altta koyu "dudak" gölgesi (3B şeker düğme görünümü), üstüne gelince/seçilince hafif büyüme,
    /// basınca çökme ve vurgulu (sarı) düğmede koyu yazı (okunurluk). "Hareketi azalt" açıksa boyut değişmez.
    /// <see cref="UIThemed"/> oyunda düğmelere kendiliğinden ekler.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class ButtonJuice : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
    {
        public static readonly Color LipColor = new Color(0.06f, 0.03f, 0.16f, 0.75f);
        public static readonly Color DarkText = new Color(0.13f, 0.07f, 0.26f, 1f);

        private const float HoverScale = 1.06f;
        private const float PressScale = 0.95f;

        private Button _button;
        private TMP_Text _text;
        private Shadow _lip;
        private Color _textNormal;
        private bool _hover;
        private bool _selected;
        private bool _pressed;

        /// <summary>Kod renkleri belirleyen (seçili göstergeli) düğmelerde yazı rengi değiştirilmez.</summary>
        public bool KeepTextColor { get; set; }

        /// <summary>Yazı rengi sabitlenir (ör. seçili sekme): başka bileşen değiştirse de her karede geri konur.</summary>
        public Color? PinnedTextColor { get; set; }

        private void Awake()
        {
            _button = GetComponent<Button>();
            _text = GetComponentInChildren<TMP_Text>(true);
            if (_text != null)
            {
                _textNormal = _text.color;
            }

            if (_button.targetGraphic != null && !_button.targetGraphic.TryGetComponent(out _lip))
            {
                _lip = _button.targetGraphic.gameObject.AddComponent<Shadow>();
            }

            if (_lip != null)
            {
                _lip.effectColor = LipColor;
                _lip.effectDistance = new Vector2(0f, -5f);
            }
        }

        private void OnDisable()
        {
            _hover = _pressed = _selected = false;
            transform.localScale = Vector3.one;
            RefreshText();
        }

        public void OnPointerEnter(PointerEventData eventData) => SetState(ref _hover, true);
        public void OnPointerExit(PointerEventData eventData) { _pressed = false; SetState(ref _hover, false); }
        public void OnPointerDown(PointerEventData eventData) => SetState(ref _pressed, true);
        public void OnPointerUp(PointerEventData eventData) => SetState(ref _pressed, false);
        public void OnSelect(BaseEventData eventData) => SetState(ref _selected, true);
        public void OnDeselect(BaseEventData eventData) => SetState(ref _selected, false);

        private void SetState(ref bool field, bool value)
        {
            field = value;
            RefreshText();
        }

        private bool Lit => _button != null && _button.interactable && (_hover || _selected || _pressed);

        private void RefreshText()
        {
            if (_text == null || KeepTextColor)
            {
                return;
            }

            _text.color = Lit ? DarkText : _textNormal;
        }

        private void Update()
        {
            float target = 1f;
            if (!GameSettings.Current.reduceMotion && _button.interactable)
            {
                target = _pressed ? PressScale : (_hover || _selected) ? HoverScale : 1f;
            }

            float current = transform.localScale.x;
            if (Mathf.Abs(current - target) > 0.001f)
            {
                float next = Mathf.MoveTowards(current, target, Time.unscaledDeltaTime * 1.2f);
                transform.localScale = new Vector3(next, next, 1f);
            }

            if (PinnedTextColor.HasValue && _text != null && _text.color != PinnedTextColor.Value)
            {
                _text.color = PinnedTextColor.Value;
            }

            // Basılıyken dudak gölgesi kısalır: düğme "içeri girmiş" görünür.
            if (_lip != null)
            {
                _lip.effectDistance = new Vector2(0f, _pressed ? -2f : -5f);
            }
        }
    }
}
