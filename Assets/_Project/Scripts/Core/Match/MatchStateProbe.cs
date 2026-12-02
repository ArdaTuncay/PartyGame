namespace Kaos.Match
{
    /// <summary>
    /// Ağ katmanına bağlı olmayan sistemlerin (ör. Twitch oylaması, C2) maçın durumunu okuyabilmesi için küçük bir pencere.
    /// Ağdaki maç yöneticisi her karede yazar; oturum yokken <see cref="InSession"/> false.
    /// </summary>
    public static class MatchStateProbe
    {
        public static bool InSession { get; set; }
        public static MatchState Current { get; set; } = MatchState.Lobby;
    }
}
