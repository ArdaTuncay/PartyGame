using UnityEngine;

namespace Kaos.Player.Grab
{
    /// <summary>
    /// Tut-fırlat-sersemleme ayarları (Faz 3 planı Bölüm 5). Oynayıp birlikte ayarlanacak sayılardır.
    /// Ağ oyununda herkes aynı dosyayı kullanır.
    /// </summary>
    [CreateAssetMenu(fileName = "GrabThrowSettings", menuName = "KAOS/Player/Grab Throw Settings")]
    public sealed class GrabThrowSettings : ScriptableObject
    {
        [Header("Tutma")]
        [Tooltip("Tutma mesafesi (m): bu uzaklıktaki oyuncu ya da nesne tutulabilir.")]
        [Min(0f)] [SerializeField] private float grabRadius = 1.2f;

        [Tooltip("Hedefin karakterin önünde sayılması için en fazla açı (derece). 90 = ön yarım daire.")]
        [Range(0f, 180f)] [SerializeField] private float grabMaxAngle = 90f;

        [Tooltip("Tutan, bu süreden sonra otomatik bırakır (sn). 0 = sınır yok. (Planda proje sahibinin onayına bağlı.)")]
        [Min(0f)] [SerializeField] private float maxHoldTime = 2.5f;

        [Header("Fırlatma")]
        [Tooltip("Tam güce ulaşmak için basılı tutma süresi (sn).")]
        [Min(0f)] [SerializeField] private float chargeTime = 0.8f;

        [Tooltip("Hiç doldurmadan fırlatma hızı (m/sn).")]
        [Min(0f)] [SerializeField] private float minThrowSpeed = 8f;

        [Tooltip("Tam güçte fırlatma hızı (m/sn).")]
        [Min(0f)] [SerializeField] private float maxThrowSpeed = 18f;

        [Tooltip("Fırlatmanın yukarı açısı (derece).")]
        [Range(0f, 89f)] [SerializeField] private float throwUpAngle = 35f;

        [Header("Sersemleme ve kurtulma")]
        [Tooltip("Fırlatılan oyuncu yere düşünce bu süre hareket edemez (sn).")]
        [Min(0f)] [SerializeField] private float stunDuration = 1.2f;

        [Tooltip("Tutulan oyuncunun kurtulmak için yapması gereken tuş basışı sayısı.")]
        [Min(1)] [SerializeField] private int escapePresses = 8;

        [Header("Taşıma ve kurtulma")]
        [Tooltip("Tutulan şey tutanın ayağından bu kadar yukarıda taşınır (m).")]
        [Min(0f)] [SerializeField] private float carryHeight = 2.2f;

        [Tooltip("Birini/bir şeyi taşırken koşma hızı çarpanı.")]
        [Range(0.1f, 1f)] [SerializeField] private float holdingSpeedFactor = 0.7f;

        [Tooltip("Kurtulan ya da bırakılan oyuncuya verilen itiş: yatay ve yukarı (m/sn). Tutanın önüne yaklaşık 2 m düşer.")]
        [SerializeField] private Vector2 escapePush = new Vector2(6f, 3f);

        public float GrabRadius => grabRadius;
        public float GrabMaxAngle => grabMaxAngle;
        public float MaxHoldTime => maxHoldTime;
        public float ChargeTime => chargeTime;
        public float MinThrowSpeed => minThrowSpeed;
        public float MaxThrowSpeed => maxThrowSpeed;
        public float ThrowUpAngle => throwUpAngle;
        public float StunDuration => stunDuration;
        public int EscapePresses => escapePresses;
        public float CarryHeight => carryHeight;
        public float HoldingSpeedFactor => holdingSpeedFactor;
        public Vector2 EscapePush => escapePush;

        private void OnValidate()
        {
            maxThrowSpeed = Mathf.Max(maxThrowSpeed, minThrowSpeed);
        }
    }
}
