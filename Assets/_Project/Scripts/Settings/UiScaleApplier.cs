using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Kaos.Settings
{
    /// <summary>
    /// Arayüz boyutu ayarını (F17.4) uygular: sahnelerdeki tüm CanvasScaler'ların referans çözünürlüğünü ayardaki ölçeğe böler,
    /// böylece yazılar ve düğmeler birlikte büyür/küçülür. Kalıcı bir nesne kendiliğinden kurulur; yeni açılan tuvalleri de
    /// (ör. sonradan doğan maç tuvali) saniyede bir tarayıp yakalar. Ölçek 1 ise hiçbir şeye dokunmaz.
    /// </summary>
    public sealed class UiScaleApplier : MonoBehaviour
    {
        public const float MinScale = 0.8f;
        public const float MaxScale = 1.5f;
        public const float Step = 0.1f;

        private readonly Dictionary<CanvasScaler, Vector2> _baseResolutions = new Dictionary<CanvasScaler, Vector2>();
        private float _nextScan;
        private float _appliedScale = 1f;

        /// <summary>Ölçeği bir adım büyütür; sona gelince başa (en küçüğe) döner.</summary>
        public static float NextScale(float current)
        {
            float next = Mathf.Round((current + Step) * 10f) / 10f;
            return next > MaxScale + 0.001f ? MinScale : next;
        }

        /// <summary>Ayar dosyasındaki bozuk değeri geçerli aralığa getirir.</summary>
        public static float Clamp(float scale) => Mathf.Clamp(Mathf.Round(scale * 10f) / 10f, MinScale, MaxScale);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            var go = new GameObject("UiScaleApplier") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            go.AddComponent<UiScaleApplier>();
        }

        private void OnEnable() => GameSettings.Changed += OnSettingsChanged;

        private void OnDisable() => GameSettings.Changed -= OnSettingsChanged;

        private void OnSettingsChanged() => _nextScan = 0f;

        private void Update()
        {
            if (Time.unscaledTime < _nextScan)
            {
                return;
            }

            _nextScan = Time.unscaledTime + 1f;
            float scale = Clamp(GameSettings.Current.uiScale);
            if (Mathf.Approximately(scale, 1f) && Mathf.Approximately(_appliedScale, 1f))
            {
                return; // Varsayılan ölçekte tuvallere hiç dokunulmaz.
            }

            _appliedScale = scale;
            foreach (CanvasScaler scaler in FindObjectsByType<CanvasScaler>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (scaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize)
                {
                    continue;
                }

                if (!_baseResolutions.TryGetValue(scaler, out Vector2 baseResolution))
                {
                    baseResolution = scaler.referenceResolution;
                    _baseResolutions[scaler] = baseResolution;
                }

                scaler.referenceResolution = baseResolution / scale;
            }

            _baseResolutions.Remove(null);
        }
    }
}
