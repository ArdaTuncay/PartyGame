using UnityEngine.Localization.Settings;

namespace Kaos.UI
{
    /// <summary>
    /// Koddan çeviri metni okuma yardımcısı (UI tablosu). {0}, {1} yerlerine verilen değerler konur.
    /// Oyuncu adı da buradan gelir; takma adlar gelince yalnızca PlayerName değişir.
    /// </summary>
    public static class UiText
    {
        public const string Table = "UI";

        public static string Get(string key, params object[] args)
        {
            return LocalizationSettings.StringDatabase.GetLocalizedString(Table, key, args);
        }

        /// <summary>Şimdilik "Oyuncu 1" / "Player 1".</summary>
        public static string PlayerName(int playerId) => Get(MatchTexts.PlayerName, playerId);
    }
}
