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
        public const string Rules = "lobby.rules";                    // Kurallar
        public const string Invite = "lobby.invite";                  // Hurly Burly'de bana katıl! Oda kodu: {0}
        public const string FullVersion = "lobby.full_version";       // Tam sürüm
        public const string RulesTitle = "lobby.rules_title";         // Oyun Kuralları
        public const string Close = "lobby.close";                    // Kapat
        public const string TeamsOn = "lobby.teams_on";               // Takımlar (2v2): Açık
        public const string TeamsOff = "lobby.teams_off";             // Takımlar (2v2): Kapalı
        public const string TeamsHint = "lobby.teams_hint";           // Takımlar 4 oyuncuyla: 1-2. Kırmızı, 3-4. Mavi
        public const string TeamsBoardHint = "lobby.teams_board_hint"; // Kaos Turnuvası takımsız oynanır
        public const string TeamsNeedFour = "lobby.teams_need_four";  // Takım modu için 4 oyuncu gerekir
        public const string Gravity = "lobby.gravity";                // Yerçekimi: {0}
        public const string Speed = "lobby.speed";                    // Hız: {0}
        public const string Time = "lobby.time";                      // Süre: {0}
        public const string GravityLow = "lobby.gravity_low";
        public const string GravityHigh = "lobby.gravity_high";
        public const string SpeedLow = "lobby.speed_low";
        public const string SpeedHigh = "lobby.speed_high";
        public const string TimeLow = "lobby.time_low";
        public const string TimeHigh = "lobby.time_high";
        public const string RuleNormal = "lobby.rule_normal";
        public const string BoardMap = "lobby.board_map";             // Masa haritası: {0}
        public const string BoardMapRandom = "lobby.board_map_random"; // Rastgele

        /// <summary>Özel kural seviyesinin çeviri anahtarı (ör. yerçekimi düşük → "Düşük").</summary>
        public static string LevelKey(Kaos.Match.RuleKind kind, Kaos.Match.RuleLevel level)
        {
            if (level == Kaos.Match.RuleLevel.Normal)
            {
                return RuleNormal;
            }

            bool low = level == Kaos.Match.RuleLevel.Low;
            return kind switch
            {
                Kaos.Match.RuleKind.Gravity => low ? GravityLow : GravityHigh,
                Kaos.Match.RuleKind.Speed => low ? SpeedLow : SpeedHigh,
                _ => low ? TimeLow : TimeHigh,
            };
        }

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
            Rules, Invite, FullVersion, RulesTitle, Close, TeamsOn, TeamsOff, TeamsHint, TeamsBoardHint, TeamsNeedFour, Gravity, Speed, Time,
            GravityLow, GravityHigh, SpeedLow, SpeedHigh, TimeLow, TimeHigh, RuleNormal, BoardMap, BoardMapRandom,
            "board.map.kaos_island", "board.map.kaos_ship",
        };
    }
}
