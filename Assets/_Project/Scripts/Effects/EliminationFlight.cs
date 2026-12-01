using UnityEngine;

namespace Kaos.Effects
{
    /// <summary>
    /// Elenme animasyonu (F11.5): elenen karakterin görüntü kopyası dönerek yukarı fırlar, küçülür ve kaybolur.
    /// Yalnızca görüntüdür (ağ nesnesi değildir); karakter ağda zaten kaldırılmıştır. Hareketi azalt açıksa yalnızca küçülür.
    /// </summary>
    public sealed class EliminationFlight : MonoBehaviour
    {
        public const float Seconds = 0.8f;

        private float _startedAt;
        private Vector3 _startScale;
        private Vector3 _startPosition;
        private bool _calm;

        /// <summary>Kopyanın t anındaki yükselişi (m) ve ölçek oranı (testli).</summary>
        public static (float Rise, float Scale) At(float t, bool calm)
        {
            float k = Mathf.Clamp01(t / Seconds);
            float rise = calm ? 0f : 4f * k - 2f * k * k;
            return (rise, 1f - k);
        }

        public static void Launch(GameObject model)
        {
            if (model == null)
            {
                return;
            }

            model.transform.SetParent(null, true);
            var flight = model.AddComponent<EliminationFlight>();
            flight._calm = Kaos.Settings.GameSettings.Current.reduceMotion;
        }

        private void Start()
        {
            _startedAt = Time.time;
            _startScale = transform.localScale;
            _startPosition = transform.position;
            foreach (Animator a in GetComponentsInChildren<Animator>())
            {
                a.enabled = false;
            }
        }

        private void Update()
        {
            float t = Time.time - _startedAt;
            (float rise, float scale) = At(t, _calm);
            transform.position = _startPosition + Vector3.up * rise;
            transform.localScale = _startScale * Mathf.Max(0.001f, scale);
            if (!_calm)
            {
                transform.Rotate(0f, 720f * Time.deltaTime, 0f, Space.World);
            }

            if (t >= Seconds)
            {
                Destroy(gameObject);
            }
        }
    }
}
