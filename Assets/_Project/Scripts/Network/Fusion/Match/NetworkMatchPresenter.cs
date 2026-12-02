using System.Collections.Generic;
using System.Linq;
using Kaos.Match;
using Kaos.UI;
using UnityEngine;

namespace Kaos.Network.Match
{
    /// <summary>
    /// Maç akışı ekranlarını (MatchFlowScreens) ağdaki MatchManager durumuna bağlar. Her bilgisayarda çalışır;
    /// yalnızca okur. Final ekranındaki düğmeler yalnızca oda sahibinde iş görür.
    /// (Ağsız sürümü MatchFlowPresenter; ikisi aynı ekranları kullanır.)
    /// </summary>
    public sealed class NetworkMatchPresenter : MonoBehaviour
    {
        [SerializeField] private MatchFlowScreens screens;

        private MatchState _shownState = (MatchState)(-1);
        private int _shownRound = int.MinValue;
        private bool _shownTiebreaker;
        private int _shownCountdown;
        private int _shownEliminatedPlace;

        private void Awake()
        {
            if (screens == null)
            {
                Debug.LogError("NetworkMatchPresenter: Inspector'da bağlanmamış alan var.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            screens.PlayAgainRequested += OnPlayAgain;
            screens.LobbyRequested += OnBackToLobby;
            screens.SetRemainingTimeSource(() =>
            {
                MinigameBase minigame = MatchManager.ActiveMinigame;
                return minigame != null ? minigame.RemainingSeconds : -1f;
            });
        }

        private void OnDisable()
        {
            screens.PlayAgainRequested -= OnPlayAgain;
            screens.LobbyRequested -= OnBackToLobby;
            screens.SetRemainingTimeSource(null);
        }

        private void LateUpdate()
        {
            MatchManager match = MatchManager.Instance;
            if (match == null || match.Object == null || !match.Object.IsValid)
            {
                if (_shownState != MatchState.Lobby)
                {
                    screens.HideAll();
                    _shownState = MatchState.Lobby;
                }

                return;
            }

            MatchState state = match.State;
            int countdown = state == MatchState.Countdown ? CountdownNumber(match.StateTimeRemaining) : 0;
            int eliminatedPlace = state == MatchState.Playing ? LocalEliminationPlace(match) : 0;
            if (state == _shownState && match.RoundIndex == _shownRound && match.IsTiebreakerRound == _shownTiebreaker &&
                countdown == _shownCountdown && eliminatedPlace == _shownEliminatedPlace)
            {
                return;
            }

            _shownEliminatedPlace = eliminatedPlace;

            _shownState = state;
            _shownRound = match.RoundIndex;
            _shownTiebreaker = match.IsTiebreakerRound;
            _shownCountdown = countdown;
            Present(match, state, countdown);
        }

        private void Present(MatchManager match, MatchState state, int countdown)
        {
            screens.SetModifier(match.CurrentModifier);
            screens.SetBoardMode(match.ActiveMode == MatchMode.Board);
            switch (state)
            {
                case MatchState.Intro:
                    if (match.CurrentDefinition != null)
                    {
                        screens.ShowIntro(match.CurrentDefinition, match.RoundIndex + 1, match.RoundCount, match.IsTiebreakerRound,
                            match.StateTimeRemaining);
                    }

                    break;
                case MatchState.Countdown:
                    screens.ShowCountdown(countdown);
                    break;
                case MatchState.Playing:
                    if (_shownEliminatedPlace > 0)
                    {
                        screens.ShowEliminated(_shownEliminatedPlace);
                    }
                    else
                    {
                        screens.ShowPlaying();
                    }

                    break;
                case MatchState.RoundResult:
                    screens.ShowRoundResult(match.LastRoundResult());
                    break;
                case MatchState.Scoreboard:
                    screens.ShowScoreboard(match.Standings(), match.LastRoundResult());
                    break;
                case MatchState.Tiebreaker:
                    var tied = new HashSet<int>(match.Participants);
                    screens.ShowTiebreaker(match.Standings().Where(s => tied.Contains(s.PlayerId)).ToList());
                    break;
                case MatchState.Final:
                    screens.ShowFinal(match.Standings());
                    screens.ShowAwards(match.Awards());
                    break;
                default:
                    screens.HideAll();
                    break;
            }
        }

        /// <summary>Bu bilgisayarın oyuncusu bu turda elendiyse sırası, değilse 0.</summary>
        private static int LocalEliminationPlace(MatchManager match)
        {
            MinigameBase minigame = MatchManager.ActiveMinigame;
            return minigame != null && match.Runner != null
                ? minigame.EliminationPlaceOf(match.Runner.LocalPlayer.PlayerId)
                : 0;
        }

        /// <summary>Geri sayımda gösterilecek sayı: kalan 2,4 sn → 3.</summary>
        private static int CountdownNumber(float remaining) => Mathf.Max(1, Mathf.CeilToInt(remaining));

        private static void OnPlayAgain()
        {
            MatchManager match = MatchManager.Instance;
            if (match != null)
            {
                match.TryPlayAgain();
            }
        }

        private static void OnBackToLobby()
        {
            MatchManager match = MatchManager.Instance;
            if (match != null)
            {
                match.TryReturnToLobby();
            }
        }
    }
}
