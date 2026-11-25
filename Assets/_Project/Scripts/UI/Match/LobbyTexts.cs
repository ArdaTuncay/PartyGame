namespace Kaos.UI
{
    /// <summary>Lobi ekranının çeviri anahtarları (UI tablosu). MatchTextsTests hepsinin tabloda olduğunu denetler.</summary>
    public static class LobbyTexts
    {
        public const string Title = "lobby.title";
        public const string RoundCount = "lobby.round_count";
        public const string PlayerReady = "lobby.player_ready";       // {0}: Hazır
        public const string PlayerWaiting = "lobby.player_waiting";   // {0}: Bekliyor
        public const string HostName = "lobby.host_name";             // {0} (oda sahibi)
        public const string ReadyButton = "lobby.ready_button";
        public const string CancelReady = "lobby.cancel_ready";
        public const string Hint = "lobby.hint";

        /// <summary>Tüm anahtarlar (testler için).</summary>
        public static readonly string[] All =
        {
            Title, RoundCount, PlayerReady, PlayerWaiting, HostName, ReadyButton, CancelReady, Hint,
        };
    }
}
