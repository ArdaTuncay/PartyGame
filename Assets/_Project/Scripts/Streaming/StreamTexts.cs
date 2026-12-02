namespace Kaos.UI
{
    /// <summary>Twitch izleyici oylaması metinleri (C2).</summary>
    public static class StreamTexts
    {
        public const string Title = "stream.title";                     // Twitch izleyici oylaması
        public const string Help = "stream.help";                       // İzleyiciler !1-!4 yazarak ... seçer
        public const string On = "stream.on";                           // Oylama: Açık
        public const string Off = "stream.off";                         // Oylama: Kapalı
        public const string ChannelPlaceholder = "stream.channel";      // Twitch kanal adın
        public const string StatusOff = "stream.status_off";
        public const string StatusConnecting = "stream.status_connecting";
        public const string StatusConnected = "stream.status_connected";
        public const string StatusError = "stream.status_error";
        public const string VoteTitle = "stream.vote_title";            // TWITCH OYLAMASI · sonraki tur
        public const string VoteNone = "stream.vote_none";              // Kuralsız

        public static string StatusKey(Kaos.Streaming.TwitchStatus status) => status switch
        {
            Kaos.Streaming.TwitchStatus.Connecting => StatusConnecting,
            Kaos.Streaming.TwitchStatus.Connected => StatusConnected,
            Kaos.Streaming.TwitchStatus.Error => StatusError,
            _ => StatusOff,
        };

        public static readonly string[] All =
        {
            Title, Help, On, Off, ChannelPlaceholder, StatusOff, StatusConnecting, StatusConnected, StatusError, VoteTitle, VoteNone,
        };
    }
}
