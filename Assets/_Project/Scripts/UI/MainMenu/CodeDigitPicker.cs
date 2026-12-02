using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Kaos.UI
{
    /// <summary>
    /// Gamepad ile oda kodu girişi (C3, F09.12'deki bilinen boşluk): kod yazı alanının altına 6 rakam kutusu koyar.
    /// Sağ/Sol hane seçer (normal arayüz gezinmesi), Yukarı/Aşağı seçili haneyi değiştirir, fareyle tıklamak bir artırır.
    /// Kutular ile yazı alanı birbirini güncel tutar: klavyeyle yazan da gamepad kullanan da aynı kodu görür.
    /// </summary>
    [RequireComponent(typeof(TMP_InputField))]
    public sealed class CodeDigitPicker : MonoBehaviour
    {
        [SerializeField] private int digitCount = 6;
        [SerializeField] private Vector2 slotSize = new Vector2(64f, 72f);
        [SerializeField] private Color slotColor = new Color(0.22f, 0.25f, 0.34f);
        [SerializeField] private Color selectedColor = new Color(1f, 0.83f, 0.35f);

        private readonly List<DigitSlot> _slots = new List<DigitSlot>();
        private TMP_InputField _field;
        private bool _syncing;

        private void Start()
        {
            _field = GetComponent<TMP_InputField>();
            Build();
            _field.onValueChanged.AddListener(OnFieldChanged);
            OnFieldChanged(_field.text);
        }

        private void OnDestroy()
        {
            if (_field != null)
            {
                _field.onValueChanged.RemoveListener(OnFieldChanged);
            }
        }

        private void Build()
        {
            var row = new GameObject("CodeDigits", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            var rect = (RectTransform)row.transform;
            rect.SetParent(transform.parent, false);
            rect.SetSiblingIndex(transform.GetSiblingIndex() + 1);
            var layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 10f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            var element = row.GetComponent<LayoutElement>();
            element.minHeight = element.preferredHeight = slotSize.y + 8f;

            // Yazı alanı yerleşim grubunda değilse satır onun hemen altına konur.
            if (transform.parent.GetComponent<LayoutGroup>() == null)
            {
                var fieldRect = (RectTransform)transform;
                rect.anchorMin = fieldRect.anchorMin;
                rect.anchorMax = fieldRect.anchorMax;
                rect.pivot = fieldRect.pivot;
                rect.sizeDelta = new Vector2(fieldRect.sizeDelta.x, slotSize.y);
                rect.anchoredPosition = fieldRect.anchoredPosition - new Vector2(0f, fieldRect.rect.height * 0.5f + slotSize.y * 0.5f + 16f);

                // Yazı alanının altındaki düğmeler (Katıl, Geri) satıra yer açmak için aşağı kayar.
                float shift = slotSize.y + 24f;
                foreach (Transform sibling in transform.parent)
                {
                    if (sibling == transform || sibling == rect || !(sibling is RectTransform other))
                    {
                        continue;
                    }

                    if (other.anchoredPosition.y < fieldRect.anchoredPosition.y)
                    {
                        other.anchoredPosition -= new Vector2(0f, shift);
                    }
                }
            }

            TMP_Text sample = _field.textComponent;
            for (int i = 0; i < digitCount; i++)
            {
                var go = new GameObject($"Digit{i + 1}", typeof(RectTransform), typeof(Image));
                var slotRect = (RectTransform)go.transform;
                slotRect.SetParent(rect, false);
                slotRect.sizeDelta = slotSize;
                var image = go.GetComponent<Image>();
                image.color = Color.white;
                var slot = go.AddComponent<DigitSlot>();
                slot.targetGraphic = image;
                ColorBlock colors = slot.colors;
                colors.normalColor = slotColor;
                colors.highlightedColor = selectedColor;
                colors.selectedColor = selectedColor;
                colors.pressedColor = selectedColor;
                slot.colors = colors;

                var labelGo = new GameObject("Value", typeof(RectTransform), typeof(TextMeshProUGUI));
                var labelRect = (RectTransform)labelGo.transform;
                labelRect.SetParent(slotRect, false);
                labelRect.anchorMin = Vector2.zero;
                labelRect.anchorMax = Vector2.one;
                labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
                var label = labelGo.GetComponent<TextMeshProUGUI>();
                if (sample != null)
                {
                    label.font = sample.font;
                }

                label.fontSize = 44f;
                label.alignment = TextAlignmentOptions.Center;
                label.color = Color.white;
                label.raycastTarget = false;
                slot.Init(label, OnSlotChanged);
                _slots.Add(slot);
            }
        }

        private void OnSlotChanged()
        {
            if (_syncing)
            {
                return;
            }

            var code = new char[_slots.Count];
            for (int i = 0; i < _slots.Count; i++)
            {
                code[i] = (char)('0' + _slots[i].Value);
            }

            _syncing = true;
            _field.text = new string(code);
            _syncing = false;
        }

        private void OnFieldChanged(string text)
        {
            if (_syncing)
            {
                return;
            }

            _syncing = true;
            int d = 0;
            foreach (char c in text ?? string.Empty)
            {
                if (c >= '0' && c <= '9' && d < _slots.Count)
                {
                    _slots[d++].SetValue(c - '0');
                }
            }

            for (; d < _slots.Count; d++)
            {
                _slots[d].SetValue(0);
            }

            _syncing = false;
        }

        /// <summary>Tek bir rakam kutusu: Yukarı/Aşağı değeri değiştirir, Sağ/Sol normal gezinme.</summary>
        private sealed class DigitSlot : Selectable, IPointerClickHandler, ISubmitHandler
        {
            private TMP_Text _label;
            private System.Action _changed;

            public int Value { get; private set; }

            public void Init(TMP_Text label, System.Action changed)
            {
                _label = label;
                _changed = changed;
                SetValue(0);
            }

            public void SetValue(int value)
            {
                Value = ((value % 10) + 10) % 10;
                if (_label != null)
                {
                    _label.text = Value.ToString();
                }
            }

            public override void OnMove(AxisEventData eventData)
            {
                if (eventData.moveDir == MoveDirection.Up || eventData.moveDir == MoveDirection.Down)
                {
                    SetValue(Value + (eventData.moveDir == MoveDirection.Up ? 1 : -1));
                    Kaos.Audio.AudioService.Play(Kaos.Audio.SoundId.UiMove);
                    _changed?.Invoke();
                    eventData.Use();
                    return;
                }

                base.OnMove(eventData);
            }

            public void OnPointerClick(PointerEventData eventData)
            {
                SetValue(Value + 1);
                _changed?.Invoke();
            }

            public void OnSubmit(BaseEventData eventData)
            {
                // A: sonraki haneye geç (son hanede bir alttaki "Katıl" düğmesine).
                Selectable next = FindSelectableOnRight() ?? FindSelectableOnDown();
                if (next != null)
                {
                    next.Select();
                }
            }
        }
    }
}
