using System.Collections.Generic;
using System.Linq;
using Kaos.Match;
using Kaos.Minigames;
using UnityEngine;

namespace Kaos.UI
{
    /// <summary>
    /// Ağsız akış denemesi (geçici, F04 Adım 6-7). Lobiyle başlar: yerel oyuncu "Oyuncu 1" (oda sahibi),
    /// diğerleri hep hazır bekleyen yer tutucular. Herkes hazır olunca MatchFlow bu bilgisayarda çalışır ve
    /// "Boş Arena" gibi davranır: mini oyunun süresi dolunca rastgele bir sıralama bildirir (ara sıra beraberlik de çıkar).
    /// Gerçek oyunda bu işi ağda host'taki MatchManager ve mini oyunun kendisi yapacak; bu betik o zaman silinir.
    /// </summary>
    public sealed class MatchFlowDemo : MonoBehaviour
    {
        private const int LocalPlayerId = 1;

        [SerializeField] private MatchFlowSettings settings;
        [SerializeField] private MinigameDefinition[] minigames;
        [SerializeField] private MatchFlowScreens screens;
        [SerializeField] private LobbyScreen lobbyScreen;

        [Range(MatchFlowSettings.MinPlayers, MatchFlowSettings.MaxPlayers)]
        [SerializeField] private int playerCount = 4;

        [Tooltip("Süre sınırı olmayan mini oyunlarda sonucun kaç saniye sonra geleceği.")]
        [Min(0.1f)] [SerializeField] private float fallbackRoundSeconds = 5f;

        private MatchFlow _flow;
        private LobbyState _lobby;
        private MatchFlowPresenter _presenter;
        private System.Random _random;
        private float _playingSeconds;

        /// <summary>Çalışan akış ve lobi (testler için).</summary>
        internal MatchFlow Flow => _flow;
        internal LobbyState Lobby => _lobby;

        private void Start()
        {
            if (settings == null || screens == null || lobbyScreen == null || minigames == null ||
                minigames.Length == 0 || minigames.Any(m => m == null))
            {
                Debug.LogError("MatchFlowDemo: Inspector'da bağlanmamış alan var.", this);
                enabled = false;
                return;
            }

            int seed = System.Environment.TickCount;
            _random = new System.Random(seed);
            _flow = new MatchFlow(settings, minigames.Length, seed);
            _flow.StateChanged += OnStateChanged;
            _presenter = new MatchFlowPresenter(_flow, minigames, screens);

            _lobby = new LobbyState(LocalPlayerId);
            for (int id = 2; id <= playerCount; id++)
            {
                _lobby.AddPlayer(id);
            }

            screens.PlayAgainRequested += OnPlayAgain;
            screens.LobbyRequested += OnBackToLobby;
            lobbyScreen.RoundCountChosen += OnRoundCountChosen;
            lobbyScreen.ReadyToggled += OnReadyToggled;

            ShowLobby();
        }

        private void OnDestroy()
        {
            if (_flow != null)
            {
                _flow.StateChanged -= OnStateChanged;
            }

            _presenter?.Dispose();
            if (screens != null)
            {
                screens.PlayAgainRequested -= OnPlayAgain;
                screens.LobbyRequested -= OnBackToLobby;
            }

            if (lobbyScreen != null)
            {
                lobbyScreen.RoundCountChosen -= OnRoundCountChosen;
                lobbyScreen.ReadyToggled -= OnReadyToggled;
            }
        }

        private void Update()
        {
            if (_flow == null || _flow.State == MatchState.Lobby)
            {
                return;
            }

            _flow.Update(Time.deltaTime);

            if (_flow.State == MatchState.Playing)
            {
                _playingSeconds += Time.deltaTime;
                MinigameDefinition current = minigames[_flow.CurrentMinigame];
                float limit = current.HasTimeLimit ? current.TimeLimitSeconds : fallbackRoundSeconds;
                if (_playingSeconds >= limit)
                {
                    _flow.ReportRoundResult(RandomResult());
                }
            }

            _presenter.Refresh();
        }

        private void ShowLobby()
        {
            _lobby.ResetReady();
            foreach (int id in _lobby.Players.Where(id => id != LocalPlayerId))
            {
                _lobby.SetReady(id, true); // Yer tutucular hep hazır.
            }

            lobbyScreen.Show(_lobby, LocalPlayerId);
        }

        private void StartMatch()
        {
            lobbyScreen.Hide();
            _flow.StartMatch(_lobby.Players, _lobby.RoundCount);
        }

        private void OnRoundCountChosen(int rounds) => _lobby.TrySetRoundCount(LocalPlayerId, rounds);

        private void OnReadyToggled(bool ready)
        {
            _lobby.SetReady(LocalPlayerId, ready);
            if (_lobby.CanStart)
            {
                StartMatch();
            }
        }

        private void OnStateChanged(MatchState previous, MatchState next)
        {
            if (next == MatchState.Playing)
            {
                _playingSeconds = 0f;
            }
        }

        /// <summary>Her oyuncuya 0-5 arası rastgele "skor"; eşit skorlar berabere sayılır.</summary>
        private IReadOnlyList<PlayerPlacement> RandomResult()
        {
            var groups = _flow.Participants
                .GroupBy(_ => _random.Next(6))
                .OrderByDescending(g => g.Key)
                .Select(g => g.ToArray());
            return RankingCalculator.FromGroups(groups);
        }

        private void OnPlayAgain()
        {
            _flow.ReturnToLobby();
            StartMatch(); // Aynı oyuncular, aynı tur sayısı.
        }

        private void OnBackToLobby()
        {
            _flow.ReturnToLobby();
            ShowLobby();
        }
    }
}
