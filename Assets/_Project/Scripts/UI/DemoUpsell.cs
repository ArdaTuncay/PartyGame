using Kaos.Match;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Kaos.UI
{
    /// <summary>
    /// Demo sürümünde maç sonu çağrısı (Aşama D): final ekranının üstünde "tam sürümde neler var" yazısı ve mağaza sayfası
    /// açıldıysa "İstek listene ekle" düğmesi. Tam sürümde hiç kurulmaz.
    /// </summary>
    public sealed class DemoUpsell : MonoBehaviour
    {
        private GameObject _panel;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (!GameEdition.IsDemo)
            {
                return;
            }

            foreach (DemoUpsell old in Resources.FindObjectsOfTypeAll<DemoUpsell>())
            {
                DestroyImmediate(old.gameObject);
            }

            var go = new GameObject("DemoUpsell") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            go.AddComponent<DemoUpsell>();
        }

        private void Update()
        {
            bool show = MatchStateProbe.InSession && MatchStateProbe.Current == MatchState.Final;
            if (show && _panel == null)
            {
                Build();
            }

            if (_panel != null)
            {
                _panel.SetActive(show);
            }
        }

        private void Build()
        {
            _panel = new GameObject("DemoUpsellCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            _panel.transform.SetParent(transform, false);
            var canvas = _panel.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 80;
            var scaler = _panel.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform box = NewRect("Box", (RectTransform)_panel.transform, new Vector2(0.5f, 0f), new Vector2(0f, 90f), new Vector2(1100f, 130f));
            box.gameObject.AddComponent<Image>().color = new Color(0.39f, 0.25f, 0.65f, 0.92f);
            RectTransform textRect = NewRect("Text", box, new Vector2(0.5f, 0.5f), new Vector2(string.IsNullOrEmpty(GameEdition.StoreUrl) ? 0f : -150f, 0f),
                new Vector2(string.IsNullOrEmpty(GameEdition.StoreUrl) ? 1060f : 760f, 120f));
            var text = textRect.gameObject.AddComponent<TextMeshProUGUI>();
            text.text = UiText.Get(MenuTexts.DemoThanks);
            text.fontSize = 26f;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
            text.raycastTarget = false;

            if (string.IsNullOrEmpty(GameEdition.StoreUrl))
            {
                return;
            }

            RectTransform buttonRect = NewRect("Wishlist", box, new Vector2(1f, 0.5f), new Vector2(-170f, 0f), new Vector2(300f, 80f));
            buttonRect.gameObject.AddComponent<Image>().color = new Color(1f, 0.83f, 0.35f);
            var button = buttonRect.gameObject.AddComponent<Button>();
            button.onClick.AddListener(() => Application.OpenURL(GameEdition.StoreUrl));
            RectTransform labelRect = NewRect("Label", buttonRect, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(290f, 76f));
            var label = labelRect.gameObject.AddComponent<TextMeshProUGUI>();
            label.text = UiText.Get(MenuTexts.DemoWishlist);
            label.fontSize = 28f;
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color(0.12f, 0.12f, 0.16f);
            label.raycastTarget = false;
        }

        private static RectTransform NewRect(string name, RectTransform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }
    }
}
