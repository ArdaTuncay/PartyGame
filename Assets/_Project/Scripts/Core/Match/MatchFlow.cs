using System;
using System.Collections.Generic;
using System.Linq;

namespace Kaos.Match
{
    /// <summary>Maçın hangi ekranda/aşamada olduğu (vizyon Bölüm 3).</summary>
    public enum MatchState
    {
        Lobby,
        Intro,
        Countdown,
        Playing,
        RoundResult,
        Scoreboard,
        Tiebreaker,
        Final,

        /// <summary>Kaos Turnuvası: masa aşaması (zar + yürüyüş). Süresizdir; host masa bitince <see cref="MatchFlow.FinishBoardPhase"/> çağırır.</summary>
        Board,
    }

    /// <summary>
    /// Maç akışı durum makinesi (F04 Adım 5'in mantığı):
    /// Lobi → Tanıtım → 3-2-1 → Oyun → Tur Sonucu → Skor → (sonraki tur ya da) →
    /// birinciler berabereyse Final Düellosu (duyuru → Tanıtım → 3-2-1 → Oyun → Tur Sonucu) → Final.
    /// Unity'ye ve ağa bağlı değildir. Ağda yalnızca host işletir; MatchManager (Fusion) durumu, turu ve
    /// kalan süreyi [Networked] alanlara yazar, istemciler ekranlarını buna göre değiştirir.
    /// Düello turu genel puana eklenmez; yalnızca birinciyi belirler.
    /// Kaos Turnuvası (masa modu, karar 2026-12-02): her tur Masa → Tanıtım → 3-2-1 → Oyun → Tur Sonucu; skor ekranı yoktur
    /// (masa altın ve yıldızları gösterir). Sıralama dışarıdan verilen <see cref="IMatchRanking"/>'den (yıldız + altın) gelir.
    /// </summary>
    public sealed class MatchFlow
    {
        private readonly MatchFlowSettings _settings;
        private readonly MinigameSelector _selector;

        private readonly Random _chaosRandom;
        private List<int> _participants = new List<int>();
        private IReadOnlyList<PlayerPlacement> _lastRoundResult = Array.Empty<PlayerPlacement>();

        public MatchFlow(MatchFlowSettings settings, int minigameCount, int seed)
        {
            _settings = settings != null ? settings : throw new ArgumentNullException(nameof(settings));
            _selector = new MinigameSelector(minigameCount, seed);
            _chaosRandom = new Random(unchecked(seed * 31 + 7));
        }

        /// <summary>Durum değişince (eski, yeni) ile çağrılır.</summary>
        public event Action<MatchState, MatchState> StateChanged;

        public MatchState State { get; private set; } = MatchState.Lobby;

        /// <summary>Bu durumun bitmesine kalan süre (sn). Süresiz durumlarda (Lobi, Oyun, Final) 0.</summary>
        public float StateTimeRemaining { get; private set; }

        /// <summary>Oynanan normal turun numarası (0'dan başlar). Düelloda son turda kalır.</summary>
        public int RoundIndex { get; private set; } = -1;

        public int RoundCount { get; private set; }

        /// <summary>Şu anki tur final düellosu mu?</summary>
        public bool IsTiebreakerRound { get; private set; }

        /// <summary>Şu anki turun mini oyunu (tanım listesindeki sıra numarası).</summary>
        public int CurrentMinigame { get; private set; } = -1;

        /// <summary>Bu turda oynayanlar: normal turda herkes, düelloda yalnızca berabere kalan birinciler.</summary>
        public IReadOnlyList<int> Participants => _participants;

        public IReadOnlyList<PlayerPlacement> LastRoundResult => _lastRoundResult;

        public MatchScoreboard Scoreboard { get; private set; }

        public MatchMode Mode { get; private set; } = MatchMode.Classic;

        /// <summary>Final düellosu ve genel sıralamanın kaynağı: klasikte puan tablosu, masada yıldız + altın.</summary>
        public IMatchRanking Ranking => _boardRanking ?? _teamRanking ?? (IMatchRanking)Scoreboard;

        /// <summary>Takım modu (B2) açık mı? Yalnızca klasik modda ve tam 4 oyuncuyla.</summary>
        public bool Teams => _teamRanking != null || _boardRanking is ITeamRanking;

