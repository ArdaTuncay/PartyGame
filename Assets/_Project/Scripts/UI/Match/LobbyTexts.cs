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
        public const string FillBots = "lobby.fill_bots";
        public const string RemoveBots = "lobby.remove_bots";
        public const string BotLevel = "lobby.bot_level";             // Bot: {0}
        public const string BotEasy = "lobby.bot_easy";
        public const string BotMedium = "lobby.bot_medium";
        public const string BotHard = "lobby.bot_hard";
        public const string RoomCode = "lobby.room_code";             // Oda kodu: {0}
        public const string Copy = "lobby.copy";
        public const string Copied = "lobby.copied";
        public const string Minigames = "lobby.minigames";           // Oyunlar ({0}/{1})
        public const string Kick = "lobby.kick";                      // Çıkar
        public const string ChaosOn = "lobby.chaos_on";               // Kaos Kuralları: Açık
        public const string ChaosOff = "lobby.chaos_off";             // Kaos Kuralları: Kapalı
        public const string ModeClassic = "lobby.mode_classic";       // Mod: Klasik
        public const string ModeBoard = "lobby.mode_board";           // Mod: Kaos Turnuvası

        /// <summary>Bot zorluğunun çeviri anahtarı.</summary>
        public static string LevelName(Kaos.Bots.BotLevel level) => level switch
        {
            Kaos.Bots.BotLevel.Easy => BotEasy,
            Kaos.Bots.BotLevel.Hard => BotHard,
            _ => BotMedium,
        };

        /// <summary>Tüm anahtarlar (testler için).</summary>
        public static readonly string[] All =
        {
            Title, RoundCount, PlayerReady, PlayerWaiting, HostName, ReadyButton, CancelReady, Hint,
            FillBots, RemoveBots, BotLevel, BotEasy, BotMedium, BotHard,
            RoomCode, Copy, Copied, Minigames, Kick, ChaosOn, ChaosOff, ModeClassic, ModeBoard,
        };
    }
}
