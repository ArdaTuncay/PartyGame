namespace Kaos.UI
{
    /// <summary>
    /// Maç akışı ekranlarının çeviri anahtarları (UI tablosu). Metinler kodda değil tablodadır;
    /// MatchTextsTests hepsinin tabloda olduğunu denetler. {0}, {1} yerlerine kod sayı/ad koyar.
    /// </summary>
    public static class MatchTexts
    {
        public const string Table = "UI";

        public const string RoundLabel = "match.round_label";               // Tur {0} / {1}
        public const string TiebreakerLabel = "match.tiebreaker_label";
        public const string Playing = "match.playing";
        public const string Go = "match.go";                                // Başla!
        public const string TitleRoundResult = "match.title.round_result";
        public const string TitleScoreboard = "match.title.scoreboard";
        public const string TitleTiebreaker = "match.title.tiebreaker";
        public const string TitleFinal = "match.title.final";
        public const string PlayerName = "match.player_name";              // Oyuncu {0}
        public const string BotName = "match.bot_name";                    // Bot {0}
        public const string PointsGained = "match.points_gained";          // +{0} puan
        public const string PointsTotal = "match.points_total";            // {0} puan
        public const string PlayAgain = "match.play_again";
        public const string BackToLobby = "match.back_to_lobby";
        public const string Eliminated = "match.eliminated";               // Elendin — {0}. sıra
        public const string SpectatingPlayer = "match.spectating_player";  // İzleniyor: {0}
        public const string SpectatingOverview = "match.spectating_overview"; // Ortak görünüm
        public const string SpectateHint = "match.spectate_hint";          // Sol/Sağ: oyuncu değiştir · Yukarı: ortak görünüm

        /// <summary>Tüm anahtarlar (testler için).</summary>
        public static readonly string[] All =
        {
            RoundLabel, TiebreakerLabel, Playing, Go,
            TitleRoundResult, TitleScoreboard, TitleTiebreaker, TitleFinal,
            PlayerName, BotName, PointsGained, PointsTotal, PlayAgain, BackToLobby, Eliminated,
            SpectatingPlayer, SpectatingOverview, SpectateHint,
        };
    }
}
