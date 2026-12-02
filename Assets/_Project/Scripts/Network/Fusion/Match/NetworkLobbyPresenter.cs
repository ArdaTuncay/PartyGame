using System.Linq;
using Kaos.Match;
using Kaos.UI;
using UnityEngine;

namespace Kaos.Network.Match
{
    /// <summary>
    /// Lobi ekranını (LobbyScreen) ağa bağlar (F04 Adım 7). Maç lobideyken ve merkez sahnede herkesin ekranında görünür;
    /// tur sayısı, hazır, bot düğmeleri istek olarak host'a gider (RPC), host karar verip aynalar.
    /// Herkes hazır olunca maçı host başlatır. Oda sahibi olmayanın sahip düğmeleri kapalıdır (LobbyScreen).
    /// </summary>
    public sealed class NetworkLobbyPresenter : MonoBehaviour
    {
        [SerializeField] private LobbyScreen screen;

        private readonly NetworkLobbyView _view = new NetworkLobbyView();
        private string[] _minigameKeys;

        private void Awake()
        {
            if (screen == null)
            {
                Debug.LogError("NetworkLobbyPresenter: Inspector'da bağlanmamış alan var.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            screen.RoundCountChosen += OnRoundCountChosen;
            screen.ReadyToggled += OnReadyToggled;
            screen.BotsToggled += OnBotsToggled;
            screen.BotLevelCycled += OnBotLevelCycled;
            screen.MinigameToggled += OnMinigameToggled;
            screen.ChaosToggled += OnChaosToggled;
            screen.ModeToggled += OnModeToggled;
            screen.TeamsToggled += OnTeamsToggled;
            screen.RuleCycled += OnRuleCycled;
            screen.BoardMapCycled += OnBoardMapCycled;
            screen.KickRequested += OnKickRequested;
        }

        private void OnDisable()
        {
            screen.RoundCountChosen -= OnRoundCountChosen;
            screen.ReadyToggled -= OnReadyToggled;
            screen.BotsToggled -= OnBotsToggled;
            screen.BotLevelCycled -= OnBotLevelCycled;
            screen.MinigameToggled -= OnMinigameToggled;
            screen.ChaosToggled -= OnChaosToggled;
            screen.ModeToggled -= OnModeToggled;
            screen.TeamsToggled -= OnTeamsToggled;
            screen.RuleCycled -= OnRuleCycled;
            screen.BoardMapCycled -= OnBoardMapCycled;
            screen.KickRequested -= OnKickRequested;
        }

        private void LateUpdate()
        {
            MatchManager match = ReadyMatch();
            bool show = match != null && match.State == MatchState.Lobby && !match.Runner.IsSceneManagerBusy;
            if (!show)
            {
                if (screen.IsVisible)
                {
                    screen.Hide();
                }

                return;
            }

            if (_minigameKeys == null)
            {
                _minigameKeys = match.Minigames.Take(LobbyState.MaxMinigames)
                    .Select(d => d != null ? d.NameKey : string.Empty).ToArray();
                screen.SetMinigames(_minigameKeys);
            }

            _view.Refresh(match);
            screen.SetRoomCode(ConnectionManager.Instance != null ? ConnectionManager.Instance.RoomCodeValue : null);
            if (!screen.IsVisible)
            {
                screen.Show(_view, match.Runner.LocalPlayer.PlayerId);
            }
        }

        private static MatchManager ReadyMatch()
        {
            MatchManager match = MatchManager.Instance;
            return match != null && match.Object != null && match.Object.IsValid && match.Runner != null ? match : null;
        }

        private static void OnRoundCountChosen(int rounds) => ReadyMatch()?.RPC_SetRoundCount(rounds);

        private static void OnReadyToggled(bool ready) => ReadyMatch()?.RPC_SetReady(ready);

        private static void OnBotsToggled() => ReadyMatch()?.RPC_ToggleBots();

        private static void OnBotLevelCycled() => ReadyMatch()?.RPC_CycleBotLevel();

        private static void OnMinigameToggled(int index) => ReadyMatch()?.RPC_ToggleMinigame(index);

        private static void OnChaosToggled() => ReadyMatch()?.RPC_ToggleChaosRules();

        private static void OnModeToggled() => ReadyMatch()?.RPC_ToggleMode();

        private static void OnTeamsToggled() => ReadyMatch()?.RPC_ToggleTeams();

        private static void OnRuleCycled(RuleKind kind) => ReadyMatch()?.RPC_CycleRule((int)kind);

        private static void OnBoardMapCycled() => ReadyMatch()?.RPC_CycleBoardMap();

        private static void OnKickRequested(int playerId) => ReadyMatch()?.RPC_KickPlayer(playerId);
    }
}
