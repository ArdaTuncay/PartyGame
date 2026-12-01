using Kaos.Audio;
using Kaos.Match;
using Kaos.Network.Match;
using UnityEngine;

namespace Kaos.Network
{
    /// <summary>
    /// Müzik yönetmeni (F11.6): oyunun nerede olduğuna bakıp (ana menü, antrenman, lobi, maç durumu, mini oyun) uygun parçayı çaldırır.
    /// Ağ bilgisini okuduğu için Kaos.Network'tedir; seçim kuralı AudioRules'tadır. Kendiliğinden kurulur, sahneler arasında yaşar.
    /// </summary>
    public sealed class MatchAudio : MonoBehaviour
    {
        private const float CheckSeconds = 0.25f;
        private float _nextCheck;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (FindFirstObjectByType<MatchAudio>() != null)
            {
                return;
            }

            var go = new GameObject("MatchAudio");
            DontDestroyOnLoad(go);
            go.AddComponent<MatchAudio>();
        }

        private void Update()
        {
            if (Time.unscaledTime < _nextCheck)
            {
                return;
            }

            _nextCheck = Time.unscaledTime + CheckSeconds;
            AudioService.PlayMusic(Choose());
        }

        private static MusicId Choose()
        {
            ConnectionManager connection = ConnectionManager.Instance;
            if (connection == null || connection.Runner == null)
            {
                return AudioRules.MusicFor(AudioContext.MainMenu, MatchState.Lobby, 0);
            }

            if (TrainingSession.Active)
            {
                return AudioRules.MusicFor(AudioContext.Training, MatchState.Lobby, 0);
            }

            MatchManager match = MatchManager.Instance;
            if (match == null || match.Object == null || !match.Object.IsValid)
            {
                return AudioRules.MusicFor(AudioContext.Lobby, MatchState.Lobby, 0);
            }

            return AudioRules.MusicFor(AudioContext.Match, match.State, match.CurrentMinigame);
        }
    }
}