        public TeamRanking TeamRanking => _teamRanking;

        private IMatchRanking _boardRanking;
        private TeamRanking _teamRanking;

        /// <summary>
        /// Mini oyun uygunluğu (F15.1): (mini oyun sıra numarası, bu turun oyuncu sayısı) → oynanabilir mi.
        /// Boşsa her oyun uygun. Ağda MatchManager lobide kapatılan oyunları ve oyuncu sayısı sınırlarını buradan verir.
        /// Hiçbir oyun uygun değilse seçici filtreyi yok sayar.
        /// </summary>
        public Func<int, int, bool> MinigameFilter { get; set; }

        /// <summary>Kaos Kuralları açık mı (lobi ayarı)? Varsayılan kapalı: ağda MatchManager lobi ayarını vererek açar. Kapalıysa hiçbir turda kural çıkmaz.</summary>
        public bool ChaosRulesEnabled { get; set; }

        /// <summary>
        /// Dışarıdan Kaos Kuralı seçimi (C2 Twitch oylaması): Kaos Kuralları açıkken normal turun başında sorulur; değer verirse zar atılmaz.
        /// null dönerse (oy yok / oylama kapalı) her zamanki zar kullanılır.
        /// </summary>
        public Func<RoundModifier?> ModifierOverride { get; set; }

        /// <summary>Şu anki turun Kaos Kuralı (düelloda ve kapalıyken None).</summary>
        public RoundModifier CurrentModifier { get; private set; }

        /// <summary>Düelloyu kazanan; düello olmadıysa ya da henüz bitmediyse -1.</summary>
        public int TiebreakerWinner { get; private set; } = -1;

        /// <summary>Lobiden maçı başlatır. Oyuncu kimlikleri insanlar ve botlar birlikte, 2-4 kişi.</summary>
        public void StartMatch(IEnumerable<int> players, int roundCount) => StartMatch(players, roundCount, MatchMode.Classic, null);

        /// <summary>Lobiden maçı belirli modda başlatır. Masa modunda <paramref name="boardRanking"/> (yıldız + altın) zorunludur.</summary>
        public void StartMatch(IEnumerable<int> players, int roundCount, MatchMode mode, IMatchRanking boardRanking, bool teams = false)
        {
            if (mode == MatchMode.Board && boardRanking == null)
            {
                throw new ArgumentNullException(nameof(boardRanking), "Masa modu sıralama kaynağı ister.");
            }

            if (State != MatchState.Lobby)
            {
                throw new InvalidOperationException($"Maç yalnızca lobiden başlar (şu an: {State}).");
            }

            if (!MatchFlowSettings.IsAllowedRoundCount(roundCount))
            {
                throw new ArgumentOutOfRangeException(nameof(roundCount), roundCount, "Tur sayısı 5, 10 ya da 15 olmalı.");
            }

            var list = (players ?? throw new ArgumentNullException(nameof(players))).ToList();
            if (list.Count < MatchFlowSettings.MinPlayers || list.Count > MatchFlowSettings.MaxPlayers)
            {
                throw new ArgumentException($"Maç 2-4 oyuncuyla oynanır ({list.Count} verildi).", nameof(players));
            }

            Scoreboard = new MatchScoreboard(list); // Aynı kimlik iki kez verilirse burada hata verir.
            Mode = mode;
            _boardRanking = mode == MatchMode.Board ? boardRanking : null;
            // Takım modu (B2): yalnızca klasik modda ve tam 4 oyuncuyla; aksi hâlde sessizce bireysel oynanır.
            _teamRanking = teams && mode == MatchMode.Classic && list.Count == TeamRanking.RequiredPlayers
                ? new TeamRanking(Scoreboard)
                : null;
            RoundCount = roundCount;
            RoundIndex = -1;
            TiebreakerWinner = -1;
            IsTiebreakerRound = false;
            CurrentModifier = RoundModifier.None;
            _lastRoundResult = Array.Empty<PlayerPlacement>();
            BeginRound(isTiebreaker: false, list);
        }

        /// <summary>Zamanı ilerletir (ağda: her tick'te host, tick süresiyle çağırır).</summary>
        public void Update(float deltaTime)
        {
            if (deltaTime < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaTime));
            }

