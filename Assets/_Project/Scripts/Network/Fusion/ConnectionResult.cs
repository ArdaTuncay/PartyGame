using Fusion;

namespace Kaos.Network
{
    /// <summary>Oda kurma / katılma denemesinin sonucu.</summary>
    public readonly struct ConnectionResult
    {
        public bool Ok { get; }

        /// <summary>Başarılıysa odanın 6 haneli kodu (tek başına modda null).</summary>
        public string RoomCode { get; }

        /// <summary>Başarısızsa nedeni.</summary>
        public ShutdownReason Reason { get; }

        private ConnectionResult(bool ok, string roomCode, ShutdownReason reason)
        {
            Ok = ok;
            RoomCode = roomCode;
            Reason = reason;
        }

        public static ConnectionResult Success(string roomCode) => new ConnectionResult(true, roomCode, ShutdownReason.Ok);

        public static ConnectionResult Failure(ShutdownReason reason) => new ConnectionResult(false, null, reason);
    }
}
