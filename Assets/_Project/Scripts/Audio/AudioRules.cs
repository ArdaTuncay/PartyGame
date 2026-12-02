using Kaos.Match;

namespace Kaos.Audio
{
    /// <summary>Oyunun hangi bölümünde olunduğu (müzik seçimi için).</summary>
    public enum AudioContext
    {
        MainMenu,
        Training,
        Lobby,
        Match,
    }

    /// <summary>Ses kuralları (F11.6): müzik seçimi, tekrar bekleme, ses düzeyi. Unity'ye bağlı değildir (testli).</summary>
    public static class AudioRules
    {
        /// <summary>Maçta oyunlar sırayla bu parçaları çalar (aynı oyun hep aynı parça; arka arkaya iki oyun farklı).</summary>
        public static readonly MusicId[] GameTracks = { MusicId.Game1, MusicId.Game2, MusicId.Game3 };

        public static MusicId MusicFor(AudioContext context, MatchState state, int minigameIndex)
        {
            switch (context)
            {
                case AudioContext.MainMenu:
                    return MusicId.Menu;
                case AudioContext.Training:
                case AudioContext.Lobby:
                    return MusicId.Lobby;
            }

            switch (state)
            {
                case MatchState.Lobby:
                    return MusicId.Lobby;
                case MatchState.Board:
                    return MusicId.Lobby; // Kaos Turnuvası masası: sakin lobi müziği, mini oyunda hareketli parça.
                case MatchState.Final:
                    return MusicId.Lobby; // Zafer müziği ayrı bir kısa ses (Victory) olarak çalar, sonra lobi müziği.
                default:
                    int i = minigameIndex < 0 ? 0 : minigameIndex % GameTracks.Length;
                    return GameTracks[i];
            }
        }

        /// <summary>Ses son çalınışından bu yana bekleme süresini doldurdu mu?</summary>
        public static bool CooldownOver(float now, float lastPlayed, float cooldown) => now - lastPlayed >= cooldown;

        /// <summary>Ayar ve kayıt ses düzeyinin çarpımı (0-1).</summary>
        public static float Volume(float entryVolume, float categoryVolume)
        {
            float v = entryVolume * categoryVolume;
            return v < 0f ? 0f : (v > 1f ? 1f : v);
        }

        /// <summary>Uzaktaki 3B ses için düzey: yakında tam, <paramref name="maxDistance"/>'ta sıfır (yumuşak düşüş).</summary>
        public static float DistanceFalloff(float distance, float fullDistance, float maxDistance)
        {
            if (distance <= fullDistance)
            {
                return 1f;
            }

            if (distance >= maxDistance || maxDistance <= fullDistance)
            {
                return 0f;
            }

            float t = (distance - fullDistance) / (maxDistance - fullDistance);
            return (1f - t) * (1f - t);
        }
    }
}
