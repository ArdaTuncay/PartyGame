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
        public const string CoinsGained = "match.coins_gained";            // +{0} altın (Kaos Turnuvası)
        public const string StarsTotal = "match.stars_total";              // {0} yıldız (Kaos Turnuvası)
        public const string MomentTitle = "match.moment_title";            // MAÇIN ANI · AĞIR ÇEKİM
        public const string PlayAgain = "match.play_again";
        public const string BackToLobby = "match.back_to_lobby";
        public const string Eliminated = "match.eliminated";               // Elendin — {0}. sıra
        public const string SpectatingPlayer = "match.spectating_player";  // İzleniyor: {0}
        public const string SpectatingOverview = "match.spectating_overview"; // Ortak görünüm
        public const string SpectateHint = "match.spectate_hint";          // Sol/Sağ: oyuncu değiştir · Yukarı: ortak görünüm
        public const string IdleWarning = "match.idle_warning";            // Hareketsiz görünüyorsun, hareket et!
        public const string ModifierTitle = "match.modifier.title";        // Kaos Kuralı: {0}
        public const string ModifierFast = "match.modifier.fast";          // Hızlı Tur
        public const string ModifierFastInfo = "match.modifier.fast_info";
        public const string ModifierSlow = "match.modifier.slow";
        public const string ModifierSlowInfo = "match.modifier.slow_info";
        public const string ModifierDouble = "match.modifier.double";
        public const string ModifierDoubleInfo = "match.modifier.double_info";

        /// <summary>Kaos Kuralının adının çeviri anahtarı (None için null).</summary>
        public static string ModifierName(Kaos.Match.RoundModifier modifier) => modifier switch
        {
            Kaos.Match.RoundModifier.Fast => ModifierFast,
            Kaos.Match.RoundModifier.Slow => ModifierSlow,
            Kaos.Match.RoundModifier.DoublePoints => ModifierDouble,
            _ => null,
        };

        /// <summary>Kaos Kuralının kısa açıklamasının çeviri anahtarı (None için null).</summary>
        public static string ModifierInfo(Kaos.Match.RoundModifier modifier) => modifier switch
        {
            Kaos.Match.RoundModifier.Fast => ModifierFastInfo,
            Kaos.Match.RoundModifier.Slow => ModifierSlowInfo,
            Kaos.Match.RoundModifier.DoublePoints => ModifierDoubleInfo,
            _ => null,
        };

        // Maçın yıldızları (final ekranı).
        public const string AwardsTitle = "match.awards_title";          // Maçın Yıldızları
        public const string AwardLine = "match.award_line";              // {0} · {1} kez
        public const string AwardThrower = "match.award_thrower";        // Fırlatma Ustası
        public const string AwardGrabber = "match.award_grabber";        // Yapışkan Eller
        public const string AwardEscaper = "match.award_escaper";        // Kaçış Sanatçısı
        public const string AwardRoundWinner = "match.award_round_winner"; // Tur Canavarı

        public static string AwardName(Kaos.Match.AwardKind kind) => kind switch
        {
            Kaos.Match.AwardKind.Thrower => AwardThrower,
            Kaos.Match.AwardKind.Grabber => AwardGrabber,
            Kaos.Match.AwardKind.Escaper => AwardEscaper,
            _ => AwardRoundWinner,
        };

        /// <summary>Tüm anahtarlar (testler için).</summary>
        public static readonly string[] All =
        {
            AwardsTitle, AwardLine, AwardThrower, AwardGrabber, AwardEscaper, AwardRoundWinner,
            RoundLabel, TiebreakerLabel, Playing, Go,
            TitleRoundResult, TitleScoreboard, TitleTiebreaker, TitleFinal,
            PlayerName, BotName, PointsGained, PointsTotal, CoinsGained, StarsTotal, MomentTitle, PlayAgain, BackToLobby, Eliminated,
            SpectatingPlayer, SpectatingOverview, SpectateHint,
            IdleWarning, ModifierTitle, ModifierFast, ModifierFastInfo, ModifierSlow, ModifierSlowInfo, ModifierDouble, ModifierDoubleInfo,
        };
    }
}
