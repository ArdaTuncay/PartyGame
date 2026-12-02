using System;
using System.Collections.Generic;
using Kaos.Bots;
using Kaos.Match;

namespace Kaos.Network.Match
{
    /// <summary>
    /// Host'un lobisinin herkesteki aynası (F04 Adım 7): MatchManager'ın [Networked] lobi alanlarından okur.
    /// LobbyScreen bunu ağsız LobbyState gibi gösterir. Refresh her karede çağrılır; bir şey değiştiyse Changed yayınlanır.
    /// </summary>
    public sealed class NetworkLobbyView : ILobbyView
    {
        private readonly List<int> _players = new List<int>();
        private readonly HashSet<int> _ready = new HashSet<int>();
        private int _signature = int.MinValue;

        public event Action Changed;

        public int HostId { get; private set; }
        public int RoundCount { get; private set; } = MatchFlowSettings.AllowedRoundCounts[0];
        public IReadOnlyList<int> Players => _players;
        public int BotCount { get; private set; }
        public BotLevel BotLevel { get; private set; } = BotLevel.Medium;

        public bool IsReady(int playerId) => _ready.Contains(playerId);

        public int MinigameCount { get; private set; }

        public bool ChaosRules { get; private set; } = true;

        public MatchMode Mode { get; private set; } = MatchMode.Classic;

        public bool Teams { get; private set; }

        public int BoardMap { get; private set; }

        public int MaxRoundCount { get; private set; } = 15;

        private int _lockedMinigames;

        public bool IsMinigameLocked(int index) => index >= 0 && index < 32 && (_lockedMinigames & (1 << index)) != 0;

        private readonly RuleLevel[] _rules = { RuleLevel.Normal, RuleLevel.Normal, RuleLevel.Normal };

        public RuleLevel RuleOf(RuleKind kind) => (int)kind >= 0 && (int)kind < _rules.Length ? _rules[(int)kind] : RuleLevel.Normal;

        private int _disabledMinigames;

        public bool IsMinigameEnabled(int index) =>
            index >= 0 && index < MinigameCount && (_disabledMinigames & (1 << index)) == 0;

        /// <summary>Ağ alanlarını okur; değişiklik varsa Changed.</summary>
        public void Refresh(MatchManager match)
        {
            int signature = Hash(match);
            if (signature == _signature)
            {
                return;
            }

            _signature = signature;
            HostId = match.LobbyHostId;
            RoundCount = match.LobbyRoundCount;
            BotLevel = match.LobbyBotLevel;
            MinigameCount = Math.Min(match.Minigames.Count, LobbyState.MaxMinigames);
            _disabledMinigames = match.LobbyDisabledMinigames;
            ChaosRules = match.LobbyChaosRules;
            Mode = match.LobbyMode;
            Teams = match.LobbyTeams;
            BoardMap = match.LobbyBoardMap;
            _lockedMinigames = match.LobbyLockedMinigames;
            MaxRoundCount = match.LobbyMaxRounds;
            for (int k = 0; k < _rules.Length; k++)
            {
                _rules[k] = match.LobbyRule((RuleKind)k);
            }
            _players.Clear();
            _ready.Clear();
            BotCount = 0;
            for (int i = 0; i < MatchManager.MaxSlots; i++)
            {
                int id = match.PlayerInSlot(i);
                if (id == 0)
                {
                    continue;
                }

                _players.Add(id);
                if (match.IsSlotReady(i))
                {
                    _ready.Add(id);
                }

                if (id >= LobbyState.FirstBotId)
                {
                    BotCount++;
                }
            }

            Changed?.Invoke();
        }

        private static int Hash(MatchManager match)
        {
            unchecked
            {
                int h = match.LobbyHostId * 31 + match.LobbyRoundCount;
                h = h * 31 + (int)match.LobbyBotLevel;
                h = h * 31 + match.LobbyDisabledMinigames;
                h = h * 31 + (match.LobbyChaosRules ? 1 : 0);
                h = h * 31 + (int)match.LobbyMode;
                h = h * 31 + (match.LobbyTeams ? 1 : 0);
                h = h * 31 + match.LobbyBoardMap;
                h = h * 31 + match.LobbyLockedMinigames;
                h = h * 31 + match.LobbyMaxRounds;
                for (int k = 0; k < CustomRules.KindCount; k++)
                {
                    h = h * 31 + (int)match.LobbyRule((RuleKind)k);
                }
                for (int i = 0; i < MatchManager.MaxSlots; i++)
                {
                    h = h * 31 + match.PlayerInSlot(i);
                    h = h * 2 + (match.IsSlotReady(i) ? 1 : 0);
                }

                return h;
            }
        }
    }
}
