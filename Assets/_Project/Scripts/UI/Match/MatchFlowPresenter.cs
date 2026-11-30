using System;
using System.Collections.Generic;
using System.Linq;
using Kaos.Match;
using Kaos.Minigames;
using UnityEngine;

namespace Kaos.UI
{
    /// <summary>
    /// MatchFlow'un durumunu MatchFlowScreens ekranlarına çevirir: durum değişince doğru ekranı açar,
    /// geri sayımda her kare sayıyı günceller. Akışa karar vermez, yalnızca gösterir.
    /// Fusion gelince istemciler aynı ekranları ağdaki [Networked] durumdan açacak.
    /// </summary>
    public sealed class MatchFlowPresenter : IDisposable
    {
        private readonly MatchFlow _flow;
        private readonly IReadOnlyList<MinigameDefinition> _minigames;
        private readonly MatchFlowScreens _screens;

        public MatchFlowPresenter(MatchFlow flow, IReadOnlyList<MinigameDefinition> minigames, MatchFlowScreens screens)
        {
            _flow = flow ?? throw new ArgumentNullException(nameof(flow));
            _minigames = minigames ?? throw new ArgumentNullException(nameof(minigames));
            _screens = screens != null ? screens : throw new ArgumentNullException(nameof(screens));
            _flow.StateChanged += OnStateChanged;
            Present();
        }

        public void Dispose()
        {
            _flow.StateChanged -= OnStateChanged;
        }

        /// <summary>Her karede çağrılır: geri sayım sayısını günceller.</summary>
        public void Refresh()
        {
            if (_flow.State == MatchState.Countdown)
            {
                int number = CountdownNumber(_flow.StateTimeRemaining);
                if (number != _screens.CountdownNumber || _screens.CurrentScreen != MatchScreen.Countdown)
                {
                    _screens.ShowCountdown(number);
                }
            }
        }

        /// <summary>Kalan süreden ekranda görünecek sayı: 3,0-2,01 → 3; 2,0-1,01 → 2; 1,0-0 → 1.</summary>
        internal static int CountdownNumber(float secondsLeft)
        {
            return Mathf.Max(1, Mathf.CeilToInt(secondsLeft));
        }

        private void OnStateChanged(MatchState previous, MatchState next) => Present();

        private void Present()
        {
            _screens.SetModifier(_flow.CurrentModifier);
            switch (_flow.State)
            {
                case MatchState.Lobby:
                    _screens.HideAll();
                    break;
                case MatchState.Intro:
                    _screens.ShowIntro(_minigames[_flow.CurrentMinigame], _flow.RoundIndex + 1, _flow.RoundCount,
                        _flow.IsTiebreakerRound, _flow.StateTimeRemaining);
                    break;
                case MatchState.Countdown:
                    _screens.ShowCountdown(CountdownNumber(_flow.StateTimeRemaining));
                    break;
                case MatchState.Playing:
                    _screens.ShowPlaying();
                    break;
                case MatchState.RoundResult:
                    _screens.ShowRoundResult(_flow.LastRoundResult);
                    break;
                case MatchState.Scoreboard:
                    _screens.ShowScoreboard(_flow.Scoreboard.Standings(), _flow.LastRoundResult);
                    break;
                case MatchState.Tiebreaker:
                    var tied = new HashSet<int>(_flow.Participants);
                    _screens.ShowTiebreaker(_flow.Scoreboard.Standings().Where(s => tied.Contains(s.PlayerId)).ToList());
                    break;
                case MatchState.Final:
                    _screens.ShowFinal(_flow.FinalStandings());
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(_flow.State), _flow.State, null);
            }
        }
    }
}
