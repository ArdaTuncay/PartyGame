using System;
using System.Collections.Generic;
using System.Linq;
using Kaos.Bots;
using Kaos.Match;
using Kaos.Minigames;
using Kaos.Minigames.CokenZemin;
using Kaos.Minigames.ItisRingi;
using Kaos.Minigames.SicakBomba;
using Kaos.Player.Grab;

namespace Kaos.DevTools
{
    /// <summary>
    /// GEÇİCİ geliştirici aracı: baştan sona bir maçı (MatchFlow + mini oyun seçici + puanlama + final düellosu) üç mini
    /// oyunun gerçek kuralları ve botlarla ekransız oynatır (F07 Adım 8 "tam maç testi", F08 "bitti" tanımı).
    /// Her tur, seçilen mini oyunun tanım kimliğine göre BotMatchSimulator'da oynanır; sonuç MatchFlow'a bildirilir.
    /// Gerçek oyunda bu işi ağdaki MatchManager ve mini oyun sınıfları yapacak.
    /// </summary>
    public static class FullMatchSimulator
    {
        /// <summary>Maçın özeti.</summary>
        public sealed class Report
        {
            public IReadOnlyList<MatchStanding> Final;
            public int RoundsPlayed;
            public int TiebreakerRounds;
            public readonly Dictionary<string, int> MinigameCounts = new Dictionary<string, int>();
            public readonly List<string> Order = new List<string>();
            public float SimulatedSeconds;
            public MatchScoreboard Scoreboard;
        }

        /// <param name="players">Her oyuncunun (bot) zorluğu; oyuncu kimlikleri 1, 2, ... sırasıyla.</param>
        public static Report Run(MatchFlowSettings flowSettings, IReadOnlyList<MinigameDefinition> minigames,
            ItisRingiSettings ring, CokenZeminSettings floor, SicakBombaSettings bomb, GrabThrowSettings grab,
            IReadOnlyList<BotDifficulty> players, int roundCount, int seed)
        {
            if (minigames == null || minigames.Count == 0)
            {
                throw new ArgumentException("En az bir mini oyun tanımı gerekir.", nameof(minigames));
            }

            var flow = new MatchFlow(flowSettings, minigames.Count, seed);
            var report = new Report();
            var playerIds = Enumerable.Range(1, players.Count).ToList();
            flow.StartMatch(playerIds, roundCount);
            int roundSeed = seed * 1000;

            for (int guard = 0; guard < 10000 && flow.State != MatchState.Final; guard++)
            {
                if (flow.State != MatchState.Playing)
                {
                    report.SimulatedSeconds += flow.StateTimeRemaining;
                    flow.Update(flow.StateTimeRemaining + 0.001f);
                    continue;
                }

                MinigameDefinition minigame = minigames[flow.CurrentMinigame];
                IReadOnlyList<int> participants = flow.Participants;
                BotDifficulty[] bots = participants.Select(id => players[id - 1]).ToArray();
                BotMatchSimulator.Result result = PlayRound(minigame.Id, ring, floor, bomb, grab, bots, roundSeed++);
                if (!result.Finished)
                {
                    throw new InvalidOperationException($"{minigame.Id} turu bitmedi (takılma).");
                }

                report.SimulatedSeconds += result.Seconds;
                report.Order.Add(minigame.Id);
                report.MinigameCounts[minigame.Id] = report.MinigameCounts.TryGetValue(minigame.Id, out int n) ? n + 1 : 1;
                if (flow.IsTiebreakerRound)
                {
                    report.TiebreakerRounds++;
                }
                else
                {
                    report.RoundsPlayed++;
                }

                // Simülatördeki oyuncu sırası (1..k) → maçtaki gerçek kimlik.
                var placements = result.Ranking.Select(p => new PlayerPlacement(participants[p.PlayerId - 1], p.Place)).ToList();
                flow.ReportRoundResult(placements);
            }

            report.Final = flow.FinalStandings();
            report.Scoreboard = flow.Scoreboard;
            return report;
        }

        private static BotMatchSimulator.Result PlayRound(string id, ItisRingiSettings ring, CokenZeminSettings floor,
            SicakBombaSettings bomb, GrabThrowSettings grab, BotDifficulty[] bots, int seed)
        {
            switch (id)
            {
                case "ring":
                    return BotMatchSimulator.RunRing(ring, grab, bots, seed);
                case "floor":
                    return BotMatchSimulator.RunFloor(floor, grab, bots, seed);
                case "bomb":
                    return BotMatchSimulator.RunBomb(bomb, bots, seed);
                default:
                    throw new ArgumentException($"Simülatörde bilinmeyen mini oyun: {id}", nameof(id));
            }
        }
    }
}
