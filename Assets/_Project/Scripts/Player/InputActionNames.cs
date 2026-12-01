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

        // İzleyici modu (elenen oyuncu): önceki / sonraki oyuncu ve ortak görünüm.
        public const string SpectatePrevious = "SpectatePrevious";
        public const string SpectateNext = "SpectateNext";
        public const string SpectateOverview = "SpectateOverview";

        // Emote (selam / sevinç).
        public const string EmoteWave = "EmoteWave";
        public const string EmoteCheer = "EmoteCheer";
    }
}
