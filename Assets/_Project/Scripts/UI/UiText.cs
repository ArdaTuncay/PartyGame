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
        /// <summary>Oyuncu adı; botlar (LobbyState.FirstBotId ve üstü) "Bot 1, Bot 2..." diye görünür.</summary>
        public static string PlayerName(int playerId) => playerId >= Kaos.Match.LobbyState.FirstBotId
            ? Get(MatchTexts.BotName, playerId - Kaos.Match.LobbyState.FirstBotId + 1)
            : Get(MatchTexts.PlayerName, playerId);
    }
}
