using UnityEngine;

namespace Kaos.Player
{
    /// <summary>
    /// Karakter hareketinin ayarları. Sayılar Inspector'dan değiştirilip denenebilir (oyun hissi ayarı Faz 2'de).
    /// Ağ oyununda herkes aynı ayar dosyasını kullanır; böylece host ile istemcinin hesabı aynı çıkar.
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

        [Header("Zıplama")]
        [Tooltip("Zıplama yüksekliği (metre).")]
        [Min(0f)] [SerializeField] private float jumpHeight = 1.6f;

        [Tooltip("Yerçekimi (m/sn², eksi sayı). -30 hızlı çıkış, hızlı iniş verir; zıplama 'yüzer gibi' olmaz.")]
        [SerializeField] private float gravity = -30f;

        [Tooltip("Kenardan düştükten sonra zıplamanın hâlâ kabul edildiği süre (sn). 'Bastım ama zıplamadı' hissini önler.")]
        [Min(0f)] [SerializeField] private float coyoteTime = 0.1f;

        [Tooltip("Yere değmeden hemen önce basılan zıplamanın hatırlandığı süre (sn).")]
        [Min(0f)] [SerializeField] private float jumpBufferTime = 0.1f;

        [Tooltip("Zıpladıktan sonra yer kontrolünün yok sayıldığı süre (sn). Çift zıplamayı önler.")]
        [Min(0f)] [SerializeField] private float groundIgnoreAfterJump = 0.1f;

        [Header("Savrulma")]
        [Tooltip("İtildikten sonra girdinin yok sayıldığı süre (sn): oyuncu savrulmayı hemen iptal edemesin.")]
        [Min(0f)] [SerializeField] private float knockbackControlLock = 0.35f;

        public float MaxSpeed => maxSpeed;
        public float Acceleration => acceleration;
        public float Deceleration => deceleration;
        public float AirControl => airControl;
        public float TurnSpeed => turnSpeed;
        public float JumpHeight => jumpHeight;
        public float Gravity => gravity;
        public float CoyoteTime => coyoteTime;
        public float JumpBufferTime => jumpBufferTime;
        public float GroundIgnoreAfterJump => groundIgnoreAfterJump;
        public float KnockbackControlLock => knockbackControlLock;

        private void OnValidate()
        {
            // Yerçekimi aşağı doğru olmalı; yanlışlıkla 0 ya da artı girilirse karakter uçup gider.
            gravity = Mathf.Min(gravity, -0.1f);
        }

        /// <summary>Testlerde belirli zıplama değerleriyle ayar oluşturmak için.</summary>
        internal void ConfigureJump(float jumpHeight, float gravity, float coyoteTime, float jumpBufferTime, float groundIgnoreAfterJump)
        {
            this.jumpHeight = jumpHeight;
            this.gravity = gravity;
            this.coyoteTime = coyoteTime;
            this.jumpBufferTime = jumpBufferTime;
            this.groundIgnoreAfterJump = groundIgnoreAfterJump;
        }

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
