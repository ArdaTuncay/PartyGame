namespace Kaos.Network
{
    /// <summary>
    /// Antrenman oturumu (F17.1): ana menüdeki "Antrenman" tek başına, maçsız bir oturumdur. Bu sırada maç yöneticisi doğmaz
    /// (lobi ve maç ekranları çıkmaz), karakter antrenman sahnesinde doğar. Bağlantı kapanınca kendiliğinden sıfırlanır.
    /// </summary>
    public static class TrainingSession
    {
        /// <summary>Antrenman sahnesi (Build listesinde olmalı).</summary>
        public const string ScenePath = "Assets/_Project/Scenes/Antrenman.unity";

        public static bool Active { get; set; }
    }
}
