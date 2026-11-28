using Kaos.Player.Grab;
using UnityEngine;

namespace Kaos.Network.Grab
{
    /// <summary>
    /// Tut-fırlat için yer tutucu görseller (Faz 11'de gerçek efektlerle değişecek):
    /// fırlatma gücü dolarken karakterin altında büyüyen halka, sersemken başın üstünde dönen yıldızlar.
    /// Yalnızca görünüş; ağdaki durumu (PlayerGrab) okur, hiçbir şeyi değiştirmez. Her bilgisayarda aynı görünür.
    /// </summary>
    public sealed class GrabVisuals : MonoBehaviour
    {
        [SerializeField] private PlayerGrab grab;

        [Tooltip("Güç halkası (yassı silindir). Ölçeği güce göre büyür.")]
        [SerializeField] private Transform chargeRing;

        [Tooltip("Halkanın boş ve tam güçteki çapı (m).")]
        [SerializeField] private Vector2 chargeRingSize = new Vector2(0.6f, 1.8f);

        [Tooltip("Sersemlik yıldızlarının kökü; döndürülür.")]
        [SerializeField] private Transform stunStars;

        [Tooltip("Yıldızların dönme hızı (derece/sn).")]
        [SerializeField] private float starSpinSpeed = 360f;

        private void Awake()
        {
            if (grab == null || chargeRing == null || stunStars == null)
            {
                Debug.LogError("GrabVisuals: Inspector'da bağlanmamış alan var.", this);
                enabled = false;
                return;
            }

            chargeRing.gameObject.SetActive(false);
            stunStars.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (grab.Object == null || !grab.Object.IsValid)
            {
                return;
            }

            float charge = grab.Charge01;
            bool charging = charge > 0f;
            chargeRing.gameObject.SetActive(charging);
            if (charging)
            {
                float size = Mathf.Lerp(chargeRingSize.x, chargeRingSize.y, charge);
                chargeRing.localScale = new Vector3(size, chargeRing.localScale.y, size);
            }

            bool stunned = grab.Action == CharacterAction.Stunned;
            stunStars.gameObject.SetActive(stunned);
            if (stunned)
            {
                stunStars.Rotate(0f, starSpinSpeed * Time.deltaTime, 0f, Space.Self);
            }
        }
    }
}
