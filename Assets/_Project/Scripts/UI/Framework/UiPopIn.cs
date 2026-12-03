using Kaos.Settings;
using UnityEngine;

namespace Kaos.UI
{
    /// <summary>
    /// Panel açılış animasyonu (F11.7): panel her görünür olduğunda kısa sürede hafifçe büyüyerek ve belirerek gelir.
    /// "Hareketi azalt" açıksa yalnızca belirir (büyüme yok). Panel rolündeki UIThemed oyunda kendiliğinden ekler.
    /// E7: panel ekrana sığmıyorsa (geniş/kısa ekran, uzun lobi) bütünüyle küçültülür; kenarlarda pay bırakılır.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class UiPopIn : MonoBehaviour
    {
        public const float Seconds = 0.18f;
        private const float StartScale = 0.92f;

        private CanvasGroup _group;

        /// <summary>Panel en fazla bu ölçekte çizilir (ör. lobi ekranı kaplamasın diye 0.85).</summary>
        public float MaxScale { get; set; } = 1f;
        private float _startedAt = -10f;

        /// <summary>Animasyonun t anındaki ölçeği ve saydamlığı (testli).</summary>
        public static (float Scale, float Alpha) At(float t, bool reduceMotion)
        {
            float k = Mathf.Clamp01(t / Seconds);
            float eased = 1f - (1f - k) * (1f - k);
            float scale = reduceMotion ? 1f : Mathf.Lerp(StartScale, 1f, eased);
            return (scale, eased);
        }

        private void OnEnable()
        {
            _group = GetComponent<CanvasGroup>();
            if (_group == null)
            {
                _group = gameObject.AddComponent<CanvasGroup>();
            }

            _startedAt = Time.unscaledTime;
            _done = false;
            Step();
        }

        private bool _done;

        private void Update()
        {
            // Süre dolunca son kare kesin çizilir (arada kare atlansa da panel yarı saydam kalmaz).
            if (!_done)
            {
                Step();
                _done = Time.unscaledTime - _startedAt >= Seconds;
            }
            else
            {
                // Pencere boyutu veya panel içeriği değişebilir: sığdırma her karede güncel kalır.
                transform.localScale = Vector3.one * Fit();
            }
        }

        /// <summary>Panelin üst nesneye sığması için gereken ölçek (en fazla 1). <paramref name="margin"/> her kenardan pay.</summary>
        public static float FitScale(Vector2 size, Vector2 available, float margin)
        {
            if (size.x <= 0f || size.y <= 0f)
            {
                return 1f;
            }

            float sx = (available.x - margin * 2f) / size.x;
            float sy = (available.y - margin * 2f) / size.y;
            return Mathf.Clamp(Mathf.Min(sx, sy), 0.3f, 1f);
        }

        private float Fit()
        {
            var parent = transform.parent as RectTransform;
            float fit = parent == null ? 1f : FitScale(((RectTransform)transform).rect.size, parent.rect.size, 24f);
            return Mathf.Min(fit, MaxScale);
        }

        private void Step()
        {
            (float scale, float alpha) = At(Time.unscaledTime - _startedAt, GameSettings.Current.reduceMotion);
            transform.localScale = Vector3.one * (scale * Fit());
            _group.alpha = alpha;
        }
    }
}
