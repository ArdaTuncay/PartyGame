using System;
using System.Collections.Generic;
using System.Linq;

namespace Kaos.Match
{
    /// <summary>
    /// Lobi kuralları (F04 Adım 7, vizyon Bölüm 3): oda sahibi tur sayısını (5/10/15) seçer, oyuncular "Hazır" der,
    /// 2-4 oyuncunun hepsi hazır olunca maç başlayabilir. Unity'ye ve ağa bağlı değildir; ağda yalnızca host işletir,
    /// istemcilerin istekleri (tur seçimi, hazır) host'a gelir ve burada denetlenir.
    /// </summary>
    public sealed class LobbyState
    {
        private readonly List<int> _players = new List<int>();
        private readonly HashSet<int> _ready = new HashSet<int>();

        public LobbyState(int hostId)
        {
            HostId = hostId;
            _players.Add(hostId);
        }

        /// <summary>Lobide bir şey değişince (oyuncu, hazır, tur sayısı).</summary>
        public event Action Changed;

        public int HostId { get; }

        public int RoundCount { get; private set; } = MatchFlowSettings.AllowedRoundCounts[0];

        /// <summary>Lobideki oyuncular, katılma sırasıyla (oda sahibi ilk).</summary>
        public IReadOnlyList<int> Players => _players;

        public bool IsFull => _players.Count >= MatchFlowSettings.MaxPlayers;

        /// <summary>Herkes hazır ve en az 2 oyuncu var mı?</summary>
        public bool CanStart => _players.Count >= MatchFlowSettings.MinPlayers && _players.All(_ready.Contains);

        public bool IsReady(int playerId) => _ready.Contains(playerId);

        /// <summary>Oyuncu (insan ya da bot) lobiye katılır; hazır değil olarak başlar.</summary>
        public void AddPlayer(int playerId)
        {
            if (_players.Contains(playerId))
            {
                throw new ArgumentException($"Oyuncu {playerId} zaten lobide.", nameof(playerId));
            }

            if (IsFull)
            {
                throw new InvalidOperationException("Lobi dolu (en fazla 4 oyuncu).");
            }

            _players.Add(playerId);
            Changed?.Invoke();
        }

        /// <summary>Oyuncu lobiden ayrılır. Oda sahibi ayrılamaz: oda sahibi çıkınca oda kapanır (karar: host çıkarsa maç biter).</summary>
        public void RemovePlayer(int playerId)
        {
            if (playerId == HostId)
            {
                throw new InvalidOperationException("Oda sahibi lobiden çıkarılamaz; oda kapanır.");
            }

            if (_players.Remove(playerId))
            {
                _ready.Remove(playerId);
                Changed?.Invoke();
            }
        }

        /// <summary>Tur sayısını değiştirir. Yalnızca oda sahibi ve yalnızca 5/10/15 kabul edilir.</summary>
        public bool TrySetRoundCount(int requesterId, int roundCount)
        {
            if (requesterId != HostId || !MatchFlowSettings.IsAllowedRoundCount(roundCount))
            {
                return false;
            }

            if (RoundCount != roundCount)
            {
                RoundCount = roundCount;
                Changed?.Invoke();
            }

            return true;
        }

        /// <summary>Oyuncunun hazır durumunu ayarlar. Lobide olmayan oyuncu için false döner.</summary>
        public bool SetReady(int playerId, bool ready)
        {
            if (!_players.Contains(playerId))
            {
                return false;
            }

            bool changed = ready ? _ready.Add(playerId) : _ready.Remove(playerId);
            if (changed)
            {
                Changed?.Invoke();
            }

            return true;
        }

        /// <summary>Maç bitip lobiye dönülünce herkes yeniden "hazır değil" olur.</summary>
        public void ResetReady()
        {
            if (_ready.Count > 0)
            {
                _ready.Clear();
                Changed?.Invoke();
            }
        }
    }
}
