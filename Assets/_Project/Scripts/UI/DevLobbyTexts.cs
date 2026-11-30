namespace Kaos.UI
{
    /// <summary>
    /// Geliştirici menüsünün çeviri anahtarları (UI tablosu). Oyuncunun gördüğü metinler kodda değil
    /// çeviri tablosundadır; burada yalnızca anahtar adları durur (DevLobbyTextsTests hepsinin tabloda olduğunu denetler).
    /// </summary>
    public static class DevLobbyTexts
    {
        public const string Table = "UI";

        public const string Title = "devlobby.title";
        public const string Host = "devlobby.host";
        public const string Join = "devlobby.join";
        public const string Leave = "devlobby.leave";
        public const string StartMatch = "devlobby.start_match";
        public const string CodePlaceholder = "devlobby.code_placeholder";
        public const string RoomCodeLabel = "devlobby.room_code_label";

        public const string StatusIdle = "devlobby.status.idle";
        public const string StatusConnecting = "devlobby.status.connecting";
        public const string StatusInRoom = "devlobby.status.in_room";
        public const string StatusNetworkMissing = "devlobby.status.network_missing";
        public const string StatusHostLeft = "devlobby.status.host_left";
        public const string StatusConnectionLost = "devlobby.status.connection_lost";
        public const string StatusKicked = "devlobby.status.kicked";

        public const string ErrorInvalidCode = "devlobby.error.invalid_code";
        public const string ErrorRoomNotFound = "devlobby.error.room_not_found";
        public const string ErrorRoomFull = "devlobby.error.room_full";
        public const string ErrorMatchInProgress = "devlobby.error.match_in_progress";
        public const string ErrorNoConnection = "devlobby.error.no_connection";

        /// <summary>Tüm anahtarlar (testler için).</summary>
        public static readonly string[] All =
        {
            Title, Host, Join, Leave, StartMatch, CodePlaceholder, RoomCodeLabel,
            StatusIdle, StatusConnecting, StatusInRoom, StatusNetworkMissing, StatusHostLeft, StatusConnectionLost, StatusKicked,
            ErrorInvalidCode, ErrorRoomNotFound, ErrorRoomFull, ErrorMatchInProgress, ErrorNoConnection,
        };
    }
}
