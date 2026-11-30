using System;
using System.Collections.Generic;
using System.Linq;
using Kaos.Bots;

namespace Kaos.Match
{
    /// <summary>
    /// Lobi kuralları (F04 Adım 7, vizyon Bölüm 3): oda sahibi tur sayısını (5/10/15) seçer, oyuncular "Hazır" der,
    /// 2-4 oyuncunun hepsi hazır olunca maç başlayabilir. Unity'ye ve ağa bağlı değildir; ağda yalnızca host işletir,
    /// istemcilerin istekleri (tur seçimi, hazır) host'a gelir ve burada denetlenir.
    /// Botlar (F08 Adım 6): oda sahibi boş koltukları botla doldurur ve bot zorluğunu seçer; botlar hep hazırdır.
    /// Lobi botlarla doluyken bir insan katılırsa son eklenen bot ona yer açar.
    /// </summary>
    public sealed class LobbyState : ILobbyView
    {
        private readonly List<int> _players = new List<int>();
        private readonly HashSet<int> _ready = new HashSet<int>();
        private readonly HashSet<int> _bots = new HashSet<int>();

        /// <summary>Bot kimlikleri bu sayıdan başlar; insan oyuncu kimlikleri bunun altında kalmalıdır.</summary>
        public const int FirstBotId = 1001;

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

        /// <summary>Bir insan katılabilir mi? Boş koltuk ya da ona yer açacak bir bot varsa evet.</summary>
        public bool HasRoomForHuman => !IsFull || _bots.Count > 0;

        /// <summary>Lobideki bot sayısı.</summary>
        public int BotCount => _bots.Count;

        /// <summary>Oda sahibinin seçtiği bot zorluğu; lobideki bütün botlar bu seviyede oynar.</summary>
        public BotLevel BotLevel { get; private set; } = BotLevel.Medium;

        public bool IsBot(int playerId) => _bots.Contains(playerId);

        /// <summary>Herkes hazır ve en az 2 oyuncu var mı?</summary>
        public bool CanStart => _players.Count >= MatchFlowSettings.MinPlayers && _players.All(_ready.Contains);

        public bool IsReady(int playerId) => _ready.Contains(playerId);

        /// <summary>
        /// İnsan oyuncu lobiye katılır; hazır değil olarak başlar. Lobi doluysa ve bot varsa son eklenen bot ona yer açar.
        /// </summary>
        public void AddPlayer(int playerId)
        {
            if (playerId >= FirstBotId)
            {
                throw new ArgumentOutOfRangeException(nameof(playerId), $"İnsan oyuncu kimliği {FirstBotId} altında olmalı.");
            }

            if (_players.Contains(playerId))
            {
                throw new ArgumentException($"Oyuncu {playerId} zaten lobide.", nameof(playerId));
            }

            if (!HasRoomForHuman)
            {
                throw new InvalidOperationException("Lobi dolu (en fazla 4 oyuncu).");
            }

            if (IsFull)
            {
                RemoveBotSilently(_players.Last(_bots.Contains));
            }

            _players.Add(playerId);
            Changed?.Invoke();
        }

        /// <summary>Oda sahibi boş bir koltuğa bot ekler. Oda sahibi değilse ya da lobi doluysa false.</summary>
        public bool TryAddBot(int requesterId)
        {
            if (requesterId != HostId || IsFull)
            {
                return false;
            }

            AddBotSilently();
            Changed?.Invoke();
            return true;
        }

        /// <summary>Oda sahibi bütün boş koltukları botla doldurur. Oda sahibi değilse false.</summary>
        public bool TryFillWithBots(int requesterId)
        {
            if (requesterId != HostId)
            {
                return false;
            }

            if (!IsFull)
            {
                while (!IsFull)
                {
                    AddBotSilently();
                }

                Changed?.Invoke();
            }

            return true;
        }

        /// <summary>Oda sahibi bütün botları lobiden çıkarır. Oda sahibi değilse false.</summary>
        public bool TryRemoveBots(int requesterId)
        {
            if (requesterId != HostId)
            {
                return false;
            }

            if (_bots.Count > 0)
            {
                foreach (int bot in _bots.ToList())
                {
                    RemoveBotSilently(bot);
                }

                Changed?.Invoke();
            }

            return true;
        }

        /// <summary>Bot zorluğunu değiştirir. Yalnızca oda sahibi.</summary>
        public bool TrySetBotLevel(int requesterId, BotLevel level)
        {
            if (requesterId != HostId || !Enum.IsDefined(typeof(BotLevel), level))
            {
                return false;
            }

            if (BotLevel != level)
            {
                BotLevel = level;
                Changed?.Invoke();
            }

            return true;
        }

        private void AddBotSilently()
        {
            int id = FirstBotId;
            while (_players.Contains(id))
            {
                id++;
            }

            _players.Add(id);
            _bots.Add(id);
            _ready.Add(id); // Botlar hep hazır.
        }

        private void RemoveBotSilently(int botId)
        {
            _players.Remove(botId);
            _bots.Remove(botId);
            _ready.Remove(botId);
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
                _bots.Remove(playerId);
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

        /// <summary>Oyuncunun hazır durumunu ayarlar. Lobide olmayan oyuncu ya da bot (hep hazır) için false döner.</summary>
        public bool SetReady(int playerId, bool ready)
        {
            if (!_players.Contains(playerId) || _bots.Contains(playerId))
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

        /// <summary>Maç bitip lobiye dönülünce insanlar yeniden "hazır değil" olur; botlar hazır kalır.</summary>
        public void ResetReady()
        {
            if (_ready.RemoveWhere(id => !_bots.Contains(id)) > 0)
            {
                Changed?.Invoke();
            }
        }
    }
}
