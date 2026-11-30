namespace Kaos.Player.Grab
{
    /// <summary>
    /// Karakterin tut-fırlat durumu (Faz 3 planı Bölüm 5'teki şema):
    /// Normal → Holding (tutuyor) → Normal; Normal → Held (tutuluyor) → Thrown (uçuyor) → Stunned (sersem) → Normal.
    /// </summary>
    public enum CharacterAction : byte
    {
        Normal = 0,
        Holding = 1,
        Held = 2,
        Thrown = 3,
        Stunned = 4,
        Eliminated = 5,
    }

    /// <summary>
    /// Bir karakterin tut-fırlat durumu ve sayaçları. Küçük ve kopyalanabilir; Fusion gelince ağda saklanacak.
    /// </summary>
    public struct CharacterActionState
    {
        public CharacterAction Action;

        /// <summary>Bu durumda geçen süre (sn).</summary>
        public float Timer;

        /// <summary>Tutulurken yapılan kurtulma basışı sayısı.</summary>
        public int EscapePresses;

        public static CharacterActionState Normal => default;

        public static CharacterActionState Of(CharacterAction action) => new CharacterActionState { Action = action };
    }
}
