using System.Linq;
using Kaos.Match;
using Kaos.Progress;
using UnityEngine;

namespace Kaos.Network.Match
{
    /// <summary>
    /// Maç ilerlemesini profile yazar (F16.2): her normal turun sonunda bu bilgisayarın oyuncusunun sırasını, maç bitince (final)
    /// genel sırasını kaydeder. Herkes kendi profilini kendi bilgisayarında günceller; host'tan XP ya da sonuç gelmez
    /// (kozmetik ilerleme istemciye güvenmeden yazılabilir çünkü oynanışa avantaj vermez). Maç yarıda kesilirse (bağlantı koptu) kayıt yapılmaz.
    /// Kalıcı bir nesne kendiliğinden kurulur ve MatchManager.Instance'ı her karede izler.
    /// </summary>
    public sealed class ProfileRecorder : MonoBehaviour
    {
        private int _lastRecordedRound = -1;
        private bool _matchRecorded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            var go = new GameObject("ProfileRecorder") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            go.AddComponent<ProfileRecorder>();
        }

        private void Update()
        {
            MatchManager match = MatchManager.Instance;
            if (match == null || match.Object == null || !match.Object.IsValid || match.Runner == null)
            {
                return;
            }

            int localId = match.Runner.LocalPlayer.PlayerId;
            switch (match.State)
            {
                case MatchState.Intro:
                    if (match.RoundIndex == 0 && !match.IsTiebreakerRound)
                    {
                        // Yeni maç başladı (lobiye uğramayan "Tekrar Oyna" dahil).
                        _lastRecordedRound = -1;
                        _matchRecorded = false;
                    }

                    break;
                case MatchState.RoundResult:
                    if (!match.IsTiebreakerRound && match.RoundIndex != _lastRecordedRound)
                    {
                        _lastRecordedRound = match.RoundIndex;
                        RecordRound(match, localId);
                    }

                    break;
                case MatchState.Final:
                    if (!_matchRecorded)
                    {
                        _matchRecorded = true;
                        RecordMatch(match, localId);
                    }

                    break;
                case MatchState.Lobby:
                    _lastRecordedRound = -1;
                    _matchRecorded = false;
                    break;
            }
        }

        private static void RecordRound(MatchManager match, int localId)
        {
            var results = match.LastRoundResult();
            PlayerPlacement? mine = null;
            foreach (PlayerPlacement p in results)
            {
                if (p.PlayerId == localId)
                {
                    mine = p;
                }
            }

            if (mine == null || match.CurrentDefinition == null)
            {
                return;
            }

            ProfileService.RecordRound(match.CurrentDefinition.Id, mine.Value.Place, results.Count, HasOtherHumans(results.Select(r => r.PlayerId), localId));
        }

        private static void RecordMatch(MatchManager match, int localId)
        {
            var standings = match.Standings();
            MatchStanding? mine = null;
            foreach (MatchStanding s in standings)
            {
                if (s.PlayerId == localId)
                {
                    mine = s;
                }
            }

            if (mine == null)
            {
                return;
            }

            ProfileService.RecordMatch(mine.Value.Place, standings.Count, HasOtherHumans(standings.Select(s => s.PlayerId), localId),
                board: match.ActiveMode == MatchMode.Board, teams: match.ActiveTeams);
        }

        /// <summary>Başka bir insan oyuncu var mı (botlar 1001+ kimlikli)? Yoksa XP yarıya iner.</summary>
        private static bool HasOtherHumans(System.Collections.Generic.IEnumerable<int> playerIds, int localId)
        {
            return playerIds.Any(id => id != localId && id < LobbyState.FirstBotId);
        }
    }
}
