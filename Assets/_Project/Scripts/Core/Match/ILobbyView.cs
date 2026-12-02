using System;
using System.Collections.Generic;
using Kaos.Bots;

namespace Kaos.Match
{
    /// <summary>
    /// Lobi ekranının okuduğu bilgiler. Ağsız denemede LobbyState'in kendisi; ağda host'un lobisinin
    /// istemcilere gelen aynası (Kaos.Network.Match.NetworkLobbyView). Ekran yalnızca okur, kararları host verir.
    /// </summary>
    public interface ILobbyView
    {
        /// <summary>Bir şey değişince (oyuncu, hazır, tur sayısı, bot ayarı, mini oyun listesi).</summary>
        event Action Changed;

        int HostId { get; }
        int RoundCount { get; }

        /// <summary>Lobideki oyuncular, katılma sırasıyla (oda sahibi ilk).</summary>
        IReadOnlyList<int> Players { get; }

        int BotCount { get; }
        BotLevel BotLevel { get; }
        bool IsReady(int playerId);

        /// <summary>Kaos Kuralları açık mı?</summary>
        bool ChaosRules { get; }

        /// <summary>Maç modu: Klasik ya da Kaos Turnuvası (masa).</summary>
        MatchMode Mode { get; }

        /// <summary>Takım modu (2v2) açık mı? Yalnızca klasik modda ve 4 oyuncuyla uygulanır.</summary>
        bool Teams { get; }

        /// <summary>Masa haritası seçimi (son değer = rastgele).</summary>
        int BoardMap { get; }

        /// <summary>Özel kural seviyesi (yerçekimi, hız, süre).</summary>
        RuleLevel RuleOf(RuleKind kind);

        /// <summary>Lobideki mini oyun listesinin uzunluğu (0 = liste ayarı yok).</summary>
        int MinigameCount { get; }

        /// <summary>Bu mini oyun maçta çıkabilir mi (oda sahibi kapatmadıysa)?</summary>
        bool IsMinigameEnabled(int index);

        /// <summary>Bu mini oyun bu sürümde kilitli mi (demo)? Kilitli oyun açılamaz.</summary>
        bool IsMinigameLocked(int index);

        /// <summary>Seçilebilen en uzun maç (demoda 5, tam sürümde 15).</summary>
        int MaxRoundCount { get; }
    }
}
