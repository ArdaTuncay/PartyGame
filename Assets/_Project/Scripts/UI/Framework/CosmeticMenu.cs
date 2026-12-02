using System;
using System.Collections.Generic;
using Kaos.Cosmetics;
using Kaos.Progress;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Kaos.UI
{
    /// <summary>
    /// Kostüm dolabı (F12.6): yuvaları (karakter, başlık, sırt, sağ el, sol el) ve parçaları listeler; açık parçayı kuşandırır,
    /// altınla alınabileni satın alır, kilitliyse nedenini yazar. Yanda kostümün dönen 3B önizlemesi vardır.
    /// Ayar ekranı gibi ortak arayüz prefab'larından koddan kurulur; fare, klavye ve gamepad ile kullanılır.
    /// </summary>
    public sealed class CosmeticMenu : MonoBehaviour
    {
        private const float RowHeight = 50f;
        private const float RowWidth = 700f;
        private const float RowSpacing = 6f;
        private const int PreviewSize = 512;
        private static readonly Vector3 PreviewOrigin = new Vector3(0f, -500f, 0f);

        [SerializeField] private GameObject panelPrefab;
        [SerializeField] private GameObject titlePrefab;
        [SerializeField] private GameObject bodyPrefab;
        [SerializeField] private GameObject buttonPrefab;

        [Tooltip("Önizleme modelinin animasyonu (durma hâli).")]
        [SerializeField] private RuntimeAnimatorController previewAnimator;

        private RectTransform _dim;
        private RectTransform _panel;
        private RawImage _previewImage;
        private Camera _previewCamera;
        private RenderTexture _previewTexture;
        private Transform _previewRoot;
        private GameObject _previewModel;
        private InputAction _cancel;
        private CosmeticSlot? _slotPage;
        private int _selectedRow;
        private bool _open;
        private string _notice;
        private readonly List<GameObject> _rows = new List<GameObject>();

        public event Action Closed;

        public bool IsOpen => _open;

        public int LastCloseFrame { get; private set; } = -1;

        private void Awake()
        {
            if (panelPrefab == null || titlePrefab == null || bodyPrefab == null || buttonPrefab == null)
            {
                Debug.LogError("CosmeticMenu: Inspector'da bağlanmamış prefab var.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            var module = FindFirstObjectByType<InputSystemUIInputModule>();
            _cancel = module != null && module.cancel != null ? module.cancel.action : null;
            if (_cancel != null)
            {
                _cancel.performed += OnCancel;
            }
        }

        private void OnDisable()
        {
            if (_cancel != null)
            {
                _cancel.performed -= OnCancel;
            }
        }

        private void OnDestroy()
        {
            if (_previewTexture != null)
            {
                _previewTexture.Release();
                Destroy(_previewTexture);
            }

            if (_previewRoot != null)
            {
                Destroy(_previewRoot.gameObject);
            }
        }

        public void Open()
        {
            if (!enabled || _open || CosmeticService.Catalog == null)
            {
                return;
            }

            _open = true;
            _slotPage = null;
            _selectedRow = 0;
            _notice = null;
            ShowPage();
        }

        public void Back()
        {
            if (!_open)
            {
                return;
            }

            if (_slotPage.HasValue)
            {
                _selectedRow = (int)_slotPage.Value;
                _slotPage = null;
                _notice = null;
                ShowPage();
                return;
            }

            Close();
        }

        private void Close()
        {
            _open = false;
            LastCloseFrame = Time.frameCount;
            if (_dim != null)
            {
                _dim.gameObject.SetActive(false);
            }

            if (_previewRoot != null)
            {
                _previewRoot.gameObject.SetActive(false);
            }

            Closed?.Invoke();
        }

        private void OnCancel(InputAction.CallbackContext _)
        {
            if (_open)
            {
                Back();
            }
        }

        private void Update()
        {
            if (_open && _previewModel != null)
            {
                _previewModel.transform.Rotate(0f, 35f * Time.unscaledDeltaTime, 0f, Space.World);
            }
        }

        // ---------------- Sayfalar ----------------

        private void ShowPage()
        {
            EnsureBuilt();
            _dim.gameObject.SetActive(true);
            _dim.SetAsLastSibling();
            for (int i = _panel.childCount - 1; i >= 0; i--)
            {
                Destroy(_panel.GetChild(i).gameObject);
            }

            _rows.Clear();
            CosmeticRules rules = CosmeticService.Rules;
            ProfileData profile = ProfileService.Current;
            AddTitle(UiText.Get(CosmeticTexts.Title));
            AddText(UiText.Get(CosmeticTexts.Gold, profile.gold) + "   ·   " + UiText.Get(ProfileTexts.Level, profile.Level));
            if (!string.IsNullOrEmpty(_notice))
            {
                AddText(_notice);
            }

            if (_slotPage.HasValue)
            {
                BuildSlot(rules, _slotPage.Value);
            }
            else
            {
                BuildMain(rules);
            }

            RefreshPreview(rules);
            if (EventSystem.current != null && _rows.Count > 0)
            {
                EventSystem.current.SetSelectedGameObject(_rows[Mathf.Clamp(_selectedRow, 0, _rows.Count - 1)]);
            }
        }

        private void BuildMain(CosmeticRules rules)
        {
            CosmeticCatalog catalog = CosmeticService.Catalog;
            foreach (CosmeticSlot slot in (CosmeticSlot[])Enum.GetValues(typeof(CosmeticSlot)))
            {
                CosmeticItem equipped = catalog.At(slot, rules.EquippedIndex(slot));
                string name = equipped != null ? UiText.Get(equipped.NameKey) : "-";
                CosmeticSlot captured = slot;
                AddRow(UiText.Get(CosmeticTexts.SlotName(slot)) + ": " + name, () =>
                {
                    _slotPage = captured;
                    _selectedRow = rules.EquippedIndex(captured);
                    _notice = null;
                    ShowPage();
                });
            }

            ButtonIcon.Attach(AddRow(UiText.Get(CosmeticTexts.Back), Close), UiIcons.Back);
        }

        private void BuildSlot(CosmeticRules rules, CosmeticSlot slot)
        {
            CosmeticCatalog catalog = CosmeticService.Catalog;
            List<CosmeticItem> items = catalog.ItemsOf(slot);
            int equipped = rules.EquippedIndex(slot);
            for (int i = 0; i < items.Count; i++)
            {
                CosmeticItem item = items[i];
                CosmeticState state = rules.StateOf(item.id);
                string label = UiText.Get(item.NameKey) + "  ·  " + StateLabel(item, state, i == equipped);
                AddRow(label, () => OnItemClicked(item, state));
            }

            ButtonIcon.Attach(AddRow(UiText.Get(CosmeticTexts.Back), Back), UiIcons.Back);
        }

        private static string StateLabel(CosmeticItem item, CosmeticState state, bool isEquipped)
        {
            switch (state)
            {
                case CosmeticState.Owned:
                    return UiText.Get(isEquipped ? CosmeticTexts.Equipped : CosmeticTexts.Equip);
                case CosmeticState.LockedByLevel:
                    return UiText.Get(CosmeticTexts.LockedLevel, item.value);
                case CosmeticState.Buyable:
                    return UiText.Get(CosmeticTexts.Buy, item.value);
                case CosmeticState.TooExpensive:
                    return UiText.Get(CosmeticTexts.NotEnoughGold, item.value);
                case CosmeticState.LockedBySeason:
                    return UiText.Get(CosmeticTexts.SeasonReward, UiText.Get(QuestTexts.SeasonName(item.season)), item.value);
                default:
                    return UiText.Get(CosmeticTexts.ComingSoon);
            }
        }

        private void OnItemClicked(CosmeticItem item, CosmeticState state)
        {
            switch (state)
            {
                case CosmeticState.Owned:
                    CosmeticService.TryEquip(item.id);
                    _notice = null;
                    break;
                case CosmeticState.Buyable:
                    _notice = CosmeticService.TryBuy(item.id) ? UiText.Get(CosmeticTexts.Bought) : null;
                    break;
                default:
                    return; // Kilitli: satır zaten nedenini yazıyor.
            }

            ShowPage();
        }

        // ---------------- Önizleme ----------------

        private void RefreshPreview(CosmeticRules rules)
        {
            if (rules == null)
            {
                return;
            }

            EnsurePreview();
            _previewRoot.gameObject.SetActive(true);
            Quaternion rotation = _previewModel != null ? _previewModel.transform.rotation : Quaternion.Euler(0f, 180f, 0f);
            if (_previewModel != null)
            {
                Destroy(_previewModel);
            }

            _previewModel = CharacterAppearance.Build(CosmeticService.Catalog, rules.CurrentLoadout(), _previewRoot);
            if (_previewModel == null)
            {
                return;
            }

            _previewModel.transform.rotation = rotation;
            SetLayer(_previewModel, _previewRoot.gameObject.layer);
            Animator animator = _previewModel.GetComponent<Animator>();
            if (animator == null)
            {
                animator = _previewModel.AddComponent<Animator>();
            }

            animator.runtimeAnimatorController = previewAnimator;
            animator.updateMode = AnimatorUpdateMode.UnscaledTime;
        }

        private void EnsurePreview()
        {
            if (_previewRoot != null)
            {
                return;
            }

            // Önizleme sahnenin uzağında, ayrı bir kamerayla bir dokuya çizilir; arayüzde RawImage gösterir.
            var root = new GameObject("CosmeticPreview");
            root.transform.position = PreviewOrigin;
            _previewRoot = root.transform;

            var light = new GameObject("PreviewLight").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            light.transform.SetParent(_previewRoot, false);
            light.transform.rotation = Quaternion.Euler(35f, 150f, 0f);

            _previewTexture = new RenderTexture(PreviewSize, PreviewSize, 24) { name = "CosmeticPreviewRT" };
            _previewCamera = new GameObject("PreviewCamera").AddComponent<Camera>();
            _previewCamera.transform.SetParent(_previewRoot, false);
            _previewCamera.transform.localPosition = new Vector3(0f, 1.5f, -6.2f);
            _previewCamera.transform.localRotation = Quaternion.Euler(6f, 0f, 0f);
            _previewCamera.fieldOfView = 30f;
            _previewCamera.clearFlags = CameraClearFlags.SolidColor;
            _previewCamera.backgroundColor = new Color(0f, 0f, 0f, 0f);
            _previewCamera.targetTexture = _previewTexture;
            _previewCamera.nearClipPlane = 0.1f;
            _previewCamera.farClipPlane = 20f;
            _previewImage.texture = _previewTexture;
        }

        private static void SetLayer(GameObject go, int layer)
        {
            foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.layer = layer;
            }
        }

        // ---------------- Yardımcılar ----------------

        private void AddTitle(string text) => Instantiate(titlePrefab, _panel).GetComponentInChildren<TMP_Text>(true).text = text;

        private void AddText(string text) => Instantiate(bodyPrefab, _panel).GetComponentInChildren<TMP_Text>(true).text = text;

        private GameObject AddRow(string label, Action onClick)
        {
            GameObject go = Instantiate(buttonPrefab, _panel);
            TMP_Text text = go.GetComponentInChildren<TMP_Text>(true);
            text.text = label;
            text.textWrappingMode = TextWrappingModes.NoWrap; // Uzun satır küçülür, alt satıra kaymaz.
            text.fontSizeMax = text.fontSize;
            text.fontSizeMin = Mathf.Min(18f, text.fontSize);
            text.enableAutoSizing = true;
            if (!go.TryGetComponent(out LayoutElement size))
            {
                size = go.AddComponent<LayoutElement>();
            }

            size.minHeight = size.preferredHeight = RowHeight;
            size.minWidth = size.preferredWidth = RowWidth; // Parça adı + durum tek satıra sığsın.
            int row = _rows.Count;
            go.GetComponent<Button>().onClick.AddListener(() =>
            {
                _selectedRow = row;
                onClick();
            });
            _rows.Add(go);
            return go;
        }

        private void EnsureBuilt()
        {
            if (_dim != null)
            {
                return;
            }

            var go = new GameObject("CosmeticDim", typeof(RectTransform), typeof(Image));
            _dim = (RectTransform)go.transform;
            _dim.SetParent(transform, false);
            _dim.anchorMin = Vector2.zero;
            _dim.anchorMax = Vector2.one;
            _dim.offsetMin = _dim.offsetMax = Vector2.zero;
            // E4: düz siyah yerine mordan koyuya renk geçişi.
            Image backdrop = go.GetComponent<Image>();
            backdrop.sprite = UiGradients.Vertical(new Color(0.24f, 0.15f, 0.48f), new Color(0.05f, 0.03f, 0.13f));
            backdrop.color = Color.white;

            // Kendi çizim sırası: menüdeki diğer ekranların (ayrı tuvalli olsalar da) üstünde kalsın.
            var canvas = go.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 50;
            go.AddComponent<GraphicRaycaster>();

            // Önizlemenin arkasında sıcak hale, ayak altında yumuşak gölge (sahne ışığı hissi).
            AddSoftCircle("PreviewGlow", new Vector2(0f, 20f), new Vector2(820f, 820f), new Color(1f, 0.82f, 0.5f, 0.32f));
            AddSoftCircle("PreviewFloorShadow", new Vector2(0f, -200f), new Vector2(360f, 80f), new Color(0f, 0f, 0f, 0.55f));

            // Solda önizleme, sağda liste.
            var preview = new GameObject("Preview", typeof(RectTransform), typeof(RawImage));
            var previewRect = (RectTransform)preview.transform;
            previewRect.SetParent(_dim, false);
            previewRect.anchorMin = previewRect.anchorMax = new Vector2(0.27f, 0.5f);
            previewRect.pivot = new Vector2(0.5f, 0.5f);
            previewRect.sizeDelta = new Vector2(620f, 620f);
            _previewImage = preview.GetComponent<RawImage>();
            _previewImage.raycastTarget = false;

            GameObject panel = Instantiate(panelPrefab, _dim);
            _panel = (RectTransform)panel.transform;
            _panel.anchorMin = _panel.anchorMax = new Vector2(0.68f, 0.5f);
            _panel.pivot = new Vector2(0.5f, 0.5f);
            _panel.anchoredPosition = Vector2.zero;
            if (panel.TryGetComponent(out VerticalLayoutGroup layout))
            {
                layout.spacing = RowSpacing;
            }
        }

        private void AddSoftCircle(string name, Vector2 offset, Vector2 size, Color color)
        {
            var rect = new GameObject(name, typeof(RectTransform), typeof(RawImage)).GetComponent<RectTransform>();
            rect.SetParent(_dim, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.27f, 0.5f); // Önizlemeyle aynı merkez.
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = offset;
            rect.sizeDelta = size;
            var image = rect.GetComponent<RawImage>();
            image.texture = UiGradients.Radial();
            image.color = color;
            image.raycastTarget = false;
        }
    }
}
