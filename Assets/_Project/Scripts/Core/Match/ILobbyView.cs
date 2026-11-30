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
        /// <summary>Bir şey değişince (oyuncu, hazır, tur sayısı, bot ayarı).</summary>
        event Action Changed;

        int HostId { get; }
        int RoundCount { get; }

        /// <summary>Lobideki oyuncular, katılma sırasıyla (oda sahibi ilk).</summary>
        IReadOnlyList<int> Players { get; }

        int BotCount { get; }
        BotLevel BotLevel { get; }
        bool IsReady(int playerId);
    }
}
