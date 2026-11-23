namespace Kaos.Core
{
    /// <summary>
    /// Oyunun fizik katmanlarının adları (Edit > Project Settings > Tags and Layers).
    /// Kod, katman numarası yerine bu adları kullanır; numara değişse bile kod bozulmaz.
    /// </summary>
    public static class GameLayers
    {
        /// <summary>Karakterin "yerdeyim" diye algıladığı yüzeyler.</summary>
        public const string Ground = "Ground";

        /// <summary>Oyuncu karakterleri.</summary>
        public const string Player = "Player";

        /// <summary>Tutulup fırlatılabilen nesneler (ör. bomba).</summary>
        public const string Grabbable = "Grabbable";
    }
}
