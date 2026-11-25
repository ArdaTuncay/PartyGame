using System.Linq;
using Kaos.Match;
using Kaos.Minigames;
using UnityEngine;

namespace Kaos.UI
{
    /// <summary>
    /// Ağsız akış denemesi (geçici, F04 Adım 6): MatchFlow'u bu bilgisayarda çalıştırır ve "Boş Arena" gibi davranır:
    /// mini oyunun süresi dolunca rastgele bir sıralama bildirir (ara sıra beraberlik de çıkar).
    /// Gerçek oyunda bu işi ağda host'taki MatchManager ve mini oyunun kendisi yapacak; bu betik o zaman silinir.
    /// </summary>
    public sealed class MatchFlowDemo : MonoBehaviour
    {
        [SerializeField] private MatchFlowSettings settings;
        [SerializeField] private MinigameDefinition[] minigames;
        [SerializeField] private MatchFlowScreens screens;

        [Range(MatchFlowSettings.MinPlayers, MatchFlowSettings.MaxPlayers)]
        [SerializeField] private int playerCount = 4;

        [Tooltip("5, 10 ya da 15.")]
        [SerializeField] private int roundCount = 5;

        [Tooltip("Süre sınırı olmayan mini oyunlarda sonucun kaç saniye sonra geleceği.")]
        [Min(0.1f)] [SerializeField] private float fallbackRoundSeconds = 5f;

        private MatchFlow _flow;
        private MatchFlowPresenter _presenter;
        private System.Random _random;
        private float _playingSeconds;

        /// <summary>Çalışan akış (testler için).</summary>
        internal MatchFlow Flow => _flow;

        private void Start()
        {
            if (settings == null || screens == null || minigames == null || minigames.Length == 0 ||
                minigames.Any(m => m == null))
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
            screens.PlayAgainRequested += OnPlayAgain;
            screens.LobbyRequested += OnLobby;

            StartNewMatch();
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
                screens.LobbyRequested -= OnLobby;
            }
        }

        private void Update()
        {
            if (_flow == null)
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

        private void StartNewMatch()
        {
            _flow.StartMatch(Enumerable.Range(1, playerCount), roundCount);
        }

        private void OnStateChanged(MatchState previous, MatchState next)
        {
            if (next == MatchState.Playing)
            {
                _playingSeconds = 0f;
            }
        }

        /// <summary>Her oyuncuya 0-5 arası rastgele "skor"; eşit skorlar berabere sayılır.</summary>
        private System.Collections.Generic.IReadOnlyList<PlayerPlacement> RandomResult()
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
            StartNewMatch();
        }

        private void OnLobby()
        {
            // Lobi ekranı Adım 7'de; şimdilik ekranlar kapanır.
            _flow.ReturnToLobby();
        }
    }
}
