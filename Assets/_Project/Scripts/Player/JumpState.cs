namespace Kaos.Player
{
    /// <summary>
    /// Zıplama zamanlayıcıları: yerden ayrılalı, zıpla basılalı ve son zıplamadan beri geçen süreler (saniye).
    /// Küçük ve kopyalanabilir bir yapıdır; Fusion gelince ağda saklanacak ([Networked]) durum budur.
    /// </summary>
    public struct JumpState
    {
        /// <summary>"Çok uzun zaman önce" anlamına gelen üst sınır.</summary>
        public const float Never = 1000f;

        public float SinceGrounded;
        public float SincePressed;
        public float SinceJumped;

        /// <summary>Başlangıç: hiç yere değmemiş, hiç basılmamış, hiç zıplamamış.</summary>
        public static JumpState Initial => new JumpState
        {
            SinceGrounded = Never,
            SincePressed = Never,
            SinceJumped = Never,
        };
    }
}
