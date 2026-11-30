namespace Kaos.Match
{
    /// <summary>Bir oyuncunun bir turdaki sırası ve kazandığı puan.</summary>
    public readonly struct PlayerPlacement
    {
        public readonly int PlayerId;
        public readonly int Place;
        public readonly int Points;

        /// <param name="pointsMultiplier">Kaos Kuralı "çifte puan" gibi puan çarpanı (varsayılan 1).</param>
        public PlayerPlacement(int playerId, int place, int pointsMultiplier = 1)
        {
            PlayerId = playerId;
            Place = place;
            Points = PointsTable.PointsFor(place) * pointsMultiplier;
        }

        public override string ToString() => $"P{PlayerId}: {Place}. ({Points} puan)";
    }

    /// <summary>Bir oyuncunun elendiği an. Ağda "an" = tick; aynı tick'te elenenler aynı sırayı paylaşır.</summary>
    public readonly struct EliminationRecord
    {
        public readonly int PlayerId;
        public readonly int Tick;

        public EliminationRecord(int playerId, int tick)
        {
            PlayerId = playerId;
            Tick = tick;
        }
    }
}
