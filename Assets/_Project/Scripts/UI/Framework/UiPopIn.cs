using Kaos.Settings;
using UnityEngine;

namespace Kaos.UI
{
    /// <summary>
    /// Panel açılış animasyonu (F11.7): panel her görünür olduğunda kısa sürede hafifçe büyüyerek ve belirerek gelir.
    /// "Hareketi azalt" açıksa yalnızca belirir (büyüme yok). Panel rolündeki UIThemed oyunda kendiliğinden ekler.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class UiPopIn : MonoBehaviour
    {
        public const float Seconds = 0.18f;
        private const float StartScale = 0.92f;

        private CanvasGroup _group;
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
        }

        private void Step()
        {
            (float scale, float alpha) = At(Time.unscaledTime - _startedAt, GameSettings.Current.reduceMotion);
            transform.localScale = Vector3.one * scale;
            _group.alpha = alpha;
        }
    }
}
