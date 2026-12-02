using TMPro;
using Kaos.Settings;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Kaos.UI
{
    /// <summary>
    /// Sahne geçişi (F11.7): yeni sahne yüklenince ekran koyu renkten yumuşakça açılır; sahne değişimi "pat" diye olmaz.
    /// E4: perde markalı geçiş ekranıdır: mor renk geçişi, ortada oyunun logosu, altında zıplayan üç nokta;
    /// açılmadan önce kısa bir an tam görünür (HoldSeconds).
    /// Kendiliğinden kurulur, sahneler arasında yaşar. Tıklamaları engellemez. Sahneleri yükleyen kod (Fusion) değişmez.
    /// </summary>
    public sealed class SceneFader : MonoBehaviour
    {
        private const float FadeSeconds = 0.45f;
        private const float HoldSeconds = 0.35f;

        private Image _image;
        private CanvasGroup _group;
        private TMP_Text _logo;
        private RectTransform[] _dots;
        private float _startedAt = -10f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (FindFirstObjectByType<SceneFader>() != null)
            {
                return;
            }

            var go = new GameObject("SceneFader");
            DontDestroyOnLoad(go);
            go.AddComponent<SceneFader>();
        }

        /// <summary>Kararma ne kadar görünür (0-1): geçişin başında tam, sonra yumuşak düşüş (testli).</summary>
        public static float AlphaAt(float secondsSinceLoad)
        {
            if (secondsSinceLoad <= HoldSeconds)
            {
                return 1f;
            }

            float t = Mathf.Clamp01((secondsSinceLoad - HoldSeconds) / FadeSeconds);
            return 1f - t * t * (3f - 2f * t);
        }

        private void Awake()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            var image = new GameObject("Fade", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)image.transform;
            rect.SetParent(transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            _image = image.GetComponent<Image>();
            _image.sprite = UiGradients.Vertical(new Color(0.24f, 0.15f, 0.48f), new Color(0.05f, 0.03f, 0.13f));
            _image.color = Color.white;
            _image.raycastTarget = false;
            _group = gameObject.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _group.interactable = false;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            _startedAt = Time.unscaledTime;
        }

        /// <summary>Logo ve noktalar tema hazır olunca (ilk temalı ekran açıldığında) bir kez kurulur.</summary>
        private void EnsureLogo()
        {
            if (_logo != null || UITheme.Active == null || UITheme.Active.HeadingFont == null)
            {
                return;
            }

            var logoRect = new GameObject("Logo", typeof(RectTransform)).GetComponent<RectTransform>();
            logoRect.SetParent(_image.transform, false);
            logoRect.anchorMin = logoRect.anchorMax = new Vector2(0.5f, 0.5f);
            logoRect.sizeDelta = new Vector2(1100f, 380f);
            logoRect.anchoredPosition = new Vector2(0f, 30f);
            _logo = logoRect.gameObject.AddComponent<TextMeshProUGUI>();
            _logo.font = UITheme.Active.HeadingFont;
            _logo.fontSize = 150f;
            _logo.alignment = TextAlignmentOptions.Center;
            _logo.raycastTarget = false;
            _logo.text = UiText.Get("menu.title");
            _logo.color = Color.white;
            _logo.enableVertexGradient = true;
            _logo.colorGradient = new VertexGradient(new Color(1f, 0.93f, 0.35f), new Color(1f, 0.93f, 0.35f),
                new Color(1f, 0.56f, 0.12f), new Color(1f, 0.56f, 0.12f));
            TextStyle.ApplyTitle(_logo);
            logoRect.localRotation = Quaternion.Euler(0f, 0f, -4f);

            _dots = new RectTransform[3];
            for (int i = 0; i < _dots.Length; i++)
            {
                var dot = new GameObject("Dot", typeof(RectTransform), typeof(RawImage)).GetComponent<RectTransform>();
                dot.SetParent(_image.transform, false);
                dot.anchorMin = dot.anchorMax = new Vector2(0.5f, 0.5f);
                dot.sizeDelta = new Vector2(26f, 26f);
                dot.anchoredPosition = new Vector2((i - 1) * 46f, -230f);
                var raw = dot.GetComponent<RawImage>();
                raw.texture = UiGradients.Radial();
                raw.color = new Color(1f, 0.83f, 0.35f, 1f);
                raw.raycastTarget = false;
                _dots[i] = dot;
            }
        }

        private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;

        private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single)
            {
                _startedAt = Time.unscaledTime;
            }
        }

        private void Update()
        {
            float alpha = AlphaAt(Time.unscaledTime - _startedAt);
            _group.alpha = alpha;
            bool visible = alpha > 0.001f;
            if (_image.gameObject.activeSelf != visible)
            {
                _image.gameObject.SetActive(visible);
            }

            if (!visible)
            {
                return;
            }

            EnsureLogo();
            if (_dots != null && !GameSettings.Current.reduceMotion)
            {
                for (int i = 0; i < _dots.Length; i++)
                {
                    float y = Mathf.Max(0f, Mathf.Sin(Time.unscaledTime * 7f - i * 0.7f)) * 16f;
                    _dots[i].anchoredPosition = new Vector2((i - 1) * 46f, -230f + y);
                }
            }
        }
    }
}
