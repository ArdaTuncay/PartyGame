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

        /// <summary>Lobide açılıp kapatılabilecek en fazla mini oyun sayısı (bit maskesi ağda tek int olarak gider).</summary>
        public const int MaxMinigames = 32;

        /// <param name="minigameCount">Maçtaki mini oyun sayısı (F15.1 lobi listesi); 0 ise liste ayarı kapalıdır.</param>
        public LobbyState(int hostId, int minigameCount = 0)
        {
            if (minigameCount < 0 || minigameCount > MaxMinigames)
            {
                throw new ArgumentOutOfRangeException(nameof(minigameCount), minigameCount, $"0-{MaxMinigames} olmalı.");
            }

            HostId = hostId;
            MinigameCount = minigameCount;
            _players.Add(hostId);
        }

        /// <summary>Kaos Kuralları (tur başına rastgele hız/puan kuralı) açık mı? Varsayılan açık.</summary>
        public bool ChaosRules { get; private set; } = true;

        /// <summary>Oda sahibi Kaos Kuralları açar/kapatır. Oda sahibi değilse false.</summary>
        public bool TrySetChaosRules(int requesterId, bool enabled)
        {
            if (requesterId != HostId)
            {
                return false;
            }

            if (ChaosRules != enabled)
            {
                ChaosRules = enabled;
                Changed?.Invoke();
            }

            return true;
        }

        private readonly RuleLevel[] _rules = { RuleLevel.Normal, RuleLevel.Normal, RuleLevel.Normal };

        /// <summary>Takım modu (B2). Açıkken klasik maç tam 4 oyuncuyla başlar.</summary>
        public bool Teams { get; private set; }

        /// <summary>Takım modu klasik modda geçerli: o zaman lobide tam 4 oyuncu gerekir.</summary>
        public bool TeamsApply => Teams;

        /// <summary>Masa haritası seçimi: 0 Kaos Adası, 1 Kaos Gemisi, ... ; <see cref="BoardMapCount"/> = rastgele.</summary>
        public int BoardMap { get; private set; }

        /// <summary>Seçilebilen harita sayısı (rastgele hariç).</summary>
        public int BoardMapCount { get; set; } = 2;

        /// <summary>Oda sahibi masa haritasını sıradakine geçirir (son seçenek "rastgele").</summary>
        public bool TryCycleBoardMap(int requesterId)
        {
            if (requesterId != HostId)
            {
                return false;
            }

            BoardMap = (BoardMap + 1) % (BoardMapCount + 1);
            Changed?.Invoke();
            return true;
        }

        public RuleLevel RuleOf(RuleKind kind) => (int)kind >= 0 && (int)kind < _rules.Length ? _rules[(int)kind] : RuleLevel.Normal;

        /// <summary>Oda sahibi takım modunu açar/kapatır.</summary>
        public bool TrySetTeams(int requesterId, bool enabled)
        {
            if (requesterId != HostId)
            {
                return false;
            }

            if (Teams != enabled)
            {
                Teams = enabled;
                Changed?.Invoke();
            }

            return true;
        }

        /// <summary>Oda sahibi özel kuralın seviyesini seçer (B3).</summary>
        public bool TrySetRule(int requesterId, RuleKind kind, RuleLevel level)
        {
            if (requesterId != HostId || !CustomRules.IsValid(kind, level))
            {
                return false;
            }

            if (_rules[(int)kind] != level)
            {
                _rules[(int)kind] = level;
                Changed?.Invoke();
            }

            return true;
        }

        /// <summary>Maç modu (Klasik / Kaos Turnuvası). Varsayılan Klasik.</summary>
        public MatchMode Mode { get; private set; } = MatchMode.Classic;

        /// <summary>Oda sahibi maç modunu seçer. Oda sahibi değilse ya da geçersiz modda false.</summary>
        public bool TrySetMode(int requesterId, MatchMode mode)
        {
            if (requesterId != HostId || !Enum.IsDefined(typeof(MatchMode), mode))
            {
                return false;
            }

            if (Mode != mode)
            {
                Mode = mode;
                // Mod değişince tur sayısı o modun varsayılanına döner (oda sahibi sonra yine değiştirebilir).
                RoundCount = ClampRounds(mode == MatchMode.Board ? MatchFlowSettings.BoardDefaultRoundCount : MatchFlowSettings.AllowedRoundCounts[0]);
                Changed?.Invoke();
            }

            return true;
        }

        /// <summary>Lobideki mini oyun listesinin uzunluğu.</summary>
        public int MinigameCount { get; }

        /// <summary>Bu sürümde kilitli mini oyunlar (demo; bit i = i. oyun). Kilitliler her zaman kapalıdır.</summary>
        public int LockedMinigameMask { get; private set; }

        /// <summary>Seçilebilen en uzun maç (demoda 5).</summary>
        public int MaxRoundCount { get; private set; } = 15;

        public bool IsMinigameLocked(int index) => index >= 0 && index < 32 && (LockedMinigameMask & (1 << index)) != 0;

        /// <summary>Sürüm kısıtlarını uygular (Aşama D demo): kilitli oyunlar kapanır, tur sayısı sınıra iner.</summary>
        public void ApplyEdition(int lockedMinigameMask, int maxRoundCount)
        {
            LockedMinigameMask = lockedMinigameMask;
            MaxRoundCount = Math.Max(MatchFlowSettings.AllowedRoundCounts[0], maxRoundCount);
            DisabledMinigameMask |= lockedMinigameMask;
            RoundCount = ClampRounds(RoundCount);
            Changed?.Invoke();
        }

        /// <summary>İzin verilen tur sayılarından sınırı aşmayan en büyüğü.</summary>
        private int ClampRounds(int wanted)
        {
            int best = MatchFlowSettings.AllowedRoundCounts[0];
            foreach (int allowed in MatchFlowSettings.AllowedRoundCounts)
            {
                if (allowed <= MaxRoundCount && allowed <= wanted)
                {
                    best = Math.Max(best, allowed);
                }
            }

            return best;
        }

        /// <summary>Kapatılan mini oyunlar (bit i = i. oyun kapalı). 0 = hepsi açık (varsayılan).</summary>
        public int DisabledMinigameMask { get; private set; }

        /// <summary>Bu mini oyun maçta çıkabilir mi? Liste dışındaki numaralar için false.</summary>
        public bool IsMinigameEnabled(int index) =>
            index >= 0 && index < MinigameCount && (DisabledMinigameMask & (1 << index)) == 0;

        /// <summary>Açık mini oyun sayısı.</summary>
        public int EnabledMinigameCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < MinigameCount; i++)
                {
                    if (IsMinigameEnabled(i))
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        /// <summary>
        /// Oda sahibi bir mini oyunu açar ya da kapatır (F15.1 "hepsi / seçilenler"). Son açık oyun kapatılamaz.
        /// Oda sahibi değilse, numara geçersizse ya da son oyun kapatılmak isteniyorsa false.
        /// </summary>
        public bool TrySetMinigameEnabled(int requesterId, int index, bool enabled)
        {
            if (requesterId != HostId || index < 0 || index >= MinigameCount)
            {
                return false;
            }

            if (IsMinigameEnabled(index) == enabled)
            {
                return true;
            }

            if (enabled && IsMinigameLocked(index))
            {
                return false; // Demo: tam sürümde açılır.
            }

            if (!enabled && EnabledMinigameCount <= 1)
            {
                return false;
            }

            DisabledMinigameMask = enabled ? DisabledMinigameMask & ~(1 << index) : DisabledMinigameMask | (1 << index);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Oda sahibi bütün mini oyunları yeniden açar ("hepsi").</summary>
        public bool TryEnableAllMinigames(int requesterId)
        {
            if (requesterId != HostId)
            {
                return false;
            }

            if (DisabledMinigameMask != LockedMinigameMask)
            {
                DisabledMinigameMask = LockedMinigameMask;
                Changed?.Invoke();
            }

            return true;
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
        public bool CanStart => _players.Count >= MatchFlowSettings.MinPlayers && _players.All(_ready.Contains) &&
                                (!TeamsApply || _players.Count == TeamRanking.RequiredPlayers);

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
            if (requesterId != HostId || !MatchFlowSettings.IsAllowedRoundCount(roundCount) || roundCount > MaxRoundCount)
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
