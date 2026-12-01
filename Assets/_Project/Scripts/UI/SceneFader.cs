using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Kaos.UI
{
    /// <summary>
    /// Sahne geçişi (F11.7): yeni sahne yüklenince ekran koyu renkten yumuşakça açılır; sahne değişimi "pat" diye olmaz.
    /// Kendiliğinden kurulur, sahneler arasında yaşar. Tıklamaları engellemez. Sahneleri yükleyen kod (Fusion) değişmez.
    /// </summary>
    public sealed class SceneFader : MonoBehaviour
    {
        private const float FadeSeconds = 0.45f;
        private static readonly Color Dark = new Color(0.06f, 0.05f, 0.13f, 1f);

        private Image _image;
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
            if (secondsSinceLoad <= 0f)
            {
                return 1f;
            }

            float t = Mathf.Clamp01(secondsSinceLoad / FadeSeconds);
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
            _image.color = Dark;
            _image.raycastTarget = false;
            _startedAt = Time.unscaledTime;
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
            Color c = Dark;
            c.a = alpha;
            _image.color = c;
            _image.enabled = alpha > 0.001f;
        }
    }
}
