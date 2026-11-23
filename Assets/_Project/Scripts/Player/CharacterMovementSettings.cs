using UnityEngine;

namespace Kaos.Player
{
    /// <summary>
    /// Karakter hareketinin ayarları. Sayılar Inspector'dan değiştirilip denenebilir (oyun hissi ayarı Faz 2'de).
    /// Ağ oyununda herkes aynı ayar dosyasını kullanır; böylece host ile istemcinin hesabı aynı çıkar.
    /// Zıplama ayarları Faz 2'de eklenecek.
    /// </summary>
    [CreateAssetMenu(fileName = "MovementSettings", menuName = "KAOS/Player/Movement Settings")]
    public sealed class CharacterMovementSettings : ScriptableObject
    {
        [Tooltip("En yüksek koşma hızı (metre/saniye).")]
        [Min(0f)] [SerializeField] private float maxSpeed = 7f;

        [Tooltip("Hızlanma (m/sn²): tuşa basınca en yüksek hıza ne kadar çabuk çıkılır.")]
        [Min(0f)] [SerializeField] private float acceleration = 40f;

        [Tooltip("Yavaşlama (m/sn²): tuş bırakılınca ne kadar çabuk durulur. Düşük değer daha kaygan bir his verir.")]
        [Min(0f)] [SerializeField] private float deceleration = 25f;

        [Tooltip("Havadayken hızlanma/yavaşlama çarpanı (0 = havada kontrol yok, 1 = yerdeki kadar).")]
        [Range(0f, 1f)] [SerializeField] private float airControl = 0.6f;

        [Tooltip("Dönüş hızı (derece/saniye): karakter yeni yöne ne kadar çabuk döner.")]
        [Min(0f)] [SerializeField] private float turnSpeed = 720f;

        public float MaxSpeed => maxSpeed;
        public float Acceleration => acceleration;
        public float Deceleration => deceleration;
        public float AirControl => airControl;
        public float TurnSpeed => turnSpeed;

        /// <summary>Testlerde belirli değerlerle ayar oluşturmak için.</summary>
        internal void Configure(float maxSpeed, float acceleration, float deceleration, float airControl, float turnSpeed)
        {
            this.maxSpeed = maxSpeed;
            this.acceleration = acceleration;
            this.deceleration = deceleration;
            this.airControl = airControl;
            this.turnSpeed = turnSpeed;
        }
    }
}
