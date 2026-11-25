namespace Kaos.Player
{
    /// <summary>
    /// Karakterin girdi kaynağı: insan (PlayerInputReader) ya da bot (DumbBot vb.) aynı InputFrame'i üretir
    /// (vizyon Bölüm 9: botlar insanla aynı kontrolleri kullanır, hile yapamaz). Ağda insan girdisi GetInput'tan,
    /// bot girdisi host'taki kaynaktan gelir; karakter kodu ikisini ayırt etmez.
    /// </summary>
    public interface ICharacterInputSource
    {
        /// <summary>Bu simülasyon adımının girdisi. Her adımda bir kez çağrılır.</summary>
        InputFrame ReadFrame();
    }
}
