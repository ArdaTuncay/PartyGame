namespace Kaos.Player
{
    /// <summary>
    /// KaosControls.inputactions dosyasındaki harita ve eylem adları.
    /// Adlar tek bir yerde durur: dosyada bir ad değişirse yalnızca burası güncellenir
    /// (KaosControlsTests bu adların dosyada gerçekten var olduğunu denetler).
    /// </summary>
    public static class InputActionNames
    {
        public const string GameplayMap = "Gameplay";
        public const string UIMap = "UI";

        public const string Move = "Move";
        public const string Jump = "Jump";
        public const string Grab = "Grab";
    }
}