            // Uzun bir adımda birden fazla süreli durum bitebilir; artan süre bir sonrakine aktarılır.
            float remaining = deltaTime;
            while (IsTimed(State))
            {
                if (remaining < StateTimeRemaining)
                {
                    StateTimeRemaining -= remaining;
                    return;
                }

                remaining -= StateTimeRemaining;
                OnTimerFinished();
            }
        }

        /// <summary>Mini oyun bitince sıralamasını bildirir. Yalnızca Oyun durumunda ve bu turun oyuncularıyla kabul edilir.</summary>
        public void ReportRoundResult(IEnumerable<PlayerPlacement> placements)
        {
            if (State != MatchState.Playing)
            {
                throw new InvalidOperationException($"Sonuç yalnızca oyun sırasında bildirilir (şu an: {State}).");
            }

            var result = (placements ?? throw new ArgumentNullException(nameof(placements))).ToList();
            var reported = result.Select(p => p.PlayerId).OrderBy(id => id).ToList();
            if (!reported.SequenceEqual(_participants.OrderBy(id => id)))
            {
                throw new ArgumentException("Sonuçtaki oyuncular bu turun oyuncularıyla aynı olmalı (her biri bir kez).");
            }

            // Kaos Kuralı "çifte puan": bu turun puanları çarpanla yeniden hesaplanır (ekran ve toplam aynı sayıyı görür).
            int multiplier = RoundModifiers.PointsMultiplier(CurrentModifier);
            if (multiplier != 1)
            {
                result = result.Select(p => new PlayerPlacement(p.PlayerId, p.Place, multiplier)).ToList();
            }

            _lastRoundResult = result;
            if (!IsTiebreakerRound)
            {
                Scoreboard.AddRound(result);
            }

            Enter(MatchState.RoundResult, _settings.RoundResultSeconds);
        }

        /// <summary>Masa aşaması bitti (herkes zar attı): bu turun mini oyunu seçilir ve tanıtıma geçilir.</summary>
        public void FinishBoardPhase()
        {
            if (State != MatchState.Board)
            {
                throw new InvalidOperationException($"Masa aşaması yalnızca Masa durumunda biter (şu an: {State}).");
            }

            SelectMinigameAndIntro();
        }

        /// <summary>Final ekranından lobiye döner ("Lobiye Dön" / "Tekrar Oyna").</summary>
        public void ReturnToLobby()
        {
            if (State != MatchState.Final)
            {
                throw new InvalidOperationException($"Lobiye yalnızca final ekranından dönülür (şu an: {State}).");
            }

            Enter(MatchState.Lobby, 0f);
        }

        /// <summary>
        /// Maç sonu genel sıralama. Düello yapıldıysa kazanan tek başına 1. olur; berabere kalan diğer birinciler
        /// birlikte 2. sırayı paylaşır; geri kalanların sırası puana göredir.
        /// </summary>
        public IReadOnlyList<MatchStanding> FinalStandings()
        {
            if (Scoreboard == null)
            {
                return Array.Empty<MatchStanding>();
            }

            IMatchRanking ranking = Ranking;
            List<IEnumerable<int>> groups = ranking.GroupsBestFirst().ToList();
            if (TiebreakerWinner >= 0)
            {
                // Takım modunda düelloyu kazananın takımı birlikte birinci olur.
                IReadOnlyList<int> winners = ranking is ITeamRanking team ? team.TeamOf(TiebreakerWinner) : new[] { TiebreakerWinner };
                var others = groups[0].Where(id => !winners.Contains(id)).ToList();
                groups[0] = winners.ToList();
                if (others.Count > 0)
                {
                    groups.Insert(1, others);
                }
            }

            return RankingCalculator.FromGroups(groups)
                .Select(p => new MatchStanding(p.PlayerId, p.Place, ranking.ScoreOf(p.PlayerId)))
                .ToList();
        }

        private static bool IsTimed(MatchState state)
        {
            return state == MatchState.Intro || state == MatchState.Countdown || state == MatchState.RoundResult
                   || state == MatchState.Scoreboard || state == MatchState.Tiebreaker;
        }

        private void OnTimerFinished()
        {
            switch (State)
            {
                case MatchState.Intro:
                    Enter(MatchState.Countdown, _settings.CountdownSeconds);
                    break;
                case MatchState.Countdown:
                    Enter(MatchState.Playing, 0f);
                    break;
                case MatchState.RoundResult:
                    if (IsTiebreakerRound)
                    {
                        FinishTiebreakerRound();
                    }
                    else if (Mode == MatchMode.Board)
                    {
                        AfterScoreboard(); // Masada skor ekranı yok: masa altın ve yıldızları zaten gösteriyor.
                    }
                    else
                    {
                        Enter(MatchState.Scoreboard, _settings.ScoreboardSeconds);
                    }

                    break;
                case MatchState.Scoreboard:
                    AfterScoreboard();
                    break;
                case MatchState.Tiebreaker:
                    BeginRound(isTiebreaker: true, _participants);
                    break;
                default:
                    throw new InvalidOperationException($"{State} süreli bir durum değil.");
            }
        }

        private void AfterScoreboard()
        {
            if (RoundIndex + 1 < RoundCount)
            {
                BeginRound(isTiebreaker: false, Scoreboard.Players);
                return;
            }

            IReadOnlyList<int> leaders = Ranking is ITeamRanking teams
                ? teams.TiedLeaderPlayers()
                : Ranking.GroupsBestFirst().First().ToList();
            if (leaders.Count > 1)
            {
                StartTiebreaker(leaders);
            }
            else
            {
                Enter(MatchState.Final, 0f);
            }
        }

        private void FinishTiebreakerRound()
        {
            // Düelloda yine birden fazla kişi birinci olduysa (ör. aynı anda düştüler) yalnızca onlarla tekrar edilir.
            var winners = _lastRoundResult.Where(p => p.Place == 1).Select(p => p.PlayerId).ToList();
            // Takım modunda birinciler aynı takımdansa o takım kazanmıştır.
            bool sameTeam = Ranking is ITeamRanking teamRanking &&
                            winners.All(id => teamRanking.TeamOf(winners[0]).Contains(id));
            if (winners.Count > 1 && !sameTeam)
            {
                StartTiebreaker(winners);
                return;
            }

            TiebreakerWinner = winners[0];
            Enter(MatchState.Final, 0f);
        }

        private void StartTiebreaker(IEnumerable<int> tiedPlayers)
        {
            _participants = tiedPlayers.ToList();
            IsTiebreakerRound = true;
            Enter(MatchState.Tiebreaker, _settings.TiebreakerAnnounceSeconds);
        }

        private void BeginRound(bool isTiebreaker, IEnumerable<int> participants)
        {
            _participants = participants.ToList();
            IsTiebreakerRound = isTiebreaker;
            if (!isTiebreaker)
            {
                RoundIndex++;
            }

            // Kaos Turnuvası: normal turda önce masa; mini oyun masa bitince seçilir.
            if (!isTiebreaker && Mode == MatchMode.Board)
            {
                Enter(MatchState.Board, 0f);
                return;
            }

            SelectMinigameAndIntro();
        }

        private void SelectMinigameAndIntro()
        {
            bool isTiebreaker = IsTiebreakerRound;
            Func<int, int, bool> filter = MinigameFilter;
            int playerCount = _participants.Count;
            CurrentMinigame = _selector.Next(filter == null ? null : (Func<int, bool>)(i => filter(i, playerCount)));

            // Final düellosu hep kuralsızdır (adil olsun); normal turlarda Kaos Kuralları açıksa zar atılır.
            RoundModifier? voted = !isTiebreaker && ChaosRulesEnabled ? ModifierOverride?.Invoke() : null;
            CurrentModifier = isTiebreaker || !ChaosRulesEnabled
                ? RoundModifier.None
                : voted ?? RoundModifiers.Roll(_chaosRandom, _settings.ChaosChance, CurrentModifier);
            Enter(MatchState.Intro, _settings.IntroSeconds);
        }

        private void Enter(MatchState next, float duration)
        {
            MatchState previous = State;
            State = next;
            StateTimeRemaining = duration;
            StateChanged?.Invoke(previous, next);
        }
    }
}
